using System;
using AirplaneMode.Flights;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirplaneMode.Cabin
{
    [DefaultExecutionOrder(15000)]
    public sealed class FlightWindowAtmosphere : MonoBehaviour
    {
        public CabinExperienceController cabin;
        public FlightWindowCityScenery cityScenery;
        public Camera skyCamera;
        public FlightWindowEventDirector eventDirector;
        public Light sun;
        public Volume skyVolume;
        public Renderer display;
        public VolumetricCloudsURP cloudRendererFeature;
        public WindowPortalSkyController prototype;
        [Range(256,2048)] public int resolution = 768;
        [Range(0,15000)] public float cruiseAltitude = 9500;
        [Range(.01f,.3f)] public float ascentFraction = .12f;
        [Range(.01f,.3f)] public float descentFraction = .12f;
        [Header("Low altitude departure / 低空起飞与延迟爬升")]
        [Min(0)]public float departureAltitude=120;
        public AnimationCurve climbProfile=new AnimationCurve(new Keyframe(0,0),new Keyframe(.22f,.01f),new Keyframe(.48f,.07f),new Keyframe(.7f,.32f),new Keyframe(1,1));
        [Min(0),Tooltip("Raised low-altitude pass, while keeping the original takeoff/landing endpoints / 低空飞越高度（米），保留起落两端高度")]
        public float lowAltitudePassHeight=1100;
        [Range(.01f,.5f),Tooltip("Fraction of climb/descent used to reach the low pass height / 爬升或下降段内过渡比例")]
        public float lowPassRampFraction=.22f;
        public float EvaluateFlightAltitude(float progress)
        {
            float t=Mathf.Min(Mathf.Clamp01(progress/Mathf.Max(.001f,ascentFraction)),Mathf.Clamp01((1-progress)/Mathf.Max(.001f,descentFraction)));
            float original=Mathf.Lerp(departureAltitude,cruiseAltitude,Mathf.Clamp01(climbProfile.Evaluate(t)));
            float raised=Mathf.Lerp(departureAltitude,Mathf.Min(cruiseAltitude,lowAltitudePassHeight),Mathf.SmoothStep(0,1,Mathf.Clamp01(t/Mathf.Max(.001f,lowPassRampFraction))));
            return Mathf.Max(original,raised);
        }
        [Header("Window landscape and haze / 窗内地表与高度雾")]
        public Color exteriorGroundTint=new Color(.045f,.10f,.055f,1);
        public bool exteriorHeightFog=true;
        public Color exteriorFogTint=new Color(.60f,.73f,.75f,1);
        [Min(1),Tooltip("Larger values give thinner haze / 越大雾越淡，单位米")]
        public float exteriorFogAttenuationDistance=3000;
        public float exteriorFogBaseHeight=0;
        [Min(1)]public float exteriorFogMaximumHeight=1800;
        public void ApplyLandscapeOverrides()
        {
            if(skyVolume==null)return;
            var profile=skyVolume.profile;
            if(profile.TryGet<PhysicallyBasedSky>(out var sky))sky.groundTint.Override(exteriorGroundTint);
            if(!profile.TryGet<global::Fog>(out var fog))fog=profile.Add<global::Fog>(true);
            fog.active=true;fog.enabled.Override(exteriorHeightFog);fog.colorMode.Override(global::Fog.FogColorMode.SkyColor);
            fog.tint.Override(exteriorFogTint);fog.baseHeight.Override(exteriorFogBaseHeight);
            fog.maximumHeight.Override(Mathf.Max(exteriorFogBaseHeight+1,exteriorFogMaximumHeight));
            fog.meanFreePath.Override(Mathf.Max(1,exteriorFogAttenuationDistance));fog.maxFogDistance.Override(20000);
        }
        [Range(0,100)] public float windKilometresPerHour = 18;
        [Header("Night sky / 夜空")]
        public Color nightSkyColor = new Color(.003f, .006f, .014f, 1);
        public Color nightCloudColor = new Color(.012f,.020f,.035f,1);
        public Color starColor = new Color(.65f, .78f, 1, 1);
        [Range(0,1)] public float starBrightness = .16f;
        [Range(.001f,.12f)] public float starDensity = .025f;
        [Range(.02f,.3f)] public float starSize = .10f;
        [Header("Wing lighting / 机翼光照")]
        public Color nightWingTint = new Color(.09f,.13f,.22f,1);
        [Header("Altitude cloud layers / 随高度变化的云海")]
        public bool altitudeCloudLayers = true;
        [Tooltip("Blend starts/ends at these flight heights in metres / 云海过渡起止高度（米）")]
        public Vector2 cloudTransitionAltitude = new Vector2(1800,6500);
        [Range(.1f,3)] public float lowCloudDensityScale = 1;
        [Range(.1f,3)] public float cruiseCloudDensityScale = 1.6f;
        [Range(0,1),Tooltip("Lower values give wider cloud coverage / 越低覆盖越广")]
        public float cruiseCloudShapeFactor = .32f;
        [Range(0,1)] public float cruiseCloudErosion = .45f;
        [Min(100)] public float cruiseCloudDepth = 4300;
        [Min(.1f),Tooltip("Lower frequency makes individual cloud masses larger / 越低单块云体越大")]
        public float cruiseCloudShapeScale = .75f;
        [Min(1),Tooltip("Lower frequency makes broader edge details / 越低云缘细节越宽大")]
        public float cruiseCloudErosionScale = 24;
        [Range(32,128),Tooltip("Cruise raymarch samples / 巡航采样数，越高越细腻也越耗GPU")]
        public int cruiseCloudPrimarySteps = 64;
        [Range(0,.95f),Tooltip("Temporal noise smoothing / 时域降噪强度")]
        public float cruiseCloudTemporalStability = .88f;
        public AnimationCurve cruiseCloudLayers = new AnimationCurve(
            new Keyframe(0,0),new Keyframe(.08f,.85f),new Keyframe(.25f,1),
            new Keyframe(.43f,.65f),new Keyframe(.51f,.1f),new Keyframe(.64f,.8f),
            new Keyframe(.82f,.65f),new Keyframe(1,0));
        public float VirtualAltitude {get;private set;}
        public float CloudLayerBlend {get;private set;}
        System.Action<VolumetricClouds> cloudShapeOverride;
        bool cloudBaselineReady;
        float baseDensity,baseShape,baseErosion,baseDepth,baseShapeScale,baseErosionScale,baseTemporal;
        int basePrimarySteps;
        readonly Keyframe[] cloudCurveKeys = new Keyframe[8];
        AnimationCurve baseCloudCurve,blendedCloudCurve;
        readonly float[] cloudCurveTimes = {0,.08f,.25f,.43f,.51f,.64f,.82f,1};
        FlightWindowCityCredits cityCredits;
        Renderer[] wingRenderers;
        Color[] wingColors;
        MaterialPropertyBlock wingProperties;
        public DateTime FlightUtc { get; private set; }
        public double SolarHour { get; private set; }
        public float RouteProgress { get; private set; }
        public string ClockSource { get; private set; }
        RenderTexture target;
        Material displayMaterial;
        Material priorSky;
        internal const uint ExteriorRenderingLayer = 1u << 1;
        Light priorSun;
        bool capturing;
        AmbientMode priorAmbientMode;
        UnityEngine.Rendering.SphericalHarmonicsL2 priorAmbientProbe;
        float priorAmbientIntensity;
        DefaultReflectionMode priorReflectionMode;
        Texture priorReflection;


        void Awake()
        {
            if(cityScenery==null)cityScenery=GetComponent<FlightWindowCityScenery>() ?? gameObject.AddComponent<FlightWindowCityScenery>();
            if(eventDirector==null)eventDirector=GetComponent<FlightWindowEventDirector>() ?? gameObject.AddComponent<FlightWindowEventDirector>();
            if(eventDirector.cabin==null)eventDirector.cabin=cabin;
            target = new RenderTexture(resolution,resolution,24,RenderTextureFormat.ARGBHalf) {name="Flight window atmosphere"};
            target.Create();
            cloudShapeOverride=clouds=>ApplyCloudLayers(clouds,VirtualAltitude);
            VolumetricCloudsURP.FlightCloudShapeOverride=cloudShapeOverride;
            ApplyLandscapeOverrides();
            if(skyVolume.profile.TryGet<VolumetricClouds>(out var initialClouds))CaptureCloudBaseline(initialClouds);
            skyCamera.targetTexture=target;
            sun.cullingMask = (1 << 29) | (1 << 30);
            var sunLayers = sun.GetUniversalAdditionalLightData();
            sunLayers.renderingLayers = (RenderingLayerMask)ExteriorRenderingLayer;
            sunLayers.shadowRenderingLayers = (RenderingLayerMask)ExteriorRenderingLayer;
            sun.enabled = false;
            skyCamera.cullingMask = 1 << 30;
            skyCamera.GetUniversalAdditionalCameraData().volumeLayerMask = 1 << 30;
            wingRenderers = prototype.wing.GetComponentsInChildren<Renderer>(true);
            wingColors = new Color[wingRenderers.Length];
            for (int i=0;i<wingRenderers.Length;i++)
            {
                wingRenderers[i].renderingLayerMask = ExteriorRenderingLayer;
                wingColors[i] = wingRenderers[i].sharedMaterial.GetColor("_BaseColor");
            }
            wingProperties = new MaterialPropertyBlock();
            displayMaterial=display.material;
            cityCredits=gameObject.AddComponent<FlightWindowCityCredits>();cityCredits.Initialize(displayMaterial);
            displayMaterial.SetTexture("_BaseMap",target);
            RenderPipelineManager.beginCameraRendering+=BeginCamera;
            RenderPipelineManager.endCameraRendering+=EndCamera;
        }

        void BeginCamera(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=skyCamera)return;
            priorSky=RenderSettings.skybox;priorSun=RenderSettings.sun;
            priorAmbientMode=RenderSettings.ambientMode;
            priorAmbientProbe=RenderSettings.ambientProbe;
            priorAmbientIntensity=RenderSettings.ambientIntensity;
            priorReflectionMode=RenderSettings.defaultReflectionMode;
            priorReflection=RenderSettings.customReflectionTexture;
            sun.enabled = true;
            RenderSettings.sun=sun;capturing=true;
        }
        void EndCamera(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=skyCamera||!capturing)return;
            sun.enabled = false;
            RenderSettings.skybox=priorSky;RenderSettings.sun=priorSun;
            RenderSettings.ambientMode=priorAmbientMode;
            RenderSettings.ambientProbe=priorAmbientProbe;
            RenderSettings.ambientIntensity=priorAmbientIntensity;
            RenderSettings.defaultReflectionMode=priorReflectionMode;
            RenderSettings.customReflectionTexture=priorReflection;
            var cloudTexture=cloudRendererFeature!=null?cloudRendererFeature.FlightLightingTexture:null;
            if(displayMaterial!=null && cloudTexture!=null)
                displayMaterial.SetTexture("_CloudTransmittance",cloudTexture);
            capturing=false;
        }

        void LateUpdate()
        {
            var viewer=Camera.main;
            bool visible=cabin!=null&&cabin.mrRoot.activeInHierarchy&&viewer!=null;
            skyCamera.enabled=visible;
            if(!visible){cityScenery.Hide();cityCredits.SetVisible(false);return;}
            displayMaterial.SetFloat("_SeatPreviewDaylight", cabin.SeatWindowPreviewActive ? 1 : 0);
            if (cabin.SeatWindowPreviewActive)
            {
                RenderSeatPreview(viewer);
                return;
            }

            var search=cabin.session?.search;
            var reference=search?.VerifiedReference(cabin.session.RouteId);
            if(search==null||reference==null){skyCamera.enabled=false;cityScenery.Hide();return;}
            RouteProgress=cabin.JourneyProgress;
            DateTime start=search.EnsureSimulatedDepartureUtc();
            bool hasStart=DateTimeOffset.TryParse(reference.departureUtc,out var departure);
            bool hasEnd=DateTimeOffset.TryParse(reference.arrivalUtc,out var arrival);
            if(hasStart)start=departure.UtcDateTime;
            double seconds=reference.referenceDurationMinutes*60d;
            if(hasStart&&hasEnd&&arrival.UtcDateTime>start) seconds=(arrival.UtcDateTime-start).TotalSeconds;
            FlightUtc=start.AddSeconds(seconds*RouteProgress);
            ClockSource=hasStart&&hasEnd?"Recorded departure and arrival UTC":"Departure plus reference duration";
            var from=search.Airport(reference.originAirportId);
            var to=search.Airport(reference.destinationAirportId);
            Vector3 location=Vector3.Slerp(FlightRouteMath.Surface(from.latitude,from.longitude),
                FlightRouteMath.Surface(to.latitude,to.longitude),RouteProgress).normalized;
            double latitude=Math.Asin(location.y);
            double longitude=Math.Atan2(location.x,-location.z)*180/Math.PI;
            SolarHour=(FlightUtc.TimeOfDay.TotalHours+longitude/15+24)%24;
            double declination=23.44*Math.PI/180*Math.Sin(2*Math.PI*(284+FlightUtc.DayOfYear)/365);
            double hourAngle=(SolarHour-12)*Math.PI/12;
            var direction=new Vector3((float)(-Math.Cos(declination)*Math.Sin(hourAngle)),
                (float)(Math.Sin(latitude)*Math.Sin(declination)+Math.Cos(latitude)*Math.Cos(declination)*Math.Cos(hourAngle)),
                (float)(Math.Cos(latitude)*Math.Sin(declination)-Math.Sin(latitude)*Math.Cos(declination)*Math.Cos(hourAngle)));
            float daylight = ApplyWindowLighting(direction);
            ApplyLandscapeOverrides();
            float altitude=EvaluateFlightAltitude(RouteProgress);
            VirtualAltitude=altitude;
            skyCamera.transform.position=new Vector3(0,altitude+10,0);
            UpdateExteriorBank(viewer);
            skyCamera.fieldOfView=viewer.fieldOfView;skyCamera.aspect=viewer.aspect;
            cityScenery.UpdateFlight(skyCamera,visible,reference.originAirportId,from.longitude,from.latitude,
                reference.destinationAirportId,to.longitude,to.latitude,RouteProgress,altitude,ascentFraction,descentFraction,daylight);
            cityCredits.SetAttribution(cityScenery.Attribution);
            cityCredits.SetVisible(cityScenery.HasVisibleGeometry);
            ApplyWindowProjection();
            VolumetricCloudsURP.FlightTimeSeconds=seconds*RouteProgress;
            if(prototype!=null)
            {
                prototype.enabled=false;
                bool ground=RouteProgress<ascentFraction || RouteProgress>1-descentFraction;
                if(prototype.runway!=null)prototype.runway.gameObject.SetActive(ground&&!cityScenery.streamingEnabled);
                display.enabled=true;
                if(prototype.sun!=null)prototype.sun.enabled=false;
                if(prototype.clouds!=null)foreach(var cloud in prototype.clouds)if(cloud!=null)cloud.enabled=false;
            }
        }

        float ApplyWindowLighting(Vector3 direction)
        {
            sun.transform.rotation=Quaternion.LookRotation(-direction,Vector3.up);
            sun.intensity=3.03f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.08f,.12f,direction.y));
            sun.color=Color.Lerp(new Color(1,.55f,.3f),Color.white,Mathf.InverseLerp(0,.4f,direction.y));
            float daylight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.12f,direction.y));
            displayMaterial.SetFloat("_NightAmount",1-daylight);
            displayMaterial.SetColor("_NightColor",nightSkyColor);
            displayMaterial.SetColor("_NightCloudColor",nightCloudColor);
            displayMaterial.SetColor("_StarColor",starColor);
            displayMaterial.SetFloat("_StarBrightness",starBrightness);
            displayMaterial.SetFloat("_StarDensity",starDensity);
            displayMaterial.SetFloat("_StarSize",starSize);
            for(int i=0;i<wingRenderers.Length;i++)
            {
                var renderer=wingRenderers[i];
                renderer.GetPropertyBlock(wingProperties);
                wingProperties.SetColor("_BaseColor",wingColors[i]*Color.Lerp(nightWingTint,sun.color,daylight));
                wingProperties.SetVector("_SunDirection",direction);
                renderer.SetPropertyBlock(wingProperties);
            }
            return daylight;
        }

        void ApplyWindowProjection()
        {
            displayMaterial.SetMatrix("_WindowWorldToLocal",cabin.mrWindow.worldToLocalMatrix);
            displayMaterial.SetVector("_CreditsLocalRect",cityScenery.creditsLocalRect);
            displayMaterial.SetMatrix("_SkyInverseProjectionRotation",Matrix4x4.Rotate(skyCamera.transform.rotation)*Matrix4x4.Scale(new Vector3(1,1,-1))*skyCamera.projectionMatrix.inverse);
            if(skyVolume.profile.TryGet<VolumetricClouds>(out var clouds))
            {
                clouds.globalSpeed.Override(windKilometresPerHour);
                clouds.localClouds.Override(true);

            }
        }

        void RenderSeatPreview(Camera viewer)
        {
            cityScenery.Hide();
            cityCredits.SetVisible(false);
            ApplyWindowLighting(new Vector3(.25f, .84f, .48f).normalized);
            VirtualAltitude = cruiseAltitude;
            skyCamera.transform.position = new Vector3(0, VirtualAltitude + 10, 0);
            skyCamera.fieldOfView = viewer.fieldOfView;
            skyCamera.aspect = viewer.aspect;
            UpdateExteriorBank(viewer, true);
            ApplyWindowProjection();
            VolumetricCloudsURP.FlightTimeSeconds = 0;
            if (prototype != null)
            {
                prototype.enabled = false;
                if (prototype.runway != null) prototype.runway.gameObject.SetActive(false);
                if (prototype.sun != null) prototype.sun.enabled = false;
                if (prototype.clouds != null)
                    foreach (var cloud in prototype.clouds) if (cloud != null) cloud.enabled = false;
            }
            display.enabled = true;
        }

        // Roll only the exterior camera and portal-wing vertices; never the physical frame or XR camera.
        public void UpdateExteriorBank(Camera viewer, bool seatPreview = false)
        {
            if(viewer==null||skyCamera==null)return;
            float bank=!seatPreview&&eventDirector!=null&&eventDirector.isActiveAndEnabled?eventDirector.BankDegrees:0;
            float pitch=!seatPreview&&eventDirector!=null&&eventDirector.isActiveAndEnabled?eventDirector.PitchDegrees:0;
            var exteriorRotation=Quaternion.Euler(pitch,0,bank);
            exteriorRotation=Quaternion.RotateTowards(Quaternion.identity,exteriorRotation,eventDirector==null?10:Mathf.Clamp(eventDirector.maximumTiltDegrees,0,10));
            skyCamera.transform.rotation=viewer.transform.rotation*exteriorRotation;
            var wingRotation=viewer.transform.rotation*Quaternion.Inverse(exteriorRotation)*Quaternion.Inverse(viewer.transform.rotation);
            if(wingRenderers==null)return;
            foreach(var renderer in wingRenderers)
            {
                renderer.GetPropertyBlock(wingProperties);
                wingProperties.SetFloat("_FlightBankRadians",-bank*Mathf.Deg2Rad);
                wingProperties.SetVector("_FlightBankPivot",viewer.transform.position);
                wingProperties.SetVector("_FlightBankAxis",viewer.transform.forward);
                wingProperties.SetVector("_FlightExteriorRotation",new Vector4(wingRotation.x,wingRotation.y,wingRotation.z,wingRotation.w));
                renderer.SetPropertyBlock(wingProperties);
            }
        }

        void CaptureCloudBaseline(VolumetricClouds clouds)
        {
            if(cloudBaselineReady)return;
            baseDensity=clouds.densityMultiplier.value;baseShape=clouds.shapeFactor.value;
            baseErosion=clouds.erosionFactor.value;baseDepth=clouds.altitudeRange.value;
            baseShapeScale=clouds.shapeScale.value;baseErosionScale=clouds.erosionScale.value;
            basePrimarySteps=clouds.numPrimarySteps.value;baseTemporal=clouds.temporalAccumulationFactor.value;
            baseCloudCurve=new AnimationCurve(clouds.densityCurve.value.keys);
            blendedCloudCurve=new AnimationCurve();cloudBaselineReady=true;
        }

        void ApplyCloudLayers(VolumetricClouds clouds,float altitude)
        {
            CaptureCloudBaseline(clouds);
            // Apply only to this camera's render stack, never to the Volume profile's curve.
            clouds.cloudPreset=VolumetricClouds.CloudPresets.Custom;
            CloudLayerBlend=altitudeCloudLayers?Mathf.SmoothStep(0,1,Mathf.InverseLerp(cloudTransitionAltitude.x,
                Mathf.Max(cloudTransitionAltitude.x+1,cloudTransitionAltitude.y),altitude)):0;
            float blend=CloudLayerBlend;
            clouds.densityMultiplier.value=baseDensity*Mathf.Lerp(lowCloudDensityScale,cruiseCloudDensityScale,blend);
            clouds.shapeFactor.value=Mathf.Lerp(baseShape,cruiseCloudShapeFactor,blend);
            clouds.erosionFactor.value=Mathf.Lerp(baseErosion,cruiseCloudErosion,blend);
            clouds.altitudeRange.value=Mathf.Lerp(baseDepth,cruiseCloudDepth,blend);
            clouds.shapeScale.value=Mathf.Lerp(baseShapeScale,cruiseCloudShapeScale,blend);
            clouds.erosionScale.value=Mathf.Lerp(baseErosionScale,cruiseCloudErosionScale,blend);
            clouds.numPrimarySteps.value=Mathf.RoundToInt(Mathf.Lerp(basePrimarySteps,cruiseCloudPrimarySteps,blend));
            clouds.temporalAccumulationFactor.value=Mathf.Lerp(baseTemporal,cruiseCloudTemporalStability,blend);
            for(int i=0;i<cloudCurveTimes.Length;i++)
            {
                float t=cloudCurveTimes[i];cloudCurveKeys[i]=new Keyframe(t,Mathf.Lerp(baseCloudCurve.Evaluate(t),cruiseCloudLayers.Evaluate(t),blend));
            }
            blendedCloudCurve.keys=cloudCurveKeys;
            clouds.densityCurve.value=blendedCloudCurve;
        }
        void OnDestroy()
        {
            if(VolumetricCloudsURP.FlightCloudShapeOverride==cloudShapeOverride)VolumetricCloudsURP.FlightCloudShapeOverride=null;
            RenderPipelineManager.beginCameraRendering-=BeginCamera;
            RenderPipelineManager.endCameraRendering-=EndCamera;
            VolumetricCloudsURP.FlightTimeSeconds=null;
            if(capturing) EndCamera(default, skyCamera);
            if(sun!=null) sun.enabled = false;
            if(skyCamera!=null)skyCamera.targetTexture=null;
            if(target!=null){target.Release();Destroy(target);}
            if(displayMaterial!=null)Destroy(displayMaterial);
        }
    }
}















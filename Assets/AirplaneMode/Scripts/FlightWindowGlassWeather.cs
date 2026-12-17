using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace AirplaneMode.Cabin
{
    // Local portal glass: no room-colour capture, no scene-global weather changes.
    [DefaultExecutionOrder(15010)]
    public sealed class FlightWindowGlassWeather : MonoBehaviour
    {
        public FlightWindowAtmosphere atmosphere;
        public FlightWindowEventDirector director;
        public bool useExteriorSnowStreaks=true;
        public Material glassMaterial;
        public Mesh glassMesh;
        [Min(0)] public float surfaceOffset=.002f;
        [Min(.1f)] public float fadeSeconds=8;
        [Min(0)] public float maximumPrecipitationAltitude=6500;
        [Min(1)] public float previewDurationSeconds=90;
        public string LastStatus {get;private set;}
        public float RainAmount {get;private set;}
        public float SnowAmount {get;private set;}
        public Renderer GlassRenderer => glassRenderer;
        public bool Previewing => preview;
        GameObject surface;
        MeshRenderer glassRenderer;
        Material runtimeMaterial;
        Mesh runtimeMesh;
        bool preview;
        WindowWeather previewKind;
        string observedJourney;
        float previewElapsed,effectTime;
        void EnsureSurface()
        {
            if(surface!=null||atmosphere?.display==null)return;
            MeshFilter source=null;
            foreach(var filter in atmosphere.cabin.mrWindow.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<Renderer>();if(renderer==null||filter.sharedMesh==null)continue;
                foreach(var material in renderer.sharedMaterials)
                    if(material!=null&&material.shader.name=="AirplaneMode/WindowPortalAperture"){source=filter;break;}
                if(source!=null)break;
            }
            if(source==null){LastStatus="Window aperture mesh missing";return;}
            if(glassMesh==null){LastStatus="Rebuild the dedicated glass mesh in the Editor";return;}
            var shader=Shader.Find("AirplaneMode/WindowWeatherGlass");
            if(glassMaterial==null&&shader==null){LastStatus="Weather glass material missing";return;}
            runtimeMaterial=glassMaterial!=null?new Material(glassMaterial):new Material(shader);
            runtimeMaterial.name="Window glass weather · runtime";
            surface=new GameObject("Window glass · rain and snow");
            surface.transform.SetParent(source.transform,false);
            surface.layer=atmosphere.display.gameObject.layer;
            runtimeMesh=Instantiate(glassMesh);runtimeMesh.name="Window glass UV mesh";
            surface.AddComponent<MeshFilter>().sharedMesh=runtimeMesh;
            glassRenderer=surface.AddComponent<MeshRenderer>();glassRenderer.sharedMaterial=runtimeMaterial;
            glassRenderer.shadowCastingMode=ShadowCastingMode.Off;glassRenderer.receiveShadows=false;
            LastStatus="Local glass ready";
        }
        void LateUpdate()=>UpdateForView(Camera.main);
        public void UpdateForView(Camera viewer)
        {
            if(atmosphere==null)return;
            EnsureSurface();if(surface==null||viewer==null)return;
            bool visible=atmosphere.cabin?.mrRoot!=null&&atmosphere.cabin.mrRoot.activeInHierarchy&&atmosphere.display.enabled;
            glassRenderer.enabled=visible;if(!visible)return;
            if(glassMaterial!=null)runtimeMaterial.CopyPropertiesFromMaterial(glassMaterial);
            string journey=director?.currentState?.journeyId;
            if(!preview&&journey!=observedJourney){observedJourney=journey;RainAmount=SnowAmount=0;}
            var weather=director!=null?director.ScheduledWeather:WindowWeather.Clear;
            bool paused=atmosphere.cabin.paused;
            if(preview)
            {
                if(!paused)previewElapsed+=Time.unscaledDeltaTime;
                weather=previewKind;effectTime=previewElapsed;
                if(previewElapsed>=previewDurationSeconds){preview=false;weather=WindowWeather.Clear;}
            }
            else
            {
                effectTime=(float)(director?.currentState?.timelineSeconds??atmosphere.cabin.elapsedSeconds);
                if(atmosphere.VirtualAltitude>maximumPrecipitationAltitude)weather=WindowWeather.Clear;
            }
            float delta=paused?0:Time.unscaledDeltaTime/Mathf.Max(.1f,fadeSeconds);
            AdvancePrecipitation(weather,delta);
            runtimeMaterial.SetFloat("_RainAmount",RainAmount);runtimeMaterial.SetFloat("_SnowAmount",useExteriorSnowStreaks?0:SnowAmount);
            runtimeMaterial.SetFloat("_EffectTime",effectTime);
            if(atmosphere.skyCamera?.targetTexture!=null)runtimeMaterial.SetTexture("_ExteriorMap",atmosphere.skyCamera.targetTexture);
            runtimeMaterial.SetFloat("_SurfaceOffset",surfaceOffset);
        }
        // Fade the outgoing precipitation fully before enabling the other visual channel.
        public void AdvancePrecipitation(WindowWeather weather,float delta)
        {
            delta=Mathf.Max(0,delta);
            if(weather==WindowWeather.Rain)
            {
                SnowAmount=Mathf.MoveTowards(SnowAmount,0,delta);
                RainAmount=SnowAmount>0?0:Mathf.MoveTowards(RainAmount,1,delta);
            }
            else if(weather==WindowWeather.Snow)
            {
                RainAmount=Mathf.MoveTowards(RainAmount,0,delta);
                SnowAmount=RainAmount>0?0:Mathf.MoveTowards(SnowAmount,1,delta);
            }
            else
            {
                RainAmount=Mathf.MoveTowards(RainAmount,0,delta);
                SnowAmount=Mathf.MoveTowards(SnowAmount,0,delta);
            }
        }
        [ContextMenu("Preview / Rain (no save)")] void RainPreview()=>PreviewWeather(WindowWeather.Rain);
        [ContextMenu("Preview / Snow (no save)")] void SnowPreview()=>PreviewWeather(WindowWeather.Snow);
        [ContextMenu("Preview / Clear (no save)")] public void ClearPreview(){preview=false;RainAmount=SnowAmount=0;if(runtimeMaterial!=null){runtimeMaterial.SetFloat("_RainAmount",0);runtimeMaterial.SetFloat("_SnowAmount",0);}}
        public void PreviewWeather(WindowWeather kind)
        {
            if(!Application.isPlaying){LastStatus="Enter Play Mode to preview";return;}
            preview=true;previewKind=kind;previewElapsed=0;
        }
        void OnDisable(){if(glassRenderer!=null)glassRenderer.enabled=false;}
        void OnDestroy(){if(runtimeMaterial!=null)Destroy(runtimeMaterial);if(surface!=null)Destroy(surface);if(runtimeMesh!=null)Destroy(runtimeMesh);}
    }
}

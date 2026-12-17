using System;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using UnityEngine;

namespace AirplaneMode.Cabin
{
    /// <summary>Updates the 3D scenery seen through the oval stencil, using simulated flight UTC.</summary>
    public sealed class WindowPortalSkyController : MonoBehaviour
    {
        public CabinExperienceController cabin;
        public FlightSessionManager session;
        public Renderer sky, sun;
        public Renderer[] clouds;
        public Transform nearClouds, farClouds, wing, runway;
        [Range(.03f,.25f)] public float takeoffFraction=.10f;
        [Range(.03f,.25f)] public float landingFraction=.10f;
        [Range(0f,2f)] public float parallaxAmount=.55f;
        [Range(.2f,2f)] public float skyBrightness=1f;
        Material skyMaterial, sunMaterial;
        Material[] cloudMaterials;
        Vector3 nearCloudStart, farCloudStart, wingStart, runwayStart;

        void Awake()
        {
            if(sky!=null)skyMaterial=sky.material;
            if(sun!=null)sunMaterial=sun.material;
            if(clouds!=null)
            {
                cloudMaterials=new Material[clouds.Length];
                for(int i=0;i<clouds.Length;i++)if(clouds[i]!=null)cloudMaterials[i]=clouds[i].material;
            }
            if(nearClouds!=null)nearCloudStart=nearClouds.localPosition;
            if(farClouds!=null)farCloudStart=farClouds.localPosition;
            if(wing!=null)wingStart=wing.localPosition;
            if(runway!=null)runwayStart=runway.localPosition;
        }

        void Update()
        {
            if(cabin==null || session?.search==null)return;
            var search=session.search;
            DateTime departure=search.EnsureSimulatedDepartureUtc();
            int durationMinutes=session.FocusMinutes;
            double destinationLongitude=0;
            if(search.Data?.routes!=null)
                foreach(var route in search.Data.routes)
                    if(route.id==session.RouteId)
                    {
                        durationMinutes=route.publishedDurationMinutes;
                        var from=search.Airport(route.from);
                        var to=search.Airport(route.to);
                        destinationLongitude=Mathf.Lerp(from==null?0:(float)from.longitude,
                            to==null?0:(float)to.longitude,cabin.JourneyProgress);
                        break;
                    }
            DateTime virtualUtc=departure.AddMinutes(durationMinutes*cabin.JourneyProgress);
            double solarHour=(virtualUtc.TimeOfDay.TotalHours+destinationLongitude/15d+24d)%24d;
            float sunHeight=Mathf.Sin((float)((solarHour-6d)/12d*Math.PI));
            float daylight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.18f,.35f,sunHeight));
            float dusk=1f-Mathf.Clamp01(Mathf.Abs(sunHeight)/.42f);
            Color night=new(.025f,.07f,.18f);
            Color day=new(.27f,.60f,.96f);
            Color twilight=new(.95f,.39f,.26f);
            Color skyColor=Color.Lerp(night,day,daylight);
            skyColor=Color.Lerp(skyColor,twilight,dusk*.56f);
            skyColor*=skyBrightness;
            Vector3 sunDirection=new(.34f,Mathf.Clamp(sunHeight,-.25f,.9f),.82f);
            if(skyMaterial!=null)
            {
                skyMaterial.SetColor("_BaseColor",skyColor);
                skyMaterial.SetVector("_SunDirection",sunDirection);
                skyMaterial.SetColor("_SunColor",new Color(1f,.73f,.41f,dusk*.5f));
            }
            if(sunMaterial!=null)
                sunMaterial.SetColor("_BaseColor",Color.Lerp(new Color(.13f,.3f,.55f,.05f),
                    new Color(1f,.82f,.49f,.85f),daylight));
            if(sun!=null)sun.transform.localPosition=new Vector3(.8f,sunHeight*2.8f+1.0f,9f);
            if(cloudMaterials!=null)
                foreach(var material in cloudMaterials)if(material!=null)
                {
                    material.SetColor("_BaseColor",Color.Lerp(new Color(.16f,.23f,.37f,.72f),
                        new Color(.80f,.88f,1f,.83f),daylight));
                    material.SetVector("_SunDirection",sunDirection);
                }
            float progress=cabin.JourneyProgress;
            if(nearClouds!=null)nearClouds.localPosition=nearCloudStart+Vector3.right*(progress-.5f)*parallaxAmount*2f;
            if(farClouds!=null)farClouds.localPosition=farCloudStart+Vector3.right*(progress-.5f)*parallaxAmount*.7f;
            bool groundVisible=progress<takeoffFraction || progress>1f-landingFraction;
            if(runway!=null)
            {
                runway.gameObject.SetActive(groundVisible);
                float phase=progress<takeoffFraction?progress/Mathf.Max(.001f,takeoffFraction):
                    (1f-progress)/Mathf.Max(.001f,landingFraction);
                runway.localPosition=runwayStart+new Vector3(0,-phase*2.4f,phase*3.4f);
            }
            if(wing!=null)
                wing.localPosition=wingStart+Vector3.up*(groundVisible?Mathf.Sin(Time.time*1.8f)*.012f:0f);
        }
    }
}


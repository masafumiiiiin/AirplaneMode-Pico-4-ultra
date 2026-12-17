using UnityEngine;
using System.Collections.Generic;
using AirplaneMode.CheckIn;
namespace AirplaneMode.Cabin
{
 [DefaultExecutionOrder(15020),DisallowMultipleComponent]
 public sealed class FlightWindowSnowStreaks:MonoBehaviour
 {
  public FlightWindowAtmosphere atmosphere; public FlightWindowGlassWeather weather;
  [Header("Exterior snow / 舷窗外飞掠雪线")]
  public bool enabledEffect=true;
  [Range(0,800)] public float particlesPerSecond=400;
  [Range(1,100)] public float flowSpeed=35;
  public Vector2 widthMetres=new Vector2(.018f,.03f);
  [Range(0,.03f)] public float velocityStretch=.01f;
  [Range(.1f,24)] public float lengthScale=12;
  public Vector3 fieldSize=new Vector3(32,16,24);
  [Range(1,40)] public float fieldDistance=15;
  [Range(0,1)] public float opacity=.65f;
  public Color snowColor=new Color(.88f,.94f,1,1);
  public int maximumParticles=700;
  public ParticleSystem System=>system;
  public bool Visible=>system!=null&&system.gameObject.activeSelf;
  readonly Dictionary<Camera,int> roomMasks=new Dictionary<Camera,int>();
  void RestoreRoomMasks(){foreach(var pair in roomMasks)if(pair.Key!=null)pair.Key.cullingMask=pair.Value;roomMasks.Clear();}
  void IsolateFromRoom(){foreach(var camera in Camera.allCameras)if(camera!=atmosphere.skyCamera&&!roomMasks.ContainsKey(camera)){roomMasks.Add(camera,camera.cullingMask);camera.cullingMask&=~(1<<30);}}
  ParticleSystem system;ParticleSystemRenderer particleRenderer;Material material;
  void Ensure()
  {
   if(system!=null||atmosphere?.skyCamera==null)return;
   var go=new GameObject("Exterior snow · velocity stretched particles");go.transform.SetParent(transform,false);go.layer=30;system=go.AddComponent<ParticleSystem>();system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=system.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startLifetime=1.2f;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(widthMetres.x,widthMetres.y);main.maxParticles=maximumParticles;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;main.useUnscaledTime=true;
   var shape=system.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=fieldSize;
   var emission=system.emission;emission.enabled=true;emission.rateOverTime=0;
   particleRenderer=system.GetComponent<ParticleSystemRenderer>();particleRenderer.renderMode=ParticleSystemRenderMode.Stretch;particleRenderer.cameraVelocityScale=0;particleRenderer.velocityScale=velocityStretch;particleRenderer.lengthScale=lengthScale;particleRenderer.freeformStretching=true;particleRenderer.rotateWithStretchDirection=true;particleRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;particleRenderer.receiveShadows=false;
   material=new Material(Shader.Find("AirplaneMode/Window Snow Streak")){name="Window snow streak · runtime"};particleRenderer.sharedMaterial=material;
  }
  void LateUpdate()=>UpdateForView();
  public void UpdateForView()
  {
   Ensure();if(system==null)return;
   float intensity=weather==null?0:weather.SnowAmount;
   bool show=enabledEffect&&weather!=null&&weather.useExteriorSnowStreaks&&intensity>.001f&&atmosphere.cabin.mrRoot.activeInHierarchy;
   if(!show){RestoreRoomMasks();system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);system.gameObject.SetActive(false);return;}
   IsolateFromRoom();system.gameObject.SetActive(true);var camera=atmosphere.skyCamera;system.transform.SetPositionAndRotation(camera.transform.position+camera.transform.forward*fieldDistance,camera.transform.rotation);
   var main=system.main;main.startSize=new ParticleSystem.MinMaxCurve(widthMetres.x,widthMetres.y);main.maxParticles=Mathf.Clamp(maximumParticles,1,2000);main.startColor=new Color(snowColor.r,snowColor.g,snowColor.b,opacity*intensity);
   var shape=system.shape;shape.scale=fieldSize;var emission=system.emission;emission.rateOverTime=particlesPerSecond*intensity;
   var velocity=system.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;float side=atmosphere.cabin.session.seatSide==SeatSide.LeftWindow?1:-1;velocity.x=side*flowSpeed;velocity.y=-flowSpeed*.05f;velocity.z=-flowSpeed*.03f;
   particleRenderer.velocityScale=velocityStretch;particleRenderer.lengthScale=lengthScale;
   float daylight=1-atmosphere.display.material.GetFloat("_NightAmount");material.SetFloat("_Brightness",Mathf.Lerp(.22f,1,daylight));
   if(atmosphere.cabin.paused){if(!system.isPaused)system.Pause(true);}else if(!system.isPlaying)system.Play(true);
  }
  void OnDisable(){RestoreRoomMasks();if(system!=null){system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);system.gameObject.SetActive(false);}}
  void OnDestroy(){RestoreRoomMasks();if(system!=null)Destroy(system.gameObject);if(material!=null)Destroy(material);}
 }
}

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using AirplaneMode.Flights;
public static class Stage03CurrentAcceptance {
 public static async Task<string> Run(){
 var c=UnityEngine.Object.FindAnyObjectByType<FlightSelectionPanelController>();var g=c.globeRoot.GetComponent<FlightSelectionGlobeAdapter>();
 string home=PlayerPrefs.GetString("airplane-mode.home-city-v2","");bool hadHome=PlayerPrefs.HasKey("airplane-mode.home-city-v2");string draft=PlayerPrefs.GetString("airplane-mode.flight-selection-draft-v2","");
 c.archive.useTestPath=true;c.archive.testPath=Path.Combine(Application.temporaryCachePath,"stage03-current-acceptance.json");c.archive.store=new AirplaneMode.Archive.FlightArchiveStore(c.archive.testPath);
 try{
 PlayerPrefs.SetString("airplane-mode.home-city-v2","SIN_CITY");c.draft.originCityId="SIN_CITY";c.reducedMotion=true;c.Open();c.ChooseGlobeCity("KUL_CITY");await Task.Delay(250);
 foreach(var panel in new[]{c.ui02Duration,c.ui04Destination,c.ui04AOrigin})if(Mathf.Abs(Mathf.DeltaAngle(panel.transform.localEulerAngles.y,-10))>.01f)throw new Exception("Left yaw");
 foreach(var panel in new[]{c.ui03Routes,c.ui05Confirm})if(Mathf.Abs(Mathf.DeltaAngle(panel.transform.localEulerAngles.y,10))>.01f)throw new Exception("Right yaw");
 var aircraft=g.transform.Find("Route aircraft · model only");if(aircraft==null||!aircraft.gameObject.activeSelf)throw new Exception("Aircraft missing");
 var renderers=aircraft.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
 if(aircraft.GetComponentsInChildren<Transform>().Any(t=>t.name.IndexOf("plinth",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("support",StringComparison.OrdinalIgnoreCase)>=0))throw new Exception("Stand still active");
 Vector3 p=aircraft.localPosition;await Task.Delay(100);Vector3 displacement=aircraft.localPosition-p;
 float alignment=Vector3.Dot(aircraft.localRotation*Vector3.forward,displacement.normalized);
 if(alignment<.95f)throw new Exception("Aircraft not tangent "+alignment);
 float size=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));if(size>.04f)throw new Exception("Aircraft too large "+size);
 return "PASS: left=-10/right=+10; model-only aircraft size="+size.ToString("F4")+"m; forward/tangent dot="+alignment.ToString("F4")+"; source stand unchanged";
 }finally{if(hadHome)PlayerPrefs.SetString("airplane-mode.home-city-v2",home);else PlayerPrefs.DeleteKey("airplane-mode.home-city-v2");PlayerPrefs.SetString("airplane-mode.flight-selection-draft-v2",draft);PlayerPrefs.Save();}
 }
}

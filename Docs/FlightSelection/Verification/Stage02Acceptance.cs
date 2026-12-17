using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.Flights;
using AirplaneMode.Home;
public static class Stage02Acceptance {
 static void Click(GameObject p,string n){var b=p.GetComponentsInChildren<Button>(true).First(x=>x.name==n);if(!b.interactable)throw new Exception("Disabled "+n);b.onClick.Invoke();}
 static void Check(bool pass,string text){if(!pass)throw new Exception(text);}
 public static async Task<string> Run(){
 string home=PlayerPrefs.GetString("airplane-mode.home-city-v2","");bool hadHome=PlayerPrefs.HasKey("airplane-mode.home-city-v2");
 string draft=PlayerPrefs.GetString("airplane-mode.flight-selection-draft-v2","");
 var c=UnityEngine.Object.FindAnyObjectByType<FlightSelectionPanelController>();
 try{
 PlayerPrefs.DeleteKey("airplane-mode.home-city-v2");c.reducedMotion=true;c.Open();Check(c.CurrentView==FlightSelectionView.Origin,"First-run origin");Click(c.ui04AOrigin,"City SIN_CITY");Check(c.CurrentView==FlightSelectionView.Home,"Home selection returns home");
 Click(c.ui01Mode,"FocusButton");Click(c.ui02Duration,"MinutesValue");Click(c.ui02Duration,"Digit4");Check(!c.ui02Duration.GetComponentsInChildren<Button>(true).First(b=>b.name=="DigitOK").interactable,"Invalid 4 minutes blocked");
 Click(c.ui02Duration,"DigitBack");Click(c.ui02Duration,"Digit5");Click(c.ui02Duration,"DigitOK");await Task.Delay(350);Check(c.draft.focusMinutes==5,"Minimum duration");
 Click(c.ui02Duration,"MinutesValue");Click(c.ui02Duration,"Digit7");Click(c.ui02Duration,"Digit2");Click(c.ui02Duration,"Digit0");Click(c.ui02Duration,"DigitOK");await Task.Delay(350);Check(c.draft.focusMinutes==720,"Maximum duration");
 Click(c.ui02Duration,"Q60");await Task.Delay(350);Click(c.ui03Routes,"Route0");Click(c.ui03Routes,"ContinueButton");Check(c.ui05Confirm.activeSelf&&!c.ui03Routes.activeSelf,"Confirm replaces routes");Click(c.ui05Confirm,"BackButton");Check(c.ui03Routes.activeSelf,"Back restores routes");
 c.Show(FlightSelectionView.Home);Click(c.ui01Mode,"DestinationButton");Click(c.ui04Destination,"City KUL_CITY");string route=c.draft.selectedRouteId;Click(c.ui05Confirm,"Q25");await Task.Delay(350);Check(route==c.draft.selectedRouteId,"Destination retains route");
 var panels=new[]{c.ui01Mode,c.ui02Duration,c.ui03Routes,c.ui04Destination,c.ui04AOrigin,c.ui05Confirm};
 foreach(var panel in panels){Check(panel.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>()!=null,"XR raycaster");var grab=panel.GetComponentInChildren<SpatialGrabTarget>(true);Check(grab!=null,"Grab binding");panel.SetActive(true);var original=panel.transform.position;Check(grab.BeginHandDrag(original,Quaternion.identity),"Begin grab");grab.MoveHand(original+Vector3.right*.1f,Quaternion.identity);Check(Vector3.Distance(panel.transform.position,original+Vector3.right*.1f)<.001f,"Grab moves panel");grab.EndHandDrag();panel.transform.position=original;}
 c.Recenter();c.Close();Check(!c.flightSelectionRoot.gameObject.activeSelf,"Reduced motion closes instantly");
 c.reducedMotion=false;c.Open();c.Close();await Task.Delay(300);Check(!c.flightSelectionRoot.gameObject.activeSelf,"Animated close completes");
 return "PASS 12: first Home, 4m blocked, 5m/720m, replace/back, destination preserved, 6 XR raycasters, 6 grab moves, reduced-motion and animated close";
 } finally{if(hadHome)PlayerPrefs.SetString("airplane-mode.home-city-v2",home);else PlayerPrefs.DeleteKey("airplane-mode.home-city-v2");PlayerPrefs.SetString("airplane-mode.flight-selection-draft-v2",draft);PlayerPrefs.Save();}
 }
}

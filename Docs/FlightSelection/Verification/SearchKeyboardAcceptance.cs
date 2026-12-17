using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using AirplaneMode.Flights;
using AirplaneMode.UI;
public static class SearchKeyboardAcceptance {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 public static async Task<string> Run(){
 var c=UnityEngine.Object.FindAnyObjectByType<FlightSelectionPanelController>();
 var a=c.archive;a.useTestPath=true;a.testPath=System.IO.Path.Combine(Application.temporaryCachePath,"search-keyboard-test-v1.json");a.store=new AirplaneMode.Archive.FlightArchiveStore(a.testPath);
 var home=PlayerPrefs.GetString("airplane-mode.home-city-v2","");bool had=PlayerPrefs.HasKey("airplane-mode.home-city-v2");var draft=PlayerPrefs.GetString("airplane-mode.flight-selection-draft-v2","");
 try{
 PlayerPrefs.SetString("airplane-mode.home-city-v2","SIN_CITY");c.reducedMotion=true;c.draft.originCityId="SIN_CITY";c.Open();
 c.ui01Mode.GetComponentsInChildren<Button>(true).First(b=>b.name=="DestinationButton").onClick.Invoke();
 int installed=SearchKeyboardInput.Install();Check(installed>=2,"Search field discovery");
 var field=c.ui04Destination.GetComponentInChildren<TMP_InputField>(true);var bridge=field.GetComponent<SearchKeyboardInput>();
 bridge.Open();await Task.Delay(150);
 Check(EventSystem.current.currentSelectedGameObject==field.gameObject,"Pointer/hand keyboard focus");
 Check(field.keyboardType==TouchScreenKeyboardType.Default&&field.characterValidation==TMP_InputField.CharacterValidation.None,"Unicode keyboard configuration");
 field.text="马来西亚";await Task.Delay(150);Check(field.text=="马来西亚","Chinese retained");
 int matches=c.ui04Destination.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("City "));
 Check(matches==2,"Chinese country search returns Kuala Lumpur and Penang");
 field.text="巴黎";await Task.Delay(150);Check(c.ui04Destination.GetComponentsInChildren<Button>().Count(b=>b.name=="City PAR_CITY")==1,"Chinese cross-continent search");
 return "PASS: 2 search fields, native Default keyboard configuration, click/hand focus, Chinese Unicode retained, 马来西亚→2 cities, 巴黎→Paris. Native IME candidates not tested in Editor.";
 }finally{if(had)PlayerPrefs.SetString("airplane-mode.home-city-v2",home);else PlayerPrefs.DeleteKey("airplane-mode.home-city-v2");PlayerPrefs.SetString("airplane-mode.flight-selection-draft-v2",draft);PlayerPrefs.Save();}
 }
}

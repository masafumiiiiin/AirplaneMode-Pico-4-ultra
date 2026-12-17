using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using AirplaneMode.Flights;
public static class ContinentAcceptance {
 static Button Tab(FlightSelectionPanelController c,string name)=>c.ui04Destination.GetComponentsInChildren<Button>(true).First(b=>b.name=="Tab"+name);
 static void Check(FlightSelectionPanelController c,string expected){
 var tabs=c.ui04Destination.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Tab")).ToArray();
 var selected=tabs.Where(b=>b.GetComponentInChildren<TMP_Text>(true).color.r>.9f).ToArray();
 if(selected.Length!=1||selected[0].name!="Tab"+expected||c.draft.continentId!=expected)throw new Exception("Non-exclusive continent selection");
 }
 static void Capture(GameObject panel,string name){
 var layers=panel.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t.gameObject,t=>t.gameObject.layer);foreach(var go in layers.Keys)go.layer=31;
 foreach(var group in panel.GetComponentsInChildren<CanvasGroup>())group.alpha=1;
 var goCamera=new GameObject("Continent screenshot camera");var camera=goCamera.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=.34f;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.06f,.09f);camera.transform.SetPositionAndRotation(panel.transform.position-panel.transform.forward*1.5f,panel.transform.rotation);
 var rt=new RenderTexture(900,1100,24);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(900,1100,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,900,1100),0,0);image.Apply();File.WriteAllBytes("D:/AmenUnityProject/AirplanemodeStudy/Docs/FlightSelection/Screenshots/Stage02/"+name+".png",image.EncodeToPNG());RenderTexture.active=previous;foreach(var layer in layers)layer.Key.layer=layer.Value;UnityEngine.Object.DestroyImmediate(goCamera);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
 }
 public static async Task<string> Run(){
 var c=UnityEngine.Object.FindAnyObjectByType<FlightSelectionPanelController>();
 var home=PlayerPrefs.GetString("airplane-mode.home-city-v2","");bool hadHome=PlayerPrefs.HasKey("airplane-mode.home-city-v2");var draft=PlayerPrefs.GetString("airplane-mode.flight-selection-draft-v2","");
 c.archive.useTestPath=true;c.archive.testPath=Path.Combine(Application.temporaryCachePath,"continent-acceptance-v1.json");c.archive.store=new AirplaneMode.Archive.FlightArchiveStore(c.archive.testPath);
 try{
 PlayerPrefs.SetString("airplane-mode.home-city-v2","SIN_CITY");c.reducedMotion=true;c.Open();c.ui01Mode.GetComponentsInChildren<Button>(true).First(b=>b.name=="DestinationButton").onClick.Invoke();
 Tab(c,"Asia").onClick.Invoke();await Task.Delay(100);Check(c,"Asia");Capture(c.ui04Destination,"UI04_Asia_SingleSelected_Editor");
 Tab(c,"Europe").onClick.Invoke();await Task.Delay(100);Check(c,"Europe");EventSystem.current.SetSelectedGameObject(Tab(c,"Asia").gameObject);Check(c,"Europe");Capture(c.ui04Destination,"UI04_Europe_SingleSelected_Editor");
 var search=c.ui04Destination.GetComponentInChildren<TMP_InputField>(true);search.text="巴黎";Tab(c,"Asia").onClick.Invoke();await Task.Delay(100);Check(c,"Asia");if(search.text!="")throw new Exception("Search not cleared by tab");
 if(Tab(c,"Africa").interactable)throw new Exception("Empty continent should be disabled");
 return "PASS: Asia→Europe→Asia each has exactly one selected tab; old EventSystem focus cannot highlight Asia; tab switch clears search; Africa disabled. Two Editor screenshots saved.";
 }finally{if(hadHome)PlayerPrefs.SetString("airplane-mode.home-city-v2",home);else PlayerPrefs.DeleteKey("airplane-mode.home-city-v2");PlayerPrefs.SetString("airplane-mode.flight-selection-draft-v2",draft);PlayerPrefs.Save();}
 }
}

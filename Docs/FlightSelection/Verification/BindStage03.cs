using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
public static class BindStage03 {
 public static string Run(){
 var c=UnityEngine.Object.FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include);var g=c.globeRoot.GetComponent<FlightSelectionGlobeAdapter>();
 var geo=g.GetComponent<GlobeGeographicLayers>()??Undo.AddComponent<GlobeGeographicLayers>(g.gameObject);
 geo.globe=g;geo.geographyJson=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/AirplaneMode/Data/FlightSelection/Geography/natural-earth-110m.json");
 geo.boundaryShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/AirplaneMode/Shaders/GlobeGeographicLines.shader");
 geo.surfaceVisuals=g.GetComponentsInChildren<MeshFilter>(true).Where(x=>x.name=="Earth texture beneath hologram"||x.name=="Holographic Earth overlay").ToArray();
 var xr=g.GetComponent<XRSimpleInteractable>()??Undo.AddComponent<XRSimpleInteractable>(g.gameObject);
 xr.colliders.Clear();xr.colliders.Add(g.GetComponent<GlobeSpinInput>().touchSphere);
 var input=g.GetComponent<GlobeControllerInput>()??Undo.AddComponent<GlobeControllerInput>(g.gameObject);input.globe=g;
 var recenter=c.flightSelectionRoot.GetComponentsInChildren<Button>(true).First(x=>x.name=="RecenterButton");
 var reset=c.flightSelectionRoot.GetComponentsInChildren<Button>(true).FirstOrDefault(x=>x.name=="ResetViewButton");
 if(reset==null){reset=UnityEngine.Object.Instantiate(recenter,recenter.transform.parent);Undo.RegisterCreatedObjectUndo(reset.gameObject,"Stage3 reset view");reset.name="ResetViewButton";((RectTransform)reset.transform).anchoredPosition+=new Vector2(-145,0);var t=reset.GetComponentInChildren<TMPro.TMP_Text>(true);if(t!=null)t.text="Reset view";}
 foreach(var obj in new UnityEngine.Object[]{geo,g,xr,input})EditorUtility.SetDirty(obj);
 var legacyText=reset.GetComponentInChildren<UnityEngine.UI.Text>(true);if(legacyText!=null)legacyText.text="Reset";
 ((RectTransform)reset.transform).sizeDelta=new Vector2(100,((RectTransform)reset.transform).sizeDelta.y);
 UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c.gameObject.scene);
 return "Stage3 bound; surfaces="+geo.surfaceVisuals.Length+"; source="+geo.geographyJson.name+"; XRI collider="+xr.colliders[0].name+"; existing transforms/materials retained";
 }
}

using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using AirplaneMode.Flights;
public static class Stage03FinalAudit {
 public static string Run(){
 var c=UnityEngine.Object.FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include);var g=c.globeRoot.GetComponent<FlightSelectionGlobeAdapter>();var geo=g.GetComponent<GlobeGeographicLayers>();
 string dir="D:/AmenUnityProject/AirplanemodeStudy/Docs/FlightSelection/Screenshots/Stage03";
 File.WriteAllText(Path.Combine(dir,"Inspector-Parameters.json"),"{\"controller\":"+EditorJsonUtility.ToJson(c,true)+",\"globe\":"+EditorJsonUtility.ToJson(g,true)+",\"geography\":"+EditorJsonUtility.ToJson(geo,true)+"}");
 var scene=c.gameObject.scene;int missing=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
 var messages=ShaderUtil.GetShaderMessages(geo.boundaryShader);if(missing!=0||messages.Any(m=>m.severity.ToString()=="Error"))throw new Exception("Final scene/shader audit failed");
 UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
 string result="PASS: scene="+scene.path+"; missing scripts="+missing+"; geographic shader errors=0; left yaw="+Mathf.DeltaAngle(0,c.ui04Destination.transform.localEulerAngles.y)+"; right yaw="+Mathf.DeltaAngle(0,c.ui05Confirm.transform.localEulerAngles.y)+"; geography shader serialized="+(geo.boundaryShader!=null)+"; Editor Play Mode stopped="+!EditorApplication.isPlaying;
 File.WriteAllText(Path.Combine(dir,"Stage03-FinalAudit.txt"),result);return result;
 }
}

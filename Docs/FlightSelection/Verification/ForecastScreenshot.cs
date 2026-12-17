using System.IO;
using System.Linq;
using UnityEngine;
using AirplaneMode.Flights;
public static class ForecastScreenshot {
 public static string Capture(){
 var c=Object.FindAnyObjectByType<FlightSelectionPanelController>();var panel=c.ui05Confirm;
 var layers=panel.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t.gameObject,t=>t.gameObject.layer);
 foreach(var go in layers.Keys)go.layer=31;foreach(var group in panel.GetComponentsInChildren<CanvasGroup>())group.alpha=1;
 var goCam=new GameObject("Search acceptance camera");var camera=goCam.AddComponent<Camera>();camera.cullingMask=1<<31;camera.orthographic=true;camera.orthographicSize=.34f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.06f,.09f);camera.transform.SetPositionAndRotation(panel.transform.position-panel.transform.forward*1.5f,panel.transform.rotation);
 var rt=new RenderTexture(900,1100,24);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(900,1100,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,900,1100),0,0);image.Apply();
 var path="D:/AmenUnityProject/AirplanemodeStudy/Docs/FlightSelection/Screenshots/Stage02/UI05_Confirm_Independent_Editor.png";File.WriteAllBytes(path,image.EncodeToPNG());
 RenderTexture.active=prior;camera.targetTexture=null;foreach(var layer in layers)layer.Key.layer=layer.Value;Object.DestroyImmediate(image);Object.DestroyImmediate(rt);Object.DestroyImmediate(goCam);return path;
 }
}



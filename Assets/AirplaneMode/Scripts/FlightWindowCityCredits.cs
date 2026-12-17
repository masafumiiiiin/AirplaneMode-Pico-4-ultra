using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.Cabin
{
 // Local dataset attribution only. No provider session or native credits service.
 public sealed class FlightWindowCityCredits:MonoBehaviour
 {
  Material display;RenderTexture texture;string currentText;
  public void Initialize(Material material){display=material;if(texture==null){texture=new RenderTexture(768,96,0,RenderTextureFormat.ARGB32){name="Local city attribution"};texture.Create();}display.SetTexture("_CreditsMap",texture);display.SetFloat("_ShowCityCredits",0);}
  public void SetAttribution(string text)
  {
   if(display==null||string.IsNullOrEmpty(text)||text==currentText)return;currentText=text;
   var root=new GameObject("Local attribution capture");root.transform.position=new Vector3(0,-20000,0);
   var cameraObject=new GameObject("Attribution camera");var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.stereoTargetEye=StereoTargetEyeMask.None;camera.orthographic=true;camera.orthographicSize=48;camera.aspect=8;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<28;camera.transform.position=root.transform.position+new Vector3(384,48,-10);camera.nearClipPlane=.1f;camera.farClipPlane=30;
   var canvasObject=new GameObject("Attribution canvas",typeof(RectTransform),typeof(Canvas));canvasObject.transform.SetParent(root.transform,false);var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var rect=(RectTransform)canvasObject.transform;rect.sizeDelta=new Vector2(768,96);rect.pivot=Vector2.zero;
   var textObject=new GameObject("Attribution text",typeof(RectTransform),typeof(Text));textObject.transform.SetParent(canvasObject.transform,false);var tr=(RectTransform)textObject.transform;tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=new Vector2(8,8);tr.offsetMax=new Vector2(-8,-8);var label=textObject.GetComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=24;label.alignment=TextAnchor.MiddleCenter;label.color=Color.white;label.text=text;label.raycastTarget=false;
   foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.layer=28;Canvas.ForceUpdateCanvases();camera.targetTexture=texture;camera.Render();camera.targetTexture=null;Destroy(root);Destroy(cameraObject);
  }
  public void SetVisible(bool visible){if(display!=null)display.SetFloat("_ShowCityCredits",visible?1:0);}
  void OnDestroy(){if(texture!=null){texture.Release();Destroy(texture);}}
 }
}

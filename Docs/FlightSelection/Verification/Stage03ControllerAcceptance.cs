using System;
using System.IO;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using AirplaneMode.Flights;
public static class Stage03ControllerAcceptance {
 public static string Run(){
 var g=UnityEngine.Object.FindAnyObjectByType<FlightSelectionGlobeAdapter>(FindObjectsInactive.Include);var root=g.selection.flightSelectionRoot.gameObject;bool wasActive=root.activeSelf;root.SetActive(true);var target=g.GetComponent<XRSimpleInteractable>();var input=g.GetComponent<GlobeControllerInput>();var manager=target.interactionManager;
 var left=new GameObject("Stage3 test controller left");var right=new GameObject("Stage3 test controller right");
 left.AddComponent<SphereCollider>().isTrigger=true;right.AddComponent<SphereCollider>().isTrigger=true;
 var a=left.AddComponent<XRDirectInteractor>();var b=right.AddComponent<XRDirectInteractor>();a.keepSelectedTargetValid=true;b.keepSelectedTargetValid=true;
 var update=typeof(GlobeControllerInput).GetMethod("Update",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
 var rotation=g.transform.rotation;float zoom=g.logicalZoom;
 try{
 manager.SelectEnter((IXRSelectInteractor)a,(IXRSelectInteractable)target);update.Invoke(input,null);
 if(!g.InteractionActive)throw new Exception("XRI select failed to lock city interaction");
 a.GetAttachTransform(target).rotation=Quaternion.Euler(0,15,0);update.Invoke(input,null);
 if(Quaternion.Angle(rotation,g.transform.rotation)<10)throw new Exception("controller ray/direct rotation missing");
 a.GetAttachTransform(target).position=Vector3.left*.1f;b.GetAttachTransform(target).position=Vector3.right*.1f;
 manager.SelectEnter((IXRSelectInteractor)b,(IXRSelectInteractable)target);update.Invoke(input,null);var before=g.transform.rotation;
 b.GetAttachTransform(target).position=Vector3.right*.2f;update.Invoke(input,null);
 if(g.logicalZoom<=zoom)throw new Exception("dual-controller zoom missing");
 if(Quaternion.Angle(before,g.transform.rotation)>.001f)throw new Exception("dual-controller scale also rotated");
 manager.SelectExit((IXRSelectInteractor)a,(IXRSelectInteractable)target);manager.SelectExit((IXRSelectInteractor)b,(IXRSelectInteractable)target);
 if(g.InteractionActive)throw new Exception("release did not unlock city selection");
 string result="PASS: XRI SelectEnter locks city input; controller pose rotates globe; two-controller spacing changes logical zoom without single-hand rotation; SelectExit unlocks. Synthetic Editor interactors, no hardware input validation.";
 File.WriteAllText("D:/AmenUnityProject/AirplanemodeStudy/Docs/FlightSelection/Screenshots/Stage03/Stage03-XRIResults.txt",result);return result;
 }finally{g.transform.rotation=rotation;g.SetLogicalZoom(zoom);g.SetInteraction(false);UnityEngine.Object.DestroyImmediate(left);UnityEngine.Object.DestroyImmediate(right);root.SetActive(wasActive);}
 }
}

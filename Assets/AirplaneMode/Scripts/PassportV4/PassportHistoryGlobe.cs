using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using AirplaneMode.FlightSelection;
using AirplaneMode.Flights;
namespace AirplaneMode.PassportV4
{
 public sealed class PassportHistoryGlobe:MonoBehaviour
 {
  public PassportHistoryController owner;
  public TextAsset geography;
  public Material surfaceMaterial,lineMaterial,holographicMaterial;
  public Vector3 gazeOffset=new(.40f,-.08f,1.05f);
  [Range(.1f,.4f)]public float radius=.22f;
  [Range(1,2)]public float maximumZoom=1.5f;
  public float routeLift=.035f,routeWidth=.002f,rotationPerPixel=.35f;
  [Min(.0175f)]public float routeHitRadius=.018f;
  public Color coastColor=new(.16f,.57f,.74f,.8f),idleColor=new(.26f,.65f,.8f,.6f),selectedColor=new(.95f,.77f,.44f,1);
  public GameObject visualRoot;Transform globe;GameObject routesRoot;bool dragging;Vector2 mouseLast;float zoom=1;string signature,selected;Material ownedSurface,ownedLine,ownedHologram;
  readonly Dictionary<string,LineRenderer> lines=new();
  public int RouteCount=>lines.Count;
  public void Present(PassportJourneyHistory[] rows,PassportAirportDirectory d,string id)
  {
   if(visualRoot==null)Build();bool first=!visualRoot.activeSelf;visualRoot.SetActive(true);if(first){var cam=Camera.main;var facing=Quaternion.Euler(0,cam==null?0:cam.transform.eulerAngles.y,0);Vector3 origin=cam==null?Vector3.zero:cam.transform.position;Vector3 p=origin+facing*gazeOffset;var room=UnityEngine.Object.FindAnyObjectByType<AirplaneMode.RoomSetup.RoomSurfaceProvider>();if(room?.TrackingValid==true)p.y=Mathf.Max(p.y,room.Center.y+radius+.12f);visualRoot.transform.SetPositionAndRotation(p,facing);}
   string key=string.Join("|",rows.Select(r=>r.id+":"+r.origin+":"+r.destination));if(signature!=key){signature=key;foreach(Transform t in routesRoot.transform)Destroy(t.gameObject);lines.Clear();foreach(var row in rows){var a=d.Airport(row.origin);var b=d.Airport(row.destination);if(a==null||b==null)continue;var line=Line(routesRoot.transform,"History route "+row.id,65,routeWidth,idleColor);var from=GlobeGeometry.Surface(a.latitude,a.longitude);var to=GlobeGeometry.Surface(b.latitude,b.longitude);float height=GlobeGeometry.DistanceArcHeight(from,to,.003f,routeLift);for(int i=0;i<=64;i++)line.SetPosition(i,GlobeGeometry.Arc(from,to,i/64f,radius+.001f,height));var target=line.gameObject.AddComponent<PassportHistoryRouteTarget>();target.owner=owner;target.journeyId=row.id;for(int i=0;i<16;i++){var go=new GameObject("Route hit segment");go.transform.SetParent(line.transform,false);Vector3 start=line.GetPosition(i*4),end=line.GetPosition(i*4+4),delta=end-start;go.transform.localPosition=(start+end)*.5f;if(delta.sqrMagnitude>.000001f)go.transform.localRotation=Quaternion.LookRotation(delta);var hit=go.AddComponent<CapsuleCollider>();hit.direction=2;hit.radius=routeHitRadius;hit.height=delta.magnitude+routeHitRadius*2;}target.Bind();lines[row.id]=line;
    foreach(var position in new[]{from,to}){var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);dot.name="Airport surface point";dot.transform.SetParent(line.transform,false);dot.transform.localPosition=position*(radius+.002f);dot.transform.localScale=Vector3.one*.006f;Destroy(dot.GetComponent<Collider>());dot.GetComponent<Renderer>().sharedMaterial=line.sharedMaterial;}}
   }
   foreach(var pair in lines){pair.Value.startColor=pair.Value.endColor=pair.Key==id?selectedColor:idleColor;pair.Value.widthMultiplier=routeWidth*(pair.Key==id?1.5f:1);}
   if(selected!=id&&lines.TryGetValue(id??"",out var chosen)){Vector3 mid=chosen.GetPosition(32).normalized;Vector3 toward=visualRoot.transform.InverseTransformDirection((Camera.main?.transform.position??Vector3.zero)-visualRoot.transform.position).normalized;globe.localRotation=Quaternion.FromToRotation(mid,toward);selected=id;}
  }
  public void Hide(){if(visualRoot!=null)visualRoot.SetActive(false);dragging=false;}
  LineRenderer Line(Transform parent,string name,int count,float width,Color color){var go=new GameObject(name);go.transform.SetParent(parent,false);var l=go.AddComponent<LineRenderer>();l.useWorldSpace=false;l.positionCount=count;l.widthMultiplier=width;l.sharedMaterial=ownedLine;l.startColor=l.endColor=color;return l;}
  void Build(){ownedSurface=new Material(surfaceMaterial);ownedLine=new Material(lineMaterial);visualRoot=new GameObject("Passport history globe · independent read-only history");visualRoot.transform.SetParent(transform,false);globe=new GameObject("Rotating geography and routes").transform;globe.SetParent(visualRoot.transform,false);var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.name="History globe surface";sphere.transform.SetParent(globe,false);sphere.transform.localScale=Vector3.one*radius*2;sphere.GetComponent<Renderer>().sharedMaterial=ownedSurface;
   if(holographicMaterial!=null){ownedHologram=new Material(holographicMaterial);var overlay=GameObject.CreatePrimitive(PrimitiveType.Sphere);overlay.name="History holographic overlay";overlay.transform.SetParent(globe,false);overlay.transform.localScale=Vector3.one*radius*2*1.0125f;overlay.GetComponent<Renderer>().sharedMaterial=ownedHologram;Destroy(overlay.GetComponent<Collider>());}
   var data=geography==null?null:JsonUtility.FromJson<GlobeGeographyData>(geography.text);if(data!=null&&holographicMaterial==null)foreach(var boundary in data.boundaries){if(boundary.points.Length<2)continue;var l=Line(globe,"Coastline "+boundary.countryId,boundary.points.Length,.0006f,coastColor);for(int i=0;i<boundary.points.Length;i++)l.SetPosition(i,GlobeGeometry.Surface(boundary.points[i].y,boundary.points[i].x)*(radius+.0007f));}
   for(int lat=-60;lat<=60;lat+=30){var l=Line(globe,"Latitude "+lat,73,.00025f,coastColor*.55f);for(int i=0;i<=72;i++)l.SetPosition(i,GlobeGeometry.Surface(lat,i*5-180)*(radius+.0005f));}for(int lon=-180;lon<180;lon+=30){var l=Line(globe,"Longitude "+lon,37,.00025f,coastColor*.55f);for(int i=0;i<=36;i++)l.SetPosition(i,GlobeGeometry.Surface(i*5-90,lon)*(radius+.0005f));}
   routesRoot=new GameObject("Completed journey routes");routesRoot.transform.SetParent(globe,false);var body=visualRoot.AddComponent<Rigidbody>();body.useGravity=false;body.isKinematic=true;var box=visualRoot.AddComponent<SphereCollider>();box.radius=radius;var grab=visualRoot.AddComponent<XRGrabInteractable>();grab.throwOnDetach=false;grab.selectMode=InteractableSelectMode.Multiple;grab.addDefaultGrabTransformers=false;var transformer=visualRoot.AddComponent<XRGeneralGrabTransformer>();transformer.allowTwoHandedScaling=true;transformer.clampScaling=true;transformer.minimumScaleRatio=1;transformer.maximumScaleRatio=maximumZoom;grab.AddSingleGrabTransformer(transformer);grab.AddMultipleGrabTransformer(transformer);visualRoot.SetActive(false);
  }
  void Update(){if(visualRoot==null||!visualRoot.activeSelf||Mouse.current==null||Camera.main==null)return;var mouse=Mouse.current;var ray=Camera.main.ScreenPointToRay(mouse.position.ReadValue());if(mouse.leftButton.wasPressedThisFrame){if(UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject()==true)return;var hits=Physics.RaycastAll(ray,5).OrderBy(h=>h.distance);foreach(var hit in hits){var route=hit.collider.GetComponentInParent<PassportHistoryRouteTarget>();if(route!=null){route.Press();return;}if(hit.collider.transform.IsChildOf(visualRoot.transform)){dragging=true;mouseLast=mouse.position.ReadValue();break;}}}if(dragging&&mouse.leftButton.isPressed){var current=mouse.position.ReadValue();var delta=current-mouseLast;globe.Rotate(Vector3.up,-delta.x*rotationPerPixel,Space.World);globe.Rotate(Camera.main.transform.right,delta.y*rotationPerPixel,Space.World);mouseLast=current;}if(mouse.leftButton.wasReleasedThisFrame)dragging=false;float scroll=mouse.scroll.ReadValue().y;if(Mathf.Abs(scroll)>.01f&&Physics.RaycastAll(ray,5).Any(h=>h.collider.transform.IsChildOf(visualRoot.transform))){SetZoom(visualRoot.transform.localScale.x+scroll*.001f);}}
  public void SetZoom(float value){zoom=Mathf.Clamp(value,1,maximumZoom);if(visualRoot!=null)visualRoot.transform.localScale=Vector3.one*zoom;}
  void LateUpdate(){if(visualRoot!=null&&visualRoot.activeSelf)SetZoom(visualRoot.transform.localScale.x);}
  void OnDisable()=>Hide();void OnDestroy(){if(ownedLine!=null)Destroy(ownedLine);if(ownedSurface!=null)Destroy(ownedSurface);if(ownedHologram!=null)Destroy(ownedHologram);}
 }
}


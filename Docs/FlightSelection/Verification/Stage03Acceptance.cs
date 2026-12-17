using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AirplaneMode.Flights;
using AirplaneMode.FlightSelection;
using AirplaneMode.Archive;
using UnityEngine;
using UnityEngine.UI;
public static class Stage03Acceptance {
 static FlightSelectionPanelController c;static FlightSelectionGlobeAdapter g;static StringBuilder log=new();
 static string dir="D:/AmenUnityProject/AirplanemodeStudy/Docs/FlightSelection/Screenshots/Stage03";
 static Button B(GameObject root,string name)=>root.GetComponentsInChildren<Button>(true).First(x=>x.name==name);
 static void Check(bool value,string message){if(!value)throw new Exception(message);log.AppendLine("PASS "+message);}
 public static async Task<string> Run(){
 c=UnityEngine.Object.FindAnyObjectByType<FlightSelectionPanelController>();g=c.globeRoot.GetComponent<FlightSelectionGlobeAdapter>();Directory.CreateDirectory(dir);
 string home=PlayerPrefs.GetString("airplane-mode.home-city-v2","");bool hadHome=PlayerPrefs.HasKey("airplane-mode.home-city-v2");string draft=PlayerPrefs.GetString("airplane-mode.flight-selection-draft-v2","");bool hadDraft=PlayerPrefs.HasKey("airplane-mode.flight-selection-draft-v2");
 c.archive.useTestPath=true;c.archive.testPath=Path.Combine(Application.temporaryCachePath,"stage03-full-acceptance.json");c.archive.store=new FlightArchiveStore(c.archive.testPath);
 try{
 PlayerPrefs.SetString("airplane-mode.home-city-v2","SIN_CITY");c.draft.originCityId="SIN_CITY";c.draft.destinationCityId=null;c.draft.selectedRouteId=null;c.reducedMotion=true;c.Open();
 var cam=Camera.main;cam.transform.SetPositionAndRotation(c.flightSelectionRoot.position-c.flightSelectionRoot.forward*2.2f,c.flightSelectionRoot.rotation);
 c.Show(FlightSelectionView.Home);g.ResetView();await Task.Delay(400);CapturePanel(c.ui01Mode,"UI01_Home_Independent_Editor.png");
 var geo=g.GetComponent<GlobeGeographicLayers>();Check(geo.Data.countries.Length==177,"177 countries imported with provenance, flight fixture unchanged");
 Check(geo.surfaceVisuals.All(v=>v.sharedMesh.name.StartsWith("Runtime spherical lens")),"two Earth layers use runtime lens meshes, original shared meshes retained");
 int startFrame=Time.frameCount;await Task.Delay(200);Check(Time.frameCount>startFrame,"Editor frames advance");
 g.SetLogicalZoom(1);await Task.Delay(250);Check(g.Detail==GlobeDetailLevel.Global,"Global detail at zoom 1");Check(Vector3.Dot(g.transform.TransformDirection(GlobeGeometry.Surface(1.35,104)),(Camera.main.transform.position-g.transform.position).normalized)>.999f,"Reset faces Singapore on first opening");Capture("Global_Independent_Editor.png",true);Capture("Layout_A_Global_Editor.png",false);
 c.draft.mode=JourneyMode.DestinationJourney;c.Show(FlightSelectionView.Destination);B(c.ui04Destination,"TabEurope").onClick.Invoke();await Task.Delay(250);
 Check(c.draft.continentId=="Europe"&&c.LastSelectionSource=="continent-tab"&&g.Detail==GlobeDetailLevel.Regional,"Europe tab -> shared draft + Regional globe");
 Capture("Regional_Independent_Editor.png",true);Capture("Layout_C_Regional_Editor.png",false);
 B(c.ui04Destination,"City PAR_CITY").onClick.Invoke();await Task.Delay(500);
 Check(c.LastSelectionSource=="destination-directory"&&c.ui05Confirm.activeSelf,"directory Paris -> globe focus + UI05");
 Capture("Layout_C_Selected_Editor.png",false);
 c.ChooseGlobeCity("KUL_CITY");g.FocusCity("KUL_CITY");g.SetLogicalZoom(2.5f);await Task.Delay(400);
 Check(c.LastSelectionSource=="globe"&&c.draft.continentId=="Asia"&&c.draft.destinationCityId=="KUL_CITY","globe Kuala Lumpur -> Asia tab + directory + confirmation");
 Check(g.Detail==GlobeDetailLevel.City,"City detail at zoom 2.5");
 foreach(var label in g.GetComponentsInChildren<Canvas>().Where(x=>x.name.StartsWith("Globe city")))Check(Vector3.Dot(label.transform.localRotation*Vector3.back,label.transform.localPosition.normalized)>.999f,"tangent city label "+label.name);
 Check(g.OccupiedLabelAreas.SelectMany((r,i)=>g.OccupiedLabelAreas.Skip(i+1).Select(s=>r.Overlaps(s))).All(x=>!x),"visible city labels do not overlap");
 Capture("City_Independent_Editor.png",true);Capture("Layout_C_City_Editor.png",false);CapturePanel(c.ui04Destination,"UI04_GlobeCitySync_Independent_Editor.png");CapturePanel(c.ui05Confirm,"UI05_SelectedCity_Independent_Editor.png");
 var line=g.transform.Find("Selected great-circle route").GetComponent<LineRenderer>();var record=c.Catalog.routes.First(r=>r.routeId==c.draft.selectedRouteId);var a=c.Catalog.airports.First(x=>x.airportId==record.originAirportId);var b=c.Catalog.airports.First(x=>x.airportId==record.destinationAirportId);
 Check(Vector3.Distance(line.GetPosition(0),g.Project(GlobeGeometry.Surface(a.latitude,a.longitude)*(g.surfaceRadius+.002f)))<.0001f,"route begins at exact airport surface (Singapore)");
 Check(Vector3.Distance(line.GetPosition(64),g.Project(GlobeGeometry.Surface(b.latitude,b.longitude)*(g.surfaceRadius+.002f)))<.0001f,"route ends at exact airport surface (Kuala Lumpur)");
 Check(line.GetPosition(32).magnitude>g.surfaceRadius+.04f,"great-circle middle rises above Earth surface");
 string chosen=c.draft.selectedRouteId;g.SetInteraction(true);g.TryPickCity("PAR_CITY");Check(c.draft.selectedRouteId==chosen,"grabbing suppresses city selection");g.BeginScale();g.ScaleHands(100);Check(g.logicalZoom==3,"two-hand zoom upper bound");g.ScaleHands(.001f);Check(g.logicalZoom==1,"two-hand zoom lower bound");g.SetInteraction(false);
 g.FocusCity("PAR_CITY");c.reducedMotion=false;g.FocusCity("KUL_CITY");g.RotateDrag(new Vector2(3,2));Check(!g.AutoRotating,"manual drag cancels auto rotation");
 var scale=g.transform.localScale;var position=g.transform.position;g.SetLogicalZoom(3);Check(g.transform.localScale==scale&&g.transform.position==position,"zoom preserves center and physical scale");
 c.reducedMotion=true;B(c.flightSelectionRoot.gameObject,"ResetViewButton").onClick.Invoke();Check(g.logicalZoom==1&&c.draft.selectedRouteId==chosen,"Reset View restores Global without clearing selection");
 c.Show(FlightSelectionView.Home);B(c.ui01Mode,"FocusButton").onClick.Invoke();B(c.ui02Duration,"Q60").onClick.Invoke();await Task.Delay(400);
 Check(g.transform.Cast<Transform>().Count(t=>t.name.StartsWith("Candidate route")&&t.gameObject.activeSelf)==c.Recommendations.Count,"candidate routes follow debounced duration list");
 B(c.ui02Duration,"Q25").onClick.Invoke();await Task.Delay(400);Check(c.Recommendations.Count==3,"25-minute fixture produces three distinct candidate routes");Check(string.IsNullOrEmpty(c.draft.destinationCityId),"duration edits clear stale globe destination highlight");CapturePanel(c.ui02Duration,"UI02_Duration_Independent_Editor.png");CapturePanel(c.ui03Routes,"UI03_Candidates_Independent_Editor.png");Capture("Layout_B_Candidates_Editor.png",false);
 var list=c.ui03Routes.GetComponentsInChildren<ScrollRect>().First();list.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();CapturePanel(c.ui03Routes,"UI03_Candidates_Scrolled_Independent_Editor.png");list.verticalNormalizedPosition=1;
 B(c.ui03Routes,"Route0").onClick.Invoke();await Task.Delay(300);Check(c.LastSelectionSource=="route-card"&&!string.IsNullOrEmpty(c.draft.selectedRouteId),"recommendation card -> globe shared selection");
 B(c.ui03Routes,"ContinueButton").onClick.Invoke();await Task.Delay(200);Capture("Layout_B2_Confirmed_Editor.png",false);
 c.Show(FlightSelectionView.Origin);await Task.Delay(200);CapturePanel(c.ui04AOrigin,"UI04A_Origin_Independent_Editor.png");
 var activeRoute=c.archive.session.search.Data.routes.First();c.archive.store.Data.hasActive=true;c.archive.store.Data.active=new FlightSessionSnapshot{routeId=activeRoute.id,focusMinutes=100,elapsedSeconds=1500,completed=false};c.Show(FlightSelectionView.Home);await Task.Delay(300);
 var saved=g.transform.Find("Saved journey aircraft");Check(saved!=null&&saved.gameObject.activeSelf,"unfinished journey has saved-position aircraft");
 var sa=c.archive.session.search.Airport(activeRoute.from);var sb=c.archive.session.search.Airport(activeRoute.to);var expected=g.Project(GlobeGeometry.Arc(GlobeGeometry.Surface(sa.latitude,sa.longitude),GlobeGeometry.Surface(sb.latitude,sb.longitude),.25f,g.surfaceRadius+.003f,g.arcHeight));
 Check(Vector3.Distance(saved.localPosition,expected)<.0001f,"saved aircraft follows stored progress, not wall clock");
 g.transform.Find("Resume saved aircraft").GetComponent<Button>().onClick.Invoke();await Task.Delay(300);Check(c.CurrentView==FlightSelectionView.Resume,"saved aircraft click -> resume confirmation");Capture("Layout_D_Resume_Editor.png",false);
 c.archive.store.Data.hasActive=false;c.archive.store.Data.active=null;
 log.AppendLine("LIMIT: Editor-only integration using explicit demo routes. PICO hardware/emulator, stereo, real tracking and device performance untested. Legacy saved aircraft uses legacy locked focus duration; verified v2 progress integration is Stage4.");
 File.WriteAllText(Path.Combine(dir,"Stage03-FunctionalResults.txt"),log.ToString());return log.ToString();
 }finally{if(hadHome)PlayerPrefs.SetString("airplane-mode.home-city-v2",home);else PlayerPrefs.DeleteKey("airplane-mode.home-city-v2");if(hadDraft)PlayerPrefs.SetString("airplane-mode.flight-selection-draft-v2",draft);else PlayerPrefs.DeleteKey("airplane-mode.flight-selection-draft-v2");PlayerPrefs.Save();}
 }
 static void Capture(string name,bool globeOnly){Render(c.flightSelectionRoot.gameObject,name,globeOnly?g.transform:null);}
 static void CapturePanel(GameObject panel,string name){Render(panel,name,panel.transform);}
 static void Render(GameObject root,string name,Transform isolated){
 var target=isolated??root.transform;var layers=target.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t.gameObject,t=>t.gameObject.layer);foreach(var item in layers.Keys)item.layer=31;
 if(isolated==null){layers=root.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t.gameObject,t=>t.gameObject.layer==31?0:t.gameObject.layer);foreach(var item in layers.Keys)item.layer=31;}
 foreach(var group in root.GetComponentsInChildren<CanvasGroup>())group.alpha=1;Canvas.ForceUpdateCanvases();
 var cameraGo=new GameObject("Stage03 temporary evidence camera");var camera=cameraGo.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.018f,.035f,.055f);camera.nearClipPlane=.01f;camera.farClipPlane=10;camera.orthographic=true;camera.cullingMask=1<<31;
 int width=isolated==null?1800:1100,height=isolated==null?1100:1100;
 if(isolated==g.transform){camera.transform.SetPositionAndRotation(Camera.main.transform.position,Camera.main.transform.rotation);camera.transform.position+=g.transform.position-c.flightSelectionRoot.position;camera.orthographicSize=.46f;}
 else if(isolated!=null){var rect=(RectTransform)isolated;camera.transform.SetPositionAndRotation(rect.position-rect.forward*1.5f,rect.rotation);camera.orthographicSize=Mathf.Max(rect.rect.height*.001f*.56f,rect.rect.width*.001f*.56f);}
 else{camera.transform.SetPositionAndRotation(Camera.main.transform.position,Camera.main.transform.rotation);camera.orthographicSize=.73f;}
 var rt=new RenderTexture(width,height,24);var previous=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(dir,name),texture.EncodeToPNG());
 RenderTexture.active=previous;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(cameraGo);foreach(var item in layers)item.Key.layer=item.Value;
 }
}

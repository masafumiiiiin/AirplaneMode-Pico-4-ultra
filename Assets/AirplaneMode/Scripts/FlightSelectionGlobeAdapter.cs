using System;
using System.Collections.Generic;
using System.Linq;
using AirplaneMode.FlightSelection;
using AirplaneMode.Home;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AirplaneMode.Flights
{
    public interface IGlobeAdapter
    {
        void Rotate(float degrees);
        void SetLogicalZoom(float zoom);
        void ResetView();
        void FocusCity(string cityId);
    }
    public sealed class FlightSelectionGlobeAdapter : MonoBehaviour, IGlobeAdapter
    {
        public FlightSelectionPanelController selection;
        public TMP_FontAsset font;
        public Material routeMaterial;
        [Header("Route preview aircraft / 航线演示飞机")]
        public Transform aircraftTemplate;
        [Range(.008f,.06f)] public float aircraftLength=.025f;
        [Min(1)] public float previewLapSeconds=12;
        [Header("Physical bounds / 球体显示范围")]
        public float surfaceRadius=.323f,arcHeight=.045f;
        [Tooltip("Minimum lift for a short route; Arc Height remains the maximum lift. / 短航线最小弧高，原 Arc Height 为最大值")]
        [Min(0)]public float minimumArcHeight=.004f;
        [Range(1,3)] public float logicalZoom=1;
        public float regionalEnter=1.45f,regionalExit=1.30f,cityEnter=2.25f,cityExit=2.05f;
        public int labelBudget=20;
        public float rotateSeconds=.5f;
        [Header("Labels / 标签")]
        public float labelFadeSeconds=.15f;
        [Tooltip("Legacy label size used if the GlobeCityPanel prefab is unavailable.")]
        public Vector2 labelScreenSize=new(100,30);
        [SerializeField] Color pinnedCityLabelColor = new(1f, .84f, .53f);
        [Min(.1f)] public float labelReferenceDistance=1.5f;
        public Vector2 labelScaleLimits=new(.8f,1.6f);
        public float dragDegreesPerPixel=.35f;
        public float handDegreesPerMetre=500;
        public Color candidateColor=new(.35f,.65f,.8f,.3f);
        [Header("Search route visibility / 搜索航线可见度")]
        [Min(.0001f)]public float searchRouteWidth=.0035f;
        [Min(0)]public float searchRouteBrightness=2f;
        [Range(0,1)]public float searchRouteOpacity=.9f;
        MaterialPropertyBlock candidateProperties;
        public float routeDrawSeconds=.4f;
        public bool InteractionActive {get;private set;}
        public bool AutoRotating=>autoRotating;
        public Vector3 LensAxis=>Camera.main==null?Vector3.back:transform.InverseTransformDirection((Camera.main.transform.position-transform.position).normalized);
        public Vector3 Project(Vector3 point)=>GlobeGeometry.Lens(point,LensAxis,logicalZoom);
        public readonly List<Rect> OccupiedLabelAreas=new();
        public GlobeDetailLevel Detail {get;private set;}
        public event Action<string> CityPicked;
        const string CityPanelResource = "FlightSelection/GlobeCityPanel";
        static readonly Vector3 LegacyCityPanelScale = Vector3.one * .00065f;

        readonly Dictionary<string,GameObject> labels=new();
        GameObject cityPanelPrefab;
        Vector3 cityPanelScale = LegacyCityPanelScale;
        Color cityPanelTextColor = Color.white;
        LineRenderer route;
        RouteCatalogData catalog;
        IReadOnlyList<RouteRecord> observedRecommendations;
        string observedRoute,observedOrigin;
        Quaternion targetRotation;
        bool autoRotating;
        float zoomAtGrab=1;
        Transform aircraft;
        Vector3 routeStart,routeEnd;
        float previewTime;
        float drawn;
        readonly List<LineRenderer> candidates=new();
        readonly Dictionary<string,LineRenderer> leaders=new();
        LineRenderer savedRoute;
        Transform savedAircraft;
        Button savedButton;
        Vector3 savedDirection;
        public int VisibleCityLabels {get;private set;}
        void Awake()
        {
            cityPanelPrefab = Resources.Load<GameObject>(CityPanelResource);
            if (cityPanelPrefab != null)
            {
                cityPanelScale = cityPanelPrefab.transform.localScale;
                cityPanelTextColor = cityPanelPrefab.GetComponentInChildren<TMP_Text>(true).color;
            }
            candidateProperties=new MaterialPropertyBlock();
            route=new GameObject("Selected great-circle route").AddComponent<LineRenderer>();
            route.transform.SetParent(transform,false);route.useWorldSpace=false;
            route.widthMultiplier=.0025f;route.sharedMaterial=routeMaterial;route.positionCount=0;
            targetRotation=transform.localRotation;
            if(selection!=null)selection.SelectionChanged+=OnSelection;
        }
        void OnDestroy(){if(selection!=null)selection.SelectionChanged-=OnSelection;}
        void OnSelection(string source)
        {
            // A search can be submitted in the same frame that the root is opened.
            // Resolve the catalog here rather than waiting for the first Update.
            if(catalog!=selection.Catalog){catalog=selection.Catalog;BuildLabels();}
            if(selection.draft.mode==JourneyMode.DestinationJourney||selection.draft.focusAnyOrigin)BuildLabels();
            DrawRoute();
            if(source=="search-results"&&string.IsNullOrEmpty(selection.draft.selectedRouteId))FocusSearchResults();
            else if(source=="continent-tab")FocusContinent(selection.draft.continentId);
            else if(source=="origin-panel"||(source=="data-refresh"&&string.IsNullOrEmpty(selection.draft.selectedRouteId)))FocusCity(selection.GlobeOriginCityId);
            else FocusRoute();
        }
        void Update()
        {
            logicalZoom=GlobeGeometry.ClampZoom(logicalZoom);
            if(selection==null)return;
            if(catalog!=selection.Catalog)
            {
                catalog=selection.Catalog;BuildLabels();DrawRoute();
            }
            if(observedRecommendations!=selection.Recommendations)BuildLabels();
            if(observedRoute!=selection.draft.selectedRouteId||observedOrigin!=selection.GlobeOriginCityId)DrawRoute();
            if(autoRotating)
            {
                transform.localRotation=Quaternion.Slerp(transform.localRotation,targetRotation,
                    1-Mathf.Exp(-Time.unscaledDeltaTime*6/Mathf.Max(.01f,rotateSeconds)));
                if(Quaternion.Angle(transform.localRotation,targetRotation)<.1f)autoRotating=false;
            }
            Detail=GlobeGeometry.Detail(logicalZoom,Detail,regionalEnter,regionalExit,cityEnter,cityExit);
            route.gameObject.SetActive(selection.CurrentView!=FlightSelectionView.Home&&selection.CurrentView!=FlightSelectionView.Resume&&selection.CurrentView!=FlightSelectionView.SavedJourneys);
            UpdateCandidates();UpdateSavedJourney();
            if(aircraft!=null)aircraft.gameObject.SetActive(route.gameObject.activeSelf&&route.positionCount>1);
            if(route.positionCount>1)
            {
                drawn=selection.reducedMotion?1:Mathf.MoveTowards(drawn,1,Time.unscaledDeltaTime/Mathf.Max(.01f,routeDrawSeconds));
                for(int i=0;i<65;i++)route.SetPosition(i,Project(RouteArc(routeStart,routeEnd,i/64f*drawn,surfaceRadius+.002f,arcHeight)));
            }
            if(aircraft!=null && route.positionCount>1)
            {
                previewTime+=Time.unscaledDeltaTime;
                float t=Mathf.Repeat(previewTime/Mathf.Max(1,previewLapSeconds),1f);
                t*=drawn;
                var point=Project(RouteArc(routeStart,routeEnd,t,surfaceRadius+.002f,arcHeight));
                float before=Mathf.Max(0,t-.002f),after=Mathf.Min(1,t+.002f);
                var tangent=Project(RouteArc(routeStart,routeEnd,after,surfaceRadius+.002f,arcHeight))-
                    Project(RouteArc(routeStart,routeEnd,before,surfaceRadius+.002f,arcHeight));
                aircraft.localPosition=point;
                if(tangent.sqrMagnitude>.00000001f)aircraft.localRotation=Quaternion.LookRotation(tangent.normalized,point.normalized);
            }
            int shown=0;var camera=Camera.main;OccupiedLabelAreas.Clear();bool planeReserved=false;
            foreach(var entry in labels.OrderByDescending(x=>x.Key==selection.draft.destinationCityId?4:x.Key==selection.GlobeOriginCityId?3:selection.Recommendations.Any(r=>CityFor(r.destinationAirportId)==x.Key)?1:0))
            {
                var city=selection.City(entry.Key);
                entry.Value.transform.localPosition=Project(GlobeGeometry.Surface(city.latitude,city.longitude)*(surfaceRadius+.012f));
                FaceCityLabel(entry.Value.transform,camera);
                if(camera!=null)entry.Value.transform.localScale=cityPanelScale*LabelScale(camera,entry.Value.transform.position);
                Vector3 anchorPoint=entry.Value.transform.localPosition;
                bool pinned=entry.Key==selection.GlobeOriginCityId||entry.Key==selection.draft.destinationCityId;
                if(!pinned&&!planeReserved&&savedButton!=null&&savedButton.gameObject.activeSelf){OccupiedLabelAreas.Add(LabelArea(savedButton.transform,camera));planeReserved=true;}
                bool candidate=selection.Recommendations.Any(r=>CityFor(r.destinationAirportId)==entry.Key||selection.draft.focusAnyOrigin&&CityFor(r.originAirportId)==entry.Key);
                bool allowed=selection.CurrentView!=FlightSelectionView.FocusList||candidate||pinned;
                if(selection.CurrentView==FlightSelectionView.Resume)
                {
                    var snapshot=selection.archive?.store?.Data.active;
                    var saved=selection.archive?.session?.search?.Data?.routes.FirstOrDefault(r=>r.id==snapshot?.routeId);
                    allowed=saved!=null&&(CityFor(saved.from)==entry.Key||CityFor(saved.to)==entry.Key);
                }
                var outward=(entry.Value.transform.position-transform.position).normalized;
                bool front=camera!=null&&Vector3.Dot(outward,(camera.transform.position-transform.position).normalized)>.1f;
                var screen=camera==null?Vector3.zero:camera.WorldToScreenPoint(entry.Value.transform.position);
                var area=LabelArea(entry.Value.transform,camera);
                bool overlaps=OccupiedLabelAreas.Any(r=>r.Overlaps(area));
                if(pinned&&front&&overlaps&&camera!=null)
                {
                    var anchor=entry.Value.transform.localPosition;
                    for(int attempt=1;attempt<=6&&overlaps;attempt++)
                    {
                        // Stagger only the label, never the airport/route coordinates.
                        float distance=Vector3.Distance(camera.transform.position,entry.Value.transform.position);
                        float pixelsToMetres=2*distance*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)/Mathf.Max(1,camera.pixelHeight);
                        var shifted=anchor+transform.InverseTransformDirection(camera.transform.up)*(area.height+3)*pixelsToMetres*attempt;
                        entry.Value.transform.localPosition=shifted.normalized*anchor.magnitude;
                        FaceCityLabel(entry.Value.transform,camera);
                        screen=camera.WorldToScreenPoint(entry.Value.transform.position);area=LabelArea(entry.Value.transform,camera);overlaps=OccupiedLabelAreas.Any(r=>r.Overlaps(area));
                    }
                }
                bool visible=front&&allowed&&screen.z>0&&!overlaps&&(pinned||shown<labelBudget)&&
                    (Detail!=GlobeDetailLevel.Global||pinned||candidate);
                var group=entry.Value.GetComponent<CanvasGroup>();
                group.alpha=selection.reducedMotion?(visible?1:0):Mathf.MoveTowards(group.alpha,visible?1:0,Time.unscaledDeltaTime/Mathf.Max(.01f,labelFadeSeconds));
                group.blocksRaycasts=visible&&!InteractionActive;entry.Value.GetComponent<Collider>().enabled=visible&&!InteractionActive;
                entry.Value.GetComponent<Canvas>().enabled=group.alpha>.001f;
                if(visible){shown++;OccupiedLabelAreas.Add(area);}
                if(pinned&&!leaders.ContainsKey(entry.Key))leaders.Add(entry.Key,NewLine("City anchor leader · "+entry.Key,.0007f));
                if(leaders.TryGetValue(entry.Key,out var leader))
                {
                    leader.gameObject.SetActive(visible&&pinned);leader.positionCount=2;leader.SetPosition(0,anchorPoint);leader.SetPosition(1,entry.Value.transform.localPosition);
                }
                // Keep the UI plane tangent to the globe. Its visible (-Z) side faces outward;
                // geographic north projected onto the tangent plane keeps the lettering upright.
                FaceCityLabel(entry.Value.transform,camera);
                entry.Value.GetComponentInChildren<TMP_Text>().color=pinned?pinnedCityLabelColor:cityPanelTextColor;
            }
            VisibleCityLabels=shown;
            SyncRouteHit(route,observedRoute,route.gameObject.activeSelf&&route.positionCount>1);
            if(!planeReserved&&savedButton!=null&&savedButton.gameObject.activeSelf)OccupiedLabelAreas.Add(LabelArea(savedButton.transform,camera));
        }
        string CityFor(string airport)=>selection.CityOfAirport(airport);
        void SyncRouteHit(LineRenderer line,string id,bool enabled)
        {
            var target=line.GetComponent<GlobeRouteClickTarget>();if(target==null)target=line.gameObject.AddComponent<GlobeRouteClickTarget>();target.globe=this;
            target.Sync(line,id,enabled&&!InteractionActive&&(selection.CurrentView==FlightSelectionView.FocusList||selection.CurrentView==FlightSelectionView.Destination));
        }
        static void FaceCityLabel(Transform label,Camera camera)
        {
            if(camera!=null)label.rotation=GlobeGeometry.UprightLabelRotation(label.position,camera.transform.position,camera.transform.forward);
        }
        public float LabelScale(Camera camera,Vector3 point)=>Mathf.Clamp(Vector3.Distance(camera.transform.position,point)/Mathf.Max(.1f,labelReferenceDistance),labelScaleLimits.x,labelScaleLimits.y);
        static Rect LabelArea(Transform label,Camera camera)
        {
            if(camera==null)return new Rect();var corners=new Vector3[4];((RectTransform)label).GetWorldCorners(corners);
            Vector2 min=Vector2.positiveInfinity,max=Vector2.negativeInfinity;
            foreach(var corner in corners){Vector2 p=camera.WorldToScreenPoint(corner);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            return Rect.MinMaxRect(min.x-2,min.y-2,max.x+2,max.y+2);
        }
        void BuildLabels()
        {
            observedRecommendations=selection.Recommendations;
            foreach(var item in labels.Values)if(item!=null)Destroy(item);labels.Clear();foreach(var line in leaders.Values)if(line!=null)Destroy(line.gameObject);leaders.Clear();
            if(catalog==null)return;
            var reachableCities=selection.draft.mode==JourneyMode.DestinationJourney||selection.draft.mode==JourneyMode.FocusFlight&&selection.draft.focusAnyOrigin?
                new HashSet<string>(selection.Recommendations.SelectMany(r=>new[]{CityFor(r.originAirportId),CityFor(r.destinationAirportId)})):
                new HashSet<string>(catalog.routes.Where(r=>CityFor(r.originAirportId)==selection.GlobeOriginCityId).Select(r=>CityFor(r.destinationAirportId)));
            foreach(var city in catalog.cities)
            {
                bool reachable=reachableCities.Contains(city.cityId);
                if(!reachable&&city.cityId!=selection.GlobeOriginCityId)continue;
                labels.Add(city.cityId, CreateCityPanel(city));
            }
        }

        GameObject CreateCityPanel(CityRecord city)
        {
            var panel = cityPanelPrefab != null ? Instantiate(cityPanelPrefab, transform, false) : CreateLegacyCityPanel();
            panel.name = "CityPanel " + city.cityId;
            var rect = (RectTransform)panel.transform;
            rect.localPosition = GlobeGeometry.Surface(city.latitude, city.longitude) * (surfaceRadius + .012f);
            rect.localScale = cityPanelScale;
            panel.GetComponent<Canvas>().worldCamera = Camera.main;

            var label = panel.GetComponentInChildren<TMP_Text>(true);
            label.text = city.name;
            var button = panel.GetComponent<Button>();
            button.onClick.AddListener(() => TryPickCity(city.cityId));

            var hitbox = panel.GetComponent<BoxCollider>();
            hitbox.size = new Vector3(rect.rect.width, rect.rect.height, hitbox.size.z);
            return panel;
        }

        GameObject CreateLegacyCityPanel()
        {
            var panel = new GameObject("CityPanel", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            panel.transform.SetParent(transform, false);
            ((RectTransform)panel.transform).sizeDelta = labelScreenSize * 1.5f;
            panel.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            panel.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();

            var background = panel.AddComponent<Image>();
            background.color = new Color(.04f, .12f, .22f, .9f);
            var button = panel.AddComponent<Button>();
            button.targetGraphic = background;

            var label = new GameObject("CityName", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(panel.transform, false);
            label.rectTransform.sizeDelta = new Vector2(145, 43);
            label.font = font;
            label.fontSize = 20;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            panel.AddComponent<BoxCollider>().size = new Vector3(150, 45, 8);
            panel.AddComponent<HandPressTarget>().button = button;
            return panel;
        }

        void DrawRoute()
        {
            observedRoute=selection.draft.selectedRouteId;
            if(observedOrigin!=selection.GlobeOriginCityId){observedOrigin=selection.GlobeOriginCityId;BuildLabels();}
            var record=catalog?.routes.FirstOrDefault(r=>r.routeId==observedRoute);
            if(record==null){route.positionCount=0;if(aircraft!=null)aircraft.gameObject.SetActive(false);return;}
            var a=catalog.airports.First(x=>x.airportId==record.originAirportId);
            var b=catalog.airports.First(x=>x.airportId==record.destinationAirportId);
            routeStart=GlobeGeometry.Surface(a.latitude,a.longitude);routeEnd=GlobeGeometry.Surface(b.latitude,b.longitude);
            previewTime=0;
            drawn=0;
            EnsureAircraft();
            if(aircraft!=null)aircraft.gameObject.SetActive(true);
            route.positionCount=65;
            for(int i=0;i<65;i++)route.SetPosition(i,RouteArc(GlobeGeometry.Surface(a.latitude,a.longitude),
                GlobeGeometry.Surface(b.latitude,b.longitude),i/64f,surfaceRadius+.002f,arcHeight));
        }
        public void TryPickCity(string id){if(InteractionActive)return;selection.ChooseGlobeCity(id);CityPicked?.Invoke(id);}
        public void SetInteraction(bool active){InteractionActive=active;if(active)autoRotating=false;}
        public void RotateDrag(Vector2 degrees){autoRotating=false;var up=transform.parent==null?Vector3.up:transform.parent.up;transform.Rotate(up,degrees.x,Space.World);if(Camera.main!=null)transform.Rotate(Camera.main.transform.right,-degrees.y,Space.World);}
        LineRenderer NewLine(string name,float width)
        {
            var line=new GameObject(name).AddComponent<LineRenderer>();line.transform.SetParent(transform,false);line.useWorldSpace=false;line.sharedMaterial=routeMaterial;line.widthMultiplier=width;line.numCapVertices=3;return line;
        }
        void UpdateCandidates()
        {
            bool show=(selection.CurrentView==FlightSelectionView.FocusList||selection.CurrentView==FlightSelectionView.Destination&&selection.draft.locationSearched)&&string.IsNullOrEmpty(selection.draft.selectedRouteId);
            while(candidates.Count<selection.Recommendations.Count)candidates.Add(NewLine("Candidate route · "+candidates.Count,.0012f));
            for(int i=0;i<candidates.Count;i++)
            {
                var line=candidates[i];bool active=show&&i<selection.Recommendations.Count&&selection.Recommendations[i].routeId!=observedRoute;line.gameObject.SetActive(active);if(!active)continue;
                var r=selection.Recommendations[i];var a=catalog.airports.First(x=>x.airportId==r.originAirportId);var b=catalog.airports.First(x=>x.airportId==r.destinationAirportId);
                line.widthMultiplier=searchRouteWidth;
                var color=candidateColor*searchRouteBrightness;color.a=searchRouteOpacity;candidateProperties.SetColor("_BaseColor",color);line.SetPropertyBlock(candidateProperties);
                line.startColor=line.endColor=candidateColor;line.positionCount=65;
                for(int j=0;j<65;j++)line.SetPosition(j,Project(RouteArc(GlobeGeometry.Surface(a.latitude,a.longitude),GlobeGeometry.Surface(b.latitude,b.longitude),j/64f,surfaceRadius+.002f,arcHeight)));
                SyncRouteHit(line,r.routeId,true);
            }
        }
        void UpdateSavedJourney()
        {
            var active=selection.archive?.store?.Data.active;var search=selection.archive?.session?.search;
            var verified=selection.GetComponent<VerifiedJourneyCoordinator>();
            var pending=verified?.SelectedPending??verified?.PendingJourneys.FirstOrDefault(j=>j.route!=null&&!j.needsRouteResolution&&j.simulationTargetSeconds>0);
            bool browsing=selection.CurrentView==FlightSelectionView.Home||selection.CurrentView==FlightSelectionView.Resume||selection.CurrentView==FlightSelectionView.SavedJourneys;
            bool visible=(selection.CurrentView==FlightSelectionView.Home||selection.CurrentView==FlightSelectionView.Resume)&&selection.archive?.store?.Data.hasActive==true&&active!=null&&!active.completed&&search?.Data!=null;
            var record=visible?search.Data.routes.FirstOrDefault(r=>r.id==active.routeId):null;
            if(browsing&&pending?.route!=null)record=new FlightRouteSample{from=pending.route.originAirportId,to=pending.route.destinationAirportId};
            if(record==null){if(savedRoute!=null)savedRoute.gameObject.SetActive(false);if(savedAircraft!=null)savedAircraft.gameObject.SetActive(false);if(savedButton!=null)savedButton.gameObject.SetActive(false);return;}
            var a=search.Airport(record.from);var b=search.Airport(record.to);if(a==null||b==null)return;
            if(savedRoute==null)savedRoute=NewLine("Saved journey · progress route",.002f);
            savedRoute.gameObject.SetActive(true);savedRoute.positionCount=65;
            var from=GlobeGeometry.Surface(a.latitude,a.longitude);var to=GlobeGeometry.Surface(b.latitude,b.longitude);
            for(int i=0;i<65;i++)savedRoute.SetPosition(i,Project(RouteArc(from,to,i/64f,surfaceRadius+.003f,arcHeight)));
            if(savedAircraft==null)
            {
                EnsureAircraft();if(aircraft==null)return;savedAircraft=Instantiate(aircraft,transform);savedAircraft.name="Saved journey aircraft";
                var go=new GameObject("Resume saved aircraft",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(Image),typeof(Button));go.transform.SetParent(transform,false);go.transform.localScale=Vector3.one*.01f;
                ((RectTransform)go.transform).sizeDelta=new Vector2(6,6);go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;go.GetComponent<Canvas>().worldCamera=Camera.main;
                go.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();go.GetComponent<Image>().color=new Color(1,1,1,.001f);
                savedButton=go.GetComponent<Button>();savedButton.onClick.AddListener(()=>{if(InteractionActive)return;var coordinator=selection.GetComponent<VerifiedJourneyCoordinator>();var journey=coordinator?.SelectedPending??coordinator?.PendingJourneys.FirstOrDefault(j=>j.route!=null&&!j.needsRouteResolution&&j.simulationTargetSeconds>0);if(journey!=null)coordinator.SelectPending(journey.journeyId);else selection.OpenSavedJourney();FocusSavedAircraft();});
                var box=go.AddComponent<BoxCollider>();box.size=new Vector3(6,6,2);go.AddComponent<HandPressTarget>().button=savedButton;
            }
            savedAircraft.gameObject.SetActive(true);
            float progress=pending?.route!=null?Mathf.Clamp01((float)(pending.accumulatedFocusSeconds/Math.Max(1,pending.simulationTargetSeconds))):Mathf.Clamp01(active.elapsedSeconds/Mathf.Max(1,active.focusMinutes*60));
            savedDirection=RouteArc(from,to,progress,1,0).normalized;
            var p=Project(RouteArc(from,to,progress,surfaceRadius+.003f,arcHeight));var q=Project(RouteArc(from,to,Mathf.Clamp01(progress+.001f),surfaceRadius+.003f,arcHeight));
            if(progress>=.999f)q=p+(p-Project(RouteArc(from,to,.998f,surfaceRadius+.003f,arcHeight)));
            savedAircraft.localPosition=p;savedAircraft.localRotation=Quaternion.LookRotation((q-p).normalized,p.normalized);
            savedButton.transform.localPosition=p;savedButton.transform.localRotation=GlobeGeometry.TangentLabelRotation(p);
            bool front=Camera.main!=null&&Vector3.Dot(transform.TransformDirection(p.normalized),(Camera.main.transform.position-savedAircraft.position).normalized)>0;
            savedButton.gameObject.SetActive(front);
            savedButton.interactable=!InteractionActive;
        }
        public void FocusSavedAircraft(){if(savedAircraft!=null)FocusDirection(savedDirection);}
        void FocusSearchResults()
        {
            if(catalog==null||selection.Recommendations.Count==0)return;
            Vector3 sum=Vector3.zero;
            foreach(var r in selection.Recommendations){var a=catalog.airports.First(x=>x.airportId==r.originAirportId);var b=catalog.airports.First(x=>x.airportId==r.destinationAirportId);sum+=GlobeGeometry.Arc(GlobeGeometry.Surface(a.latitude,a.longitude),GlobeGeometry.Surface(b.latitude,b.longitude),.5f,1,0);}
            SetLogicalZoom(1);if(sum.sqrMagnitude>.00001f)FocusDirection(sum.normalized);
        }
        public void FocusContinent(string id)
        {
            if (string.IsNullOrEmpty(id) || id == "All")
            {
                SetLogicalZoom(1);
                return;
            }
            Vector2 location=id switch{"Europe"=>new Vector2(52,18),"Africa"=>new Vector2(3,20),"Americas"=>new Vector2(15,-92),"Oceania"=>new Vector2(-25,135),_=>new Vector2(34,90)};
            SetLogicalZoom(1.65f);FocusDirection(GlobeGeometry.Surface(location.x,location.y));
        }
        void FocusRoute()
        {
            if(route.positionCount<2){FocusCity(selection.draft.destinationCityId);return;}
            float angle=Vector3.Angle(routeStart,routeEnd);SetLogicalZoom(angle<20?2.4f:angle<60?1.65f:1);
            FocusDirection(RouteArc(routeStart,routeEnd,.5f,1,0).normalized);
        }
        public float HeightForRoute(Vector3 from,Vector3 to)=>GlobeGeometry.DistanceArcHeight(from,to,minimumArcHeight,arcHeight);
        Vector3 RouteArc(Vector3 from,Vector3 to,float t,float radius,float maximumHeight)=>GlobeGeometry.Arc(from,to,t,radius,GlobeGeometry.DistanceArcHeight(from,to,minimumArcHeight,maximumHeight));
        void FocusDirection(Vector3 direction)
        {
            if(Camera.main==null)return;
            var desired=transform.parent==null?(Camera.main.transform.position-transform.position).normalized:transform.parent.InverseTransformDirection((Camera.main.transform.position-transform.position).normalized);
            targetRotation=Quaternion.FromToRotation(direction,desired);autoRotating=true;
            if(selection.reducedMotion){transform.localRotation=targetRotation;autoRotating=false;}
        }
        void EnsureAircraft()
        {
            if(aircraft!=null||aircraftTemplate==null)return;
            aircraft=Instantiate(aircraftTemplate,transform);
            aircraft.name="Route aircraft · model only";aircraft.localPosition=Vector3.zero;aircraft.localRotation=Quaternion.identity;
            aircraft.gameObject.SetActive(true);
            foreach(var component in aircraft.GetComponentsInChildren<MonoBehaviour>(true))component.enabled=false;
            foreach(var collider in aircraft.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            var rootRenderer=aircraft.GetComponent<Renderer>();
            if(rootRenderer!=null)rootRenderer.enabled=false;
            foreach(var child in aircraft.GetComponentsInChildren<Transform>(true))
                if(child.name.IndexOf("plinth",StringComparison.OrdinalIgnoreCase)>=0||
                    child.name.IndexOf("support",StringComparison.OrdinalIgnoreCase)>=0)
                    child.gameObject.SetActive(false);
            var renderers=aircraft.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&r.gameObject.activeSelf).ToArray();
            if(renderers.Length==0)return;
            var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            Vector3 modelCenter=aircraft.InverseTransformPoint(bounds.center);
            foreach(Transform child in aircraft)child.localPosition-=modelCenter;
            float size=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            if(size>.00001f)aircraft.localScale*=aircraftLength/size;
        }
        public void Rotate(float degrees){autoRotating=false;transform.Rotate(Vector3.up,degrees,Space.Self);}
        public void BeginScale(){zoomAtGrab=logicalZoom;autoRotating=false;}
        public void ScaleHands(float ratio)=>SetLogicalZoom(zoomAtGrab*ratio);
        void OnValidate(){logicalZoom=GlobeGeometry.ClampZoom(logicalZoom);}
        public void SetLogicalZoom(float zoom){logicalZoom=GlobeGeometry.ClampZoom(zoom);}
        public void ResetView(){SetLogicalZoom(1);if(selection.draft.mode==JourneyMode.FocusFlight&&selection.draft.focusAnyOrigin&&string.IsNullOrEmpty(selection.draft.selectedRouteId))FocusSearchResults();else FocusCity(selection.GlobeOriginCityId);}
        public void FocusCity(string cityId)
        {
            var city=(selection.Catalog??catalog)?.cities.FirstOrDefault(c=>c.cityId==cityId);if(city==null||Camera.main==null)return;
            FocusDirection(GlobeGeometry.Surface(city.latitude,city.longitude));
        }
    }
}

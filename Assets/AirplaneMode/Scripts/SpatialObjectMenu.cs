using AirplaneMode.RoomSetup;
using AirplaneMode.Archive;
using AirplaneMode.PassportV4;
using AirplaneMode.Flights;
using AirplaneMode.Cabin;
using AirplaneMode.UI;
using AirplaneMode.CheckIn;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirplaneMode.Home
{
    public sealed class SpatialObjectMenu : MonoBehaviour
    {
        public DeskPlacementManager placement;
        public RoomSurfaceProvider surface;
        public SpatialHomeCard card;
        public FlightArchiveController archive;
        public PassportShellController passportShell;
        public SpatialMenuItem[] items;
        public FlightSessionManager flightSession;
        public Canvas roomSetupCanvas;
        public bool editorAutoConfirm = true;
        [Tooltip("Room Setup completion scan duration for the five physical menu models.")]
        [Range(.1f,3f)] public float objectScanSeconds=.75f;
        [Tooltip("Room Setup completion scan color.")] public Color objectScanColor=new(.1f,.82f,1f,.75f);
        bool shown;
        bool kioskReady;
        bool studyModelsVisible;
        public bool StudyModelsVisible => studyModelsVisible;
        public void SetStudyModelsVisible(bool visible) { studyModelsVisible = visible; Refresh(); }
        JourneyState observedState;
        BoardingFlowMode observedFlow;

        void Start()
        {
            if (flightSession == null) flightSession = FindAnyObjectByType<FlightSessionManager>();
            kioskReady = flightSession != null && flightSession.ConfirmationCurrent;
            observedState = flightSession == null ? JourneyState.Home : flightSession.state;
            observedFlow = flightSession == null ? BoardingFlowMode.FullCheckIn : flightSession.flowMode;
            if (placement != null) placement.Changed += Refresh;
#if UNITY_EDITOR
            if (editorAutoConfirm && surface != null && placement != null)
            {
                surface.UseVirtualFallback("Stage 02 Editor preview");
                placement.ConfirmSurface();
            }
#endif
            Refresh();
        }

        void OnDestroy() { if (placement != null) placement.Changed -= Refresh; }

        void Update()
        {
            bool ready = flightSession != null && flightSession.ConfirmationCurrent;
            JourneyState state = flightSession == null ? JourneyState.Home : flightSession.state;
            BoardingFlowMode flow = flightSession == null ? BoardingFlowMode.FullCheckIn : flightSession.flowMode;
            if (ready != kioskReady || state != observedState || flow != observedFlow)
            { kioskReady = ready; observedState = state; observedFlow = flow; Refresh(); }
#if UNITY_EDITOR
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            var camera = Camera.main;
            if (camera == null) return;
            var ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
            var hits=Physics.RaycastAll(ray,5f);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var coverHit in hits)
            {
                var coverTouch=coverHit.collider.GetComponent<PassportCoverTouch>();
                if(coverTouch!=null){coverTouch.Touch();return;}
            }
            if (hits.Length>0)
            {
                var hit=hits[0];
                if (!shown) return;
                var route = hit.collider.GetComponentInParent<RoutePickTarget>();
                if (route != null) { route.Activate(); return; }
                var item = hit.collider.GetComponentInParent<SpatialMenuItem>();
                if (item != null) Select(item);
            }
#endif
        }

        public void Select(SpatialMenuItem item)
        {
            if (!shown || item == null) return;
            foreach (var other in items) if (other != null) other.SetHover(other == item);
            if (item.kind == HomeObjectKind.Passport || item.kind == HomeObjectKind.Collection)
            {
                var shell = passportShell != null ? passportShell :
                    FindAnyObjectByType<PassportShellController>(FindObjectsInactive.Include);
                if (shell != null)
                {
                    if (item.kind == HomeObjectKind.Passport) shell.Toggle();
                    else if (!shell.IsOpen || shell.Current != PassportPage.T02) shell.OpenAt(PassportPage.T02);
                    card?.Hide();
                    return;
                }
            }
            if (item.kind == HomeObjectKind.CheckIn && archive != null && archive.cabin != null)
            {
                var checkIn = archive.cabin.checkIn;
                if (checkIn == null || !checkIn.Show()) archive.cabin.flightSearch?.Show();
                return;
            }
            if(item.kind==HomeObjectKind.Globe){
                var selection=FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include);
                if(selection!=null){selection.ToggleJourneyFlow();card?.Hide();return;}
            }
            if (card != null) card.Show(item);
        }

        public void Refresh()
        {
            shown = placement != null && placement.Confirmed && placement.LayoutValid;
            if (items != null)
                foreach (var item in items)
                {
                    if (item == null) continue;
                    bool studying = flightSession != null && flightSession.state == JourneyState.InFlight;
                    bool visible = shown && (item.kind != HomeObjectKind.CheckIn ||
                        (!studying && kioskReady && flightSession.flowMode == BoardingFlowMode.FullCheckIn)) &&
                        (!studying || studyModelsVisible || item.kind==HomeObjectKind.Passport);
                    bool wasVisible = item.gameObject.activeSelf;
                    item.gameObject.SetActive(visible);
                    if (visible) item.SnapToSlot();
                    if (visible && !wasVisible)
                    {
                        var model=item.modelRoot!=null?item.modelRoot:item.transform;
                        var scan=model.GetComponent<ModelScanReveal>();
                        if(scan==null)scan=model.gameObject.AddComponent<ModelScanReveal>();
                        scan.duration=Mathf.Max(.1f,objectScanSeconds);
                        scan.scanColor=objectScanColor;
                        scan.Begin();
                    }
                }
            if (!shown && card != null) card.Hide();
            if (roomSetupCanvas != null) roomSetupCanvas.gameObject.SetActive(!shown);
            // Keep transforms as placement anchors; hide every visual/collider after models appear.
            if(placement!=null&&placement.FootprintRoot!=null)
            {
                bool modelPresent=false;
                if(items!=null)foreach(var item in items)if(item!=null&&item.gameObject.activeInHierarchy){modelPresent=true;break;}
                bool previewVisible=!shown&&!modelPresent;
                foreach(var renderer in placement.FootprintRoot.GetComponentsInChildren<Renderer>(true))renderer.enabled=previewVisible;
                foreach(var graphic in placement.FootprintRoot.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))graphic.enabled=previewVisible;
                foreach(var collider in placement.FootprintRoot.GetComponentsInChildren<Collider>(true))collider.enabled=previewVisible;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using AirplaneMode.Archive;
using AirplaneMode.FlightSelection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace AirplaneMode.Flights
{
    public enum FlightSelectionView { Home, FocusList, FocusConfirm, Destination, Origin, Resume, SavedJourneys, FocusOrigin }

    [Serializable] public sealed class FlightSelectionDraft
    {
        public FlightSelectionView view;
        public JourneyMode mode;
        public string originCityId, originAirportId, destinationCityId, selectedRouteId;
        public int focusMinutes = 25;
        public string continentId = "All";
        public bool locationOriginSpecified,locationDestinationSpecified,locationSearched;
        public bool focusAnyOrigin;
        public RecommendationSort recommendationSort;
        public int focusPreferredContinents;
    }

    public sealed partial class FlightSelectionPanelController : MonoBehaviour
    {
        [Header("Stage 2 six independent panel prefabs")]
        public RectTransform flightSelectionRoot;
        public GameObject ui01Mode, ui02Duration, ui03Routes, ui04Destination, ui04AOrigin, ui05Confirm;
        [Tooltip("Template used if the panel has fewer authored rows than the recommendation list supports.")] public UnityEngine.UI.Button routeCardTemplate;
        public FlightDirectoryStyle directoryStyle;
        internal const int RoutePageSize = 10;
        Button[] routeCards;

        internal IReadOnlyList<Button> RouteCards
        {
            get
            {
                if (routeCards != null) return routeCards;
                var content = Find<ScrollRect>(ui03Routes, "RouteScroll")?.content;
                if (content == null) return Array.Empty<Button>();
                var cards = content.Cast<Transform>()
                    .Where(child => child.TryGetComponent<RecommendedRouteView>(out _))
                    .Select(child => child.GetComponent<Button>())
                    .Where(button => button != null).ToList();
                var template = routeCardTemplate != null ? routeCardTemplate : cards.FirstOrDefault();
                while (cards.Count < RoutePageSize && template != null)
                {
                    var card = Instantiate(template, content);
                    card.name = $"RecommendationCard{cards.Count + 1:00}";
                    card.gameObject.SetActive(false);
                    cards.Add(card);
                }
                return routeCards = cards.ToArray();
            }
        }
        public Transform globeRoot;
        public FlightSelectionDataSettings dataSettings;
        public FlightSearchPanel legacySearch;
        public FlightArchiveController archive;
        [Header("Spatial design / 空间尺寸")]
        public float anchorDistance = 1.5f, anchorBelowGaze = .1f;
        [Tooltip("Keep the lowest panel edge this far above the confirmed desk surface.")]
        public float deskPanelClearance = .10f;
        public Vector3 globeLocalPosition = new(0, .06f, .08f);
        public Vector3 ui01Position = new(0, -.48f, -.08f);
        public Vector3 leftPanelPosition = new(-.61f, 0, -.08f);
        public Vector3 rightPanelPosition = new(.61f, 0, -.08f);
        public Vector3 closePosition = new(0, .48f, -.06f);
        [Range(0, 20)] public float sidePanelInwardDegrees = 10f;
        [Header("Interaction / 交互")]
        [Range(0, .5f)] public float recommendationDebounceSeconds = .25f;
        public bool reducedMotion;
        [Range(.12f,.18f)] public float closeSeconds=.15f;
        public int[] quickFocusMinutes={25,45,60,90,120,180};
        bool choosingInitialHome;
        int locationDurationBand;
        int locationFlightCount;
        const string LocationDurationTabs = "LocationDurationTabs";
        Coroutine closeRoutine;
        public FlightSelectionDraft draft = new();
        public FlightSelectionView CurrentView { get; private set; }
        public string LastSelectionSource { get; private set; }
        public event Action<string> SelectionChanged;
        public RouteCatalogData Catalog => repository?.Catalog;
        public string GlobeOriginCityId=>draft.mode==JourneyMode.FocusFlight&&draft.focusAnyOrigin?(SelectedRoute()==null?null:CityOfAirport(SelectedRoute().originAirportId)):draft.originCityId;
        public IReadOnlyList<RouteRecord> Recommendations => recommendations;
        public void ChooseGlobeCity(string cityId)
        {
            if(CurrentView==FlightSelectionView.FocusList)
            {
                var route=recommendations.FirstOrDefault(r=>CityOfAirport(r.destinationAirportId)==cityId);
                if(route!=null)SelectRoute(route.routeId,"globe");
            }
            else if(CurrentView==FlightSelectionView.Home||CurrentView==FlightSelectionView.Destination)
            {
                if(repository==null || !repository.Catalog.routes.Any(r=>(draft.mode==JourneyMode.DestinationJourney&&!draft.locationOriginSpecified||MatchesOrigin(r)) && CityOfAirport(r.destinationAirportId)==cityId))return;
                draft.mode=JourneyMode.DestinationJourney;
                if (draft.continentId != "All" && City(cityId)?.continentId != draft.continentId)
                    draft.continentId = "All";
                var input=Find<TMP_InputField>(ui04Destination,"SearchInput");
                if(input!=null)input.SetTextWithoutNotify("");
                SelectDestination(cityId,"globe");
                StartCoroutine(ScrollToCity(cityId));
            }
        }
        public void OpenSavedJourney() => GetComponent<VerifiedJourneyCoordinator>()?.OpenPendingList();

        IEnumerator ScrollToCity(string id)
        {
            yield return null;Canvas.ForceUpdateCanvases();
            var scroll=Find<ScrollRect>(ui04Destination,"DirectoryScroll");var city=Find<Button>(ui04Destination,"City "+id);
            if(scroll==null||city==null)yield break;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            float range=scroll.content.rect.height-scroll.viewport.rect.height;
            float y=scroll.content.InverseTransformPoint(city.transform.position).y;
            if(range>0)scroll.verticalNormalizedPosition=Mathf.Clamp01(1-(-y-scroll.viewport.rect.height*.4f)/range);
        }

        RouteRepository repository;
        List<RouteRecord> recommendations = new();
        const int NumericDigitLimit = 2;
        bool keypadCustom, customDurationSelected, keypadHidRoutes;
        int? lastCustomDuration;
        Button customDurationButton;
        TMP_Text customDurationLabel;
        Color customDurationIdle;
        RectTransform durationKeypad;
        Vector2 originalKeypadPosition;
        bool keypadHours;
        int keypadBaseMinutes;

        internal static string FormatDuration(int minutes) => $"{minutes / 60}h {minutes % 60}m";
        static readonly Color quickFocusTint = new(.58f, .83f, 1f, 1f);
        readonly Dictionary<int, (Graphic graphic, Color idleColor)> quickFocusGraphics = new();
        string numericBuffer = "";
        bool replaceNumeric;
        float recomputeAt = -1;
        FlightSelectionView returnFromOrigin = FlightSelectionView.FocusList;
        float routeScrollPosition = 1f;
        readonly Dictionary<string,float> directoryScrollPositions = new();
        bool restoringScroll;
        string pendingOriginCity;
        string pendingOriginAirport;
        string pendingOriginShortcut;
        string originContinent;
        bool UsesOriginConfirmation => Find<Button>(ui04AOrigin, "ConfirmOriginButton") != null;
        static readonly string[] directoryContinents = { "All", "Asia", "Europe", "Americas", "Oceania", "Africa" };
        string DirectoryKey(GameObject panel) => panel.name+"/"+(panel==ui04AOrigin ? originContinent : IsFocusOriginPanel(panel)?pendingFocusContinent:draft.continentId)+"/"+
            (Find<TMP_InputField>(panel,"SearchInput")?.text??"");
        bool bound;
        bool directoryRefreshPending;
        static bool CanvasRebuilding => CanvasUpdateRegistry.IsRebuildingLayout() || CanvasUpdateRegistry.IsRebuildingGraphics();
        static readonly Color selected = new(.18f, .63f, .92f, 1f);
        static readonly Color idle = new(.24f, .38f, .53f, .9f);

        void Awake()
        {
            HideFlightSelectionImmediately();
            LoadDraft();
            Bind();
        }

        void Update()
        {
            if (flightSelectionRoot == null || !flightSelectionRoot.gameObject.activeInHierarchy) return;
            if (archive?.cabin?.OwnsFocusSession == true)
            {
                if (closeRoutine != null) StopCoroutine(closeRoutine);
                HideFlightSelectionImmediately();
                return;
            }
            if (CanvasRebuilding) return;
            ApplyPendingFocusPreference();
            if (directoryRefreshPending)
            {
                directoryRefreshPending=false;
                RefreshDirectory(ui04Destination,false);
                RefreshDirectory(ui04AOrigin,true);
                RefreshFocusOrigin();
            }
            if (recomputeAt >= 0 && Time.unscaledTime >= recomputeAt)
            {
                recomputeAt = -1;
                Recompute();
                Refresh();
            }
        }

        public void Open()
        {
            if(archive?.cabin?.OwnsFocusSession==true)return;
            if (flightSelectionRoot == null) return;
            var pad=Find<RectTransform>(ui02Duration,"NumericPad");if(pad!=null)pad.gameObject.SetActive(false);
            if(closeRoutine!=null){StopCoroutine(closeRoutine);closeRoutine=null;}
            foreach(var group in flightSelectionRoot.GetComponentsInChildren<CanvasGroup>(true))group.alpha=1;
            TryOpenRepository();
            ApplyDefaultDeparture();
            Recompute();
            Recenter();
            legacySearch?.Hide();
            if(archive?.arrivalCanvas!=null)archive.arrivalCanvas.gameObject.SetActive(false);
            Show(FlightSelectionView.Home);
            ShowFlightSelectionRoot();
        }

        public void Close()
        {
            SaveDraft();
            if (closeRoutine != null) StopCoroutine(closeRoutine);
            if (reducedMotion || flightSelectionRoot == null || !flightSelectionRoot.gameObject.activeInHierarchy)
                HideFlightSelectionImmediately();
            else
                closeRoutine = StartCoroutine(CloseAnimated());
        }
        IEnumerator CloseAnimated()
        {
            var groups=flightSelectionRoot.GetComponentsInChildren<CanvasGroup>();
            float elapsed=0;
            while(elapsed<closeSeconds)
            {
                elapsed+=Time.unscaledDeltaTime;
                foreach(var group in groups)group.alpha=1-Mathf.Clamp01(elapsed/closeSeconds);
                yield return null;
            }
            HideFlightSelectionImmediately();
        }

        void HideFlightSelectionImmediately()
        {
            closeRoutine = null;
            CloseKeypad();
            directoryRefreshPending = false;
            recomputeAt = -1;
            if (flightSelectionRoot == null) return;
            flightSelectionRoot.gameObject.SetActive(false);
            foreach (Transform child in flightSelectionRoot)
                child.gameObject.SetActive(false);
        }

        void ShowFlightSelectionRoot()
        {
            if (globeRoot != null) globeRoot.gameObject.SetActive(true);
            var recenter = flightSelectionRoot.Find("RecenterCanvas");
            if (recenter != null) recenter.gameObject.SetActive(true);
            flightSelectionRoot.gameObject.SetActive(true);
        }

        public void Recenter()
        {
            var camera = Camera.main;
            if (camera == null || flightSelectionRoot == null) return;
            var yaw = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
            var position = camera.transform.position +
                yaw * Vector3.forward * anchorDistance - Vector3.up * anchorBelowGaze;
            var surface = archive?.cabin?.home?.surface;
            if (surface != null && surface.TrackingValid)
                position.y = Mathf.Max(position.y, surface.Center.y + deskPanelClearance + .63f);
            flightSelectionRoot.SetPositionAndRotation(position, yaw);
            if (globeRoot != null) globeRoot.localPosition = globeLocalPosition;
            Place(ui01Mode, ui01Position, 0);
            Place(ui02Duration, leftPanelPosition, -sidePanelInwardDegrees);
            Place(ui03Routes, rightPanelPosition, sidePanelInwardDegrees);
            Place(ui04Destination, leftPanelPosition, -sidePanelInwardDegrees);
            Place(ui04AOrigin, leftPanelPosition, -sidePanelInwardDegrees);
            Place(ui05Confirm, rightPanelPosition, sidePanelInwardDegrees);
            PlaceFocusDiscovery();
        }

        static void Place(GameObject panel, Vector3 position, float yaw)
        {
            if (panel == null) return;
            panel.transform.localPosition = position;
            panel.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        void TryOpenRepository()
        {
            repository = null;
            try { if (dataSettings != null) repository = dataSettings.OpenRepository(DateTime.UtcNow); }
            catch (Exception ex) { Debug.LogWarning("Flight selection data unavailable: " + ex.Message); }
            if(repository!=null)archive?.session?.search?.ImportVerifiedAirportDirectory(repository.Catalog);
            if (repository != null && string.IsNullOrEmpty(draft.originCityId) && repository.IsDemo && Application.isEditor)
                draft.originCityId = repository.Catalog.cities.FirstOrDefault(c => c.cityId == "SIN_CITY")?.cityId;
            Recompute();
        }

        bool TryLoadDepartureProfile(out AirplaneMode.PassportV4.PassportProfileController profile)
        {
            profile=archive?.FindPassport()?.profile;
            return profile!=null&&profile.EnsureLoaded();
        }

        void ApplyDefaultDeparture()
        {
            draft.originAirportId=null;
            if(repository==null)return;
            if(TryLoadDepartureProfile(out var profile))
            {
                var airport=profile.ResolveDepartureAirport();
                if(CityOfAirport(airport) is string cityId)
                {
                    draft.originAirportId=airport;
                    draft.originCityId=cityId;
                    draft.focusAnyOrigin=false;
                    return;
                }
            }
            var legacyCity=PlayerPrefs.GetString("airplane-mode.home-city-v2","");
            if(City(legacyCity)!=null)
            {
                draft.originCityId=legacyCity;
                draft.focusAnyOrigin=false;
            }
        }

        string OriginDisplayName()
        {
            var city=City(draft.originCityId);
            return city==null?"Choose origin":string.IsNullOrEmpty(draft.originAirportId)
                ? city.name : city.name+" · "+draft.originAirportId;
        }

        bool MatchesOrigin(RouteRecord route)
        {
            return string.IsNullOrEmpty(draft.originAirportId)
                ? CityOfAirport(route.originAirportId)==draft.originCityId
                : route.originAirportId==draft.originAirportId;
        }

        void Bind()
        {
            if (bound || ui01Mode == null || ui02Duration == null || ui03Routes == null ||
                ui04Destination == null || ui04AOrigin == null || ui05Confirm == null) return;
            bound = true;
            On(ui01Mode, "FocusButton", () => { draft.mode = JourneyMode.FocusFlight; draft.focusAnyOrigin=true; Recompute(); Show(FlightSelectionView.FocusList); });
            On(ui01Mode, "DestinationButton", EnterLocationMode);
            On(ui01Mode, "ContinueButton", OpenSavedJourney);
            On(ui02Duration, "BackButton", BackFromTimeEditor);
            On(ui02Duration, "HoursUp", () => SetFocus(TimeEditorMinutes + 60));
            On(ui02Duration, "HoursDown", () => SetFocus(TimeEditorMinutes - 60));
            On(ui02Duration, "MinutesUp", () => SetFocus(TimeEditorMinutes + 5));
            On(ui02Duration, "MinutesDown", () => SetFocus(TimeEditorMinutes - 5));
            On(ui02Duration, "HoursValue", () => OpenKeypad(true));
            On(ui02Duration, "MinutesValue", () => OpenKeypad(false));
            foreach (int minutes in quickFocusMinutes.Distinct())
            {
                var button = Find<Button>(ui02Duration, "Q" + minutes);
                if (button == null) continue;
                var label=button.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(text=>!string.IsNullOrWhiteSpace(text.text));
                if(label!=null)label.text=FormatDuration(minutes);
                var graphic = button.targetGraphic;
                if (graphic != null)
                {
                    Color baseColor = minutes == 25 && graphic.color == quickFocusTint ? Color.white : graphic.color;
                    quickFocusGraphics.Add(minutes, (graphic, baseColor));
                }
                button.onClick.AddListener(() => SetFocus(minutes));
            }
            durationKeypad = Find<RectTransform>(ui02Duration, "NumericPad");
            if (durationKeypad != null) originalKeypadPosition = durationKeypad.anchoredPosition;
            customDurationButton = Find<Button>(ui02Duration, "CustomDuration");
            if (customDurationButton != null)
            {
                customDurationLabel = customDurationButton.GetComponentInChildren<TMP_Text>(true);
                if (customDurationButton.targetGraphic != null) customDurationIdle = customDurationButton.targetGraphic.color;
                customDurationButton.onClick.AddListener(OpenCustomDuration);
            }
            for (int digit = 0; digit <= 9; digit++)
            { int value = digit; On(ui02Duration, "Digit" + digit, () => EnterDigit(value)); }
            On(ui02Duration, "DigitBack", () =>
            {
                replaceNumeric = false;
                if (numericBuffer.Length > 0) numericBuffer = numericBuffer.Substring(0, numericBuffer.Length - 1);
                ShowKeypadValue();
            });
            On(ui02Duration, "DigitOK", CommitKeypad);
            On(ui02Duration, "FindButton", ApplyTimeEditor);
            On(ui03Routes, "OriginButton", OnResultsOriginPressed);
            On(ui03Routes, "BackButton", () =>
            {
                if (draft.mode == JourneyMode.DestinationJourney)
                {
                    draft.locationSearched = false;
                    destinationConfirmation = false;
                    Show(FlightSelectionView.Destination);
                }
                else Show(FlightSelectionView.Home);
            });
            var durationTabs = Find<RectTransform>(ui03Routes, LocationDurationTabs);
            for (int i = 0; durationTabs != null && i < 4; i++)
            {
                int band = i;
                On(durationTabs.gameObject, "DurationBand" + band, () =>
                {
                    if (draft.mode != JourneyMode.DestinationJourney || locationDurationBand == band) return;
                    locationDurationBand = band;
                    Recompute();
                    if (!recommendations.Any(r => r.routeId == draft.selectedRouteId)) draft.selectedRouteId = null;
                    routeScrollPosition = 1;
                    Refresh();
                });
            }
            On(ui03Routes, "ContinueButton", () => { if (!string.IsNullOrEmpty(draft.selectedRouteId)) Show(draft.mode==JourneyMode.DestinationJourney?FlightSelectionView.Destination:FlightSelectionView.FocusConfirm); });
            On(ui04Destination, "BackButton", () => Show(FlightSelectionView.Home));
            On(ui04AOrigin, "BackButton", () => Show(returnFromOrigin));
            On(ui04AOrigin, "ConfirmOriginButton", () =>
            {
                if (!string.IsNullOrEmpty(pendingOriginCity))
                    SelectOrigin(pendingOriginCity, pendingOriginAirport);
            });
            foreach (string id in directoryContinents)
            {
                On(ui04AOrigin, "Tab" + id, () =>
                {
                    originContinent = id;
                    RefreshDirectory(ui04AOrigin, true);
                });
            }
            On(ui05Confirm, "BackButton", ReturnFromJourneyConfirmation);
            On(ui05Confirm, "EditTimeButton", OpenSessionTimeEditor);
            On(ui05Confirm,"StartButton",StartFromConfirmation);
            var routeScroll = Find<ScrollRect>(ui03Routes,"RouteScroll");
            if(routeScroll!=null)routeScroll.onValueChanged.AddListener(v=>routeScrollPosition=v.y);
            foreach(var panel in new[]{ui04Destination,ui04AOrigin})
            {
                var directory=Find<ScrollRect>(panel,"DirectoryScroll");
                if(directory!=null)directory.onValueChanged.AddListener(v=>{
                    if(!restoringScroll)directoryScrollPositions[DirectoryKey(panel)]=v.y;
                });
            }
            foreach (string continent in directoryContinents)
            {
                string id = continent;
                On(ui04Destination, "Tab" + id, () => SelectContinent(id));
            }
            var destinationSearch = Find<TMP_InputField>(ui04Destination, "SearchInput");
            if (destinationSearch != null) destinationSearch.onValueChanged.AddListener(_ => RefreshDirectory(ui04Destination, false));
            var originSearch = Find<TMP_InputField>(ui04AOrigin, "SearchInput");
            if (originSearch != null) originSearch.onValueChanged.AddListener(_ => RefreshDirectory(ui04AOrigin, true));
            foreach (int minutes in new[] { 25, 45, 60, 90, 120 })
            { int value = minutes; On(ui05Confirm, "Q" + value, () => SetFocus(value)); }
            foreach (var panel in new[] { ui01Mode, ui02Duration, ui03Routes, ui04Destination, ui04AOrigin, ui05Confirm })
                On(panel, "CloseButton", Close);
            var recenter = Find<Button>(flightSelectionRoot.gameObject, "RecenterButton");
            if (recenter != null) recenter.onClick.AddListener(Recenter);
            BuildLocationControls();
            BindJourneyPlan();
            BindFocusDiscovery();
            On(flightSelectionRoot.gameObject,"ResetViewButton",()=>globeRoot?.GetComponent<FlightSelectionGlobeAdapter>()?.ResetView());
        }

        static T Find<T>(GameObject root, string name) where T : Component
        {
            if (root == null) return null;
            foreach (var component in root.GetComponentsInChildren<T>(true))
                if (component.name == name) return component;
            return null;
        }
        static void On(GameObject root, string name, Action action)
        {
            var button = Find<Button>(root, name);
            if (button != null) button.onClick.AddListener(() => action());
        }
        static void SetText(GameObject root, string name, string value)
        {
            var label = Find<TMP_Text>(root, name);
            if (label != null) label.text = value;
        }

        void SelectContinent(string continent)
        {
            draft.continentId=continent;
            RefreshDirectory(ui04Destination, false);
            SaveDraft();
            NotifySelection("continent-tab");
        }

        public void Show(FlightSelectionView view)
        {
            if(archive?.cabin?.OwnsFocusSession==true)return;
            editingConfirmationTime=false;
            CloseKeypad();
            if (flightSelectionRoot == null) return;
            if (view == FlightSelectionView.Origin && (CurrentView != view || !ui04AOrigin.activeSelf))
            {
                pendingOriginCity = draft.originCityId;
                pendingOriginAirport = draft.originAirportId;
                pendingOriginShortcut = null;
                originContinent = "All";
            }
            if (view == FlightSelectionView.Destination && CurrentView == FlightSelectionView.Home)
                draft.continentId = "All";
            CurrentView = view;
            draft.view = view;
            ui01Mode.SetActive(view == FlightSelectionView.Home);
            ui02Duration.SetActive(view == FlightSelectionView.FocusList || view == FlightSelectionView.FocusConfirm || view == FlightSelectionView.FocusOrigin);
            ui03Routes.SetActive(view == FlightSelectionView.SavedJourneys||view == FlightSelectionView.FocusList||(view==FlightSelectionView.Destination&&draft.locationSearched&&!destinationConfirmation));
            ui04Destination.SetActive(view == FlightSelectionView.Destination && !destinationConfirmation);
            ui04AOrigin.SetActive(view == FlightSelectionView.Origin);
            ui05Confirm.SetActive(view == FlightSelectionView.FocusConfirm || view == FlightSelectionView.Resume ||
                (view == FlightSelectionView.Destination && destinationConfirmation && !string.IsNullOrEmpty(draft.selectedRouteId)));
            Refresh();
            ApplyNavigationRules();
            SaveDraft();
        }

        public void SearchFlights()
        {
            if(draft.mode==JourneyMode.DestinationJourney){if(!draft.locationDestinationSpecified)return;destinationConfirmation=false;previewCriteriaCaptured=false;locationDurationBand=0;draft.locationSearched=true;draft.selectedRouteId=null;recomputeAt=-1;Recompute();Show(FlightSelectionView.Destination);NotifySelection("search-results");return;}
            if(CurrentView!=FlightSelectionView.FocusList)return;
            focusBatch=0;
            draft.selectedRouteId=null;draft.destinationCityId=null;recomputeAt=-1;
            Recompute();Refresh();NotifySelection("search-results");
        }
        void SetFocus(int minutes, bool custom = false)
        {
            if (dataSettings == null) return;
            CloseKeypad();
            draft.focusMinutes = Mathf.Clamp(minutes, dataSettings.minimumFocusMinutes, dataSettings.maximumFocusMinutes);
            customDurationSelected = custom;
            if (editingConfirmationTime)
            {
                if (!CanCompleteInOneSession(SelectedRoute(), draft.focusMinutes)) confirmSplit = true;
                Refresh();
                return;
            }
            if(draft.mode == JourneyMode.FocusFlight){draft.selectedRouteId = null;draft.destinationCityId=null;}
            recomputeAt = Time.unscaledTime + recommendationDebounceSeconds;
            Refresh();
        }

        void OpenKeypad(bool hours)
        {
            keypadHours = hours;
            keypadBaseMinutes = TimeEditorMinutes;
            numericBuffer = (hours ? keypadBaseMinutes / 60 : keypadBaseMinutes % 60).ToString();
            replaceNumeric = true;
            keypadCustom = false;
            ShowDurationKeypad(false);
        }

        void OpenCustomDuration()
        {
            keypadCustom = true;
            numericBuffer = (lastCustomDuration ?? TimeEditorMinutes).ToString();
            replaceNumeric = true;
            ShowDurationKeypad(true);
        }

        void ShowDurationKeypad(bool onRight)
        {
            if (durationKeypad == null) return;
            if (onRight)
            {
                var panel = (RectTransform)ui02Duration.transform;
                float x = panel.rect.xMax + durationKeypad.rect.width * durationKeypad.pivot.x + 38f;
                durationKeypad.anchoredPosition = new Vector2(x, originalKeypadPosition.y);
                if (ui03Routes != null && ui03Routes.activeSelf)
                {
                    keypadHidRoutes = true;
                    ui03Routes.SetActive(false);
                }
            }
            else
            {
                RestoreRoutesAfterKeypad();
                durationKeypad.anchoredPosition = originalKeypadPosition;
            }
            durationKeypad.gameObject.SetActive(true);
            ShowKeypadValue();
        }
        void EnterDigit(int digit)
        {
            if(replaceNumeric){numericBuffer="";replaceNumeric=false;}
            if (dataSettings == null || numericBuffer.Length >= (keypadCustom ? dataSettings.maximumFocusMinutes.ToString().Length : NumericDigitLimit)) return;
            numericBuffer = (numericBuffer + digit).TrimStart('0');
            ShowKeypadValue();
        }
        bool TryKeypadDuration(out int minutes)
        {
            minutes = 0;
            if (dataSettings == null || !int.TryParse(numericBuffer, out int value)) return false;
            minutes = keypadCustom ? value : keypadHours ? value * 60 + keypadBaseMinutes % 60 : keypadBaseMinutes / 60 * 60 + value;
            return minutes >= MinimumTimeEditorMinutes && minutes <= dataSettings.maximumFocusMinutes;
        }

        void ShowKeypadValue()
        {
            bool valid = TryKeypadDuration(out int minutes);
            var label = Find<TMP_Text>(ui02Duration,"NumericValue");
            if (label != null)
            {
                bool showTotal = keypadCustom || (!keypadHours && int.TryParse(numericBuffer, out int entered) && entered >= 60);
                label.text = numericBuffer.Length == 0 ? "—" : numericBuffer + (!keypadCustom && keypadHours ? "h" : "m");
                if (valid && showTotal) label.text += "  →  " + FormatDuration(minutes);
                if (!valid && keypadCustom && dataSettings != null)
                    label.text += "  ·  " + FormatDuration(MinimumTimeEditorMinutes) + " – " + FormatDuration(dataSettings.maximumFocusMinutes);
                label.color = valid ? Color.white : new Color(1,.48f,.4f);
            }
            var confirm = Find<Button>(ui02Duration,"DigitOK");
            if (confirm != null) confirm.interactable = valid;
        }

        void CloseKeypad()
        {
            if (durationKeypad != null) durationKeypad.gameObject.SetActive(false);
            RestoreRoutesAfterKeypad();
        }

        void RestoreRoutesAfterKeypad()
        {
            if (!keypadHidRoutes) return;
            keypadHidRoutes = false;
            if (ui03Routes != null && CurrentView == FlightSelectionView.FocusList && !editingConfirmationTime)
                ui03Routes.SetActive(true);
        }

        void CommitKeypad()
        {
            if (!TryKeypadDuration(out int minutes)) return;
            if (keypadCustom) lastCustomDuration = minutes;
            SetFocus(minutes, keypadCustom);
        }

        void OpenOrigin(FlightSelectionView from)
        {
            if(draft.mode==JourneyMode.FocusFlight&&from==FlightSelectionView.FocusList){OpenFocusOrigin();return;}
            returnFromOrigin = from;
            Show(FlightSelectionView.Origin);
        }
        void SetPendingOrigin(string cityId, string airportId = null, string shortcut = null)
        {
            if (!UsesOriginConfirmation)
            {
                SelectOrigin(cityId, airportId);
                return;
            }
            pendingOriginCity = cityId;
            pendingOriginAirport = airportId;
            pendingOriginShortcut = shortcut;
            UpdateOriginSelection();
        }

        void UpdateOriginSelection()
        {
            var confirm = Find<Button>(ui04AOrigin, "ConfirmOriginButton");
            if (confirm == null) return;
            confirm.interactable = !string.IsNullOrEmpty(pendingOriginCity);
            var shortcuts = ui04AOrigin.transform.Find("OriginShortcuts");
            if (shortcuts != null)
                foreach (var button in shortcuts.GetComponentsInChildren<Button>())
                    if (button.image != null)
                        button.image.color = button.name == pendingOriginShortcut ? selected : idle;
            var content = Find<RectTransform>(ui04AOrigin, "DirectoryContent");
            if (content == null) return;
            foreach (var button in content.GetComponentsInChildren<Button>())
            {
                if (button.image == null || !button.name.StartsWith("City ", StringComparison.Ordinal)) continue;
                bool chosen = pendingOriginShortcut == null && button.name == "City " + pendingOriginCity;
                button.image.color = chosen ? (directoryStyle != null ? directoryStyle.selectedColor : selected)
                    : (directoryStyle != null ? directoryStyle.defaultColor : idle);
            }
        }

        void SelectOrigin(string cityId,string airportId=null)
        {
            if(!PlayerPrefs.HasKey("airplane-mode.home-city-v2"))
                PlayerPrefs.SetString("airplane-mode.home-city-v2",cityId);
            if(choosingInitialHome){choosingInitialHome=false;returnFromOrigin=FlightSelectionView.Home;}
            draft.originCityId = cityId;
            draft.originAirportId = airportId;
            if(draft.mode==JourneyMode.FocusFlight)draft.focusAnyOrigin=false;
            previewCriteriaCaptured=false;
            if (draft.mode == JourneyMode.DestinationJourney)
            {
                draft.locationOriginSpecified = true;
                routeScrollPosition = 1;
            }
            else draft.destinationCityId = null;
            draft.selectedRouteId = null;
            Recompute();
            NotifySelection("origin-panel");
            Show(returnFromOrigin);
        }
        void SelectDestination(string cityId, string source)
        {
            if (draft.mode == JourneyMode.DestinationJourney)
            {
                if (draft.destinationCityId != cityId) ClearLocationDeparture();
                draft.destinationCityId = cityId;
                draft.locationDestinationSpecified = true;
                draft.locationSearched = false;
                draft.selectedRouteId = null;
                Recompute();
                Show(FlightSelectionView.Destination);
                NotifySelection(source);
                return;
            }
            draft.destinationCityId = cityId;
            draft.selectedRouteId = repository?.Catalog.routes.FirstOrDefault(r =>
                CityOfAirport(r.originAirportId) == draft.originCityId &&
                CityOfAirport(r.destinationAirportId) == cityId)?.routeId;
            NotifySelection(source);
            Show(FlightSelectionView.Destination);
        }
        void SelectRoute(string routeId, string source)
        {
            if(archive?.cabin?.OwnsFocusSession==true)return;
            bool collapse=draft.selectedRouteId==routeId;
            if(!previewCriteriaCaptured){previewOrigin=draft.originCityId;previewDestination=draft.destinationCityId;previewCriteriaCaptured=true;}
            if(collapse){draft.selectedRouteId=null;draft.originCityId=previewOrigin;draft.destinationCityId=previewDestination;previewCriteriaCaptured=false;destinationConfirmation=false;Refresh();NotifySelection("route-collapse");return;}
            draft.selectedRouteId = routeId;
            hasConfirmationTime = false;
            var route = repository?.Catalog.routes.FirstOrDefault(r => r.routeId == routeId);
            if (draft.mode != JourneyMode.DestinationJourney)
                draft.destinationCityId = route == null ? null : CityOfAirport(route.destinationAirportId);
            NotifySelection(source);
            if(draft.mode==JourneyMode.DestinationJourney)Show(FlightSelectionView.Destination);else Refresh();
            FocusSelectedRecommendation();
        }
        void NotifySelection(string source)
        {
            LastSelectionSource = source;
            SelectionChanged?.Invoke(source);
        }
        public string CityOfAirport(string airportId) => airportId!=null&&repository!=null&&repository.AirportsById.TryGetValue(airportId,out var a)?a.cityId:null;
        public CityRecord City(string cityId) => cityId!=null&&repository!=null&&repository.CitiesById.TryGetValue(cityId,out var c)?c:null;
        RouteRecord SelectedRoute() => draft.selectedRouteId!=null&&repository!=null&&repository.RoutesById.TryGetValue(draft.selectedRouteId,out var r)?r:null;
        public void ReloadVerifiedData(string originCityId)
        {
            TryOpenRepository();if(City(originCityId)!=null){draft.originCityId=originCityId;draft.originAirportId=null;}
            if(SelectedRoute()==null){draft.selectedRouteId=null;draft.destinationCityId=null;}
            Recompute();Refresh();NotifySelection("data-refresh");
        }

        void Recompute()
        {
            if(dataSettings==null){recommendations.Clear();return;}
            if (draft.mode == JourneyMode.DestinationJourney)
            {
                var routes = LocationFlightQuery.Search(repository?.Catalog,
                    draft.locationOriginSpecified ? draft.originCityId : null,
                    draft.locationDestinationSpecified ? draft.destinationCityId : null,
                    0, LocationTimeFilter.Unrestricted, LocationDurationSort.ShortestFirst, RoutePageSize,
                    originAirportId: draft.locationOriginSpecified ? draft.originAirportId : null,
                    durationBand: locationDurationBand);
                recommendations = routes;
                if (locationDurationBand == 0) locationFlightCount = routes.Count;
                return;
            }
            recommendations = QueryFocusRecommendations();
            if (!recommendations.Any(r => r.routeId == draft.selectedRouteId) && draft.mode == JourneyMode.FocusFlight)
            {draft.selectedRouteId = null;draft.destinationCityId=null;}
        }

        bool CustomDurationIsSelected => customDurationSelected && lastCustomDuration == TimeEditorMinutes;

        void RefreshQuickFocus()
        {
            if (customDurationLabel != null) customDurationLabel.text = lastCustomDuration is int minutesValue ? "Custom\n" + FormatDuration(minutesValue) : "Custom";
            if (customDurationButton != null && customDurationButton.targetGraphic != null)
                customDurationButton.targetGraphic.color = CustomDurationIsSelected ? customDurationIdle * quickFocusTint : customDurationIdle;

            foreach (var (minutes, view) in quickFocusGraphics)
            {
                if (view.graphic != null)
                    view.graphic.color = !CustomDurationIsSelected && minutes == TimeEditorMinutes ? view.idleColor * quickFocusTint : view.idleColor;
            }
        }

        void Refresh()
        {
            if (!bound) return;
            RefreshLocationControls();
            UpdateDiscoveryVisibility();
            var resumeButton = Find<Button>(ui01Mode, "ContinueButton");
            var coordinator = GetComponent<VerifiedJourneyCoordinator>();
            var pending = coordinator?.PendingJourneys;
            if (resumeButton != null) resumeButton.gameObject.SetActive(pending?.Length > 0 || coordinator?.JourneyStorageUnavailable == true);
            RefreshQuickFocus();
            int hours = TimeEditorMinutes / 60, minutes = TimeEditorMinutes % 60;
            SetText(ui02Duration, "HoursText", hours.ToString("00"));
            SetText(ui02Duration, "MinutesText", minutes.ToString("00"));
            var duplicateTotal = Find<TMP_Text>(ui02Duration, "TotalText");
            if (duplicateTotal != null && duplicateTotal.gameObject.activeSelf)
                duplicateTotal.gameObject.SetActive(false);
            SetText(ui03Routes, "OriginText", draft.mode==JourneyMode.FocusFlight&&draft.focusAnyOrigin?"任意出发地":draft.mode==JourneyMode.DestinationJourney&&!draft.locationOriginSpecified?"Any origin":OriginDisplayName());
            SetText(ui03Routes, "FocusText", FormatDuration(draft.focusMinutes));
            SetText(ui03Routes, "DemoBadge", repository?.IsDemo == true ? "DEMO DATA" : "");
            SetText(ui04Destination, "SelectedCityText", City(draft.destinationCityId)?.name ?? "");
            RefreshRoutes();
            RefreshDirectory(ui04Destination, false);
            RefreshDirectory(ui04AOrigin, true);
            RefreshFocusOrigin();
            RefreshConfirm();
            ApplyNavigationRules();
        }

        void RefreshRoutes()
        {
            if (ui03Routes == null) return;
            if(CurrentView==FlightSelectionView.SavedJourneys){GetComponent<VerifiedJourneyCoordinator>()?.RenderSavedCards();return;}
            bool location = draft.mode == JourneyMode.DestinationJourney;
            string title = "Flights to " + City(draft.destinationCityId)?.name;
            SetText(ui03Routes, "HeaderTitle", location ? title : "ARRIVE THIS SESSION");
            var tabs = Find<RectTransform>(ui03Routes, LocationDurationTabs);
            if (tabs != null)
            {
                tabs.gameObject.SetActive(location && (locationFlightCount > 1 || locationDurationBand != 0));
                for (int i = 0; i < 4; i++)
                {
                    var button = Find<Button>(tabs.gameObject, "DurationBand" + i);
                    if (button != null && button.image != null) button.image.color = i == locationDurationBand ? selected : idle;
                }
            }
            bool catalogReady = HasFlightCatalog;
            SetText(ui03Routes, "EmptyText", !catalogReady ? "Flight data unavailable" : recommendations.Count == 0
                ? location ? locationDurationBand == 0 ? "No direct flights" : "No flights in this duration range" : "No matching flights. Adjust your focus time or filters and search again." : "");
            var cards = RouteCards;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                bool visible = i < recommendations.Count;
                card.gameObject.SetActive(visible);
                if (!visible) continue;
                card.interactable=true;
                var route = recommendations[i];
                card.onClick.RemoveAllListeners();
                card.onClick.AddListener(() => SelectRoute(route.routeId, "route-card"));
                string from = City(CityOfAirport(route.originAirportId))?.name ?? route.originAirportId;
                string to = City(CityOfAirport(route.destinationAirportId))?.name ?? route.destinationAirportId;
                string heading = location ? from : draft.focusAnyOrigin ? from + " → " + to : to;
                var fields = card.GetComponent<RecommendedRouteView>();
                if (fields != null)
                {
                    fields.Bind(route, repository.Catalog);
                    fields.SetHeading(heading, reducedMotion);
                    fields.SetExpanded(route, repository.Catalog, draft.selectedRouteId == route.routeId,
                        Application.isPlaying && !reducedMotion);
                }
                else
                {
                    SetText(card.gameObject, "DestinationName", heading);
                    SetText(card.gameObject, "RouteCodes", route.originAirportId + "  ───  →  ───  " + route.destinationAirportId);
                }
                SetText(card.gameObject, "ReferenceTime", route.referenceDurationMinutes / 60 + "h " +
                    (route.referenceDurationMinutes % 60).ToString("00") + "m");
                int delta=route.referenceDurationMinutes-draft.focusMinutes;
                float tolerance=Mathf.Min(dataSettings.toleranceRatio*draft.focusMinutes,dataSettings.toleranceCapMinutes);
                SetText(card.gameObject,"MatchHint",Mathf.Abs(delta)<=tolerance?"Best match":
                    Mathf.Abs(delta)+" min "+(delta>0?"longer":"shorter"));
                if(draft.mode==JourneyMode.DestinationJourney)SetText(card.gameObject,"MatchHint","");
                if (card.image != null) card.image.color = draft.selectedRouteId == route.routeId ? selected : idle;
            }
            var continueButton = Find<Button>(ui03Routes, "ContinueButton");
            if (continueButton != null){continueButton.gameObject.SetActive(recommendations.Count > 0);continueButton.interactable = !string.IsNullOrEmpty(draft.selectedRouteId);continueButton.onClick.RemoveAllListeners();continueButton.onClick.AddListener(()=>{OpenJourneyConfirmation();});}
            var scroll = Find<ScrollRect>(ui03Routes, "RouteScroll");
            if (scroll != null && scroll.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                scroll.verticalNormalizedPosition = routeScrollPosition;
            }
        }

        void RefreshDirectory(GameObject panel, bool origins)
        {
            if (panel == null || !panel.activeInHierarchy) return;
            if (CanvasRebuilding)
            {
                directoryRefreshPending=true;
                return;
            }
            var content = Find<RectTransform>(panel, "DirectoryContent");
            var template = Find<Button>(panel, "CityTemplate");
            if (content == null || template == null) return;
#if UNITY_EDITOR
            bool playing = Application.IsPlaying(panel);
            if (!playing && !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(panel.scene)) return;
#endif
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                if (child == template.gameObject) continue;
                child.SetActive(false);
#if UNITY_EDITOR
                if (!playing)
                {
                    DestroyImmediate(child);
                    continue;
                }
#endif
                Destroy(child);
            }
            template.gameObject.SetActive(false);
            var fixedShortcuts=origins ? panel.transform.Find("OriginShortcuts") : null;
            if(fixedShortcuts!=null) RefreshFixedOriginShortcuts(fixedShortcuts);
            if (repository == null) return;
            bool focusPicker=IsFocusOriginPanel(panel);
            if(origins&&!focusPicker&&fixedShortcuts==null)
            {
                TryLoadDepartureProfile(out var profile);
                AddDepartureChoice(content,template,focusPicker,profile?.LastArrivalAirport(),"LastArrivalOrigin","Last arrival");
                AddDepartureChoice(content,template,focusPicker,profile?.Store?.Data?.homeAirportId,"HomeAirportOrigin","Home airport");
            }
            if(origins&&!focusPicker&&fixedShortcuts==null)
            {
                if(draft.mode==JourneyMode.FocusFlight&&!choosingInitialHome){var any=Instantiate(template,content);any.name="AnyFocusOrigin";any.gameObject.SetActive(true);any.GetComponentInChildren<TMP_Text>(true).text="任意出发地";((RectTransform)any.transform).sizeDelta=new Vector2(400,46);any.onClick.RemoveAllListeners();any.onClick.AddListener(SelectAnyFocusOrigin);var box=any.GetComponent<BoxCollider>();if(box!=null)box.size=new Vector3(400,46,8);var hand=any.GetComponent<AirplaneMode.Home.HandPressTarget>();if(hand!=null)hand.button=any;}
                var shortcuts=new HashSet<string>();
                string home=PlayerPrefs.GetString("airplane-mode.home-city-v2","");
                var records=archive?.store?.Data.records;
                if(!TryLoadDepartureProfile(out var departureProfile)||string.IsNullOrEmpty(departureProfile.Store.Data.homeAirportId))
                    AddOriginShortcut(content,template,home,"Home Airport",shortcuts);
                if(records!=null)
                    foreach(var record in records.AsEnumerable().Reverse())
                        if(record!=null)AddOriginShortcut(content,template,CityOfAirport(record.destinationCode),"Previously visited",shortcuts);
            }
            var routeCities = new HashSet<string>();
            foreach (var route in repository.Catalog.routes)
            {
                string from = CityOfAirport(route.originAirportId);
                string to = CityOfAirport(route.destinationAirportId);
                if (origins){if(draft.mode!=JourneyMode.DestinationJourney||!draft.locationDestinationSpecified||to==draft.destinationCityId)routeCities.Add(from);}
                else if (draft.mode == JourneyMode.DestinationJourney || MatchesOrigin(route)) routeCities.Add(to);
            }
            bool confirmingOrigin = panel == ui04AOrigin && UsesOriginConfirmation;
            string continent = confirmingOrigin ? originContinent : focusPicker ? pendingFocusContinent
                : origins ? "All" : draft.continentId;
            UpdateDirectoryTabs(panel, continent);
            string query = Find<TMP_InputField>(panel, "SearchInput")?.text?.Trim();
            var cities = repository.Catalog.cities.Where(c => routeCities.Contains(c.cityId) &&
                (string.IsNullOrEmpty(continent) || continent == "All" || c.continentId == continent) &&
                (string.IsNullOrEmpty(query) || c.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 CountryName(c.countryCode).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 c.continentId.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 (c.airportIds != null && c.airportIds.Any(a => a.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)) ||
                 (c.searchAliases != null && c.searchAliases.Any(a => !string.IsNullOrEmpty(a)&&a.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0))))
                .OrderBy(c => CountryName(c.countryCode)).ThenBy(c => c.name).ToArray();
            string country = null;
            Transform row = null;
            int column=0;
            foreach (var city in cities)
            {
                if (city.countryCode != country)
                {
                    country = city.countryCode;
                    var header = new GameObject("Country " + country, typeof(RectTransform), typeof(TextMeshProUGUI));
                    header.transform.SetParent(content, false);
                    var text = header.GetComponent<TMP_Text>();
                    text.font = Find<TMP_Text>(panel, "DirectoryTitle")?.font??Find<TMP_Text>(panel,"HeaderTitle").font;
                    text.fontSize = directoryStyle!=null?directoryStyle.countryFontSize:19; text.color = directoryStyle!=null?directoryStyle.countryColor:new Color(.77f,.88f,.96f);
                    text.text=CountryName(country);
                    text.enableAutoSizing = true;
                    text.fontSizeMin = text.fontSize * .72f;
                    text.fontSizeMax = text.fontSize;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    text.raycastTarget=false;
                    header.GetComponent<RectTransform>().sizeDelta = (directoryStyle!=null?directoryStyle.countrySize:new Vector2(400,30));
                    column=0;row=null;
                }
                if(column==0)
                {
                    var rowObject=new GameObject("City row",typeof(RectTransform),typeof(HorizontalLayoutGroup));
                    rowObject.transform.SetParent(content,false);
                    ((RectTransform)rowObject.transform).sizeDelta=(directoryStyle!=null?directoryStyle.rowSize:new Vector2(400,55));
                    var group=rowObject.GetComponent<HorizontalLayoutGroup>();
                    group.spacing=directoryStyle!=null?directoryStyle.columnSpacing:8;group.childControlWidth=false;group.childControlHeight=false;
                    group.childForceExpandWidth=false;group.childForceExpandHeight=false;
                    row=rowObject.transform;
                }
                var copy = Instantiate(template, row);
                ((RectTransform)copy.transform).sizeDelta=(directoryStyle!=null?directoryStyle.citySize:new Vector2(196,55));
                column=(column+1)%(directoryStyle!=null?Mathf.Max(1,directoryStyle.columns):2);
                copy.name = "City " + city.cityId;
                copy.gameObject.SetActive(true);
                var label = copy.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.rectTransform.sizeDelta=(directoryStyle!=null?directoryStyle.labelSize:new Vector2(184,52));
                    label.fontSize=directoryStyle!=null?directoryStyle.cityFontSize:17;
                    label.text = city.name;
                    label.alignment = TextAlignmentOptions.Center;
                    label.textWrappingMode = TextWrappingModes.Normal;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = label.fontSize * .8f;
                    label.fontSizeMax = label.fontSize;
                    label.raycastTarget = false;
                }
                copy.onClick.RemoveAllListeners();
                bool citySelected = city.cityId == (focusPicker
                    ? (pendingFocusAny || pendingFocusShortcut != null ? null : pendingFocusCity)
                    : confirmingOrigin ? (pendingOriginShortcut == null ? pendingOriginCity : null)
                    : origins ? draft.originCityId : draft.destinationCityId);
                copy.transition=Selectable.Transition.None;
                copy.image.color=citySelected?(directoryStyle!=null?directoryStyle.selectedColor:selected):(directoryStyle!=null?directoryStyle.defaultColor:idle);
                if (focusPicker)copy.onClick.AddListener(()=>SetPendingFocusOrigin(city.cityId));
                else if (confirmingOrigin) copy.onClick.AddListener(() => SetPendingOrigin(city.cityId));
                else if (origins) copy.onClick.AddListener(() => SelectOrigin(city.cityId));
                else copy.onClick.AddListener(() => SelectDestination(city.cityId, "destination-directory"));
            }
            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout != null) LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            var directoryScroll=Find<ScrollRect>(panel,"DirectoryScroll");
            if(directoryScroll!=null)
            {
                restoringScroll=true;
                directoryScroll.verticalNormalizedPosition=directoryScrollPositions.TryGetValue(DirectoryKey(panel),out float savedScroll)?savedScroll:1f;
                restoringScroll=false;
            }
            if (confirmingOrigin) UpdateOriginSelection();
        }

        void StartFromConfirmation()
        {
            var coordinator=GetComponent<VerifiedJourneyCoordinator>();
            bool started=false;
            try
            {
                started=coordinator!=null&&(draft.mode==JourneyMode.Resume
                    ?coordinator.ResumeSelected():coordinator.BeginSelected());
            }
            catch(Exception error)
            {
                Debug.LogWarning("Unable to start journey: "+error.Message,this);
            }
            if(!started)SetText(ui05Confirm,"AdaptationHint",
                coordinator?.JourneyStorageUnavailable==true?VerifiedJourneyCoordinator.StorageError:"Could not start this journey. Please try again.");
        }

        void RefreshConfirm()
        {
            var verified=GetComponent<VerifiedJourneyCoordinator>();if(CurrentView==FlightSelectionView.Resume&&verified?.SelectedPending!=null){verified.RenderResumeConfirm();return;}
            verified?.RestoreConfirmationControls();
            ui05Confirm.GetComponent<FlightConfirmationDetails>()?.Bind(SelectedRoute(),Catalog);
            var route = SelectedRoute();
            var active = archive?.store?.Data.active;
            bool resume = CurrentView == FlightSelectionView.Resume && active != null;
            SetText(ui05Confirm, "ConfirmTitle", resume ? "RESUME JOURNEY" :
                draft.mode == JourneyMode.FocusFlight ? "YOUR FOCUS FLIGHT" : "DESTINATION JOURNEY");
            SetText(ui05Confirm,"HeaderTitle",resume?"RESUME JOURNEY":"JOURNEY CONFIRMATION");
            SetText(ui05Confirm, "RouteLine", resume ? active.routeId.Replace('-', ' ') :
                route == null ? "Choose a route" : route.originAirportId + "  ──  →  ──  " + route.destinationAirportId);
            SetText(ui05Confirm, "SessionTime", FormatDuration(draft.focusMinutes));
            SetText(ui05Confirm, "ReferenceTime", resume ? "Pending verification" :
                route == null ? "—" : FormatDuration(route.referenceDurationMinutes));
            ApplyJourneyPlanView(route);
            var start = Find<Button>(ui05Confirm, "StartButton");
            if (start != null) start.interactable = GetComponent<VerifiedJourneyCoordinator>()?.enableStartButton==true&&route!=null&&repository?.IsDemo==false&&draft.mode!=JourneyMode.Resume;
        }

        static void UpdateDirectoryTabs(GameObject panel, string continent)
        {
            foreach (string id in directoryContinents)
            {
                var tab = Find<Button>(panel, "Tab" + id);
                if (tab == null) continue;
                bool active = id == (string.IsNullOrEmpty(continent) ? "All" : continent);
                tab.transition = Selectable.Transition.None;
                if (tab.image != null) tab.image.color = active ? selected : idle;
                var label = tab.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = active ? quickFocusTint : Color.white;
            }
        }

        internal static string CountryName(string code)
        {
            if (code == "HK") return "Hong Kong Special Administrative Region";
            if (code == "MO") return "Macao Special Administrative Region";
            try { return new System.Globalization.RegionInfo(code).EnglishName; }
            catch (ArgumentException) { return "Unknown country"; }
        }

        void RefreshFixedOriginShortcuts(Transform shortcuts)
        {
            TryLoadDepartureProfile(out var profile);
            var lastAirport=profile?.LastArrivalAirport();
            var homeAirport=profile?.Store?.Data?.homeAirportId;
            var homeCity=CityOfAirport(homeAirport);
            if(homeCity==null&&string.IsNullOrEmpty(homeAirport))
                homeCity=PlayerPrefs.GetString("airplane-mode.home-city-v2","");
            var visited=archive?.store?.Data.records?.AsEnumerable().Reverse()
                .Where(record=>record!=null).Select(record=>CityOfAirport(record.destinationCode))
                .FirstOrDefault(cityId=>cityId!=null&&repository.Catalog.routes.Any(route=>CityOfAirport(route.originAirportId)==cityId));

            BindFixedOriginShortcut(shortcuts,"LastArrivalOrigin","Last arrival",CityOfAirport(lastAirport),lastAirport);
            BindFixedOriginShortcut(shortcuts,"HomeAirportOrigin","Home airport",homeCity,homeAirport);
            BindFixedOriginShortcut(shortcuts,"PreviouslyVisitedOrigin","Previously visited",visited);
        }

        void BindFixedOriginShortcut(Transform parent,string name,string title,string cityId,string airportId=null)
        {
            var button=parent.Find(name)?.GetComponent<Button>();
            if(button==null)return;
            var city=City(cityId);
            var label=button.GetComponentInChildren<TMP_Text>(true);
            string airportSuffix=city!=null&&!string.IsNullOrEmpty(airportId) ? " ("+airportId+")" : "";
            bool confirming = UsesOriginConfirmation;
            if(label!=null)label.text=title+(confirming?"\n":" · ")+(city?.name??"—")+airportSuffix;
            button.interactable=city!=null;
            bool chosen=city!=null&&city.cityId==draft.originCityId&&airportId==draft.originAirportId;
            if(button.image!=null)button.image.color=chosen ? selected : idle;
            button.onClick.RemoveAllListeners();
            if(city!=null)button.onClick.AddListener(()=>SetPendingOrigin(city.cityId,airportId,name));
        }

        void AddOriginShortcut(RectTransform content,Button template,string cityId,string category,HashSet<string> seen)
        {
            if(string.IsNullOrEmpty(cityId)||!seen.Add(cityId)||City(cityId)==null ||
                !repository.Catalog.routes.Any(r=>CityOfAirport(r.originAirportId)==cityId))return;
            var button=Instantiate(template,content);button.name=category+" "+cityId;
            button.gameObject.SetActive(true);
            var label=button.GetComponentInChildren<TMP_Text>(true);
            label.text=category+" · "+City(cityId).name;label.fontSize=18;
            label.rectTransform.sizeDelta=new Vector2(380,44);
            button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>SelectOrigin(cityId));
        }

        void AddDepartureChoice(RectTransform content,Button template,bool focusPicker,string airportId,string name,string title)
        {
            string cityId=CityOfAirport(airportId);
            var button=Instantiate(template,content);
            button.name=name;
            ((RectTransform)button.transform).sizeDelta=new Vector2(400,50);
            var label=button.GetComponentInChildren<TMP_Text>(true);
            label.text=title+" · "+(City(cityId)?.name??"—")+
                (cityId==null?"":" ("+airportId+")");
            label.fontSize=17;
            label.rectTransform.sizeDelta=new Vector2(380,46);
            button.interactable=cityId!=null;
            if (cityId != null && (focusPicker ? pendingFocusShortcut == name : draft.originAirportId == airportId))
                button.image.color = selected;
            var box=button.GetComponent<BoxCollider>();
            if(box!=null)box.size=new Vector3(400,50,box.size.z);
            var hand=button.GetComponent<AirplaneMode.Home.HandPressTarget>();
            if(hand!=null)hand.button=button;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(()=>{
                if(focusPicker)SetPendingFocusOrigin(cityId,airportId,name);
                else SelectOrigin(cityId,airportId);
            });
            button.gameObject.SetActive(true);
        }

        void LoadDraft()
        {
            string json = PlayerPrefs.GetString("airplane-mode.flight-selection-draft-v2", "");
            if (!string.IsNullOrEmpty(json))
            {
                try { draft = JsonUtility.FromJson<FlightSelectionDraft>(json) ?? new FlightSelectionDraft(); }
                catch { draft = new FlightSelectionDraft(); }
            }
            if (dataSettings != null)
                draft.focusMinutes = Mathf.Clamp(draft.focusMinutes,
                    dataSettings.minimumFocusMinutes, dataSettings.maximumFocusMinutes);
        }
        void SaveDraft()
        {
            PlayerPrefs.SetString("airplane-mode.flight-selection-draft-v2", JsonUtility.ToJson(draft));
            PlayerPrefs.Save();
        }
    }
}



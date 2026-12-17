using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.Flights
{
    public sealed partial class FlightSelectionPanelController
    {
        [Header("Focus discovery prefab views / 专注探索预制体")]
        public FocusOriginPanelView focusOriginPanel;
        public ContinentPreferencePanelView continentPreferencePanel;
        public RecommendationToolbarView recommendationToolbar;
        public Vector3 continentPreferenceOffset=new(.53f,.14f,0);
        static readonly string[] preferenceContinents={"Asia","Europe","Americas","Oceania","Africa"};
        bool pendingFocusAny;
        string pendingFocusCity,pendingFocusAirport,pendingFocusContinent="All",pendingFocusShortcut,focusCriteria;
        int focusBatch;
        bool focusPreferencePending;
        List<RouteRecord> allFocusRecommendations=new();
        public int EligibleFocusRouteCount=>allFocusRecommendations.Count;
        bool IsFocusOriginPanel(GameObject panel)=>focusOriginPanel!=null&&panel==focusOriginPanel.gameObject;
        void BindFocusDiscovery()
        {
            if(focusOriginPanel!=null){
                BindFocusShortcut("LastArrivalOrigin");
                BindFocusShortcut("HomeAirportOrigin");
                focusOriginPanel.anyOrigin.onClick.AddListener(()=>{pendingFocusAny=true;pendingFocusCity=null;pendingFocusAirport=null;pendingFocusShortcut=null;RefreshFocusOrigin();});
                focusOriginPanel.confirm.onClick.AddListener(()=>{CopyOriginPanelPose();if(pendingFocusAny)SelectAnyFocusOrigin();else if(City(pendingFocusCity)!=null){returnFromOrigin=FlightSelectionView.FocusList;SelectOrigin(pendingFocusCity,pendingFocusAirport);}});
                focusOriginPanel.back.onClick.AddListener(()=>{CopyOriginPanelPose();Show(FlightSelectionView.FocusList);NotifySelection("search-results");});
                focusOriginPanel.close?.onClick.AddListener(()=>{CopyOriginPanelPose();Show(FlightSelectionView.FocusList);NotifySelection("search-results");});
                focusOriginPanel.search?.onValueChanged.AddListener(_=>RefreshFocusOrigin());
                var scroll=Find<ScrollRect>(focusOriginPanel.gameObject,"DirectoryScroll");if(scroll!=null)scroll.onValueChanged.AddListener(v=>{if(!restoringScroll)directoryScrollPositions[DirectoryKey(focusOriginPanel.gameObject)]=v.y;});
                foreach (string id in directoryContinents)
                    On(focusOriginPanel.gameObject, "Tab" + id, () =>
                    {
                        pendingFocusContinent = id;
                        RefreshFocusOrigin();
                        globeRoot?.GetComponent<FlightSelectionGlobeAdapter>()?.FocusContinent(id);
                    });
                focusOriginPanel.gameObject.SetActive(false);
            }
            if(continentPreferencePanel!=null){
                for (int i=0;i<continentPreferencePanel.continents.Length;i++)
                {
                    int bit=1<<i;
                    continentPreferencePanel.continents[i].onValueChanged.AddListener(value=>
                    {
                        if (!continentPreferencePanel.isActiveAndEnabled ||
                            CurrentView!=FlightSelectionView.FocusList || !draft.focusAnyOrigin) return;
                        int mask=value ? draft.focusPreferredContinents|bit : draft.focusPreferredContinents&~bit;
                        QueueFocusPreference(mask);
                    });
                }
                continentPreferencePanel.clear.onClick.AddListener(()=>QueueFocusPreference(0));
                continentPreferencePanel.close.onClick.AddListener(()=>continentPreferencePanel.gameObject.SetActive(false));continentPreferencePanel.gameObject.SetActive(false);
            }
            if (recommendationToolbar != null)
            {
                if (recommendationToolbar.refresh != null)
                    recommendationToolbar.refresh.onClick.AddListener(RefreshRecommendations);
                if (recommendationToolbar.preferences != null)
                    recommendationToolbar.preferences.onClick.AddListener(ToggleDestinationPreferences);
            }
        }
        void ToggleDestinationPreferences()
        {
            if (CurrentView != FlightSelectionView.FocusList || !draft.focusAnyOrigin ||
                !HasFlightCatalog || continentPreferencePanel == null) return;

            bool open = !continentPreferencePanel.gameObject.activeSelf;
            if (open)
            {
                continentPreferencePanel.transform.SetPositionAndRotation(
                    ui03Routes.transform.position + flightSelectionRoot.TransformVector(continentPreferenceOffset),
                    ui03Routes.transform.rotation);
                RefreshPreferenceChecks();
            }
            continentPreferencePanel.gameObject.SetActive(open);
        }

        void OpenFocusOrigin()
        {
            if(focusOriginPanel==null){returnFromOrigin=FlightSelectionView.FocusList;Show(FlightSelectionView.Origin);return;}
            focusOriginPanel.transform.SetPositionAndRotation(ui03Routes.transform.position,ui03Routes.transform.rotation);
            SetText(focusOriginPanel.gameObject, "SetSetoff", "Choose departure");
            pendingFocusAny=draft.focusAnyOrigin;pendingFocusCity=pendingFocusAny?null:draft.originCityId;pendingFocusAirport=pendingFocusAny?null:draft.originAirportId;
            pendingFocusContinent="All";pendingFocusShortcut=null;focusOriginPanel.search?.SetTextWithoutNotify("");Show(FlightSelectionView.FocusOrigin);RefreshFocusOrigin();
        }
        void SetPendingFocusOrigin(string city, string airport = null, string shortcut = null)
        {
            pendingFocusAny = false;
            pendingFocusCity = city;
            pendingFocusAirport = airport;
            pendingFocusShortcut = shortcut;
            RefreshFocusOrigin();
            globeRoot?.GetComponent<FlightSelectionGlobeAdapter>()?.FocusCity(city);
        }
        void CopyOriginPanelPose(){if(focusOriginPanel!=null)ui03Routes.transform.SetPositionAndRotation(focusOriginPanel.transform.position,focusOriginPanel.transform.rotation);}
        void BindFocusShortcut(string name)
        {
            On(focusOriginPanel.gameObject, name, () =>
            {
                FocusShortcut(name, out var city, out var airport);
                if (city != null) SetPendingFocusOrigin(city.cityId, airport, name);
            });
        }

        void FocusShortcut(string name, out CityRecord city, out string airport)
        {
            TryLoadDepartureProfile(out var profile);
            bool home = name == "HomeAirportOrigin";
            airport = home ? profile?.Store?.Data?.homeAirportId : profile?.LastArrivalAirport();
            string cityId = CityOfAirport(airport);
            if (cityId == null && home && string.IsNullOrEmpty(airport))
                cityId = UnityEngine.PlayerPrefs.GetString("airplane-mode.home-city-v2", "");
            city = City(cityId);
        }

        void RefreshFocusShortcut(string name)
        {
            var button = Find<Button>(focusOriginPanel.gameObject, name);
            if (button == null) return;
            FocusShortcut(name, out var city, out var airport);
            SetText(button.gameObject, "CityName", city?.name ?? "—");
            button.interactable = city != null;
            if (button.image != null)
                button.image.color = city != null && !pendingFocusAny &&
                    (pendingFocusShortcut == name || (pendingFocusShortcut == null &&
                        pendingFocusCity == city.cityId && pendingFocusAirport == airport)) ? selected : idle;
        }

        void RefreshFocusOrigin()
        {
            if(focusOriginPanel==null||!focusOriginPanel.gameObject.activeSelf)return;
            focusOriginPanel.anyOrigin.image.color=pendingFocusAny?selected:idle;focusOriginPanel.confirm.interactable=pendingFocusAny||City(pendingFocusCity)!=null;
            RefreshFocusShortcut("LastArrivalOrigin");
            RefreshFocusShortcut("HomeAirportOrigin");
            RefreshDirectory(focusOriginPanel.gameObject,true);
        }
        List<RouteRecord> QueryFocusRecommendations()
        {
            string criteria=draft.focusMinutes+"|"+(draft.focusAnyOrigin?"*":draft.originAirportId??draft.originCityId)+"|"+draft.recommendationSort+"|"+(draft.focusAnyOrigin?draft.focusPreferredContinents:0);
            if(criteria!=focusCriteria){focusCriteria=criteria;focusBatch=0;}
            var preferred = draft.focusAnyOrigin && draft.focusPreferredContinents != 0
                ? preferenceContinents.Where((_, index) => (draft.focusPreferredContinents & (1 << index)) != 0).ToArray()
                : null;
            allFocusRecommendations = FlightMatcher.Candidates(repository?.Catalog, draft.originCityId, draft.focusMinutes,
                draft.focusAnyOrigin, RecommendationSort.BestTime, destinationContinents: preferred,
                originAirportId: draft.originAirportId, enforceArrivalMatch: true);
            return FlightMatcher.Batch(allFocusRecommendations,dataSettings.candidateCount,focusBatch);
        }
        bool HasFlightCatalog => (repository?.Catalog?.routes?.Length ?? 0) > 0;

        void RefreshRecommendations()
        {
            if (HasFlightCatalog)
            {
                RefreshFocusBatch();
                return;
            }

            TryOpenRepository();
            Refresh();
            NotifySelection("search-results");
        }

        void RefreshFocusBatch()
        {
            if(draft.mode!=JourneyMode.FocusFlight||allFocusRecommendations.Count<=dataSettings.candidateCount)return;
            focusBatch=(focusBatch+1)%allFocusRecommendations.Count;draft.selectedRouteId=null;draft.destinationCityId=null;previewCriteriaCaptured=false;routeScrollPosition=1;
            Recompute();Refresh();NotifySelection("search-results");SaveDraft();
        }
        void QueueFocusPreference(int mask)
        {
            if (draft.focusPreferredContinents==mask) return;
            draft.focusPreferredContinents=mask;
            focusPreferencePending=true;
        }

        void ApplyPendingFocusPreference()
        {
            if (!focusPreferencePending) return;
            focusPreferencePending=false;
            SaveDraft();
            if (draft.mode!=JourneyMode.FocusFlight || !draft.focusAnyOrigin ||
                CurrentView!=FlightSelectionView.FocusList || !flightSelectionRoot.gameObject.activeInHierarchy) return;
            focusBatch=0;draft.selectedRouteId=null;draft.destinationCityId=null;previewCriteriaCaptured=false;routeScrollPosition=1;
            Recompute();Refresh();RefreshPreferenceChecks();NotifySelection("search-results");
        }
        void RefreshPreferenceChecks()
        {
            if(continentPreferencePanel==null)return;
            for(int i=0;i<continentPreferencePanel.continents.Length;i++)continentPreferencePanel.continents[i].SetIsOnWithoutNotify((draft.focusPreferredContinents&(1<<i))!=0);
        }
        void UpdateDiscoveryVisibility()
        {
            if(focusOriginPanel!=null)focusOriginPanel.gameObject.SetActive(CurrentView==FlightSelectionView.FocusOrigin);
            bool focus=draft.mode==JourneyMode.FocusFlight;
            if(continentPreferencePanel!=null&&(!focus||!draft.focusAnyOrigin||CurrentView!=FlightSelectionView.FocusList))continentPreferencePanel.gameObject.SetActive(false);
            if (recommendationToolbar == null) return;
            if (recommendationToolbar.bestTime != null) recommendationToolbar.bestTime.gameObject.SetActive(false);
            if (recommendationToolbar.distance != null) recommendationToolbar.distance.gameObject.SetActive(false);
            var refresh = recommendationToolbar.refresh;
            if (refresh == null) return;

            bool focusResults = focus && CurrentView == FlightSelectionView.FocusList;
            bool destinationResults = draft.mode == JourneyMode.DestinationJourney &&
                CurrentView == FlightSelectionView.Destination && draft.locationSearched && !destinationConfirmation;
            bool retry = !HasFlightCatalog && (focusResults || destinationResults);
            var preferences = recommendationToolbar.preferences;
            if (preferences != null)
            {
                preferences.gameObject.SetActive(focusResults && draft.focusAnyOrigin && HasFlightCatalog &&
                    continentPreferencePanel != null);
                if (preferences.image != null)
                    preferences.image.color = draft.focusPreferredContinents == 0 ? idle : selected;
            }
            refresh.gameObject.SetActive(focusResults || retry);
            refresh.interactable = retry || (focusResults && dataSettings != null &&
                allFocusRecommendations.Count > dataSettings.candidateCount);
            if (refresh.image != null)
                refresh.image.color = refresh.interactable ? idle : new Color(.18f,.25f,.32f,.4f);

            var origin = Find<RectTransform>(ui03Routes, "OriginButton");
            if (focus && !usesAuthoredResultsLayout && origin != null)
            {
                origin.sizeDelta = new Vector2(350, 46);
                origin.anchoredPosition = new Vector2(-30, destinationResultsHeight * .5f - 80);
                if (origin.TryGetComponent<BoxCollider>(out var hit)) hit.size = new Vector3(350, 46, 8);
            }
        }
        void PlaceFocusDiscovery(){Place(focusOriginPanel==null?null:focusOriginPanel.gameObject,rightPanelPosition,sidePanelInwardDegrees);Place(continentPreferencePanel==null?null:continentPreferencePanel.gameObject,rightPanelPosition+continentPreferenceOffset,sidePanelInwardDegrees);}
    }
}

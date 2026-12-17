using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.Flights
{
    public sealed partial class FlightSelectionPanelController
    {
        Button locationSearch, resultsOrigin;
        TMP_Text resultsFocusOriginLabel, departureFilterLabel;
        RectTransform departureFilterVisual, departureCheckBox, departureCheckMark;
        int timeBeforeEdit;
        int? customDurationBeforeEdit;
        bool customSelectionBeforeEdit;
        int TimeEditorMinutes => draft.focusMinutes;
        int MinimumTimeEditorMinutes => dataSettings.minimumFocusMinutes;

        void OpenSessionTimeEditor()
        {
            editingConfirmationTime = true;
            confirmationReturn = CurrentView;
            splitBeforeTimeEdit = confirmSplit;
            timeBeforeEdit = TimeEditorMinutes;
            customDurationBeforeEdit = lastCustomDuration;
            customSelectionBeforeEdit = customDurationSelected;
            ui04Destination.SetActive(false);
            ui03Routes.SetActive(false);
            ui05Confirm.SetActive(false);
            ui02Duration.SetActive(true);
            CloseKeypad();
            Refresh();
        }

        void BackFromTimeEditor()
        {
            if (!editingConfirmationTime)
            {
                Show(FlightSelectionView.Home);
                return;
            }

            draft.focusMinutes = timeBeforeEdit;
            lastCustomDuration = customDurationBeforeEdit;
            customDurationSelected = customSelectionBeforeEdit;
            confirmSplit = splitBeforeTimeEdit;
            Show(confirmationReturn);
        }

        void ApplyTimeEditor()
        {
            var pad = Find<RectTransform>(ui02Duration, "NumericPad");
            if (pad != null && pad.gameObject.activeSelf)
            {
                if (!TryKeypadDuration(out _)) return;
                CommitKeypad();
            }
            if (editingConfirmationTime)
            {
                confirmationMinutes = draft.focusMinutes;
                hasConfirmationTime = true;
                Show(confirmationReturn);
            }
            else SearchFlights();
        }

        void EnterLocationMode()
        {
            draft.mode = JourneyMode.DestinationJourney;
            ClearLocationDeparture();
            locationDurationBand = 0;
            draft.locationDestinationSpecified = false;
            draft.locationSearched = false;
            draft.selectedRouteId = null;
            draft.destinationCityId = null;
            Recompute();
            Show(FlightSelectionView.Destination);
        }

        void ClearLocationDeparture()
        {
            draft.locationOriginSpecified = false;
            draft.originCityId = null;
            draft.originAirportId = null;
        }

        void OnResultsOriginPressed()
        {
            if (draft.mode == JourneyMode.FocusFlight)
            {
                OpenOrigin(FlightSelectionView.FocusList);
                return;
            }
            if (!draft.locationSearched || !draft.locationDestinationSpecified || !HasFlightCatalog) return;
            if (!draft.locationOriginSpecified)
            {
                OpenOrigin(FlightSelectionView.Destination);
                return;
            }

            ClearLocationDeparture();
            draft.selectedRouteId = null;
            previewCriteriaCaptured = false;
            routeScrollPosition = 1;
            Recompute();
            Refresh();
            SaveDraft();
            NotifySelection("location-criteria");
        }

        void BuildLocationControls()
        {
            var authoredToolbar = Find<RecommendationToolbarView>(ui03Routes, "RecommendationToolbar");
            if (authoredToolbar != null)
            {
                usesAuthoredResultsLayout = true;
                foreach (var toolbar in ui03Routes.GetComponentsInChildren<RecommendationToolbarView>(true))
                    if (toolbar != authoredToolbar) toolbar.gameObject.SetActive(false);
                recommendationToolbar = authoredToolbar;
            }

            resultsOrigin = Find<Button>(ui03Routes, "OriginButton");
            if (resultsOrigin != null)
            {
                resultsFocusOriginLabel = Find<TMP_Text>(resultsOrigin.gameObject, "Label");
                departureFilterVisual = Find<RectTransform>(resultsOrigin.gameObject, "DepartureFilter");
                departureFilterLabel = Find<TMP_Text>(resultsOrigin.gameObject, "DepartureFilterLabel");
                departureCheckBox = Find<RectTransform>(resultsOrigin.gameObject, "DepartureCheckBox");
                departureCheckMark = Find<RectTransform>(resultsOrigin.gameObject, "DepartureCheckMark");
            }

            locationSearch = Find<Button>(ui04Destination, "LocationSearch");
            if (locationSearch != null) locationSearch.onClick.AddListener(SearchFlights);
        }
        void ReturnFromJourneyConfirmation()
        {
            if(draft.mode==JourneyMode.Resume&&GetComponent<VerifiedJourneyCoordinator>()?.SelectedPending!=null){GetComponent<VerifiedJourneyCoordinator>().OpenPendingList();return;}
            if(draft.mode==JourneyMode.DestinationJourney){destinationConfirmation=false;draft.locationSearched=true;Show(FlightSelectionView.Destination);NotifySelection("search-results");}
            else Show(draft.mode==JourneyMode.FocusFlight?FlightSelectionView.FocusList:FlightSelectionView.Home);
        }
        void RefreshLocationControls()
        {
            bool location=draft.mode==JourneyMode.DestinationJourney;
            LayoutExpandedLocationResults(location||draft.mode==JourneyMode.FocusFlight);
            bool resume=draft.mode==JourneyMode.Resume;
            SetText(ui02Duration,"HeaderTitle",resume?"RESUME  >":location?"DESTINATION  >":"FOCUS FLIGHT    >");
            SetText(ui02Duration, "SetTime", resume ? "Session time" : "Set focus time");
            var apply=Find<Button>(ui02Duration,"FindButton");var applyLabel=apply != null ? apply.GetComponentInChildren<TMP_Text>(true) : null;if(applyLabel!=null)applyLabel.text=location||resume?"APPLY TIME":"FIND FLIGHTS";
            var originLabel = Find<TMP_Text>(ui03Routes, "OriginText");
            var focusLabel = Find<TMP_Text>(ui03Routes, "FocusText");
            if (originLabel != null) originLabel.gameObject.SetActive(!location);
            if (focusLabel != null) focusLabel.gameObject.SetActive(false);
            if (resultsOrigin != null)
            {
                resultsOrigin.gameObject.SetActive(draft.mode == JourneyMode.FocusFlight || (location && draft.locationSearched && HasFlightCatalog));
                bool useSharedLabel = location || (resultsFocusOriginLabel == null && originLabel == null);
                if (departureFilterVisual != null) departureFilterVisual.gameObject.SetActive(useSharedLabel);
                if (departureCheckBox != null) departureCheckBox.gameObject.SetActive(location);
                if (resultsFocusOriginLabel != null)
                    resultsFocusOriginLabel.gameObject.SetActive(!location || departureFilterVisual == null);
                if (departureCheckMark != null) departureCheckMark.gameObject.SetActive(location && draft.locationOriginSpecified);
                string focusOriginText = draft.focusAnyOrigin ? "Any origin" : OriginDisplayName();
                if (location)
                {
                    var label = departureFilterLabel != null ? departureFilterLabel : resultsFocusOriginLabel;
                    if (label != null)
                        label.text = draft.locationOriginSpecified ? "From: " + OriginDisplayName() : "Choose departure (optional)";
                }
                else
                {
                    var label = resultsFocusOriginLabel ?? departureFilterLabel;
                    if (label != null) label.text = focusOriginText;
                }
            }
            if (locationSearch == null) return;
            locationSearch.interactable = draft.locationDestinationSpecified;
            var searchLabel = locationSearch.GetComponentInChildren<TMP_Text>(true);
            if (searchLabel != null)
                searchLabel.text = draft.locationDestinationSpecified ? "Flights to " + City(draft.destinationCityId)?.name : "Search flights";
        }
    }
}

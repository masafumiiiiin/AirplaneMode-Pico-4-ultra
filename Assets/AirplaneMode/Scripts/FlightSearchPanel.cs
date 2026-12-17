using System;
using System.Collections.Generic;
using AirplaneMode.Home;
using AirplaneMode.CheckIn;
using AirplaneMode.Cabin;
using AirplaneMode.Tickets;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Flights
{
    public sealed class FlightSearchPanel : MonoBehaviour
    {
        [Tooltip("Retain the old UI in earlier scenes. Stage12 uses this component only as a check-in/session adapter.")]
        public bool legacyUiEnabled=true;
        public enum FlightSort { MatchDuration, DurationAscending, DurationDescending, DistanceAscending, DistanceDescending }
        public FlightSearchSession session;
        public CheckInPanel checkIn;
        public FlightSessionManager journey;
        public TicketPrintController quickTicket;
        public CabinExperienceController quickCabin;
        public GlobeRouteDisplay globe;
        public GameObject largeGlobe;
        public RectTransform root;
        public InputField daysField, hoursField, minutesField;
        public Button searchButton, closeButton;
        public Button[] quickButtons;
        public Button[] candidateButtons;
        public Text[] candidateLabels;
        public FlightInfoView[] candidateViews;
        public Text details;
        public FlightInfoView detailsView;
        public FlightInfoView selectedRouteView;
        public GameObject selectedRoutePanel;
        public Button enterSeatButton;
        public Text status;
        public Button durationSortButton, distanceSortButton;
        [SerializeField, Tooltip("Current candidate sort order.")] private FlightSort sortOrder = FlightSort.MatchDuration;
        [SerializeField, Tooltip("Initial simulated study flight duration in minutes.")]
        [Range(25, 4320)] private int initialFocusMinutes = 420;
        List<FlightRouteSample> candidates = new();
        DateTime simulatedDepartureUtc;

        void Start()
        {
            if(!legacyUiEnabled)return;
            if (root != null) root.gameObject.SetActive(false);
            if (largeGlobe != null) largeGlobe.SetActive(false);
            if (selectedRoutePanel != null) selectedRoutePanel.SetActive(false);
            searchButton.onClick.AddListener(Search);
            closeButton.onClick.AddListener(Hide);
            int[] quick = { 25, 50, 90 };
            for (int i = 0; i < quickButtons.Length && i < quick.Length; i++)
            {
                int value = quick[i];
                quickButtons[i].onClick.AddListener(() => SetQuick(value));
            }
            for (int i = 0; i < candidateButtons.Length; i++)
            {
                int index = i;
                candidateButtons[i].onClick.AddListener(() => SelectCandidate(index));
            }
            if (durationSortButton != null) durationSortButton.onClick.AddListener(SortByDuration);
            if (distanceSortButton != null) distanceSortButton.onClick.AddListener(SortByDistance);
            if (enterSeatButton != null) enterSeatButton.onClick.AddListener(() => checkIn?.Show());
            SetQuick(initialFocusMinutes);
        }

        public void Show()
        {
            if(quickCabin?.OwnsFocusSession==true)return;
            if(!legacyUiEnabled){FindAnyObjectByType<FlightSelectionPanelController>()?.Open();return;}
            if (root == null) return;
            checkIn?.Hide();
            journey?.BeginFlightSearch();
            root.gameObject.SetActive(true);
            if (largeGlobe != null) largeGlobe.SetActive(true);
            if (selectedRoutePanel != null) selectedRoutePanel.SetActive(false);
            Search();
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
            if (largeGlobe != null) largeGlobe.SetActive(false);
            if (selectedRoutePanel != null) selectedRoutePanel.SetActive(false);
        }

        void SetQuick(int minutes)
        {
            daysField.text = "0";
            hoursField.text = (minutes / 60).ToString();
            minutesField.text = (minutes % 60).ToString();
            Search();
        }

        public void Search()
        {
            if(!legacyUiEnabled)return;
            if (session?.Data == null || session.config == null) return;
            int.TryParse(daysField.text, out int days);
            int.TryParse(hoursField.text, out int hours);
            int.TryParse(minutesField.text, out int mins);
            long total = Math.Max(0, days) * 1440L + Math.Max(0, hours) * 60L + Math.Max(0, mins);
            session.focusMinutes = FlightRouteMath.RoundedFocus((int)Math.Min(total, int.MaxValue), session.config);
            candidates = FlightRouteMath.Match(session.Data.routes, session.focusMinutes, session.config);
            long utcTicks = DateTime.UtcNow.Ticks;
            long step = TimeSpan.FromMinutes(5).Ticks;
            simulatedDepartureUtc = new DateTime(((utcTicks + step - 1) / step) * step, DateTimeKind.Utc);
            session.simulatedDepartureUtcTicks = simulatedDepartureUtc.Ticks;
            status.text = "";
            SortCandidates();
            session.selectedRouteId = null;
            globe?.ClearSelection();
            RefreshList();
            if (selectedRoutePanel != null) selectedRoutePanel.SetActive(false);
            if (candidates.Count == 0)
            {
                details.text = "没有符合时长的航线";
                if (detailsView != null) detailsView.gameObject.SetActive(false);
                if (selectedRoutePanel != null) selectedRoutePanel.SetActive(false);
            }
        }

        public void SortByDuration()
        {
            sortOrder = sortOrder == FlightSort.DurationAscending ? FlightSort.DurationDescending : FlightSort.DurationAscending;
            SortCandidates(); RefreshList();
        }

        public void SortByDistance()
        {
            sortOrder = sortOrder == FlightSort.DistanceAscending ? FlightSort.DistanceDescending : FlightSort.DistanceAscending;
            SortCandidates(); RefreshList();
        }

        void SortCandidates()
        {
            if (sortOrder == FlightSort.MatchDuration) return;
            candidates.Sort((a, b) =>
            {
                int aValue = sortOrder == FlightSort.DurationAscending || sortOrder == FlightSort.DurationDescending ?
                    a.publishedDurationMinutes : FlightRouteMath.DistanceKm(session.Airport(a.from), session.Airport(a.to));
                int bValue = sortOrder == FlightSort.DurationAscending || sortOrder == FlightSort.DurationDescending ?
                    b.publishedDurationMinutes : FlightRouteMath.DistanceKm(session.Airport(b.from), session.Airport(b.to));
                int order = aValue.CompareTo(bValue);
                if (sortOrder == FlightSort.DurationDescending || sortOrder == FlightSort.DistanceDescending) order = -order;
                return order == 0 ? string.CompareOrdinal(a.id, b.id) : order;
            });
        }

        void RefreshList()
        {
            for (int i = 0; i < candidateButtons.Length; i++)
            {
                bool visible = i < candidates.Count;
                candidateButtons[i].gameObject.SetActive(visible);
                if (visible)
                {
                    var route = candidates[i];
                    var from = session.Airport(route.from);
                    var to = session.Airport(route.to);
                    DateTime arrival = simulatedDepartureUtc.AddMinutes(route.publishedDurationMinutes);
                    int km = FlightRouteMath.DistanceKm(from, to);
                    if (candidateViews != null && i < candidateViews.Length && candidateViews[i] != null)
                        candidateViews[i].Bind(route, from, to, simulatedDepartureUtc, km);
                    else candidateLabels[i].text = $"{from?.city ?? route.from} ({route.from})  →  {to?.city ?? route.to} ({route.to})\n" +
                        $"Simulated UTC {simulatedDepartureUtc:MM-dd HH:mm} → {arrival:MM-dd HH:mm}  ·  {route.publishedDurationMinutes / 60}h {route.publishedDurationMinutes % 60:00}m  ·  {km:N0} km\n" + route.airline;
                    var colors = candidateButtons[i].colors;
                    colors.normalColor = route.id == session.selectedRouteId ? new Color(.55f,.86f,1f) : Color.white;
                    candidateButtons[i].colors = colors;
                }
            }
            SetSortLabel(durationSortButton, "时长", sortOrder == FlightSort.DurationAscending, sortOrder == FlightSort.DurationDescending);
            SetSortLabel(distanceSortButton, "航程", sortOrder == FlightSort.DistanceAscending, sortOrder == FlightSort.DistanceDescending);
        }

        static void SetSortLabel(Button button, string title, bool ascending, bool descending)
        {
            if (button == null) return;
            var text = button.GetComponentInChildren<Text>(true);
            if (text != null) text.text = title + (ascending ? " ↑" : descending ? " ↓" : " ↕");
        }

        void SelectCandidate(int index)
        {
            if (index < 0 || index >= candidates.Count) return;
            ShowRouteDetails(candidates[index]);
        }

        public void ShowRoute(FlightRouteSample route)
        {
            if(!legacyUiEnabled){Show();return;}
            Show();
            ShowRouteDetails(route);
        }

        void ShowRouteDetails(FlightRouteSample route)
        {
            if (route == null || session == null) return;
            session.selectedRouteId = route.id;
            globe?.Select(route);
            var from = session.Airport(route.from);
            var to = session.Airport(route.to);
            string routePlace = from == null || to == null ? route.id :
                (string.IsNullOrEmpty(from.airportName) ? from.city : from.airportName) + " (" + route.from + ")  →  " +
                (string.IsNullOrEmpty(to.airportName) ? to.city : to.airportName) + " (" + route.to + ")";
            int km = FlightRouteMath.DistanceKm(from, to);
            DateTime arrival = simulatedDepartureUtc.AddMinutes(route.publishedDurationMinutes);
            if (selectedRoutePanel != null) selectedRoutePanel.SetActive(true);
            if (selectedRouteView != null) selectedRouteView.Bind(route, from, to, simulatedDepartureUtc, km);
            if (detailsView != null)
            {
                detailsView.gameObject.SetActive(true);
                detailsView.Bind(route, from, to, simulatedDepartureUtc, km);
            }
            else details.text = routePlace + "\n" +
                $"Simulated UTC {simulatedDepartureUtc:MM-dd HH:mm} → {arrival:MM-dd HH:mm}  ·  {route.publishedDurationMinutes} min ·  {route.airline}  ·  {km:N0} km";
            for (int i = 0; i < candidateButtons.Length; i++)
            {
                var colors = candidateButtons[i].colors;
                colors.normalColor = i < candidates.Count && candidates[i].id == route.id ?
                    new Color(.55f, .86f, 1f) : Color.white;
                candidateButtons[i].colors = colors;
            }
            if (journey != null && journey.flowMode == BoardingFlowMode.QuickStudy)
            {
                journey.ApplyQuickDefaults();
                if (journey.ConfirmPreferences() && quickTicket != null &&
                    quickTicket.IssueQuickVirtualTicket() && quickCabin != null)
                    quickCabin.TryEnter(CabinMode.MRWindow);
            }
        }
    }
}

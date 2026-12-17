using System;
using System.Globalization;
using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Home
{
    /// <summary>Displays the selected simulated flight on the floor kiosk's own screen.</summary>
    public sealed class KioskFlightScreen : MonoBehaviour
    {
        public FlightSessionManager session;
        public CabinExperienceController cabin;
        public Text flightCode, airline, departure, arrival, departureTime, arrivalTime, seat, status;
        (string selected, string reference, long departure, bool confirmed,
            SeatRegion region, SeatSide side, JourneyState state, bool paused) previousKey;

        void OnEnable() => Refresh(true);
        void Update() => Refresh(false);

        public void Refresh(bool force)
        {
            var search = session == null ? null : session.search;
            string routeId = session?.RouteId;
            var reference = search?.VerifiedReference(routeId);
            var depart = string.IsNullOrEmpty(routeId) ? DateTime.MinValue
                : search.EnsureSimulatedDepartureUtc();
            bool confirmed = session?.ConfirmationCurrent == true;
            var state = session?.state ?? JourneyState.Home;
            var region = session?.seatRegion ?? SeatRegion.MidWing;
            var side = session?.seatSide ?? SeatSide.LeftWindow;
            bool paused = cabin != null && cabin.OwnsFocusSession && cabin.paused;
            var key = (routeId, reference?.routeId, depart.Ticks, confirmed, region, side, state, paused);
            if (!force && key == previousKey) return;
            previousKey = key;

            FlightRouteSample route = null;
            if (!string.IsNullOrEmpty(routeId) && search?.Data?.routes != null)
                foreach (var candidate in search.Data.routes)
                    if (candidate.id == routeId) { route = candidate; break; }

            if (route == null)
            {
                Set(flightCode, "AIRPLANE MODE");
                Set(airline, "Simulated flight");
                Set(departure, "Select a flight");
                Set(arrival, "");
                Set(departureTime, "");
                Set(arrivalTime, "");
                Set(seat, "");
                Set(status, "Waiting for a flight");
                return;
            }

            var from = search.Airport(route.from);
            var to = search.Airport(route.to);
            var arrive = depart == DateTime.MinValue ? DateTime.MinValue
                : depart.AddMinutes(route.publishedDurationMinutes);
            if (DateTimeOffset.TryParse(reference?.arrivalUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var recordedArrival) && recordedArrival.UtcDateTime > depart)
                arrive = recordedArrival.UtcDateTime;

            string number = reference?.flightNumber;
            string carrier = reference?.carrierCode;
            Set(flightCode, string.IsNullOrEmpty(number) ? route.id
                : string.IsNullOrEmpty(carrier) || number.StartsWith(carrier, StringComparison.OrdinalIgnoreCase)
                    ? number : carrier + number);
            Set(airline, route.airline);
            Set(departure, (from?.city ?? route.from) + "  " + route.from);
            Set(arrival, (to?.city ?? route.to) + "  " + route.to);
            Set(departureTime, FormatUtc(depart));
            Set(arrivalTime, FormatUtc(arrive));

            string regionLabel = region switch
            {
                SeatRegion.Front => "Front",
                SeatRegion.Rear => "Rear",
                _ => "Over wing"
            };
            string sideLabel = side == SeatSide.LeftWindow ? "Left window" : "Right window";
            Set(seat, confirmed || state == JourneyState.SeatSelect
                ? regionLabel + " · " + sideLabel : "Seat pending");
            Set(status, state switch
            {
                JourneyState.InFlight => paused ? "Paused" : "In flight",
                JourneyState.Paused => "Paused",
                JourneyState.Interrupted or JourneyState.ResumePending => "Journey on hold",
                JourneyState.Arrival or JourneyState.Archived => "Arrived",
                JourneyState.TicketPrinting => "Printing boarding pass",
                _ => confirmed ? "Ready to board" : "Check-in pending"
            });
        }

        static string FormatUtc(DateTime time) => time == DateTime.MinValue
            ? "--:--" : time.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";

        static void Set(Text label, string value)
        {
            if (label != null) label.text = value;
        }
    }
}

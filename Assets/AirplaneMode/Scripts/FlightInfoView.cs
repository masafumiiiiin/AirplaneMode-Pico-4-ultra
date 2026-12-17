using System;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Flights
{
    /// <summary>Reusable, individually positionable fields for a flight card or route detail strip.</summary>
    public sealed class FlightInfoView : MonoBehaviour
    {
        public Text origin;
        public Text destination;
        [Tooltip("Country flag immediately before the origin. Position this Image independently in the scene.")]
        public Image originFlag;
        [Tooltip("Country flag immediately before the destination. Position this Image independently in the scene.")]
        public Image destinationFlag;
        [Tooltip("Optional independently positionable origin-to-destination arrow.")]
        public Text directionArrow;
        public Text departureTime;
        public Text arrivalTime;
        public Text duration;
        public Text distance;
        public Text airline;
        public bool fullAirportNames;

        public void Bind(FlightRouteSample route, AirportSample from, AirportSample to,
            DateTime departureUtc, int distanceKm)
        {
            DateTime arrivalUtc = departureUtc.AddMinutes(route.publishedDurationMinutes);
            origin.text = Place(from, route.from);
            destination.text = Place(to, route.to);
            BindFlag(originFlag, from);
            BindFlag(destinationFlag, to);
            if (directionArrow != null) directionArrow.text = "→";
            departureTime.text = departureUtc.ToString("MM-dd HH:mm");
            arrivalTime.text = arrivalUtc.ToString("MM-dd HH:mm");
            duration.text = $"{route.publishedDurationMinutes / 60}h {route.publishedDurationMinutes % 60:00}m";
            distance.text = $"{distanceKm:N0} km";
            airline.text = route.airline;
        }

        static void BindFlag(Image image, AirportSample airport)
        {
            if (image == null) return;
            string code = airport == null ? null : airport.country switch
            {
                "United Arab Emirates" => "ae",
                "France" => "fr",
                "Germany" => "de",
                "South Korea" => "kr",
                "Singapore" => "sg",
                "Malaysia" => "my",
                "Japan" => "jp",
                _ => null
            };
            image.sprite = string.IsNullOrEmpty(code) ? null : Resources.Load<Sprite>("Flags/" + code);
            image.enabled = image.sprite != null;
        }

        string Place(AirportSample airport, string iata)
        {
            if (airport == null) return iata;
            string name = fullAirportNames && !string.IsNullOrEmpty(airport.airportName)
                ? airport.airportName : airport.city;
            return name + " (" + iata + ")";
        }
    }
}

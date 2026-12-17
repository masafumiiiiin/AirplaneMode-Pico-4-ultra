using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirplaneMode.Flights
{
    [Serializable]
    public sealed class AirportSample
    {
        public string iata;
        public string airportName;
        public string city;
        public string country;
        public double latitude;
        public double longitude;
    }

    [Serializable]
    public sealed class FlightRouteSample
    {
        public string id;
        public string airline;
        public string aircraft;
        public string from;
        public string to;
        public int publishedDurationMinutes;
        public string durationSource;
    }

    [Serializable]
    public sealed class FlightRouteData
    {
        public AirportSample[] airports;
        public FlightRouteSample[] routes;
    }

    public static class FlightRouteMath
    {
        public static Vector3 Surface(double latitude, double longitude)
        {
            double lat = latitude * Math.PI / 180.0;
            double lon = longitude * Math.PI / 180.0;
            return new Vector3((float)(Math.Cos(lat) * Math.Sin(lon)),
                (float)Math.Sin(lat), (float)(-Math.Cos(lat) * Math.Cos(lon)));
        }

        public static Vector3 Arc(AirportSample from, AirportSample to, float t, float radius, float arcHeight)
        {
            Vector3 a = Surface(from.latitude, from.longitude);
            Vector3 b = Surface(to.latitude, to.longitude);
            Vector3 direction = Vector3.Slerp(a, b, Mathf.Clamp01(t)).normalized;
            return direction * (radius + Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * arcHeight);
        }

        public static int DistanceKm(AirportSample from, AirportSample to)
        {
            if (from == null || to == null) return 0;
            double latA = from.latitude * Math.PI / 180.0;
            double latB = to.latitude * Math.PI / 180.0;
            double dLat = latB - latA;
            double dLon = (to.longitude - from.longitude) * Math.PI / 180.0;
            double h = Math.Pow(Math.Sin(dLat / 2), 2) +
                       Math.Cos(latA) * Math.Cos(latB) * Math.Pow(Math.Sin(dLon / 2), 2);
            return (int)Math.Round(6371.0 * 2.0 * Math.Asin(Math.Min(1.0, Math.Sqrt(h))));
        }

        public static int RoundedFocus(int minutes, FlightSearchConfig config)
        {
            int step = Mathf.Max(1, config.roundingStepMinutes);
            return Mathf.Clamp(Mathf.RoundToInt(minutes / (float)step) * step,
                config.minimumFocusMinutes, config.maximumFocusMinutes);
        }

        public static List<FlightRouteSample> Match(FlightRouteSample[] routes, int focusMinutes, FlightSearchConfig config)
        {
            var result = new List<FlightRouteSample>();
            if (routes == null) return result;
            result.AddRange(routes);
            result.Sort((a, b) =>
            {
                int difference = Mathf.Abs(a.publishedDurationMinutes - focusMinutes)
                    .CompareTo(Mathf.Abs(b.publishedDurationMinutes - focusMinutes));
                return difference != 0 ? difference : string.CompareOrdinal(a.id, b.id);
            });
            if (!config.allowSimulatedStudyDuration)
                result.RemoveAll(r => Mathf.Abs(r.publishedDurationMinutes - focusMinutes) > config.durationToleranceMinutes);
            if (result.Count > config.candidateCount) result.RemoveRange(config.candidateCount, result.Count - config.candidateCount);
            return result;
        }
    }

}

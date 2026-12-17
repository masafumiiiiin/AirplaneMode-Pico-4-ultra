using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirplaneMode.FlightSelection
{
    [Serializable] public sealed class AirportRecord
    {
        public string airportId, cityId, name;
        public double latitude, longitude;
    }

    [Serializable] public sealed class CityRecord
    {
        public string cityId, name, countryCode, continentId;
        public double latitude, longitude;
        public string[] airportIds;
        public string[] searchAliases;
    }

    [Serializable] public sealed class RouteRecord
    {
        public string routeId, originAirportId, destinationAirportId;
        public int referenceDurationMinutes;
        public string durationType, sourceName, sourceUrlOrDatasetId, retrievedAtUtc;
        public string validFromUtc, validToUtc;
        public string carrierCode,flightNumber,aircraftType,departureUtc,arrivalUtc,departureLocal,arrivalLocal;
        public int sampleCount;
        public int observedMinimumMinutes,observedMaximumMinutes;
        public string observationStartUtc,observationEndUtc,aggregationMethod;
    }

    [Serializable] public sealed class RouteCatalogData
    {
        public bool demoData;
        public bool statisticalReference;
        public string referenceAsOfUtc,referenceDescription;
        public AirportRecord[] airports;
        public CityRecord[] cities;
        public RouteRecord[] routes;
    }

    public static class RouteCatalogValidation
    {
        public static List<string> Validate(RouteCatalogData catalog, DateTime nowUtc, bool allowDemo)
        {
            var errors = new List<string>();
            if (catalog == null) { errors.Add("Catalog is null"); return errors; }
            if (catalog.demoData && !allowDemo) errors.Add("Demo catalog is forbidden outside demo mode");
            var airports = new Dictionary<string, AirportRecord>(StringComparer.Ordinal);
            var cities = new Dictionary<string, CityRecord>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (catalog.airports == null || catalog.cities == null || catalog.routes == null)
            { errors.Add("Catalog arrays must be present"); return errors; }
            foreach (var city in catalog.cities)
            {
                if (city == null || string.IsNullOrEmpty(city.cityId) || !cities.TryAdd(city.cityId, city))
                    errors.Add("Missing or duplicate city id");
                else if (string.IsNullOrEmpty(city.name) || string.IsNullOrEmpty(city.countryCode) ||
                         string.IsNullOrEmpty(city.continentId) || city.latitude < -90 || city.latitude > 90 ||
                         city.longitude < -180 || city.longitude > 180)
                    errors.Add("Invalid city " + city.cityId);
            }
            foreach (var airport in catalog.airports)
            {
                if (airport == null || string.IsNullOrEmpty(airport.airportId) || !airports.TryAdd(airport.airportId, airport))
                    errors.Add("Missing or duplicate airport id");
                else if (!cities.ContainsKey(airport.cityId) || airport.latitude < -90 || airport.latitude > 90 ||
                         airport.longitude < -180 || airport.longitude > 180)
                    errors.Add("Invalid airport " + airport.airportId);
            }
            foreach (var city in catalog.cities)
                if (city != null && city.airportIds != null)
                    foreach (string id in city.airportIds)
                        if (!airports.TryGetValue(id, out var airport) || airport.cityId != city.cityId)
                            errors.Add("City-airport mapping invalid " + city.cityId + "/" + id);
            string durationType = null;
            foreach (var route in catalog.routes)
            {
                if (route == null || string.IsNullOrEmpty(route.routeId) || !ids.Add(route.routeId))
                { errors.Add("Missing or duplicate route id"); continue; }
                if (!airports.ContainsKey(route.originAirportId) || !airports.ContainsKey(route.destinationAirportId) ||
                    route.referenceDurationMinutes <= 0 || string.IsNullOrEmpty(route.durationType) ||
                    string.IsNullOrEmpty(route.sourceName) || string.IsNullOrEmpty(route.sourceUrlOrDatasetId) ||
                    !DateTime.TryParse(route.retrievedAtUtc, out _))
                    errors.Add("Invalid route/provenance " + route.routeId);
                if (route.durationType != "scheduledBlock" && route.durationType != "airborne" &&
                    route.durationType != "observedTypical" &&
                    !(catalog.demoData && route.durationType == "demoSynthetic"))
                    errors.Add("Unsupported duration type " + route.routeId);
                if (durationType == null) durationType = route.durationType;
                else if (durationType != route.durationType) errors.Add("Mixed duration types " + route.routeId);
                if (!string.IsNullOrEmpty(route.validFromUtc) &&
                    (!DateTime.TryParse(route.validFromUtc, out var from) || from.ToUniversalTime() > nowUtc))
                    errors.Add("Route not yet valid " + route.routeId);
                if (!string.IsNullOrEmpty(route.validToUtc) &&
                    (!DateTime.TryParse(route.validToUtc, out var to) || to.ToUniversalTime() < nowUtc))
                    errors.Add("Route expired " + route.routeId);
            }
            return errors;
        }

        public static RouteCatalogData Parse(string json) => JsonUtility.FromJson<RouteCatalogData>(json);
    }

    // This is the only route entry point for the new selection UI. A bad or demo
    // catalog cannot silently turn into production recommendations.
    public sealed class RouteRepository
    {
        public RouteCatalogData Catalog { get; }
        public readonly Dictionary<string,AirportRecord> AirportsById=new(StringComparer.Ordinal);
        public readonly Dictionary<string,CityRecord> CitiesById=new(StringComparer.Ordinal);
        public readonly Dictionary<string,RouteRecord> RoutesById=new(StringComparer.Ordinal);
        public bool IsDemo => Catalog.demoData;
        public RouteRepository(string json, bool allowDemo, DateTime nowUtc)
        {
            var parsed = RouteCatalogValidation.Parse(json);
            var errors = RouteCatalogValidation.Validate(parsed, nowUtc, allowDemo);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("; ", errors));
            OfflineReferenceLibrary.ApplyRecommendationPolicy(parsed);
            Catalog = parsed;
            foreach(var a in parsed.airports)AirportsById.Add(a.airportId,a);
            foreach(var c in parsed.cities)CitiesById.Add(c.cityId,c);
            foreach(var r in parsed.routes)RoutesById.Add(r.routeId,r);
        }

        public List<RouteRecord> Recommend(string originCityId, int focusMinutes,
            float toleranceRatio = 0.1f, int toleranceCapMinutes = 15, int count = 10)
            => FlightMatcher.Recommend(Catalog, originCityId, focusMinutes,
                toleranceRatio, toleranceCapMinutes, count);
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using AirplaneMode.FlightSelection;
using UnityEngine;

namespace AirplaneMode.Flights
{
    public sealed class FlightSearchSession : MonoBehaviour
    {
        public FlightSearchConfig config;
        public TextAsset routeJson;
        public int focusMinutes = 90;
        public string selectedRouteId;
        public long simulatedDepartureUtcTicks;
        public DateTime SimulatedDepartureUtc => simulatedDepartureUtcTicks > 0
            ? new DateTime(simulatedDepartureUtcTicks, DateTimeKind.Utc) : DateTime.MinValue;

        public DateTime EnsureSimulatedDepartureUtc()
        {
            if (simulatedDepartureUtcTicks <= 0)
            {
                var reference=VerifiedReference(selectedRouteId);
                if(reference!=null&&DateTime.TryParse(reference.departureUtc,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AssumeUniversal|System.Globalization.DateTimeStyles.AdjustToUniversal,out var recorded))
                {simulatedDepartureUtcTicks=recorded.ToUniversalTime().Ticks;return SimulatedDepartureUtc;}
                long step = TimeSpan.TicksPerMinute * 5;
                long now = DateTime.UtcNow.Ticks;
                simulatedDepartureUtcTicks = ((now + step - 1) / step) * step;
            }
            return SimulatedDepartureUtc;
        }
        public FlightRouteData Data { get; private set; }
        readonly Dictionary<string,RouteRecord> verifiedReferences=new(StringComparer.Ordinal);
        public RouteRecord VerifiedReference(string legacyRouteId)=>verifiedReferences.TryGetValue(legacyRouteId??"",out var r)?r:null;

        // Archive maps must resolve verified airport pairs after a fresh application launch,
        // even when that route has not been selected again this session.
        public void ImportVerifiedAirportDirectory(RouteCatalogData catalog)
        {
            if(Data==null||catalog?.airports==null||catalog.cities==null||catalog.demoData)return;
            var cities=catalog.cities.ToDictionary(c=>c.cityId);
            var rows=(Data.airports??Array.Empty<AirportSample>()).ToDictionary(a=>a.iata);
            foreach(var airport in catalog.airports)if(cities.TryGetValue(airport.cityId,out var city))
                rows[airport.airportId]=new AirportSample{iata=airport.airportId,airportName=airport.name,city=city.name,country=city.countryCode,latitude=airport.latitude,longitude=airport.longitude};
            Data.airports=rows.Values.ToArray();
        }

        // Keep the airport-pair ID expected by existing ticket/passport code, with a separate
        // immutable source snapshot for the v2 journey. Never derive D from focusMinutes.
        public FlightRouteSample ImportVerifiedRoute(RouteCatalogData catalog,RouteRecord route)
        {
            if(catalog==null||catalog.demoData||route==null||catalog.routes==null||
                !catalog.routes.Any(r=>r.routeId==route.routeId))throw new InvalidOperationException("Verified source route required");
            var errors=RouteCatalogValidation.Validate(catalog,DateTime.UtcNow,false);
            if(errors.Count>0)throw new InvalidOperationException(string.Join("; ",errors));
            route=catalog.routes.First(r=>r.routeId==route.routeId);
            var cities=catalog.cities.ToDictionary(c=>c.cityId);
            var airportRows=(Data?.airports??Array.Empty<AirportSample>()).ToDictionary(a=>a.iata);
            foreach(var code in new[]{route.originAirportId,route.destinationAirportId}){
                var a=catalog.airports.First(a=>a.airportId==code);var city=cities[a.cityId];
                airportRows[code]=new AirportSample{iata=code,airportName=a.name,city=city.name,country=city.countryCode,latitude=a.latitude,longitude=a.longitude};
            }
            var row=new FlightRouteSample{id=route.originAirportId+"-"+route.destinationAirportId,from=route.originAirportId,to=route.destinationAirportId,
                airline=route.carrierCode,aircraft=route.aircraftType,publishedDurationMinutes=route.referenceDurationMinutes,durationSource=route.sourceName};
            var routes=(Data?.routes??Array.Empty<FlightRouteSample>()).Where(r=>r.id!=row.id).Append(row).ToArray();
            var snapshot=JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(route));
            Data=new FlightRouteData{airports=airportRows.Values.ToArray(),routes=routes};verifiedReferences[row.id]=snapshot;
            return row;
        }

        void Awake()
        {
            if (routeJson == null) { Debug.LogError("Flight route JSON missing", this); return; }
            Data = JsonUtility.FromJson<FlightRouteData>(routeJson.text);
            if (Data == null || Data.airports == null || Data.routes == null) Debug.LogError("Flight route JSON invalid", this);
        }

        public AirportSample Airport(string code)
        {
            if (Data?.airports == null) return null;
            foreach (var airport in Data.airports) if (airport.iata == code) return airport;
            return null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace AirplaneMode.FlightSelection
{
    public enum LocationTimeFilter { Unrestricted, WithinFocusTime, NearFocusTime }
    public enum LocationDurationSort { BestMatch, ShortestFirst, LongestFirst }

    // A search filter is independent of the later focus-session budget. Two specified
    // endpoints always query their routes without suppressing long journeys by focus time.
    public static class LocationFlightQuery
    {
        public static List<RouteRecord> Search(RouteCatalogData catalog,string originCityId,string destinationCityId,
            int focusMinutes,LocationTimeFilter filter,LocationDurationSort sort,int maximum=10,RecommendationSort? recommendationSort=null,string originAirportId=null, int durationBand=0)
        {
            var result=new List<RouteRecord>();
            if(catalog?.routes==null||catalog.airports==null||maximum<=0)return result;
            bool origin=!string.IsNullOrEmpty(originCityId),destination=!string.IsNullOrEmpty(destinationCityId);
            if(!origin&&!destination)return result;
            var cities=catalog.airports.ToDictionary(a=>a.airportId,a=>a.cityId,StringComparer.Ordinal);
            var rows=catalog.routes.Where(r=>cities.TryGetValue(r.originAirportId,out var a)&&
                cities.TryGetValue(r.destinationAirportId,out var b)&&a!=b&&
                (!origin||(a==originCityId&&(string.IsNullOrEmpty(originAirportId)||r.originAirportId==originAirportId)))&&(!destination||b==destinationCityId)&&r.referenceDurationMinutes>0);
            if(!(origin&&destination)){
                if(filter!=LocationTimeFilter.Unrestricted&&focusMinutes<=0)return result;
                if(filter==LocationTimeFilter.WithinFocusTime)rows=rows.Where(r=>r.referenceDurationMinutes<=focusMinutes);
                if(filter==LocationTimeFilter.NearFocusTime)rows=rows.Where(r=>Math.Abs((long)r.referenceDurationMinutes-focusMinutes)<=FlightMatcher.RecommendationWindowMinutes);
            }
            rows = durationBand switch
            {
                1 => rows.Where(r => r.referenceDurationMinutes <= 60),
                2 => rows.Where(r => r.referenceDurationMinutes > 60 && r.referenceDurationMinutes <= 120),
                3 => rows.Where(r => r.referenceDurationMinutes > 120),
                _ => rows
            };
            IOrderedEnumerable<RouteRecord> ordered=sort==LocationDurationSort.ShortestFirst?rows.OrderBy(r=>r.referenceDurationMinutes):
                sort==LocationDurationSort.LongestFirst?rows.OrderByDescending(r=>r.referenceDurationMinutes):
                rows.OrderBy(r=>Math.Abs((long)r.referenceDurationMinutes-focusMinutes));
            if(recommendationSort.HasValue){var airports=catalog.airports.ToDictionary(a=>a.airportId);ordered=recommendationSort==RecommendationSort.DistanceDescending?rows.OrderByDescending(r=>RecommendationOrdering.DistanceKm(airports[r.originAirportId],airports[r.destinationAirportId])).ThenBy(r=>Math.Abs((long)r.referenceDurationMinutes-focusMinutes)):rows.OrderBy(r=>Math.Abs((long)r.referenceDurationMinutes-focusMinutes));}
            return ordered.ThenBy(r=>r.routeId,StringComparer.Ordinal).Take(Math.Min(10,maximum)).ToList();
        }
    }
}

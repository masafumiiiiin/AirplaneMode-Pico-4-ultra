using System;
using System.Collections.Generic;

namespace AirplaneMode.FlightSelection
{
    public static class FlightMatcher
    {
        public const int RecommendationWindowMinutes = 15;
        public static List<RouteRecord> Recommend(RouteCatalogData catalog, string originCityId,
            int focusMinutes, float toleranceRatio = 0.1f, int toleranceCapMinutes = 15, int count = 10,
            bool anyOrigin=false,RecommendationSort sort=RecommendationSort.BestTime,int batch=0,IReadOnlyCollection<string> destinationContinents=null)
        {
            return Batch(Candidates(catalog,originCityId,focusMinutes,anyOrigin,sort,destinationContinents),count,batch);
        }
        public static List<RouteRecord> Batch(IReadOnlyList<RouteRecord> candidates,int count,int batch)
        {
            var page=new List<RouteRecord>();count=Math.Min(10,count);if(candidates==null||candidates.Count==0||count<=0)return page;
            int start=(int)((long)Math.Max(0,batch)*count%candidates.Count);
            for(int i=0;i<Math.Min(count,candidates.Count);i++)page.Add(candidates[(start+i)%candidates.Count]);return page;
        }
        public static List<RouteRecord> Candidates(RouteCatalogData catalog,string originCityId,int focusMinutes,bool anyOrigin=false,
            RecommendationSort sort=RecommendationSort.BestTime,IReadOnlyCollection<string> destinationContinents=null,string originAirportId=null, bool enforceArrivalMatch=false, bool allowAnyDuration=false)
        {
            var result = new List<RouteRecord>();
            if (catalog == null || catalog.airports == null || catalog.routes == null ||
                (!anyOrigin&&string.IsNullOrEmpty(originCityId)) || focusMinutes <= 0) return result;
            var airportCities = new Dictionary<string, string>(StringComparer.Ordinal);
            var airports=new Dictionary<string,AirportRecord>(StringComparer.Ordinal);
            foreach (var airport in catalog.airports)
                if (airport != null && !string.IsNullOrEmpty(airport.airportId))
                {airportCities[airport.airportId] = airport.cityId;airports[airport.airportId]=airport;}

            var candidates = new List<RouteRecord>();
            var allowedCities=new HashSet<string>(StringComparer.Ordinal);
            if(destinationContinents!=null&&destinationContinents.Count>0&&catalog.cities!=null)
                foreach(var city in catalog.cities)foreach(string continent in destinationContinents)if(city.continentId==continent){allowedCities.Add(city.cityId);break;}
            foreach (var route in catalog.routes)
                if (route != null && route.referenceDurationMinutes > 0 &&
                    airportCities.TryGetValue(route.originAirportId, out var from) && (anyOrigin||(from==originCityId&&(string.IsNullOrEmpty(originAirportId)||route.originAirportId==originAirportId))) &&
                    airportCities.TryGetValue(route.destinationAirportId, out var to) && to != from && (allowAnyDuration || (enforceArrivalMatch ? Math.Abs(route.referenceDurationMinutes-focusMinutes) <= Math.Min(15d, route.referenceDurationMinutes * .2d) : Math.Abs(route.referenceDurationMinutes-focusMinutes)<=RecommendationWindowMinutes)) &&
                    (destinationContinents==null||destinationContinents.Count==0||allowedCities.Contains(to)))
                    candidates.Add(route);

            candidates.Sort((a, b) =>
            {
                if(sort==RecommendationSort.DistanceDescending){int distance=RecommendationOrdering.DistanceKm(airports[b.originAirportId],airports[b.destinationAirportId]).CompareTo(RecommendationOrdering.DistanceKm(airports[a.originAirportId],airports[a.destinationAirportId]));if(distance!=0)return distance;}
                int delta = Math.Abs(a.referenceDurationMinutes - focusMinutes)
                    .CompareTo(Math.Abs(b.referenceDurationMinutes - focusMinutes));
                return delta != 0 ? delta : string.CompareOrdinal(a.routeId, b.routeId);
            });
            var unique = new List<RouteRecord>();
            var destinations = new HashSet<string>(StringComparer.Ordinal);
            foreach (var route in candidates)
                if (destinations.Add((anyOrigin?airportCities[route.originAirportId]+"|":"")+airportCities[route.destinationAirportId])) unique.Add(route);

            return unique;
        }
    }

    public enum JourneyMode { FocusFlight, DestinationJourney, Resume }

    public readonly struct JourneyPlan
    {
        public readonly int ReferenceDurationMinutes;
        public readonly double SimulationTargetSeconds;
        public readonly double SessionTargetSeconds;
        public readonly bool Adapted;
        public JourneyPlan(int referenceDurationMinutes, double simulationTargetSeconds,
            double sessionTargetSeconds, bool adapted)
        {
            ReferenceDurationMinutes = referenceDurationMinutes;
            SimulationTargetSeconds = simulationTargetSeconds;
            SessionTargetSeconds = sessionTargetSeconds;
            Adapted = adapted;
        }
    }

    public readonly struct JourneyProgress
    {
        public readonly double AccumulatedFocusSeconds, Progress, SessionFocusSeconds;
        public readonly bool Arrived, ArrivalEvent, SessionComplete;
        public JourneyProgress(double accumulated, double progress, double sessionFocus,
            bool arrived, bool arrivalEvent, bool sessionComplete)
        {
            AccumulatedFocusSeconds = accumulated;
            Progress = progress;
            SessionFocusSeconds = sessionFocus;
            Arrived = arrived;
            ArrivalEvent = arrivalEvent;
            SessionComplete = sessionComplete;
        }
    }

    public static class JourneyProgressMath
    {
        public static JourneyPlan Create(int referenceMinutes, int focusMinutes, double lockedTargetSeconds = 0)
        {
            if (referenceMinutes <= 0 || focusMinutes <= 0) throw new ArgumentOutOfRangeException();
            double sessionSeconds = focusMinutes * 60d;
            double simulationTarget = lockedTargetSeconds > 0 ? lockedTargetSeconds : sessionSeconds;
            return new JourneyPlan(referenceMinutes, simulationTarget, sessionSeconds,
                simulationTarget != referenceMinutes * 60d);
        }

        // activeSeconds is only the new, unpaused focus time since the last persisted checkpoint.
        // The caller must persist the returned value before announcing an arrival or changing home city.
        public static JourneyProgress Advance(JourneyPlan plan, double previousAccumulatedSeconds,
            double previousSessionSeconds, double activeSeconds, bool arrivalAlreadyPersisted)
        {
            if (plan.SimulationTargetSeconds <= 0 || plan.SessionTargetSeconds <= 0 ||
                previousAccumulatedSeconds < 0 || previousSessionSeconds < 0 || activeSeconds < 0)
                throw new ArgumentOutOfRangeException();
            double session = Math.Min(plan.SessionTargetSeconds, previousSessionSeconds + activeSeconds);
            double applied = session - previousSessionSeconds;
            double accumulated = previousAccumulatedSeconds + applied;
            bool arrived = accumulated >= plan.SimulationTargetSeconds;
            return new JourneyProgress(accumulated,
                Math.Min(1d, accumulated / plan.SimulationTargetSeconds), session,
                arrived, arrived && !arrivalAlreadyPersisted, session >= plan.SessionTargetSeconds);
        }
    }
}

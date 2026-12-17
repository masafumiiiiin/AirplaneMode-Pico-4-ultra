using System.Linq;
using NUnit.Framework;
namespace AirplaneMode.FlightSelection.Tests
{
    public sealed class FocusBatchPreferenceTests
    {
        static RouteCatalogData Data(){var airports=new System.Collections.Generic.List<AirportRecord>{new(){airportId="O",cityId="O"}};var cities=new System.Collections.Generic.List<CityRecord>{new(){cityId="O",continentId="Asia"}};var routes=new System.Collections.Generic.List<RouteRecord>();for(int i=0;i<25;i++){string id="D"+i;airports.Add(new(){airportId=id,cityId=id,longitude=i+1});cities.Add(new(){cityId=id,continentId=new[]{"Asia","Europe","Africa"}[i%3]});routes.Add(new(){routeId=i.ToString("00"),originAirportId="O",destinationAirportId=id,referenceDurationMinutes=60});}return new(){airports=airports.ToArray(),cities=cities.ToArray(),routes=routes.ToArray()};}
        [Test]public void MultiContinentPreferencesFilterBeforeSortingAndBatching(){var data=Data();var pool=FlightMatcher.Candidates(data,null,60,true,RecommendationSort.DistanceDescending,new[]{"Europe","Africa"});Assert.That(pool.Count,Is.EqualTo(16));var continents=data.cities.ToDictionary(c=>c.cityId,c=>c.continentId);Assert.That(pool.All(r=>continents[r.destinationAirportId]!="Asia"),Is.True);Assert.That(FlightMatcher.Batch(pool,10,1).All(r=>continents[r.destinationAirportId]!="Asia"),Is.True);}
        [Test]public void RefreshChangesBatchWithoutDuplicatesOrDataMutation(){var data=Data();var pool=FlightMatcher.Candidates(data,null,60,true);var a=FlightMatcher.Batch(pool,10,0);var b=FlightMatcher.Batch(pool,10,1);Assert.That(a.Count,Is.EqualTo(10));Assert.That(b.Select(r=>r.routeId).Distinct().Count(),Is.EqualTo(10));Assert.That(a.Select(r=>r.routeId).Intersect(b.Select(r=>r.routeId)),Is.Empty);Assert.That(data.routes.Length,Is.EqualTo(25));Assert.That(FlightMatcher.Batch(pool.Take(3).ToArray(),10,1).Count,Is.EqualTo(3));}
        [Test]public void EmptyPreferredRegionDoesNotFallbackAndClearingRestoresAll(){var data=Data();Assert.That(FlightMatcher.Recommend(data,null,60,anyOrigin:true,destinationContinents:new[]{"Oceania"}),Is.Empty);Assert.That(FlightMatcher.Candidates(data,null,60,true,destinationContinents:new string[0]).Count,Is.EqualTo(25));}
    }
}

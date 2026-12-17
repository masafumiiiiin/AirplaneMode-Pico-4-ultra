using System.Linq;
using NUnit.Framework;
namespace AirplaneMode.FlightSelection.Tests
{
    public sealed class AnyOriginRecommendationTests
    {
        static RouteRecord R(string id,string a,string b,int duration)=>new(){routeId=id,originAirportId=a,destinationAirportId=b,referenceDurationMinutes=duration};
        static RouteCatalogData Data()=>new(){airports=new[]{new AirportRecord{airportId="A",cityId="A",longitude=0},new AirportRecord{airportId="B",cityId="B",longitude=5},new AirportRecord{airportId="C",cityId="C",longitude=20},new AirportRecord{airportId="D",cityId="D",longitude=50}},routes=new[]{R("AB","A","B",60),R("CB","C","B",64),R("DB","D","B",65),R("AC","A","C",75),R("AD","A","D",76),R("BA","B","A",60)}};
        [Test]public void AnyOriginIncludesSeveralOriginsToSameCityButKeepsFifteenMinuteBoundary()
        {
            var rows=FlightMatcher.Recommend(Data(),null,60,anyOrigin:true);
            CollectionAssert.AreEquivalent(new[]{"AB","CB","DB","AC","BA"},rows.Select(r=>r.routeId));
            Assert.That(rows.Count(r=>r.destinationAirportId=="B"),Is.EqualTo(3));
            Assert.That(FlightMatcher.Recommend(Data(),null,60),Is.Empty);
        }
        [Test]public void GlobalDistanceSortRanksAllEligibleRoutesBeforeTakingLimit()
        {
            var data=Data();var rows=FlightMatcher.Recommend(data,null,60,count:2,anyOrigin:true,sort:RecommendationSort.DistanceDescending);
            CollectionAssert.AreEqual(new[]{"DB","AC"},rows.Select(r=>r.routeId));
            Assert.That(data.routes.Single(r=>r.routeId=="AD").referenceDurationMinutes,Is.EqualTo(76));
        }
        [Test]public void SpecificOriginFilterSurvivesDistanceSort()
        {
            var rows=FlightMatcher.Recommend(Data(),"A",60,sort:RecommendationSort.DistanceDescending);
            CollectionAssert.AreEqual(new[]{"AC","AB"},rows.Select(r=>r.routeId));
        }
        [Test]public void LocationSupportsBothExclusiveSortsWithoutChangingMatchingFilter()
        {
            var best=LocationFlightQuery.Search(Data(),null,"B",60,LocationTimeFilter.NearFocusTime,LocationDurationSort.BestMatch,recommendationSort:RecommendationSort.BestTime);
            var distance=LocationFlightQuery.Search(Data(),null,"B",60,LocationTimeFilter.NearFocusTime,LocationDurationSort.BestMatch,recommendationSort:RecommendationSort.DistanceDescending);
            CollectionAssert.AreEqual(new[]{"AB","CB","DB"},best.Select(r=>r.routeId));
            CollectionAssert.AreEqual(new[]{"DB","CB","AB"},distance.Select(r=>r.routeId));
            Assert.That(LocationFlightQuery.Search(Data(),"A","B",5,LocationTimeFilter.NearFocusTime,LocationDurationSort.BestMatch,recommendationSort:RecommendationSort.BestTime).Count,Is.EqualTo(1));
        }
        [Test]public void DistanceIsGreatCircleAndHandlesDateLine()
        {
            Assert.That(RecommendationOrdering.DistanceKm(new AirportRecord{longitude=179},new AirportRecord{longitude=-179}),Is.EqualTo(222.39).Within(.1));
            Assert.That(RecommendationOrdering.DistanceKm(new AirportRecord(),new AirportRecord()),Is.Zero);
        }
    }
}

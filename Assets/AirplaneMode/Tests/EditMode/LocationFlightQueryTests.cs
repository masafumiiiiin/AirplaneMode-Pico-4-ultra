using NUnit.Framework;
namespace AirplaneMode.FlightSelection.Tests
{
    public sealed class LocationFlightQueryTests
    {
        static RouteCatalogData Data()=>new RouteCatalogData{
            airports=new[]{new AirportRecord{airportId="A",cityId="a"},new AirportRecord{airportId="B",cityId="b"},new AirportRecord{airportId="C",cityId="c"}},
            routes=new[]{new RouteRecord{routeId="ab",originAirportId="A",destinationAirportId="B",referenceDurationMinutes=60},new RouteRecord{routeId="ac",originAirportId="A",destinationAirportId="C",referenceDurationMinutes=180},new RouteRecord{routeId="cb",originAirportId="C",destinationAirportId="B",referenceDurationMinutes=120}}};
        [Test]public void DestinationOnlySearchesIncomingRoutesAndSorts(){var r=LocationFlightQuery.Search(Data(),null,"b",25,LocationTimeFilter.Unrestricted,LocationDurationSort.LongestFirst);Assert.AreEqual("cb",r[0].routeId);Assert.AreEqual("ab",r[1].routeId);}
        [Test]public void OriginOnlyAppliesFocusFilter(){var r=LocationFlightQuery.Search(Data(),"a",null,60,LocationTimeFilter.NearFocusTime,LocationDurationSort.BestMatch);Assert.AreEqual(1,r.Count);Assert.AreEqual("ab",r[0].routeId);}
        [Test]public void TwoEndpointsIgnoreTimeFilterButNeverChangeReferenceDuration(){var d=Data();var r=LocationFlightQuery.Search(d,"a","c",25,LocationTimeFilter.NearFocusTime,LocationDurationSort.BestMatch);Assert.AreEqual(180,r[0].referenceDurationMinutes);Assert.AreEqual(180,d.routes[1].referenceDurationMinutes);}
        [Test]public void NoEndpointsDoesNotDumpGlobalRouteList(){Assert.IsEmpty(LocationFlightQuery.Search(Data(),null,null,60,LocationTimeFilter.Unrestricted,LocationDurationSort.BestMatch));}
        [Test]public void WithinTimeAndNearTimeHaveDifferentMeaning(){Assert.AreEqual(1,LocationFlightQuery.Search(Data(),"a",null,120,LocationTimeFilter.WithinFocusTime,LocationDurationSort.BestMatch).Count);Assert.IsEmpty(LocationFlightQuery.Search(Data(),"a",null,120,LocationTimeFilter.NearFocusTime,LocationDurationSort.BestMatch));}
    }
}

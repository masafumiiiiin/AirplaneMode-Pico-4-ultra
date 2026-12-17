using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace AirplaneMode.FlightSelection.Tests
{
 public sealed class OagResponseMapperTests
 {
  RouteCatalogData Directory()=>RouteCatalogValidation.Parse(File.ReadAllText(Path.Combine(Application.dataPath,"AirplaneMode/Data/FlightSelection/Fixtures/demo-routes.json")));
  OagPage Page(int elapsed=65,int stops=0)=>new OagPage{data=new[]{new OagFlight{carrier=new OagCode{iata="TEST"},flightNumber=123,flightType="Scheduled",elapsedTime=elapsed,scheduleInstanceKey="schema-test-only",segmentInfo=new OagSegment{numberOfStops=stops},departure=new OagEndpoint{airport=new OagCode{iata="SIN"},date=new OagDateTime{utc="2026-12-06",local="2026-12-06"},time=new OagDateTime{utc="00:00",local="08:00"}},arrival=new OagEndpoint{airport=new OagCode{iata="KUL"},date=new OagDateTime{utc="2026-12-06",local="2026-12-06"},time=new OagDateTime{utc="01:05",local="09:05"}}}}};
  [Test]public void ElapsedTimeIsPreservedWithUtcAndProvenance()
  {
   var result=OagResponseMapper.Convert(new[]{Page()},Directory(),DateTime.UtcNow,"https://api.oag.com/flight-instances/?version=v2",24,out int skipped);
   Assert.AreEqual(0,skipped);Assert.AreEqual(65,result.routes[0].referenceDurationMinutes);Assert.AreEqual("scheduledBlock",result.routes[0].durationType);Assert.AreEqual("2026-12-06T00:00Z",result.routes[0].departureUtc);Assert.IsEmpty(RouteCatalogValidation.Validate(result,DateTime.UtcNow,false));
  }
  [Test]public void ZeroDurationStopsAndTimestampMismatchAreRejected()
  {
   var result=OagResponseMapper.Convert(new[]{Page(0),Page(65,1),Page(90)},Directory(),DateTime.UtcNow,"https://api.oag.com/flight-instances/",24,out int skipped);
   Assert.AreEqual(3,skipped);Assert.IsEmpty(result.routes);
  }
  [Test]public void EmptyErrorEnvelopeIsNotTreatedAsValidZeroFlights(){Assert.Throws<FormatException>(()=>OagResponseMapper.ParsePage("{\"error\":\"unauthorized\"}"));}
  [Test]public void PagingCannotSendSubscriptionHeaderOutsideOag()
  {
   var basis=new Uri("https://api.oag.com/flight-instances/?version=v2");
   Assert.Throws<InvalidOperationException>(()=>OagResponseMapper.ValidatePageUri("https://example.com/flight-instances/",basis));
   Assert.Throws<InvalidOperationException>(()=>OagResponseMapper.ValidatePageUri("http://api.oag.com/flight-instances/",basis));
   Assert.AreEqual("api.oag.com",OagResponseMapper.ValidatePageUri("?After=opaque",basis).Host);
  }
 }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace AirplaneMode.FlightSelection
{
 [Serializable] public sealed class OagCode {public string iata,icao,code;}
 [Serializable] public sealed class OagDateTime {public string local,utc;}
 [Serializable] public sealed class OagEndpoint {public OagCode airport,country;public OagDateTime date,time;}
 [Serializable] public sealed class OagSegment {public int numberOfStops;}
 [Serializable] public sealed class OagFlight {public OagCode carrier,aircraftType;public int flightNumber,elapsedTime;public string scheduleInstanceKey,flightType;public OagEndpoint departure,arrival;public OagSegment segmentInfo;}
 [Serializable] public sealed class OagPaging {public string next;public int totalCount,totalPages;}
 [Serializable] public sealed class OagPage {public OagFlight[] data;public OagPaging paging;}
 public static class OagResponseMapper
 {
  public static OagPage ParsePage(string json){var page=JsonUtility.FromJson<OagPage>(json);if(page?.data==null)throw new FormatException("OAG response does not contain data[]");return page;}
  static string Stamp(OagEndpoint endpoint,bool utc)
  {
   string date=utc?endpoint?.date?.utc:endpoint?.date?.local,time=utc?endpoint?.time?.utc:endpoint?.time?.local;
   return string.IsNullOrEmpty(date)||string.IsNullOrEmpty(time)?null:date+"T"+time+(utc?"Z":"");
  }
  public static RouteCatalogData Convert(IEnumerable<OagPage> pages,RouteCatalogData directory,DateTime retrievedUtc,string sourceUrl,int cacheHours,out int skipped)
  {
   var airports=directory.airports.ToDictionary(a=>a.airportId,StringComparer.Ordinal);var routes=new List<RouteRecord>();var seen=new HashSet<string>();skipped=0;
   foreach(var flight in pages.SelectMany(p=>p.data))
   {
    string from=flight?.departure?.airport?.iata,to=flight?.arrival?.airport?.iata;
    if(flight==null||flight.elapsedTime<=0||flight.flightType!="Scheduled"||flight.segmentInfo==null||flight.segmentInfo.numberOfStops!=0||string.IsNullOrEmpty(from)||string.IsNullOrEmpty(to)||from==to||!airports.ContainsKey(from)||!airports.ContainsKey(to)){skipped++;continue;}
    string departure=Stamp(flight.departure,true),arrival=Stamp(flight.arrival,true);
    if(!DateTime.TryParse(departure,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out var dep)||!DateTime.TryParse(arrival,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out var arr)||arr<=dep){skipped++;continue;}
    // Reject inconsistent timestamps rather than synthesizing a duration from distance or guessing a day rollover.
    if(Math.Abs((arr-dep).TotalMinutes-flight.elapsedTime)>2){skipped++;continue;}
    string carrier=flight.carrier?.iata??flight.carrier?.icao??"";
    string id="OAG:"+(string.IsNullOrEmpty(flight.scheduleInstanceKey)?from+":"+to+":"+carrier+flight.flightNumber+":"+departure:flight.scheduleInstanceKey);
    if(!seen.Add(id))continue;
    routes.Add(new RouteRecord{routeId=id,originAirportId=from,destinationAirportId=to,referenceDurationMinutes=flight.elapsedTime,durationType="scheduledBlock",sourceName="OAG Flight Info v2 (elapsedTime)",sourceUrlOrDatasetId=sourceUrl,retrievedAtUtc=retrievedUtc.ToString("O"),validToUtc=retrievedUtc.AddHours(Math.Max(1,cacheHours)).ToString("O"),sampleCount=1,carrierCode=carrier,flightNumber=flight.flightNumber.ToString(CultureInfo.InvariantCulture),aircraftType=flight.aircraftType?.iata,departureUtc=departure,arrivalUtc=arrival,departureLocal=Stamp(flight.departure,false),arrivalLocal=Stamp(flight.arrival,false)});
   }
   return new RouteCatalogData{demoData=false,airports=directory.airports,cities=directory.cities,routes=routes.ToArray()};
  }
  public static Uri ValidatePageUri(string next,Uri basis)
  {
   var uri=new Uri(basis,next);
   if(uri.Scheme!="https"||!uri.Host.Equals("api.oag.com",StringComparison.OrdinalIgnoreCase)||uri.Port!=443||uri.AbsolutePath.TrimEnd('/')!="/flight-instances"||!string.IsNullOrEmpty(uri.UserInfo))throw new InvalidOperationException("OAG pagination must remain on the HTTPS flight-instances endpoint");
   return uri;
  }
 }
}

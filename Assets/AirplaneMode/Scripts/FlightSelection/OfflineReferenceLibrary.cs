using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
namespace AirplaneMode.FlightSelection
{
 [Serializable]public sealed class ReferenceObservationArchive
 {
  public int schemaVersion=1;
  public RouteCatalogData observations;
  public string[] completedQueries=Array.Empty<string>();
 }
 public static class OfflineReferenceLibrary
 {
  public const string ObservationsFile="oag-reference-observations.json";
  public const string LibraryFile="flight-reference-library.json";
  [Serializable] sealed class RoutePolicy { public string[] excludedAirportIds=Array.Empty<string>(); }
  // Policy affects reference recommendations only; raw observations and personal history are untouched.
  public static void ApplyRecommendationPolicy(RouteCatalogData catalog)
  {
   if(catalog==null||!catalog.statisticalReference||catalog.demoData)return;
   var asset=Resources.Load<TextAsset>("FlightSelection/ReferenceRoutePolicy");
   if(asset==null)return;
   var policy=JsonUtility.FromJson<RoutePolicy>(asset.text);
   var excluded=new HashSet<string>(policy.excludedAirportIds??Array.Empty<string>(),StringComparer.OrdinalIgnoreCase);
   catalog.routes=(catalog.routes??Array.Empty<RouteRecord>()).Where(r=>!excluded.Contains(r.originAirportId)&&!excluded.Contains(r.destinationAirportId)).ToArray();
  }
  static string Identity(RouteRecord r)=>!string.IsNullOrEmpty(r.departureUtc)?r.originAirportId+"|"+r.destinationAirportId+"|"+r.carrierCode+"|"+r.flightNumber+"|"+r.departureUtc:r.routeId;
  static DateTime Stamp(string s)=>DateTime.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out var d)?d:DateTime.MinValue;
  public static void AtomicWrite(string path,string json)
  {
   Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));string temp=path+".tmp";File.WriteAllText(temp,json);
   if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
  }
  public static ReferenceObservationArchive LoadObservations(string path)
  {
   foreach(string candidate in new[]{path,path+".bak"})
    if(File.Exists(candidate))try{var a=JsonUtility.FromJson<ReferenceObservationArchive>(File.ReadAllText(candidate));if(a?.schemaVersion==1&&a.observations!=null&&!a.observations.demoData)return a;}catch(Exception){}
   return null;
  }
  public static RouteCatalogData MergeAndBuild(string directory,RouteCatalogData incoming,string completedQuery=null)
  {
   if(incoming==null||incoming.demoData||incoming.statisticalReference)throw new InvalidOperationException("Only non-demo observation snapshots may be aggregated");
   string archivePath=Path.Combine(directory,ObservationsFile);var archive=LoadObservations(archivePath);
   if(archive==null&&(File.Exists(archivePath)||File.Exists(archivePath+".bak")))throw new InvalidDataException("Observation archive and backup are unreadable; refusing to overwrite");
   archive??=new ReferenceObservationArchive();
   var all=(archive.observations?.routes??Array.Empty<RouteRecord>()).Concat(incoming.routes??Array.Empty<RouteRecord>())
    .GroupBy(Identity).Select(g=>g.OrderByDescending(r=>Stamp(r.retrievedAtUtc)).First()).ToArray();
   // These are dated historical observations; a network-cache TTL does not expire the historical fact.
   var historical=JsonUtility.FromJson<RouteCatalogData>(JsonUtility.ToJson(incoming));historical.routes=all.Select(r=>JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(r))).ToArray();
   foreach(var r in historical.routes){r.routeId="OBS:"+Identity(r);r.validFromUtc=null;r.validToUtc=null;}
   var errors=RouteCatalogValidation.Validate(historical,DateTime.UtcNow,false);if(errors.Count>0)throw new InvalidDataException(string.Join("; ",errors));
   var library=Build(historical);
   archive.observations=historical;
   archive.completedQueries=(archive.completedQueries??Array.Empty<string>()).Concat(string.IsNullOrEmpty(completedQuery)?Array.Empty<string>():new[]{completedQuery}).Distinct(StringComparer.Ordinal).ToArray();
   AtomicWrite(archivePath,JsonUtility.ToJson(archive));AtomicWrite(Path.Combine(directory,LibraryFile),JsonUtility.ToJson(library));return library;
  }
  public static RouteCatalogData Build(RouteCatalogData observations)
  {
   if(observations==null||observations.demoData||observations.statisticalReference)throw new InvalidOperationException("A library must be built from non-demo observations, not another aggregate");
   var samples=(observations.routes??Array.Empty<RouteRecord>()).GroupBy(Identity).Select(g=>g.OrderByDescending(r=>Stamp(r.retrievedAtUtc)).First()).ToArray();
   var routes=new List<RouteRecord>();
   foreach(var group in samples.GroupBy(r=>r.originAirportId+"|"+r.destinationAirportId+"|"+r.durationType))
   {
    var ordered=group.OrderBy(r=>r.referenceDurationMinutes).ToArray();double median=ordered[ordered.Length/2].referenceDurationMinutes;
    // Select the most frequent *observed* duration; never invent an averaged flight duration.
    int duration=ordered.GroupBy(r=>r.referenceDurationMinutes).OrderByDescending(g=>g.Count()).ThenBy(g=>Math.Abs(g.Key-median)).ThenBy(g=>g.Key).First().Key;
    var representative=ordered.Where(r=>r.referenceDurationMinutes==duration).OrderByDescending(r=>Stamp(r.departureUtc)).ThenBy(r=>r.routeId,StringComparer.Ordinal).First();
    var row=JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(representative));
    row.routeId="REF:"+row.durationType+":"+row.originAirportId+":"+row.destinationAirportId;row.validFromUtc=row.validToUtc=null;
    row.sourceName="OAG scheduled-block reference statistics";row.sampleCount=ordered.Length;
    row.observedMinimumMinutes=ordered[0].referenceDurationMinutes;row.observedMaximumMinutes=ordered[ordered.Length-1].referenceDurationMinutes;
    row.observationStartUtc=ordered.Select(r=>r.departureUtc??r.retrievedAtUtc).OrderBy(Stamp).First();row.observationEndUtc=ordered.Select(r=>r.departureUtc??r.retrievedAtUtc).OrderByDescending(Stamp).First();
    row.aggregationMethod="Most frequent observed scheduled duration; median proximity and lower observed value break ties";routes.Add(row);
   }
   var result=new RouteCatalogData{demoData=false,statisticalReference=true,referenceAsOfUtc=samples.Length==0?DateTime.UtcNow.ToString("O"):samples.OrderByDescending(r=>Stamp(r.retrievedAtUtc)).First().retrievedAtUtc,referenceDescription="Historical scheduled-block reference statistics for focus simulation; not current flight availability or a live timetable",airports=observations.airports,cities=observations.cities,routes=routes.OrderBy(r=>r.routeId,StringComparer.Ordinal).ToArray()};
   ApplyRecommendationPolicy(result);
   return result;
  }
 }
}

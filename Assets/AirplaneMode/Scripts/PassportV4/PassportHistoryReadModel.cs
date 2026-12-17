using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AirplaneMode.Archive;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.PassportV4
{
 public sealed class PassportJourneyHistory
 {
  public string id,origin,destination,completedUtc;
  public RouteRecord route;
  public double focusSeconds,legacySeconds,distanceKm;
  public bool completed,legacyPrecision;
  public readonly List<PassportFocusSession> sessions=new();
 }
 public sealed class PassportHistoryReadModel
 {
  public readonly List<PassportJourneyHistory> all=new();
  public PassportJourneyHistory[] Completed=>all.Where(j=>j.completed).OrderByDescending(j=>Date(j.completedUtc)).ThenBy(j=>j.id,StringComparer.Ordinal).ToArray();
  public double TotalFocus=>all.Sum(j=>j.focusSeconds);
  public readonly Dictionary<string,double> days=new();
  public readonly List<PassportFocusSession> sessions=new();
  public double LegacySeconds=>all.Sum(j=>j.legacySeconds);
  public static DateTimeOffset Date(string text)=>DateTimeOffset.TryParse(text,out var date)?date:DateTimeOffset.MinValue;
  public static PassportHistoryReadModel Build(FlightArchiveData v1,JourneyStoreData v2,PassportFocusData log,PassportAirportDirectory directory)
  {
   var model=new PassportHistoryReadModel();var records=(v1?.records??new()).Where(r=>r!=null&&!string.IsNullOrEmpty(r.recordId)).GroupBy(r=>r.recordId).Select(g=>g.First()).ToDictionary(r=>r.recordId);
   var snapshots=(v2?.journeys??new()).Where(j=>j!=null&&!string.IsNullOrEmpty(j.journeyId)).GroupBy(j=>j.journeyId).Select(g=>g.First()).ToDictionary(j=>j.journeyId);
   var marks=(log?.watermarks??new()).ToDictionary(w=>w.journeyId);var ids=records.Keys.Concat(snapshots.Keys).Concat(marks.Keys).Concat((log?.sessions??new()).Select(s=>s.journeyId)).Distinct();
   foreach(string id in ids){records.TryGetValue(id,out var record);snapshots.TryGetValue(id,out var snapshot);marks.TryGetValue(id,out var mark);var route=snapshot?.route??mark?.route;string pair=record?.routeId??snapshot?.legacyRouteId??"";string[] parts=pair.Split('-');string from=route?.originAirportId??(parts.Length==2?parts[0]:null),to=route?.destinationAirportId??record?.destinationCode??(parts.Length==2?parts[1]:null);
    var sessions=(log?.sessions??new()).Where(s=>s.journeyId==id&&s.seconds>0).ToList();double dated=sessions.Sum(s=>s.seconds);double total=snapshot!=null?snapshot.accumulatedFocusSeconds:record!=null?record.focusMinutes*60d:0;if(mark!=null)total=Math.Max(total,mark.latestCumulativeSeconds);total=Math.Max(total,dated);double distance=0;var a=directory.Airport(from);var b=directory.Airport(to);if(a!=null&&b!=null)distance=Distance(a,b);else if(record!=null)distance=record.distanceKm;
    var row=new PassportJourneyHistory{id=id,route=route,origin=from,destination=to,completed=record!=null||snapshot?.status=="arrived"||!string.IsNullOrEmpty(mark?.completedAtUtc),completedUtc=!string.IsNullOrEmpty(record?.completedUtc)?record.completedUtc:mark?.completedAtUtc,focusSeconds=total,legacySeconds=Math.Max(0,total-dated),legacyPrecision=snapshot==null&&record!=null,distanceKm=distance};row.sessions.AddRange(sessions.OrderBy(s=>Date(s.startedUtc)));model.all.Add(row);model.sessions.AddRange(sessions);
    foreach(var day in sessions.SelectMany(s=>s.days)){model.days.TryGetValue(day.localDate,out var seconds);model.days[day.localDate]=seconds+day.seconds;}
   }return model;
  }
  static double Distance(AirportRecord a,AirportRecord b){double lat1=a.latitude*Math.PI/180,lat2=b.latitude*Math.PI/180,dl=(b.longitude-a.longitude)*Math.PI/180;double h=Math.Pow(Math.Sin((lat2-lat1)*.5),2)+Math.Cos(lat1)*Math.Cos(lat2)*Math.Pow(Math.Sin(dl*.5),2);return 6371*2*Math.Asin(Math.Sqrt(Math.Clamp(h,0,1)));}
  public int CityCount(PassportAirportDirectory d)=>Completed.SelectMany(j=>new[]{j.origin,j.destination}).Select(id=>d.City(d.Airport(id))?.cityId).Where(id=>id!=null).Distinct().Count();
  public int CountryCount(PassportAirportDirectory d)=>Completed.SelectMany(j=>new[]{j.origin,j.destination}).Select(id=>d.City(d.Airport(id))?.countryCode).Where(id=>id!=null).Distinct().Count();
  public static string Duration(double seconds){int minutes=(int)Math.Floor(Math.Max(0,seconds)/60);return minutes/60+"h "+(minutes%60).ToString("00")+"m";}
  public PassportPeriod Period(int period,DateTime today){today=today.Date;DateTime start=period==0?today.AddDays(-(((int)today.DayOfWeek+6)%7)):period==1?new DateTime(today.Year,today.Month,1):new DateTime(today.Year,1,1);DateTime end=period==0?start.AddDays(7):period==1?start.AddMonths(1):start.AddYears(1);int count=period==0?7:period==1?DateTime.DaysInMonth(today.Year,today.Month):12;var bins=new double[count];double total=0;foreach(var day in days){DateTime date=DateTime.ParseExact(day.Key,"yyyy-MM-dd",CultureInfo.InvariantCulture);if(date<start||date>=end||date>today)continue;int index=period==2?date.Month-1:(date-start).Days;bins[index]+=day.Value;total+=day.Value;}int sessionsCount=sessions.Count(s=>s.days.Any(d=>{var date=DateTime.ParseExact(d.localDate,"yyyy-MM-dd",CultureInfo.InvariantCulture);return date>=start&&date<end&&date<=today&&d.seconds>0;}));return new(){bins=bins,total=total,average=total/((today-start).Days+1),sessions=sessionsCount,start=start};}
 }
 public sealed class PassportPeriod {public double[] bins;public double total,average;public int sessions;public DateTime start;}
}

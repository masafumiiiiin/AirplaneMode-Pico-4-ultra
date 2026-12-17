using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AirplaneMode.FlightSelection;
using UnityEngine;
namespace AirplaneMode.PassportV4
{
 [Serializable] public sealed class PassportFocusDay { public string localDate; public double seconds; }
 [Serializable] public sealed class PassportFocusSession {
  public string sessionId,journeyId,startedUtc,endedUtc,state="active";
  public double seconds;
  public List<PassportFocusDay> days=new();
 }
 [Serializable] public sealed class PassportFocusWatermark {public string journeyId,completedAtUtc;public double baselineSeconds,latestCumulativeSeconds;public RouteRecord route;}
 [Serializable] public sealed class PassportFocusData {public int schemaVersion=1;public List<PassportFocusSession> sessions=new();public List<PassportFocusWatermark> watermarks=new();}
 public sealed class PassportFocusLedger
 {
  public const string FileName="passport-focus-v4.json";
  public readonly PassportJsonFile<PassportFocusData> File;
  public PassportFocusData Data {get;private set;}
  public bool Dirty {get;private set;}
  public string Error=>File.Error;
  public PassportFocusLedger(string directory){File=new PassportJsonFile<PassportFocusData>(Path.Combine(directory,FileName),Valid);}
  static bool Number(double d)=>!double.IsNaN(d)&&!double.IsInfinity(d)&&d>=0;
  public static bool Valid(PassportFocusData d)=>d.schemaVersion==1&&d.sessions!=null&&d.watermarks!=null&&d.sessions.All(s=>s!=null&&!string.IsNullOrEmpty(s.sessionId)&&!string.IsNullOrEmpty(s.journeyId)&&Number(s.seconds)&&DateTimeOffset.TryParse(s.startedUtc,out _)&&DateTimeOffset.TryParse(s.endedUtc,out _)&&s.days!=null&&s.days.All(day=>Number(day.seconds)&&DateTime.TryParseExact(day.localDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _))&&Math.Abs(s.days.Sum(day=>day.seconds)-s.seconds)<.02)&&d.sessions.Select(s=>s.sessionId).Distinct().Count()==d.sessions.Count&&d.watermarks.All(w=>!string.IsNullOrEmpty(w.journeyId)&&Number(w.baselineSeconds)&&Number(w.latestCumulativeSeconds)&&w.latestCumulativeSeconds>=w.baselineSeconds)&&d.watermarks.Select(w=>w.journeyId).Distinct().Count()==d.watermarks.Count;
  public bool Load(){if(File.Load(out var d)){Data=d;foreach(var s in Data.sessions.Where(s=>s.state=="active"))s.state="interrupted";return true;}if(File.HasAnyFile)return false;Data=new();return true;}
  public bool Observe(string journeyId,RouteRecord route,string sessionId,double before,double delta,DateTime utcEnd,TimeZoneInfo zone)
  {
   if(Data==null||string.IsNullOrEmpty(journeyId)||string.IsNullOrEmpty(sessionId)||!Number(before)||!Number(delta))return false;
   if(delta<=0)return true;var mark=Data.watermarks.FirstOrDefault(w=>w.journeyId==journeyId);
   if(mark==null){mark=new(){journeyId=journeyId,baselineSeconds=before,latestCumulativeSeconds=before,route=route==null?null:JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(route))};Data.watermarks.Add(mark);}
   // Replayed checkpoints/retries are ignored; never add wall-clock time on loading.
   double end=before+delta,start=Math.Max(before,mark.latestCumulativeSeconds);if(end<=start+.000001)return true;double accepted=end-start;
   var session=Data.sessions.FirstOrDefault(s=>s.sessionId==sessionId);if(session!=null&&session.journeyId!=journeyId)return false;
   session??=NewSession(journeyId,sessionId,utcEnd.AddSeconds(-accepted));
   DateTime endUtc=DateTime.SpecifyKind(utcEnd,DateTimeKind.Utc),cursor=endUtc.AddSeconds(-accepted);
   while(cursor<endUtc){var local=TimeZoneInfo.ConvertTimeFromUtc(cursor,zone);var next=local.Date.AddDays(1);while(zone.IsInvalidTime(next))next=next.AddMinutes(1);DateTime midnight=TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(next,DateTimeKind.Unspecified),zone);var stop=midnight<endUtc?midnight:endUtc;if(stop<=cursor)stop=endUtc;double seconds=(stop-cursor).TotalSeconds;string day=local.ToString("yyyy-MM-dd");var bin=session.days.FirstOrDefault(d=>d.localDate==day);if(bin==null){bin=new(){localDate=day};session.days.Add(bin);}bin.seconds+=seconds;session.seconds+=seconds;cursor=stop;}
   session.endedUtc=endUtc.ToString("O");mark.latestCumulativeSeconds=end;Dirty=true;return true;
  }
  PassportFocusSession NewSession(string journey,string id,DateTime start){var s=new PassportFocusSession{journeyId=journey,sessionId=id,startedUtc=start.ToString("O"),endedUtc=start.ToString("O")};Data.sessions.Add(s);return s;}
  public void Arrived(string id,DateTime utc){var mark=Data?.watermarks.FirstOrDefault(w=>w.journeyId==id);if(mark!=null&&string.IsNullOrEmpty(mark.completedAtUtc)){mark.completedAtUtc=utc.ToUniversalTime().ToString("O");Dirty=true;}}
  public void Finish(string id){var s=Data?.sessions.FirstOrDefault(s=>s.sessionId==id);if(s!=null&&s.state=="active"){s.state="completed";Dirty=true;}}
  public bool Save(){if(Data==null)return false;if(!Dirty)return true;if(!File.Save(Data))return false;Dirty=false;return true;}
 }
}


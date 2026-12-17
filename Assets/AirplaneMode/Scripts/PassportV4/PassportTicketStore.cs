using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
namespace AirplaneMode.PassportV4 {
 [Serializable] public sealed class PassportTicketRecord {public string ticketId,journeyId,themeId,issuedAtUtc,origin,destination,passengerName;public double focusSeconds;}
 [Serializable] public sealed class PassportStickerRecord {public string ticketId,luggageId;public Vector3 localPosition,localEuler,localScale;}
 [Serializable] public sealed class PassportTicketData {public int schemaVersion=1;public List<PassportTicketRecord> tickets=new();public List<PassportStickerRecord> stickers=new();}
 public sealed class PassportTicketStore {
  public const string FileName="passport-tickets-v4.json";
  public readonly PassportJsonFile<PassportTicketData> File;public PassportTicketData Data {get;private set;}
  static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
  static bool Vector(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
  public static bool Valid(PassportTicketData d)=>d.schemaVersion==1&&d.tickets!=null&&d.stickers!=null&&d.tickets.All(t=>t!=null&&!string.IsNullOrEmpty(t.ticketId)&&!string.IsNullOrEmpty(t.journeyId)&&!string.IsNullOrEmpty(t.themeId)&&!double.IsNaN(t.focusSeconds)&&!double.IsInfinity(t.focusSeconds)&&t.focusSeconds>=0)&&d.tickets.Select(t=>t.ticketId).Distinct().Count()==d.tickets.Count&&d.tickets.Select(t=>t.journeyId).Distinct().Count()==d.tickets.Count&&d.stickers.All(s=>s!=null&&d.tickets.Any(t=>t.ticketId==s.ticketId)&&!string.IsNullOrEmpty(s.luggageId)&&Vector(s.localPosition)&&Vector(s.localEuler)&&Vector(s.localScale)&&s.localScale.x>0&&s.localScale.y>0&&s.localScale.z>0)&&d.stickers.Select(s=>s.ticketId).Distinct().Count()==d.stickers.Count;
  public PassportTicketStore(string directory){File=new(Path.Combine(directory,FileName),Valid);}
  public bool Load(){if(File.Load(out var d)){Data=d;return true;}if(File.HasAnyFile)return false;Data=new();return true;}
  public bool Sync(PassportJourneyHistory[] journeys,Func<PassportJourneyHistory,string> theme){var next=JsonUtility.FromJson<PassportTicketData>(JsonUtility.ToJson(Data));bool changed=false;foreach(var j in journeys){var t=next.tickets.FirstOrDefault(t=>t.journeyId==j.id);if(t==null){t=new(){ticketId="journey-"+j.id,journeyId=j.id,themeId=theme(j),issuedAtUtc=j.completedUtc,origin=j.origin,destination=j.destination,focusSeconds=j.focusSeconds};next.tickets.Add(t);changed=true;}else if(Math.Abs(t.focusSeconds-j.focusSeconds)>.001){t.focusSeconds=j.focusSeconds;changed=true;}}if(!changed)return true;if(!File.Save(next))return false;Data=next;return true;}
  public bool SaveSticker(PassportStickerRecord sticker){var next=JsonUtility.FromJson<PassportTicketData>(JsonUtility.ToJson(Data));next.stickers.RemoveAll(s=>s.ticketId==sticker.ticketId);next.stickers.Add(sticker);if(!File.Save(next))return false;Data=next;return true;}
  public bool RemoveSticker(string id){var next=JsonUtility.FromJson<PassportTicketData>(JsonUtility.ToJson(Data));next.stickers.RemoveAll(s=>s.ticketId==id);if(!File.Save(next))return false;Data=next;return true;}
 }
}

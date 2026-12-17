using System;
using System.IO;
using System.Linq;
using UnityEngine;
using AirplaneMode.FlightSelection;
using AirplaneMode.Flights;
namespace AirplaneMode.PassportV4
{
 public sealed class PassportFocusRecorder:MonoBehaviour
 {
  public VerifiedJourneyCoordinator coordinator;
  [Min(1)]public float checkpointSeconds=10;
  public string lastStatus;
  public PassportFocusLedger Ledger {get;private set;}
  string directory,token,journey;float nextSave;double cumulativeOffset;
  public bool Ensure(string folder){if(directory==folder&&Ledger!=null)return Ledger.Data!=null;Finish();directory=folder;Ledger=new PassportFocusLedger(folder);bool ok=Ledger.Load();lastStatus=ok?"Ready":"Focus log unavailable; existing files preserved";return ok;}
  public void Sample(JourneySnapshot snapshot,double before,double delta,DateTime utcEnd)
  {
   if(snapshot==null||delta<=0||coordinator?.archive==null)return;string folder=Path.GetDirectoryName(coordinator.archive.SavePath);if(!Ensure(folder))return;
   if(journey!=snapshot.journeyId||token==null){Finish();journey=snapshot.journeyId;token=Guid.NewGuid().ToString("N");cumulativeOffset=Math.Max(0,(Ledger.Data.watermarks.FirstOrDefault(w=>w.journeyId==journey)?.latestCumulativeSeconds??before)-before);}
   if(!Ledger.Observe(snapshot.journeyId,snapshot.route,token,before+cumulativeOffset,delta,utcEnd,TimeZoneInfo.Local)){lastStatus="Focus sample rejected";return;}
   if(Time.unscaledTime>=nextSave){Checkpoint();nextSave=Time.unscaledTime+checkpointSeconds;}
  }
  public void Arrived(JourneySnapshot snapshot,DateTime utc){if(snapshot!=null)Ledger?.Arrived(snapshot.journeyId,utc);}
  public bool Checkpoint(){if(Ledger==null)return true;bool ok=Ledger.Save();lastStatus=ok?"Saved":"Focus log save failed; unsaved samples retained for retry";return ok;}
  public void Finish(){if(token!=null)Ledger?.Finish(token);Checkpoint();token=null;journey=null;}
  void LateUpdate(){if(token!=null&&(coordinator?.archive?.cabin==null||!coordinator.archive.cabin.started||coordinator.archive.cabin.RemainingSeconds<=0))Finish();}
  void OnApplicationPause(bool paused){if(paused)Checkpoint();}
  void OnApplicationQuit()=>Finish();
  void OnDisable()=>Finish();
 }
}


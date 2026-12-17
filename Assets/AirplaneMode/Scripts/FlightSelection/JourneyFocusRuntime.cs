using System;
using System.Linq;
using UnityEngine;
namespace AirplaneMode.FlightSelection
{
    // Persistence boundary for verified journeys. Only an explicit active-focus delta advances time.
    public sealed class JourneyFocusRuntime
    {
        readonly JourneyStoreV2 store;
        public JourneyFocusRuntime(JourneyStoreV2 store){this.store=store??throw new ArgumentNullException(nameof(store));}
        static JourneySnapshot Copy(JourneySnapshot s)=>JsonUtility.FromJson<JourneySnapshot>(JsonUtility.ToJson(s));
        public JourneySnapshot Begin(RouteRecord route,int minutes,JourneyMode mode,CabinSettingsSnapshot cabin,string journeyId=null, bool split=false, bool free=false)
        {
            if(route==null||string.IsNullOrEmpty(route.sourceName)||mode==JourneyMode.Resume)throw new ArgumentException("Verified route and new-journey mode required");
            var plan=JourneyProgressMath.Create(route.referenceDurationMinutes,minutes, split ? route.referenceDurationMinutes * 60d : 0);
            if(!string.IsNullOrEmpty(journeyId)&&store.Data.journeys.Any(j=>j.journeyId==journeyId))throw new InvalidOperationException("Journey ID already exists");
            var s=new JourneySnapshot{journeyId=journeyId??Guid.NewGuid().ToString("N"),route=JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(route)),referenceDurationMinutes=route.referenceDurationMinutes,
                simulationTargetSeconds=plan.SimulationTargetSeconds,sessionFocusMinutes=minutes,synchronizeArrivalWithFocus=!split,freeFocusSession=free,mode=mode,status="inFlight",updatedAtUtc=DateTime.UtcNow.ToString("O"),cabinSettings=cabin??new CabinSettingsSnapshot()};
            int previous=store.Data.lastFocusDurationMinutes;store.Data.lastFocusDurationMinutes=minutes;
            if(store.Upsert(s))return Copy(s);store.Data.lastFocusDurationMinutes=previous;return null;
        }
        public bool Resume(string id,int minutes,bool free=false)
        {
            var old=store.Data.journeys.FirstOrDefault(j=>j.journeyId==id);
            if(old==null||old.needsRouteResolution||old.route==null||old.simulationTargetSeconds<=0||minutes<=0||old.status!="paused")return false;
            var s=Copy(old);
            if(!s.synchronizeArrivalWithFocus)
            {
                s.sessionFocusMinutes=minutes;
                s.sessionFocusSeconds=0;
                s.freeFocusSession=free;
            }
            s.status="inFlight";
            s.updatedAtUtc=DateTime.UtcNow.ToString("O");
            int previous=store.Data.lastFocusDurationMinutes;
            store.Data.lastFocusDurationMinutes=s.sessionFocusMinutes;
            if(store.Upsert(s))return true;
            store.Data.lastFocusDurationMinutes=previous;
            return false;
        }
        public bool Pause(string id)
        {
            var old=store.Data.journeys.FirstOrDefault(j=>j.journeyId==id);if(old==null||old.status=="arrived"||old.status=="terminated")return false;
            var s=Copy(old);s.status="paused";s.updatedAtUtc=DateTime.UtcNow.ToString("O");return store.Upsert(s);
        }
        public bool Advance(string id,double seconds,bool activelyFocusing,out JourneyProgress progress)
        {
            progress=default;
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)return false;
            var old=store.Data.journeys.FirstOrDefault(j=>j.journeyId==id);
            if(old?.route==null||old.needsRouteResolution||old.sessionFocusMinutes<=0||old.simulationTargetSeconds<=0||old.status=="terminated")return false;
            var plan=JourneyProgressMath.Create(old.referenceDurationMinutes,old.sessionFocusMinutes,lockedTargetSeconds:old.simulationTargetSeconds);
            double untilArrival = Math.Max(0, old.simulationTargetSeconds - old.accumulatedFocusSeconds);
            var next=JourneyProgressMath.Advance(plan,old.accumulatedFocusSeconds,old.sessionFocusSeconds,
                activelyFocusing&&old.status=="inFlight"?Math.Min(seconds,untilArrival):0,old.status=="arrived");
            var s=Copy(old);s.accumulatedFocusSeconds=next.AccumulatedFocusSeconds;s.sessionFocusSeconds=next.SessionFocusSeconds;s.updatedAtUtc=DateTime.UtcNow.ToString("O");
            s.status=next.Arrived?"arrived":next.SessionComplete?"paused":old.status;
            string previousArrival=store.Data.lastArrivalAirportId;
            if(next.ArrivalEvent)store.Data.lastArrivalAirportId=s.route.destinationAirportId;
            if(!store.Upsert(s)){store.Data.lastArrivalAirportId=previousArrival;return false;}
            progress=next;return true;
        }
    }
}

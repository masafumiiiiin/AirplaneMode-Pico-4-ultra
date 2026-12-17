using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirplaneMode.CheckIn;
using AirplaneMode.FlightSelection;
using UnityEngine;

namespace AirplaneMode.Cabin
{
    public enum WindowWeather { Clear, Rain, Snow }

    [Serializable] public sealed class WindowEventState
    {
        public string journeyId;
        public double timelineSeconds, nextBankSeconds, nextWeatherSeconds, lastEventEndSeconds;
        public double bankStartSeconds = -1, bankDurationSeconds, weatherStartSeconds = -1, weatherDurationSeconds;
        public float bankDegrees;
        public int bankDecisions, weatherDecisions, bankCount, weatherCount;
        public WindowWeather weather;
        public int motionVersion;
        public double nextPitchSeconds, pitchStartSeconds=-1, pitchDurationSeconds;
        public float pitchDegrees;
        public int pitchDecisions, pitchCount;
    }

    [Serializable] public sealed class WindowEventFile
    {
        public int schemaVersion = 1;
        public List<WindowEventState> journeys = new List<WindowEventState>();
    }

    // Operates on cumulative active-focus time, never wall clock or per-frame randomness.
    [DefaultExecutionOrder(14990)]
    public sealed class FlightWindowEventDirector : MonoBehaviour
    {
        public const string StorageFileName = "window-events-v1.json";
        public CabinExperienceController cabin;
        public FlightWindowGlassWeather weatherView;
        [Header("Banking / 轻微侧倾")]
        public bool enableBanking = true;
        [Range(0,1), Tooltip("Chance per decision, not per frame / 每次决策概率，不是每帧概率")]
        public float bankChance = .15f;
        public Vector2 firstBankDelayMinutes = new Vector2(20,35);
        public Vector2 bankIntervalMinutes = new Vector2(35,60);
        public Vector2 bankAngleDegrees = new Vector2(3,7);
        [Range(0,10),Tooltip("Maximum per-axis angle / 每轴最大角度")]
        public float maximumTiltDegrees=10;
        [Header("Pitch / 前后俯仰（独立调度）")]
        public bool enablePitch=true;
        [Range(0,1)] public float pitchChance=.15f;
        public Vector2 firstPitchDelayMinutes=new Vector2(25,45);
        public Vector2 pitchIntervalMinutes=new Vector2(40,65);
        public Vector2 pitchAngleDegrees=new Vector2(2,5);
        public Vector2 pitchDurationSeconds=new Vector2(35,50);
        [Min(0)] public int maximumPitchesPerJourney=2;
        public bool allowAxisOverlap=true;
        [Range(0,1)] public float axisOverlapChance=.05f;
        public Vector2 bankDurationSeconds = new Vector2(24,36);
        [Range(.1f,.49f)] public float bankRampFraction = .35f;
        [Min(0)] public int maximumBanksPerJourney = 2;
        [Header("Weather / 低概率雨雪（互斥，可与倾斜同时发生）")]
        public bool enableWeatherSchedule = true;
        [Min(0)] public float clearWeight = 95, rainWeight = 4, snowWeight = 1;
        public Vector2 weatherIntervalMinutes = new Vector2(45,75);
        public Vector2 weatherDurationSeconds = new Vector2(90,180);
        [Min(0)] public int maximumWeatherEventsPerJourney = 2;
        [Header("Spacing and persistence / 间隔与存储")]
        [Min(1)] public float minimumEventGapMinutes = 30;
        [Min(1)] public float saveIntervalSeconds = 10;
        public bool persistSchedule = true;
        [NonSerialized] public string persistenceDirectoryOverride;
        [NonSerialized] public WindowEventState currentState;
        public string LastStorageStatus {get;private set;}
        public WindowWeather ScheduledWeather => !enableWeatherSchedule || currentState == null ? WindowWeather.Clear : currentState.weather;
        public float BankDegrees {get;private set;}
        public float PitchDegrees {get;private set;}
        public bool Previewing => preview;
        WindowEventFile file;
        string filePath;
        bool writable, dirty, preview;
        float previewElapsed, previewAngle, previewPitch, previewDuration;
        double lastSavedTimeline;

        public static float Random01(string id, string channel, int index)
        {
            unchecked
            {
                uint hash=2166136261;
                foreach(char c in (id??"")+"|"+channel+"|"+index) hash=(hash^c)*16777619;
                hash^=hash>>16;hash*=0x7feb352d;hash^=hash>>15;hash*=0x846ca68b;hash^=hash>>16;
                return (hash&0xffffff)/16777216f;
            }
        }
        static float Sample(Vector2 range,float random,float minimum)
        {
            float a=Mathf.Max(minimum,Mathf.Min(range.x,range.y));
            float b=Mathf.Max(a,Mathf.Max(range.x,range.y));
            return Mathf.Lerp(a,b,random);
        }
        public static float Envelope(double age,double duration,float rampFraction)
        {
            if(duration<=0||age<=0||age>=duration)return 0;
            float t=(float)(age/duration),r=Mathf.Clamp(rampFraction,.1f,.49f);
            return Mathf.SmoothStep(0,1,Mathf.Min(t/r,(1-t)/r));
        }
        public WindowEventState CreateState(string journeyId)
        {
            return new WindowEventState {journeyId=journeyId,motionVersion=2,
                nextPitchSeconds=60*Sample(firstPitchDelayMinutes,Random01(journeyId,"first-pitch",0),1),
                nextBankSeconds=60*Sample(firstBankDelayMinutes,Random01(journeyId,"first-bank",0),1),
                nextWeatherSeconds=60*Sample(weatherIntervalMinutes,Random01(journeyId,"first-weather",0),1),
                lastEventEndSeconds=-60*Mathf.Max(1,minimumEventGapMinutes)};
        }
        public bool Advance(WindowEventState state,double activeSeconds,bool bankEligible,bool weatherEligible)
        {
            if(state==null||double.IsNaN(activeSeconds)||double.IsInfinity(activeSeconds)||activeSeconds<0)return false;
            double now=Math.Max(activeSeconds,state.timelineSeconds);state.timelineSeconds=now;
            bool changed=false;
            if(state.motionVersion<2)
            {state.nextPitchSeconds=now+60*Sample(firstPitchDelayMinutes,Random01(state.journeyId,"first-pitch",0),1);state.pitchStartSeconds=-1;state.motionVersion=2;changed=true;}
            if(state.weather!=WindowWeather.Clear&&now>=state.weatherStartSeconds+state.weatherDurationSeconds)
            {state.weather=WindowWeather.Clear;changed=true;}
            if(now>=state.nextBankSeconds)
            {
                int index=state.bankDecisions++;
                state.nextBankSeconds=now+60*Sample(bankIntervalMinutes,Random01(state.journeyId,"bank-gap",index),1);
                if(enableBanking&&bankEligible&&state.bankCount<maximumBanksPerJourney&&
                    (MotionSpacingReady(state,now)||
                    allowAxisOverlap&&now<state.pitchStartSeconds+state.pitchDurationSeconds&&Random01(state.journeyId,"roll-overlap",index)<axisOverlapChance)&&Random01(state.journeyId,"bank-chance",index)<bankChance)
                {
                    state.bankStartSeconds=now;
                    state.bankDurationSeconds=Sample(bankDurationSeconds,Random01(state.journeyId,"bank-duration",index),1);
                    float sign=Random01(state.journeyId,"bank-side",index)<.5f?-1:1;
                    state.bankDegrees=sign*Mathf.Min(Mathf.Clamp(maximumTiltDegrees,0,10),Sample(bankAngleDegrees,Random01(state.journeyId,"bank-angle",index),0));
                    state.lastEventEndSeconds=Math.Max(state.lastEventEndSeconds,now+state.bankDurationSeconds);state.bankCount++;
                }
                changed=true;
            }
            if(now>=state.nextPitchSeconds)
            {
                int index=state.pitchDecisions++;
                state.nextPitchSeconds=now+60*Sample(pitchIntervalMinutes,Random01(state.journeyId,"pitch-gap",index),1);
                bool bankActive=now<state.bankStartSeconds+state.bankDurationSeconds;
                bool spacing=MotionSpacingReady(state,now);
                bool overlap=allowAxisOverlap&&bankActive&&Random01(state.journeyId,"pitch-overlap",index)<axisOverlapChance;
                if(enablePitch&&bankEligible&&state.pitchCount<maximumPitchesPerJourney&&
                    (spacing||overlap)&&Random01(state.journeyId,"pitch-chance",index)<pitchChance)
                {
                    state.pitchStartSeconds=now;
                    state.pitchDurationSeconds=Sample(pitchDurationSeconds,Random01(state.journeyId,"pitch-duration",index),1);
                    state.pitchDegrees=(Random01(state.journeyId,"pitch-side",index)<.5f?-1:1)*Mathf.Min(Mathf.Clamp(maximumTiltDegrees,0,10),Sample(pitchAngleDegrees,Random01(state.journeyId,"pitch-angle",index),0));
                    state.lastEventEndSeconds=Math.Max(state.lastEventEndSeconds,now+state.pitchDurationSeconds);state.pitchCount++;
                }
                changed=true;
            }
            if(now>=state.nextWeatherSeconds&&weatherEligible)
            {
                int index=state.weatherDecisions++;
                state.nextWeatherSeconds=now+60*Sample(weatherIntervalMinutes,Random01(state.journeyId,"weather-gap",index),1);
                float total=Mathf.Max(0,clearWeight)+Mathf.Max(0,rainWeight)+Mathf.Max(0,snowWeight);
                float value=Random01(state.journeyId,"weather-choice",index)*total;
                if(enableWeatherSchedule&&weatherEligible&&total>0&&state.weather==WindowWeather.Clear&&state.weatherCount<maximumWeatherEventsPerJourney&&
                    WeatherSpacingReady(state,now)&&value>=Mathf.Max(0,clearWeight))
                {
                    state.weather=value<Mathf.Max(0,clearWeight)+Mathf.Max(0,rainWeight)?WindowWeather.Rain:WindowWeather.Snow;
                    state.weatherStartSeconds=now;state.weatherDurationSeconds=Sample(weatherDurationSeconds,Random01(state.journeyId,"weather-duration",index),1);
                    state.lastEventEndSeconds=Math.Max(state.lastEventEndSeconds,now+state.weatherDurationSeconds);state.weatherCount++;
                }
                changed=true;
            }
            return changed;
        }
        // Existing timestamps are sufficient for separate channels, including older saved schedules.
        bool MotionSpacingReady(WindowEventState state,double now)
        {
            double end=double.NegativeInfinity;
            if(state.bankStartSeconds>=0)end=state.bankStartSeconds+state.bankDurationSeconds;
            if(state.pitchStartSeconds>=0)end=Math.Max(end,state.pitchStartSeconds+state.pitchDurationSeconds);
            return now>=end+60*Mathf.Max(1,minimumEventGapMinutes);
        }
        bool WeatherSpacingReady(WindowEventState state,double now)
            =>state.weatherStartSeconds<0||now>=state.weatherStartSeconds+state.weatherDurationSeconds+60*Mathf.Max(1,minimumEventGapMinutes);
        public float EvaluateBank(WindowEventState state)
            =>state==null?0:state.bankDegrees*Envelope(state.timelineSeconds-state.bankStartSeconds,state.bankDurationSeconds,bankRampFraction);

        public float EvaluatePitch(WindowEventState state)
            =>state==null?0:state.pitchDegrees*Envelope(state.timelineSeconds-state.pitchStartSeconds,state.pitchDurationSeconds,bankRampFraction);

        void EnsureStorage()
        {
            if(file!=null)return;
            file=new WindowEventFile();writable=true;
            filePath=Path.Combine(string.IsNullOrEmpty(persistenceDirectoryOverride)?Path.Combine(Application.persistentDataPath,"airplane-mode"):persistenceDirectoryOverride,StorageFileName);
            if(!persistSchedule){LastStorageStatus="Persistence disabled";return;}
            bool existed=false;
            foreach(var path in new[]{filePath,filePath+".bak"})
            {
                if(!File.Exists(path))continue;existed=true;
                try
                {
                    var loaded=JsonUtility.FromJson<WindowEventFile>(File.ReadAllText(path));
                    if(loaded?.schemaVersion!=1||loaded.journeys==null||loaded.journeys.Any(s=>s==null||string.IsNullOrEmpty(s.journeyId)||
                        double.IsNaN(s.timelineSeconds)||double.IsInfinity(s.timelineSeconds)||s.timelineSeconds<0||
                        s.bankDecisions<0||s.weatherDecisions<0||s.bankCount<0||s.weatherCount<0||
                        new[]{s.nextBankSeconds,s.nextWeatherSeconds,s.lastEventEndSeconds,s.bankStartSeconds,s.bankDurationSeconds,s.weatherStartSeconds,s.weatherDurationSeconds,s.nextPitchSeconds,s.pitchStartSeconds,s.pitchDurationSeconds}.Any(v=>double.IsNaN(v)||double.IsInfinity(v))||
                        float.IsNaN(s.bankDegrees)||float.IsInfinity(s.bankDegrees)||Mathf.Abs(s.bankDegrees)>30||
                        float.IsNaN(s.pitchDegrees)||float.IsInfinity(s.pitchDegrees)||Mathf.Abs(s.pitchDegrees)>30||s.pitchDecisions<0||s.pitchCount<0||s.pitchDurationSeconds<0||
                        s.bankDurationSeconds<0||s.weatherDurationSeconds<0||!Enum.IsDefined(typeof(WindowWeather),s.weather))||
                        loaded.journeys.GroupBy(s=>s.journeyId).Any(g=>g.Count()>1))continue;
                    file=loaded;LastStorageStatus="Loaded "+path;return;
                }
                catch(Exception) { }
            }
            if(existed){writable=false;LastStorageStatus="Unreadable event state; original files preserved; using temporary schedule";}
            else LastStorageStatus="New local event schedule";
        }
        void Save()
        {
            if(!dirty||!persistSchedule||!writable||file==null)return;
            try {OfflineReferenceLibrary.AtomicWrite(filePath,JsonUtility.ToJson(file));dirty=false;lastSavedTimeline=currentState?.timelineSeconds??0;LastStorageStatus="Saved local schedule";}
            catch(Exception e){LastStorageStatus=e.GetType().Name+": "+e.Message;}
        }
        void Update()
        {
            if(preview)
            {
                previewElapsed+=Time.unscaledDeltaTime;
                BankDegrees=previewAngle*Envelope(previewElapsed,previewDuration,bankRampFraction);
                PitchDegrees=previewPitch*Envelope(previewElapsed,previewDuration,bankRampFraction);
                if(previewElapsed>=previewDuration)StopPreview();
                return;
            }
            if(cabin==null||!cabin.started||cabin.session==null||cabin.session.state!=JourneyState.InFlight)
            {Save();BankDegrees=0;PitchDegrees=0;return;}
            EnsureStorage();
            var snapshot=cabin.verifiedJourney?.Current;
            string key=snapshot?.journeyId;
            if(string.IsNullOrEmpty(key))key=cabin.session.RouteId+"|"+cabin.session.search.EnsureSimulatedDepartureUtc().Ticks;
            if(currentState==null||currentState.journeyId!=key)
            {
                Save();currentState=file.journeys.FirstOrDefault(s=>s.journeyId==key);
                if(currentState==null){currentState=CreateState(key);file.journeys.Add(currentState);dirty=true;}
                lastSavedTimeline=currentState.timelineSeconds;
            }
            if(cabin.paused){BankDegrees=enableBanking&&!cabin.reducedMotion?EvaluateBank(currentState):0;PitchDegrees=enablePitch&&!cabin.reducedMotion?EvaluatePitch(currentState):0;Save();return;}
            double clock=snapshot==null?cabin.elapsedSeconds:cabin.JourneyProgress*snapshot.simulationTargetSeconds;
            bool windowVisible=cabin.mrRoot!=null&&cabin.mrRoot.activeInHierarchy;
            bool weatherEligible=windowVisible&&(weatherView==null||weatherView.atmosphere==null||weatherView.atmosphere.VirtualAltitude<=weatherView.maximumPrecipitationAltitude);
            bool changed=Advance(currentState,clock,windowVisible&&!cabin.reducedMotion,weatherEligible);
            dirty=true;
            BankDegrees=enableBanking&&!cabin.reducedMotion&&windowVisible?EvaluateBank(currentState):0;
            PitchDegrees=enablePitch&&!cabin.reducedMotion&&windowVisible?EvaluatePitch(currentState):0;
            if(changed||clock-lastSavedTimeline>=Mathf.Max(1,saveIntervalSeconds))Save();
        }
        [ContextMenu("Preview / Left bank (no save)")] void PreviewLeft()=>PreviewBank(-1);
        [ContextMenu("Preview / Right bank (no save)")] void PreviewRight()=>PreviewBank(1);
        public void PreviewBank(float direction)
        {
            if(!Application.isPlaying){LastStorageStatus="Enter Play Mode to preview";return;}
            preview=true;previewElapsed=0;previewPitch=0;
            previewDuration=Sample(bankDurationSeconds,.5f,1);
            previewAngle=Mathf.Sign(direction)*Mathf.Min(Mathf.Clamp(maximumTiltDegrees,0,10),Sample(bankAngleDegrees,.5f,0));
        }
        [ContextMenu("Preview / Nose up (no save)")] void PreviewUp()=>PreviewPitch(1);
        [ContextMenu("Preview / Nose down (no save)")] void PreviewDown()=>PreviewPitch(-1);
        [ContextMenu("Preview / Combined axes (no save)")] void PreviewBoth()=>PreviewCombined(1,1);
        public void PreviewPitch(float direction)
        {
            PreviewBank(1);previewAngle=0;
            previewPitch=Mathf.Sign(direction)*Mathf.Min(Mathf.Clamp(maximumTiltDegrees,0,10),Sample(pitchAngleDegrees,.5f,0));
            previewDuration=Sample(pitchDurationSeconds,.5f,1);
        }
        public void PreviewCombined(float rollDirection,float pitchDirection)
        {PreviewBank(rollDirection);previewPitch=Mathf.Sign(pitchDirection)*Mathf.Min(Mathf.Clamp(maximumTiltDegrees,0,10),Sample(pitchAngleDegrees,.5f,0));}
        [ContextMenu("Preview / Stop and level (no save)")]
        public void StopPreview(){preview=false;previewElapsed=0;BankDegrees=0;PitchDegrees=0;}
        void OnApplicationPause(bool paused){if(paused)Save();}
        void OnDisable(){Save();StopPreview();}
        void OnApplicationQuit()=>Save();
    }
}

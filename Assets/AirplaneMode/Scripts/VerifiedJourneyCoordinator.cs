using System;
using System.IO;
using System.Linq;
using AirplaneMode.Archive;
using AirplaneMode.CheckIn;
using AirplaneMode.Cabin;
using AirplaneMode.FlightSelection;
using UnityEngine;
namespace AirplaneMode.Flights
{
    public sealed partial class VerifiedJourneyCoordinator:MonoBehaviour
    {
        public FlightSelectionPanelController selection;
        public FlightArchiveController archive;
        [Tooltip("Keep disabled until the resume UI and full boarding regression are accepted.")]
        public bool enableStartButton;
        [Min(1)]public float snapshotSeconds=10;
        public string lastStatus;
        public AirplaneMode.PassportV4.PassportFocusRecorder passportFocus;
        JourneyStoreV2 store;JourneyFocusRuntime runtime;string storePath;
        RouteRecord prepared;JourneyMode preparedMode;int preparedMinutes;bool preparedSplit,preparedFree;
        string currentId;double pendingSeconds;float previousElapsed,nextSave;bool cycleHandled;
        public bool HandlesCurrent=>prepared!=null&&archive?.ticket!=null&&archive.ticket.IsCurrent()&&archive.session.RouteId==prepared.originAirportId+"-"+prepared.destinationAirportId;
        public JourneySnapshot Current=>store?.Data.journeys.FirstOrDefault(j=>j.journeyId==currentId);
        internal double ActiveFocusSeconds => (Current?.accumulatedFocusSeconds ?? 0) + pendingSeconds;

        internal bool SaveBreakReminder(double nextSeconds, bool disabled = false)
        {
            var journey = Current;
            if (journey == null) return !HandlesCurrent;
            var previousNext = journey.nextFractionalBreakReminderSeconds;
            var previousDisabled = journey.breakRemindersDisabled;
            journey.nextFractionalBreakReminderSeconds = nextSeconds;
            journey.breakRemindersDisabled = disabled;
            if (store.Save()) return true;
            journey.nextFractionalBreakReminderSeconds = previousNext;
            journey.breakRemindersDisabled = previousDisabled;
            lastStatus = StorageError;
            return false;
        }

        public float RouteProgress=>Current==null?0:Mathf.Clamp01((float)((Current.accumulatedFocusSeconds+pendingSeconds)/Current.simulationTargetSeconds));
        string JourneySavePath => Path.Combine(Path.GetDirectoryName(archive.SavePath),"journeys-v2.json");
        internal bool JourneyStorageUnavailable { get; private set; }
        internal const string StorageError = "Journey data could not be read or saved. Please retry.";

        bool OpenStore()
        {
            var path=JourneySavePath;
            var opened=new JourneyStoreV2(path,archive.SavePath);
            if(!opened.Load())
            {
                JourneyStorageUnavailable=true;
                lastStatus=StorageError;
                return false;
            }
            JourneyStorageUnavailable=false;
            storePath=path;
            store=opened;
            if(!store.ImportLegacyPending())
                lastStatus="Legacy journey could not be imported; its original file was preserved";
            runtime=new JourneyFocusRuntime(store);
            return true;
        }
        public bool BeginSelected()
        {
            if(selection?.Catalog==null||selection.Catalog.demoData||archive?.session?.search==null||archive.cabin.started||
               selection.draft.focusMinutes<selection.dataSettings.minimumFocusMinutes||
               selection.draft.focusMinutes>selection.dataSettings.maximumFocusMinutes)return false;
            var route=selection.Catalog.routes.FirstOrDefault(r=>r.routeId==selection.draft.selectedRouteId);if(route==null||!OpenStore())return false;
            var session=archive.session;var row=session.search.ImportVerifiedRoute(selection.Catalog,route);
            preparedSplit=selection.ConfirmSplit;
            preparedFree=selection.ConfirmFree && preparedSplit;
            int minutes=preparedFree ? route.referenceDurationMinutes : selection.draft.focusMinutes;
            session.search.selectedRouteId=row.id;session.search.focusMinutes=minutes;session.search.simulatedDepartureUtcTicks=0;session.preferencesConfirmed=false;
            prepared=JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(route));preparedMode=selection.draft.mode;preparedMinutes=minutes;
            currentId=null;pendingSeconds=0;previousElapsed=0;cycleHandled=false;archive.cabin.elapsedSeconds=0;archive.cabin.resumeElapsedSeconds=0;
            bool opened;
            if(session.flowMode==BoardingFlowMode.QuickStudy){session.ApplyQuickDefaults(Path.GetDirectoryName(archive.SavePath));opened=session.ConfirmPreferences()&&archive.ticket.IssueQuickVirtualTicket()&&archive.cabin.TryEnter(CabinMode.MRWindow);}
            else
            {
                var settings = new AirplaneMode.PassportV4.PassportSettingsStore(Path.GetDirectoryName(archive.SavePath));
                session.ApplyDrinkDefault(settings.Load() ? settings.Data : null);
                opened=selection.legacySearch?.checkIn!=null&&selection.legacySearch.checkIn.Show();
            }
            if(!opened){prepared=null;lastStatus="Boarding flow did not open";return false;}
            selection.Close();lastStatus="Verified route prepared; journey is created only after boarding";return true;
        }
        public bool ResumeJourney(string id,int focusMinutes,bool free=false)
        {
            if(archive?.cabin==null||archive.cabin.started&&!archive.cabin.paused||focusMinutes<=0)return false;
            if((store==null||storePath!=JourneySavePath||JourneyStorageUnavailable)&&!OpenStore())return false;
            var snapshot=store.Data.journeys.FirstOrDefault(j=>j.journeyId==id);
            if(snapshot?.route==null||snapshot.needsRouteResolution||snapshot.simulationTargetSeconds<=0||snapshot.status=="arrived"||snapshot.status=="terminated")return false;
            if (!snapshot.synchronizeArrivalWithFocus)
            {
                int remaining = Math.Max(1, (int)Math.Ceiling((snapshot.simulationTargetSeconds - snapshot.accumulatedFocusSeconds) / 60));
                focusMinutes = free ? remaining : Math.Min(remaining, focusMinutes);
            }
            var catalog=selection.dataSettings.OpenRepository(DateTime.UtcNow).Catalog;
            // Restore the saved D/provenance, even if the statistical library has since changed.
            var savedCatalog=new RouteCatalogData{airports=catalog.airports,cities=catalog.cities,routes=new[]{snapshot.route},statisticalReference=true};
            var row=archive.session.search.ImportVerifiedRoute(savedCatalog,snapshot.route);
            archive.session.search.simulatedDepartureUtcTicks=0;
            if((snapshot.status=="inFlight"&&!runtime.Pause(id))||!runtime.Resume(id,focusMinutes,free))
            {
                JourneyStorageUnavailable=!string.IsNullOrEmpty(store.LastError);
                return false;
            }
            var s=snapshot.cabinSettings??new CabinSettingsSnapshot();
            if(snapshot.synchronizeArrivalWithFocus)focusMinutes=snapshot.sessionFocusMinutes;
            float restoredElapsed=snapshot.synchronizeArrivalWithFocus?(float)snapshot.sessionFocusSeconds:0f;
            archive.session.RestoreConfirmedFlight(row.id,focusMinutes,(SeatRegion)s.seatRegion,(SeatSide)s.seatSide,(MealChoice)s.meal,(DrinkChoice)s.drink,(RestChoice)s.rest,(CabinMood)s.mood,string.IsNullOrWhiteSpace(s.nickname)?"旅客":s.nickname);
            archive.ticket.RestoreScannedTicket(id);archive.cabin.started=false;archive.cabin.elapsedSeconds=0;archive.cabin.resumeElapsedSeconds=restoredElapsed;
            prepared=JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(snapshot.route));preparedMode=snapshot.mode;preparedMinutes=focusMinutes;
            currentId=id;pendingSeconds=0;previousElapsed=restoredElapsed;cycleHandled=false;
            if(!archive.cabin.TryEnter(CabinMode.MRWindow)){runtime.Pause(id);return false;}
            selection.Close();SelectedPending=null;archive.arrivalCanvas.gameObject.SetActive(false);lastStatus="Saved journey resumed without check-in; fixed target retained";return true;
        }
        void LateUpdate(){Tick();}
        public void Tick()
        {
            if(!HandlesCurrent||archive.cabin==null||!archive.cabin.started||!archive.ticket.scanned)return;
            var cabin=archive.cabin;var session=archive.session;
            if(currentId==null){
                var settings=new CabinSettingsSnapshot{seatRegion=(int)session.seatRegion,seatSide=(int)session.seatSide,meal=(int)session.meal,drink=(int)session.drink,rest=(int)session.rest,mood=(int)session.mood};
                var created=runtime.Begin(prepared,preparedMinutes,preparedMode,settings,archive.ticket.recordId,preparedSplit,preparedFree);
                if(created==null){cabin.paused=true;lastStatus="Could not persist journey start";return;}currentId=created.journeyId;
            }
            var journey=Current;
            double focusDelta=Math.Max(0,(double)cabin.elapsedSeconds-previousElapsed);
            if(journey.synchronizeArrivalWithFocus&&focusDelta>0)
                focusDelta=Math.Max(0,(double)cabin.elapsedSeconds-journey.sessionFocusSeconds-pendingSeconds);
            passportFocus?.Sample(journey,journey.accumulatedFocusSeconds+pendingSeconds,focusDelta,DateTime.UtcNow);
            pendingSeconds+=focusDelta;previousElapsed=cabin.elapsedSeconds;
            bool crossedArrival=Current.status!="arrived"&&Current.accumulatedFocusSeconds+pendingSeconds>=Current.simulationTargetSeconds;
            if(Time.unscaledTime>=nextSave||cabin.paused||cabin.RemainingSeconds<=0||crossedArrival){if(!Flush())return;nextSave=Time.unscaledTime+snapshotSeconds;}
            if(Current.status=="arrived"&&archive.store.Find(currentId)==null){
                if(!archive.store.CommitCompleted(currentId,session,out _,true,Mathf.CeilToInt((float)Current.accumulatedFocusSeconds/60))){cabin.paused=true;lastStatus="Arrival history could not be persisted";return;}
                archive.RefreshHistory();
            }
            if((cabin.RemainingSeconds<=0||Current.status=="arrived")&&!cycleHandled){
                cycleHandled=true;cabin.paused=true;
                if(Current.status=="arrived"){
                    var record=archive.store.Find(currentId);int oldMinutes=record.focusMinutes;record.focusMinutes=Mathf.CeilToInt((float)Current.accumulatedFocusSeconds/60);
                    if(!archive.store.Save()){record.focusMinutes=oldMinutes;cycleHandled=false;lastStatus="Final focus total could not be saved";return;}
                    archive.PresentVerifiedArrival(currentId);
                    cabin.LeaveFocusMode();
                }
                else
                {
                    if(!EndCurrentFocusSession()){cycleHandled=false;lastStatus="Focus session pause could not be saved";return;}
                    session.state=JourneyState.Interrupted;
                    cabin.LeaveFocusMode();
                    lastStatus="Focus session completed; partial journey saved";
                    selection.Open();
                    OpenPendingList();
                }
                cabin.service?.PlayFocusEndSound();
            }
        }
        public bool Flush()
        {
            if(currentId==null||pendingSeconds<=0)return SavePassportFocus();
            bool previouslyArrived=Current?.status=="arrived";
            if(!runtime.Advance(currentId,pendingSeconds,true,out _)){archive.cabin.paused=true;lastStatus="Snapshot failed; pending focus time retained for retry";return false;}
            if(!previouslyArrived&&Current?.status=="arrived")passportFocus?.Arrived(Current,DateTime.UtcNow);
            pendingSeconds=0;return SavePassportFocus();
        }
        bool SavePassportFocus(){if(passportFocus==null||passportFocus.Checkpoint())return true;if(archive?.cabin!=null)archive.cabin.paused=true;lastStatus="Passport focus log save failed; unsaved samples retained for retry";return false;}
        public bool EndCurrentFocusSession()
        {
            if(currentId==null)return true;
            passportFocus?.Finish();
            if(!Flush())return false;
            if(Current!=null&&Current.status!="arrived"&&!runtime.Pause(currentId))return false;
            currentId=null;prepared=null;pendingSeconds=0;previousElapsed=0;return true;
        }
        void OnApplicationPause(bool paused){if(paused){if(archive?.cabin!=null)archive.cabin.paused=true;Flush();}}
        void OnApplicationQuit(){if(Flush()&&currentId!=null&&Current?.status!="arrived")runtime.Pause(currentId);}
        void OnDisable(){if(Flush()&&currentId!=null&&Current?.status!="arrived")runtime.Pause(currentId);}
    }
}




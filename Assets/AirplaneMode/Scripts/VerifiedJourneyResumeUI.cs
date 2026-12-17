using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.Flights
{
    public sealed partial class VerifiedJourneyCoordinator
    {
        public JourneySnapshot SelectedPending {get;private set;}
        int savedPage;float nextPendingRead;string peekPath;
        Button terminateSaved;
        JourneySnapshot[] pendingCache=Array.Empty<JourneySnapshot>();
        public JourneySnapshot[] PendingJourneys
        {
            get{
                if(archive==null)return Array.Empty<JourneySnapshot>();
                string path=JourneySavePath;
                if(store!=null&&path==storePath)return PendingFromStore();
                if(path!=peekPath||Time.realtimeSinceStartup>=nextPendingRead){
                    peekPath=path;nextPendingRead=Time.realtimeSinceStartup+1;pendingCache=Array.Empty<JourneySnapshot>();
                    if(File.Exists(path)||File.Exists(path+".bak")||File.Exists(path+".tmp"))
                    {
                        var peek=new JourneyStoreV2(path,archive.SavePath);
                        JourneyStorageUnavailable=!peek.Load();
                        if(!JourneyStorageUnavailable)
                            pendingCache=peek.Data.journeys.Where(Pending).OrderByDescending(j=>j.updatedAtUtc).ToArray();
                    }
                }
                return pendingCache;
            }
        }
        static bool Pending(JourneySnapshot j)=>j!=null&&(j.status=="paused"||j.status=="inFlight");
        JourneySnapshot[] PendingFromStore()=>store.Data.journeys.Where(Pending).OrderByDescending(j=>j.updatedAtUtc).ToArray();
        static bool Ready(JourneySnapshot j)=>j?.route!=null&&!j.needsRouteResolution&&j.referenceDurationMinutes>0&&j.simulationTargetSeconds>0;
        public bool HasPending=>PendingJourneys.Length>0;
        IEnumerator Start(){
            yield return null;yield return null;yield return null;
            // Passport can be opened before flight selection, so resolve its historical
            // airport pairs at boot, independently of the flight selection panel lifecycle.
            try
            {
                var catalog = selection.Catalog ?? selection.dataSettings?.OpenRepository(DateTime.UtcNow).Catalog;
                archive.session.search.ImportVerifiedAirportDirectory(catalog);
                if (OpenStore() && !store.ResolveLegacyRoutes(catalog))
                    lastStatus = "Legacy route could not be saved; its original file was preserved";
            }
            catch (Exception ex) { Debug.LogWarning("Archive airport directory unavailable: " + ex.Message, this); }
        }
        public void OpenPendingList()
        {
            if (archive.cabin.OwnsFocusSession) return;
            if (selection.flightSelectionRoot == null || !selection.flightSelectionRoot.gameObject.activeInHierarchy) selection.Open();
            SelectedPending=null;savedPage=0;selection.draft.mode=JourneyMode.Resume;selection.Show(FlightSelectionView.SavedJourneys);
            archive.arrivalCanvas.gameObject.SetActive(false);if(archive.cabin.home?.roomSetupCanvas!=null)archive.cabin.home.roomSetupCanvas.gameObject.SetActive(false);
        }
        static UnityEngine.UI.Button B(GameObject root,string n)=>root.GetComponentsInChildren<UnityEngine.UI.Button>(true).FirstOrDefault(b=>b.name==n);
        static void T(GameObject root,string name,string value){var t=root.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name==name);if(t!=null)t.text=value;}
        public void RenderSavedCards()
        {
            var panel=selection.ui03Routes;var journeys=PendingJourneys;var cards=selection.RouteCards;if(cards.Count==0)return;
            T(panel,"HeaderTitle","UNFINISHED JOURNEYS");
            var durationTabs=panel.transform.Find("LocationDurationTabs");
            if(durationTabs!=null)durationTabs.gameObject.SetActive(false);
            foreach(string n in new[]{"OriginButton","LocationSort"}){var b=B(panel,n);if(b!=null)b.gameObject.SetActive(false);}
            foreach(string n in new[]{"OriginText","FocusText"}){var t=panel.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name==n);if(t!=null)t.gameObject.SetActive(false);}
            T(panel,"EmptyText",journeys.Length==0?(JourneyStorageUnavailable?StorageError:"No unfinished journeys"):"");
            int pageCount=Math.Max(1,(journeys.Length+cards.Count-1)/cards.Count);savedPage%=pageCount;
            for(int i=0;i<cards.Count;i++){
                var button=cards[i];
                int index=savedPage*cards.Count+i;bool visible=index<journeys.Length;button.gameObject.SetActive(visible);if(!visible)continue;
                var j=journeys[index];button.onClick.RemoveAllListeners();button.interactable=true;
                var fields=button.GetComponent<RecommendedRouteView>();
                if(j.route!=null && selection.Catalog!=null)fields?.Bind(j.route,selection.Catalog);
                else fields?.ClearRoute();
                fields?.SetExpanded(j.route,selection.Catalog,false);
                T(button.gameObject,"DestinationName",j.route==null?j.legacyRouteId:j.route.originAirportId+" → "+j.route.destinationAirportId);
                button.GetComponent<RecommendedRouteView>()?.SetHeading(j.route==null?j.legacyRouteId:j.route.originAirportId+" → "+j.route.destinationAirportId,selection.reducedMotion);
                T(button.gameObject,"ReferenceTime",Ready(j)?Math.Ceiling(Math.Max(0,j.simulationTargetSeconds-j.accumulatedFocusSeconds)/60)+" min left":"Needs source verification");
                T(button.gameObject,"MatchHint",Ready(j)?Math.Min(100,j.accumulatedFocusSeconds/j.simulationTargetSeconds*100).ToString("0")+"% complete":"Legacy record retained");
                string id=j.journeyId;button.onClick.AddListener(()=>SelectPending(id));
            }
            var next=B(panel,"ContinueButton");if(next!=null){next.gameObject.SetActive(pageCount>1);next.onClick.RemoveAllListeners();T(next.gameObject,"Label","Next page");next.onClick.AddListener(()=>{savedPage=(savedPage+1)%pageCount;RenderSavedCards();});}
            Canvas.ForceUpdateCanvases();var scroll=panel.GetComponentInChildren<ScrollRect>();if(scroll!=null){LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);scroll.verticalNormalizedPosition=1;}
        }
        public void SelectPending(string id)
        {
            SelectedPending=PendingJourneys.FirstOrDefault(j=>j.journeyId==id);if(SelectedPending==null)return;
            selection.PrepareSavedPlan(SelectedPending);
            selection.draft.focusMinutes=Mathf.Clamp(SelectedPending.sessionFocusMinutes,20,720);selection.draft.mode=JourneyMode.Resume;selection.Show(FlightSelectionView.Resume);
        }
        public void RenderResumeConfirm()
        {
            var j=SelectedPending;var panel=selection.ui05Confirm;if(j==null)return;
            bool ready = Ready(j);
            T(panel,"HeaderTitle","RESUME JOURNEY");T(panel,"ConfirmTitle","RESUME JOURNEY");
            T(panel,"RouteLine",ready?j.route.originAirportId+" → "+j.route.destinationAirportId:j.legacyRouteId);
            double sessionSeconds=j.synchronizeArrivalWithFocus
                ? Math.Max(0,j.sessionFocusMinutes*60d-j.sessionFocusSeconds)
                : selection.draft.focusMinutes*60d;
            T(panel,"SessionTime",ready?FlightSelectionPanelController.FormatDuration((int)Math.Ceiling(sessionSeconds/60)):"—");
            T(panel,"ReferenceTime",ready?FlightSelectionPanelController.FormatDuration(j.referenceDurationMinutes):"—");
            T(panel,"CompletedLabel","Already completed");T(panel,"CompletedTime",Math.Floor(j.accumulatedFocusSeconds/60)+" min");
            T(panel,"AdaptationHint",ready?Math.Ceiling(Math.Max(0,j.simulationTargetSeconds-j.accumulatedFocusSeconds)/60)+" min remaining · saved preferences":"Needs source verification");
            selection.ApplySavedPlanView(j, ready);
            var start=B(panel,"StartButton");if(start!=null)start.interactable=enableStartButton&&ready;
            panel.GetComponent<FlightConfirmationDetails>()?.Bind(ready?j.route:null,selection.Catalog);
            EnsureTerminateButton();if(terminateSaved!=null)terminateSaved.gameObject.SetActive(true);
        }
        void EnsureTerminateButton()
        {
            if (terminateSaved != null) return;
            terminateSaved = B(selection.ui05Confirm, "TerminateSavedJourney");
            if (terminateSaved == null) return;
            var label = terminateSaved.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "End journey";
            terminateSaved.onClick.AddListener(() => TerminateSelected());
        }
        public void RestoreConfirmationControls()
        {
            var button = terminateSaved != null ? terminateSaved : B(selection.ui05Confirm, "TerminateSavedJourney");
            if (button != null) button.gameObject.SetActive(false);
        }
        public bool TerminateSelected()
        {
            if(SelectedPending==null)return false;
            string id=SelectedPending.journeyId;if(store==null||storePath!=JourneySavePath){if(!OpenStore())return false;}
            if(currentId==id&&!Flush())return false;
            var old=store.Data.journeys.FirstOrDefault(j=>j.journeyId==id);if(old==null||old.status=="arrived")return false;
            var saved=JsonUtility.FromJson<JourneySnapshot>(JsonUtility.ToJson(old));saved.status="terminated";saved.updatedAtUtc=DateTime.UtcNow.ToString("O");if(!store.Upsert(saved))return false;
            if(currentId==id){archive.cabin.paused=true;archive.cabin.started=false;archive.cabin.ExitToDesk();archive.ticket.CancelRestoredTicket();prepared=null;currentId=null;pendingSeconds=0;}
            SelectedPending=null;nextPendingRead=0;if(HasPending)OpenPendingList();else{selection.Close();archive.cabin.home?.Refresh();}return true;
        }
        public bool ResumeSelected()=>SelectedPending!=null&&ResumeJourney(SelectedPending.journeyId,selection.draft.focusMinutes,selection.ConfirmFree);
    }
}

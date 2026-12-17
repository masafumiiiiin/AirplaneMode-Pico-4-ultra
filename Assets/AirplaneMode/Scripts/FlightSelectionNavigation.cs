using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.Flights
{
    public sealed partial class FlightSelectionPanelController
    {
        public bool JourneyFlowVisible=>flightSelectionRoot!=null&&flightSelectionRoot.gameObject.activeSelf||legacySearch?.checkIn?.root?.gameObject.activeInHierarchy==true;
        public void ToggleJourneyFlow()
        {
            if(archive?.cabin?.OwnsFocusSession==true)return;
            if(JourneyFlowVisible){legacySearch?.checkIn?.Hide();Close();return;}
            legacySearch?.checkIn?.Hide();destinationConfirmation=false;choosingInitialHome=false;
            Open();
        }
        public void CloseForRoomSetup()
        {
            SaveDraft();
            if(closeRoutine!=null){StopCoroutine(closeRoutine);closeRoutine=null;}
            legacySearch?.checkIn?.Hide();
            HideFlightSelectionImmediately();
        }
        public void ReturnFromCheckIn()
        {
            if(archive?.cabin?.OwnsFocusSession==true)return;
            if(closeRoutine!=null){StopCoroutine(closeRoutine);closeRoutine=null;}
            if (flightSelectionRoot == null) return;
            foreach(var group in flightSelectionRoot.GetComponentsInChildren<CanvasGroup>(true))group.alpha=1;
            if(draft.mode==FlightSelection.JourneyMode.DestinationJourney){destinationConfirmation=true;Show(FlightSelectionView.Destination);}
            else Show(FlightSelectionView.FocusConfirm);
            ShowFlightSelectionRoot();
        }
        void ApplyNavigationRules()
        {
            foreach(var button in flightSelectionRoot.GetComponentsInChildren<Button>(true))if(button.name=="CloseButton")button.gameObject.SetActive(false);
            foreach(var panel in new[]{ui01Mode,ui02Duration,ui03Routes,ui04Destination,ui04AOrigin,ui05Confirm}){
                var close=Find<Button>(panel,"CloseButton");if(close!=null)close.gameObject.SetActive(false);
                var back=Find<Button>(panel,"BackButton");if(back!=null)back.gameObject.SetActive(panel!=ui01Mode);
            }
            // Recommendation list is a sibling, its parent navigation is shared with the left page.
            if(focusOriginPanel!=null&&focusOriginPanel.close!=null)focusOriginPanel.close.gameObject.SetActive(false);
            foreach(var name in new[]{"Q25","Q45","Q60","Q90","Q120"}){
                var button=Find<Button>(ui05Confirm,name);if(button!=null)button.gameObject.SetActive(false);
            }
        }
    }
}

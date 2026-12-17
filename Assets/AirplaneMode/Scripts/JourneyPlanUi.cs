
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.FlightSelection;

namespace AirplaneMode.Flights
{
    public sealed partial class FlightSelectionPanelController
    {
        bool confirmSplit;
        bool confirmFree;
        bool editingConfirmationTime;
        FlightSelectionView confirmationReturn;
        int confirmationMinutes;
        bool splitBeforeTimeEdit;
        bool hasConfirmationTime;

        internal bool ConfirmSplit => confirmSplit || !CanCompleteInOneSession(SelectedRoute(), draft.focusMinutes);
        internal bool ConfirmFree => confirmFree;
        internal static bool CanCompleteInOneSession(RouteRecord route, int minutes) =>
            route != null && Math.Abs(route.referenceDurationMinutes - minutes) <= Math.Min(15d, route.referenceDurationMinutes * .2d);

        void BindJourneyPlan()
        {
            On(ui05Confirm, "ArriveThisSession", () => SelectArrivalPlan(false));
            On(ui05Confirm, "SplitJourney", () => SelectArrivalPlan(true));
            On(ui05Confirm, "FreeTiming", () => SelectSessionTiming(true));
            On(ui05Confirm, "TimedSession", () => SelectSessionTiming(false));
        }

        void SelectArrivalPlan(bool split)
        {
            var route = SelectedRoute();
            if (route == null || (!split && !CanCompleteInOneSession(route, draft.focusMinutes))) return;
            confirmSplit = split;
            if (!split) confirmFree = false;
            RefreshConfirm();
        }

        void SelectSessionTiming(bool free)
        {
            if (draft.mode == JourneyMode.Resume ? !ConfirmSplitForResume() : SelectedRoute() == null || !ConfirmSplit) return;
            confirmFree = free;
            RefreshConfirm();
        }

        bool ConfirmSplitForResume()
        {
            var saved = GetComponent<VerifiedJourneyCoordinator>()?.SelectedPending;
            return saved != null && !saved.synchronizeArrivalWithFocus;
        }

        void OpenJourneyConfirmation()
        {
            var route = SelectedRoute();
            if (route == null) return;
            destinationConfirmation = draft.mode == JourneyMode.DestinationJourney;
            if (destinationConfirmation && !hasConfirmationTime)
                confirmationMinutes = Mathf.Clamp(route.referenceDurationMinutes, dataSettings.minimumFocusMinutes, dataSettings.maximumFocusMinutes);
            if (destinationConfirmation) draft.focusMinutes = confirmationMinutes;
            confirmSplit = !CanCompleteInOneSession(route, draft.focusMinutes);
            confirmFree = confirmSplit && destinationConfirmation && route.referenceDurationMinutes > dataSettings.maximumFocusMinutes;
            Show(destinationConfirmation ? FlightSelectionView.Destination : FlightSelectionView.FocusConfirm);
        }

        internal void PrepareSavedPlan(JourneySnapshot saved) => confirmFree = saved != null && !saved.synchronizeArrivalWithFocus && saved.freeFocusSession;

        internal void ApplySavedPlanView(JourneySnapshot saved, bool ready) => ApplyJourneyPlanView(ready ? saved.route : null, saved);

        void ApplyJourneyPlanView(RouteRecord route, JourneySnapshot saved = null)
        {
            bool resume = saved != null;
            bool split = resume ? !saved.synchronizeArrivalWithFocus : ConfirmSplit;
            bool hasRoute = route != null;
            SetPlanControl("ArriveThisSession", hasRoute && !resume, !split, CanCompleteInOneSession(route, draft.focusMinutes));
            SetPlanControl("SplitJourney", hasRoute && !resume, split);
            bool showSessionTiming = hasRoute && split;
            SetPlanControl("FreeTiming", showSessionTiming, confirmFree);
            SetPlanControl("TimedSession", showSessionTiming, !confirmFree);
            var arrivalSeparator = Find<TMP_Text>(ui05Confirm, "Split");
            if (arrivalSeparator != null) arrivalSeparator.gameObject.SetActive(hasRoute && !resume);
            var timingSeparator = Find<TMP_Text>(ui05Confirm, "Split1");
            if (timingSeparator != null) timingSeparator.gameObject.SetActive(showSessionTiming);
            var edit = Find<Button>(ui05Confirm, "EditTimeButton");
            if (edit != null) edit.gameObject.SetActive(hasRoute && !editingConfirmationTime && (!split || !confirmFree) && (!resume || split));

            double total = saved?.simulationTargetSeconds ?? (route?.referenceDurationMinutes ?? 0) * 60d;
            double completed = saved?.accumulatedFocusSeconds ?? 0;
            var bar = Find<Image>(ui05Confirm, "SessionForecastFill");
            if (bar != null)
            {
                bar.type = Image.Type.Filled;
                bar.fillMethod = Image.FillMethod.Horizontal;
                bar.fillAmount = (float)Math.Clamp(completed / Math.Max(1, total), 0, 1);
                bar.gameObject.SetActive(hasRoute && split && bar.fillAmount > 0);
            }
            var track = Find<RectTransform>(ui05Confirm, "JourneyProgressTrack");
            if (track != null) track.gameObject.SetActive(hasRoute && split);
            var completedLabel = Find<TMP_Text>(ui05Confirm, "CompletedLabel");
            if (completedLabel != null)
            {
                completedLabel.gameObject.SetActive(hasRoute && split);
                completedLabel.text = "Progress";
            }
            var completedTime = Find<TMP_Text>(ui05Confirm, "CompletedTime");
            if (completedTime != null)
            {
                completedTime.gameObject.SetActive(hasRoute && split);
                completedTime.text = FormatDuration((int)(completed / 60)) + " / " + FormatDuration((int)Math.Ceiling(total / 60));
            }
            if (!hasRoute) return;
            int remaining = (int)Math.Ceiling(Math.Max(0, total - completed) / 60);
            if (split)
                SetText(ui05Confirm, "SessionTime", confirmFree ? "Open-ended" : FormatDuration(Math.Min(draft.focusMinutes, remaining)));
            if (split && !confirmFree && draft.focusMinutes < remaining)
                SetText(ui05Confirm, "AdaptationHint", FormatDuration(remaining - draft.focusMinutes) + " left after this session");
            else SetText(ui05Confirm, "AdaptationHint", "");
        }

        void SetPlanControl(string name, bool visible, bool active, bool interactable = true)
        {
            var button = Find<Button>(ui05Confirm, name);
            if (button == null) return;
            button.gameObject.SetActive(visible);
            button.interactable = interactable;
            if (button.image != null) button.image.color = active ? selected : idle;
        }
    }
}


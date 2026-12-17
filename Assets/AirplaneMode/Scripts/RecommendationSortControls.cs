namespace AirplaneMode.Flights
{
    public sealed partial class FlightSelectionPanelController
    {
        void SelectAnyFocusOrigin()
        {
            if(archive?.cabin?.OwnsFocusSession==true)return;
            draft.focusAnyOrigin=true;draft.selectedRouteId=null;draft.destinationCityId=null;previewCriteriaCaptured=false;
            Recompute();Show(FlightSelectionView.FocusList);NotifySelection("search-results");
        }
    }
}

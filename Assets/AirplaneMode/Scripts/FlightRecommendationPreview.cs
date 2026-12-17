using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.Flights
{
    public sealed partial class FlightSelectionPanelController
    {
        bool destinationConfirmation,previewCriteriaCaptured;
        string previewOrigin,previewDestination;
        public void PickRecommendation(string routeId)
        {
            if((CurrentView!=FlightSelectionView.FocusList&&CurrentView!=FlightSelectionView.Destination)||!recommendations.Any(r=>r.routeId==routeId))return;
            SelectRoute(routeId,"globe-route");
        }
        void FocusSelectedRecommendation()
        {
            var scroll=Find<ScrollRect>(ui03Routes,"RouteScroll");
            int index=recommendations.FindIndex(r=>r.routeId==draft.selectedRouteId);
            if(scroll==null||index<0)return;
            Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            if (index >= RouteCards.Count) return;
            var row = RouteCards[index];
            var corners = new Vector3[4];
            ((RectTransform)row.transform).GetWorldCorners(corners);
            float top=scroll.content.InverseTransformPoint(corners[1]).y;
            float range=scroll.content.rect.height-scroll.viewport.rect.height;
            routeScrollPosition=range<=0?1:Mathf.Clamp01(1+top/range);scroll.verticalNormalizedPosition=routeScrollPosition;
        }
    }
}

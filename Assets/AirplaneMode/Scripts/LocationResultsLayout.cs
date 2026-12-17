using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.Flights
{
    public sealed partial class FlightSelectionPanelController
    {
        [Header("Destination results layout / 地点模式推荐布局")]
        [Min(600),Tooltip("Right panel height in Canvas units / 右侧面板高度（UI单位）")]public float destinationResultsHeight=800;
        [Min(300),Tooltip("Legacy viewport cap / 可视区高度上限")]public float destinationResultsViewportHeight=560;
        [Range(1,10),Tooltip("Visible collapsed cards including the partial last card / 可见航班数，含末条露出比例")]public float visibleRecommendationCards=4.7f;
        bool usesAuthoredResultsLayout;
        bool capturedResultsLayout,resultsExpanded,lastFocusLayout;
        Vector2 rightSize,backgroundSize,headerPosition,scrollSize,scrollPosition,continuePosition;
        Vector2 viewportMin,viewportMax,viewportOffsetMin,viewportOffsetMax;
        Vector3 resultsColliderSize;
        readonly System.Collections.Generic.Dictionary<RectTransform,Vector2> resultsHeaderControls=new();
        void LayoutExpandedLocationResults(bool expanded)
        {
            if (ui03Routes == null) return;
            var root=(RectTransform)ui03Routes.transform;var background=Find<RectTransform>(ui03Routes,"Glass Background");
            var header=Find<RectTransform>(ui03Routes,"HeaderTitle");var scroll=Find<ScrollRect>(ui03Routes,"RouteScroll");var next=Find<RectTransform>(ui03Routes,"ContinueButton");
            if(background==null||header==null||scroll==null)return;
            var area=(RectTransform)scroll.transform;var box=root.GetComponent<BoxCollider>();
            if (usesAuthoredResultsLayout)
            {
                // Older scene instances serialize the original Canvas height as a root override.
                root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, background.rect.height);
                if (box != null) box.size = new Vector3(root.rect.width, root.rect.height, box.size.z);
                return;
            }
            if (next == null || scroll.viewport == null || scroll.content == null) return;
            if(!capturedResultsLayout){capturedResultsLayout=true;rightSize=root.sizeDelta;backgroundSize=background.sizeDelta;headerPosition=header.anchoredPosition;scrollSize=area.sizeDelta;scrollPosition=area.anchoredPosition;continuePosition=next.anchoredPosition;viewportMin=scroll.viewport.anchorMin;viewportMax=scroll.viewport.anchorMax;viewportOffsetMin=scroll.viewport.offsetMin;viewportOffsetMax=scroll.viewport.offsetMax;if(box!=null)resultsColliderSize=box.size;}
            if(resultsHeaderControls.Count==0)foreach(string name in new[]{"BackButton","CloseButton","OriginButton","OriginText","FocusText"}){var control=Find<RectTransform>(ui03Routes,name);if(control!=null)resultsHeaderControls[control]=control.anchoredPosition;}
            bool focus=draft.mode==AirplaneMode.FlightSelection.JourneyMode.FocusFlight;
            if(resultsExpanded==expanded&&lastFocusLayout==focus)return;resultsExpanded=expanded;lastFocusLayout=focus;
            foreach(var item in resultsHeaderControls){if(item.Key==null)continue;float inset=item.Key.name=="OriginButton"||item.Key.name=="OriginText"?80:item.Key.name=="FocusText"?122:32;item.Key.anchoredPosition=expanded?new Vector2(item.Value.x,destinationResultsHeight*.5f-inset):item.Value;}
            if(expanded){
                root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,destinationResultsHeight);background.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,destinationResultsHeight);header.anchoredPosition=new Vector2(headerPosition.x,destinationResultsHeight*.5f-32);
                var group=scroll.content.GetComponent<VerticalLayoutGroup>();float gap=group==null?8:group.spacing;float cardHeight=104;var first=RouteCards.Count>0?RouteCards[0]:null;if(first!=null){var view=first.GetComponent<RecommendedRouteView>();cardHeight=view!=null?view.CollapsedHeight:((RectTransform)first.transform).rect.height;}
                float desired=(cardHeight+gap)*visibleRecommendationCards-gap;
                float listTop = -18 + 280 - (focus ? 24 : 0);
                next.anchoredPosition = new Vector2(continuePosition.x, -destinationResultsHeight * .5f + 56);
                float buttonTop = next.anchoredPosition.y + next.rect.yMax;
                float viewportLimit = Mathf.Max(1, listTop - buttonTop - gap);
                area.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    Mathf.Min(desired, destinationResultsViewportHeight, destinationResultsHeight - 240, viewportLimit));
                area.anchoredPosition = new Vector2(scrollPosition.x, listTop - area.rect.height * .5f);
                scroll.viewport.anchorMin=Vector2.zero;scroll.viewport.anchorMax=Vector2.one;scroll.viewport.offsetMin=scroll.viewport.offsetMax=Vector2.zero;
                if(box!=null)box.size=new Vector3(box.size.x,destinationResultsHeight,box.size.z);
            }else{
                root.sizeDelta=rightSize;background.sizeDelta=backgroundSize;header.anchoredPosition=headerPosition;area.sizeDelta=scrollSize;area.anchoredPosition=scrollPosition;next.anchoredPosition=continuePosition;
                scroll.viewport.anchorMin=viewportMin;scroll.viewport.anchorMax=viewportMax;scroll.viewport.offsetMin=viewportOffsetMin;scroll.viewport.offsetMax=viewportOffsetMax;if(box!=null)box.size=resultsColliderSize;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        }
    }
}

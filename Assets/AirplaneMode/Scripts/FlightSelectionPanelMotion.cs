using System.Collections;
using UnityEngine;

namespace AirplaneMode.Flights
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FlightSelectionPanelMotion : MonoBehaviour
    {
        [Range(.18f,.24f)] public float appearSeconds=.2f;
        public bool reducedMotion;
        Coroutine animation;
        public float slideCanvasUnits=8f;
        void OnEnable()
        {
            if(animation!=null)StopCoroutine(animation);
            animation=StartCoroutine(Appear());
        }
        IEnumerator Appear()
        {
            var group=GetComponent<CanvasGroup>();
            var controller=GetComponentInParent<FlightSelectionPanelController>();
            var background=transform.Find("Glass Background");
            var contentPosition=background!=null?background.localPosition:Vector3.zero;
            float duration=reducedMotion || (controller!=null&&controller.reducedMotion)?0:appearSeconds;
            float elapsed=0;group.alpha=duration==0?1:0;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;
                group.alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration));
                if(background!=null)background.localPosition=contentPosition+Vector3.down*(1-group.alpha)*slideCanvasUnits;
                yield return null;
            }
            if(background!=null)background.localPosition=contentPosition;
            group.alpha=1;animation=null;
        }
    }
}

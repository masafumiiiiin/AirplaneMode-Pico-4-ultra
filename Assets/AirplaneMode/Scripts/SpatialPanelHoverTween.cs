using UnityEngine;
using UnityEngine.EventSystems;

namespace AirplaneMode.UI
{
    /// <summary>Uses Unity's built-in AnimationCurve as a lightweight panel hover tween.</summary>
    [DisallowMultipleComponent]
    public sealed class SpatialPanelHoverTween : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("悬停缩放 / Hover scale")][Range(1f,1.08f)] public float hoverScale=1.025f;
        [Tooltip("过渡时长 / Duration in seconds")][Range(.05f,.6f)] public float duration=.18f;
        [Tooltip("动效曲线 / Tween easing")] public AnimationCurve easing=AnimationCurve.EaseInOut(0,0,1,1);
        Vector3 originalScale;
        float from,to,elapsed;
        bool entered;

        void Awake() { originalScale=transform.localScale; }
        void OnEnable() { originalScale=transform.localScale;from=to=0;elapsed=duration; }
        void OnDisable() { if(originalScale!=Vector3.zero)transform.localScale=originalScale; }
        void Update()
        {
            if(elapsed>=duration)return;
            elapsed=Mathf.Min(duration,elapsed+Time.unscaledDeltaTime);
            float v=Mathf.Lerp(from,to,easing.Evaluate(elapsed/Mathf.Max(.001f,duration)));
            transform.localScale=originalScale*(1+(hoverScale-1)*v);
        }
        void Set(bool value)
        {
            if(entered==value)return;
            entered=value;
            float current=(transform.localScale.x/Mathf.Max(.0001f,originalScale.x)-1)/Mathf.Max(.0001f,hoverScale-1);
            from=Mathf.Clamp01(current);to=value?1:0;elapsed=0;
        }
        public void OnPointerEnter(PointerEventData _) => Set(true);
        public void OnPointerExit(PointerEventData _) => Set(false);
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.UI
{
    public sealed class OverflowNameTicker : MonoBehaviour
    {
        [Min(1)] public float pixelsPerSecond=24;
        [Min(0)] public float endpointPauseSeconds=1.2f;
        public bool reducedMotion;
        public TextMeshProUGUI nameText;
        public RectTransform viewport;
        float elapsed,lastWidth=-1,travel;
        public bool IsOverflowing=>travel>.5f;
        public static OverflowNameTicker Configure(TMP_Text original,string name,string code,bool reduced)
        {
            var ticker=original.GetComponent<OverflowNameTicker>();
            if(ticker==null){
                ticker=original.gameObject.AddComponent<OverflowNameTicker>();
                var clip=new GameObject("City name viewport",typeof(RectTransform),typeof(RectMask2D));
                ticker.viewport=(RectTransform)clip.transform;ticker.viewport.SetParent(original.transform,false);
                ticker.viewport.anchorMin=new Vector2(0,1);ticker.viewport.anchorMax=Vector2.one;ticker.viewport.pivot=new Vector2(.5f,1);ticker.viewport.sizeDelta=new Vector2(0,26);
                var child=new GameObject("Scrolling city name",typeof(RectTransform));
                child.transform.SetParent(clip.transform,false);
                ticker.nameText=child.AddComponent<TextMeshProUGUI>();ticker.nameText.font=original.font;ticker.nameText.fontSharedMaterial=original.fontSharedMaterial;ticker.nameText.fontSize=original.fontSize;ticker.nameText.color=original.color;ticker.nameText.raycastTarget=false;
                ticker.nameText.textWrappingMode=TextWrappingModes.NoWrap;ticker.nameText.alignment=TextAlignmentOptions.MidlineLeft;
                var r=ticker.nameText.rectTransform;r.anchorMin=r.anchorMax=new Vector2(0,.5f);r.pivot=new Vector2(0,.5f);
            }
            original.text=code;original.alignment=TextAlignmentOptions.Bottom;original.raycastTarget=false;
            ticker.nameText.text=name;ticker.reducedMotion=reduced;ticker.elapsed=0;ticker.lastWidth=-1;
            return ticker;
        }
        void OnEnable(){elapsed=0;lastWidth=-1;}
        void Update()
        {
            if(viewport==null||nameText==null)return;
            float width=viewport.rect.width;
            if(Mathf.Abs(lastWidth-width)>.1f){
                lastWidth=width;float preferred=nameText.GetPreferredValues(nameText.text).x;
                nameText.rectTransform.sizeDelta=new Vector2(Mathf.Max(width,preferred),viewport.rect.height);
                travel=Mathf.Max(0,preferred-width);elapsed=0;
            }
            float x=0;
            if(IsOverflowing&&!reducedMotion){
                elapsed+=Time.unscaledDeltaTime;
                float duration=travel/Mathf.Max(1,pixelsPerSecond),pause=Mathf.Max(0,endpointPauseSeconds);
                float phase=Mathf.Repeat(elapsed,2*(duration+pause));
                if(phase<pause)x=0;
                else if(phase<pause+duration)x=-(phase-pause)*pixelsPerSecond;
                else if(phase<2*pause+duration)x=-travel;
                else x=-travel+(phase-2*pause-duration)*pixelsPerSecond;
            }
            else if(!IsOverflowing){nameText.alignment=TextAlignmentOptions.Center;}
            nameText.rectTransform.anchoredPosition=new Vector2(Mathf.Clamp(x,-travel,0),0);
        }
    }
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AirplaneMode.UI
{
    /// <summary>Converts dynamically generated labels; only authored UI/model roots are scanned.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class IconParkUi : MonoBehaviour
    {
        public Transform[] roots = System.Array.Empty<Transform>();
        readonly List<TMP_Text> labels = new();
        readonly Dictionary<TMP_Text,string> seen = new();
        float discoverAt;
        public void RefreshAll()
        {
            labels.Clear();seen.Clear();
            foreach (var root in roots)
            {
                if(root == null) continue;
                labels.AddRange(root.GetComponentsInChildren<TMP_Text>(true));
                foreach (var label in root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                    if (label != null && label.GetComponent<IconParkLabel>() == null && IconParkImages.TrySymbol(label.text,out var icon))
                        IconParkLabel.Bind(label,icon);
            }
            RefreshLabels();
        }
        void LateUpdate()
        {
            if(Time.unscaledTime >= discoverAt){discoverAt=Time.unscaledTime+1;RefreshAll();}
            else RefreshLabels();
        }
        void RefreshLabels()
        {
            foreach(var label in labels)
            {
                if(label == null || label.GetComponent<IconParkLabel>() != null) continue;
                string text=label.text;
                if(seen.TryGetValue(label,out var previous) && previous==text) continue;
                if(IconParkImages.TrySymbol(text,out var icon)) IconParkLabel.Bind(label,icon);
                else
                {
                    string replacement=IconParkImages.Inline(text);
                    if(label.richText && (replacement!=text || replacement.Contains("<sprite name=")))
                    {
                        label.spriteAsset=IconParkImages.Atlas;
                        if (!label.TryGetComponent<IconDiffuseGradient>(out _))
                            label.gameObject.AddComponent<IconDiffuseGradient>();
                        label.text=replacement;
                    }
                }
                seen[label]=label.text;
            }
        }
    }
}

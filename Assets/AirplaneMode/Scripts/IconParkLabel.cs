using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.UI
{
    /// <summary>Keep existing label references and layout; display standalone icons with a PNG Image.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(10001)]
    public sealed class IconParkLabel : MonoBehaviour
    {
        public TMP_Text tmp;
        public UnityEngine.UI.Text legacy;
        public UnityEngine.UI.Image image;
        public string iconName;
        public bool iconVisible = true;
        string lastName;
        void LateUpdate() => Refresh();
        public void Refresh()
        {
            string text = tmp != null ? tmp.text : legacy != null ? legacy.text : "";
            if (!string.IsNullOrWhiteSpace(text) && IconParkImages.TrySymbol(text, out var name))
            {
                iconName = name;
                if (tmp != null) tmp.text = "";
                if (legacy != null) legacy.text = "";
            }
            if (image == null) return;
            iconName = IconParkImages.CanonicalName(iconName);
            if (lastName != iconName || image.sprite == null)
            {
                image.sprite = IconParkImages.Sprite(iconName);
                lastName = iconName;
            }
            image.color = tmp != null ? tmp.color : legacy != null ? legacy.color : Color.white;
            image.enabled = iconVisible && image.sprite != null;
            if (tmp != null) tmp.enabled = false;
            if (legacy != null) legacy.enabled = false;
        }
        public static IconParkLabel Bind(Graphic label, string name)
        {
            var binding = label.GetComponent<IconParkLabel>();
            if (binding == null)
            {
                binding = label.gameObject.AddComponent<IconParkLabel>();
                binding.tmp = label as TMP_Text;
                binding.legacy = label as UnityEngine.UI.Text;
                binding.iconVisible = label.enabled;
                var go = new GameObject("IconImage", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(label.transform, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
                rect.sizeDelta = Vector2.one * IconParkImages.Size;
                binding.image = go.GetComponent<UnityEngine.UI.Image>();
                binding.image.preserveAspect = true;
                go.AddComponent<IconDiffuseGradient>();
                binding.image.raycastTarget = false;
                var layout = go.AddComponent<LayoutElement>();layout.ignoreLayout = true;
            }
            binding.iconName = name;
            binding.Refresh();
            return binding;
        }
    }
}

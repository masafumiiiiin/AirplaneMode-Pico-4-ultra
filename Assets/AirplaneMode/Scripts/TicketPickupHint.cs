using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Tickets
{
    sealed class TicketPickupHint
    {
        const float MetresPerCanvasUnit = .0005f;
        readonly float heightAboveTicket;
        readonly RectTransform panel;
        readonly TextMeshProUGUI label;

        public TicketPickupHint(Transform owner, TMP_FontAsset font, Canvas prefab, float height)
        {
            heightAboveTicket = height;
            if (prefab != null && prefab.GetComponentInChildren<TextMeshProUGUI>(true) != null)
            {
                var instance = Object.Instantiate(prefab, owner, false);
                panel = (RectTransform)instance.transform;
                label = instance.GetComponentInChildren<TextMeshProUGUI>(true);
                SetWorldScale(owner, panel.localScale);
                instance.gameObject.SetActive(false);
                return;
            }

            var root = new GameObject("TicketPickupHint", typeof(RectTransform), typeof(Canvas));
            panel = (RectTransform)root.transform;
            panel.SetParent(owner, false);
            panel.sizeDelta = new Vector2(360, 66);
            SetWorldScale(owner, Vector3.one * MetresPerCanvasUnit);
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.layer = owner.gameObject.layer;

            Image border = Child<Image>("Border");
            border.color = new Color(.26f, .53f, .64f, .94f);
            border.raycastTarget = false;
            Image background = Child<Image>("Background", 2);
            background.color = new Color(.045f, .10f, .15f, .96f);
            background.raycastTarget = false;

            label = Child<TextMeshProUGUI>("Action", 9);
            if (font != null) label.font = font;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 24;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16;
            label.fontSizeMax = 24;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color(.94f, .98f, 1);
            label.raycastTarget = false;
            label.richText = false;
            root.SetActive(false);
        }

        void SetWorldScale(Transform owner, Vector3 scale)
        {
            var parentScale = owner.lossyScale;
            panel.localScale = new Vector3(
                scale.x / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                scale.y / Mathf.Max(.001f, Mathf.Abs(parentScale.y)),
                scale.z / Mathf.Max(.001f, Mathf.Abs(parentScale.z)));
        }

        T Child<T>(string name, float inset = 0) where T : Graphic
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            node.layer = panel.gameObject.layer;
            var rect = (RectTransform)node.transform;
            rect.SetParent(panel, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return node.GetComponent<T>();
        }

        public void Show(Vector3 ticketPosition, Camera camera, bool grabbed, bool chinese)
        {
            Vector3 position = ticketPosition + Vector3.up * heightAboveTicket;
            Vector3 toward = position - camera.transform.position;
            if (toward.sqrMagnitude < .00001f) toward = camera.transform.forward;
            panel.SetPositionAndRotation(position, Quaternion.LookRotation(toward, Vector3.up));
            string text = AirplaneMode.PassportV4.UiTranslationTable.Text("Scene",
                grabbed ? "Tear off the stub to start focus" : "Pick up your boarding pass", chinese);
            if (label.text != text) label.text = text;
            if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null && panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
        }
    }
}

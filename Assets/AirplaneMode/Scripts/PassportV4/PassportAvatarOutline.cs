using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AirplaneMode.PassportV4
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PassportAvatarOutline : MaskableGraphic, IPointerEnterHandler, IPointerExitHandler
    {
        const int Segments = 64;
        static readonly Color HoverColor = new(.76f, .91f, 1f);
        static readonly Color SelectedColor = new(1f, .82f, .53f);
        bool hovered;
        bool selected;

        public void SetSelected(bool value)
        {
            if (selected == value) return;
            selected = value;
            SetVerticesDirty();
        }

        public void OnPointerEnter(PointerEventData _) => SetHovered(true);
        public void OnPointerExit(PointerEventData _) => SetHovered(false);

        protected override void OnDisable()
        {
            hovered = false;
            base.OnDisable();
        }

        void SetHovered(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            float outer = radius + 2f;
            float inner = Mathf.Max(0f, radius - 1f);
            Color tint = selected ? SelectedColor : hovered ? HoverColor : Color.clear;
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * (2f * Mathf.PI / Segments);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(rect.center + direction * inner, tint, Vector2.zero);
                mesh.AddVert(rect.center + direction * outer, tint, Vector2.zero);
                if (i == 0) continue;
                int index = i * 2;
                mesh.AddTriangle(index - 2, index, index + 1);
                mesh.AddTriangle(index - 2, index + 1, index - 1);
            }
        }
    }
}

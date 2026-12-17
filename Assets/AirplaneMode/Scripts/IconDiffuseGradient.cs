
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.UI
{
    [AddComponentMenu("UI/Effects/Icon Diffuse Gradient")]
    [DisallowMultipleComponent]
    public sealed class IconDiffuseGradient : BaseMeshEffect
    {
        public enum Direction { BottomToTop, LeftToRight, TopToBottom, RightToLeft }

        [Serializable]
        public struct Colors
        {
            public Color start;
            public Color end;
            public Direction direction;
        }

        [SerializeField] Colors gradient = new() { start = Color.white, end = Color.white };
        [Tooltip("Optional overrides for inline TMP sprites, in reading order.")]
        [SerializeField] Colors[] inlineOverrides = Array.Empty<Colors>();

        TMP_Text label;

        protected override void OnEnable()
        {
            base.OnEnable();
            label = GetComponent<TMP_Text>();
            if (label != null) label.OnPreRenderText += TintInlineSprites;
            RefreshIcon();
        }

        protected override void OnDisable()
        {
            if (label != null) label.OnPreRenderText -= TintInlineSprites;
            base.OnDisable();
            RefreshIcon();
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            RefreshIcon();
        }
#endif

        void RefreshIcon()
        {
            if (graphic is TMP_Text text) text.havePropertiesChanged = true;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || label != null || vertices.currentVertCount == 0) return;
            var vertex = default(UIVertex);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                min = Vector2.Min(min, vertex.position);
                max = Vector2.Max(max, vertex.position);
            }
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.color = Tint(vertex.color, vertex.position, min, max, gradient);
                vertices.SetUIVertex(vertex, i);
            }
        }

        void TintInlineSprites(TMP_TextInfo info)
        {
            int spriteIndex = 0;
            for (int i = 0; i < info.characterCount; i++)
            {
                var character = info.characterInfo[i];
                if (character.elementType != TMP_TextElementType.Sprite) continue;
                var colors = spriteIndex < inlineOverrides.Length ? inlineOverrides[spriteIndex] : gradient;
                spriteIndex++;
                if (!character.isVisible) continue;
                var mesh = info.meshInfo[character.materialReferenceIndex];
                int start = character.vertexIndex;
                var min = (Vector2)mesh.vertices[start];
                var max = (Vector2)mesh.vertices[start + 2];
                for (int v = start; v < start + 4; v++)
                    mesh.colors32[v] = Tint(mesh.colors32[v], mesh.vertices[v], min, max, colors);
            }
        }

        static Color32 Tint(Color color, Vector2 point, Vector2 min, Vector2 max, Colors gradient)
        {
            float x = Mathf.InverseLerp(min.x, max.x, point.x);
            float y = Mathf.InverseLerp(min.y, max.y, point.y);
            float amount = gradient.direction switch
            {
                Direction.LeftToRight => x,
                Direction.TopToBottom => 1 - y,
                Direction.RightToLeft => 1 - x,
                _ => y
            };
            return color * Color.Lerp(gradient.start, gradient.end, amount);
        }
    }
}


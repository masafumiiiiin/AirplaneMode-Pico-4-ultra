using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.UI
{
    /// <summary>Local UI icons with compatibility for names serialized before the library change.</summary>
    public static class IconParkImages
    {
        public const float Size = 24f;
        public const string ResourceFolder = "UiIcons/IconWhite/";
        static readonly Regex spriteTags = new(@"(?<sized><size=24>)?<sprite name=""(?<name>[^""]+)"">(?(sized)</size>)");
        static readonly Dictionary<string, string> aliases = new()
        {
            ["cube"] = "windows", ["pause"] = "stop",
            ["arrow-down"] = "down", ["down-small"] = "down",
            ["arrow-up"] = "up", ["up-small"] = "up",
            ["arrow-left"] = "left", ["left-small"] = "left",
            ["arrow-right"] = "right", ["right-small"] = "right",
            ["delete-key"] = "delete", ["close-small"] = "close",
            ["music-one"] = "music", ["hourglass-full"] = "hourglass",
            ["all-application"] = "application", ["chart-line"] = "chart",
            ["setting-config"] = "setting"
        };

        public static string CanonicalName(string name) =>
            name != null && aliases.TryGetValue(name, out var mapped) ? mapped : name;

        static readonly Dictionary<string, Texture2D> textures = new();
        static readonly Dictionary<string, Sprite> sprites = new();
        static TMP_SpriteAsset atlas;
        static readonly Dictionary<string, string> symbols = new()
        {
            ["‹"]="left-small",["›"]="right-small",["←"]="left-small",["→"]="arrow-right",
            ["↓"]="arrow-down",["▲"]="up-small",["▼"]="down-small",["⌫"]="delete-key",
            ["×"]="close-small",["✕"]="close-small",["✖"]="close-small",
            ["▶"]="play",["Ⅱ"]="pause",["⏸"]="pause",["☕"]="tea",["♫"]="music-one",
            ["✈"]="airplane",["◉"]="local",["◎"]="aiming",["◷"]="time",["⌛"]="hourglass-full",
            ["▣"]="all-application",["◈"]="cube",["✚"]="plus",["+"]="plus",["−"]="minus",
            ["✓"]="check",["✔"]="check",["◇"]="cube",["↻"]="refresh"
        };
        public static Texture2D Texture(string name)
        {
            name = CanonicalName(name);
            if (string.IsNullOrEmpty(name)) return null;
            if (!textures.TryGetValue(name, out var texture))
                textures[name] = texture = Resources.Load<Texture2D>(ResourceFolder + name);
            return texture;
        }
        public static Sprite Sprite(string name)
        {
            name = CanonicalName(name);
            if (string.IsNullOrEmpty(name)) return null;
            if (!sprites.TryGetValue(name, out var sprite))
            {
                var imported = Resources.LoadAll<Sprite>(ResourceFolder + name);
                sprites[name] = sprite = imported.Length == 1 ? imported[0] : null;
            }
            return sprite;
        }
        public static bool TrySymbol(string text, out string name)
        {
            if (!symbols.TryGetValue((text ?? "").Replace("\uFE0F", "").Trim(), out name)) return false;
            name = CanonicalName(name);
            return true;
        }

        static string InlineTag(string name) => "<size=24><sprite name=\"" + name + "\"></size>";
        public static string Inline(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            text = spriteTags.Replace(text, match =>
            {
                string name = CanonicalName(match.Groups["name"].Value);
                return Texture(name) != null ? InlineTag(name) : match.Value;
            });
            foreach (var pair in symbols)
            {
                // Plus/minus signs embedded in numbers are arithmetic text, not UI icons.
                if (pair.Key == "+" || pair.Key == "−") continue;
                text = text.Replace(pair.Key, InlineTag(CanonicalName(pair.Value)));
            }
            return text.Replace("\uFE0F", "");
        }
        public static TMP_SpriteAsset Atlas => atlas != null ? atlas :
            atlas = Resources.Load<TMP_SpriteAsset>("UiIcons/UiIconAtlas");
        public static bool Populate(VertexHelper vh, Rect rect, Color color, string name)
        {
            if (Texture(name) == null) return false;
            vh.Clear();
            float side = Size;
            Vector2 a = rect.center - Vector2.one * side * .5f;
            Vector2 b = rect.center + Vector2.one * side * .5f;
            vh.AddVert(new Vector3(a.x,a.y),color,new Vector2(0,0));
            vh.AddVert(new Vector3(a.x,b.y),color,new Vector2(0,1));
            vh.AddVert(new Vector3(b.x,b.y),color,new Vector2(1,1));
            vh.AddVert(new Vector3(b.x,a.y),color,new Vector2(1,0));
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
            return true;
        }
    }
}

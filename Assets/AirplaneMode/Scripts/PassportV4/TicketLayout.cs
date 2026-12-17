using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AirplaneMode.PassportV4
{
    public enum TicketEdition { Earth, Flight, Passport, Window }

    [Serializable]
    public sealed class TicketEditionArt
    {
        [InspectorName("Alpha Mask")] public Texture2D mask;
        public TicketMaskChannel channel;
        [InspectorName("Normal Map")] public Texture2D normal;
        [Range(0, 3)] public float normalStrength = 1;
        [ColorUsage(false)] public Color color = new(.20f, .33f, .42f);
        [Range(0, 1)] public float opacity;
        public bool HasOverlay => mask != null && (opacity > 0 || (normal != null && normalStrength > 0));
    }

    public enum TicketMaskChannel { Red, Alpha }
    public enum TicketMaskSides
    {
        [InspectorName("正反两面")] Both = 0,
        [InspectorName("仅正面")] Front = 1,
        [InspectorName("仅背面")] Back = 2
    }

    [Serializable]
    public sealed class TicketMaskLayer
    {
        public string name = "Overlay";
        public bool visible = true;
        public Texture2D mask;
        public Color color = Color.white;
        public TicketMaskChannel channel;
        public TicketMaskSides sides;

        public bool ShowsOn(bool back) => visible && mask != null && color.a > 0 &&
            (sides == TicketMaskSides.Both || (back ? sides == TicketMaskSides.Back : sides == TicketMaskSides.Front));
    }

    [Serializable]
    public sealed class TicketContinentColors
    {
        public Color asia = new(.79f, .20f, .24f);
        public Color europe = new(.14f, .41f, .77f);
        public Color africa = new(.96f, .72f, .20f);
        public Color northAmerica = new(.22f, .62f, .45f);
        public Color southAmerica = new(.89f, .47f, .22f);
        public Color oceania = new(.47f, .35f, .72f);
        public Color other = new(.44f, .55f, .63f);

        public Color For(string region) => region switch
        {
            "Asia" => asia,
            "Europe" => europe,
            "Africa" => africa,
            "North America" => northAmerica,
            "South America" => southAmerica,
            "Oceania" => oceania,
            _ => other
        };
    }

    public enum TicketRegion { FrontMain, FrontStub, BackMain, BackStub }

    [Serializable]
    public sealed class TicketTextField
    {
        public string name = "Text";
        public bool visible = true;
        [TextArea] public string text = "New text";
        [TextArea] public string chinese;
        public Rect bounds = new(24, 24, 250, 48);
        [Min(1)] public float fontSize = 30;
        public bool bold;
        public bool useThemeInk = true;
        public Color color = Color.white;
        public TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft;
    }

    public sealed class TicketLayout : ScriptableObject
    {
        public const string ResourcePath = "TicketLayout";
        public const int Width = 1000;
        public const int Height = 436;
        public const int MainCouponWidth = 700;
        public const float MainCouponUvWidth = (float)MainCouponWidth / Width;
        public Color paperColor = Color.white;
        public Texture2D paperGrain;
        [Range(0, 1)] public float paperGrainOpacity = .18f;
        public TicketEditionArt earthArt = new();
        public TicketEditionArt flightArt = new();
        public TicketEditionArt passportArt = new();
        public TicketEditionArt windowArt = new();

        public TicketEditionArt EditionArt(TicketEdition edition) => edition switch
        {
            TicketEdition.Earth => earthArt,
            TicketEdition.Flight => flightArt,
            TicketEdition.Passport => passportArt,
            _ => windowArt
        };

        public static TicketEdition EditionFor(PassportTicketRecord ticket)
        {
            string id = string.IsNullOrEmpty(ticket.journeyId) ? ticket.ticketId : ticket.journeyId;
            // Both the printed pass and collection record use the same random journey ID.
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in id ?? "") hash = (hash ^ c) * 16777619;
                return (TicketEdition)((hash ^ (hash >> 16)) & 3u);
            }
        }

        public static string EditionTitle(TicketEdition edition) => edition.ToString().ToUpperInvariant() + " EDITION";

        public Texture2D regionColorMask;
        public TicketMaskChannel regionMaskChannel;
        public TicketContinentColors continentColors = new();
        public List<TicketMaskLayer> maskLayers = new();
        public Texture2D ticketAlphaMask;
        public TicketMaskChannel ticketAlphaChannel;
        [Range(1, 436)] public float backReliefHeight = 300;
        [Range(0, 3)] public float backReliefStrength = 1;

        public Texture2D backOverlayNormal;
        public Texture2D backOverlayAlpha;
        public TicketMaskChannel backOverlayAlphaChannel;
        [Range(0, 3)] public float backOverlayStrength = 1;
        public bool HasBackOverlay => backOverlayNormal != null && backOverlayAlpha != null && backOverlayStrength > 0;

        public void BindBackRelief(Material material, Texture2D normal, Texture2D cityAlpha = null)
        {
            material.SetTexture("_BackOverlayNormal", backOverlayNormal);
            material.SetTexture("_BackOverlayAlpha", backOverlayAlpha);
            material.SetFloat("_BackOverlayUsesAlpha", (float)backOverlayAlphaChannel);
            material.SetFloat("_BackOverlayStrength", HasBackOverlay ? Mathf.Clamp(backOverlayStrength, 0, 3) : 0);
            material.SetTexture("_BackReliefNormal", normal);
            material.SetTexture("_BackReliefAlpha", cityAlpha != null ? cityAlpha : Texture2D.whiteTexture);
            material.SetFloat("_BackReliefStrength", normal != null ? Mathf.Clamp(backReliefStrength, 0, 3) : 0);
            float height = Mathf.Clamp(backReliefHeight, 1, 436);
            float heightUv = height / 436f;
            float widthUv = normal != null ? (float)normal.width / normal.height * height / 1000f : 1;
            material.SetVector("_BackReliefRect", new Vector4(1 - widthUv, (1 - heightUv) * .5f, widthUv, heightUv));
        }
        public void BindTicketAlpha(Material material)
        {
            material.SetTexture("_TicketAlphaMask", ticketAlphaMask != null ? ticketAlphaMask : Texture2D.whiteTexture);
            material.SetFloat("_TicketAlphaUsesAlpha", (float)ticketAlphaChannel);
        }

        public List<TicketTextField> frontMain = new();
        public List<TicketTextField> frontStub = new();
        public List<TicketTextField> backMain = new();
        public List<TicketTextField> backStub = new();

        public static bool IsBack(TicketRegion region) => region >= TicketRegion.BackMain;
        public static Rect Area(TicketRegion region) => region switch
        {
            TicketRegion.FrontMain => new Rect(0, 0, 700, 436),
            TicketRegion.FrontStub => new Rect(700, 0, 300, 436),
            TicketRegion.BackMain => new Rect(300, 0, 700, 436),
            _ => new Rect(0, 0, 300, 436)
        };

        public List<TicketTextField> Fields(TicketRegion region) => region switch
        {
            TicketRegion.FrontMain => frontMain,
            TicketRegion.FrontStub => frontStub,
            TicketRegion.BackMain => backMain,
            _ => backStub
        };

        public static TicketLayout CreateDefault()
        {
            var layout = CreateInstance<TicketLayout>();
            layout.frontMain.Add(Field("Brand", "AIRPLANE MODE", "", 24, 380, 650, 42, 31));
            layout.frontMain.Add(Field("Title", "BOARDING PASS", "登机牌", 24, 320, 650, 48, 32));
            AddPassengerFields(layout.frontMain, 24, 154, 674, 294, 44, 36, 22, 37);
            layout.frontMain.Add(Field("Edition", "{theme}", "", 24, 130, 650, 52, 30));
            layout.frontMain.Add(Field("Date", "{date}", "", 24, 35, 232, 48, 26));
            layout.frontMain.Add(Field("Focus", "{focus}", "", 258, 35, 180, 48, 26));
            layout.frontStub.Add(Field("Brand", "AIRPLANE MODE", "", 20, 380, 260, 42, 24));
            layout.frontStub.Add(Field("Title", "BOARDING STUB", "登机副联", 20, 313, 260, 48, 26));
            AddPassengerFields(layout.frontStub, 20, 108, 280, 270, 48, 39, 15, 27);
            layout.frontStub.Add(Field("Focus", "{focus}", "", 20, 54, 260, 56, 31));
            layout.backMain.Add(Field("Destination", "{destination}", "", 36, 290, 620, 96, 78));
            layout.backMain.Add(Field("Edition", "{theme}", "", 36, 225, 620, 48, 28));
            layout.backMain.Add(Field("Date", "{date}", "", 36, 42, 620, 44, 24));
            return layout;
        }

        static void AddPassengerFields(List<TicketTextField> fields, float x, float valueX, float right,
            float y, float spacing, float height, float labelSize, float valueSize)
        {
            fields.Add(Field("Passenger label", "Passenger:", "", x, y, valueX - x - 6, height, labelSize));
            fields.Add(Field("Passenger name", "{passenger}", "", valueX, y, right - valueX, height, valueSize));
            fields.Add(Field("From label", "From:", "", x, y - spacing, valueX - x - 6, height, labelSize));
            fields.Add(Field("Origin", "{origin}", "", valueX, y - spacing, right - valueX, height, valueSize));
            fields.Add(Field("To label", "To:", "", x, y - spacing * 2, valueX - x - 6, height, labelSize));
            fields.Add(Field("Destination", "{destination}", "", valueX, y - spacing * 2, right - valueX, height, valueSize));
        }

        static TicketTextField Field(string name, string text, string chinese, float x, float y,
            float width, float height, float size) => new()
        {
            name = name, text = text, chinese = chinese, bounds = new Rect(x, y, width, height), fontSize = size,
            bold = text is "{origin}" or "{destination}" or "{passenger}" or "{focus}"
        };
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using AirplaneMode.Archive;
using AirplaneMode.Flights;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.PassportV4 {
 [Serializable] public sealed class PassportTicketTheme {public string id="classic",title="CLASSIC EDITION",countryCode="";public Color paper=new(.84f,.89f,.91f),ink=new(.20f,.33f,.42f);public Texture artwork;}
 [Serializable] public sealed class PassportCityArtwork {public string cityLabel;public string[] destinationAirportIds=Array.Empty<string>();public Texture artwork;}
 public sealed class PassportTicketTextureFactory:MonoBehaviour {
  internal bool Chinese { get; set; }
  public TMP_FontAsset font;public Vector2Int resolution=new(1000,436);public int cacheCapacity=12;
  public PassportTicketTheme[] themes={new(){id="classic"},new(){id="sakura",title="SAKURA EDITION",countryCode="JP",paper=new(.9f,.81f,.84f),ink=new(.45f,.3f,.35f)},new(){id="heritage",title="HERITAGE EDITION",countryCode="GB"},new(){id="riviera",title="RIVIERA EDITION",countryCode="FR",paper=new(.9f,.85f,.72f),ink=new(.45f,.32f,.2f)},new(){id="pacific",title="PACIFIC EDITION",countryCode="AU",paper=new(.77f,.88f,.85f),ink=new(.20f,.42f,.42f)}};
  [Header("City ticket artwork / 城市机票插画（目的地IATA）")]
  public PassportCityArtwork[] cityArtwork=Array.Empty<PassportCityArtwork>();
  public Vector2 artworkPosition=new(380,155),artworkSize=new(250,130);
  [Range(0,1)] public float artworkOpacity=.3f;
  public Texture ArtworkFor(PassportTicketRecord ticket,PassportTicketTheme theme){var city=Array.Find(cityArtwork,c=>c!=null&&c.artwork!=null&&Array.Exists(c.destinationAirportIds??Array.Empty<string>(),a=>string.Equals(a?.Trim(),ticket.destination,StringComparison.OrdinalIgnoreCase)));return city?.artwork??theme.artwork;}
  readonly HashSet<RenderTexture> externalPins=new();
  public void PinExternal(RenderTexture texture){if(texture!=null)externalPins.Add(texture);}
  public void UnpinExternal(RenderTexture texture){if(texture!=null)externalPins.Remove(texture);}
  readonly Dictionary<string,RenderTexture> cache=new();readonly Queue<string> order=new();public int CachedCount=>cache.Count;
  public PassportTicketTheme Theme(string id)=>Array.Find(themes,t=>t.id==id)??(themes.Length>0?themes[0]:new PassportTicketTheme());
  public string ThemeFor(string country)=>(Array.Find(themes,t=>!string.IsNullOrEmpty(t.countryCode)&&t.countryCode==country)??Theme("classic")).id;
  readonly Dictionary<RenderTexture, RenderTexture> backs = new();
  TicketLayout loadedLayout;
  FlightSelectionPanelController selection;
  RouteCatalogData bundledCatalog;
  RouteCatalogData directorySource;
  PassportAirportDirectory ticketDirectory;
  Material regionRed;
  Material regionAlpha;
  Material editionRelief;

  PassportAirportDirectory AirportDirectory()
  {
   if (selection == null) selection = FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include);
   var routeCatalog = selection?.Catalog;
   if ((routeCatalog?.airports?.Length ?? 0) == 0 && selection?.dataSettings?.routeCatalog != null)
   {
    if ((bundledCatalog?.airports?.Length ?? 0) == 0)
        bundledCatalog = JsonUtility.FromJson<RouteCatalogData>(selection.dataSettings.routeCatalog.text);
    routeCatalog = bundledCatalog;
   }
   if ((routeCatalog?.airports?.Length ?? 0) == 0) return null;
   if (ticketDirectory == null || directorySource != routeCatalog)
   {
    ticketDirectory = new PassportAirportDirectory(routeCatalog);
    directorySource = routeCatalog;
   }
   return ticketDirectory;
  }

  public string DestinationRegion(string airportCode)
  {
   var directory = AirportDirectory();
   return directory?.Region(directory.Airport(airportCode?.Trim().ToUpperInvariant())) ?? "";
  }

  string TicketCityName(string airportCode)
  {
   var directory = AirportDirectory();
   return directory?.City(directory.Airport(airportCode?.Trim().ToUpperInvariant()))?.name
          ?? (string.IsNullOrWhiteSpace(airportCode) ? "—" : airportCode);
  }

  PassportProfileController passportProfile;
  public string PassengerName(PassportTicketRecord record = null)
  {
   if (!string.IsNullOrWhiteSpace(record?.passengerName)) return record.passengerName;
   if (passportProfile == null)
    passportProfile = FindAnyObjectByType<PassportProfileController>(FindObjectsInactive.Include);
   if (Application.isPlaying && passportProfile != null && !passportProfile.Ready)
    passportProfile.EnsureLoaded();
   return passportProfile?.Store?.Data?.displayName ?? (Chinese ? "旅客" : "Traveler");
  }

  static readonly Regex TicketTokens = new(@"\{(?:origin|destination|originCode|destinationCode|passenger|date|focus|id|theme)\}");

  Material RegionCoat(TicketMaskChannel channel)
  {
   bool alpha = channel == TicketMaskChannel.Alpha;
   var cached = alpha ? regionAlpha : regionRed;
   if (cached != null) return cached;
   var template = Resources.Load<Material>("TicketRegionCoat");
   if (template == null) return null;
   cached = new Material(template) {name = "Ticket Region Coat (Runtime)"};
   cached.SetFloat("_MaskUsesAlpha", alpha ? 1 : 0);
   if (alpha) regionAlpha = cached;
   else regionRed = cached;
   return cached;
  }
  ArrivalCityArtworkCatalog arrivalArtwork;
  public ArrivalCityArtworkCatalog ArrivalArtwork => arrivalArtwork != null
      ? arrivalArtwork : arrivalArtwork = ArrivalCityArtworkCatalog.Load();
  public TicketLayout Layout => loadedLayout != null ? loadedLayout : loadedLayout = Resources.Load<TicketLayout>(TicketLayout.ResourcePath);

  public RenderTexture Get(PassportTicketRecord ticket)
  {
   var theme = Theme(ticket.themeId);
   var art = ArtworkFor(ticket, theme);
   string artKey = art == null ? "none" : art.GetEntityId().ToString();
   string key = ticket.ticketId+"|"+ticket.origin+"|"+ticket.destination+"|"+ticket.focusSeconds+"|"+ticket.issuedAtUtc+"|"+ticket.themeId+"|"+Chinese+"|"+resolution+"|"+artKey+"|"+artworkPosition+"|"+artworkSize+"|"+artworkOpacity;
   key += "|" + TicketLayout.EditionFor(ticket) + "|" + PassengerName(ticket) + "|" + TicketCityName(ticket.origin) + "|" + TicketCityName(ticket.destination);
   var layout = Layout;
   if (layout != null)
      key += "|" + layout.paperColor.ToString("F5") + "|" + layout.paperGrain?.GetEntityId().ToString() +
             "|" + layout.paperGrainOpacity.ToString("R");
   var editionArt = layout?.EditionArt(TicketLayout.EditionFor(ticket));
   if (editionArt?.HasOverlay == true)
      key += "|" + editionArt.mask.GetEntityId() + "|" + editionArt.normal?.GetEntityId().ToString() +
             "|" + editionArt.channel + "|" + editionArt.normalStrength.ToString("R") +
             "|" + editionArt.color.ToString("F5") + "|" + editionArt.opacity.ToString("R");
   if (layout != null)
      key += "|" + layout.regionColorMask?.GetEntityId().ToString() + "|" + layout.regionMaskChannel + "|" +
             layout.continentColors.For(DestinationRegion(ticket.destination)).ToString("F5");
   if (layout?.maskLayers?.Count > 0)
   {
    var layers = new StringBuilder(key);
    foreach (var layer in layout.maskLayers)
    {
     if (layer == null || (!layer.ShowsOn(false) && !layer.ShowsOn(true))) continue;
     layers.Append('|').Append(layer.mask.GetEntityId().ToString()).Append('|').Append((int)layer.sides)
         .Append('|').Append((int)layer.channel).Append('|').Append(layer.color.ToString("F5"));
    }
    key = layers.ToString();
   }
   if (cache.TryGetValue(key, out var cached)) return cached;
   var texture = Render(ticket, theme, art, layout, false);
   cache.Add(key, texture);
   order.Enqueue(key);
   return texture;
  }

  public void BindFaces(Material material, PassportTicketRecord record, string destinationCity = null)
  {
   var front = Get(record);
   material.SetTexture("_BaseMap", front);
   if (Layout == null || !material.HasProperty("_BackMap")) return;
   if (!backs.TryGetValue(front, out var back))
   {
    var theme = Theme(record.themeId);
    back = Render(record, theme, ArtworkFor(record, theme), Layout, true);
    backs.Add(front, back);
   }
   material.SetTexture("_BackMap", back);
   material.SetFloat("_HasBackMap", 1);
   var cityArt = ArrivalArtwork?.Find(destinationCity, record.destination);
   Layout.BindBackRelief(material, cityArt?.normal, cityArt?.alpha);
   Layout.BindTicketAlpha(material);
  }

  public void Trim(HashSet<RenderTexture> pinned)
  {
   int attempts = order.Count;
   while (cache.Count > Mathf.Max(1, cacheCapacity) && attempts-- > 0)
   {
    string key = order.Dequeue();
    var front = cache[key];
    if (pinned.Contains(front) || externalPins.Contains(front)) { order.Enqueue(key); continue; }
    ReleaseTicket(front);
    cache.Remove(key);
   }
  }

  public void Clear()
  {
   foreach (var front in cache.Values) ReleaseTicket(front);
   cache.Clear();
   order.Clear();
   externalPins.Clear();
  }

  void ReleaseTicket(RenderTexture front)
  {
   if (backs.Remove(front, out var back)) Release(back);
   Release(front);
  }

  public static void Release(RenderTexture texture)
  {
   if (texture == null) return;
   texture.Release();
   DisposeObject(texture);
  }

  static void DisposeObject(UnityEngine.Object obj)
  {
   if (Application.isPlaying) Destroy(obj);
   else DestroyImmediate(obj);
  }

  public RenderTexture RenderLayoutPreview(TicketLayout layout, PassportTicketRecord record, bool back, Scene scene, TicketEdition? edition = null)
  {
   var theme = Theme(record.themeId);
   return Render(record, theme, ArtworkFor(record, theme), layout, back, scene, edition);
  }

  void DrawTemplate(Transform canvas, TicketLayout layout, PassportTicketRecord record, PassportTicketTheme theme, Texture art, bool back, TicketEdition edition)
  {
   string destinationRegion = DestinationRegion(record.destination);
   Color regionColor = layout.continentColors.For(destinationRegion);
   bool colorBack = back;
   if (colorBack)
    Box(canvas, "BackRegionPaper", 0, 0, TicketLayout.Width, TicketLayout.Height, regionColor);
   if (art != null) DrawArtwork(canvas, art, artworkPosition + (back ? new Vector2(300, 0) : Vector2.zero), artworkSize, artworkOpacity);
   if (!back && layout.regionColorMask != null)
    DrawColorMask(canvas, "TicketRegionColor", layout.regionColorMask, regionColor, layout.regionMaskChannel);

   if (layout.maskLayers != null)
    foreach (var layer in layout.maskLayers)
     if (layer != null && layer.ShowsOn(back))
      DrawColorMask(canvas, layer.name, layer.mask, layer.color, layer.channel);
   if (layout.paperGrain != null && layout.paperGrainOpacity > 0)
    DrawArtwork(canvas, layout.paperGrain, Vector2.zero,
        new Vector2(TicketLayout.Width, TicketLayout.Height), layout.paperGrainOpacity).raycastTarget = false;

   Color ink = theme.ink;
   if (colorBack)
   {
    Color linear = regionColor.linear;
    float luminance = .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
    ink = luminance < .18f ? Color.white : new Color(.045f, .06f, .08f);
   }

   string date = TicketDate(record);
   string origin = TicketCityName(record.origin);
   string destination = TicketCityName(record.destination);
   string passenger = PassengerName(record);
   string focus = PassportHistoryReadModel.Duration(record.focusSeconds);
   if (Chinese) focus = PassportPageText.Detail(focus);
   foreach (TicketRegion region in Enum.GetValues(typeof(TicketRegion)))
   {
    if (TicketLayout.IsBack(region) != back) continue;
    Rect area = TicketLayout.Area(region);
    var group = new GameObject(region.ToString(), typeof(RectTransform), typeof(RectMask2D));
    group.transform.SetParent(canvas, false);
    var rect = (RectTransform)group.transform;
    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
    rect.anchoredPosition = area.position;
    rect.sizeDelta = area.size;
    foreach (var field in layout.Fields(region))
    {
     if (field == null || !field.visible) continue;
     var content = back ? layout.Fields(region == TicketRegion.BackMain ? TicketRegion.FrontMain : TicketRegion.FrontStub)
         .Find(front => front != null && front.name == field.name) ?? field : field;
     if (!content.visible) continue;
     string text = (Chinese && !string.IsNullOrEmpty(content.chinese) ? content.chinese : content.text) ?? "";
     text = TicketTokens.Replace(text, token => token.Value switch
     {
      "{origin}" => origin,
      "{destination}" => destination,
      "{originCode}" => record.origin ?? "—",
      "{destinationCode}" => record.destination ?? "—",
      "{passenger}" => passenger,
      "{date}" => date,
      "{focus}" => focus,
      "{id}" => record.ticketId ?? "—",
      "{theme}" => TicketLayout.EditionTitle(edition),
      _ => token.Value
     });
     var box = field.bounds;
     var label = Text(rect, field.name, text, box.x, box.y, box.width, box.height,
         Mathf.Max(1, field.fontSize), field.useThemeInk ? ink : field.color);
     label.alignment = field.alignment;
     label.fontStyle = field.bold ? FontStyles.Bold : FontStyles.Normal;
     label.enableAutoSizing = true;
     label.fontSizeMax = Mathf.Max(1, field.fontSize);
     label.fontSizeMin = Mathf.Max(1, field.fontSize * .5f);
     label.overflowMode = TextOverflowModes.Ellipsis;
    }
   }
  }

  void DrawColorMask(Transform canvas, string layerName, Texture2D mask, Color color, TicketMaskChannel channel)
  {
   var coat = RegionCoat(channel);
   if (coat == null) return;
   var area = new Rect(0, 0, TicketLayout.Width, TicketLayout.Height);
   var image = DrawArtwork(canvas, mask, area.position, area.size, 1);
   image.name = string.IsNullOrWhiteSpace(layerName) ? "TicketMaskLayer" : layerName;
   image.material = coat;
   image.color = color;
   image.raycastTarget = false;
  }

  static RawImage DrawArtwork(Transform parent, Texture texture, Vector2 position, Vector2 size, float opacity)
  {
   var go = new GameObject("TicketArtwork", typeof(RectTransform), typeof(RawImage));
   go.transform.SetParent(parent, false);
   var rect = (RectTransform)go.transform;
   rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
   rect.anchoredPosition = position;
   rect.sizeDelta = size;
   var image = go.GetComponent<RawImage>();
   image.texture = texture;
   image.color = new Color(1, 1, 1, opacity);
   return image;
  }

  string TicketDate(PassportTicketRecord ticket) =>
      DateTimeOffset.TryParse(ticket.issuedAtUtc, out var utc)
          ? utc.ToLocalTime().ToString(Chinese ? "yyyy年M月d日" : "dd MMM yyyy", Chinese ? PassportPageText.SimplifiedChinese : PassportPageText.English).ToUpperInvariant()
          : (Chinese ? "日期未记录" : "DATE NOT RECORDED");

  RenderTexture Render(PassportTicketRecord ticket, PassportTicketTheme theme, Texture art, TicketLayout layout, bool back, Scene scene = default, TicketEdition? edition = null){int width=Mathf.Clamp(resolution.x,256,4096),height=Mathf.Clamp(resolution.y,128,2048);var root=new GameObject("Ticket texture factory · isolated capture");if (scene.IsValid()) SceneManager.MoveGameObjectToScene(root, scene);root.transform.position=new Vector3(0,-10000,0);var cameraGo=new GameObject("Ticket capture camera");if (scene.IsValid()) SceneManager.MoveGameObjectToScene(cameraGo, scene);var camera=cameraGo.AddComponent<Camera>();if (scene.IsValid()) camera.scene=scene;camera.enabled=false;camera.stereoTargetEye=StereoTargetEyeMask.None;camera.orthographic=true;camera.orthographicSize=218;camera.aspect=1000f/436f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=layout!=null?layout.paperColor:theme.paper;camera.cullingMask=1<<30;camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.transform.position=root.transform.position+new Vector3(500,218,-10);var cv=new GameObject("Ticket canvas",typeof(RectTransform),typeof(Canvas));cv.transform.SetParent(root.transform,false);cv.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;((RectTransform)cv.transform).sizeDelta=new Vector2(1000,436);((RectTransform)cv.transform).pivot=Vector2.zero;
   Box(cv.transform,"Paper",0,0,1000,436,camera.backgroundColor);
   if (layout != null) DrawTemplate(cv.transform, layout, ticket, theme, art, back, edition ?? TicketLayout.EditionFor(ticket));
   else {
   if(art!=null){var a=new GameObject("Theme artwork",typeof(RectTransform),typeof(RawImage));a.transform.SetParent(cv.transform,false);var rect=(RectTransform)a.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero;rect.anchoredPosition=artworkPosition;rect.sizeDelta=artworkSize;a.GetComponent<RawImage>().texture=art;a.GetComponent<RawImage>().color=new Color(1,1,1,artworkOpacity);}
   Text(cv.transform,"Main brand","AIRPLANE MODE",24,380,650,42,31,theme.ink);
   Text(cv.transform,"Main title",Chinese?"登机牌":"BOARDING PASS",24,320,650,48,32,theme.ink);
   Text(cv.transform,"Origin",ticket.origin??"—",24,221,235,86,72,theme.ink);
   var icon=new GameObject("Plane",typeof(RectTransform),typeof(PassportGlyph));icon.transform.SetParent(cv.transform,false);var ir=(RectTransform)icon.transform;ir.anchorMin=ir.anchorMax=ir.pivot=Vector2.zero;ir.anchoredPosition=new Vector2(285,225);ir.sizeDelta=new Vector2(92,78);icon.GetComponent<PassportGlyph>().kind=PassportGlyphKind.Plane;icon.GetComponent<PassportGlyph>().color=theme.ink;
   Text(cv.transform,"Destination",ticket.destination??"—",398,221,270,86,72,theme.ink);
   Text(cv.transform,"Theme",TicketLayout.EditionTitle(edition ?? TicketLayout.EditionFor(ticket)),24,130,650,52,30,theme.ink);
   Box(cv.transform,"Main rule",24,100,650,2,theme.ink);
   string date=DateTimeOffset.TryParse(ticket.issuedAtUtc,out var utc)?utc.ToLocalTime().ToString(Chinese?"yyyy年M月d日":"dd MMM yyyy",Chinese?PassportPageText.SimplifiedChinese:PassportPageText.English).ToUpperInvariant():"DATE NOT RECORDED";
   Text(cv.transform,"Main date and focus",Chinese?PassportPageText.Detail(date+" · "+PassportHistoryReadModel.Duration(ticket.focusSeconds)):date+" · "+PassportHistoryReadModel.Duration(ticket.focusSeconds),24,35,650,48,26,theme.ink);
   Text(cv.transform,"Stub brand","AIRPLANE MODE",720,380,260,42,24,theme.ink);
   Text(cv.transform,"Stub title",Chinese?"登机副联":"BOARDING STUB",720,313,260,48,26,theme.ink);
   Text(cv.transform,"Stub origin",ticket.origin??"—",720,242,260,55,45,theme.ink);
   Text(cv.transform,"Stub destination",ticket.destination??"—",720,183,260,55,45,theme.ink);
   Box(cv.transform,"Stub rule",720,120,256,2,theme.ink);
   Text(cv.transform,"Stub focus",PassportHistoryReadModel.Duration(ticket.focusSeconds),720,54,260,56,31,theme.ink);
   }
   foreach(var tr in root.GetComponentsInChildren<Transform>())tr.gameObject.layer=30;cv.GetComponent<Canvas>().worldCamera=camera;Canvas.ForceUpdateCanvases();foreach(var text in root.GetComponentsInChildren<TMP_Text>())text.ForceMeshUpdate();var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name="Ticket "+ticket.ticketId};rt.wrapMode=TextureWrapMode.Clamp;rt.Create();var previous=RenderTexture.active;try{camera.targetTexture=rt;camera.Render();
    if (!back) ApplyEditionRelief(rt, layout?.EditionArt(edition ?? TicketLayout.EditionFor(ticket)));}finally{camera.targetTexture=null;RenderTexture.active=previous;DisposeObject(root);DisposeObject(cameraGo);}return rt;
  }
  void ApplyEditionRelief(RenderTexture ticket, TicketEditionArt art)
  {
   if (art?.HasOverlay != true) return;
   if (editionRelief == null)
   {
    var shader = Resources.Load<Shader>("TicketEditionRelief");
    if (shader == null || !shader.isSupported) return;
    editionRelief = new Material(shader);
   }
   editionRelief.SetTexture("_EditionMask", art.mask);
   editionRelief.SetTexture("_EditionNormal", art.normal);
   editionRelief.SetFloat("_EditionMaskUsesAlpha", (float)art.channel);
   editionRelief.SetFloat("_EditionNormalStrength", art.normal != null ? Mathf.Clamp(art.normalStrength, 0, 3) : 0);
   editionRelief.SetColor("_EditionColor", art.color);
   editionRelief.SetFloat("_EditionOpacity", Mathf.Clamp01(art.opacity));
   editionRelief.SetFloat("_MainCouponWidth", TicketLayout.MainCouponUvWidth);

   var descriptor = ticket.descriptor;
   descriptor.depthBufferBits = 0;
   var composed = RenderTexture.GetTemporary(descriptor);
   try
   {
    Graphics.Blit(ticket, composed, editionRelief);
    Graphics.Blit(composed, ticket);
   }
   finally { RenderTexture.ReleaseTemporary(composed); }
  }

  static Image Box(Transform parent,string name,float x,float y,float w,float h,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
  TMP_Text Text(Transform parent,string name,string value,float x,float y,float w,float h,float size,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);var text=go.GetComponent<TextMeshProUGUI>();text.font=font;text.text=value;text.fontSize=size;text.color=color;text.richText=false;text.raycastTarget=false;return text;}
  void OnDestroy()
  {
   Clear();
   if (regionRed != null) DisposeObject(regionRed);
   if (regionAlpha != null) DisposeObject(regionAlpha);
   if (editionRelief != null) DisposeObject(editionRelief);
  }
 }
}

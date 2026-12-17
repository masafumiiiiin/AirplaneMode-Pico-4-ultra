using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.Archive;
using AirplaneMode.FlightSelection;
using AirplaneMode.Flights;
using AirplaneMode.UI;
namespace AirplaneMode.PassportV4
{
 [Serializable] public sealed class PassportAirportScreen
 {
  public TMP_InputField search;
  public TMP_Text title,pending,empty;
  public ScrollRect scroll;
  public Button confirm,rowTemplate;
  public PassportNavButton[] regions,policies;
  [NonSerialized]public string contentKey;
  [NonSerialized]public readonly List<PassportAirportRow> pool=new();
 }
 public sealed class PassportProfileController:MonoBehaviour
 {
  [Header("Sources / 只读数据来源")]
  public PassportShellController shell;
  public FlightSelectionPanelController selection;
  public FlightArchiveController archive;
  public TextAsset fallbackAirportDirectory;
  [Header("Profile / 资料绑定")]
  public TMP_Text profileName,previewName,memberSince,createdDate,homeAirport,lastArrival,nameLimit;
  public TMP_InputField nameInput;
  public Button saveProfile;
  public Image[] avatarFrames;
  public PassportAvatarPortrait[] portraits;
  public PassportGlyph[] defaultPortraits;
  public Button avatarTemplate;
  public Transform avatarRoot;
  public PassportAvatarCatalog avatarCatalog;
  [Min(1)]public int avatarColumns=6;
  public Vector2 avatarCellStep=new(113,120);
  [Header("Airport pages / 机场页面")]
  public PassportAirportScreen[] airportScreens=new PassportAirportScreen[2];
  [Min(40)]public float airportRowHeight=72;
  [Min(25)]public float countryHeadingHeight=40;
  [Min(6)]public int rowPoolCapacity=20;
  [Header("Isolated verification / 独立验收存储，正式关闭")]
  public bool useTestStorage;
  public string testStorageDirectory;
  public PassportProfileStore Store {get;private set;}
  public PassportAirportDirectory Directory {get;private set;}
  public string StorageDirectory=>useTestStorage&&!string.IsNullOrWhiteSpace(testStorageDirectory)?testStorageDirectory:Path.Combine(Application.persistentDataPath,"airplane-mode");
  public string PendingAirport=>pendingAirport;
  public string PendingQuery=>query;
  public string RestoredJourneyId {get;private set;}
  public string RestoredTicketId {get;private set;}
  public string LastError {get;private set;}
  public bool Ready=>Store?.Data!=null;
  bool bound,rendering,editingAirport,rebuildingRows;
  readonly Dictionary<string,float> airportScrolls=new();
  public bool OwnsScroll(ScrollRect scroll)=>airportScreens.Any(s=>s.scroll==scroll);
  PassportProfileData nameDraft;
  string pendingAirport="",query="";
  int region;
  PassportDeparturePolicy pendingPolicy;
  readonly List<PassportAvatarOption> avatars=new();
  readonly List<(Button button, PassportAvatarOutline outline)> avatarButtons=new();
  sealed class Entry {public string country;public AirportRecord airport;public float y,height;}
  readonly List<Entry> entries=new();
  string entriesKey;
  PassportJsonFile<PassportNavigationData> navigationFile;
  static bool AirportPage(PassportPage p)=>p==PassportPage.P03||p==PassportPage.P04;
  void BindOnce(){if(bound)return;bound=true;
   nameInput.characterLimit=0;nameInput.richText=false;nameInput.textComponent.richText=false;nameInput.onValueChanged.AddListener(NameChanged);
   foreach(var view in airportScreens){var screen=view;screen.search.characterLimit=96;screen.search.onValueChanged.AddListener(value=>SearchChanged(screen,value));screen.search.onSelect.AddListener(_=>{if(!rendering&&shell.Current==PassportPage.P03&&!shell.PreviewEnabled){shell.Navigate(PassportPage.P04);airportScreens[1].search.ActivateInputField();}});screen.scroll.onValueChanged.AddListener(_=>{if(!rebuildingRows&&screen.contentKey!=null&&screen.scroll.gameObject.activeInHierarchy)airportScrolls[screen.contentKey]=screen.scroll.verticalNormalizedPosition;UpdateRows(screen);});}
  }
  public bool EnsureLoaded(){BindOnce();if(Ready)return true;if(Store!=null)return false;
   try{var data=selection?.Catalog;if((data==null||data.demoData)&&fallbackAirportDirectory!=null)data=JsonUtility.FromJson<RouteCatalogData>(fallbackAirportDirectory.text);Directory=new PassportAirportDirectory(data);
    Store=new PassportProfileStore(StorageDirectory);bool old=archive?.store?.Data.records?.Count>0||PlayerPrefs.HasKey("airplane-mode.home-city-v2");
    if(!Store.LoadOrCreate(DateTime.UtcNow,PlayerPrefs.GetString("airplane-mode.home-city-v2",""),old,Directory)){LastError="Profile could not be loaded. Existing files were preserved.";return false;}
    navigationFile=new PassportJsonFile<PassportNavigationData>(Path.Combine(StorageDirectory,PassportProfileStore.NavigationFile),n=>n.schemaVersion==1&&Enum.TryParse(n.safePage,out PassportPage p)&&Enum.IsDefined(typeof(PassportPage),p)&&n.sources!=null&&n.sources.Length<=24);
    if(navigationFile.Load(out var nav)){shell.navigation.Restore(nav.safePage,nav.sources);RestoredJourneyId=nav.selectedJourneyId;RestoredTicketId=nav.selectedTicketId;}
    else if(navigationFile.HasAnyFile)LastError="Navigation backup unavailable; returned to Profile.";
    LoadAvatars();return true;
   }catch(Exception){LastError="Passport data is unavailable. Existing files were preserved.";return false;}
  }
  string EffectiveAvatarId(string savedId)
  {
   if(avatars.Any(option=>option.id==savedId))return savedId;
   return avatars.FirstOrDefault(option=>option.id==avatarCatalog?.defaultAvatarId)?.id ?? "default";
  }

  void LoadAvatars(){avatars.Clear();var ids=new HashSet<string>{"default"};
   if(avatarCatalog!=null)foreach(var o in avatarCatalog.options??Array.Empty<PassportAvatarOption>())if(o!=null&&!string.IsNullOrWhiteSpace(o.id)&&o.image!=null&&ids.Add(o.id))avatars.Add(o);
   foreach(var sprite in shell.avatarImages??Array.Empty<Sprite>())if(sprite!=null&&ids.Add("sprite:"+sprite.name))avatars.Add(new PassportAvatarOption{id="sprite:"+sprite.name,image=sprite});
   if(!avatars.Any(option=>option.id==avatarCatalog?.defaultAvatarId))
    avatars.Insert(0,new PassportAvatarOption{id="default"});
   avatarTemplate.gameObject.SetActive(false);
   foreach(var choice in avatarButtons)Destroy(choice.button.gameObject);
   avatarButtons.Clear();

   var content=(RectTransform)avatarRoot;
   var template=(RectTransform)avatarTemplate.transform;
   var heading=content.Find("CHOOSE AVATAR") as RectTransform;
   var firstPosition=template.anchoredPosition;
   if(heading!=null)
   {
    var headingBottom=content.InverseTransformPoint(heading.TransformPoint(new Vector3(heading.rect.xMin,heading.rect.yMin,0)));
    firstPosition=new Vector2(headingBottom.x-content.rect.xMin,headingBottom.y-content.rect.yMax-10);
   }

   int columns=Mathf.Max(1,avatarColumns);
   for(int i=0;i<avatars.Count;i++)
   {
    var option=avatars[i];
    var button=Instantiate(avatarTemplate,avatarRoot);
    button.name="Avatar option "+option.id;
    ((RectTransform)button.transform).anchoredPosition=firstPosition+new Vector2(i%columns*avatarCellStep.x,-(i/columns)*avatarCellStep.y);
    button.onClick.RemoveAllListeners();
    button.onClick.AddListener(()=>{if(nameDraft==null)return;nameDraft.avatarId=option.id;RenderName();});
    button.image.enabled=false;
    var glyph=button.GetComponentInChildren<PassportGlyph>(true);
    glyph.raycastTarget=false;
    glyph.gameObject.SetActive(option.image==null);
    var portrait=button.GetComponentInChildren<PassportAvatarPortrait>(true);
    portrait.raycastTarget=false;
    portrait.Set(option.image);
    var outlineObject=new GameObject("AvatarOutline",typeof(RectTransform),typeof(PassportAvatarOutline));
    var outline=outlineObject.GetComponent<PassportAvatarOutline>();
    var outlineRect=outline.rectTransform;
    outlineRect.SetParent(portrait.rectTransform,false);
    outlineRect.anchorMin=Vector2.zero;
    outlineRect.anchorMax=Vector2.one;
    outlineRect.offsetMin=outlineRect.offsetMax=Vector2.zero;
    outline.canvasRenderer.cullTransparentMesh=false;
    button.gameObject.SetActive(true);
    avatarButtons.Add((button,outline));
   }

   if(avatarButtons.Count>0)
   {
    var last=(RectTransform)avatarButtons[^1].button.transform;
    var save=(RectTransform)saveProfile.transform;
    var position=save.anchoredPosition;
    position.y=Mathf.Min(position.y,last.anchoredPosition.y-last.rect.height-18);
    save.anchoredPosition=position;
    content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max(content.sizeDelta.y,-position.y+save.rect.height+24));
   }
  }
  public void BeforeChange(PassportPage next,bool closing=false)
  {
   if(shell.PreviewEnabled||!EnsureLoaded())return;var previous=shell.Current;
   if(previous==PassportPage.P02&&(next!=PassportPage.P02||closing))nameDraft=null;
   if(AirportPage(previous)&&(!AirportPage(next)||closing)){editingAirport=false;query="";entriesKey=null;}
   if(next==PassportPage.P02&&previous!=PassportPage.P02&&!closing)nameDraft=Store.Data.Copy();
   if(AirportPage(next)&&!editingAirport&&!closing){editingAirport=true;pendingAirport=Store.Data.homeAirportId;pendingPolicy=Store.Data.departurePolicy;region=PassportAirportDirectory.AllRegions;query="";entriesKey=null;}
  }
  public bool HandleAction(PassportNavButton action)
  {
   if(shell.PreviewEnabled)return false;if(!EnsureLoaded())return action.availablePhase<=2;
   if(shell.Current==PassportPage.P02&&action.name=="Save changes"){SaveName();return true;}
   if(AirportPage(shell.Current)){
    if(action.name=="Confirm airport"){ConfirmAirport();return true;}
    if(action.group=="Region"){region=Mathf.Clamp(action.value,0,PassportAirportDirectory.AllRegions);entriesKey=null;RenderAirports();return true;}
    if(action.group=="DeparturePolicy"){pendingPolicy=(PassportDeparturePolicy)action.value;RenderAirports();return true;}
   }return false;
  }
  void NameChanged(string text){if(rendering||shell.PreviewEnabled||nameDraft==null)return;nameDraft.displayName=text;RenderName();}
  void SearchChanged(PassportAirportScreen screen,string text){if(rendering||shell.PreviewEnabled)return;query=text;entriesKey=null;if(shell.Current==PassportPage.P03){shell.Navigate(PassportPage.P04);airportScreens[1].search.ActivateInputField();}else RenderAirports();}
  public bool SaveName(){if(nameDraft==null||!PassportProfileStore.ValidName(nameDraft.displayName))return false;if(!Store.Commit(nameDraft)){shell.status.text=shell.Translate("Profile was not saved. Please retry.");return false;}shell.Back();return true;}
  bool CanConfirmDeparture=>Directory.Airport(pendingAirport)!=null||
   (pendingPolicy==PassportDeparturePolicy.LastArrivalCity&&LastArrivalAirport()!=null);
  public bool ConfirmAirport(){if(!CanConfirmDeparture)return false;var data=Store.Data.Copy();data.homeAirportId=pendingAirport;data.legacyHomeCityId="";data.departurePolicy=pendingPolicy;if(!Store.Commit(data)){shell.status.text=shell.Translate("Airport was not saved. Please retry.");return false;}while(AirportPage(shell.Current))shell.Back();return true;}
  public string LastArrivalAirport(){var record=archive?.store?.Data.records?.Where(r=>r!=null&&Directory?.Airport(r.destinationCode)!=null&&DateTimeOffset.TryParse(r.completedUtc,out _)).OrderByDescending(r=>DateTimeOffset.Parse(r.completedUtc)).FirstOrDefault();return record?.destinationCode;}
  public string ResolveDepartureAirport()=>Ready&&Store.Data.departurePolicy==PassportDeparturePolicy.LastArrivalCity&&LastArrivalAirport()!=null?LastArrivalAirport():Store?.Data.homeAirportId;
  public void RenderFormal(){if(shell.PreviewEnabled)return;if(!EnsureLoaded()){shell.status.text=shell.Translate(LastError);saveProfile.interactable=false;foreach(var s in airportScreens)s.confirm.interactable=false;return;}rendering=true;try{
    profileName.text=Store.Data.displayName;string date=DateTimeOffset.Parse(Store.Data.createdAtUtc,CultureInfo.InvariantCulture).LocalDateTime.ToString("MMMM yyyy",shell.TextCulture);if(shell.Chinese)date=DateTimeOffset.Parse(Store.Data.createdAtUtc,CultureInfo.InvariantCulture).LocalDateTime.ToString("yyyy年M月",shell.TextCulture);memberSince.text=(shell.Chinese?"加入于 ":"Since ")+date;createdDate.text=date;
    homeAirport.text=Directory.Describe(Store.Data.homeAirportId);if(string.IsNullOrEmpty(Store.Data.homeAirportId)&&!string.IsNullOrEmpty(Store.Data.legacyHomeCityId))homeAirport.text="Choose an airport for your saved city";
    string last=LastArrivalAirport();var arrival=Directory.Airport(last);lastArrival.text=arrival==null?"No completed arrival":Directory.City(arrival).name+" · "+Directory.Country(Directory.City(arrival).countryCode)+" · "+last;
    if(shell.Current==PassportPage.P02&&nameDraft==null)nameDraft=Store.Data.Copy();RenderName();RenderAirports();if(!string.IsNullOrEmpty(LastError))shell.status.text=shell.Translate(LastError);
   }finally{rendering=false;}}
  void RenderName(){if(!Ready)return;var draft=nameDraft??Store.Data;previewName.text=string.IsNullOrWhiteSpace(draft.displayName)?"Traveler":draft.displayName;if(shell.Current==PassportPage.P02)nameInput.SetTextWithoutNotify(draft.displayName);saveProfile.interactable=nameDraft!=null&&PassportProfileStore.ValidName(draft.displayName);nameLimit.text=shell.Translate(string.IsNullOrWhiteSpace(draft.displayName)?"Display name is required":"24 characters maximum");nameLimit.color=saveProfile.interactable?new Color(.73f,.81f,.87f):new Color(.98f,.66f,.39f);
   for(int i=0;i<portraits.Length;i++){string id=EffectiveAvatarId(i==0?Store.Data.avatarId:draft.avatarId);var sprite=avatars.FirstOrDefault(o=>o.id==id)?.image;portraits[i].Set(sprite);defaultPortraits[i].gameObject.SetActive(sprite==null);}
   string selectedAvatar=EffectiveAvatarId(draft.avatarId);
   for(int i=0;i<avatarButtons.Count;i++)avatarButtons[i].outline.SetSelected(avatars[i].id==selectedAvatar);
  }
  void RenderAirports(){if(!AirportPage(shell.Current)||!Ready)return;var screen=airportScreens[shell.Current==PassportPage.P03?0:1];bool searching=shell.Current==PassportPage.P04;screen.search.SetTextWithoutNotify(searching?query:"");screen.title.text=shell.Translate(searching?"Search results":PassportAirportDirectory.Regions[region]);screen.pending.text=shell.Translate("SELECTED HOME AIRPORT   "+(Directory.Airport(pendingAirport)?.airportId??"—"));screen.confirm.interactable=CanConfirmDeparture;screen.confirm.GetComponentInChildren<TMP_Text>(true).text=shell.Translate("Save departure preference");
   foreach(var a in screen.regions)Paint(a,a.value==region);foreach(var a in screen.policies)Paint(a,a.value==(int)pendingPolicy);
   string key=(searching?"search":"region")+region+"|"+query;if(entriesKey!=key){entriesKey=key;entries.Clear();string country=null;float y=0;foreach(var a in Directory.Query(PassportAirportDirectory.Regions[region],searching?query:"",region==PassportAirportDirectory.AllRegions)){string heading=Directory.Country(Directory.City(a).countryCode);if(country!=heading){entries.Add(new Entry{country=heading,y=y,height=countryHeadingHeight});y+=countryHeadingHeight;country=heading;}entries.Add(new Entry{airport=a,y=y,height=airportRowHeight});y+=airportRowHeight;}foreach(var view in airportScreens)view.contentKey=null;}
   if(screen.contentKey!=key){float height=entries.Count==0?1:entries[^1].y+entries[^1].height;rebuildingRows=true;screen.scroll.content.sizeDelta=new Vector2(screen.scroll.content.sizeDelta.x,height);screen.contentKey=key;screen.scroll.verticalNormalizedPosition=airportScrolls.TryGetValue(key,out float position)?position:1;rebuildingRows=false;}
   screen.empty.gameObject.SetActive(entries.Count==0);screen.empty.text=shell.Translate("No airports found");UpdateRows(screen);
  }
  void Paint(PassportNavButton a,bool selected){a.GetComponent<Button>().image.material=selected?a.selectedMaterial:a.defaultMaterial;}
  void UpdateRows(PassportAirportScreen view){if(!Ready||shell.PreviewEnabled||!view.scroll.gameObject.activeInHierarchy)return;while(view.pool.Count<rowPoolCapacity){var b=Instantiate(view.rowTemplate,view.scroll.content);b.gameObject.SetActive(true);var row=b.GetComponent<PassportAirportRow>();row.Bind(this);view.pool.Add(row);}float top=Mathf.Max(0,view.scroll.content.anchoredPosition.y);float bottom=top+view.scroll.viewport.rect.height;int slot=0;foreach(var e in entries){if(e.y+e.height<top||e.y>bottom)continue;if(slot>=view.pool.Count)break;view.pool[slot++].Show(e.airport,e.country,e.y,e.height,Directory,pendingAirport);}for(int i=slot;i<view.pool.Count;i++)view.pool[i].gameObject.SetActive(false);}
  public void SelectAirport(string id){if(Directory.Airport(id)==null)return;pendingAirport=id;RenderAirports();}
  public void PersistNavigation(){if(!Ready||shell.PreviewEnabled||navigationFile==null)return;var snapshot=shell.navigation.SnapshotSafe();snapshot.selectedJourneyId=shell.history?.selectedJourneyId;snapshot.selectedTicketId=shell.tickets?.selectedTicketId;if(!navigationFile.Save(snapshot))shell.status.text="Page position was not saved.";}
  void OnApplicationPause(bool paused){if(paused)PersistNavigation();}
  void OnApplicationQuit()=>PersistNavigation();
 }
}






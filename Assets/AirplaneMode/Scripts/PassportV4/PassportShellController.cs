using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.Home;
namespace AirplaneMode.PassportV4
{
 public sealed class PassportShellController:MonoBehaviour
 {
  [Header("Single shell / 唯一双页框架")]
  public RectTransform shell;
  public CanvasGroup shellGroup;
  public GameObject[] pages=new GameObject[20];
  public TMP_Text heading,status,previewBanner;
  public Button back;
  public PassportFlip cover;
  public PassportProfileController profile;
  public PassportHistoryController history;
  public PassportTicketAlbum tickets;
  public PassportSettingsController settings;
  public int implementedPhase=2;
  [Header("Materials / 护照专属材质")]
  public Material normalButton,selectedButton,primaryButton;
  [Header("Space in opening gaze frame / 打开时视线坐标")]
  public Vector3 layoutA=new(0,-.08f,1),layoutB=new(-.40f,-.08f,1.05f),layoutC=new(-.36f,-.03f,.95f);
  public Vector2 shellSizeMetres=new(.88f,.50f);
  public float centreGapMetres=.012f,layoutBScale=.85f,layoutCScale=1f,deskClearanceMetres=.10f,minimumTouchMetres=.035f;
  [Header("Motion / 动效（秒）")]
  public float openSeconds=.35f,closeSeconds=.35f,bookmarkSeconds=.19f,pageSeconds=.22f,layoutSeconds=.35f,toggleDebounceSeconds=.18f;
  public bool reduceMotion;
  [Header("Editor layout fixture only / 仅Editor布局预览，不写用户记录")]
  public bool layoutPreview;
  [Header("Avatar catalogue / 头像候选，Phase2绑定")]
  public Sprite[] avatarImages=Array.Empty<Sprite>();
  public PassportNavigationStack navigation=new();
  public bool IsOpen {get;private set;}
  public PassportPage Current=>navigation.current;
  public event Action TemporaryStateCancelled;
  readonly Dictionary<string,int> selections=new();
  readonly Dictionary<ScrollRect,Vector2> scrolls=new();
  Vector3 anchor;Quaternion facing;Coroutine fade,layoutMotion;float lastToggle=-10;int lastLayout=-1;
  readonly Dictionary<int,Pose> layoutPoses=new();
  readonly Dictionary<int,Vector3> layoutScales=new();
  public bool PreviewEnabled=>Application.isEditor&&layoutPreview;
  void Awake(){Bind();shell.gameObject.SetActive(false);}
  public bool ReopenRoomSetup()
  {
   if(profile?.archive?.cabin?.OwnsFocusSession==true)return false;
   var home=profile?.archive?.cabin?.home;
   if(home==null)home=FindAnyObjectByType<SpatialObjectMenu>(FindObjectsInactive.Include);
   if(home==null||home.placement==null)return false;
   Close();
   FindAnyObjectByType<AirplaneMode.Flights.FlightSelectionPanelController>(FindObjectsInactive.Include)?.CloseForRoomSetup();
   home.placement.ResetConfirmation();home.card?.Hide();home.Refresh();return true;
  }
  void Bind(){foreach(var action in shell.GetComponentsInChildren<PassportNavButton>(true)){var button=action.GetComponent<Button>();button.onClick.AddListener(()=>Act(action));}back.onClick.AddListener(Back);}
  internal bool Chinese => !PreviewEnabled && settings != null && settings.Chinese;
  internal string Translate(string text) => PassportPageText.Detail(text, Chinese);
  internal System.Globalization.CultureInfo TextCulture => Chinese ? PassportPageText.SimplifiedChinese : PassportPageText.English;
  readonly Dictionary<TMP_Text, (string source, string localized)> localizedLabels = new();
  void LocalizeContent()
  {
   if(Current >= PassportPage.S01 || PreviewEnabled)return;
   if(heading!=null)heading.text=(Chinese ? "护照 · " : "PASSPORT · ") + PassportPageText.Label(PageTitle(Current), Chinese);
   foreach(var text in pages[(int)Current].GetComponentsInChildren<TMP_Text>(true))
   {
    if(text.name=="Value"||text.name=="Name"||text.name=="Preview name"||text.name=="Destination"||(Current==PassportPage.L03&&text.name=="Cities"))continue;
    string source=text.text;
    if(localizedLabels.TryGetValue(text,out var stale)&&source==stale.localized)source=stale.source;
    string localized=PassportPageText.Label(source, Chinese);
    if(localized!=source)localizedLabels[text]=(source,localized);
    if(localized!=text.text)text.text=localized;
   }
  }
  bool IsTicketFilter(PassportNavButton action)
  {
   return Current>=PassportPage.T01&&Current<=PassportPage.T05
    && action.action==PassportAction.Navigate
    && ((action.name=="All"&&action.target==PassportPage.T01)
     || (action.name=="On luggage"&&action.target==PassportPage.T02))
    && action.transform.IsChildOf(pages[(int)Current].transform);
  }
  void Act(PassportNavButton action){if(settings!=null&&settings.Handle(action))return;if(tickets!=null&&tickets.HandleAction(action))return;if(history!=null&&history.HandleAction(action))return;if(profile!=null&&profile.HandleAction(action))return;if(action.availablePhase>implementedPhase&&!PreviewEnabled){status.text=Chinese?$"将在阶段 {action.availablePhase} 开放":"Available in Phase "+action.availablePhase;return;}
   if(action.action==PassportAction.Navigate)
   {
    if(!IsTicketFilter(action)||action.target!=Current)Navigate(action.target);
   }
   else if(action.action==PassportAction.Bookmark)SwitchBookmark(action.target);
   else if(action.action==PassportAction.Back)Back();
   else if(action.action==PassportAction.Select){bool was=selections.TryGetValue(action.group,out var value)?value==action.value:action.initiallySelected;selections[action.group]=action.toggleSelection&&was?-1:action.value;Render();}
   else status.text=Chinese?$"将在阶段 {action.availablePhase} 开放":"Available in Phase "+action.availablePhase;
  }
  public void Toggle(){if(Time.unscaledTime-lastToggle<toggleDebounceSeconds)return;lastToggle=Time.unscaledTime;if(IsOpen)Close();else Open();}
  public void Open(){if(IsOpen)return;if(!gameObject.activeSelf)gameObject.SetActive(true);if(profile!=null&&!PreviewEnabled){profile.EnsureLoaded();profile.BeforeChange(Current);settings?.Apply();}IsOpen=true;lastLayout=-1;layoutPoses.Clear();layoutScales.Clear();CaptureAnchor();shell.gameObject.SetActive(true);if(cover!=null&&!cover.IsOpen)cover.Toggle();Render();Animate(true,openSeconds);}
  public void OpenAt(PassportPage page){if(!IsOpen)Open();Navigate(page);}
  public void Close(){if(!IsOpen)return;profile?.BeforeChange(navigation.safe,true);CaptureScroll();CancelTemporary();navigation.Close();profile?.PersistNavigation();IsOpen=false;history?.Closed();tickets?.Closed();if(layoutMotion!=null){StopCoroutine(layoutMotion);layoutMotion=null;}if(cover!=null)cover.Close();Animate(false,closeSeconds);}
  public void Navigate(PassportPage page){profile?.BeforeChange(page);CaptureScroll();CancelTemporary();navigation.Go(page);Render();Animate(true,PassportNavigationStack.Secondary(page)?pageSeconds:bookmarkSeconds);}
  public void SwitchBookmark(PassportPage page){profile?.BeforeChange(page);CaptureScroll();CancelTemporary();navigation.Tab(page);Render();Animate(true,bookmarkSeconds);}
  public void Back(){CaptureScroll();var previous=Current;navigation.Back();var next=Current;navigation.current=previous;profile?.BeforeChange(next);navigation.current=next;CancelTemporary();Render();Animate(true,pageSeconds);}
  void CancelTemporary(){TemporaryStateCancelled?.Invoke();selections.Clear();foreach(var input in shell.GetComponentsInChildren<TMP_InputField>(true))input.SetTextWithoutNotify("");status.text="";}
  void CaptureScroll(){foreach(var scroll in shell.GetComponentsInChildren<ScrollRect>())if(profile==null||!profile.OwnsScroll(scroll))scrolls[scroll]=scroll.normalizedPosition;}
  void CaptureAnchor(){var cam=Camera.main;if(cam==null){anchor=Vector3.zero;facing=Quaternion.identity;return;}anchor=cam.transform.position;facing=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);}
  public void RestoreDefaultPanelLayout()
  {
   if(layoutMotion!=null){StopCoroutine(layoutMotion);layoutMotion=null;}
   lastLayout=-1;
   layoutPoses.Clear();
   layoutScales.Clear();
   CaptureAnchor();
   Position();
  }
  void Position(){bool b=Current==PassportPage.L05,c=Current>=PassportPage.T03&&Current<=PassportPage.T05;int layout=b?1:c?2:0;
   if(lastLayout==layout)return;
   if(lastLayout>=0){layoutPoses[lastLayout]=new Pose(shell.position,shell.rotation);layoutScales[lastLayout]=shell.localScale;}
   Vector3 offset=b?layoutB:c?layoutC:layoutA;Vector3 position=anchor+facing*offset;Quaternion rotation=facing;
   Vector3 scale=Vector3.one*(shellSizeMetres.x/1600f)*(b?layoutBScale:c?layoutCScale:1);
   var home=FindAnyObjectByType<SpatialObjectMenu>();if(home?.surface?.TrackingValid==true){float bottom=home.surface.Center.y+deskClearanceMetres+shellSizeMetres.y*.5f*(b?layoutBScale:1);position.y=Mathf.Max(position.y,bottom);}
   if(layoutPoses.TryGetValue(layout,out var pose)){position=pose.position;rotation=pose.rotation;scale=layoutScales[layout];}
   if(layoutMotion!=null)StopCoroutine(layoutMotion);
   if(lastLayout<0||reduceMotion){shell.SetPositionAndRotation(position,rotation);shell.localScale=scale;}else layoutMotion=StartCoroutine(MoveLayout(position,rotation,scale));
   lastLayout=layout;
  }
  IEnumerator MoveLayout(Vector3 position,Quaternion rotation,Vector3 scale){var p=shell.position;var q=shell.rotation;var s=shell.localScale;for(float t=0;t<layoutSeconds;t+=Time.unscaledDeltaTime){float e=Mathf.SmoothStep(0,1,t/Mathf.Max(.001f,layoutSeconds));shell.SetPositionAndRotation(Vector3.Lerp(p,position,e),Quaternion.Slerp(q,rotation,e));shell.localScale=Vector3.Lerp(s,scale,e);yield return null;}shell.SetPositionAndRotation(position,rotation);shell.localScale=scale;layoutMotion=null;}
  void ApplyGeometry(){
   shell.sizeDelta=new Vector2(1600,1600*shellSizeMetres.y/Mathf.Max(.1f,shellSizeMetres.x));
   float gap=centreGapMetres*1600/Mathf.Max(.1f,shellSizeMetres.x),width=(1468-gap)*.5f;
   foreach(var p in pages){if(p==null)continue;var l=(RectTransform)p.transform.Find("Left page");var r=(RectTransform)p.transform.Find("Right page");if(l!=null){l.sizeDelta=new Vector2(width,l.sizeDelta.y);r.anchoredPosition=new Vector2(35+width+gap,r.anchoredPosition.y);r.sizeDelta=new Vector2(width,r.sizeDelta.y);}}
  }
  public void Render(){if(shell==null)return;ApplyGeometry();Position();for(int i=0;i<pages.Length;i++)if(pages[i]!=null)pages[i].SetActive(i==(int)Current);
   if(heading!=null)
   {
    heading.text="PASSPORT · "+PageTitle(Current);
    heading.rectTransform.anchoredPosition=new Vector2(PassportNavigationStack.Secondary(Current)?98:38,heading.rectTransform.anchoredPosition.y);
   }
   back.gameObject.SetActive(PassportNavigationStack.Secondary(Current));
   if(previewBanner!=null)
   {
    previewBanner.gameObject.SetActive(PreviewEnabled||profile?.useTestStorage==true);
    previewBanner.text=Chinese?"测试数据 · 隔离本地档案":PreviewEnabled?"DEMO · PHASE 1 LAYOUT ONLY · NO USER RECORDS":"TEST DATA · PASSPORT · ISOLATED LOCAL FILES";
   }
   foreach(var text in shell.GetComponentsInChildren<PassportPreviewText>(true))text.Apply(PreviewEnabled);
   foreach(var marker in shell.GetComponentsInChildren<PassportPreviewOnly>(true))marker.gameObject.SetActive(PreviewEnabled);
   foreach(var action in shell.GetComponentsInChildren<PassportNavButton>(true)){
    var button=action.GetComponent<Button>();button.interactable=action.availablePhase<=implementedPhase||PreviewEnabled;bool chosen=action.initiallySelected;
    bool ticketFilter=IsTicketFilter(action);
    if(ticketFilter)chosen=action.target==navigation.TicketFilterPage;
    else if(action.action==PassportAction.Bookmark)chosen=TabIndex(action.target)==TabIndex(Current);
    else if(!string.IsNullOrEmpty(action.group)&&selections.TryGetValue(action.group,out var selected))chosen=action.value==selected;
    if(ticketFilter||action.action==PassportAction.Bookmark||action.action==PassportAction.Select)button.image.material=chosen?(action.selectedMaterial??selectedButton):(action.defaultMaterial??normalButton);
    button.image.color=button.interactable?Color.white:new Color(1,1,1,.48f);
   }
   float targetScale=shellSizeMetres.x/1600f*(Current==PassportPage.L05?layoutBScale:Current>=PassportPage.T03&&Current<=PassportPage.T05?layoutCScale:1);
   foreach(var box in shell.GetComponentsInChildren<BoxCollider>()){var size=box.size;size.x=Mathf.Max(size.x,minimumTouchMetres/Mathf.Max(.0001f,targetScale));size.y=Mathf.Max(size.y,minimumTouchMetres/Mathf.Max(.0001f,targetScale));box.size=size;}
   profile?.RenderFormal();history?.RenderFormal();tickets?.RenderFormal();settings?.Render();LocalizeContent();Canvas.ForceUpdateCanvases();foreach(var scroll in shell.GetComponentsInChildren<ScrollRect>())if(scrolls.TryGetValue(scroll,out var position))scroll.normalizedPosition=position;
  }
  void Animate(bool opening,float seconds){if(fade!=null)StopCoroutine(fade);fade=StartCoroutine(Fade(opening,reduceMotion?0:seconds));}
  IEnumerator Fade(bool opening,float seconds){shellGroup.interactable=opening;shellGroup.blocksRaycasts=opening;float start=shellGroup.alpha;
   for(float elapsed=0;elapsed<seconds;elapsed+=Time.unscaledDeltaTime){shellGroup.alpha=Mathf.Lerp(start,opening?1:0,Mathf.SmoothStep(0,1,elapsed/seconds));yield return null;}
   shellGroup.alpha=opening?1:0;if(!opening)shell.gameObject.SetActive(false);fade=null;
  }
  public static int TabIndex(PassportPage page)=>page<=PassportPage.P04?0:page<=PassportPage.L05?1:page<=PassportPage.T05?2:3;
  public static string PageTitle(PassportPage page)=>new[]{"PERSONAL PROFILE","EDIT PROFILE","HOME AIRPORT","AIRPORT SEARCH","FLIGHT LOG","FOCUS STATISTICS","JOURNEY DETAIL","ALL JOURNEYS","HISTORY GLOBE","TICKET ALBUM","ON LUGGAGE","TICKET SPAWN","SNAP PREVIEW","STICKER ADJUSTMENT","FOCUS & BOARDING","SOUND & REMINDERS","INTERACTION","DATA & ROOM","RESET PERSONAL DATA","RESET SPATIAL LAYOUT"}[(int)page];
  [ContextMenu("Preview/Enable isolated layout preview")]
  void Preview(){if(!Application.isPlaying)return;layoutPreview=true;Open();Render();}
 }
}





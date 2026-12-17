using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace AirplaneMode.PassportV4 {
 public sealed class PassportTicketAlbum:MonoBehaviour {
  public PassportShellController shell;public PassportTicketTextureFactory textures;public PassportLuggageSurface luggage;
  public Material ticketMaterial;public Button rowTemplate;public Transform[] listRoots=new Transform[5];public RawImage[] previews=new RawImage[5];
  public Vector2 ticketSize=new(.1124f,.07f);public Vector3 spawnOffset=new(.14f,.025f,0);public Vector3 spawnEuler=new(90,0,0);
  public float rowHeight=94,spawnSeconds=.25f,snapSeconds=.15f;public int visibleRowBudget=16;
  public string selectedTicketId,lastError;public PassportTicketStore Store{get;private set;}
  public PassportTicketObject Temporary{get;private set;}public bool PreviewValid{get;private set;}
  public IReadOnlyDictionary<string,PassportTicketObject> Placed=>placed;
  readonly Dictionary<string,PassportTicketObject> placed=new();readonly List<Button>[] rows={new(),new(),new(),new(),new()};
  static readonly Rect MainCouponUv = new(0, 0, .7f, 1);
  const float MainCouponAspect = 700f / 436f;
  readonly HashSet<RawImage> fittedPreviews = new();
  Material previewMaterial;
  string directory;GameObject ghost;bool internalNavigation,adjusting;PassportStickerRecord oldPose;float nextRefresh;Coroutine appearance,snapMotion;
  bool TicketPage=>shell.Current>=PassportPage.T01&&shell.Current<=PassportPage.T05;
  public PassportTicketRecord Selected=>Store?.Data?.tickets.FirstOrDefault(t=>t.ticketId==selectedTicketId);
  void Awake(){shell.TemporaryStateCancelled+=CancelTemporary;}
  public bool EnsureStore(){string folder=shell.profile.StorageDirectory;if(directory==folder&&Store!=null)return Store.Data!=null;CancelTemporary();foreach(var v in placed.Values)DestroyTicket(v);placed.Clear();textures.Clear();directory=folder;Store=new PassportTicketStore(folder);if(!Store.Load()){lastError="Ticket collection unavailable; local files preserved";return false;}RestorePlaced();return true;}
  public bool Sync(){if(!EnsureStore())return false;if(!shell.history.RefreshModel())return false;var model=shell.history.Model;if(model==null)return true;if(!Store.Sync(model.Completed,j=>textures.ThemeFor(shell.profile.Directory.City(shell.profile.Directory.Airport(j.destination))?.countryCode))){lastError="Ticket collection could not be saved";return false;}lastError=null;return true;}
  public void RenderFormal(){if(shell.PreviewEnabled)return;RefreshTicketLanguage();if(!EnsureStore()) {if(TicketPage)shell.status.text=shell.Translate(lastError);return;}if(!TicketPage)return;if(!Sync()){shell.status.text=shell.Translate(lastError);return;}bool filtered=shell.navigation.TicketFilterPage==PassportPage.T02;var available=AvailableTickets(filtered);if(string.IsNullOrEmpty(selectedTicketId))selectedTicketId=shell.profile.RestoredTicketId;if(!available.Any(t=>t.ticketId==selectedTicketId))selectedTicketId=available.FirstOrDefault()?.ticketId;var chosen=Selected;
   for(int index=0;index<5;index++){var page=(PassportPage)((int)PassportPage.T01+index);SetText(page,"Ticket count",Store.Data.tickets.Count+" journey tickets");SetText(page,"Empty ticket hint",available.Length==0?filtered?"No tickets on luggage":"No journey tickets yet":"");if(index==(int)shell.Current-(int)PassportPage.T01)BuildRows(index,available);BindPreview(previews[index],chosen);previews[index].gameObject.SetActive(chosen!=null);SetText(page,"Destination",chosen==null?"No ticket selected":shell.profile.Directory.City(shell.profile.Directory.Airport(chosen.destination))?.name??chosen.destination);SetText(page,"Time",chosen==null?"Focus time   —":"Focus time                       "+PassportHistoryReadModel.Duration(chosen.focusSeconds));SetText(page,"State",chosen==null?"Status   —":"Status                           Completed");var journey=chosen==null?null:shell.history.Model?.all.FirstOrDefault(j=>j.id==chosen.journeyId);var dates=journey?.sessions.SelectMany(x=>x.days).Select(x=>x.localDate).Where(x=>!string.IsNullOrEmpty(x)).Distinct().OrderBy(x=>x).ToArray();SetText(page,"Execution dates",dates==null||dates.Length==0?"Study dates: Not recorded":"Study dates: "+string.Join(", ",dates));SetText(page,"Scheduled times",journey?.route==null?"Scheduled: Not recorded":"Scheduled: "+Scheduled(journey.route.departureLocal)+" → "+Scheduled(journey.route.arrivalLocal));
    foreach(var nav in shell.pages[(int)page].GetComponentsInChildren<PassportNavButton>(true)){var button=nav.GetComponent<Button>();if(nav.name=="Place on luggage"){button.interactable=chosen!=null&&luggage!=null;button.GetComponentInChildren<TMP_Text>().text=shell.Translate(chosen!=null&&IsPasted(chosen.ticketId)?"Adjust on luggage":"Place on luggage");}else if(nav.name=="Adjust on luggage"||nav.name=="Done"||nav.name=="Remove sticker"||nav.name=="Journey details ›")button.interactable=chosen!=null;}
   }
   SetText(PassportPage.T03,"Instruction",lastError??"Grab the ticket beside your passport.");SetText(PassportPage.T04,"Instruction","Release to attach the ticket.");UpdateEditable();var pinned=new HashSet<RenderTexture>(previews.Where(p=>p.texture!=null).Select(p=>(RenderTexture)p.texture));foreach(var pool in rows)foreach(var row in pool)if(row!=null&&row.gameObject.activeInHierarchy&&row.transform.Find("Ticket thumbnail").GetComponent<RawImage>().texture is RenderTexture thumbnail)pinned.Add(thumbnail);foreach(var ticket in placed.Values)Pin(ticket,pinned);Pin(Temporary,pinned);textures.Trim(pinned);
  }
  void BindPreview(RawImage preview, PassportTicketRecord record)
  {
   preview.texture = record == null ? null : textures.Get(record);
   if (record == null) return;

   if (fittedPreviews.Add(preview))
   {
    var bounds = preview.rectTransform.rect.size;
    float width = Mathf.Min(bounds.x, bounds.y * MainCouponAspect);
    preview.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    preview.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, width / MainCouponAspect);
   }
   preview.uvRect = MainCouponUv;
   if (previewMaterial == null)
   {
    var shader = Resources.Load<Shader>("TicketPreview");
    if (shader == null) return;
    previewMaterial = new Material(shader) {name = "Ticket Preview (Runtime)"};
    if (textures.Layout != null) textures.Layout.BindTicketAlpha(previewMaterial);
   }
   if (preview.material != previewMaterial) preview.material = previewMaterial;
  }
  void Pin(PassportTicketObject o,HashSet<RenderTexture> set){if(o!=null){var record=Store?.Data?.tickets.FirstOrDefault(t=>t.ticketId==o.ticketId);if(record!=null)set.Add(textures.Get(record));}}
  static string Scheduled(string value)=>string.IsNullOrEmpty(value)?"Not recorded":value.Replace("T"," ");
  void SetText(PassportPage page,string name,string value){foreach(var t in shell.pages[(int)page].GetComponentsInChildren<TMP_Text>(true))if(t.name==name)t.text=name=="Destination"&&Selected!=null?value:shell.Translate(value);}
  public void Select(string id){CancelTemporary();selectedTicketId=id;RenderFormal();}
  PassportTicketRecord[] AvailableTickets(bool filtered) => Store.Data.tickets
   .Where(t => !filtered || IsPasted(t.ticketId))
   .OrderByDescending(t => PassportHistoryReadModel.Date(t.issuedAtUtc))
   .ThenBy(t => t.ticketId, StringComparer.Ordinal).ToArray();

  public bool TrySelectJourneyTicket(string journeyId)
  {
   if (string.IsNullOrEmpty(journeyId) || !Sync()) return false;
   var ticket = Store.Data.tickets.FirstOrDefault(t => t.journeyId == journeyId);
   if (ticket == null) return false;
   selectedTicketId = ticket.ticketId;
   return true;
  }

  public void OpenSelectedTicket()
  {
   shell.OpenAt(PassportPage.T01);
   var available = AvailableTickets(false);
   int index = Array.FindIndex(available, t => t.ticketId == selectedTicketId);
   var content = (RectTransform)listRoots[0];
   var scroll = content.GetComponentInParent<ScrollRect>();
   if (scroll == null || scroll.viewport == null || index < 0) return;
   Canvas.ForceUpdateCanvases();
   var pos = content.anchoredPosition;
   pos.y = Mathf.Clamp(index * rowHeight, 0, Mathf.Max(0, content.rect.height - scroll.viewport.rect.height));
   scroll.StopMovement();
   content.anchoredPosition = pos;
   BuildRows(0, available);
  }

  public void ShowJourney(string journey)
  {
   if (TrySelectJourneyTicket(journey)) OpenSelectedTicket();
  }
  public bool HandleAction(PassportNavButton a){if(shell.PreviewEnabled)return false;if(a.name=="View Journey Ticket"){ShowJourney(shell.history.Selected?.id);return true;}if(!TicketPage)return false;
   if(a.name=="Place on luggage"||a.name=="Adjust on luggage"){PlaceSelected();return true;}
   if(a.name=="Done"){FinishAdjustment();return true;}if(a.name=="Remove sticker"){RemoveSelected();return true;}
   if(a.name=="Journey details ›"){if(Selected!=null){shell.history.SelectJourney(Selected.journeyId);shell.Navigate(PassportPage.L03);}return true;}return false;
  }
  void Navigate(PassportPage page){internalNavigation=true;try{shell.Navigate(page);}finally{internalNavigation=false;}}
  public bool IsPasted(string id)=>Store?.Data?.stickers.Any(s=>s.ticketId==id)==true;
  void BuildRows(int index,PassportTicketRecord[] data){var root=listRoots[index];var pool=rows[index];var scroll=root.GetComponentInParent<ScrollRect>(true);var content=(RectTransform)root;content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max(590,data.Length*rowHeight));float top=content.anchoredPosition.y;int first=Mathf.Max(0,Mathf.FloorToInt(top/Mathf.Max(1,rowHeight))-1);int count=Mathf.Min(Mathf.Min(visibleRowBudget,data.Length-first),Mathf.CeilToInt((scroll?.viewport.rect.height??590)/rowHeight)+2);count=Mathf.Max(0,count);
   while(pool.Count<count){var b=Instantiate(rowTemplate,root);b.gameObject.SetActive(true);b.GetComponent<PassportNavButton>().enabled=false;var thumb=new GameObject("Ticket thumbnail",typeof(RectTransform),typeof(RawImage));thumb.transform.SetParent(b.transform,false);var r=(RectTransform)thumb.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(4,-4);r.sizeDelta=new Vector2(160,80);thumb.GetComponent<RawImage>().raycastTarget=false;var mark=new GameObject("On luggage icon",typeof(RectTransform),typeof(PassportGlyph));mark.transform.SetParent(b.transform,false);var mr=(RectTransform)mark.transform;mr.anchorMin=mr.anchorMax=mr.pivot=new Vector2(0,1);mr.anchoredPosition=new Vector2(635,-8);mr.sizeDelta=new Vector2(32,32);mark.GetComponent<PassportGlyph>().kind=PassportGlyphKind.Check;mark.GetComponent<PassportGlyph>().color=new Color(.9f,.77f,.5f);mark.GetComponent<PassportGlyph>().raycastTarget=false;pool.Add(b);}
   for(int i=0;i<pool.Count;i++){var b=pool[i];b.gameObject.SetActive(i<count);if(i>=count)continue;var t=data[first+i];b.name="Ticket "+t.ticketId;var rect=(RectTransform)b.transform;rect.anchoredPosition=new Vector2(0,-(first+i)*rowHeight);rect.sizeDelta=new Vector2(680,84);b.image.material=t.ticketId==selectedTicketId?shell.selectedButton:shell.normalButton;BindPreview(b.transform.Find("Ticket thumbnail").GetComponent<RawImage>(),t);b.transform.Find("On luggage icon").gameObject.SetActive(IsPasted(t.ticketId));var label=b.GetComponentInChildren<TMP_Text>();label.text=t.origin+" → "+t.destination+"\n"+shell.Translate(PassportHistoryReadModel.Duration(t.focusSeconds));label.richText=false;label.fontSize=24;label.color=new Color(.89f,.93f,.95f);label.rectTransform.anchoredPosition=new Vector2(180,0);label.rectTransform.sizeDelta=new Vector2(445,84);b.onClick.RemoveAllListeners();string id=t.ticketId;b.onClick.AddListener(()=>Select(id));}
  }
  public void PlaceSelected(){if(Selected==null||luggage==null){lastError="Luggage is not available";return;}CancelTemporary();if(IsPasted(Selected.ticketId)){oldPose=Copy(Store.Data.stickers.First(s=>s.ticketId==Selected.ticketId));adjusting=true;Navigate(PassportPage.T05);UpdateEditable();return;}Navigate(PassportPage.T03);Temporary=CreateTicket(Selected);var anchor=shell.cover==null?shell.transform:shell.cover.transform;Temporary.transform.SetPositionAndRotation(anchor.position+anchor.TransformDirection(spawnOffset),Quaternion.Euler(spawnEuler));SetWorldSize(Temporary.transform);if(appearance!=null)StopCoroutine(appearance);appearance=StartCoroutine(Appear(Temporary.transform));UpdateEditable();}
  System.Collections.IEnumerator Appear(Transform ticket){var size=ticket.localScale;float seconds=shell.reduceMotion?0:spawnSeconds;for(float t=0;t<seconds;t+=Time.unscaledDeltaTime){if(ticket==null)yield break;ticket.localScale=size*Mathf.Lerp(.96f,1,Mathf.Clamp01(t/seconds));yield return null;}if(ticket!=null)ticket.localScale=size;appearance=null;}
  void SetWorldSize(Transform t){t.localScale=new Vector3(ticketSize.x,ticketSize.y,.002f);}
  string TicketCity(PassportTicketRecord record)
  {
   var directory = shell?.profile?.Directory;
   return directory?.City(directory.Airport(record.destination))?.name;
  }
  PassportTicketObject CreateTicket(PassportTicketRecord ticket){var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name="Passport ticket "+ticket.ticketId;CropToMainCoupon(go.GetComponent<MeshFilter>());Destroy(go.GetComponent<Collider>());var box=go.AddComponent<BoxCollider>();box.size=new Vector3(1,1,1);go.AddComponent<Rigidbody>();var o=go.AddComponent<PassportTicketObject>();o.owner=this;o.ticketId=ticket.ticketId;var m=new Material(ticketMaterial);m.SetFloat("_AtlasWidth", .7f);textures.BindFaces(m, ticket, TicketCity(ticket));go.GetComponent<Renderer>().sharedMaterial=m;return o;}
  static void CropToMainCoupon(MeshFilter filter){var mesh=filter.mesh;var uv=mesh.uv;mesh.uv2=uv;for(int i=0;i<uv.Length;i++)uv[i].x*=.7f;mesh.uv=uv;}
  void RestorePlaced(){if(luggage==null)return;luggage.album=this;foreach(var s in Store.Data.stickers.Where(s=>s.luggageId==luggage.luggageId)){var data=Store.Data.tickets.First(t=>t.ticketId==s.ticketId);var ticket=CreateTicket(data);Apply(ticket,s);placed[s.ticketId]=ticket;}UpdateEditable();}
  void Apply(PassportTicketObject o,PassportStickerRecord p){o.transform.SetParent(luggage.transform,false);o.transform.localPosition=p.localPosition;o.transform.localEulerAngles=p.localEuler;o.transform.localScale=p.localScale;}
  public void BeginHold(PassportTicketObject o){if(o==Temporary)return;if(shell.IsOpen&&shell.Current==PassportPage.T05&&o.ticketId==selectedTicketId){oldPose??=Copy(Store.Data.stickers.First(s=>s.ticketId==o.ticketId));adjusting=true;o.transform.SetParent(null,true);} }
  public void Release(PassportTicketObject o){if(o!=Temporary&&(!adjusting||o.ticketId!=selectedTicketId))return;if(!luggage.Evaluate(o.transform,ticketSize,o.ticketId,out var pose,out var reason)){lastError=reason;PreviewValid=false;if(o==Temporary)Navigate(PassportPage.T03);else if(oldPose!=null)Apply(o,oldPose);DestroyGhost();RenderFormal();return;}var scale=luggage.transform.lossyScale;var candidate=new PassportStickerRecord{ticketId=o.ticketId,luggageId=luggage.luggageId,localPosition=pose.position,localEuler=pose.rotation.eulerAngles,localScale=new Vector3(ticketSize.x/Mathf.Abs(scale.x),ticketSize.y/Mathf.Abs(scale.y),.002f/Mathf.Abs(scale.z))};if(o==Temporary){if(!Store.SaveSticker(candidate)){lastError="Sticker was not saved; retry placement";return;}Temporary=null;placed[o.ticketId]=o;oldPose=Copy(candidate);}if(snapMotion!=null)StopCoroutine(snapMotion);snapMotion=StartCoroutine(Snap(o,candidate));DestroyGhost();PreviewValid=false;adjusting=true;lastError=null;Navigate(PassportPage.T05);UpdateEditable();}
  System.Collections.IEnumerator Snap(PassportTicketObject o,PassportStickerRecord target){o.transform.SetParent(luggage.transform,true);var start=o.transform.localPosition;var rotation=o.transform.localRotation;var scale=o.transform.localScale;float seconds=shell.reduceMotion?0:snapSeconds;for(float t=0;t<seconds;t+=Time.unscaledDeltaTime){if(o==null)yield break;float v=Mathf.SmoothStep(0,1,t/seconds);o.transform.localPosition=Vector3.Lerp(start,target.localPosition,v);o.transform.localRotation=Quaternion.Slerp(rotation,Quaternion.Euler(target.localEuler),v);o.transform.localScale=Vector3.Lerp(scale,target.localScale,v);yield return null;}if(o!=null)Apply(o,target);snapMotion=null;}
  public void FinishAdjustment(){if(Selected==null)return;if(adjusting&&placed.TryGetValue(selectedTicketId,out var obj)){if(!luggage.Evaluate(obj.transform,ticketSize,obj.ticketId,out var p,out var why)){lastError=why;shell.status.text=shell.Translate(why);return;}var existing=Copy(Store.Data.stickers.First(s=>s.ticketId==obj.ticketId));existing.localPosition=p.position;existing.localEuler=p.rotation.eulerAngles;if(!Store.SaveSticker(existing)){lastError="Adjustment was not saved";shell.status.text=shell.Translate(lastError);return;}Apply(obj,existing);}adjusting=false;oldPose=null;Navigate(PassportPage.T01);}
  public void RemoveSelected(){if(Selected==null)return;if(!Store.RemoveSticker(selectedTicketId)){shell.status.text=shell.Translate("Sticker removal failed");return;}adjusting=false;oldPose=null;if(placed.Remove(selectedTicketId,out var o))DestroyTicket(o);Navigate(PassportPage.T01);}
  public void CancelTemporary(){if(internalNavigation)return;if(appearance!=null){StopCoroutine(appearance);appearance=null;}if(snapMotion!=null){StopCoroutine(snapMotion);snapMotion=null;}if(Temporary!=null)DestroyTicket(Temporary);Temporary=null;DestroyGhost();PreviewValid=false;if(adjusting&&oldPose!=null&&placed.TryGetValue(oldPose.ticketId,out var o))Apply(o,oldPose);adjusting=false;oldPose=null;UpdateEditable();}
  static PassportStickerRecord Copy(PassportStickerRecord s)=>JsonUtility.FromJson<PassportStickerRecord>(JsonUtility.ToJson(s));
  void UpdateEditable(){foreach(var kv in placed)if(kv.Value!=null){bool editable=shell!=null&&shell.IsOpen&&shell.Current==PassportPage.T05&&kv.Key==selectedTicketId;kv.Value.GetComponent<XRGrabInteractable>().enabled=editable;kv.Value.GetComponent<BoxCollider>().enabled=editable;}}
  void Update(){if(!Application.isPlaying||shell.PreviewEnabled)return;if(Time.unscaledTime>=nextRefresh){nextRefresh=Time.unscaledTime+1;EnsureStore();if(shell.IsOpen&&TicketPage)RenderFormal();}if(TicketPage&&Store?.Data!=null){int page=(int)shell.Current-(int)PassportPage.T01;BuildRows(page,AvailableTickets(shell.navigation.TicketFilterPage==PassportPage.T02));}EvaluatePreview();}
  public void EvaluatePreview(){var held=Temporary!=null?Temporary:adjusting&&placed.TryGetValue(selectedTicketId??"",out var item)?item:null;if(held==null||!held.Held||luggage==null)return;bool valid=luggage.Evaluate(held.transform,ticketSize,held.ticketId,out var pose,out var reason);PreviewValid=valid;if(valid){if(ghost==null){ghost=GameObject.CreatePrimitive(PrimitiveType.Quad);ghost.name="Valid ticket snap preview";CropToMainCoupon(ghost.GetComponent<MeshFilter>());Destroy(ghost.GetComponent<Collider>());var m=new Material(ticketMaterial);m.SetFloat("_Opacity",.42f);m.SetFloat("_AtlasWidth",.7f);ghost.GetComponent<Renderer>().sharedMaterial=m;}ghost.transform.SetPositionAndRotation(luggage.transform.TransformPoint(pose.position),luggage.transform.rotation*pose.rotation);ghost.transform.localScale=new Vector3(ticketSize.x,ticketSize.y,1);var record=Store.Data.tickets.First(t=>t.ticketId==held.ticketId);textures.BindFaces(ghost.GetComponent<Renderer>().sharedMaterial, record, TicketCity(record));if(Temporary!=null&&shell.Current!=PassportPage.T04)Navigate(PassportPage.T04);}else{DestroyGhost();if(Temporary!=null&&shell.Current!=PassportPage.T03)Navigate(PassportPage.T03);shell.status.text=shell.Translate(reason);} }
  void DestroyGhost(){if(ghost!=null){Destroy(ghost.GetComponent<Renderer>().sharedMaterial);Destroy(ghost.GetComponent<MeshFilter>().sharedMesh);Destroy(ghost);ghost=null;}}
  static void DestroyTicket(PassportTicketObject o){if(o==null)return;Destroy(o.GetComponent<Renderer>().sharedMaterial);Destroy(o.gameObject);}
  internal void RefreshTicketLanguage()
  {
   if(textures==null||textures.Chinese==shell.Chinese)return;
   textures.Chinese=shell.Chinese;
   if(Store?.Data==null)return;
   foreach(var entry in placed)
   {
    if(entry.Value==null)continue;
    var record=Store.Data.tickets.FirstOrDefault(t=>t.ticketId==entry.Key);
    var material=entry.Value.GetComponent<Renderer>().sharedMaterial;
    if(record!=null&&material!=null&&material.HasProperty("_BaseMap"))
        textures.BindFaces(material, record, TicketCity(record));
   }
  }
  [ContextMenu("Tickets/Clear and rebuild texture cache")]
  public void ClearTextureCache(){if(!Application.isPlaying)return;foreach(var p in previews)p.texture=null;CancelTemporary();foreach(var v in placed.Values)DestroyTicket(v);placed.Clear();foreach(var pool in rows)foreach(var row in pool)if(row!=null)row.transform.Find("Ticket thumbnail").GetComponent<RawImage>().texture=null;textures.Clear();RestorePlaced();RenderFormal();}
  public void Closed(){CancelTemporary();UpdateEditable();}
  void OnDestroy(){if(previewMaterial!=null){if(Application.isPlaying)Destroy(previewMaterial);else DestroyImmediate(previewMaterial);}if(shell!=null)shell.TemporaryStateCancelled-=CancelTemporary;CancelTemporary();foreach(var v in placed.Values)DestroyTicket(v);placed.Clear();}
 }
}

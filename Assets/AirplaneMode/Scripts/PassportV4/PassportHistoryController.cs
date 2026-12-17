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
namespace AirplaneMode.PassportV4
{
 public sealed class PassportHistoryController:MonoBehaviour
 {
  public PassportShellController shell;
  public PassportFocusRecorder recorder;
  public PassportHistoryGlobe historyGlobe;
  public PassportActivityChart chart;
  public PassportHistoryMap[] maps;
  public Button rowTemplate;
  public Transform recentRoot,archiveRoot,sessionRoot;
  public TMP_Text periodCaption,legacyNotice;
  public Image journeyProgress;
  public float historyRowHeight=66,historyHeadingHeight=38;
  public string selectedJourneyId;
  public string SelectedTicketJourneyId {get;private set;}
  public PassportHistoryReadModel Model {get;private set;}
  public string lastError;
  public int period;
  string revealJourney;string loadedFolder;PassportFocusLedger journal;float nextRefresh;
  readonly List<Button> recentRows=new(),archiveRows=new(),sessionRows=new();
  PassportProfileController Profile=>shell.profile;
  public PassportJourneyHistory Selected=>Model?.Completed.FirstOrDefault(j=>j.id==selectedJourneyId);
  public string HistoryDirectory=>Profile.StorageDirectory;
  public bool RefreshModel()=>EnsureModel();
  bool EnsureModel()
  {
   if(!Profile.EnsureLoaded())return false;string folder=HistoryDirectory;
   try{
    FlightArchiveData v1;
    if(!Profile.useTestStorage&&Profile.archive?.store!=null)v1=Profile.archive.store.Data;
    else{var old=new PassportJsonFile<FlightArchiveData>(Path.Combine(folder,"flight-archive-v1.json"),d=>d.schemaVersion==1&&d.records!=null);if(!old.Load(out v1)){if(old.HasAnyFile)throw new InvalidDataException("Legacy history unreadable");v1=new();}}
    var file=new PassportJsonFile<JourneyStoreData>(Path.Combine(folder,"journeys-v2.json"),d=>d.schemaVersion==2&&d.journeys!=null);if(!file.Load(out var v2)){if(file.HasAnyFile)throw new InvalidDataException("Journey history unreadable");v2=new();}
    PassportFocusData data=null;if(recorder?.Ledger?.File.PathName==Path.Combine(folder,PassportFocusLedger.FileName)){recorder.Checkpoint();data=recorder.Ledger.Data;}else{if(loadedFolder!=folder||journal==null){loadedFolder=folder;journal=new PassportFocusLedger(folder);}if(!journal.Load())throw new InvalidDataException("Focus log unreadable");data=journal.Data;}
    Model=PassportHistoryReadModel.Build(v1,v2,data,Profile.Directory);lastError=null;return true;
   }catch(Exception){lastError="History unavailable. Existing local files were preserved.";return false;}
  }
  public bool HandleAction(PassportNavButton action){if(shell.PreviewEnabled)return false;if(action.group=="Period"){period=Mathf.Clamp(action.value,0,2);RenderFormal();return true;}if(action.name=="Return to Flight Log"){shell.Back();return true;}if(action.name=="View Journey Ticket"){SelectedTicketJourneyId=Selected?.id;shell.Navigate(PassportPage.T01);return true;}if(action.group=="HistoryRoute"){if(Selected!=null)historyGlobe.Present(Model.Completed,Profile.Directory,Selected.id);return true;}return false;}
  void Text(PassportPage page,string name,string value){foreach(var t in shell.pages[(int)page].GetComponentsInChildren<TMP_Text>(true))if(t.name==name)t.text=name=="Cities"?value:shell.Translate(value);}
  static string Pair(PassportJourneyHistory j)=>j==null?"No journey selected":(j.origin??"?")+" → "+(j.destination??"?");
  string Destination(PassportJourneyHistory j)=>Profile.Directory.City(Profile.Directory.Airport(j?.destination))?.name??j?.destination??"";
  string DateLabel(string utc)=>PassportHistoryReadModel.Date(utc)==DateTimeOffset.MinValue?"Date not recorded":PassportHistoryReadModel.Date(utc).LocalDateTime.ToString(shell.Chinese?"yyyy年M月d日":"dd MMM yyyy",shell.TextCulture);
  public void SelectJourney(string id){if(Model?.Completed.Any(j=>j.id==id)!=true)return;selectedJourneyId=id;revealJourney=id;RenderFormal();}

  public bool OpenJourneyArchive(string journeyId)
  {
   if (!RefreshModel()) return false;
   var completed = Model.Completed;
   var chosen = string.IsNullOrEmpty(journeyId) ? completed.FirstOrDefault()
       : completed.FirstOrDefault(j => j.id == journeyId);
   if (chosen == null) return false;
   selectedJourneyId = chosen.id;
   shell.OpenAt(PassportPage.L04);
   // Scroll after OpenAt restores the last position for this page.
   SelectJourney(chosen.id);
   return true;
  }
  public void RenderFormal()
  {
   if(shell.PreviewEnabled){historyGlobe.Hide();return;}bool isHistory=shell.Current<=PassportPage.P01||shell.Current>=PassportPage.L01&&shell.Current<=PassportPage.L05;if(!isHistory){historyGlobe.Hide();return;}
   if(!EnsureModel()){shell.status.text=shell.Translate(lastError);historyGlobe.Hide();return;}nextRefresh=Time.unscaledTime+1;
   var complete=Model.Completed;if(string.IsNullOrEmpty(selectedJourneyId))selectedJourneyId=Profile.RestoredJourneyId;if(Selected==null)selectedJourneyId=complete.FirstOrDefault()?.id;var chosen=Selected;string visited=Model.CityCount(Profile.Directory)+" cities · "+Model.CountryCount(Profile.Directory)+" countries";
   foreach(var page in new[]{PassportPage.P01,PassportPage.L01}){Text(page,"TotalFocus",PassportHistoryReadModel.Duration(Model.TotalFocus));Text(page,"Journeys value",complete.Length.ToString());Text(page,"Cities value",Model.CityCount(Profile.Directory).ToString());Text(page,"Countries value",Model.CountryCount(Profile.Directory).ToString());Text(page,"Virtual km value",Math.Round(complete.Sum(j=>j.distanceKm)).ToString("N0"));}
   var longest=Model.sessions.OrderByDescending(s=>s.seconds).FirstOrDefault();Text(PassportPage.P01,"Longest session",longest==null?"—":PassportHistoryReadModel.Duration(longest.seconds));
   foreach(var page in new[]{PassportPage.L01,PassportPage.L05})Text(page,"Visited",visited);
   foreach(var map in maps)map.Bind(complete,Profile.Directory,selectedJourneyId);
   BuildRecent(complete);BuildArchive(complete);BuildDetail(chosen);BuildStats();
   foreach(var page in new[]{PassportPage.L04,PassportPage.L05}){Text(page,"Selected route",Pair(chosen));Text(page,"Selected date",chosen==null?"":Destination(chosen)+" · "+DateLabel(chosen.completedUtc));Text(page,"Actual time",chosen==null?"—":PassportHistoryReadModel.Duration(chosen.focusSeconds));Text(page,"Status",chosen==null?"Status   —":"Status                         Completed");}
   foreach(var a in shell.pages[(int)PassportPage.L05].GetComponentsInChildren<PassportNavButton>(true))if(a.group=="HistoryRoute")a.GetComponentInChildren<TMP_Text>().text=shell.Translate("Highlight route · "+Pair(chosen));
   foreach(var page in new[]{PassportPage.L03,PassportPage.L04,PassportPage.L05})foreach(var a in shell.pages[(int)page].GetComponentsInChildren<PassportNavButton>(true))if(a.name=="Journey details"||a.name=="View in Globe"||a.name=="View Journey Ticket")a.GetComponent<Button>().interactable=chosen!=null&&a.availablePhase<=shell.implementedPhase;
   if(shell.Current==PassportPage.L05)historyGlobe.Present(complete,Profile.Directory,selectedJourneyId);else historyGlobe.Hide();
   legacyNotice.gameObject.SetActive(Model.LegacySeconds>.01);legacyNotice.text=shell.Translate("Earlier focus: "+PassportHistoryReadModel.Duration(Model.LegacySeconds)+" · dates/session details unavailable");
  }
  Button Row(List<Button> pool,int i,Transform parent,string name,string label,float y,Action action,bool selected=false,bool heading=false){while(pool.Count<=i){var b=Instantiate(rowTemplate,parent);b.gameObject.SetActive(true);pool.Add(b);}var row=pool[i];row.name=name;row.gameObject.SetActive(true);var rect=(RectTransform)row.transform;rect.anchoredPosition=new Vector2(22,-y);rect.sizeDelta=new Vector2(680,heading?historyHeadingHeight:historyRowHeight);row.image.enabled=!heading;row.interactable=action!=null;var nav=row.GetComponent<PassportNavButton>();row.image.material=selected?nav.selectedMaterial:nav.defaultMaterial;var box=row.GetComponent<BoxCollider>();box.enabled=!heading;box.center=new Vector3(340,-rect.sizeDelta.y*.5f,0);box.size=new Vector3(680,rect.sizeDelta.y,6);var text=row.GetComponentInChildren<TMP_Text>(true);text.text=shell.Translate(label);text.richText=false;text.fontSize=heading?22:24;text.color=heading?new Color(.86f,.76f,.60f):new Color(.89f,.93f,.95f);text.rectTransform.sizeDelta=new Vector2(650,rect.sizeDelta.y);row.onClick.RemoveAllListeners();if(action!=null)row.onClick.AddListener(()=>action());return row;}
  static void Trim(List<Button> rows,int count){for(int i=count;i<rows.Count;i++)rows[i].gameObject.SetActive(false);}
  void BuildRecent(PassportJourneyHistory[] rows){int count=Math.Min(3,rows.Length);for(int i=0;i<count;i++){var j=rows[i];Row(recentRows,i,recentRoot,"Recent "+j.id,Pair(j)+"                  "+PassportHistoryReadModel.Duration(j.focusSeconds),462+i*70,()=>{selectedJourneyId=j.id;shell.Navigate(PassportPage.L03);},j.id==selectedJourneyId);}Trim(recentRows,count);}
  void BuildArchive(PassportJourneyHistory[] rows){int slot=0;float y=72,selectedY=0;string month=null;foreach(var j in rows){var date=PassportHistoryReadModel.Date(j.completedUtc);string group=date==DateTimeOffset.MinValue?"DATE NOT RECORDED":date.LocalDateTime.ToString(shell.Chinese?"yyyy年M月":"MMMM yyyy",shell.TextCulture).ToUpperInvariant();if(group!=month){Row(archiveRows,slot++,archiveRoot,"Month "+group,group,y,null,false,true);y+=historyHeadingHeight;month=group;}if(j.id==selectedJourneyId)selectedY=y;Row(archiveRows,slot++,archiveRoot,"Journey "+j.id,Pair(j)+" · "+DateLabel(j.completedUtc),y,()=>SelectJourney(j.id),j.id==selectedJourneyId);y+=historyRowHeight+8;}if(rows.Length==0)Row(archiveRows,slot++,archiveRoot,"Empty history","No completed journeys",112,null,false,true);Trim(archiveRows,slot);var rect=(RectTransform)archiveRoot;rect.sizeDelta=new Vector2(rect.sizeDelta.x,Math.Max(740,y+30));if(revealJourney!=null){var scroll=archiveRoot.GetComponentInParent<ScrollRect>(true);if(scroll!=null){Canvas.ForceUpdateCanvases();rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,Mathf.Clamp(selectedY-80,0,Mathf.Max(0,rect.rect.height-scroll.viewport.rect.height)));scroll.StopMovement();}revealJourney=null;}}
  void BuildDetail(PassportJourneyHistory j){Text(PassportPage.L03,"Pair",Pair(j));Text(PassportPage.L03,"Cities",j==null?"":(Profile.Directory.City(Profile.Directory.Airport(j.origin))?.name??j.origin)+"                         "+Destination(j));Text(PassportPage.L03,"Distance","Virtual distance                 "+(j==null?"—":Math.Round(j.distanceKm).ToString("N0")+" km"));Text(PassportPage.L03,"Reference","Reference flight time           "+(j?.route==null?"Not recorded":PassportHistoryReadModel.Duration(j.route.referenceDurationMinutes*60)));Text(PassportPage.L03,"Total",j==null?"—":PassportHistoryReadModel.Duration(j.focusSeconds));Text(PassportPage.L03,"Count",j==null?"No session details":j.sessions.Count==0?"Legacy record · no session details":j.sessions.Count+" recorded focus sessions");journeyProgress.fillAmount=j?.completed==true?1:0;
   int slot=0;float y=230;if(j!=null)foreach(var s in j.sessions){Row(sessionRows,slot++,sessionRoot,"Session "+s.sessionId,DateLabel(s.startedUtc)+"                  "+PassportHistoryReadModel.Duration(s.seconds),y,null);y+=historyRowHeight;}if(j?.legacySeconds>.01){Row(sessionRows,slot++,sessionRoot,"Legacy detail","Earlier focus: "+PassportHistoryReadModel.Duration(j.legacySeconds)+" · no dated details",y,null,false,true);y+=historyRowHeight;}Trim(sessionRows,slot);var ticket=shell.pages[(int)PassportPage.L03].GetComponentsInChildren<Button>(true).First(b=>b.name=="View Journey Ticket");((RectTransform)ticket.transform).anchoredPosition=new Vector2(22,-Math.Max(438,y+25));var content=(RectTransform)sessionRoot;content.sizeDelta=new Vector2(content.sizeDelta.x,Math.Max(740,y+115));}
  void BuildStats(){var p=Model.Period(period,DateTime.Now);chart.Bind(p.bins);Text(PassportPage.L02,"Period total",PassportHistoryReadModel.Duration(p.total));Text(PassportPage.L02,"Average",PassportHistoryReadModel.Duration(p.average));Text(PassportPage.L02,"Sessions",p.sessions.ToString());periodCaption.text=shell.Chinese?(period==0?"周一   周二   周三   周四   周五   周六   周日":period==1?"日期 1–"+DateTime.DaysInMonth(DateTime.Now.Year,DateTime.Now.Month):"一月  二月  三月  四月  五月  六月  七月  八月  九月  十月  十一月  十二月"):period==0?"MON       TUE       WED       THU       FRI       SAT       SUN":period==1?"Days 1–"+DateTime.DaysInMonth(DateTime.Now.Year,DateTime.Now.Month):"JAN   FEB   MAR   APR   MAY   JUN   JUL   AUG   SEP   OCT   NOV   DEC";
   var longest=Model.sessions.OrderByDescending(s=>s.seconds).FirstOrDefault();Text(PassportPage.L02,"Longest focus session value",longest==null?"—":PassportHistoryReadModel.Duration(longest.seconds));Text(PassportPage.L02,"Record date 0",longest==null?"":DateLabel(longest.startedUtc));var day=Model.days.OrderByDescending(d=>d.Value).FirstOrDefault();Text(PassportPage.L02,"Most focused day value",day.Key==null?"—":PassportHistoryReadModel.Duration(day.Value));Text(PassportPage.L02,"Record date 1",day.Key??"");var distance=Model.Completed.OrderByDescending(j=>j.distanceKm).FirstOrDefault();Text(PassportPage.L02,"Longest journey value",distance==null?"—":Math.Round(distance.distanceKm).ToString("N0")+" km · "+Pair(distance));var duration=Model.Completed.Where(j=>j.route!=null).OrderByDescending(j=>j.route.referenceDurationMinutes).FirstOrDefault();Text(PassportPage.L02,"Longest journey duration value",duration==null?"Not recorded":PassportHistoryReadModel.Duration(duration.route.referenceDurationMinutes*60)+" · Across focus sessions");foreach(var a in shell.pages[(int)PassportPage.L02].GetComponentsInChildren<PassportNavButton>(true))if(a.group=="Period")a.GetComponent<Button>().image.material=a.value==period?a.selectedMaterial:a.defaultMaterial;
  }
  void Update(){if(shell.IsOpen&&!shell.PreviewEnabled&&Time.unscaledTime>=nextRefresh)RenderFormal();}
  public void Closed()=>historyGlobe.Hide();
 }
}


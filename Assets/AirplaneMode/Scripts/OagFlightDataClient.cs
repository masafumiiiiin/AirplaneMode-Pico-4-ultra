using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AirplaneMode.FlightSelection;
using UnityEngine;
namespace AirplaneMode.Flights
{
 public sealed class OagFlightDataClient:MonoBehaviour
 {
  [Header("OAG credentials / OAG 订阅凭据")]
  [Tooltip("Fill Subscription-Key here. Never paste it into logs or screenshots. / 在此填写订阅密钥")]
  public string subscriptionKey="";
  [Header("Query / 查询条件")]
  public string departureAirport="SIN";
  public string arrivalAirport="";
  [Tooltip("YYYY-MM-DD, or OAG supported date/time range. Empty uses today's UTC date. / 空值为UTC当日")]
  public string departureDateTime="";
  [Tooltip("Optional. Leave blank to include overnight/international-date-line arrivals. / 可空，避免排除跨日航班")]
  public string arrivalDateTime="";
  [Range(1,1000)]public int pageSize=10;
  [Range(1,200)]public int maximumPages=100;
  [Tooltip("Exclude marketing codeshares representing the same operated flight. / 排除重复的市场共享航班")]
  public bool operatingFlightsOnly=true;
  [Range(0,15)]public float secondsBetweenPages=7;
  [Range(5,120)]public int timeoutSeconds=30;
  [Range(1,48)]public int cacheHours=24;
  public bool refreshWhenOriginChanges=false;
  [Header("Editor acquisition / 编辑器补采（运行版本禁止联网）")]
  public string[] collectionOrigins={"KUL","PEN"};
  [Range(1,200)] public int collectionRequestBudget=100;
  int requestsRemaining=int.MaxValue;
  [Header("References / 引用")]
  public TextAsset airportDirectory;
  public FlightSelectionPanelController selection;
  [Header("Last result (no credentials) / 最近结果（无凭据）")]
  [TextArea]public string lastResult="Subscription-Key not configured";
  public int loadedRoutes,skippedRecords,loadedPages;
  public int totalRecords,totalPages;
  public int lastHttpStatus,retryAfterSeconds;
  public bool truncated;
  CancellationTokenSource cancellation;int generation;
  public int RequestsSent {get;private set;}
  public bool HasSubscriptionKey=>!string.IsNullOrWhiteSpace(subscriptionKey);
  void OnEnable(){if(selection!=null)selection.SelectionChanged+=OnSelection;}
  void OnDisable(){if(selection!=null)selection.SelectionChanged-=OnSelection;cancellation?.Cancel();}
  void OnSelection(string source)
  {
   if(!Application.isEditor||selection?.dataSettings?.offlineReferenceOnly!=false||source!="origin-panel"||!refreshWhenOriginChanges||!HasSubscriptionKey)return;
   var city=selection.City(selection.draft.originCityId);if(city?.airportIds?.Length>0){departureAirport=city.airportIds[0];FetchNow();}
  }
  [ContextMenu("OAG/Fetch flight instances / 拉取航班")]
  public async void FetchNow(){await FetchAsync();}
  [ContextMenu("OAG/Cancel request / 取消请求")]
  public void Cancel(){cancellation?.Cancel();}
  [ContextMenu("OAG/Build offline library from saved snapshot / 已存快照建立离线库")]
  public void BuildOfflineLibraryMenu(){BuildOfflineLibrary();}
  public bool BuildOfflineLibrary()
  {
   try{
    string folder=Path.Combine(Application.persistentDataPath,"airplane-mode");
    string path=Path.Combine(folder,Path.GetFileName(selection.dataSettings.cacheFileName));
    var snapshot=RouteCatalogValidation.Parse(File.ReadAllText(path));
    var library=OfflineReferenceLibrary.MergeAndBuild(folder,snapshot);
    foreach(string query in snapshot.routes.Select(r=>r.sourceUrlOrDatasetId).Where(s=>s!=null&&s.StartsWith("https://api.oag.com/flight-instances/",StringComparison.Ordinal)).Distinct())
     library=OfflineReferenceLibrary.MergeAndBuild(folder,snapshot,query);
    loadedRoutes=library.routes.Length;lastResult="Offline library: "+loadedRoutes+" airport pairs; "+library.routes.Sum(r=>r.sampleCount)+" observations. No HTTP requests.";
    if(Application.isPlaying)selection.ReloadVerifiedData(null);return true;
   }catch(Exception e){lastResult="Offline build failed ("+e.GetType().Name+"); saved snapshots preserved.";return false;}
  }
  [ContextMenu("OAG/Collect configured origins (Editor only) / 按预算补采出发地")]
  public async void CollectOrigins(){await CollectOriginsAsync();}
  public async Task<bool> CollectOriginsAsync()
  {
   if(!Application.isEditor){lastResult="Network acquisition is Editor-only.";return false;}
   string previous=departureAirport;requestsRemaining=Mathf.Clamp(collectionRequestBudget,1,200);int completed=0;
   try{
    foreach(string origin in (collectionOrigins??Array.Empty<string>()).Where(s=>!string.IsNullOrWhiteSpace(s)).Select(s=>s.Trim().ToUpperInvariant()).Distinct()){
     departureAirport=origin;if(!await FetchAsync())return false;completed++;
     if(requestsRemaining<=0)break;
     await Task.Delay(TimeSpan.FromSeconds(Mathf.Max(7,secondsBetweenPages)));
    }
    lastResult="Offline collection complete: "+completed+" origins, "+loadedRoutes+" reference routes; "+requestsRemaining+" request budget remaining.";return true;
   }finally{departureAirport=previous;requestsRemaining=int.MaxValue;}
  }
  public async Task<bool> FetchAsync()
  {
   if(!Application.isEditor){lastResult="Network acquisition is Editor-only; use the bundled offline library.";return false;}
   if(!HasSubscriptionKey){lastResult="Fill Subscription-Key in this component first. / 请先填写订阅密钥";return false;}
   if(selection==null||airportDirectory==null){lastResult="Selection or airport directory reference missing";return false;}
   cancellation?.Cancel();var tokenSource=new CancellationTokenSource();cancellation=tokenSource;int request=++generation;
   loadedPages=loadedRoutes=skippedRecords=0;truncated=false;lastResult="Fetching OAG…";
   try{
    var directory=RouteCatalogValidation.Parse(airportDirectory.text);
    string from=departureAirport.Trim().ToUpperInvariant(),to=arrivalAirport.Trim().ToUpperInvariant();
    if(from.Length!=3||!from.All(char.IsLetter)||(to.Length!=0&&(to.Length!=3||!to.All(char.IsLetter))))throw new FormatException("Use 3-letter IATA airport codes");
    var parameters=new Dictionary<string,string>{{"DepartureDateTime",string.IsNullOrWhiteSpace(departureDateTime)?DateTime.UtcNow.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture):departureDateTime.Trim()},{"DepartureAirport",from},{"CodeType","IATA,ICAO"},{"version","v2"},{"Limit",Mathf.Clamp(pageSize,1,1000).ToString(CultureInfo.InvariantCulture)},{"FlightType","Scheduled"},{"ServiceType","Passenger"}};
    if(to.Length>0)parameters.Add("ArrivalAirport",to);
    if(operatingFlightsOnly)parameters.Add("Codeshare","Operating");
    if(!string.IsNullOrWhiteSpace(arrivalDateTime))parameters.Add("ArrivalDateTime",arrivalDateTime.Trim());
    var uri=new Uri("https://api.oag.com/flight-instances/?"+string.Join("&",parameters.Select(p=>Uri.EscapeDataString(p.Key)+"="+Uri.EscapeDataString(p.Value))));string sourceUrl=uri.AbsoluteUri;
    string libraryFolder=Path.Combine(Application.persistentDataPath,"airplane-mode");
    var observations=OfflineReferenceLibrary.LoadObservations(Path.Combine(libraryFolder,OfflineReferenceLibrary.ObservationsFile));
    if(observations?.completedQueries?.Contains(sourceUrl)==true){loadedRoutes=OfflineReferenceLibrary.Build(observations.observations).routes.Length;lastResult="Already collected this origin/date/query; no HTTP requests.";return true;}
    string checkpointPath=OagDownloadCheckpoint.FilePath(Path.Combine(Application.persistentDataPath,"airplane-mode"),sourceUrl);
    var checkpoint=OagDownloadCheckpoint.Load(checkpointPath,sourceUrl,DateTime.UtcNow);
    var pages=checkpoint==null?new List<OagPage>():new List<OagPage>(checkpoint.pages);bool complete=checkpoint?.complete==true;
    if(checkpoint!=null&&!complete)uri=OagResponseMapper.ValidatePageUri(checkpoint.nextUrl,uri);
    loadedPages=pages.Count;var visited=new HashSet<string>();int rateRetries=0;
    using(var handler=new HttpClientHandler{AllowAutoRedirect=false})using(var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(timeoutSeconds)}){
     client.DefaultRequestHeaders.Add("Subscription-Key",subscriptionKey.Trim());
     for(int i=pages.Count;!complete&&i<Mathf.Clamp(maximumPages,1,200);i++){
      tokenSource.Token.ThrowIfCancellationRequested();if(!visited.Add(uri.AbsoluteUri))throw new FormatException("Repeated OAG pagination cursor");
      HttpResponseMessage fetched;
      while(true){
       if(requestsRemaining<=0){lastResult="Collection request budget exhausted; checkpoint preserved.";return false;}
       requestsRemaining--;
       RequestsSent++;
       fetched=await client.GetAsync(uri,tokenSource.Token);lastHttpStatus=(int)fetched.StatusCode;
       if(lastHttpStatus!=429)break;
       retryAfterSeconds=(int)Math.Ceiling(fetched.Headers.RetryAfter?.Delta?.TotalSeconds??(fetched.Headers.RetryAfter?.Date?.UtcDateTime-DateTime.UtcNow)?.TotalSeconds??0);
       fetched.Dispose();
       if(retryAfterSeconds<=0||retryAfterSeconds>120||rateRetries>=3){lastResult="OAG HTTP 429; checkpoint preserved at "+loadedPages+" pages. Retry-After="+retryAfterSeconds+" seconds. Retry after the provider's limit resets.";return false;}
       rateRetries++;lastResult="OAG rate limit: waiting "+retryAfterSeconds+" seconds; checkpoint preserved.";
       await Task.Delay(TimeSpan.FromSeconds(retryAfterSeconds+1),tokenSource.Token);
      }
      using(var response=fetched){
       if(!response.IsSuccessStatusCode){lastResult="OAG HTTP "+(int)response.StatusCode+"; previous cache and download checkpoint preserved.";return false;}
       string json=await response.Content.ReadAsStringAsync();if(json.Length>10000000)throw new FormatException("OAG response exceeds configured import size");
       var page=OagResponseMapper.ParsePage(json);pages.Add(page);loadedPages=pages.Count;
       totalRecords=page.paging?.totalCount??0;totalPages=page.paging?.totalPages??0;
       lastResult="Fetching OAG: "+loadedPages+" / "+totalPages+" pages";
       complete=string.IsNullOrWhiteSpace(page.paging?.next);
       string next=complete?null:OagResponseMapper.ValidatePageUri(page.paging.next,uri).AbsoluteUri;
       OagDownloadCheckpoint.Save(checkpointPath,new OagDownloadState{queryUrl=sourceUrl,nextUrl=next,complete=complete,pages=pages.ToArray(),updatedAtUtc=DateTime.UtcNow.ToString("O")});
       if(complete)break;
       uri=new Uri(next);if(i==maximumPages-1)truncated=true;
       if(secondsBetweenPages>0&&!truncated)await Task.Delay(TimeSpan.FromSeconds(secondsBetweenPages),tokenSource.Token);
      }
     }
    }
    tokenSource.Token.ThrowIfCancellationRequested();if(request!=generation)return false;
    if(!complete){truncated=true;lastResult="OAG page cap reached. Increase Maximum Pages; incomplete results were not activated and the checkpoint is preserved.";return false;}
    var data=OagResponseMapper.Convert(pages,directory,DateTime.UtcNow,sourceUrl,cacheHours,out int skipped);skippedRecords=skipped;
    string path=Path.Combine(Application.persistentDataPath,"airplane-mode",Path.GetFileName(selection.dataSettings.cacheFileName));
    // Preserve other previously queried origins until their snapshots expire.
    if(File.Exists(path))try{
     var old=RouteCatalogCache.Load(path,DateTime.UtcNow).Catalog;
     var retained=old.routes.Where(r=>r.originAirportId!=from||(to.Length>0&&r.destinationAirportId!=to));
     data.routes=data.routes.Concat(retained).GroupBy(r=>r.routeId).Select(g=>g.First()).ToArray();
    }catch(InvalidOperationException){}catch(IOException){}
    RouteCatalogCache.Save(path,JsonUtility.ToJson(data),DateTime.UtcNow);
    var library=OfflineReferenceLibrary.MergeAndBuild(libraryFolder,data,sourceUrl);loadedRoutes=library.routes.Length;
    OagDownloadCheckpoint.Clear(checkpointPath);
    if(Application.isPlaying)selection.ReloadVerifiedData(directory.airports.FirstOrDefault(a=>a.airportId==from)?.cityId);
    lastResult="OAG: "+loadedRoutes+" offline reference routes; "+loadedPages+" pages; "+skippedRecords+" skipped.";return true;
   }catch(OperationCanceledException){if(request==generation)lastResult="OAG request cancelled or timed out; previous cache preserved.";return false;}
   catch(Exception error){if(request==generation)lastResult="OAG import failed ("+error.GetType().Name+"); previous cache preserved. Check configuration and response schema.";return false;}
   finally{tokenSource.Dispose();if(request==generation)cancellation=null;}
  }
 }
}

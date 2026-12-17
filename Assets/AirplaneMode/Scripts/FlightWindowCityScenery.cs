using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
namespace AirplaneMode.Cabin
{
 [Serializable] public sealed class OfflineCityEntry
 {public string airportId,kind,resourcePath,attribution;public string groundResource,wallMaterialResource,roofMaterialResource,vertexColoursResource,osmSupplementResourcePath;public double longitude,latitude;public float radiusMetres=2000,originHeight,osmSupplementHeightOffset;}
 [Serializable] public sealed class OfflineCityCatalog {public int schemaVersion;public OfflineCityEntry[] entries;}
 /// <summary>Only local Resources assets. OSM building meshes and pre-baked PLATEAU prefabs; no networking SDK.</summary>
 [DisallowMultipleComponent] public sealed class FlightWindowCityScenery:MonoBehaviour
 {
  [Header("Offline city scenery / 离线城市地景")]
  [FormerlySerializedAs("streamingEnabled")] public bool localSceneryEnabled=true;
  public bool streamingEnabled {get=>localSceneryEnabled;set=>localSceneryEnabled=value;}
  [Range(1000,8000)] public float cityCeiling=5500;
  [Min(100)] public float minimumTerrainClearance=600;
  [Min(0)] public float endpointTravelMetres=8000;
  [Range(0,40)] public float downwardViewDegrees=12;
  [Range(0,31)] public int sceneryLayer=29;
  [Header("Boundary and altitude dissolve / 地景边缘与高度溶解")]
  [Min(1)]public float edgeFadeMetres=800;
  [Min(0)]public float edgeNoiseMetres=160;
  public Vector2 cityFadeAltitude=new Vector2(1800,4200);
  public float RegionOpacity {get;private set;}
  [Header("Continuous ground / 城市外围连续地表")]
  public bool continuousGround=true;
  public Color continuousGroundColor=new Color(.045f,.10f,.055f,1);
  [Min(10000)]public float continuousGroundRadius=60000;
  [Header("Night tint / 城市夜色")]
  public Color nightTint=new Color(.10f,.14f,.23f,1);
  [Header("Night emission / 夜间自发光，仅舷窗地景")]
  public Color buildingEmissionColor=new Color(1f,.67f,.30f,1);
  [Range(0,2)]public float buildingEmissionIntensity=.35f;
  public Color groundEmissionColor=new Color(.12f,.22f,.10f,1);
  [Range(0,.5f)]public float groundEmissionIntensity=.035f;
  [Range(0,1)]public float hndEmissionScale=.18f;
  [Range(0,1)]public float hndGroundEmissionScale=.2f;
  [Header("Attribution / 窗内署名")]
  public Vector4 creditsLocalRect=new Vector4(-.14f,-.20f,.28f,.07f);
  [SerializeField] string endpoint,phase="Hidden",status="Local resources only";
  public string Endpoint=>endpoint;public string Phase=>phase;public string Status=>status;
  public float LoadProgress=>current?.progress??0;
  public int LoadedMeshCount=>current?.renderers.Count??0;
  public int VisibleMeshCount=>current!=null&&current.root.activeSelf?current.renderers.Count:0;
  public bool HadLoadFailure=>current?.failed??false;
  public bool HasVisibleGeometry=>VisibleMeshCount>0;
  public string ColourStatus {get;private set;}="No colour sidecar";
  public string Attribution=>current?.entry.attribution??"";
  public double ActiveLongitude=>current?.entry.longitude??0;public double ActiveLatitude=>current?.entry.latitude??0;
  public Vector3 CameraLocalPosition {get;private set;}
  sealed class Slot
  {
   public MeshRenderer groundRenderer;public OfflineCityEntry entry;public GameObject root;public Coroutine loading;public float progress;public bool failed;
   public List<Renderer> renderers=new List<Renderer>();public List<Mesh> meshes=new List<Mesh>();public Dictionary<Material,Material> emissiveMaterials=new Dictionary<Material,Material>();public List<Color> colours=new List<Color>();public HashSet<Renderer> groundRenderers=new HashSet<Renderer>();
  }
  Slot departure,arrival,current;
  Dictionary<string,OfflineCityEntry> entries;
  readonly Dictionary<Camera,int> masks=new Dictionary<Camera,int>();
  Material[] osmMaterials;Material groundMaterial;MaterialPropertyBlock properties;
  public int LocalAirportCount {get{EnsureCatalog();return entries.Count;}}
  void EnsureCatalog()
  {
   if(entries!=null)return;entries=new Dictionary<string,OfflineCityEntry>(StringComparer.OrdinalIgnoreCase);
   var asset=Resources.Load<TextAsset>("OfflineCities/catalog");
   if(asset==null){status="Local city catalog missing; sky only";return;}
   var catalog=JsonUtility.FromJson<OfflineCityCatalog>(asset.text);
   if(catalog?.schemaVersion!=1||catalog.entries==null){status="Unsupported local catalog; sky only";return;}
   foreach(var row in catalog.entries)if(row!=null&&!string.IsNullOrEmpty(row.airportId)&&!string.IsNullOrEmpty(row.resourcePath)&&!row.resourcePath.Contains("..")&&!row.resourcePath.Contains(":"))entries[row.airportId]=row;
  }
  Material OsmMaterial(int index)
  {
   if(osmMaterials==null){osmMaterials=new Material[2];var colours=new[]{new Color(.63f,.66f,.69f),new Color(.79f,.80f,.82f)};for(int i=0;i<2;i++){osmMaterials[i]=new Material(Shader.Find(i==0?"AirplaneMode/Offline City Sampled Facade":"AirplaneMode/Offline City Sampled Roof")){name="Local OSM "+i};osmMaterials[i].SetColor("_BaseColor",colours[i]);osmMaterials[i].SetFloat("_SampledColourStrength",1);if(i==0)osmMaterials[i].SetTexture("_WindowEmissionMask",Resources.Load<Texture2D>("OfflineCities/Appearance/WindowEmissionMask"));else osmMaterials[i].SetFloat("_Lighting",1);osmMaterials[i].enableInstancing=true;}}
   return osmMaterials[Mathf.Clamp(index,0,1)];
  }
  Slot Prepare(Slot old,string id)
  {
   if(old!=null&&old.entry.airportId==id)return old;Release(old);EnsureCatalog();
   if(!entries.TryGetValue(id,out var entry)){status="No local package for "+id+"; sky only";return null;}
   var slot=new Slot{entry=entry,root=new GameObject("Offline city · "+id+" · "+entry.kind)};slot.root.transform.SetParent(transform,false);slot.root.transform.position=Vector3.zero;slot.root.SetActive(false);
   if(continuousGround){
    groundMaterial??=new Material(Shader.Find("AirplaneMode/Offline City Surface")){name="Window distant continuous ground"};
    float r=continuousGroundRadius;var mesh=new Mesh{name="Continuous exterior ground"};mesh.vertices=new[]{new Vector3(-r,-4,-r),new Vector3(-r,-4,r),new Vector3(r,-4,r),new Vector3(r,-4,-r)};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();slot.meshes.Add(mesh);
    var go=new GameObject("Window-only distant ground",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(slot.root.transform,false);go.layer=sceneryLayer;go.GetComponent<MeshFilter>().sharedMesh=mesh;slot.groundRenderer=go.GetComponent<MeshRenderer>();slot.groundRenderer.renderingLayerMask=FlightWindowAtmosphere.ExteriorRenderingLayer;slot.groundRenderer.sharedMaterial=groundMaterial;slot.groundRenderer.shadowCastingMode=ShadowCastingMode.Off;
   }
   slot.loading=StartCoroutine(Load(slot));return slot;
  }
  IEnumerator Load(Slot slot)
  {
   if(slot.entry.kind=="plateau")
   {
    var request=Resources.LoadAsync<GameObject>(slot.entry.resourcePath);while(!request.isDone){slot.progress=request.progress*20;yield return null;}
    if(request.asset==null){slot.failed=true;yield break;}
    var prefab=Instantiate((GameObject)request.asset,slot.root.transform,false);
    foreach(var t in prefab.GetComponentsInChildren<Transform>(true))t.gameObject.layer=sceneryLayer;
    float lowest=slot.root.transform.position.y;
    foreach(var r in prefab.GetComponentsInChildren<Renderer>(true)){var size=r.bounds.size;if(size.y<4f&&size.x*size.z>400f)slot.groundRenderers.Add(r);AddRenderer(slot,r);lowest=Mathf.Min(lowest,r.bounds.min.y);}
    // PLATEAU uses an elevation datum; keep the distant backdrop below every original surface.
    if(slot.groundRenderer!=null){var point=slot.groundRenderer.transform.position;point.y=lowest+2;slot.groundRenderer.transform.position=point;}
   }
   if(slot.entry.kind!="plateau"||!string.IsNullOrEmpty(slot.entry.osmSupplementResourcePath))
   {
    string resource=slot.entry.kind=="plateau"?slot.entry.osmSupplementResourcePath:slot.entry.resourcePath;
    if(resource.Contains("..")||resource.Contains(":")){slot.failed=true;yield break;}
    yield return LoadOsm(slot,resource);
    if(slot.failed)yield break;
   }
   if(!string.IsNullOrEmpty(slot.entry.groundResource)){var groundRequest=Resources.LoadAsync<GameObject>(slot.entry.groundResource);while(!groundRequest.isDone)yield return null;if(groundRequest.asset==null){slot.failed=true;yield break;}var ground=Instantiate((GameObject)groundRequest.asset,slot.root.transform,false);foreach(var t in ground.GetComponentsInChildren<Transform>(true))t.gameObject.layer=sceneryLayer;foreach(var renderer in ground.GetComponentsInChildren<Renderer>(true)){slot.groundRenderers.Add(renderer);AddRenderer(slot,renderer);}}
   slot.progress=100;slot.loading=null;
  }
  IEnumerator LoadOsm(Slot slot,string resourcePath)
  {
    var wallOverride=string.IsNullOrEmpty(slot.entry.wallMaterialResource)?null:Resources.Load<Material>(slot.entry.wallMaterialResource);
    var roofOverride=string.IsNullOrEmpty(slot.entry.roofMaterialResource)?null:Resources.Load<Material>(slot.entry.roofMaterialResource);
    var request=Resources.LoadAsync<TextAsset>(resourcePath);while(!request.isDone){slot.progress=request.progress*20;yield return null;}
    if(request.asset==null){slot.failed=true;yield break;}
    var asset=(TextAsset)request.asset;var bytes=asset.bytes;Resources.UnloadAsset(asset);
    using(var reader=new BinaryReader(new MemoryStream(bytes)))
    {
     if(new string(reader.ReadChars(4))!="AMOC"||reader.ReadInt32()!=1){slot.failed=true;yield break;}
     int count=reader.ReadInt32();if(count<1||count>4096){slot.failed=true;yield break;}
     var colours=ReadVertexColours(slot.entry.vertexColoursResource,bytes,count);
     for(int i=0;i<count;i++)
     {
      int material=reader.ReadInt32(),vertices=reader.ReadInt32();if(vertices<3||vertices>60000||vertices%3!=0||reader.BaseStream.Length-reader.BaseStream.Position<vertices*12L){slot.failed=true;yield break;}
      var positions=new Vector3[vertices];var indices=new int[vertices];
      for(int v=0;v<vertices;v++){positions[v]=new Vector3(reader.ReadSingle(),reader.ReadSingle()+(slot.entry.kind=="plateau"?slot.entry.osmSupplementHeightOffset:0),reader.ReadSingle());indices[v]=v;}
      var mesh=new Mesh{name=slot.entry.airportId+" local buildings "+i,indexFormat=IndexFormat.UInt32};mesh.vertices=positions;mesh.triangles=indices;if(!string.IsNullOrEmpty(slot.entry.vertexColoursResource))mesh.colors32=colours!=null&&colours[i].Length==vertices?colours[i]:new Color32[vertices];mesh.RecalculateNormals();mesh.RecalculateBounds();{var uv=new Vector2[vertices];for(int v=0;v<vertices;v+=3){var normal=Vector3.Cross(positions[v+1]-positions[v],positions[v+2]-positions[v]).normalized;var tangent=new Vector3(-normal.z,0,normal.x).normalized;for(int k=0;k<3;k++)uv[v+k]=material==1?new Vector2(positions[v+k].x/12,positions[v+k].z/12):new Vector2(Vector3.Dot(positions[v+k],tangent)/3,positions[v+k].y/3);}mesh.uv=uv;mesh.RecalculateTangents();}slot.meshes.Add(mesh);
      var go=new GameObject("OSM mesh "+i,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(slot.root.transform,false);go.layer=sceneryLayer;go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=(material==0?wallOverride:roofOverride)??OsmMaterial(material);AddRenderer(slot,renderer);slot.progress=20+70f*(i+1)/count;yield return null;
     }
    }
  }
  Color32[][] ReadVertexColours(string resource,byte[] geometry,int meshCount)
  {
   if(string.IsNullOrEmpty(resource))return null;
   TextAsset asset=null;
   try
   {
    if(resource.Contains("..")||resource.Contains(":"))throw new InvalidDataException("Invalid colour path");
    asset=Resources.Load<TextAsset>(resource);if(asset==null)throw new InvalidDataException("Colour asset missing");
    using(var reader=new BinaryReader(new MemoryStream(asset.bytes)))
    {
     if(new string(reader.ReadChars(4))!="AMCL"||reader.ReadInt32()!=1)throw new InvalidDataException("Colour header");
     var expected=reader.ReadBytes(32);byte[] actual;using(var hash=System.Security.Cryptography.SHA256.Create())actual=hash.ComputeHash(geometry);
     if(expected.Length!=actual.Length)throw new InvalidDataException("Colour hash length");for(int i=0;i<actual.Length;i++)if(actual[i]!=expected[i])throw new InvalidDataException("Colour geometry mismatch");
     if(reader.ReadInt32()!=meshCount)throw new InvalidDataException("Colour mesh count");var result=new Color32[meshCount][];
     using(var meshes=new BinaryReader(new MemoryStream(geometry)))
     {
      meshes.BaseStream.Position=12;
      for(int i=0;i<meshCount;i++){meshes.ReadInt32();int vertices=meshes.ReadInt32();if(vertices<3||vertices>60000||reader.ReadInt32()!=vertices||reader.BaseStream.Length-reader.BaseStream.Position<vertices*4L)throw new InvalidDataException("Colour vertex count");meshes.BaseStream.Position+=vertices*12L;result[i]=new Color32[vertices];for(int v=0;v<vertices;v++)result[i][v]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());}
     }
     if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Colour trailing data");ColourStatus="Verified local vertex colours";return result;
    }
   }
   catch(System.Exception e){ColourStatus="Original colour fallback: "+e.Message;Debug.LogWarning(ColourStatus);return null;}
   finally{if(asset!=null)Resources.UnloadAsset(asset);}
  }
  void AddRenderer(Slot slot,Renderer renderer)
  {
   renderer.renderingLayerMask = FlightWindowAtmosphere.ExteriorRenderingLayer;
   // PLATEAU uses URP Lit. Clone its shared materials so enabling emission never changes imported assets.
   if(renderer!=slot.groundRenderer)
   {
    var originals=renderer.sharedMaterials;bool changed=false;
    for(int i=0;i<originals.Length;i++)
    {
     var original=originals[i];if(original==null||original.shader==null||!original.HasProperty("_EmissionColor")||original.shader.name!="Universal Render Pipeline/Lit")continue;
     if(!slot.emissiveMaterials.TryGetValue(original,out var copy)){copy=new Material(original){name=original.name+" (window night emission)"};copy.EnableKeyword("_EMISSION");slot.emissiveMaterials.Add(original,copy);}
     originals[i]=copy;changed=true;
    }
    if(changed)renderer.sharedMaterials=originals;
   }
   renderer.shadowCastingMode=renderer.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount==4?ShadowCastingMode.Off:ShadowCastingMode.On;renderer.receiveShadows=true;slot.renderers.Add(renderer);slot.colours.Add(renderer.sharedMaterial.HasProperty("_BaseColor")?renderer.sharedMaterial.GetColor("_BaseColor"):Color.white);}
  void Release(Slot slot)
  {if(slot==null)return;if(slot.loading!=null)StopCoroutine(slot.loading);foreach(var mesh in slot.meshes)if(mesh!=null)Destroy(mesh);foreach(var material in slot.emissiveMaterials.Values)if(material!=null)Destroy(material);if(slot.root!=null)Destroy(slot.root);}
  public void Hide(){RegionOpacity=0;if(departure!=null)departure.root.SetActive(false);if(arrival!=null)arrival.root.SetActive(false);current=null;phase="Hidden";}
  static double Bearing(double latA,double lonA,double latB,double lonB){double a=latA*Math.PI/180,b=latB*Math.PI/180,d=(lonB-lonA)*Math.PI/180;return Math.Atan2(Math.Sin(d)*Math.Cos(b),Math.Cos(a)*Math.Sin(b)-Math.Sin(a)*Math.Cos(b)*Math.Cos(d))*180/Math.PI;}
  public void UpdateFlight(Camera camera,bool visible,string fromId,double fromLon,double fromLat,string toId,double toLon,double toLat,float progress,float altitude,float ascent,float descent,float daylight)
  {
   if(!visible||!localSceneryEnabled){Hide();return;}
   foreach(var other in Camera.allCameras)if(other!=camera&&!masks.ContainsKey(other)){masks.Add(other,other.cullingMask);other.cullingMask&=~(1<<sceneryLayer);}camera.cullingMask|=1<<sceneryLayer;
   bool landing=progress>.5f,low=altitude<cityCeiling&&(progress<ascent||progress>1-descent);
   if(!low){Hide();phase="Cruise clouds";status="Offline city hidden above ceiling";return;}
   if(landing)arrival=Prepare(arrival,toId);else departure=Prepare(departure,fromId);current=landing?arrival:departure;
   if(departure!=null)departure.root.SetActive(departure==current);if(arrival!=null)arrival.root.SetActive(arrival==current);if(current==null){endpoint=landing?toId:fromId;phase="No local package";return;}
   endpoint=current.entry.airportId;phase=landing?"Arrival city":"Departure city";
   float part=landing?Mathf.Clamp01((1-progress)/Mathf.Max(.001f,descent)):Mathf.Clamp01(progress/Mathf.Max(.001f,ascent));
   double heading=landing?(Bearing(toLat,toLon,fromLat,fromLon)+180)%360:Bearing(fromLat,fromLon,toLat,toLon);
   float travel=Mathf.Min(endpointTravelMetres,current.entry.radiusMetres*.65f)*part*(landing?-1:1);
   var offset=Quaternion.Euler(0,(float)heading,0)*Vector3.forward*travel;CameraLocalPosition=new Vector3(offset.x,Mathf.Max(minimumTerrainClearance,altitude),offset.z);camera.transform.position=current.root.transform.TransformPoint(CameraLocalPosition);
   camera.transform.rotation=Quaternion.Euler(0,(float)heading,0)*camera.transform.rotation*Quaternion.Euler(downwardViewDegrees,0,0);
   RegionOpacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(cityFadeAltitude.x,Mathf.Max(cityFadeAltitude.x+1,cityFadeAltitude.y),altitude));
   var center=current.root.transform.position;float radius=current.entry.radiusMetres;var bounds=new Vector4(center.x-radius,center.x+radius,center.z-radius,center.z+radius);
   properties??=new MaterialPropertyBlock();var tint=Color.Lerp(nightTint,Color.white,daylight);float night=Mathf.Clamp01(1-daylight);bool isHnd=string.Equals(current.entry.airportId,"HND",StringComparison.OrdinalIgnoreCase);if(isHnd)night*=hndEmissionScale;float groundNight=night*(isHnd?hndGroundEmissionScale:1);
   for(int i=0;i<current.renderers.Count;i++){var r=current.renderers[i];r.GetPropertyBlock(properties);properties.SetColor("_BaseColor",current.colours[i]*tint);properties.SetColor("_SampledColourTint",tint);
    bool isGround=current.groundRenderers.Contains(r);
    Color emission=(isGround?groundEmissionColor*groundEmissionIntensity*groundNight:buildingEmissionColor*buildingEmissionIntensity*night);
    properties.SetColor("_NightEmissionColor",emission);
    properties.SetFloat("_NightEmissionStrength",1);
    properties.SetColor("_EmissionColor",emission);properties.SetColor("_BoundaryGroundColor",continuousGround?continuousGroundColor*tint:Color.clear);properties.SetVector("_CityBounds",bounds);properties.SetFloat("_EdgeFadeMetres",edgeFadeMetres);properties.SetFloat("_EdgeNoiseMetres",edgeNoiseMetres);properties.SetFloat("_RegionVisibility",RegionOpacity);r.SetPropertyBlock(properties);}
   if(current.groundRenderer!=null){var g=current.groundRenderer;g.enabled=continuousGround;g.GetPropertyBlock(properties);properties.SetColor("_BaseColor",continuousGroundColor*tint);properties.SetColor("_NightEmissionColor",groundEmissionColor*groundEmissionIntensity*groundNight);properties.SetFloat("_NightEmissionStrength",1);float far=continuousGroundRadius;properties.SetVector("_CityBounds",new Vector4(center.x-far,center.x+far,center.z-far,center.z+far));properties.SetFloat("_EdgeFadeMetres",far*.2f);properties.SetFloat("_EdgeNoiseMetres",0);properties.SetFloat("_RegionVisibility",RegionOpacity);g.SetPropertyBlock(properties);}
   status=current.failed?"Local package failed; no network fallback":current.progress>=100?"Local "+current.entry.kind+" package loaded":"Loading local package";
  }
  void OnDisable(){Hide();foreach(var pair in masks)if(pair.Key!=null)pair.Key.cullingMask=pair.Value;masks.Clear();}
  void OnDestroy(){if(groundMaterial!=null)Destroy(groundMaterial);Release(departure);Release(arrival);if(osmMaterials!=null)foreach(var m in osmMaterials)if(m!=null)Destroy(m);}
 }
}





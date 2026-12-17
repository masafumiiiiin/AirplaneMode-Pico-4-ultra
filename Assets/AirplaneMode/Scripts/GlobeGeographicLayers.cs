using System;
using System.Collections.Generic;
using System.Linq;
using AirplaneMode.FlightSelection;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirplaneMode.Flights
{
    [Serializable] public sealed class GlobeCountryData {public string id,name,continent;public double latitude,longitude;}
    [Serializable] public sealed class GlobeBoundaryData {public string countryId;public Vector2[] points;}
    [Serializable] public sealed class GlobeGeographyData {public string sourceName,sourceUrl,retrievedAtUtc,sourceSha256;public GlobeCountryData[] countries;public GlobeBoundaryData[] boundaries;}
    public sealed class GlobeGeographicLayers:MonoBehaviour
    {
        public FlightSelectionGlobeAdapter globe;
        public TextAsset geographyJson;
        public Shader boundaryShader;
        public MeshFilter[] surfaceVisuals;
        public Color boundaryColor=new(.20f,.72f,.9f,.55f);
        [Range(.0001f,.002f)]public float boundaryWidth=.0007f;
        [Range(.002f,.012f)]public float boundarySurfaceOffset=.006f;
        public float countryFontSize=18,continentFontSize=26;
        public int countryLabelBudget=12;
        public float labelFadeSeconds=.15f;
        public GlobeGeographyData Data {get;private set;}
        public int VisibleCountryLabels {get;private set;}
        readonly List<GeoLabel> labels=new();
        readonly List<Rect> occupied=new();
        readonly List<Mesh> ownedMeshes=new();
        readonly List<Mesh> sourceMeshes=new();
        readonly List<Vector3[]> originals=new();
        readonly List<Vector3[]> deformed=new();
        Mesh borderMesh;Material borderMaterial;
        Vector3 lastAxis;float lastZoom=-1,nextBuild,lastWidth=-1,lastOffset=-1;
        sealed class GeoLabel {public TMP_Text text;public Vector3 position;public bool continent;public string id;}
        void Start()
        {
            if(globe==null||geographyJson==null)return;
            Data=JsonUtility.FromJson<GlobeGeographyData>(geographyJson.text);
            foreach(var visual in surfaceVisuals)
            {
                sourceMeshes.Add(visual.sharedMesh);
                var mesh=RefineSphere(visual.sharedMesh,2);mesh.name="Runtime spherical lens · "+visual.name;
                ownedMeshes.Add(mesh);originals.Add(mesh.vertices);deformed.Add(new Vector3[mesh.vertexCount]);visual.sharedMesh=mesh;
            }
            var go=new GameObject("Natural Earth boundaries · combined mesh",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);
            borderMesh=new Mesh{name="Natural Earth boundary ribbons",indexFormat=IndexFormat.UInt32};go.GetComponent<MeshFilter>().sharedMesh=borderMesh;
            borderMaterial=new Material(boundaryShader!=null?boundaryShader:Shader.Find("AirplaneMode/Globe Geographic Lines"));borderMaterial.SetColor("_BaseColor",boundaryColor);go.GetComponent<MeshRenderer>().sharedMaterial=borderMaterial;
            foreach(var country in Data.countries)AddLabel(country.id,country.name,country.latitude,country.longitude,false);
            AddLabel("Asia","ASIA",34,90,true);AddLabel("Europe","EUROPE",52,18,true);AddLabel("Africa","AFRICA",3,20,true);AddLabel("Americas","AMERICAS",15,-92,true);AddLabel("Oceania","OCEANIA",-25,135,true);
        }
        static Mesh RefineSphere(Mesh source,int levels)
        {
            var vertices=new List<Vector3>(source.vertices);var uv=new List<Vector2>(source.uv);var triangles=source.triangles;
            for(int level=0;level<levels;level++)
            {
                var edges=new Dictionary<long,int>();var next=new List<int>(triangles.Length*4);
                int Mid(int a,int b)
                {
                    long key=((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);if(edges.TryGetValue(key,out int found))return found;
                    int index=vertices.Count;vertices.Add((vertices[a]+vertices[b]).normalized*((vertices[a].magnitude+vertices[b].magnitude)*.5f));uv.Add((uv[a]+uv[b])*.5f);edges.Add(key,index);return index;
                }
                for(int i=0;i<triangles.Length;i+=3)
                {
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2],ab=Mid(a,b),bc=Mid(b,c),ca=Mid(c,a);
                    next.AddRange(new[]{a,ab,ca,ab,b,bc,ca,bc,c,ab,bc,ca});
                }
                triangles=next.ToArray();
            }
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void AddLabel(string id,string name,double lat,double lon,bool continent)
        {
            var go=new GameObject((continent?"Continent · ":"Country · ")+id,typeof(RectTransform),typeof(Canvas));go.transform.SetParent(transform,false);go.transform.localScale=Vector3.one*.00048f;
            ((RectTransform)go.transform).sizeDelta=new Vector2(210,36);go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var child=new GameObject("Name",typeof(RectTransform),typeof(TextMeshProUGUI));child.transform.SetParent(go.transform,false);((RectTransform)child.transform).sizeDelta=new Vector2(210,36);
            var text=child.GetComponent<TextMeshProUGUI>();text.font=globe.font;text.text=name;text.fontSize=continent?continentFontSize:countryFontSize;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.color=new Color(.64f,.85f,.95f,0);
            labels.Add(new GeoLabel{text=text,position=GlobeGeometry.Surface(lat,lon)*(globe.surfaceRadius+.007f),continent=continent,id=id});
        }
        void LateUpdate()
        {
            if(Data==null||Camera.main==null)return;
            var axis=globe.LensAxis;
            borderMaterial.SetColor("_BaseColor",boundaryColor);
            if(Time.unscaledTime>=nextBuild&&(Mathf.Abs(lastZoom-globe.logicalZoom)>.005f||Vector3.Angle(lastAxis,axis)>.4f||lastWidth!=boundaryWidth||lastOffset!=boundarySurfaceOffset))
            {
                nextBuild=Time.unscaledTime+.05f;lastZoom=globe.logicalZoom;lastAxis=axis;lastWidth=boundaryWidth;lastOffset=boundarySurfaceOffset;
                for(int i=0;i<ownedMeshes.Count;i++)
                {
                    for(int j=0;j<originals[i].Length;j++)
                    {
                        var world=surfaceVisuals[i].transform.TransformPoint(originals[i][j]);
                        var local=transform.InverseTransformPoint(world);
                        deformed[i][j]=surfaceVisuals[i].transform.InverseTransformPoint(transform.TransformPoint(globe.Project(local)));
                    }
                    ownedMeshes[i].vertices=deformed[i];ownedMeshes[i].RecalculateNormals();ownedMeshes[i].RecalculateBounds();
                }
                RebuildBorders();
            }
            occupied.Clear();occupied.AddRange(globe.OccupiedLabelAreas);VisibleCountryLabels=0;
            foreach(var label in labels.OrderByDescending(l=>Vector3.Dot(globe.Project(l.position).normalized,axis)))
            {
                var root=label.text.transform.parent;var point=globe.Project(label.position);root.localPosition=point;root.localRotation=GlobeGeometry.TangentLabelRotation(point);
                root.localScale=Vector3.one*.00048f*globe.LabelScale(Camera.main,root.position);
                label.text.fontSize=label.continent?continentFontSize:countryFontSize;
                bool front=Vector3.Dot(root.position-transform.position,Camera.main.transform.position-root.position)>0;
                bool wanted=label.continent?globe.Detail==GlobeDetailLevel.Global:globe.Detail!=GlobeDetailLevel.Global;
                var screen=Camera.main.WorldToScreenPoint(root.position);var area=new Rect(screen.x-55,screen.y-10,110,20);
                bool overlap=occupied.Any(r=>r.Overlaps(area));
                bool visible=front&&screen.z>0&&wanted&&!overlap&&(label.continent||VisibleCountryLabels<countryLabelBudget);
                if(visible){occupied.Add(area);if(!label.continent)VisibleCountryLabels++;}
                var color=label.text.color;color.a=Mathf.MoveTowards(color.a,visible?.85f:0,Time.unscaledDeltaTime/Mathf.Max(.01f,labelFadeSeconds));label.text.color=color;
                label.text.GetComponentInParent<Canvas>().enabled=color.a>.001f;
            }
        }
        void RebuildBorders()
        {
            var vertices=new List<Vector3>();var indices=new List<int>();
            foreach(var boundary in Data.boundaries)
                for(int i=1;i<boundary.points.Length;i++)
                {
                    var a=boundary.points[i-1];var b=boundary.points[i];
                    var p=globe.Project(GlobeGeometry.Surface(a.y,a.x)*(globe.surfaceRadius+boundarySurfaceOffset));
                    var q=globe.Project(GlobeGeometry.Surface(b.y,b.x)*(globe.surfaceRadius+boundarySurfaceOffset));
                    var side=Vector3.Cross((p+q).normalized,q-p).normalized*boundaryWidth*.5f;
                    int n=vertices.Count;vertices.Add(p-side);vertices.Add(p+side);vertices.Add(q+side);vertices.Add(q-side);
                    indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
                }
            borderMesh.Clear();borderMesh.SetVertices(vertices);borderMesh.SetTriangles(indices,0);borderMesh.RecalculateBounds();
        }
        void OnDestroy(){for(int i=0;i<ownedMeshes.Count;i++){if(surfaceVisuals[i]!=null&&surfaceVisuals[i].sharedMesh==ownedMeshes[i])surfaceVisuals[i].sharedMesh=sourceMeshes[i];Destroy(ownedMeshes[i]);}if(borderMesh!=null)Destroy(borderMesh);if(borderMaterial!=null)Destroy(borderMaterial);}
    }
}

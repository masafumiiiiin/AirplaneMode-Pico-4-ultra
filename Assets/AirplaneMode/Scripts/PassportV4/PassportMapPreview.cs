using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.Flights;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.PassportV4
{
 // Editor fixture only: Natural Earth outlines and known airport coordinates, never user history.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class PassportMapPreview:MaskableGraphic
 {
  public TextAsset geography;
  public bool singleRoute;
  public Color coastColor=new(.27f,.45f,.55f,1),routeColor=new(.86f,.76f,.60f,1);
  GlobeGeographyData data;
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();if(geography==null)return;data??=JsonUtility.FromJson<GlobeGeographyData>(geography.text);foreach(var boundary in data.boundaries)for(int i=1;i<boundary.points.Length;i++){var a=boundary.points[i-1];var b=boundary.points[i];if(Mathf.Abs(a.x-b.x)>180)continue;Line(vh,Point(a),Point(b),.85f,coastColor);}
   Vector2[] airports={new(103.992f,1.364f),new(139.78f,35.55f),new(-.454f,51.47f),new(2.55f,49.009f),new(151.17f,-33.94f)};
   int routes=singleRoute?1:4;for(int j=0;j<routes;j++){var a=airports[j==3?0:j];var b=airports[j==3?4:j+1];Vector3 from=GlobeGeometry.Surface(a.y,a.x),to=GlobeGeometry.Surface(b.y,b.x);Vector2 last=Point(a);for(int i=1;i<=64;i++){var v=Vector3.Slerp(from,to,i/64f).normalized;var ll=new Vector2(Mathf.Atan2(v.x,-v.z)*Mathf.Rad2Deg,Mathf.Asin(v.y)*Mathf.Rad2Deg);var next=Point(ll);if(Mathf.Abs(next.x-last.x)<rectTransform.rect.width*.5f)Line(vh,last,next,2,routeColor);last=next;}Dot(vh,Point(a));Dot(vh,Point(b));}
  }
  Vector2 Point(Vector2 lonlat)=>new((lonlat.x+180)/360*rectTransform.rect.width,(-lonlat.y+90)/180*-rectTransform.rect.height);
  void Dot(VertexHelper vh,Vector2 c){for(int i=0;i<12;i++){float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;Triangle(vh,c,c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*3,c+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*3,routeColor);}}
  void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color col){var p=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Triangle(vh,a-p,a+p,b+p,col);Triangle(vh,a-p,b+p,b-p,col);}
  void Triangle(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Color col){int n=vh.currentVertCount;vh.AddVert(a,col,Vector2.zero);vh.AddVert(b,col,Vector2.zero);vh.AddVert(c,col,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
 }
}

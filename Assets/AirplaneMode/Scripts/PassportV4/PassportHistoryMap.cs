using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using AirplaneMode.FlightSelection;
using AirplaneMode.Flights;
namespace AirplaneMode.PassportV4
{
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class PassportHistoryMap:MaskableGraphic,IPointerClickHandler
 {
  public TextAsset geography;
  public Color coastline=new(.27f,.45f,.55f,1),routeColor=new(.56f,.67f,.7f,.7f),selectedColor=new(.86f,.76f,.60f,1);
  [Min(1)]public float routeWidth=1.5f,selectedWidth=3,clickRadius=14;
  public PassportHistoryController owner;
  public bool singleRoute;
  GlobeGeographyData data;IReadOnlyList<PassportJourneyHistory> journeys=Array.Empty<PassportJourneyHistory>();PassportAirportDirectory directory;string selected;
  readonly List<(string id,Vector2 a,Vector2 b)> hits=new();
  public void Bind(IReadOnlyList<PassportJourneyHistory> rows,PassportAirportDirectory d,string id){journeys=rows;directory=d;selected=id;SetVerticesDirty();}
  Vector2 Point(Vector2 ll){var r=rectTransform.rect;return new(r.xMin+(ll.x+180)/360*r.width,r.yMax-(90-ll.y)/180*r.height);}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();hits.Clear();if(geography!=null){data??=JsonUtility.FromJson<GlobeGeographyData>(geography.text);int coastPoints=data.boundaries.Sum(b=>b.points.Length);int stride=Math.Max(1,(int)Math.Ceiling(coastPoints/2800d));foreach(var border in data.boundaries)for(int i=stride;i<border.points.Length;i+=stride)if(Mathf.Abs(border.points[i].x-border.points[Math.Max(0,i-stride)].x)<180)Line(vh,Point(border.points[Math.Max(0,i-stride)]),Point(border.points[i]),.7f,coastline);}
   if(directory==null)return;int sampleCount=Math.Clamp(4600/Math.Max(1,journeys.Count),4,64);foreach(var row in journeys){if(singleRoute&&row.id!=selected)continue;var a=directory.Airport(row.origin);var b=directory.Airport(row.destination);if(a==null||b==null)continue;Vector3 from=GlobeGeometry.Surface(a.latitude,a.longitude),to=GlobeGeometry.Surface(b.latitude,b.longitude);Vector2 previous=Point(new Vector2((float)a.longitude,(float)a.latitude));Color color=row.id==selected?selectedColor:routeColor;for(int i=1;i<=sampleCount;i++){var v=GlobeGeometry.Arc(from,to,i/(float)sampleCount,1,0).normalized;var point=Point(new Vector2(Mathf.Atan2(v.x,-v.z)*Mathf.Rad2Deg,Mathf.Asin(v.y)*Mathf.Rad2Deg));if(Mathf.Abs(point.x-previous.x)<rectTransform.rect.width*.5){Line(vh,previous,point,row.id==selected?selectedWidth:routeWidth,color);hits.Add((row.id,previous,point));}previous=point;}Dot(vh,Point(new Vector2((float)a.longitude,(float)a.latitude)),color);Dot(vh,Point(new Vector2((float)b.longitude,(float)b.latitude)),color);}
  }
  public void OnPointerClick(PointerEventData e){if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var p))return;SelectAtLocal(p);}
  public void SelectAtLocal(Vector2 p){float nearest=clickRadius;string id=null;foreach(var hit in hits){var d=hit.b-hit.a;float t=d.sqrMagnitude<.001f?0:Mathf.Clamp01(Vector2.Dot(p-hit.a,d)/d.sqrMagnitude);float distance=Vector2.Distance(p,hit.a+d*t);if(distance<nearest){nearest=distance;id=hit.id;}}if(id!=null)owner.SelectJourney(id);}
  void Dot(VertexHelper vh,Vector2 p,Color color){int count=journeys.Count>100?4:12;for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;Triangle(vh,p,p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*3,p+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*3,color);}}
  void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color){var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Triangle(vh,a-n,a+n,b+n,color);Triangle(vh,a-n,b+n,b-n,color);}
  void Triangle(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Color color){int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
 }
}



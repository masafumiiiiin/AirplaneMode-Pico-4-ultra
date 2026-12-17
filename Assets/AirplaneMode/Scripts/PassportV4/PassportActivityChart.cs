using System;
using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.PassportV4
{
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class PassportActivityChart:MaskableGraphic
 {
  public Color emphasis=new(.86f,.76f,.60f,1),gridColor=new(.42f,.57f,.65f,.35f);
  public double[] values=Array.Empty<double>();
  public void Bind(double[] bins){values=bins;SetVerticesDirty();}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();var r=rectTransform.rect;for(int i=0;i<4;i++){float y=r.yMin+i*r.height/3;Quad(vh,new(r.xMin,y),new(r.xMax,y+1),gridColor);}double max=0;foreach(double v in values)max=Math.Max(max,v);for(int i=0;i<values.Length;i++){float slot=r.width/Math.Max(1,values.Length),width=slot*.7f,x=r.xMin+i*slot+slot*.15f,h=max<=0?0:(float)(values[i]/max)*r.height*.88f;if(h>0)Quad(vh,new(x,r.yMin),new(x+width,r.yMin+h),values[i]==max?emphasis:color);}}
  void Quad(VertexHelper vh,Vector2 a,Vector2 b,Color c){int n=vh.currentVertCount;vh.AddVert(a,c,Vector2.zero);vh.AddVert(new(a.x,b.y),c,Vector2.zero);vh.AddVert(b,c,Vector2.zero);vh.AddVert(new(b.x,a.y),c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
 }
}

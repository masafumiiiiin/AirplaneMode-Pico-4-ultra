using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.PassportV4
{
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class PassportChartPreview:MaskableGraphic
 {
  public Color emphasis=new(.86f,.76f,.60f,1);
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float w=rectTransform.rect.width,h=rectTransform.rect.height;float[] values={.34f,.52f,.17f,.72f,.57f,.22f,.40f};for(int i=0;i<7;i++){float x=14+i*w/7,y=-h,width=w/7-20,height=values[i]*h;Quad(vh,new(x,y),new(x+width,y+height),i==3?emphasis:color);} }
  void Quad(VertexHelper vh,Vector2 a,Vector2 b,Color col){int n=vh.currentVertCount;foreach(var p in new[]{a,new Vector2(a.x,b.y),b,new Vector2(b.x,a.y)})vh.AddVert(p,col,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
 }
}

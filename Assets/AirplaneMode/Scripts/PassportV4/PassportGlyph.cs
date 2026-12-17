using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.PassportV4
{
 public enum PassportGlyphKind { Profile,Log,Ticket,Settings,Back,Check,Plane }
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class PassportGlyph:MaskableGraphic
 {
  public PassportGlyphKind kind;
  string IconName=>kind switch{PassportGlyphKind.Profile=>"user",PassportGlyphKind.Log=>"chart",PassportGlyphKind.Ticket=>"ticket",PassportGlyphKind.Settings=>"setting",PassportGlyphKind.Back=>"left",PassportGlyphKind.Check=>"check",_=>"airplane"};
  public override Texture mainTexture=>AirplaneMode.UI.IconParkImages.Texture(IconName)??base.mainTexture;
  protected override void OnPopulateMesh(VertexHelper vh){if(AirplaneMode.UI.IconParkImages.Populate(vh,rectTransform.rect,color,IconName))return;vh.Clear();float s=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.40f;
   if(kind==PassportGlyphKind.Profile){Circle(vh,new Vector2(0,s*.4f),s*.35f);Line(vh,new(-s*.8f,-s*.8f),new(-s*.6f,-s*.25f));Line(vh,new(-s*.6f,-s*.25f),new(s*.6f,-s*.25f));Line(vh,new(s*.6f,-s*.25f),new(s*.8f,-s*.8f));}
   else if(kind==PassportGlyphKind.Back){Line(vh,new(s*.4f,s),new(-s*.4f,0));Line(vh,new(-s*.4f,0),new(s*.4f,-s));}
   else if(kind==PassportGlyphKind.Check){Line(vh,new(-s,0),new(-s*.2f,-s*.65f));Line(vh,new(-s*.2f,-s*.65f),new(s,s*.8f));}
   else if(kind==PassportGlyphKind.Settings){Circle(vh,Vector2.zero,s*.48f);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));Line(vh,d*s*.68f,d*s);}}
   else if(kind==PassportGlyphKind.Ticket){Vector2[] p={new(-s,-s*.6f),new(s,-s*.6f),new(s,s*.6f),new(-s,s*.6f)};for(int i=0;i<4;i++)Line(vh,p[i],p[(i+1)%4]);Line(vh,new(s*.35f,-s*.6f),new(s*.35f,s*.6f));}
   else if(kind==PassportGlyphKind.Log){Line(vh,new(-s,-s),new(s,-s));Line(vh,new(-s,-s),new(-s,s));Line(vh,new(-s*.65f,-s*.45f),new(-s*.1f,s*.4f));Line(vh,new(-s*.1f,s*.4f),new(s*.2f,s*.1f));Line(vh,new(s*.2f,s*.1f),new(s*.85f,s*.85f));}
   else {Line(vh,new(0,-s),new(0,s));Line(vh,new(-s,-s*.2f),new(0,s*.45f));Line(vh,new(s,-s*.2f),new(0,s*.45f));Line(vh,new(-s*.4f,-s*.85f),new(0,-s*.55f));Line(vh,new(s*.4f,-s*.85f),new(0,-s*.55f));}
  }
  void Circle(VertexHelper vh,Vector2 c,float r){for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Line(vh,c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,c+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r);}}
  void Line(VertexHelper vh,Vector2 a,Vector2 b){var p=new Vector2(-(b-a).y,(b-a).x).normalized*1.25f;int n=vh.currentVertCount;foreach(var v in new[]{a-p,a+p,b+p,b-p})vh.AddVert(v+rectTransform.rect.center,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
 }
}

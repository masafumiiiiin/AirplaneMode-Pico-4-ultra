using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;
namespace AirplaneMode.PassportV4 {
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class PassportAvatarPortrait:MaskableGraphic
 {
  public Sprite sprite;
  public override Texture mainTexture=>sprite!=null?sprite.texture:Texture2D.whiteTexture;
  public void Set(Sprite image){sprite=image;enabled=image!=null;SetAllDirty();}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();var rect=rectTransform.rect;Vector2 center=rect.center;float radius=Mathf.Min(rect.width,rect.height)*.5f;Vector4 uv=sprite!=null?DataUtility.GetOuterUV(sprite):new Vector4(0,0,1,1);Vector2 uc=new((uv.x+uv.z)*.5f,(uv.y+uv.w)*.5f);vh.AddVert(center,color,uc);for(int i=0;i<=48;i++){float t=i*Mathf.PI*2/48;Vector2 d=new(Mathf.Cos(t),Mathf.Sin(t));vh.AddVert(center+d*radius,color,new Vector2(uc.x+d.x*(uv.z-uv.x)*.5f,uc.y+d.y*(uv.w-uv.y)*.5f));if(i>0)vh.AddTriangle(0,i,i+1);}}
 }
}


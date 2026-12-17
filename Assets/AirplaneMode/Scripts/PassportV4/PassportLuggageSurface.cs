using System;
using System.Linq;
using UnityEngine;
namespace AirplaneMode.PassportV4 {
 public sealed class PassportLuggageSurface:MonoBehaviour {
  public string luggageId="main-luggage";public Vector2 usableSize=new(.17f,.25f);public float surfaceZ=.073f,surfaceCenterY=.25f;
  [Min(.001f)]public float snapDistance=.03f;public float surfaceOffset=.0015f,overlapGap=.003f;
  public PassportTicketAlbum album;
  public bool Evaluate(Transform ticket,Vector2 size,string ignoreId,out Pose localPose,out string reason){var p=transform.InverseTransformPoint(ticket.position);var front=transform.TransformPoint(new Vector3(p.x,p.y,surfaceZ));localPose=default;reason="";if(Vector3.Distance(front,ticket.position)>snapDistance){reason="Move closer to luggage";return false;}Vector3 up=Vector3.ProjectOnPlane(ticket.up,transform.forward);if(up.sqrMagnitude<.001f)up=transform.up;var rotation=Quaternion.Inverse(transform.rotation)*Quaternion.LookRotation(transform.forward,up);p.z=surfaceZ+surfaceOffset/Mathf.Max(.001f,transform.lossyScale.z);localPose=new Pose(p,rotation);var scale=transform.lossyScale;Vector2 localSize=new(size.x/Mathf.Abs(scale.x),size.y/Mathf.Abs(scale.y));var corners=Corners(p,rotation,localSize);float xmin=-usableSize.x*.5f,xmax=-xmin,ymin=surfaceCenterY-usableSize.y*.5f,ymax=surfaceCenterY+usableSize.y*.5f;if(corners.Any(v=>v.x<xmin||v.x>xmax||v.y<ymin||v.y>ymax)){reason="Ticket exceeds luggage surface";return false;}if(album?.Store?.Data!=null)foreach(var existing in album.Store.Data.stickers.Where(s=>s.luggageId==luggageId&&s.ticketId!=ignoreId)){var other=Corners(existing.localPosition,Quaternion.Euler(existing.localEuler),new Vector2(existing.localScale.x,existing.localScale.y));if(Overlap(corners,other,overlapGap/Mathf.Max(.001f,Mathf.Abs(scale.x)))){reason="Tickets overlap";return false;}}return true;}
  static Vector2[] Corners(Vector3 p,Quaternion q,Vector2 size){return new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(1,1),new Vector2(-1,1)}.Select(v=>{var t=p+q*new Vector3(v.x*size.x*.5f,v.y*size.y*.5f,0);return new Vector2(t.x,t.y);}).ToArray();}
  static bool Overlap(Vector2[] a,Vector2[] b,float gap){foreach(var polygon in new[]{a,b})for(int i=0;i<4;i++){var edge=polygon[(i+1)%4]-polygon[i];var axis=new Vector2(-edge.y,edge.x).normalized;float amin=a.Min(p=>Vector2.Dot(p,axis)),amax=a.Max(p=>Vector2.Dot(p,axis)),bmin=b.Min(p=>Vector2.Dot(p,axis)),bmax=b.Max(p=>Vector2.Dot(p,axis));if(amax+gap<bmin||bmax+gap<amin)return false;}return true;}
 }
}

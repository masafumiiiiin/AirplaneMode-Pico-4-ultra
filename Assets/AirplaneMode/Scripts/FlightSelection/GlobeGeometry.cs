using System;
using UnityEngine;

namespace AirplaneMode.FlightSelection
{
    public enum GlobeDetailLevel { Global, Regional, City }
    public static class GlobeGeometry
    {
        public static float ClampZoom(float value)=>float.IsNaN(value)?1f:Mathf.Clamp(value,1f,3f);
        public static Quaternion UprightLabelRotation(Vector3 position,Vector3 cameraPosition,Vector3 cameraForward)
        {
            var forward=Vector3.ProjectOnPlane(position-cameraPosition,Vector3.up);
            if(forward.sqrMagnitude<.000001f)forward=Vector3.ProjectOnPlane(cameraForward,Vector3.up);
            if(forward.sqrMagnitude<.000001f)forward=Vector3.forward;
            return Quaternion.LookRotation(forward.normalized,Vector3.up);
        }
        public static float DistanceArcHeight(Vector3 from,Vector3 to,float minimumHeight,float maximumHeight)
        {
            float angle=Vector3.Angle(from,to)*Mathf.Deg2Rad;
            if(angle<.00001f)return 0;
            maximumHeight=Mathf.Max(0,maximumHeight);minimumHeight=Mathf.Clamp(minimumHeight,0,maximumHeight);
            return Mathf.Lerp(minimumHeight,maximumHeight,Mathf.Sin(angle*.5f));
        }
        // Spherical focus lens: expands the central geography while preserving the sphere radius.
        public static Vector3 Lens(Vector3 point,Vector3 axis,float zoom)
        {
            float radius=point.magnitude;if(radius<.000001f)return point;
            Vector3 n=point/radius;axis.Normalize();
            float cosine=Mathf.Clamp(Vector3.Dot(n,axis),-1,1);
            Vector3 radial=n-axis*cosine;float sine=radial.magnitude;
            if(sine<.00001f)return point;
            float angle=Mathf.Atan2(sine,cosine);
            // Zoom the front cap smoothly; the back pole and silhouette remain stable.
            float mapped=2*Mathf.Atan(ClampZoom(zoom)*Mathf.Tan(angle*.5f));
            return (axis*Mathf.Cos(mapped)+radial/sine*Mathf.Sin(mapped))*radius;
        }
        public static Quaternion TangentLabelRotation(Vector3 normal)
        {
            normal.Normalize();
            Vector3 north=Vector3.ProjectOnPlane(Vector3.up,normal);
            if(north.sqrMagnitude<.0001f)north=Vector3.ProjectOnPlane(Vector3.forward,normal);
            return Quaternion.LookRotation(-normal,north.normalized);
        }
        public static Vector3 Surface(double latitude,double longitude)
        {
            double lat=latitude*Math.PI/180,lon=longitude*Math.PI/180;
            return new Vector3((float)(Math.Cos(lat)*Math.Sin(lon)),(float)Math.Sin(lat),(float)(-Math.Cos(lat)*Math.Cos(lon)));
        }
        public static Vector3 Arc(Vector3 from,Vector3 to,float t,float radius,float height)
        {
            t=Mathf.Clamp01(t);from.Normalize();to.Normalize();
            Vector3 direction;
            if(Vector3.Dot(from,to)<-.9995f)
            {
                var axis=Vector3.Cross(from,Vector3.up);
                if(axis.sqrMagnitude<.0001f)axis=Vector3.Cross(from,Vector3.right);
                direction=Quaternion.AngleAxis(180*t,axis.normalized)*from;
            }
            else direction=Vector3.Slerp(from,to,t).normalized;
            return direction*(radius+Mathf.Sin(Mathf.PI*t)*height);
        }
        public static GlobeDetailLevel Detail(float zoom,GlobeDetailLevel previous,
            float regionalEnter=1.45f,float regionalExit=1.3f,float cityEnter=2.25f,float cityExit=2.05f)
        {
            if(previous==GlobeDetailLevel.City && zoom>=cityExit)return GlobeDetailLevel.City;
            if(zoom>=cityEnter)return GlobeDetailLevel.City;
            if(previous!=GlobeDetailLevel.Global&&zoom>=regionalExit)return GlobeDetailLevel.Regional;
            return zoom>=regionalEnter?GlobeDetailLevel.Regional:GlobeDetailLevel.Global;
        }
    }
}

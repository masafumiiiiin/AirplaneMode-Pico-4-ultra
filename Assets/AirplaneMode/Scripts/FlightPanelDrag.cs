using UnityEngine;
using UnityEngine.EventSystems;
namespace AirplaneMode.Flights
{
    public sealed class FlightPanelDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Transform target;
        Plane plane;Vector3 offset;bool dragging;
        public void OnBeginDrag(PointerEventData e)
        {
            if(target==null||e.pressEventCamera==null)return;
            plane=new Plane(target.forward,target.position);
            var ray=e.pressEventCamera.ScreenPointToRay(e.position);
            if(!plane.Raycast(ray,out float distance))return;
            offset=target.position-ray.GetPoint(distance);dragging=true;
        }
        public void OnDrag(PointerEventData e)
        {
            if(!dragging||e.pressEventCamera==null)return;
            var ray=e.pressEventCamera.ScreenPointToRay(e.position);
            if(plane.Raycast(ray,out float distance))target.position=ray.GetPoint(distance)+offset;
        }
        public void OnEndDrag(PointerEventData e){dragging=false;}
    }
}

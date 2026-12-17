using AirplaneMode.Cabin;
using AirplaneMode.Home;
using AirplaneMode.RoomSetup;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace AirplaneMode.UI
{
    [RequireComponent(typeof(BoxCollider),typeof(Rigidbody),typeof(XRGrabInteractable))]
    public sealed class MealPlacementDisc : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RoomSurfaceProvider surface;
        [Range(.05f,.2f)] public float deskMargin=.10f;
        XRGrabInteractable grab;

        void Awake()
        {
            var body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            grab=GetComponent<XRGrabInteractable>();
            grab.selectExited.AddListener(_=>SnapToDesk());
        }

        void LateUpdate()
        {
            if(grab!=null && grab.isSelected)SnapToDesk();
        }

        public void OnBeginDrag(PointerEventData eventData) => OnDrag(eventData);
        public void OnDrag(PointerEventData eventData)
        {
            if(surface==null || !surface.TrackingValid)return;
            var camera=eventData.pressEventCamera!=null?eventData.pressEventCamera:Camera.main;
            if(camera==null)return;
            var ray=camera.ScreenPointToRay(eventData.position);
            var plane=new Plane(surface.Rotation*Vector3.up,surface.Center);
            if(plane.Raycast(ray,out float distance))MoveToDesk(ray.GetPoint(distance));
        }
        public void OnEndDrag(PointerEventData eventData) => SnapToDesk();

        public void SnapToDesk() => MoveToDesk(transform.position);

        void MoveToDesk(Vector3 point)
        {
            if(surface==null || !surface.TrackingValid)return;
            var local=Quaternion.Inverse(surface.Rotation)*(point-surface.Center);
            local.x=Mathf.Clamp(local.x,-surface.Size.x*.5f+deskMargin,surface.Size.x*.5f-deskMargin);
            local.z=Mathf.Clamp(local.z,-surface.Size.y*.5f+deskMargin,surface.Size.y*.5f-deskMargin);
            local.y=.026f;
            transform.SetPositionAndRotation(surface.Center+surface.Rotation*local,
                surface.Rotation*Quaternion.Euler(-90f,0,0));
        }
    }
}

using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace AirplaneMode.Home
{
    public enum HomeObjectKind { Passport, Globe, Collection, Airplane, CheckIn }

    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody), typeof(XRGrabInteractable))]
    public sealed class SpatialMenuItem : MonoBehaviour
    {
        [Tooltip("The function represented by this physical object.")] public HomeObjectKind kind;
        [Tooltip("The Blender/Tripo visual that can be replaced without changing interaction.")] public Transform modelRoot;
        [Tooltip("Desk footprint anchor, supplied by DeskPlacementManager.")] public Transform slot;
        [Tooltip("Visual lift while hovered, in metres.")][Range(0f, 0.025f)] public float hoverLift = 0.006f;
        [Tooltip("Hover transition in seconds.")][Range(0.08f, 0.3f)] public float hoverSeconds = 0.18f;
        [Tooltip("Desk snap distance after release, in metres.")][Range(0.02f, 0.3f)] public float snapDistance = 0.15f;
        public SpatialObjectMenu menu;
        public bool Grabbed { get; private set; }
        bool hovered;
        public bool IsHovered => hovered;
        Vector3 modelStart;
        XRGrabInteractable grab;
        Rigidbody body;
        bool IsFloorItem => kind == HomeObjectKind.Collection || kind == HomeObjectKind.CheckIn;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            if (modelRoot != null) modelStart = modelRoot.localPosition;
            grab.hoverEntered.AddListener(_ => SetHover(true));
            grab.hoverExited.AddListener(_ => SetHover(false));
            grab.selectEntered.AddListener(_ => { Grabbed = true; Activate(); });
            grab.selectExited.AddListener(_ => { Grabbed = false; PlaceOrSnap(); });
        }

        void Update()
        {
            if (modelRoot == null) return;
            Vector3 target = modelStart + Vector3.up * (hovered ? hoverLift : 0);
            modelRoot.localPosition = Vector3.Lerp(modelRoot.localPosition, target, Time.deltaTime / Mathf.Max(.01f, hoverSeconds));
        }

        void LateUpdate()
        {
            if(!IsFloorItem || !Grabbed || menu?.surface?.FloorTrackingValid!=true)return;
            var floor=menu.surface;
            Vector3 point=transform.position;
            point.y=floor.FloorCenter.y;
            if(floor.IsInsideFloor(point,kind==HomeObjectKind.CheckIn?.38f:.20f))transform.position=point;
            else SnapToSlot();
            transform.rotation=Quaternion.Euler(0,transform.eulerAngles.y,0);
        }

        public void SetHover(bool value) => hovered = value;
        public void Activate() { if (menu != null) menu.Select(this); }
        public void BeginHandGrab() { Grabbed = true; Activate(); }
        public void EndHandGrab() { Grabbed = false; PlaceOrSnap(); }

        public void PlaceOrSnap()
        {
            var surface = menu != null ? menu.surface : null;
            if (surface == null || !surface.TrackingValid) { SnapToSlot(); return; }
            if(IsFloorItem)
            {
                float floorMargin = kind == HomeObjectKind.CheckIn ? .38f : .20f;
                if(!surface.IsInsideFloor(transform.position,floorMargin)){SnapToSlot();return;}
                if (menu.items != null)
                    foreach (var other in menu.items)
                        if (other != null && other != this &&
                            (other.kind == HomeObjectKind.Collection || other.kind == HomeObjectKind.CheckIn) &&
                            Vector2.Distance(new Vector2(transform.position.x,transform.position.z),
                                new Vector2(other.transform.position.x,other.transform.position.z)) < .95f)
                        { SnapToSlot(); return; }
                transform.position=new Vector3(transform.position.x,surface.FloorCenter.y,transform.position.z);
                transform.rotation=Quaternion.Euler(0,transform.eulerAngles.y,0);
                return;
            }
            Vector3 local = Quaternion.Inverse(surface.Rotation) * (transform.position - surface.Center);
            float margin = surface.edgeMargin + .12f;
            bool inside = Mathf.Abs(local.x) <= surface.Size.x * .5f - margin &&
                          Mathf.Abs(local.z) <= surface.Size.y * .5f - margin &&
                          Mathf.Abs(local.y) <= .22f;
            if (inside && menu.items != null)
                foreach (var other in menu.items)
                    if (other != null && other != this && Vector2.Distance(
                        new Vector2(transform.position.x, transform.position.z),
                        new Vector2(other.transform.position.x, other.transform.position.z)) < .16f)
                    { inside = false; break; }
            if (!inside) { SnapToSlot(); return; }
            transform.position = surface.Center + surface.Rotation * new Vector3(local.x, .015f, local.z);
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        }

        public void SnapToSlot()
        {
            if (slot == null) return;
            // Every release returns to a known clear footprint until free placement is calibrated on device.
            transform.SetPositionAndRotation(slot.position + (IsFloorItem?Vector3.zero:slot.up*.015f), slot.rotation);
            if (body != null && !body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        }
    }
}

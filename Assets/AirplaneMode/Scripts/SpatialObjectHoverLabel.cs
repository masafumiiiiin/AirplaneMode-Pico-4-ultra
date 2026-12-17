using AirplaneMode.Home;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.UI
{
    /// <summary>Shows a short functional name when an existing physical menu object is pointed at.</summary>
    public sealed class SpatialObjectHoverLabel : MonoBehaviour
    {
        public const float DeskLabelClearance = .018f;
        public const float DeskLabelPixelsPerUnit = 4f;

        [SerializeField, Tooltip("Physical menu item represented by this label.")] private SpatialMenuItem item;
        [SerializeField, Tooltip("Floating text in a small world-space canvas.")] private Text label;
        [SerializeField, Tooltip("Minimum distance toward the front of the model, metres.")]
        private float forwardOffset = .14f;
        [SerializeField, Tooltip("Clearance above the desk or floor, metres.")]
        private float deskHeightOffset = .018f;
        [SerializeField, Min(0), Tooltip("Upright luggage label height from the model base, metres.")]
        private float luggageLabelHeight = .22f;
        [SerializeField, Tooltip("Maximum Editor pointer ray distance, metres.")][Range(.5f, 10f)] private float rayDistance = 5f;

        public void Configure(SpatialMenuItem target, Text text) { item = target; label = text; }

        void OnDisable()
        {
            if (label != null) label.transform.parent.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (item == null || label == null) return;
            UpdatePlacement();
            bool show = item.Grabbed || item.IsHovered;
#if UNITY_EDITOR
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && Camera.main != null)
            {
                var ray = Camera.main.ScreenPointToRay(mouse.position.ReadValue());
                show |= Physics.Raycast(ray, out var hit, rayDistance) &&
                    hit.collider.GetComponentInParent<SpatialMenuItem>() == item;
            }
#endif
            label.transform.parent.gameObject.SetActive(show);
        }

        void UpdatePlacement()
        {
            var surface = item.menu != null ? item.menu.surface : null;
            bool deskTracked = surface != null && surface.TrackingValid;
            bool luggage = item.kind == HomeObjectKind.Collection;
            bool floorItem = luggage || item.kind == HomeObjectKind.CheckIn;
            Vector3 normal = !luggage && deskTracked ? surface.Rotation * Vector3.up : Vector3.up;
            Vector3 front = Vector3.ProjectOnPlane(-item.transform.forward, normal).normalized;
            if (front.sqrMagnitude < .0001f)
                front = deskTracked ? surface.Rotation * Vector3.back : Vector3.back;

            Vector3 origin = item.transform.position;
            float distance = forwardOffset;
            if (item.TryGetComponent<BoxCollider>(out var box))
            {
                Vector3 extents = box.size * .5f;
                var local = item.transform;
                float leadingEdge = Vector3.Dot(local.TransformVector(box.center), front)
                    + Mathf.Abs(Vector3.Dot(local.TransformVector(Vector3.right * extents.x), front))
                    + Mathf.Abs(Vector3.Dot(local.TransformVector(Vector3.up * extents.y), front))
                    + Mathf.Abs(Vector3.Dot(local.TransformVector(Vector3.forward * extents.z), front));
                var plate = (RectTransform)label.transform.parent;
                float halfDepth = luggage ? 0 : plate.rect.height * Mathf.Abs(plate.lossyScale.y) * .5f;
                distance = Mathf.Max(distance, leadingEdge + halfDepth + .015f);
            }
            Vector3 point = origin + front * distance;
            if (luggage)
            {
                transform.SetPositionAndRotation(point + Vector3.up * luggageLabelHeight,
                    Quaternion.LookRotation(-front, Vector3.up));
                return;
            }
            if (floorItem && surface != null && surface.FloorTrackingValid)
                point.y = surface.FloorCenter.y + deskHeightOffset;
            else if (!floorItem && surface != null)
            {
                Vector3 deskCenter = deskTracked ? surface.Center : surface.virtualDeskCenter;
                point = deskCenter + Vector3.ProjectOnPlane(point - deskCenter, normal) + normal * DeskLabelClearance;
            }
            else point += normal * deskHeightOffset;
            transform.SetPositionAndRotation(point, Quaternion.LookRotation(-normal, -front));
        }
    }
}

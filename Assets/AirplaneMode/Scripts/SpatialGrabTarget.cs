using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace AirplaneMode.Home
{
    /// <summary>Moves a complete world-space panel or a window from one physical grab target.</summary>
    [RequireComponent(typeof(Collider), typeof(Rigidbody), typeof(XRGrabInteractable))]
    public sealed class SpatialGrabTarget : MonoBehaviour
    {
        [Tooltip("The whole panel Canvas or window root to move.")]
        public Transform target;
        [Tooltip("Optional panel rectangle; when set, this grip stays below its bottom edge.")]
        public RectTransform panelRect;
        [Tooltip("Grip offset beneath the panel, in local canvas units.")]
        public float bottomGap = 26f;

        XRGrabInteractable grab;
        Collider hitbox;
        Renderer visual;
        bool xrHeld;
        bool handHeld;
        Vector3 relativePosition;
        Quaternion relativeRotation;
        Vector3 handOffset;
        Quaternion handStartRotation;
        Quaternion targetStartRotation;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            hitbox = GetComponent<Collider>();
            visual = GetComponent<Renderer>();
            grab.selectEntered.AddListener(_ => BeginXrGrab());
            grab.selectExited.AddListener(_ => EndXrGrab());
        }

        void OnEnable() => SyncToPanel();

        void Update()
        {
            if (target == null) return;
            if (xrHeld && target != transform)
            {
                target.SetPositionAndRotation(
                    transform.position + transform.rotation * relativePosition,
                    transform.rotation * relativeRotation);
            }
        }

        void LateUpdate()
        {
            if (panelRect == null || target == null) return;
            bool visible = target.gameObject.activeInHierarchy;
            if (!visible && handHeld) EndHandDrag();
            if (visual != null) visual.enabled = visible;
            if (hitbox != null) hitbox.enabled = visible;
            if (!xrHeld && !handHeld && visible) SyncToPanel();
        }

        void BeginXrGrab()
        {
            if (target == null || handHeld) return;
            xrHeld = true;
            relativePosition = Quaternion.Inverse(transform.rotation) * (target.position - transform.position);
            relativeRotation = Quaternion.Inverse(transform.rotation) * target.rotation;
        }

        void EndXrGrab()
        {
            xrHeld = false;
            SyncToPanel();
        }

        public bool BeginHandDrag(Vector3 point, Quaternion handRotation)
        {
            if (target == null || xrHeld || handHeld || !target.gameObject.activeInHierarchy) return false;
            handHeld = true;
            handOffset = target.position - point;
            handStartRotation = handRotation;
            targetStartRotation = target.rotation;
            return true;
        }

        public void MoveHand(Vector3 point, Quaternion handRotation)
        {
            if (!handHeld || target == null) return;
            var rotation = handRotation * Quaternion.Inverse(handStartRotation) * targetStartRotation;
            target.SetPositionAndRotation(point + handOffset, rotation);
            SyncToPanel();
        }

        public void EndHandDrag()
        {
            handHeld = false;
            SyncToPanel();
        }

        public void SyncToPanel()
        {
            if (panelRect == null || target == null || xrHeld) return;
            var local = new Vector3(0f, -panelRect.rect.height * .5f - bottomGap, -18f);
            transform.SetPositionAndRotation(panelRect.TransformPoint(local), panelRect.rotation);
        }
    }
}


using System.Collections.Generic;
using Unity.XR.PXR;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace AirplaneMode.Home
{
    // Reuses the game's tracked-device canvas raycasters even when its desktop input module is active.
    internal sealed class HandUiRay
    {
        const float MaxDistance = 5f;
        readonly int pointerId;
        readonly List<Vector3> points = new(2) { Vector3.zero, Vector3.zero };
        readonly List<RaycastResult> hits = new();
        TrackedDeviceEventData pointer;
        EventSystem pointerEventSystem;
        GameObject target;
        LineRenderer line;

        public HandUiRay(int pointerId) => this.pointerId = pointerId;

        public bool UpdateAim(PicoAimHand aim, Transform trackingSpace, Transform owner, Material material,
            out bool pressed)
        {
            pressed = false;
            var events = EventSystem.current;
            var flags = aim == null ? 0 : (HandAimStatus)aim.aimFlags.ReadValue();
            const HandAimStatus valid = HandAimStatus.AimComputed | HandAimStatus.AimRayValid;
            if (events == null || aim == null || !aim.isTracked.isPressed || (flags & valid) != valid)
            {
                Clear();
                return false;
            }

            pressed = aim.indexPressed.isPressed || (flags & HandAimStatus.AimIndexPinching) != 0;
            Vector3 start = aim.devicePosition.ReadValue();
            Vector3 direction = aim.deviceRotation.ReadValue() * Vector3.forward;
            if (trackingSpace != null)
            {
                start = trackingSpace.TransformPoint(start);
                direction = trackingSpace.TransformDirection(direction);
            }
            AimAt(events, start, direction, owner, material);
            return true;
        }

        internal void AimAt(EventSystem events, Vector3 start, Vector3 direction, Transform owner, Material material)
        {
            Vector3 end = start + direction * MaxDistance;
            points[0] = start;
            points[1] = end;
            if (pointer == null || pointerEventSystem != events)
            {
                Clear();
                pointerEventSystem = events;
                pointer = new TrackedDeviceEventData(events)
                {
                    pointerId = pointerId,
                    button = PointerEventData.InputButton.Left,
                    layerMask = ~0,
                    rayPoints = points
                };
            }
            hits.Clear();
            events.RaycastAll(pointer, hits);
            RaycastResult hit = default;
            foreach (var candidate in hits)
            {
                if (!(candidate.module is TrackedDeviceGraphicRaycaster)) continue;
                hit = candidate;
                break;
            }

            pointer.pointerCurrentRaycast = hit;
            pointer.position = hit.screenPosition;
            target = hit.isValid ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) : null;
            // Keep the beam unobtrusive away from UI.
            if (material != null && hit.isValid)
            {
                if (line == null)
                {
                    var beam = new GameObject(pointerId == -20 ? "LeftHandUiRay" : "RightHandUiRay");
                    beam.transform.SetParent(owner, false);
                    line = beam.AddComponent<LineRenderer>();
                    line.sharedMaterial = material;
                    line.positionCount = 2;
                    line.startWidth = .0025f;
                    line.endWidth = .0015f;
                    line.useWorldSpace = true;
                }
                line.enabled = true;
                line.SetPosition(0, start);
                line.SetPosition(1, hit.worldPosition);
                line.startColor = new Color(.5f, .84f, 1f, .75f);
                line.endColor = target != null ? new Color(.5f, .84f, 1f, 1f) : new Color(.5f, .84f, 1f, .25f);
            }
            else if (line != null) line.enabled = false;
        }

        public bool Click()
        {
            if (target == null || !target.activeInHierarchy) return false;
            var control = target.GetComponentInParent<Selectable>();
            if (control != null && !control.IsInteractable()) return true;
            pointer.pressPosition = pointer.position;
            pointer.pointerPressRaycast = pointer.pointerCurrentRaycast;
            pointer.clickCount = 1;
            pointer.eligibleForClick = true;
            var receiver = target;
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerDownHandler);
            if (receiver != null && receiver.activeInHierarchy)
                ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerUpHandler);
            if (receiver != null && receiver.activeInHierarchy)
                ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerClickHandler);
            return true;
        }

        public void Clear()
        {
            target = null;
            if (line != null) line.enabled = false;
        }
    }
}


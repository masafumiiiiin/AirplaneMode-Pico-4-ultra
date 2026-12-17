using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

namespace AirplaneMode.Tickets
{
    public sealed class TicketGrabInteract : MonoBehaviour
    {
        public TicketPrintController printer;
        [Range(.015f, .06f)] public float pinchStart = .028f;
        [Range(.03f, .09f)] public float pinchRelease = .05f;
        [Range(.02f, .12f)] public float grabRadius = .06f;
        readonly List<XRHandSubsystem> hands = new();
        bool leftHeld, rightHeld, mouseHeld;
        Vector3 leftOffset, rightOffset;
        float mouseDepth;

        void Update()
        {
            if (printer == null || !printer.issued || printer.printing) return;
            var tear = GetComponent<TicketTearInteract>();
            if (tear != null && tear.IsTearing) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Camera.main != null)
            {
                var ray = Camera.main.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out var hit, 4f) && hit.collider.transform == transform &&
                    (tear == null || !tear.IsOnStub(hit.point)))
                {
                    mouseHeld = true;
                    mouseDepth = hit.distance;
                    printer.NotifyTicketGrabbed();
                }
            }
            if (mouseHeld && mouse != null && mouse.leftButton.isPressed && Camera.main != null)
                transform.position = Camera.main.ScreenPointToRay(mouse.position.ReadValue()).GetPoint(mouseDepth);
            if (mouseHeld && (mouse == null || mouse.leftButton.wasReleasedThisFrame))
            { mouseHeld = false; printer.ReleaseAt(transform.position); }
            if (hands.Count == 0 || !hands[0].running)
            {
                hands.Clear(); SubsystemManager.GetSubsystems(hands);
            }
            if (hands.Count == 0 || !hands[0].running) return;
            Process(hands[0].leftHand, ref leftHeld, ref leftOffset, tear);
            Process(hands[0].rightHand, ref rightHeld, ref rightOffset, tear);
        }

        void Process(XRHand hand, ref bool held, ref Vector3 offset, TicketTearInteract tear)
        {
            if (!hand.isTracked) { Release(ref held); return; }
            var index = hand.GetJoint(XRHandJointID.IndexTip);
            var thumb = hand.GetJoint(XRHandJointID.ThumbTip);
            if (!index.TryGetPose(out Pose ip) || !thumb.TryGetPose(out Pose tp))
            { Release(ref held); return; }
            var point = (ip.position + tp.position) * .5f;
            float distance = Vector3.Distance(ip.position, tp.position);
            if (!held && distance < pinchStart && Vector3.Distance(point, transform.position) < grabRadius &&
                (tear == null || !tear.IsOnStub(point)))
            {
                held = true;
                offset = transform.position - point;
                printer.NotifyTicketGrabbed();
            }
            if (held && distance > pinchRelease) { Release(ref held); return; }
            if (held) transform.position = point + offset;
        }

        void Release(ref bool held)
        {
            if (!held) return;
            held = false;
            printer.ReleaseAt(transform.position);
        }
    }
}

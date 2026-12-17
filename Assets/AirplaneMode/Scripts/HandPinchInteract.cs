using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using Unity.XR.PXR;
using AirplaneMode.Flights;
using AirplaneMode.Cabin;

namespace AirplaneMode.Home
{
    public sealed class HandPinchInteract : MonoBehaviour
    {
        [Tooltip("Pinch distance to begin an interaction, in metres.")][Range(.012f,.05f)] public float pinchStart = .028f;
        [Tooltip("Pinch distance to release, in metres.")][Range(.03f,.08f)] public float pinchRelease = .05f;
        [Tooltip("Maximum fingertip distance to a tabletop object, in metres.")][Range(.025f,.15f)] public float touchRadius = .075f;
        public SpatialObjectMenu menu;
        readonly List<XRHandSubsystem> subsystems=new();
        SpatialMenuItem leftHeld,rightHeld;
        SpatialGrabTarget leftPanel,rightPanel;
        GlobeSpinInput leftSpin,rightSpin;
        ArchivedBoardingPass leftTicket,rightTicket;
        Vector3 leftTicketOffset,rightTicketOffset;
        Vector3 leftOffset,rightOffset;
        Vector3 leftSpinPoint,rightSpinPoint;
        bool leftPinched,rightPinched;
        float twoHandStartDistance;
        readonly HandUiRay leftUiRay = new(-20);
        readonly HandUiRay rightUiRay = new(-21);
        Material rayMaterial;

        void OnDisable()
        {
            leftUiRay.Clear();
            rightUiRay.Clear();
        }

        void OnDestroy()
        {
            if (rayMaterial != null) Destroy(rayMaterial);
        }

        void Update()
        {
            if (menu==null) return;
            bool deskReady=menu.placement!=null && menu.placement.Confirmed;
            if (!deskReady)
            {
                if(leftTicket!=null){leftTicket.TrySnap();leftTicket=null;}
                if(rightTicket!=null){rightTicket.TrySnap();rightTicket=null;}
                if (leftHeld!=null || leftSpin!=null) Release(ref leftPinched,ref leftHeld,ref leftSpin);
                if (rightHeld!=null || rightSpin!=null) Release(ref rightPinched,ref rightHeld,ref rightSpin);
            }
            if (subsystems.Count==0 || !subsystems[0].running)
            {
                subsystems.Clear(); SubsystemManager.GetSubsystems(subsystems);
                if (subsystems.Count==0 || !subsystems[0].running)
                {
                    if(leftTicket!=null){leftTicket.TrySnap();leftTicket=null;}
                    if(rightTicket!=null){rightTicket.TrySnap();rightTicket=null;}
                    Release(ref leftPinched,ref leftHeld,ref leftSpin,ref leftPanel);
                    Release(ref rightPinched,ref rightHeld,ref rightSpin,ref rightPanel);
                    leftUiRay.Clear();
                    rightUiRay.Clear();
                    return;
                }
            }
            var camera = Camera.main;
            var trackingSpace = camera != null ? camera.transform.parent : null;
            if (rayMaterial == null && (PicoAimHand.left != null || PicoAimHand.right != null))
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null) rayMaterial = new Material(shader);
            }
            Process(subsystems[0].leftHand,deskReady,leftUiRay,trackingSpace,ref leftPinched,ref leftHeld,ref leftOffset,ref leftSpin,ref leftSpinPoint,ref leftPanel,ref leftTicket,ref leftTicketOffset);
            Process(subsystems[0].rightHand,deskReady,rightUiRay,trackingSpace,ref rightPinched,ref rightHeld,ref rightOffset,ref rightSpin,ref rightSpinPoint,ref rightPanel,ref rightTicket,ref rightTicketOffset);
            if (leftSpin != null && leftSpin == rightSpin)
            {
                float distance = Vector3.Distance(leftSpinPoint, rightSpinPoint);
                if (twoHandStartDistance <= .001f)
                {
                    twoHandStartDistance = Mathf.Max(.001f, distance);
                    leftSpin.selectionGlobe?.BeginScale();
                }
                leftSpin.SetTwoHandScale(distance / twoHandStartDistance);
            }
            else twoHandStartDistance = 0f;
            // Releasing one hand must not unlock city presses while the other still holds the globe.
            leftSpin?.selectionGlobe?.SetInteraction(true);rightSpin?.selectionGlobe?.SetInteraction(true);
        }

        void Process(XRHand hand,bool deskReady,HandUiRay uiRay,Transform trackingSpace,ref bool pinched,ref SpatialMenuItem held,ref Vector3 offset,
            ref GlobeSpinInput spin,ref Vector3 spinPoint,ref SpatialGrabTarget panel,
            ref ArchivedBoardingPass ticket,ref Vector3 ticketOffset)
        {
            if (!hand.isTracked)
            {
                if(ticket!=null){ticket.TrySnap();ticket=null;}
                uiRay.Clear();
                Release(ref pinched,ref held,ref spin,ref panel);return;
            }
            var index=hand.GetJoint(XRHandJointID.IndexTip);
            var thumb=hand.GetJoint(XRHandJointID.ThumbTip);
            if (!index.TryGetPose(out Pose indexPose) || !thumb.TryGetPose(out Pose thumbPose))
            {
                if(ticket!=null){ticket.TrySnap();ticket=null;}
                uiRay.Clear();
                Release(ref pinched,ref held,ref spin,ref panel);return;
            }
            bool rayAvailable = uiRay.UpdateAim(hand.handedness == Handedness.Left ? PicoAimHand.left : PicoAimHand.right,
                trackingSpace, transform, rayMaterial, out bool rayPinched);
            Vector3 point=(indexPose.position+thumbPose.position)*.5f;
            float gap=Vector3.Distance(indexPose.position,thumbPose.position);
            if (!pinched && (gap < pinchStart || rayPinched))
            {
                pinched=true;
                Collider[] hits=Physics.OverlapSphere(point,touchRadius,~0,QueryTriggerInteraction.Collide);
                // A second hand joining a held globe starts zoom, never a city/UI press.
                var otherSpin=hand.handedness==Handedness.Left?rightSpin:leftSpin;
                if(otherSpin!=null)
                    foreach(var hit in hits)
                        if(hit==otherSpin.touchSphere){spin=otherSpin;spinPoint=point;spin.selectionGlobe?.SetInteraction(true);return;}
                foreach(var hit in hits)
                {
                    var target=hit.GetComponentInParent<HandPressTarget>();
                    if(target!=null){target.Press();return;}
                }
                foreach(var hit in hits){var choice=hit.GetComponentInParent<ContinentPreferenceTouch>();if(choice!=null){choice.Press();return;}}
                foreach(var hit in hits){var routeTarget=hit.GetComponentInParent<GlobeRouteClickTarget>();if(routeTarget!=null){routeTarget.Press();return;}}
                foreach(var hit in hits)
                {
                    var cover=hit.GetComponent<PassportCoverTouch>();
                    if(cover!=null){cover.Touch();return;}
                }
                foreach(var hit in hits)
                {
                    var pass=hit.GetComponentInParent<ArchivedBoardingPass>();
                    if(pass==null)continue;
                    ticket=pass;ticketOffset=pass.transform.position-point;
                    pass.transform.SetParent(null,true);
                    return;
                }
                foreach(var hit in hits)
                {
                    var target=hit.GetComponentInParent<SpatialGrabTarget>();
                    if(target==null || !target.gameObject.activeInHierarchy) continue;
                    var palm=hand.GetJoint(XRHandJointID.Palm);
                    var rotation=palm.TryGetPose(out Pose palmPose) ? palmPose.rotation : Quaternion.identity;
                    if(target.BeginHandDrag(point,rotation)){panel=target;return;}
                }
                if (rayAvailable && uiRay.Click()) return;
                if (deskReady)
                {
                    foreach(var hit in hits)
                    {
                        var route=hit.GetComponentInParent<RoutePickTarget>();
                        if(route!=null){route.Activate();return;}
                    }
                    foreach(var hit in hits)
                    {
                        var candidate=hit.GetComponentInParent<GlobeSpinInput>();
                        if(candidate!=null && candidate.touchSphere==hit)
                        {
                            spin=candidate;spinPoint=point;
                            spin.selectionGlobe?.SetInteraction(true);
                            return;
                        }
                    }
                    float nearest=float.MaxValue;
                    foreach(var hit in hits)
                    {
                        var item=hit.GetComponentInParent<SpatialMenuItem>();
                        if(item==null || !item.gameObject.activeInHierarchy) continue;
                        float distance=Vector3.Distance(point,hit.ClosestPoint(point));
                        if(distance>=nearest) continue;
                        nearest=distance;held=item;
                    }
                    if (held!=null){offset=held.transform.position-point;held.BeginHandGrab();}
                }
            }
            if(pinched && gap>pinchRelease && !rayPinched)
            {
                if(ticket!=null){ticket.TrySnap();ticket=null;}
                Release(ref pinched,ref held,ref spin,ref panel);return;
            }
            if(pinched && ticket!=null){ticket.transform.position=point+ticketOffset;return;}
            if(pinched && panel!=null)
            {
                var palm=hand.GetJoint(XRHandJointID.Palm);
                var rotation=palm.TryGetPose(out Pose palmPose) ? palmPose.rotation : Quaternion.identity;
                panel.MoveHand(point,rotation);
                return;
            }
            if(pinched && spin!=null)
            {
                if(!(leftSpin!=null&&leftSpin==rightSpin))
                {
                    if(spin.selectionGlobe!=null)spin.selectionGlobe.RotateDrag(new Vector2(point.x-spinPoint.x,point.y-spinPoint.y)*spin.selectionGlobe.handDegreesPerMetre);
                    else spin.Rotate((point.x-spinPoint.x)*1000f);
                }
                spinPoint=point;
                return;
            }
            if(pinched && held!=null)
            {
                Vector3 target=point+offset;
                if(held.kind==HomeObjectKind.Collection && menu.surface!=null && menu.surface.FloorTrackingValid)
                {
                    target.y=menu.surface.FloorCenter.y;
                    if(menu.surface.IsInsideFloor(target,.12f))held.transform.position=target;
                }
                else held.transform.position=target;
                var palm=hand.GetJoint(XRHandJointID.Palm);
                if(palm.TryGetPose(out Pose palmPose))
                    held.transform.rotation=held.kind==HomeObjectKind.Collection ?
                        Quaternion.Euler(0,palmPose.rotation.eulerAngles.y,0):palmPose.rotation;
            }
        }

        static void Release(ref bool pinched,ref SpatialMenuItem held,ref GlobeSpinInput spin)
        {
            pinched=false;
            if(held!=null){held.EndHandGrab();held=null;}
            spin?.selectionGlobe?.SetInteraction(false);spin=null;
        }
        static void Release(ref bool pinched,ref SpatialMenuItem held,ref GlobeSpinInput spin,ref SpatialGrabTarget panel)
        {
            Release(ref pinched,ref held,ref spin);
            if(panel!=null){panel.EndHandDrag();panel=null;}
        }
    }
}


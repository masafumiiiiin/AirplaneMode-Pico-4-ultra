using System.Collections.Generic;
using AirplaneMode.RoomSetup;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

namespace AirplaneMode.Home
{
    /// <summary>Rolls the four suitcase wheels and permits floor-constrained hand or Editor pushes.</summary>
    public sealed class SuitcaseGroundRoll : MonoBehaviour
    {
        public RoomSurfaceProvider floor;
        public SpatialMenuItem item;
        public Transform[] wheels;
        [Range(.006f,.04f)] public float wheelRadius = .012f;
        [Range(.015f,.09f)] public float fingertipContactRadius = .045f;
        [Range(.2f,2f)] public float pushSensitivity = 1f;
        readonly List<XRHandSubsystem> subsystems = new();
        Vector3 lastPosition, lastLeft, lastRight;
        bool leftTouching,rightTouching,mouseDragging;
        Vector3 mouseOffset;
        float spinDegrees,wheelYaw;

        void Start() { lastPosition=transform.position; }
        void Update()
        {
            if(floor==null || !floor.FloorTrackingValid)return;
            PushWithMouse();
            if(subsystems.Count==0 || !subsystems[0].running)
            {
                subsystems.Clear();SubsystemManager.GetSubsystems(subsystems);
            }
            if(subsystems.Count==0 || !subsystems[0].running || item==null || item.Grabbed)return;
            TouchPush(subsystems[0].leftHand,ref leftTouching,ref lastLeft);
            TouchPush(subsystems[0].rightHand,ref rightTouching,ref lastRight);
        }

        void PushWithMouse()
        {
#if UNITY_EDITOR
            var mouse=Mouse.current;var camera=Camera.main;
            if(mouse==null||camera==null)return;
            if(mouse.leftButton.wasPressedThisFrame)
            {
                var ray=camera.ScreenPointToRay(mouse.position.ReadValue());
                bool hitSuitcase=false;
                foreach(var hit in Physics.RaycastAll(ray,5f))
                    if(hit.collider.GetComponentInParent<SuitcaseGroundRoll>()==this)
                    {hitSuitcase=true;break;}
                if(hitSuitcase)
                {
                    mouseDragging=true;
                    var plane=new Plane(Vector3.up,new Vector3(0,floor.FloorCenter.y,0));
                    if(plane.Raycast(ray,out float distance))mouseOffset=transform.position-ray.GetPoint(distance);
                    else mouseOffset=Vector3.zero;
                }
            }
            if(mouseDragging && mouse.leftButton.isPressed)
            {
                var ray=camera.ScreenPointToRay(mouse.position.ReadValue());
                var plane=new Plane(Vector3.up,new Vector3(0,floor.FloorCenter.y,0));
                if(plane.Raycast(ray,out float distance))
                {
                    var target=ray.GetPoint(distance);
                    MoveOnFloor(new Vector3(target.x+mouseOffset.x,floor.FloorCenter.y,target.z+mouseOffset.z));
                }
            }
            if(mouseDragging && mouse.leftButton.wasReleasedThisFrame)mouseDragging=false;
#endif
        }

        void TouchPush(XRHand hand,ref bool touching,ref Vector3 previous)
        {
            if(!hand.isTracked || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose pose))
            {touching=false;return;}
            Vector3 point=pose.position;
            var collider=item.GetComponent<BoxCollider>();
            bool contact=collider!=null &&
                Vector3.Distance(point,collider.ClosestPoint(point))<=fingertipContactRadius &&
                point.y>floor.FloorCenter.y+.08f;
            if(contact && touching)
            {
                Vector3 delta=point-previous;delta.y=0;
                if(delta.sqrMagnitude>.000001f && delta.sqrMagnitude<.02f)
                    MoveOnFloor(transform.position+delta*pushSensitivity);
            }
            touching=contact;previous=point;
        }

        void MoveOnFloor(Vector3 target)
        {
            target.y=floor.FloorCenter.y;
            if(floor.IsInsideFloor(target,.14f))transform.position=target;
        }

        void LateUpdate()
        {
            Vector3 movement=transform.position-lastPosition;
            movement.y=0;
            float distance=movement.magnitude;
            if(distance>.00003f && wheels!=null)
            {
                Vector3 local=transform.InverseTransformDirection(movement);
                wheelYaw=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
                spinDegrees+=distance/Mathf.Max(.001f,wheelRadius)*Mathf.Rad2Deg;
                var rotation=Quaternion.Euler(0,wheelYaw,0)*Quaternion.Euler(spinDegrees,0,0);
                foreach(var wheel in wheels)if(wheel!=null)wheel.localRotation=rotation;
            }
            lastPosition=transform.position;
        }
    }
}

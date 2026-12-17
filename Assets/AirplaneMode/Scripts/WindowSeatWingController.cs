using System;
using AirplaneMode.CheckIn;
using UnityEngine;

namespace AirplaneMode.Cabin
{
    /// <summary>Places the actual port/starboard FBX wing for the selected window and seat region.</summary>
    [DefaultExecutionOrder(14900)]
    public sealed class WindowSeatWingController : MonoBehaviour
    {
        [Serializable]
        public sealed class SeatWingPose
        {
            [Tooltip("Anchor relative to the existing wing root, for a right window. Left windows mirror X. / 右窗锚点，左窗镜像X")]
            public Vector3 anchor;
            [Min(.001f), Tooltip("Uniform model scale / 模型等比缩放")]
            public float scale = .13f;
        }

        public FlightSessionManager session;
        public Transform model;
        [Header("Source sides / FBX原始左右机翼")]
        public Renderer[] leftWing = Array.Empty<Renderer>();
        public Renderer[] rightWing = Array.Empty<Renderer>();
        public Vector3 leftSourceAnchor = new Vector3(-2.85f, 3f, -4f);
        public Vector3 rightSourceAnchor = new Vector3(1.5f, 3f, -4f);
        public Vector3 leftRotation = new Vector3(0,90,0);
        public Vector3 rightRotation = new Vector3(0,-90,0);
        [Header("Seat views / 座位视角（机头隐藏机翼）")]
        public SeatWingPose middle = new SeatWingPose {anchor = new Vector3(-.4f,.05f,.55f)};
        public SeatWingPose rear = new SeatWingPose {anchor = new Vector3(-1.8f,-.08f,2.3f)};
        public bool WingVisible { get; private set; }
        public SeatRegion AppliedRegion { get; private set; }
        public SeatSide AppliedSide { get; private set; }

        void OnEnable() => ApplySeatView();
        void LateUpdate() => ApplySeatView();

        [ContextMenu("Preview selected seat / 预览当前座位机翼")]
        public void ApplySeatView()
        {
            if(session == null) session = GetComponentInParent<WindowPortalSkyController>()?.session;
            if(model == null || session == null) return;
            AppliedSide = session.seatSide; AppliedRegion = session.seatRegion;
            bool left = AppliedSide == SeatSide.LeftWindow;
            WingVisible = AppliedRegion != SeatRegion.Front;
            SetRenderers(leftWing, WingVisible && left);
            SetRenderers(rightWing, WingVisible && !left);
            if(!WingVisible) return;
            var pose = AppliedRegion == SeatRegion.Rear ? rear : middle;
            var rotation = Quaternion.Euler(left ? leftRotation : rightRotation);
            float scale = Mathf.Max(.001f, pose.scale);
            var anchor = pose.anchor;
            if(left) anchor.x = -anchor.x;
            model.localRotation = rotation;
            model.localScale = Vector3.one * scale;
            model.localPosition = anchor - rotation * ((left ? leftSourceAnchor : rightSourceAnchor) * scale);
        }

        static void SetRenderers(Renderer[] parts, bool visible)
        {
            if(parts == null) return;
            foreach(var part in parts) if(part != null && part.enabled != visible) part.enabled = visible;
        }
    }
}

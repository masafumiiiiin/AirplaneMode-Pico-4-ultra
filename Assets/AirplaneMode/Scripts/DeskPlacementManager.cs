using System;
using UnityEngine;

namespace AirplaneMode.RoomSetup
{
    public sealed class DeskPlacementManager : MonoBehaviour
    {
        [Tooltip("Surface data source.")] public RoomSurfaceProvider surface;
        [Tooltip("Horizontal clearance between item footprints in metres.")][Range(0.01f, 0.2f)] public float itemSpacing = 0.035f;
        [Tooltip("Maximum visual mesh height above the detected desk in metres.")][Range(0.005f, 0.05f)] public float previewThickness = 0.012f;
        public bool Confirmed { get; private set; }
        public bool LayoutValid { get; private set; }
        public event Action Changed;
        [Header("Verification only / 测试路径")]
        public bool useTestProgressPath;
        public string testProgressPath;
        string ProgressPath => useTestProgressPath && !string.IsNullOrEmpty(testProgressPath) ? testProgressPath : null;
        [Tooltip("Optional scene object root after Hierarchy grouping.")] public Transform previewObject;
        [Tooltip("Optional footprint root after Hierarchy grouping.")] public Transform footprintRoot;
        public Transform FootprintRoot => footprintRoot != null ? footprintRoot : transform.Find("DeskFootprints") ?? transform.Find("Footprints");

        readonly string[] names = { "Passport", "Globe", "Collection", "CheckIn" };
        readonly Vector2[] footprints = { new(0.16f, 0.21f), new(0.18f, 0.18f), new(0.28f, 0.22f), new(0.60f, 0.53f) };
        Transform preview;
        BoxCollider desktopCollider;
        MeshRenderer previewRenderer;
        LineRenderer boundary;
        Transform[] markers;
        bool manualReset;

        void Awake()
        {
            preview = previewObject != null ? previewObject : transform.Find("DeskPreview") ?? transform.Find("Desk Preview");
            desktopCollider = preview != null ? preview.GetComponent<BoxCollider>() : null;
            previewRenderer = preview != null ? preview.GetComponent<MeshRenderer>() : null;
            boundary = preview != null ? preview.GetComponent<LineRenderer>() : null;
            markers = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++) markers[i] = FootprintRoot?.Find(names[i]);
        }

        void OnEnable() { if (surface != null) surface.Changed += UpdateLayout; }
        void OnDisable() { if (surface != null) surface.Changed -= UpdateLayout; }
        void Start() => UpdateLayout();

        public void ConfirmSurface()
        {
            UpdateLayout();
            Confirmed = LayoutValid && surface != null && surface.TrackingValid && surface.FloorTrackingValid;
            if (Confirmed)
            {
                manualReset = false;
                if (!RoomSetupProgressStore.Save(surface, ProgressPath)) Confirmed = false;
            }
            Changed?.Invoke();
        }

        public void ResetConfirmation() { manualReset = true; Confirmed = false; Changed?.Invoke(); }

        public void UpdateLayout()
        {
            if (surface == null || preview == null || desktopCollider == null) return;
            if (!surface.TrackingValid)
            {
                preview.gameObject.SetActive(false);
                Confirmed = false; LayoutValid = false;
                Changed?.Invoke(); return;
            }
            preview.gameObject.SetActive(true);
            preview.SetPositionAndRotation(surface.Center - surface.Rotation * Vector3.up * (previewThickness * 0.5f), surface.Rotation);
            preview.localScale = new Vector3(surface.Size.x, previewThickness, surface.Size.y);
            desktopCollider.isTrigger = false;
            if (previewRenderer != null) previewRenderer.enabled = surface.Source == SurfaceSource.VirtualFallback;
            if (boundary != null)
            {
                boundary.enabled = surface.Source == SurfaceSource.PicoRoomCapture;
                if (boundary.enabled)
                {
                    float x = surface.Size.x * 0.5f, z = surface.Size.y * 0.5f;
                    Vector3 c = surface.Center + surface.Rotation * Vector3.up * 0.007f;
                    boundary.positionCount = 5;
                    boundary.useWorldSpace = true;
                    boundary.SetPositions(new[] {
                        c + surface.Rotation * new Vector3(-x,0,-z),
                        c + surface.Rotation * new Vector3(x,0,-z),
                        c + surface.Rotation * new Vector3(x,0,z),
                        c + surface.Rotation * new Vector3(-x,0,z),
                        c + surface.Rotation * new Vector3(-x,0,-z) });
                }
            }
            float usableX = surface.Size.x - 2f * surface.edgeMargin;
            float usableZ = surface.Size.y - 2f * surface.edgeMargin;
            float totalWidth = 0f;
            for (int i = 0; i < footprints.Length; i++) if(i!=2 && i!=3) totalWidth += footprints[i].x;
            totalWidth += itemSpacing;
            Vector3 kioskFloorPoint = surface.Center - surface.Rotation * (Vector3.right * .72f);
            kioskFloorPoint.y = surface.FloorCenter.y;
            LayoutValid = surface.FloorTrackingValid && totalWidth <= usableX && MaxDepth() <= usableZ &&
                surface.IsInsideFloor(surface.FloorPlacementPoint,.2f) &&
                surface.IsInsideFloor(kioskFloorPoint,.38f) &&
                Vector3.Distance(surface.FloorPlacementPoint,kioskFloorPoint) >= .95f;
            if (!LayoutValid) Confirmed = false;
            if (LayoutValid && !Confirmed && !manualReset && RoomSetupProgressStore.Matches(surface, ProgressPath))
                Confirmed = true;
            float cursor = -totalWidth * 0.5f;
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] == null) continue;
                markers[i].gameObject.SetActive(LayoutValid);
                if (!LayoutValid) continue;
                if(i==2)
                {
                    markers[i].SetPositionAndRotation(surface.FloorPlacementPoint,
                        Quaternion.Euler(0,surface.Rotation.eulerAngles.y,0));
                    markers[i].localScale=new Vector3(footprints[i].x,.015f,footprints[i].y);
                    continue;
                }
                if(i==3)
                {
                    markers[i].SetPositionAndRotation(kioskFloorPoint,
                        Quaternion.Euler(0,surface.Rotation.eulerAngles.y,0));
                    markers[i].localScale=new Vector3(footprints[i].x,.015f,footprints[i].y);
                    continue;
                }
                float x = cursor + footprints[i].x * 0.5f;
                cursor += footprints[i].x + itemSpacing;
                markers[i].SetPositionAndRotation(surface.Center + surface.Rotation * new Vector3(x, 0.009f, 0f), surface.Rotation);
                markers[i].localScale = new Vector3(footprints[i].x, 0.015f, footprints[i].y);
            }
            Changed?.Invoke();
        }

        float MaxDepth()
        {
            float max = 0f;
            for(int i=0;i<footprints.Length;i++) if(i!=2 && i!=3)max=Mathf.Max(max,footprints[i].y);
            return max;
        }

        public string Describe() => surface == null ? "Surface missing" :
            surface.Status + " | " + (LayoutValid ? "2 desk objects + floor suitcase and kiosk clear" : "Room layout incomplete") + " | " + (Confirmed ? "Confirmed" : "Awaiting confirmation");
    }
}

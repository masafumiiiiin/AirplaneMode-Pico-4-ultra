using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.RoomSetup
{
    public sealed class RoomSetupDisplay : MonoBehaviour
    {
        public RoomSurfaceProvider surface;
        public DeskPlacementManager placement;
        public Text statusText;
        public Button virtualDeskButton;
        public Button scanButton;
        public Button confirmButton;
        bool setupActionRequested;

        void Awake()
        {
            if (confirmButton != null) confirmButton.interactable = false;
        }
        void OnEnable()
        {
            if (surface != null) surface.Changed += Refresh;
            if (placement != null) placement.Changed += Refresh;
        }
        void OnDisable()
        {
            if (surface != null) surface.Changed -= Refresh;
            if (placement != null) placement.Changed -= Refresh;
        }
        void Start()
        {
            if (virtualDeskButton != null) virtualDeskButton.onClick.AddListener(() =>
            {
                setupActionRequested = true;
                surface.UseVirtualFallback();
                Refresh();
            });
            if (scanButton != null) scanButton.onClick.AddListener(() =>
            {
                setupActionRequested = true;
                surface.StartNewRoomScan();
                Refresh();
            });
            if (confirmButton != null) confirmButton.onClick.AddListener(() =>
            {
                if (confirmButton.interactable) placement.ConfirmSurface();
            });
            Refresh();
        }
        public void Refresh()
        {
            if (placement == null || surface == null) return;
            if (confirmButton != null) confirmButton.interactable = setupActionRequested &&
                surface.TrackingValid && surface.FloorTrackingValid && placement.LayoutValid;
            if (statusText == null) return;
            string source = surface.Source == SurfaceSource.PicoRoomCapture ? "真实桌面" :
                surface.Source == SurfaceSource.VirtualFallback ? "虚拟桌面" : "桌面未识别";
            source += surface.FloorTrackingValid ? " + 地板" : " · 待识别地板";
            statusText.text = !surface.TrackingValid || !surface.FloorTrackingValid ? source :
                !placement.LayoutValid ? source + " · 空间不足" :
                placement.Confirmed ? source + " · 已确认" : source + " · 待确认";
        }
    }
}

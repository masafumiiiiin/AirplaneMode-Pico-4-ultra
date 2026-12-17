using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace AirplaneMode.CheckIn
{
    [RequireComponent(typeof(Button),typeof(BoxCollider))]
    public sealed class SeatAreaTarget : MonoBehaviour
    {
        public CheckInPanel panel;
        public SeatRegion region;
        public SeatSide side;
        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Select);
            var xr=GetComponent<XRSimpleInteractable>();
            if(xr!=null)xr.selectEntered.AddListener(_=>Select());
        }
        public void Select()
        {
            if(panel?.session==null || !panel.seatPage.gameObject.activeInHierarchy)return;
            panel.session.SetSeat(region,side);panel.Refresh();
        }
    }
}

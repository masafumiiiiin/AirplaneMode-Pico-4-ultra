using UnityEngine;
namespace AirplaneMode.CheckIn
{
    /// <summary>Six selectable cabin areas; anchor order Front L/R, Mid L/R, Rear L/R.</summary>
    public sealed class SeatCutawaySelection : MonoBehaviour
    {
        public Transform marker;
        public Transform[] selectionAnchors;
        public void Refresh(SeatRegion region, SeatSide side)
        {
            if(marker==null)return;
            int index=(int)region*2+(int)side;
            if(selectionAnchors!=null && index>=0 && index<selectionAnchors.Length && selectionAnchors[index]!=null)
            { marker.position=selectionAnchors[index].position;return; }
            float x=region==SeatRegion.Front?-145f:region==SeatRegion.MidWing?0f:145f;
            marker.localPosition=new Vector3(x,side==SeatSide.LeftWindow?14f:-37f,-42f);
        }
    }
}

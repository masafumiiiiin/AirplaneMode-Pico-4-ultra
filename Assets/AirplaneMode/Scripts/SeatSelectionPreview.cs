using UnityEngine;

namespace AirplaneMode.CheckIn
{
    public sealed class SeatSelectionPreview : MonoBehaviour
    {
        public SeatSelectionConfig config;
        public Transform aircraftNose;
        public Transform aircraftTail;
        public Transform selectedMarker;
        Vector3 target;

        void Start()
        {
            if (selectedMarker != null) selectedMarker.gameObject.SetActive(false);
        }

        void Update()
        {
            if (selectedMarker == null || !selectedMarker.gameObject.activeSelf) return;
            if (config != null && config.reducedMotion) selectedMarker.position = target;
            else selectedMarker.position = Vector3.Lerp(selectedMarker.position, target,
                Time.deltaTime * (4f / Mathf.Max(.05f, config == null ? .25f : config.markerMoveSeconds)));
        }

        public Vector3 Point(SeatRegion region, SeatSide side)
        {
            if (aircraftNose == null || aircraftTail == null || config == null) return transform.position;
            float t = region switch
            {
                SeatRegion.Front => config.frontFraction,
                SeatRegion.MidWing => config.midFraction,
                _ => config.rearFraction
            };
            Vector3 direction = (aircraftTail.position - aircraftNose.position).normalized;
            Vector3 lateral = Vector3.Cross(Vector3.up, direction).normalized;
            float sign = side == SeatSide.LeftWindow ? -1f : 1f;
            return Vector3.Lerp(aircraftNose.position, aircraftTail.position, t) +
                lateral * (sign * config.sideOffsetMetres) + Vector3.up * .012f;
        }

        public void Refresh(SeatRegion region, SeatSide side) => target = Point(region, side);

        public void SetVisible(bool visible)
        {
            if (selectedMarker == null) return;
            selectedMarker.gameObject.SetActive(visible);
            if (visible) selectedMarker.position = target;
        }
    }
}

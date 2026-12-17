using UnityEngine;

namespace AirplaneMode.CheckIn
{
    [CreateAssetMenu(menuName = "Airplane Mode/Seat Selection Config")]
    public sealed class SeatSelectionConfig : ScriptableObject
    {
        [Tooltip("Seat marker fraction from aircraft nose to tail, front region. Unitless; default 0.25.")]
        [Range(.1f, .4f)] public float frontFraction = .25f;
        [Tooltip("Seat marker fraction from aircraft nose to tail, mid-wing region. Unitless; default 0.5.")]
        [Range(.4f, .6f)] public float midFraction = .5f;
        [Tooltip("Seat marker fraction from aircraft nose to tail, rear region. Unitless; default 0.75.")]
        [Range(.6f, .9f)] public float rearFraction = .75f;
        [Tooltip("Lateral seat marker offset from fuselage, metres; default 0.014 m.")]
        [Range(.006f, .04f)] public float sideOffsetMetres = .014f;
        [Tooltip("Minimum notional head clearance for later cabin work, metres; default 0.25 m.")]
        [Range(.2f, .6f)] public float headSafetyBoundaryMetres = .25f;
        [Tooltip("Default observation zone; becomes active when scene starts.")]
        public SeatRegion defaultRegion = SeatRegion.MidWing;
        [Tooltip("Default window side; becomes active when scene starts.")]
        public SeatSide defaultSide = SeatSide.LeftWindow;
        [Tooltip("Reduce seat marker movement in the Editor preview.")]
        public bool reducedMotion = false;
        [Tooltip("Marker transition in seconds; default 0.25 s.")]
        [Range(.05f, 1f)] public float markerMoveSeconds = .25f;
    }
}

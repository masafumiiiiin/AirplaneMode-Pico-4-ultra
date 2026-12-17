using UnityEngine;

namespace AirplaneMode.Flights
{
    [CreateAssetMenu(menuName = "Airplane Mode/Flight Search Config")]
    public sealed class FlightSearchConfig : ScriptableObject
    {
        [Min(1)] public int minimumFocusMinutes = 25;
        [Min(1)] public int maximumFocusMinutes = 4320;
        [Min(0)] public int durationToleranceMinutes = 30;
        [Min(1)] public int roundingStepMinutes = 5;
        [Range(1, 12)] public int candidateCount = 3;
        public bool allowSimulatedStudyDuration = true;
        [Range(.03f, .2f)] public float globeRadiusMetres = .071f;
        [Range(.002f, .06f)] public float routeArcHeightMetres = .018f;
        [Range(16, 128)] public int routeSegments = 48;
        [Range(.0005f, .005f)] public float routeWidthMetres = .0015f;
        [Range(.001f, .012f)] public float airportMarkerSizeMetres = .003f;
        [Range(.01f, 1f)] public float globeRotateSensitivity = .16f;
        [Range(1f, 3f)] public float twoHandScaleMaximum = 1.8f;
        [Range(.5f, 1f)] public float twoHandScaleMinimum = .75f;
    }
}

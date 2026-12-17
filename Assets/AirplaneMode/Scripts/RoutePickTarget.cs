using UnityEngine;

namespace AirplaneMode.Flights
{
    public sealed class RoutePickTarget : MonoBehaviour
    {
        public GlobeRouteDisplay display;
        public FlightRouteSample route;
        public bool useCurrentRoute;

        public void Activate()
        {
            if (display == null) return;
            var selected = useCurrentRoute ? display.CurrentRoute : route;
            if (selected == null) return;
            display.panel?.ShowRoute(selected);
        }
    }
}

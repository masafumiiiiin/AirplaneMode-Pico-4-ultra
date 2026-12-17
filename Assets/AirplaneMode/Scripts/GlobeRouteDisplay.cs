using System.Collections.Generic;
using UnityEngine;

namespace AirplaneMode.Flights
{
    public sealed class GlobeRouteDisplay : MonoBehaviour
    {
        public FlightSearchSession session;
        public FlightSearchConfig config;
        public Transform spinningEarth;
        public Material routeMaterial;
        public Material selectedRouteMaterial;
        public Material markerMaterial;
        public Transform airplaneToken;
        public Transform airplanePickTarget;
        public bool faceSelectedRoute;
        public bool selectedOnly;
        public bool hideRoutePickVisuals;
        public FlightSearchPanel panel;
        public float tokenSecondsPerLap = 8f;
        [Tooltip("Visible sphere radius in spinningEarth local metres. Zero uses config.globeRadiusMetres.")]
        public float routeSurfaceRadiusMetres;
        public FlightRouteSample CurrentRoute => selected;
        float SurfaceRadius => routeSurfaceRadiusMetres > 0f ? routeSurfaceRadiusMetres : config.globeRadiusMetres;
        readonly List<LineRenderer> lines = new();
        readonly List<GameObject> markers = new();
        FlightRouteSample selected;
        Vector3 startScale;
        float animationTime;

        void Start()
        {
            if (spinningEarth == null || config == null || session?.Data == null) return;
            startScale = spinningEarth.localScale;
            foreach (var airport in session.Data.airports)
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = "Airport · " + airport.iata;
                marker.transform.SetParent(spinningEarth, false);
                marker.transform.localPosition = FlightRouteMath.Surface(airport.latitude, airport.longitude) * (SurfaceRadius + .0005f);
                marker.transform.localScale = Vector3.one * config.airportMarkerSizeMetres;
                Destroy(marker.GetComponent<Collider>());
                marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
                markers.Add(marker);
            }
            foreach (var route in session.Data.routes)
            {
                var go = new GameObject("Route · " + route.id);
                go.transform.SetParent(spinningEarth, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.loop = false;
                line.positionCount = config.routeSegments + 1;
                line.widthMultiplier = config.routeWidthMetres;
                line.numCapVertices = 3;
                line.material = routeMaterial;
                var from = session.Airport(route.from);
                var to = session.Airport(route.to);
                if (from == null || to == null) { Debug.LogError("Unknown airport in " + route.id); continue; }
                for (int i = 0; i <= config.routeSegments; i++)
                    line.SetPosition(i, FlightRouteMath.Arc(from, to, i / (float)config.routeSegments,
                        SurfaceRadius, config.routeArcHeightMetres));
                lines.Add(line);
                for (int pickIndex = 1; pickIndex <= 3; pickIndex++)
                {
                    float t = pickIndex * .25f;
                    var pick = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    pick.name = "Tap route · " + route.id + " · " + pickIndex;
                    pick.transform.SetParent(spinningEarth, false);
                    pick.transform.localPosition = FlightRouteMath.Arc(from, to, t,
                        SurfaceRadius, config.routeArcHeightMetres);
                    pick.transform.localScale = Vector3.one * .005f;
                    pick.GetComponent<Renderer>().sharedMaterial = markerMaterial;
                    pick.GetComponent<Renderer>().enabled = !hideRoutePickVisuals;
                    pick.GetComponent<SphereCollider>().radius = 1.4f;
                    var target = pick.AddComponent<RoutePickTarget>();
                    target.display = this; target.route = route;
                }
            }
            if (selectedOnly)
            {
                FlightRouteSample requested=null;
                if(!string.IsNullOrEmpty(session.selectedRouteId))
                    foreach(var route in session.Data.routes)
                        if(route.id==session.selectedRouteId){requested=route;break;}
                if(requested!=null)Select(requested);
                else ClearSelection();
            }
            else if (session.Data.routes.Length > 0)
            {
                FlightRouteSample initial = selected;
                if (initial == null)
                    foreach (var route in session.Data.routes)
                        if (route.id == session.selectedRouteId) { initial = route; break; }
                Select(initial ?? session.Data.routes[0]);
            }
        }

        void Update()
        {
            if (selected == null || airplaneToken == null || session == null || config == null) return;
            var from = session.Airport(selected.from);
            var to = session.Airport(selected.to);
            if (from == null || to == null) return;
            animationTime += Time.deltaTime;
            float t = Mathf.Repeat(animationTime / Mathf.Max(.5f, tokenSecondsPerLap), 1f);
            airplaneToken.localPosition = FlightRouteMath.Arc(from, to, t, SurfaceRadius, config.routeArcHeightMetres);
            if (airplanePickTarget != null) airplanePickTarget.localPosition = airplaneToken.localPosition;
            var next = FlightRouteMath.Arc(from, to, Mathf.Min(t + .005f, 1f), SurfaceRadius, config.routeArcHeightMetres);
            airplaneToken.localRotation = Quaternion.LookRotation((next - airplaneToken.localPosition).normalized,
                airplaneToken.localPosition.normalized);
        }

        public void Select(FlightRouteSample route)
        {
            if (route == null) { ClearSelection(); return; }
            selected = route;
            animationTime = 0;
            if (airplaneToken != null) airplaneToken.gameObject.SetActive(true);
            if (airplanePickTarget != null) airplanePickTarget.gameObject.SetActive(true);
            if (session != null && selectedOnly) session.selectedRouteId = route.id;
            if (faceSelectedRoute && spinningEarth != null && Camera.main != null)
            {
                var from = session.Airport(route.from);
                var to = session.Airport(route.to);
                if (from != null && to != null)
                {
                    Vector3 midpoint = (FlightRouteMath.Surface(from.latitude, from.longitude) +
                                        FlightRouteMath.Surface(to.latitude, to.longitude)).normalized;
                    Vector3 towardView = spinningEarth.parent.InverseTransformDirection(
                        (Camera.main.transform.position - spinningEarth.position).normalized);
                    spinningEarth.localRotation = Quaternion.FromToRotation(midpoint, towardView);
                }
            }
            for (int i = 0; i < lines.Count && i < session.Data.routes.Length; i++)
            {
                bool active = session.Data.routes[i].id == route.id;
                lines[i].enabled = !selectedOnly || active;
                lines[i].material = active ? selectedRouteMaterial : routeMaterial;
                lines[i].widthMultiplier = config.routeWidthMetres * (active ? 2.2f : 1f);
            }
            if (selectedOnly)
            {
                for (int i = 0; i < markers.Count && i < session.Data.airports.Length; i++)
                {
                    string iata = session.Data.airports[i].iata;
                    markers[i].SetActive(iata == route.from || iata == route.to);
                }
                foreach (var pick in spinningEarth.GetComponentsInChildren<RoutePickTarget>(true))
                    if (pick.route != null) pick.gameObject.SetActive(pick.route.id == route.id);
            }
        }

        public void ClearSelection()
        {
            selected = null;
            if (session != null && selectedOnly) session.selectedRouteId = null;
            foreach (var line in lines) if (line != null) line.enabled = false;
            foreach (var marker in markers) if (marker != null) marker.SetActive(false);
            if (airplaneToken != null) airplaneToken.gameObject.SetActive(false);
            if (airplanePickTarget != null) airplanePickTarget.gameObject.SetActive(false);
            if (spinningEarth != null)
                foreach (var pick in spinningEarth.GetComponentsInChildren<RoutePickTarget>(true))
                    pick.gameObject.SetActive(false);
        }

        public void Rotate(float deltaDegrees)
        {
            if (spinningEarth != null) spinningEarth.Rotate(Vector3.up, deltaDegrees * config.globeRotateSensitivity, Space.Self);
        }

        public void SetTwoHandScale(float distanceRatio)
        {
            if (spinningEarth != null) spinningEarth.localScale = startScale *
                Mathf.Clamp(distanceRatio, config.twoHandScaleMinimum, config.twoHandScaleMaximum);
        }
    }
}

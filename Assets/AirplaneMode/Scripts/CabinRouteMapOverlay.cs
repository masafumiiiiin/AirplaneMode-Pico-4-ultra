using AirplaneMode.Flights;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Cabin
{
    /// <summary>Zooms the flat Earth map to the selected great-circle route and moves its plane marker.</summary>
    public sealed class CabinRouteMapOverlay : MonoBehaviour
    {
        public CabinExperienceController cabin;
        public RawImage earth;
        public RectTransform routeLayer;
        public Image[] routeSegments;
        public RectTransform aircraft;
        public Text originCode, destinationCode;
        public Image originDot, destinationDot;
        [Range(.08f,.45f)] public float marginFraction = .18f;
        [Range(1f,6f)] public float routeWidthPixels = 2.5f;
        FlightRouteSample selected;
        AirportSample from, to;
        float minLon, maxLon, minLat, maxLat;

        void Update()
        {
            var search = cabin?.session?.search;
            if (search?.Data?.routes == null) return;
            string routeId = cabin.session.RouteId;
            if (selected == null || selected.id != routeId)
            {
                selected = null;
                foreach (var route in search.Data.routes)
                    if (route.id == routeId) { selected = route; break; }
                if (selected == null) return;
                from = search.Airport(selected.from);
                to = search.Airport(selected.to);
                if (from == null || to == null) return;
                ConfigureMap();
            }
            if (aircraft != null)
            {
                float t = cabin.JourneyProgress;
                aircraft.anchoredPosition = Project(t);
                float a = Mathf.Clamp01(t + .006f);
                Vector2 tangent = Project(a) - Project(Mathf.Max(0,t-.006f));
                if (tangent.sqrMagnitude > .001f)
                    aircraft.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg);
            }
        }

        void ConfigureMap()
        {
            float aLon = (float)from.longitude, bLon = (float)to.longitude;
            if (bLon-aLon > 180) bLon -= 360;
            else if (aLon-bLon > 180) bLon += 360;
            float lonPad = Mathf.Max(10,Mathf.Abs(bLon-aLon)*marginFraction);
            float latPad = Mathf.Max(8,Mathf.Abs((float)(to.latitude-from.latitude))*marginFraction);
            minLon = Mathf.Min(aLon,bLon)-lonPad;
            maxLon = Mathf.Max(aLon,bLon)+lonPad;
            minLat = Mathf.Max(-85,Mathf.Min((float)from.latitude,(float)to.latitude)-latPad);
            maxLat = Mathf.Min(85,Mathf.Max((float)from.latitude,(float)to.latitude)+latPad);
            earth.uvRect = new Rect((minLon+180)/360,(minLat+90)/180,
                (maxLon-minLon)/360,(maxLat-minLat)/180);
            if (earth.material != null)
                earth.material.SetVector("_UvRect", new Vector4(earth.uvRect.x, earth.uvRect.y,
                    earth.uvRect.width, earth.uvRect.height));
            originCode.text = from.iata;
            destinationCode.text = to.iata;
            originCode.rectTransform.anchoredPosition = Project(0)+new Vector2(0,-22);
            destinationCode.rectTransform.anchoredPosition = Project(1)+new Vector2(0,22);
            originDot.rectTransform.anchoredPosition = Project(0);
            destinationDot.rectTransform.anchoredPosition = Project(1);
            for (int i=0;i<routeSegments.Length;i++)
            {
                Vector2 p = Project(i/(float)routeSegments.Length);
                Vector2 q = Project((i+1f)/routeSegments.Length);
                var rect = routeSegments[i].rectTransform;
                rect.anchoredPosition = (p+q)*.5f;
                rect.sizeDelta = new Vector2((q-p).magnitude,routeWidthPixels);
                rect.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(q.y-p.y,q.x-p.x)*Mathf.Rad2Deg);
            }
        }

        Vector2 Project(float t)
        {
            Vector3 v = Vector3.Slerp(FlightRouteMath.Surface(from.latitude,from.longitude),
                FlightRouteMath.Surface(to.latitude,to.longitude),t).normalized;
            float lon = Mathf.Atan2(v.x,-v.z)*Mathf.Rad2Deg;
            float lat = Mathf.Asin(v.y)*Mathf.Rad2Deg;
            while (lon < minLon) lon += 360;
            while (lon > maxLon) lon -= 360;
            Vector2 size = routeLayer.rect.size;
            return new Vector2(((lon-minLon)/(maxLon-minLon)-.5f)*size.x,
                ((lat-minLat)/(maxLat-minLat)-.5f)*size.y);
        }
    }
}


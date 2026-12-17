using NUnit.Framework;
using UnityEngine;
namespace AirplaneMode.FlightSelection.Tests
{
    public sealed class GlobeGeometryTests
    {
        [Test] public void RouteHeightIncreasesWithAirportSeparationWithoutMovingEndpoints()
        {
            var sin=GlobeGeometry.Surface(1.3502,103.994);var kul=GlobeGeometry.Surface(2.7456,101.71);var paris=GlobeGeometry.Surface(49.009,2.5541);
            float shortHeight=GlobeGeometry.DistanceArcHeight(sin,kul,.004f,.045f),longHeight=GlobeGeometry.DistanceArcHeight(sin,paris,.004f,.045f);
            Assert.Greater(longHeight,shortHeight);Assert.Greater(shortHeight,.004f);Assert.LessOrEqual(longHeight,.045f);
            Assert.AreEqual(0,GlobeGeometry.DistanceArcHeight(sin,sin,.004f,.045f),.00001f);
            Assert.Less(Vector3.Distance(GlobeGeometry.Arc(sin,paris,0,.325f,longHeight),sin*.325f),.00001f);
            Assert.Less(Vector3.Distance(GlobeGeometry.Arc(sin,paris,1,.325f,longHeight),paris*.325f),.00001f);
        }
        [TestCase(1f)][TestCase(1.65f)][TestCase(3f)]
        public void SphericalLensPreservesBoundsAndAirportRouteEndpoints(float zoom)
        {
            var axis=GlobeGeometry.Surface(1.35,104);
            var p=GlobeGeometry.Surface(35.68,139.76)*.325f;
            var projected=GlobeGeometry.Lens(p,axis,zoom);
            Assert.AreEqual(.325f,projected.magnitude,.00001f);
            Assert.GreaterOrEqual(Vector3.Angle(axis,projected)+.001f,Vector3.Angle(axis,p));
            Assert.Less(Vector3.Distance(GlobeGeometry.Lens(axis*.325f,axis,zoom),axis*.325f),.00001f);
            Assert.Less(Vector3.Distance(GlobeGeometry.Lens(GlobeGeometry.Arc(p,axis,0,.325f,.045f),axis,zoom),projected),.00001f);
        }
        [TestCase(0,0)]
        [TestCase(1.3502,103.994)]
        [TestCase(49.009,2.5541)]
        [TestCase(90,0)]
        [TestCase(-90,0)]
        public void CityLabelIsTangentAndFacesOutward(double latitude,double longitude)
        {
            var normal=GlobeGeometry.Surface(latitude,longitude);
            var rotation=GlobeGeometry.TangentLabelRotation(normal);
            Assert.Greater(Vector3.Dot(rotation*Vector3.back,normal),.9999f);
            Assert.Less(Mathf.Abs(Vector3.Dot(rotation*Vector3.up,normal)),.0001f);
            Assert.Less(Mathf.Abs(Vector3.Dot(rotation*Vector3.right,normal)),.0001f);
        }
        [Test] public void RouteEndpointsStayOnAirportSurface()
        {
            var sin=GlobeGeometry.Surface(1.3502,103.9940);var cdg=GlobeGeometry.Surface(49.009,2.5541);
            Assert.Less(Vector3.Distance(GlobeGeometry.Arc(sin,cdg,0,.325f,.045f),sin*.325f),.00001f);
            Assert.Less(Vector3.Distance(GlobeGeometry.Arc(sin,cdg,1,.325f,.045f),cdg*.325f),.00001f);
            Assert.Greater(GlobeGeometry.Arc(sin,cdg,.5f,.325f,.045f).magnitude,.325f);
        }
        [Test] public void DateLineAndAntipodesRemainFinite()
        {
            var a=GlobeGeometry.Surface(0,179);var b=GlobeGeometry.Surface(0,-179);
            Assert.Less(Vector3.Angle(a,GlobeGeometry.Arc(a,b,.5f,1,0)),2);
            var middle=GlobeGeometry.Arc(Vector3.forward,Vector3.back,.5f,1,.1f);
            Assert.IsFalse(float.IsNaN(middle.x));Assert.AreEqual(1.1f,middle.magnitude,.0001f);
        }
        [Test] public void ZoomHysteresisDoesNotFlicker()
        {
            Assert.AreEqual(GlobeDetailLevel.Global,GlobeGeometry.Detail(1.4f,GlobeDetailLevel.Global));
            Assert.AreEqual(GlobeDetailLevel.Regional,GlobeGeometry.Detail(1.4f,GlobeDetailLevel.Regional));
            Assert.AreEqual(GlobeDetailLevel.City,GlobeGeometry.Detail(2.1f,GlobeDetailLevel.City));
            Assert.AreEqual(GlobeDetailLevel.Regional,GlobeGeometry.Detail(2.1f,GlobeDetailLevel.Regional));
        }
    }
}

using System;
namespace AirplaneMode.FlightSelection
{
    public enum RecommendationSort { BestTime, DistanceDescending }
    public static class RecommendationOrdering
    {
        // Airport-to-airport great-circle kilometres, never an inferred flight duration.
        public static double DistanceKm(AirportRecord a,AirportRecord b)
        {
            double k=Math.PI/180,lat=(b.latitude-a.latitude)*k,lon=(b.longitude-a.longitude)*k;
            double h=Math.Pow(Math.Sin(lat*.5),2)+Math.Cos(a.latitude*k)*Math.Cos(b.latitude*k)*Math.Pow(Math.Sin(lon*.5),2);
            return 12742*Math.Asin(Math.Sqrt(Math.Min(1,Math.Max(0,h))));
        }
    }
}

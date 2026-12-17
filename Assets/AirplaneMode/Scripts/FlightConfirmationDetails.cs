using System;
using System.Linq;
using TMPro;
using UnityEngine;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.Flights
{
    // All presentation lives in UI05 prefab; binding changes text/icon data only.
    public sealed class FlightConfirmationDetails : MonoBehaviour
    {
        public TMP_Text originName,destinationName,departureTime,arrivalTime,arrivalDay,distance;
        public FlightUIIcon departureIcon,arrivalIcon;
        public void Bind(RouteRecord route,RouteCatalogData catalog)
        {
            if(route==null||catalog==null){
                foreach(var text in new[]{originName,destinationName,departureTime,arrivalTime,arrivalDay,distance})if(text!=null)text.text="";
                if(departureIcon!=null)departureIcon.gameObject.SetActive(false);if(arrivalIcon!=null)arrivalIcon.gameObject.SetActive(false);
                return;
            }
            var from=catalog.airports.FirstOrDefault(a=>a.airportId==route.originAirportId);
            var to=catalog.airports.FirstOrDefault(a=>a.airportId==route.destinationAirportId);
            if(originName!=null)originName.text=from?.name??route.originAirportId;
            if(destinationName!=null)destinationName.text=to?.name??route.destinationAirportId;
            if(departureTime!=null)departureTime.text=RecommendedRouteView.RecordedTime(route.departureLocal,route.departureUtc,"Departs");
            if(arrivalTime!=null)arrivalTime.text=RecommendedRouteView.RecordedTime(route.arrivalLocal,route.arrivalUtc,"Arrives");
            int? days=RecommendedRouteView.ArrivalDayOffset(route);
            if(arrivalDay!=null){arrivalDay.text=days.HasValue&&days.Value!=0?(days.Value>0?"+":"")+days.Value+(Math.Abs(days.Value)==1?" day":" days"):"";arrivalDay.gameObject.SetActive(days.HasValue&&days.Value!=0);}
            if(distance!=null)distance.text=from==null||to==null?"—":Math.Round(RecommendationOrdering.DistanceKm(from,to)).ToString("N0")+" km";
            BindIcon(departureIcon,route.departureLocal,route.departureUtc);BindIcon(arrivalIcon,route.arrivalLocal,route.arrivalUtc);
        }
        static void BindIcon(FlightUIIcon icon,string local,string utc)
        {
            if(icon==null)return;
            bool valid=DateTimeOffset.TryParse(local,out var time);int hour=time.Hour;
            if(!valid){valid=DateTimeOffset.TryParse(utc,out time);hour=time.UtcDateTime.Hour;}
            icon.gameObject.SetActive(valid);if(valid){icon.kind=RecommendedRouteView.PeriodForHour(hour);icon.SetVerticesDirty();}
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.Flights
{
    public sealed class ContinentPreferenceTouch:MonoBehaviour
    {
        public Toggle toggle;
        public void Press(){if(toggle!=null&&toggle.interactable)toggle.isOn=!toggle.isOn;}
    }
}

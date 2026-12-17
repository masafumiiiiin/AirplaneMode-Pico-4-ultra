using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Home
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HandPressTarget : MonoBehaviour
    {
        public Button button;
        public AirplaneMode.UI.SearchKeyboardInput searchInput;
        public void Press()
        {
            if(searchInput!=null){searchInput.Open();return;}
            if (button != null && button.interactable) button.onClick.Invoke();
        }
    }
}

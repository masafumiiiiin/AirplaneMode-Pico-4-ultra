using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.FlightSelection;

namespace AirplaneMode.PassportV4
{
    public sealed class PassportAirportRow : MonoBehaviour
    {
        public Button button;
        public TMP_Text nameLabel, codeLabel, heading;
        public BoxCollider hit;
        string airportId;

        public void Bind(PassportProfileController owner)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => owner.SelectAirport(airportId));
        }

        public void Show(AirportRecord airport, string country, float y, float height,
            PassportAirportDirectory directory, string selected)
        {
            gameObject.SetActive(true);
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(0, -y);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            bool row = airport != null;
            button.interactable = row;
            button.image.enabled = row;
            hit.enabled = row;
            nameLabel.gameObject.SetActive(row);
            codeLabel.gameObject.SetActive(false);
            heading.gameObject.SetActive(!row);
            airportId = airport?.airportId;
            if (!row)
            {
                heading.text = country;
                return;
            }

            hit.center = new Vector3(rect.rect.width * .5f, -height * .5f, 0);
            hit.size = new Vector3(rect.rect.width, height, 6);
            var style = GetComponent<PassportNavButton>();
            button.image.material = airportId == selected ? style.selectedMaterial : style.defaultMaterial;
            nameLabel.text = directory.City(airport).name + "\n" + airport.name;
        }
    }
}

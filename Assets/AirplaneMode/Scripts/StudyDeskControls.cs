using AirplaneMode.Cabin;
using AirplaneMode.Home;
using AirplaneMode.RoomSetup;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace AirplaneMode.UI
{
    public sealed class StudyDeskControls : MonoBehaviour
    {
        public CabinExperienceController cabin;
        public SpatialObjectMenu home;
        public RoomSurfaceProvider surface;
        public Canvas dockCanvas;
        public Canvas mealCanvas;
        public Button hudButton, modelsButton;
        bool visible;

        void Start()
        {
            hudButton.onClick.AddListener(ToggleHud);
            modelsButton.onClick.AddListener(ToggleModels);
            dockCanvas.gameObject.SetActive(false);
            if (mealCanvas != null) mealCanvas.gameObject.SetActive(false);
        }

        void Update()
        {
            bool shouldShow=cabin!=null && cabin.started && cabin.mode!=CabinMode.None;
            if(shouldShow!=visible)
            {
                visible=shouldShow;
                if(visible)
                {
                    PlaceControls();
                    home?.SetStudyModelsVisible(false);
                }
                dockCanvas.gameObject.SetActive(visible);
            }
            if(visible && modelsButton?.image!=null)
                modelsButton.image.color=home!=null && home.StudyModelsVisible?
                    new Color(.28f,.82f,1f):Color.white;
        }

        public void ToggleHud()
        {
            if(cabin?.hudRoot==null)return;
            if(cabin.hudRoot.gameObject.activeSelf)cabin.CloseHud();
            else cabin.OpenHud();
        }

        public void ToggleModels()
        {
            if(home!=null)home.SetStudyModelsVisible(!home.StudyModelsVisible);
        }

        void PlaceControls()
        {
            if(surface==null || !surface.TrackingValid)return;
            dockCanvas.transform.SetPositionAndRotation(surface.Center+
                surface.Rotation*new Vector3(0,.025f,-surface.Size.y*.5f+.085f),
                surface.Rotation*Quaternion.Euler(-90f,0,0));
        }
    }

}

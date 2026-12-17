using AirplaneMode.Flights;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirplaneMode.Home
{
    public sealed class GlobeSpinInput : MonoBehaviour
    {
        public GlobeRouteDisplay display;
        public FlightSelectionGlobeAdapter selectionGlobe;
        public void Rotate(float degrees){if(selectionGlobe!=null)selectionGlobe.Rotate(degrees);else display?.Rotate(degrees);}
        public void SetTwoHandScale(float ratio){if(selectionGlobe!=null)selectionGlobe.ScaleHands(ratio);else display?.SetTwoHandScale(ratio);}
        public SphereCollider touchSphere;
        bool dragging;
        Vector2 lastMouse;

        void Update()
        {
#if UNITY_EDITOR
            if (Mouse.current == null || Camera.main == null || (display == null && selectionGlobe==null) || touchSphere == null) return;
            var mouse = Mouse.current;
            Vector2 point = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if(UnityEngine.EventSystems.EventSystem.current!=null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())return;
                var ray = Camera.main.ScreenPointToRay(point);
                if(Physics.Raycast(ray,out var routeHit,5f)&&routeHit.collider.GetComponentInParent<GlobeRouteClickTarget>() is GlobeRouteClickTarget routeTarget){routeTarget.Press();dragging=false;return;}
                dragging = Physics.Raycast(ray, out var hit, 5f) && hit.collider == touchSphere;
                lastMouse = point;
            }
            if (dragging && mouse.leftButton.isPressed)
            {
                if(selectionGlobe!=null){selectionGlobe.SetInteraction(true);selectionGlobe.RotateDrag((point-lastMouse)*selectionGlobe.dragDegreesPerPixel);}
                else Rotate((point.x - lastMouse.x) * .35f);
                lastMouse = point;
            }
            if (mouse.leftButton.wasReleasedThisFrame){dragging=false;selectionGlobe?.SetInteraction(false);}
            if(selectionGlobe!=null && Mathf.Abs(mouse.scroll.ReadValue().y)>.01f)
            {
                if(UnityEngine.EventSystems.EventSystem.current!=null&&UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())return;
                var ray=Camera.main.ScreenPointToRay(point);
                if(touchSphere.Raycast(ray,out var hit,5f))selectionGlobe.SetLogicalZoom(selectionGlobe.logicalZoom+mouse.scroll.ReadValue().y*.001f);
            }
#endif
        }
    }
}

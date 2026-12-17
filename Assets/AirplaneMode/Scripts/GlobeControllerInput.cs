using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace AirplaneMode.Flights
{
    // XRI controller rays and direct interactors share the same adapter as hand tracking.
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class GlobeControllerInput:MonoBehaviour,IXRSelectFilter
    {
        public bool canProcess=>isActiveAndEnabled;
        public bool Process(IXRSelectInteractor interactor,IXRSelectInteractable interactable)
        {
            // UI wins even if the ray also intersects the globe behind it.
            return !(interactor is XRRayInteractor ray&&ray.TryGetCurrentUIRaycastResult(out var hit)&&hit.isValid);
        }
        public FlightSelectionGlobeAdapter globe;
        XRSimpleInteractable target;
        Quaternion previousRotation;
        float baselineDistance;
        int previousCount;
        void Awake()
        {
            target=GetComponent<XRSimpleInteractable>();target.selectMode=InteractableSelectMode.Multiple;
            target.selectFilters.Add(this);
            target.selectEntered.AddListener(OnEnter);target.selectExited.AddListener(OnExit);
        }
        void OnEnter(SelectEnterEventArgs args)
        {
            previousCount=0;globe.SetInteraction(true);
        }
        void OnExit(SelectExitEventArgs args){previousCount=0;globe.SetInteraction(target.interactorsSelecting.Count>0);}
        void Update()
        {
            if(globe==null||target.interactorsSelecting.Count==0)return;
            int count=target.interactorsSelecting.Count;
            var first=target.interactorsSelecting[0].GetAttachTransform(target);
            if(count>1)
            {
                float distance=Vector3.Distance(first.position,target.interactorsSelecting[1].GetAttachTransform(target).position);
                if(previousCount<2){baselineDistance=Mathf.Max(.001f,distance);globe.BeginScale();}
                else globe.ScaleHands(distance/baselineDistance);
            }
            else if(previousCount==1)
            {
                Quaternion delta=first.rotation*Quaternion.Inverse(previousRotation);
                globe.transform.rotation=delta*globe.transform.rotation;
            }
            previousRotation=first.rotation;previousCount=count;
        }
        void OnDisable(){if(globe!=null)globe.SetInteraction(false);previousCount=0;}
    }
}

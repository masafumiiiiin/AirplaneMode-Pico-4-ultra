using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
namespace AirplaneMode.Flights
{
    // One interactable per route; sixteen slim capsules follow the rendered arc.
    // No middle marker, invisible full-sphere trigger or per-frame mesh cooking.
    public sealed class GlobeRouteClickTarget:MonoBehaviour,IPointerClickHandler,IXRSelectFilter
    {
        public FlightSelectionGlobeAdapter globe;
        public string routeId;
        public float hitRadius=.007f;
        CapsuleCollider[] pieces;
        public bool canProcess=>isActiveAndEnabled;
        public bool Process(IXRSelectInteractor interactor,IXRSelectInteractable target)=>!(interactor is XRRayInteractor ray&&ray.TryGetCurrentUIRaycastResult(out var hit)&&hit.isValid);
        public void Sync(LineRenderer line,string id,bool enabled)
        {
            routeId=id;
            if(pieces==null){
                pieces=new CapsuleCollider[16];for(int i=0;i<pieces.Length;i++){var go=new GameObject("Route hit segment "+i);go.transform.SetParent(transform,false);pieces[i]=go.AddComponent<CapsuleCollider>();pieces[i].direction=2;}
                var xr=gameObject.AddComponent<XRSimpleInteractable>();xr.colliders.Clear();foreach(var part in pieces)xr.colliders.Add(part);xr.selectFilters.Add(this);xr.selectEntered.AddListener(_=>Press());
            }
            for(int i=0;i<pieces.Length;i++){
                var piece=pieces[i];piece.enabled=enabled&&line.positionCount>1;if(!piece.enabled)continue;
                int a=Mathf.RoundToInt(i*(line.positionCount-1)/(float)pieces.Length),b=Mathf.RoundToInt((i+1)*(line.positionCount-1)/(float)pieces.Length);
                var p=line.GetPosition(a);var q=line.GetPosition(b);piece.transform.localPosition=(p+q)*.5f;piece.transform.localRotation=Quaternion.LookRotation((q-p).normalized);piece.radius=hitRadius;piece.height=Vector3.Distance(p,q)+hitRadius*2;
            }
        }
        public void Press(){if(globe!=null&&!globe.InteractionActive)globe.selection.PickRecommendation(routeId);}
        public void OnPointerClick(PointerEventData data){Press();}
    }
}

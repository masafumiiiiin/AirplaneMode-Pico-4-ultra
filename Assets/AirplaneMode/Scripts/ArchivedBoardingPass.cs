using AirplaneMode.Archive;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirplaneMode.Home
{
    [RequireComponent(typeof(BoxCollider),typeof(Rigidbody),typeof(XRGrabInteractable))]
    public sealed class ArchivedBoardingPass : MonoBehaviour
    {
        public string recordId;
        public FlightArchiveController archive;
        public PassportArchiveView passport;
        public SuitcaseStickerSurface suitcase;
        public bool IsPasted { get; private set; }
        bool dragging;
        Vector3 dragOffset;

        void Awake()
        {
            var body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            GetComponent<XRGrabInteractable>().selectExited.AddListener(_=>TrySnap());
        }

        void Update()
        {
#if UNITY_EDITOR
            var mouse=Mouse.current;
            var camera=Camera.main;
            if(mouse==null||camera==null)return;
            if(mouse.leftButton.wasPressedThisFrame)
            {
                var ray=camera.ScreenPointToRay(mouse.position.ReadValue());
                if(Physics.Raycast(ray,out var hit,5f) && hit.collider.transform==transform)
                { dragging=true;dragOffset=transform.position-hit.point;transform.SetParent(null,true);IsPasted=false; }
            }
            if(dragging && mouse.leftButton.isPressed)
            {
                var ray=camera.ScreenPointToRay(mouse.position.ReadValue());
                var plane=new Plane(-camera.transform.forward,transform.position);
                if(plane.Raycast(ray,out var distance))transform.position=ray.GetPoint(distance)+dragOffset;
            }
            if(dragging && mouse.leftButton.wasReleasedThisFrame){dragging=false;TrySnap();}
#endif
        }

        public void BuildLabel(FlightRecord record,Font font)
        {
            var canvasObject=new GameObject("Printed boarding pass text",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform,false);
            canvasObject.transform.localPosition=new Vector3(0,0,.51f);
            canvasObject.transform.localScale=new Vector3(.005f,.01f,1f);
            var rect=(RectTransform)canvasObject.transform;rect.sizeDelta=new Vector2(180,95);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
            var textObject=new GameObject("Route and date",typeof(RectTransform),typeof(Text));
            textObject.transform.SetParent(canvasObject.transform,false);
            var label=textObject.GetComponent<Text>();label.font=font;
            label.text="BOARDING PASS\n"+record.routeId.Replace("-","  →  ")+"\n"+record.completedUtc.Substring(0,Mathf.Min(10,record.completedUtc.Length));
            label.fontSize=19;label.color=new Color(.16f,.22f,.35f);label.alignment=TextAnchor.MiddleCenter;
            ((RectTransform)textObject.transform).sizeDelta=rect.sizeDelta;
        }

        public void TrySnap()
        {
            if(suitcase!=null)suitcase.TrySnap(this);
        }
        public void MarkPasted()
        {
            IsPasted=true;
            var record=archive?.store?.Find(recordId);
            if(record==null)return;
            record.pasted=true;
            archive.store.Save();
            passport?.ShowPage(1);
        }
    }
}

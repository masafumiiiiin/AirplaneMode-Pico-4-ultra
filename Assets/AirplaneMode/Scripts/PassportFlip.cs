using UnityEngine;

namespace AirplaneMode.Home
{
    public sealed class PassportFlip : MonoBehaviour
    {
        [Tooltip("Prototype cover and embossed details. Reassign when replacing the mesh.")] public Transform[] coverParts;
        [Tooltip("Cover opening angle around the right book spine, degrees.")][Range(90,180)] public float openAngle = 174f;
        [Tooltip("Cover transition duration, seconds.")][Range(0.2f,1.2f)] public float flipSeconds = 0.6f;
        public GameObject recordPage;
        public bool IsOpen { get; private set; }
        Transform hinge;
        Quaternion closedRotation;

        void Start()
        {
            if (coverParts == null || coverParts.Length == 0 || coverParts[0] == null) return;
            var renderer = coverParts[0].GetComponent<Renderer>();
            if (renderer == null) return;
            var go = new GameObject("Cover Hinge");
            hinge = go.transform;
            hinge.SetParent(transform, false);
            var localBounds=renderer.localBounds;
            var right = transform.InverseTransformPoint(coverParts[0].TransformPoint(
                new Vector3(localBounds.max.x,0,0)));
            hinge.localPosition = new Vector3(right.x, 0, 0);
            foreach (var part in coverParts) if (part != null) part.SetParent(hinge, true);
            closedRotation = hinge.localRotation;
        }

        void Update()
        {
            if (hinge == null) return;
            var target = closedRotation * Quaternion.Euler(0, 0, IsOpen ? -openAngle : 0);
            hinge.localRotation = Quaternion.Slerp(hinge.localRotation, target, Time.deltaTime * (3f / Mathf.Max(.05f, flipSeconds)));
            if(recordPage!=null)recordPage.SetActive(IsOpen);
        }

        public void Toggle() => IsOpen = !IsOpen;
        public void Close() => IsOpen = false;
    }
}

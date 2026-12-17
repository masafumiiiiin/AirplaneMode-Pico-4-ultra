using UnityEngine;

namespace AirplaneMode.Home
{
    public sealed class CollectionCaseOpen : MonoBehaviour
    {
        [Tooltip("Animated lid pivot at the rear edge.")] public Transform lidHinge;
        [Range(75f,125f)] public float openDegrees=103f;
        [Range(.2f,1f)] public float openSeconds=.55f;
        public Vector3 hingeAxis = Vector3.right;
        public bool IsOpen { get; private set; }
        void Update()
        {
            if(lidHinge==null)return;
            var target=Quaternion.AngleAxis(IsOpen?openDegrees:0,hingeAxis.normalized);
            lidHinge.localRotation=Quaternion.Slerp(lidHinge.localRotation,target,Time.deltaTime*3f/Mathf.Max(.05f,openSeconds));
        }
        public void Toggle()=>IsOpen=!IsOpen;
    }
}

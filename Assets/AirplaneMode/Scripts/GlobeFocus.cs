using UnityEngine;

namespace AirplaneMode.Home
{
    public sealed class GlobeFocus : MonoBehaviour
    {
        [Range(1f,2f)] public float expandedScale=1.55f;
        [Range(.04f,.25f)] public float liftMetres=.11f;
        [Range(.15f,1f)] public float transitionSeconds=.42f;
        public bool Expanded { get; private set; }
        Vector3 initialScale,initialPosition;
        void Awake(){initialScale=transform.localScale;initialPosition=transform.localPosition;}
        void Update()
        {
            float t=Time.deltaTime/Mathf.Max(.05f,transitionSeconds);
            transform.localScale=Vector3.Lerp(transform.localScale,initialScale*(Expanded?expandedScale:1f),t);
            transform.localPosition=Vector3.Lerp(transform.localPosition,initialPosition+Vector3.up*(Expanded?liftMetres:0),t);
        }
        public void Toggle()=>Expanded=!Expanded;
    }
}

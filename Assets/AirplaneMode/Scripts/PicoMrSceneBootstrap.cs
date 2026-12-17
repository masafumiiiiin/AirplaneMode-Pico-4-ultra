using UnityEngine;
using Unity.XR.PXR;

namespace AirplaneMode.RoomSetup
{
    public sealed class PicoMrSceneBootstrap : MonoBehaviour
    {
        [Tooltip("Static camera used only in Unity Editor Play Mode.")] public GameObject editorPreviewCamera;
        [Tooltip("Tracked XR rig used in the PICO Android player.")] public GameObject androidXrRig;
        [Tooltip("Editor-only floor, hidden on the headset so the real room remains visible.")] public GameObject editorGround;

        void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (editorPreviewCamera != null) editorPreviewCamera.SetActive(false);
            if (editorGround != null) editorGround.SetActive(false);
            if (androidXrRig != null) androidXrRig.SetActive(true);
#else
            if (androidXrRig != null) androidXrRig.SetActive(false);
            if (editorPreviewCamera != null) editorPreviewCamera.SetActive(true);
            if (editorGround != null) editorGround.SetActive(true);
#endif
        }

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PXR_Manager.EnableVideoSeeThrough = true;
            PXR_MixedReality.EnableVideoSeeThroughEffect(true);
#endif
        }

        void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PXR_MixedReality.EnableVideoSeeThroughEffect(false);
            PXR_Manager.EnableVideoSeeThrough = false;
#endif
        }
    }
}

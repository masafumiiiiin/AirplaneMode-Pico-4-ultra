using UnityEngine;

namespace AirplaneMode.Home
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class KioskLowerDissolve : MonoBehaviour
    {
        [Tooltip("The lower part of the whole kiosk that dissolves, measured from its lowest visible point in metres.")]
        [Range(0f, 1.6f)] public float dissolveHeightMetres = .52f;
        Renderer[] renderers;
        MaterialPropertyBlock properties;

        void OnEnable() => Apply();
        void OnValidate() => Apply();
        void LateUpdate() => Apply();

        void Apply()
        {
            renderers ??= GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            float bottom = float.PositiveInfinity;
            foreach (var renderer in renderers)
                if (renderer != null && renderer.enabled && renderer.sharedMaterial != null &&
                    renderer.sharedMaterial.HasProperty("_DissolveWorldHeight"))
                    bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            if (float.IsPositiveInfinity(bottom)) return;
            float worldPlane = bottom + dissolveHeightMetres;
            properties ??= new MaterialPropertyBlock();
            foreach (var renderer in renderers)
            {
                if (renderer == null || renderer.sharedMaterial == null ||
                    !renderer.sharedMaterial.HasProperty("_DissolveWorldHeight")) continue;
                renderer.GetPropertyBlock(properties);
                properties.SetFloat("_DissolveWorldHeight", worldPlane);
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}

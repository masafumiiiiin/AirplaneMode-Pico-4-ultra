using System.Collections;
using UnityEngine;

namespace AirplaneMode.UI
{
    /// <summary>Reveals an existing model with the shared holographic scan shader, then restores every original material.</summary>
    public sealed class ModelScanReveal : MonoBehaviour
    {
        [Tooltip("扫描时长 / Scan duration")][Range(.1f,3f)] public float duration=.6f;
        [Tooltip("扫描颜色 / Scan color")] public Color scanColor=new(.1f,.82f,1f,.75f);
        Renderer[] renderers;
        Material[][] originals;
        Material scanMaterial;
        Coroutine routine;
        public bool IsRevealing => routine != null;

        public void Begin()
        {
            Cancel();
            var shader=Shader.Find("AirplaneMode/ServicePreviewScan");
            if(shader==null){Debug.LogWarning("Model scan shader missing",this);return;}
            renderers=GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0)return;
            originals=new Material[renderers.Length][];
            Bounds bounds=default;bool found=false;
            scanMaterial=new Material(shader){name="Model scan · runtime"};
            scanMaterial.SetColor("_ScanColor",scanColor);
            for(int i=0;i<renderers.Length;i++)
            {
                originals[i]=renderers[i].sharedMaterials;
                if(!found){bounds=renderers[i].bounds;found=true;}else bounds.Encapsulate(renderers[i].bounds);
                var replacement=new Material[originals[i].Length];
                for(int j=0;j<replacement.Length;j++)replacement[j]=scanMaterial;
                renderers[i].sharedMaterials=replacement;
            }
            scanMaterial.SetFloat("_ScanMinY",bounds.min.y);
            scanMaterial.SetFloat("_ScanHeight",Mathf.Max(.01f,bounds.size.y));
            routine=StartCoroutine(Reveal());
        }

        IEnumerator Reveal()
        {
            float elapsed=0;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;
                if(scanMaterial!=null)scanMaterial.SetFloat("_ScanProgress",Mathf.Clamp01(elapsed/duration));
                yield return null;
            }
            routine=null;
            Restore();
        }

        void Cancel()
        {
            if(routine!=null){StopCoroutine(routine);routine=null;}
            Restore();
        }
        void Restore()
        {
            if(renderers!=null&&originals!=null)
                for(int i=0;i<renderers.Length;i++)
                    if(renderers[i]!=null)renderers[i].sharedMaterials=originals[i];
            renderers=null;originals=null;
            if(scanMaterial!=null){Destroy(scanMaterial);scanMaterial=null;}
        }
        void OnDisable()=>Cancel();
        void OnDestroy()=>Cancel();
    }
}

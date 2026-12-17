using AirplaneMode.Archive;
using UnityEngine;

namespace AirplaneMode.Home
{
    /// <summary>Receives the printed 3D boarding passes on the suitcase front.</summary>
    public sealed class SuitcaseStickerSurface : MonoBehaviour
    {
        public Vector2 usableSize = new(.17f,.25f);
        public float surfaceZ = .073f;
        public float surfaceCenterY = .25f;
        public float snapRange = .14f;
        public bool TrySnap(ArchivedBoardingPass pass)
        {
            if(pass==null)return false;
            var local=transform.InverseTransformPoint(pass.transform.position);
            if(Mathf.Abs(local.z-surfaceZ)>snapRange ||
               Mathf.Abs(local.x)>usableSize.x*.5f+snapRange ||
               Mathf.Abs(local.y-surfaceCenterY)>usableSize.y*.5f+snapRange)return false;
            local.x=Mathf.Clamp(local.x,-usableSize.x*.5f,usableSize.x*.5f);
            local.y=Mathf.Clamp(local.y,surfaceCenterY-usableSize.y*.5f,surfaceCenterY+usableSize.y*.5f);
            local.z=surfaceZ+.003f;
            pass.transform.SetParent(transform,true);
            pass.transform.localPosition=local;
            pass.transform.localRotation=Quaternion.identity;
            pass.transform.localScale=new Vector3(.09f,.048f,.002f);
            pass.MarkPasted();
            return true;
        }
    }
}

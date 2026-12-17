using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.RoomSetup;
using UnityEngine;

namespace AirplaneMode.UI
{
    /// <summary>Shows the selected service object on the desk, then restores its original materials after a scan reveal.</summary>
    public sealed class ServiceSelectionPreview : MonoBehaviour
    {
        public CabinServiceController service;
        public RoomSurfaceProvider surface;
        public FlightSessionManager session;
        [Tooltip("预览在桌面上的偏移 / Desk preview offset in metres")] public Vector2 deskOffset=new(.26f,-.17f);
        [Tooltip("扫描出现时长 / Scan reveal duration")][Range(.1f,2f)] public float scanSeconds=.6f;
        [Tooltip("扫描颜色 / Scan color")] public Color scanColor=new(.1f,.82f,1f,.75f);
        GameObject preview;
        void OnDestroy() => Clear();

        public void ShowCurrentDrink()
        {
            Clear();
            if(service==null||surface==null||session==null||!surface.TrackingValid)return;
            GameObject prefab=Get(service.drinkPrefabs,(int)session.drink);
            if(prefab==null)return;
            preview=Instantiate(prefab);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(preview, gameObject.scene);
            preview.name=prefab.name+" · selection preview";
            foreach(var collider in preview.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var item in preview.GetComponentsInChildren<ServiceItemInteract>(true))item.enabled=false;
            float safeX=Mathf.Max(0,surface.Size.x*.5f-surface.edgeMargin-.14f);
            float safeZ=Mathf.Max(0,surface.Size.y*.5f-surface.edgeMargin-.12f);
            var point=surface.Center+surface.Rotation*new Vector3(
                Mathf.Clamp(deskOffset.x,-safeX,safeX),.018f,
                Mathf.Clamp(deskOffset.y,-safeZ,safeZ));
            preview.transform.SetPositionAndRotation(point,surface.Rotation);
            var scan=preview.AddComponent<ModelScanReveal>();
            scan.duration=scanSeconds;
            scan.scanColor=scanColor;
            if (Application.IsPlaying(gameObject)) scan.Begin();
        }
        static GameObject Get(GameObject[] items,int index) => items!=null&&index>=0&&index<items.Length?items[index]:null;
        public void Clear()
        {
            if (preview == null) return;
            var item = preview;
            preview = null;
            item.SetActive(false);
            if (Application.IsPlaying(gameObject)) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.XR.PXR;

namespace AirplaneMode.RoomSetup
{
    public enum SurfaceSource { None, PicoRoomCapture, VirtualFallback }

    public sealed class RoomSurfaceProvider : MonoBehaviour
    {
        [Header("Desk acceptance (metres)")]
        [Tooltip("Minimum usable top area in square metres.")][Min(0.1f)] public float minimumArea = 0.45f;
        [Tooltip("Maximum desk normal tilt from world up in degrees.")][Range(0f, 25f)] public float maximumTiltDegrees = 12f;
        [Tooltip("Clear distance from every desk edge in metres.")][Range(0.02f, 0.3f)] public float edgeMargin = 0.08f;
        [Tooltip("Time between live anchor refreshes in seconds.")][Range(0.2f, 10f)] public float refreshSeconds = 2f;
        [Header("Explicit virtual fallback")]
        public Vector3 virtualDeskCenter = new Vector3(0f, 0.72f, 1.25f);
        public Vector2 virtualDeskSize = new Vector2(1.4f, 0.8f);
        [Header("Floor acceptance (metres)")]
        [Min(.5f)] public float minimumFloorArea = 1.5f;
        public Vector3 virtualFloorCenter = new Vector3(0f, 0f, 1.25f);
        public Vector2 virtualFloorSize = new Vector2(3.2f, 3.2f);

        public SurfaceSource Source { get; private set; }
        public bool TrackingValid { get; private set; }
        public Vector3 Center { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        public Vector2 Size { get; private set; }
        public bool FloorTrackingValid { get; private set; }
        public Vector3 FloorCenter { get; private set; }
        public Vector2 FloorSize { get; private set; }
        public Vector3 FloorPlacementPoint
        {
            get
            {
                Vector3 candidate = Center + Rotation * (Vector3.right * .72f);
                candidate.y = FloorCenter.y;
                return IsInsideFloor(candidate, .18f) ? candidate : FloorCenter;
            }
        }
        public string Status { get; private set; } = "Waiting";
        public event Action Changed;

        ulong anchorHandle;
        ulong floorAnchorHandle;
        Vector2[] floorPolygon = Array.Empty<Vector2>();
        bool providerStarted;
        bool busy;
        float nextRefresh;

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _ = FindRoomDesk();
#else
            UseVirtualFallback("Editor preview: no real Room Capture data");
#endif
        }

        void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Source == SurfaceSource.PicoRoomCapture && Time.unscaledTime >= nextRefresh && !busy)
            {
                nextRefresh = Time.unscaledTime + refreshSeconds;
                _ = RefreshLiveAnchor();
            }
#endif
        }

        public void UseVirtualFallback(string reason = "Manually selected virtual desk")
        {
            Source = SurfaceSource.VirtualFallback;
            TrackingValid = true;
            Center = virtualDeskCenter;
            Rotation = Quaternion.identity;
            Size = virtualDeskSize;
            FloorCenter = virtualFloorCenter;
            FloorSize = virtualFloorSize;
            FloorTrackingValid = true;
            floorPolygon = new[] {
                new Vector2(FloorCenter.x-FloorSize.x*.5f,FloorCenter.z-FloorSize.y*.5f),
                new Vector2(FloorCenter.x+FloorSize.x*.5f,FloorCenter.z-FloorSize.y*.5f),
                new Vector2(FloorCenter.x+FloorSize.x*.5f,FloorCenter.z+FloorSize.y*.5f),
                new Vector2(FloorCenter.x-FloorSize.x*.5f,FloorCenter.z+FloorSize.y*.5f) };
            anchorHandle = 0;
            floorAnchorHandle = 0;
            Status = reason + " [VIRTUAL]";
            Changed?.Invoke();
        }

        public bool IsInsideFloor(Vector3 point, float margin = 0f)
        {
            if(!FloorTrackingValid || floorPolygon==null || floorPolygon.Length<3)return false;
            Vector2 p=new Vector2(point.x,point.z);
            bool inside=false;
            for(int i=0,j=floorPolygon.Length-1;i<floorPolygon.Length;j=i++)
            {
                Vector2 a=floorPolygon[i],b=floorPolygon[j];
                if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                if(margin>0f)
                {
                    Vector2 edge=b-a;
                    float projection=Mathf.Clamp01(Vector2.Dot(p-a,edge)/Mathf.Max(edge.sqrMagnitude,.0001f));
                    if(Vector2.Distance(p,a+edge*projection)<margin)return false;
                }
            }
            return inside;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        public async void RetryRoomCapture()
#else
        public void RetryRoomCapture()
#endif
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            await FindRoomDesk();
#else
            UseVirtualFallback("Editor preview: Room Capture unavailable");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        public async void StartNewRoomScan()
#else
        public void StartNewRoomScan()
#endif
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!providerStarted) await StartProvider();
            if (!providerStarted) return;
            var result = await PXR_MixedReality.StartSceneCaptureAsync();
            Status = result == PxrResult.SUCCESS ? "Scan finished; looking for desk and floor" : "Scan unavailable: " + result;
            Changed?.Invoke();
            if (result == PxrResult.SUCCESS) await FindRoomDesk();
#else
            UseVirtualFallback("Editor preview: scanning unavailable");
#endif
        }

        async Task StartProvider()
        {
            var result = await PXR_MixedReality.StartSenseDataProvider(PxrSenseDataProviderType.SceneCapture);
            providerStarted = result == PxrResult.SUCCESS;
            if (!providerStarted)
            {
                Source = SurfaceSource.None;
                TrackingValid = false;
                Status = "Room Capture permission or provider unavailable: " + result;
                Changed?.Invoke();
            }
        }

        async Task FindRoomDesk()
        {
            if (busy) return;
            busy = true;
            try
            {
                if (!providerStarted) await StartProvider();
                if (!providerStarted) return;
                var query = await PXR_MixedReality.QuerySceneAnchorAsync(new[] { PxrSemanticLabel.Table, PxrSemanticLabel.Floor });
                if (query.result != PxrResult.SUCCESS || query.anchorHandleList == null)
                {
                    Source = SurfaceSource.None;
                    TrackingValid = false;
                    FloorTrackingValid = false;
                    Status = "No room surface data; select virtual room or scan";
                    Changed?.Invoke();
                    return;
                }
                float bestArea = 0f;
                ulong bestHandle = 0;
                Vector3 bestCenter = default;
                Quaternion bestRotation = default;
                Vector2 bestSize = default;
                float bestFloorArea=0f;
                ulong bestFloorHandle=0;
                Vector3 bestFloorCenter=default;
                Vector2 bestFloorSize=default;
                Vector2[] bestFloorPolygon=null;
                foreach (ulong handle in query.anchorHandleList)
                {
                    if (TryReadDesk(handle, out var center, out var rotation, out var size))
                    {
                        float area=size.x*size.y;
                        if(area>bestArea)
                        {
                            bestArea=area;bestHandle=handle;bestCenter=center;
                            bestRotation=rotation;bestSize=size;
                        }
                    }
                    if(TryReadFloor(handle,out var floorCenter,out var floorSize,out var polygon))
                    {
                        float area=floorSize.x*floorSize.y;
                        if(area>bestFloorArea)
                        {
                            bestFloorArea=area;bestFloorHandle=handle;bestFloorCenter=floorCenter;
                            bestFloorSize=floorSize;bestFloorPolygon=polygon;
                        }
                    }
                }
                floorAnchorHandle=bestFloorHandle;
                FloorTrackingValid=bestFloorHandle!=0;
                if(FloorTrackingValid)
                {
                    FloorCenter=bestFloorCenter;FloorSize=bestFloorSize;
                    floorPolygon=bestFloorPolygon;
                }
                if (bestHandle == 0)
                {
                    Source = SurfaceSource.None;
                    TrackingValid = false;
                    Status = FloorTrackingValid ? "Floor recognized; table missing" : "Table and floor missing";
                }
                else
                {
                    anchorHandle = bestHandle;
                    Source = SurfaceSource.PicoRoomCapture;
                    TrackingValid = true;
                    Center = bestCenter;
                    Rotation = bestRotation;
                    Size = bestSize;
                    Status = FloorTrackingValid ? "PICO Room Capture table + floor [REAL ANCHORS]" :
                        "Table recognized; floor missing";
                }
                Changed?.Invoke();
            }
            catch (Exception e)
            {
                Source = SurfaceSource.None;
                TrackingValid = false;
                Status = "Room Capture failed: " + e.GetType().Name;
                Debug.LogException(e);
                Changed?.Invoke();
            }
            finally { busy = false; }
        }

        bool TryReadDesk(ulong handle, out Vector3 top, out Quaternion orientation, out Vector2 size)
        {
            top = default; orientation = Quaternion.identity; size = default;
            if (PXR_MixedReality.GetSceneSemanticLabel(handle, out var label) != PxrResult.SUCCESS || label != PxrSemanticLabel.Table) return false;
            if (PXR_MixedReality.GetSceneBox3DData(handle, out var localCenter, out var localRotation, out var extent) != PxrResult.SUCCESS) return false;
            if (PXR_MixedReality.LocateAnchor(handle, out var anchorPosition, out var anchorRotation) != PxrResult.SUCCESS) return false;
            orientation = anchorRotation * localRotation;
            if (Vector3.Angle(orientation * Vector3.up, Vector3.up) > maximumTiltDegrees) return false;
            size = new Vector2(extent.x, extent.z);
            if (size.x <= 2f * edgeMargin || size.y <= 2f * edgeMargin || size.x * size.y < minimumArea) return false;
            top = anchorPosition + anchorRotation * (localCenter + localRotation * (Vector3.up * extent.y * 0.5f));
            return true;
        }

        bool TryReadFloor(ulong handle,out Vector3 center,out Vector2 size,out Vector2[] polygon)
        {
            center=default;size=default;polygon=null;
            if(PXR_MixedReality.GetSceneSemanticLabel(handle,out var label)!=PxrResult.SUCCESS || label!=PxrSemanticLabel.Floor)return false;
            if(PXR_MixedReality.GetScenePolygonData(handle,out var vertices)!=PxrResult.SUCCESS || vertices==null || vertices.Length<3)return false;
            if(PXR_MixedReality.LocateAnchor(handle,out var position,out var rotation)!=PxrResult.SUCCESS)return false;
            Vector3 normal=rotation*Vector3.forward;
            if(Mathf.Min(Vector3.Angle(normal,Vector3.up),Vector3.Angle(-normal,Vector3.up))>maximumTiltDegrees)return false;
            float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minZ=float.PositiveInfinity,maxZ=float.NegativeInfinity;
            polygon=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                Vector3 world=position+rotation*new Vector3(vertices[i].x,vertices[i].y,0);
                polygon[i]=new Vector2(world.x,world.z);
                minX=Mathf.Min(minX,world.x);maxX=Mathf.Max(maxX,world.x);
                minZ=Mathf.Min(minZ,world.z);maxZ=Mathf.Max(maxZ,world.z);
            }
            size=new Vector2(maxX-minX,maxZ-minZ);
            if(size.x*size.y<minimumFloorArea)return false;
            center=new Vector3((minX+maxX)*.5f,position.y,(minZ+maxZ)*.5f);
            return true;
        }

        async Task RefreshLiveAnchor()
        {
            busy = true;
            try
            {
                // Query first because the SDK may refresh its anchor cache during a scene update.
                var query = await PXR_MixedReality.QuerySceneAnchorAsync(new[] { PxrSemanticLabel.Table, PxrSemanticLabel.Floor });
                Vector3 center=default,floorCenter=default;
                Quaternion rotation=Quaternion.identity;
                Vector2 size=default,floorSize=default;
                Vector2[] polygon=null;
                bool deskFound=query.result==PxrResult.SUCCESS && query.anchorHandleList!=null &&
                    query.anchorHandleList.Contains(anchorHandle) &&
                    TryReadDesk(anchorHandle,out center,out rotation,out size);
                bool floorFound=query.result==PxrResult.SUCCESS && query.anchorHandleList!=null &&
                    query.anchorHandleList.Contains(floorAnchorHandle) &&
                    TryReadFloor(floorAnchorHandle,out floorCenter,out floorSize,out polygon);
                FloorTrackingValid=floorFound;
                if(floorFound){FloorCenter=floorCenter;FloorSize=floorSize;floorPolygon=polygon;}
                if (deskFound)
                {
                    Center = center; Rotation = rotation; Size = size; TrackingValid = true;
                    Status = floorFound ? "PICO Room Capture table + floor [REAL ANCHORS]" : "Floor tracking lost";
                }
                else
                {
                    TrackingValid = false;
                    Status = "Table tracking lost; placement paused";
                }
                Changed?.Invoke();
            }
            catch (Exception e) { TrackingValid = false; Status = "Anchor refresh failed"; Debug.LogException(e); Changed?.Invoke(); }
            finally { busy = false; }
        }

        void OnDestroy()
        {
            if (providerStarted) PXR_MixedReality.StopSenseDataProvider(PxrSenseDataProviderType.SceneCapture);
        }
    }
}

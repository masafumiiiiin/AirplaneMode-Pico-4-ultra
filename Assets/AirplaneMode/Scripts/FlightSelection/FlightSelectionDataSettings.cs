using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirplaneMode.FlightSelection
{
    [CreateAssetMenu(fileName = "FlightSelectionDataSettings", menuName = "Airplane Mode/Flight Selection Data Settings")]
    public sealed class FlightSelectionDataSettings : ScriptableObject
    {
        [Header("Data source / 数据来源")]
        public TextAsset routeCatalog;
        [Tooltip("Editor-only demo fixture. A player build never accepts demo data.")]
        public bool enableDemoInEditor;
        public string cacheFileName = "flight-routes-v2.json";
        public bool preferValidatedCache = true;
        [Header("Offline statistical library / 离线统计库")]
        public bool offlineReferenceOnly=true;
        public string referenceLibraryFileName=OfflineReferenceLibrary.LibraryFile;
        [NonSerialized] public string lastDataSource;
        [NonSerialized] public string lastCacheError;

        [Header("Focus time / 专注时间 (minutes)")]
        [Min(1)] public int minimumFocusMinutes = 20;
        [Min(1)] public int maximumFocusMinutes = 720;
        [Min(1)] public int defaultFocusMinutes = 25;

        [Header("Simulation adaptation / 模拟适配（推荐固定为 ±15 分钟）")]
        [Range(0f, 1f)] public float toleranceRatio = 0.1f;
        [Min(0)] public int toleranceCapMinutes = 15;
        [Range(1, 10)] public int candidateCount = 10;

        public RouteRepository OpenRepository(DateTime nowUtc)
        {
            lastCacheError=null;
            // Explicit Editor test fixtures remain isolated from a real user's cache.
            if(Application.isEditor&&enableDemoInEditor&&routeCatalog!=null)
            {lastDataSource="Editor test fixture";return new RouteRepository(routeCatalog.text,true,nowUtc);}
            if(offlineReferenceOnly)
            {
                RouteRepository bundled = null;
                HashSet<string> bundledRouteIds = null;
                if (routeCatalog != null)
                {
                    bundled = new RouteRepository(routeCatalog.text,false,nowUtc);
                    if (bundled.Catalog.statisticalReference)
                    {
                        bundledRouteIds = new HashSet<string>(StringComparer.Ordinal);
                        foreach (var route in bundled.Catalog.routes) bundledRouteIds.Add(route.routeId);
                    }
                }
                string libraryPath=System.IO.Path.Combine(Application.persistentDataPath,"airplane-mode",System.IO.Path.GetFileName(referenceLibraryFileName));
                foreach(string candidate in new[]{libraryPath,libraryPath+".bak"})
                {
                    if(!System.IO.File.Exists(candidate))continue;
                    try{var library=RouteCatalogCache.Load(candidate,nowUtc);if(!library.Catalog.statisticalReference)throw new InvalidOperationException("Offline file is not a reference statistics library");
                        if (bundledRouteIds != null)
                        {
                            if (library.Catalog.routes.Length != bundledRouteIds.Count)
                                throw new InvalidOperationException("Cached route set differs from the current bundled library");
                            foreach (var route in library.Catalog.routes)
                                if (!bundledRouteIds.Contains(route.routeId))
                                    throw new InvalidOperationException("Cached route set differs from the current bundled library");
                        }
                        lastDataSource=candidate;return library;}
                    catch(Exception e){lastCacheError=e.Message;}
                }
                if(bundled!=null&&bundled.Catalog.statisticalReference){lastDataSource=routeCatalog.name;return bundled;}
                throw new InvalidOperationException("Offline reference library has not been built/imported");
            }
            string name=System.IO.Path.GetFileName(cacheFileName);
            string path=System.IO.Path.Combine(Application.persistentDataPath,"airplane-mode",name);
            if(preferValidatedCache&&System.IO.File.Exists(path))
            {
                try{var cache=RouteCatalogCache.Load(path,nowUtc);lastDataSource=path;return cache;}
                catch(Exception error){lastCacheError=error.Message;}
            }
            if (routeCatalog == null) throw new InvalidOperationException("Route catalog is not assigned");
            lastDataSource=routeCatalog.name;
            return new RouteRepository(routeCatalog.text, Application.isEditor && enableDemoInEditor, nowUtc);
        }
    }
}

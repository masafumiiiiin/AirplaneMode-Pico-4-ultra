using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using AirplaneMode.Archive;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AirplaneMode.EditorTools
{
    public sealed class ArrivalCityArtworkImport : AssetPostprocessor, IPreprocessBuildWithReport
    {
        const string Folder = "Assets/AirplaneMode/Textures/ArrivalPainting";
        const string CatalogPath = "Assets/AirplaneMode/Resources/ArrivalCityArtwork.asset";
        const string CoveragePath = "Assets/AirplaneMode/Resources/OfflineCities/ImageryCoverage.json";

        [Serializable] sealed class Coverage { public CoverageEntry[] airports; }
        [Serializable] sealed class CoverageEntry { public string airportId, city; }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "/", StringComparison.OrdinalIgnoreCase)) return;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool normal = name.EndsWith("_normal", StringComparison.OrdinalIgnoreCase);
            bool mask = name.EndsWith("_alpha", StringComparison.OrdinalIgnoreCase);
            if (!normal && !mask) return;
            var importer = (TextureImporter)assetImporter;
            if (normal) importer.textureType = TextureImporterType.NormalMap;
            if (mask) importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.isReadable = false;
            // These UI overlays preserve their non-power-of-two aspect ratio. Offline mipmaps force an RGBA32 fallback.
            importer.mipmapEnabled = false;
            ConfigureAndroid(importer, 1024, mask ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6);
        }

        internal static void ConfigureAndroid(TextureImporter importer, int maxSize, TextureImporterFormat format)
        {
            var settings = importer.GetPlatformTextureSettings("Android");
            settings.overridden = true;
            settings.maxTextureSize = maxSize;
            settings.format = format;
            settings.compressionQuality = 100;
            importer.SetPlatformTextureSettings(settings);
        }

        static void OnPostprocessAllAssets(string[] added, string[] deleted, string[] moved, string[] previous)
        {
            if (added.Concat(deleted).Concat(moved).Concat(previous).Any(p =>
                p == CoveragePath || p.StartsWith(Folder + "/", StringComparison.OrdinalIgnoreCase)))
            {
                EditorApplication.delayCall -= Refresh;
                EditorApplication.delayCall += Refresh;
            }
        }

        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => Refresh();

        [MenuItem("Tools/Airplane Mode/Refresh Arrival City Artwork")]
        public static void Refresh()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ArrivalCityArtworkCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArrivalCityArtworkCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var airports = Airports();
            string before = EditorJsonUtility.ToJson(catalog);
            var cities = new List<ArrivalCityArtwork>();
            foreach (string directory in AssetDatabase.GetSubFolders(Folder).OrderBy(path => path))
            {
                string code = Path.GetFileName(directory).ToUpperInvariant();
                if (!ArrivalCityArtworkCatalog.IsAirportCode(code)) continue;
                string[] textures = AssetDatabase.FindAssets("t:Texture2D", new[] { directory })
                    .Select(AssetDatabase.GUIDToAssetPath).Where(path => Path.GetDirectoryName(path)?.Replace('\\','/') == directory).ToArray();
                Texture2D Map(string suffix)
                {
                    var paths = textures.Where(path => Path.GetFileNameWithoutExtension(path)
                        .EndsWith("_" + suffix, StringComparison.OrdinalIgnoreCase)).ToArray();
                    if (paths.Length > 1)
                        Debug.LogWarning($"Arrival city artwork: {code} has more than one _{suffix} image.");
                    return paths.Length == 1 ? AssetDatabase.LoadAssetAtPath<Texture2D>(paths[0]) : null;
                }

                var entry = new ArrivalCityArtwork
                {
                    city = airports.TryGetValue(code, out var airport) ? airport.city : code,
                    normal = Map("normal"), alpha = Map("alpha"),
                    airportCodes = new[] { code }
                };
                if (entry.normal != null || entry.alpha != null) cities.Add(entry);
            }

            catalog.cities = cities.ToArray();
            if (before == EditorJsonUtility.ToJson(catalog)) return;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }
        static Dictionary<string, CoverageEntry> Airports()
        {
            var coverage = File.Exists(CoveragePath)
                ? JsonUtility.FromJson<Coverage>(File.ReadAllText(CoveragePath))?.airports
                : null;
            return (coverage ?? Array.Empty<CoverageEntry>())
                .Where(entry => ArrivalCityArtworkCatalog.IsAirportCode(entry.airportId))
                .ToDictionary(entry => entry.airportId, StringComparer.OrdinalIgnoreCase);
        }

        [MenuItem("Tools/Airplane Mode/Create Arrival Airport Folders")]
        static void CreateAirportFolders()
        {
            int count = EnsureAirportFolders();
            Debug.Log($"Arrival city artwork: created {count} airport folders.");
        }

        public static int EnsureAirportFolders()
        {
            int created = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string code in Airports().Keys.OrderBy(code => code))
                {
                    if (AssetDatabase.IsValidFolder(Folder + "/" + code)) continue;
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Folder, code)))
                        throw new IOException($"Unable to create arrival artwork folder {code}.");
                    created++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }

            Refresh();
            return created;
        }
    }
}

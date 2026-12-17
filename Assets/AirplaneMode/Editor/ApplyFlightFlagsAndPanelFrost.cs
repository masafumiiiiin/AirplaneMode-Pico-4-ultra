using System;
using System.Collections.Generic;
using AirplaneMode.Flights;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Targeted Stage 11 update. Does not rebuild UI or reset existing material parameters.</summary>
public static class ApplyFlightFlagsAndPanelFrost
{
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage11_DigitalTwinUI.unity";
    const string FlagPath = "Assets/AirplaneMode/Resources/Flags/";

    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before editing Stage 11.");
        string[] flags = { "ae", "fr", "de", "kr", "sg", "my", "jp" };
        foreach (string flag in flags)
        {
            string path = FlagPath + flag + ".png";
            if (!System.IO.File.Exists(path)) throw new System.IO.FileNotFoundException(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { AssetDatabase.ImportAsset(path); importer = AssetImporter.GetAtPath(path) as TextureImporter; }
            if (importer == null) throw new InvalidOperationException("Flag importer missing: " + path);
            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var search = UnityEngine.Object.FindAnyObjectByType<FlightSearchPanel>(FindObjectsInactive.Include);
        if (search == null || search.candidateViews == null || search.selectedRouteView == null)
            throw new InvalidOperationException("Stage 11 flight views are missing.");
        int viewCount = 0;
        foreach (var view in search.candidateViews)
        {
            if (view == null) continue;
            AddFlags(view);
            viewCount++;
        }
        AddFlags(search.selectedRouteView);
        viewCount++;

        var frosted = new HashSet<Material>();
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (canvas.renderMode != RenderMode.WorldSpace) continue;
            foreach (Transform child in canvas.transform)
            {
                if (!child.TryGetComponent<UnityEngine.UI.Image>(out var image) ||
                    !child.TryGetComponent<RectTransform>(out var rect) ||
                    child.TryGetComponent<UnityEngine.UI.Button>(out _) ||
                    child.name == "Black comfort transition" ||
                    rect.rect.width < 100 || rect.rect.height < 100 ||
                    image.material == null || image.material.shader == null ||
                    image.material.shader.name != "AirplaneMode/DigitalTwinGlass") continue;
                frosted.Add(image.material);
            }
        }
        foreach (var material in frosted)
        {
            material.SetFloat("_FrostStrength", .72f);
            EditorUtility.SetDirty(material);
        }
        var comfort = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/DigitalTwin/Panel_6.mat");
        if (comfort != null && comfort.HasProperty("_FrostStrength"))
        {
            comfort.SetFloat("_FrostStrength", 0);
            EditorUtility.SetDirty(comfort);
        }
        var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        if (mobile == null) throw new InvalidOperationException("Mobile URP asset missing.");
        mobile.supportsCameraOpaqueTexture = true;
        mobile.supportsCameraDepthTexture = true;
        EditorUtility.SetDirty(mobile);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"Flag views: {viewCount}; frosted panel materials: {frosted.Count}; Mobile URP opaque/depth: on";
    }

    static void AddFlags(FlightInfoView view)
    {
        view.originFlag = AddFlag(view.transform, view.origin, "Origin country flag");
        view.destinationFlag = AddFlag(view.transform, view.destination, "Destination country flag");
        EditorUtility.SetDirty(view);
    }

    static UnityEngine.UI.Image AddFlag(Transform parent, Text field, string name)
    {
        if (field == null) throw new InvalidOperationException("Flight location text is missing.");
        Transform existing = parent.Find(name);
        var go = existing == null ? new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image)) : existing.gameObject;
        if (existing == null) go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        var textRect = field.rectTransform;
        rect.sizeDelta = new Vector2(24, 18);
        rect.anchoredPosition = new Vector2(textRect.anchoredPosition.x - textRect.rect.width * .5f - 9, textRect.anchoredPosition.y);
        var image = go.GetComponent<UnityEngine.UI.Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.color = Color.white;
        image.sprite = null;
        image.enabled = false;
        return image;
    }
}

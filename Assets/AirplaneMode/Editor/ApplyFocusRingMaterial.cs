using System;
using AirplaneMode.Cabin;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ApplyFocusRingMaterial
{
    const string Path = "Assets/AirplaneMode/Materials/DigitalTwin/FocusProgressRing_Visible.mat";

    public static string ApplyToActiveScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode first");
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>(FindObjectsInactive.Include);
        if (cabin == null) throw new InvalidOperationException("Cabin controller missing");
        Bind(cabin);
        EditorSceneManager.SaveScene(cabin.gameObject.scene);
        AssetDatabase.SaveAssets();
        return "Visible focus ring and timer now share editable material " + Path;
    }

    public static void Bind(CabinExperienceController cabin)
    {
        if (cabin == null || cabin.hudRoot == null) throw new InvalidOperationException("Cabin HUD missing");
        Image ring = null;
        foreach (var image in cabin.hudRoot.GetComponentsInChildren<Image>(true))
            if (image.name == "Shader focus progress arc") { ring = image; break; }
        if (ring == null || ring.material == null) throw new InvalidOperationException("Focus ring Image missing");
        var material = AssetDatabase.LoadAssetAtPath<Material>(Path);
        if (material == null)
        {
            material = new Material(ring.material) { name = "Focus progress ring · visible, no glow" };
            material.SetColor("_GlowColor", Color.clear);
            AssetDatabase.CreateAsset(material, Path);
        }
        ring.material = material;
        cabin.progressRingMaterial = material;
        EditorUtility.SetDirty(ring);
        EditorUtility.SetDirty(cabin);
    }
}

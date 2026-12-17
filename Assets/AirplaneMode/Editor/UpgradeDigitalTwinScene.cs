using System;
using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Targeted Stage 11 upgrade. Never rebuilds panels or resets tuned material values.</summary>
public static class UpgradeDigitalTwinScene
{
    const string Path="Assets/AirplaneMode/Scenes/Stage11_DigitalTwinUI.unity";

    public static string All()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before upgrading Stage 11");
        var scene=EditorSceneManager.OpenScene(Path,OpenSceneMode.Single);
        int panels=0;
        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if(canvas.renderMode!=RenderMode.WorldSpace)continue;
            foreach(Transform child in canvas.transform)
            {
                if(!child.TryGetComponent<Image>(out var image) ||
                   !child.TryGetComponent<RectTransform>(out var rect) ||
                   rect.rect.width<=100 || rect.rect.height<=100 ||
                   image.material==null || image.material.shader==null ||
                   image.material.shader.name!="AirplaneMode/DigitalTwinGlass")continue;
                if(!child.TryGetComponent<SpatialPanelHoverTween>(out _))
                    child.gameObject.AddComponent<SpatialPanelHoverTween>();
                panels++;
                break;
            }
        }
        var checkIn=UnityEngine.Object.FindAnyObjectByType<CheckInPanel>(FindObjectsInactive.Include);
        var service=UnityEngine.Object.FindAnyObjectByType<CabinServiceController>(FindObjectsInactive.Include);
        if(checkIn==null||service==null||service.surface==null)throw new InvalidOperationException("Check-in or service bindings missing");
        var preview=checkIn.GetComponent<ServiceSelectionPreview>();
        if(preview==null)preview=checkIn.gameObject.AddComponent<ServiceSelectionPreview>();
        preview.service=service;
        preview.surface=service.surface;
        preview.session=checkIn.session;
        checkIn.servicePreview=preview;
        EditorUtility.SetDirty(checkIn);
        EditorUtility.SetDirty(preview);
        EditorSceneManager.SaveScene(scene);
        return $"Stage11 targeted upgrade: {panels} panels, service preview bound; existing materials untouched";
    }
}

using System;
using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Applies targeted Stage 11 UI and Room Setup changes without rebuilding tuned panels or materials.</summary>
public static class ApplyStage11ServiceAndSetup
{
    public static string All()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/AirplaneMode/Scenes/Stage11_DigitalTwinUI.unity")
            throw new InvalidOperationException("Open Stage11_DigitalTwinUI first");
        var checkIn=UnityEngine.Object.FindAnyObjectByType<CheckInPanel>(FindObjectsInactive.Include);
        var menu=UnityEngine.Object.FindAnyObjectByType<SpatialObjectMenu>(FindObjectsInactive.Include);
        var service=UnityEngine.Object.FindAnyObjectByType<CabinServiceController>(FindObjectsInactive.Include);
        if(checkIn==null||menu==null||service==null)throw new InvalidOperationException("Stage11 bindings missing");
        int removed=0;
        if(checkIn.moodButtons!=null)
            foreach(var button in checkIn.moodButtons)
                if(button!=null){UnityEngine.Object.DestroyImmediate(button.gameObject);removed++;}
        var label=checkIn.servicePage.Find("Mood label");
        if(label!=null){UnityEngine.Object.DestroyImmediate(label.gameObject);removed++;}
        checkIn.moodButtons=Array.Empty<Button>();
        // Room Setup must be explicitly completed even in the Editor preview.
        menu.editorAutoConfirm=false;
        EditorUtility.SetDirty(checkIn);
        EditorUtility.SetDirty(menu);
        EditorSceneManager.SaveScene(scene);
        return $"removedMoodObjects={removed}, editorAutoConfirm={menu.editorAutoConfirm}, scene={scene.path}";
    }
}

using System;
using AirplaneMode.Archive;
using AirplaneMode.Cabin;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PolishStage09UI
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage08_ArrivalArchive.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage09_LocalUIPolish.unity";
    const string Materials = "Assets/AirplaneMode/Materials/Stage09/";

    public static string All()
    {
        EditorApplication.isPlaying = false;
        System.IO.Directory.CreateDirectory(Materials);
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>();
        var archive = UnityEngine.Object.FindAnyObjectByType<FlightArchiveController>();
        var service = UnityEngine.Object.FindAnyObjectByType<CabinServiceController>();
        if (cabin == null || archive == null || service == null || cabin.hudRoot == null)
            throw new Exception("Stage 08 cabin, archive or service UI missing");
        var originalGlass = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/AirplaneMode/Materials/Stage04/CheckInGlass.mat");
        var originalBlue = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/AirplaneMode/Materials/Stage02/Button___blue_raised.mat");
        var originalGold = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/AirplaneMode/Materials/Stage02/Button___gold_raised.mat");
        var ringShader = Shader.Find("AirplaneMode/FlightProgressRing");
        if (originalGlass == null || originalBlue == null || originalGold == null || ringShader == null)
            throw new Exception("Stage 09 glass/button/ring shader missing");
        var hudGlass = Glass("HUDDeepBlue", originalGlass, 650f/520f, .16f,.08f,.18f,.07f);
        var arrivalGlass = Glass("ArrivalDeepBlue", originalGlass, 610f/440f, .18f,.09f,.22f,.07f);
        var historyGlass = Glass("HistoryDeepBlue", originalGlass, 610f/490f, .12f,.21f,.08f,.18f);
        var blue = ButtonMaterial("RaisedBlueWide", originalBlue, 5.25f);
        var gold = ButtonMaterial("RaisedGoldWide", originalGold, 5.25f);

        var hudCanvas = (RectTransform)cabin.hudRoot;
        cabin.hudHeightMetres = 1.18f;
        hudCanvas.sizeDelta = new Vector2(650,520);
        var hudPanel = hudCanvas.GetChild(0).GetComponent<RectTransform>();
        hudPanel.sizeDelta = new Vector2(650,520);
        hudPanel.GetComponent<Image>().material = hudGlass;
        MoveLabel(hudPanel, "Title", new Vector2(0,216), 30);
        MoveLabel(hudPanel, "Shared route and progress", new Vector2(0,168), 20);
        MoveLabel(hudPanel, "Focus timer", new Vector2(0,58), 40);
        MoveButton(cabin.mrButton, new Vector2(-155,-84), blue);
        if (cabin.vrButton != null) cabin.vrButton.gameObject.SetActive(false);
        MoveButton(cabin.pauseButton, new Vector2(-155,-151), gold);
        MoveButton(cabin.exitButton, new Vector2(155,-151), blue);
        MoveLabel(hudPanel,"Cabin status",new Vector2(0,-210),18);
        service.promptText.rectTransform.anchoredPosition = new Vector2(0,-246);
        service.promptText.fontSize = 18;
        service.promptText.rectTransform.sizeDelta = new Vector2(610,30);

        var ringMaterial = AssetDatabase.LoadAssetAtPath<Material>(Materials+"FocusProgressRing.mat");
        if (ringMaterial == null)
        {
            ringMaterial = new Material(ringShader) { name = "FocusProgressRing" };
            AssetDatabase.CreateAsset(ringMaterial, Materials+"FocusProgressRing.mat");
        }
        cabin.progressRingMaterial = ringMaterial;
        var ring = new GameObject("Shader focus progress arc",typeof(RectTransform),typeof(Image));
        ring.transform.SetParent(hudPanel,false);
        var ringRect = (RectTransform)ring.transform;
        ringRect.anchorMin = ringRect.anchorMax = new Vector2(.5f,.5f);
        ringRect.anchoredPosition = new Vector2(0,58);
        ringRect.sizeDelta = new Vector2(188,188);
        ringRect.localPosition += Vector3.forward * -3;
        var ringImage = ring.GetComponent<Image>();
        ringImage.material = ringMaterial;
        ringImage.raycastTarget = false;
        ring.transform.SetSiblingIndex(cabin.timerText.transform.GetSiblingIndex());

        var arrivalPanel = archive.arrivalCanvas.transform.GetChild(0).GetComponent<RectTransform>();
        arrivalPanel.GetComponent<Image>().material = arrivalGlass;
        archive.arrivalTitle.fontSize = 34;
        archive.arrivalTitle.rectTransform.anchoredPosition = new Vector2(0,175);
        archive.arrivalTitle.rectTransform.sizeDelta = new Vector2(550,70);
        archive.arrivalDetails.fontSize = 23;
        archive.arrivalStatus.fontSize = 18;
        archive.arrivalStatus.rectTransform.anchoredPosition = new Vector2(0,-183);
        archive.arrivalStatus.rectTransform.sizeDelta = new Vector2(550,46);
        foreach (var button in arrivalPanel.GetComponentsInChildren<Button>(true))
            SetButton(button, button == archive.stampButton ? gold : blue);

        var historyCanvas = (RectTransform)archive.historyCanvas.transform;
        historyCanvas.localScale = Vector3.one * .00115f;
        var historyPanel = historyCanvas.GetChild(0).GetComponent<RectTransform>();
        historyPanel.GetComponent<Image>().material = historyGlass;
        archive.historyText.fontSize = 22;
        archive.historyText.rectTransform.anchoredPosition = new Vector2(0,12);
        archive.historyText.rectTransform.sizeDelta = new Vector2(545,345);
        var heading = historyPanel.Find("History heading")?.GetComponent<Text>();
        if (heading != null) heading.fontSize = 30;
        SetButton(archive.closeHistoryButton, blue);

        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | shader progress arc, opaque glass, larger labels, raised controls";
    }

    static Material Glass(string name, Material source, float aspect, float tl, float tr, float br, float bl)
    {
        string path = Materials + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source) { name = name };
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetFloat("_Aspect",aspect);
        material.SetFloat("_RadiusTL",tl);material.SetFloat("_RadiusTR",tr);
        material.SetFloat("_RadiusBR",br);material.SetFloat("_RadiusBL",bl);
        material.SetFloat("_Opacity",.985f);
        material.SetColor("_BaseColor",new Color(.035f,.083f,.15f,.98f));
        material.SetColor("_EdgeColor",new Color(.39f,.82f,1f,.95f));
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material ButtonMaterial(string name, Material source, float aspect)
    {
        string path = Materials + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source) { name = name };
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetFloat("_Aspect",aspect);
        material.SetFloat("_RadiusTL",.16f);material.SetFloat("_RadiusTR",.07f);
        material.SetFloat("_RadiusBR",.17f);material.SetFloat("_RadiusBL",.08f);
        material.SetFloat("_Opacity",.99f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void MoveLabel(RectTransform panel, string name, Vector2 position, int fontSize)
    {
        var label = panel.Find(name)?.GetComponent<Text>();
        if (label == null) throw new Exception("HUD label missing: " + name);
        label.rectTransform.anchoredPosition = position;
        label.fontSize = fontSize;
    }

    static void MoveButton(Button button, Vector2 position, Material material)
    {
        button.GetComponent<RectTransform>().anchoredPosition = position;
        SetButton(button,material);
    }

    static void SetButton(Button button, Material material)
    {
        var image = button.GetComponent<Image>();
        if (image == null) throw new Exception("Raised button image missing");
        image.material = material;
        var rect = button.GetComponent<RectTransform>();
        var local = rect.localPosition;
        rect.localPosition = new Vector3(local.x,local.y,-18f);
        var label = button.GetComponentInChildren<Text>(true);
        if (label != null) label.fontSize = 20;
    }
}

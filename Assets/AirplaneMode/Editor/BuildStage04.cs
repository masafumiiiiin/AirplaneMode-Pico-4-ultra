using System;
using System.IO;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage04
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage03_FlightSearch.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage04_CheckIn.unity";
    const string DataDir = "Assets/AirplaneMode/Data/Stage04/";
    const string MaterialDir = "Assets/AirplaneMode/Materials/Stage04/";
    static Font font;
    static Material panelMat, blueMat, goldMat;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(MaterialDir);
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        blueMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___blue_raised.mat");
        goldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___gold_raised.mat");
        var basePanel = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Panel___deep_blue.mat");
        if (font == null || blueMat == null || goldMat == null || basePanel == null)
            throw new Exception("Stage 02 UI foundation missing");
        panelMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "CheckInGlass.mat");
        if (panelMat == null)
        {
            panelMat = new Material(basePanel) { name = "CheckInGlass" };
            panelMat.SetFloat("_Aspect", 650f / 700f);
            panelMat.SetFloat("_RadiusTL", .11f); panelMat.SetFloat("_RadiusTR", .20f);
            panelMat.SetFloat("_RadiusBR", .12f); panelMat.SetFloat("_RadiusBL", .08f);
            AssetDatabase.CreateAsset(panelMat, MaterialDir + "CheckInGlass.mat");
        }
        var root = new GameObject("Stage 04 · Simulated Check-in and Seat Preferences");
        var manager = root.AddComponent<FlightSessionManager>();
        manager.search = UnityEngine.Object.FindAnyObjectByType<FlightSearchSession>();
        var home = UnityEngine.Object.FindAnyObjectByType<SpatialObjectMenu>();
        var flightPanel = UnityEngine.Object.FindAnyObjectByType<FlightSearchPanel>();
        if (manager.search == null || home?.items == null || home.items.Length < 5 || flightPanel == null)
            throw new Exception("Stage 03 dependencies missing");
        manager.seatConfig = AssetDatabase.LoadAssetAtPath<SeatSelectionConfig>(DataDir + "SeatSelectionConfig.asset");
        if (manager.seatConfig == null)
        {
            manager.seatConfig = ScriptableObject.CreateInstance<SeatSelectionConfig>();
            AssetDatabase.CreateAsset(manager.seatConfig, DataDir + "SeatSelectionConfig.asset");
        }

        var plane = home.items[3];
        var preview = plane.gameObject.AddComponent<SeatSelectionPreview>();
        preview.config = manager.seatConfig;
        preview.aircraftNose = FindRecursive(plane.modelRoot, "Airframe_nose");
        preview.aircraftTail = FindRecursive(plane.modelRoot, "Tail_fairing");
        if (preview.aircraftNose == null || preview.aircraftTail == null)
            throw new Exception("Blender airplane nose/tail anchors missing");
        var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Selected window seat · visual marker";
        marker.transform.SetParent(plane.modelRoot, false);
        marker.transform.localScale = Vector3.one * .012f;
        UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
        var markerMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "SeatMarker.mat");
        if (markerMat == null)
        {
            markerMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "SeatMarker" };
            markerMat.SetColor("_BaseColor", new Color(.42f, .91f, 1f));
            AssetDatabase.CreateAsset(markerMat, MaterialDir + "SeatMarker.mat");
        }
        marker.GetComponent<Renderer>().sharedMaterial = markerMat;
        preview.selectedMarker = marker.transform;
        marker.SetActive(false);
        manager.seatPreview = preview;

        var canvasGo = new GameObject("Check-in · local spatial panel", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CheckInPanel));
        canvasGo.transform.SetParent(root.transform, false);
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.GetComponent<GraphicRaycaster>().blockingObjects = GraphicRaycaster.BlockingObjects.None;
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(650, 700); rect.localScale = Vector3.one * .001f;
        rect.position = new Vector3(.84f, 1.11f, 1.08f);
        rect.rotation = Quaternion.identity;
        var window = UI("Check-in glass · asymmetrical rounded corners", rect, Vector2.zero, new Vector2(650, 700), 0);
        window.AddComponent<Image>().material = panelMat;
        Text("Title", window.transform, new Vector2(0, 300), new Vector2(580, 52), "模拟值机  /  CHECK-IN", 30, Color.white);
        Text("Privacy note", window.transform, new Vector2(0, 260), new Vector2(585, 34), "不采集证件号码、真实姓名或支付信息", 17, new Color(.72f, .88f, .97f));
        var panel = canvasGo.GetComponent<CheckInPanel>();
        panel.session = manager; panel.flightSearchPanel = flightPanel; panel.root = window.GetComponent<RectTransform>();
        panel.closeButton = Button("Close", window.transform, new Vector2(290, 303), new Vector2(50, 48), "×", goldMat);
        panel.tabButtons = new[] {
            Button("Seat tab", window.transform, new Vector2(-210, 215), new Vector2(185, 50), "座位 / SEAT", blueMat),
            Button("Service tab", window.transform, new Vector2(0, 215), new Vector2(185, 50), "服务 / SERVICE", blueMat),
            Button("Review tab", window.transform, new Vector2(210, 215), new Vector2(185, 50), "确认 / REVIEW", blueMat)
        };
        panel.seatPage = UI("Seat selection", window.transform, Vector2.zero, new Vector2(610, 400), -2).GetComponent<RectTransform>();
        panel.servicePage = UI("Service selection", window.transform, Vector2.zero, new Vector2(610, 400), -2).GetComponent<RectTransform>();
        panel.reviewPage = UI("Review selections", window.transform, Vector2.zero, new Vector2(610, 400), -2).GetComponent<RectTransform>();
        BuildSeatPage(panel);
        BuildServicePage(panel);
        BuildReviewPage(panel);
        panel.status = Text("Check-in status", window.transform, new Vector2(0, -312),
            new Vector2(590, 48), "模拟值机 · 不采集证件或真实姓名", 18, new Color(.76f, .91f, 1f));
        home.card.checkIn = panel;
        flightPanel.checkIn = panel;
        flightPanel.journey = manager;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | seat regions=3 sides=2 | nickname/meal/drink/rest/mood preset groups";
    }

    static void BuildSeatPage(CheckInPanel panel)
    {
        var parent = panel.seatPage;
        Text("Nickname label", parent, new Vector2(0, 154), new Vector2(575, 37), "旅客称呼 · 可选预设", 20, Color.white);
        panel.nicknameButtons = Row(parent, 104, new[] { "旅客", "云端学习者", "夜航者" }, "Nickname");
        Text("Region label", parent, new Vector2(0, 40), new Vector2(575, 37), "靠窗观察区域", 20, Color.white);
        panel.regionButtons = Row(parent, -9, new[] { "机头", "机翼附近", "机尾" }, "Region");
        Text("Side label", parent, new Vector2(0, -76), new Vector2(575, 37), "舷窗侧别", 20, Color.white);
        panel.sideButtons = new[] {
            Button("Left window", parent, new Vector2(-145, -124), new Vector2(255, 53), "左舷窗", blueMat),
            Button("Right window", parent, new Vector2(145, -124), new Vector2(255, 53), "右舷窗", blueMat)
        };
        panel.seatSummary = Text("Seat summary", parent, new Vector2(0, -183), new Vector2(580, 48),
            "", 18, new Color(.7f, .89f, 1f));
    }

    static void BuildServicePage(CheckInPanel panel)
    {
        var parent = panel.servicePage;
        Text("Meal label", parent, new Vector2(0, 168), new Vector2(580, 34), "餐食套餐", 19, Color.white);
        panel.mealButtons = Row(parent, 124, new[] { "标准套餐", "素食套餐", "轻食套餐" }, "Meal");
        Text("Drink label", parent, new Vector2(0, 67), new Vector2(580, 34), "饮品", 19, Color.white);
        panel.drinkButtons = Row(parent, 23, new[] { "饮水", "可乐", "咖啡" }, "Drink");
        Text("Rest label", parent, new Vector2(0, -34), new Vector2(580, 34), "休息提醒", 19, Color.white);
        panel.restButtons = Row(parent, -78, new[] { "关闭", "每25分钟", "每50分钟" }, "Rest");
        Text("Mood label", parent, new Vector2(0, -135), new Vector2(580, 34), "客舱氛围", 19, Color.white);
        panel.moodButtons = Row(parent, -177, new[] { "安静", "暖光", "日光" }, "Mood");
        panel.serviceSummary = Text("Service summary", parent, new Vector2(0, -235), new Vector2(585, 42),
            "", 17, new Color(.72f, .89f, 1f));
    }

    static void BuildReviewPage(CheckInPanel panel)
    {
        var parent = panel.reviewPage;
        Text("Review label", parent, new Vector2(0, 159), new Vector2(570, 50), "本次旅程偏好  /  YOUR PLAN", 24, Color.white);
        panel.reviewSummary = Text("Review content", parent, new Vector2(0, 4), new Vector2(560, 240),
            "", 20, new Color(.9f, .96f, 1f));
        panel.confirmButton = Button("Confirm preferences", parent, new Vector2(0, -183),
            new Vector2(510, 61), "确认偏好 · 下一阶段出票", goldMat);
    }

    static Button[] Row(Transform parent, float y, string[] labels, string prefix)
    {
        var result = new Button[labels.Length];
        for (int i = 0; i < labels.Length; i++)
            result[i] = Button(prefix + " " + i, parent, new Vector2(-192 + i * 192, y),
                new Vector2(176, 52), labels[i], blueMat);
        return result;
    }

    static Transform FindRecursive(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = FindRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }

    static GameObject UI(string name, Transform parent, Vector2 position, Vector2 size, float depth)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
        r.anchoredPosition = position; r.sizeDelta = size; r.localPosition += Vector3.forward * depth;
        return go;
    }

    static Text Text(string name, Transform parent, Vector2 position, Vector2 size, string value, int fontSize, Color color)
    {
        var go = UI(name, parent, position, size, -1);
        var t = go.AddComponent<Text>(); t.font = font; t.text = value; t.fontSize = fontSize;
        t.color = color; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    static Button Button(string name, Transform parent, Vector2 position, Vector2 size, string value, Material mat)
    {
        var go = UI(name, parent, position, size, -10); var image = go.AddComponent<Image>(); image.material = mat;
        var button = go.AddComponent<Button>(); button.targetGraphic = image;
        Text("Label", go.transform, Vector2.zero, size - new Vector2(12, 4), value, 19, Color.white);
        var collider = go.AddComponent<BoxCollider>(); collider.isTrigger = true; collider.size = new Vector3(size.x, size.y, 2);
        go.AddComponent<HandPressTarget>().button = button;
        return button;
    }
}

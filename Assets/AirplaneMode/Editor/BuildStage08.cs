using System;
using System.IO;
using AirplaneMode.Archive;
using AirplaneMode.Cabin;
using AirplaneMode.Home;
using AirplaneMode.Tickets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage08
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage07_ServiceReminder.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage08_ArrivalArchive.unity";
    static Font font;
    static Material glass, blue, gold, stampRed, paper;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>();
        var ticket = UnityEngine.Object.FindAnyObjectByType<TicketPrintController>();
        var home = UnityEngine.Object.FindAnyObjectByType<SpatialObjectMenu>();
        if (cabin == null || ticket == null || home == null || home.items == null || home.items.Length < 3)
            throw new Exception("Stage 07 cabin, ticket or passport objects missing");
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage04/CheckInGlass.mat");
        blue = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___blue_raised.mat");
        gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___gold_raised.mat");
        paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/IvoryPaper.mat");
        if (font == null || glass == null || blue == null || gold == null || paper == null)
            throw new Exception("Existing glass UI or passport art missing");
        Directory.CreateDirectory("Assets/AirplaneMode/Materials/Stage08");
        const string redPath = "Assets/AirplaneMode/Materials/Stage08/ArrivalStampRed.mat";
        stampRed = AssetDatabase.LoadAssetAtPath<Material>(redPath);
        if (stampRed == null)
        {
            stampRed = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "ArrivalStampRed" };
            stampRed.SetColor("_BaseColor", new Color(.75f,.19f,.15f));
            stampRed.SetFloat("_Smoothness", .2f);
            AssetDatabase.CreateAsset(stampRed, redPath);
        }
        var root = new GameObject("Stage 08 · Arrival, stamp and offline archive");
        var archive = root.AddComponent<FlightArchiveController>();
        archive.session = cabin.session; archive.ticket = ticket; archive.cabin = cabin;
        archive.passport = home.items[0].transform;

        var arrival = Canvas("Arrival card · world-space glass", cabin.cabinAnchor,
            new Vector2(610, 440), .001f);
        arrival.transform.localPosition = new Vector3(0, 1.05f, .78f);
        var arrivalPanel = UI("Arrival glass", arrival.transform, Vector2.zero, new Vector2(610,440), 0);
        arrivalPanel.AddComponent<Image>().material = glass;
        archive.arrivalCanvas = arrival;
        archive.arrivalTitle = Text("Arrival title", arrivalPanel.transform, new Vector2(0,177),
            new Vector2(550,48), "已抵达  /  ARRIVAL", 31, Color.white);
        archive.arrivalDetails = Text("Arrival details", arrivalPanel.transform, new Vector2(0,68),
            new Vector2(530,150), "", 21, new Color(.88f,.96f,1));
        archive.arrivalStatus = Text("Save status", arrivalPanel.transform, new Vector2(0,-145),
            new Vector2(550,51), "", 16, new Color(.73f,.91f,1));
        archive.stampButton = Button("Stamp passport", arrivalPanel.transform, new Vector2(-145,-52),
            new Vector2(255,60), "盖抵达章", gold);
        archive.skipStampButton = Button("Skip stamp", arrivalPanel.transform, new Vector2(145,-52),
            new Vector2(255,60), "跳过盖章", blue);
        archive.collectButton = Button("Collect ticket", arrivalPanel.transform, new Vector2(-145,-113),
            new Vector2(255,55), "收藏票根", blue);
        archive.historyButton = Button("View history", arrivalPanel.transform, new Vector2(145,-113),
            new Vector2(255,55), "查看飞行记录", blue);
        arrival.gameObject.SetActive(false);

        var history = Canvas("Passport history · world-space glass", root.transform,
            new Vector2(610, 490), .0009f);
        history.transform.position = home.items[0].transform.position + new Vector3(.36f,.38f,-.16f);
        var historyPanel = UI("History glass", history.transform, Vector2.zero, new Vector2(610,490),0);
        historyPanel.AddComponent<Image>().material = glass;
        archive.historyCanvas = history;
        Text("History heading", historyPanel.transform, new Vector2(0,207),
            new Vector2(545,48), "我的飞行记录  /  HISTORY", 29, Color.white);
        archive.historyText = Text("History records", historyPanel.transform, new Vector2(0,5),
            new Vector2(545,335), "尚无已完成航程", 19, new Color(.88f,.96f,1));
        archive.historyText.alignment = TextAnchor.UpperLeft;
        archive.closeHistoryButton = Button("Close history", historyPanel.transform, new Vector2(0,-211),
            new Vector2(350,50), "收起记录", blue);
        history.gameObject.SetActive(false);

        var passportBook = home.items[0].GetComponentInChildren<PassportPageBook>();
        if (passportBook == null || passportBook.pageHinges == null || passportBook.pageHinges.Length == 0)
            throw new Exception("Passport record page missing");
        var stampRoot = new GameObject("ARRIVED stamp · first passport leaf");
        stampRoot.transform.SetParent(passportBook.pageHinges[0], false);
        stampRoot.transform.localPosition = new Vector3(.075f,.004f,0);
        Ring("Outer red stamp", stampRoot.transform, .072f, .0008f, stampRed);
        var inner = Ring("Paper stamp centre", stampRoot.transform, .057f, .001f, paper);
        inner.transform.localPosition = new Vector3(0,.0005f,0);
        var label = new GameObject("ARRIVED legend",typeof(TextMesh)).GetComponent<TextMesh>();
        label.transform.SetParent(stampRoot.transform,false);
        label.transform.localPosition = new Vector3(-.031f,.0018f,.005f);
        label.transform.localRotation = Quaternion.Euler(90,0,0);
        label.text = "ARRIVED"; label.fontSize = 60; label.characterSize = .0012f;
        label.color = new Color(.68f,.16f,.12f);
        stampRoot.SetActive(false);
        archive.stampVisual = stampRoot;

        var homeCard = home.card;
        if (homeCard == null || homeCard.cardRoot == null) throw new Exception("Passport local card missing");
        homeCard.archive = archive;
        var historyAction = Button("Open archived flights", homeCard.cardRoot,
            new Vector2(0,-37), new Vector2(225,38), "查看历史航程", blue);
        homeCard.historyButton = historyAction;
        historyAction.onClick.AddListener(archive.OpenHistory);
        if (homeCard.details != null)
        {
            homeCard.details.rectTransform.anchoredPosition = new Vector2(0,36);
            homeCard.details.rectTransform.sizeDelta = new Vector2(390,76);
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | archive card, stamp, history and offline save";
    }

    static GameObject Ring(string name, Transform parent, float diameter, float height, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name; go.transform.SetParent(parent,false);
        go.transform.localScale = new Vector3(diameter,height*.5f,diameter);
        go.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Canvas Canvas(string name, Transform parent, Vector2 size, float scale)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        go.transform.SetParent(parent,false);
        var canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace;
        var rect=(RectTransform)go.transform;rect.sizeDelta=size;rect.localScale=Vector3.one*scale;
        return canvas;
    }

    static GameObject UI(string name,Transform parent,Vector2 position,Vector2 size,float depth)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.anchoredPosition=position;rect.sizeDelta=size;rect.localPosition+=Vector3.forward*depth;
        return go;
    }

    static Text Text(string name,Transform parent,Vector2 position,Vector2 size,string content,int fontSize,Color color)
    {
        var go=UI(name,parent,position,size,-1);var label=go.AddComponent<Text>();
        label.font=font;label.text=content;label.fontSize=fontSize;label.color=color;
        label.alignment=TextAnchor.MiddleCenter;return label;
    }

    static Button Button(string name,Transform parent,Vector2 position,Vector2 size,string content,Material material)
    {
        var go=UI(name,parent,position,size,-10);var image=go.AddComponent<Image>();image.material=material;
        var button=go.AddComponent<Button>();button.targetGraphic=image;
        Text("Label",go.transform,Vector2.zero,size-new Vector2(12,4),content,19,Color.white);
        var collider=go.AddComponent<BoxCollider>();collider.isTrigger=true;
        collider.size=new Vector3(size.x,size.y,2);
        go.AddComponent<HandPressTarget>().button=button;
        return button;
    }
}

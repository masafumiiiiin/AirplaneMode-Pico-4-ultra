using System;
using System.IO;
using AirplaneMode.CheckIn;
using AirplaneMode.Home;
using AirplaneMode.Tickets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage05
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage04_CheckIn.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage05_TicketGate.unity";
    const string MaterialDir = "Assets/AirplaneMode/Materials/Stage05/";
    static Font font;
    static Material glass, blue, gold, ticketPaper, red, scannerMat, boardMat;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        Directory.CreateDirectory(MaterialDir);
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        var home = UnityEngine.Object.FindAnyObjectByType<SpatialObjectMenu>();
        var checkIn = UnityEngine.Object.FindAnyObjectByType<CheckInPanel>();
        var session = UnityEngine.Object.FindAnyObjectByType<FlightSessionManager>();
        if (home?.items == null || home.items.Length < 5 || checkIn == null || session == null)
            throw new Exception("Stage 04 scene dependencies missing");
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage04/CheckInGlass.mat");
        blue = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___blue_raised.mat");
        gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___gold_raised.mat");
        if (font == null || glass == null || blue == null || gold == null) throw new Exception("UI foundation missing");
        ticketPaper = Material("TicketPaper", new Color(.94f, .88f, .79f));
        red = Material("TicketHeader", new Color(.7f, .15f, .19f));
        scannerMat = Material("ScannerLamp", new Color(.96f, .55f, .22f));
        boardMat = Material("CollectionCorkBoard", new Color(.38f, .25f, .16f));
        var root = new GameObject("Stage 05 · Ticket printing and simulated gate");
        var printer = root.AddComponent<TicketPrintController>();
        printer.session = session;
        var kiosk = home.items[4].transform;
        var collection = home.items[2].transform;
        printer.printerSlot = Anchor("Ticket slot", kiosk, new Vector3(0, .073f, -.116f));
        printer.printerTray = Anchor("Ticket tray", kiosk, new Vector3(0, .045f, -.225f));
        Box("Printer ticket tray", kiosk, new Vector3(0, .032f, -.205f), new Vector3(.20f, .009f, .13f), ticketPaper);

        var ticket = new GameObject("Grabbable simulated boarding pass");
        ticket.transform.SetParent(root.transform, false);
        ticket.transform.position = printer.printerTray.position;
        Box("Ticket stock", ticket.transform, Vector3.zero, new Vector3(.18f, .078f, .003f), ticketPaper);
        Box("Red boarding header", ticket.transform, new Vector3(0, .030f, -.0025f),
            new Vector3(.18f, .018f, .001f), red);
        var ticketCanvas = Canvas("Ticket ink", ticket.transform, new Vector2(180, 78), .001f);
        ticketCanvas.transform.localPosition = new Vector3(0, 0, -.004f);
        printer.ticketText = Text("Route and session ink", ticketCanvas.transform, Vector2.zero,
            new Vector2(172, 72), "", 12, new Color(.10f, .16f, .23f));
        var hit = ticket.AddComponent<BoxCollider>(); hit.size = new Vector3(.19f, .085f, .016f);
        ticket.AddComponent<TicketGrabInteract>().printer = printer;
        printer.ticket = ticket.transform;

        var scanner = new GameObject("GateScanner"); scanner.transform.SetParent(root.transform, false);
        scanner.transform.position = new Vector3(-.42f, .755f, 1.00f);
        Box("Scanner body", scanner.transform, Vector3.zero, new Vector3(.22f, .035f, .14f), blue);
        printer.scannerLamp = Box("ScanLamp", scanner.transform, new Vector3(0, .02f, -.03f),
            new Vector3(.16f, .006f, .011f), scannerMat).GetComponent<Renderer>();
        printer.scannerTarget = Anchor("ScanTarget", scanner.transform, new Vector3(0, .040f, 0));
        printer.collectionSticker = Anchor("Sticker on suitcase", collection, new Vector3(0, .10f, -.08f));
        var board = new GameObject("Desk clipboard for full boarding pass");
        board.transform.SetParent(root.transform, false);
        board.transform.position = new Vector3(.25f, .88f, 1.32f);
        Box("Cork face", board.transform, Vector3.zero, new Vector3(.235f, .20f, .012f), boardMat);
        Box("Metal ticket clip", board.transform, new Vector3(0, .092f, -.011f),
            new Vector3(.068f, .019f, .012f), ticketPaper);
        printer.collectionHanging = Anchor("Full pass under clipboard clip", board.transform,
            new Vector3(0, -.012f, -.018f));

        var statusCanvas = Canvas("GateStatusCanvas", root.transform, new Vector2(500, 175), .001f);
        statusCanvas.transform.position = new Vector3(-.49f, 1.07f, 1.08f);
        var backdrop = UI("Cyan glass gate status", statusCanvas.transform, Vector2.zero, new Vector2(500, 175), 0);
        backdrop.AddComponent<Image>().material = glass;
        Text("Gate title", backdrop.transform, new Vector2(0, 56), new Vector2(470, 45),
            "模拟登机口  /  GATE SCAN", 25, Color.white);
        printer.scannerStatus = Text("GateFeedback", backdrop.transform, new Vector2(0, 2),
            new Vector2(450, 68), "请先确认本次模拟值机偏好", 18, new Color(.75f, .91f, 1f));
        Text("Gate guidance", backdrop.transform, new Vector2(0, -58), new Vector2(450, 30),
            "抓取票据并放到桌面扫码器上", 16, new Color(.68f, .83f, .96f));

        var modeCanvas = Canvas("Collection display switch", root.transform, new Vector2(330, 130), .001f);
        modeCanvas.transform.position = new Vector3(.02f, 1.04f, 1.07f);
        var modePanel = UI("Collection glass", modeCanvas.transform, Vector2.zero, new Vector2(330, 130), 0);
        modePanel.AddComponent<Image>().material = glass;
        printer.collectionStatus = Text("Collection mode status", modePanel.transform,
            new Vector2(0, 35), new Vector2(310, 40), "收藏表现：票根贴纸", 16, Color.white);
        var modeButton = Button("Switch collection display", modePanel.transform, new Vector2(0, -27),
            new Vector2(270, 48), "切换贴纸 / 整票", blue);
        printer.collectionModeButton = modeButton;

        checkIn.ticketPrinter = printer;
        var window = checkIn.root.transform;
        checkIn.printButton = Button("Print simulated ticket", window, new Vector2(0, -250),
            new Vector2(510, 55), "打印模拟登机牌  /  PRINT", gold);
        checkIn.printButton.gameObject.SetActive(false);
        var confirmLabel = checkIn.confirmButton.GetComponentInChildren<Text>();
        if (confirmLabel != null) confirmLabel.text = "确认偏好  /  CONFIRM";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | ticket, slot, tray, scanner, collection display";
    }

    static Material Material(string name, Color color)
    {
        var path = MaterialDir + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Transform Anchor(string name, Transform parent, Vector3 localPosition)
    {
        var anchor = new GameObject(name).transform;
        anchor.SetParent(parent, false); anchor.localPosition = localPosition;
        return anchor;
    }

    static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.SetParent(parent, false); go.transform.localPosition = localPosition; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Canvas Canvas(string name, Transform parent, Vector2 size, float scale)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)go.transform; rect.sizeDelta = size; rect.localScale = Vector3.one * scale;
        return canvas;
    }

    static GameObject UI(string name, Transform parent, Vector2 position, Vector2 size, float depth)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size; rect.localPosition += Vector3.forward * depth;
        return go;
    }

    static Text Text(string name, Transform parent, Vector2 position, Vector2 size, string content, int fontSize, Color color)
    {
        var go = UI(name, parent, position, size, -1);
        var label = go.AddComponent<Text>(); label.font = font; label.text = content; label.fontSize = fontSize;
        label.color = color; label.alignment = TextAnchor.MiddleCenter;
        return label;
    }

    static Button Button(string name, Transform parent, Vector2 position, Vector2 size, string content, Material material)
    {
        var go = UI(name, parent, position, size, -10);
        var image = go.AddComponent<Image>(); image.material = material;
        var button = go.AddComponent<Button>(); button.targetGraphic = image;
        Text("Label", go.transform, Vector2.zero, size - new Vector2(12, 4), content, 18, Color.white);
        var collider = go.AddComponent<BoxCollider>(); collider.isTrigger = true;
        collider.size = new Vector3(size.x, size.y, 2);
        go.AddComponent<HandPressTarget>().button = button;
        return button;
    }
}

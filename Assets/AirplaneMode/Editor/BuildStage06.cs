using System;
using System.IO;
using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using AirplaneMode.RoomSetup;
using AirplaneMode.Tickets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage06
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage05_TicketGate.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage06_CabinWindow.unity";
    const string MaterialDir = "Assets/AirplaneMode/Materials/Stage06/";
    const string MeshDir = "Assets/AirplaneMode/Meshes/Stage06/";
    static Font font;
    static Material glass, blue, gold, sky, shell, seat, trim, tray;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        Directory.CreateDirectory(MaterialDir);
        Directory.CreateDirectory(MeshDir);
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        var home = UnityEngine.Object.FindAnyObjectByType<SpatialObjectMenu>();
        var session = UnityEngine.Object.FindAnyObjectByType<FlightSessionManager>();
        var ticket = UnityEngine.Object.FindAnyObjectByType<TicketPrintController>();
        var search = UnityEngine.Object.FindAnyObjectByType<FlightSearchPanel>();
        var checkIn = UnityEngine.Object.FindAnyObjectByType<CheckInPanel>();
        if (home?.items == null || home.items.Length != 5 || session == null || ticket == null ||
            search == null || checkIn == null) throw new Exception("Stage 05 scene dependencies missing");
        var mrBootstrap = UnityEngine.Object.FindAnyObjectByType<PicoMrSceneBootstrap>();
        if (mrBootstrap?.editorPreviewCamera == null) throw new Exception("Editor preview camera missing");
        if (mrBootstrap.editorPreviewCamera.GetComponent<AudioListener>() == null)
            mrBootstrap.editorPreviewCamera.AddComponent<AudioListener>();
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage04/CheckInGlass.mat");
        blue = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___blue_raised.mat");
        gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___gold_raised.mat");
        if (font == null || glass == null || blue == null || gold == null) throw new Exception("UI assets missing");
        var skyShader = Shader.Find("AirplaneMode/CabinWindowSky");
        if (skyShader == null) throw new Exception("CabinWindowSky shader missing");
        sky = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "CabinWindowSky.mat");
        if (sky == null)
        {
            sky = new Material(skyShader) { name = "CabinWindowSky" };
            AssetDatabase.CreateAsset(sky, MaterialDir + "CabinWindowSky.mat");
        }
        shell = Lit("CabinShell", new Color(.39f, .45f, .54f), .18f, .44f);
        seat = Lit("CabinSeatNavy", new Color(.045f, .09f, .16f), 0f, .15f);
        trim = Lit("WindowIvoryTrim", new Color(.85f, .83f, .78f), .15f, .68f);
        trim.SetFloat("_Cull", 0f);
        tray = Lit("TrayWarmGrey", new Color(.55f, .53f, .50f), .12f, .48f);
        var ring = WindowRingMesh();

        var root = new GameObject("Stage 06 · MR window");
        var controller = root.AddComponent<CabinExperienceController>();
        controller.session = session; controller.ticket = ticket; controller.home = home;
        controller.flightSearch = search; controller.checkIn = checkIn; controller.skyMaterial = sky;
        controller.desktopObjects = new GameObject[] {
            home.items[0].gameObject, home.items[1].gameObject, home.items[2].gameObject,
            home.items[3].gameObject, home.items[4].gameObject,
            session.search.gameObject, session.gameObject, ticket.gameObject
        };
        controller.boardingPanels = new GameObject[] {
            (ticket.transform.Find("GateStatusCanvas") ?? ticket.transform.Find("Gate scan · local status panel"))?.gameObject,
            ticket.transform.Find("Collection display switch")?.gameObject
        };
        var anchor = new GameObject("Fixed cabin anchor · no camera motion");
        anchor.transform.SetParent(root.transform, false);
        controller.cabinAnchor = anchor.transform;
        var mrRoot = new GameObject("MR local window · desktop remains visible");
        mrRoot.transform.SetParent(anchor.transform, false);
        controller.mrRoot = mrRoot;
        controller.mrWindow = Window("MR window", mrRoot.transform, ring, .72f);

        var canvas = Canvas("Cabin focus · world-space controls", anchor.transform, new Vector2(650, 380), .001f);
        canvas.transform.localPosition = new Vector3(0, 1.07f, 1.11f);
        controller.hudRoot = canvas.transform;
        var panel = UI("Cabin glass · asymmetric corners", canvas.transform, Vector2.zero, new Vector2(650, 380), 0);
        panel.AddComponent<Image>().material = glass;
        Text("Title", panel.transform, new Vector2(0, 155), new Vector2(610, 45),
            "飞行专注  /  IN-FLIGHT FOCUS", 27, Color.white);
        controller.routeText = Text("Shared route and progress", panel.transform, new Vector2(0, 108),
            new Vector2(590, 32), "等待验票", 18, new Color(.72f, .89f, 1f));
        controller.timerText = Text("Focus timer", panel.transform, new Vector2(0, 44),
            new Vector2(580, 85), "01:30:00", 49, Color.white);
        controller.mrButton = Button("Enter MR window", panel.transform, new Vector2(-155, -28),
            new Vector2(285, 52), "MR 桌面舷窗", blue);
        controller.pauseButton = Button("Pause or resume focus", panel.transform, new Vector2(-155, -90),
            new Vector2(285, 52), "暂停专注", gold);
        controller.pauseLabel = controller.pauseButton.GetComponentInChildren<Text>();
        controller.exitButton = Button("Return to desk", panel.transform, new Vector2(155, -90),
            new Vector2(285, 52), "返回桌面", blue);
        controller.statusText = Text("Cabin status", panel.transform, new Vector2(0, -151),
            new Vector2(610, 49), "请先验票，再进入 MR 舷窗", 16,
            new Color(.73f, .91f, 1f));

        var fade = Canvas("Comfort fade · camera attached at entry", root.transform, new Vector2(1600, 1000), .001f);
        var fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        var fadeImage = UI("Black comfort transition", fade.transform, Vector2.zero, new Vector2(1600, 1000), 0).AddComponent<Image>();
        fadeImage.color = Color.black; fadeImage.raycastTarget = false;
        fadeGroup.alpha = 0; fadeGroup.blocksRaycasts = false; fadeGroup.interactable = false;
        controller.fadeOverlay = fadeGroup;
        controller.ambience = root.AddComponent<AudioSource>();
        controller.ambience.spatialBlend = 0f;
        controller.ambience.playOnAwake = false;
        controller.ambience.volume = .045f;
        mrRoot.SetActive(false);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | MR window, shared timer and comfort fade";
    }

    static void BuildVrCabin(Transform parent)
    {
        Box("Cabin floor", parent, new Vector3(0, .05f, .46f), new Vector3(2.4f, .10f, 2.8f), shell);
        Box("Cabin ceiling", parent, new Vector3(0, 2.30f, .46f), new Vector3(2.4f, .09f, 2.8f), shell);
        Box("Left wall", parent, new Vector3(-1.17f, 1.19f, .46f), new Vector3(.07f, 2.25f, 2.8f), shell);
        Box("Right wall", parent, new Vector3(1.17f, 1.19f, .46f), new Vector3(.07f, 2.25f, 2.8f), shell);
        Box("Front cabin bulkhead", parent, new Vector3(0, 1.18f, 1.83f), new Vector3(2.4f, 2.26f, .08f), shell);
        Box("Rear cabin bulkhead", parent, new Vector3(0, 1.18f, -.91f), new Vector3(2.4f, 2.26f, .08f), shell);
        Box("Seat cushion", parent, new Vector3(0, .58f, -.17f), new Vector3(.68f, .14f, .72f), seat);
        Box("Seat back", parent, new Vector3(0, 1.06f, -.50f), new Vector3(.69f, .96f, .15f), seat);
        Box("Left armrest", parent, new Vector3(-.42f, .73f, .02f), new Vector3(.11f, .16f, .73f), seat);
        Box("Right armrest", parent, new Vector3(.42f, .73f, .02f), new Vector3(.11f, .16f, .73f), seat);
        Box("Virtual tray table", parent, new Vector3(0, .75f, .84f), new Vector3(.66f, .045f, .34f), tray);
        Box("Tray table gold edge", parent, new Vector3(0, .75f, .67f), new Vector3(.66f, .012f, .008f), trim);
        Box("Overhead reading lamp", parent, new Vector3(0, 2.235f, .22f), new Vector3(.24f, .015f, .12f), trim);
    }

    static Transform Window(string name, Transform parent, Mesh ring, float size)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        root.localScale = Vector3.one * size;
        var skyGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        skyGo.name = "Progress-driven sunset sky and wing";
        skyGo.transform.SetParent(root, false);
        skyGo.transform.localPosition = new Vector3(0, 0, .012f);
        skyGo.transform.localScale = new Vector3(.57f, .75f, 1f);
        skyGo.GetComponent<Renderer>().sharedMaterial = sky;
        UnityEngine.Object.DestroyImmediate(skyGo.GetComponent<Collider>());
        var frame = new GameObject("Beveled oval window rim", typeof(MeshFilter), typeof(MeshRenderer));
        frame.transform.SetParent(root, false);
        frame.GetComponent<MeshFilter>().sharedMesh = ring;
        frame.GetComponent<MeshRenderer>().sharedMaterial = trim;
        var sill = Box("Window lower sill", root, new Vector3(0, -.39f, -.025f),
            new Vector3(.56f, .065f, .07f), trim);
        return root;
    }

    static Mesh WindowRingMesh()
    {
        const string path = MeshDir + "OvalWindowFrame.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        const int segments = 80;
        var vertices = new Vector3[segments * 4];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[segments * 18];
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2 / segments;
            float x = Mathf.Cos(a), y = Mathf.Sin(a);
            vertices[i * 4] = new Vector3(x * .278f, y * .368f, -.004f);
            vertices[i * 4 + 1] = new Vector3(x * .33f, y * .42f, -.004f);
            vertices[i * 4 + 2] = new Vector3(x * .278f, y * .368f, .018f);
            vertices[i * 4 + 3] = new Vector3(x * .33f, y * .42f, .018f);
            for (int j = 0; j < 4; j++) { normals[i * 4 + j] = Vector3.back; uv[i * 4 + j] = new Vector2(x*.5f+.5f,y*.5f+.5f); }
            int next = (i + 1) % segments * 4;
            int t = i * 18, v = i * 4;
            triangles[t] = v; triangles[t+1] = v+1; triangles[t+2] = next;
            triangles[t+3] = v+1; triangles[t+4] = next+1; triangles[t+5] = next;
            triangles[t+6] = v; triangles[t+7] = next; triangles[t+8] = v+2;
            triangles[t+9] = next; triangles[t+10] = next+2; triangles[t+11] = v+2;
            triangles[t+12] = v+1; triangles[t+13] = v+3; triangles[t+14] = next+1;
            triangles[t+15] = v+3; triangles[t+16] = next+3; triangles[t+17] = next+1;
        }
        var mesh = new Mesh { name = "OvalWindowFrame_80Segments" };
        mesh.vertices = vertices; mesh.normals = normals; mesh.uv = uv; mesh.triangles = triangles;
        mesh.RecalculateBounds(); mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Material Lit(string name, Color color, float metallic, float smoothness)
    {
        var path = MaterialDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        mat.SetColor("_BaseColor", color); mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.SetParent(parent, false); go.transform.localPosition = position;
        go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = material;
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
        var label = go.AddComponent<Text>(); label.font = font; label.text = content;
        label.fontSize = fontSize; label.color = color; label.alignment = TextAnchor.MiddleCenter;
        return label;
    }

    static Button Button(string name, Transform parent, Vector2 position, Vector2 size, string content, Material mat)
    {
        var go = UI(name, parent, position, size, -10);
        var image = go.AddComponent<Image>(); image.material = mat;
        var button = go.AddComponent<Button>(); button.targetGraphic = image;
        Text("Label", go.transform, Vector2.zero, size - new Vector2(12,4), content, 18, Color.white);
        var collider = go.AddComponent<BoxCollider>(); collider.isTrigger = true;
        collider.size = new Vector3(size.x,size.y,2);
        go.AddComponent<HandPressTarget>().button = button;
        return button;
    }
}

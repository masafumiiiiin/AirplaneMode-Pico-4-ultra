using System;
using System.Collections.Generic;
using System.IO;
using AirplaneMode.Cabin;
using AirplaneMode.Home;
using AirplaneMode.Tickets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class ApplyStage09ClarityAndGrab
{
    const string SourceScene = "Assets/AirplaneMode/Scenes/Stage09_LocalUIPolish.unity";
    const string OutputScene = "Assets/AirplaneMode/Scenes/Stage09_ClearSpatialUI.unity";
    const string MeshPath = "Assets/AirplaneMode/Meshes/Stage09/FixedCapsuleGrip.asset";
    const string MaterialPath = "Assets/AirplaneMode/Materials/Stage09/FixedCapsuleGrip.mat";

    static readonly (string canvas, string panel)[] Panels = {
        ("Room Setup · World Space UI", "Glass panel"),
        ("Selected Object · Local Spatial Card", "Glass Card · varied rounded corners"),
        ("Flight Search · floating glass window", "Deep blue glass · varied corners"),
        ("Check-in · local spatial panel", "Check-in glass · asymmetrical rounded corners"),
        ("GateStatusCanvas", "Cyan glass gate status"),
        ("Collection display switch", "Collection glass"),
        ("Cabin focus · world-space controls", "Cabin glass · asymmetric corners"),
        ("Object-side service card", "Service glass · rounded and raised"),
        ("Arrival card · world-space glass", "Arrival glass"),
        ("Passport history · world-space glass", "History glass")
    };

    public static string All()
    {
        EditorApplication.isPlaying = false;
        var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        Directory.CreateDirectory(Path.GetDirectoryName(MeshPath));
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (mesh == null)
        {
            mesh = MakeCapsule();
            AssetDatabase.CreateAsset(mesh, MeshPath);
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "FixedCapsuleGrip" };
            material.SetColor("_BaseColor", new Color(.31f, .77f, .96f, 1f));
            material.SetFloat("_Metallic", .24f);
            material.SetFloat("_Smoothness", .78f);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        string gateCanvasName = Array.Exists(canvases, candidate => candidate.name == "GateStatusCanvas")
            ? "GateStatusCanvas" : "Gate scan · local status panel";
        var root = new GameObject("Stage 09 · Movable panel grips");
        int panelCount = 0;
        foreach (var pair in Panels)
        {
            Canvas canvas = null;
            foreach (var candidate in canvases) if (candidate.name == (pair.canvas == "GateStatusCanvas" ? gateCanvasName : pair.canvas)) { canvas = candidate; break; }
            if (canvas == null) throw new Exception("Panel Canvas missing: " + pair.canvas);
            var panel = canvas.transform.Find(pair.panel) as RectTransform;
            if (panel == null) throw new Exception("Panel root missing: " + pair.canvas + " / " + pair.panel);
            AddGrip(root.transform, panel, mesh, material, pair.canvas);
            panelCount++;
        }

        HideText(canvases, "Room Setup · World Space UI", "Subtitle");
        HideText(canvases, "Flight Search · floating glass window", "Disclaimer");
        HideText(canvases, "Check-in · local spatial panel", "Privacy note");
        HideText(canvases, gateCanvasName, "Gate guidance");
        SetText(canvases, "Room Setup · World Space UI", "Title", "扫描房间");
        SetText(canvases, "Flight Search · floating glass window", "Heading", "选择航班");
        SetText(canvases, "Check-in · local spatial panel", "Title", "模拟值机");
        SetText(canvases, gateCanvasName, "Gate title", "登机口");
        SetText(canvases, "Cabin focus · world-space controls", "Title", "飞行专注");
        SetText(canvases, "Arrival card · world-space glass", "Arrival title", "已抵达");
        SetText(canvases, "Passport history · world-space glass", "History heading", "飞行记录");
        SetText(canvases, "Cabin focus · world-space controls", "Cabin status", "");
        SetText(canvases, "Cabin focus · world-space controls", "Service prompt", "");
        SetText(canvases, "Check-in · local spatial panel", "Check-in status", "");
        SetText(canvases, gateCanvasName, "Gate feedback", "");
        SetText(canvases, "Collection display switch", "Collection mode status", "票根贴纸");
        SetText(canvases, "Flight Search · floating glass window", "Search status", "");
        SetButtonLabel(canvases, "Flight Search · floating glass window", "Search", "搜索航线");
        SetButtonLabel(canvases, "Check-in · local spatial panel", "Seat tab", "座位");
        SetButtonLabel(canvases, "Check-in · local spatial panel", "Service tab", "服务");
        SetButtonLabel(canvases, "Check-in · local spatial panel", "Review tab", "确认");
        SetButtonLabel(canvases, "Check-in · local spatial panel", "Confirm preferences", "确认偏好");
        SetButtonLabel(canvases, "Check-in · local spatial panel", "Print simulated ticket", "打印登机牌");
        SetButtonLabel(canvases, "Collection display switch", "Switch collection display", "切换展示");

        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>();
        var ticket = UnityEngine.Object.FindAnyObjectByType<TicketPrintController>();
        var home = UnityEngine.Object.FindAnyObjectByType<SpatialHomeCard>();
        if (cabin == null || cabin.mrWindow == null)
            throw new Exception("MR/VR windows missing");
        if (ticket == null || home == null) throw new Exception("Ticket or home card missing");
        foreach (var canvas in canvases)
        {
            if (canvas.name == gateCanvasName) ticket.gatePanel = canvas.gameObject;
            if (canvas.name == "Collection display switch") home.collectionCanvas = canvas.gameObject;
        }
        if (ticket.gatePanel == null || home.collectionCanvas == null)
            throw new Exception("Gate or collection panel missing");
        AddWindowGrab(cabin.mrWindow);

        EditorSceneManager.SaveScene(scene, OutputScene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(OutputScene, true) };
        AssetDatabase.SaveAssets();
        return OutputScene + " | " + panelCount + " fixed-size panel grips, 2 movable side windows";
    }

    static void AddGrip(Transform root, RectTransform panel, Mesh mesh, Material material, string label)
    {
        var go = new GameObject("Grip · " + label, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root, false);
        go.transform.localScale = Vector3.one; // Geometry is authored at final size; never stretch the grip.
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        var collider = go.AddComponent<CapsuleCollider>();
        collider.direction = 0;
        collider.radius = .018f;
        collider.height = .16f;
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var xr = go.AddComponent<XRGrabInteractable>();
        xr.trackPosition = true;
        xr.trackRotation = true;
        var drag = go.AddComponent<SpatialGrabTarget>();
        drag.target = panel;
        drag.panelRect = panel;
        drag.bottomGap = 27f;
        drag.SyncToPanel();
        renderer.enabled = panel.gameObject.activeInHierarchy;
        collider.enabled = panel.gameObject.activeInHierarchy;
    }

    static void AddWindowGrab(Transform window)
    {
        if (window.GetComponent<SpatialGrabTarget>() != null) return;
        var collider = window.gameObject.AddComponent<BoxCollider>();
        collider.center = Vector3.zero;
        collider.size = new Vector3(.68f, .85f, .085f);
        var body = window.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var xr = window.gameObject.AddComponent<XRGrabInteractable>();
        xr.trackPosition = true;
        xr.trackRotation = true;
        var drag = window.gameObject.AddComponent<SpatialGrabTarget>();
        drag.target = window;
    }

    static Text FindText(Canvas[] canvases, string canvasName, string textName)
    {
        foreach (var canvas in canvases)
            if (canvas.name == canvasName)
                foreach (var text in canvas.GetComponentsInChildren<Text>(true))
                    if (text.name == textName) return text;
        throw new Exception("Text missing: " + canvasName + " / " + textName);
    }

    static void HideText(Canvas[] canvases, string canvasName, string textName)
    {
        var text = FindText(canvases, canvasName, textName);
        text.enabled = false; // Preserve references and data for later editing.
        text.raycastTarget = false;
    }

    static void SetText(Canvas[] canvases, string canvasName, string textName, string value)
        => FindText(canvases, canvasName, textName).text = value;

    static void SetButtonLabel(Canvas[] canvases, string canvasName, string buttonName, string label)
    {
        foreach (var canvas in canvases)
            if (canvas.name == canvasName)
                foreach (var button in canvas.GetComponentsInChildren<Button>(true))
                    if (button.name == buttonName)
                    {
                        var text = button.GetComponentInChildren<Text>(true);
                        if (text == null) throw new Exception("Button label missing: " + buttonName);
                        text.text = label;
                        return;
                    }
        throw new Exception("Button missing: " + canvasName + " / " + buttonName);
    }

    static Mesh MakeCapsule()
    {
        const int around = 16;
        const int capSteps = 8;
        const float halfBody = .052f;
        const float radius = .012f;
        var rings = new List<Vector2>();
        for (int i = 0; i <= capSteps; i++)
        {
            float a = -Mathf.PI * .5f + i * Mathf.PI * .5f / capSteps;
            rings.Add(new Vector2(-halfBody + Mathf.Sin(a) * radius, Mathf.Cos(a) * radius));
        }
        rings.Add(new Vector2(halfBody, radius));
        for (int i = 1; i <= capSteps; i++)
        {
            float a = i * Mathf.PI * .5f / capSteps;
            rings.Add(new Vector2(halfBody + Mathf.Sin(a) * radius, Mathf.Cos(a) * radius));
        }
        var vertices = new Vector3[rings.Count * around];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[(rings.Count - 1) * around * 6];
        for (int r = 0; r < rings.Count; r++)
            for (int s = 0; s < around; s++)
            {
                float a = 2f * Mathf.PI * s / around;
                int v = r * around + s;
                vertices[v] = new Vector3(rings[r].x, Mathf.Cos(a) * rings[r].y, Mathf.Sin(a) * rings[r].y);
                uv[v] = new Vector2(r / (float)(rings.Count - 1), s / (float)around);
            }
        int t = 0;
        for (int r = 0; r < rings.Count - 1; r++)
            for (int s = 0; s < around; s++)
            {
                int a = r * around + s, b = r * around + (s + 1) % around;
                int c = (r + 1) * around + s, d = (r + 1) * around + (s + 1) % around;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }
        var mesh = new Mesh { name = "Fixed horizontal capsule grip · 128mm × 24mm" };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

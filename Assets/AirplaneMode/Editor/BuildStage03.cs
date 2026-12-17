using System;
using System.IO;
using System.Collections.Generic;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class BuildStage03
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage02_ObjectHome.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage03_FlightSearch.unity";
    const string DataPath = "Assets/AirplaneMode/Data/Stage03/";
    static Font font;
    static Material panelMat, buttonMat, goldMat;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        Directory.CreateDirectory(DataPath);
        Directory.CreateDirectory("Assets/AirplaneMode/Materials/Stage03/");
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        panelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Panel___deep_blue.mat");
        buttonMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___blue_raised.mat");
        goldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___gold_raised.mat");
        if (font == null || panelMat == null || buttonMat == null || goldMat == null)
            throw new Exception("Stage 2 UI materials/font missing");
        var home = UnityEngine.Object.FindAnyObjectByType<SpatialObjectMenu>();
        if (home == null || home.items == null || home.items.Length < 2) throw new Exception("Stage 2 home missing");

        var passportItem = home.items[0];
        var flip = passportItem.GetComponentInChildren<PassportFlip>();
        if (flip == null) throw new Exception("Stage 2 passport cover missing");
        if (flip.recordPage != null) flip.recordPage.SetActive(false);
        flip.recordPage = null;
        var book = passportItem.modelRoot.gameObject.AddComponent<PassportPageBook>();
        book.cover = flip;
        book.pageHinges = new Transform[3];
        var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/IvoryPaper.mat");
        if (paper == null) throw new Exception("Passport paper material missing");
        for (int i = 0; i < 3; i++)
        {
            var hinge = new GameObject("Page " + (i + 1) + " · spine bone").transform;
            hinge.SetParent(passportItem.modelRoot, false);
            hinge.localPosition = new Vector3(-.075f, .023f + i * .0015f, 0f);
            var page = GameObject.CreatePrimitive(PrimitiveType.Cube);
            page.name = "Paper leaf " + (i + 1);
            page.transform.SetParent(hinge, false);
            page.transform.localPosition = new Vector3(.074f, 0f, 0f);
            page.transform.localScale = new Vector3(.148f, .0013f, .197f);
            page.GetComponent<Renderer>().sharedMaterial = paper;
            UnityEngine.Object.DestroyImmediate(page.GetComponent<Collider>());
            book.pageHinges[i] = hinge;
        }

        var root = new GameObject("Stage 03 · Offline Flight Search");
        var session = root.AddComponent<FlightSearchSession>();
        session.config = AssetDatabase.LoadAssetAtPath<FlightSearchConfig>(DataPath + "FlightSearchConfig.asset");
        if (session.config == null)
        {
            if (File.Exists(DataPath + "FlightSearchConfig.asset"))
                AssetDatabase.DeleteAsset(DataPath + "FlightSearchConfig.asset");
            session.config = ScriptableObject.CreateInstance<FlightSearchConfig>();
            AssetDatabase.CreateAsset(session.config, DataPath + "FlightSearchConfig.asset");
        }
        session.routeJson = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath + "routes.json");
        if (session.routeJson == null) throw new Exception("Offline route samples missing");

        var globeItem = home.items[1];
        var earth = FindRecursive(globeItem.modelRoot, "NASA_Earth_sphere");
        if (earth == null) throw new Exception("Earth sphere mesh missing");
        var pivot = new GameObject("Earth · independently rotatable routes").transform;
        pivot.SetParent(globeItem.modelRoot, false);
        pivot.position = earth.position;
        earth.SetParent(pivot, true);
        var display = globeItem.gameObject.AddComponent<GlobeRouteDisplay>();
        display.session = session;
        display.config = session.config;
        display.spinningEarth = pivot;
        var sphereTouch = pivot.gameObject.AddComponent<SphereCollider>();
        sphereTouch.radius = session.config.globeRadiusMetres;
        sphereTouch.isTrigger = true;
        var spin = globeItem.gameObject.AddComponent<GlobeSpinInput>();
        spin.display = display;
        spin.touchSphere = sphereTouch;
        display.routeMaterial = SimpleMat("Route · cyan", new Color(.24f, .83f, 1f, .9f));
        display.selectedRouteMaterial = SimpleMat("Route · selected gold", new Color(1f, .68f, .24f, 1f));
        display.markerMaterial = SimpleMat("Airport · warm beacon", new Color(1f, .84f, .44f, 1f));
        var token = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        token.name = "Route aircraft · animated marker";
        token.transform.SetParent(pivot, false);
        token.transform.localScale = new Vector3(.002f, .003f, .006f);
        UnityEngine.Object.DestroyImmediate(token.GetComponent<Collider>());
        token.GetComponent<Renderer>().sharedMaterial = display.selectedRouteMaterial;
        display.airplaneToken = token.transform;
        var tokenPick = new GameObject("Tap moving aircraft");
        tokenPick.transform.SetParent(pivot, false);
        var tokenCollider = tokenPick.AddComponent<SphereCollider>();
        tokenCollider.radius = .009f;
        var tokenTarget = tokenPick.AddComponent<RoutePickTarget>();
        tokenTarget.display = display; tokenTarget.useCurrentRoute = true;
        display.airplanePickTarget = tokenPick.transform;

        var canvasGo = new GameObject("Flight Search · floating glass window", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(FlightSearchPanel));
        canvasGo.transform.SetParent(root.transform, false);
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)canvasGo.transform;
        rect.sizeDelta = new Vector2(610, 700);
        rect.localScale = Vector3.one * .001f;
        rect.position = new Vector3(.52f, 1.11f, 1.10f);
        rect.rotation = Quaternion.identity;
        canvasGo.GetComponent<GraphicRaycaster>().blockingObjects = GraphicRaycaster.BlockingObjects.None;
        var window = UI("Deep blue glass · varied corners", rect, Vector2.zero, new Vector2(610, 700), 0);
        window.AddComponent<Image>().material = panelMat;
        Text("Heading", window.transform, new Vector2(-4, 276), new Vector2(550, 55), "选择自习航班  /  FLIGHT SEARCH", 31, Color.white);
        Text("Disclaimer", window.transform, new Vector2(0, 229), new Vector2(550, 42), "离线资料 · 应用内模拟航程，不提供真实机票", 17, new Color(.73f, .86f, .94f));
        var panel = canvasGo.GetComponent<FlightSearchPanel>();
        panel.session = session; panel.globe = display; panel.root = window.GetComponent<RectTransform>();
        display.panel = panel;
        panel.daysField = NumberField("Days", window.transform, new Vector2(-183, 165), "0", "天");
        panel.hoursField = NumberField("Hours", window.transform, new Vector2(0, 165), "1", "时");
        panel.minutesField = NumberField("Minutes", window.transform, new Vector2(183, 165), "30", "分");
        int[] quick = {25, 50, 90};
        panel.quickButtons = new Button[quick.Length];
        for (int i = 0; i < quick.Length; i++)
            panel.quickButtons[i] = Button("Quick " + quick[i], window.transform,
                new Vector2(-184 + 184 * i, 94), new Vector2(150, 52), quick[i] + " 分", buttonMat);
        panel.searchButton = Button("Search", window.transform, new Vector2(0, 28), new Vector2(540, 60), "搜索匹配航线", goldMat);
        panel.status = Text("Search status", window.transform, new Vector2(0, -25), new Vector2(540, 44), "", 19, new Color(.65f, .88f, 1f));
        panel.candidateButtons = new Button[3]; panel.candidateLabels = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            var button = Button("Route candidate " + i, window.transform, new Vector2(0, -93 - i * 63),
                new Vector2(540, 56), "", buttonMat);
            panel.candidateButtons[i] = button;
            panel.candidateLabels[i] = button.GetComponentInChildren<Text>();
        }
        panel.details = Text("Selected route details", window.transform, new Vector2(0, -299),
            new Vector2(540, 76), "", 19, new Color(.89f, .95f, 1f));
        panel.closeButton = Button("Close", window.transform, new Vector2(267, 286), new Vector2(52, 48), "×", goldMat);
        home.card.flightSearch = panel;
        var homeCard = home.card;
        homeCard.cardRoot.sizeDelta = new Vector2(430, 340);
        homeCard.previousPageButton = Button("Previous passport page", homeCard.cardRoot,
            new Vector2(-105, -147), new Vector2(185, 45), "上一页", buttonMat);
        homeCard.nextPageButton = Button("Next passport page", homeCard.cardRoot,
            new Vector2(105, -147), new Vector2(185, 45), "下一页", buttonMat);
        homeCard.previousPageButton.gameObject.SetActive(false);
        homeCard.nextPageButton.gameObject.SetActive(false);

        var pbr = UpgradePbrTextures();
        foreach (var item in home.items)
            foreach (var renderer in item.modelRoot.GetComponentsInChildren<Renderer>(true))
                if (renderer.sharedMaterial != null && pbr.TryGetValue(renderer.sharedMaterial.name, out var material))
                    renderer.sharedMaterial = material;
        var outlineShader = Shader.Find("AirplaneMode/SpatialModelOutline");
        if (outlineShader == null) throw new Exception("URP model outline shader missing");
        string outlinePath = "Assets/AirplaneMode/Materials/Stage03/Model_Outline.mat";
        var outline = AssetDatabase.LoadAssetAtPath<Material>(outlinePath);
        if (outline == null)
        {
            outline = new Material(outlineShader) { name = "Model Outline" };
            outline.SetColor("_Color", new Color(.38f, .79f, 1f, .48f));
            outline.SetFloat("_Width", .0012f);
            AssetDatabase.CreateAsset(outline, outlinePath);
        }
        string[] outlined = { "Cover_navy_leather", "NASA_Earth_sphere", "Collection hinged lid", "Airframe_fuselage", "Kiosk_body" };
        foreach (var item in home.items)
            foreach (var renderer in item.modelRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (Array.IndexOf(outlined, renderer.name) < 0) continue;
                var materials = new List<Material>(renderer.sharedMaterials) { outline };
                renderer.sharedMaterials = materials.ToArray();
            }

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | airports=8 routes=5 | controls=3 numeric + 3 quick";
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

    static Material SimpleMat(string name, Color color)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        mat.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(mat, "Assets/AirplaneMode/Materials/Stage03/" + name.Replace(' ', '_').Replace('·', '_') + ".mat");
        return mat;
    }

    static Dictionary<string, Material> UpgradePbrTextures()
    {
        const string textureDir = "Assets/AirplaneMode/Textures/Stage03/";
        const string materialDir = "Assets/AirplaneMode/Materials/Stage03/";
        Directory.CreateDirectory(textureDir);
        string[] keys = { "NavyLeather", "CognacLeather", "IvoryPaper", "BrushedMetal", "NASA_BlueMarble" };
        var result = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        foreach (string key in keys)
        {
            string basePath = "Assets/AirplaneMode/Textures/Stage02/" + key + "_2048.png";
            string normalPath = textureDir + key + "_Normal_2048.png";
            string roughPath = textureDir + key + "_RoughnessPacked_2048.png";
            if (!File.Exists(normalPath) || !File.Exists(roughPath))
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!source.LoadImage(File.ReadAllBytes(basePath))) throw new Exception("PBR source unreadable: " + basePath);
                int width = source.width, height = source.height;
                var basePixels = source.GetPixels32();
                var normalPixels = new Color32[basePixels.Length];
                var roughPixels = new Color32[basePixels.Length];
                float roughBase = key.Contains("Leather") ? .63f : key.Contains("Metal") ? .22f : key.Contains("Paper") ? .76f : .42f;
                byte metal = (byte)(key.Contains("Metal") ? 210 : 0);
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    float left = Brightness(basePixels[y * width + Mathf.Max(0, x - 1)]);
                    float right = Brightness(basePixels[y * width + Mathf.Min(width - 1, x + 1)]);
                    float down = Brightness(basePixels[Mathf.Max(0, y - 1) * width + x]);
                    float up = Brightness(basePixels[Mathf.Min(height - 1, y + 1) * width + x]);
                    Vector3 n = new Vector3((left - right) * 2f, (down - up) * 2f, 1f).normalized;
                    normalPixels[index] = new Color32((byte)((n.x * .5f + .5f) * 255),
                        (byte)((n.y * .5f + .5f) * 255), (byte)((n.z * .5f + .5f) * 255), 255);
                    byte rough = (byte)(Mathf.Clamp01(roughBase + (Brightness(basePixels[index]) - .5f) * .12f) * 255);
                    roughPixels[index] = new Color32(metal, rough, rough, (byte)(255 - rough));
                }
                var normal = new Texture2D(width, height, TextureFormat.RGBA32, false);
                normal.SetPixels32(normalPixels); normal.Apply();
                File.WriteAllBytes(normalPath, normal.EncodeToPNG());
                var roughness = new Texture2D(width, height, TextureFormat.RGBA32, false);
                roughness.SetPixels32(roughPixels); roughness.Apply();
                File.WriteAllBytes(roughPath, roughness.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(source); UnityEngine.Object.DestroyImmediate(normal); UnityEngine.Object.DestroyImmediate(roughness);
                AssetDatabase.ImportAsset(normalPath); AssetDatabase.ImportAsset(roughPath);
                var normalImporter = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                normalImporter.textureType = TextureImporterType.NormalMap; normalImporter.SaveAndReimport();
                var roughImporter = (TextureImporter)AssetImporter.GetAtPath(roughPath);
                roughImporter.sRGBTexture = false; roughImporter.SaveAndReimport();
            }
            var sourceMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/" + key + ".mat");
            if (sourceMat == null) throw new Exception("PBR source material missing: " + key);
            string targetPath = materialDir + key + "_PBR.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
            if (mat == null)
            {
                mat = new Material(sourceMat) { name = key + "_PBR" };
                AssetDatabase.CreateAsset(mat, targetPath);
            }
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            mat.SetFloat("_BumpScale", key.Contains("Leather") ? .35f : .18f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath));
            mat.SetFloat("_Metallic", 1f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            result[key] = mat;
            result[key + "_PBR"] = mat;
        }
        return result;
    }

    static float Brightness(Color32 c) => (c.r * .2126f + c.g * .7152f + c.b * .0722f) / 255f;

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
        Text("Label", go.transform, Vector2.zero, size - new Vector2(12, 4), value, 20, Color.white);
        var collider = go.AddComponent<BoxCollider>(); collider.isTrigger = true; collider.size = new Vector3(size.x, size.y, 2);
        go.AddComponent<HandPressTarget>().button = button;
        return button;
    }

    static InputField NumberField(string name, Transform parent, Vector2 position, string initial, string unit)
    {
        var go = UI(name, parent, position, new Vector2(155, 58), -9);
        var img = go.AddComponent<Image>(); img.material = buttonMat;
        var field = go.AddComponent<InputField>(); field.contentType = InputField.ContentType.IntegerNumber;
        field.targetGraphic = img;
        var value = Text("Value", go.transform, new Vector2(-15, 0), new Vector2(106, 54), initial, 27, Color.white);
        field.textComponent = value; field.text = initial;
        Text("Unit", go.transform, new Vector2(61, 0), new Vector2(32, 52), unit, 19, new Color(.72f, .88f, 1));
        return field;
    }
}

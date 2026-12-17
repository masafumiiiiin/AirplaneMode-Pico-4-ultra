using System;
using System.IO;
using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage10ReferenceUI
{
    const string Source = "Assets/AirplaneMode/Scenes/Stage09_ClearSpatialUI.unity";
    const string Output = "Assets/AirplaneMode/Scenes/Stage10_ReferenceFlightUI.unity";
    const string Materials = "Assets/AirplaneMode/Materials/Stage10/";
    static Font font;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        if (!File.Exists(Source)) throw new Exception("Stage 09 scene missing");
        Directory.CreateDirectory(Materials);
        var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        var search = UnityEngine.Object.FindAnyObjectByType<FlightSearchPanel>();
        var checkIn = UnityEngine.Object.FindAnyObjectByType<CheckInPanel>();
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>();
        if (font == null || search == null || checkIn == null || cabin == null)
            throw new Exception("Stage 09 UI binding missing");
        MakeGripMatte();
        Search(search);
        Seat(checkIn);
        Cabin(cabin);
        EditorSceneManager.SaveScene(scene, Output);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Output, true) };
        AssetDatabase.SaveAssets();
        return Output + " | scrolling routes, large digital globe, L/R seat controls, split focus HUD, matte grips";
    }

    static void MakeGripMatte()
    {
        var grip = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/AirplaneMode/Materials/Stage09/FixedCapsuleGrip.mat");
        if (grip == null) throw new Exception("Panel grip material missing");
        grip.SetColor("_BaseColor", new Color(.18f, .28f, .38f, 1f));
        grip.SetFloat("_Metallic", 0f);
        grip.SetFloat("_Smoothness", .08f);
        EditorUtility.SetDirty(grip);
    }

    static Material Glass(string name, Material source, float aspect, float opacity)
    {
        string path = Materials + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(source) { name = name }; AssetDatabase.CreateAsset(mat, path); }
        mat.SetFloat("_Aspect", aspect);
        mat.SetFloat("_Opacity", opacity);
        mat.SetFloat("_FrostNoise", .008f);
        mat.SetFloat("_FlowStrength", .65f);
        mat.SetFloat("_FlowSpeed", .52f);
        mat.SetFloat("_EdgeWidth", .009f);
        mat.SetColor("_BaseColor", new Color(.045f, .10f, .18f, .97f));
        mat.SetColor("_EdgeColor", new Color(.48f, .83f, 1f, .95f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Search(FlightSearchPanel search)
    {
        var panel = search.root;
        var canvas = (RectTransform)search.transform;
        canvas.sizeDelta = panel.sizeDelta = new Vector2(610, 820);
        canvas.localScale = Vector3.one * .0008f;
        canvas.position = new Vector3(-.32f, 1.08f, .88f);
        panel.GetComponent<UnityEngine.UI.Image>().material = Glass("FlightSearchGlass", panel.GetComponent<UnityEngine.UI.Image>().material, 610f/820f, .95f);
        Move(panel, "Heading", 0, 345, 31);
        Move(panel, "Days", -183, 235);
        Move(panel, "Hours", 0, 235);
        Move(panel, "Minutes", 183, 235);
        for (int i = 0; i < search.quickButtons.Length; i++)
            Move(search.quickButtons[i].transform, -184 + 184 * i, 166);
        Move(search.searchButton.transform, 0, 95);
        Move(search.status.transform, 0, 43);
        Move(search.details.transform, 0, -322);
        search.details.rectTransform.sizeDelta = new Vector2(530, 64);
        search.details.fontSize = 18;
        Move(search.closeButton.transform, 267, 350);

        var scrollRoot = UI("Route list scroll", panel, new Vector2(0, -120), new Vector2(540, 248), -4);
        var viewport = UI("Route list viewport", scrollRoot, Vector2.zero, new Vector2(540, 248), -1);
        var viewportImage = viewport.gameObject.AddComponent<UnityEngine.UI.Image>();
        viewportImage.color = Color.white;
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var content = UI("Scrollable routes", viewport, new Vector2(0, 0), new Vector2(510, 0), -1);
        content.anchorMin = content.anchorMax = new Vector2(.5f, 1f);
        content.pivot = new Vector2(.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(5,5,5,5);
        layout.spacing = 8;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var buttons = new UnityEngine.UI.Button[5];
        var labels = new Text[5];
        for (int i = 0; i < 5; i++)
        {
            var button = i < search.candidateButtons.Length ? search.candidateButtons[i] :
                UnityEngine.Object.Instantiate(search.candidateButtons[0], content);
            button.name = "Route candidate " + i;
            button.transform.SetParent(content, false);
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(500, 60);
            var element = button.gameObject.GetComponent<LayoutElement>();
            if (element == null) element = button.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = 500;
            element.preferredHeight = 60;
            StyleButton(button);
            buttons[i] = button;
            labels[i] = button.GetComponentInChildren<Text>(true);
            labels[i].fontSize = 19;
        }
        search.candidateButtons = buttons;
        search.candidateLabels = labels;
        search.session.config.candidateCount = 5;
        EditorUtility.SetDirty(search.session.config);

        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 32f;
        var track = UI("Scrollbar", panel, new Vector2(284, -120), new Vector2(8, 248), -7);
        track.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.19f, .36f, .5f, .5f);
        var handle = UI("Scrollbar handle", track, Vector2.zero, new Vector2(8, 72), -1);
        handle.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.34f, .83f, 1f, .9f);
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        var oldGlobe = search.globe;
        var globeRoot = new GameObject("Large route globe · digital twin");
        globeRoot.transform.position = new Vector3(.43f, 1.06f, 1.13f);
        var clone = UnityEngine.Object.Instantiate(oldGlobe.spinningEarth.gameObject, globeRoot.transform);
        clone.name = "Large illuminated Earth and route arcs";
        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;
        clone.transform.localScale = Vector3.one * 4.1f;
        // Stage 09 retains the Earth mesh beside the route pivot, rather than below it.
        // Copy that mesh into the new pivot so the large route arcs have a visible globe.
        var earth = Find(oldGlobe.spinningEarth.parent, "NASA_Earth_sphere");
        if (earth == null) throw new Exception("Earth surface mesh missing from globe prototype");
        var earthCopy = UnityEngine.Object.Instantiate(earth.gameObject, clone.transform);
        earthCopy.name = "Digital twin Earth surface";
        earthCopy.transform.localPosition = Vector3.zero;
        earthCopy.transform.localRotation = earth.localRotation;
        earthCopy.transform.localScale = earth.localScale * .74f;
        var display = globeRoot.AddComponent<GlobeRouteDisplay>();
        display.session = search.session;
        display.config = search.session.config;
        display.spinningEarth = clone.transform;
        display.faceSelectedRoute = true;
        display.selectedOnly = true;
        display.routeMaterial = oldGlobe.routeMaterial;
        display.selectedRouteMaterial = oldGlobe.selectedRouteMaterial;
        display.markerMaterial = oldGlobe.markerMaterial;
        var featured = new GameObject("Featured route · front luminous arc", typeof(LineRenderer));
        featured.transform.SetParent(globeRoot.transform, false);
        var featuredLine = featured.GetComponent<LineRenderer>();
        featuredLine.useWorldSpace = false;
        featuredLine.positionCount = 49;
        featuredLine.widthMultiplier = .0045f;
        featuredLine.numCapVertices = 5;
        featuredLine.material = oldGlobe.selectedRouteMaterial;
        for (int i = 0; i < 49; i++)
        {
            float t = i / 48f;
            featuredLine.SetPosition(i, new Vector3(Mathf.Lerp(-.24f,.02f,t),
                .015f + .09f * Mathf.Sin(t * Mathf.PI), -.32f));
        }
        for (int i = 0; i < 2; i++)
        {
            var endpoint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            endpoint.name = i == 0 ? "Departure beacon" : "Arrival beacon";
            endpoint.transform.SetParent(globeRoot.transform,false);
            endpoint.transform.localPosition = new Vector3(i == 0 ? -.24f : .02f,.015f,-.32f);
            endpoint.transform.localScale = Vector3.one * .017f;
            endpoint.GetComponent<Renderer>().sharedMaterial = oldGlobe.markerMaterial;
            UnityEngine.Object.DestroyImmediate(endpoint.GetComponent<Collider>());
        }
        display.airplaneToken = Find(clone.transform, oldGlobe.airplaneToken.name);
        display.airplanePickTarget = Find(clone.transform, oldGlobe.airplanePickTarget.name);
        foreach (var pick in globeRoot.GetComponentsInChildren<RoutePickTarget>(true)) pick.display = display;
        display.panel = search;
        search.globe = display;
        search.largeGlobe = globeRoot;
        globeRoot.SetActive(false);
        foreach (var button in search.quickButtons) StyleButton(button);
        StyleButton(search.searchButton);
        StyleButton(search.closeButton);
    }

    static void Seat(CheckInPanel checkIn)
    {
        var panel = checkIn.root;
        ((RectTransform)checkIn.transform).position = new Vector3(0f,1.11f,1.08f);
        panel.GetComponent<UnityEngine.UI.Image>().material = Glass("SeatGlass", panel.GetComponent<UnityEngine.UI.Image>().material, 650f/700f, .94f);
        var title = panel.Find("Title")?.GetComponent<Text>();
        if (title != null) title.text = "选择座位";
        foreach (var button in checkIn.regionButtons) StyleButton(button);
        foreach (var button in checkIn.sideButtons) StyleButton(button);
        foreach (var button in checkIn.tabButtons) StyleButton(button);
        StyleButton(checkIn.confirmButton);
        for (int i = 0; i < checkIn.nicknameButtons.Length; i++) checkIn.nicknameButtons[i].gameObject.SetActive(false);
        var nicknameLabel = checkIn.seatPage.Find("Nickname label");
        if (nicknameLabel != null) nicknameLabel.gameObject.SetActive(false);
        foreach (var name in new[] { "Region label", "Side label" })
        {
            var label = checkIn.seatPage.Find(name);
            if (label != null) label.gameObject.SetActive(false);
        }
        for (int i = 0; i < 3; i++)
        {
            Move(checkIn.regionButtons[i].transform, -192 + 192 * i, 160);
            checkIn.regionButtons[i].GetComponentInChildren<Text>().text = i == 0 ? "机头" : i == 1 ? "机中" : "机尾";
        }
        Move(checkIn.sideButtons[0].transform, -145, -147);
        Move(checkIn.sideButtons[1].transform, 145, -147);
        checkIn.sideButtons[0].GetComponentInChildren<Text>().text = "L  ·  左侧";
        checkIn.sideButtons[1].GetComponentInChildren<Text>().text = "R  ·  右侧";
        Move(checkIn.seatSummary.transform, 0, -211);
        checkIn.seatSummary.fontSize = 23;

    }

    static void Cabin(CabinExperienceController cabin)
    {
        var canvas = (RectTransform)cabin.hudRoot;
        canvas.sizeDelta = new Vector2(920, 500);
        var panel = canvas.GetChild(0).GetComponent<RectTransform>();
        panel.sizeDelta = new Vector2(920, 500);
        panel.GetComponent<UnityEngine.UI.Image>().material = Glass("CabinFocusGlass", panel.GetComponent<UnityEngine.UI.Image>().material, 920f/500f, .94f);
        Move(panel, "Title", -225, 215, 30);
        Move(cabin.routeText.transform, -225, 170);
        cabin.routeText.rectTransform.sizeDelta = new Vector2(450, 44);
        Move(cabin.timerText.transform, 237, 46);
        cabin.timerText.rectTransform.sizeDelta = new Vector2(360, 90);
        cabin.timerText.fontSize = 43;
        var ring = panel.Find("Shader focus progress arc");
        if (ring != null)
        {
            Move(ring, 237, 46);
            ((RectTransform)ring).sizeDelta = new Vector2(230,230);
        }
        var mapShader = Shader.Find("AirplaneMode/CabinRouteDisplay");
        if (mapShader == null) throw new Exception("Cabin route shader missing");
        var mapMat = AssetDatabase.LoadAssetAtPath<Material>(Materials + "CabinRouteMap.mat");
        if (mapMat == null)
        {
            mapMat = new Material(mapShader) { name = "CabinRouteMap" };
            AssetDatabase.CreateAsset(mapMat, Materials + "CabinRouteMap.mat");
        }
        var map = UI("Glowing route globe", panel, new Vector2(-225, 22), new Vector2(480,225), -4);
        map.gameObject.AddComponent<UnityEngine.UI.Image>().material = mapMat;
        map.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        map.SetSiblingIndex(0);
        cabin.elapsedText = Text("Elapsed flight time", panel, new Vector2(-334,-153), new Vector2(220,43), "", 18);
        cabin.remainingText = Text("Focus completion percentage", panel, new Vector2(-103,-153), new Vector2(220,43), "", 18);
        Move(cabin.mrButton.transform, 156, -119);
        Move(cabin.pauseButton.transform, 156, -182);
        Move(cabin.exitButton.transform, 322, -182);
        foreach (var button in new[] { cabin.mrButton, cabin.pauseButton, cabin.exitButton })
        {
            ((RectTransform)button.transform).sizeDelta = new Vector2(150,52);
            StyleButton(button);
        }
        cabin.mrButton.GetComponentInChildren<Text>().text = "MR 舷窗";
        if (cabin.vrButton != null) cabin.vrButton.gameObject.SetActive(false);
        cabin.pauseLabel.text = "暂停";
        cabin.exitButton.GetComponentInChildren<Text>().text = "返回";
        cabin.statusText.rectTransform.anchoredPosition = new Vector2(-225,-212);
        cabin.statusText.rectTransform.sizeDelta = new Vector2(460,46);
        var service = UnityEngine.Object.FindAnyObjectByType<CabinServiceController>();
        if (service != null && service.promptText != null)
        {
            service.promptText.rectTransform.anchoredPosition = new Vector2(0,-242);
            service.promptText.rectTransform.sizeDelta = new Vector2(800,32);
        }
    }

    static void StyleButton(UnityEngine.UI.Button button)
    {
        if (button == null) return;
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = new Color(.78f,.90f,1f,1f);
        colors.highlightedColor = new Color(.70f,.98f,1f,1f);
        colors.selectedColor = new Color(.44f,.82f,1f,1f);
        colors.pressedColor = new Color(.35f,.72f,.96f,1f);
        colors.disabledColor = new Color(.40f,.49f,.57f,.55f);
        colors.fadeDuration = .15f;
        button.colors = colors;
    }

    static RectTransform UI(string name, Transform parent, Vector2 position, Vector2 size, float depth)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localPosition += Vector3.forward * depth;
        return rect;
    }

    static Text Text(string name, Transform parent, Vector2 position, Vector2 size, string value, int sizePt)
    {
        var t = UI(name,parent,position,size,-7).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = sizePt;
        t.text = value;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(.85f,.95f,1f);
        t.raycastTarget = false;
        return t;
    }

    static void Move(Transform transform, float x, float y)
    {
        ((RectTransform)transform).anchoredPosition = new Vector2(x,y);
    }

    static void Move(RectTransform parent, string child, float x, float y, int size = 0)
    {
        var target = parent.Find(child) as RectTransform;
        if (target == null) throw new Exception("UI child missing: " + child);
        Move(target,x,y);
        if (size > 0 && target.TryGetComponent<Text>(out var text)) text.fontSize = size;
    }

    static Transform Find(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = Find(child, name);
            if (found != null) return found;
        }
        return null;
    }
}

using System;
using System.IO;
using System.Text.RegularExpressions;
using AirplaneMode.Cabin;
using AirplaneMode.Archive;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using AirplaneMode.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Builds an editable digital-twin UI scene while preserving existing business bindings.</summary>
public static class BuildDigitalTwinUI
{
    const string Source = "Assets/AirplaneMode/Scenes/Stage10_ReferenceFlightUI.unity";
    const string Output = "Assets/AirplaneMode/Scenes/Stage11_DigitalTwinUI.unity";
    const string MatDir = "Assets/AirplaneMode/Materials/DigitalTwin/";
    static Shader glass;
    static Font font;
    static Font flightFont;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
        Directory.CreateDirectory(MatDir);
        glass = Shader.Find("AirplaneMode/DigitalTwinGlass");
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        flightFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Flight.otf");
        if (glass == null || font == null || flightFont == null) throw new Exception("Digital twin shader or font missing");

        var search = UnityEngine.Object.FindAnyObjectByType<FlightSearchPanel>();
        var checkIn = UnityEngine.Object.FindAnyObjectByType<CheckInPanel>();
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>();
        if (search == null || checkIn == null || cabin == null) throw new Exception("Stage 10 binding missing");

        CreateSortButtons(search);
        StyleEveryPanel();
        foreach (var routeGlobe in UnityEngine.Object.FindObjectsByType<GlobeRouteDisplay>(FindObjectsInactive.Include))
            routeGlobe.hideRoutePickVisuals = true;
        ArrangeSearch(search);
        CreateSelectedRouteCard(search);
        ArrangeSeat(checkIn);
        ArrangeCabin(cabin);
        EnableDirectPanelGrab();
        BuildPassportAndSuitcase();
        PrepareTicketAndScanner();
        NamePhysicalObjects();
        OrganizeHierarchy(scene);
        EditorSceneManager.SaveScene(scene, Output);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Output, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("DigitalTwinUI: saved " + Output);
        return Output;
    }

    static void StyleEveryPanel()
    {
        int panels = 0, buttons = 0;
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.renderMode != RenderMode.WorldSpace) continue;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.dynamicPixelsPerUnit = 16f;
            var panel = FirstPanel(canvas);
            if (panel != null)
            {
                var rect = (RectTransform)panel.transform;
                var size = rect.rect.size;
                panel.material = Glass("Panel_" + panels, size.x / Mathf.Max(size.y, 1), .77f, .12f, .008f, 0f);
                panel.color = Color.white;
                panel.raycastTarget = false;
                panels++;
            }
            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                var image = button.GetComponent<Image>();
                if (image == null) continue;
                var rect = (RectTransform)button.transform;
                float aspect = rect.rect.width / Mathf.Max(rect.rect.height, 1);
                string shape = ButtonShape(aspect);
                image.material = Glass("ButtonSecondary_" + shape, aspect, .88f, .17f, .018f, 0f);
                DisablePanelEffects(image.material);
                image.color = Color.white;
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(.91f, .97f, 1f);
                colors.selectedColor = new Color(.78f, .94f, 1f);
                colors.pressedColor = new Color(.60f, .84f, 1f);
                colors.disabledColor = new Color(.38f, .48f, .58f, .55f);
                colors.fadeDuration = .14f;
                button.colors = colors;
                var halo = new GameObject("Selected / hover edge glow", typeof(RectTransform), typeof(Image));
                halo.transform.SetParent(button.transform, false);
                halo.transform.SetAsFirstSibling();
                var hr = (RectTransform)halo.transform;
                hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one;
                hr.offsetMin = new Vector2(-3, -3); hr.offsetMax = new Vector2(3, 3);
                var hi = halo.GetComponent<Image>();
                hi.material = Glass("ButtonHalo_" + shape, aspect, .02f, .14f, .035f, 1f);
                DisablePanelEffects(hi.material);
                hi.color = new Color(.2f,.64f,1f,.12f);
                hi.raycastTarget = false;
                var state = button.gameObject.AddComponent<DigitalTwinButtonState>();
                state.SetHalo(hi);
                foreach (var label in button.GetComponentsInChildren<Text>(true))
                {
                    label.color = new Color(.86f,.96f,1f);
                    label.raycastTarget = false;
                }
                buttons++;
            }
        }
        Debug.Log($"DigitalTwinUI: styled {panels} panels and {buttons} buttons");
    }

    static string ButtonShape(float aspect) => aspect > 4f ? "Pill" : aspect > 1.45f ? "Wide" : "Square";

    static Image FirstPanel(Canvas canvas)
    {
        foreach (Transform child in canvas.transform)
            if (child.TryGetComponent<Image>(out var image) && child.TryGetComponent<RectTransform>(out var rect)
                && rect.rect.width > 100 && rect.rect.height > 100) return image;
        return null;
    }

    static Material Glass(string name, float aspect, float opacity, float radius, float border, float selected)
    {
        string path = MatDir + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material; // Preserve Inspector tuning when the scene is rebuilt.
        material = new Material(glass) { name = name };
        AssetDatabase.CreateAsset(material, path);
        material.SetFloat("_Aspect", Mathf.Max(.15f, aspect));
        material.SetFloat("_Radius", radius);
        material.SetFloat("_Border", border);
        material.SetColor("_FlowColor", new Color(.25f,.85f,1f,1f));
        material.SetFloat("_FlowBrightness", 3f);
        material.SetFloat("_FlowSpeed", .8f);
        material.SetFloat("_FlowWidth", .12f);
        material.SetColor("_BlinkColor", new Color(.22f,.8f,1f,1f));
        material.SetFloat("_BlinkBrightness", 1.4f);
        material.SetFloat("_BlinkSpeed", .7f);
        material.SetColor("_RadialColor", new Color(.08f,.24f,.43f,.7f));
        material.SetFloat("_RadialBrightness", 1f);
        material.SetVector("_RadialCenter", new Vector4(.5f,.5f,0,0));
        material.SetFloat("_RadialSpreadX", .55f);
        material.SetFloat("_RadialSpreadY", .65f);
        material.SetFloat("_BorderOpacity", .68f);
        material.SetFloat("_Selected", selected);
        material.SetColor("_Body", new Color(.025f,.075f,.14f,opacity));
        material.SetColor("_Edge", new Color(.40f,.77f,1f,.92f));
        material.SetColor("_Glow", new Color(.10f,.58f,1f,1f));
        EditorUtility.SetDirty(material);
        return material;
    }

    static void DisablePanelEffects(Material material)
    {
        material.SetFloat("_FlowBrightness",0f);
        material.SetFloat("_BlinkBrightness",0f);
        material.SetFloat("_RadialBrightness",0f);
        EditorUtility.SetDirty(material);
    }

    static void CreateSortButtons(FlightSearchPanel search)
    {
        search.durationSortButton = MakeSortButton(search, "Sort by duration", "时长 ↕");
        search.distanceSortButton = MakeSortButton(search, "Sort by distance", "航程 ↕");
    }

    static Button MakeSortButton(FlightSearchPanel search, string name, string title)
    {
        var button = UnityEngine.Object.Instantiate(search.quickButtons[0], search.root);
        button.name = name;
        ((RectTransform)button.transform).sizeDelta = new Vector2(160, 46);
        var text = button.GetComponentInChildren<Text>();
        if (text != null) { text.text = title; text.fontSize = 19; }
        return button;
    }

    static void ArrangeSearch(FlightSearchPanel search)
    {
        var panel = search.root;
        var canvas = (RectTransform)search.transform;
        canvas.sizeDelta = panel.sizeDelta = new Vector2(700, 520);
        canvas.position = new Vector3(-.36f, 1.23f, .96f);
        panel.GetComponent<Image>().material = Glass("SearchWide520", 700f/520, .79f, .1f, .008f, 0f);
        search.session.config.candidateCount = 3;
        EditorUtility.SetDirty(search.session.config);
        Move(panel.Find("Heading"), 0, 225);
        Move(search.daysField.transform, -170, 158);
        Move(search.hoursField.transform, 0, 158);
        Move(search.minutesField.transform, 170, 158);
        for (int i = 0; i < search.quickButtons.Length; i++) Move(search.quickButtons[i].transform, -185 + 185*i, 104);
        Move(search.searchButton.transform, -216, 53);
        ((RectTransform)search.searchButton.transform).sizeDelta = new Vector2(230, 46);
        Move(search.durationSortButton.transform, 52, 53);
        Move(search.distanceSortButton.transform, 233, 53);
        search.details.gameObject.SetActive(false);
        search.detailsView = null;
        Move(search.closeButton.transform, 314, 224);
        search.candidateViews = new FlightInfoView[search.candidateButtons.Length];
        for (int i = 0; i < search.candidateButtons.Length; i++)
        {
            var button = search.candidateButtons[i];
            var label = search.candidateLabels[i];
            var lr = label.rectTransform;
            lr.sizeDelta = new Vector2(506, 87);
            lr.anchoredPosition = new Vector2(28, 0);
            label.fontSize = 20;
            label.alignment = TextAnchor.MiddleLeft;
            label.gameObject.SetActive(false);
            var element = button.GetComponent<LayoutElement>();
            if (element != null) element.preferredHeight = 80;
            ((RectTransform)button.transform).sizeDelta = new Vector2(580, 80);
            var badge = new GameObject("Airline motif", typeof(RectTransform), typeof(Image));
            badge.transform.SetParent(button.transform, false);
            var badgeRect = (RectTransform)badge.transform;
            badgeRect.sizeDelta = new Vector2(54, 43);
            badgeRect.anchoredPosition = new Vector2(-213, 0);
            var badgeImage = badge.GetComponent<Image>();
            badgeImage.material = Glass("AirlineBadge", 54f/43, .93f, .2f, .018f, 0f);
            DisablePanelEffects(badgeImage.material);
            badgeImage.raycastTarget = false;
            var icon = new GameObject("Aircraft icon", typeof(RectTransform), typeof(Text));
            icon.transform.SetParent(badge.transform, false);
            ((RectTransform)icon.transform).sizeDelta = badgeRect.sizeDelta;
            var iconText = icon.GetComponent<Text>();
            iconText.font = font; iconText.text = "✈"; iconText.fontSize = 26;
            iconText.alignment = TextAnchor.MiddleCenter;
            iconText.color = new Color(.78f,.92f,1f); iconText.raycastTarget = false;
            search.candidateViews[i] = MakeFlightInfoView(button.transform, "Flight info · editable fields", false);
        }
        var scroll = panel.Find("Route list scroll") as RectTransform;
        var viewport = scroll?.Find("Route list viewport") as RectTransform;
        if (scroll == null || viewport == null) throw new Exception("Route scroll missing");
        scroll.sizeDelta = new Vector2(620, 260);
        viewport.sizeDelta = scroll.sizeDelta;
        Move(scroll, 0, -95);
        var track = panel.Find("Scrollbar") as RectTransform;
        if (track != null) { track.sizeDelta = new Vector2(8, 260); Move(track, 325, -95); }
        search.status.gameObject.SetActive(false);
        var oldArc = search.largeGlobe.transform.Find("Featured route · front luminous arc");
        if (oldArc != null) UnityEngine.Object.DestroyImmediate(oldArc.gameObject);
        foreach (Transform child in search.largeGlobe.transform)
            if (child.name == "Departure beacon" || child.name == "Arrival beacon") UnityEngine.Object.DestroyImmediate(child.gameObject);
        search.largeGlobe.transform.position = new Vector3(.43f, 1.32f, 1.15f);
        var globe = search.globe;
        globe.selectedOnly = true;
        globe.hideRoutePickVisuals = true;
        globe.routeSurfaceRadiusMetres = globe.config.globeRadiusMetres - .002f;
        globe.faceSelectedRoute = true; // Face each newly selected route; free spin remains available afterwards.
        var routeShader = Shader.Find("AirplaneMode/DigitalTwinRoute");
        if (routeShader == null) throw new Exception("Digital twin route shader missing");
        var routeMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "RoutePulse.mat");
        if (routeMat == null) { routeMat = new Material(routeShader); AssetDatabase.CreateAsset(routeMat, MatDir + "RoutePulse.mat"); }
        routeMat.SetColor("_BaseColor", new Color(.12f,.72f,1f,.88f));
        routeMat.SetColor("_PulseColor", new Color(1f,.71f,.3f,1f));
        globe.selectedRouteMaterial = routeMat;
        EditorUtility.SetDirty(routeMat);
        var aircraftAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AirplaneMode/Models/Stage02/Airplane_Prototype.fbx");
        if (aircraftAsset == null) throw new Exception("Animated aircraft model missing");
        var token = globe.airplaneToken;
        token.localScale = Vector3.one;
        var capsuleRenderer = token.GetComponent<Renderer>();
        if (capsuleRenderer != null) capsuleRenderer.enabled = false;
        var miniature = (GameObject)PrefabUtility.InstantiatePrefab(aircraftAsset, token);
        miniature.name = "Animated miniature aircraft · replaceable model";
        miniature.transform.localPosition = Vector3.zero;
        // This FBX points its nose along +Z. The token's +Z is the route tangent.
        miniature.transform.localRotation = Quaternion.identity;
        miniature.transform.localScale = Vector3.one;
        foreach (var part in miniature.GetComponentsInChildren<MeshRenderer>(true))
            if (part.name == "Display_plinth" || part.name == "Chrome_support")
                part.gameObject.SetActive(false);
        // Renderer.bounds collapses to zero while the search globe is inactive in the
        // Editor scene. Measure mesh corners in token-local space instead.
        Bounds miniatureBounds = default;
        bool hasMiniatureMesh = false;
        foreach (var filter in miniature.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.gameObject.activeSelf || filter.sharedMesh == null) continue;
            var meshBounds = filter.sharedMesh.bounds;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var localCorner = meshBounds.center + Vector3.Scale(meshBounds.extents,new Vector3(x,y,z));
                var tokenCorner = token.InverseTransformPoint(filter.transform.TransformPoint(localCorner));
                if (!hasMiniatureMesh) { miniatureBounds = new Bounds(tokenCorner,Vector3.zero); hasMiniatureMesh = true; }
                else miniatureBounds.Encapsulate(tokenCorner);
            }
        }
        float scale = .009f / Mathf.Max(.0001f, miniatureBounds.size.magnitude);
        miniature.transform.localScale = Vector3.one * scale;
        miniature.transform.localPosition = -miniatureBounds.center * scale;
        foreach (var miniCollider in miniature.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(miniCollider);
        globe.config.routeArcHeightMetres = .012f;
        globe.config.routeWidthMetres = .0018f;
        EditorUtility.SetDirty(globe.config);
        foreach (var pick in search.largeGlobe.GetComponentsInChildren<RoutePickTarget>(true))
            if (pick.GetComponent<Renderer>() != null) pick.GetComponent<Renderer>().enabled = false;
        var legacyArrival = Find(search.largeGlobe.transform, "Arrival beacon");
        if (legacyArrival != null) UnityEngine.Object.DestroyImmediate(legacyArrival.gameObject);
        var earth = Find(search.largeGlobe.transform, "Digital twin Earth surface");
        if (earth == null) throw new Exception("Large Earth surface missing");
        var renderer = earth.GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            // The earlier generated sphere had collapsed UV islands, which painted the whole
            // large globe from a narrow cyan strip of the equirectangular map.
            var standardSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            earth.GetComponent<MeshFilter>().sharedMesh = standardSphere.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(standardSphere);
            earth.localScale = Vector3.one * (globe.config.globeRadiusMetres - .002f) * 2f;
            // Routes are expressed in the spinning globe's geographic axes. The old
            // decorative mesh carried an extra 270/335 degree rotation; remove it so
            // the map, airport markers and great-circle routes share those axes.
            earth.localRotation = Quaternion.identity;
            var surfaceShader = Shader.Find("AirplaneMode/DigitalTwinEarth");
            var earthTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/AirplaneMode/Textures/Stage02/NASA_BlueMarble_2048.png");
            if (surfaceShader == null || earthTexture == null) throw new Exception("Holographic Earth shader or texture missing");
            var originalEarth = UnityEngine.Object.Instantiate(earth.gameObject, earth.parent);
            originalEarth.name = "Original Earth texture base";
            originalEarth.transform.localPosition = earth.localPosition;
            originalEarth.transform.localRotation = earth.localRotation;
            originalEarth.transform.localScale = earth.localScale * .994f;
            originalEarth.transform.SetSiblingIndex(earth.GetSiblingIndex());
            var baseMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "EarthTextureBase.mat");
            if (baseMaterial == null)
            {
                var baseShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (baseShader == null) throw new Exception("Original Earth texture shader missing");
                baseMaterial = new Material(baseShader);
                AssetDatabase.CreateAsset(baseMaterial, MatDir + "EarthTextureBase.mat");
            }
            // URP's own texture sampler preserves the full Blue Marble image. Its Base Color
            // alpha is the editable opacity control for the original Earth layer.
            bool migrateEarthBase = baseMaterial.shader.name != "Universal Render Pipeline/Unlit";
            if (migrateEarthBase) baseMaterial.shader = Shader.Find("Universal Render Pipeline/Unlit");
            baseMaterial.SetTexture("_BaseMap", earthTexture);
            baseMaterial.SetTextureOffset("_BaseMap", new Vector2(.25f,0));
            if (migrateEarthBase) baseMaterial.SetColor("_BaseColor", new Color(.82f,.91f,1f,.78f));
            baseMaterial.SetFloat("_Surface",1f);
            baseMaterial.SetFloat("_Blend",0f);
            baseMaterial.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            baseMaterial.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            baseMaterial.SetInt("_ZWrite",0);
            baseMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            baseMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(baseMaterial);
            foreach (var baseRenderer in originalEarth.GetComponentsInChildren<Renderer>(true)) baseRenderer.sharedMaterial = baseMaterial;
            foreach (var baseCollider in originalEarth.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(baseCollider);
            var surfaceMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "HolographicEarth.mat");
            if (surfaceMat == null)
            {
                surfaceMat = new Material(surfaceShader);
                AssetDatabase.CreateAsset(surfaceMat, MatDir + "HolographicEarth.mat");
                surfaceMat.SetFloat("_SeaBrightness", .4f);
                surfaceMat.SetFloat("_LandBrightness", .8f);
                surfaceMat.SetFloat("_OutlineIntensity", 1.35f);
                surfaceMat.SetFloat("_RimIntensity", .5f);
                surfaceMat.SetFloat("_GridIntensity", .08f);
                surfaceMat.SetFloat("_ScanSpeed", .3f);
                surfaceMat.SetFloat("_Opacity", .42f);
            }
            surfaceMat.SetTexture("_EarthTex", earthTexture);
            if (surfaceMat.GetFloat("_Opacity") > .98f &&
                Mathf.Abs(surfaceMat.GetFloat("_SeaBrightness") - 1f) < .001f)
                surfaceMat.SetFloat("_Opacity", .42f); // One-time migration from the previous opaque material.
            foreach (var surfaceRenderer in earth.GetComponentsInChildren<Renderer>(true)) surfaceRenderer.sharedMaterial = surfaceMat;
            EditorUtility.SetDirty(surfaceMat);
        }
        var sphere = globe.spinningEarth.gameObject.GetComponent<SphereCollider>();
        if (sphere == null) sphere = globe.spinningEarth.gameObject.AddComponent<SphereCollider>();
        sphere.radius = globe.config.globeRadiusMetres * 1.04f;
        var spin = globe.spinningEarth.gameObject.GetComponent<GlobeSpinInput>();
        if (spin == null) spin = globe.spinningEarth.gameObject.AddComponent<GlobeSpinInput>();
        spin.display = globe; spin.touchSphere = sphere;
    }

    static void CreateSelectedRouteCard(FlightSearchPanel search)
    {
        var canvasGo = new GameObject("Selected flight · below Earth", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 16f;
        var canvasRect = (RectTransform)canvasGo.transform;
        canvasRect.sizeDelta = new Vector2(690,150);
        canvasRect.localScale = Vector3.one * .001f;
        canvasRect.position = new Vector3(.43f,1.12f,.88f);
        var panelGo = new GameObject("Selected flight card",typeof(RectTransform),typeof(Image));
        panelGo.transform.SetParent(canvasGo.transform,false);
        var panelRect = (RectTransform)panelGo.transform;
        panelRect.sizeDelta = canvasRect.sizeDelta;
        var panelImage = panelGo.GetComponent<Image>();
        panelImage.material = Glass("SelectedFlightBelowEarth690",690f/150,.84f,.09f,.01f,0f);
        panelImage.raycastTarget = false;
        var infoGo = new GameObject("Selected flight · seven editable values",typeof(RectTransform),typeof(FlightInfoView));
        infoGo.transform.SetParent(panelGo.transform,false);
        var infoRect = (RectTransform)infoGo.transform;
        infoRect.sizeDelta = new Vector2(500,140);
        infoRect.anchoredPosition = new Vector2(-78,0);
        var view = infoGo.GetComponent<FlightInfoView>();
        view.fullAirportNames = true;
        view.origin = FlightField(infoGo.transform,"Origin · full airport + IATA",-130,45,230,27,13);
        view.destination = FlightField(infoGo.transform,"Destination · full airport + IATA",100,45,230,27,13);
        view.departureTime = FlightField(infoGo.transform,"Departure date and time",-130,8,160,25,16);
        view.arrivalTime = FlightField(infoGo.transform,"Arrival date and time",100,8,160,25,16);
        view.duration = FlightField(infoGo.transform,"Flight duration",-155,-29,90,24,15);
        view.distance = FlightField(infoGo.transform,"Distance",-35,-29,100,24,15);
        view.airline = FlightField(infoGo.transform,"Airline",105,-29,160,24,15);
        var buttonGo = new GameObject("Enter seat selection",typeof(RectTransform),typeof(Image),typeof(Button));
        buttonGo.transform.SetParent(panelGo.transform,false);
        var buttonRect = (RectTransform)buttonGo.transform;
        buttonRect.sizeDelta = new Vector2(143,62);
        buttonRect.anchoredPosition = new Vector2(260,0);
        var buttonImage = buttonGo.GetComponent<Image>();
        var buttonMaterial = Glass("SelectedFlightSeatCTA",143f/62,.94f,.21f,.019f,.24f);
        buttonMaterial.SetColor("_Edge",new Color(1f,.67f,.27f,.96f));
        DisablePanelEffects(buttonMaterial);
        buttonImage.material = buttonMaterial;
        var label = FlightField(buttonGo.transform,"Seat CTA label",0,0,143,62,24);
        label.text = "选择座位  ›";
        label.color = new Color(1f,.86f,.6f);
        var collider = buttonGo.AddComponent<BoxCollider>();
        collider.size = new Vector3(143,62,10);
        var press = buttonGo.AddComponent<HandPressTarget>();
        press.button = buttonGo.GetComponent<Button>();
        search.selectedRoutePanel = canvasGo;
        search.selectedRouteView = view;
        search.enterSeatButton = buttonGo.GetComponent<Button>();
    }

    static FlightInfoView MakeFlightInfoView(Transform parent, string title, bool fullNames)
    {
        var root = new GameObject(title, typeof(RectTransform), typeof(FlightInfoView));
        root.transform.SetParent(parent, false);
        var rect = (RectTransform)root.transform;
        rect.sizeDelta = fullNames ? new Vector2(620,75) : new Vector2(580,88);
        var view = root.GetComponent<FlightInfoView>();
        view.fullAirportNames = fullNames;
        if (fullNames)
        {
            view.origin = FlightField(root.transform,"Origin · full airport + IATA",-195,20,225,25,14);
            view.destination = FlightField(root.transform,"Destination · full airport + IATA",90,20,225,25,14);
            view.departureTime = FlightField(root.transform,"Departure · UTC",-220,-13,175,23,17);
            view.arrivalTime = FlightField(root.transform,"Arrival · UTC",-17,-13,175,23,17);
            view.duration = FlightField(root.transform,"Flight duration",190,-13,88,23,17);
            view.distance = FlightField(root.transform,"Route distance",222,-37,100,23,16);
            view.airline = FlightField(root.transform,"Airline",-185,-37,210,23,16);
        }
        else
        {
            view.origin = FlightField(root.transform,"Origin · city + IATA",-95,24,148,25,17);
            view.destination = FlightField(root.transform,"Destination · city + IATA",78,24,148,25,17);
            view.departureTime = FlightField(root.transform,"Departure · UTC",-94,-4,160,22,16);
            view.arrivalTime = FlightField(root.transform,"Arrival · UTC",80,-4,160,22,16);
            view.duration = FlightField(root.transform,"Flight duration",230,24,88,24,18);
            view.distance = FlightField(root.transform,"Route distance",230,-6,94,22,16);
            view.airline = FlightField(root.transform,"Airline",0,-32,290,22,17);
        }
        return view;
    }

    static Text FlightField(Transform parent, string name, float x, float y, float width, float height, int size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(width,height);
        rect.anchoredPosition = new Vector2(x,y);
        var text = go.GetComponent<Text>();
        text.font = flightFont; text.fontSize = size;
        text.resizeTextForBestFit = false;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = new Color(.87f,.95f,1f);
        text.raycastTarget = false;
        return text;
    }

    static void ArrangeSeat(CheckInPanel checkIn)
    {
        var panel = checkIn.root;
        var canvas = (RectTransform)checkIn.transform;
        canvas.sizeDelta = panel.sizeDelta = new Vector2(760, 510);
        canvas.position = new Vector3(0, 1.23f, 1.1f);
        panel.GetComponent<Image>().material = Glass("SeatWide", 760f/510, .79f, .11f, .008f, 0f);
        for (int i = 0; i < checkIn.regionButtons.Length; i++)
        {
            var b = checkIn.regionButtons[i];
            Move(b.transform, -225 + i*225, 145);
            var rect = (RectTransform)b.transform; rect.sizeDelta = new Vector2(205, 48);
            b.GetComponent<Image>().material = Glass("SeatRegionShared", 205f/48, .89f, .17f, .018f, 0f);
            DisablePanelEffects(b.GetComponent<Image>().material);
        }
        Move(checkIn.sideButtons[0].transform, -262, -148);
        Move(checkIn.sideButtons[1].transform, -100, -148);
        foreach (var button in checkIn.sideButtons)
        {
            ((RectTransform)button.transform).sizeDelta = new Vector2(145,50);
            button.GetComponentInChildren<Text>().text = button == checkIn.sideButtons[0] ? "L  左侧" : "R  右侧";
        }
        Move(checkIn.seatSummary.transform, 90, -148);
        Move(checkIn.confirmButton.transform, 255, -196);
        var title = panel.Find("Title") as RectTransform;
        if (title != null) title.gameObject.SetActive(false);
        var proceed = new GameObject("Confirm seat", typeof(RectTransform), typeof(Image), typeof(Button));
        proceed.transform.SetParent(checkIn.seatPage, false);
        var pr = (RectTransform)proceed.transform;
        pr.sizeDelta = new Vector2(205, 51);
        pr.anchoredPosition = new Vector2(249, -146);
        var proceedImage = proceed.GetComponent<Image>();
        proceedImage.material = Glass("SeatProceedGold", 205f/51, .90f, .18f, .019f, .3f);
        DisablePanelEffects(proceedImage.material);
        proceedImage.raycastTarget = true;
        var proceedButton = proceed.GetComponent<Button>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(proceedButton.onClick, checkIn.AdvanceFromSeat);
        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelGo.transform.SetParent(proceed.transform, false);
        ((RectTransform)labelGo.transform).sizeDelta = pr.sizeDelta;
        var proceedLabel = labelGo.GetComponent<Text>();
        proceedLabel.font = font; proceedLabel.text = "确认座位   ›"; proceedLabel.fontSize = 23;
        proceedLabel.alignment = TextAnchor.MiddleCenter;
        proceedLabel.color = new Color(1f,.83f,.53f); proceedLabel.raycastTarget = false;
    }

    static void ArrangeCabin(CabinExperienceController cabin)
    {
        var canvas = (RectTransform)cabin.hudRoot;
        canvas.sizeDelta = new Vector2(960, 450);
        var panel = canvas.GetChild(0).GetComponent<RectTransform>();
        panel.sizeDelta = canvas.sizeDelta;
        panel.GetComponent<Image>().material = Glass("CabinWide", 960f/450, .78f, .08f, .008f, 0f);
        var oldMap = panel.Find("Glowing route globe");
        if (oldMap != null) oldMap.gameObject.SetActive(false);
        var title = panel.Find("Title");
        if (title != null) title.gameObject.SetActive(false);
        var mapPanel = HudPanel(panel,"Route map · cropped Blue Marble",new Vector2(-216,53),new Vector2(510,245));
        mapPanel.gameObject.AddComponent<RectMask2D>();
        var mapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AirplaneMode/Textures/Stage02/NASA_BlueMarble_2048.png");
        if (mapTexture == null) throw new Exception("Blue Marble texture missing for cabin map");
        var mapImageGo = new GameObject("2D Earth map · route crop",typeof(RectTransform),typeof(RawImage));
        mapImageGo.transform.SetParent(mapPanel,false);
        var mapRect = (RectTransform)mapImageGo.transform;
        mapRect.sizeDelta = new Vector2(492,223);
        var mapImage = mapImageGo.GetComponent<RawImage>();
        mapImage.texture = mapTexture;
        var roundedMap = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "RoundedRouteMap.mat");
        if (roundedMap == null)
        {
            roundedMap = new Material(Shader.Find("AirplaneMode/RoundedRouteMap"));
            AssetDatabase.CreateAsset(roundedMap, MatDir + "RoundedRouteMap.mat");
        }
        roundedMap.SetFloat("_Radius", .08f);
        roundedMap.SetFloat("_Aspect", 492f/223f);
        mapImage.material = roundedMap;
        mapImage.color = new Color(.35f,.66f,1f,.83f);
        mapImage.raycastTarget = false;
        var routeLayerGo = new GameObject("2D route and aircraft",typeof(RectTransform),typeof(CabinRouteMapOverlay));
        routeLayerGo.transform.SetParent(mapPanel,false);
        var routeLayer = (RectTransform)routeLayerGo.transform;
        routeLayer.sizeDelta = mapRect.sizeDelta;
        var routeMap = routeLayerGo.GetComponent<CabinRouteMapOverlay>();
        routeMap.cabin = cabin;
        routeMap.earth = mapImage;
        routeMap.routeLayer = routeLayer;
        routeMap.routeSegments = new Image[40];
        for (int i=0;i<routeMap.routeSegments.Length;i++)
        {
            var segment = new GameObject("Route segment "+i,typeof(RectTransform),typeof(Image));
            segment.transform.SetParent(routeLayer,false);
            var image = segment.GetComponent<Image>();
            image.color = new Color(.40f,.94f,1f,.92f);
            image.raycastTarget = false;
            routeMap.routeSegments[i] = image;
        }
        routeMap.originDot = HudDot(routeLayer,"Departure beacon");
        routeMap.destinationDot = HudDot(routeLayer,"Arrival beacon");
        routeMap.originCode = FlightField(routeLayer,"Departure airport",0,0,74,25,16);
        routeMap.destinationCode = FlightField(routeLayer,"Arrival airport",0,0,74,25,16);
        routeMap.aircraft = FlightField(routeLayer,"Aircraft · current flight time",0,0,38,32,28).rectTransform;
        routeMap.aircraft.GetComponent<Text>().text = "✈";
        routeMap.aircraft.GetComponent<Text>().color = new Color(1f,.87f,.55f);
        cabin.routeText.transform.SetParent(mapPanel,false);
        Move(cabin.routeText.transform,0,101);
        cabin.routeText.rectTransform.sizeDelta = new Vector2(390,30);
        cabin.routeText.fontSize = 20;
        cabin.routeText.transform.SetAsLastSibling();
        ApplyFocusRouteHeader.ApplyToCabin(cabin);

        var metrics = HudPanel(panel,"Flight metrics · three fields",new Vector2(-216,-151),new Vector2(510,76));
        cabin.elapsedText.transform.SetParent(metrics,false);
        cabin.remainingText.transform.SetParent(metrics,false);
        Move(cabin.elapsedText.transform,-169,-5);
        Move(cabin.remainingText.transform,0,-5);
        cabin.elapsedText.rectTransform.sizeDelta = cabin.remainingText.rectTransform.sizeDelta = new Vector2(152,38);
        cabin.elapsedText.fontSize = cabin.remainingText.fontSize = 21;
        cabin.distanceText = FlightField(metrics,"Distance already flown",169,-5,150,38,21);
        FlightField(metrics,"Elapsed icon",-169,23,40,25,23).text = "◷";
        FlightField(metrics,"Focus completion icon",0,23,40,25,23).text = "%";
        FlightField(metrics,"Distance icon",169,23,40,25,23).text = "✈";
        HudDivider(metrics,-84);
        HudDivider(metrics,84);

        Move(cabin.timerText.transform,235,49);
        cabin.timerText.rectTransform.sizeDelta = new Vector2(280,80);
        cabin.timerText.fontSize = 44;
        var ring = panel.Find("Shader focus progress arc");
        if (ring != null)
        {
            Move(ring,235,49);
            ((RectTransform)ring).sizeDelta = new Vector2(226,226);
            var ringImage = ring.GetComponent<Image>();
            if (ringImage != null && ringImage.material != null)
                ApplyFocusRingMaterial.Bind(cabin);
        }
        Move(cabin.pauseButton.transform,235,-25);
        ((RectTransform)cabin.pauseButton.transform).sizeDelta = new Vector2(56,56);
        cabin.pauseButton.GetComponent<Image>().material = Glass("FocusPauseRound",1f,.9f,.5f,.014f,0f);
        DisablePanelEffects(cabin.pauseButton.GetComponent<Image>().material);
        cabin.pauseLabel.text = "Ⅱ";
        Move(cabin.mrButton.transform,235,186);
        ((RectTransform)cabin.mrButton.transform).sizeDelta = new Vector2(105,36);
        if (cabin.vrButton != null) cabin.vrButton.gameObject.SetActive(false);
        cabin.exitButton.gameObject.SetActive(false);
        cabin.mealButton = HudIconButton(panel,"Meal schedule",new Vector2(155,-133),"☕");
        cabin.musicButton = HudIconButton(panel,"Focus music",new Vector2(249,-133),"♫");
        cabin.nextMealText = FlightField(panel,"Next meal remaining",155,-187,235,32,16);
        cabin.nextMealText.text = "0 s";
        cabin.songPlayingState = FlightField(cabin.musicButton.transform,"SongPlayingState",0,-54,100,32,16);
        cabin.songPlayingState.text = "None";
        cabin.songPlayingState.raycastTarget = false;
        cabin.musicEnabled = false;
        cabin.service = UnityEngine.Object.FindAnyObjectByType<CabinServiceController>();
        if (cabin.musicSource == null) cabin.musicSource = cabin.gameObject.AddComponent<AudioSource>();
        cabin.statusText.gameObject.SetActive(false);
        if (cabin.service != null && cabin.service.promptText != null)
            cabin.service.promptText.gameObject.SetActive(false);
    }

    static RectTransform HudPanel(Transform parent,string name,Vector2 position,Vector2 size)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.material = Glass(name.Replace(' ','_'),size.x/size.y,.72f,.12f,.010f,0);
        image.raycastTarget = false;
        return rect;
    }

    static Image HudDot(Transform parent,string name)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(10,10);
        var image = go.GetComponent<Image>();
        image.color = new Color(1f,.72f,.38f);
        image.raycastTarget = false;
        return image;
    }

    static void HudDivider(Transform parent,float x)
    {
        var go = new GameObject("Vertical divider",typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(2,57);
        rect.anchoredPosition = new Vector2(x,0);
        go.GetComponent<Image>().color = new Color(.48f,.72f,.9f,.46f);
    }

    static Button HudIconButton(Transform parent,string name,Vector2 position,string icon)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));
        go.transform.SetParent(parent,false);
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(68,57);
        rect.anchoredPosition = position;
        var image = go.GetComponent<Image>();
        image.material = Glass("CabinActionIcons",68f/57,.86f,.3f,.018f,0);
        DisablePanelEffects(image.material);
        FlightField(go.transform,"Icon",0,0,60,51,30).text = icon;
        var collider = go.AddComponent<BoxCollider>();
        collider.size = new Vector3(68,57,10);
        var press = go.AddComponent<HandPressTarget>();
        press.button = go.GetComponent<Button>();
        return go.GetComponent<Button>();
    }

    static void EnableDirectPanelGrab()
    {
        foreach (var grip in UnityEngine.Object.FindObjectsByType<SpatialGrabTarget>(FindObjectsInactive.Include))
        {
            if (!grip.name.StartsWith("Grip · ")) continue;
            UnityEngine.Object.DestroyImmediate(grip.gameObject);
        }
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (canvas.renderMode != RenderMode.WorldSpace) continue;
            var panel = FirstPanel(canvas);
            if (panel == null) continue;
            var rect = (RectTransform)panel.transform;
            var collider = panel.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = new Vector3(rect.rect.width,rect.rect.height,8f);
            var body = panel.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true; body.useGravity = false;
            var xr = panel.gameObject.AddComponent<XRGrabInteractable>();
            xr.trackPosition = true; xr.trackRotation = true;
            var drag = panel.gameObject.AddComponent<SpatialGrabTarget>();
            drag.target = panel.transform;
        }
    }

    static void BuildPassportAndSuitcase()
    {
        SpatialMenuItem passport=null,collection=null;
        foreach(var item in UnityEngine.Object.FindObjectsByType<SpatialMenuItem>(FindObjectsInactive.Include))
        {
            if(item.kind==HomeObjectKind.Passport)passport=item;
            if(item.kind==HomeObjectKind.Collection)collection=item;
        }
        if(passport==null||collection==null)throw new Exception("Passport or suitcase scene binding missing");
        passport.modelRoot.localRotation=Quaternion.Euler(0,186,0);
        ReplaceSuitcaseVisual(collection);
        var flip=passport.GetComponentInChildren<PassportFlip>(true);
        var book=passport.GetComponentInChildren<PassportPageBook>(true);
        var archive=UnityEngine.Object.FindAnyObjectByType<FlightArchiveController>();
        var home=UnityEngine.Object.FindAnyObjectByType<SpatialHomeCard>();
        var canvasGo=new GameObject("Passport · interactive paper pages",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(passport.modelRoot,false);
        canvasGo.transform.localPosition=new Vector3(.08f,.043f,0);
        canvasGo.transform.localRotation=Quaternion.Euler(-90,180,180)*Quaternion.Euler(0,180,0);
        canvasGo.transform.localScale=Vector3.one*.0004f;
        var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit=24;
        var view=canvasGo.AddComponent<PassportArchiveView>();
        view.cover=flip;view.book=book;view.archive=archive;view.suitcase=collection.transform;
        flip.openAngle=174f;
        view.earthTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AirplaneMode/Textures/Stage02/NASA_BlueMarble_2048.png");
        view.paperTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AirplaneMode/Textures/Stage02/IvoryPaper_2048.png");
        view.font=font;
        view.tabMaterial=Glass("PassportBookmark",104f/74f,.92f,.2f,.014f,0);
        view.selectedTabMaterial=Glass("PassportBookmarkSelected",104f/74f,.94f,.2f,.02f,1);
        DisablePanelEffects(view.tabMaterial);DisablePanelEffects(view.selectedTabMaterial);
        flip.recordPage=canvasGo;
        canvasGo.SetActive(false);
        var cover=Find(passport.modelRoot,"Cover_navy_leather");
        if(cover==null)throw new Exception("Passport cover mesh missing");
        var filter=cover.GetComponent<MeshFilter>();
        var touchCollider=cover.gameObject.AddComponent<BoxCollider>();
        if(filter!=null&&filter.sharedMesh!=null)
        {
            touchCollider.center=filter.sharedMesh.bounds.center;
            touchCollider.size=filter.sharedMesh.bounds.size+new Vector3(.00008f,.00008f,.00008f);
        }
        var touch=cover.gameObject.AddComponent<PassportCoverTouch>();
        touch.cover=flip;touch.book=book;touch.pages=view;touch.card=home;
        var sticker=collection.modelRoot.gameObject.AddComponent<SuitcaseStickerSurface>();
        sticker.surfaceZ=.09f;
        sticker.surfaceCenterY=.25f;
        sticker.usableSize=new Vector2(.18f,.33f);
    }

    static void ReplaceSuitcaseVisual(SpatialMenuItem collection)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AirplaneMode/Models/Stage02/MetalTrolleySuitcase.fbx");
        if(asset==null)throw new Exception("Metal trolley suitcase FBX missing");
        var modelRoot=collection.modelRoot;
        var oldChildren=new System.Collections.Generic.List<GameObject>();
        foreach(Transform child in modelRoot)oldChildren.Add(child.gameObject);
        foreach(var old in oldChildren)UnityEngine.Object.DestroyImmediate(old);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.name="Metal trolley suitcase · Blender model";
        model.transform.SetParent(modelRoot,false);
        PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        model.transform.localScale=Vector3.one*100f;
        var lid=Find(model.transform,"OpeningLid");
        if(lid==null)throw new Exception("Metal suitcase lid pivot missing");
        var pivot=new GameObject("Opening lid · side hinge").transform;
        pivot.SetParent(modelRoot,false);
        pivot.localPosition=new Vector3(-.10f,.174f,.072f);
        lid.SetParent(pivot,true);
        var open=modelRoot.GetComponent<CollectionCaseOpen>();
        open.lidHinge=pivot;
        open.hingeAxis=Vector3.up;
        open.openDegrees=105f;
        var metal=SuitcaseMaterial("Titanium",new Color(.43f,.54f,.63f),.93f,.73f);
        var dark=SuitcaseMaterial("Navy",new Color(.035f,.075f,.13f),.81f,.62f);
        var bright=SuitcaseMaterial("Machined",new Color(.68f,.77f,.85f),.96f,.81f);
        var rubber=SuitcaseMaterial("Rubber",new Color(.022f,.027f,.036f),.06f,.22f);
        ConfigureSuitcasePbr(metal,bright);
        foreach(var renderer in modelRoot.GetComponentsInChildren<MeshRenderer>())
        {
            string name=renderer.name.ToLowerInvariant();
            renderer.sharedMaterial=name.Contains("rubber")?rubber:
                name.Contains("navy")||name.Contains("guard")||name.Contains("socket")||name.Contains("grip")||name.Contains("gasket")?dark:
                name.Contains("bright")||name.Contains("silver")||name.Contains("axle")||name.Contains("bearing")||name.Contains("dial")||name.Contains("trim")?bright:metal;
        }
        var wheels=new Transform[4];
        for(int i=0;i<wheels.Length;i++)
        {
            string suffix=i==0?"":"."+i.ToString("000");
            var rubberWheel=Find(model.transform,"Rubber caster"+suffix);
            if(rubberWheel==null)throw new Exception("Suitcase wheel missing: "+suffix);
            var pivotWheel=new GameObject("Rolling wheel "+(i+1)).transform;
            pivotWheel.SetParent(modelRoot,false);
            pivotWheel.position=rubberWheel.GetComponent<Renderer>().bounds.center;
            foreach(string partName in new[]{"Rubber caster","Caster bearing","Axle cap"})
            {
                var part=Find(model.transform,partName+suffix);
                if(part!=null)part.SetParent(pivotWheel,true);
            }
            for(int spoke=0;spoke<3;spoke++)
            {
                float angle=spoke*120f;
                var mark=GameObject.CreatePrimitive(PrimitiveType.Cube);
                mark.name="Rotating wheel spoke "+spoke;
                mark.transform.SetParent(pivotWheel,false);
                mark.transform.localPosition=new Vector3(0,Mathf.Cos(angle*Mathf.Deg2Rad)*.005f,Mathf.Sin(angle*Mathf.Deg2Rad)*.005f);
                mark.transform.localRotation=Quaternion.Euler(angle,0,0);
                mark.transform.localScale=new Vector3(.0015f,.007f,.0018f);
                UnityEngine.Object.DestroyImmediate(mark.GetComponent<Collider>());
                mark.GetComponent<Renderer>().sharedMaterial=bright;
            }
            wheels[i]=pivotWheel;
        }
        var roll=collection.gameObject.AddComponent<SuitcaseGroundRoll>();
        roll.floor=collection.menu.surface;
        roll.item=collection;
        roll.wheels=wheels;
        collection.hoverLift=0;
        var collider=collection.GetComponent<BoxCollider>();
        if(collider!=null){collider.center=new Vector3(0,.255f,0);collider.size=new Vector3(.23f,.52f,.18f);}
    }

    static Material SuitcaseMaterial(string suffix,Color color,float metallic,float smoothness)
    {
        string path=MatDir+"Suitcase"+suffix+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null)
        {
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Suitcase "+suffix};
            AssetDatabase.CreateAsset(mat,path);
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Metallic",metallic);
            mat.SetFloat("_Smoothness",smoothness);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    static void ConfigureSuitcasePbr(params Material[] materials)
    {
        const string dir="Assets/AirplaneMode/Textures/Stage02/";
        const string normalPath=dir+"SuitcaseBrushedNormal.png";
        var importer=AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if(importer!=null && importer.textureType!=TextureImporterType.NormalMap)
        {
            importer.textureType=TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        var metal=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"SuitcaseMetalSmooth.png");
        if(normal==null||metal==null)throw new Exception("Suitcase PBR textures missing");
        foreach(var material in materials)
        {
            material.SetTexture("_BumpMap",normal);
            material.SetFloat("_BumpScale",.24f);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap",metal);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
        }
    }

    static void NamePhysicalObjects()
    {
        var labels = new[] { "我的护照", "全球航线", "航班收藏", "飞机图鉴", "模拟值机" };
        int count = 0;
        foreach (var item in UnityEngine.Object.FindObjectsByType<SpatialMenuItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var prefix = item.kind == HomeObjectKind.CheckIn ? "CheckIn" : item.kind.ToString();
            var root = new GameObject(prefix + "HoverLabel");
            root.transform.SetParent(item.transform, true);
            var tracker = root.AddComponent<SpatialObjectHoverLabel>();
            var canvasGo = new GameObject("Nameplate", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            if (item.kind == HomeObjectKind.Passport || item.kind == HomeObjectKind.Globe)
                canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = SpatialObjectHoverLabel.DeskLabelPixelsPerUnit;
            var rect = (RectTransform)canvasGo.transform; rect.sizeDelta = new Vector2(190, 44); rect.localScale = Vector3.one * .0008f;
            var background = new GameObject("Glass", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(canvasGo.transform, false);
            var br = (RectTransform)background.transform; br.sizeDelta = rect.sizeDelta;
            var image = background.GetComponent<Image>(); image.material = Glass("HoverLabel", 190f/44, .86f, .2f, .015f, 0f); image.raycastTarget = false;
            var textGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var tr = (RectTransform)textGo.transform; tr.sizeDelta = rect.sizeDelta;
            var text = textGo.GetComponent<Text>(); text.font = font; text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter; text.color = new Color(.86f,.96f,1f);
            text.raycastTarget = false; text.text = labels[(int)item.kind];
            tracker.Configure(item, text);
            canvasGo.SetActive(false);
            count++;
        }
        Debug.Log("DigitalTwinUI: " + count + " physical object labels");
    }

    static void PrepareTicketAndScanner()
    {
        var printer=UnityEngine.Object.FindAnyObjectByType<AirplaneMode.Tickets.TicketPrintController>();
        if(printer==null || printer.scannerTarget==null)throw new Exception("Ticket scanner binding missing");
        Transform trayVisual=null;
        foreach(var item in UnityEngine.Object.FindObjectsByType<SpatialMenuItem>(FindObjectsInactive.Include))
            if(item.kind==HomeObjectKind.CheckIn){trayVisual=Find(item.transform,"Printer ticket tray");break;}
        if(trayVisual==null)throw new Exception("Printer ticket tray visual missing");
        UnityEngine.Object.DestroyImmediate(trayVisual.gameObject);
        printer.scannerRoot=printer.scannerTarget.parent.gameObject;
        printer.scannerRoot.SetActive(false);
    }

    static void OrganizeHierarchy(UnityEngine.SceneManagement.Scene scene)
    {
        var roots=new System.Collections.Generic.Dictionary<string,GameObject>();
        foreach(var root in scene.GetRootGameObjects())roots[root.name]=root;
        var lights=new GameObject("Lighting").transform;
        var objects=new GameObject("Models").transform;
        var ui=new GameObject("Ui").transform;
        var systems=new GameObject("Systems").transform;
        var xr=new GameObject("XrOrigin").transform;
        void MoveRoot(string name,Transform parent)
        {
            if(roots.TryGetValue(name,out var root))root.transform.SetParent(parent,true);
        }
        void MoveChild(string rootName,string childName,Transform parent)
        {
            if(!roots.TryGetValue(rootName,out var root))return;
            var child=root.transform.Find(childName);
            if(child==null && childName.EndsWith("MenuItem"))
                child=root.transform.Find(childName.Substring(0,childName.Length-8)+" · physical menu item");
            if(child==null && childName=="GateScanner")child=root.transform.Find("Simulated gate scanner");
            if(child==null && childName=="GateStatusCanvas")child=root.transform.Find("Gate scan · local status panel");
            if(child!=null)child.SetParent(parent,true);
        }
        MoveRoot("Warm Key Light",lights);
        MoveRoot("Editor ground · preview only",objects);
        MoveRoot("Large route globe · digital twin",objects);
        MoveRoot("Room Setup · World Space UI",ui);
        MoveRoot("Selected flight · below Earth",ui);
        foreach(var kind in new[]{"Globe","Airplane","CheckIn","Passport","Collection"})
            MoveRoot("Hover name · "+kind,ui);
        const string stage1="Stage 01 · Room Setup";
        var placement=UnityEngine.Object.FindAnyObjectByType<AirplaneMode.RoomSetup.DeskPlacementManager>();
        placement.previewObject=roots[stage1].transform.Find("Desk Preview");
        placement.footprintRoot=roots[stage1].transform.Find("Footprints");
        placement.previewObject.SetParent(objects,true);
        placement.footprintRoot.SetParent(objects,true);
        const string stage2="Stage 02 · Physical Object Home";
        foreach(var kind in new[]{"Passport","Globe","Collection","Airplane","CheckIn"})
            MoveChild(stage2,kind+"MenuItem",objects);
        MoveChild(stage2,"Selected Object · Local Spatial Card",ui);
        MoveChild("Stage 03 · Offline Flight Search","Flight Search · floating glass window",ui);
        MoveChild("Stage 04 · Simulated Check-in and Seat Preferences","Check-in · local spatial panel",ui);
        const string stage5="Stage 05 · Ticket printing and simulated gate";
        foreach(var name in new[]{"Grabbable simulated boarding pass","GateScanner","Desk clipboard for full boarding pass"})
            MoveChild(stage5,name,objects);
        MoveChild(stage5,"GateStatusCanvas",ui);
        MoveChild(stage5,"Collection display switch",ui);
        const string stage6="Stage 06 · MR window and VR cabin";
        MoveChild(stage6,"Fixed cabin anchor · no camera motion",objects);
        MoveChild(stage6,"Comfort fade · camera attached at entry",ui);
        MoveChild("Stage 07 · In-flight object service reminders","Object-side service card",ui);
        MoveChild("Stage 08 · Arrival, stamp and offline archive","Passport history · world-space glass",ui);
        foreach(var name in new[]{"Editor Preview Camera","PICO Android XR Origin"})
            MoveRoot(name,xr);
        foreach(var name in new[]{"EventSystem",stage1,stage2,
            "Stage 03 · Offline Flight Search","Stage 04 · Simulated Check-in and Seat Preferences",stage5,stage6,
            "Stage 07 · In-flight object service reminders","Stage 08 · Arrival, stamp and offline archive"})
            MoveRoot(name,systems);
        if(roots.TryGetValue("Stage 09 · Movable panel grips",out var empty) && empty.transform.childCount==0)
            UnityEngine.Object.DestroyImmediate(empty);
    }

    static void Move(Transform transform, float x, float y)
    {
        if (transform is RectTransform rect) rect.anchoredPosition = new Vector2(x,y);
    }
    static Transform Find(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent) { var found = Find(child, name); if (found != null) return found; }
        return null;
    }
}

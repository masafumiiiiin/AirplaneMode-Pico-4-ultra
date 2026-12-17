using System;
using System.IO;
using AirplaneMode.Archive;
using AirplaneMode.FlightSelection;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class BuildFlightSelectionStage02
{
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage12_FlightSelectionUI.unity";
    const string PrefabDir = "Assets/AirplaneMode/Prefabs/FlightSelection";
    static Font font;
    static TMP_FontAsset sdfFont;
    static Material panelMaterial, primaryMaterial, secondaryMaterial;
    static readonly Color white = new(.89f,.95f,1f,1f);
    static readonly Color muted = new(.64f,.76f,.85f,1f);

    public static string UpgradeText()
    {
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        string fontPath = "Assets/AirplaneMode/Data/FlightSelection/FlightSelectionSDF.asset";
        sdfFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if (sdfFont == null)
        {
            sdfFont = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            AssetDatabase.CreateAsset(sdfFont, fontPath);
            foreach (var texture in sdfFont.atlasTextures) AssetDatabase.AddObjectToAsset(texture, sdfFont);
            AssetDatabase.AddObjectToAsset(sdfFont.material, sdfFont);
        }
        foreach (string path in Directory.GetFiles(PrefabDir, "*.prefab"))
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var old in root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                var go=old.gameObject; var value=old.text; var size=old.fontSize; var color=old.color;
                var align=old.alignment;
                UnityEngine.Object.DestroyImmediate(old);
                var label=go.AddComponent<TextMeshProUGUI>(); label.font=sdfFont;
                label.text=value;label.fontSize=size;label.color=color;label.raycastTarget=false;
                label.alignment=align==TextAnchor.MiddleLeft?TextAlignmentOptions.MidlineLeft:
                    align==TextAnchor.MiddleRight?TextAlignmentOptions.MidlineRight:TextAlignmentOptions.Center;
                var pos=go.transform.localPosition;pos.z=-2;go.transform.localPosition=pos;
            }
            foreach(var image in root.GetComponentsInChildren<Image>(true))
            {
                var pos=image.transform.localPosition;
                pos.z=image.name=="Glass Background"?4:0;
                image.transform.localPosition=pos;
            }
            foreach(var old in root.GetComponentsInChildren<UnityEngine.UI.InputField>(true))
            {
                var go=old.gameObject;UnityEngine.Object.DestroyImmediate(old);
                var input=go.AddComponent<TMP_InputField>();
                input.textComponent=go.transform.Find("Value").GetComponent<TextMeshProUGUI>();
                input.placeholder=go.transform.Find("Hint").GetComponent<TextMeshProUGUI>();
                input.textViewport=(RectTransform)go.transform;
            }
            PrefabUtility.SaveAsPrefabAsset(root,path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        return "Six Stage 2 prefabs upgraded to SDF labels";
    }

    public static string RefinePrefabs()
    {
        foreach(string path in Directory.GetFiles(PrefabDir,"*.prefab"))
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            foreach(var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                label.text=label.text.Replace("✈","→").Replace("◷","◉").Replace("⌖","+").Replace("▾","v");
                if(root.name.StartsWith("UI01")&&label.transform.parent.name=="FocusButton")label.text="Focus Flight                 ›";
            }
            if(root.name.StartsWith("UI01"))
            {
                foreach(var rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if(rect.name=="ContinueButton")rect.anchoredPosition=new Vector2(0,-113);
                    if(rect.name=="ResumeText")rect.anchoredPosition=new Vector2(0,-140);
                }
            }
            PrefabUtility.SaveAsPrefabAsset(root,path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();return "Stage 2 missing glyphs and resume spacing corrected";
    }

    public static string Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode before building Stage 2");
        var current = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (current.path != "Assets/AirplaneMode/Scenes/Stage11_DigitalTwinUI.unity" && current.path != ScenePath)
            throw new InvalidOperationException("Open Stage11 or Stage12 before building");
        if (current.path != ScenePath)
        {
            EditorSceneManager.SaveScene(current, ScenePath, true);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Directory.CreateDirectory(PrefabDir);
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        sdfFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/AirplaneMode/Data/FlightSelection/FlightSelectionSDF.asset");
        panelMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/DigitalTwin/Panel_0.mat");
        primaryMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/DigitalTwin/ButtonHalo_Wide.mat");
        secondaryMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/DigitalTwin/ButtonSecondary_Wide_2.mat");
        if (font == null || sdfFont == null || panelMaterial == null || primaryMaterial == null || secondaryMaterial == null)
            throw new InvalidOperationException("Existing UI font or shared materials missing");

        var existing = GameObject.Find("Stage 12 · Flight Selection Logic");
        if (existing != null) throw new InvalidOperationException("Stage 12 already built; inspect before rebuilding");
        var logic = new GameObject("Stage 12 · Flight Selection Logic");
        var controller = logic.AddComponent<FlightSelectionPanelController>();
        var visual = new GameObject("FlightSelectionRoot", typeof(RectTransform));
        visual.transform.SetParent(logic.transform, false);
        controller.flightSelectionRoot = (RectTransform)visual.transform;
        controller.dataSettings = AssetDatabase.LoadAssetAtPath<FlightSelectionDataSettings>(
            "Assets/AirplaneMode/Data/FlightSelection/FlightSelectionDataSettings.asset");
        controller.legacySearch = UnityEngine.Object.FindAnyObjectByType<FlightSearchPanel>(FindObjectsInactive.Include);
        controller.archive = UnityEngine.Object.FindAnyObjectByType<FlightArchiveController>(FindObjectsInactive.Include);

        var globe = new GameObject("GlobeRoot · Stage 2 layout preview");
        globe.transform.SetParent(visual.transform, false);
        globe.transform.localPosition = controller.globeLocalPosition;
        controller.globeRoot = globe.transform;
        Sphere(globe.transform, "Earth texture beneath hologram", .64f,
            "Assets/AirplaneMode/Materials/DigitalTwin/EarthTextureBase.mat");
        Sphere(globe.transform, "Holographic Earth overlay", .646f,
            "Assets/AirplaneMode/Materials/DigitalTwin/HolographicEarth.mat");

        controller.ui01Mode = InstantiatePanel("UI01_Mode", visual.transform, 620, 300, BuildMode);
        controller.ui02Duration = InstantiatePanel("UI02_Duration", visual.transform, 460, 520, BuildDuration);
        controller.ui03Routes = InstantiatePanel("UI03_Routes", visual.transform, 460, 520, BuildRoutes);
        controller.ui04Destination = InstantiatePanel("UI04_Destination", visual.transform, 480, 600, BuildDestination);
        controller.ui04AOrigin = InstantiatePanel("UI04A_Origin", visual.transform, 480, 600, BuildOrigin);
        controller.ui05Confirm = InstantiatePanel("UI05_Confirm", visual.transform, 460, 540, BuildConfirm);
        var recenterCanvas = new GameObject("Recenter · world-space",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        recenterCanvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4;
        recenterCanvas.transform.SetParent(visual.transform,false);
        recenterCanvas.transform.localPosition = controller.closePosition;
        recenterCanvas.transform.localScale = Vector3.one * .001f;
        ((RectTransform)recenterCanvas.transform).sizeDelta = new Vector2(55,55);
        recenterCanvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        Button(recenterCanvas.transform,"RecenterButton","◎",Vector2.zero,new Vector2(55,55),secondaryMaterial);
        visual.SetActive(false);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | six separate prefabs, shared materials, world-space root, terminate journey";
    }

    static GameObject InstantiatePanel(string name, Transform parent, int width, int height, Action<Transform> content)
    {
        string path = PrefabDir + "/" + name + ".prefab";
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(width,height);
        rect.localScale = Vector3.one * .001f;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 30;
        go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 16;
        var background = UI(go.transform,"Glass Background",Vector2.zero,new Vector2(width,height),typeof(Image));
        var image = background.GetComponent<Image>();
        image.material = panelMaterial; image.color = Color.white;
        image.raycastTarget = true;
        content(go.transform);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go,path);
        UnityEngine.Object.DestroyImmediate(go);
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
    }

    static void BuildMode(Transform root)
    {
        Text(root,"Heading","AIRPLANE MODE",new Vector2(-100,119),new Vector2(380,38),30,TextAnchor.MiddleLeft,white);
        Button(root,"CloseButton","×",new Vector2(275,119),new Vector2(44,44),secondaryMaterial);
        Text(root,"Intro","Ready to focus?",new Vector2(0,78),new Vector2(550,34),27,TextAnchor.MiddleLeft,white);
        Button(root,"FocusButton","◷   Focus Flight                          ›",new Vector2(0,20),new Vector2(550,74),primaryMaterial);
        Button(root,"DestinationButton","◎   Destination Journey            ›",new Vector2(0,-62),new Vector2(550,74),secondaryMaterial);
        Button(root,"ContinueButton","✈   Continue your journey          ›",new Vector2(0,-122),new Vector2(550,48),secondaryMaterial);
        Text(root,"ResumeText","",new Vector2(0,-144),new Vector2(530,23),15,TextAnchor.MiddleCenter,muted);
    }

    static void BuildDuration(Transform root)
    {
        Header(root,"FOCUS FLIGHT",230,460);
        Text(root,"SetTime","Set focus time",new Vector2(0,170),new Vector2(420,36),27,TextAnchor.MiddleCenter,white);
        Button(root,"HoursUp","▲",new Vector2(-87,113),new Vector2(64,42),secondaryMaterial);
        Button(root,"MinutesUp","▲",new Vector2(87,113),new Vector2(64,42),secondaryMaterial);
        Button(root,"HoursValue","",new Vector2(-87,51),new Vector2(96,72),secondaryMaterial);
        Button(root,"MinutesValue","",new Vector2(87,51),new Vector2(96,72),secondaryMaterial);
        Text(root,"HoursText","00",new Vector2(-87,51),new Vector2(92,70),49,TextAnchor.MiddleCenter,white);
        Text(root,"MinutesText","25",new Vector2(87,51),new Vector2(92,70),49,TextAnchor.MiddleCenter,white);
        Text(root,"Colon",":",new Vector2(0,51),new Vector2(30,70),48,TextAnchor.MiddleCenter,white);
        Button(root,"HoursDown","▼",new Vector2(-87,-10),new Vector2(64,42),secondaryMaterial);
        Button(root,"MinutesDown","▼",new Vector2(87,-10),new Vector2(64,42),secondaryMaterial);
        Text(root,"QuickTitle","QUICK SELECT",new Vector2(0,-55),new Vector2(400,28),17,TextAnchor.MiddleLeft,muted);
        int[] values={25,45,60,90,120,180}; string[] names={"25m","45m","1h","90m","2h","3h"};
        for(int i=0;i<6;i++) Button(root,"Q"+values[i],names[i],new Vector2(-133+(i%3)*133,-98-(i/3)*51),
            new Vector2(116,42),secondaryMaterial);
        Text(root,"TotalText","25 min",new Vector2(0,-181),new Vector2(400,30),22,TextAnchor.MiddleCenter,white);
        Button(root,"FindButton","✈   FIND FLIGHTS",new Vector2(0,-223),new Vector2(410,53),primaryMaterial);
        var pad=UI(root,"NumericPad",new Vector2(0,-9),new Vector2(384,342),typeof(Image));
        pad.GetComponent<Image>().material=panelMaterial;
        Text(pad.transform,"NumericValue","25",new Vector2(0,133),new Vector2(300,48),32,TextAnchor.MiddleCenter,white);
        for(int i=0;i<10;i++)
        {
            int col=i==0?1:(i-1)%3, row=i==0?3:(i-1)/3;
            Button(pad.transform,"Digit"+i,i.ToString(),new Vector2(-105+col*105,77-row*58),
                new Vector2(90,49),secondaryMaterial);
        }
        Button(pad.transform,"DigitBack","⌫",new Vector2(-105,-97),new Vector2(90,49),secondaryMaterial);
        Button(pad.transform,"DigitOK","OK",new Vector2(105,-97),new Vector2(90,49),primaryMaterial);
        pad.SetActive(false);
    }

    static void BuildRoutes(Transform root)
    {
        Header(root,"FLIGHT RECOMMENDATIONS",230,460);
        Text(root,"DemoBadge","",new Vector2(0,181),new Vector2(420,25),16,TextAnchor.MiddleCenter,new Color(1f,.77f,.51f));
        Button(root,"OriginButton","⌖                                           ▾",new Vector2(0,146),new Vector2(410,46),secondaryMaterial);
        Text(root,"OriginText","Choose origin",new Vector2(-30,146),new Vector2(300,40),18,TextAnchor.MiddleCenter,white);
        Text(root,"FocusText","25 min focus",new Vector2(0,107),new Vector2(400,34),21,TextAnchor.MiddleCenter,white);
        Scroll(root,"RouteScroll",new Vector2(0,-44),new Vector2(414,250),out var content);
        for(int i=0;i<3;i++)
        {
            var card=Button(content,"Route"+i,"",Vector2.zero,new Vector2(390,104),secondaryMaterial);
            Text(card.transform,"DestinationName","Destination",new Vector2(0,30),new Vector2(350,32),24,TextAnchor.MiddleLeft,white);
            Text(card.transform,"RouteCodes","SIN ─ ✈ ─ KUL",new Vector2(0,-1),new Vector2(350,25),18,TextAnchor.MiddleLeft,muted);
            Text(card.transform,"ReferenceTime","1h 05m",new Vector2(0,-31),new Vector2(350,26),18,TextAnchor.MiddleRight,white);
        }
        Text(root,"EmptyText","No verified routes available",new Vector2(0,-27),new Vector2(405,60),19,TextAnchor.MiddleCenter,muted);
        Button(root,"ContinueButton","CONTINUE  ›",new Vector2(0,-221),new Vector2(410,52),primaryMaterial);
    }

    static void BuildDestination(Transform root)
    {
        Header(root,"DESTINATION JOURNEY",268,480);
        Button(root,"OriginButton","⌖                                            ▾",new Vector2(0,204),new Vector2(432,46),secondaryMaterial);
        Text(root,"OriginText","Choose origin",new Vector2(0,204),new Vector2(300,39),18,TextAnchor.MiddleCenter,white);
        Input(root,"SearchInput",new Vector2(0,150),new Vector2(432,45),"Search city or country");
        Text(root,"DirectoryTitle","DESTINATIONS",new Vector2(0,106),new Vector2(420,27),18,TextAnchor.MiddleLeft,muted);
        string[] tabs={"Asia","Europe","Americas","Oceania","Africa"};
        for(int i=0;i<tabs.Length;i++)Button(root,"Tab"+tabs[i],tabs[i],new Vector2(-176+i*88,72),new Vector2(84,40),secondaryMaterial,15);
        Scroll(root,"DirectoryScroll",new Vector2(0,-82),new Vector2(432,252),out var content);
        Button(content,"CityTemplate","City",Vector2.zero,new Vector2(400,46),secondaryMaterial).gameObject.SetActive(false);
        Text(root,"SelectedCityText","",new Vector2(0,-250),new Vector2(425,30),20,TextAnchor.MiddleCenter,white);
    }

    static void BuildOrigin(Transform root)
    {
        Header(root,"CHOOSE DEPARTURE",268,480);
        Text(root,"DirectoryTitle","Home Airport · Last arrival · Previously visited",new Vector2(0,206),new Vector2(432,60),18,TextAnchor.MiddleCenter,white);
        Input(root,"SearchInput",new Vector2(0,144),new Vector2(432,46),"Search departure city");
        Scroll(root,"DirectoryScroll",new Vector2(0,-64),new Vector2(432,345),out var content);
        Button(content,"CityTemplate","City",Vector2.zero,new Vector2(400,46),secondaryMaterial).gameObject.SetActive(false);
    }

    static void BuildConfirm(Transform root)
    {
        Header(root,"YOUR FOCUS FLIGHT",240,460);
        Text(root,"ConfirmTitle","YOUR FOCUS FLIGHT",new Vector2(0,171),new Vector2(410,42),26,TextAnchor.MiddleCenter,white);
        Text(root,"RouteLine","SIN ─ ✈ ─ KUL",new Vector2(0,112),new Vector2(420,53),27,TextAnchor.MiddleCenter,white);
        Text(root,"SessionLabel","THIS FOCUS SESSION",new Vector2(-55,56),new Vector2(275,28),16,TextAnchor.MiddleLeft,muted);
        Text(root,"SessionTime","25 min",new Vector2(135,56),new Vector2(145,42),31,TextAnchor.MiddleRight,white);
        Text(root,"ReferenceLabel","Reference journey",new Vector2(-65,10),new Vector2(265,30),18,TextAnchor.MiddleLeft,muted);
        Text(root,"ReferenceTime","—",new Vector2(135,10),new Vector2(145,30),21,TextAnchor.MiddleRight,white);
        Text(root,"CompletedLabel","Already completed",new Vector2(-65,-32),new Vector2(265,30),18,TextAnchor.MiddleLeft,muted);
        Text(root,"CompletedTime","0 min",new Vector2(135,-32),new Vector2(145,30),21,TextAnchor.MiddleRight,white);
        int[] values={25,45,60,90,120}; string[] names={"25m","45m","60m","90m","2h"};
        for(int i=0;i<5;i++)Button(root,"Q"+values[i],names[i],new Vector2(-164+i*82,-95),new Vector2(76,43),secondaryMaterial,16);
        Button(root,"EditTimeButton","EDIT TIME",new Vector2(0,-142),new Vector2(180,38),secondaryMaterial,17);
        Button(root,"StartButton","START FOCUS",new Vector2(0,-197),new Vector2(410,54),primaryMaterial);
        Button(root,"TerminateSavedJourney","End journey",new Vector2(0,-244),new Vector2(220,32),secondaryMaterial,17).gameObject.SetActive(false);
    }

    static void Header(Transform root,string title,float top,int width)
    {
        Button(root,"BackButton","‹",new Vector2(-width*.5f+36,top),new Vector2(42,42),secondaryMaterial);
        Text(root,"HeaderTitle",title,new Vector2(0,top),new Vector2(width-125,42),20,TextAnchor.MiddleCenter,white);
        Button(root,"CloseButton","×",new Vector2(width*.5f-36,top),new Vector2(42,42),secondaryMaterial);
    }

    static void Sphere(Transform parent,string name,float diameter,string materialPath)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name;
        go.transform.SetParent(parent,false); go.transform.localScale=Vector3.one*diameter;
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material!=null)go.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }
    static GameObject UI(Transform parent,string name,Vector2 pos,Vector2 size,params Type[] components)
    {
        var types=new Type[components.Length+1]; types[0]=typeof(RectTransform);
        Array.Copy(components,0,types,1,components.Length);
        var go=new GameObject(name,types); go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
        rect.sizeDelta=size; rect.anchoredPosition=pos;
        return go;
    }
    static TMP_Text Text(Transform parent,string name,string value,Vector2 pos,Vector2 size,int sizePx,
        TextAnchor alignment,Color color)
    {
        var go=UI(parent,name,pos,size,typeof(TextMeshProUGUI));
        var text=go.GetComponent<TextMeshProUGUI>(); text.font=sdfFont; text.fontSize=sizePx; text.text=value;
        text.alignment=(TextAlignmentOptions)((int)alignment == 3 ? 513 : (int)alignment == 5 ? 516 : 514); text.color=color; text.raycastTarget=false;
        text.enableAutoSizing=false; text.textWrappingMode=TextWrappingModes.Normal;
        return text;
    }
    static Button Button(Transform parent,string name,string label,Vector2 pos,Vector2 size,Material material,int sizePx=20)
    {
        var go=UI(parent,name,pos,size,typeof(Image),typeof(Button));
        var image=go.GetComponent<Image>(); image.material=material; image.color=Color.white;
        var button=go.GetComponent<Button>(); button.targetGraphic=image;
        var colors=button.colors; colors.normalColor=Color.white;
        colors.highlightedColor=new Color(.64f,.90f,1f,1f);
        colors.pressedColor=new Color(.36f,.72f,1f,1f);
        colors.disabledColor=new Color(.36f,.45f,.55f,.45f); button.colors=colors;
        Text(go.transform,"Label",label,Vector2.zero,size,sizePx,TextAnchor.MiddleCenter,white);
        return button;
    }
    static void Input(Transform parent,string name,Vector2 pos,Vector2 size,string placeholder)
    {
        var go=UI(parent,name,pos,size,typeof(Image),typeof(TMP_InputField));
        go.GetComponent<Image>().material=secondaryMaterial;
        var input=go.GetComponent<TMP_InputField>();
        var value=Text(go.transform,"Value","",Vector2.zero,new Vector2(size.x-20,size.y),18,TextAnchor.MiddleLeft,white);
        var hint=Text(go.transform,"Hint",placeholder,Vector2.zero,new Vector2(size.x-20,size.y),18,TextAnchor.MiddleLeft,muted);
        input.textComponent=(TextMeshProUGUI)value; input.placeholder=hint;
        input.textViewport=(RectTransform)go.transform;
    }
    static void Scroll(Transform parent,string name,Vector2 pos,Vector2 size,out RectTransform content)
    {
        var go=UI(parent,name,pos,size,typeof(ScrollRect));
        var viewport=UI(go.transform,"Viewport",Vector2.zero,size,typeof(Image),typeof(RectMask2D));
        viewport.GetComponent<Image>().color=new Color(1,1,1,.001f);
        content=(RectTransform)UI(viewport.transform,"DirectoryContent",Vector2.zero,
            new Vector2(size.x-20,size.y),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)).transform;
        content.anchorMin=new Vector2(.5f,1);content.anchorMax=new Vector2(.5f,1);content.pivot=new Vector2(.5f,1);
        var group=content.GetComponent<VerticalLayoutGroup>(); group.spacing=8;
        group.childAlignment=TextAnchor.UpperCenter;group.childControlWidth=false;group.childControlHeight=false;
        group.childForceExpandWidth=false;group.childForceExpandHeight=false;
        content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        var scroll=go.GetComponent<ScrollRect>();scroll.viewport=(RectTransform)viewport.transform;scroll.content=content;
        scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity=28;
    }
}



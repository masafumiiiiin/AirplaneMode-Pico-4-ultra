using System;
using System.IO;
using AirplaneMode.Home;
using AirplaneMode.RoomSetup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class BuildStage02
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage01_RoomSetup.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage02_ObjectHome.unity";
    const string ModelPath = "Assets/AirplaneMode/Models/Stage02/";
    const string TexturePath = "Assets/AirplaneMode/Textures/Stage02/";
    const string MatPath = "Assets/AirplaneMode/Materials/Stage02/";
    static Font chinese;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        Directory.CreateDirectory(MatPath);
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        chinese = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        if (chinese == null) throw new Exception("Noto CJK font missing");
        var root = new GameObject("Stage 02 · Physical Object Home");
        var menu = root.AddComponent<SpatialObjectMenu>();
        menu.placement = UnityEngine.Object.FindAnyObjectByType<DeskPlacementManager>();
        menu.surface = UnityEngine.Object.FindAnyObjectByType<RoomSurfaceProvider>();
        menu.roomSetupCanvas = UnityEngine.Object.FindAnyObjectByType<RoomSetupDisplay>().GetComponent<Canvas>();
        if (menu.placement == null || menu.surface == null) throw new Exception("Stage 01 desk dependencies missing");
        var editorCamera=GameObject.Find("Editor Preview Camera");
        if(editorCamera!=null)
        {
            editorCamera.transform.position=new Vector3(0,1.25f,-.15f);
            editorCamera.transform.LookAt(new Vector3(0,.83f,1.25f));
            editorCamera.GetComponent<Camera>().fieldOfView=56;
        }

        var shader = Shader.Find("AirplaneMode/SpatialGlassUI");
        if (shader == null) throw new Exception("Spatial glass shader missing");
        var glass = Glass("Panel · deep blue", shader, 1.54f, .13f,.13f,.13f,.13f,.88f,false);
        var buttonGlass = Glass("Button · blue raised", shader, 2.9f,.26f,.11f,.25f,.10f,.96f,false);
        var goldGlass = Glass("Button · gold raised", shader, 2.9f,.24f,.08f,.24f,.08f,.97f,true);

        var visualMats = MakeVisualMaterials();
        string[] names = { "Passport", "Globe", "Collection", "Airplane", "CheckIn" };
        string[] assets = { "Passport_Prototype", "Globe_Prototype", "CollectionCase_Prototype", "Airplane_Prototype", "CheckInKiosk_Prototype" };
        var items = new SpatialMenuItem[names.Length];
        for (int i=0;i<names.Length;i++)
        {
            var go = new GameObject(names[i] + "MenuItem");
            go.transform.SetParent(root.transform, false);
            var slot = menu.placement.transform.Find("Footprints/" + names[i]);
            if (slot == null) throw new Exception("Footprint missing: " + names[i]);
            go.transform.SetPositionAndRotation(menu.surface.virtualDeskCenter + new Vector3((i-2)*.22f,.015f,0), Quaternion.identity);
            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath + assets[i] + ".fbx");
            if (modelPrefab == null) throw new Exception("Model import missing: " + assets[i]);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, go.transform);
            visual.name = "Replaceable Visual · " + assets[i];
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            if (i==2 || i==4) visual.transform.localRotation=Quaternion.Euler(0,180,0);
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
            {
                if (renderer.sharedMaterial != null && visualMats.TryGetValue(renderer.sharedMaterial.name, out var replacement)) renderer.sharedMaterial = replacement;
            }
            var col = go.AddComponent<BoxCollider>();
            col.center = i==0 ? new Vector3(0,.015f,0) : new Vector3(0,.08f,0);
            col.size = i==0 ? new Vector3(.17f,.04f,.22f) : new Vector3(i==2?.21f:.19f,.18f,i==2?.17f:.19f);
            var body = go.AddComponent<Rigidbody>(); body.isKinematic=true; body.useGravity=false;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.trackPosition=true; grab.trackRotation=true;
            var item = go.AddComponent<SpatialMenuItem>();
            item.kind=(HomeObjectKind)i; item.modelRoot=visual.transform; item.slot=slot; item.menu=menu;
            if (i==0)
            {
                var flip=visual.AddComponent<PassportFlip>();
                var covers = new System.Collections.Generic.List<Transform>();
                foreach (Transform part in visual.transform)
                    if (part.name.StartsWith("Cover_") || part.name.StartsWith("Globe_") || part.name.StartsWith("Cover_title") || part.name.StartsWith("Cover_subtitle")) covers.Add(part);
                flip.coverParts=covers.ToArray();
                var page=new GameObject("Flight Record · inside passport",typeof(RectTransform),typeof(Canvas));
                page.transform.SetParent(visual.transform,false);
                page.transform.localPosition=new Vector3(0,.031f,0);
                page.transform.localRotation=Quaternion.Euler(90,0,0);
                page.transform.localScale=Vector3.one*.00030f;
                var pageCanvas=page.GetComponent<Canvas>();pageCanvas.renderMode=RenderMode.WorldSpace;
                page.GetComponent<RectTransform>().sizeDelta=new Vector2(420,540);
                Text("Record title",page.transform,new Vector2(0,165),new Vector2(390,85),"我的飞行记录",42,new Color(.08f,.17f,.28f));
                Text("Record numbers",page.transform,new Vector2(0,0),new Vector2(390,185),"已完成航程  0\n累计里程  0 km\n旅行纪念  0",29,new Color(.12f,.26f,.39f));
                flip.recordPage=page;page.SetActive(false);
            }
            if(i==1)visual.AddComponent<GlobeFocus>();
            if(i==2)SetupCollectionCase(visual,visualMats["CognacLeather"]);
            items[i]=item;
        }
        menu.items=items;
        var handInput=root.AddComponent<HandPinchInteract>();
        handInput.menu=menu;

        var canvasObject = new GameObject("Selected Object · Local Spatial Card", typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(SpatialHomeCard));
        canvasObject.transform.SetParent(root.transform,false);
        var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace;
        canvasObject.GetComponent<GraphicRaycaster>().blockingObjects=GraphicRaycaster.BlockingObjects.None;
        var canvasRect=(RectTransform)canvasObject.transform;
        canvasRect.sizeDelta=new Vector2(430,280); canvasRect.localScale=Vector3.one*.001f;
        var panel=UI("Glass Card · varied rounded corners",canvasRect,Vector2.zero,new Vector2(430,280),0);
        panel.AddComponent<Image>().material=glass;
        Text("Object heading",panel.transform,new Vector2(0,98),new Vector2(394,46),"",25,new Color(.91f,.97f,1));
        Text("Object details",panel.transform,new Vector2(0,24),new Vector2(390,90),"",20,new Color(.72f,.86f,.94f));
        var action=Button("Raised action",panel.transform,new Vector2(-61,-91),new Vector2(265,64),buttonGlass);
        var close=Button("Close",panel.transform,new Vector2(147,-95),new Vector2(64,58),goldGlass);
        var actionLabel=Text("Action label",action.transform,Vector2.zero,new Vector2(245,54),"",20,Color.white);
        Text("Close glyph",close.transform,Vector2.zero,new Vector2(58,52),"×",30,Color.white);
        var card=canvasObject.GetComponent<SpatialHomeCard>();
        card.cardRoot=panel.GetComponent<RectTransform>();
        card.heading=panel.transform.Find("Object heading").GetComponent<Text>();
        card.details=panel.transform.Find("Object details").GetComponent<Text>();
        card.actionLabel=actionLabel; card.actionButton=action; card.closeButton=close;
        menu.card=card;

        // Desktop pointer and XR UI modules share the same EventSystem.
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        return ScenePath + " | objects=" + items.Length + " | CJK font=" + chinese.name;
    }

    static Material Glass(string name,Shader shader,float aspect,float tl,float tr,float br,float bl,float opacity,bool gold)
    {
        var m=new Material(shader){name=name};
        m.SetFloat("_Aspect",aspect);m.SetFloat("_RadiusTL",tl);m.SetFloat("_RadiusTR",tr);m.SetFloat("_RadiusBR",br);m.SetFloat("_RadiusBL",bl);
        m.SetFloat("_EdgeWidth",.012f);m.SetFloat("_Opacity",opacity);
        m.SetColor("_BaseColor",gold?new Color(.35f,.22f,.10f,.98f):new Color(.055f,.13f,.22f,.94f));
        m.SetColor("_EdgeColor",gold?new Color(1f,.72f,.36f,.95f):new Color(.43f,.82f,1f,.95f));
        AssetDatabase.CreateAsset(m,MatPath+name.Replace(' ','_').Replace('·','_')+".mat");
        return m;
    }

    static System.Collections.Generic.Dictionary<string,Material> MakeVisualMaterials()
    {
        var result=new System.Collections.Generic.Dictionary<string,Material>(StringComparer.OrdinalIgnoreCase);
        string[] defs={"NavyLeather","CognacLeather","IvoryPaper","BrushedMetal","NASA_BlueMarble"};
        foreach(var key in defs)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath+key+"_2048.png");
            if(texture==null) throw new Exception("Texture missing: "+key);
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=key};
            m.SetTexture("_BaseMap",texture);m.SetFloat("_Smoothness",key.Contains("Leather")?.38f:key.Contains("Metal")?.7f:.5f);
            AssetDatabase.CreateAsset(m,MatPath+key+".mat");result[key]=m;
        }
        string[] colors={"BrushedGold","EmbossedGold","DarkRubber","AirframePearl","OceanGlass","TerminalScreen","TravelStickerRed","TravelStickerBlue"};
        Color[] swatches={new(.68f,.45f,.18f),new(.86f,.65f,.32f),new(.025f,.035f,.05f),new(.87f,.92f,.95f),new(.05f,.18f,.31f),new(.018f,.08f,.14f),new(.52f,.08f,.11f),new(.06f,.22f,.4f)};
        for(int i=0;i<colors.Length;i++)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=colors[i]};
            m.SetColor("_BaseColor",swatches[i]);m.SetFloat("_Smoothness",i<2?.8f:.48f);
            if(i==5){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(.015f,.1f,.2f));}
            AssetDatabase.CreateAsset(m,MatPath+colors[i]+".mat");result[colors[i]]=m;
        }
        return result;
    }

    static void SetupCollectionCase(GameObject visual,Material leather)
    {
        var shell=visual.transform.Find("Case_leather_shell");
        if(shell!=null){var r=shell.GetComponent<Renderer>();if(r!=null)r.enabled=false;}
        var basePart=GameObject.CreatePrimitive(PrimitiveType.Cube);
        basePart.name="Collection base · visible interior";basePart.transform.SetParent(visual.transform,false);
        basePart.transform.localPosition=new Vector3(0,.038f,0);basePart.transform.localScale=new Vector3(.195f,.076f,.152f);
        basePart.GetComponent<Renderer>().sharedMaterial=leather;
        UnityEngine.Object.DestroyImmediate(basePart.GetComponent<Collider>());
        var hinge=new GameObject("Collection lid hinge").transform;hinge.SetParent(visual.transform,false);
        hinge.localPosition=new Vector3(0,.076f,.076f);
        var lid=GameObject.CreatePrimitive(PrimitiveType.Cube);lid.name="Collection hinged lid";lid.transform.SetParent(hinge,false);
        lid.transform.localPosition=new Vector3(0,.038f,-.076f);lid.transform.localScale=new Vector3(.195f,.076f,.152f);
        lid.GetComponent<Renderer>().sharedMaterial=leather;
        UnityEngine.Object.DestroyImmediate(lid.GetComponent<Collider>());
        var decorations=new System.Collections.Generic.List<Transform>();
        foreach(Transform part in visual.transform)
        {
            if(part==hinge || part==basePart.transform || part==shell)continue;
            if(part.name.StartsWith("Case_front") || part.name.Contains("strap") || part.name.Contains("hardware") || part.name.Contains("patch") || part.name.StartsWith("Rivet") || part.name.StartsWith("Brass_edge") || part.name.StartsWith("Patch_lettering"))
                decorations.Add(part);
        }
        foreach(var part in decorations)part.SetParent(hinge,true);
        var opening=visual.AddComponent<CollectionCaseOpen>();opening.lidHinge=hinge;
    }

    static GameObject UI(string name,Transform parent,Vector2 pos,Vector2 size,float depth)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=pos;rect.sizeDelta=size;
        rect.localPosition+=new Vector3(0,0,depth);
        return go;
    }
    static Text Text(string name,Transform parent,Vector2 pos,Vector2 size,string value,int fontSize,Color color)
    {
        var go=UI(name,parent,pos,size,-1);var t=go.AddComponent<Text>();t.font=chinese;t.text=value;t.fontSize=fontSize;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;return t;
    }
    static Button Button(string name,Transform parent,Vector2 pos,Vector2 size,Material material)
    {
        var go=UI(name,parent,pos,size,-10);var image=go.AddComponent<Image>();image.material=material;
        var button=go.AddComponent<Button>();button.targetGraphic=image;
        var collider=go.AddComponent<BoxCollider>();collider.isTrigger=true;collider.size=new Vector3(size.x,size.y,2);
        go.AddComponent<HandPressTarget>().button=button;
        return button;
    }
}

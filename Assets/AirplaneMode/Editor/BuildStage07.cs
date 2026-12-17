using System;
using System.IO;
using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.Home;
using AirplaneMode.RoomSetup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage07
{
    const string BaseScene = "Assets/AirplaneMode/Scenes/Stage06_CabinWindow.unity";
    const string ScenePath = "Assets/AirplaneMode/Scenes/Stage07_ServiceReminder.unity";
    const string PrefabDir = "Assets/AirplaneMode/Prefabs/Stage07/";
    const string MaterialDir = "Assets/AirplaneMode/Materials/Stage07/";
    static Font font;
    static Material glass, blue, gold, ceramic, metal, rice, protein, green, soup,
        water, cola, coffee, salad, reminder;

    public static string All()
    {
        EditorApplication.isPlaying = false;
        Directory.CreateDirectory(PrefabDir);
        Directory.CreateDirectory(MaterialDir);
        var scene = EditorSceneManager.OpenScene(BaseScene, OpenSceneMode.Single);
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>();
        var placement = UnityEngine.Object.FindAnyObjectByType<DeskPlacementManager>();
        if (cabin == null || cabin.session == null || placement == null || placement.surface == null)
            throw new Exception("Stage 06 cabin or desk dependencies missing");
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage04/CheckInGlass.mat");
        blue = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___blue_raised.mat");
        gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/AirplaneMode/Materials/Stage02/Button___gold_raised.mat");
        if (font == null || glass == null || blue == null || gold == null) throw new Exception("Stage 06 UI foundation missing");
        ceramic = Lit("IvoryCupAndPlate", new Color(.92f,.89f,.81f), .08f, .62f);
        metal = Lit("BrushedTrayMetal", new Color(.45f,.52f,.57f), .56f, .54f);
        rice = Lit("SteamedRice", new Color(.91f,.87f,.71f), 0, .18f);
        protein = Lit("RoastedProtein", new Color(.47f,.20f,.09f), 0, .28f);
        green = Lit("FreshVegetables", new Color(.12f,.42f,.18f), 0, .21f);
        soup = Lit("LightSoup", new Color(.77f,.55f,.26f), 0, .35f);
        water = Lit("WaterCyan", new Color(.28f,.65f,.81f), .05f, .72f);
        cola = Lit("ColaRed", new Color(.55f,.05f,.05f), .03f, .58f);
        coffee = Lit("CoffeeBrown", new Color(.20f,.09f,.045f), .03f, .42f);
        salad = Lit("SaladLeaf", new Color(.32f,.62f,.24f), 0, .22f);
        reminder = Lit("RestReminderGold", new Color(.75f,.53f,.19f), .65f, .58f);
        var root = new GameObject("Stage 07 · In-flight object service reminders");
        var service = root.AddComponent<CabinServiceController>();
        service.cabin = cabin; service.session = cabin.session;
        service.placement = placement; service.surface = placement.surface;
        service.vrTrayAnchor = Anchor("VR virtual tray service position", cabin.cabinAnchor,
            new Vector3(0,.80f,.84f));
        service.mrFallbackAnchor = Anchor("MR explicitly virtual service position", cabin.cabinAnchor,
            new Vector3(0,1.02f,.95f));
        service.mealPrefabs = new[] {
            MealPrefab("Meal_Standard", 0), MealPrefab("Meal_Vegetarian", 1), MealPrefab("Meal_Light", 2)
        };
        service.drinkPrefabs = new[] {
            DrinkPrefab("Drink_Water", water), DrinkPrefab("Drink_Cola", cola), DrinkPrefab("Drink_Coffee", coffee)
        };
        service.restPrefab = RestPrefab();
        service.chimeSource = root.AddComponent<AudioSource>();
        service.chimeSource.playOnAwake = false; service.chimeSource.spatialBlend = 0f;

        var card = Canvas("Object-side service card", root.transform, new Vector2(500, 430), .00082f);
        var window = UI("Service glass · rounded and raised", card.transform, Vector2.zero, new Vector2(500,430), 0);
        window.AddComponent<Image>().material = glass;
        service.cardRoot = (RectTransform)card.transform;
        service.cardTitle = Text("Service title", window.transform, new Vector2(0,168),
            new Vector2(455,49), "机上服务  /  SERVICE", 25, Color.white);
        service.cardDetails = Text("Selected meal or drink details", window.transform, new Vector2(0,76),
            new Vector2(455,116), "", 19, new Color(.88f,.96f,1f));
        service.drinkButton = Button("Drink water", window.transform, new Vector2(-125,-50),
            new Vector2(220,53), "喝水", blue);
        service.restButton = Button("Acknowledge rest", window.transform, new Vector2(125,-50),
            new Vector2(220,53), "休息", blue);
        service.confirmMealButton = Button("Confirm selected meal", window.transform, new Vector2(0,-50),
            new Vector2(430,53), "确认本次餐食", gold);
        service.snoozeButton = Button("Remind later", window.transform, new Vector2(-125,-116),
            new Vector2(220,53), "稍后提醒", blue);
        service.skipButton = Button("Skip this reminder", window.transform, new Vector2(125,-116),
            new Vector2(220,53), "跳过本次", blue);
        service.disableButton = Button("Disable service reminders", window.transform, new Vector2(-125,-177),
            new Vector2(220,45), "关闭提醒", blue);
        service.closeButton = Button("Close service card", window.transform, new Vector2(125,-177),
            new Vector2(220,45), "收起面板", blue);
        service.cardStatus = Text("Placement statement", window.transform, new Vector2(0,-208),
            new Vector2(460,30), "", 14, new Color(.67f,.87f,1f));
        card.gameObject.SetActive(false);
        service.promptText = Text("Service prompt", cabin.hudRoot, new Vector2(0,-203),
            new Vector2(590,34), "机上服务将按偏好提醒", 17, new Color(.73f,.92f,1f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return ScenePath + " | 3 meals, 3 drinks, rest item, timed reminders and local service card";
    }

    static GameObject MealPrefab(string name, int variant)
    {
        var path = PrefabDir + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var root = new GameObject(name, typeof(ServiceItemInteract), typeof(BoxCollider));
        root.GetComponent<ServiceItemInteract>().kind = ServiceKind.Meal;
        var collider = root.GetComponent<BoxCollider>(); collider.center = new Vector3(0,.035f,0);
        collider.size = new Vector3(.28f,.10f,.21f);
        Cube("Meal tray", root.transform, new Vector3(0,.008f,0), new Vector3(.27f,.016f,.20f), metal);
        Cylinder("Porcelain plate", root.transform, new Vector3(0,.025f,0), .084f,.015f,ceramic);
        if (variant == 0)
        {
            Sphere("Rice", root.transform, new Vector3(-.038f,.041f,0), .042f,rice);
            Sphere("Roasted main", root.transform, new Vector3(.037f,.041f,-.015f), .037f,protein);
            Sphere("Vegetable side", root.transform, new Vector3(.035f,.045f,.045f), .025f,green);
        }
        else if (variant == 1)
        {
            Sphere("Leaf salad", root.transform, new Vector3(-.035f,.045f,0), .043f,salad);
            Sphere("Broccoli", root.transform, new Vector3(.034f,.044f,.024f), .034f,green);
            Sphere("Roasted pumpkin", root.transform, new Vector3(.037f,.040f,-.035f), .027f,soup);
        }
        else
        {
            Cylinder("Soup bowl", root.transform, new Vector3(-.034f,.041f,0), .043f,.033f,ceramic);
            Cylinder("Soup surface", root.transform, new Vector3(-.034f,.060f,0), .037f,.002f,soup);
            Sphere("Small salad", root.transform, new Vector3(.045f,.041f,0), .034f,salad);
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject DrinkPrefab(string name, Material liquid)
    {
        var path = PrefabDir + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var root = new GameObject(name, typeof(ServiceItemInteract), typeof(BoxCollider));
        root.GetComponent<ServiceItemInteract>().kind = ServiceKind.Drink;
        var collider = root.GetComponent<BoxCollider>(); collider.center = new Vector3(0,.052f,0);
        collider.size = new Vector3(.12f,.12f,.11f);
        Cylinder("Cup body", root.transform, new Vector3(0,.051f,0), .039f,.10f,ceramic);
        Cylinder("Selected drink surface", root.transform, new Vector3(0,.103f,0), .034f,.003f,liquid);
        Cube("Cup handle", root.transform, new Vector3(.047f,.057f,0), new Vector3(.018f,.045f,.024f),ceramic);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject RestPrefab()
    {
        const string path = PrefabDir + "Rest_Reminder.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var root = new GameObject("Rest_Reminder", typeof(ServiceItemInteract), typeof(BoxCollider));
        root.GetComponent<ServiceItemInteract>().kind = ServiceKind.Rest;
        var collider = root.GetComponent<BoxCollider>(); collider.center = new Vector3(0,.05f,0);
        collider.size = new Vector3(.11f,.11f,.11f);
        Cylinder("Clock base", root.transform, new Vector3(0,.014f,0), .048f,.018f,metal);
        Sphere("Gentle reminder bell", root.transform, new Vector3(0,.064f,0), .045f,reminder);
        Cylinder("Bell button", root.transform, new Vector3(0,.102f,0), .014f,.008f,ceramic);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static Material Lit(string name, Color color, float metallic, float smoothness)
    {
        var path = MaterialDir + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", color); material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static Transform Anchor(string name, Transform parent, Vector3 position)
    {
        var transform = new GameObject(name).transform;
        transform.SetParent(parent,false); transform.localPosition = position;
        return transform;
    }

    static void Cube(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
        go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static void Sphere(string name, Transform parent, Vector3 position, float radius, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name;
        go.transform.SetParent(parent,false);go.transform.localPosition=position;
        go.transform.localScale=Vector3.one*radius*2;
        go.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static void Cylinder(string name, Transform parent, Vector3 position, float radius, float height, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
        go.transform.SetParent(parent,false);go.transform.localPosition=position;
        go.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);
        go.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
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
        Text("Label",go.transform,Vector2.zero,size-new Vector2(12,4),content,18,Color.white);
        var collider=go.AddComponent<BoxCollider>();collider.isTrigger=true;
        collider.size=new Vector3(size.x,size.y,2);
        go.AddComponent<HandPressTarget>().button=button;
        return button;
    }
}

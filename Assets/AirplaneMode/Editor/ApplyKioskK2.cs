using System;
using System.IO;
using AirplaneMode.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ApplyKioskK2
{
    const string ModelDir = "Assets/AirplaneMode/Models/KioskK2/";
    const string MaterialDir = "Assets/AirplaneMode/Materials/KioskK2/";
    const string ModelPath = ModelDir + "K2_SelfCheckIn_Enhanced.fbx";

    public static string ApplyToActiveScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode before editing K2");
        var item = Array.Find(UnityEngine.Object.FindObjectsByType<SpatialMenuItem>(FindObjectsInactive.Include),
            candidate => candidate.kind == HomeObjectKind.CheckIn);
        if (item == null || item.menu?.placement == null) throw new InvalidOperationException("Check-in item missing");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) throw new InvalidOperationException("K2 FBX missing");
        Directory.CreateDirectory(MaterialDir);
        ConfigureTextures();
        var materialMap = CreateMaterials();

        if (item.modelRoot != null) Undo.DestroyObjectImmediate(item.modelRoot.gameObject);
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, item.transform);
        Undo.RegisterCreatedObjectUndo(visual, "Replace check-in kiosk with K2");
        visual.name = "K2SelfCheckInKiosk";
        if (visual.GetComponent<KioskLowerDissolve>() == null)
            visual.AddComponent<KioskLowerDissolve>();
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.Euler(0,180,0) * visual.transform.localRotation;
        item.modelRoot = visual.transform;
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name == "boarding-pass-mesh") { renderer.enabled = false; continue; }
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] != null && materialMap.TryGetValue(materials[i].name, out var replacement))
                    materials[i] = replacement;
            renderer.sharedMaterials = materials;
        }

        var collider = item.GetComponent<BoxCollider>();
        collider.center = new Vector3(0,.80f,0);
        collider.size = new Vector3(.60f,1.60f,.53f);
        item.snapDistance = .25f;
        var ticket = UnityEngine.Object.FindAnyObjectByType<AirplaneMode.Tickets.TicketPrintController>();
        if (ticket != null) ticket.kiosk = item;
        if (ticket != null && ticket.printerSlot != null && ticket.printerSlot.parent == item.transform)
        {
            ticket.printerSlot.localPosition = new Vector3(-.145f,.87f,-.31f);
            if (ticket.printerTray != null && ticket.printerTray.parent == item.transform)
                ticket.printerTray.localPosition = new Vector3(-.145f,.87f,-.45f);
        }
        var oldScreen = item.transform.Find("K2 live subscribed flight screen");
        if (oldScreen != null) Undo.DestroyObjectImmediate(oldScreen.gameObject);
        BuildLiveScreen(item);
        EditorUtility.SetDirty(item);
        if (ticket != null) EditorUtility.SetDirty(ticket);
        EditorSceneManager.SaveScene(item.gameObject.scene);
        AssetDatabase.SaveAssets();
        return "K2 installed | floor slot managed by DeskPlacementManager | 2K PBR + live flight screen";
    }

    static void ConfigureTextures()
    {
        var normal = AssetImporter.GetAtPath(ModelDir + "K2_micro_normal_2K.png") as TextureImporter;
        if (normal != null && normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
        var mask = AssetImporter.GetAtPath(ModelDir + "K2_metallic_smoothness_2K.png") as TextureImporter;
        if (mask != null && mask.sRGBTexture)
        {
            mask.sRGBTexture = false;
            mask.SaveAndReimport();
        }
    }

    static System.Collections.Generic.Dictionary<string,Material> CreateMaterials()
    {
        var shader = Shader.Find("AirplaneMode/Kiosk Lower Dissolve");
        if (shader == null) throw new InvalidOperationException("K2 dissolve shader missing");
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + "K2_micro_base_2K.png");
        var normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + "K2_micro_normal_2K.png");
        var metalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + "K2_metallic_smoothness_2K.png");
        if (baseMap == null || normalMap == null || metalMap == null)
            throw new InvalidOperationException("K2 texture import incomplete");
        var settings = new (string name, Color color, float metallic, float smoothness)[] {
            ("WarmIvoryShell",new Color(.74f,.77f,.79f),.04f,.52f),
            ("DarkRubber",new Color(.055f,.061f,.067f),0f,.30f),
            ("NavyPaintedMetal",new Color(.052f,.10f,.16f),.58f,.58f),
            ("BrushedSteel",new Color(.22f,.29f,.35f),.80f,.55f),
            ("OriginalScreenHiddenByLiveUI",new Color(.025f,.085f,.15f),.05f,.77f),
            ("IvoryTrim",new Color(.80f,.82f,.83f),.15f,.59f),
            ("DarkBase",new Color(.035f,.052f,.078f),.22f,.43f),
            ("ServiceDoorAlloy",new Color(.50f,.54f,.57f),.71f,.49f)
        };
        var result = new System.Collections.Generic.Dictionary<string,Material>();
        foreach (var setting in settings)
        {
            string name = "K2_" + setting.name;
            string path = MaterialDir + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material,path);
                material.SetTexture("_BaseMap",baseMap);
                material.SetColor("_BaseColor",setting.color);
                material.SetTexture("_BumpMap",normalMap);
                material.SetFloat("_BumpScale",.35f);
                material.EnableKeyword("_NORMALMAP");
                material.SetTexture("_MetallicGlossMap",metalMap);
                material.SetFloat("_Metallic",setting.metallic);
                material.SetFloat("_Smoothness",setting.smoothness);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (material.shader != shader) material.shader = shader;
            material.SetFloat("_DissolveEdgeWidth", .14f);
            result[name] = material;
        }
        return result;
    }

    static void BuildLiveScreen(SpatialMenuItem item)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/AirplaneMode/Fonts/NotoSansCJKsc-Regular.otf");
        if (font == null) throw new InvalidOperationException("CJK font missing");
        var go = new GameObject("K2 live subscribed flight screen",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(go,"Add K2 live flight screen");
        go.transform.SetParent(item.transform,false);
        go.transform.localPosition = new Vector3(0,1.332f,-.097f);
        go.transform.localRotation = Quaternion.Euler(0,180,0) * Quaternion.Euler(-30,0,0);
        go.transform.localScale = Vector3.one * .00086f;
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(410,280);
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var background = new GameObject("Dark screen surface",typeof(RectTransform),typeof(Image));
        background.transform.SetParent(go.transform,false);
        var panel = (RectTransform)background.transform;
        panel.sizeDelta = rect.sizeDelta;
        var image = background.GetComponent<Image>();
        image.color = new Color(.012f,.034f,.065f,1f);
        image.raycastTarget = false;
        var screen = go.AddComponent<KioskFlightScreen>();
        screen.session = UnityEngine.Object.FindAnyObjectByType<AirplaneMode.CheckIn.FlightSessionManager>();
        screen.flightCode = Label(panel,"Flight code",new Vector2(-10,101),new Vector2(360,49),32,font,TextAnchor.MiddleLeft);
        screen.airline = Label(panel,"Airline",new Vector2(-10,65),new Vector2(360,34),19,font,TextAnchor.MiddleLeft);
        screen.departure = Label(panel,"Departure",new Vector2(-107,25),new Vector2(170,37),22,font,TextAnchor.MiddleLeft);
        screen.arrival = Label(panel,"Arrival",new Vector2(105,25),new Vector2(170,37),22,font,TextAnchor.MiddleLeft);
        Label(panel,"Route arrow",new Vector2(0,25),new Vector2(42,37),24,font,TextAnchor.MiddleCenter).text="→";
        screen.departureTime = Label(panel,"Departure UTC",new Vector2(-102,-17),new Vector2(180,32),16,font,TextAnchor.MiddleLeft);
        screen.arrivalTime = Label(panel,"Arrival UTC",new Vector2(102,-17),new Vector2(180,32),16,font,TextAnchor.MiddleLeft);
        screen.seat = Label(panel,"Seat region",new Vector2(-10,-61),new Vector2(360,32),17,font,TextAnchor.MiddleLeft);
        screen.status = Label(panel,"Subscription status",new Vector2(-10,-105),new Vector2(360,31),17,font,TextAnchor.MiddleLeft);
        screen.Refresh(true);
    }

    static Text Label(Transform parent,string name,Vector2 position,Vector2 size,int fontSize,Font font,TextAnchor alignment)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Text));
        go.transform.SetParent(parent,false);
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition=position; rect.sizeDelta=size;
        var text=go.GetComponent<Text>();
        text.font=font; text.fontSize=fontSize; text.alignment=alignment;
        text.color=new Color(.85f,.95f,1f,1f);
        text.raycastTarget=false;
        return text;
    }
}

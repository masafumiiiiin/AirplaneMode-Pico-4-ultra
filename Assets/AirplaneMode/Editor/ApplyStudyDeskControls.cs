using System;
using System.IO;
using AirplaneMode.Cabin;
using AirplaneMode.Home;
using AirplaneMode.RoomSetup;
using AirplaneMode.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class ApplyStudyDeskControls
{
    const string SpritePath="Assets/AirplaneMode/Textures/UI/StudyControlCircle.png";
    const string MaterialPath="Assets/AirplaneMode/Materials/DigitalTwin/StudyCircleControl.mat";

    public static string ApplyToActiveScene()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Leave Play Mode first");
        var existing=GameObject.Find("StudyDeskControls");
        if(existing!=null)return "StudyDeskControls already installed";
        var cabin=UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>(FindObjectsInactive.Include);
        var home=UnityEngine.Object.FindAnyObjectByType<SpatialObjectMenu>(FindObjectsInactive.Include);
        var surface=UnityEngine.Object.FindAnyObjectByType<RoomSurfaceProvider>(FindObjectsInactive.Include);
        if(cabin?.service==null || home==null || surface==null)throw new InvalidOperationException("Study bindings missing");
        var sprite=CircleSprite();
        var material=RoundMaterial(cabin.mealButton?.image?.material);
        var font=cabin.routeText.font;
        var root=new GameObject("StudyDeskControls",typeof(StudyDeskControls));
        Undo.RegisterCreatedObjectUndo(root,"Add study desk controls");
        var controller=root.GetComponent<StudyDeskControls>();
        controller.cabin=cabin;controller.home=home;controller.surface=surface;

        var dock=Canvas("CabinControlsCanvas",root.transform,new Vector2(190,92),.0007f);
        dock.transform.SetPositionAndRotation(surface.virtualDeskCenter+new Vector3(0,.025f,-.315f),
            Quaternion.Euler(-90f,0,0));
        controller.dockCanvas=dock;
        controller.hudButton=RoundButton(dock.transform,"Cabin HUD toggle","▣",new Vector2(-48,0),sprite,material,font);
        controller.modelsButton=RoundButton(dock.transform,"Study models toggle","◈",new Vector2(48,0),sprite,material,font);

        var meal=Canvas("Movable meal placement disc",root.transform,new Vector2(180,180),.0007f);
        meal.transform.SetPositionAndRotation(surface.virtualDeskCenter+new Vector3(.24f,.026f,-.14f),
            Quaternion.Euler(-90f,0,0));
        var image=meal.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite=sprite;image.material=material;image.color=Color.white;image.raycastTarget=true;
        Text(meal.transform,"Meal placement icon","✚",Vector2.zero,new Vector2(115,115),64,font);
        var collider=meal.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(180,180,5);
        var body=meal.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
        meal.gameObject.AddComponent<XRGrabInteractable>();
        meal.gameObject.AddComponent<MealPlacementDisc>().surface=surface;
        controller.mealCanvas=meal;
        cabin.service.mealSpawnAnchor=meal.transform;
        EditorUtility.SetDirty(cabin.service);
        EditorSceneManager.SaveScene(root.scene);
        AssetDatabase.SaveAssets();
        return "Desk edge HUD/model controls and draggable meal placement disc installed";
    }

    static Canvas Canvas(string name,Transform parent,Vector2 size,float scale)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.sizeDelta=size;rect.localScale=Vector3.one*scale;
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit=16;
        return canvas;
    }

    static Button RoundButton(Transform parent,string name,string glyph,Vector2 position,
        Sprite sprite,Material material,Font font)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(Button));
        go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.sizeDelta=new Vector2(76,76);rect.anchoredPosition=position;
        var image=go.GetComponent<UnityEngine.UI.Image>();image.sprite=sprite;image.material=material;
        var button=go.GetComponent<Button>();
        Text(go.transform,"Icon",glyph,Vector2.zero,new Vector2(66,66),41,font);
        var collider=go.AddComponent<BoxCollider>();collider.size=new Vector3(76,76,4);
        go.AddComponent<HandPressTarget>().button=button;
        return button;
    }

    static void Text(Transform parent,string name,string value,Vector2 pos,Vector2 size,int fontSize,Font font)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Text));
        go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.anchoredPosition=pos;rect.sizeDelta=size;
        var text=go.GetComponent<UnityEngine.UI.Text>();text.text=value;text.font=font;
        text.fontSize=fontSize;text.alignment=TextAnchor.MiddleCenter;
        text.color=new Color(.86f,.96f,1f);text.raycastTarget=false;
    }

    static Material RoundMaterial(Material source)
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if(material!=null)return material;
        if(source==null)throw new InvalidOperationException("Digital twin button material missing");
        material=new Material(source){name="Study circle control"};
        if(material.HasProperty("_Aspect"))material.SetFloat("_Aspect",1f);
        if(material.HasProperty("_Radius"))material.SetFloat("_Radius",.5f);
        AssetDatabase.CreateAsset(material,MaterialPath);
        return material;
    }

    static Sprite CircleSprite()
    {
        if(!File.Exists(SpritePath))
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SpritePath));
            const int size=128;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float radius=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(size*.5f,size*.5f));
                byte alpha=(byte)Mathf.RoundToInt(Mathf.Clamp01((size*.5f-radius)*.9f)*255f);
                pixels[y*size+x]=new Color32(255,255,255,alpha);
            }
            texture.SetPixels32(pixels);texture.Apply();
            File.WriteAllBytes(SpritePath,texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SpritePath);
        }
        var importer=(TextureImporter)AssetImporter.GetAtPath(SpritePath);
        if(importer.textureType!=TextureImporterType.Sprite)
        {importer.textureType=TextureImporterType.Sprite;importer.mipmapEnabled=false;importer.SaveAndReimport();}
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }
}

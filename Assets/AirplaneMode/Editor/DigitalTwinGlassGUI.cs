using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Material Inspector for unlimited user-added radial circles, saved beside each glass material.</summary>
public sealed class DigitalTwinGlassGUI : ShaderGUI
{
    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        base.OnGUI(materialEditor,properties);
        if(materialEditor.target is not Material material)return;
        string path=AssetDatabase.GetAssetPath(material);
        if(string.IsNullOrEmpty(path)||!path.EndsWith(".mat"))
        {
            EditorGUILayout.HelpBox("请先将材质保存为 .mat 资产，再添加渐变圆。 / Save this material as a .mat asset first.",MessageType.Info);
            return;
        }
        string stem=path.Substring(0,path.Length-4);
        string profilePath=stem+".gradients.asset";
        var profile=AssetDatabase.LoadAssetAtPath<DigitalTwinMaterialGradientProfile>(profilePath);
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("材质渐变圆 / Material gradient circles",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("在这里直接添加圆形渐变。每个圆归属面板或边框，材质会直接采样烘焙纹理。现有材质参数不会重置。 / Add circles here; the material shader samples their baked data.",MessageType.None);

        EditorGUILayout.BeginHorizontal();
        if(GUILayout.Button("+ 面板圆 / Panel circle"))Add(material,profilePath,profile,false);
        if(GUILayout.Button("+ 边框圆 / Border circle"))Add(material,profilePath,profile,true);
        if(GUILayout.Button("+ 边框多色 / Edge colors"))EnableEdgeGradient(material,profilePath,profile);
        EditorGUILayout.EndHorizontal();
        profile=AssetDatabase.LoadAssetAtPath<DigitalTwinMaterialGradientProfile>(profilePath);
        if(profile==null)return;

        int remove=-1;
        EditorGUI.BeginChangeCheck();
        Undo.RecordObject(profile,"Edit glass material circles");
        profile.overrideEdgeGradient=EditorGUILayout.Toggle("多色边框 / Multi-stop edge",profile.overrideEdgeGradient);
        if(profile.overrideEdgeGradient)
            profile.edgeGradient=EditorGUILayout.GradientField("边框色标 / Edge color stops",profile.edgeGradient);
        for(int i=0;i<profile.circles.Count;i++)
        {
            var circle=profile.circles[i];
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField((i+1)+" · "+(circle.border?"边框 / Border":"面板 / Panel"),EditorStyles.boldLabel);
            if(GUILayout.Button("删除 / Remove",GUILayout.Width(105)))remove=i;
            EditorGUILayout.EndHorizontal();
            circle.border=EditorGUILayout.Popup("作用区域 / Area",circle.border?1:0,new[]{"面板 / Panel","边框 / Border"})==1;
            circle.color=EditorGUILayout.ColorField("颜色与透明度 / Color and alpha",circle.color);
            circle.brightness=EditorGUILayout.Slider("亮度 / Brightness",circle.brightness,0,8);
            circle.center=EditorGUILayout.Vector2Field("圆心 UV / Center UV",circle.center);
            circle.spreadX=EditorGUILayout.Slider("横向扩散 / Spread X",circle.spreadX,.01f,2);
            circle.spreadY=EditorGUILayout.Slider("纵向扩散 / Spread Y",circle.spreadY,.01f,2);
            EditorGUILayout.EndVertical();
        }
        bool changed=EditorGUI.EndChangeCheck();
        if(remove>=0){profile.circles.RemoveAt(remove);changed=true;}
        if(changed)
        {
            EditorUtility.SetDirty(profile);
            Bake(material,profile,stem);
        }
    }

    static void Add(Material material,string path,DigitalTwinMaterialGradientProfile profile,bool border)
    {
        if(profile==null)
        {
            profile=ScriptableObject.CreateInstance<DigitalTwinMaterialGradientProfile>();
            AssetDatabase.CreateAsset(profile,path);
        }
        Undo.RecordObject(profile,"Add glass material circle");
        profile.circles.Add(new DigitalTwinMaterialGradientProfile.Circle{border=border});
        EditorUtility.SetDirty(profile);
        Bake(material,profile,path.Substring(0,path.Length-".gradients.asset".Length));
    }

    static void EnableEdgeGradient(Material material,string path,DigitalTwinMaterialGradientProfile profile)
    {
        if(profile==null)
        {
            profile=ScriptableObject.CreateInstance<DigitalTwinMaterialGradientProfile>();
            AssetDatabase.CreateAsset(profile,path);
        }
        Undo.RecordObject(profile,"Enable material edge gradient");
        if(!profile.overrideEdgeGradient)
        {
            var a=material.GetColor("_EdgeGradientStart");
            var b=material.GetColor("_EdgeGradientEnd");
            profile.edgeGradient.SetKeys(new[]{new GradientColorKey(a,0),new GradientColorKey(b,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
        }
        profile.overrideEdgeGradient=true;
        EditorUtility.SetDirty(profile);
        Bake(material,profile,path.Substring(0,path.Length-".gradients.asset".Length));
    }

    public static void Bake(Material material,DigitalTwinMaterialGradientProfile profile,string stem)
    {
        int count=profile.circles.Count;
        int width=Mathf.Max(1,count);
        string texturePath=stem+".circles.asset";
        var texture=profile.bakedTexture!=null ? profile.bakedTexture :
            AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if(texture==null)
        {
            texture=new Texture2D(width,3,TextureFormat.RGBA32,false,true)
            {name=Path.GetFileNameWithoutExtension(stem)+" circles",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            AssetDatabase.CreateAsset(texture,texturePath);
        }
        else if(texture.width!=width||texture.height!=3)
            texture.Reinitialize(width,3,TextureFormat.RGBA32,false);
        texture.filterMode=FilterMode.Point;
        texture.wrapMode=TextureWrapMode.Clamp;
        for(int x=0;x<width;x++)
        {
            var circle=x<count?profile.circles[x]:null;
            texture.SetPixel(x,0,circle==null?Color.clear:circle.color);
            texture.SetPixel(x,1,circle==null?Color.clear:new Color(
                Mathf.Clamp01(circle.center.x),Mathf.Clamp01(circle.center.y),
                Mathf.Clamp(circle.spreadX*.5f,0,1),Mathf.Clamp(circle.spreadY*.5f,0,1)));
            texture.SetPixel(x,2,circle==null?Color.clear:new Color(
                Mathf.Clamp01(circle.brightness/8f),circle.border?1:0,0,1));
        }
        texture.Apply(false);
        profile.bakedTexture=texture;
        material.SetTexture("_ExtraCircles",texture);
        material.SetFloat("_ExtraCircleCount",count);
        if(profile.overrideEdgeGradient)
        {
            string edgePath=stem+".edge-gradient.asset";
            var edge=profile.edgeGradientTexture!=null?profile.edgeGradientTexture:
                AssetDatabase.LoadAssetAtPath<Texture2D>(edgePath);
            if(edge==null)
            {
                edge=new Texture2D(256,1,TextureFormat.RGBA32,false,true)
                {name=Path.GetFileNameWithoutExtension(stem)+" edge gradient",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                AssetDatabase.CreateAsset(edge,edgePath);
            }
            for(int x=0;x<256;x++)edge.SetPixel(x,0,profile.edgeGradient.Evaluate(x/255f));
            edge.Apply(false);
            profile.edgeGradientTexture=edge;
            material.SetTexture("_EdgeGradientTex",edge);
            material.SetFloat("_EdgeGradientTextureEnabled",1);
            EditorUtility.SetDirty(edge);
        }
        else material.SetFloat("_EdgeGradientTextureEnabled",0);
        EditorUtility.SetDirty(texture);
        EditorUtility.SetDirty(profile);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
    }
}

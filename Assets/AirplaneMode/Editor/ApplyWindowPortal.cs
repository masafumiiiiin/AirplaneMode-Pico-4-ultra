using System;
using System.Collections.Generic;
using System.IO;
using AirplaneMode.Cabin;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ApplyWindowPortal
{
    const string MeshDir="Assets/AirplaneMode/Meshes/WindowPortal/";
    const string MatDir="Assets/AirplaneMode/Materials/WindowPortal/";

    public static string ApplyToActiveScene()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Leave Play Mode first");
        var cabin=UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>(FindObjectsInactive.Include);
        if(cabin?.mrWindow==null)throw new InvalidOperationException("MR window missing");
        if(cabin.mrWindow.Find("3D window world · stencil equal")!=null)
            return "3D portal already installed";
        Directory.CreateDirectory(MeshDir);
        Directory.CreateDirectory(MatDir);
        var shader=Shader.Find("AirplaneMode/WindowPortalWorld");
        var writerShader=Shader.Find("AirplaneMode/WindowPortalAperture");
        if(shader==null || writerShader==null)throw new InvalidOperationException("Portal shaders missing");
        var writer=Material("Oval stencil writer",writerShader,Color.clear,0,2990);
        var skyMat=Material("3D sky dome",shader,new Color(.35f,.62f,.96f,1),0,3000);
        var sunMat=Material("Sky sun",shader,new Color(1f,.82f,.5f,.86f),0,3004);
        var farCloudMat=Material("Far clouds",shader,new Color(.85f,.91f,1f,.78f),.45f,3010);
        var groundMat=Material("Airport ground",shader,new Color(.25f,.34f,.42f,1f),.8f,3015);
        var nearCloudMat=Material("Near clouds",shader,new Color(.88f,.94f,1f,.85f),.65f,3020);
        var wingMat=Material("Aircraft wing",shader,new Color(.69f,.77f,.85f,1f),.85f,3030);
        var aperture=cabin.mrWindow.Find("Progress-driven sunset sky and wing");
        if(aperture==null)throw new InvalidOperationException("Original sky surface missing");
        aperture.name="Oval MR aperture · stencil 3";
        aperture.GetComponent<MeshFilter>().sharedMesh=EllipseMesh();
        aperture.GetComponent<MeshRenderer>().sharedMaterial=writer;

        var root=new GameObject("3D window world · stencil equal").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Add 3D window world");
        root.SetParent(cabin.mrWindow,false);
        root.localPosition=Vector3.zero;
        var sky=Sphere(root,"Sky dome · deep 3D",new Vector3(0,0,10),new Vector3(34,34,34),skyMat);
        var sun=Sphere(root,"Sun at virtual local time",new Vector3(.8f,1,9),Vector3.one*1.1f,sunMat);
        var far=new GameObject("Far cloud layer · 8 m").transform;
        far.SetParent(root,false);
        var near=new GameObject("Near cloud layer · 3 m").transform;
        near.SetParent(root,false);
        var cloudRenderers=new List<Renderer>();
        CloudBank(far,farCloudMat,cloudRenderers,8f,1.5f,.25f);
        CloudBank(near,nearCloudMat,cloudRenderers,3.2f,1.1f,-.1f);
        // City scenery provides the ground; legacy placeholder terrain would occlude it.
        var wing=new GameObject("Near aircraft wing · parallax").transform;
        wing.SetParent(root,false);
        wing.localPosition=new Vector3(-.12f,-.27f,1.2f);
        var approvedWing=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AirplaneMode/Models/ApprovedWings/ApprovedWingPortal.prefab");
        if(approvedWing!=null)
        {
            var wingModel=(GameObject)PrefabUtility.InstantiatePrefab(approvedWing);
            wingModel.transform.SetParent(wing,false);
        }
        else
        {
            var wingPart=new GameObject("Tapered wing mesh",typeof(MeshFilter),typeof(MeshRenderer));
            wingPart.transform.SetParent(wing,false);
            wingPart.GetComponent<MeshFilter>().sharedMesh=WingMesh();
            wingPart.GetComponent<MeshRenderer>().sharedMaterial=wingMat;
        }
        var controller=root.gameObject.AddComponent<WindowPortalSkyController>();
        controller.cabin=cabin;controller.session=cabin.session;
        controller.sky=sky;controller.sun=sun;controller.clouds=cloudRenderers.ToArray();
        controller.nearClouds=near;controller.farClouds=far;controller.runway=null;controller.wing=wing;
        EditorSceneManager.SaveScene(cabin.gameObject.scene);
        AssetDatabase.SaveAssets();
        return "Oval stencil aperture and multi-depth sky, clouds, wing installed";
    }

    static Material Material(string name,Shader shader,Color color,float shading,int queue)
    {
        string path=MatDir+name.Replace(' ','_')+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material!=null)return material;
        material=new Material(shader){name=name,renderQueue=queue};
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);
        if(material.HasProperty("_Shading"))material.SetFloat("_Shading",shading);
        if(material.HasProperty("_SoftEdge"))material.SetFloat("_SoftEdge",name.Contains("cloud",StringComparison.OrdinalIgnoreCase)?.65f:0f);
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static Mesh EllipseMesh()
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir+"OvalAperture.asset");
        if(mesh!=null)return mesh;
        const int n=64;
        var vertices=new Vector3[n+1];var uv=new Vector2[n+1];var triangles=new int[n*3];
        vertices[0]=Vector3.zero;uv[0]=new Vector2(.5f,.5f);
        for(int i=0;i<n;i++)
        {
            float angle=i*2f*Mathf.PI/n;
            vertices[i+1]=new Vector3(Mathf.Cos(angle)*.5f,Mathf.Sin(angle)*.5f,0);
            uv[i+1]=new Vector2(vertices[i+1].x+.5f,vertices[i+1].y+.5f);
            triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=(i+1)%n+1;
        }
        mesh=new Mesh{name="Oval MR portal aperture",vertices=vertices,uv=uv,triangles=triangles};
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh,MeshDir+"OvalAperture.asset");
        return mesh;
    }

    static Mesh WingMesh()
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir+"TaperedWing.asset");
        if(mesh!=null)return mesh;
        var vertices=new[]{
            new Vector3(-.65f,0,0),new Vector3(.22f,0,0),new Vector3(.56f,.08f,2.5f),new Vector3(-.13f,.04f,2.5f),
            new Vector3(-.65f,-.035f,0),new Vector3(.22f,-.035f,0),new Vector3(.56f,.045f,2.5f),new Vector3(-.13f,.005f,2.5f)};
        var triangles=new[]{0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7};
        mesh=new Mesh{name="Aircraft tapered wing",vertices=vertices,triangles=triangles};
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh,MeshDir+"TaperedWing.asset");
        return mesh;
    }

    static Renderer Sphere(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=scale;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        return renderer;
    }

    static Renderer Cube(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=scale;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        return renderer;
    }

    static void CloudBank(Transform parent,Material material,List<Renderer> result,float depth,float width,float height)
    {
        for(int group=0;group<3;group++)
        {
            float x=(group-1)*width;
            float z=depth+group*.38f;
            for(int puff=0;puff<4;puff++)
            {
                float offset=(puff-1.5f)*.31f;
                var renderer=Sphere(parent,"Volumetric cloud puff "+group+"/"+puff,
                    new Vector3(x+offset,height+Mathf.Sin((group+puff)*1.8f)*.16f,z+offset*.2f),
                    new Vector3(.72f,.32f,.48f)*(depth/4f),material);
                result.Add(renderer);
            }
        }
    }
}

using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AirplaneMode.EditorTools
{
 public static class BuildWindowWeatherMesh
 {
  [MenuItem("Tools/Airplane Mode/Rebuild weather glass from W1 aperture")]
  public static void Rebuild()
  {
   var a=Object.FindAnyObjectByType<AirplaneMode.Cabin.FlightWindowAtmosphere>(FindObjectsInactive.Include);
   if(a==null)throw new System.InvalidOperationException("Window atmosphere missing");
   var source=a.cabin.mrWindow.GetComponentsInChildren<MeshFilter>(true).First(f=>f.sharedMesh!=null&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().sharedMaterials.Any(m=>m!=null&&m.shader.name=="AirplaneMode/WindowPortalAperture"));
   var original=source.sharedMesh;var mesh=new Mesh{name="W1 weather glass"};mesh.indexFormat=original.indexFormat;mesh.vertices=original.vertices;mesh.triangles=original.triangles;
   if(original.normals.Length==mesh.vertexCount)mesh.normals=original.normals;else mesh.RecalculateNormals();mesh.RecalculateBounds();
   var bounds=mesh.bounds;var uv=new Vector2[mesh.vertexCount];var vertices=mesh.vertices;
   int thin=bounds.size.x<bounds.size.y?(bounds.size.x<bounds.size.z?0:2):(bounds.size.y<bounds.size.z?1:2);
   int vertical=thin==1?2:1,horizontal=3-thin-vertical;
   for(int i=0;i<uv.Length;i++)uv[i]=new Vector2((vertices[i][horizontal]-bounds.min[horizontal])/Mathf.Max(.0001f,bounds.size[horizontal]),(vertices[i][vertical]-bounds.min[vertical])/Mathf.Max(.0001f,bounds.size[vertical]));
   mesh.uv=uv;mesh.UploadMeshData(false);
   const string path="Assets/AirplaneMode/Models/GeneratedWindowGlass.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(existing==null){AssetDatabase.CreateAsset(mesh,path);existing=mesh;}else{EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);}
   var weather=a.GetComponent<AirplaneMode.Cabin.FlightWindowGlassWeather>();weather.glassMesh=existing;EditorUtility.SetDirty(weather);EditorUtility.SetDirty(existing);AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.SaveScene(a.gameObject.scene);
  }
 }
}

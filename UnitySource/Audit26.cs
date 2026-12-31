using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
public static class Audit26 {
 [Serializable] public class Entry {public int id;public string prefab;}
 [Serializable] public class Data {public Entry[] eligibleCharacters;}
 public static void Build(){Run();BuildWeb.Build();}
 public static void Run(){
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var cam=new GameObject("cam").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=2.6f;
  cam.transform.position=new Vector3(0,2.1f,10);cam.transform.LookAt(new Vector3(0,2.1f,0));cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.22f,.24f,.29f);
  var light=new GameObject("light").AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(40,150,0);
  var rt=new RenderTexture(134,160,24);cam.targetTexture=rt;
  var img=new Texture2D(134*8,160*6,TextureFormat.RGB24,false);
  int i=0;
  using(var file=new StreamWriter("size26.csv"))
  foreach(var c in JsonUtility.FromJson<Data>(Resources.Load<TextAsset>("offline_character_pool").text).eligibleCharacters){
   var go=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Units/"+c.prefab));go.transform.position=Vector3.zero;
   var anim=go.GetComponentInChildren<Animation>(true);
   var state=anim["idle"]??anim["wait"];state.clip.SampleAnimation(anim.gameObject,.25f);
   var meshes=go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
   var all=go.GetComponentsInChildren<Transform>(true);
   var head=all.FirstOrDefault(t=>t.name.EndsWith(" Head"));
   var pelvis=all.FirstOrDefault(t=>t.name.EndsWith(" Pelvis"));
   Bounds b=new Bounds(Vector3.zero,Vector3.zero);
   foreach(var m in meshes.Where(r=>r.enabled&&r.gameObject.activeInHierarchy)){
    if(m.sharedMesh==null||m.sharedMaterials.Any(mat=>mat==null||mat.shader==null))throw new Exception(c.prefab);
    var mesh=new Mesh();m.BakeMesh(mesh);foreach(var v in mesh.vertices)b.Encapsulate(m.transform.TransformPoint(v));UnityEngine.Object.DestroyImmediate(mesh);
   }
   file.WriteLine($"{c.id},{head?.position.y:F2},{pelvis?.position.y:F2},{b.max.y:F2},{b.min.y:F2},{b.size.x:F2},{go.transform.localScale.x:F2}");
   cam.Render();RenderTexture.active=rt;img.ReadPixels(new Rect(0,0,134,160),i%8*134,(5-i/8)*160);RenderTexture.active=null;
   var prev=cam.orthographicSize;
   cam.backgroundColor=Color.clear;
   var card=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32);
   cam.targetTexture=card;cam.orthographicSize=Mathf.Max(b.size.x,b.size.y)*.56f;
   cam.transform.position=new Vector3(b.center.x,b.center.y,10);
   cam.Render();RenderTexture.active=card;
   var thumb=new Texture2D(256,256,TextureFormat.RGBA32,false);
   thumb.ReadPixels(new Rect(0,0,256,256),0,0);thumb.Apply();
   File.WriteAllBytes("WebSite/portraits/"+c.id+".png",thumb.EncodeToPNG());
   RenderTexture.active=null;cam.targetTexture=rt;cam.orthographicSize=prev;cam.transform.position=new Vector3(0,2.1f,10);
   cam.backgroundColor=new Color(.22f,.24f,.29f);
   UnityEngine.Object.DestroyImmediate(thumb);UnityEngine.Object.DestroyImmediate(card);
   i++;UnityEngine.Object.DestroyImmediate(go);
  }
  img.Apply();File.WriteAllBytes("roster26.png",img.EncodeToPNG());
 }
}

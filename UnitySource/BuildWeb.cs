using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildWeb
{
    static GameObject[] ImportArena(Scene destination,string name){
        var scene=EditorSceneManager.OpenScene("Assets/Arena27/BG/unity/PvP/"+name+".unity",OpenSceneMode.Additive);
        var roots=System.Array.FindAll(scene.GetRootGameObjects(),r=>r.activeSelf);
        var nav=roots.SelectMany(o=>o.GetComponentsInChildren<MeshFilter>(true)).First(m=>m.name.ToLower()=="navi");
        var center=nav.transform.TransformPoint(nav.sharedMesh.bounds.center);
        var materials=new System.Collections.Generic.Dictionary<Material,Material>();
        var parent=new GameObject(name+"_Stage");
        SceneManager.MoveGameObjectToScene(parent,scene);
        foreach(var root in roots){
            foreach(var animator in root.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            foreach(var l in root.GetComponentsInChildren<Light>(true)) l.enabled=false;
            foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
                if(r.transform==nav.transform||r is ParticleSystemRenderer||r.name.Contains("NoneLight")||r.name.ToLower().Contains("collision")){
                    r.enabled=false;continue;
                }
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++){
                    var original=mats[i];if(!original)continue;
                    if(!materials.TryGetValue(original,out var mat)){
                        var serialized=new SerializedObject(original);
                        var list=serialized.FindProperty("m_SavedProperties.m_TexEnvs");
                        Texture tex=null;
                        for(int j=0;j<list.arraySize;j++){
                            var pair=list.GetArrayElementAtIndex(j);
                            var value=pair.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                            if(value&&(!tex||pair.FindPropertyRelative("first").stringValue=="_MainTex"))tex=value;
                        }
                        mat=new Material(Shader.Find("Unlit/Transparent Cutout"));
                        mat.mainTexture=tex;mat.SetFloat("_Cutoff",.25f);
                        AssetDatabase.CreateAsset(mat,"Assets/Arena27/"+name+"_"+materials.Count+".mat");
                        materials.Add(original,mat);
                    }
                    mats[i]=mat;
                }
                r.sharedMaterials=mats;
            }
            root.transform.SetParent(parent.transform,false);
        }
        parent.transform.position=-center*.72f+new Vector3(0,-3.7845564f,0);
        parent.transform.localScale=Vector3.one*.72f;
        parent.SetActive(false);
        SceneManager.MergeScenes(scene,destination);
        return new[]{parent};
    }

    public static void Build()
    {
        const string scenePath = "Assets/Scenes/Defense.unity";
        const string buildPath = "C:/mon/tower_defense_web/WebBuild";

        Directory.CreateDirectory("Assets/Scenes");
        Scene scene = EditorSceneManager.OpenScene("Assets/Arena/BG/unity/PvP/Pvp_Guild_A01.unity");
        foreach(var map in scene.GetRootGameObjects()){
            const float mapScale=.71f;
            map.transform.position=(map.transform.position-new Vector3(0,.13399887f,-12.135408f))*mapScale;
            map.transform.localScale*=mapScale;
        }
        var guild=System.Array.FindAll(scene.GetRootGameObjects(),o=>o.activeSelf);
        Scene circle=EditorSceneManager.OpenScene("Assets/Arena/BG/unity/PvP/Team_PVP_A02.unity",OpenSceneMode.Additive);
        var round=System.Array.FindAll(circle.GetRootGameObjects(),o=>o.activeSelf);
        foreach(var item in round)item.SetActive(false);
        SceneManager.MergeScenes(circle,scene);
        SceneManager.SetActiveScene(scene);
        GameObject root = new GameObject("DefenseGame");
        var game=root.AddComponent<DefenseGame>();
        game.guildRoots=guild;
        game.roundRoots=round;
        game.gardenRoots=ImportArena(scene,"pvp_Arena_A01");
        game.goldRoots=ImportArena(scene,"PVP_BurningForest_A01");
        game.forestRoots=ImportArena(scene,"Pvp_Dark_01");
        SceneManager.SetActiveScene(scene);
        foreach(var go in scene.GetRootGameObjects()){
            foreach(var camera in go.GetComponentsInChildren<Camera>(true))camera.enabled=false;
            foreach(var t in go.GetComponentsInChildren<Transform>(true))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }
        var mat=new Material(Shader.Find("Sprites/Default"));
        AssetDatabase.CreateAsset(mat,"Assets/Resources/Field.mat");
        EditorSceneManager.SaveScene(scene, scenePath);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        PlayerSettings.companyName = "YeNa-929";
        PlayerSettings.productName = "TeamDuel46";
        PlayerSettings.defaultWebScreenWidth = 1600;
        PlayerSettings.defaultWebScreenHeight = 900;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.WebGL, ScriptingImplementation.IL2CPP);

        Directory.CreateDirectory(buildPath);
        BuildPlayerOptions options = new BuildPlayerOptions();
        options.scenes = new[] { scenePath };
        options.locationPathName = Path.Combine(buildPath, "index.html");
        options.target = BuildTarget.WebGL;
        options.options = BuildOptions.None;
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("WebGL build failed: " + report.summary.result + " errors=" + report.summary.totalErrors);
        Debug.Log("WebGL build ready: " + report.summary.totalSize + " bytes at " + buildPath);
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildWeb
{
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

// [INPUT]: 启用场景和两组关卡验证。
// [OUTPUT]: 准备场景、验证与平台构建。
// [POS]: 编辑器中的BloomBuild。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
public static class BloomBuild {
    const string Entry="Assets/SatinBloom.unity";
    [MenuItem("Satin Bloom/Prepare game scene")]
    public static void Setup(){
        if(!File.Exists(Entry)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Portrait Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            camera.backgroundColor=new Color32(9,29,46,255);camera.clearFlags=CameraClearFlags.SolidColor;
            camera.orthographic=true;camera.cullingMask=0;
            new GameObject("Satin Bloom",typeof(SatinBloom.BloomGame));
            EditorSceneManager.SaveScene(scene,Entry);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Entry,true)};
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Satin Bloom/Verify all levels")]
    public static void Verify(){BloomChecks.Check(); SlotChecks.Verify();}
    public static void Windows(){
        if(!Application.isBatchMode || Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true" ||
           Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted")
            throw new BuildFailedException("Windows builds require GitHub-hosted Actions.");
        Setup();Verify();
        var dir=Environment.GetEnvironmentVariable("BLOOM_BUILD_DIR");
        Build(BuildTarget.StandaloneWindows64,Path.Combine(string.IsNullOrEmpty(dir)?"Builds":dir,"Windows/SatinBloom.exe"));
    }

    internal static void BuildAndroid(string output,bool bundle){
        EditorUserBuildSettings.buildAppBundle=bundle;
        PlayerSettings.Android.splitApplicationBinary=bundle;
        Build(BuildTarget.Android,Path.Combine(output,bundle?"release.aab":"release.apk"));
    }

    static void Build(BuildTarget target,string path){
        string dest=Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{Entry},locationPathName=dest,target=target,options=BuildOptions.None
        });
        if(report==null || report.summary.result!=BuildResult.Succeeded || !File.Exists(dest))
            throw new BuildFailedException("Missing or unsuccessful build: "+dest);
        Debug.Log("BLOOM BUILD PASS "+dest);
    }
}

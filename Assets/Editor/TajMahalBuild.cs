using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class TajMahalBuild
{
    [MenuItem("Taj Mahal/Build Windows x64")]
    public static void BuildFromMenu() => BuildWindows64();

    [MenuItem("Taj Mahal/Bake lighting")]
    public static void BakeLighting()
    {
        Lightmapping.Bake();
        Debug.Log("LIGHTING BAKE: " + (Lightmapping.lightingDataAsset ? Lightmapping.lightingDataAsset.name : "no lighting data asset was produced"));
    }

    [MenuItem("Taj Mahal/Validate project")]
    public static void Validate()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/TajMahal.unity",OpenSceneMode.Single);
        int renderers=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
        int cameras=Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length;
        int colliders=Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;
        int particles=Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length;
        Debug.Log($"VALIDATION: scene={scene.path}; renderers={renderers}; cameras={cameras}; colliders={colliders}; particles={particles}; URP={GraphicsSettings.currentRenderPipeline != null}; buildScenes={EditorBuildSettings.scenes.Length}");
        if(renderers<20 || cameras<1 || colliders<10 || GraphicsSettings.currentRenderPipeline==null) throw new System.Exception("Scene is missing required content or URP is not active.");
    }

    public static void BuildWindows64()
    {
        string scenePath="Assets/Scenes/TajMahal.unity";
        if(!File.Exists(scenePath)){ TajMahalProjectSetup.BuildScene(); }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        Directory.CreateDirectory("Build/Windows64");
        var options=new BuildPlayerOptions { scenes=new[]{scenePath}, locationPathName="Build/Windows64/TajMahal3D.exe", target=BuildTarget.StandaloneWindows64, options=BuildOptions.None };
        BuildReport report=BuildPipeline.BuildPlayer(options);
        Debug.Log($"BUILD: {report.summary.result}; size={report.summary.totalSize}; errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}; duration={report.summary.totalTime}");
        if(report.summary.result!=BuildResult.Succeeded) throw new System.Exception("Windows build failed.");
    }
}

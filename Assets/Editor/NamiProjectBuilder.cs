using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Reproducible authoring and build entry points for the playable NAMI API scene.</summary>
public static class NamiProjectBuilder
{
    public const string ScenePath = "Assets/Scenes/NamiAPI.unity";

    [MenuItem("NAMI API/Create or refresh playable scene")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/NAMI_API/Prompts");
        AssetDatabase.Refresh();
        ConfigureArtwork();
        var dataObject = new GameObject("Campaign authoring");
        dataObject.SetActive(false);
        var days = dataObject.AddComponent<DayManager>();
        NamiCampaign.Configure(days);
        DaySchedule[] schedules = days.schedules;
        foreach (DaySchedule schedule in schedules)
        {
            for (int i = 0; i < schedule.prompts.Length; i++)
            {
                PromptData source = schedule.prompts[i];
                string path = "Assets/NAMI_API/Prompts/" + source.name + ".asset";
                PromptData existing = AssetDatabase.LoadAssetAtPath<PromptData>(path);
                if (existing == null) AssetDatabase.CreateAsset(source, path);
                else
                {
                    // Keep existing author edits when refreshing scene wiring.
                    schedule.prompts[i] = existing;
                    UnityEngine.Object.DestroyImmediate(source);
                }
            }
        }
        UnityEngine.Object.DestroyImmediate(dataObject);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var entry = new GameObject("NAMI API - Play to start").AddComponent<NamiBootstrap>();
        entry.schedules = schedules;
        entry.LoadEditorArtwork();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var previous = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        previous.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = previous.ToArray();
        PlayerSettings.productName = "NAMI API";
        PlayerSettings.companyName = "NamiAPI";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        AssetDatabase.SaveAssets();
        Debug.Log("NAMI_BUILD_SCENE_OK: " + ScenePath + " with 28 authored prompt assets.");
    }

    private static void ConfigureArtwork()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/NamiArt" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
    }

    [MenuItem("NAMI API/Configure UI font and artwork")]
    public static void ConfigureSceneArtwork()
    {
        if (!File.Exists(ScenePath))
        {
            Build();
            return;
        }
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedAdditively = !scene.IsValid() || !scene.isLoaded;
        if (openedAdditively) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        NamiBootstrap bootstrap = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            bootstrap = root.GetComponentInChildren<NamiBootstrap>(true);
            if (bootstrap != null) break;
        }
        if (bootstrap == null) throw new Exception("NAMI bootstrap was not found in " + ScenePath);
        bootstrap.LoadEditorArtwork();
        EditorSceneManager.SaveScene(scene);
        if (openedAdditively) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("NAMI_UI_ARTWORK_CONFIGURED: " + ScenePath);
    }

    public static void BuildAndValidate()
    {
        Build();
        NamiLogicTests.RunAll();
        Debug.Log("NAMI_BUILD_AND_VALIDATE_OK");
    }

    [MenuItem("NAMI API/Build Windows player")]
    public static void BuildWindows()
    {
        ConfigureSceneArtwork();
        Directory.CreateDirectory("Builds/Windows");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Windows/NamiAPI.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("NAMI Windows build failed: " + report.summary.result);
        Debug.Log("NAMI_WINDOWS_BUILD_OK: Builds/Windows/NamiAPI.exe");
    }
}

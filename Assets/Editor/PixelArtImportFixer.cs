using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Applies crisp pixel-art import settings and the project's pixel font.</summary>
public sealed class PixelArtImportFixer : AssetPostprocessor
{
    private const string ArtRoot = "Assets/NewAssets";
    private const string LegacyFontPath = "Assets/Font/PixelifySans-VariableFont_wght.ttf";
    private const string TmpFontPath = "Assets/Font/PixelifySans-VariableFont_wght SDF.asset";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtRoot + "/", StringComparison.OrdinalIgnoreCase)) return;
        var importer = (TextureImporter)assetImporter;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
    }

    [MenuItem("Tools/Fix Pixel Art & Font")]
    public static void FixPixelArtAndFont()
    {
        int changedTextures = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null ||
                (importer.filterMode == FilterMode.Point &&
                 importer.textureCompression == TextureImporterCompression.Uncompressed &&
                 !importer.mipmapEnabled)) continue;

            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            changedTextures++;
        }

        Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(LegacyFontPath);
        TMP_FontAsset pixelTmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
        if (pixelFont == null) Debug.LogError("Pixel font was not found at " + LegacyFontPath);
        if (pixelTmpFont == null) Debug.LogError("TMP pixel font was not found at " + TmpFontPath);

        int changedTexts = 0;
        foreach (Text label in Resources.FindObjectsOfTypeAll<Text>())
        {
            if (pixelFont == null || label == null || !IsSceneObject(label.gameObject) || label.font == pixelFont) continue;
            label.font = pixelFont;
            EditorUtility.SetDirty(label);
            EditorSceneManager.MarkSceneDirty(label.gameObject.scene);
            changedTexts++;
        }

        foreach (TMP_Text label in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (pixelTmpFont == null || label == null || !IsSceneObject(label.gameObject) || label.font == pixelTmpFont) continue;
            label.font = pixelTmpFont;
            EditorUtility.SetDirty(label);
            EditorSceneManager.MarkSceneDirty(label.gameObject.scene);
            changedTexts++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Pixel-art import settings fixed for " + changedTextures +
                  " textures; pixel font applied to " + changedTexts + " scene text components.");
    }

    private static bool IsSceneObject(GameObject target)
    {
        return target.scene.IsValid() && target.scene.isLoaded && !EditorUtility.IsPersistent(target);
    }
}

using System;
using UnityEditor;
using UnityEngine;

public static class AuthorHearth
{
    public static string Import()
    {
        const string art = "Assets/_Project/Art/Sprites/Hearth/";
        const string folder = "Assets/_Project/Data/Hearth";
        const string target = folder + "/Resources/HearthAssets.asset";
        AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(art + "Hearth.png");
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Hearth");
        if (!AssetDatabase.IsValidFolder(folder + "/Resources")) AssetDatabase.CreateFolder(folder, "Resources");
        var assets = AssetDatabase.LoadAssetAtPath<HearthAssets>(target);
        if (!assets)
        {
            assets = ScriptableObject.CreateInstance<HearthAssets>();
            AssetDatabase.CreateAsset(assets, target);
        }
        assets.sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "Hearth.png");
        assets.layout = AssetDatabase.LoadAssetAtPath<TextAsset>(art + "HearthLayout.json");
        foreach (var field in typeof(HearthAssets).GetFields())
        {
            if (field.FieldType != typeof(AudioClip)) continue;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/BirthdayFinale/" + field.Name + ".ogg");
            if (!clip) throw new Exception(field.Name);
            field.SetValue(assets, clip);
        }
        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssetIfDirty(assets);
        return assets.sheet.width + " px, layout " + assets.layout.name;
    }
}

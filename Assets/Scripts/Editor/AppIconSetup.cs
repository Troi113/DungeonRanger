using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes the generated medallion (Assets/Art/Icon/AppIcon.png, from Tools/make_logo.py) the
/// default application icon for every platform (Mac .app, Windows .exe, WebGL favicon template).
/// Runs once per editor load if the icon isn't set; also available from the DungeonRanger menu.
/// </summary>
[InitializeOnLoad]
public static class AppIconSetup
{
    private const string IconPath = "Assets/Art/Icon/AppIcon.png";

    static AppIconSetup()
    {
        EditorApplication.delayCall += () =>
        {
            var icons = PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Application);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null && (icons.Length == 0 || icons[0] != icon)) Apply();
        };
    }

    [MenuItem("DungeonRanger/Apply App Icon")]
    public static void Apply()
    {
        var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"App icon not found at {IconPath}. Run Tools/make_logo.py.");
            return;
        }
        if (importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed || !importer.alphaIsTransparency)
        {
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
        AssetDatabase.SaveAssets();
        Debug.Log("DungeonRanger app icon set to " + IconPath);
    }
}

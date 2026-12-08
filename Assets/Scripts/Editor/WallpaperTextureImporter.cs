using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports 2D wallpaper textures under Assets/Resources/UI/Wallpapers/ with bilinear
/// filtering and readable pixels so PrototypeUITheme can render them crisply in Linear color space.
/// </summary>
public sealed class WallpaperTextureImporter : AssetPostprocessor
{
    private const string WallpaperRoot = "Assets/Resources/UI/Wallpapers/";

    public override uint GetVersion() => 1;

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(WallpaperRoot)) return;
        if (!assetPath.EndsWith(".png") && !assetPath.EndsWith(".jpg") && !assetPath.EndsWith(".jpeg")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.sRGBTexture = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.isReadable = true;
    }
}

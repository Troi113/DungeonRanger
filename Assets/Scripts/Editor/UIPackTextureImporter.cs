using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports the generated UI/HUD pack (Assets/Resources/UI/RangerPack/, made by
/// Tools/make_ui_pack.py) and the logo (Assets/Resources/UI/Logo/, made by Tools/make_logo.py) as smooth, readable, uncompressed sRGB textures without mipmaps,
/// so PrototypeUITheme can draw them crisply at half size in Linear color space.
/// </summary>
public sealed class UIPackTextureImporter : AssetPostprocessor
{
    private const string PackRoot = "Assets/Resources/UI/RangerPack/";
    private const string LogoRoot = "Assets/Resources/UI/Logo/";

    public override uint GetVersion() => 2;

    private void OnPreprocessTexture()
    {
        if (!(assetPath.StartsWith(PackRoot) || assetPath.StartsWith(LogoRoot)) || !assetPath.EndsWith(".png")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.sRGBTexture = true;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.isReadable = true;
    }
}

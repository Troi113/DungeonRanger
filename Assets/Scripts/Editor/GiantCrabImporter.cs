using UnityEditor;

/// <summary>
/// Import settings for the third-party giant crab under Resources/GiantCrab: a rigged mesh with
/// Legacy animation (idle, walkRight, ClawAttackLeft, clawAttackRight, death) so the clips play
/// through an Animation component; no camera, lights or materials (the material is assigned at
/// runtime by PrototypeCrabModel). Editor-only.
/// </summary>
public sealed class GiantCrabImporter : AssetPostprocessor
{
    private const string Root = "Assets/ThirdParty/Resources/GiantCrab/";

    public override uint GetVersion() => 1;

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (ModelImporter)assetImporter;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.addCollider = false;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;
    }
}

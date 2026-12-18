using UnityEditor;

/// ตั้งค่า import ให้โมเดลชาวบ้าน (Assets/Resources/Villagers/*.fbx) อัตโนมัติ:
/// ริกแบบ Generic + ท่า Idle/Walk วนลูป
public class VillagerImportSettings : AssetPostprocessor
{
    private bool IsVillager => assetPath.Replace('\\', '/').Contains("/Resources/Villagers/");

    private void OnPreprocessModel()
    {
        if (!IsVillager) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.importCameras = false;
        importer.importLights = false;
    }

    private void OnPreprocessAnimation()
    {
        if (!IsVillager) return;
        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0) return;
        foreach (var clip in clips)
        {
            clip.loopTime = clip.name.Contains("Idle") || clip.name.Contains("Walk");
        }
        importer.clipAnimations = clips;
    }
}

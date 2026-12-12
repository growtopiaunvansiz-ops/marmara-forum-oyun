using UnityEditor;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Mixamo dosyalari icin ice aktarma ayarlari (otomatik):
    ///   Assets/Resources/ZombieModels/*.fbx : zombi karakterleri (Humanoid, kendi iskeletinden avatar)
    ///   Assets/Resources/ZombieAnim/*.fbx   : animasyonlar (Humanoid; yuruyus/kosu/bekleme dongulu; donus ve yukseklik poza gomulu)
    /// </summary>
    public class ZombieImport : AssetPostprocessor
    {
        // Resources/People (yaya karakterleri) ve Resources/PeopleAnim (yaya animasyonlari) de ayni kurallarla
        static bool IsModel(string p) { p = p.Replace('\\', '/'); return p.Contains("/Resources/ZombieModels/") || p.Contains("/Resources/People/"); }
        static bool IsAnim(string p) { p = p.Replace('\\', '/'); return p.Contains("/Resources/ZombieAnim/") || p.Contains("/Resources/PeopleAnim/"); }

        void OnPreprocessModel()
        {
            if (!IsModel(assetPath) && !IsAnim(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importCameras = false; mi.importLights = false;
            if (IsModel(assetPath))
            {
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;   // gomulu dokular kullanilir
            }
            else
            {
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importBlendShapes = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!IsAnim(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            bool loop = n.StartsWith("walk") || n.StartsWith("run") || n.StartsWith("idle") || n.StartsWith("fight_idle");
            var clips = mi.clipAnimations;
            if (clips == null || clips.Length == 0) clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = n;
                c.loopTime = loop; c.loopPose = loop;
                c.lockRootRotation = true; c.keepOriginalOrientation = true;     // kendi kendine donmesin
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;        // olunce yere yigilabilsin
                c.lockRootPositionXZ = false;                                   // ilerleme atilir (yerinde yurur)
            }
            mi.clipAnimations = clips;
        }
    }
}

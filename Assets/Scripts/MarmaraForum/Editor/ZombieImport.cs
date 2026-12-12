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

        /// <summary>Kod derlenmeden once ice aktarilmis (yanlis: Generic) dosyalari bir kere duzgun ayarla yeniden al.
        /// Generic alinan klip insan iskeletini surmuyor, karakter yere gomuluyordu.</summary>
        [InitializeOnLoadMethod]
        static void FixWrongImports() => EditorApplication.delayCall += () =>
        {
            foreach (var dir in new[] { "Assets/Resources/ZombieModels", "Assets/Resources/ZombieAnim", "Assets/Resources/People", "Assets/Resources/PeopleAnim" })
            {
                if (!AssetDatabase.IsValidFolder(dir)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { dir }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(p) is ModelImporter mi && mi.animationType != ModelImporterAnimationType.Human)
                    {
                        Debug.Log("Marmara Forum: insan iskeleti olarak yeniden aliniyor -> " + p);
                        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                    }
                }
            }
        };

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

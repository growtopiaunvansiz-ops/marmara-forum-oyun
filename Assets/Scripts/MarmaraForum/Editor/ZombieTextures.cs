using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Mixamo modellerinin icine gomulu dokulari (diffuse/normal/specular .png) disari cikarir ve modeli yeniden
    /// ice aktarir; yoksa zombiler bembeyaz gorunur. Dokular modelin yanindaki Textures klasorune yazilir
    /// (Unity malzeme dokusunu orada arar). Yeni model eklenince kendiliginden calisir;
    /// elle: Marmara Forum > Zombi Dokularini Cikar.
    /// </summary>
    public class ZombieTextures : AssetPostprocessor
    {
        const string Root = "Assets/Resources/ZombieModels/Textures";

        /// <summary>Cikarilan dokular: normal haritasi tipi, en fazla 1024 piksel (oyun boyutu sismesin).</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = 1024;
            if (assetPath.ToLowerInvariant().Contains("_normal")) ti.textureType = TextureImporterType.NormalMap;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
                if (p.Replace('\\', '/').Contains("/Resources/ZombieModels/") && p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                {
                    var path = p;
                    EditorApplication.delayCall += () => Extract(path, false);
                }
        }

        [MenuItem("Marmara Forum/Zombi Dokularini Cikar")]
        static void ExtractAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/ZombieModels" }))
                Extract(AssetDatabase.GUIDToAssetPath(guid), true);
        }

        static void Extract(string path, bool force)
        {
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!mi) return;
            string key = "MF_zt_" + path;
            if (!force && EditorPrefs.GetBool(key)) return;   // bu modelin dokulari zaten cikarildi
            Directory.CreateDirectory(Root);
            mi.ExtractTextures(Root);   // var olan dosyalar atlanir
            EditorPrefs.SetBool(key, true);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);   // malzemeler dokulari bulsun
            Debug.Log("Marmara Forum: zombi dokulari baglandi -> " + path);
        }
    }
}

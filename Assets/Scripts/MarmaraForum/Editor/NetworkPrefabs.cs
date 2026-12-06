using System.IO;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Netcode, aga dogacak nesneler icin prefab dosyasi ister (her prefab'in benzersiz ag kimligi editorde uretilir).
    /// Bu projede her sey koddan uretildigi icin prefablar da koddan olusturulur: icleri neredeyse bos, gorunusu
    /// oyun icinde mevcut kod (CharacterBuilder vb.) ciziyor.
    /// Editor acilinca eksik olanlar otomatik olusur; elle yeniden olusturmak icin: Marmara Forum > Ag Prefablarini Olustur.
    /// </summary>
    [InitializeOnLoad]
    static class NetworkPrefabs
    {
        const string Folder = "Assets/Resources/Network";
        const string PlayerPath = Folder + "/NetPlayer.prefab";

        static NetworkPrefabs() { EditorApplication.delayCall += () => Ensure(false); }

        [MenuItem("Marmara Forum/Ag Prefablarini Olustur")]
        static void Rebuild() => Ensure(true);

        static void Ensure(bool force)
        {
            if (!force && AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath)) return;
            if (!Directory.Exists(Folder)) { Directory.CreateDirectory(Folder); AssetDatabase.Refresh(); }

            var go = new GameObject("NetPlayer");
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetPlayer>();
            PrefabUtility.SaveAsPrefabAsset(go, PlayerPath);
            Object.DestroyImmediate(go);
            AssetDatabase.ImportAsset(PlayerPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("Marmara Forum: ag prefabi olusturuldu -> " + PlayerPath);
        }
    }
}

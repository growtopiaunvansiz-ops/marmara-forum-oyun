using System.IO;
using Unity.Netcode;
using Unity.Netcode.Components;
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
        const string ZombiePath = Folder + "/Zombie.prefab";
        const string PickupPath = Folder + "/Pickup.prefab";
        const string StructurePath = Folder + "/Structure.prefab";
        const string ClockPath = Folder + "/WorldClock.prefab";

        static NetworkPrefabs() { EditorApplication.delayCall += () => Ensure(false); }

        [MenuItem("Marmara Forum/Ag Prefablarini Olustur")]
        static void Rebuild() => Ensure(true);

        internal static void Ensure(bool force)
        {
            if (!Directory.Exists(Folder)) { Directory.CreateDirectory(Folder); AssetDatabase.Refresh(); }

            if (force || !AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath))
                Save(PlayerPath, go =>
                {
                    go.AddComponent<NetworkObject>();
                    go.AddComponent<NetPlayer>();
                });

            if (force || !AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePath))
                Save(ZombiePath, go =>
                {
                    go.AddComponent<NetworkObject>();
                    // konum/donus sunucudan herkese; sadece gerekenler gonderilir (x/z donus ve olcek yok = daha az trafik)
                    var nt = go.AddComponent<NetworkTransform>();
                    nt.SyncRotAngleX = false; nt.SyncRotAngleZ = false;
                    nt.SyncScaleX = false; nt.SyncScaleY = false; nt.SyncScaleZ = false;
                    go.AddComponent<Zombie>();
                });

            if (force || !AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath))
                Save(PickupPath, go =>
                {
                    go.AddComponent<NetworkObject>();   // yerdeki esya hareket etmez: NetworkTransform gerekmez
                    go.AddComponent<Pickup>();
                });

            if (force || !AssetDatabase.LoadAssetAtPath<GameObject>(StructurePath))
                Save(StructurePath, go =>
                {
                    go.AddComponent<NetworkObject>();   // insa edilen parca hareket etmez: NetworkTransform gerekmez
                    go.AddComponent<Structure>();
                });

            if (force || !AssetDatabase.LoadAssetAtPath<GameObject>(ClockPath))
                Save(ClockPath, go =>
                {
                    go.AddComponent<NetworkObject>();   // oyun saati: tek nesne, sadece "ileri sarma" farkini tasir
                    go.AddComponent<WorldClock>();
                });
        }

        static void Save(string path, System.Action<GameObject> build)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            build(go);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Debug.Log("Marmara Forum: ag prefabi olusturuldu -> " + path);
        }
    }
}

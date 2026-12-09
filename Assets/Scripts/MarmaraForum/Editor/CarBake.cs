using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Ham araba modelini (Assets/Models/Cars/i20.glb, 633 parca) oyuna hazir hale getirir:
    /// malzeme basina tek mesh'e birlestirir, 4.05 m boya olcekler, onunu +z'ye cevirir, tabanini y=0'a koyar ve
    /// Assets/Resources/Cars/i20_baked.prefab olarak kaydeder (mesh'ler i20_meshes.asset icinde).
    /// Menu: Marmara Forum > Araba Modelini Hazirla.
    /// </summary>
    public static class CarBake
    {
        const string OutDir = "Assets/Resources/Cars";

        // name: Resources/Cars/<name>_baked. flipUp: model ters duruyorsa, flipFront: arkasi one bakiyorsa.
        // lean: tangent ve 2. uv atilir (normal haritasi olmayan modeller icin dosya kuculur).
        static readonly (string src, string name, bool flipUp, bool flipFront, bool lean)[] Cars =
        {
            ("Assets/Models/Cars/i20.glb", "i20", false, true, true),
            ("Assets/Models/Cars/i20asta.glb", "i20asta", false, true, false),
        };

        [MenuItem("Marmara Forum/Araba Modelini Hazirla")]
        public static void Bake()
        {
            foreach (var c in Cars) Bake(c.src, c.name, c.flipUp, c.flipFront, c.lean);
        }

        public static void Bake(string srcPath, string name, bool flipUp, bool flipFront, bool lean)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
            if (!src) { Debug.LogError("Marmara Forum: " + srcPath + " bulunamadi (glTFast kurulu mu?)"); return; }
            var tmp = (GameObject)Object.Instantiate(src);
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            tmp.transform.localScale = Vector3.one;
            var toRoot = tmp.transform.worldToLocalMatrix;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (!mr || !mf.sharedMesh) continue;
                var mats = mr.sharedMaterials;
                for (int s = 0; s < mf.sharedMesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!mats[s]) continue;
                    if (!groups.TryGetValue(mats[s], out var list)) groups[mats[s]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = toRoot * mf.transform.localToWorldMatrix });
                }
            }
            Directory.CreateDirectory(OutDir);
            string meshPath = OutDir + "/" + name + "_meshes.asset", prefabPath = OutDir + "/" + name + "_baked.prefab";
            AssetDatabase.DeleteAsset(meshPath);
            var holder = ScriptableObject.CreateInstance<CarMeshHolder>();
            AssetDatabase.CreateAsset(holder, meshPath);

            var root = new GameObject(name);
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            var bounds = new Bounds(); bool hasB = false; int tris = 0;
            foreach (var kv in groups)
            {
                var m = new Mesh { name = name + "_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                // kullanilmayan veriler: boyutu kucult (normal haritasi ve ikinci uv yok)
                m.colors = null;
                if (lean) { m.tangents = null; m.uv2 = null; }
                m.RecalculateBounds();
                MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium);
                MeshUtility.Optimize(m);
                tris += (int)(m.GetIndexCount(0) / 3);
                AssetDatabase.AddObjectToAsset(m, holder);
                var go = new GameObject(m.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(model, false);
                go.GetComponent<MeshFilter>().sharedMesh = m;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key;
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (hasB) bounds.Encapsulate(m.bounds); else { bounds = m.bounds; hasB = true; }
            }
            Object.DestroyImmediate(tmp);

            // en uzun eksen = arabanin boyu (+z'ye), en kisa eksen = yuksekligi (+y'ye)
            var sz = bounds.size;
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            float[] len = { sz.x, sz.y, sz.z };
            int iL = 0, iH = 0;
            for (int i = 1; i < 3; i++) { if (len[i] > len[iL]) iL = i; if (len[i] < len[iH]) iH = i; }
            var L = axes[iL] * (flipFront ? -1f : 1f);
            var H = axes[iH] * (flipUp ? -1f : 1f);
            var rot = Quaternion.Inverse(Quaternion.LookRotation(L, H));
            float k = 4.05f / Mathf.Max(0.0001f, len[iL]);
            // donmus kutunun alt noktasini ve merkezini bul
            var cs = bounds.center; var ex = bounds.extents;
            float minY = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = cs + Vector3.Scale(ex, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                minY = Mathf.Min(minY, (rot * corner).y);
            }
            var c = rot * cs * k;
            model.localRotation = rot;
            model.localScale = Vector3.one * k;
            model.localPosition = new Vector3(-c.x, -minY * k, -c.z);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Marmara Forum: araba hazir -> {prefabPath} ({groups.Count} parca, {tris} ucgen, boyut {bounds.size})");
        }
    }
}

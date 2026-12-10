using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Akcaagac modelini (Assets/Models/Trees/maple.glb, "Maple tree" by atrodler, CC BY 4.0) oyuna hazirlar:
    /// zemin parcalari (cim, toprak) atilir, govde ve yapraklar birer mesh'e birlestirilir, yukari +y, govde dibi (0,0,0),
    /// boyu 1 birim olacak sekilde olceklenir. Cikti: Assets/Resources/Trees/maple_baked.prefab (TreeModel kullanir).
    /// Menu: Marmara Forum > Araba Modelini Hazirla (arabalar, otobus ve agac birlikte hazirlanir).
    /// </summary>
    public static class TreeBake
    {
        const string Src = "Assets/Models/Trees/maple.glb", OutDir = "Assets/Resources/Trees";

        public static void Bake()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Src);
            if (!src) { Debug.LogError("Marmara Forum: " + Src + " bulunamadi"); return; }
            var tmp = (GameObject)Object.Instantiate(src);
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            tmp.transform.localScale = Vector3.one;
            var toRoot = tmp.transform.worldToLocalMatrix;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            Bounds ground = default; bool hasGround = false;
            foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (!mr || !mf.sharedMesh) continue;
                var mats = mr.sharedMaterials;
                for (int s = 0; s < mf.sharedMesh.subMeshCount && s < mats.Length; s++)
                {
                    var mat = mats[s];
                    if (!mat) continue;
                    var ci = new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = toRoot * mf.transform.localToWorldMatrix };
                    if (!mat.name.Contains("maple"))
                    {
                        // zemin (cim/toprak): atilir, sadece yonu bulmak icin (duz kalan eksen = yukari)
                        var b = TransformBounds(mf.sharedMesh.bounds, ci.transform);
                        if (hasGround) ground.Encapsulate(b); else { ground = b; hasGround = true; }
                        continue;
                    }
                    if (!groups.TryGetValue(mat, out var list)) groups[mat] = list = new List<CombineInstance>();
                    list.Add(ci);
                }
            }
            var parts = new List<(Material mat, Mesh mesh)>();
            Bounds all = default; bool hasAll = false; Mesh bark = null;
            foreach (var kv in groups)
            {
                var m = new Mesh { name = "maple_" + (kv.Key.name.Contains("leaf") ? "leaf" : "bark"), indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.colors = null; m.uv2 = null;
                m.RecalculateBounds();
                parts.Add((kv.Key, m));
                if (hasAll) all.Encapsulate(m.bounds); else { all = m.bounds; hasAll = true; }
                if (!kv.Key.name.Contains("leaf")) bark = m;
            }
            Object.DestroyImmediate(tmp);
            if (!bark) { Debug.LogError("Marmara Forum: agac govdesi bulunamadi"); return; }

            // yukari ekseni: zemin varsa onun en ince ekseni, yoksa en uzun eksen. Yapraklar zeminden yukarida.
            int iUp = 0;
            var refSize = hasGround ? ground.size : -all.size;
            for (int i = 1; i < 3; i++) if (refSize[i] < refSize[iUp]) iUp = i;
            Vector3[] ax = { Vector3.right, Vector3.up, Vector3.forward };
            var upDir = ax[iUp] * (all.center[iUp] > (hasGround ? ground.center[iUp] : all.min[iUp]) ? 1f : -1f);
            var rot = Quaternion.FromToRotation(upDir, Vector3.up);
            // govde dibi: govde noktalarinin en alttaki %3'unun ortasi
            var bv = bark.vertices;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var v in bv) { float h = (rot * v).y; lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            Vector3 baseSum = Vector3.zero; int baseN = 0;
            foreach (var v in bv) { var r = rot * v; if (r.y < lo + (hi - lo) * 0.03f) { baseSum += r; baseN++; } }
            var basePt = baseN > 0 ? baseSum / baseN : Vector3.zero; basePt.y = lo;
            float top = float.MinValue;
            foreach (var (_, m) in parts) foreach (var v in m.vertices) top = Mathf.Max(top, (rot * v).y);
            float k = 1f / Mathf.Max(0.0001f, top - lo);

            Directory.CreateDirectory(OutDir);
            string meshPath = OutDir + "/maple_meshes.asset", prefabPath = OutDir + "/maple_baked.prefab";
            AssetDatabase.DeleteAsset(meshPath);
            var holder = ScriptableObject.CreateInstance<CarMeshHolder>();
            AssetDatabase.CreateAsset(holder, meshPath);
            var root = new GameObject("maple");
            int tris = 0;
            foreach (var (mat, m) in parts)
            {
                var v = m.vertices; var n = m.normals;
                for (int i = 0; i < v.Length; i++) { v[i] = (rot * v[i] - basePt) * k; if (n.Length > 0) n[i] = rot * n[i]; }
                m.vertices = v; if (n.Length > 0) m.normals = n;
                m.tangents = null;
                m.RecalculateBounds();
                MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium);
                MeshUtility.Optimize(m);
                AssetDatabase.AddObjectToAsset(m, holder);
                var go = new GameObject(m.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = m;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                tris += (int)(m.GetIndexCount(0) / 3);
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Marmara Forum: agac hazir -> {prefabPath} ({parts.Count} parca, {tris} ucgen, yukari ekseni {iUp}, ham boy {(top - lo):0.0})");
        }

        static Bounds TransformBounds(Bounds b, Matrix4x4 m)
        {
            var r = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                r.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            return r;
        }
    }
}

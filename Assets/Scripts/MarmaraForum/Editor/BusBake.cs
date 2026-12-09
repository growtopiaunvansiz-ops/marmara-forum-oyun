using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// 93T otobus modelini (Assets/Models/Cars/bus.glb, "bus" by mamont nikita, CC BY 4.0, sariya boyanmis) oyuna hazirlar:
    /// malzeme basina tek mesh, oyundaki otobusun yerel eksenine oturtulur (onu -x, kapilar +z, taban y=0, boy 12 m,
    /// yukseklik 3.27 m). Tekerlekler govdeden ayrilir ("BusWheel": RoadVehicle dondurur) ve yuvarlak kalsinlar diye
    /// esit olceklenir. Cikti: Assets/Resources/Cars/bus_baked.prefab. Menu: Marmara Forum > Araba Modelini Hazirla.
    /// </summary>
    public static class BusBake
    {
        const string Src = "Assets/Models/Cars/bus.glb", OutDir = "Assets/Resources/Cars";
        public const float Length = 12f, Height = 3.27f, Width = 2.5f;

        public static void Bake()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Src);
            if (!src) { Debug.LogError("Marmara Forum: " + Src + " bulunamadi"); return; }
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
            var parts = new List<(Material mat, Mesh mesh)>();
            Bounds all = default, body = default, rear = default, tyre = default; bool hasAll = false;
            foreach (var kv in groups)
            {
                var m = new Mesh { name = "bus_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.colors = null; m.uv2 = null;
                m.RecalculateBounds();
                parts.Add((kv.Key, m));
                if (hasAll) all.Encapsulate(m.bounds); else { all = m.bounds; hasAll = true; }
                if (kv.Key.name == "body") body = m.bounds;
                if (kv.Key.name == "rearlght") rear = m.bounds;
                if (kv.Key.name == "tyre") tyre = m.bounds;
            }
            Object.DestroyImmediate(tmp);

            // eksenler: en uzun = boy, govdenin en dari = en, kalan = yukseklik. Stoplarin oldugu taraf arka (+x),
            // lastiklerin oldugu taraf alt.
            Vector3[] ax = { Vector3.right, Vector3.up, Vector3.forward };
            int iL = 0, iW = 0;
            for (int i = 1; i < 3; i++) { if (all.size[i] > all.size[iL]) iL = i; }
            iW = iL == 0 ? 1 : 0;
            for (int i = 0; i < 3; i++) if (i != iL && body.size[i] < body.size[iW]) iW = i;
            int iH = 3 - iL - iW;
            var c = all.center;
            var rearDir = ax[iL] * (rear.center[iL] > c[iL] ? 1f : -1f);
            var upDir = ax[iH] * (tyre.center[iH] < c[iH] ? 1f : -1f);
            var rot = Quaternion.Euler(0, 90f, 0) * Quaternion.Inverse(Quaternion.LookRotation(rearDir, upDir));   // arka -> +x, ust -> +y
            var scale = new Vector3(Length / all.size[iL], Height / all.size[iH], Width / body.size[iW]);
            Debug.Log($"Marmara Forum: otobus eksenleri boy={iL} en={iW} yukseklik={iH} arka={rearDir} ust={upDir}");
            Vector3 Map(Vector3 v) { var r = rot * (v - c); return Vector3.Scale(r, scale) + Vector3.up * (Height / 2f); }
            var invS = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            Vector3 MapN(Vector3 n) => Vector3.Scale(rot * n, invS).normalized;

            Directory.CreateDirectory(OutDir);
            string meshPath = OutDir + "/bus_meshes.asset", prefabPath = OutDir + "/bus_baked.prefab";
            AssetDatabase.DeleteAsset(meshPath);
            var holder = ScriptableObject.CreateInstance<CarMeshHolder>();
            AssetDatabase.CreateAsset(holder, meshPath);
            var root = new GameObject("bus");
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);

            // tekerlek parcalari (lastik + jant): 4 koseye ayrilir, merkezleri govdeyle olceklenir, kendileri esit olcekle
            var wheelMats = new List<(Material mat, Mesh mesh)>();
            int tris = 0;
            foreach (var (mat, m) in parts)
            {
                if (mat.name == "tyre" || mat.name == "wheel") { wheelMats.Add((mat, m)); continue; }
                var v = m.vertices; var n = m.normals;
                for (int i = 0; i < v.Length; i++) { v[i] = Map(v[i]); if (n.Length > 0) n[i] = MapN(n[i]); }
                m.vertices = v; if (n.Length > 0) m.normals = n;
                m.tangents = null;
                tris += Add(m, mat, model, holder);
                if (mat.name == "text") Debug.Log($"Marmara Forum: otobus tabelasi {m.bounds.min} - {m.bounds.max}");
            }
            int wheels = BuildWheels(wheelMats, rot, c, scale, root.transform, holder, ref tris);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Marmara Forum: otobus hazir -> {prefabPath} ({parts.Count} parca, {tris} ucgen, {wheels} tekerlek, ham boyut {all.size})");
        }

        static int Add(Mesh m, Material mat, Transform parent, CarMeshHolder holder)
        {
            m.RecalculateBounds();
            MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium);
            MeshUtility.Optimize(m);
            AssetDatabase.AddObjectToAsset(m, holder);
            var go = new GameObject(m.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = m;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = mat.name == "body" ? ShadowCastingMode.On : ShadowCastingMode.Off;
            int t = 0;
            for (int s = 0; s < m.subMeshCount; s++) t += (int)(m.GetIndexCount(s) / 3);
            return t;
        }

        /// <summary>Lastik ve jant ucgenlerini 4 koseye ayirir. Her kose "BusWheel": merkezi aks, yerel y ekseni aks
        /// (basit silindir tekerlekle ayni: RoadVehicle.RollWheels y ekseninde dondurur).</summary>
        static int BuildWheels(List<(Material mat, Mesh mesh)> mats, Quaternion rot, Vector3 c, Vector3 scale, Transform root, CarMeshHolder holder, ref int tris)
        {
            if (mats.Count == 0) return 0;
            // 1) koselerin merkezi (otobus ekseninde, olceksiz)
            var lo = new Vector3[4]; var hi = new Vector3[4]; var has = new bool[4];
            int Q(Vector3 r) => (r.x > 0 ? 1 : 0) + (r.z > 0 ? 2 : 0);
            foreach (var (_, m) in mats)
                foreach (var v in m.vertices)
                {
                    var r = rot * (v - c); int q = Q(r);
                    if (!has[q]) { lo[q] = hi[q] = r; has[q] = true; } else { lo[q] = Vector3.Min(lo[q], r); hi[q] = Vector3.Max(hi[q], r); }
                }
            float k = scale.y;   // tekerlek yuvarlak kalsin: yukseklik olcegi her yone
            var wheelRot = Quaternion.Euler(90f, 0, 0);
            var inv = Quaternion.Inverse(wheelRot);
            int made = 0;
            for (int q = 0; q < 4; q++)
            {
                if (!has[q]) continue;
                var center = (lo[q] + hi[q]) * 0.5f;
                var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
                var subs = new List<(Material, List<int>)>();
                foreach (var (mat, m) in mats)
                {
                    var v = m.vertices; var n = m.normals; var uv = m.uv; var t = m.triangles;
                    var map = new Dictionary<int, int>(); var idx = new List<int>();
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        if (Q(rot * (v[t[i]] - c)) != q) continue;
                        for (int j = 0; j < 3; j++)
                        {
                            int a = t[i + j];
                            if (!map.TryGetValue(a, out int b))
                            {
                                b = verts.Count; map[a] = b;
                                verts.Add(inv * ((rot * (v[a] - c) - center) * k));
                                norms.Add(n.Length > 0 ? inv * (rot * n[a]) : Vector3.up);
                                uvs.Add(uv.Length > 0 ? uv[a] : Vector2.zero);
                            }
                            idx.Add(b);
                        }
                    }
                    if (idx.Count > 0) subs.Add((mat, idx));
                }
                if (verts.Count == 0) continue;
                var wm = new Mesh { name = "bus_wheel" + q, indexFormat = IndexFormat.UInt32 };
                wm.SetVertices(verts); wm.SetNormals(norms); wm.SetUVs(0, uvs);
                wm.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++) wm.SetTriangles(subs[s].Item2, s);
                wm.RecalculateBounds();
                MeshUtility.SetMeshCompression(wm, ModelImporterMeshCompression.Medium);
                AssetDatabase.AddObjectToAsset(wm, holder);
                var go = new GameObject("BusWheel", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.transform.localPosition = Vector3.Scale(center, scale) + Vector3.up * (Height / 2f);
                go.transform.localRotation = wheelRot;
                go.GetComponent<MeshFilter>().sharedMesh = wm;
                var mats2 = new Material[subs.Count];
                for (int s = 0; s < subs.Count; s++) mats2[s] = subs[s].Item1;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterials = mats2; r.shadowCastingMode = ShadowCastingMode.Off;
                for (int s = 0; s < subs.Count; s++) tris += subs[s].Item2.Count / 3;
                made++;
            }
            return made;
        }
    }
}

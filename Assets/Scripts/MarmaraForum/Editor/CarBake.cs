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
        // len: boyu (m). tyre: lastik malzemesinin adi verilirse zemin ve tekerlek yerleri sadece lastikten bulunur
        // (tamponu lastikten asagi sarkan modeller icin).
        static readonly (string src, string name, bool flipUp, bool flipFront, bool lean, float len, string tyre)[] Cars =
        {
            ("Assets/Models/Cars/i20.glb", "i20", false, true, true, 4.05f, null),
            ("Assets/Models/Cars/i20asta.glb", "i20asta", false, true, false, 4.05f, null),
            ("Assets/Models/Cars/w124.glb", "w124", false, true, false, 4.4f, "Tire"),
            ("Assets/Models/Cars/cls63.glb", "cls63", false, false, false, 4.6f, "TIRES"),
            ("Assets/Models/Cars/m5cs.glb", "m5cs", false, true, false, 4.98f, "BMW_M5CSRewardRecycled_2022_Wheel1A_3D_3DWheel1A_Material"),
            ("Assets/Models/Cars/togg.glb", "togg", false, false, false, 4.6f, "Michelin"),   // polis arabasi (PoliceCar.cs)
            ("Assets/Models/Cars/egea.glb", "egea", false, true, false, 4.53f, "pab_v55_tire"),   // taksi (TaxiCar.cs)
        };

        /// <summary>Yeni eklenen bir arabanin hazir prefab'i yoksa editor acilinca/derlenince kendiliginden hazirlanir
        /// (menuye basmaya gerek kalmasin). Oyun calisirken beklenir.</summary>
        [InitializeOnLoadMethod]
        static void AutoBakeMissing()
        {
            void Tick()
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                EditorApplication.update -= Tick;
                foreach (var c in Cars)
                    if (!File.Exists(OutDir + "/" + c.name + "_baked.prefab") && File.Exists(c.src))
                    {
                        Debug.Log("Marmara Forum: " + c.name + " hazir degil, hazirlaniyor...");
                        Bake(c.src, c.name, c.flipUp, c.flipFront, c.lean, c.len, c.tyre);
                    }
            }
            EditorApplication.update += Tick;
        }

        [MenuItem("Marmara Forum/Araba Modelini Hazirla")]
        public static void Bake()
        {
            foreach (var c in Cars) Bake(c.src, c.name, c.flipUp, c.flipFront, c.lean, c.len, c.tyre);
            BusBake.Bake();
            TreeBake.Bake();
        }

        public static void Bake(string srcPath, string name, bool flipUp, bool flipFront, bool lean, float carLen = 4.05f, string tyre = null)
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
            var parts = new List<(Material mat, Mesh mesh)>();
            foreach (var kv in groups)
            {
                var m = new Mesh { name = name + "_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                // kullanilmayan veriler: boyutu kucult (normal haritasi ve ikinci uv yok)
                m.colors = null;
                if (lean) { m.tangents = null; m.uv2 = null; }
                m.RecalculateBounds();
                parts.Add((kv.Key, m));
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
            float k = carLen / Mathf.Max(0.0001f, len[iL]);
            // donmus kutunun alt noktasini ve merkezini bul
            var cs = bounds.center; var ex = bounds.extents;
            var tyreB = bounds;
            if (tyre != null) foreach (var (mt, mm) in parts) if (mt.name == tyre) { tyreB = mm.bounds; break; }
            float minY = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = tyreB.center + Vector3.Scale(tyreB.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                minY = Mathf.Min(minY, (rot * corner).y);
            }
            var c = rot * cs * k;
            model.localRotation = rot;
            model.localScale = Vector3.one * k;
            model.localPosition = new Vector3(-c.x, -minY * k, -c.z);

            // tekerlekleri govdeden ayir: dondurulebilsinler (RoadVehicle.RollWheels)
            int wheels = SplitWheels(root.transform, model, parts, rot, holder, name, tyre);

            foreach (var (mat, m) in parts)
            {
                m.RecalculateBounds();
                MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium);
                MeshUtility.Optimize(m);
                tris += (int)(m.GetIndexCount(0) / 3);
                AssetDatabase.AddObjectToAsset(m, holder);
                var go = new GameObject(m.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(model, false);
                go.GetComponent<MeshFilter>().sharedMesh = m;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Debug.Log($"Marmara Forum: {name}: {wheels} tekerlek ayrildi");

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Marmara Forum: araba hazir -> {prefabPath} ({parts.Count} parca, {tris} ucgen, boyut {bounds.size})");
        }
            /// <summary>Tekerlek yaricapi (m). i20: 195/55 R16 ~ 0.31-0.32 m.</summary>
        public const float WheelRadius = 0.32f;

        /// <summary>
        /// Arabanin yere degen 4 kosesini bulur (tekerleklerin altlari), her kosede tekerlek silindirinin icinde kalan
        /// ucgenleri (lastik, jant, fren diski) govdeden ayirip "WheelSpin" adli ayri nesnelere koyar.
        /// Nesnenin merkezi aks: oyunda x ekseninde dondurulur, ondekiler direksiyonla y ekseninde cevrilir.
        /// </summary>
        static int SplitWheels(Transform root, Transform model, List<(Material mat, Mesh mesh)> parts, Quaternion rot, CarMeshHolder holder, string name, string tyre = null)
        {
            var toCar = Matrix4x4.TRS(model.localPosition, model.localRotation, model.localScale);
            // 1) yere degen noktalar -> 4 kose
            var sum = new Vector3[4]; var cnt = new int[4];
            var world = new List<Vector3[]>();
            foreach (var (pm, m) in parts)
            {
                bool groundSrc = tyre == null || pm.name == tyre;
                var v = m.vertices;
                var w = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    w[i] = toCar.MultiplyPoint3x4(v[i]);
                    if (groundSrc && w[i].y < 0.03f)
                    {
                        int q = (w[i].x > 0 ? 1 : 0) + (w[i].z > 0 ? 2 : 0);
                        sum[q] += w[i]; cnt[q]++;
                    }
                }
                world.Add(w);
            }
            for (int q = 0; q < 4; q++) if (cnt[q] == 0) { Debug.LogWarning("Marmara Forum: tekerlek bulunamadi (" + name + ")"); return 0; }
            const float R = WheelRadius, Rin = WheelRadius + 0.015f, HalfW = 0.15f;
            var axle = new Vector3[4];
            for (int q = 0; q < 4; q++) { var a = sum[q] / cnt[q]; axle[q] = new Vector3(a.x, R, a.z); }

            int Which(Vector3 p)
            {
                for (int q = 0; q < 4; q++)
                {
                    var a = axle[q];
                    if (Mathf.Abs(p.x - a.x) > HalfW) continue;
                    float dy = p.y - a.y, dz = p.z - a.z;
                    if (dy * dy + dz * dz < Rin * Rin) return q;
                }
                return -1;
            }

            // 2) her tekerlek icin: malzeme basina ucgen listeleri (ayni nesnede alt mesh'ler)
            var wv = new List<Vector3>[4]; var wn = new List<Vector3>[4]; var wt = new List<Vector4>[4];
            var wu = new List<Vector2>[4]; var wu2 = new List<Vector2>[4];
            var wsub = new List<(Material, List<int>)>[4];
            for (int q = 0; q < 4; q++)
            {
                wv[q] = new List<Vector3>(); wn[q] = new List<Vector3>(); wt[q] = new List<Vector4>();
                wu[q] = new List<Vector2>(); wu2[q] = new List<Vector2>(); wsub[q] = new List<(Material, List<int>)>();
            }
            bool anyTan = false, anyUv2 = false;
            for (int pi = 0; pi < parts.Count; pi++)
            {
                var (mat, m) = parts[pi];
                var w = world[pi];
                var tri = m.triangles;
                var n = m.normals; var t = m.tangents; var u = m.uv; var u2 = m.uv2;
                bool hasT = t != null && t.Length == w.Length, hasU = u != null && u.Length == w.Length, hasU2 = u2 != null && u2.Length == w.Length;
                anyTan |= hasT; anyUv2 |= hasU2;
                var keep = new List<int>(tri.Length);
                var maps = new Dictionary<int, int>[4];
                var subs = new List<int>[4];
                for (int i = 0; i < tri.Length; i += 3)
                {
                    int a = tri[i], b = tri[i + 1], cc = tri[i + 2];
                    int q = Which(w[a]);
                    if (q < 0 || Which(w[b]) != q || Which(w[cc]) != q) { keep.Add(a); keep.Add(b); keep.Add(cc); continue; }
                    if (maps[q] == null) { maps[q] = new Dictionary<int, int>(); subs[q] = new List<int>(); wsub[q].Add((mat, subs[q])); }
                    foreach (int vi in new[] { a, b, cc })
                    {
                        if (!maps[q].TryGetValue(vi, out int ni))
                        {
                            ni = wv[q].Count; maps[q][vi] = ni;
                            wv[q].Add(w[vi] - axle[q]);
                            wn[q].Add(n != null && n.Length == w.Length ? rot * n[vi] : Vector3.up);
                            if (hasT) { var tv = rot * (Vector3)t[vi]; wt[q].Add(new Vector4(tv.x, tv.y, tv.z, t[vi].w)); } else wt[q].Add(new Vector4(1, 0, 0, 1));
                            wu[q].Add(hasU ? u[vi] : Vector2.zero);
                            wu2[q].Add(hasU2 ? u2[vi] : Vector2.zero);
                        }
                        subs[q].Add(ni);
                    }
                }
                m.SetTriangles(keep, 0);
            }

            // 3) tekerlek nesneleri
            int made = 0;
            for (int q = 0; q < 4; q++)
            {
                if (wsub[q].Count == 0) continue;
                var m = new Mesh { name = name + "_Wheel" + q, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(wv[q]); m.SetNormals(wn[q]); m.SetUVs(0, wu[q]);
                if (anyUv2) m.SetUVs(1, wu2[q]);
                if (anyTan) m.SetTangents(wt[q]);
                m.subMeshCount = wsub[q].Count;
                var mats = new Material[wsub[q].Count];
                for (int s = 0; s < wsub[q].Count; s++) { mats[s] = wsub[q][s].Item1; m.SetTriangles(wsub[q][s].Item2, s); }
                m.RecalculateBounds();
                MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium);
                AssetDatabase.AddObjectToAsset(m, holder);
                var go = new GameObject("WheelSpin", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.transform.localPosition = axle[q];
                go.GetComponent<MeshFilter>().sharedMesh = m;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                made++;
            }
            return made;
        }
    }
}

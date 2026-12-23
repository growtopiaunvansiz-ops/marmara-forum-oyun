using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Araba tekerleklerinin yalpalamasini giderir. CarBake donme merkezini sabit yaricaptan tahmin ediyordu: gercek lastik merkezi
    /// 1-4 cm kayikti ve tekerlege yakin camurluk/fren parcalari da birlikte donuyordu. Burada lastigin dis cemberinden gercek merkez
    /// bulunur, tekerlek ona oturtulur; cemberin disina tasan camurluk parcalari govdeye, simetrik olmayan ic parcalar (fren kaliperi)
    /// "WheelSteer" nesnesine tasinir (direksiyonla doner ama yuvarlanmaz). Sonuc mesh basina bir kez hesaplanir.
    /// </summary>
    public static class WheelFix
    {
        public class Fixed { public Vector3 c; public float r; public Mesh spin, body, hub; public int[] spinMats, bodyMats, hubMats; }
        static readonly Dictionary<Mesh, Fixed> cache = new Dictionary<Mesh, Fixed>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); rest.Clear(); }

        // Lastik malzemeleri: her zaman tekerlekle doner. CarBake lastigin ust kismini bazen govdede birakti (merkez kayik oldugu icin); geri alinir.
        static readonly HashSet<string> Tyres = new HashSet<string> { "Michelin", "Tire", "TIRES", "pab_v55_tire", "BMW_M5CSRewardRecycled_2022_Wheel1A_3D_3DWheel1A_Material" };
        static readonly Dictionary<Mesh, Mesh> rest = new Dictionary<Mesh, Mesh>();   // govdedeki lastik mesh'i -> parcalari alinmis hali (null: bos kaldi)

        /// <summary>Govdede kalmis lastik parcalarini tekerlek mesh'lerine ekler.</summary>
        static Dictionary<MeshFilter, Mesh> Reclaim(Transform model, List<MeshFilter> wheels)
        {
            var res = new Dictionary<MeshFilter, Mesh>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mf.name == "WheelSpin" || !mr || !mr.sharedMaterial || !Tyres.Contains(mr.sharedMaterial.name) || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
                var src = mf.sharedMesh; var v = src.vertices; var n = src.normals; var u = src.uv; var tg = src.tangents; var left = new List<int>(src.triangles);
                foreach (var wf in wheels)
                {
                    if (cache.TryGetValue(wf.sharedMesh, out var done) && done.spin) continue;
                    int sub = System.Array.FindIndex(wf.GetComponent<MeshRenderer>().sharedMaterials, m => m == mr.sharedMaterial); if (sub < 0) continue;
                    FitCircle(wf.sharedMesh.vertices, out var c, out float r);
                    var M = wf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    bool In(int i) { var p = M.MultiplyPoint3x4(v[i]); float d = new Vector2(p.y - c.x, p.z - c.y).magnitude; return Mathf.Abs(p.x) < 0.19f && d < r + 0.02f; }
                    var take = new List<int>(); var keep = new List<int>();
                    for (int i = 0; i < left.Count; i += 3) { var to = In(left[i]) && In(left[i + 1]) && In(left[i + 2]) ? take : keep; to.Add(left[i]); to.Add(left[i + 1]); to.Add(left[i + 2]); }
                    if (take.Count == 0) continue;
                    left = keep;
                    var w = Object.Instantiate(res.TryGetValue(wf, out var prev) ? prev : wf.sharedMesh); w.name = wf.sharedMesh.name;
                    var wv = new List<Vector3>(w.vertices); var wn = new List<Vector3>(w.normals); var wu = new List<Vector2>(w.uv); var wt = new List<Vector4>(w.tangents);
                    var tri = new List<int>(w.GetTriangles(sub)); var map = new Dictionary<int, int>();
                    foreach (int i in take)
                    {
                        if (!map.TryGetValue(i, out int k))
                        {
                            map[i] = k = wv.Count; wv.Add(M.MultiplyPoint3x4(v[i]));
                            wn.Add(n.Length == v.Length ? M.MultiplyVector(n[i]).normalized : Vector3.up); wu.Add(u.Length == v.Length ? u[i] : Vector2.zero);
                            if (tg.Length == v.Length) { var q = M.MultiplyVector(tg[i]).normalized; wt.Add(new Vector4(q.x, q.y, q.z, tg[i].w)); } else wt.Add(new Vector4(1, 0, 0, 1));
                        }
                        tri.Add(k);
                    }
                    w.indexFormat = IndexFormat.UInt32; w.SetVertices(wv);
                    if (wn.Count == wv.Count) w.SetNormals(wn); if (wu.Count == wv.Count) w.SetUVs(0, wu); if (wt.Count == wv.Count) w.SetTangents(wt);
                    w.SetTriangles(tri, sub); w.RecalculateBounds(); res[wf] = w;
                }
                if (!rest.TryGetValue(src, out var rm)) rest[src] = rm = left.Count == 0 ? null : left.Count == src.triangles.Length ? src : Sub(src, new List<int[]> { left.ToArray() }, Vector3.zero);
                if (rm) mf.sharedMesh = rm; else mr.enabled = false;
            }
            return res;
        }

        public static void Apply(Transform model)
        {
            var list = new List<MeshFilter>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) if (mf.name == "WheelSpin" && mf.sharedMesh && mf.sharedMesh.isReadable) list.Add(mf);
            var full = Reclaim(model, list);
            foreach (var mf in list)
            {
                var mats = mf.GetComponent<MeshRenderer>().sharedMaterials; var t = mf.transform;
                if (!cache.TryGetValue(mf.sharedMesh, out var f) || !f.spin) cache[mf.sharedMesh] = f = Make(full.TryGetValue(mf, out var fm) ? fm : mf.sharedMesh, mats);
                if (f.body) Part("WheelArch", t, f.body, f.bodyMats, mats, Vector3.zero);
                t.localPosition += t.localRotation * f.c;
                if (f.hub) Part("WheelSteer", t, f.hub, f.hubMats, mats, Vector3.zero);
                mf.sharedMesh = f.spin; mf.GetComponent<MeshRenderer>().sharedMaterials = Pick(mats, f.spinMats);
            }
        }

        static Material[] Pick(Material[] m, int[] i) { var r = new Material[i.Length]; for (int k = 0; k < r.Length; k++) r[k] = m[Mathf.Min(i[k], m.Length - 1)]; return r; }

        static void Part(string name, Transform wheel, Mesh mesh, int[] idx, Material[] mats, Vector3 off)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(wheel.parent, false);
            go.transform.localPosition = wheel.localPosition + off; go.transform.localRotation = wheel.localRotation; go.transform.localScale = wheel.localScale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterials = Pick(mats, idx); r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Lastigin (y,z) merkezi ve yaricapi: her yonde en distaki nokta alinir, cembere uymayanlar (camurluk) elenerek cember oturtulur.</summary>
        public static void FitCircle(Vector3[] v, out Vector2 c, out float r)
        {
            c = Vector2.zero; r = 0.31f;
            for (int it = 0; it < 12; it++)
            {
                const int N = 48; var best = new Vector2[N]; var d = new float[N];
                float lim = it == 0 ? 9f : r + Mathf.Lerp(0.03f, 0.004f, it / 8f);
                foreach (var p in v)
                {
                    var q = new Vector2(p.y, p.z) - c; float m = q.magnitude; if (m > lim || m < 0.2f) continue;
                    int b = (int)((Mathf.Atan2(q.y, q.x) / (2f * Mathf.PI) + 0.5f) * N) % N;
                    if (m > d[b]) { d[b] = m; best[b] = q + c; }
                }
                // ortanca yaricap; cevresindeki noktalarla en kucuk kareler cemberi
                var s = new List<float>(); foreach (float x in d) if (x > 0f) s.Add(x);
                if (s.Count < 20) return;
                s.Sort(); float med = s[s.Count / 2], tol = Mathf.Lerp(0.05f, 0.008f, it / 8f);
                double sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0, sz = 0, sxz = 0, syz = 0; int n = 0;
                for (int i = 0; i < N; i++)
                {
                    if (d[i] <= 0f || Mathf.Abs(d[i] - med) > tol) continue;
                    double x = best[i].x, y = best[i].y, z = x * x + y * y; n++;
                    sx += x; sy += y; sxx += x * x; syy += y * y; sxy += x * y; sz += z; sxz += x * z; syz += y * z;
                }
                if (n < 12) return;
                double a = sxx - sx * sx / n, b2 = sxy - sx * sy / n, e = syy - sy * sy / n, g = (sxz - sx * sz / n) / 2, h = (syz - sy * sz / n) / 2, det = a * e - b2 * b2;
                if (System.Math.Abs(det) < 1e-9) return;
                c = new Vector2((float)((g * e - h * b2) / det), (float)((a * h - b2 * g) / det));
                r = med;
            }
        }

        static Fixed Make(Mesh m, Material[] mats)
        {
            var v = m.vertices; var f = new Fixed();
            FitCircle(v, out var c, out f.r);
            f.c = new Vector3(0, c.x, c.y); if (f.c.magnitude > 0.08f) f.c = Vector3.zero;   // supheli: dokunma
            float rmax = f.r + 0.007f;
            var spin = new List<int[]>(); var spinM = new List<int>(); var body = new List<int[]>(); var bodyM = new List<int>(); var hub = new List<int[]>(); var hubM = new List<int>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                bool tyre = s < mats.Length && mats[s] && Tyres.Contains(mats[s].name);
                var t = m.GetTriangles(s); var keep = new List<int>(); var drop = new List<int>();
                Vector2 cen = Vector2.zero; float area = 0f, far = 0f;
                for (int i = 0; i < t.Length; i += 3)
                {
                    float R(int k) => new Vector2(v[t[k]].y - f.c.y, v[t[k]].z - f.c.z).magnitude;
                    float mr = Mathf.Max(R(i), Mathf.Max(R(i + 1), R(i + 2)));
                    if (mr > rmax && !tyre) { drop.Add(t[i]); drop.Add(t[i + 1]); drop.Add(t[i + 2]); continue; }
                    keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
                    Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]]; float ar = Vector3.Cross(b - a, d - a).magnitude;
                    var mid = (a + b + d) / 3f - f.c; cen += new Vector2(mid.y, mid.z) * ar; area += ar; far = Mathf.Max(far, mr);
                }
                // atilanlar aksin cevresini tam doluyorsa camurluk degil lastigin sirtidir: tekerlekte kalir
                if (drop.Count > 0)
                {
                    int bins = 0; foreach (int i in drop) bins |= 1 << (int)((Mathf.Atan2(v[i].z - f.c.z, v[i].y - f.c.y) / (2f * Mathf.PI) + 0.5f) * 23.99f);
                    int full = 0; for (int i = 0; i < 24; i++) if ((bins & (1 << i)) != 0) full++;
                    if (full >= 22)
                    {
                        for (int i = 0; i < drop.Count; i += 3)
                        {
                            Vector3 a = v[drop[i]], b = v[drop[i + 1]], d = v[drop[i + 2]]; float ar = Vector3.Cross(b - a, d - a).magnitude;
                            var mid = (a + b + d) / 3f - f.c; cen += new Vector2(mid.y, mid.z) * ar; area += ar;
                        }
                        far = f.r; keep.AddRange(drop); drop.Clear();
                    }
                }
                if (drop.Count > 0) { body.Add(drop.ToArray()); bodyM.Add(s); }
                if (keep.Count == 0) continue;
                // agirlik merkezi akstan kayik: tekerlek gibi donmeyen parca (kaliper, suspansiyon, camurluk ici)
                bool off = !tyre && area > 1e-7f && (cen / area).magnitude > 0.035f;
                if (!off) { spin.Add(keep.ToArray()); spinM.Add(s); }
                else if (far < f.r * 0.85f) { hub.Add(keep.ToArray()); hubM.Add(s); }
                else { body.Add(keep.ToArray()); bodyM.Add(s); }
            }
            if (spin.Count == 0) { f.spin = m; f.c = Vector3.zero; f.spinMats = new int[m.subMeshCount]; for (int i = 0; i < f.spinMats.Length; i++) f.spinMats[i] = i; return f; }
            f.spin = Sub(m, spin, f.c); f.spinMats = spinM.ToArray();
            if (body.Count > 0) { f.body = Sub(m, body, Vector3.zero); f.bodyMats = bodyM.ToArray(); }
            if (hub.Count > 0) { f.hub = Sub(m, hub, f.c); f.hubMats = hubM.ToArray(); }
            return f;
        }

        /// <summary>Verilen ucgenlerden, sadece kullanilan noktalarla yeni mesh; off kadar geri kaydirilir.</summary>
        static Mesh Sub(Mesh src, List<int[]> tris, Vector3 off)
        {
            var v = src.vertices; var n = src.normals; var u = src.uv; var tg = src.tangents;
            var map = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<Vector4>(); var sub = new List<List<int>>();
            foreach (var t in tris)
            {
                var l = new List<int>(t.Length); sub.Add(l);
                foreach (int i in t)
                {
                    if (!map.TryGetValue(i, out int k))
                    {
                        map[i] = k = nv.Count; nv.Add(v[i] - off);
                        if (n.Length == v.Length) nn.Add(n[i]); if (u.Length == v.Length) nu.Add(u[i]); if (tg.Length == v.Length) nt.Add(tg[i]);
                    }
                    l.Add(k);
                }
            }
            var m = new Mesh { name = src.name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(nv); if (nn.Count > 0) m.SetNormals(nn); if (nu.Count > 0) m.SetUVs(0, nu); if (nt.Count > 0) m.SetTangents(nt);
            m.subMeshCount = sub.Count; for (int i = 0; i < sub.Count; i++) m.SetTriangles(sub[i], i);
            m.RecalculateBounds(); return m;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Arabanin ici: donen direksiyon ve koltukta oturan karakter.
    /// Gercek modellerin direksiyonu govdeyle tek parcadir; ilk kullanimda direksiyonun bulundugu diskteki ucgenler ayrilip
    /// ayri bir nesneye konur ("SteerSpin"). Direksiyonu olmayan modellere (W124, Togg) koddan direksiyon ve gosterge paneli
    /// eklenir. Direksiyonu sagda olan i20 Asta'nin direksiyonu sola tasinir (surucu solda oturuyor).
    /// Oturan karakter her arabanin tavanina gore kuculur: kafasi tavandan cikmaz.
    /// </summary>
    public class CarCabin : MonoBehaviour
    {
        class Def
        {
            public Vector3 wheel; public float tilt = 20f, radius = 0.19f, roof = 1.4f;
            public bool own;            // modelde direksiyon yok: koddan yapilir
            public float cutX;          // modeldeki direksiyonun x'i (0: wheel.x ile ayni)
            public float back = 0.05f, front = 0.09f;   // diskin kalinligi (surucuye dogru / ileri)
        }

        // olculer modellerin kendisinden alindi (metre, arabanin yerel ekseni, onu +z)
        static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>
        {
            ["i20_baked"] = new Def { wheel = new Vector3(-0.357f, 0.923f, 0.36f), radius = 0.205f, roof = 1.39f, front = 0.1f },
            ["i20asta_baked"] = new Def { wheel = new Vector3(-0.337f, 0.866f, 0.345f), tilt = 22f, radius = 0.185f, roof = 1.36f, cutX = 0.337f, front = 0.06f },
            ["w124_baked"] = new Def { wheel = new Vector3(-0.36f, 0.83f, 0.4f), roof = 1.26f, own = true },
            ["cls63_baked"] = new Def { wheel = new Vector3(-0.354f, 0.815f, 0.475f), radius = 0.182f, roof = 1.25f },
            ["m5cs_baked"] = new Def { wheel = new Vector3(-0.394f, 0.905f, 0.39f), tilt = 22f, radius = 0.19f, roof = 1.33f, front = 0.06f },
            ["togg_baked"] = new Def { wheel = new Vector3(-0.38f, 0.92f, 0.5f), roof = 1.43f, own = true },
            ["egea_baked"] = new Def { wheel = new Vector3(-0.398f, 0.86f, 0.556f), tilt = 16f, radius = 0.188f, roof = 1.4f, front = 0.08f },
        };
        static readonly Def Fallback = new Def { wheel = new Vector3(-0.37f, 0.9f, 0.4f), roof = 1.36f, own = true };

        class Split { public Mesh wheel; public List<(int filter, Mesh stripped)> strips = new List<(int, Mesh)>(); public List<int> mats = new List<int>(); }
        static readonly Dictionary<string, Split> splits = new Dictionary<string, Split>();
        static Mesh ownRim;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { splits.Clear(); ownRim = null; tray = null; }

        Transform model;
        static Mesh tray;

        /// <summary>W124'te kabinin icini direksiyonun ortasindan kesen duz siyah tabaka: zemine indirilir.</summary>
        static void LowerTray(Transform model)
        {
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable || !mf.sharedMesh.name.EndsWith("Undeneath")) continue;
                if (!tray)
                {
                    tray = Instantiate(mf.sharedMesh); tray.name = mf.sharedMesh.name;
                    var M = model.worldToLocalMatrix * mf.transform.localToWorldMatrix; var I = M.inverse; var v = tray.vertices;
                    for (int i = 0; i < v.Length; i++)
                    {
                        var p = M.MultiplyPoint3x4(v[i]);
                        if (p.y < 0.8f || p.z < -0.25f || p.z > 0.72f) continue;
                        p.y = p.z < 0.2f ? 0.42f : 0.55f; v[i] = I.MultiplyPoint3x4(p);
                    }
                    tray.vertices = v; tray.RecalculateNormals(); tray.RecalculateBounds();
                }
                mf.sharedMesh = tray;
            }
        }

        // Bazi modellerin cami tamamen siyah (i20, Togg): disaridan sorun degil ama icerideki oyuncu yolu goremez.
        // Arabada bir oyuncu varken bu camlar acik renkli seffaf cama cevrilir, Togg'un cam arkasindaki siyah perdesi gizlenir.
        static readonly HashSet<string> BlackGlass = new HashSet<string> { "i20_baked:material_6", "togg_baked:glass_main", "togg_baked:glass_top" };
        List<(Renderer r, Material[] mats)> glassOff; readonly List<Renderer> curtains = new List<Renderer>(); bool clear;

        void ClearGlass(bool on)
        {
            if (clear == on || !model) return;
            clear = on;
            if (glassOff == null)
            {
                glassOff = new List<(Renderer, Material[])>();
                string key = null; foreach (var kv in Defs) if (kv.Value == def) key = kv.Key;
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.name == "WheelSpin" || r.name == "SteerSpin") continue;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!m) continue;
                        if (key == "togg_baked" && m.name == "cards") { curtains.Add(r); break; }
                        if (BlackGlass.Contains(key + ":" + m.name)) { glassOff.Add((r, r.sharedMaterials)); break; }
                    }
                }
            }
            foreach (var (r, mats) in glassOff)
            {
                if (!r) continue;
                if (!on) { r.sharedMaterials = mats; continue; }
                var c = new Material[mats.Length]; for (int i = 0; i < c.Length; i++) c[i] = B.Glass(new Color(0.1f, 0.13f, 0.14f), 0.16f);
                r.sharedMaterials = c;
            }
            foreach (var r in curtains) if (r) r.enabled = !on;
        }

        Def def = Fallback;
        Transform steer;
        float shown;
        CharacterBuilder.Rig rig; int rigIndex = -1; GameObject seated; bool headHidden;

        const float HipY = 0.42f;   // koltuk minderinin yuksekligi

        /// <summary>Tavan ici yuksekligi, koltugun yeri ve soforun goz hizasi.</summary>
        public float Roof => def.roof;
        public Vector3 Seat => new Vector3(def.wheel.x, 0f, def.wheel.z - 0.6f);
        public Vector3 Eye => new Vector3(def.wheel.x, Mathf.Min(def.roof - 0.15f, def.wheel.y + 0.33f), def.wheel.z - 0.5f);

        /// <summary>Gercek modeli yeni takilmis arabaya direksiyonu kurar (LODGroup parcalari toplanmadan once cagrilir).</summary>
        public static CarCabin Fit(Transform car, Transform model, string prefabName)
        {
            var c = car.gameObject.GetComponent<CarCabin>();
            if (!c) c = car.gameObject.AddComponent<CarCabin>();
            if (!Defs.TryGetValue(prefabName, out c.def)) c.def = Fallback;
            WheelFix.Apply(model);   // tekerlekler kendi merkezinde donsun
            if (prefabName == "w124_baked") LowerTray(model);
            c.model = model;
            var pivot = new GameObject("SteerPivot").transform;
            pivot.SetParent(model, false);
            pivot.localPosition = c.def.wheel;
            pivot.localRotation = Quaternion.Euler(c.def.tilt, 0, 0);
            c.steer = new GameObject("SteerSpin").transform;
            c.steer.SetParent(pivot, false);
            if (c.def.own) c.BuildOwn(pivot); else c.Cut(model, prefabName);
            return c;
        }

        /// <summary>Uzak gorunumlu (gercek modeli olmayan) arabada da oturma yeri bilinsin.</summary>
        public static CarCabin Of(Transform car)
        {
            var c = car.GetComponent<CarCabin>();
            return c ? c : car.gameObject.AddComponent<CarCabin>();
        }

        // =================================================================== direksiyon

        void Cut(Transform model, string key)
        {
            var filters = new List<MeshFilter>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) if (mf.name != "WheelSpin" && mf.name != "SteerSpin") filters.Add(mf);
            if (!splits.TryGetValue(key, out var sp) || !sp.wheel) splits[key] = sp = MakeSplit(model, filters);
            if (sp.mats.Count == 0) { BuildOwn(steer.parent); return; }   // bulunamadi: kendi direksiyonumuz
            var mats = new Material[sp.mats.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = filters[sp.mats[i]].GetComponent<MeshRenderer>().sharedMaterial;
            foreach (var (f, m) in sp.strips) filters[f].sharedMesh = m;
            steer.gameObject.AddComponent<MeshFilter>().sharedMesh = sp.wheel;
            var r = steer.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        Split MakeSplit(Transform model, List<MeshFilter> filters)
        {
            var sp = new Split();
            var center = def.wheel; if (def.cutX != 0f) center.x = def.cutX;
            // model ekseni -> direksiyonun kendi ekseni (z: kolon yonu)
            var toWheel = Matrix4x4.TRS(center, Quaternion.Euler(def.tilt, 0, 0), Vector3.one).inverse;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var subs = new List<List<int>>();
            float r2 = def.radius + 0.015f; r2 *= r2;
            for (int fi = 0; fi < filters.Count; fi++)
            {
                var mesh = filters[fi].sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                var mat = toWheel * model.worldToLocalMatrix * filters[fi].transform.localToWorldMatrix;
                var b = mesh.bounds;   // direksiyona hic degmeyen parcayi hemen gec
                if (b.SqrDistance(mat.inverse.MultiplyPoint3x4(Vector3.zero)) * mat.lossyScale.x * mat.lossyScale.x > 0.1f) continue;
                var mv = mesh.vertices; var inside = new bool[mv.Length]; bool any = false;
                var lv = new Vector3[mv.Length];
                for (int i = 0; i < mv.Length; i++)
                {
                    var p = lv[i] = mat.MultiplyPoint3x4(mv[i]);
                    if (p.z > -def.back && p.z < def.front && p.x * p.x + p.y * p.y < r2) any = inside[i] = true;
                }
                if (!any) continue;
                var mn = mesh.normals; var mu = mesh.uv;
                var keep = new List<int>(); var cut = new List<int>(); var map = new Dictionary<int, int>();
                var tri = mesh.triangles;
                for (int t = 0; t < tri.Length; t += 3)
                {
                    if (!(inside[tri[t]] && inside[tri[t + 1]] && inside[tri[t + 2]])) { keep.Add(tri[t]); keep.Add(tri[t + 1]); keep.Add(tri[t + 2]); continue; }
                    for (int k = 0; k < 3; k++)
                    {
                        int i = tri[t + k];
                        if (!map.TryGetValue(i, out int ni))
                        {
                            map[i] = ni = v.Count; v.Add(lv[i]);
                            n.Add(mn.Length > i ? mat.MultiplyVector(mn[i]).normalized : Vector3.back); uv.Add(mu.Length > i ? mu[i] : Vector2.zero);
                        }
                        cut.Add(ni);
                    }
                }
                if (cut.Count == 0) continue;
                var s = Instantiate(mesh); s.name = mesh.name; s.triangles = keep.ToArray();
                sp.strips.Add((fi, s)); sp.mats.Add(fi); subs.Add(cut);
            }
            sp.wheel = new Mesh { name = "SteeringWheel", indexFormat = IndexFormat.UInt32 };
            sp.wheel.SetVertices(v); sp.wheel.SetNormals(n); sp.wheel.SetUVs(0, uv);
            sp.wheel.subMeshCount = Mathf.Max(1, subs.Count);
            for (int i = 0; i < subs.Count; i++) sp.wheel.SetTriangles(subs[i], i);
            sp.wheel.RecalculateBounds();
            return sp;
        }

        /// <summary>Koddan direksiyon: simit cember, uc kol, gobek; altinda kolon, onunde gosterge paneli.</summary>
        void BuildOwn(Transform pivot)
        {
            var leather = B.Lit(new Color(0.07f, 0.07f, 0.075f), 0.35f);
            var silver = B.Lit(new Color(0.55f, 0.56f, 0.58f), 0.6f, 0.6f);
            var dash = B.Lit(new Color(0.11f, 0.11f, 0.12f), 0.2f);
            if (!ownRim) ownRim = Torus(0.18f, 0.0145f);
            var rim = new GameObject("SteerRim", typeof(MeshFilter), typeof(MeshRenderer));
            rim.transform.SetParent(steer, false);
            rim.GetComponent<MeshFilter>().sharedMesh = ownRim;
            var rr = rim.GetComponent<MeshRenderer>(); rr.sharedMaterial = leather; rr.shadowCastingMode = ShadowCastingMode.Off;
            B.Cyl(steer, new Vector3(0, 0, 0.02f), 0.062f, 0.035f, leather, false, Quaternion.Euler(90, 0, 0), "SteerHub", false);
            B.Cyl(steer, new Vector3(0, 0, 0f), 0.022f, 0.004f, silver, false, Quaternion.Euler(90, 0, 0), "SteerBadge", false);
            foreach (float a in new[] { 0f, 180f, 270f })
                B.Box(steer, Quaternion.Euler(0, 0, a) * new Vector3(0.115f, 0, 0.012f), new Vector3(0.13f, 0.034f, 0.014f), a == 270f ? silver : leather, false, Quaternion.Euler(0, 0, a), "SteerSpoke", false);
            B.Cyl(pivot, new Vector3(0, 0, 0.16f), 0.03f, 0.26f, leather, false, Quaternion.Euler(90, 0, 0), "SteerColumn", false);
            // gosterge paneli (modelin ici bos)
            var m = pivot.parent; float y = def.wheel.y, z = def.wheel.z;
            B.Box(m, new Vector3(0, y - 0.12f, z + 0.36f), new Vector3(1.36f, 0.26f, 0.26f), dash, false, null, "Dash", false);
            B.Box(m, new Vector3(def.wheel.x, y + 0.045f, z + 0.27f), new Vector3(0.36f, 0.1f, 0.14f), dash, false, Quaternion.Euler(-12f, 0, 0), "DashHood", false);
            var dial = B.Unlit(new Color(0.02f, 0.03f, 0.05f)); var ring = B.Unlit(new Color(0.75f, 0.82f, 0.9f));
            foreach (float s in new[] { -0.085f, 0.085f })
            {
                B.Cyl(m, new Vector3(def.wheel.x + s, y + 0.045f, z + 0.196f), 0.045f, 0.004f, ring, false, Quaternion.Euler(78f, 0, 0), "DialRing", false);
                B.Cyl(m, new Vector3(def.wheel.x + s, y + 0.045f, z + 0.193f), 0.041f, 0.004f, dial, false, Quaternion.Euler(78f, 0, 0), "Dial", false);
                B.Box(m, new Vector3(def.wheel.x + s - 0.012f, y + 0.045f, z + 0.189f), new Vector3(0.032f, 0.004f, 0.002f), B.Unlit(new Color(1f, 0.25f, 0.1f)), false, Quaternion.Euler(-12f, 0, 35f), "DialNeedle", false);
            }
            B.Box(m, new Vector3(0.02f, y - 0.03f, z + 0.225f), new Vector3(0.24f, 0.14f, 0.02f), dial, false, Quaternion.Euler(-12f, 0, 0), "DashScreen", false);
        }

        static Mesh Torus(float R, float r)
        {
            const int A = 40, C = 10;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= A; i++)
                for (int j = 0; j <= C; j++)
                {
                    float a = i * 2f * Mathf.PI / A, c = j * 2f * Mathf.PI / C;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var o = d * Mathf.Cos(c) + Vector3.forward * Mathf.Sin(c);
                    v.Add(d * R + o * r); n.Add(o);
                    if (i == A || j == C) continue;
                    int k = i * (C + 1) + j;
                    t.AddRange(new[] { k, k + 1, k + C + 1, k + 1, k + C + 2, k + C + 1 });
                }
            var m = new Mesh { name = "SteerRim" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>On tekerleklerin acisi (derece, + sag). Direksiyon bunun katlariyla doner, karakterin elleri izler.</summary>
        public void Steer(float wheelDeg, float dt)
        {
            float want = Mathf.Clamp(wheelDeg * 7f, -230f, 230f);
            shown = dt > 0f ? Mathf.Lerp(shown, want, 1f - Mathf.Exp(-14f * dt)) : want;
            if (steer) steer.localRotation = Quaternion.Euler(0, 0, -shown);   // saga donus: surucuye gore saat yonu
            if (rig != null && seated) PoseArms();
        }

        Light lamps;
        /// <summary>Surulen arabanin farlari (gece): tek genis isik, iki fari birden temsil eder.</summary>
        public void Headlights(bool on)
        {
            if (!lamps)
            {
                if (!on) return;
                lamps = new GameObject("Headlights").AddComponent<Light>();
                lamps.transform.SetParent(transform, false);
                lamps.transform.localPosition = new Vector3(0, 0.75f, 2.15f); lamps.transform.localRotation = Quaternion.Euler(7f, 0, 0);
                lamps.type = LightType.Spot; lamps.spotAngle = 75f; lamps.innerSpotAngle = 35f; lamps.range = 45f; lamps.intensity = 60f;
                lamps.color = new Color(1f, 0.96f, 0.86f); lamps.shadows = LightShadows.None;
            }
            if (lamps.enabled != on) lamps.enabled = on;
        }

        // =================================================================== oturan karakter

        /// <summary>Koltukta index'teki oyuncu karakterini gosterir (-1: kimse). hideHead: birinci sahista kafa kamerayi kapatmasin.</summary>
        public void ShowPlayer(int index, bool hideHead)
        {
            ClearGlass(index >= 0);
            if (index < 0) { if (seated && seated.activeSelf) seated.SetActive(false); return; }
            if (!seated || rigIndex != index)
            {
                if (seated) { seated.SetActive(false); B.DestroyGenerated(seated); }
                BuildPlayer(index);
            }
            if (!seated.activeSelf) seated.SetActive(true);
            if (headHidden != hideHead) { headHidden = hideHead; rig.head.localScale = hideHead ? Vector3.zero : Vector3.one; }
        }

        void BuildPlayer(int index)
        {
            rigIndex = index = Mathf.Clamp(index, 0, CharacterBuilder.Presets.Length - 1);
            headHidden = false;
            seated = new GameObject("SeatedPlayer");
            rig = CharacterBuilder.Build(seated.transform, CharacterBuilder.Presets[index]);
            float top = 1.7f, hip = 0.93f - rig.legDrop;   // boy: dunyanin ortasinda, dondurulmeden olculur
            foreach (var r in rig.head.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            float s = Mathf.Min(1f, (def.roof - 0.05f - HipY) / Mathf.Max(0.3f, top - hip));
            seated.transform.SetParent(transform, false);
            seated.transform.localPosition = Seat + Vector3.up * (HipY - hip * s);
            seated.transform.localRotation = Quaternion.identity;
            seated.transform.localScale = Vector3.one * s;
            rig.legL.localRotation = Quaternion.Euler(-82f, -5f, 0); rig.legR.localRotation = Quaternion.Euler(-82f, 5f, 0);
            rig.kneeL.localRotation = rig.kneeR.localRotation = Quaternion.Euler(50f, 0, 0);
            rig.torso.localRotation = Quaternion.Euler(-6f, 0, 0);
            rig.head.localRotation = Quaternion.Euler(6f, 0, 0);
            PoseArms();
        }

        /// <summary>Eller cemberde: direksiyon donunce biri yukari, digeri asagi gider.</summary>
        void PoseArms()
        {
            float k = Mathf.Sin(Mathf.Clamp(shown, -90f, 90f) * Mathf.Deg2Rad) * 13f;
            rig.armL.localRotation = Quaternion.Euler(-76f - k, 6f, 0);
            rig.armR.localRotation = Quaternion.Euler(-76f + k, -6f, 0);
        }
    }
}

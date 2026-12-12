using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Togg T10F polis arabasi ("Togg T10F Fastback - CES2024", ef77, CC BY 4.0): beyaz govdeye polis deseni
    /// (mavi kavis, sari-yesil kapi paneli, oklar, "TÜRK POLİSİ" yazisi, on camurlukta seritler) ve tavanda
    /// yanip sonen kirmizi-mavi tepe lambasi. Desen, govdenin yan yuzeylerinin kopyasi (birkac mm disarida)
    /// uzerine yapistirilir; doku Resources/Cars/police_livery_R/_L (sag/sol: yazi her iki yandan okunur).
    /// </summary>
    public static class PoliceCar
    {
        const float Y0 = 0.30f, Y1 = 0.95f;   // desenin kapladigi yukseklik (doku ile ayni)
        static Material liveryR, liveryL, barBase, red, blue;

        public static Material Livery(string n)
        {
            var tex = Resources.Load<Texture2D>("Cars/" + n);
            if (!tex) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            var t = Resources.Load<Material>("MarmaraForum/MF_LitTransparent");
            var m = t ? new Material(t) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex); m.mainTexture = tex;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.75f);
            m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static void Dress(Transform model)
        {
            if (!liveryR) liveryR = Livery("police_livery_R");
            if (!liveryL) liveryL = Livery("police_livery_L");
            Renderer body = null;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial && r.sharedMaterial.name.Contains("body_color")) { body = r; break; }
            if (body && liveryR && liveryL) Decals(model, body, liveryR, liveryL, Y0, Y1);
            LightBar(model);
        }

        /// <summary>Govdenin yana bakan ucgenlerini kopyalar, biraz disari iter ve boy/yukseklige gore doku verir.</summary>
        public static void Decals(Transform model, Renderer body, Material matR, Material matL, float Y0, float Y1)
        {
            var mf = body.GetComponent<MeshFilter>();
            var mesh = mf ? mf.sharedMesh : null;
            if (!mesh || !mesh.isReadable) return;
            var toCar = model.worldToLocalMatrix * body.transform.localToWorldMatrix;
            var toMesh = toCar.inverse;
            var v = mesh.vertices; var n = mesh.normals; var tri = mesh.triangles;
            if (n == null || n.Length != v.Length) return;
            var cv = new Vector3[v.Length]; var cn = new Vector3[v.Length];
            float zmin = float.MaxValue, zmax = float.MinValue;
            for (int i = 0; i < v.Length; i++)
            {
                cv[i] = toCar.MultiplyPoint3x4(v[i]); cn[i] = toCar.MultiplyVector(n[i]).normalized;
                zmin = Mathf.Min(zmin, cv[i].z); zmax = Mathf.Max(zmax, cv[i].z);
            }
            foreach (float side in new[] { 1f, -1f })
            {
                var nv = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var nt = new List<int>();
                var map = new Dictionary<int, int>();
                for (int i = 0; i < tri.Length; i += 3)
                {
                    bool ok = true;
                    for (int k = 0; k < 3 && ok; k++)
                    {
                        int a = tri[i + k];
                        ok = cn[a].x * side > 0.3f && cv[a].y > Y0 - 0.05f && cv[a].y < Y1 + 0.05f;
                    }
                    if (!ok) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        int a = tri[i + k];
                        if (!map.TryGetValue(a, out int ni))
                        {
                            ni = nv.Count; map[a] = ni;
                            nv.Add(toMesh.MultiplyPoint3x4(cv[a] + cn[a] * 0.006f));
                            nn.Add(n[a]);
                            uv.Add(new Vector2((cv[a].z - zmin) / (zmax - zmin), (cv[a].y - Y0) / (Y1 - Y0)));
                        }
                        nt.Add(ni);
                    }
                }
                if (nt.Count == 0) continue;
                var m = new Mesh { name = "PoliceLivery", indexFormat = IndexFormat.UInt32 };
                m.SetVertices(nv); m.SetNormals(nn); m.SetUVs(0, uv); m.SetTriangles(nt, 0);
                m.RecalculateBounds();
                var go = new GameObject(side > 0 ? "LiveryR" : "LiveryL", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(body.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = m;
                var r = go.GetComponent<MeshRenderer>();
                // car +x yaninda izleyicinin sagi arabanin onu: yazi duz; -x yaninda ters (aynalanmis doku)
                r.sharedMaterial = side > 0 ? matR : matL;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Tavanda tepe lambasi: koyu govde, solda kirmizi, sagda mavi; sirayla yanip soner.</summary>
        static void LightBar(Transform model)
        {
            // tavanin yuksekligi: modelin en ust noktasi (araba merkezi civarinda)
            float top = 0f; var b = new Bounds(); bool hb = false;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var lb = r.bounds;   // dunya
                var c = model.InverseTransformPoint(lb.center); var e = lb.extents;
                var lb2 = new Bounds(c, e * 2f / Mathf.Max(1e-4f, model.lossyScale.y));
                if (hb) b.Encapsulate(lb2); else { b = lb2; hb = true; }
            }
            top = hb ? b.max.y : 1.6f;
            if (!barBase) barBase = B.Lit(new Color(0.08f, 0.08f, 0.1f), 0.5f, 0.3f);
            if (!red) red = Emissive(new Color(1f, 0.08f, 0.05f));
            if (!blue) blue = Emissive(new Color(0.05f, 0.25f, 1f));
            var bar = new GameObject("PoliceLightBar").transform;
            bar.SetParent(model, false);
            bar.localPosition = new Vector3(0f, top - 0.04f, b.center.z - 0.05f);
            B.Box(bar, new Vector3(0, 0.035f, 0), new Vector3(1.15f, 0.07f, 0.3f), barBase, false, null, "BarBase", false);
            var l = B.Box(bar, new Vector3(-0.3f, 0.11f, 0), new Vector3(0.5f, 0.09f, 0.26f), red, false, null, "BarRed", false);
            var rr = B.Box(bar, new Vector3(0.3f, 0.11f, 0), new Vector3(0.5f, 0.09f, 0.26f), blue, false, null, "BarBlue", false);
            var f = bar.gameObject.AddComponent<PoliceFlash>();
            f.redR = l.GetComponent<Renderer>(); f.blueR = rr.GetComponent<Renderer>();
            f.redOn = red; f.blueOn = blue;
            f.off = B.Lit(new Color(0.25f, 0.25f, 0.28f), 0.8f, 0.2f);
        }

        static Material Emissive(Color c)
        {
            var m = new Material(B.Lit(c, 0.8f));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 4f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }
    }

    /// <summary>Tepe lambasi: kirmizi ve mavi sirayla, ikiser kisa cakarak yanar.</summary>
    public class PoliceFlash : MonoBehaviour
    {
        public Renderer redR, blueR;
        public Material redOn, blueOn, off;
        float phase;
        int last = -1;

        void Start() { phase = Random.value * 2f; }

        void Update()
        {
            float t = Mathf.Repeat(Time.time + phase, 0.8f);   // 0-0.4 kirmizi, 0.4-0.8 mavi; her yarida iki cakma
            float k = Mathf.Repeat(t, 0.4f);
            bool flash = k < 0.1f || (k > 0.17f && k < 0.27f);
            int state = !flash ? 0 : t < 0.4f ? 1 : 2;
            if (state == last) return;
            last = state;
            if (redR) redR.sharedMaterial = state == 1 ? redOn : off;
            if (blueR) blueR.sharedMaterial = state == 2 ? blueOn : off;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>Materials, primitives and procedural meshes.</summary>
    public static class B
    {
        static Shader _lit, _unlit;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Font _font;

        // Domain reload may be disabled (Enter Play Mode Options): clear stale objects from the previous session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); _lit = null; _unlit = null; _font = null; }

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        static Shader LitShader => _lit != null ? _lit : (_lit = Shader.Find("Universal Render Pipeline/Lit"));
        static Shader UnlitShader => _unlit != null ? _unlit : (_unlit = Shader.Find("Universal Render Pipeline/Unlit"));

        // Template materials live in Assets/Resources/MarmaraForum so builds keep the needed shader variants.
        static Material FromTemplate(string name, Shader fallback)
        {
            var t = Resources.Load<Material>("MarmaraForum/" + name);
            return t ? new Material(t) : new Material(fallback);
        }

        public static Material Lit(Color c, float smooth = 0.3f, float metal = 0f, Texture2D tex = null, Vector2? tiling = null, Vector2? offset = null)
        {
            Vector2 t = tiling ?? Vector2.one, o = offset ?? Vector2.zero;
            string key = $"L{ColorUtility.ToHtmlStringRGBA(c)}{smooth:F2}{metal:F2}{(tex ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tex) : 0)}{t.x:F2},{t.y:F2},{o.x:F2},{o.y:F2}";
            if (cache.TryGetValue(key, out var m) && m) return m;
            m = FromTemplate("MF_Lit", LitShader);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", t);
                m.SetTextureOffset("_BaseMap", o);
            }
            m.enableInstancing = true;
            cache[key] = m;
            return m;
        }

        public static Material Unlit(Color c, Texture2D tex = null, Vector2? tiling = null, bool unique = false)
        {
            Vector2 t = tiling ?? Vector2.one;
            string key = $"U{ColorUtility.ToHtmlStringRGBA(c)}{(tex ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tex) : 0)}{t.x:F2},{t.y:F2}";
            if (!unique && cache.TryGetValue(key, out var m) && m) return m;
            m = FromTemplate("MF_Unlit", UnlitShader);
            m.SetColor("_BaseColor", c);
            if (tex)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", t);
            }
            if (!unique) cache[key] = m;
            return m;
        }

        public static Material Glass(Color c, float alpha, float smooth = 0.95f)
        {
            string key = $"G{ColorUtility.ToHtmlStringRGB(c)}{alpha:F2}{smooth:F2}";
            if (cache.TryGetValue(key, out var m) && m) return m;
            m = FromTemplate("MF_LitTransparent", LitShader);
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0.1f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            cache[key] = m;
            return m;
        }

        public static Material DoubleSided(Material src)
        {
            var m = new Material(src);
            m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            return m;
        }

        // ------------------------------------------------------------------ primitives

        /// <summary>Uretilen gecici bilesenleri hem oyunda hem Scene onizlemesinde guvenle kaldirir.</summary>
        public static void DestroyGenerated(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, Quaternion? rot, bool shadows)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            if (!shadows) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material m, bool collider = true, Quaternion? rot = null, string name = "Box", bool shadows = true)
        {
            var go = Prim(PrimitiveType.Cube, name, parent, pos, size, m, rot, shadows);
            if (!collider) DestroyGenerated(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Cylinder with real radius/height. Collider = convex mesh (not a capsule).</summary>
        public static GameObject Cyl(Transform parent, Vector3 pos, float radius, float height, Material m, bool collider = true, Quaternion? rot = null, string name = "Cyl", bool shadows = true)
        {
            var go = Prim(PrimitiveType.Cylinder, name, parent, pos, new Vector3(radius * 2, height / 2, radius * 2), m, rot, shadows);
            DestroyGenerated(go.GetComponent<Collider>());
            if (collider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = true;
            }
            return go;
        }

        public static GameObject Sphere(Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider = false, string name = "Sphere", bool shadows = true)
        {
            var go = Prim(PrimitiveType.Sphere, name, parent, pos, scale, m, null, shadows);
            if (!collider) DestroyGenerated(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Quad whose visible face points along 'normal'.</summary>
        public static GameObject Quad(Transform parent, Vector3 pos, Vector3 normal, Vector2 size, Material m, string name = "Quad")
        {
            var go = Prim(PrimitiveType.Quad, name, parent, pos, new Vector3(size.x, size.y, 1), m, Quaternion.LookRotation(-normal), false);
            DestroyGenerated(go.GetComponent<Collider>());
            return go;
        }

        // ------------------------------------------------------------------ procedural meshes

        static void AddTri(List<Vector3> v, List<int> t, int a, int b, int c, Vector3 want)
        {
            var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, want) >= 0) { t.Add(a); t.Add(b); t.Add(c); }
            else { t.Add(a); t.Add(c); t.Add(b); }
        }

        /// <summary>Extruded convex polygon (x,z) between y0 and y1. Submesh 0 = top, 1 = bottom + sides.</summary>
        public static GameObject Prism(Transform parent, string name, List<Vector2> poly, float y0, float y1, Material top, Material other, float uvScale = 0.25f, bool collider = true)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>();
            var tTop = new List<int>(); var tOther = new List<int>();
            Vector2 c = Vector2.zero;
            foreach (var p in poly) c += p;
            c /= poly.Count;
            int n = poly.Count;

            for (int pass = 0; pass < 2; pass++)
            {
                float y = pass == 0 ? y1 : y0;
                var list = pass == 0 ? tTop : tOther;
                var want = pass == 0 ? Vector3.up : Vector3.down;
                int b0 = v.Count;
                v.Add(new Vector3(c.x, y, c.y)); uv.Add(c * uvScale);
                for (int i = 0; i < n; i++) { v.Add(new Vector3(poly[i].x, y, poly[i].y)); uv.Add(poly[i] * uvScale); }
                for (int i = 0; i < n; i++) AddTri(v, list, b0, b0 + 1 + i, b0 + 1 + (i + 1) % n, want);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 p = poly[i], q = poly[(i + 1) % n];
                float len = (q - p).magnitude;
                if (len < 0.001f) continue;
                int b0 = v.Count;
                v.Add(new Vector3(p.x, y0, p.y)); uv.Add(new Vector2(0, y0 * uvScale));
                v.Add(new Vector3(q.x, y0, q.y)); uv.Add(new Vector2(len * uvScale, y0 * uvScale));
                v.Add(new Vector3(q.x, y1, q.y)); uv.Add(new Vector2(len * uvScale, y1 * uvScale));
                v.Add(new Vector3(p.x, y1, p.y)); uv.Add(new Vector2(0, y1 * uvScale));
                Vector2 mid = (p + q) * 0.5f - c;
                var outw = new Vector3(mid.x, 0, mid.y);
                AddTri(v, tOther, b0, b0 + 1, b0 + 2, outw);
                AddTri(v, tOther, b0, b0 + 2, b0 + 3, outw);
            }
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(tTop, 0); mesh.SetTriangles(tOther, 1);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { top, other };
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>Flat strip between two point lists of equal length (closed loop).</summary>
        public static GameObject Strip(Transform parent, string name, List<Vector2> inner, List<Vector2> outer, float y, Material m, float uvScale = 0.1f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int n = inner.Count;
            for (int i = 0; i < n; i++)
            {
                v.Add(new Vector3(inner[i].x, y, inner[i].y)); uv.Add(inner[i] * uvScale);
                v.Add(new Vector3(outer[i].x, y, outer[i].y)); uv.Add(outer[i] * uvScale);
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = a + 1, c = ((i + 1) % n) * 2, d = c + 1;
                AddTri(v, t, a, b, d, Vector3.up);
                AddTri(v, t, a, d, c, Vector3.up);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ signs (world space UI text)

        public static GameObject Sign(Transform parent, string text, Vector3 pos, Vector3 facing, float w, float h, Color bg, Color fg, bool bold = true, int maxFont = 0)
        {
            var go = new GameObject("Sign " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.LookRotation(-facing.normalized);
            var canvas = go.AddComponent<Canvas>();
            Perf.RegisterSign(canvas, w);   // uzaktayken kapatilir (SignCuller)
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(w, h) * 100f;
            rt.localScale = Vector3.one * 0.01f;

            if (bg.a > 0.01f)
            {
                var b = new GameObject("bg", typeof(RectTransform), typeof(Image));
                b.transform.SetParent(go.transform, false);
                Stretch((RectTransform)b.transform, 0);
                b.GetComponent<Image>().color = bg;
            }
            var t = new GameObject("text", typeof(RectTransform), typeof(Text));
            t.transform.SetParent(go.transform, false);
            Stretch((RectTransform)t.transform, h * 100f * 0.08f);
            var tx = t.GetComponent<Text>();
            tx.font = Font;
            tx.text = text;
            tx.alignment = TextAnchor.MiddleCenter;
            tx.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            tx.color = fg;
            tx.resizeTextForBestFit = true;
            tx.resizeTextMinSize = 8;
            tx.resizeTextMaxSize = maxFont > 0 ? maxFont : Mathf.Clamp((int)(h * 100f * 0.75f), 10, 300);
            tx.horizontalOverflow = HorizontalWrapMode.Wrap;
            tx.verticalOverflow = VerticalWrapMode.Truncate;
            tx.raycastTarget = false;
            // kucuk yazilar daha yuksek cozunurlukte cizilsin (yaklasinca bulanik olmasin), ama bir harf ~110 pikseli gecmesin:
            // cok buyuk harfler ortak yazi tipi dokusunu tasirir ve Unity bazi harfleri dokudan atar (menude "marmara" -> "aaa")
            scaler.dynamicPixelsPerUnit = Mathf.Clamp(110f / tx.resizeTextMaxSize, 1f, 3f);
            return go;
        }

        public static void Stretch(RectTransform r, float pad)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(pad, pad); r.offsetMax = new Vector2(-pad, -pad);
        }

        // ------------------------------------------------------------------ geometry helpers

        /// <summary>Points around a stadium (two straights of half-length L joined by semicircles of radius r). Closed: last point == first.</summary>
        public static List<Vector2> StadiumPts(float L, float r, int segs)
        {
            var pts = new List<Vector2> { new Vector2(-L, r) };
            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.PI / 2 - Mathf.PI * i / segs;
                pts.Add(new Vector2(L + r * Mathf.Cos(a), r * Mathf.Sin(a)));
            }
            for (int i = 0; i <= segs; i++)
            {
                float a = -Mathf.PI / 2 - Mathf.PI * i / segs;
                pts.Add(new Vector2(-L + r * Mathf.Cos(a), r * Mathf.Sin(a)));
            }
            return pts;
        }

        /// <summary>Position + heading on a stadium path by arc length.</summary>
        public static void StadiumAt(float L, float r, float s, out Vector2 p, out Vector2 dir)
        {
            float P = 4 * L + 2 * Mathf.PI * r;
            s = ((s % P) + P) % P;
            if (s < 2 * L) { p = new Vector2(-L + s, r); dir = new Vector2(1, 0); return; }
            s -= 2 * L;
            if (s < Mathf.PI * r)
            {
                float a = Mathf.PI / 2 - s / r;
                p = new Vector2(L + r * Mathf.Cos(a), r * Mathf.Sin(a));
                dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                return;
            }
            s -= Mathf.PI * r;
            if (s < 2 * L) { p = new Vector2(L - s, -r); dir = new Vector2(-1, 0); return; }
            s -= 2 * L;
            float b = -Mathf.PI / 2 - s / r;
            p = new Vector2(-L + r * Mathf.Cos(b), r * Mathf.Sin(b));
            dir = new Vector2(Mathf.Sin(b), -Mathf.Cos(b));
        }

        public static float StadiumDist(float L, float x, float z)
        {
            float dx = Mathf.Max(Mathf.Abs(x) - L, 0);
            return Mathf.Sqrt(dx * dx + z * z);
        }

        public static List<Vector2> Rect(float x0, float z0, float x1, float z1) =>
            new List<Vector2> { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) };

        public static List<Vector2> HalfDisk(float cx, float r, bool right, int segs = 24)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= segs; i++)
            {
                float a = right ? Mathf.PI / 2 - Mathf.PI * i / segs : Mathf.PI / 2 + Mathf.PI * i / segs;
                pts.Add(new Vector2(cx + r * Mathf.Cos(a), r * Mathf.Sin(a)));
            }
            return pts;
        }
    }

    /// <summary>Procedural textures.</summary>
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        static Texture2D New(int w, int h, Color32[] px)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 6
            };
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static void Fill(Color32[] p, int w, int h, int x0, int y0, int x1, int y1, Color32 c)
        {
            x0 = Mathf.Clamp(x0, 0, w); x1 = Mathf.Clamp(x1, 0, w);
            y0 = Mathf.Clamp(y0, 0, h); y1 = Mathf.Clamp(y1, 0, h);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++) p[y * w + x] = c;
        }

        static Color32 C(float r, float g, float b) => new Color(r, g, b, 1);

        static Color32 Jitter(Color c, float amt, System.Random r)
        {
            float k = 1 + ((float)r.NextDouble() - 0.5f) * 2 * amt;
            return new Color(c.r * k, c.g * k, c.b * k, 1);
        }

        /// <summary>Orange facade with white stripes. 256 px = 12 m wide, 512 px = 14 m tall.</summary>
        public static Texture2D Facade(bool glass)
        {
            string key = "facade" + glass;
            if (cache.TryGetValue(key, out var ct) && ct) return ct;
            int w = 256, h = 512;
            float ppm = h / 14f;
            var p = new Color32[w * h];
            var rnd = new System.Random(3);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float k = y / (float)h;
                    var baseC = Color.Lerp(new Color(0.70f, 0.30f, 0.21f), new Color(0.77f, 0.36f, 0.26f), k);
                    p[y * w + x] = Jitter(baseC, 0.03f, rnd);
                }
            // terracotta tile joints (~1 m grid)
            for (int x = 0; x < w; x += (int)ppm)
                Fill(p, w, h, x, 0, x + 1, h, C(0.58f, 0.25f, 0.18f));
            for (int y = 0; y < h; y += (int)ppm)
                Fill(p, w, h, 0, y, w, y + 1, C(0.60f, 0.26f, 0.19f));
            if (!glass)   // dark ribbon windows just under the white bands, in segments
                foreach (var rb in new[] { new[] { 5.9f, 6.5f }, new[] { 9.5f, 10.1f }, new[] { 12.4f, 12.9f } })
                {
                    Fill(p, w, h, (int)(1.0f * ppm), (int)(rb[0] * ppm), (int)(7.5f * ppm), (int)(rb[1] * ppm), C(0.22f, 0.25f, 0.29f));
                    Fill(p, w, h, (int)(8.5f * ppm), (int)(rb[0] * ppm), (int)(11.5f * ppm), (int)(rb[1] * ppm), C(0.22f, 0.25f, 0.29f));
                }
            // plinth
            Fill(p, w, h, 0, 0, w, (int)(0.7f * ppm), C(0.55f, 0.55f, 0.55f));
            if (glass)
            {
                float[][] bands = { new[] { 4.4f, 6.7f }, new[] { 7.9f, 10.2f }, new[] { 11.4f, 12.9f } };
                foreach (var b in bands)
                {
                    int y0 = (int)(b[0] * ppm), y1 = (int)(b[1] * ppm);
                    for (int y = y0; y < y1; y++)
                    {
                        float k = (y - y0) / (float)(y1 - y0);
                        var gc = Color.Lerp(new Color(0.10f, 0.20f, 0.25f), new Color(0.45f, 0.62f, 0.70f), k * k);
                        Fill(p, w, h, 0, y, w, y + 1, gc);
                    }
                    for (int x = 0; x < w; x += (int)(ppm * 1.5f))
                        Fill(p, w, h, x, y0, x + 2, y1, C(0.75f, 0.77f, 0.78f));
                }
            }
            float[][] stripes = { new[] { 3.5f, 4.1f }, new[] { 7.0f, 7.6f }, new[] { 10.6f, 11.1f }, new[] { 13.25f, 14f } };
            foreach (var s in stripes)
                Fill(p, w, h, 0, (int)(s[0] * ppm), w, (int)(s[1] * ppm), C(0.95f, 0.95f, 0.93f));
            return cache[key] = New(w, h, p);
        }

        /// <summary>
        /// Extra facade styles (256 px = 12 m wide, 512 px = 14 m tall):
        /// "dark" = charcoal base + dark grey glass, "band" = grey glass with terracotta bands, "blue" = light blue curtain wall.
        /// </summary>
        public static Texture2D FacadeStyle(string style)
        {
            if (style == "orange") return Facade(false);
            if (style == "orangeglass") return Facade(true);
            string key = "facade_" + style;
            if (cache.TryGetValue(key, out var ct) && ct) return ct;
            int w = 256, h = 512;
            float ppm = h / 14f;
            var p = new Color32[w * h];
            var rnd = new System.Random(17);
            int Y(float m) => Mathf.RoundToInt(m * ppm);
            int X(float m) => Mathf.RoundToInt(m * ppm);

            void GlassRegion(float m0, float m1, Color lo, Color hi, Color mull, float vStep, float hStep)
            {
                for (int y = Y(m0); y < Y(m1); y++)
                {
                    float k = (y - Y(m0)) / (float)Mathf.Max(1, Y(m1) - Y(m0));
                    for (int x = 0; x < w; x++)
                    {
                        float diag = Mathf.Repeat((x * 0.6f + y) / (float)h * 3f, 1f);
                        var c = Color.Lerp(lo, hi, k * 0.7f + (diag > 0.8f ? 0.25f : 0f));
                        p[y * w + x] = Jitter(c, 0.015f, rnd);
                    }
                }
                for (float vx = 0; vx < 12f; vx += vStep) Fill(p, w, h, X(vx), Y(m0), X(vx) + 2, Y(m1), mull);
                for (float hy = m0; hy < m1; hy += hStep) Fill(p, w, h, 0, Y(hy), w, Y(hy) + 2, mull);
            }

            Color charcoal = new Color(0.16f, 0.17f, 0.18f);
            switch (style)
            {
                case "dark":
                    Fill(p, w, h, 0, 0, w, h, charcoal);
                    for (float vx = 0; vx < 12f; vx += 1.5f) Fill(p, w, h, X(vx), 0, X(vx) + 1, Y(4.8f), new Color(0.11f, 0.11f, 0.12f));
                    GlassRegion(4.8f, 13.2f, new Color(0.16f, 0.19f, 0.22f), new Color(0.38f, 0.44f, 0.50f), new Color(0.10f, 0.10f, 0.11f), 1.5f, 1.4f);
                    Fill(p, w, h, 0, Y(4.6f), w, Y(4.9f), new Color(0.8f, 0.8f, 0.8f));
                    break;
                case "band":
                    GlassRegion(0f, 13.2f, new Color(0.24f, 0.27f, 0.31f), new Color(0.45f, 0.50f, 0.56f), new Color(0.15f, 0.16f, 0.17f), 1.5f, 1.2f);
                    Fill(p, w, h, 0, 0, w, Y(1.8f), charcoal);
                    foreach (var b in new[] { new[] { 3.1f, 4.1f }, new[] { 6.6f, 7.5f }, new[] { 10.1f, 10.9f } })
                    {
                        Fill(p, w, h, 0, Y(b[0]), w, Y(b[1]), new Color(0.72f, 0.28f, 0.17f));
                        Fill(p, w, h, 0, Y(b[1]), w, Y(b[1] + 0.25f), new Color(0.92f, 0.92f, 0.9f));
                    }
                    break;
                case "drum":   // bronze expanded-metal cladding over a blue glass band
                    GlassRegion(0f, 4.6f, new Color(0.35f, 0.5f, 0.62f), new Color(0.62f, 0.76f, 0.86f), new Color(0.85f, 0.87f, 0.9f), 1.5f, 2.3f);
                    Fill(p, w, h, 0, Y(4.6f), w, Y(5.0f), new Color(0.88f, 0.88f, 0.86f));
                    for (int y = Y(5.0f); y < Y(13.25f); y++)
                        for (int x = 0; x < w; x++)
                        {
                            float k = Mathf.PerlinNoise(x * 0.05f, y * 0.02f);
                            var bc = Color.Lerp(new Color(0.42f, 0.36f, 0.26f), new Color(0.58f, 0.5f, 0.36f), k);
                            if ((x / 2 + y / 2) % 3 == 0) bc *= 0.85f;          // mesh weave
                            p[y * w + x] = Jitter(bc, 0.02f, rnd);
                        }
                    for (float vx = 0; vx < 12f; vx += 1.0f) Fill(p, w, h, X(vx), Y(5.0f), X(vx) + 1, Y(13.25f), new Color(0.33f, 0.28f, 0.2f));
                    for (float hy = 7.0f; hy < 13f; hy += 2.1f) Fill(p, w, h, 0, Y(hy), w, Y(hy) + 1, new Color(0.35f, 0.3f, 0.22f));
                    break;
                case "navy":   // dark blue glass block over a white base with grilles (beside the entrance)
                    Fill(p, w, h, 0, 0, w, Y(4.4f), new Color(0.9f, 0.9f, 0.88f));
                    for (float vx = 1f; vx < 11f; vx += 0.25f) Fill(p, w, h, X(vx), Y(1.2f), X(vx) + 1, Y(2.6f), new Color(0.6f, 0.62f, 0.64f));
                    Fill(p, w, h, 0, Y(4.4f), w, Y(4.8f), new Color(0.75f, 0.32f, 0.22f));
                    GlassRegion(4.8f, 13.2f, new Color(0.10f, 0.18f, 0.30f), new Color(0.28f, 0.40f, 0.55f), new Color(0.75f, 0.78f, 0.8f), 3.0f, 2.8f);
                    Fill(p, w, h, 0, Y(8.6f), w, Y(9.1f), new Color(0.93f, 0.93f, 0.92f));
                    break;
                default: // blue curtain wall
                    GlassRegion(0f, 13.2f, new Color(0.38f, 0.55f, 0.66f), new Color(0.70f, 0.84f, 0.92f), new Color(0.88f, 0.9f, 0.92f), 1.5f, 1.75f);
                    for (float hy = 3.5f; hy < 13f; hy += 3.5f) Fill(p, w, h, 0, Y(hy), w, Y(hy + 0.22f), new Color(0.95f, 0.95f, 0.95f));
                    Fill(p, w, h, 0, 0, w, Y(0.4f), new Color(0.5f, 0.5f, 0.5f));
                    break;
            }
            Fill(p, w, h, 0, Y(13.25f), w, h, new Color(0.95f, 0.95f, 0.93f)); // white cap
            return cache[key] = New(w, h, p);
        }

        /// <summary>Bronze expanded-metal cladding: one tile = 4 m x 4 m, fine vertical ribs, faint seams.</summary>
        public static Texture2D BronzeMesh()
        {
            if (cache.TryGetValue("bronzemesh", out var ct) && ct) return ct;
            int w = 256; var p = new Color32[w * w];
            var rnd = new System.Random(31);
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    float k = Mathf.PerlinNoise(x * 0.03f, y * 0.012f);
                    var c = Color.Lerp(new Color(0.46f, 0.40f, 0.29f), new Color(0.66f, 0.58f, 0.42f), k);
                    if ((x + (y / 3) % 2) % 4 == 0) c *= 0.82f;         // mesh weave
                    if (x % 32 < 2) c = Color.Lerp(c, new Color(0.30f, 0.26f, 0.19f), 0.7f);   // vertical ribs every 0.5 m
                    if (y % 128 < 2) c = Color.Lerp(c, new Color(0.32f, 0.27f, 0.2f), 0.6f);   // panel seams
                    p[y * w + x] = Jitter(c, 0.02f, rnd);
                }
            return cache["bronzemesh"] = New(w, w, p);
        }

        /// <summary>Bronze glass grid (one tile = 6 m x 6 m).</summary>
        public static Texture2D Bronze()
        {
            if (cache.TryGetValue("bronze", out var ct) && ct) return ct;
            int w = 256; var p = new Color32[w * w];
            var rnd = new System.Random(23);
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    float k = Mathf.Repeat((x + y * 0.4f) / w * 2f, 1f);
                    var c = Color.Lerp(new Color(0.22f, 0.18f, 0.13f), new Color(0.42f, 0.35f, 0.26f), k > 0.7f ? 0.6f : k * 0.3f);
                    bool frame = (x % 64) < 3 || (y % 74) < 3;
                    p[y * w + x] = frame ? (Color32)new Color(0.50f, 0.42f, 0.30f) : Jitter(c, 0.03f, rnd);
                }
            return cache["bronze"] = New(w, w, p);
        }

        public static Texture2D Tiles()
        {
            if (cache.TryGetValue("tiles", out var ct) && ct) return ct;
            int w = 256; var p = new Color32[w * w];
            var rnd = new System.Random(5);
            for (int ty = 0; ty < 2; ty++)
                for (int tx = 0; tx < 2; tx++)
                {
                    var bc = ((tx + ty) % 2 == 0) ? new Color(0.92f, 0.89f, 0.84f) : new Color(0.88f, 0.85f, 0.80f);
                    for (int y = ty * 128; y < ty * 128 + 128; y++)
                        for (int x = tx * 128; x < tx * 128 + 128; x++)
                        {
                            bool grout = (x % 128) < 2 || (y % 128) < 2;
                            p[y * w + x] = grout ? C(0.70f, 0.67f, 0.62f) : Jitter(bc, 0.02f, rnd);
                        }
                }
            return cache["tiles"] = New(w, w, p);
        }

        public static Texture2D Noise(string key, Color c, float amt, int size = 128, int seed = 1)
        {
            if (cache.TryGetValue(key, out var ct) && ct) return ct;
            var p = new Color32[size * size];
            var rnd = new System.Random(seed);
            for (int i = 0; i < p.Length; i++) p[i] = Jitter(c, amt, rnd);
            return cache[key] = New(size, size, p);
        }

        public static Texture2D Paving()
        {
            if (cache.TryGetValue("paving", out var ct) && ct) return ct;
            int w = 256; var p = new Color32[w * w];
            var rnd = new System.Random(9);
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    bool joint = (x % 64) < 2 || (y % 64) < 2;
                    p[y * w + x] = joint ? C(0.55f, 0.55f, 0.53f) : Jitter(new Color(0.78f, 0.77f, 0.74f), 0.04f, rnd);
                }
            return cache["paving"] = New(w, w, p);
        }

        /// <summary>Apartment facade: one tile = one window bay of one floor (cream wall, white-framed window, balcony rail).</summary>
        public static Texture2D Apartment()
        {
            if (cache.TryGetValue("apartment", out var ct) && ct) return ct;
            int w = 64; var p = new Color32[w * w];
            var rnd = new System.Random(19);
            for (int i = 0; i < p.Length; i++) p[i] = Jitter(new Color(0.95f, 0.91f, 0.82f), 0.015f, rnd);
            Fill(p, w, w, 12, 14, 52, 54, C(0.97f, 0.97f, 0.96f));        // frame
            Fill(p, w, w, 15, 17, 49, 51, C(0.30f, 0.40f, 0.48f));        // glass
            Fill(p, w, w, 31, 17, 33, 51, C(0.97f, 0.97f, 0.96f));        // mullion
            Fill(p, w, w, 8, 6, 56, 9, C(0.55f, 0.56f, 0.58f));           // balcony rail
            Fill(p, w, w, 8, 0, 56, 3, C(0.85f, 0.83f, 0.78f));           // slab edge
            return cache["apartment"] = New(w, w, p);
        }

        public static Texture2D Windows()
        {
            if (cache.TryGetValue("windows", out var ct) && ct) return ct;
            int w = 128; var p = new Color32[w * w];
            var rnd = new System.Random(11);
            Fill(p, w, w, 0, 0, w, w, C(0.62f, 0.63f, 0.66f));
            for (int gy = 0; gy < 4; gy++)
                for (int gx = 0; gx < 4; gx++)
                {
                    float v = (float)rnd.NextDouble();
                    var wc = v > 0.7f ? new Color(0.55f, 0.68f, 0.78f) : new Color(0.20f, 0.26f, 0.32f);
                    Fill(p, w, w, gx * 32 + 5, gy * 32 + 8, gx * 32 + 27, gy * 32 + 28, wc);
                }
            return cache["windows"] = New(w, w, p);
        }

        public static Texture2D Steps()
        {
            if (cache.TryGetValue("steps", out var ct) && ct) return ct;
            int w = 64; var p = new Color32[w * w];
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = (x % 4 < 2) ? new Color(0.25f, 0.26f, 0.28f) : new Color(0.42f, 0.43f, 0.45f);
                    if (y < 4) c = new Color(0.9f, 0.75f, 0.1f);
                    if (x < 3 || x > w - 4) c = new Color(0.9f, 0.75f, 0.1f);
                    p[y * w + x] = c;
                }
            return cache["steps"] = New(w, w, p);
        }

        /// <summary>Shelf full of products. kind: market, moda, kitap, tekno, kafe, oyuncak, kozmetik, ayakkabi</summary>
        public static Texture2D Products(string kind, int seed = 1)
        {
            string key = "prod" + kind + seed;
            if (cache.TryGetValue(key, out var ct) && ct) return ct;
            int w = 256, h = 256; var p = new Color32[w * h];
            var r = new System.Random(seed * 31 + kind.GetHashCode());
            bool light = kind == "kozmetik" || kind == "tekno";
            Color back = light ? new Color(0.93f, 0.93f, 0.92f) : new Color(0.55f, 0.42f, 0.30f);
            Color board = light ? new Color(0.80f, 0.80f, 0.80f) : new Color(0.36f, 0.27f, 0.19f);
            Fill(p, w, h, 0, 0, w, h, back);
            int rows = 4, rh = h / rows;
            for (int i = 0; i < rows; i++)
            {
                int y0 = i * rh;
                Fill(p, w, h, 0, y0, w, y0 + 6, board);
                int x = 3;
                while (x < w - 3)
                {
                    int pw, ph;
                    Color col = Color.HSVToRGB((float)r.NextDouble(), 0.45f + (float)r.NextDouble() * 0.45f, 0.45f + (float)r.NextDouble() * 0.5f);
                    switch (kind)
                    {
                        case "kitap": pw = 4 + r.Next(6); ph = (int)(rh * (0.55f + r.NextDouble() * 0.3f)); break;
                        case "moda": pw = 9 + r.Next(5); ph = (int)(rh * 0.75f); break;
                        case "ayakkabi": pw = 22; ph = 12; break;
                        case "tekno": pw = 16 + r.Next(14); ph = (int)(rh * 0.45f); col = Color.Lerp(col, Color.black, 0.75f); break;
                        case "kafe": pw = 6; ph = (int)(rh * (0.4f + r.NextDouble() * 0.25f)); break;
                        case "kozmetik": pw = 6 + r.Next(6); ph = (int)(rh * (0.25f + r.NextDouble() * 0.35f)); break;
                        default: pw = 10 + r.Next(16); ph = (int)(rh * (0.35f + r.NextDouble() * 0.4f)); break;
                    }
                    if (x + pw > w - 3) break;
                    Fill(p, w, h, x, y0 + 6, x + pw, y0 + 6 + ph, col);
                    Fill(p, w, h, x, y0 + 6, x + Mathf.Max(1, pw / 4), y0 + 6 + ph, Color.Lerp(col, Color.white, 0.25f));
                    if (kind == "tekno") Fill(p, w, h, x + 2, y0 + 9, x + pw - 2, y0 + 3 + ph, new Color(0.35f, 0.6f, 0.9f));
                    x += pw + 1 + r.Next(3);
                }
            }
            return cache[key] = New(w, h, p);
        }

        public static Texture2D Clothes(int seed)
        {
            string key = "clothes" + seed;
            if (cache.TryGetValue(key, out var ct) && ct) return ct;
            int w = 128, h = 64; var p = new Color32[w * h];
            var r = new System.Random(seed);
            int x = 0;
            while (x < w)
            {
                int cw = 4 + r.Next(5);
                var col = Color.HSVToRGB((float)r.NextDouble(), 0.3f + (float)r.NextDouble() * 0.6f, 0.3f + (float)r.NextDouble() * 0.65f);
                int len = (int)(h * (0.6f + r.NextDouble() * 0.4f));
                Fill(p, w, h, x, 0, x + cw, h, new Color(0.85f, 0.85f, 0.85f));
                Fill(p, w, h, x, h - len, x + cw - 1, h, col);
                x += cw;
            }
            return cache[key] = New(w, h, p);
        }

        public static Texture2D Screen(int seed)
        {
            string key = "screen" + seed;
            if (cache.TryGetValue(key, out var ct) && ct) return ct;
            int w = 128, h = 64; var p = new Color32[w * h];
            float hue = (seed * 0.17f) % 1f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float k = Mathf.Sin(x * 0.08f + y * 0.05f) * 0.5f + 0.5f;
                    p[y * w + x] = Color.HSVToRGB((hue + k * 0.25f) % 1f, 0.7f, 0.55f + 0.45f * k);
                }
            return cache[key] = New(w, h, p);
        }

        public static Texture2D LogoFlag()
        {
            if (cache.TryGetValue("logoflag", out var ct) && ct) return ct;
            int w = 300, h = 200; var p = new Color32[w * h];
            var c = new Vector2(w / 2f, h / 2f + 18f);
            var star = new Vector2[16];
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; star[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 42f : 17f); }
            Color blue = new Color(0.1f, 0.45f, 0.8f), navy = new Color(0.12f, 0.2f, 0.42f), gold = new Color(0.95f, 0.75f, 0.2f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var q = new Vector2(x, y); Color col = Color.white;
                    if (InPoly(q, star)) col = (q - c).magnitude < 12f ? Color.white : gold;
                    else if ((q - c).magnitude < 50f) col = blue;
                    else if (y > 30 && y < 50 && x > 70 && x < 230 && ((x / 9) % 2 == 0)) col = navy;   // stylised wordmark
                    p[y * w + x] = col;
                }
            var t = New(w, h, p); t.wrapMode = TextureWrapMode.Clamp;
            return cache["logoflag"] = t;
        }

        public static Texture2D TurkishFlag()
        {
            if (cache.TryGetValue("flag", out var ct) && ct) return ct;
            int w = 300, h = 200; var p = new Color32[w * h];
            Color red = new Color(0.89f, 0.04f, 0.09f), white = Color.white;
            float G = h;
            Vector2 c1 = new Vector2(0.5f * G, h / 2f); float r1 = 0.25f * G;
            Vector2 c2 = new Vector2(0.5625f * G, h / 2f); float r2 = 0.2f * G;
            Vector2 sc = new Vector2(0.5f * G + 0.333f * G + 0.03f * G, h / 2f); float sr = 0.125f * G;
            var star = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI + i * Mathf.PI / 5f; // first point faces the hoist
                float rr = i % 2 == 0 ? sr : sr * 0.382f;
                star[i] = sc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var q = new Vector2(x, y);
                    bool wht = ((q - c1).magnitude < r1 && (q - c2).magnitude > r2) || InPoly(q, star);
                    p[y * w + x] = wht ? white : red;
                }
            var t = New(w, h, p);
            t.wrapMode = TextureWrapMode.Clamp;
            return cache["flag"] = t;
        }

        static bool InPoly(Vector2 q, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > q.y) != (poly[j].y > q.y)) &&
                    (q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    inside = !inside;
            }
            return inside;
        }
    }
}

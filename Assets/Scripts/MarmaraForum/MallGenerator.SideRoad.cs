using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        // Ismail Erez Blv. (Street View, Agu 2025): iki ayri kol, ortada cam agacli toprak refuj. AVM tarafindaki kol yukari cikar,
        // dis taraftaki kol caddeye iner. Uzakliklar SidePath orta cizgisine gore (AVM tarafi eksi).
        const float OffUp0 = -7f, OffUp1 = 4.2f;      // yukari cikan kol (3 serit)
        const float OffDn0 = 11.2f, OffDn1 = 19.6f;    // caddeye inen kol (2 serit)
        const float OffWalk = 23.6f, OffGrass = 89.6f;
        const float RoadRC = (SX1 + SX2) / 2 - L;     // agizdaki yayin orta cizgi yaricapi

        /// <summary>Yan yolda verilen uzakliktaki cizginin z'deki x'i (z &gt; 0: yay, sonra duz).</summary>
        static float SideX(float off, float z) => z <= 0f ? L + RoadRC + off : L + Mathf.Sqrt(Mathf.Max(0f, (RoadRC + off) * (RoadRC + off) - z * z));

        // caddeye inen kol: sol kenari hafif sola yatik iner, sag kenari caddeye DnRad yaricapli yayla saga acilir
        const float HillX1 = L + RoadRC + OffGrass;
        const float DnRad = 18f, DnCX = L + RoadRC + OffDn1 + DnRad, DnCZ = 40f - DnRad;   // sag kose yayinin merkezi (caddede yay biter: x = DnCX)
        static float DnL(float z) => L + RoadRC + OffDn0 - (z > 0f ? 5.2f * Mathf.Pow(z / 40f, 1.5f) : 0f);
        static float DnArc(float r, float z) => z <= DnCZ ? DnCX - r : DnCX - Mathf.Sqrt(Mathf.Max(0f, r * r - (z - DnCZ) * (z - DnCZ)));
        static float DnR(float z) => DnArc(DnRad, z);
        static float WalkR(float z) => DnArc(DnRad - (OffWalk - OffDn1), z);

        /// <summary>Refuj, bordurler, sag kenardaki duvar, camlar ve tepenin dogu yamaci. Rnd() kullanmaz (dunyanin geri kalani degismesin).</summary>
        void BuildSideRoadDetails(Material grass, Material stone)
        {
            var kerbM = B.Lit(new Color(0.66f, 0.65f, 0.62f), 0.15f);
            var kerbY = B.Lit(new Color(0.78f, 0.64f, 0.28f), 0.15f);
            var earth = B.Lit(Color.white, 0.03f, 0, Tex.Noise("medianearth", new Color(0.36f, 0.28f, 0.2f), 0.22f, 128, 61));

            const float kw = 0.35f, top = 0.24f, zn = 36.5f, nr = 3f;
            var mk = new SideMesh(); var my = new SideMesh(); var me = new SideMesh();
            Vector3 V(float x, float y, float z) => new Vector3(x, Hill(L, z) + y, z);

            // ---- orta refuj: yukarida dar serit, agizda iki kol ayrildigi icin genisleyen ucgen ada (koseleri yuvarlak)
            var zs = new List<float>();
            for (float t = 90f; t > 0.1f; t -= 15f) zs.Add(zn - nr + nr * Mathf.Sin(t * Mathf.Deg2Rad));
            for (float z = zn - nr; z > 0.1f; z -= 1.5f) zs.Add(z);
            for (float z = 0f; z >= -150f; z -= 2f) zs.Add(z);
            float Inset(float z) { float u = z - (zn - nr); return u <= 0f ? 0f : nr - Mathf.Sqrt(Mathf.Max(0f, nr * nr - u * u)); }
            float ML(float z) => SideX(OffUp1, z) + Inset(z);
            float MR(float z) => DnL(z) - Inset(z);
            for (int i = 0; i < zs.Count - 1; i++)
            {
                float a = zs[i], b = zs[i + 1]; var m = i % 3 == 0 ? my : mk;   // fotograftaki solmus sari bordur taslari
                m.Quad(V(MR(a), -0.05f, a), V(MR(b), -0.05f, b), V(MR(a), top, a), V(MR(b), top, b), false);
                m.Quad(V(MR(a), top, a), V(MR(b), top, b), V(MR(a) - kw, top, a), V(MR(b) - kw, top, b), false);
                m.Quad(V(ML(a), -0.05f, a), V(ML(b), -0.05f, b), V(ML(a), top, a), V(ML(b), top, b), true);
                m.Quad(V(ML(a), top, a), V(ML(b), top, b), V(ML(a) + kw, top, a), V(ML(b) + kw, top, b), true);
                float ha = 0.12f * Mathf.Clamp01((zn - a) / 3f), hb = 0.12f * Mathf.Clamp01((zn - b) / 3f), ca = (ML(a) + MR(a)) / 2, cb = (ML(b) + MR(b)) / 2;
                me.Quad(V(MR(a) - kw, top - 0.02f, a), V(MR(b) - kw, top - 0.02f, b), V(ca, top - 0.02f + ha, a), V(cb, top - 0.02f + hb, b), false);
                me.Quad(V(ML(a) + kw, top - 0.02f, a), V(ML(b) + kw, top - 0.02f, b), V(ca, top - 0.02f + ha, a), V(cb, top - 0.02f + hb, b), true);
            }
            // adanin caddeye bakan on kenari
            B.Box(stat, new Vector3((ML(zn) + MR(zn)) / 2, 0.095f, zn - 0.17f), new Vector3(MR(zn) - ML(zn), 0.29f, 0.36f), kerbM, true, null, "SideKerbFront");

            // ---- inen kolun sag kenarinda bordur (kosede caddeye kadar doner)
            zs.Clear();
            for (float t = 90f; t > 0.1f; t -= 5f) zs.Add(DnCZ + DnRad * Mathf.Sin(t * Mathf.Deg2Rad));
            for (float z = DnCZ; z >= -150f; z -= 2f) zs.Add(z);
            for (int i = 0; i < zs.Count - 1; i++)
            {
                float a = zs[i], b = zs[i + 1]; var m = i % 3 == 0 ? my : mk;
                m.Quad(V(DnR(a) - 0.04f, -0.05f, a), V(DnR(b) - 0.04f, -0.05f, b), V(DnR(a) - 0.04f, 0.18f, a), V(DnR(b) - 0.04f, 0.18f, b), true);
                m.Quad(V(DnR(a) - 0.04f, 0.18f, a), V(DnR(b) - 0.04f, 0.18f, b), V(DnArc(DnRad - 0.35f, a), 0.18f, a), V(DnArc(DnRad - 0.35f, b), 0.18f, b), true);
            }

            // ---- AVM tarafinda bordur: yay boyunca, sonra duz (otopark girisinin agzi acik)
            var path = new List<(Vector2 c, Vector2 n)>();
            for (float a = 65f; a > 0.5f; a -= 1f)
            {
                var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                path.Add((new Vector2(L, 0) + d * RoadRC, d));
            }
            for (float z = 0f; z >= -150f; z -= 2f) path.Add((new Vector2(L + RoadRC, z), Vector2.right));
            Vector3 P(int i, float off, float y) { var q = path[i].c + path[i].n * off; return V(q.x, y, q.y); }
            for (int i = 0; i < path.Count - 1; i++)
            {
                var m = i % 3 == 0 ? my : mk; const float oi = OffUp0 + 0.3f;
                if ((path[i].c + path[i].n * oi).y >= SW0 || (path[i + 1].c.y <= DrvZ + 2.5f && path[i].c.y >= DrvZ - 11f)) continue;
                m.Quad(P(i, oi, -0.05f), P(i + 1, oi, -0.05f), P(i, oi, 0.18f), P(i + 1, oi, 0.18f), false);
                m.Quad(P(i, oi, 0.18f), P(i + 1, oi, 0.18f), P(i, oi - 0.35f, 0.18f), P(i + 1, oi - 0.35f, 0.18f), false);
            }
            mk.Build(stat, "SideKerb", kerbM, 0.5f); my.Build(stat, "SideKerbYellow", kerbY, 0.5f); me.Build(stat, "SideMedian", earth, 0.12f);

            // ---- inen kolun cizgileri: iki kenar + ortada kesik serit, caddede dur cizgisi
            void Line(System.Func<float, float> x, float z0, float z1)
            {
                var a = V(x(z0), 0.05f, z0); var b = V(x(z1), 0.05f, z1);
                B.Box(stat, (a + b) / 2, new Vector3(0.15f, 0.01f, (b - a).magnitude + 0.03f), mLine, false, Quaternion.LookRotation(b - a), "SideLine", false);
            }
            for (float z = 34f; z > -149f; z -= 2f)
            {
                Line(q => DnL(q) + 0.45f, z, z - 2f);
                Line(q => DnArc(DnRad + 0.45f, q), z, z - 2f);
                if (Mathf.RoundToInt((34f - z) / 2f) % 3 == 0) Line(q => (DnL(q) + DnCX - DnRad) / 2, z, z - 2f);
            }
            B.Box(stat, new Vector3((DnL(36f) + DnCX - DnRad + 1f) / 2, Hill(L, 36f) + 0.05f, 36f), new Vector3(DnCX - DnRad - DnL(36f), 0.01f, 0.4f), mLine, false, null, "StopLine", false);

            // ---- adanin inen kola bakan kenarinda celik oto korkuluk (fotograf)
            var steel = B.Lit(new Color(0.62f, 0.64f, 0.66f), 0.45f, 0.6f);
            for (float z = 31f; z > 4.1f; z -= 3f)
            {
                var a = V(DnL(z) - 0.8f, 0.85f, z); var b = V(DnL(z - 3f) - 0.8f, 0.85f, z - 3f);
                B.Box(stat, (a + b) / 2, new Vector3(0.08f, 0.32f, (b - a).magnitude + 0.05f), steel, true, Quaternion.LookRotation(b - a), "GuardRail");
                B.Box(stat, a + new Vector3(-0.1f, -0.3f, 0), new Vector3(0.12f, 0.9f, 0.12f), steel, false, null, "GuardPost", false);
            }

            // ---- refujdeki camlar: egri govde, koyu ve yayvan tepe
            var bark = B.Lit(Color.white, 0.03f, 0, Tex.Noise("pinebark", new Color(0.3f, 0.2f, 0.14f), 0.2f, 64, 62));
            var needle = B.Lit(Color.white, 0.03f, 0, Tex.Noise("pineleaf", new Color(0.13f, 0.25f, 0.1f), 0.3f, 128, 63), new Vector2(3f, 3f));
            for (float z = 27f; z > -146f; z -= 10.5f)
            {
                float zz = z + (Hash2(z, 2f) - 0.5f) * 4f, x = Mathf.Lerp(SideX(OffUp1, zz), DnL(zz), 0.5f + (Hash2(z, 1f) - 0.5f) * 0.25f);
                Pine(new Vector3(x, Hill(L, zz) + 0.25f, zz), 0.9f + Hash2(z, 3f) * 0.4f, z, bark, needle);
            }

            // ---- sag kenar: kademeli gri duvar, kiremit direkler, ustunde demir parmaklik, arkasinda agac ve calilar
            var plaster = B.Lit(Color.white, 0.08f, 0, Tex.Noise("wallplaster", new Color(0.6f, 0.6f, 0.59f), 0.1f, 64, 64));
            var pillar = B.Lit(new Color(0.5f, 0.27f, 0.2f), 0.15f);
            var rail = B.Lit(new Color(0.72f, 0.73f, 0.74f), 0.4f, 0.3f);
            const float step = 5f;
            for (float z = 14f; z > -148f; z -= step)
            {
                var a = new Vector3((WalkR(z) + 0.2f), 0, z); var b = new Vector3((WalkR(z - step) + 0.2f), 0, z - step);
                float ya = Hill(L, a.z), yb = Hill(L, b.z), lo = Mathf.Min(ya, yb) - 0.3f, hi = Mathf.Max(ya, yb) + 1.0f;
                var rot = Quaternion.LookRotation(b - a); float len = (b - a).magnitude; var m = (a + b) / 2;
                B.Box(stat, new Vector3(m.x, (lo + hi) / 2, m.z), new Vector3(0.25f, hi - lo, len), plaster, true, rot, "GardenWall");
                B.Box(stat, new Vector3(a.x, (ya - 0.3f + hi + 0.85f) / 2, a.z), new Vector3(0.45f, hi + 0.85f - ya + 0.3f, 0.45f), pillar, true, rot, "GardenPillar");
                foreach (float ry in new[] { 0.2f, 0.42f, 0.64f })
                    B.Box(stat, new Vector3(m.x, hi + ry, m.z), new Vector3(0.05f, 0.07f, len - 0.4f), rail, false, rot, "GardenRail", false);
                float h = Hash2(z, 7f);
                B.Sphere(stat, new Vector3(m.x + 1.9f, Hill(L, m.z) + 1.1f + h * 0.5f, m.z), new Vector3(3f, 3f + h * 1.4f, 4.6f), mHedge, false, "GardenHedge");
                if (h > 0.55f) Pine(new Vector3(m.x + 2.4f, Hill(L, m.z), m.z), 0.75f + h * 0.25f, z + 500f, bark, needle);
            }

            // ---- tepenin dogu yamaci: yukselen cimen bosta bitmesin, zemine kadar insin
            var sk = new SideMesh();
            for (float z = 34f; z > -150f; z -= 4f)
            {
                float z1 = Mathf.Max(z - 4f, -150f), xa = HillX1, xb = HillX1, ya = Hill(L, z), yb = Hill(L, z1);
                sk.Quad(new Vector3(xa - 0.2f, ya + 0.02f, z), new Vector3(xb - 0.2f, yb + 0.02f, z1), new Vector3(xa + ya * 1.6f + 0.2f, 0f, z), new Vector3(xb + yb * 1.6f + 0.2f, 0f, z1), true);
            }
            sk.Build(stat, "HillSkirt", grass, 0.1f);
            // yamacin arka ucundaki ucgen
            float ex = HillX1, eh = Hill(L, -150f);
            var tri = new SideMesh(); tri.Tri(new Vector3(ex, 0, -150f), new Vector3(ex, eh, -150f), new Vector3(ex + eh * 1.6f, 0, -150f));
            tri.Build(stat, "HillSkirtEnd", stone, 0.1f);
        }

        Mesh[] pineCrowns;   // 3 farkli tepe; butun camlar bunlari paylasir

        /// <summary>Kizilcam: hafif egri govde, ust uste binen koyu kumeler ve disari tasan igne demetleri.</summary>
        void Pine(Vector3 p, float size, float seed, Material bark, Material needle)
        {
            if (pineCrowns == null) { pineCrowns = new Mesh[3]; for (int i = 0; i < 3; i++) pineCrowns[i] = PineCrown(900 + i); }
            float yaw = Hash2(seed, 11f) * 360f, lean = 2f + Hash2(seed, 12f) * 6f, h = 7.6f * size;
            var rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(lean, 0, 0);
            B.Cyl(stat, p + rot * Vector3.up * (h / 2 - 0.2f), 0.19f * size, h + 0.4f, bark, true, rot, "PineTrunk");
            var go = new GameObject("PineCrown"); go.transform.SetParent(stat, false);
            go.transform.localPosition = p; go.transform.localRotation = rot; go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = pineCrowns[(int)(Hash2(seed, 13f) * 2.99f)];
            go.AddComponent<MeshRenderer>().sharedMaterial = needle;
        }

        static Mesh PineCrown(int seed)
        {
            var r = new System.Random(seed);
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int b = 0; b < 11; b++)
            {
                float k = b / 10f, ang = b * 2.4f + R(-0.4f, 0.4f), rad = Mathf.Lerp(1.7f, 0.1f, k * k) * R(0.7f, 1.1f);
                var c = new Vector3(Mathf.Cos(ang) * rad, Mathf.Lerp(4.4f, 8.7f, k) + R(-0.3f, 0.3f), Mathf.Sin(ang) * rad);
                var s = new Vector3(1f, 0.72f, 1f) * (Mathf.Lerp(1.75f, 1.05f, k) * R(0.88f, 1.12f));
                // ic cekirdek: puruzlu dusuk poligonlu kure
                const int la = 6, lo = 10; int k0 = v.Count;
                for (int i = 0; i <= la; i++)
                    for (int j = 0; j <= lo; j++)
                    {
                        float th = Mathf.PI * i / la, ph = 2f * Mathf.PI * (j % lo) / lo;
                        var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                        float bump = 0.86f + 0.12f * Mathf.Sin(ph * 3f + b) * Mathf.Sin(th * 4f + b * 2f);
                        v.Add(c + Vector3.Scale(d, s) * bump); n.Add(d); uv.Add(new Vector2(j / (float)lo, i / (float)la));
                    }
                for (int i = 0; i < la; i++)
                    for (int j = 0; j < lo; j++) { int q = k0 + i * (lo + 1) + j; t.AddRange(new[] { q, q + 1, q + lo + 1, q + 1, q + lo + 2, q + lo + 1 }); }
                // igne demetleri: kumeden disari tasan ince ucgenler (iki yuzlu)
                for (int i = 0; i < 85; i++)
                {
                    float y = R(-0.85f, 1f), ph = R(0f, 6.283f), q = Mathf.Sqrt(1f - y * y);
                    var d = new Vector3(Mathf.Cos(ph) * q, y, Mathf.Sin(ph) * q);
                    var side = Vector3.Cross(d, new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f))).normalized * R(0.14f, 0.26f);
                    var a = c + Vector3.Scale(d, s) * 0.78f; var tip = c + Vector3.Scale(d, s) * R(1.08f, 1.32f) + Vector3.up * R(0f, 0.16f);
                    var u0 = new Vector2(R(0f, 1f), R(0f, 1f)); int z = v.Count;
                    v.Add(a - side); v.Add(a + side); v.Add(tip); for (int m = 0; m < 3; m++) { n.Add(d); uv.Add(u0); }
                    t.AddRange(new[] { z, z + 1, z + 2, z, z + 2, z + 1 });
                }
            }
            var mesh = new Mesh { name = "PineCrown" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Yol kenari parcalari icin kucuk yardimci: dortgenleri tek mesh'te toplar (tek cizim, carpismali).</summary>
        class SideMesh
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<int> t = new List<int>();
            /// <summary>a0-a1 bir kenar, b0-b1 karsi kenar (0: baslangic, 1: yol boyunca sonraki); flip on yuzu cevirir.</summary>
            public void Quad(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, bool flip)
            {
                int k = v.Count; v.Add(a0); v.Add(a1); v.Add(b0); v.Add(b1);
                t.AddRange(flip ? new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 } : new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
            }
            public void Tri(Vector3 a, Vector3 b, Vector3 c) { int k = v.Count; v.Add(a); v.Add(b); v.Add(c); t.AddRange(new[] { k, k + 1, k + 2 }); }
            public void Build(Transform parent, string name, Material m, float uv)
            {
                var mesh = new Mesh { name = name };
                var uvs = new List<Vector2>(); foreach (var p in v) uvs.Add(new Vector2(p.x, p.z) * uv);
                mesh.SetVertices(v); mesh.SetUVs(0, uvs); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject(name); go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }
    }
}

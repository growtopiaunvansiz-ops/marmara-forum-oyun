using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        // Ismail Erez Blv. (Street View, Agu 2025): iki ayri kol, ortada cam agacli toprak refuj. AVM tarafindaki kol yukari cikar,
        // dis taraftaki kol caddeye iner. Uzakliklar SidePath orta cizgisine gore (AVM tarafi eksi).
        const float OffUp0 = -7f, OffUp1 = 4.2f;      // yukari cikan kol (3 serit)
        const float OffDn0 = 11.2f, OffDn1 = 22.8f;    // caddeye inen kol (3 serit; sol serit U donusune ayrilir)
        const float OffWalk = 27.3f, OffGrass = 89.6f;
        const float RoadRC = (SX1 + SX2) / 2 - L;     // agizdaki yayin orta cizgi yaricapi

        /// <summary>Yan yolda verilen uzakliktaki cizginin z'deki x'i (z &gt; 0: yay, sonra duz).</summary>
        static float SideX(float off, float z) => z <= 0f ? L + RoadRC + off : L + Mathf.Sqrt(Mathf.Max(0f, (RoadRC + off) * (RoadRC + off) - z * z));

        // caddeye inen kol: sol kenari hafif sola yatik iner, sag kenari caddeye DnRad yaricapli yayla saga acilir
        const float HillX1 = L + RoadRC + OffGrass;
        const float DnRad = 18f, DnCX = L + RoadRC + OffDn1 + DnRad, DnCZ = 40f - DnRad;   // sag kose yayinin merkezi (caddede yay biter: x = DnCX)
        static float DnL(float z) => L + RoadRC + OffDn0 - (z > 0f ? 5.2f * Mathf.Pow(z / 40f, 1.5f) : 0f) + DnShift(z);
        static float DnArc(float r, float z) => z <= DnCZ ? DnCX - r : DnCX - Mathf.Sqrt(Mathf.Max(0f, r * r - (z - DnCZ) * (z - DnCZ)));
        static float DnR(float z) => DnArc(DnRad, z);
        static float WalkR(float z) => DnArc(DnRad - (OffWalk - OffDn1), z);

        // U donusu (fotograf): inen kolun sol seridi refujun yuvarlak burnunu dolanip AVM tarafindaki kola baglanir.
        // Merkez (UtX, UtZ); burun yaricapi UtR, donusun dis kenari UtA x UtB elipsi. Otesi caddeye kadar ucgen ada.
        const float LaneW = 3.9f, UtZ = 8f, UtB = 11f;
        static readonly float UtX = (SideX(OffUp1, UtZ) + DnL(UtZ)) / 2, UtR = (DnL(UtZ) - SideX(OffUp1, UtZ)) / 2 - 0.05f, UtA = DnL(UtZ) + LaneW - UtX;

        /// <summary>Refuj, bordurler, sag kenardaki duvar, camlar ve tepenin dogu yamaci. Rnd() kullanmaz (dunyanin geri kalani degismesin).</summary>
        void BuildSideRoadDetails(Material grass, Material stone)
        {
            var kerbM = B.Lit(new Color(0.66f, 0.65f, 0.62f), 0.15f);
            var kerbY = B.Lit(new Color(0.78f, 0.64f, 0.28f), 0.15f);
            var earth = B.Lit(Color.white, 0.03f, 0, Tex.Noise("medianearth", new Color(0.36f, 0.28f, 0.2f), 0.22f, 128, 61));

            const float kw = 0.35f, top = 0.24f; float nr = UtR, zn = UtZ + nr;
            var mk = new SideMesh(); var my = new SideMesh(); var me = new SideMesh(); var mg = new SideMesh();
            Vector3 V(float x, float y, float z) => new Vector3(x, Hill(L, z) + y, z);

            // ---- orta refuj: yukarida dar serit, U donusunde yuvarlak burunla biter
            var zs = new List<float>();
            for (float t = 90f; t > 0.1f; t -= 15f) zs.Add(zn - nr + nr * Mathf.Sin(t * Mathf.Deg2Rad));
            for (float z = zn - nr; z > 0.1f; z -= 1.5f) zs.Add(z);
            for (float z = 0f; z >= HillZ0; z -= 2f) zs.Add(z);
            float Inset(float z) { float u = z - (zn - nr); return u <= 0f ? 0f : nr - Mathf.Sqrt(Mathf.Max(0f, nr * nr - u * u)); }
            float ML(float z) => SideX(OffUp1, z) + Inset(z);
            float MR(float z) => DnL(z) - Inset(z);
            for (int i = 0; i < zs.Count - 1; i++)
            {
                float a = zs[i], b = zs[i + 1]; var m = i % 3 == 0 ? my : mk;   // fotograftaki solmus sari bordur taslari
                if (MedianCut((a + b) / 2)) continue;   // kavsak ve yaya gecitleri
                var soil = a > -35f ? me : mg;          // camlarin alti toprak, yukarisi kuru cim
                m.Quad(V(MR(a), -0.05f, a), V(MR(b), -0.05f, b), V(MR(a), top, a), V(MR(b), top, b), false);
                m.Quad(V(MR(a), top, a), V(MR(b), top, b), V(MR(a) - kw, top, a), V(MR(b) - kw, top, b), false);
                m.Quad(V(ML(a), -0.05f, a), V(ML(b), -0.05f, b), V(ML(a), top, a), V(ML(b), top, b), true);
                m.Quad(V(ML(a), top, a), V(ML(b), top, b), V(ML(a) + kw, top, a), V(ML(b) + kw, top, b), true);
                float ha = 0.12f * Mathf.Clamp01((zn - a) / 3f), hb = 0.12f * Mathf.Clamp01((zn - b) / 3f), ca = (ML(a) + MR(a)) / 2, cb = (ML(b) + MR(b)) / 2;
                soil.Quad(V(MR(a) - kw, top - 0.02f, a), V(MR(b) - kw, top - 0.02f, b), V(ca, top - 0.02f + ha, a), V(cb, top - 0.02f + hb, b), false);
                soil.Quad(V(ML(a) + kw, top - 0.02f, a), V(ML(b) + kw, top - 0.02f, b), V(ca, top - 0.02f + ha, a), V(cb, top - 0.02f + hb, b), true);
            }

            foreach (var (ca0, cb0) in MedianCuts) foreach (var (z, up) in new[] { (ca0, true), (cb0, false) })   // kesiklerin uclarinda bordur
                mk.Quad(V(ML(z), -0.05f, z), V(MR(z), -0.05f, z), V(ML(z), top + 0.01f, z), V(MR(z), top + 0.01f, z), up);

            // ---- U donusu ile cadde arasindaki ucgen ada. Sinir dort egriden: donusun dis kenari, AVM kolu, cadde, inen kol
            const float zi = 36.5f;
            float IR(float z) => DnL(z) + LaneW;
            var sides = new[] { new List<Vector2>(), new List<Vector2>(), new List<Vector2>(), new List<Vector2>() };
            float zd = UtZ;
            for (float t = 27f; t < 180f; t += 3f)
            {
                var q = new Vector2(UtX + UtA * Mathf.Cos(t * Mathf.Deg2Rad), UtZ + UtB * Mathf.Sin(t * Mathf.Deg2Rad));
                if (t > 90f && q.x < SideX(OffUp1, q.y)) break;
                sides[0].Add(q); zd = q.y;
            }
            for (int i = 0; i <= 24; i++) { float z = Mathf.Lerp(zd, zi, i / 24f); sides[1].Add(new Vector2(SideX(OffUp1, z), z)); }
            for (int i = 0; i <= 24; i++) sides[2].Add(new Vector2(Mathf.Lerp(SideX(OffUp1, zi), IR(zi), i / 24f), zi));
            for (int i = 0; i <= 24; i++) { float z = Mathf.Lerp(zi, sides[0][0].y, i / 24f); sides[3].Add(new Vector2(IR(z), z)); }
            var ring = new List<Vector2>();
            float[] cut = { 0.45f, 1.6f, 1.8f, 1.6f };   // k. egrinin basindaki kosenin yuvarlatma boyu
            for (int k = 0; k < 4; k++)
            {
                var prev = sides[(k + 3) % 4]; var cur = sides[k]; var corner = cur[0];
                var p0 = prev.FindLast(q => (q - prev[prev.Count - 1]).magnitude >= cut[k]); var p1 = cur.Find(q => (q - corner).magnitude >= cut[k]);
                for (int j = 0; j <= 6; j++) { float t = j / 6f; ring.Add((1 - t) * (1 - t) * p0 + 2 * t * (1 - t) * corner + t * t * p1); }
                var endC = sides[(k + 1) % 4][0]; float endCut = cut[(k + 1) % 4];
                foreach (var q in cur) if ((q - corner).magnitude > cut[k] + 0.05f && (q - endC).magnitude > endCut + 0.05f) ring.Add(q);
            }
            int rn = ring.Count;
            Vector2 RIn(int i) { var d = (ring[(i + 1) % rn] - ring[(i + rn - 1) % rn]).normalized; return new Vector2(d.y, -d.x); }   // ice bakan dik
            for (int i = 0; i < rn; i++)
            {
                int i1 = (i + 1) % rn; Vector2 a = ring[i], b = ring[i1], ai = a + RIn(i) * kw, bi = b + RIn(i1) * kw; var m = i % 3 == 0 ? my : mk;
                m.Quad(V(a.x, -0.05f, a.y), V(b.x, -0.05f, b.y), V(a.x, top, a.y), V(b.x, top, b.y), false);
                m.Quad(V(a.x, top, a.y), V(b.x, top, b.y), V(ai.x, top, ai.y), V(bi.x, top, bi.y), false);
            }
            // adanin ustu: x boyunca dar sutunlar, her sutun kendi alt-ust sinirina kadar
            var mi = new SideMesh();
            float ix0 = float.MaxValue, ix1 = float.MinValue; foreach (var q in ring) { ix0 = Mathf.Min(ix0, q.x); ix1 = Mathf.Max(ix1, q.x); }
            (float lo, float hi) Span(float x)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < rn; i++)
                {
                    Vector2 a = ring[i], b = ring[(i + 1) % rn]; if ((a.x > x) == (b.x > x)) continue;
                    float z = Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x)); lo = Mathf.Min(lo, z); hi = Mathf.Max(hi, z);
                }
                return (lo, hi);
            }
            const int cols = 70, rows = 12;
            for (int c = 0; c < cols; c++)
            {
                float xa = Mathf.Lerp(ix0 + 0.05f, ix1 - 0.05f, c / (float)cols), xb = Mathf.Lerp(ix0 + 0.05f, ix1 - 0.05f, (c + 1f) / cols);
                var (la, ha) = Span(xa); var (lb, hb) = Span(xb); if (la > ha || lb > hb) continue;
                for (int j = 0; j < rows; j++)
                {
                    float a0 = Mathf.Lerp(la, ha, j / (float)rows), a1 = Mathf.Lerp(la, ha, (j + 1f) / rows), b0 = Mathf.Lerp(lb, hb, j / (float)rows), b1 = Mathf.Lerp(lb, hb, (j + 1f) / rows);
                    mi.Quad(V(xa, top - 0.02f, a0), V(xa, top - 0.02f, a1), V(xb, top - 0.02f, b0), V(xb, top - 0.02f, b1), false);
                }
            }
            mi.Build(stat, "SideIsland", B.Lit(Color.white, 0.05f, 0, Tex.Noise("islandpave", new Color(0.55f, 0.53f, 0.49f), 0.12f, 128, 65)), 0.15f);

            // ---- inen kolun sag kenarinda bordur (kosede caddeye kadar doner)
            zs.Clear();
            for (float t = 90f; t > 0.1f; t -= 5f) zs.Add(DnCZ + DnRad * Mathf.Sin(t * Mathf.Deg2Rad));
            for (float z = DnCZ; z >= HillZ0; z -= 2f) zs.Add(z);
            for (int i = 0; i < zs.Count - 1; i++)
            {
                float a = zs[i], b = zs[i + 1]; var m = i % 3 == 0 ? my : mk;
                if (SouthMouth((a + b) / 2)) continue;   // ara sokak agzi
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
            for (float z = 0f; z >= HillZ0; z -= 2f) path.Add((new Vector2(L + RoadRC, z), Vector2.right));
            Vector3 P(int i, float off, float y) { var q = path[i].c + path[i].n * off; return V(q.x, y, q.y); }
            for (int i = 0; i < path.Count - 1; i++)
            {
                var m = i % 3 == 0 ? my : mk; const float oi = OffUp0 + 0.3f;
                if ((path[i].c + path[i].n * oi).y >= SW0 || (path[i + 1].c.y <= DrvZ + 2.5f && path[i].c.y >= DrvZ - 11f)) continue;
                if (NorthOpen((path[i].c.y + path[i + 1].c.y) / 2)) continue;   // durak cebi, Colak Ibrahim Sk.
                m.Quad(P(i, oi, -0.05f), P(i + 1, oi, -0.05f), P(i, oi, 0.18f), P(i + 1, oi, 0.18f), false);
                m.Quad(P(i, oi, 0.18f), P(i + 1, oi, 0.18f), P(i, oi - 0.35f, 0.18f), P(i + 1, oi - 0.35f, 0.18f), false);
            }
            mk.Build(stat, "SideKerb", kerbM, 0.5f); my.Build(stat, "SideKerbYellow", kerbY, 0.5f); me.Build(stat, "SideMedian", earth, 0.12f);
            mg.Build(stat, "SideMedianGrass", B.Lit(Color.white, 0.03f, 0, Tex.Noise("mediandry", new Color(0.5f, 0.5f, 0.26f), 0.24f, 128, 66)), 0.12f);

            // ---- inen kolun cizgileri: iki kenar + ortada kesik serit, caddede dur cizgisi
            void Line(System.Func<float, float> x, float z0, float z1)
            {
                var a = V(x(z0), 0.05f, z0); var b = V(x(z1), 0.05f, z1);
                B.Box(stat, (a + b) / 2, new Vector3(0.15f, 0.01f, (b - a).magnitude + 0.03f), mLine, false, Quaternion.LookRotation(b - a), "SideLine", false);
            }
            float RE(float q) => DnCX - DnRad;                       // sag kenar (agizdaki acilma haric)
            for (float z = 34f; z > HillZ0 + 1f; z -= 2f)
            {
                bool dash = Mathf.RoundToInt((34f - z) / 2f) % 3 == 0;
                if (InJunction(z - 1f)) continue;
                if (z <= UtZ) Line(q => DnL(q) + 0.45f, z, z - 2f);
                if (!SouthMouth(z - 1f)) Line(q => DnArc(DnRad + 0.45f, q), z, z - 2f);
                if (z < -46f && !SouthMouth(z - 1f)) Line(q => RE(q) + DnShift(q), z, z - 2f);   // park yeri cizgisi
                if (dash && z < StopZ - 1f) Line(q => (IR(q) + RE(q) + DnShift(q)) / 2, z, z - 2f);      // caddeye giden iki seridin arasi
                if (z > 14f) Line(q => IR(q) + 0.4f, z, z - 2f);          // ada kenari
                else if (z > -22f || dash) Line(q => IR(q), z, z - 2f);   // donus seridi: agza yakin duz cizgi, yukarida kesik
            }
            void Arc(float rx, float rz, float t0, float t1)
            {
                for (float t = t0; t < t1; t += 6f)
                {
                    Vector3 A(float u) => V(UtX + rx * Mathf.Cos(u * Mathf.Deg2Rad), 0.05f, UtZ + rz * Mathf.Sin(u * Mathf.Deg2Rad));
                    var a = A(t); var b = A(Mathf.Min(t + 6f, t1));
                    B.Box(stat, (a + b) / 2, new Vector3(0.15f, 0.01f, (b - a).magnitude + 0.04f), mLine, false, Quaternion.LookRotation(b - a), "SideLine", false);
                }
            }
            Arc(UtR + 0.45f, UtR + 0.45f, 0f, 180f);      // burnun etrafi
            Arc(UtA - 0.4f, UtB - 0.4f, 30f, 114f);       // donusun dis kenari
            B.Box(stat, new Vector3((IR(StopZ) + RE(StopZ) + 0.6f) / 2, Hill(L, StopZ) + 0.055f, StopZ), new Vector3(RE(StopZ) - IR(StopZ), 0.01f, 0.45f), mLine, false, null, "StopLine", false);

            // ---- adanin donuse ve inen kola bakan kenarlarinda celik oto korkuluk (fotograf)
            var steel = B.Lit(new Color(0.62f, 0.64f, 0.66f), 0.45f, 0.6f);
            void Guard(List<Vector2> pts)
            {
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    var a = V(pts[i].x, 0.85f, pts[i].y); var b = V(pts[i + 1].x, 0.85f, pts[i + 1].y);
                    B.Box(stat, (a + b) / 2, new Vector3(0.08f, 0.32f, (b - a).magnitude + 0.05f), steel, true, Quaternion.LookRotation(b - a), "GuardRail");
                    if (i % 2 == 0) B.Box(stat, a + Vector3.down * 0.3f, new Vector3(0.12f, 0.9f, 0.12f), steel, false, null, "GuardPost", false);
                }
            }
            var guard = new List<Vector2>();
            for (float z = 33f; z > 15.5f; z -= 1.7f) guard.Add(new Vector2(IR(z) - 0.7f, z));
            for (float t = 45f; t <= 108f; t += 7f) guard.Add(new Vector2(UtX + (UtA + 0.7f) * Mathf.Cos(t * Mathf.Deg2Rad), UtZ + (UtB + 0.7f) * Mathf.Sin(t * Mathf.Deg2Rad)));
            Guard(guard);

            // ---- refujdeki camlar: egri govde, koyu ve yayvan tepe
            var bark = B.Lit(Color.white, 0.03f, 0, Tex.Noise("pinebark", new Color(0.3f, 0.2f, 0.14f), 0.2f, 64, 62));
            var needle = B.Lit(Color.white, 0.03f, 0, Tex.Noise("pineleaf", new Color(0.13f, 0.25f, 0.1f), 0.3f, 128, 63), new Vector2(3f, 3f));
            for (float z = 1f; z > -36f; z -= 10.5f)   // camlar sadece asagida; yukarisi seyrek yaprakli agac (ErezMedian)
            {
                float zz = z + (Hash2(z, 2f) - 0.5f) * 4f, x = Mathf.Lerp(SideX(OffUp1, zz), DnL(zz), 0.5f + (Hash2(z, 1f) - 0.5f) * 0.25f);
                Pine(new Vector3(x, Hill(L, zz) + 0.25f, zz), 0.9f + Hash2(z, 3f) * 0.4f, z, bark, needle);
            }

            Pine(new Vector3(UtX - 6f, Hill(L, 28f) + 0.22f, 28f), 1.35f, 71f, bark, needle);   // adadaki buyuk cam
            for (int i = 0; i < 6; i++)   // burundaki alcak calilar
                B.Sphere(stat, new Vector3(UtX + (Hash2(i, 81f) - 0.5f) * 3f, Hill(L, UtZ - i * 1.5f) + 0.55f, UtZ - i * 1.5f), new Vector3(2.2f, 1.1f + Hash2(i, 82f) * 0.5f, 1.9f), mHedge, false, "MedianShrub");

            // ---- sag kenar: kademeli gri duvar, kiremit direkler, ustunde demir parmaklik, arkasinda agac ve calilar
            var plaster = B.Lit(Color.white, 0.08f, 0, Tex.Noise("wallplaster", new Color(0.6f, 0.6f, 0.59f), 0.1f, 64, 64));
            var pillar = B.Lit(new Color(0.5f, 0.27f, 0.2f), 0.15f);
            var rail = B.Lit(new Color(0.72f, 0.73f, 0.74f), 0.4f, 0.3f);
            const float step = 5f;
            for (float z = 14f; z > -4f; z -= step)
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
            for (float z = 34f; z > HillZ0; z -= 4f)
            {
                float z1 = Mathf.Max(z - 4f, HillZ0), xa = HillX1, xb = HillX1, ya = Hill(L, z), yb = Hill(L, z1);
                sk.Quad(new Vector3(xa - 0.2f, ya + 0.02f, z), new Vector3(xb - 0.2f, yb + 0.02f, z1), new Vector3(xa + ya * 1.6f + 0.2f, 0f, z), new Vector3(xb + yb * 1.6f + 0.2f, 0f, z1), true);
            }
            sk.Build(stat, "HillSkirt", grass, 0.1f);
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

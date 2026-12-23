using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Ismail Erez Blv.'nin gercek cevresi (Street View Agu 2025 + uydu + OSM, harita-uzmani raporu): ara sokaklar, minibus cebi, Colak Ibrahim
    /// Sk. / Firin Sk. isikli kavsagi, okul, kafe, park, belediye, cocuk parki, saglik merkezi ve yolun sonunda adliye.
    /// z = gercek dogu - 84; +x = gercek guney. En son kurulur (BuildAnnex'ten sonra) ve Rnd() kullanmaz: agac/araba siralari degismesin.
    /// </summary>
    public partial class MallGenerator
    {
        // ---- yol boyunca kesintiler (z, buyukten kucuge; bordur parcalari 2 m oldugu icin cift sayilar)
        const float JnZ0 = -168f, JnZ1 = -180f, JnZ2 = -186f;      // isikli kavsak ve batisindaki yaya gecidi
        static readonly (float a, float b)[] MedianCuts = { (-74f, -76f), (JnZ0, JnZ2), (-332f, -336f) };
        static readonly (float a, float b)[] SouthMouths = { (-34f, -42f), (-104f, -112f), (-170f, -178f) };   // Rahmi Apak, Rahmi Pasa, Firin Sk.
        static bool In(float z, (float a, float b)[] r) { foreach (var q in r) if (z < q.a && z > q.b) return true; return false; }
        static bool MedianCut(float z) => In(z, MedianCuts);
        static bool SouthMouth(float z) => In(z, SouthMouths);
        static bool InJunction(float z) => z < JnZ0 + 1f && z > JnZ2 - 1f;
        const float BayZ0 = -104f, BayZ1 = -162f, BayD = 3.7f;      // minibus / otobus cebi
        static float BayDepth(float z) => BayD * Mathf.Clamp01(Mathf.Min(BayZ0 - z, z - BayZ1) / 7f);
        /// <summary>AVM tarafinda bordurun olmadigi yerler: durak cebi ve Colak Ibrahim Sk. agzi.</summary>
        static bool NorthOpen(float z) => (z < BayZ0 && z > BayZ1) || (z < JnZ0 && z > JnZ1);

        static float DnShift(float z) => -3.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-14f, -44f, z));   // refuj yukarida daralir; kazanilan serit park yeri

        /// <summary>Colak Ibrahim Sk.'nin inen yokusu ve sevleri: buraya dusen agac/hurda sevin disina kaydirilir (sayilari ve siralari ayni kalir).</summary>
        static Vector3 OffColak(Vector3 p)
        {
            if (p.x > L || p.x < -80f) return p;
            float extra = 0f;
            if (p.x > JoinX0 - 2f && p.z > JoinZ0 - 13f && p.z < EWZ0 + 1f) { extra = (p.z - JoinZ0 + 13f) * 0.4f; p.z = -175f; }   // simdi bina ve servis avlusu olan yer
            if (p.x < -63f && p.z < -130f && p.z > -188f) { p.x = -81f; return p; }
            float lim = 9f + 31f * Mathf.InverseLerp(-66f, 66.5f, p.x), d = p.z + 174f;
            if (Mathf.Abs(d) < lim + 1.5f) p.z = -174f + (d < 0f ? -1f : 1f) * (lim + 2f + extra);
            if (p.x > JoinX0 - 2f && p.z > JoinZ0 - 13f && p.z < EWZ0 + 1f) p.z = -174f - lim - 2f;
            return p;
        }

        float EY(float z) => Hill(L, z);

        /// <summary>Yola dik agiz: bordur yerine kisa rampa, kaldirimin ustunden gecen duz asfalt, sonra zemine inis.</summary>
        void Mouth(string name, float xr, float dir, float z0, float z1, float len, System.Func<float, float> depth = null, float drop = 5.4f)
        {
            var m = new SideMesh();
            float[] d = { -0.25f, 0f, 0.15f, drop, drop + 0.8f, len }, h = { 0.03f, 0.045f, 0.2f, 0.2f,   // ilk parca yolun altina girer: arada catlak kalmasin
                   depth != null ? 0.2f : dir < 0f ? 0.16f : 0.06f, depth != null ? 0.2f : dir < 0f ? 0.16f : 0.06f };
            int n = Mathf.CeilToInt((z0 - z1) / 1f);
            for (int j = 0; j < n; j++)
            {
                float za = Mathf.Lerp(z0, z1, j / (float)n), zb = Mathf.Lerp(z0, z1, (j + 1f) / n);
                for (int i = 0; i < 5; i++)
                {
                    float A(float z, int k) => depth != null ? Mathf.Min(d[k], depth(z)) : d[k];
                    Vector3 P(float z, int k) => new Vector3(xr + dir * A(z, k), EY(z) + (depth != null && depth(z) < 0.15f && k > 1 ? Mathf.Lerp(0.045f, 0.2f, depth(z) / 0.15f) : h[k]), z);
                    if (dir > 0) m.Quad(P(za, i + 1), P(zb, i + 1), P(za, i), P(zb, i), false); else m.Quad(P(za, i), P(zb, i), P(za, i + 1), P(zb, i + 1), false);
                    if (depth != null && i == 1 && depth(za) <= 0.15f && depth(zb) <= 0.15f) break;
                }
            }
            m.Build(stat, name, mAsphalt, 0.1f);
        }

        /// <summary>Yolun ustune cizilen beyaz serit (yokusa yatik).</summary>
        void Paint(float x, float za, float zb, float w)
        {
            var a = new Vector3(x, EY(za) + 0.055f, za); var b = new Vector3(x, EY(zb) + 0.055f, zb);
            B.Box(stat, (a + b) / 2, new Vector3(w, 0.012f, (b - a).magnitude), mLine, false, Quaternion.LookRotation(b - a), "ErezPaint", false);
        }

        void ZebraErez(float z0, float z1)
        {
            for (float x = SX1 + 0.9f; x < SideX(OffUp1, z0) - 0.5f; x += 1.1f) Paint(x, z0, z1, 0.55f);
            for (float x = DnL(z0) + 0.7f; x < DnCX - DnRad - 0.4f; x += 1.1f) Paint(x, z0, z1, 0.55f);
        }

        /// <summary>Kat kat pencere bantli bina govdesi; y0'in altinda zemine kadar temel iner.</summary>
        void Banded(string n, float x0, float x1, float z0, float z1, float y0, int floors, float fh, Material wall, Material band, float fin, float baseY = 0f)
        {
            float h = floors * fh, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = Mathf.Abs(z1 - z0);
            B.Box(stat, new Vector3(cx, (baseY + y0 + h) / 2, cz), new Vector3(w, y0 + h - baseY, d), wall, true, null, n);
            for (int f = 0; f < floors; f++)
                B.Box(stat, new Vector3(cx, y0 + f * fh + fh * 0.55f, cz), new Vector3(w + 0.1f, fh * 0.48f, d + 0.1f), band, false, null, n + "Win", false);
            if (fin > 0f)
            {
                int nz = Mathf.Max(1, Mathf.RoundToInt(d / fin)), nx = Mathf.Max(1, Mathf.RoundToInt(w / fin));
                for (int i = 1; i < nz; i++) B.Box(stat, new Vector3(cx, y0 + h / 2, Mathf.Lerp(z0, z1, i / (float)nz)), new Vector3(w + 0.3f, h, 0.45f), wall, false, null, n + "Fin", false);
                for (int i = 1; i < nx; i++) B.Box(stat, new Vector3(Mathf.Lerp(x0, x1, i / (float)nx), y0 + h / 2, cz), new Vector3(0.45f, h, d + 0.3f), wall, false, null, n + "Fin", false);
            }
            B.Box(stat, new Vector3(cx, y0 + h + 0.35f, cz), new Vector3(w + 0.5f, 0.7f, d + 0.5f), wall, false, null, n + "Roof");
        }

        void Oleander(Vector3 p, float s)
        {
            B.Sphere(stat, p + Vector3.up * 0.8f, new Vector3(1.7f, 1.9f, 2.3f), mHedge, false, "Oleander");
            var fl = B.Lit(s < 0.5f ? new Color(0.95f, 0.94f, 0.92f) : new Color(0.93f, 0.6f, 0.7f), 0.1f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f + s * 6f, e = 0.25f + 0.6f * Hash2(s * 90f + i, 51f);
                B.Sphere(stat, p + new Vector3(Mathf.Cos(a) * 0.85f * Mathf.Cos(e), 0.8f + 0.95f * Mathf.Sin(e), Mathf.Sin(a) * 1.15f * Mathf.Cos(e)), Vector3.one * 0.24f, fl, false, "OleanderFlower", false);
            }
        }

        void Cypress(Vector3 p, float h)
        {
            B.Cyl(stat, p + Vector3.up * 0.6f, 0.14f, 1.4f, mTrunk, true, null, "CypressTrunk");
            B.Sphere(stat, p + Vector3.up * (h / 2 + 0.5f), new Vector3(h * 0.24f, h, h * 0.24f), mHedge, false, "Cypress");
        }

        /// <summary>Refujdeki cift kollu lamba (kollar iki yola uzanir).</summary>
        void DoubleLamp(Vector3 p, Material head)
        {
            B.Cyl(stat, p + Vector3.up * 4.7f, 0.11f, 9.4f, mMetal, true, null, "LampPole");
            foreach (float s in new[] { -1f, 1f })
            {
                B.Box(stat, p + new Vector3(s * 0.95f, 9.35f, 0), new Vector3(1.9f, 0.09f, 0.09f), mMetal, false, null, "LampArm");
                B.Box(stat, p + new Vector3(s * 2.1f, 9.3f, 0), new Vector3(0.8f, 0.13f, 0.32f), head, false, null, "LampHead", false);
                DayNight.Lamps.Add(p + new Vector3(s * 2.1f, 8.9f, 0));
            }
        }

        void Minibus(Vector3 p, float yaw, float tint)
        {
            var g = new GameObject("Minibus").transform; g.SetParent(stat, false); g.localPosition = p;
            g.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(Mathf.Atan(HillSlope(p.z)) * Mathf.Rad2Deg * (Mathf.Abs(yaw) > 90f ? -1f : 1f), 0, 0);
            var body = B.Lit(Color.Lerp(new Color(0.93f, 0.88f, 0.72f), new Color(0.95f, 0.93f, 0.86f), tint), 0.6f, 0.1f); var gl = B.Lit(new Color(0.08f, 0.1f, 0.12f), 0.85f, 0.2f);
            var blk = B.Lit(new Color(0.06f, 0.06f, 0.07f), 0.3f); var blue = B.Lit(new Color(0.12f, 0.3f, 0.62f), 0.5f);
            B.Box(g, new Vector3(0, 1.45f, -0.35f), new Vector3(2f, 2.1f, 5f), body, true, null, "MinibusBody");
            B.Box(g, new Vector3(0, 1f, 2.55f), new Vector3(1.94f, 1.15f, 1.1f), body, true, null, "MinibusNose");
            B.Box(g, new Vector3(0, 1.92f, 2.32f), new Vector3(1.8f, 1.05f, 0.05f), gl, false, Quaternion.Euler(-28f, 0, 0), "MinibusWindscreen", false);
            B.Box(g, new Vector3(0, 1.85f, -0.35f), new Vector3(2.03f, 0.75f, 4.5f), gl, false, null, "MinibusWindows", false);
            foreach (float z in new[] { 1.4f, 0.3f, -0.8f, -1.9f }) B.Box(g, new Vector3(0, 1.85f, z), new Vector3(2.05f, 0.8f, 0.12f), body, false, null, "MinibusPillar", false);
            B.Box(g, new Vector3(0, 0.95f, -0.35f), new Vector3(2.03f, 0.16f, 5.02f), blue, false, null, "MinibusStripe", false);
            B.Box(g, new Vector3(0, 0.45f, 3.12f), new Vector3(1.9f, 0.3f, 0.12f), blk, false, null, "MinibusBumper", false);
            foreach (float x in new[] { -0.92f, 0.92f })
            {
                foreach (float z in new[] { -1.8f, 1.95f }) B.Cyl(g, new Vector3(x, 0.36f, z), 0.36f, 0.24f, mTire, false, Quaternion.Euler(0, 0, 90f), "MinibusWheel");
                B.Box(g, new Vector3(x * 0.8f, 0.95f, 3.11f), new Vector3(0.32f, 0.2f, 0.04f), mWhite, false, null, "MinibusLight", false);
            }
        }

        void StopPole(Vector3 p, float face)
        {
            B.Cyl(stat, p + Vector3.up * 1.5f, 0.045f, 3f, mMetal, true, null, "StopPole");
            B.Box(stat, p + Vector3.up * 2.9f, new Vector3(0.6f, 0.6f, 0.05f), B.Lit(new Color(0.1f, 0.35f, 0.75f), 0.4f), false, null, "StopSign");
            B.Sign(stat, "D", p + new Vector3(0, 2.9f, face * 0.04f), new Vector3(0, 0, face), 0.5f, 0.5f, new Color(0, 0, 0, 0), Color.white, true, 40);
        }

        void BuildIsmailErez()
        {
            float wr = DnCX - DnRad + OffWalk - OffDn1;   // guney kaldiriminin dis kenari
            float edge = SX1 + 0.3f, kerbS = DnCX - DnRad;
            // ---- kaldirim, cep ve sokak agizlari
            RoadMesh("UpperWalk", z => SX1 - 4.6f, z => SX1 + 0.05f, HillZ0, -150f, 0.165f, mPaving, 0.25f, null, 2f);
            Mouth("MinibusBay", edge, -1f, BayZ0, BayZ1, 99f, BayDepth);
            foreach (var (a, b) in SouthMouths) Mouth("SideStreetMouth", kerbS, 1f, a, b, HillX1 - kerbS - 3f);
            Mouth("ColakIbrahimMouth", edge, -1f, JnZ0, JnZ1, edge - 66f);
            BuildColakIbrahim();
            // ---- cizgiler: yaya gecitleri, dur cizgileri, cep
            ZebraErez(JnZ1 - 1f, JnZ2 + 0.6f); ZebraErez(-332f, -336f);
            for (float x = SX1 + 1.1f; x < SideX(OffUp1, 0f) - 1f; x += 0.99f) Paint(x, -165.4f, -165.9f, 1f);
            for (float x = DnL(-188f) + 0.9f; x < kerbS - 3.6f; x += 0.99f) Paint(x, -187.6f, -188.1f, 1f);
            for (float z = BayZ0 - 2f; z > BayZ1 + 2f; z -= 3f) Paint(edge + 0.25f, z, z - 1.5f, 0.15f);
            var stone = B.Lit(new Color(0.72f, 0.7f, 0.66f), 0.2f);   // refuju kesen tas yaya yolu
            B.Box(stat, new Vector3((SideX(OffUp1, 0) + DnL(-75f)) / 2, EY(-75f) + 0.02f, -75f), new Vector3(DnL(-75f) - SideX(OffUp1, 0) - 0.1f, 0.3f, 2f), stone, true, null, "MedianPath");
            ErezSignals(edge, kerbS);
            ErezMedian();
            ErezNorth(edge);
            ErezSouth(wr, kerbS);
            ErezEnd();
            FikretOpposite();
            BuildGreyJoin();
        }

        // Kullanicinin cizimi (Referans/105) + OSM bina hatti: AVM arkasi tek parca, arka duvar z=-145
        const float JoinX0 = -65f, JoinZ0 = -145f;

        /// <summary>Gri bina ile hipermarket blogunun arasini dolduran bolum: gri binayla ayni cati ve panel; arkada mal kabul kapilari.</summary>
        void BuildGreyJoin()
        {
            var panel = B.Lit(new Color(0.6f, 0.62f, 0.64f), 0.3f, 0.1f); var seam = B.Lit(new Color(0.45f, 0.47f, 0.5f), 0.3f, 0.1f);
            var light = B.Lit(new Color(0.78f, 0.8f, 0.82f), 0.3f, 0.1f); var plinth = B.Lit(new Color(0.42f, 0.4f, 0.38f), 0.1f);
            float top = Hill(L, JoinZ0) + 10.5f, x1 = L - 0.3f, xDeck = AnnexPos.x - PkZ0 - 0.1f, deck = PkLv * 3f + 1.1f, zEnd = AnnexPos.z + PkX0;
            float xBack = AnnexPos.x - 9f - 0.1f, zBlock = zEnd + 2f + 0.1f;   // hipermarket blogunun arka ve yan yuzleri
            void Fill(float a, float b, float z0, float z1, float y0) =>
                B.Box(stat, new Vector3((a + b) / 2, (y0 + top) / 2, (z0 + z1) / 2), new Vector3(b - a, top - y0, z1 - z0), panel, true, null, "GreyJoin");
            Fill(xDeck, x1, JoinZ0, EWZ0 + 0.3f, 0f);                    // ana bolum: gri bina, kirmizi arka bina ve otopark arasi
            Fill(JoinX0, xDeck, JoinZ0, zEnd + 0.1f, 0f);                // hipermarketin ucundan koseye
            Fill(xBack, xDeck, zEnd + 0.1f, EWZ0 + 0.3f, deck - 1.2f);   // hipermarketin arkasindaki dar bosluk (katin ustunde)
            Fill(JoinX0, xBack, zEnd + 0.1f, zBlock, deck - 1.2f);       // katin ucu ile blok arasi
            // cephe: derzler, acik renk bantlar, koyu supurgelik
            for (float x = JoinX0 + 6f; x < x1 - 1f; x += 6f) B.Box(stat, new Vector3(x, top / 2, JoinZ0 - 0.02f), new Vector3(0.12f, top - 0.4f, 0.06f), seam, false, null, "GreySeam", false);
            for (float z = JoinZ0 + 6f; z < zEnd; z += 6f) B.Box(stat, new Vector3(JoinX0 - 0.02f, top / 2, z), new Vector3(0.06f, top - 0.4f, 0.12f), seam, false, null, "GreySeam", false);
            void Band(float y, float h, Material m)
            {
                B.Box(stat, new Vector3((JoinX0 + x1) / 2, y, JoinZ0 - 0.06f), new Vector3(x1 - JoinX0 + 0.3f, h, 0.16f), m, false, null, "GreyBand", false);
                B.Box(stat, new Vector3(JoinX0 - 0.06f, y, (JoinZ0 + zEnd) / 2), new Vector3(0.16f, h, zEnd - JoinZ0 + 0.2f), m, false, null, "GreyBand", false);
            }
            Band(top - 0.5f, 1f, light); Band(top - 4.2f, 0.35f, light); Band(12f, 0.35f, light); Band(0.6f, 1.2f, plinth);
            // mal kabul kapilari (arka duvarin alcak bati ucu; yamac dogudaki kismi orter)
            for (int k = 0; k < 4; k++)
            {
                float x = JoinX0 + 6f + k * 6f;
                B.Box(stat, new Vector3(x, 2f, JoinZ0 - 0.1f), new Vector3(3.6f, 4f, 0.12f), seam, false, null, "DockDoor", false);
                for (float y = 0.5f; y < 4f; y += 0.5f) B.Box(stat, new Vector3(x, y, JoinZ0 - 0.18f), new Vector3(3.6f, 0.05f, 0.05f), mDark, false, null, "DockSlat", false);
                B.Box(stat, new Vector3(x, 4.4f, JoinZ0 - 0.9f), new Vector3(4.4f, 0.15f, 1.8f), mDark, false, null, "DockCanopy");
            }
            B.Prism(stat, "ServiceYard", B.Rect(-66.2f, JoinZ0 - 12f, -38f, JoinZ0 + 0.1f), -0.3f, 0.048f, mAsphalt, mAsphalt, 0.1f);   // servis avlusu, Colak Ibrahim Sk.'nin dibine bagli
            // cati: gri binanin catisiyla ayni kot; havalandirma ve isikliklar
            for (float x = xDeck + 14f; x < x1 - 8f; x += 22f)
                for (float z = JoinZ0 + 14f; z < EWZ0 - 8f; z += 22f)
                    if (Hash2(x, z) < 0.6f) B.Box(stat, new Vector3(x, top + 0.9f, z), new Vector3(4f, 1.8f, 6f), seam, false, null, "RoofHVAC");
                    else B.Box(stat, new Vector3(x, top + 0.35f, z), new Vector3(8f, 0.7f, 3f), light, false, null, "RoofSkylight");
        }

        /// <summary>Fikret Yuzatli agzinin karsisi (uydu + OSM): agaclar ve kirmizi catili uc apartman; duz giden yol yok.</summary>
        void FikretOpposite()
        {
            for (int i = 0; i < 9; i++) ETree(new Vector3(206f + i * 4.6f, 0.02f, 31f - Hash2(i, 91f) * 9f), 0.9f + Hash2(i, 92f) * 0.45f, Hash2(i, 93f) * 0.6f);
            var roof = B.Lit(new Color(0.72f, 0.3f, 0.22f), 0.3f);
            for (int i = 0; i < 3; i++)
            {
                float x = 258f + i * 28f, h = 12.4f + i % 2 * 3.1f; int fl = Mathf.RoundToInt(h / 3.1f);
                var m = B.Lit(new Color(0.93f - i * 0.03f, 0.88f - i * 0.02f, 0.78f), 0.3f, 0, Tex.Apartment(), new Vector2(7f, fl));
                B.Box(stat, new Vector3(x, h / 2, 15.5f), new Vector3(24f, h, 22f), m, true, null, "Apartment");
                B.Box(stat, new Vector3(x, h + 0.6f, 15.5f), new Vector3(24.6f, 1.2f, 22.6f), roof, false, null, "AptRoof");
                for (int f = 1; f < fl; f++) B.Box(stat, new Vector3(x, h - f * 3.1f, 15.5f), new Vector3(25.2f, 0.18f, 23.2f), mWhite, false, null, "Balcony", false);
            }
        }

        /// <summary>Kuzeye (AVM'nin arkasina) inen sokak: yamactan asagi iner, dipte otoparkin arkasindaki yaya yoluna baglanir.</summary>
        void BuildColakIbrahim()
        {
            const float xt = 66.5f, xb = -66f, zc = (JnZ0 + JnZ1) / 2f, hw = 5f;
            float top = EY(zc) + 0.16f;   // eski yamacin ust kenarindan (+0.1) yuksek
            float Yx(float x) { float u = Mathf.InverseLerp(xt, xb, x); return Mathf.Lerp(top, 0.05f, u < 0.12f ? u * u / 0.24f / 0.88f : u > 0.88f ? 1f - (1f - u) * (1f - u) / 0.24f / 0.88f : (u - 0.06f) / 0.88f); }
            var road = new SideMesh(); var bank = new SideMesh(); var walk = new SideMesh();
            for (float x = xt; x > xb + 0.1f; x -= 2.5f)
            {
                float x1 = x - 2.5f, ya = Yx(x), yb = Yx(x1);
                // ust kenarda sokak agzinin enine egimine yumusak gecis
                float Lean(float px, float z) => (EY(z) - EY(zc)) * Mathf.Clamp01((px - (xt - 12f)) / 12f);
                Vector3 P(float px, float y, float z, float o) => new Vector3(px, y + o + Lean(px, z), z);
                road.Quad(P(x, ya, zc - hw, 0), P(x1, yb, zc - hw, 0), P(x, ya, zc + hw, 0), P(x1, yb, zc + hw, 0), false);
                foreach (float s in new[] { -1f, 1f })
                {
                    float e = zc + s * hw, w = zc + s * (hw + 2f);
                    walk.Quad(P(x, ya, e, 0.14f), P(x1, yb, e, 0.14f), P(x, ya, w, 0.14f), P(x1, yb, w, 0.14f), s < 0);
                    walk.Quad(P(x, ya, e, -0.05f), P(x1, yb, e, -0.05f), P(x, ya, e, 0.14f), P(x1, yb, e, 0.14f), s < 0);
                    bank.Quad(P(x, ya, w, 0.13f), P(x1, yb, w, 0.13f), new Vector3(x, 0f, w + s * ya * 1.5f), new Vector3(x1, 0f, w + s * yb * 1.5f), s < 0);
                }
                if (Mathf.RoundToInt((xt - x) / 2.5f) % 2 == 0)
                {
                    var a = P(x, ya, zc, 0.012f); var b = P(x1, yb, zc, 0.012f);
                    B.Box(stat, (a + b) / 2, new Vector3(0.14f, 0.012f, (b - a).magnitude * 0.8f), mLine, false, Quaternion.LookRotation(b - a), "ColakLine", false);
                }
            }
            road.Build(stat, "ColakIbrahimSk", mAsphalt, 0.1f); walk.Build(stat, "ColakWalk", mPaving, 0.25f); bank.Build(stat, "ColakBank", mGrass, 0.1f);
            // dipte duz devam: otoparkin arkasindaki tas yola
            B.Prism(stat, "ColakIbrahimAlt", B.Rect(xb - 10f, JnZ1 + 1f, xb + 0.2f, -134f), -0.3f, 0.05f, mAsphalt, mAsphalt, 0.1f);
            B.Cyl(stat, new Vector3(SX1 - 5.08f, EY(-166f) + 1.45f, -166.5f), 0.045f, 2.9f, mMetal, true, null, "SignPost");
            B.Sign(stat, "Çolak İbrahim Sk.", new Vector3(SX1 - 5f, EY(-166f) + 2.6f, -166.5f), Vector3.right, 1.8f, 0.4f, new Color(0.7f, 0.1f, 0.12f), Color.white, true, 30);
        }

        void ErezSignals(float edge, float kerbS)
        {
            var holder = new GameObject("ErezSignals").transform; holder.SetParent(stat, false);
            var keep = stat; stat = holder;
            var turn = Quaternion.Euler(0, 90f, 0); var inv = Quaternion.Inverse(turn);
            // cikanlar: sag (kuzey) kaldirimda kollu direk, isiklar +z'ye bakar; inenler: guney kaldiriminda, -z'ye bakar
            TrafficLight(inv * new Vector3(edge - 1f, EY(-166.5f) + 0.16f, -166.5f), 1f, -1f, false, false, 7f);
            TrafficLight(inv * new Vector3(kerbS + 1f, EY(-187f) + 0.15f, -187f), -1f, 1f, false, false, 9f);
            stat = keep; holder.rotation = turn;
        }

        void ErezMedian()
        {
            var head = B.Unlit(new Color(1f, 0.96f, 0.85f)); var board = B.Lit(new Color(0.12f, 0.12f, 0.13f), 0.3f); var orange = B.Lit(new Color(0.95f, 0.45f, 0.08f), 0.4f);
            float C(float z) => (SideX(OffUp1, z) + DnL(z)) / 2f;
            foreach (float z in new[] { -58f, -88f, -105f, -112f, -133f, -150f }) ETree(new Vector3(C(z), EY(z) + 0.24f, z), 0.85f + Hash2(z, 61f) * 0.3f, Hash2(z, 62f));
            for (float z = -196f; z > HillZ0 + 8f; z -= 14f)
            {
                if (In(z, new[] { (-328f, -340f) })) continue;
                ETree(new Vector3(C(z), EY(z) + 0.24f, z), 0.65f + Hash2(z, 61f) * 0.3f, Hash2(z, 62f));
                for (int i = 0; i < 2; i++) { float oz = z - 4.5f - i * 3f; if (Hash2(oz, 63f) < 0.75f && !In(oz, new[] { (-329f, -339f) })) Oleander(new Vector3(C(oz), EY(oz) + 0.2f, oz), Hash2(oz, 64f)); }
            }
            for (float z = -189f; z > HillZ0 + 6f; z -= 28f) DoubleLamp(new Vector3(C(z), EY(z) + 0.24f, z), head);
            foreach (float z in new[] { -86f, -108f })   // "20" hiz levhasi, turuncu direkli
            {
                var p = new Vector3(C(z) - 0.6f, EY(z) + 0.24f, z);
                B.Cyl(stat, p + Vector3.up * 1.3f, 0.05f, 2.6f, orange, true, null, "SpeedPole");
                B.Cyl(stat, p + new Vector3(0, 2.6f, 0.03f), 0.34f, 0.04f, B.Lit(new Color(0.8f, 0.08f, 0.08f), 0.4f), false, Quaternion.Euler(90f, 0, 0), "SpeedRim", false);
                B.Cyl(stat, p + new Vector3(0, 2.6f, 0.05f), 0.27f, 0.04f, mWhite, false, Quaternion.Euler(90f, 0, 0), "SpeedFace", false);
                B.Sign(stat, "20", p + new Vector3(0, 2.6f, 0.08f), Vector3.forward, 0.4f, 0.32f, new Color(0, 0, 0, 0), Color.black, true, 40);
            }
        }

        // ============================================================ kuzey: durak, kafe, park, belediye
        void ErezNorth(float edge)
        {
            var conc = B.Lit(new Color(0.66f, 0.66f, 0.64f), 0.12f); var wire = B.Lit(new Color(0.5f, 0.53f, 0.55f), 0.4f, 0.5f);
            // cebin arkasinda alcak beton duvar + tel cit
            for (float z = -98f; z > -160f; z -= 4f)
            {
                float y = EY(z - 2f), x = 95.6f; var rot = Quaternion.LookRotation(new Vector3(0, EY(z - 4f) - EY(z), -4f));
                B.Box(stat, new Vector3(x, y + 0.45f, z - 2f), new Vector3(0.25f, 1.1f, 4.02f), conc, true, rot, "BayWall");
                B.Cyl(stat, new Vector3(x, EY(z) + 1.7f, z), 0.04f, 1.8f, wire, false, null, "WirePost");
                foreach (float h in new[] { 1.25f, 1.6f, 1.95f, 2.3f }) B.Box(stat, new Vector3(x, y + h, z - 2f), new Vector3(0.025f, 0.025f, 4f), wire, false, rot, "Wire", false);
            }
            for (int i = 0; i < 4; i++) { float z = -116f - i * 9.5f; Minibus(new Vector3(edge - 2f, EY(z) + 0.2f, z), 180f, Hash2(i, 71f)); }
            StopPole(new Vector3(edge - BayD - 0.8f, EY(-144f) + 0.16f, -144f), 1f);
            for (float z = -190f; z > -372f; z -= 13f)   // kaldirimda iri cinarlar
                if (z < -340f || z > -326f) ETree(new Vector3(SX1 - 3f, EY(z) + 0.16f, z), 1.35f + Hash2(z, 72f) * 0.35f, 0.35f + Hash2(z, 73f) * 0.5f);

            // ---- kafe: koyu ahsap kule, cam salon, tas bahce duvari
            var wood = B.Lit(new Color(0.24f, 0.15f, 0.1f), 0.2f); var gl = B.Lit(new Color(0.14f, 0.18f, 0.2f), 0.85f, 0.2f); var rubble = B.Lit(Color.white, 0.05f, 0, Tex.Noise("rubble", new Color(0.52f, 0.48f, 0.41f), 0.3f, 64, 74), new Vector2(6f, 1f));
            float cy = EY(-210.5f);
            B.Box(stat, new Vector3(80f, cy - 1.75f, -197.5f), new Vector3(26f, 4f, 26f), conc, true, null, "CafeBase");
            float cf = cy + 0.25f;
            B.Box(stat, new Vector3(78f, cf + 1.8f, -200f), new Vector3(14f, 3.6f, 17f), wood, true, null, "CafeHall");
            B.Box(stat, new Vector3(78f, cf + 1.7f, -200f), new Vector3(14.1f, 2.2f, 15.6f), gl, false, null, "CafeGlass", false);
            for (float z = -192.5f; z > -208f; z -= 2.5f) B.Box(stat, new Vector3(85.05f, cf + 1.8f, z), new Vector3(0.2f, 3.6f, 0.2f), wood, false, null, "CafePost", false);
            B.Box(stat, new Vector3(78f, cf + 3.75f, -200f), new Vector3(16f, 0.3f, 19f), wood, false, null, "CafeRoof");
            B.Box(stat, new Vector3(83f, cf + 4.2f, -188.5f), new Vector3(5f, 8.4f, 5f), wood, true, null, "CafeTower");
            B.Box(stat, new Vector3(83f, cf + 6.4f, -188.5f), new Vector3(5.1f, 1.6f, 4f), gl, false, null, "CafeTowerGlass", false);
            B.Box(stat, new Vector3(83f, cf + 8.6f, -188.5f), new Vector3(6.4f, 0.4f, 6.4f), wood, false, null, "CafeTowerRoof");
            B.Sign(stat, "KAFE", new Vector3(85.6f, cf + 4.6f, -188.5f), Vector3.right, 3.4f, 0.9f, new Color(0, 0, 0, 0), new Color(1f, 0.85f, 0.55f), true, 60);
            var canvas = B.Lit(new Color(0.85f, 0.8f, 0.68f), 0.1f);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(89.5f, cf, -191f - i * 4.4f);
                B.Cyl(stat, p + Vector3.up * 1.2f, 0.04f, 2.4f, wood, false, null, "UmbrellaPole"); B.Cyl(stat, p + Vector3.up * 2.4f, 1.5f, 0.1f, canvas, false, null, "Umbrella");
                B.Cyl(stat, p + Vector3.up * 0.72f, 0.5f, 0.06f, wood, true, null, "CafeTable");
                foreach (float s in new[] { -0.85f, 0.85f }) B.Box(stat, p + new Vector3(s, 0.25f, 0), new Vector3(0.42f, 0.5f, 0.42f), wood, true, null, "CafeChair");
            }
            void LowWall(float z0, float z1, float x, float h, float t, Material m, string n)
            {
                for (float z = z0; z > z1 + 0.1f; z -= 4f)
                {
                    float zb = Mathf.Max(z - 4f, z1); var a = new Vector3(x, EY(z) + h / 2 - 0.2f, z); var b = new Vector3(x, EY(zb) + h / 2 - 0.2f, zb);
                    B.Box(stat, (a + b) / 2, new Vector3(t, h + 0.4f, (b - a).magnitude + 0.02f), m, true, Quaternion.LookRotation(b - a), n);
                }
            }
            LowWall(-184f, -211f, 97.8f, 1.1f, 0.4f, rubble, "CafeWall");

            // ---- park: moloz tas duvar, sik agaclar, patika ve banklar
            LowWall(-216f, -237f, 97.8f, 1f, 0.45f, rubble, "ParkWall"); LowWall(-241f, -265f, 97.8f, 1f, 0.45f, rubble, "ParkWall");
            for (int i = 0; i < 15; i++)
            {
                float z = -219f - (i % 8) * 6.1f, x = i < 8 ? 92.5f - Hash2(i, 75f) * 4f : 76f - Hash2(i, 75f) * 7f;
                if (Mathf.Abs(z + 239f) < 2.6f) continue;
                ETree(new Vector3(x, EY(z) + 0.13f, z), 0.95f + Hash2(i, 76f) * 0.4f, Hash2(i, 77f) * 0.4f);
            }
            var sand = B.Lit(new Color(0.78f, 0.74f, 0.66f), 0.1f);
            RoadMesh("ErezParkPath", z => 70f, z => 98.5f, -240.6f, -237.4f, 0.15f, sand, 0.2f, null, 1f);
            RoadMesh("ErezParkPath", z => 82f, z => 85f, -262f, -218f, 0.152f, sand, 0.2f, null, 2f);
            var benchW = B.Lit(new Color(0.5f, 0.32f, 0.18f), 0.3f);
            foreach (float z in new[] { -226f, -233f, -246f, -254f })
            {
                float y = EY(z) + 0.15f;
                B.Box(stat, new Vector3(81.3f, y + 0.43f, z), new Vector3(0.5f, 0.07f, 1.7f), benchW, true, null, "ErezBench");
                B.Box(stat, new Vector3(81.02f, y + 0.75f, z), new Vector3(0.06f, 0.5f, 1.7f), benchW, false, null, "ErezBenchBack");
                foreach (float s in new[] { -0.7f, 0.7f }) B.Box(stat, new Vector3(81.3f, y + 0.2f, z + s), new Vector3(0.45f, 0.42f, 0.08f), mDark, false, null, "ErezBenchLeg");
                BenchSpot(stat, new Vector3(81.3f, y, z), Quaternion.Euler(0, 90f, 0), y + 0.465f);
            }

            // ---- belediye: krem govde, koyu pencere bantlari, alti kolonlu, dogu ucunda kahverengi tas kule
            var cream = B.Lit(new Color(0.9f, 0.86f, 0.76f), 0.15f); var dark = B.Lit(new Color(0.2f, 0.22f, 0.25f), 0.7f, 0.2f); var brown = B.Lit(Color.white, 0.1f, 0, Tex.Noise("beltower", new Color(0.42f, 0.3f, 0.23f), 0.16f, 64, 78), new Vector2(3f, 8f));
            float by = EY(-300f) + 0.15f; const float bz0 = -282f, bz1 = -368f;
            B.Box(stat, new Vector3(67.5f, by / 2f, (bz0 + bz1) / 2), new Vector3(35f, by, bz0 - bz1), conc, true, null, "MunicipalBase");
            B.Box(stat, new Vector3(66f, by + 2f, (bz0 + bz1) / 2), new Vector3(28f, 4f, bz0 - bz1 - 2f), dark, true, null, "MunicipalGround");
            Banded("Municipal", 52f, 84f, bz1, bz0, by + 4f, 4, 3.6f, cream, dark, 4.3f, by + 4f);
            for (float z = bz0 - 2f; z > bz1; z -= 6f) B.Cyl(stat, new Vector3(83.2f, by + 2f, z), 0.35f, 4f, cream, true, null, "MunicipalColumn");
            B.Box(stat, new Vector3(76f, (by + 24f) / 2, -276f), new Vector3(18f, by + 24f, 12f), brown, true, null, "MunicipalTower");
            foreach (float z in new[] { -273f, -276f, -279f }) B.Box(stat, new Vector3(85.03f, by + 12f, z), new Vector3(0.08f, 18f, 0.7f), dark, false, null, "TowerSlit", false);
            B.Sign(stat, "T.C. BAKIRKÖY BELEDİYESİ", new Vector3(84.35f, by + 19.6f, -322f), Vector3.right, 34f, 2.2f, new Color(0, 0, 0, 0), new Color(0.12f, 0.2f, 0.42f), true, 90);
            RoadMesh("MunicipalYard", z => 84f, z => SX1 - 4.5f, bz1, -270f, 0.17f, mAsphalt, 0.1f, null, 2f);
            var white = B.Lit(new Color(0.92f, 0.92f, 0.9f), 0.2f);
            LowWall(-270f, -328f, 98.6f, 0.75f, 0.3f, white, "MunicipalWall"); LowWall(-340f, -368f, 98.6f, 0.75f, 0.3f, white, "MunicipalWall");
            float gy = EY(-342f) + 0.17f;
            B.Box(stat, new Vector3(96.4f, gy + 1.3f, -342f), new Vector3(2.4f, 2.6f, 2.4f), white, true, null, "GateBooth"); B.Box(stat, new Vector3(96.4f, gy + 1.6f, -342f), new Vector3(2.45f, 1f, 1.8f), dark, false, null, "GateBoothGlass", false);
            B.Box(stat, new Vector3(96.4f, gy + 2.7f, -342f), new Vector3(3f, 0.2f, 3f), B.Lit(new Color(0.95f, 0.45f, 0.08f), 0.3f), false, null, "GateBoothRoof");
            B.Cyl(stat, new Vector3(95f, gy + 10f, -325f), 0.13f, 20f, mMetal, true, null, "BigFlagPole");
            B.Box(stat, new Vector3(95f, gy + 17.4f, -328.2f), new Vector3(0.03f, 4f, 6f), B.DoubleSided(B.Lit(Color.white, 0.2f, 0, Tex.TurkishFlag())), false, null, "BigFlag", false);

            // ---- belediyeden sonra: kuru otlu bos arazi, cok renkli dikey cizgili uzun bina
            var strip = B.Lit(new Color(0.93f, 0.93f, 0.92f), 0.2f); float sy = EY(-440f);
            Banded("StripeBlock", 50f, 66f, -486f, -404f, sy, 5, 3.3f, strip, dark, 0f);
            var cols = new[] { new Color(0.85f, 0.25f, 0.2f), new Color(0.95f, 0.7f, 0.15f), new Color(0.2f, 0.55f, 0.75f), new Color(0.35f, 0.65f, 0.3f), new Color(0.55f, 0.35f, 0.65f) };
            for (int i = 0; i < 27; i++) B.Box(stat, new Vector3(66.15f, sy + 8.25f, -405.5f - i * 3f), new Vector3(0.3f, 16.5f, 0.9f), B.Lit(cols[i % 5], 0.25f), false, null, "ColourStripe", false);
            for (float z = -380f; z > HillZ0 + 10f; z -= 11f) ETree(new Vector3(88f - Hash2(z, 79f) * 12f, EY(z) + 0.13f, z), 0.8f + Hash2(z, 80f) * 0.4f, 0.7f);
        }

        // ============================================================ guney: apartmanlar, okul, saha, cocuk parki
        void ErezSouth(float wr, float kerbS)
        {
            float xf = wr + 1.2f;
            var orange = new Color(0.78f, 0.4f, 0.18f); var tile = new Color(0.55f, 0.24f, 0.17f);
            AptBlock(0, -6f, 26f, 4, xf, 9.5f, new Color(0.88f, 0.88f, 0.86f), orange, true);
            // Rahmi Apak ile Rahmi Pasa arasindaki bitisik sira
            AptBlock(1, -44f, 12f, 4, xf, 14f, new Color(0.92f, 0.86f, 0.7f), tile, true);
            AptBlock(2, -56f, 12f, 4, xf, 14f, new Color(0.88f, 0.7f, 0.36f), tile, true);
            AptBlock(3, -68f, 12f, 4, xf, 14f, new Color(0.66f, 0.3f, 0.24f), tile, true);
            AptBlock(4, -80f, 12f, 4, xf, 14f, new Color(0.93f, 0.88f, 0.76f), tile, true);
            AptBlock(5, -92f, 12f, 3, xf, 14f, new Color(0.9f, 0.82f, 0.62f), tile, true);
            // Firin Sk.'dan sonra
            AptBlock(6, -183f, 17f, 5, xf, 14f, new Color(0.27f, 0.28f, 0.31f), new Color(0.93f, 0.45f, 0.1f), true);
            AptBlock(7, -203f, 16f, 4, xf + 2f, 13f, new Color(0.72f, 0.72f, 0.7f), new Color(0.4f, 0.4f, 0.42f), false);
            AptBlock(8, -222f, 16f, 4, xf + 2f, 13f, new Color(0.88f, 0.82f, 0.7f), tile, false);
            for (int i = 0; i < 8; i++)   // saglik merkezinden sonra bej / tugla bloklar
                AptBlock(9 + i, -314f - i * 23f, 17f + i % 3 * 1.5f, 4 + i % 2, xf + 1f, 13f, i % 2 == 0 ? new Color(0.88f, 0.8f, 0.66f) : new Color(0.72f, 0.45f, 0.34f), tile, i % 3 == 0);

            // arka sira: uzaktan sehir bos gorunmesin (basit kutular)
            var rf = B.Lit(tile, 0.15f);
            for (float z = -46f; z > HillZ0 + 16f; z -= 19f)
            {
                if (SouthMouth(z - 1f) || SouthMouth(z - 9f) || SouthMouth(z - 16f) || (z < -98f && z > -167f)) continue;
                int fl = 4 + (int)(Hash2(z, 95f) * 2.99f); float g = EY(z - 8f), h = fl * 3.1f, t = Hash2(z, 96f);
                var m = B.Lit(Color.Lerp(new Color(0.94f, 0.89f, 0.76f), new Color(0.8f, 0.6f, 0.48f), t), 0.2f, 0, Tex.Apartment(), new Vector2(4f, fl));
                B.Box(stat, new Vector3(188f, g + h / 2, z - 8f), new Vector3(14f, h, 15.5f), m, true, null, "Apartment");
                B.Box(stat, new Vector3(188f, g + h + 0.4f, z - 8f), new Vector3(14.8f, 0.8f, 16.2f), rf, false, null, "AptRoof");
                B.Box(stat, new Vector3(188f, g - 1.4f, z - 8f), new Vector3(14f, 3f, 15.5f), rf, false, null, "AptBase");
            }

            var conc = B.Lit(new Color(0.68f, 0.67f, 0.64f), 0.1f); var dark = B.Lit(new Color(0.2f, 0.23f, 0.27f), 0.7f, 0.2f);
            // ---- okul: yola dik, 3 kat; onunde istinat duvari, bahce, bayrak
            float s0 = -113.5f, s1 = -163f;
            for (float z = s0; z > s1 + 0.1f; z -= 4.5f)
            {
                float a = EY(z), b = EY(z - 4.5f); var d = new Vector3(0, b - a, -4.5f);
                B.Box(stat, new Vector3(wr + 0.3f, (a + b) / 2 + 0.7f, z - 2.25f), new Vector3(0.4f, 1.9f, d.magnitude + 0.02f), conc, true, Quaternion.LookRotation(d), "SchoolWall");
                foreach (float h in new[] { 1.85f, 2.15f }) B.Box(stat, new Vector3(wr + 0.3f, (a + b) / 2 + h, z - 2.25f), new Vector3(0.05f, 0.05f, d.magnitude), mMetal, false, Quaternion.LookRotation(d), "SchoolRail", false);
            }
            float sy = EY(-137f) + 0.1f;
            Banded("School", 146f, 184f, -134f, -119f, sy, 3, 3.5f, B.Lit(new Color(0.93f, 0.89f, 0.78f), 0.15f), dark, 3.8f, EY(-119f) - 1f);
            B.Box(stat, new Vector3(145.9f, sy + 5.2f, -126.5f), new Vector3(0.25f, 10.6f, 3.4f), B.Lit(new Color(0.75f, 0.28f, 0.2f), 0.2f), false, null, "SchoolPortal");
            B.Sign(stat, "İBNİ SİNA İLKOKULU", new Vector3(145.72f, sy + 9.6f, -126.5f), Vector3.left, 13f, 0.95f, new Color(0.95f, 0.95f, 0.93f), new Color(0.12f, 0.2f, 0.45f), true, 60);
            B.Cyl(stat, new Vector3(141.5f, sy + 4f, -138f), 0.06f, 8f, mMetal, true, null, "SchoolFlagPole");
            B.Box(stat, new Vector3(141.5f, sy + 7.3f, -139.1f), new Vector3(0.02f, 1.3f, 2f), B.DoubleSided(B.Lit(Color.white, 0.2f, 0, Tex.TurkishFlag())), false, null, "SchoolFlag", false);
            // mavi-gri basketbol sahasi
            float hy = EY(-161f) + 0.12f; var court = B.Lit(new Color(0.36f, 0.45f, 0.55f), 0.15f);
            B.Box(stat, new Vector3(158f, hy - 0.6f, -151.5f), new Vector3(29f, 1.2f, 17f), court, true, null, "SchoolCourt");
            void CLine(float x, float z, float w, float d) => B.Box(stat, new Vector3(x, hy + 0.008f, z), new Vector3(w, 0.012f, d), mLine, false, null, "CourtLine", false);
            CLine(158f, -144f, 26f, 0.08f); CLine(158f, -159f, 26f, 0.08f); CLine(145f, -151.5f, 0.08f, 15f); CLine(171f, -151.5f, 0.08f, 15f); CLine(158f, -151.5f, 0.08f, 15f);
            foreach (float s in new[] { -1f, 1f })
            {
                float hx = 158f + s * 13.2f, bx = hx - s * 1.2f;
                CLine(hx - s * 5.8f, -151.5f, 0.08f, 4.9f); CLine(hx - s * 3f, -149.05f, 5.6f, 0.08f); CLine(hx - s * 3f, -153.95f, 5.6f, 0.08f);
                B.Cyl(stat, new Vector3(hx, hy + 1.7f, -151.5f), 0.09f, 3.4f, mDark, true, null, "HoopPole");
                B.Box(stat, new Vector3(hx - s * 0.6f, hy + 3.3f, -151.5f), new Vector3(1.2f, 0.1f, 0.1f), mDark, false, null, "HoopArm");
                B.Box(stat, new Vector3(bx, hy + 3.5f, -151.5f), new Vector3(0.06f, 1.1f, 1.8f), mWhite, true, null, "Backboard");
                for (int i = 0; i < 10; i++) { float a = i * 36f * Mathf.Deg2Rad; B.Box(stat, new Vector3(bx - s * 0.32f + Mathf.Cos(a) * 0.23f, hy + 3.05f, -151.5f + Mathf.Sin(a) * 0.23f), new Vector3(0.03f, 0.03f, 0.15f), B.Lit(new Color(0.9f, 0.3f, 0.1f), 0.3f), false, Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), "HoopRing", false); }
            }
            for (int i = 0; i < 6; i++) ETree(new Vector3(140.6f, EY(-116f - i * 9f) + 0.05f, -116f - i * 9f), 0.85f + Hash2(i, 83f) * 0.3f, Hash2(i, 84f));
            StopPole(new Vector3(kerbS + 0.7f, EY(-140f) + 0.15f, -140f), -1f);

            // ---- cocuk parki: kirmizi alcak cit, kaucuk zeminler, salincak, kaydirak, serviler
            var red = B.Lit(new Color(0.8f, 0.14f, 0.12f), 0.35f);
            for (float z = -241f; z > -286f; z -= 3f)
            {
                if (Mathf.Abs(z + 262f) < 2f) continue;   // giris
                float y = EY(z - 1.5f) + 0.05f; var rot = Quaternion.LookRotation(new Vector3(0, EY(z - 3f) - EY(z), -3f));
                foreach (float h in new[] { 0.35f, 0.75f }) B.Box(stat, new Vector3(wr + 0.4f, y + h, z - 1.5f), new Vector3(0.06f, 0.08f, 3f), red, h > 0.5f, rot, "PlayFence", false);
                B.Box(stat, new Vector3(wr + 0.4f, EY(z) + 0.45f, z), new Vector3(0.09f, 0.95f, 0.09f), red, false, null, "PlayFencePost", false);
            }
            var pads = new[] { new Color(0.85f, 0.35f, 0.2f), new Color(0.2f, 0.5f, 0.75f), new Color(0.3f, 0.65f, 0.35f) }; var pc = new[] { new Vector2(150f, -250f), new Vector2(152f, -264f), new Vector2(150f, -277f) };
            for (int i = 0; i < 3; i++) B.Cyl(stat, new Vector3(pc[i].x, EY(pc[i].y - 5.5f) - 0.2f, pc[i].y), 5.6f, 0.7f, B.Lit(pads[i], 0.05f), true, null, "PlayPad");
            float PY(int i) => EY(pc[i].y - 5.5f) + 0.15f;
            var yel = B.Lit(new Color(0.95f, 0.75f, 0.12f), 0.4f); var blu = B.Lit(new Color(0.15f, 0.4f, 0.8f), 0.4f);
            {   // salincak
                float y = PY(0);
                foreach (float s in new[] { -2.4f, 2.4f }) foreach (float l in new[] { -14f, 14f }) B.Cyl(stat, new Vector3(150f - Mathf.Sin(l * Mathf.Deg2Rad) * 1.2f, y + 1.2f, -250f + s), 0.06f, 2.5f, red, true, Quaternion.Euler(0, 0, l), "SwingLeg");
                B.Cyl(stat, new Vector3(150f, y + 2.42f, -250f), 0.06f, 5f, red, false, Quaternion.Euler(90f, 0, 0), "SwingBeam");
                foreach (float s in new[] { -1.1f, 1.1f })
                {
                    foreach (float q in new[] { -0.22f, 0.22f }) B.Cyl(stat, new Vector3(150f, y + 1.45f, -250f + s + q), 0.012f, 1.95f, mMetal, false, null, "SwingChain", false);
                    B.Box(stat, new Vector3(150f, y + 0.48f, -250f + s), new Vector3(0.3f, 0.05f, 0.5f), blu, false, null, "SwingSeat");
                }
            }
            {   // kaydirakli kule
                float y = PY(1); var c = new Vector3(152f, y, -264f);
                B.Box(stat, c + Vector3.up * 1.4f, new Vector3(1.6f, 0.12f, 1.6f), blu, true, null, "PlayDeck");
                foreach (float a in new[] { -0.75f, 0.75f }) foreach (float b in new[] { -0.75f, 0.75f }) B.Cyl(stat, c + new Vector3(a, 1.5f, b), 0.06f, 3f, yel, true, null, "PlayPost");
                B.Box(stat, c + Vector3.up * 3.15f, new Vector3(2f, 0.12f, 2f), red, false, Quaternion.Euler(0, 45f, 0), "PlayRoof");
                B.Box(stat, c + new Vector3(-2f, 0.75f, 0), new Vector3(2.8f, 0.07f, 0.7f), yel, true, Quaternion.Euler(0, 0, 28f), "Slide");
                foreach (float s in new[] { -0.36f, 0.36f }) B.Box(stat, c + new Vector3(-2f, 0.88f, s), new Vector3(2.8f, 0.22f, 0.05f), yel, false, Quaternion.Euler(0, 0, 28f), "SlideSide");
                for (int i = 0; i < 5; i++) B.Box(stat, c + new Vector3(0.95f + (4 - i) * 0.1f, 0.25f + i * 0.28f, 0), new Vector3(0.08f, 0.06f, 0.8f), red, false, null, "PlayRung");
            }
            {   // tahterevalli
                float y = PY(2);
                B.Cyl(stat, new Vector3(150f, y + 0.25f, -277f), 0.18f, 0.5f, blu, true, null, "SeesawBase");
                B.Box(stat, new Vector3(150f, y + 0.55f, -277f), new Vector3(3.4f, 0.08f, 0.28f), yel, true, Quaternion.Euler(0, 0, 9f), "Seesaw");
            }
            for (int i = 0; i < 9; i++) { float z = -241.5f - i * 5.4f; Cypress(new Vector3(166f + Hash2(i, 85f) * 5f, EY(z), z), 6f + Hash2(i, 86f) * 3f); }
            for (int i = 0; i < 5; i++) { float z = -244f - i * 9.5f; ETree(new Vector3(141.5f + Hash2(i, 87f) * 1.5f, EY(z) + 0.02f, z), 0.9f + Hash2(i, 88f) * 0.3f, 0.3f); }

            // ---- aile sagligi merkezi
            float my = EY(-300f) + 0.1f;
            Banded("Health", 146f, 164f, -310f, -290f, my, 2, 3.4f, B.Lit(new Color(0.94f, 0.94f, 0.92f), 0.2f), dark, 3.3f, my - 3f);
            B.Sign(stat, "AİLE SAĞLIĞI MERKEZİ", new Vector3(145.75f, my + 6.4f, -300f), Vector3.left, 12f, 0.9f, new Color(0.8f, 0.1f, 0.12f), Color.white, true, 60);
            B.Box(stat, new Vector3(145.8f, my + 1.25f, -300f), new Vector3(0.12f, 2.5f, 2.4f), dark, false, null, "HealthDoor", false);

            // ---- guney kenarda park etmis arabalar (yokus asagi bakar)
            var paints = new[] { new Color(0.93f, 0.94f, 0.95f), new Color(0.35f, 0.37f, 0.4f), new Color(0.12f, 0.12f, 0.13f), new Color(0.6f, 0.12f, 0.1f), new Color(0.7f, 0.72f, 0.74f) };
            int k = 0;
            for (float z = -53f; z > -400f; z -= 6.6f)
            {
                if (Hash2(z, 89f) < 0.45f) continue;
                bool blocked = InJunction(z - 3f) || InJunction(z + 3f) || SouthMouth(z - 4f) || SouthMouth(z + 4f) || SouthMouth(z) || (z < -327f && z > -341f) || (z < -133f && z > -147f);
                if (blocked) continue;
                ErezParked(new Vector3(kerbS - 1.25f, EY(z) + 0.04f, z), 0f, paints[k % paints.Length], k++);
            }
            for (int i = 0; i < 5; i++) { float z = -291f - i * 6.2f; ErezParked(new Vector3(92f, EY(z) + 0.17f, z), 90f, paints[(k + i) % paints.Length], k + i); }   // belediye otoparki
        }

        void ErezParked(Vector3 p, float yaw, Color c, int i)
        {
            int keep = carModelIdx; carModelIdx = 2 + i * 3 % 7 + i;
            lightCars = i % 2 == 1 || Mathf.Abs(yaw) > 1f;   // yarisi hafif model: cok sayida gercek model ekran kartini zorluyor
            var g = Hatchback(stat, p, yaw, c);
            lightCars = false;
            LootSpots.All.RemoveAt(LootSpots.All.Count - 1);
            carModelIdx = keep;
            if (Mathf.Abs(yaw) < 1f) g.localRotation = Quaternion.LookRotation(new Vector3(0, EY(p.z + 1f) - EY(p.z - 1f), 2f));
        }

        /// <summary>Yolun gorunen sonu: karsida buyuk pembe-kahve adliye binasi.</summary>
        void ErezEnd()
        {
            var wall = B.Lit(new Color(0.66f, 0.47f, 0.4f), 0.15f); var win = B.Lit(new Color(0.24f, 0.24f, 0.28f), 0.7f, 0.2f); float y = EY(HillZ0) - 2f;
            Banded("Courthouse", 40f, 176f, HillZ0 - 74f, HillZ0 - 46f, y, 8, 4f, wall, win, 5f);
            Banded("CourthouseMid", 88f, 130f, HillZ0 - 46.5f, HillZ0 - 40f, y, 9, 4f, B.Lit(new Color(0.76f, 0.6f, 0.52f), 0.15f), win, 6f);
            B.Sign(stat, "BAKIRKÖY ADALET SARAYI", new Vector3(109f, y + 37.6f, HillZ0 - 39.6f), Vector3.forward, 38f, 2.6f, new Color(0, 0, 0, 0), new Color(0.96f, 0.93f, 0.86f), true, 90);
        }
    }
}

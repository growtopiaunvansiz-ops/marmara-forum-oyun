using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Yuvarlak binanin yaninda ek bina (fotograftaki gibi): gri cok katli otoparkin uzerinde
    /// yildizli koyu kirmizi iki blok ("marmara forum" logosu ve hipermarket tabelasi), aralarinda koyu cam.
    /// Yuvarlak binanin hemen guneyinde, caddeye dik uzanir; ana yuzu batiya bakar. Kendi rastgele sayisini kullanir (dunyanin geri kalani degismesin).
    /// </summary>
    public partial class MallGenerator
    {
        // ek bina: x (bati -> dogu), z (bina arkasi -> cadde kaldirimi SW0=36)
        const float PkX0 = -182f, PkX1 = -107f, PkZ0 = 2f, PkZ1 = 29f, PkLv = 3.6f;
        // bina yerel eksende kurulur, sonra yuvarlak binanin hemen guneyine yatay (caddeye dik) yerlestirilir:
        // yerel +x -> dunya +z (yuvarlak binaya dogru), yerel +z (ana yuz) -> dunya -x (batiya bakar)
        static readonly Vector3 AnnexPos = new Vector3(-49.5f, 0, 66.5f);
        static readonly Quaternion AnnexRot = Quaternion.Euler(0, -90f, 0);

        /// <summary>Rastgele agac bu alana dusmesin (ek bina). Tree() rastgele sayiyi yine ceker.</summary>
        static bool InAnnexClear(Vector3 p) => p.x > -86f && p.x < -45f && p.z > -132f && p.z < -36f
            || p.x > FrontDeckX0 - 16f && p.x < -L - 20f && p.z > FrontDeckZ0 - 4f && p.z < 36f
            || Mathf.Abs(p.x - BridgeX2) < 12f && p.z > SW0 - 40f && p.z < AV3 + 42f
            || p.x > LotX0 - 2f && p.x < LotX1 + 2f && p.z > LotZ0 - 2f && p.z < LotZ1
            || p.x > EWX0 - 3f && p.x < EWX1 + 3f && p.z > EWZ0 - 3f && p.z < EWZ1 + 1f;

        // AVM'nin arkasinda yan yola kadar uzanan devami (Ismail Erez Blv. street view) ve yokustaki otopark girisi
        const float EWX0 = -44f, EWX1 = 93f, EWZ0 = -74f, EWZ1 = -34f;   // kisa kirmizi cephe
        const float DrvZ = -8f;                 // otopark giris yolunun kaldirimi gectigi yer (yan yol)
        // otopark rampasi: kaldirimin icinde, kirmizi cepheye paralel (x RmpX0..RmpX1); RmpZ0'dan RmpZ1'e iner, sonra yer altina girer
        const float RmpX0 = 95f, RmpX1 = 101f, RmpZ0 = -28f, RmpZ1 = -58f, RmpY = 7f;
        static bool InGarageRamp(float x, float z) => x > RmpX0 && x < RmpX1 && z > RmpZ1 && z < RmpZ0;

        // katli otoparkin guneye (bina arkasina) dogru buyutulmus kismi: ayni katlar, on otoparkla birlesik (gri cizim + uydu)
        const float LotX0 = -232f, LotX1 = -79f, LotZ0 = -152f, LotZ1 = FrontDeckZ0;

        // yuvarlak binanin batisinda, caddenin kenarindaki buyuk katli otopark (kullanicinin cizimi: binanin iki yanindan kaldirim boyunca batiya)
        const float FrontDeckX0 = -232f, FrontDeckX1 = -106f, FrontDeckZ0 = -34f, FrontDeckZ1 = 31f;
        // bati ucu: otoparkin cadde tarafindaki rampanin yol seviyesindeki ucu ve caddenin uzerindeki kopru
        const float RampX0 = -192f, BridgeX2 = -237f;   // kopru otoparkin bati ucunda, rampa kaldirim boyunca kopruye cikar

        void BuildAnnex()
        {
            var r = new System.Random(5150);
            float R01() => (float)r.NextDouble();
            var holder = new GameObject("Annex").transform;
            holder.SetParent(stat, false);
            holder.localPosition = AnnexPos; holder.localRotation = AnnexRot;
            var keep = stat; stat = holder;   // asagidakiler yerel eksende kurulur
            try { BuildBackBlocks(); BuildParkingDeck(PkX0, PkX1, PkZ0, PkZ1); }
            finally { stat = keep; }
            // caddenin kenarindaki buyuk otopark: kaldirimla arasinda cimen serit, cali ve agaclar (fotograftaki gibi)
            BuildParkingDeck(FrontDeckX0, FrontDeckX1, FrontDeckZ0, FrontDeckZ1, openZ0: true);
            BuildParkingDeck(LotX0, LotX1, LotZ0, LotZ1, openZ1: true);   // guney uzantisi: katlar aradaki duvar olmadan birlesir
            DeckToDrum();
            DrumToAnnex();
            BuildWestEnd(r);
            DeckRoofDress(r);
            BuildEastWing();
            for (float x = FrontDeckX0 + 3f; x < FrontDeckX1 - 3f; x += 7f)
            {
                B.Sphere(stat, new Vector3(x + R01() * 2f, 0.7f, FrontDeckZ1 + 2.6f), new Vector3(3.2f, 1.5f, 1.8f), mHedge, false, "DeckHedge");
                if (R01() < 0.45f) ETree(new Vector3(x + R01() * 3f, 0, FrontDeckZ1 + 3.2f), 0.8f + R01() * 0.3f, R01());
            }
            for (float z = FrontDeckZ0; z < FrontDeckZ1; z += 9f)
                ETree(new Vector3(FrontDeckX0 - 18f - R01() * 3f, 0, z + R01() * 3f), 0.9f + R01() * 0.4f, R01());
            // binanin arkasinda ve guney ucunda agaclar (fotograftaki yesillik)
            for (float x = PkX0 - 6f; x < PkX1; x += 8f)
                ETree(holder.TransformPoint(new Vector3(x + R01() * 3f, 0, PkZ0 - 5f - R01() * 4f)), 0.9f + R01() * 0.5f, R01());
            for (float z = PkZ0; z < PkZ1; z += 8f)
                ETree(holder.TransformPoint(new Vector3(PkX0 - 16f - R01() * 3f, 0, z + R01() * 3f)), 0.9f + R01() * 0.4f, R01());
            // ana yuzun onunde cali sirasi
            for (float x = PkX0 + 2f; x < PkX1 - 2f; x += 4f)
                B.Sphere(holder, new Vector3(x + R01(), 0.6f, PkZ1 + 3.5f), new Vector3(2.6f, 1.3f, 1.6f), mHedge, false, "AnnexShrub");
        }

        /// <summary>Otoparkin dogu ucu ile yuvarlak bina arasi: kapali mavi-gri blok (street view'deki gibi).</summary>
        void DeckToDrum()
        {
            // otopark ile yuvarlak bina arasi (street view): koyu mavi-gri kapali blok, ustunde korkuluk, onunde binaya dogru
            // yukselen cimen sev, duvarda panjur, onunde klima uniteleri ve kapi; otoparkin zemin katinda serit pencere
            var wall = B.Lit(Color.white, 0.2f, 0.05f, Tex.Noise("bluegrey", new Color(0.36f, 0.39f, 0.48f), 0.05f, 64, 17));
            var grass = B.Lit(Color.white, 0.05f, 0, Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5));
            var white = B.Lit(new Color(0.88f, 0.89f, 0.9f), 0.3f);
            var grille = B.Lit(new Color(0.25f, 0.27f, 0.3f), 0.3f, 0.4f);
            var glass = B.Lit(new Color(0.22f, 0.3f, 0.38f), 0.85f, 0.4f);
            const float rr = R + 0.6f, step = 2f, top = PkLv * 3f + 1.1f;
            for (float z = FrontDeckZ0; z < FrontDeckZ1 - 0.01f; z += step)
            {
                float z1 = Mathf.Min(z + step, FrontDeckZ1), zn = Mathf.Min(Mathf.Abs(z), Mathf.Abs(z1));
                if (z < 0f && z1 > 0f) zn = 0f;
                if (zn >= rr) continue;
                float xe = -L - Mathf.Sqrt(rr * rr - zn * zn);
                float len = xe - FrontDeckX1;
                if (len < 0.2f) continue;
                B.Box(stat, new Vector3(FrontDeckX1 + len / 2, top / 2, (z + z1) / 2), new Vector3(len + 0.05f, top, z1 - z), wall, true, null, "LinkBlock");
            }
            // cadde tarafi yuz (z = FrontDeckZ1): yuzun dogu ucu binanin duvari
            float zf = FrontDeckZ1 + 0.03f, xEnd = -L - Mathf.Sqrt(rr * rr - (FrontDeckZ1 - 1f) * (FrontDeckZ1 - 1f));
            float fx0 = FrontDeckX1, fx1 = xEnd, fw = fx1 - fx0;
            // ustte korkuluk
            B.Box(stat, new Vector3((fx0 + fx1) / 2, top + 1f, zf - 0.1f), new Vector3(fw, 0.06f, 0.06f), mRail, false, null, "LinkRail", false);
            for (float x = fx0; x < fx1; x += 2f)
                B.Box(stat, new Vector3(x, top + 0.5f, zf - 0.1f), new Vector3(0.05f, 1f, 0.05f), mRail, false, null, "LinkRailPost", false);
            // havalandirma panjurlari (koyu, yatay latali)
            foreach (float px in new[] { fx0 + fw * 0.42f, fx0 + fw * 0.52f })
            {
                B.Box(stat, new Vector3(px, 8.2f, zf), new Vector3(2.8f, 1.1f, 0.06f), grille, false, null, "LinkLouver", false);
                for (float y = 7.75f; y < 8.7f; y += 0.18f)
                    B.Box(stat, new Vector3(px, y, zf + 0.04f), new Vector3(2.8f, 0.05f, 0.05f), mDark, false, null, "LinkLouverSlat", false);
            }
            // klima uniteleri (beyaz kutular, on yuzde izgara)
            for (int i = 0; i < 3; i++)
            {
                float ax = fx0 + fw * 0.3f + i * 2.1f;
                B.Box(stat, new Vector3(ax, 0.95f, zf + 0.7f), new Vector3(1.9f, 1.9f, 1.1f), white, true, null, "AcUnit");
                B.Box(stat, new Vector3(ax, 1.05f, zf + 1.26f), new Vector3(1.6f, 1.4f, 0.02f), grille, false, null, "AcGrille", false);
                B.Box(stat, new Vector3(ax, 0.1f, zf + 0.7f), new Vector3(2.1f, 0.2f, 1.3f), mPaving, false, null, "AcBase", false);
            }
            // kucuk kapi ve yaninda havalandirma kutusu
            B.Box(stat, new Vector3(fx0 + fw * 0.62f, 1.4f, zf), new Vector3(1.1f, 2.4f, 0.06f), white, false, null, "LinkDoor", false);
            B.Box(stat, new Vector3(fx0 + fw * 0.55f, 0.55f, zf + 0.5f), new Vector3(2.4f, 1.1f, 1f), white, true, null, "LinkVentBox");
            // binaya dogru yukselen cimen sev (dogu ucta, duvarin onunde); ust kenarinda cali
            float s0 = fx0 + fw * 0.68f, s1 = fx1 + 1f, sh = top - 0.6f;
            float sl = Mathf.Sqrt((s1 - s0) * (s1 - s0) + sh * sh), ang = Mathf.Atan2(sh, s1 - s0) * Mathf.Rad2Deg;
            var srot = Quaternion.Euler(0, 0, ang);
            B.Box(stat, new Vector3((s0 + s1) / 2, sh / 2, zf + 1.6f) + srot * new Vector3(0, -0.6f, 0), new Vector3(sl, 1.2f, 3.4f), grass, true, srot, "LinkSlope");
            B.Box(stat, new Vector3(s1 - 0.5f, sh / 2, zf + 1.6f), new Vector3(1.2f, sh, 3.4f), grass, true, null, "LinkSlopeEnd");
            for (float t = 0.15f; t < 1f; t += 0.14f)
                B.Sphere(stat, new Vector3(Mathf.Lerp(s0, s1, t), sh * t + 0.35f, zf + 0.6f), new Vector3(1.6f, 0.8f, 1.1f), mHedge, false, "LinkSlopeHedge");
            // otoparkin zemin katinda cadde tarafina bakan serit pencere (ofis bolumu)
            float wx0 = FrontDeckX1 - 48f, wx1 = FrontDeckX1 - 2f, wz = FrontDeckZ1 - 0.2f;
            B.Box(stat, new Vector3((wx0 + wx1) / 2, 1.9f, wz), new Vector3(wx1 - wx0, 1.8f, 0.1f), glass, true, null, "DeckOfficeGlass");
            B.Box(stat, new Vector3((wx0 + wx1) / 2, 1.9f, wz - 1.5f), new Vector3(wx1 - wx0, 3.2f, 0.2f), wall, true, null, "DeckOfficeWall");
            for (float x = wx0; x <= wx1 + 0.01f; x += 1.5f)
                B.Box(stat, new Vector3(x, 1.9f, wz + 0.07f), new Vector3(0.08f, 1.8f, 0.06f), white, false, null, "DeckOfficeMullion", false);
            B.Box(stat, new Vector3((wx0 + wx1) / 2, 2.85f, wz + 0.07f), new Vector3(wx1 - wx0, 0.1f, 0.08f), white, false, null, "DeckOfficeHead", false);
        }

        /// <summary>Yuvarlak bina ile arkasindaki ek bina / otopark arasindaki cimenli bosluk: otopark yuksekliginde kapali blok,
        /// ustunde cam kulenin yuvarlak binaya kadar devami ve kirmizi cepheye baglanan bolum (tek bina gibi).</summary>
        void DrumToAnnex()
        {
            var wall = B.Lit(Color.white, 0.2f, 0.05f, Tex.Noise("bluegrey", new Color(0.36f, 0.39f, 0.48f), 0.05f, 64, 17));
            var brick = B.Lit(Color.white, 0.25f, 0.05f, Tex.Noise("wingred", new Color(0.62f, 0.27f, 0.18f), 0.08f, 64, 41));
            var darkGlass = B.Lit(new Color(0.16f, 0.2f, 0.25f), 0.85f, 0.4f);
            var roof = B.Lit(new Color(0.55f, 0.56f, 0.57f), 0.1f);
            const float top = PkLv * 3f + 1.1f, zIn = -R + 0.3f;       // zIn: AVM duvarinin biraz icine kadar
            float zA = AnnexPos.z + PkX1, xA = AnnexPos.x - PkZ0;      // ek binanin kuzey ve dogu kenari
            void Fill(float x0, float x1, float z0, float z1, float y0, float y1, Material m, string n) =>
                B.Box(stat, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), m, true, null, n);
            Fill(FrontDeckX1, LotX1, LotZ1, -31.9f, 0, top, wall, "DrumFill");            // guney otoparki ile mavi blok arasi
            Fill(LotX1, -71f, zA, -31.9f, 0, top, wall, "DrumFill");
            Fill(-71f, EWX0, zA, zIn, 0, top, wall, "DrumFill");
            Fill(xA, EWX0, EWZ0, zA, 0, top, wall, "DrumFill");                            // ek bina ile kirmizi cephe arasi
            // ust kisim: cam kulenin (x -71..-59) devami ve arkasinda kirmizi blok
            const float gx0 = -71f, gx1 = -59f, gTop = 25f, bTop = H + 2f;
            float gz0 = zA - 1.1f;
            Fill(gx0, gx1, gz0, zIn, top, gTop, darkGlass, "DrumLinkGlass");
            Fill(gx1, EWX0, zA, zIn, top, bTop, brick, "DrumLinkRed");
            B.Box(stat, new Vector3((gx1 + EWX0) / 2, bTop + 0.3f, (zA + zIn) / 2), new Vector3(EWX0 - gx1 - 0.4f, 0.6f, zIn - zA - 0.4f), roof, false, null, "DrumLinkRoof", false);
            for (float z = gz0 + 1.5f; z < zIn; z += 1.5f)
                B.Box(stat, new Vector3(gx0 - 0.04f, (top + gTop) / 2, z), new Vector3(0.08f, gTop - top, 0.08f), mDark, false, null, "DrumLinkMullion", false);
            for (float y = PkLv * 3f + 3f; y < gTop; y += 3.2f)
                B.Box(stat, new Vector3(gx0 - 0.04f, y, (gz0 + zIn) / 2), new Vector3(0.08f, 0.1f, zIn - gz0), mDark, false, null, "DrumLinkTransom", false);
        }

        /// <summary>
        /// Caddenin bati ucu (street view, Cobancesme yonu): otoparkin cadde tarafinda yoldan catiya cikan mavi korkuluklu
        /// arac rampasi, otopark cephesinde sarmasik, caddenin uzerinden gecen genis kopru (ayakli, yesil-gri korkuluklu)
        /// ve ustunde yon tabelalari.
        /// </summary>
        void BuildWestEnd(System.Random r)
        {
            float R01() => (float)r.NextDouble();
            var conc = B.Lit(Color.white, 0.1f, 0, Tex.Noise("concrete", new Color(0.66f, 0.66f, 0.64f), 0.07f, 64, 13));
            var blueRail = B.Lit(new Color(0.32f, 0.45f, 0.65f), 0.4f, 0.5f);
            var teal = B.Lit(new Color(0.55f, 0.68f, 0.68f), 0.4f, 0.5f);
            var ivy = B.Lit(Color.white, 0.05f, 0, Tex.Noise("ivy", new Color(0.22f, 0.4f, 0.16f), 0.25f, 64, 23));

            // ---- rampa: otopark tarafindaki kaldirim boyunca, RampX0'da yol seviyesinden batiya dogru kopruye (cati seviyesi) cikar
            const float rx0 = RampX0, rx1 = BridgeX2 + 7f, rzc = (SW0 + AV0) / 2, rw = 3.9f;
            float rh = PkLv * 2f, rlen = rx0 - rx1, slope = Mathf.Atan2(rh, rlen) * Mathf.Rad2Deg, sl = Mathf.Sqrt(rlen * rlen + rh * rh);
            var rrot = Quaternion.Euler(0, 0, -slope);
            Vector3 RP(float t, float up) => new Vector3(Mathf.Lerp(rx0, rx1, t), rh * t + up, rzc);
            B.Box(stat, RP(0.5f, -0.2f), new Vector3(sl, 0.4f, rw), mAsphalt, true, rrot, "DeckRampRoad");
            // yol tarafinda beton korkuluk duvari + ustunde mavi korkuluk; ic tarafta mavi korkuluk
            B.Box(stat, RP(0.5f, 0.45f) + new Vector3(0, 0, rw / 2 + 0.15f), new Vector3(sl, 0.9f, 0.3f), conc, true, rrot, "RampParapet");
            foreach (var (dz, y) in new[] { (rw / 2 + 0.15f, 1.6f), (-rw / 2 + 0.05f, 1.0f) })
            {
                B.Box(stat, RP(0.5f, y) + new Vector3(0, 0, dz), new Vector3(sl, 0.07f, 0.07f), blueRail, false, rrot, "RampRail", false);
                B.Box(stat, RP(0.5f, y - 0.4f) + new Vector3(0, 0, dz), new Vector3(sl, 0.05f, 0.05f), blueRail, false, rrot, "RampRail", false);
                for (float t = 0f; t <= 1f; t += 1.6f / sl)
                    B.Box(stat, RP(t, y - 0.45f) + new Vector3(0, 0, dz), new Vector3(0.05f, 0.9f, 0.05f), blueRail, false, null, "RampPost", false);
            }
            // rampanin alt ucu kaldirimi kesip caddenin ilk seridine baglanir: kaldirimda duz, yol kenarinda asfalta sifir inen
            // tek parca egimli yuzey (basamak yok), kenarinda kesik cizgi
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                const float yTop = 0.17f, lipOut = 0.95f;
                float xs = rx0 - yTop * rlen / rh;   // rampanin ustu tam burada yTop yuksekliginde
                const int n = 18;
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(xs, rx0 + 16f, i / (float)n), w = rw * (1f - Mathf.Clamp01((x - rx0) / 16f));
                    v.Add(new Vector3(x, yTop, AV0 - w)); v.Add(new Vector3(x, yTop, AV0 + 0.02f)); v.Add(new Vector3(x, 0.042f, AV0 + lipOut));
                    for (int k = 0; k < 3; k++) uv.Add(new Vector2(x, v[i * 3 + k].z) * 0.1f);
                    if (i == n) break;
                    for (int k = 0; k < 2; k++) { int q = i * 3 + k; tri.AddRange(new[] { q, q + 1, q + 3, q + 1, q + 4, q + 3 }); }
                }
                var mesh = new Mesh { name = "RampMerge" };
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject("RampMerge"); go.transform.SetParent(stat, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mAsphalt;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            var wline = B.Unlit(new Color(0.92f, 0.92f, 0.9f));
            for (float x = rx0; x < rx0 + 16f; x += 3f)
                B.Box(stat, new Vector3(x + 0.8f, 0.05f, AV0 + 1.1f), new Vector3(1.6f, 0.01f, 0.15f), wline, false, null, "RampMergeLine", false);
            // rampanin altinda kolonlar ve ust ucta catiya baglanan duz sahanlik
            for (float t = 0.2f; t < 1f; t += 0.12f)
            {
                float h = rh * t - 0.4f;
                B.Box(stat, new Vector3(Mathf.Lerp(rx0, rx1, t), h / 2, rzc), new Vector3(0.6f, h, 0.6f), conc, true, null, "RampColumn");
            }

            // ---- otopark cephesinde sarmasik (fotograf: alt katlari yesil kaplamis)
            for (float x = FrontDeckX0 + 1f; x < RampX0 + 20f; x += 3f + R01() * 4f)
            {
                float w = 2f + R01() * 4f, h = 3f + R01() * 6f;
                B.Box(stat, new Vector3(x + w / 2, h / 2, FrontDeckZ1 + 0.08f), new Vector3(w, h, 0.25f), ivy, false, null, "DeckIvy", false);
            }

            // ---- caddenin uzerinden gecen kopru
            const float bx = BridgeX2, bw = 14f, bz0 = FrontDeckZ1 - 9f, bz1 = AV3 + 21f, by = PkLv * 2f - 0.7f;   // ust yuzu otoparkin 2. kat hizasinda
            float bzc = (bz0 + bz1) / 2, blen = bz1 - bz0;
            B.Box(stat, new Vector3(bx, by, bzc), new Vector3(bw, 1.4f, blen), conc, true, null, "Overpass");
            B.Box(stat, new Vector3(bx, by + 0.72f, bzc), new Vector3(bw - 1f, 0.05f, blen), mAsphalt, false, null, "OverpassRoad", false);
            foreach (float s in new[] { -1f, 1f })
            {
                float ex = bx + s * (bw / 2 - 0.15f);
                B.Box(stat, new Vector3(ex, by + 1.0f, bzc), new Vector3(0.3f, 0.6f, blen), conc, true, null, "OverpassKerb");
                B.Box(stat, new Vector3(ex, by + 2.2f, bzc), new Vector3(0.08f, 0.08f, blen), teal, false, null, "OverpassRail", false);
                for (float z = bz0; z <= bz1; z += 1.4f)
                    B.Box(stat, new Vector3(ex, by + 1.75f, z), new Vector3(0.05f, 0.9f, 0.05f), teal, false, null, "OverpassPost", false);
            }
            // ayaklar: kaldirim kenarlarinda ve refujde, ikiser kolon + baslik kirisi
            foreach (float z in new[] { SW0 - 2f, (AV1 + AV2) / 2, AV3 + 3f })
            {
                foreach (float s in new[] { -1f, 1f })
                    B.Box(stat, new Vector3(bx + s * 3.6f, (by - 0.7f) / 2, z), new Vector3(1.6f, by - 0.7f, 1.6f), conc, true, null, "OverpassPier");
                B.Box(stat, new Vector3(bx, by - 1.0f, z), new Vector3(bw - 1f, 0.8f, 2.2f), conc, true, null, "OverpassCap");
            }
            // uclarda dayanaklar ve cimen sev
            var grass = B.Lit(Color.white, 0.05f, 0, Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5));
            foreach (float ez in new[] { bz0 + 3f, bz1 - 3f })
            {
                B.Box(stat, new Vector3(bx, by / 2, ez), new Vector3(bw, by, 6f), conc, true, null, "OverpassAbutment");
                float dir = ez < bzc ? -1f : 1f, gl = 14f, ga = Mathf.Atan2(by, gl) * Mathf.Rad2Deg;
                if (dir < 0f) continue;   // guney ucu otoparka dayanir
                B.Box(stat, new Vector3(bx, by / 2 - 0.5f, ez + dir * (3f + gl / 2)), new Vector3(bw + 4f, 1f, Mathf.Sqrt(gl * gl + by * by)), grass, true, Quaternion.Euler(dir * ga, 0, 0), "OverpassBerm");
            }
            // kopruye dogru uzun direkli lambalar (yolun iki yaninda)
            for (float x = bx + 18f; x < FrontDeckX0; x += 22f)
                foreach (float z in new[] { SW0 + 0.8f, AV3 + 1f })
                {
                    B.Cyl(stat, new Vector3(x, 6f, z), 0.12f, 12f, mDark, true, null, "TallLamp");
                    float side = z < AV1 ? 1f : -1f;
                    B.Box(stat, new Vector3(x, 11.9f, z + side * 1f), new Vector3(0.1f, 0.1f, 2f), mDark, false, null, "TallLampArm");
                    B.Box(stat, new Vector3(x, 11.8f, z + side * 2f), new Vector3(0.35f, 0.14f, 0.8f), B.Unlit(new Color(1f, 0.96f, 0.85f)), false, null, "TallLampHead", false);
                    DayNight.Lamps.Add(new Vector3(x, 11.4f, z + side * 2f));
                }
        }

        /// <summary>
        /// Otopark catisi (street view): koyu asfalt + sari park cizgileri, ortada binaya giden tas doseli yaya yolu (siyah-beyaz
        /// babalar, sari cicekli seritler, turuncu saksilar), park etmis arabalar, guney kenarinda golgelik, T biciminde lambalar.
        /// </summary>
        void DeckRoofDress(System.Random r)
        {
            float R01() => (float)r.NextDouble();
            float yt = PkLv * 3f;
            const float bay = 2.5f, mod = 16f, walkZ = -62f, walkW = 8f;
            const int ppm = 16;
            int tw = (int)(bay * ppm), th = (int)(mod * ppm);
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, name = "roofBays" };
            var px = new Color32[tw * th];
            var hr = new System.Random(91);
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    float v = y / (float)ppm;
                    bool line = (x < 2 && v < 10f) || y < 2 || (v > 4.94f && v < 5.06f) || (v > 9.9f && v < 10.02f);
                    byte g = (byte)(52 + hr.Next(12));
                    px[y * tw + x] = line ? new Color32(222, 186, 40, 255) : new Color32(g, g, (byte)(g + 3), 255);
                }
            tex.SetPixels32(px); tex.Apply(true);
            var yellow = B.Lit(new Color(0.85f, 0.72f, 0.12f), 0.05f);
            var flower = B.Lit(Color.white, 0.05f, 0, Tex.Noise("flowers", new Color(0.78f, 0.7f, 0.15f), 0.3f, 64, 31));
            var orange = B.Lit(new Color(0.85f, 0.42f, 0.18f), 0.35f);
            var white = B.Unlit(new Color(0.95f, 0.95f, 0.95f));
            var lampHead = B.Unlit(new Color(1f, 0.96f, 0.85f));

            lightCars = true;
            var parts = new[] { new Vector4(FrontDeckX0, FrontDeckX1, FrontDeckZ0, FrontDeckZ1), new Vector4(LotX0, LotX1, LotZ0, LotZ1) };
            foreach (var a in parts)
            {
                float w = a.y - a.x, d = a.w - a.z;
                int cars = 0;   // performans: her bolumde en fazla 28 basit araba, alana yayilir
                float carP = 28f / (w / bay * d / mod * 2f);
                // desen dogrudan konumdan: cizgiler a.x + 2.5k'da, yarim modul a.z'den baslar (kutu yuzunde desen ters donuyordu,
                // arabalar cizgilerin ustune geliyordu)
                var quad = new Mesh { name = "RoofAsphalt" };
                float qx0 = a.x + 0.3f, qx1 = a.y - 0.3f, qz0 = a.z + 0.3f, qz1 = a.w - 0.3f, qy = yt + 0.04f;
                Vector2 Uv(float x, float z) => new Vector2((x - a.x) / bay, (z - a.z) / mod);
                quad.vertices = new[] { new Vector3(qx0, qy, qz0), new Vector3(qx0, qy, qz1), new Vector3(qx1, qy, qz1), new Vector3(qx1, qy, qz0) };
                quad.uv = new[] { Uv(qx0, qz0), Uv(qx0, qz1), Uv(qx1, qz1), Uv(qx1, qz0) };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quad.RecalculateNormals(); quad.RecalculateBounds();
                var qgo = new GameObject("RoofAsphalt", typeof(MeshFilter), typeof(MeshRenderer)); qgo.transform.SetParent(stat, false);
                qgo.GetComponent<MeshFilter>().sharedMesh = quad;
                var qr = qgo.GetComponent<MeshRenderer>(); qr.sharedMaterial = B.Lit(Color.white, 0.15f, 0, tex); qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // park etmis arabalar (desene oturur: modulun 2.5 ve 7.5 m'sinde, burun cizgiye dogru)
                for (float z = a.z; z + 10f < a.w; z += mod)
                    foreach (float off in new[] { 2.5f, 7.5f })
                    {
                        float cz = z + off;
                        if (Mathf.Abs(cz - walkZ) < walkW / 2 + 3f) continue;
                        for (float x = a.x + 3f + bay / 2; x < a.y - 3f; x += bay)
                            if (R01() < carP && cars++ < 28)
                                Hatchback(stat, new Vector3(x - 0.5f, yt + 0.04f, cz), off < 5f ? 180f : 0f, CarColor(R01()));
                    }
            }

            lightCars = false;
            // tas doseli yaya yolu: batidan ek binaya kadar
            float wx0 = LotX0 + 2f, wx1 = LotX1 - 1f;
            B.Box(stat, new Vector3((wx0 + wx1) / 2, yt + 0.1f, walkZ), new Vector3(wx1 - wx0, 0.2f, walkW), mPaving, true, null, "RoofWalk");
            foreach (float s in new[] { -1f, 1f })
            {
                float ez = walkZ + s * (walkW / 2 - 0.3f);
                for (float x = wx0 + 1f; x < wx1; x += 2.6f)
                {
                    B.Cyl(stat, new Vector3(x, yt + 0.65f, ez), 0.09f, 0.9f, mDark, true, null, "Bollard");
                    B.Cyl(stat, new Vector3(x, yt + 0.95f, ez), 0.095f, 0.08f, white, false, null, "BollardBand", false);
                }
                // sari cicekli seritler (yolun kenarlarinda, aralikli)
                for (float x = wx0 + 4f; x < wx1 - 4f; x += 14f)
                {
                    float z = walkZ + s * (walkW / 2 - 1.3f);
                    B.Box(stat, new Vector3(x + 3f, yt + 0.3f, z), new Vector3(6f, 0.2f, 1.2f), mPaving, false, null, "FlowerBedKerb", false);
                    B.Sphere(stat, new Vector3(x + 1.6f, yt + 0.45f, z), new Vector3(2.8f, 0.6f, 1.1f), flower, false, "FlowerBed");
                    B.Sphere(stat, new Vector3(x + 4.4f, yt + 0.45f, z), new Vector3(2.8f, 0.6f, 1.1f), flower, false, "FlowerBed");
                }
            }
            // turuncu uzun saksilar, ustlerinde yuvarlak cali
            for (float x = wx0 + 11f; x < wx1 - 4f; x += 28f)
            {
                B.Cyl(stat, new Vector3(x, yt + 1.2f, walkZ + 1.2f), 0.45f, 2.0f, orange, true, null, "TallPlanter");
                B.Sphere(stat, new Vector3(x, yt + 2.6f, walkZ + 1.2f), new Vector3(1.3f, 1.4f, 1.3f), mHedge, false, "PlanterShrub");
            }
            // T biciminde uzun lambalar (park alanlarinda)
            foreach (float lz in new[] { -96f, -128f, -14f, 14f })
                for (float x = LotX0 + 14f; x < (lz > FrontDeckZ0 ? FrontDeckX1 : LotX1) - 6f; x += 34f)
                {
                    B.Cyl(stat, new Vector3(x, yt + 4f, lz), 0.13f, 8f, mDark, true, null, "TLamp");
                    B.Box(stat, new Vector3(x, yt + 8f, lz), new Vector3(3.6f, 0.14f, 0.14f), mDark, false, null, "TLampArm", false);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        B.Box(stat, new Vector3(x + s * 1.6f, yt + 7.9f, lz), new Vector3(0.6f, 0.1f, 0.3f), lampHead, false, null, "TLampHead", false);
                        DayNight.Lamps.Add(stat.TransformPoint(new Vector3(x + s * 1.6f, yt + 7.5f, lz)));
                    }
                }
            // guney kenarinda arac golgeligi (direkler + egimli koyu cati)
            var shade = B.Lit(new Color(0.18f, 0.19f, 0.2f), 0.3f, 0.3f);
            float sz0 = LotZ0 + 1f, sz1 = LotZ0 + 6f;
            for (float x = LotX0 + 6f; x < LotX1 - 6f; x += 30f)
            {
                float x1 = Mathf.Min(x + 24f, LotX1 - 4f);
                B.Box(stat, new Vector3((x + x1) / 2, yt + 3.1f, (sz0 + sz1) / 2), new Vector3(x1 - x, 0.12f, sz1 - sz0 + 1f), shade, true, Quaternion.Euler(-6f, 0, 0), "CarShade");
                for (float px2 = x; px2 <= x1 + 0.01f; px2 += 6f)
                    B.Box(stat, new Vector3(px2, yt + 1.5f, sz1 - 0.5f), new Vector3(0.18f, 3f, 0.18f), mDark, true, null, "CarShadePost");
            }
        }

        static Color CarColor(float t)
        {
            Color[] c = { new Color(0.92f, 0.92f, 0.93f), new Color(0.08f, 0.08f, 0.09f), new Color(0.55f, 0.57f, 0.6f), new Color(0.15f, 0.25f, 0.5f), new Color(0.6f, 0.08f, 0.08f), new Color(0.85f, 0.85f, 0.86f) };
            return c[Mathf.Min(c.Length - 1, (int)(t * c.Length))];
        }

        /// <summary>
        /// AVM'nin arkasindaki kisa devami (Ismail Erez Blv. street view): kiremit kirmizisi, beyaz bantli cephe, catida yesillik.
        /// Otopark girisi binaya sagdan girmez: yan yolun sag seridinden capraz ayrilir, cepheye paralel duzelir ve asagi, yer altina iner.
        /// </summary>
        void BuildEastWing()
        {
            const float x0 = EWX0, x1 = EWX1, z0 = EWZ0, z1 = EWZ1, top = H + 2f;
            var brick = B.Lit(Color.white, 0.25f, 0.05f, Tex.Noise("wingred", new Color(0.62f, 0.27f, 0.18f), 0.08f, 64, 41));
            var band = B.Lit(new Color(0.9f, 0.9f, 0.88f), 0.4f);
            var roof = B.Lit(new Color(0.55f, 0.56f, 0.57f), 0.1f);
            var dark = B.Lit(new Color(0.05f, 0.05f, 0.06f), 0.05f);

            // govde + AVM'nin yuvarlak ucuna kadar dolgu (aradaki bosluk yok, tek bina gibi): 2 m'lik seritler
            B.Box(stat, new Vector3((x0 + x1) / 2, top / 2, (z0 + z1) / 2), new Vector3(x1 - x0, top, z1 - z0), brick, true, null, "EastWing");
            const float rr = R + 0.5f;
            for (float a = x0; a < x1 - 0.01f; a += 2f)
            {
                float b = Mathf.Min(a + 2f, x1);
                float dx = a >= L ? a - L : (b <= L ? 0f : 0f);
                float zt = dx >= rr ? z1 : -Mathf.Sqrt(rr * rr - dx * dx) + 0.3f;   // AVM duvarinin biraz icine kadar
                if (a < L) zt = -R + 0.3f;
                if (zt <= z1) continue;
                B.Box(stat, new Vector3((a + b) / 2, top / 2, (z1 + zt) / 2), new Vector3(b - a, top, zt - z1), brick, true, null, "WingFill");
            }
            // dolgunun yola bakan yuzunde de bantlar
            foreach (float by in new[] { top - 1.2f, top - 4.8f, HTOP + 0.6f })
                B.Box(stat, new Vector3(x1 + 0.08f, by, (z1 - Mathf.Sqrt(rr * rr - (x1 - L) * (x1 - L))) / 2), new Vector3(0.2f, 0.9f, -Mathf.Sqrt(rr * rr - (x1 - L) * (x1 - L)) - z1), band, false, null, "WingBand", false);
            foreach (float by in new[] { top - 1.2f, top - 4.8f, HTOP + 0.6f })
            {
                B.Box(stat, new Vector3(x1 + 0.08f, by, (z0 + z1) / 2), new Vector3(0.2f, 0.9f, z1 - z0), band, false, null, "WingBand", false);
                B.Box(stat, new Vector3((x0 + x1) / 2, by, z0 - 0.08f), new Vector3(x1 - x0, 0.9f, 0.2f), band, false, null, "WingBand", false);
            }
            B.Box(stat, new Vector3((x0 + x1) / 2, top + 0.6f, (z0 + z1) / 2), new Vector3(x1 - x0 - 0.4f, 1.2f, z1 - z0 - 0.4f), roof, false, null, "WingRoof", false);
            for (float x = x0 + 12f; x < x1 - 10f; x += 22f)
                B.Box(stat, new Vector3(x, top + 2f, (z0 + z1) / 2), new Vector3(5f, 1.6f, 3f), B.Lit(new Color(0.75f, 0.76f, 0.77f), 0.3f, 0.3f), false, null, "RoofHVAC");
            for (float z = z1 - 4f; z > z0 + 2f; z -= 3.2f)
                B.Sphere(stat, new Vector3(x1 + 0.75f, Hill(L, z) + 0.75f, z), new Vector3(1.8f, 1.5f, 3.4f), mHedge, false, "WingHedge");
            for (float z = z1 - 2f; z > z0 + 1f; z -= 2.6f)
                B.Sphere(stat, new Vector3(x1 - 1.8f, top + 1.6f + Hash2(z, 5f) * 0.8f, z), new Vector3(3f, 3.2f + Hash2(z, 9f) * 1.5f, 3f), mHedge, false, "RoofGreen");

            BuildGarageRamp(dark);
        }

        /// <summary>Otopark girisi (Ismail Erez Blv. street view): sag seritten capraz ayrilan yol, bina boyunca yola paralel inen rampa.</summary>
        void BuildGarageRamp(Material dark)
        {
            var wall = B.Lit(new Color(0.68f, 0.68f, 0.66f), 0.15f);
            const float edge = SX1 + 0.3f, off = 0.18f, zEnd = RmpZ1 - 14f;
            // kaldirimdaki bolum: agiz yol kenarinda genis acilir, saga capraz daralip rampaya duzelir
            float XL(float z) => Mathf.SmoothStep(edge, RmpX0, Mathf.InverseLerp(DrvZ + 3f, DrvZ - 13f, z));
            // ada ucu yuvarlak (ceyrek elips)
            float XR(float z) { float u = 1f - Mathf.InverseLerp(DrvZ - 6f, DrvZ - 12f, z); return edge - (edge - RmpX1) * Mathf.Sqrt(1f - u * u); }
            RoadMesh("GarageDrive", XL, XR, RmpZ0, DrvZ + 3f, off, mAsphalt, 0.1f);
            // yol ile kaldirim arasindaki 13 cm'lik basamak yerine egimli pah (arabalar takilmasin)
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                const int n = 12;
                for (int k = 0; k <= n; k++)
                {
                    float z = Mathf.Lerp(DrvZ - 10f, DrvZ + 3f, k / (float)n), y = Hill(L, z);
                    v.Add(new Vector3(edge, y + off, z)); v.Add(new Vector3(edge + 1f, y + 0.045f, z));
                    uv.Add(new Vector2(edge, z) * 0.1f); uv.Add(new Vector2(edge + 1f, z) * 0.1f);
                    if (k < n) { int q = k * 2; tri.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
                }
                var mesh = new Mesh { name = "GarageLip" };
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject("GarageLip"); go.transform.SetParent(stat, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mAsphalt;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            // asagi inen rampa + yer altindaki duz devami
            float Y(float z) => Mathf.SmoothStep(Hill(L, RmpZ0) + off, RmpY, Mathf.InverseLerp(RmpZ0, RmpZ1, z));
            RoadMesh("GarageRamp", z => RmpX0, z => RmpX1, zEnd, RmpZ0, 0f, mAsphalt, 0.1f, Y);
            // iki yanda istinat duvari (ustu kaldirimdan yarim metre yukarida, yokusu izleyen egimli baslik), iceride karanlik tunel
            const float ceil = RmpY + 4.4f;
            for (float z = RmpZ0; z > zEnd + 0.01f; z -= 2f)
            {
                bool tunnel = z <= RmpZ1 + 0.01f;
                float b = RmpY - 0.5f, g0 = Hill(L, z) + 0.6f, g1 = Hill(L, z - 2f) + 0.6f, t = tunnel ? ceil + 0.05f : Mathf.Min(g0, g1);
                foreach (float x in new[] { RmpX0 - 0.13f, RmpX1 + 0.13f })
                {
                    B.Box(stat, new Vector3(x, (b + t) / 2, z - 1f), new Vector3(0.3f, t - b, 2f), tunnel ? dark : wall, true, null, "GarageWall");
                    if (tunnel) continue;
                    var d = new Vector3(0, g1 - g0, -2f);
                    B.Box(stat, new Vector3(x, (g0 + g1) / 2 - 0.12f, z - 1f), new Vector3(0.34f, 0.32f, d.magnitude + 0.03f), wall, false, Quaternion.LookRotation(d), "GarageWallCap", false);
                }
            }
            float cx = (RmpX0 + RmpX1) / 2, w = RmpX1 - RmpX0;
            B.Box(stat, new Vector3(cx, (ceil + Hill(L, RmpZ1) + 0.6f) / 2, RmpZ1 - 0.15f), new Vector3(w + 0.56f, Hill(L, RmpZ1) + 0.6f - ceil, 0.3f), wall, true, null, "GaragePortal");
            B.Box(stat, new Vector3(cx, ceil - 0.05f, (RmpZ1 - 0.3f + zEnd) / 2), new Vector3(w, 0.1f, RmpZ1 - 0.3f - zEnd), dark, false, null, "GarageCeiling", false);
            B.Box(stat, new Vector3(cx, (RmpY + ceil) / 2, zEnd + 0.1f), new Vector3(w, ceil - RmpY, 0.2f), dark, true, null, "GarageBack");
        }

        /// <summary>Rastgele sayi cekmeyen agac (Tree() ile ayni: uzak gorunum + gercek model + kesilebilir).</summary>
        void ETree(Vector3 p, float size, float tint)
        {
            var trunk = B.Cyl(stat, p + Vector3.up * 1.6f * size, 0.18f * size, 3.2f * size, mTrunk, true, null, "Trunk");
            var leaf = B.Lit(Color.Lerp(new Color(0.2f, 0.4f, 0.14f), new Color(0.35f, 0.52f, 0.2f), tint), 0.05f);
            var l1 = B.Sphere(stat, p + Vector3.up * 3.8f * size, new Vector3(3.2f, 2.8f, 3.2f) * size, leaf, false, "Leaves");
            var l2 = B.Sphere(stat, p + new Vector3(0.6f, 4.8f, 0.3f) * size, new Vector3(2.2f, 2f, 2.2f) * size, leaf, false, "Leaves");
            if (!treeRoot) { treeRoot = new GameObject("TreeModels").transform; treeRoot.SetParent(transform, false); }
            var model = TreeModel.Attach(treeRoot, p, size, trunk, l1, l2);
            var parts = new GameObject[3 + model.Length];
            parts[0] = trunk; parts[1] = l1; parts[2] = l2;
            model.CopyTo(parts, 3);
            ResourceNodes.Register(NodeKind.Tree, p, 0.18f * size + 0.25f, 5f * size, parts);
        }

        static float Hash2(float a, float b) { float h = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return h - Mathf.Floor(h); }

        // ---- yuvarlak binanin yanindaki ek bina (fotograftaki gibi): katli otoparkin uzerinde iki koyu kirmizi blok,
        //      aralarinda koyu cam; iki yuzde de turuncu isik cizgileri, yildizlar, logo ve hipermarket tabelasi
        void BuildBackBlocks()
        {
            var red = B.Lit(Color.white, 0.3f, 0.1f, Tex.Noise("backred", new Color(0.46f, 0.11f, 0.09f), 0.08f, 128, 21));
            var darkGlass = B.Lit(new Color(0.16f, 0.2f, 0.25f), 0.85f, 0.4f);
            var capM = B.Lit(new Color(0.3f, 0.08f, 0.07f), 0.3f);
            var led = B.Unlit(new Color(1f, 0.45f, 0.15f));
            const float zs = 9f, zn = 22f, y0 = PkLv * 3f;
            // dogudan batiya: cam | logolu blok | cam | hipermarket blogu
            var glass = new (float x0, float x1, float top)[] { (-117f, PkX1 - 1f, 25f), (-155f, -149f, 27f) };
            var blocks = new (float x0, float x1, float top)[] { (-149f, -117f, 32f), (PkX0 + 2f, -155f, 30.5f) };
            foreach (var g in glass)
            {
                float h = g.top - y0;
                B.Box(stat, new Vector3((g.x0 + g.x1) / 2, y0 + h / 2, (zs + zn) / 2), new Vector3(g.x1 - g.x0, h, zn - zs - 1f), darkGlass, true, null, "AnnexGlass");
                foreach (float fz in new[] { zs + 0.45f, zn - 0.45f })
                {
                    for (float x = g.x0 + 1.5f; x < g.x1; x += 1.5f)
                        B.Box(stat, new Vector3(x, y0 + h / 2, fz), new Vector3(0.08f, h, 0.08f), mDark, false, null, "AnnexMullion", false);
                    for (float y = y0 + 3f; y < g.top; y += 3.2f)
                        B.Box(stat, new Vector3((g.x0 + g.x1) / 2, y, fz), new Vector3(g.x1 - g.x0, 0.1f, 0.08f), mDark, false, null, "AnnexTransom", false);
                }
            }
            int bi = 0;
            foreach (var b in blocks)
            {
                float w = b.x1 - b.x0, h = b.top - y0;
                B.Box(stat, new Vector3((b.x0 + b.x1) / 2, y0 + h / 2, (zs + zn) / 2), new Vector3(w, h, zn - zs), red, true, null, "AnnexRedBlock");
                B.Box(stat, new Vector3((b.x0 + b.x1) / 2, b.top + 0.2f, (zs + zn) / 2), new Vector3(w + 0.3f, 0.4f, zn - zs + 0.3f), capM, false, null, "AnnexRedCap");
                foreach (float side in new[] { -1f, 1f })   // -1: guney (E-5), +1: kuzey (cadde / yuvarlak bina tarafi)
                {
                    float fz = side < 0 ? zs - 0.04f : zn + 0.04f;
                    int row = 0;
                    for (float y = y0 + 2.2f; y < b.top - 1.5f; y += 2.6f, row++)
                        for (float x = b.x0 + 1.5f; x < b.x1 - 1.5f; x += 3.4f)
                        {
                            float hh = Hash2(x + bi * 50f + side * 7f, row);
                            if (hh < 0.42f) continue;
                            float len = 0.9f + 1.6f * Hash2(row, x + side);
                            B.Box(stat, new Vector3(x + (hh - 0.5f) * 1.6f, y, fz), new Vector3(len, 0.2f, 0.06f), led, false, null, "AnnexLed", false);
                        }
                    float[] sx = bi == 0 ? new[] { 0.12f, 0.35f, 0.62f, 0.88f } : new[] { 0.15f, 0.42f, 0.85f };
                    float[] sy = bi == 0 ? new[] { 0.82f, 0.45f, 0.9f, 0.6f } : new[] { 0.8f, 0.4f, 0.75f };
                    float[] ss = bi == 0 ? new[] { 1.6f, 1.1f, 1.3f, 1.0f } : new[] { 1.5f, 1.0f, 1.2f };
                    for (int i = 0; i < sx.Length; i++)
                    {
                        float x = side > 0 ? b.x1 - w * sx[i] : b.x0 + w * sx[i];
                        StarAt(new Vector3(x, y0 + h * sy[i], fz + side * 0.03f), side, ss[i]);
                    }
                }
                bi++;
            }
            // logo blogu ve hipermarket blogu: her iki yuzde tabela
            foreach (float side in new[] { -1f, 1f })
            {
                var face = side < 0 ? Vector3.back : Vector3.forward;
                float zf = side < 0 ? zs - 0.08f : zn + 0.08f;
                float lx = -133f, ly = 32f - 8.5f, tx = lx - side * 6.5f, cxl = lx + side * 5f;
                B.Cyl(stat, new Vector3(cxl, ly, zf), 2.4f, 0.14f, B.Lit(new Color(0.1f, 0.55f, 0.9f), 0.6f), false, Quaternion.Euler(90, 0, 0), "AnnexLogo");
                StarAt(new Vector3(cxl, ly, zf + side * 0.1f), side, 1.8f);
                B.Sign(stat, "marmara", new Vector3(tx, ly + 1.2f, zf), face, 14f, 2.5f, new Color(0, 0, 0, 0), Color.white, false, 220);
                B.Sign(stat, "FORUM", new Vector3(tx, ly - 1.3f, zf), face, 14f, 2.7f, new Color(0, 0, 0, 0), Color.white, true, 260);
                float hx = (PkX0 + 2f - 155f) / 2, hy = 30.5f - 6f;
                B.Sign(stat, "HİPERMARKET", new Vector3(hx, hy + 1.6f, zf), face, 20f, 2.8f, new Color(0, 0, 0, 0), new Color(0.75f, 0.85f, 1f), true, 170);
                B.Box(stat, new Vector3(hx, hy - 0.6f, zf), new Vector3(12f, 0.7f, 0.08f), B.Unlit(new Color(0.9f, 0.15f, 0.2f)), false, null, "SignBand", false);
                B.Sign(stat, "ELEKTRONİK", new Vector3(hx, hy - 0.6f, zf + side * 0.06f), face, 11f, 0.6f, new Color(0, 0, 0, 0), Color.white, true, 60);
                B.Box(stat, new Vector3(hx, hy - 1.6f, zf), new Vector3(12f, 0.7f, 0.08f), B.Unlit(new Color(0.15f, 0.35f, 0.95f)), false, null, "SignBand", false);
                B.Sign(stat, "GİYİM  •  KAFE", new Vector3(hx, hy - 1.6f, zf + side * 0.06f), face, 11f, 0.6f, new Color(0, 0, 0, 0), Color.white, true, 60);
            }
        }

        /// <summary>Yildiz (Star +z'ye bakar): side &gt; 0 kuzeye (+z), side &lt; 0 guneye (-z) bakan yuzde.</summary>
        void StarAt(Vector3 p, float side, float size)
        {
            var holder = new GameObject("AnnexStar").transform;
            holder.SetParent(stat, false);
            holder.localPosition = p;
            holder.localRotation = side > 0 ? Quaternion.identity : Quaternion.Euler(0, 180f, 0);
            Star(Vector3.zero, size, holder);
        }

        // ---- gri beton cok katli otopark: acik katlar, yatay beton bantlar, iceride koyu tavan ve isiklar, catida korkuluk
        void BuildParkingDeck(float PX0, float PX1, float PZ0, float PZ1, bool openZ0 = false, bool openZ1 = false)
        {
            var conc = B.Lit(Color.white, 0.1f, 0, Tex.Noise("concrete", new Color(0.66f, 0.66f, 0.64f), 0.07f, 64, 13));
            var inner = B.Lit(new Color(0.2f, 0.21f, 0.22f), 0.1f);
            var light = B.Unlit(new Color(0.95f, 0.95f, 0.85f));
            float w = PX1 - PX0, d = PZ1 - PZ0, cx = (PX0 + PX1) / 2, cz = (PZ0 + PZ1) / 2;
            // koyu ic (disaridan bakinca katlarin icinin karanligi)
            B.Box(stat, new Vector3(cx, PkLv * 1.5f, cz), new Vector3(w - 16f, PkLv * 3f, 6f), inner, true, null, "DeckCore");
            for (int lv = 1; lv <= 3; lv++)
            {
                float y = lv * PkLv;
                B.Box(stat, new Vector3(cx, y - 0.2f, cz), new Vector3(w, 0.4f, d), conc, true, null, "DeckSlab");
                B.Box(stat, new Vector3(cx, y - 0.41f, cz), new Vector3(w - 0.4f, 0.02f, d - 0.4f), inner, false, null, "DeckCeiling", false);
                // dis bant (fotograf: her katta kalin yatay beton serit)
                if (!openZ0) B.Box(stat, new Vector3(cx, y + 0.55f, PZ0 + 0.15f), new Vector3(w + 0.3f, 1.1f, 0.3f), conc, true, null, "DeckBand");
                if (!openZ1) B.Box(stat, new Vector3(cx, y + 0.55f, PZ1 - 0.15f), new Vector3(w + 0.3f, 1.1f, 0.3f), conc, true, null, "DeckBand");
                foreach (float ex in new[] { PX0, PX1 })
                    B.Box(stat, new Vector3(ex, y + 0.55f, cz), new Vector3(0.3f, 1.1f, d), conc, true, null, "DeckBand");
                // tavan isiklari
                for (float x = PX0 + 4f; x < PX1 - 2f; x += 8f)
                    for (float z = PZ0 + 4f; z < PZ1 - 2f; z += 8f)
                        B.Box(stat, new Vector3(x, y - 0.44f, z), new Vector3(1.2f, 0.05f, 0.25f), light, false, null, "DeckLight", false);
            }
            // zemin kat bandi ve kolonlar
            if (!openZ0) B.Box(stat, new Vector3(cx, 0.55f, PZ0 + 0.15f), new Vector3(w + 0.3f, 1.1f, 0.3f), conc, true, null, "DeckBand");
            for (float x = PX0; x <= PX1 + 0.01f; x += w / 13f)
                foreach (float z in new[] { PZ0 + 0.4f, cz, PZ1 - 0.7f })
                    B.Box(stat, new Vector3(x, PkLv * 1.5f, z), new Vector3(0.6f, PkLv * 3f, 0.6f), conc, true, null, "DeckColumn");
            // catida korkuluk, aydinlatma direkleri ve park cizgileri
            float yt = PkLv * 3f;
            foreach (float rz in new[] { PZ0 + 0.1f, PZ1 - 0.1f })
            {
                if (openZ0 && rz < cz || openZ1 && rz > cz) continue;
                B.Box(stat, new Vector3(cx, yt + 1.0f, rz), new Vector3(w, 0.06f, 0.06f), mRail, false, null, "DeckRail", false);
                for (float x = PX0; x < PX1; x += 2f)
                    B.Box(stat, new Vector3(x, yt + 0.5f, rz), new Vector3(0.05f, 1f, 0.05f), mRail, false, null, "DeckRailPost", false);
            }
            for (float x = PX0 + 6f; x < PX1; x += 18f)
            {
                B.Cyl(stat, new Vector3(x, yt + 3f, PZ0 + 2.5f), 0.1f, 6f, mDark, true, null, "DeckLamp");
                B.Box(stat, new Vector3(x, yt + 6f, PZ0 + 2.5f), new Vector3(0.6f, 0.15f, 0.3f), light, false, null, "DeckLampHead", false);
                DayNight.Lamps.Add(stat.TransformPoint(new Vector3(x, yt + 5.6f, PZ0 + 2.5f)));
            }
            for (float x = PX0 + 2f; x < PX1 - 1f; x += 2.6f)
                foreach (float z in new[] { PZ0 + 4f, PZ1 - 4f })
                    B.Box(stat, new Vector3(x, yt + 0.01f, z), new Vector3(0.12f, 0.01f, 5f), mLine, false, null, "DeckBayLine", false);
            // bati ucunda araba rampasi (zeminden 1. kata)
            var ramp = Quaternion.Euler(-Mathf.Atan2(PkLv, 18f) * Mathf.Rad2Deg, -90f, 0);
            B.Box(stat, new Vector3(PX0 - 9f, PkLv / 2f - 0.15f, PZ0 + 4f), new Vector3(6f, 0.3f, Mathf.Sqrt(18f * 18f + PkLv * PkLv)), conc, true, ramp, "DeckRamp");
        }
    }
}

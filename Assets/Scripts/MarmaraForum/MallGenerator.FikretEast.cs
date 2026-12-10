using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        /// <summary>
        /// Fikret Yuzatli Cd. girisinin dogu yani (Street View, Agu 2025): kavsaktan sonra toprak bir alan, uzerinde siralar halinde
        /// park etmis beyaz panelvan / kamyonet / minibusler; arkada kirmizi catili alcak evler, en arkada sira sira yuksek bloklar.
        /// Girisin iki yaninda yaya gecidi levhalari. Rastgele sayi kullanmaz (konum hash'i): dunyanin geri kalani degismesin.
        /// </summary>
        /// <summary>
        /// Dogu kose (uydu + Street View): caddeden Fikret Yuzatli Cd.'ye saga donen genis kavisli yol, yolla kavsak arasinda
        /// sararmis cimli ucgen ada; adanin burnunda sari-siyah yon panosu ve "Zeytinburnu ->" levhasi, ortasinda reklam panosu.
        /// </summary>
        void BuildEastSlip(Transform g)
        {
            var kerb = B.Lit(new Color(0.72f, 0.72f, 0.70f), 0.2f);
            var dry = B.Lit(Color.white, 0.05f, 0, Tex.Noise("drygrass", new Color(0.52f, 0.5f, 0.3f), 0.3f, 128, 13));
            var corner = new Vector2(XC1, AV3);
            var c = new Vector2(XC1 + RS, AV3 + RS);
            Vector2 P(float r, float a) { a *= Mathf.Deg2Rad; return c + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
            // asfalt: koseden kaldirim yayina kadar
            for (float a = 180f; a < 269.99f; a += 5f)
                B.Prism(g, "EastSlipRoad", new List<Vector2> { corner, P(RS, a), P(RS, a + 5f) }, -0.3f, 0.04f, mAsphalt, mAsphalt, 0.1f);
            // ada: kose, Fikret kenari ve cadde kenari ile RS2 yayi arasinda
            float dz = Mathf.Sqrt(RS2 * RS2 - RS * RS);
            float a0 = 180f + Mathf.Atan2(dz, RS) * Mathf.Rad2Deg, a1 = 270f - Mathf.Atan2(dz, RS) * Mathf.Rad2Deg;   // yayin Fikret ve cadde kenarlarini kestigi acilar
            var k = corner + new Vector2(0.4f, 0.4f);
            const int Segs = 10;
            for (int i = 0; i < Segs; i++)
            {
                float aa = Mathf.Lerp(a1, a0, i / (float)Segs), ab = Mathf.Lerp(a1, a0, (i + 1) / (float)Segs);
                B.Prism(g, "EastSlipIsland", new List<Vector2> { k, P(RS2, aa), P(RS2, ab) }, -0.3f, 0.2f, dry, kerb, 0.2f);
            }
            // ada burnu (caddeden ayrildigi yer): sari-siyah yon panosu + "Zeytinburnu ->" levhasi
            {
                var nose = new Vector3(XC1 + dz - 7f, 0.2f, AV3 + 1.3f);
                B.Cyl(g, nose + Vector3.up * 1.8f, 0.06f, 3.6f, mMetal, true, null, "SignPost");
                var yel = B.Lit(new Color(0.98f, 0.82f, 0.08f), 0.3f);
                B.Box(g, nose + new Vector3(0.07f, 1.1f, 0), new Vector3(0.03f, 1.1f, 0.8f), yel, false, null, "ChevronPanel", false);
                foreach (float sy in new[] { -0.3f, 0.05f, 0.4f })
                    B.Box(g, nose + new Vector3(0.09f, 1.1f + sy - 0.05f, 0), new Vector3(0.01f, 0.12f, 0.75f), mDark, false, Quaternion.Euler(35f, 0, 0), "ChevronStripe", false);
                B.Sign(g, "Zeytinburnu →", nose + new Vector3(0.08f, 3.3f, 0), Vector3.right, 1.6f, 0.4f, Color.white, new Color(0.15f, 0.15f, 0.15f), true, 30);
                B.Sign(g, "Fikret Yüzatlı Cd.", nose + new Vector3(0.08f, 2.75f, 0), Vector3.right, 1.6f, 0.3f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 24);
            }
            // adanin ortasinda reklam panosu (caddeden gelene bakar)
            {
                var bp = new Vector3(XC1 + 7f, 0.2f, AV3 + 7f);
                var frame = B.Lit(new Color(0.3f, 0.32f, 0.34f), 0.4f, 0.4f);
                B.Box(g, bp + Vector3.up * 1.5f, new Vector3(0.35f, 3f, 0.35f), frame, true, null, "BillboardLeg");
                var rot = Quaternion.Euler(0, 45f, 0);
                var holder = new GameObject("Billboard").transform;
                holder.SetParent(g, false);
                holder.SetPositionAndRotation(bp + Vector3.up * 4.4f, rot);
                B.Box(holder, Vector3.zero, new Vector3(4.2f, 2.9f, 0.3f), frame, false, null, "BillboardFrame");
                B.Box(holder, new Vector3(0, 0, 0.16f), new Vector3(3.9f, 2.6f, 0.02f), B.Lit(Color.white, 0.4f, 0, Tex.Screen(77)), false, null, "BillboardFace", false);
                B.Box(holder, new Vector3(0, 0, -0.16f), new Vector3(3.9f, 2.6f, 0.02f), B.Lit(Color.white, 0.4f, 0, Tex.Screen(78)), false, null, "BillboardFace", false);
            }
        }

        void BuildFikretEast()
        {
            var g = new GameObject("FikretEast").transform;
            g.SetParent(stat, false);
            var dirt = B.Lit(Color.white, 0.05f, 0, Tex.Noise("dirt", new Color(0.55f, 0.48f, 0.36f), 0.25f, 128, 11));
            var white = B.Lit(new Color(0.93f, 0.93f, 0.92f), 0.5f);
            var grey = B.Lit(new Color(0.75f, 0.76f, 0.78f), 0.5f);
            var glass = B.Lit(new Color(0.15f, 0.18f, 0.22f), 0.85f);
            var tyre = B.Lit(new Color(0.08f, 0.08f, 0.08f), 0.2f);
            var roofRed = B.Lit(new Color(0.66f, 0.24f, 0.16f), 0.25f);
            var houseWall = B.Lit(new Color(0.92f, 0.9f, 0.85f), 0.2f);

            float H(float a, float b) { float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

            BuildEastSlip(g);

            // toprak zemin (yoldan uzaklik: 20..85 m)
            const float Z0 = AV3 + 16f, Z1 = AV3 + 150f;
            for (float z = Z0; z < Z1 - 0.01f; z += 18f)
            {
                float zb = Mathf.Min(z + 18f, Z1);
                B.Prism(g, "DirtLot", new List<Vector2> { CrossPt(z, -20f), CrossPt(zb, -20f), CrossPt(zb, -85f), CrossPt(z, -85f) }, -0.3f, 0.06f, dirt, dirt, 0.15f, false);
            }

            // yol kenarinda TEK sira park etmis araclar (uydu: yola dik, aralarda bosluk), burunlari yola bakar
            for (float z = AV3 + RS + 5f; z < AV3 + 130f; z += 2.8f)
            {
                float h = H(-20f, z);
                if (h < 0.35f) continue;
                var q = CrossPt(z, -20f);
                var n = CrossN(z);
                var v = new GameObject("ParkedVan").transform;
                v.SetParent(g, false);
                v.SetPositionAndRotation(new Vector3(q.x, 0.06f, q.y), Quaternion.LookRotation(new Vector3(n.x, 0, n.y)));
                var body = h < 0.85f ? white : grey;
                float k = H(z, -20f);
                if (k < 0.55f)   // panelvan
                {
                    B.Box(v, new Vector3(0, 1.3f, 0), new Vector3(1.95f, 1.9f, 4.9f), body, true, null, "VanBody");
                    B.Box(v, new Vector3(0, 1.55f, 1.95f), new Vector3(1.9f, 0.7f, 0.9f), glass, false, Quaternion.Euler(-20f, 0, 0), "VanWindscreen", false);
                    B.Box(v, new Vector3(0, 1.75f, 0.9f), new Vector3(1.97f, 0.45f, 0.9f), glass, false, null, "VanSideWindow", false);
                }
                else if (k < 0.85f)   // kamyonet: kabin + kasa
                {
                    B.Box(v, new Vector3(0, 1.25f, 2.3f), new Vector3(1.95f, 1.8f, 1.8f), body, true, null, "TruckCab");
                    B.Box(v, new Vector3(0, 1.65f, 3.15f), new Vector3(1.85f, 0.7f, 0.1f), glass, false, null, "TruckWindscreen", false);
                    B.Box(v, new Vector3(0, 1.75f, -1.1f), new Vector3(2.2f, 2.7f, 4.6f), white, true, null, "TruckBox");
                }
                else   // minibus
                {
                    B.Box(v, new Vector3(0, 1.4f, 0), new Vector3(2.0f, 2.2f, 6.2f), white, true, null, "MinibusBody");
                    B.Box(v, new Vector3(0, 1.85f, -0.2f), new Vector3(2.02f, 0.6f, 5.2f), glass, false, null, "MinibusWindows", false);
                    B.Box(v, new Vector3(0, 1.0f, 0), new Vector3(2.03f, 0.12f, 6.0f), B.Lit(new Color(0.2f, 0.35f, 0.7f), 0.4f), false, null, "MinibusStripe", false);
                }
                float wz = k < 0.85f && k >= 0.55f ? 2.3f : 1.6f;
                foreach (float sx in new[] { -0.95f, 0.95f })
                    foreach (float sz in new[] { wz, -1.6f })
                        B.Box(v, new Vector3(sx, 0.36f, sz), new Vector3(0.25f, 0.7f, 0.7f), tyre, false, null, "VanWheel", false);
            }

            // araclarin arkasinda yol boyunca beton duvar
            var wallM = B.Lit(new Color(0.62f, 0.6f, 0.56f), 0.15f);
            {
                // donus yolunun kaldirim yayinin arkasinda (agac seridinden sonra) kavisli duvar, caddenin kenarinda devam eder
                var wc = new Vector2(XC1 + RS, AV3 + RS);
                var pts = new List<Vector2>();
                pts.Add(CrossPt(AV3 + RS + 1f, -25f));
                for (float a = 180f; a <= 270.01f; a += 6f) { float r = a * Mathf.Deg2Rad; pts.Add(wc + (RS - 8f) * new Vector2(Mathf.Cos(r), Mathf.Sin(r))); }
                pts.Add(new Vector2(XC1 + 85f, AV3 + 8f));
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    Vector2 m = (pts[i] + pts[i + 1]) / 2, d = pts[i + 1] - pts[i];
                    B.Box(g, new Vector3(m.x, 1.3f, m.y), new Vector3(0.3f, 2.6f, d.magnitude + 0.1f), wallM, true, Quaternion.LookRotation(new Vector3(d.x, 0, d.y)), "LotWall");
                }
            }
            for (float z = AV3 + RS + 1f; z < Z1 - 0.01f; z += 10f)
            {
                float zb = Mathf.Min(z + 10f, Z1);
                Vector2 a0 = CrossPt(z, -25f), a1 = CrossPt(zb, -25f), mid = (a0 + a1) / 2, d = a1 - a0;
                B.Box(g, new Vector3(mid.x, 1.3f, mid.y), new Vector3(0.3f, 2.6f, d.magnitude + 0.05f), wallM, true, Quaternion.LookRotation(new Vector3(d.x, 0, d.y)), "LotWall");
            }

            // duvarin arkasinda yola dik uzanan uzun, kirmizi kiremit catili binalar (uydu: 4 tane, aralarinda toprak avlu)
            for (int i = 0; i < 4; i++)
            {
                float z = AV3 + 30f + 30f * i;
                var n = CrossN(z);
                var c = CrossPt(z, -55f);
                var bp = new Vector3(c.x, 0, c.y);
                var rot = Quaternion.LookRotation(new Vector3(n.x, 0, n.y));   // uzun ekseni (yerel z) yola dik
                const float BW = 14f, BL = 52f, WH = 4.5f;
                var b = new GameObject("LongShed").transform;
                b.SetParent(g, false);
                b.SetPositionAndRotation(bp, rot);
                B.Box(b, new Vector3(0, WH / 2, 0), new Vector3(BW, WH, BL), houseWall, true, null, "ShedWall");
                foreach (float sd in new[] { -1f, 1f })   // beşik cati: uzun ekseni boyunca iki egik yuzey
                    B.Box(b, new Vector3(sd * BW * 0.25f, WH + 1.55f, 0), new Vector3(BW * 0.58f, 0.25f, BL + 0.8f), roofRed, false, Quaternion.Euler(0, 0, sd * -24f), "ShedRoof");
                for (int w = 0; w < 8; w++)
                    foreach (float sd in new[] { -1f, 1f })
                        B.Box(b, new Vector3(sd * (BW / 2 + 0.01f), 2.4f, -BL / 2 + 4f + 6.2f * w), new Vector3(0.04f, 1.3f, 1.6f), glass, false, null, "ShedWindow", false);
            }
            // en arka kosede iki kucuk kirmizi catili bina
            for (int i = 0; i < 2; i++)
            {
                var q = CrossPt(AV3 + 138f + 6f * i, -35f - 14f * i);
                var hp = new Vector3(q.x, 0, q.y);
                B.Box(g, hp + Vector3.up * 1.8f, new Vector3(9f, 3.6f, 8f), houseWall, true, null, "House");
                foreach (float sd in new[] { -1f, 1f })
                    B.Box(g, hp + new Vector3(0, 4.6f, sd * 2f), new Vector3(9.6f, 0.2f, 4.8f), roofRed, false, Quaternion.Euler(sd * -28f, 0, 0), "HouseRoof");
            }

            // en arkada sira sira yuksek bloklar (fotograftaki gibi kirli beyaz / kiremit renkli)
            var cols = new[] { new Color(0.9f, 0.88f, 0.84f), new Color(0.78f, 0.52f, 0.42f), new Color(0.86f, 0.84f, 0.8f), new Color(0.74f, 0.46f, 0.38f) };
            for (int i = 0; i < 10; i++)
            {
                float z = AV3 + 215f + 22f * (i % 3) + 4f * H(i, 3f);
                float x = CrossPt(z, -14.4f).x + 25f + 30f * i;
                Tower(new Vector3(x, 0, z), 17f, 15f, 15 + (int)(H(i, 9f) * 7f), cols[i % cols.Length]);
            }

            // girisin iki yaninda yaya gecidi levhalari (zebra: z = AV3 + 6)
            foreach (float x in new[] { XC0 - 1.2f, XC1 + 1.2f })
            {
                var post = new Vector3(x, 0.15f, AV3 + 7.5f);
                B.Cyl(g, post + Vector3.up * 1.3f, 0.05f, 2.6f, mMetal, true, null, "SignPost");
                foreach (float sd in new[] { -1f, 1f })
                    B.Sign(g, "YAYA\nGEÇİDİ", post + new Vector3(0, 2.6f, sd * 0.06f), new Vector3(0, 0, sd), 0.75f, 0.75f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
            }
        }
    }
}

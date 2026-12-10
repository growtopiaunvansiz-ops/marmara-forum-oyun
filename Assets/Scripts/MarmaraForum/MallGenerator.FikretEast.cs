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

            // toprak alan (yoldan uzaklik: 16..80 m)
            const float Z0 = AV3 + 16f, Z1 = AV3 + 178f;
            for (float z = Z0; z < Z1 - 0.01f; z += 18f)
            {
                float zb = Mathf.Min(z + 18f, Z1);
                B.Prism(g, "DirtLot", new List<Vector2> { CrossPt(z, -16f), CrossPt(zb, -16f), CrossPt(zb, -80f), CrossPt(z, -80f) }, -0.3f, 0.06f, dirt, dirt, 0.15f, false);
            }

            // park etmis araclar: yola dik, burunlari yola bakar; 4 sira
            foreach (float off in new[] { -22f, -31f, -44f, -53f })
                for (float z = Z0 + 4f; z < Z1 - 20f; z += 2.9f)
                {
                    float h = H(off, z);
                    if (h < 0.3f) continue;   // bosluklar
                    var q = CrossPt(z, off);
                    var n = CrossN(z);
                    bool faceRoad = off == -22f || off == -44f;
                    var fwd = faceRoad ? new Vector3(n.x, 0, n.y) : new Vector3(-n.x, 0, -n.y);
                    var v = new GameObject("ParkedVan").transform;
                    v.SetParent(g, false);
                    v.SetPositionAndRotation(new Vector3(q.x, 0.06f, q.y), Quaternion.LookRotation(fwd));
                    var body = h < 0.85f ? white : grey;
                    float k = H(z, off);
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

            // kirmizi catili alcak evler (alanin arkasinda)
            for (int i = 0; i < 5; i++)
            {
                float z = Z1 - 8f - 15f * (i % 2), off = -64f - 14f * i;
                var q = CrossPt(z + 6f * i, off);
                var hp = new Vector3(q.x, 0, q.y);
                float w = 11f + 3f * H(i, 7f), d = 8f, wh = i == 2 ? 6.2f : 3.4f;
                B.Box(g, hp + Vector3.up * wh / 2, new Vector3(w, wh, d), houseWall, true, null, "House");
                foreach (float sd in new[] { -1f, 1f })   // kirma cati: iki egik yuzey
                    B.Box(g, hp + new Vector3(0, wh + 1.0f, sd * d * 0.25f), new Vector3(w + 0.6f, 0.2f, d * 0.6f), roofRed, false, Quaternion.Euler(sd * -28f, 0, 0), "HouseRoof");
                B.Box(g, hp + new Vector3(-w * 0.2f, wh * 0.55f, d / 2 + 0.01f), new Vector3(1.2f, 1.2f, 0.04f), glass, false, null, "HouseWindow", false);
                B.Box(g, hp + new Vector3(w * 0.2f, wh * 0.55f, d / 2 + 0.01f), new Vector3(1.2f, 1.2f, 0.04f), glass, false, null, "HouseWindow", false);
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

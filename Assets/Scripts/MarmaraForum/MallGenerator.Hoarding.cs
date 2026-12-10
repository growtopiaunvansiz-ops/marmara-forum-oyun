using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        /// <summary>
        /// Metro insaati panolari (Fikret Yuzatli Cd., parktan sonraki bati yani, eski agac seridinde):
        /// Street View'daki gibi 3x3 m belediye panolari sirayla 6 tasarim (acik mavi "...YENILEYEREK HIZMETE ACTIK", koyu mavi amblemli,
        /// beyaz "Fen Isleri", havadan park fotografi, "...ACTIK", koyu mavi slogan); aralarinda kahverengi dikmeler. Amblem
        /// gercek logo degil, sade bir cizim. Panolar carpismali (santiyeye girilmez).
        /// Rastgele sayi kullanmaz: dunyanin geri kalaninin yeri degismesin.
        /// </summary>
        void MetroHoarding(List<Vector2> p, List<Vector2> n)
        {
            var holder = new GameObject("MetroHoarding").transform;
            holder.SetParent(stat, false);
            var red = B.Lit(new Color(0.84f, 0.1f, 0.2f), 0.3f);
            var blue = B.Lit(new Color(0.12f, 0.25f, 0.6f), 0.3f);
            var sky = B.Lit(new Color(0.62f, 0.8f, 0.9f), 0.3f);
            var white = B.Lit(new Color(0.95f, 0.95f, 0.93f), 0.3f);
            var pink = B.Lit(new Color(0.9f, 0.25f, 0.4f), 0.3f);
            var postBrown = B.Lit(new Color(0.5f, 0.28f, 0.14f), 0.3f);
            var navy2 = B.Lit(new Color(0.08f, 0.2f, 0.55f), 0.3f);
            var lightBlue = B.Lit(new Color(0.8f, 0.88f, 0.94f), 0.3f);
            var royal = B.Lit(new Color(0.1f, 0.3f, 0.72f), 0.3f);
            var aerial = B.Lit(new Color(0.3f, 0.5f, 0.25f), 0.2f);
            var path = B.Lit(new Color(0.85f, 0.82f, 0.72f), 0.2f);
            var leaf = B.Lit(new Color(0.18f, 0.35f, 0.15f), 0.2f);
            var barRed = B.Lit(new Color(0.85f, 0.12f, 0.1f), 0.5f);
            var barWhite = B.Lit(new Color(0.95f, 0.95f, 0.95f), 0.5f);
            var orange = B.Lit(new Color(0.98f, 0.5f, 0.1f), 0.4f);
            var navy = B.Lit(new Color(0.15f, 0.2f, 0.35f), 0.3f);
            var skin = B.Lit(new Color(0.95f, 0.8f, 0.68f), 0.2f);
            var yellow = B.Lit(new Color(1f, 0.9f, 0.2f), 0.5f);
            var grey = B.Lit(new Color(0.55f, 0.57f, 0.6f), 0.3f);
            var dark = B.Lit(new Color(0.18f, 0.18f, 0.2f), 0.2f);
            Color none = new Color(0, 0, 0, 0), wc = Color.white;
            const float W = 3.0f, H = 3.0f, Y0 = 0.1f;

            void Worker(Transform g, float x, float s)
            {
                float z = 0.07f;
                B.Box(g, new Vector3(x, Y0 + 0.55f * s, z), new Vector3(0.42f * s, 0.6f * s, 0.04f), navy, false, null, "WLegs", false);
                B.Box(g, new Vector3(x, Y0 + 1.15f * s, z), new Vector3(0.55f * s, 0.65f * s, 0.05f), orange, false, null, "WVest", false);
                B.Box(g, new Vector3(x, Y0 + 1.1f * s, z + 0.03f), new Vector3(0.56f * s, 0.07f * s, 0.01f), yellow, false, null, "WStripe", false);
                B.Sphere(g, new Vector3(x, Y0 + 1.68f * s, z), new Vector3(0.36f, 0.4f, 0.06f) * s, skin, false, "WHead", false);
                B.Sphere(g, new Vector3(x, Y0 + 1.84f * s, z + 0.01f), new Vector3(0.44f, 0.24f, 0.07f) * s, orange, false, "WHelmet", false);
            }

            int i = 0;
            foreach (var (q, nn, t) in Along(p, n, W + 0.05f, 2f))
            {
                if (AtSideStreet(q, 4f)) { i++; continue; }
                var c = q + nn * 6.7f;
                var g = new GameObject("HoardingPanel").transform;
                g.SetParent(holder, false);
                g.position = new Vector3(c.x, 0, c.y);
                g.rotation = Quaternion.LookRotation(new Vector3(-nn.x, 0, -nn.y));   // on yuzu (+z) yola bakar
                int d = i % 6;
                // Street View (Fikret Yuzatli Cd.): acik mavi / koyu mavi / beyaz belediye panolari, aralarinda kahverengi dikmeler
                var bg = d == 0 || d == 4 ? lightBlue : d == 1 || d == 5 ? royal : d == 2 ? white : aerial;
                B.Box(g, new Vector3(0, Y0 + H / 2, 0), new Vector3(W, H, 0.08f), bg, true, null, "HoardingBoard");
                B.Box(g, new Vector3(W / 2 + 0.03f, Y0 + H / 2, 0.06f), new Vector3(0.1f, H + 0.1f, 0.1f), postBrown, false, null, "HoardingPost", false);
                Color navyC = new Color(0.08f, 0.2f, 0.55f);
                void Emblem(Vector3 at, float s, Material m)   // sade bir belediye amblemi (gercek logo degil): halka + kubbe + minareler
                {
                    B.Cyl(g, at, 0.32f * s, 0.01f, m, false, Quaternion.Euler(90, 0, 0), "EmblemRing", false);
                    B.Cyl(g, at + new Vector3(0, 0, 0.005f), 0.27f * s, 0.01f, bg, false, Quaternion.Euler(90, 0, 0), "EmblemInner", false);
                    B.Sphere(g, at + new Vector3(0, -0.04f * s, 0.01f), new Vector3(0.26f, 0.2f, 0.01f) * s, m, false, "EmblemDome", false);
                    foreach (float mx in new[] { -0.17f, 0.17f })
                        B.Box(g, at + new Vector3(mx * s, 0.02f * s, 0.01f), new Vector3(0.03f, 0.34f, 0.01f) * s, m, false, null, "EmblemMinaret", false);
                }
                switch (d)
                {
                    case 0:
                        B.Sign(g, "TOPKAPI\nDEPREM PARKI'NI\nYENİLEYEREK", new Vector3(0, Y0 + 1.95f, 0.06f), Vector3.forward, 2.8f, 1.6f, none, navyC, true, 60);
                        B.Box(g, new Vector3(0, Y0 + 0.65f, 0.05f), new Vector3(2.6f, 0.55f, 0.01f), navy2, false, null, "HoardingBand", false);
                        B.Sign(g, "HİZMETE AÇTIK", new Vector3(0, Y0 + 0.65f, 0.07f), Vector3.forward, 2.5f, 0.5f, none, wc, true, 60);
                        break;
                    case 1:
                        Emblem(new Vector3(0.75f, Y0 + 1.75f, 0.05f), 1.4f, white);
                        B.Box(g, new Vector3(0.05f, Y0 + 1.5f, 0.05f), new Vector3(0.02f, 1.1f, 0.01f), white, false, null, "Divider", false);
                        B.Sign(g, "BÜYÜKŞEHİR\nBELEDİYESİ", new Vector3(0.75f, Y0 + 1.0f, 0.06f), Vector3.forward, 1.3f, 0.45f, none, wc, true, 30);
                        B.Sign(g, "Şehrimiz için\nçalışıyoruz", new Vector3(-0.75f, Y0 + 1.5f, 0.06f), Vector3.forward, 1.3f, 0.7f, none, wc, false, 34);
                        break;
                    case 2:
                        Emblem(new Vector3(-0.6f, Y0 + 2.1f, 0.05f), 1.1f, navy2);
                        B.Box(g, new Vector3(0, Y0 + 2.0f, 0.05f), new Vector3(0.02f, 0.9f, 0.01f), navy2, false, null, "Divider", false);
                        B.Sign(g, "FEN\nİŞLERİ\nDAİRESİ\nBAŞKANLIĞI", new Vector3(0.65f, Y0 + 2.0f, 0.06f), Vector3.forward, 1.1f, 1.0f, none, navyC, true, 30);
                        B.Sign(g, "Bilgi: 153", new Vector3(0, Y0 + 0.5f, 0.06f), Vector3.forward, 2.4f, 0.3f, none, navyC, false, 24);
                        break;
                    case 3:
                        // havadan park fotografi: yesil zemin, acik yollar, agac lekeleri
                        B.Box(g, new Vector3(-0.2f, Y0 + 1.5f, 0.05f), new Vector3(0.12f, H - 0.2f, 0.01f), path, false, Quaternion.Euler(0, 0, 20f), "ParkPath", false);
                        B.Box(g, new Vector3(0.3f, Y0 + 1.2f, 0.05f), new Vector3(2.6f, 0.1f, 0.01f), path, false, Quaternion.Euler(0, 0, -12f), "ParkPath", false);
                        for (int k = 0; k < 9; k++)
                            B.Sphere(g, new Vector3(-1.2f + 0.3f * k, Y0 + 0.5f + 0.27f * ((k * 7) % 9), 0.06f), new Vector3(0.32f, 0.32f, 0.01f), leaf, false, "ParkTree", false);
                        break;
                    case 4:
                        B.Sign(g, "TURGUT ÖZAL\nANI MEKÂNI'NI", new Vector3(0, Y0 + 1.95f, 0.06f), Vector3.forward, 2.8f, 1.2f, none, navyC, true, 60);
                        B.Box(g, new Vector3(0, Y0 + 0.9f, 0.05f), new Vector3(1.4f, 0.5f, 0.01f), navy2, false, null, "HoardingBand", false);
                        B.Sign(g, "AÇTIK", new Vector3(0, Y0 + 0.9f, 0.07f), Vector3.forward, 1.3f, 0.45f, none, wc, true, 60);
                        break;
                    default:
                        Emblem(new Vector3(0, Y0 + 1.9f, 0.05f), 1.6f, white);
                        B.Sign(g, "Birlikte yeniliyoruz", new Vector3(0, Y0 + 0.9f, 0.06f), Vector3.forward, 2.6f, 0.4f, none, wc, true, 40);
                        break;
                }
                i++;
            }
        }
    }
}

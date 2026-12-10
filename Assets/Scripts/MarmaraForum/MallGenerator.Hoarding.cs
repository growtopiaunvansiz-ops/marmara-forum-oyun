using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        /// <summary>
        /// Metro insaati panolari (Fikret Yuzatli Cd., parktan sonraki bati yani, eski agac seridinde):
        /// 3 m'lik renkli panolar sirayla 6 tasarim (slogan, kaskli isciler, tunel, hat adi, entegrasyon, tesekkur),
        /// arkada dikmeler, onde kirmizi-beyaz plastik bariyerler. Panolar carpismali (santiyeye girilmez).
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
            var post = B.Lit(new Color(0.25f, 0.26f, 0.28f), 0.4f, 0.5f);
            var barRed = B.Lit(new Color(0.85f, 0.12f, 0.1f), 0.5f);
            var barWhite = B.Lit(new Color(0.95f, 0.95f, 0.95f), 0.5f);
            var orange = B.Lit(new Color(0.98f, 0.5f, 0.1f), 0.4f);
            var navy = B.Lit(new Color(0.15f, 0.2f, 0.35f), 0.3f);
            var skin = B.Lit(new Color(0.95f, 0.8f, 0.68f), 0.2f);
            var yellow = B.Lit(new Color(1f, 0.9f, 0.2f), 0.5f);
            var grey = B.Lit(new Color(0.55f, 0.57f, 0.6f), 0.3f);
            var dark = B.Lit(new Color(0.18f, 0.18f, 0.2f), 0.2f);
            Color none = new Color(0, 0, 0, 0), wc = Color.white;
            const float W = 3.0f, H = 2.6f, Y0 = 0.1f;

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
                var bg = d == 0 ? red : d == 1 ? sky : d == 2 ? white : d == 3 ? blue : d == 4 ? pink : white;
                B.Box(g, new Vector3(0, Y0 + H / 2, 0), new Vector3(W, H, 0.08f), bg, true, null, "HoardingBoard");
                B.Box(g, new Vector3(0, Y0 + H + 0.04f, 0), new Vector3(W + 0.04f, 0.08f, 0.12f), white, false, null, "HoardingCap", false);
                B.Box(g, new Vector3(W / 2, Y0 + H / 2, -0.1f), new Vector3(0.1f, H, 0.1f), post, false, null, "HoardingPost", false);
                switch (d)
                {
                    case 0:
                        B.Sign(g, "METRODA BÜYÜK ATILIM!", new Vector3(0, Y0 + 2.05f, 0.06f), Vector3.forward, 2.8f, 0.5f, none, wc, true, 60);
                        B.Sign(g, "Projeler birer birer hayata geçiyor.\nDaha iyi yarınlar için.", new Vector3(0, Y0 + 1.45f, 0.06f), Vector3.forward, 2.6f, 0.5f, none, wc, false, 30);
                        B.Box(g, new Vector3(0, Y0 + 0.85f, 0.05f), new Vector3(2.7f, 0.5f, 0.01f), white, false, null, "HoardingBand", false);
                        B.Sign(g, "ÇEKMEKÖY - SANCAKTEPE - SULTANBEYLİ\nMETRO HATTI İNŞAATI", new Vector3(0, Y0 + 0.85f, 0.07f), Vector3.forward, 2.6f, 0.46f, none, new Color(0.84f, 0.1f, 0.2f), true, 30);
                        break;
                    case 1:
                        Worker(g, -0.9f, 1.05f); Worker(g, 0f, 1.15f); Worker(g, 0.9f, 1.0f);
                        break;
                    case 2:
                        // tunel: gri halka, koyu ic, raylar
                        B.Cyl(g, new Vector3(0, Y0 + 1.25f, 0.05f), 1.05f, 0.02f, grey, false, Quaternion.Euler(90, 0, 0), "TunnelRing", false);
                        B.Cyl(g, new Vector3(0, Y0 + 1.25f, 0.07f), 0.85f, 0.02f, dark, false, Quaternion.Euler(90, 0, 0), "TunnelHole", false);
                        B.Cyl(g, new Vector3(0, Y0 + 1.25f, 0.085f), 0.35f, 0.01f, B.Unlit(new Color(1f, 0.95f, 0.7f)), false, Quaternion.Euler(90, 0, 0), "TunnelLight", false);
                        foreach (float rx in new[] { -0.3f, 0.3f })
                            B.Box(g, new Vector3(rx, Y0 + 0.75f, 0.1f), new Vector3(0.05f, 0.6f, 0.01f), grey, false, Quaternion.Euler(0, 0, rx > 0 ? 25f : -25f), "TunnelRail", false);
                        Worker(g, 1.15f, 0.8f);
                        break;
                    case 3:
                        B.Sign(g, "RAYLI SİSTEM\nÇALIŞMASI", new Vector3(0, Y0 + 1.7f, 0.06f), Vector3.forward, 2.6f, 1.0f, none, wc, true, 60);
                        B.Box(g, new Vector3(0, Y0 + 0.75f, 0.05f), new Vector3(2.4f, 0.06f, 0.01f), white, false, null, "HoardingLine", false);
                        B.Sign(g, "Yakında hizmetinizde", new Vector3(0, Y0 + 0.5f, 0.06f), Vector3.forward, 2.4f, 0.35f, none, new Color(1f, 0.85f, 0.3f), false, 30);
                        break;
                    case 4:
                        for (int k = 0; k < 3; k++)
                        {
                            float x = -0.9f + k * 0.9f;
                            B.Cyl(g, new Vector3(x, Y0 + 1.75f, 0.05f), 0.3f, 0.02f, white, false, Quaternion.Euler(90, 0, 0), "StepCircle", false);
                            B.Sign(g, (k + 1).ToString(), new Vector3(x, Y0 + 1.75f, 0.075f), Vector3.forward, 0.5f, 0.5f, none, new Color(0.9f, 0.25f, 0.4f), true, 50);
                        }
                        B.Box(g, new Vector3(0, Y0 + 0.55f, 0.05f), new Vector3(2.7f, 0.5f, 0.01f), white, false, null, "HoardingBand", false);
                        B.Sign(g, "ENTEGRASYON HATTI", new Vector3(0, Y0 + 0.55f, 0.07f), Vector3.forward, 2.6f, 0.42f, none, new Color(0.9f, 0.25f, 0.4f), true, 40);
                        break;
                    default:
                        Worker(g, -1.0f, 0.95f); Worker(g, -0.35f, 1.05f);
                        B.Sign(g, "Anlayışınız için\nteşekkür ederiz", new Vector3(0.75f, Y0 + 1.5f, 0.06f), Vector3.forward, 1.4f, 0.8f, none, new Color(0.12f, 0.25f, 0.6f), true, 40);
                        break;
                }
                // onde kirmizi-beyaz plastik bariyerler
                for (int k = 0; k < 3; k++)
                    B.Box(g, new Vector3(-1f + k, Y0 + 0.4f, 1.3f), new Vector3(0.95f, 0.8f, 0.4f), (i * 3 + k) % 2 == 0 ? barRed : barWhite, true, null, "PlasticBarrier");
                i++;
            }
        }
    }
}

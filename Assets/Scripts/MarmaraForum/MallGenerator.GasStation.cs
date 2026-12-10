using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Petrol pompalarinin dunya konumlari (benzin doldurma icin).</summary>
    public static class GasPumps
    {
        public static readonly System.Collections.Generic.List<Vector3> Points = new System.Collections.Generic.List<Vector3>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Points.Clear();
        public static bool Near(Vector3 p, float r, out Vector3 pump)
        {
            pump = default; float best = r * r; bool found = false;
            foreach (var q in Points)
            {
                float dx = q.x - p.x, dz = q.z - p.z, d = dx * dx + dz * dz;
                if (d < best && Mathf.Abs(q.y - p.y) < 3f) { best = d; pump = q; found = true; }
            }
            return found;
        }
    }

    public partial class MallGenerator
    {
        /// <summary>
        /// Prof. Dr. Turan Gunes Cd. kenarinda akaryakit istasyonu (Street View fotografina gore): cadde kaldirimina bitisik beton
        /// saha, iki sari-kirmizi kanopi (buyuk olan benzin/motorin, kucuk olan otogaz), pompa adalari, market, direk tabelasi,
        /// LPG tanki kafesi ve kirmizi konteyner. Arkasinda alcak duvar + yuksek tel orgu cit ve isik direkleri, onun arkasinda saha.
        /// Logo/marka kopyalanmadi: kendi tasarimimiz "PETROL". Rastgele sayi kullanmaz.
        /// </summary>
        /// <param name="ne">Arsanin kuzeydogu kosesi (kaldirimin guney kenari, Fikret Yuzatli tarafi).</param>
        /// <param name="pitchW">Sahanin bati ucu (x), cit oraya kadar uzanir.</param>
        void GasStation(Vector3 ne, float pitchW)
        {
            GasPumps.Points.Clear();
            var g = new GameObject("GasStation").transform;
            g.SetParent(stat, false);
            g.position = ne;
            const float L = 56f, D = 20f;
            var concrete = B.Lit(new Color(0.6f, 0.6f, 0.58f), 0.15f);
            var yellow = B.Lit(new Color(0.98f, 0.8f, 0.05f), 0.45f);
            var red = B.Lit(new Color(0.86f, 0.1f, 0.08f), 0.45f);
            var white = B.Lit(new Color(0.94f, 0.94f, 0.92f), 0.35f);
            var grey = B.Lit(new Color(0.72f, 0.72f, 0.7f), 0.3f);
            var dark = B.Lit(new Color(0.12f, 0.13f, 0.15f), 0.5f);
            var glass = B.Lit(new Color(0.25f, 0.4f, 0.5f), 0.9f, 0.3f);
            var paint = B.Lit(new Color(0.95f, 0.78f, 0.1f), 0.2f);
            var fence = B.Lit(new Color(0.35f, 0.4f, 0.38f), 0.4f, 0.5f);
            var wall = B.Lit(new Color(0.66f, 0.66f, 0.63f), 0.15f);
            var shrub = B.Lit(new Color(0.22f, 0.38f, 0.18f), 0.1f);

            // beton saha + sari park/serit cizgileri
            B.Box(g, new Vector3(-L / 2, 0.07f, -D / 2), new Vector3(L, 0.14f, D), concrete, true, null, "Forecourt", false);
            foreach (var (c, s) in new[] { (new Vector3(-38f, 0.145f, -3f), new Vector3(0.15f, 0.01f, 5f)), (new Vector3(-36f, 0.145f, -5.5f), new Vector3(4f, 0.01f, 0.15f)),
                                           (new Vector3(-22f, 0.145f, -16.5f), new Vector3(22f, 0.01f, 0.15f)), (new Vector3(-48f, 0.145f, -12f), new Vector3(0.15f, 0.01f, 8f)) })
                B.Box(g, c, s, paint, false, null, "ForecourtLine", false);
            // yagmur izgarasi (kaldirim boyunca)
            B.Box(g, new Vector3(-L / 2, 0.145f, -1.2f), new Vector3(L - 4f, 0.01f, 0.35f), dark, false, null, "Drain", false);

            void Canopy(float cx, float cz, float w, float d, float h, float[] islands)
            {
                B.Box(g, new Vector3(cx, h + 0.55f, cz), new Vector3(w, 0.5f, d), yellow, true, null, "CanopyYellow");
                B.Box(g, new Vector3(cx, h + 0.18f, cz), new Vector3(w + 0.05f, 0.26f, d + 0.05f), red, false, null, "CanopyRed");
                B.Box(g, new Vector3(cx, h, cz), new Vector3(w - 0.1f, 0.1f, d - 0.1f), white, false, null, "CanopyUnder", false);
                for (int k = 0; k < 6; k++)   // tavan lambalari
                    B.Box(g, new Vector3(cx - w * 0.35f + w * 0.14f * k, h - 0.07f, cz + ((k & 1) == 0 ? -1.5f : 1.5f)), new Vector3(0.9f, 0.05f, 0.35f), white, false, null, "CanopyLamp", false);
                foreach (float ix in islands)
                {
                    B.Box(g, new Vector3(ix, 0.24f, cz), new Vector3(1.3f, 0.2f, 6.4f), grey, true, null, "PumpIsland");
                    foreach (float e in new[] { -3.25f, 3.25f })   // ada ucu sari-siyah tampon
                        B.Box(g, new Vector3(ix, 0.45f, cz + e), new Vector3(1.0f, 0.5f, 0.12f), yellow, true, null, "IslandBumper", false);
                    B.Box(g, new Vector3(ix, h / 2 + 0.15f, cz), new Vector3(0.55f, h - 0.1f, 0.55f), white, true, null, "CanopyPillar");
                    B.Box(g, new Vector3(ix, 2.2f, cz), new Vector3(0.6f, 1.0f, 0.6f), yellow, false, null, "PillarBand", false);
                    foreach (float pz in new[] { -1.9f, 1.9f })
                    {
                        var p = new Vector3(ix, 0.34f, cz + pz);
                        GasPumps.Points.Add(ne + p);
                        B.Box(g, p + Vector3.up * 0.9f, new Vector3(0.85f, 1.8f, 0.55f), white, true, null, "Pump");
                        B.Box(g, p + Vector3.up * 0.25f, new Vector3(0.87f, 0.5f, 0.57f), yellow, false, null, "PumpBase", false);
                        B.Box(g, p + Vector3.up * 1.85f, new Vector3(0.87f, 0.25f, 0.57f), red, false, null, "PumpTop", false);
                        foreach (float sx in new[] { -1f, 1f })
                        {
                            B.Box(g, p + new Vector3(sx * 0.43f, 1.35f, 0), new Vector3(0.02f, 0.4f, 0.4f), dark, false, null, "PumpScreen", false);
                            B.Box(g, p + new Vector3(sx * 0.48f, 0.9f, 0.1f), new Vector3(0.1f, 0.5f, 0.12f), dark, false, null, "PumpNozzle", false);
                        }
                        B.Cyl(g, p + new Vector3(0.35f, 0.3f, pz > 0 ? 0.45f : -0.45f), 0.1f, 0.6f, red, false, null, "Extinguisher", false);
                    }
                }
            }
            Canopy(-22f, -9f, 22f, 10f, 5.2f, new[] { -28f, -16f });   // benzin / motorin
            Canopy(-44f, -9f, 11f, 8f, 4.8f, new[] { -44f });          // otogaz
            B.Sign(g, "OTOGAZ", new Vector3(-44f, 3.6f, -9f + 0.29f), Vector3.forward, 1.3f, 0.6f, new Color(0.12f, 0.35f, 0.75f), Color.white, true, 40);
            B.Sign(g, "OTOGAZ", new Vector3(-44f, 3.6f, -9f - 0.29f), Vector3.back, 1.3f, 0.6f, new Color(0.12f, 0.35f, 0.75f), Color.white, true, 40);
            foreach (float sd in new[] { -1f, 1f })   // kanopi alnina marka yazisi
                B.Sign(g, "PETROL", new Vector3(-22f, 5.78f, -9f + sd * 5.03f), new Vector3(0, 0, sd), 4f, 0.45f, new Color(0, 0, 0, 0), new Color(0.86f, 0.1f, 0.08f), true, 40);

            // market (kanopinin arkasinda, dogu ucta)
            {
                var m = new Vector3(-5f, 0.14f, -15f);
                B.Box(g, m + Vector3.up * 2f, new Vector3(8f, 4f, 8f), white, true, null, "Shop");
                B.Box(g, m + new Vector3(0, 4.2f, 0), new Vector3(8.3f, 0.4f, 8.3f), red, false, null, "ShopRoof", false);
                B.Box(g, m + new Vector3(-0.5f, 1.4f, 4.01f), new Vector3(6.4f, 2.4f, 0.05f), glass, false, null, "ShopWindow", false);
                B.Box(g, m + new Vector3(2.4f, 1.1f, 4.03f), new Vector3(1.2f, 2.2f, 0.05f), dark, false, null, "ShopDoor", false);
                B.Sign(g, "MARKET", m + new Vector3(0, 3.3f, 4.05f), Vector3.forward, 4f, 0.7f, new Color(0.86f, 0.1f, 0.08f), Color.white, true, 40);
            }
            // direk tabelasi + fiyat panosu (cadde yonune, iki yuzlu)
            {
                var b = new Vector3(-1.5f, 0.14f, -2.5f);
                B.Box(g, b + Vector3.up * 3.5f, new Vector3(0.3f, 7f, 0.3f), grey, true, null, "PylonPole");
                B.Box(g, b + Vector3.up * 6.6f, new Vector3(0.35f, 2.2f, 2.2f), yellow, false, null, "PylonSign");
                B.Box(g, b + Vector3.up * 4.3f, new Vector3(0.3f, 2.2f, 1.8f), dark, false, null, "PriceBoard");
                foreach (float sd in new[] { -1f, 1f })
                {
                    var f = new Vector3(sd, 0, 0);
                    B.Sign(g, "PETROL", b + new Vector3(sd * 0.19f, 6.6f, 0), f, 2.0f, 0.8f, new Color(0.86f, 0.1f, 0.08f), new Color(1f, 0.85f, 0.1f), true, 40);
                    B.Sign(g, "BENZİN   44,90\nMOTORİN 46,10\nOTOGAZ   23,70", b + new Vector3(sd * 0.16f, 4.3f, 0), f, 1.7f, 2.0f, new Color(0, 0, 0, 0), new Color(1f, 0.75f, 0.2f), true, 40);
                }
            }
            // LPG tanki kafesi + kirmizi konteyner (bati ucta)
            {
                var k = new Vector3(-53f, 0.14f, -6f);
                B.Box(g, k + Vector3.up * 0.4f, new Vector3(4f, 0.8f, 7f), wall, true, null, "LpgPlinth");
                for (int i = 0; i <= 4; i++)
                {
                    B.Box(g, k + new Vector3(1.95f, 1.6f, -3.4f + 1.7f * i), new Vector3(0.06f, 1.6f, 0.06f), white, false, null, "LpgCagePost", false);
                    B.Box(g, k + new Vector3(-1.95f, 1.6f, -3.4f + 1.7f * i), new Vector3(0.06f, 1.6f, 0.06f), white, false, null, "LpgCagePost", false);
                }
                foreach (float y in new[] { 1.2f, 1.8f, 2.4f })
                    foreach (float sx in new[] { -1.95f, 1.95f })
                        B.Box(g, k + new Vector3(sx, y, 0), new Vector3(0.05f, 0.05f, 6.9f), white, false, null, "LpgCageRail", false);
                B.Box(g, k + new Vector3(0, 1.6f, 0), new Vector3(3.95f, 1.6f, 6.9f), white, true, null, "LpgCageCollider", false).GetComponent<Renderer>().enabled = false;
                B.Sign(g, "LPG", k + new Vector3(2f, 1.6f, 0.9f), Vector3.right, 1.1f, 0.45f, Color.white, new Color(0.86f, 0.1f, 0.08f), true, 40);
                B.Box(g, new Vector3(-42f, 1.4f, -16.5f), new Vector3(6f, 2.6f, 2.5f), B.Lit(new Color(0.78f, 0.18f, 0.12f), 0.3f), true, null, "Container");
                B.Box(g, new Vector3(-50f, 1.0f, -17.5f), new Vector3(10f, 1.8f, 2.4f), shrub, true, null, "Hedge");
            }
            // arka: alcak duvar + yuksek tel orgu cit (sahanin onu boyunca) + isik direkleri
            {
                float x0 = pitchW - ne.x, zf = -D - 0.6f;
                float len = -x0;
                B.Box(g, new Vector3(x0 / 2, 0.45f, zf), new Vector3(len, 0.9f, 0.3f), wall, true, null, "PitchWall");
                for (float x = 0f; x >= x0 - 0.01f; x -= 3f)
                    B.Box(g, new Vector3(x, 3.4f, zf), new Vector3(0.08f, 5f, 0.08f), fence, false, null, "FencePost", false);
                foreach (float y in new[] { 1.7f, 3.4f, 5.0f, 5.85f })
                    B.Box(g, new Vector3(x0 / 2, y, zf), new Vector3(len, 0.04f, 0.04f), fence, false, null, "FenceRail", false);
                for (float x = -1.5f; x >= x0; x -= 0.5f)   // tel orgu: ince dikey teller
                    B.Box(g, new Vector3(x, 3.4f, zf), new Vector3(0.012f, 5f, 0.012f), fence, false, null, "FenceWire", false);
                B.Box(g, new Vector3(x0 / 2, 3.4f, zf), new Vector3(len, 5f, 0.05f), fence, true, null, "FenceCollider", false).GetComponent<Renderer>().enabled = false;
                foreach (float x in new[] { -6f, x0 * 0.5f, x0 + 2f })
                {
                    B.Box(g, new Vector3(x, 7.5f, zf - 1f), new Vector3(0.3f, 15f, 0.3f), grey, true, null, "FloodPole");
                    B.Box(g, new Vector3(x, 15f, zf - 1.3f), new Vector3(2.2f, 1.2f, 0.4f), dark, false, null, "Floodlight", false);
                }
            }
        }
    }
}

using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        /// <summary>
        /// The Istanbul Rezidans (Street View): Fikret Yuzatli Cd. kenarinda yan yana iki yuksek kule. Her katin beton doseme
        /// plakasi bir oncekinden biraz kayik (kademeli, "testere disli" gorunum), aralari cam cephe ve cam korkuluklu balkonlar;
        /// alt 2 kat ikisini birlestiren genis cam vitrinli carsi (podyum), girisin onunde egik kolonlar ve uzun bir sacak.
        /// Rastgele sayi kullanmaz.
        /// </summary>
        void IstanbulRezidans(System.Func<float, float> edgeX)
        {
            var slab = B.Lit(new Color(0.86f, 0.86f, 0.84f), 0.25f);
            var glass = B.Lit(new Color(0.2f, 0.28f, 0.34f), 0.92f, 0.4f);
            var rail = B.Lit(new Color(0.55f, 0.68f, 0.72f), 0.9f, 0.2f);
            var core = B.Lit(new Color(0.32f, 0.33f, 0.34f), 0.3f);
            
            // yolun yonune hizali kap: yerel +z yol boyunca, yerel +x yoldan uzaga (doguya)
            float zc = ZN - 55f;
            var a = new Vector2(edgeX(zc - 10f), zc - 10f); var b = new Vector2(edgeX(zc + 10f), zc + 10f);
            var dir = (b - a).normalized;
            var g = new GameObject("IstanbulRezidans").transform;
            g.SetParent(stat, false);
            g.SetPositionAndRotation(new Vector3(edgeX(zc) + 6f, 0f, zc), Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)));

            // podyum (Street View, Turan Gunes Cd. 142): genis, ince beton "masa" plakasi; altinda geride kalan cam vitrinli
            // dukkanlar/kafeler, plakayi tasiyan uzun egik (V) beton kolonlar, onde turuncu sandalyeli masalar; plakanin ustu cam korkuluklu teras
            const float PL = 92f, PD = 30f, PH = 8.6f;
            var conc = B.Lit(new Color(0.8f, 0.8f, 0.78f), 0.2f);
            B.Box(g, new Vector3(PD / 2 + 6f, PH + 0.4f, 0), new Vector3(PD + 8f, 0.8f, PL + 8f), conc, true, null, "RezDeck");
            B.Box(g, new Vector3(PD / 2 + 6f, (PH - 0.2f) / 2, 0), new Vector3(PD - 6f, PH - 0.2f, PL - 6f), glass, true, null, "RezShops");
            B.Box(g, new Vector3(9f - 0.08f, PH - 1.6f, 0), new Vector3(0.1f, 1.2f, PL - 6f), B.Lit(new Color(0.12f, 0.12f, 0.13f), 0.3f), false, null, "RezFascia", false);
            string[] shops = { "KAFE", "LOUNGE", "BURGER", "PASTANE", "ECZANE" };
            for (int i = 0; i < shops.Length; i++)
                B.Sign(g, shops[i], new Vector3(9f - 0.15f, PH - 1.6f, -PL / 2 + 12f + 17f * i), Vector3.left, 6f, 1f, new Color(0, 0, 0, 0), i % 2 == 0 ? new Color(0.9f, 0.2f, 0.15f) : new Color(0.95f, 0.75f, 0.3f), true, 60);
            // egik V kolonlar: on ve arka cephede, iki uc cephede
            for (float z = -PL / 2; z <= PL / 2 + 0.1f; z += 9.2f)
                foreach (float x in new[] { 4f, PD + 8f })
                    foreach (float t in new[] { -13f, 13f })
                        B.Box(g, new Vector3(x, PH / 2, z + Mathf.Sign(t) * 0.9f), new Vector3(0.6f, PH + 0.8f, 0.6f), conc, true, Quaternion.Euler(t, 0, 0), "RezColumn", false);
            for (float x = 10f; x <= PD + 2f; x += 9f)
                foreach (float z in new[] { -PL / 2 - 2f, PL / 2 + 2f })
                    B.Box(g, new Vector3(x, PH / 2, z), new Vector3(0.6f, PH + 0.8f, 0.6f), conc, true, Quaternion.Euler(0, 0, x % 18f < 9f ? 10f : -10f), "RezColumn", false);
            // terasta cam korkuluk
            foreach (float x in new[] { 2.05f, PD + 9.95f })
                B.Box(g, new Vector3(x, PH + 1.35f, 0), new Vector3(0.08f, 1.1f, PL + 8f), rail, false, null, "RezDeckRail", false);
            foreach (float z in new[] { -PL / 2 - 3.95f, PL / 2 + 3.95f })
                B.Box(g, new Vector3(PD / 2 + 6f, PH + 1.35f, z), new Vector3(PD + 8f, 1.1f, 0.08f), rail, false, null, "RezDeckRail", false);
            // vitrin onunde kafe masalari (turuncu sandalyeler)
            var orange = B.Lit(new Color(0.9f, 0.4f, 0.15f), 0.4f);
            var table = B.Lit(new Color(0.25f, 0.22f, 0.2f), 0.3f);
            for (float z = -PL / 2 + 6f; z < PL / 2 - 4f; z += 4.5f)
            {
                if (Mathf.Repeat(z, 13.5f) < 4.5f) continue;
                B.Box(g, new Vector3(6.5f, 0.75f, z), new Vector3(0.8f, 0.05f, 0.8f), table, false, null, "CafeTable", false);
                B.Box(g, new Vector3(6.5f, 0.37f, z), new Vector3(0.08f, 0.74f, 0.08f), table, false, null, "CafeTableLeg", false);
                foreach (float sz in new[] { -0.75f, 0.75f })
                {
                    B.Box(g, new Vector3(6.5f, 0.45f, z + sz), new Vector3(0.5f, 0.06f, 0.5f), orange, false, null, "CafeChair", false);
                    B.Box(g, new Vector3(6.5f, 0.75f, z + sz * 1.45f), new Vector3(0.5f, 0.6f, 0.06f), orange, false, null, "CafeChairBack", false);
                }
            }

            // iki kule: kat plakalari kademeli kayar
            foreach (var (tz, floors, phase) in new[] { (-24f, 22, 0f), (24f, 25, 1.7f) })
            {
                var t = new Vector3(PD / 2 + 4f, PH + 0.8f, tz);
                const float W = 21f, D = 26f, FH = 3.3f;   // W: yola dik, D: yol boyunca
                B.Box(g, t + new Vector3(0, floors * FH / 2, 0), new Vector3(W - 6f, floors * FH, D - 8f), core, true, null, "RezCore");
                for (int k = 0; k < floors; k++)
                {
                    // her kat bir oncekine gore biraz kayar; birkac katta bir yon degistirir (fotograftaki testere gorunumu)
                    float sx = 1.6f * Mathf.Sin(k * 0.55f + phase), sz = 2.2f * Mathf.Sin(k * 0.33f + phase * 2f);
                    float y = k * FH;
                    var c = t + new Vector3(sx, y, sz);
                    B.Box(g, c + new Vector3(0, 0.2f, 0), new Vector3(W, 0.4f, D), slab, false, null, "RezSlab", k % 3 == 0);
                    B.Box(g, c + new Vector3(0, 0.4f + (FH - 0.4f) / 2, 0), new Vector3(W - 2.4f, FH - 0.4f, D - 2.4f), glass, false, null, "RezGlass", false);
                    B.Box(g, c + new Vector3(-W / 2 + 0.05f, 0.95f, 0), new Vector3(0.06f, 1.0f, D - 0.2f), rail, false, null, "RezBalconyRail", false);
                    B.Box(g, c + new Vector3(0, 0.95f, D / 2 - 0.05f), new Vector3(W - 0.2f, 1.0f, 0.06f), rail, false, null, "RezBalconyRail", false);
                    B.Box(g, c + new Vector3(0, 0.95f, -D / 2 + 0.05f), new Vector3(W - 0.2f, 1.0f, 0.06f), rail, false, null, "RezBalconyRail", false);
                    if (k % 2 == 1)   // yola bakan cephede beyaz dikey lameller (gunes kirici)
                        for (float lz = -D / 2 + 1.5f; lz < D / 2 - 1f; lz += 1.1f)
                            B.Box(g, c + new Vector3(-W / 2 + 1.4f, FH - 0.55f, lz), new Vector3(0.25f, 0.7f, 0.12f), slab, false, null, "RezFin", false);
                }
                B.Box(g, t + new Vector3(0, floors * FH + 0.3f, 0), new Vector3(W - 2f, 0.6f, D - 2f), slab, false, null, "RezRoof");
                B.Box(g, t + new Vector3(2f, floors * FH + 2.2f, 0), new Vector3(8f, 3.4f, 8f), core, false, null, "RezRoofCabin");
            }
        }
    }
}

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
            var slab = B.Lit(new Color(0.42f, 0.44f, 0.43f), 0.3f);
            var glass = B.Lit(new Color(0.2f, 0.28f, 0.34f), 0.92f, 0.4f);
            var rail = B.Lit(new Color(0.55f, 0.68f, 0.72f), 0.9f, 0.2f);
            var core = B.Lit(new Color(0.32f, 0.33f, 0.34f), 0.3f);
            var podWall = B.Lit(new Color(0.78f, 0.78f, 0.76f), 0.3f);

            // yolun yonune hizali kap: yerel +z yol boyunca, yerel +x yoldan uzaga (doguya)
            float zc = ZN - 55f;
            var a = new Vector2(edgeX(zc - 10f), zc - 10f); var b = new Vector2(edgeX(zc + 10f), zc + 10f);
            var dir = (b - a).normalized;
            var g = new GameObject("IstanbulRezidans").transform;
            g.SetParent(stat, false);
            g.SetPositionAndRotation(new Vector3(edgeX(zc) + 6f, 0f, zc), Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)));

            // podyum (carsi): 2 kat, yola bakan cam vitrin, ustunde teras korkulugu
            const float PL = 92f, PD = 30f, PH = 8f;
            B.Box(g, new Vector3(PD / 2 + 6f, PH / 2, 0), new Vector3(PD, PH, PL), podWall, true, null, "RezPodium");
            B.Box(g, new Vector3(6f - 0.05f, PH / 2 - 0.4f, 0), new Vector3(0.1f, PH - 1.6f, PL - 4f), glass, false, null, "RezShopGlass", false);
            B.Box(g, new Vector3(6f - 0.06f, PH / 2 - 0.4f, 0), new Vector3(0.12f, 0.15f, PL - 4f), slab, false, null, "RezShopMullion", false);
            B.Box(g, new Vector3(3.5f, PH + 0.1f, 0), new Vector3(6f, 0.3f, PL + 6f), slab, false, null, "RezCanopy", false);   // sacak
            for (float z = -PL / 2 + 4f; z <= PL / 2 - 4f; z += 8f)   // egik kolonlar (V)
                foreach (float t in new[] { -14f, 14f })
                    B.Box(g, new Vector3(1.2f, PH / 2, z), new Vector3(0.45f, PH + 0.6f, 0.45f), slab, true, Quaternion.Euler(t, 0, 0), "RezColumn", false);
            B.Box(g, new Vector3(PD / 2 + 6f, PH + 0.6f, 0), new Vector3(PD, 1.0f, PL), rail, false, null, "RezTerraceRail", false);

            // iki kule: kat plakalari kademeli kayar
            foreach (var (tz, floors, phase) in new[] { (-24f, 22, 0f), (24f, 25, 1.7f) })
            {
                var t = new Vector3(PD / 2 + 4f, PH, tz);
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
                }
                B.Box(g, t + new Vector3(0, floors * FH + 0.3f, 0), new Vector3(W - 2f, 0.6f, D - 2f), slab, false, null, "RezRoof");
                B.Box(g, t + new Vector3(2f, floors * FH + 2.2f, 0), new Vector3(8f, 3.4f, 8f), core, false, null, "RezRoofCabin");
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        // Veliefendi Hipodromu (uydu): Fikret Yuzatli Cd.'nin guneyinde ahirlar, onlarin guneyinde uzun eksenli oval pist.
        // Oyun ekseninde: pistin uzun ekseni x boyunca (Fikret'ten uzaklasan yon), tribunler cadde (Ekrem Kurt Blv.) tarafinda.
        static readonly Vector2 HipO = new Vector2(XC1 + 640f, AV3 + 195f);   // pistin merkezi
        const float HipLs = 230f, HipR = 140f;                                  // duz kismin yarisi, dis pist kenarinin yaricapi

        /// <summary>Pist cevresi boyunca nokta listesi (merkez HipO, yaricap r): iki yarim daire, duzler aradaki uzun kenarlar.</summary>
        static List<Vector2> HipStad(float r, int n = 24)
        {
            var p = new List<Vector2>(2 * n + 2);
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(-90f, 90f, i / (float)n) * Mathf.Deg2Rad; p.Add(HipO + new Vector2(HipLs + r * Mathf.Cos(a), r * Mathf.Sin(a))); }
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(90f, 270f, i / (float)n) * Mathf.Deg2Rad; p.Add(HipO + new Vector2(-HipLs + r * Mathf.Cos(a), r * Mathf.Sin(a))); }
            return p;
        }

        /// <summary>
        /// Veliefendi Hipodromu: dis cim pist, kum pist, sentetik pist (beyaz korkuluklarla ayrilmis), ici cimli; ortada uzun
        /// damla bicimli gol; cevresinde koyu yesil cit kusagi; cadde tarafinda ana tribun (basamakli oturma yerleri, kantilever
        /// cati, arkada camli bina) ve kucuk tribun; bitis diregi, skor tabelasi, cim pistte start makinesi; Fikret Yuzatli ile
        /// pist arasinda sira sira kirmizi catili ahirlar ve kum padok. Rastgele sayi kullanmaz.
        /// </summary>
        void BuildHippodrome()
        {
            var g = new GameObject("Hippodrome").transform;
            g.SetParent(stat, false);
            var turf = B.Lit(Color.white, 0.05f, 0, Tex.Noise("turf", new Color(0.26f, 0.52f, 0.2f), 0.15f, 128, 21));
            var sand = B.Lit(Color.white, 0.05f, 0, Tex.Noise("tracksand", new Color(0.78f, 0.68f, 0.5f), 0.2f, 128, 22));
            var synth = B.Lit(Color.white, 0.1f, 0, Tex.Noise("synth", new Color(0.5f, 0.38f, 0.3f), 0.12f, 128, 23));
            var infield = B.Lit(Color.white, 0.05f, 0, Tex.Noise("infield", new Color(0.4f, 0.5f, 0.28f), 0.25f, 128, 24));
            var hedge = B.Lit(Color.white, 0.05f, 0, Tex.Noise("hedge", new Color(0.12f, 0.28f, 0.12f), 0.25f, 64, 7));
            var rail = B.Lit(new Color(0.96f, 0.96f, 0.95f), 0.5f);
            var dirt = B.Lit(Color.white, 0.05f, 0, Tex.Noise("dirt", new Color(0.55f, 0.48f, 0.36f), 0.25f, 128, 11));
            var concrete = B.Lit(new Color(0.7f, 0.7f, 0.68f), 0.15f);
            var glass = B.Lit(new Color(0.22f, 0.35f, 0.45f), 0.9f, 0.3f);
            var steel = B.Lit(new Color(0.85f, 0.86f, 0.88f), 0.5f, 0.5f);
            var dark = B.Lit(new Color(0.1f, 0.1f, 0.12f), 0.4f);

            void Ring(string name, float r1, float r2, float y, Material m, bool col, System.Func<Vector2, bool> skip = null)
            {
                var a = HipStad(r1); var b = HipStad(r2);
                for (int i = 0; i + 1 < a.Count; i++)
                {
                    if (skip != null && skip((a[i] + a[i + 1] + b[i] + b[i + 1]) / 4)) continue;
                    B.Prism(g, name, new List<Vector2> { a[i], a[i + 1], b[i + 1], b[i] }, -0.3f, y, m, m, 0.1f, col);
                }
                // son nokta ile ilk nokta arasi (sol yarim dairenin sonu -> sag yarim dairenin basi: alt duz)
                int l = a.Count - 1;
                if (skip == null || !skip((a[l] + a[0] + b[l] + b[0]) / 4))
                    B.Prism(g, name, new List<Vector2> { a[l], a[0], b[0], b[l] }, -0.3f, y, m, m, 0.1f, col);
            }
            void Rail(float r, float h)
            {
                var p = HipStad(r);
                p.Add(p[0]);
                for (int i = 0; i + 1 < p.Count; i++)
                {
                    Vector2 m = (p[i] + p[i + 1]) / 2, d = p[i + 1] - p[i];
                    float len = d.magnitude;
                    var rot = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
                    B.Box(g, new Vector3(m.x, h, m.y), new Vector3(0.1f, 0.1f, len + 0.05f), rail, false, rot, "HipRail", false);
                    int posts = Mathf.Max(1, Mathf.RoundToInt(len / 10f));
                    for (int k = 0; k < posts; k++)
                    {
                        var q = Vector2.Lerp(p[i], p[i + 1], k / (float)posts);
                        B.Box(g, new Vector3(q.x, h / 2, q.y), new Vector3(0.08f, h, 0.08f), rail, false, null, "HipRailPost", false);
                    }
                }
            }

            // ---- pistler
            B.Prism(g, "HipInfield", HipStad(90f), -0.3f, 0.05f, infield, infield, 0.05f, false);
            Ring("HipSynthetic", 100f, 90f, 0.06f, synth, false);
            Ring("HipDirt", 118f, 100f, 0.06f, sand, false);
            Ring("HipTurf", HipR, 118f, 0.06f, turf, false);
            Ring("HipApron", HipR + 6f, HipR, 0.05f, dirt, false);
            Rail(HipR + 0.3f, 1.1f); Rail(117.8f, 1.0f); Rail(99.8f, 1.0f); Rail(89.8f, 0.9f);
            // koyu yesil cit kusagi (tribun onunde ve ahirlara giden yolda bosluk)
            float zTrib = HipO.y - HipR - 12f;
            Ring("HipHedge", HipR + 11f, HipR + 6f, 3.2f, hedge, true,
                 m => (m.y < HipO.y - 100f && Mathf.Abs(m.x - HipO.x) < HipLs) || (m.x < HipO.x - HipLs - 100f && Mathf.Abs(m.y - HipO.y) < 14f));

            // ---- ic saha: uzun damla bicimli gol, kum lekeleri
            {
                var pond = new List<Vector2>();
                for (int i = 0; i < 40; i++)
                {
                    float t = i / 40f * Mathf.PI * 2f, w = 16f * (0.55f + 0.45f * (1f + Mathf.Cos(t)) / 2f);   // bir ucu genis, bir ucu sivri
                    pond.Add(HipO + new Vector2(-20f + 125f * Mathf.Cos(t), 10f + w * Mathf.Sin(t)));
                }
                B.Prism(g, "HipPondRim", Grow(pond, 2.5f), -0.3f, 0.07f, concrete, concrete, 0.1f, false);
                B.Prism(g, "HipPond", pond, -0.3f, 0.09f, mWater, mWater, 0.1f, false);
                foreach (var (c, r) in new[] { (HipO + new Vector2(150f, -40f), 22f), (HipO + new Vector2(-150f, 45f), 28f), (HipO + new Vector2(60f, 55f), 15f) })
                {
                    var blob = new List<Vector2>();
                    for (int i = 0; i < 16; i++) { float t = i / 16f * Mathf.PI * 2f; blob.Add(c + new Vector2(r * 1.6f * Mathf.Cos(t), r * Mathf.Sin(t))); }
                    B.Prism(g, "HipSandPatch", blob, -0.3f, 0.065f, dirt, dirt, 0.1f, false);
                }
            }

            // ---- ana tribun (cadde tarafinda, piste bakar: +z)
            {
                var t = new GameObject("MainGrandstand").transform;
                t.SetParent(g, false);
                t.position = new Vector3(HipO.x - 60f, 0f, zTrib);
                const float TL = 180f;
                var seatRed = B.Lit(new Color(0.75f, 0.12f, 0.12f), 0.4f);
                var seatWhite = B.Lit(new Color(0.92f, 0.92f, 0.9f), 0.4f);
                // tribun onu: piste kadar beton alan
                B.Box(t, new Vector3(0, 0.07f, 4.5f), new Vector3(TL + 40f, 0.14f, 9f), concrete, true, null, "GrandApron", false);
                for (int k = 0; k < 12; k++)   // basamaklar (arkaya dogru yukselir)
                {
                    float h = 0.8f + 0.5f * k;
                    B.Box(t, new Vector3(0, h / 2, -0.5f - 0.9f * k), new Vector3(TL, h, 0.9f), concrete, true, null, "GrandStep", false);
                    B.Box(t, new Vector3(0, h + 0.2f, -0.75f - 0.9f * k), new Vector3(TL - 2f, 0.4f, 0.35f), k % 4 == 3 ? seatWhite : seatRed, false, null, "GrandSeats", false);
                }
                // arkada camli bina (salonlar)
                B.Box(t, new Vector3(0, 8f, -16f), new Vector3(TL, 16f, 8f), concrete, true, null, "GrandBuilding");
                B.Box(t, new Vector3(0, 11f, -11.9f), new Vector3(TL - 4f, 4.5f, 0.1f), glass, false, null, "GrandGlass", false);
                B.Box(t, new Vector3(0, 8f, -20.05f), new Vector3(TL - 4f, 3f, 0.1f), glass, false, null, "GrandGlassBack", false);
                // kantilever cati: arkadan piste dogru uzanir, hafif egik; arkada kolonlar
                B.Box(t, new Vector3(0, 17.2f, -4f), new Vector3(TL + 4f, 0.5f, 22f), steel, false, Quaternion.Euler(-6f, 0, 0), "GrandRoof");
                for (float x = -TL / 2; x <= TL / 2 + 0.1f; x += 15f)
                    B.Box(t, new Vector3(x, 8.5f, -12f), new Vector3(0.6f, 17f, 0.6f), steel, false, null, "GrandColumn", false);
                B.Sign(t, "VELİEFENDİ HİPODROMU", new Vector3(0, 15.2f, -20.15f), Vector3.back, 40f, 3.2f, new Color(0, 0, 0, 0), new Color(0.1f, 0.25f, 0.5f), true, 200);
                B.Sign(t, "VELİEFENDİ", new Vector3(0, 18.3f, 7.1f), Vector3.forward, 30f, 2f, new Color(0.1f, 0.25f, 0.5f), Color.white, true, 150);
                // kucuk tribun
                var t2 = new Vector3(150f, 0, 0);
                for (int k = 0; k < 7; k++)
                {
                    float h = 0.8f + 0.5f * k;
                    B.Box(t, t2 + new Vector3(0, h / 2, -0.5f - 0.9f * k), new Vector3(50f, h, 0.9f), concrete, true, null, "SmallStep", false);
                    B.Box(t, t2 + new Vector3(0, h + 0.2f, -0.75f - 0.9f * k), new Vector3(48f, 0.4f, 0.35f), seatWhite, false, null, "SmallSeats", false);
                }
                B.Box(t, t2 + new Vector3(0, 9f, -3f), new Vector3(52f, 0.4f, 10f), steel, false, Quaternion.Euler(-5f, 0, 0), "SmallRoof");
                foreach (float x in new[] { -24f, 0f, 24f })
                    B.Box(t, t2 + new Vector3(x, 4.5f, -7.5f), new Vector3(0.4f, 9f, 0.4f), steel, false, null, "SmallColumn", false);
            }

            // ---- bitis diregi (tribunun onunde) ve skor tabelasi (ic sahada, tribune bakar)
            {
                var fp = new Vector3(HipO.x - 40f, 0, HipO.y - HipR + 0.8f);
                B.Cyl(g, fp + Vector3.up * 2.5f, 0.12f, 5f, rail, true, null, "FinishPost");
                B.Cyl(g, fp + Vector3.up * 5.1f, 0.5f, 0.05f, B.Lit(new Color(0.85f, 0.1f, 0.1f), 0.4f), false, Quaternion.Euler(90, 0, 0), "FinishDisc", false);
                var sb = new Vector3(HipO.x - 40f, 0, HipO.y - 70f);
                foreach (float sx in new[] { -12f, 12f })
                    B.Box(g, sb + new Vector3(sx, 3f, 0), new Vector3(0.8f, 6f, 0.8f), steel, true, null, "ToteLeg");
                B.Box(g, sb + new Vector3(0, 9f, 0), new Vector3(30f, 7f, 1.2f), dark, true, null, "ToteBoard");
                B.Sign(g, "1. KOŞU   2000 m ÇİM\n1  KARAYEL      2  ŞAHİNBEY\n3  BOZKURT      4  RÜZGAR", sb + new Vector3(0, 9f, -0.65f), Vector3.back, 28f, 6f, new Color(0, 0, 0, 0), new Color(1f, 0.82f, 0.2f), true, 120);
            }

            // ---- start makinesi (cim pistin karsi duzunde)
            {
                var sg = new Vector3(HipO.x + 90f, 0, HipO.y + 129f);
                var green = B.Lit(new Color(0.15f, 0.45f, 0.25f), 0.4f);
                B.Box(g, sg + new Vector3(0, 3.2f, 0), new Vector3(4f, 0.4f, 23f), green, false, null, "GateBeam");
                for (int k = 0; k <= 10; k++)
                    B.Box(g, sg + new Vector3(0, 1.6f, -11f + 2.2f * k), new Vector3(3.6f, 2.8f, 0.12f), green, false, null, "GatePartition");
                foreach (float sz in new[] { -11.5f, 11.5f })
                {
                    B.Box(g, sg + new Vector3(0, 1.6f, sz), new Vector3(3.8f, 3.2f, 0.4f), green, true, null, "GateEnd");
                    B.Box(g, sg + new Vector3(0, 0.5f, sz), new Vector3(1.5f, 1f, 0.5f), dark, false, null, "GateWheel", false);
                }
            }

            // ---- ahirlar: Fikret Yuzatli ile pist arasinda, iki sira uzun kirmizi catili bina; arada kum padok
            {
                var wall = B.Lit(new Color(0.9f, 0.87f, 0.8f), 0.2f);
                var roof = B.Lit(new Color(0.68f, 0.26f, 0.16f), 0.25f);
                var door = B.Lit(new Color(0.18f, 0.35f, 0.22f), 0.3f);
                var fence = B.Lit(new Color(0.95f, 0.95f, 0.93f), 0.4f);
                float x0 = XC1 + 92f, x1 = HipO.x - HipLs - HipR - 14f;
                B.Prism(g, "StableGround", B.Rect(x0 - 2f, AV3 + 18f, x1 + 2f, AV3 + 338f), -0.3f, 0.055f, dirt, dirt, 0.1f, false);
                float colW = (x1 - x0 - 14f) / 2f;
                for (int c = 0; c < 2; c++)
                    for (int r = 0; r < 12; r++)
                    {
                        float cx = x0 + colW / 2 + c * (colW + 14f), cz = AV3 + 32f + 25.5f * r;
                        if (c == 0 && (r == 5 || r == 6))   // padok: beyaz citle cevrili kum alan
                        {
                            if (r == 6) continue;
                            var pc = new Vector3(cx, 0, cz + 12.75f);
                            float pw = colW - 4f, pd = 36f;
                            foreach (float y in new[] { 0.6f, 1.2f })
                            {
                                B.Box(g, pc + new Vector3(0, y, pd / 2), new Vector3(pw, 0.12f, 0.12f), fence, false, null, "PaddockRail", false);
                                B.Box(g, pc + new Vector3(0, y, -pd / 2), new Vector3(pw, 0.12f, 0.12f), fence, false, null, "PaddockRail", false);
                                B.Box(g, pc + new Vector3(pw / 2, y, 0), new Vector3(0.12f, 0.12f, pd), fence, false, null, "PaddockRail", false);
                                B.Box(g, pc + new Vector3(-pw / 2, y, 0), new Vector3(0.12f, 0.12f, pd), fence, false, null, "PaddockRail", false);
                            }
                            B.Prism(g, "Paddock", B.Rect(pc.x - pw / 2, pc.z - pd / 2, pc.x + pw / 2, pc.z + pd / 2), -0.3f, 0.07f, sand, sand, 0.1f, false);
                            continue;
                        }
                        var s = new GameObject("Stable").transform;
                        s.SetParent(g, false);
                        s.position = new Vector3(cx, 0, cz);
                        const float SW = 12f, WH = 3.6f;
                        B.Box(s, new Vector3(0, WH / 2, 0), new Vector3(colW, WH, SW), wall, true, null, "StableWall");
                        foreach (float sd in new[] { -1f, 1f })   // besik cati (uzun ekseni x)
                            B.Box(s, new Vector3(0, WH + 1.25f, sd * SW * 0.25f), new Vector3(colW + 0.8f, 0.22f, SW * 0.58f), roof, false, Quaternion.Euler(sd * 22f, 0, 0), "StableRoof");
                        int doors = Mathf.FloorToInt(colW / 3.6f);
                        for (int k = 0; k < doors; k++)
                            foreach (float sd in new[] { -1f, 1f })
                                B.Box(s, new Vector3(-colW / 2 + 1.8f + 3.6f * k, 1.2f, sd * (SW / 2 + 0.01f)), new Vector3(1.4f, 2.2f, 0.05f), door, false, null, "StableDoor", false);
                    }
                // ahirlardan piste giden kum yol
                B.Prism(g, "HorsePath", B.Rect(x1 - 2f, HipO.y - 6f, HipO.x - HipLs - HipR + 1f, HipO.y + 6f), -0.3f, 0.065f, sand, sand, 0.1f, false);

                // binilebilir atlar (Horse.cs): padokta uc, tribunun onunde cim pistte uc, ahir yolunda bir (dinamik: statik birlestirmeye girmez)
                float pz = AV3 + 32f + 25.5f * 5f + 12.75f, px = x0 + colW / 2f;
                var spots = new[]
                {
                    (new Vector3(px - 15f, 0.07f, pz - 6f), 30f), (new Vector3(px + 4f, 0.07f, pz + 8f), 200f), (new Vector3(px + 20f, 0.07f, pz - 4f), 110f),
                    (new Vector3(HipO.x - 80f, 0.06f, HipO.y - HipR + 8f), 90f), (new Vector3(HipO.x - 70f, 0.06f, HipO.y - HipR + 12f), 90f),
                    (new Vector3(HipO.x - 92f, 0.06f, HipO.y - HipR + 15f), 90f), (new Vector3(x1 + 8f, 0.065f, HipO.y + 2f), 90f),
                };
                foreach (var (hp, hy) in spots) Horse.Spawn(dyn, hp, hy);
            }
            HippodromeGate();
        }

        /// <summary>
        /// Hipodromun Fikret Yuzatli Cd. girisi (Street View, Fikret Yuzatli Cd. 182): yol kenarinda otopark ve park etmis arabalar,
        /// yol boyunca krem renkli duvar, girişte duz sacakli nizamiye kulubesi ("T.J.K. VELIEFENDI HIPODROMU"), kirmizi-beyaz
        /// bariyerler, karsida ikinci kulube, uzun gonderde Turk bayragi, arkada kirmizi kiremit catili iki katli idare binasi.
        /// </summary>
        void HippodromeGate()
        {
            float zg = AV3 + 210f;
            var a = CrossPt(zg - 10f, -14.4f); var b = CrossPt(zg + 10f, -14.4f);
            var dir = (b - a).normalized;
            var g = new GameObject("HippodromeGate").transform;
            g.SetParent(stat, false);
            var o = CrossPt(zg, -14.4f);
            var rot = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));   // yerel +z yol boyunca, yerel +x yoldan uzaga
            g.SetPositionAndRotation(new Vector3(o.x, 0, o.y), rot);
            var cream = B.Lit(new Color(0.9f, 0.88f, 0.8f), 0.2f);
            var cap = B.Lit(new Color(0.6f, 0.6f, 0.58f), 0.2f);
            var roofRed = B.Lit(new Color(0.68f, 0.28f, 0.18f), 0.25f);
            var glass = B.Lit(new Color(0.2f, 0.3f, 0.38f), 0.9f, 0.3f);
            var darkM = B.Lit(new Color(0.15f, 0.15f, 0.17f), 0.4f);
            var red = B.Lit(new Color(0.85f, 0.08f, 0.1f), 0.4f);
            var white = B.Lit(new Color(0.96f, 0.96f, 0.95f), 0.4f);
            var pole = B.Lit(new Color(0.75f, 0.76f, 0.78f), 0.6f, 0.6f);
            var dirtG = B.Lit(new Color(0.62f, 0.55f, 0.43f), 0.05f);
            var tileRoof = B.Lit(new Color(0.66f, 0.33f, 0.22f), 0.2f);
            var wallB = B.Lit(new Color(0.86f, 0.8f, 0.7f), 0.15f);
            var trunkM = B.Lit(new Color(0.33f, 0.24f, 0.16f), 0.1f);
            var leafM = B.Lit(new Color(0.24f, 0.42f, 0.17f), 0.05f);
            void LTree(Vector3 p, float s)
            {
                B.Cyl(g, p + Vector3.up * 1.5f * s, 0.18f * s, 3f * s, trunkM, true, null, "GateTreeTrunk");
                B.Sphere(g, p + Vector3.up * 3.9f * s, new Vector3(4.2f, 3.4f, 4.2f) * s, leafM, false, "GateTreeLeaves");
                B.Sphere(g, p + new Vector3(0.8f, 4.9f, -0.5f) * s, new Vector3(2.8f, 2.4f, 2.8f) * s, leafM, false, "GateTreeLeaves");
            }
            // kirma catili kiremit bina (yerel eksenlerde): govde + iki egik yuz + iki uc ucgen yuz (yaklasik kirma)
            void TiledBlock(Vector3 c, float lx, float lz, float h, bool longX)
            {
                B.Box(g, c + Vector3.up * h / 2, new Vector3(lx, h, lz), wallB, true, null, "CompoundBlock");
                float span = longX ? lz : lx, len = longX ? lx : lz, rh = span * 0.32f;
                float ang = Mathf.Atan2(rh, span / 2) * Mathf.Rad2Deg, slope = Mathf.Sqrt(rh * rh + span * span / 4f);
                foreach (float sd in new[] { -1f, 1f })
                {
                    if (longX) B.Box(g, c + new Vector3(0, h + rh / 2, sd * span / 4), new Vector3(len - span * 0.5f, 0.2f, slope + 0.5f), tileRoof, false, Quaternion.Euler(sd * ang, 0, 0), "CompoundRoof", false);
                    else B.Box(g, c + new Vector3(sd * span / 4, h + rh / 2, 0), new Vector3(slope + 0.5f, 0.2f, len - span * 0.5f), tileRoof, false, Quaternion.Euler(0, 0, -sd * ang), "CompoundRoof", false);
                    // uclardaki kirma yuzler
                    float ea = Mathf.Atan2(rh, span / 2) * Mathf.Rad2Deg;
                    if (longX) B.Box(g, c + new Vector3(sd * (len / 2 - span / 4), h + rh / 2, 0), new Vector3(slope + 0.3f, 0.2f, span * 0.7f), tileRoof, false, Quaternion.Euler(0, 0, -sd * ea), "CompoundRoofEnd", false);
                    else B.Box(g, c + new Vector3(0, h + rh / 2, sd * (len / 2 - span / 4)), new Vector3(span * 0.7f, 0.2f, slope + 0.3f), tileRoof, false, Quaternion.Euler(sd * ea, 0, 0), "CompoundRoofEnd", false);
                }
            }

            // otopark: kaldirimdan duvara kadar asfalt, beyaz park cizgileri
            // uydu goruntusu: otopark sadece girisin onunde (~100 m); disinda kaldirim + agacli toprak serit
            // Street View: otopark duvar boyunca uzun (~190 m) ama sig: kaldirimdan duvara ~10 m, arabalar burnu duvara tek sira.
            // Asagidaki duvar ve arkasi once x=21'den kurulur, sonra hepsi GateShift kadar yola yaklastirilir.
            // otopark yalniz giris ve idare binasinin onunde; ahir bloklarinin onunde toprak serit + agac
            B.Box(g, new Vector3(5.4f, 0.03f, -23f), new Vector3(10.2f, 0.06f, 74f), mAsphalt, true, null, "GateParking", false);
            B.Box(g, new Vector3(5.4f, 0.05f, 72f), new Vector3(10.2f, 0.1f, 116f), dirtG, true, null, "GateVerge", false);
            for (float z = 22f; z < 128f; z += 11f)
                if (H(z * 0.9f) < 0.7f) LTree(new Vector3(4f + 3f * H(z), 0.1f, z), 0.9f + 0.3f * H(z * 1.9f));
            for (float z = -58f; z < 14f; z += 2.7f)
            {
                if (Mathf.Abs(z) < 7f) continue;   // girisin onu bos
                B.Box(g, new Vector3(6.6f, 0.065f, z), new Vector3(5.2f, 0.01f, 0.12f), mWhite, false, null, "ParkLine", false);
            }
            // duvar (girişte bosluk)
            foreach (var (z0, z1) in new[] { (-60f, -5f), (5f, 130f) })
            {
                B.Box(g, new Vector3(21f, 1.1f, (z0 + z1) / 2), new Vector3(0.35f, 2.2f, z1 - z0), cream, true, null, "GateWall");
                B.Box(g, new Vector3(21f, 2.25f, (z0 + z1) / 2), new Vector3(0.45f, 0.1f, z1 - z0), cap, false, null, "GateWallCap", false);
            }
            // nizamiye kulubesi (solda) + uzun duz sacak, sacak alninda tabela
            B.Box(g, new Vector3(25f, 1.5f, -9.5f), new Vector3(6f, 3f, 7f), cream, true, null, "GateHouse");
            B.Box(g, new Vector3(21.98f, 1.5f, -9.5f), new Vector3(0.05f, 1.8f, 5.6f), glass, false, null, "GateHouseGlass", false);
            B.Box(g, new Vector3(23.5f, 3.35f, -8.5f), new Vector3(9.5f, 0.45f, 10f), white, false, null, "GateCanopy");
            B.Box(g, new Vector3(18.8f, 3.35f, -8.5f), new Vector3(0.1f, 0.6f, 10f), darkM, false, null, "GateFascia", false);
            B.Sign(g, "T.J.K. VELİEFENDİ HİPODROMU", new Vector3(18.72f, 3.35f, -8.5f), Vector3.left, 9.5f, 0.55f, new Color(0, 0, 0, 0), new Color(0.95f, 0.85f, 0.35f), true, 60);
            foreach (float z in new[] { -13f, -4f })
                B.Box(g, new Vector3(19.3f, 1.6f, z), new Vector3(0.2f, 3.2f, 0.2f), pole, false, null, "GateCanopyPost", false);
            // karsidaki kulube (sagda)
            B.Box(g, new Vector3(24.5f, 1.3f, 9.5f), new Vector3(5f, 2.6f, 5.5f), cream, true, null, "GateBooth");
            B.Box(g, new Vector3(23.5f, 3.0f, 9.5f), new Vector3(8f, 0.3f, 8f), white, false, null, "GateBoothCanopy");
            // kirmizi-beyaz bariyer kollari
            foreach (var (zc, len) in new[] { (-2.4f, 4.6f), (2.4f, 4.6f) })
            {
                B.Box(g, new Vector3(21.6f, 0.5f, zc - Mathf.Sign(zc) * len / 2), new Vector3(0.3f, 1f, 0.3f), cap, true, null, "BarrierPost");
                for (int k = 0; k < 6; k++)
                    B.Box(g, new Vector3(21.6f, 1.0f, zc - Mathf.Sign(zc) * len / 2 + Mathf.Sign(zc) * (0.4f + 0.75f * k)), new Vector3(0.08f, 0.08f, 0.75f), k % 2 == 0 ? red : white, false, null, "BarrierArm", false);
            }
            // gonder ve Turk bayragi (kirmizi zemin, beyaz ay-yildiz)
            {
                var fp = new Vector3(30f, 0, 6f);
                B.Cyl(g, fp + Vector3.up * 8f, 0.1f, 16f, pole, true, null, "FlagPole");
                var f = fp + new Vector3(0, 14.6f, 1.6f);
                B.Box(g, f, new Vector3(0.04f, 2f, 3f), red, false, null, "Flag", false);
                foreach (float sx in new[] { -0.03f, 0.03f })
                {
                    B.Cyl(g, f + new Vector3(sx, 0, -0.55f), 0.5f, 0.01f, white, false, Quaternion.Euler(0, 0, 90f), "FlagMoon", false);
                    B.Cyl(g, f + new Vector3(sx * 1.4f, 0, -0.42f), 0.4f, 0.01f, red, false, Quaternion.Euler(0, 0, 90f), "FlagMoonCut", false);
                    for (int k = 0; k < 5; k++)
                        B.Box(g, f + new Vector3(sx * 1.6f, 0, 0.15f), new Vector3(0.01f, 0.3f, 0.07f), white, false, Quaternion.Euler(k * 36f, 0, 0), "FlagStar", false);
                }
            }
            // arkada iki katli idare binasi, kirmizi kiremit kirma cati
            {
                var bc = new Vector3(36f, 0, -26f);
                B.Box(g, bc + Vector3.up * 3.6f, new Vector3(13f, 7.2f, 32f), cream, true, null, "AdminBuilding");
                foreach (float sd in new[] { -1f, 1f })
                    B.Box(g, bc + new Vector3(sd * 3.3f, 8.5f, 0), new Vector3(7.6f, 0.25f, 33f), roofRed, false, Quaternion.Euler(0, 0, -sd * 22f), "AdminRoof");
                for (int fl = 0; fl < 2; fl++)
                    for (float z = -13f; z <= 13.1f; z += 3.25f)
                        B.Box(g, bc + new Vector3(-6.52f, 1.9f + 3.3f * fl, z), new Vector3(0.05f, 1.4f, 1.6f), glass, false, null, "AdminWindow", false);
            }
            // sokak lambalari (kaldirim kenarinda, kolu yola uzanir)
            for (float z = -50f; z < 125f; z += 30f)
            {
                var lp = new Vector3(-3.6f, 0.15f, z);
                B.Cyl(g, lp + Vector3.up * 4.5f, 0.09f, 9f, pole, true, null, "LampPole");
                B.Box(g, lp + new Vector3(-1.2f, 8.9f, 0), new Vector3(2.4f, 0.12f, 0.12f), pole, false, null, "LampArm", false);
                B.Box(g, lp + new Vector3(-2.3f, 8.8f, 0), new Vector3(0.7f, 0.2f, 0.35f), B.Unlit(new Color(1f, 0.96f, 0.85f)), false, null, "LampHead", false);
            }
            // ---- duvarin arkasi (uydu): bos cimen yerine toprak avlu, yola dik dizilmis kirma catili ahir bloklari,
            // girisin solunda L bicimli idare binasi, avluda ve duvar boyunca agaclar. Bloklar asil ahirlara kadar uzanir.
            const float GateShift = 10f;
            float StableX(float z) => g.InverseTransformPoint(new Vector3(XC1 + 90f, 0, g.TransformPoint(new Vector3(40f, 0, z)).z)).x - 3f + GateShift;
            {
                float xe = Mathf.Max(StableX(-60f), StableX(130f));
                B.Box(g, new Vector3((21.2f + xe) / 2, 0.035f, 35f), new Vector3(xe - 21.2f, 0.07f, 190f), dirtG, false, null, "CompoundGround", false);
            }
            // L kanadi (idare binasinin yol tarafina uzanan kolu)
            TiledBlock(new Vector3(27f, 0, -38f), 10f, 9f, 6.5f, true);
            // ahir bloklari: uzun ekseni yoldan iceri (yerel +x), aralarda 6 m'lik avlu
            for (float z = 18f; z < 128f; z += 15f)
            {
                float xe = StableX(z);
                float x0 = z < 26f ? 34f : 25f, len = Mathf.Min(40f, xe - x0);
                if (len < 10f) continue;
                TiledBlock(new Vector3(x0 + len / 2, 0, z), len, 9f, 4.2f, true);
                if (H(z * 0.31f) < 0.6f) LTree(new Vector3(x0 + len * H(z), 0, z + 7.5f), 0.9f + 0.3f * H(z * 1.7f));
            }
            for (float z = -60f; z < -44f; z += 15f)
            {
                float xe = StableX(z), len = Mathf.Min(34f, xe - 25f);
                if (len >= 10f) TiledBlock(new Vector3(25f + len / 2, 0, z), len, 9f, 4.2f, true);
            }
            // agaclar: duvar boyunca ve kaldirimin kenarinda
            for (float z = -58f; z < 130f; z += 9f)
            {
                if (Mathf.Abs(z) < 14f) continue;
                if (H(z * 0.7f) < 0.55f) LTree(new Vector3(23.5f, 0, z + 2f * H(z)), 0.8f + 0.4f * H(z * 2.1f));
            }
            LTree(new Vector3(34f, 0, 2f), 1.3f); LTree(new Vector3(40f, 0, 12f), 1.1f);

            // duvar ve arkasindaki her sey yola yaklasir (otopark sig kalsin)
            foreach (Transform ch in g)
                if (ch.localPosition.x > 18f) ch.localPosition -= new Vector3(GateShift, 0, 0);

            // park etmis arabalar (burunlari duvara)
            float H(float x) { float v = Mathf.Sin(x * 12.9898f) * 43758.5453f; return v - Mathf.Floor(v); }
            float carYaw = rot.eulerAngles.y + 90f;
            for (float z = -56.6f; z < 12f; z += 2.7f)
            {
                if (Mathf.Abs(z) < 8f || H(z) < 0.25f) continue;
                var wp = g.TransformPoint(new Vector3(8.2f, 0.06f, z + 1.35f));
                Hatchback(dyn, wp, carYaw, new Color(0.93f, 0.94f, 0.95f));
            }
        }

        /// <summary>Kapali cokgeni merkezinden disa dogru `d` metre buyutur (yaklasik).</summary>
        static List<Vector2> Grow(List<Vector2> p, float d)
        {
            Vector2 c = Vector2.zero; foreach (var q in p) c += q; c /= p.Count;
            var r = new List<Vector2>(p.Count);
            foreach (var q in p) r.Add(q + (q - c).normalized * d);
            return r;
        }
    }
}

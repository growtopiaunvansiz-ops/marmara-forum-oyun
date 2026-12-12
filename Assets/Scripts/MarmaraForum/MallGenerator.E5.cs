using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Yuvarlak binanin batisinda, caddenin kenarinda ek bina (fotograftaki gibi): gri cok katli otoparkin uzerinde
    /// yildizli koyu kirmizi iki blok ("marmara forum" logosu ve hipermarket tabelasi), aralarinda koyu cam.
    /// Caddenin uzerinden gecen acik yesil korkuluklu yaya koprusu. Koprunun ustunden doguya bakinca: solda cadde,
    /// uzakta yuvarlak bina, sagda bloklar ve otopark. Kendi rastgele sayisini kullanir (dunyanin geri kalani degismesin).
    /// </summary>
    public partial class MallGenerator
    {
        // ek bina: x (bati -> dogu), z (bina arkasi -> cadde kaldirimi SW0=36)
        const float PkX0 = -182f, PkX1 = -107f, PkZ0 = 2f, PkZ1 = 29f, PkLv = 3.6f;
        const float BridgeX = -150f;

        /// <summary>Rastgele agac bu alana dusmesin (ek bina, kopru merdiveni). Tree() rastgele sayiyi yine ceker.</summary>
        static bool InAnnexClear(Vector3 p) =>
            p.x > PkX0 - 14f && p.x < PkX1 + 2f && p.z > PkZ0 - 4f && p.z < 35f
            || Mathf.Abs(p.x - BridgeX - 7f) < 10f && p.z > 28f && p.z < 92f;

        void BuildAnnex()
        {
            var r = new System.Random(5150);
            float R01() => (float)r.NextDouble();
            BuildBackBlocks();
            BuildParkingDeck();
            BuildFootbridge(BridgeX);
            // binanin arkasinda ve batisinda agaclar (fotograftaki yesillik)
            for (float x = PkX0 - 6f; x < PkX1; x += 8f)
                ETree(new Vector3(x + R01() * 3f, 0, PkZ0 - 5f - R01() * 4f), 0.9f + R01() * 0.5f, R01());
            for (float z = PkZ0; z < PkZ1; z += 8f)
                ETree(new Vector3(PkX0 - 16f - R01() * 3f, 0, z + R01() * 3f), 0.9f + R01() * 0.4f, R01());
            // binanin onunde, kaldirim boyunca cali
            for (float x = PkX0 + 2f; x < PkX1 - 2f; x += 4f)
                if (Mathf.Abs(x - BridgeX - 7f) > 9f)
                    B.Sphere(stat, new Vector3(x + R01(), 0.6f, PkZ1 + 3.5f), new Vector3(2.6f, 1.3f, 1.6f), mHedge, false, "AnnexShrub");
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
            holder.position = p;
            holder.rotation = side > 0 ? Quaternion.identity : Quaternion.Euler(0, 180f, 0);
            Star(Vector3.zero, size, holder);
        }

        // ---- gri beton cok katli otopark: acik katlar, yatay beton bantlar, iceride koyu tavan ve isiklar, catida korkuluk
        void BuildParkingDeck()
        {
            var conc = B.Lit(Color.white, 0.1f, 0, Tex.Noise("concrete", new Color(0.66f, 0.66f, 0.64f), 0.07f, 64, 13));
            var inner = B.Lit(new Color(0.2f, 0.21f, 0.22f), 0.1f);
            var light = B.Unlit(new Color(0.95f, 0.95f, 0.85f));
            float w = PkX1 - PkX0, d = PkZ1 - PkZ0, cx = (PkX0 + PkX1) / 2, cz = (PkZ0 + PkZ1) / 2;
            // koyu ic (disaridan bakinca katlarin icinin karanligi)
            B.Box(stat, new Vector3(cx, PkLv * 1.5f, cz), new Vector3(w - 16f, PkLv * 3f, 6f), inner, true, null, "DeckCore");
            for (int lv = 1; lv <= 3; lv++)
            {
                float y = lv * PkLv;
                B.Box(stat, new Vector3(cx, y - 0.2f, cz), new Vector3(w, 0.4f, d), conc, true, null, "DeckSlab");
                B.Box(stat, new Vector3(cx, y - 0.41f, cz), new Vector3(w - 0.4f, 0.02f, d - 0.4f), inner, false, null, "DeckCeiling", false);
                // dis bant (fotograf: her katta kalin yatay beton serit)
                B.Box(stat, new Vector3(cx, y + 0.55f, PkZ0 + 0.15f), new Vector3(w + 0.3f, 1.1f, 0.3f), conc, true, null, "DeckBand");
                B.Box(stat, new Vector3(cx, y + 0.55f, PkZ1 - 0.15f), new Vector3(w + 0.3f, 1.1f, 0.3f), conc, true, null, "DeckBand");
                foreach (float ex in new[] { PkX0, PkX1 })
                    B.Box(stat, new Vector3(ex, y + 0.55f, cz), new Vector3(0.3f, 1.1f, d), conc, true, null, "DeckBand");
                // tavan isiklari
                for (float x = PkX0 + 4f; x < PkX1 - 2f; x += 8f)
                    for (float z = PkZ0 + 4f; z < PkZ1 - 2f; z += 8f)
                        B.Box(stat, new Vector3(x, y - 0.44f, z), new Vector3(1.2f, 0.05f, 0.25f), light, false, null, "DeckLight", false);
            }
            // zemin kat bandi ve kolonlar
            B.Box(stat, new Vector3(cx, 0.55f, PkZ0 + 0.15f), new Vector3(w + 0.3f, 1.1f, 0.3f), conc, true, null, "DeckBand");
            for (float x = PkX0; x <= PkX1 + 0.01f; x += w / 13f)
                foreach (float z in new[] { PkZ0 + 0.4f, cz, PkZ1 - 0.7f })
                    B.Box(stat, new Vector3(x, PkLv * 1.5f, z), new Vector3(0.6f, PkLv * 3f, 0.6f), conc, true, null, "DeckColumn");
            // catida korkuluk, aydinlatma direkleri ve park cizgileri
            float yt = PkLv * 3f;
            B.Box(stat, new Vector3(cx, yt + 1.0f, PkZ0 + 0.1f), new Vector3(w, 0.06f, 0.06f), mRail, false, null, "DeckRail", false);
            for (float x = PkX0; x < PkX1; x += 2f)
                B.Box(stat, new Vector3(x, yt + 0.5f, PkZ0 + 0.1f), new Vector3(0.05f, 1f, 0.05f), mRail, false, null, "DeckRailPost", false);
            for (float x = PkX0 + 6f; x < PkX1; x += 18f)
            {
                B.Cyl(stat, new Vector3(x, yt + 3f, PkZ0 + 2.5f), 0.1f, 6f, mDark, true, null, "DeckLamp");
                B.Box(stat, new Vector3(x, yt + 6f, PkZ0 + 2.5f), new Vector3(0.6f, 0.15f, 0.3f), light, false, null, "DeckLampHead", false);
                DayNight.Lamps.Add(new Vector3(x, yt + 5.6f, PkZ0 + 2.5f));
            }
            for (float x = PkX0 + 2f; x < PkX1 - 1f; x += 2.6f)
                foreach (float z in new[] { PkZ0 + 4f, PkZ1 - 4f })
                    B.Box(stat, new Vector3(x, yt + 0.01f, z), new Vector3(0.12f, 0.01f, 5f), mLine, false, null, "DeckBayLine", false);
            // bati ucunda araba rampasi (zeminden 1. kata)
            var ramp = Quaternion.Euler(-Mathf.Atan2(PkLv, 18f) * Mathf.Rad2Deg, -90f, 0);
            B.Box(stat, new Vector3(PkX0 - 9f, PkLv / 2f - 0.15f, PkZ0 + 4f), new Vector3(6f, 0.3f, Mathf.Sqrt(18f * 18f + PkLv * PkLv)), conc, true, ramp, "DeckRamp");
        }

        // ---- caddenin uzerinden yaya koprusu: acik yesil korkuluklu, beton ayakli; iki ucunda yol boyunca inen merdiven
        void BuildFootbridge(float x)
        {
            var teal = B.Lit(new Color(0.55f, 0.72f, 0.72f), 0.4f, 0.5f);
            var conc = B.Lit(new Color(0.75f, 0.75f, 0.73f), 0.15f);
            const float dy = 6.4f;
            float z0 = SW0 - 3f, z1 = AV3 + 6f, zc = (z0 + z1) / 2, len = z1 - z0;
            B.Box(stat, new Vector3(x, dy - 0.35f, zc), new Vector3(3.2f, 0.7f, len), conc, true, null, "BridgeDeck");
            B.Box(stat, new Vector3(x, dy + 0.02f, zc), new Vector3(2.8f, 0.04f, len), mPaving, false, null, "BridgeWalk", false);
            foreach (float s in new[] { -1f, 1f })
            {
                float rx = x + s * 1.5f;
                B.Box(stat, new Vector3(rx, dy + 1.15f, zc), new Vector3(0.1f, 0.1f, len), teal, true, null, "BridgeRail");
                B.Box(stat, new Vector3(rx, dy + 0.6f, zc), new Vector3(0.06f, 0.06f, len), teal, false, null, "BridgeRail", false);
                for (float z = z0; z <= z1; z += 1.2f)
                    B.Box(stat, new Vector3(rx, dy + 0.6f, z), new Vector3(0.05f, 1.15f, 0.05f), teal, false, null, "BridgeBaluster", false);
                // kafes kirisi (fotograftaki capraz dikmeler)
                for (float z = z0; z < z1 - 2f; z += 4f)
                    B.Box(stat, new Vector3(rx, dy - 0.35f, z + 2f), new Vector3(0.08f, 0.08f, 4.2f), teal, false, Quaternion.Euler(-9f, 0, 0), "BridgeTruss", false);
            }
            // ayaklar: refujde ve iki uçta
            foreach (float z in new[] { (AV1 + AV2) / 2, z0 + 1.5f, z1 - 1.5f })
                B.Box(stat, new Vector3(x, (dy - 0.7f) / 2, z), new Vector3(1.4f, dy - 0.7f, 1.4f), conc, true, null, "BridgePier");
            // merdivenler: koprunun uclarindan yol boyunca (+x) iner
            foreach (float ez in new[] { z0, z1 })
            {
                const int steps = 32; float rise = dy / steps, run = 0.38f;
                B.Box(stat, new Vector3(x, dy - 0.35f, ez + (ez < zc ? -1.5f : 1.5f)), new Vector3(3.2f, 0.7f, 3f), conc, true, null, "BridgeLanding");
                float sz = ez + (ez < zc ? -1.5f : 1.5f);
                for (int i = 0; i < steps; i++)
                {
                    float h = dy - (i + 1) * rise;
                    B.Box(stat, new Vector3(x + 1.6f + run * (i + 0.5f), h / 2f + 0.01f, sz), new Vector3(run, Mathf.Max(0.05f, h + rise), 2.4f), conc, true, null, "BridgeStep");
                }
                float sl = run * steps, slope = Mathf.Atan2(dy, sl) * Mathf.Rad2Deg;
                foreach (float s in new[] { -1f, 1f })
                    B.Box(stat, new Vector3(x + 1.6f + sl / 2f, dy / 2f + 1f, sz + s * 1.25f), new Vector3(Mathf.Sqrt(sl * sl + dy * dy), 0.08f, 0.08f), teal, false, Quaternion.Euler(0, 0, -slope), "StairRail", false);
            }
        }
    }
}

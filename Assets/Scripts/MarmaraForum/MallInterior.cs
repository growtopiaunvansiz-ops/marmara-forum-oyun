using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Reference-inspired Marmara Forum interior (levels 0–3), in its own enclosed space far from
    /// the exterior. The doors at the main entrance lead here (see MallPortal).
    ///
    /// Plan coordinates ("master" metres): x = 0 (plan left) .. 190 (plan right), z = 0 (plan top) .. ~113 (plan bottom).
    /// World: plan top is world +Z. Floors are 6 m apart.
    /// </summary>
    public partial class MallGenerator
    {
        static readonly Vector3 IO = new Vector3(0f, 0f, -2500f);   // where the interior lives
        const float FH = 6f, SLAB = 0.5f, PW = 190f;
        // Game design dimensions, not a measured survey. Shared by slabs, roof, dressing and safety checks.
        static readonly Rect ArrivalGallery = Rect.MinMaxRect(82f, 86f, 102f, 101f);

        static Vector3 W(float x, float y, float z) => new Vector3(IO.x + x - 95f, y, IO.z - (z - 57f));
        static Vector2 W2(float x, float z) => new Vector2(IO.x + x - 95f, IO.z - (z - 57f));
        public static Vector3 InteriorSpawn => W(88f, 0.1f, 107f);
        static Rect WRect(float x0, float z0, float x1, float z1)
        {
            var a = W2(x0, z0); var b = W2(x1, z1);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>Bottom edge of the building outline (plan z) as a function of plan x.</summary>
        static float ZB(float x)
        {
            if (x < 30f) { float u = (30f - x) / 30f; return 85f + 28f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)); }
            if (x < 93.5f) return 113f;
            if (x < 97f) return Mathf.Lerp(113f, 105.7f, (x - 93.5f) / 3.5f);
            if (x < 155.6f) return Mathf.Lerp(105.7f, 103.6f, (x - 97f) / 58.6f);
            return Mathf.Lerp(103.6f, 91.6f, (x - 155.6f) / 34.4f);
        }

        struct Void
        {
            public float x0, z0, x1, z1; public string skip;   // skip: edges without railing ("T","B","L","R")
            public Void(float a, float b, float c, float d, string s = "") { x0 = a; z0 = b; x1 = c; z1 = d; skip = s; }
        }

        readonly List<Void>[] voids = { new List<Void>(), new List<Void>(), new List<Void>(), new List<Void>(), new List<Void>() };
        Material iTile, iCeil, iWall, iDarkFloor;
        int iShopIdx;
        static readonly string[] FloorName = { "Zemin Kat", "1. Kat", "2. Kat", "3. Kat" };

        // =================================================================== entry point

        void BuildInterior()
        {
            iTile = B.Lit(new Color(0.97f, 0.95f, 0.9f), 0.48f, 0, Tex.Tiles());
            iCeil = B.Lit(new Color(0.95f, 0.95f, 0.94f), 0.1f);
            iWall = B.Lit(new Color(0.92f, 0.9f, 0.86f), 0.2f);
            iDarkFloor = B.Lit(new Color(0.42f, 0.42f, 0.44f), 0.3f);

            // escalator pairs (low level, start x, start z, along x?, direction) — each cuts its own void in the floor above
            var esc = new (int lv, float x, float z, bool ax, float dir)[]
            {
                (0, 86f, 95f, false, -1f),   // entrance hall
                (0, 124f, 70f, true, -1f),   // ground floor main street
                (1, 58f, 72f, true, 1f),
                (1, 92f, 31f, true, 1f),
                (2, 130f, 72f, true, -1f),
                (2, 58f, 30.5f, true, 1f),
            };
            const float RUN = 11f;
            foreach (var e in esc)
            {
                float a0 = e.ax ? e.x : e.z, a1 = a0 + e.dir * RUN, ag = a0 + e.dir * 2f;
                float lo = Mathf.Min(ag, a1), hi = Mathf.Max(ag, a1);
                string endEdge = e.ax ? (e.dir > 0 ? "R" : "L") : (e.dir > 0 ? "B" : "T");
                voids[e.lv + 1].Add(e.ax ? new Void(lo, e.z - 2.1f, hi, e.z + 2.1f, endEdge) : new Void(e.x - 2.1f, lo, e.x + 2.1f, hi, endEdge));
            }
            // atrium voids (railed), always above corridors of the floor below
            voids[1].Add(new Void(92f, 69f, 108f, 73f)); voids[1].Add(new Void(128f, 69f, 148f, 73f));
            voids[2].Add(new Void(73f, 70f, 90f, 73.5f)); voids[2].Add(new Void(93f, 70f, 108f, 73.5f)); voids[2].Add(new Void(134f, 70f, 148f, 73.5f));
            voids[2].Add(new Void(72f, 28.5f, 89f, 32.5f)); voids[2].Add(new Void(107f, 29.5f, 138f, 32.5f)); voids[2].Add(new Void(141f, 29.5f, 152f, 32.5f));
            voids[2].Add(new Void(41f, 39f, 44.5f, 63f)); voids[2].Add(new Void(97f, 38f, 100.5f, 64f));
            voids[3].Add(new Void(74f, 70f, 90f, 73.5f)); voids[3].Add(new Void(94f, 70f, 106f, 73.5f));
            voids[3].Add(new Void(97f, 40f, 101f, 63f)); voids[3].Add(new Void(74f, 28.5f, 92f, 32.5f));

            for (int lv = 1; lv <= 3; lv++)
                voids[lv].Add(new Void(ArrivalGallery.xMin, ArrivalGallery.yMin, ArrivalGallery.xMax, ArrivalGallery.yMax));
            voids[4].AddRange(voids[3]);   // skylights in the roof above the top-floor atrium voids
            for (int lv = 0; lv <= 4; lv++) BuildSlab(lv);
            BuildOuterWalls();
            for (int lv = 1; lv <= 3; lv++)
                foreach (var v in voids[lv]) VoidRailing(v, lv);
            foreach (var e in esc)
            {
                float lat = e.ax ? e.z : e.x;
                IEscalator(e.lv, e.x, e.z, e.ax, e.dir, RUN, lat - 1.0f, true);
                IEscalator(e.lv, e.x, e.z, e.ax, e.dir, RUN, lat + 1.0f, false);
            }

            Floor0(); Floor1(); Floor2(); Floor3();
            for (int lv = 0; lv < 4; lv++) CorridorDressing(lv);
            BuildArrivalGallery();
            InteriorEntrance();
            InteriorPeople();
        }

        // =================================================================== structure

        void BuildSlab(int lv)
        {
            var xs = new List<float> { 0f, 6f, 12f, 18f, 24f, 30f, 60f, 93.5f, 97f, 125f, 155.6f, 172f, PW };
            foreach (var v in voids[lv]) { xs.Add(v.x0); xs.Add(v.x1); }
            xs.Sort();
            float yTop = lv == 0 ? 0f : lv * FH, yBot = lv == 0 ? -0.4f : yTop - SLAB;
            bool roof = lv == 4;
            var sky = B.Glass(new Color(0.8f, 0.92f, 1f), 0.18f);
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float a = xs[i], b = xs[i + 1];
                if (b - a < 0.01f) continue;
                float zb = Mathf.Max(ZB(a), ZB(b));
                var cuts = new List<Vector2>();
                foreach (var v in voids[lv])
                    if (v.x0 <= a + 0.01f && v.x1 >= b - 0.01f) cuts.Add(new Vector2(v.z0, v.z1));
                cuts.Sort((p, q) => p.x.CompareTo(q.x));
                // The arrival gallery intersects the existing escalator opening. Treat them as one cut.
                for (int j = 0; j < cuts.Count - 1;)
                    if (cuts[j].y >= cuts[j + 1].x)
                    {
                        cuts[j] = new Vector2(cuts[j].x, Mathf.Max(cuts[j].y, cuts[j + 1].y));
                        cuts.RemoveAt(j + 1);
                    }
                    else j++;
                float z = 0f;
                foreach (var c in cuts)
                {
                    if (c.x > z) SlabPiece(a, z, b, c.x, yBot, yTop, roof);
                    if (roof) B.Box(stat, W((a + b) / 2, yTop - 0.1f, (c.x + c.y) / 2), new Vector3(b - a, 0.06f, c.y - c.x), sky, false, null, "Skylight", false);
                    z = Mathf.Max(z, c.y);
                }
                if (zb > z) SlabPiece(a, z, b, zb, yBot, yTop, roof);
            }
        }

        void SlabPiece(float x0, float z0, float x1, float z1, float y0, float y1, bool roof)
        {
            var a = W2(x0, z0); var b = W2(x1, z1);
            var poly = B.Rect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            B.Prism(stat, roof ? "Roof" : "Slab", poly, y0, y1, roof ? mRoof : iTile, iCeil, 0.25f, true);
        }

        void BuildOuterWalls()
        {
            float hTot = 4 * FH + 0.4f;
            void Seg(float xa, float za, float xb, float zb, float y0 = 0f, float y1 = -1f)
            {
                if (y1 < 0) y1 = hTot;
                var p = W(xa, 0, za); var q = W(xb, 0, zb);
                var d = q - p; float len = d.magnitude;
                if (len < 0.01f) return;
                B.Box(stat, (p + q) / 2 + Vector3.up * ((y0 + y1) / 2), new Vector3(0.5f, y1 - y0, len + 0.5f), iWall, true, Quaternion.LookRotation(d), "OuterWall");
            }
            Seg(0, 0, PW, 0); Seg(PW, 0, PW, ZB(PW)); Seg(0, 0, 0, ZB(0));
            float px = 0;
            for (float x = 3f; x <= PW + 0.01f; x += 3f)
            {
                float xx = Mathf.Min(x, PW);
                // main entrance gap on the ground floor between x 84 and 92
                if (xx > 84f && px < 92f)
                {
                    float g0 = Mathf.Max(px, 84f), g1 = Mathf.Min(xx, 92f);
                    if (g0 > px) Seg(px, ZB(px), g0, ZB(g0));
                    Seg(g0, ZB(g0), g1, ZB(g1), 4.6f, hTot);
                    if (xx > g1) Seg(g1, ZB(g1), xx, ZB(xx));
                }
                else Seg(px, ZB(px), xx, ZB(xx));
                px = xx;
            }
            // slab edges facing the façade glazing on the upper floors: a ribbon of windows on the plan's top wall
            var win = B.Lit(new Color(0.55f, 0.7f, 0.85f), 0.9f, 0.2f);
            for (int lv = 0; lv < 4; lv++)
                for (float x = 10f; x < PW - 10f; x += 12f)
                    B.Box(stat, W(x, lv * FH + 3.2f, 0.27f), new Vector3(8f, 1.6f, 0.04f), win, false, null, "WindowBand", false);
        }

        void VoidRailing(Void v, int lv)
        {
            float y = lv * FH;
            // Clip edges inside another opening: no floating glass across the escalator or gallery.
            void Edge(float a, float b, float fixedAxis, bool alongX)
            {
                var cuts = new List<Vector2>();
                foreach (var other in voids[lv])
                {
                    if (other.Equals(v)) continue;
                    float lo = alongX ? other.z0 : other.x0, hi = alongX ? other.z1 : other.x1;
                    if (fixedAxis < lo - 0.01f || fixedAxis > hi + 0.01f) continue;
                    float start = Mathf.Max(a, alongX ? other.x0 : other.z0);
                    float end = Mathf.Min(b, alongX ? other.x1 : other.z1);
                    if (end > start) cuts.Add(new Vector2(start, end));
                }
                cuts.Sort((p, q) => p.x.CompareTo(q.x));
                void Rail(float start, float end)
                {
                    if (end - start < 0.05f) return;
                    Railing(alongX ? W2(start, fixedAxis) : W2(fixedAxis, start),
                        alongX ? W2(end, fixedAxis) : W2(fixedAxis, end), y);
                }
                float cursor = a;
                foreach (var cut in cuts) { Rail(cursor, cut.x); cursor = Mathf.Max(cursor, cut.y); }
                Rail(cursor, b);
            }
            if (!v.skip.Contains("T")) Edge(v.x0, v.x1, v.z0, true);
            if (!v.skip.Contains("B")) Edge(v.x0, v.x1, v.z1, true);
            if (!v.skip.Contains("L")) Edge(v.z0, v.z1, v.x0, false);
            if (!v.skip.Contains("R")) Edge(v.z0, v.z1, v.x1, false);
        }

        /// <summary>One escalator from level lv to lv+1, starting at plan (x,z) and rising along +/-x or +/-z.</summary>
        void IEscalator(int lv, float x, float z, bool alongX, float dir, float run, float lat, bool up)
        {
            float y0 = lv * FH, rise = FH;
            float len = Mathf.Sqrt(run * run + rise * rise);
            var start = alongX ? W(x, y0, lat) : W(lat, y0, z);
            var endP = alongX ? W(x + dir * run, y0, lat) : W(lat, y0, z + dir * run);
            var d = (endP - start); d.y = 0; d.Normalize();
            var g = new GameObject(up ? "Escalator Up" : "Escalator Down").transform;
            g.SetParent(dyn, false);
            g.position = (start + endP) / 2 + Vector3.up * (rise / 2);
            g.rotation = Quaternion.LookRotation(d * run + Vector3.up * rise, Vector3.up);

            var stepMat = new Material(B.Lit(Color.white, 0.5f, 0.4f, Tex.Steps(), new Vector2(1, len / 0.4f)));
            B.Box(g, new Vector3(0, -0.15f, 0), new Vector3(1.6f, 0.3f, len), stepMat, true, null, "Steps");
            foreach (float sx in new[] { -0.86f, 0.86f })
            {
                B.Box(g, new Vector3(sx, 0.55f, 0), new Vector3(0.05f, 1.0f, len), mGlass, true, null, "Balustrade", false);
                B.Box(g, new Vector3(sx, 1.07f, 0.15f), new Vector3(0.09f, 0.08f, len + 0.6f), mDark, false, null, "Handrail");
                B.Box(g, new Vector3(sx, -0.1f, 0), new Vector3(0.12f, 0.35f, len), mMetal, false, null, "Skirt");
            }
            B.Box(g, new Vector3(0, -0.75f, 0), new Vector3(1.95f, 0.9f, len), mMetal, false, null, "Truss");
            var rot = Quaternion.LookRotation(d);
            B.Box(stat, start + d * (run * 0.675f) + Vector3.up * 1.05f, new Vector3(1.95f, 2.1f, run * 0.65f), mMetal, true, rot, "EscBase");
            B.Box(stat, start - d * 0.8f + Vector3.up * 0.04f, new Vector3(1.9f, 0.04f, 1.6f), mMetal, false, rot, "Landing");
            string label = up ? "▲ " + FloorName[lv + 1] : "▼ " + FloorName[lv];
            B.Sign(stat, label, start - d * 0.3f + Vector3.up * 2.6f, -d, 1.8f, 0.45f, new Color(0.1f, 0.1f, 0.12f), Color.white);

            var esc = g.gameObject.AddComponent<Escalator>();
            esc.alongX = alongX; esc.y0 = y0; esc.rise = rise; esc.goesUp = up; esc.stepMat = stepMat;
            if (alongX) { esc.x0 = start.z - 0.8f; esc.x1 = start.z + 0.8f; esc.zLow = start.x; esc.zHigh = endP.x; }
            else { esc.x0 = start.x - 0.8f; esc.x1 = start.x + 0.8f; esc.zLow = start.z; esc.zHigh = endP.z; }
        }

        // =================================================================== shops

        static readonly Dictionary<string, Color> BrandCol = new Dictionary<string, Color>
        {
            { "Carrefour", new Color(0.1f, 0.35f, 0.8f) }, { "Arçelik", new Color(0.85f, 0.1f, 0.1f) }, { "Flo", new Color(0.95f, 0.45f, 0.1f) },
            { "Teknosa", new Color(0.1f, 0.45f, 0.9f) }, { "LC Waikiki", new Color(0.15f, 0.35f, 0.85f) }, { "Zara", Color.white },
            { "Mango", Color.white }, { "Koton", new Color(0.9f, 0.9f, 0.9f) }, { "Boyner", new Color(0.95f, 0.35f, 0.1f) },
            { "H&M", new Color(0.9f, 0.1f, 0.12f) }, { "Mavi", new Color(0.2f, 0.45f, 0.9f) }, { "Gap", new Color(0.3f, 0.45f, 0.85f) },
            { "Nike", Color.white }, { "Adidas", Color.white }, { "Bershka", Color.white }, { "Pull&Bear", Color.white },
            { "D&R", new Color(0.9f, 0.15f, 0.2f) }, { "Play Bowling", new Color(0.95f, 0.3f, 0.75f) }, { "World Cinezone", new Color(1f, 0.75f, 0.1f) },
            { "ToysRus", new Color(0.3f, 0.6f, 1f) }, { "Sephora", Color.white }, { "Moc Cafe", new Color(0.85f, 0.65f, 0.4f) },
        };

        /// <summary>
        /// A shop on level lv covering plan rect (x0,z0)-(x1,z1). edges = 4 chars for the Top, Right, Bottom, Left edges:
        /// W wall, G glass storefront with entrance, O open (continues into the next part of the same store), N nothing.
        /// </summary>
        void IShop(int lv, float x0, float z0, float x1, float z1, string edges, string name, string type, bool sub = false)
        {
            // keep inside the curved / slanted outline
            float zb = Mathf.Min(ZB(x0), ZB(x1), ZB((x0 + x1) / 2)) - 0.4f;
            if (z1 > zb)
            {
                if (x0 < 30f && x1 - x0 > 9f)
                {
                    float xm = (x0 + x1) / 2;
                    IShop(lv, x0, z0, xm, z1, edges.Substring(0, 1) + "O" + edges.Substring(2), name, type, sub);
                    IShop(lv, xm, z0, x1, z1, edges.Substring(0, 3) + "O", name, type, true);
                    return;
                }
                z1 = zb;
            }
            if (!sub && string.IsNullOrEmpty(name) && type != "service" && type != "parking" && type != "wc")
            {
                // unnamed plan unit: give it a store from the generic list
                var info = shops[iShopIdx++ % shops.Count]; name = info.name; if (type == "") type = info.type;
            }
            if (type == "") type = "moda";
            float y0 = lv * FH + 0.02f, h = FH - SLAB - 0.04f;
            float w = x1 - x0, dpt = z1 - z0;
            Vector3 P(float x, float y, float z) => W(x, y0 + y, z);
            Color signCol = BrandCol.TryGetValue(name ?? "", out var bc) ? bc : Color.HSVToRGB(Mathf.Abs((name ?? "").GetHashCode() % 1000) / 1000f, 0.55f, 0.95f);
            bool closed = type == "service" || type == "parking";

            // ganimet noktalari (Asama 6): kapali servis/otopark odalari haric, buyuk magazalarda iki nokta
            if (!closed)
            {
                LootSpots.Add(P(x0 + w * 0.38f, 0.1f, (z0 + z1) / 2), type);
                if (w * dpt > 150f) LootSpots.Add(P(x0 + w * 0.68f, 0.1f, z0 + dpt * 0.35f), type);
            }

            // floor finish
            B.Box(stat, P((x0 + x1) / 2, 0.005f, (z0 + z1) / 2), new Vector3(w - 0.3f, 0.012f, dpt - 0.3f), IFloorMat(type), false, null, "ShopFloor", false);

            // edges: T (z0), R (x1), B (z1), L (x0)
            for (int k = 0; k < 4; k++)
            {
                char e = edges[k];
                if (closed && e == 'G') e = 'W';
                if (e == 'O' || e == 'N') continue;
                Vector3 a, b, outN;
                switch (k)
                {
                    case 0: a = P(x0, 0, z0); b = P(x1, 0, z0); outN = Vector3.forward; break;
                    case 1: a = P(x1, 0, z0); b = P(x1, 0, z1); outN = Vector3.right; break;
                    case 2: a = P(x0, 0, z1); b = P(x1, 0, z1); outN = Vector3.back; break;
                    default: a = P(x0, 0, z0); b = P(x0, 0, z1); outN = Vector3.left; break;
                }
                var dir = b - a; float len = dir.magnitude; dir /= len;
                var rot = Quaternion.LookRotation(outN);
                if (e == 'W')
                {
                    B.Box(stat, (a + b) / 2 + Vector3.up * (h / 2), new Vector3(len + 0.25f, h, 0.25f), mInner, true, rot, "ShopWall");
                    continue;
                }
                // storefront: glass panes with one (or two) 3 m entrances, steel posts, dark fascia with the name
                var doors = len > 22f ? new[] { 0.3f, 0.7f } : new[] { 0.5f };
                float s = 0f;
                foreach (float df in doors)
                {
                    float d0 = df * len - 1.6f;
                    if (d0 > s + 0.2f) Pane(a + dir * s, a + dir * d0, rot);
                    B.Box(stat, a + dir * d0 + Vector3.up * 1.9f, new Vector3(0.12f, 3.8f, 0.12f), mMetal, true, rot, "Post");
                    B.Box(stat, a + dir * (d0 + 3.2f) + Vector3.up * 1.9f, new Vector3(0.12f, 3.8f, 0.12f), mMetal, true, rot, "Post");
                    s = d0 + 3.2f;
                }
                if (len - s > 0.2f) Pane(a + dir * s, b, rot);
                float fh = h - 3.8f;
                B.Box(stat, (a + b) / 2 + Vector3.up * (3.8f + fh / 2), new Vector3(len + 0.25f, fh, 0.3f), mFascia, true, rot, "Fascia");
                if (!string.IsNullOrEmpty(name) && !sub)
                    B.Sign(stat, name, (a + b) / 2 + outN * 0.17f + Vector3.up * (3.8f + fh / 2), outN, Mathf.Min(len - 1f, 14f), Mathf.Min(1.3f, fh - 0.3f),
                        new Color(0.08f, 0.08f, 0.1f), signCol);
            }
            if (closed)
            {
                if (type == "parking")
                {
                    B.Box(stat, P((x0 + x1) / 2, h / 2, (z0 + z1) / 2), new Vector3(w - 0.4f, h, dpt - 0.4f), B.Lit(new Color(0.7f, 0.71f, 0.72f), 0.1f), true, null, "ParkingBlock");
                    foreach (var n in new[] { Vector3.left, Vector3.forward, Vector3.back })
                    {
                        var c = P((x0 + x1) / 2, 2.4f, (z0 + z1) / 2) + Vector3.Scale(n, new Vector3(w / 2 + 0.05f, 0, dpt / 2 + 0.05f));
                        B.Sign(stat, "P  OTOPARK", c, n, Mathf.Min(6f, (n.x != 0 ? dpt : w) - 1f), 1.4f, new Color(0.1f, 0.3f, 0.75f), Color.white);
                    }
                }
                return;
            }

            // ceiling light strips + one point light for larger units
            for (float zz = z0 + 3f; zz < z1 - 1.5f; zz += 5f)
                B.Box(stat, P((x0 + x1) / 2, h - 0.03f, zz), new Vector3(Mathf.Max(1f, w - 2.5f), 0.03f, 0.5f), mLightPanel, false, null, "ShopLight", false);
            if (w * dpt > 70f) PLight(P((x0 + x1) / 2, h - 0.8f, (z0 + z1) / 2), Mathf.Clamp(Mathf.Max(w, dpt) * 0.75f, 10f, 26f), 5f, new Color(1f, 0.95f, 0.86f));

            ShopFixtures(lv, x0, z0, x1, z1, edges, type, name);
        }

        void Pane(Vector3 a, Vector3 b, Quaternion rot)
        {
            float len = (b - a).magnitude;
            B.Box(stat, (a + b) / 2 + Vector3.up * 1.9f, new Vector3(len, 3.8f, 0.06f), mGlass, true, rot, "ShopGlass", false);
            B.Box(stat, (a + b) / 2 + Vector3.up * 0.06f, new Vector3(len, 0.12f, 0.12f), mMetal, false, rot, "Sill");
        }

        Material IFloorMat(string type)
        {
            switch (type)
            {
                case "market": return B.Lit(new Color(0.88f, 0.88f, 0.86f), 0.6f);
                case "sinema": return B.Lit(new Color(0.25f, 0.08f, 0.12f), 0.2f);
                case "bowling": return B.Lit(new Color(0.12f, 0.1f, 0.22f), 0.4f);
                case "wc": return B.Lit(new Color(0.85f, 0.88f, 0.9f), 0.7f);
                case "kafe": case "yemek": return B.Lit(new Color(0.45f, 0.31f, 0.2f), 0.4f);
                case "cigkofte": return B.Lit(new Color(0.92f, 0.9f, 0.86f), 0.5f);
                case "tekno": case "kozmetik": return B.Lit(new Color(0.96f, 0.96f, 0.97f), 0.85f);
                case "spor": return B.Lit(new Color(0.3f, 0.3f, 0.33f), 0.4f);
                case "kitap": return B.Lit(new Color(0.62f, 0.45f, 0.3f), 0.35f);
                case "oyuncak": return B.Lit(new Color(0.55f, 0.75f, 0.92f), 0.3f);
                default: return B.Lit(new Color(0.8f, 0.66f, 0.5f), 0.5f);
            }
        }

        /// <summary>Interior furnishing by store type: wall shelves on the walled sides and a grid of floor fixtures.</summary>
        void ShopFixtures(int lv, float x0, float z0, float x1, float z1, string edges, string type, string name)
        {
            float y0 = lv * FH + 0.02f;
            Vector3 P(float x, float y, float z) => W(x, y0 + y, z);
            int seed = Mathf.Abs((name + lv).GetHashCode() % 997);
            // which way is "in" from the storefront
            int front = edges.IndexOf('G'); if (front < 0) front = 2;
            bool depthAlongZ = front == 0 || front == 2;
            string kind = type == "market" ? "market" : type == "spor" ? "ayakkabi" : type == "yemek" || type == "cigkofte" ? "kafe" : type;
            if (kind == "bebek" || kind == "ev") kind = "oyuncak";

            if (type == "wc")
            {
                B.Sign(stat, "WC", P((x0 + x1) / 2, 2.6f, (z0 + z1) / 2), Vector3.up, 1.2f, 1.2f, new Color(0.1f, 0.3f, 0.6f), Color.white);
                for (float x = x0 + 1.5f; x < x1 - 1f; x += 1.6f)
                    B.Box(stat, P(x, 1.1f, z0 + 1.2f), new Vector3(0.06f, 2.2f, 1.8f), B.Lit(new Color(0.75f, 0.8f, 0.85f), 0.5f), true, null, "Cubicle");
                B.Box(stat, P((x0 + x1) / 2, 0.85f, z1 - 1.4f), new Vector3(Mathf.Max(1f, x1 - x0 - 2f), 0.12f, 0.6f), mWhite, true, null, "Sinks");
                return;
            }
            // wall shelving along walls
            for (int k = 0; k < 4; k++)
            {
                if (edges[k] != 'W' || type == "sinema" || type == "bowling") continue;
                Vector3 c; Vector3 size;
                switch (k)
                {
                    case 0: c = P((x0 + x1) / 2, 1.3f, z0 + 0.5f); size = new Vector3(x1 - x0 - 1f, 2.6f, 0.6f); break;
                    case 2: c = P((x0 + x1) / 2, 1.3f, z1 - 0.5f); size = new Vector3(x1 - x0 - 1f, 2.6f, 0.6f); break;
                    case 1: c = P(x1 - 0.5f, 1.3f, (z0 + z1) / 2); size = new Vector3(0.6f, 2.6f, z1 - z0 - 1f); break;
                    default: c = P(x0 + 0.5f, 1.3f, (z0 + z1) / 2); size = new Vector3(0.6f, 2.6f, z1 - z0 - 1f); break;
                }
                if (size.x < 1f || size.z < 0.5f) continue;
                B.Box(stat, c, size, ProductMat(kind == "kafe" ? "kafe" : kind, Mathf.Max(size.x, size.z), seed + k), true, null, "WallShelf");
            }

            // usable floor area (keep 3 m free behind the storefront)
            float ax0 = x0 + 1.6f, ax1 = x1 - 1.6f, az0 = z0 + 1.6f, az1 = z1 - 1.6f;
            if (front == 0) az0 = z0 + 3.5f; else if (front == 2) az1 = z1 - 3.5f; else if (front == 1) ax1 = x1 - 3.5f; else ax0 = x0 + 3.5f;
            if (ax1 - ax0 < 1.2f || az1 - az0 < 1.2f) return;
            var accent = B.Lit(Color.HSVToRGB((seed % 100) / 100f, 0.6f, 0.85f), 0.4f);
            int count = 0;

            switch (type)
            {
                case "market":
                    // long gondola aisles + checkout row near the storefront
                    for (float a = (depthAlongZ ? ax0 : az0) + 1f; a < (depthAlongZ ? ax1 : az1) - 1f && count < 40; a += 3.4f, count++)
                    {
                        float l0 = depthAlongZ ? az0 + 4f : ax0 + 4f, l1 = depthAlongZ ? az1 : ax1;
                        if (l1 - l0 < 2f) break;
                        var c = depthAlongZ ? P(a, 1.1f, (l0 + l1) / 2) : P((l0 + l1) / 2, 1.1f, a);
                        var sz = depthAlongZ ? new Vector3(1.2f, 2.2f, l1 - l0) : new Vector3(l1 - l0, 2.2f, 1.2f);
                        B.Box(stat, c, sz, ProductMat("market", l1 - l0, seed + count), true, null, "Gondola");
                    }
                    for (float a = (depthAlongZ ? ax0 : az0) + 2f; a < (depthAlongZ ? ax1 : az1) - 2f; a += 4f)
                    {
                        float l = front == 2 ? az1 + 1.2f : front == 0 ? az0 - 1.2f : front == 1 ? ax1 + 1.2f : ax0 - 1.2f;
                        var c = depthAlongZ ? P(a, 0.45f, l) : P(l, 0.45f, a);
                        B.Box(stat, c, depthAlongZ ? new Vector3(0.8f, 0.9f, 2f) : new Vector3(2f, 0.9f, 0.8f), mDark, true, null, "Checkout");
                        B.Box(stat, c + Vector3.up * 0.9f, new Vector3(0.3f, 0.6f, 0.3f), mMetal, false, null, "Till");
                    }
                    if (name == "Carrefour")
                        foreach (var sg in new[] { "MEYVE & SEBZE", "ŞARKÜTERİ", "İÇECEK", "TEMİZLİK", "FIRIN", "ELEKTRONİK" })
                        {
                            var c = P(Mathf.Lerp(ax0, ax1, Rnd()), 4f, Mathf.Lerp(az0, az1, Rnd()));
                            B.Sign(stat, sg, c, Vector3.back, 5f, 0.9f, new Color(0.1f, 0.3f, 0.75f), Color.white);
                            B.Sign(stat, sg, c, Vector3.forward, 5f, 0.9f, new Color(0.1f, 0.3f, 0.75f), Color.white);
                        }
                    return;
                case "sinema":
                    {
                        // ticket counter, popcorn, posters and screen doors
                        var cc = P((ax0 + ax1) / 2, 0.55f, (az0 + az1) / 2);
                        B.Box(stat, cc, new Vector3(Mathf.Min(10f, ax1 - ax0), 1.1f, 1.2f), B.Lit(new Color(0.55f, 0.08f, 0.1f), 0.5f), true, null, "TicketCounter");
                        B.Sign(stat, "BİLET  •  MISIR  •  İÇECEK", cc + Vector3.up * 2.6f, Vector3.left, 7f, 0.8f, new Color(0.1f, 0.05f, 0.05f), new Color(1f, 0.8f, 0.2f));
                        for (int i = 0; i < 6; i++)
                        {
                            float zz = Mathf.Lerp(az0 + 2f, az1 - 2f, i / 5f);
                            B.Box(stat, P(x1 - 0.4f, 1.3f, zz), new Vector3(0.1f, 2.6f, 2.4f), mDark, false, null, "ScreenDoor");
                            B.Sign(stat, "SALON " + (i + 1), P(x1 - 0.48f, 2.9f, zz), Vector3.left, 2.2f, 0.45f, new Color(0, 0, 0, 0), new Color(1f, 0.8f, 0.2f));
                            var post = B.Box(stat, P(x0 + 6f + i * 2.5f, 1.6f, z0 + 0.4f), new Vector3(1.6f, 2.3f, 0.05f), B.Unlit(Color.white, Tex.Screen(seed + i), null, true), false, null, "Poster", false);
                        }
                        return;
                    }
                case "bowling":
                    for (float x = ax0 + 1f; x < ax1 - 1f && count < 10; x += 3.2f, count++)
                    {
                        B.Box(stat, P(x, 0.06f, (az0 + az1) / 2), new Vector3(1.9f, 0.1f, az1 - az0), B.Lit(new Color(0.85f, 0.65f, 0.4f), 0.95f), true, null, "Lane");
                        B.Box(stat, P(x - 1.2f, 0.04f, (az0 + az1) / 2), new Vector3(0.4f, 0.06f, az1 - az0), mDark, false, null, "Gutter");
                        for (int r = 0; r < 4; r++)
                            for (int c = 0; c <= r; c++)
                                B.Cyl(stat, P(x + (c - r / 2f) * 0.3f, 0.3f, az0 + 0.6f + r * 0.28f), 0.06f, 0.4f, mWhite, false, null, "Pin", false);
                        B.Sphere(stat, P(x + 0.3f, 0.25f, az1 - 1.2f), Vector3.one * 0.22f, B.Lit(Color.HSVToRGB((count * 0.17f) % 1f, 0.8f, 0.8f), 0.9f), false, "Ball");
                    }
                    B.Box(stat, P((x0 + x1) / 2, 3.2f, z0 + 0.3f), new Vector3(x1 - x0 - 2f, 0.3f, 0.1f), B.Unlit(new Color(1f, 0.3f, 0.8f)), false, null, "Neon", false);
                    return;
                case "cigkofte":
                    {
                        // tezgah, ustunde tabak tabak cig kofte, arkada yesil-kirmizi tabela, onde birkac masa
                        float bz = front == 2 ? az0 + 0.6f : az1 - 0.6f;
                        var red = B.Lit(new Color(0.75f, 0.1f, 0.08f), 0.4f);
                        B.Box(stat, P((ax0 + ax1) / 2, 0.55f, bz), new Vector3(Mathf.Max(1f, ax1 - ax0 - 1f), 1.1f, 0.9f), red, true, null, "Counter");
                        B.Box(stat, P((ax0 + ax1) / 2, 1.12f, bz), new Vector3(Mathf.Max(1f, ax1 - ax0 - 0.9f), 0.05f, 1f), mStone, false, null, "CounterTop");
                        for (float x = ax0 + 0.8f; x < ax1 - 0.6f; x += 0.7f)
                        {
                            var m = ItemModels.World(ItemId.CigKofte, stat);
                            m.localPosition = P(x, 1.15f, bz);
                            m.localRotation = Quaternion.Euler(0, (x * 37f) % 360f, 0);
                            foreach (var c in m.GetComponentsInChildren<Collider>()) B.DestroyGenerated(c);
                        }
                        B.Sign(stat, "ÇİĞ KÖFTE • DÜRÜM • AYRAN", P((ax0 + ax1) / 2, 2.6f, bz), front == 2 ? Vector3.back : Vector3.forward, Mathf.Max(2f, ax1 - ax0 - 1f), 0.7f, new Color(0.1f, 0.5f, 0.15f), Color.white);
                        for (float x = ax0 + 1f; x < ax1 - 0.5f; x += 2.8f)
                            for (float z = az0 + 2f; z < az1 - 1.5f && count < 10; z += 2.8f, count++)
                                CafeTable(P(x, 0, z), red);
                        return;
                    }
                case "kafe": case "yemek":
                    {
                        float bz = front == 2 ? az0 + 0.6f : az1 - 0.6f;
                        B.Box(stat, P((ax0 + ax1) / 2, 0.55f, bz), new Vector3(Mathf.Max(1f, ax1 - ax0 - 1f), 1.1f, 0.9f), mWoodDark, true, null, "Counter");
                        B.Box(stat, P((ax0 + ax1) / 2, 1.12f, bz), new Vector3(Mathf.Max(1f, ax1 - ax0 - 0.9f), 0.05f, 1f), mStone, false, null, "CounterTop");
                        for (float x = ax0 + 1f; x < ax1 - 0.5f; x += 2.8f)
                            for (float z = az0 + 2f; z < az1 - 1.5f && count < 30; z += 2.8f, count++)
                                CafeTable(P(x, 0, z), accent);
                        return;
                    }
            }
            // generic retail grid
            float sx = type == "kozmetik" || type == "tekno" ? 4f : 3.4f, sz2 = type == "kitap" ? 3f : 4f;
            for (float x = ax0 + sx / 2; x < ax1 && count < 60; x += sx)
                for (float z = az0 + sz2 / 2; z < az1 && count < 60; z += sz2, count++)
                {
                    var p = P(x, 0, z);
                    switch (type)
                    {
                        case "tekno":
                            B.Box(stat, p + Vector3.up * 0.45f, new Vector3(1.6f, 0.9f, 2.6f), mWhite, true, null, "Table");
                            B.Box(stat, p + Vector3.up * 0.91f, new Vector3(1.5f, 0.02f, 2.5f), ProductMat("tekno", 3f, seed + count), false, null, "Devices", false);
                            break;
                        case "kozmetik":
                            B.Box(stat, p + Vector3.up * 0.5f, new Vector3(1.4f, 1f, 2.6f), mWhite, true, null, "Island");
                            B.Box(stat, p + Vector3.up * 1.01f, new Vector3(1.3f, 0.02f, 2.5f), ProductMat("kozmetik", 3f, seed + count), false, null, "IslandTop", false);
                            break;
                        case "kitap":
                            B.Box(stat, p + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 2.6f), ProductMat("kitap", 3f, seed + count), true, null, "BookShelf");
                            break;
                        case "oyuncak": case "bebek": case "ev":
                            B.Box(stat, p + Vector3.up * 0.4f, new Vector3(2f, 0.8f, 2f), accent, true, null, "ToyTable");
                            B.Sphere(stat, p + Vector3.up * 1.05f, Vector3.one * Rnd(0.35f, 0.6f), B.Lit(Color.HSVToRGB(Rnd(), 0.8f, 0.95f), 0.5f), false, "Toy");
                            B.Box(stat, p + new Vector3(0.5f, 1f, 0.4f), Vector3.one * 0.4f, B.Lit(Color.HSVToRGB(Rnd(), 0.8f, 0.95f), 0.5f), false, Quaternion.Euler(0, Rnd(0, 90), 0), "Toy");
                            break;
                        case "ayakkabi": case "spor":
                            if (count % 3 == 0) B.Box(stat, p + Vector3.up * 0.22f, new Vector3(2.4f, 0.44f, 0.6f), accent, true, null, "TryBench");
                            else
                            {
                                B.Box(stat, p + Vector3.up * 0.45f, new Vector3(1.2f, 0.9f, 1.2f), mWhite, true, null, "Plinth");
                                B.Box(stat, p + Vector3.up * 0.91f, new Vector3(1.1f, 0.02f, 1.1f), ProductMat("ayakkabi", 1f, seed + count), false, null, "Shoes", false);
                            }
                            break;
                        default:   // fashion: clothes racks + mannequins
                            if (count % 4 == 3)
                            {
                                B.Cyl(stat, p + Vector3.up * 0.03f, 0.3f, 0.06f, mDark, false);
                                B.Cyl(stat, p + Vector3.up * 0.75f, 0.2f, 1.3f, accent, true);
                                B.Sphere(stat, p + Vector3.up * 1.55f, Vector3.one * 0.26f, mWhite);
                            }
                            else
                            {
                                var cm = B.Lit(Color.white, 0.1f, 0, Tex.Clothes(seed + count % 6), new Vector2(2, 1));
                                B.Box(stat, p + Vector3.up * 0.75f, new Vector3(0.45f, 1.3f, 2.6f), cm, true, null, "Rack");
                                B.Box(stat, p + Vector3.up * 1.45f, new Vector3(0.05f, 0.05f, 2.8f), mMetal, false, null, "Bar");
                            }
                            break;
                    }
                }
        }

        void CafeTable(Vector3 p, Material accent)
        {
            B.Cyl(stat, p + Vector3.up * 0.75f, 0.5f, 0.04f, mWhite, false);
            B.Cyl(stat, p + Vector3.up * 0.37f, 0.06f, 0.74f, mDark, true);
            B.Cyl(stat, p + new Vector3(-0.75f, 0.25f, 0), 0.22f, 0.5f, accent, true);
            B.Cyl(stat, p + new Vector3(0.75f, 0.25f, 0), 0.22f, 0.5f, accent, true);
        }

        /// <summary>Two-row block of units ("island" between corridors): top row faces up, bottom row faces down,
        /// the end units also get a storefront on their outer side.</summary>
        void Island(int lv, float x0, float z0, float x1, float z1, float cell, string[] names, bool leftOpen = true, bool rightOpen = true)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / cell));
            float cw = (x1 - x0) / n, zm = (z0 + z1) / 2;
            int k = 0;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < n; i++)
                {
                    float a = x0 + i * cw, b = a + cw;
                    char t = row == 0 ? 'G' : 'W', bt = row == 1 ? 'G' : 'W';
                    char r = i == n - 1 && rightOpen ? 'G' : 'W', l = i == 0 && leftOpen ? 'G' : 'W';
                    string nm = names != null && k < names.Length ? names[k] : ""; k++;
                    IShop(lv, a, row == 0 ? z0 : zm, b, row == 0 ? zm : z1, $"{t}{r}{bt}{l}", nm, "");
                }
        }

        // =================================================================== floors (from the plans)

        void Floor0()
        {
            const int L0 = 0;
            IShop(L0, 4f, 2f, 128f, 57f, "WWOW", "Carrefour", "market");
            IShop(L0, 4f, 57f, 82f, 67f, "OWGW", "Carrefour", "market");
            IShop(L0, 128f, 2f, 139f, 41f, "WWWW", "", "service");
            IShop(L0, 128.5f, 41f, 133.5f, 67f, "WWGW", "", "");
            IShop(L0, 134f, 41f, 139f, 67f, "WWGW", "", "");
            IShop(L0, 83f, 57f, 93f, 67f, "WWGW", "", "kafe");
            IShop(L0, 93.3f, 57f, 103.5f, 67f, "WWGW", "", "");
            IShop(L0, 104f, 57f, 115f, 67f, "WWGW", "", "");
            IShop(L0, 115f, 57f, 127f, 67f, "WWGW", "", "kozmetik");
            IShop(L0, 139f, 2f, 153f, 31f, "WWGW", "Arçelik", "tekno");
            IShop(L0, 153f, 13f, 159f, 31f, "WWGW", "", "");
            IShop(L0, 159f, 13f, 165.5f, 31f, "WWGW", "", "");
            IShop(L0, 153f, 2f, 165.5f, 13f, "WWWW", "", "service");
            float[] rz = { 34f, 42f, 47f, 53f, 58f, 63f, 68f };
            for (int i = 0; i < rz.Length - 1; i++) IShop(L0, 139f, rz[i], 154f, rz[i + 1], "WGWW", "", "");
            float[] oz = { 42f, 47f, 54f, 58f, 68f, 78f, 86f, 92f };
            for (int i = 0; i < oz.Length - 1; i++) if (i != 2) IShop(L0, 159.5f, oz[i], 165.5f, oz[i + 1], "WWWG", "", "");
            IShop(L0, 167f, 2f, 182f, 29f, "WWWW", "", "parking");
            IShop(L0, 167f, 43f, 182f, 77f, "WWWW", "", "parking");
            // bottom half: Flo + Teknosa on the left, the curving street to the left exit, the entrance hall and the curved block
            IShop(L0, 4f, 72f, 37f, 92f, "GWWW", "Flo", "ayakkabi");
            IShop(L0, 14f, 93f, 40f, 108f, "WGWW", "Teknosa", "tekno");
            iShopIdx++;   // bu birim eskiden listeden isim alirdi: sirayi bozmamak icin atla
            IShop(L0, 45f, 73f, 56f, 86f, "GGWW", "Çiğ Köfteci", "cigkofte");   // Carrefour girisinin tam karsisi
            IShop(L0, 56f, 73f, 63f, 81f, "GWWW", "", "");
            IShop(L0, 63f, 73f, 70f, 81f, "GWWW", "", "");
            IShop(L0, 70f, 73f, 77f, 81f, "GGWW", "", "");
            IShop(L0, 42f, 97f, 55f, 110f, "GWWW", "", "");
            IShop(L0, 55f, 97f, 67f, 110f, "GWWW", "", "");
            IShop(L0, 67f, 98f, 79f, 110f, "GGWW", "", "");
            float[] cx = { 106f, 115f, 124f, 134f, 140f, 147f };
            for (int i = 0; i < cx.Length - 1; i++) IShop(L0, cx[i], 77f, cx[i + 1], 93f, i == 0 ? "GWWG" : "GWWW", "", "");
            IShop(L0, 148f, 80f, 155f, 95f, "WGWW", "", "");
            // Keep the entrance-to-escalator sightline free; the gallery has overhead wayfinding.
        }

        void Floor1()
        {
            const int L1 = 1;
            IShop(L1, 2f, 3.3f, 47f, 26f, "WOOW", "LC Waikiki", "moda");
            IShop(L1, 47f, 3.3f, 61f, 26f, "WWGO", "LC Waikiki", "moda");
            IShop(L1, 2f, 26f, 47f, 38f, "OGWW", "LC Waikiki", "moda");
            IShop(L1, 2f, 38f, 40f, 45.5f, "WGWW", "Marks & Spencer", "moda");
            IShop(L1, 2f, 45.5f, 39f, 53.6f, "WGWW", "Penti", "moda");
            IShop(L1, 2f, 53.6f, 24f, 63.5f, "WWGW", "Lufian", "moda");
            IShop(L1, 24f, 53.6f, 37f, 63.5f, "WGWW", "", "");
            IShop(L1, 61f, 3.3f, 66.6f, 25f, "WWGW", "", "");
            IShop(L1, 66.6f, 3.3f, 71.7f, 25f, "WWGW", "", "");
            IShop(L1, 71.7f, 3.3f, 76.8f, 25f, "WWGW", "", "");
            IShop(L1, 76.8f, 3.3f, 87.7f, 27f, "WWGW", "Sephora", "kozmetik");
            IShop(L1, 87.7f, 3.3f, 108f, 27f, "WWGW", "Zara", "moda");
            IShop(L1, 108f, 3.3f, 119.7f, 27f, "WWGW", "", "");
            IShop(L1, 119.7f, 4f, 127f, 26f, "WWGW", "", "wc");
            IShop(L1, 129f, 3.3f, 135f, 27f, "WWGW", "", "");
            IShop(L1, 135f, 3.3f, 140f, 27f, "WWGW", "", "");
            IShop(L1, 140f, 3.3f, 150.4f, 27f, "WWGW", "Mango", "moda");
            IShop(L1, 150.4f, 3.3f, 166.4f, 27f, "WWGW", "Koton", "moda");
            IShop(L1, 168f, 3.3f, 176f, 27f, "WWGW", "Moc Cafe", "kafe");
            IShop(L1, 176f, 3.3f, 183f, 27f, "WWGW", "", "");
            // ring island + right block
            Island(L1, 47f, 34.3f, 96f, 66f, 8f, null);
            Island(L1, 102.4f, 35f, 152f, 66.6f, 8.5f, null);
            IShop(L1, 159.4f, 35f, 165f, 45f, "WWWG", "", "");
            IShop(L1, 159.4f, 45f, 165f, 52f, "WWWG", "", "");
            IShop(L1, 159.4f, 60f, 166f, 75f, "WWWG", "", "");
            IShop(L1, 168f, 43.6f, 182.7f, 76.5f, "WWWW", "", "parking");
            IShop(L1, 16f, 67f, 26f, 75f, "GWWW", "", "wc");
            // bottom row
            IShop(L1, 2f, 76f, 39.7f, 111f, "GWWW", "Boyner", "moda");
            IShop(L1, 39.7f, 76f, 50.6f, 111f, "GWWW", "Mavi", "moda");
            IShop(L1, 50.6f, 76f, 55.7f, 111f, "GWWW", "", "");
            IShop(L1, 55.7f, 76f, 61.4f, 111f, "GWWW", "", "");
            IShop(L1, 61.4f, 76f, 74.9f, 111f, "GWWW", "H&M", "moda");
            IShop(L1, 92f, 77f, 101f, 82f, "GWWG", "", "kafe");
            IShop(L1, 106f, 76f, 118.4f, 99f, "GWWG", "Gap", "moda");
            float[] bx = { 118.4f, 123.5f, 129.3f, 134.4f, 139.5f, 144.6f, 156.2f, 165.8f };
            for (int i = 0; i < bx.Length - 1; i++) IShop(L1, bx[i], 76f, bx[i + 1], 97f, "GWWW", "", "");
            FloorSign(L1, 85f, 78f, "1. KAT");
        }

        void Floor2()
        {
            const int L2 = 2;
            IShop(L2, 3.8f, 2.8f, 47f, 31.5f, "WOWW", "Nike", "spor");
            IShop(L2, 47f, 2.8f, 59f, 26f, "WWGO", "Nike", "spor");
            IShop(L2, 3.8f, 31.5f, 46f, 44.8f, "WGWW", "", "");
            IShop(L2, 3.8f, 44.8f, 31f, 63.7f, "WWGW", "Armalife", "moda");
            IShop(L2, 31f, 44.8f, 39.5f, 51f, "WGWW", "Elle", "moda");
            IShop(L2, 31f, 51f, 39.5f, 56.7f, "WGWW", "", "");
            IShop(L2, 31f, 56.7f, 39.5f, 63.7f, "WGWW", "", "");
            IShop(L2, 61f, 2.8f, 66f, 24f, "WWGW", "", "");
            IShop(L2, 66f, 2.8f, 71.7f, 24f, "WWGW", "", "");
            IShop(L2, 71.7f, 2.8f, 85f, 25f, "WWGW", "LTB", "moda");
            IShop(L2, 85f, 2.8f, 107.4f, 27.3f, "WWGW", "Zara", "moda");
            IShop(L2, 107.4f, 2.8f, 118.6f, 27.3f, "WWGW", "Stradivarius", "moda");
            IShop(L2, 119.3f, 2.8f, 124.2f, 20f, "WWGW", "", "wc");
            IShop(L2, 128.4f, 6f, 138.2f, 27.3f, "WWGW", "Adidas", "spor");
            IShop(L2, 138.2f, 6f, 148.7f, 27.3f, "WWGW", "", "");
            IShop(L2, 148.7f, 2.8f, 157f, 27.3f, "WWGW", "Manuka", "moda");
            IShop(L2, 157f, 2.8f, 164.8f, 27.3f, "WWGW", "Koton", "moda");
            IShop(L2, 169f, 2f, 183f, 27f, "WWWW", "", "parking");
            IShop(L2, 169f, 40.6f, 183f, 75.6f, "WWWW", "", "parking");
            // ring island (Colin's, Pull&Bear, Efor)
            IShop(L2, 50f, 36f, 58f, 46f, "GWWG", "", "");
            IShop(L2, 58f, 36f, 66.8f, 46f, "GWWW", "", "");
            IShop(L2, 66.8f, 36f, 76.6f, 56.7f, "GWWW", "Colin's", "moda");
            IShop(L2, 76.6f, 36f, 87f, 56.7f, "GWWW", "Pull&Bear", "moda");
            IShop(L2, 87f, 36f, 95.5f, 46f, "GGWW", "", "");
            IShop(L2, 87f, 46f, 95.5f, 56.7f, "WGWW", "", "");
            IShop(L2, 48f, 46f, 66.8f, 57f, "WWWG", "", "");
            IShop(L2, 48f, 57f, 57f, 67.9f, "WWGG", "", "");
            IShop(L2, 57f, 57f, 66.8f, 67.9f, "WWGW", "", "");
            IShop(L2, 66.8f, 56.7f, 76.6f, 67.9f, "WWGW", "Efor", "spor");
            IShop(L2, 76.6f, 56.7f, 87f, 67.9f, "WWGW", "", "");
            IShop(L2, 87f, 56.7f, 95.5f, 67.9f, "WGGW", "", "");
            // right block (Bershka, Lescon)
            IShop(L2, 102.5f, 35.7f, 116.5f, 46f, "GWWG", "", "");
            IShop(L2, 102.5f, 46f, 116.5f, 56f, "WWWG", "", "");
            IShop(L2, 102.5f, 56f, 116.5f, 67.9f, "WWGG", "", "");
            IShop(L2, 116.5f, 35.7f, 132.6f, 52.5f, "GWWW", "Bershka", "moda");
            IShop(L2, 116.5f, 52.5f, 127f, 67.9f, "WWGW", "", "");
            IShop(L2, 127f, 52.5f, 132.6f, 67.9f, "WWGW", "Lescon", "spor");
            IShop(L2, 132.6f, 35.7f, 141f, 46f, "GWWW", "", "");
            IShop(L2, 141f, 35.7f, 150f, 46f, "GGWW", "", "");
            IShop(L2, 132.6f, 46f, 150f, 56f, "WGWW", "", "");
            IShop(L2, 132.6f, 56f, 141f, 67.9f, "WWGW", "", "");
            IShop(L2, 141f, 56f, 150f, 67.9f, "WGGW", "", "");
            IShop(L2, 158.5f, 36f, 165.5f, 44f, "WWWG", "", "");
            IShop(L2, 158.5f, 44f, 165.5f, 52.5f, "WWWG", "", "");
            IShop(L2, 157f, 60f, 165.5f, 76f, "WWWG", "", "");
            IShop(L2, 16f, 68f, 26f, 76f, "GWWW", "", "wc");
            // bottom row (Boyner, Defacto, H&M | Jack Jones, E-Bebek)
            IShop(L2, 3.8f, 76.3f, 45.8f, 111f, "GWWW", "Boyner", "moda");
            IShop(L2, 45.8f, 76.3f, 61.2f, 111f, "GWWW", "Defacto", "moda");
            IShop(L2, 61.2f, 76.3f, 78f, 111f, "GWWW", "H&M", "moda");
            IShop(L2, 92f, 76.3f, 101.8f, 82f, "GWWG", "", "kafe");
            IShop(L2, 106f, 76.3f, 115.8f, 98f, "GWWG", "Jack Jones", "moda");
            IShop(L2, 115.8f, 76.3f, 128.4f, 98f, "GWWW", "", "");
            IShop(L2, 128.4f, 76.3f, 135.4f, 98f, "GWWW", "E-Bebek", "bebek");
            IShop(L2, 135.4f, 76.3f, 145f, 96f, "GWWW", "", "");
            IShop(L2, 145f, 76.3f, 155f, 92f, "GWWW", "", "");
            FloorSign(L2, 85f, 78f, "2. KAT");
        }

        void Floor3()
        {
            const int L3 = 3;
            IShop(L3, 24.3f, 6.4f, 69f, 27.5f, "WWGW", "Play Bowling", "bowling");
            IShop(L3, 69f, 6.4f, 77f, 24f, "WWGW", "", "kafe");
            IShop(L3, 77f, 6.4f, 84f, 24f, "WWGW", "", "");
            IShop(L3, 84f, 6.4f, 93.4f, 24f, "WWGW", "", "oyuncak");
            IShop(L3, 93.4f, 6.4f, 101.6f, 24f, "WWGW", "", "kafe");
            IShop(L3, 104.3f, 6.4f, 111f, 20f, "WWGW", "", "wc");
            IShop(L3, 111f, 6.4f, 116.6f, 25.5f, "WWGW", "", "");
            IShop(L3, 116.6f, 6.4f, 120.6f, 25.5f, "WWGW", "", "");
            IShop(L3, 120.6f, 6.4f, 157.4f, 66.8f, "WWWG", "World Cinezone", "sinema");
            IShop(L3, 24.3f, 27.5f, 40.4f, 55f, "WWGW", "ToysRus", "oyuncak");
            float[] az = { 29f, 35f, 41f, 47f, 53f, 59f, 65f };
            float[] ax = { 52f, 50f, 48f, 46f, 44f, 43f };
            for (int i = 0; i < ax.Length; i++) IShop(L3, 40.4f, az[i], ax[i], az[i + 1], "WGWW", "", i % 2 == 0 ? "oyuncak" : "kafe");
            IShop(L3, 26f, 56f, 36f, 63.5f, "WWGW", "", "wc");
            IShop(L3, 20.7f, 69f, 41f, 82f, "GWWW", "Midpoint", "kafe");
            // central oval
            IShop(L3, 70f, 37f, 86f, 45f, "GWWG", "", "");
            IShop(L3, 86f, 37f, 93f, 45f, "GGWW", "", "");
            IShop(L3, 70f, 45f, 86f, 53f, "WWWG", "", "kafe");
            IShop(L3, 86f, 45f, 93f, 53f, "WGWW", "", "");
            IShop(L3, 70f, 53f, 76f, 64f, "WWGG", "", "");
            IShop(L3, 76f, 53f, 81f, 64f, "WWGW", "", "kafe");
            IShop(L3, 81f, 53f, 86f, 64f, "WWGW", "", "");
            IShop(L3, 86f, 53f, 93f, 64f, "WGGW", "", "");
            float[] rz = { 35f, 42f, 47f, 52f, 58f, 64f };
            for (int i = 0; i < rz.Length - 1; i++) IShop(L3, 110f, rz[i], 120.6f, rz[i + 1], "WWWG", "", "");
            // D&R + Fit City in the curved block; the rest of the south side is an open food court
            IShop(L3, 106f, 80f, 115f, 96f, "GWWW", "Fit City", "spor");
            IShop(L3, 115f, 77f, 165f, 96f, "GWWW", "D&R", "kitap");
            IShop(L3, 169f, 2f, 183f, 27f, "WWWW", "", "parking");
            IShop(L3, 169f, 40.6f, 183f, 75.6f, "WWWW", "", "parking");
            FoodCourt(L3);
            FloorSign(L3, 85f, 78f, "3. KAT • YEMEK & EĞLENCE");
        }

        void FoodCourt(int lv)
        {
            float y = lv * FH + 0.02f;
            string[] stalls = { "Burger", "Döner", "Pizza", "Köfteci", "Tatlı", "Kahve", "Mantı", "Sushi" };
            // kiosks along the south wall
            for (int i = 0; i < stalls.Length; i++)
            {
                float x = i < 6 ? 34f + i * 8.5f : 106f + (i - 6) * 8.5f;
                float front = i < 6 ? 105f : 100.5f;
                IShop(lv, x, front, x + 8f, ZB(x + 8f) - 0.5f, "GWWW", stalls[i], "yemek");
            }
            // oval kiosks + tables
            B.Cyl(stat, W(56f, y + 0.55f, 83f), 3f, 1.1f, mWoodDark, true, null, "Kiosk");
            B.Cyl(stat, W(56f, y + 1.13f, 83f), 3.1f, 0.06f, mStone, false, null, "KioskTop");
            B.Sign(stat, "DONDURMA", W(56f, y + 2.6f, 83f), Vector3.back, 3f, 0.6f, new Color(0.9f, 0.4f, 0.6f), Color.white);
            B.Cyl(stat, W(72f, y + 0.55f, 82f), 4f, 1.1f, mWoodDark, true, null, "Kiosk");
            B.Cyl(stat, W(72f, y + 1.13f, 82f), 4.1f, 0.06f, mStone, false, null, "KioskTop");
            B.Sign(stat, "SIMIT & ÇAY", W(72f, y + 2.6f, 82f), Vector3.back, 3.5f, 0.6f, new Color(0.85f, 0.45f, 0.15f), Color.white);
            var accent = B.Lit(new Color(0.95f, 0.55f, 0.2f), 0.4f);
            for (float x = 46f; x < 102f; x += 4f)
                for (float z = 88f; z < 99f; z += 4f)
                    if (Mathf.Abs(x - 88f) > 4f && !InVoid(lv, x, z)) CafeTable(W(x, y, z), accent);
            for (float x = 42f; x < 106f; x += 10f)
                if (!InVoid(lv + 1, x, 92f))
                    B.Box(stat, W(x, y + FH - 0.55f, 92f), new Vector3(6f, 0.03f, 1f), mLightPanel, false, null, "CourtLight", false);
            PLight(W(60f, y + 4.5f, 92f), 22f, 5f); PLight(W(85f, y + 4.5f, 92f), 22f, 5f);
        }

        void FloorSign(int lv, float x, float z, string text)
        {
            float y = lv * FH;
            B.Box(stat, W(x, y + 1.3f, z), new Vector3(0.12f, 2.6f, 0.12f), mMetal, true, null, "DirPole");
            B.Sign(stat, text, W(x, y + 2.9f, z), Vector3.forward, 4.2f, 0.7f, new Color(0.85f, 0.33f, 0.18f), Color.white);
            B.Sign(stat, text, W(x, y + 2.9f, z), Vector3.back, 4.2f, 0.7f, new Color(0.85f, 0.33f, 0.18f), Color.white);
        }

        // =================================================================== corridors: lights, benches, plants

        void CorridorDressing(int lv)
        {
            float y = lv * FH, ceil = (lv + 1) * FH - SLAB - 0.02f;
            // main corridors (plan rects) shared by every floor; ground floor has its own streets
            var cor = lv == 0
                ? new[] { new Rect(4f, 67f, 160f, 5f), new Rect(154f, 31f, 5.5f, 60f), new Rect(80f, 82f, 20f, 28f), new Rect(40f, 86f, 40f, 10f) }
                : lv == 3
                ? new[] { new Rect(24f, 66f, 96f, 10f), new Rect(55f, 27.5f, 55f, 9f), new Rect(94f, 36f, 16f, 30f), new Rect(52f, 36f, 18f, 30f) }
                : new[] { new Rect(4f, 68f, 154f, 8f), new Rect(56f, 27f, 103f, 8f), new Rect(152f, 27f, 6.5f, 49f), new Rect(96f, 35f, 6f, 32f), new Rect(38f, 36f, 9f, 32f), new Rect(80.8f, 76f, 11f, 30f) };
            foreach (var c in cor)
            {
                bool alongX = c.width > c.height;
                float len = alongX ? c.width : c.height;
                for (float s = 3f; s < len - 2f; s += 6f)
                {
                    float x = alongX ? c.x + s : c.x + c.width / 2, z = alongX ? c.y + c.height / 2 : c.y + s;
                    if (InVoid(lv + 1, x, z)) continue;
                    B.Box(stat, W(x, ceil, z), alongX ? new Vector3(3f, 0.03f, 0.6f) : new Vector3(0.6f, 0.03f, 3f), mLightPanel, false, null, "CeilingLight", false);
                }
                for (float s = 9f; s < len - 4f; s += 18f)
                {
                    float x = alongX ? c.x + s : c.x + c.width / 2, z = alongX ? c.y + c.height / 2 : c.y + s;
                    if (InVoid(lv + 1, x, z)) continue;
                    PLight(W(x, ceil - 0.6f, z), 16f, 6f);
                }
            }
            // benches + planters along the long corridor edges (clear of voids)
            if (lv != 3)
                for (float x = 30f; x < 150f; x += 22f)
                {
                    float z = lv == 0 ? 71f : 75f;
                    if (InVoid(lv, x, z) || InVoid(lv, x, z - 1.5f) || (lv == 0 && x > 108f && x < 130f)) continue;
                    Planter(stat, W(x, y, z), 0.9f);
                    Bench(stat, W(x + 3f, y, z), Quaternion.identity);
                }
            B.Sign(stat, "MARMARA FORUM  •  " + FloorName[lv].ToUpper(), W(140f, y + 3.6f, lv == 0 ? 67.2f : 68.2f), Vector3.back, 7f, 0.8f, new Color(0.12f, 0.13f, 0.16f), new Color(0.95f, 0.55f, 0.2f));
        }

        bool InVoid(int lv, float x, float z)
        {
            foreach (var v in voids[lv]) if (x > v.x0 - 1.5f && x < v.x1 + 1.5f && z > v.z0 - 1.5f && z < v.z1 + 1.5f) return true;
            return false;
        }

        // =================================================================== entrance + people

        void InteriorEntrance()
        {
            // sliding doors in the south wall, a small vestibule outside them that leads back out to the avenue
            float zDoor = ZB(88f);
            var doors = new GameObject("InteriorDoors").transform;
            doors.SetParent(dyn, false);
            doors.position = W(88f, 0f, zDoor);
            var glass = B.Glass(new Color(0.7f, 0.85f, 0.95f), 0.3f);
            Transform Panel(float x)
            {
                var p = new GameObject("DoorPanel").transform;
                p.SetParent(doors, false); p.localPosition = new Vector3(x, 0, 0);
                B.Box(p, new Vector3(0, 2.25f, 0), new Vector3(3.95f, 4.4f, 0.05f), glass, false, null, "DoorGlass", false);
                B.Box(p, new Vector3(-1.95f, 2.25f, 0), new Vector3(0.08f, 4.4f, 0.1f), mMetal, false);
                B.Box(p, new Vector3(1.95f, 2.25f, 0), new Vector3(0.08f, 4.4f, 0.1f), mMetal, false);
                return p;
            }
            var sd = doors.gameObject.AddComponent<SlidingDoor>();
            sd.left = Panel(-2f); sd.right = Panel(2f);
            sd.leftClosed = new Vector3(-2f, 0, 0); sd.rightClosed = new Vector3(2f, 0, 0);
            sd.openOffset = new Vector3(3.8f, 0, 0);
            B.Sign(stat, "ÇIKIŞ  •  İSMAİL EREZ BLV.", W(88f, 5.2f, zDoor - 0.35f), Vector3.forward, 7f, 0.7f, new Color(0.1f, 0.5f, 0.2f), Color.white);
            // vestibule box outside the doors
            float vz0 = zDoor + 0.3f, vz1 = zDoor + 7f;
            B.Box(stat, W(88f, -0.1f, (vz0 + vz1) / 2), new Vector3(10f, 0.2f, vz1 - vz0), mPaving, true, null, "VestibuleFloor");
            B.Box(stat, W(88f, 4.8f, (vz0 + vz1) / 2), new Vector3(10f, 0.3f, vz1 - vz0), iCeil, true, null, "VestibuleCeiling");
            B.Box(stat, W(83f, 2.4f, (vz0 + vz1) / 2), new Vector3(0.3f, 4.8f, vz1 - vz0), iWall, true, null, "VestibuleWall");
            B.Box(stat, W(93f, 2.4f, (vz0 + vz1) / 2), new Vector3(0.3f, 4.8f, vz1 - vz0), iWall, true, null, "VestibuleWall");
            B.Box(stat, W(88f, 2.4f, vz1), new Vector3(10f, 4.8f, 0.3f), B.Unlit(new Color(0.85f, 0.92f, 1f)), true, null, "Daylight");
            PLight(W(88f, 4f, (vz0 + vz1) / 2), 10f, 4f);

            var exit = new GameObject("ExitPortal").AddComponent<MallPortal>();
            exit.transform.SetParent(dyn, false);
            exit.area = new Bounds(W(88f, 1.5f, zDoor + 4.5f), new Vector3(9.5f, 4f, 3f));
            exit.target = new Vector3(EX, 0.25f, R + 3.5f); exit.targetYaw = 0f;

            // entrance hall: directory boards
            foreach (var (x, z) in new[] { (83f, 104f), (97f, 104f) })
            {
                B.Box(stat, W(x, 1.25f, z), new Vector3(1.6f, 2.5f, 0.3f), mDark, true, null, "Directory");
                B.Sign(stat, "KAT PLANI\n0 Carrefour • Flo • Teknosa\n1 LC Waikiki • Zara • Boyner\n2 Nike • Bershka • H&M\n3 Sinema • Bowling • D&R", W(x, 1.6f, z - 0.17f), Vector3.forward, 1.5f, 2f, new Color(0.95f, 0.95f, 0.95f), new Color(0.1f, 0.1f, 0.12f), false, 16);
            }
            PLight(W(88f, 4.8f, 104f), 18f, 6f);
        }

        void InteriorPeople()
        {
            var areas = new List<(Rect r, float y, int n)>
            {
                (WRect(8f, 67.6f, 150f, 68.8f), 0.02f, 8), (WRect(78f, 73.6f, 150f, 76.5f), 0.02f, 6), (WRect(90f, 84f, 99f, 100f), 0.02f, 5),
                (WRect(27f, 74.2f, 156f, 75.6f), FH, 8), (WRect(56f, 33f, 150f, 34.3f), FH, 6),
                (WRect(27f, 74.2f, 156f, 75.6f), 2 * FH, 8), (WRect(48f, 33.2f, 150f, 35.4f), 2 * FH, 6), (WRect(150.5f, 34f, 157.5f, 66f), 2 * FH, 3),
                (WRect(42f, 74.2f, 118f, 76f), 3 * FH, 6), (WRect(46f, 86f, 78f, 99f), 3 * FH, 8),
            };
            foreach (var a in areas)
                for (int i = 0; i < a.n; i++) Person(a.r, a.y);
        }
    }
}

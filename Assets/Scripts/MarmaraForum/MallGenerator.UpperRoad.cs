using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Ismail Erez Blv.'nin yukarisi (Street View, Agu 2025): yokus otopark girisinden sonra yatisir, iki kol seyrek agacli refujle
    /// duz devam eder. Sol tarafta bitisik apartman sirasi (altlari dukkan), sag tarafta AVM'nin gri arka binasi, calilar, agaclar ve
    /// bayraklar. Yan yolun kendi trafigi ve isigi da burada. Rnd() kullanmaz.
    /// </summary>
    public partial class MallGenerator
    {
        const float StopZ = 30f;      // inen kolun dur cizgisi

        void BuildUpperRoad(Material grass, Material stone, Material bollard)
        {
            float V(float z) => Hill(L, z);

            // ---- sag taraf: kaldirimin arkasinda cimen; AVM arkasindaki eski dolgu z=-150'den yukari devam eder
            HillGrid("UpperLawn", L, SX1 - 4.5f, HillZ0, -150f, 0.13f, grass, 0.1f, (x, z) => z < JnZ0 && z > JnZ1);   // Colak Ibrahim Sk. agzi acik
            var sk = new SideMesh();
            const float k = 1.6f;   // yamac egimi
            float x0 = L + 0.3f, x1 = HillX1 - 0.2f, he = V(HillZ0) + 0.1f;
            for (float z = -150f; z > HillZ0; z -= 5f)
            {
                float z1 = Mathf.Max(z - 5f, HillZ0), ya = V(z) + 0.12f, yb = V(z1) + 0.12f;
                sk.Quad(new Vector3(x0, ya, z), new Vector3(x0, yb, z1), new Vector3(x0 - ya * k, 0f, z), new Vector3(x0 - yb * k, 0f, z1), false);
            }
            // arka uc: yol tepede agaclarin arasinda biter, arkasi cimen yamac
            float zf = HillZ0 - he * k;
            sk.Quad(new Vector3(x0, he, HillZ0), new Vector3(x1, he, HillZ0), new Vector3(x0, 0f, zf), new Vector3(x1, 0f, zf), true);
            sk.Tri(new Vector3(x0, he, HillZ0), new Vector3(x0, 0f, zf), new Vector3(x0 - he * k, 0f, HillZ0));
            sk.Tri(new Vector3(x1, he, HillZ0), new Vector3(x1 + he * k, 0f, HillZ0), new Vector3(x1, 0f, zf));
            sk.Build(stat, "UpperSkirt", grass, 0.1f);
            var cap = new SideMesh(); float hn = V(-150f) + 0.12f;
            cap.Tri(new Vector3(x0, 0f, -150f), new Vector3(x0 - hn * k, 0f, -150f), new Vector3(x0, hn, -150f));
            cap.Build(stat, "UpperSkirtEnd", stone, 0.1f);
            B.Box(stat, new Vector3((L + HillX1) / 2, he + 0.45f, HillZ0 + 0.2f), new Vector3(HillX1 - L, 1.1f, 0.4f), stone, true, null, "UpperEndWall");

            var bark = B.Lit(Color.white, 0.03f, 0, Tex.Noise("pinebark", new Color(0.3f, 0.2f, 0.14f), 0.2f, 64, 62));
            var needle = B.Lit(Color.white, 0.03f, 0, Tex.Noise("pineleaf", new Color(0.13f, 0.25f, 0.1f), 0.3f, 128, 63), new Vector2(3f, 3f));
            for (float x = L + 4f; x < HillX1 - 3f; x += 5.5f)   // yolun sonunu kapatan agaclar (yamacin ustunde); arkasinda adliye
            {
                float dz = 2.5f + Hash2(x, 21f) * 4f;
                Pine(new Vector3(x, he - dz / k, HillZ0 - dz), 1.15f + Hash2(x, 22f) * 0.5f, x, bark, needle);
            }

            BuildGreyWing(bark, needle);
        }

        /// <summary>Sag tarafta AVM'nin gri panel cepheli arka binasi, onunde cali cit, agaclar ve bayrak direkleri.</summary>
        void BuildGreyWing(Material bark, Material needle)
        {
            const float x0 = L - 0.4f, x1 = 92f, z0 = -145f, z1 = EWZ0 + 0.3f;   // kirmizi arka binaya bitisik; arka uc OSM/uydu: AVM cephesi z=-145'te biter, sonrasi park
            var panel = B.Lit(new Color(0.6f, 0.62f, 0.64f), 0.3f, 0.1f); var seam = B.Lit(new Color(0.45f, 0.47f, 0.5f), 0.3f, 0.1f);
            var light = B.Lit(new Color(0.78f, 0.8f, 0.82f), 0.3f, 0.1f); var red = B.Lit(new Color(0.45f, 0.13f, 0.1f), 0.2f);
            float top = Hill(L, z0) + 10.5f, b = 10f;
            B.Box(stat, new Vector3((x0 + x1) / 2, (top + b) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, top - b, z1 - z0), panel, true, null, "GreyWing");
            for (float z = z1 - 6f; z > z0 + 2f; z -= 6f)
                B.Box(stat, new Vector3(x1 + 0.02f, (top + b) / 2, z), new Vector3(0.06f, top - b - 0.4f, 0.12f), seam, false, null, "GreySeam", false);
            foreach (float y in new[] { top - 0.5f, top - 4.2f })
                B.Box(stat, new Vector3(x1 + 0.06f, y, (z0 + z1) / 2), new Vector3(0.16f, y > top - 1f ? 1f : 0.35f, z1 - z0 + 0.2f), light, false, null, "GreyBand", false);
            B.Box(stat, new Vector3(x1 - 3f, (top + b) / 2 + 0.6f, z1 - 6f), new Vector3(6.6f, top - b + 1.2f, 12f), red, true, null, "GreyWingTower");
            for (float z = z1 - 24f; z > z0 + 8f; z -= 24f)   // catida havalandirma
                B.Box(stat, new Vector3(x1 - 8f, top + 0.9f, z), new Vector3(4f, 1.8f, 6f), seam, false, null, "RoofHVAC");
            for (float z = z1 - 1f; z > BayZ0 + 6f; z -= 3f)   // cebin arkasinda duvar ve tel cit var
            {
                float h = Hash2(z, 31f);
                B.Sphere(stat, new Vector3(97.6f + Hash2(z, 32f) * 0.8f, Hill(L, z) + 0.7f, z), new Vector3(2f, 1.7f + h * 0.7f, 3.6f), mHedge, false, "UpperHedge");
            }
            for (float z = -92f; z > BayZ0 + 4f; z -= 13f)
                Pine(new Vector3(95.2f, Hill(L, z), z + Hash2(z, 33f) * 4f), 0.85f + Hash2(z, 34f) * 0.35f, z + 900f, bark, needle);
            var trFlag = B.DoubleSided(B.Lit(Color.white, 0.2f, 0, Tex.TurkishFlag())); var plain = B.DoubleSided(B.Lit(new Color(0.93f, 0.94f, 0.95f), 0.2f));
            for (int i = 0; i < 4; i++)
            {
                float z = -84f - i * 4f, y = Hill(L, z);
                B.Cyl(stat, new Vector3(99.4f, y + 5f, z), 0.06f, 10f, mMetal, true, null, "FlagPole");
                B.Box(stat, new Vector3(99.4f, y + 9f, z - 1.25f), new Vector3(0.02f, 1.5f, 2.3f), i == 0 ? trFlag : plain, false, null, "Flag", false);
            }
        }

        /// <summary>Guney kaldirimindaki apartman: cephe rengi, dikey seritler, cikmali balkonlar, istenirse zeminde dukkanlar. z ust (dogu) ucu.</summary>
        void AptBlock(int n, float z, float w, int floors, float xf, float depth, Color wallCol, Color accent, bool shopsOn)
        {
            var brick = B.Lit(accent, 0.15f); var glass = B.Lit(new Color(0.16f, 0.2f, 0.24f), 0.8f, 0.2f);
            var frame = B.Lit(new Color(0.9f, 0.9f, 0.88f), 0.3f); var rail = B.Lit(new Color(0.25f, 0.27f, 0.3f), 0.4f, 0.4f);
            var signs = new[] { new Color(0.1f, 0.42f, 0.72f), new Color(0.75f, 0.13f, 0.12f), new Color(0.12f, 0.45f, 0.25f), new Color(0.9f, 0.62f, 0.1f), new Color(0.25f, 0.25f, 0.3f) };
            var names = new[] { "MARKET", "ECZANE", "KUAFÖR", "BÜFE", "EMLAK", "FIRIN", "TERZİ", "KIRTASİYE", "ELEKTRİK", "ÇİÇEKÇİ" };
            const float fh = 3f, gh = 3.6f;
            {
                int bays = Mathf.RoundToInt(w / 3.75f);
                float zc = z - w / 2, lo = Hill(L, z), y0 = Hill(L, z - w) + 0.15f, top = y0 + gh + floors * fh, set = Hash2(n, 43f) * 0.8f, x = xf + set;
                var wall = B.Lit(wallCol, 0.1f);
                var front = B.Lit(wallCol, 0.2f, 0, Tex.Apartment(), new Vector2(bays, floors));
                // govde; ustte pencereli kat bolumu, altta dukkan
                B.Box(stat, new Vector3(x + depth / 2 + 0.3f, (lo - 3f + top) / 2, zc), new Vector3(depth, top - lo + 3f, w), wall, true, null, "RowApt");
                B.Box(stat, new Vector3(x + depth / 2, y0 + gh + floors * fh / 2, zc), new Vector3(depth + 0.7f, floors * fh, w - 0.1f), front, true, null, "RowAptFloors");
                B.Box(stat, new Vector3(x + depth / 2, top + 0.45f, zc), new Vector3(depth + 1.3f, 0.9f, w + 0.02f), brick, false, null, "RowAptRoof");
                foreach (float s in new[] { -1f, 1f })   // iki yanda dikey kiremit serit
                    B.Box(stat, new Vector3(x - 0.45f, y0 + gh + floors * fh / 2, zc + s * (w / 2 - 0.45f)), new Vector3(0.3f, floors * fh, 0.9f), brick, false, null, "RowAptStrip", false);
                // cikmalar: ortadaki iki bolme disari tasar, camli balkon
                float bw = w / bays;
                for (int b = 1; b < bays - 1; b++)
                {
                    if ((b + n) % 2 == 0) continue;
                    float bz = z - (b + 0.5f) * bw;
                    for (int f = 0; f < floors; f++)
                    {
                        float fy = y0 + gh + f * fh;
                        bool open = Hash2(n * 17 + b, f) < 0.35f;
                        B.Box(stat, new Vector3(x - 0.75f, fy + 0.1f, bz), new Vector3(1.2f, 0.2f, bw - 0.4f), frame, false, null, "RowBalcony", false);
                        B.Box(stat, new Vector3(x - (open ? 1.32f : 0.75f), fy + 0.6f, bz), new Vector3(open ? 0.05f : 1.15f, 0.9f, bw - 0.45f), open ? rail : wall, false, null, "RowBalconyRail", false);
                        if (!open) B.Box(stat, new Vector3(x - 0.72f, fy + 1.75f, bz), new Vector3(1.1f, 1.45f, bw - 0.55f), glass, false, null, "RowBalconyGlass", false);
                    }
                }
                // dukkanlar
                int shops = w > 16f ? 3 : 2; float sw = w / shops;
                for (int i = 0; i < shops && shopsOn; i++)
                {
                    float sz = z - (i + 0.5f) * sw, sy = Hill(L, sz + sw / 2) + 0.15f; int h = n * 3 + i; var sc = signs[(int)(Hash2(h, 44f) * 4.99f)];
                    B.Box(stat, new Vector3(x + 0.27f, (sy + y0 + 2.5f) / 2, sz), new Vector3(0.12f, y0 + 2.5f - sy, sw - 0.7f), glass, false, null, "ShopGlass", false);
                    B.Box(stat, new Vector3(x + 0.05f, y0 + 3f, sz), new Vector3(0.5f, 0.85f, sw - 0.3f), B.Lit(sc, 0.35f), false, null, "ShopSign", false);
                    B.Sign(stat, names[(int)(Hash2(h, 45f) * 9.99f)], new Vector3(x - 0.215f, y0 + 3f, sz), Vector3.left, sw - 1.2f, 0.6f, new Color(0, 0, 0, 0), Color.white, true, 40);
                }
            }
        }

        // =================================================================== yan yolun trafigi

        /// <summary>Inen kolun agzindaki isik ve Ismail Erez'de dolasan arabalar: caddeden donup yukari cikar, tepede doner, inip isikta
        /// bekler ve caddeye katilir; bir kismi U donusunden tekrar yukari cikar. Hepsi ortak saatle surulur (AvenueCar).</summary>
        void BuildSideTraffic()
        {
            // ---- isik: ucgen adada kollu direk (kol iki seridin ustunde), sag kaldirimda kisa direk; lambalar yokustan inenlere bakar
            var holder = new GameObject("SideSignal").transform; holder.SetParent(stat, false);
            var keep = stat; stat = holder;
            float ix = DnL(35.5f) + LaneW - 1.1f, kx = DnR(34f) + 0.9f;
            var toHill = Quaternion.Euler(0, 90f, 0);   // yerel +z = dunya +x, yerel +x = dunya -z
            var inv = Quaternion.Inverse(toHill);
            TrafficLight(inv * new Vector3(ix, Hill(L, 35.5f) + 0.22f, 35.5f), 1f, 1f, true, false, 8f);
            TrafficLight(inv * new Vector3(kx, Hill(L, 34f) + 0.15f, 34f), 1f, 1f, true, false, 0f);
            stat = keep;
            holder.rotation = toHill;

            if (Outbreak.Enabled && !Outbreak.Traffic) return;
            float Y(float z) => Hill(L, z) + 0.04f;
            const float zTop = HillZ0 + 3f;
            CarRoute Through(float lane, float down, float cruise)
            {
                float R1 = lane, xu = L + R1, R2 = DnCX - down;
                var r = new CarRoute { laneZ = lane, cruise = cruise, upLight = -165f, downLight = -188f };
                r.Add(new Vector3(-320f, 0.04f, lane)); r.Add(new Vector3(L, 0.04f, lane));
                for (float a = 87f; a > 0.1f; a -= 3f) { float z = R1 * Mathf.Sin(a * Mathf.Deg2Rad); r.Add(new Vector3(L + R1 * Mathf.Cos(a * Mathf.Deg2Rad), Y(z), z), 8f); }
                for (float z = 0f; z > zTop; z -= 5f) r.Add(new Vector3(xu, Y(z), z));
                r.Add(new Vector3(xu, Y(zTop), zTop));
                r.Hide(28f);   // tepede gozden uzakta doner
                for (float z = zTop; z < DnCZ; z += 5f) r.Add(new Vector3(down + DnShift(z), Y(z), z));
                r.stopZ = StopZ;
                for (float a = 180f; a > 90.1f; a -= 4f)
                {
                    float z = DnCZ + R2 * Mathf.Sin(a * Mathf.Deg2Rad);
                    r.Add(new Vector3(DnCX + R2 * Mathf.Cos(a * Mathf.Deg2Rad), Y(z), z), 6.5f);
                }
                r.Add(new Vector3(DnCX, 0.04f, lane)); r.Add(new Vector3(320f, 0.04f, lane));
                r.mergeX = DnCX;
                r.Finish(); return r;
            }
            CarRoute Turn()
            {
                var r = new CarRoute { laneZ = float.NaN, cruise = 10f, upLight = -165f, downLight = -188f };
                float xd = DnL(0f) + 1.95f, xt = DnL(UtZ) + 1.95f, rx = (xt - 112.9f) / 2, cx = xt - rx;
                for (float z = zTop; z < -0.1f; z += 5f) r.Add(new Vector3(xd + DnShift(z), Y(z), z));
                for (float z = 0f; z < UtZ - 0.1f; z += 2f) r.Add(new Vector3(Mathf.Lerp(xd, xt, z / UtZ), Y(z), z), 6f);
                for (float a = 0f; a < 180.1f; a += 10f)
                {
                    float z = UtZ + 6.5f * Mathf.Sin(a * Mathf.Deg2Rad);
                    r.Add(new Vector3(cx + rx * Mathf.Cos(a * Mathf.Deg2Rad), Y(z), z), 4.2f);
                }
                for (float z = UtZ - 4f; z > zTop; z -= 5f) r.Add(new Vector3(112.9f, Y(z), z));
                r.Add(new Vector3(112.9f, Y(zTop), zTop));
                r.Hide(28f); r.Finish(); return r;
            }
            var a1 = Through(AV0 + 1.66f, 132.14f, 10.5f); var a2 = Through(AV0 + 4.99f, DnCX - (AV0 + 4.99f - DnCZ), 11.5f); var ut = Turn();
            var paints = new[] { new Color(0.93f, 0.94f, 0.95f), new Color(0.35f, 0.37f, 0.4f), new Color(0.6f, 0.12f, 0.1f), new Color(0.12f, 0.2f, 0.4f) };
            int keepIdx = carModelIdx, k = 0;
            foreach (var (route, at) in new[] { (a1, 0.05f), (a1, 0.42f), (a1, 0.66f), (a1, 0.85f), (a2, 0.22f), (a2, 0.5f), (a2, 0.74f), (ut, 0.1f), (ut, 0.45f), (ut, 0.8f), (a1, 0.55f), (a1, 0.75f), (a2, 0.4f), (a2, 0.62f), (ut, 0.28f), (ut, 0.62f) })
            {
                carModelIdx = 3 + k * 5 % 7 + k;
                float s = route.Total * at;
                route.Sample(s, out var p, out var dir, out _);
                var car = Hatchback(dyn, p, Quaternion.LookRotation(dir).eulerAngles.y, paints[k % paints.Length]);
                LootSpots.All.RemoveAt(LootSpots.All.Count - 1);   // hareket eden araba: yaninda esya noktasi olmasin
                var ac = car.gameObject.AddComponent<AvenueCar>();
                ac.route = route; ac.startS = s; ac.dir = 0f; ac.maxSpeed = route.cruise + (k % 3) * 0.7f; ac.crossingX = EX;
                k++;
            }
            carModelIdx = keepIdx;
        }
    }

    /// <summary>Bir arabanin izledigi kapali yol: noktalar, yerel hiz siniri ve gozden uzakta gecilen bolum.</summary>
    public class CarRoute
    {
        readonly List<Vector3> p = new List<Vector3>(); readonly List<float> cum = new List<float>(), lim = new List<float>(); readonly List<bool> hid = new List<bool>();
        public float laneZ, cruise = 11f, stopZ = float.NaN, mergeX, upLight = float.NaN, downLight = float.NaN;
        /// <summary>Colak Ibrahim / Firin Sk. kavsagindaki dur cizgileri (yol uzerindeki yerleri); caddenin isigiyla ayni anda yanar.</summary>
        public readonly List<float> Lights = new List<float>();
        public float Total { get; private set; }
        /// <summary>Yan yoldaki dur cizgisinin yol uzerindeki yeri (yoksa NaN).</summary>
        public float StopS { get; private set; } = float.NaN;

        public void Add(Vector3 q, float limit = 99f)
        {
            if (p.Count > 0 && (q - p[p.Count - 1]).sqrMagnitude < 0.01f) return;
            float s = p.Count == 0 ? 0f : cum[cum.Count - 1] + (hid[hid.Count - 1] ? gap : (q - p[p.Count - 1]).magnitude);
            if (!float.IsNaN(stopZ) && float.IsNaN(StopS) && q.z >= stopZ && p.Count > 0)
                StopS = Mathf.Lerp(cum[cum.Count - 1], s, Mathf.InverseLerp(p[p.Count - 1].z, q.z, stopZ));
            if (p.Count > 0 && !hid[hid.Count - 1])
            {
                float pz = p[p.Count - 1].z;
                if (pz > upLight && q.z <= upLight) Lights.Add(Mathf.Lerp(cum[cum.Count - 1], s, Mathf.InverseLerp(pz, q.z, upLight)));
                if (pz < downLight && q.z >= downLight) Lights.Add(Mathf.Lerp(cum[cum.Count - 1], s, Mathf.InverseLerp(pz, q.z, downLight)));
            }
            p.Add(q); cum.Add(s); lim.Add(limit); hid.Add(false);
        }
        float gap;
        /// <summary>Son noktadan sonrakine kadar araba gorunmez (len metre).</summary>
        public void Hide(float len) { gap = len; hid[hid.Count - 1] = true; }
        public void Finish() => Total = cum[cum.Count - 1] + (hid[hid.Count - 1] ? gap : 0f);

        int Seg(float s)
        {
            int a = 0, b = cum.Count - 1;
            while (b - a > 1) { int m = (a + b) / 2; if (cum[m] <= s) a = m; else b = m; }
            return hid[cum.Count - 1] && s >= cum[cum.Count - 1] ? cum.Count - 1 : a;
        }

        public void Sample(float s, out Vector3 pos, out Vector3 dir, out bool hidden)
        {
            s = Mathf.Repeat(s, Total);
            int i = Seg(s); hidden = hid[i];
            if (i == cum.Count - 1) { pos = p[i]; dir = (p[i] - p[i - 1]).normalized; return; }
            float k = Mathf.InverseLerp(cum[i], cum[i + 1], s);
            pos = hidden ? p[i] : Vector3.Lerp(p[i], p[i + 1], k);
            // yon: komsu parcalarin yonleri arasinda yumusak gecis
            Vector3 D(int j) => j < 0 || j >= p.Count - 1 || hid[j] ? Vector3.zero : (p[j + 1] - p[j]).normalized;
            var d = D(i); if (hidden) { dir = i > 0 ? D(i - 1) : Vector3.forward; return; }
            float len = cum[i + 1] - cum[i], u = k * len, w = Mathf.Min(2.5f, len / 2);
            if (u < w) { var q = D(i - 1); if (q != Vector3.zero) d = Vector3.Lerp((q + d) / 2, d, u / w); }
            else if (len - u < w) { var q = D(i + 1); if (q != Vector3.zero) d = Vector3.Lerp((q + d) / 2, d, (len - u) / w); }
            dir = d.normalized;
        }

        /// <summary>Virajlara yavaslayarak gir: ilerideki sinirlara gore izin verilen hiz.</summary>
        public float Limit(float s)
        {
            s = Mathf.Repeat(s, Total); int i = Seg(s); float v = lim[i];
            for (int j = i + 1; j < p.Count && cum[j] - s < 25f; j++)
                if (lim[j] < 90f) v = Mathf.Min(v, Mathf.Sqrt(lim[j] * lim[j] + 5f * (cum[j] - s)));
            return v;
        }
    }
}

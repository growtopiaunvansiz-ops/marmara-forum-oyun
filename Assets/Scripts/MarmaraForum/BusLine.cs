using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// 93T otobus hatti (Fikret Yuzatli guzergahi): yerde bir cizgi dizisi (x,z). Otobus bu cizgi boyunca, bastan
    /// itibaren gidilen mesafeye (s) gore ilerler. Hat MallGenerator.BuildBusLine'da kurulur.
    /// </summary>
    public class BusLine
    {
        readonly Vector3[] p;
        readonly float[] cum;
        public float Length => cum[cum.Length - 1];

        public BusLine(List<Vector2> pts)
        {
            var l = new List<Vector3>();
            foreach (var q in pts)
            {
                var v = new Vector3(q.x, 0, q.y);
                if (l.Count == 0 || (v - l[l.Count - 1]).sqrMagnitude > 0.04f) l.Add(v);   // cok yakin noktalari ele
            }
            p = l.ToArray();
            cum = new float[p.Length];
            for (int i = 1; i < p.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(p[i - 1], p[i]);
        }

        /// <summary>Hattin basindan s metre sonraki nokta.</summary>
        public Vector3 Sample(float s)
        {
            s = Mathf.Clamp(s, 0f, Length);
            int i = System.Array.BinarySearch(cum, s);
            if (i < 0) i = ~i - 1;
            i = Mathf.Clamp(i, 0, p.Length - 2);
            float seg = cum[i + 1] - cum[i];
            return Vector3.Lerp(p[i], p[i + 1], seg > 1e-4f ? (s - cum[i]) / seg : 0f);
        }

        /// <summary>Bir noktaya hattin en yakin yerinin s'i (duraklarin yerini bulmak icin).</summary>
        public float Nearest(Vector3 w)
        {
            w.y = 0;
            float best = float.MaxValue, bs = 0;
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 a = p[i], d = p[i + 1] - a;
                float len2 = d.sqrMagnitude;
                if (len2 < 1e-6f) continue;
                float k = Mathf.Clamp01(Vector3.Dot(w - a, d) / len2);
                float dist = (a + d * k - w).sqrMagnitude;
                if (dist < best) { best = dist; bs = cum[i] + k * Mathf.Sqrt(len2); }
            }
            return bs;
        }
    }

    /// <summary>
    /// 93T filosu: otobusleri ORTAK AG SAATINE (NetGame.Clock) gore, sabit adimlarla (0.02 sn) surer. Otobusler sadece
    /// hatta, isiklara (saate bagli) ve birbirlerine bakar; arabalara bakmaz (cadde kenarindaki serit otobuse ayrilmis).
    /// Boylece her bilgisayar ayni anda otobusu ayni yerde gorur, aga hic veri gitmez; oyuncu otobuse binerse diger
    /// oyuncular onu da otobusun icinde gorur. Oyuna sonradan katilan, saati yakalayana kadar hizlica ileri sarar.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // otobusler oyuncudan once hareket etsin: icindeki oyuncu ayni karede tasinir
    public class BusFleet : MonoBehaviour
    {
        const float Dt = 0.02f;
        public readonly List<RouteBus> buses = new List<RouteBus>();
        /// <summary>Tirlar (RouteTruck.cs): otobuslerle ayni adimda surulur (otobusler onlerindeki tire bakar).</summary>
        public readonly List<RouteTruck> trucks = new List<RouteTruck>();
        double simT;

        void Update()
        {
            double target = NetGame.Clock;
            if (target < simT - 1.0) ResetAll();   // saat geri gitti (or. oyun kuruldu, sunucu saati 0'dan basladi)
            int n = 0;
            while (simT + Dt <= target)
            {
                bool live = target - simT < 0.5;   // ileri sararken durak gorsellerini (yolcu yurumesi) tetikleme
                foreach (var b in buses) b.Step(Dt, simT, live, buses, trucks);
                foreach (var tr in trucks) tr.Step(Dt, simT, buses, trucks);
                simT += Dt;
                if (++n > 600000) { simT = target; break; }
            }
            float ahead = (float)(target - simT);
            foreach (var b in buses) b.Present(ahead);
            foreach (var tr in trucks) tr.Present(ahead);
            Physics.SyncTransforms();   // icerideki oyuncunun carpisma kontrolu otobusun yeni yerini gorsun
        }

        void ResetAll()
        {
            simT = 0;
            foreach (var b in buses) b.ResetState();
            foreach (var tr in trucks) tr.ResetState();
        }
    }

    /// <summary>
    /// Hat boyunca giden 93T: virajlarda yavaslar, duraklarda kapilarini acip bekler (yolcu alir / indirir), caddede
    /// kirmizi isikta durur. Hattin sonunda (caddenin bati ucu) hattin basina doner. Ici bos: oyuncular kapidan binip
    /// icinde dolasabilir, otobus onlari da tasir (PlayerController.RideBus).
    /// </summary>
    public class RouteBus : RoadVehicle
    {
        public static readonly List<RouteBus> Buses = new List<RouteBus>();
        public BusLine line;
        public float s, s0;
        /// <summary>Bu z'nin altinda -x yonunde giderken caddedeki trafik isiklarina uyar.</summary>
        public float avenueZ;
        public BusStopPoint[] stops = new BusStopPoint[0];
        /// <summary>Otobusteki (yapay) yolcu sayisi: binenler artirir, inis duraginda inerler.</summary>
        public int Onboard;

        readonly HashSet<BusStopPoint> served = new HashSet<BusStopPoint>();
        BusStopPoint at;
        float dwell, doorT;
        Vector3 prevPos; Quaternion prevRot = Quaternion.identity;
        bool hasPrev;
        readonly List<(Transform t, Vector3 closed, float slide)> doors = new List<(Transform, Vector3, float)>();

        // otobus modelinin onu yerel -x'te, kapilar +z (kaldirim) tarafinda
        public const float FrontDoorX = -4.4f, RearDoorX = 1.6f;
        public Vector3 FrontDoor => transform.TransformPoint(new Vector3(FrontDoorX, 0f, 1.25f));
        public Vector3 RearDoor => transform.TransformPoint(new Vector3(RearDoorX, 0f, 1.25f));
        public bool DoorsOpen => doorT > 0.6f;

        protected override void OnEnable() { base.OnEnable(); Buses.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Buses.Remove(this); }

        void Awake()
        {
            halfLen = 6f; halfWid = 1.25f; longX = true; dir = 0f;   // dir 0: caddedeki arabalar otobusu kendi seritlerinde saymaz
            FindWheels();
            foreach (Transform c in transform)
                if (c.name == "DoorPanel")
                {
                    float centre = c.localPosition.x < (FrontDoorX + RearDoorX) / 2 ? FrontDoorX : RearDoorX;
                    doors.Add((c, c.localPosition, Mathf.Sign(c.localPosition.x - centre)));
                }
        }

        public void ResetState()
        {
            s = s0; speed = maxSpeed * 0.5f; dwell = 0f; at = null; Onboard = 0; served.Clear();
        }

        Vector3 Heading(float at)
        {
            var d = line.Sample(at + 3f) - line.Sample(at - 3f);
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.left;
        }

        /// <summary>Sabit adimli surus (tum bilgisayarlarda ayni sonuc). t: bu adimin ortak saati.</summary>
        public void Step(float dt, double t, bool live, List<RouteBus> fleet, List<RouteTruck> trucks)
        {
            if (line == null) return;
            if (dwell > 0f)
            {
                dwell -= dt; speed = 0f;
                if (dwell <= 0f && at) { if (live) at.Depart(this); at = null; }
                return;
            }

            Vector3 pos = line.Sample(s), hd = Heading(s);
            float target = maxSpeed;

            // caddede: kirmizi/sari isikta yaya gecidinden once dur (isiklar da ortak saate bagli)
            if (pos.z < avenueZ && hd.x < -0.97f)
            {
                int cs = TrafficSignals.CarStateAt(t);
                if (cs != 0)
                    foreach (float cx in StopsWest)
                    {
                        float dist = (pos.x - halfLen) - (cx + 4.5f);
                        if (cs == 1 && dist < 6f) continue;   // sari: durmaya cok yakinsa gec
                        if (dist > -0.5f && dist < 45f) target = Mathf.Min(target, Mathf.Max(0f, dist * 0.7f));
                    }
            }

            // viraj: ilerideki yon ne kadar farkliysa o kadar yavasla
            float turn = Vector3.Angle(hd, Heading(s + 14f));
            if (turn > 10f) target = Mathf.Min(target, Mathf.Lerp(maxSpeed, 4f, Mathf.InverseLerp(10f, 70f, turn)));

            // ayni hattaki diger otobus onumuzdeyse mesafe birak
            foreach (var b in fleet)
            {
                if (b == this) continue;
                float gap = b.s - s;
                if (gap > 0f && gap < 40f) target = Mathf.Min(target, Mathf.Max(0f, (gap - 16f) * 0.7f));
            }
            // ayni yone giden tir gercekten onumuzdeyse (hat birlesmesi / kavsak): icine girme. Karsidan/yandan gelen
            // tir otobuse yol verir (RouteTruck.Step), ikisi birden durup kilitlenmesin
            Vector3 nose = pos + hd * halfLen + Vector3.up * 0.8f;
            foreach (var tr in trucks)
            {
                if (!tr || tr.Hijacked || Vector3.Dot(tr.transform.forward, hd) < 0.3f) continue;
                float g = GapTo(tr, nose, hd, 30f, halfWid + 0.4f);
                if (g < 30f) target = Mathf.Min(target, Mathf.Max(0f, (g - 3f) * 0.6f));
            }
            // ayni hatta giden tir onumuzdeyse (RouteTruck.cs)
            foreach (var tr in trucks)
            {
                if (tr.shared != line || tr.BusS < 0f || tr.Hijacked) continue;
                float gap = tr.BusS - s;
                if (gap > 0f && gap < 45f) target = Mathf.Min(target, Mathf.Max(0f, (gap - 6f - RouteTruck.Len / 2f - 4f) * 0.7f));
            }

            // siradaki durak: yavasla, tam hizasinda dur, kapilari ac
            foreach (var st in stops)
            {
                if (!st || served.Contains(st)) continue;
                float d = st.s - s;
                if (d < -1f || d > 35f) continue;
                target = Mathf.Min(target, Mathf.Max(0.8f, d * 0.55f));
                if (d <= 0.3f)
                {
                    served.Add(st); at = st; speed = 0f;
                    dwell = st.pickup ? 14f : 12f;
                    if (live) st.Arrive(this);
                    return;
                }
            }

            speed = Mathf.MoveTowards(speed, target, dt * (target < speed ? 6f : 2.5f));
            s += speed * dt;
            if (s >= line.Length) { s = 0f; served.Clear(); Onboard = 0; }   // hattin basina don
        }

        /// <summary>Bu karenin gorunumu: son adimdan `ahead` saniye ileri (titremesiz). Kapilari durakta acar.</summary>
        public void Present(float ahead)
        {
            if (line == null) return;
            prevPos = transform.position; prevRot = transform.rotation;
            float sr = Mathf.Min(s + speed * ahead, line.Length);
            var t = Heading(sr);
            transform.SetPositionAndRotation(line.Sample(sr) + Vector3.up * 0.04f, Quaternion.Euler(0, Mathf.Atan2(t.z, -t.x) * Mathf.Rad2Deg, 0));
            float moved = hasPrev ? Vector3.Distance(prevPos, transform.position) : 0f;
            if (moved < 5f && wheels != null) foreach (var w in wheels) w.Rotate(Vector3.up, moved * 160f, Space.Self);
            hasPrev = true;

            doorT = Mathf.MoveTowards(doorT, dwell > 0.8f ? 1f : 0f, Time.deltaTime * 1.6f);
            foreach (var d in doors) d.t.localPosition = d.closed + Vector3.right * (d.slide * 0.56f * doorT);
        }

        static bool InVolume(Vector3 local) => Mathf.Abs(local.x) < 5.85f && Mathf.Abs(local.z) < 1.16f && local.y > -0.3f && local.y < 2.9f;

        /// <summary>Nokta otobusun icinde mi (simdiki konumuna gore)?</summary>
        public bool Inside(Vector3 p) => InVolume(Quaternion.Inverse(transform.rotation) * (p - transform.position));

        /// <summary>Oyuncu bu karedeki hareketten once otobusun icinde miydi? Oyleyse yeni yerini ve donus acisini verir.</summary>
        public bool Carry(Vector3 p, out Vector3 moved, out float yawDelta)
        {
            moved = p; yawDelta = 0f;
            if (!hasPrev) return false;
            var local = Quaternion.Inverse(prevRot) * (p - prevPos);
            if (!InVolume(local)) return false;
            moved = transform.position + transform.rotation * local;
            yawDelta = Mathf.DeltaAngle(prevRot.eulerAngles.y, transform.rotation.eulerAngles.y);
            return true;
        }
    }

    /// <summary>
    /// Durak: kalkis duraginda (pickup) yolcular birikir ve otobus gelince on kapidan biner; varis duraginda
    /// otobusteki yolcular arka kapidan inip kaldirim boyunca yururler. Kaldirim duragin +z tarafinda.
    /// (Yolcular sadece gorsel; otobusun bekleme suresi sabit, boylece otobus her bilgisayarda ayni kalir.)
    /// </summary>
    public class BusStopPoint : MonoBehaviour
    {
        public bool pickup;
        public float s;          // hat uzerindeki yeri
        public float waitX;      // siginagin x'i
        public float kerbZ;      // kaldirim kenarinin z'si (yol bunun -z tarafinda)
        public float walkY = 0.15f;

        readonly List<BusPassenger> waiting = new List<BusPassenger>();
        RouteBus bus;
        float nextSpawn, alightT;
        int toAlight;

        void Start()
        {
            if (pickup) for (int i = 0; i < 3; i++) SpawnWaiting();
            nextSpawn = Time.time + 8f;
        }

        void SpawnWaiting()
        {
            var p = BusPassenger.Get();
            var pos = new Vector3(waitX + Random.Range(-3.2f, 3.2f), walkY, kerbZ + Random.Range(1.4f, 2.3f));
            p.Stand(pos, Vector3.back + Vector3.right * Random.Range(-0.4f, 0.4f));
            waiting.Add(p);
        }

        void Update()
        {
            if (pickup)
            {
                if (bus) return;
                waiting.RemoveAll(w => !w || !w.gameObject.activeSelf);
                if (waiting.Count < 5 && Time.time >= nextSpawn)
                {
                    nextSpawn = Time.time + Random.Range(7f, 15f);
                    SpawnWaiting();
                }
                return;
            }
            // inis: kapi acildiktan sonra yolcular birer birer arka kapidan iner
            if (!bus || toAlight <= 0 || !bus.DoorsOpen) return;
            alightT -= Time.deltaTime;
            if (alightT > 0f) return;
            alightT = 0.9f;
            toAlight--;
            Vector3 door = bus.RearDoor;
            float side = Random.value < 0.5f ? -1f : 1f;
            var p = BusPassenger.Get();
            p.Stand(new Vector3(door.x, 0.36f, kerbZ - 0.9f), Vector3.forward);
            p.Walk(new[]
            {
                new Vector3(door.x, walkY, kerbZ + 0.8f),
                new Vector3(door.x + side * Random.Range(5.5f, 7f), walkY, kerbZ + 0.8f),
                new Vector3(door.x + side * Random.Range(18f, 35f), walkY, kerbZ + Random.Range(2.4f, 3.6f)),
            }, p.Release, 0f);
        }

        public void Arrive(RouteBus b)
        {
            bus = b;
            if (pickup)
            {
                Vector3 door = b.FrontDoor;
                float i = 0f;
                foreach (var p in waiting)
                {
                    if (!p || !p.gameObject.activeSelf) continue;
                    var pp = p;
                    // kapilar acilinca siraya gir: kapinin onune, sonra iceri (her yolcu biraz gecikmeli)
                    pp.Walk(new[]
                    {
                        new Vector3(door.x + 0.6f + i * 0.4f, walkY, kerbZ + 0.7f),
                        new Vector3(door.x, walkY, kerbZ + 0.3f),
                        new Vector3(door.x, 0.36f, kerbZ - 0.9f),
                    }, () => { if (b) b.Onboard++; pp.Release(); }, 1.5f + i * 0.8f);
                    i++;
                }
            }
            else
            {
                toAlight = Mathf.Clamp(b.Onboard, 2, 6);
                b.Onboard = 0;
                alightT = 0.4f;
            }
        }

        public void Depart(RouteBus b)
        {
            // yetisemeyen yolcu kalmissa duraga geri doner
            if (pickup)
                foreach (var p in waiting)
                    if (p && p.gameObject.activeSelf)
                        p.Walk(new[] { new Vector3(waitX + Random.Range(-3.2f, 3.2f), walkY, kerbZ + Random.Range(1.4f, 2.3f)) }, null, 0f);
            toAlight = 0;
            bus = null;
            nextSpawn = Time.time + Random.Range(5f, 10f);
        }
    }

    public class BusPassenger : MonoBehaviour
    {
        static readonly Stack<BusPassenger> pool = new Stack<BusPassenger>();
        static readonly System.Random rnd = new System.Random(93);
        static Material[] shirts, pants, skins, hairs;

        Transform legL, legR, armL, armR;
        readonly List<Vector3> path = new List<Vector3>();
        System.Action done;
        float speed, phase, delay;
        bool seated;

        public static BusPassenger Get()
        {
            BusPassenger p = null;
            while (pool.Count > 0 && !p) p = pool.Pop();   // sahne degistiyse silinmis olanlari atla
            if (!p) p = Build();
            p.gameObject.SetActive(true);
            return p;
        }

        public void Release()
        {
            path.Clear(); done = null;
            gameObject.SetActive(false);
            pool.Push(this);
        }

        public void Stand(Vector3 pos, Vector3 face)
        {
            path.Clear(); done = null;
            transform.position = pos;
            face.y = 0;
            if (face.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(face);
            Pose(0f);
        }

        public void Walk(IEnumerable<Vector3> pts, System.Action onDone, float wait)
        {
            path.Clear(); path.AddRange(pts);
            done = onDone; delay = wait;
            speed = 1.25f + (float)rnd.NextDouble() * 0.45f;
        }

        /// <summary>Otobuste oturan yolcu / sofor: koltuga oturur, otobusle birlikte gider (havuza donmez).</summary>
        public static BusPassenger SeatIn(Transform bus, Vector3 local)
        {
            var p = Get();
            p.seated = true; p.path.Clear(); p.done = null;
            p.transform.SetParent(bus, false);
            p.transform.localPosition = local;
            p.transform.localRotation = Quaternion.LookRotation(Vector3.left);   // otobusun onune (-x) bakar
            p.legL.localRotation = p.legR.localRotation = Quaternion.Euler(-62f, 0, 0);
            p.armL.localRotation = p.armR.localRotation = Quaternion.Euler(-28f, 0, 0);
            return p;
        }

        void Update()
        {
            if (seated) return;
            if (delay > 0f) { delay -= Time.deltaTime; return; }
            if (path.Count == 0) { Pose(0f); return; }
            Vector3 pos = transform.position, to = path[0];
            Vector3 d = to - pos; d.y = 0;
            float step = speed * Time.deltaTime;
            if (d.magnitude <= step)
            {
                transform.position = to;
                path.RemoveAt(0);
                if (path.Count == 0) { var cb = done; done = null; cb?.Invoke(); }
                return;
            }
            pos += d.normalized * step;
            pos.y = Mathf.MoveTowards(pos.y, to.y, step);
            transform.position = pos;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8f);
            phase += step * 3.3f;
            Pose(Mathf.Sin(phase) * 32f);
        }

        void Pose(float a)
        {
            legL.localRotation = Quaternion.Euler(a, 0, 0);
            legR.localRotation = Quaternion.Euler(-a, 0, 0);
            armL.localRotation = Quaternion.Euler(-a * 0.8f, 0, 0);
            armR.localRotation = Quaternion.Euler(a * 0.8f, 0, 0);
        }

        static float R() => (float)rnd.NextDouble();

        static BusPassenger Build()
        {
            if (shirts == null || !shirts[0] || !skins[0])   // onceki oyunda olusturulan malzemeler silinmis olabilir (mor gorunuyordu)
            {
                shirts = new Material[10]; pants = new Material[5]; skins = new Material[4]; hairs = new Material[4];
                for (int i = 0; i < shirts.Length; i++) shirts[i] = B.Lit(Color.HSVToRGB(R(), 0.2f + R() * 0.6f, 0.3f + R() * 0.65f), 0.2f);
                for (int i = 0; i < pants.Length; i++) pants[i] = B.Lit(Color.HSVToRGB(0.55f + R() * 0.15f, 0.1f + R() * 0.5f, 0.12f + R() * 0.38f), 0.2f);
                for (int i = 0; i < skins.Length; i++) skins[i] = B.Lit(Color.Lerp(new Color(0.96f, 0.8f, 0.68f), new Color(0.55f, 0.38f, 0.26f), i / 3f * 0.7f), 0.3f);
                for (int i = 0; i < hairs.Length; i++) hairs[i] = B.Lit(Color.Lerp(new Color(0.08f, 0.06f, 0.05f), new Color(0.6f, 0.45f, 0.25f), i / 3f * 0.8f), 0.3f);
            }
            var root = new GameObject("BusPassenger").transform;
            root.localScale = Vector3.one * (0.92f + R() * 0.14f);
            var shirt = shirts[rnd.Next(shirts.Length)];
            var pant = pants[rnd.Next(pants.Length)];

            Transform Limb(Vector3 pivot, Vector3 size, Material m)
            {
                var t = new GameObject("Limb").transform;
                t.SetParent(root, false);
                t.localPosition = pivot;
                B.Box(t, new Vector3(0, -size.y / 2, 0), size, m, false, null, "Part");
                return t;
            }
            var p = root.gameObject.AddComponent<BusPassenger>();
            p.legL = Limb(new Vector3(-0.11f, 0.9f, 0), new Vector3(0.17f, 0.9f, 0.2f), pant);
            p.legR = Limb(new Vector3(0.11f, 0.9f, 0), new Vector3(0.17f, 0.9f, 0.2f), pant);
            p.armL = Limb(new Vector3(-0.3f, 1.5f, 0), new Vector3(0.12f, 0.62f, 0.14f), shirt);
            p.armR = Limb(new Vector3(0.3f, 1.5f, 0), new Vector3(0.12f, 0.62f, 0.14f), shirt);
            B.Box(root, new Vector3(0, 1.22f, 0), new Vector3(0.46f, 0.64f, 0.26f), shirt, false, null, "Torso");
            B.Sphere(root, new Vector3(0, 1.72f, 0), Vector3.one * 0.27f, skins[rnd.Next(skins.Length)], false, "Head");
            B.Sphere(root, new Vector3(0, 1.79f, -0.02f), new Vector3(0.28f, 0.2f, 0.29f), hairs[rnd.Next(hairs.Length)], false, "Hair");
            if (R() < 0.4f) B.Box(root, new Vector3(0.36f, 0.85f, 0), new Vector3(0.12f, 0.35f, 0.3f), shirts[rnd.Next(shirts.Length)], false, null, "Bag");
            return p;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Volvo FH12 tir ("VOLVO-FH12- Intercooler" by Alien1974555, Sketchfab, CC BY 4.0; Resources/Trucks/truck.glb,
    /// iki detay seviyeli). Bir cizgi (BusLine) boyunca tek tek gider; cizginin sonuna varinca basina doner
    /// (surekli yeni tir geliyormus gibi). 93T otobusleri gibi ORTAK AG SAATINE gore BusFleet icinde sabit adimla surulur:
    /// her bilgisayarda ayni yerde gorunur, aga veri gitmez. Onunde ayni cizgideki tir / otobus varsa mesafe birakir,
    /// caddede kirmizi isikta durur. Modelin onu +z.
    /// </summary>
    public class RouteTruck : RoadVehicle
    {
        public static readonly List<RouteTruck> Trucks = new List<RouteTruck>();
        static GameObject model;
        static Material tyreM, rimM, hubM;
        Transform[] tyres;
        /// <summary>Carpma hasari (CarDamage.CrashTruck). 1.5'ten sonra kabinden duman cikar.</summary>
        [System.NonSerialized] public float Damage;
        public int Index => Trucks.IndexOf(this);
        (MeshFilter mf, Mesh orig)[] saved;
        bool wrapped;
        float smokeT;

        /// <summary>Ilk hasardan once asil mesh'leri sakla (yolun sonunda tir yenilenince geri konur).</summary>
        public void SaveMeshes()
        {
            if (saved != null) return;
            var l = new List<(MeshFilter, Mesh)>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) l.Add((mf, mf.sharedMesh));
            saved = l.ToArray();
        }

        void Repair()
        {
            Damage = 0f;
            if (saved == null) return;
            foreach (var (mf, orig) in saved)
                if (mf && mf.sharedMesh != orig) { var d = mf.sharedMesh; mf.sharedMesh = orig; if (d && d.name.EndsWith("(dent)")) Destroy(d); }
            saved = null;
        }
        Vector3 lastP; bool hasLast; float roll;
        public BusLine line;
        /// <summary>Cizginin sharedFrom'dan sonrasi 93T hattinin (shared) sharedBusS'den sonrasiyla ayni: otobuslerle sira tutulur.</summary>
        public BusLine shared; public float sharedFrom, sharedBusS;
        /// <summary>93T hattinda (varsa) bu tirin yeri; yoksa -1.</summary>
        public float BusS => shared != null && s >= sharedFrom ? sharedBusS + (s - sharedFrom) : -1f;
        public float s, s0;
        /// <summary>Bu z'nin altinda -x yonunde giderken caddedeki trafik isiklarina uyar.</summary>
        public float avenueZ;

        public const float Len = 16.5f;

        protected override void OnEnable() { base.OnEnable(); Trucks.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Trucks.Remove(this); }

        /// <summary>Bir tir olusturur (model yoksa null).</summary>
        public static RouteTruck Spawn(Transform parent, BusLine line, float s, float avenueZ)
        {
            if (!model) model = Resources.Load<GameObject>("Trucks/truck");
            if (!model || line == null) return null;
            var go = new GameObject("Truck");
            go.transform.SetParent(parent, false);
            var m = Instantiate(model, go.transform, false);
            m.name = "TruckModel";
            // yakinda ayrintili model, uzakta sade model, cok uzakta hic cizilmez
            Renderer[] R(string n) { var t = FindDeep(m.transform, n); return t ? t.GetComponentsInChildren<Renderer>() : new Renderer[0]; }
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.18f, R("LOD0")), new LOD(0.012f, R("LOD1")) });
            lod.RecalculateBounds();
            // tekerlekler: modeldekiler cikarildi (sadelestirmede bozuluyordu), yerine donen tekerlek kurulur.
            // Dugum adi "TruckWheel_<S|D>_<yaricap>_<genislik>" (tek / cift lastik).
            if (!tyreM) { tyreM = B.Lit(new Color(0.07f, 0.07f, 0.075f), 0.15f); rimM = B.Lit(new Color(0.72f, 0.73f, 0.75f), 0.6f, 0.7f); hubM = B.Lit(new Color(0.25f, 0.25f, 0.27f), 0.4f, 0.5f); }
            var spins = new List<Transform>();
            foreach (var wn in m.GetComponentsInChildren<Transform>(true))
            {
                if (!wn.name.StartsWith("TruckWheel_")) continue;
                var parts = wn.name.Split('_');
                float r = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture), w = float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
                bool dual = parts[1] == "D";
                float outSide = Mathf.Sign(wn.localPosition.x == 0f ? 1f : wn.localPosition.x);
                var spin = new GameObject("TruckWheelSpin", typeof(RouteTruckWheel)).transform;
                spin.SetParent(wn, false);
                var ax = Quaternion.Euler(0, 0, 90f);
                if (dual)
                {
                    foreach (float k in new[] { -0.26f, 0.26f })
                        B.Cyl(spin, new Vector3(k * w, 0, 0), r, w * 0.46f, tyreM, false, ax, "Tyre");
                }
                else B.Cyl(spin, Vector3.zero, r, w, tyreM, false, ax, "Tyre");
                B.Cyl(spin, new Vector3(outSide * w * 0.5f, 0, 0), r * 0.62f, 0.03f, rimM, false, ax, "Rim", false);
                B.Cyl(spin, new Vector3(outSide * (w * 0.5f + 0.03f), 0, 0), r * 0.22f, 0.06f, hubM, false, ax, "Hub", false);
                for (int i = 0; i < 4; i++)   // jant delikleri: donusu gosterir
                {
                    float a = i * Mathf.PI / 2f;
                    B.Cyl(spin, new Vector3(outSide * (w * 0.5f + 0.02f), Mathf.Sin(a) * r * 0.4f, Mathf.Cos(a) * r * 0.4f), r * 0.09f, 0.04f, hubM, false, ax, "RimHole", false);
                }
                spins.Add(spin);
            }
            {
                var near = new List<Renderer>(R("LOD0")); var far = new List<Renderer>(R("LOD1"));
                foreach (var sp in spins) near.AddRange(sp.GetComponentsInChildren<Renderer>());
                lod.SetLODs(new[] { new LOD(0.18f, near.ToArray()), new LOD(0.012f, far.ToArray()) });
                lod.RecalculateBounds();
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 2.2f, 0); box.size = new Vector3(2.6f, 4.3f, Len);
            go.AddComponent<Rigidbody>().isKinematic = true;   // oyuncu ve araba carpar
            var t = go.AddComponent<RouteTruck>();
            t.tyres = spins.ToArray();
            t.line = line; t.s0 = t.s = s; t.avenueZ = avenueZ; t.maxSpeed = 9f;
            t.ResetState();
            return t;
        }

        static Transform FindDeep(Transform r, string n)
        {
            foreach (var t in r.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        void Awake() { halfLen = Len / 2f; halfWid = 1.3f; longX = false; dir = 0f; }   // dir 0: caddedeki arabalar tiri kendi seritlerinde saymaz (otobus seridinde gider)

        public void ResetState() { s = s0; speed = maxSpeed * 0.6f; }

        Vector3 Heading(float at)
        {
            var d = line.Sample(Mathf.Min(at + 4f, line.Length)) - line.Sample(Mathf.Max(at - 4f, 0f));
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
        }

        /// <summary>Sabit adimli surus (tum bilgisayarlarda ayni sonuc). t: bu adimin ortak saati.</summary>
        /// <summary>Bir oyuncu bu tiri surdu (ya da suruyor): hattan cikti, birakildigi yerde kalir.</summary>
        public bool Hijacked { get; private set; }
        protected override bool IsBlocker => Hijacked;   // oyuncunun kacirdigi tir: trafik icinden gecmez
        bool localDriver;

        /// <summary>Bu bilgisayardaki oyuncu biniyor (true) / iniyor (false).</summary>
        public void TakeOver(bool local) { localDriver = local; if (local) { Hijacked = true; speed = 0f; } else speed = 0f; }

        /// <summary>Baska bir oyuncu bu tiri suruyor mu?</summary>
        public NetPlayer RemoteDriver
        {
            get
            {
                int i = Index;
                foreach (var p in NetPlayer.All)
                    if (p && p.IsSpawned && !p.IsOwner && p.DrivingTruck == i) return p;
                return null;
            }
        }

        /// <summary>Surucu (PlayerController.Truck.cs) tiri yerlestirir.</summary>
        public void Drive(Vector3 pos, Quaternion rot, float v)
        {
            float signed = Vector3.Dot(pos - transform.position, rot * Vector3.forward);
            transform.SetPositionAndRotation(pos, Settle(pos, rot.eulerAngles.y, 3.2f, 1f, Time.deltaTime));
            speed = v;
            Visual(signed, rot * Vector3.forward);
        }

        void Update()
        {
            if (localDriver) return;
            var r = RemoteDriver;
            if (!r) return;
            Hijacked = true;
            // diger oyuncunun konumu kabinde: tir onun altinda
            var rt = r.transform;
            var rot = Quaternion.Euler(0, rt.eulerAngles.y, 0);
            var want = rt.position - rot * PlayerController.TruckSeat;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var np = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-15f * dt));
            var nr = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-12f * dt));
            float signed = Vector3.Dot(np - transform.position, nr * Vector3.forward);
            speed = signed / dt;
            transform.SetPositionAndRotation(np, Settle(np, nr.eulerAngles.y, 3.2f, 1f, Time.deltaTime));
            Visual(signed, nr * Vector3.forward);
        }

        public void Step(float dt, double t, List<RouteBus> buses, List<RouteTruck> trucks)
        {
            if (line == null || Hijacked) return;
            Vector3 pos = line.Sample(s), hd = Heading(s);
            float target = maxSpeed;

            // caddede: kirmizi/sari isikta yaya gecidinden once dur
            if (pos.z < avenueZ && hd.x < -0.97f)
            {
                int cs = TrafficSignals.CarStateAt(t);
                if (cs != 0)
                    foreach (float cx in StopsWest)
                    {
                        float dist = (pos.x - halfLen) - (cx + 4.5f);
                        if (cs == 1 && dist < 8f) continue;
                        if (dist > -0.5f && dist < 50f) target = Mathf.Min(target, Mathf.Max(0f, dist * 0.6f));
                    }
            }

            // viraj: yavasla (uzun arac)
            float turn = Vector3.Angle(hd, Heading(s + 18f));
            if (turn > 8f) target = Mathf.Min(target, Mathf.Lerp(maxSpeed, 3.5f, Mathf.InverseLerp(8f, 70f, turn)));

            // ayni cizgide onumuzdeki tir ya da otobus
            foreach (var o in trucks)
            {
                if (o == this || o.line != line || o.Hijacked) continue;
                float gap = o.s - s;
                if (gap > 0f && gap < 55f) target = Mathf.Min(target, Mathf.Max(0f, (gap - Len - 5f) * 0.6f));
            }
            float bs = shared != null ? sharedBusS + (s - sharedFrom) : -1f;   // katilmadan once de (eksi) bakar: kavsakta otobusun arkasina girer
            foreach (var b in buses)
            {
                if (shared == null || b.line != shared || s < sharedFrom - 40f) continue;
                float gap = b.s - bs;
                if (gap > 0f && gap < 50f) target = Mathf.Min(target, Mathf.Max(0f, (gap - halfLen - 6f - 4f) * 0.6f));
            }

            // otobus onumuzde (kavsakta/birlesmede de): gercek konumlara bakilir; tir her zaman otobuse yol verir
            Vector3 nose = pos + hd * halfLen + Vector3.up * 0.8f;
            foreach (var b in buses)
            {
                float g = GapTo(b, nose, hd, 30f, halfWid + 0.4f);
                if (g < 30f) target = Mathf.Min(target, Mathf.Max(0f, (g - 3f) * 0.6f));
            }

            // calinti araba / kacirilmis tir onumuzde: icinden gecme
            float bg = BlockGap(pos + hd * halfLen + Vector3.up * 0.8f, hd, 45f, halfWid + 0.2f, this);
            if (bg < 45f) target = Mathf.Min(target, Mathf.Max(0f, (bg - 4f) * 0.6f));

            speed = Mathf.MoveTowards(speed, target, dt * (target < speed ? 5f : 1.6f));
            s += speed * dt;
            if (s >= line.Length) { s -= line.Length; wrapped = true; }   // yolun sonu: bastan yeni tir gibi gelir
        }

        /// <summary>Bu karenin gorunumu: son adimdan `ahead` saniye ileri.</summary>
        public void Present(float ahead)
        {
            if (line == null || Hijacked) return;
            if (wrapped) { wrapped = false; Repair(); }
            float sr = Mathf.Min(s + speed * ahead, line.Length);
            var hd = Heading(sr);
            // uzun arac: on ve arka aks cizgi uzerinde -> govde iki nokta arasindaki yone bakar (virajda kesmeden doner)
            Vector3 front = line.Sample(Mathf.Min(sr + 5f, line.Length)), back = line.Sample(Mathf.Max(sr - 5f, 0f));
            var d = front - back; if (d.sqrMagnitude > 1e-3f) hd = d.normalized;
            var p = line.Sample(sr) + Vector3.up * 0.04f;
            float moved = hasLast ? Vector3.Distance(lastP, p) : 0f;
            lastP = p; hasLast = true;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, Mathf.Atan2(hd.x, hd.z) * Mathf.Rad2Deg, 0));
            Visual(moved, hd);
        }

        /// <summary>Tekerlekleri gidilen yol kadar dondurur (yaricap ~0.55 m), agir hasarda duman.</summary>
        void Visual(float moved, Vector3 hd)
        {
            if (Mathf.Abs(moved) < 5f && tyres != null && tyres.Length > 0)
            {
                roll = Mathf.Repeat(roll + moved / 0.55f * Mathf.Rad2Deg, 360f);
                var q = Quaternion.Euler(roll, 0, 0);
                foreach (var w in tyres) if (w) w.localRotation = q;
            }
            // agir hasar: kabinin onundeki motordan duman
            if (Damage > 1.5f)
            {
                smokeT += Time.deltaTime * Mathf.Min(12f, 3f * Damage);
                while (smokeT >= 1f) { smokeT -= 1f; TireSmoke.Emit(transform.TransformPoint(new Vector3(Random.Range(-0.6f, 0.6f), 2.2f, 7.6f)), hd * speed, true); }
            }
        }
    }
}

namespace MarmaraForum
{
    /// <summary>Tir tekerlegi isareti: carpma gocugu (CarDamage) tekerlekleri ezmez.</summary>
    public class RouteTruckWheel : UnityEngine.MonoBehaviour { }
}

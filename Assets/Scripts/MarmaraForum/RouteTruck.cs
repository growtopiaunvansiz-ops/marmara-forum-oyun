using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Volvo FH12 tir ("VOLVO-FH12- Intercooler" by Alien1974555, Sketchfab, CC BY 4.0; Resources/Trucks/truck.glb,
    /// iki detay seviyeli). Bir cizgi (BusLine) boyunca ikiserli konvoy halinde gider; cizginin sonuna varinca basina doner
    /// (surekli yeni tir geliyormus gibi). 93T otobusleri gibi ORTAK AG SAATINE gore BusFleet icinde sabit adimla surulur:
    /// her bilgisayarda ayni yerde gorunur, aga veri gitmez. Onunde ayni cizgideki tir / otobus varsa mesafe birakir,
    /// caddede kirmizi isikta durur. Modelin onu +z.
    /// </summary>
    public class RouteTruck : RoadVehicle
    {
        public static readonly List<RouteTruck> Trucks = new List<RouteTruck>();
        static GameObject model;
        public BusLine line;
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
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 2.2f, 0); box.size = new Vector3(2.6f, 4.3f, Len);
            go.AddComponent<Rigidbody>().isKinematic = true;   // oyuncu ve araba carpar
            var t = go.AddComponent<RouteTruck>();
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
        public void Step(float dt, double t, List<RouteBus> buses, List<RouteTruck> trucks)
        {
            if (line == null) return;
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
                if (o == this || o.line != line) continue;
                float gap = o.s - s;
                if (gap > 0f && gap < 55f) target = Mathf.Min(target, Mathf.Max(0f, (gap - Len - 5f) * 0.6f));
            }
            foreach (var b in buses)
            {
                if (b.line != line) continue;
                float gap = b.s - s;
                if (gap > 0f && gap < 50f) target = Mathf.Min(target, Mathf.Max(0f, (gap - halfLen - 6f - 4f) * 0.6f));
            }

            speed = Mathf.MoveTowards(speed, target, dt * (target < speed ? 5f : 1.6f));
            s += speed * dt;
            if (s >= line.Length) s -= line.Length;   // yolun sonu: bastan yeni tir gibi gelir
        }

        /// <summary>Bu karenin gorunumu: son adimdan `ahead` saniye ileri.</summary>
        public void Present(float ahead)
        {
            if (line == null) return;
            float sr = Mathf.Min(s + speed * ahead, line.Length);
            var hd = Heading(sr);
            // uzun arac: on ve arka aks cizgi uzerinde -> govde iki nokta arasindaki yone bakar (virajda kesmeden doner)
            Vector3 front = line.Sample(Mathf.Min(sr + 5f, line.Length)), back = line.Sample(Mathf.Max(sr - 5f, 0f));
            var d = front - back; if (d.sqrMagnitude > 1e-3f) hd = d.normalized;
            var p = line.Sample(sr) + Vector3.up * 0.04f;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, Mathf.Atan2(hd.x, hd.z) * Mathf.Rad2Deg, 0));
        }
    }
}

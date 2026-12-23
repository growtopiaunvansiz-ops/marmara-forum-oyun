using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Gercek araba modelleri (beyaz boyanmis):
    /// "2020 Hyundai i20 N- Line" by @ShreyanshChaurasia_12 ve "2022 Hyundai i20 Asta" (Sketchfab, CREDITS.md).
    /// Editorde hazirlanan Resources/Cars/i20_baked (CarBake) yuklenir: ~20 parca, boyu 4.05 m, onu +z.
    /// LODGroup: yakinda gercek model, uzakta (ekranda kucukken) eski basit kutu model gorunur.
    /// </summary>
    public static class CarModels
    {
        static readonly string[] Names = { "i20_baked", "i20asta_baked", "w124_baked", "cls63_baked", "m5cs_baked" };
        static GameObject[] models;
        static GameObject police; static bool policeLoaded;
        static GameObject taxi; static bool taxiLoaded;

        /// <summary>Taksiye gercek sari Fiat Egea modeli (TaxiCar.cs). Model yoksa false (eski kutu taksi kalir).</summary>
        public static bool AttachTaxi(Transform car)
        {
            if (!taxiLoaded) { taxi = Resources.Load<GameObject>("Cars/egea_baked"); taxiLoaded = true; }
            if (!taxi) return false;
            Attach(car, taxi, TaxiCar.Dress);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { models = null; police = null; policeLoaded = false; taxi = null; taxiLoaded = false; }

        /// <summary>Arabaya gercek i20 modellerinden birini ekler (konumuna gore secilir, her istemcide ayni);
        /// basit kutu govde uzak gorunum olur. Model yoksa false.</summary>
        public static bool AttachI20(Transform car, int index = -1)
        {
            if (models == null)
            {
                var list = new System.Collections.Generic.List<GameObject>();
                foreach (var n in Names) { var g = Resources.Load<GameObject>("Cars/" + n); if (g) list.Add(g); }
                models = list.ToArray();
            }
            if (models.Length == 0) return false;
            var p = car.position;
            int pick = index >= 0 ? index % models.Length : (int)Mathf.Abs(Mathf.Floor(p.x * 3.1f) + Mathf.Floor(p.z * 1.7f)) % models.Length;
            var i20 = models[pick];
            // her 6 arabadan biri (konuma gore, her istemcide ayni) Togg polis arabasi
            if (!policeLoaded) { police = Resources.Load<GameObject>("Cars/togg_baked"); policeLoaded = true; }
            bool isPolice = police && (index >= 0 ? index % 6 == 2 : (int)Mathf.Abs(Mathf.Floor(p.x * 1.3f) + Mathf.Floor(p.z * 2.9f)) % 6 == 0);   // park etmis arabalar da
            if (isPolice) i20 = police;
            Attach(car, i20, isPolice ? PoliceCar.Dress : (System.Action<Transform>)null);
            return true;
        }

        /// <summary>Adi verilen modeli takar (sadece goruntu testi: Editor/ShotTool).</summary>
        public static void AttachNamed(Transform car, string name) => Attach(car, Resources.Load<GameObject>("Cars/" + name), null);

        static void Attach(Transform car, GameObject i20, System.Action<Transform> dress)
        {
            var simple = car.GetComponentsInChildren<Renderer>();
            var model = Object.Instantiate(i20, car, false).transform;
            model.name = "i20Model";
            model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity;
            dress?.Invoke(model);
            CarCabin.Fit(car, model, i20.name);   // donen direksiyon (CarCabin.cs)
            var rends = model.GetComponentsInChildren<Renderer>();
            // golge: gorunmez basit govde (734 bin ucgenli modelin golgesinden cok daha ucuz)
            var body = car.Find("Body");
            if (body)
            {
                var sh = Object.Instantiate(body.gameObject, car).GetComponent<Renderer>();
                sh.name = "ShadowBody";
                sh.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            foreach (var r in simple) r.shadowCastingMode = ShadowCastingMode.Off;
            var lod = car.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(0.1f, rends),      // ekranin %10'undan buyukse gercek model
                new LOD(0.005f, simple),   // uzakta basit model
            });
            lod.RecalculateBounds();
        }
    }
}

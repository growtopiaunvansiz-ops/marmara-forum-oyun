using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Gercek araba modelleri. Su an: 2020 Hyundai i20 N-Line
    /// ("2020 Hyundai i20 N- Line" by @ShreyanshChaurasia_12, Sketchfab, CC Attribution).
    /// Editorde hazirlanan Resources/Cars/i20_baked (CarBake) yuklenir: ~20 parca, boyu 4.05 m, onu +z.
    /// LODGroup: yakinda gercek model, uzakta (ekranda kucukken) eski basit kutu model gorunur.
    /// </summary>
    public static class CarModels
    {
        static GameObject i20;
        static bool tried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { tried = false; i20 = null; }

        /// <summary>Arabaya gercek i20 modelini ekler; basit kutu govde uzak gorunum olur. Model yoksa false.</summary>
        public static bool AttachI20(Transform car)
        {
            if (!tried) { tried = true; i20 = Resources.Load<GameObject>("Cars/i20_baked"); }
            if (!i20) return false;
            var simple = car.GetComponentsInChildren<Renderer>();
            var model = Object.Instantiate(i20, car, false).transform;
            model.name = "i20Model";
            model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity;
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
            return true;
        }
    }
}

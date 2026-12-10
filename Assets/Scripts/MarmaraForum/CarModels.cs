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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { models = null; }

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

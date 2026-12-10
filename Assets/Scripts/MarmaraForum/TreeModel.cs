using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Agaclara gercek model giydirir: "Maple tree" by atrodler (Sketchfab, CC BY 4.0; CREDITS.md).
    /// Resources/Trees/maple_baked (TreeBake): boyu 1 birim, govde dibi (0,0,0). Her agac konumuna gore (her istemcide
    /// ayni) doner ve biraz farkli boyda olur. LODGroup: yakinda gercek model, uzakta eski basit agac (govde + iki kure).
    /// Basit agacin carpismasi ve kesilebilir agac sistemi (ResourceNodes) aynen kalir; model parcalari da kesilince gizlenir.
    /// Modeller statik birlestirmeye (StaticBatchingUtility) girmesin diye ayri bir kok altinda durur.
    /// </summary>
    public static class TreeModel
    {
        static GameObject prefab;
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { prefab = null; loaded = false; }

        /// <summary>Gercek modeli kurar ve gizlenmesi gereken parcalarini dondurur (model yoksa bos dizi).</summary>
        public static GameObject[] Attach(Transform root, Vector3 p, float size, params GameObject[] simple)
        {
            if (!loaded) { prefab = Resources.Load<GameObject>("Trees/maple_baked"); loaded = true; }
            if (!prefab) return System.Array.Empty<GameObject>();
            var holder = new GameObject("Tree").transform;
            holder.SetParent(root, false);
            holder.position = p;
            float h = Mathf.Abs(Mathf.Sin(p.x * 12.9898f + p.z * 78.233f) * 43758.5453f) % 1f;   // konuma bagli 0..1
            var model = Object.Instantiate(prefab, holder, false).transform;
            model.localRotation = Quaternion.Euler(0, h * 360f, 0);
            model.localScale = Vector3.one * (6.4f * size * Mathf.Lerp(0.9f, 1.15f, h));
            var parts = new List<GameObject>();
            var rends = model.GetComponentsInChildren<Renderer>();
            foreach (var r in rends) parts.Add(r.gameObject);
            var far = new List<Renderer>();
            foreach (var s in simple)
            {
                if (!s) continue;
                var r = s.GetComponent<Renderer>();
                if (r) far.Add(r);
            }
            var lod = holder.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(0.09f, rends),          // ekranin ~%9'undan buyukse gercek model
                new LOD(0.004f, far.ToArray()), // uzakta basit agac
            });
            lod.RecalculateBounds();
            return parts.ToArray();
        }
    }
}

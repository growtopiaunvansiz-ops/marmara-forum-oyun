using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// 93T otobusune gercek model giydirir: "bus" by mamont nikita (Sketchfab, CC BY 4.0, sariya boyandi; CREDITS.md).
    /// Resources/Cars/bus_baked (BusBake) otobusun yerel ekseninde hazir: onu -x, kapilar +z, taban y=0.
    /// Basit kutu govdenin DIS parcalari gizlenir; carpismalari, ici (koltuklar, direkler, sofor yeri) ve
    /// surgulu kapilarin carpismasi aynen calismaya devam eder. Tekerlekler modelinkiler ("BusWheel": doner).
    /// </summary>
    public static class BusModel
    {
        static GameObject prefab;
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { prefab = null; loaded = false; }

        static readonly string[] HideNames =
        {
            "BusSide", "BusWindow", "WindowPillar", "BusFront", "BusWindscreen", "BusRear", "BusRearWindow",
            "BusRoof", "BusChassis", "DoorPanel",
        };

        /// <summary>Gercek otobus modeli var mi (tabelalar ona gore yerlesir).</summary>
        public static bool Available { get { Load(); return prefab; } }

        static void Load() { if (!loaded) { prefab = Resources.Load<GameObject>("Cars/bus_baked"); loaded = true; } }

        public static bool Attach(Transform bus)
        {
            Load();
            if (!prefab) return false;
            foreach (Transform c in bus)
            {
                if (c.name == "BusWheel") { c.name = "OldBusWheel"; c.gameObject.SetActive(false); continue; }
                if (System.Array.IndexOf(HideNames, c.name) < 0) continue;
                var r = c.GetComponent<Renderer>();
                if (r) r.enabled = false;
            }
            var model = Object.Instantiate(prefab, bus, false).transform;
            model.name = "BusModel";
            model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity;
            // tekerlekler otobusun dogrudan cocugu olsun: RoadVehicle.FindWheels "BusWheel" adli cocuklari dondurur
            foreach (var w in model.GetComponentsInChildren<Transform>())
                if (w.name == "BusWheel") w.SetParent(bus, true);
            return true;
        }
    }
}

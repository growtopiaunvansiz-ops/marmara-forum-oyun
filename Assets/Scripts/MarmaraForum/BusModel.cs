using System.Collections.Generic;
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
            SplitDoors(bus, model);
            return true;
        }

        /// <summary>Modelin kapi kanatlarini (on ve arka kapi, +z tarafi) govdeden ayirir ve otobusun dogrudan cocugu
        /// "DoorPanel" olarak koyar: RouteBus durakta onlari iki yana kaydirir (kapi gercekten acilir).
        /// Tamami kapi boslugunun icinde kalan ucgenler alinir; buyuk govde ucgenleri yerinde kalir.</summary>
        static void SplitDoors(Transform bus, Transform model)
        {
            const float HalfW = 0.62f, Y0 = 0.38f, Y1 = 2.6f, Z0 = 1.0f;
            float[] centres = { RouteBus.FrontDoorX, RouteBus.RearDoorX };
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (!mesh || !mesh.isReadable || mf.name == "BusWheel") continue;
                var toBus = bus.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv;
                var bv = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) bv[i] = toBus.MultiplyPoint3x4(v[i]);
                var keep = new List<int>[mesh.subMeshCount];
                // her kapi x 2 kanat icin ayri ucgen listesi
                var take = new List<int>[centres.Length * 2];
                for (int k = 0; k < take.Length; k++) take[k] = new List<int>();
                bool any = false;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var tri = mesh.GetTriangles(s);
                    keep[s] = new List<int>(tri.Length);
                    for (int i = 0; i < tri.Length; i += 3)
                    {
                        int door = -1;
                        for (int d = 0; d < centres.Length && door < 0; d++)
                        {
                            bool inside = true;
                            for (int k = 0; k < 3 && inside; k++)
                            {
                                var p = bv[tri[i + k]];
                                inside = Mathf.Abs(p.x - centres[d]) < HalfW && p.y > Y0 && p.y < Y1 && p.z > Z0;
                            }
                            if (inside) door = d;
                        }
                        if (door < 0) { keep[s].Add(tri[i]); keep[s].Add(tri[i + 1]); keep[s].Add(tri[i + 2]); continue; }
                        float cx = (bv[tri[i]].x + bv[tri[i + 1]].x + bv[tri[i + 2]].x) / 3f;
                        var list = take[door * 2 + (cx < centres[door] ? 0 : 1)];
                        list.Add(tri[i]); list.Add(tri[i + 1]); list.Add(tri[i + 2]);
                        any = true;
                    }
                }
                if (!any) continue;
                // govdeden kapi ucgenlerini cikar (otobuse ozel kopya)
                var body = Object.Instantiate(mesh); body.name = mesh.name + "_nodoor";
                for (int s = 0; s < mesh.subMeshCount; s++) body.SetTriangles(keep[s], s);
                mf.sharedMesh = body;
                var mat = mf.GetComponent<MeshRenderer>().sharedMaterials;
                for (int k = 0; k < take.Length; k++)
                {
                    if (take[k].Count == 0) continue;
                    // kanadin kendi ekseni: otobusun ekseni (kayma +-x), yerel konumu kanadin ortasi
                    float centre = centres[k / 2] + (k % 2 == 0 ? -0.3f : 0.3f);
                    var map = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<int>();
                    var off = new Vector3(centre, 0f, 0f);
                    foreach (int a in take[k])
                    {
                        if (!map.TryGetValue(a, out int ni))
                        {
                            ni = nv.Count; map[a] = ni;
                            nv.Add(bv[a] - off);
                            nn.Add(n != null && n.Length == v.Length ? toBus.MultiplyVector(n[a]).normalized : Vector3.forward);
                            nu.Add(uv != null && uv.Length == v.Length ? uv[a] : Vector2.zero);
                        }
                        nt.Add(ni);
                    }
                    var dm = new Mesh { name = "BusDoorLeaf", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    dm.SetVertices(nv); dm.SetNormals(nn); dm.SetUVs(0, nu); dm.SetTriangles(nt, 0); dm.RecalculateBounds();
                    var go = new GameObject("DoorPanel", typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(bus, false);
                    go.transform.localPosition = off;
                    go.GetComponent<MeshFilter>().sharedMesh = dm;
                    var r = go.GetComponent<MeshRenderer>();
                    r.sharedMaterial = mat.Length > 0 ? mat[0] : null;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
    }
}

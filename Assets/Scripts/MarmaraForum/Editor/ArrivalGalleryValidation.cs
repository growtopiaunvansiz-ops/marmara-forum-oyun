using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    /// <summary>Geometry checks for the first reconstruction pass, usable in preview and during Play.</summary>
    static class ArrivalGalleryValidation
    {
        [MenuItem("Marmara Forum/AVM Yenilemesini Kontrol Et")]
        static void Validate()
        {
            var mall = Resources.FindObjectsOfTypeAll<MallGenerator>()
                .FirstOrDefault(m => m.gameObject.scene.IsValid() && m.gameObject.activeInHierarchy);
            if (!mall) throw new InvalidOperationException("Once harita onizlemesini acin veya Play'e basin.");
            var failures = new List<string>();
            int count = 0;
            void Check(bool ok, string message) { count++; if (!ok) failures.Add(message); }
            Vector3 P(float x, float y, float z) => MallGenerator.InteriorSpawn + new Vector3(x - 88f, y - 0.1f, 107f - z);
            bool Floor(float x, float y, float z) => Physics.Raycast(P(x, y + 0.2f, z), Vector3.down, 0.45f);
            Physics.SyncTransforms();

            Check(Floor(95f, 0f, 95f), "Galeri zemini eksik.");
            for (int lv = 1; lv <= 3; lv++)
            {
                Check(!Floor(95f, lv * 6f, 95f), $"Galeri boslugu {lv}. katta kapali.");
                Check(Floor(80f, lv * 6f, 96f), $"Bati balkon dosemesi {lv}. katta eksik.");
                Check(Floor(104f, lv * 6f, 99f), $"Dogu balkon dosemesi {lv}. katta eksik.");
                Check(Floor(92f, lv * 6f, 103f), $"Giris balkonu {lv}. katta eksik.");
                Check(!Physics.CheckBox(P(95f, lv * 6f + 1f, 95f), new Vector3(0.35f, 0.7f, 0.35f)),
                    $"Galeri boslugunda {lv}. katta duvar, masa veya korkuluk var.");
            }
            Check(Floor(88f, 0f, 107f), "Ic dogma noktasinin zemini eksik.");
            Check(!Physics.CheckBox(P(88f, 1f, 107f), new Vector3(0.3f, 0.7f, 0.3f)), "Ic dogma noktasi tikali.");
            Check(Floor(110f, 18f, 98f), "Yemek bolumunun dogu gecis zemini eksik.");
            Check(!Physics.CheckBox(P(110f, 19f, 98f), new Vector3(0.3f, 0.7f, 0.3f)), "Yemek bolumunun dogu gecisi tikali.");

            var portals = mall.GetComponentsInChildren<MallPortal>();
            Check(portals.Length == 2, "Giris/cikis portal sayisi degisti.");
            Check(portals.Any(p => p.name == "EnterPortal" && Vector3.Distance(p.target, MallGenerator.InteriorSpawn) < 0.01f),
                "Dis girisin hedefi ic dogma noktasiyla eslesmiyor.");
            Check(portals.Any(p => p.name == "ExitPortal" && Mathf.Abs(p.target.z - 33.5f) < 0.01f),
                "Cikis hedefi on cephe hattiyla eslesmiyor.");

            var escalators = mall.GetComponentsInChildren<Escalator>();
            Check(escalators.Length == 12, "Ic merdiven sayisi degisti.");
            foreach (var e in escalators)
            {
                float axis = (e.zLow + e.zHigh) / 2f, lateral = (e.x0 + e.x1) / 2f;
                var feet = e.alongX ? new Vector3(axis, e.y0 + e.rise / 2f, lateral) : new Vector3(lateral, e.y0 + e.rise / 2f, axis);
                if (Application.isPlaying)
                    Check(Escalator.GetPush(feet).sqrMagnitude > 0.1f, "Merdiven itisi kayip: " + e.name);
                else
                    Check(e.x1 > e.x0 && Mathf.Abs(e.zHigh - e.zLow) > 1f && e.rise > 0f,
                        "Merdiven koordinatlari gecersiz: " + e.name);
                if (!e.alongX && e.y0 == 0f)
                {
                    Check(Physics.Raycast(new Vector3(lateral, 6.2f, e.zHigh + 0.8f), Vector3.down, 0.45f),
                        "Giris merdiveninin ust sahanligi eksik.");
                    float crossing = P(86f, 0f, 86f).z;
                    float height = Mathf.InverseLerp(e.zLow, e.zHigh, crossing) * e.rise;
                    Check(!Physics.CheckBox(new Vector3(lateral, height + 1.1f, crossing), new Vector3(0.3f, 0.65f, 0.3f)),
                        "Galeri korkulugu giris merdivenini kesiyor.");
                }
            }
            Check(mall.GetComponentsInChildren<Transform>().Count(t => t.name == "GalleryTriangleCeiling") == 5,
                "Ucgen tavan modulleri eksik.");
            foreach (var t in mall.GetComponentsInChildren<Transform>())
            {
                var s = t.localScale; var p = t.position;
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                    float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z) || s.x <= 0f || s.y <= 0f || s.z <= 0f)
                    failures.Add("Gecersiz geometri: " + t.name);
            }
            string result = $"AVM yenileme kontrolu: {count - failures.Count}/{count} kontrol basarili. " +
                (Application.isPlaying ? "Play modu." : "Scene onizlemesi.");
            if (failures.Count > 0) throw new InvalidOperationException(result + "\n" + string.Join("\n", failures));
            Debug.Log(result);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// MARMARA FORUM: OUTBREAK — performans ayarlari (Asama 11).
    ///
    /// Dunya binlerce kucuk parcadan olusuyor (serit cizgileri, yaya gecitleri, tabelalar, bankalar...). Uzaktan
    /// bunlarin cogu birkac pikselden kucuk gorunur ama cizilmeye devam eder. Burada:
    ///  1) Kucuk parcalar ayri bir katmana (6), orta boylar baska bir katmana (7) alinir; kamera bu katmanlari
    ///     belli bir uzakliktan sonra cizmez (110 m / 260 m). Buyuk binalar ve yollar her zaman gorunur.
    ///  2) Dunyadaki yazili tabelalar (her biri ayri bir Canvas) uzaktayken kapatilir; buyuk tabelalar daha uzaktan gorunur.
    ///  3) Grafik kalitesi menu > AYARLAR'dan secilir (GameSettings).
    /// Katmanlar fiziksel carpismayi degistirmez (tum isinlar ~0 maskesi kullanir).
    /// </summary>
    public static class Perf
    {
        public const int SmallLayer = 6, MediumLayer = 7;
        public const float SmallCull = 110f, MediumCull = 260f;

        public struct Sign { public Transform t; public Canvas canvas; public float range; }
        public static readonly List<Sign> Signs = new List<Sign>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Signs.Clear();

        /// <summary>Kucuk ve orta boy parcalari uzaktan cizilmeyecek katmanlara alir (dunya kurulunca bir kez).</summary>
        public static void TagDetails(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.layer != 0) continue;
                float size = r.bounds.size.magnitude;   // kosegen uzunlugu
                if (size < 1.2f) r.gameObject.layer = SmallLayer;
                else if (size < 4f) r.gameObject.layer = MediumLayer;
            }
        }

        public static void SetupCamera(Camera cam)
        {
            var d = new float[32];
            d[SmallLayer] = SmallCull;
            d[MediumLayer] = MediumCull;
            cam.layerCullDistances = d;
            cam.layerCullSpherical = true;   // kamerayi dondurunce parcalar bir anda belirip kaybolmasin
        }

        /// <summary>B.Sign her tabelayi buraya kaydeder; genis tabela daha uzaktan okunur.</summary>
        public static void RegisterSign(Canvas c, float width) =>
            Signs.Add(new Sign { t = c.transform, canvas = c, range = Mathf.Clamp(width * 28f, 70f, 420f) });

        public static string QualityName => GameSettings.Quality == 0 ? "Düşük" : "Yüksek";
    }

    /// <summary>Tabelalari uzakliga gore acip kapatir: her karede listenin bir kismina bakar (yuk dagitilir).</summary>
    public class SignCuller : MonoBehaviour
    {
        int cursor;
        public static int Visible { get; private set; }
        int visibleCount;

        void Update()
        {
            var cam = Camera.main;
            var list = Perf.Signs;
            if (!cam || list.Count == 0) return;
            Vector3 cp = cam.transform.position;
            int batch = Mathf.Max(16, list.Count / 8);   // ~8 karede tum liste
            for (int k = 0; k < batch; k++)
            {
                if (cursor >= list.Count) { cursor = 0; Visible = visibleCount; visibleCount = 0; }
                var s = list[cursor++];
                if (!s.canvas) continue;
                bool on = (s.t.position - cp).sqrMagnitude < s.range * s.range;
                if (s.canvas.enabled != on) s.canvas.enabled = on;
                if (on) visibleCount++;
            }
        }
    }
}

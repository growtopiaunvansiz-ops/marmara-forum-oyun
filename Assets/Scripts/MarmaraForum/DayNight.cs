using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>
    /// Gece-gunduz gorunusu (Asama 9). Her bilgisayarda kendi basina calisir, sadece WorldClock'u okur (aga bir sey gondermez).
    ///   - Gunes gun boyunca gokyuzunde yol alir; aksam turuncu, gece yerini soluk mavi ay isigina birakir.
    ///   - Ortam isigi ve gokyuzu kararir.
    ///   - Gece sokak lambalari yanar: yuzlerce isik pahali oldugu icin sadece kameraya en yakin 10 lambaya gercek isik konur.
    ///   - Ekranin ustunde gun/saat; aksam, gece surusu ve sabah icin buyuk uyarilar.
    /// Cevrimdisiyken (menu) her sey gunduz ayarinda kalir.
    /// </summary>
    public class DayNight : MonoBehaviour
    {
        /// <summary>Sokak lambasi ampul konumlari (dunya uretilirken MallGenerator ekler).</summary>
        public static readonly List<Vector3> Lamps = new List<Vector3>();
        const int LampLights = 10;

        static DayNight instance;

        // gunduz ayarlari (ilk karede sahneden okunur)
        Light sun; bool captured;
        Quaternion dayRot; float dayIntensity; Color dayColor;
        Color daySky, dayEquator, dayGround;
        Material sky; float dayExposure = 1f; bool hasExposure;

        static readonly Color NightSky = new Color(0.07f, 0.09f, 0.15f), NightEquator = new Color(0.05f, 0.06f, 0.09f), NightGround = new Color(0.03f, 0.03f, 0.04f);
        static readonly Color MoonColor = new Color(0.55f, 0.65f, 1f), DuskColor = new Color(1f, 0.55f, 0.3f);

        readonly Light[] lampPool = new Light[LampLights];
        float nextLampUpdate;
        float lastDark = -1f;

        // arayuz
        Text clock, banner;
        float bannerUntil;
        int lastEventKey = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Lamps.Clear(); instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance) return;
            var go = new GameObject("DayNight");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DayNight>();
        }

        void Start()
        {
            for (int i = 0; i < LampLights; i++)
            {
                var l = new GameObject("LampLight").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.type = LightType.Point; l.range = 24f; l.intensity = 0f;
                l.color = new Color(1f, 0.82f, 0.55f); l.shadows = LightShadows.None;
                l.enabled = false;
                lampPool[i] = l;
            }

            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true; cv.sortingOrder = 110;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = 0.5f;
            clock = Txt(new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(500, 36), 24);
            banner = Txt(new Vector2(0.5f, 1f), new Vector2(0, -130), new Vector2(1200, 120), 46);
        }

        void Capture()
        {
            sun = RenderSettings.sun;
            if (!sun || !sun.isActiveAndEnabled) return;
            captured = true;
            dayRot = sun.transform.rotation; dayIntensity = sun.intensity; dayColor = sun.color;
            daySky = RenderSettings.ambientSkyColor; dayEquator = RenderSettings.ambientEquatorColor; dayGround = RenderSettings.ambientGroundColor;
            if (RenderSettings.skybox && RenderSettings.skybox != sky)
            {
                // kopya: projedeki gokyuzu malzemesi degismesin
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
                hasExposure = sky.HasProperty("_Exposure");
                if (hasExposure) dayExposure = sky.GetFloat("_Exposure");
            }
        }

        void Update()
        {
            // dunya uretilince sahnenin gunesi degisir (MallGenerator kendi gunesini kurar): yeni guneste yeniden oku
            if (captured && RenderSettings.sun != sun) captured = false;
            if (!captured) { Capture(); if (!captured) return; }
            bool running = WorldClock.Running;
#if UNITY_EDITOR
            // TEST KISAYOLU (sadece editorde): F7 = saati aksam 19:50'ye sar
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (running && kb != null && kb.f7Key.wasPressedThisFrame) WorldClock.Instance.RequestSkipToEvening();
#endif
            float dark = WorldClock.Darkness;

            if (running || lastDark != 0f) ApplyLighting(running, dark);
            lastDark = running ? dark : 0f;
            UpdateLamps(dark);
            UpdateHud(running);
        }

        void ApplyLighting(bool running, float dark)
        {
            if (!sun) return;
            if (!running)
            {
                sun.transform.rotation = dayRot; sun.intensity = dayIntensity; sun.color = dayColor;
                RenderSettings.ambientSkyColor = daySky; RenderSettings.ambientEquatorColor = dayEquator; RenderSettings.ambientGroundColor = dayGround;
                if (hasExposure) sky.SetFloat("_Exposure", dayExposure);
                return;
            }

            float h = WorldClock.Hour;
            if (h >= 6f && h < 20f)
            {
                // gunes: sabah dogudan alcak, ogle yuksek, aksam batidan alcak; ufka yaklastikca turuncu ve sonuk
                float f = (h - 6f) / 14f, s = Mathf.Sin(f * Mathf.PI);
                sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(2f, 62f, s), Mathf.Lerp(95f, 245f, f), 0f);
                sun.intensity = dayIntensity * Mathf.Clamp01(s * 3f);
                sun.color = Color.Lerp(DuskColor, dayColor, Mathf.Clamp01(s * 2.5f));
            }
            else
            {
                // ay: sabit, soluk mavi; gecenin basinda ve sonunda yavasca belirir/kaybolur
                float np = Mathf.Max(0f, WorldClock.NightProgress);
                sun.transform.rotation = Quaternion.Euler(38f, 200f, 0f);
                sun.intensity = 0.16f * Mathf.Clamp01(Mathf.Min(np, 1f - np) * 10f);
                sun.color = MoonColor;
            }
            // aksam/sabah kiziligi: karanlik ortadayken ortam isigina turuncu karisir
            float dusk = 1f - Mathf.Abs(dark * 2f - 1f);
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(daySky, NightSky, dark), DuskColor * 0.6f, dusk * 0.25f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(dayEquator, NightEquator, dark), DuskColor * 0.5f, dusk * 0.3f);
            RenderSettings.ambientGroundColor = Color.Lerp(dayGround, NightGround, dark);
            if (hasExposure) sky.SetFloat("_Exposure", Mathf.Lerp(dayExposure, 0.06f, dark));
        }

        void UpdateLamps(float dark)
        {
            bool on = dark > 0.35f;
            if (!on) { foreach (var l in lampPool) if (l && l.enabled) l.enabled = false; return; }
            float k = Mathf.Clamp01((dark - 0.35f) / 0.3f);
            foreach (var l in lampPool) if (l) l.intensity = 9f * k;
            if (Time.time < nextLampUpdate) return;
            nextLampUpdate = Time.time + 0.5f;

            // kameraya en yakin lambalar
            var cam = Camera.main;
            if (!cam) return;
            Vector3 c = cam.transform.position;
            var best = new List<(float d, Vector3 p)>(LampLights + 1);
            foreach (var p in Lamps)
            {
                float d = (p - c).sqrMagnitude;
                if (best.Count == LampLights && d >= best[best.Count - 1].d) continue;
                int i = best.Count; while (i > 0 && best[i - 1].d > d) i--;
                best.Insert(i, (d, p));
                if (best.Count > LampLights) best.RemoveAt(best.Count - 1);
            }
            for (int i = 0; i < LampLights; i++)
            {
                var l = lampPool[i];
                if (!l) continue;   // havuz henuz kurulmadi / yok edildi
                l.enabled = i < best.Count;
                if (l.enabled) l.transform.position = best[i].p;
            }
        }

        // =================================================================== arayuz

        void UpdateHud(bool running)
        {
            bool show = running && !PlayerController.InMenu;
            clock.enabled = show; banner.enabled = show;
            if (!show) return;

            float h = WorldClock.Hour;
            bool night = WorldClock.IsNight;
            clock.text = WorldClock.Label + (night ? "  <color=#8FA8FF>GECE</color>" : "");

            // olaylar: 19:00 uyari, gece basi, sur dalgalari, sabah. Saat herkeste ayni oldugu icin herkes ayni anda gorur.
            int day = WorldClock.Day;
            float np = WorldClock.NightProgress;
            int key = -1; string msg = null;
            if (!Outbreak.Enabled)   // Gezinti: zombi uyarisi yok
            {
                if (!night && h >= 19f && h < 20f) { key = day * 10 + 1; msg = "<color=#FFB040>Akşam oluyor</color>"; }
                else if (night && np >= 0f && np < 0.03f) { key = day * 10 + 2; msg = "<color=#8FA8FF>Gece oldu</color>\n<size=26>F: el feneri</size>"; }
                else if (!night && h >= 6f && h < 6.5f && day > 1) { key = day * 10 + 9; msg = "<color=#FFE080>Günaydın</color>"; }
            }
            else if (!night && h >= 19f && h < 20f) { key = day * 10 + 1; msg = "<color=#FFB040>Gece yaklaşıyor!</color>\n<size=26>Bir sığınak bul ya da üssüne dön</size>"; }
            else if (night && np >= 0f && np < 0.03f) { key = day * 10 + 2; msg = $"<color=#FF5040>GECE {day}</color>\n<size=26>Zombiler daha hızlı ve daha iyi duyuyor  •  F: el feneri</size>"; }
            else if (!night && h >= 6f && h < 6.5f && day > 1) { key = day * 10 + 9; msg = $"<color=#FFE080>Sabah oldu</color>\n<size=26>{day - 1}. geceden sağ çıktın</size>"; }
            for (int i = 0; Outbreak.Enabled && i < WorldClock.WaveAt.Length; i++)
                if (night && np >= WorldClock.WaveAt[i] && np < WorldClock.WaveAt[i] + 0.03f)
                { key = day * 10 + 3 + i; msg = $"<color=#FF3030>SÜRÜ GELİYOR!</color>\n<size=26>{i + 1}. dalga</size>"; }
            if (key >= 0 && key != lastEventKey) { lastEventKey = key; banner.text = msg; bannerUntil = Time.time + 5f; }

            float left = bannerUntil - Time.time;
            var col = banner.color; col.a = Mathf.Clamp01(left); banner.color = col;
        }

        Text Txt(Vector2 anchor, Vector2 pos, Vector2 size, int fontSize)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.fontSize = fontSize; t.alignment = TextAnchor.UpperCenter; t.fontStyle = FontStyle.Bold;
            t.color = Color.white; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
            return t;
        }
    }
}

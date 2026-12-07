using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Oyuncu ayarlari (menu > AYARLAR). Her ayar bilgisayara kaydedilir (PlayerPrefs) ve degistigi anda uygulanir.
    /// Ayarlar sadece bu bilgisayari etkiler; aga gitmez.
    /// </summary>
    public static class GameSettings
    {
        static int Get(string k, int def) => PlayerPrefs.GetInt("mf_set_" + k, def);
        static void Set(string k, int v) { PlayerPrefs.SetInt("mf_set_" + k, v); PlayerPrefs.Save(); }

        // ------------------------------------------------------------------ grafik kalitesi
        /// <summary>0 = Dusuk (Mobile), 1 = Yuksek (PC).</summary>
        public static int Quality
        {
            get => Mathf.Clamp(Get("quality", 1), 0, 1);
            set { Set("quality", Mathf.Clamp(value, 0, 1)); ApplyQuality(); }
        }
        static void ApplyQuality()
        {
            int n = QualitySettings.names.Length;
            if (n < 2) return;
            int q = Quality == 0 ? 0 : n - 1;
            if (q != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(q, true);
            ApplyFps();   // kalite seviyesi vSync'i kendi degerine dondurur: FPS secimini tekrar uygula
        }

        // ------------------------------------------------------------------ ekran
        public static bool Fullscreen
        {
            get => Get("fullscreen", 1) == 1;
            set { Set("fullscreen", value ? 1 : 0); Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed; }
        }

        // ------------------------------------------------------------------ FPS siniri
        public static readonly string[] FpsNames = { "VSync", "30", "60", "120", "Sınırsız" };
        public static int Fps
        {
            get => Mathf.Clamp(Get("fps", 0), 0, FpsNames.Length - 1);
            set { Set("fps", Mathf.Clamp(value, 0, FpsNames.Length - 1)); ApplyFps(); }
        }
        static void ApplyFps()
        {
            int f = Fps;
            QualitySettings.vSyncCount = f == 0 ? 1 : 0;
            Application.targetFrameRate = f switch { 1 => 30, 2 => 60, 3 => 120, _ => -1 };
        }

        // ------------------------------------------------------------------ kontrol ve goruntu
        /// <summary>Fare hassasiyeti 1..20 (10 = eski varsayilan).</summary>
        public static int Sensitivity
        {
            get => Mathf.Clamp(Get("sens", 10), 1, 20);
            set => Set("sens", Mathf.Clamp(value, 1, 20));
        }
        public static float MouseSens => Sensitivity * 0.01f;

        /// <summary>Gorus alani (derece) 60..100.</summary>
        public static int Fov
        {
            get => Mathf.Clamp(Get("fov", 70), 60, 100);
            set => Set("fov", Mathf.Clamp(value, 60, 100));
        }

        // ------------------------------------------------------------------ ses
        /// <summary>Ana ses seviyesi 0..10.</summary>
        public static int Volume
        {
            get => Mathf.Clamp(Get("volume", 8), 0, 10);
            set { Set("volume", Mathf.Clamp(value, 0, 10)); ApplyVolume(); }
        }
        static void ApplyVolume() { if (!LaunchArgs.Bot) AudioListener.volume = Volume / 10f; }

        // ------------------------------------------------------------------ test paneli
        public static bool TestPanel
        {
            get => Get("testpanel", 0) == 1;
            set => Set("testpanel", value ? 1 : 0);
        }

        /// <summary>Oyun acilinca kayitli ayarlari uygula (bot pencereleri kendi hafif ayarlarini kullanir).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAll()
        {
            if (LaunchArgs.Bot) return;
            ApplyQuality();
            ApplyFps();
            ApplyVolume();
        }
    }
}

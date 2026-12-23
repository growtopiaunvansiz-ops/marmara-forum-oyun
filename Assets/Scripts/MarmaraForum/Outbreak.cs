using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Oyun modu (Asama 12): oyunu kuran secer, katilanlara sunucu bildirir.</summary>
    public enum GameMode : byte
    {
        /// <summary>Hayatta kalma: zombiler, aclik/susuzluk, gece dalgalari, malzemeyle insa.</summary>
        Survival = 0,
        /// <summary>Gezinti: zombisiz serbest dolasma; yayalar, bankta oturanlar, trafik, 93T; insa ucretsiz, gece-gunduz doner.</summary>
        Roam = 1,
    }

    /// <summary>
    /// MARMARA FORUM: OUTBREAK — oyun modu ayarlari.
    ///
    /// Enabled = true  (Hayatta kalma): sivil yayalar ve bankta oturanlar gizlenir, zombiler dogar, aclik ve gece var.
    /// Enabled = false (Gezinti)      : eski "AVM simulatoru" hissi: yayalar, trafik, zombi yok.
    /// Dunya oyun acilirken bir kez kurulur; sivilleri her iki modda da uretir, mod degisince sadece acip kapatir.
    /// </summary>
    public static class Outbreak
    {
        public static GameMode Mode { get; private set; } = GameMode.Roam;   // menu arka plani: yayali, canli sehir
        public static bool Enabled => Mode == GameMode.Survival;
        public static string ModeName => Mode == GameMode.Roam ? "Gezinti" : "Hayatta kalma";

        /// <summary>Sivil yayalar ve bankta oturanlar (MallGenerator kaydeder). Sadece Gezinti modunda gorunur.</summary>
        public static readonly List<GameObject> Civilians = new List<GameObject>();

        /// <summary>Sadece Hayatta kalma modunda gorunen seyler (hurda arabalar).</summary>
        public static readonly List<GameObject> SurvivalOnly = new List<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Mode = GameMode.Roam; Civilians.Clear(); SurvivalOnly.Clear(); }

        public static void RegisterSurvivalOnly(GameObject go)
        {
            SurvivalOnly.Add(go);
            go.SetActive(Enabled);
        }

        /// <summary>Dunya uretilirken her sivil buraya kaydolur ve o anki moda gore acilir/kapanir.</summary>
        public static void RegisterCivilian(GameObject go)
        {
            Civilians.Add(go);
            go.SetActive(!Enabled);
        }

        /// <summary>Modu degistirir ve dunyaya uygular (siviller). Zombi/ganimet/saat sunucu baslarken moda bakar.</summary>
        public static void SetMode(GameMode m)
        {
            Mode = m;
            if (!Enabled) ResourceNodes.ResetAll();   // menuye donus / Gezinti: kesilen agaclar yerine gelir (once: hurdalar asagida tekrar gizlenir)
            foreach (var c in Civilians) if (c) c.SetActive(!Enabled);
            foreach (var c in SurvivalOnly) if (c) c.SetActive(Enabled);
        }

        /// <summary>Kiyamette de cadde trafigi akar ve isiklar calisir. Arabalar yayalar icin durmaz: carpan araba oldurur.
        /// false yapilirsa eski hal: arabalar terk edilmis durur, isiklar sari yanip soner.</summary>
        public static readonly bool Traffic = true;

        // ---- zombi nufusu (sunucu tarafi, ZombieDirector kullanir)
        /// <summary>Ayni anda dunyadaki en fazla zombi: taban + oyuncu basina ek.</summary>
        public const int ZombiesBase = 18, ZombiesPerPlayer = 6;
        /// <summary>Zombiler oyuncularin bu mesafe araliginda dogar (m): ne cok yakin (aniden belirmesin) ne cok uzak.</summary>
        public const float SpawnMin = 28f, SpawnMax = 60f;
        /// <summary>Tum oyunculardan bu kadar uzaktaki zombi silinir (yerine oyuncularin yakininda yenisi dogar).</summary>
        public const float DespawnDistance = 110f;
    }
}

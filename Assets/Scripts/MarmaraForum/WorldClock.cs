using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Oyun saati (Asama 9): gece-gunduz dongusu. Bir tam gun 20 dakika: 14 dk gunduz (06:00-20:00), 6 dk gece (20:00-06:00).
    ///
    /// Saat herkeste aynidir: Netcode'un sunucu saatinden hesaplanir (NetGame.Clock). Aga her saniye saat gondermeye
    /// gerek yok; sadece "ileri sarma" farki (offset) bir NetworkVariable'dir (sunucu yazar). Host oyun kurunca bu nesneyi
    /// dogurur, katilan oyunculara otomatik gelir. Oyun 1. gun sabah 08:00'de baslar.
    /// </summary>
    public class WorldClock : NetworkBehaviour
    {
        public const float DaySeconds = 840f, NightSeconds = 360f, Cycle = DaySeconds + NightSeconds;
        const float StartOffset = DaySeconds * 2f / 14f;   // 06:00 + 2 saat = 08:00

        public static WorldClock Instance { get; private set; }
        public static GameObject Prefab;   // NetGame doldurur (Resources/Network/WorldClock)

        readonly NetworkVariable<double> offset = new NetworkVariable<double>(StartOffset);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Prefab = null; }

        public override void OnNetworkSpawn() => Instance = this;
        public override void OnNetworkDespawn() { if (Instance == this) Instance = null; }

        /// <summary>(Sunucu) Oyun kurulunca bir kez cagrilir.</summary>
        public static void ServerSpawn()
        {
            if (Instance || !Prefab) return;   // iki modda da gece-gunduz doner
            Instantiate(Prefab).GetComponent<NetworkObject>().Spawn(true);
        }

        // =================================================================== saat (herkes)

        /// <summary>Saat calisiyor mu (cevrimici oyundayiz)? Degilse her zaman gunduz kabul edilir.</summary>
        public static bool Running => Instance && Instance.IsSpawned;
        /// <summary>1. gun 06:00'dan beri gecen oyun saniyesi.</summary>
        public static double Elapsed => Running ? NetGame.Clock + Instance.offset.Value : StartOffset;
        static float InCycle => (float)(Elapsed % Cycle);

        /// <summary>Gun numarasi (1'den baslar; gece, basladigi gune sayilir).</summary>
        public static int Day => (int)(Elapsed / Cycle) + 1;

        /// <summary>Saat 0-24 (ondalikli).</summary>
        public static float Hour
        {
            get
            {
                float t = InCycle;
                if (t < DaySeconds) return 6f + t / DaySeconds * 14f;
                float h = 20f + (t - DaySeconds) / NightSeconds * 10f;
                return h >= 24f ? h - 24f : h;
            }
        }

        /// <summary>Gece mi (20:00-06:00)?</summary>
        public static bool IsNight { get { float h = Hour; return Running && (h >= 20f || h < 6f); } }

        /// <summary>Gecenin ne kadari gecti (0-1); gunduz -1.</summary>
        public static float NightProgress { get { float t = InCycle; return t < DaySeconds ? -1f : (t - DaySeconds) / NightSeconds; } }

        /// <summary>Karanlik: 0 = tam gunduz, 1 = tam gece. Aksam 18:30-20:30 ve sabah 05:00-07:00 arasi yumusak gecis.</summary>
        public static float Darkness
        {
            get
            {
                if (!Running) return 0f;
                float h = Hour;
                if (h >= 7f && h < 18.5f) return 0f;
                if (h >= 18.5f && h < 20.5f) return Mathf.SmoothStep(0f, 1f, (h - 18.5f) / 2f);
                if (h >= 5f && h < 7f) return Mathf.SmoothStep(1f, 0f, (h - 5f) / 2f);
                return 1f;
            }
        }

        /// <summary>"Gün 3 • 21:40"</summary>
        public static string Label
        {
            get
            {
                float h = Hour; int hh = (int)h, mm = (int)((h - hh) * 60f);
                return $"Gün {Day}  •  {hh:00}:{mm:00}";
            }
        }

        /// <summary>Gece suru dalgalari: gecenin bu oranlarinda baslar (21:00, 00:00, 03:00).</summary>
        public static readonly float[] WaveAt = { 0.1f, 0.4f, 0.7f };

        // =================================================================== test kisayolu

        /// <summary>(Sunucu) Herkes uyudu: saati bir sonraki sabah 06:00'ya sarar (Asama 18, yatak).</summary>
        public void ServerSkipToMorning()
        {
            if (!IsServer) return;
            float t = InCycle;
            if (t < DaySeconds) return;   // zaten gunduz
            offset.Value += Cycle - t;
        }

        /// <summary>(Sunucu) Kayittan yuklenince: saat kaldigi yerden devam etsin (Asama 19).</summary>
        public void ServerSetElapsed(double elapsed)
        {
            if (!IsServer) return;
            offset.Value = elapsed - NetGame.Clock;
        }

        /// <summary>(Sadece editor) Saati aksam 19:50'ye sarar: gece beklemeden denensin.</summary>
        public void RequestSkipToEvening() => SkipRpc();

        [Rpc(SendTo.Server)]
        void SkipRpc()
        {
            if (!Application.isEditor) return;   // gercek oyunda calismaz
            float target = DaySeconds - 10f;      // 19:50
            float t = InCycle;
            float add = target - t; if (add <= 0f) add += Cycle;
            offset.Value += add;
        }
    }
}

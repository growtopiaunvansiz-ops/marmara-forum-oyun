using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>
    /// Us (Asama 18): yatak ve kamp atesi.
    ///   Yatak      : E ile "dogma noktam" yapilir; olunce oraya dogarsin. Geceleyin kendi yataginda E = uyu:
    ///                yasayan herkes uyuyorsa sabah olur (yakinda seni kovalayan zombi varken uyunmaz).
    ///   Kamp atesi : isik verir. Yaninda (6 m) biraz durunca 5 dk "Dinlenmis" olursun: can hizli dolar, daha gec
    ///                acikirsin. Yaninda yemek pisirilir (uretim panelinde "ates" isareti olan tarifler).
    /// Kararlari sunucu verir; yatak ve dinlenme bilgisi NetworkVariable ile sahibine gider.
    /// </summary>
    public partial class NetPlayer
    {
        public const float FireRange = 6f, RestedTime = 300f, RestAfter = 5f;

        readonly NetworkVariable<ulong> spawnBed = new NetworkVariable<ulong>(0);   // dogma yatagi (NetworkObjectId, 0 = yok)
        /// <summary>Dinlenmisligin bittigi ortak saat (NetGame.Clock); herkes ayni saati bildigi icin kalan sure hesaplanir.</summary>
        readonly NetworkVariable<double> restedEnd = new NetworkVariable<double>(0);
        readonly NetworkVariable<bool> sleeping = new NetworkVariable<bool>(false);

        public ulong SpawnBedId => spawnBed.Value;
        public float RestedLeft => Outbreak.Enabled ? Mathf.Max(0f, (float)(restedEnd.Value - NetGame.Clock)) : 0f;
        public bool Rested => RestedLeft > 0f;
        public bool Sleeping => sleeping.Value;

        float nearFireSince = -1f, baseCheckAt;
        Vector3 sleepPos;

        void BaseSpawn()
        {
            if (!IsOwner) return;
            restedEnd.OnValueChanged += (o, n) => { if (o <= NetGame.Clock && n > NetGame.Clock) ShowToast("Dinlendin: canın hızlı dolar, geç acıkırsın (5 dk)"); };
            spawnBed.OnValueChanged += (o, n) => { if (n != 0 && n != o) ShowToast("Doğma noktası bu yatak oldu"); };
        }

        /// <summary>Bakilan yatak bu oyuncunun yatagi mi?</summary>
        public bool IsMyBed(Structure s) => s && s.Kind == PieceId.Bed && s.NetworkObjectId == spawnBed.Value;

        /// <summary>(Sahip) E ile yataga: dogma noktasi yap ya da (gece, kendi yatagi) uyu.</summary>
        void UseBed(Structure s)
        {
            if (Sleeping) { SleepRpc(false, 0); return; }
            if (IsMyBed(s) && WorldClock.IsNight) SleepRpc(true, s.NetworkObjectId);
            else BedRpc(s.NetworkObjectId);
        }

        [Rpc(SendTo.Server)]
        void BedRpc(ulong id)
        {
            if (IsDead || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no)) return;
            var s = no.GetComponent<Structure>();
            if (!s || s.Kind != PieceId.Bed || Vector3.Distance(s.transform.position, transform.position) > 4f) return;
            spawnBed.Value = id;
            if (!WorldClock.IsNight) ToastRpc("Doğma noktası ayarlandı. Geceleyin burada E ile uyuyabilirsin");
        }

        [Rpc(SendTo.Server)]
        void SleepRpc(bool on, ulong bedId)
        {
            if (!on) { sleeping.Value = false; return; }
            if (IsDead || !WorldClock.IsNight) { ToastRpc("Sadece geceleyin uyuyabilirsin"); return; }
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(bedId, out var no) || bedId != spawnBed.Value) return;
            if (Vector3.Distance(no.transform.position, transform.position) > 4f) return;
            foreach (var z in Zombie.All)   // seni kovalayan / yakindaki zombi varken uyunmaz
                if (z && !z.IsDead && (z.transform.position - transform.position).sqrMagnitude < 20f * 20f && z.Current != Zombie.State.Idle && z.Current != Zombie.State.Wander)
                { ToastRpc("Yakında tehlike varken uyuyamazsın"); return; }
            sleeping.Value = true;
            sleepPos = transform.position;
        }

        /// <summary>(Sunucu, her kare) Uyku ve kamp atesi.</summary>
        void BaseServerUpdate()
        {
            if (!IsServer) return;
            if (IsDead) { if (sleeping.Value) sleeping.Value = false; return; }

            // uyku: yataktan uzaklasinca ya da sabah olunca biter; herkes uyuyorsa sabah olur
            if (sleeping.Value)
            {
                if (!WorldClock.IsNight || (transform.position - sleepPos).sqrMagnitude > 2.25f) sleeping.Value = false;
                else TrySkipNight();
            }

            if (Time.time < baseCheckAt) return;
            baseCheckAt = Time.time + 0.5f;
            if (!Outbreak.Enabled) return;
            // kamp atesi: 5 sn yaninda durunca dinlenmis (5 dk); atesin yaninda kalindikca sure yenilenir
            bool nearFire = false;
            foreach (var s in Structure.All)
                if (s && s.Kind == PieceId.Campfire && (s.transform.position - transform.position).sqrMagnitude < FireRange * FireRange) { nearFire = true; break; }
            if (nearFire) { if (nearFireSince < 0f) nearFireSince = Time.time; }
            else nearFireSince = -1f;
            // atesin yaninda kalindikca sure tazelenir (aga 10 sn'de bir yazilir)
            if (nearFireSince >= 0f && Time.time - nearFireSince >= RestAfter && restedEnd.Value - NetGame.Clock < RestedTime - 10f)
                restedEnd.Value = NetGame.Clock + RestedTime;
        }

        /// <summary>(Sunucu) Yasayan herkes uyuyorsa saati sabaha sarar.</summary>
        static void TrySkipNight()
        {
            int alive = 0, asleep = 0;
            foreach (var p in All) { if (!p || p.IsDead) continue; alive++; if (p.Sleeping) asleep++; }
            if (alive == 0 || asleep < alive || !WorldClock.Instance) return;
            WorldClock.Instance.ServerSkipToMorning();
            foreach (var p in All)
                if (p) { p.sleeping.Value = false; p.ToastRpc("Günaydın! Gece uykuda geçti"); }
        }

        /// <summary>(Sahip) Olunce: yatak varsa oraya, yoksa baslangic noktasina.</summary>
        void RespawnAtBedOrStart(PlayerController pc)
        {
            if (spawnBed.Value != 0 && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(spawnBed.Value, out var no) && no)
            {
                var t = no.transform;
                pc.Respawn();   // durus/egilme sifirlansin
                pc.Teleport(t.position + t.right * 1.1f + Vector3.up * 0.1f, t.eulerAngles.y);
                ShowToast("Yatağında uyandın");
                return;
            }
            pc.Respawn();
            if (spawnBed.Value != 0) ShowToast("Yatağın yok edilmiş: başlangıç noktasındasın");
        }
    }

    /// <summary>Kamp atesinin alevi ve isigi: titreyen sari-turuncu isik, kipirdayan alev. Sadece gorsel.</summary>
    public class CampfireFx : MonoBehaviour
    {
        static Material flameOuter, flameInner;
        Light lt;
        Transform outer, inner;
        float seed;

        public static void Build(Transform root)
        {
            if (!flameOuter) flameOuter = Emissive(new Color(1f, 0.45f, 0.08f), 3f);
            if (!flameInner) flameInner = Emissive(new Color(1f, 0.85f, 0.3f), 4f);
            var go = new GameObject("Fire");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 0.15f, 0);
            var fx = go.AddComponent<CampfireFx>();
            fx.outer = B.Sphere(go.transform, new Vector3(0, 0.3f, 0), new Vector3(0.45f, 0.7f, 0.45f), flameOuter, false, "Flame", false).transform;
            fx.inner = B.Sphere(go.transform, new Vector3(0, 0.22f, 0), new Vector3(0.25f, 0.45f, 0.25f), flameInner, false, "FlameCore", false).transform;
            var lgo = new GameObject("FireLight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0, 0.8f, 0);
            fx.lt = lgo.AddComponent<Light>();
            fx.lt.type = LightType.Point; fx.lt.range = 11f; fx.lt.color = new Color(1f, 0.62f, 0.3f); fx.lt.shadows = LightShadows.None;
            fx.seed = Random.value * 10f;
        }

        static Material Emissive(Color c, float intensity)
        {
            var m = B.Lit(c, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            return m;
        }

        void Update()
        {
            float t = Time.time * 9f + seed;
            float f = 0.85f + 0.15f * Mathf.PerlinNoise(t, 0.3f);
            lt.intensity = 2.2f * f + WorldClock.Darkness * 1.5f;
            outer.localScale = new Vector3(0.45f, 0.62f + 0.16f * Mathf.PerlinNoise(t * 1.3f, 2f), 0.45f) * f;
            inner.localScale = new Vector3(0.25f, 0.4f + 0.12f * Mathf.PerlinNoise(t * 1.7f, 5f), 0.25f);
        }
    }

    /// <summary>Us durumu (sadece kendi oyuncumuz): sol altta "Dinlenmis" suresi, uyurken ekran kararir.</summary>
    public class BaseHUD : MonoBehaviour
    {
        Text status, sleepText;
        Image sleepFade;

        void Start()
        {
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true;
            cv.sortingOrder = 105;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            var fade = new GameObject("SleepFade", typeof(RectTransform), typeof(Image));
            fade.transform.SetParent(transform, false);
            var fr = (RectTransform)fade.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
            sleepFade = fade.GetComponent<Image>(); sleepFade.color = new Color(0, 0, 0, 0); sleepFade.raycastTarget = false;
            sleepText = Txt(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 80), 26, TextAnchor.MiddleCenter);
            status = Txt(new Vector2(0f, 0f), new Vector2(30, 150), new Vector2(400, 26), 17, TextAnchor.LowerLeft);
        }

        void Update()
        {
            var np = NetPlayer.Local;
            if (!np) { Destroy(gameObject); return; }
            bool menu = PlayerController.InMenu;
            float left = np.RestedLeft;
            status.text = !menu && np.Rested && left > 0f ? $"<color=#FFB040>☀ Dinlenmiş</color> {(int)left / 60}:{(int)left % 60:00}" : "";

            float a = sleepFade.color.a;
            a = Mathf.MoveTowards(a, np.Sleeping && !menu ? 0.85f : 0f, Time.deltaTime * 1.5f);
            sleepFade.color = new Color(0, 0, 0, a);
            int awake = 0;
            foreach (var p in NetPlayer.All) if (p && !p.IsDead && !p.Sleeping) awake++;
            sleepText.text = np.Sleeping && !menu
                ? (awake > 0 ? $"Uyuyorsun...\n<size=18>{awake} oyuncu daha yatmalı  •  E: kalk</size>" : "Uyuyorsun...")
                : "";
        }

        Text Txt(Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos; r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.fontSize = fontSize; t.alignment = align; t.fontStyle = FontStyle.Bold;
            t.color = Color.white; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.GetComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}

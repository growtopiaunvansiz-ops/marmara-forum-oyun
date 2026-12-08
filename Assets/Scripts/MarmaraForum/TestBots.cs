using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// MARMARA FORUM: OUTBREAK — komut satiri secenekleri (Asama 10, cok oyunculu testler).
    ///
    ///   -host               menuyu atla, dogrudan oyun kur
    ///   -join 127.0.0.1     menuyu atla, bu adrese katil (olmazsa 3 sn'de bir tekrar dener)
    ///   -joindelay 4        katilmadan once bu kadar saniye bekle (host'un acilmasina zaman tani)
    ///   -bot                pencere kendi kendine oynar (BotDriver); hafif grafik, ses kapali, 30 FPS
    ///   -character 3        karakter (1-9); kayitli secimi degistirmez. Bot icin verilmezse rastgele.
    ///
    /// Ornek: MarmaraForum.exe -join 127.0.0.1 -bot -screen-width 640 -screen-height 360 -screen-fullscreen 0
    /// (son uc secenek Unity'nin kendi pencere ayarlaridir.)
    /// </summary>
    public static class LaunchArgs
    {
        static string[] args;
        static string[] A => args ??= System.Environment.GetCommandLineArgs();

        public static bool Has(string key)
        {
            foreach (var a in A) if (string.Equals(a, key, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static string Get(string key)
        {
            for (int i = 0; i + 1 < A.Length; i++)
                if (string.Equals(A[i], key, System.StringComparison.OrdinalIgnoreCase)) return A[i + 1];
            return null;
        }

        public static bool Host => Has("-host");
        /// <summary>-hostcode: davet koduyla (Relay) Hayatta kalma oyunu kurar (test icin).</summary>
        public static bool HostCode => Has("-hostcode");
        public static string JoinIp => Has("-join") ? (Get("-join") is string ip && !ip.StartsWith("-") ? ip : "127.0.0.1") : null;
        public static float JoinDelay => float.TryParse(Get("-joindelay"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0f;
        public static bool Bot => Has("-bot");
        /// <summary>-character 1..9 -> 0..8; yoksa -1.</summary>
        public static int Character => int.TryParse(Get("-character"), out int n) ? n - 1 : -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // birden fazla pencereyle test: odakta olmayan pencere de calismaya (aga cevap vermeye) devam etsin
            Application.runInBackground = true;

            int ch = Character;
            if (ch < 0 && Bot) ch = new System.Random(System.Diagnostics.Process.GetCurrentProcess().Id).Next(CharacterBuilder.Presets.Length);
            if (ch >= 0)
            {
                PlayerAvatar.Override = ch;
                var pc = PlayerController.Instance;
                if (pc) PlayerAvatar.Spawn(pc.transform);   // menude gorunen karakter de bu olsun
            }

            if (Bot)
            {
                // bot penceresi hafif olsun: ayni bilgisayarda birkac tane acilabilsin
                if (QualitySettings.names.Length > 1) QualitySettings.SetQualityLevel(0, true);   // en hafif kalite seviyesi
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 30;
                AudioListener.volume = 0f;
                var go = new GameObject("TestBot");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<BotDriver>();
            }
        }
    }

    /// <summary>
    /// Botun "tuslari": PlayerController ve NetPlayer, bot acikken klavye/fare yerine bunlari okur.
    /// </summary>
    public static class BotInput
    {
        public static bool Active;
        public static Vector2 Move;          // x: sag/sol, y: ileri/geri (-1..1)
        public static bool Run, Crouch;
        public static float YawDelta;        // derece/saniye
        public static float Pitch;           // hedef bakis acisi
        static bool jump, swing;

        public static void PressJump() => jump = true;
        public static void PressSwing() => swing = true;
        public static bool TakeJump() { bool j = Active && jump; jump = false; return j; }
        public static bool TakeSwing() { bool s = Active && swing; swing = false; return s; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Move = Vector2.zero; Run = Crouch = jump = swing = false; YawDelta = Pitch = 0f; }
    }

    /// <summary>
    /// Test botu: oyuna girince kendi kendine dolasir. Her 1.5-5 saniyede bir yeni karar verir: dur / yuru / kos /
    /// egil, rastgele bir yone don, ara sira zipla ve sopa salla. Dogdugu yerden 35 m'den fazla uzaklasirsa geri
    /// doner; bir yere takilirsa (yururken ilerleyemiyorsa) zipla ve baska yone don. Olunce yeniden dogmayi bekler.
    /// Amac: gercek oyuncu gibi ag trafigi ve sunucu yuku olusturmak.
    /// </summary>
    public class BotDriver : MonoBehaviour
    {
        const float HomeRadius = 35f;
        System.Random r;
        float nextDecision, targetYaw, stuckT;
        Vector3 home, lastPos;
        bool homeSet;

        float Rand(float a, float b) => a + (float)r.NextDouble() * (b - a);

        void Awake()
        {
            BotInput.Active = true;
            r = new System.Random(System.Diagnostics.Process.GetCurrentProcess().Id * 7919);
        }

        void OnDestroy() => BotInput.Active = false;

        void Update()
        {
            var pc = PlayerController.Instance;
            var np = NetPlayer.Local;
            if (!pc || PlayerController.InMenu || !np || np.IsDead)
            {
                BotInput.Move = Vector2.zero; BotInput.YawDelta = 0f; BotInput.Crouch = false;
                homeSet = false;   // yeniden dogunca yeni merkez
                return;
            }
            Vector3 pos = pc.transform.position;
            if (!homeSet) { home = pos; lastPos = pos; homeSet = true; nextDecision = 0f; }

            if (Time.time >= nextDecision) Decide(pos, pc.transform.eulerAngles.y);

            // hedef yone yumusakca don
            float diff = Mathf.DeltaAngle(pc.transform.eulerAngles.y, targetYaw);
            BotInput.YawDelta = Mathf.Clamp(diff * 3f, -200f, 200f);

            // takilma: yurumeye calisiyor ama 1 saniyede 0.3 m bile ilerleyemedi
            stuckT += Time.deltaTime;
            if (stuckT >= 1f)
            {
                Vector3 d = pos - lastPos; d.y = 0;
                if (BotInput.Move.sqrMagnitude > 0.1f && d.magnitude < 0.3f)
                {
                    targetYaw += Rand(120f, 240f);
                    BotInput.PressJump();
                    BotInput.Crouch = false;
                }
                lastPos = pos; stuckT = 0f;
            }
        }

        void Decide(Vector3 pos, float yaw)
        {
            nextDecision = Time.time + Rand(1.5f, 5f);
            Vector3 toHome = home - pos; toHome.y = 0;
            targetYaw = toHome.magnitude > HomeRadius
                ? Mathf.Atan2(toHome.x, toHome.z) * Mathf.Rad2Deg + Rand(-25f, 25f)   // cok uzaklasti: geri don
                : yaw + Rand(-120f, 120f);

            int roll = r.Next(100);
            bool idle = roll < 15;
            BotInput.Move = idle ? Vector2.zero : new Vector2(r.Next(100) < 15 ? Rand(-1f, 1f) : 0f, 1f);
            BotInput.Run = !idle && roll < 40;
            BotInput.Crouch = !idle && roll >= 88;
            BotInput.Pitch = Rand(-15f, 15f);
            if (r.Next(100) < 20) BotInput.PressJump();
            if (r.Next(100) < 30) BotInput.PressSwing();
        }
    }
}

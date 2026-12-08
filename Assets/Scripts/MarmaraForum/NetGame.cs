using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// MARMARA FORUM: OUTBREAK — ag altyapisi (Asama 2).
    ///
    /// Mimari: host'lu sunucu (listen server). Bir oyuncu "Oyun Kur" der, hem oynar hem sunucu olur; digerleri
    /// IP ile katilir. Harita aga GONDERILMEZ: MallGenerator sabit tohumla (2024) her bilgisayarda ayni dunyayi uretir.
    /// Aga sadece hareket eden / degisen seyler girer (simdilik: oyuncular).
    ///
    /// Bu sinif oyun acilinca NetworkManager'i koddan kurar (projedeki her sey gibi), en fazla 9 oyuncu kabul eder
    /// ve baglanti kopunca menuye geri doner.
    /// </summary>
    public partial class NetGame : MonoBehaviour
    {
        public const int MaxPlayers = 9;
        public const ushort Port = 7777;
        const string PlayerPrefabPath = "Network/NetPlayer";   // Assets/Resources/Network/NetPlayer.prefab (editor otomatik olusturur)
        const string ZombiePrefabPath = "Network/Zombie";      // Assets/Resources/Network/Zombie.prefab
        const string PickupPrefabPath = "Network/Pickup";      // Assets/Resources/Network/Pickup.prefab (yerdeki esya)
        const string StructurePrefabPath = "Network/Structure"; // Assets/Resources/Network/Structure.prefab (insa edilen parca)
        const string ClockPrefabPath = "Network/WorldClock";    // Assets/Resources/Network/WorldClock.prefab (gece-gunduz saati)

        public static NetGame Instance { get; private set; }
        public static NetworkManager NM => NetworkManager.Singleton;
        public static bool Online => NM && (NM.IsServer || NM.IsClient);

        /// <summary>Tum oyuncularda ayni olan saat (saniye). Cevrimiciyken sunucu saati, degilse yerel oyun saati.
        /// Yayalar, trafik isiklari gibi "rastgele gorunen ama herkeste ayni olmasi gereken" seyler bunu kullanir.</summary>
        public static double Clock => Offline ? Time.timeAsDouble - offlineStart   // tek oyuncu: oyun saati (0'dan baslar), ESC'de durur
            : NM && NM.IsListening && (NM.IsServer || NM.IsConnectedClient) ? NM.ServerTime.Time : Time.timeAsDouble;

        /// <summary>Tek oyuncu modu: oyun bu bilgisayarda kurulur ama disaridan kimse katilamaz; ESC oyunu durdurur.</summary>
        public static bool Offline { get; private set; }
        static double offlineStart;
        const ushort OfflinePort = 7778;   // ayni bilgisayarda acik bir cevrimici oyunla cakismasin

        /// <summary>Baglanti kesilince menunun gosterecegi mesaj (bos ise normal cikis).</summary>
        public static event System.Action<string> Disconnected;
        /// <summary>Baglanti kuruldu (host basladi veya istemci kabul edildi).</summary>
        public static event System.Action Connected;

        UnityTransport transport;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance) return;
            var go = new GameObject("Network");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<NetGame>();
        }

        void Awake()
        {
            transport = gameObject.AddComponent<UnityTransport>();
            gameObject.AddComponent<SaveSystem>();   // otomatik kayit (Asama 19)
            var nm = gameObject.AddComponent<NetworkManager>();
            if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
            var cfg = nm.NetworkConfig;
            cfg.NetworkTransport = transport;
            cfg.ConnectionApproval = true;
            cfg.TickRate = 30;                     // saniyede 30 ag guncellemesi: 9 oyuncu icin yeterli ve hafif
            cfg.EnableSceneManagement = false;     // tek sahne; dunya her bilgisayarda yerel uretiliyor

            var prefab = Resources.Load<GameObject>(PlayerPrefabPath);
            if (!prefab) Debug.LogError("NetGame: Resources/" + PlayerPrefabPath + " bulunamadi. Unity menusunden 'Marmara Forum > Ag Prefablarini Olustur' calistirin.");
            else
            {
                nm.NetworkConfig.PlayerPrefab = prefab;
                if (!nm.NetworkConfig.Prefabs.Contains(prefab)) nm.AddNetworkPrefab(prefab);
            }

            // zombi: sunucu dogurur, herkese otomatik gelir (Asama 4)
            var zombie = Resources.Load<GameObject>(ZombiePrefabPath);
            if (!zombie) Debug.LogError("NetGame: Resources/" + ZombiePrefabPath + " bulunamadi. Unity menusunden 'Marmara Forum > Ag Prefablarini Olustur' calistirin.");
            else
            {
                if (!nm.NetworkConfig.Prefabs.Contains(zombie)) nm.AddNetworkPrefab(zombie);
                ZombieDirector.Prefab = zombie;
            }

            var pickup = Resources.Load<GameObject>(PickupPrefabPath);
            if (!pickup) Debug.LogError("NetGame: Resources/" + PickupPrefabPath + " bulunamadi. Unity menusunden 'Marmara Forum > Ag Prefablarini Olustur' calistirin.");
            else
            {
                if (!nm.NetworkConfig.Prefabs.Contains(pickup)) nm.AddNetworkPrefab(pickup);
                LootDirector.Prefab = pickup;
            }

            var structure = Resources.Load<GameObject>(StructurePrefabPath);
            if (!structure) Debug.LogError("NetGame: Resources/" + StructurePrefabPath + " bulunamadi. Unity menusunden 'Marmara Forum > Ag Prefablarini Olustur' calistirin.");
            else
            {
                if (!nm.NetworkConfig.Prefabs.Contains(structure)) nm.AddNetworkPrefab(structure);
                Structure.Prefab = structure;
            }

            var clock = Resources.Load<GameObject>(ClockPrefabPath);
            if (!clock) Debug.LogError("NetGame: Resources/" + ClockPrefabPath + " bulunamadi. Unity menusunden 'Marmara Forum > Ag Prefablarini Olustur' calistirin.");
            else
            {
                if (!nm.NetworkConfig.Prefabs.Contains(clock)) nm.AddNetworkPrefab(clock);
                WorldClock.Prefab = clock;
            }

            nm.ConnectionApprovalCallback = Approve;
            nm.OnClientConnectedCallback += OnClientConnected;
            nm.OnClientDisconnectCallback += OnClientDisconnected;
        }

        // ------------------------------------------------------------------ menunun kullandigi komutlar

        /// <summary>Bu bilgisayarda cok oyunculu oyun kurar (sunucu + oyuncu), secilen modda.</summary>
        public bool Host(GameMode mode = GameMode.Survival)
        {
            Offline = false;
            Outbreak.SetMode(mode);
            transport.SetConnectionData("127.0.0.1", Port, "0.0.0.0");   // her ag kartindan baglantiyi dinle
            bool ok = NM.StartHost();
            if (ok) StartServerSystems();
            else Outbreak.SetMode(GameMode.Roam);
            return ok;
        }

        /// <summary>Tek oyuncu: sadece bu bilgisayarda (127.0.0.1) dinler, baska oyuncu kabul etmez.</summary>
        public bool HostOffline(GameMode mode = GameMode.Survival)
        {
            Offline = true;
            Outbreak.SetMode(mode);
            offlineStart = Time.timeAsDouble;
            transport.SetConnectionData("127.0.0.1", OfflinePort, "127.0.0.1");
            bool ok = NM.StartHost();
            if (ok) StartServerSystems();
            else { Offline = false; Outbreak.SetMode(GameMode.Roam); }
            return ok;
        }

        /// <summary>Saat, zombiler ve ganimet sadece sunucuda ve sadece Hayatta kalma modunda calisir (kendi icinde moda bakarlar).</summary>
        static void StartServerSystems() { WorldClock.ServerSpawn(); SaveSystem.ServerLoadWorld(); ZombieDirector.StartServer(); LootDirector.StartServer(); }

        // ------------------------------------------------------------------ oyun modunu katilanlara bildirme
        // Katilan oyuncu modu bilmez: sunucu baglanti kurulunca ona kisa bir mesajla bildirir.
        const string ModeMessage = "mf_mode";

        void SendModeTo(ulong clientId)
        {
            using var w = new FastBufferWriter(4, Allocator.Temp);
            w.WriteValueSafe((byte)Outbreak.Mode);
            NM.CustomMessagingManager.SendNamedMessage(ModeMessage, clientId, w, NetworkDelivery.ReliableSequenced);
        }

        void ListenForMode()
        {
            NM.CustomMessagingManager.RegisterNamedMessageHandler(ModeMessage, (sender, reader) =>
            {
                reader.ReadValueSafe(out byte m);
                Outbreak.SetMode((GameMode)m);
            });
        }

        /// <summary>Verilen IP'deki oyuna katilir. Sonuc Connected / Disconnected olaylariyla gelir.</summary>
        public bool Join(string ip)
        {
            Offline = false;
            ip = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
            transport.SetConnectionData(ip, Port);
            bool ok = NM.StartClient();
            if (ok) { ListenForMode(); ResourceNodes.ListenClient(); }   // sunucu modu ve kesilmis agaclari baglaninca gonderir
            return ok;
        }

        public void Leave()
        {
            SaveSystem.SaveAll();       // cikmadan once dunyayi ve karakteri kaydet (Asama 19)
            SaveSystem.ServerStop();
            JoinCode = null;
            if (Online) NM.Shutdown();
            ZombieDirector.Stop();
            LootDirector.Stop();
            Offline = false;
            Outbreak.SetMode(GameMode.Roam);   // menu arka plani
            Time.timeScale = 1f;
            wasConnected = false;
            Disconnected?.Invoke("");
        }

        // ------------------------------------------------------------------ sunucu tarafi

        void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
        {
            bool full = NM.ConnectedClientsIds.Count >= MaxPlayers;
            bool solo = Offline && req.ClientNetworkId != NetworkManager.ServerClientId;   // tek oyunculu oyuna kimse katilamaz
            res.Approved = !full && !solo;
            res.Reason = solo ? "Bu oyun tek oyunculu." : full ? $"Sunucu dolu ({MaxPlayers}/{MaxPlayers} oyuncu)." : "";
            res.CreatePlayerObject = true;
        }

        void OnClientConnected(ulong id)
        {
            Debug.Log($"Marmara Forum: baglandi id={id} (sunucu={NM.IsServer})");
            if (NM.IsServer && id != NM.LocalClientId) { SendModeTo(id); ResourceNodes.SendStateTo(id); }   // katilan oyuncuya mod + kesilmis agaclar
            if (id == NM.LocalClientId) { wasConnected = true; Connected?.Invoke(); }
        }

        bool wasConnected;   // bu oturumda sunucuya gercekten baglandik mi? (hata mesajini secmek icin)

        void OnClientDisconnected(ulong id)
        {
            // istemci: kendi baglantimiz koptu (sunucu kapandi, reddedildi veya ag sorunu)
            if (!NM.IsServer && id == NM.LocalClientId)
            {
                string reason = NM.DisconnectReason;
                // Netcode'un kendi teknik mesajlari "[Disconnect Event]..." diye baslar; oyuncuya anlasilir metin goster.
                // Sunucunun bilerek gonderdigi nedenler (or. "Sunucu dolu") oldugu gibi kalir.
                if (string.IsNullOrEmpty(reason) || reason.StartsWith("["))
                    reason = wasConnected
                        ? "Sunucuyla baglanti kesildi (host oyunu kapatmis olabilir)."
                        : "Oyun bulunamadi. " + LastTransportHint;
                wasConnected = false;
                SaveSystem.SaveCharacter();   // host oyunu kapatti: karakterimizi kaydet
                Outbreak.SetMode(GameMode.Roam);
                Disconnected?.Invoke(reason);
            }
        }

        // ------------------------------------------------------------------ oyun ici: cevrimici sayaci, F10 ile cikis

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (Online && !PlayerController.InMenu && kb != null && kb.f10Key.wasPressedThisFrame) Leave();
            if (Online && NM.IsServer) ResourceNodes.ServerTick();   // kesilen agaclarin yeniden buyumesi
        }

        GUIStyle hudStyle;
        void OnGUI()
        {
            if (!Online || Offline || PlayerController.InMenu) return;   // tek oyuncuda cevrimici sayaci yok
            hudStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
            string role = NM.IsHost ? "Host" : "İstemci";
            string names = string.Join(", ", NetPlayer.All.ConvertAll(p => p ? p.DisplayName : "?"));
            string code = NM.IsHost && JoinCode != null ? $"\nDavet kodu: <color=#F07A2A>{JoinCode}</color>  (panoya kopyalandı)" : "";
            hudStyle.richText = true;
            GUI.Label(new Rect(Screen.width - 620, 10, 600, 80), $"Çevrimiçi ({role}): {NetPlayer.All.Count}/{MaxPlayers}  •  F10: oyundan çık\n{names}{code}", hudStyle);
        }

        /// <summary>Baglanti denemesi hic baslamadan basarisiz olursa (orn. gecersiz IP) menu bunu kullanir.</summary>
        public static string LastTransportHint => "IP adresini ve host'un oyunu kurdugunu kontrol edin. Ayni agda degilseniz host'un 7777 UDP portu acik olmali.";
    }
}

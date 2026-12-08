using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    // =================================================================== kayit dosyalarinin icerigi (JSON, Asama 19)

    /// <summary>Dunya kaydi: oyunu kuranin (host) bilgisayarinda durur. Saat + insa edilen her parca.</summary>
    [System.Serializable]
    public class WorldSave
    {
        public int version = 1;
        public double elapsed;                      // 1. gun 06:00'dan beri gecen oyun saniyesi
        public List<PieceSave> pieces = new List<PieceSave>();
    }

    [System.Serializable]
    public class PieceSave
    {
        public int kind; public Vector3 pos; public Quaternion rot; public int hp; public bool open;
    }

    /// <summary>Karakter kaydi: her oyuncunun KENDI bilgisayarinda durur (yetenekler zaten ayrica kayitli).</summary>
    [System.Serializable]
    public class CharSave
    {
        public int version = 1;
        public List<int> inv = new List<int>();     // her yuva icin 3 sayi: esya, adet, sarjordeki mermi
        public int hp = NetPlayer.MaxHealth, food = NetPlayer.MaxFood, water = NetPlayer.MaxWater;
        public bool hasPos; public Vector3 pos; public float yaw;
        public bool hasBed; public Vector3 bed;     // dogma yatagi nerede (yatak dunyayla birlikte yuklenir)
    }

    /// <summary>
    /// Kayit sistemi (Asama 19). Sadece Hayatta kalma modu kaydedilir.
    ///  - DUNYA (host'ta): saat ve yapilar. Oyun kurulunca yuklenir.
    ///  - KARAKTER (herkeste): envanter, can/aclik/su, konum, yatak. Oyuna girince sunucuya gonderilir.
    /// Ne zaman: her 60 sn'de bir, menuye donunce, oyunu kapatinca ve baglanti kopunca.
    /// Dosyalar: %USERPROFILE%/AppData/LocalLow/.../kayit/dunya.json ve karakter.json
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        const float AutoSaveEvery = 60f;
        static string Dir => Path.Combine(Application.persistentDataPath, "kayit");
        static string WorldPath => Path.Combine(Dir, "dunya.json");
        static string CharPath => Path.Combine(Dir, "karakter.json");

        static bool worldReady;      // (sunucu) dunya yuklendi/yeni basladi: artik kaydedilebilir
        float nextAuto;
        static float savedAt = -100f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { worldReady = false; savedAt = -100f; }

        // =================================================================== menu icin

        public static bool HasWorld => File.Exists(WorldPath);

        /// <summary>Kayitli dunyanin ozeti (menude gosterilir). Kayit yoksa false.</summary>
        public static bool WorldSummary(out int day, out int pieces)
        {
            day = 0; pieces = 0;
            var w = Read<WorldSave>(WorldPath);
            if (w == null) return false;
            day = (int)(w.elapsed / WorldClock.Cycle) + 1;
            pieces = w.pieces?.Count ?? 0;
            return true;
        }

        /// <summary>Yeni dunya: dunya ve karakter kaydi silinir (yetenekler kalir).</summary>
        public static void DeleteAll()
        {
            try { if (File.Exists(WorldPath)) File.Delete(WorldPath); if (File.Exists(CharPath)) File.Delete(CharPath); }
            catch (System.Exception e) { Debug.LogWarning("Kayit silinemedi: " + e.Message); }
        }

        // =================================================================== dunya (sunucu)

        /// <summary>(Sunucu) Oyun kurulurken: kayitli dunya varsa saati ve yapilari geri getirir.</summary>
        public static void ServerLoadWorld()
        {
            worldReady = false;
            if (!Outbreak.Enabled || !NetGame.NM || !NetGame.NM.IsServer) return;
            var w = Read<WorldSave>(WorldPath);
            if (w != null)
            {
                if (WorldClock.Instance) WorldClock.Instance.ServerSetElapsed(w.elapsed);
                int n = 0;
                foreach (var p in w.pieces)
                {
                    if (p.kind <= 0 || BuildDB.Get((PieceId)p.kind) == null) continue;
                    if (Structure.ServerSpawn((PieceId)p.kind, p.pos, p.rot, p.hp, p.open)) n++;
                }
                Debug.Log($"Marmara Forum: dunya yuklendi (gun {(int)(w.elapsed / WorldClock.Cycle) + 1}, {n} yapi)");
            }
            worldReady = true;
        }

        /// <summary>(Sunucu) Dunyayi diske yazar.</summary>
        public static void ServerSaveWorld()
        {
            if (!worldReady || !Outbreak.Enabled || !NetGame.NM || !NetGame.NM.IsServer || !WorldClock.Running) return;
            var w = new WorldSave { elapsed = WorldClock.Elapsed };
            foreach (var s in Structure.All)
            {
                if (!s || !s.IsSpawned || s.Kind == PieceId.None) continue;
                w.pieces.Add(new PieceSave { kind = (int)s.Kind, pos = s.transform.position, rot = s.transform.rotation, hp = s.Hp, open = s.IsOpen });
            }
            Write(WorldPath, w);
        }

        // =================================================================== karakter (sahip)

        public static CharSave LoadCharacter() => Read<CharSave>(CharPath);

        public static void SaveCharacter()
        {
            if (LaunchArgs.Bot || !Outbreak.Enabled) return;   // test botlari senin kaydini bozmasin
            var np = NetPlayer.Local;
            if (!np || !np.IsSpawned) return;
            var c = np.BuildCharSave();
            if (c != null) Write(CharPath, c);
        }

        /// <summary>Hepsini kaydet (dunya: sadece host). Menuye donus, oyunu kapatma, otomatik kayit.</summary>
        public static void SaveAll()
        {
            if (!NetGame.Online || !Outbreak.Enabled) return;
            ServerSaveWorld();
            SaveCharacter();
            savedAt = Time.unscaledTime;
        }

        /// <summary>(Sunucu) Oyun kapaninca: sonraki oyun yeniden yuklesin.</summary>
        public static void ServerStop() => worldReady = false;

        // =================================================================== otomatik kayit + kucuk "Kaydedildi" yazisi

        void Update()
        {
            if (!NetGame.Online || !Outbreak.Enabled || PlayerController.InMenu) { nextAuto = Time.unscaledTime + AutoSaveEvery; return; }
            if (Time.unscaledTime >= nextAuto) { nextAuto = Time.unscaledTime + AutoSaveEvery; SaveAll(); }
        }

        void OnApplicationQuit() => SaveAll();

        GUIStyle style;
        void OnGUI()
        {
            if (Time.unscaledTime - savedAt > 2f || PlayerController.InMenu) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
            style.normal.textColor = new Color(0.62f, 0.89f, 0.62f, 0.9f);
            GUI.Label(new Rect(Screen.width - 260, Screen.height - 40, 240, 26), "Oyun kaydedildi", style);
        }

        // =================================================================== dosya

        static T Read<T>(string path) where T : class
        {
            try { return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null; }
            catch (System.Exception e) { Debug.LogWarning($"Kayit okunamadi ({path}): {e.Message}"); return null; }
        }

        /// <summary>Once gecici dosyaya yazar, sonra yerine koyar: yazarken oyun kapanirsa eski kayit bozulmaz.</summary>
        static void Write(string path, object data)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (System.Exception e) { Debug.LogWarning($"Kayit yazilamadi ({path}): {e.Message}"); }
        }
    }

    /// <summary>Karakter kaydinin oyuncu tarafi: kaydi olusturma, oyuna girince sunucuya gonderme, sunucuda uygulama.</summary>
    public partial class NetPlayer
    {
        bool charLoaded;                 // (sunucu) kayit bir kez kabul edilir
        Vector3 pendingBedPos;           // (sunucu) kayitli yatak: dunya yuklenince bulunur
        float pendingBedUntil;

        /// <summary>(Sahip) Oyuna girince kayitli karakteri sunucuya bildir. Mod sunucuda kontrol edilir.</summary>
        void SaveSpawn()
        {
            if (!IsOwner || LaunchArgs.Bot) return;
            var c = SaveSystem.LoadCharacter();
            if (c != null) LoadCharRpc(JsonUtility.ToJson(c));
        }

        /// <summary>(Sahip) Su anki durumdan kayit olusturur.</summary>
        public CharSave BuildCharSave()
        {
            var c = new CharSave();
            for (int i = 0; i < InventoryCount; i++) { var s = Slot(i); c.inv.Add(s.id); c.inv.Add(s.count); c.inv.Add(s.ammo); }
            if (!IsDead)   // olu kaydedilirse: dolu can, konum yok (yatakta / baslangicta dogar)
            {
                c.hp = health.Value; c.food = Food; c.water = Water;
                var pc = PlayerController.Instance;
                if (pc) { c.hasPos = true; c.pos = pc.transform.position; c.yaw = pc.transform.eulerAngles.y; }
            }
            if (spawnBed.Value != 0 && NetworkManager && NetworkManager.SpawnManager != null
                && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(spawnBed.Value, out var no) && no)
            { c.hasBed = true; c.bed = no.transform.position; }
            return c;
        }

        [Rpc(SendTo.Server)]
        void LoadCharRpc(string json)
        {
            if (charLoaded || !Outbreak.Enabled) return;
            charLoaded = true;
            CharSave c;
            try { c = JsonUtility.FromJson<CharSave>(json); } catch { return; }
            if (c == null) return;

            // envanter
            bool any = false;
            for (int i = 0; i < Slots && i < inventory.Count; i++)
            {
                int k = i * 3;
                var st = ItemStack.Empty;
                if (c.inv != null && k + 2 < c.inv.Count)
                {
                    int id = c.inv[k], n = c.inv[k + 1], ammo = c.inv[k + 2];
                    var def = ItemDB.Get((ItemId)id);
                    if (id > 0 && def != null && n > 0) { st = new ItemStack((ItemId)id, Mathf.Min(n, Mathf.Max(1, def.maxStack)), Mathf.Max(0, ammo)); any = true; }
                }
                inventory[i] = st;
            }
            if (!any) GiveStarter();

            // can, aclik, su
            health.Value = Mathf.Clamp(c.hp, 1, MaxHealth);
            serverFood = Mathf.Clamp(c.food, 0, MaxFood); serverWater = Mathf.Clamp(c.water, 0, MaxWater);
            PublishSurvival();

            // yatak: yapilar henuz yuklenmemis olabilir (host'un oyuncusu dunyadan once dogar), biraz bekle
            if (c.hasBed) { pendingBedPos = c.bed; pendingBedUntil = Time.time + 15f; }

            CharLoadedRpc(c.hasPos, c.pos, c.yaw);
        }

        [Rpc(SendTo.Owner)]
        void CharLoadedRpc(bool hasPos, Vector3 pos, float yaw)
        {
            var pc = PlayerController.Instance;
            if (hasPos && pc) pc.Teleport(pos + Vector3.up * 0.1f, yaw);
            ShowToast("Kaldığın yerden devam ediyorsun");
        }

        /// <summary>(Sunucu, her kare) Kayitli yatagi bul.</summary>
        void SaveServerUpdate()
        {
            if (!IsServer || pendingBedUntil <= 0f) return;
            if (Time.time > pendingBedUntil) { pendingBedUntil = 0f; return; }
            foreach (var s in Structure.All)
                if (s && s.IsSpawned && s.Kind == PieceId.Bed && (s.transform.position - pendingBedPos).sqrMagnitude < 0.5f * 0.5f)
                { spawnBed.Value = s.NetworkObjectId; pendingBedUntil = 0f; return; }
        }
    }
}

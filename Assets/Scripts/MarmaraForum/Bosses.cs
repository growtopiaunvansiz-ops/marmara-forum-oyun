using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>Bir boss: adi, yeri, gucu, gorunusu ve yenince biraktiklari.</summary>
    public class BossDef
    {
        public byte id; public string name, where;
        public Vector3 home;               // dogdugu ve etrafinda dolastigi yer (en yakin yurunebilir nokta aranir)
        public int hp, hpPerPlayer;        // can: taban + fazladan her oyuncu icin ek
        public float dmgMul, speed, scale, girth;
        public string jacket, inner, pants; // kiyafet renkleri
        public ItemStack[] drops;
    }

    /// <summary>
    /// Bosslar (Asama 17): tehlikeli bolgelerde birer guclu zombi. Yenen oyuncular baska yerde bulunmayan bir odul alir.
    ///   Kasap (AVM ici)        : beyaz kanli onluklu. Birakir: Kasap Satiri (75 hasar), ilk yardim, mermi.
    ///   Hurdaci (Depolar)      : turuncu tulumlu dev. Birakir: Agir Zincir (tezgahta Balyoz yapilir), metal, civi.
    /// Ikisi de ara sira yere vurur: 0.9 sn once hirlar, cevresindeki herkese hasar verir (uzaklasan kurtulur).
    /// Bir oyuncu bossun bolgesine yaklasinca (80 m) dogar; kimse kalmayinca (170 m) kaybolur ve cani yenilenir.
    /// Olunce 20 dakika sonra yeniden dogar. Sadece sunucu yonetir; zombi olarak aga gider (Zombie.cs).
    /// </summary>
    public static class Bosses
    {
        public const float Leash = 45f, SlamRadius = 4.5f, SlamCooldown = 9f, SlamDamage = 22f;
        const float WakeRange = 80f, SleepRange = 170f, RespawnDelay = 1200f;

        public static readonly BossDef[] All =
        {
            new BossDef
            {
                id = 1, name = "Kasap", where = "AVM İçi", home = MallGenerator.InteriorSpawn + new Vector3(7f, 0f, 45f),   // gercek AVM ici (kapidan isinlanilan yer); eskiden dis kabuktaydi ve girisi tikiyordu
                hp = 1100, hpPerPlayer = 400, dmgMul = 1.6f, speed = 3.1f, scale = 1.5f, girth = 1.5f,
                jacket = "#D8D2C4", inner = "#7A1410", pants = "#2A2A2E",
                drops = new[] { new ItemStack(ItemId.Cleaver, 1), new ItemStack(ItemId.Medkit, 2), new ItemStack(ItemId.Ammo9mm, 30), new ItemStack(ItemId.Shells, 10) },
            },
            new BossDef
            {
                id = 2, name = "Hurdacı", where = "Depolar ve Dere", home = new Vector3(190f, 0f, 312f),
                hp = 1400, hpPerPlayer = 500, dmgMul = 1.8f, speed = 2.7f, scale = 1.7f, girth = 1.3f,
                jacket = "#C2611E", inner = "#3A3A3A", pants = "#C2611E",
                drops = new[] { new ItemStack(ItemId.HeavyChain, 1), new ItemStack(ItemId.Metal, 10), new ItemStack(ItemId.Nails, 40) },
            },
        };

        public static BossDef Get(byte id)
        {
            if (id == 0) return null;
            foreach (var b in All) if (b.id == id) return b;
            return null;
        }

        // ---- sunucu durumu
        static readonly Dictionary<byte, Zombie> alive = new Dictionary<byte, Zombie>();
        static readonly Dictionary<byte, float> respawnAt = new Dictionary<byte, float>();
        static float nextTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetServer() { alive.Clear(); respawnAt.Clear(); nextTick = 0f; }

        /// <summary>(Sunucu, ZombieDirector her 0.5 sn) Bosslari uyandirir / uyutur.</summary>
        public static void ServerTick(GameObject prefab, List<NetPlayer> players)
        {
            if (!Outbreak.Enabled || !prefab || Time.time < nextTick) return;
            nextTick = Time.time + 2f;
            foreach (var b in All)
            {
                alive.TryGetValue(b.id, out var z);
                if (z && z.IsSpawned)
                {
                    // kimse yakinda degilse kaybolur (dunyayi bos yere calistirmasin); oldugunde ceset kendisi kalkar
                    if (!z.IsDead && ZombieDirector.NearestPlayer(z.transform.position) > SleepRange) { z.ServerRemove(); alive.Remove(b.id); }
                    continue;
                }
                alive.Remove(b.id);
                if (respawnAt.TryGetValue(b.id, out var t) && Time.time < t) continue;
                if (!NavMesh.SamplePosition(b.home, out var hit, 30f, NavMesh.AllAreas)) continue;
                float near = ZombieDirector.NearestPlayer(hit.position);
                if (near > WakeRange || near < 20f) continue;   // uzaktaysan uyur; dibindeysen gozunun onunde belirmesin

                var go = Object.Instantiate(prefab, hit.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                var nz = go.GetComponent<Zombie>();
                nz.pendingLook = 9000 + b.id * 77;
                nz.pendingBoss = b.id;
                int extra = Mathf.Max(0, players.Count - 1);
                nz.pendingMaxHp = b.hp + b.hpPerPlayer * extra;
                go.GetComponent<NetworkObject>().Spawn(true);
                alive[b.id] = nz;
                foreach (var p in players)
                    if (p && Vector3.Distance(p.transform.position, hit.position) < WakeRange + 20f)
                        p.ServerToast($"<color=#FF6A4A>{b.name}</color> yakında bir yerde... ({b.where})");
            }
        }

        /// <summary>(Sunucu, sadece editor testi) Kasap'i verilen noktanin yakinina getirir.</summary>
        public static bool ServerDebugSpawn(GameObject prefab, Vector3 near, List<NetPlayer> players)
        {
            if (!Outbreak.Enabled || !prefab) return false;
            var b = All[0];
            if (alive.TryGetValue(b.id, out var old) && old && old.IsSpawned) old.ServerRemove();
            if (!NavMesh.SamplePosition(near, out var hit, 10f, NavMesh.AllAreas)) return false;
            var go = Object.Instantiate(prefab, hit.position, Quaternion.identity);
            var nz = go.GetComponent<Zombie>();
            nz.pendingLook = 9000 + b.id * 77; nz.pendingBoss = b.id; nz.pendingMaxHp = b.hp;
            go.GetComponent<NetworkObject>().Spawn(true);
            alive[b.id] = nz;
            return true;
        }

        /// <summary>(Sunucu) Boss oldu: odulu yere birakir, yakindakilere XP verir, herkese duyurur.</summary>
        public static void ServerOnBossDied(Zombie z, NetPlayer killer)
        {
            var b = z.Boss;
            if (b == null) return;
            alive.Remove(b.id);
            respawnAt[b.id] = Time.time + RespawnDelay;
            if (LootDirector.Instance) LootDirector.Instance.Spawn(z.transform.position, true, -1, b.drops);
            foreach (var p in NetPlayer.All)
            {
                if (!p) continue;
                bool near = Vector3.Distance(p.transform.position, z.transform.position) < 40f;
                if (near) p.ServerAddXp(Skill.Melee, 120f);   // savasa katilanlar (yakindakiler) odul XP'si alir
                p.ServerToast(near
                    ? $"<color=#FFD24A>{b.name} yenildi!</color> Ödül çantası yerde (E: al)"
                    : $"<color=#FFD24A>{b.name} yenildi</color> ({(killer ? killer.DisplayName : "biri")})");
            }
        }
    }

    /// <summary>Boss yere vurunca yerde genisleyip kaybolan halka (sadece gorsel).</summary>
    public class SlamRing : MonoBehaviour
    {
        static Material mat;
        float t, radius;
        Transform disc;

        public static void Spawn(Vector3 pos, float radius)
        {
            if (!mat) mat = B.Glass(new Color(0.55f, 0.45f, 0.35f), 0.6f, 0.1f);
            var go = new GameObject("SlamRing");
            go.transform.position = pos + Vector3.up * 0.05f;
            var r = go.AddComponent<SlamRing>();
            r.radius = radius;
            r.disc = B.Cyl(go.transform, Vector3.zero, 0.5f, 0.05f, mat, false, null, "Dust", false).transform;
        }

        void Update()
        {
            t += Time.deltaTime / 0.45f;
            if (t >= 1f) { Destroy(gameObject); return; }
            float s = Mathf.Lerp(0.3f, radius * 2f, Mathf.Sqrt(t));
            disc.localScale = new Vector3(s, 1f - t * 0.8f, s);
        }
    }

    /// <summary>Yakindaki (45 m) canli bossun adi ve can cubugu: ekranin ustunde. Sadece kendi oyuncumuz icin.</summary>
    public class BossHUD : MonoBehaviour
    {
        GameObject root;
        Image fill;
        Text label;
        const float W = 520f;

        void Start()
        {
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true;
            cv.sortingOrder = 112;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            root = Rect(transform, "BossBar", new Vector2(0, -92), new Vector2(W + 6, 18), new Color(0, 0, 0, 0.7f)).gameObject;
            var fr = Rect(root.transform, "Fill", new Vector2(-W / 2f, 0), new Vector2(W, 12), new Color(0.78f, 0.12f, 0.08f));
            fr.rectTransform.anchorMin = fr.rectTransform.anchorMax = fr.rectTransform.pivot = new Vector2(0f, 0.5f);
            fr.rectTransform.anchoredPosition = new Vector2(3, 0);
            fill = fr;
            var go = new GameObject("Name", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(root.transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(0, 12); r.sizeDelta = new Vector2(W, 26);
            label = go.GetComponent<Text>();
            label.font = B.Font; label.fontSize = 19; label.fontStyle = FontStyle.Bold; label.alignment = TextAnchor.LowerCenter;
            label.color = Color.white; label.raycastTarget = false; label.supportRichText = true;
            go.GetComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            root.SetActive(false);
        }

        void Update()
        {
            var np = NetPlayer.Local;
            if (!np) { Destroy(gameObject); return; }
            Zombie best = null; float bd = 45f;
            if (!PlayerController.InMenu)
                foreach (var z in Zombie.All)
                {
                    if (!z || !z.IsBoss || z.IsDead) continue;
                    float d = Vector3.Distance(z.transform.position, np.transform.position);
                    if (d < bd) { bd = d; best = z; }
                }
            if (root.activeSelf != (best != null)) root.SetActive(best != null);
            if (!best) return;
            float f = Mathf.Clamp01(best.Hp / (float)Mathf.Max(1, best.MaxHpNow));
            fill.rectTransform.sizeDelta = new Vector2(W * f, 12);
            label.text = $"<color=#FF6A4A>{best.Boss?.name?.ToUpper(new System.Globalization.CultureInfo("tr-TR"))}</color>  <size=14>{best.Hp} / {best.MaxHpNow}</size>";
        }

        static Image Rect(Transform parent, string name, Vector2 pos, Vector2 size, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return img;
        }
    }
}

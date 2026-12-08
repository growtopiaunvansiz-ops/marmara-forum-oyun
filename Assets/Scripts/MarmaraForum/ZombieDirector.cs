using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace MarmaraForum
{
    /// <summary>
    /// SUNUCU tarafi zombi yoneticisi: zombi nufusunu oyuncularin etrafinda tutar.
    /// - Oyuncularin 28-60 m uzaginda, yurunebilir bir noktada ve oyuncunun gormedigi yerde zombi dogurur.
    /// - Tum oyunculardan 110 m'den uzaga dusen zombiyi kaldirir (dunyanin her yerini doldurmadan acik dunya hissi).
    /// - Nufus: 18 + oyuncu basina 6 (9 oyuncuda 72). Gece 1.5 kati. Ayarlar Outbreak.cs'de.
    /// - Gece surusu (Asama 9): her gece 3 dalga (21:00, 00:00, 03:00). Suru tek bir yonden gelir ve ussun (oyuncunun
    ///   yakinindaki insa edilmis yapilar) ya da oyuncunun uzerine yurur. Buyuklugu gun sayisi ve oyuncu sayisiyla artar.
    /// Sadece host'ta calisir; NetGame sunucu baslayinca olusturur.
    /// </summary>
    public class ZombieDirector : MonoBehaviour
    {
        public static ZombieDirector Instance { get; private set; }
        public static GameObject Prefab;   // NetGame doldurur (Resources/Network/Zombie)

        float nextTick;
        int seedCounter = 1;

        // gece surusu
        const int MaxTotalZombies = 110;                   // performans siniri (normal + suru)
        readonly HashSet<int> wavesDone = new HashSet<int>();
        int hordeLeft; Vector3 hordeGoal, hordeFrom; NetPlayer hordeChase;
        bool wasNight;

        public static void StartServer()
        {
            if (Instance || !Outbreak.Enabled) return;
            WorldNavMesh.BuildIfNeeded();
            var go = new GameObject("ZombieDirector");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ZombieDirector>();
        }

        public static void Stop()
        {
            if (Instance) Destroy(Instance.gameObject);
            Instance = null;
            Bosses.ResetServer();
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!nm || !nm.IsServer || !WorldNavMesh.Ready || !Prefab) return;
            if (Time.time < nextTick) return;
            nextTick = Time.time + 0.5f;

            var players = NetPlayer.All;
            if (players.Count == 0) return;

            bool night = WorldClock.IsNight;
            Horde(players, night);

            // 1) uzaklasanlari kaldir (suru zombileri gece boyunca kalir)
            for (int i = Zombie.All.Count - 1; i >= 0; i--)
            {
                var z = Zombie.All[i];
                if (z && !z.IsHorde && !z.IsBoss && NearestPlayer(z.transform.position) > Outbreak.DespawnDistance) z.ServerRemove();
            }

            // 2) eksik varsa her turda en fazla 2 tane dogur (birden hepsi belirmesin). Gece nufus 1.5 kat.
            int cap = Outbreak.ZombiesBase + Outbreak.ZombiesPerPlayer * players.Count;
            if (night) cap = cap * 3 / 2;
            // bolge (Asama 16): oyuncularin bulundugu bolgelerin ortalama kalabaligi (parkta az, AVM icinde cok)
            float dens = 0f; int alivePlayers = 0;
            foreach (var p in players) if (p) { dens += DangerZones.At(p.transform.position).density; alivePlayers++; }
            if (alivePlayers > 0) cap = Mathf.Max(3, Mathf.RoundToInt(cap * dens / alivePlayers));
            int normal = 0; foreach (var z in Zombie.All) if (z && !z.IsHorde && !z.IsBoss) normal++;
            Bosses.ServerTick(Prefab, players);   // Asama 17: tehlikeli bolgelerin bosslari
            for (int n = 0; n < 2 && normal < cap && Zombie.All.Count < MaxTotalZombies; n++, normal++)
                if (!TrySpawn(players)) break;
        }

        // =================================================================== gece surusu

        void Horde(List<NetPlayer> players, bool night)
        {
            // sabah: suru dagilir
            if (!night && wasNight)
            {
                foreach (var z in Zombie.All) if (z) z.ServerEndHorde();
                hordeLeft = 0;
            }
            wasNight = night;
            if (!night) return;

            int day = WorldClock.Day;
            float np = WorldClock.NightProgress;
            for (int i = 0; i < WorldClock.WaveAt.Length; i++)
            {
                if (np < WorldClock.WaveAt[i] || !wavesDone.Add(day * 10 + i)) continue;
                if (np > WorldClock.WaveAt[i] + 0.15f) continue;   // cok gec kalinmis dalga (ileri sarma) atlanir
                StartWave(players, day, i);
            }

            // bekleyen suru zombilerini azar azar dogur (oyun takilmasin): her turda 3
            for (int n = 0; n < 3 && hordeLeft > 0 && Zombie.All.Count < MaxTotalZombies; n++)
            {
                if (hordeChase && (hordeChase.IsDead || !hordeChase.IsSpawned)) hordeChase = null;
                if (SpawnHordeZombie()) hordeLeft--;
                else { hordeLeft--; }   // yer bulunamadi: bu zombi gelmez
            }
        }

        void StartWave(List<NetPlayer> players, int day, int wave)
        {
            var alive = players.FindAll(p => p && !p.IsDead);
            if (alive.Count == 0) return;
            var p = alive[Random.Range(0, alive.Count)];

            // oyuncunun yakininda (60 m) bir us varsa suru usse gider; yoksa dogrudan oyuncunun pesine duser
            Structure baseHit = null; float bd = 60f;
            foreach (var s in Structure.All)
            {
                if (!s) continue;
                float d = Vector3.Distance(s.transform.position, p.transform.position);
                if (d < bd) { bd = d; baseHit = s; }
            }
            if (baseHit)
            {
                Vector3 sum = Vector3.zero; int n = 0;
                foreach (var s in Structure.All)
                    if (s && Vector3.Distance(s.transform.position, baseHit.transform.position) < 25f) { sum += s.transform.position; n++; }
                hordeGoal = sum / Mathf.Max(1, n);
                hordeChase = null;
            }
            else { hordeGoal = p.transform.position; hordeChase = p; }

            Vector2 dir = Random.insideUnitCircle.normalized;
            hordeFrom = new Vector3(dir.x, 0, dir.y);
            int size = 6 + 3 * (day - 1) + 2 * alive.Count + 2 * wave;
            hordeLeft = Mathf.Min(size, 30);
            Debug.Log($"Marmara Forum: gece {day}, {wave + 1}. dalga: {hordeLeft} zombi -> {(baseHit ? "us" : p.DisplayName)}");
        }

        bool SpawnHordeZombie()
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                // suru tek yonden gelir: ana yonun +-40 derece cevresinde, hedeften 45-65 m uzakta
                Vector3 d = Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * hordeFrom;
                Vector3 guess = hordeGoal + d * Random.Range(45f, 65f);
                if (!NavMesh.SamplePosition(guess, out var hit, 5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - hordeGoal.y) > 4f) continue;
                if (NearestPlayer(hit.position) < 25f || SeenByAnyPlayer(hit.position)) continue;

                var go = Instantiate(Prefab, hit.position, Quaternion.LookRotation(-d));
                var z = go.GetComponent<Zombie>();
                z.pendingLook = seedCounter++ * 7349 + Random.Range(0, 1000);
                ApplyZone(z, hit.position, true);
                go.GetComponent<NetworkObject>().Spawn(true);
                z.ServerHorde(hordeChase ? hordeChase.transform.position : hordeGoal, hordeChase);
                return true;
            }
            return false;
        }

        bool TrySpawn(List<NetPlayer> players)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var p = players[Random.Range(0, players.Count)];
                if (!p) continue;
                Vector2 dir = Random.insideUnitCircle.normalized;
                float dist = Random.Range(Outbreak.SpawnMin, Outbreak.SpawnMax);
                Vector3 guess = p.transform.position + new Vector3(dir.x, 0, dir.y) * dist;
                // ayni katta kalsin: oyuncunun yuksekliginde ara
                if (!NavMesh.SamplePosition(guess, out var hit, 4f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - p.transform.position.y) > 3f) continue;
                if (NearestPlayer(hit.position) < Outbreak.SpawnMin * 0.8f) continue;
                if (SeenByAnyPlayer(hit.position)) continue;
                if (Random.value > DangerZones.At(hit.position).density) continue;   // sakin bolgede (park) daha az zombi dogar

                var go = Instantiate(Prefab, hit.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                var z = go.GetComponent<Zombie>();
                z.pendingLook = seedCounter++ * 7349 + Random.Range(0, 1000);   // gorunus tohumu: spawn sirasinda herkese gider
                ApplyZone(z, hit.position, false);
                go.GetComponent<NetworkObject>().Spawn(true);
                return true;
            }
            return false;
        }

        /// <summary>(Asama 16) Dogdugu bolgeye gore zombinin cani, vurus gucu ve gorunusu (guclu = iri).
        /// Gece surusu parkta da en az normal gucte gelir (ussu basan asil tehdit).</summary>
        static void ApplyZone(Zombie z, Vector3 pos, bool horde)
        {
            var zone = DangerZones.At(pos);
            float hp = horde ? Mathf.Max(1f, zone.hpMul) : zone.hpMul, dmg = horde ? Mathf.Max(1f, zone.dmgMul) : zone.dmgMul;
            z.pendingHpMul = hp; z.pendingDmgMul = dmg;
            z.pendingLook &= Zombie.StrongBit - 1;
            if (hp > 1.2f) z.pendingLook |= Zombie.StrongBit;
        }

        public static float NearestPlayer(Vector3 pos)
        {
            float best = float.MaxValue;
            foreach (var p in NetPlayer.All)
                if (p) best = Mathf.Min(best, Vector3.Distance(p.transform.position, pos));
            return best;
        }

        /// <summary>Zombi oyuncunun gozunun onunde "aniden belirmesin": oyuncunun baktigi yonde ve arada engel yoksa orada dogurma.</summary>
        static bool SeenByAnyPlayer(Vector3 pos)
        {
            Vector3 head = pos + Vector3.up * 1.6f;
            foreach (var p in NetPlayer.All)
            {
                if (!p) continue;
                Vector3 to = pos - p.transform.position; to.y = 0;
                if (Vector3.Angle(p.transform.forward, to) > 65f) continue;   // oyuncunun arkasinda / yaninda: gormuyor
                Vector3 eye = p.transform.position + Vector3.up * 1.65f;
                if (!Physics.Linecast(eye, head, out var h, ~0, QueryTriggerInteraction.Ignore) || h.distance > Vector3.Distance(eye, head) - 0.5f)
                    return true;
            }
            return false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

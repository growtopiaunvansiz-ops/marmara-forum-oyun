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
    /// - Nufus: 18 + oyuncu basina 6 (9 oyuncuda 72). Ayarlar Outbreak.cs'de.
    /// Sadece host'ta calisir; NetGame sunucu baslayinca olusturur.
    /// </summary>
    public class ZombieDirector : MonoBehaviour
    {
        public static ZombieDirector Instance { get; private set; }
        public static GameObject Prefab;   // NetGame doldurur (Resources/Network/Zombie)

        float nextTick;
        int seedCounter = 1;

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
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!nm || !nm.IsServer || !WorldNavMesh.Ready || !Prefab) return;
            if (Time.time < nextTick) return;
            nextTick = Time.time + 0.5f;

            var players = NetPlayer.All;
            if (players.Count == 0) return;

            // 1) uzaklasanlari kaldir
            for (int i = Zombie.All.Count - 1; i >= 0; i--)
            {
                var z = Zombie.All[i];
                if (z && NearestPlayer(z.transform.position) > Outbreak.DespawnDistance) z.ServerRemove();
            }

            // 2) eksik varsa her turda en fazla 2 tane dogur (birden hepsi belirmesin)
            int cap = Outbreak.ZombiesBase + Outbreak.ZombiesPerPlayer * players.Count;
            for (int n = 0; n < 2 && Zombie.All.Count < cap; n++)
                if (!TrySpawn(players)) break;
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

                var go = Instantiate(Prefab, hit.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                var z = go.GetComponent<Zombie>();
                z.pendingLook = seedCounter++ * 7349 + Random.Range(0, 1000);   // gorunus tohumu: spawn sirasinda herkese gider
                go.GetComponent<NetworkObject>().Spawn(true);
                return true;
            }
            return false;
        }

        static float NearestPlayer(Vector3 pos)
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

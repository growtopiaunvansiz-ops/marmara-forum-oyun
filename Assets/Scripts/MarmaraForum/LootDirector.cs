using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace MarmaraForum
{
    /// <summary>
    /// SUNUCU tarafi ganimet yoneticisi.
    /// - Oyun kurulunca LootSpots'taki her noktaya, mekan turune gore (LootTables) ihtimalli bir esya koyar.
    /// - Alinan noktalar 5 dakika sonra, yakininda oyuncu yokken yeniden dolar (kaynaklar tukenmez ama kit kalir).
    /// - Yere atilan esyalari ve olum cantalarini dogurur; cantalar 10 dakika sonra kaybolur.
    /// </summary>
    public class LootDirector : MonoBehaviour
    {
        public static LootDirector Instance { get; private set; }
        public static GameObject Prefab;   // NetGame doldurur (Resources/Network/Pickup)

        const float RefillDelay = 300f, BagLifetime = 600f, RefillMinPlayerDist = 30f;

        Pickup[] bySpot;
        float[] emptySince;
        readonly Dictionary<Pickup, float> expires = new Dictionary<Pickup, float>();
        readonly System.Random rnd = new System.Random();
        bool seeded;
        float nextTick;

        public static void StartServer()
        {
            if (Instance || !Outbreak.Enabled) return;
            var go = new GameObject("LootDirector");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LootDirector>();
        }

        public static void Stop()
        {
            if (Instance) Destroy(Instance.gameObject);
            Instance = null;
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!nm || !nm.IsServer || !Prefab) return;
            if (!seeded)
            {
                if (!WorldNavMesh.Ready) return;   // esyalari yurunebilir zemine oturtmak icin NavMesh lazim
                seeded = true;
                int n = LootSpots.All.Count;
                bySpot = new Pickup[n]; emptySince = new float[n];
                int placed = 0;
                for (int i = 0; i < n; i++)
                    if (rnd.NextDouble() < SpotChance(i) && FillSpot(i)) placed++;
                    else emptySince[i] = Time.time - RefillDelay * (float)rnd.NextDouble();
                Debug.Log($"Marmara Forum: {placed}/{n} ganimet noktasina esya kondu.");
                return;
            }

            if (Time.time < nextTick) return;
            nextTick = Time.time + 5f;

            // bos noktalari yeniden doldur (oyuncu gormezken)
            for (int i = 0; i < bySpot.Length; i++)
            {
                if (bySpot[i] || Time.time - emptySince[i] < RefillDelay) continue;
                if (NearestPlayer(LootSpots.All[i].pos) < RefillMinPlayerDist) continue;
                if (rnd.NextDouble() < SpotChance(i)) FillSpot(i);
                else emptySince[i] = Time.time;
            }
            // suresi dolan cantalar / atilan esyalar
            List<Pickup> dead = null;
            foreach (var kv in expires) if (!kv.Key || Time.time > kv.Value) (dead ??= new List<Pickup>()).Add(kv.Key);
            if (dead != null) foreach (var p in dead) { expires.Remove(p); if (p && p.IsSpawned) p.NetworkObject.Despawn(true); }
        }

        bool FillSpot(int i)
        {
            var spot = LootSpots.All[i];
            // bolge (Asama 16): tehlikeli bolgede ganimetin bir kismi bolge ozel tablodan (AVM: silah/mermi, depolar: metal)
            var zone = DangerZones.At(spot.pos);
            string table = zone.rareTable != null && rnd.NextDouble() < zone.rareChance ? zone.rareTable : spot.category;
            var stack = LootTables.Roll(table, rnd);
            if (stack.IsEmpty) return false;
            Vector3 pos = spot.pos;
            if (NavMesh.SamplePosition(pos, out var hit, 2.5f, NavMesh.AllAreas)) pos = hit.position;
            bySpot[i] = Spawn(pos, false, i, stack);
            return true;
        }

        /// <summary>Noktanin dolu olma ihtimali: mekan turu x bolge (parkta az, tehlikeli bolgede cok).</summary>
        static float SpotChance(int i)
        {
            var s = LootSpots.All[i];
            return Mathf.Clamp01(LootTables.Chance(s.category) * DangerZones.At(s.pos).lootChance);
        }

        /// <summary>(Sunucu) Yere esya veya canta birakir.</summary>
        public Pickup Spawn(Vector3 pos, bool isBag, int spot, params ItemStack[] items)
        {
            var go = Instantiate(Prefab, pos + Vector3.up * 0.02f, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0));
            var p = go.GetComponent<Pickup>();
            p.pending.AddRange(items);
            p.pendingBag = isBag;
            p.spot = spot;
            go.GetComponent<NetworkObject>().Spawn(true);
            if (isBag || p.spot < 0) expires[p] = Time.time + (isBag ? BagLifetime : BagLifetime * 0.5f);
            return p;
        }

        public void OnPickupGone(Pickup p)
        {
            expires.Remove(p);
            if (bySpot == null || p.spot < 0 || p.spot >= bySpot.Length) return;
            if (bySpot[p.spot] == p) { bySpot[p.spot] = null; emptySince[p.spot] = Time.time; }
        }

        static float NearestPlayer(Vector3 pos)
        {
            float best = float.MaxValue;
            foreach (var pl in NetPlayer.All) if (pl) best = Mathf.Min(best, Vector3.Distance(pl.transform.position, pos));
            return best;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

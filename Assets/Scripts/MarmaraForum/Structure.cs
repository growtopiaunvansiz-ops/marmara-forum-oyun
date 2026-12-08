using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace MarmaraForum
{
    /// <summary>
    /// Oyuncularin insa ettigi bir parca (duvar, kapi, barikat, platform, rampa). Asama 8.
    ///
    /// SUNUCU-YETKILI: parcayi sadece sunucu dogurur/yikar, canini sadece sunucu azaltir, kapiyi sadece sunucu acar.
    /// Herkes ayni parcayi ayni yerde gorur; oyuna sonradan katilan da mevcut ussu gorur.
    /// Sunucuda her carpisma kutusu "NavMeshObstacle (carve)" olur: zombilerin yol haritasindan o alan oyulur, yani
    /// zombiler duvarin icinden gecemez, etrafindan dolasir; yol tamamen kapaliysa duvara vurur (Zombie.cs).
    /// </summary>
    public class Structure : NetworkBehaviour
    {
        public static readonly List<Structure> All = new List<Structure>();
        public static GameObject Prefab;   // NetGame doldurur (Resources/Network/Structure)

        readonly NetworkVariable<byte> kind = new NetworkVariable<byte>(0);
        readonly NetworkVariable<short> hp = new NetworkVariable<short>(0);
        readonly NetworkVariable<bool> open = new NetworkVariable<bool>(false);

        /// <summary>(Sunucu) Spawn'dan once ayarlanir, spawn aninda aga yazilir.</summary>
        [System.NonSerialized] public PieceId pendingKind;
        /// <summary>(Sunucu) Kayittan yuklenirken: kalan can (0 = tam) ve kapi acik mi. Asama 19.</summary>
        [System.NonSerialized] public int pendingHp; [System.NonSerialized] public bool pendingOpen;

        Transform model, leaf;
        Collider[] colliders = new Collider[0];
        Collider leafCollider;
        NavMeshObstacle leafObstacle;
        float shake;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); Prefab = null; }

        public PieceId Kind => (PieceId)kind.Value;
        public PieceDef Def => BuildDB.Get(Kind);
        public int Hp => hp.Value;
        public bool IsOpen => open.Value;
        public bool IsDoor => Kind == PieceId.Door;

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            if (IsServer)
            {
                kind.Value = (byte)pendingKind;
                int full = BuildDB.Get(pendingKind)?.hp ?? 100;
                hp.Value = (short)(pendingHp > 0 ? Mathf.Min(pendingHp, full) : full);
                if (pendingOpen && pendingKind == PieceId.Door) open.Value = true;
            }
            name = "Structure " + Kind;
            kind.OnValueChanged += (_, __) => Rebuild();
            hp.OnValueChanged += (o, n) => { if (n < o) { shake = 0.25f; Sfx.At(SfxBank.WoodHit, transform.position + Vector3.up, 0.8f, 1f, 30f); } };
            open.OnValueChanged += (_, __) => { ApplyDoor(); Sfx.At(SfxBank.Door, transform.position + Vector3.up, 0.7f, 1f, 20f); };
            Rebuild();
        }

        public override void OnNetworkDespawn() => All.Remove(this);

        void Rebuild()
        {
            if (model) Destroy(model.gameObject);
            if (Kind == PieceId.None) return;
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            StructureModel.Build(Kind, model, null, out leaf);
            colliders = System.Array.FindAll(model.GetComponentsInChildren<Collider>(), c => c.name == "Block");
            leafCollider = leaf ? System.Array.Find(leaf.GetComponentsInChildren<Collider>(), c => c.name == "Block") : null;
            if (IsServer) AddObstacles();
            ApplyDoor();
            if (leaf) leaf.localRotation = Quaternion.Euler(0, open.Value ? -100f : 0f, 0);
        }

        /// <summary>(Sunucu) Zombilerin yol haritasindan bu parcanin kapladigi yeri oyar.</summary>
        void AddObstacles()
        {
            foreach (var c in colliders)
            {
                if (!(c is BoxCollider bc)) continue;
                var o = c.gameObject.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box; o.center = bc.center; o.size = bc.size;
                o.carving = true; o.carveOnlyStationary = true;
                if (c == leafCollider) leafObstacle = o;
            }
            // platform ve rampanin alti: zombi altindan gecemez / ustune cikamaz, butun taban oyulsun
            if (Kind == PieceId.Platform || Kind == PieceId.Ramp)
            {
                var go = new GameObject("Footprint");
                go.transform.SetParent(model, false);
                go.transform.localPosition = new Vector3(0, 0.6f, 0);
                var o = go.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box; o.size = new Vector3(3f, 1.2f, 3f);
                o.carving = true; o.carveOnlyStationary = true;
            }
        }

        void ApplyDoor()
        {
            if (!leaf) return;
            bool o = open.Value;
            if (leafCollider) leafCollider.enabled = !o;      // acik kapidan gecilir
            if (leafObstacle) leafObstacle.enabled = !o;      // ...zombiler de gecer!
        }

        void Update()
        {
            if (leaf)
            {
                var target = Quaternion.Euler(0, open.Value ? -100f : 0f, 0);
                leaf.localRotation = Quaternion.RotateTowards(leaf.localRotation, target, 240f * Time.deltaTime);
            }
            if (model && shake > 0f)
            {
                shake -= Time.deltaTime;
                model.localPosition = shake > 0f ? Random.insideUnitSphere * 0.03f * (shake / 0.25f) : Vector3.zero;
            }
        }

        // =================================================================== sunucu

        /// <summary>(Sunucu) Hasar; can biterse parca yikilir.</summary>
        public void ServerDamage(int dmg)
        {
            if (!IsServer || !IsSpawned || dmg <= 0) return;
            int h = hp.Value - dmg;
            if (h <= 0) { NetworkObject.Despawn(true); return; }
            hp.Value = (short)h;
        }

        public void ServerToggleDoor() { if (IsServer && IsDoor) open.Value = !open.Value; }

        /// <summary>(Sunucu) Yeni parca dogurur. Kontroller cagirandan (NetPlayer.BuildRpc) gecmis olmali.</summary>
        public static Structure ServerSpawn(PieceId id, Vector3 pos, Quaternion rot, int hpLeft = 0, bool isOpen = false)
        {
            if (!Prefab) { Debug.LogError("Structure prefab yok (Resources/Network/Structure)"); return null; }
            var go = Instantiate(Prefab, pos, rot);
            var s = go.GetComponent<Structure>();
            s.pendingKind = id; s.pendingHp = hpLeft; s.pendingOpen = isOpen;
            go.GetComponent<NetworkObject>().Spawn(true);
            return s;
        }

        // =================================================================== yardimcilar

        /// <summary>Noktaya en yakin yapi (carpisma kutularinin yuzeyine gore), menzil icinde.</summary>
        public static Structure Nearest(Vector3 p, float range, out Vector3 closest)
        {
            Structure best = null; float bestD = range; closest = p;
            foreach (var s in All)
            {
                if (!s || !s.IsSpawned) continue;
                foreach (var c in s.colliders)
                {
                    if (!c || !c.enabled) continue;
                    Vector3 q = c.ClosestPoint(p);
                    float d = new Vector2(q.x - p.x, q.z - p.z).magnitude;
                    if (d < bestD) { bestD = d; best = s; closest = q; }
                }
            }
            return best;
        }

        /// <summary>Gozden bakilan yondeki yapi (arada baska bir sey yoksa).</summary>
        public static Structure FindLooked(Vector3 eye, Vector3 fwd, float range)
        {
            foreach (var h in Physics.RaycastAll(eye, fwd, range, ~(1 << BuildRules.GhostLayer), QueryTriggerInteraction.Ignore).OrderByDistance())
            {
                if (h.collider is CharacterController) continue;   // kendi govdemiz (ucuncu sahis kamera)
                return h.collider.GetComponentInParent<Structure>();
            }
            return null;
        }
    }

    static class RaycastHitSort
    {
        public static RaycastHit[] OrderByDistance(this RaycastHit[] hits)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            return hits;
        }
    }
}

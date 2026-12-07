using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Yerde duran alinabilir esya (veya olen oyuncunun cantasi). Icerigini SADECE sunucu degistirir; biri aldiginda
    /// herkesin ekranindan kaybolur. Oyuncu E'ye bastiginda NetPlayer.PickupRpc ile sunucuya "bunu almak istiyorum" der,
    /// sunucu mesafeyi kontrol edip esyayi envantere aktarir.
    /// </summary>
    public class Pickup : NetworkBehaviour
    {
        public static readonly List<Pickup> All = new List<Pickup>();

        readonly NetworkList<ItemStack> contents = new NetworkList<ItemStack>();
        readonly NetworkVariable<bool> bag = new NetworkVariable<bool>(false);

        /// <summary>(Sunucu) Spawn'dan once doldurulur, spawn aninda aga aktarilir.</summary>
        [System.NonSerialized] public readonly List<ItemStack> pending = new List<ItemStack>();
        [System.NonSerialized] public bool pendingBag;
        /// <summary>(Sunucu) Hangi ganimet noktasindan geldi (-1: yere atilan / canta).</summary>
        [System.NonSerialized] public int spot = -1;

        Transform model;
        float phase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public bool IsBag => bag.Value;
        public int Count => contents.Count;
        public ItemStack this[int i] => contents[i];

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            if (IsServer)
            {
                foreach (var s in pending) if (!s.IsEmpty) contents.Add(s);
                bag.Value = pendingBag;
                pending.Clear();
            }
            contents.OnListChanged += _ => Rebuild();
            bag.OnValueChanged += (_, __) => Rebuild();
            phase = (NetworkObjectId % 100) * 0.37f;
            Rebuild();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            if (IsServer) LootDirector.Instance?.OnPickupGone(this);
        }

        /// <summary>Ekranda gosterilecek ad: "Konserve x2" veya "Çanta (5 eşya)".</summary>
        public string Label
        {
            get
            {
                if (bag.Value) return $"Çanta ({contents.Count} eşya)";
                if (contents.Count == 0) return "";
                var s = contents[0];
                return s.count > 1 ? $"{ItemDB.Name(s.Item)} x{s.count}" : ItemDB.Name(s.Item);
            }
        }

        void Rebuild()
        {
            if (model) Destroy(model.gameObject);
            if (bag.Value) model = ItemModels.Bag(transform);
            else if (contents.Count > 0) model = ItemModels.World(contents[0].Item, transform);
        }

        void Update()
        {
            // hafifce don ve parla gibi yukari-asagi sallan: yerdeki esya kolay fark edilsin
            if (!model || bag.Value) return;
            phase += Time.deltaTime;
            model.localRotation = Quaternion.Euler(0, phase * 40f, 0);
            model.localPosition = new Vector3(0, 0.04f + Mathf.Sin(phase * 2f) * 0.02f, 0);
        }

        /// <summary>(Sunucu) Icerigi oyuncunun envanterine aktarir; sigmayan kisim yerde kalir. Bosalinca kaybolur.</summary>
        public void ServerGiveTo(NetPlayer p)
        {
            if (!IsServer || !IsSpawned) return;
            for (int i = contents.Count - 1; i >= 0; i--)
            {
                var s = contents[i];
                int left = p.ServerAdd(s);
                if (left <= 0) contents.RemoveAt(i);
                else if (left != s.count) { s.count = (short)left; contents[i] = s; }
            }
            if (contents.Count == 0) NetworkObject.Despawn(true);
        }

        /// <summary>Oyuncunun baktigi yondeki en yakin esya (alma mesafesi icinde). Sadece yerel arayuz icin.</summary>
        public static Pickup FindTarget(Vector3 eye, Vector3 forward, float range = 2.6f)
        {
            Pickup best = null; float bestScore = float.MaxValue;
            foreach (var p in All)
            {
                if (!p || p.contents.Count == 0) continue;
                Vector3 to = p.transform.position + Vector3.up * 0.15f - eye;
                float d = to.magnitude;
                if (d > range) continue;
                float ang = Vector3.Angle(forward, to);
                if (ang > 40f && d > 1.1f) continue;   // cok yakindakiler (ayak dibi) her aci ile alinabilir
                float score = d + ang * 0.03f;
                if (score < bestScore) { bestScore = score; best = p; }
            }
            return best;
        }
    }
}

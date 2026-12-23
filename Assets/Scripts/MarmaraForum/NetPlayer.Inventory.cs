using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>
    /// Oyuncunun envanteri ve silahlari (Asama 6).
    ///
    /// SUNUCU-YETKILI: envanter listesini sadece sunucu degistirir. Oyuncu tuslara bastiginda sunucuya istek gonderir
    /// (al / at / kullan / ates et / sarjor degistir / yuva degistir); sunucu kontrol edip uygular, sonuc herkese gelir.
    /// 20 yuva: ilk 5'i hizli yuva (1-5 tuslari). Secili yuvayi oyuncu kendisi yazar (sadece "elimde ne var" bilgisi).
    ///
    /// Tuslar: Sol tik = elindekini kullan (vur / ates / ye-ic-sar), E = al, G = elindekini at, R = sarjor,
    ///         1-5 / tekerlek = hizli yuva, TAB = envanter.
    /// </summary>
    public partial class NetPlayer
    {
        public const int Slots = 20, HotbarSlots = 5;

        readonly NetworkList<ItemStack> inventory = new NetworkList<ItemStack>();           // sadece sunucu yazar
        readonly NetworkVariable<byte> selected = new NetworkVariable<byte>(0, R, W);        // sahibi yazar

        /// <summary>(Sunucu) Yiyecek/icecek tuketildi (etkisi uygulandiktan sonra; ileride ses/istatistik icin).</summary>
        public static event System.Action<NetPlayer, ItemDef> ItemConsumed;

        public int SelectedSlot => selected.Value;
        public ItemStack Slot(int i) => i >= 0 && i < inventory.Count ? inventory[i] : ItemStack.Empty;
        public ItemStack Held => Slot(selected.Value);
        public ItemId HeldItem => Held.IsEmpty ? ItemId.None : Held.Item;
        public int InventoryCount => inventory.Count;
        /// <summary>Son ates ani (geri tepme ve namlu alevi animasyonu icin).</summary>
        public float LastShot { get; private set; } = -99f;
        public float ReloadUntil { get; private set; }
        /// <summary>Kisa bilgi mesaji (ör. "Mermi yok"). Yerel arayuz gosterir.</summary>
        public string Toast { get; private set; } = ""; public float ToastTime { get; private set; } = -99f;
        public Pickup LookTarget { get; private set; }
        /// <summary>Onundeki kesilebilir agac / sokulebilir hurda (sadece Hayatta kalma). Ekrana ipucu yazilir.</summary>
        public ResourceNodes.Node LookNode { get; private set; }

        float serverNextShot, localNextShot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInventoryStatics() => ItemConsumed = null;

        void InventorySpawn()
        {
            if (IsServer && inventory.Count == 0)
            {
                for (int i = 0; i < Slots; i++) inventory.Add(ItemStack.Empty);
                GiveStarter();
            }
        }

        void GiveStarter() => inventory[0] = new ItemStack(ItemId.Bat, 1);

        void ShowToast(string s) { Toast = s; ToastTime = Time.time; }

        // =================================================================== sahip: girdi

        /// <summary>CombatUpdate'ten her karede cagrilir (oyuncu hayattayken).</summary>
        void InventoryInput(PlayerController pc)
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb == null) return;
            var cam = Camera.main;
            Vector3 eye = cam ? cam.transform.position : transform.position + Vector3.up * 1.6f;
            Vector3 fwd = cam ? cam.transform.forward : transform.forward;
            LookTarget = PlayerController.UIOpen ? null : Pickup.FindTarget(transform.position + Vector3.up * 1.6f, fwd);
            LookNode = PlayerController.UIOpen || LookTarget || !Outbreak.Enabled ? null
                : ResourceNodes.FindTarget(transform.position, fwd, MeleeRange);

            if (kb.tabKey.wasPressedThisFrame) { SetBuilding(false); InventoryHUD.Toggle(); }
            if (PlayerController.UIOpen) return;   // envanter acikken oyun girdisi yok (envanter ekrani kendi tiklamalarini isler)
            if (BuildInput(pc, kb, ms, fwd)) { LookTarget = null; LookNode = null; return; }   // insa modu: kendi tuslari (NetPlayer.Build.cs)

            // hizli yuvalar
            for (int i = 0; i < HotbarSlots; i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) SelectSlot(i);
            if (ms != null && !pc.ThirdPerson)
            {
                float wheel = ms.scroll.ReadValue().y;
                if (wheel > 0.1f) SelectSlot((selected.Value + HotbarSlots - 1) % HotbarSlots);
                else if (wheel < -0.1f) SelectSlot((selected.Value + 1) % HotbarSlots);
            }

            if (kb.eKey.wasPressedThisFrame && Time.time - pc.LastSitChange > 0.3f)
            {
                if (Sleeping) SleepRpc(false, 0);   // uyurken E: kalk
                else if (LookTarget) PickupRpc(LookTarget.NetworkObjectId);
                else if (LookStructure && LookStructure.IsDoor) DoorRpc(LookStructure.NetworkObjectId);
                else if (LookStructure && LookStructure.Kind == PieceId.Bed) UseBed(LookStructure);
                else if (LookTruck) pc.EnterTruck(LookTruck);   // tira bin (PlayerController.Truck.cs)
                else if (LookHorse) pc.MountHorse(LookHorse);   // ata bin (PlayerController.Ride.cs)
                else if (LookCar) RequestSteal();   // arabayi cal (NetPlayer.Car.cs)
                else if (LookBench) SitOnBench(pc);   // banka otur (PlayerController.Sit.cs)
            }
            if (kb.gKey.wasPressedThisFrame && !Held.IsEmpty) DropRpc((byte)selected.Value);
            if (kb.rKey.wasPressedThisFrame) TryReload();

            // sol tik: elindekine gore
            if (!pc.Locked || ms == null || !ms.leftButton.wasPressedThisFrame || Time.time - lockedSince < 0.15f) return;
            var def = ItemDB.Get(HeldItem);
            switch (def?.kind ?? ItemKind.None)
            {
                case ItemKind.Gun: TryFire(def, fwd); break;
                case ItemKind.Food: case ItemKind.Drink: case ItemKind.Heal: UseRpc((byte)selected.Value); break;
                case ItemKind.Melee: case ItemKind.None: case ItemKind.Material: case ItemKind.Ammo: TrySwing(fwd); break;   // tahta/mermi tutarken yumruk (agac kesmeye devam)
                default: ShowToast(def.name + " elde kullanılmaz"); break;
            }
        }

        void SelectSlot(int i) { if (i != selected.Value) { selected.Value = (byte)i; ReloadUntil = 0f; } }

        void TryFire(ItemDef def, Vector3 fwd)
        {
            if (Time.time < localNextShot || Time.time < ReloadUntil) return;
            if (Held.ammo <= 0) { TryReload(); return; }
            localNextShot = Time.time + def.cooldown;
            LastShot = Time.time;
            FireRpc(fwd);
        }

        void TryReload()
        {
            var def = ItemDB.Get(HeldItem);
            if (def == null || def.kind != ItemKind.Gun || Time.time < ReloadUntil) return;
            if (Held.ammo >= def.magazine) return;
            if (CountOf(def.ammo) <= 0) { ShowToast(ItemDB.Name(def.ammo) + " yok"); return; }
            ReloadUntil = Time.time + (def.id == ItemId.Shotgun ? 1.8f : 1.3f);
            ReloadRpc();
        }

        /// <summary>Envanter ekranindan cagrilir.</summary>
        public void RequestMove(int a, int b) { if (a != b) MoveRpc((byte)a, (byte)b); }
        public void RequestUse(int slot) => UseRpc((byte)slot);
        public void RequestDrop(int slot) { if (!Slot(slot).IsEmpty) DropRpc((byte)slot); }

        int CountOf(ItemId id)
        {
            int n = 0;
            for (int i = 0; i < inventory.Count; i++) if (inventory[i].Item == id) n += inventory[i].count;
            return n;
        }

        // =================================================================== sunucu: envanter islemleri

        /// <summary>(Sunucu) Esya ekler: once ayni turdeki yiginlara, sonra bos yuvalara. Sigmayan adedi dondurur.</summary>
        public int ServerAdd(ItemStack s)
        {
            if (!IsServer || s.IsEmpty) return s.count;
            var def = ItemDB.Get(s.Item);
            int left = s.count, max = def?.maxStack ?? 1;
            if (max > 1)
                for (int i = 0; i < inventory.Count && left > 0; i++)
                {
                    var t = inventory[i];
                    if (t.Item != s.Item || t.count >= max) continue;
                    int add = Mathf.Min(left, max - t.count);
                    t.count += (short)add; left -= add; inventory[i] = t;
                }
            for (int i = 0; i < inventory.Count && left > 0; i++)
            {
                if (!inventory[i].IsEmpty) continue;
                int add = Mathf.Min(left, max);
                inventory[i] = new ItemStack(s.Item, add, s.ammo);
                left -= add;
            }
            return left;
        }

        bool ServerTake(ItemId id, int n)
        {
            if (CountOf(id) < n) return false;
            for (int i = inventory.Count - 1; i >= 0 && n > 0; i--)
            {
                var t = inventory[i];
                if (t.Item != id) continue;
                int take = Mathf.Min(n, t.count);
                t.count -= (short)take; n -= take;
                inventory[i] = t.count > 0 ? t : ItemStack.Empty;
            }
            return true;
        }

        /// <summary>(Sunucu) Olumde: tum envanter bir cantaya konup yere birakilir, oyuncu sadece sopayla yeniden dogar.</summary>
        void ServerDropAllAsBag()
        {
            var items = new List<ItemStack>();
            for (int i = 0; i < inventory.Count; i++) if (!inventory[i].IsEmpty) { items.Add(inventory[i]); inventory[i] = ItemStack.Empty; }
            if (items.Count > 0 && LootDirector.Instance) LootDirector.Instance.Spawn(transform.position, true, -1, items.ToArray());
        }

        [Rpc(SendTo.Server)]
        void PickupRpc(ulong pickupId)
        {
            if (IsDead || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(pickupId, out var no)) return;
            var p = no.GetComponent<Pickup>();
            if (!p || Vector3.Distance(p.transform.position, transform.position) > 3.2f) return;   // uzaktan alma yok
            p.ServerGiveTo(this);
        }

        [Rpc(SendTo.Server)]
        void DropRpc(byte slot)
        {
            if (IsDead || slot >= inventory.Count || inventory[slot].IsEmpty || !LootDirector.Instance) return;
            var s = inventory[slot];
            inventory[slot] = ItemStack.Empty;
            LootDirector.Instance.Spawn(transform.position + transform.forward * 0.9f, false, -1, s);
        }

        [Rpc(SendTo.Server)]
        void MoveRpc(byte a, byte b)
        {
            if (a >= inventory.Count || b >= inventory.Count || a == b) return;
            var sa = inventory[a]; var sb = inventory[b];
            var def = ItemDB.Get(sa.Item);
            if (!sa.IsEmpty && sa.Item == sb.Item && def != null && def.maxStack > 1)
            {
                // ayni tur: birlestir
                int add = Mathf.Min(sa.count, def.maxStack - sb.count);
                sb.count += (short)add; sa.count -= (short)add;
                inventory[b] = sb; inventory[a] = sa.count > 0 ? sa : ItemStack.Empty;
                return;
            }
            inventory[a] = sb; inventory[b] = sa;
        }

        [Rpc(SendTo.Server)]
        void UseRpc(byte slot)
        {
            if (IsDead || slot >= inventory.Count) return;
            var s = inventory[slot];
            var def = ItemDB.Get(s.Item);
            if (s.IsEmpty || def == null) return;
            switch (def.kind)
            {
                case ItemKind.Heal:
                    if (health.Value >= MaxHealth) { ToastRpc("Canın zaten dolu"); return; }
                    health.Value = Mathf.Min(MaxHealth, health.Value + def.heal);
                    break;
                case ItemKind.Food:
                case ItemKind.Drink:
                    if (!ServerCanConsume(def, out var why)) { ToastRpc(why); return; }
                    ServerConsume(def);   // aclik/susuzluk: NetPlayer.Survival.cs
                    ItemConsumed?.Invoke(this, def);
                    break;
                default: return;
            }
            s.count--;
            inventory[slot] = s.count > 0 ? s : ItemStack.Empty;
            ToastRpc(def.name + " kullanıldı");
        }

        [Rpc(SendTo.Owner)]
        void ToastRpc(string msg) => ShowToast(msg);

        /// <summary>(Sunucu) Bu oyuncunun ekranina kisa mesaj (boss duyurulari vb.).</summary>
        public void ServerToast(string msg) { if (IsServer && IsSpawned) ToastRpc(msg); }

        [Rpc(SendTo.Server)]
        void ReloadRpc()
        {
            int slot = selected.Value;
            if (IsDead || slot >= inventory.Count) return;
            var s = inventory[slot];
            var def = ItemDB.Get(s.Item);
            if (def == null || def.kind != ItemKind.Gun) return;
            int need = def.magazine - s.ammo, have = CountOf(def.ammo);
            int take = Mathf.Min(need, have);
            if (take <= 0 || !ServerTake(def.ammo, take)) return;
            s = inventory[slot];               // ServerTake listeyi degistirmis olabilir (ayni yuva degil ama guvenli olsun)
            s.ammo += (short)take;
            inventory[slot] = s;
            serverNextShot = Time.time + (def.id == ItemId.Shotgun ? 1.6f : 1.1f);
        }

        [Rpc(SendTo.Server)]
        void FireRpc(Vector3 dir)
        {
            int slot = selected.Value;
            if (IsDead || slot >= inventory.Count) return;
            var s = inventory[slot];
            var def = ItemDB.Get(s.Item);
            if (def == null || def.kind != ItemKind.Gun || s.ammo <= 0 || Time.time < serverNextShot - 0.08f) return;
            serverNextShot = Time.time + def.cooldown;
            s.ammo--; inventory[slot] = s;

            // atis sunucunun bildigi bas konumundan, oyuncunun nisan yonune; duvarlar mermiyi durdurur
            Vector3 origin = transform.position + Vector3.up * 1.6f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : transform.forward;
            var ends = new Vector3[def.pellets];
            var hits = new Dictionary<Zombie, int>();
            for (int i = 0; i < def.pellets; i++)
            {
                float spread = def.spread * SpreadMultiplier;   // Aticilik yetenegi: daha az sekme
                Vector3 d = Quaternion.Euler(Random.Range(-spread, spread) * 0.5f, Random.Range(-spread, spread) * 0.5f, 0) * Vector3.forward;
                d = Quaternion.LookRotation(dir) * d;
                ends[i] = origin + d * def.range;
                if (Physics.Raycast(origin, d, out var h, def.range, ~0, QueryTriggerInteraction.Ignore))
                {
                    ends[i] = h.point;
                    var z = h.collider.GetComponentInParent<Zombie>();
                    if (z && !z.IsDead) hits[z] = (hits.TryGetValue(z, out var v) ? v : 0) + def.damage;
                }
            }
            foreach (var kv in hits)
            {
                int dmg = Mathf.RoundToInt(kv.Value * GunMultiplier);   // Aticilik yetenegi: daha cok hasar
                kv.Key.ServerHit(dmg, this);
                ServerAddXp(Skill.Shooting, dmg * 0.3f);
            }

            // silah sesi: yakindaki zombiler atese gelir
            foreach (var z in Zombie.All)
                if (z && !z.IsDead && Vector3.Distance(z.transform.position, transform.position) < def.noise) z.ServerAlert(this);

            ShotFxRpc(origin, ends);
        }

        [Rpc(SendTo.Everyone)]
        void ShotFxRpc(Vector3 origin, Vector3[] ends)
        {
            if (!IsOwner) LastShot = Time.time;
            ShotFx.Play(origin, ends, IsOwner);
            Sfx.At(SfxBank.Gunshot, origin, 1f, ends.Length > 1 ? 0.8f : 1f, 150f);   // pompali (cok saçma) daha kalin
        }
    }
}

using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>
    /// Oyuncunun savas kismi (Asama 5): can, olum/yeniden dogma ve beyzbol sopasi.
    ///
    /// SUNUCU-YETKILI: can ve olum durumunu sadece sunucu yazar. Oyuncu sol tikladiginda sadece "salladim" der
    /// (SwingRpc); kime isabet ettigine, ne kadar hasar verdigine sunucu kendi bildigi konumlara bakarak karar verir.
    /// Boylece kimse kendi canini arttiramaz veya uzaktaki zombiye vuramaz.
    /// </summary>
    public partial class NetPlayer
    {
        public const int MaxHealth = 100;
        const float SwingCooldown = 0.6f;          // yumruk: saniyede ~1.7 vurus (aletlerin kendi hizi ItemDB'de)
        const float BatAngle = 55f;
        const float FistRange = 1.7f; const int FistDamage = 10;

        /// <summary>Yakin dovus aleti mi? (sopa, balta, levye, civili sopa)</summary>
        public static bool IsMelee(ItemId id) => ItemDB.Get(id)?.kind == ItemKind.Melee;
        /// <summary>Eldeki yakin dovus aleti (yoksa null = yumruk).</summary>
        ItemDef MeleeTool => IsMelee(HeldItem) ? ItemDB.Get(HeldItem) : null;
        public float MeleeRange => MeleeTool?.range ?? FistRange;
        float MeleeCooldown => MeleeTool?.cooldown ?? SwingCooldown;
        const float RespawnDelay = 5f;

        /// <summary>Bu bilgisayardaki oyuncunun kendi NetPlayer'i (yoksa null).</summary>
        public static NetPlayer Local { get; private set; }

        readonly NetworkVariable<int> health = new NetworkVariable<int>(MaxHealth);       // sadece sunucu yazar
        readonly NetworkVariable<bool> dead = new NetworkVariable<bool>(false);          // sadece sunucu yazar
        readonly NetworkVariable<byte> swings = new NetworkVariable<byte>(0, R, W);       // sahibi yazar: digerleri animasyonu oynatir

        public int Health => health.Value;
        public bool IsDead => dead.Value;
        /// <summary>Son sopa sallama ani (Time.time); avatar animasyonu kullanir.</summary>
        public float LastSwing { get; private set; } = -99f;
        /// <summary>Son hasar alma ani (Time.time); ekranin kizarmasi icin.</summary>
        public float LastHurt { get; private set; } = -99f;
        public float RespawnAt { get; private set; }

        float serverNextSwing, lockedSince = -1f, localNextSwing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void HookZombies()
        {
            // zombi vurusu (sunucuda) -> oyuncu hasari. 12-16 arasi: ~7 vurusta olum, kacmaya vakit var.
            Zombie.AttackLanded += (z, p) => { if (p) p.ServerDamage(Mathf.RoundToInt(Random.Range(12, 17) * (z ? z.DamageMul : 1f))); };   // bolgeye gore (Asama 16)
        }

        void CombatSpawn()
        {
            InventorySpawn();
            SurvivalSpawn();
            SkillsSpawn();
            BaseSpawn();   // yatak, kamp atesi (Base.cs)
            SaveSpawn();   // kayitli karakteri yukle (SaveGame.cs)
            health.OnValueChanged += (oldV, newV) =>
            {
                if (newV >= oldV) return;
                LastHurt = Time.time;
                if (newV <= 0) return;   // olum sesi dead degisince
                if (IsOwner) Sfx.Local(SfxBank.Hurt, 0.8f);
                else Sfx.At(SfxBank.Hurt, transform.position + Vector3.up * 1.6f, 0.8f, 1f, 25f);
            };
            swings.OnValueChanged += (_, __) =>
            {
                if (IsOwner) return;
                LastSwing = Time.time;
                Sfx.At(SfxBank.Swing, transform.position + Vector3.up * 1.4f, 0.6f, 1f, 18f);
            };
            dead.OnValueChanged += (_, isDead) => OnDeadChanged(isDead);
            if (IsOwner)
            {
                Local = this;
                new GameObject("CombatHUD").AddComponent<CombatHUD>();
                new GameObject("InventoryHUD").AddComponent<InventoryHUD>();
                new GameObject("SkillsHUD").AddComponent<SkillsHUD>();
                new GameObject("ZoneHUD").AddComponent<ZoneHUD>();   // bulundugun bolge (Asama 16)
                new GameObject("BossHUD").AddComponent<BossHUD>();   // yakindaki bossun can cubugu (Asama 17)
                new GameObject("BaseHUD").AddComponent<BaseHUD>();   // dinlenmis suresi, uyku (Asama 18)
                FirstPersonBat.Ensure();
            }
        }

        void CombatDespawn()
        {
            BuildDespawn();
            LightDespawn();
            SkillsDespawn();   // yetenekleri kaydet
            if (Local == this)
            {
                Local = null;
                var pc = PlayerController.Instance;
                if (pc) pc.Dead = false;
            }
        }

        // =================================================================== sahip: girdi

        void CombatUpdate()
        {
            if (!IsOwner) return;
            var pc = PlayerController.Instance;
            if (!pc) return;
            bool sit = pc.Sitting && !IsDead && !PlayerController.InMenu;
            if (sitting.Value != sit) sitting.Value = sit;

            if (IsDead)
            {
                SetBuilding(false);
                if (Time.time >= RespawnAt && RespawnAt > 0f) { RespawnAt = 0f; RespawnRpc(); }
                return;
            }

            if (PlayerController.InMenu) { lockedSince = -1f; SetBuilding(false); return; }
            DrivingCar = pc.DrivenCar;
            if (pc.RiddenHorse || pc.DrivenTruck || pc.Sitting) { LookBench = false; SetBuilding(false); FuelCar = null; LookCar = null; LookHorse = null; LookTruck = null; LookTarget = null; LookNode = null; return; }   // atta: silah/esya yok
            FindLookHorse(pc);
            FindLookTruck(pc);
            if (pc.DrivenCar) { SetBuilding(false); FuelCar = null; LookCar = null; LookTarget = null; LookNode = null; RunOverCheck(pc); return; }   // arabada: silah/esya yok
            FindLookCar(pc);   // yanimizdaki calinabilir araba (NetPlayer.Car.cs)
            FindLookBench(pc);
            CarHitCheck(pc);
            // imleci kilitleyen ilk tiklama vurus sayilmasin
            if (!pc.Locked) lockedSince = -1f;
            else if (lockedSince < 0f) lockedSince = Time.time;
            if (BotInput.TakeSwing()) TrySwing(pc.transform.forward);   // test botu: ara sira sopa/yumruk sallar
            InventoryInput(pc);   // tum tuslar ve sol tik: NetPlayer.Inventory.cs
        }

        /// <summary>Yakin dovus: elde sopa varsa sopa, yoksa yumruk.</summary>
        void TrySwing(Vector3 fwd)
        {
            if (Time.time < localNextSwing) return;
            localNextSwing = Time.time + MeleeCooldown;
            LastSwing = Time.time;
            Sfx.Local(SfxBank.Swing, 0.45f);
            swings.Value++;
            SwingRpc(fwd);
            // sokaktaki yayalar (sadece Gezinti modunda var): bu bilgisayarda yerel kavga (People.cs)
            var tool = MeleeTool;
            NPCWalker.PlayerSwing(transform, fwd, Mathf.RoundToInt((tool != null ? tool.damage : FistDamage) * MeleeMultiplier), MeleeRange);
            if (tool != null) HitVehicle(fwd, tool.damage);
        }

        /// <summary>(Sahip) Sopa/balta/levye ile arabaya ya da tira vurduk: vurulan yer gocer, cam/far kirilir.
        /// Herkes ayni hasari gorsun diye carpma mesajiyla bildirilir.</summary>
        void HitVehicle(Vector3 fwd, float dmg)
        {
            var cam = Camera.main;
            Vector3 eye = cam ? cam.transform.position : transform.position + Vector3.up * 1.6f;
            float reach = MeleeRange + 0.6f;
            // once duvar/baska bir sey varsa onun arkasindaki araca vurulmaz
            var me = PlayerController.Instance ? PlayerController.Instance.transform : transform;
            foreach (var h in Physics.RaycastAll(eye, fwd, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(me) || h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<RoadVehicle>()) continue;
                reach = Mathf.Min(reach, h.distance);
            }
            // arac govdesi: oyunun kendi arac kutusu (RoadVehicle.Hits) ile bakilir
            for (float d = 0.3f; d <= reach; d += 0.15f)
            {
                Vector3 p = eye + fwd * d;
                foreach (var v in RoadVehicle.All)
                {
                    if (!v || !v.Hits(p, 0.05f)) continue;
                    float sev = Mathf.Clamp(0.12f + dmg * 0.006f, 0.12f, 0.35f);
                    Vector3 vel = fwd * 2f;
                    var local = v.transform.InverseTransformPoint(p);
                    if (v is AvenueCar car)
                    {
                        local.y = Mathf.Clamp(local.y, 0.4f, 1.3f);
                        CarDamage.Crash(car, local, sev, vel);
                        SendCrash(car.Index, local, sev, vel);
                    }
                    else if (v is RouteTruck tr)
                    {
                        local.y = Mathf.Clamp(local.y, 0.6f, 2.5f);
                        CarDamage.CrashTruck(tr, local, sev, vel);
                        SendTruckCrash(tr.Index, local, sev, vel);
                    }
                    return;
                }
            }
        }

        /// <summary>(Sahip) Yakinimizda araba patladi: hasari sunucu verir.</summary>
        public void ExplosionHit(int dmg) { if (IsOwner) ExplosionHitRpc(Mathf.Clamp(dmg, 1, 80)); }

        [Rpc(SendTo.Server)]
        void ExplosionHitRpc(int dmg) => ServerDamage(Mathf.Clamp(dmg, 1, 80));

        /// <summary>(Sahip) Bir yaya bize yumruk atti: hasari sunucu verir.</summary>
        public void NpcHit(int dmg) { if (IsOwner) NpcHitRpc(Mathf.Clamp(dmg, 1, 15)); }

        [Rpc(SendTo.Server)]
        void NpcHitRpc(int dmg) => ServerDamage(Mathf.Clamp(dmg, 1, 15));

        /// <summary>Son olum bir araba carpmasiyla mi oldu? (olum ekraninda neden yazilir)</summary>
        public bool KilledByCar { get; private set; }

        /// <summary>(Sahip) Hareket eden bir arac govdemize girdiyse: aninda olum. Arabalar her bilgisayarda yerel
        /// surulur, bu yuzden kontrolu oyuncunun kendisi yapar ve sunucuya bildirir (hile yapan sadece kendini oldurur).</summary>
        void CarHitCheck(PlayerController pc)
        {
            if (KilledByCar) return;   // carpma zaten bildirildi, olum gelene kadar tekrar gonderme
            Vector3 p = pc.transform.position + Vector3.up * 0.9f;
            foreach (var b in RouteBus.Buses) if (b && b.Inside(p)) return;   // otobusun icindeyken hicbir arac ezemez (kaza olsa da)
            foreach (var v in RoadVehicle.All)
                if (v && v.Speed > 2f && v.Hits(p, 0.3f) && !(v is RouteBus rb && rb.Inside(p)) && !ReferenceEquals(v, pc.DrivenTruck))   // otobusun icindeyken ezilmezsin
                {
                    KilledByCar = true;
                    HitByCarRpc();
                    return;
                }
        }

        [Rpc(SendTo.Server)]
        void HitByCarRpc() => ServerDamage(MaxHealth * 10);

        // =================================================================== sunucu

        [Rpc(SendTo.Server)]
        void SwingRpc(Vector3 lookDir)
        {
            if (IsDead || Time.time < serverNextSwing - 0.1f) return;   // hile/spam korumasi (kucuk ag payi)
            serverNextSwing = Time.time + MeleeCooldown;

            // elde alet: kendi hasari ve menzili (sopa 34 hasar, 2.3 m); bos el (yumruk): 10 hasar, 1.7 m
            var tool = MeleeTool;
            bool bat = tool != null;
            int dmg = Mathf.RoundToInt((bat ? tool.damage : FistDamage) * MeleeMultiplier);   // Yakin dovus yetenegi
            float range = MeleeRange;
            Vector3 flat = new Vector3(lookDir.x, 0, lookDir.z);
            if (flat.sqrMagnitude < 1e-4f) flat = transform.forward;
            flat.Normalize();
            Vector3 me = transform.position;

            // sopa yay cizer: menzildeki en fazla 2 zombiye vurur (en yakindan baslayarak)
            Zombie first = null, second = null; float d1 = float.MaxValue, d2 = float.MaxValue;
            foreach (var z in Zombie.All)
            {
                if (!z || z.IsDead) continue;
                Vector3 to = z.transform.position - me;
                if (Mathf.Abs(to.y) > 1.6f) continue;
                to.y = 0;
                float d = to.magnitude;
                if (d > range || (d > 0.4f && Vector3.Angle(flat, to) > BatAngle)) continue;
                if (d < d1) { second = first; d2 = d1; first = z; d1 = d; }
                else if (d < d2) { second = z; d2 = d; }
            }
            if (first) { first.ServerHit(dmg, this); ServerAddXp(Skill.Melee, dmg * 0.4f); }
            if (second && bat) { second.ServerHit(dmg, this); ServerAddXp(Skill.Melee, dmg * 0.2f); }   // yumruk tek kisiye
            ServerGather(flat, tool, range);   // onundeki agac/hurda (Asama 14): yaninda zombi olsa da kesilir
        }

        /// <summary>(Sunucu) Agaca/hurdaya vurus: her vurusta kaynak, bitince ek kaynak. Toplama yetenegi hizlandirir.</summary>
        void ServerGather(Vector3 flat, ItemDef tool, float range)
        {
            if (!Outbreak.Enabled) return;
            var n = ResourceNodes.FindTarget(transform.position, flat, range);
            if (n == null) return;
            bool tree = n.kind == NodeKind.Tree;
            float frac = SkillFrac(Skill.Gathering);
            // aletin gucu: balta agacta 3, levye hurdada 3, sopa 1, yumruk 0.5. Toplama yetenegi hizlandirir.
            float toolPower = tool == null ? 0.5f : tree ? tool.chop : tool.pry;
            float power = toolPower * (1f + frac * Skills.GatherBonus);
            // her vurusta guc kadar kaynak (balta 3 kat hizli keser ama agac basina toplam ayni kalir)
            int amount = Mathf.FloorToInt(toolPower) + (Random.value < toolPower - Mathf.Floor(toolPower) ? 1 : 0);
            if (amount > 0 && Random.value < frac * Skills.GatherExtra) amount++;   // usta toplayici: ek kaynak
            bool done = ResourceNodes.ServerHit(n, power);
            if (done) amount += 2;
            var item = tree ? ItemId.Wood : ItemId.Metal;
            if (amount > 0) GiveOrDrop(new ItemStack(item, amount));
            int nails = !tree && Random.value < 0.3f ? Random.Range(1, 4) : 0;   // hurdadan bazen civi
            if (nails > 0) GiveOrDrop(new ItemStack(ItemId.Nails, nails));
            ServerAddXp(Skill.Gathering, 3f);

            string msg = amount > 0 ? $"+{amount} {ItemDB.Get(item).name}" : "";
            if (nails > 0) msg += (msg.Length > 0 ? ", " : "") + $"+{nails} Çivi";
            if (done) msg = (tree ? "Ağaç devrildi! " : "Hurda söküldü! ") + msg;
            if (msg.Length > 0) ToastRpc(msg);
        }

        /// <summary>(Sunucu) Oyuncuya hasar verir; can biterse oyuncu olur.</summary>
        public void ServerDamage(int amount)
        {
            if (!IsServer || IsDead || amount <= 0) return;
            if (amount < MaxHealth)   // araba carpmasi (aninda olum) haric: Dayaniklilik yetenegi hasari azaltir
            {
                ServerAddXp(Skill.Toughness, amount * 0.5f);
                amount = Mathf.Max(1, Mathf.RoundToInt(amount * DamageTakenMultiplier));
            }
            int h = Mathf.Max(0, health.Value - amount);
            health.Value = h;
            if (h == 0) { dead.Value = true; ServerDropAllAsBag(); ServerSkillDeathPenalty(); }
        }

        [Rpc(SendTo.Server)]
        void RespawnRpc()
        {
            if (!IsDead) return;
            health.Value = MaxHealth;
            dead.Value = false;
            ServerResetSurvival();
            GiveStarter();   // canta yerde kaldi; yeni bir sopayla basla
        }

        // =================================================================== olum / dogma (herkes)

        void OnDeadChanged(bool isDead)
        {
            if (isDead) Sfx.At(SfxBank.PlayerDeath, transform.position + Vector3.up * 1.4f, 0.9f, 1f, 30f);
            if (!IsOwner) return;
            var pc = PlayerController.Instance;
            if (!pc) return;
            pc.Dead = isDead;
            if (isDead) RespawnAt = Time.time + RespawnDelay;
            else { RespawnAtBedOrStart(pc); KilledByCar = false; }   // yatakta (varsa) ya da baslangic noktasinda, can dolu
        }
    }
}

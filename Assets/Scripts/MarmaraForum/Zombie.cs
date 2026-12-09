using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace MarmaraForum
{
    /// <summary>
    /// Normal zombi. SUNUCU-YETKILI: karar verme (dolas / fark et / kovala / saldir) ve yol bulma (NavMeshAgent)
    /// sadece sunucuda (host) calisir. Konum/donus NetworkTransform ile, durum (state) NetworkVariable ile tum
    /// oyunculara gider; her bilgisayar sadece gorunusu ve animasyonu cizer. Hile yapilamaz, herkes ayni zombiyi gorur.
    ///
    /// Hasar Asama 5'te: saldiri aninda <see cref="AttackLanded"/> olayi atilir, can sistemi oraya baglanacak.
    /// </summary>
    public class Zombie : NetworkBehaviour
    {
        public enum State : byte { Idle, Wander, Chase, Attack, Dead }

        public static readonly List<Zombie> All = new List<Zombie>();
        /// <summary>(Sunucu) Zombi bir oyuncuya vurdu; NetPlayer.Combat hasari buradan uygular.</summary>
        public static event System.Action<Zombie, NetPlayer> AttackLanded;

        // ---- ayarlar (normal zombi)
        const float WanderSpeed = 0.9f, ChaseSpeed = 3.4f;      // oyuncu yuruyusu 4.5, kosu 9 m/s: kacilabilir
        const float SightRange = 22f, SightAngle = 70f;          // gorus: 22 m, onunde 140 derecelik koni
        const float HearWalk = 6f, HearRun = 14f;                // yuruyen oyuncu 6 m, kosan 14 m'den duyulur
        const float LoseRange = 35f;                             // bu mesafeden uzaklasan hedef birakilir
        const float AttackRange = 1.6f, AttackCooldown = 1.4f, AttackHitDelay = 0.45f;
        const float WanderRadius = 14f;
        public const int MaxHp = 100;
        const float CorpseTime = 8f;                             // ceset bu kadar saniye sonra kaybolur
        const int StructureDamage = 15;                          // insa edilmis parcaya vurus hasari (duvar 400 can)
        const float BreachRange = 2.2f;                          // yolu kapatan parcaya bu kadar yakinsa ona vurur
        // gece (Asama 9): daha hizli, daha iyi duyar; acik el feneri uzaktan gorulur
        const float NightChaseSpeed = 4.0f, NightHearMul = 1.5f, TorchSightRange = 40f;
        const float HordeSpeed = 2.3f, HordeLoseRange = 250f;

        readonly NetworkVariable<byte> state = new NetworkVariable<byte>((byte)State.Idle);
        /// <summary>Gorunus tohumu (kiyafet/ten/cinsiyet). Sunucu dogururken verir, herkes ayni zombiyi cizer.</summary>
        public readonly NetworkVariable<int> look = new NetworkVariable<int>(0);

        /// <summary>Can: sadece sunucu yazar.</summary>
        readonly NetworkVariable<int> hp = new NetworkVariable<int>(MaxHp);

        public State Current => (State)state.Value;
        public bool IsDead => hp.Value <= 0;
        /// <summary>(Sunucu) Spawn'dan ONCE ayarlanir; ag degiskeni ancak spawn sirasinda yazilabildigi icin orada aktarilir.</summary>
        [System.NonSerialized] public int pendingLook;
        /// <summary>(Sunucu) Bolgeye gore can ve vurus gucu carpani (Asama 16). Spawn'dan ONCE ayarlanir.</summary>
        [System.NonSerialized] public float pendingHpMul = 1f, pendingDmgMul = 1f;
        /// <summary>(Sunucu) Oyuncuya vurus gucu carpani (tehlikeli bolgede daha sert vurur).</summary>
        public float DamageMul { get; private set; } = 1f;
        /// <summary>Gorunus tohumundaki bu bit: guclu zombi (biraz daha iri cizilir, herkes ayni gorur).</summary>
        public const int StrongBit = 1 << 30;
        public bool IsStrong => (look.Value & StrongBit) != 0;

        // ---- boss (Asama 17): 0 = normal zombi, digerleri Bosses.cs'deki BossDef.id
        readonly NetworkVariable<byte> boss = new NetworkVariable<byte>(0);
        readonly NetworkVariable<int> maxHp = new NetworkVariable<int>(MaxHp);
        /// <summary>(Sunucu) Spawn'dan ONCE: bu zombi hangi boss olacak (0 = normal).</summary>
        [System.NonSerialized] public byte pendingBoss;
        [System.NonSerialized] public int pendingMaxHp;
        public bool IsBoss => boss.Value != 0;
        public BossDef Boss => Bosses.Get(boss.Value);
        public int Hp => hp.Value;
        public int MaxHpNow => maxHp.Value;
        float nextSlam, slamAt = -1f;
        float AtkRange => IsBoss ? 2.4f : AttackRange;

        // ---- sunucu tarafi
        NavMeshAgent agent;
        Vector3 home;
        NetPlayer target;
        Structure breach;                 // yolu kapatan ve su an vurdugu parca (yoksa null)
        Vector3 breachPoint, stuckRef;
        float stuckSince, breachGrace;
        bool horde;                       // gece surusunun parcasi: hedefe (us/oyuncu) yuruyor, uzakta diye silinmez
        Vector3 hordeGoal;
        public bool IsHorde => horde;
        float nextThink, nextAttack, hitAt = -1f, idleUntil, staggerUntil;
        System.Random rnd;

        // ---- gorunus / animasyon (her bilgisayarda)
        CharacterBuilder.Rig rig;
        ZombieModel model;   // gercek 3D model (varsa; yoksa ilkel govde)
        CapsuleCollider body;
        Vector3 lastPos;
        float phase, attackT = 10f, hurtT = 10f, deadT;
        float animAcc; int animFrame;
        State voiceState; float groanAt = -1f;   // ses (Sfx.cs)   // uzak zombi: animasyon her 3 karede bir (Asama 11)
        State lastState;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); AttackLanded = null; }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            name = "Zombie " + NetworkObjectId;
            if (IsServer)
            {
                look.Value = pendingLook;
                boss.Value = pendingBoss;
                int m = pendingBoss != 0 ? pendingMaxHp : Mathf.Max(1, Mathf.RoundToInt(MaxHp * pendingHpMul));
                maxHp.Value = m; hp.Value = m;
                DamageMul = pendingBoss != 0 ? Boss.dmgMul : pendingDmgMul;
                nextSlam = Time.time + 4f;
            }
            else look.OnValueChanged += (_, __) => BuildAvatar();   // gorunus degeri gec gelirse yeniden ciz
            BuildAvatar();
            lastPos = transform.position;
            hp.OnValueChanged += (oldV, newV) =>
            {
                if (newV >= oldV) return;
                hurtT = 0f;
                Sfx.At(oldV - newV >= 20 ? SfxBank.BatHit : SfxBank.Punch, transform.position + Vector3.up * 1.3f, 1f, 1f, 35f);
            };
            // kursunlarin carpabilmesi ve oyuncunun zombinin icinden gecmemesi icin govde carpisma kapsulu
            body = gameObject.AddComponent<CapsuleCollider>();
            body.height = 1.75f; body.radius = 0.3f; body.center = new Vector3(0, 0.88f, 0);
            body.enabled = !IsDead;
            state.OnValueChanged += (_, s) => { if (body) body.enabled = (State)s != State.Dead; };

            if (IsServer)
            {
                rnd = new System.Random(look.Value);
                home = transform.position;
                agent = gameObject.AddComponent<NavMeshAgent>();
                agent.radius = 0.35f; agent.height = 1.8f;
                agent.speed = WanderSpeed; agent.acceleration = 12f; agent.angularSpeed = 300f;
                agent.stoppingDistance = 0.2f;
                agent.autoBraking = true;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;   // 50+ zombi icin ucuz
                agent.avoidancePriority = 30 + rnd.Next(40);
                agent.Warp(transform.position);
                nextThink = Time.time + (float)rnd.NextDouble() * 0.3f;   // hepsi ayni karede dusunmesin
            }
        }

        public override void OnNetworkDespawn() => All.Remove(this);

        // =================================================================== sunucu: yapay zeka

        void Update()
        {
            if (!IsSpawned || !IsServer || IsDead || agent == null || !agent.isOnNavMesh) return;

            // saldiri: vurus ani kol savrulmasinin ortasina denk gelir
            if (hitAt > 0f && Time.time >= hitAt)
            {
                hitAt = -1f;
                if (breach) { if (breach.IsSpawned) breach.ServerDamage(StructureDamage); }
                else if (target && Flat(target.transform.position - transform.position) < AtkRange + 0.4f)
                    AttackLanded?.Invoke(this, target);
            }
            if (IsBoss) BossSlamUpdate();

            if (Time.time < nextThink || Time.time < staggerUntil) return;
            nextThink = Time.time + 0.2f;   // saniyede 5 karar: 50 zombi icin bile hafif
            Think();
        }

        void Think()
        {
            // hedef hala gecerli mi?
            if (target && (!target.IsSpawned || target.IsDead || Flat(target.transform.position - transform.position) > (horde ? HordeLoseRange : LoseRange))) target = null;
            // boss kendi bolgesinden cok uzaklasmaz: evinden 45 m'yi gecince birakir ve geri doner
            if (IsBoss && target && Flat(transform.position - home) > Bosses.Leash) target = null;
            if (!target) target = Detect();
            if (IsBoss && target && Flat(target.transform.position - home) > Bosses.Leash + 5f) target = null;

            if (target)
            {
                Vector3 tp = target.transform.position;
                float d = Flat(tp - transform.position);
                if (d <= AtkRange)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                    FaceTowards(tp);
                    if (Time.time >= nextAttack)
                    {
                        nextAttack = Time.time + AttackCooldown;
                        hitAt = Time.time + AttackHitDelay;
                        Set(State.Attack);
                    }
                    else if (Time.time > nextAttack - AttackCooldown + 0.8f) Set(State.Chase);
                    breach = null;
                    return;
                }
                agent.speed = IsBoss ? Boss.speed : WorldClock.IsNight ? NightChaseSpeed : ChaseSpeed;
                agent.SetDestination(tp);
                breach = FindBreach();
                if (breach) { AttackBreach(); return; }
                agent.isStopped = false;
                Set(State.Chase);
                return;
            }

            // gece surusu: hedef noktaya (us veya oyuncunun son yeri) yuru; yol kapaliysa duvarlari kir
            if (horde)
            {
                agent.isStopped = false;
                agent.speed = HordeSpeed;
                agent.SetDestination(hordeGoal);
                breach = FindBreach();
                if (breach) { AttackBreach(); return; }
                if (Flat(hordeGoal - transform.position) > 4f) { Set(State.Chase); return; }
                home = hordeGoal;   // vardi: artik burada dolasir
            }
            breach = null;
            stuckRef = transform.position; stuckSince = Time.time;   // kovalamiyor: takilma sayaci sifir

            // hedef yok: rastgele dolas, arada dur
            agent.speed = WanderSpeed;
            agent.isStopped = false;
            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;
            if (Current == State.Chase || Current == State.Attack) { arrived = true; idleUntil = 0f; }
            if (!arrived) { Set(State.Wander); return; }

            if (Time.time < idleUntil) { Set(State.Idle); return; }
            if (rnd.NextDouble() < 0.35) { idleUntil = Time.time + 2f + (float)rnd.NextDouble() * 4f; Set(State.Idle); return; }

            var p = home + new Vector3(((float)rnd.NextDouble() * 2f - 1f) * WanderRadius, 0, ((float)rnd.NextDouble() * 2f - 1f) * WanderRadius);
            if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
            Set(State.Wander);
        }

        /// <summary>Yol insa edilmis bir parcayla kapali: dur, parcaya don ve vur (Asama 8).</summary>
        void AttackBreach()
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            FaceTowards(breachPoint);
            if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + AttackCooldown;
                hitAt = Time.time + AttackHitDelay;
                Set(State.Attack);
            }
            else if (Time.time > nextAttack - AttackCooldown + 0.8f) Set(State.Chase);
        }

        /// <summary>(Sunucu) Gece surusune katar: hedef noktaya yurur; chase verilirse dogrudan o oyuncunun pesine duser.</summary>
        public void ServerHorde(Vector3 goal, NetPlayer chase)
        {
            if (!IsServer || IsDead) return;
            horde = true; hordeGoal = goal;
            if (chase && !chase.IsDead) target = chase;
            stuckRef = transform.position; stuckSince = Time.time;
            nextThink = 0f;
        }

        /// <summary>(Sunucu) Sabah oldu: suru dagilir, normal zombi gibi davranir.</summary>
        public void ServerEndHorde() { horde = false; }

        /// <summary>
        /// Hedefe giden yol insa edilmis bir parcayla kapali mi? Iki durum: (1) yol haritasi hedefe tam yol bulamadi
        /// ve zombi yolun sonuna geldi, (2) zombi 2 saniyedir ilerleyemiyor. Ikisinde de yakinda bir parca varsa onu dondurur.
        /// </summary>
        Structure FindBreach()
        {
            if (Structure.All.Count == 0) return null;
            if ((object)breach != null && (!breach || !breach.IsSpawned))
            {
                // vurdugu parca yikildi: yol haritasi guncellenene kadar 1 sn bekle, acilan bosluktan gecmeyi denesin
                breach = null; breachGrace = Time.time + 1f;
                stuckRef = transform.position; stuckSince = Time.time;
            }
            if (Time.time < breachGrace) return null;
            if ((transform.position - stuckRef).sqrMagnitude > 0.36f) { stuckRef = transform.position; stuckSince = Time.time; }
            if (breach && breach.IsSpawned)   // zaten vuruyorsa, parca yikilana kadar devam
                return Structure.Nearest(transform.position, BreachRange + 0.4f, out breachPoint) == breach ? breach : Structure.Nearest(transform.position, BreachRange, out breachPoint);
            bool partial = !agent.pathPending && agent.pathStatus != NavMeshPathStatus.PathComplete && agent.remainingDistance < 1.5f;
            bool stuck = Time.time - stuckSince > 2f;
            if (!partial && !stuck) return null;
            return Structure.Nearest(transform.position, BreachRange, out breachPoint);
        }

        /// <summary>En yakin fark edilen oyuncu: gorus konisinde ve arada duvar yoksa, ya da sesi duyuluyorsa.</summary>
        NetPlayer Detect()
        {
            NetPlayer best = null; float bestD = float.MaxValue;
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            foreach (var p in NetPlayer.All)
            {
                if (!p || !p.IsSpawned || p.IsDead) continue;
                Vector3 to = p.transform.position - transform.position;
                float d = Flat(to);
                if (d > Mathf.Max(SightRange, HearRun * NightHearMul, TorchSightRange)) continue;   // hicbir sekilde fark edemez

                bool night = WorldClock.IsNight;
                float sneak = p.Crouching ? p.StealthMultiplier : 1f;   // Gizlilik yetenegi: egilen usta oyuncu daha da gec fark edilir
                float hear = (p.Crouching ? HearWalk * 0.35f * sneak : p.Speed > 6f ? HearRun : p.Speed > 0.5f ? HearWalk : HearWalk * 0.4f) * (night ? NightHearMul : 1f);   // egilen oyuncu cok az duyulur
                bool heard = d < hear;
                bool seen = false;
                // gece acik el feneri: isigi uzaktan ve her yonden fark edilir (yeter ki arada duvar olmasin)
                bool torch = night && p.FlashlightOn && d < TorchSightRange;
                if (!heard && (torch || (d < SightRange * (0.4f + 0.6f * sneak) && Vector3.Angle(transform.forward, new Vector3(to.x, 0, to.z)) < SightAngle)))
                {
                    Vector3 chest = p.transform.position + Vector3.up * 1.2f;
                    // arada bir sey varsa (duvar) goremez; carpan sey oyuncunun kendisiyse (host'un CharacterController'i) gorur
                    seen = !Physics.Linecast(eye, chest, out var h, ~0, QueryTriggerInteraction.Ignore) || h.distance > Vector3.Distance(eye, chest) - 0.8f;
                }
                if ((heard || seen) && d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        void FaceTowards(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 60f);
        }

        void Set(State s) { if (state.Value != (byte)s) state.Value = (byte)s; }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>(Sunucu) Sopa vb. ile hasar. Vurulan zombi sendeler ve vurana doner; can biterse olur.</summary>
        public void ServerHit(int dmg, NetPlayer from)
        {
            if (!IsServer || !IsSpawned || IsDead) return;
            hp.Value = Mathf.Max(0, hp.Value - dmg);
            hitAt = -1f;                                   // vurulunca saldirisi bozulur
            if (from && !from.IsDead) target = from;       // arkadan vurulsa bile vurana doner
            if (IsDead) { Die(); return; }

            if (IsBoss) { nextThink = 0f; return; }   // boss sendelemez, geri sekmez
            staggerUntil = Time.time + 0.45f;
            if (agent && agent.isOnNavMesh)
            {
                agent.isStopped = true; agent.velocity = Vector3.zero;
                if (from)
                {
                    Vector3 away = transform.position - from.transform.position; away.y = 0;
                    if (away.sqrMagnitude > 1e-4f) agent.Move(away.normalized * 0.45f);   // geri sekme
                }
            }
            nextThink = 0f;
        }

        /// <summary>(Sunucu) Boss yere vurusu: yakindaki herkese hasar. Once 0.9 sn uyari (ses + kol kalkar), kacan kurtulur.</summary>
        void BossSlamUpdate()
        {
            if (slamAt > 0f && Time.time >= slamAt)
            {
                slamAt = -1f;
                foreach (var p in NetPlayer.All)
                    if (p && !p.IsDead && Flat(p.transform.position - transform.position) < Bosses.SlamRadius && Mathf.Abs(p.transform.position.y - transform.position.y) < 2f)
                        p.ServerDamage(Mathf.RoundToInt(Bosses.SlamDamage * DamageMul / 2f));
                SlamFxRpc(false);
                return;
            }
            if (slamAt > 0f || !target || Time.time < nextSlam) return;
            if (Flat(target.transform.position - transform.position) > Bosses.SlamRadius - 0.5f) return;
            nextSlam = Time.time + Bosses.SlamCooldown;
            slamAt = Time.time + 0.9f;
            hitAt = -1f; nextAttack = Time.time + 1.6f;
            Set(State.Attack);
            SlamFxRpc(true);
        }

        [Rpc(SendTo.Everyone)]
        void SlamFxRpc(bool warn)
        {
            Vector3 p = transform.position;
            if (warn) { Sfx.At(SfxBank.Growls[0], p + Vector3.up * 2f, 1f, 0.55f, 50f); return; }
            Sfx.At(SfxBank.MetalHit, p, 1f, 0.45f, 60f);
            Sfx.At(SfxBank.BatHit, p, 1f, 0.5f, 60f);
            SlamRing.Spawn(p, Bosses.SlamRadius);
        }

        /// <summary>(Sunucu) Boss evini belirler (dogdugu yer).</summary>
        public void ServerSetHome(Vector3 h) { home = h; }

        /// <summary>(Sunucu) Silah sesi vb.: hedefi yoksa sesin kaynagina yonelir.</summary>
        public void ServerAlert(NetPlayer p)
        {
            if (!IsServer || IsDead || !p || p.IsDead) return;
            if (!target || Flat(target.transform.position - transform.position) > Flat(p.transform.position - transform.position) + 5f) target = p;
            nextThink = 0f;
        }

        // =================================================================== parcalanma (sadece gorsel)

        bool dismembered, offHead, offArmL, offArmR;
        static Material bloodMat;

        /// <summary>Olen zombilerin bir kisminin kafasi / kolu kopup yere duser. Hangisinin kopacagi zombinin ag
        /// numarasindan secilir: her bilgisayar ayni zombide ayni seyi gorur (aga veri gitmez). Bosslar parcalanmaz.</summary>
        void Dismember()
        {
            dismembered = true;
            if (IsBoss || (rig == null && model == null)) return;
            uint h = (uint)(NetworkObjectId * 2654435761UL >> 7);
            uint r = h % 100;
            offHead = r < 18 || (r >= 42 && r < 48);
            offArmL = r >= 18 && r < 30;
            offArmR = (r >= 30 && r < 42) || (r >= 42 && r < 48);
            var rnd = new System.Random((int)h);
            float R() => (float)rnd.NextDouble() * 2f - 1f;
            if (!bloodMat) bloodMat = B.Lit(new Color(0.45f, 0.03f, 0.02f), 0.6f);
            var blood = bloodMat;
            if (model)
            {
                // gercek model: kopan kemigi kucult (kafa/kol kaybolur), yerine kanli bir parca firlat
                var a = model.Anim;
                if (offHead) PopBone(a.GetBoneTransform(HumanBodyBones.Head), 0.2f, new Vector3(R() * 1.5f, 3.5f, R() * 1.5f), blood, rnd);
                if (offArmL) PopBone(a.GetBoneTransform(HumanBodyBones.LeftUpperArm), 0.12f, -transform.right * 2.2f + Vector3.up * 2.5f, blood, rnd);
                if (offArmR) PopBone(a.GetBoneTransform(HumanBodyBones.RightUpperArm), 0.12f, transform.right * 2.2f + Vector3.up * 2.5f, blood, rnd);
            }
            else
            {
            if (offHead) Pop(rig.head, new Vector3(R() * 1.5f, 3.5f, R() * 1.5f), blood, rnd);
            if (offArmL) Pop(rig.armL, -transform.right * 2.2f + Vector3.up * 2.5f, blood, rnd);
            if (offArmR) Pop(rig.armR, transform.right * 2.2f + Vector3.up * 2.5f, blood, rnd);
            }
            if (offHead || offArmL || offArmR)   // yerde kan golu
                B.Cyl(transform, new Vector3(0f, 0.02f, -0.6f), 0.55f + R() * 0.1f, 0.01f, blood, false, null, "BloodPool", false);
        }

        void PopBone(Transform bone, float size, Vector3 vel, Material blood, System.Random rnd)
        {
            if (!bone) return;
            var at = bone.position;
            bone.localScale = Vector3.one * 0.001f;   // insansi animasyon olcek yazmaz: kemik gizli kalir
            var chunk = new GameObject("Gib").transform;
            chunk.position = at;
            B.Sphere(chunk, Vector3.zero, new Vector3(size, size * 1.15f, size), B.Lit(new Color(0.42f, 0.4f, 0.34f), 0.3f), false, "Chunk");
            B.Sphere(chunk, new Vector3(0, -size * 0.45f, 0), Vector3.one * size * 0.7f, blood, false, "ChunkBlood", false);
            chunk.SetParent(transform, true);
            var g = chunk.gameObject.AddComponent<Gib>();
            g.vel = vel; g.spin = new Vector3((float)rnd.NextDouble() * 720f - 360f, (float)rnd.NextDouble() * 720f - 360f, (float)rnd.NextDouble() * 720f - 360f);
            B.Sphere(bone.parent ? bone.parent : transform, bone.parent ? bone.parent.InverseTransformPoint(at) : Vector3.up, Vector3.one * 0.14f / Mathf.Max(0.01f, bone.parent ? bone.parent.lossyScale.x : 1f), blood, false, "Stump", false);
            Sfx.At(SfxBank.WoodHit, at, 0.5f, 0.6f, 20f);
        }

        void Pop(Transform part, Vector3 vel, Material blood, System.Random rnd)
        {
            if (!part) return;
            var anchor = part.parent;
            part.SetParent(transform, true);   // ceset kalkinca parca da kalkar
            var g = part.gameObject.AddComponent<Gib>();
            g.vel = vel; g.spin = new Vector3((float)rnd.NextDouble() * 720f - 360f, (float)rnd.NextDouble() * 720f - 360f, (float)rnd.NextDouble() * 720f - 360f);
            if (anchor)   // kopan yerde kanli bir kesik
                B.Sphere(anchor, anchor.InverseTransformPoint(part.position), Vector3.one * 0.14f, blood, false, "Stump", false);
            Sfx.At(SfxBank.WoodHit, part.position, 0.5f, 0.6f, 20f);
        }

        void Die()
        {
            Set(State.Dead);
            if (IsBoss) Bosses.ServerOnBossDied(this, target);
            if (agent) agent.enabled = false;              // ceset yerinde kalir, yol tikamaz
            StartCoroutine(RemoveLater());
        }

        System.Collections.IEnumerator RemoveLater()
        {
            yield return new WaitForSeconds(CorpseTime);
            ServerRemove();
        }

        /// <summary>(Sunucu) Zombiyi kaldirir; ZombieDirector uzaklasan zombiler icin cagirir.</summary>
        public void ServerRemove() { if (IsServer && IsSpawned) NetworkObject.Despawn(true); }

        // =================================================================== gorunus + animasyon (herkes)

        void BuildAvatar()
        {
            if (rig != null && rig.root) Destroy(rig.root.gameObject);
            if (model) Destroy(model.gameObject);
            rig = null; model = null;
            if (ZombieModel.Available && Boss == null)
            {
                float ms = 0.94f + 0.12f * (float)new System.Random(look.Value ^ 0x5a5a).NextDouble();
                if (IsStrong) ms *= 1.12f;
                model = ZombieModel.Create(transform, look.Value, ms);
                return;
            }
            var r = new System.Random(look.Value);
            bool female = r.NextDouble() < 0.4;
            var st = CharacterBuilder.RandomStyle(r, female);
            ZombieLook.Dress(st, r);
            var bd = Boss;
            if (bd != null)   // boss: kendine ozgu kiyafet, iri ve kalin govde
            {
                st.jacket = st.jacketHi = bd.jacket; st.inner = bd.inner; st.pants = bd.pants;
                st.girth = bd.girth; st.hat = null; st.longHair = false;
            }
            rig = CharacterBuilder.Build(transform, st);
            rig.root.name = "ZombieAvatar";
            ZombieLook.Decorate(rig, st, r, bd == null, bd == null && r.NextDouble() < 0.25);
            float s = 0.92f + 0.14f * (float)r.NextDouble();
            if (IsStrong) s *= 1.12f;   // guclu zombi (AVM ici, depolar): daha iri
            if (bd != null) s = bd.scale;
            rig.root.localScale = Vector3.one * s;
        }

        /// <summary>Siradan bir kiyafeti zombiye cevirir: solgun yesilimsi ten, soluk/kirli kiyafet, kizil goz.</summary>
        static void Zombify(CharacterBuilder.Style st, System.Random r)
        {
            string[] skins = { "#8E9C83", "#9AA48C", "#7F8C78", "#A3A08A", "#8A9488" };
            st.name = "Zombi";
            st.skin = skins[r.Next(skins.Length)];
            st.eye = "#B0201A";
            st.jacket = Dirty(st.jacket, r); st.jacketHi = Dirty(st.jacketHi, r);
            st.inner = Dirty(st.inner, r); st.pants = Dirty(st.pants, r); st.shoe = Dirty(st.shoe, r);
            st.hair = Dirty(st.hair, r);
        }

        static string Dirty(string hex, System.Random r)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            Color.RGBToHSV(c, out var h, out var s, out var v);
            c = Color.HSVToRGB(h, s * 0.45f, v * 0.62f);                                   // soluk ve koyu
            c = Color.Lerp(c, new Color(0.30f, 0.24f, 0.17f), 0.25f + 0.2f * (float)r.NextDouble());   // toprak/kir
            if (r.NextDouble() < 0.3) c = Color.Lerp(c, new Color(0.35f, 0.04f, 0.03f), 0.35f);       // kan lekesi tonu
            return "#" + ColorUtility.ToHtmlStringRGB(c);
        }

        /// <summary>Zombi sesleri: ara sira inilti; seni gorunce hirlama, saldirirken ciglik, olurken son inilti.</summary>
        void Voice()
        {
            var st = Current;
            Vector3 mouth = transform.position + Vector3.up * 1.6f;
            if (groanAt < 0f) { voiceState = st; groanAt = Time.time + Random.Range(1f, 10f); return; }   // ilk kare: sessiz basla
            if (st != voiceState)
            {
                if (st == State.Dead) Sfx.At(SfxBank.ZombieDeath, mouth, 0.9f, Random.Range(0.85f, 1.1f), 35f);
                else if (st == State.Chase && voiceState != State.Attack)
                    Sfx.At(SfxBank.Growls[Random.Range(0, SfxBank.Growls.Length)], mouth, 1f, Random.Range(0.85f, 1.15f), 40f);
                else if (st == State.Attack) Sfx.At(SfxBank.ZombieAttack, mouth, 0.9f, Random.Range(0.85f, 1.15f), 30f);
                voiceState = st;
            }
            if (st != State.Dead && Time.time >= groanAt)
            {
                bool chasing = st == State.Chase || st == State.Attack;
                groanAt = Time.time + (chasing ? Random.Range(2.5f, 5f) : Random.Range(6f, 14f));
                Sfx.At(SfxBank.Groans[Random.Range(0, SfxBank.Groans.Length)], mouth, chasing ? 0.8f : 0.55f, Random.Range(0.8f, 1.15f), 30f);
            }
        }

        void LateUpdate()
        {
            if (rig == null && model == null) return;
            if (SfxBank.Groans != null) Voice();
            // uzaktaki (40 m+) zombinin kol/bacak hareketini 3 karede bir guncelle: ekranda fark edilmez, islemciyi rahatlatir
            animAcc += Time.deltaTime;
            var cam = Camera.main;
            if (cam && (cam.transform.position - transform.position).sqrMagnitude > 1600f && (++animFrame % 3) != 0) return;
            float dt = Mathf.Max(animAcc, 1e-4f);
            animAcc = 0f;
            var v = (transform.position - lastPos) / dt; lastPos = transform.position;
            float speed = Mathf.Min(new Vector2(v.x, v.z).magnitude, 6f);

            var st = Current;
            hurtT += dt;
            if (model)
            {
                if (st == State.Dead && lastState != State.Dead && !dismembered) Dismember();
                model.Tick(speed, st == State.Attack, st == State.Dead, dt);
                lastState = st;
                return;
            }
            if (st == State.Dead)
            {
                // yere yigilma: geriye dogru devrilir, kollar yana duser
                if (lastState != State.Dead && !dismembered) Dismember();
                deadT = Mathf.Min(deadT + dt * 1.8f, 1f);
                float e = 1f - (1f - deadT) * (1f - deadT) * (1f - deadT);
                rig.root.localRotation = Quaternion.Euler(-88f * e, 0, 0);
                rig.root.localPosition = new Vector3(0, 0.12f * e, 0);
                if (!offArmL) rig.armL.localRotation = Quaternion.Euler(Mathf.Lerp(-80f, -160f, e), 0, -30f * e);
                if (!offArmR) rig.armR.localRotation = Quaternion.Euler(Mathf.Lerp(-80f, -150f, e), 0, 35f * e);
                rig.legL.localRotation = Quaternion.Euler(-8f * e, 0, -6f * e);
                rig.legR.localRotation = Quaternion.Euler(4f * e, 0, 8f * e);
                rig.kneeL.localRotation = rig.kneeR.localRotation = Quaternion.identity;
                rig.torso.localRotation = Quaternion.Euler(0, 0, 0);
                if (!offHead) rig.head.localRotation = Quaternion.Euler(0, 0, 40f * e);
                lastState = st;
                return;
            }
            if (st == State.Attack && lastState != State.Attack) attackT = 0f;
            lastState = st;
            attackT += dt;

            // aksak, surunen yuruyus: dusuk adim, sallanan govde
            float amp = Mathf.Clamp01(speed / 3.5f) * 34f;
            phase += dt * (1.8f + speed * 1.6f);
            float sw = Mathf.Sin(phase) * amp;
            rig.legL.localRotation = Quaternion.Euler(sw, 0, 0);
            rig.legR.localRotation = Quaternion.Euler(-sw * 0.7f, 0, 0);   // bir bacak aksak
            rig.kneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Cos(phase)) * amp * 0.9f, 0, 0);
            rig.kneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Cos(phase)) * amp * 0.6f + 6f, 0, 0);

            // kollar one uzanmis (kovalarken daha yukarida); saldiri: iki kol hizla asagi savrulur
            float reach = st == State.Chase || st == State.Attack ? -82f : -55f;
            float strike = attackT < 0.7f ? Mathf.Sin(attackT / 0.7f * Mathf.PI) : 0f;
            float armX = Mathf.Lerp(reach, -120f, strike) + (st == State.Attack ? 0 : Mathf.Sin(phase * 0.5f) * 6f);
            rig.armL.localRotation = Quaternion.Euler(armX + sw * 0.15f, 0, -8f);
            rig.armR.localRotation = Quaternion.Euler(armX - sw * 0.15f, 0, 8f);

            // kambur govde, yana dusuk bas
            float bob = Mathf.Abs(Mathf.Cos(phase)) * amp * 0.0007f;
            rig.torso.localPosition = new Vector3(0, 1.0f - rig.legDrop - 0.03f + bob, 0);
            float hurt = hurtT < 0.35f ? Mathf.Sin(hurtT / 0.35f * Mathf.PI) : 0f;   // darbe: govde geriye savrulur
            rig.torso.localRotation = Quaternion.Euler(14f + strike * 18f - hurt * 30f, 0, Mathf.Sin(phase * 0.5f) * 4f + hurt * 8f);
            rig.head.localRotation = Quaternion.Euler(10f, 0, 16f + Mathf.Sin(Time.time * 0.7f + look.Value) * 5f);
        }
    }

    /// <summary>Kopan parca: firlar, doner, yere duser ve orada kalir. Fizik motoru kullanmaz (oyuncuya takilmaz).</summary>
    public class Gib : MonoBehaviour
    {
        public Vector3 vel, spin;
        bool resting;

        void Update()
        {
            if (resting) return;
            float dt = Time.deltaTime;
            vel += Physics.gravity * dt;
            var p = transform.position + vel * dt;
            if (vel.y < 0f && Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.5f + -vel.y * dt, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<Zombie>() && !(hit.collider is CharacterController))
            {
                p.y = hit.point.y + 0.08f;
                if (vel.magnitude < 1.5f) { resting = true; transform.position = p; return; }
                vel = new Vector3(vel.x * 0.4f, -vel.y * 0.25f, vel.z * 0.4f);   // sekme
                spin *= 0.4f;
            }
            transform.position = p;
            transform.Rotate(spin * dt, Space.World);
        }
    }
}

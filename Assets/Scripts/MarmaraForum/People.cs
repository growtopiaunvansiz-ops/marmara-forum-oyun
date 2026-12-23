using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MarmaraForum
{
    /// <summary>
    /// Gercek yaya modeli (Mixamo, Resources/People) + animasyonlar (Resources/PeopleAnim). Zombi modeliyle ayni yontem:
    /// Animator Controller yok, klipler Playables ile karistirilir. Eksik klip varsa yakin bir klip kullanilir
    /// (yurume yoksa zombi yuruyusu vb.); Mixamo'dan indirilip PeopleAnim'e konunca kendiliginden gecer.
    /// PeopleAnim dosya adlari: idle, walk, run, fight_idle, punch, hit, knockout.
    /// </summary>
    public class PersonModel : MonoBehaviour
    {
        static GameObject[] models;
        static AnimationClip[] src;
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; models = null; }

        public const int Idle = 0, Walk = 1, Run = 2, FightIdle = 3, Punch = 4, Hit = 5, Down = 6;

        static AnimationClip Clip(string folder, string n)
        {
            foreach (var c in Resources.LoadAll<AnimationClip>(folder + "/" + n))
                if (!c.name.StartsWith("__preview__")) return c;
            return null;
        }

        static AnimationClip First(params AnimationClip[] cs) { foreach (var c in cs) if (c) return c; return null; }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            models = Resources.LoadAll<GameObject>("People");
            var fightIdle = Clip("PeopleAnim", "fight_idle");
            var walk = First(Clip("PeopleAnim", "walk"), Clip("ZombieAnim", "walk2"), Clip("ZombieAnim", "walk"));
            var idle = First(Clip("PeopleAnim", "idle"), fightIdle, Clip("ZombieAnim", "idle"));
            src = new[]
            {
                idle,
                walk,
                First(Clip("PeopleAnim", "run"), Clip("ZombieAnim", "run"), walk),
                First(fightIdle, idle),
                First(Clip("PeopleAnim", "punch"), fightIdle, idle),
                Clip("PeopleAnim", "hit"),   // yoksa darbe tepkisi koddan (govde geri savrulur)
                First(Clip("PeopleAnim", "knockout"), Clip("ZombieAnim", "death"), idle),
            };
            if (models.Length == 0 || !idle || !walk) models = new GameObject[0];
        }

        public static bool Available { get { Load(); return models.Length > 0; } }

        Animator anim;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] clips;
        float[] w;
        float punchT = 99f, hitT = 99f, downT = -1f;
        Transform spine, footL, footR;
        float ground;   // modelin yere oturmasi icin dikey duzeltme (ayaklar zemine)

        public static PersonModel Create(Transform parent, int seed)
        {
            Load();
            var r = new System.Random(seed * 31 + 7);
            var go = Instantiate(models[r.Next(models.Length)], parent, false);
            go.name = "PersonModel";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var pm = go.AddComponent<PersonModel>();
            pm.Setup(r);
            return pm;
        }

        void Setup(System.Random r)
        {
            anim = GetComponent<Animator>();
            if (!anim) anim = gameObject.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            if (anim.avatar && anim.avatar.isHuman)
            {
                spine = anim.GetBoneTransform(HumanBodyBones.Spine);
                footL = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                footR = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = false;

            graph = PlayableGraph.Create("Person");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, src.Length);
            clips = new AnimationClipPlayable[src.Length];
            w = new float[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                if (!src[i]) continue;
                clips[i] = AnimationClipPlayable.Create(graph, src[i]);
                clips[i].SetTime(r.NextDouble() * src[i].length);
                graph.Connect(clips[i], 0, mixer, i);
            }
            w[Idle] = 1f; mixer.SetInputWeight(Idle, 1f);
            var output = AnimationPlayableOutput.Create(graph, "Person", anim);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        static float Len(int i) => src[i] ? src[i].length : 1f;

        /// <summary>Yumruk at (klip bastan oynar).</summary>
        public void DoPunch() { punchT = 0f; if (src != null && clips != null && src[Punch]) clips[Punch].SetTime(0); }
        /// <summary>Darbe aldi.</summary>
        public void DoHit() { hitT = 0f; if (src != null && clips != null && src[Hit]) clips[Hit].SetTime(0); }
        /// <summary>Yere yigildi / kalkti.</summary>
        public void SetDown(bool down)
        {
            if (src == null || clips == null) return;
            if (down && downT < 0f) { downT = 0f; if (src[Down]) { clips[Down].SetTime(0); clips[Down].SetSpeed(1); } }
            if (!down) downT = -1f;
        }

        /// <summary>Her kare: hiz (m/s) ve kavga durusunda mi.</summary>
        public void Tick(float speed, bool fighting, float dt)
        {
            // oyun acikken kod yeniden derlendiyse paylasilan klipler silinmistir: bu model artik oynatilamaz
            if (src == null || clips == null || !graph.IsValid()) return;
            int target;
            punchT += dt; hitT += dt;
            if (downT >= 0f)
            {
                downT += dt;
                float dl = Len(Down);
                if (clips[Down].IsValid() && clips[Down].GetTime() >= dl - 0.02f) { clips[Down].SetTime(dl - 0.02f); clips[Down].SetSpeed(0); }
                target = Down;
            }
            else if (src[Hit] && hitT < Len(Hit) * 0.8f) target = Hit;
            else if (punchT < Len(Punch) * 0.95f) target = Punch;
            else if (speed > 2.6f) target = Run;
            else if (speed > 0.25f) target = Walk;
            else target = fighting ? FightIdle : Idle;
            if (clips[Walk].IsValid()) clips[Walk].SetSpeed(Mathf.Clamp(speed / 1.3f, 0.6f, 1.8f));
            if (clips[Run].IsValid()) clips[Run].SetSpeed(Mathf.Clamp(speed / 4.5f, 0.7f, 1.4f));
            float fade = dt / (target == Down ? 0.12f : target == Punch || target == Hit ? 0.08f : 0.22f);
            for (int i = 0; i < w.Length; i++)
            {
                w[i] = Mathf.MoveTowards(w[i], i == target && src[i] ? 1f : 0f, fade);
                mixer.SetInputWeight(i, w[i]);
            }
        }

        void LateUpdate()
        {
            // darbe klibi yoksa: govde kisa sure geri savrulur
            if (src == null) return;
            // ayaklari yere oturt: animasyon kalcayi farkli yukseklikte birakabiliyor (model yere gomuluyordu)
            if (footL && footR && transform.parent && downT < 0f)
            {
                float feet = Mathf.Min(footL.position.y, footR.position.y);
                float want = transform.parent.position.y + 0.09f;   // ayak bilegi yerden ~9 cm
                float err = want - feet;
                if (Mathf.Abs(err) > 0.005f)
                {
                    float step = Mathf.Abs(err) > 0.4f ? err : err * Mathf.Clamp01(Time.deltaTime * 12f);
                    ground += step / Mathf.Max(0.01f, transform.parent.lossyScale.y);
                    var lp = transform.localPosition; lp.y = ground; transform.localPosition = lp;
                }
            }
            if (!src[Hit] && spine && hitT < 0.35f)
            {
                float k = Mathf.Sin(hitT / 0.35f * Mathf.PI);
                spine.localRotation = Quaternion.Euler(-22f * k, 0f, 6f * k) * spine.localRotation;
            }
        }
    }

    /// <summary>
    /// Yaya kavgasi: oyuncu yumruk/sopa ile vurunca yaya ya karsilik verir (kavga durusu, yumruk atar) ya da kacar.
    /// Cani biterse yere yigilir, bir sure sonra kalkip yoluna devam eder. Bu bilgisayarda yerel calisir
    /// (yayalar zaten her bilgisayarda yerel yurur); karsilik yumrugu oyuncuya sunucu uzerinden hasar verir.
    /// </summary>
    public partial class NPCWalker
    {
        public static readonly List<NPCWalker> All = new List<NPCWalker>();
        enum Mood { Calm, Fight, Flee, Down, Return }
        const int MaxHp = 60;

        PersonModel model;
        Mood mood = Mood.Calm;
        int hp = MaxHp, hits;
        Transform foe;
        float lastHit, nextPunch, punchLand = -1f, moodUntil;
        Vector3 fleeDir, lastPos;
        float moveSpeed;
        float groundY = float.NaN, groundAt;   // altindaki zeminin yuksekligi (isinla olculur)

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        void SetupModel()
        {
            if (!PersonModel.Available) return;
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);   // eski kutu govde
            legL = legR = armL = armR = null;
            model = PersonModel.Create(transform, seed);
        }

        /// <summary>Yerel oyuncu yakin dovus yapti: onundeki en yakin yayaya vurur. Vurduysa true.</summary>
        public static bool PlayerSwing(Transform player, Vector3 fwd, int dmg, float range)
        {
            Vector3 me = player.position;
            fwd.y = 0; if (fwd.sqrMagnitude < 1e-4f) fwd = player.forward; fwd.Normalize();
            NPCWalker best = null; float bd = float.MaxValue;
            foreach (var n in All)
            {
                if (!n || !n.isActiveAndEnabled || n.mood == Mood.Down) continue;
                Vector3 to = n.transform.position - me;
                if (Mathf.Abs(to.y) > 1.6f) continue;
                to.y = 0;
                float d = to.magnitude;
                if (d > range + 0.3f || (d > 0.4f && Vector3.Angle(fwd, to) > 55f)) continue;
                if (d < bd) { bd = d; best = n; }
            }
            if (!best) return false;
            best.TakeHit(dmg, player);
            return true;
        }

        /// <summary>Yakinda araba patladi: yere yigilir (bir sure sonra kalkar).</summary>
        public void Blast(Vector3 from)
        {
            if (mood == Mood.Down) return;
            hp = 0; mood = Mood.Down; moodUntil = Time.time + 25f;
            Vector3 away = transform.position - from; away.y = 0;
            if (away.sqrMagnitude > 1e-4f) transform.position += away.normalized * 1.2f;
            if (model) model.SetDown(true);
        }

        bool runOver;          // araba carpti: olu; uzun sure yerde kalir, kimse bakmazken yerine yenisi gelir
        Vector3 throwVel; float throwY; int hitCheck;

        /// <summary>Hareket eden bir arac (trafik, otobus, kamyon ya da oyuncunun arabasi) govdesiyle degiyorsa: savrulur ve olur.</summary>
        bool HitByVehicle(Vector3 p)
        {
            if (runOver || (hitCheck++ + seed) % 2 != 0) return false;
            if (!float.IsNaN(groundY)) p.y = groundY;
            foreach (var v in RoadVehicle.All)
            {
                if (!v || v.Speed < 2.5f) continue;
                Vector3 rel = v.transform.position - p;
                float reach = v.halfLen + 2f;
                if (rel.x * rel.x + rel.z * rel.z > reach * reach || !v.Hits(p + Vector3.up * 0.9f, 0.3f)) continue;
                Vector3 side = Vector3.ProjectOnPlane(-rel, Vector3.up).normalized;
                Vector3 fwd = v.longX ? v.transform.right * (Vector3.Dot(v.transform.right, -rel) >= 0f ? 1f : -1f) : v.transform.forward * (Vector3.Dot(v.transform.forward, -rel) >= -1f ? 1f : -1f);
                fwd.y = 0f;
                throwVel = (fwd.normalized * 0.8f + side * 0.35f) * Mathf.Min(v.Speed, 16f) * 0.75f + Vector3.up * Mathf.Min(2f + v.Speed * 0.22f, 5f);
                throwY = 0f; runOver = true; hp = 0;
                mood = Mood.Down; moodUntil = Time.time + 45f;
                if (model) model.SetDown(true);
                Sfx.At(SfxBank.BatHit, transform.position + Vector3.up, 1f, 0.7f, 40f);
                Sfx.At(SfxBank.Hurt, transform.position + Vector3.up, 0.9f, Random.Range(0.8f, 1.1f), 30f);
                return true;
            }
            return false;
        }

        /// <summary>Carpma sonrasi savrulma: once havada, sonra yerde suruklenip durur; duvarda kesilir.</summary>
        void Thrown(float dt)
        {
            if (throwVel == Vector3.zero) return;
            Vector3 flat = new Vector3(throwVel.x, 0, throwVel.z), p = transform.position; float step = flat.magnitude * dt;
            if (step > 1e-4f && Physics.Raycast(p + Vector3.up * 0.6f, flat, out var hit, step + 0.4f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<RoadVehicle>() && !hit.collider.GetComponentInParent<NPCWalker>()) { throwVel.x = throwVel.z = 0f; flat = Vector3.zero; }
            throwVel.y -= 12f * dt; throwY += throwVel.y * dt;
            if (throwY <= 0f) { throwY = 0f; throwVel.y = 0f; flat = Vector3.MoveTowards(flat, Vector3.zero, 11f * dt); throwVel = flat; }
            transform.position = p + flat * dt;
        }

        void TakeHit(int dmg, Transform from)
        {
            hp -= dmg; hits++;
            lastHit = Time.time;
            Sfx.At(SfxBank.Punch, transform.position + Vector3.up * 1.5f, 0.9f, Random.Range(0.9f, 1.1f), 25f);
            Vector3 away = transform.position - from.position; away.y = 0;
            if (away.sqrMagnitude > 1e-4f) transform.position += away.normalized * 0.25f;   // darbeyle geri itilir
            if (model) model.DoHit();
            punchLand = -1f;
            foe = from;
            if (hp <= 0)
            {
                mood = Mood.Down; moodUntil = Time.time + 25f;
                if (model) model.SetDown(true);
                Sfx.At(SfxBank.Hurt, transform.position + Vector3.up, 0.8f, 0.8f, 25f);
                return;
            }
            var rr = new System.Random(seed * 13 + hits);
            if (mood == Mood.Calm || mood == Mood.Return)
            {
                mood = rr.NextDouble() < 0.45 ? Mood.Fight : Mood.Flee;   // bazen karsilik verir, bazen kacar
                nextPunch = Time.time + 0.6f;
            }
            else if (mood == Mood.Flee && rr.NextDouble() < 0.3) { mood = Mood.Fight; nextPunch = Time.time + 0.4f; }   // kistirildi
            if (mood == Mood.Flee) { moodUntil = Time.time + Random.Range(6f, 9f); fleeDir = away.sqrMagnitude > 1e-4f ? away.normalized : -transform.forward; }
        }

        /// <summary>Kavga/kacma/yerde: normal yurumenin yerine gecer. true donerse Update yuruyusu yapmaz.</summary>
        bool Brain(Vector3 calmPos, float dt)
        {
            if (mood == Mood.Calm) return false;
            float now = Time.time;
            Vector3 p = transform.position;
            if (HitByVehicle(p)) return true;
            switch (mood)
            {
                case Mood.Down when runOver:
                {
                    Thrown(dt);
                    var cam = Camera.main;   // kimse gormezken yenisi gelsin
                    if (now >= moodUntil && (!cam || ((cam.transform.position - p).sqrMagnitude > 900f && (cam.transform.position - calmPos).sqrMagnitude > 900f)))
                    {
                        runOver = false; hp = MaxHp; hits = 0; mood = Mood.Calm; foe = null; throwY = 0f; groundY = float.NaN;
                        if (model) model.SetDown(false);
                        transform.position = lastPos = calmPos;
                        return false;
                    }
                    break;
                }
                case Mood.Down:
                    if (now >= moodUntil) { hp = MaxHp; hits = 0; mood = Mood.Return; if (model) model.SetDown(false); }
                    break;
                case Mood.Fight:
                {
                    var np = foe ? foe.GetComponentInParent<NetPlayer>() : null;
                    if (!foe || (np && np.IsDead) || now - lastHit > 14f || (foe.position - p).sqrMagnitude > 18f * 18f) { mood = Mood.Return; break; }
                    Vector3 to = foe.position - p; to.y = 0;
                    float d = to.magnitude;
                    if (d > 1e-3f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to / d), dt * 8f);
                    if (d > 1.15f && punchLand < 0f) Step(to / d, d > 3f ? 4.2f : 1.6f, dt);
                    if (d < 1.6f && now >= nextPunch && punchLand < 0f)
                    {
                        if (model) model.DoPunch(); else if (armR) armR.localRotation = Quaternion.Euler(-80f, 0, 0);
                        punchLand = now + 0.38f;
                        nextPunch = now + Random.Range(1.1f, 2.0f);
                    }
                    if (punchLand > 0f && now >= punchLand)
                    {
                        punchLand = -1f;
                        if (d < 1.8f && np && np == NetPlayer.Local && !np.IsDead)
                        {
                            Sfx.At(SfxBank.Punch, foe.position + Vector3.up * 1.5f, 1f, Random.Range(0.85f, 1f), 20f);
                            np.NpcHit(Random.Range(5, 10));
                        }
                    }
                    break;
                }
                case Mood.Flee:
                {
                    if (now >= moodUntil) { mood = Mood.Return; break; }
                    if (foe) { Vector3 a = p - foe.position; a.y = 0; if (a.sqrMagnitude > 1e-3f) fleeDir = Vector3.Slerp(fleeDir, a.normalized, dt * 2f).normalized; }
                    // onu duvar/bina ise yana don
                    if (Physics.Raycast(p + Vector3.up * 0.9f, fleeDir, 1.6f, ~0, QueryTriggerInteraction.Ignore))
                        fleeDir = Quaternion.Euler(0, (seed & 1) == 0 ? 70f : -70f, 0) * fleeDir;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fleeDir), dt * 8f);
                    Step(fleeDir, 5f, dt);
                    break;
                }
                case Mood.Return:
                {
                    Vector3 to = calmPos - p; to.y = 0;
                    float d = to.magnitude;
                    if (d < 0.4f) { mood = Mood.Calm; foe = null; return false; }
                    if (d > 40f) { transform.position = calmPos; mood = Mood.Calm; foe = null; return false; }   // cok uzakta: yerine gec
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to / d), dt * 6f);
                    Step(to / d, 2.4f, dt);
                    break;
                }
            }
            return true;
        }

        void Step(Vector3 dir, float v, float dt)
        {
            var p = transform.position + dir * v * dt;
            p.y = y;
            transform.position = p;
        }

        /// <summary>Animasyon: modelde klip karisimi, kutu govdede bacak sallama.</summary>
        /// <summary>Yayayi altindaki zemine oturt (kaldirim, merdiven, rampa): yol yuksekligi sabit degil.</summary>
        void Ground(float dt)
        {
            Vector3 p = transform.position;
            if (Time.time >= groundAt)
            {
                groundAt = Time.time + 0.25f + (seed % 7) * 0.01f;
                float best = float.NaN;
                foreach (var h in Physics.RaycastAll(new Vector3(p.x, y + 2.5f, p.z), Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform.IsChildOf(transform) || h.collider.GetComponentInParent<RoadVehicle>() || h.collider.GetComponentInParent<NetPlayer>()) continue;
                    if (float.IsNaN(best) || h.point.y > best) best = h.point.y;
                }
                if (!float.IsNaN(best) && best < y + 2f && best > y - 1.5f) groundY = best;
            }
            if (float.IsNaN(groundY)) return;
            p.y = Mathf.Abs(p.y - groundY) > 0.6f ? groundY : Mathf.Lerp(p.y, groundY, 1f - Mathf.Exp(-12f * dt));
            if (runOver) p.y = groundY + throwY;
            transform.position = p;
        }

        void Animate(float dt)
        {
            if (model) Ground(dt);
            Vector3 dp = transform.position - lastPos; dp.y = 0;
            lastPos = transform.position;
            if (dt > 1e-4f) moveSpeed = Mathf.Lerp(moveSpeed, dp.magnitude / dt, Mathf.Clamp01(dt * 10f));
            if (model) { model.Tick(moveSpeed, mood == Mood.Fight, dt); return; }
            if (mood == Mood.Down) { transform.rotation = Quaternion.Euler(-85f, transform.eulerAngles.y, 0); return; }
            Swing(moveSpeed > 0.2f ? Mathf.Sin(Time.time * (4f + moveSpeed * 1.5f)) * Mathf.Min(40f, 20f + moveSpeed * 5f) : 0f);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MarmaraForum
{
    /// <summary>
    /// Gercek 3D zombi modeli (Mixamo, Resources/ZombieModels) + animasyonlar (Resources/ZombieAnim).
    /// Animator Controller dosyasi gerekmez: klipler Playables ile karistirilir (bekleme/yurume/kosu/saldiri/olum).
    /// Model yoksa Zombie eski ilkel govdeyi kullanir.
    /// </summary>
    public class ZombieModel : MonoBehaviour
    {
        // ---- paylasilan kaynaklar
        static GameObject[] models;
        static AnimationClip idle, walk, run, attack, scream;
        static AnimationClip[] walks;   // farkli yuruyusler (walk, walk2...): her zombi birini secer
        static AnimationClip[] deaths;
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; models = null; }

        static AnimationClip Clip(string n)
        {
            foreach (var c in Resources.LoadAll<AnimationClip>("ZombieAnim/" + n))
                if (!c.name.StartsWith("__preview__")) return c;
            return null;
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            models = Resources.LoadAll<GameObject>("ZombieModels");
            idle = Clip("idle"); walk = Clip("walk"); run = Clip("run"); attack = Clip("attack"); scream = Clip("scream");
            var wl = new List<AnimationClip>();
            foreach (var n in new[] { "walk", "walk2", "walk3", "walk4" }) { var c = Clip(n); if (c) wl.Add(c); }
            walks = wl.ToArray();
            var d = new List<AnimationClip>();
            foreach (var n in new[] { "death", "dying" }) { var c = Clip(n); if (c) d.Add(c); }
            deaths = d.ToArray();
            if (models.Length == 0 || !walk || !idle) models = new GameObject[0];
        }

        /// <summary>Gercek zombi modeli ve animasyonlari projede var mi?</summary>
        public static bool Available { get { Load(); return models.Length > 0; } }

        // ---- bu zombi
        Animator anim;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] clips;
        float[] w;
        int deathIdx;
        float attackT = 10f, deadT = -1f;
        public Transform Head { get; private set; }
        public Animator Anim => anim;

        const int Idle = 0, Walk = 1, Run = 2, Attack = 3, Death = 4;

        /// <summary>Zombinin altina bir model kurar. seed: her bilgisayarda ayni model/renk icin (look degeri).</summary>
        public static ZombieModel Create(Transform parent, int seed, float scale)
        {
            Load();
            var r = new System.Random(seed);
            var prefab = models[r.Next(models.Length)];
            var go = Instantiate(prefab, parent, false);
            go.name = "ZombieModel";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale *= scale;
            var zm = go.AddComponent<ZombieModel>();
            zm.Setup(r);
            return zm;
        }

        void Setup(System.Random r)
        {
            anim = GetComponent<Animator>();
            if (!anim) anim = gameObject.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;   // ekranda degilse kemikleri guncelleme
            Head = anim.avatar && anim.avatar.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = false;
                // her zombiye hafif farkli ten/kir tonu (ayni model bile farkli gorunsun)
                var mats = smr.materials;
                float k = 0.8f + 0.25f * (float)r.NextDouble();
                var tint = new Color(k, k * (0.95f + 0.08f * (float)r.NextDouble()), k * (0.9f + 0.1f * (float)r.NextDouble()));
                foreach (var m in mats) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
                smr.materials = mats;
            }

            deathIdx = deaths.Length > 0 ? r.Next(deaths.Length) : -1;
            graph = PlayableGraph.Create("Zombie");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var myWalk = walks.Length > 0 ? walks[r.Next(walks.Length)] : walk;
            var src = new[] { idle, myWalk, run ? run : walk, attack ? attack : idle, deathIdx >= 0 ? deaths[deathIdx] : idle };
            mixer = AnimationMixerPlayable.Create(graph, src.Length);
            clips = new AnimationClipPlayable[src.Length];
            w = new float[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                clips[i] = AnimationClipPlayable.Create(graph, src[i]);
                clips[i].SetTime(r.NextDouble() * src[i].length);   // herkes ayni anda ayni adimi atmasin
                graph.Connect(clips[i], 0, mixer, i);
            }
            w[Idle] = 1f; mixer.SetInputWeight(Idle, 1f);
            var output = AnimationPlayableOutput.Create(graph, "Zombie", anim);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var m in smr.materials) Destroy(m);
        }

        /// <summary>Her kare: hiz (m/s), saldiri basladi mi, oldu mu.</summary>
        public void Tick(float speed, bool attacking, bool dead, float dt)
        {
            if (!graph.IsValid()) return;
            int target;
            if (dead)
            {
                if (deadT < 0f) { deadT = 0f; clips[Death].SetTime(0); clips[Death].SetSpeed(1); }
                deadT += dt;
                var dc = clips[Death].GetAnimationClip();
                if (dc && clips[Death].GetTime() >= dc.length - 0.02f) { clips[Death].SetTime(dc.length - 0.02f); clips[Death].SetSpeed(0); }   // son pozda kal
                target = Death;
            }
            else
            {
                float alen = attack ? attack.length : 1f;
                if (attacking && attackT > alen * 0.9f) { attackT = 0f; clips[Attack].SetTime(0); }
                attackT += dt;
                if (attackT < alen * 0.9f) target = Attack;
                else target = speed > 2.6f ? Run : speed > 0.25f ? Walk : Idle;
                // yurume/kosu klibi hiza gore hizlanir (ayak kaymasin)
                clips[Walk].SetSpeed(Mathf.Clamp(speed / 1.3f, 0.6f, 1.8f));
                clips[Run].SetSpeed(Mathf.Clamp(speed / 4f, 0.7f, 1.4f));
            }
            float fade = dt / (dead ? 0.15f : 0.25f);
            for (int i = 0; i < w.Length; i++)
            {
                w[i] = Mathf.MoveTowards(w[i], i == target ? 1f : 0f, fade);
                mixer.SetInputWeight(i, w[i]);
            }
        }
    }
}

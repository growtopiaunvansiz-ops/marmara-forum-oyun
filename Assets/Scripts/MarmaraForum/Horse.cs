using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Hipodromdaki atlar ("Horse" by kenchoo, Sketchfab, CC BY-NC-SA 4.0; Resources/Horses/horse.glb, yurume animasyonlu).
    /// Yanina gidip E ile binilir (PlayerController.Ride.cs). At hizlandikca yurume animasyonu hizlanir (dortnala gorunumu).
    /// Baska bir oyuncu bindiyse (NetPlayer.RidingHorse) at o oyuncunun altinda onu izler. Atlar dunya kurulurken ayni sirayla
    /// olusur, numaralari her bilgisayarda aynidir.
    /// </summary>
    public class Horse : MonoBehaviour
    {
        public static readonly List<Horse> All = new List<Horse>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); coats.Clear(); }
        static GameObject model;

        /// <summary>Eyerin (oyuncunun ayak noktasinin) atin ayak noktasina gore yuksekligi ve geriligi.</summary>
        public const float SeatUp = 0.55f, SeatBack = 0.05f;
        public int Index => All.IndexOf(this);
        /// <summary>Bu bilgisayardaki oyuncu suruyor.</summary>
        [System.NonSerialized] public bool RiddenLocally;
        /// <summary>Hiz (m/s): animasyon hizi bundan.</summary>
        [System.NonSerialized] public float Speed;

        // atlarin cinsi: don (renk), ad, hiz ve dayaniklilik carpani. Numara (Index) her bilgisayarda ayni -> ayni at ayni renkte.
        // Yaris icin secilebilir liste: Horse.All + Name/Coat/SpeedMul/Endurance.
        public struct Breed { public string name, coat, coatName; public float speed, endurance; }
        public static readonly Breed[] Breeds =
        {
            new Breed { name = "Pamuk", coat = "beyaz", coatName = "beyaz", speed = 1f, endurance = 1.1f },
            new Breed { name = "Karayel", coat = "siyah", coatName = "siyah", speed = 1.1f, endurance = 0.85f },
            new Breed { name = "Rüzgâr", coat = null, coatName = "doru", speed = 1.03f, endurance = 1f },
            new Breed { name = "Bulut", coat = "kir", coatName = "kır", speed = 0.95f, endurance = 1.3f },
            new Breed { name = "Güneş", coat = "altin", coatName = "altın", speed = 1.06f, endurance = 0.95f },
            new Breed { name = "Şimşek", coat = "yagiz", coatName = "kestane", speed = 1.08f, endurance = 0.9f },
            new Breed { name = "Yıldız", coat = "siyah", coatName = "siyah", speed = 0.98f, endurance = 1.2f },
        };
        Breed? breed;
        public Breed Info => breed ?? (breed = Breeds[Mathf.Max(0, Index) % Breeds.Length]).Value;

        /// <summary>Guc (0..1): dortnalda biter, yavasken dolar. Tukenince %30'a gelene kadar dortnala kalkamaz.</summary>
        [System.NonSerialized] public float Stamina = 1f;
        public bool Exhausted { get; private set; }
        public void TickStamina(bool galloping, float dt)
        {
            if (galloping) Stamina -= dt / (12f * Info.endurance);
            else Stamina += dt / (Speed < 1f ? 14f : 24f);
            Stamina = Mathf.Clamp01(Stamina);
            if (Stamina <= 0f) Exhausted = true; else if (Stamina >= 0.3f) Exhausted = false;
        }

        static readonly Dictionary<(Material, string), Material> coats = new Dictionary<(Material, string), Material>();
        void ApplyCoat()
        {
            var tex = Info.coat == null ? null : Resources.Load<Texture2D>("Horses/coat_" + Info.coat);
            if (!tex) return;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!ms[i]) continue;
                    if (!coats.TryGetValue((ms[i], Info.coat), out var m) || !m)
                    {
                        coats[(ms[i], Info.coat)] = m = new Material(ms[i]);
                        foreach (var p in new[] { "baseColorTexture", "_BaseMap", "_MainTex" }) if (m.HasProperty(p)) { m.SetTexture(p, tex); break; }
                    }
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
        }

        Animation anim;
        AnimationState walk;
        Vector3 lastPos, home, wanderTo;
        float wanderWait, wanderSpeed;
        bool wandering;

        /// <summary>Kendi kendine gezindigi yerin merkezi (binilip inilince oraya tasinir).</summary>
        public void SetHome(Vector3 p) { home = p; wandering = false; wanderWait = Random.Range(2f, 5f); }

        /// <summary>Bir at olusturur (model yoksa null).</summary>
        public static Horse Spawn(Transform parent, Vector3 pos, float yaw)
        {
            if (!model) model = Resources.Load<GameObject>("Horses/horse");
            if (!model) return null;
            var go = new GameObject("Horse");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var m = Instantiate(model, go.transform, false);
            m.name = "HorseModel";
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            m.transform.localScale = Vector3.one * 1.1f;
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 1.1f, 0.35f); box.size = new Vector3(0.7f, 1.4f, 2.4f);
            return go.AddComponent<Horse>();
        }

        void Awake() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        void Start()
        {
            ApplyCoat();
            anim = GetComponentInChildren<Animation>();
            if (anim)
            {
                foreach (AnimationState s in anim) { walk = s; break; }
                if (walk != null)
                {
                    walk.wrapMode = WrapMode.Loop;
                    walk.normalizedTime = Mathf.Repeat(transform.position.x * 0.137f, 1f);   // hepsi ayni anda adim atmasin
                    anim.Play(walk.name);
                    walk.speed = 0f;
                }
            }
            lastPos = transform.position;
            SetHome(transform.position);
        }

        /// <summary>Kimse binmiyorken: biraz durur (otlar), sonra evinin cevresinde rastgele bir yere yavasca yurur.</summary>
        void Wander(float dt)
        {
            if (!wandering)
            {
                wanderWait -= dt;
                if (wanderWait > 0f) return;
                var r = Random.insideUnitCircle * 11f;
                wanderTo = home + new Vector3(r.x, 0, r.y);
                wanderSpeed = Random.value < 0.2f ? 3.2f : 1.4f;   // ara sira tiris
                wandering = true;
                return;
            }
            var p = transform.position;
            var to = wanderTo - p; to.y = 0f;
            if (to.magnitude < 0.8f) { wandering = false; wanderWait = Random.Range(3f, 9f); return; }
            var want = Quaternion.LookRotation(to);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 70f * dt);
            if (Quaternion.Angle(transform.rotation, want) > 50f) return;   // once don
            var fwd = transform.forward;
            if (Physics.SphereCast(p + Vector3.up * 1.1f + fwd * 0.9f, 0.4f, fwd, out var hit, 1.2f, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform) && hit.normal.y < 0.6f)
            { wandering = false; wanderWait = Random.Range(1f, 3f); return; }   // onu kapali: baska yere
            p += fwd * wanderSpeed * dt;
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var g, 3f, ~0, QueryTriggerInteraction.Ignore) && !g.collider.transform.IsChildOf(transform)) p.y = g.point.y;
            transform.position = p;
        }

        /// <summary>Baska bir oyuncu bu ata binmis mi?</summary>
        public NetPlayer RemoteRider
        {
            get
            {
                int i = Index;
                foreach (var p in NetPlayer.All)
                    if (p && p.IsSpawned && !p.IsOwner && p.RidingHorse == i) return p;
                return null;
            }
        }

        public bool Taken => RiddenLocally || RemoteRider;

        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (!RiddenLocally)
            {
                TickStamina(false, dt);
                var r = RemoteRider;
                if (r)
                {
                    // binicinin altinda dur: oyuncunun konumu eyerde
                    var rt = r.transform;
                    var rot = Quaternion.Euler(0, rt.eulerAngles.y, 0);
                    var want = rt.position - Vector3.up * SeatUp + rot * Vector3.forward * SeatBack;
                    transform.SetPositionAndRotation(Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-15f * dt)),
                                                     Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-12f * dt)));
                    home = transform.position;
                }
                else Wander(dt);
                var v = (transform.position - lastPos) / dt;
                Speed = Mathf.Lerp(Speed, new Vector2(v.x, v.z).magnitude, 1f - Mathf.Exp(-6f * dt));
            }
            lastPos = transform.position;
            // yurume animasyonu ~1.6 m/s'lik adim: hizla orantili oynat (dortnalda hizli)
            if (walk != null) walk.speed = Speed < 0.15f ? 0f : Mathf.Clamp(Speed / 1.6f, 0.4f, 4.5f);
        }
    }
}

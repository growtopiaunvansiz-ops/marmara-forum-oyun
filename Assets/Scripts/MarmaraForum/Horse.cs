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
        static void ResetStatics() => All.Clear();
        static GameObject model;

        /// <summary>Eyerin (oyuncunun ayak noktasinin) atin ayak noktasina gore yuksekligi ve geriligi.</summary>
        public const float SeatUp = 0.55f, SeatBack = 0.05f;
        public int Index => All.IndexOf(this);
        /// <summary>Bu bilgisayardaki oyuncu suruyor.</summary>
        [System.NonSerialized] public bool RiddenLocally;
        /// <summary>Hiz (m/s): animasyon hizi bundan.</summary>
        [System.NonSerialized] public float Speed;

        Animation anim;
        AnimationState walk;
        Vector3 lastPos;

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
                var r = RemoteRider;
                if (r)
                {
                    // binicinin altinda dur: oyuncunun konumu eyerde
                    var rt = r.transform;
                    var rot = Quaternion.Euler(0, rt.eulerAngles.y, 0);
                    var want = rt.position - Vector3.up * SeatUp + rot * Vector3.forward * SeatBack;
                    transform.SetPositionAndRotation(Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-15f * dt)),
                                                     Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-12f * dt)));
                }
                var v = (transform.position - lastPos) / dt;
                Speed = Mathf.Lerp(Speed, new Vector2(v.x, v.z).magnitude, 1f - Mathf.Exp(-6f * dt));
            }
            lastPos = transform.position;
            // yurume animasyonu ~1.6 m/s'lik adim: hizla orantili oynat (dortnalda hizli)
            if (walk != null) walk.speed = Speed < 0.15f ? 0f : Mathf.Clamp(Speed / 1.6f, 0.4f, 4.5f);
        }
    }
}

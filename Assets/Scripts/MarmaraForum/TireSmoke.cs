using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Lastik dumani: el freni / sert frende arka tekerleklerden cikan gri bulutlar. Hazir havuzdan (48 bulut)
    /// kullanilir; her bulut buyur, yukselir ve saydamlasarak kaybolur. Parcacik sistemi yerine saydam
    /// kure kullanilir (oyunun saydam malzeme sablonu derlemede de calisir).
    /// </summary>
    public class TireSmoke : MonoBehaviour
    {
        const int Pool = 48;
        const float Life = 1.7f;
        static TireSmoke inst;
        Transform[] puffs;
        Material[] mats;
        float[] age;
        Vector3[] vel;
        float[] size;
        int next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => inst = null;

        static TireSmoke Get()
        {
            if (inst) return inst;
            inst = new GameObject("TireSmoke").AddComponent<TireSmoke>();
            inst.Build();
            return inst;
        }

        void Build()
        {
            puffs = new Transform[Pool]; mats = new Material[Pool]; age = new float[Pool]; vel = new Vector3[Pool]; size = new float[Pool];
            var baseMat = B.Glass(new Color(0.82f, 0.82f, 0.84f), 0.5f, 0f);
            for (int i = 0; i < Pool; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.name = "Puff";
                go.transform.SetParent(transform, false);
                var r = go.GetComponent<MeshRenderer>();
                mats[i] = new Material(baseMat);
                r.sharedMaterial = mats[i];
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                puffs[i] = go.transform;
                age[i] = Life;
            }
        }

        /// <summary>Bir duman bulutu cikar. carVel: arabanin hizi (bulut biraz onunla suruklenir).</summary>
        public static void Emit(Vector3 pos, Vector3 carVel)
        {
            var s = Get();
            int i = s.next; s.next = (s.next + 1) % Pool;
            s.age[i] = 0f;
            s.size[i] = Random.Range(0.35f, 0.55f);
            s.vel[i] = carVel * 0.25f + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.4f, 0.9f), Random.Range(-0.6f, 0.6f));
            s.puffs[i].position = pos + Random.insideUnitSphere * 0.15f;
            s.puffs[i].gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < Pool; i++)
            {
                if (age[i] >= Life) continue;
                age[i] += dt;
                float t = age[i] / Life;
                if (t >= 1f) { puffs[i].gameObject.SetActive(false); continue; }
                vel[i] *= 1f - 1.5f * dt;                 // hava direnci
                puffs[i].position += (vel[i] + Vector3.up * 0.5f) * dt;
                puffs[i].localScale = Vector3.one * Mathf.Lerp(size[i], size[i] * 4.5f, Mathf.Sqrt(t));
                var c = mats[i].GetColor("_BaseColor");
                c.a = 0.55f * (1f - t) * Mathf.Clamp01(t * 8f);   // hizla belirir, yavasca kaybolur
                mats[i].SetColor("_BaseColor", c);
            }
        }
    }
}

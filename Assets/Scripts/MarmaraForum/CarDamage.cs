using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Araba carpinca parcalar dokulur: carpilan taraftan kaput/bagaj kapagi parcasi, tampon, far ve cam kiriklari
    /// fizikle savrulur, yere duser, bir sure sonra kaybolur. Cok hasar alan arabanin kaputundan duman cikar.
    /// Surucu carpmayi aga bildirir (NetPlayer.CrashRpc), herkes ayni parcalari gorur.
    /// </summary>
    public static class CarDamage
    {
        const int MaxPieces = 70;
        static readonly Queue<GameObject> pieces = new Queue<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => pieces.Clear();

        /// <summary>Carpma: local = arabanin yerel ekseninde carpma noktasi (on +z), severity 0..1 (hiza gore).</summary>
        public static void Crash(AvenueCar car, Vector3 local, float severity, Vector3 carVel)
        {
            if (!car) return;
            var ct = car.transform;
            severity = Mathf.Clamp01(severity);
            car.Damage += severity;
            bool front = local.z > 0f;
            Vector3 hit = ct.TransformPoint(local);
            Vector3 outward = (ct.forward * (front ? 1f : -1f)).normalized;

            var paint = PaintOf(car);
            var black = B.Lit(new Color(0.05f, 0.05f, 0.06f), 0.3f);
            var glass = B.Glass(new Color(0.75f, 0.85f, 0.9f), 0.55f);
            var light = B.Lit(front ? new Color(0.95f, 0.95f, 0.9f) : new Color(0.8f, 0.05f, 0.05f), 0.9f);

            // buyuk carpma: kaput (onde) ya da bagaj kapagi (arkada) bir kere kopar
            if (severity > 0.55f && !(front ? car.HoodGone : car.TrunkGone))
            {
                if (front) car.HoodGone = true; else car.TrunkGone = true;
                Piece(ct.TransformPoint(new Vector3(0, 0.95f, front ? 1.35f : -1.75f)), ct.rotation * Quaternion.Euler(front ? -12f : 20f, 0, 0),
                      new Vector3(1.3f, 0.04f, 0.9f), paint, carVel * 0.6f + outward * 3f + Vector3.up * 5f, 0.9f);
            }
            // tampon parcasi
            if (severity > 0.3f)
                Piece(hit + Vector3.up * 0.1f, ct.rotation, new Vector3(Random.Range(0.5f, 0.9f), 0.14f, 0.12f), Random.value < 0.5f ? black : paint,
                      carVel * 0.4f + outward * 2.5f + Random.insideUnitSphere * 1.5f + Vector3.up * 2.5f, 0.6f);
            // far / stop kiriklari ve cam parcalari
            int shards = Mathf.RoundToInt(3 + severity * 9);
            for (int i = 0; i < shards; i++)
            {
                var m = i % 3 == 0 ? light : i % 3 == 1 ? glass : (Random.value < 0.5f ? paint : black);
                float s = Random.Range(0.05f, 0.16f);
                Piece(hit + Random.insideUnitSphere * 0.4f + Vector3.up * 0.3f, Random.rotation, new Vector3(s, s * 0.3f, s * Random.Range(0.6f, 1.4f)), m,
                      carVel * 0.5f + outward * Random.Range(1f, 4f) + Random.insideUnitSphere * 2.5f + Vector3.up * Random.Range(1.5f, 4f), 0.05f);
            }
            Sfx.At(SfxBank.MetalHit, hit, Mathf.Lerp(0.5f, 1f, severity), Random.Range(0.6f, 0.8f), 60f);
            Sfx.At(SfxBank.WoodHit, hit, 0.5f * severity, 1.6f, 40f);   // cam kirilmasi gibi cizirti
            for (int i = 0; i < 4 + severity * 6; i++) TireSmoke.Emit(hit + Random.insideUnitSphere * 0.3f, carVel * 0.2f);   // toz
        }

        /// <summary>Arabanin boya malzemesi (basit modelin govdesi: gercek modelle ayni renk).</summary>
        static Material PaintOf(AvenueCar car)
        {
            var body = car.transform.Find("Body");
            var r = body ? body.GetComponent<Renderer>() : null;
            return r && r.sharedMaterial ? r.sharedMaterial : B.Lit(new Color(0.92f, 0.93f, 0.94f), 0.8f, 0.3f);
        }

        static void Piece(Vector3 pos, Quaternion rot, Vector3 size, Material m, Vector3 vel, float mass)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "CarDebris";
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = size.x > 0.4f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearVelocity = vel;
            rb.angularVelocity = Random.insideUnitSphere * 12f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            go.AddComponent<CarDebris>();
            pieces.Enqueue(go);
            while (pieces.Count > MaxPieces) { var old = pieces.Dequeue(); if (old) Object.Destroy(old); }
        }
    }

    /// <summary>Dokulmus araba parcasi: oyuncuya ve arabaya engel olmaz (CarDebris katmani yok sayilir), 30 sn sonra kaybolur.</summary>
    public class CarDebris : MonoBehaviour
    {
        float t;
        void Start()
        {
            // oyuncunun karakteri ve arabalar parcalara takilmasin: parca sadece zemine ve binalara carpar
            var pc = PlayerController.Instance;
            var col = GetComponent<Collider>();
            if (pc && col && pc.TryGetComponent<CharacterController>(out var cc)) Physics.IgnoreCollision(col, cc);
        }
        void Update()
        {
            t += Time.deltaTime;
            if (t > 30f)
            {
                transform.localScale = Vector3.MoveTowards(transform.localScale, Vector3.zero, Time.deltaTime * 0.5f);
                if (transform.localScale.x <= 0.001f) Destroy(gameObject);
            }
        }
    }
}

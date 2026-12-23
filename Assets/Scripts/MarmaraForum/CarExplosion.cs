using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Cok hasar alan araba patlar: ates topu ve parlama, parcalar savrulur, govde kararir (yanik), bir sure yanar ve
    /// tutup duman cikarir. Yakindaki oyuncu yanar (uzakliga gore hasar), icindeki oyuncu disari firlar.
    /// Hasar her bilgisayarda ayni carpma mesajlariyla birikir (NetPlayer.CrashRpc), patlama da herkeste olur.
    /// Trafikteki araba 35 sn sonra "cekilir": yolun obur ucunda yenilenmis olarak trafige doner.
    /// </summary>
    public static class CarExplosion
    {
        /// <summary>Bu kadar toplam hasarda patlar (sert bir kafa kafaya carpma ~1, sopa darbesi ~0.15-0.35).</summary>
        public const float Threshold = 7.5f;
        /// <summary>Hasar dolunca motor once bu kadar saniye yanar, sonra araba patlar (icindeki inip kacabilsin).</summary>
        public const float FuseTime = 6f;
        /// <summary>Bu hasardan sonra kaputtan duman cikar.</summary>
        public const float SmokeAt = 3.5f;
        static Material burnt;

        /// <summary>Hasar doldu: motor alev alir, FuseTime sonra patlar.</summary>
        public static void Ignite(AvenueCar car)
        {
            if (!car || car.Exploded || car.GetComponent<CarFuse>()) return;
            car.gameObject.AddComponent<CarFuse>();
            var pc = PlayerController.Instance;
            if (pc && pc.DrivenCar == car && NetPlayer.Local) NetPlayer.Local.Notify("Motor yanıyor! Dur ve arabadan çık (E)");
        }

        public static void Blow(AvenueCar car)
        {
            if (!car || car.Exploded) return;
            car.Exploded = true;
            var ct = car.transform;
            Vector3 c = ct.position + Vector3.up * 0.8f;
            bool traffic = !car.Stolen;
            car.Stolen = true;                       // ortak trafikten cikar, oldugu yerde kalir
            car.Park(ct.position, ct.eulerAngles.y);
            car.ShowDriver(false);

            // yanik govde
            if (!burnt) burnt = B.Lit(new Color(0.06f, 0.055f, 0.05f), 0.08f);
            var wreck = car.gameObject.AddComponent<CarWreck>();
            wreck.Burn(burnt, traffic);

            // savrulan parcalar
            CarDamage.Burst(car, c);

            // ses: derin patlama + metal
            Sfx.At(SfxBank.Gunshot, c, 1f, 0.32f, 180f);
            Sfx.At(SfxBank.Gunshot, c, 0.8f, 0.22f, 180f);
            Sfx.At(SfxBank.MetalHit, c, 1f, 0.45f, 90f);

            // yakindaki (bu bilgisayardaki) oyuncu
            var pc = PlayerController.Instance; var np = NetPlayer.Local;
            if (pc && np && !pc.Dead)
            {
                if (pc.DrivenCar == car) { pc.ExitCar(); np.ExplosionHit(75); }
                else
                {
                    float d = Vector3.Distance(pc.transform.position + Vector3.up, c);
                    if (d < 8f) np.ExplosionHit(Mathf.RoundToInt(Mathf.Lerp(65f, 5f, d / 8f)));
                }
            }
            // yakindaki yayalar yere duser
            foreach (var n in NPCWalker.All)
                if (n && (n.transform.position - c).sqrMagnitude < 36f) n.Blast(c);
        }
    }

    /// <summary>Motoru yanan araba: kaputtan gittikce buyuyen alev, sure dolunca patlama.</summary>
    public class CarFuse : MonoBehaviour
    {
        ParticleSystem fire; Light glow; float t, emitT, smokeT;

        void Start() { CarWreck.MakeFire(transform, new Vector3(0, 0.9f, 1.3f), out fire, out glow); glow.range = 8f; glow.intensity = 2f; }

        void Update()
        {
            var car = GetComponent<AvenueCar>();
            if (!car || car.Exploded) { End(); return; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / CarExplosion.FuseTime);
            emitT += Time.deltaTime * Mathf.Lerp(12f, 40f, k); smokeT += Time.deltaTime * Mathf.Lerp(5f, 12f, k);
            while (emitT >= 1f)
            {
                emitT -= 1f;
                fire.Emit(new ParticleSystem.EmitParams
                {
                    position = transform.TransformPoint(new Vector3(Random.Range(-0.5f, 0.5f), 0.95f, Random.Range(0.9f, 1.8f))),
                    velocity = Vector3.up * Random.Range(1f, 2f), startSize = Random.Range(0.3f, 0.6f) * (1f + k), startLifetime = Random.Range(0.35f, 0.7f), startColor = Color.white
                }, 1);
            }
            while (smokeT >= 1f) { smokeT -= 1f; TireSmoke.Emit(transform.TransformPoint(new Vector3(Random.Range(-0.4f, 0.4f), 1.4f, 1.3f)), Vector3.up * 1.5f, true); }
            glow.intensity = Mathf.Lerp(2f, 7f, k) * (0.7f + 0.3f * Mathf.PerlinNoise(t * 8f, 0.7f));
            if (t >= CarExplosion.FuseTime) { End(); CarExplosion.Blow(car); }
        }

        void End() { if (fire) Destroy(fire.gameObject); Destroy(this); }
    }

    /// <summary>Patlamis araba: kararmis govde, ates ve duman. Trafikteki araba bir sure sonra yenilenir.</summary>
    public class CarWreck : MonoBehaviour
    {
        Renderer[] rends; Material[][] mats;
        ParticleSystem fire; Light glow;
        float t; bool traffic;
        const float BurnTime = 22f, TowAt = 35f;

        public void Burn(Material burnt, bool fromTraffic)
        {
            traffic = fromTraffic;
            rends = GetComponentsInChildren<Renderer>(true);
            mats = new Material[rends.Length][];
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                mats[i] = r.sharedMaterials;
                if (r is ParticleSystemRenderer || r.name == "Driver") continue;
                var ms = r.sharedMaterials;
                for (int k = 0; k < ms.Length; k++) ms[k] = burnt;
                r.sharedMaterials = ms;
            }
            MakeFire(transform, Vector3.up * 0.9f, out fire, out glow);
            // ilk parlama
            for (int i = 0; i < 40; i++) fire.Emit(new ParticleSystem.EmitParams
            {
                position = transform.position + Vector3.up * 1f + Random.insideUnitSphere * 1.2f,
                velocity = Random.insideUnitSphere * 7f + Vector3.up * 4f,
                startSize = Random.Range(1.6f, 3.2f), startLifetime = Random.Range(0.5f, 0.9f),
                startColor = Color.Lerp(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f), Random.value)
            }, 1);
            for (int i = 0; i < 25; i++) TireSmoke.Emit(transform.position + Vector3.up * 1.5f + Random.insideUnitSphere * 1.5f, Random.insideUnitSphere * 4f + Vector3.up * 3f, true);
        }

        public static void MakeFire(Transform parent, Vector3 at, out ParticleSystem fire, out Light glow)
        {
            var go = new GameObject("CarFire");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            fire = go.AddComponent<ParticleSystem>();
            fire.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = fire.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400; main.startSpeed = 0f;
            main.gravityModifier = -0.25f;   // alev yukari
            var em = fire.emission; em.enabled = false;
            var sh = fire.shape; sh.enabled = false;
            var sol = fire.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.2f)));
            var col = fire.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.4f), new GradientColorKey(new Color(0.5f, 0.12f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var noise = fire.noise; noise.enabled = true; noise.strength = 0.8f; noise.frequency = 0.8f; noise.scrollSpeed = 0.6f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.sharedMaterial = TireSmoke.Material;
            fire.Play();

            glow = go.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = new Color(1f, 0.55f, 0.2f); glow.range = 14f; glow.intensity = 8f; glow.shadows = LightShadows.None;
        }

        float emitT, smokeT;

        void Update()
        {
            t += Time.deltaTime;
            float burn = Mathf.Clamp01(1f - t / BurnTime);   // alev yavasca soner
            if (fire && burn > 0f)
            {
                emitT += Time.deltaTime * 45f * burn;
                while (emitT >= 1f)
                {
                    emitT -= 1f;
                    var p = transform.position + transform.rotation * new Vector3(Random.Range(-0.7f, 0.7f), 1.1f, Random.Range(-1.6f, 1.6f));
                    fire.Emit(new ParticleSystem.EmitParams
                    {
                        position = p, velocity = Vector3.up * Random.Range(1f, 2.5f) + Random.insideUnitSphere * 0.4f,
                        startSize = Random.Range(0.6f, 1.3f) * (0.5f + burn * 0.5f), startLifetime = Random.Range(0.5f, 1f),
                        startColor = Color.white
                    }, 1);
                }
            }
            if (glow) glow.intensity = t < 0.25f ? 40f * (1f - t / 0.25f) + 8f * burn : burn * (6f + 3f * Mathf.PerlinNoise(t * 6f, 0.3f));
            // kara duman (yandikca, sonra azalarak tuter)
            smokeT += Time.deltaTime * Mathf.Lerp(1.5f, 7f, burn);
            while (smokeT >= 1f) { smokeT -= 1f; TireSmoke.Emit(transform.position + Vector3.up * 1.8f + Random.insideUnitSphere * 0.6f, Vector3.up * 1.5f, true); }

            if (traffic && t >= TowAt) Tow();
        }

        /// <summary>Trafikteki enkaz cekildi: araba yenilenir, yolun obur ucundan trafige doner.</summary>
        void Tow()
        {
            for (int i = 0; i < rends.Length; i++) if (rends[i]) rends[i].sharedMaterials = mats[i];
            if (fire) Destroy(fire.gameObject);
            var car = GetComponent<AvenueCar>();
            if (car) car.Tow();
            Destroy(this);
        }
    }
}

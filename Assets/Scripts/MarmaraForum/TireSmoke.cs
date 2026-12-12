using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Duman: lastik dumani (el freni, sert fren, kayma), carpma tozu ve hasarli motor dumani. Tek bir parcacik sistemi:
    /// her bulut yumusak kenarli, kendi icinde dalgali (gurultu dokulu) bir yuz; rastgele doner, buyuyerek yukselir,
    /// hava akintisiyla kivrilir ve saydamlasarak kaybolur. Isiktan etkilenir (gece karanlik, gunduz parlak).
    /// </summary>
    public class TireSmoke : MonoBehaviour
    {
        static TireSmoke inst;
        ParticleSystem ps;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => inst = null;

        /// <summary>Duman bulutu malzemesi (alev parcaciklari da kullanir: CarWreck).</summary>
        public static Material Material => Get().GetComponent<ParticleSystemRenderer>().sharedMaterial;

        static TireSmoke Get()
        {
            if (inst) return inst;
            inst = new GameObject("Smoke").AddComponent<TireSmoke>();
            inst.Build();
            return inst;
        }

        /// <summary>Yumusak duman bulutu dokusu: merkezden disa sonumlenen, icinde fbm gurultusu olan beyaz leke.</summary>
        static Texture2D PuffTexture()
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "SmokePuff" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    // kenari dalgali yap: aciya gore yaricap biraz degisir
                    float ang = Mathf.Atan2(v, u);
                    float edge = 0.82f + 0.12f * Mathf.PerlinNoise(Mathf.Cos(ang) * 1.6f + 3f, Mathf.Sin(ang) * 1.6f + 7f);
                    float fall = Mathf.Clamp01(1f - r / edge);
                    fall = fall * fall * (3f - 2f * fall);
                    float n = 0f, amp = 0.5f, f = 3f;
                    for (int o = 0; o < 4; o++) { n += amp * Mathf.PerlinNoise(u * f + 11.3f * o, v * f + 5.7f * o); amp *= 0.5f; f *= 2.1f; }
                    float a = Mathf.Clamp01(fall * (0.45f + 0.9f * n));
                    byte shade = (byte)(205 + 50 * n);   // icinde hafif acik-koyu dalgalanma
                    px[y * N + x] = new Color32(shade, shade, shade, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        void Build()
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 700;
            main.startLifetime = 2.5f;
            main.startSpeed = 0f;
            main.startSize = 0.5f;
            main.gravityModifier = -0.035f;   // sicak duman hafifce yukselir
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;

            // buyume: once hizli acilir, sonra yavasca genisler
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.15f, 1.3f), new Keyframe(1f, 3.6f)));
            // saydamlik: hizla belirir, uzun sure yavasca kaybolur; renk de hafif acilir (dagilan duman)
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 0.85f, 0.86f), 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.55f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            // hava direnci: ilk itis yavasca soner
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 100f; lim.drag = 1.4f; lim.multiplyDragByParticleSize = false;
            // kivrilma: gurultu alani (duman girdaplari)
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.55f; noise.frequency = 0.35f; noise.scrollSpeed = 0.25f; noise.damping = true; noise.quality = ParticleSystemNoiseQuality.Medium;
            // donme yavaslar
            var rol = ps.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));

            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.minParticleSize = 0f; r.maxParticleSize = 5f;
            var tmpl = Resources.Load<Material>("MarmaraForum/MF_ParticleSmokeUnlit");
            var sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = tmpl ? new Material(tmpl) : sh2 ? new Material(sh2) : B.Glass(Color.white, 0.5f, 0f);
            var tex = PuffTexture();
            m.SetTexture("_BaseMap", tex); m.mainTexture = tex;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0f);
            r.sharedMaterial = m;
            ps.Play();
        }

        /// <summary>Bir duman bulutu cikar. carVel: aracin hizi (bulut biraz onunla suruklenir). dark: motor/yanik dumani.</summary>
        public static void Emit(Vector3 pos, Vector3 carVel) => Emit(pos, carVel, false);

        public static void Emit(Vector3 pos, Vector3 carVel, bool dark)
        {
            var s = Get();
            if (!s.ps.isPlaying) s.ps.Play();
            float grey = dark ? Random.Range(0.18f, 0.3f) : Random.Range(0.72f, 0.85f);
            // isiksiz shader: gunes ne kadar parlaksa duman o kadar acik (gece koyu)
            var sun = RenderSettings.sun;
            grey *= sun ? Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(sun.intensity * Mathf.Clamp01(-sun.transform.forward.y * 3f + 0.2f))) : 1f;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + Random.insideUnitSphere * 0.15f,
                velocity = carVel * 0.3f + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.3f, 0.8f), Random.Range(-0.5f, 0.5f)),
                startSize = Random.Range(0.55f, 0.85f) * (dark ? 0.8f : 1f),
                startLifetime = Random.Range(1.8f, 3.2f) * (dark ? 1.4f : 1f),
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-45f, 45f),
                startColor = new Color(grey, grey, grey, dark ? 0.75f : 0.5f),
            };
            s.ps.Emit(ep, 1);
        }
    }
}

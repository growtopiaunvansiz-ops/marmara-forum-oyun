using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// MARMARA FORUM: OUTBREAK — ses (Asama 11).
    ///
    /// Projede ses dosyasi yok: butun sesler oyun acilirken koddan uretilir (gurultu, sinus, testere dalgasi, filtreler).
    ///  - SfxBank: sesleri bir kez uretir (adim, sopa, silah, zombi, motor, korna, kus, cirit bocegi...).
    ///  - Sfx: sesleri dunyada bir noktada calar (yakindaki oyuncu duyar), ortam sesini (gunduz sehir, gece bocekler) yonetir.
    ///  - VehicleAudio: her aracin motor sesi (hiza gore incelir), korna, otobus kapisi.
    /// Sesler aga gonderilmez: her bilgisayar zaten herkesin gordugu olaylardan (vurus, ates, zombi durumu) kendi sesini calar.
    /// Ses seviyesi: menu > AYARLAR > Ses. Bot pencereleri ses uretmez.
    /// </summary>
    public static class SfxBank
    {
        const int SR = 22050;
        static bool built;
        static System.Random rng;

        public static AudioClip Swing, BatHit, Punch, Gunshot, Hurt, PlayerDeath, ZombieDeath, ZombieAttack,
            WoodHit, MetalHit, Door, Click, LevelUp, Horn, BusHiss, Engine, BusEngine, CityLoop, NightLoop;
        public static AudioClip[] Steps, Groans, Growls, Chirps;

        // Editorde "Reload Domain" kapali: oyundan cikinca sesler silinir ama bu degisken kalir. Her oyunda bastan uret.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => built = false;

        public static void Ensure()
        {
            if (built && Swing) return;   // sesler silinmisse (Swing == null) tekrar uret
            built = true;
            rng = new System.Random(2024);

            Swing = Clip("Swing", MakeSwing());
            BatHit = Clip("BatHit", MakeHit(160f, 70f, 0.22f, 0.6f, 900f));
            Punch = Clip("Punch", MakeHit(110f, 60f, 0.16f, 0.45f, 0f), 0.8f);
            Gunshot = Clip("Gunshot", MakeGunshot());
            WoodHit = Clip("WoodHit", MakeWood(1f));
            MetalHit = Clip("MetalHit", MakeMetal(), 0.8f);
            Door = Clip("Door", MakeWood(0.6f), 0.7f);
            Click = Clip("Click", MakeClick(), 0.5f);
            LevelUp = Clip("LevelUp", MakeLevelUp(), 0.6f);
            Horn = Clip("Horn", MakeHorn(), 0.8f);
            BusHiss = Clip("BusHiss", MakeHiss(), 0.7f);
            Engine = Clip("Engine", MakeEngine(40, 0.25f), 0.9f);
            BusEngine = Clip("BusEngine", MakeEngine(28, 0.45f), 0.9f);
            CityLoop = Clip("CityLoop", MakeCity());
            NightLoop = Clip("NightLoop", MakeNight());

            Steps = new AudioClip[4];
            for (int i = 0; i < Steps.Length; i++) Steps[i] = Clip("Step" + i, MakeStep(650f + i * 140f), 0.8f);

            // zombi sesleri: dusuk, titrek, hirildayan "insan sesi" (testere dalgasi + agiz/bogaz rezonanslari)
            Groans = new[]
            {
                Clip("Groan0", Voice(1.5f, 105f, 82f, 0.10f, 0.20f, new[] { 520f, 880f, 2400f }, 0.18f, 6f)),
                Clip("Groan1", Voice(1.8f, 92f, 70f, 0.12f, 0.25f, new[] { 450f, 760f, 2300f }, 0.25f, 4.5f)),
                Clip("Groan2", Voice(1.2f, 120f, 95f, 0.09f, 0.18f, new[] { 600f, 1000f, 2600f }, 0.12f, 8f)),
            };
            Growls = new[]
            {
                Clip("Growl0", Voice(0.9f, 78f, 70f, 0.25f, 0.45f, new[] { 400f, 750f, 2200f }, 0.05f, 28f)),
                Clip("Growl1", Voice(1.1f, 70f, 64f, 0.30f, 0.50f, new[] { 380f, 700f, 2100f }, 0.06f, 34f)),
            };
            ZombieAttack = Clip("ZombieAttack", Voice(0.55f, 190f, 120f, 0.22f, 0.55f, new[] { 800f, 1300f, 2700f }, 0.03f, 22f));
            ZombieDeath = Clip("ZombieDeath", Voice(1.7f, 115f, 48f, 0.14f, 0.30f, new[] { 500f, 820f, 2300f }, 0.08f, 5f));
            // oyuncu: kisa "ah" (daha tiz, daha temiz)
            Hurt = Clip("Hurt", Voice(0.32f, 175f, 135f, 0.04f, 0.10f, new[] { 720f, 1150f, 2600f }, 0.02f, 0f), 0.8f);
            PlayerDeath = Clip("PlayerDeath", Voice(0.95f, 160f, 85f, 0.06f, 0.15f, new[] { 680f, 1100f, 2500f }, 0.03f, 3f), 0.9f);

            Chirps = new AudioClip[3];
            for (int i = 0; i < Chirps.Length; i++) Chirps[i] = Clip("Chirp" + i, MakeChirp(i), 0.5f);
        }

        // ================================================================== yardimcilar

        static float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float[] Buf(float sec) => new float[Mathf.CeilToInt(sec * SR)];
        static float A(float fc) => 1f - Mathf.Exp(-2f * Mathf.PI * fc / SR);   // tek kutuplu filtre katsayisi
        const float TAU = Mathf.PI * 2f;

        /// <summary>Tepe seviyesini 'gain'e esitler ve klibi olusturur.</summary>
        static AudioClip Clip(string name, float[] d, float gain = 1f)
        {
            float peak = 1e-5f;
            foreach (float x in d) peak = Mathf.Max(peak, Mathf.Abs(x));
            float k = gain / peak;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
            var c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static void LowPass(float[] d, float fc)
        {
            float a = A(fc), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        /// <summary>Iki ucu yumusakca birbirine karistirir: dongu (loop) olarak calinca "tik" sesi olmaz.</summary>
        static float[] Seamless(float[] d, int fade)
        {
            int n = d.Length - fade;
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                o[i] = d[i] * w + d[n + i] * (1f - w);
            }
            return o;
        }

        /// <summary>Bant geciren filtre (rezonans): sesli harflerin "agiz" tinisini verir.</summary>
        static float[] BandPass(float[] x, float f, float q)
        {
            float w0 = TAU * f / SR, alpha = Mathf.Sin(w0) / (2f * q), cs = Mathf.Cos(w0);
            float a0 = 1f + alpha, b0 = alpha / a0, b2 = -alpha / a0, a1 = -2f * cs / a0, a2 = (1f - alpha) / a0;
            var y = new float[x.Length];
            float x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                float v = b0 * x[i] + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x[i]; y2 = y1; y1 = v; y[i] = v;
            }
            return y;
        }

        // ================================================================== sesler

        static float[] MakeSwing()
        {
            var d = Buf(0.28f);
            float y1 = 0, y2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float u = (float)i / d.Length, s = Mathf.Sin(Mathf.PI * u);
                float fc = 350f + 2800f * s;
                y1 += A(fc) * (N() - y1);
                y2 += A(fc * 0.3f) * (y1 - y2);
                d[i] = (y1 - y2) * s * s;
            }
            return d;
        }

        /// <summary>Darbe: inen bir "gum" + kisa gurultu patlamasi (+ istege bagli tahta "tak").</summary>
        static float[] MakeHit(float f0, float f1, float sec, float noise, float crack)
        {
            var d = Buf(sec);
            float ph = 0, y = 0, a = A(2200f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, u = t / sec;
                ph += Mathf.Lerp(f0, f1, u) / SR;
                float body = Mathf.Sin(TAU * ph) * Mathf.Exp(-t * 22f);
                y += a * (N() - y);
                float v = body + y * noise * 2f * Mathf.Exp(-t * 55f);
                if (crack > 0f) v += Mathf.Sin(TAU * crack * t) * 0.35f * Mathf.Exp(-t * 70f);
                d[i] = v;
            }
            return d;
        }

        static float[] MakeGunshot()
        {
            var d = Buf(1.1f);
            float y1 = 0, y2 = 0, ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float n = N();
                y1 += A(3500f) * (n - y1);
                y2 += A(500f) * (n - y2);
                ph += Mathf.Lerp(70f, 40f, Mathf.Clamp01(t * 4f)) / SR;
                d[i] = n * Mathf.Exp(-t * 110f)                // keskin patlama
                     + y1 * 1.6f * Mathf.Exp(-t * 16f)         // govde
                     + Mathf.Sin(TAU * ph) * 0.8f * Mathf.Exp(-t * 7f)   // dusuk "bum"
                     + y2 * 1.2f * Mathf.Exp(-t * 3.2f);       // binalardan yankilanan kuyruk
            }
            return d;
        }

        static float[] MakeStep(float fc)
        {
            var d = Buf(0.13f);
            float y = 0, a = A(fc);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                y += a * (N() - y);
                d[i] = y * 2.2f * Mathf.Exp(-t * 42f) + Mathf.Sin(TAU * 75f * t) * 0.35f * Mathf.Exp(-t * 38f) + N() * 0.12f * Mathf.Exp(-t * 140f);
            }
            return d;
        }

        static float[] MakeWood(float len)
        {
            var d = Buf(0.3f * len + 0.05f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                d[i] = Mathf.Sin(TAU * 185f * t) * Mathf.Exp(-t * 18f / len)
                     + Mathf.Sin(TAU * 410f * t) * 0.6f * Mathf.Exp(-t * 30f / len)
                     + Mathf.Sin(TAU * 730f * t) * 0.35f * Mathf.Exp(-t * 45f / len)
                     + N() * 0.5f * Mathf.Exp(-t * 160f);
            }
            return d;
        }

        /// <summary>Sac/metal "dang": uyumsuz (harmonik olmayan) frekanslar, cinlayarak soner.</summary>
        static float[] MakeMetal()
        {
            var d = Buf(0.7f);
            float[] f = { 380f, 1010f, 1730f, 2630f }, a = { 1f, 0.6f, 0.4f, 0.25f }, k = { 7f, 9f, 13f, 18f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, v = N() * 0.6f * Mathf.Exp(-t * 120f);
                for (int j = 0; j < f.Length; j++) v += Mathf.Sin(TAU * f[j] * t) * a[j] * Mathf.Exp(-t * k[j]);
                d[i] = v;
            }
            return d;
        }

        static float[] MakeClick()
        {
            var d = Buf(0.05f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                d[i] = Mathf.Sin(TAU * 1700f * t) * Mathf.Exp(-t * 130f) + N() * 0.3f * Mathf.Exp(-t * 400f);
            }
            return d;
        }

        /// <summary>Seviye atlama: yukselen iki nota (zil gibi, yavas sonen).</summary>
        static float[] MakeLevelUp()
        {
            var d = Buf(0.7f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float a = Mathf.Sin(TAU * 784f * t) + 0.3f * Mathf.Sin(TAU * 1568f * t);          // sol
                float b = t > 0.12f ? Mathf.Sin(TAU * 1175f * t) + 0.3f * Mathf.Sin(TAU * 2350f * t) : 0f;   // re (ust)
                d[i] = a * Mathf.Exp(-t * 7f) * 0.6f + b * Mathf.Exp(-(t - 0.12f) * 5f) * Mathf.Clamp01((t - 0.12f) / 0.005f);
            }
            return d;
        }

        static float[] MakeHorn()
        {
            float sec = 0.6f;
            var d = Buf(sec);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((sec - t) / 0.06f);
                float v = Mathf.Sin(TAU * 420f * t) + Mathf.Sin(TAU * 525f * t) + 0.4f * Mathf.Sin(TAU * 840f * t);
                d[i] = (float)System.Math.Tanh(v * 1.8f) * env;   // hafif bozuk, "korna" tinisi
            }
            LowPass(d, 3200f);
            return d;
        }

        static float[] MakeHiss()
        {
            var d = Buf(1.2f);
            float y = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, n = N();
                y += A(1800f) * (n - y);
                d[i] = (n - y) * Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t * 2.6f);
            }
            return d;
        }

        /// <summary>Motor dongusu (1 sn, tam sayida devir: dongude kopukluk yok). Ses kaynaginin pitch'i hiza gore degisir.</summary>
        static float[] MakeEngine(int hz, float rumble)
        {
            int fade = SR / 10;
            var d = new float[SR + fade];
            float y = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                float v = 0f;
                for (int k = 1; k <= 7; k++) v += Mathf.Sin(TAU * hz * k * t + k * 0.7f) / k;
                // silindir atesleme darbeleri
                float firing = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(TAU * hz * 2f * t), 6f);
                y += A(260f) * (N() - y);
                d[i] = v * 0.5f + firing * 0.5f + y * rumble * 3f;
            }
            LowPass(d, 1400f);
            return Seamless(d, fade);
        }

        /// <summary>Gunduz sehir ugultusu: uzaktan trafik, ruzgar (dongu).</summary>
        static float[] MakeCity()
        {
            int fade = SR;
            var d = new float[SR * 6 + fade];
            float y1 = 0, y2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR, n = N();
                y1 += A(180f) * (n - y1);
                y2 += A(900f) * (n - y2);
                float swell = 0.75f + 0.25f * Mathf.Sin(TAU * 0.13f * t) * Mathf.Sin(TAU * 0.07f * t + 1f);
                d[i] = (y1 * 4f + y2 * 0.6f) * swell;
            }
            return Seamless(d, fade);
        }

        /// <summary>Gece: cirit bocekleri ve hafif ruzgar (dongu, 4 sn).</summary>
        static float[] MakeNight()
        {
            int fade = SR / 2;
            int len = SR * 4;
            var d = new float[len + fade];
            float y = 0;
            // uc bocek: farkli perde ve ritim
            float[] freq = { 4300f, 4650f, 3900f }, period = { 0.62f, 0.85f, 1.1f }, offs = { 0f, 0.31f, 0.7f }, vol = { 1f, 0.6f, 0.4f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                y += A(220f) * (N() - y);
                float v = y * 2.5f * (0.7f + 0.3f * Mathf.Sin(TAU * 0.25f * t));
                for (int c = 0; c < 3; c++)
                {
                    float pt = Mathf.Repeat(t + offs[c], period[c]);
                    if (pt < 0.12f)   // her cirpista 3 hizli darbe
                    {
                        float pulse = Mathf.Repeat(pt, 0.04f) / 0.04f;
                        float g = Mathf.Sin(Mathf.PI * pulse);
                        v += Mathf.Sin(TAU * freq[c] * t) * g * g * 0.22f * vol[c];
                    }
                }
                d[i] = v;
            }
            return Seamless(d, fade);
        }

        static float[] MakeChirp(int kind)
        {
            int notes = 3 + kind;
            float noteLen = 0.07f + 0.02f * kind, gap = 0.05f;
            var d = Buf(notes * (noteLen + gap));
            float ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SR;
                int n = (int)(t / (noteLen + gap));
                float nt = t - n * (noteLen + gap);
                if (nt > noteLen) { d[i] = 0; continue; }
                float u = nt / noteLen;
                float f = kind == 1 ? Mathf.Lerp(4200f, 2800f, u) : 3000f + 900f * Mathf.Sin(TAU * (14f + kind * 4f) * nt) + 600f * u;
                ph += f / SR;
                float env = Mathf.Sin(Mathf.PI * u);
                d[i] = Mathf.Sin(TAU * ph) * env * env;
            }
            return d;
        }

        /// <summary>Basit "ses telleri + agiz" sentezi: titrek testere dalgasi + nefes gurultusu, sonra 3 rezonans.</summary>
        static float[] Voice(float sec, float f0a, float f0b, float jitter, float breath, float[] formants, float attack, float roughHz)
        {
            var src = Buf(sec);
            float ph = 0, jit = 0;
            for (int i = 0; i < src.Length; i++)
            {
                float t = (float)i / SR, u = t / sec;
                jit += 0.02f * (N() - jit);   // yavas degisen titreme
                float f = Mathf.Lerp(f0a, f0b, u) * (1f + jitter * jit * 3f + 0.03f * Mathf.Sin(TAU * 5f * t));
                ph += f / SR;
                if (ph > 1f) ph -= 1f;
                src[i] = (2f * ph - 1f) * 0.8f + N() * breath;
            }
            float[] w = { 1f, 0.55f, 0.18f };
            var outp = new float[src.Length];
            for (int k = 0; k < formants.Length; k++)
            {
                var b = BandPass(src, formants[k], 4f + k * 2f);
                for (int i = 0; i < outp.Length; i++) outp[i] += b[i] * w[k];
            }
            for (int i = 0; i < outp.Length; i++)
            {
                float t = (float)i / SR, u = t / sec;
                float env = Mathf.Clamp01(t / Mathf.Max(attack, 0.005f)) * Mathf.Pow(1f - u, 1.1f) * Mathf.Clamp01((sec - t) / 0.03f);
                float rough = roughHz > 0f ? 1f - 0.4f * (0.5f + 0.5f * Mathf.Sin(TAU * roughHz * t + 3f * Mathf.Sin(TAU * 1.3f * t))) : 1f;
                outp[i] *= env * rough;
            }
            return outp;
        }
    }

    /// <summary>Ses calar ve ortam sesini yonetir (tek kopya, sahneler arasi kalir).</summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx I;
        readonly List<AudioSource> pool = new List<AudioSource>();
        int next;
        AudioSource ui, me, city, night;
        float birdAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => I = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I || LaunchArgs.Bot) return;   // test botlari sessiz: ses uretmeye gerek yok
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            go.AddComponent<Sfx>();
        }

        void Awake()
        {
            I = this;
            SfxBank.Ensure();
            for (int i = 0; i < 24; i++)
            {
                var s = NewSource("Sfx" + i, true);
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 2.5f;
                pool.Add(s);
            }
            ui = NewSource("UI", false); ui.ignoreListenerPause = true;   // menu tiklamalari oyun durmusken de duyulsun
            me = NewSource("Me", false);
            city = Loop("City", SfxBank.CityLoop);
            night = Loop("Night", SfxBank.NightLoop);
            birdAt = Time.time + 3f;
        }

        AudioSource NewSource(string name, bool spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spatial ? 1f : 0f;
            s.dopplerLevel = 0f;
            return s;
        }

        AudioSource Loop(string name, AudioClip c)
        {
            var s = NewSource(name, false);
            s.clip = c; s.loop = true; s.volume = 0f;
            s.Play();
            return s;
        }

        static Vector3 Ear => Camera.main ? Camera.main.transform.position : Vector3.zero;

        /// <summary>Dunyada bir noktada ses calar. maxDist'ten uzaktaysa hic calmaz.</summary>
        public static void At(AudioClip c, Vector3 pos, float vol = 1f, float pitch = 1f, float maxDist = 40f)
        {
            if (!I || !c) return;
            if ((pos - Ear).sqrMagnitude > maxDist * maxDist) return;
            var p = I.pool;
            AudioSource s = null;
            for (int k = 0; k < p.Count; k++)   // bos bir kaynak bul; hepsi doluysa en eskisini kullan
            {
                var cand = p[(I.next + k) % p.Count];
                if (!cand.isPlaying) { s = cand; break; }
            }
            if (!s) s = p[I.next];
            I.next = (I.next + 1) % p.Count;
            s.transform.position = pos;
            s.clip = c;
            s.volume = vol;
            s.pitch = pitch * Random.Range(0.94f, 1.06f);
            s.maxDistance = maxDist;
            s.Play();
        }

        /// <summary>Kendi karakterimizin sesi (adim, can kaybi): kulagimizin dibinde, yonsuz.</summary>
        public static void Local(AudioClip c, float vol = 1f)
        {
            if (!I || !c) return;
            I.me.pitch = Random.Range(0.95f, 1.05f);
            I.me.PlayOneShot(c, vol);
        }

        public static void UI(AudioClip c, float vol = 0.6f)
        {
            if (!I || !c) return;
            I.ui.PlayOneShot(c, vol);
        }

        /// <summary>Adim sesi: egilirken cok daha sessiz.</summary>
        public static void Step(Vector3 pos, bool own, bool crouch, float speed)
        {
            var steps = SfxBank.Steps;
            if (steps == null) return;
            var c = steps[Random.Range(0, steps.Length)];
            float run = Mathf.Clamp01((speed - 3f) / 4f);
            float vol = (crouch ? 0.3f : 0.75f + 0.25f * run);
            if (own) Local(c, vol * 0.45f);
            else At(c, pos, vol, 1f, crouch ? 10f : 26f);
        }

        /// <summary>Oyun duraklatilinca (tek oyuncu) butun dunya sesleri durur.</summary>
        public static void Pause(bool on) => AudioListener.pause = on;

        void Update()
        {
            // gunduz: sehir ugultusu + kuslar; gece: bocekler ve ruzgar. Menude ortam sesi kisik.
            float dark = WorldClock.Running ? WorldClock.Darkness : 0f;
            float k = PlayerController.InMenu ? 0.5f : 1f;
            if (!city || !night) return;   // oyun acikken kod yeniden derlendi
            city.volume = Mathf.MoveTowards(city.volume, (1f - dark) * 0.22f * k, Time.unscaledDeltaTime * 0.2f);
            night.volume = Mathf.MoveTowards(night.volume, dark * 0.28f * k, Time.unscaledDeltaTime * 0.2f);

            if (Time.time >= birdAt)
            {
                birdAt = Time.time + Random.Range(2.5f, 8f);
                if (dark < 0.3f && Camera.main && SfxBank.Chirps != null && SfxBank.Chirps.Length > 0)
                {
                    Vector2 r = Random.insideUnitCircle.normalized * Random.Range(12f, 28f);
                    At(SfxBank.Chirps[Random.Range(0, SfxBank.Chirps.Length)], Ear + new Vector3(r.x, Random.Range(4f, 9f), r.y), 0.35f, Random.Range(0.9f, 1.15f), 45f);
                }
            }
        }
    }

    /// <summary>Arac sesi: motor (hiza gore devir), onune cikan oyuncuya korna, otobus kapisi "pssst".</summary>
    public class VehicleAudio : MonoBehaviour
    {
        RoadVehicle v;
        RouteBus bus;
        AudioSource src;
        float hornAt;
        bool doors;
        Vector3 lastPos;

        void Start()
        {
            if (LaunchArgs.Bot) { Destroy(this); return; }
            v = GetComponent<RoadVehicle>();
            bus = v as RouteBus;
            SfxBank.Ensure();
            src = gameObject.AddComponent<AudioSource>();
            src.clip = bus ? SfxBank.BusEngine : SfxBank.Engine;
            src.loop = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;   // uzakta tamamen sessiz (Unity sessiz kaynaklari islemez)
            src.minDistance = bus ? 4f : 2.5f;
            src.maxDistance = bus ? 55f : 40f;
            src.dopplerLevel = 0.4f;
            src.volume = 0f;
            src.time = Random.Range(0f, src.clip.length * 0.9f);   // butun arabalar ayni anda ayni sesi cikarmasin
            src.Play();
            lastPos = transform.position;
        }

        void Update()
        {
            if (!v) return;
            float s = v.Speed, k = Mathf.Clamp01(s / 14f);
            src.pitch = bus ? 0.75f + k * 0.65f : 0.85f + k * 1.1f;
            src.volume = (bus ? 0.5f : 0.35f) * (0.4f + 0.6f * k);

            Vector3 vel = (transform.position - lastPos) / Mathf.Max(Time.deltaTime, 1e-4f);
            lastPos = transform.position;

            // onune cikan oyuncuya korna (sadece bizim bilgisayarimizda, bize calar)
            var pc = PlayerController.Instance;
            if (pc && !PlayerController.InMenu && s > 4f && Time.time >= hornAt && !ReferenceEquals(pc.DrivenCar, v))   // kendi surdugumuz araba bize korna calmasin
            {
                Vector3 p = pc.transform.position + Vector3.up * 0.9f;
                if (Vector3.Dot(p - transform.position, vel) > 0f && v.Hits(p, 6f) && !(bus && bus.Inside(p)))
                {
                    hornAt = Time.time + 3.5f;
                    Sfx.At(SfxBank.Horn, transform.position, 1f, bus ? 0.75f : 1f, 80f);
                }
            }

            if (bus)
            {
                bool open = bus.DoorsOpen;
                if (open != doors) { doors = open; Sfx.At(SfxBank.BusHiss, transform.position + Vector3.up, 0.8f, open ? 1f : 0.85f, 35f); }
            }
        }
    }
}

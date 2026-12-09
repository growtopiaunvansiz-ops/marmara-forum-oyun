using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Zombi gorunusu: haki saha ceketi + kapusonlu, kargo pantolon, bot; yirtiklar, kan lekeleri, pencemsi parmaklar.
    /// Yuzler her zombide farkli: goz (sut beyazi / kizil / sari / tek goz), agiz (dis gosteren hirlama, sarkik cene,
    /// yirtik yanak, sirit), yaralar, cilt lekeleri, acik kafatasi, kopuk kulak, seyrek/kel sac.
    /// Hepsi look tohumundan (System.Random) gelir: her bilgisayarda ayni zombi ayni gorunur.
    /// </summary>
    /// <summary>Calisma aninda uretilmis mesh'i, sahibi yok olunca siler.</summary>
    public class OwnedMesh : MonoBehaviour
    {
        public Mesh mesh;
        void OnDestroy() { if (mesh) Destroy(mesh); }
    }

    public static class ZombieLook
    {
        static readonly string[] Jackets = { "#4E5236", "#5A5A3C", "#4A4636", "#6B6248", "#5A4632", "#3D4238", "#3A4150", "#55503E" };
        static readonly string[] Inners = { "#5E5048", "#4A4A4A", "#6A5E52", "#3E3A36", "#5A5A5E", "#6E6458" };
        static readonly string[] Pants = { "#4F4E3A", "#5A5444", "#3E3E38", "#4E4636", "#3E4656", "#575247" };
        static readonly string[] Boots = { "#4A3524", "#3A2C20", "#2A2420", "#55402C" };
        static readonly string[] Skins = { "#A9A592", "#9EA08E", "#B0A894", "#8F9584", "#A39A8A", "#9AA39A", "#B4AE9C", "#949080" };
        static readonly string[] Hairs = { "#2A241E", "#3B3026", "#4A4038", "#5C5248", "#1E1A16", "#6A6058" };

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static string H(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        static float F(System.Random r) => (float)r.NextDouble();
        static float F(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();
        static string Vary(string hex, System.Random r, float amt = 0.08f)
        {
            var c = Hex(hex);
            float k = 1f + F(r, -amt, amt);
            return H(new Color(c.r * k, c.g * k * (1f + F(r, -0.03f, 0.03f)), c.b * k));
        }

        /// <summary>Kiyafet ve ten renklerini zombiye gore secer (Build'den once).</summary>
        public static void Dress(CharacterBuilder.Style st, System.Random r)
        {
            st.name = "Zombi";
            st.outfit = CharacterBuilder.Outfit.FieldJacket;
            st.skin = Vary(Skins[r.Next(Skins.Length)], r);
            st.eye = "#B0201A";
            st.jacket = Vary(Jackets[r.Next(Jackets.Length)], r);
            st.jacketHi = H(Hex(st.jacket) * 1.12f);
            st.inner = Vary(Inners[r.Next(Inners.Length)], r);
            st.pants = Vary(Pants[r.Next(Pants.Length)], r);
            st.shoe = Boots[r.Next(Boots.Length)];
            st.trim = "#8A7A60";
            st.hair = Hairs[r.Next(Hairs.Length)];
            st.hat = null; st.chain = false; st.headset = false;
        }

        static Material Lit(Color c, float s = 0.3f) => B.Lit(c, s);

        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null, string n = "Z")
            => B.Box(p, pos, size, m, false, rot, n, false);
        static GameObject Ball(Transform p, Vector3 pos, Vector3 scale, Material m, string n = "Z")
            => B.Sphere(p, pos, scale, m, false, n, false);

        static void Kill(Transform parent, System.Predicate<Transform> which)
        {
            var dead = new List<GameObject>();
            foreach (Transform c in parent) if (which(c)) dead.Add(c.gameObject);
            foreach (var g in dead) { g.transform.SetParent(null); Object.Destroy(g); }
        }

        /// <summary>Insa edilmis vucuda zombi ayrintilarini ekler. clothes=false: sadece yuz (bosslarin kendi kiyafeti var).</summary>
        public static void Decorate(CharacterBuilder.Rig rig, CharacterBuilder.Style st, System.Random r, bool clothes, bool weapon)
        {
            var skinC = Hex(st.skin);
            var skin = Lit(skinC, 0.35f);
            var blood = Lit(new Color(0.33f, 0.04f, 0.03f), 0.6f);
            var bloodFresh = Lit(new Color(0.5f, 0.06f, 0.05f), 0.7f);
            var flesh = Lit(new Color(0.55f, 0.24f, 0.21f), 0.5f);
            var bone = Lit(new Color(0.85f, 0.81f, 0.7f), 0.3f);
            var dark = Lit(new Color(0.09f, 0.04f, 0.04f), 0.2f);
            var teeth = Lit(new Color(0.8f, 0.74f, 0.55f), 0.45f);
            var socket = Lit(Color.Lerp(skinC, new Color(0.22f, 0.14f, 0.18f), 0.65f), 0.2f);
            var rot = Lit(Color.Lerp(skinC, new Color(0.35f, 0.38f, 0.22f), 0.45f), 0.25f);   // curume lekesi
            var bruise = Lit(Color.Lerp(skinC, new Color(0.35f, 0.25f, 0.35f), 0.4f), 0.25f);

            Face(rig.head, st, r, skin, blood, bloodFresh, flesh, bone, dark, teeth, socket, rot, bruise);
            Hands(rig, r, skin, blood, dark);
            if (clothes)
            {
                Body(rig, st, r, skin, blood, flesh);
                Legs(rig, st, r, skin, blood);
                if (weapon) Rebar(rig.armR, r);
            }
            // cok sayida kucuk parca: her eklem icin ayni malzemeli parcalari tek mesh'e birlestir (cizim sayisi azalir)
            foreach (var t in new[] { rig.root, rig.torso, rig.head, rig.armL, rig.armR, rig.legL, rig.legR, rig.kneeL, rig.kneeR })
                Merge(t);
        }

        // ------------------------------------------------------------------ yuz

        static void Face(Transform Hd, CharacterBuilder.Style st, System.Random r, Material skin, Material blood, Material bloodFresh,
                         Material flesh, Material bone, Material dark, Material teeth, Material socket, Material rot, Material bruise)
        {
            // normal gozleri/dudagi kaldir: yerine zombi gozleri ve agzi gelir
            Kill(Hd, c => c.name == "EyeWhite" || c.name == "Iris" || c.name == "Lips" || c.name == "Part"
                          || c.name == "Mustache" || c.name == "MustacheTip" || c.name == "SoulPatch" || c.name == "Chinstrap");
            if (r.NextDouble() < 0.5) Kill(Hd, c => c.name == "Brow");

            // ---- gozler
            int eyeType = r.Next(4);
            int missing = r.NextDouble() < 0.18 ? (r.NextDouble() < 0.5 ? -1 : 1) : 0;
            Color white = eyeType == 0 ? new Color(0.86f, 0.88f, 0.84f) : eyeType == 1 ? new Color(0.8f, 0.72f, 0.62f) : new Color(0.82f, 0.8f, 0.7f);
            Color iris = eyeType == 0 ? new Color(0.72f, 0.75f, 0.74f) : eyeType == 1 ? new Color(0.6f, 0.08f, 0.06f) : eyeType == 2 ? new Color(0.78f, 0.66f, 0.2f) : new Color(0.05f, 0.05f, 0.05f);
            var whiteM = Lit(white, 0.75f); var irisM = Lit(iris, 0.8f);
            float eyeSize = F(r, 0.85f, 1.2f);
            foreach (int s in new[] { -1, 1 })
            {
                float dy = F(r, -0.005f, 0.005f);
                Ball(Hd, new Vector3(s * 0.04f, 0.142f + dy, 0.09f), new Vector3(0.046f, 0.034f, 0.02f), socket, "Socket");   // cokuk goz cukuru
                if (s == missing)
                {
                    Ball(Hd, new Vector3(s * 0.04f, 0.142f + dy, 0.096f), new Vector3(0.028f, 0.022f, 0.01f), dark, "EmptyEye");
                    Box(Hd, new Vector3(s * 0.042f, 0.118f, 0.103f), new Vector3(0.008f, 0.035f, 0.004f), blood, null, "BloodTear");
                    continue;
                }
                Ball(Hd, new Vector3(s * 0.04f, 0.142f + dy, 0.095f), new Vector3(0.03f, 0.018f, 0.012f) * eyeSize, whiteM, "ZEye");
                float px = s * 0.04f + F(r, -0.006f, 0.006f);
                Ball(Hd, new Vector3(px, 0.142f + dy, 0.1f), new Vector3(0.012f, 0.012f, 0.005f) * (eyeType == 3 ? 0.6f : 1f), irisM, "ZIris");
                if (eyeType == 1) Box(Hd, new Vector3(s * 0.05f, 0.14f + dy, 0.1f), new Vector3(0.012f, 0.002f, 0.003f), bloodFresh, Quaternion.Euler(0, 0, s * 20f), "Vein");
            }
            // goz alti morlugu
            foreach (int s in new[] { -1, 1 })
                Ball(Hd, new Vector3(s * 0.042f, 0.125f, 0.094f), new Vector3(0.036f, 0.012f, 0.012f), bruise, "EyeBag");

            // ---- agiz
            int mouth = r.Next(4);
            void TeethRow(float y, float x0, float x1, int n, float h)
            {
                for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(x0, x1, (i + 0.5f) / n);
                    Box(Hd, new Vector3(x, y + F(r, -0.002f, 0.002f), 0.104f), new Vector3((x1 - x0) / n * 0.8f, h * F(r, 0.7f, 1.1f), 0.006f), teeth, null, "Tooth");
                }
            }
            switch (mouth)
            {
                case 0:   // hirlama: acik agiz, ust ve alt dis siralari (resimdeki gibi)
                    Box(Hd, new Vector3(0, 0.06f, 0.1f), new Vector3(0.07f, 0.04f, 0.012f), dark, null, "MouthHole");
                    TeethRow(0.073f, -0.03f, 0.03f, 7, 0.014f);
                    TeethRow(0.047f, -0.027f, 0.027f, 6, 0.012f);
                    Box(Hd, new Vector3(0, 0.082f, 0.102f), new Vector3(0.072f, 0.006f, 0.008f), flesh, null, "Gum");
                    break;
                case 1:   // sarkik cene: genis acik agiz, cene asagida
                    foreach (Transform c in Hd) if (c.name == "Jaw") c.localPosition += new Vector3(0, -0.018f, 0);
                    Box(Hd, new Vector3(0, 0.05f, 0.098f), new Vector3(0.055f, 0.06f, 0.014f), dark, null, "MouthHole");
                    TeethRow(0.076f, -0.025f, 0.025f, 6, 0.012f);
                    TeethRow(0.024f, -0.022f, 0.022f, 5, 0.01f);
                    break;
                case 2:   // yirtik yanak: kapali gri dudak, bir yanda disler acikta
                {
                    int s = r.NextDouble() < 0.5 ? -1 : 1;
                    Box(Hd, new Vector3(0, 0.062f, 0.1f), new Vector3(0.05f, 0.008f, 0.01f), bruise, null, "ZLips");
                    Box(Hd, new Vector3(s * 0.045f, 0.064f, 0.09f), new Vector3(0.04f, 0.03f, 0.012f), flesh, Quaternion.Euler(0, s * -35f, 0), "TornCheek");
                    Box(Hd, new Vector3(s * 0.046f, 0.064f, 0.094f), new Vector3(0.03f, 0.018f, 0.01f), dark, Quaternion.Euler(0, s * -35f, 0), "CheekHole");
                    for (int i = 0; i < 3; i++)
                        Box(Hd, new Vector3(s * (0.036f + i * 0.008f), 0.064f, 0.096f - i * 0.005f), new Vector3(0.006f, 0.014f, 0.006f), teeth, Quaternion.Euler(0, s * -35f, 0), "Tooth");
                    break;
                }
                default:  // sirit: dar yarik, tum dis sirasi gorunur
                    Box(Hd, new Vector3(0, 0.062f, 0.1f), new Vector3(0.068f, 0.022f, 0.01f), dark, null, "MouthHole");
                    TeethRow(0.066f, -0.032f, 0.032f, 8, 0.01f);
                    TeethRow(0.057f, -0.03f, 0.03f, 8, 0.008f);
                    break;
            }
            if (r.NextDouble() < 0.55)   // agizdan cenesine kan
            {
                float x = F(r, -0.02f, 0.02f);
                Box(Hd, new Vector3(x, 0.03f, 0.1f), new Vector3(0.012f, 0.045f, 0.006f), bloodFresh, Quaternion.Euler(-10f, 0, 0), "Drool");
                Box(Hd, new Vector3(0, 0.035f, 0.098f), new Vector3(0.05f, 0.02f, 0.005f), blood, Quaternion.Euler(-15f, 0, 0), "ChinBlood");
            }

            // ---- burun
            if (r.NextDouble() < 0.2)
            {
                Kill(Hd, c => c.name == "Nose");
                Box(Hd, new Vector3(0, 0.105f, 0.104f), new Vector3(0.02f, 0.03f, 0.01f), dark, null, "NoseHole");
                Box(Hd, new Vector3(0, 0.1f, 0.103f), new Vector3(0.028f, 0.04f, 0.006f), flesh, null, "NoseWound");
            }

            // ---- yaralar ve cilt lekeleri (kafa yuzeyinde)
            Vector3 C = new Vector3(0, 0.12f, 0), R = new Vector3(0.09f, 0.1225f, 0.105f);
            void OnFace(Vector3 dir, Vector3 size, Material m, string n, float spin)
            {
                dir = dir.normalized;
                var p = C + Vector3.Scale(R, dir) * 0.98f;
                var nrm = new Vector3(dir.x / R.x, dir.y / R.y, dir.z / R.z).normalized;
                Box(Hd, p, size, m, Quaternion.LookRotation(nrm) * Quaternion.Euler(0, 0, spin), n);
            }
            int wounds = r.Next(1, 4);
            for (int i = 0; i < wounds; i++)
            {
                var d = new Vector3(F(r, -1f, 1f), F(r, -0.2f, 0.9f), F(r, 0.2f, 1f));
                float w = F(r, 0.02f, 0.05f), spin = F(r, 0f, 180f);
                OnFace(d, new Vector3(w * 1.4f, w * 0.6f, 0.01f), blood, "Wound", spin);
                OnFace(d, new Vector3(w, w * 0.3f, 0.014f), flesh, "WoundIn", spin);
            }
            int blotches = r.Next(1, 4);
            for (int i = 0; i < blotches; i++)
            {
                var d = new Vector3(F(r, -1f, 1f), F(r, -0.5f, 1f), F(r, -0.3f, 1f));
                float w = F(r, 0.03f, 0.06f);
                OnFace(d, new Vector3(w, w * F(r, 0.6f, 1f), 0.008f), r.NextDouble() < 0.5 ? rot : bruise, "Blotch", F(r, 0, 180f));
            }
            if (r.NextDouble() < 0.2)   // acik kafatasi
            {
                int s = r.NextDouble() < 0.5 ? -1 : 1;
                Ball(Hd, new Vector3(s * 0.045f, 0.235f, 0.03f), new Vector3(0.075f, 0.04f, 0.07f), flesh, "ScalpWound");
                Ball(Hd, new Vector3(s * 0.045f, 0.24f, 0.03f), new Vector3(0.055f, 0.035f, 0.05f), bone, "Skull");
            }
            if (r.NextDouble() < 0.15)  // kopuk kulak
            {
                int s = r.NextDouble() < 0.5 ? -1 : 1;
                Kill(Hd, c => c.name == "Ear" && Mathf.Sign(c.localPosition.x) == s);
                Ball(Hd, new Vector3(s * 0.088f, 0.12f, -0.005f), new Vector3(0.02f, 0.035f, 0.03f), flesh, "EarStump");
            }

            // ---- sac: dolu / seyrek / kel-yamali / daginik
            int hair = st.longHair ? (r.NextDouble() < 0.5 ? 0 : 3) : r.Next(4);
            var hairM = Lit(Hex(st.hair), 0.2f);
            if (hair == 1 || hair == 2)
            {
                Kill(Hd, c => c.name == "HairTop" || c.name == "HairVolume");
                if (hair == 2) Kill(Hd, c => c.name == "HairSide");
                int tufts = hair == 1 ? r.Next(4, 8) : r.Next(1, 4);
                for (int i = 0; i < tufts; i++)
                {
                    var d = new Vector3(F(r, -0.8f, 0.8f), F(r, 0.5f, 1f), F(r, -0.8f, 0.4f)).normalized;
                    var p = C + Vector3.Scale(R, d);
                    Ball(Hd, p, new Vector3(F(r, 0.03f, 0.06f), 0.025f, F(r, 0.03f, 0.06f)), hairM, "Tuft");
                }
            }
            else if (hair == 3)
            {
                for (int i = 0; i < 4; i++)
                    Box(Hd, new Vector3(F(r, -0.07f, 0.07f), 0.26f, F(r, -0.08f, 0.05f)), new Vector3(0.015f, 0.07f, 0.015f), hairM,
                        Quaternion.Euler(F(r, -40f, 40f), 0, F(r, -45f, 45f)), "Strand");
            }
        }

        // ------------------------------------------------------------------ eller

        static void Hands(CharacterBuilder.Rig rig, System.Random r, Material skin, Material blood, Material dark)
        {
            foreach (var arm in new[] { rig.armL, rig.armR })
            {
                float s = arm == rig.armL ? -1f : 1f;
                // pencemsi kivrik parmaklar + koyu tirnaklar
                for (int i = 0; i < 4; i++)
                {
                    var p = new Vector3(s * 0.012f + (i - 1.5f) * 0.019f, -0.7f, 0.025f);
                    Box(arm, p, new Vector3(0.014f, 0.065f, 0.016f), skin, Quaternion.Euler(25f + F(r, 0f, 20f), 0, (i - 1.5f) * 6f), "Finger");
                    Box(arm, p + new Vector3(0, -0.032f, 0.02f), new Vector3(0.012f, 0.012f, 0.008f), r.NextDouble() < 0.3 ? blood : dark, null, "Nail");
                }
                Box(arm, new Vector3(s * 0.05f, -0.665f, 0.03f), new Vector3(0.016f, 0.05f, 0.018f), skin, Quaternion.Euler(20f, 0, -s * 30f), "Thumb");
            }
        }

        // ------------------------------------------------------------------ govde

        static void Body(CharacterBuilder.Rig rig, CharacterBuilder.Style st, System.Random r, Material skin, Material blood, Material flesh)
        {
            var T = rig.torso;
            var jc = Hex(st.jacket);
            var jacket = Lit(jc, 0.12f);
            var jacketDark = Lit(jc * 0.75f, 0.1f);
            var jacketHi = Lit(Hex(st.jacketHi), 0.12f);
            var inner = Lit(Hex(st.inner), 0.08f);
            var button = Lit(new Color(0.3f, 0.28f, 0.22f), 0.4f);
            var cord = Lit(new Color(0.7f, 0.66f, 0.58f), 0.2f);

            // kapusonlu: ensede kapusun, onde iki ip
            Ball(T, new Vector3(0, 0.6f, -0.1f), new Vector3(0.27f, 0.15f, 0.15f), inner, "Hood");
            Box(T, new Vector3(0, 0.6f, 0.04f), new Vector3(0.16f, 0.05f, 0.1f), inner, null, "HoodNeck");
            foreach (int s in new[] { -1, 1 })
                Box(T, new Vector3(s * 0.03f, 0.46f, 0.108f), new Vector3(0.008f, 0.15f, 0.008f), cord, Quaternion.Euler(0, 0, s * 4f), "Drawstring");
            // ceket yakasi
            Box(T, new Vector3(0, 0.625f, -0.065f), new Vector3(0.22f, 0.07f, 0.03f), jacket, null, "Collar");
            foreach (int s in new[] { -1, 1 })
            {
                Box(T, new Vector3(s * 0.095f, 0.615f, 0.0f), new Vector3(0.03f, 0.07f, 0.13f), jacket, Quaternion.Euler(0, s * 15f, 0), "CollarSide");
                // kapakli gogus cebi + alt cep
                Box(T, new Vector3(s * 0.13f, 0.39f, 0.127f), new Vector3(0.1f, 0.1f, 0.008f), jacketHi, null, "ChestPocket");
                Box(T, new Vector3(s * 0.13f, 0.445f, 0.131f), new Vector3(0.106f, 0.032f, 0.01f), jacketDark, null, "PocketFlap");
                Ball(T, new Vector3(s * 0.13f, 0.435f, 0.137f), Vector3.one * 0.012f, button, "Button");
                Box(T, new Vector3(s * 0.135f, 0.1f, 0.127f), new Vector3(0.11f, 0.11f, 0.008f), jacketHi, null, "HipPocket");
                Box(T, new Vector3(s * 0.135f, 0.16f, 0.131f), new Vector3(0.114f, 0.028f, 0.01f), jacketDark, null, "PocketFlap");
                // omuz apoleti
                Box(T, new Vector3(s * 0.17f, 0.6f, -0.01f), new Vector3(0.1f, 0.012f, 0.05f), jacketDark, null, "Epaulet");
            }
            // ic tisortte ve ceket onunde kan
            int stains = r.Next(2, 5);
            for (int i = 0; i < stains; i++)
            {
                bool onInner = r.NextDouble() < 0.6;
                float x = onInner ? F(r, -0.035f, 0.035f) : F(r, -0.19f, 0.19f);
                Box(T, new Vector3(x, F(r, 0.05f, 0.5f), onInner ? 0.103f : 0.128f), new Vector3(F(r, 0.025f, 0.07f), F(r, 0.03f, 0.1f), 0.004f),
                    r.NextDouble() < 0.5 ? blood : flesh, Quaternion.Euler(0, 0, F(r, -30f, 30f)), "Stain");
            }
            // yirtik etek: ceketten ve ic tisortten sarkan parcalar
            int rags = r.Next(4, 8);
            for (int i = 0; i < rags; i++)
            {
                bool front = r.NextDouble() < 0.6;
                float x = F(r, -0.2f, 0.2f);
                float h = F(r, 0.05f, 0.12f);
                var m = Mathf.Abs(x) < 0.06f && front ? inner : jacket;
                Box(T, new Vector3(x, -0.03f - h / 2, front ? 0.1f : -0.1f), new Vector3(F(r, 0.025f, 0.05f), h, 0.008f), m, Quaternion.Euler(0, 0, F(r, -15f, 15f)), "Rag");
            }
            if (r.NextDouble() < 0.35)   // boyunda isirik
            {
                float s = r.NextDouble() < 0.5 ? -1f : 1f;
                Ball(T, new Vector3(s * 0.04f, 0.65f, 0.025f), new Vector3(0.04f, 0.05f, 0.03f), flesh, "Bite");
                Box(T, new Vector3(s * 0.035f, 0.57f, 0.1f), new Vector3(0.025f, 0.08f, 0.005f), blood, null, "BiteBlood");
            }

            // kollar: yirtik kol (deri ve yara gorunur), sarkan kol ucu parcalari
            int tornArm = r.Next(3);   // 0 sol, 1 sag, 2 ikisi
            foreach (var arm in new[] { rig.armL, rig.armR })
            {
                float s = arm == rig.armL ? -1f : 1f;
                bool torn = tornArm == 2 || (tornArm == 0) == (s < 0);
                if (torn)
                {
                    float y = F(r, -0.25f, -0.1f);
                    Box(arm, new Vector3(s * 0.079f, y, 0), new Vector3(0.006f, 0.12f, 0.1f), skin, null, "TornSkin");
                    Box(arm, new Vector3(s * 0.081f, y, 0.005f), new Vector3(0.006f, 0.07f, 0.06f), flesh, null, "ArmWound");
                    Box(arm, new Vector3(s * 0.082f, y - 0.03f, 0.01f), new Vector3(0.006f, 0.05f, 0.03f), blood, null, "ArmBlood");
                    for (int k = 0; k < 3; k++)
                        Box(arm, new Vector3(s * 0.078f, y + 0.065f, F(r, -0.05f, 0.05f)), new Vector3(0.008f, 0.03f, 0.025f), jacket, Quaternion.Euler(F(r, -20f, 20f), 0, 0), "SleeveRag");
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = F(r, 0f, Mathf.PI * 2f);
                    Box(arm, new Vector3(s * 0.012f + Mathf.Cos(a) * 0.055f, -0.6f, 0.01f + Mathf.Sin(a) * 0.055f), new Vector3(0.025f, F(r, 0.04f, 0.08f), 0.008f), jacket,
                        Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, F(r, -15f, 15f)), "CuffRag");
                }
            }
        }

        // ------------------------------------------------------------------ bacaklar

        static void Legs(CharacterBuilder.Rig rig, CharacterBuilder.Style st, System.Random r, Material skin, Material blood)
        {
            var pc = Hex(st.pants);
            var pantsHi = Lit(pc * 1.1f, 0.12f);
            var pantsDark = Lit(pc * 0.75f, 0.1f);
            var mud = Lit(new Color(0.36f, 0.3f, 0.22f), 0.1f);
            var boot = Lit(Hex(st.shoe), 0.35f);
            var lace = Lit(new Color(0.55f, 0.5f, 0.42f), 0.2f);
            var sole = Lit(new Color(0.12f, 0.11f, 0.1f), 0.2f);
            foreach (var pair in new[] { (rig.legL, rig.kneeL, -1f), (rig.legR, rig.kneeR, 1f) })
            {
                var (leg, knee, s) = pair;
                // kargo cebi (uyluk yaninda) + kapak
                Box(leg, new Vector3(s * 0.09f, -0.3f, 0.005f), new Vector3(0.022f, 0.13f, 0.12f), pantsHi, null, "CargoPocket");
                Box(leg, new Vector3(s * 0.092f, -0.235f, 0.005f), new Vector3(0.026f, 0.03f, 0.125f), pantsDark, null, "CargoFlap");
                // camur
                if (r.NextDouble() < 0.6)
                    Box(leg, new Vector3(F(r, -0.05f, 0.05f), F(r, -0.4f, -0.1f), 0.097f), new Vector3(F(r, 0.04f, 0.08f), F(r, 0.04f, 0.1f), 0.004f), mud, null, "Mud");
                // dizde yirtik
                if (r.NextDouble() < 0.45)
                {
                    Box(knee, new Vector3(0, 0.0f, 0.087f), new Vector3(0.08f, 0.055f, 0.006f), skin, null, "KneeRip");
                    if (r.NextDouble() < 0.6) Box(knee, new Vector3(0.01f, -0.005f, 0.09f), new Vector3(0.04f, 0.03f, 0.005f), blood, null, "KneeBlood");
                }
                // bot: konc + bagcik
                Box(knee, new Vector3(0, -0.33f, 0.0f), new Vector3(0.165f, 0.16f, 0.18f), boot, null, "BootShaft");
                for (int i = 0; i < 4; i++)
                    Box(knee, new Vector3(0, -0.27f - i * 0.04f, 0.092f), new Vector3(0.06f, 0.008f, 0.006f), lace, Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * 15f), "Lace");
                Box(knee, new Vector3(0, -0.252f, 0.0f), new Vector3(0.17f, 0.02f, 0.185f), pantsDark, null, "PantsHem");
                foreach (Transform c in knee) if (c.name == "Sole") c.GetComponent<Renderer>().sharedMaterial = sole;
            }
        }

        // ------------------------------------------------------------------ elde paslı demir

        static void Rebar(Transform arm, System.Random r)
        {
            var rust = B.Lit(new Color(0.4f, 0.26f, 0.17f), 0.3f, 0.3f);
            var rustDark = B.Lit(new Color(0.28f, 0.18f, 0.12f), 0.3f, 0.3f);
            var dir = Quaternion.Euler(70f, 0, 0) * Vector3.up;
            var grip = new Vector3(0.012f, -0.66f, 0.03f);
            float len = F(r, 0.6f, 0.8f);
            var bar = B.Cyl(arm, grip + dir * (len * 0.5f - 0.1f), 0.014f, len, rust, false, Quaternion.Euler(70f, 0, 0), "Rebar", false);
            for (int i = 0; i < 6; i++)
                B.Cyl(arm, grip + dir * (-0.08f + i * len / 6f), 0.017f, 0.01f, rustDark, false, Quaternion.Euler(70f, 0, 0), "RebarRib", false);
        }

        // ------------------------------------------------------------------ mesh birlestirme

        /// <summary>Bir eklemin dogrudan cocugu olan (eklem olmayan) parcalari malzemeye gore tek mesh'te toplar.</summary>
        static void Merge(Transform pivot)
        {
            if (!pivot) return;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var parts = new List<GameObject>();
            var toLocal = pivot.worldToLocalMatrix;
            foreach (Transform c in pivot)
            {
                var mf = c.GetComponent<MeshFilter>(); var mr = c.GetComponent<MeshRenderer>();
                if (!mf || !mr || !mf.sharedMesh || c.childCount > 0 || c.GetComponent<Collider>()) continue;
                var m = mr.sharedMaterial;
                if (!groups.TryGetValue(m, out var list)) groups[m] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = toLocal * c.localToWorldMatrix });
                parts.Add(c.gameObject);
            }
            if (parts.Count < 4) return;
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = "ZombiePart" };
                if (kv.Value.Count * 600 > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject("Merged", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(pivot, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var rend = go.GetComponent<MeshRenderer>();
                rend.sharedMaterial = kv.Key;
                rend.shadowCastingMode = ShadowCastingMode.On;
                go.AddComponent<OwnedMesh>().mesh = mesh;   // zombi silinince mesh de silinsin (bellek sizmasin)
            }
            foreach (var p in parts) { p.transform.SetParent(null); Object.Destroy(p); }
        }
    }
}

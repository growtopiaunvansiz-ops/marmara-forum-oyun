using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// The player's character (from the design brief): early-20s man, swept-back dark hair, mustache + soul patch +
    /// thin chinstrap beard, open black leather biker jacket with quilted shoulders and silver zips, black crew-neck tee.
    /// Built from primitives in the same style as the rest of the scene; limbs are pivots so they can be animated.
    /// </summary>
    public static class CharacterBuilder
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public class Rig
        {
            public Transform root, legL, legR, kneeL, kneeR, armL, armR, head, torso;
            /// <summary>Kisa bacak nedeniyle govdenin ne kadar asagida durdugu (m).</summary>
            public float legDrop;
        }

        public enum Outfit { Biker, Hoodie, Suit, Puffer, Polo, Jersey, Tee, Sweater, FieldJacket }   // FieldJacket: zombilerin acik saha ceketi (ZombieLook)
        public enum Facial { None, Chinstrap, FullBeard }

        public class Style
        {
            public string name, desc;
            public string hair, skin, eye, jacket, jacketHi, inner, pants, shoe, trim;
            public Outfit outfit; public Facial facial; public bool longHair;
            /// <summary>Resources/Faces altindaki fotograftan uretilmis 3D yuz (mesh .txt + doku .png). Bos ise ilkel yuz.</summary>
            public string face;
            /// <summary>Govde genisligi: 1 = normal, &gt;1 = kilolu (gobek, kalin kol/bacak, genis kafa).</summary>
            public float girth = 1f;
            /// <summary>Kilolu govdede one cikan gobek olmasin (govde yine genis kalir).</summary>
            public bool noBelly;
            /// <summary>Bacak boyu carpani (1 = normal, &lt;1 = daha kisa boy).</summary>
            public float legs = 1f;
            /// <summary>Boyun uzunlugu carpani (1 = normal, &lt;1 = daha kisa boyun).</summary>
            public float neck = 1f;
            /// <summary>Bere rengi (hex). Bos ise bere yok, sac gorunur.</summary>
            public string hat;
            /// <summary>Boyunda gumus zincir kolye.</summary>
            public bool chain;
            /// <summary>Basta beyaz oyuncu kulakligi (mikrofonlu).</summary>
            public bool headset;
        }

        public static readonly Style[] Presets =
        {
            new Style { name = "Melih Efe Peker", desc = "Bordo örgü kazak, beyaz oyuncu kulaklığı, gri kot, bıyık ve keçi sakal",
                face = "MelihEfePeker", headset = true,
                hair = "#261E18", skin = "#D29B7C", eye = "#4A3320", jacket = "#5A1E22", jacketHi = "#4A181C", inner = "#5A1E22",
                pants = "#5A5E66", shoe = "#EDEDED", trim = "#EDEDED", outfit = Outfit.Sweater, facial = Facial.None },
            new Style { name = "Enes Gül", desc = "Siyah deri motorcu ceketi, siyah tişört, bıyık ve ince sakal, şişko",
                face = "EnesGul", girth = 1.45f, noBelly = true, legs = 0.88f, neck = 0.4f,
                hair = "#2A1E18", skin = "#E0A088", eye = "#5C4328", jacket = "#141414", jacketHi = "#262626", inner = "#141414",
                pants = "#22262E", shoe = "#141212", trim = "#A8A9AD", outfit = Outfit.Biker, facial = Facial.Chinstrap },
            new Style { name = "Kayra Sağlam", desc = "Bordo kapüşonlu, gözlüklü, iri yapılı",
                face = "KayraSaglam", girth = 1.35f, legs = 0.85f, neck = 0.4f,
                hair = "#241A14", skin = "#C89E82", eye = "#3E6B4A", jacket = "#6E1E2A", jacketHi = "#82283A", inner = "#6E1E2A",
                pants = "#2C3A55", shoe = "#141212", trim = "#F2F2F2", outfit = Outfit.Hoodie, facial = Facial.Chinstrap },
            new Style { name = "Aybars Emir Arabul", desc = "Antrasit takım elbise, beyaz gömlek, siyah kravat",
                hair = "#101010", skin = "#E0B092", eye = "#2A1D12", jacket = "#34363C", jacketHi = "#41444B", inner = "#F4F4F2",
                pants = "#34363C", shoe = "#101010", trim = "#141414", outfit = Outfit.Suit, facial = Facial.FullBeard },
            new Style { name = "Furkan İncel", desc = "Beyaz tişört, gümüş zincir, gözlüklü, bıyıklı, koyu kot",
                face = "FurkanIncel",
                hair = "#191513", skin = "#E4B9A4", eye = "#2A1D12", jacket = "#F4F4F2", jacketHi = "#FAFAF8", inner = "#F4F4F2",
                pants = "#2B3445", shoe = "#E8E8E8", trim = "#C8CACE", outfit = Outfit.Tee, facial = Facial.None, chain = true },
            new Style { name = "Emir Varlı", desc = "Kahverengi polo triko, siyah pantolon, beyaz spor ayakkabı",
                face = "EmirVarli",
                hair = "#15100D", skin = "#AF7B66", eye = "#3B2A1C", jacket = "#3A2A24", jacketHi = "#45332C", inner = "#3A2A24",
                pants = "#141416", shoe = "#E6E4DF", trim = "#8A8A88", outfit = Outfit.Polo, facial = Facial.Chinstrap },
            new Style { name = "Utku Kaya", desc = "Kahverengi süet ceket, beyaz tişört, açık kumral saç",
                hair = "#8A6239", skin = "#F2CDB4", eye = "#4A6A8A", jacket = "#7A4A2A", jacketHi = "#8C5834", inner = "#F4F1EA",
                pants = "#3E5A80", shoe = "#5A3A22", trim = "#C9A66B", outfit = Outfit.Biker, facial = Facial.None },
            new Style { name = "Ata Güler", desc = "Bej kapitone mont, siyah tişört, siyah pantolon, siyah bere, gözlüklü",
                face = "AtaGuler", hat = "#1C1F26",
                hair = "#1A1412", skin = "#B8948A", eye = "#3B2A1C", jacket = "#B8916A", jacketHi = "#A7825D", inner = "#151515",
                pants = "#141416", shoe = "#121212", trim = "#262B38", outfit = Outfit.Puffer, facial = Facial.Chinstrap },
            new Style { name = "Burak Uğur", desc = "Beyaz-altın çizgili forma, koyu kot, kumral dağınık saç",
                face = "BurakUgur",
                hair = "#4A3222", skin = "#A87562", eye = "#2A1D12", jacket = "#F5F3EC", jacketHi = "#FAFAF8", inner = "#F5F3EC",
                pants = "#2B3445", shoe = "#E8E8E8", trim = "#B08C3E", outfit = Outfit.Jersey, facial = Facial.None },
        };

        public static Rig Build(Transform parent) => Build(parent, Presets[DefaultIndex]);
        public const int DefaultIndex = 5;   // Emir Varlı

        static string H(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        /// <summary>Bir pivotun dogrudan cocuklarini (konum + olcek) x/z ekseninde genisletir.</summary>
        static void Widen(Transform t, float sx, float sz)
        {
            foreach (Transform c in t)
            {
                var p = c.localPosition; p.x *= sx; p.z *= sz; c.localPosition = p;
                var s = c.localScale; s.x *= sx; s.z *= sz; c.localScale = s;
            }
        }
        static Color Pick(System.Random r, params string[] hex) => Hex(hex[r.Next(hex.Length)]);

        /// <summary>A random everyday outfit for park visitors.</summary>
        public static Style RandomStyle(System.Random r, bool female)
        {
            var jacket = Pick(r, "#2E4A7A", "#7A2E3A", "#3F5E3A", "#C9A66B", "#5A5A5E", "#E0DCD2", "#8A4FA0", "#1F1F22", "#B5452B");
            return new Style
            {
                name = "NPC",
                hair = H(Pick(r, "#1E1613", "#3B2618", "#5C3A21", "#8A6239", "#2A2A2A", female ? "#B08850" : "#4A4A4A")),
                skin = H(Pick(r, "#F0C8AE", "#E5B89B", "#D9A788", "#C99272", "#A8724F")),
                eye = "#3B2A1C",
                jacket = H(jacket), jacketHi = H(Color.Lerp(jacket, Color.white, 0.12f)),
                inner = H(Pick(r, "#F4F1EA", "#141414", "#D8D2C0", "#9DB4C8")),
                pants = H(Pick(r, "#29303F", "#4F6A8F", "#1F1F24", "#6B5B45", "#3A3A40")),
                shoe = H(Pick(r, "#141212", "#E8E8E8", "#5A3A22")), trim = "#C8C8C8",
                outfit = r.NextDouble() < 0.5 ? Outfit.Hoodie : Outfit.Suit,
                facial = female ? Facial.None : (Facial)r.Next(3),
                longHair = female,
            };
        }

        /// <summary>Poses a rig as if seated on a bench whose seat top is at local y = seatY.</summary>
        public static void Sit(Rig rig, float seatY, System.Random r)
        {
            rig.root.localPosition += new Vector3(0, seatY - 0.88f + rig.legDrop, 0.05f);
            rig.legL.localRotation = rig.legR.localRotation = Quaternion.Euler(-90f, 0, 0);
            rig.kneeL.localRotation = rig.kneeR.localRotation = Quaternion.Euler(90f, 0, 0);
            if (r.NextDouble() < 0.4) { rig.legL.localRotation = Quaternion.Euler(-95f, 8f, 0); rig.kneeL.localRotation = Quaternion.Euler(70f, 0, 0); }
            rig.armL.localRotation = Quaternion.Euler(-45f, 0, -8f);
            rig.armR.localRotation = Quaternion.Euler(-45f, 0, 8f);
            rig.head.localRotation = Quaternion.Euler((float)r.NextDouble() * 10f, ((float)r.NextDouble() - 0.5f) * 50f, 0);
        }

        public static Rig Build(Transform parent, Style st)
        {
            bool biker = st.outfit == Outfit.Biker, hoodie = st.outfit == Outfit.Hoodie, suit = st.outfit == Outfit.Suit, puffer = st.outfit == Outfit.Puffer, polo = st.outfit == Outfit.Polo, jersey = st.outfit == Outfit.Jersey, tshirt = st.outfit == Outfit.Tee, sweater = st.outfit == Outfit.Sweater;
            var hair = B.Lit(Hex(st.hair), 0.25f);
            var skin = B.Lit(Hex(st.skin), 0.35f);
            var eye = B.Lit(Hex(st.eye), 0.6f);
            var white = B.Lit(new Color(0.95f, 0.94f, 0.92f), 0.5f);
            var leather = B.Lit(Hex(st.jacket), biker ? 0.62f : puffer ? 0.32f : 0.12f, biker ? 0.05f : 0f);
            Material jerseyFront = null, jerseySleeve = null;
            if (st.outfit == Outfit.Jersey)
            {
                // forma dokulari: Assets/Resources/Outfits (cizgili kumas + on baski)
                var stripes = Resources.Load<Texture2D>("Outfits/JerseyStripes");
                var frontTex = Resources.Load<Texture2D>("Outfits/JerseyFront");
                leather = B.Lit(Color.white, 0.2f, 0f, stripes, new Vector2(4.5f, 1f));
                jerseyFront = B.Lit(Color.white, 0.2f, 0f, frontTex);
                jerseySleeve = B.Lit(Color.white, 0.2f, 0f, stripes, new Vector2(1.5f, 1f));   // dar kolda daha seyrek cizgi
            }
            var leatherHi = B.Lit(Hex(st.jacketHi), biker ? 0.7f : 0.15f, biker ? 0.05f : 0f);
            var tee = B.Lit(Hex(st.inner), 0.08f);
            var silver = biker ? B.Lit(Hex(st.trim), 0.8f, 0.9f) : B.Lit(Hex(st.trim), 0.3f);
            var jeans = B.Lit(Hex(st.pants), 0.15f);
            var shoe = B.Lit(Hex(st.shoe), 0.5f);
            var lip = B.Lit(new Color(0.78f, 0.52f, 0.46f), 0.4f);

            var r = new Rig();
            float legLen = 0.93f * st.legs, drop = 0.93f - legLen;
            r.legDrop = drop;
            r.root = new GameObject("PlayerAvatar").transform;
            r.root.SetParent(parent, false);

            Transform Pivot(string n, Transform p, Vector3 pos)
            {
                var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = pos; return t;
            }

            // ---- legs (dark jeans, black shoes)
            float g = Mathf.Max(1f, st.girth), gl = 1f + (g - 1f) * 0.6f;   // govde / bacak kalinlik carpani
            foreach (int side in new[] { -1, 1 })
            {
                var leg = Pivot(side < 0 ? "LegL" : "LegR", r.root, new Vector3(side * 0.105f * gl, legLen, 0));
                leg.localScale = new Vector3(1f, st.legs, 1f);   // kisa bacak (ayakkabi dahil hafifce basik)
                B.Box(leg, new Vector3(0, -0.24f, 0), new Vector3(0.17f * gl, 0.5f, 0.19f * gl), jeans, false, null, "Thigh");
                var knee = Pivot("Knee", leg, new Vector3(0, -0.47f, 0));
                B.Box(knee, new Vector3(0, -0.19f, 0), new Vector3(0.15f * gl, 0.42f, 0.16f * gl), jeans, false, null, "Shin");
                B.Box(knee, new Vector3(0, -0.41f, 0.04f), new Vector3(0.13f, 0.1f, 0.29f), shoe, false, null, "Shoe");
                B.Box(knee, new Vector3(0, -0.455f, 0.04f), new Vector3(0.135f, 0.02f, 0.295f), white, false, null, "Sole", false);
                if (side < 0) { r.legL = leg; r.kneeL = knee; } else { r.legR = leg; r.kneeR = knee; }
            }
            B.Box(r.root, new Vector3(0, 0.95f - drop, 0), new Vector3(0.38f * gl, 0.14f, 0.21f * g), jeans, false, null, "Hips");
            B.Box(r.root, new Vector3(0, 1.0f - drop, 0), new Vector3(0.385f * gl, 0.035f, 0.215f * g), shoe, false, null, "Belt", false);

            // ---- torso: black tee showing between the open jacket fronts
            r.torso = Pivot("Torso", r.root, new Vector3(0, 1.0f - drop, 0));
            var T = r.torso;
            B.Box(T, new Vector3(0, 0.27f, 0), new Vector3(0.36f, 0.52f, 0.2f), tee, false, null, "Tee");
            B.Box(T, new Vector3(0, 0.535f, 0.055f), new Vector3(0.11f, 0.02f, 0.06f), tee, false, null, "CrewNeck", false);
            // jacket: back + two open front panels, slightly longer than the tee
            B.Box(T, new Vector3(0, 0.27f, -0.075f), new Vector3(0.42f, 0.6f, 0.08f), leather, false, null, "JacketBack");
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.13f;
                if (hoodie || polo || jersey || tshirt || sweater) B.Box(T, new Vector3(x * 0.8f, 0.26f, 0.045f), new Vector3(0.21f, 0.6f, 0.16f), leather, false, null, hoodie ? "HoodieFront" : "PoloFront");
                else B.Box(T, new Vector3(x, 0.26f, 0.045f), new Vector3(0.16f, 0.6f, 0.16f), leather, false, Quaternion.Euler(0, side * -6f, 0), "JacketFront");
                B.Box(T, new Vector3(side * 0.205f, 0.27f, -0.01f), new Vector3(0.03f, 0.6f, 0.2f), leather, false, null, "JacketSide");
                if (!biker) { if (suit) B.Box(T, new Vector3(side * 0.085f, 0.42f, 0.12f), new Vector3(0.06f, 0.22f, 0.02f), leatherHi, false, Quaternion.Euler(0, 0, side * 22f), "SuitLapel", false); continue; }
                // silver front zip along the open edge
                B.Box(T, new Vector3(side * 0.058f, 0.26f, 0.128f), new Vector3(0.012f, 0.56f, 0.012f), silver, false, null, "FrontZip", false);
                // wide lapel folds
                B.Box(T, new Vector3(side * 0.085f, 0.46f, 0.12f), new Vector3(0.07f, 0.16f, 0.02f), leatherHi, false, Quaternion.Euler(0, 0, side * 18f), "Lapel", false);
                // quilted / ribbed shoulder panels
                for (int i = 0; i < 4; i++)
                    B.Box(T, new Vector3(side * 0.16f, 0.585f, -0.07f + i * 0.045f), new Vector3(0.13f, 0.025f, 0.03f), leatherHi, false, null, "ShoulderRib", false);
                // hem band
                B.Box(T, new Vector3(x, -0.02f, 0.045f), new Vector3(0.165f, 0.05f, 0.165f), leatherHi, false, null, "Hem", false);
            }
            B.Box(T, new Vector3(0, 0.575f, -0.01f), new Vector3(0.44f, 0.05f, 0.21f), leather, false, null, "Shoulders");
            if (hoodie)
            {
                // kangaroo pocket, hood lying on the back, white drawstrings
                B.Box(T, new Vector3(0, 0.1f, 0.128f), new Vector3(0.26f, 0.15f, 0.012f), leatherHi, false, null, "Pocket", false);
                B.Sphere(T, new Vector3(0, 0.6f, -0.1f), new Vector3(0.26f, 0.14f, 0.14f), leather, false, "Hood");
                foreach (int side in new[] { -1, 1 })
                    B.Box(T, new Vector3(side * 0.04f, 0.46f, 0.13f), new Vector3(0.01f, 0.16f, 0.01f), silver, false, null, "Drawstring", false);
            }
            if (suit)
            {
                B.Box(T, new Vector3(0, 0.34f, 0.106f), new Vector3(0.045f, 0.36f, 0.012f), silver, false, null, "Tie", false);
                B.Box(T, new Vector3(0, 0.52f, 0.108f), new Vector3(0.05f, 0.04f, 0.016f), silver, false, null, "TieKnot", false);
                foreach (int side in new[] { -1, 1 })
                    B.Box(T, new Vector3(side * 0.04f, 0.55f, 0.1f), new Vector3(0.06f, 0.04f, 0.012f), tee, false, Quaternion.Euler(0, 0, side * 30f), "ShirtCollar", false);
            }
            if (polo)
            {
                // uzun kollu polo triko: kapali on, sivri polo yakasi, kisa dugmeli pat, ince rib etek
                foreach (int side in new[] { -1, 1 })
                    B.Box(T, new Vector3(side * 0.05f, 0.57f, 0.095f), new Vector3(0.085f, 0.05f, 0.012f), leatherHi, false, Quaternion.Euler(-15f, 0, side * 28f), "PoloCollar", false);
                B.Box(T, new Vector3(0, 0.6f, -0.02f), new Vector3(0.2f, 0.04f, 0.14f), leatherHi, false, null, "PoloCollarBack", false);
                B.Box(T, new Vector3(0, 0.48f, 0.127f), new Vector3(0.035f, 0.13f, 0.006f), leatherHi, false, null, "Placket", false);
                for (int i = 0; i < 2; i++)
                    B.Sphere(T, new Vector3(0, 0.51f - i * 0.055f, 0.131f), Vector3.one * 0.011f, silver, false, "Button", false);
                B.Box(T, new Vector3(0, -0.015f, 0.0f), new Vector3(0.425f, 0.04f, 0.27f), leatherHi, false, null, "RibHem", false);
            }
            if (jersey)
            {
                // futbol formasi: on yuz tek parca baski (cizgiler + V yaka + gogus yazisi + arma), beyaz polo yakasi
                var front = B.Quad(T, new Vector3(0, 0.26f, 0.1265f), Vector3.forward, new Vector2(0.418f, 0.6f), jerseyFront, "JerseyFront");
                front.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                foreach (int side in new[] { -1, 1 })
                    B.Box(T, new Vector3(side * 0.06f, 0.575f, 0.09f), new Vector3(0.09f, 0.045f, 0.014f), leatherHi, false, Quaternion.Euler(-20f, side * -12f, side * 24f), "JerseyCollar", false);
                B.Box(T, new Vector3(0, 0.6f, -0.03f), new Vector3(0.22f, 0.045f, 0.13f), leatherHi, false, null, "JerseyCollarBack", false);
                B.Box(T, new Vector3(0, -0.015f, 0.0f), new Vector3(0.425f, 0.035f, 0.265f), leather, false, null, "JerseyHem", false);
            }
            if (tshirt)
            {
                // duz kisa kollu tisort: bisiklet yaka, ince etek
                B.Box(T, new Vector3(0, 0.585f, 0.02f), new Vector3(0.17f, 0.035f, 0.16f), leatherHi, false, null, "TeeCollar", false);
                B.Box(T, new Vector3(0, -0.015f, 0.0f), new Vector3(0.425f, 0.03f, 0.265f), leather, false, null, "TeeHem", false);
            }
            if (sweater)
            {
                // orgu kazak: bisiklet yaka (rib), etekte kalin rib bant, govdede ince dikey orgu cizgileri
                B.Box(T, new Vector3(0, 0.59f, 0.02f), new Vector3(0.18f, 0.045f, 0.165f), leatherHi, false, null, "SweaterCollar", false);
                B.Box(T, new Vector3(0, -0.02f, 0.0f), new Vector3(0.43f, 0.06f, 0.27f), leatherHi, false, null, "SweaterHem", false);
                for (int i = -3; i <= 3; i++)
                    B.Box(T, new Vector3(i * 0.05f, 0.27f, 0.1275f), new Vector3(0.008f, 0.5f, 0.004f), leatherHi, false, null, "KnitRib", false);
            }
            if (st.chain)
            {
                // gumus zincir: boynun iki yanindan gogse inen U
                var chainM = B.Lit(Hex(st.trim), 0.85f, 0.95f);
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f, ang = Mathf.Lerp(-1f, 1f, t);
                    var cp = new Vector3(ang * 0.075f, 0.42f + 0.17f * ang * ang, 0.127f - 0.03f * ang * ang);
                    B.Sphere(T, cp, Vector3.one * 0.011f, chainM, false, "Chain", false);
                }
            }
            if (puffer)
            {
                // kapitone mont: on paneller ve sirtta yatay dikis cizgileri, koyu katlanmis yaka, kalin etek bandi
                foreach (int side in new[] { -1, 1 })
                {
                    var rot = Quaternion.Euler(0, side * -6f, 0);
                    for (int i = 0; i < 6; i++)
                        B.Box(T, new Vector3(side * 0.13f, 0.03f + i * 0.1f, 0.126f), new Vector3(0.155f, 0.012f, 0.008f), leatherHi, false, rot, "QuiltLine", false);
                    B.Box(T, new Vector3(side * 0.13f, -0.02f, 0.045f), new Vector3(0.17f, 0.05f, 0.17f), leather, false, rot, "Hem", false);
                    B.Box(T, new Vector3(side * 0.085f, 0.6f, 0.01f), new Vector3(0.05f, 0.06f, 0.13f), silver, false, Quaternion.Euler(0, side * 15f, side * -10f), "CollarSide");
                }
                for (int i = 0; i < 6; i++)
                    B.Box(T, new Vector3(0, 0.03f + i * 0.1f, -0.116f), new Vector3(0.4f, 0.012f, 0.008f), leatherHi, false, null, "QuiltLineBack", false);
                B.Box(T, new Vector3(0, 0.615f, -0.065f), new Vector3(0.24f, 0.06f, 0.05f), silver, false, null, "CollarBack");
            }
            if (biker)
            {
            // diagonal zipped chest pocket on the wearer's left (-x) side
            B.Box(T, new Vector3(-0.14f, 0.36f, 0.127f), new Vector3(0.12f, 0.012f, 0.01f), silver, false, Quaternion.Euler(0, 0, -25f), "PocketZip", false);
            B.Box(T, new Vector3(-0.19f, 0.335f, 0.13f), new Vector3(0.012f, 0.03f, 0.008f), silver, false, null, "PocketPull", false);
            // stand-up collar with a silver snap
            B.Box(T, new Vector3(0, 0.62f, -0.06f), new Vector3(0.2f, 0.07f, 0.03f), leather, false, null, "CollarBack");
            foreach (int side in new[] { -1, 1 })
                B.Box(T, new Vector3(side * 0.085f, 0.615f, 0.0f), new Vector3(0.03f, 0.07f, 0.12f), leather, false, Quaternion.Euler(0, side * 15f, 0), "CollarSide");
            B.Sphere(T, new Vector3(0.1f, 0.6f, 0.06f), Vector3.one * 0.016f, silver, false, "CollarSnap", false);
            }

            if (g > 1f)
            {
                // kilolu govde: tum govde parcalarini yana ve derinlemesine genislet, one dogru bir gobek ekle
                Widen(T, g, g);
                if (!st.noBelly) B.Sphere(T, new Vector3(0, 0.17f, 0.07f * g), new Vector3(0.4f * g, 0.5f, 0.2f * g), leather, false, "Belly");
                if (hoodie && !st.noBelly) B.Box(T, new Vector3(0, 0.1f, 0.07f * g + 0.1f * g * 0.96f + 0.006f), new Vector3(0.28f, 0.13f, 0.012f), leatherHi, false, Quaternion.Euler(-8f, 0, 0), "BellyPocket", false);
            }
            float armX = 0.25f + 0.21f * (g - 1f), arm2 = (1f + (g - 1f) * 0.7f) * (puffer ? 1.12f : 1f);   // mont kollari daha dolgun

            // ---- arms (leather sleeves, zipped cuffs)
            foreach (int side in new[] { -1, 1 })
            {
                var arm = Pivot(side < 0 ? "ArmL" : "ArmR", T, new Vector3(side * armX, 0.56f, 0));
                B.Box(arm, new Vector3(side * 0.01f, -0.16f, 0), new Vector3(0.13f * arm2, 0.34f, 0.14f * arm2), jersey ? jerseySleeve : leather, false, null, "UpperSleeve");
                bool shortSleeve = jersey || tshirt;
                // formada kisa kol: on kol ciplak (ten), kol ucunda altin seritli band
                B.Box(arm, new Vector3(side * 0.012f, -0.45f, 0.01f), new Vector3((shortSleeve ? 0.085f : 0.115f) * arm2, 0.28f, (shortSleeve ? 0.09f : 0.12f) * arm2), shortSleeve ? skin : leather, false, null, shortSleeve ? "Forearm" : "LowerSleeve");
                B.Box(arm, new Vector3(side * 0.012f, -0.32f, 0.01f), new Vector3(0.12f, 0.02f, 0.125f), jersey ? silver : leatherHi, false, null, shortSleeve ? "SleeveCuff" : "ElbowRib", false);
                if (biker) B.Box(arm, new Vector3(side * (0.012f + 0.058f), -0.52f, 0.01f), new Vector3(0.008f, 0.1f, 0.01f), silver, false, null, "CuffZip", false);
                if (puffer)
                    foreach (float yy in new[] { -0.08f, -0.2f, -0.42f, -0.52f })
                        B.Box(arm, new Vector3(side * 0.011f, yy, 0.005f), new Vector3(0.132f * arm2, 0.012f, 0.142f * arm2), leatherHi, false, null, "SleeveQuilt", false);
                B.Sphere(arm, new Vector3(side * 0.012f, -0.64f, 0.015f), new Vector3(0.085f, 0.11f, 0.06f), skin, false, "Hand");
                if (side < 0) r.armL = arm; else r.armR = arm;
            }

            // ---- neck + head
            // fotograftan uretilmis tam kafa varsa (maske degil, butun kafa tek mesh): kafa daha asagida durur,
            // cene yakaya yakin; boyun kafanin icinde kalir ve disaridan kisa gorunur
            var faceMesh = FaceMesh.Get(st.face);
            bool realFace = faceMesh != null;
            float neckLen = 0.1f * st.neck;   // boyun 0.61'den baslar
            B.Cyl(T, new Vector3(0, 0.61f + neckLen / 2f, 0), 0.05f * (1f + (g - 1f) * 0.8f), neckLen, skin, false, null, "Neck");
            r.head = Pivot("Head", T, new Vector3(0, 0.61f + neckLen * (realFace ? 0.5f : 1f), 0));
            var Hd = r.head;
            if (realFace)
            {
                var fgo = new GameObject("PhotoHead", typeof(MeshFilter), typeof(MeshRenderer));
                fgo.transform.SetParent(Hd, false);
                fgo.GetComponent<MeshFilter>().sharedMesh = faceMesh;
                fgo.GetComponent<MeshRenderer>().sharedMaterial = FaceMesh.Material(st.face);
            }
            else
            {
            B.Sphere(Hd, new Vector3(0, 0.12f, 0), new Vector3(0.18f, 0.245f, 0.21f), skin, false, "Face");
            B.Sphere(Hd, new Vector3(0, 0.035f, 0.02f), new Vector3(0.15f, 0.12f, 0.17f), skin, false, "Jaw");   // soft jawline
            }
            if (g > 1f)
            {
                // dolgun yanaklar / gidi: kafa kuresini hafifce genislet, cenenin altina yumusak bir sisim
                foreach (Transform c in Hd) if (c.name == "Face" || c.name == "Jaw" || c.name == "PhotoHead") { var ls = c.localScale; ls.x *= 1.08f; c.localScale = ls; }
                B.Sphere(Hd, new Vector3(0, -0.02f, 0.02f), new Vector3(0.16f, 0.09f, 0.15f), skin, false, "DoubleChin");
                Hd.localScale = Vector3.one * (1f + (g - 1f) * 0.2f);   // iri yapiya oranli biraz daha buyuk kafa
            }
            float earX = 0.092f * (g > 1f ? 1.08f : 1f);
            foreach (int side in new[] { -1, 1 })
                B.Sphere(Hd, new Vector3(side * earX, 0.12f, -0.005f), new Vector3(0.025f, 0.055f, 0.04f), skin, false, "Ear");
            if (st.headset)
            {
                // beyaz oyuncu kulakligi: kulaklarin ustunde iki kupa (bej yastik), kafanin ustunden gecen bant, sol kupadan agza inen mikrofon
                var shell = B.Lit(new Color(0.94f, 0.93f, 0.9f), 0.45f);
                var pad = B.Lit(new Color(0.78f, 0.68f, 0.52f), 0.1f);
                var dark = B.Lit(new Color(0.1f, 0.1f, 0.11f), 0.3f);
                float cx = earX + 0.03f;
                foreach (int side in new[] { -1, 1 })
                {
                    B.Box(Hd, new Vector3(side * cx, 0.11f, -0.005f), new Vector3(0.035f, 0.09f, 0.08f), shell, false, null, "HeadsetCup", false);
                    B.Box(Hd, new Vector3(side * (cx - 0.02f), 0.11f, -0.005f), new Vector3(0.012f, 0.075f, 0.068f), pad, false, null, "HeadsetPad", false);
                }
                const int N = 12;
                float br = cx + 0.005f, by = 0.13f, bh = 0.135f;
                for (int i = 0; i < N; i++)
                {
                    float a0 = Mathf.PI * i / N, a1 = Mathf.PI * (i + 1) / N;
                    var p0 = new Vector3(Mathf.Cos(a0) * br, by + Mathf.Sin(a0) * bh, -0.01f);
                    var p1 = new Vector3(Mathf.Cos(a1) * br, by + Mathf.Sin(a1) * bh, -0.01f);
                    var d = p1 - p0;
                    B.Box(Hd, (p0 + p1) / 2, new Vector3(0.03f, 0.012f, d.magnitude + 0.004f), shell, false, Quaternion.LookRotation(d, Vector3.forward), "HeadsetBand", false);
                }
                var m0 = new Vector3(-cx, 0.07f, 0.02f); var m1 = new Vector3(-0.045f, 0.0f, 0.105f);
                var md = m1 - m0;
                B.Box(Hd, (m0 + m1) / 2, new Vector3(0.008f, 0.008f, md.magnitude), dark, false, Quaternion.LookRotation(md), "HeadsetMic", false);
                B.Sphere(Hd, m1, new Vector3(0.018f, 0.014f, 0.022f), shell, false, "HeadsetMicTip", false);
            }
            bool beanie = !string.IsNullOrEmpty(st.hat);
            // fotograftan uretilen kafada sac zaten var (sekil + doku): ilkel sac parcalarini ekleme
            bool photoHair = realFace && FaceMesh.HasHair(st.face);
            if (beanie)
            {
                // orme bere: kafanin ustunu orten kubbe + alnin ustunde katlanmis kenar; sacin sadece arkasi/yanlari gorunur
                var knit = B.Lit(Hex(st.hat), 0.08f);
                B.Sphere(Hd, new Vector3(0, 0.215f, -0.008f), new Vector3(0.2f, 0.17f, 0.218f), knit, false, "Beanie");
                B.Sphere(Hd, new Vector3(0, 0.178f, 0.0f), new Vector3(0.205f, 0.06f, 0.218f), knit, false, "BeanieCuff");
            }
            else if (!photoHair)
            {
            // thick, voluminous, swept-back hair with a slight off-centre part, partly over the ears
            B.Sphere(Hd, new Vector3(0, 0.215f, -0.015f), new Vector3(0.2f, 0.12f, 0.235f), hair, false, "HairTop");
            B.Sphere(Hd, new Vector3(0.0f, 0.245f, 0.03f), new Vector3(0.17f, 0.08f, 0.17f), hair, false, "HairVolume");
            }
            if (!photoHair)
            {
            B.Sphere(Hd, new Vector3(0, 0.15f, -0.065f), new Vector3(0.19f, 0.2f, 0.12f), hair, false, "HairBack");
            foreach (int side in new[] { -1, 1 })
                B.Sphere(Hd, new Vector3(side * 0.088f, 0.165f, -0.02f), new Vector3(0.035f, 0.1f, 0.13f), hair, false, "HairSide");
            }
            if (!beanie && !photoHair) B.Box(Hd, new Vector3(0.025f, 0.272f, 0.03f), new Vector3(0.006f, 0.01f, 0.12f), skin, false, null, "Part", false);
            if (st.longHair)
            {
                // long hair falling past the shoulders at the back and framing the face
                B.Sphere(Hd, new Vector3(0, -0.02f, -0.08f), new Vector3(0.22f, 0.36f, 0.1f), hair, false, "HairLong");
                foreach (int side in new[] { -1, 1 })
                    B.Sphere(Hd, new Vector3(side * 0.095f, 0.04f, -0.01f), new Vector3(0.05f, 0.28f, 0.12f), hair, false, "HairLongSide");
            }
            if (realFace) return r;   // kas, goz, burun, dudak ve sakal fotograf dokusunda zaten var
            // thick dark brows, hazel eyes, straight nose, relaxed closed-lip smile
            foreach (int side in new[] { -1, 1 })
            {
                B.Box(Hd, new Vector3(side * 0.04f, 0.168f, 0.1f), new Vector3(0.05f, 0.012f, 0.012f), hair, false, Quaternion.Euler(0, 0, side * -6f), "Brow", false);
                B.Sphere(Hd, new Vector3(side * 0.04f, 0.142f, 0.095f), new Vector3(0.03f, 0.016f, 0.012f), white, false, "EyeWhite", false);
                B.Sphere(Hd, new Vector3(side * 0.04f, 0.142f, 0.101f), new Vector3(0.013f, 0.013f, 0.006f), eye, false, "Iris", false);
            }
            B.Box(Hd, new Vector3(0, 0.11f, 0.108f), new Vector3(0.022f, 0.05f, 0.025f), skin, false, Quaternion.Euler(-12f, 0, 0), "Nose", false);
            B.Box(Hd, new Vector3(0, 0.062f, 0.1f), new Vector3(0.045f, 0.008f, 0.01f), lip, false, null, "Lips", false);
            if (st.facial == Facial.FullBeard)
                B.Sphere(Hd, new Vector3(0, 0.04f, 0.035f), new Vector3(0.165f, 0.11f, 0.15f), hair, false, "Beard");
            if (st.facial != Facial.None)
            {
            // facial hair: trimmed mustache, small soul patch, thin chinstrap tracing the jaw (cheeks clean)
            B.Box(Hd, new Vector3(0, 0.077f, 0.104f), new Vector3(0.058f, 0.012f, 0.012f), hair, false, null, "Mustache", false);
            foreach (int side in new[] { -1, 1 })
                B.Box(Hd, new Vector3(side * 0.03f, 0.071f, 0.101f), new Vector3(0.014f, 0.012f, 0.01f), hair, false, Quaternion.Euler(0, 0, side * 30f), "MustacheTip", false);
            B.Box(Hd, new Vector3(0, 0.046f, 0.1f), new Vector3(0.014f, 0.016f, 0.01f), hair, false, null, "SoulPatch", false);
            for (int i = -3; i <= 3; i++)
            {
                float a = i / 3f * 1.25f;   // radians either side of the chin
                var p = new Vector3(Mathf.Sin(a) * 0.075f, 0.0f + (1f - Mathf.Cos(a)) * 0.075f, Mathf.Cos(a) * 0.085f - 0.005f);
                B.Box(Hd, p, new Vector3(0.035f, 0.012f, 0.014f), hair, false, Quaternion.Euler(0, a * Mathf.Rad2Deg, 0), "Chinstrap", false);
            }
            }
            return r;
        }
    }

    /// <summary>Loads photo-based face meshes from Resources/Faces/&lt;name&gt; (.txt geometry in Head-pivot space + .png texture).
    /// Made with MediaPipe Face Landmarker; see Assets/Models/Face3D.</summary>
    public static class FaceMesh
    {
        static readonly System.Collections.Generic.Dictionary<string, Mesh> meshes = new System.Collections.Generic.Dictionary<string, Mesh>();
        static readonly System.Collections.Generic.Dictionary<string, Material> mats = new System.Collections.Generic.Dictionary<string, Material>();
        static readonly System.Collections.Generic.HashSet<string> withHair = new System.Collections.Generic.HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { meshes.Clear(); mats.Clear(); withHair.Clear(); }

        /// <summary>Fotograf kafasi sacini da iceriyor mu (.txt icinde "h 1" satiri)?</summary>
        public static bool HasHair(string name) { return Get(name) && withHair.Contains(name); }

        public static Mesh Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (meshes.TryGetValue(name, out var cached) && cached) return cached;
            var txt = Resources.Load<TextAsset>("Faces/" + name);
            if (!txt) { Debug.LogWarning("FaceMesh: Resources/Faces/" + name + ".txt bulunamadi"); return null; }
            var v = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var tri = new System.Collections.Generic.List<int>();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var line in txt.text.Split((char)10))
            {
                var p = line.Trim().Split(' ');
                if (p.Length == 2 && p[0] == "h" && p[1] == "1") { withHair.Add(name); continue; }
                if (p.Length < 3) continue;
                if (p[0] == "v") v.Add(new Vector3(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv)));
                else if (p[0] == "t") uv.Add(new Vector2(float.Parse(p[1], inv), float.Parse(p[2], inv)));
                else if (p[0] == "f") { tri.Add(int.Parse(p[1])); tri.Add(int.Parse(p[2])); tri.Add(int.Parse(p[3])); }
            }
            var m = new Mesh { name = "Head_" + name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            meshes[name] = m;
            return m;
        }

        public static Material Material(string name)
        {
            if (mats.TryGetValue(name, out var cached) && cached) return cached;
            var tex = Resources.Load<Texture2D>("Faces/" + name);
            if (tex) tex.wrapMode = TextureWrapMode.Clamp;
            var m = B.Lit(Color.white, 0.25f, 0f, tex);
            mats[name] = m;
            return m;
        }
    }

    /// <summary>Animates the player's character and hides it (shadows only) in first-person view.
    /// For other players' characters (<see cref="remote"/> set) it is always visible and the head follows their network pitch.</summary>
    public class PlayerAvatar : MonoBehaviour
    {
        public CharacterBuilder.Rig rig;
        /// <summary>Agdaki baska bir oyuncunun karakteri ise onun NetPlayer'i; kendi karakterimiz icin null.</summary>
        public NetPlayer remote;
        Renderer[] rends;
        bool lastThird = true, rendsDirty = true, hiddenForCar;
        float phase, deadT, crouchT;
        int lastStep;
        Vector3 lastPos;
        Transform held;
        ItemId heldId = (ItemId)255;

        /// <summary>Komut satirindan (-character N) veya bot icin secilen karakter; kayitli secimi degistirmez. -1: yok.</summary>
        public static int Override = -1;

        public static int Selected
        {
            get => Mathf.Clamp(Override >= 0 ? Override : PlayerPrefs.GetInt("mf_character7", CharacterBuilder.DefaultIndex), 0, CharacterBuilder.Presets.Length - 1);
            set { PlayerPrefs.SetInt("mf_character7", value); PlayerPrefs.Save(); }
        }

        /// <summary>Her adimda (bacak her one geldiginde) adim sesi. Otobusteyken, havadayken ve menude yok.</summary>
        void Footsteps(float speed, float vy, bool crouching)
        {
            int step = Mathf.FloorToInt(phase / Mathf.PI);
            if (step == lastStep) return;
            lastStep = step;
            if (speed < 0.8f || Mathf.Abs(vy) > 2.5f || PlayerController.InMenu) return;
            Vector3 p = transform.position;
            foreach (var b in RouteBus.Buses) if (b && b.Inside(p + Vector3.up)) return;
            Sfx.Step(p, !remote, crouching, speed);
        }

        /// <summary>Builds the selected character under the player, replacing any previous one.</summary>
        public static void Spawn(Transform player)
        {
            var old = player.GetComponentInChildren<PlayerAvatar>();
            if (old) Destroy(old.gameObject);
            var rig = CharacterBuilder.Build(player, CharacterBuilder.Presets[Selected]);
            rig.root.gameObject.AddComponent<PlayerAvatar>().rig = rig;
        }

        void Start()
        {
            rends = GetComponentsInChildren<Renderer>();
            lastPos = transform.position;
        }

        void LateUpdate()
        {
            var pc = PlayerController.Instance;
            if (rig == null || (!remote && !pc)) return;
            // arabada: karakter gizli (arabadaki sofor figuru gorunur)
            bool driving = remote ? remote.IsDriving || remote.DrivingTruck >= 0 : pc.DrivenCar || pc.DrivenTruck;
            if (driving != hiddenForCar && rends != null)
            {
                hiddenForCar = driving;
                foreach (var r in rends) if (r) r.enabled = !driving;
            }
            if (driving) return;
            bool riding = remote ? remote.RidingHorse >= 0 : pc.RiddenHorse;
            bool show = remote || pc.ThirdPerson || pc.LookingBack || PlayerController.InMenu || (riding && (remote || !pc.HorseFirstPerson));
            if (show != lastThird || rendsDirty)
            {
                lastThird = show; rendsDirty = false;
                foreach (var r in rends) if (r) r.shadowCastingMode = lastThird ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            }
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var v = (transform.position - lastPos) / dt; lastPos = transform.position;
            float speed = new Vector2(v.x, v.z).magnitude;
            float amp = Mathf.Clamp01(speed / 5f) * (speed > 6f ? 42f : 30f);
            phase += dt * (2.5f + speed * 1.3f);
            float sw = Mathf.Sin(phase) * amp;
            // egilme: uyluk one (-75), diz geri (+105), govde hafif one egik, butun beden ~0.4 m asagi (asagida)
            bool crouching = remote ? remote.Crouching : pc.Crouching;
            crouchT = Mathf.MoveTowards(crouchT, crouching ? 1f : 0f, dt * 7f);
            float c = crouchT, cs = 1f - c * 0.6f;   // egilmisken adimlar kisa
            rig.legL.localRotation = Quaternion.Euler(sw * cs - 75f * c, 0, 0);
            rig.legR.localRotation = Quaternion.Euler(-sw * cs - 75f * c, 0, 0);
            rig.kneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Cos(phase)) * amp * 1.1f * cs + 105f * c, 0, 0);
            rig.kneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Cos(phase)) * amp * 1.1f * cs + 105f * c, 0, 0);
            rig.torso.localRotation = Quaternion.Euler(14f * c, 0, 0);
            rig.armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0, -4f);
            rig.armR.localRotation = Quaternion.Euler(sw * 0.8f, 0, 4f);
            rig.torso.localPosition = new Vector3(0, 1.0f - rig.legDrop + Mathf.Abs(Mathf.Cos(phase)) * amp * 0.0008f, 0);
            if (riding)
            {
                // eyerde oturus: bacaklar ata dogru acik ve one, dizler bukuk, eller dizginde
                float bob = Mathf.Sin(Time.time * Mathf.Lerp(6f, 14f, Mathf.Clamp01(speed / 14f))) * Mathf.Clamp01(speed / 4f) * 0.04f;
                rig.legL.localRotation = Quaternion.Euler(-62f, 0, -22f);
                rig.legR.localRotation = Quaternion.Euler(-62f, 0, 22f);
                rig.kneeL.localRotation = Quaternion.Euler(80f, 0, 0);
                rig.kneeR.localRotation = Quaternion.Euler(80f, 0, 0);
                rig.armL.localRotation = Quaternion.Euler(-38f, 0, -6f);
                rig.armR.localRotation = Quaternion.Euler(-38f, 0, 6f);
                rig.torso.localRotation = Quaternion.Euler(6f + Mathf.Clamp01(speed / 14f) * 14f, 0, 0);
                rig.torso.localPosition = new Vector3(0, 1.0f - rig.legDrop + bob, 0);
            }
            else if (remote ? remote.Sitting : pc.Sitting)
            {
                // bankta oturus: uyluklar yatay, eller dizlerde, hafif arkaya yaslanmis
                rig.legL.localRotation = Quaternion.Euler(-88f, -4f, 0); rig.legR.localRotation = Quaternion.Euler(-88f, 4f, 0);
                rig.kneeL.localRotation = rig.kneeR.localRotation = Quaternion.Euler(86f, 0, 0);
                rig.armL.localRotation = Quaternion.Euler(-42f, 0, -6f); rig.armR.localRotation = Quaternion.Euler(-42f, 0, 6f);
                rig.torso.localRotation = Quaternion.Euler(-4f, 0, 0); rig.torso.localPosition = new Vector3(0, 1.0f - rig.legDrop, 0);
            }
            else Footsteps(speed, v.y, crouching);
            float headPitch = remote ? remote.Pitch : pc.Pitch;
            rig.head.localRotation = Quaternion.Euler(Mathf.Clamp(headPitch * 0.4f, -25f, 25f), 0, 0);

            var np = remote ? remote : NetPlayer.Local;
            if (!np) return;

            // eldeki esya (Asama 6): degisince modeli yeniden tak; renderer listesi yenilenir ki 1. sahista o da gizlensin
            var id = np.HeldItem;
            if (id != heldId)
            {
                heldId = id;
                // eski esyayi once koptur: Destroy kare sonunda calisir, renderer listesine karismasin
                if (held) { held.SetParent(null, false); Destroy(held.gameObject); }
                held = null;
                if (NetPlayer.IsMelee(id)) held = BatModel.AttachToHand(rig.armR, id);
                else if (id == ItemId.Pistol || id == ItemId.Shotgun)
                {
                    held = ItemModels.Gun(id, rig.armR);
                    held.localPosition = new Vector3(0, -0.62f, 0.02f);
                    held.localRotation = Quaternion.Euler(90f, 0, 0);   // namlu kolun uzandigi yone
                }
                else if (id != ItemId.None)
                {
                    held = ItemModels.World(id, rig.armR);
                    held.localPosition = new Vector3(0, -0.66f, 0.04f);
                    held.localScale = Vector3.one * 0.8f;
                }
                rends = GetComponentsInChildren<Renderer>();
                foreach (var r in rends) if (r) r.shadowCastingMode = lastThird ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;   // hemen bu karede gizle/goster
            }

            bool gun = id == ItemId.Pistol || id == ItemId.Shotgun;
            if (gun)
            {
                // nisan: sag kol one uzanir, bakis acisini izler; ateste geri teper. Pompalida sol el namluyu destekler.
                float aim = -88f + Mathf.Clamp(headPitch, -60f, 60f) * 0.9f;
                float rk = (Time.time - np.LastShot) / 0.25f; float kick = rk < 1f ? (1f - rk) * 12f : 0f;
                bool reloading = remote ? false : Time.time < np.ReloadUntil;
                rig.armR.localRotation = Quaternion.Euler(reloading ? -45f : aim - kick, 0, 4f);
                if (id == ItemId.Shotgun) rig.armL.localRotation = Quaternion.Euler(aim + 6f - kick, 0, -32f);
            }
            else
            {

            // sag kol sopayi tutar; sol tiklamada: geri kaldir -> one-asagi savur -> geri don
            float t = (Time.time - np.LastSwing) / 0.5f;
            float ax = -20f + sw * 0.25f, az = 6f;
            if (t < 1f)
            {
                if (t < 0.25f) { float k = t / 0.25f; ax = Mathf.Lerp(-20f, -165f, k); az = Mathf.Lerp(6f, 25f, k); }
                else if (t < 0.6f) { float k = (t - 0.25f) / 0.35f; k = k * k * (3f - 2f * k); ax = Mathf.Lerp(-165f, -35f, k); az = Mathf.Lerp(25f, -25f, k); }
                else { float k = (t - 0.6f) / 0.4f; ax = Mathf.Lerp(-35f, -20f, k); az = Mathf.Lerp(-25f, 6f, k); }
            }
            rig.armR.localRotation = Quaternion.Euler(ax, 0, az);
            }

            // olum: karakter geriye devrilip yerde yatar (herkes gorur)
            deadT = Mathf.MoveTowards(deadT, np.IsDead ? 1f : 0f, Time.deltaTime * (np.IsDead ? 1.8f : 10f));
            float e = 1f - (1f - deadT) * (1f - deadT);
            transform.localRotation = Quaternion.Euler(-85f * e, 0, 0);
            bool sit = !np.IsDead && (remote ? remote.Sitting : pc.Sitting);
            transform.localPosition = new Vector3(0, 0.12f * e - 0.4f * crouchT * (1f - e) + (sit ? PlayerController.SeatTop - 0.88f + rig.legDrop : 0f), sit ? 0.05f : 0f);
        }
    }
}

namespace MarmaraForum
{
    using UnityEngine.UI;
    using UnityEngine.EventSystems;
    using UnityEngine.InputSystem.UI;

    /// <summary>Main menu shown before the game: start, settings (character selection), quit.
    /// While it is open the camera frames the player's character so the selection is previewed live.</summary>
    public class MainMenu : MonoBehaviour
    {
        GameObject mainPage, settingsPage, joinPage, multiPage, modePage, optionsPage, pausePage, root, inspectBar, previewLabel;
        Text pauseNote, modeTitle;
        Text survivalInfo, newWorldText;   // Asama 19: kayitli dunya bilgisi
        GameObject newWorldBtn; bool newWorldArmed;
        bool modeForOnline;   // mod sayfasi: secilince tek oyuncu mu, cok oyunculu mu kurulacak
        GameObject optionsBack;   // AYARLAR'dan GERI: ana menu mu, oyun ici menu mu
        readonly System.Collections.Generic.List<(Text t, System.Func<string> get)> optionValues = new System.Collections.Generic.List<(Text, System.Func<string>)>();
        public static MainMenu Instance { get; private set; }
        Text status;
        InputField ipField;
        readonly System.Collections.Generic.List<Image> cards = new System.Collections.Generic.List<Image>();
        Text charName, charDesc;
        static readonly Color Accent = new Color(0.93f, 0.42f, 0.13f);
        static readonly Color Card = new Color(0.1f, 0.11f, 0.14f, 0.92f);

        void Awake() { PlayerController.InMenu = true; Instance = this; }

        void Start()
        {
            // Tiklama sistemi (EventSystem) menunun icinde OLMAMALI: menu kapaninca o da kapanir, envanter ikincisini
            // kurar, menuye donunce iki tane olur ve butonlara tiklanamaz. Tek, kalici bir tane kurulur.
            if (!FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include))
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                DontDestroyOnLoad(es);
            }
            root = gameObject;
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true; cv.sortingOrder = 200;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1600, 900); sc.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // dark band on the left so the text reads over the 3D scene
            var band = Panel(transform, "Band", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(620, 0), new Color(0.03f, 0.04f, 0.06f, 0.78f));
            band.GetComponent<Image>().raycastTarget = true;   // sol bolmede surukleme/tekerlek karakteri dondurmesin
            Panel(band, "AccentLine", new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), Vector2.zero, new Vector2(4, 0), Accent);

            var title = Label(band, "marmara", new Vector2(70, -110), new Vector2(520, 90), 76, FontStyle.Bold, TextAnchor.UpperLeft);
            title.color = Accent;
            Label(band, "FORUM  SİMÜLATÖR", new Vector2(74, -195), new Vector2(520, 50), 34, FontStyle.Bold, TextAnchor.UpperLeft);
            Label(band, "Bakırköy, İstanbul", new Vector2(76, -245), new Vector2(520, 36), 22, FontStyle.Italic, TextAnchor.UpperLeft).color = new Color(1, 1, 1, 0.6f);
            // lisans geregi model yazarlari (CREDITS.md)
            Label(band, "Araba modelleri: \"2020 Hyundai i20 N- Line\" — @ShreyanshChaurasia_12 (Sketchfab, CC BY 4.0)\n\"2022 Hyundai i20 Asta\" — Ddiaz Design (Sketchfab, CC BY-NC-SA 4.0) • \"Mercedes-Benz E-class W124\" — OverLord (Sketchfab, CC BY 4.0) • \"Mercedes-Benz CLS 63 AMG\" — DisneyCars (Sketchfab, CC BY 4.0) • \"2022 BMW M5 CS\" — Ddiaz Design (Sketchfab, CC BY-NC-SA 4.0) • \"Horse\" — kenchoo (Sketchfab, CC BY-NC-SA 4.0) • Tır: \"VOLVO-FH12- Intercooler\" — Alien1974555 (Sketchfab, CC BY 4.0) • Kollar: \"FPS Arm Rig\" — Miles0707 (Sketchfab, CC BY 4.0) • Polis: \"Togg T10F Fastback - CES2024\" — ef77 (Sketchfab, CC BY 4.0) • Taksi: \"Fiat Tipo / Egea\" (Sketchfab, Free Standard)\nOtobüs: \"bus\" — mamont nikita (Sketchfab, CC BY 4.0)\nAğaç: \"Maple tree\" — atrodler (Sketchfab, CC BY 4.0) • Çim: \"Grass\" — Cosmic_dust (Sketchfab, CC BY 4.0) • Zombiler, yayalar ve animasyonlar: Mixamo",
                  new Vector2(20, 14), new Vector2(620, 110), 12, FontStyle.Normal, TextAnchor.LowerLeft, new Vector2(0, 0)).color = new Color(1, 1, 1, 0.45f);

            mainPage = new GameObject("MainPage", typeof(RectTransform)); Stretch(mainPage.transform, band);
            // TEK OYUNCU: cevrimdisi, ESC oyunu durdurur. COK OYUNCULU: arkadaslarla (oyun kur / IP ile katil).
            Button(mainPage.transform, "TEK OYUNCU", new Vector2(70, -330), new Vector2(440, 74), true, PlaySolo);
            Button(mainPage.transform, "ÇOK OYUNCULU", new Vector2(70, -418), new Vector2(440, 64), false, () => ShowPage(multiPage));

            multiPage = new GameObject("MultiPage", typeof(RectTransform)); Stretch(multiPage.transform, band);
            Label(multiPage.transform, "ÇOK OYUNCULU", new Vector2(70, -300), new Vector2(520, 40), 28, FontStyle.Bold, TextAnchor.UpperLeft);
            Label(multiPage.transform, "Arkadaşlarınla en fazla 9 kişi. Biri oyunu kurar, diğerleri onun IP adresiyle katılır.", new Vector2(70, -342), new Vector2(460, 50), 17, FontStyle.Normal, TextAnchor.UpperLeft).color = new Color(1, 1, 1, 0.7f);
            Button(multiPage.transform, "OYUN KUR", new Vector2(70, -400), new Vector2(440, 74), true, HostGame);
            Button(multiPage.transform, "OYUNA KATIL", new Vector2(70, -488), new Vector2(440, 64), false, () => ShowPage(joinPage));
            Button(multiPage.transform, "‹  GERİ", new Vector2(70, -566), new Vector2(215, 58), false, () => ShowPage(mainPage));
            Button(mainPage.transform, "KARAKTER SEÇ", new Vector2(70, -496), new Vector2(440, 64), false, () => Show(true));
            Button(mainPage.transform, "AYARLAR", new Vector2(70, -574), new Vector2(440, 64), false, () => OpenOptions(mainPage));
            Button(mainPage.transform, "ÇIKIŞ", new Vector2(70, -652), new Vector2(440, 64), false, Quit);

            // MOD SECIMI (Asama 12): TEK OYUNCU ve OYUN KUR once buraya gelir
            modePage = new GameObject("ModePage", typeof(RectTransform)); Stretch(modePage.transform, band);
            modeTitle = Label(modePage.transform, "", new Vector2(70, -300), new Vector2(520, 40), 28, FontStyle.Bold, TextAnchor.UpperLeft);
            Button(modePage.transform, "GEZİNTİ", new Vector2(70, -350), new Vector2(440, 70), true, () => StartMode(GameMode.Roam));
            Label(modePage.transform, "Zombisiz serbest dolaşma: yayalar, trafik, 93T. Açlık yok, inşa ücretsiz, gece ve gündüz.", new Vector2(70, -426), new Vector2(460, 50), 16, FontStyle.Normal, TextAnchor.UpperLeft).color = new Color(1, 1, 1, 0.7f);
            Button(modePage.transform, "HAYATTA KALMA", new Vector2(70, -484), new Vector2(440, 70), true, () => StartMode(GameMode.Survival));
            survivalInfo = Label(modePage.transform, "", new Vector2(70, -560), new Vector2(460, 50), 16, FontStyle.Normal, TextAnchor.UpperLeft);
            survivalInfo.color = new Color(1, 1, 1, 0.7f);
            Button(modePage.transform, "‹  GERİ", new Vector2(70, -620), new Vector2(215, 58), false, () => ShowPage(modeForOnline ? multiPage : mainPage));
            newWorldBtn = Button(modePage.transform, "YENİ DÜNYA", new Vector2(295, -620), new Vector2(215, 58), false, NewWorld);
            newWorldText = newWorldBtn.GetComponentInChildren<Text>();

            joinPage = new GameObject("JoinPage", typeof(RectTransform)); Stretch(joinPage.transform, band);
            Label(joinPage.transform, "OYUNA KATIL", new Vector2(70, -300), new Vector2(520, 40), 28, FontStyle.Bold, TextAnchor.UpperLeft);
            Label(joinPage.transform, "Arkadaşının davet kodunu yaz (ör. AB12CD). İstersen IP adresi de yazabilirsin:", new Vector2(70, -345), new Vector2(460, 50), 18, FontStyle.Normal, TextAnchor.UpperLeft).color = new Color(1, 1, 1, 0.7f);
            ipField = TextInput(joinPage.transform, "", new Vector2(70, -405), new Vector2(440, 60));
            Button(joinPage.transform, "‹  GERİ", new Vector2(70, -490), new Vector2(215, 58), false, () => ShowPage(multiPage));
            Button(joinPage.transform, "KATIL  ›", new Vector2(300, -490), new Vector2(215, 58), true, JoinGame);

            status = Label(band, "", new Vector2(70, -735), new Vector2(480, 90), 19, FontStyle.Bold, TextAnchor.UpperLeft);
            status.color = new Color(1f, 0.78f, 0.45f);

            settingsPage = new GameObject("SettingsPage", typeof(RectTransform)); Stretch(settingsPage.transform, band);
            var st = settingsPage.transform;
            Label(st, "KARAKTERİNİ SEÇ", new Vector2(70, -300), new Vector2(520, 40), 28, FontStyle.Bold, TextAnchor.UpperLeft);
            var ps = CharacterBuilder.Presets;
            for (int i = 0; i < ps.Length; i++)
            {
                int idx = i;
                var pos = new Vector2(70 + (i % 2) * 230, -345 - (i / 2) * 70);   // 9 karakter: 5 sira, alttaki yazilarla cakismaz
                var b = Button(st, "", pos, new Vector2(215, 62), false, () => Select(idx));
                var img = b.GetComponent<Image>(); cards.Add(img);
                // colour swatches: jacket / inner / hair
                string[] sw = { ps[i].jacket, ps[i].inner, ps[i].hair };
                for (int k = 0; k < sw.Length; k++)
                {
                    ColorUtility.TryParseHtmlString(sw[k], out var c);
                    var s = Panel(b.transform, "Swatch", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12 + k * 26, -10), new Vector2(20, 20), c);
                    s.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.35f);
                }
                Label(b.transform, (i + 1) + ". " + ps[i].name, new Vector2(12, -32), new Vector2(200, 28), 18, FontStyle.Bold, TextAnchor.UpperLeft);
            }
            charName = Label(st, "", new Vector2(70, -700), new Vector2(520, 36), 26, FontStyle.Bold, TextAnchor.UpperLeft);
            charName.color = Accent;
            charDesc = Label(st, "", new Vector2(70, -734), new Vector2(480, 50), 19, FontStyle.Normal, TextAnchor.UpperLeft);
            Button(st, "‹  GERİ", new Vector2(70, -800), new Vector2(215, 58), false, () => Show(false));
            Button(st, "TAMAM  ›", new Vector2(300, -800), new Vector2(215, 58), true, () => Show(false));

            var pl = Label(transform, "Karakter önizlemesi", new Vector2(-40, 40), new Vector2(400, 30), 18, FontStyle.Italic, TextAnchor.LowerRight, new Vector2(1, 0));
            pl.color = new Color(1, 1, 1, 0.55f);
            previewLabel = pl.gameObject;

            // AYARLAR: her satirda < deger > ; degisiklik aninda uygulanir ve kaydedilir (GameSettings)
            optionsPage = new GameObject("OptionsPage", typeof(RectTransform)); Stretch(optionsPage.transform, band);
            var op = optionsPage.transform;
            Label(op, "AYARLAR", new Vector2(70, -300), new Vector2(520, 40), 28, FontStyle.Bold, TextAnchor.UpperLeft);
            float oy = -350f;
            OptionRow(op, ref oy, "Grafik", () => GameSettings.Quality == 0 ? "Düşük" : "Yüksek", d => GameSettings.Quality = 1 - GameSettings.Quality);
            OptionRow(op, ref oy, "Ekran", () => GameSettings.Fullscreen ? "Tam ekran" : "Pencere", d => GameSettings.Fullscreen = !GameSettings.Fullscreen);
            OptionRow(op, ref oy, "FPS sınırı", () => GameSettings.FpsNames[GameSettings.Fps], d => GameSettings.Fps = (GameSettings.Fps + d + GameSettings.FpsNames.Length) % GameSettings.FpsNames.Length);
            OptionRow(op, ref oy, "Fare hassasiyeti", () => GameSettings.Sensitivity.ToString(), d => GameSettings.Sensitivity += d);
            OptionRow(op, ref oy, "Görüş alanı", () => GameSettings.Fov + "°", d => GameSettings.Fov += 5 * d);
            OptionRow(op, ref oy, "Ses", () => "%" + GameSettings.Volume * 10, d => GameSettings.Volume += d);
            OptionRow(op, ref oy, "Test paneli", () => GameSettings.TestPanel ? "Açık" : "Kapalı", d => GameSettings.TestPanel = !GameSettings.TestPanel);
            Button(op, "‹  GERİ", new Vector2(70, oy - 26), new Vector2(215, 58), false, () => ShowPage(optionsBack ? optionsBack : mainPage));
            RefreshOptions();

            // oyun ici menu (ESC): cok oyunculu oldugu icin oyun durmaz
            pausePage = new GameObject("PausePage", typeof(RectTransform)); Stretch(pausePage.transform, band);
            var pp = pausePage.transform;
            Label(pp, "MENÜ", new Vector2(70, -300), new Vector2(520, 40), 28, FontStyle.Bold, TextAnchor.UpperLeft);
            pauseNote = Label(pp, "", new Vector2(70, -342), new Vector2(460, 30), 17, FontStyle.Italic, TextAnchor.UpperLeft);
            pauseNote.color = new Color(1, 1, 1, 0.6f);
            Button(pp, "DEVAM", new Vector2(70, -390), new Vector2(440, 74), true, Resume);
            Button(pp, "AYARLAR", new Vector2(70, -478), new Vector2(440, 64), false, () => OpenOptions(pausePage));
            Button(pp, "ANA MENÜYE DÖN", new Vector2(70, -556), new Vector2(440, 64), false, LeaveToMenu);
            Button(pp, "OYUNU KAPAT", new Vector2(70, -634), new Vector2(440, 64), false, Quit);

            // inceleme: sag altta hizli kamera dugmeleri + nasil kullanilacagi
            inspectBar = new GameObject("InspectBar", typeof(RectTransform));
            inspectBar.transform.SetParent(transform, false);
            var ib = (RectTransform)inspectBar.transform; ib.anchorMin = ib.anchorMax = ib.pivot = new Vector2(1, 0);
            ib.anchoredPosition = new Vector2(-40, 80); ib.sizeDelta = new Vector2(560, 110);
            Label(inspectBar.transform, "Sürükle: döndür   •   Tekerlek: yakınlaştır", new Vector2(0, 0), new Vector2(560, 30), 18, FontStyle.Bold, TextAnchor.UpperRight).color = new Color(1, 1, 1, 0.8f);
            Button(inspectBar.transform, "YÜZ", new Vector2(0, -44), new Vector2(130, 54), false, () => Inspect(0f, 2f, 0.75f));
            Button(inspectBar.transform, "GÖVDE", new Vector2(143, -44), new Vector2(130, 54), false, () => Inspect(0f, 6f, 1.7f));
            Button(inspectBar.transform, "ARKA", new Vector2(286, -44), new Vector2(130, 54), false, () => Inspect(180f, 8f, 2.6f));
            Button(inspectBar.transform, "TAM BOY", new Vector2(429, -44), new Vector2(131, 54), false, () => Inspect(0f, 6f, 3.4f));

            Select(PlayerAvatar.Selected, false);
            Show(false);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;

            NetGame.Connected += OnConnected;
            NetGame.Disconnected += OnDisconnected;

            // komut satiri: -host ise dogrudan oyun kur, -join IP ise o adrese katil (test penceleri / botlar icin)
            if (LaunchArgs.HostCode) Invoke(nameof(HostCodeFromLaunch), 1f);
            else if (LaunchArgs.Host) Invoke(nameof(HostFromLaunch), 1f);
            else if (LaunchArgs.JoinIp != null) { ipField.text = LaunchArgs.JoinIp; Invoke(nameof(JoinGame), 1f + LaunchArgs.JoinDelay); }
        }

        void Update()
        {
            // ana menudeyken ESC: alt sayfadan (ayarlar, karakter, katil) geri don
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame || !PlayerController.InMenu) return;
            if (optionsPage.activeSelf) ShowPage(optionsBack ? optionsBack : mainPage);
            else if (joinPage.activeSelf) ShowPage(multiPage);
            else if (modePage.activeSelf) ShowPage(modeForOnline ? multiPage : mainPage);
            else if (settingsPage.activeSelf || multiPage.activeSelf) ShowPage(mainPage);
        }

        void OnDestroy()
        {
            NetGame.Connected -= OnConnected;
            NetGame.Disconnected -= OnDisconnected;
        }

        void Show(bool settings) => ShowPage(settings ? settingsPage : mainPage);

        static float clickBlockUntil;

        void ShowPage(GameObject page)
        {
            clickBlockUntil = Time.unscaledTime + 0.25f;
            mainPage.SetActive(page == mainPage); settingsPage.SetActive(page == settingsPage); joinPage.SetActive(page == joinPage);
            if (multiPage) multiPage.SetActive(page == multiPage);
            if (modePage) modePage.SetActive(page == modePage);
            if (optionsPage) optionsPage.SetActive(page == optionsPage);
            if (pausePage) pausePage.SetActive(page == pausePage);
            if (previewLabel) previewLabel.SetActive(!PlayerController.Paused && page == settingsPage);   // diger sayfalarda arka planda sehir turu
            PlayerController.MenuInspect = page == settingsPage;   // karakter secerken fareyle incele
            if (inspectBar) inspectBar.SetActive(page == settingsPage);
            if (status && page != joinPage && !NetGame.Online) status.text = "";
        }

        // ------------------------------------------------------------------ multiplayer

        /// <summary>Tek oyuncu: oyun sadece bu bilgisayarda kurulur, kimse katilamaz, ESC oyunu durdurur.</summary>
        void PlaySolo() => OpenModePage(false);

        /// <summary>COK OYUNCULU > OYUN KUR: once mod secilir.</summary>
        void HostGame() => OpenModePage(true);

        void OpenModePage(bool online)
        {
            if (NetGame.Online) { StartGame(); return; }
            modeForOnline = online;
            modeTitle.text = online ? "OYUN KUR: MOD SEÇ" : "TEK OYUNCU: MOD SEÇ";
            RefreshSaveInfo();
            ShowPage(modePage);
        }

        void StartMode(GameMode mode)
        {
            if (NetGame.Online) { StartGame(); return; }
            if (modeForOnline)
            {
                NetGame.Instance.HostWithCode(mode, s => status.text = s);   // davet koduyla (IP gerekmez)
            }
            else
            {
                status.text = "Oyun hazırlanıyor...";
                if (!NetGame.Instance.HostOffline(mode)) status.text = "Oyun başlatılamadı.";
            }
        }

        /// <summary>Mod sayfasi: kayitli dunya varsa Hayatta kalma "kaldigin yerden devam" olur (Asama 19).</summary>
        void RefreshSaveInfo()
        {
            newWorldArmed = false;
            bool has = SaveSystem.WorldSummary(out int day, out int pieces);
            survivalInfo.text = has
                ? $"<color=#9FE39F>Kayıtlı dünya: Gün {day} • {pieces} yapı</color> — kaldığın yerden devam edersin."
                : "Zombiler, açlık ve susuzluk, gece dalgaları. Malzeme topla, üssünü kur, hayatta kal.";
            newWorldBtn.SetActive(has);
            newWorldText.text = "YENİ DÜNYA";
        }

        /// <summary>YENI DUNYA: once onay ister, ikinci basista kaydi silip yeni Hayatta kalma oyunu baslatir.</summary>
        void NewWorld()
        {
            if (!newWorldArmed)
            {
                newWorldArmed = true;
                newWorldText.text = "EMİN MİSİN?";
                status.text = "Kayıtlı dünya ve eşyaların silinecek (yetenekler kalır). Onaylamak için tekrar bas.";
                return;
            }
            SaveSystem.DeleteAll();
            RefreshSaveInfo();
            StartMode(GameMode.Survival);
        }

        /// <summary>Komut satiri -host (test .bat dosyalari): cok oyunculu Hayatta kalma, menu sormadan.</summary>
        void HostCodeFromLaunch() => NetGame.Instance.HostWithCode(GameMode.Survival, s => { status.text = s; Debug.Log("Marmara Forum: " + s); });

        void HostFromLaunch()
        {
            status.text = "Oyun kuruluyor...";
            if (!NetGame.Instance.Host(GameMode.Survival)) status.text = "Oyun kurulamadı. 7777 portu başka bir program tarafından kullanılıyor olabilir.";
        }

        void JoinGame()
        {
            if (NetGame.Online) return;
            if (!NetGame.LooksLikeIp(ipField.text)) { NetGame.Instance.JoinWithCode(ipField.text, s => status.text = s); return; }   // davet kodu
            status.text = "Bağlanılıyor: " + ipField.text + " ...";
            if (!NetGame.Instance.Join(ipField.text)) status.text = "Bağlantı başlatılamadı. " + NetGame.LastTransportHint;
        }

        void OnConnected()
        {
            status.text = "";
            StartGame();
        }

        /// <summary>Baglanti koptu / reddedildi: menuyu tekrar ac ve nedenini goster.</summary>
        void OnDisconnected(string reason)
        {
            root.SetActive(true);
            PlayerController.Paused = false;
            PlayerController.InMenu = true;
            Time.timeScale = 1f; Sfx.Pause(false);
            // oyun bitti: karakter baslangic noktasina doner, yeni oyun (tek ya da cok oyunculu) bastan baslar
            if (PlayerController.Instance) PlayerController.Instance.Respawn();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            ShowPage(mainPage);
            status.text = string.IsNullOrEmpty(reason) ? "" : reason;
            // -join ile acilan pencere (bot): host henuz hazir degilse ya da baglanti koptuysa 3 sn sonra tekrar dene
            if (LaunchArgs.JoinIp != null && !string.IsNullOrEmpty(reason)) Invoke(nameof(JoinGame), 3f);
        }

        // ------------------------------------------------------------------ ayarlar + oyun ici menu

        void OptionRow(Transform p, ref float y, string label, System.Func<string> get, System.Action<int> step)
        {
            Label(p, label, new Vector2(70, y - 10), new Vector2(220, 34), 20, FontStyle.Bold, TextAnchor.UpperLeft);
            Button(p, "‹", new Vector2(290, y), new Vector2(50, 46), false, () => { step(-1); RefreshOptions(); });
            var v = Label(p, "", new Vector2(345, y - 10), new Vector2(110, 34), 20, FontStyle.Bold, TextAnchor.UpperCenter);
            v.color = Accent;
            Button(p, "›", new Vector2(460, y), new Vector2(50, 46), false, () => { step(1); RefreshOptions(); });
            optionValues.Add((v, get));
            y -= 56f;
        }

        void RefreshOptions() { foreach (var (t, get) in optionValues) t.text = get(); }

        void OpenOptions(GameObject back) { optionsBack = back; RefreshOptions(); ShowPage(optionsPage); }

        /// <summary>Oyun icinde ESC: menuyu ac / kapat (PlayerController cagirir).</summary>
        public static void TogglePause()
        {
            var m = Instance;
            if (!m || PlayerController.InMenu) return;
            if (PlayerController.Paused) m.Resume(); else m.OpenPause();
        }

        void OpenPause()
        {
            PlayerController.Paused = true;
            // tek oyuncu: dunya durur. Cok oyunculu: arkadaslarin oynamaya devam ettigi icin durmaz.
            if (NetGame.Offline) { Time.timeScale = 0f; Sfx.Pause(true); }
            pauseNote.text = NetGame.Offline ? "Oyun duraklatıldı." : "Oyun arka planda devam ediyor (çok oyunculu).";
            root.SetActive(true);
            ShowPage(pausePage);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void Resume()
        {
            PlayerController.Paused = false;
            Time.timeScale = 1f; Sfx.Pause(false);
            root.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        void LeaveToMenu()
        {
            PlayerController.Paused = false;
            Time.timeScale = 1f; Sfx.Pause(false);
            NetGame.Instance.Leave();   // baglanti kapanir, menu ana sayfayla acilir (OnDisconnected)
        }

        void Select(int i, bool rebuild = true)
        {
            if (rebuild && i != PlayerAvatar.Selected)
            {
                PlayerAvatar.Selected = i;
                PlayerAvatar.Spawn(PlayerController.Instance.transform);
                NetPlayer.LocalCharacterChanged(i);   // cevrimiciyse diger oyuncular da yeni karakteri gorsun
            }
            for (int k = 0; k < cards.Count; k++)
            {
                cards[k].color = k == i ? new Color(Accent.r, Accent.g, Accent.b, 0.35f) : Card;
                // Unity nesnelerinde "??" guvenilmez (silinmis/eksik bilesen null gibi gorunmeyebilir): TryGetComponent kullan
                if (!cards[k].TryGetComponent<Outline>(out var o)) o = cards[k].gameObject.AddComponent<Outline>();
                o.effectColor = k == i ? Accent : new Color(1, 1, 1, 0.1f); o.effectDistance = new Vector2(3, -3);
            }
            charName.text = CharacterBuilder.Presets[i].name;
            charDesc.text = CharacterBuilder.Presets[i].desc;
        }

        /// <summary>Inceleme kamerasini hazir bir aciya goturur (yumusak gecisle).</summary>
        static void Inspect(float yaw, float pitch, float dist)
        {
            PlayerController.InspYaw = yaw; PlayerController.InspPitch = pitch; PlayerController.InspDist = dist;
        }

        void StartGame()
        {
            PlayerController.Paused = false;
            PlayerController.MenuInspect = false;
            PlayerController.InMenu = false;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            root.SetActive(false);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- tiny UI helpers
        static void Stretch(Transform t, Transform parent)
        {
            t.SetParent(parent, false);
            var r = (RectTransform)t; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        }

        static Transform Panel(Transform parent, string name, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 pos, Vector2 size, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = amin; r.anchorMax = amax; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return go.transform;
        }

        static Text Label(Transform parent, string text, Vector2 pos, Vector2 size, int fs, FontStyle style, TextAnchor align, Vector2? anchor = null)
        {
            var a = anchor ?? new Vector2(0, 1);
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = r.pivot = a;
            r.anchoredPosition = pos; r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.text = text; t.fontSize = fs; t.fontStyle = style; t.alignment = align; t.color = Color.white;
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            go.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
            return t;
        }

        static InputField TextInput(Transform parent, string value, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos; r.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(1, 1, 1, 0.1f);
            go.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.35f);
            var t = Label(go.transform, "", Vector2.zero, size, 26, FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f));
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(16, 0); t.rectTransform.offsetMax = new Vector2(-16, 0);
            t.raycastTarget = true; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var f = go.GetComponent<InputField>();
            f.textComponent = t; f.text = value; f.characterLimit = 64;
            return f;
        }

        static GameObject Button(Transform parent, string text, Vector2 pos, Vector2 size, bool primary, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.color = primary ? Accent : Card;
            var b = go.GetComponent<Button>();
            var cb = b.colors; cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.fadeDuration = 0.08f; b.colors = cb;
            // sayfa degistikten hemen sonraki tiklamayi yok say: ayni tiklama yeni sayfada ayni yerdeki dugmeye de gitmesin
            b.onClick.AddListener(() => { if (Time.unscaledTime >= clickBlockUntil) { Sfx.UI(SfxBank.Click); onClick(); } });
            if (!string.IsNullOrEmpty(text))
            {
                var t = Label(go.transform, text, Vector2.zero, size, primary ? 30 : 24, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f));
                t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.sizeDelta = Vector2.zero;
            }
            return go;
        }
    }
}

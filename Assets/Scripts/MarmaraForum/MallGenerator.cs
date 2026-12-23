using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MarmaraForum
{
    /// <summary>
    /// Builds the whole Marmara Forum style mall procedurally when Play is pressed.
    /// Layout (top view): building is a "stadium" (two straight sides + round ends) centred at origin,
    /// main entrance on the +Z side, parking lot further along +Z.
    /// </summary>
    public partial class MallGenerator : MonoBehaviour
    {
        const float L = 65f;        // 190 m overall width; front setback stays unchanged
        const float R = 30f;        // radius of the round ends / half depth
        const float H = 4f * FH + 0.4f; // match the four interior levels
        const float SLAB0 = 5.4f;   // underside of 1st floor slab
        const float F1 = 6f;        // 1st floor walking height
        const float ROOF0 = 4f * FH - SLAB, ROOF1 = 4f * FH;
        const float VX = 40f, VZ = 8f; // atrium void half sizes
        const float EX = -30f;         // main entrance x. NOTE: seen from the parking lot (+z looking -z), -x is on the viewer's RIGHT

        Transform stat, dyn;
        readonly System.Random rng = new System.Random(2024);
        float Rnd() => (float)rng.NextDouble();
        float Rnd(float a, float b) => a + (b - a) * Rnd();

        Material mInner, mMetal, mDark, mGlass, mFascia, mWood, mWoodDark, mHedge, mLeaf, mTrunk, mTile, mCeiling,
                 mRoof, mLightPanel, mStone, mWater, mWhite, mTire, mCarGlass, mLine, mPaving, mAsphalt, mGrass, mRail;

        struct ShopInfo
        {
            public string name, type; public Color color;
            public ShopInfo(string n, string t, string hex) { name = n; type = t; ColorUtility.TryParseHtmlString(hex, out color); }
        }

        readonly List<ShopInfo> shops = new List<ShopInfo>
        {
            new ShopInfo("Moda Sokak","moda","#ff5c9a"), new ShopInfo("TeknoDünya","tekno","#ff4a3d"), new ShopInfo("Kahve Durağı","kafe","#c98b5b"),
            new ShopInfo("Kitap Kurdu","kitap","#5ccf6a"), new ShopInfo("Oyuncak Adası","oyuncak","#ffd23f"), new ShopInfo("Işıltı Kozmetik","kozmetik","#ff8cc6"),
            new ShopInfo("Adım Ayakkabı","ayakkabi","#ff7a3d"), new ShopInfo("Kuzey Giyim","moda","#5aa9ff"), new ShopInfo("Akıllı Telefon","tekno","#2fd4b5"),
            new ShopInfo("Simit & Çay","kafe","#ff9d2e"), new ShopInfo("Parfüm Evi","kozmetik","#c77dff"), new ShopInfo("Spor Arena","ayakkabi","#3d9bff"),
            new ShopInfo("Lacivert","moda","#8fa8ff"), new ShopInfo("PikselPro","tekno","#9b7bff"), new ShopInfo("Dondurma Evi","kafe","#ff7eb6"),
            new ShopInfo("Mini Dünya","oyuncak","#4fd2ff"), new ShopInfo("Bella Butik","moda","#ff4f8b"), new ShopInfo("Saat & Takı","kozmetik","#e6c35c"),
            new ShopInfo("Koşu Plus","ayakkabi","#25c6da"), new ShopInfo("Sayfa Kitabevi","kitap","#9fb3c8"), new ShopInfo("Oyun Merkezi","tekno","#5be37d"),
            new ShopInfo("Urban Stil","moda","#f0f0f0"), new ShopInfo("Lokum Sarayı","kafe","#ff6fa3"), new ShopInfo("Altın Çarşı","kozmetik","#ffd34d"),
            new ShopInfo("Mavi Jeans","moda","#4a90ff"), new ShopInfo("Elektro Ev","tekno","#38b6ff"), new ShopInfo("Bebek Dünyası","oyuncak","#ffa07a"),
            new ShopInfo("Ev Dekor","kitap","#d2a679"), new ShopInfo("Gözlük Dünyası","tekno","#b0bec5"), new ShopInfo("Çanta Dükkanı","moda","#b388ff"),
            new ShopInfo("Eczane","kozmetik","#4caf50"), new ShopInfo("Çiçekçi","kafe","#7ed957"), new ShopInfo("Pamuk","moda","#a5d66f"),
            new ShopInfo("Zarif","moda","#d7a48a"), new ShopInfo("Ayakkabı Pazarı","ayakkabi","#ff8a50"), new ShopInfo("Optik","tekno","#90a4ae"),
        };
        int shopIdx;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<MallGenerator>() == null)
                new GameObject("Marmara Forum").AddComponent<MallGenerator>();
        }

        void Awake()
        {
            if (Application.isPlaying) BuildWorld(true);
        }

#if UNITY_EDITOR
        /// <summary>Scene gorunumu: oyuncu, menu, ag ve statik birlestirme olmadan ayni harita.</summary>
        public void BuildEditorPreview()
        {
            if (Application.isPlaying) return;
            BuildWorld(false);
        }
#endif

        void BuildWorld(bool runtime)
        {
            stat = new GameObject("Static").transform; stat.SetParent(transform, false);
            dyn = new GameObject("Dynamic").transform; dyn.SetParent(transform, false);
            MallHUD.Zones.Clear();

            CreateMaterials();
            if (runtime) SetupScene();
            BuildGround();
            BuildShell();
            // the old two-level interior is replaced by the reference-inspired 4-floor interior (MallInterior.cs);
            // the shell keeps only its roof and an entrance vestibule whose inner doors lead there
            foreach (var poly in SlabPieces(R - 0.3f)) B.Prism(stat, "Roof", poly, ROOF0, ROOF1, mRoof, mCeiling);
            BuildEntrance();
            BuildEntranceVestibule();
            BuildInterior();
            BuildFacadeSigns();
            BuildRoadsAndParking();
            BuildTreesAndLamps();
            BuildSurroundings();
            BuildPeople();
            BuildWrecks();   // en sonda: ayri rastgele sayi, diger her seyin yeri degismesin
            BuildAnnex();    // yuvarlak binanin yanindaki ek bina (MallGenerator.E5.cs, kendi rastgele sayisi)
            BuildIsmailErez();   // yan yolun yukarisi (MallGenerator.IsmailErez.cs, rastgele sayi yok)
            GrassField.Create(transform, stat);   // gercek cim (statik birlestirmeden once: yollarin yeri okunur)
            if (!runtime) return;
            SpawnPlayer();

            MallHUD.Fallback = Where;
            new GameObject("HUD").AddComponent<MallHUD>().transform.SetParent(transform, false);

            Perf.TagDetails(stat);                           // kucuk/orta parcalar uzaktan cizilmesin (Asama 11)
            dyn.gameObject.AddComponent<SignCuller>();       // uzaktaki tabelalari kapat
            StaticBatchingUtility.Combine(stat.gameObject);
        }

        // =================================================================== setup

        void CreateMaterials()
        {
            mInner = B.Lit(new Color(0.93f, 0.91f, 0.87f), 0.15f);
            mWhite = B.Lit(new Color(0.96f, 0.96f, 0.95f), 0.4f);
            mMetal = B.Lit(new Color(0.72f, 0.74f, 0.77f), 0.7f, 0.8f);
            mDark = B.Lit(new Color(0.12f, 0.13f, 0.15f), 0.5f, 0.3f);
            mRail = B.Lit(new Color(0.85f, 0.86f, 0.88f), 0.8f, 0.9f);
            mGlass = B.Glass(new Color(0.75f, 0.88f, 0.95f), 0.22f);
            mFascia = B.Lit(new Color(0.16f, 0.17f, 0.19f), 0.5f, 0.2f);
            mWood = B.Lit(new Color(0.72f, 0.52f, 0.33f), 0.35f);
            mWoodDark = B.Lit(new Color(0.36f, 0.24f, 0.15f), 0.4f);
            mHedge = B.Lit(Color.white, 0.05f, 0, Tex.Noise("hedge", new Color(0.18f, 0.36f, 0.14f), 0.25f, 64, 7), new Vector2(3, 1));
            mLeaf = B.Lit(new Color(0.24f, 0.45f, 0.18f), 0.1f);
            mTrunk = B.Lit(new Color(0.35f, 0.25f, 0.17f), 0.1f);
            mTile = B.Lit(Color.white, 0.75f, 0, Tex.Tiles());
            mCeiling = B.Lit(new Color(0.95f, 0.95f, 0.94f), 0.1f);
            mRoof = B.Lit(new Color(0.55f, 0.56f, 0.57f), 0.1f);
            mLightPanel = B.Unlit(new Color(1f, 0.97f, 0.9f));
            mStone = B.Lit(new Color(0.78f, 0.76f, 0.72f), 0.3f);
            mWater = B.Glass(new Color(0.25f, 0.55f, 0.75f), 0.75f, 0.98f);
            mTire = B.Lit(new Color(0.08f, 0.08f, 0.08f), 0.2f);
            mCarGlass = B.Lit(new Color(0.12f, 0.15f, 0.19f), 0.95f, 0.3f);
            mLine = B.Lit(new Color(0.95f, 0.95f, 0.95f), 0.2f);
            mPaving = B.Lit(Color.white, 0.2f, 0, Tex.Paving());
            mAsphalt = B.Lit(Color.white, 0.15f, 0, Tex.Noise("asphalt", new Color(0.24f, 0.24f, 0.25f), 0.18f, 128, 3));
            BuildRules.RoadMaterial = mAsphalt;   // yola insa edilmesin (Building.cs)
            mGrass = B.Lit(Color.white, 0.05f, 0, Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5), new Vector2(700, 700));
        }

        void SetupScene()
        {
            foreach (var c in FindObjectsByType<Camera>()) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) l.gameObject.SetActive(false);

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, 155f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.57f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.35f, 0.31f);
            RenderSettings.fog = false; // fog variants get stripped from builds
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 200f;
            RenderSettings.fogEndDistance = 950f;
            RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.90f);
        }

        void SpawnPlayer()
        {
            var p = new GameObject("Player");
            p.transform.SetParent(transform, false);
            p.AddComponent<CharacterController>();
            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(p.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f; cam.farClipPlane = 1600f; cam.fieldOfView = 70f;
            Perf.SetupCamera(cam);
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.stopNaN = true;   // never let a bad pixel bloom into a white flare
            data.renderPostProcessing = true;
            // kenar yumusatma: SMAA tum goruntuyu (yazilar, dokular) hafifce bulaniklastiriyordu; yerine MSAA (PC_RPAsset, 4x)
            // sadece nesne kenarlarini yumusatir, dokular ve yazilar keskin kalir
            data.antialiasing = AntialiasingMode.None;

            var pc = p.AddComponent<PlayerController>();
            pc.spawnPos = new Vector3(EX - 26f, 0.4f, SW0 + 2.2f);
            pc.spawnYaw = 80f;
            pc.Respawn();
            PlayerAvatar.Spawn(p.transform);
            new GameObject("MainMenu").AddComponent<MainMenu>().transform.SetParent(transform, false);
        }

        string Where(Vector3 p)
        {
            int lv = p.y > 3 ? 1 : 0;
            if (B.StadiumDist(L, p.x, p.z) < R - 0.3f)
            {
                if (p.x < -L) return lv == 0 ? "Hipermarket (Zemin Kat)" : "TeknoMarket (1. Kat)";
                if (p.x > L) return lv == 0 ? "Çeşme Meydanı (Zemin Kat)" : "Yemek Katı (1. Kat)";
                if (lv == 0 && p.z > 16f && Mathf.Abs(p.x - EX) < 5f) return "Ana Giriş";
                return lv == 0 ? "Zemin Kat • Ana Koridor" : "1. Kat • Ana Koridor";
            }
            
            return "Marmara Forum • Dış Alan";
        }

        void PLight(Vector3 p, float range, float intensity, Color? c = null)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(dyn, false);
            go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = c ?? new Color(1f, 0.93f, 0.82f);
            l.shadows = LightShadows.None;
        }

        // =================================================================== ground

        static List<Vector2> StadiumPoly(float r)
        {
            var pts = B.StadiumPts(L, r, 24);
            pts.RemoveAt(pts.Count - 1);
            return pts;
        }

        void BuildGround()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.name = "Grass";
            g.transform.SetParent(stat, false);
            g.transform.localScale = new Vector3(350, 1, 350);
            g.GetComponent<MeshRenderer>().sharedMaterial = mGrass;

            B.Prism(stat, "Paving", StadiumPoly(R + 3f), -0.2f, 0.03f, mPaving, mPaving);
            B.Prism(stat, "EntrancePlaza", B.Rect(EX - 9f, R, EX + 13f, SW0), -0.2f, 0.15f, mPaving, mPaving);
            B.Prism(stat, "GroundFloor", StadiumPoly(R - 0.05f), -0.2f, 0.06f, mTile, mTile);
        }

        // =================================================================== building shell

        void FacadeSeg(Vector2 a, Vector2 b, float y0, float y1, string style, bool hedge = true)
        {
            Vector2 d = b - a; float len = d.magnitude; d /= len;
            Vector2 n = new Vector2(-d.y, d.x);
            var n3 = new Vector3(n.x, 0, n.y);
            var mid = new Vector3((a.x + b.x) / 2, (y0 + y1) / 2, (a.y + b.y) / 2);
            var rot = Quaternion.LookRotation(n3);
            B.Box(stat, mid, new Vector3(len + 0.12f, y1 - y0, 0.6f), mInner, true, rot, "Facade");
            bool shiny = style != "orange";
            var skin = B.Lit(Color.white, shiny ? 0.6f : 0.2f, shiny ? 0.1f : 0f, Tex.FacadeStyle(style),
                new Vector2(len / 12f, (y1 - y0) / (2f * FH)), new Vector2(0, y0 / (2f * FH)));
            B.Quad(stat, mid + n3 * 0.305f, n3, new Vector2(len + 0.12f, y1 - y0), skin, "FacadeSkin");

            if (!hedge) return;
            var top = new Vector3(mid.x, H + 0.55f, mid.z) - n3 * 0.55f;
            B.Box(stat, top, new Vector3(len + 0.1f, 1.1f, 1.3f), mHedge, false, rot, "Hedge");
            for (float s = 1.2f; s < len; s += 2.6f)
            {
                Vector2 p = a + d * s;
                float sc = Rnd(1.3f, 2.3f);
                B.Sphere(stat, new Vector3(p.x, H + 1.0f, p.y) - n3 * Rnd(0.3f, 1.4f), new Vector3(sc, sc * 0.75f, sc), Rnd() < 0.5f ? mHedge : mLeaf, false, "Bush");
            }
            // ground level bushes outside
            for (float s = 1.5f; s < len; s += 3.2f)
            {
                Vector2 p = a + d * s;
                if (p.y > 0 && ((p.x > EX - 10f && p.x < EX + 14f) || (p.x > -14f && p.x < 0f))) continue;
                float sc = Rnd(0.9f, 1.5f);
                B.Sphere(stat, new Vector3(p.x, 0.35f, p.y) + n3 * Rnd(1.0f, 1.8f), new Vector3(sc, sc * 0.7f, sc), Rnd() < 0.5f ? mHedge : mLeaf, false, "Shrub");
            }
        }

        void BuildShell()
        {
            // front: orange (left) -> grey glass with terracotta bands -> dark glass + entrance -> blue curtain wall (right)
            // viewer (from the parking lot) sees, left -> right: orange (+x) ... glass ribbons ... dark glass + entrance ... blue (-x)
            FacadeSeg(new Vector2(-L, R), new Vector2(EX - 4, R), 0, H, "drum");
            FacadeSeg(new Vector2(EX - 4, R), new Vector2(EX + 4, R), 4.6f, H, "blue");
            FacadeSeg(new Vector2(EX + 4, R), new Vector2(EX + 16, R), 0, H, "navy");
            FacadeSeg(new Vector2(EX + 16, R), new Vector2(-10, R), 0, H, "band");
            FacadeSeg(new Vector2(-10, R), new Vector2(0, R), 0, H, "orangeglass");
            FacadeSeg(new Vector2(0, R), new Vector2(L, R), 0, H, "orange");

            var pts = B.StadiumPts(L, R, 20);
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1], m = (a + b) * 0.5f;
                string style = m.x < -L + 1f ? "drum" : "orange";
                FacadeSeg(a, b, 0, H, style);
            }
            BuildRoofBlock();
            BuildDrumEnd();
        }

        static IEnumerable<List<Vector2>> SlabPieces(float r)
        {
            yield return B.Rect(-L, VZ, L, r);
            yield return B.Rect(-L, -r, L, -VZ);
            yield return B.Rect(-L, -VZ, -VX, VZ);
            yield return B.Rect(VX, -VZ, L, VZ);
            yield return B.HalfDisk(-L, r, false);
            yield return B.HalfDisk(L, r, true);
        }

        void BuildFloors()
        {
            foreach (var poly in SlabPieces(R - 0.3f)) B.Prism(stat, "Slab", poly, SLAB0, F1, mTile, mCeiling);
            foreach (var poly in SlabPieces(R - 0.3f)) B.Prism(stat, "Roof", poly, ROOF0, ROOF1, mRoof, mCeiling);

            // skylight over the atrium
            B.Box(stat, new Vector3(0, ROOF1, 0), new Vector3(VX * 2, 0.05f, VZ * 2), B.Glass(new Color(0.8f, 0.92f, 1f), 0.15f), false, null, "Skylight", false);
            for (float x = -VX; x <= VX + 0.01f; x += 5f)
                B.Box(stat, new Vector3(x, ROOF1 - 0.1f, 0), new Vector3(0.2f, 0.3f, VZ * 2), mWhite, false, null, "SkyBeam");
            B.Box(stat, new Vector3(0, ROOF1 - 0.1f, 0), new Vector3(VX * 2, 0.3f, 0.25f), mWhite, false, null, "SkyBeam");

            // ceiling light panels in the corridors (both levels)
            foreach (float y in new[] { SLAB0 - 0.02f, ROOF0 - 0.02f })
                foreach (float z in new[] { -12.5f, 12.5f })
                    for (float x = -42f; x <= 42f; x += 6f)
                        B.Box(stat, new Vector3(x, y, z), new Vector3(3f, 0.03f, 0.6f), mLightPanel, false, null, "CeilingLight", false);

            // corridor lights
            foreach (float x in new[] { -36f, -18f, 0f, 18f, 36f })
                foreach (float z in new[] { -12f, 12f })
                {
                    PLight(new Vector3(x, SLAB0 - 0.6f, z), 14f, 7f);
                    PLight(new Vector3(x, ROOF0 - 0.7f, z), 14f, 7f);
                }
            foreach (float x in new[] { -30f, 0f, 30f })
                PLight(new Vector3(x, 4.5f, 0f), 16f, 5f);
        }

        // =================================================================== shops

        void BuildShops()
        {
            // shuffle shop list
            for (int i = shops.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shops[i], shops[j]) = (shops[j], shops[i]);
            }
            var full = new[] { -45f, -35f, -25f, -15f, -5f, 5f, 15f, 25f, 35f, 45f };
            Row(full, -16f, -(R - 0.3f), 0);
            Row(new[] { -45f, EX - 5f }, 16f, R - 0.3f, 0);
            Row(new[] { EX + 5f, -15f, -5f, 5f, 15f, 25f, 35f, 45f }, 16f, R - 0.3f, 0);
            Row(full, -16f, -(R - 0.3f), 1);
            Row(full, 16f, R - 0.3f, 1);
        }

        void Row(float[] xs, float zF, float zB, int lv)
        {
            float s = Mathf.Sign(zB - zF);
            float y0 = lv == 0 ? 0.06f : F1;
            float h = (lv == 0 ? SLAB0 : ROOF0) - y0;
            float depth = Mathf.Abs(zB - zF);
            foreach (var xb in xs)
                B.Box(stat, new Vector3(xb, y0 + h / 2, (zF + zB) / 2 - s * 0.15f), new Vector3(0.3f, h, depth + 0.3f), mInner, true, null, "ShopWall");
            for (int i = 0; i < xs.Length - 1; i++)
                Shop(xs[i], xs[i + 1], zF, zB, lv, shops[shopIdx++ % shops.Count]);
        }

        Material FloorMat(string type)
        {
            switch (type)
            {
                case "moda": return B.Lit(new Color(0.80f, 0.66f, 0.50f), 0.5f);
                case "tekno": return B.Lit(new Color(0.95f, 0.95f, 0.96f), 0.8f);
                case "kafe": return B.Lit(new Color(0.45f, 0.31f, 0.20f), 0.4f);
                case "kitap": return B.Lit(new Color(0.62f, 0.45f, 0.30f), 0.35f);
                case "oyuncak": return B.Lit(new Color(0.55f, 0.75f, 0.92f), 0.3f);
                case "kozmetik": return B.Lit(new Color(0.97f, 0.94f, 0.95f), 0.85f);
                default: return B.Lit(new Color(0.55f, 0.56f, 0.58f), 0.5f);
            }
        }

        Material ProductMat(string kind, float len, int seed)
        {
            return B.Lit(Color.white, 0.2f, 0f, Tex.Products(kind, seed), new Vector2(Mathf.Max(1, Mathf.Round(len / 3f)), 1));
        }

        void Shop(float x0, float x1, float zF, float zB, int lv, ShopInfo info)
        {
            float y0 = lv == 0 ? 0.06f : F1;
            float h = (lv == 0 ? SLAB0 : ROOF0) - y0;
            float s = Mathf.Sign(zB - zF), w = x1 - x0, depth = Mathf.Abs(zB - zF);
            Vector3 P(float u, float d, float yy) => new Vector3(x0 + u, y0 + yy, zF + s * d);
            var toCorr = new Vector3(0, 0, -s);
            int seed = shopIdx * 7 + 3;

            MallHUD.Zones.Add(new Zone
            {
                name = $"{info.name} ({(lv == 0 ? "Zemin Kat" : "1. Kat")})",
                rect = Rect.MinMaxRect(x0, Mathf.Min(zF, zB), x1, Mathf.Max(zF, zB)),
                level = lv
            });

            // floor + storefront
            B.Box(stat, P(w / 2, depth / 2, 0.005f), new Vector3(w - 0.3f, 0.012f, depth - 0.1f), FloorMat(info.type), false, null, "ShopFloor", false);
            float gw = (w - 3f) / 2f - 0.15f;
            B.Box(stat, P(0.15f + gw / 2, 0, 1.8f), new Vector3(gw, 3.6f, 0.06f), mGlass, true, null, "ShopGlass", false);
            B.Box(stat, P(w - 0.15f - gw / 2, 0, 1.8f), new Vector3(gw, 3.6f, 0.06f), mGlass, true, null, "ShopGlass", false);
            B.Box(stat, P(0.15f + gw / 2, 0, 0.06f), new Vector3(gw, 0.12f, 0.12f), mMetal, false, null, "Sill");
            B.Box(stat, P(w - 0.15f - gw / 2, 0, 0.06f), new Vector3(gw, 0.12f, 0.12f), mMetal, false, null, "Sill");
            B.Box(stat, P(w / 2 - 1.5f, 0, 1.8f), new Vector3(0.12f, 3.6f, 0.12f), mMetal, true, null, "Post");
            B.Box(stat, P(w / 2 + 1.5f, 0, 1.8f), new Vector3(0.12f, 3.6f, 0.12f), mMetal, true, null, "Post");
            float fh = h - 3.6f;
            B.Box(stat, P(w / 2, 0, 3.6f + fh / 2), new Vector3(w, fh, 0.3f), mFascia, true, null, "Fascia");
            B.Sign(stat, info.name, P(w / 2, -0.17f, 3.6f + fh / 2), toCorr, w - 1.4f, Mathf.Min(1.25f, fh - 0.3f),
                new Color(0.08f, 0.08f, 0.1f, 1f), info.color);

            // lighting
            PLight(P(w / 2, depth * 0.45f, h - 0.7f), 11f, 6f, new Color(1f, 0.95f, 0.86f));
            B.Box(stat, P(w / 2, depth * 0.3f, h - 0.02f), new Vector3(w - 2f, 0.03f, 0.7f), mLightPanel, false, null, "ShopLight", false);
            B.Box(stat, P(w / 2, depth * 0.7f, h - 0.02f), new Vector3(w - 2f, 0.03f, 0.7f), mLightPanel, false, null, "ShopLight", false);

            string t = info.type;
            var accent = B.Lit(info.color * 0.85f, 0.4f);

            // wall shelving
            if (t != "tekno")
            {
                string kind = t == "kafe" ? "kafe" : t;
                B.Box(stat, P(w / 2, depth - 0.7f, 1.35f), new Vector3(w - 1f, 2.7f, 0.6f), ProductMat(kind, w - 1f, seed), true, null, "Shelf");
                if (t != "kafe")
                {
                    B.Box(stat, P(0.45f, depth / 2 + 0.5f, 1.35f), new Vector3(0.6f, 2.7f, 7f), ProductMat(kind, 7f, seed + 1), true, null, "Shelf");
                    B.Box(stat, P(w - 0.45f, depth / 2 + 0.5f, 1.35f), new Vector3(0.6f, 2.7f, 7f), ProductMat(kind, 7f, seed + 2), true, null, "Shelf");
                }
            }

            switch (t)
            {
                case "moda":
                    foreach (float u in new[] { 3.3f, 6.7f })
                    {
                        var cm = B.Lit(Color.white, 0.1f, 0, Tex.Clothes(seed + (int)u), new Vector2(2, 1));
                        B.Box(stat, P(u, 7.5f, 1.15f), new Vector3(0.45f, 1.3f, 3.5f), cm, true, null, "Rack");
                        B.Box(stat, P(u, 7.5f, 1.85f), new Vector3(0.05f, 0.05f, 3.7f), mMetal, false, null, "Bar");
                    }
                    foreach (float u in new[] { 2.0f, w - 2.0f })
                    {
                        B.Cyl(stat, P(u, 1.4f, 0.03f), 0.3f, 0.06f, mDark, false);
                        B.Cyl(stat, P(u, 1.4f, 0.75f), 0.2f, 1.3f, accent, true);
                        B.Sphere(stat, P(u, 1.4f, 1.55f), Vector3.one * 0.26f, mWhite);
                    }
                    break;
                case "tekno":
                    B.Box(stat, P(w / 2, depth - 0.55f, 1.6f), new Vector3(w - 1f, 3f, 0.3f), mDark, true, null, "ScreenWall");
                    var scr = B.Box(stat, P(w / 2, depth - 0.75f, 1.75f), new Vector3(w - 2f, 2.2f, 0.05f), B.Unlit(Color.white, Tex.Screen(seed), null, true), false, null, "Screen", false);
                    scr.transform.SetParent(dyn, true);
                    scr.AddComponent<TexScroll>();
                    B.Box(stat, P(0.45f, depth / 2 + 0.5f, 1.35f), new Vector3(0.6f, 2.7f, 7f), ProductMat("tekno", 7f, seed + 1), true, null, "Shelf");
                    B.Box(stat, P(w - 0.45f, depth / 2 + 0.5f, 1.35f), new Vector3(0.6f, 2.7f, 7f), ProductMat("tekno", 7f, seed + 2), true, null, "Shelf");
                    foreach (float u in new[] { 3.2f, 6.8f })
                    {
                        B.Box(stat, P(u, 6.5f, 0.45f), new Vector3(1.6f, 0.9f, 3.2f), mWhite, true, null, "Table");
                        B.Box(stat, P(u, 6.5f, 0.91f), new Vector3(1.5f, 0.02f, 3.1f), ProductMat("tekno", 3f, seed + 5), false, null, "Devices", false);
                    }
                    break;
                case "kafe":
                    B.Box(stat, P(w / 2, depth - 3.2f, 0.55f), new Vector3(w - 2.5f, 1.1f, 0.9f), mWoodDark, true, null, "Counter");
                    B.Box(stat, P(w / 2, depth - 3.2f, 1.12f), new Vector3(w - 2.4f, 0.05f, 1.0f), mStone, false, null, "CounterTop");
                    B.Box(stat, P(w / 2 - 2f, depth - 3.2f, 1.35f), new Vector3(0.8f, 0.45f, 0.5f), mMetal, false, null, "CoffeeMachine");
                    foreach (var pos in new[] { new Vector2(2.5f, 3.5f), new Vector2(7.5f, 3.5f), new Vector2(5f, 6.8f), new Vector2(2.5f, 9f), new Vector2(7.5f, 9f) })
                    {
                        B.Cyl(stat, P(pos.x, pos.y, 0.75f), 0.5f, 0.04f, mWhite, false);
                        B.Cyl(stat, P(pos.x, pos.y, 0.37f), 0.06f, 0.74f, mDark, true);
                        B.Cyl(stat, P(pos.x - 0.75f, pos.y, 0.25f), 0.22f, 0.5f, accent, true);
                        B.Cyl(stat, P(pos.x + 0.75f, pos.y, 0.25f), 0.22f, 0.5f, accent, true);
                    }
                    break;
                case "kitap":
                    foreach (float u in new[] { 3.5f, 6.5f })
                        B.Box(stat, P(u, 7f, 0.9f), new Vector3(0.6f, 1.8f, 5f), ProductMat("kitap", 5f, seed + (int)u), true, null, "BookShelf");
                    B.Box(stat, P(w / 2, 2.2f, 0.45f), new Vector3(2.2f, 0.9f, 1.2f), mWood, true, null, "Table");
                    break;
                case "oyuncak":
                    B.Cyl(stat, P(w / 2, 7f, 0.2f), 1.7f, 0.4f, accent, true);
                    for (int i = 0; i < 9; i++)
                    {
                        var col = B.Lit(Color.HSVToRGB(Rnd(), 0.8f, 0.95f), 0.5f);
                        float a = i * 0.7f, rr = Rnd(0.2f, 1.3f);
                        var pp = P(w / 2 + Mathf.Cos(a) * rr, 7f + Mathf.Sin(a) * rr, 0.4f);
                        float sz = Rnd(0.3f, 0.7f);
                        if (i % 2 == 0) B.Box(stat, pp + Vector3.up * sz / 2, Vector3.one * sz, col, false, Quaternion.Euler(0, Rnd(0, 90), 0), "Toy");
                        else B.Sphere(stat, pp + Vector3.up * sz / 2, Vector3.one * sz, col, false, "Ball");
                    }
                    B.Sphere(stat, P(2f, 2f, 0.9f), Vector3.one * 1.2f, B.Lit(new Color(0.9f, 0.3f, 0.3f), 0.6f), false, "BigBall");
                    break;
                case "kozmetik":
                    foreach (float u in new[] { 3f, 7f })
                    {
                        B.Box(stat, P(u, 7f, 0.5f), new Vector3(1.4f, 1f, 3f), mWhite, true, null, "Island");
                        B.Box(stat, P(u, 7f, 1.01f), new Vector3(1.3f, 0.02f, 2.9f), ProductMat("kozmetik", 3f, seed + 9), false, null, "IslandTop", false);
                    }
                    break;
                default: // ayakkabi
                    B.Box(stat, P(w / 2, 7.5f, 0.25f), new Vector3(3.2f, 0.45f, 0.9f), accent, true, null, "Bench");
                    B.Box(stat, P(w / 2, 3.5f, 0.4f), new Vector3(2.2f, 0.8f, 1f), mWhite, true, null, "Display");
                    B.Box(stat, P(w / 2, 3.5f, 0.81f), new Vector3(2.1f, 0.02f, 0.9f), ProductMat("ayakkabi", 2f, seed + 4), false, null, "DisplayTop", false);
                    break;
            }
        }

        // =================================================================== anchor areas (round ends)

        void AnchorWall(int lv, string name, Color signCol)
        {
            float y0 = lv == 0 ? 0.06f : F1;
            float h = (lv == 0 ? SLAB0 : ROOF0) - y0;
            float x = -L;
            B.Box(stat, new Vector3(x, y0 + h / 2, -10.5f), new Vector3(0.4f, h, 11f), mInner, true, null, "AnchorWall");
            B.Box(stat, new Vector3(x, y0 + h / 2, 10.5f), new Vector3(0.4f, h, 11f), mInner, true, null, "AnchorWall");
            B.Box(stat, new Vector3(x, y0 + 4.3f + (h - 4.3f) / 2, 0), new Vector3(0.4f, h - 4.3f, 10f), mFascia, true, null, "AnchorLintel");
            B.Sign(stat, name, new Vector3(x + 0.25f, y0 + 4.3f + (h - 4.3f) / 2, 0), Vector3.right, 9.5f, Mathf.Min(1.6f, h - 4.6f), new Color(0.08f, 0.08f, 0.1f), signCol);
            // glass entrance frame
            B.Box(stat, new Vector3(x, y0 + 2.15f, -5f), new Vector3(0.3f, 4.3f, 0.3f), mMetal, true);
            B.Box(stat, new Vector3(x, y0 + 2.15f, 5f), new Vector3(0.3f, 4.3f, 0.3f), mMetal, true);
            MallHUD.Zones.Add(new Zone { name = name + (lv == 0 ? " (Zemin Kat)" : " (1. Kat)"), rect = Rect.MinMaxRect(-L - R, -R, -L, R), level = lv });
        }

        void BuildAnchors()
        {
            // ---- left ground: hypermarket
            AnchorWall(0, "HİPERMARKET", new Color(0.35f, 0.6f, 1f));
            float[] shelfX = { -51f, -56f, -61f, -66f };
            for (int i = 0; i < shelfX.Length; i++)
            {
                float x = shelfX[i];
                float halfLen = Mathf.Min(10f, Mathf.Sqrt(Mathf.Max(0, 27f * 27f - (x + L) * (x + L))) - 1f);
                B.Box(stat, new Vector3(x, 1.16f, 0), new Vector3(1.4f, 2.2f, halfLen * 2), ProductMat("market", halfLen * 2, 40 + i), true, null, "MarketShelf");
                B.Sign(stat, new[] { "MEYVE & SEBZE", "TEMEL GIDA", "İÇECEK", "TEMİZLİK" }[i], new Vector3(x, 3.4f, 0), Vector3.right, 4f, 0.7f, new Color(0.1f, 0.3f, 0.7f), Color.white);
                B.Sign(stat, new[] { "MEYVE & SEBZE", "TEMEL GIDA", "İÇECEK", "TEMİZLİK" }[i], new Vector3(x - 0.02f, 3.4f, 0), Vector3.left, 4f, 0.7f, new Color(0.1f, 0.3f, 0.7f), Color.white);
            }
            foreach (float z in new[] { -12f, -8f, 8f, 12f })
            {
                B.Box(stat, new Vector3(-48.3f, 0.5f, z), new Vector3(0.9f, 0.9f, 2.6f), mWhite, true, null, "Checkout");
                B.Box(stat, new Vector3(-48.3f, 0.96f, z), new Vector3(0.6f, 0.04f, 2.4f), mDark, false, null, "Belt");
                B.Box(stat, new Vector3(-48.3f, 1.3f, z + 1.1f), new Vector3(0.3f, 0.3f, 0.05f), mDark, false, null, "Register");
            }
            // fruit stands
            for (int i = 0; i < 4; i++)
            {
                var col = B.Lit(Color.HSVToRGB(new[] { 0.02f, 0.1f, 0.25f, 0.15f }[i], 0.85f, 0.85f), 0.5f);
                var p = new Vector3(-70f, 0.06f, -6f + i * 4f);
                B.Box(stat, p + Vector3.up * 0.4f, new Vector3(2f, 0.8f, 2.6f), mWood, true, null, "FruitStand");
                for (int k = 0; k < 6; k++)
                    B.Sphere(stat, p + new Vector3(Rnd(-0.7f, 0.7f), 0.85f, Rnd(-1f, 1f)), Vector3.one * 0.35f, col, false, "Fruit");
            }
            PLight(new Vector3(-55f, 4.5f, -8f), 16f, 8f, Color.white);
            PLight(new Vector3(-55f, 4.5f, 8f), 16f, 8f, Color.white);
            PLight(new Vector3(-67f, 4.5f, 0f), 16f, 8f, Color.white);
            for (float x = -50f; x >= -68f; x -= 6f)
                B.Box(stat, new Vector3(x, SLAB0 - 0.03f, 0), new Vector3(0.6f, 0.03f, 18f), mLightPanel, false, null, "MarketLight", false);

            // ---- left 1st floor: electronics
            AnchorWall(1, "TEKNOMARKET", new Color(1f, 0.35f, 0.3f));
            foreach (float x in new[] { -52f, -60f })
                foreach (float z in new[] { -8f, 0f, 8f })
                {
                    B.Box(stat, new Vector3(x, F1 + 0.45f, z), new Vector3(2.5f, 0.9f, 4f), mWhite, true, null, "TechTable");
                    B.Box(stat, new Vector3(x, F1 + 0.91f, z), new Vector3(2.4f, 0.02f, 3.9f), ProductMat("tekno", 4f, (int)(x * z)), false, null, "Devices", false);
                }
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Deg2Rad * (135f + i * 18f);
                var p = new Vector3(-L + 27.5f * Mathf.Cos(a), F1 + 2.6f, 27.5f * Mathf.Sin(a));
                var toC = new Vector3(-L, p.y, 0) - p; toC.y = 0;
                var tv = B.Box(dyn, p, new Vector3(4.2f, 2.4f, 0.06f), B.Unlit(Color.white, Tex.Screen(i + 20), null, true), false, Quaternion.LookRotation(toC), "TV", false);
                tv.AddComponent<TexScroll>().speed = new Vector2(0.2f + i * 0.03f, 0.05f);
                B.Box(stat, p - toC.normalized * 0.08f, new Vector3(4.5f, 2.7f, 0.1f), mDark, false, Quaternion.LookRotation(toC), "TVFrame");
            }
            PLight(new Vector3(-56f, ROOF0 - 1f, -6f), 16f, 8f, Color.white);
            PLight(new Vector3(-56f, ROOF0 - 1f, 6f), 16f, 8f, Color.white);

            // ---- right ground: fountain plaza
            var fc = new Vector3(63f, 0.06f, 0f);
            B.Cyl(stat, fc + Vector3.up * 0.35f, 5f, 0.7f, mStone, true, null, "FountainBasin");
            B.Cyl(stat, fc + Vector3.up * 0.62f, 4.7f, 0.05f, mWater, false, null, "Water", false);
            B.Cyl(stat, fc + Vector3.up * 1.2f, 0.5f, 2.4f, mStone, true, null, "FountainColumn");
            B.Cyl(stat, fc + Vector3.up * 2.4f, 1.6f, 0.25f, mStone, false, null, "FountainBowl");
            var jet = B.Cyl(dyn, fc + Vector3.up * 3.3f, 0.25f, 1.8f, mWater, false, null, "Jet", false);
            jet.AddComponent<Pulse>().amount = 0.25f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                var j = B.Cyl(dyn, fc + new Vector3(Mathf.Cos(a) * 3.6f, 1.1f, Mathf.Sin(a) * 3.6f), 0.08f, 1.0f, mWater, false, null, "Jet", false);
                j.AddComponent<Pulse>().amount = 0.35f;
            }
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI / 4 + i * Mathf.PI / 2;
                var p = fc + new Vector3(Mathf.Cos(a) * 9f, 0, Mathf.Sin(a) * 9f);
                Bench(stat, p, Quaternion.LookRotation(fc - p));
                Planter(stat, fc + new Vector3(Mathf.Cos(a + 0.4f) * 12f, 0, Mathf.Sin(a + 0.4f) * 12f), 1.3f);
            }
            PLight(new Vector3(63f, 4.6f, 0f), 18f, 8f);
            PLight(new Vector3(52f, 4.6f, -10f), 14f, 6f);
            PLight(new Vector3(52f, 4.6f, 10f), 14f, 6f);

            // ---- right 1st floor: food court
            string[] food = { "Döner Ustası", "Pizza Fırını", "Burger Durağı", "Köfteci", "Tatlıcı", "Çay Bahçesi" };
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Deg2Rad * (-60f + i * 24f);
                var p = new Vector3(L + 25.5f * Mathf.Cos(a), F1, 25.5f * Mathf.Sin(a));
                var toC = new Vector3(L, F1, 0) - p; toC.y = 0; toC.Normalize();
                var rot = Quaternion.LookRotation(toC);
                var col = Color.HSVToRGB(i / 6f, 0.75f, 0.95f);
                B.Box(stat, p + Vector3.up * 0.55f, new Vector3(6f, 1.1f, 1f), B.Lit(col * 0.8f, 0.5f), true, rot, "FoodCounter");
                B.Box(stat, p + Vector3.up * 1.12f, new Vector3(6.1f, 0.05f, 1.1f), mStone, false, rot, "FoodCounterTop");
                B.Box(stat, p - toC * 1.6f + Vector3.up * 2f, new Vector3(6.5f, 4f, 0.3f), mFascia, true, rot, "FoodBack");
                B.Sign(stat, food[i], p - toC * 1.4f + Vector3.up * 3.3f, toC, 6f, 1.1f, new Color(0.08f, 0.08f, 0.1f), col);
                B.Box(stat, p - toC * 1.42f + Vector3.up * 2.0f, new Vector3(5f, 1.1f, 0.03f), B.Unlit(Color.white, Tex.Screen(i + 40)), false, rot, "Menu", false);
                PLight(p + toC * 1.5f + Vector3.up * 4.5f, 10f, 5f);
            }
            for (float x = 52f; x <= 66f; x += 4.6f)
                for (float z = -12f; z <= 12f; z += 4.6f)
                {
                    if (B.StadiumDist(L, x, z) > 20.5f) continue;
                    var p = new Vector3(x, F1, z);
                    B.Cyl(stat, p + Vector3.up * 0.75f, 0.6f, 0.05f, mWhite, false);
                    B.Cyl(stat, p + Vector3.up * 0.37f, 0.07f, 0.74f, mDark, true);
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * Mathf.PI / 2;
                        B.Box(stat, p + new Vector3(Mathf.Cos(a) * 0.95f, 0.24f, Mathf.Sin(a) * 0.95f), new Vector3(0.45f, 0.48f, 0.45f), mWood, true, null, "Chair");
                    }
                }
            PLight(new Vector3(58f, ROOF0 - 1f, 0f), 18f, 8f);
            MallHUD.Zones.Add(new Zone { name = "Yemek Katı (1. Kat)", rect = Rect.MinMaxRect(L, -R, L + R, R), level = 1 });
        }

        void Bench(Transform parent, Vector3 p, Quaternion rot)
        {
            B.Box(parent, p + Vector3.up * 0.45f, new Vector3(2f, 0.1f, 0.6f), mWood, true, rot, "Bench");
            BenchSpot(parent, p, rot, 0.5f);
            B.Box(parent, p + Vector3.up * 0.2f + rot * new Vector3(-0.8f, 0, 0), new Vector3(0.1f, 0.4f, 0.5f), mDark, false, rot);
            B.Box(parent, p + Vector3.up * 0.2f + rot * new Vector3(0.8f, 0, 0), new Vector3(0.1f, 0.4f, 0.5f), mDark, false, rot);
        }

        void Planter(Transform parent, Vector3 p, float size)
        {
            B.Box(parent, p + Vector3.up * 0.35f, new Vector3(size * 2, 0.7f, size * 2), mStone, true, null, "Planter");
            B.Box(parent, p + Vector3.up * 0.71f, new Vector3(size * 2 - 0.2f, 0.02f, size * 2 - 0.2f), B.Lit(new Color(0.25f, 0.18f, 0.12f), 0.05f), false);
            B.Cyl(parent, p + Vector3.up * 1.7f, 0.12f, 2f, mTrunk, false);
            B.Sphere(parent, p + Vector3.up * 3f, new Vector3(2.2f, 1.8f, 2.2f) * size * 0.8f, mLeaf, false, "Foliage");
        }

        // =================================================================== atrium

        void Railing(Vector2 a, Vector2 b, float y)
        {
            Vector2 d = b - a; float len = d.magnitude;
            var mid = new Vector3((a.x + b.x) / 2, y, (a.y + b.y) / 2);
            var rot = Quaternion.LookRotation(new Vector3(-d.y, 0, d.x));
            B.Box(stat, mid + Vector3.up * 0.55f, new Vector3(len, 1.1f, 0.05f), mGlass, true, rot, "RailGlass", false);
            B.Box(stat, mid + Vector3.up * 1.12f, new Vector3(len, 0.07f, 0.12f), mRail, false, rot, "Handrail");
            B.Box(stat, mid - Vector3.up * 0.3f, new Vector3(len, 0.6f, 0.08f), mWhite, false, rot, "SlabEdge");
        }

        void BuildAtrium()
        {
            Railing(new Vector2(-VX, VZ), new Vector2(-21f, VZ), F1);
            Railing(new Vector2(-19f, VZ), new Vector2(VX, VZ), F1);
            Railing(new Vector2(-VX, -VZ), new Vector2(19f, -VZ), F1);
            Railing(new Vector2(21f, -VZ), new Vector2(VX, -VZ), F1);
            Railing(new Vector2(-VX, -VZ), new Vector2(-VX, VZ), F1);
            Railing(new Vector2(VX, -VZ), new Vector2(VX, VZ), F1);

            // info desk
            B.Cyl(stat, new Vector3(0, 0.6f, 0), 1.6f, 1.1f, mWhite, true, null, "InfoDesk");
            B.Cyl(stat, new Vector3(0, 1.17f, 0), 1.7f, 0.06f, mWoodDark, false);
            B.Sign(stat, "DANIŞMA", new Vector3(0, 2.4f, 1.0f), Vector3.forward, 3f, 0.7f, new Color(0.85f, 0.33f, 0.18f), Color.white);
            B.Sign(stat, "DANIŞMA", new Vector3(0, 2.4f, -1.0f), Vector3.back, 3f, 0.7f, new Color(0.85f, 0.33f, 0.18f), Color.white);
            B.Box(stat, new Vector3(0, 1.8f, 0), new Vector3(0.08f, 1.3f, 0.08f), mMetal, false);

            foreach (float x in new[] { -32f, -9f, 9f, 32f }) Planter(stat, new Vector3(x, 0.06f, 0), 1.4f);
            Bench(stat, new Vector3(-13f, 0.06f, 4.5f), Quaternion.identity);
            Bench(stat, new Vector3(13f, 0.06f, 4.5f), Quaternion.identity);
            Bench(stat, new Vector3(-27f, 0.06f, -4.5f), Quaternion.identity);
            Bench(stat, new Vector3(27f, 0.06f, 4.5f), Quaternion.identity);

            // hanging banners
            void Banner(float x, string text, Color c)
            {
                B.Sign(stat, text, new Vector3(x, 9.4f, 0.03f), Vector3.forward, 9f, 2.2f, c, Color.white);
                B.Sign(stat, text, new Vector3(x, 9.4f, -0.03f), Vector3.back, 9f, 2.2f, c, Color.white);
                B.Box(stat, new Vector3(x - 4f, 11.4f, 0), new Vector3(0.03f, 1.8f, 0.03f), mDark, false);
                B.Box(stat, new Vector3(x + 4f, 11.4f, 0), new Vector3(0.03f, 1.8f, 0.03f), mDark, false);
            }
            Banner(0f, "HOŞ GELDİNİZ", new Color(0.85f, 0.33f, 0.18f));
            Banner(-28f, "BÜYÜK İNDİRİM %50", new Color(0.8f, 0.1f, 0.25f));
            Banner(28f, "YENİ SEZON", new Color(0.12f, 0.35f, 0.7f));
        }

        void BuildEscalator(float x, float zLow, float zHigh, bool up)
        {
            float dz = zHigh - zLow, dir = Mathf.Sign(dz), run = Mathf.Abs(dz);
            float len = Mathf.Sqrt(run * run + F1 * F1);
            var g = new GameObject(up ? "Escalator Up" : "Escalator Down").transform;
            g.SetParent(dyn, false);
            g.position = new Vector3(x, F1 / 2, (zLow + zHigh) / 2);
            g.rotation = Quaternion.LookRotation(new Vector3(0, F1, dz).normalized, Vector3.up);

            var stepMat = new Material(B.Lit(Color.white, 0.5f, 0.4f, Tex.Steps(), new Vector2(1, len / 0.4f)));
            B.Box(g, new Vector3(0, -0.15f, 0), new Vector3(1.6f, 0.3f, len), stepMat, true, null, "Steps");
            foreach (float sx in new[] { -0.86f, 0.86f })
            {
                B.Box(g, new Vector3(sx, 0.55f, 0), new Vector3(0.05f, 1.0f, len), mGlass, true, null, "Balustrade", false);
                B.Box(g, new Vector3(sx, 1.07f, 0.15f), new Vector3(0.09f, 0.08f, len + 0.6f), mDark, false, null, "Handrail");
                B.Box(g, new Vector3(sx, -0.1f, 0), new Vector3(0.12f, 0.35f, len), mMetal, false, null, "Skirt");
            }
            B.Box(g, new Vector3(0, -0.75f, 0), new Vector3(1.95f, 0.9f, len), mMetal, false, null, "Truss");
            // block walking underneath + landing plate
            B.Box(stat, new Vector3(x, 1.05f, zLow + dir * run * 0.675f), new Vector3(1.95f, 2.1f, run * 0.65f), mMetal, true, null, "EscBase");
            B.Box(stat, new Vector3(x, 0.08f, zLow - dir * 0.8f), new Vector3(1.9f, 0.04f, 1.6f), mMetal, false, null, "Landing");
            B.Sign(stat, up ? "▲ 1. KAT" : "▼ ZEMİN KAT", new Vector3(x, 2.6f, zLow - dir * 0.3f), new Vector3(0, 0, -dir), 1.8f, 0.45f, new Color(0.1f, 0.1f, 0.12f), Color.white);

            var esc = g.gameObject.AddComponent<Escalator>();
            esc.x0 = x - 0.8f; esc.x1 = x + 0.8f; esc.zLow = zLow; esc.zHigh = zHigh; esc.rise = F1;
            esc.goesUp = up; esc.stepMat = stepMat;
        }

        // =================================================================== entrance + facade signs

        void BuildEntrance()
        {
            BuildCanopy();

            // automatic sliding doors
            var doors = new GameObject("Doors").transform;
            doors.SetParent(dyn, false);
            doors.position = new Vector3(EX, 0, R + 0.42f);
            var glass = B.Glass(new Color(0.7f, 0.85f, 0.95f), 0.3f);
            Transform Panel(float x)
            {
                var p = new GameObject("DoorPanel").transform;
                p.SetParent(doors, false);
                p.localPosition = new Vector3(x, 0, 0);
                B.Box(p, new Vector3(0, 2.25f, 0), new Vector3(3.95f, 4.4f, 0.05f), glass, false, null, "DoorGlass", false);
                B.Box(p, new Vector3(0, 0.05f, 0), new Vector3(4f, 0.1f, 0.1f), mMetal, false);
                B.Box(p, new Vector3(0, 4.45f, 0), new Vector3(4f, 0.1f, 0.1f), mMetal, false);
                B.Box(p, new Vector3(-1.95f, 2.25f, 0), new Vector3(0.08f, 4.4f, 0.1f), mMetal, false);
                B.Box(p, new Vector3(1.95f, 2.25f, 0), new Vector3(0.08f, 4.4f, 0.1f), mMetal, false);
                return p;
            }
            var sd = doors.gameObject.AddComponent<SlidingDoor>();
            sd.left = Panel(-2f); sd.right = Panel(2f);
            sd.leftClosed = new Vector3(-2f, 0, 0); sd.rightClosed = new Vector3(2f, 0, 0);
            sd.openOffset = new Vector3(3.8f, 0, 0);
            B.Box(stat, new Vector3(EX, 4.55f, R + 0.42f), new Vector3(8.4f, 0.15f, 0.25f), mMetal, false, null, "DoorHeader");

        }

        /// <summary>Small lobby behind the main doors; walking through its inner doors takes you into the mall.</summary>
        void BuildEntranceVestibule()
        {
            float z0 = R - 6f, z1 = R + 0.3f;
            B.Box(stat, new Vector3(EX - 4.2f, 2.3f, (z0 + z1) / 2), new Vector3(0.3f, 4.6f, z1 - z0), mInner, true, null, "VestibuleWall");
            B.Box(stat, new Vector3(EX + 4.2f, 2.3f, (z0 + z1) / 2), new Vector3(0.3f, 4.6f, z1 - z0), mInner, true, null, "VestibuleWall");
            B.Box(stat, new Vector3(EX, 4.65f, (z0 + z1) / 2), new Vector3(8.7f, 0.3f, z1 - z0), mCeiling, true, null, "VestibuleCeiling");
            B.Box(stat, new Vector3(EX, 2.3f, z0), new Vector3(8.7f, 4.6f, 0.3f), mInner, true, null, "VestibuleBack");
            B.Box(stat, new Vector3(EX, 4.48f, (z0 + z1) / 2), new Vector3(5f, 0.03f, 0.8f), mLightPanel, false, null, "VestibuleLight", false);
            // inner glass doors (always look open onto a bright mall) + welcome sign
            B.Box(stat, new Vector3(EX, 2.2f, z0 + 0.2f), new Vector3(5f, 4.2f, 0.05f), B.Unlit(new Color(0.96f, 0.93f, 0.86f)), false, null, "MallGlow", false);
            B.Box(stat, new Vector3(EX - 2.6f, 2.2f, z0 + 0.25f), new Vector3(0.12f, 4.4f, 0.12f), mMetal, false);
            B.Box(stat, new Vector3(EX + 2.6f, 2.2f, z0 + 0.25f), new Vector3(0.12f, 4.4f, 0.12f), mMetal, false);
            B.Sign(stat, "MARMARA FORUM'A HOŞ GELDİNİZ", new Vector3(EX, 4.1f, z0 + 0.3f), Vector3.forward, 6f, 0.5f, new Color(0.12f, 0.13f, 0.16f), new Color(0.95f, 0.55f, 0.2f));
            PLight(new Vector3(EX, 4f, (z0 + z1) / 2), 9f, 4f);
            var portal = new GameObject("EnterPortal").AddComponent<MallPortal>();
            portal.transform.SetParent(dyn, false);
            portal.area = new Bounds(new Vector3(EX, 1.5f, z0 + 1.6f), new Vector3(8f, 4f, 2.4f));
            portal.target = InteriorSpawn; portal.targetYaw = 0f;
        }

        // ---- the rounded +x end rises above the roof line: the white bands sweep up and a round roof disc overhangs (street view)
        void BuildCrown()
        {
            const float EH = 4.5f;
            float E(float a) => a > 65f ? EH * Mathf.SmoothStep(0f, 1f, (90f - a) / 25f) : (a < -60f ? EH * Mathf.SmoothStep(0f, 1f, (a + 90f) / 30f) : EH);
            var mat = B.DoubleSided(B.Lit(Color.white, 0.3f, 0, Tex.Facade(false)));
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float rr = R + 0.3f, y0 = H - 0.75f; int n = 0;
            for (float a = 90f; a >= -90f; a -= 2f, n++)
            {
                var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad));
                var p = new Vector3(L, 0, 0) + d * rr; float y1 = H + E(a) - 0.01f;
                v.Add(new Vector3(p.x, y0, p.z)); v.Add(new Vector3(p.x, y1, p.z));
                float u = (90f - a) * Mathf.Deg2Rad * rr / 12f;
                uv.Add(new Vector2(u, (y0 - E(a)) / 14f)); uv.Add(new Vector2(u, 1f));   // the white top band rides up with the wall
                if (n > 0) { int k = (n - 1) * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
            }
            var mesh = new Mesh { name = "Crown" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Crown"); go.transform.SetParent(stat, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            // overhanging round roof disc over the fully raised part
            var poly = new List<Vector2> { new Vector2(L, 0) };
            for (float a = -60f; a <= 65f; a += 5f) poly.Add(new Vector2(L, 0) + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * (R + 1.6f));
            B.Prism(stat, "CrownRoof", poly, H + EH - 0.1f, H + EH + 0.35f, mRoof, mWhite, 0.25f, false);
            for (float a = -55f; a <= 60f; a += 9f)
            {
                var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad));
                B.Sphere(stat, new Vector3(L, H + EH + 0.7f, 0) + d * (R - 1.5f), new Vector3(2.6f, 1.2f, 2.2f), mHedge, false, "CrownGreen");
            }
            B.Cyl(stat, new Vector3(L + 8f, H + EH + 2.5f, -4f), 0.06f, 5f, mMetal, false, null, "CrownMast", false);
        }

        // ---- the -x end: bronze mesh-clad drum over a blue glass band, railing on top, sitting on a grass slope with trees
        void BuildDrumEnd()
        {
            var rail = B.Lit(new Color(0.75f, 0.76f, 0.78f), 0.5f, 0.7f);
            var grass = B.Lit(Color.white, 0.05f, 0, Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5));
            var c = new Vector3(-L, 0, 0);
            const float da = 4f;
            for (float a = 90f; a < 270f; a += da)
            {
                float am = (a + da / 2) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
                var rot = Quaternion.LookRotation(dir);
                // grass slope around the base (smooth: tilted slabs from the facade down to the ground)
                if (a < 250f)
                {
                    float r0 = R + 0.2f, r1 = dir.z > 0.05f ? Mathf.Min(R + 9f, 35f / dir.z) : R + 9f, h0 = Mathf.Min(3.2f, (r1 - r0) * 0.55f);
                    float len = Mathf.Sqrt((r1 - r0) * (r1 - r0) + h0 * h0);
                    var mid = c + dir * ((r0 + r1) / 2) + Vector3.up * (h0 / 2);
                    var srot = Quaternion.LookRotation(dir * (r1 - r0) - Vector3.up * h0, Vector3.up);
                    B.Box(stat, mid - (srot * Vector3.up) * 0.5f, new Vector3((r1 + 0.5f) * da * Mathf.Deg2Rad + 0.1f, 1f, len), grass, true, srot, "DrumSlope");
                    if (Mathf.Repeat(a, 12f) < 0.1f) Tree(c + dir * Mathf.Lerp(r0 + 1f, r1 - 1f, Rnd()) + Vector3.up * 0.8f, Rnd(1.1f, 1.6f));
                    if (Mathf.Repeat(a, 8f) < 0.1f)
                        B.Box(stat, c + dir * (r1 + 0.6f) + Vector3.up * 0.5f, new Vector3((r1 + 0.6f) * da * Mathf.Deg2Rad * 2f, 1.0f, 1.3f), mHedge, false, rot, "DrumHedge");
                }
            }
            BuildDrumTower(rail);
            // banner pole on the slope
            var bp = new Vector3(-L - 6f, 0, R + 6.5f);
            B.Cyl(stat, bp + Vector3.up * 5f, 0.12f, 10f, mMetal, true, null, "BannerPole");
            B.Box(stat, bp + new Vector3(0.6f, 6f, 0.15f), new Vector3(1.4f, 3.2f, 0.04f), B.Lit(Color.white, 0.3f, 0, Tex.Screen(7)), false, null, "Banner");
            // dense hedge + trees along the sidewalk in front of the drum and the entrance's right side
            for (float x = -L - 8f; x < EX - 9f; x += 3f)
                B.Box(stat, new Vector3(x, 0.75f, SW0 - 2.2f), new Vector3(3.1f, 1.2f, 1.6f), mHedge, false, null, "FrontHedge");
        }

        // ---- the tall round drum: a slightly flaring bronze-mesh cylinder rising well above the mall roof,
        //      glass band under it, white soffit, roof disc and a fine railing around the top (street view)
        // fotograftaki gibi: genis ve yuksek (ust kenari AVM'nin cok uzerinde), disa dogru acilan govde
        const float DR0 = R + 0.35f, DR1 = R + 4.6f, DY0 = 5f, DY1 = H + 15f;
        void BuildDrumTower(Material rail)
        {
            var c = new Vector2(-L, 0);
            // koyu kiremit-kahve kaplama (fotograf: aksamustu koyu kirmizimsi), uzerinde turuncu isik seritleri ve yildizlar
            var mesh = B.DoubleSided(B.Lit(Color.white, 0.35f, 0.15f, Tex.Noise("drumred", new Color(0.34f, 0.15f, 0.11f), 0.12f, 128, 11)));
            float Rad(float y) => Mathf.Lerp(DR0, DR1, (y - DY0) / (DY1 - DY0));
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            const int segs = 120; float circ = 2 * Mathf.PI * DR1;
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                // inside the main building the drum only starts above the roof, so it never cuts the interior
                bool overMall = (c + d * DR1).x > -L + 0.5f;
                float y0 = overMall ? ROOF1 : DY0;
                var b = c + d * Rad(y0); var t = c + d * DR1;
                v.Add(new Vector3(b.x, y0, b.y)); v.Add(new Vector3(t.x, DY1, t.y));
                float u = i / (float)segs * circ / 4f;
                uv.Add(new Vector2(u, y0 / 4f)); uv.Add(new Vector2(u, DY1 / 4f));
                if (i < segs) { int k = i * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
            }
            var m = new Mesh { name = "DrumTower" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject("DrumTower"); go.transform.SetParent(stat, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mesh;
            go.AddComponent<MeshCollider>().sharedMesh = m;

            // roof disc + white top band
            var disc = new List<Vector2>();
            for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2f; disc.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (DR1 - 0.05f)); }
            B.Prism(stat, "DrumRoof", disc, DY1 - 0.4f, DY1 - 0.1f, mRoof, mWhite, 0.25f, false);
            // white soffit where the glass band meets the drum (outside part only)
            var inn = new List<Vector2>(); var outr = new List<Vector2>();
            for (float a = 90f; a <= 270f; a += 3f)
            {
                var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                inn.Add(c + d * (R - 0.05f)); outr.Add(c + d * (DR0 + 0.05f));
            }
            B.Strip(stat, "DrumSoffit", outr, inn, DY0, mWhite, 0.2f);
            B.Strip(stat, "DrumSoffitTop", inn, outr, DY0 + 0.02f, mWhite, 0.2f);
            // railing around the top: dense thin posts + two rails
            const float da = 2f;
            for (float a = 0; a < 360f; a += da)
            {
                float am = (a + da / 2) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
                var rot = Quaternion.LookRotation(dir);
                var rp = new Vector3(c.x, 0, c.y) + dir * (DR1 - 0.15f);
                float seg = (DR1 - 0.15f) * da * Mathf.Deg2Rad + 0.03f;
                B.Box(stat, rp + Vector3.up * (DY1 + 1.3f), new Vector3(seg, 0.07f, 0.07f), rail, false, rot, "DrumRail", false);
                B.Box(stat, rp + Vector3.up * (DY1 + 0.6f), new Vector3(seg, 0.05f, 0.05f), rail, false, rot, "DrumRail", false);
                for (int k = 0; k < 3; k++)
                    B.Box(stat, rp + Vector3.up * (DY1 + 0.65f) + rot * Vector3.right * ((k - 1) * seg / 3f), new Vector3(0.035f, 1.3f, 0.035f), rail, false, rot, "DrumRailPost", false);
            }
            // a mast on the roof
            B.Cyl(stat, new Vector3(c.x + 4f, DY1 + 3f, c.y), 0.08f, 6f, mMetal, false, null, "RoofMast", false);
            DrumLights(c, Rad);
        }

        /// <summary>Silindirin dis yuzu (fotograftaki gibi): yatay turuncu isik cizgileri (kesik kesik), parlak sari-turuncu
        /// yildiz susleri ve en ustte cam halka (ince dikmelerle). Rastgele sayi kullanmaz (dunyanin geri kalani degismesin).</summary>
        void DrumLights(Vector2 c, System.Func<float, float> rad)
        {
            var led = B.Unlit(new Color(1f, 0.5f, 0.15f));
            var star = B.Unlit(new Color(1f, 0.78f, 0.35f));
            var glass = B.Glass(new Color(0.55f, 0.68f, 0.78f), 0.55f);
            var frame = B.Lit(new Color(0.2f, 0.2f, 0.22f), 0.4f, 0.5f);
            float Hash(float a, float b) { float h = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return h - Mathf.Floor(h); }
            bool Outside(float ang) { var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); return (c + d * DR1).x <= -L + 0.5f; }
            // isik cizgileri: her satirda acisi kayan kesik cizgiler
            int row = 0;
            for (float y = DY0 + 3f; y < DY1 - 5f; y += 3.1f, row++)
            {
                float r = rad(y) + 0.08f;
                float step = 4.4f / r;   // ~4.4 m'de bir yuva
                for (float a = 0f; a < Mathf.PI * 2f; a += step)
                {
                    float am = a + row * 0.37f;
                    bool above = y > ROOF1 + 0.5f;
                    if (!above && !Outside(am)) continue;
                    if (Hash(row, a * 10f) < 0.45f) continue;
                    float len = 1.4f + 1.8f * Hash(a * 3f, row + 7f);
                    var dir = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
                    B.Box(stat, new Vector3(c.x, y, c.y) + dir * r, new Vector3(len, 0.22f, 0.06f), led, false, Quaternion.LookRotation(dir), "DrumLed", false);
                }
            }
            // yildizlar: sekiz kollu (dort ince cubuk), disa bakan yuzde dagilmis
            var spots = new[] { new Vector2(128f, 0.55f), new Vector2(150f, 0.3f), new Vector2(172f, 0.7f), new Vector2(195f, 0.42f), new Vector2(218f, 0.62f), new Vector2(240f, 0.35f), new Vector2(262f, 0.58f), new Vector2(108f, 0.4f) };
            foreach (var s in spots)
            {
                float am = s.x * Mathf.Deg2Rad, y = Mathf.Lerp(DY0 + 5f, DY1 - 7f, s.y);
                var dir = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
                var p = new Vector3(c.x, y, c.y) + dir * (rad(y) + 0.14f);
                var face = Quaternion.LookRotation(dir);
                for (int k = 0; k < 4; k++)
                    B.Box(stat, p, new Vector3(k % 2 == 0 ? 3.2f : 2.2f, 0.26f, 0.05f), star, false, face * Quaternion.Euler(0, 0, k * 45f), "DrumStar", false);
                B.Box(stat, p, new Vector3(0.7f, 0.7f, 0.07f), star, false, face * Quaternion.Euler(0, 0, 45f), "DrumStarCore", false);
            }
            // en ustte cam halka: govdenin ust 3.5 m'si cam + koyu dikmeler
            const int segs = 96;
            float y0 = DY1 - 3.6f, y1 = DY1 - 0.4f, rg = DR1 + 0.06f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(new Vector3(c.x, y0, c.y) + d * rg); v.Add(new Vector3(c.x, y1, c.y) + d * rg);
                uv.Add(new Vector2(i, 0)); uv.Add(new Vector2(i, 1));
                if (i < segs) { int k = i * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
            }
            var gm = new Mesh { name = "DrumGlassRing" };
            gm.SetVertices(v); gm.SetUVs(0, uv); gm.SetTriangles(tri, 0); gm.RecalculateNormals(); gm.RecalculateBounds();
            var go = new GameObject("DrumGlassRing"); go.transform.SetParent(stat, false);
            go.AddComponent<MeshFilter>().sharedMesh = gm;
            go.AddComponent<MeshRenderer>().sharedMaterial = B.DoubleSided(glass);
            for (int i = 0; i < segs; i += 2)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                B.Box(stat, new Vector3(c.x, (y0 + y1) / 2f, c.y) + d * (rg + 0.05f), new Vector3(0.12f, y1 - y0, 0.12f), frame, false, Quaternion.LookRotation(d), "DrumMullion", false);
            }
            foreach (float yy in new[] { y0, y1 })
                for (int i = 0; i < segs; i++)
                {
                    float a = (i + 0.5f) / segs * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    B.Box(stat, new Vector3(c.x, yy, c.y) + d * (rg + 0.05f), new Vector3(rg * Mathf.PI * 2f / segs + 0.05f, 0.18f, 0.14f), frame, false, Quaternion.LookRotation(d), "DrumBand", false);
                }
        }

        // ---- flat glass + steel canopy over the entrance, reaching out over the sidewalk (as in street view)
        void BuildCanopy()
        {
            float x0 = EX - 9f, x1 = EX + 9f, zIn = R + 0.35f, zOut = R + 7.5f, yIn = 5.3f, yOut = 4.6f;
            var steel = B.Lit(new Color(0.55f, 0.58f, 0.62f), 0.6f, 0.8f);
            var cGlass = B.Glass(new Color(0.8f, 0.9f, 0.95f), 0.3f);
            float run = zOut - zIn, drop = yIn - yOut, slope = Mathf.Sqrt(run * run + drop * drop);
            var rot = Quaternion.LookRotation(new Vector3(0, -drop, run).normalized);
            var mid = new Vector3(EX, (yIn + yOut) / 2, (zIn + zOut) / 2);
            B.Box(stat, mid, new Vector3(x1 - x0, 0.35f, slope), mWhite, false, rot, "CanopySlab");
            for (float x = x0; x <= x1 + 0.01f; x += 2.25f)
                B.Box(stat, new Vector3(x, mid.y - 0.12f, mid.z), new Vector3(0.14f, 0.28f, slope), steel, false, rot, "CanopyBeam");
            B.Box(stat, new Vector3(EX, yOut - 0.1f, zOut), new Vector3(x1 - x0 + 0.2f, 0.4f, 0.25f), steel, false, null, "CanopyFascia");
            B.Box(stat, new Vector3(EX, yIn - 0.1f, zIn + 0.1f), new Vector3(x1 - x0, 0.3f, 0.2f), steel, false, null, "CanopyWallBeam");
            foreach (float x in new[] { x0 + 1f, EX, x1 - 1f })
            {
                var a = new Vector3(x, 8.6f, R + 0.35f); var b = new Vector3(x, yOut + 0.1f, zOut - 0.3f);
                B.Box(stat, (a + b) / 2, new Vector3(0.06f, 0.06f, (b - a).magnitude), steel, false, Quaternion.LookRotation(b - a), "TieRod");
            }
            for (float x = EX - 6f; x <= EX + 6.01f; x += 1.5f)
                if (Mathf.Abs(x - EX) > 4.2f) B.Box(stat, new Vector3(x, 2.2f, R + 0.42f), new Vector3(0.08f, 4.4f, 0.12f), steel, false, null, "Mullion");
            B.Box(stat, new Vector3(EX - 5.1f, 2.2f, R + 0.4f), new Vector3(1.8f, 4.4f, 0.05f), cGlass, true, null, "SideGlass", false);
            B.Box(stat, new Vector3(EX + 5.1f, 2.2f, R + 0.4f), new Vector3(1.8f, 4.4f, 0.05f), cGlass, true, null, "SideGlass", false);
            B.Sign(stat, "marmara forum", new Vector3(EX, yOut - 0.1f, zOut + 0.14f), Vector3.forward, 6f, 0.36f, new Color(0, 0, 0, 0), Color.white, true, 30);
            PLight(new Vector3(EX, 4.2f, R + 4f), 12f, 5f);
            B.Cyl(stat, new Vector3(EX + 11f, 7f, SW0 + 1f), 0.16f, 14f, mDark, true, null, "TallLamp");
            B.Box(stat, new Vector3(EX + 11f, 13.9f, SW0 + 1f), new Vector3(0.5f, 0.25f, 1.6f), B.Unlit(new Color(1f, 0.96f, 0.85f)), false, null, "TallLampHead", false);
        }

        // ---- bronze glass block on the roof with greenery (behind the logo)
        void BuildRoofBlock()
        {
            float x0 = -40f, x1 = -8f, zBack = 2f, zFront = R - 2.2f, y0 = ROOF1, y1 = H + 7.5f;
            var bronzeBody = B.Lit(new Color(0.25f, 0.2f, 0.15f), 0.6f, 0.2f);
            B.Box(stat, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (zBack + zFront) / 2), new Vector3(x1 - x0, y1 - y0, zFront - zBack), bronzeBody, true, null, "BronzeBlock");
            var skinF = B.Lit(Color.white, 0.75f, 0.25f, Tex.Bronze(), new Vector2((x1 - x0) / 6f, (y1 - y0) / 6f));
            var skinS = B.Lit(Color.white, 0.75f, 0.25f, Tex.Bronze(), new Vector2((zFront - zBack) / 6f, (y1 - y0) / 6f));
            B.Quad(stat, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, zFront + 0.02f), Vector3.forward, new Vector2(x1 - x0, y1 - y0), skinF, "BronzeSkin");
            B.Quad(stat, new Vector3(x1 + 0.02f, (y0 + y1) / 2, (zBack + zFront) / 2), Vector3.right, new Vector2(zFront - zBack, y1 - y0), skinS, "BronzeSkin");
            B.Quad(stat, new Vector3(x0 - 0.02f, (y0 + y1) / 2, (zBack + zFront) / 2), Vector3.left, new Vector2(zFront - zBack, y1 - y0), skinS, "BronzeSkin");
            B.Box(stat, new Vector3((x0 + x1) / 2, y1 + 0.15f, (zBack + zFront) / 2), new Vector3(x1 - x0 + 0.3f, 0.3f, zFront - zBack + 0.3f), mWhite, false, null, "BronzeCap");
            // greenery on top
            for (float x = x0 + 1f; x < x1; x += 2.4f)
                for (float z = zBack + 1f; z < zFront; z += 4f)
                {
                    float sc = Rnd(1.6f, 3f);
                    B.Sphere(stat, new Vector3(x + Rnd(-0.6f, 0.6f), y1 + 0.6f + sc * 0.25f, z + Rnd(-1f, 1f)), new Vector3(sc, sc * 0.8f, sc), Rnd() < 0.5f ? mHedge : mLeaf, false, "RoofBush");
                }
            // small greenery tier on the left part of the roof (lower, like the photo)
            for (float x = -4f; x < 40f; x += 2.8f)
            {
                float sc = Rnd(1.5f, 2.6f);
                B.Sphere(stat, new Vector3(x, H + 1.3f, R - Rnd(2f, 4f)), new Vector3(sc, sc * 0.9f, sc), Rnd() < 0.5f ? mHedge : mLeaf, false, "RoofBush");
            }
        }

        // ---- 8 pointed decorative star (gold outer, blue inner) facing +z
        void Star(Vector3 pos, float size, Transform parent = null)
        {
            parent = parent ? parent : stat;
            List<Vector2> StarPoly(float ro, float ri, int pts)
            {
                var l = new List<Vector2>();
                for (int i = 0; i < pts * 2; i++)
                {
                    float a = Mathf.PI / 2 + i * Mathf.PI / pts;
                    float r = i % 2 == 0 ? ro : ri;
                    l.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
                }
                return l;
            }
            var gold = B.Lit(new Color(0.95f, 0.72f, 0.22f), 0.8f, 0.9f);
            var blue = B.Unlit(new Color(0.25f, 0.65f, 1f));
            var g1 = B.Prism(parent, "StarGold", StarPoly(size, size * 0.42f, 8), 0f, 0.12f, gold, gold, 1f, false);
            g1.transform.localPosition = pos;
            g1.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var g2 = B.Prism(parent, "StarBlue", StarPoly(size * 0.68f, size * 0.3f, 8), 0f, 0.12f, blue, blue, 1f, false);
            g2.transform.localPosition = pos + new Vector3(0, 0, 0.08f);
            g2.transform.localRotation = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 22.5f, 0);
            var g3 = B.Prism(parent, "StarCore", StarPoly(size * 0.22f, size * 0.1f, 4), 0f, 0.12f, B.Unlit(Color.white), B.Unlit(Color.white), 1f, false);
            g3.transform.localPosition = pos + new Vector3(0, 0, 0.16f);
            g3.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        void BuildMainLogoAndStars(float zf)
        {
            // big "marmara forum" logo on the dark glass above the entrance
            var light = new Color(0.86f, 0.89f, 0.93f);
            var navyTxt = new Color(0.12f, 0.2f, 0.36f);
            B.Cyl(stat, new Vector3(EX + 4.6f, 11.6f, zf + 0.02f), 1.35f, 0.14f, B.Lit(new Color(0.08f, 0.55f, 0.85f), 0.7f), false, Quaternion.Euler(90, 0, 0), "MainLogo");
            Star(new Vector3(EX + 4.6f, 11.6f, zf + 0.1f), 1.0f);
            B.Sign(stat, "marmara", new Vector3(EX + 0.4f, 12.2f, zf), Vector3.forward, 6f, 1.0f, new Color(0, 0, 0, 0), navyTxt, false, 90);
            B.Sign(stat, "FORUM", new Vector3(EX + 0.4f, 11.0f, zf), Vector3.forward, 6f, 1.4f, new Color(0, 0, 0, 0), navyTxt, true, 130);

            // decorative stars on the facade
            var stars = new (float x, float y, float s)[]
            {
                (-6f, 8.4f, 1.1f), (-3f, 6.0f, 1.3f), (-8.5f, 6.4f, 1.6f),
            };
            foreach (var st in stars) Star(new Vector3(st.x, st.y, zf + 0.05f), st.s);
            // a couple on the round corner (blue glass part)
            foreach (float deg in new float[0])
            {
                float a = deg * Mathf.Deg2Rad;
                var p = new Vector3(-L + (R + 0.4f) * Mathf.Cos(a), 9.5f, (R + 0.4f) * Mathf.Sin(a));
                var holder = new GameObject("StarHolder").transform;
                holder.SetParent(stat, false);
                holder.position = p;
                holder.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                Star(Vector3.zero, 1.4f, holder);
            }
        }

        void BuildFacadeSigns()
        {
            float zf = R + 0.33f;
            var navy = new Color(0.12f, 0.2f, 0.42f);
            // logo on the orange part: blue circle with star, then the name (reads left->right for the viewer)
            B.Cyl(stat, new Vector3(21f, 9.1f, zf), 1.45f, 0.12f, B.Lit(new Color(0.1f, 0.5f, 0.8f), 0.6f), false, Quaternion.Euler(90, 0, 0), "Logo");
            Star(new Vector3(21f, 9.1f, zf + 0.08f), 1.1f);
            B.Sign(stat, "marmara", new Vector3(12.5f, 9.85f, zf), Vector3.forward, 14f, 1.4f, new Color(0, 0, 0, 0), navy, false, 130);
            B.Sign(stat, "FORUM", new Vector3(12.5f, 8.55f, zf), Vector3.forward, 14f, 1.6f, new Color(0, 0, 0, 0), navy, true, 160);
            B.Sign(stat, "KAFE", new Vector3(31f, 9.2f, zf), Vector3.forward, 4f, 0.8f, new Color(0, 0, 0, 0), navy, true, 70);
            B.Box(stat, new Vector3(26.5f, 9.2f, zf), new Vector3(2.6f, 0.7f, 0.1f), mWhite, false, null, "SmallSign");

            // red electronics sign: top-left for the viewer
            B.Box(stat, new Vector3(39f, 12.2f, zf), new Vector3(9.2f, 1.9f, 0.15f), B.Lit(new Color(0.85f, 0.05f, 0.08f), 0.4f), false, null, "SignBox");
            B.Sign(stat, "MEGAMARKET", new Vector3(39f, 12.2f, zf + 0.09f), Vector3.forward, 8.6f, 1.6f, new Color(0, 0, 0, 0), Color.white, true, 120);

            B.Sign(stat, "TRENDY   NOVA", new Vector3(26f, 12.2f, zf), Vector3.forward, 13f, 1.4f, new Color(0, 0, 0, 0), new Color(0.82f, 0.12f, 0.15f), true, 130);
            // roll-up loading door at ground level near the +x end
            B.Box(stat, new Vector3(41f, 1.8f, zf), new Vector3(5f, 3.4f, 0.1f), B.Lit(new Color(0.55f, 0.56f, 0.58f), 0.4f, 0.5f, Tex.Steps()), false, null, "LoadingDoor");
            // hypermarket text + "S A" dots under the logo
            B.Sign(stat, "HİPERMARKET", new Vector3(16f, 5.55f, zf), Vector3.forward, 16f, 2.3f, new Color(0, 0, 0, 0), new Color(0.12f, 0.28f, 0.72f), true, 180);
            B.Cyl(stat, new Vector3(4.6f, 5.55f, zf), 1.0f, 0.1f, B.Lit(new Color(0.12f, 0.28f, 0.72f), 0.6f), false, Quaternion.Euler(90, 0, 0), "Dot");
            B.Cyl(stat, new Vector3(2.2f, 5.55f, zf), 1.0f, 0.1f, B.Lit(new Color(0.12f, 0.28f, 0.72f), 0.6f), false, Quaternion.Euler(90, 0, 0), "Dot");
            B.Sign(stat, "S", new Vector3(4.6f, 5.55f, zf + 0.07f), Vector3.forward, 1.6f, 1.6f, new Color(0, 0, 0, 0), Color.white, true, 120);
            B.Sign(stat, "A", new Vector3(2.2f, 5.55f, zf + 0.07f), Vector3.forward, 1.6f, 1.6f, new Color(0, 0, 0, 0), Color.white, true, 120);

            // store names on the orange part with glass ribbons
            B.Sign(stat, "BUTİK   MODA   SPOR", new Vector3(-5f, 7.3f, zf), Vector3.forward, 9f, 0.55f, new Color(0, 0, 0, 0), new Color(0.75f, 0.12f, 0.12f), true, 50);

            BuildMainLogoAndStars(zf);

            // back + sides
            B.Sign(stat, "marmara FORUM", new Vector3(0, 9.1f, -zf), Vector3.back, 26f, 2.6f, new Color(0, 0, 0, 0), navy, true, 220);
            foreach (var cs in new[] { (46f, "marmara", 11.2f, 0f), (40f, "forum", 9.8f, 0f), (62f, "A", 7.6f, 1f), (56f, "S", 7.4f, 1f) })
            {
                float ang = cs.Item1 * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var cp = new Vector3(L, cs.Item3, 0) + d * (R + 0.35f);
                if (cs.Item4 > 0)
                {
                    B.Cyl(stat, cp, 1.25f, 0.12f, B.Lit(new Color(0.12f, 0.28f, 0.72f), 0.6f), false, Quaternion.LookRotation(d) * Quaternion.Euler(90, 0, 0), "Dot");
                    B.Sign(stat, cs.Item2, cp + d * 0.08f, d, 2f, 2f, new Color(0, 0, 0, 0), Color.white, true, 150);
                }
                else B.Sign(stat, cs.Item2, cp, d, 9f, 1.5f, new Color(0, 0, 0, 0), Color.white, false, 140);
            }
            B.Sign(stat, "marmara FORUM", new Vector3(-L - R - 0.33f, 9.1f, 0), Vector3.left, 22f, 2.4f, new Color(0, 0, 0, 0), navy, true, 200);
        }

        // =================================================================== roads, parking, cars

        Transform Car(Transform parent, Vector3 pos, float yaw, Color col, bool collider)
        {
            var g = new GameObject("Car").transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            LootSpots.Add(g.position + g.right * 1.5f + Vector3.up * 0.1f, "car");   // terk edilmis arabanin yaninda ganimet
            B.Box(g, new Vector3(0, 0.62f, 0), new Vector3(1.8f, 0.62f, 4.2f), B.Lit(col, 0.75f, 0.5f), collider, null, "Body");
            B.Box(g, new Vector3(0, 1.17f, -0.2f), new Vector3(1.6f, 0.52f, 2.2f), mCarGlass, false, null, "Cabin");
            B.Box(g, new Vector3(0, 1.44f, -0.2f), new Vector3(1.5f, 0.04f, 2.0f), B.Lit(col, 0.75f, 0.5f), false, null, "RoofTop");
            foreach (float sx in new[] { -0.82f, 0.82f })
            {
                foreach (float sz in new[] { -1.35f, 1.35f })
                    B.Cyl(g, new Vector3(sx, 0.36f, sz), 0.36f, 0.26f, mTire, false, Quaternion.Euler(0, 0, 90), "Wheel");
                B.Box(g, new Vector3(sx * 0.85f, 0.7f, 2.11f), new Vector3(0.35f, 0.15f, 0.03f), B.Unlit(new Color(1f, 0.98f, 0.85f)), false, null, "HeadLight", false);
                B.Box(g, new Vector3(sx * 0.85f, 0.75f, -2.11f), new Vector3(0.35f, 0.12f, 0.03f), B.Unlit(new Color(0.8f, 0.05f, 0.05f)), false, null, "TailLight", false);
            }
            return g;
        }

        static readonly Color[] carColors =
        {
            new Color(0.9f,0.9f,0.9f), new Color(0.1f,0.1f,0.1f), new Color(0.55f,0.57f,0.6f), new Color(0.7f,0.08f,0.08f),
            new Color(0.1f,0.25f,0.55f), new Color(0.95f,0.95f,0.95f), new Color(0.3f,0.32f,0.35f), new Color(0.8f,0.65f,0.2f),
        };

        void BuildRoadsAndParking()
        {
            BuildAvenue();
            BuildEmbankment();
            BuildEastEnd();
        }

        // ---------------------------------------------------------------------------------------------
        // Koşuyolu Cd. runs right in front of the mall: landscaping/slope -> wide sidewalk -> 3 lanes ->
        // wide median with railings -> 3 lanes -> far sidewalk.
        static readonly float JunctionX = L + Mathf.Cos(59f * Mathf.Deg2Rad) * (R + 0.35f);   // under the "S A" letters
        const float SW0 = 36f, AV0 = 40f, AV1 = 51f, AV2 = 66f, AV3 = 77f, XB = EX + 10f;

        void Chunked(string name, float x0, float x1, float z0, float z1, float y1, Material top, Material side, float uv)
        {
            for (float x = x0; x < x1; x += 50f)
                B.Prism(stat, name, B.Rect(x, z0, Mathf.Min(x + 50f, x1), z1), -0.3f, y1, top, side, uv);
        }

        void BuildAvenue()
        {
            var kerb = B.Lit(new Color(0.72f, 0.72f, 0.70f), 0.2f);
            var grassTop = B.Lit(Color.white, 0.05f, 0, Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5));
            Chunked("Sidewalk", -400f, L + Mathf.Sqrt((SX1 - L) * (SX1 - L) - SW0 * SW0) + 0.5f, SW0, AV0, 0.15f, mPaving, kerb, 0.25f);
            Chunked("Sidewalk", DnCX, 400f, SW0, AV0, 0.15f, mPaving, kerb, 0.25f);
            // (park tarafi kaldirim BuildParkAcross'ta parkin kenar cizgisi boyunca kuruluyor: katilma yolu ve kosede kivrilir)
            Chunked("Avenue", -400f, 400f, AV0, AV3, 0.04f, mAsphalt, mAsphalt, 0.1f);
            // staggered (S-shaped) crossing: near half at EX, far half at XB; a railed path zig-zags through the median
            float zm = (AV1 + AV2) / 2, hw = 2.5f, hp = 1.5f;
            float sg = Mathf.Sign(XB - EX), XL = Mathf.Min(EX, XB), XR = Mathf.Max(EX, XB);
            List<Vector2> RR(float xa, float za, float xb, float zb) => B.Rect(Mathf.Min(xa, xb), Mathf.Min(za, zb), Mathf.Max(xa, xb), Mathf.Max(za, zb));
            Chunked("Median", -400f, XL - hw, AV1, AV2, 0.32f, grassTop, kerb, 0.2f);
            // junction with İsmail Erez Blv.: the median opens for turning traffic, then a crossing refuge
            // crossing lines up with the "S A" letters on the curve, the median opening is at the side road's mouth
            float JCX = JunctionX, JX1 = 140f;
            Chunked("Median", XR + hw, JCX - 2.5f, AV1, AV2, 0.32f, grassTop, kerb, 0.2f);
            B.Prism(stat, "Refuge", B.Rect(JCX - 2.5f, AV1, JCX + 2.5f, AV2), -0.3f, 0.15f, mPaving, kerb);
            B.Cyl(stat, new Vector3(JCX + 2.5f, 0.075f, zm), (AV2 - AV1) / 2, 0.15f, mPaving, true, null, "RefugeNose");
            B.Cyl(stat, new Vector3(JX1, 0.16f, zm), (AV2 - AV1) / 2, 0.32f, grassTop, true, null, "MedianNose");
            // Fikret Yuzatli agzinda duz karsiya giden aciklik yok; refujun icinden kivrilarak sokaga giren sola donus yolu var (kullanicinin cizimi)
            Chunked("Median", JX1, TurnX0, AV1, AV2, 0.32f, grassTop, kerb, 0.2f);
            Chunked("Median", TurnX1, 400f, AV1, AV2, 0.32f, grassTop, kerb, 0.2f);
            BuildFikretTurn(grassTop, kerb);
            B.Prism(stat, "Median", RR(EX + sg * hw, AV1, XB + sg * hw, zm - hp), -0.3f, 0.32f, grassTop, kerb, 0.2f);
            B.Prism(stat, "Median", RR(EX - sg * hw, zm + hp, XB - sg * hw, AV2), -0.3f, 0.32f, grassTop, kerb, 0.2f);
            B.Prism(stat, "Refuge", RR(EX - hw, AV1, EX + hw, zm - hp), -0.3f, 0.15f, mPaving, kerb);
            B.Prism(stat, "Refuge", RR(XL - hw, zm - hp, XR + hw, zm + hp), -0.3f, 0.15f, mPaving, kerb);
            B.Prism(stat, "Refuge", RR(XB - hw, zm + hp, XB + hw, AV2), -0.3f, 0.15f, mPaving, kerb);

            // lane markings (3 lanes each way)
            foreach (float z in new[] { AV0 + 3.33f, AV0 + 6.66f, AV2 + 3.33f, AV2 + 6.66f })
                for (float x = -398f; x < 398f; x += 9f)
                {
                    if (Mathf.Abs(x - (z < AV1 ? EX : XB)) < 7f || Mathf.Abs(x - JunctionX) < 6f) continue;
                    B.Box(stat, new Vector3(x, 0.05f, z), new Vector3(3f, 0.01f, 0.15f), mLine, false, null, "LaneDash", false);
                }
            foreach (float z in new[] { AV0 + 0.35f, AV1 - 0.35f, AV2 + 0.35f, AV3 - 0.35f })
                for (float x = -395f; x < 395f; x += 50f)
                {
                    if (z > AV2 + 1f && x + 50f > MX0 && x < XC1 + CE) continue;   // park tarafi: katilma yolu ve ara sokak agzi (asagida)
                    // yan yolun agzinda cizgi yok
                    float ma = z < AV0 + 1f ? SideX(OffUp0, 36f) : 1000f, mb = z < AV0 + 1f ? DnCX : 1000f;
                    if (Mathf.Abs(z - AV1 + 0.35f) < 0.1f) { ma = TurnX0; mb = TurnXc; }               // donus seridine giris: kesik cizgi (BuildFikretTurn)
                    if (Mathf.Abs(z - AV2 - 0.35f) < 0.1f) { ma = TurnXc + 18f; mb = TurnX1; }         // donus yolu karsi seridi keser
                    foreach (var sg2 in new[] { new Vector2(x, Mathf.Min(x + 49.9f, ma)), new Vector2(Mathf.Max(x, mb), x + 49.9f) })
                        if (sg2.y - sg2.x > 0.2f)
                            B.Box(stat, new Vector3((sg2.x + sg2.y) / 2, 0.05f, z), new Vector3(sg2.y - sg2.x, 0.01f, 0.15f), mLine, false, null, "EdgeLine", false);
                }
            // park tarafi kenar cizgisi: katilma yoluna kadar duz, katilma yolu boyunca kesik (araclar karisir), sonra yine duz
            foreach (var seg in new[] { new Vector2(105f, MX0), new Vector2(209f, XC0), new Vector2(XC1, 255f) })
                B.Box(stat, new Vector3((seg.x + seg.y) / 2, 0.05f, AV3 - 0.35f), new Vector3(seg.y - seg.x, 0.01f, 0.15f), mLine, false, null, "EdgeLine", false);
            for (float x = MX0 + 1f; x < 208f; x += 4f)
                B.Box(stat, new Vector3(x, 0.05f, AV3 - 0.35f), new Vector3(2f, 0.01f, 0.15f), mLine, false, null, "MergeDash", false);

            // pedestrian crossing: white blocks with red paint between them, stop lines
            var redPaint = B.Lit(new Color(0.62f, 0.22f, 0.2f), 0.15f);
            foreach (var cw3 in new[] { new Vector3(AV0, AV1, EX), new Vector3(AV2, AV3, XB), new Vector3(AV0, AV1, JunctionX), new Vector3(AV2, AV3, JunctionX) })
            {
                var cw = new Vector2(cw3.x, cw3.y); float cx = cw3.z;
                if (Mathf.Abs(cx - JunctionX) < 0.1f)
                {
                    // signalised junction crossing: two dashed white lines (street view), no zebra blocks
                    foreach (float ox in new[] { -2.2f, 2.2f })
                        for (float z = cw.x + 0.3f; z < cw.y - 0.3f; z += 1.0f)
                            B.Box(stat, new Vector3(cx + ox, 0.052f, z + 0.25f), new Vector3(0.25f, 0.01f, 0.5f), mLine, false, null, "CrossDash", false);
                    B.Box(stat, new Vector3(cx - 3.6f, 0.05f, (cw.x + cw.y) / 2), new Vector3(0.4f, 0.01f, cw.y - cw.x - 0.4f), mLine, false, null, "StopLine", false);
                    continue;
                }
                B.Box(stat, new Vector3(cx, 0.045f, (cw.x + cw.y) / 2), new Vector3(5f, 0.01f, cw.y - cw.x - 0.2f), redPaint, false, null, "CrossingPaint", false);
                for (float z = cw.x + 0.5f; z < cw.y - 0.3f; z += 1.0f)
                {
                    B.Box(stat, new Vector3(cx - 1.9f, 0.052f, z), new Vector3(1.2f, 0.01f, 0.5f), mLine, false, null, "Zebra", false);
                    B.Box(stat, new Vector3(cx + 1.9f, 0.052f, z), new Vector3(1.2f, 0.01f, 0.5f), mLine, false, null, "Zebra", false);
                }
                B.Box(stat, new Vector3(cx - 4f, 0.05f, (cw.x + cw.y) / 2), new Vector3(0.4f, 0.01f, cw.y - cw.x - 0.4f), mLine, false, null, "StopLine", false);
                B.Box(stat, new Vector3(cx + 4f, 0.05f, (cw.x + cw.y) / 2), new Vector3(0.4f, 0.01f, cw.y - cw.x - 0.4f), mLine, false, null, "StopLine", false);
            }

            // railings: both edges of the median and the far sidewalk (gaps at the crossing)
            var rail = B.Lit(new Color(0.6f, 0.62f, 0.64f), 0.5f, 0.7f);
            void RailLine(Vector3 p0, Vector3 p1)
            {
                var d = p1 - p0; float len = d.magnitude; if (len < 0.3f) return;
                var dirN = d / len; var rot = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dirN));
                var mid = (p0 + p1) / 2;
                B.Box(stat, mid + Vector3.up * 1.1f, new Vector3(len, 0.06f, 0.06f), rail, true, rot, "Railing");
                B.Box(stat, mid + Vector3.up * 0.35f, new Vector3(len, 0.05f, 0.05f), rail, false, rot, "Railing");
                for (float t = 0; t <= len + 0.01f; t += 2f)
                    B.Box(stat, p0 + dirN * t + Vector3.up * 0.65f, new Vector3(0.06f, 1.0f, 0.06f), rail, false, rot, "RailPost");
                for (float t = 0.12f; t < len; t += 0.14f)
                    B.Box(stat, p0 + dirN * t + Vector3.up * 0.72f, new Vector3(0.02f, 0.72f, 0.02f), rail, false, rot, "RailBar", false);
            }
            Vector3 V(float x, float z) => new Vector3(x, 0.32f, z);
            float zA = AV1 + 0.4f, zB = AV2 - 0.4f;
            // the S path inside the median
            float hs = sg * hw;
            RailLine(V(EX + hs, zA), V(EX + hs, zm - hp)); RailLine(V(EX + hs, zm - hp), V(XB + hs, zm - hp));
            RailLine(V(XB + hs, zm - hp), V(XB + hs, zB));
            RailLine(V(EX - hs, zA), V(EX - hs, zm + hp)); RailLine(V(EX - hs, zm + hp), V(XB - hs, zm + hp));
            RailLine(V(XB - hs, zm + hp), V(XB - hs, zB));

            // traffic lights with long curved arms over the lanes (near sidewalk, median, far side)
            TrafficLight(new Vector3(EX - sg * 5.5f, 0.15f, AV0 - 0.8f), 1f);
            TrafficLight(new Vector3(XB + sg * 5.5f, 0.2f, AV2 - 0.9f), 1f);
            TrafficLight(new Vector3(EX - sg * 5.5f, 0.2f, AV1 + 0.9f), -1f);
            TrafficLight(new Vector3(XB + sg * 5.5f, 0.15f, AV3 + 0.8f), -1f);
            // junction signals: on the median nose (both directions) and on the park side
            TrafficLight(new Vector3(JunctionX + 3.2f, 0.15f, AV1 + 1.2f), -1f);
            TrafficLight(new Vector3(JunctionX + 3.2f, 0.15f, AV2 - 1.2f), 1f);
            TrafficLight(new Vector3(JunctionX + 5.5f, 0.15f, AV3 + 0.8f), -1f);
            TrafficLight(new Vector3(JunctionX - 3.5f, 0.15f, AV0 - 0.8f), 1f);
            var palm = new Vector3(JunctionX - 12f, 0.2f, (AV1 + AV2) / 2 + 2f);
            B.Cyl(stat, palm + Vector3.up * 3.5f, 0.28f, 7f, mTrunk, true, null, "PalmTrunk");
            for (int i = 0; i < 8; i++)
                B.Box(stat, palm + Vector3.up * 7f + Quaternion.Euler(0, i * 45f, 0) * new Vector3(0, 0, 1.4f), new Vector3(0.5f, 0.08f, 3f), mLeaf, false,
                    Quaternion.Euler(25f, i * 45f, 0), "PalmLeaf", false);
            var fy = new Vector3(JunctionX - 9f, 0.15f, AV3 + 1.4f);
            B.Cyl(stat, fy + Vector3.up * 1.7f, 0.05f, 3.4f, mMetal, true, null, "StreetSignPole");
            B.Sign(stat, "Fildamı Yolu", fy + new Vector3(0, 3.3f, -0.05f), Vector3.back, 1.6f, 0.4f, new Color(0.75f, 0.12f, 0.12f), Color.white, true, 28);
            var nt = new Vector3(JunctionX + 7f, 0.2f, AV1 + 1.4f);
            B.Cyl(stat, nt + Vector3.up * 1.4f, 0.05f, 2.8f, mMetal, true, null, "SignPole");
            B.Cyl(stat, nt + new Vector3(0, 2.7f, -0.05f), 0.35f, 0.04f, B.Lit(new Color(0.85f, 0.1f, 0.1f), 0.4f), false, Quaternion.Euler(90, 0, 0), "NoTurnSign");
            B.Cyl(stat, nt + new Vector3(0, 2.7f, -0.08f), 0.28f, 0.04f, mWhite, false, Quaternion.Euler(90, 0, 0), "NoTurnSign");
            // street name sign at the corner
            var sn = new Vector3(DnCX - 11.6f, 0.35f, DnCZ + 11.6f);
            B.Cyl(stat, sn + Vector3.up * 1.5f, 0.05f, 3f, mMetal, true, null, "StreetSignPole");
            B.Sign(stat, "İSMAİL EREZ BLV.", sn + new Vector3(0.04f, 2.9f, 0), Vector3.right, 1.8f, 0.35f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
            B.Sign(stat, "İSMAİL EREZ BLV.", sn + new Vector3(-0.04f, 2.9f, 0), Vector3.left, 1.8f, 0.35f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);

            // trees on the median and the far side, lamps on sidewalk + median
            for (float x = -200f; x <= 200f; x += 14f)
            {
                if ((x < Mathf.Min(EX, XB) - 8f || x > Mathf.Max(EX, XB) + 8f) && (x < JunctionX - 8f || x > SX2 + 8f))
                {
                    // wide grass median with two rows of big plane trees
                    Tree(new Vector3(x + Rnd(-2f, 2f), 0.32f, AV1 + 3.5f + Rnd(-0.8f, 0.8f)), Rnd(1.6f, 2.2f));
                    Tree(new Vector3(x + 7f + Rnd(-2f, 2f), 0.32f, AV2 - 3.5f + Rnd(-0.8f, 0.8f)), Rnd(1.6f, 2.2f));
                }
            }
            for (float x = -180f; x <= 180f; x += 45f)
            {
                if (x > Mathf.Min(EX, XB) - 12f && x < Mathf.Max(EX, XB) + 12f) continue;
                if (x > JunctionX - 10f && x < SX2 + 10f) continue;
                var bp = new Vector3(x, 0.32f, (AV1 + AV2) / 2);
                B.Box(stat, bp + Vector3.up * 0.9f, new Vector3(0.4f, 1.8f, 0.25f), mDark, true, null, "AdLeg");
                B.Box(stat, bp + Vector3.up * 2.4f, new Vector3(1.4f, 2.0f, 0.3f), mDark, false, null, "AdFrame");
                B.Box(stat, bp + new Vector3(0, 2.4f, -0.16f), new Vector3(1.2f, 1.8f, 0.02f), B.Lit(Color.white, 0.4f, 0, Tex.Screen(30 + (int)x)), false, null, "AdFace", false);
                B.Box(stat, bp + new Vector3(0, 2.4f, 0.16f), new Vector3(1.2f, 1.8f, 0.02f), B.Lit(Color.white, 0.4f, 0, Tex.Screen(60 + (int)x)), false, null, "AdFace", false);
            }
            var lampHead = B.Unlit(new Color(1f, 0.96f, 0.85f));
            for (float x = -160f; x <= 160f; x += 26f)
            {
                if (Mathf.Abs(x - EX) < 9f) continue;
                if (x < JunctionX - 6f || x > DnCX) StreetLamp(new Vector3(x, 0.15f, AV0 - 0.7f), 1f, lampHead);   // none in the side-road mouth
                StreetLamp(new Vector3(x + 13f, 0.15f, ParkEdgeZ(x + 13f) + 0.9f), -1f, lampHead);
            }

            // signals cycle red/amber/green; avenue traffic stops at the crossings on red
            dyn.gameObject.AddComponent<TrafficSignals>();
            RoadVehicle.StopsEast = new[] { EX, JunctionX };
            RoadVehicle.StopsWest = new[] { XB, JunctionX };
            // the 93T buses: one starts on the park side heading -x, the other on the mall side heading +x
            foreach (var (bx, bd) in new[] { (XB + 120f, -1f), (EX - 150f, 1f) })
            {
                if (!Outbreak.Enabled || Outbreak.Traffic) continue;   // trafik akarken 93T Fikret Yuzatli hattinda calisir (BuildBusLine)
                var bus = CityBus(new Vector3(bx, 0.04f, 0));
                if (Outbreak.Enabled && !Outbreak.Traffic) { bus.SetPositionAndRotation(new Vector3(bx, 0.04f, bd < 0 ? AV3 - 1.7f : AV0 + 1.7f), Quaternion.Euler(0, bd < 0 ? 0f : 180f, 0)); continue; }   // kiyamet: terk edilmis otobus
                var bdv = bus.gameObject.AddComponent<BusDriver>();
                bdv.dir = bd; bdv.maxSpeed = 10f; bdv.laneFar = AV3 - 1.7f; bdv.laneNear = AV0 + 1.7f;
                bdv.stopsWest = new[] { XB + 14f + 1f };
            }
            // traffic on the avenue (drive on the right: near carriageway -> +x, far -> -x)
            for (int i = 0; i < 18; i++)
            {
                bool east = i % 2 == 0;
                int li = rng.Next(3);
                if (!east && (!Outbreak.Enabled || Outbreak.Traffic)) li %= 2;   // park tarafindaki kaldirim seridi 93T'ye ayrildi (otobus yolu)
                float lane = east ? AV0 + 1.66f + 3.33f * li : AV2 + 1.66f + 3.33f * li;
                bool taxi = Rnd() < 0.3f;
                var col = taxi ? new Color(0.98f, 0.78f, 0.05f) : carColors[rng.Next(carColors.Length)];
                var cpos = new Vector3(Rnd(-300f, 300f), 0.04f, lane);
                // taksi olmayan her araba gercek modellerden biri (sirayla: i20, i20 Asta, W124, CLS 63, M5 CS)
                var car = !taxi ? Hatchback(dyn, cpos, east ? 90f : -90f, new Color(0.93f, 0.94f, 0.95f))
                                : Car(dyn, cpos, east ? 90f : -90f, col, false);
                if (taxi) B.Box(car, new Vector3(0, 1.55f, -0.2f), new Vector3(0.6f, 0.2f, 0.25f), B.Unlit(new Color(1f, 0.85f, 0.2f)), false, null, "TaxiSign", false);
                if (taxi) CarModels.AttachTaxi(car);   // gercek sari Egea (yakinda); kutu taksi uzak gorunum
                if (Outbreak.Enabled && !Outbreak.Traffic) continue;   // trafik kapaliysa: araba yolun ortasinda terk edilmis durur
                var ac = car.gameObject.AddComponent<AvenueCar>();
                ac.dir = east ? 1f : -1f; ac.maxSpeed = Rnd(10f, 15f); ac.crossingX = EX;
            }
            // ek trafik: ayri tohumlu rastgele sayi (dunyanin geri kalaninin yeri degismesin), hepsi gercek model
            var xr = new System.Random(9731);
            for (int i = 0; i < 16; i++)
            {
                bool east = i % 2 == 1;
                int li = xr.Next(3);
                if (!east && (!Outbreak.Enabled || Outbreak.Traffic)) li %= 2;
                float lane = east ? AV0 + 1.66f + 3.33f * li : AV2 + 1.66f + 3.33f * li;
                var cpos = new Vector3(-300f + 37.5f * i + (float)xr.NextDouble() * 15f, 0.04f, lane);
                var car = Hatchback(dyn, cpos, east ? 90f : -90f, new Color(0.93f, 0.94f, 0.95f));
                if (Outbreak.Enabled && !Outbreak.Traffic) continue;
                var ac = car.gameObject.AddComponent<AvenueCar>();
                ac.dir = east ? 1f : -1f; ac.maxSpeed = 10f + 5f * (float)xr.NextDouble(); ac.crossingX = EX;
            }
            BuildSideTraffic();
        }
        int carModelIdx;
        bool lightCars;   // true iken Hatchback yuksek detayli gercek modeli eklemez (otopark catisindaki cok sayida araba: GPU coküyordu)

        /// <summary>
        /// Kucuk beyaz hatchback (5 kapi): egimli kaput ve on cam, kisa arka kapak, genis petek desenli siyah izgara,
        /// arkaya dogru uzanan ince farlar, siyah alt tampon, gumus jantlar. Marka/logo yok. Onu +z.
        /// </summary>
        Transform Hatchback(Transform parent, Vector3 pos, float yaw, Color col)
        {
            var g = new GameObject("Car").transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            LootSpots.Add(g.position + g.right * 1.5f + Vector3.up * 0.1f, "car");
            var paint = B.Lit(col, 0.8f, 0.35f);
            var black = B.Lit(new Color(0.06f, 0.06f, 0.07f), 0.35f);
            var trim = B.Lit(new Color(0.13f, 0.13f, 0.14f), 0.5f);
            var chrome = B.Lit(new Color(0.75f, 0.76f, 0.78f), 0.9f, 0.9f);
            var alloy = B.Lit(new Color(0.68f, 0.7f, 0.72f), 0.7f, 0.8f);
            var head = B.Unlit(new Color(1f, 0.98f, 0.9f));
            var tail = B.Unlit(new Color(0.75f, 0.04f, 0.04f));
            var plate = B.Lit(Color.white, 0.4f);
            var euBlue = B.Lit(new Color(0.1f, 0.2f, 0.65f), 0.4f);

            // govde, alt siyah kaplama
            B.Box(g, new Vector3(0, 0.66f, 0), new Vector3(1.76f, 0.5f, 4.0f), paint, false, null, "Body");
            B.Box(g, new Vector3(0, 0.36f, 0), new Vector3(1.74f, 0.14f, 4.04f), black, false, null, "Sill");
            // kaput (one dogru egimli), on cam, tavan, arka kapak
            B.Box(g, new Vector3(0, 0.88f, 1.38f), new Vector3(1.68f, 0.1f, 1.3f), paint, false, Quaternion.Euler(9f, 0, 0), "Hood");
            B.Box(g, new Vector3(0, 1.14f, -0.45f), new Vector3(1.56f, 0.46f, 1.85f), mCarGlass, false, null, "Cabin");
            B.Box(g, new Vector3(0, 1.12f, 0.73f), new Vector3(1.54f, 0.04f, 1.05f), mCarGlass, false, Quaternion.Euler(28f, 0, 0), "Windshield");
            B.Box(g, new Vector3(0, 1.39f, -0.45f), new Vector3(1.5f, 0.06f, 1.75f), paint, false, null, "RoofTop");
            B.Box(g, new Vector3(0, 1.14f, -1.55f), new Vector3(1.5f, 0.04f, 0.6f), mCarGlass, false, Quaternion.Euler(-62f, 0, 0), "RearGlass");
            B.Box(g, new Vector3(0, 1.36f, -1.4f), new Vector3(1.4f, 0.05f, 0.18f), paint, false, null, "Spoiler");
            foreach (float s in new[] { -1f, 1f })
            {
                // direkler: ince A, genis C (arkadaki kalin beyaz direk) + kromlu cam alti cizgisi
                B.Box(g, new Vector3(s * 0.77f, 1.12f, 0.73f), new Vector3(0.06f, 0.05f, 1.06f), paint, false, Quaternion.Euler(28f, 0, 0), "APillar");
                B.Box(g, new Vector3(s * 0.79f, 1.14f, -1.15f), new Vector3(0.04f, 0.46f, 0.55f), paint, false, null, "CPillar");
                B.Box(g, new Vector3(s * 0.885f, 0.91f, -0.3f), new Vector3(0.01f, 0.02f, 2.3f), chrome, false, null, "WindowLine");
                // kapi cizgileri, kollar, aynalar
                foreach (float dz in new[] { 0.38f, -0.72f })
                    B.Box(g, new Vector3(s * 0.885f, 0.68f, dz), new Vector3(0.006f, 0.5f, 0.01f), trim, false, null, "DoorGap", false);
                foreach (float dz in new[] { -0.05f, -1.05f })
                    B.Box(g, new Vector3(s * 0.89f, 0.83f, dz), new Vector3(0.02f, 0.03f, 0.14f), paint, false, null, "Handle", false);
                B.Box(g, new Vector3(s * 0.96f, 1.0f, 0.42f), new Vector3(0.17f, 0.1f, 0.12f), paint, false, null, "Mirror");
                B.Box(g, new Vector3(s * 0.86f, 0.96f, 0.42f), new Vector3(0.06f, 0.04f, 0.08f), black, false, null, "MirrorArm", false);
                // farlar: kaputun kenarinda arkaya dogru uzanan ince seritler
                B.Box(g, new Vector3(s * 0.6f, 0.84f, 1.96f), new Vector3(0.5f, 0.09f, 0.08f), head, false, Quaternion.Euler(0, s * -18f, 0), "HeadLight", false);
                B.Box(g, new Vector3(s * 0.62f, 0.84f, 1.95f), new Vector3(0.52f, 0.12f, 0.07f), trim, false, Quaternion.Euler(0, s * -18f, 0), "HeadLightHousing", false);
                // ucgen sis lambasi yuvalari
                B.Box(g, new Vector3(s * 0.68f, 0.5f, 2.01f), new Vector3(0.18f, 0.16f, 0.03f), black, false, Quaternion.Euler(0, 0, s * 20f), "FogRecess", false);
                // arka stop lambalari (genis, yatay)
                B.Box(g, new Vector3(s * 0.58f, 1.0f, -2.01f), new Vector3(0.45f, 0.11f, 0.03f), tail, false, null, "TailLight", false);
                // tekerlek: lastik + gumus jant + teker kemeri
                foreach (float sz in new[] { -1.3f, 1.3f })
                {
                    B.Cyl(g, new Vector3(s * 0.8f, 0.33f, sz), 0.33f, 0.24f, mTire, false, Quaternion.Euler(0, 0, 90), "Wheel");
                    B.Cyl(g, new Vector3(s * 0.81f, 0.33f, sz), 0.23f, 0.25f, alloy, false, Quaternion.Euler(0, 0, 90), "Rim", false);
                    B.Box(g, new Vector3(s * 0.87f, 0.66f, sz), new Vector3(0.04f, 0.08f, 0.85f), black, false, null, "Arch", false);
                }
            }
            // genis siyah izgara: koyu zemin + capraz petek cubuklari
            B.Box(g, new Vector3(0, 0.6f, 2.01f), new Vector3(1.15f, 0.32f, 0.04f), black, false, null, "Grille");
            for (int i = -4; i <= 4; i++)
                foreach (float a in new[] { 30f, -30f })
                    B.Box(g, new Vector3(i * 0.12f, 0.6f, 2.035f), new Vector3(0.012f, 0.34f, 0.01f), trim, false, Quaternion.Euler(0, 0, a), "GrilleBar", false);
            B.Box(g, new Vector3(0, 0.79f, 2.0f), new Vector3(1.0f, 0.04f, 0.04f), paint, false, null, "GrilleTop", false);
            // plakalar (beyaz + mavi serit, yazisiz)
            foreach (float z in new[] { 2.04f, -2.04f })
            {
                float y = z > 0 ? 0.4f : 0.72f;
                B.Box(g, new Vector3(0, y, z), new Vector3(0.52f, 0.12f, 0.02f), plate, false, null, "Plate", false);
                B.Box(g, new Vector3(-0.235f, y, z + Mathf.Sign(z) * 0.006f), new Vector3(0.05f, 0.12f, 0.01f), euBlue, false, null, "PlateBlue", false);
            }
            if (!lightCars) CarModels.AttachI20(g, carModelIdx++);   // gercek model varsa: yakinda o gorunur, bu kutu model uzak gorunum olur
            return g;
        }

        void StreetLamp(Vector3 p, float side, Material head)
        {
            B.Cyl(stat, p + Vector3.up * 5f, 0.12f, 10f, mDark, true, null, "LampPole");
            B.Box(stat, p + new Vector3(0, 9.9f, side * 1.0f), new Vector3(0.1f, 0.1f, 2f), mDark, false, null, "LampArm");
            B.Box(stat, p + new Vector3(0, 9.8f, side * 2.0f), new Vector3(0.35f, 0.14f, 0.8f), head, false, null, "LampHead", false);
            DayNight.Lamps.Add(p + new Vector3(0, 9.4f, side * 2.0f));   // gece burada isik yanar (Asama 9)
        }

        /// <summary>Signal pole with a long curved arm reaching over the lanes (side = +1 arm towards +z).
        /// Lambalar sadece gelen araclara bakan yuzde (cadde: AVM tarafi seritler +x'e, park tarafi -x'e gider).
        /// face: 0 otomatik. sideRoad: yan yolun kendi isik sirasi. ped: yaya lambasi ve dugme.</summary>
        void TrafficLight(Vector3 p, float side, float face = 0f, bool sideRoad = false, bool ped = true, float reach = 7.5f)
        {
            if (face == 0f) face = p.z + side * 4f < (AV1 + AV2) / 2f ? -1f : 1f;
            var pole = B.Lit(new Color(0.45f, 0.47f, 0.5f), 0.5f, 0.6f);
            B.Cyl(stat, p + Vector3.up * 3.4f, 0.14f, 6.8f, pole, true, null, "SignalPole");
            // curved arm: segments bending from vertical to horizontal
            Vector3 prev = p + Vector3.up * 6.6f;
            for (int i = 1; i <= 10 && reach > 0f; i++)
            {
                float t = i / 10f;
                var pt = p + new Vector3(0, 6.6f + Mathf.Sin(t * Mathf.PI * 0.5f) * 1.4f, side * (t * reach));
                var d = pt - prev;
                B.Box(stat, (pt + prev) / 2, new Vector3(0.12f, 0.12f, d.magnitude + 0.05f), pole, false, Quaternion.LookRotation(d), "SignalArm");
                prev = pt;
            }
            if (reach > 0f)
            {
                SignalHead(prev + new Vector3(0, -0.75f, 0), face, sideRoad);
                SignalHead(p + new Vector3(0, 6.6f + 0.7f * 1.4f - 0.8f, side * reach * 0.507f), face, sideRoad);
            }
            SignalHead(p + new Vector3(face * 0.25f, 3.2f, 0), face, sideRoad);
            if (!ped) return;
            // pedestrian signal + push button, facing the people waiting on the other side of the crossing
            var pd = p + new Vector3(-face * 0.25f, 2.4f, 0);
            B.Box(stat, pd, new Vector3(0.28f, 0.55f, 0.3f), mDark, false, null, "PedSignal");
            B.Box(stat, pd + new Vector3(0, 0.12f, side * 0.16f), new Vector3(0.16f, 0.18f, 0.02f), TrafficSignals.PedRedMat, false, null, "PedRed", false);
            B.Box(stat, pd + new Vector3(0, -0.12f, side * 0.16f), new Vector3(0.16f, 0.18f, 0.02f), TrafficSignals.PedGreenMat, false, null, "PedGreen", false);
            B.Box(stat, p + new Vector3(0, 1.1f, -side * 0.18f), new Vector3(0.18f, 0.28f, 0.14f), B.Lit(new Color(0.9f, 0.75f, 0.1f), 0.4f), false, null, "PushButton");
        }

        /// <summary>Uc lambali isik kutusu: lambalar face yonunde (yerel x), ustlerinde kucuk siperlik; arkasi duz siyah.</summary>
        void SignalHead(Vector3 c, float face, bool sideRoad = false)
        {
            B.Box(stat, c, new Vector3(0.4f, 1.15f, 0.42f), mDark, false, null, "SignalHead");
            float sx = face * 0.21f;
            var mats = sideRoad ? new[] { TrafficSignals.SideRedMat, TrafficSignals.SideAmberMat, TrafficSignals.SideGreenMat } : new[] { TrafficSignals.RedMat, TrafficSignals.AmberMat, TrafficSignals.GreenMat };
            for (int i = 0; i < 3; i++)
            {
                float y = 0.35f - i * 0.35f;
                B.Box(stat, c + new Vector3(sx, y, 0), new Vector3(0.02f, 0.26f, 0.26f), mats[i], false, null, i == 0 ? "Red" : i == 1 ? "Amber" : "Green", false);
                B.Box(stat, c + new Vector3(sx + face * 0.1f, y + 0.15f, 0), new Vector3(0.2f, 0.02f, 0.3f), mDark, false, null, "SignalVisor", false);
            }
        }

        // ---- the mall sits on a grass embankment above the sidewalk: stone steps, bollards, flags, vents
        void BuildEmbankment()
        {
            const float zTop = R + 0.6f, zBot = SW0 - 0.9f, yTop = 2.6f, yBot = 0.75f;
            var grass = B.Lit(Color.white, 0.05f, 0, Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5), new Vector2(20, 2));
            var stone = B.Lit(Color.white, 0.15f, 0, Tex.Noise("stone", new Color(0.62f, 0.60f, 0.55f), 0.12f, 64, 9), new Vector2(30, 1));
            var bollard = B.Lit(new Color(0.55f, 0.36f, 0.32f), 0.3f);
            float slopeLen = Mathf.Sqrt((zBot - zTop) * (zBot - zTop) + (yTop - yBot) * (yTop - yBot));
            var fwd = new Vector3(0, yTop - yBot, zTop - zBot).normalized;
            var up = Vector3.Cross(fwd, Vector3.right).normalized; if (up.y < 0) up = -up;
            var rot = Quaternion.LookRotation(fwd, up);
            foreach (var seg in new[] { new Vector2(-L, EX - 9f), new Vector2(EX + 13f, L) })
            {
                float len = seg.y - seg.x, cx = (seg.x + seg.y) / 2;
                var mid = new Vector3(cx, (yTop + yBot) / 2, (zTop + zBot) / 2) - up * 1.5f;
                B.Box(stat, mid, new Vector3(len, 3f, slopeLen + 0.3f), grass, true, rot, "Embankment");
                // three stone step tiers down to the sidewalk
                for (int i = 0; i < 3; i++)
                {
                    float h = yBot - i * 0.22f, z = zBot + 0.15f + i * 0.33f;
                    B.Box(stat, new Vector3(cx, h / 2, z), new Vector3(len, h, 0.33f), stone, true, null, "StoneStep");
                }
                // hedge along the facade base
                B.Box(stat, new Vector3(cx, yTop + 0.4f, R + 1.0f), new Vector3(len - 0.5f, 1.1f, 1.1f), mHedge, false, null, "BaseHedge");
                // bollards along the kerb
                for (float x = seg.x + 1f; x < seg.y; x += 3f)
                    B.Sphere(stat, new Vector3(x, 0.32f, AV0 - 0.45f), new Vector3(0.42f, 0.36f, 0.42f), bollard, false, "Bollard");
                // white ventilation boxes on the slope
                for (float x = seg.x + 6f; x < seg.y - 3f; x += 17f)
                {
                    var vp = new Vector3(x, 0, R + 2.6f);
                    B.Box(stat, vp + Vector3.up * 2.4f, new Vector3(4.5f, 1.2f, 1.6f), mWhite, true, null, "Vent");
                    for (float vx = -2f; vx <= 2f; vx += 0.3f)
                        B.Box(stat, vp + new Vector3(vx, 2.4f, 0.81f), new Vector3(0.05f, 0.9f, 0.02f), B.Lit(new Color(0.75f, 0.75f, 0.75f), 0.2f), false, null, "VentSlat", false);
                }
                // lamps on the slope
                for (float x = seg.x + 9f; x < seg.y - 2f; x += 15f)
                    B.Cyl(stat, new Vector3(x, yBot + 3.5f, zBot - 1.2f), 0.09f, 7f, mDark, true, null, "SlopeLamp");
            }
            // flags on the slope: Marmara Forum logo flags + Turkish flag
            var logoFlag = B.DoubleSided(B.Lit(Color.white, 0.2f, 0, Tex.LogoFlag()));
            var trFlag = B.DoubleSided(B.Lit(Color.white, 0.2f, 0, Tex.TurkishFlag()));
            float[] fx = { EX + 34f, EX + 38f, EX + 42f, EX + 46f, EX + 50f };
            for (int i = 0; i < fx.Length; i++)
            {
                float zf = R + 3.5f;
                float y0 = Mathf.Lerp(yTop, yBot, (zf - zTop) / (zBot - zTop));
                B.Cyl(stat, new Vector3(fx[i], y0 + 5f, zf), 0.07f, 10f, mMetal, true, null, "FlagPole");
                var f = new GameObject("Flag");
                f.transform.SetParent(dyn, false);
                f.transform.position = new Vector3(fx[i] + 0.08f, y0 + 8.9f, zf);
                f.AddComponent<MeshFilter>().sharedMesh = FlagWave.MakeGrid(2.7f, 1.8f, 18, 8);
                f.AddComponent<MeshRenderer>().sharedMaterial = i == fx.Length - 1 ? trFlag : logoFlag;
                f.AddComponent<FlagWave>();
            }
            // colourful cartoon-like sculpture right beside the doors (red base, blue body, yellow head)
            var sx0 = new Vector3(EX + 5.2f, 0.15f, R + 3.2f);
            var red = B.Lit(new Color(0.85f, 0.12f, 0.12f), 0.85f, 0.2f);
            var blue = B.Lit(new Color(0.12f, 0.35f, 0.85f), 0.85f, 0.2f);
            var yellow = B.Lit(new Color(0.98f, 0.8f, 0.1f), 0.85f, 0.2f);
            B.Sphere(stat, sx0 + Vector3.up * 0.9f, new Vector3(2.0f, 1.6f, 2.0f), red, false, "Sculpture");
            B.Sphere(stat, sx0 + Vector3.up * 2.6f, new Vector3(1.0f, 2.0f, 1.0f), blue, false, "Sculpture");
            B.Sphere(stat, sx0 + new Vector3(0.5f, 2.9f, 0), new Vector3(1.3f, 0.35f, 0.35f), blue, false, "Sculpture");
            B.Sphere(stat, sx0 + Vector3.up * 4.0f, new Vector3(1.0f, 0.9f, 1.0f), yellow, false, "Sculpture");
            B.Sphere(stat, sx0 + new Vector3(-0.35f, 4.5f, 0), Vector3.one * 0.35f, yellow, false, "Sculpture");
            B.Sphere(stat, sx0 + new Vector3(0.35f, 4.5f, 0), Vector3.one * 0.35f, yellow, false, "Sculpture");
            B.Cyl(stat, sx0 + Vector3.up * 0.8f, 0.9f, 1.6f, red, true, null, "SculptureCollider", false).GetComponent<Renderer>().enabled = false;
            // round raised planter with yellow flowers, shrubs, a palm and a weeping tree
            var pc0 = new Vector3(EX + 9.5f, 0.15f, R + 4.5f);
            B.Cyl(stat, pc0 + Vector3.up * 0.3f, 3.2f, 0.6f, B.Lit(new Color(0.8f, 0.79f, 0.75f), 0.2f), true, null, "Planter");
            B.Cyl(stat, pc0 + Vector3.up * 0.62f, 3.0f, 0.06f, B.Lit(new Color(0.38f, 0.28f, 0.2f), 0.05f), false, null, "PlanterSoil", false);
            var flower = B.Lit(new Color(0.95f, 0.85f, 0.15f), 0.3f);
            for (int i = 0; i < 14; i++)
            {
                float a2 = i / 14f * Mathf.PI * 2f;
                B.Sphere(stat, pc0 + new Vector3(Mathf.Cos(a2) * 2.5f, 0.85f, Mathf.Sin(a2) * 2.5f), new Vector3(0.9f, 0.45f, 0.9f), i % 3 == 0 ? mHedge : flower, false, "Flowers");
            }
            Tree(pc0 + new Vector3(-0.8f, 0.6f, -0.3f), 0.9f);
            var palm2 = pc0 + new Vector3(1.4f, 0.6f, 0.8f);
            B.Cyl(stat, palm2 + Vector3.up * 1.2f, 0.15f, 2.4f, mTrunk, false, null, "PalmTrunk");
            for (int i = 0; i < 7; i++)
                B.Box(stat, palm2 + Vector3.up * 2.4f + Quaternion.Euler(0, i * 51f, 0) * new Vector3(0, 0, 0.7f), new Vector3(0.25f, 0.05f, 1.5f), mLeaf, false, Quaternion.Euler(30f, i * 51f, 0), "PalmLeaf", false);
        }

        // ---- the +x (orange) end: stepped stone retaining wall around the curve + İsmail Erez Blv. side road
        const float SX0 = L + R + 5.5f, SX1 = L + R + 9f, SX2 = L + R + 23f;   // 14 m wide, 2 + 2 lanes   // sidewalk start, road start, road end

        void BuildEastEnd()
        {
            var stone = B.Lit(Color.white, 0.15f, 0, Tex.Noise("stone", new Color(0.66f, 0.63f, 0.57f), 0.12f, 64, 9), new Vector2(3, 1));
            var stoneDark = B.Lit(Color.white, 0.15f, 0, Tex.Noise("stone", new Color(0.66f, 0.63f, 0.57f), 0.12f, 64, 9), new Vector2(3, 1), new Vector2(0.5f, 0));
            stoneDark.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.8f));
            var grass = B.Lit(Color.white, 0.05f, 0, Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5));
            BuildCrown();
            var kerb = B.Lit(new Color(0.72f, 0.72f, 0.70f), 0.2f);
            var bollard = B.Lit(new Color(0.55f, 0.36f, 0.32f), 0.3f);
            // the ground east of the mall climbs: the side road goes uphill away from the avenue (street view)
            // stepped wall: stone tiers stepping down from the grass terrace to the (rising) sidewalk
            const int tiers = 7; const float da = 5f;
            float swR0 = R + 1.6f + tiers * 0.5f;   // ~ R+5.1
            for (float a = 90f; a > -95f; a -= da)
            {
                float am = (a - da / 2) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
                var rot = Quaternion.LookRotation(dir);
                var c0 = new Vector3(L, 0, 0) + dir * swR0;
                // low layered stone wall (~1.3 m) along the sidewalk, then a grass slope up to the building base
                float g = Hill(c0.x, c0.z) + 0.15f, wallTop = g + 1.3f, top = Mathf.Max(2.6f, wallTop + 0.7f);
                for (int i = 0; i < tiers; i++)
                {
                    float r0 = R + 1.6f + i * 0.5f, h = wallTop - i * (1.15f / tiers);
                    B.Box(stat, new Vector3(L, 0, 0) + dir * (r0 + 0.25f) + Vector3.up * (h / 2),
                        new Vector3((r0 + 0.5f) * da * Mathf.Deg2Rad + 0.06f, h, 0.5f), i % 2 == 0 ? stone : stoneDark, true, rot, "StoneTier");
                }
                {
                    float r0 = R, r1 = R + 1.7f, rise = top - wallTop, len = Mathf.Sqrt((r1 - r0) * (r1 - r0) + rise * rise);
                    var srot = Quaternion.LookRotation(dir * (r1 - r0) - Vector3.up * rise, Vector3.up);
                    var mid = new Vector3(L, 0, 0) + dir * ((r0 + r1) / 2) + Vector3.up * ((top + wallTop) / 2);
                    B.Box(stat, mid - (srot * Vector3.up) * 0.5f, new Vector3(r1 * da * Mathf.Deg2Rad + 0.1f, 1f, len), grass, true, srot, "GrassSlope");
                    B.Box(stat, new Vector3(L, 0, 0) + dir * (R + 0.4f) + Vector3.up * ((top - 0.6f) / 2), new Vector3(R * da * Mathf.Deg2Rad + 0.1f, top - 0.6f, 0.8f), grass, true, rot, "SlopeCore");
                    if (Mathf.Repeat(a, 10f) < 0.1f)
                        B.Sphere(stat, new Vector3(L, 0, 0) + dir * (R + 0.9f) + Vector3.up * (top - 0.2f), new Vector3(2.4f, 1.2f, 1.6f), mHedge, false, "SlopeShrub");
                }
                if (Mathf.Repeat(a, 30f) < 0.1f)
                {
                    var lp = new Vector3(L, top, 0) + dir * (R + 0.9f);
                    B.Cyl(stat, lp + Vector3.up * 4f, 0.09f, 8f, mDark, true, null, "TerraceLamp");
                    B.Box(stat, lp + new Vector3(0, 8f, 0) + dir * 0.4f, new Vector3(0.3f, 0.12f, 0.8f), B.Unlit(new Color(1f, 0.96f, 0.85f)), false, rot, "LampHead", false);
                }
                else if (Mathf.Repeat(a + 15f, 30f) < 0.1f)
                    Tree(new Vector3(L, top, 0) + dir * (R + 1.0f), Rnd(0.7f, 0.95f));
            }
            // sloped paving around the curve + along the side road, sloped asphalt, sidewalk and grass beyond
            HillGrid("EastSidewalk", L, SX1, -150f, SW0, 0.15f, mPaving, 0.25f,
                (x, z) => InGarageRamp(x, z) || new Vector2(x - L, z).magnitude < swR0 - 1.2f || (z > -2f && new Vector2(x - L, z).magnitude > SX1 - L - 1.6f));
            // the side road leaves the avenue in a wide sweep concentric with the mall's round end, then climbs (street view)
            // AVM tarafindaki kol yuvarlak binanin etrafinda sola kivrilir. Yayda yukseklik enine de degisir: dar seritler halinde
            var strips = new[] { OffUp0, -3.3f, 0.4f, OffUp1 };
            for (int i = 0; i < strips.Length - 1; i++) PathMesh("SideRoad", strips[i], strips[i + 1], AV0, 0.04f, mAsphalt, 0.1f);
            // caddeye inen kol: duz iner, agizda saga genis yayla acilir (kullanicinin cizimi); aradaki ucgen ada refuj
            foreach (var (z0, z1, st) in new[] { (HillZ0, 20f, 1.5f), (20f, AV0, 0.4f) })
            {
                RoadMesh("SideRoadGap", z => SideX(OffUp1, z), DnL, z0, z1, 0.035f, mAsphalt, 0.1f, null, st);
                RoadMesh("SideRoadDown", DnL, DnR, z0, z1, 0.04f, mAsphalt, 0.1f, null, st);
                RoadMesh("SideRoadWalk", DnR, WalkR, z0, z1, 0.152f, mPaving, 0.25f, null, st);
                RoadMesh("HillGrass", WalkR, z => HillX1, z0, Mathf.Min(z1, SW0), 0.02f, grass, 0.1f, null, st);
            }
            PathMesh("CurveWalk", OffUp0 - 4.2f, OffUp0, SW0, 0.16f, mPaving, 0.25f, -2.1f);   // yay boyunca kaldirimin duzgun kenari
            BuildSideRoadDetails(grass, stone);
            // as the road bends away, a sidewalk keeps following its left kerb, with a grass verge behind it
            // (kenar = asfaltin gercek AVM tarafi kenari: yol kivrilinca kenar, orta cizgiden 7 m'nin capraz izdusumune kayar;
            //  eskiden sabit SX1+Bend kullaniliyordu ve kivrimda kaldirimla asfalt arasinda bosluk aciliyordu)
            RoadMesh("BendWalk", z => Mathf.Max(SX1, SideRoadEdgeX(z) - 3.5f), z => SideRoadEdgeX(z) + 0.25f, HillZ0, 0f, 0.15f, mPaving, 0.25f);
            RoadMesh("BendVerge", z => SX1, z => Mathf.Max(SX1 + 0.001f, SideRoadEdgeX(z) - 3.5f), HillZ0, 0f, 0.1f, grass, 0.1f);
            // retaining wall behind the mall where the raised ground meets the flat lot
            for (float z = -150f; z < -R; z += 6f)
            {
                float h = Hill(L, z + 3f) + 0.15f;
                B.Box(stat, new Vector3(L - 0.25f, h / 2, z + 3f), new Vector3(0.5f, h, 6.05f), stone, true, null, "BackWall");
            }
            BuildUpperRoad(grass, stone, bollard);   // yokusun yukarisi (MallGenerator.UpperRoad.cs)
            {
                var path = SidePath();
                for (int i = 0; i < path.Count - 1; i++)
                {
                    var (c0, n0) = path[i]; var (c1, _) = path[i + 1];
                    var t = c1 - c0; float len = t.magnitude; if (len < 0.01f) continue;
                    var mid = (c0 + c1) / 2; float dy = Hill(L, c1.y) - Hill(L, c0.y);
                    var rot = Quaternion.LookRotation(new Vector3(t.x, dy, t.y));
                    foreach (var (off, solid, zTop) in new[] { (OffUp0 + 0.65f, true, 32f), (OffUp1 - 0.4f, true, 32f), (-3.2f, false, 34f), (0.5f, false, 34f) })
                    {
                        var q = mid + n0 * off; if (q.y > zTop) continue;
                        if (off > OffUp1 - 1f && q.y > UtZ + 1f && q.y < UtZ + UtB - 0.5f) continue;   // U donusunun agzi
                        if (off < OffUp0 + 1f && (q.y < DrvZ + 3f && q.y > DrvZ - 12f || NorthOpen(q.y))) continue;
                        if (InJunction(q.y)) continue;   // otopark girisinin agzi
                        float len2 = len * (mid.y > 0f ? (off + RoadRC) / RoadRC : 1f);   // yayda dis cizgiler daha uzun
                        if (!solid && i % 3 != 0) continue;
                        B.Box(stat, new Vector3(q.x, Hill(L, q.y) + 0.05f, q.y), new Vector3(0.15f, 0.01f, solid ? len2 + 0.05f : len2 * 0.9f), mLine, false, rot, solid ? "EdgeLine" : "LaneDash", false);
                    }
                }
            }
            // the far corner of the junction: billboards, direction signs, chevron, red delineators (street view)
            var adRed = B.Lit(new Color(0.78f, 0.2f, 0.16f), 0.3f);
            for (int i = 0; i < 4; i++)
            {
                float bz = SW0 - 6f - i * 4.2f, by = Hill(SX2, bz) + 0.15f;
                var bp = new Vector3(SX2 + 29f, by, bz);
                B.Box(stat, bp + Vector3.up * 0.6f, new Vector3(0.12f, 1.2f, 0.12f), mMetal, false, null, "BillboardLeg");
                B.Box(stat, bp + Vector3.up * 2.1f, new Vector3(0.2f, 2.0f, 3.8f), adRed, true, null, "Billboard");
                B.Box(stat, bp + new Vector3(-0.11f, 2.1f, 0), new Vector3(0.02f, 1.7f, 3.4f), B.Lit(Color.white, 0.3f, 0, Tex.Screen(80 + i)), false, null, "BillboardPoster", false);
            }
            var dsp = new Vector3(DnR(18f) + 2.6f, Hill(L, 18f) + 0.15f, 18f);
            B.Cyl(stat, dsp + Vector3.up * 2.2f, 0.07f, 4.4f, mMetal, true, null, "DirSignPole");
            string[] dirs = { "↑ Bağlar Yolu", "→ Merter", "→ Bakırköy", "← Zeytinburnu" };
            for (int i = 0; i < dirs.Length; i++)
            {
                var sp2 = dsp + new Vector3(-0.1f, 4.0f - i * 0.5f, 0);
                B.Box(stat, sp2, new Vector3(0.05f, 0.42f, 1.9f), B.Lit(new Color(0.1f, 0.3f, 0.75f), 0.4f), false, null, "DirSign", false);
                B.Sign(stat, dirs[i], sp2 + new Vector3(-0.04f, 0, 0), Vector3.left, 1.8f, 0.36f, new Color(0, 0, 0, 0), Color.white, true, 26);
            }
            var chev = new Vector3(DnR(8f) + 0.8f, Hill(SX2, 8f) + 0.15f, 8f);
            B.Cyl(stat, chev + Vector3.up * 0.7f, 0.04f, 1.4f, mMetal, false, null, "ChevronPole");
            B.Box(stat, chev + new Vector3(-0.05f, 1.6f, 0), new Vector3(0.04f, 0.6f, 0.8f), B.Lit(new Color(0.95f, 0.85f, 0.1f), 0.4f), false, null, "Chevron");
            B.Sign(stat, "≫", chev + new Vector3(-0.08f, 1.6f, 0), Vector3.left, 0.7f, 0.55f, new Color(0, 0, 0, 0), Color.black, true, 40);
            for (int i = 0; i < 5; i++)
                B.Cyl(stat, new Vector3(DnR(SW0 - 11f - i * 1.2f) + 0.6f, Hill(L, SW0 - 11f - i * 1.2f) + 0.6f, SW0 - 11f - i * 1.2f), 0.06f, 0.9f, B.Lit(new Color(0.85f, 0.15f, 0.1f), 0.4f), false, null, "Delineator");
            // bollards along the kerb (round corner, then straight up the hill)
            for (float a = 88f; a > 0f; a -= 4.2f)
            {
                var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad));
                var bp = new Vector3(L, 0.32f, 0) + d * (SX1 - L - 0.45f);
                if (bp.z > SW0 - 0.4f) continue;
                bp.y += Hill(L, bp.z);
                B.Sphere(stat, bp, new Vector3(0.42f, 0.36f, 0.42f), bollard, false, "Bollard");
            }
            for (float z = -2f; z > -37f; z -= 3f)
                if (z > DrvZ + 2f || z < DrvZ - 12f)   // otopark giris yolunun agzinda baba yok
                    B.Sphere(stat, new Vector3(SideRoadEdgeX(z) - 0.45f, Hill(SX1, z) + 0.32f, z), new Vector3(0.42f, 0.36f, 0.42f), bollard, false, "Bollard");
            // lamps + posters along the climb
            for (float z = 20f; z > HillZ0 + 10f; z -= 24f)
            {
                if (z < -186f || SouthMouth(z - 1.5f) || SouthMouth(z + 1.5f)) continue;   // kavsaktan sonra lambalar refujde
                float y = Hill(SX2, z) + 0.15f;
                StreetLamp(new Vector3(DnR(z) + 0.8f, y, z), -1f, B.Unlit(new Color(1f, 0.96f, 0.85f)));
            }
            // 5-6 storey apartment blocks across the side road and across the avenue (like the street view)
            for (float z = -130f; z < 20f; z += 30f)
            {
                Rnd(); Rnd(); Rnd(); Rnd(); rng.Next(2);
                Rnd();   // buradaki apartmanlarin yerinde gercek sira var (ErezSouth); rastgele sayi sirasi ayni kalsin
            }
            BuildParkAcross();
        }

        // across the avenue is a big public park: hedge wall along the sidewalk, dense trees, paths
        void BuildParkAcross()
        {
            var path = B.Lit(new Color(0.78f, 0.74f, 0.66f), 0.1f);
            // far side (street view): wide stone sidewalk | tree strip on bare earth | blue-grey bike lane | hedge + white pillars & iron fence with ivy
            var earth = B.Lit(Color.white, 0.05f, 0, Tex.Noise("earth", new Color(0.55f, 0.42f, 0.3f), 0.15f, 64, 4));
            var bike = B.Lit(Color.white, 0.2f, 0, Tex.Noise("bike", new Color(0.42f, 0.5f, 0.56f), 0.06f, 64, 8));
            var kerbW = B.Lit(new Color(0.85f, 0.85f, 0.83f), 0.2f);
            var iron = B.Lit(new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.6f);
            const float GX = (SX1 + SX2) / 2, GW = 8f;   // park gate opposite the mall entrance ("KUTSAL MEKAN")
            bool AtGate(float x) => Mathf.Abs(x - GX) < GW;
            bool AtGateP(Vector2 m) => (AtGate(m.x) && m.y < AV3 + 20f) || (m.x > 200f && m.y > AV3 + 30f && Mathf.Abs(m.y - FZ) < GW);   // ana kapi + Fikret Yuzatli tarafindaki kapi
            // parkin on cephesi (kaldirim | agac seridi | bisiklet yolu | cit) parkin kenar cizgisi boyunca kurulur:
            // batida katilma yolu kadar genisler ve dogudaki ara sokakta oval donup kuzeye kivrilir; ara sokagin dogusunda da devam eder
            ParkEdges(out var wp, out var wn, out var wq, out var wqn, out var ep, out var en);
            var sideKerb = B.Lit(new Color(0.72f, 0.72f, 0.70f), 0.2f);
            {
                var (p, n) = (wp, wn);
                EdgeStrip("SidewalkFar", p, n, 0f, 4.4f, -0.3f, 0.15f, mPaving, sideKerb, 0.25f, true);
                EdgeStrip("TreeStrip", p, n, 4.4f, 7.4f, -0.3f, 0.1f, earth, kerbW, 0.2f, true);
                EdgeStrip("BikeLane", p, n, 7.4f, 10f, -0.3f, 0.12f, bike, kerbW, 0.2f, true);
                EdgeStrip("Kerb", p, n, 4.375f, 4.525f, 0.09f, 0.21f, kerbW, kerbW, 0.2f, false, AtGateP);
                EdgeStrip("Kerb", p, n, 9.96f, 10.14f, 0.11f, 0.23f, kerbW, kerbW, 0.2f, false, AtGateP);
                EdgeStrip("ParkHedge", p, n, 10.2f, 11.2f, 0.15f, 1.15f, mHedge, mHedge, 0.25f, true, AtGateP);
                EdgeStrip("IvyFence", p, n, 11.1f, 11.7f, 0.4f, 2.3f, mLeaf, mLeaf, 0.25f, true, AtGateP);
                EdgeStrip("FenceRail", p, n, 11.175f, 11.225f, 2.225f, 2.275f, iron, iron, 0.25f, false, AtGateP);
                foreach (var (q, nn, t) in Along(p, n, 6f))
                {
                    if (q.x < -300f || AtGateP(q)) continue;
                    var c = q + nn * 11.2f;
                    B.Box(stat, new Vector3(c.x, 1.2f, c.y), new Vector3(0.5f, 2.4f, 0.5f), mWhite, false, Quaternion.LookRotation(new Vector3(t.x, 0, t.y)), "FencePillar");
                }
            }
            // parkin bittigi yerden sonra Fikret Yuzatli Cd.'nin iki yani ve caddenin dogu devami: sadece kaldirim + agac seridi (cit yok)
            foreach (var (p, n) in new[] { (wq, wqn), (ep, en) })
            {
                EdgeStrip("Sidewalk", p, n, 0f, 4.4f, -0.3f, 0.15f, mPaving, sideKerb, 0.25f, true, m => AtSideStreet(m));
                EdgeStrip("TreeStrip", p, n, 4.4f, 7.4f, -0.3f, 0.1f, earth, kerbW, 0.2f, true, m => AtSideStreet(m));
            }
            BuildParkGate(GX, GW, iron);
            {
                // ikinci kapi (street view): Fikret Yuzatli Cd. tarafinda, cesmeden gelen dogu yolunun ucunda. BuildParkGate kapiyi caddeye
                // bakacak sekilde (z ekseninde) kurar: 90 derece cevrilmis bir kapta kurup yerine tasi
                var holder = new GameObject("ParkGateEast").transform;
                holder.SetParent(stat, false);
                var keep = stat; stat = holder;
                BuildParkGate(0f, GW, iron, false);
                stat = keep;
                holder.SetPositionAndRotation(new Vector3(CrossPt(FZ, CrossWestW(FZ)).x + AV3, 0, FZ), Quaternion.Euler(0, -90f, 0));
            }
            parkClear.Clear();
            BuildParkFurniture(GX, AV3 + 62f);
            // street trees in the earth strip, bike symbols on the lane
            foreach (var (p, n) in new[] { (wp, wn), (wq, wqn), (ep, en) })
            {
                foreach (var (q, nn, t) in Along(p, n, 9f, 1f))
                {
                    if (q.x < -300f || AtGateP(q) || AtSideStreet(q, 3f)) continue;
                    var c = q + nn * 5.9f + t * Rnd(-1.5f, 1.5f);
                    float sz = Rnd(0.8f, 1.15f);
                    // Fikret Yuzatli Cd.'nin parktan sonraki kismi (depolar / kuleler arasi): agac yok
                    if (ReferenceEquals(p, wq) || (ReferenceEquals(p, ep) && c.y > ZP)) continue;
                    Tree(new Vector3(c.x, 0.1f, c.y), sz);
                }
            }
            MetroHoarding(wq, wqn);   // agaclarin yerine metro insaati panolari (MallGenerator.Hoarding.cs)
            foreach (var (q, nn, t) in Along(wp, wn, 30f, 5f))
            {
                if (q.x < -290f || AtGateP(q)) continue;
                var c = q + nn * 8.7f;
                var rot = Quaternion.LookRotation(new Vector3(nn.x, 0, nn.y));
                B.Box(stat, new Vector3(c.x, 0.13f, c.y), new Vector3(1.2f, 0.01f, 0.08f), mWhite, false, rot, "BikeMark", false);
                foreach (float sd in new[] { -0.45f, 0.45f })
                    B.Box(stat, new Vector3(c.x + t.x * sd, 0.13f, c.y + t.y * sd), new Vector3(0.35f, 0.01f, 0.35f), mWhite, false, rot, "BikeMark", false);
            }
            BuildSlipRoad();
            BuildFikretYuzatli();
            BuildFikretEast();   // girisin dogu yani: park etmis kamyonetler, evler, bloklar (MallGenerator.FikretEast.cs)
            BuildHippodrome();   // Veliefendi Hipodromu ve ahirlar (MallGenerator.Hippodrome.cs)
            BusStop(XB + 14f);   // just past the far end of the S crossing
            for (int i = 0; i < 260; i++)
            {
                float x = Rnd(-300f, 300f), z = AV3 + Rnd(13f, 110f);
                if (Mathf.Abs(z - AV3 - 30f) < 3f) continue;
                if (InCrossStreet(x) || (x > MX0 - 3f && x < XA && z < ParkEdgeZ(x) + 16f)) continue;   // ara sokak / kaymis cit
                if (Mathf.Abs(x - (SX1 + SX2) / 2) < 4f || Mathf.Abs(z - (AV3 + 62f)) < 4f) continue;
                if (new Vector2(x - (SX1 + SX2) / 2, z - (AV3 + 62f)).magnitude < 17f) continue;
                if (parkClear.Exists(c => (new Vector2(c.x, c.y) - new Vector2(x, z)).magnitude < c.z)) continue;
                Tree(new Vector3(x, 0, z), Rnd(0.9f, 1.6f));
            }
            // blue direction sign on the median
            var sp = new Vector3(EX + 22f, 0.2f, (AV1 + AV2) / 2);
            B.Cyl(stat, sp + Vector3.up * 1.6f, 0.07f, 3.2f, mMetal, true, null, "SignPost");
            B.Sign(stat, "Bakırköy ->\nAdliye", sp + new Vector3(0, 3.6f, -0.05f), Vector3.back, 2.6f, 1.2f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 40);
            B.Sign(stat, "Bakırköy ->\nAdliye", sp + new Vector3(0, 3.6f, 0.05f), Vector3.forward, 2.6f, 1.2f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 40);
        }

        // height of the hill east of the mall: flat by the avenue, climbing ~9% towards the back
        // yokus caddenin dibinden baslar (%17.5), otopark girisinden sonra yavasca yatisir (street view: yukarisi duze yakin) ve
        // HillZ0'a kadar hafif egimle devam eder. HTOP: arka ek binanin hizasindaki yukseklik
        const float HZ0 = 36f, HTOP = 17f, HEASE = 14f, HillZ0 = -520f;
        static float Hill(float x, float z)
        {
            if (x < L - 0.01f) return 0f;
            const float g = 0.175f, g2 = 0.02f, S1 = 66f, D = 74f;   // dik bolum S1'de biter, D boyunca yatisir
            float s = Mathf.Clamp(HZ0 - z, 0f, HZ0 - HillZ0);
            if (s < HEASE) return g * s * s / (2f * HEASE);
            float y = g * (Mathf.Min(s, S1) - HEASE / 2f); if (s <= S1) return y;
            float u = Mathf.Min(s - S1, D);
            return y + g * u - (g - g2) * u * u / (2f * D) + g2 * Mathf.Max(0f, s - S1 - D)
                + Ramp(s - 140f, 30f) * 0.024f - Ramp(s - 297f, 20f) * 0.044f;   // gercek yukseklikler: z -104..-271 arasi ~%4.4, sonra duz (24 m)
        }
        /// <summary>0'dan baslayip len metrede 1 egime cikan dogrunun yuksekligi.</summary>
        static float Ramp(float u, float len) => u <= 0f ? 0f : u < len ? u * u / (2f * len) : u - len / 2f;
        static float HillSlope(float z) => (Hill(L, z - 0.5f) - Hill(L, z + 0.5f));
        /// <summary>The side road bends to the left (+x) as it climbs (street view: Bağlar Yolu).</summary>
        // yan yol yokusu kivrilmadan dumduz gider (eskiden z < -10 icin min(45, 0.011*(-10-z)^2) kadar +x yonune kivriliyordu)
        static float Bend(float z) => 0f;
        static float BendYaw(float z) => Mathf.Atan(Bend(z - 0.5f) - Bend(z + 0.5f)) * Mathf.Rad2Deg;

        // ---- parkin dogu kosesi (street view): kuzeye giden bir ara sokak, ondan caddeye saga donup katilan bir yol
        //      (ucgen cim ada + yaya gecidi), caddenin park tarafina eklenen katilma seridi; parkin cephesi kosede oval doner
        const float MX0 = 140f, MX1 = 170f, MW = 3.5f;   // katilma seridi: MX0..MX1 arasi genisler, XA'ya kadar MW genisliginde
        const float XA = 204f, CR = 16f, SL = 4f;         // donus yolu: park kenari XA'da yaricapi CR olan yayla kivrilir, serit genisligi SL
        const float XC0 = XA + CR + SL, XC1 = XC0 + 14f;  // ara sokak (iki yonlu, 2+2 serit)
        const float CE = 6f, ZN = AV3 + 450f;
        const float RS = 45f, RS2 = RS + 6f;   // dogu kose: caddeden Fikret Yuzatli'ya saga donus yolu (kaldirim yayi RS, ada tarafi RS2)             // ara sokagin dogusundaki kose yaricapi, sokagin (Fikret Yuzatli Cd.) bittigi yer
        const float XM = (XC0 + XC1) / 2, CZ0 = AV3 + 60f; // sokagin orta cizgisi kavsakta; CZ0'dan sonra yavasca +x'e (haritada guneye) kivrilir
        const float ZP = AV3 + 185f;                       // park sokak boyunca burada biter
        const float FZ = AV3 + 62f;                        // parkin ortasindaki cesmenin z'si (dogu yolu ve Fikret Yuzatli kapisi bu hizada)
        const float ZCanal = ZP + 12f, ZCirpici = AV3 + 285f;   // parktan sonra dere, depolar, Cirpici Kosuyolu Sk.
        static readonly float[] SideStreets = { };   // sokagin guneyindeki yan sokaklar (simdilik yok)

        /// <summary>Fikret Yuzatli Cd. orta cizgisinin x'i (z'ye gore): kavsakta duz, sonra yumusakca kivrilip capraz devam eder.</summary>
        static float CrossCx(float z) { float b = z - CZ0; return b <= 0f ? XM : b < 100f ? XM + 0.0011f * b * b : XM + 11f + 0.22f * (b - 100f); }
        /// <summary>Sokagin sola (parka / kuzeye) bakan birim normali.</summary>
        static Vector2 CrossN(float z) { float b = z - CZ0, sl = b <= 0f ? 0f : b < 100f ? 0.0022f * b : 0.22f; return new Vector2(-1f, sl).normalized; }
        /// <summary>Sokagin bati (park) yarisinin genisligi: kavsakta donus yolu da icinde (11 m), sonra 7 m'ye iner.</summary>
        static float CrossWestW(float z) => (XM - XA - CR) - ((XM - XA - CR) - 7f) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((z - SlipCentre.y - 10f) / 30f));
        static Vector2 CrossPt(float z, float off) => new Vector2(CrossCx(z), z) + CrossN(z) * off;
        /// <summary>Bu nokta bir yan sokagin agzinda mi (kaldirim ve agac seridi orada kesilir)?</summary>
        static bool AtSideStreet(Vector2 m, float margin = 0f)
        {
            if (m.y < AV3 + 20f) return false;
            if (m.x < CrossCx(m.y)) return Mathf.Abs(m.y - ZCirpici) < 4.5f + margin;
            foreach (var zs in SideStreets) if (Mathf.Abs(m.y - zs) < 4f + margin) return true;
            return false;
        }
        static Vector2 SlipCentre => new Vector2(XA, AV3 + MW + CR);

        /// <summary>Caddenin park tarafi kenari (z), kosenin batisinda: katilma seridi kadar genisler.</summary>
        static float ParkEdgeZ(float x) => x <= MX0 ? AV3 : AV3 + MW * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - MX0) / (MX1 - MX0)));
        static bool InCrossStreet(float x) => x > XA - 3f;   // sokak ve dogusundaki mahalle: park agaclari buraya girmez

        /// <summary>Parkin cephe cizgileri (cadde/sokak tarafindaki kenar) ve parka bakan normalleri: batidaki (kose + ara sokagin bati yani)
        /// ve dogudaki (ara sokagin dogu yani + caddenin devami).</summary>
        static void ParkEdges(out List<Vector2> wp, out List<Vector2> wn, out List<Vector2> wq, out List<Vector2> wqn, out List<Vector2> ep, out List<Vector2> en)
        {
            const float GX = (SX1 + SX2) / 2, GW = 8f;
            var xs = new List<float> { GX - GW, GX + GW, MX1 };
            for (float x = -400f; x < MX0; x += 50f) xs.Add(x);
            for (float x = MX0; x < MX1; x += 3f) xs.Add(x);
            xs.Sort();
            // park cephesi: cadde boyunca, kosede oval, sonra Fikret Yuzatli Cd.'nin bati yaninda parkin bittigi yere kadar
            wp = new List<Vector2>();
            foreach (var x in xs) if (wp.Count == 0 || x - wp[wp.Count - 1].x > 0.01f) wp.Add(new Vector2(x, ParkEdgeZ(x)));
            var c = SlipCentre;
            for (float a = -90f; a <= 0.01f; a += 5f) { float r = a * Mathf.Deg2Rad; wp.Add(c + CR * new Vector2(Mathf.Cos(r), Mathf.Sin(r))); }
            var zl = new List<float> { FZ - 8f, FZ + 8f };   // kapinin kenarlari tam nokta olsun (cit orada kesilir)
            for (float z = c.y + 8f; z < ZP - 0.01f; z += 8f) zl.Add(z);
            zl.Sort();
            foreach (var z in zl) if (z - wp[wp.Count - 1].y > 0.5f) wp.Add(CrossPt(z, CrossWestW(z)));
            wp.Add(CrossPt(ZP, CrossWestW(ZP)));
            // parktan sonra sokagin bati yani
            wq = new List<Vector2>();
            for (float z = ZP; z < ZN - 0.01f; z += 4f) wq.Add(CrossPt(z, 7f));
            wq.Add(CrossPt(ZN, 7f));
            // sokagin dogu yani (mahalle tarafi), kosede oval, sonra caddenin dogu devami
            ep = new List<Vector2>();
            for (float z = ZN; z > AV3 + RS + 0.01f; z -= 4f) ep.Add(CrossPt(z, -7f));
            var ce = new Vector2(XC1 + RS, AV3 + RS);
            for (float a = 180f; a <= 270.01f; a += 5f) { float r = a * Mathf.Deg2Rad; ep.Add(ce + RS * new Vector2(Mathf.Cos(r), Mathf.Sin(r))); }
            for (float x = XC1 + RS + 40f; x < 400f; x += 50f) ep.Add(new Vector2(x, AV3));
            ep.Add(new Vector2(400f, AV3));
            wn = EdgeNormals(wp); wqn = EdgeNormals(wq); en = EdgeNormals(ep);
        }

        /// <summary>Her kosede iki komsu parcanin sol normallerinin ortalamasi (koselerde serit genisligi korunsun diye olcekli).</summary>
        static List<Vector2> EdgeNormals(List<Vector2> p)
        {
            var n = new List<Vector2>(p.Count);
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 dA = (p[Mathf.Max(i, 1)] - p[Mathf.Max(i, 1) - 1]).normalized, dB = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Min(i + 1, p.Count - 1) - 1]).normalized;
                Vector2 nA = new Vector2(-dA.y, dA.x), nB = new Vector2(-dB.y, dB.x), m = (nA + nB).normalized;
                n.Add(m / Mathf.Max(0.5f, Vector2.Dot(m, nA)));
            }
            return n;
        }

        /// <summary>Kenar cizgisinden a..b uzaklikta (parka dogru) uzanan serit: her parca ayri bir prizma.</summary>
        void EdgeStrip(string name, List<Vector2> p, List<Vector2> n, float a, float b, float y0, float y1, Material top, Material side, float uv, bool collider, System.Func<Vector2, bool> skip = null)
        {
            for (int i = 0; i + 1 < p.Count; i++)
            {
                if (skip != null && skip((p[i] + p[i + 1]) / 2)) continue;
                var q = new List<Vector2> { p[i] + n[i] * a, p[i + 1] + n[i + 1] * a, p[i + 1] + n[i + 1] * b, p[i] + n[i] * b };
                B.Prism(stat, name, q, y0, y1, top, side, uv, collider);
            }
        }

        /// <summary>Cizgi boyunca her `step` metrede bir nokta (konum, parka bakan birim normal, ilerleme yonu).</summary>
        static IEnumerable<(Vector2 p, Vector2 n, Vector2 t)> Along(List<Vector2> p, List<Vector2> n, float step, float start = 0f)
        {
            float s = start;
            for (int i = 0; i + 1 < p.Count; i++)
            {
                float len = (p[i + 1] - p[i]).magnitude;
                if (len < 1e-4f) continue;
                var t = (p[i + 1] - p[i]) / len;
                for (; s <= len; s += step) { float k = s / len; yield return (Vector2.Lerp(p[i], p[i + 1], k), Vector2.Lerp(n[i], n[i + 1], k).normalized, t); }
                s -= len;
            }
        }

        /// <summary>Katilma seridi, donus yolu, ara sokak, ucgen ada ve yaya gecidi.</summary>
        void BuildSlipRoad()
        {
            var kerb = B.Lit(new Color(0.72f, 0.72f, 0.70f), 0.2f);
            var grassTop = B.Lit(Color.white, 0.05f, 0, Tex.Noise("drygrass", new Color(0.52f, 0.5f, 0.3f), 0.3f, 128, 13));   // yazin sararmis cim (street view)
            var c = SlipCentre;
            // caddenin park tarafina eklenen katilma seridi (MX0'dan itibaren genisler)
            var xs = new List<float>();
            for (float x = MX0; x < MX1; x += 3f) xs.Add(x);
            xs.Add(MX1); xs.Add(XA);
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float za = ParkEdgeZ(xs[i]), zb = ParkEdgeZ(xs[i + 1]);
                if (zb - AV3 < 0.05f) continue;
                B.Prism(stat, "MergeLane", new List<Vector2> { new Vector2(xs[i], AV3 - 0.05f), new Vector2(xs[i + 1], AV3 - 0.05f), new Vector2(xs[i + 1], zb), new Vector2(xs[i], za) }, -0.3f, 0.04f, mAsphalt, mAsphalt, 0.1f);
            }
            // ara sokaktan caddeye saga donen yol (yay)
            for (float a = -90f; a < -0.01f; a += 5f)
            {
                float r0 = a * Mathf.Deg2Rad, r1 = (a + 5f) * Mathf.Deg2Rad;
                Vector2 u0 = new Vector2(Mathf.Cos(r0), Mathf.Sin(r0)), u1 = new Vector2(Mathf.Cos(r1), Mathf.Sin(r1));
                B.Prism(stat, "SlipLane", new List<Vector2> { c + u0 * CR, c + u1 * CR, c + u1 * (CR + SL), c + u0 * (CR + SL) }, -0.3f, 0.04f, mAsphalt, mAsphalt, 0.1f);
            }
            // ara sokak (kuzeye)
            B.Prism(stat, "CrossStreet", B.Rect(XA + CR, AV3 - 0.05f, XC1, c.y), -0.3f, 0.035f, mAsphalt, mAsphalt, 0.1f);   // adanin ve yayin altinda kalan kisim bosluk birakmasin
            // Fikret Yuzatli Cd.: kavsaktan sonra yumusakca kivrilip uzun bir yol olarak devam eder
            var cl = new List<float>();
            for (float z = c.y; z < ZN - 0.01f; z += 8f) cl.Add(z);
            cl.Add(ZN);
            for (int i = 0; i + 1 < cl.Count; i++)
            {
                float za = cl[i], zb = cl[i + 1];
                B.Prism(stat, "CrossStreet", new List<Vector2> { CrossPt(za, -7f), CrossPt(zb, -7f), CrossPt(zb, CrossWestW(zb)), CrossPt(za, CrossWestW(za)) }, -0.3f, 0.04f, mAsphalt, mAsphalt, 0.1f);
            }
            for (float z = AV3 + 42f; z < ZN - 2f; z += 9f)
            {
                var nz = CrossN(z);
                var rot = Quaternion.LookRotation(new Vector3(nz.y, 0, -nz.x));
                foreach (float off in new[] { -3.5f, 0f, 3.5f })
                {
                    var q = CrossPt(z, off);
                    B.Box(stat, new Vector3(q.x, 0.05f, q.y), new Vector3(0.15f, 0.01f, off == 0f ? 5f : 3f), mLine, false, rot, "LaneDash", false);
                }
            }

            // ara sokagin agzi (street view): ortada kaldirimli ayirici ada, yaya gecidi, "sagdan gidiniz" levhasi, kollu trafik isigi
            float xm = (XC0 + XC1) / 2, zi0 = AV3 + 10f, zi1 = AV3 + 38f;
            B.Prism(stat, "CrossIsland", B.Rect(xm - 1f, zi0, xm + 1f, zi1), -0.3f, 0.15f, mPaving, kerb);
            B.Cyl(stat, new Vector3(xm, 0.075f, zi0), 1f, 0.15f, mPaving, true, null, "CrossIslandNose");
            B.Cyl(stat, new Vector3(xm, 0.075f, zi1), 1f, 0.15f, mPaving, true, null, "CrossIslandNose");
            for (float x = xm + 1.6f; x < XC1 - 0.3f; x += 1f)
                B.Box(stat, new Vector3(x, 0.05f, AV3 + 6f), new Vector3(0.5f, 0.01f, 3f), mWhite, false, null, "Zebra", false);
            // caddeye duz cikan yarim gercekte yok: cim ada (cikanlar soldaki donus yolunu kullanir)
            B.Prism(stat, "SlipIsland", new List<Vector2> { new Vector2(XC0, AV3), new Vector2(xm - 1f, AV3), new Vector2(xm - 1f, zi1), new Vector2(XC0 + 4.2f, zi1), new Vector2(XC0 + 0.8f, AV3 + 27.5f), new Vector2(XC0, c.y) }, -0.3f, 0.2f, grassTop, kerb, 0.2f);
            {
                var kp = new Vector3(xm, 0.15f, zi0 - 0.3f);
                B.Cyl(stat, kp + Vector3.up * 1.1f, 0.05f, 2.2f, mMetal, true, null, "SignPost");
                B.Cyl(stat, kp + new Vector3(0, 2.0f, -0.06f), 0.32f, 0.03f, B.Lit(new Color(0.1f, 0.3f, 0.75f), 0.4f), false, Quaternion.Euler(90, 0, 0), "KeepRightSign");
                B.Box(stat, kp + new Vector3(0f, 2.02f, -0.09f), new Vector3(0.07f, 0.34f, 0.01f), mWhite, false, Quaternion.Euler(0, 0, 45f), "KeepRightArrow", false);
                B.Box(stat, kp + new Vector3(0.1f, 1.92f, -0.09f), new Vector3(0.13f, 0.13f, 0.01f), mWhite, false, Quaternion.Euler(0, 0, 45f), "KeepRightArrow", false);
                B.Box(stat, kp + new Vector3(0, 1.2f, -0.07f), new Vector3(0.45f, 0.55f, 0.03f), B.Lit(new Color(0.95f, 0.78f, 0.1f), 0.3f), false, null, "ChevronPanel", false);
                foreach (float sx in new[] { -0.13f, 0f, 0.13f })
                    B.Box(stat, kp + new Vector3(sx, 1.2f, -0.09f), new Vector3(0.07f, 0.5f, 0.01f), mDark, false, Quaternion.Euler(0, 0, 45f), "ChevronStripe", false);
            }
            // (buradaki kollu trafik isigi kullanici istegiyle kaldirildi)
            // donus yolu ile kavsak arasindaki ucgen cim ada (koseye bakan kenarlari duz, yola bakan kenari kavisli)
            var k = new Vector2(XC0, AV3);
            float ro = CR + SL, aStart = Mathf.Asin(Mathf.Clamp((k.y - c.y) / ro, -1f, 1f)) * Mathf.Rad2Deg, aEnd = Mathf.Acos(Mathf.Clamp((k.x - c.x) / ro, -1f, 1f)) * -Mathf.Rad2Deg;
            const int Segs = 8;
            for (int i = 0; i < Segs; i++)
            {
                float r0 = Mathf.Lerp(aStart, aEnd, i / (float)Segs) * Mathf.Deg2Rad, r1 = Mathf.Lerp(aStart, aEnd, (i + 1) / (float)Segs) * Mathf.Deg2Rad;
                B.Prism(stat, "SlipIsland", new List<Vector2> { k, c + ro * new Vector2(Mathf.Cos(r0), Mathf.Sin(r0)), c + ro * new Vector2(Mathf.Cos(r1), Mathf.Sin(r1)) }, -0.3f, 0.2f, grassTop, kerb, 0.2f);
            }
            // donus yolunda yaya gecidi + iki yanda "yaya gecidi" levhasi
            {
                float r = -45f * Mathf.Deg2Rad;
                Vector2 u = new Vector2(Mathf.Cos(r), Mathf.Sin(r)), t = new Vector2(-u.y, u.x);
                var rot = Quaternion.LookRotation(new Vector3(t.x, 0, t.y));
                for (int i = 0; i < 5; i++)
                {
                    var q = c + u * (CR + 0.4f + 0.8f * i);
                    B.Box(stat, new Vector3(q.x, 0.05f, q.y), new Vector3(0.45f, 0.01f, 2.6f), mWhite, false, rot, "Zebra", false);
                }
                foreach (float rr in new[] { CR - 1f, CR + SL + 1.6f })
                {
                    var q = c + u * rr;
                    var post = new Vector3(q.x, 0.15f, q.y);
                    B.Cyl(stat, post + Vector3.up * 1.2f, 0.05f, 2.4f, mMetal, true, null, "SignPost");
                    B.Sign(stat, "YAYA\nGEÇİDİ", post + Vector3.up * 2.55f + new Vector3(t.x, 0, t.y) * 0.06f, new Vector3(t.x, 0, t.y), 0.75f, 0.75f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
                }
            }
        }

        /// <summary>
        /// Fikret Yuzatli Cd. cevresi (uydu haritasi): guneyinde kirmizi catili alcak apartmanlarla dolu bir mahalle ve yan sokaklari;
        /// kuzeyinde parktan sonra bir dere, "Zirve Depolar", Cirpici Kosuyolu Sk., eski fabrika binalari ve bir futbol sahasi.
        /// </summary>
        void BuildFikretYuzatli()
        {
            var kerb = B.Lit(new Color(0.72f, 0.72f, 0.70f), 0.2f);
            // (guney tarafi bos birakildi: mahalle ve yan sokaklar kaldirildi)
            // ---- kuzey (parktan sonra): dere
            float edge = CrossPt(ZCanal, 7f + 7.4f).x;
            var water = B.Lit(new Color(0.22f, 0.34f, 0.38f), 0.85f);
            var concrete = B.Lit(new Color(0.62f, 0.62f, 0.6f), 0.15f);
            B.Box(stat, new Vector3(edge - 120f, 0.03f, ZCanal), new Vector3(240f, 0.04f, 6f), water, false, null, "Creek", false);
            foreach (float sd in new[] { -1f, 1f })
                B.Box(stat, new Vector3(edge - 120f, 0.35f, ZCanal + sd * 3.2f), new Vector3(240f, 0.7f, 0.4f), concrete, true, null, "CreekWall");
            // depolar
            var shed = B.Lit(new Color(0.78f, 0.78f, 0.75f), 0.25f);
            var shedRoof = B.Lit(new Color(0.36f, 0.42f, 0.48f), 0.35f, 0.3f);
            foreach (float zr in new[] { ZCanal + 24f, ZCanal + 52f })
            {
                float de = CrossPt(zr, 7f + 7.4f + 3f).x;
                for (int k = 0; k < 2; k++)
                {
                    var wc = new Vector3(de - 24f - 46f * k, 0, zr);
                    B.Box(stat, wc + Vector3.up * 4f, new Vector3(40f, 8f, 18f), shed, true, null, "Depot");
                    B.Box(stat, wc + Vector3.up * 8.2f, new Vector3(41f, 0.4f, 19f), shedRoof, false, null, "DepotRoof");
                    B.Box(stat, wc + new Vector3(20.05f, 2.5f, 0), new Vector3(0.1f, 5f, 7f), mDark, false, null, "DepotDoor", false);
                }
            }
            {
                var sp = new Vector3(CrossPt(ZCanal + 10f, 7f + 7.4f + 1f).x, 0.15f, ZCanal + 10f);
                B.Cyl(stat, sp + Vector3.up * 1.6f, 0.08f, 3.2f, mMetal, true, null, "SignPost");
                B.Sign(stat, "ZİRVE DEPOLAR", sp + new Vector3(0.06f, 3.3f, 0), Vector3.right, 3.6f, 0.7f, new Color(0.12f, 0.2f, 0.45f), Color.white, true, 40);
            }
            // Cirpici Kosuyolu Sk. (kuzeye)
            {
                float ex = CrossPt(ZCirpici, 7f).x + 0.5f;
                B.Prism(stat, "CirpiciSk", B.Rect(ex - 250f, ZCirpici - 4f, ex, ZCirpici + 4f), -0.3f, 0.04f, mAsphalt, mAsphalt, 0.1f);
                foreach (float sd in new[] { -1f, 1f })
                    B.Prism(stat, "CirpiciWalk", B.Rect(ex - 250f, sd > 0 ? ZCirpici + 4f : ZCirpici - 7f, ex - 8.5f, sd > 0 ? ZCirpici + 7f : ZCirpici - 4f), -0.3f, 0.15f, mPaving, kerb, 0.25f);
                var sn = new Vector3(ex - 9.5f, 0.15f, ZCirpici + 5.5f);
                B.Cyl(stat, sn + Vector3.up * 1.5f, 0.05f, 3f, mMetal, true, null, "StreetSignPole");
                B.Sign(stat, "ÇIRPICI KOŞUYOLU SK.", sn + new Vector3(0.04f, 2.9f, 0), Vector3.right, 2.2f, 0.35f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
                B.Sign(stat, "ÇIRPICI KOŞUYOLU SK.", sn + new Vector3(-0.04f, 2.9f, 0), Vector3.left, 2.2f, 0.35f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
            }
            // eski fabrika binalari ve futbol sahasi
            {
                float fe = CrossPt(AV3 + 345f, 7f + 7.4f + 6f).x;
                var fc = new Vector3(fe - 55f, 0, AV3 + 345f);
                B.Box(stat, fc + Vector3.up * 4.5f, new Vector3(100f, 9f, 32f), B.Lit(new Color(0.55f, 0.55f, 0.53f), 0.2f), true, null, "Factory");
                B.Box(stat, fc + Vector3.up * 9.25f, new Vector3(101f, 0.5f, 33f), B.Lit(new Color(0.3f, 0.3f, 0.32f), 0.3f), false, null, "FactoryRoof");
                // saha, Turan Gunes Cd.'deki akaryakit istasyonunun arkasinda kalir (eskiden caddeye bitisikti)
                float pe = CrossPt(AV3 + 395f, 7f + 7.4f + 8f).x;
                var pc = new Vector3(pe - 45f, 0, AV3 + 395f);
                B.Box(stat, pc + Vector3.up * 0.02f, new Vector3(90f, 0.04f, 55f), B.Lit(new Color(0.25f, 0.55f, 0.25f), 0.1f), false, null, "Pitch", false);
                foreach (var (o, sz) in new[] { (new Vector3(0, 0, 27f), new Vector3(90f, 0.01f, 0.2f)), (new Vector3(0, 0, -27f), new Vector3(90f, 0.01f, 0.2f)),
                                               (new Vector3(44.9f, 0, 0), new Vector3(0.2f, 0.01f, 55f)), (new Vector3(-44.9f, 0, 0), new Vector3(0.2f, 0.01f, 55f)),
                                               (Vector3.zero, new Vector3(0.2f, 0.01f, 55f)) })
                    B.Box(stat, pc + o + Vector3.up * 0.05f, sz, mWhite, false, null, "PitchLine", false);
                GasStation(new Vector3(CrossPt(ZN - 26f, 7f + 7.4f + 6f).x, 0f, ZN - 4.4f), pe - 90f);
            }
            BuildFikretEnd();
            // sokak levhasi kavsakta
            {
                var sn = new Vector3(XC1 + 2f, 0.15f, AV3 + 13f);
                B.Cyl(stat, sn + Vector3.up * 1.5f, 0.05f, 3f, mMetal, true, null, "StreetSignPole");
                B.Sign(stat, "FİKRET YÜZATLI CD.", sn + new Vector3(0, 2.9f, -0.04f), Vector3.back, 2.2f, 0.35f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
                B.Sign(stat, "FİKRET YÜZATLI CD.", sn + new Vector3(0, 2.9f, 0.04f), Vector3.forward, 2.2f, 0.35f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
            }
        }

        /// <summary>
        /// Fikret Yuzatli Cd.'nin ucu (uydu haritasi): yol, x boyunca uzanan genis bir caddeye (T kavsak) baglanir. Caddenin karsisina
        /// 74. Sk. ve Site sokagi acilir; Fikret Yuzatli'nin guneyinde "The Istanbul Rezidans" kuleleri, caddenin karsisinda orta katli
        /// bloklar, caddenin guney ucunda bir veteriner klinigi.
        /// </summary>
        void BuildFikretEnd()
        {
            var kerb = B.Lit(new Color(0.72f, 0.72f, 0.70f), 0.2f);
            float cx = CrossCx(ZN);
            float g0 = cx - 160f, g1 = cx + 260f, gz0 = ZN, gz1 = ZN + 14f;   // ana cadde: x boyunca, z = ZN..ZN+14
            float x74 = cx - 30f, xSite = cx + 85f;                           // karsiya acilan sokaklar
            // ana cadde + cizgiler
            for (float x = g0; x < g1 - 0.01f; x += 60f)
                B.Prism(stat, "GunesCd", B.Rect(x, gz0, Mathf.Min(x + 60f, g1), gz1), -0.3f, 0.04f, mAsphalt, mAsphalt, 0.1f);
            for (float x = g0 + 3f; x < g1 - 3f; x += 9f)
                foreach (float z in new[] { gz0 + 3.5f, gz0 + 7f, gz0 + 10.5f })
                    if (Mathf.Abs(x - cx) > 9f || z > gz0 + 8f)
                        B.Box(stat, new Vector3(x, 0.05f, z), new Vector3(z == gz0 + 7f ? 5f : 3f, 0.01f, 0.15f), mLine, false, null, "LaneDash", false);
            // kaldirimlar (Fikret Yuzatli'nin agzinda ve karsi sokaklarin agzinda bosluk)
            float fa = CrossPt(ZN, 7f).x - 0.3f, fb = CrossPt(ZN, -7f).x + 0.3f;
            foreach (var seg in new[] { new Vector2(g0, fa), new Vector2(fb, g1) })
                B.Prism(stat, "GunesWalk", B.Rect(seg.x, gz0 - 4.4f, seg.y, gz0), -0.3f, 0.15f, mPaving, kerb, 0.25f);
            foreach (var seg in new[] { new Vector2(g0, x74 - 4f), new Vector2(x74 + 4f, xSite - 4f), new Vector2(xSite + 4f, g1) })
                B.Prism(stat, "GunesWalk", B.Rect(seg.x, gz1, seg.y, gz1 + 4.4f), -0.3f, 0.15f, mPaving, kerb, 0.25f);
            foreach (float xs in new[] { x74, xSite })
                B.Prism(stat, "SideStreet", B.Rect(xs - 4f, gz1 - 0.05f, xs + 4f, gz1 + 140f), -0.3f, 0.04f, mAsphalt, mAsphalt, 0.1f);
            {
                var sn = new Vector3(x74 - 5f, 0.15f, gz1 + 5.5f);
                B.Cyl(stat, sn + Vector3.up * 1.5f, 0.05f, 3f, mMetal, true, null, "StreetSignPole");
                B.Sign(stat, "74. SK.", sn + new Vector3(0, 2.9f, -0.04f), Vector3.back, 1.2f, 0.35f, new Color(0.1f, 0.3f, 0.75f), Color.white, true, 30);
            }

            // The Istanbul Rezidans: Fikret Yuzatli'nin guneyinde yuksek kuleler
            float EdgeX(float z) => CrossPt(z, -14.4f).x;
            var towerCols = new[] { new Color(0.86f, 0.82f, 0.74f), new Color(0.78f, 0.78f, 0.76f), new Color(0.82f, 0.76f, 0.68f) };
            // eski 9 kulenin rastgele sayilari yine cekilir (dunyanin geri kalaninin yeri degismesin)
            for (int i = 0; i < 9; i++) { rng.Next(7); rng.Next(towerCols.Length); }
            IstanbulRezidans(EdgeX);   // iki kademeli cam kule + alcak AVM katlari (MallGenerator.Rezidans.cs)
            {
                var sp = new Vector3(EdgeX(ZN - 40f) + 2f, 0.15f, ZN - 40f);
                B.Box(stat, sp + Vector3.up * 0.6f, new Vector3(0.6f, 1.2f, 5f), B.Lit(new Color(0.25f, 0.25f, 0.27f), 0.4f), true, null, "SiteSign");
                B.Sign(stat, "THE İSTANBUL\nREZİDANS", sp + new Vector3(-0.32f, 0.65f, 0), Vector3.left, 4.6f, 1f, new Color(0, 0, 0, 0), new Color(0.95f, 0.85f, 0.55f), true, 40);
            }
            // veteriner klinigi: caddenin guney ucunda, bati yaninda
            {
                var vc = new Vector3(cx + 150f, 0, gz0 - 4.4f - 8f);
                B.Box(stat, vc + Vector3.up * 3.2f, new Vector3(14f, 6.4f, 12f), B.Lit(new Color(0.93f, 0.93f, 0.9f), 0.3f), true, null, "VetClinic");
                B.Box(stat, vc + Vector3.up * 6.6f, new Vector3(14.4f, 0.4f, 12.4f), B.Lit(new Color(0.4f, 0.42f, 0.45f), 0.3f), false, null, "VetRoof");
                B.Sign(stat, "ZEYTİNBURNU\nVETERİNER KLİNİĞİ", vc + new Vector3(0, 4.8f, 6.05f), Vector3.forward, 6f, 1.4f, new Color(0.1f, 0.5f, 0.45f), Color.white, true, 40);
            }
            // caddenin karsisi: orta katli bloklar
            var blockCols = new[] { new Color(0.9f, 0.86f, 0.78f), new Color(0.84f, 0.84f, 0.82f), new Color(0.88f, 0.8f, 0.7f) };
            foreach (float zr in new[] { gz1 + 4.4f + 13f, gz1 + 4.4f + 45f, gz1 + 4.4f + 77f })
                for (float x = g0 + 20f; x < g1 - 15f; x += 34f)
                {
                    if (Mathf.Abs(x - x74) < 16f || Mathf.Abs(x - xSite) < 16f) continue;
                    Tower(new Vector3(x, 0, zr), Rnd(18f, 23f), Rnd(13f, 16f), 6 + rng.Next(4), blockCols[rng.Next(blockCols.Length)]);
                }
            BuildBusLine(cx);
        }

        /// <summary>
        /// 93T hatti: Gunes Cd.'nin dogu ucundan baslar, kuzey kaldirimindaki duraktan yolcu alir, Fikret Yuzatli Cd.'ye
        /// sola doner, asagi inip donus yolundan caddeye katilir ve Marmara Forum'un karsisindaki Cirpici Park duraginda
        /// yolcu indirir. Caddenin bati ucunda (gorus disinda) hattin basina doner. Iki otobus yarim hat arayla calisir.
        /// </summary>
        void BuildBusLine(float cx)
        {
            if (Outbreak.Enabled && !Outbreak.Traffic) return;
            float zw = ZN + 11.75f, xStop = cx + 204f;   // bati yonlu kaldirim seridi, kalkis duragi

            // kalkis duragi: Cirpici Park duragiyla ayni model; BusStop caddenin park kenarina (AV3) gore kurar, z'si kaydirilmis bir kapta kur
            var holder = new GameObject("BusStopRezidans").transform;
            holder.SetParent(stat, false);
            holder.localPosition = new Vector3(0f, 0f, ZN + 14f - AV3);
            var keep = stat; stat = holder;
            BusStop(xStop, "İSTANBUL REZİDANS");
            stat = keep;

            var pts = new List<Vector2> { new Vector2(cx + 258f, zw) };
            // sola donus: Gunes Cd. -> Fikret Yuzatli Cd.'nin guneye inen (bati) yarisi; yumusak kavisle
            float Off(float z) => Mathf.Lerp(9f, 4.5f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SlipCentre.y + 8f, SlipCentre.y + 40f, z)));
            var corner = CrossPt(zw - CrossN(zw).y * 4.5f, 4.5f);
            var after = CrossPt(ZN - 24f, 4.5f);
            Vector2 din = Vector2.left, dout = (after - corner).normalized;
            float T = 11f * Mathf.Tan(Vector2.Angle(din, dout) * 0.5f * Mathf.Deg2Rad);
            Vector2 p1 = corner - din * T, p2 = corner + dout * T;
            for (float k = 0f; k <= 1.001f; k += 0.1f) pts.Add((1 - k) * (1 - k) * p1 + 2 * k * (1 - k) * corner + k * k * p2);
            // Fikret Yuzatli boyunca asagi; kavsaga yaklasirken donus yoluna (x = XA + 18) kayar
            for (float z = p2.y - 6f; z > SlipCentre.y + 0.5f; z -= 6f) pts.Add(CrossPt(z, Off(z)));
            // donus yolu (yay) -> katilma seridi -> caddenin park tarafi kaldirim seridi
            float rr = CR + SL / 2;
            for (float a = 0f; a >= -90.01f; a -= 5f) { float r = a * Mathf.Deg2Rad; pts.Add(SlipCentre + rr * new Vector2(Mathf.Cos(r), Mathf.Sin(r))); }
            float zm = SlipCentre.y - rr, zl = AV3 - 1.7f;
            for (float x = XA - 6f; x > MX1; x -= 6f) pts.Add(new Vector2(x, zm));
            for (float x = MX1; x >= MX0 - 0.01f; x -= 3f) pts.Add(new Vector2(x, Mathf.Lerp(zl, zm, Mathf.SmoothStep(0f, 1f, (x - MX0) / (MX1 - MX0)))));
            pts.Add(new Vector2(-320f, zl));
            var line = new BusLine(pts);

            var up = holder.gameObject.AddComponent<BusStopPoint>();
            up.pickup = true; up.waitX = xStop; up.kerbZ = ZN + 14f; up.walkY = 0.15f;
            up.s = line.Nearest(new Vector3(xStop + 1f, 0f, zw));
            var downGo = new GameObject("BusStopCirpiciPark").transform;
            downGo.SetParent(dyn, false);
            var down = downGo.gameObject.AddComponent<BusStopPoint>();
            down.pickup = false; down.waitX = XB + 14f; down.kerbZ = AV3; down.walkY = 0.15f;
            down.s = line.Nearest(new Vector3(XB + 15f, 0f, zl));

            var fleet = dyn.gameObject.AddComponent<BusFleet>();
            for (int i = 0; i < 2; i++)
            {
                var bus = CityBus(Vector3.zero);
                var rb = bus.gameObject.AddComponent<RouteBus>();
                rb.line = line; rb.s0 = rb.s = line.Length * 0.5f * i; rb.maxSpeed = 10f;
                rb.avenueZ = AV3 + 2.5f; rb.stops = new[] { up, down };
                rb.ResetState();
                fleet.buses.Add(rb);
                // sofor + birkac oturan yolcu (sadece gorsel)
                BusPassenger.SeatIn(bus, new Vector3(-4.72f, -0.15f, -0.7f));
                foreach (var sp in new[] { new Vector3(-2.33f, -0.15f, -0.95f), new Vector3(0.52f, -0.15f, -0.5f), new Vector3(-1.0f, -0.15f, 0.86f), new Vector3(3.92f, -0.15f, 0.86f) })
                    if ((i == 0) || sp.z > 0f) BusPassenger.SeatIn(bus, sp);
            }
            BuildTrucks(fleet, line, cx);
        }

        /// <summary>
        /// Volvo tirlar (RouteTruck.cs), tek tek:
        /// 1) Gunes Cd.'nin dogu ucundan cikip 93T'nin yolunu izler (Fikret Yuzatli'dan asagi, caddeden batiya, ayni sona).
        /// 2) Caddenin dogu ucundan (hipodrom yani) batiya gelir, sagdaki donus yolundan Fikret Yuzatli'ya girer, yukari cikar,
        ///    Gunes Cd.'ye saga donup birinci hattin baslangicina kadar gider.
        /// Yolun sonuna varan tir basa doner: surekli yeni tir geliyor gibi gorunur.
        /// </summary>
        void BuildTrucks(BusFleet fleet, BusLine line1, float cx)
        {
            if (!Resources.Load<GameObject>("Trucks/truck")) return;
            // Cirpici Kosuyolu Sk. (Fikret Yuzatli'nin batisinda, x boyunca): bati ucu iki hattin da baslangic/bitis yeri
            float ex = CrossPt(ZCirpici, 7f).x + 0.5f, xw = ex - 248f;
            // 1) bati uctan doguya (sag serit), Fikret Yuzatli'ya saga donup 93T'nin yoluna katilir
            var ra = new List<Vector2>();
            float ze = ZCirpici - 2f;
            for (float x = xw; x < ex - 16f; x += 6f) ra.Add(new Vector2(x, ze));
            {
                var q1 = new Vector2(ex - 16f, ze);
                var qc = new Vector2(CrossPt(ze, 4.5f).x, ze);
                var q2 = CrossPt(ZCirpici - 16f, 4.5f);
                for (float k = 0f; k <= 1.001f; k += 0.1f) ra.Add((1 - k) * (1 - k) * q1 + 2 * k * (1 - k) * qc + k * k * q2);
            }
            var join = ra[ra.Count - 1];
            float sJoin = line1.Nearest(new Vector3(join.x, 0, join.y)) + 6f;
            float sFrom = new BusLine(ra).Length + 6f;
            for (float s = sJoin; s < line1.Length; s += 4f) { var v = line1.Sample(s); ra.Add(new Vector2(v.x, v.z)); }
            var v1 = line1.Sample(line1.Length); ra.Add(new Vector2(v1.x, v1.z));
            var lineA = new BusLine(ra);
            for (int k = 0; k < 4; k++)
            {
                float s = lineA.Length * (k + 0.3f) / 4f;
                var t = RouteTruck.Spawn(dyn, lineA, s, AV3 + 2.5f);   // tirlar tek tek gelir (konvoy yok)
                if (t) { t.shared = line1; t.sharedFrom = sFrom; t.sharedBusS = sJoin; fleet.trucks.Add(t); }
            }

            var pts = new List<Vector2>();
            float zl = AV3 - 1.7f, r = RS + 3.2f;
            var c = new Vector2(XC1 + RS, AV3 + RS);
            for (float x = 400f; x > c.x + 14f; x -= 6f) pts.Add(new Vector2(x, zl));
            // otobus seridinden donus yoluna (yaricap RS..RS2 arasi) yumusakca gec
            for (float x = c.x + 14f; x > c.x + 0.5f; x -= 3f) pts.Add(new Vector2(x, Mathf.Lerp(c.y - r, zl, Mathf.SmoothStep(0f, 1f, (x - c.x) / 14f))));
            for (float a = 270f; a >= 180f - 0.01f; a -= 4f) { float ar = a * Mathf.Deg2Rad; pts.Add(c + r * new Vector2(Mathf.Cos(ar), Mathf.Sin(ar))); }
            // Fikret Yuzatli'nin kuzeye cikan (dogu) yarisi
            float offF = XM - (XC1 - 3.2f);
            for (float z = c.y + 6f; z < ZCirpici - 18f; z += 6f) pts.Add(CrossPt(z, offF));
            // sola donus: Cirpici Kosuyolu Sk.'nin bati yonlu seridi, bati ucunda biter
            float zg = ZCirpici + 2f;
            var p1 = CrossPt(ZCirpici - 18f, offF);
            var corner = new Vector2(CrossPt(zg, offF).x, zg);
            var p2 = new Vector2(ex - 16f, zg);
            for (float k = 0f; k <= 1.001f; k += 0.1f) pts.Add((1 - k) * (1 - k) * p1 + 2 * k * (1 - k) * corner + k * k * p2);
            for (float x = p2.x - 6f; x > xw; x -= 6f) pts.Add(new Vector2(x, zg));
            pts.Add(new Vector2(xw, zg));
            var line2 = new BusLine(pts);
            for (int k = 0; k < 3; k++)
            {
                float s = line2.Length * (k + 0.5f) / 3f;
                var t = RouteTruck.Spawn(dyn, line2, s, AV3 + 2.5f);
                if (t) fleet.trucks.Add(t);
            }
        }

        /// <summary>Duz catili yuksek konut kulesi (kirmizi catili Apartment'tan farkli): pencere dokulu govde, cati plakasi, cati ustu kabin.</summary>
        void Tower(Vector3 p, float w, float d, int floors, Color col)
        {
            float h = floors * 3.1f;
            var m = B.Lit(col, 0.3f, 0, Tex.Apartment(), new Vector2(Mathf.Round(w / 3.5f), floors));
            B.Box(stat, p + Vector3.up * (h / 2), new Vector3(w, h, d), m, true, null, "Tower");
            B.Box(stat, p + Vector3.up * (h + 0.25f), new Vector3(w + 0.4f, 0.5f, d + 0.4f), B.Lit(new Color(0.5f, 0.5f, 0.52f), 0.3f), false, null, "TowerRoof");
            B.Box(stat, p + Vector3.up * (h + 1.9f), new Vector3(w * 0.3f, 2.8f, d * 0.3f), B.Lit(new Color(0.7f, 0.7f, 0.7f), 0.3f), false, null, "TowerCabin");
        }

        /// <summary>Centre line of the side road: an arc around the mall's +x end, then straight up the hill bending left.</summary>
        static List<(Vector2 c, Vector2 n)> SidePath()
        {
            var list = new List<(Vector2, Vector2)>();
            float rc = (SX1 + SX2) / 2 - L;
            for (float a = 74f; a > 0.01f; a -= 2f)
            {
                var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                list.Add((new Vector2(L, 0) + d * rc, d));
            }
            for (float z = 0f; z >= HillZ0; z -= 2f)
            {
                var t = new Vector2(Bend(z - 1f) - Bend(z), -1f).normalized;
                list.Add((new Vector2((SX1 + SX2) / 2 + Bend(z), z), new Vector2(-t.y, t.x)));
            }
            return list;
        }

        /// <summary>
        /// Yan yolun (yokusa cikan duz kismi) AVM tarafindaki asfalt kenarinin verilen z'deki x'i.
        /// Asfalt, orta cizgiye dik 7 m uzakliktaki noktalardan cizildigi icin kivrimda kenar hem x'te hem z'de kayar;
        /// kaldirim ve cim bu fonksiyonla tam asfaltin kenarina oturur.
        /// </summary>
        static float SideRoadEdgeX(float z)
        {
            if (z >= 0f) return SX1;
            float prevZ = 0f, prevX = SX1;
            for (float cz = 0f; cz >= -160f; cz -= 1f)
            {
                var t = new Vector2(Bend(cz - 1f) - Bend(cz), -1f).normalized;
                var n = new Vector2(-t.y, t.x);
                var c = new Vector2((SX1 + SX2) / 2 + Bend(cz), cz);
                var e = c - n * ((SX2 - SX1) / 2);   // AVM tarafi kenar noktasi (x, z)
                if (e.y <= z)
                {
                    float k = Mathf.Approximately(prevZ, e.y) ? 0f : (z - prevZ) / (e.y - prevZ);
                    return Mathf.Lerp(prevX, e.x, Mathf.Clamp01(k));
                }
                prevZ = e.y; prevX = e.x;
            }
            return prevX;
        }

        /// <summary>Replace NaN / zero / downward normals (from degenerate triangles) with up — they render as white bloom flares.</summary>
        static void SanitizeNormals(Mesh mesh)
        {
            var nrm = mesh.normals;
            for (int i = 0; i < nrm.Length; i++)
            {
                var q = nrm[i];
                if (float.IsNaN(q.x) || float.IsNaN(q.y) || float.IsNaN(q.z) || q.sqrMagnitude < 0.25f || q.y < 0.2f) nrm[i] = Vector3.up;
            }
            mesh.normals = nrm;
        }

        /// <summary>Sloped strip between two lateral offsets of the side-road path (vertices clipped to z &lt;= zMax).</summary>
        void PathMesh(string name, float offA, float offB, float zMax, float yOff, Material m, float uv, float zMin = -1000f)
        {
            var path = SidePath();
            path.RemoveAll(q => q.c.y < zMin);
            var v = new List<Vector3>(); var uvs = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j < path.Count; j++)
            {
                var (c, n) = path[j];
                var a = c + n * offA; var b = c + n * offB;
                a.y = Mathf.Min(a.y, zMax); b.y = Mathf.Min(b.y, zMax);
                if ((b - a).sqrMagnitude < 0.04f) b = a + (b - a).normalized * 0.2f + new Vector2(0.2f, 0f);   // keep a little width: no zero-area triangles
                v.Add(new Vector3(a.x, Hill(L, a.y) + yOff, a.y)); v.Add(new Vector3(b.x, Hill(L, b.y) + yOff, b.y));
                uvs.Add(a * uv); uvs.Add(b * uv);
                if (j < path.Count - 1) { int k = j * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uvs); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            // make sure the surface faces up whatever the winding
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0) { tri.Reverse(); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); }
            SanitizeNormals(mesh);
            mesh.RecalculateBounds();
            var go = new GameObject(name); go.transform.SetParent(stat, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Sloped strip between two z-dependent x edges (for the bending, climbing side road).</summary>
        void RoadMesh(string name, System.Func<float, float> xl, System.Func<float, float> xr, float z0, float z1, float yOff, Material m, float uv, System.Func<float, float> height = null, float step = 1.5f)
        {
            var v = new List<Vector3>(); var uvs = new List<Vector2>(); var tri = new List<int>();
            int n = Mathf.CeilToInt((z1 - z0) / step);
            for (int j = 0; j <= n; j++)
            {
                float z = Mathf.Lerp(z0, z1, j / (float)n), a = xl(z), b = Mathf.Max(xr(z), a + 0.001f), y = (height != null ? height(z) : Hill(L, z)) + yOff;
                v.Add(new Vector3(a, y, z)); v.Add(new Vector3(b, y, z));
                uvs.Add(new Vector2(a, z) * uv); uvs.Add(new Vector2(b, z) * uv);
                if (j < n) { int k = j * 2; tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uvs); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); SanitizeNormals(mesh); mesh.RecalculateBounds();
            var go = new GameObject(name); go.transform.SetParent(stat, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Walkable sloped surface following Hill(), built as one grid mesh (cells where skip()==true are left out).</summary>
        void HillGrid(string name, float x0, float x1, float z0, float z1, float yOff, Material m, float uv, System.Func<float, float, bool> skip)
        {
            const float st = 2f;
            int nx = Mathf.CeilToInt((x1 - x0) / st), nz = Mathf.CeilToInt((z1 - z0) / st);
            var v = new List<Vector3>(); var uvs = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Min(x0 + i * st, x1), z = Mathf.Min(z0 + j * st, z1);
                    v.Add(new Vector3(x, Hill(x, z) + yOff, z)); uvs.Add(new Vector2(x, z) * uv);
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float cx = x0 + (i + 0.5f) * st, cz = z0 + (j + 0.5f) * st;
                    if (skip != null && skip(cx, cz)) continue;
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    tri.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uvs); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); SanitizeNormals(mesh); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(stat, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ---- park entrance: wide stone plaza, white stone piers with caps, black iron double gate, olive trees in round beds
        void BuildParkGate(float gx, float gw, Material iron, bool main = true)
        {
            var granite = B.Lit(Color.white, 0.25f, 0, Tex.Noise("granite", new Color(0.62f, 0.63f, 0.64f), 0.08f, 64, 12), new Vector2(gw, 3f));
            var marble = B.Lit(new Color(0.93f, 0.92f, 0.88f), 0.35f);
            var olive = B.Lit(new Color(0.45f, 0.55f, 0.42f), 0.2f);
            float z0 = AV3 + 4.4f, z1 = AV3 + 13.5f;
            B.Box(stat, new Vector3(gx, 0.08f, (z0 + z1) / 2), new Vector3(gw * 2f, 0.16f, z1 - z0), granite, true, null, "GatePlaza");
            float zg = AV3 + 12.2f;
            // short white walls each side of the gate, then piers
            foreach (float sd in new[] { -1f, 1f })
            {
                B.Box(stat, new Vector3(gx + sd * (gw - 2.2f), 0.75f, zg), new Vector3(4.4f, 1.2f, 0.6f), marble, true, null, "GateWall");
                B.Box(stat, new Vector3(gx + sd * (gw - 2.2f), 1.4f, zg), new Vector3(4.6f, 0.12f, 0.75f), marble, false, null, "GateWallCap");
                var pier = new Vector3(gx + sd * 2.3f, 0, zg);
                B.Box(stat, pier + Vector3.up * 1.9f, new Vector3(0.9f, 3.8f, 0.9f), marble, true, null, "GatePier");
                B.Box(stat, pier + Vector3.up * 3.9f, new Vector3(1.15f, 0.25f, 1.15f), marble, false, null, "PierCap");
                B.Box(stat, pier + Vector3.up * 4.2f, new Vector3(0.7f, 0.35f, 0.7f), marble, false, null, "PierTop", false);
                B.Box(stat, pier + Vector3.up * 0.25f, new Vector3(1.05f, 0.5f, 1.05f), marble, false, null, "PierBase", false);
                // gate leaf (standing half open)
                var leaf = new GameObject("GateLeaf").transform;
                leaf.SetParent(stat, false);
                leaf.position = pier + new Vector3(-sd * 0.45f, 0, 0);
                leaf.rotation = Quaternion.Euler(0, sd * 55f, 0);
                float lw = 1.8f;
                B.Box(leaf, new Vector3(-sd * lw / 2, 0.2f, 0), new Vector3(lw, 0.06f, 0.06f), iron, false, null, "GateBar", false);
                B.Box(leaf, new Vector3(-sd * lw / 2, 1.3f, 0), new Vector3(lw, 0.06f, 0.06f), iron, false, null, "GateBar", false);
                B.Box(leaf, new Vector3(-sd * lw / 2, 2.6f, 0), new Vector3(lw, 0.06f, 0.06f), iron, false, null, "GateBar", false);
                for (float t = 0.1f; t < lw; t += 0.15f)
                {
                    float top = 2.6f + Mathf.Sin(t / lw * Mathf.PI) * 0.35f;
                    B.Box(leaf, new Vector3(-sd * t, top / 2 + 0.1f, 0), new Vector3(0.03f, top, 0.03f), iron, false, null, "GateSpindle", false);
                    B.Box(leaf, new Vector3(-sd * t, top + 0.15f, 0), new Vector3(0.06f, 0.12f, 0.06f), iron, false, null, "GateSpike", false);
                }
            }
            // name sign on the piers' lintel
            if (main) B.Box(stat, new Vector3(gx, 3.7f, zg - 0.05f), new Vector3(3.8f, 0.55f, 0.12f), B.Lit(new Color(0.12f, 0.24f, 0.16f), 0.4f), false, null, "GateSign");
            if (main) B.Sign(stat, "KUTSAL MEKAN", new Vector3(gx, 3.7f, zg - 0.13f), Vector3.back, 3.6f, 0.45f, new Color(0, 0, 0, 0), new Color(0.95f, 0.85f, 0.55f), true, 40);
            // olive trees in round beds on the plaza
            foreach (var op in new[] { new Vector2(gx - 5.5f, AV3 + 8.5f), new Vector2(gx + 5.8f, AV3 + 7.8f) })
            {
                var c = new Vector3(op.x, 0.16f, op.y);
                B.Cyl(stat, c + Vector3.up * 0.04f, 1.1f, 0.08f, B.Lit(new Color(0.5f, 0.38f, 0.27f), 0.05f), false, null, "TreeBed", false);
                B.Cyl(stat, c + Vector3.up * 0.9f, 0.18f, 1.8f, mTrunk, true, null, "OliveTrunk");
                B.Sphere(stat, c + new Vector3(0, 2.6f, 0), new Vector3(3.4f, 2.4f, 3.2f), olive, false, "OliveCrown");
                B.Sphere(stat, c + new Vector3(0.8f, 3.1f, 0.4f), new Vector3(2.2f, 1.8f, 2.2f), olive, false, "OliveCrown");
            }
            if (!main) return;   // ikinci kapi: yollar ve cesme zaten var
            // path leading into the park
            var sand = B.Lit(new Color(0.78f, 0.74f, 0.66f), 0.1f);
            float fz = AV3 + 62f;   // fountain in the middle of the park, the path leads straight to it
            B.Box(stat, new Vector3(gx, 0.03f, (AV3 + 13.5f + fz - 15f) / 2), new Vector3(4f, 0.06f, fz - 15f - AV3 - 13.5f), sand, false, null, "GatePath");
            BuildFountain(new Vector3(gx, 0, fz), sand);
            // ...and carries on straight through the park beyond the fountain
            B.Box(stat, new Vector3(gx, 0.03f, (fz + 15f + AV3 + 180f) / 2), new Vector3(4f, 0.06f, AV3 + 180f - fz - 15f), sand, false, null, "ParkPathNorth");
            // and left / right from the fountain square straight across the park
            B.Box(stat, new Vector3((gx - 15f + gx - 300f) / 2, 0.03f, fz), new Vector3(285f, 0.06f, 4f), sand, false, null, "ParkPathWest");
            float pe = CrossPt(FZ, CrossWestW(FZ)).x - 13.5f;   // Fikret Yuzatli tarafindaki kapinin meydanina kadar
            B.Box(stat, new Vector3((gx + 15f + pe) / 2, 0.03f, fz), new Vector3(pe - gx - 15f, 0.06f, 4f), sand, false, null, "ParkPathEast");
        }

        // ---- round "O" pool with a fountain at the centre of the park
        void BuildFountain(Vector3 c, Material sand)
        {
            var stone = B.Lit(new Color(0.88f, 0.86f, 0.82f), 0.3f);
            var water = B.Glass(new Color(0.25f, 0.55f, 0.75f), 0.72f, 0.97f);
            var floor = B.DoubleSided(B.Lit(new Color(0.12f, 0.32f, 0.42f), 0.6f));
            var jet = B.Glass(new Color(0.85f, 0.95f, 1f), 0.45f, 0.98f);
            List<Vector2> Circle(float r, int n = 64)
            {
                var l = new List<Vector2>();
                for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2f; l.Add(new Vector2(c.x, c.z) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
                return l;
            }
            // sandy round plaza around the pool
            B.Cyl(stat, c + Vector3.up * 0.03f, 15f, 0.06f, sand, false, null, "FountainPlaza", false);
            // ring-shaped ("O") water channel between an outer and an inner stone rim, central island with the fountain
            const float rOut = 10f, rIn = 5.5f;
            B.Strip(stat, "PoolFloor", Circle(rIn), Circle(rOut), 0.08f, floor, 0.2f);
            B.Strip(stat, "PoolWater", Circle(rIn), Circle(rOut), 0.42f, water, 0.2f);
            const int seg = 48;
            for (int i = 0; i < seg; i++)
            {
                float a = (i + 0.5f) / seg * 360f;
                var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad));
                var rot = Quaternion.LookRotation(d);
                B.Box(stat, c + d * (rOut + 0.3f) + Vector3.up * 0.3f, new Vector3((rOut + 0.3f) * 2 * Mathf.PI / seg + 0.05f, 0.6f, 0.6f), stone, true, rot, "PoolRimOuter");
                B.Box(stat, c + d * (rIn - 0.3f) + Vector3.up * 0.3f, new Vector3((rIn - 0.3f) * 2 * Mathf.PI / seg + 0.05f, 0.6f, 0.6f), stone, true, rot, "PoolRimInner");
                // small arching jets from the outer rim into the channel
                if (i % 4 == 0)
                    for (int k = 0; k < 6; k++)
                    {
                        float t = k / 5f;
                        var jp = c + d * Mathf.Lerp(rOut, rOut - 3f, t) + Vector3.up * (0.6f + Mathf.Sin(t * Mathf.PI) * 1.2f);
                        B.Sphere(stat, jp, Vector3.one * 0.18f, jet, false, "Jet", false);
                    }
            }
            // island + tiered fountain
            B.Cyl(stat, c + Vector3.up * 0.3f, rIn - 0.6f, 0.6f, stone, true, null, "Island");
            B.Cyl(stat, c + Vector3.up * 0.75f, 2.6f, 0.3f, stone, true, null, "Basin1");
            B.Cyl(stat, c + Vector3.up * 0.92f, 2.3f, 0.05f, water, false, null, "Basin1Water", false);
            B.Cyl(stat, c + Vector3.up * 1.6f, 0.35f, 1.6f, stone, true, null, "Column");
            B.Cyl(stat, c + Vector3.up * 2.45f, 1.3f, 0.22f, stone, false, null, "Basin2");
            B.Cyl(stat, c + Vector3.up * 2.58f, 1.1f, 0.04f, water, false, null, "Basin2Water", false);
            B.Cyl(stat, c + Vector3.up * 3.1f, 0.18f, 1.1f, stone, false, null, "Column2");
            // central water jet + falling curtain
            B.Cyl(stat, c + Vector3.up * 4.6f, 0.12f, 3f, jet, false, null, "CentralJet", false);
            B.Sphere(stat, c + Vector3.up * 6.1f, new Vector3(0.7f, 0.4f, 0.7f), jet, false, "JetTop", false);
            B.Cyl(stat, c + Vector3.up * 1.65f, 1.25f, 1.6f, jet, false, null, "WaterCurtain", false);
            // benches around the plaza
            var wood = B.Lit(new Color(0.55f, 0.36f, 0.2f), 0.3f);
            for (int i = 0; i < 8; i++)
            {
                if (i == 6) continue;   // keep the path side open (path comes from -z)
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var bp = c + d * 13.2f;
                var rot = Quaternion.LookRotation(-d);
                B.Box(stat, bp + Vector3.up * 0.45f, new Vector3(2f, 0.08f, 0.5f), wood, true, rot, "Bench");
                BenchSpot(stat, bp, rot, 0.49f);
                B.Box(stat, bp + Vector3.up * 0.8f + d * 0.25f, new Vector3(2f, 0.5f, 0.06f), wood, false, rot, "BenchBack");
                B.Box(stat, bp + Vector3.up * 0.22f, new Vector3(1.8f, 0.44f, 0.4f), mDark, false, rot, "BenchLeg");
            }
            PLight(c + Vector3.up * 3f, 14f, 1.2f, new Color(0.7f, 0.85f, 1f));
        }

        readonly List<Vector3> parkClear = new List<Vector3>();   // (x, z, radius) kept free of trees

        /// <summary>Gazebos staggered along the park paths (one on the right, the next diagonally across on the left)
        /// and benches out on the lawns with people sitting on them.</summary>
        void BuildParkFurniture(float gx, float fz)
        {
            // gazebos along the west, east and north paths, alternating sides every 40 m
            for (int i = 0; i < 6; i++)
            {
                float d = 32f + i * 40f, side = i % 2 == 0 ? 1f : -1f;
                Gazebo(new Vector3(gx - d, 0, fz + side * 8.5f), side < 0 ? 0f : 180f);   // west path (walking -x: +z is on the right)
                if (i < 3) Gazebo(new Vector3(gx - side * 8.5f, 0, fz + d), side < 0 ? -90f : 90f);   // north path
            }
            // dogu yolu (cesmeden Fikret Yuzatli kapisina): cesmeye yakin sagda, sonra sirayla sol / sag / sol (en ustteki kapiya yakin, solda)
            float[] ed = { 28f, 54f, 80f, 106f };
            for (int i = 0; i < ed.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var gp = new Vector3(gx + ed[i], 0, fz - side * 8.5f);
                // en sondaki (Fikret Yuzatli kapisinin hemen yaninda kaldirima tasan) cardak kaldirildi; yeri yine agacsiz kalir
                if (i == ed.Length - 1) { parkClear.Add(new Vector3(gp.x, gp.z, 7f)); continue; }
                Gazebo(gp, side < 0 ? 180f : 0f);
            }
            // benches in the middle of the lawns with men and women sitting on them
            var wood = B.Lit(new Color(0.62f, 0.4f, 0.22f), 0.3f);
            var iron = B.Lit(new Color(0.12f, 0.13f, 0.14f), 0.4f, 0.5f);
            int placed = 0;
            for (int tries = 0; tries < 400 && placed < 22; tries++)
            {
                float x = Rnd(gx - 260f, gx + 260f), z = AV3 + Rnd(20f, 104f);
                if (Mathf.Abs(z - fz) < 9f || Mathf.Abs(x - gx) < 9f) continue;                 // keep off the paths
                if (x > XA - 6f) continue;                                                      // and the cross street / houses
                if (new Vector2(x - gx, z - fz).magnitude < 24f) continue;                       // and the fountain plaza
                if (parkClear.Exists(c => (new Vector2(c.x, c.y) - new Vector2(x, z)).magnitude < c.z + 6f)) continue;
                parkClear.Add(new Vector3(x, z, 5f));
                placed++;
                float yaw = Rnd(0f, 360f);
                var bench = ParkBenchModel(stat, new Vector3(x, 0, z));
                bench.rotation = Quaternion.Euler(0, yaw, 0);
                LootSpots.Add(bench.position + bench.rotation * new Vector3(0, 0.1f, 0.9f), "park");
                // a little worn patch of earth in front of the bench
                B.Cyl(bench, new Vector3(0, 0.01f, 0.6f), 1.3f, 0.02f, B.Lit(new Color(0.55f, 0.45f, 0.33f), 0.05f), false, null, "BenchPatch", false);
                int n = 1 + rng.Next(2);
                for (int k = 0; k < n; k++)
                {
                    bool female = rng.NextDouble() < 0.5;
                    var rig = CharacterBuilder.Build(bench, CharacterBuilder.RandomStyle(rng, female));
                    rig.root.localPosition = new Vector3(n == 1 ? Rnd(-0.4f, 0.4f) : (k == 0 ? -0.45f : 0.45f), 0, 0);
                    CharacterBuilder.Sit(rig, 0.48f, rng);
                    Outbreak.RegisterCivilian(rig.root.gameObject);   // sadece Gezinti modunda gorunur (her modda uretilir: rastgele sira bozulmasin)
                }
                // a shade tree behind most benches
                if (rng.NextDouble() < 0.7) Tree(bench.position + bench.rotation * new Vector3(Rnd(-1f, 1f), 0, -3.2f), Rnd(1f, 1.4f));
            }
        }

        /// <summary>
        /// Park banki (ahsap oturak + sirtlik, demir ayak ve kolcak). Onu +z, sirti -z. Rastgele sayi kullanmaz.
        /// </summary>
        Transform ParkBenchModel(Transform parent, Vector3 localPos)
        {
            var wood = B.Lit(new Color(0.62f, 0.4f, 0.22f), 0.3f);
            var iron = B.Lit(new Color(0.12f, 0.13f, 0.14f), 0.4f, 0.5f);
            var bench = new GameObject("ParkBench").transform;
            bench.SetParent(parent, false); bench.localPosition = localPos;
            B.Box(bench, new Vector3(0, 0.45f, 0), new Vector3(1.9f, 0.06f, 0.48f), wood, true, null, "BenchSeat");
            B.Box(bench, new Vector3(0, 0.8f, -0.24f), new Vector3(1.9f, 0.4f, 0.05f), wood, false, Quaternion.Euler(-10f, 0, 0), "BenchBack");
            foreach (float sx in new[] { -0.85f, 0.85f })
            {
                B.Box(bench, new Vector3(sx, 0.22f, 0), new Vector3(0.06f, 0.44f, 0.46f), iron, false, null, "BenchLeg");
                B.Box(bench, new Vector3(sx, 0.62f, 0.02f), new Vector3(0.06f, 0.05f, 0.44f), iron, false, null, "BenchArm");
            }
            Benches.Add(bench, 0.48f);
            return bench;
        }

        /// <summary>Kutu bankin oturma yeri (onu +z): bos bir isaret nesnesi, banka E ile oturulur (PlayerController.Sit.cs).</summary>
        static void BenchSpot(Transform parent, Vector3 p, Quaternion rot, float top)
        {
            if (!Application.isPlaying) return;
            var t = new GameObject("BenchSpot").transform;
            t.SetParent(parent, false); t.localPosition = p; t.localRotation = rot;
            Benches.Add(t, top);
        }

        /// <summary>
        /// Kare ahsap cardak (fotograftaki gibi): acik renk direkler, X caprazli korkuluklar, yesil piramit cati.
        /// Ortada masa yok; on yuz (yaw yonu, +z) ortadan acik, diger uc kenarin icinde boydan boya bank var.
        /// </summary>
        void Gazebo(Vector3 c, float yaw)
        {
            parkClear.Add(new Vector3(c.x, c.z, 7f));
            var wood = B.Lit(new Color(0.82f, 0.68f, 0.47f), 0.3f);
            var woodDark = B.Lit(new Color(0.68f, 0.53f, 0.33f), 0.3f);
            var roofM = B.Lit(new Color(0.2f, 0.42f, 0.3f), 0.25f);
            var stone = B.Lit(new Color(0.72f, 0.7f, 0.66f), 0.15f);
            var floorM = B.Lit(new Color(0.6f, 0.58f, 0.55f), 0.15f);
            var g = new GameObject("Gazebo").transform;
            g.SetParent(stat, false); g.position = c; g.rotation = Quaternion.Euler(0, yaw, 0);
            const float S = 2.6f, PH = 2.5f, Y0 = 0.32f;
            B.Box(g, new Vector3(0, 0.15f, 0), new Vector3(2 * S + 0.8f, 0.3f, 2 * S + 0.8f), stone, true, null, "GazeboBase");
            B.Box(g, new Vector3(0, 0.31f, 0), new Vector3(2 * S + 0.2f, 0.03f, 2 * S + 0.2f), floorM, false, null, "GazeboFloor", false);
            // short path from the gazebo step to the park path
            B.Box(g, new Vector3(0, 0.03f, 5.5f), new Vector3(1.8f, 0.06f, 4.6f), B.Lit(new Color(0.78f, 0.74f, 0.66f), 0.1f), false, null, "GazeboPath", false);

            var corners = new[] { new Vector3(-S, 0, S), new Vector3(S, 0, S), new Vector3(S, 0, -S), new Vector3(-S, 0, -S) };
            for (int k = 0; k < 4; k++)   // k = 0: on yuz (+z, giris)
            {
                Vector3 a = corners[k], b = corners[(k + 1) % 4], mid = (a + b) / 2;
                var rot = Quaternion.LookRotation(b - a);
                float len = (b - a).magnitude;
                B.Box(g, a + Vector3.up * (Y0 + PH / 2), new Vector3(0.16f, PH, 0.16f), wood, true, null, "GazeboPost");
                B.Box(g, mid + Vector3.up * (Y0 + PH - 0.08f), new Vector3(0.14f, 0.16f, len + 0.3f), woodDark, false, rot, "GazeboBeam");
                var stops = k == 0 ? new[] { 0f, 0.36f, 0.64f, 1f } : new[] { 0f, 0.5f, 1f };
                for (int j = 1; j < stops.Length - 1; j++)
                    B.Box(g, Vector3.Lerp(a, b, stops[j]) + Vector3.up * (Y0 + PH / 2), new Vector3(0.14f, PH, 0.14f), wood, true, null, "GazeboPost");
                for (int j = 0; j + 1 < stops.Length; j++)
                {
                    if (k == 0 && j == 1) continue;   // giris
                    GazeboPanel(g, Vector3.Lerp(a, b, stops[j]), Vector3.Lerp(a, b, stops[j + 1]), Y0, wood, woodDark);
                }
                if (k == 0) continue;
                // parktaki banklarin aynisi: her kenarda iki tane, sirti korkuluga, yuzu cardagin ortasina
                var inward = -mid.normalized;
                foreach (float t in new[] { 0.29f, 0.71f })
                {
                    var bench = ParkBenchModel(g, Vector3.Lerp(a, b, t) + inward * 0.42f + Vector3.up * Y0);
                    bench.localRotation = Quaternion.LookRotation(inward);
                }
            }

            // yesil piramit cati (dis ve ic yuzu ayri: altindan bakinca da gorunsun) + saçak tahtasi + tepe
            float ry = Y0 + PH, rs = S + 0.5f, rh = 1.5f;
            var apex = new Vector3(0, ry + rh, 0);
            var rc = new[] { new Vector3(-rs, ry, rs), new Vector3(rs, ry, rs), new Vector3(rs, ry, -rs), new Vector3(-rs, ry, -rs) };
            var verts = new List<Vector3>(); var tris = new List<int>();
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 4; k++)
                {
                    int i0 = verts.Count;
                    verts.Add(rc[k]); verts.Add(rc[(k + 1) % 4]); verts.Add(apex);
                    if (pass == 0) tris.AddRange(new[] { i0, i0 + 1, i0 + 2 }); else tris.AddRange(new[] { i0, i0 + 2, i0 + 1 });
                }
            var rm = new Mesh { name = "GazeboRoof" };
            rm.SetVertices(verts); rm.SetTriangles(tris, 0); rm.RecalculateNormals(); rm.RecalculateBounds();
            var roofGo = new GameObject("GazeboRoof");
            roofGo.transform.SetParent(g, false);
            roofGo.AddComponent<MeshFilter>().sharedMesh = rm;
            roofGo.AddComponent<MeshRenderer>().sharedMaterial = roofM;
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = rc[k], b = rc[(k + 1) % 4];
                B.Box(g, (a + b) / 2 - Vector3.up * 0.08f, new Vector3(0.06f, 0.18f, (b - a).magnitude), woodDark, false, Quaternion.LookRotation(b - a), "GazeboFascia", false);
            }
            B.Box(g, apex + Vector3.up * 0.12f, new Vector3(0.18f, 0.3f, 0.18f), woodDark, false, null, "Finial", false);
        }

        /// <summary>Cardak korkulugu: ust ve alt kusak arasinda X caprazi (iki direk arasi).</summary>
        void GazeboPanel(Transform g, Vector3 p, Vector3 q, float y0, Material wood, Material woodDark)
        {
            var rot = Quaternion.LookRotation(q - p);
            float len = (q - p).magnitude;
            var mid = (p + q) / 2;
            B.Box(g, mid + Vector3.up * (y0 + 0.95f), new Vector3(0.09f, 0.09f, len), wood, true, rot, "GazeboRail");
            B.Box(g, mid + Vector3.up * (y0 + 0.3f), new Vector3(0.07f, 0.07f, len), wood, false, rot, "GazeboRail", false);
            const float H = 0.6f;
            foreach (float sg in new[] { 1f, -1f })
            {
                var d = (q - p) + Vector3.up * (sg * H);
                B.Box(g, mid + Vector3.up * (y0 + 0.625f), new Vector3(0.05f, 0.05f, d.magnitude), woodDark, false, Quaternion.LookRotation(d), "GazeboBrace", false);
            }
        }

        // ---- bus stop on the park side of the avenue (dark steel shelter, glass, wooden bench, stop name)
        void BusStop(float x, string name = "ÇIRPICI PARK")
        {
            float z = AV3 + 1.2f;
            var steel = B.Lit(new Color(0.28f, 0.31f, 0.33f), 0.5f, 0.6f);
            var glass = B.Glass(new Color(0.85f, 0.92f, 0.95f), 0.22f);
            var wood = B.Lit(new Color(0.72f, 0.45f, 0.25f), 0.3f);
            // raised boarding platform + bus bay marking
            B.Box(stat, new Vector3(x, 0.2f, AV3 + 0.6f), new Vector3(16f, 0.1f, 1.2f), B.Lit(new Color(0.8f, 0.8f, 0.78f), 0.2f), true, null, "BusKerb");
            B.Box(stat, new Vector3(x, 0.045f, AV3 - 1.6f), new Vector3(18f, 0.01f, 3f), B.Lit(new Color(0.85f, 0.7f, 0.1f), 0.2f), false, null, "BusBay", false);
            B.Box(stat, new Vector3(x, 0.05f, AV3 - 1.6f), new Vector3(17.4f, 0.012f, 2.6f), mAsphalt, false, null, "BusBayIn", false);
            // posts
            foreach (float dx in new[] { -3.8f, 0f, 3.8f })
            {
                B.Box(stat, new Vector3(x + dx, 1.45f, z + 1.4f), new Vector3(0.12f, 2.6f, 0.12f), steel, true, null, "ShelterPost");
                B.Box(stat, new Vector3(x + dx, 1.45f, z - 0.2f), new Vector3(0.1f, 2.6f, 0.1f), steel, false, null, "ShelterPost");
            }
            // sloped roof with the stop name on the fascia
            B.Box(stat, new Vector3(x, 2.85f, z + 0.5f), new Vector3(8.4f, 0.12f, 2.6f), steel, false, Quaternion.Euler(-4f, 0, 0), "ShelterRoof");
            B.Box(stat, new Vector3(x, 2.72f, z - 0.75f), new Vector3(8.4f, 0.35f, 0.08f), steel, false, null, "ShelterFascia");
            B.Sign(stat, name, new Vector3(x, 2.72f, z - 0.8f), Vector3.back, 4f, 0.28f, new Color(0, 0, 0, 0), Color.white, true, 30);
            // back + side glass with frames
            B.Box(stat, new Vector3(x, 1.4f, z + 1.4f), new Vector3(7.6f, 2.3f, 0.04f), glass, true, null, "ShelterGlass", false);
            B.Box(stat, new Vector3(x + 3.8f, 1.4f, z + 0.6f), new Vector3(0.04f, 2.3f, 1.6f), glass, true, null, "ShelterGlass", false);
            B.Box(stat, new Vector3(x - 3.8f, 1.4f, z + 0.6f), new Vector3(0.04f, 2.3f, 1.6f), glass, true, null, "ShelterGlass", false);
            B.Box(stat, new Vector3(x, 0.3f, z + 1.4f), new Vector3(7.6f, 0.08f, 0.08f), steel, false, null, "Frame");
            B.Box(stat, new Vector3(x, 2.5f, z + 1.4f), new Vector3(7.6f, 0.08f, 0.08f), steel, false, null, "Frame");
            // municipal logos printed on the glass
            foreach (float dx in new[] { -1.2f, 0.4f })
                B.Cyl(stat, new Vector3(x + dx, 1.8f, z + 1.37f), 0.3f, 0.02f, mWhite, false, Quaternion.Euler(90, 0, 0), "GlassLogo", false);
            // bench: concrete base + wooden seat
            B.Box(stat, new Vector3(x - 0.5f, 0.35f, z + 0.8f), new Vector3(3.4f, 0.5f, 0.7f), B.Lit(new Color(0.75f, 0.74f, 0.7f), 0.2f), true, null, "BenchBase");
            B.Box(stat, new Vector3(x - 0.5f, 0.64f, z + 0.8f), new Vector3(3.5f, 0.08f, 0.75f), wood, false, null, "BenchSeat");
            // route map panel + digital arrival screen
            B.Box(stat, new Vector3(x + 3.2f, 1.3f, z + 1.32f), new Vector3(1.1f, 1.7f, 0.06f), B.Lit(new Color(0.15f, 0.3f, 0.6f), 0.4f), false, null, "RouteMap");
            B.Box(stat, new Vector3(x - 2.6f, 2.35f, z - 0.05f), new Vector3(1.3f, 0.3f, 0.08f), mDark, false, null, "ArrivalScreen");
            B.Sign(stat, "93T ▸ 3 dk", new Vector3(x - 2.6f, 2.35f, z - 0.1f), Vector3.back, 1.2f, 0.24f, new Color(0, 0, 0, 0), new Color(1f, 0.6f, 0.1f), true, 20);
            // bus stop pole sign
            B.Cyl(stat, new Vector3(x - 6.5f, 1.6f, AV3 + 0.6f), 0.05f, 3.2f, steel, true, null, "StopPole");
            B.Box(stat, new Vector3(x - 6.5f, 3.1f, AV3 + 0.6f), new Vector3(0.05f, 0.6f, 0.6f), B.Lit(new Color(0.1f, 0.35f, 0.75f), 0.4f), false, null, "StopSign");
            B.Sign(stat, "D", new Vector3(x - 6.47f, 3.1f, AV3 + 0.6f), Vector3.left, 0.5f, 0.5f, new Color(0, 0, 0, 0), Color.white, true, 40);
            B.Sign(stat, "D", new Vector3(x - 6.53f, 3.1f, AV3 + 0.6f), Vector3.right, 0.5f, 0.5f, new Color(0, 0, 0, 0), Color.white, true, 40);
        }

        /// <summary>A yellow İETT city bus on route 93T (front at local -x).</summary>
        Transform CityBus(Vector3 pos)
        {
            var bus = new GameObject("CityBus").transform;
            bus.SetParent(dyn, false); bus.position = pos;
            BusShell(bus);
            // hat tabelalari (gercek modelde on/arka cam ustundeki koyu tabela bandina oturur: BusModel)
            bool real = BusModel.Available;
            var led = new Color(1f, 0.6f, 0.1f);
            if (!real) B.Box(bus, new Vector3(-6.02f, 3.0f, 0), new Vector3(0.04f, 0.34f, 1.7f), mDark, false, null, "BusRouteLed", false);
            B.Sign(bus, "93T  TAKSİM", real ? new Vector3(-5.78f, 2.71f, 0) : new Vector3(-6.05f, 3.0f, 0), Vector3.left, 1.9f, 0.32f, new Color(0, 0, 0, 0), led, true, 30);
            // route number on the side + rear
            float sy = real ? 2.72f : 2.95f, sz = real ? 1.27f : 1.26f;
            B.Box(bus, new Vector3(-4.6f, sy, sz), new Vector3(1.6f, 0.3f, 0.02f), mDark, false, null, "SideLed", false);
            B.Box(bus, new Vector3(-4.6f, sy, -sz), new Vector3(1.6f, 0.3f, 0.02f), mDark, false, null, "SideLed", false);
            B.Sign(bus, "93T TAKSİM", new Vector3(-4.6f, sy, sz + 0.02f), Vector3.forward, 1.5f, 0.26f, new Color(0, 0, 0, 0), led, true, 30);
            B.Sign(bus, "93T TAKSİM", new Vector3(-4.6f, sy, -sz - 0.02f), Vector3.back, 1.5f, 0.26f, new Color(0, 0, 0, 0), led, true, 30);
            if (!real) B.Box(bus, new Vector3(6.02f, 2.9f, 0), new Vector3(0.04f, 0.34f, 1.0f), mDark, false, null, "RearLed", false);
            B.Sign(bus, "93T", real ? new Vector3(5.93f, 2.71f, 0) : new Vector3(6.05f, 2.9f, 0), Vector3.right, 0.9f, 0.3f, new Color(0, 0, 0, 0), led, true, 30);
            foreach (float wx in new[] { -3.8f, 3.6f })
                foreach (float wz in new[] { -1.15f, 1.15f })
                    B.Cyl(bus, new Vector3(wx, 0.5f, wz), 0.5f, 0.3f, mTire, false, Quaternion.Euler(90, 0, 0), "BusWheel");
            BusModel.Attach(bus);
            // the bus moves: give it a kinematic body so the player bumps into it (tum duvarlar tek govde)
            bus.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            return bus;
        }

        /// <summary>
        /// Otobusun ici bos govdesi (onu yerel -x, kapilar +z tarafinda): alcak taban, yanlarda alt panel / cam / ust bant,
        /// on kapi (x=-4.4) ve arka kapi (x=1.6) iki kanatli surgulu (RouteBus durakta acar), on cam, tavan.
        /// Icerde: sofor yeri ve gosterge paneli, mavi koltuklar (solda ikili, sagda tekli; ortada yurume koridoru),
        /// sari tutunma direkleri ve tavan tutamaklari, tavan lambalari.
        /// </summary>
        void BusShell(Transform bus)
        {
            var yellow = B.Lit(new Color(0.95f, 0.75f, 0.1f), 0.5f);
            var glass = B.Glass(new Color(0.55f, 0.65f, 0.7f), 0.35f);
            var frame = B.Lit(new Color(0.12f, 0.12f, 0.13f), 0.4f);
            var inner = B.Lit(new Color(0.86f, 0.86f, 0.84f), 0.3f);
            var floor = B.Lit(new Color(0.32f, 0.34f, 0.36f), 0.2f);
            const float W = 1.21f, FD0 = -5.0f, FD1 = -3.8f, RD0 = 1.0f, RD1 = 2.2f;

            B.Box(bus, new Vector3(0, 0.27f, 0), new Vector3(11.8f, 0.1f, 2.4f), floor, true, null, "BusFloor");   // taban ust yuzu 0.32
            B.Box(bus, new Vector3(0, 0.17f, 0), new Vector3(12f, 0.14f, 2.5f), frame, false, null, "BusChassis");
            // yan duvarlar: alt panel (0.3-1.15), cam (1.15-2.5), ust bant (2.5-3.2). Kapi tarafinda kapilar acik birakilir.
            void Side(float z, float x0, float x1, bool upper)
            {
                float cx = (x0 + x1) / 2, w = x1 - x0;
                B.Box(bus, new Vector3(cx, 0.72f, z), new Vector3(w, 0.85f, 0.08f), yellow, true, null, "BusSide");
                B.Box(bus, new Vector3(cx, 1.82f, z), new Vector3(w, 1.35f, 0.05f), glass, true, null, "BusWindow", false);
                if (upper) B.Box(bus, new Vector3(cx, 2.85f, z), new Vector3(w, 0.7f, 0.08f), yellow, true, null, "BusSide");
            }
            Side(-W, -6f, 6f, true);
            foreach (var seg in new[] { new Vector2(-6f, FD0), new Vector2(FD1, RD0), new Vector2(RD1, 6f) }) Side(W, seg.x, seg.y, false);
            B.Box(bus, new Vector3(0, 2.85f, W), new Vector3(12f, 0.7f, 0.08f), yellow, true, null, "BusSide");   // kapilarin ustu dahil
            // pencere dikmeleri
            for (float x = -4.6f; x < 6f; x += 1.55f)
                foreach (float z in new[] { -W - 0.03f, W + 0.03f })
                    if (z < 0f || (x < FD0 - 0.1f || x > FD1 + 0.1f) && (x < RD0 - 0.1f || x > RD1 + 0.1f))
                        B.Box(bus, new Vector3(x, 1.82f, z), new Vector3(0.1f, 1.35f, 0.03f), frame, false, null, "WindowPillar", false);
            // on: alt panel + buyuk on cam + ust bant; arka: duz duvar ve kucuk cam
            B.Box(bus, new Vector3(-5.96f, 0.72f, 0), new Vector3(0.08f, 0.85f, 2.5f), yellow, true, null, "BusFront");
            B.Box(bus, new Vector3(-5.98f, 1.95f, 0), new Vector3(0.05f, 1.6f, 2.3f), glass, true, null, "BusWindscreen", false);
            B.Box(bus, new Vector3(-5.96f, 2.95f, 0), new Vector3(0.08f, 0.5f, 2.5f), yellow, true, null, "BusFront");
            B.Box(bus, new Vector3(5.96f, 1.75f, 0), new Vector3(0.08f, 2.9f, 2.5f), yellow, true, null, "BusRear");
            B.Box(bus, new Vector3(5.99f, 2.2f, 0), new Vector3(0.03f, 0.8f, 1.8f), glass, false, null, "BusRearWindow", false);
            B.Box(bus, new Vector3(0, 3.22f, 0), new Vector3(12f, 0.1f, 2.5f), yellow, true, null, "BusRoof");
            B.Box(bus, new Vector3(0, 3.15f, 0), new Vector3(11.8f, 0.03f, 2.35f), inner, false, null, "BusCeiling", false);
            // surgulu kapi kanatlari (RouteBus "DoorPanel" adli parcalari durakta iki yana kaydirir)
            foreach (float dc in new[] { -4.4f, 1.6f })
                foreach (float sx in new[] { -0.3f, 0.3f })
                    B.Box(bus, new Vector3(dc + sx, 1.42f, W + 0.07f), new Vector3(0.58f, 2.2f, 0.05f), glass, true, null, "DoorPanel", false);
            // kapi esiklerinde sari uyari seridi
            foreach (float dc in new[] { -4.4f, 1.6f })
                B.Box(bus, new Vector3(dc, 0.33f, W - 0.15f), new Vector3(1.2f, 0.01f, 0.25f), yellow, false, null, "DoorStep", false);

            // sofor yeri: koltuk, direksiyon, gosterge paneli, arkasinda bolme
            B.Box(bus, new Vector3(-5.7f, 1.0f, 0), new Vector3(0.45f, 0.35f, 2.3f), frame, true, null, "Dashboard");
            B.Box(bus, new Vector3(-5.45f, 1.18f, -0.7f), new Vector3(0.25f, 0.02f, 0.5f), B.Unlit(new Color(0.2f, 0.6f, 0.9f)), false, null, "DashScreen", false);
            B.Cyl(bus, new Vector3(-5.2f, 1.2f, -0.7f), 0.22f, 0.04f, frame, false, Quaternion.Euler(0, 0, 60f), "SteeringWheel");
            BusSeat(bus, -4.75f, -0.7f, 0.5f, frame);
            B.Box(bus, new Vector3(-4.4f, 0.95f, -0.75f), new Vector3(0.05f, 1.25f, 0.85f), glass, true, null, "DriverScreen", false);
            B.Box(bus, new Vector3(-3.6f, 1.15f, 0.8f), new Vector3(0.15f, 0.32f, 0.12f), B.Lit(new Color(0.95f, 0.8f, 0.15f), 0.4f), false, null, "CardReader");
            B.Box(bus, new Vector3(-3.6f, 0.65f, 0.8f), new Vector3(0.06f, 0.65f, 0.06f), frame, false, null, "CardReaderPost");

            // koltuklar: solda (-z) ikili, sagda (+z) tekli; koridor z -0.3..0.6
            var seat = B.Lit(new Color(0.12f, 0.28f, 0.62f), 0.2f);
            for (float x = -3.3f; x < 5.5f; x += 0.95f) BusSeat(bus, x, -0.72f, 0.88f, seat);
            foreach (float x in new[] { -2.95f, -2.0f, -1.05f, -0.1f, 3.0f, 3.95f, 4.9f }) BusSeat(bus, x, 0.86f, 0.46f, seat);
            // tutunma direkleri ve tavan tutamaklari
            var pole = B.Lit(new Color(0.95f, 0.8f, 0.1f), 0.6f, 0.3f);
            foreach (float x in new[] { -3.5f, -1.6f, 0.3f, 2.4f, 4.2f })
                B.Cyl(bus, new Vector3(x, 1.75f, -0.3f), 0.025f, 2.85f, pole, false, null, "GrabPole", false);
            foreach (float x in new[] { -3.0f, 0.6f, 2.6f })
                B.Cyl(bus, new Vector3(x, 1.75f, 0.62f), 0.025f, 2.85f, pole, false, null, "GrabPole", false);
            foreach (float z in new[] { -0.3f, 0.62f })
                B.Cyl(bus, new Vector3(0.6f, 2.25f, z), 0.02f, 10.5f, pole, false, Quaternion.Euler(0, 0, 90f), "GrabRail", false);
            // tavan lambalari + icerideki isik
            var lamp = B.Unlit(new Color(1f, 0.97f, 0.88f));
            foreach (float z in new[] { -0.75f, 0.75f })
                B.Box(bus, new Vector3(0.4f, 3.12f, z), new Vector3(10f, 0.03f, 0.14f), lamp, false, null, "CeilingLamp", false);
            var lg = new GameObject("BusLight").transform;
            lg.SetParent(bus, false); lg.localPosition = new Vector3(0.3f, 2.7f, 0);
            var li = lg.gameObject.AddComponent<Light>();
            li.type = LightType.Point; li.range = 7.5f; li.intensity = 1.2f; li.color = new Color(1f, 0.96f, 0.88f); li.shadows = LightShadows.None;
        }

        /// <summary>Otobus koltugu (yuzu -x'e): ayak, oturak, sirtlik. Carpismasiz (koridor dar, oyuncu takilmasin).</summary>
        void BusSeat(Transform bus, float x, float z, float w, Material m)
        {
            B.Box(bus, new Vector3(x, 0.48f, z), new Vector3(0.3f, 0.32f, w * 0.8f), mDark, false, null, "SeatBase", false);
            B.Box(bus, new Vector3(x, 0.68f, z), new Vector3(0.46f, 0.1f, w), m, false, null, "SeatPan");
            B.Box(bus, new Vector3(x + 0.24f, 1.03f, z), new Vector3(0.08f, 0.7f, w), m, false, null, "SeatBack");
        }

        void Apartment(Vector3 p, float w, float d, int floors)
        {
            float h = floors * 3.1f + p.y; p.y = 0;
            var col = Color.Lerp(new Color(0.93f, 0.88f, 0.78f), new Color(0.96f, 0.95f, 0.92f), Rnd());
            var m = B.Lit(col, 0.3f, 0, Tex.Apartment(), new Vector2(Mathf.Round(w / 3.5f), floors));
            B.Box(stat, p + Vector3.up * (h / 2), new Vector3(w, h, d), m, true, null, "Apartment");
            B.Box(stat, p + Vector3.up * (h + 0.6f), new Vector3(w + 0.6f, 1.2f, d + 0.6f), B.Lit(new Color(0.72f, 0.3f, 0.22f), 0.3f), false, null, "AptRoof");
            for (int f = 1; f < floors; f++)   // balcony slabs
                B.Box(stat, p + new Vector3(0, h - f * 3.1f, 0), new Vector3(w + 1.2f, 0.18f, d + 1.2f), mWhite, false, null, "Balcony", false);
        }

        // =================================================================== nature + lamps

        Transform treeRoot;

        void Tree(Vector3 p, float size)
        {
            float tint = Rnd();   // rastgele sira degismesin diye her durumda cekilir
            p = OffFikretTurn(OffColak(p));
            if (InAnnexClear(p)) return;   // ek bina / kopru merdiveni alani
            // parktaki cesmenin (havuz + kumlu meydan) icine agac dikilmesin (rastgele agaclar burayi bilmiyordu)
            if (new Vector2(p.x - (SX1 + SX2) / 2, p.z - (AV3 + 62f)).magnitude < 17f) return;
            var trunk = B.Cyl(stat, p + Vector3.up * 1.6f * size, 0.18f * size, 3.2f * size, mTrunk, true, null, "Trunk");
            var leaf = B.Lit(Color.Lerp(new Color(0.2f, 0.4f, 0.14f), new Color(0.35f, 0.52f, 0.2f), tint), 0.05f);
            var l1 = B.Sphere(stat, p + Vector3.up * 3.8f * size, new Vector3(3.2f, 2.8f, 3.2f) * size, leaf, false, "Leaves");
            var l2 = B.Sphere(stat, p + new Vector3(0.6f, 4.8f, 0.3f) * size, new Vector3(2.2f, 2f, 2.2f) * size, leaf, false, "Leaves");
            // yakindan gercek akcaagac modeli (TreeModel.cs); basit agac uzak gorunum ve carpisma olarak kalir
            if (!treeRoot) { treeRoot = new GameObject("TreeModels").transform; treeRoot.SetParent(transform, false); }
            var model = TreeModel.Attach(treeRoot, p, size, trunk, l1, l2);
            var parts = new GameObject[3 + model.Length];
            parts[0] = trunk; parts[1] = l1; parts[2] = l2;
            model.CopyTo(parts, 3);
            ResourceNodes.Register(NodeKind.Tree, p, 0.18f * size + 0.25f, 5f * size, parts);   // kesilebilir agac (Asama 14)
        }

        /// <summary>Hurda arabalar (Asama 14): sadece Hayatta kalma modunda gorunur, vurunca hurda metal verir.
        /// Ayri bir rastgele sayi ureteciyle yerlestirilir: dunyanin geri kalaninin sirasi degismesin.
        /// Sadece cimenin uzerine, bos yere konur (yol, bina, agac uzerine degil).</summary>
        void BuildWrecks()
        {
            Physics.SyncTransforms();   // az once kurulan carpisma kutulari sorgularda gorunsun
            var r = new System.Random(2024 + 77);
            float R01() => (float)r.NextDouble();
            var rust = new[] { new Color(0.36f, 0.2f, 0.12f), new Color(0.3f, 0.28f, 0.26f), new Color(0.42f, 0.33f, 0.2f), new Color(0.22f, 0.24f, 0.28f) };
            var holder = new GameObject("Wrecks").transform;
            holder.SetParent(stat, false);
            int placed = 0;
            for (int tries = 0; tries < 1500 && placed < 28; tries++)
            {
                float x = Mathf.Lerp(-230f, 230f, R01()), z = Mathf.Lerp(-210f, 240f, R01()), yaw = R01() * 360f;
                var op = OffColak(new Vector3(x, 0f, z)); x = op.x; z = op.z;
                if (!Physics.Raycast(new Vector3(x, 40f, z), Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.name != "Grass" || hit.point.y > 1f) continue;
                var rot = Quaternion.Euler(0, yaw, 0);
                var center = hit.point + Vector3.up * 1.0f;
                if (Physics.CheckBox(center, new Vector3(1.4f, 0.75f, 2.6f), rot, ~0, QueryTriggerInteraction.Ignore)) continue;   // bos yer degil

                var g = new GameObject("Wreck").transform;
                g.SetParent(holder, false);
                g.SetPositionAndRotation(hit.point, rot * Quaternion.Euler(R01() * 4f - 2f, 0, R01() * 6f - 3f));
                var body = B.Lit(rust[r.Next(rust.Length)], 0.85f, 0.3f);
                B.Box(g, new Vector3(0, 0.5f, 0), new Vector3(1.8f, 0.6f, 4.2f), body, true, null, "WreckBody");
                B.Box(g, new Vector3(0, 1.02f, -0.2f), new Vector3(1.6f, 0.45f, 2.1f), mDark, false, null, "WreckCabin");
                B.Box(g, new Vector3(0, 1.27f, -0.2f), new Vector3(1.5f, 0.05f, 1.9f), body, false, null, "WreckRoof");
                // tekerleri sokulmus: iki tekerlek kalmis, araba yere cokmus
                B.Cyl(g, new Vector3(0.85f, 0.3f, 1.35f), 0.3f, 0.2f, mDark, false, Quaternion.Euler(0, 0, 90), "WreckWheel");
                B.Cyl(g, new Vector3(-0.85f, 0.3f, -1.35f), 0.3f, 0.2f, mDark, false, Quaternion.Euler(0, 0, 90), "WreckWheel");
                Outbreak.RegisterSurvivalOnly(g.gameObject);
                ResourceNodes.Register(NodeKind.Wreck, hit.point, 2.2f, 1.5f, g.gameObject);
                placed++;
            }
        }

        void BuildTreesAndLamps()
        {
            // trees behind the building (front = embankment + avenue, +x end = stepped wall)
            float P = 4 * L + 2 * Mathf.PI * 37f;
            for (float s = 0; s < P; s += 11f)
            {
                B.StadiumAt(L, 37f, s, out var p, out _);
                if (p.y > 20f || p.x > L) continue;
                Tree(new Vector3(p.x, 0, p.y), Rnd(0.85f, 1.2f));
            }
            // random trees
            int placed = 0, tries = 0;
            while (placed < 90 && tries++ < 2000)
            {
                float x = Rnd(-230f, 230f), z = Rnd(-210f, 240f);
                if (B.StadiumDist(L, x, z) < 52f) continue;
                if (z > 25f && z < 110f) continue;
                if (x > L - 2f && z < 40f && x < SX2 + 82f) continue;
                if (x > -26f && x < 62f && z > -70f && z < -40f) continue;
                if (x > XA - 3f && z > AV3) continue;   // Fikret Yuzatli Cd. ve mahalle
                                Tree(new Vector3(x, 0, z), Rnd(0.8f, 1.4f));
                placed++;
            }
        }

        // =================================================================== surroundings

        void BuildSurroundings()
        {
            var winMat = B.Lit(Color.white, 0.5f, 0.1f, Tex.Windows(), new Vector2(10, 2));
            // (arkadaki beyaz blok kaldirildi: fotograftaki katli otopark ve kirmizi bloklar yuvarlak binanin batisinda, MallGenerator.E5.cs)

            // (AVM'nin arkasindaki uzak gri sehir bloklari kaldirildi)
        }

        // =================================================================== shoppers

        void Person(Rect area, float y)
        {
            var root = new GameObject("Shopper").transform;
            root.SetParent(dyn, false);
            root.position = new Vector3(Rnd(area.xMin, area.xMax), y, Rnd(area.yMin, area.yMax));
            root.localScale = Vector3.one * Rnd(0.9f, 1.07f);
            var shirt = B.Lit(Color.HSVToRGB(Rnd(), Rnd(0.2f, 0.8f), Rnd(0.3f, 0.95f)), 0.2f);
            var pants = B.Lit(Color.HSVToRGB(Rnd(0.55f, 0.7f), Rnd(0.1f, 0.6f), Rnd(0.12f, 0.5f)), 0.2f);
            var skin = B.Lit(Color.Lerp(new Color(0.96f, 0.8f, 0.68f), new Color(0.55f, 0.38f, 0.26f), Rnd() * Rnd()), 0.3f);
            var hair = B.Lit(Color.Lerp(new Color(0.08f, 0.06f, 0.05f), new Color(0.6f, 0.45f, 0.25f), Rnd() * Rnd()), 0.3f);

            Transform Limb(Vector3 pivot, Vector3 size, Material m)
            {
                var p = new GameObject("Limb").transform;
                p.SetParent(root, false);
                p.localPosition = pivot;
                B.Box(p, new Vector3(0, -size.y / 2, 0), size, m, false, null, "Part");
                return p;
            }
            var w = root.gameObject.AddComponent<NPCWalker>();
            w.legL = Limb(new Vector3(-0.11f, 0.9f, 0), new Vector3(0.17f, 0.9f, 0.2f), pants);
            w.legR = Limb(new Vector3(0.11f, 0.9f, 0), new Vector3(0.17f, 0.9f, 0.2f), pants);
            w.armL = Limb(new Vector3(-0.3f, 1.5f, 0), new Vector3(0.12f, 0.62f, 0.14f), shirt);
            w.armR = Limb(new Vector3(0.3f, 1.5f, 0), new Vector3(0.12f, 0.62f, 0.14f), shirt);
            B.Box(root, new Vector3(0, 1.22f, 0), new Vector3(0.46f, 0.64f, 0.26f), shirt, false, null, "Torso");
            B.Sphere(root, new Vector3(0, 1.72f, 0), Vector3.one * 0.27f, skin, false, "Head");
            B.Sphere(root, new Vector3(0, 1.79f, -0.02f), new Vector3(0.28f, 0.2f, 0.29f), hair, false, "Hair");
            if (Rnd() < 0.35f) B.Box(root, new Vector3(0.36f, 0.85f, 0), new Vector3(0.12f, 0.35f, 0.3f), B.Lit(Color.HSVToRGB(Rnd(), 0.6f, 0.9f), 0.3f), false, null, "Bag");
            w.area = area; w.y = y;
            Outbreak.RegisterCivilian(root.gameObject);   // sadece Gezinti modunda gorunur (her modda uretilir: rastgele sira bozulmasin)
        }

        void BuildPeople()
        {
            var lanes = new List<(Rect r, float y, int n)>
            {
                
                (Rect.MinMaxRect(-120f, SW0 + 0.4f, 60f, AV0 - 1.2f), 0.15f, 7),
                (Rect.MinMaxRect(Mathf.Min(EX, XB) - 1.5f, (AV1 + AV2) / 2 - 1f, Mathf.Max(EX, XB) + 1.5f, (AV1 + AV2) / 2 + 1f), 0.15f, 4),
                (Rect.MinMaxRect(-120f, AV3 + 1f, 60f, AV3 + 4f), 0.15f, 5),
                (Rect.MinMaxRect(-120f, AV3 + 7.8f, 60f, AV3 + 9.6f), 0.12f, 3),
                (Rect.MinMaxRect(EX - 6f, R + 1f, EX + 6f, SW0 + 3f), 0.15f, 4),
            };
            foreach (var l in lanes)
                for (int i = 0; i < l.n; i++) Person(l.r, l.y);
        }
    }
}

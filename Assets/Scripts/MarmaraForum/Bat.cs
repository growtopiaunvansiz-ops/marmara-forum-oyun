using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>Beyzbol sopasi modeli (ilkel sekillerden): koyu bantli sap + acik ahsap govde. Uzunluk ~0.85 m, +Y ekseni boyunca.</summary>
    public static class BatModel
    {
        static Material wood, grip, knob;

        public static Transform Build(Transform parent, string name = "Bat", bool shadows = true)
        {
            if (!wood) wood = B.Lit(new Color(0.78f, 0.6f, 0.38f), 0.45f);
            if (!grip) grip = B.Lit(new Color(0.08f, 0.08f, 0.09f), 0.2f);
            if (!knob) knob = B.Lit(new Color(0.55f, 0.38f, 0.22f), 0.45f);

            var bat = new GameObject(name).transform;
            bat.SetParent(parent, false);
            B.Cyl(bat, new Vector3(0, -0.02f, 0), 0.026f, 0.025f, knob, false, null, "Knob", shadows);
            B.Cyl(bat, new Vector3(0, 0.12f, 0), 0.016f, 0.26f, grip, false, null, "Grip", shadows);
            B.Cyl(bat, new Vector3(0, 0.36f, 0), 0.022f, 0.24f, wood, false, null, "Taper", shadows);
            B.Cyl(bat, new Vector3(0, 0.63f, 0), 0.033f, 0.32f, wood, false, null, "Barrel", shadows);
            B.Sphere(bat, new Vector3(0, 0.79f, 0), new Vector3(0.066f, 0.03f, 0.066f), wood, false, "Cap", shadows);
            return bat;
        }

        /// <summary>Yakin dovus aletinin modeli (sopa, balta, levye, civili sopa). Hepsi +Y ekseni boyunca, sap altta.</summary>
        public static Transform BuildMelee(ItemId id, Transform parent, string name = "Melee", bool shadows = true)
        {
            if (id == ItemId.Bat) return Build(parent, name, shadows);
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            var handle = B.Lit(new Color(0.5f, 0.34f, 0.2f), 0.35f);
            var steel = B.Lit(new Color(0.55f, 0.56f, 0.6f), 0.7f, 0.85f);
            switch (id)
            {
                case ItemId.Axe:   // ahsap sap + ustte celik kafa (agiz bir yanda)
                    B.Cyl(t, new Vector3(0, 0.36f, 0), 0.018f, 0.76f, handle, false, null, "Handle", shadows);
                    B.Box(t, new Vector3(0.05f, 0.68f, 0), new Vector3(0.16f, 0.1f, 0.03f), steel, false, null, "Head", shadows);
                    B.Box(t, new Vector3(0.14f, 0.68f, 0), new Vector3(0.03f, 0.16f, 0.02f), steel, false, null, "Edge", shadows);
                    B.Box(t, new Vector3(-0.04f, 0.68f, 0), new Vector3(0.04f, 0.08f, 0.04f), steel, false, null, "Poll", shadows);
                    break;
                case ItemId.Crowbar:   // kirmizi boyali demir, ustte kanca, altta yassi uc
                    var red = B.Lit(new Color(0.7f, 0.12f, 0.1f), 0.5f, 0.6f);
                    B.Cyl(t, new Vector3(0, 0.36f, 0), 0.014f, 0.72f, red, false, null, "Bar", shadows);
                    B.Cyl(t, new Vector3(0.04f, 0.75f, 0), 0.014f, 0.12f, red, false, Quaternion.Euler(0, 0, -55f), "Hook", shadows);
                    B.Cyl(t, new Vector3(0.1f, 0.77f, 0), 0.013f, 0.07f, red, false, Quaternion.Euler(0, 0, -110f), "HookTip", shadows);
                    B.Box(t, new Vector3(0, -0.01f, 0), new Vector3(0.035f, 0.05f, 0.012f), steel, false, null, "Flat", shadows);
                    break;
                case ItemId.Cleaver:   // kisa sap + genis dikdortgen bicak
                    var dark = B.Lit(new Color(0.12f, 0.1f, 0.09f), 0.3f);
                    B.Cyl(t, new Vector3(0, 0.12f, 0), 0.02f, 0.26f, dark, false, null, "Handle", shadows);
                    B.Box(t, new Vector3(0.045f, 0.4f, 0), new Vector3(0.13f, 0.32f, 0.012f), steel, false, null, "Blade", shadows);
                    B.Box(t, new Vector3(0.11f, 0.4f, 0), new Vector3(0.006f, 0.32f, 0.006f), B.Lit(new Color(0.5f, 0.06f, 0.05f), 0.4f), false, null, "Blood", shadows);
                    break;
                case ItemId.Sledgehammer:   // uzun sap + buyuk celik blok
                    B.Cyl(t, new Vector3(0, 0.42f, 0), 0.02f, 0.86f, handle, false, null, "Handle", shadows);
                    B.Box(t, new Vector3(0, 0.86f, 0), new Vector3(0.24f, 0.1f, 0.1f), B.Lit(new Color(0.3f, 0.31f, 0.34f), 0.5f, 0.8f), false, null, "Head", shadows);
                    B.Cyl(t, new Vector3(0, 0.62f, 0), 0.008f, 0.2f, steel, false, null, "Chain", shadows);   // sapa sarili zincir
                    break;
                case ItemId.SpikedBat:   // sopa + govdeden disari cikan civiler
                    Build(t, "Bat", shadows);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 137.5f, y = 0.5f + (i % 5) * 0.06f;
                        var q = Quaternion.Euler(0, a, 90f);
                        B.Cyl(t, new Vector3(0, y, 0) + Quaternion.Euler(0, a, 0) * Vector3.right * 0.045f, 0.004f, 0.05f, steel, false, q, "Spike", shadows);
                    }
                    break;
            }
            return t;
        }

        /// <summary>Yakin dovus aletini karakterin sag eline takar (kol sarkarken alet one-yukari bakar).</summary>
        public static Transform AttachToHand(Transform armR, ItemId id = ItemId.Bat)
        {
            var bat = BuildMelee(id, armR, "HeldBat");
            bat.localPosition = new Vector3(0.0f, -0.6f, 0.03f);
            bat.localRotation = Quaternion.Euler(70f, 0, 0);   // +Y (sopa ekseni) -> one, hafif yukari
            return bat;
        }
    }

    /// <summary>
    /// Birinci sahis gorunumde ekranin sag altinda gorunen eldeki esya (karakter modeli bu gorunumde gizli).
    /// Sopa: sol tiklamada savrulur. Silah: nisan alir, ateste geri teper, sarjor degisirken asagi iner.
    /// Diger esyalar (yiyecek, ilk yardim...) elde tutulur. Sadece bu bilgisayarin oyuncusu icin; aga bir sey gondermez.
    /// </summary>
    public class FirstPersonBat : MonoBehaviour
    {
        static FirstPersonBat instance;
        Transform pivot, model, armL, armR;   // armL/armR: bos elken gorunen kollar (gercek kol modeli yoksa)
        FpsArms arms;                         // gercek kol modeli (bos el)
        FpsArms holdArms;                     // elde esya varken esyayi tutan kollar
        Renderer[] holdRends = new Renderer[0];
        Renderer[] rends = new Renderer[0];
        ItemId shown = (ItemId)255;

        public static void Ensure()
        {
            if (instance) return;
            var pc = PlayerController.Instance;
            var cam = pc ? pc.GetComponentInChildren<Camera>() : null;
            if (!cam) return;
            instance = new GameObject("FirstPersonItem").AddComponent<FirstPersonBat>();
            instance.transform.SetParent(cam.transform, false);
        }

        void Start()
        {
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
        }

        void Rebuild(ItemId id)
        {
            shown = id;
            if (model) Destroy(model.gameObject);
            model = null;
            if (NetPlayer.IsMelee(id)) { model = BatModel.BuildMelee(id, pivot, "ViewBat", false); model.localPosition = new Vector3(0, -0.12f, 0); }
            else if (id == ItemId.Pistol || id == ItemId.Shotgun) model = ItemModels.Gun(id, pivot, false);
            else if (id != ItemId.None) { model = ItemModels.World(id, pivot); model.localScale = Vector3.one * 0.8f; }
            else { arms = null; model = FpsArms.Build(pivot, out arms); if (!model) model = BuildHands(pivot, out armL, out armR); }
            rends = model ? model.GetComponentsInChildren<Renderer>() : new Renderer[0];
            if (id != ItemId.None && !holdArms && FpsArms.Build(transform, out holdArms)) holdRends = holdArms.GetComponentsInChildren<Renderer>();
            foreach (var r in rends) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            var pc = PlayerController.Instance;
            var np = NetPlayer.Local;
            if (!pivot) return;
            bool show = pc && np && !pc.ThirdPerson && !pc.LookingBack && !PlayerController.InMenu && !np.IsDead && !np.Building && !pc.DrivenCar && !pc.RiddenHorse && !pc.DrivenTruck;
            var id = np ? np.HeldItem : ItemId.None;
            if (id != shown) Rebuild(id);
            foreach (var r in rends) if (r) r.enabled = show;
            bool holding = show && model && id != ItemId.None && holdArms;
            foreach (var r in holdRends) if (r) r.enabled = holding;
            if (!show || !model) return;

            float bob = Mathf.Sin(Time.time * 7f) * Mathf.Clamp01(np.Speed / 5f) * 0.012f;
            Vector3 pos, rot;
            if (NetPlayer.IsMelee(id)) BatPose(np, out pos, out rot);
            else if (id == ItemId.Pistol || id == ItemId.Shotgun)
            {
                bool sg = id == ItemId.Shotgun;
                pos = sg ? new Vector3(0.2f, -0.2f, 0.32f) : new Vector3(0.2f, -0.17f, 0.36f);
                rot = new Vector3(0, -2f, 0);
                float k = (Time.time - np.LastShot) / (sg ? 0.35f : 0.18f);           // geri tepme
                if (k < 1f) { float e = 1f - k; pos += new Vector3(0, 0.02f, -(sg ? 0.09f : 0.05f)) * e; rot += new Vector3(-(sg ? 14f : 9f) * e, 0, 0); }
                if (Time.time < np.ReloadUntil) { pos += new Vector3(0, -0.12f, -0.05f); rot += new Vector3(30f, 0, 20f); }   // sarjor degisiyor
            }
            else if (id == ItemId.None && arms)
            {
                // gercek kollar: kamera noktasina sabit, hareketler kemiklerde
                pos = Vector3.zero; rot = Vector3.zero; bob *= 0.5f;
                float t = (Time.time - np.LastSwing) / 0.35f;
                bool left = Mathf.FloorToInt(np.LastSwing * 10f) % 2 == 0;
                float punch = t < 1f ? (t < 0.3f ? Smooth(t / 0.3f) : 1f - Smooth((t - 0.3f) / 0.7f)) : 0f;
                arms.Pose(left ? 0f : punch, left ? punch : 0f, np.Speed, transform);
            }
            else if (id == ItemId.None)
            {
                // bos el: iki kol onde, yumruk atinca sag (sira ile sol) kol one firlar
                pos = new Vector3(0f, -0.2f, 0.42f); rot = Vector3.zero;
                float t = (Time.time - np.LastSwing) / 0.35f;
                bool left = Mathf.FloorToInt(np.LastSwing * 10f) % 2 == 0;
                float punch = t < 1f ? (t < 0.3f ? Smooth(t / 0.3f) : 1f - Smooth((t - 0.3f) / 0.7f)) : 0f;
                float idle = Mathf.Sin(Time.time * 1.6f) * 0.006f;
                if (armR) { armR.localPosition = new Vector3(0.17f, idle + (left ? 0 : punch * 0.06f), (left ? 0 : punch * 0.32f)); armR.localRotation = Quaternion.Euler(-8f - (left ? 0 : punch * 12f), -6f + (left ? 0 : -punch * 10f), 0); }
                if (armL) { armL.localPosition = new Vector3(-0.17f, -idle + (left ? punch * 0.06f : 0), (left ? punch * 0.32f : 0)); armL.localRotation = Quaternion.Euler(-8f - (left ? punch * 12f : 0), 6f + (left ? punch * 10f : 0), 0); }
            }
            else { pos = new Vector3(0.24f, -0.24f, 0.45f); rot = new Vector3(10f, -20f, 0); }
            pivot.localPosition = pos + new Vector3(bob * 0.5f, bob, 0);
            pivot.localRotation = Quaternion.Euler(rot);
            if (holding)
            {
                // eller esyanin sapinda: sopa/balta iki elle, tufek namlu altindan, tabanca iki elle kabzadan
                Vector3 gr; Vector3? gl = null;
                if (NetPlayer.IsMelee(id)) { gr = model.TransformPoint(0, 0.17f, 0); gl = model.TransformPoint(0, 0.05f, 0); }
                else if (id == ItemId.Pistol) { gr = model.TransformPoint(0, -0.02f, 0); gl = model.TransformPoint(-0.03f, -0.04f, 0.01f); }
                else if (id == ItemId.Shotgun) { gr = model.TransformPoint(0, 0f, 0f); gl = model.TransformPoint(0, 0.0f, 0.32f); }
                else gr = model.position - transform.forward * 0.05f;
                holdArms.Hold(gr, gl, transform);
            }
        }

        static Material skinMat, sleeveMat;

        /// <summary>Birinci sahis bos el: kol (ceket kolu) + el + yumruk, iki tane.</summary>
        static Transform BuildHands(Transform parent, out Transform l, out Transform r)
        {
            if (!skinMat) skinMat = B.Lit(new Color(0.84f, 0.62f, 0.5f), 0.25f);
            if (!sleeveMat) sleeveMat = B.Lit(new Color(0.22f, 0.24f, 0.28f), 0.2f);
            var root = new GameObject("ViewHands").transform;
            root.SetParent(parent, false);
            Transform Arm(float side)
            {
                var a = new GameObject(side > 0 ? "ArmR" : "ArmL").transform;
                a.SetParent(root, false);
                B.Box(a, new Vector3(0, 0, -0.12f), new Vector3(0.085f, 0.085f, 0.3f), sleeveMat, false, null, "Sleeve", false);
                B.Box(a, new Vector3(0, 0, 0.045f), new Vector3(0.07f, 0.07f, 0.06f), skinMat, false, null, "Wrist", false);
                B.Box(a, new Vector3(0, 0.005f, 0.11f), new Vector3(0.09f, 0.085f, 0.09f), skinMat, false, null, "Fist", false);
                B.Box(a, new Vector3(-side * 0.045f, 0.012f, 0.1f), new Vector3(0.03f, 0.035f, 0.06f), skinMat, false, Quaternion.Euler(0, side * 25f, 0), "Thumb", false);
                return a;
            }
            l = Arm(-1f); r = Arm(1f);
            return root;
        }

        static void BatPose(NetPlayer np, out Vector3 pos, out Vector3 rot)
        {
            // dinlenme: sag altta, sopa omuza yaslanmis gibi yukari-geri
            Vector3 restPos = new Vector3(0.32f, -0.30f, 0.42f);
            Vector3 restRot = new Vector3(-25f, -10f, -20f);
            // vurus: once biraz geri (0-25%), sonra hizla one-asagi-sola (25-60%), sonra geri donus
            float t = (Time.time - np.LastSwing) / 0.5f;
            pos = restPos; rot = restRot;
            if (t < 1f)
            {
                Vector3 backPos = new Vector3(0.38f, -0.18f, 0.32f), backRot = new Vector3(-55f, -5f, -35f);
                Vector3 hitPos = new Vector3(-0.05f, -0.38f, 0.55f), hitRot = new Vector3(75f, -30f, 35f);
                if (t < 0.25f) { float k = t / 0.25f; pos = Vector3.Lerp(restPos, backPos, k); rot = Vector3.Lerp(restRot, backRot, k); }
                else if (t < 0.6f) { float k = Smooth((t - 0.25f) / 0.35f); pos = Vector3.Lerp(backPos, hitPos, k); rot = Vector3.Lerp(backRot, hitRot, k); }
                else { float k = Smooth((t - 0.6f) / 0.4f); pos = Vector3.Lerp(hitPos, restPos, k); rot = Vector3.Lerp(hitRot, restRot, k); }
            }
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}

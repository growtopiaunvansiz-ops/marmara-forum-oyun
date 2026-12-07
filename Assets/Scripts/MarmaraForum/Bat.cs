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

        /// <summary>Sopayi karakterin sag eline takar (kol sarkarken sopa one-yukari bakar).</summary>
        public static Transform AttachToHand(Transform armR)
        {
            var bat = Build(armR, "HeldBat");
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
        Transform pivot, model;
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
            if (id == ItemId.Bat) { model = BatModel.Build(pivot, "ViewBat", false); model.localPosition = new Vector3(0, -0.12f, 0); }
            else if (id == ItemId.Pistol || id == ItemId.Shotgun) model = ItemModels.Gun(id, pivot, false);
            else if (id != ItemId.None) { model = ItemModels.World(id, pivot); model.localScale = Vector3.one * 0.8f; }
            rends = model ? model.GetComponentsInChildren<Renderer>() : new Renderer[0];
            foreach (var r in rends) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            var pc = PlayerController.Instance;
            var np = NetPlayer.Local;
            if (!pivot) return;
            bool show = pc && np && !pc.ThirdPerson && !pc.LookingBack && !PlayerController.InMenu && !np.IsDead && !np.Building;
            var id = np ? np.HeldItem : ItemId.None;
            if (id != shown) Rebuild(id);
            foreach (var r in rends) if (r) r.enabled = show;
            if (!show || !model) return;

            float bob = Mathf.Sin(Time.time * 7f) * Mathf.Clamp01(np.Speed / 5f) * 0.012f;
            Vector3 pos, rot;
            if (id == ItemId.Bat) BatPose(np, out pos, out rot);
            else if (id == ItemId.Pistol || id == ItemId.Shotgun)
            {
                bool sg = id == ItemId.Shotgun;
                pos = sg ? new Vector3(0.2f, -0.2f, 0.32f) : new Vector3(0.2f, -0.17f, 0.36f);
                rot = new Vector3(0, -2f, 0);
                float k = (Time.time - np.LastShot) / (sg ? 0.35f : 0.18f);           // geri tepme
                if (k < 1f) { float e = 1f - k; pos += new Vector3(0, 0.02f, -(sg ? 0.09f : 0.05f)) * e; rot += new Vector3(-(sg ? 14f : 9f) * e, 0, 0); }
                if (Time.time < np.ReloadUntil) { pos += new Vector3(0, -0.12f, -0.05f); rot += new Vector3(30f, 0, 20f); }   // sarjor degisiyor
            }
            else { pos = new Vector3(0.24f, -0.24f, 0.45f); rot = new Vector3(10f, -20f, 0); }
            pivot.localPosition = pos + new Vector3(bob * 0.5f, bob, 0);
            pivot.localRotation = Quaternion.Euler(rot);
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

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Birinci sahis bos eller: gercek kol modeli ("FPS Arm Rig", Miles0707, CC BY 4.0, Resources/Arms/fps_arms).
    /// Modelde hazir animasyon yok; hareketler koddan: yumruk yapilmis eller, nefes alma, yururken sallanma,
    /// yumruk atinca omuz one firlar. Kemikler her karede dinlenme haline dondurulup ustune hareket eklenir.
    /// </summary>
    public class FpsArms : MonoBehaviour
    {
        const float Fist = 70f, ThumbCurl = 30f;
        // goz noktasi (modelin kendi olceginde, metre): kollar kameraya gore buradan gorunur
        static readonly Vector3 Eye = new Vector3(0f, 1.40f, 0.05f);

        Transform shoulderR, shoulderL, upperR, upperL, handR, handL;
        readonly List<(Transform t, Quaternion rest, Quaternion add)> fingers = new List<(Transform, Quaternion, Quaternion)>();
        readonly Dictionary<Transform, (Vector3 p, Quaternion r)> rest = new Dictionary<Transform, (Vector3, Quaternion)>();

        public static Transform Build(Transform parent, out FpsArms arms)
        {
            arms = null;
            var prefab = Resources.Load<GameObject>("Arms/fps_arms");
            if (!prefab) return null;
            var go = Instantiate(prefab, parent, false);
            go.name = "ViewArms";
            var t = go.transform;
            t.localScale = Vector3.one * 0.01f;                 // model santimetre
            t.localRotation = Quaternion.Euler(0f, 180f, 0f);   // model -Z'ye bakiyor
            t.localPosition = -(t.localRotation * Eye);
            var skin = B.Lit(new Color(0.84f, 0.62f, 0.5f), 0.3f);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = skin;
                r.sharedMaterials = ms;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; s.skinnedMotionVectors = false; }
            }
            arms = go.AddComponent<FpsArms>();
            arms.Setup();
            return t;
        }

        static bool Is(Transform b, string name) => b.name.StartsWith(name);

        void Setup()
        {
            foreach (var b in GetComponentsInChildren<Transform>(true))
            {
                bool right = b.name.Contains(".R");
                if (Is(b, "Shoulder.")) { if (right) shoulderR = b; else shoulderL = b; }
                else if (Is(b, "Upper Arm.")) { if (right) upperR = b; else upperL = b; }
                else if (Is(b, "Hand.")) { if (right) handR = b; else handL = b; }
                else
                {
                    // glTF'te parmaklar yerel Z ekseninde kivrilir; Unity'ye aktarirken X aynalandigi icin aci isaret degistirir
                    float s = right ? 1f : -1f;
                    Quaternion add = Quaternion.identity;
                    if (Is(b, "Index ") || Is(b, "Middle ") || Is(b, "Ring ") || Is(b, "Little ")) add = Quaternion.AngleAxis(s * Fist, Vector3.forward);
                    else if (Is(b, "Thumb 3")) add = Quaternion.AngleAxis(s * ThumbCurl * 0.5f, Vector3.forward);
                    else if (Is(b, "Thumb ")) add = Quaternion.AngleAxis(ThumbCurl, Vector3.right);
                    else continue;
                    fingers.Add((b, b.localRotation, add));
                }
            }
            foreach (var b in new[] { shoulderR, shoulderL, upperR, upperL, handR, handL })
                if (b) rest[b] = (b.localPosition, b.localRotation);
        }

        /// <summary>Her kare FirstPersonBat cagirir. punchR/punchL: 0..1 yumruk ilerlemesi; speed: yurume hizi.</summary>
        public void Pose(float punchR, float punchL, float speed, Transform cam)
        {
            foreach (var kv in rest) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; }
            foreach (var f in fingers) f.t.localRotation = f.rest * f.add;
            if (!cam) return;
            float tm = Time.time;
            float walk = Mathf.Clamp01(speed / 5f);
            float breathe = Mathf.Sin(tm * 1.7f) * 0.004f;
            float sway = Mathf.Sin(tm * 6.5f) * walk;   // yururken kollar sirayla one-arkaya
            Arm(shoulderR, upperR, handR, punchR, breathe, sway, 1f, cam);
            Arm(shoulderL, upperL, handL, punchL, breathe, -sway, -1f, cam);
        }

        /// <summary>Elde esya varken: eller esyanin tutma noktalarina gider (omuz kaydirilir, kol zinciri takip eder).
        /// gripL null ise sol kol gorunmez (asagi indirilir).</summary>
        public void Hold(Vector3 gripR, Vector3? gripL, Transform cam)
        {
            foreach (var kv in rest) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; }
            foreach (var f in fingers) f.t.localRotation = f.rest * f.add;
            if (shoulderR && handR) shoulderR.position += gripR - handR.position;
            if (shoulderL && handL)
            {
                if (gripL.HasValue) shoulderL.position += gripL.Value - handL.position;
                else if (cam) shoulderL.position -= cam.up * 2f;   // gorus disina
            }
        }

        static void Arm(Transform sh, Transform up, Transform hand, float punch, float breathe, float sway, float side, Transform cam)
        {
            if (!sh) return;
            Vector3 f = cam.forward, u = cam.up, r = cam.right;
            // yumruk: omuz one ve biraz ice kayar (kol uzar), el bilegi hafif asagi bukulur
            sh.position += f * (0.30f * punch + 0.025f * sway) + u * (breathe + 0.04f * punch - 0.01f * Mathf.Abs(sway)) - r * side * 0.06f * punch;
            if (up) up.rotation = Quaternion.AngleAxis(-side * 10f * punch, u) * Quaternion.AngleAxis(-6f * punch, r) * up.rotation;
            if (hand) hand.rotation = Quaternion.AngleAxis(8f * punch, r) * hand.rotation;
        }
    }
}

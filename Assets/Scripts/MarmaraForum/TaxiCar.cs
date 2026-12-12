using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Sari Fiat Egea taksi ("Fiat Tipo / Egea", Sketchfab, CREDITS.md): govde sari (egea.glb'de boyandi),
    /// kapilarin ustunde mavi-beyaz damali serit ve tavanda siyah "TAKSİ" levhasi (gece yesil yanar).
    /// Desen, govdenin yan yuzeylerine yapistirilir (PoliceCar.Decals); dokular Resources/Cars/taxi_*.png.
    /// </summary>
    public static class TaxiCar
    {
        const float Y0 = 0.78f, Y1 = 0.98f;   // damali seridin yuksekligi (kapi ustu, cam alti)
        static Material bandR, bandL, signMat, signBase;

        public static void Dress(Transform model)
        {
            if (!bandR) bandR = PoliceCar.Livery("taxi_band");
            if (!bandL) bandL = bandR;
            Renderer body = null;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial && r.sharedMaterial.name.Contains("pab_v55_paint")) { body = r; break; }
            if (body && bandR) PoliceCar.Decals(model, body, bandR, bandL, Y0, Y1);
            Sign(model);
        }

        /// <summary>Tavan levhasi: siyah kutu, iki yaninda "TAKSİ" yazisi.</summary>
        static void Sign(Transform model)
        {
            var b = new Bounds(); bool hb = false;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var lb = r.bounds;
                var lb2 = new Bounds(model.InverseTransformPoint(lb.center), lb.size / Mathf.Max(1e-4f, model.lossyScale.y));
                if (hb) b.Encapsulate(lb2); else { b = lb2; hb = true; }
            }
            float top = hb ? b.max.y : 1.5f;
            if (!signBase) signBase = B.Lit(new Color(0.05f, 0.05f, 0.06f), 0.6f, 0.2f);
            if (!signMat)
            {
                var tex = Resources.Load<Texture2D>("Cars/taxi_sign");
                signMat = new Material(B.Lit(Color.white, 0.6f));   // ortak onbellekteki malzemeyi bozma
                if (tex)
                {
                    signMat.SetTexture("_BaseMap", tex); signMat.mainTexture = tex;
                    signMat.EnableKeyword("_EMISSION");
                    signMat.SetTexture("_EmissionMap", tex);
                    signMat.SetColor("_EmissionColor", Color.white * 1.2f);
                    signMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
            }
            var s = new GameObject("TaxiRoofSign").transform;
            s.SetParent(model, false);
            s.localPosition = new Vector3(0f, top - 0.02f, b.center.z - 0.1f);
            B.Box(s, new Vector3(0, 0.02f, 0), new Vector3(0.5f, 0.04f, 0.22f), signBase, false, null, "SignFoot", false);
            B.Box(s, new Vector3(0, 0.12f, 0), new Vector3(0.62f, 0.17f, 0.12f), signBase, false, null, "SignBox", false);
            // iki yan yuz: yaziyi tasiyan ince plakalar (arabanin yanindan okunur)
            foreach (float side in new[] { 1f, -1f })
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(q.GetComponent<Collider>());
                q.name = "SignText";
                q.transform.SetParent(s, false);
                q.transform.localPosition = new Vector3(0, 0.12f, side * 0.0605f);
                q.transform.localRotation = Quaternion.Euler(0, side > 0 ? 180f : 0f, 0);
                q.transform.localScale = new Vector3(0.58f, 0.15f, 1f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = signMat; r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}

using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Atis efekti (sadece gorsel, her bilgisayarda): namlu alevi isigi + kisa sureli mermi izi cizgileri + isabet kivilcimi.</summary>
    public static class ShotFx
    {
        static Material tracer, spark;

        public static void Play(Vector3 origin, Vector3[] ends, bool own)
        {
            if (ends == null || ends.Length == 0) return;
            if (!tracer) tracer = B.Unlit(new Color(1f, 0.85f, 0.45f));
            if (!spark) spark = B.Unlit(new Color(1f, 0.7f, 0.3f));

            Vector3 dir = (ends[0] - origin).normalized;
            // kendi atisimizda iz kameranin biraz sag-altindan (silahin oldugu yerden) baslasin
            Vector3 muzzle = origin + dir * 0.6f;
            var cam = Camera.main;
            if (own && cam) muzzle = cam.transform.position + cam.transform.forward * 0.6f + cam.transform.right * 0.18f - cam.transform.up * 0.12f;

            var go = new GameObject("ShotFx");
            go.transform.position = muzzle;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point; light.range = 6f; light.intensity = 3f; light.color = new Color(1f, 0.75f, 0.4f);

            foreach (var end in ends)
            {
                var lgo = new GameObject("Tracer");
                lgo.transform.SetParent(go.transform, false);
                var lr = lgo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true; lr.positionCount = 2;
                lr.SetPosition(0, muzzle); lr.SetPosition(1, end);
                lr.startWidth = 0.025f; lr.endWidth = 0.01f;
                lr.sharedMaterial = tracer;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var s = B.Sphere(go.transform, Vector3.zero, Vector3.one * 0.06f, spark, false, "Spark", false);
                s.transform.position = end;
            }
            Object.Destroy(go, 0.06f);
        }
    }
}

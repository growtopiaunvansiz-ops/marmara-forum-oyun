using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Ana menunun arkasinda canli sehir: kamera sirayla yoldaki bir araci takip eder, yuruyen bir yayayi
    /// gosterir, AVM'nin cevresinde yukaridan doner. Karakter onizlemesi sadece KARAKTER SEC sayfasinda.
    /// </summary>
    public partial class PlayerController
    {
        const float ShotLen = 8f;
        int shotKind = -1, shotIndex;
        float shotT = ShotLen;
        Transform shotTarget;
        Vector3 shotSide;

        /// <summary>Menu kamerasini bir sonraki karede yerlestirir. Bir sey gosterebildiyse true.</summary>
        bool MenuCinematic(float dt)
        {
            shotT += dt;
            bool lost = shotKind < 2 && (!shotTarget || !shotTarget.gameObject.activeInHierarchy);
            if (shotT >= ShotLen || lost) NextShot();
            float t = shotT / ShotLen;
            Vector3 pos, look;
            switch (shotKind)
            {
                case 0:   // araci yandan-arkadan takip
                {
                    var c = shotTarget;
                    Vector3 fwd = c.forward; fwd.y = 0; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
                    // otobus/tir boyu x ekseninde olabilir: gidis yonunu RoadVehicle'dan degil hareketten al
                    pos = c.position + shotSide * 6.5f - fwd * Mathf.Lerp(7f, 2f, t) + Vector3.up * Mathf.Lerp(2.6f, 1.6f, t);
                    look = c.position + Vector3.up * 1.1f + fwd * 2f;
                    break;
                }
                case 1:   // yayanin etrafinda yavasca don
                {
                    var p = shotTarget.position;
                    float a = (shotIndex * 73f + t * 50f) * Mathf.Deg2Rad;
                    pos = p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 4.2f + Vector3.up * 1.7f;
                    look = p + Vector3.up * 1.25f;
                    break;
                }
                default:   // yukaridan genis tur (dogdugumuz yerin cevresi)
                {
                    var p = transform.position;
                    float a = (shotIndex * 97f + t * 35f) * Mathf.Deg2Rad;
                    pos = p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 55f + Vector3.up * Mathf.Lerp(26f, 20f, t);
                    look = p + Vector3.up * 4f;
                    break;
                }
            }
            if (shotT < dt * 1.5f) cam.position = pos;   // yeni cekim: kesme
            else cam.position = Vector3.Lerp(cam.position, pos, 1f - Mathf.Exp(-6f * dt));
            var want = Quaternion.LookRotation((look - cam.position).sqrMagnitude > 1e-4f ? look - cam.position : Vector3.forward);
            cam.rotation = shotT < dt * 1.5f ? want : Quaternion.Slerp(cam.rotation, want, 1f - Mathf.Exp(-6f * dt));
            return true;
        }

        void NextShot()
        {
            shotT = 0f; shotIndex++;
            shotTarget = null;
            for (int tries = 0; tries < 3 && !shotTarget; tries++)
            {
                shotKind = (shotIndex + tries) % 3;
                if (shotKind == 0)
                {
                    // hareket eden ve dogdugumuz yere yakin bir arac
                    RoadVehicle best = null; float bd = float.MaxValue;
                    foreach (var v in RoadVehicle.All)
                    {
                        if (!v || v.Speed < 3f || !v.gameObject.activeInHierarchy) continue;
                        float d = (v.transform.position - transform.position).sqrMagnitude + Random.value * 40000f;
                        if (d < bd) { bd = d; best = v; }
                    }
                    if (best) shotTarget = best.transform;
                }
                else if (shotKind == 1)
                {
                    NPCWalker best = null; float bd = float.MaxValue;
                    foreach (var n in NPCWalker.All)
                    {
                        if (!n || !n.isActiveAndEnabled) continue;
                        float d = (n.transform.position - transform.position).sqrMagnitude + Random.value * 20000f;
                        if (d < bd) { bd = d; best = n; }
                    }
                    if (best) shotTarget = best.transform;
                }
                else break;   // genis tur her zaman olur
            }
            if (shotKind < 2 && !shotTarget) shotKind = 2;
            shotSide = Random.value < 0.5f ? Vector3.Cross(Vector3.up, Vector3.forward) : -Vector3.Cross(Vector3.up, Vector3.forward);
            if (shotTarget)
            {
                var f = shotTarget.forward; f.y = 0; f.Normalize();
                shotSide = Vector3.Cross(Vector3.up, f) * (Random.value < 0.5f ? 1f : -1f);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>Oturulabilen banklar (dunya kurulurken kaydolur). Onu +z; oturak genisligi ~1.9 m.</summary>
    public static class Benches
    {
        public struct Spot { public Transform t; public float top; }   // top: oturagin ustu, t'nin konumuna gore
        public static readonly List<Spot> All = new List<Spot>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public static void Add(Transform t, float top) { if (Application.isPlaying) All.Add(new Spot { t = t, top = top }); }

        /// <summary>p'nin yanindaki bankta bos bir yer: oturma noktasi (oturagin ustu) ve yonu.</summary>
        public static bool Find(Vector3 p, out Vector3 seat, out float yaw)
        {
            seat = default; yaw = 0f; float best = 1.7f * 1.7f; bool ok = false;
            foreach (var b in All)
            {
                if (!b.t) continue;
                Vector3 c = b.t.position + Vector3.up * b.top;
                if ((c - p).sqrMagnitude > 9f || Mathf.Abs(c.y - 0.48f - p.y) > 1f) continue;
                float y = b.t.eulerAngles.y; var rot = Quaternion.Euler(0, y, 0);
                foreach (float x in new[] { -0.55f, 0f, 0.55f })
                {
                    Vector3 s = c + rot * new Vector3(x, 0, 0.03f);
                    float dx = s.x - p.x, dz = s.z - p.z, d = dx * dx + dz * dz;
                    if (d >= best || Occupied(b.t, s)) continue;
                    best = d; seat = s; yaw = y; ok = true;
                }
            }
            return ok;
        }

        static bool Occupied(Transform bench, Vector3 s)
        {
            bool Near(Vector3 q) { float dx = q.x - s.x, dz = q.z - s.z; return dx * dx + dz * dz < 0.5f * 0.5f; }
            foreach (Transform ch in bench) if (ch.gameObject.activeInHierarchy && ch.name == "PlayerAvatar" && Near(ch.position)) return true;   // oturan yayalar
            foreach (var np in NetPlayer.All) if (np && !np.IsOwner && np.Sitting && Near(np.transform.position)) return true;
            return false;
        }
    }

    /// <summary>Banka oturmak: E ile otur, E / hareket tuslari ile kalk. Otururken fareyle etrafa bakilir, V kamerayi degistirir.</summary>
    public partial class PlayerController
    {
        public bool Sitting { get; private set; }
        public float LastSitChange { get; private set; } = -10f;
        /// <summary>Oturagin ustunun karakterin ayak noktasina gore yuksekligi.</summary>
        public const float SeatTop = 0.48f;
        float sitYaw; Vector3 sitFrom;

        public void SitDown(Vector3 seat, float benchYaw)
        {
            if (Sitting || DrivenCar || RiddenHorse || DrivenTruck || Dead) return;
            Sitting = true; LastSitChange = Time.time;
            sitFrom = transform.position; sitYaw = benchYaw;
            SetCrouch(false); crouchT = 0f;
            cc.enabled = false;
            transform.SetPositionAndRotation(seat - Vector3.up * SeatTop, Quaternion.Euler(0, benchYaw, 0));
            yaw = benchYaw; pitch = 0f;
        }

        public void StandUp()
        {
            if (!Sitting) return;
            Sitting = false; LastSitChange = Time.time;
            // bankin onune kalk; onu doluysa geldigimiz yere
            Vector3 spot = transform.position + Quaternion.Euler(0, sitYaw, 0) * Vector3.forward * 0.85f + Vector3.up * 0.05f;
            if (Physics.CheckCapsule(spot + Vector3.up * (cc.radius + 0.25f), spot + Vector3.up * (StandH - cc.radius), cc.radius, ~0, QueryTriggerInteraction.Ignore)) spot = sitFrom + Vector3.up * 0.05f;
            Teleport(spot, yaw);
        }

        void SitUpdate(Keyboard kb, Mouse ms, float dt)
        {
            if (Locked && ms != null && lookSkip-- <= 0)
            {
                Vector2 d = Vector2.ClampMagnitude(ms.delta.ReadValue(), 200f) * GameSettings.MouseSens;
                yaw += d.x; pitch = Mathf.Clamp(pitch - d.y, -70f, 70f);
            }
            bool input = Locked && !UIOpen && !Paused;
            if (!ThirdPerson) yaw = sitYaw + Mathf.Clamp(Mathf.DeltaAngle(sitYaw, yaw), -110f, 110f);
            if (input && Time.time - LastSitChange > 0.3f &&
                (kb.eKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            { StandUp(); return; }
            if (input && kb.vKey.wasPressedThisFrame) ThirdPerson = !ThirdPerson;
            transform.rotation = Quaternion.Euler(0, sitYaw, 0);
            var rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 head = transform.position + Vector3.up * 1.22f + Quaternion.Euler(0, sitYaw, 0) * Vector3.forward * 0.08f;
            LookingBack = false;
            if (!ThirdPerson) { cam.SetPositionAndRotation(head, rot); return; }
            if (ms != null) camDist = Mathf.Clamp(camDist - ms.scroll.ReadValue().y * 0.003f, 1.6f, 7f);
            Vector3 dir = rot * Vector3.back; float dist = camDist;
            if (Physics.SphereCast(head + Vector3.up * 0.1f, 0.2f, dir, out var hit, camDist, ~0, QueryTriggerInteraction.Ignore)) dist = Mathf.Max(0.5f, hit.distance - 0.05f);
            cam.SetPositionAndRotation(head + Vector3.up * 0.1f + dir * dist, rot);
        }
    }

    public partial class NetPlayer
    {
        readonly Unity.Netcode.NetworkVariable<bool> sitting = new Unity.Netcode.NetworkVariable<bool>(false, R, W);   // sahibi yazar
        /// <summary>Bankta oturuyor mu? (diger oyuncular da oturur gorur)</summary>
        public bool Sitting => sitting.Value;
        /// <summary>Yanimizda, bos yeri olan bir bank var (E: otur).</summary>
        public bool LookBench { get; private set; }
        Vector3 benchSeat; float benchYaw, nextBenchLook;

        void FindLookBench(PlayerController pc)
        {
            if (Time.time - pc.LastSitChange < 0.5f || PlayerController.UIOpen) { LookBench = false; return; }
            if (Time.time < nextBenchLook) return;
            nextBenchLook = Time.time + 0.15f;
            LookBench = Benches.Find(pc.transform.position, out benchSeat, out benchYaw);
        }

        void SitOnBench(PlayerController pc) { LookBench = false; pc.SitDown(benchSeat, benchYaw); }
    }
}

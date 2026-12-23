using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>
    /// Tir surmek (RouteTruck.cs): sofor kapisinin yaninda E ile binilir. W: gaz, S: fren / geri, A/D: direksiyon,
    /// Space: el freni, V: kabin ici / arkadan kamera, E (yavaslayinca): in. Surulen tir hattindan cikar (artik yolda
    /// birakildigi yerde durur). Oyuncunun konumu kabindedir, ag bunu yazar; diger bilgisayarlarda tir onu izler.
    /// </summary>
    public partial class PlayerController
    {
        public RouteTruck DrivenTruck { get; private set; }
        public float LastTruckExit { get; private set; } = -10f;
        public bool TruckFirstPerson { get; private set; }
        float truckSpeed, truckSteer, truckCamYaw, truckLookIdle;
        Vector3 truckCamPos;

        /// <summary>Oyuncunun (ayak) noktasi tirin yerel ekseninde: kabinin ortasi, yer hizasi.</summary>
        public static readonly Vector3 TruckSeat = new Vector3(0f, 0f, 6.3f);
        const float TruckMaxF = 22f, TruckMaxR = 4f;

        public void EnterTruck(RouteTruck t)
        {
            if (!t || DrivenCar || RiddenHorse || DrivenTruck) return;
            DrivenTruck = t;
            t.TakeOver(true);
            truckSpeed = 0f; truckSteer = 0f; truckCamYaw = 0f; truckLookIdle = 0f;
            SetCrouch(false); crouchT = 0f;
            cc.enabled = false;
            yaw = t.transform.eulerAngles.y; pitch = 10f;
            truckCamPos = t.transform.position - t.transform.forward * 14f + Vector3.up * 6f;
            if (NetPlayer.Local) NetPlayer.Local.SetTruck(t.Index);
        }

        public void ExitTruck()
        {
            var t = DrivenTruck;
            if (!t) return;
            DrivenTruck = null;
            t.TakeOver(false);
            LastTruckExit = Time.time;
            var tt = t.transform;
            Vector3[] spots = { tt.TransformPoint(new Vector3(-2.3f, 0, 6.2f)), tt.TransformPoint(new Vector3(2.3f, 0, 6.2f)), tt.TransformPoint(new Vector3(0, 0, 10.5f)) };
            Vector3 spot = spots[0];
            foreach (var s in spots)
            {
                var top = s + Vector3.up * (StandH - cc.radius + 0.1f);
                var bottom = s + Vector3.up * (cc.radius + 0.25f);
                if (!Physics.CheckCapsule(bottom, top, cc.radius, ~0, QueryTriggerInteraction.Ignore)) { spot = s; break; }
            }
            Teleport(spot + Vector3.up * 0.05f, tt.eulerAngles.y);
            pitch = 0f;
            if (NetPlayer.Local) NetPlayer.Local.SetTruck(-1);
        }

        void TruckUpdate(Keyboard kb, Mouse ms, float dt)
        {
            var t = DrivenTruck;
            if (!t) { DrivenTruck = null; cc.enabled = true; return; }
            dt = Mathf.Min(dt, 0.05f);
            bool input = Locked && !UIOpen && !Paused;
            var tt = t.transform;

            if (input && ms != null && lookSkip-- <= 0)
            {
                Vector2 d = Vector2.ClampMagnitude(ms.delta.ReadValue(), 200f) * GameSettings.MouseSens;
                truckCamYaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -30f, 60f);
                if (d.sqrMagnitude > 0.01f) truckLookIdle = 0f;
            }
            truckLookIdle += dt;
            if (truckLookIdle > 1.5f && !TruckFirstPerson) truckCamYaw = Mathf.MoveTowardsAngle(truckCamYaw, 0f, dt * 90f);
            truckCamYaw = Mathf.DeltaAngle(0f, truckCamYaw);

            float throttle = 0f, steerIn = 0f; bool brake = false;
            if (input)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steerIn += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steerIn -= 1f;
                brake = kb.spaceKey.isPressed;
                if (kb.vKey.wasPressedThisFrame) { TruckFirstPerson = !TruckFirstPerson; truckCamYaw = 0f; }
                if (kb.eKey.wasPressedThisFrame)
                {
                    if (Mathf.Abs(truckSpeed) < 3f) { ExitTruck(); return; }
                    if (NetPlayer.Local) NetPlayer.Local.Notify("Önce yavaşla (S)");
                }
            }

            // agir arac: yavas hizlanir, uzun fren
            if (throttle > 0f) truckSpeed = truckSpeed < -0.2f ? Mathf.MoveTowards(truckSpeed, 0f, 9f * dt) : Mathf.MoveTowards(truckSpeed, TruckMaxF, 2.2f * dt);
            else if (throttle < 0f) truckSpeed = truckSpeed > 0.2f ? Mathf.MoveTowards(truckSpeed, 0f, 7f * dt) : Mathf.MoveTowards(truckSpeed, -TruckMaxR, 1.5f * dt);
            else truckSpeed = Mathf.MoveTowards(truckSpeed, 0f, 0.9f * dt);
            if (brake) truckSpeed = Mathf.MoveTowards(truckSpeed, 0f, 10f * dt);

            // direksiyon: on aks (z=+6.8) ile arka aks (z=+3.1, ~3.7 m dingil arasi) bisiklet modeli
            truckSteer = Mathf.MoveTowards(truckSteer, steerIn, dt * 1.8f);
            float maxSteer = Mathf.Lerp(32f, 10f, Mathf.Abs(truckSpeed) / TruckMaxF);
            float yawRate = truckSpeed / 3.7f * Mathf.Tan(truckSteer * maxSteer * Mathf.Deg2Rad) * Mathf.Rad2Deg;
            float newYaw = tt.eulerAngles.y + yawRate * dt;
            var rot = Quaternion.Euler(0, newYaw, 0);
            Vector3 pos = tt.position;
            Vector3 delta = rot * Vector3.forward * truckSpeed * dt;

            // carpisma: tirin kutusu ile tarama (kendi tirimiz, zombiler ve dokulen parcalar sayilmaz)
            if (delta.sqrMagnitude > 1e-8f)
            {
                float dist = delta.magnitude; Vector3 dir = delta / dist;
                var half = new Vector3(1.25f, 1.6f, RouteTruck.Len / 2f - 0.1f);
                var slope = Pitched(tt, rot); Vector3 cast = slope * Vector3.forward * Mathf.Sign(truckSpeed);
                Vector3 center = pos + slope * Vector3.up * 2.4f;
                float allowed = dist;
                Collider hitCol = null;
                foreach (var h in Physics.BoxCastAll(center, half, cast, slope, dist + 0.05f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.distance <= 0f) continue;
                    var c = h.collider;
                    if (c.transform.IsChildOf(tt) || c.transform.IsChildOf(transform) || c.GetComponentInParent<Zombie>() || c.GetComponent<CarDebris>()) continue;
                    if (h.normal.y > 0.6f || IsFloor(h, pos, slope, dir)) continue;
                    if (h.distance - 0.05f < allowed) { allowed = Mathf.Max(0f, h.distance - 0.05f); hitCol = c; }
                }
                Vector3 nose = pos + Vector3.up * 1f + dir * (half.z + allowed + 0.1f);
                RoadVehicle hitV = null;
                foreach (var v in RoadVehicle.All)
                    if (v && !ReferenceEquals(v, t) && v.Hits(nose, 0.15f)) { allowed = 0f; hitV = v; break; }
                if (!hitV && hitCol) { var cv = hitCol.GetComponentInParent<RoadVehicle>(); if (cv && !ReferenceEquals(cv, t)) hitV = cv; }
                if (hitCol || hitV)
                {
                    float impact = Mathf.Abs(truckSpeed);
                    if (impact > 4f && Time.time >= nextCrash)
                    {
                        nextCrash = Time.time + 0.4f;
                        float sev = Mathf.Clamp01((impact - 4f) / 14f);
                        Vector3 vel = dir * impact;
                        var local = new Vector3(Random.Range(-0.8f, 0.8f), 1.4f, truckSpeed > 0f ? 8.2f : -8.2f);
                        CarDamage.CrashTruck(t, local, sev * 0.7f, vel);
                        if (NetPlayer.Local) NetPlayer.Local.SendTruckCrash(t.Index, local, sev * 0.7f, vel);
                        if (hitV is AvenueCar other)   // ezdigimiz araba agir hasar alir
                        {
                            var ol = other.transform.InverseTransformPoint(nose);
                            ol.y = 0.55f; if (Mathf.Abs(ol.x) > Mathf.Abs(ol.z) * 0.45f) { ol.x = Mathf.Sign(ol.x) * 0.95f; ol.z = Mathf.Clamp(ol.z, -1.9f, 1.9f); } else ol.z = ol.z > 0f ? 2.0f : -2.05f;   // yandan carpma: kapi gocer
                            CarDamage.Crash(other, ol, Mathf.Min(1f, sev * 1.5f + 0.3f), vel * 0.6f);
                            if (NetPlayer.Local) NetPlayer.Local.SendCrash(other.Index, ol, Mathf.Min(1f, sev * 1.5f + 0.3f), vel * 0.6f);
                        }
                    }
                    else if (impact > 1.5f) Sfx.At(SfxBank.MetalHit, nose, 0.4f, 0.5f);
                    truckSpeed = -truckSpeed * 0.1f;
                }
                pos += dir * allowed;
            }

            // yere otur
            float bestY = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(pos + Vector3.up * 1.2f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                if (h.normal.y > 0.6f && !h.collider.transform.IsChildOf(tt) && !h.collider.transform.IsChildOf(transform) && !h.collider.GetComponent<CarDebris>() && h.point.y < pos.y + 0.6f && h.point.y > bestY) bestY = h.point.y;
            if (bestY > float.NegativeInfinity) pos.y = Mathf.Lerp(pos.y, bestY, 1f - Mathf.Exp(-(12f + 1.5f * Mathf.Abs(truckSpeed)) * dt));

            t.Drive(pos, rot, truckSpeed);
            transform.SetPositionAndRotation(pos + rot * TruckSeat, rot);   // oyuncu kabinde (ag bunu yazar)
            yaw = newYaw;

            if (TruckFirstPerson)
            {
                cam.position = tt.TransformPoint(new Vector3(-0.55f, 2.75f, 6.9f));
                cam.rotation = tt.rotation * Quaternion.Euler(pitch * 0.5f, truckCamYaw, 0);
                truckCamPos = cam.position;
            }
            else
            {
                var look = Quaternion.Euler(Mathf.Clamp(pitch, -10f, 50f) * 0.6f + 8f, newYaw + truckCamYaw, 0);
                Vector3 target = pos + Vector3.up * 3.2f;
                Vector3 back = look * Vector3.back;
                float d = 15f;
                foreach (var h in Physics.SphereCastAll(target, 0.3f, back, d, ~0, QueryTriggerInteraction.Ignore))
                    if (h.distance > 0f && !h.collider.transform.IsChildOf(tt) && !h.collider.transform.IsChildOf(transform)) d = Mathf.Min(d, Mathf.Max(2f, h.distance - 0.1f));
                Vector3 want = target + back * d + Vector3.up * 1.2f;
                truckCamPos = Vector3.Lerp(truckCamPos, want, 1f - Mathf.Exp(-10f * dt));
                cam.position = truckCamPos;
                cam.rotation = Quaternion.LookRotation(target - truckCamPos);
            }
            LookingBack = false;
        }
    }
}

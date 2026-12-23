using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>
    /// Ata binmek (Horse.cs). W: ilerle (tirıs), Shift+W: dortnala, S: yavasla / geri, A/D: don, fare: kamerayi cevir,
    /// E (yavaslayinca): in. Oyuncu eyerde "tasinir": konumu ata gore ayarlanir, ag bunu yazar; diger bilgisayarlarda at
    /// oyuncunun altinda onu izler (NetPlayer.RidingHorse).
    /// </summary>
    public partial class PlayerController
    {
        public Horse RiddenHorse { get; private set; }
        /// <summary>Son inis zamani (ayni E ile hemen tekrar binmeyelim).</summary>
        public float LastHorseExit { get; private set; } = -10f;
        /// <summary>Atta birinci sahis (binicinin gozunden) kamera: V ile degisir.</summary>
        public bool HorseFirstPerson { get; private set; }
        float horseSpeed, horseCamYaw, horseLookIdle, horseTiredAt;
        Vector3 horseCamPos;

        const float HorseTrot = 4.5f, HorseGallop = 14f, HorseBack = 1.8f;

        public void MountHorse(Horse h)
        {
            if (!h || h.Taken || DrivenCar || Sitting) return;
            RiddenHorse = h;
            h.RiddenLocally = true;
            horseSpeed = 0f; horseCamYaw = 0f; horseLookIdle = 0f;
            SetCrouch(false); crouchT = 0f;
            cc.enabled = false;
            yaw = h.transform.eulerAngles.y; pitch = 8f;
            horseCamPos = h.transform.position - h.transform.forward * 6f + Vector3.up * 3f;
            if (NetPlayer.Local) NetPlayer.Local.SetRiding(h.Index);
        }

        public void DismountHorse()
        {
            var h = RiddenHorse;
            if (!h) return;
            RiddenHorse = null;
            h.RiddenLocally = false;
            h.Speed = 0f;
            h.SetHome(h.transform.position);
            LastHorseExit = Time.time;
            var ht = h.transform;
            Vector3[] spots = { ht.position - ht.right * 1.3f, ht.position + ht.right * 1.3f, ht.position - ht.forward * 2.2f };
            Vector3 spot = spots[0];
            foreach (var s in spots)
            {
                var top = s + Vector3.up * (StandH - cc.radius + 0.1f);
                var bottom = s + Vector3.up * (cc.radius + 0.25f);
                if (!Physics.CheckCapsule(bottom, top, cc.radius, ~0, QueryTriggerInteraction.Ignore)) { spot = s; break; }
            }
            Teleport(spot + Vector3.up * 0.05f, ht.eulerAngles.y);
            pitch = 0f;
            if (NetPlayer.Local) NetPlayer.Local.SetRiding(-1);
        }

        void RideUpdate(Keyboard kb, Mouse ms, float dt)
        {
            var h = RiddenHorse;
            if (!h) { RiddenHorse = null; cc.enabled = true; return; }
            dt = Mathf.Min(dt, 0.05f);
            bool input = Locked && !UIOpen && !Paused;

            // ---- kamera bakisi
            if (input && ms != null && lookSkip-- <= 0)
            {
                Vector2 d = Vector2.ClampMagnitude(ms.delta.ReadValue(), 200f) * GameSettings.MouseSens;
                horseCamYaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -30f, 60f);
                if (d.sqrMagnitude > 0.01f) horseLookIdle = 0f;
            }
            horseLookIdle += dt;
            if (horseLookIdle > 1.5f && !HorseFirstPerson) horseCamYaw = Mathf.MoveTowardsAngle(horseCamYaw, 0f, dt * 90f);
            horseCamYaw = Mathf.DeltaAngle(0f, horseCamYaw);

            // ---- girdi
            float fwd = 0f, steer = 0f; bool gallop = false;
            if (input)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) fwd += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) fwd -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                gallop = kb.leftShiftKey.isPressed;
                if (kb.vKey.wasPressedThisFrame) { HorseFirstPerson = !HorseFirstPerson; horseCamYaw = 0f; }
                if (kb.eKey.wasPressedThisFrame)
                {
                    if (Mathf.Abs(horseSpeed) < 3f) { DismountHorse(); return; }
                    if (NetPlayer.Local) NetPlayer.Local.Notify("Önce yavaşla (S)");
                }
            }
            if (gallop && h.Exhausted)
            {
                gallop = false;
                if (fwd > 0f && Time.time > horseTiredAt) { horseTiredAt = Time.time + 6f; if (NetPlayer.Local) NetPlayer.Local.Notify($"{h.Info.name} yoruldu, biraz dinlensin"); }
            }
            h.TickStamina(gallop && fwd > 0f && horseSpeed > HorseTrot * 0.9f, dt);
            float target = fwd > 0f ? (gallop ? HorseGallop * h.Info.speed : HorseTrot) : fwd < 0f ? (horseSpeed > 0.5f ? 0f : -HorseBack) : 0f;
            float acc = target > horseSpeed ? (gallop ? 4f : 3f) : 7f;
            horseSpeed = Mathf.MoveTowards(horseSpeed, target, acc * dt);

            // ---- donus: hizlandikca daha genis
            float rate = Mathf.Lerp(110f, 55f, Mathf.Abs(horseSpeed) / HorseGallop);
            var ht = h.transform;
            float newYaw = ht.eulerAngles.y + steer * rate * dt;
            var rot = Quaternion.Euler(0, newYaw, 0);
            Vector3 pos = ht.position;
            Vector3 delta = rot * Vector3.forward * horseSpeed * dt;

            // ---- carpisma: atin gogsu hizasinda kure taramasi (kendi atimiz ve zombiler sayilmaz)
            if (delta.sqrMagnitude > 1e-8f)
            {
                float dist = delta.magnitude; Vector3 dir = delta / dist;
                Vector3 c = pos + Vector3.up * 1.1f + dir * (horseSpeed >= 0f ? 0.9f : -0.6f);
                float allowed = dist;
                foreach (var hit in Physics.SphereCastAll(c, 0.45f, dir, dist + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.transform.IsChildOf(ht) || hit.collider.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<Zombie>()) continue;
                    if (hit.normal.y > 0.6f) continue;
                    if (hit.distance - 0.05f < allowed) allowed = Mathf.Max(0f, hit.distance - 0.05f);
                }
                if (allowed < dist * 0.5f && Mathf.Abs(horseSpeed) > 3f) horseSpeed *= 0.3f;
                pos += dir * allowed;
            }

            // ---- yere bas (kaldirim, egim)
            float bestY = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(pos + Vector3.up * 1.2f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.normal.y > 0.6f && !hit.collider.transform.IsChildOf(ht) && !hit.collider.transform.IsChildOf(transform) && hit.point.y < pos.y + 0.6f && hit.point.y > bestY) bestY = hit.point.y;
            if (bestY > float.NegativeInfinity) pos.y = Mathf.Lerp(pos.y, bestY, 1f - Mathf.Exp(-12f * dt));

            ht.SetPositionAndRotation(pos, rot);
            h.Speed = Mathf.Abs(horseSpeed);
            // oyuncu eyerde (ag bu konumu yazar; diger bilgisayarlarda at buna gore yerlesir)
            transform.SetPositionAndRotation(pos + Vector3.up * Horse.SeatUp - rot * Vector3.forward * Horse.SeatBack, rot);
            yaw = newYaw;

            if (HorseFirstPerson)
            {
                // binicinin gozunden: atin basinin ustunden ileri bakar, fare ile etrafa
                cam.position = transform.position + Vector3.up * 1.62f + rot * Vector3.forward * 0.15f;
                cam.rotation = Quaternion.Euler(pitch * 0.6f, newYaw + horseCamYaw, 0);
                horseCamPos = cam.position;
                LookingBack = false;
                return;
            }
            // ---- kamera: arkadan, biraz yukaridan
            var look = Quaternion.Euler(Mathf.Clamp(pitch, -10f, 50f) * 0.6f + 8f, newYaw + horseCamYaw, 0);
            Vector3 tgt = pos + Vector3.up * 2.3f;
            Vector3 back = look * Vector3.back;
            float dd = 5.5f;
            foreach (var hit in Physics.SphereCastAll(tgt, 0.25f, back, dd, ~0, QueryTriggerInteraction.Ignore))
                if (hit.distance > 0f && !hit.collider.transform.IsChildOf(ht) && !hit.collider.transform.IsChildOf(transform)) dd = Mathf.Min(dd, Mathf.Max(1.2f, hit.distance - 0.1f));
            Vector3 want = tgt + back * dd + Vector3.up * 0.5f;
            horseCamPos = Vector3.Lerp(horseCamPos, want, 1f - Mathf.Exp(-10f * dt));
            cam.position = horseCamPos;
            cam.rotation = Quaternion.LookRotation(tgt - horseCamPos);
            LookingBack = false;
        }
    }
}

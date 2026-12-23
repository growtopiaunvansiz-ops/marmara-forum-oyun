using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>
    /// Calinan arabayi surmek. W/S gaz-fren-geri, A/D direksiyon, Space el freni, V kamera (arkadan / soforun gozunden),
    /// E (yavaslayinca) arabadan in. Oyuncu arabanin icinde "tasinir": konumu = arabanin konumu, boylece aga
    /// (NetPlayer) yazilan konum arabanin konumudur ve diger bilgisayarlar arabayi orada cizer.
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>Surdugumuz araba (yoksa null).</summary>
        public AvenueCar DrivenCar { get; private set; }
        /// <summary>Indigimiz ama sunucunun henuz "park edildi" demedigi araba (tekrar binmeyelim).</summary>
        [System.NonSerialized] public int PendingExitCar = -1;
        /// <summary>Son inis zamani (ayni E ile hemen tekrar calmayalim).</summary>
        public float LastCarExit { get; private set; } = -10f;
        /// <summary>Arabayi arkadan mi goruyoruz? (o zaman soforu, yani bizi, goruruz)</summary>
        public bool ThirdPersonCar => DrivenCar && !carFirstPerson;

        float fuelWarnAt;
        float carSpeed, carSteer, carCamYaw, carLookIdle, carEnteredAt, smokeT, smokeSide = 1f, nextCrash, engineSmokeT;
        bool carFirstPerson;
        Vector3 carCamPos;

        const float MaxForward = 24f, MaxReverse = 6f, Wheelbase = 2.55f;
        static readonly Vector3 HalfBox = new Vector3(0.85f, 0.45f, 1.95f);

        public void EnterCar(AvenueCar car)
        {
            DrivenCar = car;
            carSpeed = 0f; carSteer = 0f; carCamYaw = 0f; carLookIdle = 0f;
            carEnteredAt = Time.time;
            SetCrouch(false); crouchT = 0f;
            cc.enabled = false;
            transform.SetPositionAndRotation(car.transform.position, car.transform.rotation);
            yaw = car.transform.eulerAngles.y; pitch = 8f;
            carCamPos = car.transform.position - car.transform.forward * 6.5f + Vector3.up * 2.5f;
            Sfx.At(SfxBank.Door, car.transform.position + Vector3.up, 0.8f);
        }

        public void ExitCar()
        {
            var car = DrivenCar;
            if (!car) return;
            DrivenCar = null;
            car.ShowDriver(false); car.ShowPlayer(-1, false); car.Cabin.Headlights(false);
            car.Drive(car.transform.position, car.transform.eulerAngles.y, 0f, 0f);
            var ct = car.transform;
            // sol kapidan in; dolu ise sag kapi, sonra arka
            Vector3[] spots = { ct.position - ct.right * 1.7f, ct.position + ct.right * 1.7f, ct.position - ct.forward * 3.2f, ct.position + ct.forward * 3.2f };
            Vector3 spot = spots[0];
            foreach (var s in spots)
            {
                var top = s + Vector3.up * (StandH - cc.radius + 0.1f);
                var bottom = s + Vector3.up * (cc.radius + 0.25f);
                if (!Physics.CheckCapsule(bottom, top, cc.radius, ~0, QueryTriggerInteraction.Ignore)) { spot = s; break; }
            }
            if (Physics.Raycast(spot + Vector3.up * 2f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore)) spot.y = hit.point.y + 0.05f;
            Teleport(spot, ct.eulerAngles.y);
            pitch = 0f;
            LastCarExit = Time.time;
            PendingExitCar = car.Index;
            Sfx.At(SfxBank.Door, ct.position + Vector3.up, 0.8f);
            if (NetPlayer.Local) NetPlayer.Local.SendExitCar(car.Index, ct.position, ct.eulerAngles.y);
        }

        /// <summary>Carpisma/zemin kontrolunde sayilmayanlar: arabanin kendi parcalari ve zombiler.</summary>
        static bool Ignore(Collider c, Transform car) => c.transform.IsChildOf(car) || c.GetComponentInParent<Zombie>() || c.GetComponentInParent<NPCWalker>() || c.GetComponent<CarDebris>();

        /// <summary>Aracin egimi (one-arkaya), yonu yaw olan donusle: carpisma kutusu yokusta zemine paralel dursun.</summary>
        static Quaternion Pitched(Transform t, Quaternion rot) => rot * Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0f, t.eulerAngles.x), -30f, 30f), 0, 0);

        /// <summary>Kutunun degdigi sey duvar degil, uzerine cikilabilen zemin mi (yokus asfalti, kaldirim)? Degme noktasinin
        /// hemen otesinde ayni carpistiricinin ustune bakilir: arac duzleminden en cok 35 cm yuksekse zemindir.</summary>
        static bool IsFloor(RaycastHit h, Vector3 pos, Quaternion slope, Vector3 flatDir)
        {
            Vector3 p = h.point + flatDir * 0.12f, up = slope * Vector3.up;
            float plane = pos.y - (up.x * (p.x - pos.x) + up.z * (p.z - pos.z)) / Mathf.Max(0.5f, up.y);
            return h.collider.Raycast(new Ray(new Vector3(p.x, plane + 1.6f, p.z), Vector3.down), out var g, 3.2f) && g.normal.y > 0.6f && g.point.y < plane + 0.35f;
        }

        void DriveUpdate(Keyboard kb, Mouse ms, float dt)
        {
            var car = DrivenCar;
            if (!car) { DrivenCar = null; cc.enabled = true; return; }
            dt = Mathf.Min(dt, 0.05f);
            bool input = Locked && !UIOpen && !Paused;

            // ---- kamera bakisi (fare): arabanin etrafinda doner, birakinca yavasca arkaya doner
            if (input && ms != null && lookSkip-- <= 0)
            {
                Vector2 d = Vector2.ClampMagnitude(ms.delta.ReadValue(), 200f) * GameSettings.MouseSens;
                carCamYaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -30f, 60f);
                if (d.sqrMagnitude > 0.01f) carLookIdle = 0f;
            }
            carLookIdle += dt;
            if (carLookIdle > 1.5f && !carFirstPerson) carCamYaw = Mathf.MoveTowardsAngle(carCamYaw, 0f, dt * 90f);
            carCamYaw = Mathf.DeltaAngle(0f, carCamYaw);

            // ---- girdi
            float throttle = 0f, steer = 0f; bool handbrake = false;
            if (input)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                handbrake = kb.spaceKey.isPressed;
                if (kb.vKey.wasPressedThisFrame) { carFirstPerson = !carFirstPerson; carCamYaw = 0f; }
                if (kb.eKey.wasPressedThisFrame && Time.time - carEnteredAt > 0.5f)
                {
                    if (Mathf.Abs(carSpeed) < 4f) { ExitCar(); return; }
                    if (NetPlayer.Local) NetPlayer.Local.Notify("Önce yavaşla (S / Space)");
                }
            }

            // ---- benzin: gaza basarken azalir (hizla orantili); bitince gaz calismaz
            if (car.Fuel <= 0f)
            {
                if (throttle != 0f && Time.time > fuelWarnAt) { fuelWarnAt = Time.time + 3f; if (NetPlayer.Local) NetPlayer.Local.Notify("Benzin bitti! Arabayı petrol istasyonuna götür"); }
                throttle = 0f;
            }
            else if (throttle != 0f)
            {
                float before = car.Fuel;
                car.Fuel = before - (0.0002f + Mathf.Abs(carSpeed) / 25000f) * dt;   // tam depo tam gazla ~15 dakika
                if (before > 0.15f && car.Fuel <= 0.15f && NetPlayer.Local) NetPlayer.Local.Notify("Benzin azaldı");
            }

            // ---- hiz: gaz, fren, geri vites, surtunme
            if (throttle > 0f)
                carSpeed = carSpeed < -0.3f ? Mathf.MoveTowards(carSpeed, 0f, 14f * dt) : Mathf.MoveTowards(carSpeed, MaxForward, 7f * (1f - 0.6f * carSpeed / MaxForward) * dt);
            else if (throttle < 0f)
                carSpeed = carSpeed > 0.3f ? Mathf.MoveTowards(carSpeed, 0f, 14f * dt) : Mathf.MoveTowards(carSpeed, -MaxReverse, 4f * dt);
            else carSpeed = Mathf.MoveTowards(carSpeed, 0f, 2.2f * dt);
            if (handbrake) carSpeed = Mathf.MoveTowards(carSpeed, 0f, 9f * dt);   // kayarak yavaslar (drift)

            // ---- direksiyon (bisiklet modeli): hizlandikca daha az doner
            carSteer = Mathf.MoveTowards(carSteer, steer, dt * (steer == 0f ? 4f : 2.6f));
            float maxSteer = Mathf.Lerp(34f, 10f, Mathf.Abs(carSpeed) / MaxForward);
            float yawRate = carSpeed / Wheelbase * Mathf.Tan(carSteer * maxSteer * Mathf.Deg2Rad) * Mathf.Rad2Deg;
            if (handbrake && Mathf.Abs(carSpeed) > 5f) yawRate *= 1.7f;   // el freniyle kaydirma
            var ct = car.transform;
            float newYaw = ct.eulerAngles.y + yawRate * dt;
            var rot = Quaternion.Euler(0, newYaw, 0);
            Vector3 pos = ct.position;
            Vector3 delta = rot * Vector3.forward * carSpeed * dt;

            // ---- carpisma: binalar, agaclar, direkler (kutu suruklemesi) ve diger arabalar
            if (delta.sqrMagnitude > 1e-8f)
            {
                float dist = delta.magnitude; Vector3 dir = delta / dist;
                var slope = Pitched(ct, rot); Vector3 cast = slope * Vector3.forward * Mathf.Sign(carSpeed);
                Vector3 center = pos + slope * Vector3.up * (0.45f + HalfBox.y);
                float allowed = dist;
                bool hitSomething = false;
                RoadVehicle colV = null;   // carptigimiz kutu baska bir araca aitse (carpisma kutusu arabanin "Hits" kutusundan buyuk olabilir)
                foreach (var h in Physics.BoxCastAll(center, HalfBox, cast, slope, dist + 0.05f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.distance <= 0f) continue;                     // basta zaten degiyor: geri cikabilsin
                    if (Ignore(h.collider, ct)) continue;                    // kendi arabamiz, zombiler (ezilir)
                    if (h.normal.y > 0.6f || IsFloor(h, pos, slope, dir)) continue;   // yokus/rampa/kaldirim: duvar degil
                    if (h.distance - 0.05f < allowed) { allowed = Mathf.Max(0f, h.distance - 0.05f); hitSomething = true; colV = h.collider.GetComponentInParent<RoadVehicle>(); }
                }
                Vector3 nose = pos + dir * (HalfBox.z + allowed) + Vector3.up * 0.9f;
                RoadVehicle hitCar = null;
                foreach (var v in RoadVehicle.All)
                    if (v && !ReferenceEquals(v, car) && v.Hits(nose, 0.1f)) { allowed = 0f; hitSomething = true; hitCar = v; break; }
                if (!hitCar && colV && !ReferenceEquals(colV, car)) hitCar = colV;
                if (hitSomething)
                {
                    float impact = Mathf.Abs(carSpeed);
                    if (impact > 5f && Time.time >= nextCrash)
                    {
                        // parcalar dokulur (CarDamage.cs): carptigimiz taraftan; carptigimiz araba da hasar alir
                        nextCrash = Time.time + 0.35f;
                        float sev = Mathf.Clamp01((impact - 5f) / 15f);
                        Vector3 carVel = dir * impact;
                        var local = new Vector3(Random.Range(-0.6f, 0.6f), 0.55f, carSpeed > 0f ? 2.0f : -2.05f);
                        CarDamage.Crash(car, local, sev, carVel);
                        if (NetPlayer.Local) NetPlayer.Local.SendCrash(car.Index, local, sev, carVel);
                        if (hitCar is RouteTruck tr)
                        {
                            var tl = tr.transform.InverseTransformPoint(nose);
                            tl.y = Mathf.Clamp(tl.y, 0.6f, 2.5f);
                            CarDamage.CrashTruck(tr, tl, sev * 0.8f, carVel * 0.5f);
                            if (NetPlayer.Local) NetPlayer.Local.SendTruckCrash(tr.Index, tl, sev * 0.8f, carVel * 0.5f);
                        }
                        if (hitCar is AvenueCar other)
                        {
                            var ol = other.transform.InverseTransformPoint(nose);
                            ol.y = 0.55f; if (Mathf.Abs(ol.x) > Mathf.Abs(ol.z) * 0.45f) { ol.x = Mathf.Sign(ol.x) * 0.95f; ol.z = Mathf.Clamp(ol.z, -1.9f, 1.9f); } else ol.z = ol.z > 0f ? 2.0f : -2.05f;   // yandan carpma: kapi gocer
                            CarDamage.Crash(other, ol, sev * 0.8f, carVel * 0.5f);
                            if (NetPlayer.Local) NetPlayer.Local.SendCrash(other.Index, ol, sev * 0.8f, carVel * 0.5f);
                        }
                    }
                    else if (impact > 2f) Sfx.At(SfxBank.MetalHit, pos + dir * 2f + Vector3.up, 0.3f, 0.7f);
                    carSpeed = -carSpeed * 0.15f;
                }
                pos += dir * allowed;
            }

            // ---- yere otur (kaldirim, rampa)
            float groundY = pos.y;
            float bestY = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(pos + Vector3.up * 1.2f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                if (h.normal.y > 0.6f && !Ignore(h.collider, ct) && h.point.y < pos.y + 0.6f && h.point.y > bestY) bestY = h.point.y;
            if (bestY > float.NegativeInfinity) groundY = bestY;
            pos.y = Mathf.Lerp(pos.y, groundY, 1f - Mathf.Exp(-(12f + 1.5f * Mathf.Abs(carSpeed)) * dt));   // hizliyken yokusun altinda kalmasin

            car.Cabin.Headlights(WorldClock.Darkness > 0.35f);   // gece farlar
            car.Drive(pos, newYaw, carSpeed, dt, carSteer * maxSteer);   // on tekerlekler direksiyonla doner

            // ---- hasarli motor: kaputtan duman tuter
            if (car.Damage > CarExplosion.SmokeAt)
            {
                engineSmokeT += dt * Mathf.Min(10f, 1.5f * car.Damage);
                while (engineSmokeT >= 1f) { engineSmokeT -= 1f; TireSmoke.Emit(ct.TransformPoint(new Vector3(Random.Range(-0.4f, 0.4f), 1.05f, 1.3f)), rot * Vector3.forward * carSpeed, true); }
            }

            // ---- lastik dumani: el freni, sert fren ya da cok keskin donus (kayma)
            float absV = Mathf.Abs(carSpeed);
            float lateral = Mathf.Abs(yawRate * Mathf.Deg2Rad) * absV;    // yanal ivme (m/s2)
            bool skid = (handbrake && absV > 3f) || (throttle < 0f && carSpeed > 7f) || lateral > 9f;
            if (skid)
            {
                smokeT += dt * Mathf.Lerp(18f, 40f, absV / MaxForward);
                Vector3 carVel = rot * Vector3.forward * carSpeed;
                while (smokeT >= 1f)
                {
                    smokeT -= 1f;
                    smokeSide = -smokeSide;
                    TireSmoke.Emit(ct.TransformPoint(new Vector3(0.72f * smokeSide, 0.18f, -1.28f)), carVel);
                }
            }
            transform.SetPositionAndRotation(pos, rot);   // oyuncu = araba (ag bunu yazar)
            yaw = newYaw;

            // ---- kamera
            if (!carFirstPerson)
            {
                var look = Quaternion.Euler(Mathf.Clamp(pitch, -10f, 50f) * 0.6f + 6f, newYaw + carCamYaw, 0);
                Vector3 target = pos + Vector3.up * 1.3f;
                Vector3 back = look * Vector3.back;
                float d = 6.5f;
                foreach (var h in Physics.SphereCastAll(target, 0.25f, back, d, ~0, QueryTriggerInteraction.Ignore))
                    if (h.distance > 0f && !Ignore(h.collider, ct)) d = Mathf.Min(d, Mathf.Max(1.2f, h.distance - 0.1f));
                Vector3 want = target + back * d + Vector3.up * 0.6f;
                carCamPos = Vector3.Lerp(carCamPos, want, 1f - Mathf.Exp(-10f * dt));
                cam.position = carCamPos;
                cam.rotation = Quaternion.LookRotation(target - carCamPos);
            }
            else
            {
                cam.position = ct.TransformPoint(car.Cabin.Eye);
                cam.rotation = ct.rotation * Quaternion.Euler(pitch * 0.5f, carCamYaw, 0);   // yokusta araba ile egilir
                carCamPos = cam.position;
            }
            LookingBack = false;
        }
    }
}

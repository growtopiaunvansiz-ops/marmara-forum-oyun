using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Arabadaki soforler ve araba calma.
    /// - Her trafik arabasinda oturan bir sofor figuru var (sol on koltuk, Turkiye'de direksiyon solda).
    /// - Oyuncu arabanin yaninda E'ye basar: sunucu onaylar, sofor iner ve kacar, oyuncu direksiyona gecer.
    /// - Calinan arabalarin durumu (kimin surdugu / nereye park edildigi) sunucunun listesindedir
    ///   (NetPlayer.Car.cs, ev sahibinin NetPlayer'inda). Bu sinif her karede o listeyi arabalara uygular.
    /// </summary>
    public static class CarTheft
    {
        static readonly HashSet<AvenueCar> fled = new HashSet<AvenueCar>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => fled.Clear();

        /// <summary>Soforun yeri (arabanin yerel ekseninde, onu +z).</summary>
        public static readonly Vector3 SeatLocal = new Vector3(-0.37f, 0f, -0.22f);

        /// <summary>Calinan arabalarin durumunu uygula (AvenueCar her karede bir kez cagirir).</summary>
        public static void Apply(List<AvenueCar> fleet)
        {
            var list = NetPlayer.Cars;
            if (list == null) return;
            var pc = PlayerController.Instance;
            ulong me = NetworkManager.Singleton ? NetworkManager.Singleton.LocalClientId : ulong.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                var st = list[i];
                if (st.car < 0 || st.car >= fleet.Count) continue;
                var car = fleet[st.car];
                if (!car) continue;
                if (!car.Stolen)
                {
                    car.Stolen = true;
                    if (fled.Add(car)) FleeingDriver.Spawn(car);   // asil sofor iner ve kacar (her bilgisayarda yerel)
                }

                if (st.driver == NetPlayer.NoDriver)
                {
                    // park edilmis: herkes ayni yerde gorur
                    if (pc && pc.PendingExitCar == st.car) pc.PendingExitCar = -1;
                    if (pc && pc.DrivenCar == car) continue;
                    car.Park(st.pos, st.yaw);
                    car.ShowDriver(false); car.ShowPlayer(-1, false);
                }
                else if (st.driver == me)
                {
                    if (!pc) continue;
                    if (pc.DrivenCar == car) { car.ShowPlayer(PlayerAvatar.Selected, !pc.ThirdPersonCar); continue; }   // kendi karakterimiz
                    if (pc.PendingExitCar == st.car) continue;   // indik, sunucu henuz duymadi
                    if (!pc.DrivenCar && !pc.Dead && !car.Exploded) pc.EnterCar(car);
                }
                else
                {
                    // baska oyuncu suruyor: arabayi onun konumunda ciz (oyuncunun konumu = arabanin konumu)
                    var np = NetPlayer.Find(st.driver);
                    if (np) car.Follow(np.transform.position, np.transform.eulerAngles.y);
                    else car.Park(st.pos, st.yaw);
                    car.ShowDriver(false); car.ShowPlayer(np ? np.Character : -1, false);
                }
            }
        }

        // =================================================================== figurler

        static Material Mat(Color c) => B.Lit(c, 0.25f);

        static void Colors(System.Random r, out Material shirt, out Material pants, out Material skin, out Material hair)
        {
            shirt = Mat(Color.HSVToRGB((float)r.NextDouble(), 0.2f + 0.6f * (float)r.NextDouble(), 0.3f + 0.6f * (float)r.NextDouble()));
            pants = Mat(Color.HSVToRGB(0.55f + 0.15f * (float)r.NextDouble(), 0.1f + 0.5f * (float)r.NextDouble(), 0.12f + 0.35f * (float)r.NextDouble()));
            float t = (float)(r.NextDouble() * r.NextDouble());
            skin = Mat(Color.Lerp(new Color(0.96f, 0.8f, 0.68f), new Color(0.55f, 0.38f, 0.26f), t));
            hair = Mat(Color.Lerp(new Color(0.08f, 0.06f, 0.05f), new Color(0.6f, 0.45f, 0.25f), (float)(r.NextDouble() * r.NextDouble())));
        }

        /// <summary>Koltukta oturan sofor (arabanin cocugu). Elleri direksiyonda.</summary>
        public static GameObject BuildSeated(Transform car, int seed)
        {
            var r = new System.Random(seed);
            Colors(r, out var shirt, out var pants, out var skin, out var hair);
            var root = new GameObject("Driver").transform;
            root.SetParent(car, false);
            // figur 1.45 m'ye kadar uzanir: arabanin tavanina gore kuculsun, kafasi tavandan cikmasin (CarCabin olculeri)
            var cab = CarCabin.Of(car); float s = Mathf.Min(1f, (cab.Roof - 0.06f - 0.42f) / (1.45f - 0.52f));
            root.localPosition = cab.Seat + Vector3.up * (0.42f - 0.52f * s);
            root.localScale = Vector3.one * s;
            // kalca 0.55 m'de, govde hafif arkaya yaslanmis
            B.Box(root, new Vector3(0, 0.88f, -0.05f), new Vector3(0.42f, 0.6f, 0.24f), shirt, false, Quaternion.Euler(-10f, 0, 0), "Torso", false);
            B.Sphere(root, new Vector3(0, 1.3f, -0.08f), Vector3.one * 0.24f, skin, false, "Head", false);
            B.Sphere(root, new Vector3(0, 1.36f, -0.1f), new Vector3(0.25f, 0.17f, 0.26f), hair, false, "Hair", false);
            // uyluklar one dogru yatay, baldirlar asagi
            B.Box(root, new Vector3(-0.11f, 0.58f, 0.2f), new Vector3(0.16f, 0.15f, 0.46f), pants, false, null, "ThighL", false);
            B.Box(root, new Vector3(0.11f, 0.58f, 0.2f), new Vector3(0.16f, 0.15f, 0.46f), pants, false, null, "ThighR", false);
            B.Box(root, new Vector3(-0.11f, 0.33f, 0.44f), new Vector3(0.14f, 0.45f, 0.15f), pants, false, null, "ShinL", false);
            B.Box(root, new Vector3(0.11f, 0.33f, 0.44f), new Vector3(0.14f, 0.45f, 0.15f), pants, false, null, "ShinR", false);
            // kollar direksiyona uzanir
            B.Box(root, new Vector3(-0.24f, 0.98f, 0.18f), new Vector3(0.11f, 0.11f, 0.5f), shirt, false, Quaternion.Euler(22f, 8f, 0), "ArmL", false);
            B.Box(root, new Vector3(0.24f, 0.98f, 0.18f), new Vector3(0.11f, 0.11f, 0.5f), shirt, false, Quaternion.Euler(22f, -8f, 0), "ArmR", false);
            return root.gameObject;
        }

        /// <summary>Ayakta yaya figuru (kacan sofor). Bacak ve kol pivotlari doner.</summary>
        public static Transform BuildStanding(Vector3 pos, float yaw, int seed, out Transform[] limbs)
        {
            var r = new System.Random(seed);
            Colors(r, out var shirt, out var pants, out var skin, out var hair);
            var root = new GameObject("FleeingDriver").transform;
            root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            Transform Limb(Vector3 pivot, Vector3 size, Material m)
            {
                var p = new GameObject("Limb").transform;
                p.SetParent(root, false);
                p.localPosition = pivot;
                B.Box(p, new Vector3(0, -size.y / 2, 0), size, m, false, null, "Part");
                return p;
            }
            limbs = new[]
            {
                Limb(new Vector3(-0.11f, 0.9f, 0), new Vector3(0.17f, 0.9f, 0.2f), pants),
                Limb(new Vector3(0.11f, 0.9f, 0), new Vector3(0.17f, 0.9f, 0.2f), pants),
                Limb(new Vector3(-0.3f, 1.5f, 0), new Vector3(0.12f, 0.62f, 0.14f), shirt),
                Limb(new Vector3(0.3f, 1.5f, 0), new Vector3(0.12f, 0.62f, 0.14f), shirt),
            };
            B.Box(root, new Vector3(0, 1.22f, 0), new Vector3(0.46f, 0.64f, 0.26f), shirt, false, null, "Torso");
            B.Sphere(root, new Vector3(0, 1.72f, 0), Vector3.one * 0.27f, skin, false, "Head");
            B.Sphere(root, new Vector3(0, 1.79f, -0.02f), new Vector3(0.28f, 0.2f, 0.29f), hair, false, "Hair");
            return root;
        }
    }

    /// <summary>Arabasi calinan sofor: kapidan iner, ellerini sallayarak kosup uzaklasir, sonra kaybolur.</summary>
    public class FleeingDriver : MonoBehaviour
    {
        Transform[] limbs;
        float t, phase;
        Vector3 dir;

        public static void Spawn(AvenueCar car)
        {
            var ct = car.transform;
            Vector3 door = ct.TransformPoint(new Vector3(-1.25f, 0f, CarTheft.SeatLocal.z));
            door.y = ct.position.y;
            // arabadan disari ve biraz geriye dogru kac (yol kenarina)
            Vector3 away = (-ct.right * 0.8f - ct.forward * 0.6f).normalized;
            var root = CarTheft.BuildStanding(door, Quaternion.LookRotation(away).eulerAngles.y, car.DriverSeed, out var limbs);
            var f = root.gameObject.AddComponent<FleeingDriver>();
            f.limbs = limbs; f.dir = away;
            Sfx.At(SfxBank.Hurt, door, 0.7f, 1.3f);   // kisa bir cigligi
        }

        bool dead; Vector3 fall;

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (dead)
            {
                if (fall != Vector3.zero) { transform.position += fall * dt; fall = Vector3.MoveTowards(fall, Vector3.zero, 11f * dt); }
                if (t > 30f) Destroy(gameObject);
                return;
            }
            foreach (var v in RoadVehicle.All)   // kacarken arac carparsa olur
                if (v && v.Speed > 3f && t > 1f && v.Hits(transform.position + Vector3.up * 0.9f, 0.25f))
                {
                    dead = true; t = 0f; fall = Vector3.ProjectOnPlane(transform.position - v.transform.position, Vector3.up).normalized * Mathf.Min(v.Speed, 14f) * 0.7f;
                    transform.rotation = Quaternion.Euler(-88f, transform.eulerAngles.y, 0); transform.position += Vector3.up * 0.15f;
                    Sfx.At(SfxBank.BatHit, transform.position + Vector3.up, 1f, 0.7f); Sfx.At(SfxBank.Hurt, transform.position + Vector3.up, 0.9f);
                    return;
                }
            // ilk yarim saniye: kapidan cikis (yavas), sonra kos
            float speed = t < 0.5f ? 1.5f : 5.5f;
            transform.position += dir * speed * dt;
            // yere bas
            if (Physics.Raycast(transform.position + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
            phase += dt * speed * 2.2f;
            float a = Mathf.Sin(phase) * 45f;
            limbs[0].localRotation = Quaternion.Euler(a, 0, 0);
            limbs[1].localRotation = Quaternion.Euler(-a, 0, 0);
            // eller havada sallanir (panik)
            limbs[2].localRotation = Quaternion.Euler(-150f + a * 0.4f, 0, -15f);
            limbs[3].localRotation = Quaternion.Euler(-150f - a * 0.4f, 0, 15f);
            if (t > 8f) Destroy(gameObject);
        }
    }
}

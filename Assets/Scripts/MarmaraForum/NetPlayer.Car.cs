using System;
using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Calinan bir trafik arabasinin durumu (sunucu yazar).</summary>
    public struct CarState : INetworkSerializable, IEquatable<CarState>
    {
        /// <summary>AvenueCar sirasi (her bilgisayarda ayni).</summary>
        public short car;
        /// <summary>Suren oyuncu (NetPlayer.NoDriver = park edilmis).</summary>
        public ulong driver;
        /// <summary>Park edildigi yer ve yon.</summary>
        public Vector3 pos;
        public float yaw;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref car); s.SerializeValue(ref driver); s.SerializeValue(ref pos); s.SerializeValue(ref yaw);
        }

        public bool Equals(CarState o) => car == o.car && driver == o.driver && pos == o.pos && yaw == o.yaw;
    }

    /// <summary>Araba calma (CarTheft.cs) icin ag kismi. Liste ev sahibinin NetPlayer'inda tutulur
    /// (ev sahibi oyundan cikarsa oyun zaten biter); digerlerindeki liste bos kalir.</summary>
    public partial class NetPlayer
    {
        public const ulong NoDriver = ulong.MaxValue;
        readonly NetworkList<CarState> cars = new NetworkList<CarState>();   // sadece sunucu yazar

        /// <summary>Calinan arabalar listesi (ev sahibininki). Henuz baglanmadiysa null.</summary>
        public static NetworkList<CarState> Cars
        {
            get
            {
                foreach (var p in All)
                    if (p && p.IsSpawned && p.OwnerClientId == NetworkManager.ServerClientId) return p.cars;
                return null;
            }
        }

        public static NetPlayer Find(ulong client)
        {
            foreach (var p in All) if (p && p.IsSpawned && p.OwnerClientId == client) return p;
            return null;
        }

        /// <summary>Bu oyuncu su an bir araba suruyor mu? (karakteri gizlenir, araba onun yerinde cizilir)</summary>
        public bool IsDriving
        {
            get
            {
                var l = Cars;
                if (l == null) return false;
                for (int i = 0; i < l.Count; i++) if (l[i].driver == OwnerClientId) return true;
                return false;
            }
        }

        /// <summary>Yaninda durdugumuz, calinabilecek araba (E). Sahip her karede bulur.</summary>
        public AvenueCar LookCar { get; private set; }
        /// <summary>Surdugumuz araba (gosterge icin).</summary>
        public AvenueCar DrivingCar { get; private set; }
        /// <summary>Pompanin yanindayken benzin doldurabilecegimiz araba (E basili tut).</summary>
        public AvenueCar FuelCar { get; private set; }
        float fuelSfxAt;
        float carRequestAt = -10f;

        /// <summary>(Sahip) Yanimizdaki arabayi bul: govdesine 1.6 m'den yakin, yavas giden, kimsenin surmedigi.</summary>
        void FindLookCar(PlayerController pc)
        {
            LookCar = null; FuelCar = null;
            if (pc.DrivenCar || PlayerController.UIOpen || Time.time - pc.LastCarExit < 0.6f) return;
#if UNITY_EDITOR
            // sadece editorde test kisayolu: F8 = duran en yakin arabanin sol kapisina isinlan
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f8Key.wasPressedThisFrame)
            {
                AvenueCar near = null; float nd = float.MaxValue;
                foreach (var c in AvenueCar.FleetList)
                    if (c && c.Speed < 0.5f && (c.transform.position - pc.transform.position).sqrMagnitude < nd) { nd = (c.transform.position - pc.transform.position).sqrMagnitude; near = c; }
                if (near) pc.Teleport(near.transform.position - near.transform.right * 1.8f + Vector3.up * 0.2f, near.transform.eulerAngles.y + 90f);
            }
#endif
            Vector3 p = pc.transform.position + Vector3.up * 0.9f;
            float best = float.MaxValue;
            var fleet = AvenueCar.FleetList;
            var list = Cars;
            for (int i = 0; i < fleet.Count; i++)
            {
                var c = fleet[i];
                if (!c || c.Exploded || c.Speed > 6f || !c.Hits(p, 1.6f)) continue;
                if (list != null)
                {
                    bool taken = false;
                    for (int k = 0; k < list.Count; k++) if (list[k].car == i && list[k].driver != NoDriver) taken = true;
                    if (taken) continue;
                }
                float d = (c.transform.position - p).sqrMagnitude;
                if (d < best) { best = d; LookCar = c; }
            }
            if (LookHorse || LookTruck) LookCar = null;   // at yanindaysa E ata bindirir
            // petrol pompasi: pompanin yanindaysak, yakinda duran (kimsenin surmedigi) araba doldurulur
            if (GasPumps.Near(p, 2.4f, out var pump))
            {
                float fb = 81f;
                for (int i = 0; i < fleet.Count; i++)
                {
                    var c = fleet[i];
                    if (!c || c.Speed > 0.5f) continue;
                    float d = (c.transform.position - pump).sqrMagnitude;
                    if (d >= fb) continue;
                    bool taken = false;
                    if (list != null) for (int k = 0; k < list.Count; k++) if (list[k].car == i && list[k].driver != NoDriver) taken = true;
                    if (!taken) { fb = d; FuelCar = c; }
                }
                if (FuelCar)
                {
                    LookCar = null;   // E burada benzin doldurur, araba calmaz
                    var kb2 = UnityEngine.InputSystem.Keyboard.current;
                    if (kb2 != null && kb2.eKey.isPressed && pc.Locked && !PlayerController.UIOpen && FuelCar.Fuel < 1f)
                    {
                        FuelCar.Fuel += Time.deltaTime * 0.12f;   // bos depo ~8 saniyede dolar
                        if (Time.time > fuelSfxAt) { fuelSfxAt = Time.time + 0.6f; Sfx.At(SfxBank.Click, pump + Vector3.up, 0.35f); }
                        if (FuelCar.Fuel >= 1f) Notify("Depo doldu");
                    }
                }
            }
        }

        /// <summary>(Sahip) E: arabayi cal. Sunucu onaylayinca CarTheft bizi direksiyona oturtur.</summary>
        void RequestSteal()
        {
            if (!LookCar || Time.time - carRequestAt < 0.5f) return;
            carRequestAt = Time.time;
            StealCarRpc((short)LookCar.Index);
        }

        /// <summary>(Sahip) Arabadan indik: sunucuya park yerini bildir.</summary>
        public void SendExitCar(int car, Vector3 pos, float yaw) => ExitCarRpc((short)car, pos, yaw);

        [Rpc(SendTo.Server)]
        void StealCarRpc(short car)
        {
            var list = Cars;
            var fleet = AvenueCar.FleetList;
            if (IsDead || list == null || car < 0 || car >= fleet.Count || !fleet[car]) return;
            int idx = -1;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].driver == OwnerClientId) return;               // zaten bir araba suruyor
                if (list[i].car == car) idx = i;
            }
            if (idx >= 0 && list[idx].driver != NoDriver) return;        // baskasi suruyor
            var t = fleet[car].transform;
            if ((transform.position - t.position).sqrMagnitude > 8f * 8f) return;   // cok uzak (hile/gecikme)
            var st = new CarState { car = car, driver = OwnerClientId, pos = t.position, yaw = t.eulerAngles.y };
            if (idx >= 0) list[idx] = st; else list.Add(st);
        }

        [Rpc(SendTo.Server)]
        void ExitCarRpc(short car, Vector3 pos, float yaw)
        {
            var list = Cars;
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
                if (list[i].car == car && list[i].driver == OwnerClientId)
                    list[i] = new CarState { car = car, driver = NoDriver, pos = pos, yaw = yaw };
        }

        public void Notify(string s) => ShowToast(s);

        /// <summary>(Sahip) Carptik: herkes ayni araba icin parca dokulmesini gorsun.</summary>
        public void SendCrash(int car, Vector3 local, float severity, Vector3 carVel) => CrashRpc((short)car, local, severity, carVel);

        [Rpc(SendTo.NotMe)]
        void CrashRpc(short car, Vector3 local, float severity, Vector3 carVel)
        {
            var fleet = AvenueCar.FleetList;
            if (car < 0 || car >= fleet.Count) return;
            CarDamage.Crash(fleet[car], local, Mathf.Clamp01(severity), Vector3.ClampMagnitude(carVel, 30f));
        }

        /// <summary>(Sahip) Bir tira carptik: herkes ayni gocugu ve parcalari gorsun.</summary>
        public void SendTruckCrash(int truck, Vector3 local, float severity, Vector3 vel) => TruckCrashRpc((short)truck, local, severity, vel);

        [Rpc(SendTo.NotMe)]
        void TruckCrashRpc(short truck, Vector3 local, float severity, Vector3 vel)
        {
            var l = RouteTruck.Trucks;
            if (truck < 0 || truck >= l.Count) return;
            CarDamage.CrashTruck(l[truck], local, Mathf.Clamp01(severity), Vector3.ClampMagnitude(vel, 30f));
        }

        readonly System.Collections.Generic.Dictionary<Zombie, float> runOver = new System.Collections.Generic.Dictionary<Zombie, float>();

        /// <summary>(Sahip, araba surerken) Hizla carptigimiz zombiler ezilir. Zombiler sunucuda; biz bildiririz.</summary>
        void RunOverCheck(PlayerController pc)
        {
            var car = pc.DrivenCar;
            if (!car || car.Speed < 5f) return;
            foreach (var z in Zombie.All)
            {
                if (!z || z.IsDead || !car.Hits(z.transform.position + Vector3.up * 0.9f, 0.4f)) continue;
                if (runOver.TryGetValue(z, out float t) && Time.time - t < 0.6f) continue;
                runOver[z] = Time.time;
                RunOverRpc(z.NetworkObjectId, car.Speed);
                Sfx.At(SfxBank.BatHit, z.transform.position + Vector3.up, 1f, 0.6f);
            }
        }

        [Rpc(SendTo.Server)]
        void RunOverRpc(ulong zombieId, float speed)
        {
            if (IsDead || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(zombieId, out var no)) return;
            var z = no.GetComponent<Zombie>();
            if (!z || (z.transform.position - transform.position).sqrMagnitude > 6f * 6f) return;   // uzak: gecersiz
            z.ServerHit(Mathf.RoundToInt(Mathf.Clamp(speed, 5f, 30f) * 12f), this);
        }

        /// <summary>(Sunucu) Oyuncu oyundan cikti: surdugu araba oldugu yerde park edilmis kalir.</summary>
        void ServerReleaseCar()
        {
            if (!IsServer) return;
            var list = Cars;
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
                if (list[i].driver == OwnerClientId)
                    list[i] = new CarState { car = list[i].car, driver = NoDriver, pos = transform.position, yaw = transform.eulerAngles.y };
        }
    }
}

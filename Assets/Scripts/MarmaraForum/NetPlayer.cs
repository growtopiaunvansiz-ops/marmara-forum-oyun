using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Agdaki her oyuncunun temsilcisi (her bilgisayarda her oyuncu icin bir tane).
    /// Sahibi (kendi bilgisayari) konumunu, bakis yonunu ve sectigi karakteri yazar; digerleri okuyup karakteri ciziyor.
    /// Kendi oyuncumuzun kontrolu (PlayerController + kamera) degismedi; bu nesne onun konumunu aga yansitir.
    /// Hareket sahip-yetkili (owner authoritative): co-op icin akici his saglar. Hasar, envanter, zombiler ileride
    /// sunucu-yetkili olacak.
    /// </summary>
    public partial class NetPlayer : NetworkBehaviour
    {
        public static readonly List<NetPlayer> All = new List<NetPlayer>();

        const NetworkVariableReadPermission R = NetworkVariableReadPermission.Everyone;
        const NetworkVariableWritePermission W = NetworkVariableWritePermission.Owner;
        readonly NetworkVariable<int> character = new NetworkVariable<int>(0, R, W);
        readonly NetworkVariable<Vector3> position = new NetworkVariable<Vector3>(Vector3.zero, R, W);
        readonly NetworkVariable<float> yaw = new NetworkVariable<float>(0, R, W);
        readonly NetworkVariable<float> pitch = new NetworkVariable<float>(0, R, W);
        readonly NetworkVariable<bool> crouch = new NetworkVariable<bool>(false, R, W);   // egilmis mi (sahibi yazar)
        /// <summary>Bindigi otobus (RouteBus.Buses sirasi, -1 = yok). Otobusteyken position/yaw OTOBUSE GORE yazilir:
        /// otobus her bilgisayarda ortak saatle ayni yerde oldugu icin, digerleri oyuncuyu gecikmesiz otobusun icinde gorur.</summary>
        readonly NetworkVariable<sbyte> bus = new NetworkVariable<sbyte>(-1, R, W);
        Vector3 busLocal; int lastBus = -1;

        public int Character => character.Value;
        public float Pitch => pitch.Value;
        /// <summary>Egilmis mi? Diger oyuncular comelmis gorur, zombiler daha az duyar.</summary>
        public bool Crouching => crouch.Value;
        public string DisplayName => CharacterBuilder.Presets[Mathf.Clamp(character.Value, 0, CharacterBuilder.Presets.Length - 1)].name;

        /// <summary>Yatay hiz (m/s), her bilgisayarda olculur. Zombiler kosan oyuncuyu daha uzaktan duyar.</summary>
        public float Speed { get; private set; }

        GameObject avatar;
        bool snapNext = true;
        Vector3 speedRef;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); Local = null; }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            CombatSpawn();   // can, olum, sopa (NetPlayer.Combat.cs)
            name = $"NetPlayer {OwnerClientId}";
            if (IsOwner)
            {
                character.Value = PlayerAvatar.Selected;
                // katilan oyuncular baslangic noktasinin etrafina dagilsin (herkes ayni noktada ust uste dogmasin)
                var pc = PlayerController.Instance;
                if (pc && OwnerClientId != 0)
                {
                    // kaldirim boyunca (x ekseni) sirayla saga-sola 1.5 m arayla: +1.5, -1.5, +3, -3 ...
                    int n = (int)((OwnerClientId - 1) % 8);
                    float dx = 1.5f * (n / 2 + 1) * (n % 2 == 0 ? 1f : -1f);
                    pc.Teleport(pc.spawnPos + new Vector3(dx, 0, 0), pc.spawnYaw);
                }
                PushLocalState(true);
            }
            else
            {
                character.OnValueChanged += (_, __) => BuildAvatar();
                BuildAvatar();
                snapNext = true;
            }
        }

        public override void OnNetworkDespawn()
        {
            ServerReleaseCar();   // surdugu araba oldugu yerde park edilmis kalir (NetPlayer.Car.cs)
            All.Remove(this);
            CombatDespawn();
            if (avatar) Destroy(avatar);
        }

        /// <summary>Kendi oyuncumuz menude karakter degistirince cagrilir.</summary>
        public static void LocalCharacterChanged(int index)
        {
            foreach (var p in All) if (p && p.IsOwner) p.character.Value = index;
        }

        void BuildAvatar()
        {
            if (avatar) Destroy(avatar);
            var rig = CharacterBuilder.Build(transform, CharacterBuilder.Presets[Mathf.Clamp(character.Value, 0, CharacterBuilder.Presets.Length - 1)]);
            avatar = rig.root.gameObject;
            var pa = avatar.AddComponent<PlayerAvatar>();
            pa.rig = rig; pa.remote = this;
        }

        void Update()
        {
            if (!IsSpawned) return;
            MeasureSpeed();
            SurvivalServerUpdate();   // aclik/susuzluk (sadece sunucuda calisir)
            SkillsServerUpdate();     // kosu ve gizlilik XP'si (NetPlayer.Skills.cs, sadece sunucuda)
            BaseServerUpdate();       // uyku ve kamp atesi (Base.cs, sadece sunucuda)
            SaveServerUpdate();       // kayitli yatagi bul (SaveGame.cs)
            LightUpdate();            // el feneri (NetPlayer.Light.cs)
            CombatUpdate();
            if (IsOwner) { PushLocalState(false); return; }

            // otobusteki oyuncu: otobusun icindeki yerine gore ciz (otobus herkeste ayni yerde)
            int bi = bus.Value;
            if (bi != lastBus) { lastBus = bi; snapNext = true; }
            if (bi >= 0 && bi < RouteBus.Buses.Count && RouteBus.Buses[bi])
            {
                var bt = RouteBus.Buses[bi].transform;
                busLocal = snapNext ? position.Value : Vector3.Lerp(busLocal, position.Value, 1f - Mathf.Exp(-15f * Time.deltaTime));
                snapNext = false;
                transform.SetPositionAndRotation(bt.TransformPoint(busLocal), bt.rotation * Quaternion.Euler(0, yaw.Value, 0));
                return;
            }

            // digerleri: hedef konuma yumusakca yaklas (ag 30 Hz, ekran 60+ Hz). Uzak sicrama = isinlanma (AVM kapisi).
            var target = position.Value;
            var rot = Quaternion.Euler(0, yaw.Value, 0);
            if (snapNext || (transform.position - target).sqrMagnitude > 25f)
            {
                transform.SetPositionAndRotation(target, rot);
                snapNext = false;
            }
            else
            {
                float k = 1f - Mathf.Exp(-15f * Time.deltaTime);
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, target, k), Quaternion.Slerp(transform.rotation, rot, k));
            }
        }

        void MeasureSpeed()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 d = transform.position - speedRef; speedRef = transform.position;
            float v = new Vector2(d.x, d.z).magnitude / dt;
            if (v > 30f) v = 0f;                                                // isinlanma (AVM kapisi), hiz degil
            Speed = Mathf.Lerp(Speed, v, 1f - Mathf.Exp(-8f * dt));
        }

        /// <summary>Yerel oyuncunun durumunu aga yazar; sadece gercekten degistiyse (gereksiz trafik yok).</summary>
        void PushLocalState(bool force)
        {
            var pc = PlayerController.Instance;
            if (!pc) return;
            var t = pc.transform;
            transform.SetPositionAndRotation(t.position, t.rotation);
            // otobusun icinde miyim? oyleyse konumu otobuse gore gonder
            int bi = -1;
            for (int i = 0; i < RouteBus.Buses.Count; i++)
                if (RouteBus.Buses[i] && RouteBus.Buses[i].Inside(t.position)) { bi = i; break; }
            Vector3 pos = t.position; float y = t.eulerAngles.y;
            if (bi >= 0)
            {
                var bt = RouteBus.Buses[bi].transform;
                pos = bt.InverseTransformPoint(t.position);
                y = Mathf.DeltaAngle(bt.eulerAngles.y, y);
            }
            if (bus.Value != bi) { bus.Value = (sbyte)bi; force = true; }
            if (force || (position.Value - pos).sqrMagnitude > 0.0001f) position.Value = pos;
            if (force || Mathf.Abs(Mathf.DeltaAngle(yaw.Value, y)) > 0.5f) yaw.Value = y;
            if (force || Mathf.Abs(pitch.Value - pc.Pitch) > 1f) pitch.Value = pc.Pitch;
            if (force || crouch.Value != pc.Crouching) crouch.Value = pc.Crouching;
        }
    }
}

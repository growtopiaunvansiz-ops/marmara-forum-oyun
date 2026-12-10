using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Ata binme (Horse.cs, PlayerController.Ride.cs) icin ag kismi: hangi ata bindigimizi sahibi yazar,
    /// diger bilgisayarlarda o at bizim altimizda bizi izler.</summary>
    public partial class NetPlayer
    {
        readonly NetworkVariable<sbyte> horse = new NetworkVariable<sbyte>(-1, R, W);   // sahibi yazar (-1: binmiyor)

        public int RidingHorse => horse.Value;

        public void SetRiding(int i) { if (IsOwner) horse.Value = (sbyte)i; }

        /// <summary>Yanimizda duran, binilebilir at (E).</summary>
        public Horse LookHorse { get; private set; }

        void FindLookHorse(PlayerController pc)
        {
            LookHorse = null;
            if (pc.DrivenCar || pc.RiddenHorse || PlayerController.UIOpen || Time.time - pc.LastHorseExit < 0.6f) return;   // indigimiz E ile hemen tekrar binmeyelim
            var p = pc.transform.position;
            float best = 2.6f * 2.6f;
            foreach (var h in Horse.All)
            {
                if (!h || h.Taken) continue;
                var c = h.transform.position + h.transform.forward * 0.3f;
                float dx = c.x - p.x, dz = c.z - p.z, d = dx * dx + dz * dz;
                if (d < best && Mathf.Abs(c.y - p.y) < 2f) { best = d; LookHorse = h; }
            }
        }
    }
}

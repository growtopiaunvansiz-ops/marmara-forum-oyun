using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Tir surme (PlayerController.Truck.cs) icin ag kismi: hangi tiri surdugumuzu sahibi yazar; diger
    /// bilgisayarlarda o tir hattindan cikar ve oyuncunun (kabindeki) konumunu izler.</summary>
    public partial class NetPlayer
    {
        readonly NetworkVariable<short> truck = new NetworkVariable<short>(-1, R, W);   // sahibi yazar (-1: surmuyor)

        public int DrivingTruck => truck.Value;

        public void SetTruck(int i) { if (IsOwner) truck.Value = (short)i; }

        /// <summary>Sofor kapisinin yaninda duran, binilebilir tir (E).</summary>
        public RouteTruck LookTruck { get; private set; }

        void FindLookTruck(PlayerController pc)
        {
            LookTruck = null;
            if (pc.DrivenCar || pc.RiddenHorse || pc.DrivenTruck || PlayerController.UIOpen || Time.time - pc.LastTruckExit < 0.6f) return;
            var p = pc.transform.position;
            float best = 3.2f * 3.2f;
            foreach (var t in RouteTruck.Trucks)
            {
                if (!t || t.RemoteDriver) continue;
                foreach (float sx in new[] { -1.9f, 1.9f })
                {
                    var c = t.transform.TransformPoint(new Vector3(sx, 0, 6.3f));
                    float dx = c.x - p.x, dz = c.z - p.z, d = dx * dx + dz * dz;
                    if (d < best && Mathf.Abs(c.y - p.y) < 2f) { best = d; LookTruck = t; }
                }
            }
        }
    }
}

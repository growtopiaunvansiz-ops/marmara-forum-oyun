using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>
    /// El feneri (Asama 9): F ile ac/kapat. Acik/kapali bilgisini oyuncu kendisi yazar, herkes o oyuncunun fenerini gorur.
    /// Dikkat: gece acik fener zombilerin seni uzaktan gormesini kolaylastirir (Zombie.Detect).
    /// </summary>
    public partial class NetPlayer
    {
        readonly NetworkVariable<bool> flashlight = new NetworkVariable<bool>(false, R, W);   // sahibi yazar

        public bool FlashlightOn => flashlight.Value && !IsDead;

        Light torch;
        bool torchSound;   // son calinan acik/kapali durumu (fener "tik" sesi)

        void LightUpdate()
        {
            if (IsOwner)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.fKey.wasPressedThisFrame && !PlayerController.InMenu && !PlayerController.UIOpen && !IsDead)
                    flashlight.Value = !flashlight.Value;
            }

            bool on = FlashlightOn;
            if (on != torchSound) { torchSound = on; Sfx.At(SfxBank.Click, transform.position + Vector3.up * 1.5f, 0.5f, on ? 1.2f : 0.9f, 10f); }
            if (on && !torch) CreateTorch();
            if (!torch) return;
            torch.enabled = on;
            if (!on || IsOwner) return;
            // diger oyuncular: fener bas hizasinda, oyuncunun baktigi yone (yukari/asagi dahil)
            torch.transform.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        void CreateTorch()
        {
            var go = new GameObject("Flashlight");
            var cam = IsOwner ? Camera.main : null;
            if (cam) { go.transform.SetParent(cam.transform, false); go.transform.localPosition = new Vector3(0.15f, -0.1f, 0.1f); }
            else { go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0.12f, 1.55f, 0.25f); }
            torch = go.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.range = 30f; torch.spotAngle = 55f; torch.innerSpotAngle = 25f;
            torch.intensity = 10f;
            torch.color = new Color(1f, 0.96f, 0.88f);
            torch.shadows = LightShadows.None;
        }

        void LightDespawn()
        {
            if (torch) Destroy(torch.gameObject);   // sahibinde kameraya bagli: oyuncu gidince birakmasin
        }
    }
}

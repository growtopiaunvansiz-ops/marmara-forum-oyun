using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Hayatta kalma (Asama 7): aclik, susuzluk ve can yenilenmesi.
    ///
    /// SUNUCU-YETKILI: degerleri sadece sunucu hesaplar ve yazar; oyuncunun bilgisayari sadece gosterir.
    ///   - Yemek ve su zamanla azalir (yemek ~40 dk, su ~25 dk'da biter); kosarken iki kat hizli.
    ///   - Biri 0'a inerse can yavas yavas azalir (ikisi de bitmisse iki kat). Bu yuzden de olunebilir.
    ///   - Ikisi de iyiyse (60 uzeri) ve bir suredir hasar alinmadiysa can kendiliginden yavasca dolar.
    ///   - Yiyecek/icecek kullanmak doldurur; olup yeniden dogunca ikisi de doludur.
    /// Aga her kare deger gondermemek icin sunucu kendi icinde ondalikli tutar, aga sadece tam sayi degisince yazar.
    /// </summary>
    public partial class NetPlayer
    {
        public const int MaxFood = 100, MaxWater = 100;
        const float FoodPerSecond = MaxFood / (40f * 60f);     // 40 dakikada acikmis
        const float WaterPerSecond = MaxWater / (25f * 60f);   // 25 dakikada susuz
        const float RunSpeed = 6f;                               // bundan hizli = kosuyor (yuruyus 4.5, kosu 9 m/s)
        const float StarveInterval = 3f;                         // 0'dayken her 3 sn'de 1 can
        const float RegenInterval = 4f, RegenDelay = 8f;         // hasardan 8 sn sonra, her 4 sn'de 1 can

        readonly NetworkVariable<byte> food = new NetworkVariable<byte>(MaxFood);     // sadece sunucu yazar
        readonly NetworkVariable<byte> water = new NetworkVariable<byte>(MaxWater);   // sadece sunucu yazar

        public int Food => food.Value;
        public int Water => water.Value;

        float serverFood = MaxFood, serverWater = MaxWater, starveTimer, regenTimer;

        void SurvivalSpawn()
        {
            if (!IsOwner) return;
            // esik asilinca kisa uyari
            food.OnValueChanged += (o, n) => { if (o > 25 && n <= 25) ShowToast("Acıktın, bir şeyler ye"); else if (o > 0 && n == 0) ShowToast("Açlıktan canın azalıyor!"); };
            water.OnValueChanged += (o, n) => { if (o > 25 && n <= 25) ShowToast("Susadın, su iç"); else if (o > 0 && n == 0) ShowToast("Susuzluktan canın azalıyor!"); };
        }

        /// <summary>(Sunucu) Her karede: aclik/susuzluk azalir, can etkilenir.</summary>
        void SurvivalServerUpdate()
        {
#if UNITY_EDITOR
            // TEST KISAYOLU (sadece Unity editorunde): F8 = yemek ve su neredeyse biter, beklemeden denemek icin
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (IsOwner && kb != null && kb.f8Key.wasPressedThisFrame) DebugStarveRpc();
#endif
            if (!IsServer || IsDead || !Outbreak.Enabled) return;   // Gezinti: acikmak/susamak yok
            float dt = Time.deltaTime;
            float mul = (Speed > RunSpeed ? 2f : 1f) * (Rested ? 0.75f : 1f);   // dinlenmis: daha gec acikir (Base.cs)
            serverFood = Mathf.Max(0f, serverFood - FoodPerSecond * mul * dt);
            serverWater = Mathf.Max(0f, serverWater - WaterPerSecond * mul * dt);
            PublishSurvival();

            int empty = (serverFood <= 0f ? 1 : 0) + (serverWater <= 0f ? 1 : 0);
            if (empty > 0)
            {
                regenTimer = 0f;
                starveTimer += dt * empty;
                if (starveTimer >= StarveInterval) { starveTimer -= StarveInterval; ServerDamage(1); }
                return;
            }
            starveTimer = 0f;

            // dinlenmis (kamp atesi): yemek/su 30 ustundeyse yeter ve can 3 kat hizli dolar
            float need = Rested ? 30f : 60f, interval = Rested ? RegenInterval / 3f : RegenInterval;
            if (serverFood > need && serverWater > need && health.Value < MaxHealth && Time.time - LastHurt > RegenDelay)
            {
                regenTimer += dt;
                if (regenTimer >= interval) { regenTimer -= interval; health.Value = Mathf.Min(MaxHealth, health.Value + 1); }
            }
            else regenTimer = 0f;
        }

        void PublishSurvival()
        {
            byte f = (byte)Mathf.CeilToInt(serverFood), w = (byte)Mathf.CeilToInt(serverWater);
            if (food.Value != f) food.Value = f;
            if (water.Value != w) water.Value = w;
        }

        /// <summary>(Sunucu) Yiyecek/icecek yenebilir mi (zaten tok/doymus degilse)?</summary>
        bool ServerCanConsume(ItemDef def, out string reason)
        {
            reason = null;
            bool wantsFood = def.food > 0 && serverFood < MaxFood - 2f;
            bool wantsWater = def.water > 0 && serverWater < MaxWater - 2f;
            bool wantsHeal = def.heal > 0 && health.Value < MaxHealth;   // sicak yemek can da verir
            if (wantsFood || wantsWater || wantsHeal) return true;
            reason = def.kind == ItemKind.Drink ? "Susamadın" : "Toksun";
            return false;
        }

        /// <summary>(Sunucu) Yiyecek/icecek etkisini uygular.</summary>
        void ServerConsume(ItemDef def)
        {
            serverFood = Mathf.Min(MaxFood, serverFood + def.food);
            serverWater = Mathf.Min(MaxWater, serverWater + def.water);
            if (def.heal > 0) health.Value = Mathf.Min(MaxHealth, health.Value + def.heal);
            PublishSurvival();
        }

        [Rpc(SendTo.Server)]
        void DebugStarveRpc()
        {
            if (!Application.isEditor) return;   // gercek oyunda calismaz
            serverFood = 3f; serverWater = 3f;
            PublishSurvival();
        }

        /// <summary>(Sunucu) Yeniden dogunca: tok ve susuz degil.</summary>
        void ServerResetSurvival()
        {
            serverFood = MaxFood; serverWater = MaxWater; starveTimer = regenTimer = 0f;
            PublishSurvival();
        }
    }
}

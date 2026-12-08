using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Kodla oyuna katilma (Unity Relay). IP ve port acmakla ugrasmadan internet uzerinden oynamak icin:
    ///  - OYUN KUR: Unity'nin Relay sunucusunda yer ayrilir, 6 harfli bir davet kodu alinir (ekranda + panoda).
    ///  - OYUNA KATIL: kod yazilir, Relay sunucusu uzerinden host'a baglanilir.
    /// Oyun yine sendeki bilgisayarda (host) calisir; Relay sadece arada mesaj tasir. IP ile katilma da hala calisir.
    /// Unity hesabina anonim giris yapilir (her oyuncu icin otomatik, sifre yok).
    /// </summary>
    public partial class NetGame
    {
        /// <summary>Host'un davet kodu (yoksa null).</summary>
        public static string JoinCode { get; private set; }

        static async Task EnsureServices()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // ayni bilgisayarda birden cok pencere (test botlari) ayni hesapla cakismasin: her pencereye ayri anonim profil
                var opt = new InitializationOptions();
                opt.SetProfile("p" + System.Diagnostics.Process.GetCurrentProcess().Id);
                await UnityServices.InitializeAsync(opt);
            }
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>Cok oyunculu oyunu kodla kurar. Sonuc/hata report ile menuye yazilir.</summary>
        public async void HostWithCode(GameMode mode, Action<string> report)
        {
            Offline = false; JoinCode = null;
            try
            {
                report("Davet kodu alınıyor...");
                await EnsureServices();
                var alloc = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
                JoinCode = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
                transport.SetRelayServerData(alloc.ToRelayServerData("dtls"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Relay (host): " + e);
                report("Kod alınamadı: " + Explain(e));
                return;
            }

            Outbreak.SetMode(mode);
            if (NM.StartHost())
            {
                StartServerSystems();
                GUIUtility.systemCopyBuffer = JoinCode;   // WhatsApp'a yapistirmak icin
                Debug.Log("Marmara Forum: davet kodu " + JoinCode);
            }
            else
            {
                Outbreak.SetMode(GameMode.Roam);
                JoinCode = null;
                report("Oyun kurulamadı.");
            }
        }

        /// <summary>Davet koduyla oyuna katilir.</summary>
        public async void JoinWithCode(string code, Action<string> report)
        {
            Offline = false;
            code = (code ?? "").Trim().ToUpperInvariant();
            try
            {
                report("Kod kontrol ediliyor: " + code + " ...");
                await EnsureServices();
                var join = await RelayService.Instance.JoinAllocationAsync(code);
                transport.SetRelayServerData(join.ToRelayServerData("dtls"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Relay (katil): " + e);
                report(e is RelayServiceException r && r.ErrorCode != 403 ? "Kod bulunamadı. Doğru yazdığından ve arkadaşının oyunu açık olduğundan emin ol." : "Bağlanılamadı: " + Explain(e));
                return;
            }

            report("Bağlanılıyor...");
            if (NM.StartClient()) { ListenForMode(); ResourceNodes.ListenClient(); }
            else report("Bağlantı başlatılamadı.");
        }

        /// <summary>Girilen metin IP adresi mi (yoksa davet kodu mu)?</summary>
        public static bool LooksLikeIp(string s)
        {
            s = (s ?? "").Trim();
            return s.Length == 0 || s.Contains(".") || s.Contains(":") || s.Equals("localhost", StringComparison.OrdinalIgnoreCase);
        }

        static string Explain(Exception e)
        {
            string m = e.Message ?? "";
            if (e is RequestFailedException rf && (rf.ErrorCode == 403 || m.Contains("Forbidden")))
                return "Relay servisi bu projede açık değil (Unity Cloud panelinden açılmalı).";
            if (m.Contains("network") || m.Contains("Network") || m.Contains("resolve") || m.Contains("timeout"))
                return "İnternet bağlantını kontrol et.";
            return m.Length > 120 ? m.Substring(0, 120) + "..." : m;
        }
    }
}

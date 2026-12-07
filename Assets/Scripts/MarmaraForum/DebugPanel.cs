using System.Text;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// MARMARA FORUM: OUTBREAK — test paneli (Asama 10). F3 ile acilir/kapanir.
    ///
    /// 2/4/6/9 oyunculu testlerde neye bakacagimizi tek yerde gosterir:
    ///  - FPS ve kare suresi (ortalama + son 1 saniyedeki en kotu kare): takilma var mi?
    ///  - Rol (Host / Istemci), ping: istemcide sunucuya gidip donme suresi; host'ta her oyuncunun pingi.
    ///  - Oyuncular, zombiler, yerdeki esyalar, insa edilen parcalar, araclar: sayilar herkeste ayni mi?
    ///  - Ortak saat, oyun saati, konum, bellek.
    /// Sadece okur, hicbir seyi degistirmez; aga veri gondermez.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        public static bool Visible;

        float fpsAvg, worstMs, worstWindow, windowT;
        GUIStyle style;
        readonly StringBuilder sb = new StringBuilder(1024);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<DebugPanel>()) return;
            var go = new GameObject("DebugPanel");
            DontDestroyOnLoad(go);
            go.AddComponent<DebugPanel>();
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) Visible = !Visible;
            // F9: kendi karakterini test botuna cevir / geri al (editorde komut satiri olmadan botu denemek icin)
            if (kb != null && kb.f9Key.wasPressedThisFrame)
            {
                var bot = FindAnyObjectByType<BotDriver>();
                if (bot) Destroy(bot.gameObject);
                else { var go = new GameObject("TestBot"); DontDestroyOnLoad(go); go.AddComponent<BotDriver>(); }
            }

            // FPS: yumusatilmis ortalama; en kotu kare: son 1 saniyedeki en uzun kare (takilmalari yakalar)
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) fpsAvg = fpsAvg <= 0f ? 1f / dt : Mathf.Lerp(fpsAvg, 1f / dt, 0.05f);
            worstWindow = Mathf.Max(worstWindow, dt * 1000f);
            windowT += dt;
            if (windowT >= 1f) { worstMs = worstWindow; worstWindow = 0f; windowT = 0f; }
        }

        void OnGUI()
        {
            if (!Visible) return;
            style ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 15, alignment = TextAnchor.UpperLeft, richText = true, wordWrap = false,
                padding = new RectOffset(12, 12, 10, 10),
                normal = { textColor = Color.white, background = Tex(new Color(0f, 0f, 0f, 0.72f)) },
            };

            sb.Clear();
            sb.Append("<b><color=#F07A2A>TEST PANELİ</color></b>  <color=#999999>(F3: kapat)</color>\n");
            string fpsCol = fpsAvg >= 55f ? "#7CFC7C" : fpsAvg >= 30f ? "#FFD24A" : "#FF5A4A";
            sb.Append($"FPS: <color={fpsCol}><b>{fpsAvg:0}</b></color>  ({1000f / Mathf.Max(fpsAvg, 1f):0.0} ms, en kötü {worstMs:0} ms)\n");
            sb.Append(BotInput.Active ? "<color=#FFD24A><b>BOT MODU AÇIK</b></color> (F9: kapat)\n" : "<color=#999999>F9: bot modu</color>\n");
            sb.Append($"Ekran: {Screen.width}x{Screen.height}  •  Bellek: {System.GC.GetTotalMemory(false) / (1024 * 1024)} MB\n");

            var nm = NetGame.NM;
            if (NetGame.Online)
            {
                var tr = nm.NetworkConfig.NetworkTransport;
                string role = nm.IsHost ? "Host (sunucu + oyuncu)" : nm.IsServer ? "Sunucu" : "İstemci";
                sb.Append($"\n<b>Ağ</b>: {role}  •  tick {nm.NetworkConfig.TickRate}/sn\n");
                if (!nm.IsServer) sb.Append($"Ping (sunucuya): <b>{Ping(tr.GetCurrentRtt(tr.ServerClientId))}</b>\n");
                sb.Append($"Oyuncular: <b>{NetPlayer.All.Count}/{NetGame.MaxPlayers}</b>\n");
                foreach (var p in NetPlayer.All)
                {
                    if (!p) continue;
                    string me = p.IsOwner ? " <color=#F07A2A>(sen)</color>" : "";
                    string ping = nm.IsServer && p.OwnerClientId != nm.LocalClientId ? "  " + Ping(tr.GetCurrentRtt(p.OwnerClientId)) : "";
                    string state = p.IsDead ? " <color=#FF5A4A>ölü</color>" : $" can {p.Health}";
                    sb.Append($"  • {p.DisplayName}{me}{state}{ping}\n");
                }
            }
            else sb.Append("\n<b>Ağ</b>: çevrimdışı (menü)\n");

            int alive = 0;
            foreach (var z in Zombie.All) if (z && !z.IsDead) alive++;
            sb.Append($"\n<b>Dünya</b>: zombi {alive} (toplam {Zombie.All.Count})  •  eşya {Pickup.All.Count}  •  yapı {Structure.All.Count}\n");
            sb.Append($"Araç {RoadVehicle.All.Count} (otobüs {RouteBus.Buses.Count})\n");
            double clock = NetGame.Clock;
            sb.Append($"Ortak saat: {clock:0.0} sn");
            var pc = PlayerController.Instance;
            if (pc)
            {
                var pos = pc.transform.position;
                sb.Append($"\nKonum: x {pos.x:0} • y {pos.y:0.0} • z {pos.z:0}");
                foreach (var b in RouteBus.Buses) if (b && b.Inside(pos + Vector3.up)) { sb.Append("  <color=#FFD24A>(otobüste)</color>"); break; }
            }

            var content = new GUIContent(sb.ToString());
            Vector2 size = style.CalcSize(content);
            GUI.Box(new Rect(12, 90, size.x, size.y), content, style);
        }

        static string Ping(ulong ms)
        {
            string c = ms < 80 ? "#7CFC7C" : ms < 160 ? "#FFD24A" : "#FF5A4A";
            return $"<color={c}>{ms} ms</color>";
        }

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }
    }
}

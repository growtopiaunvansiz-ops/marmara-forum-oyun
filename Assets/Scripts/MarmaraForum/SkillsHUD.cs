using UnityEngine;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>
    /// Yetenek paneli (Asama 13): K ile acilir/kapanir. Her yetenegin seviyesi, bir sonraki seviyeye ilerleme cubugu,
    /// su anki bonusu ve nasil gelistirilecegi yazar. Oyun akarken acik kalabilir (fareyi almaz).
    /// </summary>
    public class SkillsHUD : MonoBehaviour
    {
        GameObject panel;
        Text title, footer;
        readonly Text[] names = new Text[SkillSet.Count], infos = new Text[SkillSet.Count];
        readonly Image[] fills = new Image[SkillSet.Count];
        bool open;
        const float BarW = 330f;

        // seviye atlama bildirimi: panel kapaliyken de ekranin ustunde 4 sn gorunur
        GameObject banner;
        Text bannerText;
        static float bannerAt = -100f;
        static string bannerMsg = "";
        const float BannerTime = 4f;

        // editorde "Reload Domain" kapali: onceki Play'den kalan bildirim yeni oyunda gorunmesin
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { bannerAt = -100f; bannerMsg = ""; }

        /// <summary>(Sahip) Yetenek seviye atladi: hangi yetenek, neden gelisti, ne kazandin.</summary>
        public static void LevelUp(Skill s, int level, float xp)
        {
            bannerMsg = $"<size=26><color=#F07A2A>{Skills.Name(s).ToUpper(new System.Globalization.CultureInfo("tr-TR"))}  {level}. SEVİYE</color></size>\n"
                      + $"<color=#AAAAAA>{Skills.HowToTrain(s)} gelişti</color>\n"
                      + $"<color=#9FE39F>şimdi: {Skills.Bonus(s, xp)}</color>  <color=#888888>(K: tüm yetenekler)</color>";
            bannerAt = Time.time;
            Sfx.UI(SfxBank.LevelUp, 0.7f);
        }

        void Start()
        {
            bannerAt = -100f;   // yeni oyun: eski bildirim kalmasin
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true;
            cv.sortingOrder = 125;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            // sag ortada koyu bir kutu
            panel = Img(transform, "SkillsPanel", new Vector2(-30, 0), new Vector2(430, 600), new Color(0.03f, 0.04f, 0.06f, 0.86f)).gameObject;
            var pr = (RectTransform)panel.transform;
            pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(1f, 0.5f);
            var p = panel.transform;

            title = Txt(p, new Vector2(20, -16), new Vector2(390, 34), 24, TextAnchor.UpperLeft);
            title.text = "<color=#F07A2A>YETENEKLER</color>  <size=15>(K: kapat)</size>";

            for (int i = 0; i < SkillSet.Count; i++)
            {
                float y = -60f - i * 72f;
                names[i] = Txt(p, new Vector2(20, y), new Vector2(390, 26), 19, TextAnchor.UpperLeft);
                var back = Img(p, "Back", new Vector2(20, y - 28), new Vector2(BarW + 4, 12), new Color(1, 1, 1, 0.12f));
                Top(back.rectTransform);
                fills[i] = Img(p, "Fill", new Vector2(22, y - 30), new Vector2(0, 8), new Color(0.94f, 0.48f, 0.16f));
                Top(fills[i].rectTransform);
                infos[i] = Txt(p, new Vector2(20, y - 42), new Vector2(390, 34), 13, TextAnchor.UpperLeft);
                infos[i].fontStyle = FontStyle.Normal;
            }
            footer = Txt(p, new Vector2(20, -568), new Vector2(390, 26), 13, TextAnchor.UpperLeft);
            footer.fontStyle = FontStyle.Italic;
            panel.SetActive(false);

            // ust ortada seviye atlama bildirimi
            banner = Img(transform, "LevelBanner", Vector2.zero, new Vector2(620, 104), new Color(0.03f, 0.04f, 0.06f, 0.8f)).gameObject;
            var br = (RectTransform)banner.transform;
            br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 1f);
            br.anchoredPosition = new Vector2(0, -70);
            bannerText = Txt(banner.transform, new Vector2(0, -10), new Vector2(620, 90), 17, TextAnchor.UpperCenter);
            var tr = bannerText.rectTransform; tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 1f);
            bannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            banner.SetActive(false);
        }

        void Update()
        {
            var np = NetPlayer.Local;
            if (!np) { Destroy(gameObject); return; }   // oyundan cikildi
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool canToggle = !PlayerController.InMenu && !PlayerController.Paused;
            if (canToggle && kb != null && kb.kKey.wasPressedThisFrame) open = !open;

            float bt = Time.time - bannerAt;
            bool showBanner = canToggle && bt >= 0f && bt < BannerTime;
            if (banner.activeSelf != showBanner) banner.SetActive(showBanner);
            if (showBanner && bannerText.text != bannerMsg) bannerText.text = bannerMsg;
            bool show = open && canToggle;
            if (panel.activeSelf != show) panel.SetActive(show);
            if (!show) return;

            var xp = np.SkillXp;
            for (int i = 0; i < SkillSet.Count; i++)
            {
                var s = (Skill)i;
                float v = xp[s];
                int lvl = Skills.Level(v);
                names[i].text = $"{Skills.Name(s)}  <color=#F07A2A>{lvl}</color><size=14>/{Skills.MaxLevel}</size>";
                fills[i].rectTransform.sizeDelta = new Vector2(BarW * Skills.Progress(v), 8f);
                infos[i].text = $"<color=#9FE39F>{Skills.Bonus(s, v)}</color>\n<color=#AAAAAA>gelişir: {Skills.HowToTrain(s)}</color>";
            }
            footer.text = Outbreak.Enabled
                ? "Öldüğünde her yeteneğin %5'i gider."
                : "Gezinti modunda yetenek gelişmez (bonuslar geçerli).";
        }

        static void Top(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); }

        static Image Img(Transform parent, string name, Vector2 pos, Vector2 size, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return img;
        }

        static Text Txt(Transform parent, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.fontSize = fontSize; t.alignment = align; t.fontStyle = FontStyle.Bold;
            t.color = Color.white; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.GetComponent<Shadow>().effectDistance = new Vector2(1, -1);
            return t;
        }
    }
}

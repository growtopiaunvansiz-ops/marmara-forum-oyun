using UnityEngine;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>
    /// Savas arayuzu (sadece kendi oyuncumuz icin): sol altta can cubugu (ustunde yemek ve su cubuklari), hasar alinca ekran kenarlari kizarir,
    /// olunce "ÖLDÜN" yazisi ve yeniden dogma geri sayimi. Degerleri NetPlayer.Local'dan okur (sunucunun yazdigi can).
    /// </summary>
    public class CombatHUD : MonoBehaviour
    {
        Image barFill, flash, deathShade;
        Text barText, deathText;
        Image foodFill, waterFill; Text foodText, waterText;
        readonly System.Collections.Generic.List<GameObject> survivalBars = new System.Collections.Generic.List<GameObject>();
        float shownFrac = 1f;

        void Start()
        {
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true;
            cv.sortingOrder = 120;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            // hasar flasi: tum ekran, kenarlari koyu kirmizi (ortasi seffaf) -> kendi dokumuz
            flash = Img("HurtFlash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0));
            flash.sprite = VignetteSprite();
            deathShade = Img("DeathShade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.25f, 0, 0, 0));

            // can cubugu: sol alt, yardim satirinin ustu
            var back = Img("HealthBack", Vector2.zero, Vector2.zero, new Vector2(20, 64), new Vector2(320, 26), new Color(0, 0, 0, 0.55f));
            back.rectTransform.pivot = Vector2.zero;
            barFill = Img("HealthFill", Vector2.zero, Vector2.zero, new Vector2(23, 67), new Vector2(314, 20), new Color(0.85f, 0.15f, 0.12f, 0.95f));
            barFill.rectTransform.pivot = Vector2.zero;
            barText = Txt("HealthText", new Vector2(30, 64), new Vector2(300, 26), 18, TextAnchor.MiddleLeft);
            barText.rectTransform.anchorMin = barText.rectTransform.anchorMax = barText.rectTransform.pivot = Vector2.zero;

            // yemek ve su: can cubugunun ustunde yan yana iki ince cubuk
            MakeSmallBar("Food", 20, out foodFill, out foodText);
            MakeSmallBar("Water", 185, out waterFill, out waterText);

            deathText = Txt("DeathText", Vector2.zero, new Vector2(900, 200), 56, TextAnchor.MiddleCenter);
            var dr = deathText.rectTransform; dr.anchorMin = dr.anchorMax = dr.pivot = new Vector2(0.5f, 0.5f);
            deathText.color = new Color(0.95f, 0.2f, 0.15f);
        }

        void Update()
        {
            var np = NetPlayer.Local;
            if (!np) { Destroy(gameObject); return; }   // oyundan cikildi
            bool menu = PlayerController.InMenu;
            barFill.transform.parent.gameObject.SetActive(true);
            foreach (Transform c in transform) c.gameObject.SetActive(!menu);
            if (!Outbreak.Enabled) foreach (var g in survivalBars) g.SetActive(false);   // Gezinti: aclik/susuzluk yok

            float frac = Mathf.Clamp01(np.Health / (float)NetPlayer.MaxHealth);
            shownFrac = Mathf.MoveTowards(shownFrac, frac, Time.deltaTime * 1.5f);
            barFill.rectTransform.sizeDelta = new Vector2(314f * shownFrac, 20f);
            barFill.color = Color.Lerp(new Color(0.95f, 0.1f, 0.08f), new Color(0.3f, 0.85f, 0.35f), frac);
            barText.text = "CAN  " + np.Health;

            SetSmallBar(foodFill, foodText, "YEMEK", np.Food / (float)NetPlayer.MaxFood, new Color(0.95f, 0.65f, 0.2f));
            SetSmallBar(waterFill, waterText, "SU", np.Water / (float)NetPlayer.MaxWater, new Color(0.3f, 0.65f, 0.95f));

            float since = Time.time - np.LastHurt;
            float a = since < 0.6f ? (1f - since / 0.6f) * 0.85f : 0f;
            if (frac < 0.3f && !np.IsDead) a = Mathf.Max(a, 0.25f + 0.15f * Mathf.Sin(Time.time * 5f));   // az can: nabiz gibi atan kizillik
            flash.color = new Color(0.75f, 0.03f, 0.02f, a);

            if (np.IsDead)
            {
                float left = Mathf.Max(0f, np.RespawnAt - Time.time);
                deathText.text = (np.KilledByCar ? "ARABA ÇARPTI\n<size=28>Karşıya ışıkta geç: yayalar yeşilken.</size>\n<size=28>" : "ÖLDÜN\n<size=28>") +Mathf.CeilToInt(left) + (np.SpawnBedId != 0 ? " saniye sonra yatağında doğacaksın</size>" : " saniye sonra girişte doğacaksın</size>");
                deathShade.color = new Color(0.25f, 0f, 0f, Mathf.MoveTowards(deathShade.color.a, 0.55f, Time.deltaTime));
            }
            else
            {
                deathText.text = "";
                deathShade.color = new Color(0.25f, 0f, 0f, 0f);
            }
        }

        void MakeSmallBar(string name, float x, out Image fill, out Text label)
        {
            var back = Img(name + "Back", Vector2.zero, Vector2.zero, new Vector2(x, 96), new Vector2(155, 20), new Color(0, 0, 0, 0.55f));
            back.rectTransform.pivot = Vector2.zero;
            fill = Img(name + "Fill", Vector2.zero, Vector2.zero, new Vector2(x + 2, 98), new Vector2(151, 16), Color.white);
            fill.rectTransform.pivot = Vector2.zero;
            label = Txt(name + "Text", new Vector2(x + 7, 96), new Vector2(145, 20), 14, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.zero;
            survivalBars.Add(back.gameObject); survivalBars.Add(fill.gameObject); survivalBars.Add(label.gameObject);
        }

        static void SetSmallBar(Image fill, Text label, string title, float frac, Color c)
        {
            frac = Mathf.Clamp01(frac);
            fill.rectTransform.sizeDelta = new Vector2(151f * frac, 16f);
            // azalinca kirmiziya doner, cok azsa yanip soner
            var col = frac < 0.25f ? Color.Lerp(new Color(0.9f, 0.15f, 0.1f), c, frac * 4f) : c;
            if (frac < 0.1f) col.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
            fill.color = col;
            label.text = title + "  " + Mathf.RoundToInt(frac * 100f);
        }

        Image Img(string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = aMin; r.anchorMax = aMax; r.anchoredPosition = pos; r.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return img;
        }

        Text Txt(string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchoredPosition = pos; r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.fontSize = fontSize; t.alignment = align; t.fontStyle = FontStyle.Bold;
            t.color = Color.white; t.raycastTarget = false; t.supportRichText = true;
            go.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
            return t;
        }

        /// <summary>Ortasi seffaf, kenarlara dogru koyulasan beyaz doku (rengi Image.color verir).</summary>
        static Sprite VignetteSprite()
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.75f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(d * d * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
        }
    }
}

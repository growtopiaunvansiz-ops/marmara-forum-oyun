using UnityEngine;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>Bir bolge: adi, tehlike seviyesi ve o bolgedeki zombi / ganimet ayarlari.</summary>
    public class DangerZone
    {
        public string name, info;
        public int danger;                 // 1 = sakin, 2 = tehlikeli, 3 = cok tehlikeli
        public float density = 1f;         // zombi sayisi carpani
        public float hpMul = 1f, dmgMul = 1f;   // zombi cani ve vurus gucu carpani
        public float lootChance = 1f;      // ganimet noktasinin dolu olma ihtimali carpani
        public float rareChance;           // ganimetin "bolge ozel" tablodan gelme ihtimali
        public string rareTable;           // LootTables'taki bolge ozel tablo
    }

    /// <summary>
    /// Bolgeler (Asama 16): dunya tehlikesi ve odulu farkli alanlara ayrilir. Ne kadar tehlikeli, o kadar degerli.
    ///   Marmara Park (1)        : us kurulan yer. Az ve zayif zombi, siradan ganimet.
    ///   Caddeler ve otopark (2) : normal.
    ///   AVM ici (3)             : kalabalik ve guclu zombiler; silah, mermi, ilk yardim.
    ///   Depolar ve dere (3)     : parkin otesi; guclu zombiler; bol hurda metal ve civi.
    /// Ayni hesap her bilgisayarda yapilir (sadece konuma bakar), aga bir sey gitmez.
    /// </summary>
    public static class DangerZones
    {
        public static readonly DangerZone Park = new DangerZone
        {
            name = "Marmara Park", danger = 1, info = "üs kurmak için en güvenli yer",
            density = 0.35f, hpMul = 0.8f, dmgMul = 0.6f, lootChance = 0.8f,
        };
        public static readonly DangerZone Street = new DangerZone
        {
            name = "Caddeler ve Otopark", danger = 2, info = "normal zombiler",
        };
        public static readonly DangerZone Mall = new DangerZone
        {
            name = "AVM İçi", danger = 3, info = "kalabalık ve güçlü zombiler • silah, mermi, ilk yardım",
            density = 1.5f, hpMul = 1.6f, dmgMul = 1.3f, lootChance = 1.2f, rareChance = 0.3f, rareTable = "zone_mall",
        };
        public static readonly DangerZone Depot = new DangerZone
        {
            name = "Depolar ve Dere", danger = 3, info = "güçlü zombiler • bol hurda metal ve çivi",
            density = 1.3f, hpMul = 1.6f, dmgMul = 1.3f, lootChance = 1.2f, rareChance = 0.5f, rareTable = "zone_depot",
        };

        // MallGenerator'daki olculer: AVM "stadyum" sekli (L = 45 duz kisim yarisi, R = 30 yuvarlak uc), park ve dere
        const float L = 45f, R = 30f;
        static readonly Rect ParkRect = Rect.MinMaxRect(-210f, 93f, 210f, 255f);
        const float DepotZ = 262f;   // parkin bittigi yer (ZP): otesi dere, depolar

        /// <summary>Bu nokta hangi bolgede?</summary>
        public static DangerZone At(Vector3 p)
        {
            if (InsideMall(p)) return Mall;
            if (p.z > DepotZ) return Depot;
            if (ParkRect.Contains(new Vector2(p.x, p.z))) return Park;
            return Street;
        }

        static bool InsideMall(Vector3 p)
        {
            if (p.z < -2000f) return true;   // AVM ici haritada ayri yerde (z = -2500 civari), kapidan oraya isinlanilir
            if (Mathf.Abs(p.z) > R - 0.5f) return false;
            float dx = Mathf.Abs(p.x) - L;
            return dx <= 0f || dx * dx + p.z * p.z < (R - 0.5f) * (R - 0.5f);
        }

        /// <summary>"●●○" tehlike gostergesi.</summary>
        public static string Stars(DangerZone z) =>
            "<color=#FF6A4A>" + new string('●', z.danger) + "</color><color=#666666>" + new string('○', 3 - z.danger) + "</color>";

        public static string DangerName(DangerZone z) => z.danger switch { 1 => "sakin", 2 => "tehlikeli", _ => "çok tehlikeli" };
    }

    /// <summary>
    /// Bolge gostergesi (sadece kendi oyuncumuz): saatin altinda bulundugun bolge ve tehlikesi; yeni bolgeye girince
    /// ekranin ustunde 3 sn bolge adi ve ne bekledigi yazar. Gezinti modunda sadece ad yazar (tehlike yok).
    /// </summary>
    public class ZoneHUD : MonoBehaviour
    {
        Text line, banner;
        DangerZone current;
        float enteredAt = -100f;
        const float BannerTime = 3.5f;

        void Start()
        {
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true;
            cv.sortingOrder = 110;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            line = Txt(new Vector2(0, -52), new Vector2(600, 26), 17);
            banner = Txt(new Vector2(0, -190), new Vector2(900, 90), 20);
        }

        void Update()
        {
            var np = NetPlayer.Local;
            if (!np) { Destroy(gameObject); return; }
            bool show = !PlayerController.InMenu && !np.IsDead;
            var z = DangerZones.At(np.transform.position);
            if (z != current)
            {
                if (current != null) enteredAt = Time.time;   // ilk dogusta degil, bolge degisince
                current = z;
            }
            bool survival = Outbreak.Enabled;
            line.enabled = show;
            line.text = survival ? $"{z.name}  {DangerZones.Stars(z)}" : $"<color=#CCCCCC>{z.name}</color>";

            float t = Time.time - enteredAt;
            banner.enabled = show && t < BannerTime;
            if (!banner.enabled) return;
            banner.text = survival
                ? $"<size=34>{z.name.ToUpper(new System.Globalization.CultureInfo("tr-TR"))}</size>\n{DangerZones.Stars(z)}  <color=#FFB040>{DangerZones.DangerName(z)}</color>  <color=#CCCCCC>• {z.info}</color>"
                : $"<size=34>{z.name.ToUpper(new System.Globalization.CultureInfo("tr-TR"))}</size>";
            float a = Mathf.Clamp01(Mathf.Min(t * 4f, (BannerTime - t) * 2f));   // yumusak gir/cik
            banner.color = new Color(1, 1, 1, a);
        }

        Text Txt(Vector2 pos, Vector2 size, int fontSize)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.fontSize = fontSize; t.alignment = TextAnchor.UpperCenter; t.fontStyle = FontStyle.Bold;
            t.color = Color.white; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.GetComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}

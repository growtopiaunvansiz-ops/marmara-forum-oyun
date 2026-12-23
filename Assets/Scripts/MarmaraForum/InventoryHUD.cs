using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MarmaraForum
{
    /// <summary>
    /// Envanter arayuzu (sadece kendi oyuncumuz): alt ortada 5 hizli yuva, sag altta mermi sayaci, ortada
    /// "[E] ... al" ipucu ve kisa mesajlar. TAB ile 20 yuvali envanter ekrani acilir:
    ///   Sol tik: yuvayi sec, sonra baska yuvaya tikla = tasi / yer degistir / birlestir
    ///   Sag tik: kullan (yiyecek, icecek, ilk yardim)   •   G (fare yuvanin ustundeyken): yere at
    /// Tum islemler sunucuya istek olarak gider; ekran sadece NetPlayer.Local'daki (sunucunun yazdigi) listeyi gosterir.
    /// </summary>
    public class InventoryHUD : MonoBehaviour
    {
        static InventoryHUD instance;

        InventorySlotView[] hotbar = new InventorySlotView[NetPlayer.HotbarSlots];
        InventorySlotView[] grid = new InventorySlotView[NetPlayer.Slots];
        GameObject panel;
        Text prompt, ammo, toast, heldName, build, fuel;
        // uretim paneli (Asama 15): envanterin saginda, sadece Hayatta kalma modunda
        GameObject craftPanel;
        Text craftHeader;
        Text[] craftName, craftCost;
        Button[] craftBtn;
        Text[] craftBtnText;
        int picked = -1;
        internal int hover = -1;

        static readonly Color SlotBg = new Color(0.05f, 0.06f, 0.08f, 0.62f);
        static readonly Color SlotSel = new Color(0.95f, 0.55f, 0.15f, 0.85f);

        public static void Toggle() { if (instance) instance.SetOpen(!PlayerController.UIOpen); }

        void Start()
        {
            instance = this;
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true;
            cv.sortingOrder = 130;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // menu kapaninca onun EventSystem'i de kapanir: envanter tiklamalari icin kendi EventSystem'imiz
            if (!FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include))   // normalde menu kalici bir tane kurmustur
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            // hizli yuvalar: alt orta
            for (int i = 0; i < hotbar.Length; i++)
                hotbar[i] = MakeSlot(transform, new Vector2(0.5f, 0f), new Vector2((i - 2) * 76f, 92f), 68f, -1, (i + 1).ToString());
            heldName = Txt(transform, new Vector2(0.5f, 0f), new Vector2(0, 140), new Vector2(500, 30), 20, TextAnchor.MiddleCenter);

            prompt = Txt(transform, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(700, 40), 24, TextAnchor.MiddleCenter);
            toast = Txt(transform, new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(700, 36), 20, TextAnchor.MiddleCenter);
            toast.color = new Color(1f, 0.85f, 0.5f);
            ammo = Txt(transform, new Vector2(1f, 0f), new Vector2(-30, 70), new Vector2(300, 60), 40, TextAnchor.LowerRight);
            // arabadayken sag alt kosede benzin gostergesi
            fuel = Txt(transform, new Vector2(1f, 0f), new Vector2(-30, 40), new Vector2(420, 90), 26, TextAnchor.LowerRight);
            // insa modu paneli: sag ortada parca listesi ve maliyetler
            build = Txt(transform, new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(380, 300), 19, TextAnchor.MiddleRight);

            // envanter ekrani (TAB)
            panel = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(transform, false);
            var pr = (RectTransform)panel.transform;
            pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(470, 470);
            panel.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.88f);
            Txt(panel.transform, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(440, 36), 26, TextAnchor.MiddleCenter).text = "ENVANTER";
            for (int i = 0; i < grid.Length; i++)
                grid[i] = MakeSlot(panel.transform, new Vector2(0.5f, 1f), new Vector2((i % 5 - 2) * 84f, -95f - (i / 5) * 84f - (i >= 5 ? 14f : 0f)), 76f, i, i < 5 ? (i + 1).ToString() : "");
            var help = Txt(panel.transform, new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(450, 50), 15, TextAnchor.MiddleCenter);
            help.text = "Sol tık: seç, sonra başka yuvaya tıkla = taşı  •  Sağ tık: kullan\nFare yuvanın üstündeyken G: yere at  •  TAB/ESC: kapat";
            help.color = new Color(1, 1, 1, 0.7f);
            panel.SetActive(false);
            BuildCraftPanel();
        }

        /// <summary>Uretim paneli: her tarif icin isim, aciklama, malzeme ve YAP dugmesi.</summary>
        void BuildCraftPanel()
        {
            craftPanel = new GameObject("CraftPanel", typeof(RectTransform), typeof(Image));
            craftPanel.transform.SetParent(transform, false);
            var cr = (RectTransform)craftPanel.transform;
            cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = new Vector2(250, 0);
            cr.sizeDelta = new Vector2(480, 100f + CraftingDB.All.Length * 112f);   // tarif sayisina gore uzar
            craftPanel.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.88f);
            var p = craftPanel.transform;
            Txt(p, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(440, 36), 26, TextAnchor.MiddleCenter).text = "ÜRETİM";
            craftHeader = Txt(p, new Vector2(0.5f, 1f), new Vector2(0, -62), new Vector2(450, 24), 14, TextAnchor.MiddleCenter);

            int n = CraftingDB.All.Length;
            craftName = new Text[n]; craftCost = new Text[n]; craftBtn = new Button[n]; craftBtnText = new Text[n];
            for (int i = 0; i < n; i++)
            {
                var r = CraftingDB.All[i];
                var def = ItemDB.Get(r.result);
                float y = -92f - i * 112f;
                var row = new GameObject("Row" + i, typeof(RectTransform), typeof(Image));
                row.transform.SetParent(p, false);
                var rr = (RectTransform)row.transform;
                rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(0.5f, 1f);
                rr.anchoredPosition = new Vector2(0, y); rr.sizeDelta = new Vector2(450, 104);
                var rimg = row.GetComponent<Image>(); rimg.color = new Color(1, 1, 1, 0.05f); rimg.raycastTarget = false;

                craftName[i] = Txt(row.transform, new Vector2(0f, 1f), new Vector2(14, -10), new Vector2(300, 26), 21, TextAnchor.UpperLeft);
                craftName[i].text = def?.name ?? "";
                var info = Txt(row.transform, new Vector2(0f, 1f), new Vector2(14, -38), new Vector2(310, 20), 13, TextAnchor.UpperLeft);
                info.text = $"<color=#CCCCCC>{def?.info}</color>"; info.fontStyle = FontStyle.Normal;
                craftCost[i] = Txt(row.transform, new Vector2(0f, 1f), new Vector2(14, -62), new Vector2(320, 36), 13, TextAnchor.UpperLeft);
                craftCost[i].horizontalOverflow = HorizontalWrapMode.Wrap;

                // YAP dugmesi
                var bgo = new GameObject("Craft", typeof(RectTransform), typeof(Image), typeof(Button));
                bgo.transform.SetParent(row.transform, false);
                var br = (RectTransform)bgo.transform;
                br.anchorMin = br.anchorMax = br.pivot = new Vector2(1f, 0.5f);
                br.anchoredPosition = new Vector2(-14, 0); br.sizeDelta = new Vector2(96, 44);
                bgo.GetComponent<Image>().color = new Color(0.94f, 0.48f, 0.16f);
                var btn = bgo.GetComponent<Button>();
                var colors = btn.colors; colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.8f); btn.colors = colors;
                int idx = i;
                btn.onClick.AddListener(() => { var np = NetPlayer.Local; if (np) { np.RequestCraft(idx); Sfx.UI(SfxBank.Click); } });
                craftBtn[i] = btn;
                craftBtnText[i] = Txt(bgo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 44), 18, TextAnchor.MiddleCenter);
                craftBtnText[i].text = "YAP";
            }
            craftPanel.SetActive(false);
        }

        void UpdateCraftPanel(NetPlayer np)
        {
            bool show = PlayerController.UIOpen && Outbreak.Enabled;
            if (craftPanel.activeSelf != show) craftPanel.SetActive(show);
            ((RectTransform)panel.transform).anchoredPosition = new Vector2(show ? -250f : 0f, 0f);
            if (!show) return;
            bool bench = CraftingDB.NearBench(np.transform.position), fire = CraftingDB.NearFire(np.transform.position);
            craftHeader.text = (bench ? "<color=#9FE39F>Tezgâh yanında</color>" : "<color=#FFB040>Tezgâh uzakta</color> <color=#AAAAAA>(B → 6)</color>")
                + "   •   " + (fire ? "<color=#9FE39F>Ateş yanında</color>" : "<color=#FFB040>Ateş uzakta</color> <color=#AAAAAA>(B → 8)</color>");
            for (int i = 0; i < craftBtn.Length; i++)
            {
                var r = CraftingDB.All[i];
                bool can = np.CanCraft(r, out _);
                craftCost[i].text = CraftingDB.CostText(r, np) + (r.bench ? "  <color=#888888>• tezgâh</color>" : "") + (r.fire ? "  <color=#888888>• ateş</color>" : "");
                if (craftBtn[i].interactable != can) craftBtn[i].interactable = can;
                craftBtnText[i].color = can ? Color.white : new Color(1, 1, 1, 0.45f);
            }
        }

        void SetOpen(bool open)
        {
            PlayerController.UIOpen = open;
            panel.SetActive(open);
            picked = -1;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            PlayerController.UIOpen = false;
        }

        void Update()
        {
            var np = NetPlayer.Local;
            if (!np) { Destroy(gameObject); return; }
            bool menu = PlayerController.InMenu, dead = np.IsDead;
            if ((menu || dead) && PlayerController.UIOpen) SetOpen(false);
            var kb = Keyboard.current;
            if (PlayerController.UIOpen && kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) { SetOpen(false); PlayerController.EscUsedFrame = Time.frameCount; }
                if (kb.gKey.wasPressedThisFrame && hover >= 0) np.RequestDrop(hover);
            }

            foreach (Transform c in transform) if (c.name != "EventSystem") c.gameObject.SetActive(!menu);
            if (menu) return;
            panel.SetActive(PlayerController.UIOpen);
            UpdateCraftPanel(np);

            for (int i = 0; i < hotbar.Length; i++) Fill(hotbar[i], np.Slot(i), i == np.SelectedSlot);
            if (PlayerController.UIOpen)
                for (int i = 0; i < grid.Length; i++) Fill(grid[i], np.Slot(i), i == picked);

            if (np.DrivingCar && !dead)
            {
                float f = np.DrivingCar.Fuel;
                string col = f <= 0.15f ? "#FF5040" : f <= 0.35f ? "#FFB040" : "#70E070";
                int n = Mathf.CeilToInt(f * 10f - 0.001f);
                fuel.text = $"<size=20><color=#DDDDDD>BENZİN</color></size>  <color={col}>%{Mathf.RoundToInt(f * 100f)}</color>\n"
                          + $"<color={col}>{new string('|', n * 3)}</color><color=#444444>{new string('|', (10 - n) * 3)}</color>";
            }
            else fuel.text = "";

            var held = np.Held; var def = ItemDB.Get(held.Item);
            heldName.text = held.IsEmpty ? "" : def?.name ?? "";
            if (def != null && def.kind == ItemKind.Gun)
            {
                int reserve = 0;
                for (int i = 0; i < np.InventoryCount; i++) if (np.Slot(i).Item == def.ammo) reserve += np.Slot(i).count;
                ammo.text = Time.time < np.ReloadUntil ? "<size=24>şarjör...</size>" : $"{held.ammo}<size=24> / {reserve}</size>";
            }
            else ammo.text = "";

            var t = np.LookTarget;
            var ls = np.LookStructure;
            if (np.Building && !dead)
            {
                prompt.text = np.GhostValid ? "" : $"<color=#FF6050>{np.GhostReason}</color>";
                build.text = BuildPanel(np, ls);
            }
            else
            {
                build.text = "";
                var rp = PlayerController.Instance;
                prompt.text = dead || np.DrivingCar ? ""
                    : rp && rp.RiddenHorse ? $"<b>{rp.RiddenHorse.Info.name}</b>   {Gauge("Güç", rp.RiddenHorse.Stamina)}{(rp.RiddenHorse.Exhausted ? "  <color=#FF5040>yorgun</color>" : "")}\n<color=#AAAAAA>W: ilerle  •  Shift: dörtnala  •  A/D: dön  •  V: kamera  •  E: in</color>"
                    : rp && rp.Sitting ? "<color=#AAAAAA>E: kalk  •  V: kamera</color>"
                    : rp && rp.DrivenTruck ? "<color=#AAAAAA>W: gaz  •  S: fren/geri  •  A/D: direksiyon  •  Space: el freni  •  V: kamera  •  E: in</color>"
                    : np.LookTruck ? "<color=#FFB040>[E]</color> Tıra bin"
                    : np.LookHorse ? $"<color=#FFB040>[E]</color> Ata bin   <color=#CCCCCC>{np.LookHorse.Info.name} ({np.LookHorse.Info.coatName})</color>"
                    : np.FuelCar ? (np.FuelCar.Fuel >= 1f ? "<color=#AAAAAA>Depo dolu</color>" : $"<color=#FFB040>[E basılı tut]</color> Benzin doldur   {FuelGauge(np.FuelCar.Fuel)}")
                    : t ? $"<color=#FFB040>[E]</color> {t.Label} al"
                    : ls && ls.IsDoor ? $"<color=#FFB040>[E]</color> Kapıyı {(ls.IsOpen ? "kapat" : "aç")}"
                    : ls && ls.Kind == PieceId.Bed ? BedPrompt(np, ls)
                    : ls && ls.Kind == PieceId.Campfire && Outbreak.Enabled ? "<color=#AAAAAA>Kamp ateşi: yanında dur = dinlen, TAB = yemek pişir</color>"
                    : np.LookNode != null ? NodePrompt(np)
                    : np.LookCar ? "<color=#FFB040>[E]</color> Arabayı çal (şoförü indir)"
                    : np.LookBench ? "<color=#FFB040>[E]</color> Banka otur" : "";
            }
            toast.text = Time.time - np.ToastTime < 2f ? np.Toast : "";
        }

        /// <summary>Benzin gostergesi: 10 cubuk + yuzde; azken kirmizi.</summary>
        static string FuelGauge(float f) => Gauge("Benzin", f);
        static string Gauge(string label, float f)
        {
            int n = Mathf.CeilToInt(f * 10f - 0.001f);
            string col = f <= 0.15f ? "#FF5040" : f <= 0.35f ? "#FFB040" : "#70E070";
            return $"<color=#CCCCCC>{label}</color> <color={col}>{new string('|', n * 2)}</color><color=#555555>{new string('|', (10 - n) * 2)}</color> <color={col}>%{Mathf.RoundToInt(f * 100f)}</color>";
        }

        static string BedPrompt(NetPlayer np, Structure bed)
        {
            if (np.Sleeping) return "";
            if (!np.IsMyBed(bed)) return "<color=#FFB040>[E]</color> Doğma noktası yap";
            return WorldClock.IsNight ? "<color=#FFB040>[E]</color> Uyu (herkes yatınca sabah olur)" : "<color=#AAAAAA>Senin yatağın (geceleyin E: uyu)</color>";
        }

        /// <summary>Agaca/hurdaya bakarken: sol tikla ne olur? Sopa yumruktan 2 kat hizli.</summary>
        static string NodePrompt(NetPlayer np)
        {
            bool tree = np.LookNode.kind == NodeKind.Tree;
            var def = ItemDB.Get(np.HeldItem);
            var k = def?.kind ?? ItemKind.None;
            if (k == ItemKind.Gun || k == ItemKind.Food || k == ItemKind.Drink || k == ItemKind.Heal) return "";   // elde silah/yemek varken ipucu yok
            string what = tree ? "Ağacı kes (tahta)" : "Hurdayı sök (metal, çivi)";
            var best = tree ? ItemId.Axe : ItemId.Crowbar;
            string tip = np.HeldItem == best ? "" : $"  <size=18><color=#AAAAAA>{ItemDB.Name(best).ToLower(new System.Globalization.CultureInfo("tr-TR"))} ile 3 kat hızlı</color></size>";
            return $"<color=#FFB040>[Sol tık]</color> {what}{tip}";
        }

        void Fill(InventorySlotView v, ItemStack s, bool selected)
        {
            v.bg.color = selected ? SlotSel : SlotBg;
            var def = ItemDB.Get(s.Item);
            if (s.IsEmpty || def == null) { v.icon.enabled = false; v.label.text = ""; v.count.text = ""; return; }
            v.icon.enabled = true; v.icon.color = def.color;
            v.label.text = Short(def.name);
            v.count.text = def.kind == ItemKind.Gun ? s.ammo + "/" + def.magazine : s.count > 1 ? "x" + s.count : "";
        }

        static string BuildPanel(NetPlayer np, Structure look)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<size=24>İNŞA MODU</size>\n");
            int wood = np.ItemCount(ItemId.Wood), nails = np.ItemCount(ItemId.Nails);
            var pieces = BuildDB.Pieces;
            for (int i = 0; i < pieces.Length; i++)
            {
                var p = pieces[i];
                np.BuildCost(p, out int cw, out int cn);   // Insa yetenegi indirimi dahil
                bool sel = p.id == np.BuildPiece, can = wood >= cw && nails >= cn;
                string col = sel ? "#FFB040" : can ? "#FFFFFF" : "#999999";
                string cost = Outbreak.Enabled ? $"{cw} tahta + {cn} çivi" : "ücretsiz";
                sb.Append($"<color={col}>{(sel ? "> " : "")}{i + 1}. {p.name}   <size=15>{cost}</size></color>\n");
            }
            if (Outbreak.Enabled) sb.Append($"\n<size=17>Sende: {wood} tahta, {nails} çivi</size>\n");
            else sb.Append("\n<size=17>Gezinti modu: inşa ücretsiz</size>\n");
            if (look && look.Def != null) sb.Append($"<size=17>{look.Def.name}: {look.Hp}/{look.Def.hp} can  •  sağ tık: sök</size>\n");
            sb.Append("<size=15><color=#CCCCCC>Sol tık: kur  •  R: döndür  •  B: çık</color></size>");
            return sb.ToString();
        }

        static string Short(string n) => n.Length <= 11 ? n : n.Substring(0, 10) + ".";

        // ------------------------------------------------------------------ yuva tiklamalari (envanter ekrani)

        internal void OnSlotClick(int i, PointerEventData.InputButton button)
        {
            var np = NetPlayer.Local;
            if (!np || i < 0) return;
            if (button == PointerEventData.InputButton.Right) { np.RequestUse(i); return; }
            if (button != PointerEventData.InputButton.Left) return;
            if (picked < 0) { if (!np.Slot(i).IsEmpty) picked = i; }
            else { np.RequestMove(picked, i); picked = -1; }
        }

        // ------------------------------------------------------------------ yardimcilar

        InventorySlotView MakeSlot(Transform parent, Vector2 anchor, Vector2 pos, float size, int index, string key)
        {
            var go = new GameObject("Slot" + index, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
            var v = go.AddComponent<InventorySlotView>();
            v.bg = go.GetComponent<Image>(); v.bg.color = SlotBg; v.bg.raycastTarget = index >= 0;
            v.index = index; v.hud = this;

            var ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            ic.transform.SetParent(go.transform, false);
            var ir = (RectTransform)ic.transform;
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.62f); ir.sizeDelta = new Vector2(size * 0.42f, size * 0.42f);
            v.icon = ic.GetComponent<Image>(); v.icon.raycastTarget = false;

            v.label = Txt(go.transform, new Vector2(0.5f, 0f), new Vector2(0, 11), new Vector2(size, 18), 11, TextAnchor.MiddleCenter);
            v.count = Txt(go.transform, new Vector2(1f, 1f), new Vector2(-4, -3), new Vector2(size, 18), 13, TextAnchor.UpperRight);
            var k = Txt(go.transform, new Vector2(0f, 1f), new Vector2(4, -3), new Vector2(20, 18), 12, TextAnchor.UpperLeft);
            k.text = key; k.color = new Color(1, 1, 1, 0.5f);
            return v;
        }

        static Text Txt(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(anchor.x == 0.5f ? 0.5f : anchor.x, anchor.y == 0.5f ? 0.5f : anchor.y);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.fontSize = fontSize; t.alignment = align; t.fontStyle = FontStyle.Bold;
            t.color = Color.white; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.GetComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }

    /// <summary>Envanter yuvasi: tiklama ve fare ustune gelme olaylarini InventoryHUD'a iletir.</summary>
    public class InventorySlotView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Image bg, icon; public Text label, count; public int index; public InventoryHUD hud;
        public void OnPointerClick(PointerEventData e) => hud.OnSlotClick(index, e.button);
        public void OnPointerEnter(PointerEventData e) { if (index >= 0) hud.hover = index; }
        public void OnPointerExit(PointerEventData e) { if (hud.hover == index) hud.hover = -1; }
    }
}

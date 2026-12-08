using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Insa edilebilen parcalar (Asama 8).</summary>
    public enum PieceId : byte { None, Wall, Door, Barricade, Platform, Ramp, Workbench, Bed, Campfire }   // yenileri sona ekleyin (aga gider)

    public class PieceDef
    {
        public PieceId id; public string name;
        public int wood, nails, hp;
        /// <summary>Kapladigi alan: genislik (x), yukseklik (y), derinlik (z). Parca +Z'ye bakar, merkezi zeminde.</summary>
        public Vector3 size;
    }

    public static class BuildDB
    {
        public static readonly PieceDef[] Pieces =
        {
            new PieceDef { id = PieceId.Wall,      name = "Duvar",    wood = 4, nails = 6,  hp = 400, size = new Vector3(3f, 2.6f, 0.25f) },
            new PieceDef { id = PieceId.Door,      name = "Kapı",     wood = 5, nails = 8,  hp = 300, size = new Vector3(3f, 2.6f, 0.25f) },
            new PieceDef { id = PieceId.Barricade, name = "Barikat",  wood = 2, nails = 3,  hp = 200, size = new Vector3(3f, 1.1f, 0.6f) },
            new PieceDef { id = PieceId.Platform,  name = "Platform", wood = 6, nails = 10, hp = 350, size = new Vector3(3f, 1.2f, 3f) },
            new PieceDef { id = PieceId.Ramp,      name = "Rampa",    wood = 4, nails = 6,  hp = 250, size = new Vector3(3f, 1.2f, 3f) },
            new PieceDef { id = PieceId.Workbench, name = "Çalışma Tezgâhı", wood = 8, nails = 6, hp = 300, size = new Vector3(2.4f, 1.0f, 1.1f) },   // Asama 15: yaninda alet yapilir
            new PieceDef { id = PieceId.Bed,       name = "Yatak",     wood = 6, nails = 4, hp = 200, size = new Vector3(1.2f, 0.7f, 2.2f) },   // Asama 18: dogma noktasi, gece uyku
            new PieceDef { id = PieceId.Campfire,  name = "Kamp Ateşi", wood = 5, nails = 0, hp = 150, size = new Vector3(1.4f, 0.6f, 1.4f) },  // Asama 18: isik, dinlenme, yemek pisirme
        };

        public static PieceDef Get(PieceId id)
        {
            foreach (var p in Pieces) if (p.id == id) return p;
            return null;
        }
    }

    /// <summary>
    /// Insa kurallari. Ayni kontrolu hem oyuncunun bilgisayari (hayalet parcayi yesil/kirmizi gostermek icin) hem de
    /// SUNUCU (asil karar) yapar; sunucu oyuncunun soyledigine guvenmez, zemini ve yeri kendisi tekrar olcer.
    /// </summary>
    public static class BuildRules
    {
        public const float Grid = 1.5f;            // 3 m'lik parcalar 1.5 m izgaraya oturur: uc uca ve koselerde duzgun birlesir
        public const float Reach = 7f;             // en fazla bu kadar uzaga insa edilebilir
        public const int MaxStructures = 400;      // sunucudaki toplam parca siniri (performans)
        public const int GhostLayer = 2;           // "Ignore Raycast": hayalet parca kendi kontrolune takilmasin
        /// <summary>Parkin ic alani (cadde tarafindaki citin icinden, NavMesh bolgesinin sinirina kadar).</summary>
        public static readonly Rect Park = Rect.MinMaxRect(-210f, 93f, 210f, 255f);
        /// <summary>Yol asfalti (MallGenerator doldurur): arabalarin gectigi yere insa edilmez.</summary>
        public static Material RoadMaterial;

        public static Quaternion Rotation(int steps) => Quaternion.Euler(0, (steps & 3) * 90f, 0);

        /// <summary>Nisan noktasini izgaraya oturtur ve altindaki zemini bulur. Zemin yoksa false.</summary>
        public static bool Snap(Vector3 aim, out Vector3 pos)
        {
            pos = new Vector3(Mathf.Round(aim.x / Grid) * Grid, aim.y, Mathf.Round(aim.z / Grid) * Grid);
            if (!Ground(pos, out float y)) return false;
            pos.y = y;
            return true;
        }

        /// <summary>Noktanin altindaki (veya hemen ustundeki) duz zemin; insa edilmis parcalar zemin sayilmaz.</summary>
        public static bool Ground(Vector3 p, out float y) => Ground(p, out y, out _);

        /// <summary>Zemin + zeminin carpisma kutusu (yol mu, cimen mi anlamak icin).</summary>
        public static bool Ground(Vector3 p, out float y, out Collider ground)
        {
            y = p.y; ground = null;
            var hits = Physics.RaycastAll(p + Vector3.up * 2f, Vector3.down, 4.5f, ~(1 << GhostLayer), QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool found = false;
            foreach (var h in hits)
            {
                if (h.normal.y < 0.8f || h.collider is CharacterController || h.collider.GetComponentInParent<Structure>()) continue;
                if (h.collider.GetComponentInParent<Zombie>()) continue;
                float d = Mathf.Abs(h.point.y - p.y);
                if (d < best) { best = d; y = h.point.y; found = true; ground = h.collider; }
            }
            return found;
        }

        /// <summary>Nokta araba yolunun (asfalt) uzerinde mi?</summary>
        public static bool OnRoad(Vector3 pos)
        {
            if (!RoadMaterial || !Ground(pos, out _, out var g) || !g) return false;
            var r = g.GetComponent<Renderer>();
            return r && r.sharedMaterial == RoadMaterial;
        }

        /// <summary>Bu parca buraya konabilir mi? (bolge, mesafe, malzeme, bos yer)</summary>
        public static bool Check(PieceDef def, Vector3 pos, Quaternion rot, NetPlayer by, out string reason)
        {
            reason = null;
            if (def == null) { reason = "Geçersiz parça"; return false; }
            // her yere insa edilebilir (park en guvenli yer); sadece AVM'nin ici ve araba yollari yasak
            if (DangerZones.At(pos) == DangerZones.Mall) { reason = "AVM'nin içine inşa edilemez"; return false; }
            if (OnRoad(pos)) { reason = "Yola inşa edilemez (arabalar geçiyor)"; return false; }
            if (by)
            {
                Vector3 d = pos - by.transform.position;
                if (new Vector2(d.x, d.z).magnitude > Reach + 1.5f || Mathf.Abs(d.y) > 3f) { reason = "Çok uzak"; return false; }
                by.BuildCost(def, out int wood, out int nails);   // Insa yetenegi indirimi; Gezintide ucretsiz
                if (by.ItemCount(ItemId.Wood) < wood || by.ItemCount(ItemId.Nails) < nails)
                { reason = $"Malzeme yetmiyor ({wood} tahta + {nails} çivi gerekli)"; return false; }
            }
            if (Structure.All.Count >= MaxStructures) { reason = "Yapı sınırına ulaşıldı"; return false; }

            // bos yer: parcanin hacmi (kenarlardan biraz iceride, zeminin biraz ustunde) bir seye degiyor mu?
            Vector3 half = new Vector3(def.size.x / 2 - 0.15f, def.size.y / 2 - 0.1f, Mathf.Max(0.05f, def.size.z / 2 - 0.15f));
            Vector3 center = pos + rot * new Vector3(0, def.size.y / 2 + 0.12f, 0);
            foreach (var c in Physics.OverlapBox(center, half, rot, ~(1 << GhostLayer), QueryTriggerInteraction.Ignore))
            {
                if (c.GetComponentInParent<Zombie>()) { reason = "Zombi var"; return false; }
                if (c is CharacterController) continue;   // oyuncular asagida ayrica kontrol ediliyor
                reason = c.GetComponentInParent<Structure>() ? "Başka bir yapıyla çakışıyor" : "Burası dolu";
                return false;
            }
            // oyuncunun icine insa edilmesin (sunucuda uzak oyuncularin carpisma kutusu yok, konumla bakilir)
            foreach (var p in NetPlayer.All)
            {
                if (!p || p.IsDead) continue;
                Vector3 l = Quaternion.Inverse(rot) * (p.transform.position - pos);
                if (Mathf.Abs(l.x) < def.size.x / 2 + 0.35f && Mathf.Abs(l.z) < def.size.z / 2 + 0.35f && l.y > -1f && l.y < def.size.y)
                { reason = "Bir oyuncu duruyor"; return false; }
            }
            return true;
        }
    }

    /// <summary>
    /// Parcalarin gorunusu (ilkel kutulardan tahta yapilar) ve carpisma kutulari. Hem gercek yapi hem de yari saydam
    /// "hayalet" onizleme bununla cizilir (hayalette carpisma kutusu yok, tek renk saydam malzeme).
    /// </summary>
    public static class StructureModel
    {
        static Material plank, plankDark, post, metal;

        /// <summary>Parcayi root altina kurar. Kapi kanadi (dondurulen parca) varsa leaf'e verilir.</summary>
        public static void Build(PieceId id, Transform root, Material ghost, out Transform leaf)
        {
            if (!plank) plank = B.Lit(new Color(0.62f, 0.45f, 0.28f), 0.15f);
            if (!plankDark) plankDark = B.Lit(new Color(0.5f, 0.35f, 0.21f), 0.15f);
            if (!post) post = B.Lit(new Color(0.4f, 0.28f, 0.17f), 0.15f);
            if (!metal) metal = B.Lit(new Color(0.25f, 0.25f, 0.27f), 0.5f, 0.6f);
            bool real = ghost == null;
            Material M(Material m) => real ? m : ghost;
            leaf = null;

            switch (id)
            {
                case PieceId.Wall:
                    // yatay tahtalar + iki dikme + capraz destek
                    for (int i = 0; i < 5; i++)
                        Vis(root, new Vector3(0, 0.27f + i * 0.52f, 0), new Vector3(2.96f, 0.48f, 0.08f), M(i % 2 == 0 ? plank : plankDark));
                    foreach (int s in new[] { -1, 1 })
                        Vis(root, new Vector3(s * 1.38f, 1.3f, 0.09f), new Vector3(0.16f, 2.6f, 0.12f), M(post));
                    Vis(root, new Vector3(0, 1.3f, 0.09f), new Vector3(0.12f, 3.1f, 0.06f), M(post), Quaternion.Euler(0, 0, 50f));
                    if (real) Col(root, new Vector3(0, 1.3f, 0), new Vector3(3f, 2.6f, 0.25f));
                    break;

                case PieceId.Door:
                    // iki yan duvar parcasi + ust kiris; ortada 1.2 m genisliginde, mentese ile donen kanat
                    foreach (int s in new[] { -1, 1 })
                    {
                        for (int i = 0; i < 5; i++)
                            Vis(root, new Vector3(s * 1.05f, 0.27f + i * 0.52f, 0), new Vector3(0.88f, 0.48f, 0.08f), M(i % 2 == 0 ? plank : plankDark));
                        Vis(root, new Vector3(s * 0.62f, 1.3f, 0.09f), new Vector3(0.14f, 2.6f, 0.12f), M(post));
                        Vis(root, new Vector3(s * 1.4f, 1.3f, 0.09f), new Vector3(0.14f, 2.6f, 0.12f), M(post));
                        if (real) Col(root, new Vector3(s * 1.05f, 1.3f, 0), new Vector3(0.9f, 2.6f, 0.25f));
                    }
                    Vis(root, new Vector3(0, 2.42f, 0), new Vector3(1.2f, 0.36f, 0.1f), M(plankDark));
                    if (real) Col(root, new Vector3(0, 2.42f, 0), new Vector3(1.2f, 0.36f, 0.25f));
                    leaf = new GameObject("DoorLeaf").transform;
                    leaf.SetParent(root, false);
                    leaf.localPosition = new Vector3(-0.58f, 0, 0);   // mentese sol kenarda
                    for (int i = 0; i < 4; i++)
                        Vis(leaf, new Vector3(0.58f - 0.42f + i * 0.28f, 1.1f, 0), new Vector3(0.26f, 2.18f, 0.07f), M(i % 2 == 0 ? plank : plankDark));
                    foreach (float y in new[] { 0.45f, 1.75f })
                        Vis(leaf, new Vector3(0.58f, y, 0.06f), new Vector3(1.12f, 0.14f, 0.05f), M(post));
                    Vis(leaf, new Vector3(1.0f, 1.1f, 0.1f), new Vector3(0.05f, 0.18f, 0.05f), M(metal));   // kulp
                    if (real) Col(leaf, new Vector3(0.58f, 1.1f, 0), new Vector3(1.16f, 2.2f, 0.2f));
                    break;

                case PieceId.Barricade:
                    // capraz cakili tahtalar (X), ustte yatay tahta, uclari sivri kazik
                    foreach (int s in new[] { -1, 1 })
                    {
                        Vis(root, new Vector3(s * 0.75f, 0.55f, 0.12f), new Vector3(0.18f, 1.6f, 0.08f), M(plank), Quaternion.Euler(0, 0, 40f));
                        Vis(root, new Vector3(s * 0.75f, 0.55f, -0.12f), new Vector3(0.18f, 1.6f, 0.08f), M(plankDark), Quaternion.Euler(0, 0, -40f));
                    }
                    Vis(root, new Vector3(0, 0.95f, 0), new Vector3(3f, 0.2f, 0.12f), M(plank));
                    Vis(root, new Vector3(0, 0.35f, 0), new Vector3(3f, 0.2f, 0.12f), M(plankDark));
                    for (int i = 0; i < 4; i++)
                        Vis(root, new Vector3(-1.2f + i * 0.8f, 0.75f, 0.25f), new Vector3(0.07f, 0.07f, 0.7f), M(post), Quaternion.Euler(-35f, 0, 0));
                    if (real) Col(root, new Vector3(0, 0.55f, 0), new Vector3(3f, 1.1f, 0.6f));
                    break;

                case PieceId.Platform:
                    // 1.2 m yuksekte 3x3 tahta zemin, 4 dikme ve korkuluk (rampa tarafi -> +Z acik)
                    for (int i = 0; i < 6; i++)
                        Vis(root, new Vector3(-1.25f + i * 0.5f, 1.125f, 0), new Vector3(0.48f, 0.15f, 3f), M(i % 2 == 0 ? plank : plankDark));
                    foreach (int sx in new[] { -1, 1 })
                        foreach (int sz in new[] { -1, 1 })
                        {
                            Vis(root, new Vector3(sx * 1.4f, 0.55f, sz * 1.4f), new Vector3(0.2f, 1.1f, 0.2f), M(post));
                            if (real) Col(root, new Vector3(sx * 1.4f, 0.55f, sz * 1.4f), new Vector3(0.2f, 1.1f, 0.2f));
                            Vis(root, new Vector3(sx * 1.44f, 1.65f, sz * 1.44f), new Vector3(0.1f, 0.9f, 0.1f), M(post));
                        }
                    foreach (int sx in new[] { -1, 1 })
                        Vis(root, new Vector3(sx * 1.44f, 2.05f, 0), new Vector3(0.08f, 0.1f, 2.9f), M(plankDark));   // yan korkuluklar
                    Vis(root, new Vector3(0, 2.05f, -1.44f), new Vector3(2.9f, 0.1f, 0.08f), M(plankDark));          // arka korkuluk
                    if (real)
                    {
                        Col(root, new Vector3(0, 1.125f, 0), new Vector3(3f, 0.15f, 3f));
                        foreach (int sx in new[] { -1, 1 }) Col(root, new Vector3(sx * 1.44f, 1.65f, 0), new Vector3(0.1f, 0.9f, 2.9f));
                        Col(root, new Vector3(0, 1.65f, -1.44f), new Vector3(2.9f, 0.9f, 0.1f));
                    }
                    break;

                case PieceId.Ramp:
                    // -Z kenarinda zeminden baslar, +Z kenarinda 1.2 m'ye cikar (platformun onune koy)
                    float ang = Mathf.Atan2(1.2f, 3f) * Mathf.Rad2Deg, len = Mathf.Sqrt(9f + 1.44f);
                    var slope = Quaternion.Euler(-ang, 0, 0);
                    for (int i = 0; i < 6; i++)
                        Vis(root, new Vector3(-1.25f + i * 0.5f, 0.55f, 0), new Vector3(0.48f, 0.12f, len), M(i % 2 == 0 ? plank : plankDark), slope);
                    for (int i = 0; i < 5; i++)   // basamak citalari: kaymasin
                    {
                        float t = (i + 0.5f) / 5f;
                        Vis(root, new Vector3(0, 0.62f + (t - 0.5f) * 1.2f, (t - 0.5f) * 3f), new Vector3(2.9f, 0.05f, 0.06f), M(post), slope);
                    }
                    foreach (int sx in new[] { -1, 1 })
                        Vis(root, new Vector3(sx * 1.4f, 0.6f, 1.4f), new Vector3(0.18f, 1.2f, 0.18f), M(post));
                    if (real) Col(root, new Vector3(0, 0.55f, 0), new Vector3(3f, 0.12f, len), slope);
                    break;

                case PieceId.Workbench:
                    // kalin tahta tabla, 4 ayak, alt raf; ustunde testere, cekic ve mengene
                    for (int i = 0; i < 4; i++)
                        Vis(root, new Vector3(0, 0.92f, -0.39f + i * 0.26f), new Vector3(2.3f, 0.08f, 0.25f), M(i % 2 == 0 ? plank : plankDark));
                    foreach (int sx in new[] { -1, 1 })
                        foreach (int sz in new[] { -1, 1 })
                            Vis(root, new Vector3(sx * 1.05f, 0.44f, sz * 0.42f), new Vector3(0.12f, 0.88f, 0.12f), M(post));
                    Vis(root, new Vector3(0, 0.25f, 0), new Vector3(2.1f, 0.05f, 0.8f), M(plankDark));   // alt raf
                    Vis(root, new Vector3(-0.6f, 0.975f, 0.1f), new Vector3(0.6f, 0.01f, 0.14f), M(metal), Quaternion.Euler(0, 20f, 0));   // testere
                    Vis(root, new Vector3(-0.92f, 0.975f, 0.1f), new Vector3(0.14f, 0.04f, 0.05f), M(post), Quaternion.Euler(0, 20f, 0));  // testere sapi
                    Vis(root, new Vector3(0.35f, 0.98f, -0.15f), new Vector3(0.04f, 0.04f, 0.3f), M(post));                                 // cekic sapi
                    Vis(root, new Vector3(0.35f, 0.99f, -0.31f), new Vector3(0.12f, 0.05f, 0.05f), M(metal));                              // cekic kafasi
                    Vis(root, new Vector3(0.95f, 1.03f, 0.35f), new Vector3(0.2f, 0.14f, 0.16f), M(metal));                                // mengene
                    if (real) Col(root, new Vector3(0, 0.48f, 0), new Vector3(2.4f, 0.96f, 1.0f));
                    break;

                case PieceId.Bed:
                    // tahta cerceve, 4 kisa ayak, yatak (sunger), yastik, battaniye
                    var mattress = B.Lit(new Color(0.85f, 0.83f, 0.78f), 0.1f);
                    var blanket = B.Lit(new Color(0.25f, 0.33f, 0.5f), 0.1f);
                    Vis(root, new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.12f, 2.2f), M(plankDark));
                    foreach (int sx in new[] { -1, 1 })
                        foreach (int sz in new[] { -1, 1 })
                            Vis(root, new Vector3(sx * 0.54f, 0.13f, sz * 1.0f), new Vector3(0.1f, 0.26f, 0.1f), M(post));
                    Vis(root, new Vector3(0, 0.62f, -1.06f), new Vector3(1.2f, 0.6f, 0.08f), M(plank));   // bas tahtasi
                    Vis(root, new Vector3(0, 0.44f, 0.02f), new Vector3(1.1f, 0.16f, 2.08f), M(mattress));
                    Vis(root, new Vector3(0, 0.56f, -0.78f), new Vector3(0.7f, 0.1f, 0.35f), M(mattress));    // yastik
                    Vis(root, new Vector3(0, 0.535f, 0.35f), new Vector3(1.14f, 0.05f, 1.35f), M(blanket));
                    if (real) Col(root, new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.6f, 2.2f));
                    break;

                case PieceId.Campfire:
                    // tas halka + capraz kutukler + alev (alev ve isik sadece gercek parcada, CampfireFx canlandirir)
                    var stone = B.Lit(new Color(0.45f, 0.44f, 0.42f), 0.2f);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2f;
                        Vis(root, new Vector3(Mathf.Cos(a) * 0.55f, 0.08f, Mathf.Sin(a) * 0.55f), new Vector3(0.26f, 0.16f, 0.22f), M(stone), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0));
                    }
                    for (int i = 0; i < 4; i++)
                        Vis(root, new Vector3(0, 0.12f, 0), new Vector3(0.1f, 0.1f, 0.8f), M(post), Quaternion.Euler(-12f, i * 45f, 0));
                    if (real)
                    {
                        Col(root, new Vector3(0, 0.15f, 0), new Vector3(1.3f, 0.3f, 1.3f));
                        CampfireFx.Build(root);
                    }
                    break;
            }

            if (!real)
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BuildRules.GhostLayer;
        }

        static void Vis(Transform parent, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null)
        {
            // gorsel tahta: carpisma kutusu HEMEN silinsin (Destroy kare sonunu bekler; yapi o arada kutulari tariyor)
            var go = B.Box(parent, pos, size, m, true, rot, "Plank");
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        /// <summary>Gorunmez carpisma kutusu (oyuncular, kursunlar ve zombilerin yol haritasi icin).</summary>
        static void Col(Transform parent, Vector3 pos, Vector3 size, Quaternion? rot = null)
        {
            var go = new GameObject("Block");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.AddComponent<BoxCollider>().size = size;
        }
    }
}

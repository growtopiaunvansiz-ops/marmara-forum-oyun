using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Oyundaki tum esya turleri. Sayilar aga gider: sirayi DEGISTIRMEYIN, yenileri sona ekleyin.</summary>
    public enum ItemId : byte
    {
        None = 0, Bat, Pistol, Shotgun, Ammo9mm, Shells, CannedFood, Simit, Water, Medkit, Bandage, Wood, Nails, Metal,
        Axe, Crowbar, SpikedBat,   // Asama 15: tezgahta yapilan aletler
        Cleaver, HeavyChain, Sledgehammer,   // Asama 17: boss odulleri
        HotSoup,   // Asama 18: kamp atesinde pisirilir
        TursuSuyu, Jelibon, RedBull, Cola, IceTea, Sushi, CigKofte,   // market ve cig koftecideki yiyecek/icecekler
    }

    public enum ItemKind { None, Melee, Gun, Ammo, Food, Drink, Heal, Material }

    /// <summary>Bir esya turunun ozellikleri.</summary>
    public class ItemDef
    {
        public ItemId id; public string name; public ItemKind kind; public int maxStack = 1;
        public Color color = Color.gray;
        // silah
        public int damage, pellets = 1, magazine; public float cooldown, range, spread, noise; public ItemId ammo;
        // tuketim
        public int heal, food, water;
        // yakin dovus aleti: agac kesme / hurda sokme gucu (yumruk 0.5, sopa 1)
        public float chop = 1f, pry = 1f;
        /// <summary>Kisa aciklama (uretim ekraninda).</summary>
        public string info = "";
    }

    /// <summary>Esya veritabani: isim, yigin siniri, silah degerleri, can/aclik/susuzluk etkileri.</summary>
    public static class ItemDB
    {
        static readonly Dictionary<ItemId, ItemDef> defs = new Dictionary<ItemId, ItemDef>();

        static ItemDB()
        {
            Add(new ItemDef { id = ItemId.Bat, name = "Beyzbol Sopası", kind = ItemKind.Melee, damage = 34, cooldown = 0.6f, range = 2.3f, noise = 0f, color = new Color(0.78f, 0.6f, 0.38f), info = "34 hasar" });
            // Asama 15: tezgahta yapilan aletler (Crafting.cs'teki tarifler)
            Add(new ItemDef { id = ItemId.Axe, name = "Balta", kind = ItemKind.Melee, damage = 30, cooldown = 0.7f, range = 2.2f, chop = 3f, pry = 0.6f, color = new Color(0.55f, 0.56f, 0.6f), info = "ağacı 3 kat hızlı keser • 30 hasar" });
            Add(new ItemDef { id = ItemId.Crowbar, name = "Levye", kind = ItemKind.Melee, damage = 28, cooldown = 0.55f, range = 2.1f, chop = 0.6f, pry = 3f, color = new Color(0.7f, 0.12f, 0.1f), info = "hurdayı 3 kat hızlı söker • 28 hasar" });
            // Asama 17: boss odulleri (Bosses.cs)
            Add(new ItemDef { id = ItemId.Cleaver, name = "Kasap Satırı", kind = ItemKind.Melee, damage = 75, cooldown = 0.5f, range = 2.2f, chop = 1.5f, pry = 1f, color = new Color(0.75f, 0.76f, 0.8f), info = "75 hasar, hızlı • Kasap'tan düşer" });
            Add(new ItemDef { id = ItemId.HeavyChain, name = "Ağır Zincir", kind = ItemKind.Material, maxStack = 5, color = new Color(0.4f, 0.4f, 0.43f), info = "Hurdacı'dan düşer • Balyoz yapılır" });
            Add(new ItemDef { id = ItemId.Sledgehammer, name = "Balyoz", kind = ItemKind.Melee, damage = 90, cooldown = 0.95f, range = 2.4f, chop = 2f, pry = 4f, color = new Color(0.35f, 0.36f, 0.4f), info = "90 hasar, yavaş • hurdayı 4 kat hızlı söker" });
            Add(new ItemDef { id = ItemId.SpikedBat, name = "Çivili Sopa", kind = ItemKind.Melee, damage = 52, cooldown = 0.65f, range = 2.3f, color = new Color(0.6f, 0.45f, 0.3f), info = "52 hasar (zombi 2 vuruşta düşer)" });
            Add(new ItemDef { id = ItemId.Pistol, name = "Tabanca", kind = ItemKind.Gun, damage = 45, magazine = 12, cooldown = 0.28f, range = 60f, spread = 1.2f, noise = 35f, ammo = ItemId.Ammo9mm, color = new Color(0.2f, 0.2f, 0.22f) });
            Add(new ItemDef { id = ItemId.Shotgun, name = "Pompalı Tüfek", kind = ItemKind.Gun, damage = 15, pellets = 8, magazine = 6, cooldown = 0.95f, range = 25f, spread = 6f, noise = 48f, ammo = ItemId.Shells, color = new Color(0.35f, 0.24f, 0.15f) });
            Add(new ItemDef { id = ItemId.Ammo9mm, name = "9mm Mermi", kind = ItemKind.Ammo, maxStack = 60, color = new Color(0.85f, 0.7f, 0.3f) });
            Add(new ItemDef { id = ItemId.Shells, name = "Fişek", kind = ItemKind.Ammo, maxStack = 24, color = new Color(0.75f, 0.15f, 0.12f) });
            Add(new ItemDef { id = ItemId.CannedFood, name = "Konserve", kind = ItemKind.Food, maxStack = 5, food = 40, color = new Color(0.7f, 0.72f, 0.75f) });
            Add(new ItemDef { id = ItemId.Simit, name = "Simit", kind = ItemKind.Food, maxStack = 5, food = 25, color = new Color(0.75f, 0.5f, 0.25f) });
            Add(new ItemDef { id = ItemId.HotSoup, name = "Sıcak Çorba", kind = ItemKind.Food, maxStack = 5, food = 70, water = 25, heal = 20, color = new Color(0.85f, 0.5f, 0.2f), info = "70 yemek, 25 su, 20 can" });
            // market (Carrefour) ve cig kofteci
            Add(new ItemDef { id = ItemId.TursuSuyu, name = "Turşu Suyu", kind = ItemKind.Drink, maxStack = 5, water = 30, food = 5, color = new Color(0.85f, 0.25f, 0.3f), info = "30 su, 5 yemek" });
            Add(new ItemDef { id = ItemId.Jelibon, name = "Jelibon", kind = ItemKind.Food, maxStack = 5, food = 15, color = new Color(0.95f, 0.4f, 0.6f), info = "15 yemek" });
            Add(new ItemDef { id = ItemId.RedBull, name = "Red Bull", kind = ItemKind.Drink, maxStack = 5, water = 25, heal = 10, color = new Color(0.2f, 0.3f, 0.7f), info = "25 su, 10 can" });
            Add(new ItemDef { id = ItemId.Cola, name = "Kola", kind = ItemKind.Drink, maxStack = 5, water = 35, food = 5, color = new Color(0.8f, 0.08f, 0.08f), info = "35 su, 5 yemek" });
            Add(new ItemDef { id = ItemId.IceTea, name = "Lipton Ice Tea", kind = ItemKind.Drink, maxStack = 5, water = 40, color = new Color(0.95f, 0.75f, 0.15f), info = "40 su" });
            Add(new ItemDef { id = ItemId.Sushi, name = "Suşi", kind = ItemKind.Food, maxStack = 5, food = 35, heal = 5, color = new Color(0.95f, 0.55f, 0.45f), info = "35 yemek, 5 can" });
            Add(new ItemDef { id = ItemId.CigKofte, name = "Çiğ Köfte", kind = ItemKind.Food, maxStack = 5, food = 50, color = new Color(0.6f, 0.2f, 0.12f), info = "50 yemek" });
            Add(new ItemDef { id = ItemId.Water, name = "Su Şişesi", kind = ItemKind.Drink, maxStack = 5, water = 45, color = new Color(0.55f, 0.8f, 0.95f) });
            Add(new ItemDef { id = ItemId.Medkit, name = "İlk Yardım Çantası", kind = ItemKind.Heal, maxStack = 3, heal = 60, color = new Color(0.9f, 0.15f, 0.15f) });
            Add(new ItemDef { id = ItemId.Bandage, name = "Bandaj", kind = ItemKind.Heal, maxStack = 10, heal = 20, color = new Color(0.95f, 0.93f, 0.88f) });
            Add(new ItemDef { id = ItemId.Wood, name = "Tahta", kind = ItemKind.Material, maxStack = 20, color = new Color(0.62f, 0.45f, 0.28f) });
            Add(new ItemDef { id = ItemId.Nails, name = "Çivi", kind = ItemKind.Material, maxStack = 50, color = new Color(0.6f, 0.62f, 0.66f) });
            Add(new ItemDef { id = ItemId.Metal, name = "Hurda Metal", kind = ItemKind.Material, maxStack = 20, color = new Color(0.5f, 0.36f, 0.26f) });   // hurda arabalardan (Asama 14)
        }

        static void Add(ItemDef d) => defs[d.id] = d;
        public static ItemDef Get(ItemId id) => defs.TryGetValue(id, out var d) ? d : null;
        public static string Name(ItemId id) => Get(id)?.name ?? "";
    }

    /// <summary>Envanterdeki bir yuva: esya turu, adet, (silahsa) sarjordeki mermi. Aga gonderilir.</summary>
    public struct ItemStack : INetworkSerializable, IEquatable<ItemStack>
    {
        public byte id; public short count; public short ammo;

        public ItemStack(ItemId item, int n, int loaded = 0) { id = (byte)item; count = (short)n; ammo = (short)loaded; }
        public ItemId Item => (ItemId)id;
        public bool IsEmpty => id == 0 || count <= 0;
        public static ItemStack Empty => default;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref id); s.SerializeValue(ref count); s.SerializeValue(ref ammo);
        }
        public bool Equals(ItemStack o) => id == o.id && count == o.count && ammo == o.ammo;
        public override bool Equals(object o) => o is ItemStack s && Equals(s);
        public override int GetHashCode() => id | (count << 8) ^ (ammo << 20);
    }

    /// <summary>
    /// Ganimet tablolari: hangi tur mekanda hangi esya, ne siklikla cikar. Mekan turleri MallInterior'daki magaza
    /// turleridir (market, kafe, kozmetik=eczane/kozmetik, spor, tekno, ev, service...) + "car", "park".
    /// </summary>
    public static class LootTables
    {
        struct Entry { public ItemId id; public float w; public int min, max; public Entry(ItemId i, float weight, int a, int b) { id = i; w = weight; min = a; max = b; } }

        static readonly Dictionary<string, Entry[]> tables = new Dictionary<string, Entry[]>
        {
            ["market"]   = new[] { E(ItemId.CannedFood, 3, 1, 3), E(ItemId.Water, 3, 1, 3), E(ItemId.Simit, 2, 1, 2), E(ItemId.Bandage, 1, 1, 2),
                                   E(ItemId.TursuSuyu, 2, 1, 2), E(ItemId.Jelibon, 2, 1, 3), E(ItemId.RedBull, 2, 1, 2), E(ItemId.Cola, 2, 1, 2), E(ItemId.IceTea, 2, 1, 2), E(ItemId.Sushi, 1.5f, 1, 2) },
            ["cigkofte"] = new[] { E(ItemId.CigKofte, 6, 1, 3), E(ItemId.Cola, 1, 1, 1), E(ItemId.TursuSuyu, 1, 1, 1) },
            ["kafe"]     = new[] { E(ItemId.Simit, 4, 1, 3), E(ItemId.Water, 4, 1, 2), E(ItemId.CannedFood, 1, 1, 1) },
            ["yemek"]    = new[] { E(ItemId.Simit, 3, 1, 3), E(ItemId.CannedFood, 3, 1, 2), E(ItemId.Water, 3, 1, 2) },
            ["kozmetik"] = new[] { E(ItemId.Bandage, 4, 1, 3), E(ItemId.Medkit, 2, 1, 1), E(ItemId.Water, 1, 1, 1) },
            ["spor"]     = new[] { E(ItemId.Water, 3, 1, 2), E(ItemId.Ammo9mm, 2, 6, 15), E(ItemId.Shells, 1, 3, 6), E(ItemId.Pistol, 0.5f, 1, 1), E(ItemId.Shotgun, 0.3f, 1, 1) },
            ["tekno"]    = new[] { E(ItemId.Nails, 3, 10, 25), E(ItemId.Water, 1, 1, 1), E(ItemId.Bandage, 1, 1, 1) },
            ["ev"]       = new[] { E(ItemId.Wood, 4, 3, 8), E(ItemId.Nails, 4, 10, 30) },
            ["service"]  = new[] { E(ItemId.Wood, 3, 3, 8), E(ItemId.Nails, 3, 10, 30), E(ItemId.Medkit, 1, 1, 1), E(ItemId.Shells, 1, 3, 6), E(ItemId.Shotgun, 0.4f, 1, 1) },
            ["parking"]  = new[] { E(ItemId.Ammo9mm, 2, 5, 12), E(ItemId.Water, 2, 1, 1), E(ItemId.Wood, 2, 2, 5), E(ItemId.Pistol, 0.4f, 1, 1) },
            ["car"]      = new[] { E(ItemId.Water, 3, 1, 1), E(ItemId.CannedFood, 2, 1, 1), E(ItemId.Ammo9mm, 2, 4, 10), E(ItemId.Bandage, 1, 1, 1), E(ItemId.Pistol, 0.35f, 1, 1) },
            ["park"]     = new[] { E(ItemId.Water, 3, 1, 1), E(ItemId.Simit, 2, 1, 1), E(ItemId.Wood, 3, 2, 6) },
            ["wc"]       = new[] { E(ItemId.Bandage, 3, 1, 2), E(ItemId.Water, 1, 1, 1) },
            // bolge ozel (Asama 16): tehlikeli bolgelerde ganimetin bir kismi bu tablolardan gelir
            ["zone_mall"]  = new[] { E(ItemId.Ammo9mm, 4, 8, 18), E(ItemId.Shells, 3, 4, 8), E(ItemId.Medkit, 3, 1, 1), E(ItemId.Pistol, 1.2f, 1, 1), E(ItemId.Shotgun, 0.8f, 1, 1) },
            ["zone_depot"] = new[] { E(ItemId.Metal, 5, 2, 5), E(ItemId.Nails, 4, 15, 35), E(ItemId.Wood, 2, 4, 8), E(ItemId.Crowbar, 0.3f, 1, 1) },
            ["default"]  = new[] { E(ItemId.Water, 3, 1, 1), E(ItemId.Simit, 2, 1, 1), E(ItemId.Bandage, 2, 1, 1), E(ItemId.Nails, 1, 5, 15), E(ItemId.Ammo9mm, 0.5f, 3, 8) },
        };

        static Entry E(ItemId i, float w, int a, int b) => new Entry(i, w, a, b);

        /// <summary>Mekan turune gore rastgele bir esya yigini secer (sunucu).</summary>
        public static ItemStack Roll(string category, System.Random r)
        {
            if (!tables.TryGetValue(category ?? "", out var t)) t = tables["default"];
            float total = 0; foreach (var e in t) total += e.w;
            float x = (float)r.NextDouble() * total;
            foreach (var e in t)
            {
                if ((x -= e.w) > 0) continue;
                var def = ItemDB.Get(e.id);
                int n = r.Next(e.min, e.max + 1);
                return new ItemStack(e.id, n, def.kind == ItemKind.Gun ? r.Next(0, def.magazine / 2 + 1) : 0);
            }
            return ItemStack.Empty;
        }

        /// <summary>Bu mekan turunde bir noktanin dolu olma ihtimali.</summary>
        public static float Chance(string category) => category switch
        {
            "market" => 0.9f, "cigkofte" => 1f, "kozmetik" => 0.8f, "spor" => 0.75f, "service" => 0.8f, "ev" => 0.75f,
            "kafe" => 0.7f, "yemek" => 0.7f, "car" => 0.45f, "park" => 0.3f, "parking" => 0.5f, _ => 0.4f,
        };
    }

    /// <summary>
    /// Haritadaki olasi ganimet noktalari. Dunya uretilirken (her bilgisayarda ayni) kaydedilir; ganimeti sadece
    /// sunucu (LootDirector) bu noktalara dogurur.
    /// </summary>
    public static class LootSpots
    {
        public struct Spot { public Vector3 pos; public string category; }
        public static readonly List<Spot> All = new List<Spot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();

        public static void Add(Vector3 pos, string category) => All.Add(new Spot { pos = pos, category = category });
    }
}

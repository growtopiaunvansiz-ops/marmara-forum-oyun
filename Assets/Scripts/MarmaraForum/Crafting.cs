using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Bir uretim tarifi: ne yapilir, neye mal olur, tezgah gerekir mi.</summary>
    public class Recipe
    {
        public ItemId result; public int count = 1;
        public ItemId[] items; public int[] amounts;
        public bool bench = true;   // Calisma Tezgahi'nin yaninda olmak gerekir mi
        public bool fire;           // Kamp Atesi'nin yaninda olmak gerekir mi (yemek pisirme, Asama 18)
    }

    /// <summary>
    /// Uretim tarifleri (Asama 15). Sira degisebilir ama aga sira numarasi gider: yenileri sona eklemek en guvenlisi.
    /// Malzemeler: Tahta (agac), Hurda Metal (hurda araba), Civi (hurda + ganimet), Beyzbol Sopasi (baslangic).
    /// </summary>
    public static class CraftingDB
    {
        public const float BenchRange = 4f;   // tezgaha en fazla bu kadar yakin olmalisin

        public static readonly Recipe[] All =
        {
            R(ItemId.Axe,       new[] { ItemId.Wood, ItemId.Metal, ItemId.Nails }, new[] { 3, 2, 4 }),
            R(ItemId.Crowbar,   new[] { ItemId.Metal, ItemId.Nails },              new[] { 4, 2 }),
            R(ItemId.SpikedBat, new[] { ItemId.Bat, ItemId.Nails, ItemId.Metal },  new[] { 1, 15, 1 }),
            R(ItemId.Sledgehammer, new[] { ItemId.HeavyChain, ItemId.Metal, ItemId.Wood }, new[] { 1, 6, 3 }),   // Asama 17: Hurdaci'yi yenmek gerekir
            new Recipe { result = ItemId.HotSoup, items = new[] { ItemId.CannedFood, ItemId.Water }, amounts = new[] { 1, 1 }, bench = false, fire = true },   // Asama 18
        };

        static Recipe R(ItemId r, ItemId[] i, int[] a) => new Recipe { result = r, items = i, amounts = a };

        /// <summary>Bu noktaya yakin (BenchRange icinde) bir Calisma Tezgahi var mi?</summary>
        public static bool NearBench(Vector3 p)
        {
            foreach (var s in Structure.All)
                if (s && s.Kind == PieceId.Workbench && (s.transform.position - p).sqrMagnitude < BenchRange * BenchRange) return true;
            return false;
        }

        /// <summary>Bu noktaya yakin bir Kamp Atesi var mi?</summary>
        public static bool NearFire(Vector3 p)
        {
            foreach (var s in Structure.All)
                if (s && s.Kind == PieceId.Campfire && (s.transform.position - p).sqrMagnitude < BenchRange * BenchRange) return true;
            return false;
        }

        /// <summary>"3 Tahta, 2 Hurda Metal" (eksikler kirmizi). np null ise renksiz.</summary>
        public static string CostText(Recipe r, NetPlayer np)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < r.items.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                bool ok = !np || np.ItemCount(r.items[i]) >= r.amounts[i];
                string have = np ? $" ({np.ItemCount(r.items[i])})" : "";
                sb.Append($"<color={(ok ? "#9FE39F" : "#FF6A5A")}>{r.amounts[i]} {ItemDB.Name(r.items[i])}{have}</color>");
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Uretim (Asama 15): oyuncu "bunu yap" der (CraftRpc); sunucu tezgahi, malzemeyi ve modu kendisi kontrol eder,
    /// malzemeyi alir ve esyayi verir. Sadece Hayatta kalma modunda.
    /// </summary>
    public partial class NetPlayer
    {
        /// <summary>(Sahip) Arayuzden cagrilir.</summary>
        public void RequestCraft(int recipe) => CraftRpc((byte)recipe);

        /// <summary>Bu tarif su an yapilabilir mi? Yapilamiyorsa neden. (hem arayuz hem sunucu kullanir)</summary>
        public bool CanCraft(Recipe r, out string why)
        {
            why = null;
            if (!Outbreak.Enabled) { why = "Sadece Hayatta kalma modunda"; return false; }
            if (IsDead) { why = "Ölüyken olmaz"; return false; }
            if (r.bench && !CraftingDB.NearBench(transform.position)) { why = "Çalışma Tezgâhı'na yaklaş"; return false; }
            if (r.fire && !CraftingDB.NearFire(transform.position)) { why = "Kamp Ateşi'ne yaklaş"; return false; }
            for (int i = 0; i < r.items.Length; i++)
                if (CountOf(r.items[i]) < r.amounts[i]) { why = "Malzeme yetmiyor"; return false; }
            return true;
        }

        [Rpc(SendTo.Server)]
        void CraftRpc(byte recipe)
        {
            if (recipe >= CraftingDB.All.Length) return;
            var r = CraftingDB.All[recipe];
            if (!CanCraft(r, out var why)) { ToastRpc(why); return; }
            for (int i = 0; i < r.items.Length; i++) ServerTake(r.items[i], r.amounts[i]);
            GiveOrDrop(new ItemStack(r.result, r.count));
            ServerAddXp(Skill.Building, 10f);
            ToastRpc($"{ItemDB.Name(r.result)} yapıldı!");
            CraftFxRpc();
        }

        [Rpc(SendTo.Owner)]
        void CraftFxRpc() => Sfx.Local(SfxBank.WoodHit, 0.6f);
    }
}

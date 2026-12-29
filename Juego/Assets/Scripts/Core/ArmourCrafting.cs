using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Balance numbers of armour making (author, 2026-11-29: the job's level raises the least quality a piece can come out with).
    public static class ArmourCraftTuning
    {
        // The quality a piece is rolled in at job level 1 and at level 100; in between, linear.
        public const float NoviceMin = 0.88f, NoviceMax = 1.00f, MasterMin = 1.05f, MasterMax = 1.15f;
        public const float HandSpread = 0.01f; // around the quality a piece made by hand earned
        public const int ExperiencePerPiece = 40; // of the job, for a Common piece; as much again per rarity step
        public const int ShopDeposit = 6;         // pieces a shop keeps for sale
        public const int ShopPiecesPerDay = 1;    // besides Guild.CraftsPerDay of everything else
        // What the materials of a piece cost, over what the piece is worth at the Crown's quality: at least this much, so that not even
        // the best quality, bought from the Crown and sold to the travelling merchant, pays for itself (ArmourCraftingTests).
        public const double MinCostShare = 0.5;
        // Job level each rarity opens (author, 2026-12-07): a beginner makes Common and Uncommon, then Rare, Epic and Legendary;
        // Mythic is never made.
        public const int RareLevel = 25, EpicLevel = 50, LegendaryLevel = 75;
        // The job's ranks (DECISIONES 2026-11-21) at 1, RareLevel, EpicLevel and LegendaryLevel; Gran maestro is level 100.
        static readonly string[] RankNames = { "Aprendiz", "Oficial", "Artesano", "Maestro" };

        public static string RankFor(Rarity rarity) => RankNames[Math.Clamp((int)rarity - 1, 0, RankNames.Length - 1)];
        public const string TopRankName = "Gran maestro";

        // The job's rank at a level, and the best rarity it makes there (Legendary from Maestro on; Mythic never).
        public static string RankAt(int level) => level >= ShowcaseTuning.MaxMainJobLevel ? TopRankName
            : RankNames[level >= LegendaryLevel ? 3 : level >= EpicLevel ? 2 : level >= RareLevel ? 1 : 0];

        // In Alpha, crafting caps at Rare; Epic, Legendary and Mythic remain locked until post-alpha.
        public static Rarity BestAt(int level) =>
            level >= RareLevel ? Rarity.Rare : Rarity.Uncommon;

        public static int LevelFor(Rarity rarity) => rarity switch
        {
            Rarity.Common or Rarity.Uncommon => 1,
            Rarity.Rare => RareLevel,
            _ => int.MaxValue,
        };
    }

    // One material of one job: the weights it makes, the rarity it gives and the units each slot takes.
    public sealed class ArmourRecipe
    {
        public readonly MainJob Job;
        public readonly Rarity Rarity;
        public readonly IReadOnlyList<Armour> Weights;
        readonly (string id, int[] units)[] materials; // units by GearSlot: Head, Chest, Hands, Legs, Feet

        internal ArmourRecipe(MainJob job, Rarity rarity, Armour[] weights, params (string id, int[] units)[] materials)
        {
            Job = job;
            Rarity = rarity;
            Weights = Array.AsReadOnly(weights);
            this.materials = materials;
        }

        public string MainMaterial => materials[0].id;

        public bool Uses(string resourceId) => materials.Any(m => m.id == resourceId);

        // style GearTuning.DressStyle on a Chest: a dress, made of the Chest's and the Legs' materials together.
        public List<(string resourceId, int units)> Inputs(GearSlot slot, int style = 0)
        {
            bool dress = slot == GearSlot.Chest && style == GearTuning.DressStyle;
            int Units(int[] u) => u[(int)slot] + (dress ? u[(int)GearSlot.Legs] : 0);
            return materials.Where(m => Units(m.units) > 0).Select(m => (m.id, Units(m.units))).ToList();
        }

        public int Experience => ArmourCraftTuning.ExperiencePerPiece * ((int)Rarity + 1);
    }

    // Making armour: the player at the storeroom's workbench, and NPC smiths, tanners and tailors in their shops at dawn.
    public partial class Guild
    {
        public const string FlaxId = "lino";

        static readonly Armour[] Irons = { Armour.Plate, Armour.Mail }, Leathers = { Armour.Leather }, Cloths = { Armour.Cloth };

        // The rarity is the material's: iron, old iron worked into steel; wolf hide, marsh scales, wyvern scales; flax, spider silk.
        public static readonly IReadOnlyList<ArmourRecipe> ArmourRecipes = Array.AsReadOnly(new[]
        {
            new ArmourRecipe(MainJob.Blacksmith, Rarity.Common, Irons, ("mineral_hierro", new[] { 2, 4, 2, 2, 1 }), ("carbon", new[] { 2, 3, 1, 2, 1 })),
            new ArmourRecipe(MainJob.Blacksmith, Rarity.Uncommon, Irons, ("lingote_viejo", new[] { 4, 7, 3, 4, 2 }),
                ("colmillo_ogro", new[] { 1, 2, 1, 1, 1 }), ("carbon", new[] { 3, 4, 1, 3, 1 })),
            new ArmourRecipe(MainJob.Tanner, Rarity.Common, Leathers, ("piel_lobo", new[] { 2, 3, 1, 2, 1 })),
            new ArmourRecipe(MainJob.Tanner, Rarity.Common, Leathers, ("cuero", new[] { 3, 5, 2, 3, 2 })),
            new ArmourRecipe(MainJob.Tanner, Rarity.Uncommon, Leathers, ("escama_pantano", new[] { 5, 9, 4, 5, 2 }), ("piel_lobo", new[] { 2, 3, 1, 2, 2 })),
            new ArmourRecipe(MainJob.Tanner, Rarity.Rare, Leathers, ("escama_guiverno", new[] { 10, 18, 8, 10, 5 }), ("piel_lobo", new[] { 3, 2, 1, 3, 2 })),
            new ArmourRecipe(MainJob.Tailor, Rarity.Common, Cloths, (FlaxId, new[] { 4, 7, 3, 4, 2 })),
            new ArmourRecipe(MainJob.Tailor, Rarity.Common, Cloths, ("lana", new[] { 4, 7, 3, 4, 2 })),
            // wool shot with a little spider silk (the sorceress dress's own cloth) until a silkworm silk exists
            new ArmourRecipe(MainJob.Tailor, Rarity.Uncommon, Cloths, ("lana", new[] { 8, 14, 6, 8, 4 }), ("seda_arana", new[] { 2, 4, 2, 2, 1 })),
            new ArmourRecipe(MainJob.Tailor, Rarity.Rare, Cloths, ("seda_arana", new[] { 16, 30, 12, 16, 8 }), ("flor_lunar", new[] { 2, 7, 3, 2, 2 })),
        });

        // The job a shop of this trade is kept with.
        public static MainJob JobOf(Trade trade) => trade switch
        {
            Trade.Smith => MainJob.Blacksmith,
            Trade.Tanner => MainJob.Tanner,
            Trade.Tailor => MainJob.Tailor,
            Trade.Food => MainJob.Cook,
            _ => MainJob.Alchemist,
        };

        public static (float min, float max) ArmourQualityRange(int jobLevel)
        {
            float t = (Math.Clamp(jobLevel, 1, ShowcaseTuning.MaxMainJobLevel) - 1) / (float)(ShowcaseTuning.MaxMainJobLevel - 1);
            return (ArmourCraftTuning.NoviceMin + (ArmourCraftTuning.MasterMin - ArmourCraftTuning.NoviceMin) * t,
                ArmourCraftTuning.NoviceMax + (ArmourCraftTuning.MasterMax - ArmourCraftTuning.NoviceMax) * t);
        }

        // A piece's quality is its seed's, so the roll looks for a seed within the maker's range (one in three is).
        static GearItem MakeArmour(ArmourRecipe recipe, Armour weight, GearSlot slot, int jobLevel, string maker, Random rng, int style = 0, float? score = null)
        {
            var (min, max) = ArmourQualityRange(jobLevel);
            if (score is float s) // made by hand: the work done chooses where in the range
            {
                float at = min + (max - min) * Math.Clamp(s, 0f, 1f);
                (min, max) = (Math.Max(min, at - ArmourCraftTuning.HandSpread), Math.Min(max, at + ArmourCraftTuning.HandSpread));
            }
            int seed;
            float quality;
            do
            {
                seed = rng.Next(ArmouryTuning.CrownLooks, int.MaxValue);
                quality = ArmouryTuning.QualityOf(seed);
            }
            while (quality < min || quality > max);
            return GearItem.OfArmour(slot, weight, recipe.Rarity, seed, maker, style);
        }

        // ---------- The player ----------

        // Units of a material at hand: the Boss may work for the guild with its storeroom, otherwise it is the player's backpack.
        public int MaterialAtHand(string resourceId, bool guildStock) =>
            !guildStock ? PlayerGear.CountResource(resourceId) : Stock.TryGetValue(resourceId, out int n) ? n : 0;

        // Why the player cannot make the piece now (on screen), or null.
        // style: GearTuning.DressStyle makes a cloth Chest a dress.
        public string ArmourCraftBlocker(ArmourRecipe recipe, Armour weight, GearSlot slot, bool guildStock, int style = 0)
        {
            if (recipe == null || !recipe.Weights.Contains(weight) || Array.IndexOf(ArmouryTuning.BuyOrder, slot) < 0 || (guildStock && AdventurerMode)
                || (style != 0 && !(style == GearTuning.DressStyle && slot == GearSlot.Chest && weight == Armour.Cloth)))
                return "No se puede fabricar";
            int level = PlayerMainJobLevel(recipe.Job);
            if (level <= 0) return "Falta el oficio";
            int need = ArmourCraftTuning.LevelFor(recipe.Rarity);
            if (level < need) return need == int.MaxValue ? "No se puede fabricar" : $"Requiere {ArmourCraftTuning.RankFor(recipe.Rarity)} (nivel {need})";
            var inputs = recipe.Inputs(slot, style);
            if (inputs.Any(i => MaterialAtHand(i.resourceId, guildStock) < i.units)) return "Faltan materiales";
            if (guildStock) return ArmourStorage.Count < ArmourStorageCapacity ? null : "Almacén de armaduras lleno";
            return PlayerGear.FreeCells + inputs.Sum(i => PlayerGear.CountCellsFreedByRemoving(i.resourceId, i.units)) > 0 ? null : "Mochila llena";
        }

        // The piece goes where its materials came from: the guild's armour store or the player's backpack. Null: not made.
        public GearItem CraftArmour(ArmourRecipe recipe, Armour weight, GearSlot slot, bool guildStock, Random rng, int style = 0, float? score = null)
        {
            if (rng == null || ArmourCraftBlocker(recipe, weight, slot, guildStock, style) != null) return null;
            foreach (var (id, units) in recipe.Inputs(slot, style))
                if (guildStock) Take(Stock, id, units);
                else PlayerGear.RemoveResourceUnits(id, units);
            var piece = MakeArmour(recipe, weight, slot, PlayerMainJobLevel(recipe.Job), PlayerMakerName, rng, style, score);
            if (guildStock) ArmourStorage.Add(piece);
            else PlayerGear.TryAddToBackpack(piece);
            GainPlayerMainJobExperience(recipe.Job, recipe.Experience);
            return piece;
        }

        // Older saves' Boss has no adventurer's name.
        public string PlayerMakerName => !string.IsNullOrEmpty(PlayerShownName) ? PlayerShownName
            : !string.IsNullOrEmpty(PlayerLook?.Name) ? PlayerLook.Name : "el Jefe";

        // ---------- NPC shops ----------

        // At dawn each smith, tanner or tailor who has learnt the job makes a piece for the shop: the best material it can get (its
        // deposit, then the guild's storeroom, as TryCraft), any slot. The player's own shop waits for the player.
        void CraftArmourAtShops(Dawn dawn, Random rng)
        {
            foreach (var h in Homes)
            {
                if (!h.IsShop || h.Owner == null || h.Owner == PlayerAdventurer) continue;
                var job = JobOf(h.Trade);
                int level = h.Owner.MainJobLevel(job);
                if (level <= 0) continue;
                for (int i = 0; i < ArmourCraftTuning.ShopPiecesPerDay && h.Armour.Count < ArmourCraftTuning.ShopDeposit; i++)
                {
                    var made = ArmourForShop(h, job, level, rng);
                    if (made == null) break;
                    h.Armour.Add(made);
                    dawn.Crafted++;
                }
            }
        }

        GearItem ArmourForShop(Home shop, MainJob job, int level, Random rng)
        {
            foreach (var recipe in ArmourRecipes.Where(r => r.Job == job && level >= ArmourCraftTuning.LevelFor(r.Rarity)).OrderByDescending(r => r.Rarity))
            {
                var weights = recipe.Weights.Where(w => Array.IndexOf(ArmouryTuning.ShopWeights, w) >= 0).ToList(); // what adventurers wear
                int first = rng.Next(ArmouryTuning.BuyOrder.Length);
                for (int i = 0; i < ArmouryTuning.BuyOrder.Length; i++)
                {
                    var slot = ArmouryTuning.BuyOrder[(first + i) % ArmouryTuning.BuyOrder.Length];
                    var weight = weights[rng.Next(weights.Count)];
                    int style = GearTuning.RollStyle(slot, weight, rng);
                    if (!(SuppliesFor(shop, recipe.Inputs(slot, style)) is ShopSupplies supplies)) continue;
                    TakeSupplies(shop, supplies);
                    var piece = MakeArmour(recipe, weight, slot, level, shop.Owner.ShownName, rng, style);
                    shop.Owner.GainMainJobExperience(job, recipe.Experience);
                    return piece;
                }
            }
            return null;
        }

        // An adventurer's next piece out of the shops, on ArmourDeal's terms; null when it buys nothing.
        public (GearItem piece, Adventurer seller, int price)? BuyArmourAtShop(Adventurer buyer)
        {
            if (!(ArmourDeal(buyer, atShops: true) is TradeOffer deal)) return null;
            buyer.Copper -= deal.Price;
            SoldShopArmour(deal.Shop, deal.Armour, deal.Price);
            WearOrStash(buyer, deal.Armour);
            buyer.Memories.Add(MemoryKind.Purchase, deal.Shop.Owner.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return (deal.Armour, deal.Shop.Owner, deal.Price);
        }

        // The player buys a piece at an NPC's shop for the backpack, with their own money.
        public bool PlayerBuysShopArmour(Home shop, GearItem piece)
        {
            if (shop?.Owner == null || shop.Owner == PlayerAdventurer || piece == null || !shop.Armour.Contains(piece)) return false;
            int price = ArmourValue(piece);
            if (PlayerCopper < price || !PlayerGear.TryAddToBackpack(piece)) return false;
            PlayerCopper -= price;
            SoldShopArmour(shop, piece, price);
            PlayerAdventurer?.Memories.Add(MemoryKind.Purchase, shop.Owner.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return true;
        }

        void SoldShopArmour(Home shop, GearItem piece, int price)
        {
            int tax = Kingdoms.ApplySaleTax(Kingdom, price); // as a shop's weapons pay (BuyWeapon)
            SaleTaxToday += tax;
            shop.Owner.Copper += price - tax;
            shop.Armour.Remove(piece);
        }
    }
}

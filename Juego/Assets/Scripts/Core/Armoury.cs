using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Balance numbers of the adventurers' armour: who wears what, what the shop charges and how often it drops.
    public static class ArmouryTuning
    {
        public const int CrownPackCost = 1000; // 10 silver, once, from the till
        // Copper for a Common piece of the Crown's quality (QualityMin), by Armour (Cloth, Leather, Mail, Plate) and GearSlot (Head, Chest, Hands, Legs,
        // Feet). Mail stands midway between leather and plate.
        static readonly int[,] CommonPrice =
        {
            { 30, 60, 24, 30, 16 },
            { 48, 84, 36, 48, 24 },
            { 64, 112, 48, 64, 32 },
            { 80, 140, 60, 80, 40 },
        };
        // Each piece's own quality, rolled from its seed: it multiplies its defence. The span (x1.35) stays under a metal's step
        // (DefenceTuning.TierFactor, x1.4), so a better metal always beats a worse one.
        public const float QualityMin = 0.85f, QualityMax = 1.15f;
        public const double PriceExponent = 4; // price goes with quality over QualityMin to this power: x1 to about x3.35
        public const int CrownSeed = 0;        // the Crown's sample piece (shop list): QualityOf gives it exactly QualityMin
        // Seeds [0, CrownLooks) are the Crown's: all of the least quality, each its own look (cut and colour come from the seed).
        public const int CrownLooks = 4096;
        public static bool IsCrownSeed(int seed) => seed >= 0 && seed < CrownLooks;
        // An adventurer pays to replace a worn piece only for this much more defence (whatever it finds better, it puts on).
        public const Rarity AlphaMaxRarity = Rarity.Rare;
        public static Rarity ClampAlphaRarity(Rarity rarity) => rarity > AlphaMaxRarity ? AlphaMaxRarity : rarity;
        public const float UpgradeGain = 1.10f;
        public const double JobLootChance = 0.15, DungeonLootChance = 0.30;
        public static readonly Armour[] ShopWeights = { Armour.Cloth, Armour.Leather, Armour.Mail, Armour.Plate };
        // The order an adventurer fills its slots in.
        public static readonly GearSlot[] BuyOrder = { GearSlot.Chest, GearSlot.Head, GearSlot.Legs, GearSlot.Hands, GearSlot.Feet };

        public static int BasePrice(Armour weight, GearSlot slot) => CommonPrice[(int)weight, (int)slot];
        // A dress is priced as the Chest and Legs pieces it stands for.
        public static int BasePrice(GearItem piece) => piece.IsDress
            ? BasePrice(piece.Weight, GearSlot.Chest) + BasePrice(piece.Weight, GearSlot.Legs) : BasePrice(piece.Weight, piece.Slot);

        static uint MixHash(uint h)
        {
            unchecked // mixed, so neighbouring seeds or hashes do not get neighbouring values
            {
                h = (h ^ (h >> 16)) * 0x45d9f3b;
                h = (h ^ (h >> 16)) * 0x45d9f3b;
                return h ^ (h >> 16);
            }
        }

        // A Crown seed from what tells one purchase from another (who, when, which slot), so no two buyers all look alike.
        public static int CrownLook(int a, int b, int c) =>
            (int)(MixHash(unchecked((uint)a * 73856093u ^ (uint)b * 19349663u ^ (uint)c * 83492791u)) % CrownLooks);

        public static float QualityOf(int seed) => IsCrownSeed(seed) ? QualityMin :
            QualityMin + (QualityMax - QualityMin) * (MixHash((uint)seed) / (float)uint.MaxValue);

        // What each class may wear (AdventurerClass order); a subclass will be able to change its own. The Boss wears anything.
        static readonly Armour[][] Wearable =
        {
            new[] { Armour.Cloth, Armour.Leather, Armour.Mail, Armour.Plate }, // Warrior: the versatile one
            new[] { Armour.Mail, Armour.Plate },     // Knight
            new[] { Armour.Cloth, Armour.Leather },  // Brawler
            new[] { Armour.Cloth, Armour.Leather },  // Thief
            new[] { Armour.Cloth, Armour.Leather },  // Marksman: elf-like archers and crossbowmen
            new[] { Armour.Cloth },                  // Sorcerer
            new[] { Armour.Cloth },                  // Warlock
            new[] { Armour.Cloth, Armour.Leather },  // Healer
        };
        public static bool CanWear(AdventurerClass c, Armour w) => Array.IndexOf(Wearable[(int)c], w) >= 0;
        static readonly Armour[] WarriorTastes = { Armour.Leather, Armour.Mail, Armour.Plate };
        public const float MarksmanBowClothChance = 0.70f, MarksmanCrossbowClothChance = 0.30f;

        static bool MarksmanWearsCloth(Adventurer a)
        {
            float chance = a.MainHand?.Family is WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow
                ? MarksmanCrossbowClothChance : MarksmanBowClothChance;
            uint h = MixHash((uint)SaveFormat.StableHash(a.Name ?? ""));
            return h / (double)uint.MaxValue < chance;
        }

        // The heaviest an adventurer goes for by itself: a Warrior's or Marksman's own taste, by name (and main-hand weapon); the rest, their class's.
        public static Armour WeightOf(Adventurer a)
        {
            if (a == null) return Armour.Cloth;
            var mainFamily = a.MainHand?.Traits.Family;
            bool heavyFront = a.OffHand?.Traits.Family == WeaponFamily.Shield
                || a.MainHand?.Traits.Hands == Handedness.TwoHanded
                || mainFamily is WeaponFamily.Mace or WeaponFamily.Axe;
            bool dexWeapon = mainFamily is WeaponFamily.Bow or WeaponFamily.RepeatingCrossbow
                || (a.MainHand != null && a.MainHand.Traits.Stat == Stat.Dexterity);

            switch (a.Class)
            {
                case AdventurerClass.Warrior:
                    if (dexWeapon) return Armour.Leather;
                    if (heavyFront) return Armour.Plate;
                    return WarriorTastes[(int)((uint)SaveFormat.StableHash(a.Name ?? "") % (uint)WarriorTastes.Length)];
                case AdventurerClass.Marksman:
                    return MarksmanWearsCloth(a) ? Armour.Cloth : Armour.Leather;
                default:
                    return WeightOf(a.Class);
            }
        }
        // What it would put on: what its class may wear, up to the weight it goes for.
        public static bool Takes(Adventurer a, Armour w) => CanWear(a.Class, w) && w <= WeightOf(a);
        // The Crown's stock for it: the heaviest of what it takes that the Crown sells.
        public static Armour CrownWeightOf(Adventurer a)
        {
            for (int i = ShopWeights.Length - 1; i >= 0; i--)
                if (Takes(a, ShopWeights[i])) return ShopWeights[i];
            return WeightOf(a);
        }

        // The weight a class goes for.
        public static Armour WeightOf(AdventurerClass c) => c switch
        {
            AdventurerClass.Knight or AdventurerClass.Warrior => Armour.Plate,
            AdventurerClass.Thief or AdventurerClass.Marksman => Armour.Leather,
            _ => Armour.Cloth, // Brawler, casters and Healer
        };
    }

    // What a set of worn pieces (one per armour slot, null: an empty slot) does, for the player and for every adventurer.
    public static class WornArmour
    {
        public static float Defence(IReadOnlyList<GearItem> pieces, bool magical)
        {
            float total = 0f;
            if (pieces != null)
                for (int i = 0; i < pieces.Count; i++)
                    if (pieces[i] != null) total += magical ? pieces[i].MagicalDefence : pieces[i].PhysicalDefence;
            return total;
        }

        // What the pieces weigh, each its slot's share of a whole set of its own material.
        public static float Kg(IReadOnlyList<GearItem> pieces)
        {
            float total = 0f;
            if (pieces != null)
                for (int i = 0; i < pieces.Count; i++)
                    if (pieces[i] != null) total += pieces[i].Kg;
            return total;
        }

        // The weight class most of the pieces belong to (a tie goes to the heavier one) and their average metal tier; null and 0
        // when nothing is worn: the loadout picks by weapon.
        public static (Armour? weight, int tier) Set(IReadOnlyList<GearItem> pieces)
        {
            var count = new int[CombatTuning.ArmourWeight.Length];
            int tierSum = 0, worn = 0;
            if (pieces != null)
                foreach (var piece in pieces)
                {
                    if (piece == null) continue;
                    int n = piece.IsDress ? 2 : 1; // a dress stands for the Chest and Legs pieces
                    count[(int)piece.Weight] += n;
                    tierSum += piece.Tier * n;
                    worn += n;
                }
            if (worn == 0) return (null, 0);
            int best = 0;
            for (int w = 0; w < count.Length; w++)
                if (count[w] >= count[best]) best = w; // >= : a tie goes to the heavier weight
            return ((Armour)best, tierSum / worn);
        }

        public static float TotalDefence(GearItem piece) => piece == null ? 0f : piece.PhysicalDefence + piece.MagicalDefence;

        // Role-, weapon- and weight-aware armour score used both for wearing and buying.
        public static float ScoreFor(GearItem piece, Adventurer a)
        {
            if (piece == null || piece.Kind != GearKind.Armour) return 0f;
            if (a == null) return TotalDefence(piece);

            float physW = 1f, magW = 1f;
            var mainStat = a.MainHand?.Traits.Stat;
            var suggested = StatRules.Suggested(a.Class, Math.Max(StatTuning.MinLevel, a.Level));
            bool agile = a.Class is AdventurerClass.Thief or AdventurerClass.Marksman or AdventurerClass.Brawler
                || mainStat == Stat.Dexterity
                || suggested[Stat.Dexterity] >= suggested[Stat.Strength] + 3;
            bool caster = a.Class is AdventurerClass.Sorcerer or AdventurerClass.Warlock or AdventurerClass.Healer
                || mainStat is Stat.Intelligence or Stat.Wisdom
                || suggested[Stat.Intelligence] >= suggested[Stat.Strength] + 3
                || suggested[Stat.Wisdom] >= suggested[Stat.Strength] + 3;

            if (caster)
            {
                physW = 0.85f;
                magW = 1.35f;
            }
            else if ((a.Class is AdventurerClass.Knight or AdventurerClass.Warrior) && !agile)
            {
                physW = 1.2f;
                magW = 0.9f;
            }

            float raw = piece.PhysicalDefence * physW + piece.MagicalDefence * magW;
            float agilityFit = agile ? 1f / (1f + 0.012f * Math.Max(0f, piece.Kg)) : 1f;
            float tasteFit = piece.Weight == ArmouryTuning.WeightOf(a) ? 1.08f : 1f;
            return raw * agilityFit * tasteFit;
        }

        // A tie is not better: what is worn stays. alsoWorn: what else the piece would take off (a dress: the Legs piece).
        public static bool IsBetter(GearItem piece, GearItem worn, GearItem alsoWorn = null, Adventurer owner = null) =>
            piece != null && piece.Kind == GearKind.Armour
            && ((worn == null && alsoWorn == null) || ScoreFor(piece, owner) > ScoreFor(worn, owner) + ScoreFor(alsoWorn, owner));

        // What putting the piece on would take off besides its own slot's (a dress: the Legs piece), and whether a worn dress
        // keeps it off (Legs armour under a dress is never put on by an adventurer).
        public static GearItem AlsoReplaced(IReadOnlyList<GearItem> worn, GearItem piece) =>
            piece != null && piece.IsDress ? worn[(int)GearSlot.Legs] : null;

        public static bool BlockedByDress(IReadOnlyList<GearItem> worn, GearSlot slot) =>
            slot == GearSlot.Legs && worn[(int)GearSlot.Chest] is { IsDress: true };
    }

    public class ArmourOffer
    {
        public GearItem Piece;
        public int Price;
    }

    // The armour of the guild and its adventurers: the Crown's starter pack and its plain pieces, the storeroom's better
    // ones, what adventurers buy and what they find.
    public partial class Guild
    {
        public bool CrownArmourPack; // bought: the shop counter sells Common armour
        public readonly List<GearItem> ArmourStorage = new List<GearItem>();
        public readonly List<ArmourOffer> ArmourSaleList = new List<ArmourOffer>();

        public bool BuyCrownArmourPack()
        {
            if (CrownArmourPack || !Spend(ArmouryTuning.CrownPackCost)) return false;
            CrownArmourPack = true;
            ArmourStorage.AddRange(CrownPackPieces());
            return true;
        }

        // One piece of every kind the Crown sends; from then on they are ordered (OrderSupplies).
        public static IEnumerable<GearItem> CrownPackPieces()
        {
            foreach (var weight in ArmouryTuning.ShopWeights)
                foreach (var slot in ArmouryTuning.BuyOrder)
                    yield return GearItem.OfArmour(slot, weight, Rarity.Common, ArmouryTuning.CrownLook((int)weight, (int)slot, 1));
        }

        // What a piece is worth: its base price, as far from Common as a weapon of its rarity is, and how much better than the
        // Crown's its quality is. Everything that sells, buys or pays for armour starts from it.
        public static int ArmourValue(GearItem piece) => piece == null || piece.Kind != GearKind.Armour ? 0
            : Math.Max(1, (int)Math.Round(ArmouryTuning.BasePrice(piece)
                * WeaponValue.Power[(int)piece.Rarity] * WeaponValue.DropRarity[(int)piece.Rarity]
                * Math.Pow(piece.Quality / ArmouryTuning.QualityMin, ArmouryTuning.PriceExponent), MidpointRounding.AwayFromZero));

        // ---------- The Crown's Common pieces ----------

        // The one piece of a kind the Crown sends, always of the least defence (author, 2026-11-29): the better ones are found.
        // Null: not sold.
        public GearItem CrownPiece(Armour weight, GearSlot slot, int look = ArmouryTuning.CrownSeed) =>
            CrownArmourPack && Array.IndexOf(ArmouryTuning.ShopWeights, weight) >= 0 && Array.IndexOf(ArmouryTuning.BuyOrder, slot) >= 0
                ? GearItem.OfArmour(slot, weight, Rarity.Common, ArmouryTuning.IsCrownSeed(look) ? look : ArmouryTuning.CrownSeed) : null;

        public static int ArmourCrownCost(GearItem piece) => ShopTuning.Wholesale(ArmourValue(piece));

        public int ArmourPrice(GearItem piece) => Math.Max(ArmourCrownCost(piece), Kingdoms.ApplySalePrice(Kingdom, ArmourValue(piece)));

        // Adventurer mode: the Crown's piece into the player's backpack.
        public bool BuyArmour(Armour weight, GearSlot slot)
        {
            // shortcut: the look hashes day, purse and free cells (no purchase counter in the save); add one if buys repeat looks.
            var piece = CrownPiece(weight, slot, ArmouryTuning.CrownLook(Day, PlayerCopper, (int)slot | PlayerGear.FreeCells << 8));
            if (piece == null || !CrownRunsShop || !GuildShopOpen || PlayerGear.FreeCells <= 0) return false;
            int crown = ArmourCrownCost(piece), price = ArmourPrice(piece);
            if (PlayerCopper < price) return false;
            if (!PlayerGear.TryAddToBackpack(piece)) return false;
            PlayerCopper -= price;
            Copper += price - crown;
            ShopIncomeToday += price - crown;
            return true;
        }

        // ---------- The storeroom's pieces (bought from adventurers) ----------

        public int SuggestedArmourPrice(GearItem piece) => piece != null && ArmouryTuning.IsCrownSeed(piece.Seed) ? ArmourValue(piece) : Math.Max(1, (int)Math.Round(ArmourValue(piece) * SuggestedMarkup * PriceIndex, MidpointRounding.AwayFromZero));

        public static int MerchantArmourPay(GearItem piece) => (int)Math.Round(ArmourValue(piece) * MerchantWeaponShare, MidpointRounding.AwayFromZero);

        public bool PutArmourOnSale(GearItem piece, int price)
        {
            if (piece == null || price < 1 || ShopSlotsFree <= 0 || !ArmourStorage.Remove(piece)) return false;
            ArmourSaleList.Add(new ArmourOffer { Piece = piece, Price = price });
            return true;
        }

        public bool TakeArmourOffSale(ArmourOffer offer)
        {
            if (offer == null || !ArmourSaleList.Remove(offer)) return false;
            ArmourStorage.Add(offer.Piece);
            return true;
        }

        // The travelling merchant takes a piece out of the storeroom. Returns what it paid (0: not there).
        public int SellArmour(GearItem piece)
        {
            if (piece == null || !ArmourStorage.Remove(piece)) return 0;
            int pay = MerchantArmourPay(piece);
            Copper += pay;
            return pay;
        }

        public int ListedArmourPrice(ArmourOffer offer) =>
            offer?.Piece == null || offer.Price < 1 ? 0 : Kingdoms.ApplySalePrice(Kingdom, offer.Price);

        // Adventurer mode: a listed piece into the player's backpack.
        public bool BuyListedArmour(ArmourOffer offer)
        {
            var me = PlayerAdventurer;
            int price = ListedArmourPrice(offer);
            if (me == null || !GuildShopOpen || price <= 0 || me.Copper < price || !ArmourSaleList.Contains(offer)
                || !PlayerGear.TryAddToBackpack(offer.Piece)) return false;
            me.Copper -= price;
            SoldListedArmour(offer, price);
            return true;
        }

        void SoldListedArmour(ArmourOffer offer, int price)
        {
            int tax = Kingdoms.ApplySaleTax(Kingdom, price);
            Copper += price - tax;
            ShopIncomeToday += price - tax;
            SaleTaxToday += tax;
            ArmourSaleList.Remove(offer);
            // A receptionist puts out another of the same kind, if the storeroom has one of the Crown's.
            if (ReceptionistHired && IsCrownKind(offer.Piece, offer.Piece.Weight, offer.Piece.Slot)
                && ArmourStorage.Find(p => IsCrownKind(p, offer.Piece.Weight, offer.Piece.Slot)) is GearItem next)
                PutArmourOnSale(next, offer.Price);
        }

        // An adventurer's unworn piece: the guild buys it on the weapons' terms (StashLeftover), else the travelling merchant does.
        // shortcut: no shop deposit, home spare, smith recycling or appraisal, when homes and shops keep armour.
        void StashArmour(Adventurer a, GearItem piece)
        {
            int offer = (int)Math.Round(ArmourValue(piece) * WeaponBuyShare / 100.0, MidpointRounding.AwayFromZero);
            if (piece.Rarity >= WeaponBuyMinRarity && (BuyTopWeapons || piece.Rarity < Rarity.Legendary)
                && ArmourStorage.Count < WeaponStorageCapacity && WeaponBuyShare >= WeaponAsk(a) && Copper >= offer)
            {
                Copper -= offer;
                a.Copper += offer;
                ArmourStorage.Add(piece);
            }
            else a.Copper += MerchantArmourPay(piece);
        }

        // Puts the piece on if it is better than what the slot holds; whichever is left over leaves by StashArmour.
        void WearOrStash(Adventurer a, GearItem piece)
        {
            var worn = a.Armour[(int)piece.Slot];
            var also = WornArmour.AlsoReplaced(a.Armour, piece);
            bool wear = !WornArmour.BlockedByDress(a.Armour, piece.Slot) && WornArmour.IsBetter(piece, worn, also, a);
            if (wear)
            {
                a.Armour[(int)piece.Slot] = piece;
                if (piece.IsDress) a.Armour[(int)GearSlot.Legs] = null;
                if (also != null) StashArmour(a, also);
            }
            var left = wear ? worn : piece;
            if (left != null) StashArmour(a, left);
        }

        // ---------- Adventurers buying ----------

        // The next piece this adventurer would buy: slot by slot (chest first), the one with most defence it can comfortably pay out
        // of the listed ones (and, in adventurer mode, the Crown's for an empty slot) of its class's weight, or out of the NPC shops' ones. It saves
        // for an empty slot before looking at the next.
        TradeOffer ArmourDeal(Adventurer a, bool atShops = false)
        {
            if (a == null || a == PlayerAdventurer || a.ClassPending) return null;
            var crown = ArmouryTuning.CrownWeightOf(a);
            foreach (var slot in ArmouryTuning.BuyOrder)
            {
                if (WornArmour.BlockedByDress(a.Armour, slot)) continue;
                var worn = a.Armour[(int)slot];
                TradeOffer best = null;
                bool saving = false;
                void Consider(GearItem piece, int price, int crownCost, ArmourOffer listed, Home shop = null)
                {
                    float before = WornArmour.ScoreFor(worn, a) + WornArmour.ScoreFor(WornArmour.AlsoReplaced(a.Armour, piece), a);
                    if (price <= 0 || WornArmour.ScoreFor(piece, a) <= before * ArmouryTuning.UpgradeGain) return;
                    if (!CanComfortablyPay(a, price)) { saving |= worn == null; return; }
                    float gain = WornArmour.ScoreFor(piece, a), had = WornArmour.ScoreFor(best?.Armour, a);
                    if (best != null && (gain < had || (gain == had && price >= best.Price))) return;
                    best = new TradeOffer(a, false) { Price = price, Margin = price - crownCost, Armour = piece, Listed = listed, Shop = shop };
                }
                if (atShops)
                {
                    foreach (var h in Homes)
                        if (h.IsShop && h.Owner != null && h.Owner != a)
                            foreach (var made in h.Armour)
                                if (made.Slot == slot && ArmouryTuning.Takes(a, made.Weight)) Consider(made, ArmourValue(made), 0, null, h);
                    if (best != null) return best;
                    if (saving) return null;
                    continue;
                }
                // the look is the adventurer's and the slot's, not the day's: an offer made yesterday still holds
                if (CrownRunsShop && worn == null && CrownPiece(crown, slot, ArmouryTuning.CrownLook(SaveFormat.StableHash(a.Name ?? ""), (int)slot, 0)) is GearItem piece)
                    Consider(piece, ArmourPrice(piece), ArmourCrownCost(piece), null);
                foreach (var offer in ArmourSaleList)
                    if (offer?.Piece != null && offer.Piece.Slot == slot && ArmouryTuning.Takes(a, offer.Piece.Weight)
                        && (offer.Piece.Weight == crown || !ArmouryTuning.IsCrownSeed(offer.Piece.Seed))) // the simplest one only in their own weight: they save for it
                        Consider(offer.Piece, ListedArmourPrice(offer), 0, offer);
                if (best != null) return best;
                if (saving) return null;
            }
            return null;
        }

        static bool SameArmour(TradeOffer a, TradeOffer b) => a?.Armour != null && b?.Armour != null && a.Listed == b.Listed
            && a.Armour.Slot == b.Armour.Slot && a.Armour.Weight == b.Armour.Weight && a.Armour.Rarity == b.Armour.Rarity && a.Armour.Seed == b.Armour.Seed;

        void CompleteArmour(TradeOffer o)
        {
            var a = o.Adventurer;
            a.Copper -= o.Price;
            if (o.Listed != null) SoldListedArmour(o.Listed, o.Price);
            else
            {
                Copper += o.Margin;
                ShopIncomeToday += o.Margin;
            }
            WearOrStash(a, o.Armour);
            a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
        }

        // With a receptionist an adventurer, a viewer's too, buys its next piece by itself.
        public bool TryBuyArmour(Adventurer a, out GearItem piece, out int price)
        {
            piece = null;
            price = 0;
            if (!BuysByItself || !(ArmourDeal(a) is TradeOffer deal)) return false;
            CompleteArmour(deal);
            piece = deal.Armour;
            price = deal.Price;
            return true;
        }

        // ---------- Adventurers finding ----------

        // After a successful mission, besides the weapon (DistributeLoot): a piece of their class's weight may drop, its slot at
        // random and its rarity from the same rank table. Better than what they wear, they put it on; what is left over is sold.
        public GearItem DistributeArmour(Adventurer a, Mission m, Random rng)
        {
            if (a == null || a == PlayerAdventurer || m == null || m.Personal) return null;
            var (chance, baseRolls, extraRolls) = LootOdds(a, m, ArmouryTuning.JobLootChance, ArmouryTuning.DungeonLootChance);
            if (rng.NextDouble() >= chance) return null;
            var rarity = Rarity.Common;
            for (int i = 0; i < baseRolls + extraRolls; i++)
                rarity = (Rarity)Math.Max((int)rarity, (int)WeaponGenerator.RollRarity(m.Rank, rng));
            rarity = ArmouryTuning.ClampAlphaRarity(rarity);
            var slot = (GearSlot)rng.Next(GearTuning.SlotCount);
            var weight = ArmouryTuning.WeightOf(a);
            var piece = GearItem.OfArmour(slot, weight, rarity, rng.Next(ArmouryTuning.CrownLooks, int.MaxValue), style: GearTuning.RollStyle(slot, weight, rng)); // never the Crown's own
            WearOrStash(a, piece);
            return piece;
        }

        // Loot traits: more chance of a drop, or extra rarity rolls.
        (double chance, int baseRolls, int extraRolls) LootOdds(Adventurer a, Mission m, double job, double dungeon)
        {
            double extraChance = 0;
            int extraRolls = 0;
            foreach (var t in TraitsOf(a)) { extraChance += t.Loot / 100; extraRolls += Math.Max(0, t.LootRolls); }
            return (Math.Clamp((m.IsDungeon ? dungeon : job) + extraChance, 0, 1), (int)m.Rank / 2 + 1, extraRolls);
        }
    }
}

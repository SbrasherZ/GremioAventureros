using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // What a customer looks for and does not find on display: a piece of armour for a slot, or a weapon better than its own.
    public sealed class Wish
    {
        public readonly Adventurer Customer;
        public readonly bool ForWeapon;
        public readonly GearSlot Slot;       // armour
        public readonly Armour Weight;       // armour: the one it names; it takes any other its class wears
        public readonly WeaponFamily Family; // weapon: the one it names; it takes any other its class wields

        internal Wish(Adventurer customer, GearSlot slot, Armour weight) { Customer = customer; Slot = slot; Weight = weight; }
        internal Wish(Adventurer customer, WeaponFamily family) { Customer = customer; ForWeapon = true; Family = family; }

        public bool SameAs(Wish o) => o != null && o.Customer == Customer && o.ForWeapon == ForWeapon && (ForWeapon || o.Slot == Slot);
    }

    public enum WishAnswer { Buys, Gone, NotForMe, NotAppraised, TooDear, CannotPay }

    // The hand to hand sale (author, 2026-12-26): the Boss brings out of the storeroom what the shop does not show, sets a price and the
    // customer decides. A receptionist only sells what is on display. The piece stays in the storeroom's list until it is paid,
    // so one that is not sold is back where it was, saved game included.
    public static class HandSaleTuning
    {
        public const int MaxWishes = 2;      // a customer told no asks for one thing more, then leaves
        public const int MaxOffers = 3;      // prices or pieces turned down before it gives up
        public const float WaitSeconds = 60; // real time for the Boss to go to the storeroom and come back
        public const int ForgottenWeight = 1; // the grudge of who was told to wait and nobody came back
        public const Rarity WeaponWish = Rarity.Uncommon; // who holds less than this looks for a better weapon
    }

    public partial class Guild
    {
        // The first thing this adventurer would ask for that is not on display and it could pay, or null. It says nothing about the storeroom.
        public Wish NextWish(Adventurer a, IReadOnlyCollection<Wish> refused = null)
        {
            if (a == null || a == PlayerAdventurer || a.ClassPending || CrownRunsShop || !GuildShopOpen && !CounterApprovalNeeded) return null;
            bool Refused(Wish w)
            {
                if (refused != null)
                    foreach (var r in refused) if (r.SameAs(w)) return true;
                return false;
            }
            if ((a.MainHand == null || a.MainHand.Rarity < HandSaleTuning.WeaponWish) && ClassWeapons.Of(a.Class).Count > 0
                && WouldSpendOnGear(a, (int)Math.Round(WeaponValue.RarityMedian(a.MainHand == null ? Rarity.Common : HandSaleTuning.WeaponWish) * PriceIndex))
                && !SaleList.Exists(o => o?.Weapon != null && WouldWield(a, o.Weapon)))
            {
                var wish = new Wish(a, a.MainHand != null && a.CanWield(a.MainHand) ? a.MainHand.Family : ClassWeapons.Of(a.Class)[0]);
                if (!Refused(wish)) return wish;
            }
            // Nobody asks for armour in a guild that has never dealt in it: a new Boss cannot afford the Crown's pack yet.
            if (!CrownArmourPack && ArmourStorage.Count == 0 && ArmourSaleList.Count == 0) return null;
            var weight = ArmouryTuning.CrownWeightOf(a);
            foreach (var slot in ArmouryTuning.BuyOrder)
            {
                if (a.Armour[(int)slot] != null || WornArmour.BlockedByDress(a.Armour, slot)
                    || ArmourSaleList.Exists(o => o?.Piece != null && o.Piece.Slot == slot && ArmouryTuning.Takes(a, o.Piece.Weight))
                    || !WouldSpendOnGear(a, ArmouryTuning.BasePrice(weight, slot))) continue;
                var wish = new Wish(a, slot, weight);
                if (!Refused(wish)) return wish;
            }
            return null;
        }

        // The storeroom's pieces that would do, for the list where the Boss picks one.
        public bool Suits(Wish wish, GearItem piece)
        {
            if (wish == null || piece == null) return false;
            var a = wish.Customer;
            if (wish.ForWeapon) return piece.Kind == GearKind.Weapon && piece.Weapon != null && a.CanWield(piece.Weapon)
                && (Weapon.HasHiddenMagic(piece.Weapon) || WouldWield(a, piece.Weapon));
            return piece.Kind == GearKind.Armour && piece.Slot == wish.Slot && ArmouryTuning.Takes(a, piece.Weight)
                && !WornArmour.BlockedByDress(a.Armour, piece.Slot)
                && WornArmour.IsBetter(piece, a.Armour[(int)piece.Slot], WornArmour.AlsoReplaced(a.Armour, piece), a);
        }

        public int HandPrice(GearItem piece) =>
            piece == null ? 0 : piece.Kind == GearKind.Weapon ? SuggestedPrice(piece.Weapon) : SuggestedArmourPrice(piece);

        bool InStoreroom(GearItem piece) => piece.Kind == GearKind.Weapon ? Storage.Contains(piece.Weapon) : ArmourStorage.Contains(piece);

        // What the customer says to this piece at this price. It pays what it can spare and never far over what it believes the piece is worth.
        public WishAnswer AnswerTo(Wish wish, GearItem piece, int price)
        {
            if (wish == null || piece == null || price < 1 || !InStoreroom(piece)) return WishAnswer.Gone;
            if (!Suits(wish, piece)) return WishAnswer.NotForMe;
            if (piece.Kind == GearKind.Weapon && Weapon.HasHiddenMagic(piece.Weapon)) return WishAnswer.NotAppraised;
            // A weapon as in the shop; a piece of armour, whose value anyone can read, against the guild's own suggested price.
            double worth = piece.Kind == GearKind.Weapon ? Math.Max(BelievedValue(piece.Weapon), SuggestedPrice(piece.Weapon)) : SuggestedArmourPrice(piece);
            if (price > worth * DearBand) return WishAnswer.TooDear;
            return CanComfortablyPay(wish.Customer, price) ? WishAnswer.Buys : WishAnswer.CannotPay;
        }

        // Pays, takes it out of the storeroom and puts it on; false when it does not want it.
        public bool SellByHand(Wish wish, GearItem piece, int price, Random rng)
        {
            if (AnswerTo(wish, piece, price) != WishAnswer.Buys) return false;
            var a = wish.Customer;
            int tax = Kingdoms.ApplySaleTax(Kingdom, price), net = price - tax;
            a.Copper -= price;
            Copper += net;
            SaleTaxToday += tax;
            if (piece.Kind == GearKind.Weapon)
            {
                Storage.Remove(piece.Weapon);
                WeaponsSoldToday++;
                WeaponSalesToday += net;
                var (main, off) = BestHands(a, new[] { a.MainHand, a.OffHand, piece.Weapon });
                WieldPurchase(a, main, off, null, rng);
            }
            else
            {
                ArmourStorage.Remove(piece);
                ShopIncomeToday += net;
                WearOrStash(a, piece);
                a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            }
            return true;
        }

        // The Boss said «wait here» and did not come back.
        public void LeftWaiting(Wish wish) =>
            wish?.Customer.Memories.Add(MemoryKind.RefusedByBoss, Memory.BossId, null, Day, Feeling.Grudge, HandSaleTuning.ForgottenWeight);
    }
}

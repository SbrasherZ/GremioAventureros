using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The adventurers' armour (Armoury.cs): slots, quality and price, the Crown's pack, buying, finding and the save.
    public class ArmouryTests
    {
        static Guild NewGuild(int copper = 100000, bool approval = false, bool pack = true) => new Guild
        {
            Copper = copper, Seed = 42, Day = 1, CounterApprovalNeeded = approval, BossAtShop = true, CrownArmourPack = pack,
            Story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json")),
        };

        static Adventurer Add(Guild g, string name, AdventurerClass c = AdventurerClass.Knight, int copper = 100000, string viewer = null)
        {
            var a = new Adventurer(name) { Class = c, Copper = copper, Water = 1, Traits = new List<string>(), ViewerId = viewer };
            a.SetMainJobLevel(MainJob.Blacksmith, 1); // no wish for the cook's book
            g.Adventurers.Add(a);
            return a;
        }

        static GearItem Piece(GearSlot slot, Armour weight, Rarity rarity = Rarity.Common, int seed = 1) => GearItem.OfArmour(slot, weight, rarity, seed);

        static int SeedWithQuality(Func<float, bool> ok) => Enumerable.Range(ArmouryTuning.CrownLooks, 5000).First(s => ok(ArmouryTuning.QualityOf(s)));

        [Test]
        public void EachClassHasItsWeight()
        {
            var expected = new Dictionary<AdventurerClass, Armour>
            {
                [AdventurerClass.Knight] = Armour.Plate, [AdventurerClass.Warrior] = Armour.Plate,
                [AdventurerClass.Thief] = Armour.Leather, [AdventurerClass.Marksman] = Armour.Leather,
                [AdventurerClass.Brawler] = Armour.Cloth, [AdventurerClass.Sorcerer] = Armour.Cloth,
                [AdventurerClass.Warlock] = Armour.Cloth, [AdventurerClass.Healer] = Armour.Cloth,
            };
            foreach (AdventurerClass c in Enum.GetValues(typeof(AdventurerClass)))
            {
                Assert.AreEqual(expected[c], ArmouryTuning.WeightOf(c), c.ToString());
                Assert.IsTrue(ArmouryTuning.CanWear(c, ArmouryTuning.WeightOf(c)), c.ToString());
                Assert.AreEqual(c == AdventurerClass.Warrior || c == AdventurerClass.Knight, ArmouryTuning.CanWear(c, Armour.Plate), c.ToString());
            }
            var tastes = new HashSet<Armour>();
            for (int i = 0; i < 200; i++)
            {
                var a = new Adventurer($"Ana {i}") { Class = AdventurerClass.Warrior };
                Assert.AreEqual(ArmouryTuning.WeightOf(a), ArmouryTuning.WeightOf(new Adventurer(a.Name) { Class = AdventurerClass.Warrior }), "its own taste, always the same");
                Assert.Contains(ArmouryTuning.CrownWeightOf(a), ArmouryTuning.ShopWeights);
                Assert.IsFalse(ArmouryTuning.Takes(a, Armour.Plate) && ArmouryTuning.WeightOf(a) != Armour.Plate);
                tastes.Add(ArmouryTuning.WeightOf(a));
            }
            Assert.AreEqual(3, tastes.Count, "light, medium and heavy warriors");
        }

        [Test]
        public void MarksmanWeightFollowsMainHandAndName()
        {
            const int Count = 200;
            int bowCloth = 0, crossbowCloth = 0;
            var bow = new Weapon { Type = WeaponType.ShortBow, Family = WeaponFamily.Bow, Damage = 10 };
            var crossbow = new Weapon { Type = WeaponType.Crossbow, Family = WeaponFamily.Crossbow, Damage = 10 };
            for (int i = 0; i < Count; i++)
            {
                string name = $"Lyra {i}";
                var aBow = new Adventurer(name) { Class = AdventurerClass.Marksman, MainHand = bow };
                Armour wBow = ArmouryTuning.WeightOf(aBow);
                Assert.IsTrue(wBow is Armour.Cloth or Armour.Leather, "bow Marksman takes Cloth or Leather");
                Assert.AreEqual(wBow, ArmouryTuning.WeightOf(new Adventurer(name) { Class = AdventurerClass.Marksman, MainHand = bow }), "same name always gives the same weight (bow)");
                if (wBow == Armour.Cloth) bowCloth++;

                var aCross = new Adventurer(name) { Class = AdventurerClass.Marksman, MainHand = crossbow };
                Armour wCross = ArmouryTuning.WeightOf(aCross);
                Assert.IsTrue(wCross is Armour.Cloth or Armour.Leather, "crossbow Marksman takes Cloth or Leather");
                Assert.AreEqual(wCross, ArmouryTuning.WeightOf(new Adventurer(name) { Class = AdventurerClass.Marksman, MainHand = crossbow }), "same name always gives the same weight (crossbow)");
                if (wCross == Armour.Cloth) crossbowCloth++;
            }
            Assert.That(bowCloth / (double)Count, Is.InRange(0.55, 0.85), $"bow Marksmen taking Cloth: {bowCloth}/{Count}");
            Assert.That(crossbowCloth / (double)Count, Is.InRange(0.15, 0.45), $"crossbow Marksmen taking Cloth: {crossbowCloth}/{Count}");
        }

        [Test]
        public void QualityComesFromTheSeedAndABetterMetalAlwaysBeatsAWorseOne()
        {
            float min = float.MaxValue, max = 0;
            for (int seed = ArmouryTuning.CrownLooks; seed < ArmouryTuning.CrownLooks + 4000; seed++) // below CrownLooks: the Crown's, all QualityMin
            {
                float q = Piece(GearSlot.Chest, Armour.Plate, Rarity.Common, seed).Quality;
                Assert.That(q, Is.InRange(ArmouryTuning.QualityMin, ArmouryTuning.QualityMax));
                Assert.AreEqual(q, Piece(GearSlot.Feet, Armour.Cloth, Rarity.Epic, seed).Quality, "the seed alone decides it");
                (min, max) = (Math.Min(min, q), Math.Max(max, q));
            }
            Assert.Less(min, 0.86f);
            Assert.AreEqual(ArmouryTuning.QualityMin, ArmouryTuning.QualityOf(ArmouryTuning.CrownSeed), "the Crown's is the least of all");
            Assert.Greater(max, 1.14f);
            Assert.Less(ArmouryTuning.QualityMax / ArmouryTuning.QualityMin, DefenceTuning.TierFactor);
            int best = SeedWithQuality(q => q > 1.145f), worst = SeedWithQuality(q => q < 0.855f);
            foreach (Armour weight in Enum.GetValues(typeof(Armour)))
                for (var r = Rarity.Common; r < Rarity.Mythic; r++)
                {
                    var low = Piece(GearSlot.Chest, weight, r, best);
                    var high = Piece(GearSlot.Chest, weight, r + 1, worst);
                    Assert.Greater(high.PhysicalDefence, low.PhysicalDefence, $"{weight} {r}");
                    Assert.Greater(high.MagicalDefence, low.MagicalDefence, $"{weight} {r}");
                }
        }

        [Test]
        public void ValueIsBasePriceTimesRarityTimesQualityOverTheCrownsToTheFourth()
        {
            var piece = Piece(GearSlot.Chest, Armour.Plate, Rarity.Uncommon, 7);
            double expected = 140 * 5 * 1.5 * Math.Pow(piece.Quality / 0.85f, 4);
            Assert.AreEqual((int)Math.Round(expected), Guild.ArmourValue(piece));
            Assert.AreEqual(Guild.ArmourValue(piece) * 70 / 100, Guild.ArmourCrownCost(piece));
            Assert.AreEqual(0, Guild.ArmourValue(null));
            Assert.AreEqual(0, Guild.ArmourValue(GearItem.OfGarment(GearSlot.Chest, 0, 1)));
            Assert.AreEqual(3.35, Math.Pow(ArmouryTuning.QualityMax / ArmouryTuning.QualityMin, ArmouryTuning.PriceExponent), 0.01, "the best Common against the Crown's");
            var g = NewGuild();
            int[] Row(Armour w) => new[] { GearSlot.Chest, GearSlot.Head, GearSlot.Legs, GearSlot.Hands, GearSlot.Feet }.Select(s => Guild.ArmourValue(g.CrownPiece(w, s))).ToArray();
            CollectionAssert.AreEqual(new[] { 60, 30, 30, 24, 16 }, Row(Armour.Cloth));
            CollectionAssert.AreEqual(new[] { 84, 48, 48, 36, 24 }, Row(Armour.Leather));
            CollectionAssert.AreEqual(new[] { 112, 64, 64, 48, 32 }, Row(Armour.Mail));
            CollectionAssert.AreEqual(new[] { 140, 80, 80, 60, 40 }, Row(Armour.Plate));
        }

        [Test]
        public void ThePackIsBoughtOnceAndOpensTheShop()
        {
            var g = NewGuild(ArmouryTuning.CrownPackCost - 1, pack: false);
            Assert.IsNull(g.CrownPiece(Armour.Plate, GearSlot.Chest));
            Assert.IsFalse(g.BuyArmour(Armour.Plate, GearSlot.Chest));
            Assert.IsFalse(g.TryBuyArmour(Add(g, "Ana"), out _, out _), "nothing is sold before the pack");
            Assert.IsFalse(g.BuyCrownArmourPack(), "one copper short");
            g.Copper++;
            Assert.IsTrue(g.BuyCrownArmourPack());
            Assert.AreEqual((0, true), (g.Copper, g.CrownArmourPack));
            Assert.AreEqual(20, g.ArmourStorage.Select(p => (p.Weight, p.Slot)).Distinct().Count(), "one of every kind reaches the storeroom");
            g.Copper = ArmouryTuning.CrownPackCost * 2;
            Assert.IsFalse(g.BuyCrownArmourPack(), "once");
            Assert.AreEqual(ArmouryTuning.CrownPackCost * 2, g.Copper);
            Assert.IsNotNull(g.CrownPiece(Armour.Plate, GearSlot.Chest));
        }

        [Test]
        public void TheCrownSellsOnePieceOfAKindAlwaysTheLeast()
        {
            var g = NewGuild();
            foreach (var w in ArmouryTuning.ShopWeights)
                foreach (var s in ArmouryTuning.BuyOrder)
                {
                    g.Day++;
                    var piece = g.CrownPiece(w, s);
                    Assert.AreEqual((Rarity.Common, w, s, ArmouryTuning.QualityMin), (piece.Rarity, piece.Weight, piece.Slot, piece.Quality));
                }
            Assert.IsNotNull(g.CrownPiece(Armour.Mail, GearSlot.Chest), "mail too");
        }

        [Test]
        public void TheCrownsPiecesBoughtVaryInLookNotInQuality()
        {
            // The look (cut, colour) is the seed's: every Crown piece used to be seed 0, so every buyer wore the same tunic.
            var g = NewGuild(1000);
            Add(g, "Yo", copper: 10000, viewer: Guild.PlayerViewerId);
            for (int i = 0; i < 8; i++) Assert.IsTrue(g.BuyArmour(Armour.Cloth, GearSlot.Chest));
            var bought = g.PlayerGear.Backpack.Where(p => p != null && p.Slot == GearSlot.Chest).ToList();
            Assert.AreEqual(8, bought.Count);
            Assert.IsTrue(bought.All(p => ArmouryTuning.IsCrownSeed(p.Seed) && p.Quality == ArmouryTuning.QualityMin), "still the least of all");
            Assert.GreaterOrEqual(bought.Select(p => p.Seed).Distinct().Count(), 6, "eight buys, (nearly) eight looks");
            Assert.AreNotEqual(ArmouryTuning.CrownLook(11, 1, 0), ArmouryTuning.CrownLook(12, 1, 0), "two buyers, two looks");
        }

        [Test]
        public void ThePlayerBuysTheCrownsPieceIntoTheBackpack()
        {
            var g = NewGuild(1000);
            var piece = g.CrownPiece(Armour.Leather, GearSlot.Feet);
            g.BossCopper = 100;
            Assert.IsFalse(g.BuyArmour(Armour.Leather, GearSlot.Feet), "the Boss orders them for the storeroom");

            var me = Add(g, "Yo", copper: g.ArmourPrice(piece) - 1, viewer: Guild.PlayerViewerId);
            int till = g.Copper;
            Assert.IsFalse(g.BuyArmour(piece.Weight, piece.Slot));
            me.Copper++;
            g.BossAtShop = false;
            Assert.IsFalse(g.BuyArmour(piece.Weight, piece.Slot), "shop closed");
            g.BossAtShop = true;
            Assert.IsTrue(g.BuyArmour(piece.Weight, piece.Slot));
            int margin = g.ArmourPrice(piece) - Guild.ArmourCrownCost(piece);
            Assert.AreEqual((0, till + margin, margin), (me.Copper, g.Copper, g.ShopIncomeToday));
            Assert.AreEqual(1, g.PlayerGear.Backpack.Count(p => p != null && p.Slot == GearSlot.Feet && p.Weight == Armour.Leather && p.Quality == piece.Quality));
            Assert.IsFalse(g.BuyArmour(Armour.Plate, GearSlot.Stockings), "not sold");
        }

        [Test]
        public void AdventurersBuyTheCrownsPieceChestFirstAndOnlyTheirWeight()
        {
            var g = NewGuild().WithCrownArmour();
            foreach (var c in new[] { AdventurerClass.Knight, AdventurerClass.Thief, AdventurerClass.Healer })
            {
                var a = Add(g, $"Ana {c}", c);
                var bought = new List<GearSlot>();
                while (g.TryBuyArmour(a, out var piece, out int price))
                {
                    bought.Add(piece.Slot);
                    Assert.AreEqual(ArmouryTuning.WeightOf(c), piece.Weight);
                    Assert.AreSame(piece, a.Armour[(int)piece.Slot]);
                    Assert.AreEqual((Rarity.Common, ArmouryTuning.QualityMin), (piece.Rarity, piece.Quality), "rich too: the Crown has no better");
                    Assert.AreEqual(g.ArmourPrice(piece), price);
                }
                CollectionAssert.AreEqual(ArmouryTuning.BuyOrder, bought);
            }
            var pending = Add(g, "Nueva");
            pending.ClassPending = true;
            Assert.IsFalse(g.TryBuyArmour(pending, out _, out _), "no class yet");
        }

        [Test]
        public void TheySaveForTheChestAndPayOnlyComfortably()
        {
            var g = NewGuild().WithCrownArmour();
            int cheapest = g.ArmourPrice(g.CrownPiece(Armour.Plate, GearSlot.Chest));
            var a = Add(g, "Ana", copper: (int)Math.Ceiling(cheapest * Guild.BuyComfort) - 1);
            Assert.IsFalse(g.TryBuyArmour(a, out _, out _), "cheaper slots wait for the chest");
            a.Copper++;
            int till = g.Copper;
            Assert.IsTrue(g.TryBuyArmour(a, out var piece, out int price));
            Assert.AreEqual((GearSlot.Chest, cheapest), (piece.Slot, price));
            Assert.AreEqual(till + price - Kingdoms.ApplySaleTax(g.Kingdom, price), g.Copper, "the Crown was paid with the order");
            Assert.IsTrue(a.Memories.Entries.Exists(m => m.Kind == MemoryKind.Purchase));
        }

        [Test]
        public void AWornPieceIsReplacedOnlyForAClearGain()
        {
            var g = NewGuild();
            var a = Add(g, "Ana");
            foreach (var slot in ArmouryTuning.BuyOrder)
                a.Armour[(int)slot] = Piece(slot, Armour.Cloth, Rarity.Common, SeedWithQuality(q => q > 1.1f));
            Assert.IsFalse(g.TryBuyArmour(a, out _, out _), "nothing on the counter");
            foreach (var slot in ArmouryTuning.BuyOrder)
                a.Armour[(int)slot] = Piece(slot, Armour.Plate, Rarity.Common, SeedWithQuality(q => q > 1.1f));
            var close = Piece(GearSlot.Chest, Armour.Plate, Rarity.Common, SeedWithQuality(q => q > 1.14f));
            g.ArmourStorage.Add(close);
            Assert.IsTrue(g.PutArmourOnSale(close, 50));
            Assert.IsFalse(g.TryBuyArmour(a, out _, out _), "not a tenth better");
            Assert.IsTrue(g.TakeArmourOffSale(g.ArmourSaleList[0]));
            var steel = Piece(GearSlot.Legs, Armour.Plate, Rarity.Uncommon, SeedWithQuality(q => q > 1.1f));
            g.ArmourStorage.Add(steel);
            Assert.IsTrue(g.PutArmourOnSale(steel, 500));
            int till = g.Copper, purse = a.Copper;
            var old = a.Armour[(int)GearSlot.Legs];
            Assert.IsTrue(g.TryBuyArmour(a, out var bought, out int price));
            Assert.AreSame(steel, bought);
            Assert.AreSame(steel, a.Armour[(int)GearSlot.Legs]);
            int tax = Kingdoms.ApplySaleTax(g.Kingdom, price);
            Assert.AreEqual(till + price - tax, g.Copper);
            Assert.AreEqual(purse - price + Guild.MerchantArmourPay(old), a.Copper, "the old Common one goes to the merchant");
            Assert.IsEmpty(g.ArmourSaleList);
        }

        [Test]
        public void AViewersAdventurerQueuesBuysAndARejectionLeavesItWithout()
        {
            var g = NewGuild(approval: true).WithCrownArmour();
            var viewer = Add(g, "Tobias", viewer: "tobias");
            Assert.IsFalse(g.TryBuyArmour(viewer, out _, out _), "it has to ask");
            var offer = g.NextTradeAsker(new Dictionary<Adventurer, double>(), 1, _ => true);
            Assert.AreSame(viewer, offer.Adventurer);
            Assert.AreEqual((false, GearSlot.Chest, Armour.Plate), (offer.Selling, offer.Armour.Slot, offer.Armour.Weight));
            // Rejected: nothing happens to it but the wait before it may ask again.
            var waits = new Dictionary<Adventurer, double> { [viewer] = 1.5 };
            Assert.IsNull(g.NextTradeAsker(waits, 1.4, _ => true));
            Assert.IsTrue(viewer.Armour.All(p => p == null));
            Assert.AreEqual(100000, viewer.Copper);
            // Accepted: worn at once and paid.
            offer = g.NextTradeAsker(waits, 1.5, _ => true);
            Assert.IsNull(g.TradeBlocker(offer));
            Assert.IsTrue(g.AcceptTrade(offer));
            Assert.AreSame(offer.Armour, viewer.Armour[(int)GearSlot.Chest]);
            Assert.AreEqual(100000 - offer.Price, viewer.Copper);
            Assert.AreEqual("Ya no puede comprarlo", g.TradeBlocker(offer), "it wears one now");
            Assert.IsFalse(g.AcceptTrade(offer));
            // With a receptionist nobody asks.
            g.CounterApprovalNeeded = false;
            Assert.IsNull(g.NextTradeOffer(viewer));
            Assert.IsTrue(g.TryBuyArmour(viewer, out var next, out _));
            Assert.AreEqual(GearSlot.Head, next.Slot);
        }

        [Test]
        public void AnArmourOfferChangedSinceItWasMadeIsBlocked()
        {
            var g = NewGuild(approval: true).WithCrownArmour();
            var a = Add(g, "Ana");
            var offer = g.NextTradeOffer(a);
            g.Day++;
            Assert.IsNull(g.TradeBlocker(offer), "the same piece every day");
            a.Armour[(int)GearSlot.Chest] = Piece(GearSlot.Chest, Armour.Plate);
            Assert.AreEqual("Ya no puede comprarlo", g.TradeBlocker(offer), "it found one meanwhile");
            offer = g.NextTradeOffer(a);
            a.Copper = offer.Price - 1;
            Assert.AreEqual("Ya no le alcanza el dinero", g.TradeBlocker(offer));
        }

        // The Boss never answers: every request lasts its 180 s, one at a time, and whoever asked waits half a day.
        [Test]
        public void ThirtyAskersAllGetTheirTurnAndTheNeedyGoFirst()
        {
            var g = NewGuild(approval: true).WithCrownArmour().WithShelves(ShowcaseTuning.CanteenId, NeedsTuning.WheatId);
            for (int i = 0; i < 30; i++) Add(g, $"Ana {i}", viewer: i % 2 == 0 ? $"v{i}" : null);
            var waits = new Dictionary<Adventurer, double>();
            var turns = g.Adventurers.ToDictionary(a => a, _ => 0);
            double now = 1, each = (180 + 15) / Guild.DaySeconds, longest = 0;
            var last = g.Adventurers.ToDictionary(a => a, _ => 1.0);
            for (int i = 0; i < 300; i++, now += each)
            {
                if (i == 100) g.Adventurers[29].Water = 0;
                var offer = g.NextTradeAsker(waits, now, _ => true);
                Assert.IsNotNull(offer);
                if (i >= 100 && g.Adventurers[29].Water == 0 && turns[g.Adventurers[29]] < 100)
                {
                    if (!waits.TryGetValue(g.Adventurers[29], out double until) || now >= until)
                    {
                        Assert.AreSame(g.Adventurers[29], offer.Adventurer, "no canteen: first");
                        g.Adventurers[29].Water = 1;
                    }
                }
                turns[offer.Adventurer]++;
                longest = Math.Max(longest, now - last[offer.Adventurer]);
                last[offer.Adventurer] = now;
                waits[offer.Adventurer] = now + each + 0.5;
            }
            TestContext.WriteLine($"nobody answered: turns {turns.Values.Min()}-{turns.Values.Max()} of 300, longest wait {longest:0.0} days");
            var cook = g.Adventurers[7];
            cook.SetMainJobLevel(MainJob.Blacksmith, 0);
            cook.SetMainJobLevel(MainJob.Cook, 1);
            waits.Remove(cook);
            waits[g.Adventurers[3]] = double.MinValue; // has waited longer than anyone
            Assert.AreSame(cook, g.NextTradeAsker(waits, now, _ => true).Adventurer, "a cook out of wheat before the rest");
            Assert.AreNotSame(cook, g.NextTradeAsker(waits, now, a => a != cook).Adventurer, "only the free ones");
            Assert.GreaterOrEqual(turns.Values.Min(), 9, "a fair round of 30 in 300 turns");
            Assert.LessOrEqual(longest, 30 * each + 1);
        }

        [Test]
        public void ArmourCountsInPowerAndInTheArenaAndEmptySlotsDoNot()
        {
            var bare = new Adventurer("Ana") { Class = AdventurerClass.Knight, MainHand = new Weapon { Type = WeaponType.Sword, Damage = 10 } };
            var worn = new Adventurer("Bea") { Class = AdventurerClass.Knight, MainHand = bare.MainHand };
            double last = Guild.Power(bare);
            Assert.AreEqual(last, Guild.Power(worn));
            Assert.AreEqual(0f, new EnemySpec { Species = Species.Goblin, Duelist = OutingRules.Companion(bare) }.PhysicalDefence);
            foreach (var slot in ArmouryTuning.BuyOrder)
            {
                worn.Armour[(int)slot] = Piece(slot, Armour.Plate);
                Assert.Greater(Guild.Power(worn), last, slot.ToString());
                last = Guild.Power(worn);
            }
            float defence = worn.Armour.Sum(p => p.PhysicalDefence);
            Assert.AreEqual(Math.Sqrt(1 / (1 - DefenceRules.Reduction(defence))), Guild.Power(worn) / Guild.Power(bare), 1e-4);
            var spec = new EnemySpec { Species = Species.Goblin, Duelist = OutingRules.Companion(worn) };
            Assert.AreEqual(defence, spec.PhysicalDefence, 1e-3f);
            Assert.AreEqual(worn.Armour.Sum(p => p.MagicalDefence), spec.MagicalDefence, 1e-3f);
            Assert.AreEqual(((Armour?)Armour.Plate, 1), WornArmour.Set(worn.Armour));
            Assert.IsNull(WornArmour.Set(bare.Armour).weight);
        }

        [Test]
        public void ArmourDropsAtItsOwnChanceInTheClassWeightAndBetterIsWorn()
        {
            var job = new Mission("Encargo", Rank.F, false, 100);
            var dungeon = new Mission("Mazmorra", Rank.F, true, 100);
            foreach (var (m, expected) in new[] { (job, ArmouryTuning.JobLootChance), (dungeon, ArmouryTuning.DungeonLootChance) })
            {
                var rng = new Random(7);
                int drops = 0;
                var slots = new HashSet<GearSlot>();
                for (int i = 0; i < 4000; i++)
                {
                    var g = new Guild { Copper = 10000 };
                    var a = new Adventurer("Ana") { Class = AdventurerClass.Thief, Traits = new List<string>() };
                    var piece = g.DistributeArmour(a, m, rng);
                    if (piece == null) continue;
                    drops++;
                    slots.Add(piece.Slot);
                    Assert.AreEqual(Armour.Leather, piece.Weight);
                    Assert.AreNotEqual(ArmouryTuning.CrownSeed, piece.Seed);
                    Assert.AreSame(piece, a.Armour[(int)piece.Slot], "an empty slot takes it");
                    Assert.AreEqual(0, a.Copper);
                }
                Assert.AreEqual(expected, drops / 4000.0, 0.025);
                Assert.AreEqual(GearTuning.SlotCount, slots.Count);
            }
            Assert.IsNull(new Guild().DistributeArmour(new Adventurer("Ana"), new Mission("Viaje", Rank.F, false, 0) { Personal = true }, new Random(1)));
        }

        [Test]
        public void OnlyMoreDefenceReplacesAndTheLeftoverIsSold()
        {
            var m = new Mission("Mazmorra", Rank.A, true, 100);
            var rng = new Random(3);
            var g = new Guild { Copper = 10000000, WeaponBuyShare = Guild.MaxWeaponBuyShare };
            var a = new Adventurer("Ana") { Class = AdventurerClass.Knight, Traits = new List<string>() };
            int replaced = 0, sameMetal = 0, left = 0;
            for (int i = 0; i < 400; i++)
            {
                var before = (GearItem[])a.Armour.Clone();
                int copper = a.Copper, stored = g.ArmourStorage.Count;
                var piece = g.DistributeArmour(a, m, rng);
                if (piece == null) continue;
                var old = before[(int)piece.Slot];
                bool better = old == null || piece.PhysicalDefence + piece.MagicalDefence > old.PhysicalDefence + old.MagicalDefence;
                Assert.AreSame(better ? piece : old, a.Armour[(int)piece.Slot]);
                var gone = better ? old : piece;
                if (better && old != null) { replaced++; if (old.Rarity == piece.Rarity) sameMetal++; }
                if (gone == null) { Assert.AreEqual(copper, a.Copper); continue; }
                left++;
                bool bought = gone.Rarity >= g.WeaponBuyMinRarity && gone.Rarity < Rarity.Legendary && stored < Guild.WeaponStorageCapacity;
                Assert.AreEqual(stored + (bought ? 1 : 0), g.ArmourStorage.Count);
                Assert.AreEqual(copper + (bought ? (int)Math.Round(Guild.ArmourValue(gone) * g.WeaponBuyShare / 100.0) : Guild.MerchantArmourPay(gone)), a.Copper);
            }
            Assert.Greater(replaced, 0);
            Assert.Greater(sameMetal, 0, "the same metal with more defence replaces it");
            Assert.Greater(left, 20);
            // A tie stays.
            var twin = Piece(GearSlot.Head, Armour.Plate, Rarity.Rare, 5);
            Assert.IsFalse(WornArmour.IsBetter(twin, Piece(GearSlot.Head, Armour.Plate, Rarity.Rare, 5)));
        }

        [Test]
        public void TheWeaponRollKeepsItsDraws()
        {
            var m = new Mission("Mazmorra", Rank.C, true, 100);
            var (one, two) = (new Guild { Copper = 1000 }, new Guild { Copper = 1000 });
            var (a, b) = (new Adventurer("Ana") { Traits = new List<string>() }, new Adventurer("Ana") { Traits = new List<string>() });
            var found = new Weapon[2];
            for (int seed = 0; seed < 50; seed++)
            {
                found[0] = one.DistributeLoot(a, m, new Random(seed));
                var rng = new Random(seed);
                found[1] = two.DistributeLoot(b, m, rng);
                two.DistributeArmour(b, m, rng);
                Assert.AreEqual(found[0]?.Damage, found[1]?.Damage);
            }
        }

        [Test]
        public void AFoundWeaponIsOfTheClassAndIsEquippedOnlyIfBetter()
        {
            var m = new Mission("Mazmorra", Rank.C, true, 100);
            foreach (AdventurerClass c in Enum.GetValues(typeof(AdventurerClass)))
            {
                var g = new Guild { Copper = 1000000 };
                var a = new Adventurer("Ana") { Class = c, Traits = new List<string>() };
                var rng = new Random(17);
                int kept = 0, left = 0;
                for (int i = 0; i < 120; i++)
                {
                    var (main, off) = (a.MainHand, a.OffHand);
                    double before = Guild.WieldedDamage(a);
                    var w = g.DistributeLoot(a, m, rng);
                    if (w == null) continue;
                    Assert.IsTrue(a.CanWield(w), $"{c} found a {w.Family}");
                    if (a.MainHand == w || a.OffHand == w) { kept++; Assert.Greater(Guild.WieldedDamage(a), before); }
                    else { left++; Assert.AreEqual((main, off), (a.MainHand, a.OffHand)); }
                }
                Assert.Greater(kept, 0, c.ToString());
                Assert.Greater(left, 0, c.ToString());
            }
        }

        [Test]
        public void ASettledOutingGivesItsCompanionsArmour()
        {
            int found = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var g = new Guild { Copper = 10000 };
                var party = new[] { new Adventurer("Aldric") { Class = AdventurerClass.Warrior }, new Adventurer("Kaede") { Class = AdventurerClass.Sorcerer } };
                g.Adventurers.AddRange(party);
                var o = g.SettleOuting(new Outing(new Mission("Mazmorra", Rank.F, true, 100), party, 1), true, new[] { party[1] }, new Random(seed));
                Assert.IsFalse(o.FoundArmour.ContainsKey(party[1]), "whoever fell finds nothing");
                foreach (var pair in o.FoundArmour)
                {
                    found++;
                    Assert.AreSame(pair.Value, pair.Key.Armour[(int)pair.Value.Slot]);
                }
            }
            Assert.That(found, Is.InRange(8, 30));
        }

        [Test]
        public void TheBossListsTakesOffAndSellsStoredArmour()
        {
            var g = NewGuild(0);
            var piece = Piece(GearSlot.Chest, Armour.Plate, Rarity.Rare, 9);
            Assert.AreEqual(0, g.SellArmour(piece), "not in the storeroom");
            g.ArmourStorage.Add(piece);
            Assert.IsTrue(g.PutArmourOnSale(piece, g.SuggestedArmourPrice(piece)));
            Assert.IsEmpty(g.ArmourStorage);
            Assert.IsTrue(g.TakeArmourOffSale(g.ArmourSaleList[0]));
            Assert.AreEqual((1, 0), (g.ArmourStorage.Count, g.ArmourSaleList.Count));
            Assert.AreEqual(Guild.MerchantArmourPay(piece), g.SellArmour(piece));
            Assert.AreEqual(Guild.MerchantArmourPay(piece), g.Copper);
        }

        [Test]
        public void EverythingSurvivesASaveAndOlderSavesStartBare()
        {
            var g = NewGuild();
            var a = Add(g, "Ana");
            a.Armour[(int)GearSlot.Chest] = Piece(GearSlot.Chest, Armour.Plate, Rarity.Uncommon, 77);
            a.Armour[(int)GearSlot.Feet] = Piece(GearSlot.Feet, Armour.Leather, Rarity.Common, 78);
            g.ArmourStorage.Add(Piece(GearSlot.Head, Armour.Cloth, Rarity.Rare, 79));
            g.ArmourSaleList.Add(new ArmourOffer { Piece = Piece(GearSlot.Hands, Armour.Plate, Rarity.Epic, 80), Price = 1234 });
            string text = SaveFormat.Write(SaveFormat.Capture(g));
            var r = SaveFormat.Restore(SaveFormat.Read(text));
            var b = r.Adventurers.Single(x => x.Name == "Ana");
            void Same(GearItem x, GearItem y) => Assert.AreEqual((x.Slot, x.Weight, x.Rarity, x.Seed, x.Quality), (y.Slot, y.Weight, y.Rarity, y.Seed, y.Quality));
            Same(a.Armour[(int)GearSlot.Chest], b.Armour[(int)GearSlot.Chest]);
            Same(a.Armour[(int)GearSlot.Feet], b.Armour[(int)GearSlot.Feet]);
            Assert.AreEqual(3, b.Armour.Count(p => p == null));
            Assert.IsTrue(r.CrownArmourPack);
            Same(g.ArmourStorage[0], r.ArmourStorage.Single());
            Same(g.ArmourSaleList[0].Piece, r.ArmourSaleList.Single().Piece);
            Assert.AreEqual(1234, r.ArmourSaleList[0].Price);

            // 63: the Knight's plate was only drawn; nothing is worn and the pack is not bought.
            string old = text.Replace($"\"Version\":{SaveFormat.Version}", "\"Version\":63");
            StringAssert.Contains("\"Version\":63", old);
            var oldData = SaveFormat.Read(old);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var bare = SaveFormat.Restore(oldData);
            Assert.IsTrue(bare.Adventurers.All(x => x.Armour.All(p => p == null)));
            Assert.AreEqual((false, 0, 0), (bare.CrownArmourPack, bare.ArmourStorage.Count, bare.ArmourSaleList.Count));

            // A hand-edited save: a piece in another slot is dropped.
            var data = SaveFormat.Capture(g);
            (data.Adventurers[0].Armour[0], data.Adventurers[0].Armour[1]) = (data.Adventurers[0].Armour[1], data.Adventurers[0].Armour[0]);
            Assert.IsNull(SaveFormat.Restore(data).Adventurers[0].Armour[0]);
        }

        [Test]
        public void TheAnnouncementSaysWhatTheyDidWithIt()
        {
            var a = new Adventurer("Tobias");
            var chest = Piece(GearSlot.Chest, Armour.Plate);
            Assert.AreEqual("encontró un peto de hierro (Común) y lo dejó para vender", GearText.FoundPhrase(a, chest));
            a.Armour[(int)GearSlot.Chest] = chest;
            Assert.AreEqual("encontró un peto de hierro (Común) y se lo puso", GearText.FoundPhrase(a, chest));
            var boots = Piece(GearSlot.Feet, Armour.Leather, Rarity.Rare);
            a.Armour[(int)GearSlot.Feet] = boots;
            Assert.AreEqual("encontró unas botas de cuero (Raro) y se las puso", GearText.FoundPhrase(a, boots));
            Assert.AreEqual("un sombrero (Común)", GearText.ArmourPhrase(Piece(GearSlot.Head, Armour.Cloth)));
            Assert.AreEqual("una túnica (Común)", GearText.ArmourPhrase(Piece(GearSlot.Chest, Armour.Cloth)));
            Assert.AreEqual("unos guantes de tela (Épico)", GearText.ArmourPhrase(Piece(GearSlot.Hands, Armour.Cloth, Rarity.Epic)));
            var axe = new Weapon { Type = WeaponType.Axe, Rarity = Rarity.Uncommon, Material = 1, Damage = 10 };
            Assert.AreEqual("encontró Hacha de acero (Poco común) y la dejó para vender", GearText.FoundPhrase(a, axe));
            a.Equip(axe);
            Assert.AreEqual("encontró Hacha de acero (Poco común) y la equipó", GearText.FoundPhrase(a, axe));
        }

        [Test]
        public void StatAndWeaponAffinityGuideArmourChoice()
        {
            // Agile Warrior with a bow or Dexterity-aligned weapon leans toward Leather; heavy shielded/2H Warrior leans toward Plate.
            var dexWarrior = new Adventurer("DexW") { Class = AdventurerClass.Warrior };
            dexWarrior.Equip(new Weapon { Type = WeaponType.Dagger, Damage = 10 });
            Assert.AreEqual(Armour.Leather, ArmouryTuning.WeightOf(dexWarrior));

            var heavyWarrior = new Adventurer("DexW") { Class = AdventurerClass.Warrior };
            heavyWarrior.Equip(new Weapon { Type = WeaponType.Sword, Damage = 12 }, new Weapon { Type = WeaponType.Shield, Damage = 4 });
            Assert.AreEqual(Armour.Plate, ArmouryTuning.WeightOf(heavyWarrior));

            // Caster values MagicalDefence higher so Cloth fits Mage better than an unspecialized Plate Knight prefers Cloth.
            var mage = new Adventurer("Lia") { Class = AdventurerClass.Sorcerer };
            var knight = new Adventurer("Bor") { Class = AdventurerClass.Knight };
            var mageRobe = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Uncommon, 1);
            var knightRobe = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Uncommon, 1);
            Assert.Greater(WornArmour.ScoreFor(mageRobe, mage), WornArmour.ScoreFor(knightRobe, knight));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class KingdomTests
    {
        static readonly KingdomId[] AllIds = (KingdomId[])Enum.GetValues(typeof(KingdomId));

        [Test]
        public void EveryKingdomHasNonEmptySpanishTextsAndPlayableExcludesNone()
        {
            Assert.AreEqual(AllIds.Length, Kingdoms.All.Count);
            Assert.AreEqual(5, Kingdoms.Playable.Count);
            Assert.IsFalse(Kingdoms.IsPlayable(KingdomId.None));

            foreach (var id in AllIds)
            {
                var info = Kingdoms.Of(id);
                Assert.AreEqual(id, info.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.Name), $"{id} Name");
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.Capital), $"{id} Capital");
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.Description), $"{id} Description");
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.ProText), $"{id} ProText");
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.ConText), $"{id} ConText");
                Assert.IsNotNull(info.MerchantWeekdays, $"{id} MerchantWeekdays");
                Assert.Greater(info.MerchantWeekdays.Count, 0, $"{id} has at least one merchant day");
                if (id != KingdomId.None) Assert.IsTrue(Kingdoms.IsPlayable(id), id.ToString());
            }

            foreach (var info in Kingdoms.Playable)
                Assert.AreNotEqual(KingdomId.None, info.Id);

            Assert.AreEqual(("Corvenna", "Arcaluz"), (Kingdoms.Of(KingdomId.Corvenna).Name, Kingdoms.Of(KingdomId.Corvenna).Capital));
            Assert.AreEqual(("Marhold", "Durnhal"), (Kingdoms.Of(KingdomId.Marhold).Name, Kingdoms.Of(KingdomId.Marhold).Capital));
            Assert.AreEqual(("Liga de Ondar", "Albamar"), (Kingdoms.Of(KingdomId.Ondar).Name, Kingdoms.Of(KingdomId.Ondar).Capital));
            Assert.AreEqual(("Selvarda", "Velacor"), (Kingdoms.Of(KingdomId.Selvarda).Name, Kingdoms.Of(KingdomId.Selvarda).Capital));
            Assert.AreEqual(("Ascuria", "Ceniza Negra"), (Kingdoms.Of(KingdomId.Ascuria).Name, Kingdoms.Of(KingdomId.Ascuria).Capital));
            StringAssert.Contains("próximamente", Kingdoms.Of(KingdomId.Ondar).ProText);

            // Unknown enum values fall back safely to None.
            Assert.AreEqual(KingdomId.None, Kingdoms.Of((KingdomId)(-1)).Id);
            Assert.AreEqual(KingdomId.None, Kingdoms.Of((KingdomId)99).Id);
        }

        [Test]
        public void NoneIsNeutralForOldSaves()
        {
            Assert.AreEqual(0, (int)KingdomId.None, "CLR default for old saves must be None");
            var none = Kingdoms.Of(KingdomId.None);

            Assert.AreEqual(Guild.SaleTax, none.SaleTax, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.ContractCountMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.ContractPayMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.OreChanceMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.WoodYieldMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.BuildingCostMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralBonus, none.LoanInterestBonus);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.PlayerSaleMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.CombatXpMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.EnemyHealthMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralMultiplier, none.TouristMultiplier, 1e-12);
            Assert.IsFalse(none.MoreTourists);
            Assert.IsTrue(Kingdoms.IsMerchantDay(KingdomId.None, Kingdoms.Monday));
            Assert.IsFalse(Kingdoms.IsMerchantDay(KingdomId.None, Kingdoms.Friday));

            Assert.AreEqual(400, Kingdoms.ApplyContractPay(KingdomId.None, 400));
            Assert.AreEqual(20, Kingdoms.ApplyLoanRate(KingdomId.None, 20));
            Assert.AreEqual(250, Kingdoms.ApplySalePrice(KingdomId.None, 250));
            Assert.AreEqual(150, Kingdoms.ApplyBuildingCost(KingdomId.None, 150));
            Assert.AreEqual(7, Kingdoms.ApplyWoodUnits(KingdomId.None, 7));
            Assert.AreEqual(GatherTuning.OreDropChance, Kingdoms.ApplyOreChance(KingdomId.None, GatherTuning.OreDropChance), 1e-12);
            Assert.AreEqual(16, Kingdoms.ApplyCombatXp(KingdomId.None, 16));
            Assert.AreEqual(48, Kingdoms.ApplyEnemyHealth(KingdomId.None, 48));
            Assert.AreEqual(48f, Kingdoms.ApplyEnemyHealth(KingdomId.None, 48f), 1e-6f);
            Assert.AreEqual(4, Kingdoms.ApplyContractsPerWave(KingdomId.None, 4));
        }

        [Test]
        public void SaleTaxesMatchDesignAndRoundAwayFromZero()
        {
            Assert.AreEqual(Kingdoms.CorvennaSaleTax, Kingdoms.Of(KingdomId.Corvenna).SaleTax, 1e-12);
            Assert.AreEqual(Kingdoms.MarholdSaleTax, Kingdoms.Of(KingdomId.Marhold).SaleTax, 1e-12);
            Assert.AreEqual(Kingdoms.OndarSaleTax, Kingdoms.Of(KingdomId.Ondar).SaleTax, 1e-12);
            Assert.AreEqual(Kingdoms.SelvardaSaleTax, Kingdoms.Of(KingdomId.Selvarda).SaleTax, 1e-12);
            Assert.AreEqual(Kingdoms.AscuriaSaleTax, Kingdoms.Of(KingdomId.Ascuria).SaleTax, 1e-12);

            Assert.AreEqual(7, Kingdoms.ApplySaleTax(KingdomId.Corvenna, 100));
            Assert.AreEqual(4, Kingdoms.ApplySaleTax(KingdomId.Corvenna, 50)); // 3.5 -> 4
            Assert.AreEqual(5, Kingdoms.ApplySaleTax(KingdomId.Marhold, 100));
            Assert.AreEqual(3, Kingdoms.ApplySaleTax(KingdomId.Ondar, 100));
            Assert.AreEqual(1, Kingdoms.ApplySaleTax(KingdomId.Ondar, 17));    // 0.51 -> 1
            Assert.AreEqual(0, Kingdoms.ApplySaleTax(KingdomId.Ondar, 15));    // 0.45 -> 0
            Assert.AreEqual(5, Kingdoms.ApplySaleTax(KingdomId.Selvarda, 100));
            Assert.AreEqual(8, Kingdoms.ApplySaleTax(KingdomId.Ascuria, 100));
        }

        [Test]
        public void CorvennaRaisesContractsAndCutsPayWithAwayFromZeroRounding()
        {
            var info = Kingdoms.Of(KingdomId.Corvenna);
            Assert.AreEqual(Kingdoms.CorvennaContractCountMultiplier, info.ContractCountMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.CorvennaContractPayMultiplier, info.ContractPayMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralBonus, info.LoanInterestBonus);

            Assert.AreEqual(13, Kingdoms.ApplyContractsPerWave(KingdomId.Corvenna, 10));
            Assert.AreEqual(7, Kingdoms.ApplyContractsPerWave(KingdomId.Corvenna, 5));  // 6.5 -> 7
            Assert.AreEqual(5, Kingdoms.ApplyContractsPerWave(KingdomId.Corvenna, 4));  // 5.2 -> 5
            Assert.AreEqual(4, Kingdoms.ApplyContractsPerWave(KingdomId.Corvenna, 3));  // 3.9 -> 4
            Assert.AreEqual(3, Kingdoms.ApplyContractsPerWave(KingdomId.Corvenna, 2));  // 2.6 -> 3
            Assert.AreEqual(5, Kingdoms.ApplyContractsPerWave(KingdomId.Marhold, 5));

            Assert.AreEqual(85, Kingdoms.ApplyContractPay(KingdomId.Corvenna, 100));
            Assert.AreEqual(340, Kingdoms.ApplyContractPay(KingdomId.Corvenna, 400));
            Assert.AreEqual(9, Kingdoms.ApplyContractPay(KingdomId.Corvenna, 10));      // 8.5 -> 9
            Assert.AreEqual(1, Kingdoms.ApplyContractPay(KingdomId.Corvenna, 1));       // 0.85 -> 1
            Assert.AreEqual(100, Kingdoms.ApplyContractPay(KingdomId.Ascuria, 100));
        }

        [Test]
        public void MarholdBoostsOreChanceAndReducesWoodWithoutLoanDiscount()
        {
            var info = Kingdoms.Of(KingdomId.Marhold);
            Assert.AreEqual(Kingdoms.MarholdOreChanceMultiplier, info.OreChanceMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.MarholdWoodYieldMultiplier, info.WoodYieldMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.NeutralBonus, info.LoanInterestBonus, "old loan discount was removed");

            Assert.AreEqual(0.9375, Kingdoms.ApplyOreChance(KingdomId.Marhold, GatherTuning.OreDropChance), 1e-12);
            Assert.AreEqual(1.0, Kingdoms.ApplyOreChance(KingdomId.Marhold, 0.90), 1e-12, "clamped to 1");

            Assert.AreEqual(8, Kingdoms.ApplyWoodUnits(KingdomId.Marhold, 10));
            Assert.AreEqual(4, Kingdoms.ApplyWoodUnits(KingdomId.Marhold, 5));
            Assert.AreEqual(2, Kingdoms.ApplyWoodUnits(KingdomId.Marhold, 3));          // 2.4 -> 2
            Assert.AreEqual(3, Kingdoms.ApplyWoodUnits(KingdomId.Marhold, 4));          // 3.2 -> 3
            Assert.AreEqual(6, Kingdoms.ApplyWoodUnits(KingdomId.Marhold, 7));          // 5.6 -> 6
            Assert.AreEqual(1, Kingdoms.ApplyWoodUnits(KingdomId.Marhold, 1));          // 0.8 -> 1
            Assert.AreEqual(10, Kingdoms.ApplyWoodUnits(KingdomId.Selvarda, 10));
        }

        [Test]
        public void SelvardaDiscountsBuildingCostsAndLowersOreChance()
        {
            var info = Kingdoms.Of(KingdomId.Selvarda);
            Assert.AreEqual(Kingdoms.SelvardaBuildingCostMultiplier, info.BuildingCostMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.SelvardaOreChanceMultiplier, info.OreChanceMultiplier, 1e-12);

            Assert.AreEqual(40, Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, 50));
            Assert.AreEqual(1200, Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, 1500));
            Assert.AreEqual(2, Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, 3));      // 2.4 -> 2
            Assert.AreEqual(6, Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, 7));      // 5.6 -> 6
            Assert.AreEqual(50, Kingdoms.ApplyBuildingCost(KingdomId.Corvenna, 50));

            Assert.AreEqual(0.675, Kingdoms.ApplyOreChance(KingdomId.Selvarda, GatherTuning.OreDropChance), 1e-12);
            Assert.AreEqual(0.90, Kingdoms.ApplyOreChance(KingdomId.Selvarda, 1.0), 1e-12);
        }

        [Test]
        public void OndarHasTwoMerchantDaysTouristsFlagDearerLoansAndLowerSalePrices()
        {
            var info = Kingdoms.Of(KingdomId.Ondar);
            Assert.AreEqual(Kingdoms.OndarLoanInterestBonus, info.LoanInterestBonus);
            Assert.AreEqual(Kingdoms.OndarPlayerSaleMultiplier, info.PlayerSaleMultiplier, 1e-12);
            Assert.IsTrue(info.MoreTourists);
            Assert.AreEqual(Kingdoms.OndarTouristMultiplier, info.TouristMultiplier, 1e-12);
            Assert.Greater(info.TouristMultiplier, Kingdoms.NeutralMultiplier);

            for (int d = 0; d < CalendarRules.DaysPerWeek; d++)
            {
                bool expectedOndar = d == Kingdoms.Monday || d == Kingdoms.Friday;
                Assert.AreEqual(expectedOndar, Kingdoms.IsMerchantDay(KingdomId.Ondar, d), $"Ondar day {d}");
                Assert.AreEqual(d == Kingdoms.Monday, Kingdoms.IsMerchantDay(KingdomId.Corvenna, d), $"Corvenna day {d}");
            }
            Assert.IsTrue(Kingdoms.IsMerchantDay(KingdomId.Ondar, Kingdoms.Monday + CalendarRules.DaysPerWeek));
            Assert.IsTrue(Kingdoms.IsMerchantDay(KingdomId.Ondar, Kingdoms.Friday - CalendarRules.DaysPerWeek));

            foreach (var id in AllIds)
            {
                if (id == KingdomId.Ondar) continue;
                Assert.IsFalse(Kingdoms.Of(id).MoreTourists, id.ToString());
                Assert.AreEqual(Kingdoms.NeutralMultiplier, Kingdoms.Of(id).TouristMultiplier, 1e-12, id.ToString());
            }

            Assert.AreEqual(23, Kingdoms.ApplyLoanRate(KingdomId.Ondar, 20));
            Assert.AreEqual(13, Kingdoms.ApplyLoanRate(KingdomId.Ondar, 10));
            Assert.AreEqual(20, Kingdoms.ApplyLoanRate(KingdomId.Marhold, 20));

            Assert.AreEqual(90, Kingdoms.ApplySalePrice(KingdomId.Ondar, 100));
            Assert.AreEqual(14, Kingdoms.ApplySalePrice(KingdomId.Ondar, 15));          // 13.5 -> 14
            Assert.AreEqual(5, Kingdoms.ApplySalePrice(KingdomId.Ondar, 5));            // 4.5 -> 5
            Assert.AreEqual(9, Kingdoms.ApplySalePrice(KingdomId.Ondar, 10));
            Assert.AreEqual(100, Kingdoms.ApplySalePrice(KingdomId.Corvenna, 100));
        }

        [Test]
        public void AscuriaBoostsCombatXpAndEnemyHealthWithExactRounding()
        {
            var info = Kingdoms.Of(KingdomId.Ascuria);
            Assert.AreEqual(Kingdoms.AscuriaCombatXpMultiplier, info.CombatXpMultiplier, 1e-12);
            Assert.AreEqual(Kingdoms.AscuriaEnemyHealthMultiplier, info.EnemyHealthMultiplier, 1e-12);

            Assert.AreEqual(115, Kingdoms.ApplyCombatXp(KingdomId.Ascuria, 100));
            Assert.AreEqual(12, Kingdoms.ApplyCombatXp(KingdomId.Ascuria, 10));         // 11.5 -> 12
            Assert.AreEqual(58, Kingdoms.ApplyCombatXp(KingdomId.Ascuria, 50));         // 57.5 -> 58 (no binary-float drift)
            Assert.AreEqual(18, Kingdoms.ApplyCombatXp(KingdomId.Ascuria, 16));         // 18.4 -> 18
            Assert.AreEqual(21, Kingdoms.ApplyCombatXp(KingdomId.Ascuria, 18));         // 20.7 -> 21
            Assert.AreEqual(100, Kingdoms.ApplyCombatXp(KingdomId.Corvenna, 100));

            Assert.AreEqual(110, Kingdoms.ApplyEnemyHealth(KingdomId.Ascuria, 100));
            Assert.AreEqual(6, Kingdoms.ApplyEnemyHealth(KingdomId.Ascuria, 5));        // 5.5 -> 6
            Assert.AreEqual(53, Kingdoms.ApplyEnemyHealth(KingdomId.Ascuria, 48));      // 52.8 -> 53
            Assert.AreEqual(52.8f, Kingdoms.ApplyEnemyHealth(KingdomId.Ascuria, 48f), 1e-4f);
            Assert.AreEqual(100, Kingdoms.ApplyEnemyHealth(KingdomId.Selvarda, 100));
            Assert.AreEqual(48f, Kingdoms.ApplyEnemyHealth(KingdomId.Selvarda, 48f), 1e-6f);
        }

        [Test]
        public void NoHelperReturnsANegativeNumber()
        {
            var ids = new[]
            {
                KingdomId.None, KingdomId.Corvenna, KingdomId.Marhold, KingdomId.Ondar,
                KingdomId.Selvarda, KingdomId.Ascuria, (KingdomId)(-1), (KingdomId)99,
            };
            int[] intInputs = { int.MinValue, -1000, -1, 0, 1, 100 };
            double[] chanceInputs = { double.NaN, double.NegativeInfinity, -5.0, -0.1, 0.0, 0.5, 1.0, 2.5, double.PositiveInfinity };
            float[] floatInputs = { float.NaN, -100f, -1f, 0f, 1f, 50f };

            foreach (var id in ids)
            {
                foreach (int v in intInputs)
                {
                    Assert.GreaterOrEqual(Kingdoms.ApplyContractPay(id, v), 0, $"{id} ApplyContractPay({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplyLoanRate(id, v), 0, $"{id} ApplyLoanRate({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplySalePrice(id, v), 0, $"{id} ApplySalePrice({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplySaleTax(id, v), 0, $"{id} ApplySaleTax({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplyBuildingCost(id, v), 0, $"{id} ApplyBuildingCost({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplyWoodUnits(id, v), 0, $"{id} ApplyWoodUnits({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplyCombatXp(id, v), 0, $"{id} ApplyCombatXp({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplyEnemyHealth(id, v), 0, $"{id} ApplyEnemyHealth({v})");
                    Assert.GreaterOrEqual(Kingdoms.ApplyContractsPerWave(id, v), 0, $"{id} ApplyContractsPerWave({v})");
                }
                foreach (double c in chanceInputs)
                {
                    double result = Kingdoms.ApplyOreChance(id, c);
                    Assert.IsFalse(double.IsNaN(result), $"{id} ApplyOreChance({c})");
                    Assert.GreaterOrEqual(result, 0.0, $"{id} ApplyOreChance({c})");
                    Assert.LessOrEqual(result, 1.0, $"{id} ApplyOreChance({c})");
                }
                foreach (float h in floatInputs)
                {
                    float result = Kingdoms.ApplyEnemyHealth(id, h);
                    Assert.IsFalse(float.IsNaN(result), $"{id} ApplyEnemyHealth({h}f)");
                    Assert.GreaterOrEqual(result, 0f, $"{id} ApplyEnemyHealth({h}f)");
                }
            }
        }

        static NarrativeData MinimalStory() => NarrativeData.Parse(
            "{\"Resources\":["
            + "{\"Id\":\"madera_roble\",\"Unit\":\"tronco\",\"Units\":\"troncos\",\"Price\":20},"
            + "{\"Id\":\"piedra\",\"Unit\":\"piedra\",\"Units\":\"piedras\",\"Price\":20},"
            + "{\"Id\":\"piel_lobo\",\"Unit\":\"piel\",\"Units\":\"pieles\",\"Price\":30},"
            + "{\"Id\":\"hierbas\",\"Unit\":\"hierba\",\"Units\":\"hierbas\",\"Price\":10},"
            + "{\"Id\":\"gel_slime\",\"Unit\":\"gel\",\"Units\":\"geles\",\"Price\":10},"
            + "{\"Id\":\"seda_arana\",\"Unit\":\"seda\",\"Units\":\"sedas\",\"Price\":40},"
            + "{\"Id\":\"pocion_menor\",\"Unit\":\"pocion\",\"Units\":\"pociones\",\"Price\":40,\"Crafted\":true}"
            + "],"
            + "\"Places\":[{\"Kind\":\"job\",\"Name\":\"el bosque\",\"Drop\":\"madera_roble\"}],"
            + "\"Enemies\":[{\"One\":\"un lobo\",\"The\":\"el lobo\",\"Many\":\"lobos\",\"TheMany\":\"los lobos\",\"Drop\":\"piel_lobo\"}]}");

        static string ContractName(Rank r, bool dungeon, bool night) =>
            (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {r}" : $"Encargo {r}");

        [Test]
        public void WiredSaleTaxAppliesPerKingdomOnNpcWeaponSalesAndLeavesNoneUnchanged()
        {
            (int price, int tax, int net) RunNpcShopSale(KingdomId kingdom)
            {
                var g = new Guild { Kingdom = kingdom, Day = 1 };
                var seller = new Adventurer("Vendedor") { Class = AdventurerClass.Warrior, Copper = 0 };
                var buyer = new Adventurer("Comprador") { Class = AdventurerClass.Warrior, Copper = 100000, Traits = new List<string>() };
                g.Adventurers.AddRange(new[] { seller, buyer });
                var shop = new Home { Owner = seller, Plot = 0, IsShop = true };
                var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 5, 5, Rarity.Rare);
                sword.AppraisedValue = 1000;
                shop.Weapons.Add(sword);
                g.Homes.Add(shop);

                for (int seed = 1; seed <= 50; seed++)
                {
                    var sale = g.BuyWeapon(buyer, new Random(seed));
                    if (sale != null)
                        return (sale.Value.price, g.SaleTaxToday, seller.Copper);
                }
                Assert.Fail($"Buyer never bought in {kingdom}");
                return default;
            }

            var none = RunNpcShopSale(KingdomId.None);
            var corvenna = RunNpcShopSale(KingdomId.Corvenna);
            var ondar = RunNpcShopSale(KingdomId.Ondar);
            var ascuria = RunNpcShopSale(KingdomId.Ascuria);

            Assert.AreEqual(none.price, corvenna.price);
            Assert.AreEqual(none.price, ondar.price, "NPC-to-NPC sale price is not reduced by Ondar's player-sale penalty");
            Assert.AreEqual(Kingdoms.ApplySaleTax(KingdomId.None, none.price), none.tax);
            Assert.AreEqual((int)Math.Round(none.price * Guild.SaleTax), none.tax);
            Assert.AreEqual(Kingdoms.ApplySaleTax(KingdomId.Corvenna, corvenna.price), corvenna.tax);
            Assert.AreEqual(Kingdoms.ApplySaleTax(KingdomId.Ondar, ondar.price), ondar.tax);
            Assert.AreEqual(Kingdoms.ApplySaleTax(KingdomId.Ascuria, ascuria.price), ascuria.tax);
            Assert.Greater(ascuria.tax, corvenna.tax);
            Assert.Greater(corvenna.tax, none.tax);
            Assert.Greater(none.tax, ondar.tax);
            Assert.AreEqual(corvenna.price - corvenna.tax, corvenna.net);
            Assert.AreEqual(ondar.price - ondar.tax, ondar.net);
        }

        [Test]
        public void WiredCorvennaPostsMoreContractsAndPaysLessWhileNoneIsUnchanged()
        {
            var none = new Guild { Kingdom = KingdomId.None };
            var corvenna = new Guild { Kingdom = KingdomId.Corvenna };

            Assert.AreEqual(Guild.DailyJobs, none.DailyJobCount);
            Assert.AreEqual(Guild.DailyDungeons, none.DailyDungeonCount);
            Assert.AreEqual(Kingdoms.ApplyContractsPerWave(KingdomId.Corvenna, Guild.DailyJobs), corvenna.DailyJobCount);
            Assert.AreEqual(Kingdoms.ApplyContractsPerWave(KingdomId.Corvenna, Guild.DailyDungeons), corvenna.DailyDungeonCount);
            Assert.Greater(corvenna.DailyJobCount, none.DailyJobCount);
            Assert.Greater(corvenna.DailyDungeonCount, none.DailyDungeonCount);

            // Advance a full day so all four waves post.
            none.Advance(0, new Random(10), ContractName);
            none.Advance(Guild.DaySeconds - 1, new Random(11), ContractName);
            corvenna.Advance(0, new Random(10), ContractName);
            corvenna.Advance(Guild.DaySeconds - 1, new Random(11), ContractName);
            Assert.AreEqual(none.DailyJobCount, none.Board.Count(m => !m.IsDungeon && !m.Night && m.Gathers == null));
            Assert.AreEqual(corvenna.DailyJobCount, corvenna.Board.Count(m => !m.IsDungeon && !m.Night && m.Gathers == null));
            Assert.AreEqual(corvenna.DailyDungeonCount, corvenna.Board.Count(m => m.IsDungeon && !m.Night));

            var noneJob = none.Job(Rank.F, "Encargo");
            var corvJob = corvenna.Job(Rank.F, "Encargo");
            Assert.AreEqual(100, noneJob.Reward);
            Assert.AreEqual(Kingdoms.ApplyContractPay(KingdomId.Corvenna, 100), corvJob.Reward);
            Assert.Less(corvJob.Reward, noneJob.Reward);

            var noneDungeon = none.Dungeon(Rank.F, 1.0, "Mazmorra");
            var corvDungeon = corvenna.Dungeon(Rank.F, 1.0, "Mazmorra");
            Assert.AreEqual(400, noneDungeon.Reward);
            Assert.AreEqual(Kingdoms.ApplyContractPay(KingdomId.Corvenna, 400), corvDungeon.Reward);
            Assert.Less(corvDungeon.Reward, noneDungeon.Reward);

            var noneAsc = none.Ascension(Rank.F, "Ascenso");
            var corvAsc = corvenna.Ascension(Rank.F, "Ascenso");
            Assert.AreEqual(Kingdoms.ApplyContractPay(KingdomId.Corvenna, noneAsc.Reward), corvAsc.Reward);
            Assert.Less(corvAsc.Reward, noneAsc.Reward);
        }

        [Test]
        public void WiredOreChanceRaisesInMarholdLowersInSelvardaAndIsUnchangedForNone()
        {
            const int draws = 6000;
            var vein = new CaveVein { Ore = CaveOre.Copper, ResourceId = Crafting.CopperOreId, Units = 6 };
            var rngDefault = new Random(77);
            var rngNone = new Random(77);
            var rngMarhold = new Random(77);
            var rngSelvarda = new Random(77);

            int oreNone = 0, oreMarhold = 0, oreSelvarda = 0;
            for (int i = 0; i < draws; i++)
            {
                var dDefault = GatheringRules.RollDrop(vein, rngDefault);
                var dNone = GatheringRules.RollDrop(vein, rngNone, GatherTuning.MinLevel, KingdomId.None);
                Assert.AreEqual(dDefault, dNone, "KingdomId.None must match legacy RollDrop draw-for-draw");
                var dMarhold = GatheringRules.RollDrop(vein, rngMarhold, GatherTuning.MinLevel, KingdomId.Marhold);
                var dSelvarda = GatheringRules.RollDrop(vein, rngSelvarda, GatherTuning.MinLevel, KingdomId.Selvarda);

                if (dNone.OreUnits > 0) oreNone++;
                if (dMarhold.OreUnits > 0) oreMarhold++;
                if (dSelvarda.OreUnits > 0) oreSelvarda++;
            }

            Assert.Greater(oreMarhold, oreNone + 300, "Marhold should drop ore noticeably more often");
            Assert.Less(oreSelvarda, oreNone - 150, "Selvarda should drop ore noticeably less often");

            // TryMineCell also passes the kingdom through.
            var cellVein = new CaveVein { Ore = CaveOre.Copper, ResourceId = Crafting.CopperOreId };
            cellVein.Cells.Add((1, 1));
            Assert.IsTrue(GatheringRules.TryMineCell(cellVein, 1, 1, new Random(5), out var mined, GatherTuning.MinLevel, KingdomId.Marhold));
            Assert.IsFalse(mined.IsEmpty);
        }

        [Test]
        public void WiredMarholdReducesWoodYieldInGatherWithoutTouchingStoneOrNone()
        {
            var story = MinimalStory();
            var none = new Guild { Kingdom = KingdomId.None, Story = story };
            var marhold = new Guild { Kingdom = KingdomId.Marhold, Story = story };

            var woodMission = none.Gathering(Rank.F, Guild.WoodId, "Recolectar madera");
            var stoneMission = none.Gathering(Rank.F, Guild.StoneId, "Recolectar piedra");
            var forestJob = none.Job(Rank.F, "Patrulla del bosque");

            var rngWoodNone = new Random(123);
            var rngWoodMarhold = new Random(123);
            int totalWoodNone = 0, totalWoodMarhold = 0;
            for (int i = 0; i < 100; i++)
            {
                int uNone = none.Gather(woodMission, 2, MissionResult.Success, rngWoodNone).Units;
                int uMarhold = marhold.Gather(woodMission, 2, MissionResult.Success, rngWoodMarhold).Units;
                Assert.AreEqual(Kingdoms.ApplyWoodUnits(KingdomId.Marhold, uNone), uMarhold);
                totalWoodNone += uNone;
                totalWoodMarhold += uMarhold;
            }
            Assert.Less(totalWoodMarhold, totalWoodNone);

            // Stone gathering is untouched in Marhold.
            var rngStoneNone = new Random(456);
            var rngStoneMarhold = new Random(456);
            for (int i = 0; i < 50; i++)
                Assert.AreEqual(
                    none.Gather(stoneMission, 2, MissionResult.Success, rngStoneNone).Units,
                    marhold.Gather(stoneMission, 2, MissionResult.Success, rngStoneMarhold).Units);

            // Normal missions whose place drops wood also apply Marhold's wood reduction to wood only.
            var rngJobNone = new Random(789);
            var rngJobMarhold = new Random(789);
            int jobWoodNone = 0, jobWoodMarhold = 0, jobPeltNone = 0, jobPeltMarhold = 0;
            for (int i = 0; i < 100; i++)
            {
                var hNone = none.Gather(forestJob, 2, MissionResult.Success, rngJobNone);
                var hMarhold = marhold.Gather(forestJob, 2, MissionResult.Success, rngJobMarhold);
                jobWoodNone += hNone.Items.Where(x => x.resource.Id == Guild.WoodId).Sum(x => x.units);
                jobWoodMarhold += hMarhold.Items.Where(x => x.resource.Id == Guild.WoodId).Sum(x => x.units);
                jobPeltNone += hNone.Items.Where(x => x.resource.Id == "piel_lobo").Sum(x => x.units);
                jobPeltMarhold += hMarhold.Items.Where(x => x.resource.Id == "piel_lobo").Sum(x => x.units);
            }
            Assert.Less(jobWoodMarhold, jobWoodNone);
            Assert.AreEqual(jobPeltNone, jobPeltMarhold, "non-wood drops are untouched in Marhold");
        }

        [Test]
        public void WiredSelvardaDiscountsBuildingsCasesSitesAndGuildWorksWithNonInflatingRefunds()
        {
            var none = new Guild { Kingdom = KingdomId.None, Copper = 100000 };
            var selvarda = new Guild { Kingdom = KingdomId.Selvarda, Copper = 100000 };

            // Buildings and decorations: charged matches CostOf/DecorationCost, refund never exceeds paid.
            foreach (Building b in Enum.GetValues(typeof(Building)))
            {
                Assert.AreEqual(Guild.Cost(b), none.CostOf(b));
                Assert.AreEqual(Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.Cost(b)), selvarda.CostOf(b));
                Assert.Less(selvarda.CostOf(b), none.CostOf(b));
            }
            Assert.AreEqual(40, none.DecorationCost(40));
            Assert.AreEqual(32, selvarda.DecorationCost(40));

            int beforeBuild = selvarda.Copper;
            Assert.IsTrue(selvarda.Build(Building.DisplayCase));
            Assert.AreEqual(beforeBuild - selvarda.CostOf(Building.DisplayCase), selvarda.Copper);
            Assert.IsTrue(selvarda.Refund(Building.DisplayCase, 0));
            Assert.AreEqual(beforeBuild, selvarda.Copper, "refund must return exactly what was paid, never more");

            // Display case upgrade.
            Assert.IsTrue(none.Build(Building.DisplayCase));
            Assert.IsTrue(selvarda.Build(Building.DisplayCase));
            Assert.AreEqual(Guild.CaseUpgradeCost(1), none.CaseUpgradeCostOf(1));
            Assert.AreEqual(Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.CaseUpgradeCost(1)), selvarda.CaseUpgradeCostOf(1));
            int beforeUpgrade = selvarda.Copper;
            Assert.IsTrue(selvarda.UpgradeCase(0));
            Assert.AreEqual(beforeUpgrade - selvarda.CaseUpgradeCostOf(1), selvarda.Copper);

            // Guild build works on town plots.
            var plan = TownPlan.Generate(1);
            var plot = plan.Plots[0];
            Assert.Less(selvarda.GuildBuildCost(plot).workers, none.GuildBuildCost(plot).workers);
            selvarda.Stock[Guild.WoodId] = 200;
            selvarda.Stock[Guild.StoneId] = 200;
            int beforePlotBuild = selvarda.Copper;
            int expectedWorkers = selvarda.GuildBuildCost(plot).workers;
            Assert.IsTrue(selvarda.StartGuildBuild(plot, 1));
            Assert.AreEqual(beforePlotBuild - expectedWorkers, selvarda.Copper);

            // Guild sites, fair upgrades and demolish refunds.
            selvarda.SetSiteCount(2);
            selvarda.Stock["seda_arana"] = 50;
            var fairCost = selvarda.SiteCostOf(GuildSiteKind.Fair);
            Assert.AreEqual(Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.FairCopper), fairCost.copper);
            int beforeSite = selvarda.Copper;
            Assert.IsTrue(selvarda.StartSite(0, GuildSiteKind.Fair));
            Assert.AreEqual(beforeSite - fairCost.copper, selvarda.Copper);
            selvarda.Sites[0].Building = false;

            var upCost = selvarda.FairUpgradeCostOf(2);
            Assert.AreEqual(Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.FairLevel2Copper), upCost.copper);
            int beforeFairUp = selvarda.Copper;
            Assert.IsTrue(selvarda.StartFairUpgrade(0));
            Assert.AreEqual(beforeFairUp - upCost.copper, selvarda.Copper);

            int totalPaidCopper = fairCost.copper + upCost.copper;
            var expectedRefund = selvarda.SiteDemolishRefundOf(selvarda.Sites[0]);
            Assert.AreEqual(totalPaidCopper / Guild.SiteDemolishRefundDivisor, expectedRefund.copper);
            Assert.LessOrEqual(expectedRefund.copper, totalPaidCopper);
            int beforeDemolish = selvarda.Copper;
            Assert.IsTrue(selvarda.DemolishSite(0));
            Assert.AreEqual(beforeDemolish + expectedRefund.copper, selvarda.Copper);
        }

        [Test]
        public void WiredOndarMerchantRunsMondayAndFridayWhileNoneStaysDailyAndOthersMondayOnly()
        {
            bool[] MerchantDaysForWeek(KingdomId kingdom)
            {
                var g = new Guild { Kingdom = kingdom, Story = MinimalStory(), Seed = 1 };
                var a = new Adventurer("Ana");
                g.Adventurers.Add(a);
                var visited = new bool[CalendarRules.DaysPerWeek];
                for (int d = 0; d < CalendarRules.DaysPerWeek; d++)
                {
                    a.Pack["piel_lobo"] = 2;
                    var dawn = d == 0
                        ? g.Advance(0, new Random(1 + d), ContractName)
                        : g.Advance(Guild.DaySeconds, new Random(1 + d), ContractName);
                    visited[g.Weekday] = dawn.MerchantUnits > 0;
                }
                return visited;
            }

            var noneDays = MerchantDaysForWeek(KingdomId.None);
            var corvennaDays = MerchantDaysForWeek(KingdomId.Corvenna);
            var ondarDays = MerchantDaysForWeek(KingdomId.Ondar);

            Assert.IsTrue(noneDays.All(v => v), "KingdomId.None keeps daily merchant for legacy saves");
            for (int wd = 0; wd < CalendarRules.DaysPerWeek; wd++)
            {
                Assert.AreEqual(wd == Kingdoms.Monday, corvennaDays[wd], $"Corvenna weekday {wd}");
                Assert.AreEqual(wd == Kingdoms.Monday || wd == Kingdoms.Friday, ondarDays[wd], $"Ondar weekday {wd}");
            }
        }

        [Test]
        public void WiredOndarRaisesLoansByThreePointsAndCutsPlayerAndGuildSalesEverywhere()
        {
            var story = MinimalStory();
            var none = new Guild { Kingdom = KingdomId.None, Story = story, Seed = 3, Day = 1, Copper = 10000 };
            var ondar = new Guild { Kingdom = KingdomId.Ondar, Story = story, Seed = 3, Day = 1, Copper = 10000 };

            // Loans: +3 percentage points in Ondar, unchanged in None.
            Assert.AreEqual(20, none.LoanInterest);
            Assert.AreEqual(23, ondar.LoanInterest);
            Assert.AreEqual(600, none.DebtPerLoan);
            Assert.AreEqual(615, ondar.DebtPerLoan);
            Assert.IsTrue(ondar.TakeLoan());
            Assert.AreEqual(615, ondar.Debt);
            ondar.Debt = 0;

            // 1) Stock sold to Crown (StockValue, SaleValue, SellResources match).
            none.Stock["piel_lobo"] = 10;
            ondar.Stock["piel_lobo"] = 10;
            Assert.AreEqual(Kingdoms.ApplySalePrice(KingdomId.Ondar, none.SaleValue), ondar.SaleValue);
            Assert.AreEqual(ondar.StockValue, ondar.SaleValue);
            int noneSoldRes = none.SellResources();
            int ondarSoldRes = ondar.SellResources();
            Assert.AreEqual(Kingdoms.ApplySalePrice(KingdomId.Ondar, noneSoldRes), ondarSoldRes);
            Assert.Less(ondarSoldRes, noneSoldRes);

            // 2) Rare weapon sold to Crown (CrownOffer matches Sell).
            var wNone = WeaponGenerator.Generate(WeaponFamily.Sword, 9, 9, Rarity.Rare);
            var wOndar = WeaponGenerator.Generate(WeaponFamily.Sword, 9, 9, Rarity.Rare);
            none.Storage.Add(wNone);
            ondar.Storage.Add(wOndar);
            Assert.AreEqual(Kingdoms.ApplySalePrice(KingdomId.Ondar, none.CrownOffer(wNone)), ondar.CrownOffer(wOndar));
            Assert.AreEqual(ondar.CrownOffer(wOndar), ondar.Sell(wOndar));
            Assert.Less(ondar.CrownOffer(wOndar), none.CrownOffer(wNone));

            // 3) Guild SaleList weapon sale to NPC.
            Assert.IsTrue(none.Build(Building.ShopCounter));
            Assert.IsTrue(ondar.Build(Building.ShopCounter));
            none.BossAtShop = ondar.BossAtShop = true;
            var sNone = WeaponGenerator.Generate(WeaponFamily.Sword, 12, 12, Rarity.Rare);
            var sOndar = WeaponGenerator.Generate(WeaponFamily.Sword, 12, 12, Rarity.Rare);
            sNone.AppraisedValue = sOndar.AppraisedValue = 1000;
            none.Storage.Add(sNone);
            ondar.Storage.Add(sOndar);
            Assert.IsTrue(none.PutOnSale(sNone, 1000));
            Assert.IsTrue(ondar.PutOnSale(sOndar, 1000));
            var buyerNone = new Adventurer("Comprador") { Class = AdventurerClass.Warrior, Copper = 100000, Traits = new List<string>() };
            var buyerOndar = new Adventurer("Comprador") { Class = AdventurerClass.Warrior, Copper = 100000, Traits = new List<string>() };
            (Weapon weapon, Adventurer seller, int price)? saleNone = null, saleOndar = null;
            for (int seed = 1; seed <= 50 && (saleNone == null || saleOndar == null); seed++)
            {
                if (saleNone == null) saleNone = none.BuyWeapon(buyerNone, new Random(seed));
                if (saleOndar == null) saleOndar = ondar.BuyWeapon(buyerOndar, new Random(seed));
            }
            Assert.IsNotNull(saleNone);
            Assert.IsNotNull(saleOndar);
            Assert.AreEqual(1000, saleNone.Value.price);
            Assert.AreEqual(900, saleOndar.Value.price, "guild SaleList sale pays 10 % less in Ondar");
            Assert.AreEqual(900 - Kingdoms.ApplySaleTax(KingdomId.Ondar, 900), ondar.WeaponSalesToday);

            // 4) Guild DisplayCase supplies sale.
            Assert.IsTrue(none.Build(Building.DisplayCase));
            Assert.IsTrue(ondar.Build(Building.DisplayCase));
            none.Stock["piel_lobo"] = 5;
            ondar.Stock["piel_lobo"] = 5;
            Assert.IsTrue(none.SetStall(0, 0, "piel_lobo"));
            Assert.IsTrue(ondar.SetStall(0, 0, "piel_lobo"));
            int peltPrice = none.PriceToday(story.FindResource("piel_lobo"));
            Assert.IsTrue(none.SetStallPrice(0, 0, peltPrice));
            Assert.IsTrue(ondar.SetStallPrice(0, 0, peltPrice));
            Assert.IsNotNull(none.BuySupplies(buyerNone, out int supNone));
            Assert.IsNotNull(ondar.BuySupplies(buyerOndar, out int supOndar));
            Assert.AreEqual(peltPrice, supNone);
            Assert.AreEqual(Kingdoms.ApplySalePrice(KingdomId.Ondar, peltPrice), supOndar);

            // 5) Guild Stock sold via BuyMaterials.
            var builderNone = new Adventurer("Obrero") { Copper = 50000 };
            var builderOndar = new Adventurer("Obrero") { Copper = 50000 };
            none.Adventurers.Add(builderNone);
            ondar.Adventurers.Add(builderOndar);
            Assert.IsTrue(none.BuyPlot(builderNone, 0, 1));
            Assert.IsTrue(ondar.BuyPlot(builderOndar, 0, 1));
            none.Stock[Guild.WoodId] = 10;
            ondar.Stock[Guild.WoodId] = 10;
            int copperBeforeMatNone = none.Copper;
            int copperBeforeMatOndar = ondar.Copper;
            Assert.IsNotNull(none.BuyMaterials(builderNone));
            Assert.IsNotNull(ondar.BuyMaterials(builderOndar));
            Assert.Less(ondar.Copper - copperBeforeMatOndar, none.Copper - copperBeforeMatNone);

            // 6) Guild Stock sold to NPC shop via TryCraft at dawn.
            string apothName = Enumerable.Range(0, 200).Select(i => $"Boticario{i}").First(n => Guild.TradeOf(n) == Trade.Apothecary);
            var craftNone = new Guild { Kingdom = KingdomId.None, Story = story, Seed = 1, Day = 1, Copper = 1000 };
            var craftOndar = new Guild { Kingdom = KingdomId.Ondar, Story = story, Seed = 1, Day = 1, Copper = 1000 };
            craftNone.SetPlotUse(0, true);
            craftOndar.SetPlotUse(0, true);
            var ownerNone = new Adventurer(apothName) { Copper = 100000, Traits = new List<string>() };
            var ownerOndar = new Adventurer(apothName) { Copper = 100000, Traits = new List<string>() };
            craftNone.Adventurers.Add(ownerNone);
            craftOndar.Adventurers.Add(ownerOndar);
            Assert.IsTrue(craftNone.BuyShopPlot(ownerNone, 0, 1));
            Assert.IsTrue(craftOndar.BuyShopPlot(ownerOndar, 0, 1));
            craftNone.Stock["hierbas"] = 2;
            craftNone.Stock["gel_slime"] = 1;
            craftOndar.Stock["hierbas"] = 2;
            craftOndar.Stock["gel_slime"] = 1;
            craftNone.Advance(Guild.DaySeconds, new Random(1), ContractName);
            craftOndar.Advance(Guild.DaySeconds, new Random(1), ContractName);
            Assert.Greater(craftNone.ShopIncomeToday, 0);
            Assert.Less(craftOndar.ShopIncomeToday, craftNone.ShopIncomeToday);

            // 7) PlayerAdventurer selling resources via SellPack is paid less in Ondar, while a regular NPC is not.
            var advGuild = new Guild { Kingdom = KingdomId.Ondar, Story = story, Seed = 3, Day = 1, Copper = 10000 };
            var playerAdv = new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId };
            var npcAdv = new Adventurer("Bram");
            advGuild.Adventurers.AddRange(new[] { playerAdv, npcAdv });
            playerAdv.Pack["piel_lobo"] = 4;
            npcAdv.Pack["piel_lobo"] = 4;
            int playerPaid = advGuild.SellPack(playerAdv);
            int npcPaid = advGuild.SellPack(npcAdv);
            Assert.AreEqual(4 * advGuild.BuyPrice(story.FindResource("piel_lobo")), npcPaid);
            Assert.AreEqual(4 * Kingdoms.ApplySalePrice(KingdomId.Ondar, advGuild.BuyPrice(story.FindResource("piel_lobo"))), playerPaid);
            Assert.Less(playerPaid, npcPaid);
        }

        [Test]
        public void WiredAscuriaRaisesCombatXpAndEnemyHealthWhileNoneAndDuelistsAreUnchanged()
        {
            var goblin = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 1 };
            Assert.AreEqual(goblin.MaxHealth, goblin.MaxHealthFor(KingdomId.None), 1e-5f);
            Assert.AreEqual(goblin.MaxHealth * (float)Kingdoms.AscuriaEnemyHealthMultiplier, goblin.MaxHealthFor(KingdomId.Ascuria), 1e-4f);
            Assert.Greater(goblin.MaxHealthFor(KingdomId.Ascuria), goblin.MaxHealthFor(KingdomId.None));

            // Duelists / allied adventurers are never given the enemy health bonus.
            var duelistSpec = new EnemySpec
            {
                Species = Species.Goblin,
                Duelist = new Duelist { Class = AdventurerClass.Warrior, Stats = StatRules.Suggested(AdventurerClass.Warrior, 5), Skilled = true },
            };
            Assert.AreEqual(duelistSpec.MaxHealth, duelistSpec.MaxHealthFor(KingdomId.Ascuria), 1e-5f);

            // Arena enemy kill XP.
            Assert.AreEqual(goblin.Xp, goblin.XpFor(KingdomId.None));
            Assert.AreEqual(Kingdoms.ApplyCombatXp(KingdomId.Ascuria, goblin.Xp), goblin.XpFor(KingdomId.Ascuria));
            Assert.Greater(goblin.XpFor(KingdomId.Ascuria), goblin.XpFor(KingdomId.None));

            // Simulated combat mission XP (dungeons & jobs scale; gathering trips do not).
            var rookie = new Adventurer("Aldric", Rank.F);
            var dungeon = new Mission("Mazmorra F", Rank.F, true, 400);
            var job = new Mission("Encargo F", Rank.F, false, 100);
            var gather = new Mission("Madera", Rank.F, false, 50) { Gathers = Guild.WoodId };

            int noneDungeonXp = Guild.ExperienceFor(rookie, dungeon, KingdomId.None);
            int ascuriaDungeonXp = Guild.ExperienceFor(rookie, dungeon, KingdomId.Ascuria);
            Assert.AreEqual(Guild.ExperienceFor(rookie, dungeon), noneDungeonXp);
            Assert.AreEqual(Kingdoms.ApplyCombatXp(KingdomId.Ascuria, noneDungeonXp), ascuriaDungeonXp);
            Assert.Greater(ascuriaDungeonXp, noneDungeonXp);

            Assert.Greater(Guild.ExperienceFor(rookie, job, KingdomId.Ascuria), Guild.ExperienceFor(rookie, job, KingdomId.None));
            Assert.AreEqual(Guild.ExperienceFor(rookie, gather, KingdomId.None), Guild.ExperienceFor(rookie, gather, KingdomId.Ascuria),
                "gathering trips are not combat XP");

            // Outing contract bonus scales in Ascuria.
            var noneGuild = new Guild { Kingdom = KingdomId.None };
            var ascuriaGuild = new Guild { Kingdom = KingdomId.Ascuria };
            Assert.AreEqual(BossXp.ContractBonus(Rank.F), noneGuild.OutingContractBonus(Rank.F));
            Assert.AreEqual(Kingdoms.ApplyCombatXp(KingdomId.Ascuria, BossXp.ContractBonus(Rank.F)), ascuriaGuild.OutingContractBonus(Rank.F));
            Assert.Greater(ascuriaGuild.OutingContractBonus(Rank.F), noneGuild.OutingContractBonus(Rank.F));

            var compNone = new Adventurer("A", Rank.F);
            var compNone2 = new Adventurer("B", Rank.F);
            noneGuild.SettleOuting(new Outing(dungeon, new[] { compNone, compNone2 }, 1), true, Array.Empty<Adventurer>(), new Random(1), new[] { 0, 0 });
            var compAsc = new Adventurer("A", Rank.F);
            var compAsc2 = new Adventurer("B", Rank.F);
            ascuriaGuild.SettleOuting(new Outing(dungeon, new[] { compAsc, compAsc2 }, 1), true, Array.Empty<Adventurer>(), new Random(1), new[] { 0, 0 });
            Assert.AreEqual(BossXp.ContractBonus(Rank.F), compNone.Experience);
            Assert.AreEqual(Kingdoms.ApplyCombatXp(KingdomId.Ascuria, BossXp.ContractBonus(Rank.F)), compAsc.Experience);
        }

        [Test]
        public void KingdomAndGuildNameSurviveSaveRoundTripAndOldSavesMigrateToNoneAndDefaultName()
        {
            Assert.AreEqual(55, SaveFormat.Version); // 55: hardcore guilds and badly hurt adventurers

            foreach (var info in Kingdoms.Playable)
            {
                var g = new Guild { Kingdom = info.Id, Name = $"Orden de {info.Capital}" };
                var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
                Assert.AreEqual(info.Id, restored.Kingdom);
                Assert.AreEqual(Guild.NormalizeName($"Orden de {info.Capital}"), restored.Name);
            }

            // Old v50 save migrates safely to KingdomId.None and Guild.DefaultGuildName.
            const string v50 = "{\"Version\":50,\"Copper\":500,\"Kingdom\":3,\"GuildName\":\"Ignorado\"}";
            var oldData = SaveFormat.Read(v50);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var migrated = SaveFormat.Restore(oldData);
            Assert.AreEqual(KingdomId.None, migrated.Kingdom);
            Assert.AreEqual(Guild.DefaultGuildName, migrated.Name);

            // Hand-edited out-of-range kingdom and blank/overlong guild names sanitize safely.
            var dirty = SaveFormat.Capture(new Guild { Kingdom = KingdomId.Corvenna, Name = "Valido" });
            dirty.Kingdom = (KingdomId)99;
            dirty.GuildName = "   ";
            var cleaned = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(dirty)));
            Assert.AreEqual(KingdomId.None, cleaned.Kingdom);
            Assert.AreEqual(Guild.DefaultGuildName, cleaned.Name);

            string longName = new string('X', Guild.MaxGuildNameLength + 10);
            Assert.AreEqual(Guild.MaxGuildNameLength, Guild.NormalizeName(longName).Length);
            Assert.AreEqual(KingdomId.Corvenna, Guild.AdventurerTestKingdom);
        }
    }
}

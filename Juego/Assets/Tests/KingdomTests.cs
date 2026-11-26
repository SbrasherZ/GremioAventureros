using System;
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
    }
}

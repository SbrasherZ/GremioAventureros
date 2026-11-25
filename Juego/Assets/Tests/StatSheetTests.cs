using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Hidden combat stats and flat defence modifiers (Core/StatSheet.cs, docs/borradores/estadisticas_y_danio.md section 4.6).
    public class StatSheetTests
    {
        static Weapon Find(WeaponFamily f, Func<Weapon, bool> ok, Rarity r = Rarity.Common)
        {
            for (int seed = 1; seed < 5000; seed++)
            {
                var w = WeaponGenerator.Generate(f, seed * 7919, null, r);
                if (ok(w)) return w;
            }
            throw new InvalidOperationException($"no {f}");
        }

        static Weapon Sword => Find(WeaponFamily.Sword, w => w.Type == WeaponType.Sword && w.Effects.Count == 0);
        static Weapon Shield => Find(WeaponFamily.Shield, w => w.Type == WeaponType.Shield);

        [Test]
        public void EmptySheetHasZeroTotalAndReduction()
        {
            var sheet = new StatSheet();
            Assert.IsTrue(sheet.IsEmpty);
            Assert.AreEqual(0f, sheet.Total(HiddenStat.PhysicalDefence));
            Assert.AreEqual(0f, sheet.Total(HiddenStat.MagicalDefence));
            Assert.AreEqual(0f, sheet.Reduction(false));
            Assert.AreEqual(0f, sheet.Reduction(true));
            Assert.AreEqual(0f, sheet.ReductionOf(false, StatSources.ArmourSource));
            Assert.IsEmpty(sheet.Describe(HiddenStat.PhysicalDefence));
        }

        [Test]
        public void ArmourOnlyMatchesDefenceRulesAndLoadout()
        {
            var loadout = new Loadout(Sword, Shield);
            Assert.AreEqual(Armour.Plate, loadout.Armour);
            Assert.AreEqual(0, loadout.ArmourTier);

            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, DefenceRules.Defence(loadout.Armour, loadout.ArmourTier, false), StatSources.ArmourSource);
            sheet.Add(HiddenStat.MagicalDefence, DefenceRules.Defence(loadout.Armour, loadout.ArmourTier, true), StatSources.ArmourSource);

            Assert.AreEqual(56f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
            Assert.AreEqual(0.359f, sheet.Reduction(false), 1e-3f);
            Assert.AreEqual(DefenceRules.Reduction(Armour.Plate, 0, false), sheet.Reduction(false), 1e-6f);
            Assert.AreEqual(loadout.DefenceReduction(false), sheet.Reduction(false), 1e-6f);
            Assert.AreEqual(DefenceRules.Reduction(Armour.Plate, 0, true), sheet.Reduction(true), 1e-6f);
            Assert.AreEqual(loadout.DefenceReduction(true), sheet.Reduction(true), 1e-6f);
        }

        [Test]
        public void RingAndBuffExamplesMatchDesignAndReductionOfTracksArmourOnly()
        {
            var loadout = new Loadout(Sword, Shield);
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, DefenceRules.Defence(loadout.Armour, loadout.ArmourTier, false), StatSources.ArmourSource);

            sheet.Add(HiddenStat.PhysicalDefence, 15f, "ring");
            Assert.AreEqual(71f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
            Assert.AreEqual(0.4153f, sheet.Reduction(false), 1e-3f);

            sheet.Add(HiddenStat.PhysicalDefence, 30f, "buff", 8f);
            Assert.AreEqual(101f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
            Assert.AreEqual(0.5025f, sheet.Reduction(false), 1e-3f);

            Assert.AreEqual(DefenceRules.Reduction(Armour.Plate, 0, false), sheet.ReductionOf(false, StatSources.ArmourSource), 1e-6f);
            Assert.AreEqual(loadout.DefenceReduction(false), sheet.ReductionOf(false, StatSources.ArmourSource), 1e-6f);
            Assert.AreEqual(0f, sheet.ReductionOf(false, "missing"));
        }

        [Test]
        public void SameSourceReplacesInsteadOfStackingAndInvalidDurationsAreIgnored()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, 20f, "fortify", 5f);
            sheet.Add(HiddenStat.PhysicalDefence, 30f, "fortify", 8f);
            Assert.AreEqual(30f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);

            sheet.Tick(6f);
            Assert.AreEqual(30f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f, "duration was refreshed to 8 s");

            sheet.Add(HiddenStat.PhysicalDefence, 99f, "ignored_zero", 0f);
            sheet.Add(HiddenStat.PhysicalDefence, 99f, "ignored_negative", -3f);
            sheet.Add(HiddenStat.PhysicalDefence, 99f, "ignored_nan", float.NaN);
            Assert.AreEqual(30f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
        }

        [Test]
        public void TickExpiresTemporaryModifiersAtDurationAndKeepsPermanentOnes()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, 56f, StatSources.ArmourSource);
            sheet.Add(HiddenStat.PhysicalDefence, 30f, "fortify", 8f);

            sheet.Tick(4f);
            Assert.AreEqual(86f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);

            sheet.Tick(3.5f);
            Assert.AreEqual(86f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f, "still active before 8 s");

            sheet.Tick(0.5f);
            Assert.AreEqual(56f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f, "dropped at 8 s");

            sheet.Tick(1000f);
            Assert.AreEqual(56f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f, "permanent modifier stays");
        }

        [Test]
        public void RemoveSourceDropsEveryStatForThatSource()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, 56f, StatSources.ArmourSource);
            sheet.Add(HiddenStat.MagicalDefence, 8f, StatSources.ArmourSource);
            sheet.Add(HiddenStat.PhysicalDefence, 15f, "ring");
            sheet.Add(HiddenStat.MagicalDefence, 12f, "ring");

            sheet.RemoveSource("ring");
            Assert.AreEqual(56f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
            Assert.AreEqual(8f, sheet.Total(HiddenStat.MagicalDefence), 1e-4f);
        }

        [Test]
        public void PhysicalAndMagicalDefenceAreIndependent()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, 40f, "phys_only");
            Assert.AreEqual(40f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
            Assert.AreEqual(0f, sheet.Total(HiddenStat.MagicalDefence), 1e-4f);
            Assert.Greater(sheet.Reduction(false), 0f);
            Assert.AreEqual(0f, sheet.Reduction(true));

            sheet.Add(HiddenStat.MagicalDefence, 25f, "mag_only");
            Assert.AreEqual(40f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
            Assert.AreEqual(25f, sheet.Total(HiddenStat.MagicalDefence), 1e-4f);
        }

        [Test]
        public void NegativeAmountNeverDropsTotalBelowZero()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, -25f, "sunder");
            Assert.AreEqual(0f, sheet.Total(HiddenStat.PhysicalDefence));
            Assert.AreEqual(0f, sheet.Reduction(false));

            sheet.Add(HiddenStat.PhysicalDefence, 15f, "ring");
            Assert.AreEqual(0f, sheet.Total(HiddenStat.PhysicalDefence));

            sheet.Add(HiddenStat.PhysicalDefence, 40f, StatSources.ArmourSource);
            Assert.AreEqual(30f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
        }

        [Test]
        public void HugeDefenceCapsReductionAtNinetyPercent()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, 1e6f, "colossus");
            Assert.AreEqual(DefenceTuning.Cap, sheet.Reduction(false), 1e-6f);
            Assert.AreEqual(0.9f, sheet.Reduction(false), 1e-6f);
        }

        [Test]
        public void FortifyOnBronzePlateMatchesTheDesignExampleAndExpires()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, DefenceRules.Defence(Armour.Plate, 0, false), StatSources.ArmourSource);
            sheet.Add(HiddenStat.PhysicalDefence, FortifyTuning.Defence, StatSources.Fortify, FortifyTuning.Seconds);
            Assert.AreEqual(86f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
            Assert.AreEqual(86f / 186f, sheet.Reduction(false), 1e-4f);
            Assert.AreEqual(0f, sheet.Total(HiddenStat.MagicalDefence), "physical only for now");
            Assert.AreEqual(FortifyTuning.Seconds, sheet.Remaining(HiddenStat.PhysicalDefence, StatSources.Fortify), 1e-4f);

            sheet.Tick(FortifyTuning.Seconds);
            Assert.AreEqual(0f, sheet.Remaining(HiddenStat.PhysicalDefence, StatSources.Fortify));
            Assert.AreEqual(56f, sheet.Total(HiddenStat.PhysicalDefence), 1e-4f);
        }

        [Test]
        public void HasteAndFlurryAttackSpeedAddUpAndExpireSeparately()
        {
            var sheet = new StatSheet();
            Assert.AreEqual(1f, sheet.AttackSpeedFactor);

            sheet.MirrorBuff(Buff.Haste, 8f);
            Assert.AreEqual(1.15f, sheet.AttackSpeedFactor, 1e-5f);
            sheet.MirrorBuff(Buff.Flurry, 4f);
            Assert.AreEqual(1.40f, sheet.AttackSpeedFactor, 1e-5f, "added, not multiplied (×1.4375)");

            sheet.MirrorBuff(Buff.Might, 8f);
            sheet.MirrorBuff(Buff.Guard, 8f);
            Assert.AreEqual(1.40f, sheet.AttackSpeedFactor, 1e-5f, "other buffs add no attack speed");
            Assert.AreEqual(0f, sheet.Total(HiddenStat.PhysicalDefence));

            Assert.AreEqual(1.15f, sheet.MoveSpeedFactor, 1e-5f, "Celeridad moves faster; Frenesí does not");
            Assert.AreEqual(1.40f, sheet.ReloadSpeedFactor, 1e-5f, "both speed the draw and the reload");

            sheet.Tick(4f);
            Assert.AreEqual(1.15f, sheet.AttackSpeedFactor, 1e-5f, "Frenesí ends first");
            sheet.Tick(4f);
            Assert.AreEqual(1f, sheet.AttackSpeedFactor, 1e-5f);
            Assert.AreEqual(1f, sheet.MoveSpeedFactor, 1e-5f);
        }

        [Test]
        public void SyncBuffsFollowsBuffSetTimersWhoeverWroteThem()
        {
            var buffs = new BuffSet();
            var sheet = new StatSheet();
            buffs.Apply(Buff.Haste, 3f); // written straight into BuffSet, as Reflejos does
            sheet.SyncBuffs(buffs);
            Assert.AreEqual(1.15f, sheet.AttackSpeedFactor, 1e-5f);
            Assert.AreEqual(1.15f, sheet.MoveSpeedFactor, 1e-5f);
            Assert.AreEqual(1.15f, sheet.ReloadSpeedFactor, 1e-5f);

            buffs.Tick(3f);
            sheet.SyncBuffs(buffs);
            Assert.AreEqual(1f, sheet.AttackSpeedFactor, 1e-5f, "gone from the sheet when BuffSet ends it");

            buffs.Apply(Buff.Flurry);
            sheet.SyncBuffs(buffs);
            buffs.Clear();
            sheet.SyncBuffs(buffs);
            Assert.AreEqual(1f, sheet.AttackSpeedFactor, 1e-5f, "a cleared BuffSet clears the sheet's share");
        }

        [Test]
        public void FortalezaAndGuardiaReachTheSheetWithTheirOldNumbers()
        {
            var buffs = new BuffSet();
            var sheet = new StatSheet();
            buffs.Apply(Buff.Might);
            buffs.Apply(Buff.Guard);
            sheet.SyncBuffs(buffs);
            Assert.AreEqual(SkillTuning.MightDamage, sheet.DamageFactor(false), 1e-5f, "Fortaleza: physical blows");
            Assert.AreEqual(SkillTuning.MightDamage, sheet.DamageFactor(true), 1e-5f, "Fortaleza: magical blows too");
            Assert.AreEqual(SkillTuning.GuardTaken, sheet.DamageTakenFactor(), 1e-5f, "Guardia alone is the same 0.80");

            buffs.Clear();
            sheet.SyncBuffs(buffs);
            Assert.AreEqual(1f, sheet.DamageFactor(false), 1e-5f);
            Assert.AreEqual(1f, sheet.DamageTakenFactor(), 1e-5f);
        }

        [Test]
        public void DamageTakenReductionsAddUpWithAQuarterFloor()
        {
            // Decision D1 (docs/borradores/estadisticas_ocultas.md): Guardia −20 % and Piel Curtida −10 % make −30 %, not ×0.72.
            var sheet = new StatSheet();
            sheet.MirrorBuff(Buff.Guard, 8f);
            Assert.AreEqual(0.70f, sheet.DamageTakenFactor(-0.10f), 1e-5f);
            Assert.AreEqual(0.60f, sheet.DamageTakenFactor(-0.20f), 1e-5f, "today's strongest stack: Guardia + both passives at rank 5");
            sheet.Add(HiddenStat.DamageTaken, -0.9f, "test");
            Assert.AreEqual(DamageTakenTuning.Floor, sheet.DamageTakenFactor(), 1e-6f);
            Assert.Less(sheet.Total(HiddenStat.DamageTaken), 0f, "fraction stats may go below 0, unlike defence points");
        }

        [Test]
        public void FactorStatsHaveFloorsAndHealingReceivedKeepsAQuarter()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.MoveSpeed, -5f, "test");
            Assert.AreEqual(StatSheet.MinFactor, sheet.MoveSpeedFactor, 1e-6f);
            sheet.Add(HiddenStat.HealingReceived, -5f, "test");
            Assert.AreEqual(DamageTakenTuning.Floor, sheet.HealingReceivedFactor, 1e-6f);
            sheet.Add(HiddenStat.HealingDone, 0.2f, "ring");
            Assert.AreEqual(1.2f, sheet.HealingDoneFactor, 1e-5f);
        }

        [Test]
        public void CritBonusesFromTheSheetAddOnTopOfTheBuild()
        {
            var stats = new StatBlock();
            float baseChance = StatRules.CritChance(stats);
            Assert.AreEqual(baseChance + 0.05f, StatRules.CritChance(stats, 0.05f), 1e-5f);
            Assert.AreEqual(StatTuning.CritCap, StatRules.CritChance(stats, 5f), 1e-6f, "the cap holds");
            float mult = StatRules.CritMultiplier(stats, false, 1.25f);
            Assert.AreEqual(mult + 0.3f, StatRules.CritMultiplier(stats, false, 1.25f, 0.3f), 1e-5f, "added after Pulso Frío");
        }

        [Test]
        public void DamageTakenBuffsNeverGoBelowAQuarter()
        {
            Assert.AreEqual(0.8f, DamageTakenTuning.Clamp(0.8f), 1e-6f);
            Assert.AreEqual(0.8f * 0.9f * 0.9f, DamageTakenTuning.Clamp(0.8f * 0.9f * 0.9f), 1e-6f, "today's strongest stack is untouched");
            Assert.AreEqual(0.25f, DamageTakenTuning.Clamp(0.1f), 1e-6f);
        }

        [Test]
        public void DescribeListsSourcesAndClearEmptiesSheet()
        {
            var sheet = new StatSheet();
            sheet.Add(HiddenStat.PhysicalDefence, 56f, StatSources.ArmourSource);
            sheet.Add(HiddenStat.PhysicalDefence, 30f, "fortify", 8f);
            sheet.Add(HiddenStat.MagicalDefence, 8f, StatSources.ArmourSource);
            sheet.Tick(2f);

            var phys = sheet.Describe(HiddenStat.PhysicalDefence).ToList();
            Assert.AreEqual(2, phys.Count);
            Assert.AreEqual((StatSources.ArmourSource, 56f, float.PositiveInfinity), phys[0]);
            Assert.AreEqual("fortify", phys[1].source);
            Assert.AreEqual(30f, phys[1].amount, 1e-4f);
            Assert.AreEqual(6f, phys[1].remaining, 1e-4f);

            var mag = sheet.Describe(HiddenStat.MagicalDefence).ToList();
            Assert.AreEqual(1, mag.Count);
            Assert.AreEqual((StatSources.ArmourSource, 8f, float.PositiveInfinity), mag[0]);

            sheet.Clear();
            Assert.IsTrue(sheet.IsEmpty);
            Assert.AreEqual(0f, sheet.Total(HiddenStat.PhysicalDefence));
            Assert.AreEqual(0f, sheet.Total(HiddenStat.MagicalDefence));
            Assert.IsEmpty(sheet.Describe(HiddenStat.PhysicalDefence));
        }
    }
}

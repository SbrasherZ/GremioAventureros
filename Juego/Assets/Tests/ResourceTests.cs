using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Resource split (docs/borradores/estadisticas_y_danio.md section 5): stamina ("resistencia"), SkillVigor ("vigor"),
    // mana, arrow/bolt stamina costs, updated Vigor skill costs, potions and hidden stats group B.
    public class ResourceTests
    {
        static Weapon Plain(WeaponFamily family)
        {
            for (int seed = 1; seed < 5000; seed++)
            {
                var w = WeaponGenerator.Generate(family, seed * 7919, null, Rarity.Common);
                if (w.Effects.Count == 0) return w;
            }
            throw new InvalidOperationException($"no plain {family}");
        }

        [Test]
        public void StaminaScalesWithLevelOnlyAndIsIndependentOfConstitution()
        {
            var lowCon = new StatBlock(1);
            lowCon.Set(Stat.Constitution, 1);
            var highCon = new StatBlock(1);
            highCon.Set(Stat.Constitution, 50);

            Assert.AreEqual(100f, StatRules.MaxStamina(lowCon), 1e-4f);
            Assert.AreEqual(100f, StatRules.MaxStamina(highCon), 1e-4f, "CON does not change max stamina");

            var lv10 = new StatBlock(10);
            var lv100 = new StatBlock(100);
            Assert.AreEqual(109f, StatRules.MaxStamina(lv10), 1e-4f);
            Assert.AreEqual(199f, StatRules.MaxStamina(lv100), 1e-4f);

            // Fixed stamina regen: 42/s after 0.8 s delay.
            var stamina = new Vigor(StatRules.MaxStamina(lowCon));
            Assert.AreEqual(CombatTuning.VigorRegen, stamina.Regen, 1e-4f);
            Assert.AreEqual(CombatTuning.VigorRegenDelay, stamina.Delay, 1e-4f);
            stamina.Spend(50f, 10.0);
            stamina.Tick(0.5f, 10.0 + CombatTuning.VigorRegenDelay - 0.05, blocking: false);
            Assert.AreEqual(50f, stamina.Current, 1e-4f, "still waiting out 0.8 s delay");
            stamina.Tick(0.5f, 10.0 + CombatTuning.VigorRegenDelay, blocking: false);
            Assert.AreEqual(50f + 42f * 0.5f, stamina.Current, 1e-4f);
        }

        [Test]
        public void SkillVigorHasFixedMaxDelayAndDoublesRegenOutOfCombat()
        {
            Assert.AreEqual(100f, CombatTuning.SkillVigorMax, 1e-4f);
            Assert.AreEqual(4f, CombatTuning.SkillVigorRegen, 1e-4f);
            Assert.AreEqual(1.5f, CombatTuning.SkillVigorRegenDelay, 1e-4f);
            Assert.AreEqual(2f, CombatTuning.SkillVigorIdleFactor, 1e-4f);

            var pool = new Vigor(CombatTuning.SkillVigorMax)
            {
                Regen = CombatTuning.SkillVigorRegen,
                Delay = CombatTuning.SkillVigorRegenDelay,
            };

            pool.Spend(60f, 5.0);
            Assert.AreEqual(40f, pool.Current, 1e-4f);

            // Still paused before 1.5 s.
            pool.Tick(1f, 5.0 + 1.49, blocking: false, recovery: 1f);
            Assert.AreEqual(40f, pool.Current, 1e-4f);

            // In combat: 4/s starting at +1.5 s.
            pool.Tick(1f, 5.0 + 1.5, blocking: false, recovery: 1f);
            Assert.AreEqual(44f, pool.Current, 1e-4f);

            // Out of combat: 8/s (×2), and resting multiplies by RestFactor (×2 again).
            pool.Tick(1f, 5.0 + 2.5, blocking: false, recovery: CombatTuning.SkillVigorIdleFactor);
            Assert.AreEqual(52f, pool.Current, 1e-4f);

            pool.Tick(1f, 5.0 + 3.5, blocking: false, recovery: CombatTuning.SkillVigorIdleFactor * RestRules.PoolFactor(resting: true));
            Assert.AreEqual(68f, pool.Current, 1e-4f);
        }

        [Test]
        public void ManaMaxAndInCombatVsOutOfCombatRegenMatchDesign()
        {
            var lv1Ref = StatBlock.Reference(); // level 1, INT 10, WIS 10
            Assert.AreEqual(150f + 2f * 10f, StatRules.MaxMana(lv1Ref), 1e-4f);
            Assert.AreEqual(0.5f + 0.02f * 10f, StatRules.ManaRegen(lv1Ref, inCombat: true), 1e-4f);
            Assert.AreEqual(2f + 0.05f * 10f, StatRules.ManaRegen(lv1Ref, inCombat: false), 1e-4f);

            // Design doc spot checks: level 1 Sorcerer (INT 11) -> 172, Healer (INT 4, WIS 11) -> 158; WIS 40 -> 1.3 / 4.0.
            var sorc1 = StatRules.Suggested(AdventurerClass.Sorcerer, 1);
            var heal1 = StatRules.Suggested(AdventurerClass.Healer, 1);
            Assert.AreEqual(172f, StatRules.MaxMana(sorc1), 1e-4f);
            Assert.AreEqual(158f, StatRules.MaxMana(heal1), 1e-4f);

            var lv11 = new StatBlock(11);
            lv11.Set(Stat.Intelligence, 20);
            lv11.Set(Stat.Wisdom, 40);
            Assert.AreEqual(150f + 2f * 20f + 1.5f * 10f, StatRules.MaxMana(lv11), 1e-4f);
            Assert.AreEqual(1.3f, StatRules.ManaRegen(lv11, inCombat: true), 1e-4f);
            Assert.AreEqual(4.0f, StatRules.ManaRegen(lv11, inCombat: false), 1e-4f);
        }

        [Test]
        public void SkillUseSpendsSkillVigorAndRegeneratesAfterOnePointFiveSeconds()
        {
            var bar = new SkillBar(SkillCatalog.Warrior);
            var stamina = new Vigor(100f);
            var skillVigor = new Vigor(CombatTuning.SkillVigorMax)
            {
                Regen = CombatTuning.SkillVigorRegen,
                Delay = CombatTuning.SkillVigorRegenDelay,
            };

            Assert.AreEqual(SkillRefusal.None, bar.Use(0, skillVigor, 10.0));
            Assert.AreEqual(70f, skillVigor.Current, 1e-4f, "wide_slash spent 30 SkillVigor");
            Assert.AreEqual(100f, stamina.Current, 1e-4f, "stamina untouched");

            // Not regenerating before 1.5 s, regenerating at 1.5 s (no extra VigorHold on SkillVigor).
            skillVigor.Tick(0.5f, 10.0 + 1.49, blocking: false, recovery: 1f);
            Assert.AreEqual(70f, skillVigor.Current, 1e-4f);
            skillVigor.Tick(0.5f, 10.0 + 1.5, blocking: false, recovery: 1f);
            Assert.AreEqual(72f, skillVigor.Current, 1e-4f, "regenerating 1.5 s after SkillBar.Use");

            // Mana skills still receive the extra VigorHold stamp.
            var sorcBar = new SkillBar(SkillCatalog.Sorcerer);
            var mana = new Vigor(170f) { Regen = 2f };
            Assert.AreEqual(SkillRefusal.None, sorcBar.Use(0, skillVigor, 20.0, mana));
            mana.Tick(1f, 20.0 + CombatTuning.VigorRegenDelay + 0.1, blocking: false);
            Assert.AreEqual(160f, mana.Current, 1e-4f, "mana skill still held by VigorHold");
            mana.Tick(1f, 20.0 + SkillTuning.VigorHold + CombatTuning.VigorRegenDelay + 0.1, blocking: false);
            Assert.AreEqual(162f, mana.Current, 1e-4f);
        }

        [Test]
        public void ArrowsAndBoltsCostStaminaWhileMagicFocusAndEnemyShotsStayFree()
        {
            Assert.AreEqual(6f, CombatTuning.ArrowVigor, 1e-4f);
            Assert.AreEqual(2f, CombatTuning.BoltVigor, 1e-4f);

            var bow = new Loadout(Plain(WeaponFamily.Bow));
            var crossbow = new Loadout(Plain(WeaponFamily.Crossbow));
            var repeater = new Loadout(Plain(WeaponFamily.RepeatingCrossbow));
            var wand = new Loadout(Plain(WeaponFamily.Wand));
            var staff = new Loadout(Plain(WeaponFamily.Staff));

            Assert.AreEqual(6f, CombatRules.LightVigorCost(bow), 1e-4f);
            Assert.AreEqual(6f, CombatRules.HeavyVigorCost(bow, 1), 1e-4f);
            Assert.AreEqual(6f, CombatRules.HeavyVigorCost(bow, 3), 1e-4f);

            Assert.AreEqual(6f, CombatRules.LightVigorCost(crossbow), 1e-4f);
            Assert.AreEqual(6f, CombatRules.HeavyVigorCost(crossbow, 2), 1e-4f);

            Assert.AreEqual(2f, CombatRules.LightVigorCost(repeater), 1e-4f);
            Assert.AreEqual(2f, CombatRules.HeavyVigorCost(repeater, 1), 1e-4f);

            Assert.AreEqual(0f, CombatRules.LightVigorCost(wand), 1e-4f);
            Assert.AreEqual(0f, CombatRules.HeavyVigorCost(wand, 3), 1e-4f);
            Assert.AreEqual(0f, CombatRules.LightVigorCost(staff), 1e-4f);
            Assert.AreEqual(0f, CombatRules.HeavyVigorCost(staff, 3), 1e-4f);

            // Enemy plain shots stay free; recipe skills spend SkillVigor (0 stamina) and are ignored by OpenerVigor.
            Assert.AreEqual(0f, CombatRules.EnemyVigorCost(EnemyCatalog.GoblinCombos(GoblinWeapon.Bow)[0][0]), 1e-4f);
            var warriorDuelist = new Duelist { Class = AdventurerClass.Warrior, Pericia = 80, Stats = StatRules.Suggested(AdventurerClass.Warrior, 20), Skilled = true };
            var warriorSpec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(warriorDuelist), Duelist = warriorDuelist, Seed = 1 };
            Assert.AreEqual(CombatTuning.EnemyLightVigor, warriorSpec.OpenerVigor, 1e-4f, "OpenerVigor ignores recipe combos");
        }

        [Test]
        public void AllVigorSkillCostsAreScaledAndManaAndKiCostsAreUnchanged()
        {
            // Skill balance of 2026-12-23: every Vigor cost 10 to 25 % lower, a few mana costs too.
            CollectionAssert.AreEqual(new[] { 30f, 35f, 35f, 55f, 80f }, Array.ConvertAll(SkillCatalog.Warrior, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 20f, 20f, 40f, 45f, 35f }, Array.ConvertAll(SkillCatalog.Knight, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 20f, 20f, 20f, 40f, 55f }, Array.ConvertAll(SkillCatalog.Thief, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 40f, 40f, 35f, 35f, 65f }, Array.ConvertAll(SkillCatalog.Marksman, r => r.Cost));

            // Barrera de Mago (25) took Onda de Maná's slot and Barrera Protectora (20) Manto Sereno's on 2026-11-28; the other mana costs stay.
            CollectionAssert.AreEqual(new[] { 10f, 22f, 18f, 32f, 45f }, Array.ConvertAll(SkillCatalog.Sorcerer, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 14f, 10f, 18f, 32f, 28f }, Array.ConvertAll(SkillCatalog.Healer, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 10f, 15f, 22f, 28f, 35f }, Array.ConvertAll(SkillCatalog.Warlock, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 0f, 15f, 22f, 25f, 50f }, Array.ConvertAll(SkillCatalog.Brawler, r => r.Cost));
        }

        [Test]
        public void PotionsRestoreManaShareAndVigorAmountCappedAtMax()
        {
            Assert.AreEqual(0.4f, PotionRules.ManaShare, 1e-5f);
            Assert.AreEqual(50f, PotionRules.VigorAmount, 1e-5f);

            var mana = new Vigor(200f);
            mana.Spend(150f, 0.0); // 50 left
            float gainedMana = PotionRules.ApplyMana(mana);
            Assert.AreEqual(80f, gainedMana, 1e-4f);
            Assert.AreEqual(130f, mana.Current, 1e-4f);

            // Second potion caps at max.
            float cappedMana = PotionRules.ApplyMana(mana);
            Assert.AreEqual(70f, cappedMana, 1e-4f);
            Assert.AreEqual(200f, mana.Current, 1e-4f);

            var skillVigor = new Vigor(CombatTuning.SkillVigorMax);
            skillVigor.Spend(80f, 0.0); // 20 left
            float gainedVigor = PotionRules.ApplyVigor(skillVigor);
            Assert.AreEqual(50f, gainedVigor, 1e-4f);
            Assert.AreEqual(70f, skillVigor.Current, 1e-4f);

            float cappedVigor = PotionRules.ApplyVigor(skillVigor);
            Assert.AreEqual(30f, cappedVigor, 1e-4f);
            Assert.AreEqual(100f, skillVigor.Current, 1e-4f);
        }

        [Test]
        public void HiddenStatsGroupBFactorsScalePoolsRegenAndSkillsAndClampCurrent()
        {
            // Order check for group B appended at the end of HiddenStat.
            Assert.AreEqual((int)HiddenStat.DamageTaken + 1, (int)HiddenStat.MaxHealth);
            Assert.AreEqual((int)HiddenStat.MaxHealth + 1, (int)HiddenStat.MaxStamina);
            Assert.AreEqual((int)HiddenStat.MaxStamina + 1, (int)HiddenStat.MaxSkillVigor);
            Assert.AreEqual((int)HiddenStat.MaxSkillVigor + 1, (int)HiddenStat.MaxMana);
            Assert.AreEqual((int)HiddenStat.MaxMana + 1, (int)HiddenStat.StaminaRegen);
            Assert.AreEqual((int)HiddenStat.StaminaRegen + 1, (int)HiddenStat.SkillVigorRegen);
            Assert.AreEqual((int)HiddenStat.SkillVigorRegen + 1, (int)HiddenStat.ManaRegen);
            Assert.AreEqual((int)HiddenStat.ManaRegen + 1, (int)HiddenStat.SkillCost);
            Assert.AreEqual((int)HiddenStat.SkillCost + 1, (int)HiddenStat.SkillCooldown);

            var sheet = new StatSheet();
            Assert.AreEqual(1f, sheet.Factor(HiddenStat.MaxStamina), 1e-5f);
            Assert.AreEqual(1f, sheet.Factor(HiddenStat.SkillCost), 1e-5f);

            // MaxStamina +20 % raises Max, then removing it clamps Current back down.
            var stamina = new Vigor(100f);
            sheet.Add(HiddenStat.MaxStamina, 0.20f, "test_buff");
            stamina.SetMax(100f * sheet.Factor(HiddenStat.MaxStamina));
            Assert.AreEqual(120f, stamina.Max, 1e-4f);
            stamina.Refill();
            Assert.AreEqual(120f, stamina.Current, 1e-4f);
            sheet.RemoveSource("test_buff");
            stamina.SetMax(100f * sheet.Factor(HiddenStat.MaxStamina));
            Assert.AreEqual(100f, stamina.Max, 1e-4f);
            Assert.AreEqual(100f, stamina.Current, 1e-4f, "SetMax clamps Current to the new Max");

            // SkillCost -25 % and SkillCooldown -20 % apply via StatSheet.Factor.
            sheet.Add(HiddenStat.SkillCost, -0.25f, "ring");
            sheet.Add(HiddenStat.SkillCooldown, -0.20f, "ring");
            var bar = new SkillBar(SkillCatalog.Warrior);
            var skillVigor = new Vigor(CombatTuning.SkillVigorMax);
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, skillVigor, 0.0,
                cooldownFactor: sheet.Factor(HiddenStat.SkillCooldown),
                costFactor: sheet.Factor(HiddenStat.SkillCost)));
            Assert.AreEqual(100f - 30f * 0.75f, skillVigor.Current, 1e-4f);
            Assert.AreEqual(SkillCatalog.Warrior[0].Cooldown * 0.80f, bar.CooldownLeft(0, 0.0), 1e-4f);
        }
    }
}

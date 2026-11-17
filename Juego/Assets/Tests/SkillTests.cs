using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The skill engine (Core/Skills.cs): recipes, cost and cooldown, the shapes' reach, hit timing and buffs.
    public class SkillTests
    {
        static SkillRecipe Get(string id) => System.Array.Find(SkillCatalog.Warrior, r => r.Id == id);

        [Test]
        public void TheWarriorHasFiveSkillsAtTheUnlockLevels()
        {
            CollectionAssert.AreEqual(new[] { 1, 5, 10, 18, 26 }, System.Array.ConvertAll(SkillCatalog.Warrior, r => r.Level));
        }

        [Test]
        public void UsingASkillPaysItsCostAndStartsItsCooldown()
        {
            var bar = new SkillBar(SkillCatalog.Warrior);
            var vigor = new Vigor(100);
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, vigor, 10));
            Assert.AreEqual(100 - SkillCatalog.Warrior[0].Cost, vigor.Current, 1e-4);
            Assert.AreEqual(SkillCatalog.Warrior[0].Cooldown, bar.CooldownLeft(0, 10), 1e-4);
            Assert.AreEqual(0, bar.CooldownLeft(1, 10), "other slots unaffected");
        }

        [Test]
        public void TheCooldownBlocksReuseUntilItEnds()
        {
            var bar = new SkillBar(SkillCatalog.Warrior);
            var vigor = new Vigor(100);
            float cd = SkillCatalog.Warrior[0].Cooldown;
            bar.Use(0, vigor, 0);
            float left = vigor.Current;
            Assert.AreEqual(SkillRefusal.Cooldown, bar.Use(0, vigor, cd - 0.1));
            Assert.AreEqual(left, vigor.Current, "a refused use pays nothing");
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, vigor, cd));
        }

        [Test]
        public void NotEnoughVigorRefusesAndKeepsTheSkillReady()
        {
            var bar = new SkillBar(SkillCatalog.Warrior);
            var whirl = Get("steel_whirl");
            int slot = System.Array.IndexOf(SkillCatalog.Warrior, whirl);
            var vigor = new Vigor(100);
            vigor.Spend(100 - whirl.Cost + 1, 0);
            Assert.AreEqual(SkillRefusal.Vigor, bar.Use(slot, vigor, 0));
            Assert.AreEqual(whirl.Cost - 1, vigor.Current, 1e-4);
            Assert.AreEqual(0, bar.CooldownLeft(slot, 0));
        }

        [Test]
        public void DamageIsAShareOfTheBasicAttack()
        {
            Assert.AreEqual(9, SkillRules.HitDamage(10, Get("wide_slash")), 1e-4);
            Assert.AreEqual(26, SkillRules.HitDamage(10, Get("breaker")), 1e-4);
            Assert.AreEqual(7, SkillRules.HitDamage(10, Get("steel_whirl")), 1e-4, "per hit; it lands twice");
            Assert.AreEqual(0, SkillRules.HitDamage(10, Get("war_cry")));
        }

        [Test]
        public void TheConeReachesItsWidthAndTheAreaAllAround()
        {
            var cone = Get("wide_slash"); // 3 m, 120°
            Assert.IsTrue(SkillRules.Reaches(cone, 1.5f, 2.9f, 59));
            Assert.IsFalse(SkillRules.Reaches(cone, 1.5f, 2.9f, 61), "outside the 120°");
            Assert.IsFalse(SkillRules.Reaches(cone, 1.5f, 3.1f, 0), "beyond 3 m");
            Assert.IsTrue(SkillRules.Reaches(cone, 1.5f, 0.1f, 170), "touching counts from any side");
            var area = Get("steel_whirl");
            Assert.IsTrue(SkillRules.Reaches(area, 1.5f, 2.9f, 180), "behind too");
            Assert.IsFalse(SkillRules.Reaches(area, 1.5f, 3.1f, 0));
            var melee = Get("breaker");
            Assert.IsTrue(SkillRules.Reaches(melee, 1.5f, 1.4f, 30), "a blow uses the weapon's reach");
            Assert.IsFalse(SkillRules.Reaches(melee, 1.5f, 1.6f, 0));
            Assert.IsFalse(SkillRules.Reaches(Get("war_cry"), 1.5f, 0, 0), "a self skill reaches nobody");
        }

        [Test]
        public void PreparationDelaysTheHitAndRepeatedHitsComeOneSwingApart()
        {
            var breaker = new SkillCast(Get("breaker"), 1, 0.4f);
            Assert.AreEqual(0, breaker.Advance(0.9f), "0.4 s of wind-up + 0.6 s of preparation");
            Assert.AreEqual(1, breaker.Advance(0.15f));
            Assert.IsFalse(breaker.Done);
            breaker.Advance(1);
            Assert.IsTrue(breaker.Done);

            var whirl = new SkillCast(Get("steel_whirl"), 0.5f, 0.4f); // first at 0.2 + 0.3 = 0.5, second at 1.0
            Assert.AreEqual(0, whirl.Advance(0.45f));
            Assert.AreEqual(1, whirl.Advance(0.1f));
            Assert.AreEqual(0, whirl.Advance(0.4f));
            Assert.AreEqual(1, whirl.Advance(0.1f));
            Assert.AreEqual(2, whirl.Landed);
        }

        [Test]
        public void BuffsLastEightSecondsAndScaleDamageAndSpeed()
        {
            var buffs = new BuffSet();
            Assert.AreEqual(1, buffs.DamageFactor);
            buffs.Apply(Buff.Might);
            buffs.Apply(Buff.Haste);
            Assert.AreEqual(SkillTuning.MightDamage, buffs.DamageFactor);
            Assert.AreEqual(SkillTuning.HasteSpeed, buffs.SpeedFactor);
            buffs.Tick(SkillTuning.BuffTime - 0.1f);
            Assert.IsTrue(buffs.Has(Buff.Might));
            buffs.Tick(0.2f);
            Assert.IsFalse(buffs.Has(Buff.Might));
            Assert.AreEqual(1, buffs.SpeedFactor);
        }
    }
}

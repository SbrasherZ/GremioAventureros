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

        static SkillRecipe Shot(string id) => System.Array.Find(SkillCatalog.Marksman, r => r.Id == id);

        [Test]
        public void TheMarksmanHasFiveSkillsWithTheirCostsAndCooldowns()
        {
            var m = SkillCatalog.Marksman;
            CollectionAssert.AreEqual(new[] { 1, 5, 10, 18, 26 }, System.Array.ConvertAll(m, r => r.Level));
            CollectionAssert.AreEqual(new[] { 20f, 20, 15, 15, 30 }, System.Array.ConvertAll(m, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 12f, 10, 8, 12, 20 }, System.Array.ConvertAll(m, r => r.Cooldown));
            CollectionAssert.AreEqual(new[] { 0f, 0.3f, 0.3f, 0, 0.8f }, System.Array.ConvertAll(m, r => r.Prep));
            foreach (var r in m) Assert.IsTrue(SkillRules.Shoots(r), $"{r.Id} needs a bow or crossbow");
            foreach (var r in SkillCatalog.Warrior) Assert.IsFalse(SkillRules.Shoots(r), $"{r.Id} is melee or self");
            Assert.AreEqual(5, SkillRules.HitDamage(10, Shot("arrow_fan")), 1e-4, "50 % of the basic shot, per arrow");
            Assert.AreEqual(6, SkillRules.HitDamage(10, Shot("volley_burst")), 1e-4, "60 % per arrow");
            Assert.AreEqual(3, Shot("volley_burst").Hits, "three arrows");
        }

        [Test]
        public void TheFanLoosesThreeArrowsEvenlyOverFortyDegrees()
        {
            var fan = Shot("arrow_fan");
            Assert.AreEqual(SkillShape.Shot, fan.Shape);
            Assert.AreEqual(20, fan.Range);
            CollectionAssert.AreEqual(new[] { -20f, 0, 20 }, SkillRules.FanAngles(fan));
            CollectionAssert.AreEqual(new[] { 0f }, SkillRules.FanAngles(Shot("twin_bolts")), "a single arrow goes at the crosshair");
            Assert.IsFalse(SkillRules.Reaches(fan, 30, 1, 0), "a shot reaches what its arrows meet, not by the shape");
        }

        [Test]
        public void RafagaLoosesThreeArrowsAFixedGapApartAtSixtyPercent()
        {
            var burst = Shot("volley_burst");
            Assert.AreEqual(SkillShape.Shot, burst.Shape);
            Assert.AreEqual(25, burst.Range);
            CollectionAssert.AreEqual(new[] { 0f }, SkillRules.FanAngles(burst), "one arrow at a time, at the crosshair");
            Assert.AreEqual(1, new SkillCast(burst, 2, 0.42f).Hits, "one motion, however slow the weapon's swing");
            Assert.AreEqual(6, SkillRules.HitDamage(10, burst), 1e-4);
            var pulse = new SkillPulse(burst);
            Assert.AreEqual(1, pulse.Advance(0), "the first at once");
            Assert.AreEqual(0, pulse.Advance(SkillTuning.RafagaGap - 0.05f));
            Assert.AreEqual(1, pulse.Advance(0.05f));
            Assert.AreEqual(1, pulse.Advance(SkillTuning.RafagaGap));
            Assert.IsTrue(pulse.Done);
            Assert.AreEqual(0, pulse.Advance(5), "three in all");
            Assert.AreEqual(SkillTuning.RafagaArrows, pulse.Landed);
        }

        static Loadout Plain(WeaponFamily f)
        {
            for (int seed = 1; seed < 5000; seed++)
            {
                var w = WeaponGenerator.Generate(f, seed * 7919, null, Rarity.Common);
                if (w.Effects.Count == 0) return new Loadout(w);
            }
            throw new System.InvalidOperationException($"no {f}");
        }

        [Test]
        public void ADrawnWeaponsSkillPowerCountsTheDraw()
        {
            foreach (var f in new[] { WeaponFamily.Bow, WeaponFamily.Crossbow })
            {
                var l = Plain(f);
                Assert.AreEqual(CombatRules.Light(l, 0).Damage * CombatTuning.DrawnShotDamage, SkillRules.BasePower(l), 1e-4, $"{f}: 100 % is one drawn arrow");
            }
            foreach (var f in new[] { WeaponFamily.RepeatingCrossbow, WeaponFamily.Sword })
            {
                var l = Plain(f);
                Assert.AreEqual(CombatRules.Light(l, 0).Damage, SkillRules.BasePower(l), 1e-4, $"{f}: not drawn, the plain basic");
            }
        }

        [Test]
        public void ThePairOfBoltsMarksTheEnemyClosestToTheCrosshair()
        {
            var bolts = Shot("twin_bolts");
            Assert.IsTrue(bolts.Has(SkillEffectKind.Homing));
            Assert.AreEqual(2, bolts.Hits);
            Assert.AreEqual(1, SkillRules.Mark(bolts, new[] { (5f, 15f), (20f, 3f), (2f, 40f) }), "the nearest to the crosshair, not to the player");
            Assert.AreEqual(-1, SkillRules.Mark(bolts, new[] { (26f, 0f), (5f, SkillTuning.MarkHalfAngle + 1) }), "out of range or off the crosshair");
            Assert.AreEqual(-1, SkillRules.Mark(bolts, new (float, float)[0]));
        }

        [Test]
        public void FallBackDashesBackwardAndShoots()
        {
            var back = Shot("fall_back");
            Assert.AreEqual(-6, back.Sum(SkillEffectKind.SelfDash), "negative: backward");
            Assert.AreEqual(6, Get("shoulder_charge").Sum(SkillEffectKind.SelfDash), "Embestida still goes ahead");
            Assert.AreEqual(SkillShape.Shot, back.Shape);
        }

        [Test]
        public void TheDownpourHitsEveryoneInsideThreeTimesOverTwoSeconds()
        {
            var rain = Shot("feather_downpour");
            Assert.IsTrue(SkillRules.Reaches(rain, 30, 4.9f, 180), "within 5 m of the centre, any side");
            Assert.IsFalse(SkillRules.Reaches(rain, 30, 5.1f, 0));
            Assert.AreEqual(1, SkillRules.CastHits(rain), "one shot");
            Assert.AreEqual(1, new SkillCast(rain, 0.7f, 0.42f).Hits);
            var pulse = new SkillPulse(rain);
            Assert.AreEqual(1, pulse.Advance(0), "the first at once");
            Assert.AreEqual(0, pulse.Advance(0.9f));
            Assert.AreEqual(1, pulse.Advance(0.1f));
            Assert.AreEqual(1, pulse.Advance(1));
            Assert.IsTrue(pulse.Done);
            Assert.AreEqual(0, pulse.Advance(5), "three in all");
            Assert.AreEqual(3, pulse.Landed);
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

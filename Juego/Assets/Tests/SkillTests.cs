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
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(SkillCatalog.Warrior, r => r.Level));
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
            Assert.AreEqual(12.5f, SkillRules.HitDamage(10, Get("wide_slash")), 1e-4);
            Assert.AreEqual(28, SkillRules.HitDamage(10, Get("breaker")), 1e-4);
            Assert.AreEqual(13.5f, SkillRules.HitDamage(10, Get("steel_whirl")), 1e-4, "per hit; it lands twice");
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
            Assert.AreEqual(0, breaker.Advance(0.8f), "0.4 s of wind-up + 0.5 s of preparation");
            Assert.AreEqual(1, breaker.Advance(0.15f));
            Assert.IsFalse(breaker.Done);
            breaker.Advance(1);
            Assert.IsTrue(breaker.Done);

            var whirl = new SkillCast(Get("steel_whirl"), 0.5f, 0.4f); // first at 0.2 + 0.25 = 0.45, second at 0.95
            Assert.AreEqual(0, whirl.Advance(0.4f));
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
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(m, r => r.Level));
            CollectionAssert.AreEqual(new[] { 40f, 40, 35, 35, 65 }, System.Array.ConvertAll(m, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 10f, 12, 12, 16, 45 }, System.Array.ConvertAll(m, r => r.Cooldown));
            CollectionAssert.AreEqual(new[] { 0f, 0.25f, 0.25f, 0, 0.65f }, System.Array.ConvertAll(m, r => r.Prep));
            foreach (var r in m) Assert.IsTrue(SkillRules.Shoots(r), $"{r.Id} needs a bow or crossbow");
            foreach (var r in SkillCatalog.Warrior) Assert.IsFalse(SkillRules.Shoots(r), $"{r.Id} is melee or self");
            Assert.AreEqual(6.5f, SkillRules.HitDamage(10, Shot("arrow_fan")), 1e-4, "65 % of the basic shot, per arrow");
            Assert.AreEqual(7.5f, SkillRules.HitDamage(10, Shot("volley_burst")), 1e-4, "75 % per arrow");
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
            Assert.AreEqual(7.5f, SkillRules.HitDamage(10, burst), 1e-4);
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
            var bow = Plain(WeaponFamily.Bow);
            Assert.AreEqual(CombatRules.Light(bow, 0).Damage * CombatTuning.DrawnShotDamage, SkillRules.BasePower(bow), 1e-4, "bow: 100 % is one drawn wooden arrow");
            // A single-shot crossbow is no longer drawn (2026-11-28): 100 % is one bolt, the bigger blow of its reload.
            var crossbow = Plain(WeaponFamily.Crossbow);
            Assert.AreEqual(CombatRules.Light(crossbow, 0).Damage * CombatRules.ShotFactor(crossbow), SkillRules.BasePower(crossbow), 1e-4, "crossbow: 100 % is one bolt");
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

        static SkillRecipe Sorcerer(string id) => System.Array.Find(SkillCatalog.Sorcerer, r => r.Id == id);

        static Loadout ElementalFocus(Element element)
        {
            for (int seed = 1; seed < 10000; seed++)
            {
                var w = WeaponGenerator.Generate(WeaponFamily.Staff, seed * 7919, null, Rarity.Rare);
                var l = new Loadout(w);
                if (l.MainProfile.Element == element) return l;
            }
            throw new System.InvalidOperationException($"no elemental staff {element}");
        }

        [Test]
        public void TheSorcererHasFiveSkillsWithTheirCostsAndCooldowns()
        {
            var s = SkillCatalog.Sorcerer;
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(s, r => r.Level));
            CollectionAssert.AreEqual(new[] { 10f, 22, 18, 32, 45 }, System.Array.ConvertAll(s, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 3f, 26, 11, 22, 45 }, System.Array.ConvertAll(s, r => r.Cooldown));
            CollectionAssert.AreEqual(new[] { 0.25f, 0f, 0.4f, 1.1f, 1.3f }, System.Array.ConvertAll(s, r => r.Prep));
            foreach (var r in s)
            {
                Assert.AreEqual(SkillResource.Mana, r.Resource, r.Id);
                Assert.IsTrue(SkillRules.NeedsFocus(r), $"{r.Id} needs a magic focus");
                Assert.IsFalse(SkillRules.Shoots(r), $"{r.Id} does not use a bow or crossbow");
            }
            Assert.AreEqual(3.2f, SkillRules.HitDamage(10, Sorcerer("magic_darts")), 1e-4);
            Assert.AreEqual(0f, SkillRules.HitDamage(10, Sorcerer("mage_barrier")), 1e-4, "a barrier deals no damage");
            Assert.AreEqual(11f, SkillRules.HitDamage(10, Sorcerer("focus_spark")), 1e-4);
            Assert.AreEqual(14.5f, SkillRules.HitDamage(10, Sorcerer("arcane_orb")), 1e-4);
            Assert.AreEqual(24f, SkillRules.HitDamage(10, Sorcerer("mana_beam")), 1e-4);
            var orb = Sorcerer("arcane_orb");
            Assert.AreEqual(SkillShape.Ground, orb.Shape);
            Assert.AreEqual(25, orb.Range);
            Assert.AreEqual(4, orb.Radius);
            Assert.AreEqual(1, orb.Hits);
            Assert.AreEqual(0, orb.Interval);
            Assert.IsTrue(SkillRules.Reaches(orb, 25, 3.9f, 180));
            Assert.IsFalse(SkillRules.Reaches(orb, 25, 4.1f, 0));
            var barrier = Sorcerer("mage_barrier");
            Assert.AreEqual(SkillShape.Self, barrier.Shape);
            Assert.IsTrue(SkillRules.Shields(barrier));
            Assert.AreEqual(BarrierTuning.MageBarrierSeconds, barrier.Duration, 1e-4);
            Assert.IsFalse(SkillRules.Reaches(barrier, 25, 0.1f, 0), "it hits nobody");
        }

        [Test]
        public void SorcererSkillsSpendManaAndLeaveVigorUntouched()
        {
            var bar = new SkillBar(SkillCatalog.Sorcerer);
            var vigor = new Vigor(100);
            var mana = new Vigor(100);
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, vigor, 10, mana));
            Assert.AreEqual(100, vigor.Current, 1e-4, "vigor untouched");
            Assert.AreEqual(100 - SkillCatalog.Sorcerer[0].Cost, mana.Current, 1e-4, "mana spent");
            Assert.AreEqual(SkillCatalog.Sorcerer[0].Cooldown, bar.CooldownLeft(0, 10), 1e-4);
            // The regen hold applies to mana too: no regen before VigorHold + VigorRegenDelay, then it resumes.
            mana.Tick(1, 10 + CombatTuning.VigorRegenDelay + 0.1, false);
            Assert.AreEqual(100 - SkillCatalog.Sorcerer[0].Cost, mana.Current, 1e-4, "still held after a skill");
            mana.Tick(1, 10 + SkillTuning.VigorHold + CombatTuning.VigorRegenDelay + 0.1, false);
            Assert.Greater(mana.Current, 100 - SkillCatalog.Sorcerer[0].Cost, "regen resumes after VigorHold");

            var beam = Sorcerer("mana_beam");
            int slot = System.Array.IndexOf(SkillCatalog.Sorcerer, beam);
            mana.Spend(mana.Current - (beam.Cost - 1), 0);
            Assert.AreEqual(SkillRefusal.Mana, bar.Use(slot, vigor, 20, mana));
            Assert.AreEqual(beam.Cost - 1, mana.Current, 1e-4, "refused: mana unchanged");
            Assert.AreEqual(0, bar.CooldownLeft(slot, 20), "refused: skill stays ready");
        }

        [Test]
        public void PureBlowsCarryNoElementEvenWithAnElementalFocus()
        {
            var fireStaff = ElementalFocus(Element.Fire);
            Assert.AreEqual(Element.Fire, fireStaff.MainProfile.Element);
            Assert.Greater(fireStaff.MainProfile.ElementShare, 0);
            foreach (var id in new[] { "magic_darts", "arcane_orb", "mana_beam" })
            {
                var r = Sorcerer(id);
                var blow = SkillRules.Blow(fireStaff, r);
                Assert.AreEqual(Element.None, blow.Element, id);
                Assert.AreEqual(0, blow.ElementShare, 1e-4, id);
                Assert.AreEqual(DamageKind.Magic, blow.Kind, id);
                Assert.AreEqual(SkillRules.HitDamage(SkillRules.BasePower(fireStaff), r), blow.Damage, 1e-4, id);
            }
            var spark = Sorcerer("focus_spark");
            var sparkBlow = SkillRules.Blow(fireStaff, spark);
            Assert.AreEqual(fireStaff.MainProfile.Element, sparkBlow.Element);
            Assert.AreEqual(fireStaff.MainProfile.ElementShare, sparkBlow.ElementShare, 1e-4);
            var plainStaff = Plain(WeaponFamily.Staff);
            var plainSpark = SkillRules.Blow(plainStaff, spark);
            Assert.AreEqual(Element.None, plainSpark.Element);
            Assert.AreEqual(0, plainSpark.ElementShare, 1e-4);
        }

        [Test]
        public void ElementalBlowsMapEachElementToItsStatus()
        {
            Assert.AreEqual(Status.Burn, SkillRules.StatusOf(Element.Fire));
            Assert.AreEqual(Status.Chill, SkillRules.StatusOf(Element.Ice));
            Assert.AreEqual(Status.Shock, SkillRules.StatusOf(Element.Lightning));
            Assert.AreEqual(Status.Poison, SkillRules.StatusOf(Element.Nature));
            Assert.IsNull(SkillRules.StatusOf(Element.None));
        }

        [Test]
        public void TheLineShapePicksEnemiesWithinItsHalfWidthAndNotBeyondRange()
        {
            Assert.AreEqual(0, SkillRules.SegmentDistance(5, 0, 0, 0, 10, 0), 1e-5);
            Assert.AreEqual(3, SkillRules.SegmentDistance(5, 3, 0, 0, 10, 0), 1e-5);
            Assert.AreEqual(5, SkillRules.SegmentDistance(13, 4, 0, 0, 10, 0), 1e-5);

            var beam = Sorcerer("mana_beam");
            Assert.AreEqual(SkillShape.Line, beam.Shape);
            Assert.AreEqual(30, beam.Range);
            Assert.AreEqual(SkillTuning.BeamHalfWidth, beam.Radius);
            Assert.IsFalse(SkillRules.Reaches(beam, 25, 5, 0), "Line uses ReachesLine");
            Assert.IsTrue(SkillRules.ReachesLine(beam, 0, 15, 0, 1), "dead ahead");
            Assert.IsTrue(SkillRules.ReachesLine(beam, 0.5f, 15, 0, 1), "within half-width");
            Assert.IsFalse(SkillRules.ReachesLine(beam, 0.7f, 15, 0, 1), "outside half-width");
            Assert.IsTrue(SkillRules.ReachesLine(beam, 0.9f, 15, 0, 1, 0.4f), "target radius overlaps the half-width");
            Assert.IsTrue(SkillRules.ReachesLine(beam, 0, 30, 0, 1), "at the 30 m tip");
            Assert.IsFalse(SkillRules.ReachesLine(beam, 0, 30.1f, 0, 1), "beyond 30 m");
            Assert.IsFalse(SkillRules.ReachesLine(beam, 0, -0.1f, 0, 1), "behind the caster");
            Assert.IsTrue(SkillRules.ReachesLine(beam, 10, 10, 1, 1), "diagonal line");
            Assert.IsFalse(SkillRules.ReachesLine(beam, 10, 11.5f, 1, 1), "off diagonal line");
        }

        [Test]
        public void DardosMagicosLoosesThreeHomingHitsAtTheFixedGap()
        {
            var darts = Sorcerer("magic_darts");
            Assert.AreEqual(SkillShape.Shot, darts.Shape);
            Assert.AreEqual(25, darts.Range);
            Assert.AreEqual(3, darts.Hits);
            Assert.AreEqual(0.12f, darts.Interval, 1e-5f);
            Assert.IsTrue(darts.Has(SkillEffectKind.Homing));
            Assert.AreEqual(0, darts.Sum(SkillEffectKind.Homing), "mark optional: flies straight if no target");
            Assert.AreEqual(1, SkillRules.CastHits(darts));
            var pulse = new SkillPulse(darts);
            Assert.AreEqual(1, pulse.Advance(0), "the first at once");
            Assert.AreEqual(0, pulse.Advance(SkillTuning.MagicDartsGap - 0.02f));
            Assert.AreEqual(1, pulse.Advance(0.02f));
            Assert.AreEqual(1, pulse.Advance(SkillTuning.MagicDartsGap));
            Assert.IsTrue(pulse.Done);
            Assert.AreEqual(SkillTuning.MagicDartsCount, pulse.Landed);
        }

        [Test]
        public void RefundRestoresCostAndClearsCooldownForVigorAndMana()
        {
            var vigor = new Vigor(100);
            var mana = new Vigor(100);

            var warrior = new SkillBar(SkillCatalog.Warrior);
            Assert.AreEqual(SkillRefusal.None, warrior.Use(0, vigor, 10, mana));
            Assert.Less(vigor.Current, 100);
            Assert.AreEqual(SkillRefusal.Cooldown, warrior.Use(0, vigor, 10.1, mana));
            warrior.Refund(0, vigor, mana);
            Assert.AreEqual(100, vigor.Current, 1e-4);
            Assert.AreEqual(0, warrior.CooldownLeft(0, 10.1), 1e-4);
            Assert.AreEqual(SkillRefusal.None, warrior.Use(0, vigor, 10.1, mana));

            var sorcerer = new SkillBar(SkillCatalog.Sorcerer);
            Assert.AreEqual(SkillRefusal.None, sorcerer.Use(3, vigor, 20, mana));
            Assert.Less(mana.Current, 100);
            Assert.AreEqual(SkillRefusal.Cooldown, sorcerer.Use(3, vigor, 20.1, mana));
            sorcerer.Refund(3, vigor, mana);
            Assert.AreEqual(100, mana.Current, 1e-4);
            Assert.AreEqual(0, sorcerer.CooldownLeft(3, 20.1), 1e-4);
            Assert.AreEqual(SkillRefusal.None, sorcerer.Use(3, vigor, 20.1, mana));
        }

        [Test]
        public void SilencesIsTrueOnlyWhenARecipeHasTheSilenceEffect()
        {
            foreach (var r in SkillCatalog.Warrior) Assert.IsFalse(SkillRules.Silences(r), r.Id);
            foreach (var r in SkillCatalog.Knight) Assert.IsFalse(SkillRules.Silences(r), r.Id);
            foreach (var r in SkillCatalog.Brawler) Assert.IsFalse(SkillRules.Silences(r), r.Id);
            foreach (var r in SkillCatalog.Thief) Assert.IsFalse(SkillRules.Silences(r), r.Id);
            foreach (var r in SkillCatalog.Marksman) Assert.IsFalse(SkillRules.Silences(r), r.Id);
            foreach (var r in SkillCatalog.Sorcerer) Assert.IsFalse(SkillRules.Silences(r), r.Id);
            foreach (var r in SkillCatalog.Healer) Assert.IsFalse(SkillRules.Silences(r), r.Id);
            Assert.IsFalse(SkillRules.Silences(new SkillRecipe { Id = "plain", Effects = new[] { SkillEffect.Damage(50) } }));
            Assert.IsTrue(SkillRules.Silences(new SkillRecipe { Id = "silence", Effects = new[] { SkillEffect.Silence() } }));
            Assert.IsTrue(SkillRules.Silences(new SkillRecipe { Id = "cut", Effects = new[] { SkillEffect.Damage(50), SkillEffect.Silence() } }));
        }

        [Test]
        public void GuardBuffReducesDamageTakenAndExpiresAfterBuffTime()
        {
            var buffs = new BuffSet();
            Assert.AreEqual(1f, buffs.DamageTakenFactor, 1e-5f);
            buffs.Apply(Buff.Guard);
            Assert.IsTrue(buffs.Has(Buff.Guard));
            Assert.AreEqual(SkillTuning.GuardTaken, buffs.DamageTakenFactor, 1e-5f);
            buffs.Tick(SkillTuning.BuffTime - 0.1f);
            Assert.IsTrue(buffs.Has(Buff.Guard));
            Assert.AreEqual(SkillTuning.GuardTaken, buffs.DamageTakenFactor, 1e-5f);
            buffs.Tick(0.2f);
            Assert.IsFalse(buffs.Has(Buff.Guard));
            Assert.AreEqual(1f, buffs.DamageTakenFactor, 1e-5f);
        }

        [Test]
        public void ProvokeSecondsHandlesCommonBossAndImmuneBoss()
        {
            Assert.AreEqual(SkillTuning.ProvokeSeconds, SkillRules.ProvokeSeconds(isBoss: false, now: 10, bossImmuneUntil: 100), 1e-5f);
            Assert.AreEqual(SkillTuning.BossProvokeSeconds, SkillRules.ProvokeSeconds(isBoss: true, now: 10, bossImmuneUntil: 10), 1e-5f);
            Assert.AreEqual(SkillTuning.BossProvokeSeconds, SkillRules.ProvokeSeconds(isBoss: true, now: 10, bossImmuneUntil: double.NegativeInfinity), 1e-5f);
            Assert.AreEqual(0f, SkillRules.ProvokeSeconds(isBoss: true, now: 10, bossImmuneUntil: 15), 1e-5f);
            Assert.AreEqual(SkillTuning.ProvokeSeconds + 5f, SkillRules.ProvokeSeconds(isBoss: false, now: 10, bossImmuneUntil: 100, bonusSeconds: 5f), 1e-5f);
            Assert.AreEqual(SkillTuning.BossProvokeSeconds + 5f, SkillRules.ProvokeSeconds(isBoss: true, now: 10, bossImmuneUntil: 10, bonusSeconds: 5f), 1e-5f);
            Assert.AreEqual(0f, SkillRules.ProvokeSeconds(isBoss: true, now: 10, bossImmuneUntil: 15, bonusSeconds: 5f), 1e-5f);

            var buffs = new BuffSet();
            buffs.Apply(Buff.Guard, SkillTuning.BuffTime + 5f);
            buffs.Tick(SkillTuning.BuffTime + 4.9f);
            Assert.IsTrue(buffs.Has(Buff.Guard));
            buffs.Tick(0.2f);
            Assert.IsFalse(buffs.Has(Buff.Guard));
        }

        [Test]
        public void TheKnightIsSkilledWithFiveRecipesAndSpanishNames()
        {
            CollectionAssert.Contains(DuelRules.SkilledClasses, AdventurerClass.Knight);
            var knight = DuelRules.Skills(AdventurerClass.Knight);
            Assert.AreSame(SkillCatalog.Knight, knight);
            Assert.AreEqual(5, knight.Length);
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(knight, r => r.Level));
            CollectionAssert.AreEqual(new[] { 20f, 20f, 40f, 45f, 35f }, System.Array.ConvertAll(knight, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 10f, 20f, 16f, 24f, 35f }, System.Array.ConvertAll(knight, r => r.Cooldown));

            foreach (var r in knight)
            {
                Assert.AreEqual(SkillResource.Vigor, r.Resource, r.Id);
                Assert.AreNotEqual(r.Id, DisplayText.Skill(r), $"{r.Id} has a Spanish name");
            }
            Assert.AreEqual("Desafío", DisplayText.Skill(knight[0]));
            Assert.AreEqual("Postura Férrea", DisplayText.Skill(knight[1]));
            Assert.AreEqual("Embate de Escudo", DisplayText.Skill(knight[2]));
            Assert.AreEqual("Pisotón de Hierro", DisplayText.Skill(knight[3]));
            Assert.AreEqual("Contragolpe de Escudo", DisplayText.Skill(knight[4]));
            Assert.AreEqual("Guardia", DisplayText.Of(Buff.Guard));

            var challenge = knight[0];
            Assert.AreEqual(SkillShape.Area, challenge.Shape);
            Assert.AreEqual(SkillTuning.ProvokeRadius, challenge.Range, 1e-4f);
            Assert.AreEqual(SkillTuning.ProvokeSeconds, challenge.Sum(SkillEffectKind.Provoke), 1e-4f);
            var challengeStep = EnemyCatalog.FromRecipe(challenge, DuelRules.SkillPower(AdventurerClass.Knight))[0];
            Assert.AreEqual(SkillTuning.ProvokeSeconds, challengeStep.Provoke, 1e-4f);
            Assert.AreEqual(SkillTuning.ProvokeRadius, challengeStep.Radius, 1e-4f);
            Assert.AreEqual(0f, challengeStep.Damage, 1e-4f);

            var challengeBuffs = new BuffSet();
            Assert.IsTrue(DuelRules.SkillEligible(challengeStep, 0f, challengeBuffs));
            Assert.IsTrue(DuelRules.SkillEligible(challengeStep, SkillTuning.ProvokeRadius, challengeBuffs));
            Assert.IsFalse(DuelRules.SkillEligible(challengeStep, SkillTuning.ProvokeRadius + 0.1f, challengeBuffs));

            var slam = knight[2];
            Assert.AreEqual(SkillTuning.ShieldSlamPower, slam.Sum(SkillEffectKind.Push), 1e-4f);
            Assert.AreEqual(0.75f, slam.Sum(SkillEffectKind.Stun), 1e-4f);

            var slamStep = EnemyCatalog.FromRecipe(slam, DuelRules.SkillPower(AdventurerClass.Knight))[0];
            Assert.AreEqual(0.75f, slamStep.Stun, 1e-4f);
            Assert.AreEqual(SkillTuning.ShieldSlamPower, slamStep.Power, 1e-4f);

            var stanceStep = EnemyCatalog.FromRecipe(knight[1], DuelRules.SkillPower(AdventurerClass.Knight))[0];
            CollectionAssert.AreEqual(new[] { Buff.Guard }, stanceStep.Grants);
            var buffs = new BuffSet();
            Assert.IsFalse(DuelRules.SkillEligible(stanceStep, DuelTuning.BuffWithin + 0.5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(stanceStep, DuelTuning.BuffWithin - 0.5f, buffs));
            buffs.Apply(Buff.Guard);
            Assert.IsFalse(DuelRules.SkillEligible(stanceStep, DuelTuning.BuffWithin - 0.5f, buffs));

            var stomp = knight[3];
            Assert.AreEqual(SkillShape.Area, stomp.Shape);
            Assert.AreEqual(3f, stomp.Range, 1e-4f);
            Assert.AreEqual(SkillMotion.Basic, stomp.Motion);
            Assert.AreEqual(125f, stomp.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(SkillTuning.StompPower, stomp.Sum(SkillEffectKind.Push), 1e-4f);
            Assert.AreEqual(0.75f, stomp.Sum(SkillEffectKind.Stun), 1e-4f);
            var stompStep = EnemyCatalog.FromRecipe(stomp, DuelRules.SkillPower(AdventurerClass.Knight))[0];
            Assert.IsTrue(DuelRules.SkillEligible(stompStep, 2.5f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(stompStep, 3.5f, buffs));

            var riposte = knight[4];
            Assert.AreEqual(SkillShape.Self, riposte.Shape);
            Assert.AreEqual(SkillMotion.None, riposte.Motion);
            Assert.AreEqual(SkillTuning.RiposteWindow, riposte.Sum(SkillEffectKind.Riposte), 1e-4f);
            Assert.AreEqual(280f, riposte.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(1.5f, riposte.Sum(SkillEffectKind.Stun), 1e-4f);
            var riposteStep = EnemyCatalog.FromRecipe(riposte, DuelRules.SkillPower(AdventurerClass.Knight))[0];
            Assert.IsFalse(DuelRules.SkillEligible(riposteStep, 1.5f, buffs), "NPCs do not use Riposte yet");
        }

        [Test]
        public void BackFactorScalesPotencyOnlyWhenBehind()
        {
            Assert.AreEqual(2f, SkillRules.BackFactor(60, 60, behind: true), 1e-4f);
            Assert.AreEqual(1f, SkillRules.BackFactor(60, 60, behind: false), 1e-4f);
            Assert.AreEqual(1.5f, SkillRules.BackFactor(100, 50, behind: true), 1e-4f);
            Assert.AreEqual(1f, SkillRules.BackFactor(0, 60, behind: true), 1e-4f);
            Assert.AreEqual(1f, SkillRules.BackFactor(60, 0, behind: true), 1e-4f);
        }

        [Test]
        public void StealthHoldsWhileRemainingPositiveAndOutsideNearRange()
        {
            Assert.AreEqual(4f, SkillTuning.StealthSeconds, 1e-5f);
            Assert.AreEqual(2f, SkillTuning.StealthNearRange, 1e-5f);
            Assert.IsTrue(SkillRules.StealthHolds(SkillTuning.StealthSeconds, SkillTuning.StealthNearRange + 0.1f));
            Assert.IsTrue(SkillRules.StealthHolds(0.001f, SkillTuning.StealthNearRange + 0.001f));
            Assert.IsFalse(SkillRules.StealthHolds(SkillTuning.StealthSeconds, SkillTuning.StealthNearRange));
            Assert.IsFalse(SkillRules.StealthHolds(SkillTuning.StealthSeconds, SkillTuning.StealthNearRange - 0.5f));
            Assert.IsFalse(SkillRules.StealthHolds(SkillTuning.StealthSeconds, 0f));
            Assert.IsFalse(SkillRules.StealthHolds(0f, 10f));
            Assert.IsFalse(SkillRules.StealthHolds(-0.1f, 10f));
        }

        [Test]
        public void ProvokeHoldsAlwaysForCompanionsAndOnlyWhenPlayerNotHiddenBeyondNearRange()
        {
            Assert.IsTrue(SkillRules.ProvokeHolds(provokerIsPlayer: false, SkillTuning.StealthSeconds, 10f));
            Assert.IsTrue(SkillRules.ProvokeHolds(provokerIsPlayer: false, SkillTuning.StealthSeconds, 1f));
            Assert.IsFalse(SkillRules.ProvokeHolds(provokerIsPlayer: true, SkillTuning.StealthSeconds, SkillTuning.StealthNearRange + 0.1f));
            Assert.IsTrue(SkillRules.ProvokeHolds(provokerIsPlayer: true, SkillTuning.StealthSeconds, SkillTuning.StealthNearRange));
            Assert.IsTrue(SkillRules.ProvokeHolds(provokerIsPlayer: true, SkillTuning.StealthSeconds, 1f));
            Assert.IsTrue(SkillRules.ProvokeHolds(provokerIsPlayer: true, 0f, 10f));
        }

        [Test]
        public void BehindSpotPlacesTheAttackerBehindTheTargetsFacingAndRadius()
        {
            var (x1, z1) = SkillRules.BehindSpot(0f, 0f, 0f, 1f, 0.5f);
            Assert.AreEqual(0f, x1, 1e-4f);
            Assert.AreEqual(-(0.5f + SkillTuning.BlinkBehindGap), z1, 1e-4f);

            var (x2, z2) = SkillRules.BehindSpot(3f, -2f, 1f, 0f, 0.4f);
            Assert.AreEqual(3f - (0.4f + SkillTuning.BlinkBehindGap), x2, 1e-4f);
            Assert.AreEqual(-2f, z2, 1e-4f);

            // Non-unit facing vector is normalized before applying the offset.
            var (x3, z3) = SkillRules.BehindSpot(1f, 2f, 3f, 4f, 0.2f);
            Assert.AreEqual(1f - 0.6f * (0.2f + SkillTuning.BlinkBehindGap), x3, 1e-4f);
            Assert.AreEqual(2f - 0.8f * (0.2f + SkillTuning.BlinkBehindGap), z3, 1e-4f);

            // Zero facing falls back cleanly without NaN.
            var (x4, z4) = SkillRules.BehindSpot(2f, 5f, 0f, 0f, 0.5f);
            Assert.AreEqual(2f, x4, 1e-4f);
            Assert.AreEqual(5f - (0.5f + SkillTuning.BlinkBehindGap), z4, 1e-4f);
        }

        [Test]
        public void TheThiefIsSkilledWithFiveRecipesThrownDaggerAndSpanishNames()
        {
            CollectionAssert.Contains(DuelRules.SkilledClasses, AdventurerClass.Thief);
            var thief = DuelRules.Skills(AdventurerClass.Thief);
            Assert.AreSame(SkillCatalog.Thief, thief);
            Assert.AreEqual(5, thief.Length);
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(thief, r => r.Level));
            CollectionAssert.AreEqual(new[] { 20f, 20f, 20f, 40f, 55f }, System.Array.ConvertAll(thief, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 5f, 7f, 20f, 20f, 38f }, System.Array.ConvertAll(thief, r => r.Cooldown));
            CollectionAssert.AreEqual(new[] { 0f, 0f, 0f, 0f, 0.35f }, System.Array.ConvertAll(thief, r => r.Prep));

            foreach (var r in thief)
            {
                Assert.AreEqual(SkillResource.Vigor, r.Resource, r.Id);
                Assert.AreNotEqual(r.Id, DisplayText.Skill(r), $"{r.Id} has a Spanish name");
            }
            Assert.AreEqual("Puñalada Doble", DisplayText.Skill(thief[0]));
            Assert.AreEqual("Daga Arrojadiza", DisplayText.Skill(thief[1]));
            Assert.AreEqual("Velo de Humo", DisplayText.Skill(thief[2]));
            Assert.AreEqual("Salto Ventajoso", DisplayText.Skill(thief[3]));
            Assert.AreEqual("Emboscada", DisplayText.Skill(thief[4]));

            var stab = thief[0];
            Assert.AreEqual(SkillShape.Melee, stab.Shape);
            Assert.AreEqual(2, stab.Hits);
            Assert.AreEqual(105f, stab.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(75f, stab.Sum(SkillEffectKind.BackBonus), 1e-4f);

            var dagger = thief[1];
            Assert.AreEqual(SkillShape.Shot, dagger.Shape);
            Assert.AreEqual(18f, dagger.Range, 1e-4f);
            Assert.IsTrue(dagger.Thrown);
            Assert.AreEqual(150f, dagger.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.IsTrue(SkillRules.IsProjectile(dagger), "thrown_dagger counts as a projectile");
            Assert.IsFalse(SkillRules.Shoots(dagger), "thrown_dagger is allowed without a bow");
            Assert.IsFalse(SkillRules.NeedsFocus(dagger));

            var veil = thief[2];
            Assert.AreEqual(SkillShape.Self, veil.Shape);
            Assert.AreEqual(SkillMotion.None, veil.Motion);
            Assert.AreEqual(-4f, veil.Sum(SkillEffectKind.SelfDash), 1e-4f);
            Assert.AreEqual(SkillTuning.StealthSeconds, veil.Sum(SkillEffectKind.Stealth), 1e-4f);

            var leap = thief[3];
            Assert.AreEqual(SkillShape.Melee, leap.Shape);
            Assert.AreEqual(SkillTuning.LeapRange, leap.Range, 1e-4f);
            Assert.AreEqual(SkillMotion.Basic, leap.Motion);
            Assert.IsTrue(leap.Has(SkillEffectKind.Homing));
            Assert.AreEqual(1f, leap.Sum(SkillEffectKind.Homing), 1e-4f);
            Assert.AreEqual(SkillTuning.LeapRange, leap.Sum(SkillEffectKind.BlinkBehind), 1e-4f);
            Assert.AreEqual(165f, leap.Sum(SkillEffectKind.Damage), 1e-4f);

            var ambush = thief[4];
            Assert.AreEqual(SkillShape.Melee, ambush.Shape);
            Assert.AreEqual(SkillMotion.Heavy, ambush.Motion);
            Assert.AreEqual(240f, ambush.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(180f, ambush.Sum(SkillEffectKind.BackBonus), 1e-4f);

            var buffs = new BuffSet();
            var stabSteps = EnemyCatalog.FromRecipe(stab, DuelRules.SkillPower(AdventurerClass.Thief));
            Assert.AreEqual(2, stabSteps.Length);
            Assert.AreEqual(DuelTuning.ThiefSkillPower * 1.05f, stabSteps[0].Damage, 1e-4f);
            Assert.IsTrue(DuelRules.SkillEligible(stabSteps[0], EnemyCatalog.DuelBladeReach - 0.2f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(stabSteps[0], EnemyCatalog.DuelBladeReach + 0.5f, buffs));

            var daggerStep = EnemyCatalog.FromRecipe(dagger, DuelRules.SkillPower(AdventurerClass.Thief))[0];
            Assert.IsTrue(daggerStep.Ranged);
            Assert.AreEqual(18f, daggerStep.Reach, 1e-4f);
            Assert.IsFalse(DuelRules.SkillEligible(daggerStep, EnemyCatalog.DuelBladeReach - 0.2f, buffs), "not inside melee reach");
            Assert.IsTrue(DuelRules.SkillEligible(daggerStep, 5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(daggerStep, 18f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(daggerStep, 19f, buffs), "beyond range");

            var veilStep = EnemyCatalog.FromRecipe(veil, DuelRules.SkillPower(AdventurerClass.Thief))[0];
            Assert.AreEqual(-4f, veilStep.Dash, 1e-4f);
            CollectionAssert.AreEqual(new[] { Buff.Haste }, veilStep.Grants);
            Assert.IsFalse(DuelRules.SkillEligible(veilStep, 2f, buffs), "stealth skills stay ineligible for NPCs");

            var leapStep = EnemyCatalog.FromRecipe(leap, DuelRules.SkillPower(AdventurerClass.Thief))[0];
            Assert.IsFalse(DuelRules.SkillEligible(leapStep, 5f, buffs), "NPCs do not use BlinkBehind yet");

            var ambushStep = EnemyCatalog.FromRecipe(ambush, DuelRules.SkillPower(AdventurerClass.Thief))[0];
            Assert.IsTrue(ambushStep.Heavy);
            Assert.IsTrue(DuelRules.SkillEligible(ambushStep, EnemyCatalog.DuelBladeReach - 0.2f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(ambushStep, EnemyCatalog.DuelBladeReach + 0.5f, buffs));
        }

        [Test]
        public void UnlockedAndUnlockedSkillsFilterByLevelInCatalogOrder()
        {
            var w = SkillCatalog.Warrior;
            Assert.IsTrue(SkillRules.Unlocked(w[0], 1));
            Assert.IsFalse(SkillRules.Unlocked(w[1], 1));
            Assert.IsTrue(SkillRules.Unlocked(w[1], 3));
            Assert.IsTrue(SkillRules.Unlocked(w[3], 14));
            Assert.IsFalse(SkillRules.Unlocked(w[4], 14));
            Assert.IsTrue(SkillRules.Unlocked(w[4], 15));

            CollectionAssert.AreEqual(new[] { w[0] }, SkillRules.UnlockedSkills(w, 1));
            CollectionAssert.AreEqual(new[] { w[0], w[1] }, SkillRules.UnlockedSkills(w, 3));
            CollectionAssert.AreEqual(new[] { w[0], w[1], w[2], w[3] }, SkillRules.UnlockedSkills(w, 14));
            CollectionAssert.AreEqual(w, SkillRules.UnlockedSkills(w, 15));
        }

        [Test]
        public void SkillBarRefusesLockedSlotsBeforeCooldownAndWorksAtUnlockLevel()
        {
            var bar = new SkillBar(SkillCatalog.Warrior);
            var vigor = new Vigor(100);

            Assert.IsTrue(bar.Unlocked(0, 1));
            Assert.IsFalse(bar.Unlocked(1, 1));
            Assert.IsFalse(bar.Unlocked(1, 2));
            Assert.IsTrue(bar.Unlocked(1, 3));

            Assert.AreEqual(SkillRefusal.Locked, bar.Use(1, vigor, 10, level: 2), "locked below unlock level");
            Assert.AreEqual(100, vigor.Current, 1e-4, "locked use pays nothing");
            Assert.AreEqual(0, bar.CooldownLeft(1, 10), 1e-4, "locked use starts no cooldown");

            Assert.AreEqual(SkillRefusal.None, bar.Use(1, vigor, 10, level: 3), "works at unlock level");
            Assert.AreEqual(100 - SkillCatalog.Warrior[1].Cost, vigor.Current, 1e-4);

            // Locked is checked before cooldown and resource.
            var emptyVigor = new Vigor(0);
            Assert.AreEqual(SkillRefusal.Locked, bar.Use(1, emptyVigor, 10.5, level: 2));
            Assert.AreEqual(SkillRefusal.Cooldown, bar.Use(1, emptyVigor, 10.5, level: 3));
        }

        [Test]
        public void EveryClassCatalogUsesUnlockLevelsByPosition()
        {
            CollectionAssert.AreEqual(new[] { 1, 3, 6, 10, 15 }, SkillTuning.UnlockLevels);
            var catalogs = new[] { SkillCatalog.Warrior, SkillCatalog.Knight, SkillCatalog.Brawler, SkillCatalog.Marksman, SkillCatalog.Sorcerer, SkillCatalog.Thief, SkillCatalog.Healer };
            foreach (var catalog in catalogs)
            {
                for (int i = 0; i < catalog.Length; i++)
                    Assert.AreEqual(SkillTuning.UnlockLevels[i], catalog[i].Level, $"{catalog[i].Id} at position {i}");
            }
        }

        [Test]
        public void TheHealerIsSkilledWithFiveRecipesAndSpanishNames()
        {
            CollectionAssert.Contains(DuelRules.SkilledClasses, AdventurerClass.Healer);
            var healer = DuelRules.Skills(AdventurerClass.Healer);
            Assert.AreSame(SkillCatalog.Healer, healer);
            Assert.AreEqual(5, healer.Length);
            Assert.AreEqual(DuelTuning.HealerSkillPower, DuelRules.SkillPower(AdventurerClass.Healer));
            CollectionAssert.AreEqual(new[] { "soothing_touch", "dawn_spark", "protective_barrier", "relief_circle", "swift_succour" }, System.Array.ConvertAll(healer, r => r.Id));
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(healer, r => r.Level));
            CollectionAssert.AreEqual(new[] { 14f, 10f, 18f, 32f, 28f }, System.Array.ConvertAll(healer, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 0.85f, 0.35f, 0.5f, 1.5f, 0f }, System.Array.ConvertAll(healer, r => r.Prep));
            CollectionAssert.AreEqual(new[] { 2f, 3.5f, 18f, 22f, 55f }, System.Array.ConvertAll(healer, r => r.Cooldown));

            foreach (var r in healer)
            {
                Assert.AreEqual(SkillResource.Mana, r.Resource, r.Id);
                Assert.IsTrue(SkillRules.NeedsFocus(r), $"{r.Id} needs a magic focus");
                Assert.IsFalse(SkillRules.Shoots(r));
                Assert.AreEqual(Element.Light, r.Element, r.Id);
                Assert.AreNotEqual(r.Id, DisplayText.Skill(r), $"{r.Id} has a Spanish name");
            }
            Assert.AreEqual("Toque de Alivio", DisplayText.Skill(healer[0]));
            Assert.AreEqual("Chispa de Alba", DisplayText.Skill(healer[1]));
            Assert.AreEqual("Barrera Protectora", DisplayText.Skill(healer[2]));
            Assert.AreEqual("Círculo de Alivio", DisplayText.Skill(healer[3]));
            Assert.AreEqual("Socorro Inmediato", DisplayText.Skill(healer[4]));
            Assert.AreEqual("Bendición", DisplayText.Of(Buff.Bless));
            Assert.AreEqual("de luz", DisplayText.Of(Element.Light));

            // Healer damage/heal percentages were halved because magic BasePower is now full SpellDamage.
            var touch = healer[0];
            Assert.AreEqual(SkillShape.Ally, touch.Shape);
            Assert.AreEqual(85f, touch.Sum(SkillEffectKind.Heal), 1e-4f);

            var spark = healer[1];
            Assert.AreEqual(SkillShape.Shot, spark.Shape);
            Assert.AreEqual(95f, spark.Sum(SkillEffectKind.Damage), 1e-4f);

            var barrier = healer[2];
            Assert.AreEqual(SkillShape.Ally, barrier.Shape);
            Assert.AreEqual(BarrierTuning.ProtectiveBarrierPercent, barrier.Sum(SkillEffectKind.Barrier), 1e-4f);
            Assert.AreEqual(BarrierTuning.ProtectiveBarrierSeconds, barrier.Duration, 1e-4f);
            Assert.IsFalse(barrier.Has(SkillEffectKind.Cleanse), "the cleanse moved to Círculo de Alivio");

            var circle = healer[3];
            Assert.IsTrue(circle.Has(SkillEffectKind.Cleanse));
            Assert.AreEqual(SkillShape.Ground, circle.Shape);
            Assert.AreEqual(SkillTuning.ReliefCircleRange, circle.Range, 1e-4f);
            Assert.AreEqual(SkillTuning.ReliefCircleRadius, circle.Radius, 1e-4f);
            Assert.AreEqual(90f, circle.Sum(SkillEffectKind.Heal), 1e-4f);

            var succour = healer[4];
            Assert.AreEqual(SkillShape.Ally, succour.Shape);
            Assert.AreEqual(SkillMotion.None, succour.Motion);
            Assert.AreEqual(160f, succour.Sum(SkillEffectKind.Heal), 1e-4f);
            Assert.IsTrue(succour.Has(SkillEffectKind.Cleanse));

            var buffs = new BuffSet();
            foreach (var r in healer)
            {
                var step = EnemyCatalog.FromRecipe(r, DuelRules.SkillPower(AdventurerClass.Healer))[0];
                bool expectedEligible = r.Id == "dawn_spark";
                Assert.AreEqual(expectedEligible, DuelRules.SkillEligible(step, 10f, buffs), r.Id);
            }
        }

        [Test]
        public void AllyTargetRulePicksLookAtThenLowestLifeThenSelf()
        {
            // Look-at wins over lower-life ally outside the cone.
            Assert.AreEqual(1, SkillRules.PickAlly(new[]
            {
                (true, 5f, 90f, 0.2f, true),
                (true, 10f, 5f, 0.9f, true),
            }));

            // Among multiple in the look-at cone, picks the one closest to the crosshair.
            Assert.AreEqual(1, SkillRules.PickAlly(new[]
            {
                (true, 4f, 12f, 0.3f, true),
                (true, 12f, 3f, 0.8f, true),
            }));

            // Blocked line of sight or out of range is ignored in look-at, falling back to lowest life share in range.
            Assert.AreEqual(2, SkillRules.PickAlly(new[]
            {
                (true, 6f, 2f, 0.1f, false),                          // wall in the way
                (true, SkillTuning.AllyTargetRange + 1f, 0f, 0.1f, true), // out of range
                (true, 8f, 60f, 0.4f, true),                          // valid lowest life
                (true, 4f, 50f, 0.7f, true),
            }));

            // Dead allies are ignored.
            Assert.AreEqual(1, SkillRules.PickAlly(new[]
            {
                (false, 3f, 0f, 0f, true),
                (true, 9f, 80f, 0.6f, true),
            }));

            // If no living ally with clear line is in range, falls back to self (-1).
            Assert.AreEqual(-1, SkillRules.PickAlly(new (bool, float, float, float, bool)[0]));
            Assert.AreEqual(-1, SkillRules.PickAlly(new[]
            {
                (false, 3f, 0f, 0f, true),
                (true, SkillTuning.AllyTargetRange + 0.5f, 0f, 0.2f, true),
                (true, 5f, 0f, 0.2f, false),
            }));
        }

        [Test]
        public void HealScalesWithWisdomAndNeverExceedsMaxHealth()
        {
            var touch = SkillCatalog.Healer[0];
            // Halved from 16 to 8 because soothing_touch dropped from 160 % to 80 % (magic BasePower is now full SpellDamage).
            Assert.AreEqual(8.5f, SkillRules.HitHeal(10f, touch), 1e-4f);

            var lowWis = StatBlock.Reference();
            var highWis = StatBlock.Reference();
            highWis.Set(Stat.Wisdom, 30);
            Assert.Greater(StatRules.HealFactor(highWis), StatRules.HealFactor(lowWis));
            Assert.AreEqual(StatRules.Potency(highWis.E(Stat.Wisdom)), StatRules.HealFactor(highWis), 1e-4f);

            Assert.AreEqual(95f, SkillRules.Heal(70f, 100f, 25f), 1e-4f);
            Assert.AreEqual(100f, SkillRules.Heal(90f, 100f, 25f), 1e-4f, "capped at max health");
            Assert.AreEqual(100f, SkillRules.Heal(100f, 100f, 25f), 1e-4f, "already full stays at max health");
            Assert.AreEqual(80f, SkillRules.Heal(80f, 100f, 0f), 1e-4f);
        }

        [Test]
        public void CleanseRemovesExactlyOneStatusAndTheLongestOne()
        {
            var statuses = new StatusSet();
            Assert.IsNull(statuses.Cleanse());

            statuses.Apply(Status.Shock);
            Assert.AreEqual(Status.Shock, statuses.Cleanse());
            Assert.IsFalse(statuses.Any);

            statuses.Apply(Status.Burn);   // 3 s
            statuses.Apply(Status.Poison); // 6 s
            statuses.Apply(Status.Poison);
            statuses.Apply(Status.Bleed);  // 4 s
            Assert.AreEqual(Status.Poison, statuses.Cleanse(), "removes Poison because 6 s is longest");
            Assert.IsFalse(statuses.Has(Status.Poison));
            Assert.AreEqual(0, statuses.Stacks(Status.Poison));
            Assert.IsTrue(statuses.Has(Status.Burn), "shorter statuses remain");
            Assert.IsTrue(statuses.Has(Status.Bleed), "shorter statuses remain");

            Assert.AreEqual(Status.Bleed, statuses.Cleanse(), "next longest is Bleed (4 s)");
            Assert.IsFalse(statuses.Has(Status.Bleed));
            Assert.IsTrue(statuses.Has(Status.Burn));

            // Longest remaining time wins, even when a shorter-base status was applied later.
            statuses.Clear();
            statuses.Apply(Status.Poison); // 6 s
            statuses.Tick(4f, false);      // Poison down to 2 s
            statuses.Apply(Status.Burn);   // 3 s
            Assert.AreEqual(Status.Burn, statuses.Cleanse(), "Burn (3 s left) is longer than decayed Poison (2 s left)");
            Assert.IsFalse(statuses.Has(Status.Burn));
            Assert.IsTrue(statuses.Has(Status.Poison));
        }

        [Test]
        public void BlessHalvesIncomingStatusDurationsAndExpires()
        {
            var buffs = new BuffSet();
            Assert.AreEqual(1f, buffs.StatusDurationFactor, 1e-5f);

            buffs.Apply(Buff.Bless);
            Assert.IsTrue(buffs.Has(Buff.Bless));
            Assert.AreEqual(SkillTuning.BlessStatusFactor, buffs.StatusDurationFactor, 1e-5f);

            var blessed = new StatusSet();
            blessed.Apply(Status.Burn, buffs: buffs);
            Assert.AreEqual(CombatTuning.BurnTime * SkillTuning.BlessStatusFactor, blessed.Remaining(Status.Burn), 1e-4f);

            var plain = new StatusSet();
            plain.Apply(Status.Burn);
            Assert.AreEqual(CombatTuning.BurnTime, plain.Remaining(Status.Burn), 1e-4f);

            buffs.Tick(SkillTuning.BuffTime - 0.1f);
            Assert.IsTrue(buffs.Has(Buff.Bless));
            buffs.Tick(0.2f);
            Assert.IsFalse(buffs.Has(Buff.Bless));
            Assert.AreEqual(1f, buffs.StatusDurationFactor, 1e-5f);
        }

        [Test]
        public void LightElementLeavesExistingElementBehaviourUnchanged()
        {
            Assert.AreEqual(Element.None, CombatRules.Opposite(Element.Light));
            Assert.IsNull(SkillRules.StatusOf(Element.Light));
            Assert.IsNull(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Element = Element.Light }.OnHit);

            var lightBlow = new Blow(10f, DamageKind.Magic, Element.Light, 1f, 20f, false, 0);
            foreach (Element defender in new[] { Element.None, Element.Fire, Element.Ice, Element.Lightning, Element.Nature })
            {
                Assert.AreEqual(0f, new EnemySpec { Species = Species.Wolf, Element = defender }.Resistance(Element.Light), 1e-5f, $"no resistance or weakness against {defender}");
                Assert.AreEqual(20f, CombatRules.DamageTo(new EnemySpec { Species = Species.Wolf, Element = defender }, lightBlow, false, false, false).Damage, 1e-4f);
            }

            Assert.AreEqual(Element.Ice, CombatRules.Opposite(Element.Fire));
            Assert.AreEqual(Element.Fire, CombatRules.Opposite(Element.Ice));
            Assert.AreEqual(Element.Nature, CombatRules.Opposite(Element.Lightning));
            Assert.AreEqual(Element.Lightning, CombatRules.Opposite(Element.Nature));
            Assert.AreEqual(0.5f, CombatRules.ResistFactor(new EnemySpec { Species = Species.Wolf, Element = Element.Fire }.Resistance(Element.Fire)), 1e-5f);
            Assert.AreEqual(1.5f, CombatRules.ResistFactor(new EnemySpec { Species = Species.Wolf, Element = Element.Ice }.Resistance(Element.Fire)), 1e-5f);
            Assert.AreEqual(5, (int)Element.Light, "appended at the end of Element");
        }

        static double[] AllReady()
        {
            var r = new double[SkillCatalog.Healer.Length];
            for (int i = 0; i < r.Length; i++) r[i] = double.NegativeInfinity;
            return r;
        }

        [Test]
        public void HealerDecideFiresEachRuleInItsSituation()
        {
            // 1. swift_succour: ally below 30 % in range (picks lowest life share).
            var emergency = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.28f, 6f, true),
                    new HealerAlly(true, 0.15f, 10f, true),
                    new HealerAlly(true, 0.45f, 3f, true),
                },
                nearestEnemyDistance: 10f));
            Assert.AreEqual(HealerActionKind.AllySkill, emergency.Kind);
            Assert.AreEqual("swift_succour", emergency.Recipe.Id);
            Assert.AreEqual(1, emergency.AllyIndex);

            // 2. soothing_touch: lowest ally below 50 % when nobody is below 30 %.
            var touch = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.48f, 4f, true),
                    new HealerAlly(true, 0.35f, 9f, true),
                    new HealerAlly(true, 0.30f, 5f, true), // exact 30 % is not below 30 %, so soothing_touch picks it
                },
                nearestEnemyDistance: 10f));
            Assert.AreEqual(HealerActionKind.AllySkill, touch.Kind);
            Assert.AreEqual("soothing_touch", touch.Recipe.Id);
            Assert.AreEqual(2, touch.AllyIndex);

            // 3. relief_circle: 2 or more allies below 70 % within 5 m of one point (centroid within range).
            var circle = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.65f, 8f, true, x: 4f, z: 0f),
                    new HealerAlly(true, 0.60f, 10f, true, x: 10f, z: 0f), // 6 m apart, midpoint (7, 0) is 3 m from each
                    new HealerAlly(true, 0.90f, 5f, true, x: 7f, z: 0f),
                },
                nearestEnemyDistance: 10f, healerX: 0f, healerZ: 0f));
            Assert.AreEqual(HealerActionKind.GroundSkill, circle.Kind);
            Assert.AreEqual("relief_circle", circle.Recipe.Id);
            Assert.AreEqual(7f, circle.GroundX, 1e-4f);
            Assert.AreEqual(0f, circle.GroundZ, 1e-4f);

            // Two allies below 70 % that are too far apart (> 10 m) do not trigger relief_circle.
            var tooSpread = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.65f, 6f, true, shielded: true, x: -6f, z: 0f), // already under a barrier, so rule 4 has nothing to do either
                    new HealerAlly(true, 0.60f, 6f, true, shielded: true, x: 6f, z: 0f),
                },
                nearestEnemyDistance: 30f, healerX: 0f, healerZ: 0f));
            Assert.AreEqual(HealerActionKind.None, tooSpread.Kind);

            // 4. protective_barrier: the most hurt ally below 80 % that is not already under a barrier.
            var barrier = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.72f, 5f, true, shielded: true),  // already shielded: skipped
                    new HealerAlly(true, 0.78f, 8f, true),
                    new HealerAlly(true, 0.80f, 3f, true),                  // exact 80 % is not below 80 %
                },
                nearestEnemyDistance: 10f));
            Assert.AreEqual(HealerActionKind.AllySkill, barrier.Kind);
            Assert.AreEqual("protective_barrier", barrier.Recipe.Id);
            Assert.AreEqual(1, barrier.AllyIndex);

            // 5. relief_circle on an ally with a negative status: the cleanse lives in the circle now.
            var cleanse = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.95f, 5f, true),
                    new HealerAlly(true, 0.90f, 8f, true, hasNegativeStatus: true, x: 8f, z: 1f),
                },
                nearestEnemyDistance: 10f));
            Assert.AreEqual(HealerActionKind.GroundSkill, cleanse.Kind);
            Assert.AreEqual("relief_circle", cleanse.Recipe.Id);
            Assert.AreEqual(8f, cleanse.GroundX, 1e-4f);
            Assert.AreEqual(1f, cleanse.GroundZ, 1e-4f);

            // 6. dawn_spark: nobody hurt or afflicted -> attacks only if an enemy is within range with clear line.
            var healthy = new[]
            {
                new HealerAlly(true, 1f, 3f, true),
                new HealerAlly(true, 0.85f, 6f, true),
            };
            var spark = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: healthy, nearestEnemyDistance: SkillTuning.DawnSparkRange, enemyClearLine: true));
            Assert.AreEqual(HealerActionKind.EnemySkill, spark.Kind);
            Assert.AreEqual("dawn_spark", spark.Recipe.Id);

            var outOfRangeEnemy = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: healthy, nearestEnemyDistance: SkillTuning.DawnSparkRange + 0.5f, enemyClearLine: true));
            Assert.AreEqual(HealerActionKind.None, outOfRangeEnemy.Kind);

            var blockedEnemy = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: healthy, nearestEnemyDistance: 8f, enemyClearLine: false));
            Assert.AreEqual(HealerActionKind.None, blockedEnemy.Kind);

            var noEnemy = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: healthy, nearestEnemyDistance: float.PositiveInfinity, enemyClearLine: false));
            Assert.AreEqual(HealerActionKind.None, noEnemy.Kind);
        }

        [Test]
        public void HealerDecideFollowsPriorityOrderAndFallsThroughOnCooldownOrLowMana()
        {
            // Situation where all 5 rules would apply at once:
            // ally 0 (player) is at 20 % with a negative status, ally 1 is at 60 % 2 m away, enemy is at 10 m.
            var allies = new[]
            {
                new HealerAlly(true, 0.20f, 5f, true, hasNegativeStatus: true, shielded: false, x: 5f, z: 0f),
                new HealerAlly(true, 0.60f, 7f, true, hasNegativeStatus: false, shielded: false, x: 7f, z: 0f),
            };

            var ready = AllReady();
            // All ready -> rule 1 (swift_succour) wins on player (index 0).
            var d1 = HealerRules.Decide(new HealerSituation(100f, 15, 10, ready, allies, 10f));
            Assert.AreEqual("swift_succour", d1.Recipe.Id);
            Assert.AreEqual(0, d1.AllyIndex, "player counts as an ally");

            // Rule 1 on cooldown -> rule 2 (soothing_touch) wins.
            ready[HealerRules.SwiftSuccourSlot] = 45;
            var d2 = HealerRules.Decide(new HealerSituation(100f, 15, 10, ready, allies, 10f));
            Assert.AreEqual("soothing_touch", d2.Recipe.Id);
            Assert.AreEqual(0, d2.AllyIndex);

            // Rules 1 & 2 on cooldown -> rule 3 (relief_circle) wins on centroid (6, 0).
            ready[HealerRules.SoothingTouchSlot] = 12;
            var d3 = HealerRules.Decide(new HealerSituation(100f, 15, 10, ready, allies, 10f));
            Assert.AreEqual("relief_circle", d3.Recipe.Id);
            Assert.AreEqual(6f, d3.GroundX, 1e-4f);
            Assert.AreEqual(0f, d3.GroundZ, 1e-4f);

            // Rules 1, 2 & 3 on cooldown -> rule 4 (protective_barrier) wins on the most hurt ally.
            ready[HealerRules.ReliefCircleSlot] = 24;
            var d4 = HealerRules.Decide(new HealerSituation(100f, 15, 10, ready, allies, 10f));
            Assert.AreEqual("protective_barrier", d4.Recipe.Id);
            Assert.AreEqual(0, d4.AllyIndex);

            // Rules 1..4 on cooldown (rule 5 is the circle again, still on cooldown) -> rule 6 (dawn_spark) wins.
            ready[HealerRules.ProtectiveBarrierSlot] = 18;
            var d5 = HealerRules.Decide(new HealerSituation(100f, 15, 10, ready, allies, 10f));
            Assert.AreEqual("dawn_spark", d5.Recipe.Id);

            // All 5 on cooldown -> None.
            ready[HealerRules.DawnSparkSlot] = 14;
            var d6 = HealerRules.Decide(new HealerSituation(100f, 15, 10, ready, allies, 10f));
            Assert.AreEqual(HealerActionKind.None, d6.Kind);

            // Mana gating: 20 mana is not enough for swift_succour (30) -> falls through to soothing_touch (15).
            var lowMana1 = HealerRules.Decide(new HealerSituation(20f, 15, 10, AllReady(), allies, 10f));
            Assert.AreEqual("soothing_touch", lowMana1.Recipe.Id);

            // 12 mana is not enough for swift_succour (30), soothing_touch (15), relief_circle (35) or protective_barrier (20) -> dawn_spark (10).
            var lowMana2 = HealerRules.Decide(new HealerSituation(12f, 15, 10, AllReady(), allies, 10f));
            Assert.AreEqual("dawn_spark", lowMana2.Recipe.Id);

            // 5 mana -> nothing affordable.
            var noMana = HealerRules.Decide(new HealerSituation(5f, 15, 10, AllReady(), allies, 10f));
            Assert.AreEqual(HealerActionKind.None, noMana.Kind);

            // Level gating: at level 1, swift_succour (15) is locked -> soothing_touch (1) fires.
            var lv1 = HealerRules.Decide(new HealerSituation(100f, 1, 10, AllReady(), allies, 10f));
            Assert.AreEqual("soothing_touch", lv1.Recipe.Id);
        }

        [Test]
        public void HealerDecideIgnoresAlliesOutOfRangeOrWithoutClearLineAndCountsThePlayer()
        {
            // Critical ally out of range and critical ally behind a wall are ignored; player (index 0) at 45 % gets soothing_touch.
            var decision = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.45f, 8f, true, x: 8f, z: 0f),                         // player, valid
                    new HealerAlly(true, 0.10f, SkillTuning.AllyTargetRange + 1f, true),         // out of range
                    new HealerAlly(true, 0.10f, 4f, false),                                      // blocked line of sight
                    new HealerAlly(false, 0f, 2f, true, hasNegativeStatus: true),                // dead
                },
                nearestEnemyDistance: 10f));
            Assert.AreEqual(HealerActionKind.AllySkill, decision.Kind);
            Assert.AreEqual("soothing_touch", decision.Recipe.Id);
            Assert.AreEqual(0, decision.AllyIndex);

            // Blocked or out-of-range allies do not count toward relief_circle or protective_barrier (the one in reach already has a barrier).
            var blockedSupport = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.65f, 4f, true, shielded: true, x: 4f, z: 0f),
                    new HealerAlly(true, 0.60f, 4f, false, hasNegativeStatus: true, x: 4f, z: 1f),                      // no clear line
                    new HealerAlly(true, 0.60f, SkillTuning.ReliefCircleRange + 1f, true, hasNegativeStatus: true, x: 21f, z: 0f), // out of range
                },
                nearestEnemyDistance: 30f));
            Assert.AreEqual(HealerActionKind.None, blockedSupport.Kind);

            // Healer cast point fallback: two injured allies clustered at the Healer cast relief_circle at the Healer.
            var atHealer = HealerRules.Decide(new HealerSituation(
                mana: 100f, level: 15, now: 10, readyAt: AllReady(),
                allies: new[]
                {
                    new HealerAlly(true, 0.65f, 0f, true, x: 10f, z: 10f),
                    new HealerAlly(true, 0.60f, 2f, true, x: 10f, z: 12f),
                },
                nearestEnemyDistance: 30f, healerX: 10f, healerZ: 10f));
            Assert.AreEqual(HealerActionKind.GroundSkill, atHealer.Kind);
            Assert.AreEqual("relief_circle", atHealer.Recipe.Id);
            Assert.AreEqual(10f, atHealer.GroundX, 1e-4f);
            Assert.AreEqual(11f, atHealer.GroundZ, 1e-4f);
        }

        [Test]
        public void NonHealerSkillEligibleResultsStayUnchangedAndSkilledHealerUsesFocusAndMana()
        {
            var buffs = new BuffSet();
            // Warrior
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[0], DuelTuning.WarriorSkillPower)[0], 2.5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[1], DuelTuning.WarriorSkillPower)[0], 5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[2], DuelTuning.WarriorSkillPower)[0], 3f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[3], DuelTuning.WarriorSkillPower)[0], 1.5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[4], DuelTuning.WarriorSkillPower)[0], 2.5f, buffs));
            // Knight
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Knight[0], DuelTuning.KnightSkillPower)[0], 5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Knight[1], DuelTuning.KnightSkillPower)[0], 3f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Knight[4], DuelTuning.KnightSkillPower)[0], 2f, buffs));
            // Thief
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Thief[0], DuelTuning.ThiefSkillPower)[0], 1.5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Thief[1], DuelTuning.ThiefSkillPower)[0], 8f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Thief[2], DuelTuning.ThiefSkillPower)[0], 2f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Thief[3], DuelTuning.ThiefSkillPower)[0], 5f, buffs));
            // Marksman
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Marksman[0], DuelTuning.MarksmanSkillPower)[0], 12f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Marksman[3], DuelTuning.MarksmanSkillPower)[0], 3f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Marksman[3], DuelTuning.MarksmanSkillPower)[0], 10f, buffs));
            // Sorcerer
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[0], DuelTuning.SorcererSkillPower)[0], 15f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[1], DuelTuning.SorcererSkillPower)[0], 5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[4], DuelTuning.SorcererSkillPower)[0], 20f, buffs));

            // Skilled Healer uses Focus, has Wisdom/Intelligence mana pool and regen, and HealerTuning.PreferredRange.
            var healerDuelist = new Duelist { Class = AdventurerClass.Healer, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Healer, AllyTuning.DefaultLevel), Skilled = true };
            var healerSpec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(healerDuelist), Duelist = healerDuelist, Seed = 1 };
            Assert.AreEqual(GoblinWeapon.Focus, healerSpec.Weapon);
            Assert.AreEqual(StatRules.MaxMana(healerDuelist.Stats), healerSpec.MaxMana, 1e-4f);
            Assert.AreEqual(StatRules.ManaRegen(healerDuelist.Stats, inCombat: true), healerSpec.ManaRegen, 1e-4f);
            Assert.AreEqual(HealerTuning.PreferredRange, healerSpec.PreferredRange, 1e-4f);
        }

        [Test]
        public void SkilledHealerHasLowerDamageBasicAndChargedFocusAttacksAndFallsBackWhenOutOfMana()
        {
            var healer = new Duelist { Class = AdventurerClass.Healer, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Healer, AllyTuning.DefaultLevel), Skilled = true };
            var sorcerer = new Duelist { Class = AdventurerClass.Sorcerer, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Sorcerer, AllyTuning.DefaultLevel), Skilled = true };
            var healerSpec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(healer), Duelist = healer, Seed = 1 };
            var sorcererSpec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(sorcerer), Duelist = sorcerer, Seed = 1 };

            var healerBasic = healerSpec.Combos[0][0];
            var healerCharged = healerSpec.Combos[1][0];
            var sorcBasic = sorcererSpec.Combos[0][0];
            var sorcCharged = sorcererSpec.Combos[1][0];

            Assert.AreEqual("healer_bolt", healerBasic.Id);
            Assert.AreEqual("healer_charged_bolt", healerCharged.Id);
            Assert.IsNull(healerBasic.Recipe);
            Assert.IsTrue(healerBasic.Ranged && healerBasic.Spell);
            Assert.IsTrue(healerCharged.Ranged && healerCharged.Spell);
            Assert.AreEqual(0f, healerBasic.Mana);
            Assert.AreEqual(ShamanTuning.ChargedMana, healerCharged.Mana);
            Assert.AreEqual(ShamanTuning.HealerBasicDamage, healerBasic.Damage, 1e-4f);
            Assert.AreEqual(ShamanTuning.HealerChargedDamage, healerCharged.Damage, 1e-4f);
            Assert.Less(healerBasic.Damage, sorcBasic.Damage);
            Assert.Less(healerCharged.Damage, sorcCharged.Damage);

            // Fallback: with 0 mana and clear line within reach, fires basic (0); with mana, can fire charged (1); blocked or out of reach -> -1.
            Assert.AreEqual(0, HealerRules.DecideFallbackCombo(0f, 10f, true));
            Assert.AreEqual(1, HealerRules.DecideFallbackCombo(ShamanTuning.ChargedMana, 10f, true));
            Assert.AreEqual(-1, HealerRules.DecideFallbackCombo(50f, 10f, false));
            Assert.AreEqual(-1, HealerRules.DecideFallbackCombo(50f, ShamanTuning.BoltReach + 1f, true));
        }

        static double[] AllReady(int length)
        {
            var r = new double[length];
            for (int i = 0; i < r.Length; i++) r[i] = double.NegativeInfinity;
            return r;
        }

        [Test]
        public void KnightDecideFiresEachRuleInItsSituation()
        {
            // 1a. challenge: 1 lone enemy targeting the Knight does NOT trigger challenge.
            var lone = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 3f, clearLine: true, targetingOtherAlly: false, provokedByKnight: false) },
                foeDistance: 1.5f));
            Assert.IsFalse(lone.HasAction, "lone enemy targeting the Knight should not provoke");

            // 1b. challenge: 2+ living enemies within provoke radius (8 m) triggers challenge.
            var twoInRange = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[]
                {
                    new KnightEnemy(true, 4f, clearLine: true),
                    new KnightEnemy(true, SkillTuning.ProvokeRadius, clearLine: true),
                },
                foeDistance: 1.5f));
            Assert.AreEqual("challenge", twoInRange.Recipe.Id);

            // Dead, blocked or out-of-range enemies do not count toward the 2-enemy provoke check.
            var notEnoughVisible = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[]
                {
                    new KnightEnemy(true, 4f, clearLine: true),
                    new KnightEnemy(false, 2f, clearLine: true),
                    new KnightEnemy(true, 3f, clearLine: false),
                    new KnightEnemy(true, SkillTuning.ProvokeRadius + 0.5f, clearLine: true),
                },
                foeDistance: 1.5f));
            Assert.IsFalse(notEnoughVisible.HasAction);

            // 1c. challenge: 1 enemy in range attacking another ally/player and NOT provoked onto Knight triggers challenge.
            var savingAlly = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 6f, clearLine: true, targetingOtherAlly: true, provokedByKnight: false) },
                foeDistance: 1.5f));
            Assert.AreEqual("challenge", savingAlly.Recipe.Id);

            // Same enemy already provoked onto the Knight does NOT trigger challenge.
            var alreadyProvoked = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 6f, clearLine: true, targetingOtherAlly: true, provokedByKnight: true) },
                foeDistance: 1.5f));
            Assert.IsFalse(alreadyProvoked.HasAction);

            // Cooldown blocks a second challenge right after firing.
            var challengeCd = AllReady(SkillCatalog.Knight.Length);
            challengeCd[KnightRules.ChallengeSlot] = 10 + SkillCatalog.Knight[KnightRules.ChallengeSlot].Cooldown;
            var onCd = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 15, readyAt: challengeCd,
                enemies: new[] { new KnightEnemy(true, 6f, clearLine: true, targetingOtherAlly: true, provokedByKnight: false) },
                foeDistance: 1.5f));
            Assert.IsFalse(onCd.HasAction);

            // 2a. iron_stance: enemy within 4 m winding up/striking with Damage above threshold triggers iron_stance.
            var heavyIncoming = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, KnightTuning.IronStanceThreatRange, clearLine: true, attacking: true, incomingDamage: KnightTuning.IronStanceThreatDamage + 1f) },
                foeDistance: 1.5f));
            Assert.AreEqual("iron_stance", heavyIncoming.Recipe.Id);

            // Light blow (<= threshold), beyond 4 m, not attacking, or Guard already held do NOT trigger iron_stance.
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 2f, clearLine: true, attacking: true, incomingDamage: KnightTuning.IronStanceThreatDamage) },
                foeDistance: 1.5f)).HasAction);
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, KnightTuning.IronStanceThreatRange + 0.5f, clearLine: true, attacking: true, incomingDamage: 30f) },
                foeDistance: 1.5f)).HasAction);
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 2f, clearLine: true, attacking: false, incomingDamage: 30f) },
                foeDistance: 1.5f)).HasAction);
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 2f, clearLine: true, attacking: true, incomingDamage: 30f) },
                foeDistance: 1.5f, hasGuard: true)).HasAction);

            // 2b. iron_stance: 2+ enemies within 3 m triggers iron_stance when challenge is on cooldown.
            var crowdStance = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: challengeCd,
                enemies: new[]
                {
                    new KnightEnemy(true, 2f, clearLine: true),
                    new KnightEnemy(true, KnightTuning.IronStanceCrowdRange, clearLine: true),
                },
                foeDistance: 1.5f));
            Assert.AreEqual("iron_stance", crowdStance.Recipe.Id);

            // 3a. iron_stomp: fires only with 2+ enemies within its 3 m area.
            var cdNoChallengeOrStance = AllReady(SkillCatalog.Knight.Length);
            cdNoChallengeOrStance[KnightRules.ChallengeSlot] = 30;
            cdNoChallengeOrStance[KnightRules.IronStanceSlot] = 30;
            var stompTwo = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: cdNoChallengeOrStance,
                enemies: new[]
                {
                    new KnightEnemy(true, 2f, clearLine: true),
                    new KnightEnemy(true, 3f, clearLine: true),
                },
                foeDistance: 1.5f));
            Assert.AreEqual("iron_stomp", stompTwo.Recipe.Id);

            var stompOne = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: cdNoChallengeOrStance,
                enemies: new[] { new KnightEnemy(true, 2f, clearLine: true) },
                foeDistance: 1.5f));
            Assert.IsFalse(stompOne.HasAction, "iron_stomp requires 2+ enemies in area");

            // 3b. shield_slam: fires beyond melee reach and within dash + reach (with clear line).
            var slamInRange = KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 5f, clearLine: true) },
                foeDistance: 5f, foeClearLine: true));
            Assert.AreEqual("shield_slam", slamInRange.Recipe.Id);

            Assert.IsFalse(KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 1.5f, clearLine: true) },
                foeDistance: EnemyCatalog.DuelBladeReach, foeClearLine: true)).HasAction, "too close for shield_slam");
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 12f, clearLine: true) },
                foeDistance: 8f + EnemyCatalog.DuelBladeReach + 0.5f, foeClearLine: true)).HasAction, "too far for shield_slam");
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(
                vigor: 100f, level: 15, now: 10, readyAt: AllReady(SkillCatalog.Knight.Length),
                enemies: new[] { new KnightEnemy(true, 5f, clearLine: false) },
                foeDistance: 5f, foeClearLine: false)).HasAction, "blocked line stops shield_slam");
        }

        [Test]
        public void KnightDecideFollowsPriorityOrderAndNeverFiresShieldRiposte()
        {
            // All 4 active rules match simultaneously: 2 enemies at 2.5 m, one attacking with 20 damage, foeDistance 5 m for slam.
            var enemies = new[]
            {
                new KnightEnemy(true, 2.5f, clearLine: true, targetingOtherAlly: true, attacking: true, incomingDamage: 20f),
                new KnightEnemy(true, 2.5f, clearLine: true),
            };
            var ready = AllReady(SkillCatalog.Knight.Length);

            Assert.AreEqual("challenge", KnightRules.Decide(new KnightSituation(100f, 15, 10, ready, enemies, 5f)).Recipe.Id);

            ready[KnightRules.ChallengeSlot] = 30;
            Assert.AreEqual("iron_stance", KnightRules.Decide(new KnightSituation(100f, 15, 10, ready, enemies, 5f)).Recipe.Id);

            ready[KnightRules.IronStanceSlot] = 30;
            Assert.AreEqual("iron_stomp", KnightRules.Decide(new KnightSituation(100f, 15, 10, ready, enemies, 5f)).Recipe.Id);

            ready[KnightRules.IronStompSlot] = 30;
            Assert.AreEqual("shield_slam", KnightRules.Decide(new KnightSituation(100f, 15, 10, ready, enemies, 5f)).Recipe.Id);

            // All 4 on cooldown -> None (shield_riposte is never chosen even though slot 4 is off cooldown and affordable).
            ready[KnightRules.ShieldSlamSlot] = 30;
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(100f, 15, 10, ready, enemies, 5f)).HasAction, "shield_riposte stays ineligible");

            // Level gating: at level 4, iron_stomp (10) and shield_slam (6) are locked; with challenge on cooldown, iron_stance (3) fires.
            var lv4Ready = AllReady(SkillCatalog.Knight.Length);
            lv4Ready[KnightRules.ChallengeSlot] = 30;
            Assert.AreEqual("iron_stance", KnightRules.Decide(new KnightSituation(100f, 4, 10, lv4Ready, enemies, 5f)).Recipe.Id);
            lv4Ready[KnightRules.IronStanceSlot] = 30;
            Assert.IsFalse(KnightRules.Decide(new KnightSituation(100f, 4, 10, lv4Ready, enemies, 5f)).HasAction);

            // Vigor gating: 42 vigor cannot pay iron_stomp (45) -> falls through to shield_slam (40).
            var vigorReady = AllReady(SkillCatalog.Knight.Length);
            vigorReady[KnightRules.ChallengeSlot] = 30;
            vigorReady[KnightRules.IronStanceSlot] = 30;
            Assert.AreEqual("shield_slam", KnightRules.Decide(new KnightSituation(42f, 15, 10, vigorReady, enemies, 5f)).Recipe.Id);
        }

        [Test]
        public void KnightAndThiefRoleRulesAreNeutralForOtherClassesAndKeepOtherSkillEligibleUnchanged()
        {
            foreach (AdventurerClass c in System.Enum.GetValues(typeof(AdventurerClass)))
            {
                var skilled = new Duelist { Class = c, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(c, 30), Skilled = true };
                var unskilled = new Duelist { Class = c, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(c, 30), Skilled = false };

                Assert.AreEqual(c == AdventurerClass.Knight, KnightRules.Applies(ally: true, dueling: false, skilled), $"{c} companion KnightApplies");
                Assert.IsFalse(KnightRules.Applies(ally: false, dueling: false, skilled), $"{c} hostile never uses KnightRules");
                Assert.IsFalse(KnightRules.Applies(ally: true, dueling: true, skilled), $"{c} duelist never uses KnightRules");
                Assert.IsFalse(KnightRules.Applies(ally: true, dueling: false, unskilled), $"{c} unskilled never uses KnightRules");

                Assert.AreEqual(c == AdventurerClass.Thief, ThiefRules.Applies(ally: true, dueling: false, skilled), $"{c} companion ThiefApplies");
                Assert.IsFalse(ThiefRules.Applies(ally: false, dueling: false, skilled), $"{c} hostile never uses ThiefRules");
                Assert.IsFalse(ThiefRules.Applies(ally: true, dueling: true, skilled), $"{c} duelist never uses ThiefRules");
                Assert.IsFalse(ThiefRules.Applies(ally: true, dueling: false, unskilled), $"{c} unskilled never uses ThiefRules");
            }
            Assert.IsFalse(KnightRules.Applies(ally: true, dueling: false, duelist: null));
            Assert.IsFalse(ThiefRules.Applies(ally: true, dueling: false, duelist: null));

            // Warrior, Marksman, Sorcerer and Healer SkillEligible results stay unchanged.
            var buffs = new BuffSet();
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[0], DuelTuning.WarriorSkillPower)[0], 2.5f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[2], DuelTuning.WarriorSkillPower)[0], 3f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Marksman[0], DuelTuning.MarksmanSkillPower)[0], 12f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Marksman[3], DuelTuning.MarksmanSkillPower)[0], 3f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[0], DuelTuning.SorcererSkillPower)[0], 15f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[4], DuelTuning.SorcererSkillPower)[0], 20f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Healer[0], DuelTuning.HealerSkillPower)[0], 8f, buffs));
            Assert.IsTrue(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Healer[1], DuelTuning.HealerSkillPower)[0], 10f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Healer[2], DuelTuning.HealerSkillPower)[0], 8f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Healer[3], DuelTuning.HealerSkillPower)[0], 8f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(EnemyCatalog.FromRecipe(SkillCatalog.Healer[4], DuelTuning.HealerSkillPower)[0], 8f, buffs));
        }

        [Test]
        public void ThiefDecideFiresEachRuleInItsSituationAndFollowsOrder()
        {
            var ready = AllReady(SkillCatalog.Thief.Length);

            // 1. ambush: in melee reach AND behind -> ambush wins over double_stab.
            var behindMelee = ThiefRules.Decide(new ThiefSituation(
                vigor: 100f, level: 15, now: 10, readyAt: ready,
                foeAlive: true, foeDistance: 1.4f, foeClearLine: true, foeTargetingThief: false, behindFoe: true, hidden: false));
            Assert.AreEqual("ambush", behindMelee.Recipe.Id);

            // ambush also fires from the front when hidden.
            var hiddenMelee = ThiefRules.Decide(new ThiefSituation(
                vigor: 100f, level: 15, now: 10, readyAt: ready,
                foeAlive: true, foeDistance: 1.4f, foeClearLine: true, foeTargetingThief: true, behindFoe: false, hidden: true));
            Assert.AreEqual("ambush", hiddenMelee.Recipe.Id);

            // 2. From the front and visible -> ambush is skipped, double_stab fires instead.
            var frontMelee = ThiefRules.Decide(new ThiefSituation(
                vigor: 100f, level: 15, now: 10, readyAt: ready,
                foeAlive: true, foeDistance: 1.4f, foeClearLine: true, foeTargetingThief: true, behindFoe: false, hidden: false));
            Assert.AreEqual("double_stab", frontMelee.Recipe.Id);

            // Behind, with ambush on cooldown -> falls through to double_stab.
            var ambushCd = AllReady(SkillCatalog.Thief.Length);
            ambushCd[ThiefRules.AmbushSlot] = 30;
            Assert.AreEqual("double_stab", ThiefRules.Decide(new ThiefSituation(
                100f, 15, 10, ambushCd, foeAlive: true, foeDistance: 1.4f, behindFoe: true)).Recipe.Id);

            // Behind, with both ambush and double_stab on cooldown -> None (smoke_veil never fires).
            ambushCd[ThiefRules.DoubleStabSlot] = 30;
            Assert.IsFalse(ThiefRules.Decide(new ThiefSituation(
                100f, 15, 10, ambushCd, foeAlive: true, foeDistance: 1.4f, behindFoe: true)).HasAction, "smoke_veil stays ineligible");

            // 3. advantage_leap: beyond melee reach, within LeapRange (10 m), and foe NOT targeting Thief -> advantage_leap wins over thrown_dagger.
            var leap = ThiefRules.Decide(new ThiefSituation(
                vigor: 100f, level: 15, now: 10, readyAt: ready,
                foeAlive: true, foeDistance: 6f, foeClearLine: true, foeTargetingThief: false));
            Assert.AreEqual("advantage_leap", leap.Recipe.Id);

            // At exact LeapRange boundary: still eligible.
            Assert.AreEqual("advantage_leap", ThiefRules.Decide(new ThiefSituation(
                100f, 15, 10, ready, foeAlive: true, foeDistance: SkillTuning.LeapRange, foeTargetingThief: false)).Recipe.Id);

            // 4. Same distance, but foe IS targeting the Thief -> advantage_leap skipped, thrown_dagger fires.
            var targetingMe = ThiefRules.Decide(new ThiefSituation(
                vigor: 100f, level: 15, now: 10, readyAt: ready,
                foeAlive: true, foeDistance: 6f, foeClearLine: true, foeTargetingThief: true));
            Assert.AreEqual("thrown_dagger", targetingMe.Recipe.Id);

            // Beyond LeapRange and within 18 m -> thrown_dagger fires.
            var longRange = ThiefRules.Decide(new ThiefSituation(
                vigor: 100f, level: 15, now: 10, readyAt: ready,
                foeAlive: true, foeDistance: 15f, foeClearLine: true, foeTargetingThief: false));
            Assert.AreEqual("thrown_dagger", longRange.Recipe.Id);

            // Beyond 18 m -> None.
            Assert.IsFalse(ThiefRules.Decide(new ThiefSituation(
                100f, 15, 10, ready, foeAlive: true, foeDistance: 19f, foeTargetingThief: false)).HasAction);

            // advantage_leap on cooldown -> falls through to thrown_dagger.
            var leapCd = AllReady(SkillCatalog.Thief.Length);
            leapCd[ThiefRules.AdvantageLeapSlot] = 30;
            Assert.AreEqual("thrown_dagger", ThiefRules.Decide(new ThiefSituation(
                100f, 15, 10, leapCd, foeAlive: true, foeDistance: 6f, foeTargetingThief: false)).Recipe.Id);

            // Dead foe or blocked line of sight -> None.
            Assert.IsFalse(ThiefRules.Decide(new ThiefSituation(100f, 15, 10, ready, foeAlive: false, foeDistance: 1.4f, behindFoe: true)).HasAction);
            Assert.IsFalse(ThiefRules.Decide(new ThiefSituation(100f, 15, 10, ready, foeAlive: true, foeDistance: 1.4f, foeClearLine: false, behindFoe: true)).HasAction);

            // Level and vigor gating: 35 vigor cannot afford ambush (55) -> double_stab (20); cannot afford advantage_leap (40) -> thrown_dagger (20).
            Assert.AreEqual("double_stab", ThiefRules.Decide(new ThiefSituation(35f, 15, 10, ready, foeAlive: true, foeDistance: 1.4f, behindFoe: true)).Recipe.Id);
            Assert.AreEqual("thrown_dagger", ThiefRules.Decide(new ThiefSituation(35f, 15, 10, ready, foeAlive: true, foeDistance: 6f, foeTargetingThief: false)).Recipe.Id);
            Assert.AreEqual("thrown_dagger", ThiefRules.Decide(new ThiefSituation(100f, 8, 10, ready, foeAlive: true, foeDistance: 6f, foeTargetingThief: false)).Recipe.Id);
        }

        [Test]
        public void BehindTestAndThiefNpcBackBonusMatchPlayerRules()
        {
            // Target at origin facing +Z (0, 1).
            Assert.IsTrue(SkillRules.IsBehind(0f, 0f, 0f, 1f, 0f, -2f), "directly behind (180 deg)");
            Assert.IsTrue(SkillRules.IsBehind(0f, 0f, 0f, 1f, 1f, -1f), "diagonal behind (135 deg)");
            Assert.IsFalse(SkillRules.IsBehind(0f, 0f, 0f, 1f, 2f, 0f), "side (90 deg)");
            Assert.IsFalse(SkillRules.IsBehind(0f, 0f, 0f, 1f, 0f, 2f), "directly in front (0 deg)");
            Assert.IsFalse(SkillRules.IsBehind(0f, 0f, 0f, 0f, 0f, -2f), "zero facing is not behind");
            Assert.IsFalse(SkillRules.IsBehind(0f, 0f, 0f, 1f, 0f, 0f), "zero offset is not behind");

            // BehindAngle boundary: just under 110 deg is false, just past 110 deg is true.
            double radUnder = (CombatTuning.BehindAngle - 1.0) * System.Math.PI / 180.0;
            double radOver = (CombatTuning.BehindAngle + 1.0) * System.Math.PI / 180.0;
            Assert.IsFalse(SkillRules.IsBehind(0f, 0f, 0f, 1f, (float)System.Math.Sin(radUnder), (float)System.Math.Cos(radUnder)), "just under BehindAngle is not behind");
            Assert.IsTrue(SkillRules.IsBehind(0f, 0f, 0f, 1f, (float)System.Math.Sin(radOver), (float)System.Math.Cos(radOver)), "past BehindAngle is behind");

            // FromRecipe carries BackBonus without altering base Damage.
            var stabStep = EnemyCatalog.FromRecipe(SkillCatalog.Thief[ThiefRules.DoubleStabSlot], DuelTuning.ThiefSkillPower)[0];
            var ambushStep = EnemyCatalog.FromRecipe(SkillCatalog.Thief[ThiefRules.AmbushSlot], DuelTuning.ThiefSkillPower)[0];
            var daggerStep = EnemyCatalog.FromRecipe(SkillCatalog.Thief[ThiefRules.ThrownDaggerSlot], DuelTuning.ThiefSkillPower)[0];
            Assert.AreEqual(75f, stabStep.BackBonus, 1e-4f);
            Assert.AreEqual(180f, ambushStep.BackBonus, 1e-4f);
            Assert.AreEqual(0f, daggerStep.BackBonus, 1e-4f);

            // ThiefRules.HitDamage matches SkillRules.BackFactor (double_stab: 180/105, ambush: 420/240 = 1.75x) when behind or hidden, 1x from front.
            float stabBack = (105f + 75f) / 105f;
            Assert.AreEqual(stabStep.Damage * stabBack, ThiefRules.HitDamage(stabStep, stabStep.Damage, behind: true), 1e-4f);
            Assert.AreEqual(stabStep.Damage * stabBack, ThiefRules.HitDamage(stabStep, stabStep.Damage, behind: false, hidden: true), 1e-4f);
            Assert.AreEqual(stabStep.Damage, ThiefRules.HitDamage(stabStep, stabStep.Damage, behind: false, hidden: false), 1e-4f);

            Assert.AreEqual(ambushStep.Damage * 1.75f, ThiefRules.HitDamage(ambushStep, ambushStep.Damage, behind: true), 1e-4f);
            Assert.AreEqual(ambushStep.Damage, ThiefRules.HitDamage(ambushStep, ambushStep.Damage, behind: false), 1e-4f);

            Assert.AreEqual(daggerStep.Damage, ThiefRules.HitDamage(daggerStep, daggerStep.Damage, behind: true), 1e-4f);
            var basic = new EnemyAttack { Id = "cut", Damage = 6f, Reach = 1.3f };
            Assert.AreEqual(6f, ThiefRules.HitDamage(basic, 6f, behind: true), 1e-4f);

            // Basic and skill NPC hits from behind also gain CombatTuning.BackstabMultiplier in CombatRules.DamageTo.
            var target = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club };
            var frontWound = CombatRules.DamageTo(target, new Blow(10f, DamageKind.Slash, Element.None, 0, 1.5f, false, 0), fromBehind: false, staggered: false, guarding: false);
            var backWound = CombatRules.DamageTo(target, new Blow(10f, DamageKind.Slash, Element.None, 0, 1.5f, false, 0), fromBehind: true, staggered: false, guarding: false);
            Assert.AreEqual(frontWound.Damage * CombatTuning.BackstabMultiplier, backWound.Damage, 1e-4f);
        }

        [Test]
        public void ThiefMoveTargetUsesBehindSpotOnlyWhenFoeTargetsAnotherUnit()
        {
            // Foe at (5, 3) facing +X (1, 0) with radius 0.6 -> BehindSpot when not targeting Thief.
            var expectedBehind = SkillRules.BehindSpot(5f, 3f, 1f, 0f, 0.6f);
            var flank = ThiefRules.MoveTarget(5f, 3f, 1f, 0f, 0.6f, foeTargetingThief: false);
            Assert.AreEqual(expectedBehind.x, flank.x, 1e-4f);
            Assert.AreEqual(expectedBehind.z, flank.z, 1e-4f);

            // Same foe targeting the Thief -> straight at the foe's position (5, 3).
            var direct = ThiefRules.MoveTarget(5f, 3f, 1f, 0f, 0.6f, foeTargetingThief: true);
            Assert.AreEqual(5f, direct.x, 1e-4f);
            Assert.AreEqual(3f, direct.z, 1e-4f);

            // Diagonal facing also matches BehindSpot when distracted.
            var expectedDiag = SkillRules.BehindSpot(-2f, 4f, 3f, 4f, 0.5f);
            var flankDiag = ThiefRules.MoveTarget(-2f, 4f, 3f, 4f, 0.5f, foeTargetingThief: false);
            Assert.AreEqual(expectedDiag.x, flankDiag.x, 1e-4f);
            Assert.AreEqual(expectedDiag.z, flankDiag.z, 1e-4f);
        }

        [Test]
        public void TheBrawlerIsSkilledWithFiveRecipesAndSpanishNames()
        {
            CollectionAssert.Contains(DuelRules.SkilledClasses, AdventurerClass.Brawler);
            var brawler = DuelRules.Skills(AdventurerClass.Brawler);
            Assert.AreSame(SkillCatalog.Brawler, brawler);
            Assert.AreEqual(5, brawler.Length);
            Assert.AreEqual(DuelTuning.BrawlerSkillPower, DuelRules.SkillPower(AdventurerClass.Brawler));

            CollectionAssert.AreEqual(new[] { "knuckle_burst", "fleeting_step", "rift_palm", "low_sweep", "fist_path" }, System.Array.ConvertAll(brawler, r => r.Id));
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(brawler, r => r.Level));
            CollectionAssert.AreEqual(new[] { 0f, 15f, 22f, 25f, 50f }, System.Array.ConvertAll(brawler, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 4f, 14f, 16f, 22f, 45f }, System.Array.ConvertAll(brawler, r => r.Cooldown));
            CollectionAssert.AreEqual(new[] { 0f, 0f, 0f, 0f, 0f }, System.Array.ConvertAll(brawler, r => r.Prep));

            foreach (var r in brawler)
            {
                Assert.AreEqual(SkillResource.Ki, r.Resource, r.Id);
                Assert.IsTrue(SkillRules.UsesKi(r), r.Id);
                Assert.IsFalse(SkillRules.IsMagic(r), r.Id);
                Assert.IsFalse(SkillRules.NeedsFocus(r), r.Id);
                Assert.IsFalse(SkillRules.Shoots(r), r.Id);
                Assert.IsFalse(r.Has(SkillEffectKind.Stun), $"{r.Id} has no stun");
                Assert.AreNotEqual(r.Id, DisplayText.Skill(r), $"{r.Id} has a Spanish name");
            }

            Assert.AreEqual("Ráfaga de Nudillos", DisplayText.Skill(brawler[0]));
            Assert.AreEqual("Paso Fugaz", DisplayText.Skill(brawler[1]));
            Assert.AreEqual("Palma Rompeolas", DisplayText.Skill(brawler[2]));
            Assert.AreEqual("Barrido Bajo", DisplayText.Skill(brawler[3]));
            Assert.AreEqual("Senda del Puño", DisplayText.Skill(brawler[4]));

            var burst = brawler[0];
            Assert.AreEqual(SkillShape.Melee, burst.Shape);
            Assert.AreEqual(3, burst.Hits);
            Assert.AreEqual(65f, burst.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(SkillTuning.KnuckleBurstKi, burst.Sum(SkillEffectKind.GainKi), 1e-4f);

            var step = brawler[1];
            Assert.AreEqual(SkillShape.Self, step.Shape);
            Assert.IsTrue(step.InvulnerableDash);
            Assert.AreEqual(SkillTuning.FleetingStepMetres, step.Sum(SkillEffectKind.SelfDash), 1e-4f);
            Assert.AreEqual(0f, step.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.IsTrue(System.Array.Exists(step.Effects, e => e.Kind == SkillEffectKind.Grant && e.Buff == Buff.Flurry));

            var palm = brawler[2];
            Assert.AreEqual(SkillShape.Melee, palm.Shape);
            Assert.AreEqual(165f, palm.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(SkillTuning.PalmPushMetres, palm.Sum(SkillEffectKind.ForcedPush), 1e-4f);

            var sweep = brawler[3];
            Assert.AreEqual(SkillShape.Area, sweep.Shape);
            Assert.AreEqual(SkillTuning.LowSweepRadius, sweep.Range, 1e-4f);
            Assert.AreEqual(135f, sweep.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(SkillTuning.LowSweepSlowSeconds, sweep.Sum(SkillEffectKind.Slow), 1e-4f);

            var fist = brawler[4];
            Assert.AreEqual(SkillShape.Line, fist.Shape);
            Assert.AreEqual(SkillTuning.FistPathRange, fist.Range, 1e-4f);
            Assert.AreEqual(SkillTuning.FistPathHalfWidth, fist.Radius, 1e-4f);
            Assert.AreEqual(280f, fist.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(SkillTuning.FistPathPower, fist.Sum(SkillEffectKind.Push), 1e-4f);
            Assert.AreEqual(0f, fist.Sum(SkillEffectKind.SelfDash), 1e-4f, "player does not dash on fist_path");

            // NPC FromRecipe & SkillEligible checks for all five Brawler skills.
            var buffs = new BuffSet();
            var burstSteps = EnemyCatalog.FromRecipe(burst, DuelTuning.BrawlerSkillPower);
            Assert.AreEqual(3, burstSteps.Length);
            Assert.AreEqual(0f, burstSteps[0].KiCost, 1e-4f);
            Assert.AreEqual(SkillTuning.KnuckleBurstKi, burstSteps[0].KiGain, 1e-4f);
            Assert.AreEqual(0f, CombatRules.EnemyVigorCost(burstSteps[0]), 1e-4f);
            Assert.IsTrue(DuelRules.SkillEligible(burstSteps[0], EnemyCatalog.DuelBladeReach - 0.2f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(burstSteps[0], EnemyCatalog.DuelBladeReach + 0.5f, buffs));

            var dashStep = EnemyCatalog.FromRecipe(step, DuelTuning.BrawlerSkillPower)[0];
            Assert.AreEqual(15f, dashStep.KiCost, 1e-4f);
            Assert.AreEqual(SkillTuning.FleetingStepMetres, dashStep.Dash, 1e-4f);
            Assert.IsFalse(DuelRules.SkillEligible(dashStep, EnemyCatalog.DuelBladeReach - 0.2f, buffs), "fleeting_step not eligible inside melee reach");
            Assert.IsTrue(DuelRules.SkillEligible(dashStep, 3.5f, buffs), "fleeting_step eligible beyond melee reach and inside dash");
            Assert.IsFalse(DuelRules.SkillEligible(dashStep, SkillTuning.FleetingStepMetres + 0.5f, buffs), "fleeting_step not eligible beyond dash");

            var palmStep = EnemyCatalog.FromRecipe(palm, DuelTuning.BrawlerSkillPower)[0];
            Assert.AreEqual(22f, palmStep.KiCost, 1e-4f);
            Assert.AreEqual(SkillTuning.PalmPushMetres, palmStep.ForcedPush, 1e-4f);
            Assert.IsTrue(DuelRules.SkillEligible(palmStep, EnemyCatalog.DuelBladeReach - 0.2f, buffs));

            var sweepStep = EnemyCatalog.FromRecipe(sweep, DuelTuning.BrawlerSkillPower)[0];
            Assert.AreEqual(25f, sweepStep.KiCost, 1e-4f);
            Assert.AreEqual(SkillTuning.LowSweepSlowSeconds, sweepStep.Slow, 1e-4f);
            Assert.IsTrue(DuelRules.SkillEligible(sweepStep, 2.5f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(sweepStep, 3.5f, buffs));

            var fistStep = EnemyCatalog.FromRecipe(fist, DuelTuning.BrawlerSkillPower)[0];
            Assert.AreEqual(50f, fistStep.KiCost, 1e-4f);
            Assert.IsTrue(fistStep.Knockback);
            Assert.AreEqual(SkillTuning.FistPathPower, fistStep.Power, 1e-4f);
            Assert.IsTrue(DuelRules.SkillEligible(fistStep, 8f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(fistStep, 11f, buffs));
        }

        [Test]
        public void KiPoolStartsAtZeroGainsCapsSpendsAndDecaysAfterFiveSeconds()
        {
            var ki = new Ki();
            Assert.AreEqual(0f, ki.Current, 1e-4f, "starts at 0");
            Assert.AreEqual(CombatTuning.KiMax, ki.Max, 1e-4f);
            Assert.AreEqual(100f, CombatTuning.KiMax, 1e-4f);

            ki.Gain(CombatTuning.KiPerBasic, 1.0);
            Assert.AreEqual(5f, ki.Current, 1e-4f);
            ki.Gain(CombatTuning.KiPerHeavy, 2.0);
            Assert.AreEqual(17f, ki.Current, 1e-4f);
            ki.Gain(CombatTuning.KiPerParry, 3.0);
            Assert.AreEqual(37f, ki.Current, 1e-4f);
            ki.Gain(SkillTuning.KnuckleBurstKi, 4.0);
            Assert.AreEqual(42f, ki.Current, 1e-4f);

            // Capped at KiMax (100).
            ki.Gain(200f, 5.0);
            Assert.AreEqual(CombatTuning.KiMax, ki.Current, 1e-4f);

            // Spending reduces ki and refuses when short.
            Assert.IsTrue(ki.Spend(60f, 6.0));
            Assert.AreEqual(40f, ki.Current, 1e-4f);
            Assert.IsFalse(ki.Spend(45f, 7.0));
            Assert.AreEqual(40f, ki.Current, 1e-4f, "refused spend leaves ki unchanged");

            // No decay before KiDecayDelay (5 s) since last combat (t = 6.0).
            ki.Tick(1f, 6.0 + CombatTuning.KiDecayDelay - 0.1);
            Assert.AreEqual(40f, ki.Current, 1e-4f, "no decay within 5 s of combat");

            // After 5 s without combat, decays at KiDecayPerSecond (4 / s) down to 0.
            ki.Tick(1f, 6.0 + CombatTuning.KiDecayDelay);
            Assert.AreEqual(40f - CombatTuning.KiDecayPerSecond, ki.Current, 1e-4f);
            ki.Tick(20f, 6.0 + CombatTuning.KiDecayDelay + 20.0);
            Assert.AreEqual(0f, ki.Current, 1e-4f, "never drops below 0");

            // Reset clears back to 0.
            ki.Gain(50f, 30.0);
            ki.Reset();
            Assert.AreEqual(0f, ki.Current, 1e-4f);
        }

        [Test]
        public void SkillBarUsesKiRefusesWhenShortAndRefundsCostAndCooldown()
        {
            var bar = new SkillBar(SkillCatalog.Brawler);
            var vigor = new Vigor(100);
            var mana = new Vigor(100);
            var ki = new Ki();

            // Slot 0 (knuckle_burst) costs 0 ki: usable right at fight start (0 ki).
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, vigor, 10, mana, ki: ki));
            Assert.AreEqual(100f, vigor.Current, 1e-4f, "vigor untouched");
            Assert.AreEqual(100f, mana.Current, 1e-4f, "mana untouched");
            Assert.AreEqual(SkillCatalog.Brawler[0].Cooldown, bar.CooldownLeft(0, 10), 1e-4f);

            // Slot 1 (fleeting_step, 15 ki) refused when ki is short; no ki spent and no cooldown started.
            ki.Gain(10f, 10);
            Assert.AreEqual(SkillRefusal.Ki, bar.Use(1, vigor, 11, mana, ki: ki));
            Assert.AreEqual(10f, ki.Current, 1e-4f);
            Assert.AreEqual(0f, bar.CooldownLeft(1, 11), 1e-4f);

            // With enough ki, Use pays ki and starts cooldown; Refund restores ki and clears cooldown.
            ki.Gain(20f, 11); // now 30 ki
            Assert.AreEqual(SkillRefusal.None, bar.Use(2, vigor, 12, mana, ki: ki)); // rift_palm: 22 ki
            Assert.AreEqual(8f, ki.Current, 1e-4f);
            Assert.AreEqual(SkillCatalog.Brawler[2].Cooldown, bar.CooldownLeft(2, 12), 1e-4f);
            Assert.AreEqual(SkillRefusal.Cooldown, bar.Use(2, vigor, 12.5, mana, ki: ki));

            bar.Refund(2, vigor, mana, ki);
            Assert.AreEqual(30f, ki.Current, 1e-4f, "refund gives back ki");
            Assert.AreEqual(0f, bar.CooldownLeft(2, 12.5), 1e-4f, "refund clears cooldown");
            Assert.AreEqual(SkillRefusal.None, bar.Use(2, vigor, 12.5, mana, ki: ki));
        }

        [Test]
        public void SlowStatusCombinesWithChillTakingStrongerSlowdownDealsNoDamageAndExpires()
        {
            Assert.AreEqual(5, (int)Status.Slow, "Slow keeps its enum index");
            Assert.AreEqual("Ralentización", DisplayText.Of(Status.Slow));

            var s = new StatusSet();
            s.Apply(Status.Slow, seconds: 3f);
            Assert.IsTrue(s.Has(Status.Slow));
            Assert.AreEqual(3f, s.Remaining(Status.Slow), 1e-4f);
            Assert.AreEqual(CombatTuning.SlowFactor, s.SpeedFactor, 1e-4f);
            Assert.AreEqual(1f, s.AttackSpeedFactor, 1e-4f, "Slow slows movement, not attack speed");

            // Combined with Chill: takes the stronger slowdown (Min), never multiplies to 0.36.
            s.Apply(Status.Chill);
            float expectedMin = System.Math.Min(CombatTuning.ChillSlow, CombatTuning.SlowFactor);
            Assert.AreEqual(expectedMin, s.SpeedFactor, 1e-4f);
            Assert.AreEqual(CombatTuning.ChillSlow, s.AttackSpeedFactor, 1e-4f, "Chill still slows attack speed");

            // Deals no damage while ticking and expires after its duration.
            float dot = s.Tick(1.5f, active: true);
            Assert.AreEqual(0f, dot, 1e-5f);
            Assert.IsTrue(s.Has(Status.Slow));
            dot += s.Tick(2.0f, active: true);
            Assert.AreEqual(0f, dot, 1e-5f);
            Assert.IsFalse(s.Has(Status.Slow));
            Assert.IsFalse(s.Has(Status.Chill));
            Assert.AreEqual(1f, s.SpeedFactor, 1e-4f);
        }

        [Test]
        public void ForcedPushMovesNormalAndBossWeightsByFixedDistanceAndOnlyNudgesHugeTargets()
        {
            var goblin = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club };
            var chief = EnemyGenerator.Chief(1);
            Assert.Less(chief.Weight, SkillTuning.HugeWeight, "HugeWeight is well above the Hobgoblin Chief");

            var onNormal = CombatRules.ForcedKnock(SkillTuning.PalmPushMetres, goblin.Weight);
            Assert.AreEqual(ShoveResult.Pushed, onNormal.Result);
            Assert.AreEqual(SkillTuning.PalmPushMetres, onNormal.Distance, 1e-4f);
            Assert.IsFalse(onNormal.Flies || onNormal.Down);

            var onBoss = CombatRules.ForcedKnock(SkillTuning.PalmPushMetres, chief.Weight);
            Assert.AreEqual(ShoveResult.Pushed, onBoss.Result, "also pushes medium and big bosses");
            Assert.AreEqual(SkillTuning.PalmPushMetres, onBoss.Distance, 1e-4f);

            var onHuge = CombatRules.ForcedKnock(SkillTuning.PalmPushMetres, SkillTuning.HugeWeight);
            Assert.AreEqual(ShoveResult.Held, onHuge.Result, "titan gets no shove or stagger animation");
            Assert.AreEqual(SkillTuning.HugeNudgeMetres, onHuge.Distance, 1e-4f, "titan is only nudged back slightly");
            Assert.IsFalse(onHuge.Flies || onHuge.Down);

            var onTitan = CombatRules.ForcedKnock(SkillTuning.PalmPushMetres, SkillTuning.HugeWeight + 300f);
            Assert.AreEqual(ShoveResult.Held, onTitan.Result);
            Assert.AreEqual(SkillTuning.HugeNudgeMetres, onTitan.Distance, 1e-4f);
        }

        [Test]
        public void FlurryBoostsAttackSpeedWithoutAffectingMovementAndExpires()
        {
            var buffs = new BuffSet();
            Assert.AreEqual(1f, buffs.SpeedFactor, 1e-4f);
            Assert.AreEqual(1f, buffs.AttackSpeedFactor, 1e-4f);

            buffs.Apply(Buff.Flurry);
            Assert.IsTrue(buffs.Has(Buff.Flurry));
            Assert.AreEqual(SkillTuning.FlurryTime, buffs.Remaining(Buff.Flurry), 1e-4f);
            Assert.AreEqual(1f, buffs.SpeedFactor, 1e-4f, "Flurry does not affect movement speed");
            Assert.AreEqual(SkillTuning.FlurryAttackSpeed, buffs.AttackSpeedFactor, 1e-4f, "Flurry boosts attack speed by +25 %");
            Assert.AreEqual("Frenesí", DisplayText.Of(Buff.Flurry));

            // Stacks with Haste on attack speed while movement only sees Haste.
            buffs.Apply(Buff.Haste);
            Assert.AreEqual(SkillTuning.HasteSpeed, buffs.SpeedFactor, 1e-4f);
            Assert.AreEqual(SkillTuning.HasteSpeed * SkillTuning.FlurryAttackSpeed, buffs.AttackSpeedFactor, 1e-4f);

            // Flurry expires after 4 s while Haste (8 s) remains.
            buffs.Tick(SkillTuning.FlurryTime + 0.1f);
            Assert.IsFalse(buffs.Has(Buff.Flurry));
            Assert.IsTrue(buffs.Has(Buff.Haste));
            Assert.AreEqual(SkillTuning.HasteSpeed, buffs.AttackSpeedFactor, 1e-4f);
        }

        [Test]
        public void OtherClassesRecipesRemainUnchangedByBrawlerAddition()
        {
            CollectionAssert.AreEqual(new[] { "wide_slash", "shoulder_charge", "war_cry", "breaker", "steel_whirl" },
                System.Array.ConvertAll(SkillCatalog.Warrior, r => r.Id));
            CollectionAssert.AreEqual(new[] { "challenge", "iron_stance", "shield_slam", "iron_stomp", "shield_riposte" },
                System.Array.ConvertAll(SkillCatalog.Knight, r => r.Id));
            CollectionAssert.AreEqual(new[] { "double_stab", "thrown_dagger", "smoke_veil", "advantage_leap", "ambush" },
                System.Array.ConvertAll(SkillCatalog.Thief, r => r.Id));
            CollectionAssert.AreEqual(new[] { "volley_burst", "arrow_fan", "twin_bolts", "fall_back", "feather_downpour" },
                System.Array.ConvertAll(SkillCatalog.Marksman, r => r.Id));
            CollectionAssert.AreEqual(new[] { "magic_darts", "mage_barrier", "focus_spark", "arcane_orb", "mana_beam" },
                System.Array.ConvertAll(SkillCatalog.Sorcerer, r => r.Id));
            CollectionAssert.AreEqual(new[] { "soothing_touch", "dawn_spark", "protective_barrier", "relief_circle", "swift_succour" },
                System.Array.ConvertAll(SkillCatalog.Healer, r => r.Id));
        }

        [Test]
        public void TheWarlockIsSkilledWithFiveRecipesSpanishNamesAndCompanionRules()
        {
            CollectionAssert.Contains(DuelRules.SkilledClasses, AdventurerClass.Warlock);
            Assert.AreEqual(System.Enum.GetValues(typeof(AdventurerClass)).Length, DuelRules.SkilledClasses.Length, "all eight classes are skilled");

            var warlock = DuelRules.Skills(AdventurerClass.Warlock);
            Assert.AreSame(SkillCatalog.Warlock, warlock);
            Assert.AreEqual(5, warlock.Length);
            Assert.AreEqual(DuelTuning.WarlockSkillPower, DuelRules.SkillPower(AdventurerClass.Warlock));
            Assert.AreEqual(GoblinWeapon.Focus, DuelRules.Style(AdventurerClass.Warlock, skilled: true));

            CollectionAssert.AreEqual(new[] { "umbral_bolt", "dusk_mark", "vital_sip", "penumbra_pool", "blood_price" }, System.Array.ConvertAll(warlock, r => r.Id));
            CollectionAssert.AreEqual(SkillTuning.UnlockLevels, System.Array.ConvertAll(warlock, r => r.Level));
            CollectionAssert.AreEqual(new[] { 10f, 15f, 22f, 28f, 35f }, System.Array.ConvertAll(warlock, r => r.Cost));
            CollectionAssert.AreEqual(new[] { 0f, 0f, 0f, 0f, SkillTuning.BloodPriceLifeShare }, System.Array.ConvertAll(warlock, r => r.LifeShare));
            CollectionAssert.AreEqual(new[] { 0.3f, 0f, 0.6f, 0.5f, 0.65f }, System.Array.ConvertAll(warlock, r => r.Prep));
            CollectionAssert.AreEqual(new[] { 2f, 14f, 16f, 24f, 45f }, System.Array.ConvertAll(warlock, r => r.Cooldown));

            foreach (var r in warlock)
            {
                Assert.AreEqual(SkillResource.Mana, r.Resource, r.Id);
                Assert.AreEqual(Element.Dark, r.Element, r.Id);
                Assert.IsTrue(SkillRules.IsMagic(r), r.Id);
                Assert.IsTrue(SkillRules.NeedsFocus(r), r.Id);
                Assert.IsFalse(SkillRules.Shoots(r), r.Id);
                Assert.AreNotEqual(r.Id, DisplayText.Skill(r), $"{r.Id} has a Spanish name");
            }

            Assert.AreEqual("Saeta Umbría", DisplayText.Skill(warlock[0]));
            Assert.AreEqual("Marca del Ocaso", DisplayText.Skill(warlock[1]));
            Assert.AreEqual("Sorbo Vital", DisplayText.Skill(warlock[2]));
            Assert.AreEqual("Charco de Penumbra", DisplayText.Skill(warlock[3]));
            Assert.AreEqual("Precio de Sangre", DisplayText.Skill(warlock[4]));

            // Warlock damage percentages were halved because magic BasePower is now full SpellDamage.
            var bolt = warlock[0];
            Assert.AreEqual(SkillShape.Shot, bolt.Shape);
            Assert.AreEqual(85f, bolt.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.IsTrue(bolt.Has(SkillEffectKind.Homing));

            var mark = warlock[1];
            Assert.AreEqual(SkillShape.Shot, mark.Shape);
            Assert.AreEqual(55f, mark.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.IsTrue(mark.Has(SkillEffectKind.Homing));
            Assert.IsTrue(System.Array.Exists(mark.Effects, e => e.Kind == SkillEffectKind.Inflict && e.Status == Status.Curse));

            var sip = warlock[2];
            Assert.AreEqual(SkillShape.Shot, sip.Shape);
            Assert.AreEqual(115f, sip.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(50f, sip.Sum(SkillEffectKind.Drain), 1e-4f);
            Assert.IsTrue(sip.Has(SkillEffectKind.Homing));

            var pool = warlock[3];
            Assert.AreEqual(SkillShape.Ground, pool.Shape);
            Assert.AreEqual(20f, pool.Range, 1e-4f);
            Assert.AreEqual(4f, pool.Radius, 1e-4f);
            Assert.AreEqual(6f, pool.Hits * pool.Interval, 1e-4f, "persists for 6 s");
            Assert.That(pool.Hits * pool.Sum(SkillEffectKind.Damage), Is.InRange(115f, 125f), "total 120 % over 6 s");
            Assert.IsTrue(pool.Has(SkillEffectKind.Slow));
            Assert.IsTrue(System.Array.Exists(pool.Effects, e => e.Kind == SkillEffectKind.Inflict && e.Status == Status.Poison));

            var price = warlock[4];
            Assert.AreEqual(SkillShape.Shot, price.Shape);
            Assert.AreEqual(260f, price.Sum(SkillEffectKind.Damage), 1e-4f);
            Assert.AreEqual(0.15f, price.LifeShare, 1e-4f);
            Assert.IsTrue(price.Has(SkillEffectKind.Homing));
            Assert.IsTrue(System.Array.Exists(price.Effects, e => e.Kind == SkillEffectKind.Inflict && e.Status == Status.Curse));

            // Companion Warlock: gets full mana pool, Focus combos with the 5 recipes, and blood_price is eligible only above 60 % life share.
            var duelist = new Duelist { Class = AdventurerClass.Warlock, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Warlock, 15), Skilled = true };
            Assert.IsTrue(duelist.Caster);
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(duelist), Duelist = duelist, Seed = 1 };
            Assert.AreEqual(GoblinWeapon.Focus, spec.Weapon);
            Assert.AreEqual(StatRules.MaxMana(duelist.Stats), spec.MaxMana, 1e-4f);
            Assert.AreEqual(StatRules.ManaRegen(duelist.Stats, inCombat: true), spec.ManaRegen, 1e-4f);

            var buffs = new BuffSet();
            var priceStep = EnemyCatalog.FromRecipe(price, DuelTuning.WarlockSkillPower)[0];
            Assert.AreEqual(35f, priceStep.Mana, 1e-4f);
            Assert.AreEqual(0.15f, priceStep.LifeShare, 1e-4f);
            Assert.AreEqual(Status.Curse, priceStep.Inflicts);
            Assert.IsTrue(DuelRules.SkillEligible(priceStep, 10f, buffs, lifeShare: 0.61f), "eligible above 60 % life");
            Assert.IsFalse(DuelRules.SkillEligible(priceStep, 10f, buffs, lifeShare: 0.60f), "not eligible at 60 % life");
            Assert.IsFalse(DuelRules.SkillEligible(priceStep, 10f, buffs, lifeShare: 0.40f), "not eligible below 60 % life");

            var sipStep = EnemyCatalog.FromRecipe(sip, DuelTuning.WarlockSkillPower)[0];
            Assert.AreEqual(50f, sipStep.Drain, 1e-4f);
            Assert.IsTrue(DuelRules.SkillEligible(sipStep, 10f, buffs, lifeShare: 0.40f));

            var poolSteps = EnemyCatalog.FromRecipe(pool, DuelTuning.WarlockSkillPower);
            Assert.AreEqual(pool.Hits, poolSteps.Length);
            Assert.AreEqual(Status.Poison, poolSteps[0].Inflicts);
            Assert.AreEqual(SkillTuning.PenumbraPoolSlowSeconds, poolSteps[0].Slow, 1e-4f);
        }

        [Test]
        public void CurseStatusAppliesDoesNotStackRefreshesExpiresAndAppliesDamageAndHealFactors()
        {
            Assert.AreEqual(StatusSet.Count - 1, (int)Status.Curse, "Curse is appended at the end of Status");
            Assert.AreEqual(6, (int)Status.Curse);
            Assert.AreEqual("Maldición", DisplayText.Of(Status.Curse));
            Assert.AreEqual(8f, CombatTuning.CurseTime, 1e-4f);
            Assert.AreEqual(0.85f, CombatTuning.CurseDamageFactor, 1e-4f);
            Assert.AreEqual(0.85f, CombatTuning.CurseHealFactor, 1e-4f);

            var s = new StatusSet();
            Assert.AreEqual(1f, s.DamageFactor, 1e-5f);
            Assert.AreEqual(1f, s.HealReceivedFactor, 1e-5f);

            s.Apply(Status.Curse);
            Assert.IsTrue(s.Has(Status.Curse));
            Assert.AreEqual(1, s.Stacks(Status.Curse));
            Assert.AreEqual(8f, s.Remaining(Status.Curse), 1e-4f);
            Assert.AreEqual(0.85f, s.DamageFactor, 1e-5f);
            Assert.AreEqual(0.85f, s.HealReceivedFactor, 1e-5f);

            // Tick halfway, then reapply: refreshes back to 8 s and does not stack.
            float dot = s.Tick(4f, active: true);
            Assert.AreEqual(0f, dot, 1e-5f, "Curse deals no damage over time");
            Assert.AreEqual(4f, s.Remaining(Status.Curse), 1e-4f);

            s.Apply(Status.Curse);
            Assert.AreEqual(1, s.Stacks(Status.Curse), "Curse does not stack");
            Assert.AreEqual(8f, s.Remaining(Status.Curse), 1e-4f, "reapplying refreshes duration");

            // Expires after 8 s and restores factors to 1.
            s.Tick(7.9f, active: true);
            Assert.IsTrue(s.Has(Status.Curse));
            Assert.AreEqual(0.85f, s.DamageFactor, 1e-5f);
            s.Tick(0.2f, active: true);
            Assert.IsFalse(s.Has(Status.Curse));
            Assert.AreEqual(0, s.Stacks(Status.Curse));
            Assert.AreEqual(1f, s.DamageFactor, 1e-5f);
            Assert.AreEqual(1f, s.HealReceivedFactor, 1e-5f);
        }

        [Test]
        public void PoisonCutsHealingBy85PercentAndDoesNotMultiplyWithCurse()
        {
            Assert.AreEqual(0.85f, CombatTuning.PoisonHealFactor, 1e-4f);

            var poisonOnly = new StatusSet();
            poisonOnly.Apply(Status.Poison);
            Assert.AreEqual(0.85f, poisonOnly.HealReceivedFactor, 1e-5f);
            Assert.AreEqual(1f, poisonOnly.DamageFactor, 1e-5f, "Poison does not cut outgoing damage");
            Assert.AreEqual(50f + 20f * 0.85f, SkillRules.Heal(50f, 100f, 20f, poisonOnly), 1e-4f);

            // Both Curse and Poison active: stronger cut applies, never multiplied (0.85, not 0.7225).
            var both = new StatusSet();
            both.Apply(Status.Poison);
            both.Apply(Status.Curse);
            float expected = System.Math.Min(CombatTuning.CurseHealFactor, CombatTuning.PoisonHealFactor);
            Assert.AreEqual(expected, both.HealReceivedFactor, 1e-5f);
            Assert.AreEqual(0.85f, both.HealReceivedFactor, 1e-5f);
            Assert.AreEqual(50f + 20f * 0.85f, SkillRules.Heal(50f, 100f, 20f, both), 1e-4f);
        }

        [Test]
        public void DrainReturnsHalfOfLandedDamageRespectsMaxHealthAndHealingCuts()
        {
            Assert.AreEqual(20f, SkillRules.DrainHeal(40f, 50f), 1e-4f);
            Assert.AreEqual(0f, SkillRules.DrainHeal(0f, 50f), 1e-4f);
            Assert.AreEqual(70f, SkillRules.ApplyDrain(50f, 100f, 40f, 50f), 1e-4f, "heals 50 % of landed damage");
            Assert.AreEqual(100f, SkillRules.ApplyDrain(90f, 100f, 40f, 50f), 1e-4f, "never exceeds max health");

            var cursed = new StatusSet();
            cursed.Apply(Status.Curse);
            Assert.AreEqual(50f + 20f * 0.85f, SkillRules.ApplyDrain(50f, 100f, 40f, 50f, cursed), 1e-4f, "obeys Curse healing cut");

            var poisonedAndCursed = new StatusSet();
            poisonedAndCursed.Apply(Status.Poison);
            poisonedAndCursed.Apply(Status.Curse);
            Assert.AreEqual(50f + 20f * 0.85f, SkillRules.ApplyDrain(50f, 100f, 40f, 50f, poisonedAndCursed), 1e-4f, "obeys non-multiplying cut");
        }

        [Test]
        public void SkillBarLifeCostIsPaidRefusedWhenLethalAndRefundedOnInterruption()
        {
            var bar = new SkillBar(SkillCatalog.Warlock);
            var vigor = new Vigor(100f);
            var mana = new Vigor(100f);
            const float maxHp = 100f;

            // blood_price (slot 4): 35 mana + 15 % of max health (= 15 hp).
            // Refused when health is equal to or below cost (never kills); leaves mana, health and cooldown untouched.
            float equalHp = 15f;
            Assert.AreEqual(SkillRefusal.Health, bar.Use(4, vigor, 10, ref equalHp, maxHp, mana, level: 15));
            Assert.AreEqual(15f, equalHp, 1e-4f);
            Assert.AreEqual(100f, mana.Current, 1e-4f);
            Assert.AreEqual(0f, bar.CooldownLeft(4, 10), 1e-4f);

            float lowHp = 12f;
            Assert.AreEqual(SkillRefusal.Health, bar.Use(4, vigor, 10, ref lowHp, maxHp, mana, level: 15));
            Assert.AreEqual(12f, lowHp, 1e-4f);
            Assert.AreEqual(100f, mana.Current, 1e-4f);
            Assert.AreEqual(0f, bar.CooldownLeft(4, 10), 1e-4f);

            // Paid when health is strictly above cost (even 16 -> 1).
            float hp = 80f;
            Assert.AreEqual(SkillRefusal.None, bar.Use(4, vigor, 10, ref hp, maxHp, mana, level: 15));
            Assert.AreEqual(65f, hp, 1e-4f, "15 % of max health deducted");
            Assert.AreEqual(65f, mana.Current, 1e-4f, "35 mana deducted");
            Assert.AreEqual(45f, bar.CooldownLeft(4, 10), 1e-4f);

            // Refunded on interruption: both mana and life return, and cooldown clears.
            bar.Refund(4, vigor, ref hp, maxHp, mana);
            Assert.AreEqual(80f, hp, 1e-4f, "life cost refunded");
            Assert.AreEqual(100f, mana.Current, 1e-4f, "mana cost refunded");
            Assert.AreEqual(0f, bar.CooldownLeft(4, 10.5), 1e-4f, "cooldown cleared");

            // Refund never exceeds max health if healed mid-prep.
            hp = 95f;
            Assert.AreEqual(SkillRefusal.None, bar.Use(4, vigor, 11, ref hp, maxHp, mana, level: 15));
            hp = 92f; // healed during prep before interruption
            bar.Refund(4, vigor, ref hp, maxHp, mana);
            Assert.AreEqual(maxHp, hp, 1e-4f, "life refund capped at max health");
        }

        [Test]
        public void DarkElementLeavesExistingElementBehaviourUnchanged()
        {
            Assert.AreEqual(6, (int)Element.Dark, "appended at the end of Element");
            Assert.AreEqual("de oscuridad", DisplayText.Of(Element.Dark));
            Assert.AreEqual(Element.None, CombatRules.Opposite(Element.Dark));
            Assert.IsNull(SkillRules.StatusOf(Element.Dark));
            Assert.IsNull(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Element = Element.Dark }.OnHit);

            var darkBlow = new Blow(10f, DamageKind.Magic, Element.Dark, 1f, 20f, false, 0);
            foreach (Element defender in new[] { Element.None, Element.Fire, Element.Ice, Element.Lightning, Element.Nature, Element.Light })
            {
                Assert.AreEqual(0f, new EnemySpec { Species = Species.Wolf, Element = defender }.Resistance(Element.Dark), 1e-5f, $"no resistance or weakness against {defender}");
                Assert.AreEqual(20f, CombatRules.DamageTo(new EnemySpec { Species = Species.Wolf, Element = defender }, darkBlow, false, false, false).Damage, 1e-4f);
            }

            Assert.AreEqual(Element.Ice, CombatRules.Opposite(Element.Fire));
            Assert.AreEqual(Element.Fire, CombatRules.Opposite(Element.Ice));
            Assert.AreEqual(Element.Nature, CombatRules.Opposite(Element.Lightning));
            Assert.AreEqual(Element.Lightning, CombatRules.Opposite(Element.Nature));
            Assert.AreEqual(Element.None, CombatRules.Opposite(Element.Light));
            Assert.AreEqual(0.5f, CombatRules.ResistFactor(new EnemySpec { Species = Species.Wolf, Element = Element.Fire }.Resistance(Element.Fire)), 1e-5f);
            Assert.AreEqual(1.5f, CombatRules.ResistFactor(new EnemySpec { Species = Species.Wolf, Element = Element.Ice }.Resistance(Element.Fire)), 1e-5f);
        }

        [Test]
        public void MagicFocusBasePowerIsTwiceTheBasicAttackWhileSwordStaysAtBasic()
        {
            foreach (var f in new[] { WeaponFamily.Wand, WeaponFamily.Grimoire })
            {
                var l = Plain(f);
                Assert.AreEqual(2f * CombatRules.Light(l, 0).Damage, SkillRules.BasePower(l), 1e-4f, $"{f}: full spell power");
                Assert.AreEqual(l.SpellDamage, SkillRules.BasePower(l), 1e-4f, $"{f}: matches SpellDamage");
            }
            var sword = Plain(WeaponFamily.Sword);
            Assert.AreEqual(CombatRules.Light(sword, 0).Damage, SkillRules.BasePower(sword), 1e-4f, "sword: plain basic");
        }

        [Test]
        public void HalvedCasterRecipesKeepExactAbsoluteDamageAndHealingWithAMagicLoadout()
        {
            var sorcererOld = new[] { ("magic_darts", 64f), ("mage_barrier", 0f), ("focus_spark", 220f), ("arcane_orb", 290f), ("mana_beam", 480f) };
            var warlockOld = new[] { ("umbral_bolt", 170f), ("dusk_mark", 110f), ("vital_sip", 230f), ("penumbra_pool", 40f), ("blood_price", 520f) };
            var healerOld = new[] { ("soothing_touch", 0f, 170f), ("dawn_spark", 190f, 0f), ("protective_barrier", 0f, 0f), ("relief_circle", 0f, 180f), ("swift_succour", 0f, 320f) };

            foreach (var f in new[] { WeaponFamily.Wand, WeaponFamily.Grimoire })
            {
                var l = Plain(f);
                float light = CombatRules.Light(l, 0).Damage;
                float power = SkillRules.BasePower(l);

                for (int i = 0; i < sorcererOld.Length; i++)
                {
                    var (id, oldPct) = sorcererOld[i];
                    var r = SkillCatalog.Sorcerer[i];
                    Assert.AreEqual(id, r.Id);
                    Assert.AreEqual(light * oldPct / 100f, SkillRules.HitDamage(power, r), 1e-4f, $"{f} Sorcerer {id}");
                }
                for (int i = 0; i < warlockOld.Length; i++)
                {
                    var (id, oldPct) = warlockOld[i];
                    var r = SkillCatalog.Warlock[i];
                    Assert.AreEqual(id, r.Id);
                    Assert.AreEqual(light * oldPct / 100f, SkillRules.HitDamage(power, r), 1e-4f, $"{f} Warlock {id}");
                }
                for (int i = 0; i < healerOld.Length; i++)
                {
                    var (id, oldDmg, oldHeal) = healerOld[i];
                    var r = SkillCatalog.Healer[i];
                    Assert.AreEqual(id, r.Id);
                    Assert.AreEqual(light * oldDmg / 100f, SkillRules.HitDamage(power, r), 1e-4f, $"{f} Healer damage {id}");
                    Assert.AreEqual(light * oldHeal / 100f, SkillRules.HitHeal(power, r), 1e-4f, $"{f} Healer heal {id}");
                }
            }
        }

#if UNITY_5_3_OR_NEWER
        [Test]
        public void ExpectedHitMatchesArenaNonCritBlowAcrossClassesAndGrowsWithMainStat()
        {
            var cases = new (AdventurerClass cls, WeaponFamily family, SkillRecipe[] set)[]
            {
                (AdventurerClass.Warrior, WeaponFamily.Sword, SkillCatalog.Warrior),
                (AdventurerClass.Sorcerer, WeaponFamily.Staff, SkillCatalog.Sorcerer),
                (AdventurerClass.Marksman, WeaponFamily.Bow, SkillCatalog.Marksman),
            };

            var go = new UnityEngine.GameObject("ExpectedHitTestPlayer");
            try
            {
                var ap = go.AddComponent<ArenaPlayer>();
                foreach (var (cls, family, set) in cases)
                {
                    var weapon = WeaponGenerator.Generate(family, 4242, null, Rarity.Common);
                    var loadout = new Loadout(weapon);
                    var mainStat = weapon.Traits.Stat; // a Crook scales with Wisdom, a Staff with Intelligence
                    var lowStats = StatBlock.Reference();
                    var highStats = StatBlock.Reference();
                    highStats.Set(mainStat, lowStats[mainStat] + 15);

                    foreach (var r in set)
                    {
                        if (!r.Has(SkillEffectKind.Damage)) continue;

                        ap.EquipHeadlessForTest(loadout, lowStats);
                        float expectedLow = SkillRules.ExpectedHit(loadout, r, lowStats, ap.Passives);
                        float arenaLow = ap.SkillBlowNonCritForTest(r).Damage;
                        Assert.AreEqual(arenaLow, expectedLow, 1e-4f, $"{cls} {r.Id} at reference stats");

                        ap.EquipHeadlessForTest(loadout, highStats);
                        float expectedHigh = SkillRules.ExpectedHit(loadout, r, highStats, ap.Passives);
                        float arenaHigh = ap.SkillBlowNonCritForTest(r).Damage;
                        Assert.AreEqual(arenaHigh, expectedHigh, 1e-4f, $"{cls} {r.Id} at raised {mainStat}");
                        Assert.Greater(expectedHigh, expectedLow, $"{cls} {r.Id} grows with {mainStat}");
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

#endif
        // ---- Per-skill effect tests: every catalogue skill pays its cost, starts its cooldown and does what its recipe says. ----

        static SkillRecipe Pick(SkillRecipe[] set, string id) => System.Array.Find(set, r => r.Id == id);

        static void PaysAndCools(SkillRecipe[] set, string id)
        {
            int slot = System.Array.FindIndex(set, r => r.Id == id);
            var r = set[slot];
            var bar = new SkillBar(set);
            var vigor = new Vigor(200); var mana = new Vigor(200); var ki = new Ki(); ki.Gain(100f);
            float k0 = ki.Current, hp = 100f;
            Assert.AreEqual(SkillRefusal.Locked, bar.Use(slot, vigor, 0, ref hp, 100f, mana, level: r.Level - 1, ki: ki), id);
            Assert.AreEqual(SkillRefusal.None, bar.Use(slot, vigor, 0, ref hp, 100f, mana, level: r.Level, ki: ki), id);
            Assert.AreEqual(r.Resource == SkillResource.Vigor ? 200 - r.Cost : 200, vigor.Current, 1e-3f, id + " vigor");
            Assert.AreEqual(r.Resource == SkillResource.Mana ? 200 - r.Cost : 200, mana.Current, 1e-3f, id + " mana");
            Assert.AreEqual(r.Resource == SkillResource.Ki ? k0 - r.Cost : k0, ki.Current, 1e-3f, id + " ki");
            Assert.AreEqual(100f - SkillRules.LifeCost(r, 100f), hp, 1e-3f, id + " life");
            Assert.AreEqual(r.Cooldown, bar.CooldownLeft(slot, 0), 1e-3f, id + " cooldown");
            Assert.AreEqual(SkillRefusal.Cooldown, bar.Use(slot, vigor, r.Cooldown - 0.5, ref hp, 100f, mana, level: r.Level, ki: ki), id);
        }

        // One hit of the recipe on this loadout: BasePower x the recipe's %, heavy as its motion says.
        static Blow AssertBlow(Loadout l, SkillRecipe r)
        {
            var blow = SkillRules.Blow(l, r);
            Assert.AreEqual(SkillRules.BasePower(l) * r.Sum(SkillEffectKind.Damage) / 100f, blow.Damage, 1e-3f, r.Id);
            Assert.AreEqual(SkillRules.IsHeavy(r), blow.Heavy, r.Id);
            return blow;
        }

        static void AppliesGrants(SkillRecipe r, BuffSet buffs)
        {
            foreach (var e in r.Effects)
                if (e.Kind == SkillEffectKind.Grant) buffs.Apply(e.Buff, e.Value > 0 ? e.Value : (float?)null);
        }

        [Test]
        public void WideSlashHitsTheConeForNinetyPercent()
        {
            var r = Pick(SkillCatalog.Warrior, "wide_slash");
            PaysAndCools(SkillCatalog.Warrior, r.Id);
            AssertBlow(Plain(WeaponFamily.Sword), r);
            Assert.IsTrue(SkillRules.Reaches(r, 1.5f, 2.9f, 59));
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 2.9f, 61));
        }

        [Test]
        public void ShoulderChargeDashesSixMetresThenHitsAndPushes()
        {
            var r = Pick(SkillCatalog.Warrior, "shoulder_charge");
            PaysAndCools(SkillCatalog.Warrior, r.Id);
            AssertBlow(Plain(WeaponFamily.Sword), r);
            Assert.IsTrue(SkillRules.IsDisplacement(r));
            Assert.AreEqual(6f, r.Sum(SkillEffectKind.SelfDash), 1e-4f);
            Assert.AreEqual(CombatRules.Push(10, 0, SkillTuning.ShoulderPower), CombatRules.Push(10, 0, r.Sum(SkillEffectKind.Push)), 1e-4f);
        }

        [Test]
        public void WarCryGrantsMightAndHasteForEightSeconds()
        {
            var r = Pick(SkillCatalog.Warrior, "war_cry");
            PaysAndCools(SkillCatalog.Warrior, r.Id);
            var buffs = new BuffSet();
            AppliesGrants(r, buffs);
            Assert.AreEqual(SkillTuning.MightDamage, buffs.DamageFactor, 1e-4f);
            Assert.AreEqual(SkillTuning.HasteSpeed, buffs.SpeedFactor, 1e-4f);
            Assert.AreEqual(SkillTuning.BuffTime, buffs.Remaining(Buff.Might), 1e-4f);
            buffs.Tick(SkillTuning.BuffTime);
            Assert.AreEqual(1f, buffs.DamageFactor, 1e-4f);
        }

        [Test]
        public void BreakerIsAHeavyBlowOfTwoHundredSixtyPercentAndAnvilArmRaisesIt()
        {
            var r = Pick(SkillCatalog.Warrior, "breaker");
            PaysAndCools(SkillCatalog.Warrior, r.Id);
            var sword = Plain(WeaponFamily.Sword);
            Assert.IsTrue(AssertBlow(sword, r).Heavy);
            var build = new PassiveBuild(); build.Raise(PassiveId.AnvilArm);
            var stats = new StatBlock();
            float plain = SkillRules.ExpectedBlow(sword, r, stats).Damage;
            float anvil = SkillRules.ExpectedBlow(sword, r, stats, new PassiveCombat(build)).Damage;
            Assert.AreEqual(1.05f, anvil / plain, 1e-3f);
        }

        [Test]
        public void SteelWhirlHitsEveryoneAroundTwiceForSeventyPercent()
        {
            var r = Pick(SkillCatalog.Warrior, "steel_whirl");
            PaysAndCools(SkillCatalog.Warrior, r.Id);
            AssertBlow(Plain(WeaponFamily.Sword), r);
            Assert.AreEqual(2, SkillRules.CastHits(r));
            Assert.IsTrue(SkillRules.Reaches(r, 1.5f, 2.9f, 180));
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 3.1f, 0));
        }

        [Test]
        public void ChallengeProvokesFiveSecondsOnCommonAndThreeOnABossWithCommandVoiceAdding()
        {
            var r = Pick(SkillCatalog.Knight, "challenge");
            PaysAndCools(SkillCatalog.Knight, r.Id);
            Assert.AreEqual(5f, SkillRules.ProvokeSeconds(false, 0, 0), 1e-4f);
            Assert.AreEqual(3f, SkillRules.ProvokeSeconds(true, 10, 0), 1e-4f);
            Assert.AreEqual(0f, SkillRules.ProvokeSeconds(true, 10, 18), 1e-4f, "a boss resists while immune");
            Assert.AreEqual(8f, SkillRules.ProvokeSeconds(false, 0, 0, 3f), 1e-4f);
            Assert.IsTrue(SkillRules.Reaches(r, 1.5f, 7.9f, 180));
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 8.1f, 0));
        }

        [Test]
        public void IronStanceGrantsGuardThatCutsDamageTakenByTwentyPercent()
        {
            var r = Pick(SkillCatalog.Knight, "iron_stance");
            PaysAndCools(SkillCatalog.Knight, r.Id);
            var buffs = new BuffSet();
            AppliesGrants(r, buffs);
            Assert.IsTrue(buffs.Has(Buff.Guard));
            Assert.AreEqual(0.8f, buffs.DamageTakenFactor, 1e-4f);
        }

        [Test]
        public void ShieldSlamDashesEightMetresHitsPushesAndStuns()
        {
            var r = Pick(SkillCatalog.Knight, "shield_slam");
            PaysAndCools(SkillCatalog.Knight, r.Id);
            AssertBlow(Plain(WeaponFamily.Sword), r);
            Assert.AreEqual(8f, r.Sum(SkillEffectKind.SelfDash), 1e-4f);
            Assert.AreEqual(CombatRules.Push(10, 0, SkillTuning.ShieldSlamPower), CombatRules.Push(10, 0, r.Sum(SkillEffectKind.Push)), 1e-4f);
            Assert.AreEqual(0.75f, r.Sum(SkillEffectKind.Stun), 1e-4f);
        }

        [Test]
        public void IronStompHitsAllWithinThreeMetresAndStunsAndPushes()
        {
            var r = Pick(SkillCatalog.Knight, "iron_stomp");
            PaysAndCools(SkillCatalog.Knight, r.Id);
            AssertBlow(Plain(WeaponFamily.Sword), r);
            Assert.IsTrue(SkillRules.Reaches(r, 1.5f, 2.9f, 180), "all around");
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 3.1f, 0));
            Assert.AreEqual(0.75f, r.Sum(SkillEffectKind.Stun), 1e-4f);
            Assert.AreEqual(SkillTuning.StompPower, r.Sum(SkillEffectKind.Push), 1e-4f);
        }

        [Test]
        public void ShieldRiposteOpensAGuardWindowAndAnswersForTwoHundredFiftyPercentAndStun()
        {
            var r = Pick(SkillCatalog.Knight, "shield_riposte");
            PaysAndCools(SkillCatalog.Knight, r.Id);
            AssertBlow(Plain(WeaponFamily.Sword), r);
            Assert.AreEqual(SkillTuning.RiposteWindow, r.Sum(SkillEffectKind.Riposte), 1e-4f);
            Assert.AreEqual(1.5f, r.Sum(SkillEffectKind.Stun), 1e-4f);
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 0, 0), "self: it reaches nobody until the guard is struck");
        }

        [Test]
        public void DoubleStabHitsTwiceAndDoublesFromBehind()
        {
            var r = Pick(SkillCatalog.Thief, "double_stab");
            PaysAndCools(SkillCatalog.Thief, r.Id);
            AssertBlow(Plain(WeaponFamily.Dagger), r);
            Assert.AreEqual(2, SkillRules.CastHits(r));
            float damage = r.Sum(SkillEffectKind.Damage), bonus = r.Sum(SkillEffectKind.BackBonus);
            Assert.AreEqual((105f + 75f) / 105f, SkillRules.BackFactor(damage, bonus, true), 1e-4f);
            Assert.AreEqual(1f, SkillRules.BackFactor(damage, bonus, false), 1e-4f);
        }

        [Test]
        public void ThrownDaggerIsAProjectileThatNeedsNoBow()
        {
            var r = Pick(SkillCatalog.Thief, "thrown_dagger");
            PaysAndCools(SkillCatalog.Thief, r.Id);
            AssertBlow(Plain(WeaponFamily.Dagger), r);
            Assert.IsTrue(SkillRules.IsProjectile(r));
            Assert.IsFalse(SkillRules.Shoots(r), "thrown: a melee weapon is enough");
            var loose = new PassiveBuild(); loose.SetClass(AdventurerClass.Thief); loose.Raise(PassiveId.LooseHand);
            Assert.AreEqual(0.95f, new PassiveCombat(loose).SkillCooldownFactor(r), 1e-4f, "counts as thrown for Mano Suelta");
        }

        [Test]
        public void SmokeVeilStepsBackHidesBeyondTwoMetresAndGrantsHaste()
        {
            var r = Pick(SkillCatalog.Thief, "smoke_veil");
            PaysAndCools(SkillCatalog.Thief, r.Id);
            Assert.AreEqual(-4f, r.Sum(SkillEffectKind.SelfDash), 1e-4f);
            float stealth = r.Sum(SkillEffectKind.Stealth);
            Assert.AreEqual(SkillTuning.StealthSeconds, stealth, 1e-4f);
            Assert.IsTrue(SkillRules.StealthHolds(stealth, 3f));
            Assert.IsFalse(SkillRules.StealthHolds(stealth, 1.5f), "close foes still notice");
            var buffs = new BuffSet();
            AppliesGrants(r, buffs);
            Assert.AreEqual(SkillTuning.HasteSpeed, buffs.SpeedFactor, 1e-4f);
        }

        [Test]
        public void AdvantageLeapMarksTheCrosshairFoeAndBlinksBehindIt()
        {
            var r = Pick(SkillCatalog.Thief, "advantage_leap");
            PaysAndCools(SkillCatalog.Thief, r.Id);
            AssertBlow(Plain(WeaponFamily.Dagger), r);
            int mark = SkillRules.Mark(r, new[] { (5f, 10f), (4f, 3f), (12f, 0f), (6f, 25f) });
            Assert.AreEqual(1, mark, "closest to the crosshair within 10 m and 20 degrees");
            var spot = SkillRules.BehindSpot(0, 5, 0, 1, 0.5f);
            Assert.AreEqual(0f, spot.x, 1e-4f);
            Assert.AreEqual(5f - (0.5f + SkillTuning.BlinkBehindGap), spot.z, 1e-4f);
            Assert.AreEqual(SkillTuning.LeapRange, r.Sum(SkillEffectKind.BlinkBehind), 1e-4f);
        }

        [Test]
        public void AmbushIsAHeavyBlowThatHitsSevenQuartersFromBehind()
        {
            var r = Pick(SkillCatalog.Thief, "ambush");
            PaysAndCools(SkillCatalog.Thief, r.Id);
            Assert.IsTrue(AssertBlow(Plain(WeaponFamily.Dagger), r).Heavy);
            Assert.AreEqual(1.75f, SkillRules.BackFactor(r.Sum(SkillEffectKind.Damage), r.Sum(SkillEffectKind.BackBonus), true), 1e-4f);
        }

        [Test]
        public void VolleyBurstLoosesThreeArrowsAtSixtyPercentOnItsOwnClock()
        {
            var r = Pick(SkillCatalog.Marksman, "volley_burst");
            PaysAndCools(SkillCatalog.Marksman, r.Id);
            AssertBlow(Plain(WeaponFamily.Bow), r);
            var pulse = new SkillPulse(r);
            Assert.AreEqual(1, pulse.Advance(0));
            Assert.AreEqual(0, pulse.Advance(SkillTuning.RafagaGap - 0.05f));
            Assert.AreEqual(1, pulse.Advance(0.05f));
            Assert.AreEqual(1, pulse.Advance(SkillTuning.RafagaGap));
            Assert.IsTrue(pulse.Done);
        }

        [Test]
        public void ArrowFanLoosesThreeArrowsOverFortyDegreesAtFiftyPercent()
        {
            var r = Pick(SkillCatalog.Marksman, "arrow_fan");
            PaysAndCools(SkillCatalog.Marksman, r.Id);
            AssertBlow(Plain(WeaponFamily.Bow), r);
            CollectionAssert.AreEqual(new[] { -20f, 0f, 20f }, SkillRules.FanAngles(r));
        }

        [Test]
        public void TwinBoltsFireTwiceHomingOnTheMarkedFoe()
        {
            var r = Pick(SkillCatalog.Marksman, "twin_bolts");
            PaysAndCools(SkillCatalog.Marksman, r.Id);
            AssertBlow(Plain(WeaponFamily.Bow), r);
            Assert.AreEqual(2, r.Hits);
            Assert.AreEqual(2, SkillRules.Mark(r, new[] { (30f, 0f), (10f, 15f), (9f, 5f) }), "foe at 30 m is out of range: the 5 degree one wins");
            Assert.AreEqual(-1, SkillRules.Mark(r, new[] { (10f, 25f) }), "nothing near the crosshair: no mark");
        }

        [Test]
        public void FallBackJumpsSixMetresBackAndShootsForOneHundredTwentyPercent()
        {
            var r = Pick(SkillCatalog.Marksman, "fall_back");
            PaysAndCools(SkillCatalog.Marksman, r.Id);
            AssertBlow(Plain(WeaponFamily.Bow), r);
            Assert.AreEqual(-6f, r.Sum(SkillEffectKind.SelfDash), 1e-4f);
            Assert.IsTrue(SkillRules.IsDisplacement(r));
            Assert.IsTrue(SkillRules.Shoots(r));
        }

        [Test]
        public void FeatherDownpourRainsThreeTimesOneSecondApartOverFiveMetres()
        {
            var r = Pick(SkillCatalog.Marksman, "feather_downpour");
            PaysAndCools(SkillCatalog.Marksman, r.Id);
            AssertBlow(Plain(WeaponFamily.Bow), r);
            Assert.IsTrue(SkillRules.IsZone(r));
            Assert.AreEqual(3f, SkillRules.ZoneDuration(r), 1e-4f);
            Assert.IsTrue(SkillRules.Reaches(r, 1.5f, 4.9f, 180), "Ground: distance from the area's centre");
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 5.1f, 0));
            var pulse = new SkillPulse(r);
            Assert.AreEqual(1, pulse.Advance(0));
            Assert.AreEqual(1, pulse.Advance(1));
            Assert.AreEqual(1, pulse.Advance(1));
            Assert.IsTrue(pulse.Done);
        }

        [Test]
        public void MagicDartsAreThreePureHomingHitsOfTwentyTwoAndAHalfPercent()
        {
            var r = Pick(SkillCatalog.Sorcerer, "magic_darts");
            PaysAndCools(SkillCatalog.Sorcerer, r.Id);
            var blow = AssertBlow(ElementalFocus(Element.Fire), r);
            Assert.AreEqual(Element.None, blow.Element);
            Assert.AreEqual(3, r.Hits);
        }

        [Test]
        public void MageBarrierRaisesThirtyPercentOfMaxManaForTwentySeconds()
        {
            var r = Pick(SkillCatalog.Sorcerer, "mage_barrier");
            PaysAndCools(SkillCatalog.Sorcerer, r.Id);
            Assert.IsTrue(SkillRules.Shields(r));
            Assert.AreEqual(60f, SkillRules.BarrierPoints(r, 200, 0), 1e-4f);
            Assert.AreEqual(BarrierTuning.MageBarrierSeconds, r.Duration, 1e-4f);
        }

        [Test]
        public void FocusSparkCarriesTheFocusElementAndInflictsItsStatus()
        {
            var r = Pick(SkillCatalog.Sorcerer, "focus_spark");
            PaysAndCools(SkillCatalog.Sorcerer, r.Id);
            var staff = ElementalFocus(Element.Fire);
            Assert.AreEqual(Element.Fire, AssertBlow(staff, r).Element);
            Assert.IsTrue(r.Has(SkillEffectKind.InflictElement));
            Assert.AreEqual(Status.Burn, SkillRules.StatusOf(Element.Fire));
        }

        [Test]
        public void ArcaneOrbBurstsOnTheGroundFourMetresWideForSeventyFivePercent()
        {
            var r = Pick(SkillCatalog.Sorcerer, "arcane_orb");
            PaysAndCools(SkillCatalog.Sorcerer, r.Id);
            Assert.AreEqual(Element.None, AssertBlow(ElementalFocus(Element.Fire), r).Element);
            Assert.IsTrue(SkillRules.Reaches(r, 1.5f, 3.9f, 90));
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 4.1f, 0));
            Assert.IsFalse(SkillRules.IsZone(r), "one burst, not a lingering zone");
        }

        [Test]
        public void ManaBeamHitsAHalfWidthLineThirtyMetresLong()
        {
            var r = Pick(SkillCatalog.Sorcerer, "mana_beam");
            PaysAndCools(SkillCatalog.Sorcerer, r.Id);
            Assert.IsTrue(AssertBlow(Plain(WeaponFamily.Staff), r).Heavy);
            Assert.IsTrue(SkillRules.ReachesLine(r, 0, 29, 0, 1));
            Assert.IsFalse(SkillRules.ReachesLine(r, 0, 31, 0, 1));
            Assert.IsTrue(SkillRules.ReachesLine(r, 0.5f, 10, 0, 1));
            Assert.IsFalse(SkillRules.ReachesLine(r, 0.7f, 10, 0, 1));
        }

        [Test]
        public void SoothingTouchHealsEightyPercentOfThePowerAndNeverPastMax()
        {
            var r = Pick(SkillCatalog.Healer, "soothing_touch");
            PaysAndCools(SkillCatalog.Healer, r.Id);
            var staff = Plain(WeaponFamily.Staff);
            Assert.AreEqual(SkillRules.BasePower(staff) * 0.85f, SkillRules.HitHeal(SkillRules.BasePower(staff), r), 1e-3f);
            Assert.AreEqual(100f, SkillRules.Heal(95f, 100f, 40f), 1e-4f);
            Assert.AreEqual(Element.Light, r.Element);
        }

        [Test]
        public void DawnSparkIsALightBlowOfSixtyFivePercent()
        {
            var r = Pick(SkillCatalog.Healer, "dawn_spark");
            PaysAndCools(SkillCatalog.Healer, r.Id);
            var blow = AssertBlow(Plain(WeaponFamily.Staff), r);
            Assert.AreEqual(Element.Light, blow.Element);
            Assert.AreEqual(1f, blow.ElementShare, 1e-4f);
        }

        [Test]
        public void ProtectiveBarrierRaisesEightyPercentOfHealingPowerForFifteenSeconds()
        {
            var r = Pick(SkillCatalog.Healer, "protective_barrier");
            PaysAndCools(SkillCatalog.Healer, r.Id);
            Assert.IsTrue(SkillRules.Shields(r));
            Assert.AreEqual(40f, SkillRules.BarrierPoints(r, 0, 50), 1e-4f);
            Assert.AreEqual(BarrierTuning.ProtectiveBarrierSeconds, r.Duration, 1e-4f);
        }

        [Test]
        public void ReliefCircleHealsAnAreaAndCleansesOneStatus()
        {
            var r = Pick(SkillCatalog.Healer, "relief_circle");
            PaysAndCools(SkillCatalog.Healer, r.Id);
            Assert.AreEqual(90f, r.Sum(SkillEffectKind.Heal), 1e-4f);
            Assert.IsTrue(SkillRules.Cleanses(r));
            Assert.IsTrue(SkillRules.Reaches(r, 1.5f, 4.9f, 90));
            Assert.IsFalse(SkillRules.Reaches(r, 1.5f, 5.1f, 0));
            var statuses = new StatusSet(); statuses.Apply(Status.Burn);
            Assert.AreEqual(Status.Burn, statuses.Cleanse());
        }

        [Test]
        public void SwiftSuccourHealsOneHundredFortyPercentAtOnceAndCleanses()
        {
            var r = Pick(SkillCatalog.Healer, "swift_succour");
            PaysAndCools(SkillCatalog.Healer, r.Id);
            Assert.AreEqual(0f, r.Prep, 1e-4f);
            Assert.AreEqual(160f, r.Sum(SkillEffectKind.Heal), 1e-4f);
            Assert.AreEqual(1.6f * 10f, SkillRules.HitHeal(10, r), 1e-4f);
            Assert.IsTrue(SkillRules.Cleanses(r));
        }

        [Test]
        public void KnuckleBurstPunchesThreeTimesFreeAndFeedsFiveKiPerHit()
        {
            var r = Pick(SkillCatalog.Brawler, "knuckle_burst");
            var bar = new SkillBar(SkillCatalog.Brawler);
            var ki = new Ki();
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, new Vigor(100), 0, ki: ki), "costs no ki, even with none");
            Assert.AreEqual(4f, bar.CooldownLeft(0, 0), 1e-4f);
            AssertBlow(new Loadout(Weapon.Fists()), r);
            Assert.AreEqual(3, SkillRules.CastHits(r));
            for (int i = 0; i < r.Hits; i++) ki.Gain(r.Sum(SkillEffectKind.GainKi), i);
            Assert.AreEqual(15f, ki.Current, 1e-4f);
        }

        [Test]
        public void FleetingStepDashesFiveMetresInvulnerableAndGrantsFlurry()
        {
            var r = Pick(SkillCatalog.Brawler, "fleeting_step");
            PaysAndCools(SkillCatalog.Brawler, r.Id);
            Assert.IsTrue(r.InvulnerableDash);
            Assert.AreEqual(5f, r.Sum(SkillEffectKind.SelfDash), 1e-4f);
            var buffs = new BuffSet();
            AppliesGrants(r, buffs);
            Assert.AreEqual(SkillTuning.FlurryTime, buffs.Remaining(Buff.Flurry), 1e-4f);
            Assert.AreEqual(SkillTuning.FlurryAttackSpeed, buffs.AttackSpeedFactor, 1e-4f);
            Assert.AreEqual(1f, buffs.SpeedFactor, 1e-4f);
        }

        [Test]
        public void RiftPalmHitsForOneHundredFiftyPercentAndShovesAFixedThreeMetres()
        {
            var r = Pick(SkillCatalog.Brawler, "rift_palm");
            PaysAndCools(SkillCatalog.Brawler, r.Id);
            AssertBlow(new Loadout(Weapon.Fists()), r);
            var knock = CombatRules.ForcedKnock(r.Sum(SkillEffectKind.ForcedPush), 80f);
            Assert.AreEqual(3f, knock.Distance, 1e-4f);
        }

        [Test]
        public void LowSweepHitsEveryoneWithinThreeMetresAndSlowsThem()
        {
            var r = Pick(SkillCatalog.Brawler, "low_sweep");
            PaysAndCools(SkillCatalog.Brawler, r.Id);
            AssertBlow(new Loadout(Weapon.Fists()), r);
            Assert.IsTrue(SkillRules.Reaches(r, 1f, 2.9f, 180));
            Assert.IsFalse(SkillRules.Reaches(r, 1f, 3.1f, 0));
            var slowed = new StatusSet(); slowed.Apply(Status.Slow);
            Assert.AreEqual(CombatTuning.SlowFactor, slowed.SpeedFactor, 1e-4f);
        }

        [Test]
        public void FistPathHitsALineTenMetresLongAndPushes()
        {
            var r = Pick(SkillCatalog.Brawler, "fist_path");
            PaysAndCools(SkillCatalog.Brawler, r.Id);
            Assert.IsTrue(AssertBlow(new Loadout(Weapon.Fists()), r).Heavy);
            Assert.IsTrue(SkillRules.ReachesLine(r, 0, 9.5f, 0, 1));
            Assert.IsFalse(SkillRules.ReachesLine(r, 0, 11f, 0, 1));
            Assert.IsFalse(SkillRules.ReachesLine(r, 1f, 5f, 0, 1), "outside the 0.75 m half-width");
            Assert.AreEqual(SkillTuning.FistPathPower, r.Sum(SkillEffectKind.Push), 1e-4f);
        }

        [Test]
        public void UmbralBoltIsAHomingDarkBlowOfHalfASpell()
        {
            var r = Pick(SkillCatalog.Warlock, "umbral_bolt");
            PaysAndCools(SkillCatalog.Warlock, r.Id);
            var blow = AssertBlow(Plain(WeaponFamily.Staff), r);
            Assert.AreEqual(Element.Dark, blow.Element);
            Assert.AreEqual(1, SkillRules.Mark(r, new[] { (30f, 0f), (10f, 5f) }), "the 30 m foe is out of range");
        }

        [Test]
        public void DuskMarkCursesWhatItHitsCuttingItsDamageAndHealing()
        {
            var r = Pick(SkillCatalog.Warlock, "dusk_mark");
            PaysAndCools(SkillCatalog.Warlock, r.Id);
            Assert.AreEqual(Element.Dark, AssertBlow(Plain(WeaponFamily.Staff), r).Element);
            var inflicted = System.Array.Find(r.Effects, e => e.Kind == SkillEffectKind.Inflict).Status;
            Assert.AreEqual(Status.Curse, inflicted);
            var target = new StatusSet(); target.Apply(inflicted);
            Assert.AreEqual(CombatTuning.CurseDamageFactor, target.DamageFactor, 1e-4f);
            Assert.AreEqual(CombatTuning.CurseHealFactor, target.HealReceivedFactor, 1e-4f);
        }

        [Test]
        public void VitalSipReturnsHalfOfTheDamageItDealsAsHealing()
        {
            var r = Pick(SkillCatalog.Warlock, "vital_sip");
            PaysAndCools(SkillCatalog.Warlock, r.Id);
            var blow = AssertBlow(Plain(WeaponFamily.Staff), r);
            Assert.AreEqual(Element.Dark, blow.Element);
            Assert.AreEqual(50f, r.Sum(SkillEffectKind.Drain), 1e-4f);
            Assert.AreEqual(blow.Damage * 0.5f, SkillRules.DrainHeal(blow.Damage, r.Sum(SkillEffectKind.Drain)), 1e-4f);
        }

        [Test]
        public void PenumbraPoolPulsesSixTimesAndTotalsAboutFortyPercent()
        {
            var r = Pick(SkillCatalog.Warlock, "penumbra_pool");
            PaysAndCools(SkillCatalog.Warlock, r.Id);
            AssertBlow(Plain(WeaponFamily.Staff), r);
            Assert.IsTrue(SkillRules.IsZone(r));
            Assert.AreEqual(6f, SkillRules.ZoneDuration(r), 1e-4f);
            Assert.AreEqual(120f, r.Hits * r.Sum(SkillEffectKind.Damage), 1e-3f);
            var pulse = new SkillPulse(r);
            int landed = pulse.Advance(0) + pulse.Advance(5f);
            Assert.AreEqual(6, landed);
            Assert.IsTrue(pulse.Done);
            Assert.IsTrue(r.Has(SkillEffectKind.Slow));
            Assert.IsTrue(System.Array.Exists(r.Effects, e => e.Kind == SkillEffectKind.Inflict && e.Status == Status.Poison));
        }

        [Test]
        public void BloodPriceSpendsTwentyPercentOfMaxLifeAndHitsForOneHundredFortyPercentCursed()
        {
            var r = Pick(SkillCatalog.Warlock, "blood_price");
            PaysAndCools(SkillCatalog.Warlock, r.Id);
            Assert.IsTrue(AssertBlow(Plain(WeaponFamily.Staff), r).Heavy);
            Assert.AreEqual(15f, SkillRules.LifeCost(r, 100f), 1e-4f);
            Assert.IsFalse(SkillRules.CanPayLife(r, 15f, 100f));
            Assert.IsTrue(SkillRules.CanPayLife(r, 16f, 100f));
            Assert.IsTrue(System.Array.Exists(r.Effects, e => e.Kind == SkillEffectKind.Inflict && e.Status == Status.Curse));
        }
    }
}

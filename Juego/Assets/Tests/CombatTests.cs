using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The real-time combat rules (Core/Combat.cs): damage from the weapon's real numbers, vigor, charge, block and parry, poise, statuses.
    public class CombatTests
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
        static Weapon Dagger => Find(WeaponFamily.Dagger, w => w.Effects.Count == 0);
        static Weapon Shield => Find(WeaponFamily.Shield, w => w.Type == WeaponType.Shield);
        static Weapon Greatsword => Find(WeaponFamily.Sword, w => w.Type == WeaponType.Greatsword);
        static EnemySpec Plain(Species s) => new EnemySpec { Species = s, Weapon = s == Species.Goblin ? GoblinWeapon.Club : GoblinWeapon.None };

        // Changed from PowerCurve = 0.5 compression: weapon damage is now rolled directly in the combat range
        // (docs/borradores/estadisticas_y_danio.md section 3.7), so PowerCurve = 1 and CombatRules.Power is the identity.
        [Test]
        public void WeaponPowerIsTheIdentityAcrossTheDamageRange()
        {
            foreach (float x in new[] { 6f, 10f, CombatTuning.ReferenceDamage, 25f, CombatTuning.ReferenceDamage * 4, 60f, 100f })
                Assert.AreEqual(x, CombatRules.Power(x), 1e-4, $"Power({x})");
        }

        [Test]
        public void ProfileTakesTheTypesTraitsAndCapsSpeed()
        {
            var dagger = WeaponProfile.Of(Dagger);
            Assert.AreEqual(DamageKind.Pierce, dagger.Kind);
            Assert.AreEqual(0.6f, dagger.Reach, 1e-4);
            // Changed with the speed caps (0.4 to 1.8): no weapon type is clipped any more, so each keeps its own pace.
            Assert.AreEqual(1.5f, dagger.Speed, 1e-4, "a dagger keeps its 1.5");
            var heavy = WeaponProfile.Of(Find(WeaponFamily.Crossbow, w => w.Type == WeaponType.HeavyCrossbow));
            Assert.AreEqual(0.45f, heavy.Speed, 1e-4, "a heavy crossbow keeps its 0.45, slower than the crossbow's 0.6");
            Assert.IsTrue(heavy.Ranged);
            var sword = Sword;
            Assert.AreEqual(CombatRules.Power(sword.Damage), WeaponProfile.Of(sword).Damage, 1e-4);
        }

        [Test]
        public void AttackSpeedAndElementEffectsCount()
        {
            var fast = Find(WeaponFamily.Mace, w => w.Type == WeaponType.Mace && w.Effects.Count > 0 && w.Effects[0].type == 5, Rarity.Rare);
            var p = WeaponProfile.Of(fast);
            Assert.AreEqual(Math.Min(CombatTuning.MaxAttackSpeed, fast.Traits.Speed * (1 + fast.Effects[0].value / 100f)), p.Speed, 1e-4);
            var fire = Find(WeaponFamily.Sword, w => w.Effects.Count > 0 && w.Effects[0].type == 0, Rarity.Uncommon);
            var f = WeaponProfile.Of(fire);
            Assert.AreEqual(Element.Fire, f.Element);
            Assert.AreEqual(fire.Effects[0].value / 100f, f.ElementShare, 1e-4);
        }

        [Test]
        public void TheChainHitsHarderOnItsThirdBlowAndDualWieldAlternatesHands()
        {
            var single = new Loadout(Sword, Shield);
            Assert.IsTrue(single.HasShield);
            Assert.IsFalse(single.IsDual);
            Assert.AreEqual(0, single.HandFor(1), "a shield never swings in the chain");
            Assert.Greater(CombatRules.Light(single, 2).Damage, CombatRules.Light(single, 0).Damage);

            var sword = Sword;
            var dagger = Dagger;
            var dual = new Loadout(sword, dagger);
            Assert.IsTrue(dual.IsDual);
            Assert.AreEqual(new[] { 0, 1, 0 }, new[] { dual.HandFor(0), dual.HandFor(1), dual.HandFor(2) });
            var off = CombatRules.Light(dual, 1);
            Assert.AreEqual(1, off.Hand);
            Assert.AreEqual(WeaponProfile.Of(dagger).Damage * CombatTuning.ComboMultiplier[1] * CombatTuning.OffHandShare, off.Damage, 1e-4);
            Assert.AreEqual(DamageKind.Pierce, off.Kind);
            Assert.AreEqual((WeaponProfile.Of(sword).Speed + WeaponProfile.Of(dagger).Speed) / 2, dual.Speed, 1e-4);
        }

        [Test]
        public void HeaviesHitHarderWithMoreChargeAndDualHeavyUsesBothBlades()
        {
            var l = new Loadout(Sword, Shield);
            Assert.Greater(CombatRules.Heavy(l, 1).Damage, CombatRules.Light(l, 2).Damage);
            Assert.Greater(CombatRules.Heavy(l, 3).Damage, CombatRules.Heavy(l, 1).Damage);
            Assert.IsTrue(CombatRules.Heavy(l, 1).Heavy);
            var sword = Sword;
            var dagger = Dagger;
            var dual = CombatRules.Heavy(new Loadout(sword, dagger), 2);
            Assert.AreEqual(2, dual.Hand);
            Assert.AreEqual((WeaponProfile.Of(sword).Damage + WeaponProfile.Of(dagger).Damage * CombatTuning.OffHandShare) * CombatTuning.DualHeavyFactor * CombatTuning.ChargeMultiplier[1], dual.Damage, 1e-4);
            Assert.Greater(dual.Poise, CombatRules.Light(new Loadout(sword, dagger), 0).Poise);
        }

        [Test]
        public void TwoHandedReachesFurtherHitsHarderAndCostsMore()
        {
            var two = new Loadout(Greatsword);
            var one = new Loadout(Sword, Shield);
            Assert.IsTrue(two.IsTwoHanded);
            Assert.Greater(CombatRules.Light(two, 0).Reach, CombatRules.Light(one, 0).Reach);
            Assert.Less(two.Speed, one.Speed);
            Assert.Greater(CombatRules.SwingTime(two), CombatRules.SwingTime(one));
            Assert.Greater(CombatRules.LightVigorCost(two), CombatRules.LightVigorCost(one));
            Assert.Greater(CombatRules.HeavyVigorCost(one, 3), CombatRules.HeavyVigorCost(one, 1));
            Assert.Greater(CombatRules.HeavyVigorCost(one, 1), CombatRules.LightVigorCost(one));
        }

        [Test]
        public void ChargeLevelsFollowTheHoldAndAttackSpeedShortensTheCharge()
        {
            Assert.AreEqual(0, CombatRules.ChargeLevel(CombatTuning.HoldThreshold - 0.01f, 1));
            Assert.AreEqual(1, CombatRules.ChargeLevel(CombatTuning.HoldThreshold, 1));
            Assert.AreEqual(2, CombatRules.ChargeLevel(CombatTuning.HoldThreshold + CombatTuning.ChargeTime / 2, 1));
            Assert.AreEqual(3, CombatRules.ChargeLevel(CombatTuning.HoldThreshold + CombatTuning.ChargeTime, 1));
            Assert.AreEqual(3, CombatRules.ChargeLevel(100, 1), "held past full stays at the top level");
            float halfway = CombatTuning.HoldThreshold + CombatTuning.ChargeTime / 2;
            Assert.AreEqual(2, CombatRules.ChargeLevel(halfway, 1));
            Assert.AreEqual(3, CombatRules.ChargeLevel(halfway, 2), "twice as fast: full at half the time");
            Assert.Less(CombatRules.ChargeProgress(halfway, 0.6f), CombatRules.ChargeProgress(halfway, 1));
        }

        [Test]
        public void VigorIsSpentAndComesBackAfterAPause()
        {
            var v = new Vigor(100);
            v.Spend(30, 10);
            Assert.AreEqual(70, v.Current, 1e-4);
            v.Tick(0.5f, 10.5, false);
            Assert.AreEqual(70, v.Current, 1e-4, "no regeneration within the delay");
            v.Tick(0.5f, 10 + CombatTuning.VigorRegenDelay + 0.01, false);
            Assert.AreEqual(70 + CombatTuning.VigorRegen * 0.5f, v.Current, 1e-3);
            var blocking = new Vigor(100);
            blocking.Spend(50, 0);
            blocking.Tick(0.5f, 5, true);
            var open = new Vigor(100);
            open.Spend(50, 0);
            open.Tick(0.5f, 5, false);
            Assert.Less(blocking.Current, open.Current, "the guard up slows the recovery");
            v.Spend(500, 20);
            Assert.AreEqual(0, v.Current);
            Assert.IsFalse(v.CanAct);
            v.Tick(10, 100, false);
            Assert.AreEqual(100, v.Current, "never over the maximum");
        }

        static DefenceResult Defend(float damage, bool blocking, float held, bool parryReady, Loadout l, Vigor v, out float taken,
            bool unblockable = false, bool crush = false, bool projectile = false, bool front = true, bool heavy = true, float weightRatio = 1) =>
            CombatRules.Defend(damage, unblockable, crush, heavy, projectile, blocking, front, held, parryReady, l.Guard, v, 0, out taken, weightRatio);

        [Test]
        public void OnlyHeavyBlowsAreParriedAndAnOutweighedParryIsNarrower()
        {
            var l = new Loadout(Sword, Shield);
            float early = CombatTuning.ParryWindow * 0.25f, late = CombatTuning.ParryWindow * 0.75f;
            Assert.AreEqual(DefenceResult.Blocked, Defend(10, true, early, true, l, new Vigor(100), out _, heavy: false), "a basic blow is only blocked");
            Assert.AreEqual(DefenceResult.Parried, Defend(10, true, late, true, l, new Vigor(100), out _, weightRatio: 1));
            // Outweighed: the late part of the window only lessens the blow, for free; the early part still parries.
            var v = new Vigor(100);
            Assert.AreEqual(DefenceResult.Blocked, Defend(10, true, late, true, l, v, out float taken, weightRatio: CombatTuning.OutweighedRatio));
            Assert.AreEqual(10 * (1 - CombatTuning.PartialParryReduction), taken, 1e-4);
            Assert.AreEqual(100, v.Current, "a partial parry costs no vigor");
            Assert.AreEqual(DefenceResult.Parried, Defend(10, true, early, true, l, new Vigor(100), out _, weightRatio: CombatTuning.OutweighedRatio));
            Assert.AreEqual(DefenceResult.Blocked, Defend(10, true, early, true, l, new Vigor(100), out _, projectile: true), "nothing flying is parried");
            var b = CombatRules.Light(l, 0);
            Assert.AreEqual(b.Damage * CombatTuning.CounterMultiplier, b.Counter.Damage, 1e-4, "the counter after a parry hits harder");
            Assert.AreEqual(WeaponProfile.Of(l.Off).Weight, l.ParryWeight, 1e-4, "a shield takes the parry");
        }

        [Test]
        public void LoadoutsWeighArmourAndWeaponsAndShowAClass()
        {
            Assert.AreEqual(WeightClass.Light, CombatRules.ClassOf(CombatTuning.MediumFrom - 0.01f));
            Assert.AreEqual(WeightClass.Medium, CombatRules.ClassOf(CombatTuning.MediumFrom));
            Assert.AreEqual(WeightClass.Heavy, CombatRules.ClassOf(CombatTuning.HeavyFrom));
            var knight = new Loadout(Sword, Shield);
            Assert.AreEqual(Armour.Plate, knight.Armour);
            Assert.AreEqual(CombatTuning.ArmourWeight[(int)Armour.Plate] + WeaponProfile.Of(knight.Main).Weight + WeaponProfile.Of(knight.Off).Weight, knight.Weight, 1e-4);
            Assert.AreEqual(WeightClass.Heavy, knight.WeightClass);
            Assert.AreEqual(Armour.Leather, new Loadout(Sword, Dagger).Armour);
            Assert.AreEqual(WeightClass.Light, new Loadout(Sword, Dagger).WeightClass, "leather is light armour");
            Assert.AreEqual(WeightClass.Medium, new Loadout(Sword, null, Armour.Mail).WeightClass, "mail without plates is medium");
            var warrior = new Loadout(Greatsword);
            Assert.AreEqual(Armour.Mail, warrior.Armour, "a two-handed blade wears mail");
            Assert.AreEqual(WeightClass.Medium, warrior.WeightClass);
            for (int a = 1; a < CombatTuning.ArmourWeight.Length; a++)
                Assert.Greater(CombatTuning.ArmourWeight[a], CombatTuning.ArmourWeight[a - 1], "Armour runs lightest to heaviest");
            var wand = new Loadout(Find(WeaponFamily.Wand, w => true));
            Assert.AreEqual(Armour.Cloth, wand.Armour);
            Assert.AreEqual(WeightClass.Light, wand.WeightClass);
            Assert.Greater(new Loadout(wand.Main, null, Armour.Plate).Weight, wand.Weight, "armour can be given instead of derived");
            Assert.Greater(WeaponProfile.Of(Greatsword).Weight, WeaponProfile.Of(Sword).Weight, "the slower type of a family is heavier");
            Assert.Greater(WeaponProfile.Of(Sword).Weight, WeaponProfile.Of(Dagger).Weight);
            var tower = Find(WeaponFamily.Shield, w => w.Type == WeaponType.TowerShield);
            var buckler = Find(WeaponFamily.Shield, w => w.Type == WeaponType.Buckler);
            Assert.Greater(WeaponProfile.Of(tower).Weight, WeaponProfile.Of(buckler).Weight);
        }

        [Test]
        public void TheShoveContestGoesByWeightBothWays()
        {
            float shield = WeaponProfile.Of(Shield).Weight;
            ShoveResult Bash(EnemySpec e) => CombatRules.Shove(StatTuning.ReferenceStat, shield, CombatTuning.ShieldBashPower, e.Weight, CombatTuning.EnemyConstitution);
            Assert.AreEqual(ShoveResult.Pushed, Bash(Plain(Species.Goblin)), "a shield pushes a goblin back");
            Assert.AreEqual(ShoveResult.Held, Bash(EnemyGenerator.Chief(1)), "the chief does not budge: the player is the one sent back");
            Assert.Greater(Plain(Species.Goblin).Weight, new EnemySpec { Species = Species.Slime, Small = true }.Weight);
            Assert.Greater(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Armoured }.Weight, Plain(Species.Goblin).Weight);
            // Light against heavy, and heavy against light (kilograms).
            Assert.AreEqual(ShoveResult.Held, CombatRules.Shove(5, 1, 0, 170, 10));
            Assert.AreEqual(ShoveResult.Launched, CombatRules.Shove(40, 5, 50, 45, 10));
            Assert.AreEqual(ShoveResult.Stagger, CombatRules.Shove(10, 0, 20, 45, 10));
        }

        // Bodies and gear in real kilograms: a goblin 40-50 kg, the chief far heavier; the HUD's total adds the player's body.
        [Test]
        public void WeightsAreInKilograms()
        {
            Assert.That(Plain(Species.Goblin).Weight, Is.InRange(40f, 50f));
            Assert.Greater(Plain(Species.Wolf).Weight, Plain(Species.Goblin).Weight);
            Assert.Greater(EnemyGenerator.Chief(1).Weight, 3 * Plain(Species.Goblin).Weight);
            Assert.That(WeaponProfile.Of(Sword).Weight, Is.InRange(1f, 2.5f));
            float knight = CombatTuning.PlayerBodyKg + new Loadout(Sword, Shield).Weight;
            Assert.That(knight, Is.InRange(90f, 110f), "a person in plate with sword and shield");
        }

        // The contest at several Strengths: Strength 10 with a normal weapon only staggers or pushes a goblin; 40 with a heavy
        // weapon at full charge launches it and barely moves the chief.
        [Test]
        public void HeavyBlowsShoveByStrengthWeaponAndCharge()
        {
            var sword = new Loadout(Sword, Shield);
            var hammer = new Loadout(Find(WeaponFamily.Mace, w => w.Type == WeaponType.GreatHammer));
            var goblin = Plain(Species.Goblin);
            var chief = EnemyGenerator.Chief(1);
            ShoveResult On(EnemySpec e, float strength, Loadout l, int level) =>
                CombatRules.Outcome(CombatRules.ShoveRatio(CombatRules.HeavyPush(strength, l, level), e.Weight, CombatTuning.EnemyConstitution));
            // An ordinary sword pushes little (CombatTuning.LightPush; before the push factor these were Stagger and Pushed).
            Assert.AreEqual(ShoveResult.Held, On(goblin, 10, sword, 1));
            Assert.AreEqual(ShoveResult.Stagger, On(goblin, 10, sword, 3));
            Assert.AreEqual(ShoveResult.Pushed, On(goblin, 10, hammer, 3), "Strength 10 never launches a goblin");
            Assert.AreEqual(ShoveResult.Held, On(chief, 10, hammer, 3));
            Assert.AreEqual(ShoveResult.Launched, On(goblin, 40, hammer, 3));
            Assert.AreEqual(ShoveResult.Stagger, On(chief, 40, hammer, 3), "the chief barely moves");
            Assert.AreEqual(ShoveResult.Pushed, On(chief, 60, hammer, 3));
            float ratio = CombatRules.ShoveRatio(CombatRules.HeavyPush(40, hammer, 3), goblin.Weight, CombatTuning.EnemyConstitution);
            Assert.GreaterOrEqual(CombatRules.KnockOf(ratio, HeavyArc.Right, goblin.Weight).Distance, 5f, "several metres");
            Assert.Greater(CombatRules.HeavyPush(10, sword, 3), CombatRules.HeavyPush(10, sword, 1), "the charge adds power");
        }

        // Which way a heavy throws: by family, and what each arc does with a launch or a push.
        [Test]
        public void TheSwingDecidesWhereTheTargetGoes()
        {
            Assert.AreEqual(HeavyArc.Right, CombatRules.ArcOf(WeaponFamily.Sword));
            Assert.AreEqual(HeavyArc.Right, CombatRules.ArcOf(WeaponFamily.Axe));
            Assert.AreEqual(HeavyArc.Overhead, CombatRules.ArcOf(WeaponFamily.Mace));
            Assert.AreEqual(HeavyArc.Thrust, CombatRules.ArcOf(WeaponFamily.Spear));
            Assert.AreEqual(HeavyArc.Thrust, CombatRules.ArcOf(WeaponFamily.Rapier));
            float launch = CombatTuning.ShoveLaunchRatio + 0.5f, push = CombatTuning.ShovePushRatio + 0.1f;
            var side = CombatRules.KnockOf(launch, HeavyArc.Right, 45);
            Assert.IsTrue(side.Flies && side.Down);
            Assert.Greater(side.Distance, CombatTuning.ShovePushDistance);
            Assert.Greater(side.Height, 0);
            Assert.AreEqual(side.Distance, CombatRules.KnockOf(launch, HeavyArc.Thrust, 45).Distance, 1e-4, "a thrust throws as far, straight back");
            var slam = CombatRules.KnockOf(launch, HeavyArc.Overhead, 45);
            Assert.IsFalse(slam.Flies, "an overhead blow slams it into the floor where it stands");
            Assert.IsTrue(slam.Down);
            Assert.AreEqual(0, slam.Distance);
            Assert.AreEqual(CombatTuning.SlamDamage, slam.SlamDamage);
            Assert.AreEqual(CombatTuning.ShovePushDistance, CombatRules.KnockOf(push, HeavyArc.Thrust, 45).Distance, 1e-4);
            Assert.AreEqual(0, CombatRules.KnockOf(push, HeavyArc.Overhead, 45).Distance, "pushed by an overhead blow: staggered in place");
            Assert.IsFalse(CombatRules.KnockOf(push, HeavyArc.Right, 45).Down);
            Assert.AreEqual(ShoveResult.Held, CombatRules.KnockOf(0.1f, HeavyArc.Right, 45).Result);
        }

        // Push by weapon type: rapier, dagger and spear none; a sword little; a greatsword medium; hammers, maces and axes in full.
        // The table at full charge goes to the test output.
        [Test]
        public void HeavyPushDependsOnTheWeaponType()
        {
            Assert.AreEqual(CombatTuning.NoPush, CombatRules.PushFactor(WeaponType.Rapier));
            Assert.AreEqual(CombatTuning.NoPush, CombatRules.PushFactor(WeaponType.Dagger));
            Assert.AreEqual(CombatTuning.NoPush, CombatRules.PushFactor(WeaponType.Spear));
            Assert.AreEqual(CombatTuning.LightPush, CombatRules.PushFactor(WeaponType.Sword));
            Assert.AreEqual(CombatTuning.MediumPush, CombatRules.PushFactor(WeaponType.Greatsword));
            foreach (var t in new[] { WeaponType.GreatHammer, WeaponType.Mace, WeaponType.Hammer, WeaponType.GreatMace, WeaponType.Axe, WeaponType.GreatAxe })
                Assert.AreEqual(CombatTuning.FullPush, CombatRules.PushFactor(t), $"{t}");
            Assert.Less(CombatTuning.LightPush, CombatTuning.MediumPush);
            Assert.Less(CombatTuning.MediumPush, CombatTuning.FullPush);

            var goblin = Plain(Species.Goblin);
            var chief = EnemyGenerator.Chief(1);
            var types = new[] { (WeaponFamily.Rapier, WeaponType.Rapier), (WeaponFamily.Dagger, WeaponType.Dagger), (WeaponFamily.Spear, WeaponType.Spear),
                (WeaponFamily.Sword, WeaponType.Sword), (WeaponFamily.Sword, WeaponType.Greatsword), (WeaponFamily.Katana, WeaponType.Katana),
                (WeaponFamily.Axe, WeaponType.Axe), (WeaponFamily.Axe, WeaponType.GreatAxe), (WeaponFamily.Mace, WeaponType.Mace), (WeaponFamily.Mace, WeaponType.GreatHammer) };
            TestContext.WriteLine("weapon | kg | factor | goblin at Strength 10, 20, 40 | chief at Strength 10, 20, 40 (full charge)");
            foreach (var (f, t) in types)
            {
                var l = new Loadout(Find(f, w => w.Type == t && w.Effects.Count == 0));
                string Row(EnemySpec e) => string.Join(", ", new[] { 10, 20, 40 }.Select(s =>
                {
                    float ratio = CombatRules.ShoveRatio(CombatRules.HeavyPush(s, l, CombatTuning.ChargeLevels), e.Weight, CombatTuning.EnemyConstitution);
                    return $"{CombatRules.Outcome(ratio)} {ratio:0.00}";
                }));
                TestContext.WriteLine($"{t} | {l.SwungWeight:0.0} | {CombatRules.PushFactor(t):0.00} | {Row(goblin)} | {Row(chief)}");
                if (CombatRules.PushFactor(t) == 0) Assert.AreEqual(0, CombatRules.HeavyPush(40, l, CombatTuning.ChargeLevels), $"{t} does not push");
            }
            var greatsword = new Loadout(Greatsword);
            var hammer = new Loadout(Find(WeaponFamily.Mace, w => w.Type == WeaponType.GreatHammer));
            Assert.Less(CombatRules.HeavyPush(20, new Loadout(Sword), 3), CombatRules.HeavyPush(20, greatsword, 3));
            Assert.Less(CombatRules.HeavyPush(20, greatsword, 3), CombatRules.HeavyPush(20, hammer, 3));
        }

        // The heavy's side from a flick of the view while charging: past the threshold within the window, one axis clearly over
        // the other; a slow turn, a small one or a diagonal pick nothing; the first flick holds.
        [Test]
        public void AFlickPicksTheHeavysSide()
        {
            const float Frame = 1 / 60f;
            HeavyArc? Turn(float degreesX, float degreesY, float seconds, float start = 0)
            {
                var f = new HeavyFlick();
                int frames = Math.Max(1, (int)Math.Round(seconds / Frame));
                for (int i = 0; i < frames; i++) f.Add(start + i * Frame, degreesX / frames, degreesY / frames);
                return f.Chosen;
            }
            float over = CombatTuning.FlickThreshold * 1.2f, under = CombatTuning.FlickThreshold * 0.8f;
            Assert.AreEqual(HeavyArc.Left, Turn(-over, 0, 0.05f));
            Assert.AreEqual(HeavyArc.Right, Turn(over, 0, 0.05f));
            Assert.AreEqual(HeavyArc.Overhead, Turn(0, over, 0.05f), "up");
            Assert.AreEqual(HeavyArc.Overhead, Turn(0, -over, 0.05f), "down");
            Assert.IsNull(Turn(under, 0, 0.05f), "under the threshold");
            Assert.IsNull(Turn(over, 0, CombatTuning.FlickWindow * 4), "the same turn, slowly: following a target is no flick");
            Assert.IsNull(Turn(60, 0, 1), "a long steady turn of 60 degrees per second");
            Assert.IsNull(Turn(over, over, 0.05f), "a diagonal picks nothing");

            var flick = new HeavyFlick();
            for (int i = 0; i < 3; i++) flick.Add(i * Frame, -over / 3, 0);
            for (int i = 3; i < 6; i++) flick.Add(i * Frame, over / 3, 0); // back onto the target
            Assert.AreEqual(HeavyArc.Left, flick.Chosen, "the turn back does not undo the flick");
            flick.Reset();
            Assert.IsNull(flick.Chosen);

            var sword = new Loadout(Sword);
            var mace = new Loadout(Find(WeaponFamily.Mace, w => w.Type == WeaponType.GreatHammer));
            Assert.AreEqual(HeavyArc.Right, CombatRules.HeavyArcFor(sword, null), "no flick: the weapon's own arc");
            Assert.AreEqual(HeavyArc.Left, CombatRules.HeavyArcFor(sword, HeavyArc.Left));
            Assert.AreEqual(HeavyArc.Overhead, CombatRules.HeavyArcFor(mace, null));
            Assert.AreEqual(HeavyArc.Right, CombatRules.HeavyArcFor(mace, HeavyArc.Right), "a hammer can swing sideways too");
            Assert.AreEqual(HeavyArc.Thrust, CombatRules.HeavyArcFor(new Loadout(Dagger), HeavyArc.Left), "a thrust keeps thrusting");
            Assert.AreEqual(HeavyArc.Thrust, CombatRules.HeavyArcFor(new Loadout(Find(WeaponFamily.Bow, w => true)), HeavyArc.Left), "a shot flies straight");
        }

        [Test]
        public void VerticalFlickHasALowerThresholdThanHorizontal()
        {
            const float Frame = 1 / 60f;
            HeavyArc? Turn(float degreesX, float degreesY, float seconds)
            {
                var f = new HeavyFlick();
                int frames = Math.Max(1, (int)Math.Round(seconds / Frame));
                for (int i = 0; i < frames; i++) f.Add(i * Frame, degreesX / frames, degreesY / frames);
                return f.Chosen;
            }
            Assert.AreEqual(HeavyArc.Overhead, Turn(1f, 9f, 0.05f), "9 degrees vertically picks overhead");
            Assert.IsNull(Turn(9f, 0f, 0.05f), "9 degrees horizontally picks nothing");
        }

        // A launch follows the swing: from the left it goes to the striker's right, from the right to the left, a thrust straight.
        [Test]
        public void TheChosenSideDecidesWhereALaunchGoes()
        {
            var (lr, lf) = CombatRules.ThrowDirection(HeavyArc.Left);
            var (rr, rf) = CombatRules.ThrowDirection(HeavyArc.Right);
            var (tr, tf) = CombatRules.ThrowDirection(HeavyArc.Thrust);
            Assert.Greater(lr, 0, "from the left: thrown to the right");
            Assert.Less(rr, 0, "from the right: thrown to the left");
            Assert.AreEqual(CombatTuning.SideSwingForward, lf, 1e-4);
            Assert.AreEqual(CombatTuning.SideSwingForward, rf, 1e-4);
            Assert.AreEqual((0f, 1f), (tr, tf));
            float launch = CombatTuning.ShoveLaunchRatio + 0.5f;
            Assert.IsTrue(CombatRules.KnockOf(launch, HeavyArc.Left, 45).Flies);
            Assert.IsFalse(CombatRules.KnockOf(launch, HeavyArc.Overhead, 45).Flies, "overhead still slams into the floor");
        }

        // What does not push pierces: dagger, rapier, spear, bow and crossbow; the one behind takes less, and a light bleed.
        [Test]
        public void PiercingHeaviesReachTheOneBehindAndBleedLightly()
        {
            foreach (var f in new[] { WeaponFamily.Dagger, WeaponFamily.Rapier, WeaponFamily.Spear, WeaponFamily.Bow, WeaponFamily.Crossbow })
                Assert.IsTrue(CombatRules.Pierces(new Loadout(Find(f, w => true))), $"{f}");
            Assert.IsFalse(CombatRules.Pierces(new Loadout(Sword)));
            Assert.IsFalse(CombatRules.Pierces(new Loadout(Find(WeaponFamily.Mace, w => true))));
            var b = CombatRules.Heavy(new Loadout(Dagger), 3);
            var second = CombatRules.Pierced(b);
            Assert.AreEqual(b.Damage * CombatTuning.PierceSecondFactor, second.Damage, 1e-4);
            Assert.Less(second.Damage, b.Damage);
            Assert.IsTrue(second.Heavy);

            var s = new StatusSet();
            s.Apply(Status.Bleed, CombatTuning.LightBleedShare);
            Assert.AreEqual(CombatTuning.BleedTime * CombatTuning.LightBleedShare, s.Remaining(Status.Bleed), 1e-4, "a light bleed is short");
            Assert.Less(s.Remaining(Status.Bleed), CombatTuning.BleedTime);
            var full = new StatusSet();
            full.Apply(Status.Bleed);
            full.Apply(Status.Bleed, CombatTuning.LightBleedShare);
            Assert.AreEqual(CombatTuning.BleedTime, full.Remaining(Status.Bleed), 1e-4, "a light bleed never cuts a full one short");
        }

        // A heavy from a side is met by a guard turned to it: from the wrong side it still blocks, for more vigor, and is never
        // parried. Basic blows and thrusts ignore sides.
        [Test]
        public void AGuardMustTurnToAHeavysSide()
        {
            Assert.AreEqual(HeavyArc.Thrust, CombatRules.GuardSide(0, 0));
            Assert.AreEqual(HeavyArc.Left, CombatRules.GuardSide(CombatTuning.GuardTurnAngle + 1, 0), "turned right: meets a blow from the attacker's left");
            Assert.AreEqual(HeavyArc.Right, CombatRules.GuardSide(-CombatTuning.GuardTurnAngle - 1, 0));
            Assert.AreEqual(HeavyArc.Overhead, CombatRules.GuardSide(5, CombatTuning.GuardTurnAngle + 5));
            Assert.IsTrue(CombatRules.GuardMeets(HeavyArc.Thrust, HeavyArc.Right), "a thrust is met from any side");
            Assert.IsFalse(CombatRules.GuardMeets(HeavyArc.Left, HeavyArc.Thrust));
            Assert.IsTrue(CombatRules.GuardMeets(HeavyArc.Left, HeavyArc.Left));

            var l = new Loadout(Sword, Shield);
            float Spent(bool heavy, bool faces)
            {
                var v = new Vigor(100);
                var r = CombatRules.Defend(10, false, false, heavy, false, true, true, 1, false, l.Guard, v, 0, out _, 1, faces);
                Assert.AreEqual(DefenceResult.Blocked, r, "it still blocks");
                return 100 - v.Current;
            }
            Assert.AreEqual(Spent(true, true) * CombatTuning.MisorientedGuardVigorFactor, Spent(true, false), 1e-3, "the wrong side costs more");
            Assert.AreEqual(Spent(false, true), Spent(false, false), 1e-4, "a basic blow ignores sides");

            float late = CombatTuning.ParryWindow * 0.5f;
            Assert.AreEqual(DefenceResult.Parried, CombatRules.Defend(10, false, false, true, false, true, true, late, true, l.Guard, new Vigor(100), 0, out _, 1, true));
            Assert.AreEqual(DefenceResult.Blocked, CombatRules.Defend(10, false, false, true, false, true, true, late, true, l.Guard, new Vigor(100), 0, out _, 1, false),
                "a parry needs the right side");
            // From the wrong side, a guard runs dry sooner and breaks as at zero vigor.
            Assert.AreEqual(DefenceResult.GuardBroken, CombatRules.Defend(10, false, false, true, false, true, true, 1, false, l.Guard, new Vigor(12), 0, out _, 1, false));
        }

        // Every enemy heavy has a side to read: the club and the chief swing from both sides and from above; body blows come from the front.
        [Test]
        public void EnemyHeaviesHaveASide()
        {
            var club = EnemyCatalog.GoblinCombos(GoblinWeapon.Club)[0];
            Assert.AreEqual(HeavyArc.Overhead, club[0].Arc);
            Assert.AreEqual(HeavyArc.Right, club[1].Arc);
            var slams = EnemyGenerator.Chief(1).Combos[1];
            Assert.AreEqual(HeavyArc.Right, slams[0].Arc);
            Assert.AreEqual(HeavyArc.Left, slams[1].Arc);
            Assert.AreEqual(HeavyArc.Thrust, Plain(Species.Slime).Combos[0][0].Arc, "the hop is frontal");
            Assert.AreEqual(HeavyArc.Thrust, Plain(Species.Wolf).Combos[0][0].Arc, "the lunge is frontal");
            Assert.AreEqual(HeavyArc.Thrust, EnemyCatalog.GoblinCombos(GoblinWeapon.Spear)[1][0].Arc, "a thrust");
        }

        // A launch flies an arc; a wall met on the way hurts by the speed left, so early is worse than late.
        [Test]
        public void AFlightArcsAndAWallHurtsByTheSpeedLeft()
        {
            var k = CombatRules.KnockOf(2.5f, HeavyArc.Thrust, 45);
            Assert.AreEqual((0f, 0f), CombatRules.FlightAt(k, 0));
            var (end, endUp) = CombatRules.FlightAt(k, k.Airtime);
            Assert.AreEqual(k.Distance, end, 1e-4);
            Assert.AreEqual(0, endUp, 1e-4);
            Assert.AreEqual(k.Height, CombatRules.FlightAt(k, k.Airtime / 2).up, 1e-4);
            float early = CombatRules.FlightSpeed(k, k.Airtime * 0.1f), late = CombatRules.FlightSpeed(k, k.Airtime * 0.9f);
            Assert.Greater(early, late);
            Assert.Greater(CombatRules.ImpactDamage(early), CombatRules.ImpactDamage(late));
            Assert.AreEqual(early * CombatTuning.WallImpactDamagePerMps, CombatRules.ImpactDamage(early), 1e-4);
            Assert.AreEqual(0, CombatRules.FlightSpeed(k, k.Airtime), 1e-4);
        }

        // Heavy bodies are slow to get up.
        [Test]
        public void GettingUpTakesLongerTheHeavierTheBody()
        {
            var goblin = Plain(Species.Goblin);
            var chief = EnemyGenerator.Chief(1);
            Assert.AreEqual(CombatTuning.GetUpBase + goblin.Weight * CombatTuning.GetUpPerKg, CombatRules.GetUpTime(goblin.Weight), 1e-4);
            Assert.Greater(CombatRules.GetUpTime(chief.Weight), CombatRules.GetUpTime(goblin.Weight) + 1);
            Assert.AreEqual(CombatRules.GetUpTime(chief.Weight), CombatRules.KnockOf(5, HeavyArc.Right, chief.Weight).GetUp, 1e-4);
        }

        // The contest works the other way too: an enemy's heavy or knockback blow against the player's body and gear.
        [Test]
        public void EnemyBlowsShoveThePlayerByWeight()
        {
            var knight = new Loadout(Sword, Shield);
            var light = new Loadout(Sword, Dagger);
            var slime = Plain(Species.Slime);
            var bigSlime = new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Brutish };
            var hop = slime.Combos[0][0];
            Assert.IsTrue(hop.Body && CombatRules.Shoves(hop));
            Assert.Greater(CombatRules.EnemyPush(bigSlime, hop), CombatRules.EnemyPush(slime, hop), "a heavier body shoves harder");
            Assert.AreEqual(ShoveResult.Stagger, CombatRules.KnockOnPlayer(slime, hop, light).Result);
            Assert.AreEqual(ShoveResult.Pushed, CombatRules.KnockOnPlayer(bigSlime, hop, light).Result, "a big slime throws you back");
            Assert.Less(CombatRules.KnockOnPlayer(bigSlime, hop, knight).Result, ShoveResult.Pushed, "not a knight in plate");
            // No light enemy launches a heavy player; the chief's charge launches anyone.
            foreach (var s in new[] { Species.Slime, Species.Goblin, Species.Wolf })
                foreach (var w in new[] { GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers })
                    foreach (var t in new[] { EnemyTrait.None, EnemyTrait.Brutish })
                    {
                        var e = new EnemySpec { Species = s, Trait = t, Weapon = s == Species.Goblin ? w : GoblinWeapon.None };
                        foreach (var c in e.Combos) foreach (var a in c)
                            if (CombatRules.Shoves(a)) Assert.Less(CombatRules.KnockOnPlayer(e, a, knight).Result, ShoveResult.Launched, $"{s} {t} {a.Id}");
                    }
            var chief = EnemyGenerator.Chief(1);
            var charge = CombatRules.KnockOnPlayer(chief, EnemyCatalog.ShieldCharge, knight);
            Assert.AreEqual(ShoveResult.Launched, charge.Result);
            Assert.IsTrue(charge.Flies && charge.Down);
            Assert.AreEqual(CombatRules.GetUpTime(CombatRules.PlayerKg(knight)), charge.GetUp, 1e-4, "getting up by the player's weight");
            Assert.Greater(CombatRules.KnockOnPlayer(chief, EnemyCatalog.ShieldCharge, light).Distance, charge.Distance, "lighter flies further");
            Assert.IsFalse(CombatRules.Shoves(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow }.Combos[0][0]), "a shot never shoves");
        }

        // A bow or crossbow takes both hands: no guard, so no parry. A magic focus and every melee loadout still guard.
        [Test]
        public void RangedWeaponsCannotGuard()
        {
            Assert.IsFalse(new Loadout(Find(WeaponFamily.Bow, w => true)).CanGuard);
            Assert.IsFalse(new Loadout(Find(WeaponFamily.Crossbow, w => true)).CanGuard);
            Assert.IsFalse(new Loadout(Find(WeaponFamily.RepeatingCrossbow, w => true)).CanGuard);
            // Focuses aim with the right button instead of guarding (author, 2026-12-14); with a shield they guard.
            Assert.IsFalse(new Loadout(Find(WeaponFamily.Staff, w => true)).CanGuard);
            Assert.IsFalse(new Loadout(Find(WeaponFamily.Wand, w => true)).CanGuard);
            Assert.IsTrue(new Loadout(Find(WeaponFamily.Wand, w => true), Shield).CanGuard);
            Assert.IsTrue(new Loadout(Sword, Shield).CanGuard);
            Assert.IsTrue(new Loadout(Greatsword).CanGuard);
        }

        [Test]
        public void AHeavierLoadoutStepsShorterSlowerAndDearer()
        {
            var heavy = new Loadout(Greatsword, null, Armour.Plate);
            var light = new Loadout(Dagger);
            Assert.AreEqual(WeightClass.Heavy, heavy.WeightClass);
            Assert.AreEqual(WeightClass.Light, light.WeightClass);
            Assert.Less(CombatRules.DodgeDistance(heavy), CombatRules.DodgeDistance(light));
            Assert.Greater(CombatRules.DodgeTime(heavy), CombatRules.DodgeTime(light));
            Assert.Greater(CombatRules.DodgeVigor(heavy), CombatRules.DodgeVigor(light));
            var mixed = new Loadout(Sword, null, Armour.Leather, 0, 12f);
            Assert.AreEqual(12f + mixed.MainProfile.Weight, mixed.Weight, 1e-4, "the pieces' own kg, not a whole set's");
            Assert.AreEqual(CombatTuning.DodgeVigor * (CombatTuning.DodgeVigorBase + CombatTuning.DodgeVigorPerKg * mixed.Weight), CombatRules.DodgeVigor(mixed), 1e-4, "kilo by kilo");
            Assert.Less(CombatRules.DodgeVigor(light), CombatRules.DodgeVigor(mixed));
            Assert.Less(CombatRules.DodgeVigor(mixed), CombatRules.DodgeVigor(heavy));
            Assert.Less(CombatRules.SprintVigor(5), CombatRules.SprintVigor(20));
            var strong = StatBlock.Reference();
            strong.Set(Stat.Strength, StatTuning.ReferenceStat + 20);
            Assert.AreEqual(10f, StatRules.FeltKg(StatBlock.Reference(), 10f), 1e-4);
            Assert.AreEqual(8f, StatRules.FeltKg(strong, 10f), 1e-4, "Strength carries part of it");
            strong.Set(Stat.Strength, 99);
            Assert.AreEqual(7f, StatRules.FeltKg(strong, 10f), 1e-4, "up to StrengthReliefMax");
            var look = new CharacterLook();
            Assert.AreEqual(CombatTuning.PlayerBodyKg, CombatRules.BodyKg(look), 1e-4);
            look.Set("height", 100);
            look.Set("weight", 100);
            Assert.AreEqual(100f, CombatRules.BodyKg(look), 1e-4);
            Assert.AreEqual(100f + heavy.Weight, CombatRules.PlayerKg(heavy, CombatRules.BodyKg(look)), 1e-4, "a shove meets all of it");
        }

        [Test]
        public void ATimelyBlockParriesALateOneBlocksAndOpenOneIsHit()
        {
            var shield = new Loadout(Sword, Shield);
            var v = new Vigor(100);
            Assert.AreEqual(DefenceResult.Hit, Defend(10, false, 0, false, shield, v, out float taken));
            Assert.AreEqual(10, taken);
            Assert.AreEqual(DefenceResult.Parried, Defend(10, true, CombatTuning.ParryWindow * 0.5f, true, shield, v, out taken));
            Assert.AreEqual(0, taken);
            Assert.AreEqual(100, v.Current, "a parry costs nothing");
            Assert.AreEqual(DefenceResult.Blocked, Defend(10, true, CombatTuning.ParryWindow * 0.5f, false, shield, v, out taken), "spamming the guard does not parry");
            Assert.AreEqual(DefenceResult.Blocked, Defend(10, true, CombatTuning.ParryWindow + 0.05f, true, shield, v, out taken));
            Assert.AreEqual(0, taken, "a shield stops it all");
            Assert.AreEqual(100 - 2 * 10 * CombatTuning.ShieldVigorPerDamage, v.Current, 1e-3);

            var weapon = new Loadout(Greatsword);
            var w = new Vigor(100);
            Assert.AreEqual(DefenceResult.Blocked, Defend(20, true, 1, false, weapon, w, out taken));
            Assert.AreEqual(20 * (1 - CombatTuning.TwoHandedReduction), taken, 1e-3, "a weapon's guard lets some through");
            Assert.Less(w.Current, 100);
        }

        [Test]
        public void UnblockableBehindProjectileAndEmptyVigorRules()
        {
            var l = new Loadout(Sword, Shield);
            Assert.AreEqual(DefenceResult.Hit, Defend(30, true, 1, false, l, new Vigor(100), out float taken, unblockable: true));
            Assert.AreEqual(30, taken);
            Assert.AreEqual(DefenceResult.Hit, Defend(10, true, 1, false, l, new Vigor(100), out taken, front: false));
            Assert.AreEqual(DefenceResult.Blocked, Defend(10, true, 0.01f, true, l, new Vigor(100), out taken, projectile: true), "arrows are blocked, not parried");
            var tired = new Vigor(100);
            tired.Spend(95, 0);
            Assert.AreEqual(DefenceResult.GuardBroken, Defend(20, true, 1, false, l, tired, out taken));
            Assert.Greater(taken, 0);
            Assert.Less(taken, 20);
            Assert.AreEqual(0, tired.Current);
            var a = new Vigor(100);
            var b = new Vigor(100);
            Defend(10, true, 1, false, l, a, out _);
            Defend(10, true, 1, false, l, b, out _, crush: true);
            Assert.AreEqual(100 - (100 - a.Current) * CombatTuning.GuardCrushVigorFactor, b.Current, 1e-3, "a crushing blow costs double to block");
        }

        [Test]
        public void DamageKindsArmourBackstabsGuardsAndElements()
        {
            var blow = new Blow(10, DamageKind.Pierce, Element.None, 0, 1, false, 0);
            Assert.AreEqual(10 * CombatTuning.SlimePierce, CombatRules.DamageTo(Plain(Species.Slime), blow, false, false, false).Damage, 1e-4);
            var blunt = new Blow(10, DamageKind.Blunt, Element.None, 0, 1, false, 0);
            Assert.AreEqual(10 * CombatTuning.SlimeBlunt, CombatRules.DamageTo(Plain(Species.Slime), blunt, false, false, false).Damage, 1e-4);
            Assert.AreEqual(10, CombatRules.DamageTo(Plain(Species.Wolf), blunt, false, false, false).Damage, 1e-4);

            var armoured = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Armoured };
            var slash = new Blow(10, DamageKind.Slash, Element.None, 0, 1, false, 0);
            var front = CombatRules.DamageTo(armoured, slash, false, false, false);
            Assert.IsTrue(front.Deflected);
            float plate = 1 - armoured.Reduction(false); // its plate's DEF is on every physical blow; the front deflection on top
            Assert.AreEqual(10 * CombatTuning.ArmouredSlash * plate * CombatTuning.ArmourFrontFactor, front.Damage, 1e-4);
            Assert.AreEqual(10 * CombatTuning.ArmouredSlash * plate * CombatTuning.BackstabMultiplier, CombatRules.DamageTo(armoured, slash, true, false, false).Damage, 1e-4);
            Assert.AreEqual(10 * CombatTuning.ArmouredSlash * plate, CombatRules.DamageTo(armoured, slash, false, true, false).Damage, 1e-4, "staggered: the front deflection does not help");
            var heavy = new Blow(10, DamageKind.Slash, Element.None, 0, 1, true, 0);
            Assert.IsFalse(CombatRules.DamageTo(armoured, heavy, false, false, false).Deflected);

            var goblin = Plain(Species.Goblin);
            var guarded = CombatRules.DamageTo(goblin, slash, false, false, true);
            Assert.AreEqual(10 * CombatTuning.EnemyGuardFactor, guarded.Damage, 1e-4);
            Assert.IsTrue(CombatRules.DamageTo(goblin, heavy, false, false, true).GuardBroken);
            Assert.AreEqual(10 * CombatTuning.BackstabMultiplier, CombatRules.DamageTo(goblin, slash, true, false, true).Damage, 1e-4, "a guard does not cover the back");

            var fire = new Blow(10, DamageKind.Slash, Element.Fire, 0.4f, 1, false, 0);
            // The resistance table gives the old fixed factors: half against its own element, half more against its opposite.
            Assert.AreEqual(10 + 4 * 0.5f, CombatRules.DamageTo(new EnemySpec { Species = Species.Wolf, Element = Element.Fire }, fire, false, false, false).Damage, 1e-4);
            Assert.AreEqual(10 + 4 * 1.5f, CombatRules.DamageTo(new EnemySpec { Species = Species.Wolf, Element = Element.Ice }, fire, false, false, false).Damage, 1e-4);
            Assert.AreEqual(Element.Nature, CombatRules.Opposite(Element.Lightning));
        }

        // Only the chief carries a shield: a shot from its front stops there unless it is open; flank, back, melee or open, it lands.
        [Test]
        public void AShieldFacingAShotStopsItUnlessOpen()
        {
            var chief = new EnemySpec { Species = Species.HobgoblinChief };
            Assert.IsTrue(CombatRules.ShieldStopsShot(chief, true, 0, false));
            Assert.IsTrue(CombatRules.ShieldStopsShot(chief, true, CombatTuning.ShieldCoverAngle, false));
            Assert.IsFalse(CombatRules.ShieldStopsShot(chief, true, CombatTuning.ShieldCoverAngle + 1, false), "from the flank");
            Assert.IsFalse(CombatRules.ShieldStopsShot(chief, true, 170, false), "from behind");
            Assert.IsFalse(CombatRules.ShieldStopsShot(chief, true, 0, true), "mid-attack or staggered");
            Assert.IsFalse(CombatRules.ShieldStopsShot(chief, false, 0, false), "melee goes through DamageTo");
            foreach (var w in new[] { GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers, GoblinWeapon.Bow })
                Assert.IsFalse(CombatRules.ShieldStopsShot(new EnemySpec { Species = Species.Goblin, Weapon = w, Trait = EnemyTrait.Armoured }, true, 0, false), $"{w}: no shield");
            Assert.IsFalse(CombatRules.ShieldStopsShot(Plain(Species.Wolf), true, 0, false));
        }

        [Test]
        public void PoiseBreaksIntoAStaggerAndRecoversAfterAPause()
        {
            var p = new Poise(20);
            Assert.IsFalse(p.Hit(12, 0));
            Assert.IsTrue(p.Hit(12, 1), "24 over 20 within the delay");
            Assert.AreEqual(0, p.Taken);
            Assert.IsFalse(p.Hit(12, 2));
            Assert.IsFalse(p.Hit(12, 2 + CombatTuning.PoiseRecoverDelay + 0.1), "whole again after the pause");
        }

        [Test]
        public void StatusesTickExpireAndStack()
        {
            var s = new StatusSet();
            s.Apply(Status.Burn);
            float burn = 0;
            for (int i = 0; i < 100; i++) burn += s.Tick(0.05f, false);
            Assert.AreEqual(CombatTuning.BurnPerSecond * CombatTuning.BurnTime, burn, 1e-3);
            Assert.IsFalse(s.Has(Status.Burn));

            s.Apply(Status.Poison);
            s.Apply(Status.Poison);
            s.Apply(Status.Poison);
            s.Apply(Status.Poison);
            Assert.AreEqual(CombatTuning.PoisonMaxStacks, s.Stacks(Status.Poison));
            Assert.AreEqual(CombatTuning.PoisonPerSecondPerStack * 3, s.Tick(1, false), 1e-4);
            s.Clear();

            s.Apply(Status.Bleed);
            Assert.AreEqual(0, s.Tick(1, false), "a bleed only hurts while moving or attacking");
            Assert.AreEqual(CombatTuning.BleedPerSecond, s.Tick(1, true), 1e-4);

            s.Apply(Status.Chill);
            Assert.AreEqual(CombatTuning.ChillSlow, s.SpeedFactor);
            s.Apply(Status.Shock);
            Assert.IsTrue(s.Stunned);
            s.Tick(CombatTuning.ShockTime + 0.01f, false);
            Assert.IsFalse(s.Stunned);
            Assert.IsTrue(s.Has(Status.Chill));
            s.Tick(CombatTuning.ChillTime, false);
            Assert.AreEqual(1, s.SpeedFactor);
            Assert.IsFalse(s.Any);
        }

        [Test]
        public void LoadoutRefusesWhatCannotBeHeldTogether()
        {
            Assert.Throws<ArgumentException>(() => new Loadout(Greatsword, Dagger));
            Assert.Throws<ArgumentException>(() => new Loadout(Shield));
            Assert.IsTrue(new Loadout(Find(WeaponFamily.Bow, w => true)).IsRanged);
        }

        // ---------- Repeating crossbow, grimoire, orb ----------

        static Weapon Plain(WeaponFamily f) => Find(f, w => w.Effects.Count == 0);

        [Test]
        public void ARepeatingCrossbowShootsLightBoltsFastFromAMagazine()
        {
            var repeater = new Loadout(Plain(WeaponFamily.RepeatingCrossbow));
            var crossbow = new Loadout(Find(WeaponFamily.Crossbow, w => w.Type == WeaponType.Crossbow && w.Effects.Count == 0));
            Assert.IsTrue(repeater.IsRanged);
            Assert.IsFalse(repeater.IsTwoHanded, "two hands, but it shoots: a ranged guard");
            Assert.Less(CombatRules.SwingTime(repeater), CombatRules.SwingTime(crossbow) / 2, "more than twice the rate of fire");
            var bolt = CombatRules.Light(repeater, 0);
            Assert.AreEqual(repeater.MainProfile.Damage * repeater.Main.Traits.Power, bolt.Damage, 1e-4);
            Assert.Less(bolt.Damage, repeater.MainProfile.Damage * 0.6f, "a light bolt");
            Assert.Less(bolt.Reach, CombatRules.Light(crossbow, 0).Reach);
            Assert.AreEqual(CombatTuning.BoltVigor, CombatRules.LightVigorCost(repeater), "a magazine bolt costs BoltVigor");
            Assert.AreEqual(CombatTuning.ArrowVigor, CombatRules.LightVigorCost(crossbow));

            var m = new Magazine(repeater.MainProfile.Magazine, repeater.MainProfile.Reload);
            for (int i = 0; i < m.Size; i++) Assert.IsTrue(m.Fire(), $"bolt {i + 1}");
            Assert.AreEqual(0, m.Loaded);
            Assert.IsTrue(m.Reloading, "the last bolt starts the reload");
            Assert.IsFalse(m.Fire(), "nothing while it reloads");
            Assert.IsFalse(m.Tick(m.ReloadTime * 0.5f));
            Assert.IsFalse(m.Ready);
            Assert.IsTrue(m.Tick(m.ReloadTime * 0.5f + 0.01f), "reload over");
            Assert.AreEqual((m.Size, false), (m.Loaded, m.Reloading));
            m.Fire();
            m.Refill();
            Assert.AreEqual(m.Size, m.Loaded);
        }

        [Test]
        public void AnOrbStrengthensTheMainHandsSpellsAndRecoveryButNeverAttacks()
        {
            var wand = Plain(WeaponFamily.Wand);
            var orb = Plain(WeaponFamily.Orb);
            var alone = new Loadout(wand);
            var focused = new Loadout(wand, orb);
            Assert.IsFalse(focused.IsDual, "an orb does not swing");
            Assert.AreEqual(new[] { 0, 0, 0 }, new[] { focused.HandFor(0), focused.HandFor(1), focused.HandFor(2) });
            float boost = WeaponProfile.Of(orb).Damage * orb.Traits.FocusBoost;
            Assert.AreEqual(boost, focused.SpellBoost, 1e-4);
            Assert.Greater(boost, 0);
            Assert.AreEqual(alone.MainDamage + boost * CombatTuning.MagicBasicFactor, focused.MainDamage, 1e-4, "the boost is weakened like the rest of a focus's own attack");
            for (int step = 0; step < 3; step++)
                Assert.AreEqual(focused.MainDamage * CombatTuning.ComboMultiplier[step], CombatRules.Light(focused, step).Damage, 1e-4);
            Assert.AreEqual(focused.MainDamage * CombatTuning.ChargeMultiplier[2], CombatRules.Heavy(focused, 3).Damage, 1e-4);
            Assert.AreEqual(alone.Speed, focused.Speed);
            Assert.AreEqual(1, alone.RecoveryFactor);
            Assert.AreEqual(1 + orb.Traits.Recovery, focused.RecoveryFactor, 1e-5);

            // Recovery comes back faster with it.
            var slow = new Vigor(100);
            var fast = new Vigor(100);
            slow.Spend(60, 0);
            fast.Spend(60, 0);
            slow.Tick(0.5f, 5, false, alone.RecoveryFactor);
            fast.Tick(0.5f, 5, false, focused.RecoveryFactor);
            Assert.AreEqual(CombatTuning.VigorRegen * 0.5f * focused.RecoveryFactor, fast.Current - 40, 1e-3);
            Assert.Greater(fast.Current, slow.Current);

            // A blade in the main hand casts nothing: the orb only quickens recovery.
            var dagger = new Loadout(Dagger, orb);
            Assert.AreEqual(0, dagger.SpellBoost);
            Assert.AreEqual(WeaponProfile.Of(dagger.Main).Damage, CombatRules.Light(dagger, 0).Damage, 1e-4);
            Assert.Greater(dagger.RecoveryFactor, 1);
            // A shield or a skull in the off hand changes nothing of the main hand's blows, as before.
            Assert.AreEqual(0, new Loadout(Sword, Shield).SpellBoost);
            Assert.AreEqual(1, new Loadout(Sword, Shield).RecoveryFactor);
        }

        [Test]
        public void AGrimoireCastsSlowHeavySpellsThatBurst()
        {
            var wand = new Loadout(Plain(WeaponFamily.Wand));
            var grimoire = new Loadout(Plain(WeaponFamily.Grimoire));
            Assert.IsTrue(grimoire.IsRanged);
            Assert.Greater(CombatRules.SwingTime(grimoire), CombatRules.SwingTime(wand), "slower");
            var spell = CombatRules.Light(grimoire, 0);
            Assert.AreEqual(grimoire.MainProfile.Damage * grimoire.Main.Traits.Power * CombatTuning.MagicBasicFactor, spell.Damage, 1e-4, "a focus's own attack is weak");
            Assert.AreEqual(grimoire.Main.Traits.Area, spell.Area);
            Assert.AreEqual(grimoire.Main.Traits.Area, CombatRules.Heavy(grimoire, 2).Area);
            Assert.AreEqual(0, CombatRules.Light(wand, 0).Area);
            Assert.AreEqual(spell.Damage * CombatTuning.AreaShare, spell.Splash.Damage, 1e-4);
            Assert.AreEqual(0, spell.Splash.Area, "a splash does not burst again");
            // Two hands' worth of focus: a wand with a grimoire in the off hand casts as the wand (the book is not swung).
            var both = new Loadout(wand.Main, grimoire.Main);
            Assert.IsFalse(both.IsDual);
            Assert.AreEqual(wand.MainDamage, CombatRules.Light(both, 0).Damage, 1e-4);
        }

        // ---------- Ranged and magic resources ----------

        [Test]
        public void ArrowsCostStaminaAndASingleShotReloadsLonger()
        {
            var bow = new Loadout(Find(WeaponFamily.Bow, w => w.Effects.Count == 0));
            Assert.AreEqual(CombatTuning.ArrowVigor, CombatRules.LightVigorCost(bow));
            Assert.AreEqual(CombatTuning.ArrowVigor, CombatRules.HeavyVigorCost(bow, 3));
            Assert.AreEqual(0, CombatRules.HeavyManaCost(bow, 3), "a bow has no mana to spend");
            Assert.AreEqual(CombatTuning.LightSwingTime / bow.Speed * CombatTuning.RangedShotTimeFactor, CombatRules.SwingTime(bow), 1e-5);
            Assert.AreEqual(CombatTuning.HeavySwingTime / bow.Speed * CombatTuning.RangedShotTimeFactor, CombatRules.HeavyTime(bow), 1e-5);
            var repeater = new Loadout(Plain(WeaponFamily.RepeatingCrossbow));
            Assert.AreEqual(CombatTuning.BoltVigor, CombatRules.LightVigorCost(repeater));
            Assert.AreEqual(CombatTuning.LightSwingTime / repeater.Speed, CombatRules.SwingTime(repeater), 1e-5, "a magazine pays with its own reload");
            // Melee still pays stamina.
            Assert.AreEqual(CombatTuning.LightVigor, CombatRules.LightVigorCost(new Loadout(Sword, Shield)), 1e-4);
        }

        // The player draws a bow or single-shot crossbow before each arrow: 2 s at speed 1, quicker the faster, never under 0.75 s.
        [Test]
        public void ABowIsDrawnFasterWithSpeedDownToAFloor()
        {
            Assert.AreEqual(2f, CombatRules.DrawTime(1), 1e-5);
            Assert.AreEqual(2f / 1.25f, CombatRules.DrawTime(1.25f), 1e-5);
            Assert.Greater(CombatRules.DrawTime(0.8f), CombatRules.DrawTime(1), "a slow weapon draws slower");
            Assert.AreEqual(CombatTuning.DrawFloor, CombatRules.DrawTime(10), 1e-5);
            Assert.AreEqual(0.75f, CombatTuning.DrawFloor, 1e-5);
            Assert.IsTrue(new Loadout(Find(WeaponFamily.Bow, w => true)).Draws);
            Assert.IsFalse(new Loadout(Find(WeaponFamily.Crossbow, w => true)).Draws, "a crossbow loads after the shot (2026-11-28)");
            Assert.IsFalse(new Loadout(Plain(WeaponFamily.RepeatingCrossbow)).Draws, "a magazine is not drawn");
            Assert.IsFalse(new Loadout(Sword, Shield).Draws);
        }

        [Test]
        public void AFocusSpendsManaOnlyOnItsChargedSpellAndItsBasicAttackIsWeak()
        {
            var wand = new Loadout(Plain(WeaponFamily.Wand));
            Assert.IsTrue(wand.IsMagic);
            Assert.IsFalse(new Loadout(Find(WeaponFamily.Bow, w => true)).IsMagic);
            Assert.IsFalse(new Loadout(Dagger, Plain(WeaponFamily.Orb)).IsMagic, "an orb with a blade casts nothing");
            Assert.AreEqual(0, CombatRules.LightVigorCost(wand));
            Assert.AreEqual(0, CombatRules.HeavyVigorCost(wand, 3));
            Assert.AreEqual(CombatTuning.HeavyVigor, CombatRules.HeavyManaCost(wand, 1), 1e-4);
            Assert.Greater(CombatRules.HeavyManaCost(wand, 3), CombatRules.HeavyManaCost(wand, 1));
            Assert.AreEqual(CombatTuning.LightSwingTime / wand.Speed, CombatRules.SwingTime(wand), 1e-5, "a focus is not slowed like a bow");
            Assert.AreEqual(wand.MainProfile.Damage * CombatTuning.MagicBasicFactor, CombatRules.Light(wand, 0).Damage, 1e-4);
        }

        [Test]
        public void WandOrbAndGrimoireEachBringTheirOwnEdge()
        {
            // Wand: the fastest basic attack of any focus.
            float wandSpeed = WeaponTraits.Of(WeaponType.Wand).Speed;
            foreach (var t in new[] { WeaponType.Staff, WeaponType.Crook, WeaponType.Totem, WeaponType.Sceptre, WeaponType.Grimoire })
                Assert.Greater(wandSpeed, WeaponTraits.Of(t).Speed, t.ToString());
            // Orb: skills cast faster.
            var wand = Plain(WeaponFamily.Wand);
            var orb = Plain(WeaponFamily.Orb);
            Assert.AreEqual(2 * CombatTuning.OrbCastFactor, CombatRules.CastTime(new Loadout(wand, orb), 2), 1e-5);
            Assert.AreEqual(2, CombatRules.CastTime(new Loadout(wand), 2), 1e-5);
            // Grimoire: skills cost less mana, the charged spell too.
            var grimoire = new Loadout(Plain(WeaponFamily.Grimoire), orb);
            Assert.AreEqual(30 * CombatTuning.GrimoireManaFactor, CombatRules.SkillManaCost(grimoire, 30), 1e-4);
            Assert.AreEqual(30, CombatRules.SkillManaCost(new Loadout(wand, orb), 30), 1e-4);
            Assert.AreEqual(CombatRules.HeavyManaCost(new Loadout(wand), 2) * CombatTuning.GrimoireManaFactor, CombatRules.HeavyManaCost(grimoire, 2), 1e-4);
        }

        [Test]
        public void OrbShortensMagicSkillPrepAndFocusChargeAndStacksWithAgileTongue()
        {
            var wand = Plain(WeaponFamily.Wand);
            var orb = Plain(WeaponFamily.Orb);
            var wandOrb = new Loadout(wand, orb);
            var wandOnly = new Loadout(wand);
            var daggerOrb = new Loadout(Dagger, orb);

            var sorcBuild = new PassiveBuild();
            sorcBuild.SetClass(AdventurerClass.Sorcerer);
            for (int i = 0; i < 5; i++) Assert.IsTrue(sorcBuild.Raise(PassiveId.AgileTongue));
            var sorcPassives = new PassiveCombat(sorcBuild);

            var healBuild = new PassiveBuild();
            healBuild.SetClass(AdventurerClass.Healer);
            for (int i = 0; i < 5; i++) Assert.IsTrue(healBuild.Raise(PassiveId.BriefWord));
            var healPassives = new PassiveCombat(healBuild);

            var beam = System.Array.Find(SkillCatalog.Sorcerer, r => r.Id == "mana_beam");
            var circle = System.Array.Find(SkillCatalog.Healer, r => r.Id == "relief_circle");
            var ambush = System.Array.Find(SkillCatalog.Thief, r => r.Id == "ambush");

            // Skill preparation: passives (AgileTongue / BriefWord) × OrbCastFactor on magic skills only.
            float stackedPrep = CombatRules.SkillPrepFactor(wandOrb, beam, sorcPassives.SkillPrepFactorFor(beam));
            Assert.AreEqual(0.80f * CombatTuning.OrbCastFactor, stackedPrep, 1e-5f);
            Assert.AreEqual(0.4f + beam.Prep * stackedPrep, new SkillCast(beam, 1f, 0.4f, stackedPrep).FirstHit, 1e-5f);
            Assert.AreEqual(0.80f, CombatRules.SkillPrepFactor(wandOnly, beam, sorcPassives.SkillPrepFactorFor(beam)), 1e-5f);
            Assert.AreEqual(0.70f * CombatTuning.OrbCastFactor, CombatRules.SkillPrepFactor(wandOrb, circle, healPassives.SkillPrepFactorFor(circle)), 1e-5f);
            Assert.AreEqual(1f, CombatRules.SkillPrepFactor(daggerOrb, ambush, 1f), 1e-5f, "orb does not shorten melee skill prep");

            // Focus charged spell: base speed × AgileTongue.SpellChargeFactor × (1 / OrbCastFactor).
            float chargeSpeed = CombatRules.SpellChargeSpeed(wandOrb, 1f, sorcPassives.SpellChargeFactor);
            Assert.AreEqual(1.20f / CombatTuning.OrbCastFactor, chargeSpeed, 1e-5f);
            Assert.AreEqual(1f, CombatRules.ChargeProgress(CombatTuning.HoldThreshold + CombatTuning.ChargeTime * CombatTuning.OrbCastFactor / 1.20f, chargeSpeed), 1e-5f);
            Assert.AreEqual(1.20f, CombatRules.SpellChargeSpeed(wandOnly, 1f, sorcPassives.SpellChargeFactor), 1e-5f);
            Assert.AreEqual(1f, CombatRules.SpellChargeSpeed(daggerOrb, 1f, sorcPassives.SpellChargeFactor), 1e-5f, "non-magic loadout ignores spell charge speed");
        }

        [Test]
        public void GrimoireLowersMagicSkillManaCostAndStacksWithSereneSpring()
        {
            var grimoireOrb = new Loadout(Plain(WeaponFamily.Grimoire), Plain(WeaponFamily.Orb));
            var wandOrb = new Loadout(Plain(WeaponFamily.Wand), Plain(WeaponFamily.Orb));

            var healBuild = new PassiveBuild();
            healBuild.SetClass(AdventurerClass.Healer);
            for (int i = 0; i < 5; i++) Assert.IsTrue(healBuild.Raise(PassiveId.SereneSpring));
            var healPassives = new PassiveCombat(healBuild);

            var beam = System.Array.Find(SkillCatalog.Sorcerer, r => r.Id == "mana_beam");
            var circle = System.Array.Find(SkillCatalog.Healer, r => r.Id == "relief_circle");
            var slash = System.Array.Find(SkillCatalog.Warrior, r => r.Id == "wide_slash");

            float beamFactor = CombatRules.SkillCostFactor(grimoireOrb, beam, 1f);
            Assert.AreEqual(CombatTuning.GrimoireManaFactor, beamFactor, 1e-5f);
            var sorcBar = new SkillBar(SkillCatalog.Sorcerer);
            var vigor = new Vigor(100f);
            var mana = new Vigor(100f);
            Assert.AreEqual(SkillRefusal.None, sorcBar.Use(4, vigor, 0, mana, costFactor: beamFactor));
            Assert.AreEqual(100f - beam.Cost * CombatTuning.GrimoireManaFactor, mana.Current, 1e-4f);
            sorcBar.Refund(4, vigor, mana);
            Assert.AreEqual(100f, mana.Current, 1e-4f, "refund gives back exact discounted mana");

            float healFactor = CombatRules.SkillCostFactor(grimoireOrb, circle, healPassives.SkillCostFactor(circle));
            Assert.AreEqual(0.75f * CombatTuning.GrimoireManaFactor, healFactor, 1e-5f);
            var healBar = new SkillBar(SkillCatalog.Healer);
            Assert.AreEqual(SkillRefusal.None, healBar.Use(3, vigor, 0, mana, costFactor: healFactor));
            Assert.AreEqual(100f - circle.Cost * healFactor, mana.Current, 1e-4f);
            healBar.Refund(3, vigor, mana);
            Assert.AreEqual(100f, mana.Current, 1e-4f);

            Assert.AreEqual(0.75f, CombatRules.SkillCostFactor(wandOrb, circle, healPassives.SkillCostFactor(circle)), 1e-5f, "wand does not apply GrimoireManaFactor");
            Assert.AreEqual(1f, CombatRules.SkillCostFactor(grimoireOrb, slash, 1f), 1e-5f, "vigor skill does not apply GrimoireManaFactor");
        }

        // ---------- Enemy vigor ----------

        // Pools by species and size; heavies cost more than basics, shots nothing, the chief's charge most; and any combo can be
        // done from full with breath to spare, so exhaustion comes from pressure, not from one combo.
        [Test]
        public void EnemiesHaveVigorByKindAndSizeAndPayForTheirBlows()
        {
            var chief = new EnemySpec { Species = Species.HobgoblinChief };
            Assert.Less(Plain(Species.Slime).MaxVigor, Plain(Species.Goblin).MaxVigor);
            Assert.Less(Plain(Species.Goblin).MaxVigor, Plain(Species.Wolf).MaxVigor);
            Assert.Greater(chief.MaxVigor, Plain(Species.Wolf).MaxVigor * 1.5f);
            Assert.Greater(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Brutish }.MaxVigor, Plain(Species.Goblin).MaxVigor, "a bigger body");
            Assert.Less(new EnemySpec { Species = Species.Slime, Small = true }.MaxVigor, Plain(Species.Slime).MaxVigor);

            var spear = EnemyCatalog.GoblinCombos(GoblinWeapon.Spear);
            Assert.Greater(CombatRules.EnemyVigorCost(spear[1][0]), CombatRules.EnemyVigorCost(spear[0][0]), "the charged thrust costs more than a thrust");
            Assert.AreEqual(0, CombatRules.EnemyVigorCost(EnemyCatalog.GoblinCombos(GoblinWeapon.Bow)[0][0]), "shots are free, as the player's");
            Assert.AreEqual(CombatTuning.ShieldChargeVigor, CombatRules.EnemyVigorCost(EnemyCatalog.ShieldCharge));

            var everyone = new[]
            {
                Plain(Species.Slime), new EnemySpec { Species = Species.Slime, Small = true }, new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Agile },
                Plain(Species.Wolf), new EnemySpec { Species = Species.Wolf, Trait = EnemyTrait.Agile }, chief,
                Plain(Species.Goblin), new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Spear }, new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow },
                new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Daggers, Trait = EnemyTrait.Agile },
            };
            foreach (var e in everyone)
                foreach (var combo in e.Combos)
                {
                    float total = 0;
                    foreach (var a in combo) total += CombatRules.EnemyVigorCost(a);
                    Assert.LessOrEqual(total, e.MaxVigor * 0.75f, $"{e.Species} {e.Weapon} {e.Trait}: a whole combo from full vigor");
                }
        }

        // An enemy's raised guard pays for every light blow it stops with the player's block maths; run dry, it breaks.
        [Test]
        public void AnEnemyGuardSpendsVigorPerBlockedHitAndBreaksWhenEmpty()
        {
            var goblin = Plain(Species.Goblin);
            var v = new Vigor(goblin.MaxVigor);
            var slash = new Blow(10, DamageKind.Slash, Element.None, 0, 1, false, 0);
            var first = CombatRules.DamageTo(goblin, slash, false, false, true, v, 0);
            Assert.AreEqual(10 * CombatTuning.EnemyGuardFactor, first.Damage, 1e-4, "a full guard lets through what it always did");
            Assert.IsTrue(first.Deflected);
            Assert.IsFalse(first.GuardBroken);
            float perHit = 10 * (1 - CombatTuning.EnemyGuardFactor) * CombatTuning.WeaponVigorPerDamage;
            Assert.AreEqual(goblin.MaxVigor - perHit, v.Current, 1e-3);

            int held = 1;
            Wound last;
            while (!(last = CombatRules.DamageTo(goblin, slash, false, false, true, v, held * 0.1)).GuardBroken)
            {
                held++;
                Assert.Less(held, 20, "the guard never broke");
            }
            Assert.AreEqual((int)(goblin.MaxVigor / perHit), held, "blocked hits before it gives way");
            Assert.AreEqual(0, v.Current, 1e-4);
            Assert.IsFalse(last.Deflected);
            Assert.Greater(last.Damage, 10 * CombatTuning.EnemyGuardFactor, "what the vigor could not pay for gets through");

            // A heavy is blocked too, at HeavyGuardVigorFactor the cost; one the vigor cannot pay breaks it. The chief's shield is the cheaper guard.
            var heavy = new Blow(10, DamageKind.Slash, Element.None, 0, 1, true, 0);
            var fresh = new Vigor(goblin.MaxVigor);
            var blocked = CombatRules.DamageTo(goblin, heavy, false, false, true, fresh, 0);
            Assert.IsFalse(blocked.GuardBroken);
            Assert.IsTrue(blocked.Deflected);
            Assert.AreEqual(10 * CombatTuning.EnemyGuardFactor, blocked.Damage, 1e-4);
            Assert.AreEqual(goblin.MaxVigor - perHit * CombatTuning.HeavyGuardVigorFactor, fresh.Current, 1e-3);
            var tired = new Vigor(goblin.MaxVigor);
            tired.Spend(goblin.MaxVigor - perHit * CombatTuning.HeavyGuardVigorFactor * 0.5f, 0);
            Assert.IsTrue(CombatRules.DamageTo(goblin, heavy, false, false, true, tired, 0).GuardBroken, "a heavy it cannot pay for breaks it");
            Assert.IsTrue(CombatRules.DamageTo(goblin, heavy, false, false, true).GuardBroken, "an endless guard: only a heavy opens it");
            // With a real loadout's blows, a blocked level-1 heavy costs about three blocked lights.
            var l = new Loadout(Sword, Shield);
            var lightPaid = new Vigor(1000); var heavyPaid = new Vigor(1000); // ample: only the cost is measured
            CombatRules.DamageTo(goblin, CombatRules.Light(l, 0), false, false, true, lightPaid, 0);
            CombatRules.DamageTo(goblin, CombatRules.Heavy(l, 1), false, false, true, heavyPaid, 0);
            Assert.AreEqual(3, (1000 - heavyPaid.Current) / (1000 - lightPaid.Current), 0.1);
            Assert.AreEqual(CombatTuning.ShieldVigorPerDamage, CombatRules.EnemyGuard(new EnemySpec { Species = Species.HobgoblinChief }).vigorPerDamage);
            Assert.AreEqual(CombatTuning.WeaponVigorPerDamage, CombatRules.EnemyGuard(goblin).vigorPerDamage);
        }

        // A shot on the chief's shield does no damage but wears it down; the one that empties it breaks the guard.
        [Test]
        public void AShotStoppedByTheShieldDrainsItsVigor()
        {
            var chief = new EnemySpec { Species = Species.HobgoblinChief };
            var v = new Vigor(chief.MaxVigor);
            var arrow = new Blow(10, DamageKind.Pierce, Element.None, 0, 20, false, 0);
            Assert.AreEqual(DefenceResult.Blocked, CombatRules.ShieldTakesShot(arrow, v, 0));
            Assert.AreEqual(chief.MaxVigor - 10 * CombatTuning.ShieldVigorPerDamage, v.Current, 1e-3);
            v.Spend(v.Current - 5, 1);
            Assert.AreEqual(DefenceResult.GuardBroken, CombatRules.ShieldTakesShot(arrow, v, 1));
            Assert.AreEqual(0, v.Current, 1e-4);
        }

        // Enemies get their vigor back as the player does: only after a pause without spending.
        [Test]
        public void EnemyVigorComesBackAfterAPause()
        {
            float max = Plain(Species.Goblin).MaxVigor;
            var v = new Vigor(max);
            v.Spend(30, 0);
            v.Tick(0.5f, CombatTuning.VigorRegenDelay - 0.1, false);
            Assert.AreEqual(max - 30, v.Current, 1e-4, "nothing before the pause");
            v.Tick(0.5f, CombatTuning.VigorRegenDelay + 0.1, false);
            Assert.AreEqual(max - 30 + CombatTuning.VigorRegen * 0.5f, v.Current, 1e-3);
        }

        // An exhausted target stands less firm: the same shove that it held staggers it.
        [Test]
        public void AnExhaustedTargetHasLessPoiseInAShove()
        {
            Assert.AreEqual(ShoveResult.Held, CombatRules.Shove(10, 2, 0, 45, 10));
            Assert.AreEqual(ShoveResult.Stagger, CombatRules.Shove(10, 2, 0, 45, 10, true));
        }

        [Test]
        public void WeaponProfileAppliesTypeDamageFactor()
        {
            var dagger = Dagger;
            var greatsword = Greatsword;
            Assert.AreEqual(CombatRules.Power(dagger.Damage) * dagger.Traits.DamageFactor, WeaponProfile.Of(dagger).Damage, 1e-4f);
            Assert.AreEqual(CombatRules.Power(greatsword.Damage) * greatsword.Traits.DamageFactor, WeaponProfile.Of(greatsword).Damage, 1e-4f);
            Assert.Less(WeaponProfile.Of(dagger).Damage, CombatRules.Power(dagger.Damage));
            Assert.Greater(WeaponProfile.Of(greatsword).Damage, CombatRules.Power(greatsword.Damage));
        }

        [Test]
        public void LoadoutDefaultsToTierZeroAndHigherArmourTierReducesMorePhysicalDamage()
        {
            var defaultPlate = new Loadout(Sword, Shield);
            Assert.AreEqual(0, defaultPlate.ArmourTier);
            Assert.AreEqual(Armour.Plate, defaultPlate.Armour);
            var tierThreePlate = new Loadout(Sword, Shield, Armour.Plate, armourTier: 3);
            Assert.AreEqual(3, tierThreePlate.ArmourTier);
            Assert.Greater(tierThreePlate.DefenceReduction(false), defaultPlate.DefenceReduction(false));
            Assert.AreEqual(DefenceTuning.MaxTier, new Loadout(Sword, Shield, armourTier: 99).ArmourTier);
            Assert.AreEqual(0, new Loadout(Sword, Shield, armourTier: -2).ArmourTier);
        }

        [Test]
        public void HealerFocusHasLowerBasicAndChargedDamageWithoutWeakeningSkills()
        {
            var sceptre = Find(WeaponFamily.HolySymbol, w => w.Type == WeaponType.Sceptre && w.Effects.Count == 0);
            var staff = Find(WeaponFamily.Staff, w => w.Type == WeaponType.Staff && w.Effects.Count == 0);
            var crook = Find(WeaponFamily.Staff, w => w.Type == WeaponType.Crook && w.Effects.Count == 0);

            var healerLoadout = new Loadout(sceptre);
            var crookLoadout = new Loadout(crook);
            var mageLoadout = new Loadout(staff);

            Assert.IsTrue(healerLoadout.IsHealerFocus);
            Assert.IsTrue(crookLoadout.IsHealerFocus);
            Assert.IsFalse(mageLoadout.IsHealerFocus);
            Assert.AreEqual(CombatTuning.HealerBasicFactor, healerLoadout.MagicBasicFactor, 1e-5f);
            Assert.AreEqual(CombatTuning.MagicBasicFactor, mageLoadout.MagicBasicFactor, 1e-5f);
            Assert.Less(CombatTuning.HealerBasicFactor, CombatTuning.MagicBasicFactor);

            Assert.AreEqual(healerLoadout.SpellDamage * CombatTuning.HealerBasicFactor, CombatRules.Light(healerLoadout, 0).Damage, 1e-4f);
            Assert.AreEqual(healerLoadout.SpellDamage * CombatTuning.HealerBasicFactor * CombatTuning.ChargeMultiplier[2], CombatRules.Heavy(healerLoadout, 3).Damage, 1e-4f);
            Assert.AreEqual(crookLoadout.SpellDamage * CombatTuning.HealerBasicFactor, CombatRules.Light(crookLoadout, 0).Damage, 1e-4f);

            float magePerDamage = CombatRules.Light(mageLoadout, 0).Damage / mageLoadout.MainProfile.Damage;
            float healerPerDamage = CombatRules.Light(healerLoadout, 0).Damage / healerLoadout.MainProfile.Damage;
            Assert.Less(healerPerDamage, magePerDamage);

            // Skills and healing keep full SpellDamage.
            Assert.AreEqual(healerLoadout.SpellDamage, SkillRules.BasePower(healerLoadout), 1e-4f);
            var touch = SkillCatalog.Healer[HealerRules.SoothingTouchSlot];
            var stats = StatRules.Suggested(AdventurerClass.Healer, 10);
            Assert.AreEqual(SkillRules.HitHeal(healerLoadout.SpellDamage, touch) * StatRules.HealFactor(stats),
                SkillRules.ExpectedHeal(healerLoadout, touch, stats), 1e-3f);
        }
    }
}

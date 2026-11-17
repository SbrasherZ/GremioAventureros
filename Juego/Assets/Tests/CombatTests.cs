using System;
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

        [Test]
        public void WeaponPowerIsCompressedAboveTheReference()
        {
            Assert.AreEqual(10f, CombatRules.Power(10), 1e-4);
            Assert.AreEqual(CombatTuning.ReferenceDamage, CombatRules.Power(CombatTuning.ReferenceDamage), 1e-4);
            Assert.AreEqual(CombatTuning.ReferenceDamage * 2, CombatRules.Power(CombatTuning.ReferenceDamage * 4), 1e-3);
            Assert.Less(CombatRules.Power(50), CombatRules.Power(100));
        }

        [Test]
        public void ProfileTakesTheTypesTraitsAndCapsSpeed()
        {
            var dagger = WeaponProfile.Of(Dagger);
            Assert.AreEqual(DamageKind.Pierce, dagger.Kind);
            Assert.AreEqual(0.6f, dagger.Reach, 1e-4);
            Assert.AreEqual(CombatTuning.MaxAttackSpeed, dagger.Speed, 1e-4, "a dagger's 1.5 is over the cap");
            var heavy = WeaponProfile.Of(Find(WeaponFamily.Crossbow, w => w.Type == WeaponType.HeavyCrossbow));
            Assert.AreEqual(CombatTuning.MinAttackSpeed, heavy.Speed, 1e-4);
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
            bool unblockable = false, bool crush = false, bool projectile = false, bool front = true) =>
            CombatRules.Defend(damage, unblockable, crush, projectile, blocking, front, held, parryReady, l.Guard, v, 0, out taken);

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
            Assert.AreEqual(10 * CombatTuning.ArmouredSlash * CombatTuning.ArmourFrontFactor, front.Damage, 1e-4);
            Assert.AreEqual(10 * CombatTuning.ArmouredSlash * CombatTuning.BackstabMultiplier, CombatRules.DamageTo(armoured, slash, true, false, false).Damage, 1e-4);
            Assert.AreEqual(10 * CombatTuning.ArmouredSlash, CombatRules.DamageTo(armoured, slash, false, true, false).Damage, 1e-4, "staggered: the armour does not help");
            var heavy = new Blow(10, DamageKind.Slash, Element.None, 0, 1, true, 0);
            Assert.IsFalse(CombatRules.DamageTo(armoured, heavy, false, false, false).Deflected);

            var goblin = Plain(Species.Goblin);
            var guarded = CombatRules.DamageTo(goblin, slash, false, false, true);
            Assert.AreEqual(10 * CombatTuning.EnemyGuardFactor, guarded.Damage, 1e-4);
            Assert.IsTrue(CombatRules.DamageTo(goblin, heavy, false, false, true).GuardBroken);
            Assert.AreEqual(10 * CombatTuning.BackstabMultiplier, CombatRules.DamageTo(goblin, slash, true, false, true).Damage, 1e-4, "a guard does not cover the back");

            var fire = new Blow(10, DamageKind.Slash, Element.Fire, 0.4f, 1, false, 0);
            Assert.AreEqual(10 + 4 * CombatTuning.ElementResist, CombatRules.DamageTo(new EnemySpec { Species = Species.Wolf, Element = Element.Fire }, fire, false, false, false).Damage, 1e-4);
            Assert.AreEqual(10 + 4 * CombatTuning.ElementWeak, CombatRules.DamageTo(new EnemySpec { Species = Species.Wolf, Element = Element.Ice }, fire, false, false, false).Damage, 1e-4);
            Assert.AreEqual(Element.Nature, CombatRules.Opposite(Element.Lightning));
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
    }
}

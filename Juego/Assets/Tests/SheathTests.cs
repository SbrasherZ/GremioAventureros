using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SheathTests
    {
        static Weapon Find(WeaponFamily family, Func<Weapon, bool> ok)
        {
            for (int seed = 1; seed < 5000; seed++)
            {
                var w = WeaponGenerator.Generate(family, seed * 7919, null, Rarity.Rare);
                if (ok(w)) return w;
            }
            throw new InvalidOperationException($"no {family} found");
        }

        [Test]
        public void TuningNumbersMatchDesign()
        {
            Assert.AreEqual(1f, Sheath.DrawSeconds, 1e-6f);
            Assert.AreEqual(0.5f, Sheath.SwapAt, 1e-6f);
        }

        [Test]
        public void StartsSheathedAndAClickOnlyDraws()
        {
            var s = new Sheath();
            Assert.AreEqual(Sheath.State.Sheathed, s.Current);
            Assert.IsFalse(s.Ready);
            Assert.IsFalse(s.InHand);
            Assert.IsTrue(s.Draw(), "the click draws");
            Assert.IsFalse(s.Ready, "and does not attack: not ready during the gesture");
            Assert.IsFalse(s.Draw(), "a second click during the gesture starts nothing");
        }

        [Test]
        public void DrawingTakesOneSecondAndTheWeaponChangesHandsHalfWay()
        {
            var s = new Sheath();
            s.Draw();
            s.Tick(0.49f);
            Assert.IsFalse(s.InHand, "still in the sheath before the middle");
            Assert.AreEqual(0f, s.Travel, 1e-6f);
            s.Tick(0.02f);
            Assert.IsTrue(s.InHand, "in the hand from the middle");
            Assert.IsFalse(s.Ready, "no attack until the gesture ends");
            s.Tick(0.24f);
            Assert.AreEqual(0.5f, s.Travel, 0.02f);
            s.Tick(0.24f);
            Assert.IsFalse(s.Ready, "0.99 s: not yet");
            s.Tick(0.02f);
            Assert.IsTrue(s.Ready);
            Assert.AreEqual(Sheath.State.Drawn, s.Current);
            Assert.AreEqual(1f, s.Travel, 1e-6f);
        }

        [Test]
        public void SheathingMirrorsTheDrawAndCannotStartMidGesture()
        {
            var s = new Sheath();
            Assert.IsFalse(s.Stow(), "nothing to put away");
            s.Draw();
            Assert.IsFalse(s.Stow(), "not while drawing");
            s.Tick(1f);
            Assert.IsTrue(s.Stow());
            Assert.IsFalse(s.Ready, "no attack while sheathing");
            Assert.IsTrue(s.InHand);
            s.Tick(0.6f);
            Assert.IsFalse(s.InHand, "back in the sheath past the middle");
            s.Tick(0.5f);
            Assert.AreEqual(Sheath.State.Sheathed, s.Current);
            Assert.IsTrue(s.Toggle());
            Assert.AreEqual(Sheath.State.Drawing, s.Current);
        }

        [Test]
        public void EnteringTownPutsItAwayAtOnce()
        {
            var s = new Sheath();
            s.DrawNow();
            Assert.IsTrue(s.Ready);
            s.PutAway();
            Assert.AreEqual(Sheath.State.Sheathed, s.Current);
            Assert.IsFalse(s.InHand);
        }

        [Test]
        public void NobodyAttacksInTownWithoutKarma()
        {
            Assert.IsTrue(Sheath.MayAttack(inTown: false, Sheath.NoKarma));
            Assert.IsFalse(Sheath.MayAttack(inTown: true, Sheath.NoKarma));
            Assert.IsTrue(Sheath.MayAttack(inTown: true, -5), "bandits and thieves");
        }

        [Test]
        public void TheSpotComesFromTheWeapon()
        {
            Assert.AreEqual(SheathSpot.Hip, Sheath.SpotOf(Find(WeaponFamily.Sword, w => w.Hands == Handedness.OneHanded)));
            Assert.AreEqual(SheathSpot.Back, Sheath.SpotOf(Find(WeaponFamily.Sword, w => w.Type == WeaponType.Greatsword)));
            Assert.AreEqual(SheathSpot.Hip, Sheath.SpotOf(Find(WeaponFamily.Katana, w => true)));
            Assert.AreEqual(SheathSpot.Hip, Sheath.SpotOf(Find(WeaponFamily.Rapier, w => true)));
            Assert.AreEqual(SheathSpot.LowBack, Sheath.SpotOf(Find(WeaponFamily.Dagger, w => true)));
            Assert.AreEqual(SheathSpot.Belt, Sheath.SpotOf(Find(WeaponFamily.Wand, w => true)));
            Assert.AreEqual(SheathSpot.HipRing, Sheath.SpotOf(Find(WeaponFamily.Axe, w => w.Type == WeaponType.Axe)));
            Assert.AreEqual(SheathSpot.Back, Sheath.SpotOf(Find(WeaponFamily.Axe, w => w.Type == WeaponType.GreatAxe)));
            Assert.AreEqual(SheathSpot.HipRing, Sheath.SpotOf(Find(WeaponFamily.Mace, w => w.Hands == Handedness.OneHanded)));
            foreach (var family in new[] { WeaponFamily.Spear, WeaponFamily.Bow, WeaponFamily.Shield, WeaponFamily.Crossbow, WeaponFamily.RepeatingCrossbow })
                Assert.AreEqual(SheathSpot.Back, Sheath.SpotOf(Find(family, w => true)), family.ToString());
            Assert.AreEqual(SheathSpot.Back, Sheath.SpotOf(Find(WeaponFamily.Staff, w => w.Hands == Handedness.TwoHanded)));
            Assert.AreEqual(SheathSpot.BeltHang, Sheath.SpotOf(Find(WeaponFamily.Grimoire, w => true)));
            Assert.AreEqual(SheathSpot.BeltHang, Sheath.SpotOf(Find(WeaponFamily.Orb, w => true)));
            Assert.AreEqual(SheathSpot.Worn, Sheath.SpotOf(Find(WeaponFamily.Gauntlets, w => true)));
        }
    }
}

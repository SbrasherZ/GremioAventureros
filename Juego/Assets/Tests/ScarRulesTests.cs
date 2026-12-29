using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ScarRulesTests
    {
        [Test]
        public void ChanceRespectedOverManySeeds()
        {
            const int trials = 2000;
            int hits = 0;
            for (int seed = 0; seed < trials; seed++)
            {
                var look = new CharacterLook();
                if (ScarRules.TryInflict(new Random(seed), ScarSource.Beast, look) != null)
                    hits++;
            }
            // 5 % of 2000 = 100 expected (sigma ~ 9.75): generous bounds avoid flakiness while catching wrong probability.
            Assert.Greater(hits, 60);
            Assert.Less(hits, 145);
        }

        [Test]
        public void BeastGivesClaws()
        {
            var look = new CharacterLook();
            string desc = null;
            ScarMark mark = default;
            var rng = new Random(12345);
            for (int i = 0; i < 500 && desc == null; i++)
                desc = ScarRules.TryInflict(rng, ScarSource.Beast, look, out mark);

            Assert.IsNotNull(desc);
            StringAssert.Contains("garras", desc);
            Assert.AreEqual(ScarRules.ShapeClaw, mark.Shape);
            Assert.AreEqual(ScarRules.ShapeClaw, look.Get("mark1_shape"));
            Assert.AreEqual(ScarRules.MirrorOff, look.Get("mark1_mirror"));
            Assert.AreEqual(ScarRules.ScarColor, look.Get("mark1_color"));
            Assert.GreaterOrEqual(look.Get("mark1_place"), 0);
            Assert.Less(look.Get("mark1_place"), ScarRules.PlaceCount);
            Assert.GreaterOrEqual(look.Get("mark1_size"), ScarRules.SizeMin);
            Assert.LessOrEqual(look.Get("mark1_size"), ScarRules.SizeMax);
            Assert.GreaterOrEqual(look.Get("mark1_rot"), ScarRules.RotMin);
            Assert.LessOrEqual(look.Get("mark1_rot"), ScarRules.RotMax);
        }

        [Test]
        public void BluntGivesBruise()
        {
            var look = new CharacterLook();
            string desc = null;
            ScarMark mark = default;
            var rng = new Random(54321);
            for (int i = 0; i < 500 && desc == null; i++)
                desc = ScarRules.TryInflict(rng, ScarSource.Blunt, look, out mark);

            Assert.IsNotNull(desc);
            StringAssert.Contains("moretón", desc);
            Assert.AreEqual(ScarRules.ShapeBruise, mark.Shape);
            Assert.AreEqual(ScarRules.ShapeBruise, look.Get("mark1_shape"));
            Assert.AreEqual(ScarRules.MirrorOff, look.Get("mark1_mirror"));
            Assert.AreEqual(ScarRules.ScarColor, look.Get("mark1_color"));
        }

        [Test]
        public void BladedSplitsBetweenScarAndStitched()
        {
            int plain = 0, stitched = 0;
            var rng = new Random(999);
            for (int i = 0; i < 4000; i++)
            {
                var look = new CharacterLook();
                if (ScarRules.TryInflict(rng, ScarSource.Bladed, look, out var mark) == null) continue;
                Assert.IsTrue(mark.Shape == ScarRules.ShapeScar || mark.Shape == ScarRules.ShapeStitched);
                if (mark.Shape == ScarRules.ShapeScar) plain++;
                else stitched++;
            }
            Assert.Greater(plain, 50);
            Assert.Greater(stitched, 50);
        }

        [Test]
        public void FullSlotsGiveNothing()
        {
            var look = new CharacterLook();
            look.Set("mark1_shape", 4); // star tattoo
            look.Set("mark2_shape", ScarRules.ShapeClaw);
            look.Set("mark3_shape", 7); // rune tattoo

            var rng = new Random(42);
            for (int i = 0; i < 500; i++)
                Assert.IsNull(ScarRules.TryInflict(rng, ScarSource.Beast, look));

            Assert.AreEqual(4, look.Get("mark1_shape"));
            Assert.AreEqual(ScarRules.ShapeClaw, look.Get("mark2_shape"));
            Assert.AreEqual(7, look.Get("mark3_shape"));
        }

        [Test]
        public void WritesIntoFirstEmptySlot()
        {
            var look = new CharacterLook();
            look.Set("mark1_shape", 5); // heart tattoo in slot 1

            var rng = new Random(7);
            string desc = null;
            for (int i = 0; i < 500 && desc == null; i++)
                desc = ScarRules.TryInflict(rng, ScarSource.Blunt, look);

            Assert.IsNotNull(desc);
            Assert.AreEqual(5, look.Get("mark1_shape"));
            Assert.AreEqual(ScarRules.ShapeBruise, look.Get("mark2_shape"));
            Assert.AreEqual(0, look.Get("mark3_shape"));
        }

        [Test]
        public void SourceForMapsSpeciesAndWeapons()
        {
            Assert.AreEqual(ScarSource.Beast, ScarRules.SourceFor(new EnemySpec { Species = Species.Wolf }, new EnemyAttack { Body = true }));
            Assert.AreEqual(ScarSource.Blunt, ScarRules.SourceFor(new EnemySpec { Species = Species.Slime }));
            Assert.AreEqual(ScarSource.Blunt, ScarRules.SourceFor(new EnemySpec { Species = Species.HobgoblinChief }));
            Assert.AreEqual(ScarSource.Bladed, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Spear }));
            Assert.AreEqual(ScarSource.Bladed, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Daggers }));
            Assert.AreEqual(ScarSource.Bladed, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow }));
            Assert.AreEqual(ScarSource.Blunt, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club }));
            Assert.AreEqual(ScarSource.Blunt, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus }));
            Assert.AreEqual(ScarSource.Blunt, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Spear }, new EnemyAttack { Body = true }));
            Assert.AreEqual(ScarSource.Bladed, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Duelist = new Duelist { Class = AdventurerClass.Warrior } }));
            Assert.AreEqual(ScarSource.Blunt, ScarRules.SourceFor(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.None, Duelist = new Duelist { Class = AdventurerClass.Brawler } }));
        }

        [Test]
        public void TempleCureRemovesScarsAndKeepsTattoos()
        {
            var g = new Guild
            {
                BossCopper = Guild.TempleCureCost,
                PlayerLook = new CharacterLook(),
            };
            g.PlayerLook.Set("mark1_shape", ScarRules.ShapeClaw);
            g.PlayerLook.Set("mark2_shape", 6); // moon tattoo
            g.PlayerLook.Set("mark3_shape", ScarRules.ShapeBruise);

            // No Temple yet -> fails without charging.
            Assert.IsFalse(g.CureBossScars());
            Assert.AreEqual(Guild.TempleCureCost, g.BossCopper);

            // Temple still under construction -> fails.
            g.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.Temple, Building = true };
            Assert.IsFalse(g.CureBossScars());
            Assert.AreEqual(Guild.TempleCureCost, g.BossCopper);

            // Finished Temple, not enough copper -> fails.
            g.Sites[0].Building = false;
            g.BossCopper = Guild.TempleCureCost - 1;
            Assert.IsFalse(g.CureBossScars());
            Assert.AreEqual(Guild.TempleCureCost - 1, g.BossCopper);

            // Finished Temple and enough copper -> cures scars, keeps tattoo, charges cost.
            g.BossCopper = Guild.TempleCureCost;
            Assert.IsTrue(g.CureBossScars());
            Assert.AreEqual(0, g.BossCopper);
            Assert.AreEqual(0, g.PlayerLook.Get("mark1_shape"));
            Assert.AreEqual(6, g.PlayerLook.Get("mark2_shape"));
            Assert.AreEqual(0, g.PlayerLook.Get("mark3_shape"));

            // No scars left (only tattoo) -> returns false and charges nothing.
            g.BossCopper = Guild.TempleCureCost;
            Assert.IsFalse(g.CureBossScars());
            Assert.AreEqual(Guild.TempleCureCost, g.BossCopper);
            Assert.AreEqual(6, g.PlayerLook.Get("mark2_shape"));
        }
    
        [Test]
        public void FightBruiseFadesAfterBruiseDaysButPickedOneStays()
        {
            var look = new CharacterLook();
            look.Set("mark1_shape", ScarRules.ShapeBruise); // from a fight
            look.Set("mark2_shape", ScarRules.ShapeClaw);
            look.Set("mark3_shape", ScarRules.ShapeBruise); // picked in the creator, before the fight: never stamped
            look.Set("mark3_place", 3);
            ScarRules.StampBruises(look, 10, new[] { new ScarMark(ScarRules.ShapeBruise, 0, 0, 0, 0, 0), new ScarMark(ScarRules.ShapeClaw, 0, 0, 0, 0, 0) });

            Assert.IsFalse(ScarRules.FadeBruises(look, 10 + ScarRules.BruiseDays - 1));
            Assert.AreEqual(ScarRules.ShapeBruise, look.Get("mark1_shape"));
            Assert.IsTrue(ScarRules.FadeBruises(look, 10 + ScarRules.BruiseDays));
            Assert.AreEqual(ScarRules.ShapeNone, look.Get("mark1_shape"));
            Assert.AreEqual(ScarRules.ShapeClaw, look.Get("mark2_shape"));
            Assert.AreEqual(ScarRules.ShapeBruise, look.Get("mark3_shape"));
        }

        [Test]
        public void NewMarkInAReusedSlotDropsTheOldBruiseStamp()
        {
            var look = new CharacterLook();
            look.Set("mark1_shape", ScarRules.ShapeBruise);
            ScarRules.StampBruises(look, 1, new[] { new ScarMark(ScarRules.ShapeBruise, 0, 0, 0, 0, 0) });
            look.Set("mark1_shape", ScarRules.ShapeNone); // removed by hand in the creator: the stamp stays behind
            Assert.IsTrue(ScarRules.Apply(look, new ScarMark(ScarRules.ShapeBruise, 0, ScarRules.SizeMin, 0, 0, 0)));
            Assert.AreEqual(0, look.Get("mark1_day"));
            ScarRules.StampBruises(look, 30, new[] { new ScarMark(ScarRules.ShapeBruise, 0, ScarRules.SizeMin, 0, 0, 0) });
            Assert.IsFalse(ScarRules.FadeBruises(look, 30), "the new bruise counts from its own day");
            Assert.AreEqual(ScarRules.ShapeBruise, look.Get("mark1_shape"));
        }

        [Test]
        public void HeightBarSpansTheRaceRange()
        {
            Assert.AreEqual(1.50f, RaceHeights.Metres(Race.Human, 1.80f, 0), 1e-4f);
            Assert.AreEqual(1.80f, RaceHeights.Metres(Race.Human, 1.80f, 50), 1e-4f);
            Assert.AreEqual(1.85f, RaceHeights.Metres(Race.Human, 1.70f, 100), 1e-4f);
            Assert.Less(RaceHeights.Range(Race.Dwarf).Max, RaceHeights.Range(Race.Human).Min);
        }
    }
}

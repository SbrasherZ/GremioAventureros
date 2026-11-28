using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SoloRiskTests
    {
        static Adventurer Member(Rank rank, int? levelInTier = null) =>
            new Adventurer("Miembro", rank)
            {
                Level = Adventurer.MinLevel(rank) + (levelInTier ?? Guild.ReferenceLevelInTier(rank)) - 1,
                Traits = new List<string>(),
            };

        [Test]
        public void UnarmedRankFFacingRankFDungeonGoesAloneOnlyIfRiskIsUnderLimit()
        {
            var g = new Guild();
            var a = Member(Rank.F);
            var dungeon = g.Dungeon(Rank.F, 1.0, "Cueva de Slimes");

            bool expectedAlone = Guild.Risk(new[] { a }, dungeon).death <= g.SoloDeathLimitFor(a);
            var plan = g.PlanSolo(a, dungeon, new[] { dungeon }, out bool alone);

            Assert.AreEqual(expectedAlone, alone);
            Assert.AreSame(dungeon, plan);
        }

        [Test]
        public void HardDungeonAboveEightPercentStepsDownToLowerTierWhenAvailable()
        {
            var g = new Guild();
            var a = Member(Rank.F);
            // A dungeon's threat is now its enemies, and even the easiest one has three rooms and a boss: only a well-armed
            // adventurer finds the lower tier safe enough (with the old formula a 0.001 difficulty made it trivial for anyone).
            a.MainHand = new Weapon { Type = WeaponType.Sword, Damage = 400 };
            var hard = g.Dungeon(Rank.D, 10.0, "Ruinas Profundas");
            var lower = g.Dungeon(Rank.E, 0.001, "Mina Vieja");

            Assert.Greater(Guild.Risk(new[] { a }, hard).death, Guild.BoldSoloDeathLimit);
            Assert.LessOrEqual(Guild.Risk(new[] { a }, lower).death, g.SoloDeathLimitFor(a));

            var plan = g.PlanSolo(a, hard, new[] { hard, lower }, out bool alone);
            Assert.IsTrue(alone);
            Assert.AreSame(lower, plan);
        }

        [Test]
        public void HardDungeonWithoutLowerTierOptionFormsPartyForChosen()
        {
            var g = new Guild();
            var a = Member(Rank.F);
            var hard = g.Dungeon(Rank.D, 10.0, "Ruinas Profundas");

            Assert.Greater(Guild.Risk(new[] { a }, hard).death, Guild.BoldSoloDeathLimit);

            var plan = g.PlanSolo(a, hard, new[] { hard }, out bool alone);
            Assert.IsFalse(alone);
            Assert.AreSame(hard, plan);
        }

        [Test]
        public void SoloDeathLimitDependsOnTraitsAndLowestWins()
        {
            var g = new Guild();
            var plain = Member(Rank.F);
            var coward = Member(Rank.F);
            coward.Traits.Add("coward");
            var reckless = Member(Rank.F);
            reckless.Traits.Add("reckless");
            var braggart = Member(Rank.F);
            braggart.Traits.Add("braggart");
            var both = Member(Rank.F);
            both.Traits.Add("reckless");
            both.Traits.Add("coward");

            Assert.AreEqual(Guild.SoloDeathLimit, g.SoloDeathLimitFor(plain), 1e-9);
            Assert.AreEqual(0.01, g.SoloDeathLimitFor(coward), 1e-9);
            Assert.AreEqual(0.08, g.SoloDeathLimitFor(reckless), 1e-9);
            Assert.AreEqual(0.08, g.SoloDeathLimitFor(braggart), 1e-9);
            Assert.AreEqual(0.01, g.SoloDeathLimitFor(both), 1e-9);
        }

        [Test]
        public void NonDungeonJobAlwaysGoesAlone()
        {
            var g = new Guild();
            var a = Member(Rank.F);
            var job = g.Job(Rank.E, "Escolta de Carreta");

            var plan = g.PlanSolo(a, job, new[] { job }, out bool alone);
            Assert.IsTrue(alone);
            Assert.AreSame(job, plan);
        }

        [Test]
        public void MandatoryGroupJobPlansPartyWhileGatheringStaysSoloCapable()
        {
            var g = new Guild();
            var a = Member(Rank.C);
            var jobC = g.Job(Rank.C, "Escolta C");
            var gatherC = g.Gathering(Rank.C, Guild.WoodId, "Recolectar madera");

            var planJob = g.PlanSolo(a, jobC, new[] { jobC }, out bool jobAlone);
            Assert.IsFalse(jobAlone);
            Assert.AreSame(jobC, planJob);

            var planGather = g.PlanSolo(a, gatherC, new[] { gatherC }, out bool gatherAlone);
            Assert.IsTrue(gatherAlone);
            Assert.AreSame(gatherC, planGather);
        }
    }
}

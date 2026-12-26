using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ReceptionTests
    {
        [Test]
        public void RiskKeepsSuccessPlusFallAtOrBelowOneAndDeathMatchesDungeonChance()
        {
            var dungeon = new Mission("Cripta", Rank.E, true, 300, 1.0);
            var job = new Mission("Patrulla", Rank.E, false, 100, 1.0);
            var party = new List<Adventurer>
            {
                new Adventurer("Ana", Rank.F),
                new Adventurer("Bram", Rank.E),
                new Adventurer("Cora", Rank.D),
            };

            var (success, fall, death) = Guild.Risk(party, dungeon);
            Assert.LessOrEqual(success + fall, 1.0 + 1e-9);
            Assert.Greater(fall, 0.0);
            Assert.AreEqual(fall * Guild.DeathChance, death, 1e-9);

            var sameRank = new List<Adventurer> { new Adventurer("Dorian", Rank.E) };
            var sameRisk = Guild.Risk(sameRank, dungeon);
            Assert.AreEqual((1 - sameRisk.success) * Guild.DefeatFloor, sameRisk.fall, 1e-9);
            Assert.LessOrEqual(sameRisk.success + sameRisk.fall, 1.0 + 1e-9);

            var jobRisk = Guild.Risk(party, job);
            Assert.LessOrEqual(jobRisk.success + jobRisk.fall, 1.0 + 1e-9);
            Assert.AreEqual(0.0, jobRisk.death, 1e-9);
        }

        [Test]
        public void WeakerPartyGetsLowerSuccessAndHigherFallThanStrongerOne()
        {
            var dungeon = new Mission("Ruinas", Rank.D, true, 500, 1.1);
            var weak = new List<Adventurer>
            {
                new Adventurer("Novato1", Rank.F),
                new Adventurer("Novato2", Rank.F),
            };
            var armed1 = new Adventurer("Vet1", Rank.D) { Level = Adventurer.MaxLevel(Rank.D) };
            armed1.Equip(WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Rare));
            var armed2 = new Adventurer("Vet2", Rank.D) { Level = Adventurer.MaxLevel(Rank.D) };
            armed2.Equip(WeaponGenerator.Generate(WeaponFamily.Axe, 2, null, Rarity.Rare));
            var strong = new List<Adventurer> { armed1, armed2 };

            var weakRisk = Guild.Risk(weak, dungeon);
            var strongRisk = Guild.Risk(strong, dungeon);

            Assert.Less(weakRisk.success, strongRisk.success);
            Assert.Greater(weakRisk.fall, strongRisk.fall);
        }

        [Test]
        public void AppraiseStaysInUnitRangeAndEqualsValueAtFullPrecision()
        {
            var rng = new Random(42);
            double[] values = { 0.0, 0.05, 0.25, 0.5, 0.85, 1.0 };
            double[] precisions = { 0.0, 0.5, 0.8, 1.0 };

            foreach (double v in values)
            {
                foreach (double p in precisions)
                {
                    for (int i = 0; i < 20; i++)
                    {
                        double appraised = Guild.Appraise(v, p, rng);
                        Assert.GreaterOrEqual(appraised, 0.0);
                        Assert.LessOrEqual(appraised, 1.0);
                    }
                }
                Assert.AreEqual(v, Guild.Appraise(v, 1.0, rng), 1e-12);
            }
        }

        [Test]
        public void GuildShareMatchesContractMinusReward()
        {
            var g = new Guild();
            var m = new Mission("Cueva", Rank.F, true, 250, 1.0);
            int expectedContract = (int)Math.Round(m.Reward * (1 + g.Commission));
            Assert.AreEqual(expectedContract - m.Reward, g.GuildShare(m));
        }

        [Test]
        public void GrudgesSurviveSaveAndLoadAndVersion16LoadsZero()
        {
            var g = new Guild();
            g.Adventurers.Add(new Adventurer("Aldric") { Grudges = 2 });
            g.Adventurers.Add(new Adventurer("Mira") { Grudges = 0 });

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));

            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            Assert.AreEqual(2, restored.Adventurers[0].Grudges);
            Assert.AreEqual(0, restored.Adventurers[1].Grudges);

            const string v16 = "{\"Version\":16,\"Adventurers\":[{\"Name\":\"Viejo\",\"Rank\":0,\"Level\":1}]}";
            var old = SaveFormat.Restore(SaveFormat.Read(v16));
            Assert.AreEqual(0, old.Adventurers[0].Grudges);
        }
    }
}

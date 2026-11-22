using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Cave-only encounter scaling and group placement rules (Core/CaveEncounters.cs).
    public class CaveEncounterTests
    {
        static Adventurer Warrior(Rank rank) =>
            new Adventurer("Aldric", rank) { Class = AdventurerClass.Warrior, Level = Adventurer.MinLevel(rank) };

        static Adventurer Sorcerer(Rank rank) =>
            new Adventurer("Kaede", rank) { Class = AdventurerClass.Sorcerer, Level = Adventurer.MinLevel(rank) };

        [Test]
        public void GiantCavernEnemiesScalesTwoGoblinsDeterministicallyWithDistinctSeeds()
        {
            var input = new List<EnemySpec>
            {
                EnemyGenerator.Generate(Species.Goblin, 101),
                EnemyGenerator.Generate(Species.Goblin, 202),
            };

            for (int seed = 1; seed <= 25; seed++)
            {
                var a = CaveEncounters.GiantCavernEnemies(input, new Random(seed));
                var b = CaveEncounters.GiantCavernEnemies(input, new Random(seed));

                Assert.That(a.Count, Is.InRange(4, 6), $"seed={seed}");
                Assert.AreEqual(a.Count, b.Count, $"deterministic count for seed={seed}");
                Assert.AreSame(input[0], a[0]);
                Assert.AreSame(input[1], a[1]);

                var seeds = new HashSet<int>();
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a[i].Species, b[i].Species);
                    Assert.AreEqual(a[i].Weapon, b[i].Weapon);
                    Assert.AreEqual(a[i].Element, b[i].Element);
                    Assert.AreEqual(a[i].Trait, b[i].Trait);
                    Assert.AreEqual(a[i].Seed, b[i].Seed);
                    Assert.IsTrue(seeds.Add(a[i].Seed), $"seed={seed} index={i} produced duplicate enemy seed {a[i].Seed}");
                }
            }
        }

        [Test]
        public void GiantCavernEnemiesNeverCopiesBossOrElite()
        {
            var boss = EnemyGenerator.Chief(501);
            var elite = EnemyGenerator.Elite(Species.Goblin, EliteKind.Armoured, 502);
            var plain = EnemyGenerator.Generate(Species.Goblin, 503);

            var mixed = new List<EnemySpec> { boss, elite, plain };
            for (int seed = 1; seed <= 10; seed++)
            {
                var scaled = CaveEncounters.GiantCavernEnemies(mixed, new Random(seed));
                Assert.That(scaled.Count, Is.InRange(6, 9), $"seed={seed}");
                Assert.AreEqual(1, scaled.Count(e => e.IsBoss), "boss must never be copied");
                Assert.AreEqual(1, scaled.Count(e => e.Elite != EliteKind.None), "elite must never be copied");
                for (int i = 3; i < scaled.Count; i++)
                {
                    Assert.IsTrue(CaveEncounters.IsPlainMinion(scaled[i]));
                    Assert.AreEqual(plain.Species, scaled[i].Species);
                    Assert.AreEqual(plain.Weapon, scaled[i].Weapon);
                    Assert.AreNotEqual(plain.Seed, scaled[i].Seed);
                }
            }

            var noPlain = new List<EnemySpec> { boss, elite };
            var unchanged = CaveEncounters.GiantCavernEnemies(noPlain, new Random(1));
            Assert.AreEqual(2, unchanged.Count);
            Assert.AreSame(boss, unchanged[0]);
            Assert.AreSame(elite, unchanged[1]);
        }

        [Test]
        public void GiantGroupCentresAndCompensationChamberHoldAcrossFiveGiantCaves()
        {
            var mission = new Mission("Cueva F", Rank.F, true, 400, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(Rank.F), Sorcerer(Rank.F) });

            int giantCavesFound = 0;
            int minGapSq = CaveEncounters.GiantGroupMinGapCells * CaveEncounters.GiantGroupMinGapCells;

            for (int seed = 1; seed <= 200 && giantCavesFound < 5; seed++)
            {
                var plan = DungeonDirector.Plan(mission, party, seed);
                var map = CaveGenerator.Generate(plan, seed);
                var giant = map.Chambers.FirstOrDefault(c => c.Giant);
                if (giant == null)
                {
                    Assert.AreEqual(-1, CaveEncounters.CompensationChamber(map), $"seed={seed} has no giant chamber");
                    continue;
                }

                giantCavesFound++;
                string tag = $"seed={seed} giant={giant.Id}";

                for (int groups = CaveEncounters.GiantMinGroups; groups <= CaveEncounters.GiantMaxGroups; groups++)
                {
                    var centres = CaveEncounters.GiantGroupCentres(map, giant, groups, new Random(seed * 31 + groups));
                    Assert.That(centres.Count, Is.InRange(CaveEncounters.GiantMinGroups, CaveEncounters.GiantMaxGroups), tag);

                    for (int i = 0; i < centres.Count; i++)
                    {
                        var (cx, cz) = centres[i];
                        Assert.IsTrue(map.InBounds(cx, cz), $"{tag} centre {i} in bounds");
                        Assert.IsTrue(map.Walkable(cx, cz), $"{tag} centre {i} walkable");
                        Assert.AreEqual(giant.Id, map.ChamberAt(cx, cz), $"{tag} centre {i} belongs to giant chamber");

                        for (int j = i + 1; j < centres.Count; j++)
                        {
                            int dx = cx - centres[j].X;
                            int dz = cz - centres[j].Z;
                            Assert.GreaterOrEqual(dx * dx + dz * dz, minGapSq,
                                $"{tag} centres {i} and {j} must be at least {CaveEncounters.GiantGroupMinGapCells} cells apart");
                        }
                    }
                }

                int compId = CaveEncounters.CompensationChamber(map);
                if (compId != -1)
                {
                    var comp = map.Chambers.Single(c => c.Id == compId);
                    Assert.IsFalse(comp.Giant, tag);
                    Assert.AreEqual(DungeonRoomKind.Combat, comp.Kind, tag);
                    Assert.IsTrue(comp.OnSpine, tag);
                    Assert.Less(comp.Id, giant.Id, tag);
                }
            }

            Assert.AreEqual(5, giantCavesFound, "expected to find 5 giant caves within 200 seeds");
        }
    }
}

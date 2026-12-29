using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // A siege brings the enemies of the dungeons that caused it, a wave for each, a few at a time.
    public class SiegeWavesTests
    {
        static Mission Neglected(string name, Rank rank, int postedDay) => new Mission(name, rank, true, 100) { PostedDay = postedDay };

        static Guild Corrupted(params Mission[] dungeons)
        {
            var g = new Guild { Day = 20, OverflowActive = true, OverflowPressure = 100 };
            g.Board.AddRange(dungeons);
            return g;
        }

        static List<EnemySpec> Specs(SiegeWave w) => w.Enemies.ConvertAll(e => e.Spec);

        [Test]
        public void EachCorruptedDungeonSendsAWaveTheWorstLast()
        {
            var taken = Neglected("Reservada", Rank.S, 10);
            var g = Corrupted(
                Neglected("Vieja", Rank.F, 10),       // 1 a day, 10 days
                Neglected("Peor", Rank.C, 17),        // 7 a day, 3 days
                Neglected("Media", Rank.D, 17),       // 4 a day, 3 days
                Neglected("De hoy", Rank.S, 20),      // it has not corrupted anything yet
                new Mission("Encargo", Rank.S, false, 100) { PostedDay = 10 },
                taken);
            g.Reserved.Add(taken);
            var waves = SiegeWaveRules.Roll(g, new Random(1), 0);
            CollectionAssert.AreEqual(new[] { "Vieja", "Media", "Peor" }, waves.ConvertAll(w => w.Dungeon));
            Assert.IsTrue(waves.TrueForAll(w => w.Enemies.Count == SiegeWaveRules.WaveEnemies));
        }

        // Every dungeon contract is called "Limpiar mazmorra de rango F": the notice names the place.
        [Test]
        public void AWaveIsToldByThePlaceItComesFrom()
        {
            var g = Corrupted(Neglected("Limpiar mazmorra de rango F", Rank.F, 10));
            g.Story = NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json")));
            Assert.AreEqual(g.PlaceOf(g.Board[0]).Name, SiegeWaveRules.Roll(g, new Random(1), 0)[0].Dungeon);
        }

        [Test]
        public void AHobgoblinLeadsEachWaveAndTheLastOneIsTheWarlord([Range(1, 6)] int seed)
        {
            var g = Corrupted(Neglected("A", Rank.F, 15), Neglected("B", Rank.B, 15), Neglected("C", Rank.S, 15));
            var waves = SiegeWaveRules.Roll(g, new Random(seed), 7);
            for (int i = 0; i < waves.Count; i++)
            {
                Assert.AreEqual(1, waves[i].Enemies.Count(e => e.IsBoss));
                Assert.IsTrue(waves[i].Enemies[0].IsBoss);
                Assert.AreEqual(i == waves.Count - 1, waves[i].Enemies[0].Spec.Warlord);
            }
        }

        [Test]
        public void ALoneWaveIsAlsoTheLastSoItBringsTheWarlord() =>
            Assert.IsTrue(SiegeWaveRules.Roll(Corrupted(Neglected("A", Rank.F, 15)), new Random(2), 0)[0].Enemies[0].Spec.Warlord);

        [Test]
        public void TheWarlordIsBiggerAndTougherButHitsAsTheOtherHobgoblins()
        {
            EnemySpec chief = EnemyGenerator.Chief(4), warlord = EnemyGenerator.Chief(4);
            warlord.Warlord = true;
            Assert.AreEqual(chief.MaxHealth * WarlordTuning.HealthFactor, warlord.MaxHealth, 0.01f);
            Assert.AreEqual(chief.Size * WarlordTuning.SizeFactor, warlord.Size, 0.001f);
            Assert.AreEqual(chief.DamageFactor, warlord.DamageFactor);
        }

        [Test]
        public void WithNoDungeonLeftToBlameAPlainOneSendsTheOnlyWave()
        {
            var waves = SiegeWaveRules.Roll(Corrupted(), new Random(3), 5);
            Assert.AreEqual(1, waves.Count);
            Assert.AreEqual(((string)null, Rank.F, SiegeWaveRules.WaveEnemies + 5), (waves[0].Dungeon, waves[0].Rank, waves[0].Enemies.Count));
            Assert.AreEqual(1, SiegeWaveRules.Roll(null, new Random(3), 0).Count);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(8)]
        [TestCase(24)]
        public void TheExtrasAreSharedOutAmongTheWaves(int extras)
        {
            var g = Corrupted(Neglected("A", Rank.F, 15), Neglected("B", Rank.E, 15), Neglected("C", Rank.D, 15));
            var sizes = SiegeWaveRules.Roll(g, new Random(5), extras).ConvertAll(w => w.Enemies.Count);
            Assert.AreEqual(3 * SiegeWaveRules.WaveEnemies + extras, sizes.Sum());
            Assert.LessOrEqual(sizes.Max() - sizes.Min(), 1);
        }

        // What a dungeon's rooms bring: armed goblins, wolves, shamans, slimes in the calm part, elements, traits and elites.
        [Test]
        public void TheInvadersFollowTheDungeonsOwnRules()
        {
            var seen = new List<EnemySpec>();
            for (int seed = 0; seed < 200; seed++)
                foreach (var w in SiegeWaveRules.Roll(Corrupted(Neglected("A", Rank.E, 15), Neglected("B", Rank.A, 15)), new Random(seed), 6))
                {
                    var wave = Specs(w);
                    Assert.LessOrEqual(wave.Count(e => e.Elite != EliteKind.None), DungeonTuning.MaxElitesPerDungeon);
                    seen.AddRange(wave);
                }
            Assert.IsTrue(seen.TrueForAll(e => e.Allowed), "never a combination the game forbids, such as an unarmed goblin");
            CollectionAssert.AreEquivalent(new[] { Species.Slime, Species.Goblin, Species.Wolf, Species.HobgoblinChief }, seen.Select(e => e.Species).Distinct());
            foreach (var weapon in new[] { GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers, GoblinWeapon.Bow, GoblinWeapon.Focus })
                Assert.IsTrue(seen.Exists(e => e.Weapon == weapon), weapon.ToString());
            Assert.IsTrue(seen.Exists(e => e.Element != Element.None) && seen.Exists(e => e.Trait != EnemyTrait.None) && seen.Exists(e => e.Elite != EliteKind.None));
        }

        [Test]
        public void AHigherRankSendsMoreElites()
        {
            int Elites(Rank rank)
            {
                int n = 0;
                for (int seed = 0; seed < 600; seed++)
                    n += SiegeWaveRules.Roll(Corrupted(Neglected("A", rank, 15)), new Random(seed), 0)[0].Enemies.Count(e => e.Elite != EliteKind.None);
                return n;
            }
            Assert.Greater(Elites(Rank.S), Elites(Rank.F) * 1.5);
        }

        [Test]
        public void TheSameSeedBringsTheSameSiege()
        {
            string Siege() => string.Join(" ", SiegeSession.Create(Corrupted(Neglected("A", Rank.C, 15), Neglected("B", Rank.E, 12)), 77).Queue.Wave.Enemies
                .Select(e => $"{e.Species}/{e.Spec.Weapon}/{e.Spec.Element}/{e.Spec.Seed}"));
            Assert.AreEqual(Siege(), Siege());
        }

        // ---- The queue ----

        // Plays a siege to its end: at each step somebody falls and whoever fits comes in. Returns the invaders in the order they came.
        static List<SiegeEnemyEntry> Play(SiegeQueue q, Func<int, int> defendersAt)
        {
            var came = new List<SiegeEnemyEntry>();
            var standing = new List<SiegeEnemyEntry>();
            for (int step = 0; step < 10000; step++)
            {
                int defenders = defendersAt(step), before = standing.Count;
                while (q.Next(standing.Count, defenders) is SiegeEnemyEntry e)
                {
                    came.Add(e);
                    standing.Add(e);
                    Assert.LessOrEqual(standing.Count, SiegeQueue.EnemiesPerDefender * defenders, "never more than two for each defender");
                }
                Assert.IsTrue(standing.TrueForAll(q.Wave.Enemies.Contains), "never two waves at once");
                if (standing.Count == 0)
                {
                    if (q.Empty) return came;
                    Assert.IsTrue(q.TryNextWave(0), "stuck with nobody in front");
                    continue;
                }
                Assert.IsFalse(q.TryNextWave(standing.Count));
                standing.RemoveAt(0);
            }
            Assert.Fail("the siege never ended");
            return null;
        }

        static SiegeQueue Queue(int waves, int size) => new SiegeQueue(Enumerable.Range(0, waves).Select(i =>
        {
            var w = new SiegeWave($"M{i}", Rank.F);
            for (int k = 0; k < size; k++) w.Enemies.Add(new SiegeEnemyEntry(Species.Goblin));
            return w;
        }).ToList());

        [TestCase(1, 1)]
        [TestCase(4, 10)]
        [TestCase(11, 10)]
        public void EveryInvaderOfEveryWaveComesInTurn(int defenders, int waves)
        {
            var q = Queue(waves, 13);
            var came = Play(q, _ => defenders);
            Assert.AreEqual(13 * waves, came.Distinct().Count());
            Assert.AreEqual((waves, 0), (q.WaveNumber, q.Waiting));
        }

        [Test]
        public void TenDefendersFaceTwentyAndOneComesInForEachThatFalls()
        {
            var q = Queue(1, 30);
            int standing = 0;
            while (q.Next(standing, 10) != null) standing++;
            Assert.AreEqual((20, 10), (standing, q.Waiting));
            Assert.IsNotNull(q.Next(standing - 1, 10));
            Assert.IsNull(q.Next(standing, 10));
        }

        [Test]
        public void ItGoesOnWhenDefendersFall()
        {
            // Ten defenders become one: those who already came stay, and nobody else comes in until there are fewer than two.
            var q = Queue(2, 25);
            int standing = 0;
            while (q.Next(standing, 10) != null) standing++;
            Assert.IsNull(q.Next(standing, 1));
            Assert.IsNull(q.Next(2, 1));
            Assert.IsNotNull(q.Next(1, 1));
            Assert.IsNotNull(q.Next(0, 0), "not even with nobody on their feet");
        }

        [Test]
        public void FallingAtTheGateBringsThoseInsideFirstAndTheRestAfterThem()
        {
            var g = Corrupted(Neglected("A", Rank.F, 15), Neglected("B", Rank.D, 15));
            var s = SiegeSession.Create(g, 9);
            var outside = new List<SiegeEnemyEntry>();
            while (s.Queue.Next(outside.Count, 2) is SiegeEnemyEntry e) outside.Add(e);
            Assert.AreEqual(4, outside.Count);
            s.RecordBreach(outside[0]);
            outside.RemoveAt(0);
            s.AdvanceToTownPhase(outside);
            Assert.AreEqual(4, s.BreachedEnemies.Count);

            var came = Play(s.Queue, _ => 2);
            CollectionAssert.AreEqual(s.BreachedEnemies, came.Take(4));
            Assert.AreEqual(2 * SiegeWaveRules.WaveEnemies, came.Distinct().Count(), "nobody is forgiven and nobody comes twice");
        }

        [Test]
        public void HoldingTheGateLeavesOnlyTheBreachedForTheTown()
        {
            var s = SiegeSession.Create(Corrupted(Neglected("A", Rank.F, 15)), 9);
            var came = Play(s.Queue, _ => 3);
            s.RecordBreach(came[2]);
            s.AdvanceToTownPhase();
            Assert.AreEqual((1, false), (s.Queue.Waiting, s.Queue.Empty));
            Assert.AreSame(came[2], s.Queue.Next(0, 1));
            Assert.IsTrue(s.Queue.Empty);
        }
    }
}

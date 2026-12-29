using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What one corrupted dungeon sends to the gate.
    public sealed class SiegeWave
    {
        public readonly string Dungeon; // null when none is left on the board to blame
        public readonly Rank Rank;
        public readonly List<SiegeEnemyEntry> Enemies = new List<SiegeEnemyEntry>();

        public SiegeWave(string dungeon, Rank rank)
        {
            Dungeon = dungeon;
            Rank = rank;
        }
    }

    // Each corrupted dungeon still on the board sends one wave of its own enemies, the worst dungeon last. A Hobgoblin
    // leads each wave, and the last one's is the warlord (WarlordTuning). What comes, and with which weapons, elements, traits and elites, follows the dungeon's own rules.
    public static class SiegeWaveRules
    {
        // A wave's three groups, as a dungeon's rooms: its tension decides who may come (slimes only in the calm first one).
        static readonly int[] GroupSizes = { 4, 5, 4 };
        static readonly double[] GroupTension = { DungeonTuning.WarmupTension, 0.75, DungeonTuning.PeakTension };
        public static readonly int WaveEnemies = GroupSizes.Sum();

        public static int CorruptionOf(Mission m, int day) => DungeonOverflowTuning.Pressure(m.Rank) * Math.Max(0, day - m.PostedDay);

        public static List<SiegeWave> Roll(Guild g, Random rng, int extraEnemies)
        {
            var sources = g == null ? new List<Mission>()
                : g.Board.Where(m => DungeonOverflowRules.Corrupting(g, m)).OrderBy(m => CorruptionOf(m, g.Day)).ToList();
            if (sources.Count == 0) sources.Add(null); // the dungeon to blame is gone from the board: a plain one's enemies
            var waves = new List<SiegeWave>();
            for (int i = 0; i < sources.Count; i++)
            {
                // The extras are shared out, the remainder with the last waves.
                int extras = extraEnemies / sources.Count + (i >= sources.Count - extraEnemies % sources.Count ? 1 : 0);
                waves.Add(RollWave(g, sources[i], rng, extras, last: i == sources.Count - 1));
            }
            return waves;
        }

        static SiegeWave RollWave(Guild g, Mission m, Random rng, int extras, bool last)
        {
            var rank = m?.Rank ?? Rank.F;
            double difficulty = m?.Difficulty ?? 1.0;
            var wave = new SiegeWave(m == null ? null : g?.PlaceOf(m)?.Name ?? m.Name, rank);
            double eliteChance = DungeonDirector.EliteChance(DungeonDirector.RollMood(rank, 0, rng), rank, m?.BloodMoon == true);
            int elites = 0;
            for (int i = 0; i < GroupSizes.Length; i++)
            {
                int size = GroupSizes[i] + extras / GroupSizes.Length + (i >= GroupSizes.Length - extras % GroupSizes.Length ? 1 : 0);
                bool chief = i == GroupSizes.Length - 1;
                if (chief)
                {
                    var spec = EnemyGenerator.Chief(rng.Next());
                    spec.Warlord = last;
                    spec.Pericia = DungeonDirector.BossPericia(rank, difficulty);
                    wave.Enemies.Insert(0, new SiegeEnemyEntry(spec));
                    size--;
                }
                foreach (var spec in DungeonDirector.RollGroup(rank, difficulty, GroupTension[i], size, elites < DungeonTuning.MaxElitesPerDungeon ? eliteChance : 0, rng))
                {
                    if (spec.Elite != EliteKind.None) elites++;
                    wave.Enemies.Add(new SiegeEnemyEntry(spec));
                }
            }
            return wave;
        }
    }

    // Who is still to come. Waves come one after another, never two at once, and only EnemiesPerDefender invaders stand for each
    // defender on their feet: the rest of the wave waits, and one comes in for each that falls.
    // Enemies that others call or split into (a slime, a horn) stand in the way of the next ones but are not held back.
    public sealed class SiegeQueue
    {
        public const int EnemiesPerDefender = 2;

        readonly List<SiegeWave> waves;
        readonly List<SiegeEnemyEntry> waiting = new List<SiegeEnemyEntry>(); // of the wave under way
        int current;

        public SiegeQueue(List<SiegeWave> waves)
        {
            if (waves == null || waves.Count == 0) throw new ArgumentException("A siege needs at least one wave.", nameof(waves));
            this.waves = waves;
            waiting.AddRange(waves[0].Enemies);
        }

        public SiegeWave Wave => waves[current];
        public int WaveNumber => current + 1;
        public int TotalWaves => waves.Count;
        public int Waiting => waiting.Count;
        public bool Empty => waiting.Count == 0 && current == waves.Count - 1;

        public static int Limit(int defenders) => EnemiesPerDefender * Math.Max(1, defenders);

        // The next invader to come in now; null when there is no room or nobody left in this wave.
        public SiegeEnemyEntry Next(int standing, int defenders)
        {
            if (waiting.Count == 0 || standing >= Limit(defenders)) return null;
            var next = waiting[0];
            waiting.RemoveAt(0);
            return next;
        }

        // Starts the next wave once this one is over. False while it is not, or when it was the last.
        public bool TryNextWave(int standing)
        {
            if (standing > 0 || waiting.Count > 0 || Empty) return false;
            current++;
            waiting.AddRange(waves[current].Enemies);
            return true;
        }

        // The fight moves to the town: those already inside come first, then whoever had not reached the gate.
        internal void MoveToTown(IEnumerable<SiegeEnemyEntry> inside) => waiting.InsertRange(0, inside);
    }
}

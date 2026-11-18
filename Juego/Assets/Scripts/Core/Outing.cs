using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public static class OutingTuning
    {
        public const int PartySize = 2;
        public const int PericiaBase = 60;
        public const int PericiaPerRank = 5;
        public const int Waves = 3; // 2 ordinary waves and then the boss wave
        public const float WaveBreakSeconds = 4f;
        public const float ReturnDelaySeconds = 3f;
    }

    public enum OutingBlock { None, Viewer, UnskilledClass, Rank }

    // An outing led by the Boss into a dungeon contract with two guild adventurers.
    public sealed class Outing
    {
        public static Outing Current;
        public static OutingReturn PendingReturn;

        public Mission Mission;
        public Adventurer[] Party;
        public int Seed;

        public Outing() { }

        public Outing(Mission mission, Adventurer[] party, int seed)
        {
            Mission = mission;
            Party = party;
            Seed = seed;
        }
    }

    // Carried back from the arena so the guild boots from its save, advances time, and settles or restores the contract.
    public sealed class OutingReturn
    {
        public readonly Outing Outing;
        public readonly bool Won;
        public readonly bool Abandoned;
        public readonly Adventurer[] Fallen;
        public readonly double ElapsedSeconds;

        public OutingReturn(Outing outing, bool won, bool abandoned, Adventurer[] fallen, double elapsedSeconds)
        {
            Outing = outing;
            Won = won;
            Abandoned = abandoned;
            Fallen = fallen ?? Array.Empty<Adventurer>();
            ElapsedSeconds = elapsedSeconds;
        }
    }

    public static class OutingRules
    {
        static readonly WaveKind[] OrdinaryWaves =
        {
            WaveKind.OneSlime, WaveKind.ThreeSlimes, WaveKind.GoblinPack, WaveKind.WolfPack, WaveKind.Mixed, WaveKind.Shaman,
        };

        public static OutingBlock BlockReason(Adventurer a, Mission m, Guild g)
        {
            if (a == null || m == null || g == null) throw new ArgumentNullException();
            if (a.ViewerId != null) return OutingBlock.Viewer;
            if (Array.IndexOf(DuelRules.SkilledClasses, a.Class) < 0) return OutingBlock.UnskilledClass;
            if (!g.CanAccept(a, m)) return OutingBlock.Rank;
            return OutingBlock.None;
        }

        public static bool CanJoin(Adventurer a, Mission m, Guild g) =>
            a != null && m != null && g != null && BlockReason(a, m, g) == OutingBlock.None;

        public static Duelist Companion(Adventurer a)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            return new Duelist
            {
                Class = a.Class,
                Stats = StatRules.Suggested(a.Class, a.Level),
                Skilled = true,
                Pericia = OutingTuning.PericiaBase + OutingTuning.PericiaPerRank * (int)a.Rank,
            };
        }

        // EnemyGenerator.Wave currently has no strength or level input, so waves run unscaled as in free practice.
        public static WaveKind[] Waves(Mission m, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var waves = new WaveKind[OutingTuning.Waves];
            for (int i = 0; i < OutingTuning.Waves - 1; i++)
                waves[i] = OrdinaryWaves[rng.Next(OrdinaryWaves.Length)];
            waves[OutingTuning.Waves - 1] = WaveKind.Boss;
            return waves;
        }
    }
}

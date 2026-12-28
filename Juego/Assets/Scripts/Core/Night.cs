using System;
using System.Linq;

namespace AdventurersGuild.Core
{
    /// <summary>What a night contract finds: things that hunt at night, others asleep in their den, or the dead, stronger in the dark.</summary>
    public enum NightFoe { Awake, Asleep, Undead }

    // The night (approved by the author, 2026-12-27): everything pays more; the undead are harder and pay the most, and what
    // sleeps is easier. A night dungeon has to be closed: whoever is up takes it first, and the guild wakes who is missing.
    public partial class Guild
    {
        public const double NightReward = 1.5, UndeadReward = 1.75;
        public const double NightDifficulty = 1.25, AsleepDifficulty = 0.8; // awake or undead; asleep
        public const int NightWatchParty = 3; // the guild wakes sleepers until this many can go to a night dungeon

        public static double NightPay(NightFoe foe) => foe == NightFoe.Undead ? UndeadReward : NightReward;
        public static double NightDanger(NightFoe foe) => foe == NightFoe.Asleep ? AsleepDifficulty : NightDifficulty;

        /// <summary>A dungeon of the Crown that only opens at night: somebody has to go before it corrupts the land.</summary>
        public static bool IsNightDuty(Mission m) => m != null && m.Night && m.IsDungeon && !m.IsAscension && m.PostedDay > 0;

        // Its own roll, from the contract itself: the shared daily stream stays as it was.
        NightFoe RollNightFoe(Rank tier, string name, double difficulty)
        {
            var foes = Story?.NightEnemies(tier);
            if (foes == null || foes.Count == 0) return NightFoe.Awake;
            int seed = SaveFormat.StableHash(FormattableString.Invariant($"{Seed}/night/{Day}/{Board.Count}/{name}/{difficulty:F6}"));
            return foes[new Random(seed).Next(foes.Count)].NightKind;
        }

        // An errand says who is there: goblins and wolves sleep, slimes and bandits do not.
        static NightFoe NightFoeOf(Errand errand) =>
            errand.Enemies != null && errand.Enemies.Count > 0 && errand.Enemies.All(e => e.Species is ErrandSpecies.Goblin or ErrandSpecies.Wolf)
                ? NightFoe.Asleep : NightFoe.Awake;
    }
}

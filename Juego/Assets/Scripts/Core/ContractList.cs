using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum ContractKind
    {
        Dungeon,
        Job,
        Ascension,
        Gathering
    }

    public readonly struct ContractRow
    {
        public readonly string Name;
        public readonly Rank Rank;
        public readonly ContractKind Kind;
        public readonly int Reward;
        public readonly bool Night;
        public readonly bool BloodMoon;
        public readonly int DaysLeft;
        public readonly int? OpensAtHour;
        public readonly RivalStake Stake;
        public readonly NightFoe NightFoe;

        public ContractRow(string name, Rank rank, ContractKind kind, int reward, bool night, bool bloodMoon, int daysLeft, int? opensAtHour, RivalStake stake = RivalStake.None, NightFoe nightFoe = NightFoe.Awake)
        {
            NightFoe = nightFoe;
            Stake = stake;
            Name = name;
            Rank = rank;
            Kind = kind;
            Reward = reward;
            Night = night;
            BloodMoon = bloodMoon;
            DaysLeft = daysLeft;
            OpensAtHour = opensAtHour;
        }
    }

    // Read-only projection of open Crown contracts on the guild board; never exposes Mission.Difficulty.
    public static class ContractList
    {
        /// <summary>
        /// Builds the sorted list of open contracts on the board for the current guild day and time.
        /// </summary>
        public static List<ContractRow> Build(Guild guild)
        {
            var rows = new List<ContractRow>();
            if (guild == null) return rows;

            int nightOpensAt = Guild.PhaseHours[(int)DayPhase.Night];
            foreach (var m in guild.Board)
            {
                if (m == null || !Shown(m)) continue;

                ContractKind kind = m.IsAscension ? ContractKind.Ascension
                    : m.IsDungeon ? ContractKind.Dungeon
                    : !string.IsNullOrEmpty(m.Gathers) ? ContractKind.Gathering
                    : ContractKind.Job;

                int daysLeft = DaysLeft(guild, m);
                int? opensAt = !guild.Available(m) ? nightOpensAt : (int?)null;

                rows.Add(new ContractRow(
                    m.Name ?? "",
                    m.Rank,
                    kind,
                    m.Reward,
                    m.Night,
                    m.BloodMoon,
                    daysLeft,
                    opensAt,
                    m.Stake,
                    m.NightFoe));
            }

            rows.Sort((a, b) =>
            {
                int cmp = (b.Stake != RivalStake.None).CompareTo(a.Stake != RivalStake.None); // the rival's stakes on top
                if (cmp != 0) return cmp;
                cmp = a.Rank.CompareTo(b.Rank);
                if (cmp != 0) return cmp;
                cmp = b.Reward.CompareTo(a.Reward);
                if (cmp != 0) return cmp;
                return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
            });
            return rows;
        }

        public const int NoDeadline = int.MaxValue; // the guild's own errands stay until taken or cancelled

        // The papers of the board: the Crown's and the guild's own, not a trip somebody makes for themselves.
        public static bool Shown(Mission m) => (m.PostedDay > 0 || m.Custom) && !m.Personal;

        public static int Count(Guild guild) => guild.Board.Count(m => m != null && Shown(m));

        // Days the paper stays: a special Crown contract goes to the rival sooner (Guild.SpecialContractDays), and an errand
        // posted for a letter leaves with it, the dawn after its due day (Guild.ExpireLetters).
        public static int DaysLeft(Guild guild, Mission m) => m.Custom
            ? guild.FindLetter(m.LetterId) is Letter letter ? Math.Max(0, letter.DueDay - guild.Day + 1) : NoDeadline
            : Math.Max(0, (m.Stake == RivalStake.CrownSpecial ? Guild.SpecialContractDays : Guild.ContractDays) - (guild.Day - m.PostedDay));
    }
}

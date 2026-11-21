using System;
using System.Collections.Generic;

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

        public ContractRow(string name, Rank rank, ContractKind kind, int reward, bool night, bool bloodMoon, int daysLeft, int? opensAtHour)
        {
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
                if (m == null || m.PostedDay <= 0 || m.Personal) continue;

                ContractKind kind = m.IsAscension ? ContractKind.Ascension
                    : m.IsDungeon ? ContractKind.Dungeon
                    : !string.IsNullOrEmpty(m.Gathers) ? ContractKind.Gathering
                    : ContractKind.Job;

                int daysLeft = Math.Max(0, Guild.ContractDays - (guild.Day - m.PostedDay));
                int? opensAt = !guild.Available(m) ? nightOpensAt : (int?)null;

                rows.Add(new ContractRow(
                    m.Name ?? "",
                    m.Rank,
                    kind,
                    m.Reward,
                    m.Night,
                    m.BloodMoon,
                    daysLeft,
                    opensAt));
            }

            rows.Sort((a, b) =>
            {
                int cmp = a.Rank.CompareTo(b.Rank);
                if (cmp != 0) return cmp;
                cmp = b.Reward.CompareTo(a.Reward);
                if (cmp != 0) return cmp;
                return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
            });
            return rows;
        }
    }
}

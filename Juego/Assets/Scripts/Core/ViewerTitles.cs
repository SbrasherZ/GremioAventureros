using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public readonly struct ViewerRankingRow
    {
        public readonly string Name;
        public readonly Rank Rank;
        public readonly int Level;
        public readonly int Copper;
        public readonly string Badge;

        public ViewerRankingRow(string name, Rank rank, int level, int copper, string badge)
        {
            Name = name;
            Rank = rank;
            Level = level;
            Copper = copper;
            Badge = badge;
        }
    }

    public static class ViewerTitles
    {
        public static List<ViewerRankingRow> TopByLevel(IEnumerable<Adventurer> adventurers, int max = 5)
        {
            var list = (adventurers ?? Enumerable.Empty<Adventurer>())
                .Where(a => a != null && !string.IsNullOrEmpty(a.ViewerId))
                .OrderByDescending(a => a.Rank)
                .ThenByDescending(a => a.Level)
                .ThenByDescending(a => a.Copper)
                .Take(max)
                .ToList();

            var rows = new List<ViewerRankingRow>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                string badge = i == 0 ? "MVP" : i == 1 ? "II" : i == 2 ? "III" : $"#{i + 1}";
                rows.Add(new ViewerRankingRow(a.ShownName, a.Rank, a.Level, a.Copper, badge));
            }
            return rows;
        }

        public static ViewerRankingRow? Richest(IEnumerable<Adventurer> adventurers)
        {
            var a = (adventurers ?? Enumerable.Empty<Adventurer>())
                .Where(x => x != null && !string.IsNullOrEmpty(x.ViewerId))
                .OrderByDescending(x => x.Copper)
                .FirstOrDefault();
            return a == null ? null : new ViewerRankingRow(a.ShownName, a.Rank, a.Level, a.Copper, "RICO");
        }
    }
}

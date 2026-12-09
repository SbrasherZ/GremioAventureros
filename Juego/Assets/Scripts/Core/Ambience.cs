using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Ambience (approved 2026-12-03): each decorative piece the Boss places adds points; every AmbiencePerHappiness points give
    // every adventurer +1 happiness at dawn, up to MaxAmbienceHappiness. Only the first PiecesCountedPerKind of each kind count.
    // Pieces are named by the Game layer's FurnitureType names; furniture of use (chairs, benches, barrels, crates, racks) and
    // buildings with a rule of their own add nothing.
    // shortcut: there is no online mode yet; when there is, it turns ambience off (the author wants it single-player only).
    public static class AmbienceRules
    {
        public const int PiecesCountedPerKind = 4;
        public const int AmbiencePerHappiness = 20;
        public const int MaxAmbienceHappiness = 3;

        // Outdoors (the draft's numbers).
        public const int FlowerPotAmbience = 1, FlowerPotsAmbience = 2, PlanterAmbience = 2, PlazaBenchAmbience = 2,
            StreetLampAmbience = 2, PlantedTreeAmbience = 3, BannerLampAmbience = 4, FountainAmbience = 8,
            GuildStatueAmbience = 12, EntranceArchAmbience = 15, SmallWellAmbience = 3;
        // Indoors.
        public const int RugAmbience = 1, TorchAmbience = 1, BannerAmbience = 2, BookcaseAmbience = 2, ManaLampAmbience = 2,
            ChandelierAmbience = 4, HearthAmbience = 6;

        static readonly Dictionary<string, int> Points = new Dictionary<string, int>
        {
            ["FlowerPot"] = FlowerPotAmbience, ["FlowerPots"] = FlowerPotsAmbience, ["Planter"] = PlanterAmbience,
            ["PlazaBench"] = PlazaBenchAmbience, ["StreetLamp"] = StreetLampAmbience, ["PlantedTree"] = PlantedTreeAmbience,
            ["BannerLamp"] = BannerLampAmbience, ["Fountain"] = FountainAmbience, ["GuildStatue"] = GuildStatueAmbience,
            ["EntranceArch"] = EntranceArchAmbience,
            ["StoneBench"] = PlazaBenchAmbience, ["StonePlanter"] = PlanterAmbience, ["SmallWell"] = SmallWellAmbience,
            ["Rug"] = RugAmbience, ["Torch"] = TorchAmbience, ["Banner"] = BannerAmbience, ["Bookcase"] = BookcaseAmbience,
            ["ManaLamp"] = ManaLampAmbience, ["Chandelier"] = ChandelierAmbience, ["Hearth"] = HearthAmbience,
        };

        public static int PointsOf(string piece) => piece != null && Points.TryGetValue(piece, out int p) ? p : 0;

        // The ambience of a set of placed pieces, counting at most PiecesCountedPerKind of each kind.
        public static int Of(IEnumerable<string> pieces)
        {
            if (pieces == null) return 0;
            var counted = new Dictionary<string, int>();
            int total = 0;
            foreach (var piece in pieces)
            {
                int p = PointsOf(piece);
                if (p <= 0) continue;
                counted.TryGetValue(piece, out int n);
                if (n >= PiecesCountedPerKind) continue;
                counted[piece] = n + 1;
                total += p;
            }
            return total;
        }

        public static int HappinessPerDay(int ambience) => Math.Clamp(ambience / AmbiencePerHappiness, 0, MaxAmbienceHappiness);

        // Points still missing for the next +1 (0 at the cap).
        public static int ToNextHappiness(int ambience) =>
            HappinessPerDay(ambience) >= MaxAmbienceHappiness ? 0 : AmbiencePerHappiness - Math.Max(0, ambience) % AmbiencePerHappiness;
    }
}

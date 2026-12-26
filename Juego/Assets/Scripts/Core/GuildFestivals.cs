using System;

namespace AdventurersGuild.Core
{
    public static class GuildFestivalTuning
    {
        public const int FeastCopperCost = 250;
        public const int FeastHappinessGain = 18;
        public const int FeastDurationDays = 2;
        public const float FeastXpBonus = 0.10f;
        public const float FeastStaminaRegenBonus = 0.10f;
    }

    public static class GuildFestivals
    {
        public static bool HostFeast(Guild g)
        {
            if (g == null || g.Copper < GuildFestivalTuning.FeastCopperCost) return false;
            g.Copper -= GuildFestivalTuning.FeastCopperCost;
            for (int i = 0; i < g.Adventurers.Count; i++)
            {
                var a = g.Adventurers[i];
                if (a == null) continue;
                a.Happiness = Math.Min(100, a.Happiness + GuildFestivalTuning.FeastHappinessGain);
                a.Hunger = NeedsTuning.Full;
                a.Thirst = NeedsTuning.Full;
                a.StarvedToday = false;
            }
            g.FeastBuffUntilDay = Math.Max(g.FeastBuffUntilDay, g.Day + GuildFestivalTuning.FeastDurationDays);
            return true;
        }

        public static bool FeastActive(Guild g) => g != null && g.FeastBuffUntilDay >= g.Day && g.FeastBuffUntilDay > 0;
    }
}

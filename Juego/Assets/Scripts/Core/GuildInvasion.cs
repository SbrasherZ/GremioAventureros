using System;

namespace AdventurersGuild.Core
{
    public sealed class GuildInvasionResult
    {
        public bool Victory;
        public int DefensePower;
        public int ThreatPower;
        public int ReputationDelta;
        public int CopperDelta;
        public CoreTier ShardTier;
        public int ShardCount;
        public string SummaryEs;
        public string SummaryEn;
    }

    public static class GuildInvasionRules
    {
        public static int ComputeDefensePower(Guild guild, int trophyCount, int dummyCount)
        {
            if (guild == null) return 0;
            int roster = 0;
            for (int i = 0; i < guild.Adventurers.Count; i++)
            {
                var a = guild.Adventurers[i];
                if (a == null) continue;
                roster += 10 + a.Level * 6 + (a.MainHand?.Damage ?? 6);
            }
            int bonus = Math.Min(3, Math.Max(0, trophyCount)) * 18 + Math.Min(3, Math.Max(0, dummyCount)) * 12;
            int total = roster + bonus;
            if (guild.HasLicense(GuildLicense.ArmoredVault))
                total = (int)Math.Round(total * 1.25);
            return total;
        }

        public static int ComputeThreatPower(Guild guild)
        {
            int day = Math.Max(1, guild?.Day ?? 1);
            return 55 + day * 4;
        }

        public static GuildInvasionResult ResolveDefense(Guild guild, int trophyCount, int dummyCount, Random rng)
        {
            var r = rng ?? new Random();
            int def = ComputeDefensePower(guild, trophyCount, dummyCount) + r.Next(0, 26);
            int threat = ComputeThreatPower(guild) + r.Next(0, 20);
            bool won = def >= threat;
            double mult = guild != null && guild.HasLicense(GuildLicense.ImperialGuild) ? 1.20 : 1.0;

            if (won)
            {
                int rep = (int)Math.Round(50 * mult);
                int copper = (int)Math.Round((180 + r.Next(0, 260)) * mult);
                var shardTier = r.NextDouble() < 0.35 ? CoreTier.Epic : CoreTier.Rare;
                if (guild != null)
                {
                    guild.Reputation += rep;
                    guild.Copper += copper;
                }
                return new GuildInvasionResult
                {
                    Victory = true,
                    DefensePower = def,
                    ThreatPower = threat,
                    ReputationDelta = rep,
                    CopperDelta = copper,
                    ShardTier = shardTier,
                    ShardCount = 2,
                    SummaryEs = $"¡Victoria! Defensa ({def}) venció a la horda ({threat}). +{rep} Rep, +{copper}c y +2 {CoreRules.ShardDisplayName(shardTier)}.",
                    SummaryEn = $"Victory! Defense ({def}) crushed the horde ({threat}). +{rep} Rep, +{copper}c and +2 {CoreRules.ShardDisplayName(shardTier, true)}.",
                };
            }

            int repLoss = -15;
            int repair = guild != null ? Math.Min(guild.Copper, 60) : 0;
            if (guild != null)
            {
                guild.Reputation = Math.Max(0, guild.Reputation + repLoss);
                guild.Copper -= repair;
            }
            return new GuildInvasionResult
            {
                Victory = false,
                DefensePower = def,
                ThreatPower = threat,
                ReputationDelta = repLoss,
                CopperDelta = -repair,
                ShardTier = CoreTier.Common,
                ShardCount = 0,
                SummaryEs = $"Invasión contenida con pérdidas ({def} vs {threat}). {repLoss} Rep y -{repair}c en reparaciones.",
                SummaryEn = $"Invasion repelled with losses ({def} vs {threat}). {repLoss} Rep and -{repair}c in repairs.",
            };
        }
    }
}

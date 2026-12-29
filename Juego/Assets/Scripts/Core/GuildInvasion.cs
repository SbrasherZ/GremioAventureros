using System;
using System.Collections.Generic;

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
        public const int GateDefenders = 8; // only so many fit at the gate, so a crowd of beginners is no wall
        public const int DefensePerWallLevel = 20;
        public const int CountedPieces = 3; // only so many boss trophies, and as many dummies, help the defence
        public const int ThreatBase = 120, ThreatPerDay = 8, ThreatPerGuildRank = 60, ThreatPerEscalation = 6;

        // away: who is out on a mission in the scene, where guild.Away is empty (it is filled only to be saved).
        public static int ComputeDefensePower(Guild guild, int trophyCount, int dummyCount, ICollection<Adventurer> away = null)
        {
            if (guild == null) return 0;
            var powers = new List<int>();
            foreach (var a in guild.Adventurers)
                if (a != null && !guild.IsInjured(a) && away?.Contains(a) != true && !guild.Away.Exists(p => p.Members.Contains(a))) powers.Add(10 + a.Level * 6 + (a.MainHand != null ? WeaponHistoryRules.EffectiveDamage(a.MainHand) : 6));
            powers.Sort();
            int roster = guild.WallLevel * DefensePerWallLevel;
            for (int i = Math.Max(0, powers.Count - GateDefenders); i < powers.Count; i++) roster += powers[i];
            int bonus = Math.Min(CountedPieces, Math.Max(0, trophyCount)) * 18 + Math.Min(CountedPieces, Math.Max(0, dummyCount)) * 12;
            int total = roster + bonus + (GuildPetRules.SpecOf(guild.ActivePet)?.InvasionPowerBonus ?? 0);
            if (guild.HasLicense(GuildLicense.ArmoredVault))
                total = (int)Math.Round(total * 1.25);
            return total;
        }

        public static int ComputeThreatPower(Guild guild)
        {
            int day = Math.Max(1, guild?.Day ?? 1);
            return ThreatBase + day * ThreatPerDay + (int)(guild?.Rank ?? Rank.F) * ThreatPerGuildRank + (guild?.SecretInvasionPool ?? 0) * ThreatPerEscalation;
        }

        // The roster meets the horde without the player. Null when none is at the gate: each invasion is resolved once.
        public static GuildInvasionResult ResolveDefense(Guild guild, int trophyCount, int dummyCount, Random rng, ICollection<Adventurer> away = null)
        {
            if (guild == null || !guild.OverflowActive) return null;
            var r = rng ?? new Random();
            int def = ComputeDefensePower(guild, trophyCount, dummyCount, away) + r.Next(0, 26);
            int threat = ComputeThreatPower(guild) + r.Next(0, 20);
            DungeonOverflowRules.EndInvasion(guild);
            bool won = def >= threat;
            double mult = guild.HasLicense(GuildLicense.ImperialGuild) ? GuildLicenseCatalog.ImperialRewardFactor : 1.0;

            if (won)
            {
                int rep = (int)Math.Round(50 * mult);
                int copper = (int)Math.Round((180 + r.Next(0, 260)) * mult);
                var shardTier = r.NextDouble() < 0.35 ? CoreTier.Epic : CoreTier.Rare;
                guild.Earn(rep);
                guild.Copper += copper;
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
            int repair = Math.Min(guild.Copper, 60);
            guild.Earn(repLoss);
            guild.Copper -= repair;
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

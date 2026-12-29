using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public sealed class GuildTournamentBracket
    {
        public const int DefaultPrize = 250, Reputation = 30, CooldownDays = 7;
        bool awarded;

        public readonly List<Adventurer> CurrentRound = new List<Adventurer>();
        public readonly List<Adventurer> NextRound = new List<Adventurer>();
        public readonly List<string> MatchLog = new List<string>();
        public Adventurer Champion { get; private set; }
        public int RoundNumber { get; private set; } = 1;
        public bool IsFinished => Champion != null;
        public int PrizeCopper { get; }

        public GuildTournamentBracket(IReadOnlyList<Adventurer> entrants, int prizeCopper = DefaultPrize)
        {
            PrizeCopper = Math.Max(0, prizeCopper);
            if (entrants == null) return;
            int cap = entrants.Count >= 8 ? 8 : entrants.Count >= 4 ? 4 : entrants.Count;
            for (int i = 0; i < cap; i++)
                if (entrants[i] != null) CurrentRound.Add(entrants[i]);
            if (CurrentRound.Count == 1) Champion = CurrentRound[0];
        }

        public string SimulateNextMatch(Random rng)
        {
            if (IsFinished) return null;
            if (CurrentRound.Count == 0)
            {
                if (NextRound.Count == 1)
                {
                    Champion = NextRound[0];
                    NextRound.Clear();
                    return $"¡CAMPEÓN DEL TORNEO: {Champion.ShownName}!";
                }
                CurrentRound.AddRange(NextRound);
                NextRound.Clear();
                RoundNumber++;
            }
            if (CurrentRound.Count == 1)
            {
                var bye = CurrentRound[0];
                CurrentRound.RemoveAt(0);
                NextRound.Add(bye);
                return $"{bye.ShownName} avanza directo a la siguiente ronda.";
            }

            var a = CurrentRound[0];
            var b = CurrentRound[1];
            CurrentRound.RemoveRange(0, 2);

            double scoreA = FighterPower(a, rng);
            double scoreB = FighterPower(b, rng);
            var winner = scoreA >= scoreB ? a : b;
            var loser = winner == a ? b : a;
            NextRound.Add(winner);

            string line = $"Ronda {RoundNumber}: {winner.ShownName} derrotó a {loser.ShownName}";
            if (CurrentRound.Count == 0 && NextRound.Count == 1)
            {
                Champion = winner;
                NextRound.Clear();
                line += $" · ¡CAMPEÓN: {Champion.ShownName}!";
            }
            MatchLog.Insert(0, line);
            if (MatchLog.Count > 10) MatchLog.RemoveAt(MatchLog.Count - 1);
            return line;
        }

        static double FighterPower(Adventurer a, Random rng)
        {
            double basePwr = (a?.Level ?? 1) * 10.0 + (a?.MainHand != null ? WeaponHistoryRules.EffectiveDamage(a.MainHand) : 8) * 1.5;
            double luck = (rng?.NextDouble() ?? 0.5) * 18.0;
            return basePwr + luck;
        }

        // The guild pays the purse to the champion and gains renown, once per bracket. Returns what the champion got.
        public int AwardChampion(Guild guild)
        {
            if (!IsFinished || guild == null || awarded) return 0;
            awarded = true;
            int purse = Math.Clamp(guild.Copper, 0, PrizeCopper);
            guild.Copper -= purse;
            Champion.Copper += purse;
            guild.Earn(Reputation);
            guild.NextTournamentDay = guild.Day + CooldownDays;
            return purse;
        }

        public static bool CanHold(Guild guild) =>
            guild != null && guild.Adventurers.Count >= 4 && guild.Day >= guild.NextTournamentDay && guild.Copper >= DefaultPrize;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // «Hablar» with an adventurer (author request 2026-12-05): they tell what they did today, what they want to do, or
    // something random, as Narrative chatter lines (moments talk_*). The first talk of each day raises the relation with
    // the player by one.
    public static class PlayerTalk
    {
        public const int DailyRelationGain = 1;
        public const int ColdRelation = Guild.HandshakeRefuseRelation; // at or under it they answer curtly, whatever they did
        public const double TodayChance = 0.7;  // with something lived today, how often they tell it
        public const double MoodChance = 0.4;   // in a mood, how often it is what they talk about first
        public const double WantsChance = 0.6;  // otherwise, how often they tell a plan, a goal or a need over something random

        static readonly Dictionary<MemoryKind, string> TodayMoments = new Dictionary<MemoryKind, string>
        {
            [MemoryKind.MissionWon] = "talk_won",
            [MemoryKind.MissionLost] = "talk_lost",
            [MemoryKind.NearDeath] = "talk_neardeath",
            [MemoryKind.Duel] = "talk_duel",
            [MemoryKind.FriendDied] = "talk_frienddied",
            [MemoryKind.Purchase] = "talk_purchase",
        };

        // The chatter moment and its slots ({M} place, {X} who or what, {N} copper missing).
        public static (string moment, Dictionary<string, string> slots) Topic(Guild guild, Adventurer a, Random rng)
        {
            var slots = new Dictionary<string, string>();
            if (guild.RelationWithPlayer(a) <= ColdRelation) return ("talk_cold", slots);

            var (mood, moodSlots) = guild.MoodLine(a);
            if (mood != null && rng.NextDouble() < MoodChance) return (mood, moodSlots);

            var today = a.Memories?.Entries
                .Where(m => m.HeardFrom == null && m.Day == guild.Day && TodayMoments.ContainsKey(m.Kind))
                .OrderByDescending(m => m.Weight).FirstOrDefault();
            if (today != null && rng.NextDouble() < TodayChance)
            {
                slots["M"] = string.IsNullOrEmpty(today.Place) ? "la misión" : new TalkContext(guild, a).PlaceWords(today.Place);
                slots["X"] = today.Other == Memory.BossId ? TalkContext.BossWord : guild.ShownNameOf(today.Other) ?? "alguien";
                return (TodayMoments[today.Kind], slots);
            }

            if (rng.NextDouble() < WantsChance)
            {
                if (guild.GoalMoment(a) is string own && a.Drive.Goal != GoalKind.Home) return (own, guild.DriveSlots(a));
                var wants = new List<string> { "talk_plan" };
                var (goal, missing) = new TalkContext(guild, a).Goal();
                if (goal != null && missing > 0)
                {
                    wants.Add("talk_goal");
                    slots["X"] = goal;
                    slots["N"] = Currency.Format(missing);
                }
                if (a.Hunger < NeedsTuning.EatBelow) wants.Add("talk_hungry");
                if (a.Thirst < NeedsTuning.DrinkBelow) wants.Add("talk_thirsty");
                return (wants[rng.Next(wants.Count)], slots);
            }
            return ("talk_random", slots);
        }

        // True when this talk raised the relation: the first one of the day with this adventurer.
        public static bool CountTalk(Guild guild, Adventurer a)
        {
            if (a.TalkedDay == guild.Day) return false;
            a.TalkedDay = guild.Day;
            if (guild.PlayerAdventurer is Adventurer me) guild.SetAffinity(me, a, guild.Affinity(me, a) + DailyRelationGain);
            else Guild.AddBossRelation(a, DailyRelationGain);
            return true;
        }
    }
}

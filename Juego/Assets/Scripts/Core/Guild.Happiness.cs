using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Adventurer happiness (approved 2026-12-02): 0..100 per adventurer, the only reason to leave the guild on their own.
    // It starts at StartHappiness, each dawn moves HappinessDailyDrift toward HappinessRest, and events push it up or down.
    // At 0 they leave at the next dawn (a counter snub that empties it sends them off at once, Game side); a Loyal one stays.
    // The Boss's commission has no effect yet (it waits for the Boss's own commission).
    public partial class Guild
    {
        public const int MaxHappiness = 100, StartHappiness = 60, HappinessRest = 50, HappinessDailyDrift = 1;
        public const int DiscontentHappiness = 20; // at or under it the card says «descontento/a» and they grumble once

        // Events, in happiness points (positive: up, negative: down).
        public const int SuccessHappiness = 2, SuccessAboveRankHappiness = 4;
        public const int RankUpHappiness = 8;
        public const int OwnHomeHappiness = 10;
        public const int NewCoupleHappiness = 5;
        public const int FriendDayHappiness = 1, MaxFriendsCounted = 2;   // per day, per friend in the guild (up to the cap)
        public const int FailureHappiness = -2;
        public const int WeaponLostHappiness = -5;                         // nothing loses an NPC's weapon yet (NoteWeaponLost)
        public const int NearDeathHappiness = -3;
        public const int RejectedHappiness = -3;                           // the Boss turned their request down (Q)
        public const int SnubHappiness = -15;                              // ignored at the counter until they gave up
        public const int GrudgeForgetDays = 7; // each week everyone forgets one time they were ignored at the counter
        public const int FriendDiedHappiness = -10;                        // a friend or their partner died
        public const int HungryDayHappiness = -2;                          // a day they went hungry or thirsty (IsStarving)
        public const int RivalDayHappiness = -1, MaxRivalsCounted = 2;     // per day, per rival in the guild (up to the cap)
        public const int AngryAtBossDayHappiness = -1;                     // per day with BossRelation at AngryRelation or under

        // Traits.
        public const double LoyalLossFactor = 0.5, SpitefulSnubFactor = 1.5, GluttonHungerFactor = 2.0;
        public const double OptimistLossFactor = 0.75, DoomsayerGainFactor = 0.75;
        public const string LoyalTrait = "loyal", SpitefulTrait = "spiteful", GluttonTrait = "glutton",
            OptimistTrait = "optimist", DoomsayerTrait = "doomsayer", LonerTrait = "loner";

        public enum HappinessCause { Plain, Snub, Rejected, Hunger }

        // The decorations' ambience (AmbienceRules), set by the Game layer from the placed pieces; not saved (the pieces are).
        public int Ambience;

        // Applies one event to someone's happiness with their traits; returns the change actually made. The player's own
        // character has no happiness to move.
        public int AddHappiness(Adventurer a, int points, HappinessCause cause = HappinessCause.Plain)
        {
            if (a == null || points == 0 || a == PlayerAdventurer) return 0;
            double p = points;
            if (p < 0)
            {
                if (HasTrait(a, LoyalTrait)) p *= LoyalLossFactor;
                if (HasTrait(a, OptimistTrait)) p *= OptimistLossFactor;
                if ((cause == HappinessCause.Snub || cause == HappinessCause.Rejected) && HasTrait(a, SpitefulTrait)) p *= SpitefulSnubFactor;
                if (cause == HappinessCause.Hunger && HasTrait(a, GluttonTrait)) p *= GluttonHungerFactor;
            }
            else if (HasTrait(a, DoomsayerTrait)) p *= DoomsayerGainFactor;
            int delta = (int)Math.Round(p, MidpointRounding.AwayFromZero);
            if (delta == 0) delta = Math.Sign(points); // a weighted event still counts a point
            int before = a.Happiness;
            a.Happiness = Math.Clamp(a.Happiness + delta, 0, MaxHappiness);
            return a.Happiness - before;
        }

        public static bool IsDiscontent(Adventurer a) => a != null && a.Happiness <= DiscontentHappiness;

        // Empty and not Loyal: they go. The player's own character never does.
        public bool WantsToLeave(Adventurer a) => a != null && a != PlayerAdventurer && a.Happiness <= 0 && !HasTrait(a, LoyalTrait);

        // Ignored at the counter: a grudge (DoorKnock still reads it) and SnubHappiness. Returns true when that empties them
        // and they want to leave now.
        public bool Snub(Adventurer a)
        {
            if (a == null) return false;
            a.Grudges++;
            AddHappiness(a, SnubHappiness, HappinessCause.Snub);
            Feel(a, MoodCause.Snubbed);
            return WantsToLeave(a);
        }

        public void NoteRejected(Adventurer a)
        {
            AddHappiness(a, RejectedHappiness, HappinessCause.Rejected);
            Feel(a, MoodCause.Refused);
        }

        public void NoteWeaponLost(Adventurer a) => AddHappiness(a, WeaponLostHappiness);

        // Kept for the next dawn: whoever went hungry or thirsty at some point today (not saved: a reload forgets it).
        void NoteStarving(Adventurer a)
        {
            if (a != null && a.IsStarving) a.StarvedToday = true;
        }

        int CountRelations(Adventurer a, bool friends, int cap)
        {
            int n = 0;
            foreach (var b in Adventurers)
            {
                if (b == null || b == a) continue;
                int f = Affinity(a, b);
                if (friends ? f >= FriendAffinity : f <= RivalAffinity) n++;
                if (n >= cap) break;
            }
            return n;
        }

        // At dawn: drift toward rest, then the day's lasting things (hunger, friends, rivals, anger at the Boss, ambience); whoever is
        // empty and not Loyal leaves through Depart, and a Loyal one at 0 says it stays.
        void UpdateHappiness(Dawn dawn)
        {
            var leavers = new List<Adventurer>();
            foreach (var a in Adventurers)
            {
                if (a == null || a == PlayerAdventurer) continue;
                bool emptied = a.Happiness <= 0; // during the day: the drift does not save them
                if (a.Happiness > HappinessRest) a.Happiness = Math.Max(HappinessRest, a.Happiness - HappinessDailyDrift);
                else if (a.Happiness < HappinessRest) a.Happiness = Math.Min(HappinessRest, a.Happiness + HappinessDailyDrift);
                if (a.StarvedToday) AddHappiness(a, HungryDayHappiness, HappinessCause.Hunger);
                a.StarvedToday = false;
                if (a.Grudges > 0 && Day % GrudgeForgetDays == 0) a.Grudges--;
                if (!HasTrait(a, LonerTrait))
                {
                    int friends = CountRelations(a, true, MaxFriendsCounted);
                    if (friends > 0) AddHappiness(a, FriendDayHappiness * friends);
                    int rivals = CountRelations(a, false, MaxRivalsCounted);
                    if (rivals > 0) AddHappiness(a, RivalDayHappiness * rivals);
                }
                if (IsAngryAtBoss(a)) AddHappiness(a, AngryAtBossDayHappiness);
                int decor = AmbienceRules.HappinessPerDay(Ambience);
                if (decor > 0) AddHappiness(a, decor);
                if (!emptied && a.Happiness > 0) continue;
                if (HasTrait(a, LoyalTrait)) dawn?.StayedLoyal.Add(a);
                else leavers.Add(a);
            }
            foreach (var a in leavers)
            {
                if (!Depart(a)) continue;
                dawn?.Left.Add(a);
                Log?.Add(LogTab.Social, Day, Hour, a.Name, $"{a.ShownName} deja el gremio: no es feliz aquí");
            }
        }
    }
}

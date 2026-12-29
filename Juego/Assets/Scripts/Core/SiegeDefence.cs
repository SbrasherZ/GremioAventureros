using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Who stands with the player in a siege, and what it leaves them with. Everyone at the guild who is fit fights, those about to
    // leave on a mission too: their departure waits until the siege is over. Whoever is already out of the guild does not come.
    public static class SiegeDefenceRules
    {
        public static bool CanDefend(Guild g, Adventurer a) =>
            g != null && a != null && a != g.PlayerAdventurer && !a.ClassPending && !g.IsInjured(a)
            && Array.IndexOf(DuelRules.SkilledClasses, a.Class) >= 0;

        public static List<Adventurer> Defenders(Guild g, ICollection<Adventurer> outside) =>
            g == null ? new List<Adventurer>() : g.Adventurers.Where(a => CanDefend(g, a) && outside?.Contains(a) != true).ToList();

        // The hall boots from the save made on the way to the gate: names, unique in a guild, tell who is who there.
        // Time went by for the groups out of the guild. Those that were leaving go on from where they were, without whoever fell;
        // when too few are left, their contract goes back to the board.
        public static List<Mission> ResumeAway(Guild g, SiegeSession siege)
        {
            var cancelled = new List<Mission>();
            if (g == null || siege == null) return cancelled;
            var fallen = siege.Fallen;
            for (int i = g.Away.Count - 1; i >= 0; i--)
            {
                var party = g.Away[i];
                if (party.Members.Exists(a => siege.OnTheRoad.Contains(a.Name)))
                {
                    party.RemainingSeconds = Math.Max(0, party.RemainingSeconds - siege.Seconds);
                    continue;
                }
                if (party.Members.RemoveAll(a => fallen.Contains(a.Name)) == 0) continue;
                if (party.Members.Count >= Math.Max(1, party.Mission.MinParty)) continue;
                g.Away.RemoveAt(i);
                if (party.Mission.Personal) continue;
                cancelled.Add(party.Mission);
                g.Reserved.Remove(party.Mission);
                if (!g.Board.Contains(party.Mission)) g.Board.Add(party.Mission);
            }
            return cancelled;
        }

        // Those who fell are badly hurt, as on a mission that went wrong. Nobody dies in a siege, not even in hardcore.
        public static List<Adventurer> LayUp(Guild g, ICollection<string> fallen)
        {
            var hurt = g == null || fallen == null ? new List<Adventurer>() : g.Adventurers.FindAll(a => a != g.PlayerAdventurer && fallen.Contains(a.Name)); // the player may share a name with a defender
            foreach (var a in hurt) g.Injure(a);
            return hurt;
        }
    }

    public sealed partial class Guild
    {
        // Badly hurt, an adventurer stays in bed until healed; up only when there is nothing left at hand to eat or drink.
        public bool KeepsToBed(Adventurer a) =>
            IsInjured(a) && a != PlayerAdventurer
            && !(a.Hunger < NeedsTuning.EatBelow && a.Bread <= 0) && !(a.Thirst < NeedsTuning.DrinkBelow && a.Water <= 0);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What a level gives to choose (DECISIONES.md, 2026-11-30): the class's first skill is fixed, levels 3, 6 and 10 each pick one
    // of its three middle skills, the ultimate comes at 15; and one passive point per level.
    public static class ProgressionTuning
    {
        public const bool FreeReassign = true; // the beta: skills and passives are reassigned for free inside the guild
        public static readonly int[] OldUnlockLevels = { 1, 4, 8, 12, 15 }; // before save version 67: each skill came by itself
    }

    public static class SkillChoice
    {
        // The skills a class chooses from: every one but its first and its ultimate.
        public static SkillRecipe[] Options(AdventurerClass c)
        {
            var all = DuelRules.Skills(c);
            return all.Skip(1).Take(all.Length - 2).ToArray();
        }

        // How many choices a level has given.
        public static int Earned(int level)
        {
            int n = 0;
            for (int i = 1; i < SkillTuning.UnlockLevels.Length - 1; i++) if (level >= SkillTuning.UnlockLevels[i]) n++;
            return n;
        }

        // Only ids of the class's options, each once and in the same order, at most max of them.
        public static List<string> Clean(AdventurerClass c, IEnumerable<string> picks, int max = int.MaxValue)
        {
            var options = Options(c);
            return (picks ?? Enumerable.Empty<string>()).Where(id => Array.Exists(options, r => r.Id == id)).Distinct().Take(max).ToList();
        }

        // The five key slots: the fixed skill, the picks in the order they were made, the options still unpicked, the ultimate.
        public static SkillRecipe[] Order(AdventurerClass c, IEnumerable<string> picks)
        {
            var all = DuelRules.Skills(c);
            var options = Options(c);
            var chosen = Clean(c, picks).ConvertAll(id => Array.Find(options, r => r.Id == id));
            return new[] { all[0] }.Concat(chosen).Concat(options.Except(chosen)).Append(all[all.Length - 1]).ToArray();
        }

        // The skills in use at a level, in key order.
        public static SkillRecipe[] Known(AdventurerClass c, int level, IEnumerable<string> picks)
        {
            var order = Order(c, picks);
            int chosen = Math.Min(Earned(level), Clean(c, picks).Count);
            return order.Where((r, i) => i == order.Length - 1 ? level >= SkillTuning.UnlockLevels[i] : i <= chosen).ToArray();
        }

        // What an NPC or a viewer knows: their picks from an old save, then their own order of the rest, by the person's seed.
        public static SkillRecipe[] Known(Adventurer a) => Known(a.Class, a.Level, AutoPicks(a));

        public static List<string> AutoPicks(Adventurer a)
        {
            var picks = Clean(a.Class, a.SkillPicks);
            var rng = new Random(SaveFormat.StableHash($"{a.ViewerId ?? a.Name}/skills"));
            // Stealth last: NPCs cannot use it yet (DuelRules.SkillEligible).
            picks.AddRange(Options(a.Class).Where(r => !picks.Contains(r.Id)).OrderBy(r => r.Has(SkillEffectKind.Stealth)).ThenBy(_ => rng.Next()).Select(r => r.Id).ToList());
            return picks;
        }

        // What a level had already given before save version 67, in the same key order: nobody loses a skill.
        public static List<string> Legacy(AdventurerClass c, int level) =>
            Options(c).Where((r, i) => level >= ProgressionTuning.OldUnlockLevels[i + 1]).Select(r => r.Id).ToList();
    }

    public static class PassivePlan
    {
        // An NPC's or a viewer's passives: their class's, then the general ones, each in their own order and to its last rank
        // before the next. It never takes back a point as the level rises.
        public static PassiveBuild For(Adventurer a)
        {
            var b = new PassiveBuild(PassiveTuning.PointsAt(a.Level));
            b.SetClass(a.Class);
            var rng = new Random(SaveFormat.StableHash($"{a.ViewerId ?? a.Name}/passives"));
            foreach (var d in PassiveCatalog.All.Where(d => b.Usable(d.Id)).OrderBy(d => d.Class == null).ThenBy(_ => rng.Next()))
                while (b.Rank(d.Id) < PassiveTuning.Ranks)
                    if (!b.Raise(d.Id)) return b;
            return b;
        }
    }

    public partial class Guild
    {
        // The player's chosen skills (ids of SkillChoice.Options, in the order of keys 2 to 4) and passives, as the Boss or an adventurer.
        public readonly List<string> PlayerSkillPicks = new List<string>();
        readonly PassiveBuild playerPassives = new PassiveBuild(0);

        public PassiveBuild PlayerPassives
        {
            get
            {
                if (playerPassives.Class != PlayerClass) playerPassives.SetClass(PlayerClass);
                playerPassives.Points = ClassPending ? 0 : PassiveTuning.PointsAt(PlayerStats.Level);
                return playerPassives;
            }
        }

        public int PendingSkillChoices => ClassPending ? 0 : Math.Max(0, SkillChoice.Earned(PlayerStats.Level) - PlayerSkillPicks.Count);

        // Final, except for a reassignment.
        public bool ChooseSkill(string id)
        {
            if (PendingSkillChoices == 0 || PlayerSkillPicks.Contains(id) || !Array.Exists(SkillChoice.Options(PlayerClass), r => r.Id == id)) return false;
            PlayerSkillPicks.Add(id);
            return true;
        }

        // The arena runs on the departing guild's own objects while the guild boots again from the save made at departure: on the
        // way back this guild takes the Boss's pack, stats, skills and passives from that one, as they are now (nothing spent twice).
        public void AdoptBossFrom(Guild away)
        {
            if (away == null || away == this) return;
            ClassPending = away.ClassPending;
            BossClass = away.BossClass;
            if (PlayerAdventurer is Adventurer me && away.PlayerAdventurer is Adventurer awayMe)
            {
                me.ClassPending = awayMe.ClassPending;
                me.Class = awayMe.Class;
                me.Hunger = awayMe.Hunger; // what was eaten and drunk there took effect there
                me.Thirst = awayMe.Thirst;
                me.FoodBuff.CopyFrom(awayMe.FoodBuff);
            }
            BossHunger = away.BossHunger;
            BossThirst = away.BossThirst;
            BossFoodBuff.CopyFrom(away.BossFoodBuff);
            PlayerGear.CopyFrom(away.PlayerGear);
            PlayerStats = away.PlayerStats.Copy();
            PlayerSkillPicks.Clear();
            PlayerSkillPicks.AddRange(away.PlayerSkillPicks);
            PlayerPassives.Load(away.PlayerPassives.Ranks());
            Bestiary.Load(new List<BestiaryEntry>(away.Bestiary.Entries.Values));
        }

        // The Game layer offers it only inside the guild.
        public bool ReassignSkills()
        {
            if (!ProgressionTuning.FreeReassign || PlayerSkillPicks.Count == 0) return false;
            PlayerSkillPicks.Clear();
            return true;
        }

        public bool ReassignPassives()
        {
            if (!ProgressionTuning.FreeReassign || PlayerPassives.Spent == 0) return false;
            PlayerPassives.Clear();
            return true;
        }
    }
}

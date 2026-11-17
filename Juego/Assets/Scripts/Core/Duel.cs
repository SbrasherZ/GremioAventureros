using System;

namespace AdventurersGuild.Core
{
    // The arena's duel (key V): two adventurers of random classes, at one shared random level, each with its own high Pericia,
    // their points spent by their class's typical build (StatRules.Suggested). Rolled here, fought by the arena's enemy AI.
    public static class DuelTuning
    {
        public const int MinLevel = 10, MaxLevel = 100;
        public const int MinPericia = 70, MaxPericia = 100;
    }

    public sealed class Duelist
    {
        public AdventurerClass Class;
        public int Pericia;
        public StatBlock Stats;

        // The stat its blows scale with: the class's largest share, but a Knight's largest is Constitution and it hits with Strength.
        public Stat MainStat => Class == AdventurerClass.Knight ? Stat.Strength : StatTuning.ClassShares[(int)Class][0].stat;
        public bool Caster => Class is AdventurerClass.Sorcerer or AdventurerClass.Warlock or AdventurerClass.Healer;
    }

    public static class DuelRules
    {
        public static readonly AdventurerClass[] Classes = (AdventurerClass[])Enum.GetValues(typeof(AdventurerClass));

        // Both at the same level; class and Pericia rolled for each.
        public static (Duelist a, Duelist b) Roll(Random r)
        {
            int level = r.Next(DuelTuning.MinLevel, DuelTuning.MaxLevel + 1);
            Duelist One()
            {
                var c = Classes[r.Next(Classes.Length)];
                return new Duelist { Class = c, Pericia = r.Next(DuelTuning.MinPericia, DuelTuning.MaxPericia + 1), Stats = StatRules.Suggested(c, level) };
            }
            var a = One();
            return (a, One());
        }

        // How it fights, borrowing a goblin's combos (EnemyCatalog.GoblinCombos): heavy swings, two daggers, bare fists, a shot.
        // shortcut: casters use the archer's shot as a bolt (no spells, no mana); give them their own once enemies cast.
        public static GoblinWeapon Style(AdventurerClass c) => c switch
        {
            AdventurerClass.Warrior or AdventurerClass.Knight => GoblinWeapon.Club,
            AdventurerClass.Thief => GoblinWeapon.Daggers,
            AdventurerClass.Brawler => GoblinWeapon.None,
            _ => GoblinWeapon.Bow,
        };
    }
}

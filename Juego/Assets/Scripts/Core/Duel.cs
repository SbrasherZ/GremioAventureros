using System;

namespace AdventurersGuild.Core
{
    // The arena's duel (key V): two adventurers of random classes, at one shared random level, each with its own high Pericia,
    // their points spent by their class's typical build (StatRules.Suggested). Rolled here, fought by the arena's enemy AI.
    public static class DuelTuning
    {
        public const int MinLevel = 10, MaxLevel = 100;
        public const int MinPericia = 70, MaxPericia = 100;

        // How a duelist fights (EnemyMind.ChooseCombo, StepIn, Decide). Chances run linearly from Pericia 1 to 100.
        public const double HeavyOpenerChance = 0.2;                       // a heavy combo instead of a chain of basics
        public const double GuardChanceMin = 0.2, GuardChanceMax = 0.5;    // raising its guard against a basic it sees coming
        public const float ShieldShotChanceMin = 0.4f, ShieldShotChanceMax = 0.7f; // a knight getting its shield in front of a shot
        public const double DodgeShotChanceMin = 0.2, DodgeShotChanceMax = 0.6; // a sidestep out of a shot's way as it is loosed
        public const float ShooterCooldownFactor = 0.5f;                   // shooters and casters keep the shots coming
        public const double StepInChanceMin = 0.1, StepInChanceMax = 0.5;  // a quick step in when just out of reach, per check
        public const double StepInCheckSeconds = 0.5, StepInCooldown = 2.5;
        public const float StepInMinGap = 0.4f, StepInMaxGap = 2.2f;       // metres short of its reach where a step in pays
        public const double StepAroundShare = 0.5;                         // Veteran and up: share of steps taken in and around, to the side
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

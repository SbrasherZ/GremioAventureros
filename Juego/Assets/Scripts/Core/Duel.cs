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

        // Skilled duelists (key B): recipe damage for 100 % before DamageFactor, chance to pick an eligible skill, fallback range.
        public const float WarriorSkillPower = 9, MarksmanSkillPower = 8, SorcererSkillPower = 8;
        public const double SkillChance = 0.5;
        public const float FallBackWithin = 4;                             // metres within which a backward dash is sensible
        public const float BuffWindup = 0.15f, BuffRecovery = 0.15f;       // self-buff skills with no damage (war_cry)
        public const float BuffWithin = 5;                                 // metres within which a self-buff is worth casting
    }

    // Companion party behavior and default arena roll (Core/Duel.cs).
    public static class AllyTuning
    {
        public const float RetargetSeconds = 1f;
        public const float RetargetMargin = 2f;
        public const float FollowDistance = 4f;
        public const int DefaultLevel = 30;
        public const int DefaultPericia = 80;
    }

    public sealed class Duelist
    {
        public AdventurerClass Class;
        public int Pericia;
        public StatBlock Stats;
        public bool Skilled;

        // The stat its blows scale with: the class's largest share, but a Knight's largest is Constitution and it hits with Strength.
        public Stat MainStat => Class == AdventurerClass.Knight ? Stat.Strength : StatTuning.ClassShares[(int)Class][0].stat;
        public bool Caster => Class is AdventurerClass.Sorcerer or AdventurerClass.Warlock or AdventurerClass.Healer;
    }

    public static class DuelRules
    {
        public static readonly AdventurerClass[] Classes = (AdventurerClass[])Enum.GetValues(typeof(AdventurerClass));
        public static readonly AdventurerClass[] SkilledClasses = { AdventurerClass.Warrior, AdventurerClass.Marksman, AdventurerClass.Sorcerer };

        // Both at the same level; class and Pericia rolled for each.
        public static (Duelist a, Duelist b) Roll(Random r) => RollFrom(r, Classes, false);

        public static (Duelist a, Duelist b) RollSkilled(Random r) => RollFrom(r, SkilledClasses, true);

        public static Duelist[] RollParty(Random r, int count = 2)
        {
            var members = new Duelist[count];
            for (int i = 0; i < count; i++)
            {
                var c = SkilledClasses[r.Next(SkilledClasses.Length)];
                members[i] = new Duelist
                {
                    Class = c,
                    Pericia = AllyTuning.DefaultPericia,
                    Stats = StatRules.Suggested(c, AllyTuning.DefaultLevel),
                    Skilled = true,
                };
            }
            return members;
        }

        static (Duelist a, Duelist b) RollFrom(Random r, AdventurerClass[] pool, bool skilled)
        {
            int level = r.Next(DuelTuning.MinLevel, DuelTuning.MaxLevel + 1);
            Duelist One()
            {
                var c = pool[r.Next(pool.Length)];
                return new Duelist { Class = c, Pericia = r.Next(DuelTuning.MinPericia, DuelTuning.MaxPericia + 1), Stats = StatRules.Suggested(c, level), Skilled = skilled };
            }
            var a = One();
            return (a, One());
        }

        // How it fights, borrowing a goblin's combos (EnemyCatalog.GoblinCombos): heavy swings, two daggers, bare fists, a shot,
        // or a magic focus for a Skilled Sorcerer.
        // shortcut: unskilled casters use the archer's shot as a bolt (no spells, no mana); Skilled Sorcerers cast with Focus.
        public static GoblinWeapon Style(Duelist d) => Style(d.Class, d.Skilled);

        public static GoblinWeapon Style(AdventurerClass c, bool skilled = false)
        {
            if (skilled && c == AdventurerClass.Sorcerer) return GoblinWeapon.Focus;
            return c switch
            {
                AdventurerClass.Warrior or AdventurerClass.Knight => GoblinWeapon.Club,
                AdventurerClass.Thief => GoblinWeapon.Daggers,
                AdventurerClass.Brawler => GoblinWeapon.None,
                _ => GoblinWeapon.Bow,
            };
        }

        public static SkillRecipe[] Skills(AdventurerClass c) => c switch
        {
            AdventurerClass.Warrior => SkillCatalog.Warrior,
            AdventurerClass.Marksman => SkillCatalog.Marksman,
            AdventurerClass.Sorcerer => SkillCatalog.Sorcerer,
            _ => Array.Empty<SkillRecipe>(),
        };

        public static float SkillPower(AdventurerClass c) => c switch
        {
            AdventurerClass.Warrior => DuelTuning.WarriorSkillPower,
            AdventurerClass.Marksman => DuelTuning.MarksmanSkillPower,
            AdventurerClass.Sorcerer => DuelTuning.SorcererSkillPower,
            _ => 0,
        };

        // Whether a skill step's shape/dash/buff makes sense at this distance to the foe.
        public static bool SkillEligible(EnemyAttack step, float distance, BuffSet buffs, float rangeFactor = 1)
        {
            var r = step.Recipe;
            if (r == null) return false;
            float reach = step.Reach * rangeFactor;
            if (step.Dash > 0) return distance > reach && distance <= step.Dash + reach;
            if (step.Dash < 0) return distance <= DuelTuning.FallBackWithin;
            if (r.Shape == SkillShape.Self)
            {
                if (step.Grants == null || distance > DuelTuning.BuffWithin) return false;
                foreach (var b in step.Grants) if (!buffs.Has(b)) return true;
                return false;
            }
            if (r.Shape == SkillShape.Area) return distance <= step.Radius;
            return distance <= reach;
        }
    }
}

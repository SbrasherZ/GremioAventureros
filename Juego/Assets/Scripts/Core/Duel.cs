using System;
using System.Collections.Generic;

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
        // Caster recipe percentages were halved on 2026-11-22, so their power doubles.
        public const float WarriorSkillPower = 9, KnightSkillPower = 9, BrawlerSkillPower = 8, ThiefSkillPower = 8, MarksmanSkillPower = 8, SorcererSkillPower = 16, WarlockSkillPower = 16, HealerSkillPower = 16;
        public const float WarlockBloodPriceMinLifeShare = 0.60f;            // companion Warlock uses life-cost skills only above 60 % health
        public const double SkillChance = 0.5;
        public const float FallBackWithin = 4;                             // metres within which a backward dash is sensible
        public const float BuffWindup = 0.15f, BuffRecovery = 0.15f;       // self-buff skills with no damage (war_cry)
        public const float BuffWithin = 5;                                 // metres within which a self-buff is worth casting
        public const float BarrierWithin = 12;                             // metres within which a caster raises its own barrier
    }

    // Companion party behavior and default arena roll (Core/Duel.cs).
    public static class AllyTuning
    {
        public const float RetargetSeconds = 1f;
        public const float RetargetMargin = 2f;
        public const float FollowDistance = 4f;
        public const int DefaultLevel = 30;
        public const int DefaultPericia = 80;
        public const float EngageRadius = 15f;        // a companion goes for awake hostiles this close to the player (decision 2026-12-08)
        public const float PlayerFocusSeconds = 4f;   // the player's last blow marks that enemy as the party's focus this long
    }

    // Which hostile a companion goes for, best first (decision 2026-12-08). Lower tier wins; nearest breaks ties; None: stay
    // with the player. A tank (the Knight) first takes what attacks someone else, to provoke it.
    public static class AllyTargetRules
    {
        public const int None = int.MaxValue;

        public static int Tier(bool tank, bool attacksMe, bool attacksMate, bool attacksPlayer, bool playerFocus, bool nearPlayer)
        {
            if (tank)
            {
                if (attacksMate || attacksPlayer) return 0;
                if (attacksMe) return 1;
            }
            else
            {
                if (attacksMe) return 0;
                if (attacksMate) return 1;
            }
            if (playerFocus) return 2;
            if (nearPlayer) return 3;
            return None;
        }
    }

    public sealed class Duelist
    {
        public AdventurerClass Class;
        public int Pericia;
        public StatBlock Stats;
        public bool Skilled;
        public SkillRecipe[] Known;   // the skills it knows; null: its class's, by level (a duelist rolled for the arena)
        public PassiveBuild Passives; // null: none
        public Adventurer Who; // the guild's adventurer it is (worn armour and look); null: rolled for the arena

        // The stat its blows scale with: the class's largest share, but a Knight's largest is Constitution and it hits with Strength.
        public Stat MainStat => Class == AdventurerClass.Knight ? Stat.Strength : StatTuning.ClassShares[(int)Class][0].stat;
        public SkillRecipe[] Skills => Known ?? DuelRules.Skills(Class, Stats?.Level ?? StatTuning.MinLevel);
        public bool Caster => Class is AdventurerClass.Sorcerer or AdventurerClass.Warlock or AdventurerClass.Healer;
    }

    public static class DuelRules
    {
        public static readonly AdventurerClass[] Classes = (AdventurerClass[])Enum.GetValues(typeof(AdventurerClass));
        public static readonly AdventurerClass[] SkilledClasses = { AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Brawler, AdventurerClass.Thief, AdventurerClass.Marksman, AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer };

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
        // or a magic focus for a Skilled Sorcerer, Warlock or Healer.
        // shortcut: unskilled casters use the archer's shot as a bolt (no spells, no mana); Skilled casters cast with Focus.
        public static GoblinWeapon Style(Duelist d) => Style(d.Class, d.Skilled);

        public static GoblinWeapon Style(AdventurerClass c, bool skilled = false)
        {
            if (skilled && c is AdventurerClass.Sorcerer or AdventurerClass.Warlock or AdventurerClass.Healer) return GoblinWeapon.Focus;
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
            AdventurerClass.Knight => SkillCatalog.Knight,
            AdventurerClass.Brawler => SkillCatalog.Brawler,
            AdventurerClass.Thief => SkillCatalog.Thief,
            AdventurerClass.Marksman => SkillCatalog.Marksman,
            AdventurerClass.Sorcerer => SkillCatalog.Sorcerer,
            AdventurerClass.Warlock => SkillCatalog.Warlock,
            AdventurerClass.Healer => SkillCatalog.Healer,
            _ => Array.Empty<SkillRecipe>(),
        };

        public static SkillRecipe[] Skills(AdventurerClass c, int level) => SkillRules.UnlockedSkills(Skills(c), level);

        public static float SkillPower(AdventurerClass c) => c switch
        {
            AdventurerClass.Warrior => DuelTuning.WarriorSkillPower,
            AdventurerClass.Knight => DuelTuning.KnightSkillPower,
            AdventurerClass.Brawler => DuelTuning.BrawlerSkillPower,
            AdventurerClass.Thief => DuelTuning.ThiefSkillPower,
            AdventurerClass.Marksman => DuelTuning.MarksmanSkillPower,
            AdventurerClass.Sorcerer => DuelTuning.SorcererSkillPower,
            AdventurerClass.Warlock => DuelTuning.WarlockSkillPower,
            AdventurerClass.Healer => DuelTuning.HealerSkillPower,
            _ => 0,
        };

        // Whether a skill step's shape/dash/buff/life-cost makes sense at this distance to the foe.
        // barrierUp: it already stands under a barrier (a self barrier is not cast over one).
        public static bool SkillEligible(EnemyAttack step, float distance, BuffSet buffs, float rangeFactor = 1, float lifeShare = 1f, bool barrierUp = false)
        {
            var r = step.Recipe;
            if (r == null) return false;
            float reach = step.Reach * rangeFactor;
            // Health does not reach SkillEligible cheaply without editing ArenaEnemy, so Stealth skills stay ineligible for NPCs for now.
            if (r.Has(SkillEffectKind.Stealth)) return false;
            // NPCs do not use Riposte or BlinkBehind yet (requires ArenaEnemy reaction/blink handling).
            if (r.Has(SkillEffectKind.Riposte) || r.Has(SkillEffectKind.BlinkBehind)) return false;
            // Ally, Heal and Cleanse skills are driven by HealerRules.Decide for companion healers, not distance-based rolls.
            if (r.Shape == SkillShape.Ally || r.Has(SkillEffectKind.Heal) || r.Has(SkillEffectKind.Cleanse)) return false;
            // Life-cost skills (blood_price) are only eligible for NPCs while their life share is strictly above 60 %.
            if (r.LifeShare > 0f && lifeShare <= DuelTuning.WarlockBloodPriceMinLifeShare) return false;
            if (step.Dash > 0)
            {
                // Non-damaging forward dashes (fleeting_step) fire only when the foe is beyond melee reach and inside the dash itself.
                float maxDist = step.Damage > 0 ? step.Dash + reach : step.Dash;
                return distance > reach && distance <= maxDist;
            }
            if (step.Dash < 0) return distance <= DuelTuning.FallBackWithin;
            if (r.Thrown) return distance > EnemyCatalog.DuelBladeReach && distance <= reach;
            if (r.Shape == SkillShape.Self)
            {
                if (SkillRules.Shields(r)) return !barrierUp && distance <= DuelTuning.BarrierWithin;
                if (step.Grants == null || distance > DuelTuning.BuffWithin) return false;
                foreach (var b in step.Grants) if (!buffs.Has(b)) return true;
                return false;
            }
            if (r.Shape == SkillShape.Area) return distance <= step.Radius;
            return distance <= reach;
        }
    }

    // Companion Healer AI thresholds and spacing (Core/Duel.cs).
    public static class HealerTuning
    {
        public const float EmergencyLifeShare = 0.30f; // swift_succour: ally below 30 % health
        public const float HealLifeShare = 0.50f;      // soothing_touch: lowest ally below 50 % health
        public const float CircleLifeShare = 0.70f;    // relief_circle: allies below 70 % health
        public const float BarrierLifeShare = 0.80f;   // protective_barrier: an ally below 80 % health with no barrier on it
        public const int CircleMinAllies = 2;          // relief_circle: minimum injured allies within one circle
        public const float CircleRadius = SkillTuning.ReliefCircleRadius; // 5 m radius
        public const float PreferredRange = 8f;        // safe distance from the nearest enemy (metres)
        public const float RetreatRange = 6f;          // back off when an enemy comes closer than this
        public const float BehindOffset = 3f;          // metres behind the fighters when positioning
        public const float PositionTolerance = 1.2f;   // deadzone around the desired spot to avoid jitter
        public const float CancelHealLifeShare = 0.95f;// cancel a single-target heal during Prep once the target is already nearly full
    }

    // One ally as seen by the companion Healer (includes the player and the Healer itself).
    public readonly struct HealerAlly
    {
        public readonly bool Alive;
        public readonly float LifeShare;        // 0..1 (Health / MaxHealth)
        public readonly float Distance;         // flat distance from the Healer (metres)
        public readonly bool ClearLine;         // unobstructed line of sight from the Healer
        public readonly bool HasNegativeStatus; // Burn, Poison, Bleed, Chill or Shock active
        public readonly bool Shielded;          // already under a barrier
        public readonly float X;                // flat world X (for relief_circle centroid)
        public readonly float Z;                // flat world Z (for relief_circle centroid)

        public HealerAlly(bool alive, float lifeShare, float distance, bool clearLine,
            bool hasNegativeStatus = false, bool shielded = false, float x = 0f, float z = 0f)
        {
            Alive = alive;
            LifeShare = lifeShare;
            Distance = distance;
            ClearLine = clearLine;
            HasNegativeStatus = hasNegativeStatus;
            Shielded = shielded;
            X = x;
            Z = z;
        }
    }

    // Snapshot of the battlefield fed to HealerRules.Decide (pure data, time and positions injected).
    public readonly struct HealerSituation
    {
        public readonly float Mana;
        public readonly int Level;
        public readonly double Now;
        public readonly double[] ReadyAt;          // per-recipe ready time in SkillCatalog.Healer order (null = all off cooldown)
        public readonly IReadOnlyList<HealerAlly> Allies;       // every ally including the player
        public readonly float NearestEnemyDistance;// flat distance to the nearest hostile (PositiveInfinity if none)
        public readonly bool EnemyClearLine;       // clear line of sight to that hostile
        public readonly float HealerX;             // Healer's flat world X
        public readonly float HealerZ;             // Healer's flat world Z

        public HealerSituation(float mana, int level, double now, double[] readyAt, IReadOnlyList<HealerAlly> allies,
            float nearestEnemyDistance, bool enemyClearLine = true, float healerX = 0f, float healerZ = 0f)
        {
            Mana = mana;
            Level = level;
            Now = now;
            ReadyAt = readyAt;
            Allies = allies;
            NearestEnemyDistance = nearestEnemyDistance;
            EnemyClearLine = enemyClearLine;
            HealerX = healerX;
            HealerZ = healerZ;
        }
    }

    public enum HealerActionKind { None, AllySkill, GroundSkill, EnemySkill }

    // Result of HealerRules.Decide: which recipe to cast, and either the chosen ally index or ground cast point.
    public readonly struct HealerDecision
    {
        public readonly HealerActionKind Kind;
        public readonly SkillRecipe Recipe;
        public readonly int AllyIndex;
        public readonly float GroundX;
        public readonly float GroundZ;

        public bool HasAction => Kind != HealerActionKind.None && Recipe != null;

        HealerDecision(HealerActionKind kind, SkillRecipe recipe, int allyIndex, float groundX, float groundZ)
        {
            Kind = kind;
            Recipe = recipe;
            AllyIndex = allyIndex;
            GroundX = groundX;
            GroundZ = groundZ;
        }

        public static readonly HealerDecision None = new HealerDecision(HealerActionKind.None, null, -1, 0f, 0f);
        public static HealerDecision ForAlly(SkillRecipe recipe, int allyIndex) => new HealerDecision(HealerActionKind.AllySkill, recipe, allyIndex, 0f, 0f);
        public static HealerDecision ForGround(SkillRecipe recipe, float x, float z) => new HealerDecision(HealerActionKind.GroundSkill, recipe, -1, x, z);
        public static HealerDecision ForEnemy(SkillRecipe recipe) => new HealerDecision(HealerActionKind.EnemySkill, recipe, -1, 0f, 0f);
    }

    // Pure decision rules for a companion Healer. First matching rule wins:
    // 1. swift_succour: an ally in range with life share below 30 %.
    // 2. soothing_touch: the ally with the lowest life share, if below 50 %.
    // 3. relief_circle: 2 or more allies below 70 % within 5 m of one point (their centroid within range, or the Healer).
    // 4. protective_barrier: the ally with the lowest life share below 80 % that is not under a barrier.
    // 5. relief_circle on an ally with a negative status (the circle cleanses), when nobody needed the rules above.
    // 6. dawn_spark: nobody needs support and an enemy is within range (with clear line).
    public static class HealerRules
    {
        // Slot indices in SkillCatalog.Healer order.
        public const int SoothingTouchSlot = 0;
        public const int DawnSparkSlot = 1;
        public const int ProtectiveBarrierSlot = 2;
        public const int ReliefCircleSlot = 3;
        public const int SwiftSuccourSlot = 4;

        const float GeometryEpsilon = 1e-4f;

        public static HealerDecision Decide(in HealerSituation s)
        {
            var allies = s.Allies;

            // 1. swift_succour: emergency heal + cleanse on an ally below 30 % health.
            if (CanUse(in s, SwiftSuccourSlot, out var swift))
            {
                int target = LowestAllyBelow(allies, swift.Range, HealerTuning.EmergencyLifeShare);
                if (target >= 0) return HealerDecision.ForAlly(swift, target);
            }

            // 2. soothing_touch: single-target heal on the ally with the lowest life share below 50 %.
            if (CanUse(in s, SoothingTouchSlot, out var touch))
            {
                int target = LowestAllyBelow(allies, touch.Range, HealerTuning.HealLifeShare);
                if (target >= 0) return HealerDecision.ForAlly(touch, target);
            }

            // 3. relief_circle: 2 or more allies below 70 % within 5 m of one point (centroid within range, or the Healer).
            if (CanUse(in s, ReliefCircleSlot, out var circle))
            {
                float radius = circle.Radius > 0f ? circle.Radius : HealerTuning.CircleRadius;
                if (TryFindCirclePoint(allies, s.HealerX, s.HealerZ, circle.Range, radius, out float gx, out float gz))
                    return HealerDecision.ForGround(circle, gx, gz);
            }

            // 4. protective_barrier: a barrier on the most hurt ally below 80 % health that has none.
            if (CanUse(in s, ProtectiveBarrierSlot, out var barrier))
            {
                int target = LowestAllyBelow(allies, barrier.Range, HealerTuning.BarrierLifeShare, unshielded: true);
                if (target >= 0) return HealerDecision.ForAlly(barrier, target);
            }

            // 5. relief_circle centred on an ally with a negative status: the circle cleanses.
            if (CanUse(in s, ReliefCircleSlot, out var cleanse))
            {
                int target = AllyNeedingCleanse(allies, cleanse.Range);
                if (target >= 0) return HealerDecision.ForGround(cleanse, allies[target].X, allies[target].Z);
            }

            // 6. dawn_spark: nobody needed support; attack if an enemy is in range with clear line.
            if (CanUse(in s, DawnSparkSlot, out var spark) && s.EnemyClearLine && s.NearestEnemyDistance <= spark.Range)
                return HealerDecision.ForEnemy(spark);

            return HealerDecision.None;
        }

        // Fallback basic (0) or charged (1) focus attack when support/damage skills are unavailable (e.g. cooldown or low mana).
        public static int DecideFallbackCombo(float mana, float enemyDistance, bool enemyClearLine,
            float basicReach = ShamanTuning.BoltReach, float chargedReach = ShamanTuning.BoltReach,
            float chargedMana = ShamanTuning.ChargedMana, bool preferCharged = true)
        {
            if (!enemyClearLine) return -1;
            if (preferCharged && enemyDistance <= chargedReach && mana >= chargedMana) return 1;
            if (enemyDistance <= basicReach) return 0;
            return -1;
        }

        static bool CanUse(in HealerSituation s, int slot, out SkillRecipe recipe)
        {
            recipe = SkillCatalog.Healer[slot];
            if (!SkillRules.Unlocked(recipe, s.Level)) return false;
            if (s.Mana < recipe.Cost) return false;
            if (s.ReadyAt != null && slot < s.ReadyAt.Length && s.Now < s.ReadyAt[slot]) return false;
            return true;
        }

        static int LowestAllyBelow(IReadOnlyList<HealerAlly> allies, float range, float threshold, bool unshielded = false)
        {
            if (allies == null || allies.Count == 0) return -1;
            int best = -1;
            for (int i = 0; i < allies.Count; i++)
            {
                var a = allies[i];
                if (!a.Alive || !a.ClearLine || a.Distance > range || a.LifeShare >= threshold || (unshielded && a.Shielded)) continue;
                if (best < 0 || a.LifeShare < allies[best].LifeShare
                    || (a.LifeShare == allies[best].LifeShare && a.Distance < allies[best].Distance))
                    best = i;
            }
            return best;
        }

        static int AllyNeedingCleanse(IReadOnlyList<HealerAlly> allies, float range)
        {
            if (allies == null || allies.Count == 0) return -1;
            int best = -1;
            for (int i = 0; i < allies.Count; i++)
            {
                var a = allies[i];
                if (!a.Alive || !a.ClearLine || a.Distance > range || !a.HasNegativeStatus) continue;
                if (best < 0 || a.LifeShare < allies[best].LifeShare
                    || (a.LifeShare == allies[best].LifeShare && a.Distance < allies[best].Distance))
                    best = i;
            }
            return best;
        }

        static bool TryFindCirclePoint(IReadOnlyList<HealerAlly> allies, float hx, float hz, float range, float radius, out float bestX, out float bestZ)
        {
            bestX = hx;
            bestZ = hz;
            if (allies == null || allies.Count < HealerTuning.CircleMinAllies) return false;

            int eligibleCount = 0;
            for (int i = 0; i < allies.Count; i++)
            {
                var a = allies[i];
                if (a.Alive && a.ClearLine && a.Distance <= range && a.LifeShare < HealerTuning.CircleLifeShare)
                    eligibleCount++;
            }
            if (eligibleCount < HealerTuning.CircleMinAllies) return false;

            float rEps = radius + GeometryEpsilon;
            float rSq = rEps * rEps;
            float diamSq = (2f * radius + GeometryEpsilon) * (2f * radius + GeometryEpsilon);
            float rangeSq = (range + GeometryEpsilon) * (range + GeometryEpsilon);

            int bestHits = 0;
            float bestAvgLife = float.MaxValue;
            float bestDistSq = float.MaxValue;
            float foundX = hx, foundZ = hz; // a local function cannot capture the out parameters

            void EvaluatePoint(float px, float pz, bool useCentroid)
            {
                float cx = px, cz = pz;
                if (useCentroid)
                {
                    int covered = 0;
                    float sumX = 0f, sumZ = 0f;
                    for (int k = 0; k < allies.Count; k++)
                    {
                        var a = allies[k];
                        if (!a.Alive || !a.ClearLine || a.Distance > range || a.LifeShare >= HealerTuning.CircleLifeShare) continue;
                        if (DistSq(a.X, a.Z, px, pz) <= rSq) { sumX += a.X; sumZ += a.Z; covered++; }
                    }
                    if (covered < HealerTuning.CircleMinAllies) return;
                    cx = sumX / covered;
                    cz = sumZ / covered;
                }

                float dHealerSq = DistSq(cx, cz, hx, hz);
                if (dHealerSq > rangeSq) return;

                int hits = 0;
                float sumLife = 0f;
                for (int k = 0; k < allies.Count; k++)
                {
                    var a = allies[k];
                    if (!a.Alive || !a.ClearLine || a.Distance > range || a.LifeShare >= HealerTuning.CircleLifeShare) continue;
                    if (DistSq(a.X, a.Z, cx, cz) <= rSq) { hits++; sumLife += a.LifeShare; }
                }
                if (hits < HealerTuning.CircleMinAllies) return;

                float avgLife = sumLife / hits;
                if (hits > bestHits
                    || (hits == bestHits && avgLife < bestAvgLife - GeometryEpsilon)
                    || (hits == bestHits && Math.Abs(avgLife - bestAvgLife) <= GeometryEpsilon && dHealerSq < bestDistSq))
                {
                    bestHits = hits;
                    bestAvgLife = avgLife;
                    bestDistSq = dHealerSq;
                    foundX = cx;
                    foundZ = cz;
                }
            }

            // Candidate seeds: each eligible ally, each close pair's midpoint, and the Healer's own position.
            for (int i = 0; i < allies.Count; i++)
            {
                var ai = allies[i];
                if (!ai.Alive || !ai.ClearLine || ai.Distance > range || ai.LifeShare >= HealerTuning.CircleLifeShare) continue;
                EvaluatePoint(ai.X, ai.Z, useCentroid: true);
                for (int j = i + 1; j < allies.Count; j++)
                {
                    var aj = allies[j];
                    if (!aj.Alive || !aj.ClearLine || aj.Distance > range || aj.LifeShare >= HealerTuning.CircleLifeShare) continue;
                    if (DistSq(ai.X, ai.Z, aj.X, aj.Z) <= diamSq)
                        EvaluatePoint((ai.X + aj.X) * 0.5f, (ai.Z + aj.Z) * 0.5f, useCentroid: true);
                }
            }
            if (bestHits < HealerTuning.CircleMinAllies)
                EvaluatePoint(hx, hz, useCentroid: false);

            bestX = foundX;
            bestZ = foundZ;
            return bestHits >= HealerTuning.CircleMinAllies;
        }

        static float DistSq(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx, dz = az - bz;
            return dx * dx + dz * dz;
        }
    }

    // Companion Knight AI thresholds (Core/Duel.cs).
    public static class KnightTuning
    {
        public const int ChallengeMinEnemies = 2;       // challenge: fire with 2+ living enemies in provoke radius
        public const float IronStanceThreatRange = 4f;  // iron_stance: range for an incoming heavy/boss attack (metres)
        public const float IronStanceThreatDamage = 11f;// iron_stance: EnemyAttack Damage strictly above this counts as heavy/boss
        public const float IronStanceCrowdRange = 3f;   // iron_stance: range for surrounding enemies (metres)
        public const int IronStanceCrowdMinEnemies = 2; // iron_stance: minimum enemies within IronStanceCrowdRange
        public const int StompMinEnemies = 2;           // iron_stomp: minimum enemies within its area
    }

    // One living hostile as seen by the companion Knight.
    public readonly struct KnightEnemy
    {
        public readonly bool Alive;
        public readonly float Distance;          // flat distance from the Knight minus enemy radius (metres)
        public readonly bool ClearLine;          // unobstructed line of sight from the Knight
        public readonly bool TargetingOtherAlly; // its Foe is another ally or the player (not this Knight)
        public readonly bool ProvokedByKnight;   // already provoked onto this Knight
        public readonly bool Attacking;          // currently in Windup or Strike
        public readonly float IncomingDamage;    // current attack's Damage while Attacking

        public KnightEnemy(bool alive, float distance, bool clearLine = true,
            bool targetingOtherAlly = false, bool provokedByKnight = false,
            bool attacking = false, float incomingDamage = 0f)
        {
            Alive = alive;
            Distance = distance;
            ClearLine = clearLine;
            TargetingOtherAlly = targetingOtherAlly;
            ProvokedByKnight = provokedByKnight;
            Attacking = attacking;
            IncomingDamage = incomingDamage;
        }
    }

    // Snapshot of the battlefield fed to KnightRules.Decide (pure data, time injected).
    public readonly struct KnightSituation
    {
        public readonly float Vigor;
        public readonly int Level;
        public readonly double Now;
        public readonly double[] ReadyAt;      // per-recipe ready time in SkillCatalog.Knight order (null = all off cooldown)
        public readonly IReadOnlyList<KnightEnemy> Enemies; // living hostiles
        public readonly float FoeDistance;     // flat distance to the Knight's chosen foe (PositiveInfinity if none)
        public readonly bool FoeClearLine;     // unobstructed line of sight to the chosen foe
        public readonly bool HasGuard;         // already holds Buff.Guard
        public readonly float MeleeReach;      // reach below which shield_slam does not dash

        public KnightSituation(float vigor, int level, double now, double[] readyAt, IReadOnlyList<KnightEnemy> enemies,
            float foeDistance, bool foeClearLine = true, bool hasGuard = false, float meleeReach = EnemyCatalog.DuelBladeReach)
        {
            Vigor = vigor;
            Level = level;
            Now = now;
            ReadyAt = readyAt;
            Enemies = enemies;
            FoeDistance = foeDistance;
            FoeClearLine = foeClearLine;
            HasGuard = hasGuard;
            MeleeReach = meleeReach;
        }
    }

    // Result of KnightRules.Decide: which Knight recipe to cast (null = fall back to normal melee/movement).
    public readonly struct KnightDecision
    {
        public readonly SkillRecipe Recipe;
        public bool HasAction => Recipe != null;

        public KnightDecision(SkillRecipe recipe) { Recipe = recipe; }
        public static readonly KnightDecision None = new KnightDecision(null);
    }

    // Pure decision rules for a companion Knight. First matching rule wins:
    // 1. challenge: 2+ living enemies in provoke radius, OR an enemy in range is attacking another ally/player and not provoked onto this Knight.
    // 2. iron_stance: not already holding Guard, AND (enemy within 4 m winding up/striking above threshold, OR 2+ enemies within 3 m).
    // 3. iron_stomp: 2+ living enemies within its area (3 m).
    // 4. shield_slam: chosen foe with clear line is beyond melee reach and within dash + melee reach.
    // 5. shield_riposte: intentionally ineligible for NPCs.
    public static class KnightRules
    {
        // Slot indices in SkillCatalog.Knight order.
        public const int ChallengeSlot = 0;
        public const int IronStanceSlot = 1;
        public const int ShieldSlamSlot = 2;
        public const int IronStompSlot = 3;
        public const int ShieldRiposteSlot = 4;

        public static bool Applies(bool ally, bool dueling, Duelist duelist) =>
            ally && !dueling && duelist is { Skilled: true, Class: AdventurerClass.Knight };

        public static KnightDecision Decide(in KnightSituation s)
        {
            var enemies = s.Enemies;

            // 1. challenge (Desafío): 2+ living enemies in provoke radius, or an enemy in range attacking another ally/player and not provoked onto this Knight.
            if (CanUse(in s, ChallengeSlot, out var challenge) && ShouldChallenge(enemies, challenge.Range))
                return new KnightDecision(challenge);

            // 2. iron_stance (Postura Férrea): heavy/boss attack within 4 m, or 2+ enemies within 3 m (only when Guard is missing).
            if (!s.HasGuard && CanUse(in s, IronStanceSlot, out var stance) && ShouldIronStance(enemies))
                return new KnightDecision(stance);

            // 3. iron_stomp (Pisotón de Hierro): only when 2+ living enemies are within its area.
            if (CanUse(in s, IronStompSlot, out var stomp) && CountInRange(enemies, stomp.Range) >= KnightTuning.StompMinEnemies)
                return new KnightDecision(stomp);

            // 4. shield_slam (Embate de Escudo): forward dash when the chosen foe is beyond melee reach and within dash + reach.
            if (CanUse(in s, ShieldSlamSlot, out var slam) && s.FoeClearLine)
            {
                float dash = slam.Sum(SkillEffectKind.SelfDash);
                if (s.FoeDistance > s.MeleeReach && s.FoeDistance <= dash + s.MeleeReach)
                    return new KnightDecision(slam);
            }

            // 5. shield_riposte (Contragolpe de Escudo): stays ineligible for NPCs.
            return KnightDecision.None;
        }

        static bool CanUse(in KnightSituation s, int slot, out SkillRecipe recipe)
        {
            recipe = SkillCatalog.Knight[slot];
            if (!SkillRules.Unlocked(recipe, s.Level)) return false;
            if (s.Vigor < recipe.Cost) return false;
            if (s.ReadyAt != null && slot < s.ReadyAt.Length && s.Now < s.ReadyAt[slot]) return false;
            return true;
        }

        static bool ShouldChallenge(IReadOnlyList<KnightEnemy> enemies, float radius)
        {
            if (enemies == null || enemies.Count == 0) return false;
            int inRange = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (!e.Alive || !e.ClearLine || e.Distance > radius) continue;
                inRange++;
                if (e.TargetingOtherAlly && !e.ProvokedByKnight) return true;
            }
            return inRange >= KnightTuning.ChallengeMinEnemies;
        }

        static bool ShouldIronStance(IReadOnlyList<KnightEnemy> enemies)
        {
            if (enemies == null || enemies.Count == 0) return false;
            int close = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (!e.Alive || !e.ClearLine) continue;
                if (e.Attacking && e.Distance <= KnightTuning.IronStanceThreatRange && e.IncomingDamage > KnightTuning.IronStanceThreatDamage)
                    return true;
                if (e.Distance <= KnightTuning.IronStanceCrowdRange) close++;
            }
            return close >= KnightTuning.IronStanceCrowdMinEnemies;
        }

        static int CountInRange(IReadOnlyList<KnightEnemy> enemies, float range)
        {
            if (enemies == null || enemies.Count == 0) return 0;
            int count = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e.Alive && e.ClearLine && e.Distance <= range) count++;
            }
            return count;
        }
    }

    // Companion Thief AI flanking spacing (Core/Duel.cs).
    public static class ThiefTuning
    {
        public const float FlankArriveDistance = 0.65f;      // metres around BehindSpot where the Thief counts as flanked
        public const float FlankOrbitMargin = 1.1f;          // extra metres beyond touching within which the Thief steers around its foe
        public const float FlankOrbitSideWeight = 1.2f;      // sideways steering weight when circling around the foe to its back
        public const float FlankCooldownSpeedFactor = 0.75f; // share of move speed used to reposition behind the foe during cooldown
    }

    // Snapshot of the Thief's engagement fed to ThiefRules.Decide (pure data, time injected).
    public readonly struct ThiefSituation
    {
        public readonly float Vigor;
        public readonly int Level;
        public readonly double Now;
        public readonly double[] ReadyAt;      // per-recipe ready time in SkillCatalog.Thief order (null = all off cooldown)
        public readonly bool FoeAlive;
        public readonly float FoeDistance;     // flat distance to the Thief's chosen foe
        public readonly bool FoeClearLine;     // unobstructed line of sight to the chosen foe
        public readonly bool FoeTargetingThief;// true when the foe's own Foe is this Thief
        public readonly bool BehindFoe;        // true when the Thief is behind the foe (SkillRules.IsBehind)
        public readonly bool Hidden;           // true when the Thief is hidden in stealth
        public readonly float MeleeReach;      // reach dividing melee skills from leap/thrown

        public ThiefSituation(float vigor, int level, double now, double[] readyAt,
            bool foeAlive, float foeDistance, bool foeClearLine = true,
            bool foeTargetingThief = false, bool behindFoe = false, bool hidden = false,
            float meleeReach = EnemyCatalog.DuelBladeReach)
        {
            Vigor = vigor;
            Level = level;
            Now = now;
            ReadyAt = readyAt;
            FoeAlive = foeAlive;
            FoeDistance = foeDistance;
            FoeClearLine = foeClearLine;
            FoeTargetingThief = foeTargetingThief;
            BehindFoe = behindFoe;
            Hidden = hidden;
            MeleeReach = meleeReach;
        }
    }

    // Result of ThiefRules.Decide: which Thief recipe to cast (null = fall back to normal daggers/movement).
    public readonly struct ThiefDecision
    {
        public readonly SkillRecipe Recipe;
        public bool HasAction => Recipe != null;

        public ThiefDecision(SkillRecipe recipe) { Recipe = recipe; }
        public static readonly ThiefDecision None = new ThiefDecision(null);
    }

    // Pure decision, flanking and back-bonus rules for a companion Thief. First matching rule wins:
    // 1. ambush: in melee reach AND (behind the foe OR hidden).
    // 2. double_stab: in melee reach.
    // 3. advantage_leap: beyond melee reach, within LeapRange, and the foe is NOT targeting the Thief.
    // 4. thrown_dagger: beyond melee reach and within thrown range.
    // 5. smoke_veil: intentionally ineligible for NPCs (stealth would require invasive changes in hostile target selection).
    public static class ThiefRules
    {
        // Slot indices in SkillCatalog.Thief order.
        public const int DoubleStabSlot = 0;
        public const int ThrownDaggerSlot = 1;
        public const int SmokeVeilSlot = 2;
        public const int AdvantageLeapSlot = 3;
        public const int AmbushSlot = 4;

        public static bool Applies(bool ally, bool dueling, Duelist duelist) =>
            ally && !dueling && duelist is { Skilled: true, Class: AdventurerClass.Thief };

        // Where the Thief moves to engage its foe: BehindSpot when the foe targets someone else, straight at the foe otherwise.
        public static (float x, float z) MoveTarget(float foeX, float foeZ, float foeFacingX, float foeFacingZ, float foeRadius, bool foeTargetingThief) =>
            foeTargetingThief ? (foeX, foeZ) : SkillRules.BehindSpot(foeX, foeZ, foeFacingX, foeFacingZ, foeRadius);

        // Scales a companion Thief's hit damage by the recipe's BackBonus when behind or hidden (matching ArenaPlayer.SkillHit).
        public static float HitDamage(EnemyAttack step, float baseDamage, bool behind, bool hidden = false)
        {
            if (step == null || step.Recipe == null || step.BackBonus <= 0f) return baseDamage;
            return baseDamage * SkillRules.BackFactor(step.Recipe.Sum(SkillEffectKind.Damage), step.BackBonus, behind || hidden);
        }

        public static ThiefDecision Decide(in ThiefSituation s)
        {
            if (!s.FoeAlive || !s.FoeClearLine) return ThiefDecision.None;

            // 1. ambush (Emboscada): only when behind the foe or hidden.
            if (s.FoeDistance <= s.MeleeReach && (s.BehindFoe || s.Hidden) && CanUse(in s, AmbushSlot, out var ambush))
                return new ThiefDecision(ambush);

            // 2. double_stab (Puñalada Doble): melee skill (gains BackBonus on hit when behind).
            if (s.FoeDistance <= s.MeleeReach && CanUse(in s, DoubleStabSlot, out var stab))
                return new ThiefDecision(stab);

            // 3. advantage_leap (Salto Ventajoso): blink behind a foe that is not targeting the Thief.
            if (!s.FoeTargetingThief && CanUse(in s, AdvantageLeapSlot, out var leap)
                && s.FoeDistance > s.MeleeReach && s.FoeDistance <= leap.Range)
                return new ThiefDecision(leap);

            // 4. thrown_dagger (Daga Arrojadiza): ranged fallback beyond melee reach.
            if (CanUse(in s, ThrownDaggerSlot, out var dagger)
                && s.FoeDistance > s.MeleeReach && s.FoeDistance <= dagger.Range)
                return new ThiefDecision(dagger);

            // 5. smoke_veil (Velo de Humo): stays ineligible for NPCs.
            return ThiefDecision.None;
        }

        static bool CanUse(in ThiefSituation s, int slot, out SkillRecipe recipe)
        {
            recipe = SkillCatalog.Thief[slot];
            if (!SkillRules.Unlocked(recipe, s.Level)) return false;
            if (s.Vigor < recipe.Cost) return false;
            if (s.ReadyAt != null && slot < s.ReadyAt.Length && s.Now < s.ReadyAt[slot]) return false;
            return true;
        }
    }
}

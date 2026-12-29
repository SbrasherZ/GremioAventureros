using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Numeric passives as data (docs/HABILIDADES.md §4.3): each has five ranks with a value per rank and the shared rank costs.
    // Each modifier is read by the rule it touches (vigor costs, heavy damage, cooldowns, damage taken, ...) through PassiveCombat.
    public enum PassiveId
    {
        // Warrior
        AnvilArm, FeralChain, BattleRhythm, TannedHide, SecondWind, Momentum, Steadfast, GuardBreaker,
        // Knight
        BulwarkArm, DeepShield, Immovable, IronHabit, CommandVoice, ShieldEdge, LivingBulwark, DryBlow,
        // Brawler (BrawlerMomentum is "Impulso"; Warrior already owns PassiveId.Momentum)
        DeepBreath, LatentKi, Forearms, StoneKnuckles, ChargedFist, BrawlerMomentum, Slip, Counterstep,
        // Thief
        SilentSteps, Advantage, ColdPulse, VitalPoint, Reflexes, LooseHand, Vanish, Weightless,
        // Marksman
        RightDistance, QuickHand, LightQuiver, SureStep, AlertFoot, SwiftFlight, ShortVolley, LongLeap,
        // Sorcerer
        Concentration, AgileTongue, ArcaneEconomy, LongWave, ColdMind, Overcharge, ExtraProjectile, OpenChannel,
        // Warlock
        LingeringShadow, ColdAsh, Thirst, FleshAsCoin, CrimsonDebt, DeepCurse, LongDusk, Contagion,
        // Healer
        WarmHands, BriefWord, Triage, LongBlessing, CleanHands, SteadyHands, SereneSpring, SternLight,
        // General
        SecondStep, Breather, Opportunist, ColdBlood, BackToBack, PackMule, Adrenaline, FirstStrike,
    }

    // Values: per rank (index 0 = rank 1), a fraction (0.05 = 5 %) or, for BattleRhythm, seconds. Values2: a second number
    // where one passive needs two (SecondWind: Values the life threshold, Values2 the heal).
    public sealed class PassiveDef
    {
        public PassiveId Id;           // the Spanish name and description are in DisplayText
        public AdventurerClass? Class; // null = general
        public float[] Values;
        public float[] Values2;
    }

    public static class PassiveTuning
    {
        public static readonly int[] RankCost = { 1, 1, 2, 2, 3 }; // cumulative 1 / 2 / 4 / 6 / 9
        public static int Ranks => RankCost.Length;
        public const int ArenaPoints = 30;          // the practice arena's panel C
        public static int PointsAt(int level) => Math.Max(0, level - 1); // 1 per level from level 2
        public const int FeralChainMaxStacks = 3;
        public const float SecondWindVigor = 50;    // fixed, every rank
        public const float SecondWindCooldown = 120; // seconds
        public const float BreatherDelay = 3;       // seconds without attacking or being hit
        public const float BackToBackRange = 4;     // metres to the nearest ally
        public const float MomentumRange = 12;      // Impulso: metres to the enemy whose back you run at
        public const float MomentumAimAngle = 30;   // Impulso: degrees off the line to that enemy the run may point
        public const float RightDistanceFrom = 15;  // Distancia Justa: metres past which an arrow's hit counts
        public const float AlertFootWindow = 3;     // Pie Atento: seconds after a quick step or displacement skill to loose the arrow
        public const float ConcentrationDelay = 2;  // Concentración: seconds since the player last took a hit
        public const int ArcaneEconomyMinHits = 2;  // Economía Arcana: hits in one skill use needed to gain mana
        public const float OverchargeDamage = 1.30f; // Sobrecarga: damage multiplier on an overcharged skill use
        public const float ShieldEdgeWindow = 5f;   // Filo tras el Escudo: seconds after a blocked hit for the next attack or skill
        public const float IronHabitMoveShare = 0.4f; // Hábito de Hierro: share of the rank value (10-50 %) given as speed and dash reach (+4 to +20 %) with heavy gear
        public const float VanishCooldown = 8f;     // Desvanecer: seconds between stealth-on-kill triggers
        public const float TriageThreshold = 0.35f; // Triaje: ally life share below which heals gain the bonus
        public const float ChargedFistKiThreshold = 50f; // Puño Cargado: minimum ki for skills to gain the damage bonus
        public const float CounterstepWindow = 0.2f;     // Contrapaso: last seconds of an enemy attack's wind-up that grant ki on dodge
    }

    public static class PassiveCatalog
    {
        static PassiveDef W(PassiveId id, float[] v, float[] v2 = null) => new PassiveDef { Id = id, Class = AdventurerClass.Warrior, Values = v, Values2 = v2 };
        static PassiveDef K(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Knight, Values = v };
        static PassiveDef B(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Brawler, Values = v };
        static PassiveDef T(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Thief, Values = v };
        static PassiveDef M(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Marksman, Values = v };
        static PassiveDef S(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Sorcerer, Values = v };
        static PassiveDef Wl(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Warlock, Values = v };
        static PassiveDef H(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Healer, Values = v };
        static PassiveDef G(PassiveId id, float[] v) => new PassiveDef { Id = id, Values = v };

        // In enum order: All[(int)p] is p.
        public static readonly PassiveDef[] All =
        {
            W(PassiveId.AnvilArm,     new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + damage of charged heavies and heavy skills
            W(PassiveId.FeralChain,   new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // + damage per chained heavy (up to FeralChainMaxStacks)
            W(PassiveId.BattleRhythm, new[] { 0.2f, 0.3f, 0.4f, 0.5f, 0.6f }),       // seconds off every skill cooldown per landed basic swing
            W(PassiveId.TannedHide,   new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // − damage taken while attacking
            W(PassiveId.SecondWind,   new[] { 0.12f, 0.14f, 0.16f, 0.18f, 0.20f },   // life share that triggers it
                                    new[] { 0.15f, 0.175f, 0.20f, 0.225f, 0.25f }),  // heal, share of max life
            W(PassiveId.Momentum,     new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // + run speed toward an enemy's back
            W(PassiveId.Steadfast,    new[] { 0.30f, 0.25f, 0.20f, 0.15f, 0.10f }),  // + damage of the light hits a charge now holds through
            W(PassiveId.GuardBreaker, new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // + vigor an enemy pays to block your heavy
            K(PassiveId.BulwarkArm,   new[] { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f }),  // − vigor paid per blocked hit
            K(PassiveId.DeepShield,   new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f }),  // + block damage absorption (capped at CombatTuning.MaxBlockReduction)
            K(PassiveId.Immovable,    new[] { 0.08f, 0.16f, 0.24f, 0.32f, 0.40f }),  // + poise against shoves and knockdowns
            K(PassiveId.IronHabit,    new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // − heavy armour speed penalty
            K(PassiveId.CommandVoice, new[] { 1f, 2f, 3f, 4f, 5f }),                 // + seconds to provoke and Guard buff durations
            K(PassiveId.ShieldEdge,   new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // + damage of next attack or skill within ShieldEdgeWindow after a block
            K(PassiveId.LivingBulwark, new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }), // + max health while carrying a shield or a Heavy loadout
            K(PassiveId.DryBlow,      new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f }),       // + seconds to every stun applied
            B(PassiveId.DeepBreath,      new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // + ki gained from every source
            B(PassiveId.LatentKi,        new[] { 6f, 12f, 18f, 24f, 30f }),            // ki the player starts every fight with
            B(PassiveId.Forearms,        new[] { 5f, 10f, 15f, 20f, 25f }),            // + extra ki on a successful parry
            B(PassiveId.StoneKnuckles,   new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }), // + damage of basic blows
            B(PassiveId.ChargedFist,     new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }), // + skill damage at or above ChargedFistKiThreshold ki
            B(PassiveId.BrawlerMomentum, new[] { 0.5f, 1f, 1.5f, 2f, 2.5f }),          // + seconds to buffs that raise attack speed
            B(PassiveId.Slip,            new[] { 0.02f, 0.04f, 0.06f, 0.08f, 0.10f }), // + seconds to dodge invulnerability
            B(PassiveId.Counterstep,     new[] { 5f, 8f, 11f, 14f, 17f }),             // + ki on dodging within CounterstepWindow of an attack's wind-up
            T(PassiveId.SilentSteps,  new[] { 0.6f, 1.2f, 1.8f, 2.4f, 3f }),         // + seconds to stealth duration
            T(PassiveId.Advantage,    new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // + damage on any blow from behind
            T(PassiveId.ColdPulse,    new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + critical damage multiplier
            T(PassiveId.VitalPoint,   new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // + crit chance against enemies not targeting you
            T(PassiveId.Reflexes,     new[] { 1f, 1.5f, 2f, 2.5f, 3f }),             // seconds of Haste after a dodge
            T(PassiveId.LooseHand,    new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // - cooldown on displacement and thrown skills
            T(PassiveId.Vanish,       new[] { 0.5f, 0.75f, 1f, 1.25f, 1.5f }),       // seconds of stealth on kill, once per VanishCooldown
            T(PassiveId.Weightless,   new[] { 0.2f, 0.4f, 0.6f, 0.8f, 1f }),         // + metres to a Light loadout's dodge distance
            M(PassiveId.RightDistance, new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }), // + damage of an arrow hitting past RightDistanceFrom
            M(PassiveId.QuickHand,    new[] { 0.08f, 0.16f, 0.24f, 0.32f, 0.40f }),  // + speed of the over-draw
            M(PassiveId.LightQuiver,  new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f }),  // + attack speed with a bow or crossbow (draw and cadence)
            M(PassiveId.SureStep,     new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // + move speed while drawing or holding a draw
            M(PassiveId.AlertFoot,       new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // + damage of the next arrow after a quick step or displacement skill
            M(PassiveId.SwiftFlight,     new[] { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f }), // + speed of the player's own arrows and bolts
            M(PassiveId.ShortVolley,     new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }), // − cooldown of physical skills that loose several arrows
            M(PassiveId.LongLeap,        new[] { 0.3f, 0.6f, 0.9f, 1.2f, 1.5f }),      // + metres to the quick step and skill self-dashes, any weight class
            S(PassiveId.Concentration,   new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }), // + damage while ConcentrationDelay has passed since last hit
            S(PassiveId.AgileTongue,     new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }), // − skill prep time and + focus charge speed
            S(PassiveId.ArcaneEconomy,   new[] { 2f, 4f, 6f, 8f, 10f }),               // mana gained once per use at ArcaneEconomyMinHits hits
            S(PassiveId.LongWave,        new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }), // + maximum skill range (Radius stays)
            S(PassiveId.ColdMind,        new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // chance to resist an attack that interrupts a cast
            S(PassiveId.Overcharge,      new[] { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f }), // chance a skill use deals × OverchargeDamage
            S(PassiveId.ExtraProjectile, new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // chance a projectile skill launches one extra projectile
            S(PassiveId.OpenChannel,     new[] { 0.50f, 0.55f, 0.60f, 0.65f, 0.70f }), // walk speed share while preparing a mana skill with Prep > 0
            Wl(PassiveId.LingeringShadow, new[] { 0.15f, 0.30f, 0.45f, 0.60f, 0.75f }), // + duration of zone skills (Ground/Area with Interval pulses)
            Wl(PassiveId.ColdAsh,         new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }), // + damage against targets with Curse or Poison
            Wl(PassiveId.Thirst,          new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // + healing from Drain effects
            Wl(PassiveId.FleshAsCoin,     new[] { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f }), // + damage of skills that cost life
            Wl(PassiveId.CrimsonDebt,     new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }), // − life cost of skills
            Wl(PassiveId.DeepCurse,       new[] { 0.02f, 0.04f, 0.06f, 0.08f, 0.10f }), // + extra cut on Curse damage dealt and healing received
            Wl(PassiveId.LongDusk,        new[] { 1f, 2f, 3f, 4f, 5f }),                // + seconds to Curse duration
            Wl(PassiveId.Contagion,       new[] { 4f, 5f, 6f, 7f, 8f }),                // metres within which a dying cursed enemy spreads Curse to the nearest living foe
            H(PassiveId.WarmHands,       new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }), // + healing done
            H(PassiveId.BriefWord,       new[] { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f }), // − preparation time of skills that heal
            H(PassiveId.Triage,          new[] { 0.08f, 0.16f, 0.24f, 0.32f, 0.40f }), // + healing on an ally below TriageThreshold of max life
            H(PassiveId.LongBlessing,    new[] { 2f, 4f, 6f, 8f, 10f }),               // + seconds to Bless duration
            H(PassiveId.CleanHands,      new[] { 1f, 2f, 3f, 4f, 5f }),                // − seconds off cooldown of skills that Cleanse
            H(PassiveId.SteadyHands,     new[] { 0.20f, 0.40f, 0.60f, 0.80f, 1.00f }), // − movement slow while preparing any skill (1.0 = normal speed)
            H(PassiveId.SereneSpring,    new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }), // − mana cost of skills that heal
            H(PassiveId.SternLight,      new[] { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f }), // + damage of Element.Light
            G(PassiveId.SecondStep,   new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // − quick step vigor
            G(PassiveId.Breather,     new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // + vigor regen after BreatherDelay
            G(PassiveId.Opportunist,  new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + damage to downed or stunned enemies
            G(PassiveId.ColdBlood,    new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // − duration of statuses on you
            G(PassiveId.BackToBack,   new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f }),  // − damage taken with an ally near
            G(PassiveId.PackMule,     new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // − share of the weight's running penalty
            G(PassiveId.Adrenaline,   new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + move speed at no life (scaled by life missing)
            G(PassiveId.FirstStrike,  new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + damage of the first hit on each enemy
        };

        public static PassiveDef Of(PassiveId p) => All[(int)p];
    }

    // The ranks one character has bought, within a point budget.
    public sealed class PassiveBuild
    {
        readonly int[] ranks = new int[PassiveCatalog.All.Length];
        public int Points;
        // The build's class: only its class passives (and the general ones) give anything or can be bought. Changing it refunds the others.
        public AdventurerClass Class { get; private set; } = AdventurerClass.Warrior;

        public PassiveBuild(int points = PassiveTuning.ArenaPoints) { Points = points; }

        public int Rank(PassiveId p) => ranks[(int)p];
        public static int CostTo(int rank) { int c = 0; for (int i = 0; i < rank; i++) c += PassiveTuning.RankCost[i]; return c; }
        public int Spent { get { int s = 0; foreach (int r in ranks) s += CostTo(r); return s; } }
        public int Left => Points - Spent;
        public bool Usable(PassiveId p) { var c = PassiveCatalog.Of(p).Class; return c == null || c == Class; }

        public event Action Changed;

        public bool CanRaise(PassiveId p) => Usable(p) && Rank(p) < PassiveTuning.Ranks && PassiveTuning.RankCost[Rank(p)] <= Left;
        public bool CanLower(PassiveId p) => Rank(p) > 0;
        public bool Raise(PassiveId p) { if (!CanRaise(p)) return false; ranks[(int)p]++; Changed?.Invoke(); return true; }
        public bool Lower(PassiveId p) { if (!CanLower(p)) return false; ranks[(int)p]--; Changed?.Invoke(); return true; }
        public void Clear() { Array.Clear(ranks, 0, ranks.Length); Changed?.Invoke(); }

        // Ranks bought by passive name, for the save and the arena; loading buys them again, so a set that breaks the rules stops short.
        public Dictionary<string, int> Ranks()
        {
            var bought = new Dictionary<string, int>();
            foreach (var d in PassiveCatalog.All) if (Rank(d.Id) > 0) bought[d.Id.ToString()] = Rank(d.Id);
            return bought;
        }

        public void Load(IReadOnlyDictionary<string, int> bought)
        {
            Clear();
            if (bought == null) return;
            foreach (var d in PassiveCatalog.All)
                if (bought.TryGetValue(d.Id.ToString(), out int rank))
                    while (Rank(d.Id) < rank && Raise(d.Id)) { }
        }

        public void SetClass(AdventurerClass c)
        {
            Class = c;
            foreach (var d in PassiveCatalog.All) if (!Usable(d.Id)) ranks[(int)d.Id] = 0;
            Changed?.Invoke();
        }

        // The value at the current rank; 0 when not bought (or another class's passive).
        public float Value(PassiveId p) => Rank(p) > 0 && Usable(p) ? PassiveCatalog.Of(p).Values[Rank(p) - 1] : 0;
        public float Value2(PassiveId p) => Rank(p) > 0 && Usable(p) ? PassiveCatalog.Of(p).Values2[Rank(p) - 1] : 0;
    }

    // Per-use passive state for one skill cast (Sobrecarga, Proyectil Extra, Economía Arcana, Filo tras el Escudo): outlives the swing while pulses and projectiles land.
    public sealed class SkillUse
    {
        readonly PassiveCombat passives;
        int hits, extraLeft;
        bool manaGranted, shieldEdgeResolved;
        float shieldEdgeFactor = 1f;
        public readonly bool Overcharged;
        public readonly int ExtraProjectiles;

        internal SkillUse(PassiveCombat passives, bool overcharged, int extraProjectiles)
        {
            this.passives = passives;
            Overcharged = overcharged;
            ExtraProjectiles = extraProjectiles;
            extraLeft = extraProjectiles;
        }

        public float OverchargeFactor => Overcharged ? PassiveTuning.OverchargeDamage : 1;

        // Filo tras el Escudo: resolved once on the skill's first damaging blow so non-damaging skills never consume it
        // and multi-hit skills keep the bonus across their own pulses.
        public float TakeShieldEdge(double now)
        {
            if (!shieldEdgeResolved)
            {
                shieldEdgeResolved = true;
                shieldEdgeFactor = passives.ConsumeShieldEdge(now);
            }
            return shieldEdgeFactor;
        }

        // Consumes the extra projectile once for this use (added to SkillPulse for Interval > 0, or the final shot/fan).
        public int TakeExtraProjectile()
        {
            int n = extraLeft;
            extraLeft = 0;
            return n;
        }

        // Economía Arcana: records hits from one blow, pulse or projectile; returns mana gained once per use at ArcaneEconomyMinHits.
        public float RecordHits(int count)
        {
            if (count <= 0) return 0;
            hits += count;
            if (manaGranted || hits < PassiveTuning.ArcaneEconomyMinHits) return 0;
            float gain = passives.ArcaneEconomyMana;
            if (gain <= 0) return 0;
            manaGranted = true;
            return gain;
        }
    }

    // The passives at work on one fighter in a fight: each modifier, plus the little state some need. Times are absolute seconds.
    public sealed class PassiveCombat
    {
        public readonly PassiveBuild Build;
        public int Chain { get; private set; } // Encadenado Feroz: heavies landed in a row with no dodge between
        object lastTarget;
        double secondWindReady = double.NegativeInfinity, lastCombat = double.NegativeInfinity, alertUntil = double.NegativeInfinity,
            lastHit = double.NegativeInfinity, shieldEdgeUntil = double.NegativeInfinity, vanishReady = double.NegativeInfinity;

        public PassiveCombat(PassiveBuild build) { Build = build; }

        float V(PassiveId p) => Build?.Value(p) ?? 0;

        // A new fight (a new wave): the chain, the first-strike target, Segundo Aliento's wait, Pie Atento, Concentración, Filo tras el Escudo and Desvanecer start over.
        public void Reset()
        {
            Chain = 0; lastTarget = null;
            secondWindReady = lastCombat = alertUntil = lastHit = shieldEdgeUntil = vanishReady = double.NegativeInfinity;
        }

        // Brazo de Yunque and Encadenado Feroz: × damage of a charged heavy, from the chain so far.
        public float ChargedHeavyFactor => (1 + V(PassiveId.AnvilArm)) * (1 + Chain * V(PassiveId.FeralChain));
        // Brazo de Yunque on a heavy skill (SkillRules.IsHeavy).
        public float HeavySkillFactor => 1 + V(PassiveId.AnvilArm);
        // A charged heavy resolved: landed, it adds to the chain; a miss breaks it, as a quick step does.
        public void HeavyResolved(bool landed) => Chain = landed ? Math.Min(PassiveTuning.FeralChainMaxStacks, Chain + 1) : 0;
        public void Dodged() => Chain = 0;

        // Ritmo de Batalla: a basic swing that landed takes seconds off every skill cooldown.
        public void BasicLanded(SkillBar bar) { if (V(PassiveId.BattleRhythm) > 0) bar.Shorten(V(PassiveId.BattleRhythm)); }

        // Piel Curtida (while attacking) and Espalda con Espalda (an ally within BackToBackRange): × damage taken. Their reductions
        // add up, like every "damage taken" source (decision D1, docs/borradores/estadisticas_ocultas.md); the floor is DamageTakenTuning's.
        public float DamageTakenFactor(bool attacking, float allyDistance) =>
            1 - (attacking ? V(PassiveId.TannedHide) : 0) - (allyDistance <= PassiveTuning.BackToBackRange ? V(PassiveId.BackToBack) : 0);

        // Segundo Aliento: after a blow, at or below the threshold and off cooldown: the life to heal (0 = nothing); the vigor is SecondWindVigor.
        public float SecondWind(float health, float maxHealth, double now)
        {
            if (Build == null || Build.Rank(PassiveId.SecondWind) == 0 || health <= 0 || now < secondWindReady || health > maxHealth * V(PassiveId.SecondWind)) return 0;
            secondWindReady = now + PassiveTuning.SecondWindCooldown;
            return maxHealth * Build.Value2(PassiveId.SecondWind);
        }

        // Impulso: × move speed while running (not walking, not the quick step) within MomentumRange of an enemy, pointed at it
        // (moveOffTarget: degrees between the move and the line to it) and behind it (offFacing: degrees between its facing
        // and the line from it to you, past CombatTuning.BehindAngle).
        public float MomentumFactor(bool running, float distance, float moveOffTarget, float offFacing) =>
            running && distance <= PassiveTuning.MomentumRange && moveOffTarget <= PassiveTuning.MomentumAimAngle && offFacing > CombatTuning.BehindAngle
                ? 1 + V(PassiveId.Momentum) : 1;

        // Sin Retroceso: charging a heavy, a light enemy hit no longer interrupts it but does × SteadfastFactor; heavies still do.
        public bool HoldsCharge(bool heavyHit) => !heavyHit && V(PassiveId.Steadfast) > 0;
        public float SteadfastFactor => 1 + V(PassiveId.Steadfast);

        // Rompeguardias: × the vigor an enemy pays to block your heavy (CombatRules.DamageTo's heavyGuardFactor).
        public float GuardBreakFactor => 1 + V(PassiveId.GuardBreaker);

        // Distancia Justa: × an arrow's or bolt's damage when it hits past RightDistanceFrom metres from where it was loosed.
        public float RangeFactor(float distance) => distance > PassiveTuning.RightDistanceFrom ? 1 + V(PassiveId.RightDistance) : 1;

        // Mano Rápida: × the over-draw's speed.
        public float QuickHandFactor => 1 + V(PassiveId.QuickHand);

        // Carcaj Ligero: × attack speed with a bow or crossbow (the draw and a magazine's cadence).
        public float QuiverFactor => 1 + V(PassiveId.LightQuiver);

        // Paso Firme: × the move factor while drawing or holding a draw.
        public float SureStepFactor => 1 + V(PassiveId.SureStep);

        // Pie Atento: a quick step or any displacement skill arms it for AlertFootWindow seconds; the next arrow loosed takes it (armed or not).
        public void Repositioned(double now) => alertUntil = now + PassiveTuning.AlertFootWindow;
        public float AlertShot(double now)
        {
            float f = now <= alertUntil ? 1 + V(PassiveId.AlertFoot) : 1;
            alertUntil = double.NegativeInfinity;
            return f;
        }

        // Vuelo Veloz: × speed of the player's own arrows and bolts.
        public float ArrowSpeedFactor => 1 + V(PassiveId.SwiftFlight);

        // Salto Largo: extra metres added to the quick step and every skill self-dash, any weight class.
        public float DodgeReachBonus => V(PassiveId.LongLeap);

        // Segundo Paso: × the quick step's vigor.
        public float DodgeVigorFactor => 1 - V(PassiveId.SecondStep);

        // Respiro: attacking or being hit marks the time; BreatherDelay later, × vigor regeneration.
        public void Fought(double now) => lastCombat = now;
        public float RegenFactor(double now) => now - lastCombat >= PassiveTuning.BreatherDelay ? 1 + V(PassiveId.Breather) : 1;

        // Oportunista (the target is down or stunned) and Primer Golpe (the target is not the one hit last): × a blow that lands.
        // Primer Golpe re-arms on another target; a dead enemy is never hit again, so its death needs no bookkeeping.
        // target: anything that tells enemies apart (the enemy itself in the arena).
        public float TargetFactor(object target, bool open)
        {
            float f = (open ? 1 + V(PassiveId.Opportunist) : 1) * (!Equals(target, lastTarget) ? 1 + V(PassiveId.FirstStrike) : 1);
            lastTarget = target;
            return f;
        }

        // Sangre Fría: × the duration of a status on you.
        public float StatusFactor => 1 - V(PassiveId.ColdBlood);

        // Mula de Carga: × the running penalty of the weight carried (CombatRules.RunFactor).
        // It will also raise the carry capacity once there is an inventory.
        public float RunLossFactor => 1 - V(PassiveId.PackMule);

        // Adrenalina: × move speed, growing with the life missing.
        public float SpeedFactor(float health, float maxHealth) =>
            maxHealth > 0f ? 1 + V(PassiveId.Adrenaline) * Math.Clamp(1 - health / maxHealth, 0, 1) : 1;

        // Concentración: × damage on every blow while at least ConcentrationDelay seconds have passed since the last hit taken.
        public void TookHit(double now) => lastHit = now;
        public float ConcentrationFactor(double now) => now - lastHit >= PassiveTuning.ConcentrationDelay ? 1 + V(PassiveId.Concentration) : 1;

        // Lengua Ágil: × skill preparation time, and × focus charged-spell charge speed.
        public float SkillPrepFactor => 1 - V(PassiveId.AgileTongue);
        public float SpellChargeFactor => 1 + V(PassiveId.AgileTongue);

        // Economía Arcana: mana gained once per skill use at ArcaneEconomyMinHits hits.
        public float ArcaneEconomyMana => V(PassiveId.ArcaneEconomy);

        // Onda Larga: × maximum skill range (Radius stays).
        public float SkillRangeFactor => 1 + V(PassiveId.LongWave);

        // Mente Fría: chance to resist an attack that interrupts skill preparation or spell charging.
        public bool HoldsCast(Random rng) => V(PassiveId.ColdMind) > 0 && rng.NextDouble() < V(PassiveId.ColdMind);

        // Sobrecarga & Proyectil Extra: rolled per skill use with injected randomness.
        public bool RollOvercharge(Random rng) => V(PassiveId.Overcharge) > 0 && rng.NextDouble() < V(PassiveId.Overcharge);
        public int RollExtraProjectile(SkillRecipe r, Random rng) =>
            SkillRules.IsProjectile(r) && V(PassiveId.ExtraProjectile) > 0 && rng.NextDouble() < V(PassiveId.ExtraProjectile) ? 1 : 0;

        public SkillUse BeginSkill(SkillRecipe r, Random rng) => new SkillUse(this, RollOvercharge(rng), RollExtraProjectile(r, rng));

        // Canal Abierto: walking speed share while preparing a mana skill with Prep > 0 (0 = rooted at rank 0).
        public float OpenChannelFactor => V(PassiveId.OpenChannel);

        // Brazo de Muralla: × vigor paid per blocked hit.
        public float BlockVigorFactor => 1 - V(PassiveId.BulwarkArm);

        // Escudo Hondo: extra share of damage absorbed by a block (capped at CombatTuning.MaxBlockReduction).
        public float BlockReductionBonus => V(PassiveId.DeepShield);

        // Inamovible: × poise resistance in the shove weight contest.
        public float PoiseFactor => 1 + V(PassiveId.Immovable);

        // Hábito de Hierro: × the speed penalty of a Heavy loadout.
        public float HeavyPenaltyFactor => 1 - V(PassiveId.IronHabit);

        // Hábito de Hierro also grants a share of the rank value as walking speed and dash reach, only with a Heavy loadout
        // (the author, 2026-11-22: heavy gear leaves the Knight slow, attack speed is no use to him).
        public float IronHabitMove(bool heavy) => heavy ? 1 + V(PassiveId.IronHabit) * PassiveTuning.IronHabitMoveShare : 1;

        // Voz de Mando: extra seconds added to provoke effects and the Guard buff.
        public float CommandSeconds => V(PassiveId.CommandVoice);

        // Filo tras el Escudo: a blocked hit (not a parry) arms it for ShieldEdgeWindow seconds; the next attack or skill takes it (armed or not).
        public void Blocked(double now) => shieldEdgeUntil = now + PassiveTuning.ShieldEdgeWindow;
        public float ConsumeShieldEdge(double now)
        {
            float f = now <= shieldEdgeUntil ? 1 + V(PassiveId.ShieldEdge) : 1;
            shieldEdgeUntil = double.NegativeInfinity;
            return f;
        }

        // Baluarte Vivo: × maximum health while the loadout has a shield or is Heavy.
        public float MaxHealthFactor(bool shieldOrHeavy) => shieldOrHeavy ? 1 + V(PassiveId.LivingBulwark) : 1;

        // Rescales current health when maximum health changes: keeps its share of max, never exceeds newMax,
        // and never turns a living fighter (health > 0) dead.
        public static float RescaleHealth(float health, float oldMax, float newMax)
        {
            if (health <= 0f || newMax <= 0f) return 0f;
            if (oldMax <= 0f) return Math.Min(health, newMax);
            float scaled = Math.Min(newMax, Math.Clamp(health / oldMax, 0f, 1f) * newMax);
            return scaled > 0f ? scaled : Math.Min(health, newMax);
        }

        // Golpe Seco: extra seconds added to every stun applied.
        public float StunBonus => V(PassiveId.DryBlow);

        // Pasos Mudos: extra seconds added to stealth durations.
        public float StealthBonus => V(PassiveId.SilentSteps);

        // Ventaja: × damage on any blow from behind.
        public float BehindDamageFactor(bool behind) => behind ? 1 + V(PassiveId.Advantage) : 1;

        // Pulso Frío: × the critical damage multiplier.
        public float CritMultiplierFactor => 1 + V(PassiveId.ColdPulse);

        // Punto Vital: extra crit chance against an enemy that does not have the player as its target.
        public float CritChanceBonus(bool notTargetingPlayer) => notTargetingPlayer ? V(PassiveId.VitalPoint) : 0;

        // Rolls Punto Vital on a blow that did not already crit, keeping total crit chance capped at StatTuning.CritCap.
        public bool RollVitalPoint(float baseCritChance, bool notTargetingPlayer, Random rng)
        {
            float bonus = CritChanceBonus(notTargetingPlayer);
            if (bonus <= 0) return false;
            float capped = Math.Min(StatTuning.CritCap, baseCritChance + bonus);
            if (capped <= baseCritChance || baseCritChance >= 1f) return false;
            return rng.NextDouble() < (capped - baseCritChance) / (1f - baseCritChance);
        }

        // Reflejos: seconds of Haste applied after a dodge.
        public float ReflexesSeconds => V(PassiveId.Reflexes);
        public void Dodged(BuffSet buffs)
        {
            Dodged();
            if (ReflexesSeconds > 0) buffs?.Apply(Buff.Haste, ReflexesSeconds + AttackSpeedBuffBonus(Buff.Haste));
        }

        static bool IsMultiArrow(SkillRecipe r) =>
            !SkillRules.IsMagic(r) && r.Shape is SkillShape.Shot or SkillShape.Ground && (r.Arrows > 1 || r.Hits > 1);

        // Mano Suelta (displacement or thrown) and Tanda Corta (physical multi-arrow Shot/Ground): × skill cooldown.
        public float SkillCooldownFactor(SkillRecipe r)
        {
            if (r == null) return 1;
            float f = SkillRules.IsDisplacement(r) || r.Thrown ? 1 - V(PassiveId.LooseHand) : 1;
            if (IsMultiArrow(r)) f *= 1 - V(PassiveId.ShortVolley);
            return f;
        }

        // Desvanecer: seconds of stealth on kill (extended by Pasos Mudos), once per VanishCooldown; skipped if already hidden for at least as long.
        public float VanishOnKill(double now, float currentStealth = 0)
        {
            float baseSeconds = V(PassiveId.Vanish);
            if (baseSeconds <= 0) return 0;
            float seconds = baseSeconds + StealthBonus;
            if (now < vanishReady || currentStealth >= seconds) return 0;
            vanishReady = now + PassiveTuning.VanishCooldown;
            return seconds;
        }

        // Sin Peso: extra metres added to a Light loadout's dodge distance.
        public float LightDodgeBonus => V(PassiveId.Weightless);

        // Manos Tibias: × healing done by skills.
        public float HealFactor => 1 + V(PassiveId.WarmHands);

        // Palabra Breve: × preparation time of skills that heal (SkillRules.Heals), combined with Lengua Ágil.
        public float SkillPrepFactorFor(SkillRecipe r) =>
            SkillPrepFactor * (SkillRules.Heals(r) ? 1 - V(PassiveId.BriefWord) : 1);

        // Triaje: × healing on a target whose life share is strictly below PassiveTuning.TriageThreshold.
        public float TriageFactor(float health, float maxHealth) =>
            maxHealth > 0f && health / maxHealth < PassiveTuning.TriageThreshold ? 1 + V(PassiveId.Triage) : 1;

        // Amparo Largo: extra seconds added to Bless duration.
        public float BlessBonus => V(PassiveId.LongBlessing);

        // Mano Limpia: flat seconds subtracted from the cooldown of skills that Cleanse (SkillRules.Cleanses).
        public float SkillCooldownReduction(SkillRecipe r) => SkillRules.Cleanses(r) ? V(PassiveId.CleanHands) : 0;

        // Mano Firme: walking speed factor while preparing any skill, reducing the movement slow (1 - baseFactor) by the rank share.
        // Neutral at rank 0 (returns baseFactor unchanged); at rank 5 (100 % reduction) returns 1 (normal speed).
        public float PrepMoveFactor(float baseFactor = 0f)
        {
            float clamped = Math.Clamp(baseFactor, 0f, 1f);
            return clamped + (1f - clamped) * V(PassiveId.SteadyHands);
        }

        // Fuente Serena: × mana cost of skills that heal (SkillRules.Heals and SkillRules.IsMagic).
        public float SkillCostFactor(SkillRecipe r) =>
            SkillRules.Heals(r) && SkillRules.IsMagic(r) ? 1 - V(PassiveId.SereneSpring) : 1;

        // Luz Severa: × damage of blows carrying Element.Light.
        public float ElementDamageFactor(Element e) => e == Element.Light ? 1 + V(PassiveId.SternLight) : 1;

        // ---- Brawler ----

        // Respiración Honda: × ki gained from every source.
        public float KiGainFactor => 1 + V(PassiveId.DeepBreath);

        // Ki Latente: ki the fighter starts every fight with (0 at rank 0).
        public float StartingKi => V(PassiveId.LatentKi);

        // Antebrazos: extra ki gained on a successful parry.
        public float ParryKiBonus => V(PassiveId.Forearms);

        // Nudillos de Piedra: × damage of basic blows.
        public float BasicDamageFactor => 1 + V(PassiveId.StoneKnuckles);

        // Puño Cargado: × damage of skills while the fighter has at least ChargedFistKiThreshold ki.
        public float SkillKiDamageFactor(float ki) => ki >= PassiveTuning.ChargedFistKiThreshold ? 1 + V(PassiveId.ChargedFist) : 1;

        // Impulso (Brawler): extra seconds added to buffs that raise attack speed (Haste, Flurry).
        public float AttackSpeedBuffBonus(Buff b) => BuffSet.RaisesAttackSpeed(b) ? V(PassiveId.BrawlerMomentum) : 0;

        // Desliz: extra seconds added to dodge invulnerability.
        public float DodgeInvulnerableBonus => V(PassiveId.Slip);

        // Contrapaso: ki gained when dodging an attack within the last CounterstepWindow seconds of its wind-up.
        public float CounterstepKi(float timeToStrike) =>
            timeToStrike >= 0f && timeToStrike <= PassiveTuning.CounterstepWindow ? V(PassiveId.Counterstep) : 0;

        // ---- Warlock ----

        // Sombra Persistente: × duration of zone skills (SkillRules.IsZone).
        public float ZoneDurationFactor(SkillRecipe r) => SkillRules.IsZone(r) ? 1 + V(PassiveId.LingeringShadow) : 1;

        // Ceniza Fría: × damage against targets afflicted with Curse or Poison (role-based, any element).
        public float AfflictedTargetFactor(StatusSet statuses) =>
            statuses != null && (statuses.Has(Status.Curse) || statuses.Has(Status.Poison)) ? 1 + V(PassiveId.ColdAsh) : 1;

        // Sed: × healing returned by Drain effects.
        public float DrainHealFactor => 1 + V(PassiveId.Thirst);

        // Carne como Moneda: × damage of skills that cost life (SkillRules.CostsLife).
        public float LifeCostSkillDamageFactor(SkillRecipe r) => SkillRules.CostsLife(r) ? 1 + V(PassiveId.FleshAsCoin) : 1;

        // Deuda Carmesí: × life cost of skills that cost life (SkillRules.CostsLife).
        public float SkillLifeCostFactor(SkillRecipe r) => SkillRules.CostsLife(r) ? 1 - V(PassiveId.CrimsonDebt) : 1;

        // Maldición Honda: extra cut subtracted from CurseDamageFactor and CurseHealFactor (0 at rank 0).
        public float CurseStrengthBonus => V(PassiveId.DeepCurse);

        // Ocaso Largo: extra seconds added to Curse duration.
        public float CurseDurationBonus => V(PassiveId.LongDusk);

        // Contagio: radius in metres within which a dying cursed enemy spreads Curse to the nearest living foe (0 at rank 0).
        public float ContagionRange => V(PassiveId.Contagion);

        // Contagio: picks the nearest living candidate within ContagionRange when curseRemaining > 0; -1 if none.
        public int ContagionTarget(float curseRemaining, (bool alive, float distance)[] candidates)
        {
            float range = ContagionRange;
            if (range <= 0f || curseRemaining <= 0f || candidates == null || candidates.Length == 0) return -1;
            int best = -1;
            for (int i = 0; i < candidates.Length; i++)
            {
                var c = candidates[i];
                if (!c.alive || c.distance > range) continue;
                if (best < 0 || c.distance < candidates[best].distance) best = i;
            }
            return best;
        }
    }

    // Derived combat numbers for the arena stats panel (ArenaBootstrap.Stats.cs): always-on stats, equipment, sheet buffs
    // and always-on passives computed with the exact same Core rules as ArenaPlayer. Conditional passives stay out of these numbers.
    public readonly struct CombatStatSummary
    {
        public readonly float MaxHealth;
        public readonly float LivingBulwarkFactor;
        public readonly float Potency;
        public readonly float BasicDamage;
        public readonly float BasicDamageFactor;
        public readonly float HeavyDamage;
        public readonly float HeavyDamageFactor; // always-on part of ChargedHeavyFactor (Brazo de Yunque); Encadenado Feroz is conditional
        public readonly float CritChance;
        public readonly float CritMultiplier;
        public readonly float CritMultiplierFactor;
        public readonly float StatAttackSpeedFactor;
        public readonly float QuiverFactor;
        public readonly float AttackSpeed;
        public readonly float RunFactor;
        public readonly float RunLossFactor;
        public readonly float IronHabitMoveFactor;
        public readonly float WalkSpeed;
        public readonly float RunSpeed;
        public readonly float LightDodgeBonus;
        public readonly float DodgeReachBonus;
        public readonly float DodgeDistance;
        public readonly float DodgeVigorFactor;
        public readonly float DodgeVigor;
        public readonly float DodgeInvulnerableBonus;
        public readonly float DodgeInvulnerable;
        public readonly float PlayerKg;
        public readonly float PoiseFactor;
        public readonly float Poise;
        public readonly float BlockVigorFactor;
        public readonly float BlockVigor;
        public readonly float BlockReductionBonus;
        public readonly float StatusFactor;
        public readonly float PoisonResist;
        public readonly float ShockResist;

        CombatStatSummary(
            float maxHealth, float livingBulwarkFactor,
            float potency, float basicDamage, float basicDamageFactor, float heavyDamage, float heavyDamageFactor,
            float critChance, float critMultiplier, float critMultiplierFactor,
            float statAttackSpeedFactor, float quiverFactor, float attackSpeed,
            float runFactor, float runLossFactor, float ironHabitMoveFactor, float walkSpeed, float runSpeed,
            float lightDodgeBonus, float dodgeReachBonus, float dodgeDistance,
            float dodgeVigorFactor, float dodgeVigor, float dodgeInvulnerableBonus, float dodgeInvulnerable,
            float playerKg, float poiseFactor, float poise,
            float blockVigorFactor, float blockVigor, float blockReductionBonus,
            float statusFactor, float poisonResist, float shockResist)
        {
            MaxHealth = maxHealth; LivingBulwarkFactor = livingBulwarkFactor;
            Potency = potency; BasicDamage = basicDamage; BasicDamageFactor = basicDamageFactor;
            HeavyDamage = heavyDamage; HeavyDamageFactor = heavyDamageFactor;
            CritChance = critChance; CritMultiplier = critMultiplier; CritMultiplierFactor = critMultiplierFactor;
            StatAttackSpeedFactor = statAttackSpeedFactor; QuiverFactor = quiverFactor; AttackSpeed = attackSpeed;
            RunFactor = runFactor; RunLossFactor = runLossFactor; IronHabitMoveFactor = ironHabitMoveFactor;
            WalkSpeed = walkSpeed; RunSpeed = runSpeed;
            LightDodgeBonus = lightDodgeBonus; DodgeReachBonus = dodgeReachBonus; DodgeDistance = dodgeDistance;
            DodgeVigorFactor = dodgeVigorFactor; DodgeVigor = dodgeVigor;
            DodgeInvulnerableBonus = dodgeInvulnerableBonus; DodgeInvulnerable = dodgeInvulnerable;
            PlayerKg = playerKg; PoiseFactor = poiseFactor; Poise = poise;
            BlockVigorFactor = blockVigorFactor; BlockVigor = blockVigor; BlockReductionBonus = blockReductionBonus;
            StatusFactor = statusFactor; PoisonResist = poisonResist; ShockResist = shockResist;
        }

        public static CombatStatSummary Compute(StatBlock stats, Loadout loadout, StatSheet sheet, PassiveCombat passives, float baseWalkSpeed,
            float bodyKg = CombatTuning.PlayerBodyKg)
        {
            float felt = StatRules.FeltKg(stats, loadout.Weight);
            bool heavy = loadout.WeightClass == WeightClass.Heavy;
            bool shieldOrHeavy = loadout.HasShield || heavy;
            float livingBulwark = passives?.MaxHealthFactor(shieldOrHeavy) ?? 1f;
            float maxHealth = StatRules.MaxHealth(stats) * livingBulwark;

            float potency = StatRules.Potency(stats, loadout.Main);
            float basicFactor = passives?.BasicDamageFactor ?? 1f;
            float history = WeaponHistoryRules.DamageFactor(loadout.Main);
            float basicDamage = (loadout.IsMagic ? loadout.MainDamage : loadout.MainDamage * potency) * basicFactor * history;
            // Always-on part of ChargedHeavyFactor (Brazo de Yunque); Encadenado Feroz depends on consecutive hits (conditional).
            float heavyFactor = passives?.HeavySkillFactor ?? 1f;
            float heavyDamage = CombatRules.Heavy(loadout, CombatTuning.ChargeLevels).Damage * potency * heavyFactor * history;

            float critChance = StatRules.CritChance(stats);
            float critMultFactor = passives?.CritMultiplierFactor ?? 1f;
            float critMult = StatRules.CritMultiplier(stats, loadout.IsMagic, critMultFactor);

            float statSpeedFactor = loadout.IsMagic ? 1f : StatRules.AttackSpeedFactor(stats);
            float quiverFactor = loadout.IsRanged && !loadout.IsMagic ? (passives?.QuiverFactor ?? 1f) : 1f;
            float sheetAttackSpeed = sheet?.AttackSpeedFactor ?? 1f;
            float attackSpeed = CombatRules.AttackSpeed(loadout, statSpeedFactor * sheetAttackSpeed * quiverFactor);

            float kg = CombatRules.PlayerKg(loadout, bodyKg);
            float runLoss = passives?.RunLossFactor ?? 1f;
            float runFactor = CombatRules.RunFactor(CombatTuning.PlayerBodyKg + felt, StatRules.RunDexterity(stats), runLoss);
            float sheetMoveSpeed = sheet?.MoveSpeedFactor ?? 1f;
            float ironHabitMove = passives?.IronHabitMove(heavy) ?? 1f;
            float gearSpeed = CombatRules.GearSpeed(felt);
            float walkSpeed = baseWalkSpeed * gearSpeed * sheetMoveSpeed * ironHabitMove;
            float runSpeed = baseWalkSpeed * gearSpeed * runFactor * sheetMoveSpeed * ironHabitMove;

            float lightDodge = loadout.WeightClass == WeightClass.Light ? (passives?.LightDodgeBonus ?? 0f) : 0f;
            float reachBonus = passives?.DodgeReachBonus ?? 0f;
            float dodgeDistance = (CombatRules.DodgeDistance(loadout, lightDodge, felt) + reachBonus) * ironHabitMove * StatRules.Agility(stats);
            float dodgeVigorFactor = passives?.DodgeVigorFactor ?? 1f;
            float dodgeVigor = CombatRules.DodgeVigor(loadout, felt) * StatRules.Quickness(stats) * dodgeVigorFactor;
            float dodgeInvulnBonus = passives?.DodgeInvulnerableBonus ?? 0f;
            float dodgeInvuln = StatRules.DodgeInvulnerable(stats, dodgeInvulnBonus);

            float poiseFactor = passives?.PoiseFactor ?? 1f;
            float poise = (kg + StatRules.Poise(stats) * CombatTuning.PoisePerConstitution) * poiseFactor;
            float blockVigorFactor = passives?.BlockVigorFactor ?? 1f;
            float blockVigor = StatRules.BlockVigorFactor(stats) * blockVigorFactor;
            float blockReductionBonus = passives?.BlockReductionBonus ?? 0f;

            float statusFactor = passives?.StatusFactor ?? 1f;
            float poisonResist = 1f - (1f - StatRules.StatusResist(stats, Status.Poison)) * statusFactor;
            float shockResist = 1f - (1f - StatRules.StatusResist(stats, Status.Shock)) * statusFactor;

            return new CombatStatSummary(
                maxHealth, livingBulwark,
                potency, basicDamage, basicFactor, heavyDamage, heavyFactor,
                critChance, critMult, critMultFactor,
                statSpeedFactor, quiverFactor, attackSpeed,
                runFactor, runLoss, ironHabitMove, walkSpeed, runSpeed,
                lightDodge, reachBonus, dodgeDistance,
                dodgeVigorFactor, dodgeVigor, dodgeInvulnBonus, dodgeInvuln,
                kg, poiseFactor, poise,
                blockVigorFactor, blockVigor, blockReductionBonus,
                statusFactor, poisonResist, shockResist);
        }
    }
}

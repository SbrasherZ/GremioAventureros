using System;

namespace AdventurersGuild.Core
{
    // Numeric passives as data (docs/HABILIDADES.md §4.3): each has five ranks with a value per rank and the shared rank costs.
    // Each modifier is read by the rule it touches (vigor costs, heavy damage, cooldowns, damage taken, ...) through PassiveCombat.
    public enum PassiveId
    {
        // Warrior
        AnvilArm, FeralChain, BattleRhythm, TannedHide, SecondWind, Momentum, Steadfast, GuardBreaker,
        // Marksman
        RightDistance, QuickHand, LightQuiver, SureStep, AlertFoot,
        // Sorcerer
        Concentration, AgileTongue, ArcaneEconomy, LongWave, ColdMind, Overcharge, ExtraProjectile, OpenChannel,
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
        public const int ArenaPoints = 30;          // HABILIDADES.md §4.3: the total at level 30
        public const int FeralChainMaxStacks = 3;
        public const float SecondWindVigor = 50;    // fixed, every rank
        public const float SecondWindCooldown = 300; // seconds
        public const float BreatherDelay = 3;       // seconds without attacking or being hit
        public const float BackToBackRange = 4;     // metres to the nearest ally
        public const float MomentumRange = 12;      // Impulso: metres to the enemy whose back you run at
        public const float MomentumAimAngle = 30;   // Impulso: degrees off the line to that enemy the run may point
        public const float RightDistanceFrom = 15;  // Distancia Justa: metres past which an arrow's hit counts
        public const float AlertFootWindow = 3;     // Pie Atento: seconds after a quick step or displacement skill to loose the arrow
        public const float ConcentrationDelay = 2;  // Concentración: seconds since the player last took a hit
        public const int ArcaneEconomyMinHits = 2;  // Economía Arcana: hits in one skill use needed to gain mana
        public const float OverchargeDamage = 1.30f; // Sobrecarga: damage multiplier on an overcharged skill use
    }

    public static class PassiveCatalog
    {
        static PassiveDef W(PassiveId id, float[] v, float[] v2 = null) => new PassiveDef { Id = id, Class = AdventurerClass.Warrior, Values = v, Values2 = v2 };
        static PassiveDef M(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Marksman, Values = v };
        static PassiveDef S(PassiveId id, float[] v) => new PassiveDef { Id = id, Class = AdventurerClass.Sorcerer, Values = v };
        static PassiveDef G(PassiveId id, float[] v) => new PassiveDef { Id = id, Values = v };

        // In enum order: All[(int)p] is p.
        public static readonly PassiveDef[] All =
        {
            W(PassiveId.AnvilArm,     new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + damage of charged heavies and heavy skills
            W(PassiveId.FeralChain,   new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // + damage per chained heavy (up to FeralChainMaxStacks)
            W(PassiveId.BattleRhythm, new[] { 0.2f, 0.3f, 0.4f, 0.5f, 0.6f }),       // seconds off every skill cooldown per landed basic swing
            W(PassiveId.TannedHide,   new[] { 0.02f, 0.04f, 0.06f, 0.08f, 0.10f }),  // − damage taken while attacking
            W(PassiveId.SecondWind,   new[] { 0.05f, 0.06f, 0.07f, 0.08f, 0.09f },   // life share that triggers it
                                    new[] { 0.10f, 0.11f, 0.12f, 0.13f, 0.15f }),  // heal, share of max life
            W(PassiveId.Momentum,     new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // + run speed toward an enemy's back
            W(PassiveId.Steadfast,    new[] { 0.30f, 0.25f, 0.20f, 0.15f, 0.10f }),  // + damage of the light hits a charge now holds through
            W(PassiveId.GuardBreaker, new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // + vigor an enemy pays to block your heavy
            M(PassiveId.RightDistance, new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f }), // + damage of an arrow hitting past RightDistanceFrom
            M(PassiveId.QuickHand,    new[] { 0.08f, 0.16f, 0.24f, 0.32f, 0.40f }),  // + speed of the over-draw
            M(PassiveId.LightQuiver,  new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f }),  // + attack speed with a bow or crossbow (draw and cadence)
            M(PassiveId.SureStep,     new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // + move speed while drawing or holding a draw
            M(PassiveId.AlertFoot,       new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // + damage of the next arrow after a quick step or displacement skill
            S(PassiveId.Concentration,   new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f }), // + damage while ConcentrationDelay has passed since last hit
            S(PassiveId.AgileTongue,     new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }), // − skill prep time and + focus charge speed
            S(PassiveId.ArcaneEconomy,   new[] { 2f, 4f, 6f, 8f, 10f }),               // mana gained once per use at ArcaneEconomyMinHits hits
            S(PassiveId.LongWave,        new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }), // + maximum skill range (Radius stays)
            S(PassiveId.ColdMind,        new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // chance to resist an attack that interrupts a cast
            S(PassiveId.Overcharge,      new[] { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f }), // chance a skill use deals × OverchargeDamage
            S(PassiveId.ExtraProjectile, new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }), // chance a projectile skill launches one extra projectile
            S(PassiveId.OpenChannel,     new[] { 0.50f, 0.55f, 0.60f, 0.65f, 0.70f }), // walk speed share while preparing a mana skill with Prep > 0
            G(PassiveId.SecondStep,   new[] { 0.04f, 0.08f, 0.12f, 0.16f, 0.20f }),  // − quick step vigor
            G(PassiveId.Breather,     new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // + vigor regen after BreatherDelay
            G(PassiveId.Opportunist,  new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + damage to downed or stunned enemies
            G(PassiveId.ColdBlood,    new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // − duration of statuses on you
            G(PassiveId.BackToBack,   new[] { 0.02f, 0.04f, 0.06f, 0.08f, 0.10f }),  // − damage taken with an ally near
            G(PassiveId.PackMule,     new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f }),  // − share of the weight's running penalty
            G(PassiveId.Adrenaline,   new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f }),  // + move speed at no life (scaled by life missing)
            G(PassiveId.FirstStrike,  new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f }),  // + damage of the first hit on each enemy
        };

        public static PassiveDef Of(PassiveId p) => All[(int)p];
    }

    // The ranks one character has bought, within a point budget.
    public sealed class PassiveBuild
    {
        readonly int[] ranks = new int[PassiveCatalog.All.Length];
        public readonly int Points;
        // The build's class: only its class passives (and the general ones) give anything or can be bought. Changing it refunds the others.
        public AdventurerClass Class { get; private set; } = AdventurerClass.Warrior;

        public PassiveBuild(int points = PassiveTuning.ArenaPoints) { Points = points; }

        public int Rank(PassiveId p) => ranks[(int)p];
        public static int CostTo(int rank) { int c = 0; for (int i = 0; i < rank; i++) c += PassiveTuning.RankCost[i]; return c; }
        public int Spent { get { int s = 0; foreach (int r in ranks) s += CostTo(r); return s; } }
        public int Left => Points - Spent;
        public bool Usable(PassiveId p) { var c = PassiveCatalog.Of(p).Class; return c == null || c == Class; }

        public bool CanRaise(PassiveId p) => Usable(p) && Rank(p) < PassiveTuning.Ranks && PassiveTuning.RankCost[Rank(p)] <= Left;
        public bool CanLower(PassiveId p) => Rank(p) > 0;
        public bool Raise(PassiveId p) { if (!CanRaise(p)) return false; ranks[(int)p]++; return true; }
        public bool Lower(PassiveId p) { if (!CanLower(p)) return false; ranks[(int)p]--; return true; }
        public void Clear() => Array.Clear(ranks, 0, ranks.Length);

        public void SetClass(AdventurerClass c)
        {
            Class = c;
            foreach (var d in PassiveCatalog.All) if (!Usable(d.Id)) ranks[(int)d.Id] = 0;
        }

        // The value at the current rank; 0 when not bought (or another class's passive).
        public float Value(PassiveId p) => Rank(p) > 0 && Usable(p) ? PassiveCatalog.Of(p).Values[Rank(p) - 1] : 0;
        public float Value2(PassiveId p) => Rank(p) > 0 && Usable(p) ? PassiveCatalog.Of(p).Values2[Rank(p) - 1] : 0;
    }

    // Per-use passive state for one skill cast (Sobrecarga, Proyectil Extra, Economía Arcana): outlives the swing while pulses and projectiles land.
    public sealed class SkillUse
    {
        readonly PassiveCombat passives;
        int hits, extraLeft;
        bool manaGranted;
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
        double secondWindReady = double.NegativeInfinity, lastCombat = double.NegativeInfinity, alertUntil = double.NegativeInfinity, lastHit = double.NegativeInfinity;

        public PassiveCombat(PassiveBuild build) { Build = build; }

        float V(PassiveId p) => Build?.Value(p) ?? 0;

        // A new fight (a new wave): the chain, the first-strike target, Segundo Aliento's wait, Pie Atento and Concentración start over.
        public void Reset() { Chain = 0; lastTarget = null; secondWindReady = lastCombat = alertUntil = lastHit = double.NegativeInfinity; }

        // Brazo de Yunque and Encadenado Feroz: × damage of a charged heavy, from the chain so far.
        public float ChargedHeavyFactor => (1 + V(PassiveId.AnvilArm)) * (1 + Chain * V(PassiveId.FeralChain));
        // Brazo de Yunque on a heavy skill (SkillRules.IsHeavy).
        public float HeavySkillFactor => 1 + V(PassiveId.AnvilArm);
        // A charged heavy resolved: landed, it adds to the chain; a miss breaks it, as a quick step does.
        public void HeavyResolved(bool landed) => Chain = landed ? Math.Min(PassiveTuning.FeralChainMaxStacks, Chain + 1) : 0;
        public void Dodged() => Chain = 0;

        // Ritmo de Batalla: a basic swing that landed takes seconds off every skill cooldown.
        public void BasicLanded(SkillBar bar) { if (V(PassiveId.BattleRhythm) > 0) bar.Shorten(V(PassiveId.BattleRhythm)); }

        // Piel Curtida (while attacking) and Espalda con Espalda (an ally within BackToBackRange): × damage taken.
        public float DamageTakenFactor(bool attacking, float allyDistance) =>
            (attacking ? 1 - V(PassiveId.TannedHide) : 1) * (allyDistance <= PassiveTuning.BackToBackRange ? 1 - V(PassiveId.BackToBack) : 1);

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
        public float SpeedFactor(float health, float maxHealth) => 1 + V(PassiveId.Adrenaline) * Math.Clamp(1 - health / maxHealth, 0, 1);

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
    }
}

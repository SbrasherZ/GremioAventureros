using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;

// One side of a duel. Every number comes from Core; Assumptions gives what only the arena knows.
abstract class Fighter
{
    public double Health, MaxHealth, Barrier, BarrierUntil, NextAt, MightUntil = -1, HasteUntil = -1, FlurryUntil = -1, GuardUntil = -1, StunUntil, CurseUntil;
    public bool Ranged, HasShield, Thief;
    public string Name;
    public abstract void Act(double now, Fighter foe, Random rng, double distance);
    // damage before the target's defence; b: the blow for an enemy target's own rules (null: another person's)
    public abstract double Taken(Blow b);

    public virtual double FirstDelay => 0.3; // seconds from deciding to attack to the first blow
    protected double Gives(double now) => (now < MightUntil ? SkillTuning.MightDamage : 1) * (now < CurseUntil ? CombatTuning.CurseDamageFactor : 1);
    // Statuses a skill leaves: the curse, and the poison of a pool (all its stacks for their whole time).
    protected static void Afflict(SkillRecipe r, Fighter foe, double now)
    {
        foreach (var e in r.Effects)
            if (e.Kind == SkillEffectKind.Inflict && e.Status == Status.Curse) foe.CurseUntil = now + CombatTuning.CurseTime;
            else if (e.Kind == SkillEffectKind.Inflict && e.Status == Status.Poison) foe.Health -= CombatTuning.PoisonPerSecondPerStack * CombatTuning.PoisonMaxStacks * CombatTuning.PoisonTime;
    }
    protected void Pay(double lifeShare) => Health -= MaxHealth * lifeShare;

    public double Receive(double now, Fighter from, Blow b, bool shot, Random rng, double backBonus = 0)
    {
        if (rng.NextDouble() >= (shot ? Assumptions.RangedHit : Assumptions.MeleeHit)) return 0;
        bool behind = rng.NextDouble() < (from.Thief ? Assumptions.ThiefBackstab : Assumptions.Backstab);
        if (HasShield && !behind && rng.NextDouble() < Assumptions.ShieldBlock) return 0;
        double d = Taken(b) * (behind ? CombatTuning.BackstabMultiplier * (1 + backBonus / 100) : 1);
        if (now < GuardUntil) d *= SkillTuning.GuardTaken;
        if (now < BarrierUntil && Barrier > 0) { double held = Math.Min(Barrier, d); Barrier -= held; d -= held; }
        Health -= d;
        if (!from.Ranged && Ranged && rng.NextDouble() < Assumptions.Interrupt) NextAt = Math.Max(NextAt, now + CombatTuning.PlayerFlinchTime + 0.6);
        return d;
    }

    protected void Grant(Buff b, double now, double seconds)
    {
        if (b == Buff.Might) MightUntil = now + seconds;
        else if (b == Buff.Haste) HasteUntil = now + seconds;
        else if (b == Buff.Flurry) FlurryUntil = now + seconds;
        else if (b == Buff.Guard) GuardUntil = now + seconds;
    }
    protected double Pace(double now) => (now < HasteUntil ? SkillTuning.HasteSpeed : 1) * (now < FlurryUntil ? SkillTuning.FlurryAttackSpeed : 1);
}

// A person as the player fights: real weapon, stats, skills, stamina, mana and ki (the formulas ArenaPlayer calls).
sealed class Hero : Fighter
{
    public readonly StatBlock Stats;
    public readonly Loadout Hands;
    readonly SkillRecipe[] skills;
    readonly double[] ready;
    readonly float speed;
    double stamina, staminaMax, pool, poolMax, poolRegen, ki, lastSpend = -10, lastSkill = -10, clock, poolClock;
    int step;
    public double SkillDamage, BasicDamage;

    public Hero(AdventurerClass c, int level, Rarity rarity, int seed)
    {
        Name = c.ToString();
        Stats = StatRules.Suggested(c, level);
        var family = ClassWeapons.Of(c)[0];
        bool shield = c == AdventurerClass.Knight;
        Weapon main;
        do main = WeaponGenerator.Generate(family, seed++, null, rarity);
        while (main.Hands == Handedness.OffHandOnly || (shield && main.Hands != Handedness.OneHanded));
        Hands = new Loadout(main, shield ? WeaponGenerator.Generate(WeaponFamily.Shield, seed, null, rarity) : null, armourTier: Assumptions.ArmourTier);
        skills = SkillRules.UnlockedSkills(DuelRules.Skills(c), level);
        ready = new double[skills.Length];
        Health = MaxHealth = StatRules.MaxHealth(Stats);
        stamina = staminaMax = StatRules.MaxStamina(Stats);
        bool magic = Hands.IsMagic;
        pool = poolMax = magic ? StatRules.MaxMana(Stats) : CombatTuning.SkillVigorMax;
        poolRegen = magic ? StatRules.ManaRegen(Stats, true) : CombatTuning.SkillVigorRegen;
        speed = magic ? 1 : StatRules.AttackSpeedFactor(Stats);
        Ranged = Hands.IsRanged;
        HasShield = Hands.HasShield;
        Thief = c == AdventurerClass.Thief;
    }

    public override double Taken(Blow b)
    {
        double physical = CombatRules.IsPhysical(b.Kind) ? b.Damage : 0, magical = b.Damage - physical + b.Damage * b.ElementShare;
        return physical * (1 - Hands.DefenceReduction(false)) + magical * (1 - Hands.DefenceReduction(true));
    }

    bool Bow => Hands.MainProfile.Family is WeaponFamily.Bow or WeaponFamily.Crossbow;
    public override double FirstDelay => Bow ? CombatRules.DrawTime(Hands.Speed * StatRules.DrawSpeedFactor(Stats)) : CombatRules.SwingTime(Hands, speed) * CombatTuning.LightHitAt;

    void Flow(double now)
    {
        double from = Math.Max(clock, lastSpend + CombatTuning.VigorRegenDelay);
        if (now > from) stamina = Math.Min(staminaMax, stamina + (now - from) * CombatTuning.VigorRegen);
        double skillFrom = Hands.IsMagic ? poolClock : Math.Max(poolClock, lastSkill + CombatTuning.SkillVigorRegenDelay);
        if (now > skillFrom) pool = Math.Min(poolMax, pool + (now - skillFrom) * poolRegen);
        clock = poolClock = now;
    }

    bool Pays(SkillRecipe r) => SkillRules.UsesKi(r) ? ki >= r.Cost : pool >= r.Cost * CombatRules.SkillCostFactor(Hands, r);

    public override void Act(double now, Fighter foe, Random rng, double distance)
    {
        Flow(now);
        double pace = Pace(now);
        double swing = CombatRules.SwingTime(Hands, speed) / pace;
        float basic = SkillRules.BasePower(Hands);

        int best = -1;
        double bestRate = 0;
        for (int i = 0; i < skills.Length; i++)
        {
            var r = skills[i];
            if (now < ready[i] || !Pays(r)) continue;
            if (r.LifeShare > 0 && Health / MaxHealth <= DuelTuning.WarlockBloodPriceMinLifeShare) continue;
            double rate;
            if (r.Has(SkillEffectKind.Heal)) rate = Health / MaxHealth < Assumptions.HealBelow ? 1e6 : 0;
            else if (SkillRules.Shields(r)) rate = Barrier > 0 && now < BarrierUntil ? 0 : 1e5;
            else if (r.Sum(SkillEffectKind.Damage) > 0 && !r.Has(SkillEffectKind.Riposte)) rate = r.Sum(SkillEffectKind.Damage) * r.Hits / (r.Prep + swing + r.Hits * r.Interval);
            else rate = r.Has(SkillEffectKind.Grant) ? 1e4 : 0;
            if (rate > bestRate) { best = i; bestRate = rate; }
        }
        if (best >= 0)
        {
            var r = skills[best];
            float cost = r.Cost * CombatRules.SkillCostFactor(Hands, r);
            if (SkillRules.UsesKi(r)) ki -= cost; else { pool -= cost; lastSkill = now; }
            if (r.LifeShare > 0) Pay(r.LifeShare);
            ready[best] = now + r.Cooldown;
            double prep = r.Prep * CombatRules.SkillPrepFactor(Hands, r), length = prep + (r.Motion == SkillMotion.None ? 0.15 : r.Motion == SkillMotion.Heavy ? CombatRules.HeavyTime(Hands, speed) / pace : swing);
            foreach (var e in r.Effects)
                if (e.Kind == SkillEffectKind.Grant) Grant(e.Buff, now, e.Value > 0 ? e.Value : SkillTuning.BuffTime);
            if (r.Has(SkillEffectKind.Heal))
                Health = Math.Min(MaxHealth, Health + SkillRules.HitHeal(basic, r) * StatRules.HealFactor(Stats));
            if (SkillRules.Shields(r)) { Barrier = SkillRules.BarrierPoints(r, StatRules.MaxMana(Stats), basic * StatRules.HealFactor(Stats)); BarrierUntil = now + r.Duration; }
            if (r.Sum(SkillEffectKind.Damage) > 0)
                for (int h = 0; h < r.Hits; h++)
                {
                    double dealt = foe.Receive(now, this, Strike(SkillRules.HitDamage(basic, r), r.Motion == SkillMotion.Heavy, rng, now), r.Shape == SkillShape.Shot || Ranged, rng, r.Sum(SkillEffectKind.BackBonus));
                    SkillDamage += dealt;
                    if (dealt > 0 && h == 0) Afflict(r, foe, now);
                    Health = Math.Min(MaxHealth, Health + SkillRules.DrainHeal((float)dealt, r.Sum(SkillEffectKind.Drain)));
                    if (r.Has(SkillEffectKind.GainKi) && dealt > 0) ki = Math.Min(CombatTuning.KiMax, ki + r.Sum(SkillEffectKind.GainKi));
                    if (r.Has(SkillEffectKind.Stun) && dealt > 0 && now > foe.StunUntil + SkillTuning.StunResist) { foe.StunUntil = now + r.Sum(SkillEffectKind.Stun); foe.NextAt = Math.Max(foe.NextAt, foe.StunUntil); }
                }
            NextAt = now + length;
            return;
        }

        float stam = CombatRules.LightVigorCost(Hands);
        if (stamina < stam)
        {
            NextAt = lastSpend + CombatTuning.VigorRegenDelay + staminaMax * Assumptions.StaminaRest / CombatTuning.VigorRegen;
            if (NextAt <= now) NextAt = now + 0.2;
            return;
        }
        if (stam > 0) { stamina -= stam; lastSpend = now; }
        var light = CombatRules.Light(Hands, step++);
        double got = foe.Receive(now, this, Strike(light.Damage * (Bow ? CombatRules.ShotFactor(Hands) : 1), false, rng, now, potency: !Hands.IsMagic, kind: light), Ranged, rng);
        BasicDamage += got;
        if (got > 0) ki = Math.Min(CombatTuning.KiMax, ki + CombatTuning.KiPerBasic);
        NextAt = now + (Bow ? CombatRules.DrawTime(Hands.Speed * StatRules.DrawSpeedFactor(Stats) * (float)pace) + Assumptions.DrawPause : swing);
    }

    Blow Strike(float damage, bool heavy, Random rng, double now, bool potency = true, Blow? kind = null)
    {
        var like = kind ?? CombatRules.Light(Hands, 0);
        float factor = StatRules.DamageFactor(Stats, Hands.Main, StatRules.RollCrit(Stats, rng), 1, potency) * (float)Gives(now);
        return new Blow(damage * factor, like.Kind, like.Element, like.ElementShare, like.Reach, heavy, 0);
    }
}

// Whatever fights by an enemy's table: the monsters, and a guild companion or duelist (EnemySpec.Duelist).
sealed class Scripted : Fighter
{
    public readonly EnemySpec Spec;
    readonly double[] ready;
    double mana, vigor, ki, clock;

    public Scripted(EnemySpec e)
    {
        Spec = e;
        Name = e.Duelist != null ? e.Duelist.Class.ToString() : e.Species + (e.Elite != EliteKind.None ? "+" : "");
        Health = MaxHealth = e.MaxHealth;
        Barrier = e.OpeningBarrier;
        BarrierUntil = Barrier > 0 ? 1e9 : 0;
        Ranged = e.Shoots;
        HasShield = e.HasShield;
        Thief = e.Duelist?.Class == AdventurerClass.Thief;
        mana = e.MaxMana;
        vigor = CombatTuning.SkillVigorMax;
        ready = new double[e.Combos.Length];
    }

    public double WeaponFactor = 1; // Assumptions.CompanionWeaponPower: what a companion's own weapon would add
    public static Scripted Armed(AdventurerClass c, int level, Rarity rarity, int seed)
    {
        var f = Companion(c, level);
        f.WeaponFactor = System.Math.Pow(WeaponGenerator.Generate(ClassWeapons.Of(c)[0], seed, null, rarity).Damage / (double)PowerTuning.ReferenceWeaponDamage, Assumptions.CompanionWeaponPower);
        return f;
    }

    public static Scripted Companion(AdventurerClass c, int level) => new Scripted(new EnemySpec
    {
        Species = Species.Goblin, Weapon = DuelRules.Style(c, true),
        Duelist = new Duelist { Class = c, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(c, level), Skilled = true, Known = SkillRules.UnlockedSkills(DuelRules.Skills(c), level) },
    });

    public override double Taken(Blow b) => CombatRules.DamageTo(Spec, b, false, true, false).Damage; // "staggered": its guard is in MeleeHit already

    public override void Act(double now, Fighter foe, Random rng, double distance)
    {
        mana = Math.Min(Spec.MaxMana, mana + (now - clock) * Spec.ManaRegen);
        vigor = Math.Min(CombatTuning.SkillVigorMax, vigor + (now - clock) * CombatTuning.SkillVigorRegen);
        clock = now;
        var combos = Spec.Combos;
        var basics = new List<int>();
        var cast = new List<int>();
        for (int i = 0; i < combos.Length; i++)
        {
            var first = combos[i][0];
            if (first.Recipe == null) { if (mana >= first.Mana) basics.Add(i); continue; }
            var r = first.Recipe;
            bool selfUseful = first.Grants != null || (SkillRules.Shields(r) && r.Shape != SkillShape.Ally && !(Barrier > 0 && now < BarrierUntil));
            if (now < ready[i] || mana < first.Mana || vigor < first.VigorCost || ki < first.KiCost || (first.Damage <= 0 && !selfUseful)
                || r.Has(SkillEffectKind.Stealth) || r.Has(SkillEffectKind.Riposte) || r.Has(SkillEffectKind.BlinkBehind) || r.Shape == SkillShape.Ally
                || (r.LifeShare > 0 && Health / MaxHealth <= DuelTuning.WarlockBloodPriceMinLifeShare)) continue; // DuelRules.SkillEligible
            cast.Add(i);
        }
        int pick = cast.Count > 0 && rng.NextDouble() < DuelTuning.SkillChance ? cast[rng.Next(cast.Count)] : basics.Count > 0 ? basics[rng.Next(basics.Count)] : -1;
        if (pick < 0) { NextAt = now + 0.5; return; }
        var combo = combos[pick];
        double t = 0, pace = Pace(now);
        foreach (var a in combo)
        {
            t += (a.Windup * Spec.WindupFactor + a.Active) / pace;
            mana -= a.Mana; vigor -= a.VigorCost; ki -= a.KiCost;
            if (a.LifeShare > 0) Pay(a.LifeShare);
            if (a.Grants != null) foreach (var g in a.Grants) Grant(g, now, SkillTuning.BuffTime);
            if (a.Recipe != null && SkillRules.Shields(a.Recipe)) { Barrier = SkillRules.BarrierPoints(a.Recipe, Spec.MaxMana, 0); BarrierUntil = now + a.Recipe.Duration; }
            if (a.Damage > 0)
                for (int s = 0; s < 1; s++) // one projectile of a fan hits a lone target
                {
                    double dealt = foe.Receive(now, this, new Blow((float)(a.Damage * Spec.DamageFactor * WeaponFactor * Gives(now)), a.Spell || (Spec.Weapon == GoblinWeapon.Focus) ? DamageKind.Magic : DamageKind.Slash, Element.None, 0, a.Reach, a.Heavy, 0), a.Ranged, rng, a.BackBonus);
                    if (dealt > 0 && a.Recipe != null && a.Mana > 0) Afflict(a.Recipe, foe, now);
                    if (dealt > 0) { ki = Math.Min(Spec.MaxKi, ki + (a.Recipe == null ? CombatTuning.KiPerBasic : a.KiGain)); Health = Math.Min(MaxHealth, Health + SkillRules.DrainHeal((float)dealt, a.Drain)); }
                }
            t += a.Recovery / pace;
        }
        if (combo[0].Cooldown > 0) ready[pick] = now + combo[0].Cooldown;
        t += Spec.Data.AttackCooldown * Spec.CooldownFactor * (0.8 + 0.5 * rng.NextDouble()) * (Spec.Duelist != null && Spec.Shoots ? DuelTuning.ShooterCooldownFactor : 1);
        NextAt = now + t;
    }
}

static class FightSim
{
    // 1: a wins, 0: b wins, 0.5: a draw; seconds it took. b may be several who come together (a dungeon room).
    public static (double score, double seconds, double healthLeft) Run(Fighter a, IReadOnlyList<Fighter> b, Random rng)
    {
        double walk = Assumptions.StartDistance / Assumptions.CloseSpeed;
        foreach (var f in b)
        {
            f.NextAt = f.FirstDelay + 0.3 * rng.NextDouble() + (f.Ranged ? 0 : a.Ranged ? walk : walk / 2);
        }
        a.NextAt = a.FirstDelay + 0.3 * rng.NextDouble() + (a.Ranged ? 0 : b.Any(f => !f.Ranged) ? walk / 2 : walk);
        double now = 0;
        while (now < Assumptions.FightLimit)
        {
            var foe = b.FirstOrDefault(f => f.Health > 0);
            if (foe == null) return (1, now, a.Health / a.MaxHealth);
            if (a.Health <= 0) return (0, now, 0);
            Fighter next = a;
            foreach (var f in b) if (f.Health > 0 && f.NextAt < next.NextAt) next = f;
            now = Math.Max(now, next.NextAt);
            next.Act(now, next == a ? foe : a, rng, 0);
            if (next.NextAt <= now) next.NextAt = now + 0.05;
        }
        double sa = a.Health / a.MaxHealth, sb = b.Sum(f => Math.Max(0, f.Health)) / b.Sum(f => f.MaxHealth);
        return (sa > sb ? 1 : sa < sb ? 0 : 0.5, now, sa);
    }
}

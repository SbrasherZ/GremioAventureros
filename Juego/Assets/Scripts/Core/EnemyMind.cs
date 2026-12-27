using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // What an enemy can see the player do (only once the animation has started, never the key press).
    public enum PlayerMove { Basic, ChargeStart, Heavy, Feint, HeavyMissed, Dash, Guard, ShieldBash, Shot }

    // What an enemy reads in its memory. Feint is not a habit: it is shown when the enemy bit one.
    public enum Habit { None, BasicSpam, Heavy, DashSpam, Turtle, Feint, Kiting }

    // What the arena executes. Each has a visible tell there: the guard rising, the sidestep, the blue flash before a parry.
    public enum EnemyResponse { None, Guard, Sidestep, StepBack, Parry, Strike }

    public enum PericiaBand { Brute, Instinctive, Trained, Veteran, Master }

    // How it manages its vigor (EnemyMind.Pace): fight; rest (no attacks, keeps out of reach until it has its breath back);
    // spent (a Brute that ran dry: stands gasping, an opening).
    public enum VigorMood { Fight, Rest, Spent }

    // A duelist's quick step on the attack (EnemyMind.StepIn): straight in, or in and around to the side.
    public enum Approach { None, In, Around }

    // Numbers of the enemy combat AI (docs/borradores/ia_enemigos.md §2, §3, §4, §7). Provisional.
    public static class EnemyAiTuning
    {
        public const int InstinctiveFrom = 11, TrainedFrom = 31, VeteranFrom = 56, MasterFrom = 81;
        public const double ReadChanceAtMax = 0.8;      // ReadChance = this × (pericia − 10) / 90, zero below 11
        public const float ReactionDelayMax = 0.6f, ReactionDelayMin = 0.15f; // linear from pericia 1 to 100
        public const double ParryReadShare = 0.75, MaxParryChance = 0.6; // ParryChance = ReadChance × share, capped, per heavy
        public static readonly double[] FeintBiteChance = { 0, 0.9, 0.6, 0.35, 0.15 }; // PericiaBand order
        public const double FeintMemoryFactor = 0.5;     // a Veteran or Master that bit a feint bites the next one at this share
        public static readonly int[] MemoryLengthByBand = { 0, 3, 5, 8, 12 };
        public const double MemoryWindowSeconds = 8;
        public const double HabitShare = 0.6;
        public const int HabitMinCount = 3;              // and 3 basics in a row are a habit always
        public const double ParryCooldown = 4, DodgeCooldown = 3, GuardCooldown = 2.5, SameCounterCooldown = 6;
        // Instinct, not reading: a guard or a sidestep against a blow coming at its face, as the arena had before.
        public const double BaseGuardChance = 0.35, BaseDodgeChance = 0.22, AgileDodgeChance = 0.45;
        public const float SightAngle = 60;              // it only sees what is this many degrees off its front
        public const float ReactRange = 3.2f;            // metres within which it answers what it sees
        public const float SustainedGuardSeconds = 1;    // a held guard is seen as one more "guard" every this many seconds

        // Pericia (§2.2): the species' range, the boss template, the pack.
        public static readonly int[] SpeciesPericiaMin = { 1, 5, 12, 35, 1, 6, 1, 1, 14, 8, 1, 16 }; // Species order; the chief rolls as a hobgoblin
        public static readonly int[] SpeciesPericiaMax = { 3, 10, 15, 45, 3, 10, 2, 2, 20, 14, 3, 24 };
        public const int BossPericiaBonus = 20;
        public const int PackPericiaPerMate = 2, PackPericiaMax = 6, AlonePericiaMalus = 3;
        public const float PackRadius = 8;               // packmates within this many metres count

        // Kiting (§4 "Distancia", §6.3 "Carga de cierre"): the player kept at least KitingRange away for KitingSeconds, or for
        // KitingSecondsShooting when it saw a shot or a quick step in that time, and the chief charges; not again for ChargeCooldown.
        public const float KitingRange = 5;
        public const double KitingSeconds = 3, KitingSecondsShooting = 1.5, ChargeCooldown = 8;

        // Vigor, as shares of its pool (EnemyMind.Pace). A Brute fights until it cannot pay for its cheapest blow, then is spent
        // until BruteRecoverShare; Instinctive and Trained rest under TiredRestFrom until TiredResumeAt; Veteran and up back off
        // sooner, before running dry, and come back nearly full.
        public const float BruteRecoverShare = 0.6f;
        public const float TiredRestFrom = 0.3f, TiredResumeAt = 0.6f;
        public const float VeteranRestFrom = 0.45f, VeteranResumeAt = 0.85f;
    }

    public static class EnemyPericia
    {
        // From the enemy's seed, in its own stream so the other rolls of that seed do not shift.
        public static int Roll(EnemySpec e)
        {
            if (e.Pericia is int overridePericia) return Clamp(overridePericia);
            if (e.Duelist != null) return Clamp(e.Duelist.Pericia);
            var r = new Random(unchecked(e.Seed * 7919 + 17));
            int s = (int)e.Species;
            int p = EnemyAiTuning.SpeciesPericiaMin[s] + r.Next(EnemyAiTuning.SpeciesPericiaMax[s] - EnemyAiTuning.SpeciesPericiaMin[s] + 1);
            if (e.IsBoss) p += EnemyAiTuning.BossPericiaBonus;
            if (e.Elite != EliteKind.None) p += EliteTuning.PericiaBonus;
            return Clamp(p);
        }

        // Live, for wolves: +2 per packmate close by up to +6; alone, −3. Kill two and the third fights worse.
        public static int WithPack(int pericia, int packmates) =>
            Clamp(pericia + (packmates == 0 ? -EnemyAiTuning.AlonePericiaMalus : Math.Min(EnemyAiTuning.PackPericiaMax, packmates * EnemyAiTuning.PackPericiaPerMate)));

        static int Clamp(int p) => Math.Max(1, Math.Min(100, p));

        public static PericiaBand Band(int p) => p >= EnemyAiTuning.MasterFrom ? PericiaBand.Master : p >= EnemyAiTuning.VeteranFrom ? PericiaBand.Veteran
            : p >= EnemyAiTuning.TrainedFrom ? PericiaBand.Trained : p >= EnemyAiTuning.InstinctiveFrom ? PericiaBand.Instinctive : PericiaBand.Brute;

        public static double ReadChance(int p) => p < EnemyAiTuning.InstinctiveFrom ? 0 : Math.Min(EnemyAiTuning.ReadChanceAtMax, EnemyAiTuning.ReadChanceAtMax * (p - 10) / 90.0);
        public static double ParryChance(int p) => Math.Min(EnemyAiTuning.MaxParryChance, ReadChance(p) * EnemyAiTuning.ParryReadShare);
        public static float ReactionDelay(int p) => Math.Max(EnemyAiTuning.ReactionDelayMin,
            EnemyAiTuning.ReactionDelayMax - (EnemyAiTuning.ReactionDelayMax - EnemyAiTuning.ReactionDelayMin) * (Clamp(p) - 1) / 99f);
    }

    public readonly struct Reaction
    {
        public readonly EnemyResponse Response;
        public readonly Habit Read;      // what it read (None: answered on instinct, or nothing)
        public readonly bool Correct;    // the read roll picked the counter (false: a random answer it knows)
        public readonly float Delay;     // seconds before it may act
        public Reaction(EnemyResponse r, Habit read, bool correct, float delay) { Response = r; Read = read; Correct = correct; Delay = delay; }
        public static readonly Reaction Nothing = new Reaction(EnemyResponse.None, Habit.None, false, 0);
    }

    // One enemy's head: a short memory of what the player did, its Pericia, and the choice of answer. Pure: the time comes in,
    // the randomness is injected. The species decides which answers its body has (EnemySpec.CanBlock/CanDodge/CanParry);
    // the Pericia decides how well it picks them. Memory is per enemy, for the arena's one player.
    public sealed class EnemyMind
    {
        public readonly EnemySpec Spec;
        public readonly int BasePericia;
        public int Pericia;              // BasePericia with the live pack modifier
        public PericiaBand Band => EnemyPericia.Band(Pericia);
        public Habit LastRead { get; private set; }
        public bool LastCorrect { get; private set; }
        public EnemyResponse LastResponse { get; private set; }
        public VigorMood Mood { get; private set; }

        readonly Random rng;
        readonly List<(PlayerMove move, double at)> memory = new List<(PlayerMove, double)>();
        readonly double[] readyAt = new double[6], counterReadyAt = new double[6]; // EnemyResponse order
        bool chargeCommitted;
        double feintNotedAt = double.NegativeInfinity;
        double farSince = double.NaN, shieldChargeReadyAt = double.NegativeInfinity;
        bool resting;

        public EnemyMind(EnemySpec spec, Random rng)
        {
            Spec = spec;
            this.rng = rng;
            Pericia = BasePericia = EnemyPericia.Roll(spec);
        }

        public void SetPackmates(int mates) => Pericia = EnemyPericia.WithPack(BasePericia, mates);

        public IReadOnlyList<(PlayerMove move, double at)> Memory => memory;

        // The player did something this enemy saw. inReach: close and coming at its face, so it may answer.
        public Reaction See(PlayerMove move, double now, bool inReach)
        {
            Remember(move, now);
            var band = Band;
            var r = Decide(move, now, inReach, band);
            if (r.Response != EnemyResponse.None)
            {
                readyAt[(int)r.Response] = now + Cooldown(r.Response);
                if (r.Read != Habit.None && r.Correct) counterReadyAt[(int)r.Response] = now + EnemyAiTuning.SameCounterCooldown;
            }
            if (r.Response != EnemyResponse.None || r.Read != Habit.None)
            {
                LastRead = r.Read;
                LastCorrect = r.Correct;
                LastResponse = r.Response;
            }
            return r;
        }

        Reaction Decide(PlayerMove move, double now, bool inReach, PericiaBand band)
        {
            float delay = EnemyPericia.ReactionDelay(Pericia);
            switch (move)
            {
                case PlayerMove.ChargeStart:
                {
                    chargeCommitted = false;
                    if (!inReach || band == PericiaBand.Brute) return Reaction.Nothing; // a brute does not watch the charge
                    double bite = EnemyAiTuning.FeintBiteChance[(int)band] * (now - feintNotedAt <= EnemyAiTuning.MemoryWindowSeconds ? EnemyAiTuning.FeintMemoryFactor : 1);
                    if (rng.NextDouble() >= bite) return Reaction.Nothing;
                    var r = HeavyAnswer(now, band, true, delay);
                    chargeCommitted = r.Response != EnemyResponse.None;
                    return r;
                }
                case PlayerMove.Feint:
                {
                    bool bitten = chargeCommitted;
                    chargeCommitted = false;
                    if (bitten)
                    {
                        if (band >= PericiaBand.Veteran) feintNotedAt = now;
                        return new Reaction(EnemyResponse.None, Habit.Feint, false, delay);
                    }
                    // A Veteran that already noted this player's feint punishes the cancelled charge.
                    if (inReach && band >= PericiaBand.Veteran && now - feintNotedAt <= EnemyAiTuning.MemoryWindowSeconds && Ready(EnemyResponse.Strike, now, true))
                        return new Reaction(EnemyResponse.Strike, Habit.Feint, true, delay);
                    return Reaction.Nothing;
                }
                case PlayerMove.Heavy:
                {
                    bool answered = chargeCommitted;
                    chargeCommitted = false;
                    if (!inReach || answered) return Reaction.Nothing;
                    if (band == PericiaBand.Brute) return Instinct(now, delay); // eats it, or raises its guard as before
                    var r = HeavyAnswer(now, band, false, delay);
                    return r.Response != EnemyResponse.None ? r : Instinct(now, delay);
                }
                case PlayerMove.Basic:
                {
                    if (!inReach) return Reaction.Nothing;
                    // A duelist meets a basic with its guard up often, more so with Pericia (its own roll: goblins' draws stay as they were).
                    if (Spec.Duelist != null && Spec.CanBlock && Ready(EnemyResponse.Guard, now, false)
                        && rng.NextDouble() < Lerp(DuelTuning.GuardChanceMin, DuelTuning.GuardChanceMax))
                        return new Reaction(EnemyResponse.Guard, Habit.None, false, delay);
                    if (band >= PericiaBand.Instinctive && HabitOf() == Habit.BasicSpam)
                    {
                        var best = band >= PericiaBand.Veteran
                            ? (Spec.CanDodge ? EnemyResponse.Sidestep : Spec.CanBlock ? EnemyResponse.Guard : EnemyResponse.None)
                            : (Spec.CanBlock ? EnemyResponse.Guard : Spec.CanDodge ? EnemyResponse.StepBack : EnemyResponse.None);
                        var r = ReadAnswer(Habit.BasicSpam, best, now, band, delay);
                        if (r.Response != EnemyResponse.None) return r;
                    }
                    return Instinct(now, delay);
                }
                case PlayerMove.Dash:
                    // Waits for the step to end and strikes at the exit.
                    if (!inReach || band == PericiaBand.Brute || HabitOf() != Habit.DashSpam) return Reaction.Nothing;
                    return ReadAnswer(Habit.DashSpam, EnemyResponse.Strike, now, band, delay);
                case PlayerMove.Guard:
                    // Turtling: round to the flank; a Veteran breaks the guard.
                    if (!inReach || band == PericiaBand.Brute || HabitOf() != Habit.Turtle) return Reaction.Nothing;
                    return ReadAnswer(Habit.Turtle, band >= PericiaBand.Veteran ? EnemyResponse.Strike : Spec.CanDodge ? EnemyResponse.Sidestep : EnemyResponse.None, now, band, delay);
                case PlayerMove.Shot:
                    // Whoever can dodge (duelists, wolves, agile enemies) steps out of a shot's way, more often with Pericia.
                    if (Spec.CanDodge && Ready(EnemyResponse.Sidestep, now, false)
                        && rng.NextDouble() < Lerp(DuelTuning.DodgeShotChanceMin, DuelTuning.DodgeShotChanceMax))
                        return new Reaction(EnemyResponse.Sidestep, Habit.None, false, delay);
                    return Reaction.Nothing;
                default:
                    return Reaction.Nothing; // only remembered
            }
        }

        // A heavy seen coming (Instinctive and up): parry it by ParryChance if the body and band allow (Trained and up), else the
        // read picks the counter: a Veteran steps in to break the charge (only while charging), the rest get out of reach.
        Reaction HeavyAnswer(double now, PericiaBand band, bool charging, float delay)
        {
            if (Spec.CanParry && band >= PericiaBand.Trained && Ready(EnemyResponse.Parry, now, false) && rng.NextDouble() < EnemyPericia.ParryChance(Pericia))
                return new Reaction(EnemyResponse.Parry, Habit.Heavy, true, delay);
            var best = band >= PericiaBand.Veteran && charging ? EnemyResponse.Strike : Spec.CanDodge ? EnemyResponse.StepBack : EnemyResponse.None;
            return ReadAnswer(Habit.Heavy, best, now, band, delay, charging);
        }

        // With its read chance it picks the counter; otherwise a random answer among those it knows (never a parry).
        Reaction ReadAnswer(Habit habit, EnemyResponse best, double now, PericiaBand band, float delay, bool strikeAllowed = true)
        {
            if (rng.NextDouble() < EnemyPericia.ReadChance(Pericia))
                return best != EnemyResponse.None && Ready(best, now, true) ? new Reaction(best, habit, true, delay) : new Reaction(EnemyResponse.None, habit, true, delay);
            var known = new List<EnemyResponse>(4);
            if (Spec.CanBlock) known.Add(EnemyResponse.Guard);
            if (Spec.CanDodge) { known.Add(EnemyResponse.Sidestep); known.Add(EnemyResponse.StepBack); }
            if (band >= PericiaBand.Veteran && strikeAllowed) known.Add(EnemyResponse.Strike);
            if (known.Count == 0) return new Reaction(EnemyResponse.None, habit, false, delay);
            var pick = known[rng.Next(known.Count)];
            return new Reaction(Ready(pick, now, false) ? pick : EnemyResponse.None, habit, false, delay);
        }

        // Not a read: a sidestep or a raised guard against a blow at its face, on one roll as the arena always did.
        Reaction Instinct(double now, float delay)
        {
            double roll = rng.NextDouble();
            if (Spec.CanDodge && Ready(EnemyResponse.Sidestep, now, false) && roll < (Spec.Has(EnemyTrait.Agile) ? EnemyAiTuning.AgileDodgeChance : EnemyAiTuning.BaseDodgeChance))
                return new Reaction(EnemyResponse.Sidestep, Habit.None, false, delay);
            if (Spec.CanBlock && !Spec.IsBoss && Ready(EnemyResponse.Guard, now, false) && roll < EnemyAiTuning.BaseGuardChance)
                return new Reaction(EnemyResponse.Guard, Habit.None, false, delay);
            return Reaction.Nothing;
        }

        bool Ready(EnemyResponse r, double now, bool asCounter)
        {
            int i = (int)r;
            if (r is EnemyResponse.Sidestep or EnemyResponse.StepBack) // one dodge cooldown for both
                return now >= Math.Max(readyAt[(int)EnemyResponse.Sidestep], readyAt[(int)EnemyResponse.StepBack]) && (!asCounter || now >= counterReadyAt[i]);
            return now >= readyAt[i] && (!asCounter || now >= counterReadyAt[i]);
        }

        static double Cooldown(EnemyResponse r) => r switch
        {
            EnemyResponse.Parry => EnemyAiTuning.ParryCooldown,
            EnemyResponse.Guard => EnemyAiTuning.GuardCooldown,
            EnemyResponse.Sidestep or EnemyResponse.StepBack => EnemyAiTuning.DodgeCooldown,
            _ => 0,
        };

        // Called every frame with the distance to the player. True when it should start its shield charge now: it can charge, it is
        // free to (ready: not already attacking or reeling), the player has kept at range long enough and the charge is off cooldown.
        public bool WantsCharge(double now, float distance, bool ready)
        {
            if (!Spec.CanCharge) return false;
            if (distance < EnemyAiTuning.KitingRange) { farSince = double.NaN; return false; }
            if (double.IsNaN(farSince)) farSince = now;
            bool shooting = memory.Exists(m => (m.move == PlayerMove.Shot || m.move == PlayerMove.Dash) && m.at >= farSince);
            if (!ready || now < shieldChargeReadyAt || now - farSince < (shooting ? EnemyAiTuning.KitingSecondsShooting : EnemyAiTuning.KitingSeconds))
                return false;
            shieldChargeReadyAt = now + EnemyAiTuning.ChargeCooldown;
            farSince = double.NaN;
            LastRead = Habit.Kiting;
            LastCorrect = true;
            return true;
        }

        // Called every frame with its vigor: whether it may attack now, by its band (see EnemyAiTuning, "Vigor"). cheapest: what its
        // cheapest opener costs (EnemySpec.OpenerVigor). Each threshold has a way back higher up, so it does not flicker.
        // pressing: when true (e.g. buffed with Might), never enters Rest and leaves it at once, stopping only when current < cheapest.
        public VigorMood Pace(float current, float max, float cheapest, bool pressing = false)
        {
            float share = max > 0 ? current / max : 1;
            if (Band == PericiaBand.Brute)
            {
                if (current < cheapest) resting = true;
                else if (share >= EnemyAiTuning.BruteRecoverShare) resting = false;
                return Mood = resting ? VigorMood.Spent : VigorMood.Fight;
            }
            if (pressing)
            {
                resting = current < cheapest;
                return Mood = resting ? VigorMood.Rest : VigorMood.Fight;
            }
            bool veteran = Band >= PericiaBand.Veteran;
            if (share < (veteran ? EnemyAiTuning.VeteranRestFrom : EnemyAiTuning.TiredRestFrom)) resting = true;
            else if (share >= (veteran ? EnemyAiTuning.VeteranResumeAt : EnemyAiTuning.TiredResumeAt)) resting = false;
            return Mood = resting ? VigorMood.Rest : VigorMood.Fight;
        }

        // ---------- Duelists (DuelTuning) ----------

        double Lerp(double min, double max) => min + (max - min) * (Math.Max(1, Math.Min(100, Pericia)) - 1) / 99.0;

        // Which combo a duelist opens: a chain of basics, or now and then a heavy, always a heavy against a guard it has read.
        // count: how many leading combos to consider (negative = all).
        public int ChooseCombo(EnemyAttack[][] combos, int count = -1)
        {
            int n = count < 0 ? combos.Length : Math.Min(count, combos.Length);
            var heavy = new List<int>();
            var basic = new List<int>();
            for (int i = 0; i < n; i++) (combos[i][0].Heavy ? heavy : basic).Add(i);
            bool wantHeavy = heavy.Count > 0 && (basic.Count == 0 || HabitOf() == Habit.Turtle || rng.NextDouble() < DuelTuning.HeavyOpenerChance);
            var pool = wantHeavy ? heavy : basic;
            return pool.Count == 0 ? 0 : pool[rng.Next(pool.Count)];
        }

        double stepCheckAt = double.NegativeInfinity;

        // Called every frame while it closes in. gap: metres still short of its reach. Some way out of reach, now and then (more
        // with Pericia), it takes a quick step in; a Veteran or better steps in and around, to the side. canPay: it has the vigor.
        public Approach StepIn(double now, float gap, bool canPay)
        {
            if (!Spec.CanStepIn || !canPay || gap < DuelTuning.StepInMinGap || gap > DuelTuning.StepInMaxGap || now < stepCheckAt) return Approach.None;
            stepCheckAt = now + DuelTuning.StepInCheckSeconds;
            if (rng.NextDouble() >= Lerp(DuelTuning.StepInChanceMin, DuelTuning.StepInChanceMax)) return Approach.None;
            stepCheckAt = now + DuelTuning.StepInCooldown;
            return Band >= PericiaBand.Veteran && rng.NextDouble() < DuelTuning.StepAroundShare ? Approach.Around : Approach.In;
        }

        // ---------- Memory ----------

        void Remember(PlayerMove move, double now)
        {
            // A charge grows out of a basic's wind-up: the basic just seen was this charge.
            if (move == PlayerMove.ChargeStart && memory.Count > 0 && memory[memory.Count - 1].move == PlayerMove.Basic) memory.RemoveAt(memory.Count - 1);
            memory.Add((move, now));
            int keep = EnemyAiTuning.MemoryLengthByBand[(int)Band];
            memory.RemoveAll(m => now - m.at > EnemyAiTuning.MemoryWindowSeconds);
            if (memory.Count > keep) memory.RemoveRange(0, memory.Count - keep);
        }

        public Habit HabitOf() => HabitOf(memory);

        // A kind of move is a habit when it fills at least 60 % of the memory with at least 3 of them; 3 basics in a row always are.
        public static Habit HabitOf(IReadOnlyList<(PlayerMove move, double at)> recent)
        {
            int n = recent.Count;
            if (n >= EnemyAiTuning.HabitMinCount)
            {
                bool basics = true;
                for (int i = n - EnemyAiTuning.HabitMinCount; i < n; i++) basics &= recent[i].move == PlayerMove.Basic;
                if (basics) return Habit.BasicSpam;
            }
            var counts = new int[6];
            foreach (var (move, _) in recent) counts[(int)Kind(move)]++;
            for (int h = 1; h <= 4; h++)
                if (counts[h] >= EnemyAiTuning.HabitMinCount && counts[h] >= EnemyAiTuning.HabitShare * n) return (Habit)h;
            return Habit.None;
        }

        static Habit Kind(PlayerMove m) => m switch
        {
            PlayerMove.Basic => Habit.BasicSpam,
            PlayerMove.ChargeStart or PlayerMove.Heavy or PlayerMove.HeavyMissed or PlayerMove.Feint => Habit.Heavy,
            PlayerMove.Dash => Habit.DashSpam,
            PlayerMove.Guard => Habit.Turtle,
            _ => Habit.None,
        };
    }
}

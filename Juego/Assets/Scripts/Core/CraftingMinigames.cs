using System;

namespace AdventurersGuild.Core
{
    public enum HitGrade { Miss, Good, Great, Perfect }
    public enum CraftQuality { Standard, Refined, Masterwork }

    public interface ICraftingMinigame
    {
        MainJob Job { get; }
        bool Completed { get; }
        float NormalizedScore { get; } // 0..1
        CraftQuality Quality { get; }
        HitGrade LastGrade { get; }    // of the last strike, stir, pour or rune
        int Marks { get; }             // how many of those so far: the screen answers each
        void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX);
    }

    public static class MinigameQualityRules
    {
        // How far the hand has come, 0 at level 1 and 1 at level 100, faster at first: the margins open from Novice to Master.
        public static float Mastery(int level) =>
            (float)Math.Sqrt((Math.Clamp(level, 1, ShowcaseTuning.MaxMainJobLevel) - 1) / (float)(ShowcaseTuning.MaxMainJobLevel - 1));
        public static float Margin(int level, float novice, float master) => novice + (master - novice) * Mastery(level);

        public static CraftQuality FromScore(float score01) =>
            score01 >= 0.82f ? CraftQuality.Masterwork
            : score01 >= 0.55f ? CraftQuality.Refined
            : CraftQuality.Standard;

        public static float StatMultiplier(CraftQuality q) => q switch
        {
            CraftQuality.Masterwork => 1.12f,
            CraftQuality.Refined => 1.05f,
            _ => 1.0f,
        };

        public static int BlacksmithStrikesFor(Rarity r) => r switch
        {
            Rarity.Common => 7,
            Rarity.Uncommon => 9,
            Rarity.Rare => 11,
            _ => 14, // Epic & Legendary
        };
    }

    // 1) Blacksmith: Shrinking reaction rings synced to hammer strikes (Gold=Perfect, Blue=Great, Green=Good, else Miss).
    public sealed class BlacksmithRingSession : ICraftingMinigame
    {
        public MainJob Job => MainJob.Blacksmith;
        public int TotalStrikes { get; }
        public int CurrentStrike { get; private set; }
        public int TotalPoints { get; private set; }
        public int PerfectStreak { get; private set; }
        public HitGrade LastGrade { get; private set; }
        public int Marks => CurrentStrike;
        public bool Completed => CurrentStrike >= TotalStrikes;
        public float NormalizedScore => TotalStrikes <= 0 ? 0f : Math.Clamp(TotalPoints / (float)(TotalStrikes * 100), 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        public const float TargetRadius = 0.34f;
        public float ApproachRadius { get; private set; } = 1.0f;
        public float PerfectBand { get; }
        public float GreatBand { get; }
        public float GoodBand { get; }
        public float ShrinkSpeed { get; }
        public const float SpeedSpread = 0.22f; // each ring closes up to this much faster or slower: no blind rhythm
        readonly Random rng;
        float pace = 1f;

        public BlacksmithRingSession(Rarity rarity, int blacksmithLevel, bool royalForge = false, int seed = 0)
        {
            rng = new Random(seed ^ 0x51AB);
            TotalStrikes = MinigameQualityRules.BlacksmithStrikesFor(rarity);
            float forgeMult = royalForge ? 1.15f : 1.0f;
            PerfectBand = MinigameQualityRules.Margin(blacksmithLevel, 0.025f, 0.075f) * forgeMult;
            GreatBand = MinigameQualityRules.Margin(blacksmithLevel, 0.060f, 0.145f) * forgeMult;
            GoodBand = MinigameQualityRules.Margin(blacksmithLevel, 0.110f, 0.250f) * forgeMult;
            ShrinkSpeed = 0.72f + (int)rarity * 0.08f;
        }

        public HitGrade EvaluateRadius(float r)
        {
            float d = Math.Abs(r - TargetRadius);
            if (d <= PerfectBand) return HitGrade.Perfect;
            if (d <= GreatBand) return HitGrade.Great;
            if (d <= GoodBand) return HitGrade.Good;
            return HitGrade.Miss;
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed) return;
            if (primaryPressed)
            {
                CommitStrike(EvaluateRadius(ApproachRadius));
                return;
            }
            ApproachRadius -= ShrinkSpeed * pace * Math.Max(0f, dt);
            if (ApproachRadius <= 0.04f)
                CommitStrike(HitGrade.Miss);
        }

        void CommitStrike(HitGrade g)
        {
            LastGrade = g;
            TotalPoints += g switch
            {
                HitGrade.Perfect => 100,
                HitGrade.Great => 70,
                HitGrade.Good => 40,
                _ => 0,
            };
            PerfectStreak = g == HitGrade.Perfect ? PerfectStreak + 1 : 0;
            CurrentStrike++;
            ApproachRadius = 1.0f;
            pace = 1f + SpeedSpread * (2f * (float)rng.NextDouble() - 1f);
        }
    }

    // 2) Cook: hold to raise the flame and keep it in the zone; when the pot asks for it, stir to the side it says.
    public sealed class CookFlameSession : ICraftingMinigame
    {
        public const float StirSeconds = 1.1f, StirShare = 0.3f; // time to answer a stir; what the stirs weigh in the score
        public MainJob Job => MainJob.Cook;
        public float Heat { get; private set; } = 0.5f;
        public float TargetCenter { get; private set; } = 0.52f;
        public float TargetHalfWidth { get; }
        public float Elapsed { get; private set; }
        public float Duration { get; }
        public float TimeInZone { get; private set; }
        public int Stirs { get; }                       // in the whole dish
        public int GoodStirs { get; private set; }
        public int StirSide { get; private set; }       // -1 or 1 while one is asked for, else 0
        public float StirLeft { get; private set; }     // seconds to answer
        public HitGrade LastGrade { get; private set; }
        public int Marks { get; private set; }
        public bool InZone => Math.Abs(Heat - TargetCenter) <= TargetHalfWidth;
        public bool Completed => Elapsed >= Duration;
        public float NormalizedScore => Duration <= 0f ? 0f : Math.Clamp(TimeInZone / Duration * (1f - StirShare) + GoodStirs / (float)Stirs * StirShare, 0f, 1f);
        // What it would get if the rest went as well as this far; the stars on screen while it is being made.
        public float ScoreSoFar
        {
            get
            {
                if (Elapsed <= 0f) return 0f;
                float fire = TimeInZone / Elapsed;
                return Math.Clamp(Marks == 0 ? fire : fire * (1f - StirShare) + GoodStirs / (float)Marks * StirShare, 0f, 1f);
            }
        }
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        readonly Random rng;
        int asked;
        bool sideHeld;
        readonly float turn;

        public CookFlameSession(int cookLevel, bool elaboratedDish, int seed = 0)
        {
            rng = new Random(seed ^ 0x2C11);
            turn = (float)rng.NextDouble() * 6.28f;
            Duration = elaboratedDish ? 14.0f : 10.0f;
            Stirs = elaboratedDish ? 4 : 3;
            TargetHalfWidth = MinigameQualityRules.Margin(cookLevel, elaboratedDish ? 0.060f : 0.075f, elaboratedDish ? 0.150f : 0.180f);
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Elapsed = Math.Min(Duration, Elapsed + dt);
            Heat = Math.Clamp(Heat + (primaryHeld ? 0.65f : -0.45f) * dt, 0f, 1f);
            // The band wanders without a rhythm to learn, never faster than the fire can follow.
            TargetCenter = 0.52f + Math.Min(1f, Elapsed) * (0.20f * (float)Math.Sin(Elapsed * 1.2f + turn) + 0.07f * (float)Math.Sin(Elapsed * 2.3f + turn * 2f));
            if (InZone) TimeInZone = Math.Min(Duration, TimeInZone + dt);

            int side = axisX > 0.3f ? 1 : axisX < -0.3f ? -1 : 0;
            if (StirSide != 0)
            {
                StirLeft -= dt;
                if (side != 0 && !sideHeld) Answer(side == StirSide);
                else if (StirLeft <= 0f) Answer(false);
            }
            else if (asked < Stirs && Elapsed >= Duration * (asked + 0.6f) / (Stirs + 0.6f))
            {
                asked++;
                StirSide = rng.Next(2) == 0 ? -1 : 1;
                StirLeft = StirSeconds;
            }
            sideHeld = side != 0;
        }

        void Answer(bool good)
        {
            if (good) GoodStirs++;
            LastGrade = good ? HitGrade.Perfect : HitGrade.Miss;
            Marks++;
            StirSide = 0;
        }
    }

    // 3) Alchemist: hold to heat the cauldron and let go at the mark of each reagent; at the brim it boils over.
    public sealed class AlchemistCauldronSession : ICraftingMinigame
    {
        public const float LeastHeat = 0.30f, OverboilPenalty = 0.15f; // colder than that nothing is poured
        public MainJob Job => MainJob.Alchemist;
        public int RequiredReagents { get; }
        public int AddedReagents { get; private set; }
        public float Heat { get; private set; } = 0.25f;
        public float Target { get; private set; }
        public float PerfectBand { get; }
        public float GreatBand => PerfectBand * 2.2f;
        public float GoodBand => PerfectBand * 3.8f;
        public int Overboils { get; private set; }
        public HitGrade LastGrade { get; private set; }
        public int Marks { get; private set; }
        public bool Completed => AddedReagents >= RequiredReagents;
        public float NormalizedScore => Math.Clamp(points / (100f * RequiredReagents) - Overboils * OverboilPenalty, 0f, 1f);
        public float ScoreSoFar => Math.Clamp((AddedReagents == 0 ? 1f : points / (100f * AddedReagents)) - Overboils * OverboilPenalty, 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);
        public int BonusUnits => NormalizedScore >= 0.85f ? 1 : 0;

        readonly Random rng;
        int points;
        bool heating, spilled;

        public AlchemistCauldronSession(int alchemistLevel, int tier = 1, int seed = 0)
        {
            rng = new Random(seed ^ 0x7A3D);
            RequiredReagents = 4 + Math.Clamp(tier, 0, 2);
            PerfectBand = MinigameQualityRules.Margin(alchemistLevel, 0.020f, 0.055f);
            NextTarget();
        }

        void NextTarget() => Target = 0.48f + 0.40f * (float)rng.NextDouble();

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            if (!primaryHeld)
            {
                if (heating && !spilled && Heat >= LeastHeat) Pour();
                heating = spilled = false;
                Heat = Math.Max(0.05f, Heat - 0.30f * dt);
                return;
            }
            heating = true;
            if (spilled) return; // it boiled over: let go first
            Heat += (0.34f + 0.55f * Heat) * dt; // the hotter, the faster
            if (Heat < 1f) return;
            Overboils++;
            Marks++;
            LastGrade = HitGrade.Miss;
            Heat = 0.25f;
            spilled = true;
        }

        void Pour()
        {
            float d = Math.Abs(Heat - Target);
            LastGrade = d <= PerfectBand ? HitGrade.Perfect : d <= GreatBand ? HitGrade.Great : d <= GoodBand ? HitGrade.Good : HitGrade.Miss;
            points += LastGrade switch { HitGrade.Perfect => 100, HitGrade.Great => 70, HitGrade.Good => 40, _ => 0 };
            AddedReagents++;
            Marks++;
            Heat = 0.15f;
            NextTarget();
        }
    }

    // 4) Tailor: the cloth runs under the needle; follow the chalk line, seen ahead.
    public sealed class TailorSeamSession : ICraftingMinigame
    {
        public MainJob Job => MainJob.Tailor;
        public float NeedleX { get; private set; } = 0.5f;
        public float SeamX => SeamAt(Elapsed);
        public float Tolerance { get; }
        public float Elapsed { get; private set; }
        public float Duration { get; }
        public float AlignedTime { get; private set; }
        public bool Aligned => Math.Abs(NeedleX - SeamX) <= Tolerance;
        public HitGrade LastGrade => HitGrade.Miss;
        public int Marks => 0;
        public bool Completed => Elapsed >= Duration;
        public float NormalizedScore => Duration <= 0f ? 0f : Math.Clamp(AlignedTime / Duration, 0f, 1f);
        public float ScoreSoFar => Elapsed <= 0f ? 0f : Math.Clamp(AlignedTime / Elapsed, 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        readonly float turn;

        public TailorSeamSession(int tailorLevel, Rarity rarity, int seed = 0)
        {
            Duration = 10f + (int)rarity * 1.0f;
            Tolerance = MinigameQualityRules.Margin(tailorLevel, 0.035f, 0.100f);
            turn = (float)new Random(seed ^ 0x3F09).NextDouble() * 6.28f;
        }

        // Where the chalk line crosses at a second of the work; it starts under the needle.
        public float SeamAt(float t)
        {
            float wave = 0.21f * (float)Math.Sin(t * 1.5f + turn) + 0.10f * (float)Math.Sin(t * 2.9f + turn * 2f);
            float start = Math.Clamp(t, 0f, 1f);
            return 0.5f + wave * start * start * (3f - 2f * start);
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Elapsed = Math.Min(Duration, Elapsed + dt);
            NeedleX = Math.Clamp(NeedleX + axisX * 0.85f * dt, 0f, 1f);
            if (Aligned) AlignedTime = Math.Min(Duration, AlignedTime + dt);
        }
    }

    // 5) Tanner: hold to push the knife down the hide and steer it along the grain; ease off in the bends, but the hide dries.
    public sealed class TannerCutSession : ICraftingMinigame
    {
        public const float MaxSeconds = 14f, CutPerSecond = 0.14f;
        public MainJob Job => MainJob.Tanner;
        public float BladeX { get; private set; } = 0.5f;
        public float GrainX => GrainAt(Progress);
        public float Tolerance { get; }
        public float Progress { get; private set; }
        public float CleanProgress { get; private set; }
        public float Elapsed { get; private set; }
        public bool Aligned => Math.Abs(BladeX - GrainX) <= Tolerance;
        public HitGrade LastGrade => HitGrade.Miss;
        public int Marks => 0;
        public bool Completed => Progress >= 1f || Elapsed >= MaxSeconds;
        public float NormalizedScore => Math.Clamp(CleanProgress, 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        readonly float turn;

        public TannerCutSession(int tannerLevel, Rarity rarity, int seed = 0)
        {
            Tolerance = MinigameQualityRules.Margin(tannerLevel, 0.035f, 0.100f);
            turn = (float)new Random(seed ^ 0x1D27).NextDouble() * 6.28f;
        }

        // The grain's place at a share of the way down the hide; it starts under the knife.
        public float GrainAt(float p)
        {
            float wave = 0.20f * (float)Math.Sin(p * 7f + turn) + 0.11f * (float)Math.Sin(p * 17f + turn);
            float start = Math.Clamp(p * 6f, 0f, 1f);
            return 0.5f + wave * start * start * (3f - 2f * start);
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Elapsed += dt;
            BladeX = Math.Clamp(BladeX + axisX * 0.80f * dt, 0f, 1f);
            if (!primaryHeld) return;
            float step = Math.Min(dt * CutPerSecond, 1f - Progress);
            Progress = Progress + step >= 0.9999f ? 1f : Progress + step;
            if (Aligned) CleanProgress = Math.Min(1f, CleanProgress + step);
        }
    }

    // 6) Appraiser: hidden runes that sway a little; the lens glows the nearer it is to one, and following it there reads it.
    public sealed class AppraiserLensSession : ICraftingMinigame
    {
        public const int Runes = 4;
        public const float MaxSeconds = 15f, FreeSeconds = 8f, SlowPenalty = 0.25f, Sway = 0.04f; // later than FreeSeconds the reading loses worth
        public MainJob Job => MainJob.Appraiser;
        public float LensPos { get; private set; } = 0.5f;
        public float FocusPoint => SpotOf(Math.Min(Found, Runes - 1));
        public float FocusBand { get; }
        public int Found { get; private set; }
        public float Clarity { get; private set; }      // of the rune being read
        public float Elapsed { get; private set; }
        public float Warmth => Math.Clamp(1f - Math.Abs(LensPos - FocusPoint) / 0.45f, 0f, 1f);
        public HitGrade LastGrade => HitGrade.Perfect;
        public int Marks => Found;
        public bool Completed => Found >= Runes || Elapsed >= MaxSeconds;
        public float NormalizedScore
        {
            get
            {
                float late = Math.Clamp((Elapsed - FreeSeconds) / (MaxSeconds - FreeSeconds), 0f, 1f);
                return Math.Clamp((Found + (Found < Runes ? Clarity : 0f)) / Runes * (1f - SlowPenalty * late), 0f, 1f);
            }
        }
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        readonly float[] spots = new float[Runes];
        public float SpotOf(int rune) => rune < Found ? spots[rune] : spots[rune] + Sway * (float)Math.Sin(Elapsed * 2.2f); // one already read keeps still

        public AppraiserLensSession(int appraiserLevel, int seed)
        {
            var r = new Random(seed ^ 0x4A77);
            float last = LensPos;
            for (int i = 0; i < Runes; i++)
            {
                do spots[i] = 0.08f + (float)r.NextDouble() * 0.84f;
                while (Math.Abs(spots[i] - last) < 0.2f); // never under the lens already
                last = spots[i];
            }
            FocusBand = MinigameQualityRules.Margin(appraiserLevel, 0.028f, 0.090f);
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Elapsed += dt;
            LensPos = Math.Clamp(LensPos + axisX * 0.75f * dt, 0f, 1f);
            if (Math.Abs(LensPos - FocusPoint) > FocusBand) { Clarity = Math.Max(0f, Clarity - dt * 0.4f); return; }
            Clarity += dt * 1.1f;
            if (Clarity < 1f) return;
            Found++;
            Clarity = 0f;
        }
    }
}

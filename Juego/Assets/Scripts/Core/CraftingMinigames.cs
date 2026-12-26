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
        void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX);
    }

    public static class MinigameQualityRules
    {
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
            Rarity.Common => 5,
            Rarity.Uncommon => 7,
            Rarity.Rare => 9,
            _ => 12, // Epic & Legendary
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
        public bool Completed => CurrentStrike >= TotalStrikes;
        public float NormalizedScore => TotalStrikes <= 0 ? 0f : Math.Clamp(TotalPoints / (float)(TotalStrikes * 100), 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        public const float TargetRadius = 0.34f;
        public float ApproachRadius { get; private set; } = 1.0f;
        public float PerfectBand { get; }
        public float GreatBand { get; }
        public float GoodBand { get; }
        public float ShrinkSpeed { get; }

        public BlacksmithRingSession(Rarity rarity, int blacksmithLevel, bool royalForge = false)
        {
            TotalStrikes = MinigameQualityRules.BlacksmithStrikesFor(rarity);
            float lvBonus = Math.Clamp(blacksmithLevel, 0, 10) * 0.004f;
            float forgeMult = royalForge ? 1.15f : 1.0f;
            PerfectBand = (0.045f + lvBonus) * forgeMult;
            GreatBand = (0.105f + lvBonus * 1.4f) * forgeMult;
            GoodBand = (0.185f + lvBonus * 1.8f) * forgeMult;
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
            ApproachRadius -= ShrinkSpeed * Math.Max(0f, dt);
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
        }
    }

    // 2) Cook: Keep the flame heat indicator inside a drifting target zone.
    public sealed class CookFlameSession : ICraftingMinigame
    {
        public MainJob Job => MainJob.Cook;
        public float Heat { get; private set; } = 0.5f;
        public float TargetCenter { get; private set; } = 0.55f;
        public float TargetHalfWidth { get; }
        public float Elapsed { get; private set; }
        public float Duration { get; }
        public float TimeInZone { get; private set; }
        public bool Completed => Elapsed >= Duration;
        public float NormalizedScore => Duration <= 0f ? 0f : Math.Clamp(TimeInZone / Duration, 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);
        public float BuffDurationMultiplier => 1f + NormalizedScore * 0.50f;

        public CookFlameSession(int cookLevel, bool elaboratedDish)
        {
            Duration = elaboratedDish ? 8.0f : 5.5f;
            TargetHalfWidth = (elaboratedDish ? 0.13f : 0.17f) + Math.Clamp(cookLevel, 0, 10) * 0.006f;
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Elapsed = Math.Min(Duration, Elapsed + dt);
            Heat = Math.Clamp(Heat + (primaryHeld ? 0.65f : -0.45f) * dt, 0f, 1f);
            TargetCenter = 0.50f + 0.26f * (float)Math.Sin(Elapsed * 1.15f);
            if (Math.Abs(Heat - TargetCenter) <= TargetHalfWidth)
                TimeInZone = Math.Min(Duration, TimeInZone + dt);
        }
    }

    // 3) Alchemist: Dose reagents while venting cauldron pressure before it boils over.
    public sealed class AlchemistCauldronSession : ICraftingMinigame
    {
        public MainJob Job => MainJob.Alchemist;
        public int RequiredReagents { get; }
        public int AddedReagents { get; private set; }
        public float Pressure { get; private set; } = 0.25f;
        public int Overboils { get; private set; }
        public bool Completed => AddedReagents >= RequiredReagents;
        public float NormalizedScore => Math.Clamp(1f - Overboils * 0.30f - Math.Max(0f, Pressure - 0.85f), 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);
        public int BonusUnits => NormalizedScore >= 0.85f ? 1 : 0;

        public AlchemistCauldronSession(int alchemistLevel, int tier = 1)
        {
            RequiredReagents = 3 + Math.Clamp(tier, 0, 2);
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Pressure += (primaryHeld ? -0.55f : 0.28f) * dt;
            if (Pressure >= 1.0f) { Overboils++; Pressure = 0.60f; }
            Pressure = Math.Clamp(Pressure, 0f, 1f);
            if (primaryPressed && Pressure <= 0.78f)
            {
                AddedReagents++;
                Pressure = Math.Min(1f, Pressure + 0.16f);
            }
        }
    }

    // 4) Tailor: Follow a moving sinusoidal seam target with cursor/A-D.
    public sealed class TailorSeamSession : ICraftingMinigame
    {
        public MainJob Job => MainJob.Tailor;
        public float NeedleX { get; private set; } = 0.5f;
        public float SeamX { get; private set; } = 0.5f;
        public float Tolerance { get; }
        public float Elapsed { get; private set; }
        public float Duration { get; }
        public float AlignedTime { get; private set; }
        public bool Completed => Elapsed >= Duration;
        public float NormalizedScore => Duration <= 0f ? 0f : Math.Clamp(AlignedTime / Duration, 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        public TailorSeamSession(int tailorLevel, Rarity rarity)
        {
            Duration = 5.5f + (int)rarity * 1.0f;
            Tolerance = 0.14f + Math.Clamp(tailorLevel, 0, 10) * 0.006f;
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Elapsed = Math.Min(Duration, Elapsed + dt);
            NeedleX = Math.Clamp(NeedleX + axisX * 0.85f * dt, 0f, 1f);
            SeamX = 0.50f + 0.32f * (float)Math.Sin(Elapsed * 1.7f);
            if (Math.Abs(NeedleX - SeamX) <= Tolerance)
                AlignedTime = Math.Min(Duration, AlignedTime + dt);
        }
    }

    // 5) Tanner: Guide a blade cleanly along a leather hide grain band.
    public sealed class TannerCutSession : ICraftingMinigame
    {
        public MainJob Job => MainJob.Tanner;
        public float BladeX { get; private set; } = 0.5f;
        public float GrainX { get; private set; } = 0.5f;
        public float Tolerance { get; }
        public float Progress { get; private set; }
        public float CleanProgress { get; private set; }
        public bool Completed => Progress >= 1f;
        public float NormalizedScore => Math.Clamp(CleanProgress, 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        public TannerCutSession(int tannerLevel, Rarity rarity)
        {
            Tolerance = 0.15f + Math.Clamp(tannerLevel, 0, 10) * 0.006f;
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            BladeX = Math.Clamp(BladeX + axisX * 0.80f * dt, 0f, 1f);
            if (primaryHeld)
            {
                float step = dt * 0.22f;
                Progress = Math.Min(1f, Progress + step);
                GrainX = 0.50f + 0.28f * (float)Math.Cos(Progress * 6.0f);
                if (Math.Abs(BladeX - GrainX) <= Tolerance)
                    CleanProgress = Math.Min(1f, CleanProgress + step);
            }
        }
    }

    // 6) Appraiser: Focus the rune magnifying lens onto the hidden focal point until clarity hits 100%.
    public sealed class AppraiserLensSession : ICraftingMinigame
    {
        public MainJob Job => MainJob.Appraiser;
        public float LensPos { get; private set; } = 0.15f;
        public float FocusPoint { get; }
        public float FocusBand { get; }
        public float Clarity { get; private set; }
        public float Elapsed { get; private set; }
        public const float MaxSeconds = 10f;
        public bool Completed => Clarity >= 1f || Elapsed >= MaxSeconds;
        public float NormalizedScore => Math.Clamp(Clarity, 0f, 1f);
        public CraftQuality Quality => MinigameQualityRules.FromScore(NormalizedScore);

        public AppraiserLensSession(int appraiserLevel, int seed)
        {
            var r = new Random(seed ^ 0x4A77);
            FocusPoint = 0.25f + (float)r.NextDouble() * 0.55f;
            FocusBand = 0.09f + Math.Clamp(appraiserLevel, 0, 10) * 0.008f;
        }

        public void Tick(float dt, bool primaryHeld, bool primaryPressed, float axisX)
        {
            if (Completed || dt <= 0f) return;
            Elapsed += dt;
            LensPos = Math.Clamp(LensPos + axisX * 0.75f * dt, 0f, 1f);
            float dist = Math.Abs(LensPos - FocusPoint);
            if (dist <= FocusBand)
                Clarity = Math.Min(1f, Clarity + dt * 0.55f);
            else
                Clarity = Math.Max(0f, Clarity - dt * 0.10f);
        }
    }
}

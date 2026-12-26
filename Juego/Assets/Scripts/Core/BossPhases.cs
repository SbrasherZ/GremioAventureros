namespace AdventurersGuild.Core
{
    public enum BossPhase { Phase1, Phase2Enraged, Phase3Desperation }

    public static class BossPhaseTuning
    {
        public const float Phase2HealthShare = 0.65f;
        public const float Phase3HealthShare = 0.30f;

        public const float Phase1DamageFactor = 1.00f;
        public const float Phase2DamageFactor = 1.18f;
        public const float Phase3DamageFactor = 1.35f;

        public const float Phase1SpeedFactor = 1.00f;
        public const float Phase2SpeedFactor = 1.12f;
        public const float Phase3SpeedFactor = 1.25f;

        public const float TransitionRoarRadius = 6.0f;
        public const float TransitionRoarPoise = 30f;
    }

    public sealed class BossPhaseState
    {
        public BossPhase Current { get; private set; } = BossPhase.Phase1;
        public Element Phase3Infusion { get; private set; } = Element.None;

        public float DamageFactor => Current switch
        {
            BossPhase.Phase2Enraged => BossPhaseTuning.Phase2DamageFactor,
            BossPhase.Phase3Desperation => BossPhaseTuning.Phase3DamageFactor,
            _ => BossPhaseTuning.Phase1DamageFactor,
        };

        public float SpeedFactor => Current switch
        {
            BossPhase.Phase2Enraged => BossPhaseTuning.Phase2SpeedFactor,
            BossPhase.Phase3Desperation => BossPhaseTuning.Phase3SpeedFactor,
            _ => BossPhaseTuning.Phase1SpeedFactor,
        };

        // Evaluates current HP share (0..1). Returns the newly entered phase when crossing a threshold, else null.
        public BossPhase? Update(float healthShare, Element bossElement)
        {
            BossPhase target = healthShare <= BossPhaseTuning.Phase3HealthShare ? BossPhase.Phase3Desperation
                : healthShare <= BossPhaseTuning.Phase2HealthShare ? BossPhase.Phase2Enraged
                : BossPhase.Phase1;

            if (target <= Current) return null;
            Current = target;
            if (Current == BossPhase.Phase3Desperation)
                Phase3Infusion = bossElement != Element.None ? bossElement : Element.Dark;
            return Current;
        }

        public static string Subtitle(BossPhase phase, bool english = false) => phase switch
        {
            BossPhase.Phase2Enraged => english ? "PHASE II: FURY" : "FASE II: FURIA",
            BossPhase.Phase3Desperation => english ? "PHASE III: DESPERATION" : "FASE III: DESESPERACIÓN",
            _ => "",
        };

        public void Reset()
        {
            Current = BossPhase.Phase1;
            Phase3Infusion = Element.None;
        }
    }
}

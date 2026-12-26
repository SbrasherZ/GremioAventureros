using System;

namespace AdventurersGuild.Core
{
    public enum StyleRank { None, D, C, B, A, S, SS, SSS }

    public enum StyleEvent
    {
        LightHit,
        HeavyHit,
        SkillHit,
        Parry,
        GuardBreak,
        Backstab,
        Reaction,
        Kill,
    }

    public static class CombatComboTuning
    {
        public const float DecaySeconds = 4.5f;
        public const float DecayScorePerSecond = 20f;
        public const float MaxScore = 500f;
        public const float HeavyHitPenaltyShare = 0.50f;

        // Score thresholds for StyleRank D..SSS.
        public static readonly float[] RankThresholds = { 0f, 15f, 35f, 65f, 110f, 175f, 260f, 380f };

        // Crit bonus (additive share) per StyleRank None..SSS.
        public static readonly float[] CritBonusByRank = { 0f, 0.01f, 0.02f, 0.04f, 0.06f, 0.08f, 0.10f, 0.12f };

        // XP bonus multiplier per StyleRank None..SSS.
        public static readonly float[] XpMultByRank = { 1.00f, 1.01f, 1.03f, 1.05f, 1.07f, 1.10f, 1.12f, 1.15f };

        public static float PointsFor(StyleEvent ev) => ev switch
        {
            StyleEvent.LightHit => 6f,
            StyleEvent.HeavyHit => 14f,
            StyleEvent.SkillHit => 16f,
            StyleEvent.Parry => 28f,
            StyleEvent.GuardBreak => 24f,
            StyleEvent.Backstab => 22f,
            StyleEvent.Reaction => 30f,
            StyleEvent.Kill => 35f,
            _ => 0f,
        };
    }

    public sealed class CombatComboState
    {
        public int Count { get; private set; }
        public float Score { get; private set; }
        public float TimeLeft { get; private set; }
        public int BestCombo { get; private set; }
        public StyleRank BestRank { get; private set; }
        public int ReactionsTriggered { get; private set; }
        public int ParriesLanded { get; private set; }

        public StyleRank Rank => RankForScore(Score);
        public float DecayShare => CombatComboTuning.DecaySeconds > 0f
            ? Math.Clamp(TimeLeft / CombatComboTuning.DecaySeconds, 0f, 1f)
            : 0f;
        public float CritBonus => CombatComboTuning.CritBonusByRank[(int)Rank];
        public float XpMultiplier => CombatComboTuning.XpMultByRank[(int)Rank];

        public static StyleRank RankForScore(float score)
        {
            for (int i = CombatComboTuning.RankThresholds.Length - 1; i >= 1; i--)
                if (score >= CombatComboTuning.RankThresholds[i]) return (StyleRank)i;
            return StyleRank.None;
        }

        public static string RankLabel(StyleRank rank) => rank switch
        {
            StyleRank.D => "D",
            StyleRank.C => "C",
            StyleRank.B => "B",
            StyleRank.A => "A",
            StyleRank.S => "S",
            StyleRank.SS => "SS",
            StyleRank.SSS => "SSS",
            _ => "",
        };

        public static string RankTitle(StyleRank rank, bool english = false) => rank switch
        {
            StyleRank.D => english ? "Decent" : "Decente",
            StyleRank.C => english ? "Cruel" : "Cruel",
            StyleRank.B => english ? "Brutal" : "Brutal",
            StyleRank.A => english ? "Anarchic" : "Asombroso",
            StyleRank.S => english ? "Stylish!" : "¡Supremo!",
            StyleRank.SS => english ? "Sensational!" : "¡Sensacional!",
            StyleRank.SSS => english ? "LEGENDARY!" : "¡LEGENDARIO!",
            _ => "",
        };

        public void Register(StyleEvent ev, float multiplier = 1f)
        {
            Count++;
            if (Count > BestCombo) BestCombo = Count;
            if (ev == StyleEvent.Reaction) ReactionsTriggered++;
            if (ev == StyleEvent.Parry) ParriesLanded++;
            float gain = CombatComboTuning.PointsFor(ev) * Math.Max(0.25f, multiplier);
            Score = Math.Min(CombatComboTuning.MaxScore, Score + gain);
            TimeLeft = CombatComboTuning.DecaySeconds;
            if (Rank > BestRank) BestRank = Rank;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || Score <= 0f && Count <= 0) return;
            TimeLeft -= dt;
            if (TimeLeft > 0f) return;
            Score = Math.Max(0f, Score - CombatComboTuning.DecayScorePerSecond * Math.Abs(dt));
            if (Score <= 0f)
            {
                Score = 0f;
                Count = 0;
                TimeLeft = 0f;
            }
        }

        // An unblocked heavy hit breaks the player's momentum.
        public void ResetOnHeavyHit()
        {
            Count = 0;
            Score = Math.Max(0f, Score * (1f - CombatComboTuning.HeavyHitPenaltyShare));
            TimeLeft = Score > 0f ? CombatComboTuning.DecaySeconds * 0.5f : 0f;
        }

        public void Clear()
        {
            Count = 0;
            Score = 0f;
            TimeLeft = 0f;
        }

        public void ClearSession()
        {
            Clear();
            BestCombo = 0;
            BestRank = StyleRank.None;
            ReactionsTriggered = 0;
            ParriesLanded = 0;
        }
    }
}

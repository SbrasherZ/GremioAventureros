using System;

namespace AdventurersGuild.Core
{
    // Combat alert, passive health regeneration and resting (author decision 2026-11-24).
    public static class RestTuning
    {
        public const float AlertDuration = 5f;        // seconds since the last combat action while the character stays in Alert
        public const float HealthRegenIdle = 0.005f;  // share of max health regenerated per second out of Alert (0.5 %/s)
        public const float HealthRegenAlert = 0.0015f;// share of max health regenerated per second in Alert (0.15 %/s)
        public const float RestFactor = 2f;           // multiplier on health, vigor and mana regeneration while resting
        public const float RestKiPerSecond = 3f;      // Ki gained per second of meditation while resting
        public const float RestKiCap = 30f;           // Ki ceiling reached through meditation while resting
    }

    // Tracks the time of the character's last combat action (attack, hit dealt, hit taken or block).
    public sealed class CombatAlert
    {
        double lastCombat = double.NegativeInfinity;

        public void RecordCombat(double now) => lastCombat = Math.Max(lastCombat, now);

        public bool IsAlert(double now) => now - lastCombat < RestTuning.AlertDuration;

        public void Reset() => lastCombat = double.NegativeInfinity;
    }

    public static class RestRules
    {
        // Health points regenerated per second before healing-cut statuses (callers skip regeneration when dead / at 0 health).
        public static float HealthRegenPerSecond(float maxHealth, bool alert, bool resting)
        {
            if (maxHealth <= 0f) return 0f;
            float rate = alert ? RestTuning.HealthRegenAlert : RestTuning.HealthRegenIdle;
            if (resting) rate *= RestTuning.RestFactor;
            return maxHealth * rate;
        }

        public static bool CanRest(bool alert) => !alert;

        public static bool CanCraftOrGather(bool alert) => !alert;

        public static float PoolFactor(bool resting) => resting ? RestTuning.RestFactor : 1f;
    }

    // Instant resource recovery potions (docs/borradores/estadisticas_y_danio.md section 5).
    public static class PotionRules
    {
        public const float ManaShare = 0.4f;  // share of max mana restored immediately
        public const float VigorAmount = 50f; // flat SkillVigor points restored immediately

        public static float ApplyMana(Vigor mana)
        {
            if (mana == null || mana.Max <= 0f) return 0f;
            float before = mana.Current;
            mana.Gain(mana.Max * ManaShare);
            return mana.Current - before;
        }

        public static float ApplyVigor(Vigor skillVigor)
        {
            if (skillVigor == null || skillVigor.Max <= 0f) return 0f;
            float before = skillVigor.Current;
            skillVigor.Gain(VigorAmount);
            return skillVigor.Current - before;
        }
    }
}

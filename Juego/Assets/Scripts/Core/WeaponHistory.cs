using System;

namespace AdventurersGuild.Core
{
    public sealed class WeaponChronicle
    {
        public string FinderName;
        public string OriginDungeon;
        public int Kills;
        public int BossKills;
        public int ForgedDay;
        public int TemperLevel; // 0..5
        public Element EnchantmentElement = Element.None;

        public WeaponChronicle Clone() => (WeaponChronicle)MemberwiseClone();
    }

    public static class WeaponHistoryRules
    {
        public const int MaxTemperLevel = 5;
        public const float DamagePerTemper = 0.06f; // +6% per temper level (+30% at +5)
        public const int KillsPerMilestone = 10;
        public const int MaxSoulboundMilestones = 10; // up to +10%
        public const float DamagePerMilestone = 0.01f;

        // What every blow of the player is multiplied by for the weapon's own story.
        public static float DamageFactor(Weapon w) => TemperDamageFactor(w) * SoulboundDamageFactor(w);

        public static float TemperDamageFactor(Weapon w)
        {
            int t = Math.Clamp(w?.History?.TemperLevel ?? 0, 0, MaxTemperLevel);
            return 1f + t * DamagePerTemper;
        }

        public static float SoulboundDamageFactor(Weapon w)
        {
            if (w?.History == null) return 1f;
            int milestones = Math.Min(MaxSoulboundMilestones, Math.Max(0, w.History.Kills / KillsPerMilestone + w.History.BossKills));
            return 1f + milestones * DamagePerMilestone;
        }

        // What the weapon really hits for before the strike's own factor: the number to compare two weapons by.
        public static int EffectiveDamage(Weapon w) =>
            w == null ? 0 : (int)Math.Round(w.Damage * TemperDamageFactor(w) * SoulboundDamageFactor(w), MidpointRounding.AwayFromZero);

        public static float AppraisalValueMultiplier(Weapon w)
        {
            if (w?.History == null) return 1f;
            float bonus = 0f;
            if (w.History.BossKills >= 3) bonus += 0.35f;
            else if (w.History.BossKills >= 1) bonus += 0.18f;
            if (w.History.Kills >= 50) bonus += 0.20f;
            else if (w.History.Kills >= 15) bonus += 0.10f;
            bonus += Math.Clamp(w.History.TemperLevel, 0, MaxTemperLevel) * 0.04f;
            return 1f + Math.Min(0.75f, bonus);
        }

        // The appraiser's figure follows what the weapon goes through afterwards: nobody can have it appraised twice.
        public static void Reappraise(Weapon w, float multiplierBefore)
        {
            float now = AppraisalValueMultiplier(w);
            if (w.AppraisedValue is int value && now != multiplierBefore)
                w.AppraisedValue = Math.Max(1, (int)Math.Round(value * now / multiplierBefore, MidpointRounding.AwayFromZero));
        }

        public static string Epithet(Weapon w, bool english = false)
        {
            var h = w?.History;
            if (h == null) return "";
            if (h.BossKills >= 3) return english ? "Boss Bane" : "Verdugo de Jefes";
            if (h.BossKills >= 1) return english ? "Chief Slayer" : "Azote del Jefe";
            if (h.Kills >= 50) return english ? "Blood-Soaked Legend" : "Leyenda Bañada en Sangre";
            if (h.Kills >= 20) return english ? "Battle-Hardened" : "Curtida en Batalla";
            if (h.TemperLevel >= 5) return english ? "Masterwork Relic" : "Reliquia Magistral";
            if (h.ForgedDay > 0) return english ? "Guild Relic" : "Reliquia del Gremio";
            return "";
        }

        public static WeaponChronicle Ensure(Weapon w) => w.History ??= new WeaponChronicle();

        public static void RecordKill(Weapon w, bool isBoss, string finderName = null, string origin = null)
        {
            if (w == null || w.Bare) return;
            var h = Ensure(w);
            float before = AppraisalValueMultiplier(w);
            h.Kills++;
            if (isBoss) h.BossKills++;
            Reappraise(w, before);
            if (string.IsNullOrEmpty(h.FinderName) && !string.IsNullOrEmpty(finderName)) h.FinderName = finderName;
            if (string.IsNullOrEmpty(h.OriginDungeon) && !string.IsNullOrEmpty(origin)) h.OriginDungeon = origin;
        }
    }
}

using System;

namespace AdventurersGuild.Core
{
    public enum AppraisalDepth { RoughEstimate = 0, ExactStats = 1, RevealsPassives = 2, RevealsCurses = 3 }

    public static class AppraisalRules
    {
        public const double BasePrecision = 0.50;
        public const double PrecisionPerJobLevel = 0.05;
        public const double PrecisionPerCrystal = 0.15;
        public const double UnappraisedSaleMultiplier = 0.55;
        public const int BaseXp = 22;

        public static double EffectivePrecision(int appraiserLevel, int crystalCount)
        {
            double p = BasePrecision
                + Math.Max(0, appraiserLevel) * PrecisionPerJobLevel
                + Math.Max(0, crystalCount) * PrecisionPerCrystal;
            return Math.Clamp(p, 0.0, 1.0);
        }

        // Non-appraisers only get a rough estimate (depth 0). Guild Appraisal Crystal adds +1 effective depth bonus!
        public static AppraisalDepth DepthFor(int appraiserLevel, int crystalCount)
        {
            if (appraiserLevel <= 0) return AppraisalDepth.RoughEstimate;
            int raw = appraiserLevel >= 7 ? 3 : appraiserLevel >= 4 ? 2 : 1;
            if (crystalCount > 0) raw = Math.Min(3, raw + 1);
            return (AppraisalDepth)raw;
        }

        // Market value multiplier once certified: rare passives/actives boost value significantly.
        public static double CertifiedValueMultiplier(Weapon w)
        {
            if (w == null) return 1.0;
            if (w.AppraisedValue == null) return UnappraisedSaleMultiplier;
            double mult = 1.0;
            if (w.Passive != null) mult += 0.35;
            if (w.Active != null) mult += 0.45;
            if (w.Rarity >= Rarity.Rare) mult += 0.25;
            if (w.Rarity >= Rarity.Epic) mult += 0.35;
            if (w.Rarity >= Rarity.Legendary) mult += 0.50;
            return mult;
        }

        // Hidden passives and curses are ALWAYS active in combat even before appraisal!
        // Appraising reveals the true stats, value, passive/active, and hidden curse.
        public static (AppraisalDepth depth, double value, string summaryEs, string summaryEn) AppraiseWeapon(
            Weapon w, int appraiserLevel, int crystalCount, Random rng)
        {
            if (w == null) return (AppraisalDepth.RoughEstimate, 0, "", "");
            var r = rng ?? new Random(w.BlueprintSeed);
            double prec = EffectivePrecision(appraiserLevel, crystalCount);
            var depth = DepthFor(appraiserLevel, crystalCount);
            double trueVal = 0.5 + ((int)w.Rarity * 0.1) + (w.Passive != null ? 0.1 : 0.0) + (w.Active != null ? 0.1 : 0.0);
            trueVal = Math.Clamp(trueVal, 0.1, 1.0);
            double estimated = Guild.Appraise(trueVal, prec, r);
            w.AppraisedValue = (int)Math.Round(estimated * 100.0);

            string es = depth switch
            {
                AppraisalDepth.RoughEstimate => $"Estimación básica ({prec * 100:0}%): valor aprox. {estimated * 100:0}%. Contrate un Tasador para revelar pasivas y maldiciones.",
                AppraisalDepth.ExactStats => $"Tasado exacto ({prec * 100:0}%): valor real certificado {estimated * 100:0}%.",
                AppraisalDepth.RevealsPassives => $"Tasado avanzado ({prec * 100:0}%): revela pasivas/activas reales ({(w.Passive != null ? "pasiva detectada" : "sin pasiva")}).",
                _ => $"Tasado maestro ({prec * 100:0}%): análisis total de pasivas, activas, epítetos y maldiciones.",
            };
            string en = depth switch
            {
                AppraisalDepth.RoughEstimate => $"Rough estimate ({prec * 100:0}%): approx. value {estimated * 100:0}%. Hire an Appraiser to reveal passives and curses.",
                AppraisalDepth.ExactStats => $"Exact appraisal ({prec * 100:0}%): certified value {estimated * 100:0}%.",
                AppraisalDepth.RevealsPassives => $"Advanced appraisal ({prec * 100:0}%): reveals hidden passives/actives ({(w.Passive != null ? "passive detected" : "no passive")}).",
                _ => $"Master appraisal ({prec * 100:0}%): full scan of passives, actives, epithets & curses.",
            };
            return (depth, estimated, es, en);
        }
    }
}

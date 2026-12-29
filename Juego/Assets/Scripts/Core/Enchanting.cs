using System;

namespace AdventurersGuild.Core
{
    public enum EnchantResult { Success, FailedSafe, MaxLevel, NotEnoughCopper, InvalidWeapon }

    public static class EnchantTuning
    {
        public static readonly int[] TemperCopperCost = { 120, 260, 480, 820, 1400 };
        public static readonly double[] TemperSuccessChance = { 1.00, 0.90, 0.78, 0.62, 0.45 };
        public const int ProtectionCrystalCost = 200;
        public const int InfuseCopperCost = 350;
    }

    public static class EnchantRules
    {
        public static int TemperCost(int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= EnchantTuning.TemperCopperCost.Length) return 0;
            return EnchantTuning.TemperCopperCost[currentLevel];
        }

        public static EnchantResult TryTemper(Weapon weapon, ref int copper, Random rng, bool protectWithCrystal = false)
        {
            if (weapon == null || weapon.Bare) return EnchantResult.InvalidWeapon;
            var h = WeaponHistoryRules.Ensure(weapon);
            if (h.TemperLevel >= WeaponHistoryRules.MaxTemperLevel) return EnchantResult.MaxLevel;
            int cost = TemperCost(h.TemperLevel) + (protectWithCrystal ? EnchantTuning.ProtectionCrystalCost : 0);
            if (copper < cost) return EnchantResult.NotEnoughCopper;
            copper -= cost;
            double chance = EnchantTuning.TemperSuccessChance[h.TemperLevel];
            float before = WeaponHistoryRules.AppraisalValueMultiplier(weapon);
            if ((rng?.NextDouble() ?? 0.0) < chance)
            {
                h.TemperLevel++;
                WeaponHistoryRules.Reappraise(weapon, before);
                return EnchantResult.Success;
            }
            if (!protectWithCrystal && h.TemperLevel > 0) h.TemperLevel--;
            WeaponHistoryRules.Reappraise(weapon, before);
            return EnchantResult.FailedSafe;
        }

        public static EnchantResult InfuseElement(Weapon weapon, Element element, ref int copper)
        {
            if (weapon == null || weapon.Bare || element == Element.None) return EnchantResult.InvalidWeapon;
            if (copper < EnchantTuning.InfuseCopperCost) return EnchantResult.NotEnoughCopper;
            copper -= EnchantTuning.InfuseCopperCost;
            var h = WeaponHistoryRules.Ensure(weapon);
            h.EnchantmentElement = element;
            return EnchantResult.Success;
        }
    }
}

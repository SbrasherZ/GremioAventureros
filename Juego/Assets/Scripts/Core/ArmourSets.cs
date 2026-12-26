namespace AdventurersGuild.Core
{
    public enum ArmourSetKind { None, ArcaneCloth, HunterLeather, VanguardMail, BastionPlate }

    public readonly struct ArmourSetSummary
    {
        public readonly ArmourSetKind DominantSet;
        public readonly int Pieces;
        public readonly float ManaRegenFactor;
        public readonly float SpellDamageFactor;
        public readonly float CritBonus;
        public readonly float DodgeSpeedBonus;
        public readonly float PoiseFactor;
        public readonly float BleedResistShare;
        public readonly float DamageTakenFactor;
        public readonly float ThornsDamage;

        public ArmourSetSummary(
            ArmourSetKind dominantSet,
            int pieces,
            float manaRegenFactor = 1f,
            float spellDamageFactor = 1f,
            float critBonus = 0f,
            float dodgeSpeedBonus = 0f,
            float poiseFactor = 1f,
            float bleedResistShare = 0f,
            float damageTakenFactor = 1f,
            float thornsDamage = 0f)
        {
            DominantSet = dominantSet;
            Pieces = pieces;
            ManaRegenFactor = manaRegenFactor;
            SpellDamageFactor = spellDamageFactor;
            CritBonus = critBonus;
            DodgeSpeedBonus = dodgeSpeedBonus;
            PoiseFactor = poiseFactor;
            BleedResistShare = bleedResistShare;
            DamageTakenFactor = damageTakenFactor;
            ThornsDamage = thornsDamage;
        }
    }

    public static class ArmourSetRules
    {
        public static ArmourSetSummary Evaluate(GearItem[] worn)
        {
            if (worn == null) return new ArmourSetSummary(ArmourSetKind.None, 0);
            int[] counts = new int[4];
            for (int i = 0; i < worn.Length && i < GearTuning.SlotCount; i++)
            {
                var p = worn[i];
                if (p == null || p.Kind != GearKind.Armour) continue;
                int w = (int)p.Weight;
                if (w >= 0 && w < 4) counts[w]++;
                if (p.IsDress) counts[(int)Armour.Cloth]++; // a dress fills Chest + Legs
            }

            int bestWeight = -1, bestCount = 0;
            for (int i = 0; i < 4; i++)
                if (counts[i] > bestCount) { bestCount = counts[i]; bestWeight = i; }

            if (bestCount < 2 || bestWeight < 0)
                return new ArmourSetSummary(ArmourSetKind.None, bestCount);

            bool four = bestCount >= 4;
            return (Armour)bestWeight switch
            {
                Armour.Cloth => new ArmourSetSummary(
                    ArmourSetKind.ArcaneCloth, bestCount,
                    manaRegenFactor: four ? 1.25f : 1.12f,
                    spellDamageFactor: four ? 1.12f : 1.0f),
                Armour.Leather => new ArmourSetSummary(
                    ArmourSetKind.HunterLeather, bestCount,
                    critBonus: four ? 0.08f : 0.04f,
                    dodgeSpeedBonus: four ? 0.14f : 0.06f),
                Armour.Mail => new ArmourSetSummary(
                    ArmourSetKind.VanguardMail, bestCount,
                    poiseFactor: four ? 1.25f : 1.12f,
                    bleedResistShare: four ? 0.45f : 0.25f),
                Armour.Plate => new ArmourSetSummary(
                    ArmourSetKind.BastionPlate, bestCount,
                    damageTakenFactor: four ? 0.90f : 0.95f,
                    thornsDamage: four ? 8f : 0f),
                _ => new ArmourSetSummary(ArmourSetKind.None, bestCount),
            };
        }

        public static string Name(ArmourSetKind kind, bool english = false) => kind switch
        {
            ArmourSetKind.ArcaneCloth => english ? "Arcane Vestments" : "Vestiduras Arcanas",
            ArmourSetKind.HunterLeather => english ? "Hunter's Garb" : "Atavío de Cazador",
            ArmourSetKind.VanguardMail => english ? "Vanguard Mail" : "Malla de Vanguardia",
            ArmourSetKind.BastionPlate => english ? "Bastion Plate" : "Placas del Bastión",
            _ => "",
        };
    }
}

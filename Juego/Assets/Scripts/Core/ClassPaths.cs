using System;

namespace AdventurersGuild.Core
{
    // 16 Class Paths (2 per base class), matching docs/DISENO.md.
    public enum ClassPath
    {
        None,
        WarriorStrength, WarriorTechnique,
        KnightShield, KnightOath,
        BrawlerDiscipline, BrawlerInstinct,
        ThiefBlade, ThiefDeception,
        MarksmanPrecision, MarksmanNature,
        SorcererElemental, SorcererArcane,
        WarlockCurse, WarlockPact,
        HealerLight, HealerWarden,
    }

    public readonly struct ClassPathInfo
    {
        public readonly ClassPath Path;
        public readonly AdventurerClass BaseClass;
        public readonly string NameEs;
        public readonly string NameEn;
        public readonly string BonusEs, BonusEn;
        public readonly float DamageFactor;
        public readonly float CritBonus;
        public readonly float PoiseFactor;

        public ClassPathInfo(ClassPath path, AdventurerClass baseClass, string nameEs, string nameEn, string bonusEs, string bonusEn,
            float damageFactor = 1f, float critBonus = 0f, float poiseFactor = 1f)
        {
            Path = path;
            BaseClass = baseClass;
            NameEs = nameEs;
            NameEn = nameEn;
            BonusEs = bonusEs;
            BonusEn = bonusEn;
            DamageFactor = damageFactor;
            CritBonus = critBonus;
            PoiseFactor = poiseFactor;
        }
    }

    public static class ClassPathRules
    {
        public const int UnlockLevel = 15;

        public static readonly ClassPathInfo[] All =
        {
            new ClassPathInfo(ClassPath.WarriorStrength, AdventurerClass.Warrior, "Vía de la Fuerza", "Path of Strength", "+10% daño físico", "+10% physical damage", damageFactor: 1.10f),
            new ClassPathInfo(ClassPath.WarriorTechnique, AdventurerClass.Warrior, "Vía de la Técnica", "Path of Technique", "+6% crít, +5% daño", "+6% crit, +5% damage", damageFactor: 1.05f, critBonus: 0.06f),
            new ClassPathInfo(ClassPath.KnightShield, AdventurerClass.Knight, "Vía del Escudo", "Path of the Shield", "+20% aplomo", "+20% poise", poiseFactor: 1.20f),
            new ClassPathInfo(ClassPath.KnightOath, AdventurerClass.Knight, "Vía del Juramento", "Path of the Oath", "+8% daño, +10% aplomo", "+8% damage, +10% poise", damageFactor: 1.08f, poiseFactor: 1.10f),
            new ClassPathInfo(ClassPath.BrawlerDiscipline, AdventurerClass.Brawler, "Vía de la Disciplina", "Path of Discipline", "+15% aplomo, +4% crít", "+15% poise, +4% crit", critBonus: 0.04f, poiseFactor: 1.15f),
            new ClassPathInfo(ClassPath.BrawlerInstinct, AdventurerClass.Brawler, "Vía del Instinto", "Path of Instinct", "+8% crít, +5% daño", "+8% crit, +5% damage", damageFactor: 1.05f, critBonus: 0.08f),
            new ClassPathInfo(ClassPath.ThiefBlade, AdventurerClass.Thief, "Vía del Filo", "Path of the Blade", "+10% crít", "+10% crit", critBonus: 0.10f),
            new ClassPathInfo(ClassPath.ThiefDeception, AdventurerClass.Thief, "Vía del Engaño", "Path of Deception", "+6% daño, +5% crít", "+6% damage, +5% crit", damageFactor: 1.06f, critBonus: 0.05f),
            new ClassPathInfo(ClassPath.MarksmanPrecision, AdventurerClass.Marksman, "Vía de la Precisión", "Path of Precision", "+9% crít, +4% daño", "+9% crit, +4% damage", damageFactor: 1.04f, critBonus: 0.09f),
            new ClassPathInfo(ClassPath.MarksmanNature, AdventurerClass.Marksman, "Vía de la Naturaleza", "Path of Nature", "+8% daño, +10% aplomo", "+8% damage, +10% poise", damageFactor: 1.08f, poiseFactor: 1.10f),
            new ClassPathInfo(ClassPath.SorcererElemental, AdventurerClass.Sorcerer, "Vía Elemental", "Elemental Path", "+12% daño", "+12% damage", damageFactor: 1.12f),
            new ClassPathInfo(ClassPath.SorcererArcane, AdventurerClass.Sorcerer, "Vía Arcana", "Arcane Path", "+7% daño, +5% crít", "+7% damage, +5% crit", damageFactor: 1.07f, critBonus: 0.05f),
            new ClassPathInfo(ClassPath.WarlockCurse, AdventurerClass.Warlock, "Vía de la Maldición", "Path of Curses", "+10% daño", "+10% damage", damageFactor: 1.10f),
            new ClassPathInfo(ClassPath.WarlockPact, AdventurerClass.Warlock, "Vía del Pacto", "Path of the Pact", "+6% daño, +6% crít", "+6% damage, +6% crit", damageFactor: 1.06f, critBonus: 0.06f),
            new ClassPathInfo(ClassPath.HealerLight, AdventurerClass.Healer, "Vía de la Luz", "Path of Light", "+8% daño sagrado, +10% aplomo", "+8% holy damage, +10% poise", damageFactor: 1.08f, poiseFactor: 1.10f),
            new ClassPathInfo(ClassPath.HealerWarden, AdventurerClass.Healer, "Vía de la Custodia", "Path of the Warden", "+20% aplomo", "+20% poise", poiseFactor: 1.20f),
        };

        public static ClassPathInfo[] OptionsFor(AdventurerClass cls)
        {
            var res = new ClassPathInfo[2];
            int k = 0;
            for (int i = 0; i < All.Length && k < 2; i++)
                if (All[i].BaseClass == cls) res[k++] = All[i];
            return res;
        }

        public static ClassPathInfo Of(ClassPath path)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Path == path) return All[i];
            return new ClassPathInfo(ClassPath.None, AdventurerClass.Warrior, "", "", "", "");
        }

        public static bool CanAwaken(AdventurerClass cls, int level, ClassPath path) =>
            level >= UnlockLevel && path != ClassPath.None && Of(path).BaseClass == cls;
    }
}

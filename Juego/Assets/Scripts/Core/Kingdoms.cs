using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Saved by number: only append. None (0) is the neutral default for saves created before kingdoms existed,
    // because Corvenna has non-neutral modifiers and must never be applied silently to old saves.
    public enum KingdomId
    {
        None = 0,
        Corvenna = 1,
        Marhold = 2,
        Ondar = 3,
        Selvarda = 4,
        Ascuria = 5,
    }

    // Pure data for one kingdom: Spanish menu copy and balance modifiers. Immutable after creation.
    public sealed class KingdomInfo
    {
        public KingdomId Id { get; }
        public string Name { get; }
        public string Capital { get; }
        public string Description { get; }
        public string ProText { get; }
        public string ConText { get; }

        public double SaleTax { get; }
        public double ContractCountMultiplier { get; }
        public double ContractPayMultiplier { get; }
        public double OreChanceMultiplier { get; }
        public double WoodYieldMultiplier { get; }
        public double BuildingCostMultiplier { get; }
        public int LoanInterestBonus { get; }
        public double PlayerSaleMultiplier { get; }
        public double CombatXpMultiplier { get; }
        public double EnemyHealthMultiplier { get; }
        public IReadOnlyList<int> MerchantWeekdays { get; }

        // Coming soon: the tourist system does not exist yet (author decision, 2026-11-25).
        public bool MoreTourists { get; }
        public double TouristMultiplier { get; }

        internal KingdomInfo(
            KingdomId id,
            string name,
            string capital,
            string description,
            string proText,
            string conText,
            double saleTax = Kingdoms.DefaultSaleTax,
            double contractCountMultiplier = Kingdoms.NeutralMultiplier,
            double contractPayMultiplier = Kingdoms.NeutralMultiplier,
            double oreChanceMultiplier = Kingdoms.NeutralMultiplier,
            double woodYieldMultiplier = Kingdoms.NeutralMultiplier,
            double buildingCostMultiplier = Kingdoms.NeutralMultiplier,
            int loanInterestBonus = Kingdoms.NeutralBonus,
            double playerSaleMultiplier = Kingdoms.NeutralMultiplier,
            double combatXpMultiplier = Kingdoms.NeutralMultiplier,
            double enemyHealthMultiplier = Kingdoms.NeutralMultiplier,
            IReadOnlyList<int> merchantWeekdays = null,
            bool moreTourists = false,
            double touristMultiplier = Kingdoms.NeutralMultiplier)
        {
            Id = id;
            Name = name;
            Capital = capital;
            Description = description;
            ProText = proText;
            ConText = conText;
            SaleTax = saleTax;
            ContractCountMultiplier = contractCountMultiplier;
            ContractPayMultiplier = contractPayMultiplier;
            OreChanceMultiplier = oreChanceMultiplier;
            WoodYieldMultiplier = woodYieldMultiplier;
            BuildingCostMultiplier = buildingCostMultiplier;
            LoanInterestBonus = loanInterestBonus;
            PlayerSaleMultiplier = playerSaleMultiplier;
            CombatXpMultiplier = combatXpMultiplier;
            EnemyHealthMultiplier = enemyHealthMultiplier;
            MerchantWeekdays = merchantWeekdays ?? Kingdoms.DefaultMerchantWeekdays;
            MoreTourists = moreTourists;
            TouristMultiplier = touristMultiplier;
        }
    }

    // Pure catalog and modifier rules for the five kingdoms of Ervalia (docs/MUNDO.md; decisions 2026-11-25).
    // Guild margin (Guild.Commission) is the same everywhere; old 2026-11-21 advantages were replaced.
    public static class Kingdoms
    {
        // Neutral defaults (used by KingdomId.None for old saves).
        public const double NeutralMultiplier = 1.0;
        public const int NeutralBonus = 0;
        public const double DefaultSaleTax = Guild.SaleTax; // 5 %, matches existing Guild.SaleTax

        // CalendarRules.Weekday(day) indices: 0 = Monday .. 6 = Sunday.
        public const int Monday = 0;
        public const int Friday = 4;

        // Sale tax rates (unchanged from 2026-11-21).
        public const double CorvennaSaleTax = 0.07;
        public const double MarholdSaleTax = 0.05;
        public const double OndarSaleTax = 0.03;
        public const double SelvardaSaleTax = 0.05;
        public const double AscuriaSaleTax = 0.08;

        // Corvenna: more contracts (+30 %, provisional), contracts and dungeons pay 15 % less.
        public const double CorvennaContractCountMultiplier = 1.30; // provisional
        public const double CorvennaContractPayMultiplier = 0.85;

        // Marhold: ore veins yield ore more often (+25 % relative, provisional), trees yield 20 % less wood (provisional).
        public const double MarholdOreChanceMultiplier = 1.25; // provisional
        public const double MarholdWoodYieldMultiplier = 0.80; // provisional

        // Selvarda: furniture and building works 20 % cheaper, ore veins yield ore 10 % less often (provisional).
        public const double SelvardaBuildingCostMultiplier = 0.80;
        public const double SelvardaOreChanceMultiplier = 0.90; // provisional

        // Liga de Ondar: merchant on Monday & Friday, more tourists (coming soon), loans +3 points, player sales -10 % (provisional).
        public const int OndarLoanInterestBonus = 3;
        public const double OndarPlayerSaleMultiplier = 0.90; // provisional
        public const double OndarTouristMultiplier = 1.50;    // provisional; coming soon (tourist system not built yet)

        // Ascuria: +15 % combat experience, enemies have +10 % health.
        public const double AscuriaCombatXpMultiplier = 1.15;
        public const double AscuriaEnemyHealthMultiplier = 1.10;

        public static readonly IReadOnlyList<int> DefaultMerchantWeekdays = Array.AsReadOnly(new[] { Monday });
        public static readonly IReadOnlyList<int> OndarMerchantWeekdays = Array.AsReadOnly(new[] { Monday, Friday });

        static readonly KingdomInfo[] Catalog =
        {
            new KingdomInfo(
                KingdomId.None,
                name: "Sin reino",
                capital: "—",
                description: "Gremio sin reino asignado (reglas base).",
                proText: "Sin ventajas de reino.",
                conText: "Sin desventajas de reino."),

            new KingdomInfo(
                KingdomId.Corvenna,
                name: "Corvenna",
                capital: "Arcaluz",
                description: "El reino del trigo: llanuras, ríos y gremios muy reglamentados en la frontera humana.",
                proText: "Hay más contratos en el tablón y reaparecen más seguido (+30 %).",
                conText: "Los contratos y mazmorras pagan 15 % menos.",
                saleTax: CorvennaSaleTax,
                contractCountMultiplier: CorvennaContractCountMultiplier,
                contractPayMultiplier: CorvennaContractPayMultiplier),

            new KingdomInfo(
                KingdomId.Marhold,
                name: "Marhold",
                capital: "Durnhal",
                description: "El reino de la piedra: montañas, minas ricas y una monarquía militar.",
                proText: "Las vetas dan mineral más seguido (+25 % de probabilidad).",
                conText: "Los árboles dan 20 % menos madera.",
                saleTax: MarholdSaleTax,
                oreChanceMultiplier: MarholdOreChanceMultiplier,
                woodYieldMultiplier: MarholdWoodYieldMultiplier),

            new KingdomInfo(
                KingdomId.Ondar,
                name: "Liga de Ondar",
                capital: "Albamar",
                description: "El reino del mar: ciudades portuarias mercantiles con impuestos bajos.",
                proText: "La carreta de mercaderes llega lunes y viernes, y llegan más turistas (próximamente).",
                conText: "Préstamos 3 puntos más caros y tus ventas se pagan 10 % menos.",
                saleTax: OndarSaleTax,
                loanInterestBonus: OndarLoanInterestBonus,
                playerSaleMultiplier: OndarPlayerSaleMultiplier,
                merchantWeekdays: OndarMerchantWeekdays,
                moreTourists: true,
                touristMultiplier: OndarTouristMultiplier),

            new KingdomInfo(
                KingdomId.Selvarda,
                name: "Selvarda",
                capital: "Velacor",
                description: "El reino del bosque: madera abundante, templos antiguos y arquitectura orgánica.",
                proText: "Muebles y obras del gremio 20 % más baratos.",
                conText: "Las vetas dan mineral 10 % menos seguido.",
                saleTax: SelvardaSaleTax,
                oreChanceMultiplier: SelvardaOreChanceMultiplier,
                buildingCostMultiplier: SelvardaBuildingCostMultiplier),

            new KingdomInfo(
                KingdomId.Ascuria,
                name: "Ascuria",
                capital: "Ceniza Negra",
                description: "El reino demoníaco: tierras volcánicas gobernadas por el Rey Demonio, donde se respeta al fuerte.",
                proText: "+15 % de experiencia de combate.",
                conText: "Los enemigos tienen 10 % más de vida.",
                saleTax: AscuriaSaleTax,
                combatXpMultiplier: AscuriaCombatXpMultiplier,
                enemyHealthMultiplier: AscuriaEnemyHealthMultiplier),
        };

        // All entries in KingdomId order, including None.
        public static readonly IReadOnlyList<KingdomInfo> All = Array.AsReadOnly(Catalog);

        // The five selectable kingdoms for the Boss's new-game menu (excludes None).
        public static readonly IReadOnlyList<KingdomInfo> Playable = Array.AsReadOnly(new[]
        {
            Catalog[(int)KingdomId.Corvenna],
            Catalog[(int)KingdomId.Marhold],
            Catalog[(int)KingdomId.Ondar],
            Catalog[(int)KingdomId.Selvarda],
            Catalog[(int)KingdomId.Ascuria],
        });

        public static bool IsPlayable(KingdomId id) =>
            id >= KingdomId.Corvenna && id <= KingdomId.Ascuria;

        // Returns the kingdom's data, falling back to None for unknown or out-of-range values.
        public static KingdomInfo Of(KingdomId id)
        {
            int idx = (int)id;
            return idx >= 0 && idx < Catalog.Length ? Catalog[idx] : Catalog[(int)KingdomId.None];
        }

        // Exact decimal multiplication with AwayFromZero rounding so decimal midpoints (e.g. 50 * 1.15 = 57.5) never drift in binary float.
        static int ScaleInt(int amount, double multiplier)
        {
            if (amount <= 0 || double.IsNaN(multiplier) || double.IsInfinity(multiplier) || multiplier <= 0.0)
                return 0;
            decimal scaled = Math.Round(amount * (decimal)multiplier, MidpointRounding.AwayFromZero);
            if (scaled <= 0m) return 0;
            return scaled >= int.MaxValue ? int.MaxValue : (int)scaled;
        }

        public static int ApplyContractPay(KingdomId kingdom, int basePay) =>
            ScaleInt(basePay, Of(kingdom).ContractPayMultiplier);

        public static int ApplyLoanRate(KingdomId kingdom, int baseRatePercent)
        {
            long rate = (long)baseRatePercent + Of(kingdom).LoanInterestBonus;
            if (rate <= 0) return 0;
            return rate >= int.MaxValue ? int.MaxValue : (int)rate;
        }

        public static int ApplySalePrice(KingdomId kingdom, int basePrice) =>
            ScaleInt(basePrice, Of(kingdom).PlayerSaleMultiplier);

        public static int ApplySaleTax(KingdomId kingdom, int salePrice) =>
            ScaleInt(salePrice, Of(kingdom).SaleTax);

        public static int ApplyBuildingCost(KingdomId kingdom, int baseCost) =>
            ScaleInt(baseCost, Of(kingdom).BuildingCostMultiplier);

        public static int ApplyWoodUnits(KingdomId kingdom, int baseUnits) =>
            ScaleInt(baseUnits, Of(kingdom).WoodYieldMultiplier);

        public static double ApplyOreChance(KingdomId kingdom, double baseChance)
        {
            if (double.IsNaN(baseChance) || baseChance <= 0.0) return 0.0;
            return Math.Clamp(baseChance * Of(kingdom).OreChanceMultiplier, 0.0, 1.0);
        }

        public static int ApplyCombatXp(KingdomId kingdom, int baseXp) =>
            ScaleInt(baseXp, Of(kingdom).CombatXpMultiplier);

        public static int ApplyEnemyHealth(KingdomId kingdom, int baseHealth) =>
            ScaleInt(baseHealth, Of(kingdom).EnemyHealthMultiplier);

        public static float ApplyEnemyHealth(KingdomId kingdom, float baseHealth)
        {
            if (float.IsNaN(baseHealth) || baseHealth <= 0f) return 0f;
            return baseHealth * (float)Of(kingdom).EnemyHealthMultiplier;
        }

        public static int ApplyContractsPerWave(KingdomId kingdom, int baseCount) =>
            ScaleInt(baseCount, Of(kingdom).ContractCountMultiplier);

        public static bool IsMerchantDay(KingdomId kingdom, int weekday)
        {
            int normalized = (weekday % CalendarRules.DaysPerWeek + CalendarRules.DaysPerWeek) % CalendarRules.DaysPerWeek;
            var days = Of(kingdom).MerchantWeekdays;
            for (int i = 0; i < days.Count; i++)
                if (days[i] == normalized) return true;
            return false;
        }
    }
}

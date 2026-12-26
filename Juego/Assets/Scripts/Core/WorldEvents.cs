using System;

namespace AdventurersGuild.Core
{
    public enum WorldEventKind
    {
        None,
        ManaEclipse,
        GoldRush,
        GreaterBloodMoon,
        RoyalCaravan,
        BeastMigration,
        HarvestFestival,
    }

    public static class WorldEventRules
    {
        public const double EventChancePerDawn = 0.25;
        public const int HarvestHappinessPerDawn = 6;
        static readonly WorldEventKind[] Pool =
        {
            WorldEventKind.ManaEclipse,
            WorldEventKind.GoldRush,
            WorldEventKind.GreaterBloodMoon,
            WorldEventKind.RoyalCaravan,
            WorldEventKind.BeastMigration,
            WorldEventKind.HarvestFestival,
        };

        public static void AdvanceDawn(Guild g, Random rng)
        {
            if (g == null) return;
            if (g.ActiveWorldEvent != WorldEventKind.None && g.Day > g.WorldEventUntilDay)
            {
                g.ActiveWorldEvent = WorldEventKind.None;
                g.WorldEventUntilDay = 0;
            }
            RollEvent(g, rng);
            if (g.ActiveWorldEvent == WorldEventKind.HarvestFestival)
                foreach (var a in g.Adventurers)
                    if (a != null) a.Happiness = Math.Min(100, a.Happiness + HarvestHappinessPerDawn);
        }

        static void RollEvent(Guild g, Random rng)
        {
            if (g.ActiveWorldEvent != WorldEventKind.None || rng == null) return;
            if (rng.NextDouble() >= EventChancePerDawn) return;
            var picked = Pool[rng.Next(Pool.Length)];
            g.ActiveWorldEvent = picked;
            g.WorldEventUntilDay = g.Day + (picked == WorldEventKind.HarvestFestival ? 2 : 1);
        }

        public static float XpMultiplier(WorldEventKind e) => e switch
        {
            WorldEventKind.GreaterBloodMoon => 1.30f,
            WorldEventKind.BeastMigration => 1.20f,
            _ => 1.00f,
        };

        public static float ManaRegenMultiplier(WorldEventKind e) =>
            e == WorldEventKind.ManaEclipse ? 1.50f : 1.00f;

        public static float GoldMultiplier(WorldEventKind e) => e switch
        {
            WorldEventKind.GoldRush => 1.35f,
            WorldEventKind.RoyalCaravan => 1.25f,
            _ => 1.00f,
        };

        public static string Name(WorldEventKind e, bool english = false) => e switch
        {
            WorldEventKind.ManaEclipse => english ? "Mana Eclipse" : "Eclipse de Maná",
            WorldEventKind.GoldRush => english ? "Gold Rush" : "Fiebre del Oro",
            WorldEventKind.GreaterBloodMoon => english ? "Greater Blood Moon" : "Gran Luna de Sangre",
            WorldEventKind.RoyalCaravan => english ? "Royal Caravan" : "Caravana Real",
            WorldEventKind.BeastMigration => english ? "Beast Migration" : "Migración de Bestias",
            WorldEventKind.HarvestFestival => english ? "Harvest Festival" : "Festival de la Cosecha",
            _ => "",
        };

        public static string Summary(WorldEventKind e, bool english = false) => e switch
        {
            WorldEventKind.ManaEclipse => english ? "+50% mana regen" : "+50% regeneración de maná",
            WorldEventKind.GoldRush => english ? "+35% copper found on outings" : "+35% cobre encontrado en salidas",
            WorldEventKind.GreaterBloodMoon => english ? "+30% combat XP" : "+30% EXP de combate",
            WorldEventKind.RoyalCaravan => english ? "+25% copper found on outings" : "+25% cobre encontrado en salidas",
            WorldEventKind.BeastMigration => english ? "+20% combat XP" : "+20% EXP de combate",
            WorldEventKind.HarvestFestival => english ? "+6 happiness for everyone each dawn" : "+6 de felicidad para todos cada amanecer",
            _ => "",
        };
    }
}

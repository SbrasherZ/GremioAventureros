using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum TitleId
    {
        None,
        Reincarnated,
        SlimeSlayer,
        GoblinBane,
        WolfTamer,
        BossSlayer,
        MonsterScholar,
        BestiaryMaster,
        DungeonDelver,
        VeteranDelver,
        GuildFounder,
        WealthyMerchant,
        CrownFavorite,
        BloodMoonSurvivor,
        ParryMaster,
        ElementalAlchemist,
        MimicHunter,
        RelicForger,
        HeroOfTheChat,
        LegendaryMaster,
        Untouchable,
        PackLeader,
        AwakenedSoul,
        RivalBreaker,
        GrandGuildmaster,
    }

    public readonly struct TitleInfo
    {
        public readonly TitleId Id;
        public readonly string NameEs;
        public readonly string NameEn;
        public readonly float CritBonus;
        public readonly float DamageBonus;
        public readonly float XpBonus;
        public readonly float GoldBonus;

        public TitleInfo(TitleId id, string nameEs, string nameEn, float critBonus = 0f, float damageBonus = 0f, float xpBonus = 0f, float goldBonus = 0f)
        {
            Id = id;
            NameEs = nameEs;
            NameEn = nameEn;
            CritBonus = critBonus;
            DamageBonus = damageBonus;
            XpBonus = xpBonus;
            GoldBonus = goldBonus;
        }
    }

    public static class TitleCatalog
    {
        public static readonly TitleInfo[] All =
        {
            new TitleInfo(TitleId.Reincarnated, "Reencarnado", "Reincarnated", xpBonus: 0.03f),
            new TitleInfo(TitleId.SlimeSlayer, "Exterminador de Slimes", "Slime Slayer", damageBonus: 0.02f),
            new TitleInfo(TitleId.GoblinBane, "Azote de Goblins", "Goblin Bane", critBonus: 0.02f),
            new TitleInfo(TitleId.WolfTamer, "Cazador de Lobos", "Wolf Hunter", critBonus: 0.02f),
            new TitleInfo(TitleId.BossSlayer, "Verdugo de Jefes", "Boss Slayer", damageBonus: 0.05f),
            new TitleInfo(TitleId.MonsterScholar, "Erudito de Monstruos", "Monster Scholar", xpBonus: 0.04f),
            new TitleInfo(TitleId.BestiaryMaster, "Maestro del Bestiario", "Bestiary Master", damageBonus: 0.06f),
            new TitleInfo(TitleId.DungeonDelver, "Explorador de Mazmorras", "Dungeon Delver", goldBonus: 0.04f),
            new TitleInfo(TitleId.VeteranDelver, "Veterano de las Profundidades", "Veteran Delver", goldBonus: 0.07f),
            new TitleInfo(TitleId.GuildFounder, "Fundador del Gremio", "Guild Founder", xpBonus: 0.03f),
            new TitleInfo(TitleId.WealthyMerchant, "Magnate del Gremio", "Guild Magnate", goldBonus: 0.08f),
            new TitleInfo(TitleId.CrownFavorite, "Favorito de la Corona", "Crown's Favorite", goldBonus: 0.06f),
            new TitleInfo(TitleId.BloodMoonSurvivor, "Superviviente Carmesí", "Blood Moon Survivor", damageBonus: 0.05f),
            new TitleInfo(TitleId.ParryMaster, "Maestro del Parry", "Parry Master", critBonus: 0.04f),
            new TitleInfo(TitleId.ElementalAlchemist, "Alquimista Elemental", "Elemental Alchemist", damageBonus: 0.04f),
            new TitleInfo(TitleId.MimicHunter, "Cazador de Mímicos", "Mimic Hunter", goldBonus: 0.05f),
            new TitleInfo(TitleId.RelicForger, "Forjador de Reliquias", "Relic Forger", damageBonus: 0.03f),
            new TitleInfo(TitleId.HeroOfTheChat, "Héroe del Chat", "Hero of the Chat", xpBonus: 0.06f),
            new TitleInfo(TitleId.LegendaryMaster, "Leyenda Viviente", "Living Legend", damageBonus: 0.06f, critBonus: 0.03f),
            new TitleInfo(TitleId.Untouchable, "Intocable", "Untouchable", critBonus: 0.04f),
            new TitleInfo(TitleId.PackLeader, "Líder de Escuadrón", "Squad Leader", xpBonus: 0.04f),
            new TitleInfo(TitleId.AwakenedSoul, "Alma Despierta", "Awakened Soul", damageBonus: 0.04f),
            new TitleInfo(TitleId.RivalBreaker, "Quebrantarivales", "Rival Breaker", critBonus: 0.03f),
            new TitleInfo(TitleId.GrandGuildmaster, "Gran Maestro del Gremio", "Grand Guildmaster", damageBonus: 0.05f, goldBonus: 0.08f),
        };

        public static TitleInfo Of(TitleId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return new TitleInfo(TitleId.None, "", "");
        }

        // Titles nothing in the game awards yet: kept so saved ids stay valid, never counted as something to chase.
        static readonly HashSet<TitleId> Unawarded = new HashSet<TitleId>
        {
            TitleId.BloodMoonSurvivor, TitleId.ParryMaster, TitleId.ElementalAlchemist, TitleId.MimicHunter, TitleId.RelicForger,
            TitleId.HeroOfTheChat, TitleId.LegendaryMaster, TitleId.Untouchable, TitleId.RivalBreaker,
        };

        public static int AwardedCount => All.Length - Unawarded.Count;
        public static bool IsAwarded(TitleId id) => id != TitleId.None && !Unawarded.Contains(id);

        public static string Summary(TitleInfo t, bool english = false)
        {
            var parts = new List<string>();
            void Add(float share, string es, string en) { if (share > 0f) parts.Add($"+{Math.Round(share * 100)}% {(english ? en : es)}"); }
            Add(t.DamageBonus, "daño", "damage");
            Add(t.CritBonus, "crítico", "crit");
            Add(t.XpBonus, "EXP de combate", "combat XP");
            Add(t.GoldBonus, "cobre en salidas", "copper on outings");
            return string.Join(", ", parts);
        }

        public static string Name(TitleId id, bool english = false)
        {
            var info = Of(id);
            return english ? info.NameEn : info.NameEs;
        }

        public static List<TitleId> EvaluateUnlocks(Guild g)
        {
            var newly = new List<TitleId>();
            if (g == null) return newly;
            void Check(TitleId id, bool cond)
            {
                if (cond && !g.UnlockedTitles.Contains(id))
                {
                    g.UnlockedTitles.Add(id);
                    newly.Add(id);
                }
            }

            Check(TitleId.Reincarnated, !g.ClassPending);
            Check(TitleId.GuildFounder, g.Day >= 1);
            Check(TitleId.SlimeSlayer, (g.Bestiary.Get(Species.Slime)?.Kills ?? 0) >= 5);
            Check(TitleId.GoblinBane, (g.Bestiary.Get(Species.Goblin)?.Kills ?? 0) >= 10);
            Check(TitleId.WolfTamer, (g.Bestiary.Get(Species.Wolf)?.Kills ?? 0) >= 10);
            Check(TitleId.BossSlayer, (g.Bestiary.Get(Species.HobgoblinChief)?.BossKills ?? 0) >= 1);
            Check(TitleId.MonsterScholar, g.Bestiary.TotalKills >= 25);
            Check(TitleId.BestiaryMaster, g.Bestiary.TotalKills >= 100);
            Check(TitleId.DungeonDelver, g.DungeonsCompleted >= 1);
            Check(TitleId.VeteranDelver, g.DungeonsCompleted >= 5);
            Check(TitleId.WealthyMerchant, g.Copper >= 10000);
            Check(TitleId.CrownFavorite, g.Reputation >= 25);
            Check(TitleId.PackLeader, g.Adventurers.Count >= 6);
            Check(TitleId.AwakenedSoul, (g.PlayerStats?.Level ?? 1) >= 15);
            Check(TitleId.GrandGuildmaster, g.Rank >= Rank.D);
            return newly;
        }
    }
}

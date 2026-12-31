using System;
using System.Collections.Generic;
using System.Linq;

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
        // Saved by number: new ones go at the end.
        TinAlchemist,
        AnvilRhythm,
        IsekaiChef,
        OfficialCosplayer,
        SawItInAVideo,
        Multiclass,
        DiamondHands,
        FirstTheWood,
        OneMoreFish,
        SlimeGrinder,
        BoneBreaker,
        BrainIntact,
        GhostUnfriended,
        BearHug,
        RabbitTerror,
        PlusFiveOrNothing,
        PapersInOrder,
        EndOfTheMonth,
        NoGrass,
        OneMoreRun,
        Landlord,
        ServerAdmin,
        IDelegate,
        LevelCapForNow,
        PowerOfFriendship,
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
            new TitleInfo(TitleId.TinAlchemist, "Alquimista de Hojalata", "Tin Alchemist", damageBonus: 0.03f),
            new TitleInfo(TitleId.AnvilRhythm, "Combo en el Yunque", "Anvil Combo", critBonus: 0.03f),
            new TitleInfo(TitleId.IsekaiChef, "Chef de Otro Mundo", "Chef from Another World", xpBonus: 0.03f),
            new TitleInfo(TitleId.OfficialCosplayer, "Cosplayer Oficial", "Official Cosplayer", xpBonus: 0.03f),
            new TitleInfo(TitleId.SawItInAVideo, "Lo Vi en un Video", "Saw It in a Video", goldBonus: 0.04f),
            new TitleInfo(TitleId.Multiclass, "Multiclase", "Multiclass", xpBonus: 0.05f),
            new TitleInfo(TitleId.DiamondHands, "Manos de Diamante", "Diamond Hands", goldBonus: 0.04f),
            new TitleInfo(TitleId.FirstTheWood, "Primero la Madera", "Wood Comes First", goldBonus: 0.03f),
            new TitleInfo(TitleId.OneMoreFish, "Un Pez Más y Duermo", "One More Fish", goldBonus: 0.03f),
            new TitleInfo(TitleId.SlimeGrinder, "Farmeador de Slimes", "Slime Grinder", xpBonus: 0.04f),
            new TitleInfo(TitleId.BoneBreaker, "Calcio Gratis", "Free Calcium", damageBonus: 0.03f),
            new TitleInfo(TitleId.BrainIntact, "Cerebro Intacto", "Brain Intact", damageBonus: 0.03f),
            new TitleInfo(TitleId.GhostUnfriended, "Fantasma Bloqueado", "Ghost Blocked", critBonus: 0.03f),
            new TitleInfo(TitleId.BearHug, "Abrazo de Oso", "Bear Hug", damageBonus: 0.03f),
            new TitleInfo(TitleId.RabbitTerror, "Terror de los Conejos", "Rabbit Terror", critBonus: 0.02f),
            new TitleInfo(TitleId.PlusFiveOrNothing, "Más Cinco o Nada", "Plus Five or Nothing", critBonus: 0.04f),
            new TitleInfo(TitleId.PapersInOrder, "Papeles en Regla", "Papers in Order", goldBonus: 0.06f),
            new TitleInfo(TitleId.EndOfTheMonth, "Llegar a Fin de Mes", "Broke Until Payday", goldBonus: 0.03f),
            new TitleInfo(TitleId.NoGrass, "No Toco Pasto", "No Grass Touched", xpBonus: 0.04f),
            new TitleInfo(TitleId.OneMoreRun, "Una Más y Me Voy", "One More and I Go", goldBonus: 0.06f),
            new TitleInfo(TitleId.Landlord, "Casero del Barrio", "Neighbourhood Landlord", goldBonus: 0.04f),
            new TitleInfo(TitleId.ServerAdmin, "Admin del Servidor", "Server Admin", xpBonus: 0.05f),
            new TitleInfo(TitleId.IDelegate, "Ahora Delego", "I Delegate Now", goldBonus: 0.03f),
            new TitleInfo(TitleId.LevelCapForNow, "Nivel Máximo, por Ahora", "Max Level, for Now", damageBonus: 0.05f),
            new TitleInfo(TitleId.PowerOfFriendship, "El Poder de la Amistad", "Power of Friendship", xpBonus: 0.05f),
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

        // How each one is earned; the same numbers as EvaluateUnlocks.
        public static string Hint(TitleId id, bool english = false)
        {
            var (es, en) = HintOf(id);
            return english ? en : es;
        }

        static (string es, string en) HintOf(TitleId id) => id switch
        {
            TitleId.Reincarnated => ("Elige tu clase", "Choose your class"),
            TitleId.GuildFounder => ("Funda el gremio", "Found the guild"),
            TitleId.SlimeSlayer => ("Vence 5 slimes", "Defeat 5 slimes"),
            TitleId.GoblinBane => ("Vence 10 goblins", "Defeat 10 goblins"),
            TitleId.WolfTamer => ("Vence 10 lobos", "Defeat 10 wolves"),
            TitleId.BossSlayer => ("Vence a un jefe hobgoblin", "Defeat a hobgoblin chief"),
            TitleId.MonsterScholar => ("Vence 25 criaturas", "Defeat 25 creatures"),
            TitleId.BestiaryMaster => ("Vence 100 criaturas", "Defeat 100 creatures"),
            TitleId.DungeonDelver => ("Completa una mazmorra", "Clear a dungeon"),
            TitleId.VeteranDelver => ("Completa 5 mazmorras", "Clear 5 dungeons"),
            TitleId.WealthyMerchant => ("Junta 1 moneda de oro en la caja", "Hold 1 gold coin in the coffers"),
            TitleId.CrownFavorite => ("Llega a 25 de reputación", "Reach 25 reputation"),
            TitleId.PackLeader => ("Reúne 6 aventureros", "Gather 6 adventurers"),
            TitleId.AwakenedSoul => ("Llega al nivel 15", "Reach level 15"),
            TitleId.GrandGuildmaster => ("Lleva el gremio al rango D", "Bring the guild to rank D"),
            TitleId.TinAlchemist => ("Alquimista nivel 10", "Alchemist level 10"),
            TitleId.AnvilRhythm => ("Herrero nivel 10", "Blacksmith level 10"),
            TitleId.IsekaiChef => ("Cocinero nivel 10", "Cook level 10"),
            TitleId.OfficialCosplayer => ("Sastre nivel 10", "Tailor level 10"),
            TitleId.SawItInAVideo => ("Tasador nivel 10", "Appraiser level 10"),
            TitleId.Multiclass => ("Cuatro oficios en nivel 5", "Four trades at level 5"),
            TitleId.DiamondHands => ("Minero nivel 10", "Miner level 10"),
            TitleId.FirstTheWood => ("Leñador nivel 10", "Woodcutter level 10"),
            TitleId.OneMoreFish => ("Pescador nivel 10", "Fisher level 10"),
            TitleId.SlimeGrinder => ("Vence 100 slimes", "Defeat 100 slimes"),
            TitleId.BoneBreaker => ("Vence 10 esqueletos", "Defeat 10 skeletons"),
            TitleId.BrainIntact => ("Vence 10 zombis", "Defeat 10 zombies"),
            TitleId.GhostUnfriended => ("Vence 10 espectros", "Defeat 10 specters"),
            TitleId.BearHug => ("Vence 5 osos", "Defeat 5 bears"),
            TitleId.RabbitTerror => ("Caza 10 conejos", "Hunt 10 rabbits"),
            TitleId.PlusFiveOrNothing => ("Lleva un arma con el temple máximo", "Wield a weapon at its best temper"),
            TitleId.PapersInOrder => ("Compra todas las licencias", "Buy every licence"),
            TitleId.EndOfTheMonth => ("Desde el día 5, quédate con menos de 100 cobres en la caja", "From day 5 on, be down to under 100 copper in the coffers"),
            TitleId.NoGrass => ("Llega al día 30", "Reach day 30"),
            TitleId.OneMoreRun => ("Completa 25 mazmorras", "Clear 25 dungeons"),
            TitleId.Landlord => ("Que haya 10 casas o locales en el pueblo", "Have 10 homes or shops in town"),
            TitleId.ServerAdmin => ("Reúne 20 aventureros", "Gather 20 adventurers"),
            TitleId.IDelegate => ("Contrata al ayudante de la taberna", "Hire the tavern waiter"),
            TitleId.LevelCapForNow => ($"Llega al nivel {BossXp.MaxLevel}", $"Reach level {BossXp.MaxLevel}"),
            TitleId.PowerOfFriendship => ("Hazte amigo de 5 aventureros", "Befriend 5 adventurers"),
            _ => ("", ""),
        };

        static int Kills(Guild g, Species s) => g.Bestiary.Get(s)?.Kills ?? 0;

        static int TradesAt(Guild g, int level)
        {
            int n = 0;
            foreach (MainJob job in Enum.GetValues(typeof(MainJob))) if (g.PlayerMainJobLevel(job) >= level) n++;
            return n;
        }

        static int Friends(Guild g)
        {
            int n = 0;
            foreach (var a in g.Adventurers) if (g.RelationWithPlayer(a) >= Guild.FriendAffinity) n++;
            return n;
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
            Check(TitleId.TinAlchemist, g.PlayerMainJobLevel(MainJob.Alchemist) >= 10);
            Check(TitleId.AnvilRhythm, g.PlayerMainJobLevel(MainJob.Blacksmith) >= 10);
            Check(TitleId.IsekaiChef, g.PlayerMainJobLevel(MainJob.Cook) >= 10);
            Check(TitleId.OfficialCosplayer, g.PlayerMainJobLevel(MainJob.Tailor) >= 10);
            Check(TitleId.SawItInAVideo, g.PlayerMainJobLevel(MainJob.Appraiser) >= 10);
            Check(TitleId.Multiclass, TradesAt(g, 5) >= 4);
            Check(TitleId.DiamondHands, g.PlayerJobLevel(GatherJob.Miner) >= 10);
            Check(TitleId.FirstTheWood, g.PlayerJobLevel(GatherJob.Woodcutter) >= 10);
            Check(TitleId.OneMoreFish, g.PlayerJobLevel(GatherJob.Fisher) >= 10);
            Check(TitleId.SlimeGrinder, Kills(g, Species.Slime) >= 100);
            Check(TitleId.BoneBreaker, Kills(g, Species.Skeleton) >= 10);
            Check(TitleId.BrainIntact, Kills(g, Species.Zombie) >= 10);
            Check(TitleId.GhostUnfriended, Kills(g, Species.Specter) >= 10);
            Check(TitleId.BearHug, Kills(g, Species.Bear) >= 5);
            Check(TitleId.RabbitTerror, Kills(g, Species.Rabbit) >= 10);
            Check(TitleId.PlusFiveOrNothing, (g.PlayerGear?.MainHand?.Weapon?.History?.TemperLevel ?? 0) >= WeaponHistoryRules.MaxTemperLevel);
            Check(TitleId.PapersInOrder, g.UnlockedLicenses.Count >= GuildLicenseCatalog.All.Count);
            Check(TitleId.EndOfTheMonth, g.Day >= 5 && g.Copper < 100);
            Check(TitleId.NoGrass, g.Day >= 30);
            Check(TitleId.OneMoreRun, g.DungeonsCompleted >= 25);
            Check(TitleId.Landlord, g.Homes.Count(h => h.Finished || h.IsShop && !h.Building) >= 10); // not the bare plots
            Check(TitleId.ServerAdmin, g.Adventurers.Count >= 20);
            Check(TitleId.IDelegate, g.TavernWaiter);
            Check(TitleId.LevelCapForNow, (g.PlayerStats?.Level ?? 1) >= BossXp.MaxLevel);
            Check(TitleId.PowerOfFriendship, Friends(g) >= 5);
            return newly;
        }
    }
}

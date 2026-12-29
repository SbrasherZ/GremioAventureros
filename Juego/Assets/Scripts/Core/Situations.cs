using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What a talk may be about only while it is true (Conversation.situacion). Comma-separated and all must hold; "no:" before one
    // means it must not, "otro:" reads it of the listener. "rasgo:coward" (a trait id) and "reino:Ascuria" (a KingdomId) take a value.
    public static class Situations
    {
        public const int LowTill = 100, FullTill = 2000; // copper: an empty-looking till, a comfortable one
        public const int PoorPurse = 25, FullPurse = 300; // copper an adventurer carries
        static readonly int FirstChoiceLevel = SkillTuning.UnlockLevels[1], UltimateLevel = SkillTuning.UnlockLevels[4];
        public const string NotPrefix = "no:", ListenerPrefix = "otro:", TraitPrefix = "rasgo:", KingdomPrefix = "reino:";

        /// <summary>A house to sleep in: a bare plot or one still going up is not a home yet.</summary>
        public static bool HasHouse(Guild g, Adventurer a) => g?.HomeOf(a) is Home h && h.Stage >= HomeStage.Cottage;

        static bool HasMemory(Adventurer a, params MemoryKind[] kinds) =>
            a.Memories != null && a.Memories.Entries.Any(m => m.HeardFrom == null && kinds.Contains(m.Kind));

        static bool Wears(Adventurer a, Func<GearItem, bool> which) => a.Armour.Any(p => p != null && which(p));

        static bool Wields(Adventurer a, params WeaponFamily[] families) => a.MainHand != null && families.Contains(a.MainHand.Family);

        // The women's leather sets, as HeavyArmour.LeatherPiece draws them.
        static bool LeatherSet(Adventurer a, Rarity rarity) =>
            a.Gender == Gender.Female && Wears(a, p => p.Weight == Armour.Leather && p.Rarity == rarity);

        static readonly Dictionary<string, Func<Guild, Adventurer, bool>> OfPerson = new Dictionary<string, Func<Guild, Adventurer, bool>>
        {
            ["apodo"] = (g, a) => a.ViewerId == null && !string.IsNullOrEmpty(a.Alias),
            ["apreton"] = (g, a) => a.ViewerId == null && a.Met,
            ["confianza"] = (g, a) => a.RealNameKnown,
            ["enojado"] = (g, a) => Guild.IsAngryAtBoss(a),
            ["viewer"] = (g, a) => Guild.IsChatViewer(a),
            ["casa"] = HasHouse,
            ["pareja"] = (g, a) => g.PartnerOf(a) != null,
            ["pan"] = (g, a) => a.Bread > 0,
            ["cocinero"] = (g, a) => a.MainJobLevel(MainJob.Cook) > 0,
            ["pociones"] = (g, a) => a.Potions > 0,
            ["mochila"] = (g, a) => a.BigPack,
            ["armado"] = (g, a) => a.MainHand != null && a.MainHand.Family != WeaponFamily.Gauntlets, // it hangs in its sheath
            ["arco"] = (g, a) => Wields(a, WeaponFamily.Bow),
            ["ballesta"] = (g, a) => Wields(a, WeaponFamily.Crossbow, WeaponFamily.RepeatingCrossbow),
            ["dagas"] = (g, a) => Wields(a, WeaponFamily.Dagger),
            ["escudoEnMano"] = (g, a) => a.OffHand != null && a.OffHand.Family == WeaponFamily.Shield,
            ["armadura"] = (g, a) => Wears(a, p => true),
            ["uniforme"] = (g, a) => !Wears(a, p => true),
            ["placas"] = (g, a) => Wears(a, p => p.Weight == Armour.Plate),
            ["malla"] = (g, a) => Wears(a, p => p.Weight == Armour.Mail),
            ["cuero"] = (g, a) => Wears(a, p => p.Weight == Armour.Leather),
            ["tela"] = (g, a) => Wears(a, p => p.Weight == Armour.Cloth),
            ["zarza"] = (g, a) => LeatherSet(a, Rarity.Rare),
            ["halcon"] = (g, a) => LeatherSet(a, Rarity.Uncommon),
            ["sombrero"] = (g, a) => Wears(a, p => p.Slot == GearSlot.Head && p.Weight == Armour.Cloth),
            ["novato"] = (g, a) => a.Level < FirstChoiceLevel,
            ["eligio"] = (g, a) => a.Level >= FirstChoiceLevel,
            ["definitiva"] = (g, a) => a.Level >= UltimateLevel,
            ["tope"] = (g, a) => a.Level >= BossXp.MaxLevel,
            ["herido"] = (g, a) => g.IsInjured(a),
            ["salidas"] = (g, a) => HasMemory(a, MemoryKind.MissionWon, MemoryKind.MissionLost, MemoryKind.OutingWithBoss),
            ["salioConJefe"] = (g, a) => HasMemory(a, MemoryKind.OutingWithBoss),
            ["casiMuere"] = (g, a) => HasMemory(a, MemoryKind.NearDeath),
            ["sinPlata"] = (g, a) => a.Copper < PoorPurse,
            ["conPlata"] = (g, a) => a.Copper >= FullPurse,
        };

        static readonly Dictionary<string, Func<Guild, bool>> OfGuild = new Dictionary<string, Func<Guild, bool>>
        {
            ["jefe"] = g => !g.AdventurerMode,
            ["jugador"] = g => g.AdventurerMode,
            ["escudo"] = g => g.Crest != null,
            ["puertaCerrada"] = g => g.HallDoorClosed,
            ["tiendaArmaduras"] = g => g.CrownArmourPack,
            ["armaduraEnVenta"] = g => g.ArmourSaleList.Count > 0,
            ["cajaBaja"] = g => g.Copper < LowTill,
            ["cajaLlena"] = g => g.Copper >= FullTill,
            ["deuda"] = g => g.Debt > 0,
            ["sueldo"] = g => !g.AdventurerMode && g.Day >= 2,
            ["recepcionista"] = g => g.ReceptionistHired,
            ["mercader"] = g => g.Kingdom != KingdomId.None && g.IsMerchantHereToday,
            ["hayCocinero"] = g => g.Adventurers.Exists(a => a != null && a.ViewerId == null && a.MainJobLevel(MainJob.Cook) > 0),
            ["hayViewers"] = g => g.Adventurers.Exists(Guild.IsChatViewer),
            ["hayTope"] = g => g.Adventurers.Exists(a => a != null && a.Level >= BossXp.MaxLevel),
            ["noche"] = g => g.IsNight,
            ["lunaRoja"] = g => g.BloodMoonToday,
            ["despejado"] = g => g.WeatherToday != null && g.Weather == Weather.Clear,
            ["nublado"] = g => g.WeatherToday != null && (g.Weather == Weather.Cloudy || g.Weather == Weather.DarkClouds),
            ["lluvia"] = g => g.WeatherToday != null && g.Weather == Weather.Rain,
            ["tormenta"] = g => g.WeatherToday != null && g.Weather == Weather.Storm,
            ["primavera"] = g => g.Season == Season.Spring,
            ["verano"] = g => g.Season == Season.Summer,
            ["otono"] = g => g.Season == Season.Autumn,
            ["invierno"] = g => g.Season == Season.Winter,
        };

        // Every condition in the text has a known name (and value).
        public static bool Known(string situation) => Parts(situation).All(part =>
        {
            part = Strip(part, NotPrefix, out _);
            part = Strip(part, ListenerPrefix, out bool listener);
            if (part.StartsWith(KingdomPrefix, StringComparison.Ordinal))
                return !listener && Enum.TryParse(part.Substring(KingdomPrefix.Length), out KingdomId k) && k != KingdomId.None;
            return part.StartsWith(TraitPrefix, StringComparison.Ordinal) ? part.Length > TraitPrefix.Length
                : OfPerson.ContainsKey(part) || (!listener && OfGuild.ContainsKey(part));
        });

        public static bool Hold(string situation, Guild g, Adventurer speaker, Adventurer listener) =>
            g != null && Parts(situation).All(part =>
            {
                part = Strip(part, NotPrefix, out bool not);
                part = Strip(part, ListenerPrefix, out bool ofListener);
                var who = ofListener ? listener : speaker;
                if (part == "pareja" && who != null && g.PartnerOf(who) is Adventurer partner && (partner == speaker || partner == listener)) return false; // these talks speak of the partner to somebody else
                bool holds;
                if (part.StartsWith(KingdomPrefix, StringComparison.Ordinal)) holds = g.Kingdom.ToString() == part.Substring(KingdomPrefix.Length);
                else if (OfGuild.TryGetValue(part, out var ofGuild)) holds = ofGuild(g);
                else if (who == null) return false;
                else if (part.StartsWith(TraitPrefix, StringComparison.Ordinal)) holds = who.Traits != null && who.Traits.Contains(part.Substring(TraitPrefix.Length));
                else if (OfPerson.TryGetValue(part, out var ofPerson)) holds = ofPerson(g, who);
                else return false;
                return holds != not;
            });

        static IEnumerable<string> Parts(string situation) => (situation ?? "").Split(',').Select(p => p.Trim());

        static string Strip(string part, string prefix, out bool had)
        {
            had = part.StartsWith(prefix, StringComparison.Ordinal);
            return had ? part.Substring(prefix.Length) : part;
        }

        public static string KingdomWord(KingdomId k) =>
            k == KingdomId.None ? "este reino" : k == KingdomId.Ondar ? "Ondar" : Kingdoms.Of(k).Name;
    }
}

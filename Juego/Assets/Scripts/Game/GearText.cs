using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

public enum PassiveTier { Low, Good, Great }

// Spanish player-facing labels, colours and stat lines for the Boss's personal equipment.
public static class GearText
{
    const int PassiveLowMaxRoll = 5;
    const int PassiveGoodMaxRoll = 8;

    const float MythicShimmerSpeed = 1.6f;
    const float MythicShimmerCyanSpeed = 1.05f;
    const float MythicVioletBlueBlend = 0.55f;
    const float MythicCyanBlend = 0.35f;

    static readonly Color GarmentNeutralColor = new Color(0.82f, 0.82f, 0.85f);
    static readonly Color PassiveLowColor = Color.white;
    static readonly Color PassiveGoodColor = new Color(0.35f, 0.95f, 0.45f, 1f);
    static readonly Color PassiveGreatColor = new Color(0.78f, 0.62f, 1f, 1f);
    static readonly Color MythicVioletBlueTint = new Color(0.42f, 0.36f, 1f, 1f);
    static readonly Color MythicCyanTint = new Color(0.32f, 0.90f, 1f, 1f);

    // Indexed by [GearSlot, Armour] in order: Cloth, Leather, Mail, Plate.
    static readonly string[,] ArmourBaseNames =
    {
        { "Sombrero", "Gorro de cuero", "Almófar", "Yelmo" },                       // Head
        { "Túnica", "Jubón de cuero", "Cota de malla", "Peto" },                   // Chest
        { "Guantes de tela", "Guantes de cuero", "Mitones de malla", "Manoplas" }, // Hands
        { "Pantalón de tela", "Calzas de cuero", "Calzas de malla", "Musleras" },  // Legs
        { "Zapatillas", "Botas de cuero", "Botas de malla", "Escarpes" },          // Feet
    };

    static readonly string[,] ArmourBaseNamesEn =
    {
        { "Mage Hat", "Leather Hood", "Mail Coif", "Helm" },                           // Head
        { "Tunic", "Leather Jerkin", "Chainmail Hauberk", "Chestplate" },              // Chest
        { "Cloth Gloves", "Leather Gloves", "Mail Mitts", "Gauntlets" },               // Hands
        { "Cloth Trousers", "Leather Breeches", "Mail Chausses", "Plate Cuisses" },    // Legs
        { "Cloth Slippers", "Leather Boots", "Mail Boots", "Sabatons" },               // Feet
    };

    // Gender and number of the names above, by the same indices: m, f, and in capitals when plural.
    static readonly string[] ArmourNameForms = { "mmmm", "fmfm", "MMMF", "mFFF", "FFFM" };

    const string DressName = "Vestido"; // GearItem.IsDress: a cloth Chest in one with its skirt
    static char Form(GearItem piece) => piece.IsDress ? 'm' : ArmourNameForms[(int)piece.Slot][(int)piece.Weight];
    static string Pronoun(char form) => form switch { 'f' => "la", 'M' => "los", 'F' => "las", _ => "lo" };
    public static string ArmourPronoun(GearItem piece) => Pronoun(Form(piece));

    // What a customer asks for, in general: "un peto", "unas botas de cuero".
    public static string WantedArmour(GearSlot slot, Armour weight)
    {
        if (Loc.IsEnglish)
        {
            string name = ArmourBaseNamesEn[(int)slot, (int)weight].ToLowerInvariant();
            return (slot is GearSlot.Hands or GearSlot.Legs or GearSlot.Feet ? "" : StartsWithVowel(name) ? "an " : "a ") + name;
        }
        string article = ArmourNameForms[(int)slot][(int)weight] switch { 'f' => "una", 'M' => "unos", 'F' => "unas", _ => "un" };
        return $"{article} {ArmourBaseNames[(int)slot, (int)weight].ToLowerInvariant()}";
    }

    // "un peto de hierro (Común)", "una túnica (Común)", "unas botas de cuero (Raro)".
    public static string ArmourPhrase(GearItem piece)
    {
        string name = Name(piece), rarity = $"({DisplayText.Of(piece.Rarity)})";
        if (Loc.IsEnglish)
        {
            string lower = $"{char.ToLowerInvariant(name[0])}{name.Substring(1)}";
            bool plural = Form(piece) is 'M' or 'F' && !piece.IsDress;
            string prefix = plural ? "" : (StartsWithVowel(lower) ? "an " : "a ");
            return prefix + lower + (name.EndsWith(rarity) ? "" : " " + rarity);
        }
        string article = Form(piece) switch { 'f' => "una", 'M' => "unos", 'F' => "unas", _ => "un" };
        return $"{article} {char.ToLower(name[0])}{name.Substring(1)}" + (name.EndsWith(rarity) ? "" : " " + rarity);
    }

    static bool StartsWithVowel(string s) => !string.IsNullOrEmpty(s) && "aeiouAEIOU".IndexOf(s[0]) >= 0;

    // What an adventurer did with what it came back with, without its name: "encontró un peto de hierro (Común) y se lo puso".
    public static string FoundPhrase(Adventurer a, GearItem piece)
    {
        if (Loc.IsEnglish)
            return $"found {ArmourPhrase(piece)} and " + (a.Armour[(int)piece.Slot] == piece ? "equipped it" : "stashed it to sell");
        string it = ArmourPronoun(piece);
        return $"encontró {ArmourPhrase(piece)} y " + (a.Armour[(int)piece.Slot] == piece ? $"se {it} puso" : $"{it} dejó para vender");
    }

    public static string FoundPhrase(Adventurer a, Weapon w)
    {
        if (Loc.IsEnglish)
        {
            string wName = DisplayText.WeaponName(w);
            bool held = a.MainHand == w || a.OffHand == w;
            return $"found {wName} ({DisplayText.Of(w.Rarity)}) and " + (held ? "equipped it" : "stashed it to sell");
        }
        string it = Pronoun(DisplayText.WeaponForm(w));
        return $"encontró {DisplayText.WeaponName(w)} ({DisplayText.Of(w.Rarity)}) y {it} " + (a.MainHand == w || a.OffHand == w ? "equipó" : "dejó para vender");
    }

    static readonly string[] WeightNames = { "Ligera", "Ligera", "Media", "Pesada" };
    static readonly string[] WeightNamesEn = { "Light", "Light", "Medium", "Heavy" };
    static readonly string[] SlotNames = { "Cabeza", "Torso", "Manos", "Piernas", "Pies", "Medias", "Guantes" };
    static readonly string[] SlotNamesEn = { "Head", "Chest", "Hands", "Legs", "Feet", "Stockings", "Gloves" };
    static readonly string[] HandednessNames = { "Una mano", "Dos manos", "Mano secundaria" };
    static readonly string[] HandednessNamesEn = { "One-handed", "Two-handed", "Off-hand" };

    public static string WeightName(Armour w)
    {
        int i = (int)w;
        var arr = Loc.IsEnglish ? WeightNamesEn : WeightNames;
        return i >= 0 && i < arr.Length ? arr[i] : "";
    }

    public static string SlotName(GearSlot s)
    {
        int i = (int)s;
        var arr = Loc.IsEnglish ? SlotNamesEn : SlotNames;
        return i >= 0 && i < arr.Length ? arr[i] : "";
    }

    public static string Name(GearItem item) => Name(item, null);

    public static string Name(GearItem item, Guild guild)
    {
        if (item == null) return "";
        switch (item.Kind)
        {
            case GearKind.Weapon:
                return item.Weapon != null ? DisplayText.WeaponName(item.Weapon) : "";
            case GearKind.Armour:
            {
                int slot = Mathf.Clamp((int)item.Slot, 0, ArmourBaseNames.GetLength(0) - 1);
                int weight = Mathf.Clamp((int)item.Weight, 0, ArmourBaseNames.GetLength(1) - 1);
                if (Loc.IsEnglish)
                {
                    string baseNameEn = item.IsDress ? "Robed Dress" : ArmourBaseNamesEn[slot, weight];
                    if (item.Weight >= Armour.Mail)
                        return $"{DisplayText.MetalOf(item.Rarity)} {baseNameEn}";
                    return $"{baseNameEn} ({DisplayText.Of(item.Rarity)})";
                }
                string baseName = item.IsDress ? DressName : ArmourBaseNames[slot, weight];
                if (item.Weight >= Armour.Mail)
                    return $"{baseName} de {DisplayText.MetalOf(item.Rarity).ToLowerInvariant()}";
                return $"{baseName} ({DisplayText.Of(item.Rarity)})";
            }
            case GearKind.Garment:
                if (item.Slot == GearSlot.Stockings) return StockingGear.Name(item.Style);
                if (item.Slot == GearSlot.Gloves) return GloveGear.Name(item.Style);
                return item.Tint != 0 ? GarmentStyles.PatternName(item.Slot, item.Style) : GarmentStyles.Name(item.Slot, item.Style);
            case GearKind.Resource:
                return ResourceText.Name(guild, item);
            default:
                return "";
        }
    }

    public static Color RarityColor(GearItem item)
    {
        if (item == null || item.Kind == GearKind.Garment) return GarmentNeutralColor;
        var palette = WeaponModel.RarityColor;
        int i = Mathf.Clamp((int)item.Rarity, 0, palette.Length - 1);
        return palette[i];
    }

    // Frame and tooltip border colour: static rarity colour for everything up to Legendary, and a slow galactic shimmer for Mythic.
    public static Color OutlineColor(GearItem item)
    {
        if (item == null || item.Kind == GearKind.Garment) return GarmentNeutralColor;
        Color baseColor = RarityColor(item);
        if (item.Rarity != Rarity.Mythic) return baseColor;

        float t = Time.unscaledTime;
        float violetWave = 0.5f + 0.5f * Mathf.Sin(t * MythicShimmerSpeed);
        float cyanWave = 0.5f + 0.5f * Mathf.Sin(t * MythicShimmerCyanSpeed + Mathf.PI * 0.5f);
        Color blended = Color.Lerp(baseColor, MythicVioletBlueTint, violetWave * MythicVioletBlueBlend);
        blended = Color.Lerp(blended, MythicCyanTint, cyanWave * MythicCyanBlend);
        blended.a = 1f;
        return blended;
    }

    public static string RarityLine(GearItem item)
    {
        if (item == null) return "";
        switch (item.Kind)
        {
            case GearKind.Weapon:
            case GearKind.Armour:
                return $"{DisplayText.Of(item.Rarity)} · {DisplayText.MetalOf(item.Rarity)}";
            case GearKind.Garment:
                return DisplayText.Of(item.Rarity);
            case GearKind.Resource:
                return ResourceText.RarityLine(item);
            default:
                return "";
        }
    }

    public static string TypeLine(GearItem item)
    {
        if (item == null) return "";
        switch (item.Kind)
        {
            case GearKind.Weapon:
                if (item.Weapon == null) return "";
                return $"{DisplayText.Of(item.Weapon.Family)} · {HandednessName(item.Weapon.Hands)}";
            case GearKind.Armour:
                return Loc.IsEnglish
                    ? $"{WeightName(item.Weight)} Armour · {SlotName(item.Slot)}" + (item.IsDress ? " & Legs" : "")
                    : $"Armadura {WeightName(item.Weight)} · {SlotName(item.Slot)}" + (item.IsDress ? $" y {SlotName(GearSlot.Legs).ToLowerInvariant()}" : "");
            case GearKind.Garment:
                return Loc.IsEnglish ? $"Civilian · {SlotName(item.Slot)}" : $"Ropa civil · {SlotName(item.Slot)}";
            case GearKind.Resource:
                return ResourceText.RarityLine(item);
            default:
                return "";
        }
    }

    public static string BaseStatLine(GearItem item)
    {
        if (item == null) return "";
        switch (item.Kind)
        {
            case GearKind.Weapon:
                return item.Weapon != null ? $"{Loc.T("Daño", "Damage")} {WeaponHistoryRules.EffectiveDamage(item.Weapon)}" : "";
            case GearKind.Armour:
                return Loc.IsEnglish
                    ? $"Phys. Defence {item.PhysicalDefence:0.0}  ·  Mag. Defence {item.MagicalDefence:0.0}  ·  Weight {item.Kg:0.0} kg"
                    : $"Defensa física {item.PhysicalDefence:0.0}  ·  Defensa mágica {item.MagicalDefence:0.0}  ·  Peso {item.Kg:0.0} kg";
            default:
                return "";
        }
    }

    public static IEnumerable<string> StatLines(GearItem item)
    {
        if (item == null) yield break;
        switch (item.Kind)
        {
            case GearKind.Weapon:
            case GearKind.Armour:
            {
                string line = BaseStatLine(item);
                if (!string.IsNullOrEmpty(line)) yield return line;
                if (MakerLine(item) is string maker && maker != "") yield return maker;
                break;
            }
            case GearKind.Garment:
                yield return Loc.T("Sin bonificaciones", "No stat bonuses");
                break;
        }
    }

    // Armour somebody made: who. Empty when it was found or comes from the Crown.
    public static string MakerLine(GearItem item)
    {
        if (string.IsNullOrEmpty(item?.Maker)) return "";
        return Loc.IsEnglish ? $"Crafted by {item.Maker}" : SpanishText.Polish($"La hizo {item.Maker}");
    }

    public const string HiddenMagicText = "Efectos mágicos sin identificar (hace falta tasarla)";
    public static string HiddenMagicLabel => Loc.T(HiddenMagicText, "Unidentified magic (needs appraisal)");

    public static List<(string text, PassiveTier tier)> WeaponMagicLines(Weapon w)
    {
        var lines = new List<(string text, PassiveTier tier)>();
        if (w == null) return lines;
        if (Weapon.HasHiddenMagic(w)) lines.Add((HiddenMagicLabel, PassiveTier.Low));
        else AddMagic(w, lines);
        if (w.History != null) // what the smith and the fights added is in plain sight
        {
            if (w.History.TemperLevel > 0)
                lines.Add((Loc.T($"Temple +{w.History.TemperLevel} (+{w.History.TemperLevel * 6}% daño)", $"Temper +{w.History.TemperLevel} (+{w.History.TemperLevel * 6}% dmg)"), PassiveTier.Good));
            if (w.History.EnchantmentElement != Element.None)
                lines.Add((Loc.T($"Encantamiento: {DisplayText.Of(w.History.EnchantmentElement)}", $"Enchant: {DisplayText.Of(w.History.EnchantmentElement)}"), PassiveTier.Great));
            string ep = WeaponHistoryRules.Epithet(w, Loc.IsEnglish);
            if (!string.IsNullOrEmpty(ep))
                lines.Add((ep, PassiveTier.Great));
            if (w.History.Kills > 0)
                lines.Add((Loc.T($"Bajas registradas: {w.History.Kills} (Jefes: {w.History.BossKills})", $"Kills recorded: {w.History.Kills} (Bosses: {w.History.BossKills})"), PassiveTier.Low));
        }
        return lines;
    }

    static void AddMagic(Weapon w, List<(string text, PassiveTier tier)> lines)
    {
        int scale = (int)w.Rarity + 1;
        foreach (var (type, value) in w.Effects)
        {
            if (type < 0 || type >= WeaponGenerator.EffectCount) continue;
            int roll = scale > 0 ? value / scale : value;
            PassiveTier tier = roll <= PassiveLowMaxRoll
                ? PassiveTier.Low
                : roll <= PassiveGoodMaxRoll ? PassiveTier.Good : PassiveTier.Great;
            lines.Add(($"+{value} % {DisplayText.Effect(type)}", tier));
        }
        if (w.Passive is int passive && passive >= 0 && passive < WeaponGenerator.PassiveCount)
            lines.Add(($"{Loc.T("Pasiva", "Passive")}: {DisplayText.Passive(passive)}", PassiveTier.Great));
        if (w.Active is int active && active >= 0 && active < WeaponGenerator.ActiveCount)
            lines.Add(($"{Loc.T("Activa", "Active")}: {DisplayText.Active(active)}", PassiveTier.Great));
    }

    public static List<(string text, PassiveTier tier)> PassiveLines(GearItem item)
    {
        if (item != null && item.Kind == GearKind.Weapon)
            return WeaponMagicLines(item.Weapon);
        // shortcut: armour passives do not exist yet
        return new List<(string text, PassiveTier tier)>();
    }

    public static Color PassiveColor(PassiveTier tier) => tier switch
    {
        PassiveTier.Good => PassiveGoodColor,
        PassiveTier.Great => PassiveGreatColor,
        _ => PassiveLowColor,
    };

    public static int SocketCount(GearItem item)
    {
        // shortcut: items have no socket data yet; plug the real count here
        return 0;
    }

    static string HandednessName(Handedness h)
    {
        int i = (int)h;
        var arr = Loc.IsEnglish ? HandednessNamesEn : HandednessNames;
        return i >= 0 && i < arr.Length ? arr[i] : "";
    }
}

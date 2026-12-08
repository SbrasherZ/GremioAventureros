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

    // Gender and number of the names above, by the same indices: m, f, and in capitals when plural.
    static readonly string[] ArmourNameForms = { "mmmm", "fmfm", "MMMF", "mFFF", "FFFM" };

    const string DressName = "Vestido"; // GearItem.IsDress: a cloth Chest in one with its skirt
    static char Form(GearItem piece) => piece.IsDress ? 'm' : ArmourNameForms[(int)piece.Slot][(int)piece.Weight];
    static string Pronoun(char form) => form switch { 'f' => "la", 'M' => "los", 'F' => "las", _ => "lo" };
    public static string ArmourPronoun(GearItem piece) => Pronoun(Form(piece));

    // "un peto de hierro (Común)", "una túnica (Común)", "unas botas de cuero (Raro)".
    public static string ArmourPhrase(GearItem piece)
    {
        string name = Name(piece), rarity = $"({DisplayText.Of(piece.Rarity)})";
        string article = Form(piece) switch { 'f' => "una", 'M' => "unos", 'F' => "unas", _ => "un" };
        return $"{article} {char.ToLower(name[0])}{name.Substring(1)}" + (name.EndsWith(rarity) ? "" : " " + rarity);
    }

    // What an adventurer did with what it came back with, without its name: "encontró un peto de hierro (Común) y se lo puso".
    public static string FoundPhrase(Adventurer a, GearItem piece)
    {
        string it = ArmourPronoun(piece);
        return $"encontró {ArmourPhrase(piece)} y " + (a.Armour[(int)piece.Slot] == piece ? $"se {it} puso" : $"{it} dejó para vender");
    }

    public static string FoundPhrase(Adventurer a, Weapon w)
    {
        string it = Pronoun(DisplayText.WeaponForm(w));
        return $"encontró {DisplayText.WeaponName(w)} ({DisplayText.Of(w.Rarity)}) y {it} " + (a.MainHand == w || a.OffHand == w ? "equipó" : "dejó para vender");
    }

    static readonly string[] WeightNames = { "Ligera", "Ligera", "Media", "Pesada" };
    static readonly string[] SlotNames = { "Cabeza", "Torso", "Manos", "Piernas", "Pies", "Medias", "Guantes" };
    static readonly string[] HandednessNames = { "Una mano", "Dos manos", "Mano secundaria" };

    public static string WeightName(Armour w)
    {
        int i = (int)w;
        return i >= 0 && i < WeightNames.Length ? WeightNames[i] : "";
    }

    public static string SlotName(GearSlot s)
    {
        int i = (int)s;
        return i >= 0 && i < SlotNames.Length ? SlotNames[i] : "";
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
                string baseName = item.IsDress ? DressName : ArmourBaseNames[slot, weight];
                if (item.Weight >= Armour.Mail)
                    return $"{baseName} de {DisplayText.MetalOf(item.Rarity).ToLowerInvariant()}";
                return $"{baseName} ({DisplayText.Of(item.Rarity)})";
            }
            case GearKind.Garment:
                if (item.Slot == GearSlot.Stockings) return StockingGear.Name(item.Style);
                if (item.Slot == GearSlot.Gloves) return GloveGear.Name(item.Style);
                return GarmentStyles.Name(item.Slot, item.Style);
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
                return $"Armadura {WeightName(item.Weight)} · {SlotName(item.Slot)}" + (item.IsDress ? $" y {SlotName(GearSlot.Legs).ToLowerInvariant()}" : "");
            case GearKind.Garment:
                return $"Ropa civil · {SlotName(item.Slot)}";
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
                return item.Weapon != null ? $"Daño {item.Weapon.Damage}" : "";
            case GearKind.Armour:
                return $"Defensa física {item.PhysicalDefence:0.0}  ·  Defensa mágica {item.MagicalDefence:0.0}  ·  Peso {item.Kg:0.0} kg";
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
                yield return "Sin bonificaciones";
                break;
        }
    }

    // Armour somebody made: who. Empty when it was found or comes from the Crown.
    public static string MakerLine(GearItem item) =>
        string.IsNullOrEmpty(item?.Maker) ? "" : SpanishText.Polish($"La hizo {item.Maker}");

    public const string HiddenMagicText = "Efectos mágicos sin identificar (hace falta tasarla)";

    public static List<(string text, PassiveTier tier)> WeaponMagicLines(Weapon w)
    {
        var lines = new List<(string text, PassiveTier tier)>();
        if (w == null) return lines;
        if (Weapon.HasHiddenMagic(w))
        {
            lines.Add((HiddenMagicText, PassiveTier.Low));
            return lines;
        }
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
            lines.Add(($"Pasiva: {DisplayText.Passive(passive)}", PassiveTier.Great));
        if (w.Active is int active && active >= 0 && active < WeaponGenerator.ActiveCount)
            lines.Add(($"Activa: {DisplayText.Active(active)}", PassiveTier.Great));
        return lines;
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
        return i >= 0 && i < HandednessNames.Length ? HandednessNames[i] : "";
    }
}

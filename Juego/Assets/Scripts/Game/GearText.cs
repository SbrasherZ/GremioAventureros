using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Spanish player-facing labels, colours and stat lines for the Boss's personal equipment.
public static class GearText
{
    static readonly Color GarmentNeutralColor = new Color(0.82f, 0.82f, 0.85f);

    // Indexed by [GearSlot, Armour] in order: Cloth, Leather, Plate.
    static readonly string[,] ArmourBaseNames =
    {
        { "Capucha", "Gorro de cuero", "Yelmo" },                 // Head
        { "Túnica", "Jubón de cuero", "Peto" },                   // Chest
        { "Guantes de tela", "Guantes de cuero", "Manoplas" },    // Hands
        { "Pantalón de tela", "Calzas de cuero", "Musleras" },    // Legs
        { "Zapatillas", "Botas de cuero", "Escarpes" },           // Feet
    };

    static readonly string[] WeightNames = { "Ligera", "Media", "Pesada" };
    static readonly string[] SlotNames = { "Cabeza", "Torso", "Manos", "Piernas", "Pies" };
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

    public static string Name(GearItem item)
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
                string baseName = ArmourBaseNames[slot, weight];
                if (item.Weight == Armour.Plate)
                    return $"{baseName} de {DisplayText.MetalOf(item.Rarity).ToLowerInvariant()}";
                return $"{baseName} ({DisplayText.Of(item.Rarity)})";
            }
            case GearKind.Garment:
                return GarmentStyles.Name(item.Slot, item.Style);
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

    public static string TypeLine(GearItem item)
    {
        if (item == null) return "";
        switch (item.Kind)
        {
            case GearKind.Weapon:
                if (item.Weapon == null) return "";
                return $"{DisplayText.Of(item.Weapon.Family)} · {HandednessName(item.Weapon.Hands)}";
            case GearKind.Armour:
                return $"Armadura {WeightName(item.Weight)} · {SlotName(item.Slot)}";
            case GearKind.Garment:
                return $"Ropa · {SlotName(item.Slot)}";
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
                if (item.Weapon != null)
                    yield return $"Daño {item.Weapon.Damage}";
                break;
            case GearKind.Armour:
                yield return $"Defensa física {item.PhysicalDefence:0.0} · mágica {item.MagicalDefence:0.0}";
                break;
            case GearKind.Garment:
                yield return "Sin bonificaciones";
                break;
        }
    }

    static string HandednessName(Handedness h)
    {
        int i = (int)h;
        return i >= 0 && i < HandednessNames.Length ? HandednessNames[i] : "";
    }
}

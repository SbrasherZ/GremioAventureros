using AdventurersGuild.Core;
using UnityEngine;

// Turns the Boss's worn gloves (a GearItem in the Gloves civil slot) into the GloveLook HumanBody paints.
// The item holds the catalog type and the crafter's seven colours; the catalog fixes everything else (reach, pattern, parts).
public static class GloveGear
{
    static (string Name, GloveLook Look) Entry(int type) =>
        GloveCatalog.All[Mathf.Clamp(type, 0, GloveCatalog.All.Length - 1)];

    public static string Name(int type) => Entry(type).Name;

    // A pair of the catalog type in the catalog's own colours (what a crafter starts from; test gear uses it).
    public static GearItem FromCatalog(int type)
    {
        var look = Entry(type).Look;
        return GearItem.OfGloves(type, StockingGear.Pack(look.Color), StockingGear.Pack(look.Color2), StockingGear.Pack(look.BandColor),
            StockingGear.Pack(look.CuffColor), StockingGear.Pack(look.TrimColor), StockingGear.Pack(look.MetalColor), StockingGear.Pack(look.LeatherColor));
    }

    // The look of a worn pair; sides is BossGear.GloveSides (the numbers of StockingSides).
    public static GloveLook LookOf(GearItem item, int sides)
    {
        var look = Entry(item.Style).Look;
        if (item.Tint != 0) look.Color = StockingGear.Unpack(item.Tint); // alpha 0 would switch the glove off: a corrupt pair keeps the catalog colour
        look.Color2 = StockingGear.Unpack(item.Tint2);
        look.BandColor = StockingGear.Unpack(item.BandTint);
        look.CuffColor = StockingGear.Unpack(item.CuffTint);
        look.TrimColor = StockingGear.Unpack(item.TrimTint);
        look.MetalColor = StockingGear.Unpack(item.MetalTint);
        look.LeatherColor = StockingGear.Unpack(item.LeatherTint);
        look.Sides = System.Enum.IsDefined(typeof(StockingSides), sides) ? (StockingSides)sides : StockingSides.Both;
        return look;
    }
}

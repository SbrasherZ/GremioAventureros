using AdventurersGuild.Core;
using UnityEngine;

// Turns the Boss's worn stockings (a GearItem in the Stockings civil slot) into the StockingLook HumanBody paints.
// The item holds the catalog type and the crafter's colours; the catalog fixes everything else (pattern, band, density).
public static class StockingGear
{
    const float ByteMax = 255f;

    static (string Name, StockingLook Look) Entry(int type) =>
        StockingCatalog.All[Mathf.Clamp(type, 0, StockingCatalog.All.Length - 1)];

    public static uint Pack(Color c)
    {
        uint Byte(float v) => (uint)Mathf.Clamp(Mathf.RoundToInt(v * ByteMax), 0, 255);
        return (Byte(c.r) << 24) | (Byte(c.g) << 16) | (Byte(c.b) << 8) | Byte(c.a);
    }

    public static Color Unpack(uint packed) => new Color(
        ((packed >> 24) & 0xFF) / ByteMax, ((packed >> 16) & 0xFF) / ByteMax, ((packed >> 8) & 0xFF) / ByteMax, (packed & 0xFF) / ByteMax);

    public static string Name(int type) => Entry(type).Name;

    // A pair of the catalog type in the catalog's own colours (what a crafter starts from; test gear uses it).
    public static GearItem FromCatalog(int type)
    {
        var look = Entry(type).Look;
        return GearItem.OfStockings(type, Pack(look.Color), Pack(look.Color2), Pack(look.BandColor), Pack(look.BowColor));
    }

    // The look of a worn pair; sides is BossGear.StockingSides (the numbers of StockingSides).
    public static StockingLook LookOf(GearItem item, int sides)
    {
        var look = Entry(item.Style).Look;
        if (item.Tint != 0) look.Color = Unpack(item.Tint); // 0 would switch the stocking off: a corrupt pair keeps the catalog colour
        look.Color2 = Unpack(item.Tint2);
        look.BandColor = Unpack(item.BandTint);
        look.BowColor = Unpack(item.BowTint);
        look.Sides = System.Enum.IsDefined(typeof(StockingSides), sides) ? (StockingSides)sides : StockingSides.Both;
        return look;
    }
}

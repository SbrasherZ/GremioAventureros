using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // What each decoration is made of, so the Boss can pay for it with the guild's stock instead of copper (author, 2026-12-07:
    // «que valga dinero, pero comprarlo con opción de materiales también… dales una lógica»; «bajar los materiales»).
    // Rule: a unit is worth what the guild pays its adventurers for it (half the Crown's price: oak plank 10, stone 7.5,
    // iron 7, wool 3.5, flax 2.5), and the bill adds up to about the copper price, so building from stock beats selling it.
    // Pieces missing here (magic or living: mana lamp, planted tree, realm orb; the beast skull, a trophy) are copper only.
    // Keys are FurnitureType names, like AmbienceRules.
    public static class FurnitureMaterials
    {
        const string Wood = Guild.WoodId, Stone = Guild.StoneId, Iron = "mineral_hierro", Wool = "lana", Flax = "lino";

        static readonly Dictionary<string, (string Id, int Units)[]> Bills = new Dictionary<string, (string, int)[]>
        {
            // Indoors.
            ["Chair"] = new[] { (Wood, 1) },
            ["Bench"] = new[] { (Wood, 2) },
            ["Barrel"] = new[] { (Wood, 1), (Iron, 1) },
            ["Crate"] = new[] { (Wood, 1) },
            ["Bookcase"] = new[] { (Wood, 4) },
            ["WeaponRack"] = new[] { (Wood, 3), (Iron, 1) },
            ["StorageRack"] = new[] { (Wood, 12) },
            ["StoreWeaponRack"] = new[] { (Wood, 7), (Iron, 4) },
            ["StoreArmourStand"] = new[] { (Wood, 4) },
            ["Banner"] = new[] { (Flax, 10) },
            ["Rug"] = new[] { (Wool, 7) },
            ["Torch"] = new[] { (Wood, 1), (Iron, 1) },
            ["Chandelier"] = new[] { (Iron, 8) },
            ["Hearth"] = new[] { (Stone, 16) },
            // Office.
            ["VisitorChair"] = new[] { (Wood, 2) },
            ["ContractCabinet"] = new[] { (Wood, 5) },
            ["MapTable"] = new[] { (Wood, 10), (Flax, 6) },
            ["TrophyCase"] = new[] { (Wood, 10), (Iron, 3) },
            ["TreasureChest"] = new[] { (Wood, 6), (Iron, 4) },
            ["Hourglass"] = new[] { (Wood, 4), (Stone, 4) },
            ["LiquorTable"] = new[] { (Wood, 4) },
            ["BossPortrait"] = new[] { (Wood, 4), (Flax, 4) },
            // Outdoors: wooden and stone versions are separate pieces.
            ["PlazaBench"] = new[] { (Wood, 2) },
            ["StoneBench"] = new[] { (Stone, 4) },
            ["FlowerPot"] = new[] { (Stone, 1) },
            ["FlowerPots"] = new[] { (Stone, 3) },
            ["Planter"] = new[] { (Wood, 2) },
            ["StonePlanter"] = new[] { (Stone, 3) },
            ["StreetLamp"] = new[] { (Iron, 3) },
            ["BannerLamp"] = new[] { (Iron, 5), (Flax, 4) },
            ["Fountain"] = new[] { (Stone, 20) },
            ["GuildStatue"] = new[] { (Stone, 33) },
            ["EntranceArch"] = new[] { (Stone, 30), (Wood, 8) },
            ["SmallWell"] = new[] { (Stone, 8), (Wood, 2) },
        };

        static readonly (string, int)[] None = new (string, int)[0];

        // The materials a piece costs; empty when it can only be bought with copper.
        public static IReadOnlyList<(string Id, int Units)> Of(string piece) =>
            piece != null && Bills.TryGetValue(piece, out var bill) ? bill : None;

        public static bool CanPay(Guild guild, string piece)
        {
            var bill = Of(piece);
            if (bill.Count == 0) return false;
            foreach (var (id, units) in bill)
                if (!guild.Stock.TryGetValue(id, out int had) || had < units) return false;
            return true;
        }

        // Takes the whole bill from the guild's stock, or nothing if any part is short.
        public static bool Pay(Guild guild, string piece)
        {
            if (!CanPay(guild, piece)) return false;
            foreach (var (id, units) in Of(piece)) guild.TakeStock(id, units);
            return true;
        }
    }
}

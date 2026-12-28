using AdventurersGuild.Core;

namespace AdventurersGuild.Core.Tests
{
    // Goods on the counter for the tests that sell them, whatever the slots.
    static class ShopTestGoods
    {
        public static Guild WithShelves(this Guild g, params string[] ids)
        {
            foreach (var id in ids)
            {
                g.Listings[id] = 0;
                g.ShelfUnits[id] = ShopTuning.SlotUnits;
            }
            return g;
        }

        // Six of each kind of the Crown's pieces on sale.
        public static Guild WithCrownArmour(this Guild g)
        {
            for (int i = 0; i < 6; i++)
                foreach (var piece in Guild.CrownPackPieces())
                    g.ArmourSaleList.Add(new ArmourOffer { Piece = piece, Price = g.SuggestedArmourPrice(piece) });
            return g;
        }
    }
}

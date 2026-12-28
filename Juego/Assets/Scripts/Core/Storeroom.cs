using System;

namespace AdventurersGuild.Core
{
    // How much the storeroom keeps: the bare room, plus what the Boss puts in it. Taking a piece away never loses goods, it only
    // stops more from coming in until there is room again (author, 2026-12-26).
    public static class StoreroomTuning
    {
        public const int ShelfUnits = 100, RackWeapons = 10, StandPieces = 5; // what one of each adds
        public const int ShelfPlaces = 12;                                    // products one shelf shows
        public static readonly int[] PileSteps = { 1, 5, 15, 40 };            // units from which a product shows its next bigger pile

        // 0 none, 1 to 4.
        public static int PileOf(int units)
        {
            int pile = 0;
            foreach (int step in PileSteps) if (units >= step) pile++;
            return pile;
        }
    }

    public partial class Guild
    {
        public const int BaseStockCapacity = 150, BaseWeaponCapacity = 40, BaseArmourCapacity = 40; // the bare room
        // The furniture standing in the guild; set by Game from the placed pieces, which the save already keeps.
        public int StorageShelves, WeaponStands, ArmourStands;
        public int StockCapacity => BaseStockCapacity + StorageShelves * StoreroomTuning.ShelfUnits;
        public int WeaponStorageCapacity => BaseWeaponCapacity + WeaponStands * StoreroomTuning.RackWeapons;
        public int ArmourStorageCapacity => BaseArmourCapacity + ArmourStands * StoreroomTuning.StandPieces;
    }
}

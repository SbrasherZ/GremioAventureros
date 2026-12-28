using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The storeroom's furniture kept in step with the guild's goods, and how much it adds to the storeroom (Core/Storeroom.cs).
public partial class GuildBootstrap
{
    const float StoreroomEvery = 0.4f; // seconds between two looks at the stock
    float nextStoreroomLook;

    static bool IsStoreFurniture(FurnitureType t) => t is FurnitureType.StorageRack or FurnitureType.StoreWeaponRack or FurnitureType.StoreArmourStand;

    IEnumerable<GameObject> PlacedOf(FurnitureType type)
    {
        for (int i = 0; i < placed.Count; i++)
            if (placed[i].piece && Catalog[placed[i].entry].model == type) yield return placed[i].piece;
    }

    // Before anything is stored: after loading, placing or taking away a piece.
    void CountStoreFurniture()
    {
        guild.StorageShelves = PlacedOf(FurnitureType.StorageRack).Count();
        guild.WeaponStands = PlacedOf(FurnitureType.StoreWeaponRack).Count();
        guild.ArmourStands = PlacedOf(FurnitureType.StoreArmourStand).Count();
        nextStoreroomLook = 0f;
    }

    void UpdateStoreroom()
    {
        if (guild == null || Time.unscaledTime < nextStoreroomLook) return;
        nextStoreroomLook = Time.unscaledTime + StoreroomEvery;
        foreach (var vault in PlacedOf(FurnitureType.TreasuryVault))
            if (vault.TryGetComponent<TreasuryVaultVisual>(out var tv)) tv.SetCopper(guild.Copper);

        if (guild.StorageShelves > 0)
        {
            var products = guild.Stock.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key, System.StringComparer.Ordinal)
                .Select(kv => (kv.Key, kv.Value, Capital(ResourceText.Name(guild, kv.Key, plural: true) ?? kv.Key))).ToList();
            int from = 0;
            foreach (var piece in PlacedOf(FurnitureType.StorageRack))
            {
                piece.GetComponent<StoreShelf>().Show(products.Skip(from).Take(StoreroomTuning.ShelfPlaces).ToList());
                from += StoreroomTuning.ShelfPlaces;
            }
        }
        if (guild.WeaponStands > 0)
        {
            var weapons = guild.Storage.Where(w => w != null && w != heldPiece?.Weapon).ToList();
            int from = 0;
            foreach (var piece in PlacedOf(FurnitureType.StoreWeaponRack))
            {
                piece.GetComponent<StoreWeaponRack>().Show(weapons.Skip(from).Take(StoreroomTuning.RackWeapons).ToList());
                from += StoreroomTuning.RackWeapons;
            }
        }
        if (guild.ArmourStands > 0)
        {
            var outfits = StoreArmourStand.Outfits(guild.ArmourStorage.Where(p => p != heldPiece), guild.ArmourStands);
            int i = 0;
            foreach (var piece in PlacedOf(FurnitureType.StoreArmourStand))
            {
                var stand = piece.GetComponent<StoreArmourStand>();
                var outfit = outfits[i++];
                if (stand.Shows(outfit)) continue;
                stand.Show(outfit); // dressing a figure takes a while: one stand per look
                break;
            }
        }
    }

    // The storeroom's list that the furniture in front is for; the shelves' and the bare room's is the resources.
    StorageTab NearStorageTab()
    {
        var pos = player.transform.position;
        var best = StorageTab.Resources;
        float bestSq = StorageReach * StorageReach;
        for (int i = 0; i < placed.Count; i++)
        {
            var type = Catalog[placed[i].entry].model;
            if (!placed[i].piece || !IsStoreFurniture(type)) continue;
            var d = placed[i].piece.transform.position - pos;
            float sq = d.x * d.x + d.z * d.z;
            if (sq >= bestSq) continue;
            bestSq = sq;
            best = type == FurnitureType.StoreWeaponRack ? StorageTab.Weapons : type == FurnitureType.StoreArmourStand ? StorageTab.Armour : StorageTab.Resources;
        }
        return best;
    }
}

using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The Boss fights in the arena with the equipment from their inventory: weapons in hand, armour weight, defence of the worn pieces.
public class ArenaBossGearTests : ArenaFixture
{
    [UnityTest]
    public IEnumerator TheBossFightsWithTheirOwnEquipment()
    {
        var gear = new BossGear();
        gear.Backpack[0] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Mace, 7, null, Rarity.Rare));
        gear.Backpack[1] = GearItem.OfArmour(GearSlot.Chest, AdventurersGuild.Core.Armour.Plate, Rarity.Rare, 1);
        gear.Backpack[2] = GearItem.OfArmour(GearSlot.Head, AdventurersGuild.Core.Armour.Plate, Rarity.Rare, 2);
        Assert.IsTrue(gear.Equip(0));
        Assert.IsTrue(gear.Equip(1));
        Assert.IsTrue(gear.Equip(2));
        var mace = gear.MainHand.Weapon;
        var stats = new StatBlock();
        for (int i = 0; i < 6; i++) stats.Spend(Stat.Constitution);
        ArenaBootstrap.BossGear = gear;
        ArenaBootstrap.BossStats = stats;
        try
        {
            Assert.IsTrue(Arena.SelectBossLoadout());
            yield return null;
            Assert.AreEqual(7, Player.Stats[Stat.Constitution], "the Boss's own stats are used");
            Assert.AreSame(gear.MainHand.Weapon, Player.Loadout.Main, "the weapon in the Boss's hand is the one used");
            Assert.AreEqual(AdventurersGuild.Core.Armour.Plate, Player.Loadout.Armour, "two heavy pieces make the set heavy");
            Assert.AreEqual(gear.PhysicalDefence, Player.Sheet.Total(HiddenStat.PhysicalDefence), 0.001f, "only the worn pieces count, not a whole set");
            Assert.AreEqual(gear.MagicalDefence, Player.Sheet.Total(HiddenStat.MagicalDefence), 0.001f);
            Assert.Less(gear.PhysicalDefence, DefenceRules.Defence(AdventurersGuild.Core.Armour.Plate, 3, false), "two pieces give less than a full set");

            Assert.IsTrue(gear.UnequipHand(false));
            Assert.IsFalse(Arena.SelectBossLoadout(), "an empty main hand changes nothing");
            Assert.AreSame(mace, Player.Loadout.Main, "the previous loadout stays");
        }
        finally { ArenaBootstrap.BossGear = null; ArenaBootstrap.BossStats = null; }
    }
}

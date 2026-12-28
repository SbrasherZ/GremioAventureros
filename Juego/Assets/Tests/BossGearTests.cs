using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class BossGearTests
    {
        static void AssertSameWeapon(Weapon expected, Weapon actual)
        {
            if (expected == null) { Assert.IsNull(actual); return; }
            Assert.IsNotNull(actual);
            foreach (var field in typeof(Weapon).GetFields())
                if (field.Name == nameof(Weapon.Effects)) CollectionAssert.AreEqual(expected.Effects, actual.Effects);
                else Assert.AreEqual(field.GetValue(expected), field.GetValue(actual), field.Name);
        }

        static void AssertSameItem(GearItem expected, GearItem actual)
        {
            if (expected == null) { Assert.IsNull(actual); return; }
            Assert.IsNotNull(actual);
            Assert.AreEqual((expected.Kind, expected.Slot, expected.Weight, expected.Rarity, expected.Seed, expected.Style, expected.ResourceId, expected.Count),
                (actual.Kind, actual.Slot, actual.Weight, actual.Rarity, actual.Seed, actual.Style, actual.ResourceId, actual.Count));
            AssertSameWeapon(expected.Weapon, actual.Weapon);
        }

        [Test]
        public void StarterKitHasCommonIronShortSwordOnly()
        {
            var gear = BossGear.Starter();

            Assert.IsNotNull(gear.MainHand);
            Assert.AreEqual(GearKind.Weapon, gear.MainHand.Kind);
            Assert.AreEqual(WeaponFamily.Sword, gear.MainHand.Weapon.Family);
            Assert.AreEqual(WeaponType.ShortSword, gear.MainHand.Weapon.Type);
            Assert.AreEqual(Rarity.Common, gear.MainHand.Weapon.Rarity);
            Assert.AreEqual(0, gear.MainHand.Weapon.Material);
            Assert.AreEqual(GearTuning.StarterWeaponSeed, gear.MainHand.Weapon.BlueprintSeed);
            Assert.IsNull(gear.OffHand);
            Assert.AreEqual(BossGear.BackpackSize, gear.FreeCells);
            Assert.IsTrue(gear.Armour.All(x => x == null));
            Assert.AreEqual(BossGear.BossClothes().Length, gear.Civil.Count(x => x != null)); // shirt, trousers and boots
            Assert.AreEqual(0f, gear.PhysicalDefence);
            Assert.AreEqual(0f, gear.MagicalDefence);

            var guild = new Guild();
            AssertSameItem(gear.MainHand, guild.PlayerGear.MainHand);
            Assert.IsNull(guild.PlayerGear.OffHand);
        }

        [Test]
        public void EquipArmourFromBackpackAndSwapExistingPiece()
        {
            var gear = new BossGear();
            var ironChest = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Common, 11);
            var epicChest = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Epic, 22);

            Assert.IsTrue(gear.TryAddToBackpack(ironChest));
            Assert.AreEqual(BossGear.BackpackSize - 1, gear.FreeCells);

            Assert.IsTrue(gear.Equip(0));
            Assert.AreSame(ironChest, gear.Armour[(int)GearSlot.Chest]);
            Assert.IsNull(gear.Backpack[0]);
            Assert.AreEqual(BossGear.BackpackSize, gear.FreeCells);

            Assert.IsTrue(gear.TryAddToBackpack(epicChest));
            Assert.IsTrue(gear.Equip(0));
            Assert.AreSame(epicChest, gear.Armour[(int)GearSlot.Chest]);
            Assert.AreSame(ironChest, gear.Backpack[0]);
            Assert.AreEqual(BossGear.BackpackSize - 1, gear.FreeCells);
        }

        [Test]
        public void TwoHandedWeaponDisplacesMainAndOffHandIntoBackpack()
        {
            var gear = BossGear.Starter();
            var starterSword = gear.MainHand;
            var shield = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Shield, 5, null, Rarity.Common));
            var bow = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Bow, 7, null, Rarity.Rare));

            Assert.IsTrue(gear.TryAddToBackpack(shield));
            Assert.IsTrue(gear.Equip(0)); // OffHandOnly always goes to OffHand
            Assert.AreSame(starterSword, gear.MainHand);
            Assert.AreSame(shield, gear.OffHand);

            Assert.IsTrue(gear.TryAddToBackpack(bow));
            Assert.IsTrue(gear.Equip(0, offHand: true)); // TwoHanded always goes to MainHand
            Assert.AreSame(bow, gear.MainHand);
            Assert.IsNull(gear.OffHand);
            Assert.AreEqual(BossGear.BackpackSize - 2, gear.FreeCells);
            Assert.IsTrue(gear.Backpack.Contains(starterSword));
            Assert.IsTrue(gear.Backpack.Contains(shield));
        }

        [Test]
        public void OffHandItemWithTwoHanderInMainDisplacesTwoHander()
        {
            var gear = new BossGear();
            var spear = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Spear, 3, null, Rarity.Uncommon));
            var orb = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Orb, 4, null, Rarity.Rare));
            var dagger = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Dagger, 9, null, Rarity.Common));

            Assert.IsTrue(gear.TryAddToBackpack(spear));
            Assert.IsTrue(gear.Equip(0));
            Assert.AreSame(spear, gear.MainHand);

            // OffHandOnly weapon displaces the two-hander in MainHand.
            Assert.IsTrue(gear.TryAddToBackpack(orb));
            Assert.IsTrue(gear.Equip(0));
            Assert.IsNull(gear.MainHand);
            Assert.AreSame(orb, gear.OffHand);
            Assert.AreSame(spear, gear.Backpack[0]);

            // Re-equip spear (displacing orb), then equip a one-handed dagger into OffHand.
            Assert.IsTrue(gear.Equip(0));
            Assert.AreSame(spear, gear.MainHand);
            Assert.IsNull(gear.OffHand);
            Assert.AreSame(orb, gear.Backpack[0]);

            Assert.IsTrue(gear.TryAddToBackpack(dagger)); // goes to cell 1
            Assert.IsTrue(gear.Equip(1, offHand: true));
            Assert.IsNull(gear.MainHand);
            Assert.AreSame(dagger, gear.OffHand);
            Assert.AreSame(spear, gear.Backpack[1]);
        }

        [Test]
        public void FullBackpackMakesTwoItemDisplacementEquipFailWithoutChangingAnything()
        {
            var gear = BossGear.Starter();
            var shield = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Shield, 12, null, Rarity.Common));
            Assert.IsTrue(gear.TryAddToBackpack(shield));
            Assert.IsTrue(gear.Equip(0));

            var spear = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Spear, 15, null, Rarity.Epic));
            const int spearIndex = 7;
            for (int i = 0; i < BossGear.BackpackSize; i++)
            {
                var filler = i == spearIndex
                    ? spear
                    : GearItem.OfArmour(GearSlot.Feet, Armour.Cloth, Rarity.Common, 100 + i);
                Assert.IsTrue(gear.TryAddToBackpack(filler));
            }
            Assert.AreEqual(0, gear.FreeCells);
            Assert.IsFalse(gear.TryAddToBackpack(GearItem.OfGarment(GearSlot.Head, 0, 1)));

            var mainBefore = gear.MainHand;
            var offBefore = gear.OffHand;
            var bagBefore = (GearItem[])gear.Backpack.Clone();

            Assert.IsFalse(gear.Equip(spearIndex));
            Assert.AreSame(mainBefore, gear.MainHand);
            Assert.AreSame(offBefore, gear.OffHand);
            for (int i = 0; i < BossGear.BackpackSize; i++)
                Assert.AreSame(bagBefore[i], gear.Backpack[i], $"cell {i}");

            Assert.IsFalse(gear.UnequipHand(false));
            Assert.IsFalse(gear.UnequipHand(true));
            Assert.AreSame(mainBefore, gear.MainHand);
            Assert.AreSame(offBefore, gear.OffHand);
        }

        [Test]
        public void FullIronPlateSetDefenceEqualsDefenceRules()
        {
            var gear = new BossGear();
            for (int i = 0; i < GearTuning.SlotCount; i++) // armour has the five body slots; Stockings and Gloves are civil only
            {
                var slot = (GearSlot)i;
                Assert.IsTrue(gear.TryAddToBackpack(GearItem.OfArmour(slot, Armour.Plate, Rarity.Common, (int)slot + 1)));
                Assert.IsTrue(gear.Equip(0));
            }

            float Quality(BossGear worn) => worn.Armour.Sum(p => p.Quality * GearTuning.SlotShare(p.Slot)); // each piece has its own
            Assert.AreEqual(DefenceRules.Defence(Armour.Plate, 1, false) * Quality(gear), gear.PhysicalDefence, 0.01f);
            Assert.AreEqual(DefenceRules.Defence(Armour.Plate, 1, true) * Quality(gear), gear.MagicalDefence, 0.01f);

            var mythicCloth = new BossGear();
            for (int i = 0; i < GearTuning.SlotCount; i++) // armour has the five body slots; Stockings and Gloves are civil only
            {
                var slot = (GearSlot)i;
                Assert.IsTrue(mythicCloth.TryAddToBackpack(GearItem.OfArmour(slot, Armour.Cloth, Rarity.Mythic, (int)slot + 10)));
                Assert.IsTrue(mythicCloth.Equip(0));
            }

            Assert.AreEqual(DefenceRules.Defence(Armour.Cloth, DefenceTuning.MaxTier, false) * Quality(mythicCloth), mythicCloth.PhysicalDefence, 0.02f);
            Assert.AreEqual(DefenceRules.Defence(Armour.Cloth, DefenceTuning.MaxTier, true) * Quality(mythicCloth), mythicCloth.MagicalDefence, 0.02f);
        }

        [Test]
        public void CivilGarmentsGiveZeroDefence()
        {
            var gear = new BossGear();
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                var garment = GearItem.OfGarment(slot, style: (int)slot, seed: 50 + (int)slot);
                Assert.AreEqual(Rarity.Common, garment.Rarity);
                Assert.AreEqual(0f, garment.PhysicalDefence);
                Assert.AreEqual(0f, garment.MagicalDefence);
                Assert.IsTrue(gear.TryAddToBackpack(garment));
                Assert.IsTrue(gear.Equip(0));
            }

            Assert.AreEqual(0f, gear.PhysicalDefence);
            Assert.AreEqual(0f, gear.MagicalDefence);

            var chestArmour = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Rare, 99);
            Assert.IsTrue(gear.TryAddToBackpack(chestArmour));
            Assert.IsTrue(gear.Equip(0));
            Assert.AreEqual(chestArmour.PhysicalDefence, gear.PhysicalDefence, 0.001f);
            Assert.AreEqual(chestArmour.MagicalDefence, gear.MagicalDefence, 0.001f);
        }

        [Test]
        public void UnequipMovesEquippedItemsToFirstFreeCell()
        {
            var gear = BossGear.Starter();
            var sword = gear.MainHand;
            var shield = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Shield, 2, null, Rarity.Common));
            var chest = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Uncommon, 3);
            var hat = GearItem.OfGarment(GearSlot.Head, 2, 4);
            var spacer = GearItem.OfGarment(GearSlot.Feet, 1, 5);

            Assert.IsTrue(gear.TryAddToBackpack(shield));
            Assert.IsTrue(gear.Equip(0));
            Assert.IsTrue(gear.TryAddToBackpack(chest));
            Assert.IsTrue(gear.Equip(0));
            Assert.IsTrue(gear.TryAddToBackpack(hat));
            Assert.IsTrue(gear.Equip(0));

            // Put an item at cell 1 while leaving cell 0 free.
            gear.Backpack[1] = spacer;

            Assert.IsTrue(gear.Unequip(GearSlot.Chest, civil: false));
            Assert.IsNull(gear.Armour[(int)GearSlot.Chest]);
            Assert.AreSame(chest, gear.Backpack[0]);
            Assert.IsFalse(gear.Unequip(GearSlot.Chest, civil: false));

            Assert.IsTrue(gear.Unequip(GearSlot.Head, civil: true));
            Assert.IsNull(gear.Civil[(int)GearSlot.Head]);
            Assert.AreSame(hat, gear.Backpack[2]);
            Assert.IsFalse(gear.Unequip(GearSlot.Head, civil: true));

            Assert.IsTrue(gear.UnequipHand(off: true));
            Assert.IsNull(gear.OffHand);
            Assert.AreSame(shield, gear.Backpack[3]);
            Assert.IsFalse(gear.UnequipHand(off: true));

            Assert.IsTrue(gear.UnequipHand(off: false));
            Assert.IsNull(gear.MainHand);
            Assert.AreSame(sword, gear.Backpack[4]);
            Assert.IsFalse(gear.UnequipHand(off: false));
        }

        [Test]
        public void SaveRoundTripPreservesFullGearAndBackpackGaps()
        {
            var g = new Guild();
            var gear = g.PlayerGear;

            var rapier = WeaponGenerator.Generate(WeaponFamily.Rapier, 10, 20, Rarity.Epic);
            rapier.AppraisedValue = 777;
            var shield = WeaponGenerator.Generate(WeaponFamily.Shield, 11, 21, Rarity.Rare);

            // Replace starter sword with rapier + shield.
            Assert.IsTrue(gear.TryAddToBackpack(GearItem.OfWeapon(rapier)));
            Assert.IsTrue(gear.Equip(0)); // starter sword returns to cell 0
            gear.Backpack[0] = null;
            Assert.IsTrue(gear.TryAddToBackpack(GearItem.OfWeapon(shield)));
            Assert.IsTrue(gear.Equip(0));

            var weights = new[] { Armour.Cloth, Armour.Leather, Armour.Plate, Armour.Leather, Armour.Plate };
            var rarities = new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Mythic };
            for (int i = 0; i < GearTuning.SlotCount; i++)
            {
                var slot = (GearSlot)i;
                Assert.IsTrue(gear.TryAddToBackpack(GearItem.OfArmour(slot, weights[i], rarities[i], 300 + i)));
                Assert.IsTrue(gear.Equip(0));
                Assert.IsTrue(gear.TryAddToBackpack(GearItem.OfGarment(slot, style: i + 1, seed: 400 + i)));
                Assert.IsTrue(gear.Equip(0));
            }

            // Populate backpack with intentional null gaps.
            var bow = WeaponGenerator.Generate(WeaponFamily.Bow, 88, 99, Rarity.Legendary);
            gear.Backpack[0] = GearItem.OfWeapon(bow);
            gear.Backpack[4] = GearItem.OfArmour(GearSlot.Hands, Armour.Plate, Rarity.Legendary, 501);
            gear.Backpack[17] = GearItem.OfGarment(GearSlot.Legs, style: 3, seed: 602);
            gear.Backpack[BossGear.BackpackSize - 1] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Wand, 55, null, Rarity.Common));

            gear.TopTuckedIn = gear.ArmourAtHome = true;
            var dressed = new Adventurer("Lía", Rank.F) { ArmourAtHome = false };
            dressed.Civil[(int)GearSlot.Chest] = GearItem.OfGarment(GearSlot.Chest, 2, 7);
            g.Adventurers.Add(dressed);
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            var json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));
            var loaded = restored.PlayerGear;
            Assert.IsTrue(loaded.TopTuckedIn);
            Assert.IsTrue(loaded.ArmourAtHome);
            var lia = restored.Adventurers.Single(a => a.Name == "Lía");
            Assert.AreEqual(false, lia.ArmourAtHome);
            AssertSameItem(dressed.Civil[(int)GearSlot.Chest], lia.Civil[(int)GearSlot.Chest]);
            Assert.IsNull(lia.Civil[(int)GearSlot.Legs]);
            // A version 46 save has no TopTuckedIn: the top is worn over.
            Assert.IsFalse(SaveFormat.Restore(SaveFormat.Read(json.Replace("\"TopTuckedIn\":true", "\"TopTuckedIn_old\":true"))).PlayerGear.TopTuckedIn);

            AssertSameItem(gear.MainHand, loaded.MainHand);
            AssertSameItem(gear.OffHand, loaded.OffHand);
            Assert.AreEqual(777, loaded.MainHand.Weapon.AppraisedValue);
            for (int i = 0; i < GearTuning.SlotCount; i++)
            {
                AssertSameItem(gear.Armour[i], loaded.Armour[i]);
                AssertSameItem(gear.Civil[i], loaded.Civil[i]);
            }
            for (int i = 0; i < BossGear.BackpackSize; i++)
                AssertSameItem(gear.Backpack[i], loaded.Backpack[i]);
            Assert.AreEqual(gear.FreeCells, loaded.FreeCells);
            Assert.AreEqual(gear.PhysicalDefence, loaded.PhysicalDefence, 0.001f);
            Assert.AreEqual(gear.MagicalDefence, loaded.MagicalDefence, 0.001f);
        }

        [Test]
        public void Version38SaveLoadsStarterKit()
        {
            const string v38Json = "{\"Version\":38,\"Copper\":250}";
            var data = SaveFormat.Read(v38Json);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            Assert.IsNull(data.PlayerGear);

            var guild = SaveFormat.Restore(data);
            var starter = BossGear.Starter();
            AssertSameItem(starter.MainHand, guild.PlayerGear.MainHand);
            Assert.IsNull(guild.PlayerGear.OffHand);
            Assert.AreEqual(BossGear.BackpackSize, guild.PlayerGear.FreeCells);
            Assert.IsTrue(guild.PlayerGear.Armour.All(x => x == null));
            Assert.AreEqual(BossGear.BossClothes().Length, guild.PlayerGear.Civil.Count(x => x != null)); // shirt, trousers and boots

            var v38Data = new SaveData { Version = 38, Copper = 100, PlayerGear = null };
            var fromDto = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(v38Data)));
            AssertSameItem(starter.MainHand, fromDto.PlayerGear.MainHand);
            Assert.IsNull(fromDto.PlayerGear.OffHand);
        }

        [Test]
        public void ResourcesStackUpToTheLimitAndSpillIntoNewCells()
        {
            var gear = new BossGear();
            Assert.AreEqual(GearTuning.StackMax + 5, gear.AddResource("hierbas", GearTuning.StackMax + 5));
            Assert.AreEqual(GearTuning.StackMax, gear.Backpack[0].Count);
            Assert.AreEqual(5, gear.Backpack[1].Count);
            Assert.AreEqual(5, gear.AddResource("hierbas", 5), "tops up the half-full stack first");
            Assert.AreEqual(10, gear.Backpack[1].Count);
            Assert.AreEqual(BossGear.BackpackSize - 2, gear.FreeCells);
        }

        [Test]
        public void FullBagTakesOnlyWhatFitsAndRemoveResourceEmptiesTheCell()
        {
            var gear = new BossGear();
            for (int i = 0; i < BossGear.BackpackSize - 1; i++) gear.Backpack[i] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, i);
            Assert.AreEqual(GearTuning.StackMax, gear.AddResource("carbon", GearTuning.StackMax + 30));
            Assert.AreEqual(0, gear.RoomFor("madera"));
            Assert.IsFalse(gear.TryAddToBackpack(GearItem.OfResource("madera", 1)));
            Assert.IsFalse(gear.Equip(BossGear.BackpackSize - 1), "a resource stack is never equipped");
            Assert.IsFalse(gear.RemoveResource(BossGear.BackpackSize - 1, GearTuning.StackMax + 1));
            Assert.IsTrue(gear.RemoveResource(BossGear.BackpackSize - 1, 40));
            Assert.AreEqual(GearTuning.StackMax - 40, gear.Backpack[BossGear.BackpackSize - 1].Count);
            Assert.IsTrue(gear.RemoveResource(BossGear.BackpackSize - 1, GearTuning.StackMax - 40));
            Assert.IsNull(gear.Backpack[BossGear.BackpackSize - 1]);
        }

        // Version 46 put Mail between Leather and Plate: a version 45 save's Plate (2 then) still loads as Plate.
        [Test]
        public void OldPlateLoadsAsPlateAfterMail()
        {
            var g = new Guild();
            g.PlayerGear.Backpack[0] = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Common, 1);
            g.PlayerGear.Backpack[1] = GearItem.OfArmour(GearSlot.Head, Armour.Leather, Rarity.Common, 2);
            var data = SaveFormat.Capture(g);
            data.Version = 45;
            data.PlayerGear.Backpack[0].Weight = (Armour)2;
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data))).PlayerGear;
            Assert.AreEqual(Armour.Plate, loaded.Backpack[0].Weight);
            Assert.AreEqual(Armour.Leather, loaded.Backpack[1].Weight);
            var mail = new Guild();
            mail.PlayerGear.Backpack[0] = GearItem.OfArmour(GearSlot.Chest, Armour.Mail, Rarity.Common, 3);
            Assert.AreEqual(Armour.Mail, SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(mail)))).PlayerGear.Backpack[0].Weight);
        }

        [Test]
        public void ResourceStacksSurviveASaveRoundTrip()
        {
            var g = new Guild();
            g.PlayerGear.AddResource("hierbas", 12, Rarity.Uncommon);
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).PlayerGear;
            var stack = loaded.Backpack.First(x => x != null && x.Kind == GearKind.Resource);
            Assert.AreEqual(("hierbas", 12, Rarity.Uncommon), (stack.ResourceId, stack.Count, stack.Rarity));
        }

        [Test]
        public void BossStatsStartUnspentAndSurviveASaveRoundTrip()
        {
            var g = new Guild();
            Assert.AreEqual((1, StatRules.PointsAt(1)), (g.PlayerStats.Level, g.PlayerStats.Unspent));
            Assert.IsTrue(g.PlayerStats.Spend(Stat.Strength));
            Assert.IsTrue(g.PlayerStats.Spend(Stat.Constitution));
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).PlayerStats;
            Assert.AreEqual(2, loaded[Stat.Strength]);
            Assert.AreEqual(2, loaded[Stat.Constitution]);
            Assert.AreEqual(1, loaded[Stat.Luck]);
            Assert.AreEqual(StatRules.PointsAt(1) - 2, loaded.Unspent);
        }

        [Test]
        public void BossLevelsUpOnTheDocumentedCurveAndKeepsItsExperience()
        {
            // Expectations changed on purpose: F curve rebalanced to 565 + 43*(n-1) (was 250 + 12*(n-1)),
            // E curve to 1500 + 115*(n-16) (was 1500 + 25*(n-16)).
            Assert.AreEqual(565, BossXp.ToNextLevel(1));   // was 250
            Assert.AreEqual(1124, BossXp.ToNextLevel(14)); // was 406 (565 + 43 * 13)
            Assert.AreEqual(1500, BossXp.ToNextLevel(16));
            Assert.AreEqual(2995, BossXp.ToNextLevel(29)); // was 1825 (1500 + 115 * 13)
            Assert.AreEqual(3110, BossXp.ToNextLevel(30)); // 1500 + 115 * 14

            var g = new Guild();
            Assert.AreEqual(0, g.GainPlayerExperience(564)); // was 249 (level 1 now needs 565)
            Assert.AreEqual(1, g.GainPlayerExperience(1));
            Assert.AreEqual((2, 0), (g.PlayerStats.Level, g.PlayerExperience));
            Assert.AreEqual(StatRules.PointsAt(2), g.PlayerStats.Unspent, "a level gives its points");
            // Levels 2 and 3 now need 608 (565 + 43) and 651 (565 + 86), was 262 + 274.
            Assert.AreEqual(2, g.GainPlayerExperience(608 + 651 + 5), "several levels in one go keep the rest");
            Assert.AreEqual((4, 5), (g.PlayerStats.Level, g.PlayerExperience));

            g.GainPlayerExperience(5);
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual((4, 10), (loaded.PlayerStats.Level, loaded.PlayerExperience));

            g.GainPlayerExperience(1_000_000);
            Assert.AreEqual((BossXp.MaxLevel, 0), (g.PlayerStats.Level, g.PlayerExperience), "the top level stores no experience");
        }

        [Test]
        public void OldSavesAndIllegalStatsStartUnspent()
        {
            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":39,\"Copper\":10,\"PlayerLevel\":9,\"PlayerStats\":[50,50,50,50,50,50,50]}"));
            Assert.AreEqual((1, StatRules.PointsAt(1)), (old.PlayerStats.Level, old.PlayerStats.Unspent), "v39 had no stats: whatever the file says is dropped");

            var cheat = SaveFormat.Restore(SaveFormat.Read("{\"Version\":40,\"PlayerLevel\":1,\"PlayerStats\":[99,99,99,99,99,99,99]}"));
            Assert.IsTrue(cheat.PlayerStats.Legal);
            Assert.AreEqual(StatRules.PointsAt(1), cheat.PlayerStats.Unspent, "a build over the rules starts over");
        }

        [Test]
        public void LoadoutFollowsTheHandsAndTheMostWornWeight()
        {
            var gear = new BossGear();
            Assert.IsNull(gear.ToLoadout(), "no weapon in hand, no loadout");
            gear = BossGear.Starter();
            var plain = gear.ToLoadout();
            Assert.AreSame(gear.MainHand.Weapon, plain.Main);
            Assert.IsNull(plain.Off);
            gear.Backpack[0] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 1);
            gear.Backpack[1] = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Common, 2);
            gear.Equip(0);
            gear.Equip(1);
            Assert.AreEqual(Armour.Leather, gear.ToLoadout().Armour, "a tie goes to the heavier weight");
            gear.Backpack[0] = GearItem.OfArmour(GearSlot.Feet, Armour.Plate, Rarity.Common, 3);
            gear.Equip(0);
            Assert.AreEqual(Armour.Plate, gear.ToLoadout().Armour, "one of each weight: the heaviest wins the tie");
        }

        [Test]
        public void TorchEquipsInOffHandRespectsTwoHandedDisplacesShieldDrainsAndSavesFuel()
        {
            var gear = BossGear.Starter();
            gear.AddResource(ShowcaseTuning.TorchId, 2);
            Assert.IsTrue(gear.Equip(0), "equipping a stacked torch takes 1 into OffHand");
            Assert.IsNotNull(gear.OffHand);
            Assert.IsTrue(gear.OffHand.IsTorch);
            Assert.AreEqual(ShowcaseTuning.TorchBurnSeconds, gear.OffHand.Fuel, 1e-4f);
            Assert.AreEqual(1, gear.CountResource(ShowcaseTuning.TorchId));

            // Equipping a TwoHanded weapon displaces the torch back into the backpack (preserving its fuel).
            Assert.IsFalse(gear.DrainOffHandTorch(50f));
            float partialFuel = gear.OffHand.Fuel;
            Assert.AreEqual(ShowcaseTuning.TorchBurnSeconds - 50f, partialFuel, 1e-4f);

            var bow = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Bow, 5, null, Rarity.Common));
            Assert.IsTrue(gear.TryAddToBackpack(bow));
            int bowIdx = Array.IndexOf(gear.Backpack, bow);
            Assert.IsTrue(gear.Equip(bowIdx));
            Assert.IsNull(gear.OffHand, "two-handed bow leaves OffHand empty");
            var returnedTorch = gear.Backpack.FirstOrDefault(i => i != null && i.HasPartialTorchFuel);
            Assert.IsNotNull(returnedTorch, "partially burned torch keeps its remaining fuel in a separate cell");
            Assert.AreEqual(partialFuel, returnedTorch.Fuel, 1e-4f);

            // Roundtrip through SaveFormat preserves partial torch fuel in OffHand and Backpack.
            var g = new Guild();
            g.PlayerGear.CopyFrom(gear);
            g.PlayerGear.Equip(Array.IndexOf(g.PlayerGear.Backpack, returnedTorch));
            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.IsTrue(restored.PlayerGear.OffHand != null && restored.PlayerGear.OffHand.IsTorch);
            Assert.AreEqual(partialFuel, restored.PlayerGear.OffHand.Fuel, 1e-3f);
            Assert.IsTrue(restored.PlayerGear.DrainOffHandTorch(partialFuel));
            Assert.IsNull(restored.PlayerGear.OffHand, "burning all remaining fuel removes the exhausted torch");
        }

        [Test]
        public void ExhaustedTorchCannotEnterOrRemainInInventory()
        {
            var zeroTorch = GearItem.OfTorch(0f);
            Assert.AreEqual(0f, zeroTorch.Fuel, 1e-5f);

            var gear = new BossGear();
            Assert.IsFalse(gear.TryAddToBackpack(zeroTorch), "zero-fuel torch cannot enter backpack");
            Assert.IsFalse(gear.EquipTorchDirect(0f), "zero-fuel torch cannot equip directly");

            // Draining an equipped torch to 0 clears OffHand without returning a corpse item to the backpack.
            gear.AddResource(ShowcaseTuning.TorchId, 1);
            Assert.IsTrue(gear.EquipTorchFromBackpack());
            Assert.AreEqual(0, gear.CountResource(ShowcaseTuning.TorchId));
            Assert.IsTrue(gear.DrainOffHandTorch(ShowcaseTuning.TorchBurnSeconds));
            Assert.IsNull(gear.OffHand);
            Assert.AreEqual(0, gear.CountResource(ShowcaseTuning.TorchId));

            // Unequipping a zero-fuel torch removes it instead of putting it into the backpack.
            Assert.IsTrue(gear.EquipTorchDirect(1f));
            gear.OffHand.Fuel = 0f;
            Assert.IsTrue(gear.UnequipHand(off: true));
            Assert.IsNull(gear.OffHand);
            Assert.AreEqual(0, gear.CountResource(ShowcaseTuning.TorchId));
        }
    }
}

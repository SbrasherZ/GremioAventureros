using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The Boss's own pack across an outing: the arena runs on the departing guild's objects, the guild boots again from the save
    // made at departure and takes the Boss's things back from them (Guild.AdoptBossFrom).
    public class OutingPackTests
    {
        const string Ore = "mineral_cobre";

        [Test]
        public void ThePackThatCameBackIsAdoptedWithoutDuplicatingOrLosing()
        {
            var away = new Guild();
            away.PlayerGear.AddResource(NeedsTuning.BreadId, 3);
            string departureSave = SaveFormat.Write(SaveFormat.Capture(away));

            // In the arena: one bread eaten, ore picked up, a stat point spent, the sword put away in the pack.
            Assert.IsTrue(ConsumableRules.Spend(Consumables.Find(NeedsTuning.BreadId), away.PlayerGear));
            Assert.AreEqual(5, away.PlayerGear.AddResource(Ore, 5));
            Assert.IsTrue(away.PlayerStats.Spend(Stat.Strength));
            Assert.IsTrue(away.PlayerGear.UnequipHand());

            var home = SaveFormat.Restore(SaveFormat.Read(departureSave));
            home.AdoptBossFrom(away);
            home.AdoptBossFrom(away); // twice changes nothing: it is a copy, not an addition

            Assert.AreEqual(2, home.PlayerGear.CountResource(NeedsTuning.BreadId), "the bread eaten there is not eaten again");
            Assert.AreEqual(5, home.PlayerGear.CountResource(Ore), "what was picked up is there once");
            Assert.IsNull(home.PlayerGear.MainHand);
            Assert.AreEqual(1, Array.FindAll(home.PlayerGear.Backpack, i => i?.Kind == GearKind.Weapon).Length, "the sword is in the pack, once");
            Assert.AreEqual(away.PlayerStats[Stat.Strength], home.PlayerStats[Stat.Strength]);
            Assert.AreNotSame(away.PlayerStats, home.PlayerStats);

            var again = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(home))));
            Assert.AreEqual(5, again.PlayerGear.CountResource(Ore), "and it is saved");
        }

        [Test]
        public void AMealEatenOnTheOutingCountsOnceAndItsBuffComesBackPartlySpent()
        {
            var away = new Guild { BossHunger = 20, BossThirst = 60 };
            string departureSave = SaveFormat.Write(SaveFormat.Capture(away));
            ConsumableRules.ApplyBossNeeds(Consumables.Find(SurvivalTuning.StewId), away);
            away.BossFoodBuff.Tick(100f);

            var home = SaveFormat.Restore(SaveFormat.Read(departureSave));
            home.AdoptBossFrom(away);
            home.AdoptBossFrom(away);

            Assert.AreEqual(20 + SurvivalTuning.StewHunger, home.BossHunger, 1e-6);
            Assert.AreEqual(60, home.BossThirst, 1e-6);
            Assert.AreEqual(FoodBuffKind.HeartyStew, home.BossFoodBuff.Kind);
            Assert.AreEqual(SurvivalRules.SpecOf(FoodBuffKind.HeartyStew).DurationSeconds - 100f, home.BossFoodBuff.RemainingSeconds, 1e-3f);
        }

        [Test]
        public void CarryHomeFillsThePackAndSendsTheRestToTheStock()
        {
            var g = new Guild();
            for (int i = 1; i < BossGear.BackpackSize; i++) g.PlayerGear.Backpack[i] = GearItem.OfResource("piedra", GearTuning.StackMax);
            Assert.AreEqual(1, g.PlayerGear.FreeCells);

            var result = g.CarryHome(new Dictionary<string, int> { [Ore] = GearTuning.StackMax + 7 });

            Assert.AreEqual(GearTuning.StackMax, g.PlayerGear.CountResource(Ore));
            Assert.AreEqual(GearTuning.StackMax, result.ResourcesToBackpack[Ore]);
            Assert.AreEqual(7, g.Stock[Ore], "what does not fit goes to the guild's store");
            Assert.AreEqual(7, result.ResourcesToStorage[Ore]);
        }

        // The arena's copy of the guild is dropped on the way back: only what travels in the haul arrives.
        [Test]
        public void ChestArmourThatDidNotFitThePackReachesTheArmourStore()
        {
            foreach (bool adventurer in new[] { false, true })
            {
                var g = new Guild();
                if (adventurer) g.Adventurers.Add(new Adventurer("Lena") { ViewerId = Guild.PlayerViewerId });
                Assert.AreEqual(adventurer, g.AdventurerMode);
                int before = g.ArmourStorage.Count;
                var haul = new OutingHaul();
                haul.Armour.Add(GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Rare, 5000));
                Assert.IsFalse(haul.IsEmpty);
                g.ApplyOutingHaul(haul, false);
                Assert.AreEqual(before, g.ArmourStorage.Count, "a lost outing brings nothing");
                g.ApplyOutingHaul(haul, true);
                Assert.AreEqual(before + 1, g.ArmourStorage.Count);
            }
        }

        static void FillPack(Guild g, int freeCells = 0)
        {
            for (int i = 0; i < BossGear.BackpackSize; i++)
                g.PlayerGear.Backpack[i] = i < freeCells ? null : GearItem.OfResource(Guild.StoneId, GearTuning.StackMax);
        }

        [Test]
        public void ASealOrADishIsNeverPaidForWithoutRoomForIt()
        {
            var g = new Guild { Copper = 500 };
            FillPack(g);
            foreach (string id in new[] { CoreRules.PurifierSealId, SurvivalTuning.StewId, NeedsTuning.BreadId })
            {
                Assert.AreEqual(0, g.PayIntoPack(40, id));
                Assert.AreEqual(500, g.Copper, id + ": nothing given, nothing charged");
            }

            FillPack(g, freeCells: 1);
            Assert.AreEqual(1, g.PayIntoPack(40, CoreRules.PurifierSealId));
            Assert.AreEqual((460, 1), (g.Copper, g.PlayerGear.CountResource(CoreRules.PurifierSealId)));
            Assert.AreEqual(0, g.PayIntoPack(461, CoreRules.PurifierSealId), "the till falls short");
            Assert.AreEqual((460, 1), (g.Copper, g.PlayerGear.CountResource(CoreRules.PurifierSealId)));
        }

        [Test]
        public void AMasterworkWithRoomForOneGivesOneAndSaysSo()
        {
            var g = new Guild { Copper = 100 };
            FillPack(g, freeCells: 1);
            g.PlayerGear.AddResource(SurvivalTuning.StewId, GearTuning.StackMax - 1);
            Assert.AreEqual(1, g.PayIntoPack(35, SurvivalTuning.StewId, 2));
            Assert.AreEqual((65, GearTuning.StackMax), (g.Copper, g.PlayerGear.CountResource(SurvivalTuning.StewId)));
        }

        [Test]
        public void WhatTheAltarGivesGoesToTheStoreroomWhenThePackIsFull()
        {
            var g = new Guild();
            FillPack(g);
            g.PackOrStock(Ore, 3);
            Assert.AreEqual((0, 3), (g.PlayerGear.CountResource(Ore), g.Stock[Ore]));

            FillPack(g, freeCells: 1);
            g.PlayerGear.AddResource(Ore, GearTuning.StackMax - 1);
            g.PackOrStock(Ore, 3);
            Assert.AreEqual((GearTuning.StackMax, 5), (g.PlayerGear.CountResource(Ore), g.Stock[Ore]), "one in the pack, two more in the storeroom");
            g.PackOrStock(null, 3);
            g.PackOrStock(Ore, 0);
            Assert.AreEqual(5, g.Stock[Ore]);
        }

        [Test]
        public void ADungeonWonInBossModePaysTheCompanionsTheTillAndTheBossAWageShareAndHisShareOfTheCoins()
        {
            var g = new Guild { Copper = 1000 };
            var a = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var b = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            var m = new Mission("Mazmorra", Rank.F, true, 400);

            var outcome = g.SettleOuting(new Outing(m, new[] { a, b }, 1), true, Array.Empty<Adventurer>(), new Random(5), null, bossInPerson: true);
            var shared = g.ApplyOutingHaul(new OutingHaul { Copper = 90 }, true, new[] { a, b });

            Assert.Greater(outcome.Profit, 0, "the guild keeps its commission");
            Assert.AreEqual(1000 + outcome.Profit, g.Copper, "the contract's money reaches the till");
            Assert.AreEqual(30, shared.PlayerCopper);
            Assert.AreEqual(133, outcome.BossPay, "the Boss in person takes one wage share like a member (400 split in 3)");
            Assert.AreEqual(133 + 30, g.BossCopper, "his wage share and his share of the coins go to his own purse");
            Assert.AreEqual(133 + 30, g.PlayerCopper, "the purse the Tab inventory shows");
        }

        static void Fill(BossGear g)
        {
            for (int i = 0; i < BossGear.BackpackSize; i++) g.Backpack[i] ??= GearItem.OfResource(Guild.StoneId, GearTuning.StackMax);
        }

        // "Comprar" was lit for a torch that could not go in.
        [Test]
        public void AHalfBurntTorchIsNoRoomForAnother()
        {
            var gear = new BossGear();
            gear.Backpack[0] = GearItem.OfTorch(30f);
            Fill(gear);
            Assert.AreEqual(0, gear.RoomFor(ShowcaseTuning.TorchId));
            Assert.AreEqual(0, gear.AddResource(ShowcaseTuning.TorchId, 1));
        }

        [Test]
        public void APotionFitsInTheCellItsReagentsLeave()
        {
            var g = new Guild();
            g.SetBossMainJobLevel(MainJob.Alchemist, 1);
            var r = Guild.MinorPotionRecipe;
            for (int i = 0; i < r.Inputs.Count; i++) g.PlayerGear.Backpack[i] = GearItem.OfResource(r.Inputs[i].resourceId, r.Inputs[i].units);
            Fill(g.PlayerGear);
            Assert.IsNull(g.PotionBrewBlocker(r, false));
            Assert.IsTrue(g.BrewPotion(r, false));
            Assert.AreEqual(1, g.PlayerGear.CountResource(r.ProductId));
        }

        // A dress was announced at +4.8 and gave nothing: the leg piece it takes off was not in the sum.
        [Test]
        public void ADressIsComparedWithAllItTakesOff()
        {
            var gear = new BossGear();
            gear.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, 5);
            var legs = gear.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Common, 5);
            var dress = gear.Backpack[0] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, 5, null, GearTuning.DressStyle);
            Assert.AreSame(legs, gear.TakenOffBy(dress));
            float before = gear.PhysicalDefence;
            float tip = dress.PhysicalDefence - gear.Armour[(int)GearSlot.Chest].PhysicalDefence - gear.TakenOffBy(dress).PhysicalDefence;
            Assert.IsTrue(gear.Equip(0));
            Assert.AreEqual(tip, gear.PhysicalDefence - before, 0.05f);
            Assert.AreSame(dress, gear.TakenOffBy(legs));
            Assert.IsNull(gear.TakenOffBy(GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 5)));
        }

        // Three stars all along and two at the end: the stirs nobody answered were not counted until the dish was done.
        [Test]
        public void TheStarsWhileWorkingEndUpBeingTheOnesItGets()
        {
            var dish = new CookFlameSession(100, false, 1);
            while (!dish.Completed) dish.Tick(0.02f, dish.Heat < dish.TargetCenter, false, 0f);
            Assert.AreEqual(dish.NormalizedScore, dish.ScoreSoFar, 0.01f, "cook");

            var potion = new AlchemistCauldronSession(0, 1, 3);
            Assert.AreEqual(1f, potion.ScoreSoFar, 1e-4f);
            while (!potion.Completed)
            {
                bool pour = potion.Heat >= AlchemistCauldronSession.LeastHeat && potion.Heat >= potion.Target;
                potion.Tick(0.02f, !pour, false, 0f);
                Assert.GreaterOrEqual(potion.ScoreSoFar, potion.NormalizedScore - 1e-4f, "never less than what is already sure");
            }
            Assert.AreEqual(potion.NormalizedScore, potion.ScoreSoFar, 1e-4f, "alchemist");
        }
    }
}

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
    }
}

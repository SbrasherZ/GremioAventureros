using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // Drinking and eating by hand: use time, interruption, the shared potion cooldown, heal over time, the canteen swap,
    // the action bar's item slots and their place in the save.
    public class ConsumableTests
    {
        static ConsumableDef Potion => Consumables.Find(Guild.PotionId);
        static ConsumableDef Bread => Consumables.Find(NeedsTuning.BreadId);
        static ConsumableDef Canteen => Consumables.Find(ShowcaseTuning.FullCanteenId);

        [Test]
        public void EveryConsumableIsARealItemWithItsNumbers()
        {
            var data = NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));
            foreach (var def in Consumables.All)
            {
                Assert.IsNotNull(data.FindResource(def.Id), def.Id);
                Assert.Greater(def.UseSeconds, 0f, def.Id);
                Assert.IsTrue(def.MoveWhileUsing && def.StaggerInterrupts, def.Id);
            }
            Assert.AreEqual(ConsumableTuning.PotionUseSeconds, Potion.UseSeconds);
            Assert.AreEqual(ConsumableTuning.MinorHealthShare, Potion.HealthShare);
            Assert.AreEqual(ConsumableTuning.MinorHealthSeconds, Potion.HealSeconds);
            Assert.AreEqual(ConsumableTuning.BreadUseSeconds, Bread.UseSeconds);
            Assert.AreEqual(NeedsTuning.BreadRestores, Bread.Hunger);
            Assert.AreEqual(ConsumableTuning.CanteenUseSeconds, Canteen.UseSeconds);
            Assert.AreEqual(NeedsTuning.WaterRestores, Canteen.Thirst);
            Assert.AreEqual(ShowcaseTuning.CanteenId, Canteen.LeavesId);
            Assert.IsNull(Consumables.Find("piedra"));
            Assert.IsNull(Consumables.Find(null));
        }

        // Player report (2026-12-28): what is gathered outdoors could not be eaten.
        [Test]
        public void EveryFruitAndVegetableIsASmallMeal()
        {
            foreach (var id in ForestLootTuning.VegetableIds.Concat(new[] { ForestLootTuning.AppleId, ForestLootTuning.MushroomId, ForestLootTuning.BerryId }))
            {
                var def = Consumables.Find(id);
                Assert.IsNotNull(def, id);
                Assert.AreEqual(ConsumableKind.Food, def.Kind, id);
                Assert.Greater(def.Hunger, 0, id);
                Assert.Less(def.Hunger, NeedsTuning.BreadRestores / 2.0, id + ": a snack, far from a loaf");
            }
        }

        [Test]
        public void AUseTakesItsSecondsAndOnlyThenIsDone()
        {
            var use = new ConsumableUse();
            Assert.AreEqual(ConsumableBlock.Unknown, use.Start(null, 3));
            Assert.AreEqual(ConsumableBlock.NoneCarried, use.Start(Potion, 0));
            Assert.AreEqual(ConsumableBlock.None, use.Start(Potion, 1));
            Assert.IsTrue(use.Active);
            Assert.AreEqual(ConsumableBlock.Busy, use.Start(Bread, 1), "one thing at the mouth at a time");

            Assert.IsNull(use.Tick(ConsumableTuning.PotionUseSeconds * 0.5f));
            Assert.AreEqual(0.5f, use.Progress, 1e-4f);
            Assert.AreSame(Potion, use.Tick(ConsumableTuning.PotionUseSeconds * 0.5f + 0.01f));
            Assert.IsFalse(use.Active);
            Assert.AreEqual(0f, use.Progress);
        }

        [Test]
        public void AnInterruptedUseKeepsTheItemAndStartsNoCooldown()
        {
            var gear = new BossGear();
            gear.AddResource(Guild.PotionId, 2);
            var use = new ConsumableUse();
            use.Start(Potion, gear.CountResource(Guild.PotionId));
            use.Tick(ConsumableTuning.PotionUseSeconds * 0.9f);
            Assert.IsTrue(use.Interrupt());
            Assert.IsFalse(use.Interrupt(), "nothing left to cut short");
            Assert.IsNull(use.Tick(1f), "the cut use never finishes");
            Assert.AreEqual(2, gear.CountResource(Guild.PotionId), "only a finished use spends the item");
            Assert.AreEqual(0f, use.PotionCooldownLeft);
            Assert.AreEqual(ConsumableBlock.None, use.Start(Potion, 2), "it can be drunk again at once");
        }

        [Test]
        public void PotionsShareOneCooldownAndFoodDoesNot()
        {
            var use = new ConsumableUse();
            var mana = Consumables.Find(Guild.ManaPotionId);
            var vigor = Consumables.Find(Guild.VigorPotionId);
            use.Start(Potion, 1);
            Assert.AreSame(Potion, use.Tick(ConsumableTuning.PotionUseSeconds));
            Assert.AreEqual(ConsumableTuning.PotionCooldownSeconds, use.PotionCooldownLeft);
            Assert.AreEqual(ConsumableBlock.PotionCooldown, use.CanStart(Potion, 1));
            Assert.AreEqual(ConsumableBlock.PotionCooldown, use.CanStart(mana, 1));
            Assert.AreEqual(ConsumableBlock.PotionCooldown, use.CanStart(vigor, 1));
            Assert.AreEqual(ConsumableBlock.None, use.CanStart(Consumables.Find(Guild.AntidoteId), 1));
            Assert.AreEqual(ConsumableBlock.None, use.CanStart(Bread, 1));
            Assert.AreEqual(ConsumableBlock.None, use.CanStart(Canteen, 1));

            use.Tick(ConsumableTuning.PotionCooldownSeconds - 0.5f);
            Assert.AreEqual(ConsumableBlock.PotionCooldown, use.CanStart(mana, 1));
            use.Tick(0.5f);
            Assert.AreEqual(ConsumableBlock.None, use.CanStart(mana, 1));

            // Bread starts no potion cooldown.
            use.Start(Bread, 1);
            Assert.AreSame(Bread, use.Tick(ConsumableTuning.BreadUseSeconds));
            Assert.AreEqual(0f, use.PotionCooldownLeft);
        }

        [Test]
        public void AMinorPotionHealsItsShareOverItsSeconds()
        {
            const float maxHealth = 200f;
            float total = ConsumableRules.HealthTotal(Potion, maxHealth);
            Assert.AreEqual(maxHealth * ConsumableTuning.MinorHealthShare, total, 1e-4f);

            var heal = new HealOverTime();
            heal.Add(total, Potion.HealSeconds);
            float healed = 0f;
            for (int i = 0; i < 20; i++) healed += heal.Tick(ConsumableTuning.MinorHealthSeconds / 40f); // half the time
            Assert.AreEqual(total * 0.5f, healed, 0.01f, "half the health at half the time");
            for (int i = 0; i < 40; i++) healed += heal.Tick(ConsumableTuning.MinorHealthSeconds / 40f);
            Assert.AreEqual(total, healed, 0.01f, "never more than the potion holds");
            Assert.AreEqual(0f, heal.Left, 1e-4f);
            Assert.AreEqual(0f, heal.Tick(1f));

            // No time: all at once.
            heal.Add(30f, 0f);
            Assert.AreEqual(30f, heal.Tick(0.01f), 1e-4f);
        }

        [Test]
        public void DrinkingACanteenLeavesItEmptyInThePack()
        {
            var gear = new BossGear();
            var storage = new PlayerStorage();
            gear.AddResource(ShowcaseTuning.FullCanteenId, 2);
            Assert.IsTrue(ConsumableRules.Spend(Canteen, gear, storage));
            Assert.AreEqual(1, gear.CountResource(ShowcaseTuning.FullCanteenId));
            Assert.AreEqual(1, gear.CountResource(ShowcaseTuning.CanteenId));

            // A pack with no cell for the empty one: it goes to the personal storage, never lost.
            var full = new BossGear();
            full.AddResource(ShowcaseTuning.FullCanteenId, 2);
            for (int i = 0; i < BossGear.BackpackSize; i++)
                if (full.Backpack[i] == null) full.Backpack[i] = GearItem.OfResource("piedra", GearTuning.StackMax);
            Assert.IsTrue(ConsumableRules.Spend(Canteen, full, storage));
            Assert.AreEqual(0, full.CountResource(ShowcaseTuning.CanteenId));
            Assert.AreEqual(1, storage.Resources[ShowcaseTuning.CanteenId]);

            Assert.IsFalse(ConsumableRules.Spend(Canteen, new BossGear(), storage), "none carried: nothing happens");
            Assert.IsTrue(ConsumableRules.Spend(Potion, WithOne(Guild.PotionId)), "a potion leaves nothing behind");
        }

        static BossGear WithOne(string id)
        {
            var gear = new BossGear();
            gear.AddResource(id, 1);
            return gear;
        }

        [Test]
        public void BreadAndWaterRestoreTheNeedsAndPotionsThePools()
        {
            var a = new Adventurer("Lyra") { Hunger = 30, Thirst = 80 };
            ConsumableRules.ApplyNeeds(Bread, a);
            ConsumableRules.ApplyNeeds(Canteen, a);
            Assert.AreEqual(30 + NeedsTuning.BreadRestores, a.Hunger, 1e-9);
            Assert.AreEqual(NeedsTuning.Full, a.Thirst, 1e-9, "capped at full");
            ConsumableRules.ApplyNeeds(Bread, null); // the Boss has no needs

            var mana = new Vigor(100f);
            var vigor = new Vigor(100f);
            mana.Spend(90f, 0);
            vigor.Spend(90f, 0);
            var statuses = new StatusSet();
            statuses.Apply(Status.Poison);
            statuses.Apply(Status.Burn);

            Assert.AreEqual(100f * PotionRules.ManaShare, ConsumableRules.ApplyPools(Consumables.Find(Guild.ManaPotionId), mana, vigor, statuses), 1e-4f);
            Assert.AreEqual(10f + 100f * PotionRules.ManaShare, mana.Current, 1e-4f);
            Assert.AreEqual(10f, vigor.Current, 1e-4f, "a mana potion leaves the vigor alone");
            Assert.AreEqual(PotionRules.VigorAmount, ConsumableRules.ApplyPools(Consumables.Find(Guild.VigorPotionId), mana, vigor, statuses), 1e-4f);

            var antidote = Consumables.Find(Guild.AntidoteId);
            Assert.AreEqual(1f, ConsumableRules.ApplyPools(antidote, mana, vigor, statuses));
            Assert.IsFalse(statuses.Has(Status.Poison));
            Assert.IsTrue(statuses.Has(Status.Burn), "an antidote cures poison only");
            Assert.AreEqual(0f, ConsumableRules.ApplyPools(antidote, mana, vigor, statuses), "no poison: nothing to cure");
        }

        [Test]
        public void TheBarHoldsConsumablesOnlyAndEachOnce()
        {
            var bar = new QuickBar();
            Assert.IsFalse(bar.Assign(0, "piedra"), "not something to eat or drink");
            Assert.IsFalse(bar.Assign(QuickBar.Size, Guild.PotionId));
            Assert.IsTrue(bar.Assign(0, Guild.PotionId));
            Assert.IsTrue(bar.Assign(1, NeedsTuning.BreadId));
            Assert.IsTrue(bar.Assign(3, Guild.PotionId), "dropped on another slot it moves there");
            CollectionAssert.AreEqual(new[] { null, NeedsTuning.BreadId, null, Guild.PotionId }, bar.ToArray());

            Assert.IsTrue(bar.Swap(1, 3));
            Assert.IsFalse(bar.Swap(1, 1));
            CollectionAssert.AreEqual(new[] { null, Guild.PotionId, null, NeedsTuning.BreadId }, bar.ToArray());
            bar.Clear(1);
            Assert.IsNull(bar[1]);
            Assert.IsNull(bar[-1]);

            // The dedicated key drinks the best health potion carried.
            var gear = new BossGear();
            Assert.IsNull(Consumables.BestHealthPotion(gear.CountResource));
            gear.AddResource(Guild.ManaPotionId, 1);
            Assert.IsNull(Consumables.BestHealthPotion(gear.CountResource), "a mana potion is not a health potion");
            gear.AddResource(Guild.PotionId, 1);
            Assert.AreSame(Potion, Consumables.BestHealthPotion(gear.CountResource));
        }

        [Test]
        public void TheBarIsSavedAndOlderSavesStartWithItEmpty()
        {
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            var g = new Guild();
            g.PlayerGear.AddResource(NeedsTuning.BreadId, 2);
            g.PlayerGear.QuickBar.Assign(1, NeedsTuning.BreadId);
            g.PlayerGear.QuickBar.Assign(3, Guild.PotionId);
            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var r = SaveFormat.Restore(data);
            CollectionAssert.AreEqual(new[] { null, NeedsTuning.BreadId, null, Guild.PotionId }, r.PlayerGear.QuickBar.ToArray());

            // An id the table no longer knows is dropped, the rest stay in their slots.
            data.PlayerGear.QuickBar[1] = "piedra";
            CollectionAssert.AreEqual(new[] { null, null, null, Guild.PotionId }, SaveFormat.Restore(data).PlayerGear.QuickBar.ToArray());

            // 61: no bar in the save (whatever sits in that field is not trusted): empty.
            string v61 = "{\"Version\":61,\"Adventurers\":[{\"Name\":\"Ana\"}],"
                + "\"PlayerGear\":{\"Backpack\":[{\"Kind\":3,\"ResourceId\":\"pan\",\"Count\":2}],\"QuickBar\":[\"pan\"]}}";
            var oldData = SaveFormat.Read(v61);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var old = SaveFormat.Restore(oldData);
            CollectionAssert.AreEqual(new string[QuickBar.Size], old.PlayerGear.QuickBar.ToArray());
            Assert.AreEqual(2, old.PlayerGear.CountResource(NeedsTuning.BreadId));
        }
    }
}

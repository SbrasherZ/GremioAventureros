using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class AdventurerInTownTests
    {
        static Guild Mine(out Adventurer me)
        {
            var g = new Guild { Seed = 5 };
            me = new Adventurer("Yo") { Class = AdventurerClass.Warrior, ViewerId = Guild.PlayerViewerId };
            g.Adventurers.Add(me);
            return g;
        }

        // Adventurer mode: the door asks what the owner feels for a Boss who does not exist, not for the player.
        [TestCase(100, KnockAnswer.Welcome)]
        [TestCase(-100, KnockAnswer.Refused)]
        public void TheDoorKnowsTheAdventurerWhoKnocks(int affinity, KnockAnswer expected)
        {
            var g = Mine(out var me);
            var owner = new Adventurer("Ana") { Class = AdventurerClass.Warrior };
            g.Adventurers.Add(owner);
            g.SetAffinity(me, owner, affinity);
            for (int i = 0; i < 12; i++) // twelve dungeons won side by side, or lost
                owner.Memories.Add(affinity > 0 ? MemoryKind.MissionWon : MemoryKind.MissionLost, me.Name, "la cueva", 1, affinity > 0 ? Feeling.Pride : Feeling.Shame, 3);
            Assert.AreEqual(affinity, g.RelationWithPlayer(owner));
            Assert.AreEqual(expected, DoorKnock.Answer(new Home { Owner = owner }, true, false, DoorKnock.Regard(g, owner), false));
        }

        // F8: the plaque of a rank F adventurer in a rank E guild.
        [Test]
        public void ThePlaqueShowsTheAdventurersOwnRank()
        {
            var g = Mine(out var me);
            g.Earn(5000);
            Assert.AreNotEqual(Rank.F, g.Rank);
            Assert.AreEqual(Rank.F, me.Rank);
            Assert.AreEqual(me.Rank, AdventurerCardBuilder.Build(g, "").Rank);
        }

        // Full bag: the core's shard, his by the summary, goes to the guild's store and not to his own like any other surplus.
        [Test]
        public void TheShardThatDoesNotFitStaysHis()
        {
            var g = Mine(out var me);
            for (int i = 0; i < g.PlayerGear.Backpack.Length; i++)
                g.PlayerGear.Backpack[i] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Katana, i));
            string id = CoreRules.ShardIdForTier(CoreRules.RollTierForRank(Rank.F, new Random(1)));
            g.PackOrStock(id, 1);
            Assert.AreEqual(0, g.Stock.TryGetValue(id, out int n) ? n : 0, "in the guild's store");
            Assert.AreEqual(1, g.PlayerStorage.Resources[id]);
        }

        // Letters for a Boss there is not: the mailbox does not open in this mode.
        [Test]
        public void NobodyWritesToTheBossOfAnAdventurersGuild()
        {
            var g = Mine(out _);
            g.Story = new NarrativeData { Resources = new List<Resource>() };
            foreach (var id in LetterTuning.Requestable) g.Story.Resources.Add(new Resource { Id = id, Price = 5, Unit = id, Units = id });
            var rng = new Random(3);
            for (int d = 0; d < 20; d++) { g.Day = 3 + d; g.RollDailyLetters(rng); }
            Assert.AreEqual(0, g.Letters.Count);
        }

        // Someone of the player's own name fell in the siege: the player is laid up too.
        [Test]
        public void ANamesakeInBedDoesNotStopThePlayer()
        {
            var g = Mine(out var me);
            g.Adventurers.Add(new Adventurer("Yo") { Class = AdventurerClass.Warrior });
            SiegeDefenceRules.LayUp(g, new List<string> { "Yo" });
            Assert.IsFalse(g.IsInjured(me));
        }
    }
}

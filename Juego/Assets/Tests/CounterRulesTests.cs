using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // The one counter with levels (author, 2026-12-27).
    public class CounterRulesTests
    {
        static Guild With(Rank rank, int copper, int wood, int stone)
        {
            var g = new Guild { Rank = rank, Copper = copper };
            if (wood > 0) g.Stock[Guild.WoodId] = wood;
            if (stone > 0) g.Stock[Guild.StoneId] = stone;
            return g;
        }

        [Test]
        public void EachLevelAsksForItsRankItsSilverAndItsMaterialsAndTakesThemOnce()
        {
            Assert.AreEqual(Guild.UpgradeLack.Rank, With(Rank.F, 9000, 100, 50).CounterUpgradeLack());
            Assert.AreEqual(Guild.UpgradeLack.Copper, With(Rank.E, 1999, 40, 0).CounterUpgradeLack());
            Assert.AreEqual(Guild.UpgradeLack.Materials, With(Rank.E, 2000, 39, 0).CounterUpgradeLack());
            var g = With(Rank.E, 2500, 45, 0);
            Assert.IsTrue(g.UpgradeCounter());
            Assert.AreEqual((2, 500, 5), (g.CounterLevel, g.Copper, g.Stock[Guild.WoodId]));
            Assert.IsFalse(g.UpgradeCounter(), "level 3 is for rank C");

            g = With(Rank.C, 10000, 120, 20);
            Assert.IsTrue(g.UpgradeCounter() && g.UpgradeCounter());
            Assert.AreEqual((3, 0), (g.CounterLevel, g.Copper));
            Assert.IsFalse(g.Stock.ContainsKey(Guild.WoodId) || g.Stock.ContainsKey(Guild.StoneId));
            Assert.AreEqual(Guild.UpgradeLack.Maxed, g.CounterUpgradeLack());
        }

        [Test]
        public void OldGuildsKeepTheQueuesOfTheirRankAndLoseTheShopCounterPiece()
        {
            foreach (var (rank, level) in new[] { (Rank.F, 1), (Rank.E, 2), (Rank.D, 2), (Rank.C, 3), (Rank.S, 3) })
            {
                var old = SaveFormat.Capture(new Guild { Rank = rank });
                old.Version = 87;
                old.CounterLevel = 0;
                old.Placements = new List<PlacementData> { new PlacementData { Type = Building.ShopCounter, X = 3, Z = 11 }, new PlacementData { Piece = "Counter", X = -1, Z = 11 } };
                var data = SaveFormat.Read(SaveFormat.Write(old));
                Assert.AreEqual(1, data.Placements.Count);
                Assert.AreEqual("Counter", data.Placements[0].Piece);
                Assert.AreEqual(level, SaveFormat.Restore(data).CounterLevel, $"rank {rank}");
            }
            var now = SaveFormat.Capture(new Guild { Rank = Rank.S, CounterLevel = 2 });
            Assert.AreEqual(2, SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(now))).CounterLevel);
        }

#if UNITY_5_3_OR_NEWER
        [Test]
        public void QueuesStandInFrontOfTheirWindowWhicheverWayTheCounterFaces()
        {
            var (pos, yaw, level) = (GuildHall.Counter, GuildHall.CounterYaw, GuildHall.CounterLevel);
            bool placed = GuildHall.HasCounterPlaced;
            try
            {
                foreach (float turn in new[] { 0f, 90f, 180f, 270f })
                    for (int l = 1; l <= CounterRules.MaxLevel; l++)
                    {
                        GuildHall.SetCounterPlacement(new Vector3(0f, 0f, 5f), turn, l);
                        for (int w = 0; w < l; w++)
                        {
                            var staff = GuildHall.WindowSpot(w);
                            var first = GuildHall.QueueLineSpot(GuildHall.CounterLane(l, w), 0);
                            Assert.AreEqual(GuildHall.CounterStaffZ - GuildHall.CounterFrontZ, Vector3.Distance(staff, first), 0.01f, $"level {l}, turned {turn}, window {w}");
                            Assert.IsFalse(GuildHall.OnShopEnd(first));
                            if (w > 0) Assert.Greater(Vector3.Distance(staff, GuildHall.WindowSpot(w - 1)), 1.5f);
                        }
                        Assert.IsTrue(GuildHall.OnShopEnd(GuildHall.QueueLineSpot(GuildHall.CounterLane(l, l), 0)), $"level {l}, turned {turn}: the shop is the other end");
                    }
            }
            finally
            {
                GuildHall.SetCounterPlacement(pos, yaw, level);
                if (!placed) GuildHall.ClearCounterPlacement();
            }
        }
#endif
    }
}

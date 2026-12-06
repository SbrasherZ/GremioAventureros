using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class CustomErrandTests
    {
        static ErrandLibrary RealLibrary()
        {
            string dir = Directory.Exists("Assets/Resources/Encargos")
                ? "Assets/Resources/Encargos"
                : Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static NarrativeData RealStory()
        {
            string path = File.Exists("Assets/Resources/Narrativa.json")
                ? "Assets/Resources/Narrativa.json"
                : Path.Combine(Application.dataPath, "Resources", "Narrativa.json");
            return NarrativeData.Parse(File.ReadAllText(path));
        }

        static Guild GuildWithData(int copper = 2000, int seed = 101) =>
            new Guild { Copper = copper, Errands = RealLibrary(), Story = RealStory(), Day = 2 }.WithSeed(seed);

        [Test]
        public void CreateCustomErrandTakesRewardPostsOnBoardIsDeterministicAndClampsFields()
        {
            var lib = RealLibrary();
            var g1 = new Guild { Copper = 1000, Errands = lib, Story = RealStory(), Day = 3 };
            var g2 = new Guild { Copper = 1000, Errands = lib, Story = RealStory(), Day = 3 };

            var m1 = g1.CreateCustomErrand("acopio_madera", Rank.F, 120, minParty: 2, itemCount: 45, seedSalt: 7);
            var m2 = g2.CreateCustomErrand("acopio_madera", Rank.F, 120, minParty: 2, itemCount: 45, seedSalt: 7);

            Assert.IsNotNull(m1);
            Assert.IsNotNull(m2);
            Assert.IsTrue(m1.Custom);
            Assert.AreEqual(0, m1.PostedDay);
            Assert.AreEqual(120, m1.Reward);
            Assert.AreEqual(120, m1.Escrow);
            Assert.AreEqual(120, m1.Errand.Reward);
            Assert.AreEqual(880, g1.Copper);
            Assert.AreEqual(2, m1.MinParty);
            Assert.Contains(m1, g1.Board);
            Assert.AreEqual(CustomErrandTuning.MaxItems, m1.Errand.Goals[0].Count, "item count must clamp to MaxItems");

            // Deterministic for equal guild state and inputs.
            Assert.AreEqual(m1.Errand.Title, m2.Errand.Title);
            Assert.AreEqual(m1.Errand.Seed, m2.Errand.Seed);
            Assert.AreEqual(m1.Errand.MapId, m2.Errand.MapId);
            Assert.AreEqual(m1.Errand.Body, m2.Errand.Body);
            Assert.AreEqual(1, g1.CustomErrandCounter);

            // MinPartyOverride clamps to ErrandBoardTuning.MaxPartySize.
            var clampedParty = g1.CreateCustomErrand("acopio_piedra", Rank.F, 100, minParty: 9);
            Assert.IsNotNull(clampedParty);
            Assert.AreEqual(ErrandBoardTuning.MaxPartySize, clampedParty.MinParty);
        }

        [Test]
        public void CreateCustomErrandRefusesInvalidInputsWithoutMutatingState()
        {
            var lib = RealLibrary();
            var g = new Guild { Copper = 500, Errands = lib, Story = RealStory(), Day = 2 };

            // Out-of-range reward for F and E.
            Assert.IsNotNull(g.CustomErrandBlocker("acopio_madera", Rank.F, CustomErrandTuning.MinRewardF - 1));
            Assert.IsNull(g.CreateCustomErrand("acopio_madera", Rank.F, CustomErrandTuning.MinRewardF - 1, 1));
            Assert.IsNotNull(g.CustomErrandBlocker("acopio_madera", Rank.F, CustomErrandTuning.MaxRewardF + 1));
            Assert.IsNull(g.CreateCustomErrand("acopio_madera", Rank.F, CustomErrandTuning.MaxRewardF + 1, 1));

            g.Copper = 2000;
            Assert.IsNotNull(g.CustomErrandBlocker("hierbas_lobos", Rank.E, CustomErrandTuning.MinRewardE - 1));
            Assert.IsNull(g.CreateCustomErrand("hierbas_lobos", Rank.E, CustomErrandTuning.MinRewardE - 1, 1));
            Assert.IsNotNull(g.CustomErrandBlocker("hierbas_lobos", Rank.E, CustomErrandTuning.MaxRewardE + 1));
            Assert.IsNull(g.CreateCustomErrand("hierbas_lobos", Rank.E, CustomErrandTuning.MaxRewardE + 1, 1));

            // Not enough copper.
            g.Copper = 90;
            Assert.IsNotNull(g.CustomErrandBlocker("acopio_madera", Rank.F, 100));
            Assert.IsNull(g.CreateCustomErrand("acopio_madera", Rank.F, 100, 1));

            // Wrong rank or non-customizable rank or night template.
            g.Copper = 5000;
            Assert.IsNotNull(g.CustomErrandBlocker("acopio_madera", Rank.E, 100)); // template F only
            Assert.IsNull(g.CreateCustomErrand("acopio_madera", Rank.E, 100, 1));
            Assert.IsNotNull(g.CustomErrandBlocker("acopio_madera", Rank.D, 100)); // rank D disallowed
            Assert.IsNull(g.CreateCustomErrand("acopio_madera", Rank.D, 100, 1));
            Assert.IsNotNull(g.CustomErrandBlocker("goblins_granero", Rank.F, 100)); // Night template excluded
            Assert.IsNull(g.CreateCustomErrand("goblins_granero", Rank.F, 100, 1));

            Assert.AreEqual(5000, g.Copper);
            Assert.AreEqual(0, g.Board.Count);
            Assert.AreEqual(0, g.CustomErrandCounter);

            // MaxOpenCustom cap.
            for (int i = 0; i < CustomErrandTuning.MaxOpenCustom; i++)
                Assert.IsNotNull(g.CreateCustomErrand("acopio_madera", Rank.F, 100, 1));
            Assert.IsNotNull(g.CustomErrandBlocker("acopio_madera", Rank.F, 100));
            Assert.IsNull(g.CreateCustomErrand("acopio_madera", Rank.F, 100, 1));
            Assert.AreEqual(CustomErrandTuning.MaxOpenCustom, g.OpenCustomCount);
            Assert.AreEqual(5000 - CustomErrandTuning.MaxOpenCustom * 100, g.Copper);
        }

        [Test]
        public void CancelCustomErrandRefundsEscrowAndRejectsAwayOrReservedMissions()
        {
            var g = new Guild { Copper = 400, Errands = RealLibrary(), Story = RealStory(), Day = 2 };
            var m = g.CreateCustomErrand("acopio_madera", Rank.F, 150, 1);
            Assert.AreEqual(250, g.Copper);

            Assert.IsTrue(g.CancelCustomErrand(m));
            Assert.AreEqual(400, g.Copper);
            Assert.AreEqual(0, m.Escrow);
            Assert.IsFalse(g.Board.Contains(m));
            Assert.IsFalse(g.CancelCustomErrand(m));

            // Reserved cannot be cancelled.
            var reserved = g.CreateCustomErrand("acopio_madera", Rank.F, 100, 1);
            Assert.IsTrue(g.Reserve(reserved));
            Assert.IsFalse(g.CancelCustomErrand(reserved));
            Assert.AreEqual(100, reserved.Escrow);

            // Away mission (even if still referenced on Board in edge setups) cannot be cancelled.
            var onBoard = g.CreateCustomErrand("acopio_piedra", Rank.F, 100, 1);
            g.Away.Add(new AwayParty { Mission = onBoard });
            Assert.IsFalse(g.CancelCustomErrand(onBoard));
        }

        [Test]
        public void CustomCatalogMapsTemplatesAndDeliveryItemsToRealStoryResources()
        {
            var lib = RealLibrary();
            var story = RealStory();

            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor("madera"), "acopio_madera");
            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor(Guild.WoodId), "acopio_madera");
            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor(Guild.StoneId), "acopio_piedra");
            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor(ErrandBoardTuning.HerbsResourceId), "hierbas_abuelo");
            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor("pez_rio"), "peces_rio");
            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor(Crafting.CopperOreId), "mineral_cueva");
            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor("lino"), "cosecha_lino");
            CollectionAssert.Contains(CustomErrandCatalog.DeliveryTemplatesFor("atado_lino"), "cosecha_lino");

            // Missing ItemToResource mappings for linen & wool map to real Story resources.
            Assert.AreEqual("lino", ErrandBoardTuning.ResourceIdFor("atado_lino"));
            Assert.AreEqual("lana", ErrandBoardTuning.ResourceIdFor("fardo_lana"));
            Assert.IsNotNull(story.FindResource("lino"));
            Assert.IsNotNull(story.FindResource("lana"));

            var rankF = CustomErrandCatalog.CustomTemplatesFor(lib, Rank.F);
            var rankE = CustomErrandCatalog.CustomTemplatesFor(lib, Rank.E);
            Assert.IsNotEmpty(rankF);
            Assert.IsNotEmpty(rankE);
            Assert.IsTrue(rankF.All(t => !t.Night && t.Allows(Rank.F)));
            Assert.IsTrue(rankE.All(t => !t.Night && t.Allows(Rank.E)));
            Assert.IsEmpty(CustomErrandCatalog.CustomTemplatesFor(lib, Rank.D));
        }

        [Test]
        public void SettleCustomErrandCompletedDeliversWoodToStockAndPaysFromEscrow()
        {
            var g = new Guild { Copper = 500, Errands = RealLibrary(), Story = RealStory(), Day = 2 };
            var adv = new Adventurer("Lia", Rank.F);
            g.Adventurers.Add(adv);

            var m = g.CreateCustomErrand("acopio_madera", Rank.F, 120, minParty: 1, itemCount: 12);
            m.DeliverToGuild = true;
            Assert.AreEqual(380, g.Copper);

            var o = g.SettleErrand(new[] { adv }, m,
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 120 },
                null, null, new Random(3));

            Assert.AreEqual(MissionResult.Success, o.Result);
            Assert.AreEqual(120, adv.Copper);
            Assert.AreEqual(380, g.Copper, "escrow already paid upfront; no extra copper should be added or taken");
            Assert.AreEqual(0, m.Escrow);
            Assert.AreEqual(12, g.Stock[Guild.WoodId], "delivered Bring goal units must go to Stock");
        }

        [Test]
        public void SettleCustomErrandPartialDeliversProportionallyAndFailedRefundsEscrow()
        {
            var lib = RealLibrary();
            var story = RealStory();

            // Partial: Floor(count * progress) goes to Stock and unpaid Escrow refunds to Copper.
            var gPartial = new Guild { Copper = 500, Errands = lib, Story = story, Day = 2 };
            var a1 = new Adventurer("Sol", Rank.F);
            gPartial.Adventurers.Add(a1);
            var mPartial = gPartial.CreateCustomErrand("acopio_madera", Rank.F, 100, minParty: 1, itemCount: 5);
            mPartial.DeliverToGuild = true;
            Assert.AreEqual(400, gPartial.Copper);

            var oPartial = gPartial.SettleErrand(new[] { a1 }, mPartial,
                new ErrandOutcome { Result = ErrandResult.Partial, Progress = 0.55, Pay = 55 },
                null, null, new Random(4));

            Assert.AreEqual(MissionResult.Partial, oPartial.Result);
            Assert.AreEqual(55, a1.Copper);
            Assert.AreEqual(445, gPartial.Copper, "unpaid escrow (45) must refund to Copper");
            Assert.AreEqual(2, gPartial.Stock[Guild.WoodId], "Floor(5 * 0.55) = 2");

            // Failed: nothing delivered to Stock, full Escrow refunded to Copper.
            var gFail = new Guild { Copper = 500, Errands = lib, Story = story, Day = 2 };
            var a2 = new Adventurer("Noe", Rank.F);
            gFail.Adventurers.Add(a2);
            var mFail = gFail.CreateCustomErrand("acopio_madera", Rank.F, 140, minParty: 1, itemCount: 10);
            mFail.DeliverToGuild = true;
            Assert.AreEqual(360, gFail.Copper);

            var oFail = gFail.SettleErrand(new[] { a2 }, mFail,
                new ErrandOutcome { Result = ErrandResult.Failed, Progress = 0.0, Pay = 0 },
                null, null, new Random(5));

            Assert.AreEqual(MissionResult.Failure, oFail.Result);
            Assert.AreEqual(0, a2.Copper);
            Assert.AreEqual(500, gFail.Copper);
            Assert.AreEqual(0, mFail.Escrow);
            Assert.IsFalse(gFail.Stock.ContainsKey(Guild.WoodId));
        }

        [Test]
        public void SaveRoundTripPreservesCustomMissionsAndLegacySavesDefaultToNonCustom()
        {
            var story = RealStory();
            var lib = RealLibrary();
            var g = new Guild { Copper = 1000, Errands = lib, Story = story, Day = 4 };
            var m = g.CreateCustomErrand("acopio_madera", Rank.F, 160, minParty: 2, itemCount: 14);
            m.DeliverToGuild = true;
            m.LetterId = 42;

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var loaded = SaveFormat.Restore(SaveFormat.Read(json), story);

            Assert.AreEqual(1, loaded.CustomErrandCounter);
            Assert.AreEqual(g.NextMissionId, loaded.NextMissionId);
            Assert.AreEqual(1, loaded.Board.Count);
            var restored = loaded.Board[0];
            Assert.IsTrue(restored.Custom);
            Assert.AreEqual(m.MissionId, restored.MissionId);
            Assert.AreEqual(2, restored.MinParty);
            Assert.AreEqual(2, restored.MinPartyOverride);
            Assert.IsTrue(restored.DeliverToGuild);
            Assert.AreEqual(42, restored.LetterId);
            Assert.AreEqual(160, restored.Escrow);
            Assert.AreEqual(0, restored.PostedDay);

            // Older save (< 76) resets custom fields cleanly.
            var oldData = SaveFormat.Capture(g);
            oldData.Version = 75;
            var migrated = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(oldData)), story);
            Assert.AreEqual(0, migrated.CustomErrandCounter);
            Assert.IsFalse(migrated.Board[0].Custom);
            Assert.AreEqual(0, migrated.Board[0].Escrow);
            Assert.AreEqual(0, migrated.Board[0].LetterId);
        }
    }

    static class CustomErrandTestExtensions
    {
        public static Guild WithSeed(this Guild g, int seed)
        {
            var data = SaveFormat.Capture(g);
            data.MarketSeed = seed;
            var restored = SaveFormat.Restore(data, g.Story);
            restored.Errands = g.Errands;
            restored.Day = g.Day;
            return restored;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Death in the dungeon, dungeon danger scaling, burial, home resale and save migration.
    public class DeathTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));
        static string Name(Rank tier, bool dungeon, bool night) => (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        [Test]
        public void DeathRateAmongDefeatedIsNearFifteenPercentAndRespectsGuards()
        {
            var g = new Guild { Hardcore = true };
            var rng = new Random(2026);
            int defeated = 0, dead = 0;

            // F adventurers in a Rank E dungeon (one above, the most they may take): half of their failures are defeats.
            for (int i = 0; i < 6000; i++)
            {
                var a = new Adventurer($"A{i}", Rank.F);
                var d = new Mission("Mazmorra E", Rank.E, true, 800, 1.0);
                var o = g.ResolveAlone(a, d, rng);
                if (o.Result == MissionResult.Success)
                {
                    Assert.IsEmpty(o.Dead, "nobody dies on Success");
                    continue;
                }
                if (o.Defeated.Count == 0)
                {
                    Assert.AreEqual(MissionResult.Failure, o.Result);
                    Assert.IsEmpty(o.Dead, "nobody dies on Failure without defeat");
                    continue;
                }
                defeated += o.Defeated.Count;
                dead += o.Dead.Count;
                Assert.IsTrue(o.Dead.All(x => o.Defeated.Contains(x)), "only defeated members can die");
            }

            Assert.Greater(defeated, 500, "enough defeats for a reliable sample");
            double rate = (double)dead / defeated;
            Assert.That(rate, Is.InRange(Guild.DeathChance - 0.03, Guild.DeathChance + 0.03), $"death rate was {rate:P2}");

            // Jobs never kill, even when failing above rank.
            for (int i = 0; i < 500; i++)
            {
                var a = new Adventurer($"J{i}", Rank.F);
                var job = new Mission("Encargo E", Rank.E, false, 200);
                var o = g.ResolveAlone(a, job, rng);
                Assert.IsEmpty(o.Dead, "nobody dies on a job");
            }
        }

        [Test]
        public void DungeonDangerRisesPerDeathCapsAtMaxAndMultipliesLaterDungeonsOfThatTier()
        {
            var g = new Guild { Rank = Rank.E, Hardcore = true }; // only hardcore guilds lose people
            Assert.AreEqual(1.0, g.DangerOf(Rank.E), 1e-9);
            Assert.AreEqual(1.0, g.DangerOf(Rank.F), 1e-9);

            // Force defeats and deaths in Rank E dungeons until danger caps at MaxDungeonDanger.
            int deaths = 0;
            for (int seed = 0; seed < 2000 && g.DangerOf(Rank.E) < Guild.MaxDungeonDanger; seed++)
            {
                var a = new Adventurer("Rookie", Rank.F);
                var d = new Mission("Mazmorra E", Rank.E, true, 800, 1.0);
                var o = g.ResolveAlone(a, d, new Random(seed));
                if (o.Dead.Count > 0)
                {
                    deaths += o.Dead.Count;
                    double expected = Math.Min(Guild.MaxDungeonDanger, 1.0 + deaths * Guild.DeathDangerStep);
                    Assert.AreEqual(expected, g.DangerOf(Rank.E), 1e-9);
                }
            }
            Assert.AreEqual(Guild.MaxDungeonDanger, g.DangerOf(Rank.E), 1e-9);
            Assert.AreEqual(1.0, g.DangerOf(Rank.F), 1e-9, "other tiers stay at 1.0");

            // One more death does not push past MaxDungeonDanger.
            for (int seed = 0; seed < 500; seed++)
            {
                var o = g.ResolveAlone(new Adventurer("Rookie", Rank.F), new Mission("Mazmorra E", Rank.E, true, 800, 1.0), new Random(seed));
                if (o.Dead.Count > 0) break;
            }
            Assert.AreEqual(Guild.MaxDungeonDanger, g.DangerOf(Rank.E), 1e-9);

            // A later dungeon of tier E gets its difficulty multiplied by DungeonDanger[E].
            var posted = g.Dungeon(Rank.E, 1.1, "Mazmorra E");
            Assert.AreEqual(1.1 * Guild.MaxDungeonDanger, posted.Difficulty, 1e-9);
            var untouched = g.Dungeon(Rank.F, 1.1, "Mazmorra F");
            Assert.AreEqual(1.1, untouched.Difficulty, 1e-9);

            // PostContracts uses DungeonDanger for tier E contracts across the day's waves.
            var g2 = new Guild { Rank = Rank.E };
            g2.DungeonDanger[Rank.E] = 1.3;
            var rng2 = new Random(7);
            g2.Advance(0, rng2, Name);
            var tierEDungeons = new List<Mission>(); // a few a day are E: look at ten days' worth
            for (int d = 0; d < 10; d++)
            {
                g2.Advance(Guild.DaySeconds - 1, rng2, Name);
                tierEDungeons.AddRange(g2.LastPosted.FindAll(m => m.IsDungeon && m.Rank == Rank.E));
            }
            Assert.IsNotEmpty(tierEDungeons);
            foreach (var m in tierEDungeons)
                Assert.GreaterOrEqual(m.Difficulty, Mission.MinDifficulty * 1.3 - 1e-9);
        }

        [Test]
        public void TheHomeOfTheDeadKeepsWhatItHoldsThroughASaveUntilSomebodyBuysIt()
        {
            var g = new Guild { PlotPrice = 10000 };
            var a = new Adventurer("Aldric", Rank.E) { Copper = 25000 };
            g.Adventurers.Add(a);
            Assert.IsTrue(g.BuyPlot(a, 2, 77, 1.0));
            var home = g.HomeOf(a);
            home.Stage = HomeStage.Cottage;
            home.Chest[Guild.WoodId] = 9;
            home.Weapons.Add(WeaponGenerator.Generate(WeaponFamily.Sword, 1, 2, Rarity.Common));
            g.Bury(a);

            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            var resale = loaded.Homes.Single();
            Assert.AreEqual((true, 9, 1), (resale.ForSale, resale.Chest[Guild.WoodId], resale.Weapons.Count));
            var heir = new Adventurer("Mira", Rank.E) { Copper = 1000000 };
            loaded.Adventurers.Add(heir);
            Assert.IsTrue(loaded.BuyResale(heir, resale));
            Assert.AreEqual((9, 1), (loaded.HomeOf(heir).Chest[Guild.WoodId], loaded.HomeOf(heir).Weapons.Count));
        }

        [Test]
        public void BuryRemovesAdventurerRecordsDeedAndPutsBuiltHomeUpForResale()
        {
            var g = new Guild { PlotPrice = 10000 };
            var a = new Adventurer("Aldric", Rank.E) { Copper = 25000 };
            var b = new Adventurer("Mira", Rank.E);
            g.Adventurers.AddRange(new[] { a, b });
            g.SetAffinity(a, b, 50);

            Assert.IsTrue(g.BuyPlot(a, 2, 77, 1.0));
            var home = g.HomeOf(a);
            home.Stage = HomeStage.Cottage;
            home.Building = true; // mid-upgrade when dying

            int tillBefore = g.Copper;
            g.Bury(a, "Aldric murió en «Mazmorra E»");

            Assert.IsFalse(g.Adventurers.Contains(a));
            Assert.AreEqual(0, g.Affinity(a, b), "relationships are forgotten");
            Assert.AreEqual(tillBefore, g.Copper, "carried money is lost, not added to the till");
            Assert.IsTrue(g.Deeds.Exists(d => d.Kind == DeedKind.Death && d.Rank == Rank.E && d.Text.Contains("Aldric")));
            Assert.IsNull(g.HomeOf(a));
            Assert.IsTrue(g.Homes.Contains(home));
            Assert.IsNull(home.Owner);
            Assert.IsTrue(home.ForSale);
            Assert.IsFalse(home.Building);
            Assert.AreEqual(HomeStage.Cottage, home.Stage);
            Assert.AreEqual(77, home.Seed);
        }

        [Test]
        public void ResalePriceMathAndResalePreferenceAndPurchaseKeepStageAndMoveMoney()
        {
            var plan = TownPlan.Generate(1);
            var g = new Guild { PlotPrice = 10000, Story = RealData() };
            var noble = plan.Plots.First(p => p.District == District.Noble); // factor 5.0 -> 50000
            var outer = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart); // factor 1.0 -> 10000

            var seller = new Adventurer("Aldric") { Copper = 100000 };
            g.Adventurers.Add(seller);
            Assert.IsTrue(g.BuyPlot(seller, outer.Id, 91, outer.PriceFactor));
            var home = g.HomeOf(seller);
            home.Stage = HomeStage.Cottage; // 3 fees (3 * 800 = 2400) + materials (40*20 + 20*15 = 1100) = 3500
            g.Bury(seller);

            // (10000 + 2400 + 1100) * 1.3 = 13500 * 1.3 = 17550
            int expectedResale = (int)Math.Round((10000 + 3 * 800 + 40 * 20 + 20 * 15) * (1 + Guild.ResaleMarkup), MidpointRounding.AwayFromZero);
            Assert.AreEqual(17550, expectedResale);
            Assert.AreEqual(expectedResale, g.ResalePrice(home, outer.PriceFactor));
            Assert.AreEqual(expectedResale, g.ResalePrice(home, plan));

            // Noble plot resale check with factor 5.0 and Plot stage: 50000 * 1.3 = 65000.
            var nobleHome = new Home { Plot = noble.Id, Stage = HomeStage.Plot, ForSale = true };
            Assert.AreEqual(65000, g.ResalePrice(nobleHome, plan));

            // PickPlotFor prefers the affordable resale home over empty plots (both overloads, viewer and NPC rules).
            var richNpc = new Adventurer("Mira") { Traits = new List<string>(), Copper = 200000 }; // can comfortably afford both noble empty and outer resale
            var tightViewer = new Adventurer("Bram") { ViewerId = "v1", Copper = 17550 }; // exact resale price
            var tooPoorViewer = new Adventurer("Sen") { ViewerId = "v2", Copper = 17549 }; // can afford empty outer (10000), not resale (17550)
            g.Adventurers.AddRange(new[] { richNpc, tightViewer, tooPoorViewer });

            Assert.AreEqual(outer.Id, g.PickPlotFor(richNpc, plan, comfortably: true)?.Id, "TownPlan overload prefers resale when affordable");
            Assert.AreEqual(outer.Id, g.PickPlotFor(richNpc, new[] { (noble.Id, noble.PriceFactor, true), (outer.Id, outer.PriceFactor, false) }, comfortably: true),
                "tuple overload prefers resale when affordable");
            Assert.AreEqual(outer.Id, g.PickPlotFor(tightViewer, plan, comfortably: false)?.Id, "viewer buys resale at exact ResalePrice");
            var emptyPick = g.PickPlotFor(tightViewer, plan, comfortably: false, includeResale: false);
            Assert.IsNotNull(emptyPick);
            Assert.AreNotEqual(outer.Id, emptyPick.Id, "empty plot picked when includeResale is false");
            Assert.AreNotEqual(outer.Id, g.PickPlotFor(tooPoorViewer, plan, comfortably: false)?.Id, "cannot pick resale when unaffordable");

            // Buying the resale home moves ResalePrice to the till, assigns Owner, clears ForSale, and keeps Stage.
            int tillBefore = g.Copper;
            int townTodayBefore = g.TownIncomeToday;
            Assert.IsTrue(g.BuyPlot(tightViewer, outer.Id, 999, outer.PriceFactor));
            Assert.AreEqual(0, tightViewer.Copper);
            Assert.AreEqual(tillBefore + expectedResale, g.Copper);
            Assert.AreEqual(townTodayBefore + expectedResale, g.TownIncomeToday);
            Assert.AreSame(tightViewer, home.Owner);
            Assert.IsFalse(home.ForSale);
            Assert.AreEqual(HomeStage.Cottage, home.Stage);
            Assert.AreEqual(91, home.Seed, "resale keeps the existing house seed");
        }

        [Test]
        public void SaveRoundTripAndOlderVersionLoadWithNoDangerOrResale()
        {
            var g = new Guild { PlotPrice = 10000 };
            var alive = new Adventurer("Mira") { Copper = 5000 };
            var doomed = new Adventurer("Aldric") { Copper = 20000 };
            g.Adventurers.AddRange(new[] { alive, doomed });
            Assert.IsTrue(g.BuyPlot(doomed, 3, 42));
            g.HomeOf(doomed).Stage = HomeStage.House;
            g.Bury(doomed, "Aldric murió");
            g.DungeonDanger[Rank.E] = 1.45;
            g.DungeonDanger[Rank.D] = Guild.MaxDungeonDanger;

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));

            Assert.AreEqual(1.45, restored.DangerOf(Rank.E), 1e-9);
            Assert.AreEqual(Guild.MaxDungeonDanger, restored.DangerOf(Rank.D), 1e-9);
            Assert.AreEqual(1.0, restored.DangerOf(Rank.F), 1e-9);

            var resale = restored.Homes.Single();
            Assert.IsNull(resale.Owner);
            Assert.IsTrue(resale.ForSale);
            Assert.AreEqual((3, HomeStage.House, false, 42), (resale.Plot, resale.Stage, resale.Building, resale.Seed));

            // An older version 12 save loads with no dungeon danger and no resale homes.
            const string v12 = "{\"Version\":12,\"PlotPrice\":10000,\"Adventurers\":[{\"Name\":\"Ana\"}],"
                + "\"Homes\":[{\"Owner\":0,\"Plot\":1,\"Stage\":3,\"Seed\":9},{\"Owner\":-1,\"Plot\":2,\"Stage\":2,\"ForSale\":true}]}";
            var data = SaveFormat.Read(v12);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var migrated = SaveFormat.Restore(data);
            Assert.IsEmpty(migrated.DungeonDanger);
            Assert.AreEqual(1.0, migrated.DangerOf(Rank.E), 1e-9);
            Assert.AreEqual(1, migrated.Homes.Count, "old save does not restore resale homes");
            Assert.IsFalse(migrated.Homes[0].ForSale);
            Assert.AreSame(migrated.Adventurers[0], migrated.Homes[0].Owner);
        }

        [Test]
        public void BlessedLowersDefeatDeathRateByTempleFactorAndClearsAfterResolvedMission()
        {
            Assert.AreEqual(Guild.DeathChance, Guild.DefeatDeathChance(false, false), 1e-12);
            Assert.AreEqual(Guild.DeathChance * Guild.AntidoteDeathFactor, Guild.DefeatDeathChance(true, false), 1e-12);
            Assert.AreEqual(Guild.DeathChance * Guild.TempleBlessDeathFactor, Guild.DefeatDeathChance(false, true), 1e-12);
            Assert.AreEqual(Guild.DeathChance * Guild.AntidoteDeathFactor * Guild.TempleBlessDeathFactor, Guild.DefeatDeathChance(true, true), 1e-12);

            var g = new Guild { Hardcore = true };
            var rng = new Random(20261122);
            int defeated = 0, dead = 0;
            for (int i = 0; i < 20000 && defeated < 4000; i++)
            {
                var a = new Adventurer($"B{i}", Rank.F) { Blessed = true };
                var d = new Mission("Mazmorra E", Rank.E, true, 800, 1.0);
                var o = g.ResolveAlone(a, d, rng);
                Assert.IsFalse(a.Blessed, "blessing clears after resolved dungeon regardless of outcome");
                if (o.Defeated.Count > 0)
                {
                    defeated += o.Defeated.Count;
                    dead += o.Dead.Count;
                }
            }

            Assert.GreaterOrEqual(defeated, 4000, "enough defeated samples for blessed death rate");
            double expected = Guild.DeathChance * Guild.TempleBlessDeathFactor;
            double rate = (double)dead / defeated;
            Assert.That(rate, Is.InRange(expected - 0.02, expected + 0.02), $"blessed death rate was {rate:P2}, expected near {expected:P2}");

            // Party dungeon clears Blessed on every member.
            var party = new[]
            {
                new Adventurer("P1", Rank.F) { Blessed = true },
                new Adventurer("P2", Rank.F) { Blessed = true },
                new Adventurer("P3", Rank.F) { Blessed = true },
            };
            g.Resolve(party, new Mission("Mazmorra F", Rank.F, true, 400, 1.0), new Random(1));
            Assert.IsTrue(party.All(m => !m.Blessed), "every party member loses Blessed after a dungeon");

            // Solo job clears Blessed.
            var solo = new Adventurer("S1", Rank.F) { Blessed = true };
            g.ResolveAlone(solo, new Mission("Encargo F", Rank.F, false, 100), new Random(2));
            Assert.IsFalse(solo.Blessed, "solo job clears Blessed");

            // Personal forest trip clears Blessed.
            var personal = new Adventurer("T1", Rank.F) { Blessed = true };
            g.ResolveAlone(personal, g.ForestTrip(Guild.WoodId, "Bosque"), new Random(3));
            Assert.IsFalse(personal.Blessed, "personal mission clears Blessed");

            // Ascension clears Blessed on every member.
            var ascParty = new[]
            {
                new Adventurer("A1", Rank.F) { Level = Adventurer.MaxLevel(Rank.F), Blessed = true },
                new Adventurer("A2", Rank.F) { Level = Adventurer.MaxLevel(Rank.F), Blessed = true },
            };
            var asc = new Mission("Ascenso F", Rank.F, true, 800, Guild.AscensionDifficulty) { IsAscension = true };
            g.Resolve(ascParty, asc, new Random(4));
            Assert.IsTrue(ascParty.All(m => !m.Blessed), "ascension clears Blessed on every member");

            // Boss-led outing (SettleOuting) clears Blessed on both members.
            var outParty = new[]
            {
                new Adventurer("O1", Rank.F) { Blessed = true },
                new Adventurer("O2", Rank.F) { Blessed = true },
            };
            var outing = new Outing(new Mission("Mazmorra F", Rank.F, true, 400, 1.0), outParty, 5);
            g.SettleOuting(outing, won: true, fallen: Array.Empty<Adventurer>(), new Random(5), null);
            Assert.IsTrue(outParty.All(m => !m.Blessed), "Boss-led outing clears Blessed on every member");
        }

        [Test]
        public void WhoeverIsDefeatedIsRobbedOfATenthOfOneStackOrOfTheirCoins()
        {
            var g = new Guild();
            int coinThefts = 0, stackThefts = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                var a = new Adventurer("Ana", Rank.F) { Copper = 301 };
                a.Pack["hierbas"] = 25;
                var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 3, null, Rarity.Rare);
                a.Equip(sword);
                var o = g.ResolveAlone(a, new Mission("Mazmorra E", Rank.E, true, 800, 1.0), new Random(seed));
                if (!o.Defeated.Contains(a)) { Assert.IsEmpty(o.Stolen); continue; }
                Assert.AreSame(sword, a.MainHand);
                var t = o.Stolen.Single();
                if (t.ResourceId == null)
                {
                    coinThefts++;
                    Assert.AreEqual((31, 270, 25), (t.Copper, a.Copper, a.Pack["hierbas"]));
                }
                else
                {
                    stackThefts++;
                    Assert.AreEqual((3, 301, 22), (t.Units, a.Copper, a.Pack["hierbas"]));
                }
            }
            Assert.Greater(coinThefts, 0);
            Assert.Greater(stackThefts, 0);
        }

        [Test]
        public void LostOutingRobsOnlyWhenNobodyIsLeftStanding()
        {
            var g = new Guild { Copper = 500 };
            var a = new Adventurer("Aldric", Rank.F) { Copper = 100 };
            var b = new Adventurer("Mira", Rank.F) { Copper = 100 };
            g.PlayerGear.AddResource("hierbas", 20);
            var m = new Mission("Mazmorra F", Rank.F, true, 400);

            var carried = g.SettleOuting(new Outing(m, new[] { a, b }, 1), false, new[] { a }, new Random(1), null);
            Assert.IsEmpty(carried.Stolen, "someone is still standing and brings them back");

            var wiped = g.SettleOuting(new Outing(m, new[] { a, b }, 2), false, new[] { a, b }, new Random(1), null);
            Assert.AreEqual(3, wiped.Stolen.Count);
            Assert.AreEqual((90, 90), (a.Copper, b.Copper));
            Assert.AreEqual(18, g.PlayerGear.CountResource("hierbas"), "the Boss loses part of a stack, never the till");
            Assert.AreEqual(500, g.Copper);

            Assert.IsTrue(g.PlayerGear.RemoveResourceUnits("hierbas", 18));
            g.BossCopper = 100;
            g.SettleOuting(new Outing(m, new[] { a, b }, 3), false, new[] { a, b }, new Random(1), null);
            Assert.AreEqual((90, 500), (g.BossCopper, g.Copper), "or part of his own coins, like the rest");
        }

        [Test]
        public void NormalGuildInjuresInsteadOfKillingAndTheyRestTwoDays()
        {
            var g = new Guild();
            var rng = new Random(2026);
            var job = new Mission("Encargo F", Rank.F, false, 100);
            for (int i = 0; i < 2000; i++)
            {
                var a = new Adventurer($"N{i}", Rank.F);
                var o = g.ResolveAlone(a, new Mission("Mazmorra E", Rank.E, true, 800, 1.0), rng);
                Assert.IsEmpty(o.Dead, "a normal guild never loses anyone");
                if (o.Injured.Count == 0) continue;
                Assert.AreEqual(g.Day + Guild.InjuryDays, a.InjuredUntilDay);
                Assert.IsFalse(g.CanAccept(a, job));
                Assert.IsTrue(g.CanAccept(a, g.ForestTrip(Guild.WoodId, "Bosque")), "personal trips stay open");
                Assert.AreEqual(1.0, g.DangerOf(Rank.E), 1e-9, "the dungeon only grows harder when people die");
                a.InjuredUntilDay = g.Day;
                Assert.IsTrue(g.CanAccept(a, job), "healed on the day it says");
                return;
            }
            Assert.Fail("nobody was injured in 2000 hard dungeons");
        }

        [Test]
        public void HardcoreOutingKillsTheUnconsciousAndPaysOnlyTheLiving()
        {
            var g = new Guild { Copper = 1000, Hardcore = true };
            var standing = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var down = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            var m = new Mission("Mazmorra F", Rank.F, true, 400);

            var o = g.SettleOuting(new Outing(m, new[] { standing, down }, 1), true, new[] { down }, new Random(5), new[] { 10, 30 });

            CollectionAssert.AreEqual(new[] { down }, o.Dead);
            Assert.AreEqual((0, 0), (down.Copper, down.Experience));
            Assert.GreaterOrEqual(standing.Copper, 400);
            Assert.AreEqual(1.0 + Guild.DeathDangerStep, g.DangerOf(Rank.F), 1e-9);

            // A lost outing kills the unconscious too, and a win with nobody left alive pays nobody.
            var other = new Adventurer("Tilo", Rank.F);
            var second = new Adventurer("Brana", Rank.F);
            var lost = g.SettleOuting(new Outing(m, new[] { other, second }, 2), false, new[] { other }, new Random(1), null);
            CollectionAssert.AreEqual(new[] { other }, lost.Dead);
            int till = g.Copper;
            var wiped = g.SettleOuting(new Outing(m, new[] { second, new Adventurer("Kael", Rank.F) }, 3), true,
                new[] { second }, new Random(2), null);
            Assert.AreEqual(1, wiped.Dead.Count);
            Assert.Greater(g.Copper, till);
        }

        [Test]
        public void HardcoreAndInjurySurviveTheSaveAndOlderSavesAreNormal()
        {
            var g = new Guild { Hardcore = true };
            g.Adventurers.Add(new Adventurer("Mira") { InjuredUntilDay = 7 });
            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.IsTrue(restored.Hardcore);
            Assert.AreEqual(7, restored.Adventurers[0].InjuredUntilDay);

            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":54,\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            Assert.IsFalse(old.Hardcore);
            Assert.AreEqual(0, old.Adventurers[0].InjuredUntilDay);
        }
    }
}

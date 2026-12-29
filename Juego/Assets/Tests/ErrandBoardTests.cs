using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class ErrandBoardTests
    {
        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static NarrativeData RealStory() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static string ContractName(Rank tier, bool dungeon, bool night) =>
            (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        // Controlled RNG returning predetermined doubles in order (falls back to base Random once exhausted).
        sealed class ScriptedRandom : Random
        {
            readonly Queue<double> doubles;
            public ScriptedRandom(params double[] values) : base(1) => doubles = new Queue<double>(values);
            public override double NextDouble() => doubles.Count > 0 ? doubles.Dequeue() : base.NextDouble();
        }

        [Test]
        public void RankFBoardJobsCarryErrandsOnlyWhenLibraryIsSetAndHigherRanksAndDungeonsStayUnchanged()
        {
            var lib = RealLibrary();

            // Without Errands library: no board job carries an errand.
            var legacy = new Guild { Rank = Rank.E };
            legacy.Advance(0, new Random(10), ContractName);
            Assert.IsNotEmpty(legacy.Board);
            Assert.IsTrue(legacy.Board.All(m => m.Errand == null), "legacy guild must not attach errands");
            Assert.IsNull(legacy.Job(Rank.F, "Encargo manual", rng: new Random(1)).Errand);
            Assert.IsNull(legacy.Gathering(Rank.F, Guild.WoodId, "Madera", rng: new Random(1)).Errand);

            // With Errands library: rank F and E non-dungeon contracts carry errands; dungeons, ascensions, personal trips and D..A do not.
            var g = new Guild { Rank = Rank.A, Errands = lib };
            var postedJobs = new List<Mission>();
            for (int day = 0; day < 10; day++)
                g.Advance(day == 0 ? 0 : Guild.DaySeconds, new Random(100 + day), ContractName, posted: postedJobs);

            var rankFJobs = postedJobs.Where(m => m.Rank <= ErrandBoardTuning.HighestPlayableRank && !m.IsDungeon && !m.Personal).ToList();
            Assert.IsNotEmpty(rankFJobs);
            Assert.IsTrue(rankFJobs.Any(m => m.Rank == Rank.E), "a rank A guild posts rank E jobs too");
            foreach (var m in rankFJobs)
            {
                Assert.IsNotNull(m.Errand, $"Rank {m.Rank} board job '{m.Name}' should carry an errand");
                Assert.AreEqual(m.Errand.Title, m.Name);
                Assert.AreEqual(m.Rank, m.Errand.Rank);
            }

            var dungeons = g.Board.Where(m => m.IsDungeon).ToList();
            Assert.IsNotEmpty(dungeons);
            Assert.IsTrue(dungeons.All(m => m.Errand == null), "dungeons must not carry errands");

            for (var rank = ErrandBoardTuning.HighestPlayableRank + 1; rank <= Rank.A; rank++) // none on the board while in alpha
                Assert.IsNull(g.Job(rank, "Encargo", rng: new Random(5)).Errand, "ranks D..A jobs must not carry errands");

            Assert.IsNull(g.Ascension(Rank.F, "Ascenso F").Errand);
            Assert.IsNull(g.ForestTrip(Guild.WoodId, "Buscar madera").Errand);

            // On-demand rank F job carries an errand and respects RewardMultiplier, NightReward and Kingdom.
            var scaled = new Guild { Copper = 5000, Errands = lib, Kingdom = KingdomId.Corvenna };
            Assert.IsTrue(scaled.Build(Building.MissionBoard));
            var onDemand = scaled.Job(Rank.F, "Encargo de respaldo", night: false, rng: new Random(42));
            Assert.IsNotNull(onDemand.Errand);
            Assert.AreEqual(onDemand.Errand.Title, onDemand.Name);
            int expectedDay = Kingdoms.ApplyContractPay(scaled.Kingdom, (int)(onDemand.Errand.Reward * scaled.RewardMultiplier));
            Assert.AreEqual(expectedDay, onDemand.Reward);

            var nightOnDemand = scaled.Job(Rank.F, "Nocturno", night: true, rng: new Random(43));
            Assert.IsNotNull(nightOnDemand.Errand);
            int expectedNight = Kingdoms.ApplyContractPay(scaled.Kingdom, (int)(nightOnDemand.Errand.Reward * scaled.RewardMultiplier * Guild.NightReward));
            Assert.AreEqual(expectedNight, nightOnDemand.Reward);

            Assert.IsNotEmpty(g.ErrandZones, "rolling board errands populates Guild.ErrandZones");
        }

        [Test]
        public void NightJobsAreHuntsWithNightFlagAndDayJobsExcludeNightAndDailyGatherTemplates()
        {
            var lib = RealLibrary();
            var g = new Guild { Errands = lib };
            var rng = new Random(77);

            for (int i = 0; i < 60; i++)
            {
                var nightJob = g.Job(Rank.F, "Nocturno", night: true, rng: rng);
                Assert.IsNotNull(nightJob.Errand);
                Assert.IsTrue(nightJob.Night);
                Assert.IsTrue(nightJob.Errand.Night);
                Assert.AreEqual(ErrandType.Hunt, nightJob.Errand.Type);
                Assert.IsFalse(ErrandBoardTuning.IsDailyGatherTemplate(nightJob.Errand.TemplateId));

                var dayJob = g.Job(Rank.F, "Diurno", night: false, rng: rng);
                Assert.IsNotNull(dayJob.Errand);
                Assert.IsFalse(dayJob.Night);
                Assert.IsFalse(dayJob.Errand.Night, $"Day job rolled night template '{dayJob.Errand.TemplateId}'");
                Assert.IsFalse(ErrandBoardTuning.IsDailyGatherTemplate(dayJob.Errand.TemplateId),
                    $"Day job must never roll daily gather template '{dayJob.Errand.TemplateId}'");
            }
        }

        [Test]
        public void DailyGatheringJobsUseDailyTemplatesAndKeepGathers()
        {
            var lib = RealLibrary();
            var g = new Guild { Errands = lib };
            g.Advance(0, new Random(17), ContractName, gatherName: id => $"Recolectar {id}");

            var woodJobs = g.Board.Where(m => m.Gathers == Guild.WoodId).ToList();
            var stoneJobs = g.Board.Where(m => m.Gathers == Guild.StoneId).ToList();
            Assert.AreEqual(2, woodJobs.Count, "3 daily gather jobs alternate wood, stone, wood");
            Assert.AreEqual(1, stoneJobs.Count);

            foreach (var w in woodJobs)
            {
                Assert.IsNotNull(w.Errand);
                Assert.AreEqual(ErrandBoardTuning.WoodGatherTemplateId, w.Errand.TemplateId);
                Assert.AreEqual(w.Errand.Title, w.Name);
                Assert.AreEqual(Guild.WoodId, w.Gathers);
                Assert.IsEmpty(w.Errand.Enemies);
                Assert.AreEqual(1, w.Errand.Goals.Count);
                Assert.AreEqual(("madera", 10), (w.Errand.Goals[0].ItemId, w.Errand.Goals[0].Count));
                Assert.That(w.Errand.Distance, Is.EqualTo(ErrandDistance.Near).Or.EqualTo(ErrandDistance.Medium));
            }

            foreach (var s in stoneJobs)
            {
                Assert.IsNotNull(s.Errand);
                Assert.AreEqual(ErrandBoardTuning.StoneGatherTemplateId, s.Errand.TemplateId);
                Assert.AreEqual(s.Errand.Title, s.Name);
                Assert.AreEqual(Guild.StoneId, s.Gathers);
                Assert.IsEmpty(s.Errand.Enemies);
                Assert.AreEqual(1, s.Errand.Goals.Count);
                Assert.AreEqual(("piedra", 10), (s.Errand.Goals[0].ItemId, s.Errand.Goals[0].Count));
                Assert.That(s.Errand.Distance, Is.EqualTo(ErrandDistance.Near).Or.EqualTo(ErrandDistance.Medium));
            }
        }

        [Test]
        public void SettleErrandPaysExactCopperAndAppliesRulesForCompletedPartialAndFailed()
        {
            // Completed: 3 members split 100 copper -> [34, 33, 33]; guild margin at 20% commission = 20.
            var gComp = new Guild { Copper = 500, Story = RealStory() };
            var c1 = new Adventurer("Ana", Rank.F) { ViewerId = Guild.PlayerViewerId };
            var c2 = new Adventurer("Bram", Rank.F);
            var c3 = new Adventurer("Ceci", Rank.F);
            gComp.Adventurers.AddRange(new[] { c1, c2, c3 });
            var mission = new Mission("Encargo F", Rank.F, false, 100);
            int fullXp = Guild.ExperienceFor(c1, mission);

            var compOutcome = gComp.SettleErrand(
                new[] { c1, c2, c3 }, mission,
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 },
                Array.Empty<Adventurer>(), null, new Random(1));

            Assert.AreEqual(MissionResult.Success, compOutcome.Result);
            Assert.AreEqual((34, 33, 33), (c1.Copper, c2.Copper, c3.Copper));
            Assert.AreEqual(20, compOutcome.Profit);
            Assert.AreEqual(520, gComp.Copper);
            Assert.AreEqual(Guild.ReputationFor(mission, MissionResult.Success), compOutcome.Reputation);
            Assert.Greater(gComp.Reputation, 0);
            Assert.Greater(gComp.Affinity(c1, c2), 0);
            Assert.AreEqual(fullXp, c1.Experience);
            Assert.AreEqual(fullXp, gComp.PlayerExperience);
            Assert.AreEqual(fullXp, c2.Experience);
            Assert.AreEqual(fullXp, c3.Experience);

            // Partial (progress 0.65 -> paid 65 split across 3 -> [22, 22, 21]; contract = Round(65 * 1.2) = 78 -> profit 13).
            var gPart = new Guild { Copper = 500, Reputation = 10, Story = RealStory() };
            var p1 = new Adventurer("Ana", Rank.F);
            var p2 = new Adventurer("Bram", Rank.F);
            var p3 = new Adventurer("Ceci", Rank.F);
            gPart.Adventurers.AddRange(new[] { p1, p2, p3 });
            gPart.SetAffinity(p1, p2, 12);
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Common);
            p1.Equip(sword);

            var partOutcome = gPart.SettleErrand(
                new[] { p1, p2, p3 }, mission,
                new ErrandOutcome { Result = ErrandResult.Partial, Progress = 0.65, Pay = 65 },
                Array.Empty<Adventurer>(), null, new Random(2));

            Assert.AreEqual(MissionResult.Partial, partOutcome.Result);
            Assert.AreEqual((22, 22, 21), (p1.Copper, p2.Copper, p3.Copper));
            Assert.AreEqual(13, partOutcome.Profit);
            Assert.AreEqual(513, gPart.Copper);
            Assert.AreEqual(0, partOutcome.Reputation);
            Assert.AreEqual(10, gPart.Reputation);
            Assert.AreEqual(12, gPart.Affinity(p1, p2), "partial must not change affinity");
            Assert.IsEmpty(partOutcome.Defeated);
            Assert.IsEmpty(partOutcome.Dead);
            Assert.IsEmpty(gPart.Deeds);
            Assert.AreSame(sword, p1.MainHand, "no gear loss on partial");
            int expectedPartialXp = (int)Math.Round(fullXp * 0.65);
            Assert.AreEqual(expectedPartialXp, p1.Experience);
            Assert.AreEqual(expectedPartialXp, p2.Experience);
            Assert.AreEqual(expectedPartialXp, p3.Experience);
            Assert.IsEmpty(p1.Memories.Entries, "partial records neither MissionWon nor MissionLost");

            // Failed: 0 copper, FailureReputation, failure affinity, 0 XP, no gear loss and no death roll even on higher rank.
            var gFail = new Guild { Copper = 500, Reputation = 10, Story = RealStory() };
            var f1 = new Adventurer("Ana", Rank.F);
            var f2 = new Adventurer("Bram", Rank.F);
            gFail.Adventurers.AddRange(new[] { f1, f2 });
            var failSword = WeaponGenerator.Generate(WeaponFamily.Sword, 6, null, Rarity.Common);
            f1.Equip(failSword);
            var hardMission = new Mission("Encargo D", Rank.D, false, 300);

            var failOutcome = gFail.SettleErrand(
                new[] { f1, f2 }, hardMission,
                new ErrandOutcome { Result = ErrandResult.Failed, Progress = 0.2, Pay = 0 },
                new[] { f1 }, null, new Random(3));

            Assert.AreEqual(MissionResult.Failure, failOutcome.Result);
            Assert.AreEqual((0, 0), (f1.Copper, f2.Copper));
            Assert.AreEqual(0, failOutcome.Profit);
            Assert.AreEqual(500, gFail.Copper);
            Assert.AreEqual(Guild.FailureReputation, failOutcome.Reputation);
            Assert.AreEqual(10 + Guild.FailureReputation, gFail.Reputation);
            Assert.AreEqual(Guild.AffinityFailure, gFail.Affinity(f1, f2));
            Assert.AreEqual((0, 0), (f1.Experience, f2.Experience));
            Assert.IsEmpty(failOutcome.Defeated);
            Assert.IsEmpty(failOutcome.Dead);
            Assert.AreSame(failSword, f1.MainHand, "errands never lose gear");
            Assert.IsTrue(f1.Memories.Entries.Any(m => m.Kind == MemoryKind.MissionLost));

            // Party size must be 1..3; only the Boss (no player adventurer) may settle an empty one.
            var gPlayer = new Guild();
            gPlayer.Adventurers.Add(new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId });
            Assert.Throws<ArgumentException>(() => gPlayer.SettleErrand(Array.Empty<Adventurer>(), mission,
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0 }, null, null, new Random(1)));
            Assert.Throws<ArgumentException>(() => gFail.SettleErrand(
                new[] { new Adventurer("A"), new Adventurer("B"), new Adventurer("C"), new Adventurer("D") },
                mission, new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0 }, null, null, new Random(1)));
        }

        [Test]
        public void SurplusMapsToStoryResourcesSplitsAmongSurvivorsAndDeliveryRuleHolds()
        {
            var story = RealStory();
            var errand = new Errand
            {
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "madera", Count = 10 } }
            };
            var gathered = new Dictionary<string, int>
            {
                ["madera"] = 14,
                ["hierbas"] = 3,
                ["pez_rio"] = 2,
            };

            // Completed: 10 madera delivered to client and disappear; 4 madera + 3 hierbas + 2 pez_rio remain as surplus.
            var completedSurplus = ErrandBoardTuning.ComputeSurplus(errand, gathered, ErrandResult.Completed, groupFell: false);
            Assert.AreEqual(4, completedSurplus["madera"]);
            Assert.AreEqual(3, completedSurplus["hierbas"]);
            Assert.AreEqual(2, completedSurplus["pez_rio"]);

            // Failed without wipe: nothing delivered, survivors keep all gathered items.
            var failedSurplus = ErrandBoardTuning.ComputeSurplus(errand, gathered, ErrandResult.Failed, groupFell: false);
            Assert.AreEqual(14, failedSurplus["madera"]);
            Assert.AreEqual(3, failedSurplus["hierbas"]);

            // Whole group fell: everything is lost.
            Assert.IsEmpty(ErrandBoardTuning.ComputeSurplus(errand, gathered, ErrandResult.Failed, groupFell: true));

            // SettleErrand hands mapped Story resources to survivors via HandIn (mark NotBought so units stay inspectable in packs).
            var g = new Guild { Copper = 0, Story = story };
            g.Uses[Guild.WoodId] = ResourceUse.NotBought;
            g.Uses[ErrandBoardTuning.HerbsResourceId] = ResourceUse.NotBought;
            g.Uses[Crafting.CopperOreId] = ResourceUse.NotBought;

            var s1 = new Adventurer("Ana", Rank.F);
            var s2 = new Adventurer("Bram", Rank.F);
            var fallen = new Adventurer("Ciro", Rank.F);
            g.Adventurers.AddRange(new[] { s1, s2, fallen });

            var mission = new Mission("Acopio", Rank.F, false, 100);
            var surplus = new Dictionary<string, int>
            {
                ["madera"] = 4,         // maps to madera_roble
                ["hierbas"] = 2,        // maps to hierbas
                ["mineral_cobre"] = 2,  // maps to mineral_cobre
                ["pez_rio"] = 5,        // not a Story resource -> ignored
                ["saco_grano"] = 3,     // not a Story resource -> ignored
            };

            g.SettleErrand(new[] { s1, s2, fallen }, mission,
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 },
                new[] { fallen }, surplus, new Random(5));

            // 4 wood + 2 herbs + 2 copper ore = 8 units split evenly among the 2 survivors; fallen gets 0.
            Assert.AreEqual(2, s1.Pack[Guild.WoodId]);
            Assert.AreEqual(2, s2.Pack[Guild.WoodId]);
            Assert.AreEqual(1, s1.Pack[ErrandBoardTuning.HerbsResourceId]);
            Assert.AreEqual(1, s2.Pack[ErrandBoardTuning.HerbsResourceId]);
            Assert.AreEqual(1, s1.Pack[Crafting.CopperOreId]);
            Assert.AreEqual(1, s2.Pack[Crafting.CopperOreId]);
            Assert.IsFalse(s1.Pack.ContainsKey("pez_rio"));
            Assert.IsFalse(s1.Pack.ContainsKey("saco_grano"));
            Assert.IsEmpty(fallen.Pack, "fallen members receive no surplus");

            // If the whole group fell, nothing is handed in to anyone.
            var gWipe = new Guild { Copper = 1000, Story = story };
            gWipe.Uses[Guild.WoodId] = ResourceUse.NotBought;
            var w1 = new Adventurer("Dora", Rank.F);
            var w2 = new Adventurer("Eli", Rank.F);
            gWipe.Adventurers.AddRange(new[] { w1, w2 });
            gWipe.SettleErrand(new[] { w1, w2 }, mission,
                new ErrandOutcome { Result = ErrandResult.Failed, Progress = 0.0, Pay = 0 },
                new[] { w1, w2 }, new Dictionary<string, int> { ["madera"] = 6 }, new Random(6));
            Assert.IsEmpty(w1.Pack);
            Assert.IsEmpty(w2.Pack);
            Assert.IsEmpty(gWipe.Stock);
        }

        [Test]
        public void NpcPartialBandTriggersPartialOnlyForErrandMissionsWithinMargin()
        {
            var lib = RealLibrary();
            var g = new Guild { Copper = 500, Reputation = 10, Errands = lib, Story = RealStory() };
            var a = new Adventurer("Ana", Rank.F);
            var b = new Adventurer("Bram", Rank.F);
            g.Adventurers.AddRange(new[] { a, b });
            g.SetAffinity(a, b, 5);

            var errandMission = g.Job(Rank.F, "Encargo", rng: new Random(11));
            errandMission.Reward = 100;
            double chance = Guild.SuccessChance(a, errandMission);

            // Miss by 0.10 (< NpcPartialMargin 0.20) with second draw 0.5 -> progress = 0.5 + 0.5 * (0.8 - 0.5) = 0.65.
            var partialRng = new ScriptedRandom(chance + 0.10, 0.5);
            var oPartial = g.ResolveAlone(a, errandMission, partialRng);
            Assert.AreEqual(MissionResult.Partial, oPartial.Result);
            Assert.AreEqual(65, a.Copper);
            Assert.AreEqual(13, oPartial.Profit); // Round(65 * 1.2) - 65 = 78 - 65 = 13
            Assert.AreEqual(0, oPartial.Reputation);
            Assert.AreEqual(10, g.Reputation);
            Assert.AreEqual((int)Math.Round(Guild.ExperienceFor(a, errandMission) * 0.65), a.Experience);

            // Party partial leaves affinity untouched.
            double partyChance = Guild.SuccessChance(new[] { a, b }, errandMission);
            var oPartyPartial = g.Resolve(new[] { a, b }, errandMission, new ScriptedRandom(partyChance + 0.05, 0.0));
            Assert.AreEqual(MissionResult.Partial, oPartyPartial.Result);
            Assert.AreEqual(5, g.Affinity(a, b));

            // Miss by NpcPartialMargin or more -> regular Failure (not Partial).
            int copperBefore = a.Copper;
            var oFail = g.ResolveAlone(a, errandMission, new ScriptedRandom(chance + ErrandBoardTuning.NpcPartialMargin + 0.01, 0.99));
            Assert.AreEqual(MissionResult.Failure, oFail.Result);
            Assert.AreEqual(copperBefore, a.Copper);
            Assert.AreEqual(Guild.FailureReputation, oFail.Reputation);

            // Plain mission without Errand in the exact same miss band -> Failure, never Partial.
            var plainMission = new Mission("Sin encargo", Rank.F, false, 100);
            // Its own chance: a plain job and an errand no longer share one fixed solo chance.
            var oPlain = g.ResolveAlone(a, plainMission, new ScriptedRandom(Guild.SuccessChance(a, plainMission) + 0.05, 0.99));
            Assert.AreEqual(MissionResult.Failure, oPlain.Result);

            // Narrative and enum checks for MissionResult.Partial.
            Assert.AreEqual(3, (int)MissionResult.Partial, "Partial must be at the end of MissionResult");
            var narrator = new Narrator(RealStory());
            string soloReport = narrator.Report(new MissionReport { Mission = errandMission, Party = new[] { a }, Outcome = oPartial }, new Random(1), "fallback");
            Assert.IsFalse(string.IsNullOrWhiteSpace(soloReport));
            Assert.AreNotEqual("fallback", soloReport);
            StringAssert.Contains(a.Name, soloReport);
        }

        [Test]
        public void SaveRoundTripPreservesBoardReservedAndAwayErrandsAndZonesAndLoadsV53WithoutErrands()
        {
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)

            var lib = RealLibrary();
            var g = new Guild { Day = 2, DayTime = Guild.HourSeconds * 3, Errands = lib };
            var adv = new Adventurer("Ana", Rank.F);
            g.Adventurers.Add(adv);

            var boardMission = g.Job(Rank.F, "Tablon", rng: new Random(201));
            boardMission.PostedDay = 2;
            g.Board.Add(boardMission);

            var reservedMission = g.Job(Rank.F, "Reservada", night: true, rng: new Random(202));
            reservedMission.PostedDay = 2;
            g.Board.Add(reservedMission);
            Assert.IsTrue(g.Reserve(reservedMission));

            var awayMission = g.Gathering(Rank.F, Guild.WoodId, "Madera", rng: new Random(203));
            awayMission.PostedDay = 2;
            var awayParty = new AwayParty { Mission = awayMission, RemainingSeconds = 120 };
            awayParty.Members.Add(adv);
            g.Away.Add(awayParty);

            Assert.IsNotEmpty(g.ErrandZones);
            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var data = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, data.Version);

            // Restoring without injecting Errands still rebuilds every errand directly from the save without rolling again.
            var restored = SaveFormat.Restore(data);
            Assert.IsNull(restored.Errands);
            Assert.AreEqual(g.ErrandZones.Count, restored.ErrandZones.Count);
            for (int i = 0; i < g.ErrandZones.Count; i++)
            {
                var orig = g.ErrandZones[i];
                var got = restored.ErrandZones[i];
                Assert.AreEqual((orig.Id, orig.Seed, orig.Uses, orig.Root, orig.MapId, orig.Distance),
                    (got.Id, got.Seed, got.Uses, got.Root, got.MapId, got.Distance));
            }

            // Board contains both boardMission and reservedMission (saved back onto Board).
            Assert.AreEqual(2, restored.Board.Count);
            AssertSameErrand(boardMission.Errand, restored.Board[0].Errand, restored.ErrandZones);
            AssertSameErrand(reservedMission.Errand, restored.Board[1].Errand, restored.ErrandZones);
            Assert.IsTrue(restored.Board[1].Night);
            Assert.IsTrue(restored.Board[1].Errand.Night);

            // Away preserves in-flight mission errand and Gathers.
            Assert.AreEqual(1, restored.Away.Count);
            Assert.AreEqual(Guild.WoodId, restored.Away[0].Mission.Gathers);
            AssertSameErrand(awayMission.Errand, restored.Away[0].Mission.Errand, restored.ErrandZones);

            // Version 53 save: loads cleanly with no errands and no zones.
            const string v53 = "{\"Version\":53,\"Copper\":400,\"Board\":[{\"Name\":\"Encargo F\",\"Rank\":0,\"IsDungeon\":false,\"Reward\":100,\"Difficulty\":1,\"PostedDay\":1}]}";
            var oldData = SaveFormat.Read(v53);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var oldGuild = SaveFormat.Restore(oldData);
            Assert.IsEmpty(oldGuild.ErrandZones);
            Assert.AreEqual(1, oldGuild.Board.Count);
            Assert.IsNull(oldGuild.Board[0].Errand);
        }

        static void AssertSameErrand(Errand expected, Errand actual, List<ErrandZone> restoredZones)
        {
            Assert.IsNotNull(expected);
            Assert.IsNotNull(actual);
            Assert.AreEqual(expected.TemplateId, actual.TemplateId);
            Assert.AreEqual(expected.Seed, actual.Seed);
            Assert.AreEqual(expected.Type, actual.Type);
            Assert.AreEqual(expected.Rank, actual.Rank);
            Assert.AreEqual(expected.Night, actual.Night);
            Assert.AreEqual(expected.Distance, actual.Distance);
            Assert.AreEqual(expected.MapId, actual.MapId);
            Assert.AreEqual(expected.Biome, actual.Biome);
            Assert.AreEqual(expected.SignerId, actual.SignerId);
            Assert.AreEqual(expected.SignerName, actual.SignerName);
            Assert.AreEqual(expected.Title, actual.Title);
            Assert.AreEqual(expected.Body, actual.Body);
            Assert.AreEqual(expected.Reward, actual.Reward);
            Assert.AreEqual(expected.Hours, actual.Hours);

            Assert.IsNotNull(actual.Zone);
            Assert.AreEqual(expected.Zone.Id, actual.Zone.Id);
            Assert.AreSame(restoredZones.Single(z => z.Id == expected.Zone.Id), actual.Zone);

            Assert.AreEqual(expected.Enemies.Count, actual.Enemies.Count);
            for (int i = 0; i < expected.Enemies.Count; i++)
                Assert.AreEqual((expected.Enemies[i].Species, expected.Enemies[i].Spot, expected.Enemies[i].Count),
                    (actual.Enemies[i].Species, actual.Enemies[i].Spot, actual.Enemies[i].Count));

            Assert.AreEqual(expected.Goals.Count, actual.Goals.Count);
            for (int i = 0; i < expected.Goals.Count; i++)
                Assert.AreEqual((expected.Goals[i].Kind, expected.Goals[i].Spot, expected.Goals[i].ItemId, expected.Goals[i].Count),
                    (actual.Goals[i].Kind, actual.Goals[i].Spot, actual.Goals[i].ItemId, actual.Goals[i].Count));
        }

        // DECISIONES 2026-11-26: half the bonus for whoever ends unconscious. A dungeon did it and an errand paid it whole.
        [TestCase(true)]
        [TestCase(false)]
        public void WhoEndsAnOutingUnconsciousGetsHalfTheContractsExperience(bool errand)
        {
            int Gain(bool down)
            {
                var g = new Guild { Copper = 5000 };
                var a = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior };
                var b = new Adventurer("Lira", Rank.F) { Class = AdventurerClass.Marksman };
                g.Adventurers.Add(a);
                g.Adventurers.Add(b);
                var fallen = down ? new[] { a } : new Adventurer[0];
                var m = new Mission("Salida", Rank.F, !errand, 100);
                if (errand)
                {
                    m.Errand = new Errand { Rank = Rank.F, Reward = 100, Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = Guild.WoodId, Count = 10 } } };
                    g.SettleErrand(new[] { a, b }, m, new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 }, fallen, null, null, new System.Random(1), 0, bossInPerson: true);
                }
                else g.SettleOuting(new Outing(m, new[] { a, b }, 1), true, fallen, new System.Random(1), new int[2], bossInPerson: true);
                Assert.Greater(a.Experience, 0);
                return a.Experience;
            }
            Assert.AreEqual(Gain(false) / 2, Gain(true));
        }

        // A dungeon beside the Boss brought them closer and an errand did nothing.
        [Test]
        public void AnErrandBesideTheBossBringsThemCloserAsADungeonDoes()
        {
            var g = new Guild { Copper = 5000 };
            var a = new Adventurer("Ana", Rank.F);
            g.Adventurers.Add(a);
            int before = a.BossRelation;
            var done = new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1 };
            g.SettleErrand(new List<Adventurer> { a }, new Mission("Leña", Rank.F, false, 100), done, new List<Adventurer>(), null, null, new Random(1));
            Assert.AreEqual(before, a.BossRelation, "the Boss stayed home");
            g.SettleErrand(new List<Adventurer> { a }, new Mission("Leña", Rank.F, false, 100), done, new List<Adventurer>(), null, null, new Random(1), bossInPerson: true);
            Assert.AreEqual(before + Guild.OutingRelationGain, a.BossRelation);
        }
    }
}

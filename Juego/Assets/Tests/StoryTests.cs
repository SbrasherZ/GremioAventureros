using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Personality traits, relationships, the narrated reports, the guild's rank and the wall of deeds.
    public class StoryTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json")));

        static NarrativeData Data(params Trait[] traits) => NarrativeData.Parse("{}").With(traits);

        static Adventurer Member(string name, Rank rank = Rank.F, params string[] traits) =>
            new Adventurer(name, rank) { Level = Adventurer.MinLevel(rank) + Guild.ReferenceLevelInTier(rank) - 1, Traits = traits.ToList() };

        static Mission Dungeon(Rank rank = Rank.F) => new Mission("Mazmorra", rank, true, 400);

        [Test]
        public void TraitsComeFromTheSeedNeverExcludeEachOtherAndOlderSavesGetThemFromTheName()
        {
            var g = new Guild { Story = RealData() };
            Assert.AreEqual(16, g.Story.Traits.Count);
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 300; seed++)
            {
                var traits = g.RollTraits(seed);
                Assert.AreEqual(Guild.TraitsPerAdventurer, traits.Count);
                CollectionAssert.AreEqual(traits, g.RollTraits(seed), "same seed, same traits");
                var (a, b) = (g.Story.Find(traits[0]), g.Story.Find(traits[1]));
                Assert.AreNotEqual(a, b);
                Assert.IsFalse(NarrativeData.Excludes(a, b), $"{a.Id} and {b.Id} exclude each other");
                seen.UnionWith(traits);
            }
            Assert.AreEqual(16, seen.Count, "every trait shows up");
            // A viewer: from the user id, whatever their adventurer is called.
            CollectionAssert.AreEqual(g.RollTraits(SaveFormat.StableHash("pepe_77")), g.RollTraits(SaveFormat.StableHash("pepe_77")));

            g.Adventurers.Add(new Adventurer("Aldric"));
            g.Adventurers.Add(new Adventurer("Otro nombre") { ViewerId = "pepe_77" });
            g.Adventurers.Add(new Adventurer("Mira") { Traits = new List<string> { "coward", "glutton" } });
            g.EnsureTraits();
            CollectionAssert.AreEqual(g.RollTraits(SaveFormat.StableHash("Aldric")), g.Adventurers[0].Traits);
            CollectionAssert.AreEqual(g.RollTraits(SaveFormat.StableHash("pepe_77")), g.Adventurers[1].Traits);
            CollectionAssert.AreEqual(new[] { "coward", "glutton" }, g.Adventurers[2].Traits, "traits already given stay");

            var empty = new Guild();
            empty.Adventurers.Add(new Adventurer("Ana"));
            empty.EnsureTraits();
            Assert.IsNull(empty.Adventurers[0].Traits, "without data nobody gets traits, and they can still get them later");
        }

        [Test]
        public void SuccessTraitsApplyOnlyWhenTheirConditionHoldsAndTheTotalIsCapped()
        {
            var g = new Guild { Story = Data(new Trait { Id = "bold", Success = 3, When = "above" }, new Trait { Id = "calm", Success = 2 },
                new Trait { Id = "gloom", Success = -5 }, new Trait { Id = "odd", Success = 5, When = "unknown" }) };
            var own = Dungeon(Rank.F);
            var above = Dungeon(Rank.E);
            var bold = new[] { Member("Ana", Rank.F, "bold") };
            Assert.AreEqual(0, g.SuccessModifier(bold, own), 1e-9);
            var moments = new List<Moment>();
            Assert.AreEqual(0.03, g.SuccessModifier(bold, above, moments), 1e-9);
            Assert.AreEqual("bold", moments.Single().Kind);
            Assert.AreEqual(0, g.SuccessModifier(new[] { Member("Odd", Rank.F, "odd") }, above), 1e-9, "an unknown condition never applies");
            Assert.AreEqual(0, g.SuccessModifier(new[] { Member("Nadie", Rank.F, "missing-id") }, above), 1e-9, "unknown trait ids are ignored");

            var party = Enumerable.Range(0, 4).Select(i => Member("M" + i, Rank.F, "bold", "calm")).ToArray();
            Assert.AreEqual(Guild.TraitSuccessCap, g.SuccessModifier(party, above), 1e-9, "4 × 5 points capped at 8");
            var gloomy = Enumerable.Range(0, 4).Select(i => Member("G" + i, Rank.F, "gloom")).ToArray();
            Assert.AreEqual(-Guild.TraitSuccessCap, g.SuccessModifier(gloomy, own), 1e-9);

            // The final chance moves by the modifier and stays inside 5-95 %.
            var outcome = g.Resolve(party, above, new Random(1));
            Assert.AreEqual(Math.Clamp(Guild.SuccessChance(party, above) + Guild.TraitSuccessCap, 0.05, 0.95), outcome.Chance, 1e-9);
        }

        [Test]
        public void WithoutTraitsEveryDrawIsTheSameAsBefore()
        {
            // Unknown or absent traits: the same seed gives the same results as the rules always did.
            var g = new Guild { Copper = 100000 };
            for (int seed = 0; seed < 50; seed++)
            {
                var plain = new[] { Member("A"), Member("B") };
                var tagged = new[] { Member("A", Rank.F, "nothing"), Member("B", Rank.F, "nothing") };
                var (r1, d1) = g.Resolve(plain, Dungeon(Rank.E), new Random(seed));
                var (r2, d2) = g.Resolve(tagged, Dungeon(Rank.E), new Random(seed));
                Assert.AreEqual(r1, r2);
                Assert.AreEqual(d1.Count, d2.Count);
            }
        }

        [Test]
        public void TheCowardAndAProtectorKeepGearMoreOftenAndTheOutcomeSaysWho()
        {
            var g = new Guild { Story = RealData() };
            int plainLost = 0, cowardLost = 0, coveredLost = 0, cowardSaved = 0, protectorSaved = 0;
            for (int seed = 0; seed < 600; seed++)
            {
                var plain = new Adventurer("Llano") { MainHand = new Weapon { Damage = 1 } };
                if (g.ResolveAlone(plain, Dungeon(Rank.E), new Random(seed)).Result == MissionResult.Defeat) plainLost++;

                var coward = new Adventurer("Miedoso") { MainHand = new Weapon { Damage = 1 }, Traits = new List<string> { "coward" } };
                var o = g.ResolveAlone(coward, Dungeon(Rank.E), new Random(seed));
                if (o.Result == MissionResult.Defeat) cowardLost++;
                if (o.Moments.Any(m => m.Kind == "coward" && m.A == coward && m.Decisive)) { cowardSaved++; Assert.IsNotNull(coward.MainHand); }

                var shield = new Adventurer("Escudo", Rank.E) { Traits = new List<string> { "protector" } };
                var rookie = new Adventurer("Novato") { MainHand = new Weapon { Damage = 1 } };
                var p = g.Resolve(new[] { shield, rookie }, Dungeon(Rank.E), new Random(seed));
                if (p.Defeated.Contains(rookie)) coveredLost++;
                if (p.Moments.Any(m => m.Kind == "protector" && m.A == shield && m.B == rookie && m.Decisive)) protectorSaved++;
            }
            Assert.Less(cowardLost, plainLost * 0.7, $"coward {cowardLost} vs {plainLost}");
            Assert.Greater(cowardSaved, 0);
            Assert.Greater(protectorSaved, 0);
            Assert.Greater(coveredLost, 0);
        }

        [Test]
        public void PreferencesNarrowTheChoiceButNeverLeaveNothing()
        {
            var g = new Guild { Story = RealData() };
            var reckless = Member("Osado", Rank.F, "reckless");
            var proud = Member("Alto", Rank.E, "proud");
            var low = new Mission("Encargo F", Rank.F, false, 100);
            var high = new Mission("Encargo E", Rank.E, false, 200);
            var rng = new Random(4);
            for (int i = 0; i < 30; i++)
            {
                Assert.AreSame(high, g.Choose(reckless, new List<Mission> { low, high }, rng, out var by));
                Assert.AreEqual("reckless", by.Trait.Id);
                Assert.AreSame(low, g.Choose(reckless, new List<Mission> { low }, rng, out by), "nothing above: takes what there is");
                Assert.IsNull(by.Trait);
                Assert.AreSame(high, g.Choose(proud, new List<Mission> { low, high }, rng, out _), "the proud one never goes below their rank");
            }
            var careful = new Guild { Story = Data(new Trait { Id = "careful", Prefer = "notAbove" }, new Trait { Id = "greedy", Prefer = "reward" }) };
            var picked = new HashSet<Mission>();
            for (int i = 0; i < 40; i++) picked.Add(careful.Choose(Member("Cauta", Rank.F, "careful"), new List<Mission> { low, high }, rng, out _));
            CollectionAssert.AreEquivalent(new[] { low }, picked, "never above their rank while something else is there");
            Assert.AreSame(high, careful.Choose(Member("Paga", Rank.F, "greedy"), new List<Mission> { low, high }, rng, out _), "the best paid");
            Assert.AreSame(low, careful.Choose(Member("Ambos", Rank.F, "careful", "greedy"), new List<Mission> { low, high }, rng, out _),
                "two preferences narrow one after the other");
            picked.Clear();
            for (int i = 0; i < 40; i++) picked.Add(g.Choose(Member("Nadie"), new List<Mission> { low, high }, rng, out _));
            Assert.AreEqual(2, picked.Count, "no preference: any");
        }

        [Test]
        public void RelationshipsGrowWithSharedMissionsAndGiveASmallCappedBonus()
        {
            var g = new Guild { Copper = 1000000, Story = RealData() };
            var (coward, protector) = (Member("Ana", Rank.E, "coward"), Member("Bruno", Rank.E, "protector")); // they like each other
            var (reckless, doomsayer) = (Member("Ceci", Rank.E, "reckless"), Member("Dani", Rank.E, "doomsayer")); // they clash
            g.Adventurers.AddRange(new[] { coward, protector, reckless, doomsayer });
            var friendsMet = false;
            var rng = new Random(9);
            for (int i = 0; i < 30; i++)
            {
                var o = g.Resolve(new[] { coward, protector }, Dungeon(Rank.F), rng);
                friendsMet |= o.Moments.Any(m => m.Kind == Guild.NewFriends);
                g.Resolve(new[] { reckless, doomsayer }, Dungeon(Rank.F), rng);
            }
            Assert.GreaterOrEqual(g.Affinity(coward, protector), Guild.FriendAffinity);
            Assert.AreEqual(g.Affinity(coward, protector), g.Affinity(protector, coward), "one number per pair");
            Assert.IsTrue(friendsMet, "crossing into friendship is a moment");
            Assert.LessOrEqual(g.Affinity(reckless, doomsayer), Guild.RivalAffinity);

            var moments = new List<Moment>();
            Assert.AreEqual(Guild.RelationSuccess, g.SuccessModifier(new[] { coward, protector }, Dungeon(Rank.E), moments), 1e-9);
            Assert.IsTrue(moments.Any(m => m.Kind == Guild.Friends));
            Assert.AreEqual(-Guild.RelationSuccess + 0.01, g.SuccessModifier(new[] { reckless, doomsayer }, Dungeon(Rank.E)), 1e-9, "rivals, plus the doomsayer's potions");

            // Six pairs of friends in a full party still add only the relationship cap.
            var four = Enumerable.Range(0, 4).Select(i => Member("F" + i, Rank.E)).ToArray();
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) g.SetAffinity(four[i], four[j], 90);
            Assert.AreEqual(Guild.RelationSuccessCap, g.SuccessModifier(four, Dungeon(Rank.E)), 1e-9);
            Assert.AreEqual(Guild.MaxAffinity, Clamp(g, four[0], four[1], 500));

            g.Forget(coward);
            Assert.AreEqual(0, g.Affinity(coward, protector), "someone who leaves takes their relationships along");
        }

        static int Clamp(Guild g, Adventurer a, Adventurer b, int value) { g.SetAffinity(a, b, value); return g.Affinity(a, b); }

        [Test]
        public void TheGluttonSpendsAtTheGuildTavernOnlyIfThereIsOneAndMoneyIsKept()
        {
            for (int tavern = 0; tavern < 2; tavern++)
                for (int seed = 0; ; seed++)
                {
                    var g = new Guild { Copper = 10000, Story = RealData() };
                    if (tavern == 1) g.Build(Building.Tavern);
                    int before = g.Copper;
                    var glutton = new Adventurer("Gula") { Gear = 5, Traits = new List<string> { "glutton" } };
                    var o = g.ResolveAlone(glutton, new Mission("Encargo", Rank.F, false, 100), new Random(seed));
                    if (o.Result != MissionResult.Success) continue;
                    int contract = (int)Math.Round(100 * (1 + g.Commission));
                    Assert.AreEqual(before + contract, g.Copper + glutton.Copper, "no copper made or lost");
                    Assert.AreEqual(tavern == 1 ? 10 : 0, o.Tavern);
                    Assert.AreEqual(100 - o.Tavern, glutton.Copper);
                    Assert.AreEqual(tavern == 1, o.Moments.Any(m => m.Kind == "glutton"));
                    break;
                }
        }

        [Test]
        public void TheGuildRisesWithItsRecordAndTheRankUnlocksDungeonsAndLoans()
        {
            var g = new Guild { Copper = 1000000 };
            Assert.AreEqual((Rank.F, Rank.F, 500, 600), (g.Rank, g.MaxDungeonRank, g.Loan, g.DebtPerLoan), "rank F: the old loan");
            for (int i = 1; i < Guild.RankThresholds.Length; i++)
                Assert.Greater(Guild.RankThresholds[i], Guild.RankThresholds[i - 1]);

            // Reputation from results: a job of its tier, twice for a dungeon, more for an ascension; failures cost a little.
            int Rep(Mission m, Adventurer[] party, MissionResult wanted)
            {
                for (int seed = 0; ; seed++)
                {
                    var t = new Guild { Copper = 100000 };
                    var copy = party.Select(a => new Adventurer(a.Name, a.Rank) { Level = a.Level, Gear = a.Gear }).ToArray();
                    var o = m.IsDungeon ? t.Resolve(copy, m, new Random(seed)) : t.ResolveAlone(copy[0], m, new Random(seed));
                    if (o.Result == wanted) return o.Reputation;
                }
            }
            Assert.AreEqual(1, Rep(new Mission("Encargo", Rank.F, false, 100), new[] { Member("A") }, MissionResult.Success));
            Assert.AreEqual(2, Rep(new Mission("Encargo", Rank.E, false, 100), new[] { Member("A", Rank.E) }, MissionResult.Success));
            Assert.AreEqual(4, Rep(Dungeon(Rank.E), new[] { Member("A", Rank.E) }, MissionResult.Success));
            var ready = Enumerable.Range(0, 2).Select(i => new Adventurer("R" + i) { Level = 15, MainHand = new Weapon { Damage = 30 } }).ToArray();
            Assert.AreEqual(2 + Guild.AscensionReputation, Rep(new Mission("Ascenso", Rank.F, true, 400, Guild.AscensionDifficulty) { IsAscension = true }, ready, MissionResult.Success));
            Assert.AreEqual(Guild.FailureReputation, Rep(new Mission("Encargo", Rank.F, false, 100), new[] { Member("A") }, MissionResult.Failure));
            Assert.AreEqual(Guild.DefeatReputation, Rep(Dungeon(Rank.E), new[] { new Adventurer("Osado") }, MissionResult.Defeat));

            Assert.IsFalse(g.Earn(Guild.RankThresholds[1] - 1));
            g.PartyRefused();
            Assert.AreEqual(Guild.RankThresholds[1] - 2, g.Reputation);
            Assert.IsTrue(g.Earn(2), "reaching the threshold promotes");
            Assert.AreEqual((Rank.E, Rank.E, 1000), (g.Rank, g.MaxDungeonRank, g.Loan));
            Assert.Greater(g.DebtPerLoan, g.Loan);
            Assert.Less(g.LoanInterest, 20);
            g.Earn(-1000);
            Assert.AreEqual((0, Rank.E), (g.Reputation, g.Rank), "reputation never below zero; the charter is never taken away");
            g.Earn(1000000);
            Assert.AreEqual(Rank.S, g.Rank);
            Assert.AreEqual(Guild.RankThresholds[(int)Rank.S], g.NextRankReputation);
            Assert.IsTrue(g.TakeLoan());
            Assert.AreEqual(g.DebtPerLoan, g.Debt);
        }

        [Test]
        public void TheWallKeepsFirstAscensionsAndMakesRoomForNewDeeds()
        {
            var g = new Guild();
            Assert.IsTrue(g.Record(DeedKind.Ascension, Rank.E, "Primer ascenso a E"));
            Assert.IsFalse(g.Record(DeedKind.Ascension, Rank.E, "Otro ascenso a E"), "only the first to each rank");
            for (int i = 0; i < Guild.MaxDeeds + 10; i++) g.Record(DeedKind.Loss, Rank.F, $"Pérdida {i}");
            Assert.AreEqual(Guild.MaxDeeds, g.Deeds.Count);
            Assert.AreEqual("Primer ascenso a E", g.Deeds[0].Text, "first ascensions stay");
            Assert.AreEqual($"Pérdida {Guild.MaxDeeds + 9}", g.Deeds.Last().Text);
        }

        [Test]
        public void SaveKeepsTraitsRelationsRankAndDeedsAndOlderSavesMigrate()
        {
            var g = new Guild { Copper = 10, Story = RealData() };
            var (a, b, c) = (Member("Ana", Rank.F, "coward", "glutton"), Member("Bruno", Rank.F, "loner"), Member("Ceci"));
            g.Adventurers.AddRange(new[] { a, b, c });
            g.SetAffinity(a, b, 42);
            g.SetAffinity(c, a, -17);
            g.Earn(200);
            g.Record(DeedKind.Find, Rank.E, "Ana halló «Valdris»");
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            CollectionAssert.AreEqual(a.Traits, r.Adventurers[0].Traits);
            CollectionAssert.AreEqual(b.Traits, r.Adventurers[1].Traits);
            Assert.AreEqual(42, r.Affinity(r.Adventurers[0], r.Adventurers[1]));
            Assert.AreEqual(-17, r.Affinity(r.Adventurers[0], r.Adventurers[2]));
            Assert.AreEqual(0, r.Affinity(r.Adventurers[1], r.Adventurers[2]));
            Assert.AreEqual((200, Rank.D), (r.Reputation, r.Rank));
            Assert.AreEqual("Ana halló «Valdris»", r.Deeds.Single().Text);

            // Version 5: no traits, no rank. Traits come from the name once the data is there; the guild starts at F.
            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":5,\"Adventurers\":[{\"Name\":\"Aldric\"},{\"Name\":\"X\",\"ViewerId\":\"pepe\"}]}"));
            Assert.IsNull(old.Adventurers[0].Traits);
            Assert.AreEqual((0, Rank.F), (old.Reputation, old.Rank));
            old.Story = g.Story;
            old.EnsureTraits();
            CollectionAssert.AreEqual(g.RollTraits(SaveFormat.StableHash("Aldric")), old.Adventurers[0].Traits);
            CollectionAssert.AreEqual(g.RollTraits(SaveFormat.StableHash("pepe")), old.Adventurers[1].Traits);

            // Hand-edited nonsense is dropped or clamped, not trusted.
            var odd = SaveFormat.Restore(SaveFormat.Read("{\"Version\":6,\"GuildRank\":42,\"Reputation\":-5,\"Adventurers\":[{\"Name\":\"A\"}],"
                + "\"Relations\":[{\"A\":0,\"B\":7,\"Affinity\":50},{\"A\":0,\"B\":0,\"Affinity\":50},null],\"Deeds\":[{\"Kind\":9,\"Text\":\"?\"},null]}"));
            Assert.AreEqual((Rank.S, 0), (odd.Rank, odd.Reputation));
            Assert.IsEmpty(odd.Relations().ToList());
            Assert.IsEmpty(odd.Deeds);
        }

        [Test]
        public void TheNarrativeFileLoadsAndEveryLineIsWellFormed()
        {
            var data = RealData();
            Assert.AreEqual(210, data.Reports.Count, "168 from the draft plus the additions, and 10 for the night contracts");
            Assert.AreEqual(data.Reports.Count, data.Reports.Select(t => t.Id).Distinct().Count(), "ids are unique");
            int usable = data.Reports.Count(Narrator.Usable);
            UnityEngine.Debug.Log($"[QA] narrative: {data.Reports.Count} templates, {usable} usable now, {data.Traits.Count} traits, {data.Chatter.Count} chatter lines");
            Assert.Greater(usable, 120);
            var awaited = new[] { "J", "X", "V", "idolo" }; // bosses, resources, the Crown's scout, the admirer's idol: content still to come
            foreach (var t in data.Reports.Concat<object>(data.Chatter))
            {
                string text = t is ReportTemplate r ? r.Text : ((ChatterLine)t).Text;
                foreach (Match m in Regex.Matches(text, @"\{([^{}]*)\}"))
                    Assert.IsTrue(Narrator.KnownSlots.Contains(m.Groups[1].Value) || awaited.Contains(m.Groups[1].Value), $"unknown slot in «{text}»");
                StringAssert.DoesNotMatch(@"\b(tomá|contá|revisá|descansá|vos)\b", text, "neutral Spanish, no voseo");
            }
            foreach (var t in data.Reports.Where(t => t.Situation == "trait"))
                Assert.IsNotNull(t.Moment, t.Id);
            foreach (var trait in data.Traits)
            {
                Assert.IsTrue(data.Reports.Any(t => t.Moment == trait.Id && Narrator.Usable(t)), $"{trait.Id} has no usable report line");
                Assert.IsTrue(data.Chatter.Any(c => c.Trait == trait.Id), $"{trait.Id} has no chatter");
                foreach (var id in (trait.Likes ?? new string[0]).Concat(trait.Clashes ?? new string[0]).Concat(trait.Excludes ?? new string[0]))
                    Assert.IsNotNull(data.Find(id), $"{trait.Id} refers to unknown trait {id}");
            }
            foreach (var c in data.Chatter) Assert.LessOrEqual(c.Text.Length, 60, c.Text);
            foreach (var situation in new[] { "success", "success_close", "failure", "defeat", "ascension", "ascension_failed", "loot", "loot_rare", "level" })
                Assert.IsTrue(data.Reports.Any(t => t.Situation == situation && Narrator.Usable(t)), situation);
        }

        [Test]
        public void MissingOrBrokenDataFallsBackToThePlainLine()
        {
            Assert.Catch(() => NarrativeData.Parse("{ esto no es json"));
            Assert.Throws<SerializationException>(() => NarrativeData.Parse("null"));
            var partial = NarrativeData.Parse("{\"Traits\":[null,{\"Name\":\"sin id\"}],\"Reports\":[null,{\"Situation\":\"success\"},{\"Situation\":\"success\",\"Text\":\"{Z} raro\"}]}");
            Assert.IsEmpty(partial.Traits);
            Assert.AreEqual(1, partial.Reports.Count, "entries without text are dropped");

            var party = new[] { Member("Ana") };
            var report = new MissionReport { Mission = new Mission("Encargo", Rank.F, false, 100), Party = party, Outcome = new Outcome { Result = MissionResult.Success, Chance = 0.9 } };
            Assert.AreEqual("plano", new Narrator(NarrativeData.Empty).Report(report, new Random(1), "plano"));
            Assert.AreEqual("plano", new Narrator(partial).Report(report, new Random(1), "plano"), "a line with a slot nobody fills is never told");
            Assert.AreEqual(Guild.TraitsPerAdventurer, new Guild { Story = RealData() }.RollTraits(1).Count);
            Assert.IsEmpty(new Guild().RollTraits(1), "no data, no traits");
        }

        [Test]
        public void SlotsFillWithAgreementAndNamesAsWritten()
        {
            var slots = new Dictionary<string, string> { ["A"] = "xXDarkoXx", ["M"] = "el camino del molino", ["el_E"] = "la araña tejedora", ["G"] = "Ana e Iris" };
            Assert.AreEqual("xXDarkoXx volvió del camino del molino.", Narrator.Fill("{A} volvió de {M}.", slots));
            Assert.AreEqual("El camino del molino ganó. La araña tejedora festeja.", Narrator.Fill("{M} ganó. {El_E} festeja.", slots));
            Assert.AreEqual("Pelearon con la araña tejedora.", Narrator.Fill("Pelearon con {el_E}.", slots));
            Assert.IsNull(Narrator.Fill("{A} y {B}", slots), "a missing slot makes the line unusable");
            Assert.AreEqual("Ana, Bruno e Iris", Narrator.Names(new[] { new Adventurer("Ana"), new Adventurer("Bruno"), new Adventurer("Iris") }));
            Assert.AreEqual("Ana y Hielo", Narrator.Names(new[] { new Adventurer("Ana"), new Adventurer("Hielo") }));
        }

        [Test]
        public void ReportsMatchWhatHappenedAndTellTheMomentsThatApplied()
        {
            var data = RealData();
            var narrator = new Narrator(data);
            var rng = new Random(12);
            int ruleLines = 0, reports = 0;
            var situationsSeen = new HashSet<string>();
            for (int i = 0; i < 400; i++)
            {
                var g = new Guild { Copper = 1000000, Story = data };
                g.Build(Building.Tavern);
                int size = 1 + rng.Next(4);
                var party = Enumerable.Range(0, size).Select(k => new Adventurer("A" + k) { Level = 8, Traits = g.RollTraits(rng.Next()),
                    MainHand = new Weapon { Damage = 4 }, ViewerId = k == 0 && rng.Next(3) == 0 ? "viewer" : null }).ToArray();
                for (int x = 0; x < size; x++) for (int y = x + 1; y < size; y++) g.SetAffinity(party[x], party[y], rng.Next(-80, 81));
                var m = size == 1 && rng.Next(2) == 0 ? new Mission("Encargo", (Rank)rng.Next(2), false, 100) : Dungeon((Rank)rng.Next(2));
                var o = m.IsDungeon ? g.Resolve(party, m, rng) : g.ResolveAlone(party[0], m, rng);
                var r = new MissionReport { Mission = m, Party = party, Outcome = o };
                if (o.Result == MissionResult.Success)
                    foreach (var a in party)
                    {
                        var w = g.DistributeLoot(a, m, rng, o);
                        if (w != null) r.Found.Add((a, "Espada de prueba", w.Rarity, w.Rarity.ToString()));
                    }
                foreach (var a in o.Defeated) r.Lost.Add((a, "Espada vieja"));

                string text = narrator.Report(r, new Random(i), "plano");
                reports++;
                Assert.AreNotEqual("plano", text, "the real data always has a line");
                Assert.IsFalse(text.Contains("{") || text.Contains("}"), text);
                var main = narrator.LastUsed[0];
                situationsSeen.Add(main.Situation);
                string[] allowed = o.Result == MissionResult.Success ? new[] { "success", "success_close" }
                    : o.Result == MissionResult.Defeat ? new[] { "defeat", "failure" } : new[] { "failure" };
                CollectionAssert.Contains(allowed, main.Situation, text);
                string key = o.Result == MissionResult.Success ? "success" : o.Result == MissionResult.Failure ? "failure" : "defeat";
                foreach (var t in narrator.LastUsed)
                {
                    if (!string.IsNullOrEmpty(t.Results)) StringAssert.Contains(key, t.Results, text);
                    if (t.Party == "solo") Assert.AreEqual(1, size, text);
                    if (t.Party == "group") Assert.Greater(size, 1, text);
                    if (t.Rule)
                    {
                        ruleLines++;
                        Assert.IsTrue(o.Moments.Any(x => x.Kind == t.Moment), $"{t.Id} told without its rule applying: {text}");
                    }
                }
                Assert.AreEqual(new Narrator(data).Report(r, new Random(i), "plano"), new Narrator(data).Report(r, new Random(i), "plano"), "same data and seed, same report");
            }
            Assert.Greater(narrator.TraitLines + narrator.RelationLines, reports / 10, "moments are told");
            Assert.Greater(ruleLines, 0);
            UnityEngine.Debug.Log($"[QA] {reports} reports: trait lines {narrator.TraitLines}, relation lines {narrator.RelationLines}, flavour {narrator.FlavorLines}, rule lines {ruleLines}");
        }

        // A night contract happens in the night's places, against the night's creatures, and its report says so; a day one never does.
        [Test]
        public void NightContractsAreToldWithTheNightsLinesPlacesAndEnemies()
        {
            var data = RealData();
            var g = new Guild { Story = data };
            var narrator = new Narrator(data);
            var party = new[] { Member("Ana"), Member("Iris") };
            var samples = new List<string>();
            foreach (bool night in new[] { true, false })
                foreach (var m in new[] { g.Dungeon(Rank.F, 1, "Mazmorra", night), g.Dungeon(Rank.E, 1, "Mazmorra", night), g.Job(Rank.F, "Encargo", night) })
                    for (int seed = 0; seed < 40; seed++)
                    {
                        var result = (MissionResult)(seed % 3);
                        var haul = g.Gather(m, m.IsDungeon ? 2 : 1, result, new Random(seed));
                        Assert.AreEqual(night, haul.Place.Night, $"{haul.Place.Name} for a {(night ? "night" : "day")} contract");
                        // Since 2026-12-27 the night also finds goblins asleep and skeletons, of the kind the contract says.
                        if (night) Assert.AreEqual(m.NightFoe, haul.Enemy.NightKind, $"{haul.Enemy.One} for a night contract");
                        else Assert.IsFalse(haul.Enemy.Night, $"{haul.Enemy.One} for a day contract");
                        var who = m.IsDungeon ? party : new[] { party[0] };
                        var r = new MissionReport { Mission = m, Party = who, Outcome = new Outcome { Result = result, Chance = 0.8 }, Haul = haul };
                        if (result == MissionResult.Defeat) r.Lost.Add((who[0], "Espada vieja"));
                        string text = narrator.Report(r, new Random(seed), "plano");
                        Assert.AreNotEqual("plano", text);
                        Assert.AreEqual(night, narrator.LastUsed[0].Night, $"main line of a {(night ? "night" : "day")} contract: {text}");
                        Assert.IsTrue(night || narrator.LastUsed.TrueForAll(t => !t.Night), text);
                        if (night && samples.Count < 6 && seed % 7 == 0) samples.Add(text);
                    }
            foreach (var s in samples) UnityEngine.Debug.Log("[QA] night report: " + s);
        }

        [Test]
        public void ChatterComesFromTheTraitsAndStaysShort()
        {
            var narrator = new Narrator(RealData());
            var rng = new Random(3);
            var lines = Enumerable.Range(0, 50).Select(_ => narrator.Chatter(new[] { "coward" }, "board", rng)).ToList();
            CollectionAssert.Contains(lines, "¿Alguna sin monstruos?");
            Assert.IsTrue(lines.All(l => l != null && l.Length <= 60));
            Assert.AreEqual("¡Rango E!", Enumerable.Range(0, 30).Select(_ => narrator.Chatter(new string[0], "ascension", rng, new Dictionary<string, string> { ["K"] = "E" })).First(l => l.StartsWith("¡")));
            Assert.IsNull(narrator.Chatter(new[] { "coward" }, "nothing", rng));
            Assert.IsNull(new Narrator(NarrativeData.Empty).Chatter(new[] { "coward" }, "board", rng));
        }
    }

    static class NarrativeDataTestExtensions
    {
        public static NarrativeData With(this NarrativeData d, params Trait[] traits) { d.Traits.AddRange(traits); return d; }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using Random = System.Random;

namespace AdventurersGuild.Tests
{
    public class MissionChoiceTests
    {
        const int Draws = 2000;

        static NarrativeData RealData([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "..", "Resources", "Narrativa.json")));

        static Guild NewGuild() => new Guild { Story = RealData(), Day = 10 };

        static Adventurer Member(params string[] traits) => new Adventurer("Ana") { Copper = 1000, Traits = traits.ToList() };

        static Mission Job(string name, int reward, int posted = 10) => new Mission(name, Rank.F, false, reward) { PostedDay = posted };
        static Mission Dungeon(string name, int reward = 400) => new Mission(name, Rank.F, true, reward) { PostedDay = 10 };

        static double Share(Guild g, Adventurer a, List<Mission> options, Mission of)
        {
            var rng = new Random(7);
            int taken = 0;
            for (int i = 0; i < Draws; i++) if (g.Choose(a, options, rng, out MissionReason _) == of) taken++;
            return taken / (double)Draws;
        }

        static MissionReason ReasonWhenTaken(Guild g, Adventurer a, List<Mission> options, Mission of)
        {
            for (int seed = 0; seed < 500; seed++)
                if (g.Choose(a, options, new Random(seed), out MissionReason why) == of) return why;
            Assert.Fail($"{of.Name} was never taken");
            return null;
        }

        [Test]
        public void PayWeighsMoreForTheGreedyAndThePoorAndNobodyIgnoresTheCheapJob()
        {
            var g = NewGuild();
            var cheap = Job("Barato", 80);
            var dear = Job("Caro", 240);
            var board = new List<Mission> { cheap, dear };
            var poor = Member();
            poor.Copper = 0;
            double plain = Share(g, Member(), board, dear);
            Assert.Greater(plain, 0.6);
            Assert.Greater(Share(g, Member("greedy"), board, dear), plain);
            Assert.Greater(Share(g, poor, board, dear), plain);
            Assert.Greater(Share(g, Member(), board, cheap), 0.05, "a cheap job still gets taken");
            Assert.AreEqual(ChoiceReason.Pay, ReasonWhenTaken(g, Member(), board, dear).Kind);
            Assert.AreEqual(240, ReasonWhenTaken(g, Member(), board, dear).Copper);
            Assert.AreEqual(ChoiceReason.Poor, ReasonWhenTaken(g, poor, board, dear).Kind);
        }

        [Test]
        public void ACowardKeepsToJobsAndDaylightAndTheRestDoNot()
        {
            var g = NewGuild();
            var job = Job("Encargo", 130);
            var dungeon = Dungeon("Mazmorra");
            var night = Job("Nocturno", 130);
            night.Night = true;
            Assert.Less(Share(g, Member("coward"), new List<Mission> { job, dungeon }, dungeon),
                Share(g, Member(), new List<Mission> { job, dungeon }, dungeon) / 2);
            Assert.Less(Share(g, Member("coward"), new List<Mission> { job, night }, night), Share(g, Member(), new List<Mission> { job, night }, night));
        }

        [Test]
        public void TheLoyalTakesWhatIsAboutToExpire()
        {
            var g = NewGuild();
            var today = Job("Hoy", 100, posted: 10);
            var last = Job("Vence", 100, posted: 9);
            var board = new List<Mission> { today, last };
            Assert.Greater(Share(g, Member("loyal"), board, last), Share(g, Member(), board, last));
            Assert.Greater(Share(g, Member(), board, last), 0.6);
            Assert.AreEqual(ChoiceReason.Expiring, ReasonWhenTaken(g, Member(), board, last).Kind);
        }

        // Two dungeons alike in everything but their place.
        static (Mission feared, Mission other) TwoPlaces(Guild g)
        {
            var a = Dungeon("Mazmorra 0");
            for (int i = 1; i < 100; i++)
            {
                var b = Dungeon("Mazmorra " + i);
                if (g.PlaceOf(b) != g.PlaceOf(a)) return (a, b);
            }
            Assert.Fail("every dungeon is in the same place");
            return default;
        }

        [Test]
        public void ThePlaceWhereItNearlyDiedIsAvoidedExceptByWhoeverWantsRevenge()
        {
            var g = NewGuild();
            var (feared, other) = TwoPlaces(g);
            var board = new List<Mission> { feared, other };
            string place = g.PlaceOf(feared).Name;

            var hurt = Member();
            hurt.Memories.Add(MemoryKind.NearDeath, null, place, 9, Feeling.Fear, MemoryWeights.NearDeath);
            Assert.Less(Share(g, hurt, board, feared), 0.1);
            var why = ReasonWhenTaken(g, hurt, board, other);
            Assert.AreEqual((ChoiceReason.Avoids, place), (why.Kind, why.Place));

            var proud = Member("proud");
            proud.Memories.Add(MemoryKind.MissionLost, null, place, 9, Feeling.Shame, MemoryWeights.MissionLost);
            Assert.Greater(Share(g, proud, board, feared), 0.8);

            var told = Member();
            told.Memories.HearFrom(hurt.Memories.Entries[0], "Bruno", new Random(1));
            double hearsay = Share(g, told, board, feared);
            Assert.Greater(hearsay, Share(g, hurt, board, feared), "less than what was lived");
            Assert.Less(hearsay, 0.4);
            why = ReasonWhenTaken(g, told, board, other);
            Assert.AreEqual((ChoiceReason.Hearsay, "Bruno"), (why.Kind, why.Teller));
        }

        [Test]
        public void AContractKeepsItsPlaceThroughABloodMoonAndItIsWhatIsRemembered()
        {
            var g = NewGuild();
            var m = Dungeon("Limpiar mazmorra de rango F");
            var place = g.PlaceOf(m);
            CollectionAssert.Contains(g.Story.PlacesFor(m), place);
            g.EmpowerForBloodMoon(m);
            Assert.AreSame(place, g.PlaceOf(m));
            Assert.AreSame(place, g.Gather(m, 1, MissionResult.Success, new Random(1)).Place);

            var a = Member();
            g.ResolveAlone(a, m, new Random(3));
            Assert.IsTrue(a.Memories.Entries.Any(x => x.Place == place.Name));
            Assert.IsFalse(a.Memories.Entries.Any(x => x.Place == m.Name));
            Assert.Greater(Enumerable.Range(0, 60).Select(i => g.PlaceOf(Dungeon("M" + i))).Distinct().Count(), 2, "contracts are spread over the places");
        }

        // A month of the Crown's own contracts, taken alone or judged with company, by one adventurer of each trait.
        [Test]
        public void InAMonthEveryKindOfContractIsTakenAndNoneTakesOver()
        {
            var g = NewGuild();
            g.Day = 0;
            var rng = new Random(5);
            string Name(Rank rank, bool dungeon, bool night) => $"{(dungeon ? "Mazmorra" : "Encargo")}{(night ? " de noche" : "")} {rank}";
            var traits = g.Story.Traits.Select(t => t.Id).ToList();
            var taken = new Dictionary<string, int>();
            var offered = new Dictionary<string, int>();
            string Kind(Mission m) => (m.IsDungeon ? "dungeon" : m.Gathers != null ? "gather" : "job") + (m.Night ? " night" : "");
            g.Advance(0, rng, Name);
            for (int day = 0; day < 30; day++)
            {
                foreach (int hour in new[] { 10, 23 })
                {
                    g.DayTime = Guild.TimeAt(hour);
                    var board = g.Board.FindAll(m => !m.IsAscension && m.Rank == Rank.F && g.Available(m));
                    if (board.Count < 2) continue;
                    foreach (var m in board) offered[Kind(m)] = offered.GetValueOrDefault(Kind(m)) + 1;
                    foreach (var t in traits)
                    {
                        var a = Member(t);
                        a.Copper = rng.Next(200);
                        var chosen = g.Choose(a, board, rng, out MissionReason _);
                        if (Guild.IsNightDuty(chosen)) board.Remove(chosen); // the first to read the board takes it, as in the game
                        string kind = Kind(chosen);
                        taken[kind] = taken.GetValueOrDefault(kind) + 1;
                    }
                }
                g.DayTime = Guild.TimeAt(23);
                g.Advance(Guild.DaySeconds - g.DayTime + 1, rng, Name);
            }
            int all = taken.Values.Sum(), papers = offered.Values.Sum();
            string shares = string.Join(", ", offered.Select(o => $"{o.Key}: {100.0 * taken.GetValueOrDefault(o.Key) / all:F0} % taken, {100.0 * o.Value / papers:F0} % of the board"));
            System.Console.WriteLine("[QA] a month of contracts: " + shares);
            Assert.GreaterOrEqual(offered.Count, 3, shares);
            foreach (var kind in offered.Keys)
            {
                Assert.Greater(taken.GetValueOrDefault(kind), 0, $"nobody took any {kind} ({shares})");
                Assert.Less(taken.GetValueOrDefault(kind) / (double)all, 0.75, shares);
            }
        }

        // Hardcore: a report is told of those who came back.
        [Test]
        public void TheReportDoesNotBringTheDeadHome()
        {
            var narrator = new Narrator(RealData());
            for (int seed = 0; seed < 300; seed++)
            {
                var p = new[] { new Adventurer("Ana"), new Adventurer("Beto"), new Adventurer("Caro") };
                var o = new Outcome { Result = MissionResult.Defeat };
                o.Defeated.Add(p[1]);
                o.Dead.Add(p[1]);
                var r = new MissionReport { Mission = new Mission("Mazmorra", Rank.F, true, 100, 1), Party = p, Outcome = o };
                StringAssert.DoesNotContain("Beto", narrator.Report(r, new Random(seed), null));
                o.Dead.AddRange(new[] { p[0], p[2] });
                Assert.IsNull(narrator.Report(r, new Random(seed), null), "nobody came back to tell it");
            }
        }

        [Test]
        public void EveryReasonHasLinesForAnyoneWithTheirSlotsFilled()
        {
            var narrator = new Narrator(RealData());
            foreach (ChoiceReason kind in System.Enum.GetValues(typeof(ChoiceReason)))
            {
                if (kind is ChoiceReason.None or ChoiceReason.Trait or ChoiceReason.Goal or ChoiceReason.Mood) continue; // the last two: DriveTests
                var why = new MissionReason(kind, place: "la Cueva de Goteo", teller: kind == ChoiceReason.Hearsay ? "Bruno" : null, copper: 28);
                var lines = Enumerable.Range(0, 200).Select(i => narrator.Chatter(new string[0], why.Moment, new Random(i), why.Slots())).Distinct().ToList();
                Assert.GreaterOrEqual(lines.Count, 3, why.Moment);
                Assert.IsTrue(lines.All(l => l != null && !l.Contains("{")), why.Moment);
            }
        }
    }
}

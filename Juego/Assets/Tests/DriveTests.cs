using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using Random = System.Random;

namespace AdventurersGuild.Tests
{
    public class DriveTests
    {
        static NarrativeData RealData([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "..", "Resources", "Narrativa.json")));

        static Guild With(params Adventurer[] who)
        {
            var g = new Guild { Story = RealData(), Day = 10 };
            g.Adventurers.AddRange(who);
            return g;
        }

        static Adventurer Member(string name, params string[] traits) => new Adventurer(name) { Copper = 1000, Traits = traits.ToList() };
        static Mission Dungeon(string name = "Mazmorra") => new Mission(name, Rank.F, true, 400) { PostedDay = 10 };
        static Mission Job(string name = "Encargo") => new Mission(name, Rank.F, false, 130) { PostedDay = 10 };
        static string Name(Rank rank, bool dungeon, bool night) => $"{(dungeon ? "Mazmorra" : "Encargo")}{(night ? " de noche" : "")} {rank}";
        static void NextDawn(Guild g) => g.Advance(Guild.DaySeconds - g.DayTime + 1, new Random(g.Day), Name);

        static double Share(Guild g, Adventurer a, List<Mission> options, Mission of)
        {
            var rng = new Random(7);
            return Enumerable.Range(0, 1500).Count(_ => g.Choose(a, options, rng, out MissionReason _) == of) / 1500.0;
        }

        // A mission resolved with the wanted ending, whatever the odds.
        static void Resolve(Guild g, Adventurer a, Mission m, bool win)
        {
            for (int seed = 0; seed < 3000; seed++)
            {
                double roll = new Random(seed).NextDouble();
                if (win ? roll < 0.01 : roll > 0.99) { g.ResolveAlone(a, m, new Random(seed)); return; }
            }
            Assert.Fail("no seed");
        }

        [Test]
        public void ARefusalAngersForSomeHoursAndTheSpitefulForLonger()
        {
            var plain = Member("Ana");
            var spiteful = Member("Bruno", "spiteful");
            var g = With(plain, spiteful);
            g.NoteRejected(plain);
            g.NoteRejected(spiteful);
            Assert.AreEqual(Mood.Angry, g.MoodOf(plain));
            g.DayTime += (DriveTuning.AngryHours + 1) * Guild.HourSeconds;
            Assert.AreEqual(Mood.None, g.MoodOf(plain));
            Assert.AreEqual(Mood.Angry, g.MoodOf(spiteful));
        }

        [Test]
        public void TheStrongestFeelingStays()
        {
            var a = Member("Ana");
            var friend = Member("Bruno");
            var g = With(a, friend);
            g.SetAffinity(a, friend, Guild.FriendAffinity);
            g.Bury(friend);
            Assert.AreEqual(Mood.Sad, g.MoodOf(a));
            g.NoteRejected(a);
            Assert.AreEqual(Mood.Sad, g.MoodOf(a), "a refusal does not cover a friend's death");
            Assert.AreEqual("mood_grief", g.MoodLine(a).moment);
            Assert.AreEqual("Bruno", g.MoodLine(a).slots["B"]);
        }

        [Test]
        public void TheFrightenedKeepOutOfDungeons()
        {
            var a = Member("Ana");
            var g = With(a);
            Mission dungeon = Dungeon(), job = Job();
            var board = new List<Mission> { dungeon, job };
            double before = Share(g, a, board, dungeon);
            a.Drive.Cause = MoodCause.NearDeath;
            a.Drive.MoodUntil = g.GameDays + 1;
            Assert.AreEqual(Mood.Scared, g.MoodOf(a));
            Assert.Less(Share(g, a, board, dungeon), before / 2);
        }

        [Test]
        public void TraitsLeanTheDrawAndNobodyGetsAGoalTheyCannotReach()
        {
            int Count(GoalKind goal, params string[] traits) => Enumerable.Range(0, 300).Count(i =>
            {
                var a = Member("N" + i, traits);
                var g = With(a);
                NextDawn(g);
                Assert.IsFalse(a.Drive.Goal is GoalKind.None or GoalKind.Revenge or GoalKind.Rookie, "nothing to avenge and nobody to look after");
                return a.Drive.Goal == goal;
            });
            Assert.Greater(Count(GoalKind.Weapon, "reckless"), Count(GoalKind.Weapon, "coward"));
            Assert.Greater(Count(GoalKind.Ascend, "proud"), Count(GoalKind.Ascend, "lazy"));
            Assert.Greater(Count(GoalKind.Home, "coward"), Count(GoalKind.Home, "braggart"));
        }

        [Test]
        public void RevengeWaitsUntilReadyAndEndsWithTheNextVisit()
        {
            foreach (bool win in new[] { true, false })
            {
                var a = Member("Ana");
                var g = With(a);
                var there = Dungeon();
                string place = g.PlaceOf(there).Name;
                a.Memories.Add(MemoryKind.MissionLost, null, place, 9, Feeling.Shame, MemoryWeights.MissionLost);
                a.Drive.Goal = GoalKind.Revenge;
                a.Drive.About = place;
                var board = new List<Mission> { there, Job() };
                double unready = Share(g, a, board, there);
                Assert.AreEqual("goal_revenge_prepare", g.GoalMoment(a));
                a.Potions = 1;
                Assert.Greater(Share(g, a, board, there), Math.Max(0.8, unready));
                g.Choose(a, board, new Random(1), out MissionReason why);
                Assert.AreEqual((ChoiceReason.Goal, GoalKind.Revenge, place), (why.Kind, why.Goal, why.Slots()["M"]));

                Resolve(g, a, there, win);
                Assert.AreEqual(GoalKind.None, a.Drive.Goal);
                Assert.AreEqual(win, g.DriveEvents.Single().Met);
                if (!win) // beaten twice: even that place's fear wins over a proud heart
                {
                    a.Traits.Add("proud");
                    a.Drive.MoodUntil = 0;
                    Assert.Less(Share(g, a, board, there), 0.5);
                }
            }
        }

        [Test]
        public void ANewWeaponAPlotAndAGrownRookieMeetTheirGoals()
        {
            var a = Member("Ana");
            var rookie = Member("Bruno");
            a.Level = 10;
            var g = With(a, rookie);

            a.Drive.Goal = GoalKind.Home;
            a.Copper = 100000;
            Assert.IsTrue(g.BuyPlot(a, 3, 1));
            Assert.IsTrue(g.DriveEvents.Last().Met);
            Assert.AreEqual(Mood.Proud, g.MoodOf(a));

            a.Drive.Goal = GoalKind.Rookie;
            a.Drive.About = "Bruno";
            rookie.Level = DriveTuning.RookieLevel;
            NextDawn(g);
            Assert.AreEqual((GoalKind.Rookie, true), (g.DriveEvents.Last().Goal, g.DriveEvents.Last().Met));

            a.Drive.Goal = GoalKind.Rookie;
            a.Drive.About = "Bruno";
            g.Depart(rookie);
            NextDawn(g);
            Assert.IsFalse(g.DriveEvents.Last(e => e.Goal == GoalKind.Rookie).Met, "gone: given up");
        }

        [Test]
        public void SavingForAHomeHoldsBackOtherGearButNeverAViewers()
        {
            var a = Member("Ana");
            var viewer = Member("Vera");
            viewer.ViewerId = "vera";
            var g = With(a, viewer);
            Assert.IsTrue(g.WouldSpendOnGear(a, 600));
            a.Drive.Goal = viewer.Drive.Goal = GoalKind.Home;
            Assert.IsFalse(g.WouldSpendOnGear(a, 600));
            Assert.IsTrue(g.WouldSpendOnGear(a, 300));
            Assert.IsTrue(g.WouldSpendOnGear(viewer, 600));
        }

        [Test]
        public void GoalsAndMoodsSurviveASaveAndOldSavesGetOneAtDawn()
        {
            var a = Member("Ana");
            var g = With(a);
            a.Drive.Goal = GoalKind.Revenge;
            a.Drive.About = "la Cueva de Goteo";
            a.Drive.ProgressDay = 8;
            g.NoteRejected(a);
            var back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))), g.Story).Adventurers.Single(x => x.Name == "Ana");
            Assert.AreEqual((GoalKind.Revenge, "la Cueva de Goteo", 8, MoodCause.Refused, a.Drive.MoodUntil),
                (back.Drive.Goal, back.Drive.About, back.Drive.ProgressDay, back.Drive.Cause, back.Drive.MoodUntil));
        }

        [Test]
        public void EveryGoalEndingAndMoodHasLinesForAnyone()
        {
            var narrator = new Narrator(RealData());
            var slots = new Dictionary<string, string> { ["N"] = "1p", ["M"] = "la Cueva de Goteo", ["B"] = "Bruno", ["K"] = "F" };
            var moments = new[] { "home", "weapon", "ascend", "revenge", "rookie" }.SelectMany(g => new[] { "goal_" + g, "met_" + g, "drop_" + g })
                .Concat(new[] { "goal_revenge_prepare", "mood_happy", "mood_sad", "mood_grief", "mood_angry", "mood_scared", "mood_proud" });
            foreach (var m in moments)
                Assert.GreaterOrEqual(Enumerable.Range(0, 200).Select(i => narrator.Chatter(new string[0], m, new Random(i), slots)).Where(l => l != null).Distinct().Count(), 3, m);
        }

        // Two months of a guild of ten: goals end one way or the other, nobody keeps one forever, and nobody is left broke for good.
        [Test]
        public void InTwoMonthsGoalsAreMetAndDroppedAndNoneGetsStuck()
        {
            var story = RealData();
            var ids = story.Traits.Select(t => t.Id).ToList();
            var g = new Guild { Story = story, Seed = 11 };
            var rng = new Random(5);
            for (int i = 0; i < 10; i++)
            {
                var a = new Adventurer("N" + i) { Class = (AdventurerClass)(i % 6), Traits = new List<string> { ids[i], ids[(i * 5 + 7) % ids.Count] } };
                Guild.GiveStarterKit(a, rng);
                g.Adventurers.Add(a);
            }
            g.Advance(0, rng, Name);
            var seen = new HashSet<GoalKind>();
            var ends = new SortedDictionary<string, int>();
            int met = 0, dropped = 0, dungeons = 0, trips = 0, aimless = 0;
            var brokeDays = g.Adventurers.ToDictionary(a => a, _ => 0);
            var kindsPerDay = new List<int>();
            for (int day = 0; day < 60; day++)
            {
                foreach (int hour in new[] { 9, 15, 21 })
                {
                    g.DayTime = Guild.TimeAt(hour);
                    foreach (var a in g.Adventurers.ToList())
                    {
                        a.Hunger = a.Thirst = NeedsTuning.Full;
                        if (g.IsInjured(a)) continue;
                        var board = g.Board.FindAll(m => !m.IsAscension && m.MinParty == 1 && g.Available(m) && g.CanAccept(a, m));
                        if (board.Count == 0) continue;
                        var m = g.Choose(a, board, rng, out MissionReason _);
                        g.Board.Remove(m);
                        trips++;
                        if (m.IsDungeon) dungeons++;
                        var mates = m.IsDungeon ? g.Adventurers.Where(b => b != a && g.CanAccept(b, m)).OrderBy(_ => rng.Next()).Take(2).Prepend(a).ToArray() : new[] { a };
                        var o = mates.Length > 1 ? g.Resolve(mates, m, rng) : g.ResolveAlone(a, m, rng);
                        foreach (var b in mates) if (o.Result == MissionResult.Success) g.DistributeLoot(b, m, rng, o);
                        if (g.HomeOf(a) == null) { if (g.CanComfortablyPay(a, g.PlotPrice)) g.BuyPlot(a, 1 + g.Adventurers.IndexOf(a), 1); }
                        else
                        {
                            if (Guild.Wants(a, GoalKind.Home)) { a.Pack[Guild.WoodId] = a.Pack.GetValueOrDefault(Guild.WoodId) + 1; a.Pack[Guild.StoneId] = a.Pack.GetValueOrDefault(Guild.StoneId) + 1; }
                            g.StartBuilding(a);
                        }
                    }
                }
                foreach (var a in g.Adventurers) { if (a.Drive.Goal != GoalKind.None) seen.Add(a.Drive.Goal); brokeDays[a] = a.Copper < Guild.GoAnywayCopper ? brokeDays[a] + 1 : 0; }
                aimless += g.Adventurers.Count(a => a.Drive.Goal == GoalKind.None);
                kindsPerDay.Add(g.Adventurers.Select(a => a.Drive.Goal).Where(x => x != GoalKind.None).Distinct().Count());
                NextDawn(g);
                met += g.DriveEvents.Count(e => e.Met);
                dropped += g.DriveEvents.Count(e => !e.Met);
                foreach (var e in g.DriveEvents) ends[$"{e.Goal} {(e.Met ? "met" : "dropped")}"] = ends.GetValueOrDefault($"{e.Goal} {(e.Met ? "met" : "dropped")}") + 1;
                g.DriveEvents.Clear();
                foreach (var a in g.Adventurers.Where(x => x.Drive.Goal != GoalKind.None)) Assert.LessOrEqual(g.Day - a.Drive.ProgressDay, DriveTuning.StaleDays, $"{a.Name} is stuck on {a.Drive.Goal}");
            }
            string report = $"goals seen: {string.Join(", ", seen)}; met {met}, dropped {dropped} ({string.Join(", ", ends.Select(e => $"{e.Key} {e.Value}"))}); {kindsPerDay.Average():F1} different a day, {aimless / 6.0:F0} % of the time without one; "
                + $"dungeons {100.0 * dungeons / trips:F0} % of {trips} trips; longest broke {brokeDays.Values.Max()} days; {g.Adventurers.Count} still here";
            Console.WriteLine("[QA] two months: " + report);
            Assert.GreaterOrEqual(seen.Count, 4, report);
            Assert.Greater(met, 5, report);
            Assert.Greater(dropped, 0, report);
            Assert.Less(brokeDays.Values.Max(), 10, report);
        }
    }
}

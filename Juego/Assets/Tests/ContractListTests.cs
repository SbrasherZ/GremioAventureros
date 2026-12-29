using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ContractListTests
    {
        [Test]
        public void FiltersOutNonContractsAndPersonalTripsAndMapsFieldsWithoutDifficulty()
        {
            var g = new Guild { Day = 3, DayTime = Guild.TimeAt(12) };

            var onDemand = new Mission("Encargo urgente", Rank.F, false, 100) { PostedDay = 0 };
            var personal = new Mission("Paseo al bosque", Rank.F, false, 0) { PostedDay = 3, Personal = true, Gathers = Guild.WoodId };
            var dungeon = new Mission("Cripta Antigua", Rank.E, true, 650, 1.25) { PostedDay = 3, BloodMoon = true };
            var nightJob = new Mission("Patrulla nocturna", Rank.F, false, 150) { PostedDay = 3, Night = true };
            var gather = new Mission("Juntar madera", Rank.F, false, 100) { PostedDay = 3, Gathers = Guild.WoodId };
            var ascension = new Mission("Ascenso D", Rank.D, true, 1200) { PostedDay = 3, IsAscension = true };

            g.Board.AddRange(new[] { onDemand, personal, dungeon, nightJob, gather, ascension });

            var rows = ContractList.Build(g);
            Assert.AreEqual(4, rows.Count);
            Assert.IsFalse(rows.Any(r => r.Name == onDemand.Name));
            Assert.IsFalse(rows.Any(r => r.Name == personal.Name));

            var gatherRow = rows.Single(r => r.Name == gather.Name);
            Assert.AreEqual(ContractKind.Gathering, gatherRow.Kind);
            Assert.IsNull(gatherRow.OpensAtHour);

            var nightRow = rows.Single(r => r.Name == nightJob.Name);
            Assert.AreEqual(ContractKind.Job, nightRow.Kind);
            Assert.IsTrue(nightRow.Night);
            Assert.AreEqual(Guild.PhaseHours[(int)DayPhase.Night], nightRow.OpensAtHour);

            var dungeonRow = rows.Single(r => r.Name == dungeon.Name);
            Assert.AreEqual(ContractKind.Dungeon, dungeonRow.Kind);
            Assert.IsTrue(dungeonRow.BloodMoon);

            var ascRow = rows.Single(r => r.Name == ascension.Name);
            Assert.AreEqual(ContractKind.Ascension, ascRow.Kind);

            // At night, night contracts are open so OpensAtHour becomes null.
            g.DayTime = Guild.TimeAt(Guild.PhaseHours[(int)DayPhase.Night]);
            rows = ContractList.Build(g);
            Assert.IsNull(rows.Single(r => r.Name == nightJob.Name).OpensAtHour);

            // ContractRow must never expose true Difficulty.
            var rowType = typeof(ContractRow);
            Assert.IsEmpty(rowType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(f => f.Name.Contains("Difficulty")));
            Assert.IsEmpty(rowType.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(p => p.Name.Contains("Difficulty")));
        }

        [Test]
        public void SortsByRankAscendingThenRewardDescending()
        {
            var g = new Guild { Day = 1, DayTime = Guild.TimeAt(10) };
            g.Board.Add(new Mission("D bajo", Rank.D, false, 300) { PostedDay = 1 });
            g.Board.Add(new Mission("F bajo", Rank.F, false, 100) { PostedDay = 1 });
            g.Board.Add(new Mission("E alto", Rank.E, true, 900) { PostedDay = 1 });
            g.Board.Add(new Mission("F alto", Rank.F, true, 500) { PostedDay = 1 });
            g.Board.Add(new Mission("E medio", Rank.E, false, 200) { PostedDay = 1 });

            var rows = ContractList.Build(g);
            CollectionAssert.AreEqual(
                new[] { "F alto", "F bajo", "E alto", "E medio", "D bajo" },
                rows.Select(r => r.Name).ToArray());
        }

        [Test]
        public void ComputesDaysLeftFromContractDaysDayAndPostedDay()
        {
            var g = new Guild { Day = 5, DayTime = Guild.TimeAt(10) };
            g.Board.Add(new Mission("Hoy", Rank.F, false, 100) { PostedDay = 5 });
            g.Board.Add(new Mission("Ayer", Rank.F, false, 100) { PostedDay = 4 });
            g.Board.Add(new Mission("Retenida", Rank.F, false, 100) { PostedDay = 2 });

            var rows = ContractList.Build(g);
            Assert.AreEqual(Guild.ContractDays, rows.Single(r => r.Name == "Hoy").DaysLeft);
            Assert.AreEqual(Guild.ContractDays - 1, rows.Single(r => r.Name == "Ayer").DaysLeft);
            Assert.AreEqual(0, rows.Single(r => r.Name == "Retenida").DaysLeft);
        }

        // Posted from the office, and the board never showed it: not in the list, the count or the papers on the cork.
        [Test]
        public void TheGuildsOwnErrandIsOnTheBoardWithNoDeadline()
        {
            var g = new Guild { Day = 9 };
            var own = new Mission("Leña para el invierno", Rank.F, false, 120) { Custom = true, MissionId = 1 };
            var trip = new Mission("Al bosque", Rank.F, false, 0) { Personal = true };
            g.Board.Add(own);
            g.Board.Add(trip);
            var rows = ContractList.Build(g);
            Assert.AreEqual(rows.Count, ContractList.Count(g), "as many papers on the cork as rows in the list");
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual((own.Name, ContractList.NoDeadline), (rows[0].Name, rows[0].DaysLeft));
        }

        // An errand posted for a letter read "sin plazo" and was gone the dawn after the letter's due day.
        [Test]
        public void ALettersErrandSaysTheDayItLeaves()
        {
            var g = new Guild { Day = 5 };
            var m = new Mission("Leña", Rank.F, false, 40) { Custom = true, MissionId = 9, LetterId = 4, Escrow = 40 };
            g.Letters.Add(new Letter { Id = 4, Kind = LetterKind.Request, State = LetterState.Posted, ResourceId = Guild.WoodId, Count = 5, Offer = 30, DueDay = 7, MissionLink = 9 });
            g.Board.Add(m);
            Assert.AreEqual(3, ContractList.Build(g)[0].DaysLeft);
            g.Day = 7;
            Assert.AreEqual(1, ContractList.Build(g)[0].DaysLeft, "due today, as any paper on its last day");
        }
    }
}

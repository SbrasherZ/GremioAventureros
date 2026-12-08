using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ErrandSuspectsSaveTests
    {
        static Mission Investigate(string name) => new Mission(name, Rank.F, false, 50)
        {
            Errand = new Errand
            {
                TemplateId = "investigar", Type = ErrandType.Gather, Rank = Rank.F, Seed = 7,
                Enemies = new List<ErrandEnemyGroup>(),
                Goals = new List<ErrandGoal> { new ErrandGoal { Kind = ErrandGoalKind.Investigate, Count = 1 } },
                Suspects = new List<ErrandSuspect>
                {
                    new ErrandSuspect { Id = "molinero", Name = "Molinero", Clues = new List<string> { "harina", "botas" } },
                    new ErrandSuspect { Id = "herrero", Name = "Herrero", Clues = new List<string> { "hollin" } },
                    new ErrandSuspect { Id = "pastora", Name = "Pastora", Clues = new List<string>() },
                },
            },
        };

        static void AssertSuspects(Errand e)
        {
            Assert.IsNotNull(e);
            Assert.AreEqual(new[] { "molinero", "herrero", "pastora" }, e.Suspects.Select(s => s.Id).ToArray());
            Assert.AreEqual("Molinero", e.Suspects[0].Name);
            Assert.AreEqual(new[] { "harina", "botas" }, e.Suspects[0].Clues.ToArray());
            Assert.AreEqual(0, e.Suspects[2].Clues.Count);
        }

        [Test]
        public void InvestigateSuspectsSurviveSaveAndLoadOnBoardAndAway()
        {
            var g = new Guild { Day = 2 };
            var adv = new Adventurer("Ana", Rank.F);
            g.Adventurers.Add(adv);
            g.Board.Add(Investigate("Tablon"));
            var away = new AwayParty { Mission = Investigate("Fuera"), RemainingSeconds = 120 };
            away.Members.Add(adv);
            g.Away.Add(away);

            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));

            AssertSuspects(restored.Board.Single(m => m.Name == "Tablon").Errand);
            AssertSuspects(restored.Away.Single().Mission.Errand);
        }
    }
}

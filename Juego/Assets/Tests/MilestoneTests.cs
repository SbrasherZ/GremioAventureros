using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class MilestoneTests
    {
        static Adventurer Someone(string name, int level, Rank rank = Rank.F)
        {
            var a = new Adventurer(name);
            a.Rank = rank;
            while (a.Level < level) a.GainExperience(50);
            return a;
        }

        static MissionReport Report(params Adventurer[] party) =>
            new MissionReport { Mission = new Mission("Limpiar la cantera", Rank.F, false, 100), Party = party, Outcome = new Outcome { Result = MissionResult.Success } };

        [Test]
        public void ANewSkillIsNewsAndAnyOtherLevelIsNot()
        {
            int skill = SkillTuning.UnlockLevels[1];
            var a = Someone("Ana", skill);
            var one = Milestone.Of(Report(a), new[] { skill - 1 }, new[] { Rank.F }).Single();
            Assert.AreEqual(MilestoneKind.Skill, one.Kind);
            StringAssert.Contains(skill.ToString(), one.Title(false));
            StringAssert.Contains(a.ShownName, one.Detail(true));

            var b = Someone("Bruno", skill + 1);
            Assert.AreEqual(0, Milestone.Of(Report(b), new[] { skill }, new[] { Rank.F }).Count);
        }

        [Test]
        public void AGroupsExamIsOneCardForAll()
        {
            var party = new[] { Someone("Ana", 1, Rank.E), Someone("Bruno", 1, Rank.E), Someone("Caro", 1, Rank.E) };
            var told = Milestone.Of(Report(party), new[] { 1, 1, 1 }, new[] { Rank.F, Rank.F, Rank.F });
            Assert.AreEqual(1, told.Count);
            Assert.AreEqual(MilestoneKind.RankUp, told[0].Kind);
            Assert.AreEqual("¡Rango E!", told[0].Title(false));
            foreach (var a in party) StringAssert.Contains(a.ShownName, told[0].Detail(false));
            StringAssert.Contains(" aprobaron ", told[0].Detail(false));
        }

        [Test]
        public void OnlyRareFindsAndNeverOfWhoDied()
        {
            var a = Someone("Ana", 1); var b = Someone("Bruno", 1);
            var r = Report(a, b);
            r.Found.Add((a, "una espada", Rarity.Common, "Común"));
            r.Found.Add((a, "un arco", MilestoneTuning.FindFrom, "Raro"));
            r.Found.Add((b, "un hacha", Rarity.Epic, "Épico"));
            r.Outcome.Dead.Add(b);
            var told = Milestone.Of(r, new[] { 1, 1 }, new[] { Rank.F, Rank.F });
            Assert.AreEqual("un arco", told.Single().Thing);
        }

        [Test]
        public void TheBiggestNewsComeFirstAndOneAtATime()
        {
            var a = Someone("Ana", 1);
            var q = new MilestoneQueue();
            q.Add(new Milestone(MilestoneKind.Skill, new[] { a }, 3));
            q.Add(new Milestone(MilestoneKind.RankUp, new[] { a }, rank: Rank.E));
            Assert.IsTrue(q.Tick(0.1f));
            Assert.AreEqual(MilestoneKind.RankUp, q.Shown.Kind);
            for (float t = 0f; t < MilestoneTuning.Seconds - 0.5f; t += 0.1f) Assert.IsFalse(q.Tick(0.1f), "one at a time");
            Assert.IsNotNull(q.Shown);
            bool next = false;
            for (float t = 0f; t < MilestoneTuning.GapSeconds + 1f && !next; t += 0.1f) next = q.Tick(0.1f);
            Assert.IsTrue(next);
            Assert.AreEqual(MilestoneKind.Skill, q.Shown.Kind);
        }

        [Test]
        public void ABusyDayDropsTheSmallOnes()
        {
            var a = Someone("Ana", 1);
            var q = new MilestoneQueue();
            for (int i = 0; i < 10; i++) q.Add(new Milestone(MilestoneKind.Skill, new[] { a }, 3));
            q.Add(new Milestone(MilestoneKind.RankUp, new[] { a }, rank: Rank.E));
            Assert.AreEqual(MilestoneTuning.MaxWaiting, q.Waiting);
            q.Tick(0.1f);
            Assert.AreEqual(MilestoneKind.RankUp, q.Shown.Kind);
            q.Clear();
            Assert.IsNull(q.Shown);
            Assert.AreEqual(0, q.Waiting);
        }

        [Test]
        public void EveryKindHasItsWordsInBothLanguages()
        {
            var a = Someone("Ana", 1);
            foreach (MilestoneKind kind in System.Enum.GetValues(typeof(MilestoneKind)))
            {
                var m = new Milestone(kind, kind == MilestoneKind.Couple ? new[] { a, Someone("Bruno", 1) } : new[] { a }, 3, Rank.E, "un arco", Rarity.Rare);
                Assert.AreNotEqual(m.Title(true), m.Title(false), kind.ToString());
                Assert.AreNotEqual(m.Detail(true), m.Detail(false), kind.ToString());
                StringAssert.Contains(a.ShownName, m.Detail(true));
            }
        }

        [Test]
        public void SomebodyTakenOutOfTheGuildHasNoCard()
        {
            var a = Someone("Ana", 3);
            var q = new MilestoneQueue();
            for (int i = 0; i < 2; i++) q.Add(new Milestone(MilestoneKind.Skill, new[] { a }, 3));
            q.Tick(0.1f);
            Assert.IsNotNull(q.Shown);
            q.Forget(a);
            Assert.IsNull(q.Shown);
            Assert.AreEqual(0, q.Waiting);
        }
    }
}

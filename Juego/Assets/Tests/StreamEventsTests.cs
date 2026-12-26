using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class StreamEventsTests
    {
        [Test]
        public void HypeBarTriggersBlessingAtFullAndRespectsCooldown()
        {
            var hype = new StreamHypeState();
            Assert.IsFalse(hype.Cheer("u1", 0, 60));
            Assert.IsFalse(hype.Cheer("u1", 2, 60)); // cooldown blocks
            Assert.IsTrue(hype.Cheer("u2", 3, 50));  // triggers blessing
            Assert.IsTrue(hype.BlessingActive);
            hype.Tick(StreamTuning.HypeBuffSeconds + 1f);
            Assert.IsFalse(hype.BlessingActive);
        }

        [Test]
        public void PollTalliesChangesAndPicksWinnerOnExpire()
        {
            var poll = new StreamPollState();
            poll.Start("Próximo evento", new[] { "Banquete", "Doble EXP", "Tesoro" }, 10f);
            Assert.IsTrue(poll.Vote("u1", 1));
            Assert.IsTrue(poll.Vote("u2", 2));
            Assert.IsTrue(poll.Vote("u1", 2)); // switches vote from 1 -> 2
            Assert.AreEqual(2, poll.TotalVotes);
            Assert.AreEqual(0, poll.Counts[0]);
            Assert.AreEqual(2, poll.Counts[1]);
            Assert.AreEqual("Doble EXP", poll.Tick(11f));
            Assert.IsFalse(poll.Active);
        }

        [Test]
        public void ChatParserRecognizesNewStreamerCommandsAndBlocksProfanity()
        {
            Assert.AreEqual(ChatCommand.Profile, ChatCommands.Parse("!perfil", out _));
            Assert.AreEqual(ChatCommand.Cheer, ChatCommands.Parse("!apoyar", out _));
            Assert.AreEqual(ChatCommand.Vote, ChatCommands.Parse("!votar 2", out string vArg));
            Assert.AreEqual("2", vArg);
            Assert.AreEqual(ChatCommand.Duel, ChatCommands.Parse("!duelo @Kuro", out string dArg));
            Assert.AreEqual("@Kuro", dArg);
            Assert.AreEqual(ChatCommand.Top, ChatCommands.Parse("!ranking", out _));
            Assert.AreEqual("Aventurero", ChatCommands.SanitizeName("bad_fuck_name"));
        }

        [Test]
        public void ViewerDuelResolvesDeterministically()
        {
            var a = new Adventurer("Kuro", Rank.E) { Level = 20 };
            var b = new Adventurer("Shiro", Rank.F) { Level = 2 };
            var r = ViewerDuelRules.Resolve(a, b, new Random(7));
            Assert.IsNotNull(r.Winner);
            Assert.IsNotNull(r.Loser);
            Assert.AreNotEqual(r.Winner.Name, r.Loser.Name);
        }
    }
}

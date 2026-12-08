using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Decisions 2026-12-08: hostiles give up a long chase; companions pick their target by AllyTargetRules.
    public class PursuitAndAllyTargetTests
    {
        [Test]
        public void AHostileGivesUpUnseenOrTooFarFromHomeAndAPackHoldsOnLonger()
        {
            Assert.IsFalse(PursuitRules.GivesUp(19f, 10f, false));
            Assert.IsTrue(PursuitRules.GivesUp(21f, 10f, false), "20 s without seeing the player");
            Assert.IsTrue(PursuitRules.GivesUp(0f, 41f, false), "40 m from home");
            Assert.IsFalse(PursuitRules.GivesUp(21f, 41f, true), "a pack holds on past 20 s and 40 m");
            Assert.IsTrue(PursuitRules.GivesUp(31f, 10f, true));
            Assert.IsTrue(PursuitRules.GivesUp(0f, 61f, true));
        }

        [Test]
        public void ACompanionDefendsItselfThenMatesThenThePlayersTargetThenWhatIsNearThePlayer()
        {
            int Tier(bool me = false, bool mate = false, bool player = false, bool focus = false, bool near = false) =>
                AllyTargetRules.Tier(false, me, mate, player, focus, near);
            Assert.Less(Tier(me: true), Tier(mate: true));
            Assert.Less(Tier(mate: true), Tier(focus: true));
            Assert.Less(Tier(focus: true), Tier(near: true));
            Assert.AreEqual(AllyTargetRules.None, Tier(), "far from the player and attacking nobody: left alone");
            Assert.AreEqual(Tier(near: true), Tier(player: true, near: true), "only the tank cares who the hostile attacks");
        }

        [Test]
        public void TheTankFirstTakesWhatAttacksSomeoneElse()
        {
            int Tank(bool me = false, bool mate = false, bool player = false, bool focus = false, bool near = false) =>
                AllyTargetRules.Tier(true, me, mate, player, focus, near);
            Assert.Less(Tank(mate: true), Tank(me: true));
            Assert.Less(Tank(player: true, near: true), Tank(me: true));
            Assert.Less(Tank(me: true), Tank(focus: true));
        }

        // Decision 2026-12-08: a decorative piece taken down is kept in the save with its seed (version 80).
        [Test]
        public void StoredPiecesSurviveASaveAndOldSavesHaveNone()
        {
            var data = SaveFormat.Capture(new Guild());
            data.StoredPieces = new System.Collections.Generic.List<PlacementData> { new PlacementData { Piece = "Chair", Seed = 1234 } };
            string json = SaveFormat.Write(data);
            var back = SaveFormat.Read(json);
            Assert.AreEqual(1, back.StoredPieces.Count);
            Assert.AreEqual("Chair", back.StoredPieces[0].Piece);
            Assert.AreEqual(1234, back.StoredPieces[0].Seed);

            var old = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(new Guild())).Replace($"\"Version\":{SaveFormat.Version}", "\"Version\":79"));
            Assert.IsTrue(old.StoredPieces == null || old.StoredPieces.Count == 0);
        }
    }
}

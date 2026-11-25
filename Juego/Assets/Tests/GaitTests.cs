using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class GaitTests
    {
        [Test]
        public void NpcWalksNearAndTrotsFar()
        {
            Assert.AreEqual(Gait.Walk, GaitRules.Npc(3f));
            Assert.AreEqual(Gait.Walk, GaitRules.Npc(GaitTuning.FarMetres));
            Assert.AreEqual(Gait.Trot, GaitRules.Npc(GaitTuning.FarMetres + 0.1f));
        }

        [Test]
        public void WalkIsTheSameForEveryoneUnlessSlowerAlready()
        {
            Assert.AreEqual(GaitTuning.WalkSpeed, GaitRules.Speed(Gait.Walk, 5.5f, 1.8f), 1e-5f);
            Assert.AreEqual(GaitTuning.WalkSpeed, GaitRules.Speed(Gait.Walk, 3.2f, 1.1f), 1e-5f);
            Assert.AreEqual(1.0f, GaitRules.Speed(Gait.Walk, 1.0f, 1.5f), 1e-5f); // slowed below walking: stays slowed
        }

        [Test]
        public void TrotIsTheCharactersSpeedAndRunMultipliesIt()
        {
            Assert.AreEqual(4.4f, GaitRules.Speed(Gait.Trot, 4.4f, 1.76f), 1e-5f);
            Assert.AreEqual(4.4f * 1.76f, GaitRules.Speed(Gait.Run, 4.4f, 1.76f), 1e-4f);
        }

        [Test]
        public void UnnamedPaceReadsFromSpeed()
        {
            Assert.AreEqual(Gait.Walk, GaitRules.FromSpeed(GaitTuning.WalkSpeed));
            Assert.AreEqual(Gait.Trot, GaitRules.FromSpeed(2.5f));
            Assert.AreEqual(Gait.Trot, GaitRules.FromSpeed(9f)); // a run is only what a mover says
        }
    }
}

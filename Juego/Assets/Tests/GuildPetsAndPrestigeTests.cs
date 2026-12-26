using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class GuildPetsAndPrestigeTests
    {
        [Test]
        public void AdoptMascotChecksCopperAndReputation()
        {
            var g = new Guild { Copper = 200, Reputation = 0 };
            Assert.IsFalse(GuildPetRules.CanAdopt(g, GuildPetKind.AzureSlime));
            Assert.IsFalse(GuildPetRules.TryAdopt(g, GuildPetKind.AzureSlime));

            g.Copper = 1000;
            g.Reputation = 10;
            Assert.IsTrue(GuildPetRules.TryAdopt(g, GuildPetKind.AzureSlime));
            Assert.AreEqual(GuildPetKind.AzureSlime, g.ActivePet);
            Assert.AreEqual(750, g.Copper);
            Assert.GreaterOrEqual(g.PetBond, 10);

            Assert.IsFalse(GuildPetRules.CanAdopt(g, GuildPetKind.BabyDragon), "BabyDragon requires 60 reputation.");
            g.Copper = 1000;
            g.Reputation = 65;
            Assert.IsTrue(GuildPetRules.CanAdopt(g, GuildPetKind.BabyDragon));
        }

        [Test]
        public void PettingHasCooldownCapsBondAndBoostsHappiness()
        {
            var g = new Guild { Copper = 500, Reputation = 0 };
            var adv = new Adventurer("Aria") { Happiness = 50 };
            g.Adventurers.Add(adv);
            Assert.IsTrue(GuildPetRules.TryAdopt(g, GuildPetKind.AzureSlime));

            float last = -999f;
            Assert.IsTrue(GuildPetRules.TryPet(g, 10f, ref last));
            Assert.AreEqual(15, g.PetBond);
            Assert.AreEqual(54, adv.Happiness);

            // Cooldown blocks immediate second pet.
            Assert.IsFalse(GuildPetRules.TryPet(g, 20f, ref last));
            // After cooldown, works again.
            Assert.IsTrue(GuildPetRules.TryPet(g, 45f, ref last));
            Assert.AreEqual(20, g.PetBond);

            g.PetBond = GuildPetRules.MaxBond - 2;
            Assert.IsTrue(GuildPetRules.TryPet(g, 80f, ref last));
            Assert.AreEqual(GuildPetRules.MaxBond, g.PetBond);
        }

        [Test]
        public void ActivePetAndBondPersistThroughSaveRoundtrip()
        {
            var g = new Guild { Copper = 1200, Reputation = 70 };
            Assert.IsTrue(GuildPetRules.TryAdopt(g, GuildPetKind.EmberFox));
            g.PetBond = 55;

            var saved = SaveFormat.Capture(g);
            var loaded = SaveFormat.Restore(saved);
            Assert.AreEqual(GuildPetKind.EmberFox, loaded.ActivePet);
            Assert.AreEqual(55, loaded.PetBond);
        }

        [Test]
        public void PrestigeTierScalesMonotonicallyWithRank()
        {
            var f = GuildPrestigeRules.ForRank(Rank.F);
            var c = GuildPrestigeRules.ForRank(Rank.C);
            var s = GuildPrestigeRules.ForRank(Rank.S);
            Assert.Less(f.TierIndex, c.TierIndex);
            Assert.Less(c.TierIndex, s.TierIndex);
            Assert.Less(f.LightWarmth, s.LightWarmth);
            Assert.Less(f.ReputationBonusShare, s.ReputationBonusShare);
        }
    }
}
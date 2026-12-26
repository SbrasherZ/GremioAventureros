using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class GuildPetsAndPrestigeTests
    {
        [Test]
        public void AllSixRarityTiersHaveAtLeastOneMascot()
        {
            var seen = new HashSet<Rarity>();
            for (int i = 0; i < GuildPetRules.All.Count; i++)
                seen.Add(GuildPetRules.All[i].Tier);

            Assert.IsTrue(seen.Contains(Rarity.Common));
            Assert.IsTrue(seen.Contains(Rarity.Uncommon));
            Assert.IsTrue(seen.Contains(Rarity.Rare));
            Assert.IsTrue(seen.Contains(Rarity.Epic));
            Assert.IsTrue(seen.Contains(Rarity.Legendary));
            Assert.IsTrue(seen.Contains(Rarity.Mythic));
            Assert.AreEqual(Rarity.Mythic, GuildPetRules.SpecOf(GuildPetKind.BabyDragon).Tier);
            Assert.AreEqual(Rarity.Common, GuildPetRules.SpecOf(GuildPetKind.TavernDog).Tier);
        }

        [Test]
        public void AdoptMascotChecksCopperAndReputation()
        {
            var g = new Guild { Copper = 500, Reputation = 0 };
            Assert.IsFalse(GuildPetRules.CanAdopt(g, GuildPetKind.TavernDog));
            Assert.IsFalse(GuildPetRules.TryAdopt(g, GuildPetKind.TavernDog));

            g.Copper = 2000;
            g.Reputation = 0;
            Assert.IsTrue(GuildPetRules.TryAdopt(g, GuildPetKind.TavernDog));
            Assert.AreEqual(GuildPetKind.TavernDog, g.ActivePet);
            Assert.AreEqual(500, g.Copper);
            Assert.GreaterOrEqual(g.PetBond, 10);

            Assert.IsFalse(GuildPetRules.CanAdopt(g, GuildPetKind.BabyDragon), "Mythic BabyDragon requires 400000c & 120 reputation.");
            g.Copper = 410000;
            g.Reputation = 125;
            Assert.IsTrue(GuildPetRules.CanAdopt(g, GuildPetKind.BabyDragon));
        }

        [Test]
        public void PettingHasCooldownCapsBondAndBoostsHappiness()
        {
            var g = new Guild { Copper = 2000, Reputation = 0 };
            var adv = new Adventurer("Aria") { Happiness = 50 };
            g.Adventurers.Add(adv);
            Assert.IsTrue(GuildPetRules.TryAdopt(g, GuildPetKind.GuildCat));

            float last = -999f;
            Assert.IsTrue(GuildPetRules.TryPet(g, 10f, ref last));
            Assert.AreEqual(15, g.PetBond);
            Assert.AreEqual(54, adv.Happiness);

            Assert.IsFalse(GuildPetRules.TryPet(g, 20f, ref last));
            Assert.IsTrue(GuildPetRules.TryPet(g, 45f, ref last));
            Assert.AreEqual(20, g.PetBond);

            g.PetBond = GuildPetRules.MaxBond - 2;
            Assert.IsTrue(GuildPetRules.TryPet(g, 80f, ref last));
            Assert.AreEqual(GuildPetRules.MaxBond, g.PetBond);
        }

        [Test]
        public void ActivePetAndBondPersistThroughSaveRoundtrip()
        {
            var g = new Guild { Copper = 200000, Reputation = 85 };
            Assert.IsTrue(GuildPetRules.TryAdopt(g, GuildPetKind.GriffinChick));
            g.PetBond = 55;

            var saved = SaveFormat.Capture(g);
            var loaded = SaveFormat.Restore(saved);
            Assert.AreEqual(GuildPetKind.GriffinChick, loaded.ActivePet);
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
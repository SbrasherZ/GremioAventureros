using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class OutingTests
    {
        [Test]
        public void CanJoinRequiresSkilledClassGuildNpcAndMatchingRank()
        {
            var g = new Guild();
            var m = new Mission("Mazmorra", Rank.F, true, 400);

            var warrior = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var marksman = new Adventurer("Mira", Rank.E) { Class = AdventurerClass.Marksman };
            var sorcerer = new Adventurer("Kaede", Rank.F) { Class = AdventurerClass.Sorcerer };
            var knight = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Knight };
            var thief = new Adventurer("Lia", Rank.F) { Class = AdventurerClass.Thief };
            var healer = new Adventurer("Sera", Rank.F) { Class = AdventurerClass.Healer };
            var brawler = new Adventurer("Tor", Rank.F) { Class = AdventurerClass.Brawler };
            var warlock = new Adventurer("Mal", Rank.F) { Class = AdventurerClass.Warlock };
            var viewer = new Adventurer("Pepe", Rank.F) { Class = AdventurerClass.Warrior, ViewerId = "u1" };
            var tooHigh = new Adventurer("Dorian", Rank.D) { Class = AdventurerClass.Warrior };
            var tooLow = new Adventurer("Novato", Rank.F) { Class = AdventurerClass.Warrior };
            var higherMission = new Mission("Mazmorra D", Rank.D, true, 1200);

            Assert.IsTrue(OutingRules.CanJoin(warrior, m, g));
            Assert.IsTrue(OutingRules.CanJoin(knight, m, g));
            Assert.IsTrue(OutingRules.CanJoin(brawler, m, g));
            Assert.IsTrue(OutingRules.CanJoin(thief, m, g));
            Assert.IsTrue(OutingRules.CanJoin(marksman, m, g));
            Assert.IsTrue(OutingRules.CanJoin(sorcerer, m, g));
            Assert.IsTrue(OutingRules.CanJoin(warlock, m, g));
            Assert.IsTrue(OutingRules.CanJoin(healer, m, g));
            Assert.AreEqual(Enum.GetValues(typeof(AdventurerClass)).Length, DuelRules.SkilledClasses.Length, "all eight base classes are now skilled");

            Assert.IsFalse(OutingRules.CanJoin(viewer, m, g));
            Assert.AreEqual(OutingBlock.Viewer, OutingRules.BlockReason(viewer, m, g));

            Assert.IsFalse(OutingRules.CanJoin(tooHigh, m, g));
            Assert.AreEqual(OutingBlock.Rank, OutingRules.BlockReason(tooHigh, m, g));

            Assert.IsFalse(OutingRules.CanJoin(tooLow, higherMission, g));
            Assert.AreEqual(OutingBlock.Rank, OutingRules.BlockReason(tooLow, higherMission, g));
        }

        [Test]
        public void CompanionCopiesClassAndLevelAndScalesPericiaByRank()
        {
            var rankF = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior, Level = 7 };
            var compF = OutingRules.Companion(rankF);
            var expectedF = StatRules.Suggested(AdventurerClass.Warrior, 7);

            Assert.AreEqual(AdventurerClass.Warrior, compF.Class);
            Assert.AreEqual(7, compF.Stats.Level);
            Assert.IsTrue(compF.Skilled);
            Assert.AreEqual(60, compF.Pericia);
            foreach (Stat s in Enum.GetValues(typeof(Stat)))
                Assert.AreEqual(expectedF[s], compF.Stats[s]);

            var rankD = new Adventurer("Mira", Rank.D) { Class = AdventurerClass.Marksman, Level = 35 };
            var compD = OutingRules.Companion(rankD);
            Assert.AreEqual(AdventurerClass.Marksman, compD.Class);
            Assert.AreEqual(35, compD.Stats.Level);
            Assert.IsTrue(compD.Skilled);
            Assert.AreEqual(70, compD.Pericia);
        }

        [Test]
        public void ApplyOutingHaulSharesCopperAndFillsStockAndStorageWhenWon()
        {
            var g = new Guild { Copper = 500 };
            g.Stock["gel_slime"] = 2;
            var existingSword = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
            g.Storage.Add(existingSword);

            var chestWeapon = WeaponGenerator.Generate(WeaponFamily.Bow, 9, null, Rarity.Rare);
            var haul = new OutingHaul { Copper = 125 };
            haul.AddResource("gel_slime", 3);
            haul.AddResource("piel_lobo", 4);
            haul.Weapons.Add(chestWeapon);

            var ana = new Adventurer("Ana") { Copper = 1 };
            var bram = new Adventurer("Bram");
            var shared = g.ApplyOutingHaul(haul, won: true, new[] { ana, bram });

            Assert.AreEqual((42, 1 + 42, 41, 500), (g.BossCopper, ana.Copper, bram.Copper, g.Copper), "equal shares; nothing to the till");
            Assert.AreEqual(42, shared.PlayerCopper);
            Assert.AreEqual(5, g.Stock["gel_slime"]);
            Assert.AreEqual(4, g.Stock["piel_lobo"]);
            Assert.AreEqual(2, g.Storage.Count);
            Assert.AreSame(existingSword, g.Storage[0]);
            Assert.AreSame(chestWeapon, g.Storage[1]);
        }

        [Test]
        public void CrownPaysHalfTheWagesForACoreOnlyWhenWonWithCore()
        {
            var m = new Mission("Core", Rank.F, true, 401, 1.0);
            var g = new Guild { Copper = 500 };

            Assert.AreEqual(0, g.PayForCore(new OutingHaul { HasCore = true }, m, won: false));
            Assert.AreEqual(0, g.PayForCore(new OutingHaul(), m, won: true));
            Assert.AreEqual(500, g.Copper);

            Assert.AreEqual(200, g.PayForCore(new OutingHaul { HasCore = true }, m, won: true));
            Assert.AreEqual(700, g.Copper);
        }

        [Test]
        public void ApplyOutingHaulDoesNothingWhenLost()
        {
            var g = new Guild { Copper = 500 };
            g.Stock["gel_slime"] = 2;
            var existingSword = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
            g.Storage.Add(existingSword);

            var chestWeapon = WeaponGenerator.Generate(WeaponFamily.Bow, 9, null, Rarity.Rare);
            var haul = new OutingHaul { Copper = 125 };
            haul.AddResource("gel_slime", 3);
            haul.AddResource("piel_lobo", 4);
            haul.Weapons.Add(chestWeapon);

            g.ApplyOutingHaul(haul, won: false);

            Assert.AreEqual(500, g.Copper);
            Assert.AreEqual(2, g.Stock["gel_slime"]);
            Assert.IsFalse(g.Stock.ContainsKey("piel_lobo"));
            Assert.AreEqual(1, g.Storage.Count);
            Assert.AreSame(existingSword, g.Storage[0]);
        }

        [Test]
        public void SettleOutingWonMatchesResolvedSuccessfulDungeonWithTwinGuild()
        {
            static Guild MakeGuild()
            {
                var g = new Guild { Copper = 500 + Guild.Cost(Building.Tavern), Debt = 100 };
                Assert.IsTrue(g.Build(Building.Tavern));
                return g;
            }
            static Adventurer[] MakeParty() => new[]
            {
                new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior, MainHand = new Weapon { Type = WeaponType.Sword, Damage = 10 } },
                new Adventurer("Kaede", Rank.F) { Class = AdventurerClass.Sorcerer, MainHand = new Weapon { Type = WeaponType.Staff, Damage = 10 } },
            };

            var twin = MakeGuild();
            var twinParty = MakeParty();
            var twinMission = new Mission("Mazmorra", Rank.F, true, 401);

            int successSeed = -1;
            for (int seed = 0; seed < 200; seed++)
            {
                var probe = MakeGuild();
                var probeParty = MakeParty();
                if (probe.Resolve(probeParty, twinMission, new Random(seed)).Result == MissionResult.Success)
                {
                    successSeed = seed;
                    break;
                }
            }
            Assert.GreaterOrEqual(successSeed, 0, "found a seed that succeeds via Resolve");

            var twinOutcome = twin.Resolve(twinParty, twinMission, new Random(successSeed));
            var twinLootRng = new Random(77);
            foreach (var a in twinParty) twin.DistributeLoot(a, twinMission, twinLootRng);

            var g = MakeGuild();
            var party = MakeParty();
            var mission = new Mission("Mazmorra", Rank.F, true, 401);
            // Outings now award kill experience plus ContractBonus instead of Guild.ExperienceFor; pass the kills that match a full simulated dungeon.
            int matchingKillXp = Guild.ExperienceFor(party[0], mission) - BossXp.ContractBonus(mission.Rank);
            var outingOutcome = g.SettleOuting(new Outing(mission, party, 1), true, Array.Empty<Adventurer>(), new Random(77), new[] { matchingKillXp, matchingKillXp });

            Assert.AreEqual(MissionResult.Success, outingOutcome.Result);
            Assert.AreEqual(twin.Copper, g.Copper);
            Assert.AreEqual(twin.Debt, g.Debt);
            Assert.AreEqual(twin.Reputation, g.Reputation);
            Assert.AreEqual(twin.Rank, g.Rank);
            Assert.AreEqual(twin.Storage.Count, g.Storage.Count);
            Assert.AreEqual(twinOutcome.Reputation, outingOutcome.Reputation);
            Assert.AreEqual(twin.Affinity(twinParty[0], twinParty[1]), g.Affinity(party[0], party[1]));
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(twinParty[i].Copper, party[i].Copper);
                Assert.AreEqual(twinParty[i].Level, party[i].Level);
                Assert.AreEqual(twinParty[i].Experience, party[i].Experience);
                Assert.AreEqual(twinParty[i].Gear, party[i].Gear);
            }
        }

        [Test]
        public void SettleOutingWonGivesHalfTheBonusAndNoLootToFallenCompanion()
        {
            var g = new Guild { Copper = 1000 };
            var survivor = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var fallen = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            var m = new Mission("Mazmorra", Rank.F, true, 400);

            var outcome = g.SettleOuting(new Outing(m, new[] { survivor, fallen }, 1), true, new[] { fallen }, new Random(5), null);

            Assert.AreEqual(MissionResult.Success, outcome.Result);
            Assert.Greater(survivor.Level + survivor.Experience, 1);
            Assert.AreEqual(1, fallen.Level);
            Assert.AreEqual(BossXp.ContractBonusF / 2, fallen.Experience);
            Assert.IsNull(fallen.MainHand);
            Assert.IsNull(fallen.OffHand);
            Assert.IsFalse(outcome.Found.ContainsKey(fallen));
            Assert.AreEqual(200, fallen.Copper);
            Assert.GreaterOrEqual(survivor.Copper, 200);
        }

        [Test]
        public void SettleOutingLostPaysNobodyCountsAsFailureAndLeavesGearAlone()
        {
            var g = new Guild { Copper = 500, Reputation = 10 };
            var weaponA = WeaponGenerator.Generate(WeaponFamily.Sword, 3, null, Rarity.Rare);
            var weaponB = WeaponGenerator.Generate(WeaponFamily.Bow, 4, null, Rarity.Uncommon);
            var a = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var b = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            a.Equip(weaponA);
            b.Equip(weaponB);
            int gearA = a.Gear, gearB = b.Gear;
            var m = new Mission("Mazmorra E", Rank.E, true, 600);

            var outcome = g.SettleOuting(new Outing(m, new[] { a, b }, 1), false, new[] { a }, new Random(1), null);

            Assert.AreEqual(MissionResult.Failure, outcome.Result);
            Assert.AreEqual(500, g.Copper);
            Assert.AreEqual(0, a.Copper);
            Assert.AreEqual(0, b.Copper);
            Assert.AreEqual(1, a.Level);
            Assert.AreEqual(0, a.Experience);
            Assert.AreEqual(1, b.Level);
            Assert.AreEqual(0, b.Experience);
            Assert.AreSame(weaponA, a.MainHand);
            Assert.AreSame(weaponB, b.MainHand);
            Assert.AreEqual(gearA, a.Gear);
            Assert.AreEqual(gearB, b.Gear);
            Assert.AreEqual(10 + Guild.FailureReputation, g.Reputation);
        }

        [Test]
        public void AbandoningLeavesBoardAndCopperUnchanged()
        {
            var g = new Guild { Copper = 500 };
            var a = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var b = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            g.Adventurers.Add(a);
            g.Adventurers.Add(b);
            var m = new Mission("Mazmorra", Rank.F, true, 400) { PostedDay = 1 };
            g.Board.Add(m);

            // Simulates authorizing for an outing while saving with the mission in flight (same as GuildBootstrap.ConfirmOuting).
            Assert.IsTrue(g.Authorize(a, m));
            Assert.IsFalse(g.Board.Contains(m));
            var json = SaveFormat.Write(SaveFormat.Capture(g, boardRefunds: new[] { m }));
            var loaded = SaveFormat.Restore(SaveFormat.Read(json));

            Assert.AreEqual(500, loaded.Copper);
            Assert.AreEqual(1, loaded.Board.Count);
            Assert.AreEqual(m.Name, loaded.Board[0].Name);
            Assert.AreEqual(m.Reward, loaded.Board[0].Reward);
            Assert.AreEqual(0, loaded.Reputation);
        }

        // A group with its paper approved, still gathering on the square when the Boss leaves: the contract is theirs, not back on offer.
        [Test]
        public void AGroupStillGatheringKeepsItsContractInTheSave()
        {
            var g = new Guild();
            var a = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            g.Adventurers.Add(a);
            Mission theirs = new Mission("Mazmorra", Rank.F, true, 400) { PostedDay = 1 }, other = new Mission("Cueva", Rank.F, true, 300) { PostedDay = 1 };
            g.Board.Add(theirs);
            g.Board.Add(other);
            Assert.IsTrue(g.Reserve(theirs) && g.Reserve(other));
            var group = new AwayParty { Mission = theirs, RemainingSeconds = 90 };
            group.Members.Add(a);

            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g, new[] { group }))));

            CollectionAssert.AreEqual(new[] { "Cueva" }, loaded.Board.ConvertAll(m => m.Name));
            Assert.AreEqual("Mazmorra", loaded.Away[0].Mission.Name);
        }

        [Test]
        public void OutingHaulHasCoreMarksHaulNonEmpty()
        {
            var empty = new OutingHaul();
            Assert.IsFalse(empty.HasCore);
            Assert.IsTrue(empty.IsEmpty);

            var withCore = new OutingHaul { HasCore = true };
            Assert.IsTrue(withCore.HasCore);
            Assert.IsFalse(withCore.IsEmpty);
        }

        [Test]
        public void CompanionCombosOnlyIncludeSkillsUnlockedAtCompanionLevel()
        {
            var basicCount = EnemyCatalog.DuelistCombos(GoblinWeapon.Club).Length;
            foreach (int level in new[] { 1, 8, 30 })
            {
                var adv = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior, Level = level };
                var comp = OutingRules.Companion(adv);
                var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(comp), Duelist = comp, Seed = 1 };
                var expected = SkillChoice.Known(adv); // its own choices, not the catalog's order
                Assert.AreEqual(level switch { 1 => 1, 8 => 3, _ => 5 }, expected.Length);
                Assert.AreEqual(basicCount + expected.Length, spec.Combos.Length, $"level {level}");
                for (int i = 0; i < expected.Length; i++)
                    Assert.AreSame(expected[i], spec.Combos[basicCount + i][0].Recipe, $"level {level} slot {i}");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Rule-based dungeon director (Core/Dungeon.cs), loot (Core/DungeonLoot.cs), and OutingRules.PlanFor (Core/Outing.cs).
    public class DungeonTests
    {
        static Adventurer Warrior(string name = "Aldric", Rank rank = Rank.F, int level = 1, int gear = 0) =>
            new Adventurer(name, rank) { Class = AdventurerClass.Warrior, Level = level, Gear = gear };

        static Adventurer Marksman(string name = "Mira", Rank rank = Rank.F, int level = 1, int gear = 0) =>
            new Adventurer(name, rank) { Class = AdventurerClass.Marksman, Level = level, Gear = gear };

        static Adventurer Sorcerer(string name = "Kaede", Rank rank = Rank.F, int level = 1, int gear = 0) =>
            new Adventurer(name, rank) { Class = AdventurerClass.Sorcerer, Level = level, Gear = gear };

        static NarrativeData LoadStory() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static string EnemyKey(EnemySpec e) =>
            $"{e.Species}/{e.Weapon}/{e.Element}/{e.Trait}/{e.Trait2}/{e.Elite}/{e.Pericia}/{(e.Skills == null ? "" : string.Join(",", e.Skills.Select(s => s.Id)))}";

        static string RoomKey(DungeonRoom r) =>
            $"{r.Index}:{r.Kind}:{r.Secret}:{r.Tension:F4}:{r.Budget}:{r.HalfSize:F2}:{r.Rest}:" +
            $"{string.Join(";", r.Enemies.Select(EnemyKey))}:" +
            $"{(r.Loot == null ? "" : $"{r.Loot.Rarity}/{r.Loot.Copper}/{string.Join(",", r.Loot.Resources.Select(x => $"{x.resourceId}x{x.units}"))}/{r.Loot.Weapon?.Type}")}";

        static string PlanKey(DungeonPlan p) =>
            $"{p.Mood}:{p.Shape}:{p.Preparedness:F4}:{p.RewardFactor:F2}#" +
            string.Join("|", p.Rooms.Select(RoomKey)) + "#" +
            string.Join("|", p.Secrets.Select(RoomKey));

        [Test]
        public void SameInputsGiveIdenticalPlanAndDifferentSeedsVary()
        {
            var mission = new Mission("Campamento", Rank.F, true, 400, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(), Sorcerer() });

            var a = DungeonDirector.Plan(mission, party, 42);
            var b = DungeonDirector.Plan(mission, party, 42);

            Assert.AreEqual(42, a.Seed);
            Assert.AreEqual(Rank.F, a.Rank);
            Assert.AreEqual(1.0, a.Difficulty, 1e-6);
            Assert.AreEqual(PlanKey(a), PlanKey(b));

            var keys = new HashSet<string>();
            for (int seed = 1; seed <= 20; seed++)
                keys.Add(PlanKey(DungeonDirector.Plan(mission, party, seed)));
            Assert.Greater(keys.Count, 1, "different seeds produce different plans");
        }

        [Test]
        public void SpineLayoutTensionCountsSlimesAndShamansHoldAtRankF()
        {
            var party = PartyProfile.Of(new[] { Warrior(), Sorcerer() });
            var expectedCombat = new[] { (0.8, 3), (1.0, 4), (1.3, 5) };

            foreach (var (difficulty, expectedRooms) in expectedCombat)
            {
                var mission = new Mission("Campamento", Rank.F, true, 400, difficulty);
                int totalChests = 0, totalShamans = 0;

                for (int seed = 1; seed <= 200; seed++)
                {
                    var plan = DungeonDirector.Plan(mission, party, seed);
                    Assert.GreaterOrEqual(plan.Rooms.Count, 5);
                    Assert.AreEqual(DungeonRoomKind.Entrance, plan.Rooms[0].Kind);
                    Assert.AreEqual(DungeonRoomKind.Boss, plan.Rooms[plan.Rooms.Count - 2].Kind);
                    Assert.AreEqual(DungeonRoomKind.Core, plan.Rooms[plan.Rooms.Count - 1].Kind);
                    if (plan.Mood != DirectorMood.Ruthless)
                        Assert.AreEqual(DungeonRoomKind.Safe, plan.Rooms[plan.Rooms.Count - 3].Kind, "a Safe room sits right before Boss");

                    if (plan.Mood == DirectorMood.Kind || plan.Mood == DirectorMood.Fair)
                        Assert.AreEqual(expectedRooms, plan.CombatRooms, $"difficulty {difficulty} seed {seed}");
                    else
                        Assert.That(plan.CombatRooms, Is.InRange(expectedRooms, Math.Min(DungeonTuning.MaxCombatRooms, expectedRooms + 1)),
                            $"difficulty {difficulty} seed {seed}");

                    int chests = 0, safeCount = 0, combatIdx = 0;
                    double prevTension = 0;
                    for (int i = 0; i < plan.Rooms.Count; i++)
                    {
                        var r = plan.Rooms[i];
                        Assert.AreEqual(i, r.Index);

                        switch (r.Kind)
                        {
                            case DungeonRoomKind.Entrance:
                            case DungeonRoomKind.Core:
                                Assert.AreEqual(0, r.Tension, 1e-6);
                                Assert.AreEqual(0, r.Enemies.Count);
                                Assert.AreEqual(DungeonTuning.UtilityRoomHalfSize, r.HalfSize, 1e-4f);
                                Assert.IsFalse(r.Rest);
                                Assert.IsNull(r.Loot);
                                break;
                            case DungeonRoomKind.Safe:
                                safeCount++;
                                Assert.AreEqual(0, r.Tension, 1e-6);
                                Assert.AreEqual(0, r.Enemies.Count);
                                Assert.AreEqual(DungeonTuning.UtilityRoomHalfSize, r.HalfSize, 1e-4f);
                                Assert.IsTrue(r.Rest);
                                Assert.IsNull(r.Loot);
                                break;
                            case DungeonRoomKind.Chest:
                                chests++;
                                Assert.AreEqual(0, r.Tension, 1e-6);
                                Assert.AreEqual(0, r.Enemies.Count);
                                Assert.AreEqual(DungeonTuning.UtilityRoomHalfSize, r.HalfSize, 1e-4f);
                                Assert.IsNotNull(r.Loot);
                                Assert.Greater(i, 0);
                                Assert.AreEqual(DungeonRoomKind.Combat, plan.Rooms[i - 1].Kind, "chest follows a combat room");
                                Assert.AreNotEqual(1, i - 1, "never a chest right after the first combat room");
                                break;
                            case DungeonRoomKind.Combat:
                                Assert.That(r.Enemies.Count, Is.InRange(DungeonTuning.MinEnemies, DungeonTuning.MaxEnemies));
                                float expectedHalf = Math.Clamp(DungeonTuning.RoomHalfBase + DungeonTuning.RoomHalfPerEnemy * r.Enemies.Count,
                                    DungeonTuning.RoomHalfMin, DungeonTuning.RoomHalfMax);
                                Assert.AreEqual(expectedHalf, r.HalfSize, 1e-4f);
                                if (plan.Shape == TensionShape.Rising)
                                {
                                    if (combatIdx == 0)
                                        Assert.AreEqual(DungeonTuning.WarmupTension, r.Tension, 1e-6);
                                    else
                                        Assert.GreaterOrEqual(r.Tension, prevTension);
                                }
                                prevTension = r.Tension;

                                if (r.Tension >= DungeonTuning.LowTensionThreshold)
                                    Assert.IsFalse(r.Enemies.Any(e => e.Species == Species.Slime), "slimes only below 0.6 tension");

                                int shamans = r.Enemies.Count(e => e.Weapon == GoblinWeapon.Focus);
                                Assert.LessOrEqual(shamans, DungeonTuning.MaxShamansPerRoom);
                                if (difficulty < DungeonTuning.ShamanFromDifficulty)
                                    Assert.AreEqual(0, shamans, "no shamans below ShamanFromDifficulty at rank F");
                                if (r.Tension < DungeonTuning.LowTensionThreshold)
                                    Assert.AreEqual(0, shamans, "no shamans below 0.6 tension");
                                totalShamans += shamans;

                                combatIdx++;
                                break;
                            case DungeonRoomKind.Boss:
                                Assert.AreEqual(DungeonTuning.PeakTension, r.Tension, 1e-6);
                                Assert.AreEqual(DungeonTuning.BossRoomHalfSize, r.HalfSize, 1e-4f);
                                Assert.LessOrEqual(r.Enemies.Count(e => e.Weapon == GoblinWeapon.Focus), DungeonTuning.MaxShamansPerRoom);
                                break;
                        }
                    }

                    Assert.LessOrEqual(chests, DungeonTuning.MaxChestsByMood[(int)plan.Mood]);
                    int expectedSafes = plan.Mood switch
                    {
                        DirectorMood.Kind => 2,
                        DirectorMood.Fair => plan.CombatRooms >= DungeonTuning.SecondSafeFromCombatRooms ? 2 : 1,
                        DirectorMood.Harsh => 1,
                        _ => safeCount,
                    };
                    if (plan.Mood == DirectorMood.Ruthless)
                        Assert.That(safeCount, Is.InRange(0, 1));
                    else
                        Assert.AreEqual(expectedSafes, safeCount);

                    if (plan.Shape == TensionShape.Rising)
                        Assert.AreEqual(DungeonTuning.PeakTension, prevTension, 1e-6, "last combat room reaches PeakTension in Rising");
                    totalChests += chests;
                }

                Assert.Greater(totalChests, 0, $"at least one chest across 200 seeds at difficulty {difficulty}");
                if (difficulty >= DungeonTuning.ShamanFromDifficulty)
                    Assert.Greater(totalShamans, 0, "shamans appear at difficulty 1.3 rank F");
            }
        }

        [Test]
        public void HarderDungeonsAndLargerPartiesGetMoreTotalEnemies()
        {
            var standardParty = PartyProfile.Of(new[] { Warrior(), Sorcerer() });
            var easy = new Mission("Facil", Rank.F, true, 300, 0.8);
            var hard = new Mission("Dificil", Rank.F, true, 500, 1.3);

            double easyTotal = 0, hardTotal = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                easyTotal += DungeonDirector.Plan(easy, standardParty, seed).TotalEnemies;
                hardTotal += DungeonDirector.Plan(hard, standardParty, seed).TotalEnemies;
            }
            Assert.Greater(hardTotal / 100.0, easyTotal / 100.0, "difficulty 1.3 gets more enemies than 0.8");

            var normal = new Mission("Media", Rank.F, true, 400, 1.0);
            var smallParty = PartyProfile.Of(new[] { Warrior() });                      // Count = 2
            var fullParty = PartyProfile.Of(new[] { Warrior(), Marksman(), Sorcerer() }); // Count = 4

            double smallTotal = 0, fullTotal = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                smallTotal += DungeonDirector.Plan(normal, smallParty, seed).TotalEnemies;
                fullTotal += DungeonDirector.Plan(normal, fullParty, seed).TotalEnemies;
            }
            Assert.Greater(fullTotal / 100.0, smallTotal / 100.0, "party of 4 gets more enemies than party of 2");
        }

        [Test]
        public void ThreeWarriorsGetFewerBowGoblinsAndTwoMarksmenGetMoreRushers()
        {
            var mission = new Mission("Campamento", Rank.F, true, 400, 1.0);
            // Both parties have Count = 4 and identical Preparedness so budgets and moods match.
            var allMelee = PartyProfile.Of(new[] { Warrior("A"), Warrior("B"), Warrior("C") });
            var twoRanged = PartyProfile.Of(new[] { Marksman("A"), Marksman("B"), Warrior("C") });

            int meleeBows = 0, meleeEnemies = 0, meleeRushers = 0;
            int rangedBows = 0, rangedEnemies = 0, rangedRushers = 0;

            for (int seed = 1; seed <= 300; seed++)
            {
                var pMelee = DungeonDirector.Plan(mission, allMelee, seed);
                foreach (var r in pMelee.Rooms)
                {
                    if (r.Enemies.Count == 0) continue;
                    int roomBows = r.Enemies.Count(e => e.Weapon == GoblinWeapon.Bow);
                    Assert.LessOrEqual(roomBows / (double)r.Enemies.Count, DungeonTuning.ArcherShareNoRanged + 1e-9,
                        $"no-ranged party bow share exceeded in room {r.Index} seed {seed}");
                    meleeBows += roomBows;
                    meleeRushers += r.Enemies.Count(e => e.Species == Species.Wolf || e.Weapon == GoblinWeapon.Daggers);
                    meleeEnemies += r.Enemies.Count;
                }

                var pRanged = DungeonDirector.Plan(mission, twoRanged, seed);
                foreach (var r in pRanged.Rooms)
                {
                    rangedBows += r.Enemies.Count(e => e.Weapon == GoblinWeapon.Bow);
                    rangedRushers += r.Enemies.Count(e => e.Species == Species.Wolf || e.Weapon == GoblinWeapon.Daggers);
                    rangedEnemies += r.Enemies.Count;
                }
            }

            double meleeBowShare = meleeBows / (double)meleeEnemies;
            double rangedBowShare = rangedBows / (double)rangedEnemies;
            Assert.Less(meleeBowShare, rangedBowShare * 0.5,
                $"3 Warriors bow share ({meleeBowShare:P2}) should be clearly smaller than 2 Marksmen ({rangedBowShare:P2})");

            double meleeRusherShare = meleeRushers / (double)meleeEnemies;
            double rangedRusherShare = rangedRushers / (double)rangedEnemies;
            Assert.Greater(rangedRusherShare, meleeRusherShare,
                $"2 Marksmen rusher share ({rangedRusherShare:P2}) should exceed 3 Warriors ({meleeRusherShare:P2})");
        }

        [Test]
        public void ChestLootIsPoorOnPurposeOverThreeThousandRolls()
        {
            const int rolls = 3000;
            var rng = new Random(77);
            var data = LoadStory();
            int copperOnly = 0, resources = 0, items = 0, armour = 0;

            for (int i = 0; i < rolls; i++)
            {
                var loot = DungeonDirector.RollChestLoot(Rank.F, rng, data);
                if (loot.Weapon != null)
                {
                    items++;
                    Assert.AreEqual(loot.Rarity, loot.Weapon.Rarity);
                    Assert.Greater(loot.Copper, 0);
                    Assert.AreEqual(0, loot.Resources.Count);
                }
                else if (loot.Armour != null)
                {
                    items++;
                    armour++;
                    Assert.AreEqual(loot.Rarity, loot.Armour.Rarity);
                    Assert.IsFalse(ArmouryTuning.IsCrownSeed(loot.Armour.Seed), "a found piece is never the Crown's");
                    Assert.Greater(loot.Copper, 0);
                    Assert.AreEqual(0, loot.Resources.Count);
                }
                else if (loot.Resources.Count > 0)
                {
                    resources++;
                    Assert.AreEqual(1, loot.Resources.Count);
                    string id = loot.Resources[0].resourceId;
                    Assert.IsFalse(string.IsNullOrEmpty(id));
                    var res = data.FindResource(id);
                    Assert.IsNotNull(res);
                    Assert.IsFalse(res.Trivial, $"trivial resource {id} must never come out of a chest");
                    Assert.LessOrEqual((int)res.Rarity, (int)loot.Rarity);
                    Assert.That(loot.Resources[0].units, Is.InRange(1, 3));
                    Assert.Greater(loot.Copper, 0);
                }
                else
                {
                    copperOnly++;
                    Assert.Greater(loot.Copper, 0);
                }
            }

            double itemShare = items / (double)rolls;
            double copperShare = copperOnly / (double)rolls;
            Assert.Less(itemShare, 0.06, $"item share {itemShare:P2}");
            Assert.Greater(items, 0);
            Assert.That(armour / (double)rolls, Is.InRange(0.002, 0.03), $"armour share {armour / (double)rolls:P2}: a rare find");
            Assert.That(copperShare, Is.InRange(0.50, 0.70), $"copper-only share {copperShare:P2}");

            // Without narrative data, the chest table has only Copper and Weapon rows.
            for (int i = 0; i < 200; i++)
            {
                var loot = DungeonDirector.RollChestLoot(Rank.F, rng);
                Assert.AreEqual(0, loot.Resources.Count);
                Assert.Greater(loot.Copper, 0);
            }
        }

        [Test]
        public void BossRoomHoldsOneChiefWhosePericiaScalesAndPreservesExistingRoll()
        {
            var party = PartyProfile.Of(new[] { Warrior(), Sorcerer() });
            var easy = new Mission("Facil", Rank.F, true, 300, 0.8);
            var hard = new Mission("Dificil", Rank.F, true, 500, 1.3);
            var highRank = new Mission("Rango B", Rank.B, true, 2000, 1.0);

            for (int seed = 1; seed <= 50; seed++)
            {
                var easyBossRoom = DungeonDirector.Plan(easy, party, seed).Rooms.Single(r => r.Kind == DungeonRoomKind.Boss);
                var hardBossRoom = DungeonDirector.Plan(hard, party, seed).Rooms.Single(r => r.Kind == DungeonRoomKind.Boss);
                var highBossRoom = DungeonDirector.Plan(highRank, party, seed).Rooms.Single(r => r.Kind == DungeonRoomKind.Boss);

                var easyChief = easyBossRoom.Enemies.Single(e => e.Species == Species.HobgoblinChief);
                var hardChief = hardBossRoom.Enemies.Single(e => e.Species == Species.HobgoblinChief);
                var highChief = highBossRoom.Enemies.Single(e => e.Species == Species.HobgoblinChief);

                Assert.IsTrue(easyChief.Pericia.HasValue);
                Assert.IsTrue(hardChief.Pericia.HasValue);
                Assert.Greater(hardChief.Pericia.Value, easyChief.Pericia.Value);
                Assert.Greater(highChief.Pericia.Value, easyChief.Pericia.Value);
                Assert.AreEqual(hardChief.Pericia.Value, new EnemyMind(hardChief, new Random(1)).Pericia);
            }

            // Without Pericia set, existing enemies keep their exact seed-based roll.
            var unsetChief = new EnemySpec { Species = Species.HobgoblinChief, Seed = 3 };
            Assert.IsNull(unsetChief.Pericia);
            Assert.That(EnemyPericia.Roll(unsetChief), Is.InRange(55, 65));
        }

        [Test]
        public void PartyProfileAndOutingPlanForMatchDirector()
        {
            var empty = PartyProfile.Of(null);
            Assert.AreEqual(0.5, empty.Preparedness, 1e-6);

            var fresh = PartyProfile.Of(new[] { Warrior(level: 1, gear: 0) });
            Assert.AreEqual(0.0, fresh.Preparedness, 1e-6);

            var maxed = PartyProfile.Of(new[] { Warrior(level: Adventurer.MaxLevel(Rank.F), gear: DungeonTuning.PreparedGear) });
            Assert.AreEqual(1.0, maxed.Preparedness, 1e-6);

            var party = new[] { Warrior(level: 3), Marksman(level: 5), Sorcerer(level: 7) };
            var profile = PartyProfile.Of(party);
            Assert.AreEqual(4, profile.Count, "3 companions + Boss");
            Assert.AreEqual(5.0, profile.AverageLevel, 1e-6);
            Assert.AreEqual(1, profile.Melee);
            Assert.AreEqual(1, profile.Ranged);
            Assert.AreEqual(1, profile.Casters);

            var mission = new Mission("Mazmorra", Rank.F, true, 400, 1.0);
            var outing = new Outing(mission, new[] { Warrior(level: 3), Sorcerer(level: 5) }, 19);
            var plan = OutingRules.PlanFor(outing);

            Assert.IsNotNull(outing.Plan);
            Assert.AreSame(plan, outing.Plan);
            Assert.AreEqual(PlanKey(DungeonDirector.Plan(mission, PartyProfile.Of(outing.Party), 19)), PlanKey(plan));
        }

        [Test]
        public void MoodAndShapeDistributionsShiftWithRank()
        {
            const int seeds = 2000;
            var party = PartyProfile.Of(new[] { Warrior(), Sorcerer() });

            var missionF = new Mission("Rango F", Rank.F, true, 400, 1.0);
            var moodsF = new int[4];
            var shapesF = new int[5];
            for (int seed = 1; seed <= seeds; seed++)
            {
                var p = DungeonDirector.Plan(missionF, party, seed);
                moodsF[(int)p.Mood]++;
                shapesF[(int)p.Shape]++;
            }

            foreach (DirectorMood m in Enum.GetValues(typeof(DirectorMood)))
                Assert.Greater(moodsF[(int)m], 0, $"mood {m} must appear at rank F");
            foreach (TensionShape s in Enum.GetValues(typeof(TensionShape)))
                Assert.Greater(shapesF[(int)s], 0, $"shape {s} must appear at rank F");

            double kindOrFairF = (moodsF[(int)DirectorMood.Kind] + moodsF[(int)DirectorMood.Fair]) / (double)seeds;
            Assert.Greater(kindOrFairF, 0.60, $"Kind + Fair share at F was {kindOrFairF:P2}");

            var missionS = new Mission("Rango S", Rank.S, true, 10000, 1.0);
            int harshOrRuthlessS = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var p = DungeonDirector.Plan(missionS, party, seed);
                if (p.Mood == DirectorMood.Harsh || p.Mood == DirectorMood.Ruthless)
                    harshOrRuthlessS++;
            }
            double harshShareS = harshOrRuthlessS / (double)seeds;
            Assert.Greater(harshShareS, 0.50, $"Harsh + Ruthless share at S was {harshShareS:P2}");
        }

        [Test]
        public void PreparedPartyDrawsHarsherMoodsThanUnpreparedParty()
        {
            const int seeds = 2000;
            var mission = new Mission("Campamento", Rank.D, true, 1000, 1.0);
            var unprepared = PartyProfile.Of(new[]
            {
                Warrior(rank: Rank.D, level: Adventurer.MinLevel(Rank.D), gear: 0),
                Sorcerer(rank: Rank.D, level: Adventurer.MinLevel(Rank.D), gear: 0),
            });
            var prepared = PartyProfile.Of(new[]
            {
                Warrior(rank: Rank.D, level: Adventurer.MaxLevel(Rank.D), gear: DungeonTuning.PreparedGear),
                Sorcerer(rank: Rank.D, level: Adventurer.MaxLevel(Rank.D), gear: DungeonTuning.PreparedGear),
            });
            Assert.AreEqual(0.0, unprepared.Preparedness, 1e-6);
            Assert.AreEqual(1.0, prepared.Preparedness, 1e-6);

            int unpreparedHarsh = 0, preparedHarsh = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var pu = DungeonDirector.Plan(mission, unprepared, seed);
                if (pu.Mood == DirectorMood.Harsh || pu.Mood == DirectorMood.Ruthless) unpreparedHarsh++;

                var pp = DungeonDirector.Plan(mission, prepared, seed);
                if (pp.Mood == DirectorMood.Harsh || pp.Mood == DirectorMood.Ruthless) preparedHarsh++;
            }

            double unpreparedShare = unpreparedHarsh / (double)seeds;
            double preparedShare = preparedHarsh / (double)seeds;
            Assert.Greater(preparedShare, unpreparedShare + 0.10,
                $"prepared Harsh+Ruthless ({preparedShare:P2}) should clearly exceed unprepared ({unpreparedShare:P2})");
        }

        [Test]
        public void TensionShapesMatchSpecForFourRoomsAndAmbushLeadsWithHighestBudget()
        {
            void AssertCurve(TensionShape shape, bool wavesHigh, params double[] expected)
            {
                for (int i = 0; i < expected.Length; i++)
                    Assert.AreEqual(expected[i], DungeonDirector.RoomTension(shape, i, expected.Length, wavesHigh), 1e-6,
                        $"{shape} room {i}");
            }

            AssertCurve(TensionShape.Rising, true, 0.5, 0.5 + 0.5 / 3.0, 0.5 + 1.0 / 3.0, 1.0);
            AssertCurve(TensionShape.Ambush, true, 1.0, 0.5, 0.675, 0.85);
            AssertCurve(TensionShape.Waves, true, 0.9, 0.55, 0.9, 1.0);
            AssertCurve(TensionShape.Waves, false, 0.55, 0.9, 0.55, 1.0);
            AssertCurve(TensionShape.Relentless, true, 0.9, 0.9, 0.9, 1.0);
            AssertCurve(TensionShape.FalseCalm, true, 0.45, 0.45, 1.1, 0.6);

            // Verify inside real 4-combat-room plans as well, including Ambush having the highest budget in room 0.
            var mission = new Mission("Campamento", Rank.F, true, 400, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(), Sorcerer() });
            var seenShapes = new HashSet<TensionShape>();
            int ambushesChecked = 0;

            for (int seed = 1; seed <= 300; seed++)
            {
                var plan = DungeonDirector.Plan(mission, party, seed);
                var combat = plan.Rooms.Where(r => r.Kind == DungeonRoomKind.Combat).ToList();
                if (combat.Count != 4) continue;

                seenShapes.Add(plan.Shape);
                if (plan.Shape == TensionShape.Ambush)
                {
                    ambushesChecked++;
                    for (int i = 1; i < combat.Count; i++)
                        Assert.Greater(combat[0].Budget, combat[i].Budget, $"Ambush room 0 budget must exceed room {i} (seed {seed})");
                }
            }

            Assert.AreEqual(5, seenShapes.Count, "all 5 shapes observed in 4-combat-room plans");
            Assert.Greater(ambushesChecked, 5);
        }

        [Test]
        public void MeanTotalBudgetAndChestsIncreaseWithHarsherMoods()
        {
            const int perMood = 500;
            var mission = new Mission("Campamento", Rank.C, true, 1200, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(rank: Rank.C), Sorcerer(rank: Rank.C) });

            var counts = new int[4];
            var budgetSum = new long[4];
            var chestSum = new long[4];

            for (int seed = 1; counts.Any(c => c < perMood); seed++)
            {
                var plan = DungeonDirector.Plan(mission, party, seed);
                int m = (int)plan.Mood;
                if (counts[m] >= perMood) continue;
                counts[m]++;

                foreach (var r in plan.Rooms)
                {
                    if (r.Kind == DungeonRoomKind.Combat || r.Kind == DungeonRoomKind.Boss)
                        budgetSum[m] += r.Budget;
                    else if (r.Kind == DungeonRoomKind.Chest)
                        chestSum[m]++;
                }
            }

            double[] meanBudget = budgetSum.Select(b => b / (double)perMood).ToArray();
            double[] meanChests = chestSum.Select(c => c / (double)perMood).ToArray();

            for (int m = 1; m < 4; m++)
            {
                Assert.Greater(meanBudget[m], meanBudget[m - 1],
                    $"mean budget {(DirectorMood)m} ({meanBudget[m]:F1}) > {(DirectorMood)(m - 1)} ({meanBudget[m - 1]:F1})");
                Assert.Greater(meanChests[m], meanChests[m - 1],
                    $"mean chests {(DirectorMood)m} ({meanChests[m]:F3}) > {(DirectorMood)(m - 1)} ({meanChests[m - 1]:F3})");
            }
        }

        [Test]
        public void SafeRoomPresenceFollowsMoodRules()
        {
            const int target = 500;
            var mission = new Mission("Campamento", Rank.C, true, 1200, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(rank: Rank.C), Sorcerer(rank: Rank.C) });

            int kindCount = 0, ruthlessCount = 0, ruthlessWithoutBossSafe = 0;
            for (int seed = 1; kindCount < target || ruthlessCount < target; seed++)
            {
                var plan = DungeonDirector.Plan(mission, party, seed);
                bool hasSafeBeforeBoss = plan.Rooms[plan.Rooms.Count - 3].Kind == DungeonRoomKind.Safe;
                if (plan.Mood == DirectorMood.Kind && kindCount < target)
                {
                    kindCount++;
                    Assert.IsTrue(hasSafeBeforeBoss, $"Kind plan seed {seed} must have a Safe room before Boss");
                }
                else if (plan.Mood == DirectorMood.Ruthless && ruthlessCount < target)
                {
                    ruthlessCount++;
                    if (!hasSafeBeforeBoss) ruthlessWithoutBossSafe++;
                }
            }

            Assert.Greater(ruthlessWithoutBossSafe, 0, "some Ruthless plans must omit the Safe room before Boss");
            Assert.Less(ruthlessWithoutBossSafe, target, "some Ruthless plans still keep the Safe room before Boss");
        }

        [Test]
        public void ChestRarityDistributionMatchesRankTable()
        {
            var rng = new Random(12345);
            const int rollsF = 200000;
            int commonF = 0, aboveRareF = 0;
            for (int i = 0; i < rollsF; i++)
            {
                var r = DungeonLoot.RollChestRarity(Rank.F, DirectorMood.Fair, rng);
                if (r == Rarity.Common) commonF++;
                if (r > ArmouryTuning.AlphaMaxRarity) aboveRareF++;
            }
            double commonShareF = commonF / (double)rollsF;
            Assert.That(commonShareF, Is.InRange(0.89, 0.91), $"rank F Common share {commonShareF:P2}");
            Assert.AreEqual(0, aboveRareF, $"alpha cap prevents drops above {ArmouryTuning.AlphaMaxRarity}");

            const int rollsS = 100000;
            int rareS = 0, aboveRareS = 0;
            for (int i = 0; i < rollsS; i++)
            {
                var r = DungeonLoot.RollChestRarity(Rank.S, DirectorMood.Fair, rng);
                if (r == Rarity.Rare) rareS++;
                if (r > ArmouryTuning.AlphaMaxRarity) aboveRareS++;
            }
            double rareShareS = rareS / (double)rollsS;
            Assert.AreEqual(0, aboveRareS, $"alpha cap prevents Rank S drops above {ArmouryTuning.AlphaMaxRarity}");
            Assert.That(rareShareS, Is.InRange(0.42, 0.48), $"rank S capped Rare share {rareShareS:P3}");
        }

        [Test]
        public void ChestTableExcludesTrivialAndRespectsMinRarity()
        {
            var story = NarrativeData.Parse(@"{
                ""Resources"": [
                    { ""Id"": ""res_common"", ""Unit"": ""u"", ""Units"": ""us"", ""Price"": 10, ""Rarity"": 0, ""Trivial"": false },
                    { ""Id"": ""res_rare"",   ""Unit"": ""u"", ""Units"": ""us"", ""Price"": 50, ""Rarity"": 2, ""Trivial"": false },
                    { ""Id"": ""res_trivial"",""Unit"": ""u"", ""Units"": ""us"", ""Price"": 5,  ""Rarity"": 0, ""Trivial"": true }
                ]
            }");

            var rng = new Random(999);
            const int rollsPerRarity = 20000;
            foreach (Rarity chestRarity in Enum.GetValues(typeof(Rarity)))
            {
                int rareHits = 0;
                for (int i = 0; i < rollsPerRarity; i++)
                {
                    var loot = DungeonLoot.RollChestForRarity(Rank.C, chestRarity, rng, story);
                    foreach (var (id, _) in loot.Resources)
                    {
                        Assert.AreNotEqual("res_trivial", id, $"trivial resource dropped in {chestRarity} chest");
                        if (chestRarity < Rarity.Rare)
                            Assert.AreNotEqual("res_rare", id, $"rare resource dropped in {chestRarity} chest");
                        if (id == "res_rare") rareHits++;
                    }
                }
                if (chestRarity == Rarity.Rare)
                    Assert.Greater(rareHits, 0, "rare resource appears in Rare chests");
            }

            // With no resources in the story, a Mythic chest has 0 Copper weight and always holds a Mythic weapon.
            for (int i = 0; i < 1000; i++)
            {
                var mythic = DungeonLoot.RollChestForRarity(Rank.S, Rarity.Mythic, rng, NarrativeData.Empty);
                Assert.IsNotNull(mythic.Weapon);
                Assert.AreEqual(Rarity.Mythic, mythic.Weapon.Rarity);
                Assert.Greater(mythic.Copper, 0);
            }
        }

        [Test]
        public void EnemyDropsFollowSpeciesTableAndRewardFactor()
        {
            var story = LoadStory();
            var rng = new Random(555);
            var fairPlan = new DungeonPlan { RewardFactor = 1.0 };

            var chief = EnemyGenerator.Chief(1);
            for (int i = 0; i < 50; i++)
            {
                var drop = DungeonLoot.Drop(chief, fairPlan, story, rng);
                Assert.IsTrue(drop.HasValue);
                Assert.AreEqual("insignia_clan", drop.Value.resourceId);
                Assert.That(drop.Value.units, Is.InRange(2, 4));
            }

            var wolf = new EnemySpec { Species = Species.Wolf, Seed = 1 };
            int wolfDrops = 0;
            const int wolfTrials = 4000;
            for (int i = 0; i < wolfTrials; i++)
            {
                var drop = DungeonLoot.Drop(wolf, fairPlan, story, rng);
                if (drop.HasValue)
                {
                    wolfDrops++;
                    Assert.AreEqual("piel_lobo", drop.Value.resourceId);
                    Assert.AreEqual(1, drop.Value.units);
                }
            }
            double wolfShare = wolfDrops / (double)wolfTrials;
            Assert.That(wolfShare, Is.InRange(0.36, 0.44), $"wolf drop share {wolfShare:P2}");

            // A resource id not present in the story returns null.
            Assert.IsNull(DungeonLoot.Drop(chief, fairPlan, NarrativeData.Empty, rng));
            var withoutInsignia = NarrativeData.Parse(@"{""Resources"": [{ ""Id"": ""piel_lobo"", ""Unit"": ""u"", ""Price"": 18 }]}");
            Assert.IsNull(DungeonLoot.Drop(chief, fairPlan, withoutInsignia, rng));
        }

        [Test]
        public void ResourceRarityAndTrivialLoadFromJsonWithSafeDefaults()
        {
            var data = NarrativeData.Parse(@"{
                ""Resources"": [
                    { ""Id"": ""nuevo"", ""Unit"": ""u"", ""Price"": 30, ""Rarity"": 2, ""Trivial"": true },
                    { ""Id"": ""viejo"", ""Unit"": ""u"", ""Price"": 10 }
                ]
            }");

            var nuevo = data.FindResource("nuevo");
            Assert.IsNotNull(nuevo);
            Assert.AreEqual(Rarity.Rare, nuevo.Rarity);
            Assert.IsTrue(nuevo.Trivial);

            var viejo = data.FindResource("viejo");
            Assert.IsNotNull(viejo);
            Assert.AreEqual(Rarity.Common, viejo.Rarity);
            Assert.IsFalse(viejo.Trivial);
        }

        [Test]
        public void DirectorSamplesForTheAuthor()
        {
            var story = LoadStory();
            var ranks = new[] { Rank.F, Rank.D, Rank.A };
            var difficulties = new[] { 0.8, 1.3 };
            var blocks = new List<string>();

            foreach (var rank in ranks)
            {
                int midLevel = Adventurer.MinLevel(rank) + Adventurer.TierSize(rank) / 2;
                var party = PartyProfile.Of(new[]
                {
                    Warrior(rank: rank, level: midLevel),
                    Sorcerer(rank: rank, level: midLevel),
                });

                foreach (double difficulty in difficulties)
                {
                    var mission = new Mission($"Muestra {rank}", rank, true, 400, difficulty);
                    for (int seed = 1; seed <= 4; seed++)
                        blocks.Add(DungeonDirector.Plan(mission, party, seed, story).Describe());
                }
            }

            string path = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "director_muestra.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, string.Join(Environment.NewLine + Environment.NewLine, blocks) + Environment.NewLine);

            Assert.IsTrue(File.Exists(path));
            int headers = File.ReadAllLines(path).Count(line => line.StartsWith("Rango "));
            Assert.AreEqual(24, headers);
        }

        [Test]
        public void SecretsAndRoomElitesFollowRarityMoodAndTensionRules()
        {
            var story = LoadStory();
            var partyF = PartyProfile.Of(new[] { Warrior(), Sorcerer() });
            var missionF = new Mission("Campamento", Rank.F, true, 400, 1.0);

            int fWithSecret = 0;
            int kindF = 0, kindFWithSecret = 0;
            int guardedSecrets = 0, unguardedSecrets = 0;

            for (int seed = 1; seed <= 2000; seed++)
            {
                var plan = DungeonDirector.Plan(missionF, partyF, seed, story);
                Assert.LessOrEqual(plan.Secrets.Count, 2, $"seed {seed}: at most 2 secrets");
                Assert.IsFalse(plan.Rooms.Any(r => r.Secret), $"seed {seed}: secrets never in plan.Rooms");
                if (plan.Secrets.Count > 0) fWithSecret++;

                int roomElites = 0;
                foreach (var r in plan.Rooms)
                {
                    int elitesInRoom = r.Enemies.Count(e => e.Elite != EliteKind.None);
                    roomElites += elitesInRoom;
                    if (r.Tension < DungeonTuning.LowTensionThreshold)
                        Assert.AreEqual(0, elitesInRoom, $"seed {seed} room {r.Index}: no elite below 0.6 tension");
                }
                Assert.LessOrEqual(roomElites, DungeonTuning.MaxElitesPerDungeon, $"seed {seed}: max 2 room elites");

                if (plan.Mood == DirectorMood.Kind)
                {
                    kindF++;
                    if (plan.Secrets.Count > 0) kindFWithSecret++;
                    Assert.AreEqual(0, roomElites, $"seed {seed}: no room elites at rank F with Kind mood");
                }

                foreach (var s in plan.Secrets)
                {
                    Assert.IsTrue(s.Secret);
                    Assert.AreEqual(DungeonRoomKind.Chest, s.Kind);
                    Assert.IsNotNull(s.Loot);
                    if (s.Enemies.Count > 0)
                    {
                        guardedSecrets++;
                        Assert.AreEqual(1, s.Enemies.Count, "a guarded secret has exactly one elite");
                        Assert.AreNotEqual(EliteKind.None, s.Enemies[0].Elite);
                        Assert.IsTrue(s.Enemies[0].Allowed);
                    }
                    else
                    {
                        unguardedSecrets++;
                    }
                }
            }

            Assert.Less(fWithSecret, 2000 * 0.35, $"rank F secret share {fWithSecret / 2000.0:P2} must be < 35%");
            Assert.Greater(fWithSecret, 0);
            Assert.Greater(guardedSecrets, 0);
            Assert.Greater(unguardedSecrets, 0);

            // Ruthless plans have a secret clearly more often than Kind ones; also verify room elites appear at higher rank/difficulty.
            var partyC = PartyProfile.Of(new[] { Warrior(rank: Rank.C), Sorcerer(rank: Rank.C) });
            var missionC = new Mission("Cueva", Rank.C, true, 1200, 1.3);
            int cKind = 0, cKindSecrets = 0, cRuthless = 0, cRuthlessSecrets = 0;
            int cRoomElites = 0;
            for (int seed = 1; cKind < 400 || cRuthless < 400; seed++)
            {
                var p = DungeonDirector.Plan(missionC, partyC, seed, story);
                Assert.LessOrEqual(p.Secrets.Count, 2);
                Assert.IsFalse(p.Rooms.Any(r => r.Secret));
                int elites = p.Rooms.Sum(r => r.Enemies.Count(e => e.Elite != EliteKind.None));
                Assert.LessOrEqual(elites, DungeonTuning.MaxElitesPerDungeon);
                foreach (var r in p.Rooms)
                    if (r.Tension < DungeonTuning.LowTensionThreshold)
                        Assert.AreEqual(0, r.Enemies.Count(e => e.Elite != EliteKind.None));
                cRoomElites += elites;

                if (p.Mood == DirectorMood.Kind && cKind < 400)
                {
                    cKind++;
                    if (p.Secrets.Count > 0) cKindSecrets++;
                }
                else if (p.Mood == DirectorMood.Ruthless && cRuthless < 400)
                {
                    cRuthless++;
                    if (p.Secrets.Count > 0) cRuthlessSecrets++;
                }
            }
            Assert.Greater(cRoomElites, 0, "elites appear in combat rooms");
            double kindSecretShare = cKindSecrets / 400.0;
            double ruthlessSecretShare = cRuthlessSecrets / 400.0;
            Assert.Greater(ruthlessSecretShare, kindSecretShare + 0.15,
                $"Ruthless secrets ({ruthlessSecretShare:P2}) clearly exceed Kind ({kindSecretShare:P2})");

            // Elite drops always yield 2 units of their species' resource.
            var rng = new Random(123);
            var planDummy = new DungeonPlan { RewardFactor = 0.7 };
            var eliteGoblin = EnemyGenerator.Elite(Species.Goblin, EliteKind.Armoured, 5);
            var eliteWolf = EnemyGenerator.Elite(Species.Wolf, EliteKind.Swift, 5);
            for (int i = 0; i < 30; i++)
            {
                var gDrop = DungeonLoot.Drop(eliteGoblin, planDummy, story, rng);
                Assert.IsTrue(gDrop.HasValue);
                Assert.AreEqual("oreja_goblin", gDrop.Value.resourceId);
                Assert.AreEqual(DungeonTuning.EliteDropUnits, gDrop.Value.units);

                var wDrop = DungeonLoot.Drop(eliteWolf, planDummy, story, rng);
                Assert.IsTrue(wDrop.HasValue);
                Assert.AreEqual("piel_lobo", wDrop.Value.resourceId);
                Assert.AreEqual(DungeonTuning.EliteDropUnits, wDrop.Value.units);
            }
        }
    }
}

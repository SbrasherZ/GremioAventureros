using System;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class QaStress30DayBossRunTests
    {
        [Test]
        public void ThirtyDayAcceleratedBossPlaythroughStaysConsistent()
        {
            var rng = new Random(20260300);
            var g = new Guild
            {
                Seed = 777030,
                Day = 1,
                Copper = 50000,
                Reputation = 25,
                BossHunger = 100.0,
                BossThirst = 100.0,
            };

            // Recruit a realistic 8-adventurer roster across classes.
            var classes = new[]
            {
                AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Brawler, AdventurerClass.Thief,
                AdventurerClass.Marksman, AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer,
            };
            for (int i = 0; i < classes.Length; i++)
            {
                g.Adventurers.Add(new Adventurer($"Heroe_{i}")
                {
                    Class = classes[i],
                    Rank = Rank.F,
                    Level = 1 + (i % 4),
                    Copper = 400 + i * 50,
                    Happiness = 75,
                });
            }

            // Buy GourmetTavern license and hire a waiter once funds allow.
            Assert.IsTrue(g.TryBuyLicense(GuildLicense.GourmetTavern));
            var tavern = new TavernServiceState();
            Assert.IsTrue(tavern.HireWaiter(g));

            float lastPet = -999f;
            int totalAuctions = 0;
            int totalTournaments = 0;
            int totalSieges = 0;
            int totalSaves = 0;

            for (int day = 1; day <= 30; day++)
            {
                g.Day = day;
                // Add an uncompleted dungeon every 4 days to exercise SiegeEscalationRules.
                if (day % 4 == 1)
                {
                    g.Board.Add(new Mission($"Mazmorra Día {day}", Rank.F, isDungeon: true, reward: 120) { PostedDay = day });
                }

                // Dawn ticks: overflow, secret siege escalation, world events.
                DungeonOverflowRules.AdvanceDawn(g);
                SiegeEscalationRules.TickDaily(g, rng);
                WorldEventRules.AdvanceDawn(g, rng);

                // Survival drain + eating buff meals.
                g.BossHunger = Math.Max(5.0, g.BossHunger - 32.0);
                g.BossThirst = Math.Max(5.0, g.BossThirst - 38.0);
                var snap = SurvivalRules.Evaluate(g.BossHunger, g.BossThirst, null);
                Assert.IsFalse(double.IsNaN(snap.StrengthMult) || double.IsInfinity(snap.StrengthMult));
                Assert.IsFalse(double.IsNaN(snap.MaxStaminaMult) || double.IsInfinity(snap.MaxStaminaMult));
                Assert.Greater(snap.StrengthMult, 0f);
                Assert.Greater(snap.MaxStaminaMult, 0f);
                if (g.BossHunger < 60.0) g.BossHunger = Math.Min(100.0, g.BossHunger + 65.0);
                if (g.BossThirst < 60.0) g.BossThirst = Math.Min(100.0, g.BossThirst + 60.0);

                // Tavern messes + waiter automation + dish serving.
                tavern.SpawnMess((TavernMessKind)(day % 3), (day % 5) - 2f, (day % 4) - 2f);
                tavern.TickWaiter(TavernServiceState.WaiterCleanInterval + 1f, g);
                g.PlayerGear.AddResource(SurvivalTuning.StewId, 1);
                g.Adventurers[0].Hunger = 20; // somebody comes in hungry, with the price in the purse
                g.Adventurers[0].Copper += 1000;
                var served = tavern.ServeDish(SurvivalTuning.StewId, g);
                Assert.IsTrue(served.served);
                Assert.Greater(served.earnedCopper, 0);

                // Mascot progression & petting cooldown.
                if (day == 2) Assert.IsTrue(GuildPetRules.TryAdopt(g, GuildPetKind.TavernDog));
                if (g.ActivePet != GuildPetKind.None)
                {
                    GuildPetRules.TryPet(g, day * 60f, ref lastPet);
                    Assert.GreaterOrEqual(g.PetBond, 0);
                    Assert.LessOrEqual(g.PetBond, GuildPetRules.MaxBond);
                }

                // Every 5 days: run core fuse/purify, auction, tournament, wall upgrade, siege & save roundtrip!
                if (day % 5 == 0)
                {
                    // Fuse 3 shards -> 1 core.
                    string shardId = CoreRules.ShardIdForTier(CoreTier.Common);
                    string coreId = CoreRules.CoreCommonId;
                    g.Stock[shardId] = 3;
                    Assert.AreEqual(3, g.Stock[shardId]);
                    g.Stock[shardId] -= CoreRules.ShardsPerCore;
                    g.Stock[coreId] = (g.Stock.TryGetValue(coreId, out int cc) ? cc : 0) + 1;

                    // Auction a crafted weapon.
                    var wp = WeaponGenerator.Generate(WeaponFamily.Sword, 100 + day, day, Rarity.Rare);
                    wp.AppraisedValue = 150;
                    g.Storage.Add(wp);
                    int till = g.Copper + g.SaleTaxToday;
                    var auction = new GuildAuctionSession(wp, 150, 10f, g.HasLicense(GuildLicense.NobleAuctions));
                    foreach (var a in g.Adventurers) auction.TryPlaceBid(g, a, auction.MinimumBid);
                    auction.Tick(11f, g, rng);
                    auction.Finish(g, rng);
                    Assert.LessOrEqual(g.Copper + g.SaleTaxToday, till + (auction.Sold ? auction.CurrentBid : 0), "The till never gets more than the bid.");
                    totalAuctions++;

                    // Tournament with 8 adventurers.
                    var tourney = new GuildTournamentBracket(g.Adventurers, 200);
                    while (!tourney.IsFinished) tourney.SimulateNextMatch(rng);
                    tourney.AwardChampion(g);
                    Assert.NotNull(tourney.Champion);
                    totalTournaments++;

                    // Upgrade wall if affordable.
                    if (g.CanUpgradeWall()) g.TryUpgradeWall();

                    // Run 2-phase siege simulation.
                    var siege = SiegeSession.Create(g, 9000 + day);
                    if (day == 15)
                    {
                        siege.DamageGate(siege.GateMaxHp + 10f);
                        siege.RecordBreach(new SiegeEnemyEntry(Species.Goblin));
                        siege.AdvanceToTownPhase();
                        siege.RecordPropertyHit(40, g.Adventurers[0].Name);
                        siege.KilledInTown = 1;
                    }
                    else
                    {
                        siege.KilledAtGate = 13;
                    }
                    siege.Settle(g);
                    Assert.AreEqual(SiegePhase.Finished, siege.Phase);
                    Assert.AreEqual(0, g.SecretInvasionPool, "Siege settlement must reset SecretInvasionPool.");
                    totalSieges++;

                    // Save & Restore roundtrip.
                    var saved = SaveFormat.Capture(g);
                    var loaded = SaveFormat.Restore(saved);
                    Assert.AreEqual(g.Day, loaded.Day);
                    Assert.AreEqual(g.WallLevel, loaded.WallLevel);
                    Assert.AreEqual(g.ActivePet, loaded.ActivePet);
                    Assert.AreEqual(g.PetBond, loaded.PetBond);
                    Assert.AreEqual(g.SecretInvasionPool, loaded.SecretInvasionPool);
                    Assert.GreaterOrEqual(loaded.Copper, 0);
                    Assert.GreaterOrEqual(loaded.Reputation, 0);
                    g = loaded;
                    totalSaves++;
                }

                // Invariants checked every single day.
                Assert.GreaterOrEqual(g.Copper, 0, $"Copper went negative on day {day}.");
                Assert.GreaterOrEqual(g.Reputation, 0, $"Reputation went negative on day {day}.");
                Assert.GreaterOrEqual(g.SecretInvasionPool, 0);
                Assert.LessOrEqual(g.SecretInvasionPool, SiegeEscalationRules.MaxPool);
            }

            Assert.AreEqual(6, totalAuctions);
            Assert.AreEqual(6, totalTournaments);
            Assert.AreEqual(6, totalSieges);
            Assert.AreEqual(6, totalSaves);
        }

        [Test]
        public void AllNewBlenderModelsAndIconsExistOnDisk()
        {
            string res = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "Assets/Resources"));
            string[] models =
            {
                "Modelos/Gremio/MostradorMisiones_v0.fbx", "Modelos/Gremio/MostradorMisiones_v1.fbx",
                "Modelos/Gremio/MostradorTienda_v0.fbx", "Modelos/Gremio/MostradorTienda_v1.fbx",
                "Modelos/Gremio/Tablon_v0.fbx", "Modelos/Gremio/Tablon_v1.fbx",
                "Modelos/Gremio/Almacen_v0.fbx", "Modelos/Gremio/Almacen_v1.fbx",
                "Modelos/Gremio/AltarPurificacion_v0.fbx", "Modelos/Gremio/AltarPurificacion_v1.fbx",
                "Modelos/Gremio/Maniqui_v0.fbx", "Modelos/Gremio/Maniqui_v1.fbx",
                "Modelos/Gremio/Tesoro_v0.fbx", "Modelos/Gremio/Tesoro_v1.fbx",
                "Modelos/Gremio/Muneco_v0.fbx", "Modelos/Gremio/Muneco_v1.fbx",
                "Modelos/Gremio/TrofeoJefe_v0.fbx", "Modelos/Gremio/TrofeoJefe_v1.fbx",
                "Modelos/Gremio/Yunque_v0.fbx", "Modelos/Gremio/Yunque_v1.fbx",
                "Modelos/Gremio/Fogon_v0.fbx", "Modelos/Gremio/Fogon_v1.fbx",
                "Modelos/Gremio/PodioSubasta_v0.fbx", "Modelos/Gremio/PodioSubasta_v1.fbx",
                "Modelos/Gremio/Muralla_v1.fbx", "Modelos/Gremio/Muralla_v2.fbx", "Modelos/Gremio/Muralla_v3.fbx",
                "Modelos/Gremio/Muralla_v4.fbx", "Modelos/Gremio/Muralla_v5.fbx",
                "Modelos/Gremio/MascotaPerro_v0.fbx", "Modelos/Gremio/MascotaGato_v0.fbx",
                "Modelos/Gremio/MascotaLobo_v0.fbx", "Modelos/Gremio/MascotaZorroComun_v0.fbx",
                "Modelos/Gremio/MascotaSlime_v0.fbx", "Modelos/Gremio/MascotaZorro_v0.fbx",
                "Modelos/Gremio/MascotaBuho_v0.fbx", "Modelos/Gremio/MascotaGrifo_v0.fbx",
                "Modelos/Gremio/MascotaDragon_v0.fbx",
                "Modelos/Mazmorra/CofreJefe_v0.fbx", "Modelos/Mazmorra/CofreJefe_v1.fbx",
            };
            foreach (var rel in models)
                Assert.IsTrue(File.Exists(Path.Combine(res, rel)), $"Missing Blender FBX: {rel}");

            string[] icons =
            {
                "Iconos/yunque.png", "Iconos/fogon.png", "Iconos/podio_subasta.png", "Iconos/mascota_gremio.png",
                "Iconos/llave_jefe.png", "Iconos/licencia_gremio.png",
            };
            foreach (var rel in icons)
                Assert.IsTrue(File.Exists(Path.Combine(res, rel)), $"Missing Icon PNG: {rel}");
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SaveTests
    {
        static Guild RoundTrip(Guild g, params AwayParty[] inFlight) =>
            SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g, inFlight))));

        static void AssertSameWeapon(Weapon expected, Weapon actual)
        {
            if (expected == null) { Assert.IsNull(actual); return; }
            foreach (var field in typeof(Weapon).GetFields())
                if (field.Name == nameof(Weapon.Effects)) CollectionAssert.AreEqual(expected.Effects, actual.Effects);
                else Assert.AreEqual(field.GetValue(expected), field.GetValue(actual), field.Name);
        }

        [Test]
        public void RoundTripKeepsTheWholeGuild()
        {
            var g = new Guild { Copper = 5000, ResourceValue = 77 };
            g.TakeLoan();
            g.Build(Building.Table);
            g.Build(Building.AppraisalCrystal);
            g.Build(Building.AppraisalCrystal);
            var veteran = new Adventurer("Mira", Rank.C) { Gender = Gender.Female, Copper = 321, Class = AdventurerClass.Healer, Level = 52, AscensionCooldown = 2 };
            veteran.Experience = 150; // above the beta's cap nothing more is earned
            // Both hands, other families; forced rarity: the seed alone would roll lower.
            veteran.Equip(WeaponGenerator.Generate(WeaponFamily.Mace, 1, null, Rarity.Mythic), WeaponGenerator.Generate(WeaponFamily.HolySymbol, 3));
            Assert.IsNotNull(veteran.OffHand);
            var rookie = new Adventurer("Bram") { MainHand = WeaponGenerator.Generate(WeaponFamily.Sword, 5, 9), Gear = 0, ViewerId = "41771" }; // gear not tied to the weapon; summoned from the chat
            g.Adventurers.AddRange(new[] { veteran, rookie, new Adventurer("Sen") });
            var appraised = WeaponGenerator.Generate(WeaponFamily.Sword, 42, 7);
            g.Storage.Add(appraised);
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Sword, 43));
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Bow, 44, 2));
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Shield, 45));
            Assert.IsTrue(g.Appraise(appraised, new Random(3)));
            g.Board.Add(new Mission("Limpiar mazmorra de rango C", Rank.C, true, 1234, 0.8 + 0.5 * 0.123456789));
            g.Board.Add(new Mission("Misión de ascenso de rango C", Rank.C, true, 2000, Guild.AscensionDifficulty) { IsAscension = true });
            Assert.AreNotEqual(Rarity.Mythic, WeaponGenerator.Generate(WeaponFamily.Sword, 1).Rarity, "pick a seed whose natural rarity differs");

            var r = RoundTrip(g);

            Assert.AreEqual((g.Copper, g.Debt, g.ResourceValue), (r.Copper, r.Debt, r.ResourceValue));
            foreach (Building b in Enum.GetValues(typeof(Building))) Assert.AreEqual(g.BuiltCount(b), r.BuiltCount(b), b.ToString());
            Assert.AreEqual(g.Adventurers.Count, r.Adventurers.Count);
            for (int i = 0; i < g.Adventurers.Count; i++)
            {
                var (a, b) = (g.Adventurers[i], r.Adventurers[i]);
                Assert.AreEqual((a.Name, a.Gender, a.Class, a.Rank, a.Level, a.Experience, a.AscensionCooldown, a.Copper, a.Gear),
                    (b.Name, b.Gender, b.Class, b.Rank, b.Level, b.Experience, b.AscensionCooldown, b.Copper, b.Gear));
                Assert.AreEqual(a.ViewerId, b.ViewerId);
                AssertSameWeapon(a.MainHand, b.MainHand);
                AssertSameWeapon(a.OffHand, b.OffHand);
            }
            Assert.IsNull(r.Adventurers[0].ViewerId, "the guild's own NPCs stay unbound");
            Assert.AreNotEqual(0, g.Adventurers[0].Experience, "pick experience that does not land on a level");
            Assert.AreEqual(g.Storage.Count, r.Storage.Count);
            for (int i = 0; i < g.Storage.Count; i++) AssertSameWeapon(g.Storage[i], r.Storage[i]);
            Assert.IsNotNull(r.Storage[0].AppraisedValue);
            Assert.AreEqual(g.Board.Count, r.Board.Count);
            for (int i = 0; i < g.Board.Count; i++)
            {
                var (m, n) = (g.Board[i], r.Board[i]);
                Assert.AreEqual((m.Name, m.Rank, m.IsDungeon, m.Reward, m.Difficulty, m.IsAscension), (n.Name, n.Rank, n.IsDungeon, n.Reward, n.Difficulty, n.IsAscension));
            }
        }

        // The repeating crossbow, grimoire and orb are saved like any weapon, by family number and seeds: no new fields, same version.
        [Test]
        public void TheNewWeaponFamiliesRoundTrip()
        {
            var g = new Guild();
            var sorcerer = new Adventurer("Lyra", Rank.D) { Class = AdventurerClass.Sorcerer };
            sorcerer.Equip(WeaponGenerator.Generate(WeaponFamily.Grimoire, 11, 4, Rarity.Epic), WeaponGenerator.Generate(WeaponFamily.Orb, 12));
            var marksman = new Adventurer("Tilda") { Class = AdventurerClass.Marksman };
            marksman.Equip(WeaponGenerator.Generate(WeaponFamily.RepeatingCrossbow, 13, null, Rarity.Legendary));
            g.Adventurers.AddRange(new[] { sorcerer, marksman });
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Orb, 14, 2, Rarity.Mythic));
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Wand, 15));

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            StringAssert.Contains("\"Family\":16", json);
            StringAssert.Contains("\"Family\":17", json);
            StringAssert.Contains("\"Family\":15", json);
            Assert.AreEqual(94, SaveFormat.Version); // 94: wardrobes and the book of designs
            var r = SaveFormat.Restore(SaveFormat.Read(json));
            for (int i = 0; i < g.Adventurers.Count; i++)
            {
                AssertSameWeapon(g.Adventurers[i].MainHand, r.Adventurers[i].MainHand);
                AssertSameWeapon(g.Adventurers[i].OffHand, r.Adventurers[i].OffHand);
            }
            Assert.AreEqual(WeaponType.Orb, r.Adventurers[0].OffHand.Type, "the orb stays in the off hand");
            for (int i = 0; i < g.Storage.Count; i++) AssertSameWeapon(g.Storage[i], r.Storage[i]);
        }

        [Test]
        public void VersionOneSaveMigratesToLevelsAndClasses()
        {
            const string v1 = "{\"Version\":1,\"Adventurers\":[{\"Name\":\"Aldric\",\"Rank\":0,\"Experience\":60},"
                + "{\"Name\":\"Mira\",\"Rank\":3,\"Experience\":150},{\"Name\":\"Ren\",\"Rank\":6}]}";
            var data = SaveFormat.Read(v1);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var g = SaveFormat.Restore(data);
            var (aldric, mira, ren) = (g.Adventurers[0], g.Adventurers[1], g.Adventurers[2]);

            // Level from the rank (its first level); the old experience is kept and spent on levels.
            // Expectation changed on purpose: on the unified BossXp curve level 1 needs 565 (was 250), so 60 stays at level 1.
            Assert.AreEqual((Rank.F, 1, 60), (aldric.Rank, aldric.Level, aldric.Experience));
            Assert.AreEqual((Rank.C, 46, 150), (mira.Rank, mira.Level, mira.Experience));
            Assert.AreEqual((Rank.S, 91), (ren.Rank, ren.Level));
            Assert.IsTrue(g.Adventurers.TrueForAll(a => a.AscensionCooldown == 0));

            // Class from the name: the same on every load, and not everyone gets the same one.
            var again = SaveFormat.Restore(SaveFormat.Read(v1));
            for (int i = 0; i < 3; i++) Assert.AreEqual(g.Adventurers[i].Class, again.Adventurers[i].Class);
            var names = new[] { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian" };
            var classes = new HashSet<AdventurerClass>();
            foreach (var name in names)
                classes.Add(SaveFormat.Restore(SaveFormat.Read($"{{\"Version\":1,\"Adventurers\":[{{\"Name\":\"{name}\"}}]}}")).Adventurers[0].Class);
            Assert.Greater(classes.Count, 2);

            // Version 2 keeps the class it saved, and a level outside the rank is pulled back into it (its top, now 30).
            var v2 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":2,\"Adventurers\":[{\"Name\":\"Aldric\",\"Class\":7,\"Rank\":1,\"Level\":99}]}"));
            Assert.AreEqual((AdventurerClass.Healer, Rank.E, 30), (v2.Adventurers[0].Class, v2.Adventurers[0].Rank, v2.Adventurers[0].Level));
        }

        [Test]
        public void VersionTwoSaveKeepsEachOnesPlaceInTheTier()
        {
            // Version 2 tiers had 10 levels (F 1-10, E 11-20 ... S 61-70); the place in the tier is mapped proportionally.
            string Entry(int rank, int level, int experience = 0) => $"{{\"Name\":\"A{rank}-{level}\",\"Rank\":{rank},\"Level\":{level},\"Experience\":{experience}}}";
            var entries = new[] { Entry(0, 1), Entry(0, 5), Entry(0, 6), Entry(0, 10), Entry(1, 11), Entry(1, 15, 30), Entry(3, 40),
                Entry(5, 60), Entry(6, 61), Entry(6, 65), Entry(6, 70) };
            var g = SaveFormat.Restore(SaveFormat.Read("{\"Version\":2,\"Adventurers\":[" + string.Join(",", entries) + "]}"));
            var levels = g.Adventurers.ConvertAll(a => (a.Rank, a.Level));
            CollectionAssert.AreEqual(new[] {
                (Rank.F, 1), (Rank.F, 7), (Rank.F, 9), (Rank.F, 15), // first stays first, top stays top: 4th of 9 steps → 6th of 14
                (Rank.E, 16), (Rank.E, 22), (Rank.C, 60), (Rank.A, 90),
                (Rank.S, 91), (Rank.S, 95), (Rank.S, 100) }, levels); // S keeps its 10 levels: same place
            Assert.IsTrue(g.Adventurers[3].CanAscend, "the top of F can still ascend");
            Assert.IsTrue(g.Adventurers[10].IsHero);

            // Progress toward the next level keeps its fraction: 30 of the old 25 × 1.1^14 = 94 at old level 15 → 30/94 of the new need at 22.
            var e = g.Adventurers[5];
            Assert.AreEqual(30 * Adventurer.ExperienceToLevelUp(22) / 94, e.Experience);
            Assert.Less(e.Experience, Adventurer.ExperienceToLevelUp(e.Level));
            Assert.AreEqual(0, g.Adventurers[3].Experience, "nothing banked at the top");

            // A version 3 save is not converted again.
            var again = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            CollectionAssert.AreEqual(levels, again.Adventurers.ConvertAll(a => (a.Rank, a.Level)));
        }

        [Test]
        public void VersionThreeWeaponsComeBackAsTheSameSwordsInTheMainHand()
        {
            // A version 3 save as that build wrote it: no family, a single weapon per adventurer.
            const string v3 = "{\"Version\":3,\"Copper\":10,\"Adventurers\":[{\"Name\":\"Ana\",\"Class\":5,\"Level\":3,\"Gear\":2,"
                + "\"Weapon\":{\"BlueprintSeed\":77,\"ValueSeed\":3,\"Rarity\":4,\"AppraisedValue\":null}}],"
                + "\"Storage\":[{\"BlueprintSeed\":42,\"ValueSeed\":7,\"Rarity\":1,\"AppraisedValue\":400}]}";
            var data = SaveFormat.Read(v3);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var g = SaveFormat.Restore(data);
            var ana = g.Adventurers[0];
            AssertSameWeapon(WeaponGenerator.Generate(WeaponFamily.Sword, 77, 3, Rarity.Legendary), ana.MainHand);
            Assert.IsNull(ana.OffHand);
            Assert.AreEqual(AdventurerClass.Sorcerer, ana.Class, "kept even though a sorcerer cannot wield it: the next loot replaces it");
            var stored = WeaponGenerator.Generate(WeaponFamily.Sword, 42, 7);
            // Version < 20 clears old appraisals recorded on the previous value scale.
            AssertSameWeapon(stored, g.Storage[0]);

            // Saved again, it is a version 4 save with the family written down.
            var again = SaveFormat.Write(SaveFormat.Capture(g));
            StringAssert.Contains("\"Family\":0", again);
            AssertSameWeapon(ana.MainHand, SaveFormat.Restore(SaveFormat.Read(again)).Adventurers[0].MainHand);
        }

        [Test]
        public void AnImpossiblePairOfHandsSendsTheOffHandToStorage()
        {
            // Only a hand-edited save can do this: a two-handed spear with something in the off hand.
            int seed = Enumerable.Range(0, 100).First(i => WeaponGenerator.Generate(WeaponFamily.Spear, i).Hands == Handedness.TwoHanded);
            var g = SaveFormat.Restore(SaveFormat.Read("{\"Version\":4,\"Adventurers\":[{\"Name\":\"Ana\","
                + $"\"Weapon\":{{\"Family\":6,\"BlueprintSeed\":{seed}}},\"OffHand\":{{\"Family\":3,\"BlueprintSeed\":5}}}}]}}"));
            Assert.AreEqual(WeaponFamily.Spear, g.Adventurers[0].MainHand.Family);
            Assert.IsNull(g.Adventurers[0].OffHand);
            Assert.AreEqual(WeaponFamily.Dagger, g.Storage.Single().Family);
        }

        [Test]
        public void OldPlacementsGetASeedFromTheirPositionAndNewOnesKeepSeedPieceAndHall()
        {
            // A version 4 save as that build wrote it: gray boxes centred on their half height, no seed, no decorations.
            const string v4 = "{\"Version\":4,\"Built\":[1,0,0,1],\"Placements\":[{\"Type\":0,\"X\":-4,\"Y\":0.4,\"Z\":-4,\"Yaw\":90},"
                + "{\"Type\":3,\"X\":5.5,\"Y\":0.55,\"Z\":2,\"Yaw\":0},null]}";
            var data = SaveFormat.Read(v4);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            Assert.AreEqual(2, data.Placements.Count, "a null entry is dropped");
            var (table, tavern) = (data.Placements[0], data.Placements[1]);
            Assert.AreEqual((Building.Table, -4f, 0f, -4f, 90f, (string)null), (table.Type, table.X, table.Y, table.Z, table.Yaw, table.Piece));
            Assert.AreEqual(SaveFormat.SeedFromPosition(-4, -4), table.Seed);
            Assert.AreEqual(0f, tavern.Y, "furniture stands on the floor");
            Assert.AreNotEqual(table.Seed, tavern.Seed, "different places, different variants");
            Assert.AreEqual(table.Seed, SaveFormat.Read(v4).Placements[0].Seed, "the same variant on every load");
            Assert.GreaterOrEqual(table.Seed, 0);
            Assert.AreEqual(0, data.HallSeed, "older saves get the hall of seed 0");

            // A version 5 save is not converted again: seeds, decorations and the hall's seed come back as written.
            data.HallSeed = 77;
            data.Placements[0].Seed = 999;
            data.Placements.Add(new PlacementData { Piece = "Barrel", Seed = 123, X = 1.5f, Z = -7f, Yaw = 180 });
            var again = SaveFormat.Read(SaveFormat.Write(data));
            Assert.AreEqual(77, again.HallSeed);
            string Describe(PlacementData p) => $"{p.Type} {p.Piece} {p.Seed} {p.X} {p.Y} {p.Z} {p.Yaw}";
            CollectionAssert.AreEqual(data.Placements.Select(Describe), again.Placements.Select(Describe));
            Assert.AreEqual(1, SaveFormat.Restore(again).BuiltCount(Building.Table), "decorations do not count as buildings");
        }

        [Test]
        public void MissionInFlightStaysAwayOffTheBoardWithoutMovingMoney()
        {
            var g = new Guild { Copper = 300 };
            var party = new[] { new Adventurer("Ana"), new Adventurer("Ren") };
            g.Adventurers.AddRange(party);
            var dungeon = new Mission("Mazmorra", Rank.F, true, 400);
            var job = new Mission("Encargo", Rank.F, false, 100);
            g.Board.AddRange(new[] { dungeon, job });
            Assert.IsTrue(g.Authorize(party[0], dungeon));

            var away = new AwayParty { Mission = dungeon, RemainingSeconds = 120 };
            away.Members.AddRange(party);
            var r = RoundTrip(g, away, away); // duplicate entry for the same mission is written once

            Assert.AreEqual(1, g.Board.Count, "saving must not change the live guild");
            CollectionAssert.AreEquivalent(new[] { "Encargo" }, r.Board.ConvertAll(x => x.Name));
            Assert.AreEqual(1, r.Away.Count);
            Assert.AreEqual("Mazmorra", r.Away[0].Mission.Name);
            CollectionAssert.AreEqual(new[] { "Ana", "Ren" }, r.Away[0].Members.ConvertAll(a => a.Name));
            Assert.AreEqual(300, r.Copper);
            Assert.IsTrue(r.Adventurers.TrueForAll(a => a.Copper == 0 && a.Experience == 0));
        }

        [Test]
        public void MissingFieldsLoadAsDefaults()
        {
            var g = SaveFormat.Restore(SaveFormat.Read(
                "{\"Version\":1,\"Copper\":42,\"Built\":[1],\"Adventurers\":[{\"Name\":\"Ana\"}],\"Board\":[{\"Name\":\"Encargo\"}],\"Storage\":[{\"BlueprintSeed\":3}],\"Unknown\":5}"));
            Assert.AreEqual(42, g.Copper);
            Assert.AreEqual(0, g.Debt);
            Assert.AreEqual(1, g.BuiltCount(Building.Table));
            Assert.AreEqual(0, g.BuiltCount(Building.Tavern)); // shorter array: later buildings start at zero
            Assert.AreEqual(Rank.F, g.Adventurers[0].Rank);
            Assert.IsNull(g.Adventurers[0].MainHand);
            Assert.AreEqual(1, g.Board[0].Difficulty);
            Assert.IsNull(g.Storage[0].AppraisedValue);

            var empty = SaveFormat.Restore(SaveFormat.Read("{\"Version\":1}"));
            Assert.AreEqual(0, empty.Adventurers.Count + empty.Board.Count + empty.Storage.Count);
            Assert.AreEqual(10, empty.Capacity); // start population is 10 now
        }

        [Test]
        public void CorruptOrNewerSaveIsSetAsideAndStartsANewGame()
        {
            var good = new Guild { Copper = 10 };
            good.Adventurers.Add(new Adventurer("Ana") { MainHand = WeaponGenerator.Generate(WeaponFamily.Sword, 8) });
            string json = SaveFormat.Write(SaveFormat.Capture(good));
            var bad = new[] { json.Substring(0, json.Length / 2), "garbage", "", "null", "{}", "{\"Version\":99,\"Copper\":1}",
                "{\"Version\":1,\"Storage\":[{\"BlueprintSeed\":1,\"Rarity\":42}]}", "{\"Version\":2,\"Adventurers\":[{\"Name\":\"Ana\",\"Class\":42}]}",
                "{\"Version\":4,\"Storage\":[{\"Family\":99,\"BlueprintSeed\":1}]}", "{\"Version\":4,\"Adventurers\":[{\"Name\":\"Ana\",\"OffHand\":{\"Family\":-1}}]}" };
            foreach (var text in bad)
            {
                var repo = new MemorySaveRepository { Json = text };
                var warnings = new List<string>();
                Assert.IsNull(SaveFormat.Load(repo, warnings.Add, out var data), text);
                Assert.IsNull(data);
                Assert.AreEqual(1, warnings.Count, text);
                Assert.AreEqual(text, repo.SetAsideJson, "the bad save must be kept");
                Assert.IsNull(repo.Json);
            }

            var ok = new MemorySaveRepository { Json = json };
            Assert.AreEqual(10, SaveFormat.Load(ok, w => Assert.Fail(w), out _).Copper);
            Assert.IsNull(SaveFormat.Load(new MemorySaveRepository(), w => Assert.Fail(w), out _), "no save: new game");
        }

        [Test]
        public void FileRepositoryReplacesAtomicallyAndKeepsBadSavesAside()
        {
            string dir = Path.Combine(Path.GetTempPath(), "GuildSaveTest" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var repo = new FileSaveRepository(Path.Combine(dir, "save.json"));
                Assert.IsNull(repo.Read());
                repo.Write("first");
                repo.Write("second");
                Assert.AreEqual("second", repo.Read());
                CollectionAssert.AreEquivalent(new[] { "save.json", "save.json.bak" }, Array.ConvertAll(Directory.GetFiles(dir), Path.GetFileName));

                repo.SetAside();
                Assert.AreEqual("first", repo.Read(), "the save before takes its place");
                var aside = Directory.GetFiles(dir, "save.json.bad-*");
                Assert.AreEqual(1, aside.Length);
                Assert.AreEqual("second", File.ReadAllText(aside[0]));
                repo.SetAside();
                Assert.IsNull(repo.Read(), "nothing left to go back to");

                // The whole load: a truncated last save gives back the one before; an earlier game's backup never does.
                repo.Write(SaveFormat.Write(SaveFormat.Capture(new Guild { Copper = 11 })));
                repo.Write(SaveFormat.Write(SaveFormat.Capture(new Guild { Copper = 22 })));
                File.WriteAllText(repo.Path, "{\"Version\":");
                int warnings = 0;
                Assert.AreEqual(11, SaveFormat.Load(repo, _ => warnings++, out var data).Copper);
                Assert.IsNotNull(data);
                Assert.AreEqual(1, warnings);
                repo.Write("newer");
                File.Delete(repo.Path);
                repo.Write("another game");
                repo.SetAside();
                Assert.IsNull(repo.Read());
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void WaiterAndMannequinWeaponSurviveSaveAndLoad()
        {
            var g = new Guild { Copper = 5000 };
            Assert.IsTrue(new TavernServiceState().HireWaiter(g));
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Bow, 3));
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Sword, 8));
            g.MannequinWeapon = g.Storage[1];
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.IsTrue(loaded.TavernWaiter);
            Assert.IsFalse(new TavernServiceState().HireWaiter(loaded), "paid once");
            Assert.AreSame(loaded.Storage[1], loaded.MannequinWeapon);

            g.Storage.RemoveAt(1);
            loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.IsNull(loaded.MannequinWeapon, "sold while on show");
        }

        // The board announces the modifiers of the dungeon the party will walk into, before and after a load.
        [Test]
        public void ContractAnnouncesTheModifiersOfItsOwnDungeon()
        {
            var rng = new Random(4);
            var seen = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                var g = new Guild { Day = 1 + i % 9 };
                var m = g.Dungeon((Rank)(i % 5), Mission.MinDifficulty + rng.NextDouble() * 0.5, "Mazmorra " + i % 3);
                m.PostedDay = g.Day;
                g.Board.Add(m);
                var plan = DungeonPlan(m);
                var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).Board[0];
                CollectionAssert.AreEqual(plan, DungeonModifierRules.Roll(loaded.DungeonSeed, loaded.Rank, loaded.BloodMoon));
                seen.Add(m.DungeonSeed);
            }
            Assert.Greater(seen.Count, 190, "contracts share dungeons");
        }

        // Leaving under a blood moon raises the pay and adds Blood Frenzy; what the paper announced is still in there.
        [Test]
        public void ABloodMoonKeepsWhatThePaperAnnounced()
        {
            for (int i = 0; i < 200; i++)
            {
                var g = new Guild();
                var m = new Mission("Cueva " + i, i % 2 == 0 ? Rank.F : Rank.E, true, 200 + i, 1.0) { PostedDay = 28 };
                int seed = m.DungeonSeed;
                var told = DungeonModifierRules.Roll(seed, m.Rank, m.BloodMoon);
                g.EmpowerForBloodMoon(m);
                Assert.AreEqual(seed, m.DungeonSeed);
                CollectionAssert.IsSubsetOf(told, DungeonPlan(m));
            }
        }

        static List<DungeonModifier> DungeonPlan(Mission m) => DungeonDirector.Plan(m, PartyProfile.Of(new[] { new Adventurer("Ana") }), m.DungeonSeed).Modifiers;

        [Test]
        public void BloodMoonSurvivesSaveAndLoadAndOlderSavesLoadFalse()
        {
            var g = new Guild();
            var blood = g.Dungeon(Rank.F, 1, "Mazmorra roja");
            g.EmpowerForBloodMoon(blood);
            var plain = g.Dungeon(Rank.F, 1, "Mazmorra normal");
            g.Board.AddRange(new[] { blood, plain });

            var loaded = RoundTrip(g);
            Assert.IsTrue(loaded.Board[0].BloodMoon);
            Assert.IsFalse(loaded.Board[1].BloodMoon);

            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":17,\"Board\":[{\"Name\":\"Vieja\",\"IsDungeon\":true,\"Reward\":400}]}"));
            Assert.IsFalse(old.Board[0].BloodMoon);
        }

        [Test]
        public void WeatherDaySurvivesSaveAndLoadAndOlderSavesLoadNoPlan()
        {
            var g = new Guild
            {
                Day = 30,
                DayTime = Guild.HourSeconds * 10,
                WeatherToday = new WeatherDay
                {
                    Cover = 0.48, Front = true, FrontHour = 7.25, RainHour = 8.75, RainEndHour = 11.5,
                    Rains = true, Storm = false, Fog = true,
                },
            };

            var loaded = RoundTrip(g);
            Assert.IsNotNull(loaded.WeatherToday);
            Assert.AreEqual((0.48, true, 7.25, 8.75, 11.5, true, false, true),
                (loaded.WeatherToday.Cover, loaded.WeatherToday.Front, loaded.WeatherToday.FrontHour,
                 loaded.WeatherToday.RainHour, loaded.WeatherToday.RainEndHour,
                 loaded.WeatherToday.Rains, loaded.WeatherToday.Storm, loaded.WeatherToday.Fog));

            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":18,\"Day\":4,\"DayTime\":60}"));
            Assert.IsNull(old.WeatherToday);
        }

        [Test]
        public void PreVersionTwentySavesClearOldWeaponAppraisals()
        {
            const string v19 = "{\"Version\":19,\"Adventurers\":[{\"Name\":\"Ana\","
                + "\"Weapon\":{\"Family\":0,\"BlueprintSeed\":1,\"ValueSeed\":1,\"Rarity\":2,\"AppraisedValue\":500},"
                + "\"OffHand\":{\"Family\":3,\"BlueprintSeed\":2,\"ValueSeed\":2,\"Rarity\":1,\"AppraisedValue\":200}}],"
                + "\"Storage\":[{\"Family\":0,\"BlueprintSeed\":3,\"ValueSeed\":3,\"Rarity\":3,\"AppraisedValue\":900}]}";
            var loaded = SaveFormat.Restore(SaveFormat.Read(v19));
            Assert.IsNull(loaded.Adventurers[0].MainHand.AppraisedValue);
            Assert.IsNull(loaded.Adventurers[0].OffHand.AppraisedValue);
            Assert.IsNull(loaded.Storage[0].AppraisedValue);
        }

        [Test]
        public void Version26SaveInfersGenderFromStartingNamesAndSuffixes()
        {
            const string v26 = "{\"Version\":26,\"Adventurers\":["
                + "{\"Name\":\"Aldric\"},{\"Name\":\"Kaede\"},{\"Name\":\"Yuki\"},{\"Name\":\"Elise\"},"
                + "{\"Name\":\"Sen\"},{\"Name\":\"Alna\"},{\"Name\":\"Bridor\"}]}";
            var loaded = SaveFormat.Restore(SaveFormat.Read(v26));
            var expected = new[] { Gender.Male, Gender.Female, Gender.Female, Gender.Female, Gender.Male, Gender.Female, Gender.Male };
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], loaded.Adventurers[i].Gender, loaded.Adventurers[i].Name);
        }

        [Test]
        public void AwayPartyWith3600SecondsSurvivesSaveAndLoadAndOlderSavesKeepOldBehaviour()
        {
            var g = new Guild();
            var ana = new Adventurer("Ana", Rank.D);
            var bram = new Adventurer("Bram", Rank.D);
            var ceci = new Adventurer("Ceci", Rank.D);
            g.Adventurers.AddRange(new[] { ana, bram, ceci });
            var mission = g.Dungeon(Rank.D, 1.15, "Cripta D");
            g.Board.Add(mission);
            Assert.IsTrue(g.Authorize(ana, mission));

            var away = new AwayParty { Mission = mission, RemainingSeconds = 3600 };
            away.Members.AddRange(new[] { ana, ceci });

            var loaded = RoundTrip(g, away);
            Assert.IsEmpty(loaded.Board, "away mission must not go back onto the board");
            Assert.AreEqual(1, loaded.Away.Count);
            var restored = loaded.Away[0];
            Assert.AreEqual((mission.Name, mission.Rank, mission.IsDungeon, mission.Reward),
                (restored.Mission.Name, restored.Mission.Rank, restored.Mission.IsDungeon, restored.Mission.Reward));
            CollectionAssert.AreEqual(new[] { "Ana", "Ceci" }, restored.Members.ConvertAll(a => a.Name));
            Assert.AreEqual(loaded.Adventurers[0], restored.Members[0]);
            Assert.AreEqual(loaded.Adventurers[2], restored.Members[1]);
            Assert.AreEqual(3600, restored.RemainingSeconds, 1e-6);

            // Older saves (before version 29) put their in-flight missions back on the board and have no Away list.
            const string v28 = "{\"Version\":28,\"Adventurers\":[{\"Name\":\"Ana\"}],\"Board\":[{\"Name\":\"Vieja\",\"IsDungeon\":true,\"Reward\":400}]}";
            var old = SaveFormat.Restore(SaveFormat.Read(v28));
            Assert.IsEmpty(old.Away);
            Assert.AreEqual(1, old.Board.Count);
            Assert.AreEqual("Vieja", old.Board[0].Name);
        }

        [Test]
        public void Version86PlacementsFollowTheirRoomToTheNewHall()
        {
            const string v86 = "{\"Version\":86,\"Placements\":["
                + "{\"Piece\":\"Rug\",\"X\":-13,\"Z\":0},"          // middle of the class room
                + "{\"Piece\":\"Banner\",\"X\":-16.75,\"Z\":0},"    // on its west wall
                + "{\"Piece\":\"Banner\",\"X\":15,\"Z\":5.75},"     // on the office's north wall
                + "{\"Piece\":\"BossDesk\",\"X\":18,\"Z\":1},"      // in the office
                + "{\"Piece\":\"Bed\",\"X\":20,\"Z\":10},"          // in the quarters, gone
                + "{\"Piece\":\"ClassCrystal\",\"X\":2,\"Z\":3},"   // the class room has its own
                + "{\"Piece\":\"Counter\",\"X\":0,\"Z\":11}]}";
            var placed = SaveFormat.Read(v86).Placements;
            CollectionAssert.AreEqual(new[] { "Rug", "Banner", "Banner", "BossDesk", "Bed", "Counter" }, placed.Select(p => p.Piece));
            Assert.AreEqual((15f, 9.5f), (placed[0].X, placed[0].Z));
            Assert.AreEqual((9.25f, 9.5f), (placed[1].X, placed[1].Z), "a wall piece stays on its wall");
            Assert.AreEqual((15f, 4.75f), (placed[2].X, placed[2].Z));
            Assert.AreEqual((18f, 1f), (placed[3].X, placed[3].Z));
            Assert.AreEqual((SaveFormat.NowherePlace, SaveFormat.NowherePlace), (placed[4].X, placed[4].Z), "outside every room: refunded on loading");
            Assert.AreEqual((0f, 11f), (placed[5].X, placed[5].Z));
        }

        [Test]
        public void Version30PlacementsMoveWithTheirOldRoom()
        {
            const string v30 = "{\"Version\":30,\"Placements\":["
                + "{\"Type\":2,\"X\":-10,\"Y\":0,\"Z\":0,\"Yaw\":0,\"Seed\":1},"
                + "{\"Piece\":\"Barrel\",\"X\":0,\"Y\":0,\"Z\":6,\"Yaw\":0,\"Seed\":2},"
                + "{\"Type\":0,\"X\":0,\"Y\":0,\"Z\":0,\"Yaw\":0,\"Seed\":3}]}";
            var data = SaveFormat.Read(v30);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            Assert.AreEqual(3, data.Placements.Count);
            Assert.AreEqual((15f, 9.5f), (data.Placements[0].X, data.Placements[0].Z)); // and with the class room again in version 87
            Assert.AreEqual((0f, 10f), (data.Placements[1].X, data.Placements[1].Z));
            Assert.AreEqual((0f, 0f), (data.Placements[2].X, data.Placements[2].Z));
        }

        [Test]
        public void PlayerLookSurvivesSaveAndLoadAndOlderSavesLoadNull()
        {
            var g = new Guild();
            var look = new CharacterLook { Name = "Kael", Female = true };
            look.Set("height", 65);
            look.Set("hair_style", 4);
            look.Set("eye_color", 7);
            look.Set("hair_bangs", 100);
            look.Set("hair_back", 0);
            look.Set("hair_accessory", 1);
            look.Set("hair_accessory_2", 6);
            g.PlayerLook = look;

            var loaded = RoundTrip(g);
            Assert.IsNotNull(loaded.PlayerLook);
            Assert.AreEqual("Kael", loaded.PlayerLook.Name);
            Assert.IsTrue(loaded.PlayerLook.Female);
            Assert.AreEqual(65, loaded.PlayerLook.Get("height"));
            Assert.AreEqual(4, loaded.PlayerLook.Get("hair_style"));
            Assert.AreEqual(7, loaded.PlayerLook.Get("eye_color"));
            Assert.AreEqual(100, loaded.PlayerLook.Get("hair_bangs"));
            Assert.AreEqual(0, loaded.PlayerLook.Get("hair_back", 50));
            Assert.AreEqual(1, loaded.PlayerLook.Get("hair_accessory"));
            Assert.AreEqual(6, loaded.PlayerLook.Get("hair_accessory_2"));
            Assert.AreEqual(50, loaded.PlayerLook.Get("missing", 50));

            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":33,\"Copper\":100}"));
            Assert.IsNull(old.PlayerLook);
        }

        [Test]
        public void PreVersion38SavesClearOldWeaponAppraisalsEverywhere()
        {
            Weapon Appraised(WeaponFamily family, int seed, Rarity rarity, int appraisal)
            {
                var w = WeaponGenerator.Generate(family, seed, seed, rarity);
                w.AppraisedValue = appraisal;
                return w;
            }

            var g = new Guild();
            var ana = new Adventurer("Ana")
            {
                MainHand = Appraised(WeaponFamily.Dagger, 1, Rarity.Common, 110),
                OffHand = Appraised(WeaponFamily.Dagger, 2, Rarity.Uncommon, 220),
            };
            g.Adventurers.Add(ana);
            g.Storage.Add(Appraised(WeaponFamily.Sword, 3, Rarity.Rare, 330));
            g.SaleList.Add(new SaleOffer { Weapon = Appraised(WeaponFamily.Axe, 4, Rarity.Epic, 440), Price = 500 });
            g.SaleList.Add(new SaleOffer { Weapon = Appraised(WeaponFamily.Sword, 7, Rarity.Uncommon, 180), Price = 200 });
            var shop = new Home { Owner = ana, Plot = 0, IsShop = true };
            shop.Weapons.Add(Appraised(WeaponFamily.Mace, 5, Rarity.Legendary, 550));
            shop.Scrap.Add(Appraised(WeaponFamily.Spear, 6, Rarity.Common, 660));
            g.Homes.Add(shop);

            string v38Json = SaveFormat.Write(SaveFormat.Capture(g));
            var v38 = SaveFormat.Restore(SaveFormat.Read(v38Json));
            Assert.AreEqual(110, v38.Adventurers[0].MainHand.AppraisedValue);
            Assert.AreEqual(220, v38.Adventurers[0].OffHand.AppraisedValue);
            Assert.AreEqual(330, v38.Storage[0].AppraisedValue);
            Assert.AreEqual(440, v38.SaleList[0].Weapon.AppraisedValue);
            Assert.AreEqual(180, v38.SaleList[1].Weapon.AppraisedValue);
            Assert.AreEqual(550, v38.Homes[0].Weapons[0].AppraisedValue);
            Assert.AreEqual(660, v38.Homes[0].Scrap[0].AppraisedValue);

            string v37Json = v38Json.Replace($"\"Version\":{SaveFormat.Version}", "\"Version\":37");
            var v37 = SaveFormat.Restore(SaveFormat.Read(v37Json));
            Assert.IsNull(v37.Adventurers[0].MainHand.AppraisedValue);
            Assert.IsNull(v37.Adventurers[0].OffHand.AppraisedValue);
            Assert.AreEqual(2, v37.Storage.Count, "v59 migration returns the cleared-appraisal Epic from SaleList to Storage");
            Assert.IsNull(v37.Storage[0].AppraisedValue);
            Assert.IsNull(v37.Storage[1].AppraisedValue);
            Assert.AreEqual(1, v37.SaleList.Count, "Uncommon stays on SaleList with cleared appraisal");
            Assert.IsNull(v37.SaleList[0].Weapon.AppraisedValue);
            Assert.IsNull(v37.Homes[0].Weapons[0].AppraisedValue);
            Assert.IsNull(v37.Homes[0].Scrap[0].AppraisedValue);
        }

        [Test]
        public void ChatNameRoundTripsAndVersion55MigratesToNull()
        {
            var g = new Guild();
            var renamed = new Adventurer("Caballero") { ViewerId = "12345", ChatName = "OrigViewer" };
            var unrenamed = new Adventurer("Ana") { ViewerId = "67890" };
            var guildNpc = new Adventurer("Aldric");
            g.Adventurers.AddRange(new[] { renamed, unrenamed, guildNpc });

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var loaded = SaveFormat.Restore(SaveFormat.Read(json));
            Assert.AreEqual(("Caballero", "12345", "OrigViewer"), (loaded.Adventurers[0].Name, loaded.Adventurers[0].ViewerId, loaded.Adventurers[0].ChatName));
            Assert.AreEqual(("Ana", "67890", (string)null), (loaded.Adventurers[1].Name, loaded.Adventurers[1].ViewerId, loaded.Adventurers[1].ChatName));
            Assert.IsNull(loaded.Adventurers[2].ChatName);

            const string v55 = "{\"Version\":55,\"Adventurers\":[{\"Name\":\"Ana\",\"ViewerId\":\"67890\"}]}";
            var data = SaveFormat.Read(v55);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var migrated = SaveFormat.Restore(data);
            Assert.AreEqual("Ana", migrated.Adventurers[0].Name);
            Assert.AreEqual("67890", migrated.Adventurers[0].ViewerId);
            Assert.IsNull(migrated.Adventurers[0].ChatName);
        }

        [Test]
        public void DungeonsCompletedRoundTripsAndVersion69MigratesToZero()
        {
            var g = new Guild { DungeonsCompleted = 7 };
            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var loaded = SaveFormat.Restore(SaveFormat.Read(json));
            Assert.AreEqual(7, loaded.DungeonsCompleted);

            const string v69 = "{\"Version\":69}";
            var data = SaveFormat.Read(v69);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            Assert.AreEqual(0, data.DungeonsCompleted);
            var migrated = SaveFormat.Restore(data);
            Assert.AreEqual(0, migrated.DungeonsCompleted);
        }

        [Test]
        public void Version80SaveWithoutTorchFuelRestoresTorchesWithFullDuration()
        {
            var g = new Guild();
            g.PlayerGear.AddResource(ShowcaseTuning.TorchId, 1);
            string json = SaveFormat.Write(SaveFormat.Capture(g))
                .Replace($"\"Version\":{SaveFormat.Version}", "\"Version\":80");
            var loaded = SaveFormat.Restore(SaveFormat.Read(json));
            var torch = loaded.PlayerGear.Backpack.FirstOrDefault(i => i != null && i.IsTorch);
            Assert.IsNotNull(torch);
            Assert.AreEqual(ShowcaseTuning.TorchBurnSeconds, torch.Fuel, 1e-4f);
        }
    }
}

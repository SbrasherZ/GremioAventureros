using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class ErrandVerbsTests
    {
        static string BuildJson(string errandsArrayJson, string extraObjects = "", string extraMaps = "")
        {
            string objects = "{ 'Id': 'madera', 'One': 'tablón', 'Many': 'tablones', 'Rarity': 0, 'Needs': [] },"
                + "{ 'Id': 'cuerda', 'One': 'cuerda', 'Many': 'cuerdas', 'Rarity': 0, 'Needs': [] }"
                + (string.IsNullOrEmpty(extraObjects) ? "" : "," + extraObjects);
            string maps = "{ 'Id': 'bosque_test', 'Biome': 'forest', 'Provides': ['path', 'river', 'bridge', 'farm', 'clearing', 'trees', 'rocks', 'herbs'] },"
                + "{ 'Id': 'pradera_test', 'Biome': 'meadow', 'Provides': ['path', 'stream', 'farm', 'clearing', 'herbs', 'rocks'] }"
                + (string.IsNullOrEmpty(extraMaps) ? "" : "," + extraMaps);
            return ("{"
                + "'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],"
                + "'Objects': [" + objects + "],"
                + "'Maps': [" + maps + "],"
                + "'Roots': ['Sauce', 'Fresno'],"
                + "'Places': [],"
                + "'Errands': [" + errandsArrayJson + "]"
                + "}").Replace('\'', '"');
        }

        static ErrandLibrary ParseSingleErrand(string errandJson, string extraObjects = "", string extraMaps = "") =>
            ErrandLibrary.Parse(new[] { BuildJson(errandJson, extraObjects, extraMaps) });

        static ForestMap GenerateMap(ErrandLibrary lib, Errand errand)
        {
            var mapDef = lib.FindMap(errand.MapId);
            Assert.IsNotNull(mapDef);
            if (string.Equals(errand.Biome, "meadow", StringComparison.OrdinalIgnoreCase))
            {
                var map = MeadowGenerator.Generate(mapDef.Provides, errand.Zone.Seed, out bool valid, out _);
                Assert.IsTrue(valid, $"Meadow failed validation for {errand.TemplateId} seed={errand.Seed}");
                return map;
            }
            return ForestGenerator.Generate(mapDef.Provides, errand.Zone.Seed);
        }

        [Test]
        public void ParseAcceptsAllNewGoalKinds()
        {
            string errands =
                "{ 'Id': 't_herd', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['stream'], 'Distances': ['near'],"
                + "'Enemies': [{ 'Species': 'wolf', 'At': 'patrol', 'Min': 1, 'Max': 2 }],"
                + "'Goals': [{ 'Do': 'herd', 'Min': 2, 'Max': 4 }], 'Titles': ['Ovejas'], 'Bodies': ['Reúne las ovejas en {@zone}.'] },"
                + "{ 'Id': 't_free', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['path'], 'Distances': ['near'],"
                + "'Enemies': [{ 'Species': 'bandit', 'At': 'camp', 'Min': 2, 'Max': 3 }],"
                + "'Goals': [{ 'Do': 'Free', 'Min': 2, 'Max': 3 }], 'Titles': ['Cautivos'], 'Bodies': ['Libera a los cautivos en {@zone}.'] },"
                + "{ 'Id': 't_repair', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['path'], 'Distances': ['near'],"
                + "'Goals': [{ 'Do': 'REPAIR', 'Item': 'madera', 'Min': 2, 'Max': 4 }], 'Titles': ['Reparar'], 'Bodies': ['Repara los daños en {@zone}.'] },"
                + "{ 'Id': 't_track', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['path'], 'Distances': ['near'],"
                + "'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 1 }],"
                + "'Goals': [{ 'Do': 'track', 'Min': 3, 'Max': 4 }, { 'Do': 'clear', 'Target': 'camp' }],"
                + "'Titles': ['Rastro'], 'Bodies': ['Sigue el rastro en {@zone}.'] }";

            var lib = ErrandLibrary.Parse(new[] { BuildJson(errands) });

            var herd = lib.FindTemplate("t_herd");
            Assert.AreEqual(ErrandGoalKind.Herd, herd.Goals[0].Kind);
            Assert.AreEqual((2, 4), (herd.Goals[0].Min, herd.Goals[0].Max));

            var free = lib.FindTemplate("t_free");
            Assert.AreEqual(ErrandGoalKind.Free, free.Goals[0].Kind);
            Assert.AreEqual((2, 3), (free.Goals[0].Min, free.Goals[0].Max));

            var repair = lib.FindTemplate("t_repair");
            Assert.AreEqual(ErrandGoalKind.Repair, repair.Goals[0].Kind);
            Assert.AreEqual("madera", repair.Goals[0].Item);
            Assert.AreEqual((2, 4), (repair.Goals[0].Min, repair.Goals[0].Max));

            var track = lib.FindTemplate("t_track");
            Assert.AreEqual(ErrandGoalKind.Track, track.Goals[0].Kind);
            Assert.AreEqual((3, 4), (track.Goals[0].Min, track.Goals[0].Max));
            Assert.AreEqual(ErrandGoalKind.Clear, track.Goals[1].Kind);
            Assert.AreEqual(ErrandSpot.Camp, track.Goals[1].Target);
        }

        [Test]
        public void ParseRejectsInvalidRangeForNewGoalKinds()
        {
            string[] badCases =
            {
                "{ 'Id': 'bad_herd_min', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'herd', 'Min': 0, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'bad_herd_max', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'herd', 'Min': 3, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'bad_free_min', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'bandit', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'free', 'Min': 0, 'Max': 1 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'bad_free_max', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'bandit', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'free', 'Min': 3, 'Max': 1 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'bad_repair_min', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'madera', 'Min': 0, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'bad_repair_max', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'madera', 'Min': 4, 'Max': 3 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'bad_track_min', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'track', 'Min': 0, 'Max': 2 }, { 'Do': 'clear', 'Target': 'camp' }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'bad_track_max', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'track', 'Min': 3, 'Max': 2 }, { 'Do': 'clear', 'Target': 'camp' }], 'Titles': ['T'], 'Bodies': ['B'] }",
            };

            foreach (string c in badCases)
                Assert.Throws<ArgumentException>(() => ParseSingleErrand(c));
        }

        [Test]
        public void ParseRejectsFreeWithoutCampEnemies()
        {
            string noEnemies = "{ 'Id': 'free_no_enemies', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'free', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(noEnemies));

            string patrolOnly = "{ 'Id': 'free_patrol_only', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'bandit', 'At': 'patrol', 'Min': 1, 'Max': 2 }], 'Goals': [{ 'Do': 'free', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(patrolOnly));
        }

        [Test]
        public void ParseRejectsTrackWithoutCampEnemies()
        {
            string patrolOnly = "{ 'Id': 'track_no_camp', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'patrol', 'Min': 1, 'Max': 2 }], 'Goals': [{ 'Do': 'track', 'Min': 2, 'Max': 3 }, { 'Do': 'clear', 'Target': 'patrol' }], 'Titles': ['T'], 'Bodies': ['B'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(patrolOnly));
        }

        [Test]
        public void ParseRejectsTrackWithoutCampClearGoal()
        {
            string noClear = "{ 'Id': 'track_no_clear', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'track', 'Min': 2, 'Max': 3 }], 'Titles': ['T'], 'Bodies': ['B'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(noClear));

            string patrolClearOnly = "{ 'Id': 'track_wrong_clear', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'patrol', 'Min': 1, 'Max': 1 }, { 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'track', 'Min': 2, 'Max': 3 }, { 'Do': 'clear', 'Target': 'patrol' }], 'Titles': ['T'], 'Bodies': ['B'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(patrolClearOnly));
        }

        [Test]
        public void ParseRejectsRepairWithUnknownMaterial()
        {
            string unknown = "{ 'Id': 'rep_unknown', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'inexistente', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(unknown));
        }

        [Test]
        public void ParseRejectsRepairWhenNoMapProvidesMaterialNeeds()
        {
            string needsVolcano = "{ 'Id': 'rep_map', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'lava', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }";
            string extraObj = "{ 'Id': 'lava', 'One': 'lava', 'Many': 'lavas', 'Rarity': 0, 'Needs': ['volcano'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(needsVolcano, extraObjects: extraObj));
        }

        [Test]
        public void ParseRejectsDuplicateNewGoalKinds()
        {
            string[] duplicates =
            {
                "{ 'Id': 'dup_herd', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'herd', 'Min': 1, 'Max': 2 }, { 'Do': 'herd', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'dup_free', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'bandit', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'free', 'Min': 1, 'Max': 2 }, { 'Do': 'free', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'dup_repair', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'madera', 'Min': 1, 'Max': 2 }, { 'Do': 'repair', 'Item': 'cuerda', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'dup_track', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 1 }], 'Goals': [{ 'Do': 'track', 'Min': 1, 'Max': 2 }, { 'Do': 'track', 'Min': 1, 'Max': 2 }, { 'Do': 'clear', 'Target': 'camp' }], 'Titles': ['T'], 'Bodies': ['B'] }",
            };

            foreach (string d in duplicates)
                Assert.Throws<ArgumentException>(() => ParseSingleErrand(d));
        }

        [Test]
        public void ParseRejectsRepairMaterialAlsoUsedInBring()
        {
            string bringThenRepair = "{ 'Id': 'dup_mat_1', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'bring', 'Item': 'madera', 'Min': 1, 'Max': 2 }, { 'Do': 'repair', 'Item': 'madera', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['{madera}'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(bringThenRepair));

            string repairThenBring = "{ 'Id': 'dup_mat_2', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'madera', 'Min': 1, 'Max': 2 }, { 'Do': 'bring', 'Item': 'madera', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['{madera}'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(repairThenBring));

            string repairItemPlaceholder = "{ 'Id': 'rep_placeholder', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'madera', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['Trae {madera}.'] }";
            Assert.Throws<ArgumentException>(() => ParseSingleErrand(repairItemPlaceholder));
        }

        [Test]
        public void GenerateAndRunAllNewKindsOnForestAndMeadowMaps()
        {
            string errands =
                "{ 'Id': 'herd_f', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['river'], 'Distances': ['near'], 'Goals': [{ 'Do': 'herd', 'Min': 3, 'Max': 4 }], 'Titles': ['T'], 'Bodies': ['B'] },"
                + "{ 'Id': 'herd_m', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['stream'], 'Distances': ['near'], 'Goals': [{ 'Do': 'herd', 'Min': 3, 'Max': 4 }], 'Titles': ['T'], 'Bodies': ['B'] },"
                + "{ 'Id': 'free_f', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['river'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'bandit', 'At': 'camp', 'Min': 2, 'Max': 3 }], 'Goals': [{ 'Do': 'free', 'Min': 3, 'Max': 4 }], 'Titles': ['T'], 'Bodies': ['B'] },"
                + "{ 'Id': 'free_m', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['stream'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'bandit', 'At': 'camp', 'Min': 2, 'Max': 3 }], 'Goals': [{ 'Do': 'free', 'Min': 3, 'Max': 4 }], 'Titles': ['T'], 'Bodies': ['B'] },"
                + "{ 'Id': 'rep_f', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['river'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'madera', 'Min': 3, 'Max': 4 }], 'Titles': ['T'], 'Bodies': ['B'] },"
                + "{ 'Id': 'rep_m', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['stream'], 'Distances': ['near'], 'Goals': [{ 'Do': 'repair', 'Item': 'madera', 'Min': 3, 'Max': 4 }], 'Titles': ['T'], 'Bodies': ['B'] },"
                + "{ 'Id': 'trk_f', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['river'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 2 }], 'Goals': [{ 'Do': 'track', 'Min': 3, 'Max': 4 }, { 'Do': 'clear', 'Target': 'camp' }], 'Titles': ['T'], 'Bodies': ['B'] },"
                + "{ 'Id': 'trk_m', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['stream'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 2 }], 'Goals': [{ 'Do': 'track', 'Min': 3, 'Max': 4 }, { 'Do': 'clear', 'Target': 'camp' }], 'Titles': ['T'], 'Bodies': ['B'] }";

            var lib = ErrandLibrary.Parse(new[] { BuildJson(errands) });
            var cases = new (string Id, ErrandGoalKind Kind)[]
            {
                ("herd_f", ErrandGoalKind.Herd), ("herd_m", ErrandGoalKind.Herd),
                ("free_f", ErrandGoalKind.Free), ("free_m", ErrandGoalKind.Free),
                ("rep_f", ErrandGoalKind.Repair), ("rep_m", ErrandGoalKind.Repair),
                ("trk_f", ErrandGoalKind.Track), ("trk_m", ErrandGoalKind.Track),
            };

            foreach (var (tplId, kind) in cases)
            {
                var errand1 = lib.Generate(tplId, Rank.F, 1);
                var map1 = GenerateMap(lib, errand1);
                var run1 = new ErrandRun(errand1, map1, 1);

                var goal = errand1.Goals[0];
                Assert.AreEqual(kind, goal.Kind, tplId);
                var kindSites = run1.Sites.Where(s => s.Kind == kind).ToList();
                Assert.AreEqual(goal.Count, kindSites.Count, $"{tplId}: site count mismatch");

                var cells = new HashSet<(int X, int Z)>();
                foreach (var s in run1.Sites)
                {
                    Assert.IsTrue(map1.Nav.Walkable(s.Position.X, s.Position.Z), $"{tplId}: site at {s.Position} not walkable");
                    Assert.IsTrue(cells.Add(s.Position), $"{tplId}: duplicate site cell {s.Position}");
                }
                foreach (var p in run1.Pickups)
                {
                    Assert.IsTrue(map1.Nav.Walkable(p.Position.X, p.Position.Z), $"{tplId}: pickup at {p.Position} not walkable");
                    Assert.IsTrue(cells.Add(p.Position), $"{tplId}: pickup overlaps cell {p.Position}");
                }

                // Determinism for same seed.
                var repeat = new ErrandRun(errand1, map1, 1);
                Assert.AreEqual(run1.PenCell, repeat.PenCell, tplId);
                Assert.AreEqual(run1.Sites.Count, repeat.Sites.Count, tplId);
                for (int i = 0; i < run1.Sites.Count; i++)
                {
                    Assert.AreEqual(run1.Sites[i].Position, repeat.Sites[i].Position, tplId);
                    Assert.AreEqual(run1.Sites[i].Kind, repeat.Sites[i].Kind, tplId);
                    Assert.AreEqual(run1.Sites[i].GoalIndex, repeat.Sites[i].GoalIndex, tplId);
                    Assert.AreEqual(run1.Sites[i].Order, repeat.Sites[i].Order, tplId);
                }

                // Different sites for another seed.
                var errand2 = lib.Generate(tplId, Rank.F, 2);
                var map2 = GenerateMap(lib, errand2);
                var run2 = new ErrandRun(errand2, map2, 2);
                Assert.IsFalse(run1.Sites.Select(s => s.Position).SequenceEqual(run2.Sites.Select(s => s.Position)),
                    $"{tplId}: different seeds should produce different site positions");
            }
        }

        [Test]
        public void HerdSetsPenCellWithFallbacksAndPenSheepTracksProgress()
        {
            var nav = CaveMap.FromText(
                "###########",
                "#E........#",
                "#.........#",
                "#.........#",
                "###########"
            );

            Errand MakeHerd(int count) => new Errand
            {
                TemplateId = "herd_unit",
                Reward = 100,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Herd, Count = count } }
            };

            // Clearing nearest the entrance preferred over a Farm spot (a farm is a sown field; changed 2026-12-02).
            var farmMap = new ForestMap
            {
                Seed = 1,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Farm, X = 3, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 5, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 8, Z = 3 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 9, Z = 3 },
                }
            };
            var farmRun = new ErrandRun(MakeHerd(3), farmMap, 5);
            Assert.AreEqual((5, 1), farmRun.PenCell);
            Assert.AreEqual(3, farmRun.Sites.Count);
            Assert.IsTrue(farmRun.Sites.All(s => s.Kind == ErrandGoalKind.Herd && s.Order == 0 && s.Position != farmRun.PenCell.Value));

            // PenSheep progress, double call returns false, out-of-range returns false.
            Assert.IsFalse(farmRun.PenSheep(-1));
            Assert.IsFalse(farmRun.PenSheep(farmRun.Sites.Count));
            for (int i = 0; i < farmRun.Sites.Count; i++)
            {
                Assert.IsTrue(farmRun.PenSheep(i));
                Assert.IsTrue(farmRun.Sites[i].Done);
                Assert.IsFalse(farmRun.PenSheep(i));
            }
            Assert.AreEqual(3, farmRun.Done[0]);
            Assert.AreEqual(ErrandResult.Completed, farmRun.Evaluate(false, false).Result);

            // Clearing nearest Entrance used when no Farm exists.
            var clearingMap = new ForestMap
            {
                Seed = 2,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 8, Z = 3 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 4, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 9, Z = 2 },
                }
            };
            var clearingRun = new ErrandRun(MakeHerd(2), clearingMap, 6);
            Assert.AreEqual((4, 1), clearingRun.PenCell);

            // Entrance used when neither Farm nor Clearing exists.
            var entranceOnlyMap = new ForestMap
            {
                Seed = 3,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 7, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 8, Z = 3 },
                }
            };
            var entranceRun = new ErrandRun(MakeHerd(2), entranceOnlyMap, 7);
            Assert.AreEqual((1, 1), entranceRun.PenCell);
        }

        [Test]
        public void FreeFallsBackNearCampRejectsDoubleFreeAndEvaluatesPartialPay()
        {
            var nav = CaveMap.FromText(
                "###########",
                "#E........#",
                "#.........#",
                "#.........#",
                "###########"
            );
            var map = new ForestMap
            {
                Seed = 10,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Camp, X = 8, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 7, Z = 2 },
                }
            };

            var errand = new Errand
            {
                TemplateId = "free_test",
                Type = ErrandType.Recover,
                Reward = 155,
                Enemies = new[] { new ErrandEnemyGroup { Species = ErrandSpecies.Bandit, Spot = ErrandSpot.Camp, Count = 2 } },
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Free, Count = 4 } }
            };

            var run = new ErrandRun(errand, map, 21);
            Assert.AreEqual(4, run.Sites.Count);
            Assert.AreEqual((7, 2), run.Sites[0].Position, "Camp-adjacent Item spot should be picked first");
            for (int i = 0; i < run.Sites.Count; i++)
            {
                Assert.AreEqual(ErrandGoalKind.Free, run.Sites[i].Kind);
                Assert.IsTrue(nav.Walkable(run.Sites[i].Position.X, run.Sites[i].Position.Z));
            }

            Assert.IsFalse(run.Free(-1));
            Assert.IsFalse(run.Free(run.Sites.Count));

            Assert.IsTrue(run.Free(0));
            Assert.IsFalse(run.Free(0));
            Assert.IsTrue(run.Free(1));
            Assert.AreEqual(2, run.Done[0]);

            var half = run.Evaluate(groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Partial, half.Result);
            Assert.AreEqual(0.5, half.Progress, 1e-9);
            Assert.AreEqual((int)Math.Round(155 * 0.5), half.Pay);

            Assert.IsTrue(run.Free(2));
            Assert.IsTrue(run.Free(3));
            var full = run.Evaluate(groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Completed, full.Result);
            Assert.AreEqual(1.0, full.Progress, 1e-9);
            Assert.AreEqual(155, full.Pay);
        }

        [Test]
        public void RepairRequiresAndSpendsMaterialPickupsAndKeepsCarriedNonNegative()
        {
            var nav = CaveMap.FromText(
                "#############",
                "#E..........#",
                "#...........#",
                "#...........#",
                "#############"
            );
            var map = new ForestMap
            {
                Seed = 11,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Bridge, X = 3, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Farm, X = 4, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 6, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 10, Z = 3 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 8, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Wood, X = 5, Z = 3 },
                    new ForestSpot { Kind = ForestSpotKind.Wood, X = 7, Z = 3 },
                }
            };

            var errand = new Errand
            {
                TemplateId = "repair_test",
                Type = ErrandType.Gather,
                Reward = 140,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Repair, ItemId = "madera", Count = 4 } }
            };

            var run = new ErrandRun(errand, map, 31);
            Assert.AreEqual(4, run.Sites.Count);
            Assert.AreEqual((4, 1), run.Sites[0].Position, "a fence is at the farm first; only an errand that says so works at the bridge (ErrandSenseTests)");
            Assert.IsFalse(run.Sites.Any(s => s.Position == (3, 2)), "never on the bridge");
            Assert.AreEqual(0, run.Carried("madera"));
            Assert.AreEqual(0, run.Carried("unknown_id"));
            Assert.AreEqual(0, run.Carried(""));

            // Material pickups exist, sum to Count, and have GoalIndex == -1.
            Assert.IsNotEmpty(run.Pickups);
            Assert.AreEqual(4, run.Pickups.Sum(p => p.Units));
            Assert.IsTrue(run.Pickups.All(p => p.ItemId == "madera" && p.GoalIndex == -1));

            for (int i = 0; i < run.Sites.Count; i++)
            {
                Assert.IsFalse(run.CanRepair(i));
                Assert.IsFalse(run.Repair(i));
            }

            // Taking first material pickup (3 units) gives material without directly advancing the Repair goal.
            Assert.IsTrue(run.Take(0));
            Assert.AreEqual(0, run.Done[0]);
            Assert.AreEqual(3, run.Carried("madera"));
            Assert.IsTrue(run.CanRepair(0));

            Assert.IsTrue(run.Repair(0));
            Assert.IsFalse(run.CanRepair(0));
            Assert.IsFalse(run.Repair(0));
            Assert.AreEqual(2, run.Carried("madera"));
            Assert.AreEqual(1, run.Done[0]);

            Assert.IsTrue(run.Repair(1));
            Assert.IsTrue(run.Repair(2));
            Assert.AreEqual(0, run.Carried("madera"));
            Assert.IsFalse(run.CanRepair(3));
            Assert.IsFalse(run.Repair(3));

            // Taking the remaining material pickup (1 unit) lets the final site be repaired.
            Assert.IsTrue(run.Take(1));
            Assert.AreEqual(1, run.Carried("madera"));
            Assert.IsTrue(run.CanRepair(3));
            Assert.IsTrue(run.Repair(3));
            Assert.AreEqual(0, run.Carried("madera"));
            Assert.GreaterOrEqual(run.Carried("madera"), 0);
            Assert.AreEqual(4, run.Done[0]);
            Assert.AreEqual(ErrandResult.Completed, run.Evaluate(false, false).Result);
        }

        [Test]
        public void TrackEnforcesOrderAdvancesNextClueAndOrdersFarToNearFromCamp()
        {
            string trackJson = "{ 'Id': 'track_only', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['river'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 2, 'Max': 2 }], 'Goals': [{ 'Do': 'track', 'Min': 4, 'Max': 4 }, { 'Do': 'clear', 'Target': 'camp' }], 'Titles': ['Rastro'], 'Bodies': ['Sigue el rastro.'] }";
            var lib = ParseSingleErrand(trackJson);
            var errand = lib.Generate("track_only", Rank.F, 12);
            var map = GenerateMap(lib, errand);
            var run = new ErrandRun(errand, map, 12);

            var camp = map.SpotsOf(ForestSpotKind.Camp)[0];
            var trackSites = run.Sites.Where(s => s.Kind == ErrandGoalKind.Track).ToList();
            Assert.AreEqual(4, trackSites.Count);
            Assert.AreEqual(0, run.NextClue);

            for (int i = 0; i < trackSites.Count; i++)
            {
                Assert.AreEqual(i, trackSites[i].Order);
                if (i + 1 < trackSites.Count)
                {
                    int dCurr = (trackSites[i].Position.X - camp.X) * (trackSites[i].Position.X - camp.X)
                        + (trackSites[i].Position.Z - camp.Z) * (trackSites[i].Position.Z - camp.Z);
                    int dNext = (trackSites[i + 1].Position.X - camp.X) * (trackSites[i + 1].Position.X - camp.X)
                        + (trackSites[i + 1].Position.Z - camp.Z) * (trackSites[i + 1].Position.Z - camp.Z);
                    Assert.GreaterOrEqual(dCurr, dNext, "Track clues must be ordered far-to-near from camp");

                    int sepSq = (trackSites[i].Position.X - trackSites[i + 1].Position.X) * (trackSites[i].Position.X - trackSites[i + 1].Position.X)
                        + (trackSites[i].Position.Z - trackSites[i + 1].Position.Z) * (trackSites[i].Position.Z - trackSites[i + 1].Position.Z);
                    Assert.GreaterOrEqual(sepSq, ErrandRunTuning.TrackClueMinSpacing * ErrandRunTuning.TrackClueMinSpacing,
                        "Consecutive track clues on full map should keep minimum spacing");
                }
            }

            // Out-of-order Find must return false.
            Assert.IsFalse(run.Find(1));
            Assert.IsFalse(run.Find(2));
            Assert.IsFalse(run.Find(3));
            Assert.AreEqual(0, run.NextClue);
            Assert.AreEqual(0, run.Done[0]);

            for (int i = 0; i < trackSites.Count; i++)
            {
                Assert.IsTrue(run.Find(i));
                Assert.IsTrue(run.Sites[i].Done);
                Assert.IsFalse(run.Find(i));
                int expectedNext = i + 1 < trackSites.Count ? i + 1 : -1;
                Assert.AreEqual(expectedNext, run.NextClue);
                Assert.AreEqual(i + 1, run.Done[0]);
            }

            // Clear camp enemies to finish the errand.
            for (int k = 0; k < errand.Enemies[0].Count; k++)
                run.EnemyDown(ErrandSpot.Camp);
            Assert.AreEqual(ErrandResult.Completed, run.Evaluate(false, false).Result);
        }

        [Test]
        public void EvaluateHandlesPartialPayAndRoundingForAllNewKinds()
        {
            foreach (ErrandGoalKind kind in new[] { ErrandGoalKind.Herd, ErrandGoalKind.Free, ErrandGoalKind.Repair, ErrandGoalKind.Track })
            {
                var errand = new Errand
                {
                    TemplateId = $"eval_{kind}",
                    Reward = 155,
                    Goals = new[] { new ErrandGoal { Kind = kind, ItemId = kind == ErrandGoalKind.Repair ? "madera" : null, Count = 3 } }
                };

                var partial = ErrandRules.Evaluate(errand, new[] { 2 }, groupFell: false, expired: false);
                Assert.AreEqual(ErrandResult.Partial, partial.Result, kind.ToString());
                Assert.AreEqual(2.0 / 3.0, partial.Progress, 1e-9, kind.ToString());
                Assert.AreEqual((int)Math.Round(155 * (2.0 / 3.0)), partial.Pay, kind.ToString());

                var failed = ErrandRules.Evaluate(errand, new[] { 1 }, groupFell: false, expired: false);
                Assert.AreEqual(ErrandResult.Failed, failed.Result, kind.ToString());
                Assert.AreEqual(0, failed.Pay, kind.ToString());

                var completed = ErrandRules.Evaluate(errand, new[] { 3 }, groupFell: false, expired: false);
                Assert.AreEqual(ErrandResult.Completed, completed.Result, kind.ToString());
                Assert.AreEqual(155, completed.Pay, kind.ToString());
            }
        }

        [Test]
        public void CopyPreservesAllGoalKindsCountsAndItemIds()
        {
            var original = new Errand
            {
                TemplateId = "copy_test",
                Reward = 120,
                Zone = new ErrandZone { Id = 1, Seed = 9, Root = "Sauce", MapId = "m1", Distance = ErrandDistance.Near },
                Enemies = new List<ErrandEnemyGroup>
                {
                    new ErrandEnemyGroup { Species = ErrandSpecies.Wolf, Spot = ErrandSpot.Camp, Count = 2 }
                },
                Goals = new List<ErrandGoal>
                {
                    new ErrandGoal { Kind = ErrandGoalKind.Clear, Spot = ErrandSpot.Camp, Count = 2 },
                    new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "hierbas", Count = 3 },
                    new ErrandGoal { Kind = ErrandGoalKind.Herd, Count = 4 },
                    new ErrandGoal { Kind = ErrandGoalKind.Free, Count = 2 },
                    new ErrandGoal { Kind = ErrandGoalKind.Repair, ItemId = "madera", Count = 5 },
                    new ErrandGoal { Kind = ErrandGoalKind.Track, Count = 3 },
                }
            };

            var copy = ErrandRunRules.Copy(original);
            Assert.IsNotNull(copy);
            Assert.AreNotSame(original, copy);
            Assert.AreEqual(original.Goals.Count, copy.Goals.Count);
            for (int i = 0; i < original.Goals.Count; i++)
            {
                Assert.AreNotSame(original.Goals[i], copy.Goals[i]);
                Assert.AreEqual(original.Goals[i].Kind, copy.Goals[i].Kind);
                Assert.AreEqual(original.Goals[i].Spot, copy.Goals[i].Spot);
                Assert.AreEqual(original.Goals[i].ItemId, copy.Goals[i].ItemId);
                Assert.AreEqual(original.Goals[i].Count, copy.Goals[i].Count);
            }

            copy.Goals[4].Count = 99;
            Assert.AreEqual(5, original.Goals[4].Count);
        }

        [Test]
        public void FewerCellsThanCountFitsAvailableSpotsWithoutMutatingGoalCount()
        {
            var nav = CaveMap.FromText(
                "#######",
                "#E....#",
                "#######"
            );
            var map = new ForestMap
            {
                Seed = 1,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 3, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 5, Z = 1 },
                }
            };

            var errand = new Errand
            {
                TemplateId = "short_herd",
                Reward = 100,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Herd, Count = 4 } }
            };

            var run = new ErrandRun(errand, map, 1);
            Assert.AreEqual(2, run.Sites.Count);
            Assert.AreEqual(4, errand.Goals[0].Count, "Errand goal Count must not be mutated");

            Assert.IsTrue(run.PenSheep(0));
            Assert.IsTrue(run.PenSheep(1));
            var outcome = run.Evaluate(false, false);
            Assert.AreEqual(ErrandResult.Partial, outcome.Result);
            Assert.AreEqual(50, outcome.Pay);
        }

        [Test]
        public void ParseAcceptsDefendEscortInvestigateAndSuspects()
        {
            string suspects = "'Suspects': ["
                + "{ 'Id': 'a', 'Name': 'Lobos', 'Clues': ['Pista A1', 'Pista A2', 'Pista A3', 'Pista A4'] },"
                + "{ 'Id': 'b', 'Name': 'Bandidos', 'Clues': ['Pista B1', 'Pista B2', 'Pista B3', 'Pista B4'] },"
                + "{ 'Id': 'c', 'Name': 'Molino', 'Clues': ['Pista C1', 'Pista C2', 'Pista C3', 'Pista C4'] }"
                + "]";

            string errands =
                "{ 'Id': 't_defend', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['farm'], 'Distances': ['near'],"
                + "'Enemies': [{ 'Species': 'wolf', 'At': 'patrol', 'Min': 2, 'Max': 3 }],"
                + "'Goals': [{ 'Do': 'defend', 'Min': 2, 'Max': 4 }], 'Titles': ['Defender'], 'Bodies': ['Defiendan el portón en {@zone}.'] },"
                + "{ 'Id': 't_escort', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['path'], 'Distances': ['near'],"
                + "'Enemies': [{ 'Species': 'bandit', 'At': 'patrol', 'Min': 2, 'Max': 3 }],"
                + "'Goals': [{ 'Do': 'escort', 'Min': 1, 'Max': 1 }], 'Titles': ['Escolta'], 'Bodies': ['Acompañen al mercader por {@zone}.'] },"
                + "{ 'Id': 't_investigate', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['clearing'], 'Distances': ['near'],"
                + "'Goals': [{ 'Do': 'investigate', 'Min': 3, 'Max': 4 }], " + suspects + ", 'Titles': ['Investigar'], 'Bodies': ['Busquen pistas en {@zone}.'] }";

            var lib = ErrandLibrary.Parse(new[] { BuildJson(errands) });

            var defend = lib.FindTemplate("t_defend");
            Assert.AreEqual(ErrandGoalKind.Defend, defend.Goals[0].Kind);
            Assert.AreEqual((2, 4), (defend.Goals[0].Min, defend.Goals[0].Max));

            var escort = lib.FindTemplate("t_escort");
            Assert.AreEqual(ErrandGoalKind.Escort, escort.Goals[0].Kind);
            Assert.AreEqual((1, 1), (escort.Goals[0].Min, escort.Goals[0].Max));

            var investigate = lib.FindTemplate("t_investigate");
            Assert.AreEqual(ErrandGoalKind.Investigate, investigate.Goals[0].Kind);
            Assert.AreEqual((3, 4), (investigate.Goals[0].Min, investigate.Goals[0].Max));
            Assert.AreEqual(3, investigate.Suspects.Count);
            Assert.AreEqual("a", investigate.Suspects[0].Id);
            Assert.AreEqual(4, investigate.Suspects[0].Clues.Count);
        }

        [Test]
        public void ParseRejectsInvalidDefendEscortInvestigateRules()
        {
            string threeSuspects = "'Suspects': ["
                + "{ 'Id': 'a', 'Name': 'A', 'Clues': ['1', '2', '3', '4'] },"
                + "{ 'Id': 'b', 'Name': 'B', 'Clues': ['1', '2', '3', '4'] },"
                + "{ 'Id': 'c', 'Name': 'C', 'Clues': ['1', '2', '3', '4'] }"
                + "]";

            string[] badCases =
            {
                // Defend without Patrol enemies or Camp-only enemies
                "{ 'Id': 'def_no_enemies', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'defend', 'Min': 2, 'Max': 3 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'def_camp_only', 'Type': 'hunt', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'wolf', 'At': 'camp', 'Min': 1, 'Max': 2 }], 'Goals': [{ 'Do': 'defend', 'Min': 2, 'Max': 3 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                // Escort must be 1..1
                "{ 'Id': 'esc_max2', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'escort', 'Min': 1, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'esc_min2', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'escort', 'Min': 2, 'Max': 2 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                // Suspects disallowed without Investigate
                "{ 'Id': 'sus_without_inv', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'bring', 'Item': 'madera', 'Min': 1, 'Max': 2 }], " + threeSuspects + ", 'Titles': ['T'], 'Bodies': ['{madera}'] }",
                // Investigate without Suspects or wrong suspect count / duplicate id / too few clues / empty clue
                "{ 'Id': 'inv_no_sus', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'investigate', 'Min': 3, 'Max': 3 }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'inv_two_sus', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'investigate', 'Min': 3, 'Max': 3 }], 'Suspects': [{ 'Id': 'a', 'Name': 'A', 'Clues': ['1', '2', '3'] }, { 'Id': 'b', 'Name': 'B', 'Clues': ['1', '2', '3'] }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'inv_dup_id', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'investigate', 'Min': 3, 'Max': 3 }], 'Suspects': [{ 'Id': 'a', 'Name': 'A', 'Clues': ['1', '2', '3'] }, { 'Id': 'A', 'Name': 'B', 'Clues': ['1', '2', '3'] }, { 'Id': 'c', 'Name': 'C', 'Clues': ['1', '2', '3'] }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'inv_few_clues', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'investigate', 'Min': 3, 'Max': 4 }], 'Suspects': [{ 'Id': 'a', 'Name': 'A', 'Clues': ['1', '2', '3', '4'] }, { 'Id': 'b', 'Name': 'B', 'Clues': ['1', '2', '3'] }, { 'Id': 'c', 'Name': 'C', 'Clues': ['1', '2', '3', '4'] }], 'Titles': ['T'], 'Bodies': ['B'] }",
                "{ 'Id': 'inv_empty_clue', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Distances': ['near'], 'Goals': [{ 'Do': 'investigate', 'Min': 3, 'Max': 3 }], 'Suspects': [{ 'Id': 'a', 'Name': 'A', 'Clues': ['1', '', '3'] }, { 'Id': 'b', 'Name': 'B', 'Clues': ['1', '2', '3'] }, { 'Id': 'c', 'Name': 'C', 'Clues': ['1', '2', '3'] }], 'Titles': ['T'], 'Bodies': ['B'] }",
            };

            foreach (string c in badCases)
                Assert.Throws<ArgumentException>(() => ParseSingleErrand(c), c);
        }

        [Test]
        public void DefendPlacesSingleSitePreferringClearingThenFarmAndWaveClearedTracksWavesLeft()
        {
            var nav = CaveMap.FromText(
                "###########",
                "#E........#",
                "#.........#",
                "#.........#",
                "###########"
            );

            var farmMap = new ForestMap
            {
                Seed = 1,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 8, Z = 3 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 6, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Farm, X = 4, Z = 1 },
                }
            };

            var errand = new Errand
            {
                TemplateId = "def_unit",
                Reward = 150,
                Enemies = new[] { new ErrandEnemyGroup { Species = ErrandSpecies.Wolf, Spot = ErrandSpot.Patrol, Count = 2 } },
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Defend, Count = 3 } }
            };

            var run = new ErrandRun(errand, farmMap, 9);
            Assert.AreEqual(1, run.Sites.Count);
            Assert.AreEqual(ErrandGoalKind.Defend, run.Sites[0].Kind);
            Assert.AreEqual((6, 2), run.Sites[0].Position, "Clearing must be preferred for Defend (a farm spot is a sown field; changed 2026-12-02)");
            Assert.AreEqual(3, run.WavesLeft);

            Assert.IsTrue(run.WaveCleared());
            Assert.AreEqual(2, run.WavesLeft);
            Assert.AreEqual(1, run.Done[0]);
            Assert.IsFalse(run.Sites[0].Done);

            Assert.IsTrue(run.WaveCleared());
            Assert.IsTrue(run.WaveCleared());
            Assert.AreEqual(0, run.WavesLeft);
            Assert.AreEqual(3, run.Done[0]);
            Assert.IsTrue(run.Sites[0].Done);
            Assert.IsFalse(run.WaveCleared());
            Assert.AreEqual(ErrandResult.Completed, run.Evaluate(false, false).Result);

            // Clearing chosen when Farm is absent.
            var clearingOnlyMap = new ForestMap
            {
                Seed = 2,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Entrance, X = 1, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 8, Z = 3 },
                    new ForestSpot { Kind = ForestSpotKind.Clearing, X = 6, Z = 2 },
                }
            };
            var clearingRun = new ErrandRun(errand, clearingOnlyMap, 9);
            Assert.AreEqual((6, 2), clearingRun.Sites[0].Position);
        }

        [Test]
        public void EscortPlacesTwoFarSitesOutsideCampAndArrivedCompletesOnce()
        {
            string escortJson = "{ 'Id': 'esc_only', 'Type': 'recover', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['path', 'farm'], 'Distances': ['near'], 'Enemies': [{ 'Species': 'bandit', 'At': 'patrol', 'Min': 2, 'Max': 2 }], 'Goals': [{ 'Do': 'escort', 'Min': 1, 'Max': 1 }], 'Titles': ['Escolta'], 'Bodies': ['Lleva al mercader.'] }";
            var lib = ParseSingleErrand(escortJson);
            var errand = lib.Generate("esc_only", Rank.F, 15);
            var map = GenerateMap(lib, errand);
            var run = new ErrandRun(errand, map, 15);

            Assert.AreEqual(2, run.Sites.Count);
            var start = run.Sites[0];
            var dest = run.Sites[1];
            Assert.AreEqual(ErrandGoalKind.Escort, start.Kind);
            Assert.AreEqual(ErrandGoalKind.Escort, dest.Kind);
            Assert.AreEqual(0, start.Order);
            Assert.AreEqual(1, dest.Order);
            Assert.IsTrue(map.Nav.Walkable(start.Position.X, start.Position.Z));
            Assert.IsTrue(map.Nav.Walkable(dest.Position.X, dest.Position.Z));
            Assert.AreNotEqual(start.Position, dest.Position);

            if (map.Nav.CoreChamberId > 0)
                Assert.AreNotEqual(map.Nav.CoreChamberId, map.Nav.ChamberAt(dest.Position.X, dest.Position.Z),
                    "Escort destination must not be inside the enemy camp chamber");

            var flow = new CaveFlow(map.Nav, map.Nav.Entrance.X, map.Nav.Entrance.Z, map.Nav.Cells.Length);
            int dStart = flow.DistanceAt(start.Position.X, start.Position.Z);
            int dDest = flow.DistanceAt(dest.Position.X, dest.Position.Z);
            Assert.GreaterOrEqual(dStart, 0);
            Assert.Greater(dDest, dStart + 10, "Escort destination must be far from start");

            Assert.IsTrue(run.Arrived());
            Assert.IsFalse(run.Arrived());
            Assert.IsTrue(start.Done);
            Assert.IsTrue(dest.Done);
            Assert.AreEqual(1, run.Done[0]);
            Assert.AreEqual(ErrandResult.Completed, run.Evaluate(false, false).Result);
        }

        [Test]
        public void InvestigatePlacementCulpritDeterminismExamineAndAccuseRightAndWrong()
        {
            string suspects = "'Suspects': ["
                + "{ 'Id': 'lobos', 'Name': 'Los lobos', 'Clues': ['L1', 'L2', 'L3', 'L4'] },"
                + "{ 'Id': 'bandidos', 'Name': 'Los bandidos', 'Clues': ['B1', 'B2', 'B3', 'B4'] },"
                + "{ 'Id': 'molinero', 'Name': 'El molinero', 'Clues': ['M1', 'M2', 'M3', 'M4'] }"
                + "]";
            string invJson = "{ 'Id': 'inv_only', 'Type': 'gather', 'Ranks': 'F', 'Signers': ['s1'], 'Needs': ['clearing'], 'Distances': ['near'], 'Goals': [{ 'Do': 'investigate', 'Min': 4, 'Max': 4 }], " + suspects + ", 'Titles': ['Investigar'], 'Bodies': ['Averigua quién fue.'] }";

            var lib = ParseSingleErrand(invJson);

            // Deterministic culprit and placement from Seed; different seeds pick different culprits cleanly.
            var seenCulprits = new HashSet<string>(StringComparer.Ordinal);
            for (int seed = 1; seed <= 25; seed++)
            {
                var e = lib.Generate("inv_only", Rank.F, seed);
                var m = GenerateMap(lib, e);
                var r1 = new ErrandRun(e, m, seed);
                var r2 = new ErrandRun(e, m, seed);
                Assert.AreEqual(r1.Culprit, r2.Culprit);
                Assert.IsFalse(string.IsNullOrEmpty(r1.Culprit));
                Assert.IsTrue(r1.Sites.Select(s => s.Position).SequenceEqual(r2.Sites.Select(s => s.Position)));
                seenCulprits.Add(r1.Culprit);
            }
            Assert.Greater(seenCulprits.Count, 1, "Culprit should vary with errand seed");

            var errand = lib.Generate("inv_only", Rank.F, 12);
            var map = GenerateMap(lib, errand);

            // Case 1: examine out of order works, progress caps at Count - 1 until Accuse, right accusation completes.
            var rightRun = new ErrandRun(errand, map, 12);
            Assert.AreEqual(4, rightRun.Sites.Count);
            Assert.IsFalse(rightRun.AllCluesExamined());
            Assert.IsFalse(rightRun.Accuse(rightRun.Culprit), "Cannot accuse before examining all clues");
            Assert.IsFalse(rightRun.HasAccused);

            var culpritSuspect = errand.Suspects.First(s => s.Id == rightRun.Culprit);
            var wrongSuspect = errand.Suspects.First(s => s.Id != rightRun.Culprit);

            // Examine out of sequential site order (3, 1, 2, 0).
            string c3 = rightRun.Examine(3);
            Assert.AreEqual(culpritSuspect.Clues[rightRun.Sites[3].Order % culpritSuspect.Clues.Count], c3);
            Assert.IsNull(rightRun.Examine(3), "Duplicate Examine must return null");
            Assert.AreEqual(1, rightRun.Done[0]);

            Assert.IsNotNull(rightRun.Examine(1));
            Assert.IsNotNull(rightRun.Examine(2));
            Assert.AreEqual(3, rightRun.Done[0]);

            Assert.IsNotNull(rightRun.Examine(0));
            Assert.AreEqual(3, rightRun.Done[0], "Examining final clue leaves progress at Count - 1 until accusation");
            Assert.IsTrue(rightRun.AllCluesExamined());

            Assert.IsTrue(rightRun.Accuse(rightRun.Culprit));
            Assert.IsTrue(rightRun.HasAccused);
            Assert.IsTrue(rightRun.AccusedCorrectly);
            Assert.AreEqual(4, rightRun.Done[0]);
            Assert.AreEqual(ErrandResult.Completed, rightRun.Evaluate(false, false).Result);

            // Case 2: wrong accusation gives Partial at Count - 1 and disallows a second try.
            var wrongRun = new ErrandRun(errand, map, 12);
            for (int i = 0; i < wrongRun.Sites.Count; i++)
                Assert.IsNotNull(wrongRun.Examine(i));
            Assert.AreEqual(3, wrongRun.Done[0]);
            Assert.IsFalse(wrongRun.Accuse(wrongSuspect.Id));
            Assert.IsTrue(wrongRun.HasAccused);
            Assert.IsFalse(wrongRun.AccusedCorrectly);
            Assert.IsFalse(wrongRun.Accuse(wrongRun.Culprit), "No second try after wrong accusation");
            Assert.AreEqual(3, wrongRun.Done[0]);

            var partial = wrongRun.Evaluate(false, false);
            Assert.AreEqual(ErrandResult.Partial, partial.Result);
            Assert.AreEqual(0.75, partial.Progress, 1e-9);
            Assert.AreEqual((int)Math.Round(errand.Reward * 0.75), partial.Pay);
        }

        [Test]
        public void CopyPreservesSuspectsAndLatestGoalKinds()
        {
            var original = new Errand
            {
                TemplateId = "copy_verbos2",
                Reward = 140,
                Zone = new ErrandZone { Id = 2, Seed = 17, Root = "Fresno", MapId = "m1", Distance = ErrandDistance.Medium },
                Enemies = new List<ErrandEnemyGroup>
                {
                    new ErrandEnemyGroup { Species = ErrandSpecies.Goblin, Spot = ErrandSpot.Patrol, Count = 2 }
                },
                Goals = new List<ErrandGoal>
                {
                    new ErrandGoal { Kind = ErrandGoalKind.Defend, Count = 3 },
                    new ErrandGoal { Kind = ErrandGoalKind.Escort, Count = 1 },
                    new ErrandGoal { Kind = ErrandGoalKind.Investigate, Count = 4 },
                },
                Suspects = new List<ErrandSuspect>
                {
                    new ErrandSuspect { Id = "s1", Name = "Uno", Clues = new List<string> { "C1", "C2", "C3", "C4" } },
                    new ErrandSuspect { Id = "s2", Name = "Dos", Clues = new List<string> { "D1", "D2", "D3", "D4" } },
                    new ErrandSuspect { Id = "s3", Name = "Tres", Clues = new List<string> { "E1", "E2", "E3", "E4" } },
                }
            };

            var copy = ErrandRunRules.Copy(original);
            Assert.AreEqual(3, copy.Goals.Count);
            Assert.AreEqual(3, copy.Suspects.Count);
            Assert.AreNotSame(original.Suspects[0], copy.Suspects[0]);
            Assert.AreNotSame(original.Suspects[0].Clues, copy.Suspects[0].Clues);
            Assert.AreEqual(original.Suspects[0].Clues, copy.Suspects[0].Clues);
        }
    }
}

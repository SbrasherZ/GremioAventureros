using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class ErrandTests
    {
        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        [Test]
        public void RealLibraryParsesAndMeetsContentRequirements()
        {
            var lib = RealLibrary();

            Assert.GreaterOrEqual(lib.Signers.Count, 8);
            Assert.AreEqual(lib.Signers.Count, lib.Signers.Select(s => s.Id).Distinct().Count());
            Assert.AreEqual(lib.Objects.Count, lib.Objects.Select(o => o.Id).Distinct().Count());
            Assert.AreEqual(lib.Maps.Count, lib.Maps.Select(m => m.Id).Distinct().Count());
            Assert.AreEqual(lib.Templates.Count, lib.Templates.Select(t => t.Id).Distinct().Count());

            Assert.GreaterOrEqual(lib.Templates.Count(t => t.Type == ErrandType.Hunt), 4);
            Assert.GreaterOrEqual(lib.Templates.Count(t => t.Type == ErrandType.Gather), 4);
            Assert.GreaterOrEqual(lib.Templates.Count(t => t.Type == ErrandType.Recover), 4);

            foreach (var t in lib.Templates)
            {
                Assert.AreEqual(3, t.Titles.Count, $"Template '{t.Id}' should have 3 titles");
                Assert.AreEqual(3, t.Bodies.Count, $"Template '{t.Id}' should have 3 bodies");
            }
        }

        [Test]
        public void GenerateIsDeterministicValidAndCoversAllDistancesAndCompatibleMaps()
        {
            var lib = RealLibrary();

            foreach (var t in lib.Templates)
            {
                var compatibleMaps = lib.CompatibleMaps(t.Id);
                Assert.IsNotEmpty(compatibleMaps, $"Template '{t.Id}' has no compatible maps");

                var requiredTags = new HashSet<string>(t.Needs, StringComparer.OrdinalIgnoreCase);
                foreach (var g in t.Goals)
                    if (g.Kind == ErrandGoalKind.Bring)
                        foreach (string tag in lib.FindObject(g.Item).Needs)
                            requiredTags.Add(tag);

                foreach (var rank in t.Ranks)
                {
                    var seenDistances = new HashSet<ErrandDistance>();
                    var seenMaps = new HashSet<string>();

                    for (int seed = 0; seed < 300; seed++)
                    {
                        var a = lib.Generate(t.Id, rank, seed);
                        var b = lib.Generate(t.Id, rank, seed);

                        AssertErrandsEqual(a, b);
                        Assert.IsFalse(a.Title.Contains("{") || a.Title.Contains("}"), $"Unresolved brace in title of '{t.Id}'");
                        Assert.IsFalse(a.Body.Contains("{") || a.Body.Contains("}"), $"Unresolved brace in body of '{t.Id}'");

                        Assert.AreEqual(t.Enemies.Count, a.Enemies.Count);
                        for (int i = 0; i < t.Enemies.Count; i++)
                        {
                            Assert.AreEqual(t.Enemies[i].Species, a.Enemies[i].Species);
                            Assert.AreEqual(t.Enemies[i].At, a.Enemies[i].Spot);
                            Assert.That(a.Enemies[i].Count, Is.InRange(t.Enemies[i].Min, t.Enemies[i].Max));
                        }

                        Assert.AreEqual(t.Goals.Count, a.Goals.Count);
                        for (int i = 0; i < t.Goals.Count; i++)
                        {
                            var def = t.Goals[i];
                            var rolled = a.Goals[i];
                            Assert.AreEqual(def.Kind, rolled.Kind);
                            if (def.Kind == ErrandGoalKind.Clear)
                            {
                                int expected = a.Enemies.Where(e => e.Spot == def.Target).Sum(e => e.Count);
                                Assert.AreEqual(def.Target, rolled.Spot);
                                Assert.AreEqual(expected, rolled.Count);
                            }
                            else
                            {
                                Assert.AreEqual(def.Item, rolled.ItemId);
                                Assert.That(rolled.Count, Is.InRange(def.Min, def.Max));
                            }
                        }

                        var map = lib.FindMap(a.MapId);
                        Assert.IsNotNull(map);
                        Assert.AreEqual(map.Biome, a.Biome);
                        foreach (string tag in requiredTags)
                            Assert.IsTrue(map.Provides.Contains(tag, StringComparer.OrdinalIgnoreCase),
                                $"Map '{map.Id}' missing tag '{tag}' for '{t.Id}'");

                        Assert.Greater(a.Reward, 0);
                        Assert.AreEqual(ErrandTuning.DistanceHours(a.Distance), a.Hours);

                        seenDistances.Add(a.Distance);
                        seenMaps.Add(a.MapId);
                    }

                    foreach (var d in t.Distances)
                        Assert.IsTrue(seenDistances.Contains(d), $"Distance {d} never appeared for '{t.Id}'");
                    foreach (var m in compatibleMaps)
                        Assert.IsTrue(seenMaps.Contains(m.Id), $"Compatible map '{m.Id}' never appeared for '{t.Id}'");
                }
            }
        }

        [Test]
        public void ParseThrowsWhenNoMapProvidesObjectNeeds()
        {
            string json = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Pescador' }],
              'Objects': [{ 'Id': 'pez', 'One': 'pez', 'Many': 'peces', 'Rarity': 0, 'Needs': ['river'] }],
              'Maps': [{ 'Id': 'desierto', 'Biome': 'desert', 'Provides': ['sand'] }],
              'Errands': [{
                'Id': 'pescar_en_arena',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': [],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'pez', 'Min': 2, 'Max': 3 }],
                'Titles': ['Pescar'],
                'Bodies': ['Trae {pez}.']
              }]
            }".Replace('\'', '"');

            var ex = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { json }));
            StringAssert.Contains("pescar_en_arena", ex.Message);
        }

        [Test]
        public void ParseThrowsForUnknownSignerAndInvalidPlaceholder()
        {
            string unknownSigner = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'lena', 'One': 'leño', 'Many': 'leños', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Errands': [{
                'Id': 'encargo_firmante_malo',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['fantasma'],
                'Needs': [],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'lena', 'Min': 1, 'Max': 2 }],
                'Titles': ['Leña'],
                'Bodies': ['Trae {lena}.']
              }]
            }".Replace('\'', '"');

            var exSigner = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { unknownSigner }));
            StringAssert.Contains("encargo_firmante_malo", exSigner.Message);

            string badPlaceholder = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [
                { 'Id': 'lena', 'One': 'leño', 'Many': 'leños', 'Rarity': 0, 'Needs': [] },
                { 'Id': 'otro', 'One': 'otro', 'Many': 'otros', 'Rarity': 0, 'Needs': [] }
              ],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Errands': [{
                'Id': 'encargo_hueco_malo',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': [],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'lena', 'Min': 1, 'Max': 2 }],
                'Titles': ['Leña'],
                'Bodies': ['Trae {otro}.']
              }]
            }".Replace('\'', '"');

            var exPlaceholder = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { badPlaceholder }));
            StringAssert.Contains("encargo_hueco_malo", exPlaceholder.Message);
        }

        [Test]
        public void ParseRejectsNumericEnumStringsAndInvalidPay()
        {
            string numericEnum = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'lena', 'One': 'leño', 'Many': 'leños', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Errands': [{
                'Id': 'encargo_num',
                'Type': '0',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': [],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'lena', 'Min': 1, 'Max': 1 }],
                'Titles': ['Leña'],
                'Bodies': ['Trae {lena}.']
              }]
            }".Replace('\'', '"');

            var exNum = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { numericEnum }));
            StringAssert.Contains("encargo_num", exNum.Message);

            string zeroPay = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'lena', 'One': 'leño', 'Many': 'leños', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Errands': [{
                'Id': 'encargo_paga_cero',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': [],
                'Distances': ['near'],
                'Pay': 0,
                'Goals': [{ 'Do': 'bring', 'Item': 'lena', 'Min': 1, 'Max': 1 }],
                'Titles': ['Leña'],
                'Bodies': ['Trae {lena}.']
              }]
            }".Replace('\'', '"');

            var exPay = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { zeroPay }));
            StringAssert.Contains("encargo_paga_cero", exPay.Message);
        }

        [Test]
        public void RewardMatchesTuningExamples()
        {
            Assert.AreEqual(260, ErrandTuning.RewardFor(Rank.F, ErrandDistance.Medium, 1.0));
            Assert.AreEqual(360, ErrandTuning.RewardFor(Rank.F, ErrandDistance.Far, 1.0));

            string json = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco de grano', 'Many': 'sacos de grano', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Errands': [
                {
                  'Id': 'med',
                  'Type': 'gather',
                  'Ranks': 'F',
                  'Signers': ['s1'],
                  'Distances': ['medium'],
                  'Goals': [{ 'Do': 'bring', 'Item': 'saco', 'Min': 1, 'Max': 1 }],
                  'Titles': ['Grano'],
                  'Bodies': ['Trae {saco}.']
                },
                {
                  'Id': 'far',
                  'Type': 'gather',
                  'Ranks': 'F',
                  'Signers': ['s1'],
                  'Distances': ['far'],
                  'Pay': 1,
                  'Goals': [{ 'Do': 'bring', 'Item': 'saco', 'Min': 3, 'Max': 3 }],
                  'Titles': ['Grano'],
                  'Bodies': ['Trae {saco}.']
                }
              ]
            }".Replace('\'', '"');

            var lib = ErrandLibrary.Parse(new[] { json });
            var med = lib.Generate("med", Rank.F, 1);
            var far = lib.Generate("far", Rank.F, 1);

            Assert.AreEqual(260, med.Reward);
            Assert.AreEqual("Trae 1 saco de grano.", med.Body);
            Assert.AreEqual(360, far.Reward);
            Assert.AreEqual("Trae 3 sacos de grano.", far.Body);

            Assert.Throws<ArgumentException>(() => lib.Generate("med", Rank.E, 1));
            Assert.IsNull(lib.Roll(Rank.S, 1));
            Assert.IsNotNull(lib.Roll(Rank.F, 1));
        }

        [Test]
        public void EvaluateHandlesCompletedPartialFailedClampingAndErrors()
        {
            var errand = new Errand
            {
                TemplateId = "test",
                Reward = 260,
                Goals = new[]
                {
                    new ErrandGoal { Kind = ErrandGoalKind.Clear, Spot = ErrandSpot.Camp, Count = 4 },
                    new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "saco_grano", Count = 2 }
                }
            };

            var completed = ErrandRules.Evaluate(errand, new[] { 4, 2 }, groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Completed, completed.Result);
            Assert.AreEqual(1.0, completed.Progress, 1e-9);
            Assert.AreEqual(260, completed.Pay);

            var partial = ErrandRules.Evaluate(errand, new[] { 4, 0 }, groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Partial, partial.Result);
            Assert.AreEqual(0.5, partial.Progress, 1e-9);
            Assert.AreEqual(130, partial.Pay);

            var failed = ErrandRules.Evaluate(errand, new[] { 1, 0 }, groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Failed, failed.Result);
            Assert.AreEqual(0.125, failed.Progress, 1e-9);
            Assert.AreEqual(0, failed.Pay);

            var fell = ErrandRules.Evaluate(errand, new[] { 4, 2 }, groupFell: true, expired: false);
            Assert.AreEqual(ErrandResult.Failed, fell.Result);
            Assert.AreEqual(0, fell.Pay);

            var expired = ErrandRules.Evaluate(errand, new[] { 4, 2 }, groupFell: false, expired: true);
            Assert.AreEqual(ErrandResult.Failed, expired.Result);
            Assert.AreEqual(0, expired.Pay);

            var clamped = ErrandRules.Evaluate(errand, new[] { 99, 0 }, groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Partial, clamped.Result);
            Assert.AreEqual(0.5, clamped.Progress, 1e-9);
            Assert.AreEqual(130, clamped.Pay);

            Assert.Throws<ArgumentException>(() => ErrandRules.Evaluate(errand, new[] { 4 }, false, false));
            Assert.Throws<ArgumentException>(() => ErrandRules.Evaluate(errand, new[] { 4, 2, 1 }, false, false));
        }

        static void AssertErrandsEqual(Errand a, Errand b)
        {
            Assert.AreEqual(a.TemplateId, b.TemplateId);
            Assert.AreEqual(a.Seed, b.Seed);
            Assert.AreEqual(a.Type, b.Type);
            Assert.AreEqual(a.Rank, b.Rank);
            Assert.AreEqual(a.Night, b.Night);
            Assert.AreEqual(a.Distance, b.Distance);
            Assert.AreEqual(a.MapId, b.MapId);
            Assert.AreEqual(a.Biome, b.Biome);
            Assert.AreEqual(a.SignerId, b.SignerId);
            Assert.AreEqual(a.SignerName, b.SignerName);
            Assert.AreEqual(a.Title, b.Title);
            Assert.AreEqual(a.Body, b.Body);
            Assert.AreEqual(a.Reward, b.Reward);
            Assert.AreEqual(a.Hours, b.Hours);
            Assert.AreEqual(a.Enemies.Count, b.Enemies.Count);
            for (int i = 0; i < a.Enemies.Count; i++)
            {
                Assert.AreEqual(a.Enemies[i].Species, b.Enemies[i].Species);
                Assert.AreEqual(a.Enemies[i].Spot, b.Enemies[i].Spot);
                Assert.AreEqual(a.Enemies[i].Count, b.Enemies[i].Count);
            }
            Assert.AreEqual(a.Goals.Count, b.Goals.Count);
            for (int i = 0; i < a.Goals.Count; i++)
            {
                Assert.AreEqual(a.Goals[i].Kind, b.Goals[i].Kind);
                Assert.AreEqual(a.Goals[i].Spot, b.Goals[i].Spot);
                Assert.AreEqual(a.Goals[i].ItemId, b.Goals[i].ItemId);
                Assert.AreEqual(a.Goals[i].Count, b.Goals[i].Count);
            }
        }
    }
}

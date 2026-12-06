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

            Assert.GreaterOrEqual(lib.Roots.Count, 30);
            Assert.AreEqual(lib.Roots.Count, lib.Roots.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            foreach (string tag in new[] { "river", "stream", "bridge", "path", "farm", "clearing", "trees", "fort", "cave" })
                Assert.IsNotNull(lib.FindPlace(tag), $"Missing place entry for '{tag}'");
            Assert.AreEqual("fuerte de {root}", lib.FindPlace("fort").Name);
            var fortMap = lib.FindMap("bosque_fortaleza");
            Assert.IsNotNull(fortMap, "Missing bosque_fortaleza map recipe");
            Assert.AreEqual("forest", fortMap.Biome);
            foreach (string tag in new[] { "path", "trees", "rocks", "clearing", "fort" })
                Assert.IsTrue(fortMap.Provides.Contains(tag, StringComparer.OrdinalIgnoreCase),
                    $"bosque_fortaleza missing tag '{tag}'");

            var carpObj = lib.FindObject("carpa_dorada");
            Assert.IsNotNull(carpObj);
            Assert.AreEqual(4, carpObj.Rarity);
            var carpTpl = lib.FindTemplate("carpa_dorada");
            Assert.IsNotNull(carpTpl);
            Assert.AreEqual(2, carpTpl.Weight);
            Assert.AreEqual(2.0, carpTpl.Pay, 1e-9);

            Assert.GreaterOrEqual(lib.Templates.Count(t => t.Type == ErrandType.Hunt), 4);
            Assert.GreaterOrEqual(lib.Templates.Count(t => t.Type == ErrandType.Gather), 5);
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

                var requiredTags = RequiredTagsFor(lib, t);

                foreach (var rank in t.Ranks)
                {
                    var seenDistances = new HashSet<ErrandDistance>();
                    var seenMaps = new HashSet<string>();

                    for (int seed = 0; seed < 300; seed++)
                    {
                        var a = lib.Generate(t.Id, rank, seed);
                        var b = lib.Generate(t.Id, rank, seed);

                        AssertErrandsEqual(a, b);
                        AssertNoPlaceholdersLeft(a, t.Id);

                        Assert.IsNotNull(a.Zone);
                        Assert.AreEqual(a.Zone.MapId, a.MapId);
                        Assert.AreEqual(a.Zone.Distance, a.Distance);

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
        public void RealLibraryGeneratesValidSharedZonesPerTemplate()
        {
            var lib = RealLibrary();

            foreach (var t in lib.Templates)
            {
                var requiredTags = RequiredTagsFor(lib, t);
                var zones = new List<ErrandZone>();
                int generated = 0;
                bool sawCreate = false, sawReuse = false;

                foreach (var rank in t.Ranks)
                {
                    for (int seed = 0; seed < 300; seed++)
                    {
                        int before = zones.Count;
                        var e = lib.Generate(t.Id, rank, seed, zones);
                        generated++;
                        if (zones.Count > before) sawCreate = true;
                        else sawReuse = true;

                        AssertNoPlaceholdersLeft(e, t.Id);
                        Assert.IsNotNull(e.Zone);
                        Assert.AreEqual(e.Zone.MapId, e.MapId);
                        Assert.AreEqual(e.Zone.Distance, e.Distance);

                        var map = lib.FindMap(e.Zone.MapId);
                        Assert.IsNotNull(map);
                        Assert.AreEqual(map.Biome, e.Biome);
                        foreach (string tag in requiredTags)
                            Assert.IsTrue(map.Provides.Contains(tag, StringComparer.OrdinalIgnoreCase),
                                $"Zone map '{map.Id}' missing tag '{tag}' for '{t.Id}'");
                    }
                }

                Assert.IsTrue(sawCreate, $"Template '{t.Id}' never created a zone");
                Assert.IsTrue(sawReuse, $"Template '{t.Id}' never reused a zone");
                Assert.AreEqual(zones.Count, zones.Select(z => z.Id).Distinct().Count(), $"Duplicate zone Ids for '{t.Id}'");
                Assert.AreEqual(zones.Count, zones.Select(z => z.Root).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                    $"Duplicate zone roots for '{t.Id}'");
                Assert.AreEqual(generated, zones.Sum(z => z.Uses), $"Zone Uses mismatch for '{t.Id}'");
            }
        }

        [Test]
        public void ZoneReuseKeepsNameMapSeedAndDistance()
        {
            var lib = RealLibrary();
            var zones = new List<ErrandZone>();
            var snapshots = new Dictionary<int, ErrandZone>();
            bool reused = false;

            for (int seed = 0; seed < 100 && !reused; seed++)
            {
                int before = zones.Count;
                var e = lib.Generate("goblins_granero", Rank.F, seed, zones);
                if (zones.Count > before)
                {
                    snapshots[e.Zone.Id] = CloneZone(e.Zone);
                }
                else
                {
                    reused = true;
                    var original = snapshots[e.Zone.Id];
                    Assert.AreEqual(original.Root, e.Zone.Root);
                    Assert.AreEqual(original.MapId, e.Zone.MapId);
                    Assert.AreEqual(original.Seed, e.Zone.Seed);
                    Assert.AreEqual(original.Distance, e.Zone.Distance);
                    Assert.AreEqual(original.MapId, e.MapId);
                    Assert.AreEqual(original.Distance, e.Distance);
                    Assert.Greater(e.Zone.Uses, original.Uses);
                }
            }

            Assert.IsTrue(reused, "Expected at least one zone reuse within 100 seeds");
        }

        [Test]
        public void MaxZonesUsableForcesReuse()
        {
            string json = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'lena', 'One': 'leño', 'Many': 'leños', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': ['trees'] }],
              'Roots': ['Sauce', 'Fresno', 'Aliso', 'Bruma', 'Cardo', 'Espino', 'Roble'],
              'Places': [{ 'Tag': 'trees', 'Name': 'bosque de {root}' }],
              'Errands': [{
                'Id': 't1',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': ['trees'],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'lena', 'Min': 1, 'Max': 2 }],
                'Titles': ['Leña del {@trees}'],
                'Bodies': ['Trae {lena} de {@zone}.']
              }]
            }".Replace('\'', '"');

            var lib = ErrandLibrary.Parse(new[] { json });
            var zones = new List<ErrandZone>();
            for (int i = 0; i < ErrandTuning.MaxZones; i++)
                zones.Add(new ErrandZone { Id = i + 1, Root = lib.Roots[i], MapId = "m1", Seed = 100 + i, Distance = ErrandDistance.Near, Uses = 1 });

            for (int seed = 0; seed < 50; seed++)
            {
                var e = lib.Generate("t1", Rank.F, seed, zones);
                Assert.AreEqual(ErrandTuning.MaxZones, zones.Count);
                Assert.IsTrue(zones.Any(z => z.Id == e.Zone.Id));
            }
            Assert.AreEqual(ErrandTuning.MaxZones + 50, zones.Sum(z => z.Uses));
        }

        [Test]
        public void SyntheticPlaceTagsFilterMapsAndValidateInParse()
        {
            string bridgeJson = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco', 'Many': 'sacos', 'Rarity': 0, 'Needs': [] }],
              'Maps': [
                { 'Id': 'm_plain', 'Biome': 'forest', 'Provides': ['path'] },
                { 'Id': 'm_bridge', 'Biome': 'forest', 'Provides': ['path', 'bridge'] }
              ],
              'Roots': ['Sauce', 'Fresno'],
              'Places': [{ 'Tag': 'bridge', 'Name': 'puente de {root}' }],
              'Errands': [{
                'Id': 't_bridge',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': ['path'],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'saco', 'Min': 1, 'Max': 1 }],
                'Titles': ['Aviso'],
                'Bodies': ['Cruza el {@bridge} y trae {saco}.']
              }]
            }".Replace('\'', '"');

            var bridgeLib = ErrandLibrary.Parse(new[] { bridgeJson });
            Assert.AreEqual(2, bridgeLib.CompatibleMaps("t_bridge").Count);

            var zonesWithPlain = new List<ErrandZone>
            {
                new ErrandZone { Id = 1, Root = "Sauce", MapId = "m_plain", Seed = 7, Distance = ErrandDistance.Near, Uses = 1 }
            };
            for (int seed = 0; seed < 100; seed++)
            {
                var a = bridgeLib.Generate("t_bridge", Rank.F, seed);
                Assert.AreEqual("m_bridge", a.MapId);
                StringAssert.Contains("puente de ", a.Body);

                var b = bridgeLib.Generate("t_bridge", Rank.F, seed, zonesWithPlain);
                Assert.AreEqual("m_bridge", b.MapId);
            }

            string incompatibleCombo = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco', 'Many': 'sacos', 'Rarity': 0, 'Needs': [] }],
              'Maps': [
                { 'Id': 'm_bridge', 'Biome': 'forest', 'Provides': ['bridge'] },
                { 'Id': 'm_cave', 'Biome': 'cave', 'Provides': ['cave'] }
              ],
              'Roots': ['Sauce'],
              'Places': [
                { 'Tag': 'bridge', 'Name': 'puente de {root}' },
                { 'Tag': 'cave', 'Name': 'cueva de {root}' }
              ],
              'Errands': [{
                'Id': 't_imposible',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': [],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'saco', 'Min': 1, 'Max': 1 }],
                'Titles': ['En el {@bridge}', 'Simple'],
                'Bodies': ['Entra a la {@cave} por {saco}.', 'Trae {saco}.']
              }]
            }".Replace('\'', '"');

            var exCombo = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { incompatibleCombo }));
            StringAssert.Contains("t_imposible", exCombo.Message);

            string unknownPlace = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco', 'Many': 'sacos', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': ['path'] }],
              'Roots': ['Sauce'],
              'Places': [{ 'Tag': 'path', 'Name': 'camino de {root}' }],
              'Errands': [{
                'Id': 't_volcan',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Needs': [],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'saco', 'Min': 1, 'Max': 1 }],
                'Titles': ['Aviso'],
                'Bodies': ['Cerca del {@volcano} hay {saco}.']
              }]
            }".Replace('\'', '"');

            var exVolcano = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { unknownPlace }));
            StringAssert.Contains("t_volcan", exVolcano.Message);

            string badWeight = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco', 'Many': 'sacos', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Roots': ['Sauce'],
              'Errands': [{
                'Id': 't_peso_cero',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Distances': ['near'],
                'Weight': 0,
                'Goals': [{ 'Do': 'bring', 'Item': 'saco', 'Min': 1, 'Max': 1 }],
                'Titles': ['Aviso'],
                'Bodies': ['Trae {saco}.']
              }]
            }".Replace('\'', '"');

            var exWeight = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { badWeight }));
            StringAssert.Contains("t_peso_cero", exWeight.Message);

            string placeWithoutRoot = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco', 'Many': 'sacos', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Roots': ['Sauce'],
              'Places': [{ 'Tag': 'bridge', 'Name': 'puente viejo' }],
              'Errands': []
            }".Replace('\'', '"');

            var exPlace = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { placeWithoutRoot }));
            StringAssert.Contains("bridge", exPlace.Message);

            string noRoots = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco', 'Many': 'sacos', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Errands': [{
                'Id': 't_sin_raices',
                'Type': 'gather',
                'Ranks': 'F',
                'Signers': ['s1'],
                'Distances': ['near'],
                'Goals': [{ 'Do': 'bring', 'Item': 'saco', 'Min': 1, 'Max': 1 }],
                'Titles': ['Aviso'],
                'Bodies': ['Trae {saco}.']
              }]
            }".Replace('\'', '"');

            var exNoRoots = Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { noRoots }));
            StringAssert.Contains("t_sin_raices", exNoRoots.Message);
        }

        [Test]
        public void DeterminismWithEqualZoneLists()
        {
            var lib = RealLibrary();
            var initial = new[]
            {
                new ErrandZone { Id = 1, Root = "Sauce", MapId = "bosque_granja", Seed = 42, Distance = ErrandDistance.Near, Uses = 2 },
                new ErrandZone { Id = 2, Root = "Vado Gris", MapId = "bosque_rio", Seed = 99, Distance = ErrandDistance.Medium, Uses = 1 }
            };
            var zonesA = initial.Select(CloneZone).ToList();
            var zonesB = initial.Select(CloneZone).ToList();

            for (int seed = 0; seed < 20; seed++)
            {
                var a = seed % 2 == 0
                    ? lib.Generate("goblins_granero", Rank.F, seed, zonesA)
                    : lib.Roll(Rank.F, seed, zonesA);
                var b = seed % 2 == 0
                    ? lib.Generate("goblins_granero", Rank.F, seed, zonesB)
                    : lib.Roll(Rank.F, seed, zonesB);

                AssertErrandsEqual(a, b);
                AssertZoneListsEqual(zonesA, zonesB);
            }
        }

        [Test]
        public void ParseThrowsWhenNoMapProvidesObjectNeeds()
        {
            string json = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Pescador' }],
              'Objects': [{ 'Id': 'pez', 'One': 'pez', 'Many': 'peces', 'Rarity': 0, 'Needs': ['river'] }],
              'Maps': [{ 'Id': 'desierto', 'Biome': 'desert', 'Provides': ['sand'] }],
              'Roots': ['Sauce'],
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
              'Roots': ['Sauce'],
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
              'Roots': ['Sauce'],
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
              'Roots': ['Sauce'],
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
              'Roots': ['Sauce'],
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
            Assert.AreEqual(130, ErrandTuning.RewardFor(Rank.F, ErrandDistance.Medium, 1.0));
            Assert.AreEqual(180, ErrandTuning.RewardFor(Rank.F, ErrandDistance.Far, 1.0));

            string json = @"{
              'Signers': [{ 'Id': 's1', 'Name': 'Vecino' }],
              'Objects': [{ 'Id': 'saco', 'One': 'saco de grano', 'Many': 'sacos de grano', 'Rarity': 0, 'Needs': [] }],
              'Maps': [{ 'Id': 'm1', 'Biome': 'forest', 'Provides': [] }],
              'Roots': ['Sauce'],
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

            Assert.AreEqual(130, med.Reward);
            Assert.AreEqual("Trae 1 saco de grano.", med.Body);
            Assert.AreEqual(180, far.Reward);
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

        [Test]
        public void CazaTemplatesLoadAndGenerateOnEveryCompatibleMapAcrossTwentySeeds()
        {
            var lib = RealLibrary();
            Assert.IsNotNull(lib.FindSigner("curtidor_bruno"));
            Assert.IsNotNull(lib.FindSigner("sastra_elda"));
            Assert.IsNotNull(lib.FindObject("cuero"));
            Assert.IsNotNull(lib.FindObject("lana"));

            string[] cazaIds = { "cuero_para_curtidor", "lana_para_sastra", "pieles_del_noble", "cueva_de_lobos", "lana_fina_encargo" };
            foreach (string id in cazaIds)
            {
                var t = lib.FindTemplate(id);
                Assert.IsNotNull(t, $"Missing template '{id}' from caza.json");
                var maps = lib.CompatibleMaps(id);
                Assert.IsNotEmpty(maps, $"Template '{id}' has no compatible maps");

                foreach (var map in maps)
                {
                    // Populate MaxZones entries for this single compatible map so Generate is guaranteed to pick it on every seed.
                    var pinnedZones = new List<ErrandZone>(ErrandTuning.MaxZones);
                    for (int z = 0; z < ErrandTuning.MaxZones; z++)
                    {
                        pinnedZones.Add(new ErrandZone
                        {
                            Id = z + 1,
                            Root = lib.Roots[z % lib.Roots.Count],
                            MapId = map.Id,
                            Seed = z + 1,
                            Distance = t.Distances[z % t.Distances.Count],
                            Uses = 0
                        });
                    }

                    foreach (var rank in t.Ranks)
                    {
                        for (int seed = 0; seed < 20; seed++)
                        {
                            var errand = lib.Generate(id, rank, seed, pinnedZones);
                            Assert.AreEqual(map.Id, errand.MapId, $"{id} {map.Id} seed={seed}");
                            AssertNoPlaceholdersLeft(errand, id);
                            Assert.AreEqual(t.Goals.Count, errand.Goals.Count, $"{id} {map.Id} seed={seed}");

                            for (int g = 0; g < t.Goals.Count; g++)
                            {
                                var def = t.Goals[g];
                                var rolled = errand.Goals[g];
                                Assert.AreEqual(def.Kind, rolled.Kind);
                                if (def.Kind == ErrandGoalKind.Clear)
                                {
                                    int expected = errand.Enemies.Where(e => e.Spot == def.Target).Sum(e => e.Count);
                                    Assert.AreEqual(def.Target, rolled.Spot);
                                    Assert.AreEqual(expected, rolled.Count);
                                }
                                else
                                {
                                    Assert.AreEqual(def.Item, rolled.ItemId);
                                    Assert.That(rolled.Count, Is.InRange(def.Min, def.Max));
                                }
                            }
                        }
                    }
                }
            }

            string invalidGameJson = @"{
              ""Signers"": [{ ""Id"": ""s1"", ""Name"": ""Signer"" }],
              ""Objects"": [{ ""Id"": ""madera"", ""One"": ""tronco"", ""Many"": ""troncos"", ""Rarity"": 0, ""Needs"": [] }],
              ""Maps"": [{ ""Id"": ""m1"", ""Biome"": ""forest"", ""Provides"": [""trees""] }],
              ""Roots"": [""Valle""],
              ""Places"": [],
              ""Errands"": [{
                ""Id"": ""bad_game"", ""Type"": ""hunt"", ""Ranks"": ""F"", ""Signers"": [""s1""],
                ""Needs"": [""trees""], ""Distances"": [""near""], ""Pay"": 1.0,
                ""Enemies"": [{ ""Species"": ""wolf"", ""At"": ""patrol"", ""Min"": 1, ""Max"": 1 }],
                ""Goals"": [{ ""Do"": ""game"", ""Item"": ""madera"", ""Min"": 2, ""Max"": 3 }],
                ""Titles"": [""T1"", ""T2"", ""T3""], ""Bodies"": [""B1"", ""B2"", ""B3""]
              }]
            }";
            Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { invalidGameJson }));
        }

        static HashSet<string> RequiredTagsFor(ErrandLibrary lib, ErrandTemplate t)
        {
            var required = new HashSet<string>(t.Needs, StringComparer.OrdinalIgnoreCase);
            foreach (var g in t.Goals)
                if (g.Kind == ErrandGoalKind.Bring || g.Kind == ErrandGoalKind.Repair || g.Kind == ErrandGoalKind.Game)
                    foreach (string tag in lib.FindObject(g.Item).Needs)
                        required.Add(tag);
            return required;
        }

        static void AssertNoPlaceholdersLeft(Errand e, string templateId)
        {
            Assert.IsFalse(e.Title.Contains("{") || e.Title.Contains("}") || e.Title.Contains("@"),
                $"Unresolved placeholder in title of '{templateId}': {e.Title}");
            Assert.IsFalse(e.Body.Contains("{") || e.Body.Contains("}") || e.Body.Contains("@"),
                $"Unresolved placeholder in body of '{templateId}': {e.Body}");
        }

        static ErrandZone CloneZone(ErrandZone z) =>
            new ErrandZone { Id = z.Id, Root = z.Root, MapId = z.MapId, Seed = z.Seed, Distance = z.Distance, Uses = z.Uses };

        static void AssertZonesEqual(ErrandZone a, ErrandZone b)
        {
            Assert.AreEqual(a == null, b == null);
            if (a == null) return;
            Assert.AreEqual(a.Id, b.Id);
            Assert.AreEqual(a.Root, b.Root);
            Assert.AreEqual(a.MapId, b.MapId);
            Assert.AreEqual(a.Seed, b.Seed);
            Assert.AreEqual(a.Distance, b.Distance);
            Assert.AreEqual(a.Uses, b.Uses);
        }

        static void AssertZoneListsEqual(IReadOnlyList<ErrandZone> a, IReadOnlyList<ErrandZone> b)
        {
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) AssertZonesEqual(a[i], b[i]);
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
            AssertZonesEqual(a.Zone, b.Zone);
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    /// <summary>The armour maps on disk: one file per picture, and Editor/ArmourSharedMaps.txt for the names that share it.</summary>
    public class ArmourMapsTests
    {
        static string Assets => UnityEngine.Application.dataPath;
        static string Maps => Path.Combine(Assets, "Resources", "Armaduras", "texturas");
        static string MapFile(string name) => Path.Combine(Maps, name + ".png");

        // name -> the kept file, as ArmourImport reads it
        static List<(string name, string kept)> Shared() =>
            File.ReadAllLines(Path.Combine(Assets, "Editor", "ArmourSharedMaps.txt"))
                .Where(line => line.IndexOf(':') > 0 && line[0] != '#')
                .SelectMany(line => line.Substring(line.IndexOf(':') + 1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(name => (name, line.Substring(0, line.IndexOf(':')))))
                .ToList();

        [Test]
        public void EverySharedNameLeadsToAFileOfItsOwnKind()
        {
            var shared = Shared();
            Assert.IsNotEmpty(shared);
            CollectionAssert.AllItemsAreUnique(shared.Select(s => s.name));
            foreach (var (name, kept) in shared)
            {
                Assert.IsTrue(File.Exists(MapFile(kept)), $"{name} uses {kept}.png, which is not there");
                Assert.IsFalse(File.Exists(MapFile(name)), $"{name}.png has its own file: take it off ArmourSharedMaps.txt, or delete the copy");
                // the import settings go by the ending: a normal map read as a colour would look wrong
                Assert.AreEqual(kept.Substring(kept.LastIndexOf('_')), name.Substring(name.LastIndexOf('_')), name);
            }
        }

        [Test]
        public void EveryMapTheGameLoadsByNameIsOnDisk()
        {
            var names = Directory.GetFiles(Path.Combine(Assets, "Scripts"), "*.cs", SearchOption.AllDirectories)
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), "\"Armaduras/texturas/(\\w+_(?:base|ms|nor))\"").Cast<Match>())
                .Select(match => match.Groups[1].Value).Distinct().ToList();
            Assert.IsNotEmpty(names);
            Assert.IsEmpty(names.Where(name => !File.Exists(MapFile(name))));
        }

        [Test]
        public void NoArmourMapIsStoredTwice()
        {
            var copies = new List<string>();
            using (var sha = SHA256.Create())
                foreach (var sameSize in new DirectoryInfo(Maps).GetFiles("*.png").GroupBy(f => f.Length).Where(g => g.Count() > 1))
                    foreach (var same in sameSize.GroupBy(f => Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(f.FullName)))).Where(g => g.Count() > 1))
                        copies.Add(string.Join(" = ", same.Select(f => f.Name)));
            Assert.IsEmpty(copies, "Keep one and list the others in Editor/ArmourSharedMaps.txt: " + string.Join("; ", copies));
        }
    }
}

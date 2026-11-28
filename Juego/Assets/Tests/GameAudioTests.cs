using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public class GameAudioTests
{
    // A key with no file is silent in the game (or falls back to a synthesized sound) without any error: catch it here.
    [Test]
    public void EveryKeyHasItsFirstFile()
    {
        var missing = new List<string>();
        var seen = new HashSet<string>();
        foreach (var (folder, keys) in Snd.Folders)
            foreach (var key in keys)
            {
                Assert.IsTrue(seen.Add(key), $"The key {key} is listed twice");
                string file = Path.Combine(Application.dataPath, "Resources", Snd.PathOf(folder, key, 1) + ".ogg");
                if (!File.Exists(file)) missing.Add(file);
            }
        Assert.IsEmpty(missing, "Keys without a file under Resources/Sonido: " + string.Join(", ", missing));
    }

    [Test]
    public void EveryElementAndWeaponFamilyMapsToAListedKey()
    {
        var listed = new HashSet<string>();
        foreach (var (_, keys) in Snd.Folders) listed.UnionWith(keys);
        foreach (AdventurersGuild.Core.Element e in System.Enum.GetValues(typeof(AdventurersGuild.Core.Element)))
        {
            Assert.Contains(Snd.CastOf(e), new List<string>(listed));
            Assert.Contains(Snd.ImpactOf(e), new List<string>(listed));
        }
        foreach (AdventurersGuild.Core.WeaponFamily f in System.Enum.GetValues(typeof(AdventurersGuild.Core.WeaponFamily)))
            Assert.Contains(Snd.SwingOf(f), new List<string>(listed));
    }
}

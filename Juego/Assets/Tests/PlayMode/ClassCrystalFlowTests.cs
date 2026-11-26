using System.Collections;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// New character -> summoning circle with no class -> vocation crystal -> class menu; NPCs walk there on their own.
public class ClassCrystalFlowTests : GuildSceneFixture
{
    [UnityTest, Timeout(120000)]
    public IEnumerator ANewCharacterArrivesUnarmedAndVerifiesAtTheCrystal()
    {
        GuildBootstrap.NpcsArriveVerified = false;
        Game.OpenCreator(fromPause: false);
        Game.ConfirmCreateCharacterForTest("Aria");
        yield return null;

        var guild = Game.Guild;
        Assert.IsTrue(guild.ClassPending);
        Assert.IsNull(guild.PlayerGear.MainHand);
        Vector3 from = Game.PlayerPositionForClassTest - GuildHall.Circle;
        Assert.Less(new Vector2(from.x, from.z).magnitude, 0.5f, "the player arrives on the summoning circle");
        Assert.IsEmpty(guild.Adventurers, "nobody else arrives before the player verifies a class");
        yield return Shot("clase_tutorial");

        Game.OpenClassMenuForTest();
        Assert.IsTrue(Game.ClassMenuShown);
        Game.SelectClassForTest(AdventurerClass.Warrior);
        yield return Shot("clase_menu_guerrero");
        Game.SelectClassForTest(AdventurerClass.Knight);
        yield return Shot("clase_menu_caballero");
        Game.AskClassForTest();
        yield return Shot("clase_menu_confirmar");
        Game.ConfirmClassForTest();
        Assert.IsFalse(guild.ClassPending);
        Assert.AreEqual(AdventurerClass.Knight, guild.PlayerClass);
        Assert.IsNotNull(guild.PlayerGear.OffHand);
        yield return Shot("clase_menu_puntos");
        Game.FinishClassMenuForTest();
        Assert.IsFalse(Game.ClassMenuShown);
        Game.OpenClassMenuForTest();
        Assert.IsFalse(Game.ClassMenuShown, "the crystal does not offer a second choice");

        Assert.IsNotEmpty(guild.Adventurers, "the others arrive after the player's class");
        Assert.IsTrue(guild.Adventurers.All(a => a.ClassPending && a.MainHand == null), "with no class either");
        float until = Time.time + 60f;
        Time.timeScale = 4f;
        while (guild.Adventurers.Any(a => a.ClassPending) && Time.time < until) yield return null;
        Time.timeScale = 1f;
        string stuck = string.Join("; ", Object.FindObjectsByType<AdventurerNpc>().Where(n => n.Data.ClassPending)
            .Select(n => $"{n.Data.Name} {n.Current} at {n.transform.position}, crystal {GuildHall.CrystalSpot}"));
        Assert.IsTrue(guild.Adventurers.All(a => !a.ClassPending && a.MainHand != null), "every NPC walked to the crystal and verified: " + stuck);
    }

    // A picture of the game view for the gallery; batch runs without a view skip it.
    static IEnumerator Shot(string name)
    {
        if (Application.isBatchMode) yield break; // before the wait: batch mode never reaches the end of a frame
        yield return new WaitForEndOfFrame();
        var picture = ScreenCapture.CaptureScreenshotAsTexture();
        string folder = Path.Combine(Application.dataPath, "../Logs/screenshots/clase");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
        Object.Destroy(picture);
    }
}

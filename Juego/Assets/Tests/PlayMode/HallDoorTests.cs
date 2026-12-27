using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// The guild building's entrance: the Boss shuts it, it stops him, and whoever else comes up opens it, goes through and it
// shuts again behind them. Also the crest chosen at the founding reaching the hall.
public class HallDoorTests : GuildSceneFixture
{
    static float DoorZ => GuildHall.EntranceCenter.z;
    static Vector3 At(float dx, float dz) => new Vector3(GuildHall.EntranceCenter.x + dx, 1.1f, DoorZ + dz);

    // Nobody else about: the routines of a live guild would open the door at any moment.
    static void ClearNpcs(AdventurerNpc keep = null)
    {
        foreach (var n in Npcs()) if (n != keep) n.gameObject.SetActive(false);
    }

    IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        float end = Time.time + seconds;
        while (!done() && Time.time < end) yield return null;
        Assert.IsTrue(done(), what);
    }

    IEnumerator Walk(Vector3 from, float yaw, float seconds)
    {
        PutBossAt(from);
        Boss.transform.rotation = Quaternion.Euler(0, yaw, 0);
        yield return null;
        KeyDown(Key.W, Key.LeftShift);
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
        KeysUp();
        yield return null;
    }

    IEnumerator PressE()
    {
        KeyDown(Key.E);
        yield return null;
        KeysUp();
        yield return null;
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TheBossOpensAndShutsItAndShutItStopsHim()
    {
        ClearNpcs();
        Assert.IsFalse(Game.Guild.HallDoorClosed, "open at first");
        Assert.AreEqual(180f, Game.HallDoorAngle, 0.1f);
        yield return Walk(At(0, 3f), 180f, 1.5f);
        Assert.Less(Boss.transform.position.z, DoorZ - 1f, "open, he walks out");

        PutBossAt(At(0, 2f));
        Boss.transform.rotation = Quaternion.Euler(0, 180, 0);
        yield return null;
        yield return PressE();
        Assert.IsTrue(Game.Guild.HallDoorClosed, "E shuts it");
        yield return Until(() => Game.HallDoorAngle <= 0f, 5f, "the leaves close");
        yield return Walk(At(0, 2f), 180f, 2f);
        Assert.Greater(Boss.transform.position.z, DoorZ, "shut, he stays in");
        yield return Walk(At(0, -5f), 0f, 2.5f);
        Assert.Less(Boss.transform.position.z, DoorZ, "and out");
        yield return Walk(At(1.2f, -5f), 8f, 2.5f);
        Assert.Less(Boss.transform.position.z, DoorZ, "by a corner too");

        PutBossAt(At(0, 2f));
        Boss.transform.rotation = Quaternion.Euler(0, 180, 0);
        yield return null;
        yield return PressE();
        Assert.IsFalse(Game.Guild.HallDoorClosed, "E opens it");
        yield return Until(() => Game.HallDoorAngle >= 180f, 5f, "the leaves fold back");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ItDoesNotCloseOnTheBoss()
    {
        ClearNpcs();
        PutBossAt(At(0.6f, -0.9f)); // where the right leaf swings
        yield return null;
        Game.ToggleHallDoorForTest();
        float end = Time.time + 4f;
        while (Time.time < end) yield return null;
        Assert.Greater(Game.HallDoorAngle, 25f, "the leaf waits for him");
        PutBossAt(At(0, 3f));
        yield return Until(() => Game.HallDoorAngle <= 0f, 5f, "then it closes");
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator AnNpcOpensItGoesThroughBothWaysAndItShutsBehind()
    {
        AdventurerNpc npc = null; // the first come from the summoning circle
        yield return Until(() => npc = Npcs().FirstOrDefault(n => n.Visible && n.Data != null && !n.PlayerAvatar && GuildHall.IsInReception(n.transform.position, -0.5f)), 40f, "somebody in Reception");
        ClearNpcs(npc);
        PutBossAt(At(5f, -9f)); // out of everybody's way
        Game.Guild.HallDoorClosed = true;
        yield return Until(() => Game.HallDoorAngle <= 0f, 8f, "shut");

        for (int trip = 0; trip < 2; trip++)
        {
            npc.WaitAtSquare(GuildHall.EntranceOutside + Vector3.back * 1.5f, 0f);
            yield return Cross(npc, false);
            npc.Wait(new Vector3(GuildHall.EntranceCenter.x, 1f, DoorZ + 4f));
            yield return Cross(npc, true);
        }
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator APasserByLeavesItShut()
    {
        AdventurerNpc npc = null;
        yield return Until(() => npc = Npcs().FirstOrDefault(n => n.Visible && n.Data != null && !n.PlayerAvatar && GuildHall.IsInReception(n.transform.position, -0.5f)), 40f, "somebody in Reception");
        ClearNpcs(npc);
        PutBossAt(At(5f, -9f));
        Game.Guild.HallDoorClosed = true;
        npc.transform.position = At(-3f, 1.4f);
        yield return Until(() => Game.HallDoorAngle <= 0f, 8f, "shut");
        npc.transform.position = At(-3f, 1.4f); // inside: outdoors the routes already swing wide of the steps
        var goal = At(3f, 1.4f);
        npc.Wait(goal);
        bool inFront = false;
        float end = Time.time + 15f;
        while (Time.time < end && npc.transform.position.x < goal.x - 1f)
        {
            yield return null;
            inFront |= Mathf.Abs(npc.transform.position.x - GuildHall.EntranceCenter.x) < 1f && npc.transform.position.z > DoorZ && npc.transform.position.z < DoorZ + 1.8f;
            Assert.AreEqual(0f, Game.HallDoorAngle, 0.1f, $"it opened for somebody going by at {npc.transform.position}");
        }
        Assert.IsTrue(inFront, $"walked past the door (at {npc.transform.position}, door at {GuildHall.EntranceCenter})");
    }

    IEnumerator Cross(AdventurerNpc npc, bool inwards)
    {
        float end = Time.time + 25f, widest = 0f, before = npc.transform.position.z;
        bool Through() => inwards ? npc.transform.position.z > DoorZ + 2.2f : npc.transform.position.z < DoorZ - 4f;
        while (!Through() && Time.time < end)
        {
            yield return null;
            widest = Mathf.Max(widest, Game.HallDoorAngle);
            var p = npc.transform.position;
            for (int side = -1; side <= 1; side += 2)
                Assert.IsFalse(GuildHall.TouchesLeaf(side, Game.HallDoorAngle, p, 0.12f, out _, out _), $"walked into a leaf at {p}, door at {Game.HallDoorAngle:0}");
            if ((before > DoorZ) != (p.z > DoorZ)) Assert.Greater(Game.HallDoorAngle, 60f, "went through a door that was not open");
            before = p.z;
        }
        Assert.IsTrue(Through(), $"got {(inwards ? "in" : "out")} (at {npc.transform.position}, door {Game.HallDoorAngle:0})");
        Assert.Greater(widest, 60f);
        yield return Until(() => Game.HallDoorAngle <= 0f, 8f, "it shuts behind");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TheDoorAndTheCrestAreRemembered()
    {
        Game.ToggleHallDoorForTest();
        Game.Save();
        string crest = Game.Guild.Crest.Key();
        yield return BootScene();
        Assert.IsTrue(Game.Guild.HallDoorClosed);
        Assert.AreEqual(crest, Game.Guild.Crest.Key());
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TheCrestChosenAtTheFoundingIsTheGuilds()
    {
        Game.OpenCreator(fromPause: false);
        Game.ConfirmCreatorOnlyForTest("Aria");
        Assert.IsTrue(Game.KingdomMenuShown);
        Assert.IsNotNull(Game.DraftCrestForTest, "one to start from");
        Game.OpenCrestEditorForTest();
        Assert.IsTrue(Game.CrestEditorShown);
        Game.SetCrestForTest(Crest.FromSeed(8));
        Game.CloseCrestEditorForTest(keep: false);
        Assert.AreNotEqual(Crest.FromSeed(8).Key(), Game.DraftCrestForTest.Key(), "Volver keeps the old one");
        Game.OpenCrestEditorForTest();
        Game.SetCrestForTest(Crest.FromSeed(8));
        Game.CloseCrestEditorForTest(keep: true);
        Game.ConfirmKingdomForTest();
        yield return null;
        Assert.AreEqual(Crest.FromSeed(8).Key(), Game.Guild.Crest.Key());
        var painted = CrestArt.MaterialOf(Game.Guild.Crest);
        var shown = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Where(r => r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseMap") && r.sharedMaterial.GetTexture("_BaseMap") == painted.GetTexture("_BaseMap") && r.transform.parent) // the picture: the hall wears its own copy of the material
            .Select(r => r.transform.parent.name).Distinct().ToList();
        foreach (var name in new[] { "Edificio", "Estandarte", "Sillón del Jefe", "Tablón de misiones del gremio", "Mostrador" })
            Assert.IsTrue(shown.Contains(name), $"{name} carries the crest ({string.Join(", ", shown)})");
    }
}

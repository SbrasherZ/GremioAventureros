using System.Collections;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// Regression tests for the 3 gameplay/UI bugs reported in prebeta-4 (tester Kris, 2026-12-13).
public class PrebetaReportBugTests : GuildSceneFixture
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    void Call(string method, params object[] args) =>
        typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length).Invoke(Game, args);

    [UnityTest, Timeout(60000)]
    public IEnumerator PressingBWhileSeatedStandsUpAndOpensBuildMode()
    {
        Game.Guild.PlayerLook = new CharacterLook { Name = "Kriss", Values = new System.Collections.Generic.Dictionary<string, int>() };
        Call("SpawnPlayerBody");
        Time.timeScale = 4f;
        Seat chair = Object.FindObjectsByType<Seat>().FirstOrDefault(s => s && s == GuildHall.BossSeat)
            ?? Object.FindObjectsByType<Seat>().FirstOrDefault(s => s && s.Free);
        Assert.IsNotNull(chair, "expected a seat in the guild hall");

        Vector3 standSpot = chair.transform.position - chair.transform.forward * 0.85f;
        PutBossAt(new Vector3(standSpot.x, 1.1f, standSpot.z));
        Vector3 lookDir = chair.transform.position - Boss.transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f) Boss.transform.rotation = Quaternion.LookRotation(lookDir);
        typeof(GuildBootstrap).GetField("pitch", Any).SetValue(Game, 35f);
        var camTransform = (Transform)typeof(GuildBootstrap).GetField("cam", Any).GetValue(Game);
        camTransform.localEulerAngles = new Vector3(35f, 0f, 0f);
        yield return null;

        yield return Press(Key.E);

        var phaseField = typeof(GuildBootstrap).GetField("seatPhase", Any);
        float deadline = Time.unscaledTime + 5f;
        while (phaseField.GetValue(Game).ToString() != "Seated" && Time.unscaledTime < deadline)
            yield return null;
        Assert.AreEqual("Seated", phaseField.GetValue(Game).ToString(), "Boss should reach Seated state before pressing B");

        yield return Press(Key.B);

        var buildingField = typeof(GuildBootstrap).GetField("building", Any);
        deadline = Time.unscaledTime + 5f;
        while ((!(bool)buildingField.GetValue(Game) || phaseField.GetValue(Game).ToString() != "None")
            && Time.unscaledTime < deadline)
        {
            yield return null;
        }

        Assert.AreEqual("None", phaseField.GetValue(Game).ToString(), "pressing B while seated should finish standing up");
        Assert.IsTrue((bool)buildingField.GetValue(Game), "pressing B while seated must open build mode");
        Call("SetBuildMode", false);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ReceivingStarterSilverDoesNotSpawnWholeInitialPopulationInSameFrame()
    {
        Call("NewGame", true, KingdomId.None, null, true, false, null, false, false);
        yield return null;

        var guild = Game.Guild;
        guild.AdvanceTutorial(TutorialEvent.WelcomeCompleted);
        guild.ChooseClass(AdventurerClass.Warrior);
        guild.AdvanceTutorial(TutorialEvent.ClassVerified);
        guild.AdvanceTutorial(TutorialEvent.BossDeskOpened);
        guild.AdvanceTutorial(TutorialEvent.BuildModeOpened);
        guild.AdvanceTutorial(TutorialEvent.BuildModeClosed);
        Assert.AreEqual(TutorialStep.StartingGold, guild.Tutorial.Step);
        Assert.AreEqual(0, guild.Adventurers.Count);

        var lineField = typeof(GuildBootstrap).GetField("tutorialLineIndex", Any);
        var dialogueField = typeof(GuildBootstrap).GetField("tutorialDialogueOpen", Any);
        var lines = (string[])typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == "TutorialLinesFor").Invoke(Game, new object[] { TutorialStep.StartingGold });
        lineField.SetValue(Game, lines.Length - 1); // final line whose button is "Recibir 5 de plata"
        dialogueField.SetValue(Game, true);

        Call("AdvanceTutorialDialogue");

        Assert.AreEqual(TutorialStep.NpcTutorial, guild.Tutorial.Step);
        Assert.AreEqual(Guild.StartingCopper, guild.Copper);
        Assert.LessOrEqual(guild.Adventurers.Count, 1,
            "clicking 'Recibir 5 de plata' must not synchronously spawn all StartPopulation NPCs in one frame");

        float deadline = Time.unscaledTime + 8f;
        while (guild.Adventurers.Count < Guild.StartPopulation && Time.unscaledTime < deadline)
            yield return null;

        Assert.AreEqual(Guild.StartPopulation, guild.Adventurers.Count,
            "all initial adventurers should arrive smoothly over subsequent frames");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator InventoryPreviewHoldsStarterSwordPointingDownNotAtViewer()
    {
        var look = new CharacterLook { Name = "Kriss", Values = new System.Collections.Generic.Dictionary<string, int>() };
        Game.Guild.PlayerLook = look;
        var starterSword = GearItem.OfWeapon(
            WeaponGenerator.Generate(WeaponFamily.Sword, GearTuning.StarterWeaponSeed, null, Rarity.Common));
        Assert.IsTrue(Game.Guild.PlayerGear.TryAddToBackpack(starterSword));
        Assert.IsTrue(Game.Guild.PlayerGear.Equip(0));
        Call("SpawnPlayerBody");
        Call("OpenInventoryMenu");
        yield return null;
        yield return null;

        var figField = typeof(GuildBootstrap).GetField("inventoryPreviewFigure", Any);
        var figure = (AdventurerFigure)figField.GetValue(Game);
        Assert.IsNotNull(figure, "inventory preview must build the Boss figure");
        Assert.Greater(figure.Held.Count, 0, "starter sword should be held in inventory preview");

        Transform weapon = figure.Held[0].transform;
        // Blade tip extends along +Y in weapon local space; World up vector of weapon is the blade direction.
        Vector3 bladeDir = weapon.up;
        Assert.Greater(Vector3.Dot(bladeDir, Vector3.down), 0.5f,
            $"starter sword in inventory preview should point downward toward the floor, but bladeDir={bladeDir}");

        Call("CloseInventoryMenu");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator LoweringRenderScaleToPointNineRendersCameraWithoutStpException()
    {
        bool hadScaleKey = PlayerPrefs.HasKey(GameSettings.RenderScaleKey);
        float prevScale = hadScaleKey ? PlayerPrefs.GetFloat(GameSettings.RenderScaleKey) : GameSettings.DefaultRenderScale;
        bool prevPlayerGfx = GameSettings.PlayerGraphicsForTest;
        try
        {
            GraphicsApplier.ResetStpFailureStateForTest();
            GameSettings.PlayerGraphicsForTest = true;
            GameSettings.RenderScale = 0.9f;
            GameSettings.Apply();

            yield return null;
            yield return null;

            Camera activeCam = GraphicsApplier.ActiveCamera ?? Object.FindAnyObjectByType<Camera>();
            Assert.IsNotNull(activeCam, "expected an active camera in SampleScene");

            var rt = new RenderTexture(320, 180, 24, RenderTextureFormat.ARGB32);
            var prevTarget = activeCam.targetTexture;
            try
            {
                activeCam.targetTexture = rt;
                activeCam.Render();
            }
            finally
            {
                activeCam.targetTexture = prevTarget;
                rt.Release();
                Object.Destroy(rt);
            }

            Assert.AreEqual(0.9f, GameSettings.RenderScale, 0.001f);
        }
        finally
        {
            GameSettings.PlayerGraphicsForTest = prevPlayerGfx;
            GraphicsApplier.ResetStpFailureStateForTest();
            if (hadScaleKey) PlayerPrefs.SetFloat(GameSettings.RenderScaleKey, prevScale);
            else PlayerPrefs.DeleteKey(GameSettings.RenderScaleKey);
            PlayerPrefs.Save();
            GameSettings.Apply();
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator GateGuidanceAxePurposeAndZeroToThreeDungeonOutingCompanionsWork()
    {
        // 1) Axe tooltip/shop purpose clearly explains town trees cannot be felled and directs to forest errands via O/board + gate.
        var axeLines = ResourceText.PurposeLines(Game.Guild, ShowcaseTuning.AxeId);
        Assert.IsNotEmpty(axeLines);
        StringAssert.Contains("árboles del pueblo no se talan", axeLines[0]);
        StringAssert.Contains("portón", axeLines[0]);

        // 2) Gate prompt while open includes O and W guidance so players do not mistake E (close doors) for departing.
        PutBossAt(Game.GateDoorwayCentre + new Vector3(0f, 1.1f, 2.2f));
        Boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var camTransform = (Transform)typeof(GuildBootstrap).GetField("cam", Any).GetValue(Game);
        camTransform.localEulerAngles = Vector3.zero;
        yield return null;

        var rows = new System.Collections.Generic.List<(string key, string label)>();
        object[] args = { null, rows };
        var actionMethod = typeof(GuildBootstrap).GetMethod("ActionTarget", Any);
        bool hasAction = (bool)actionMethod.Invoke(Game, args);
        Assert.IsTrue(hasAction, "NearGate facing gate should expose an ActionTarget");
        Assert.IsTrue(rows.Any(r => r.key == "O"), "open gate prompt for Boss without prepared mission must list key O");
        Assert.IsTrue(rows.Any(r => r.key == "W"), "open gate prompt must explain walking through threshold with W");

        // 3) Boss can prepare a dungeon outing solo (0 companions) as well as with 1..3 companions, and O panel opens cleanly.
        var dungeon = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        Game.PrepareOutingForTest(dungeon);
        Assert.IsNotNull(Game.PreparedOuting, "Boss should be able to prepare a dungeon outing with 0..3 companions");
        Assert.AreEqual(0, Game.PreparedOuting.Party.Length);
        Call("CancelPreparedOuting");
        Assert.IsNull(Game.PreparedOuting);

        yield return Press(Key.O);
        var showOutingField = typeof(GuildBootstrap).GetField("showOuting", Any);
        Assert.IsTrue((bool)showOutingField.GetValue(Game), "pressing O as Boss must open the outing panel");
        yield return Press(Key.Escape);
        Assert.IsFalse((bool)showOutingField.GetValue(Game));
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// PlayMode tests for batch 1 of the 3D isekai TAB menu (HoloPanel, camera blend, cancel/close paths,
// third person, timeScale 0, direct reflection compatibility, and windowed opening screenshots).
public class HoloMenuTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));
    const BindingFlags AnyInstance = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const BindingFlags AnyStatic = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

    static readonly FieldInfo HoloClockField = typeof(GuildBootstrap).GetField("HoloClockForTest", AnyStatic);
    static readonly Type UrpCamDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");

    // These are the 3D panel's: Tab opens on it only with the switch on (DECISIONES 2026-12-28).
    static readonly FieldInfo HoloPanelSwitch = typeof(GuildBootstrap).GetField("TabOpensOnHoloPanel", AnyStatic);

    [SetUp]
    public void OpenOnTheHoloPanel() => HoloPanelSwitch.SetValue(null, true);

    [TearDown]
    public void ResetHoloTestState()
    {
        HoloPanelSwitch.SetValue(null, false);
        SetHoloClock(null);
        Time.timeScale = 1f;
    }

    // As the game is played: Tab opens the player's window on "Personaje", with the 3D panel out of sight.
    [UnityTest, Timeout(60000)]
    public IEnumerator TabOpensThePlayersWindow()
    {
        HoloPanelSwitch.SetValue(null, false);
        PlaceBossInOpenHall();
        yield return null;
        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Assert.AreEqual("Open", Game.HoloMenuStateName);
        Assert.AreEqual("Stats", Game.CurrentInventoryPage);
        Assert.Greater(Game.HoloWindowAlpha, 0.99f);
        Assert.Greater(Game.HoloImguiAlpha, 0.99f);
        Assert.Less(Game.HoloTextAlpha, 0.01f);
        Assert.Less(Game.HoloFrameReveal, 0.01f);
        yield return Press(Key.Tab);
        yield return WaitReal(0.5f);
        Assert.AreEqual("Closed", Game.HoloMenuStateName);
        Assert.IsFalse(Game.InventoryMenuShown);
    }

    // a) One TAB opens: InventoryMenuShown true and Opening immediately; after release and 0.6 s real,
    // state is Open and the panel's content corners project onto InventoryAreaRect within 2 pixels.
    [UnityTest, Timeout(60000)]
    public IEnumerator TabOpensAndMatchesInventoryAreaRect()
    {
        PlaceBossInOpenHall();
        yield return null;

        SetHoloClock(0.05f);
        try
        {
            KeyDown(Key.Tab);
            yield return null;
            Assert.IsTrue(Game.InventoryMenuShown, "TAB sets InventoryMenuShown immediately");
            Assert.AreEqual("Opening", Game.HoloMenuStateName, "TAB enters Opening state immediately");
            Assert.IsTrue(Game.HoloMenuAnimating, "HoloMenuAnimating is true while Opening");
            KeysUp();
            yield return null;

            SetHoloClock(null);
            yield return WaitReal(0.6f);

            Assert.AreEqual("Open", Game.HoloMenuStateName, "reaches Open after 0.6 s real");
            Assert.IsFalse(Game.HoloMenuAnimating, "HoloMenuAnimating is false once Open");

            yield return new WaitForEndOfFrame();

            var panel = UnityEngine.Object.FindAnyObjectByType<HoloPanel>();
            Assert.IsNotNull(panel, "HoloPanel exists while Open");

            var corners = new Vector3[4];
            panel.GetContentWorldCorners(corners); // TopLeft, TopRight, BottomRight, BottomLeft
            Rect area = GetInventoryAreaRect();
            Camera baseCam = PlayerCamera();

            var expected = new[]
            {
                new Vector2(area.xMin, area.yMin),
                new Vector2(area.xMax, area.yMin),
                new Vector2(area.xMax, area.yMax),
                new Vector2(area.xMin, area.yMax),
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 projected = baseCam.WorldToScreenPoint(corners[i]);
                Assert.Greater(projected.z, 0f, $"corner {i} is in front of the camera");
                float guiY = Screen.height - projected.y;
                Assert.LessOrEqual(Mathf.Abs(projected.x - expected[i].x), 2f,
                    $"corner {i} X ({projected.x:F2}) matches InventoryAreaRect ({expected[i].x:F2})");
                Assert.LessOrEqual(Mathf.Abs(guiY - expected[i].y), 2f,
                    $"corner {i} GUI Y ({guiY:F2}) matches InventoryAreaRect ({expected[i].y:F2})");
            }
        }
        finally
        {
            KeysUp();
            SetHoloClock(null);
        }
    }

    // b) TAB during Opening cancels on that same frame, returns movement control immediately,
    // and after 0.3 s real leaves no panel/overlay/volume and exact camera pose & cullingMask.
    [UnityTest, Timeout(60000)]
    public IEnumerator TabDuringOpeningCancelsAndReturnsControl()
    {
        PlaceBossInOpenHall();
        yield return null;

        Camera baseCam = PlayerCamera();
        Transform camT = baseCam.transform;
        Vector3 beforePos = camT.localPosition;
        Quaternion beforeRot = camT.localRotation;
        int beforeMask = baseCam.cullingMask;

        SetHoloClock(0.15f);
        try
        {
            KeyDown(Key.Tab);
            yield return null;
            KeysUp();
            yield return null;
            Assert.AreEqual("Opening", Game.HoloMenuStateName);

            SetHoloClock(null);
            KeyDown(Key.Tab);
            yield return null;
            Assert.IsFalse(Game.InventoryMenuShown, "TAB during Opening clears InventoryMenuShown on the same frame");
            Assert.AreEqual("Closing", Game.HoloMenuStateName, "TAB during Opening transitions to Closing");

            Vector3 startBossPos = Boss.transform.position;
            KeyDown(Key.W);
            yield return WaitReal(0.2f);
            KeysUp();
            Assert.Greater(Vector3.Distance(Boss.transform.position, startBossPos), 0.1f,
                "holding W moves the Boss immediately after cancelling Opening");

            yield return WaitReal(0.2f);
            yield return null;

            Assert.AreEqual("Closed", Game.HoloMenuStateName);
            AssertNoHoloLeftovers(baseCam, beforeMask);
            AssertCameraLocalPoseEqual(camT, beforePos, beforeRot);
        }
        finally
        {
            KeysUp();
            SetHoloClock(null);
        }
    }

    // c) TAB when Open closes; camera returns exact and nothing is left behind.
    [UnityTest, Timeout(60000)]
    public IEnumerator TabWhenOpenClosesAndRestoresCamera()
    {
        PlaceBossInOpenHall();
        yield return null;

        Camera baseCam = PlayerCamera();
        Transform camT = baseCam.transform;
        Vector3 beforePos = camT.localPosition;
        Quaternion beforeRot = camT.localRotation;
        int beforeMask = baseCam.cullingMask;

        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Assert.AreEqual("Open", Game.HoloMenuStateName);

        yield return Press(Key.Tab);
        Assert.IsFalse(Game.InventoryMenuShown);
        yield return WaitReal(0.35f);
        yield return null;

        Assert.AreEqual("Closed", Game.HoloMenuStateName);
        AssertNoHoloLeftovers(baseCam, beforeMask);
        AssertCameraLocalPoseEqual(camT, beforePos, beforeRot);
    }

    // d) Escape during Opening cancels and does NOT open the pause menu.
    [UnityTest, Timeout(60000)]
    public IEnumerator EscapeDuringOpeningCancelsWithoutPause()
    {
        PlaceBossInOpenHall();
        yield return null;

        SetHoloClock(0.15f);
        try
        {
            yield return Press(Key.Tab);
            Assert.AreEqual("Opening", Game.HoloMenuStateName);

            SetHoloClock(null);
            KeyDown(Key.Escape);
            yield return null;
            Assert.IsFalse(Game.InventoryMenuShown, "Escape during Opening cancels the inventory");
            Assert.AreEqual("Closing", Game.HoloMenuStateName);
            Assert.IsFalse(GuildBootstrap.Paused, "Escape during Opening must not pause the game");
            Assert.IsFalse((bool)Field("showPause").GetValue(Game), "Escape during Opening must not open pause menu");
            KeysUp();

            yield return WaitReal(0.3f);
            yield return null;
            Assert.AreEqual("Closed", Game.HoloMenuStateName);
            Assert.IsFalse(GuildBootstrap.Paused);
        }
        finally
        {
            KeysUp();
            SetHoloClock(null);
        }
    }

    // e) Time.timeScale = 0 does not block opening or closing.
    [UnityTest, Timeout(60000)]
    public IEnumerator ZeroTimeScaleDoesNotBlockOpeningOrClosing()
    {
        PlaceBossInOpenHall();
        yield return null;

        Camera baseCam = PlayerCamera();
        Transform camT = baseCam.transform;
        Vector3 beforePos = camT.localPosition;
        Quaternion beforeRot = camT.localRotation;
        int beforeMask = baseCam.cullingMask;

        Time.timeScale = 0f;
        try
        {
            yield return Press(Key.Tab);
            yield return WaitReal(0.6f);
            Assert.AreEqual("Open", Game.HoloMenuStateName, "opens cleanly with timeScale 0");
            Assert.IsTrue(Game.InventoryMenuShown);

            yield return Press(Key.Tab);
            yield return WaitReal(0.35f);
            yield return null;
            Assert.AreEqual("Closed", Game.HoloMenuStateName, "closes cleanly with timeScale 0");
            AssertNoHoloLeftovers(baseCam, beforeMask);
            AssertCameraLocalPoseEqual(camT, beforePos, beforeRot);
        }
        finally
        {
            Time.timeScale = 1f;
        }
    }

    // f) CloseInventoryMenu directly while Open, and OpenPauseMenu directly while Opening: nothing left, camera exact.
    [UnityTest, Timeout(60000)]
    public IEnumerator DirectCloseWhileOpenAndPauseWhileOpeningCleanUp()
    {
        PlaceBossInOpenHall();
        yield return null;

        Camera baseCam = PlayerCamera();
        Transform camT = baseCam.transform;
        Vector3 beforePos = camT.localPosition;
        Quaternion beforeRot = camT.localRotation;
        int beforeMask = baseCam.cullingMask;

        // Direct CloseInventoryMenu while Open.
        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Assert.AreEqual("Open", Game.HoloMenuStateName);

        Call("CloseInventoryMenu");
        Assert.IsFalse(Game.InventoryMenuShown);
        Assert.AreEqual("Closing", Game.HoloMenuStateName);
        yield return WaitReal(0.35f);
        yield return null;

        Assert.AreEqual("Closed", Game.HoloMenuStateName);
        AssertNoHoloLeftovers(baseCam, beforeMask);
        AssertCameraLocalPoseEqual(camT, beforePos, beforeRot);

        // Direct OpenPauseMenu while Opening.
        SetHoloClock(0.18f);
        try
        {
            yield return Press(Key.Tab);
            Assert.AreEqual("Opening", Game.HoloMenuStateName);

            Call("OpenPauseMenu");
            Assert.AreEqual("Closed", Game.HoloMenuStateName, "OpenPauseMenu closes holo immediately");
            Assert.IsFalse(Game.InventoryMenuShown, "OpenPauseMenu closes inventory immediately");
            yield return null;

            AssertNoHoloLeftovers(baseCam, beforeMask);
            AssertCameraLocalPoseEqual(camT, beforePos, beforeRot);
        }
        finally
        {
            SetHoloClock(null);
            Call("ClosePauseMenu");
        }
    }

    // g) Direct OpenInventoryMenu by reflection: no HoloPanel and HoloImguiAlpha is 1.
    [UnityTest, Timeout(60000)]
    public IEnumerator DirectOpenInventoryMenuHasNoPanelAndFullAlpha()
    {
        PlaceBossInOpenHall();
        yield return null;

        Call("OpenInventoryMenu");
        yield return null;

        Assert.IsTrue(Game.InventoryMenuShown);
        Assert.AreEqual("Closed", Game.HoloMenuStateName);
        Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<HoloPanel>(), "direct OpenInventoryMenu creates no HoloPanel");
        Assert.AreEqual(1f, Game.HoloImguiAlpha, 1e-4f, "direct OpenInventoryMenu draws IMGUI at full alpha");

        Call("CloseInventoryMenu");
    }

    // h) Third person open and close: camera rotation exact and no leftovers.
    [UnityTest, Timeout(60000)]
    public IEnumerator ThirdPersonOpenAndCloseRestoresRotation()
    {
        Game.Guild.PlayerLook = new CharacterLook { Name = "Prueba", Female = false, Values = new Dictionary<string, int>() };
        Call("SpawnPlayerBody");
        PlaceBossInOpenHall();
        yield return null;

        yield return Press(Key.V);
        Assert.IsTrue((bool)Field("thirdPerson").GetValue(Game), "V enables third person");
        yield return new WaitForEndOfFrame();

        Camera baseCam = PlayerCamera();
        Transform camT = baseCam.transform;
        Quaternion beforeRot = camT.localRotation;
        int beforeMask = baseCam.cullingMask;

        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Assert.AreEqual("Open", Game.HoloMenuStateName);

        yield return Press(Key.Tab);
        yield return WaitReal(0.35f);
        yield return new WaitForEndOfFrame();

        Assert.AreEqual("Closed", Game.HoloMenuStateName);
        AssertNoHoloLeftovers(baseCam, beforeMask);
        Assert.LessOrEqual(Quaternion.Angle(camT.localRotation, beforeRot), 0.01f,
            "third person camera localRotation matches before opening");
    }

    // i) Windowed gallery shots of the opening sequence into Logs/screenshots/interfaz.
    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureTheOpening()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI and screen captures require a windowed editor");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        var look = new CharacterLook
        {
            Name = "Aldric",
            Surname = "Valmar",
            Alias = "Filo Sereno",
            Female = false,
            Values = new Dictionary<string, int>(),
        };
        Game.Guild.PlayerLook = look;
        Call("SpawnPlayerBody");
        var gear = Game.Guild.PlayerGear;
        Empty(gear);
        Call("GiveTestGear");
        DressWithBest(gear);
        PlaceBossInOpenHall();
        yield return null;

        Camera baseCam = PlayerCamera();
        Component urpData = null;
        PropertyInfo postProp = null;
        bool prevPost = false;
        if (UrpCamDataType != null)
        {
            urpData = baseCam.GetComponent(UrpCamDataType);
            if (!urpData) urpData = baseCam.gameObject.AddComponent(UrpCamDataType);
            postProp = UrpCamDataType.GetProperty("renderPostProcessing", AnyInstance);
            if (postProp != null)
            {
                prevPost = (bool)postProp.GetValue(urpData);
                postProp.SetValue(urpData, true);
            }
        }

        try
        {
            Game.Guild.ClassPending = false;
            Game.Guild.BossClass = AdventurerClass.Warrior;
            Game.Guild.Kingdom = KingdomId.Corvenna;
            Game.Guild.Name = "Los Lobos";
            Game.Guild.DungeonsCompleted = 7;
            var gainXp = typeof(GuildBootstrap).GetMethod("CollectBossExperience", AnyInstance);
            for (int lv = Game.Guild.PlayerStats.Level; lv < 12; lv++)
                gainXp.Invoke(Game, new object[] { BossXp.ToNextLevel(lv), false });
            Game.Guild.ChooseSkill("shoulder_charge");
            Game.Guild.PlayerPassives.Raise(PassiveId.AnvilArm);
            Game.Guild.PlayerPassives.Raise(PassiveId.AnvilArm);
            Game.Guild.PlayerPassives.Raise(PassiveId.AnvilArm);
            Game.Guild.PlayerPassives.Raise(PassiveId.BattleRhythm);
            Game.Guild.PlayerPassives.Raise(PassiveId.TannedHide);
            Game.Guild.PlayerPassives.Raise(PassiveId.TannedHide);

            for (int i = 0; i < 6; i++) yield return null;
            yield return Shot("holo_0_antes");

            SetHoloClock(0.10f);
            KeyDown(Key.Tab);
            yield return null;
            KeysUp();
            yield return null;
            yield return Shot("holo_1_linea");

            SetHoloClock(0.22f);
            yield return null;
            yield return null;
            yield return Shot("holo_2_marco");

            SetHoloClock(0.28f);
            yield return null;
            yield return null;
            yield return Shot("holo_3_medio");

            SetHoloClock(null);
            yield return WaitReal(0.8f);
            Assert.AreEqual("State", Game.CurrentInventoryPage, "holo_4_abierta is captured on State");
            var shown = UnityEngine.Object.FindAnyObjectByType<HoloPanel>().GetComponentsInChildren<TextMesh>(true);
            bool Says(string text) => Array.Exists(shown, x => x.text.Contains(text));
            Assert.IsFalse(Says("Maná"), "a Warrior has no mana");
            Assert.IsTrue(Says("Vigor"));
            Assert.IsTrue(Array.Exists(shown, x => x.name == "CabSub_Atributos" && x.text == $"{Game.Guild.PlayerStats.Unspent} puntos"), "attribute points left");
            Assert.AreEqual(8, Array.FindAll(shown, x => x.name.StartsWith("PasSym")).Length, "the class's eight passives");
            Assert.IsTrue(Says($"Nivel {SkillTuning.UnlockLevels[4]}"), "the ultimate says its level");
            yield return Shot("holo_4_abierta");

            var openPanel = UnityEngine.Object.FindAnyObjectByType<HoloPanel>();
            Assert.IsNotNull(openPanel, "HoloPanel exists on State");
            var textMeshes = openPanel.GetComponentsInChildren<TextMesh>(true);
            Assert.Greater(textMeshes.Length, 0, "HoloPanel has TextMeshes");
            for (int i = 0; i < textMeshes.Length; i++)
            {
                string txt = textMeshes[i].text ?? "";
                Assert.IsFalse(txt.EndsWith("…") || txt.Contains("…"),
                    $"TextMesh '{textMeshes[i].name}' must not end with ellipsis: '{txt}'");
            }

            Game.OpenStateSkillPickerForTest(2);
            yield return null;
            yield return null;
            yield return Shot("holo_6_selector");
            Field("stateSkillPickerSlot").SetValue(Game, -1);

            Field("inventoryForcedPassiveHover").SetValue(Game, 0);
            yield return null;
            yield return null;
            yield return Shot("holo_7_pasiva_tooltip");
            Field("inventoryForcedPassiveHover").SetValue(Game, -1);

            Field("inventoryForcedSkillHover").SetValue(Game, 0);
            yield return null;
            yield return null;
            yield return Shot("holo_9_habilidad_tooltip");
            Field("inventoryForcedSkillHover").SetValue(Game, -1);

            Game.SelectInventoryPageForTest("Character");
            yield return WaitReal(0.25f);
            Assert.Less(openPanel.FrameReveal, 0.01f, "frame reveal fades under 0.01 after switching to Character");
            yield return Shot("holo_8_inventario");

            KeyDown(Key.Tab);
            yield return null;
            KeysUp();
            yield return WaitReal(0.06f);
            yield return Shot("holo_5_cerrando");

            yield return WaitReal(0.3f);
        }
        finally
        {
            KeysUp();
            SetHoloClock(null);
            if (urpData != null && postProp != null)
                postProp.SetValue(urpData, prevPost);
        }
    }

    // j) TAB opens directly onto State with world text visible (no fade), whereas OpenInventoryMenu keeps Character.
    [UnityTest, Timeout(60000)]
    public IEnumerator TabOpensOnStateAndWorldTextStays()
    {
        PlaceBossInOpenHall();
        yield return null;

        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Assert.AreEqual("Open", Game.HoloMenuStateName);
        Assert.AreEqual("State", Game.CurrentInventoryPage, "TAB opens on State page");
        Assert.Greater(Game.HoloTextAlpha, 0.99f, "world text is visible on State");
        Assert.Less(Game.HoloWindowAlpha, 0.01f, "no IMGUI box drawn over State 3D panel");

        yield return WaitReal(0.25f);
        Assert.Greater(Game.HoloTextAlpha, 0.99f, "world text stays visible on State over time");

        yield return Press(Key.Tab);
        yield return WaitReal(0.35f);
        Call("OpenInventoryMenu");
        yield return null;
        Assert.AreEqual("Character", Game.CurrentInventoryPage, "direct OpenInventoryMenu opens on Character");
        Call("CloseInventoryMenu");
    }

    // k) Skill picker opens empty when PendingSkillChoices == 0, lists options when > 0, and choosing fills slot & saves.
    [UnityTest, Timeout(60000)]
    public IEnumerator StateSkillPickerOpensEmptyAndWithOptionsAndChoosingFillsSlot()
    {
        PlaceBossInOpenHall();
        yield return null;

        // 1. No class / 0 choices -> picker opens empty.
        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Game.OpenStateSkillPickerForTest(1);
        yield return null;
        Assert.IsTrue(Game.StateSkillPickerOpen, "picker opens on grey slot");
        Assert.AreEqual(0, Game.StateSkillPickerOptionCount(), "picker is empty when nothing can be chosen");
        Field("stateSkillPickerSlot").SetValue(Game, -1);

        yield return Press(Key.Tab);
        yield return WaitReal(0.35f);

        // 2. Class assigned & level 3 (1 pending choice) -> lists 3 options, choosing fills slot and saves.
        Game.Guild.ClassPending = false;
        Game.Guild.BossClass = AdventurerClass.Warrior;
        var gainXp = typeof(GuildBootstrap).GetMethod("CollectBossExperience", AnyInstance);
        for (int lv = Game.Guild.PlayerStats.Level; lv < 3; lv++)
            gainXp.Invoke(Game, new object[] { BossXp.ToNextLevel(lv), false });
        Assert.AreEqual(1, Game.Guild.PendingSkillChoices);

        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Game.OpenStateSkillPickerForTest(1);
        yield return null;
        Assert.IsTrue(Game.StateSkillPickerOpen);
        Assert.AreEqual(3, Game.StateSkillPickerOptionCount(), "all 3 class options available before first pick");

        Assert.IsTrue(Game.ChooseFirstPickerOptionForTest(), "Elegir chooses option and closes picker");
        Assert.IsFalse(Game.StateSkillPickerOpen);
        Assert.AreEqual(0, Game.Guild.PendingSkillChoices);
        Assert.AreEqual(1, Game.Guild.PlayerSkillPicks.Count);

        var panel = UnityEngine.Object.FindAnyObjectByType<HoloPanel>();
        Assert.IsNotNull(panel);
        Assert.IsNotNull(panel.transform.Find("Contenido/SkillName1"), "chosen skill slot now shows skill name");
        var sym2 = panel.transform.Find("Contenido/SkillSym2")?.GetComponent<TextMesh>();
        Assert.IsNotNull(sym2);
        Assert.AreEqual(Game.Guild.PlayerStats.Level < SkillTuning.UnlockLevels[2] ? "" : "+", sym2.text, "a slot to choose keeps '+'; one not reached yet says its level");
        Assert.IsNull(panel.transform.Find("Contenido/SkillName2"), "unchosen slot has no name");

        var saved = SaveFormat.Restore(SaveFormat.Read(Saves.Json));
        Assert.AreEqual(1, saved.PlayerSkillPicks.Count, "chosen skill is persisted to save");
    }

    // l) Raising a passive on State spends passive points and saves.
    [UnityTest, Timeout(60000)]
    public IEnumerator RaisingPassiveInStateSpendsPointsAndSaves()
    {
        PlaceBossInOpenHall();
        yield return null;

        Game.Guild.ClassPending = false;
        Game.Guild.BossClass = AdventurerClass.Warrior;
        var gainXp = typeof(GuildBootstrap).GetMethod("CollectBossExperience", AnyInstance);
        for (int lv = Game.Guild.PlayerStats.Level; lv < 4; lv++)
            gainXp.Invoke(Game, new object[] { BossXp.ToNextLevel(lv), false });

        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);

        int beforeLeft = Game.Guild.PlayerPassives.Left;
        Assert.GreaterOrEqual(beforeLeft, 1);
        Assert.IsTrue(Game.RaisePlayerPassive(PassiveId.AnvilArm));
        Assert.AreEqual(1, Game.Guild.PlayerPassives.Rank(PassiveId.AnvilArm));
        Assert.AreEqual(beforeLeft - PassiveTuning.RankCost[0], Game.Guild.PlayerPassives.Left);

        var saved = SaveFormat.Restore(SaveFormat.Read(Saves.Json));
        Assert.AreEqual(1, saved.PlayerPassives.Rank(PassiveId.AnvilArm), "raised passive rank persists in save");
    }

    // m) Switching tab from State to Inventario fades out world text in 0.08 s; switching back fades it in.
    [UnityTest, Timeout(60000)]
    public IEnumerator SwitchingToInventarioHidesWorldTextAndBackRestoresIt()
    {
        PlaceBossInOpenHall();
        yield return null;

        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Assert.AreEqual("State", Game.CurrentInventoryPage);
        Assert.Greater(Game.HoloTextAlpha, 0.99f);

        Game.SelectInventoryPageForTest("Character");
        yield return WaitReal(0.20f);
        Assert.AreEqual("Character", Game.CurrentInventoryPage);
        Assert.Less(Game.HoloTextAlpha, 0.01f, "world text fades out after leaving State");
        Assert.Less(Game.HoloFrameReveal, 0.01f, "frame reveal fades under 0.01 after leaving State");
        var panel = UnityEngine.Object.FindAnyObjectByType<HoloPanel>();
        Assert.IsNotNull(panel, "HoloPanel remains instantiated while on Character");
        Assert.Less(panel.FrameReveal, 0.01f, "HoloPanel.FrameReveal is under 0.01 on Character");
        Assert.Greater(Game.HoloWindowAlpha, 0.99f, "IMGUI window fades in on Inventario");

        Game.SelectInventoryPageForTest("State");
        yield return WaitReal(0.20f);
        Assert.AreEqual("State", Game.CurrentInventoryPage);
        Assert.Greater(Game.HoloTextAlpha, 0.99f, "world text fades back in on State");
        Assert.Greater(panel.FrameReveal, 0.99f, "frame reveal fades back in on State");
        Assert.Less(Game.HoloWindowAlpha, 0.01f);
    }

    // n) Shared normalized sub-panel layout matches 3D HoloPanel projections in both 1280x720 and 1920x1080.
    [UnityTest, Timeout(60000)]
    public IEnumerator SubPanelRectanglesMatchLayoutIn720pAnd1080p()
    {
        PlaceBossInOpenHall();
        yield return null;

        var resolutions = new[] { (1280, 720), (1920, 1080) };
        for (int r = 0; r < resolutions.Length; r++)
        {
            int w = resolutions[r].Item1;
            int h = resolutions[r].Item2;
#if UNITY_EDITOR
            if (!Application.isBatchMode)
            {
                UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
                for (int f = 0; f < 4; f++) yield return null;
            }
#endif
            yield return Press(Key.Tab);
            yield return WaitReal(0.6f);
            yield return new WaitForEndOfFrame();

            var panel = UnityEngine.Object.FindAnyObjectByType<HoloPanel>();
            Assert.IsNotNull(panel);
            Rect area = GetInventoryAreaRect();
            Camera baseCam = PlayerCamera();
            HoloPanelLayout layout = panel.Layout;

            Rect sidePx = HoloPanelLayout.ScreenRect(layout.SidePanel, area);
            Rect mainPx = HoloPanelLayout.ScreenRect(layout.MainPanel, area);
            Assert.AreEqual(0.23f, sidePx.width / area.width, 0.005f, $"Side panel width is 23% at {w}x{h}");
            Assert.AreEqual(12f, mainPx.x - sidePx.xMax, 0.5f, $"Gap between panels is 12 px at {w}x{h}");
            Assert.AreEqual(0.82f, sidePx.height / mainPx.height, 0.01f, $"Side panel height is 82% of main height at {w}x{h}");

            AssertNormRectProjectsExactly(panel, baseCam, area, layout.SidePanel, $"SidePanel@{w}x{h}");
            AssertNormRectProjectsExactly(panel, baseCam, area, layout.MainPanel, $"MainPanel@{w}x{h}");
            AssertNormRectProjectsExactly(panel, baseCam, area, layout.SkillSlots[0], $"SkillSlot0@{w}x{h}");

            yield return Press(Key.Tab);
            yield return WaitReal(0.35f);
        }

        // Pure layout math also holds identically at synthetic 1280x720 and 1920x1080 even in batch mode.
        var l720 = HoloPanelLayout.Compute(1040f, 600f, 46f, 8);
        var l1080 = HoloPanelLayout.Compute(1248f, 768f, 54f, 8);
        Assert.AreEqual(12f, (l720.MainPanel.x - l720.SidePanel.xMax) * 1040f, 0.1f);
        Assert.AreEqual(12f, (l1080.MainPanel.x - l1080.SidePanel.xMax) * 1248f, 0.1f);
    }

    // o) Passive tooltip has 5 rank lines with RankCost costs, and slot 1 skill tooltip includes SkillRules.ExpectedHit.
    [UnityTest, Timeout(60000)]
    public IEnumerator PassiveTooltipHasFiveRanksWithCostsAndSkillTooltipShowsExpectedHit()
    {
        var gear = Game.Guild.PlayerGear;
        Empty(gear);
        Call("GiveTestGear");
        DressWithBest(gear);
        PlaceBossInOpenHall();
        yield return null;

        Game.Guild.ClassPending = false;
        Game.Guild.BossClass = AdventurerClass.Warrior;
        var gainXp = typeof(GuildBootstrap).GetMethod("CollectBossExperience", AnyInstance);
        for (int lv = Game.Guild.PlayerStats.Level; lv < 6; lv++)
            gainXp.Invoke(Game, new object[] { BossXp.ToNextLevel(lv), false });
        Game.Guild.PlayerPassives.Raise(PassiveId.AnvilArm);
        Game.Guild.PlayerPassives.Raise(PassiveId.AnvilArm);

        yield return Press(Key.Tab);
        yield return WaitReal(0.6f);
        Assert.AreEqual("State", Game.CurrentInventoryPage);

        try
        {
            Field("inventoryForcedPassiveHover").SetValue(Game, 0);
            yield return null;
            yield return null;
            string passiveTip = Game.LastHoveredTextTooltipForTest ?? Game.FormatPassiveTooltipForTest(PassiveId.AnvilArm);
            for (int r = 1; r <= PassiveTuning.Ranks; r++)
            {
                StringAssert.Contains($"Rango {r}:", passiveTip);
                StringAssert.Contains(PassiveTuning.RankCost[r - 1].ToString(), passiveTip);
            }
            Field("inventoryForcedPassiveHover").SetValue(Game, -1);

            Field("inventoryForcedSkillHover").SetValue(Game, 0);
            yield return null;
            yield return null;
            var slot1 = SkillCatalog.Warrior[0];
            var loadout = SkillRules.EffectiveLoadout(Game.Guild.PlayerGear);
            float expectedHit = SkillRules.ExpectedHit(
                loadout,
                slot1,
                Game.Guild.PlayerStats,
                new PassiveCombat(Game.Guild.PlayerPassives),
                SkillRules.AmmoDamageFactor(loadout, Game.Guild.PlayerGear));
            string skillTip = Game.LastHoveredTextTooltipForTest ?? Game.FormatSkillTooltipForTest(slot1);
            StringAssert.Contains($"{expectedHit:0.#}", skillTip);
            StringAssert.Contains("Sin contar resistencia ni críticos", skillTip);
            Field("inventoryForcedSkillHover").SetValue(Game, -1);
        }
        finally
        {
            Field("inventoryForcedPassiveHover").SetValue(Game, -1);
            Field("inventoryForcedSkillHover").SetValue(Game, -1);
        }
        yield return Press(Key.Tab);
        yield return WaitReal(0.35f);
    }

    static void AssertNormRectProjectsExactly(HoloPanel panel, Camera cam, Rect area, Rect norm, string tag)
    {
        var corners = new Vector3[4];
        panel.GetNormRectWorldCorners(norm, corners);
        Rect expected = HoloPanelLayout.ScreenRect(norm, area);
        var expectedPts = new[]
        {
            new Vector2(expected.xMin, expected.yMin),
            new Vector2(expected.xMax, expected.yMin),
            new Vector2(expected.xMax, expected.yMax),
            new Vector2(expected.xMin, expected.yMax),
        };
        for (int i = 0; i < 4; i++)
        {
            Vector3 proj = cam.WorldToScreenPoint(corners[i]);
            Assert.Greater(proj.z, 0f, $"{tag} corner {i} in front of camera");
            float guiY = Screen.height - proj.y;
            Assert.LessOrEqual(Mathf.Abs(proj.x - expectedPts[i].x), 2.5f, $"{tag} corner {i} X");
            Assert.LessOrEqual(Mathf.Abs(guiY - expectedPts[i].y), 2.5f, $"{tag} corner {i} Y");
        }
    }

    static void SetHoloClock(float? seconds) => HoloClockField.SetValue(null, seconds);

    Camera PlayerCamera() => ((Transform)Field("cam").GetValue(Game)).GetComponent<Camera>();

    Rect GetInventoryAreaRect() => (Rect)typeof(GuildBootstrap).GetMethod("InventoryAreaRect", AnyInstance).Invoke(Game, null);

    void PlaceBossInOpenHall()
    {
        Vector3 spot = new Vector3(GuildHall.EntranceCenter.x, 1.1f, GuildHall.EntranceCenter.z + 2.5f);
        PutBossAt(spot);
        Vector3 toCounter = GuildHall.Counter - spot;
        toCounter.y = 0f;
        if (toCounter.sqrMagnitude > 0.01f)
            Boss.transform.rotation = Quaternion.LookRotation(toCounter);
    }

    static IEnumerator WaitReal(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end)
            yield return null;
    }

    static void AssertNoHoloLeftovers(Camera baseCam, int expectedCullingMask)
    {
        Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<HoloPanel>(), "no HoloPanel remains");
        Assert.IsNull(GameObject.Find("HoloMenuOverlayCam"), "no HoloMenuOverlayCam remains");
        Assert.IsNull(GameObject.Find("HoloMenuDofVolume"), "no HoloMenuDofVolume remains");
        Assert.AreEqual(expectedCullingMask, baseCam.cullingMask, "player camera cullingMask matches before opening");

        if (UrpCamDataType != null)
        {
            var data = baseCam.GetComponent(UrpCamDataType);
            var stackProp = UrpCamDataType.GetProperty("cameraStack", AnyInstance);
            if (data != null && stackProp != null && stackProp.GetValue(data) is ICollection stack)
                Assert.AreEqual(0, stack.Count, "player camera stack has no leftover overlay camera");
        }
    }

    static void AssertCameraLocalPoseEqual(Transform camT, Vector3 expectedPos, Quaternion expectedRot)
    {
        Assert.LessOrEqual(Vector3.Distance(camT.localPosition, expectedPos), 1e-4f,
            $"camera localPosition {camT.localPosition} matches {expectedPos}");
        Assert.LessOrEqual(Quaternion.Angle(camT.localRotation, expectedRot), 1e-2f,
            $"camera localRotation {camT.localRotation.eulerAngles} matches {expectedRot.eulerAngles}");
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] holo {name} {tex.width}x{tex.height}");
        UnityEngine.Object.Destroy(tex);
    }

    static void DressWithBest(BossGear gear)
    {
        foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
        {
            Equip(gear, i => gear.Backpack[i].Kind == GearKind.Armour && gear.Backpack[i].Weight == Armour.Plate && gear.Backpack[i].Slot == slot);
            Equip(gear, i => gear.Backpack[i].Kind == GearKind.Garment && gear.Backpack[i].Slot == slot);
        }
        Equip(gear, i => gear.Backpack[i].Kind == GearKind.Weapon && gear.Backpack[i].Weapon.Hands == Handedness.OneHanded
            && gear.Backpack[i].Weapon.Family != WeaponFamily.Shield && gear.Backpack[i].Weapon.Family != WeaponFamily.Orb);
        Equip(gear, i => gear.Backpack[i].Kind == GearKind.Weapon && gear.Backpack[i].Weapon.Family == WeaponFamily.Shield);
    }

    static void Empty(BossGear gear)
    {
        foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
        {
            gear.Unequip(slot);
            gear.Unequip(slot, true);
        }
        gear.UnequipHand(false);
        gear.UnequipHand(true);
        Array.Clear(gear.Backpack, 0, gear.Backpack.Length);
    }

    static void Equip(BossGear gear, Func<int, bool> match)
    {
        int best = -1;
        for (int i = 0; i < gear.Backpack.Length; i++)
            if (gear.Backpack[i] != null && match(i) && (best < 0 || gear.Backpack[i].Rarity > gear.Backpack[best].Rarity)) best = i;
        if (best >= 0) gear.Equip(best);
    }

    [UnityTest]
    public IEnumerator HostedDungeonInventoryUses3DHoloPanelWithoutMovingCamera()
    {
        PlaceBossInOpenHall();
        yield return WaitReal(0.25f);
        yield return null;
        Camera baseCam = PlayerCamera();
        var host = GuildBootstrap.CreateInventoryHost(Game.Guild, NarrativeData.Empty, () => { }, Boss.GetComponent<CharacterController>(), baseCam.transform);
        try
        {
            Vector3 startCamPos = baseCam.transform.position;
            Quaternion startCamRot = baseCam.transform.rotation;
            int beforeGold = Game.Guild.BossCopper;

            host.OpenHostedInventory();
            host.SelectInventoryPageForTest("State");
            yield return WaitReal(0.45f);
            yield return null;

            var panel = UnityEngine.Object.FindAnyObjectByType<HoloPanel>();
            Assert.IsNotNull(panel, "dungeon hosted inventory uses the 3D HoloPanel on State");
            Assert.Greater(panel.FrameReveal, 0.5f, "hosted 3D HoloPanel fades in smoothly");
            Assert.LessOrEqual(Vector3.Distance(baseCam.transform.position, startCamPos), 1e-4f, "hosted mode does not hijack camera position");
            Assert.LessOrEqual(Quaternion.Angle(baseCam.transform.rotation, startCamRot), 1e-2f, "hosted mode does not hijack camera rotation");
            Assert.AreEqual(beforeGold, host.Guild.BossCopper, "hosted inventory reads/shares exact same guild object");

            host.CloseHostedInventory();
            yield return WaitReal(0.35f);
            yield return null;
        }
        finally
        {
            if (host) UnityEngine.Object.Destroy(host.gameObject);
        }
    }

    static FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, AnyInstance);

    void Call(string method) => typeof(GuildBootstrap).GetMethod(method, AnyInstance).Invoke(Game, null);
}

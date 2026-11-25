using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The inventory page "Expresividad": the saved choice reaches the player's body and the preview, and picking plays it.
public class ExpressionMenuTests : GuildSceneFixture
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const float IdleWaitSeconds = 2f;
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));

    [UnityTest, Timeout(120000)]
    public IEnumerator PickingAStanceAndASitPlaysThemAndKeepsThem()
    {
        var look = new CharacterLook { Name = "Prueba", Female = true, IdleStance = "Cruzada", Values = new Dictionary<string, int>() };
        Game.Guild.PlayerLook = look;
        Call("SpawnPlayerBody");
        var body = (AdventurerFigure)Field("playerFigure").GetValue(Game);
        Assert.AreEqual("Cruzada", body.Clips.Stance, "the player's body takes the saved stance");

        OpenExpressionPage();
        for (int i = 0; i < 10; i++) yield return null;
        var preview = (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Assert.IsNotNull(preview, "the page shows the player's own figure");
        Assert.AreEqual("Cruzada", preview.Clips.Stance);

        Call("ChooseIdleStance", "Timida");
        Assert.AreEqual("Timida", look.IdleStance);
        Assert.AreEqual("Timida", preview.Clips.Stance);
        Assert.AreEqual("Timida", body.Clips.Stance);
        yield return new WaitForSeconds(IdleWaitSeconds);
        Assert.That(preview.Clips.State, Is.EqualTo(FigureClips.ClipState.IdleIn).Or.EqualTo(FigureClips.ClipState.IdleLoop),
            "standing still, the preview goes into the stance");

        Call("ChooseSitStyle", IdleStances.FemaleSits[0]);
        Assert.AreEqual(IdleStances.FemaleSits[0], look.SitStyle);
        yield return new WaitForSeconds(IdleWaitSeconds);
        Assert.That(preview.Clips.State, Is.EqualTo(FigureClips.ClipState.SitDown).Or.EqualTo(FigureClips.ClipState.SitLoop),
            "picking a sit sits the preview down");
        var badge = preview.transform.GetComponentsInChildren<Transform>(true).First(t => t.name == "Placa de rango");
        float hipsY = preview.GetComponentInChildren<HumanBody>().Bone("Hips").position.y;
        Assert.Less(badge.position.y - hipsY, 0.6f, "the rank badge sits down with the chest, it does not float where it stood");

        Call("ChooseIdleStance", "Cruzada");
        Assert.AreEqual(FigureClips.ClipState.StandUp, preview.Clips.State, "picking a stance stands it up");

        var saved = SaveFormat.Restore(SaveFormat.Capture(Game.Guild));
        Assert.AreEqual("Cruzada", saved.PlayerLook.IdleStance);
        Call("CloseInventoryMenu");
    }

    // IMGUI only reaches the screen in a windowed editor: in batch mode the shot is ignored (run Unity without -batchmode).
    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureExpressionPage()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        yield return null;
        Call("CloseMainMenuAndResume"); // a windowed run boots into the main menu, with time stopped
        Assert.AreEqual(1f, Time.timeScale);
        foreach (bool female in new[] { false, true })
        {
            Game.Guild.PlayerLook = new CharacterLook { Name = "Prueba", Female = female, Values = new Dictionary<string, int>() };
            Call("SpawnPlayerBody");
            OpenExpressionPage();
            Call("ChooseIdleStance", female ? "Coqueta" : "Cruzado");
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot($"expresividad_{(female ? "mujer" : "hombre")}");
            Call("ChooseSitStyle", IdleStances.SitsFor(female)[0]);
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot($"expresividad_{(female ? "mujer" : "hombre")}_sentado");
            Call("CloseInventoryMenu");
            yield return null;
        }
    }

    void OpenExpressionPage()
    {
        Call("OpenInventoryMenu");
        var page = Field("inventoryPage");
        page.SetValue(Game, System.Enum.Parse(page.FieldType, "Expression"));
        Call("SyncInventoryCameras");
        Call("InventoryPreviewRebuild", false); // as the page shows it; OnGUI builds it, and batch mode draws no IMGUI
        Field("inventoryPreviewDirty").SetValue(Game, false);
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    static FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, Any);

    void Call(string method, params object[] args) => typeof(GuildBootstrap).GetMethod(method, Any).Invoke(Game, args);
}

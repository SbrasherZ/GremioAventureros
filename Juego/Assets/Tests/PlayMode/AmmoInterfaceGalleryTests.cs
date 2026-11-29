using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// For review by eye, Logs/screenshots/municion/: the showcase's Utensils tab with its "Munición" block and the inventory with
// arrows and bolts in the pack (the one in use framed), at 1920x1080 and 1280x720. IMGUI only reaches the screen in a windowed
// editor: ignored in batch mode. The arena's counter and reload are AmmoArenaTests.CaptureTheQuiverAndTheReload.
public class AmmoInterfaceGalleryTests : GuildSceneFixture
{
    public static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "municion"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const int UtensilsTab = 3; // GuildBootstrap.CounterMenuTab.Utensils

    public static IEnumerator Shot(string name)
    {
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    public static void Resolution(int w, int h)
    {
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheShowcaseAndTheInventory()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        var gear = Game.Guild.PlayerGear;
        gear.AddResource("flecha_madera", 30);
        gear.AddResource("flecha_acero", 12, Rarity.Uncommon);
        gear.AddResource("virote_hierro", 20);
        gear.ChooseAmmo("flecha_acero");
        foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
        {
            Resolution(w, h);
            for (int i = 0; i < 5; i++) yield return null;
            Call("OpenShowcaseMenu");
            var tab = typeof(GuildBootstrap).GetField("counterMenuTab", Any);
            tab.SetValue(Game, System.Enum.ToObject(tab.FieldType, UtensilsTab));
            yield return Shot($"vitrina_{w}");
            typeof(GuildBootstrap).GetField("showShowcaseMenu", Any).SetValue(Game, false);
            Call("OpenInventoryMenu");
            yield return Shot($"inventario_{w}");
            Call("CloseInventoryMenu");
        }
        Resolution(1920, 1080);
    }

    void Call(string method) => typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == 0).Invoke(Game, null);
}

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

    static readonly string Sheets = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "armas"));

    static IEnumerator Grab(System.Action<Texture2D> into)
    {
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        into(ScreenCapture.CaptureScreenshotAsTexture());
    }

    static void SaveStack(string file, params Texture2D[] shots)
    {
        int w = shots.Max(t => t.width), h = shots.Sum(t => t.height);
        var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
        int y = h;
        foreach (var t in shots)
        {
            y -= t.height;
            sheet.SetPixels(0, y, t.width, t.height, t.GetPixels());
            Object.Destroy(t);
        }
        sheet.Apply();
        Directory.CreateDirectory(Sheets);
        File.WriteAllBytes(Path.Combine(Sheets, file), sheet.EncodeToJPG(92));
        Object.Destroy(sheet);
    }

    T Field<T>(string name) => (T)typeof(GuildBootstrap).GetField(name, Any).GetValue(Game);

    // docs/galeria/armas/municion_fabricar.jpg: the forge's "Flechas" tab with planks (the button on) and without (off,
    // with its reason), and inventario_720.jpg: at 1280x720 the inventory leaves the top sign and the item bar (6-9) clear, and
    // the inhabitants' panel keeps out of the bar.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureFletchingAndTheInventoryAt720()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Resolution(1280, 720);
        for (int i = 0; i < 5; i++) yield return null;
        var guild = Game.Guild;
        guild.Stock[Guild.WoodId] = 7;
        guild.Stock.Remove("flecha_madera");
        Assert.IsTrue(Game.OpenPanel(GuildBootstrap.Panel.Forge));
        var forge = ((System.Collections.IDictionary)typeof(GuildBootstrap).GetProperty("Panels", Any).GetValue(Game))[GuildBootstrap.Panel.Forge];
        var tab = typeof(ForgePanel).GetField("tab", Any);
        tab.SetValue(forge, System.Enum.Parse(tab.FieldType, "Arrows"));
        Texture2D with = null, made = null, without = null, open = null, closed = null;
        yield return Grab(t => with = t);
        Assert.AreEqual(15, guild.FletchStock("flecha_madera", 3), "three planks, fifteen arrows");
        yield return Grab(t => made = t);
        guild.Stock.Remove(Guild.WoodId);
        yield return Grab(t => without = t);
        Game.ClosePanel();
        SaveStack("municion_fabricar.jpg", with, made, without);

        guild.PlayerGear.AddResource("flecha_madera", 30);
        guild.PlayerGear.AddResource("pan", 2);
        yield return Grab(t => closed = t);
        Call("OpenInventoryMenu");
        yield return Grab(t => open = t);
        var area = Field<Rect>("inventoryArea");
        var bar = QuickBarHud.Bounds(false);
        float sign = Field<float>("topHudBottomY");
        Call("CloseInventoryMenu");
        SaveStack("inventario_720.jpg", open, closed);
        Resolution(1920, 1080);
        Assert.Greater(area.height, 400f, "the inventory was drawn");
        Assert.IsFalse(area.Overlaps(bar), $"the inventory {area} runs under the item bar {bar}");
        Assert.GreaterOrEqual(area.y, sign, "the inventory covers the top sign");
    }

    void Call(string method) => typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == 0).Invoke(Game, null);
}

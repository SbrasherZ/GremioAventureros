using System.Collections;
using System.IO;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The Civil tab of the Boss's inventory with stockings of several types and on one leg only, grabbed from the screen into
// Logs/screenshots/interfaz (medias_*.png). IMGUI only reaches the screen in a windowed editor: ignored in batch mode.
public class StockingInventoryGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    // Catalog indices: finas, de muslo, con ligas, con moño, de red, de rayas, bucaneras de dos rayas, de colegiala, pantimedias de red.
    static readonly int[] Types = { 4, 5, 7, 8, 9, 11, 12, 14, 2 };

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureCivilTabWithStockings()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        foreach (bool female in new[] { true, false })
        {
            Game.Guild.PlayerLook = new CharacterLook { Name = "Prueba", Female = female, Values = new System.Collections.Generic.Dictionary<string, int>() };
            Call("SpawnPlayerBody");
            var gear = Game.Guild.PlayerGear;
            string sex = female ? "mujer" : "hombre";

            Call("OpenInventoryMenu");
            Field("inventoryCivilTab").SetValue(Game, true);
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsNotNull(GameObject.Find("InventarioFigura"), "the preview builds the Boss's figure");
            yield return Shot($"medias_{sex}_sin_medias");

            foreach (int type in Types)
            {
                Wear(gear, StockingGear.FromCatalog(type));
                yield return new WaitForSecondsRealtime(0.7f);
                Assert.IsTrue(GameObject.Find("InventarioFigura").GetComponentInChildren<HumanBody>().HasStocking, $"type {type} is painted on the preview");
                yield return Shot($"medias_{sex}_tipo{type:00}");
            }

            Wear(gear, StockingGear.FromCatalog(8));
            foreach (int sides in new[] { 1, 2 })
            {
                typeof(GuildBootstrap).GetMethod("ChooseStockingSides", Any).Invoke(Game, new object[] { sides });
                yield return new WaitForSecondsRealtime(0.7f);
                Assert.AreEqual(sides, (int)GameObject.Find("InventarioFigura").GetComponentInChildren<HumanBody>().Stocking.Sides);
                yield return Shot($"medias_{sex}_lado{sides}");
            }
            typeof(GuildBootstrap).GetMethod("ChooseStockingSides", Any).Invoke(Game, new object[] { 0 });

            // Under armour: the combat tab with a plate set on top of the stockings.
            Field("inventoryCivilTab").SetValue(Game, false);
            Call("GiveTestGear");
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot($"medias_{sex}_combate");

            Call("CloseInventoryMenu");
            gear.Civil[(int)GearSlot.Stockings] = null;
            gear.StockingSides = 0;
            yield return null;
        }
    }

    void Wear(BossGear gear, GearItem pair)
    {
        gear.Civil[(int)GearSlot.Stockings] = pair;
        Field("inventoryPreviewDirty").SetValue(Game, true);
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] medias {name} {tex.width}x{tex.height}");
        Object.Destroy(tex);
    }

    static FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, Any);

    void Call(string method) => typeof(GuildBootstrap).GetMethod(method, Any).Invoke(Game, null);
}

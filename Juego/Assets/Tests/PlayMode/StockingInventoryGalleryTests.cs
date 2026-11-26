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
    // Glove catalog indices: striped warmers, fishnet, long with rings, leather fingerless, gold trim, ruffle, sleeves, wings, lace.
    static readonly int[] GloveTypes = { 0, 1, 2, 3, 4, 5, 6, 8, 9 };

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
            foreach (var garment in BossGear.BossClothes()) gear.Civil[(int)garment.Slot] = garment;

            Time.timeScale = 1f; // the booted scene is paused: a Cloth skirt built at time 0 is not drawn
            Call("OpenInventoryMenu");
            Field("inventoryCivilTab").SetValue(Game, true);
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsNotNull(GameObject.Find("InventarioFigura"), "the preview builds the Boss's figure");
            yield return Shot($"ropa_{sex}_puesta");
            gear.Civil[(int)GearSlot.Legs] = null; // trousers cover stockings: off for the stocking and glove shots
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

            // Gloves on top of the stockings: every catalog type, then one arm only.
            foreach (int type in GloveTypes)
            {
                WearGloves(gear, GloveGear.FromCatalog(type));
                yield return new WaitForSecondsRealtime(0.7f);
                var body = GameObject.Find("InventarioFigura").GetComponentInChildren<HumanBody>();
                Assert.IsTrue(body.GloveLeft.Color.a > 0.5f && body.GloveRight.Color.a > 0.5f, $"glove {type} is painted on both arms");
                yield return Shot($"guantes_{sex}_tipo{type:00}");
            }
            WearGloves(gear, GloveGear.FromCatalog(2));
            foreach (int sides in new[] { 1, 2 })
            {
                typeof(GuildBootstrap).GetMethod("ChooseGloveSides", Any).Invoke(Game, new object[] { sides });
                yield return new WaitForSecondsRealtime(0.7f);
                var body = GameObject.Find("InventarioFigura").GetComponentInChildren<HumanBody>();
                Assert.AreEqual(sides == 1, body.GloveLeft.Color.a > 0.5f, "the left arm wears it only with Izq.");
                Assert.AreEqual(sides == 2, body.GloveRight.Color.a > 0.5f, "the right arm wears it only with Der.");
                yield return Shot($"guantes_{sex}_lado{sides}");
            }
            typeof(GuildBootstrap).GetMethod("ChooseGloveSides", Any).Invoke(Game, new object[] { 0 });

            // Under armour: the combat tab with a plate set on top of the stockings.
            Field("inventoryCivilTab").SetValue(Game, false);
            Call("GiveTestGear");
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot($"medias_{sex}_combate");

            // Undressed, in the school uniform, and the walking body seen from behind.
            Field("inventoryCivilTab").SetValue(Game, true);
            System.Array.Clear(gear.Civil, 0, gear.Civil.Length);
            Field("inventoryPreviewDirty").SetValue(Game, true);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Shot($"ropa_{sex}_nada");
            gear.Civil[(int)GearSlot.Chest] = GearItem.OfGarment(GearSlot.Chest, GarmentStyles.UniformTop, 0);
            gear.Civil[(int)GearSlot.Legs] = GearItem.OfGarment(GearSlot.Legs, female ? GarmentStyles.UniformSkirt : GarmentStyles.UniformTrousers, 0);
            gear.Civil[(int)GearSlot.Feet] = GearItem.OfGarment(GearSlot.Feet, GarmentStyles.UniformShoes, 0);
            Field("inventoryPreviewDirty").SetValue(Game, true);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Shot($"ropa_{sex}_uniforme");
            Call("CloseInventoryMenu");
            var controller = (CharacterController)Field("player").GetValue(Game); // away from the wall behind the spawn point
            controller.enabled = false;
            controller.transform.position += controller.transform.forward * 4f;
            controller.enabled = true;
            Field("thirdPerson").SetValue(Game, true);
            foreach (var worn in new[] { "uniforme", "jefe" })
            {
                if (worn == "jefe")
                {
                    System.Array.Clear(gear.Civil, 0, gear.Civil.Length);
                    foreach (var garment in BossGear.BossClothes()) gear.Civil[(int)garment.Slot] = garment;
                }
                Call("RefreshPlayerClothes");
                yield return new WaitForSecondsRealtime(1.0f);
                yield return Shot($"ropa_{sex}_caminando_{worn}");
            }
            Field("thirdPerson").SetValue(Game, false);
            gear.Civil[(int)GearSlot.Stockings] = null;
            gear.StockingSides = 0;
            gear.Civil[(int)GearSlot.Gloves] = null;
            gear.GloveSides = 0;
            yield return null;
        }
    }

    void Wear(BossGear gear, GearItem pair)
    {
        gear.Civil[(int)GearSlot.Stockings] = pair;
        Field("inventoryPreviewDirty").SetValue(Game, true);
    }

    void WearGloves(BossGear gear, GearItem pair)
    {
        gear.Civil[(int)GearSlot.Gloves] = pair;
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

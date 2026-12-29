using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The Boss's inventory window with test gear on, grabbed from the screen into Logs/screenshots/interfaz.
// IMGUI only reaches the screen in a windowed editor: in batch mode the test is ignored (run Unity without -batchmode).
public class InventoryGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(120000)]
    public IEnumerator ARightClickOnAFullCanteenDrinksIt()
    {
        var g = Game.Guild;
        Empty(g.PlayerGear);
        g.BossThirst = 0;
        g.PlayerGear.AddResource(ShowcaseTuning.FullCanteenId, 1);
        Call("OpenInventoryMenu");
        yield return new WaitForSecondsRealtime(1.5f);
        if (!Application.isBatchMode)
        {
            Directory.CreateDirectory(Folder);
            yield return Shot("inventario_efectos_sed");
        }
        int cell = FindResourceBagIndex(g.PlayerGear);
        typeof(GuildBootstrap).GetMethod("UseFromBackpack", Any).Invoke(Game, new object[] { cell, g.PlayerGear.Backpack[cell], false });
        yield return new WaitForSeconds(ConsumableTuning.CanteenUseSeconds + 1f);
        Assert.Greater(g.BossThirst, 40, "it drank");
        Assert.AreEqual((0, 1), (g.PlayerGear.CountResource(ShowcaseTuning.FullCanteenId), g.PlayerGear.CountResource(ShowcaseTuning.CanteenId)));
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator ARightClickEatsBreadAndRawFood()
    {
        var g = Game.Guild;
        foreach (string id in new[] { NeedsTuning.BreadId, ForestLootTuning.AppleId, ForestLootTuning.CarrotId, ForestLootTuning.CabbageId, ForestLootTuning.PotatoId })
        {
            Empty(g.PlayerGear);
            g.BossHunger = 20;
            g.PlayerGear.AddResource(id, 1);
            Call("OpenInventoryMenu");
            yield return null;
            int cell = FindResourceBagIndex(g.PlayerGear);
            typeof(GuildBootstrap).GetMethod("UseFromBackpack", Any).Invoke(Game, new object[] { cell, g.PlayerGear.Backpack[cell], false });
            yield return new WaitForSeconds(Consumables.Find(id).UseSeconds + 0.5f);
            Assert.AreEqual(0, g.PlayerGear.CountResource(id), $"{id} was eaten");
            Assert.Greater(g.BossHunger, 25, id);
        }
    }

    // The backpack cell keeps the release's event, so the bar has to notice the button by itself, in every slot.
    [UnityTest, Timeout(60000)]
    public IEnumerator ADraggedItemLandsOnEverySlotWhenTheButtonIsLetGo()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        // As ArenaFixture: the simulated mouse counts even when the window has no focus.
        var before = UnityEngine.InputSystem.InputSystem.settings;
        var settings = Object.Instantiate(before);
        settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        UnityEngine.InputSystem.InputSystem.settings = settings;
        var mouse = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
        mouse.MakeCurrent();
        var pad = new GameObject("DragPad").AddComponent<DragPad>();
        try
        {
            for (int slot = 0; slot < QuickBar.Size; slot++)
            {
                var bar = new QuickBar();
                pad.Bar = bar;
                pad.Slot = slot;
                pad.Hud.BeginDrag(NeedsTuning.BreadId);
                foreach (ushort button in new ushort[] { 1, 0 })
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { buttons = button });
                    yield return null; // the state is read
                    yield return null;
                    int drawn = pad.Drawn;
                    float until = Time.realtimeSinceStartup + 5f;
                    while (pad.Drawn < drawn + 2 && Time.realtimeSinceStartup < until) yield return null; // an unfocused window repaints when it likes
                    Assert.AreEqual(button == 1, UnityEngine.InputSystem.Mouse.current.leftButton.isPressed, "the simulated button");
                    Assert.AreEqual(button == 1 ? null : NeedsTuning.BreadId, bar[slot], $"slot {slot + 6}, button {button}; {pad.Drawn} repaints, {pad.Seen}; the bar holds [{string.Join(",", bar.ToArray())}]");
                }
            }
        }
        finally
        {
            Object.Destroy(pad.gameObject);
            UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
            UnityEngine.InputSystem.InputSystem.settings = before;
            Object.Destroy(settings);
        }
    }

    sealed class DragPad : MonoBehaviour
    {
        public readonly QuickBarHud Hud = new QuickBarHud();
        public QuickBar Bar;
        public int Slot, Drawn;
        public string Seen = "never drawn";

        void OnGUI()
        {
            if (Bar == null || Event.current.type != EventType.Repaint) return;
            var real = Event.current;
            var bounds = QuickBarHud.Bounds(false);
            var at = new Vector2(bounds.x + bounds.width * (Slot + 0.5f) / QuickBar.Size, bounds.yMax - 5f);
            Event.current = new Event { type = EventType.Repaint, mousePosition = at };
            Seen = $"cursor {at}, event {Event.current.type} {Event.current.mousePosition}, bar {bounds}, held {typeof(QuickBarHud).GetField("dragHeld", Any).GetValue(Hud)}";
            try { Hud.Draw(Bar, _ => 1, null, null, false, out _); }
            finally { Event.current = real; }
            Drawn++;
        }
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureInventoryWithGear()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        foreach (bool female in new[] { false, true })
        {
            var look = new CharacterLook { Name = "Prueba", Female = female, Values = new System.Collections.Generic.Dictionary<string, int>() };
            Game.Guild.PlayerLook = look;
            Call("SpawnPlayerBody");
            var gear = Game.Guild.PlayerGear;
            Empty(gear);
            Call("GiveTestGear");
            DressWithBest(gear);
            Call("OpenInventoryMenu");
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            string sex = female ? "mujer" : "hombre";
            Assert.IsNotNull(GameObject.Find("InventarioFigura"), "the preview builds the Boss's figure");
            yield return Shot($"inventario_{sex}_combate");

            int bestGearIndex = FindBestGearBagIndex(gear);
            Assert.GreaterOrEqual(bestGearIndex, 0, "the backpack has a weapon or armour item for the tooltip shot");
            Field("inventoryForcedHover").SetValue(Game, bestGearIndex);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot($"inventario_{sex}_tooltip");

            int resourceIndex = FindResourceBagIndex(gear);
            Assert.GreaterOrEqual(resourceIndex, 0, "the backpack has a resource stack for the resource tooltip shot");
            Field("inventoryForcedHover").SetValue(Game, resourceIndex);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot($"inventario_{sex}_tooltip_recurso");

            Field("inventoryForcedHover").SetValue(Game, -1);

            Field("inventoryYawTarget").SetValue(Game, 180f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot($"inventario_{sex}_combate_espalda");

            Field("inventoryYawTarget").SetValue(Game, 0f);
            Field("inventoryCivilTab").SetValue(Game, true);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot($"inventario_{sex}_civil");

            Field("inventoryCivilTab").SetValue(Game, false);
            var pageField = Field("inventoryPage");
            // the "Oficios" page (2026-12-07): a Tailor past Oficial, a beginner Blacksmith, the rest unlearned
            Game.Guild.SetBossMainJobLevel(MainJob.Tailor, 30);
            Game.Guild.SetBossMainJobLevel(MainJob.Blacksmith, 1);
            pageField.SetValue(Game, System.Enum.Parse(pageField.FieldType, "Jobs"));
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot($"inventario_{sex}_oficios");

            Call("CloseInventoryMenu");
            yield return null;
            Assert.IsNull(GameObject.Find("InventarioEscenario"), "closing the window removes the preview stage");
        }
    }

    // Equips the best (highest rarity) heavy piece of each slot, a sword with a shield, and a garment in each civil slot.
    static void DressWithBest(BossGear gear)
    {
        foreach (GearSlot slot in System.Enum.GetValues(typeof(GearSlot)))
        {
            Equip(gear, i => gear.Backpack[i].Kind == GearKind.Armour && gear.Backpack[i].Weight == Armour.Plate && gear.Backpack[i].Slot == slot);
            Equip(gear, i => gear.Backpack[i].Kind == GearKind.Garment && gear.Backpack[i].Slot == slot);
        }
        // The weapons are rolled: take any one-handed one that is not a shield or orb, and a shield if the roll gave one.
        Equip(gear, i => gear.Backpack[i].Kind == GearKind.Weapon && gear.Backpack[i].Weapon.Hands == Handedness.OneHanded
            && gear.Backpack[i].Weapon.Family != WeaponFamily.Shield && gear.Backpack[i].Weapon.Family != WeaponFamily.Orb, false);
        Equip(gear, i => gear.Backpack[i].Kind == GearKind.Weapon && gear.Backpack[i].Weapon.Family == WeaponFamily.Shield, false);
    }

    // A fresh bag and nothing worn, so a second pass starts like the first.
    static void Empty(BossGear gear)
    {
        foreach (GearSlot slot in System.Enum.GetValues(typeof(GearSlot)))
        {
            gear.Unequip(slot);
            gear.Unequip(slot, true);
        }
        gear.UnequipHand(false);
        gear.UnequipHand(true);
        System.Array.Clear(gear.Backpack, 0, gear.Backpack.Length);
    }

    static void Equip(BossGear gear, System.Func<int, bool> match, bool required = false)
    {
        int best = -1;
        for (int i = 0; i < gear.Backpack.Length; i++)
            if (gear.Backpack[i] != null && match(i) && (best < 0 || gear.Backpack[i].Rarity > gear.Backpack[best].Rarity)) best = i;
        if (best < 0 && !required) return;
        Assert.GreaterOrEqual(best, 0, "the test gear has the piece");
        Assert.IsTrue(gear.Equip(best));
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] inventario {name} {tex.width}x{tex.height}");
        Object.Destroy(tex);
    }

    static int FindBestGearBagIndex(BossGear gear)
    {
        int best = -1;
        for (int i = 0; i < gear.Backpack.Length; i++)
        {
            var item = gear.Backpack[i];
            if (item == null || (item.Kind != GearKind.Weapon && item.Kind != GearKind.Armour)) continue;
            if (best < 0
                || item.Rarity > gear.Backpack[best].Rarity
                || (item.Rarity == gear.Backpack[best].Rarity && item.Kind == GearKind.Weapon && gear.Backpack[best].Kind != GearKind.Weapon))
            {
                best = i;
            }
        }
        return best;
    }

    static int FindResourceBagIndex(BossGear gear)
    {
        for (int i = 0; i < gear.Backpack.Length; i++)
            if (gear.Backpack[i] != null && gear.Backpack[i].Kind == GearKind.Resource)
                return i;
        return -1;
    }

    static FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, Any);

    void Call(string method) => typeof(GuildBootstrap).GetMethod(method, Any).Invoke(Game, null);
}

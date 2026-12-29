using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The storeroom's furniture showing the guild's real goods, and the sale from the Boss's hand to the customer's, step by step.
// Screens go to docs/galeria/almacen (windowed editor only: IMGUI is not drawn in batch mode).
public class StoreroomPlayTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "almacen"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    static Rect Room => GuildHall.InnerRect(GuildHall.CurrentPlan.Rooms.First(r => r.Kind == RoomKind.Storage).Rect);

    IEnumerator Furnish()
    {
        Game.Guild.Copper = 5000;
        var r = Room;
        float north = r.yMax - 0.27f, west = r.xMin + 0.24f, east = r.xMax - 0.3f;
        var spots = new[]
        {
            (FurnitureType.StorageRack, new Vector3(r.center.x - 1.3f, 0f, north), 0f), (FurnitureType.StorageRack, new Vector3(r.center.x + 0.75f, 0f, north), 0f),
            (FurnitureType.StoreWeaponRack, new Vector3(west, 0f, r.center.y - 0.4f), -90f),
            (FurnitureType.StoreArmourStand, new Vector3(east, 0f, r.center.y + 0.9f), 90f), (FurnitureType.StoreArmourStand, new Vector3(east, 0f, r.center.y - 0.6f), 90f),
        };
        foreach (var (type, at, yaw) in spots)
            Assert.IsTrue(Game.TryPlaceDecorationLikeBoss(type, at, yaw, out _, snap: false), $"{type} at {at}: {string.Join(" / ", Log.TakeLast(2))}");
        yield return null;
    }

    static void Fill(Guild g, int seed, int products, int weapons, bool outfits)
    {
        var ids = new[] { "piel_lobo", Guild.WoodId, Guild.StoneId, "hierbas", "mineral_hierro", "lingote_hierro", "carbon", "pocion", "antidoto", "trigo", "pan", "antorcha",
            "colmillo_ogro", "seda_arana", "gel_slime", "mineral_cobre", "lingote_cobre", "flor_lunar", "lana", "lino", "cuero", "sal", "hueso_antiguo", "insignia_clan" };
        g.Stock.Clear();
        for (int i = 0; i < products; i++) g.Stock[ids[i]] = new[] { 3, 8, 20, 45 }[(i + seed) % 4];
        g.Storage.Clear();
        var families = (WeaponFamily[])System.Enum.GetValues(typeof(WeaponFamily));
        for (int i = 0; i < weapons; i++) g.Storage.Add(WeaponGenerator.Generate(families[(i + seed) % families.Length], seed * 100 + i));
        g.ArmourStorage.Clear();
        if (!outfits) return;
        foreach (var (weight, look) in new[] { (Armour.Plate, 9001), (Armour.Leather, 9004) })
            foreach (var slot in ArmouryTuning.BuyOrder) g.ArmourStorage.Add(GearItem.OfArmour(slot, weight, Rarity.Uncommon, look));
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator TheFurnitureShowsWhatIsStoredAndMakesRoomForMore()
    {
        yield return Furnish();
        var g = Game.Guild;
        Assert.AreEqual((350, 50, 50), (g.StockCapacity, g.WeaponStorageCapacity, g.ArmourStorageCapacity));
        Fill(g, 0, 0, 0, false);
        yield return Look("vacio");
        Fill(g, 1, 7, 4, false);
        yield return Look("algo");
        Fill(g, 0, 24, 10, true);
        yield return Look("lleno");
        yield return CloseUps("lleno");
        foreach (var r in Object.FindObjectsByType<StoreFurniture>().SelectMany(f => f.GetComponentsInChildren<Renderer>()))
            foreach (var m in r.sharedMaterials)
                Assert.IsTrue(m && m.shader && m.shader.isSupported && !m.shader.name.Contains("Error"), $"{r.name}: {(m ? m.name + " " + m.shader.name : "no material")}");

        var shelves = Object.FindObjectsByType<StoreShelf>();
        Assert.AreEqual(24, shelves.Sum(s => s.GetComponentsInChildren<TextMesh>().Length), "a name for each product");
        Assert.AreEqual(10, Object.FindAnyObjectByType<StoreWeaponRack>().transform.Find("Guardado").childCount);
        foreach (var stand in Object.FindObjectsByType<StoreArmourStand>())
        {
            Assert.Greater(stand.transform.Find("Guardado").GetComponentsInChildren<MeshRenderer>().Length, 3, "an outfit on each stand");
            var b = StoreFurniture.BoundsOf(stand.transform.Find("Guardado").gameObject);
            Assert.AreEqual(0.08f, b.min.y, 0.04f, "the boots stand on the foot of the stand");
            Assert.That(b.max.y, Is.InRange(1.5f, 2.1f));
        }
        TestContext.WriteLine("triangles: " + string.Join(", ", Object.FindObjectsByType<StoreFurniture>().Select(f => f.name + " "
            + f.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh).Sum(m => Enumerable.Range(0, m.sharedMesh.subMeshCount).Sum(i => (long)m.sharedMesh.GetIndexCount(i))) / 3)));

        Game.Save();
        yield return BootScene();
        Assert.AreEqual(350, Game.Guild.StockCapacity, "the furniture counts after a load");
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator TheBossFetchesThePieceSetsThePriceAndTheCustomerWearsIt()
    {
        yield return BootWithCustomer();
        yield return Furnish();
        var g = Game.Guild;
        Fill(g, 0, 12, 8, true);
        var a = g.Adventurers.Single(x => x.Name == "Tobias");
        var npc = Npcs().Single(n => n.Data == a);
        yield return WaitForCustomer(npc);
        Assert.AreEqual(GearSlot.Chest, Game.PendingWish.Slot);

        yield return Press(Key.E);
        Assert.IsTrue(Game.TradeNoteShown);
        yield return Screen("venta_1_pide");
        yield return Press(Key.E);
        Assert.IsTrue(Game.FetchingForCustomer && !Game.TradeNoteShown);

        var stand = Object.FindObjectsByType<StoreArmourStand>().First();
        StandBefore(stand.transform, 1.5f);
        yield return Screen("venta_2_busca");
        yield return Press(Key.E);
        Assert.IsTrue(Game.StorageMenuShown);
        yield return Screen("venta_3_elige");
        var piece = g.ArmourStorage.First(p => g.Suits(Game.PendingWish, p));
        Call("TakeForCustomer", piece);
        Assert.AreSame(piece, Game.HeldPiece);
        Assert.IsFalse(Game.StorageMenuShown);
        yield return Screen("venta_4_lleva");

        BehindShop();
        yield return null;
        yield return Press(Key.E);
        Assert.IsTrue(Game.TradeNoteShown);
        int fair = g.HandPrice(piece);
        Set("handPrice", fair * 3);
        yield return Press(Key.E);
        Assert.IsNull(a.Armour[(int)GearSlot.Chest], "three times its price is too dear");
        Assert.IsTrue(Game.TradeNoteShown && Game.HeldPiece == piece);
        yield return Screen("venta_5_cara");
        Set("handPrice", fair);
        int purse = a.Copper, till = g.Copper;
        yield return Press(Key.E);
        Assert.AreSame(piece, a.Armour[(int)GearSlot.Chest]);
        Assert.AreEqual((purse - fair, till + fair - Kingdoms.ApplySaleTax(g.Kingdom, fair)), (a.Copper, g.Copper));
        Assert.IsNull(Game.HeldPiece);
        Assert.IsFalse(g.ArmourStorage.Contains(piece) || Game.TradeNoteShown);
        yield return Screen("venta_6_contento");
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator SayingNoBringsAnotherRequestAndForgettingTheCustomerCostsAGrudge()
    {
        yield return BootWithCustomer();
        var g = Game.Guild;
        g.CrownArmourPack = true; // nobody asks for armour in a guild that has never dealt in it
        var a = g.Adventurers.Single(x => x.Name == "Tobias");
        var npc = Npcs().Single(n => n.Data == a);
        yield return WaitForCustomer(npc);
        yield return Press(Key.E);
        yield return Press(Key.Q);
        Assert.AreEqual(npc, Game.TradeAsker);
        Assert.AreEqual(GearSlot.Head, Game.PendingWish.Slot, "the next thing it lacks");
        yield return null;
        yield return Press(Key.E);
        yield return Press(Key.E);
        Assert.IsTrue(Game.FetchingForCustomer);
        var request = typeof(GuildBootstrap).GetProperty("ActiveTradeRequest", Any).GetValue(Game);
        request.GetType().GetField("FetchLeft").SetValue(request, 0f); // its time is up at the next frame, however short
        yield return null;
        yield return null;
        Assert.AreNotEqual(npc, Game.TradeAsker);
        Assert.IsTrue(a.Memories.Entries.Any(m => m.Kind == MemoryKind.RefusedByBoss));
    }

    IEnumerator BootWithCustomer()
    {
        var people = new[] { new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, Copper = 9000, ViewerId = "tobias", Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full } };
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 5000, Day = 1, ReceptionistDismissed = true,
            DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Tobias")) + 11), Adventurers = people.ToList(),
        });
        yield return BootScene();
        var g = Game.Guild;
        foreach (var x in g.Adventurers) if (x.Name != "Tobias") x.Copper = 0;
        foreach (var x in g.Adventurers) if (x.Name == "Tobias") x.MainHand = Enumerable.Range(0, 5000).Select(i => WeaponGenerator.Generate(WeaponFamily.Sword, i)).First(w => w.Rarity == Rarity.Uncommon);
        g.ShelfUnits.Clear();
        g.ArmourSaleList.Clear();
        Set("nextWishAt", 0f);
    }

    IEnumerator WaitForCustomer(AdventurerNpc npc)
    {
        BehindShop();
        Time.timeScale = 20;
        float until = Time.time + 400;
        while (!(Game.TradeAsker == npc && npc.AtPlotSpot) && Time.time < until) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(Game.TradeAsker == npc && npc.AtPlotSpot, $"{npc.name} asks at the shop (it is {npc.Current})");
        Assert.IsNotNull(Game.PendingWish, "it wants something that is not on display");
        yield return null;
    }

    void BehindShop() => StandBefore(Game.ShopCounterPiece, -1.15f);

    // metres in front of the piece (its front is local -z), looking at it.
    void StandBefore(Transform piece, float metres, float height = 1.1f, float pitch = 8f)
    {
        var at = piece.TransformPoint(new Vector3(0f, 0f, -metres));
        PutBossAt(new Vector3(at.x, height, at.z));
        var look = piece.position - Boss.transform.position;
        look.y = 0f;
        Boss.transform.rotation = Quaternion.LookRotation(look);
        Set("pitch", pitch);
        ((Transform)typeof(GuildBootstrap).GetField("cam", Any).GetValue(Game)).localEulerAngles = new Vector3(pitch, 0f, 0f);
    }

    IEnumerator Look(string name)
    {
        var r = Room;
        PutBossAt(new Vector3(r.center.x, 1.1f, r.yMin + 0.35f));
        Boss.transform.rotation = Quaternion.identity;
        Set("pitch", 6f);
        for (float t = Time.unscaledTime + 2.5f; Time.unscaledTime < t;) yield return null; // a stand is dressed at each look at the stock
        yield return Screen("almacen_" + name);
    }

    IEnumerator CloseUps(string name)
    {
        StandBefore(Object.FindObjectsByType<StoreShelf>().OrderBy(s => s.transform.position.x).First().transform, 1.9f);
        yield return Screen($"almacen_{name}_estante");
        StandBefore(Object.FindAnyObjectByType<StoreWeaponRack>().transform, 2.2f, pitch: 14f);
        yield return Screen($"almacen_{name}_armero");
        var stands = Object.FindObjectsByType<StoreArmourStand>().OrderBy(s => s.transform.position.z).ToArray();
        for (int i = 0; i < stands.Length; i++)
        {
            StandBefore(stands[i].transform, 2f, pitch: 14f);
            yield return Screen($"almacen_{name}_perchero{i}");
        }
    }

    IEnumerator Screen(string name)
    {
        if (Application.isBatchMode) { yield return null; yield break; }
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = false; // no cyan stand-ins in the pictures
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1600, 900, "QA");
#endif
        for (int i = 0; i < 6; i++) yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), tex.EncodeToJPG(88));
        Object.Destroy(tex);
    }

    void Set(string field, object value) => typeof(GuildBootstrap).GetField(field, Any).SetValue(Game, value);

    void Call(string method, params object[] args) =>
        typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length).Invoke(Game, args);
}

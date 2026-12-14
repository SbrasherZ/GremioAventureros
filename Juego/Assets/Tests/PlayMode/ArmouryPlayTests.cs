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

// A full iron plate set, for the tests that look at plated adventurers (nobody has one for free since 2026-11-29).
public static class TestArmour
{
    public static Adventurer Plated(this Adventurer a)
    {
        foreach (var slot in ArmouryTuning.BuyOrder) a.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Plate, Rarity.Common, 1);
        return a;
    }

    public static List<GearItemData> PlateData() => Enumerable.Range(0, GearTuning.SlotCount)
        .Select(i => new GearItemData { Kind = GearKind.Armour, Slot = (GearSlot)i, Weight = Armour.Plate, Rarity = Rarity.Common, Seed = 1 }).ToList();
}

// The shop counter's armour: the tab before and after the Crown's pack, a viewer's adventurer asking for a piece, buying it and
// being redrawn, a rejection, and the system's line for a find. Screens at 1080p and 720p go to docs/galeria/tienda_equipo.
public class ArmouryPlayTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "tienda_equipo"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(300000)]
    public IEnumerator AViewersAdventurerQueuesForItsChestPieceAndWearsItAtOnce()
    {
        yield return BootWith(copper: 500, pack: true, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, Copper = 390, ViewerId = "tobias" },
            new AdventurerData { Name = "Mira", Class = AdventurerClass.Warrior, Gender = Gender.Female, Level = 1, Water = 1 },
        });
        var guild = Game.Guild;
        var tobias = guild.Adventurers.Single(a => a.Name == "Tobias");
        var npc = Npcs().Single(n => n.Data == tobias);
        Assert.IsEmpty(PlatesOf(npc), "a Knight arrives in the uniform");
        yield return WaitForAsker(npc);
        yield return Press(Key.E);
        Assert.IsTrue(Game.TradeNoteShown);
        var offer = Game.PendingTradeOffer;
        Assert.IsNotNull(offer.Armour, $"it asks for {string.Join(", ", offer.Items)} at {offer.Price}");
        Assert.AreEqual(GearSlot.Chest, offer.Armour.Slot);
        yield return Screens("pedido_mostrador");
        int till = guild.Copper;
        yield return Press(Key.E);
        Assert.IsFalse(Game.TradeNoteShown);
        Assert.AreEqual(offer.Armour.Seed, tobias.Armour[(int)GearSlot.Chest].Seed); // the offer is renewed every frame
        Assert.AreEqual(390 - offer.Price, tobias.Copper);
        Assert.AreEqual(till + offer.Price - Guild.ArmourCrownCost(offer.Armour), guild.Copper);
        yield return null;
        yield return null;
        CollectionAssert.Contains(PlatesOf(npc), "peto_placas_m");
        CollectionAssert.DoesNotContain(PlatesOf(npc), "grebas_m");
        Assert.IsFalse(Worn(npc).Any(n => n.StartsWith("uniforme_arriba")), "the plate covers the uniform's top");
        Assert.IsTrue(Worn(npc).Any(n => n.StartsWith("uniforme_pantalon")), "and the rest of the uniform stays");
        Assert.IsTrue(Log.Any(l => l.StartsWith(SpanishText.Polish($"El Jefe le vendió un peto de hierro (Común) a {npc.Data.ShownName}"))));
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ARejectedViewersAdventurerStaysWithoutThePieceAndMayBeCalledAway()
    {
        yield return BootWith(copper: 500, pack: true, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, Copper = 390, ViewerId = "tobias" },
        });
        var tobias = Game.Guild.Adventurers.Single(a => a.Name == "Tobias");
        var npc = Npcs().Single(n => n.Data == tobias);
        yield return WaitForAsker(npc);
        yield return Press(Key.E);
        yield return Press(Key.Q);
        Assert.IsTrue(Log.Any(l => l == SpanishText.Polish($"El Jefe rechazó la compra de {npc.Data.ShownName}")));
        Assert.AreEqual((390, 0), (tobias.Copper, tobias.Armour.Count(p => p != null)));
        Assert.AreNotEqual(npc, Game.TradeAsker);
        // Half a day later it asks again; a !mision of its viewer takes it out of the line.
        Game.Guild.DayTime += Guild.DaySeconds * 0.45;
        ((Dictionary<Adventurer, double>)typeof(GuildBootstrap).GetField("tradeAskCooldownUntil", Any).GetValue(Game)).Clear();
        yield return WaitForAsker(npc);
        typeof(GuildBootstrap).GetMethod("OnChat", Any).Invoke(Game, new object[] { "tobias", "tobias", "!mision" });
        yield return null;
        yield return null;
        Assert.AreEqual(AdventurerNpc.State.ToBoard, npc.Current);
        Assert.AreNotEqual(npc, Game.TradeAsker);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheArmourTabAndTheAnnouncements()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        yield return BootWith(copper: 1500, pack: false, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, ViewerId = "tobias" },
        });
        var guild = Game.Guild;
        typeof(GuildBootstrap).GetMethod("OpenShowcaseMenu", Any).Invoke(Game, null);
        var tab = typeof(GuildBootstrap).GetField("counterMenuTab", Any);
        tab.SetValue(Game, System.Enum.Parse(tab.FieldType, "Armour"));
        yield return Screens("pestana_antes_del_pack");
        Assert.IsTrue(guild.BuyCrownArmourPack());
        typeof(GuildBootstrap).GetField("armourWeightShown", Any).SetValue(Game, 3);
        yield return Screens("pestana_hierro");
        typeof(GuildBootstrap).GetField("armourWeightShown", Any).SetValue(Game, 1);
        yield return Screens("pestana_cuero");
        guild.ArmourStorage.Add(GearItem.OfArmour(GearSlot.Head, Armour.Plate, Rarity.Uncommon, 5));
        guild.ArmourStorage.Add(GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Epic, 6));
        guild.PutArmourOnSale(guild.ArmourStorage[0], guild.SuggestedArmourPrice(guild.ArmourStorage[0]));
        typeof(GuildBootstrap).GetField("showcaseScroll", Any).SetValue(Game, new Vector2(0, 10000));
        yield return Screens("pestana_almacen");
        typeof(GuildBootstrap).GetMethod("CloseShowcaseMenu", Any).Invoke(Game, null);

        // The system's lines for what two adventurers brought back.
        var tobias = guild.Adventurers[0];
        var finds = typeof(GuildBootstrap).GetMethod("Finds", BindingFlags.NonPublic | BindingFlags.Static);
        var tell = typeof(GuildBootstrap).GetMethod("TellFinds", Any);
        var chest = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Common, 1);
        tobias.Armour[(int)GearSlot.Chest] = chest;
        var axe = WeaponGenerator.Generate(WeaponFamily.Axe, 5, null, Rarity.Uncommon);
        tobias.Equip(axe);
        var mission = new Mission("Encargo de prueba", Rank.F, false, 10);
        string told = (string)tell.Invoke(Game, new[] { tobias, finds.Invoke(null, new object[] { tobias, axe, chest }), mission });
        Assert.IsTrue(Log.Any(l => l == SpanishText.Polish($"{tobias.ShownName} encontró un peto de hierro (Común) y se lo puso")), string.Join("\n", Log));
        typeof(GuildBootstrap).GetMethod("ReportToViewer", Any).Invoke(Game, new object[] { tobias, mission, MissionResult.Success, 1, Rank.F, told, null });
        yield return Screens("anuncio");
        typeof(GuildBootstrap).GetField("inspectedNpc", Any).SetValue(Game, Npcs().Single(n => n.Data == tobias));
        yield return Screens("ficha");
    }

    IEnumerator BootWith(int copper, bool pack, AdventurerData[] adventurers)
    {
        foreach (var a in adventurers) { a.Hunger = NeedsTuning.Full; a.Thirst = NeedsTuning.Full; }
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = copper, Day = 1, CrownArmourPack = pack, ReceptionistDismissed = true,
            DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer(adventurers[0].Name)) + 11), Adventurers = adventurers.ToList(),
        });
        yield return BootScene();
        foreach (var a in Game.Guild.Adventurers)
            if (System.Array.TrueForAll(adventurers, x => x.Name != a.Name)) a.Copper = 0; // whoever is summoned meanwhile must not queue at the shop ahead of the test's adventurer
        Assert.IsFalse(Game.Guild.ReceptionistHired);
    }

    IEnumerator WaitForAsker(AdventurerNpc npc)
    {
        var counter = Game.ShopCounterPiece;
        PutBossAt(counter.TransformPoint(new Vector3(0f, 1.1f, 1.1f)));
        Vector3 look = counter.position - Boss.transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f) Boss.transform.rotation = Quaternion.LookRotation(look);
        Time.timeScale = 20;
        float until = Time.time + 400;
        while (!(Game.TradeAsker == npc && npc.AtPlotSpot) && Time.time < until) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(Game.TradeAsker == npc && npc.AtPlotSpot, $"{npc.name} asks at the shop counter (it is {npc.Current})");
    }

    static List<string> Worn(AdventurerNpc npc) => npc.GetComponentInChildren<HeavyArmour>().Renderers.Where(r => r).Select(r => r.name).ToList();
    static List<string> PlatesOf(AdventurerNpc npc) => Worn(npc).Where(n => !n.StartsWith("uniforme")).ToList();

    IEnumerator Screens(string name)
    {
        if (Application.isBatchMode) yield break;
        Directory.CreateDirectory(Folder);
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, $"{name}_{h}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}

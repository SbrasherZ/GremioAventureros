using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The Boss's own money on screen: the inventory, the office's till tab, the shop counter, a neighbour's shop and the top sign of
// both modes. Screens at 1080p and 720p go to docs/galeria/bolsillo (windowed editor only: IMGUI is not drawn in batch mode).
public class BossPursePlayTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "bolsillo"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(300000)]
    public IEnumerator ANewBossStartsWithHisOwnMoneyAndTheDawnPaysHisSalary()
    {
        var guild = Game.Guild;
        Assert.AreEqual(Guild.StartingBossCopper, guild.BossCopper);
        int till = guild.Copper, day = guild.Day;
        guild.DayTime = Guild.DaySeconds - 1;
        while (guild.Day == day) yield return null;
        Assert.AreEqual(Guild.StartingBossCopper + guild.BossSalary, guild.BossCopper);
        Assert.IsTrue(Log.Any(l => l.Contains("la Corona te pagó tu sueldo: 40c")), string.Join("\n", Log));
        Assert.GreaterOrEqual(guild.Copper, till - 1);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureThePurse()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Boot(new AdventurerData { Name = "Mira", Class = AdventurerClass.Healer, Level = 1, Water = 1 });
        yield return BootScene();
        var guild = Game.Guild;
        Call("OpenInventoryMenu");
        yield return Screens("inventario");
        Call("CloseInventoryMenu");

        Call("OpenBossMenu");
        SetEnum("bossTab", "Till");
        yield return Screens("sillon_caja");
        Assert.IsTrue(guild.ContributeToTill(100));
        yield return Screens("sillon_tras_aportar");
        Set("showBossMenu", false);

        Call("OpenShowcaseMenu");
        SetEnum("counterMenuTab", "Armour");
        typeof(GuildBootstrap).GetField("armourWeightShown", Any).SetValue(Game, 3);
        yield return Screens("mostrador_armaduras");
        guild.BossCopper = 20;
        yield return Screens("mostrador_sin_monedas");
        SetEnum("counterMenuTab", "Utensils");
        yield return Screens("mostrador_utensilios");
        SetEnum("counterMenuTab", "Guild");
        yield return Screens("mostrador_gremio");
        Call("CloseShowcaseMenu");

        guild.BossCopper = 250;
        var shop = new Home { Plot = 0, IsShop = true, Owner = guild.Adventurers[0] };
        shop.ShopForSale["pan"] = 6;
        shop.ShopForSale["piel_lobo"] = 8;
        guild.Homes.Add(shop);
        Call("OpenShopMenu", shop);
        yield return Screens("tienda_npc");
        Call("CloseShopMenu");
        guild.Homes.Remove(shop);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheShopSlotsAndTheOrders()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Boot(new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, Copper = 10 });
        yield return BootScene();
        var guild = Game.Guild;
        guild.StockNewShop();
        guild.ShelfUnits[ShowcaseTuning.CanteenId] = 6;
        guild.ShelfUnits[ShowcaseTuning.TorchId] = 0;
        guild.Stock[ShowcaseTuning.CanteenId] = 9;
        guild.Stock["piel_lobo"] = 26;
        guild.Stock[Guild.WoodId] = 14;
        guild.ListResource("piel_lobo");
        Call("OpenShowcaseMenu");
        yield return Screens("tienda_casillas");
        Call("CloseShowcaseMenu");
        guild.OrderSupplies(ShowcaseTuning.CanteenId, 10);
        guild.SetStandingOrder(NeedsTuning.WheatId, 20);
        SetEnum("bossTab", "Supplies");
        Set("showBossMenu", true);
        yield return Screens("oficina_pedidos");
        SetEnum("supplyTab", "Armour");
        yield return Screens("oficina_pedidos_armaduras");
        Set("showBossMenu", false);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheAdventurersSignAndInventory()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Boot(new AdventurerData { Name = "Yo", Class = AdventurerClass.Warrior, Level = 1, Water = 1, Copper = 135, ViewerId = Guild.PlayerViewerId });
        yield return BootScene();
        Assert.IsTrue(Game.Guild.AdventurerMode);
        yield return Screens("aventurero_cartel");
        Call("OpenInventoryMenu");
        yield return Screens("aventurero_inventario");
        Call("CloseInventoryMenu");
    }

    void Boot(AdventurerData a)
    {
        a.Hunger = NeedsTuning.Full;
        a.Thirst = NeedsTuning.Full;
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 1500, BossCopper = 250, Day = 2, CrownArmourPack = true,
            DayTime = Guild.TimeAt(10), Adventurers = new List<AdventurerData> { a },
        });
    }

    IEnumerator Screens(string name)
    {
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

    void Set(string field, object value) => typeof(GuildBootstrap).GetField(field, Any).SetValue(Game, value);

    void SetEnum(string field, string value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        f.SetValue(Game, System.Enum.Parse(f.FieldType, value));
    }

    void Call(string method, params object[] args) =>
        typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length).Invoke(Game, args);
}

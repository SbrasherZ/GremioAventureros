using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Every menu in the HUD's dress, on a guild with things in it, at 1280x720 and 1920x1080, into Logs/screenshots/menus.
// IMGUI only reaches the screen in a windowed editor.
public class MenuGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "menus"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheMenus()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        var guild = Game.Guild;
        Time.timeScale = 20;
        yield return new WaitForSeconds(60); // a party gets to the counter, the office has news
        Time.timeScale = 1;
        Stock(guild);
        guild.PlayerLook = new CharacterLook { Name = "Prueba", Female = true, Values = new System.Collections.Generic.Dictionary<string, int>() };
        Call("SpawnPlayerBody");
        PutBossAt(AtCounter);
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            string p = $"{h}_";

            Call("OpenBossMenu");
            for (int i = 0; i < 6; i++) { SetEnum("bossTab", i); yield return Shot($"{p}oficina_{i}"); }
            Set("showBossMenu", false);

            if (Game.PartyClosed) { Call("OpenPartyNote"); yield return Shot(p + "solicitud"); Call("ClosePartyNote"); }
            else Debug.Log("[QA] menus: no party waiting");
            Call("OpenContractsMenu"); yield return Shot(p + "tablon"); Call("CloseContractsMenu");

            Call("OpenInventoryMenu");
            foreach (var page in new[] { "Stats", "Character", "Skills", "Jobs", "Bestiary", "Expression", "Pet", "Clan" })
            {
                Game.SelectInventoryPageForTest(page);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot($"{p}personaje_{page}");
            }
            foreach (var (page, name, at) in new[] { ("Skills", "habilidad", new Vector2(0.2f, 0.27f)), ("Skills", "pasiva", new Vector2(0.6f, 0.26f)), ("Stats", "atributo", new Vector2(0.55f, 0.22f)) })
            {
                Game.SelectInventoryPageForTest(page);
                Hover(new Vector2(w * at.x, h * at.y));
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot($"{p}detalle_{name}");
            }
            Hover(null);
            Game.SelectInventoryPageForTest("Character");
            Set("inventoryCivilTab", true);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot(p + "personaje_civil");
            Set("inventoryCivilTab", false);
            Set("inventoryForcedHover", 0);
            yield return Shot(p + "personaje_objeto");
            Call("CloseInventoryMenu");

            Call("OpenShowcaseMenu");
            foreach (var tab in new[] { "Guild", "Armour", "Appraisal" }) { SetEnum("counterMenuTab", tab); yield return Shot($"{p}tienda_{tab}"); }
            Call("CloseShowcaseMenu");
            Call("OpenStorageMenu");
            foreach (var tab in new[] { "Weapons", "Resources", "Armour" }) { SetEnum("storageTab", tab); yield return Shot($"{p}almacen_{tab}"); }
            Call("CloseStorageMenu");
            Call("OpenStorageAlchemyTab"); yield return Shot(p + "alquimia"); Call("CloseStorageMenu");
            Call("OpenShopMenu", TownShop(guild)); yield return Shot(p + "tienda_pueblo"); Call("CloseShopMenu");
        }
    }

    static void Hover(Vector2? at) => typeof(GuildBootstrap).Assembly.GetType("HudKit").GetField("mouseForTest", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, at);

    [TearDown]
    public void LetTheMouseGo() => Hover(null);

    static void Stock(Guild guild)
    {
        guild.Copper = 84200;
        guild.Reputation = Mathf.Max(guild.Reputation, 34);
        guild.PlayerStats.SetLevel(12);
        guild.PlayerPassives.Points = PassiveTuning.PointsAt(12);
        foreach (var s in new[] { Stat.Strength, Stat.Strength, Stat.Strength, Stat.Constitution, Stat.Constitution, Stat.Dexterity }) guild.PlayerStats.Spend(s);
        foreach (var d in PassiveCatalog.All.Where(d => guild.PlayerPassives.Usable(d.Id)).Take(3)) guild.PlayerPassives.Raise(d.Id);
        guild.SetBossMainJobLevel(MainJob.Alchemist, 4);
        guild.ActivePet = GuildPetKind.TavernDog;
        guild.PetBond = 35;
        for (int i = 0; i < 17; i++) guild.Bestiary.RecordKill(Species.Goblin, i % 6 == 0, false, 2);
        for (int i = 0; i < 6; i++) guild.Bestiary.RecordKill(Species.Zombie, false, false, 3);
        guild.Bestiary.RecordKill(Species.Slime, false, false, 1);
        foreach (var (family, seed, rarity) in new[] { (WeaponFamily.Sword, 3, Rarity.Uncommon), (WeaponFamily.Bow, 5, Rarity.Common), (WeaponFamily.Axe, 8, Rarity.Rare), (WeaponFamily.Mace, 9, Rarity.Epic) })
            guild.Storage.Add(WeaponGenerator.Generate(family, seed, null, rarity));
        guild.Appraise(guild.Storage[0], new System.Random(1));
        guild.PutOnSale(guild.Storage[0], guild.SuggestedPrice(guild.Storage[0]));
        guild.ArmourStorage.Add(GearItem.OfArmour(GearSlot.Head, Armour.Plate, Rarity.Uncommon, 5));
        guild.ArmourStorage.Add(GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Epic, 6));
        int n = 0;
        foreach (var r in guild.Story.Resources.Where(r => !Guild.IsGoods(r)).Take(9)) guild.AddStock(r.Id, 4 + 5 * n++);
        foreach (var r in guild.ShowcaseItems(ShowcaseTab.Utensils).Take(4)) guild.PlayerGear.AddResource(r.Id, 2, r.Rarity);
        guild.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Sword, 21, null, Rarity.Rare)));
        guild.PlayerGear.TryAddToBackpack(GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Rare, 4));
    }

    static Home TownShop(Guild guild)
    {
        var shop = guild.Homes.FirstOrDefault(h => h.IsShop && h.Owner != null);
        if (shop == null) guild.Homes.Add(shop = new Home { Owner = guild.Adventurers[0], Plot = 0, IsShop = true, Trade = Trade.Smith });
        foreach (var r in guild.Story.Resources.Take(4)) shop.ShopForSale[r.Id] = 7;
        return shop;
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    void Set(string field, object value) => typeof(GuildBootstrap).GetField(field, Any).SetValue(Game, value);

    void SetEnum(string field, object value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        f.SetValue(Game, value is string s ? Enum.Parse(f.FieldType, s) : Enum.ToObject(f.FieldType, value));
    }

    void Call(string method, params object[] args)
        => typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length).Invoke(Game, args);
}

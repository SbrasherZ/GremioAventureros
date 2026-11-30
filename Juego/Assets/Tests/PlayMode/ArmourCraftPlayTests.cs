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

// The storeroom's workbench and an NPC smith's own armour on sale. Screens at 1080p and 720p go to docs/galeria/fabricar.
public class ArmourCraftPlayTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "fabricar"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(300000)]
    public IEnumerator TheWorkbenchAndASmithsShop()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 5000, BossCopper = 400, Day = 3, ReceptionistDismissed = true,
            DayTime = Guild.DaySeconds * 0.5,
            PlayerName = "Bruno", PlayerSurname = "Salas", PlayerAlias = "Mano Firme", PlayerLook = new List<LookValueData>(),
            Adventurers = new List<AdventurerData> { new AdventurerData
            {
                Name = "Greta", Alias = "la Fragua de Ondar", Class = AdventurerClass.Knight, Level = 1, Water = 1, Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full,
                MainJobs = new[] { 40, 0, 0, 0, 0, 0, 0 }, MainJobExperience = new[] { GatheringRules.ExperienceForLevel(40), 0, 0, 0, 0, 0, 0 },
            } },
        });
        yield return BootScene();
        var guild = Game.Guild;

        Call("OpenStorageMenu");
        Set("storageTab", System.Enum.Parse(Field("storageTab").FieldType, "Armour"));
        yield return Screens("01_sin_oficio");
        guild.SetBossMainJobLevel(MainJob.Blacksmith, 1);
        guild.SetBossMainJobLevel(MainJob.Tailor, 30);
        guild.PlayerGear.AddResource("mineral_hierro", 3);
        guild.PlayerGear.AddResource("carbon", 5);
        yield return Screens("02_faltan_materiales");
        Set("craftMaterial", 1);
        yield return Screens("03_acero");
        Set("craftMaterial", 0);
        guild.PlayerGear.AddResource("mineral_hierro", 9);
        var recipe = Guild.ArmourRecipes.First(r => r.Job == MainJob.Blacksmith);
        var made = guild.CraftArmour(recipe, Armour.Plate, GearSlot.Chest, false, new System.Random(4));
        Assert.IsNotNull(made);
        Set("craftResult", made);
        yield return Screens("04_resultado");
        guild.Stock[Guild.FlaxId] = 12;
        Set("craftJob", MainJob.Tailor);
        Set("craftWithGuildStock", true);
        yield return Screens("05_sastre_almacen");
        Call("CloseStorageMenu");

        var greta = guild.Adventurers[0];
        var shop = new Home { Owner = greta, Plot = 0, IsShop = true, Trade = Trade.Smith };
        shop.ShopForSale["carbon"] = 4;
        foreach (var (slot, rarity, seed) in new[] { (GearSlot.Chest, Rarity.Common, 3), (GearSlot.Hands, Rarity.Uncommon, 8), (GearSlot.Feet, Rarity.Common, 21) })
            shop.Armour.Add(GearItem.OfArmour(slot, Armour.Plate, rarity, seed, greta.ShownName));
        guild.Homes.Add(shop);
        Game.GetType().GetMethod("OpenShopMenu", Any).Invoke(Game, new object[] { shop });
        yield return Screens("06_tienda_npc");
        Call("CloseShopMenu");
        guild.Homes.Remove(shop);

        Call("OpenInventoryMenu");
        Set("selectedBackpackIndex", System.Array.IndexOf(guild.PlayerGear.Backpack, made));
        yield return Screens("07_mochila");
    }

    FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, Any);
    void Set(string name, object value) => Field(name).SetValue(Game, value);
    void Call(string name) => typeof(GuildBootstrap).GetMethod(name, Any, null, System.Type.EmptyTypes, null).Invoke(Game, null);

    static IEnumerator Screens(string name)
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
}

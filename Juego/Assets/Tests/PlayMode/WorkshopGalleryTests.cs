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
using Panel = GuildBootstrap.Panel;

// The workshops, the panels of the F keys and the trades' games, played part of the way, into Logs/screenshots/talleres.
public class WorkshopGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "talleres"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
    static readonly Type Kit = typeof(GuildBootstrap).Assembly.GetType("HudKit");
    string prefix;

    [UnityTest, Timeout(400000)]
    public IEnumerator CaptureTheWorkshops()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        var guild = Game.Guild;
        Fill(guild);
        for (int i = 0; i < 4; i++)
        {
            var sewn = GearItem.OfGarment(Guild.GarmentRecipes[i * 3].Slot, Guild.GarmentRecipes[i * 3].Style, 40 + i, StockingGear.Pack(new Color32(158, 38, 40, 255)));
            guild.PlayerGear.Wardrobe.Add(sewn);
            if (i > 0) Assert.IsNotNull(guild.KeepDesign(sewn, $"Del domingo {i}"));
        }
        yield return new WaitForSecondsRealtime(3f); // faces
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            prefix = $"{h}_";
            yield return Tabs(Panel.Forge, "tab", 5, "forja");
            yield return Tabs(Panel.Trades, "tab", 4, "cocina");
            yield return Tabs(Panel.Tailor, "tab", 3, "sastre");
            yield return Tabs(Panel.Altar, "tab", 2, "altar");
            yield return Tabs(Panel.Licenses, "licensesTab", 2, "licencias");
            yield return Tabs(Panel.Auction, "auctionTab", 2, "subasta");
            foreach (var p in new[] { Panel.Titles, Panel.World, Panel.Mannequin, Panel.Help })
            {
                Assert.IsTrue(Game.OpenPanel(p), p.ToString());
                yield return Shot(p.ToString());
                Game.ClosePanel();
            }
            Call("OpenPauseMenu");
            foreach (var page in new[] { "Main", "Controls", "Tutorial", "Options", "Slots" })
            {
                SetEnum("pausePage", page);
                yield return Shot("pausa_" + page);
            }
            Call("ClosePauseMenu");
            yield return Games();
            if (h == 720) yield return Reveals();
        }
    }

    // The auction and the tournament under way.
    [UnityTest, Timeout(200000)]
    public IEnumerator CaptureTheAuctionAndTheTournament()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        prefix = "vivo_";
        Fill(Game.Guild);
        foreach (var a in Game.Guild.Adventurers) a.Copper = 5000;
        Game.StartAuction(Game.Guild.Storage[0], 90);
        Assert.IsTrue(Game.OpenPanel(Panel.Auction));
        yield return new WaitForSeconds(9f);
        yield return Shot("subasta");
        Game.ClosePanel();
        var panel = Of(Panel.Auction);
        panel.GetType().GetField("activeTournament", Any).SetValue(panel, new GuildTournamentBracket(Game.Guild.Adventurers));
        panel.GetType().GetField("auctionTab", Any).SetValue(panel, 1);
        Assert.IsTrue(Game.OpenPanel(Panel.Auction));
        yield return Shot("torneo");
        Game.ClosePanel();
    }

    object Of(Panel p) => ((IDictionary)typeof(GuildBootstrap).GetProperty("Panels", Any).GetValue(Game))[p];

    IEnumerator Tabs(Panel p, string field, int count, string name)
    {
        var panel = Of(p);
        var f = panel.GetType().GetField(field, Any);
        Assert.IsTrue(Game.OpenPanel(p), p.ToString());
        for (int i = 0; i < count; i++)
        {
            f.SetValue(panel, f.FieldType.IsEnum ? Enum.ToObject(f.FieldType, i) : i);
            yield return Shot($"{name}_{i}");
        }
        f.SetValue(panel, f.FieldType.IsEnum ? Enum.ToObject(f.FieldType, 0) : 0);
        Game.ClosePanel();
    }

    IEnumerator Games()
    {
        var smith = new BlacksmithRingSession(Rarity.Rare, 1, false, 3);
        yield return Play("herrero", smith, "arma_sword", () => (false, Mathf.Abs(smith.ApproachRadius - BlacksmithRingSession.TargetRadius) < 0.02f, 0f), () => smith.CurrentStrike == 3 && smith.ApproachRadius < 0.55f);
        var cook = new CookFlameSession(1, true, 3);
        yield return Play("cocinero", cook, SurvivalTuning.StewId, () => (cook.Heat < cook.TargetCenter, false, 0f), () => cook.StirSide != 0 && cook.StirLeft < 1f);
        var pot = new AlchemistCauldronSession(1, 1, 3);
        yield return Play("alquimista", pot, null, () => (pot.Heat < pot.Target, false, 0f), () => pot.AddedReagents == 2 && pot.Heat > pot.Target - 0.04f);
        var seam = new TailorSeamSession(1, Rarity.Common, 3);
        yield return Play("sastre", seam, null, () => (false, false, Mathf.Clamp((seam.SeamX - seam.NeedleX) * (seam.Elapsed > 2.5f && seam.Elapsed < 3.2f ? -3f : 20f), -1f, 1f)), () => seam.Elapsed > 4.2f);
        var hide = new TannerCutSession(1, Rarity.Common, 3);
        yield return Play("curtidor", hide, null, () => (true, false, Mathf.Clamp((hide.GrainX - hide.BladeX) * 20f, -1f, 1f)), () => hide.Progress > 0.55f);
        var lens = new AppraiserLensSession(1, 3);
        yield return Play("tasador", lens, "arma_katana", () => (false, false, Mathf.Clamp((lens.FocusPoint - lens.LensPos) * 20f, -1f, 1f)), () => lens.Found == 1 && lens.Clarity > 0.5f);
    }

    IEnumerator Play(string name, ICraftingMinigame game, string thing, Func<(bool held, bool pressed, float axis)> hands, Func<bool> there)
    {
        bool told = false;
        CraftingMinigameHud.Open(game, name, _ => told = true, thing == null ? null : GearIcons.OfResource(thing));
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Shot($"juego_{name}_0");
        var hud = Object.FindAnyObjectByType<CraftingMinigameHud>();
        typeof(CraftingMinigameHud).GetField("started", Any).SetValue(hud, true);
        var hands0 = typeof(CraftingMinigameHud).GetField("handsOff", Any); // the real mouse stays out of it
        hands0.SetValue(hud, true);
        var step = typeof(CraftingMinigameHud).GetMethod("Step", Any);
        for (int i = 0; i < 60 * 30 && !there() && !game.Completed; i++)
        {
            var (held, pressed, axis) = hands();
            step.Invoke(hud, new object[] { 1f / 60f, held, pressed, axis });
            if (i % 2 == 0) yield return null;
        }
        Assert.IsFalse(game.Completed, name + " ended before its picture");
        yield return new WaitForEndOfFrame();
        Save($"juego_{name}_1");
        for (int i = 0; i < 60 * 40 && !game.Completed; i++)
        {
            var (held, pressed, axis) = hands();
            step.Invoke(hud, new object[] { 1f / 60f, held, pressed, axis });
        }
        hands0.SetValue(hud, false);
        Assert.IsTrue(told, name + " did not hand over its work");
        Assert.IsFalse(CraftingMinigameHud.IsOpen);
    }

    // A thing being made and the prize, on the real buttons' own code.
    IEnumerator Reveals()
    {
        Assert.IsTrue(Game.OpenPanel(Panel.Forge));
        var scene = Kit.GetNestedType("Scene");
        foreach (var (name, from, to) in new[] { ("Furnace", "mineral_hierro", "lingote_hierro"), ("Anvil", "mineral_hierro", "armadura_chest"), ("Cauldron", "hierbas", "pocion_menor") })
        {
            Kit.GetMethod("Reveal").Invoke(null, new object[] { Enum.Parse(scene, name), GearIcons.OfResource(from), GearIcons.OfResource(to), "+2 lingotes de hierro", "Obra maestra", null, 3 });
            yield return new WaitForSecondsRealtime(0.62f);
            yield return Shot($"hacer_{name}_0");
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot($"hacer_{name}_1");
        }
        Kit.GetMethod("DropReveal").Invoke(null, null);
        Game.ClosePanel();
    }

    static void Fill(Guild guild)
    {
        guild.Copper = 84200;
        guild.PlayerCopper = 9400;
        guild.Reputation = Mathf.Max(guild.Reputation, 34);
        guild.PlayerStats.SetLevel(16);
        foreach (MainJob job in Enum.GetValues(typeof(MainJob))) guild.SetBossMainJobLevel(job, job == MainJob.Tanner ? 0 : 6);
        foreach (var (family, seed, rarity) in new[] { (WeaponFamily.Sword, 3, Rarity.Uncommon), (WeaponFamily.Bow, 5, Rarity.Common), (WeaponFamily.Axe, 8, Rarity.Rare), (WeaponFamily.Mace, 9, Rarity.Epic) })
            guild.Storage.Add(WeaponGenerator.Generate(family, seed, null, rarity));
        guild.Appraise(guild.Storage[0], new System.Random(1));
        var held = WeaponGenerator.Generate(WeaponFamily.Katana, 21, null, Rarity.Rare);
        WeaponHistoryRules.Ensure(held).TemperLevel = 2;
        guild.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(held));
        guild.PlayerGear.Equip(Array.FindIndex(guild.PlayerGear.Backpack, i => i?.Weapon == held), offHand: false);
        foreach (var (id, n) in new[] { ("mineral_hierro", 9), ("mineral_cobre", 3), ("carbon", 12), ("lingote_viejo", 2), (Guild.WoodId, 7), (Guild.FlaxId, 30), ("lana", 5), ("hierbas", 8) }) guild.AddStock(id, n);
        foreach (string id in new[] { SurvivalTuning.StewId, SurvivalTuning.FeastId, CoreRules.PurifierSealId, CoreRules.PurifierSealId, CoreRules.IdForTier(CoreTier.Common), CoreRules.IdForTier(CoreTier.Rare), CoreRules.ShardIdForTier(CoreTier.Uncommon), CoreRules.ShardIdForTier(CoreTier.Uncommon) }) guild.PlayerGear.AddResource(id, 1);
        TitleCatalog.EvaluateUnlocks(guild);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForSecondsRealtime(0.25f); // the menu has opened
        yield return new WaitForEndOfFrame();
        Save(name);
    }

    void Save(string name)
    {
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, prefix + name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    void SetEnum(string field, string value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        f.SetValue(Game, Enum.Parse(f.FieldType, value));
    }

    void Call(string method) => typeof(GuildBootstrap).GetMethods(Any).First(m => m.Name == method && m.GetParameters().Length == 0).Invoke(Game, null);
}

using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Arrows and bolts in the arena through the real input: a crossbow shoots at the click and loads again by itself, each shot
// leaves the pack, and with none left nothing is shot. (A loadout picked in the free arena has endless wooden ones.)
public class AmmoArenaTests : ArenaFixture
{
    static Weapon Plain(WeaponFamily f)
    {
        for (int seed = 1; seed < 5000; seed++)
        {
            var w = WeaponGenerator.Generate(f, seed * 7919, null, Rarity.Common);
            if (w.Effects.Count == 0) return w;
        }
        throw new System.InvalidOperationException($"no {f}");
    }

    [UnityTest]
    public IEnumerator ACrossbowShootsAtTheClickLoadsAgainAndStopsWithoutBolts()
    {
        ArenaBootstrap.PendingAmmo.Clear();
        var gear = new BossGear();
        gear.AddResource("virote_madera", 2);
        Player.Equip(new Loadout(Plain(WeaponFamily.Crossbow)), gear);
        yield return null;
        var mag = Player.Magazine;
        Assert.IsNotNull(mag, "a single-shot crossbow keeps its one bolt in a magazine of one");
        Assert.AreEqual(1, mag.Size);
        Assert.IsTrue(mag.Ready, "it starts loaded");
        Assert.AreEqual(CombatRules.CrossbowReload(Player.Loadout.Main), mag.ReloadTime);
        int shots = 0;
        Player.Swung += (hand, heavy) => shots++;

        int flying = Object.FindObjectsByType<Projectile>().Length;
        yield return Click();
        yield return WaitUntil(() => shots == 1, 0.5f, "a click shoots, with no draw");
        yield return null;
        Assert.Greater(Object.FindObjectsByType<Projectile>().Length, flying, "the bolt leaves at once");
        Assert.IsTrue(mag.Reloading, "it loads after the shot");
        Assert.AreEqual(1, gear.CountResource("virote_madera"));
        Assert.AreEqual(1, ArenaBootstrap.PendingAmmo["virote_madera"], "the guild is told");
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "idle");
        yield return Click();
        yield return Wait(0.2f);
        Assert.AreEqual(1, shots, "nothing while it loads");

        yield return WaitUntil(() => mag.Ready, mag.ReloadTime + 1, "loaded again");
        yield return Click();
        yield return WaitUntil(() => shots == 2, 0.5f, "the second bolt");
        Assert.AreEqual(0, gear.CountResource("virote_madera"));
        yield return WaitUntil(() => !mag.Reloading, mag.ReloadTime + 1, "the reload ends with nothing to load");
        if (gear.CountResource("virote_madera") == 0) // unless one came back meanwhile
        {
            Assert.AreEqual(0, mag.Loaded);
            yield return Click();
            yield return Wait(0.3f);
            Assert.AreEqual(2, shots, "no bolts, no shot");
            Assert.IsTrue(Arena.Notes.Any(n => n.StartsWith("sin virotes")), string.Join(" | ", Arena.Notes));
        }
    }

    // Any change in the Tab inventory equipped everything again: the crossbow came back loaded, and half of what was shot with it.
    [UnityTest]
    public IEnumerator AChangeInTheInventoryNeitherLoadsTheCrossbowNorBringsBoltsBack()
    {
        ArenaBootstrap.PendingAmmo.Clear();
        var gear = new BossGear();
        gear.AddResource("virote_madera", 3);
        Assert.IsTrue(gear.TryAddToBackpack(GearItem.OfWeapon(Plain(WeaponFamily.Crossbow))));
        Assert.IsTrue(gear.Equip(System.Array.FindIndex(gear.Backpack, i => i?.Weapon != null)));
        Assert.IsTrue(Player.EquipBoss(gear));
        yield return null;
        yield return Click();
        yield return WaitUntil(() => Player.Magazine.Reloading, 1, "loading");
        int bolts = gear.CountResource("virote_madera"), shot = Player.Quiver.ShotCount;
        Assert.AreEqual((2, 1), (bolts, shot));
        Assert.IsTrue(Player.EquipBoss(gear, sameFight: true));
        Assert.IsTrue(Player.Magazine.Reloading, "still loading");
        Assert.AreEqual((bolts, shot), (gear.CountResource("virote_madera"), Player.Quiver.ShotCount));
        ArenaBootstrap.PendingAmmo.Clear();
    }

    [UnityTest]
    public IEnumerator ABowSpendsItsArrowsAndHalfComeBackAfterTheFight()
    {
        ArenaBootstrap.PendingAmmo.Clear();
        var gear = new BossGear();
        gear.AddResource("flecha_acero", 1, Rarity.Uncommon);
        Player.Equip(new Loadout(Plain(WeaponFamily.Bow)), gear);
        yield return null;
        Assert.AreEqual(AmmoTuning.SteelDamage, Player.ShotFactor, 1e-4, "steel arrows: × 4.5");
        int shots = 0;
        Player.Swung += (hand, heavy) => shots++;
        RightButton(true);
        yield return WaitUntil(() => Player.Drawn, CombatRules.DrawTime(Player.DrawSpeed) + 1, "drawn");
        RightButton(false);
        yield return WaitUntil(() => shots == 1, 0.5f, "the arrow leaves");
        Assert.AreEqual(0, gear.CountResource("flecha_acero"));
        Assert.IsTrue(Player.Quiver.Empty);
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "idle");
        RightButton(true);
        yield return Wait(0.3f);
        if (Player.Quiver.Empty) Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current, "no arrows: nothing to draw");
        RightButton(false);
        yield return WaitUntil(() => Player.Quiver.ShotCount == 0, 8, "the fight over, what was shot is looked for");
        int back = gear.CountResource("flecha_acero");
        Assert.That(back, Is.InRange(0, 1));
        Assert.AreEqual(1 - back, ArenaBootstrap.PendingAmmo["flecha_acero"], "the guild takes out only what did not come back");
        ArenaBootstrap.PendingAmmo.Clear();
    }

    [UnityTest]
    public IEnumerator ALoadoutPickedInTheArenaNeverRunsOut()
    {
        Arena.SelectLoadout(3, 0);
        yield return null;
        Assert.IsTrue(Player.Quiver.Endless);
        Assert.AreEqual(AmmoTuning.WoodDamage, Player.ShotFactor, 1e-4);
        Arena.SelectLoadout(0, 0);
        yield return null;
        Assert.IsNull(Player.Quiver, "a sword has no quiver");
    }

    // For review by eye, Logs/screenshots/municion/hud_*.png: the quiver's counter beside the bars and the crossbow loading,
    // at both sizes, and the empty quiver. Windowed editor only (IMGUI).
    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureTheQuiverAndTheReload()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        ArenaBootstrap.PendingAmmo.Clear();
        foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
        {
            AmmoInterfaceGalleryTests.Resolution(w, h);
            var gear = new BossGear();
            gear.AddResource("virote_hierro", 2);
            Player.Equip(new Loadout(Plain(WeaponFamily.Crossbow)), gear);
            for (int i = 0; i < 5; i++) yield return null;
            yield return AmmoInterfaceGalleryTests.Shot($"hud_cargada_{w}");
            yield return Click();
            yield return WaitUntil(() => Player.Magazine.Reloading, 1, "loading");
            yield return AmmoInterfaceGalleryTests.Shot($"hud_recarga_{w}");
            yield return WaitUntil(() => Player.Magazine.Ready, Player.Magazine.ReloadTime + 1, "loaded");
            yield return Click();
            yield return WaitUntil(() => !Player.Magazine.Reloading && Player.Current == ArenaPlayer.Action.Idle, Player.Magazine.ReloadTime + 2, "out of bolts");
            yield return AmmoInterfaceGalleryTests.Shot($"hud_sin_virotes_{w}");
        }
        AmmoInterfaceGalleryTests.Resolution(1920, 1080);
        ArenaBootstrap.PendingAmmo.Clear();
    }
}

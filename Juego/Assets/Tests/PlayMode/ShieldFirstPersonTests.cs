using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The shield in first person: for every outline, on a man and a woman, bare and in plate, at rest, in the guard and at a blow,
// the fist is on the bar of the strap and the forearm in its loop, straight with the wrist. Saves docs/galeria/armas/unity/primera_persona.jpg.
public class ShieldFirstPersonTests : ArenaFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "armas", "unity"));
    const int W = 800, H = 500, Supersample = 2;
    const float MaxWristBend = 12f;      // degrees between the forearm and the hand
    const float MaxCover = 0.36f;        // of the picture a shield may take in the guard
    readonly List<string> problems = new List<string>();

    [TearDown]
    public void ClearBoss()
    {
        ArenaBootstrap.BossGear = null;
        ArenaBootstrap.BossLook = null;
    }

    static Weapon Shield(string outline)
    {
        for (int seed = 1; ; seed++)
        {
            var w = WeaponGenerator.Generate(WeaponFamily.Shield, seed * 7919, null, Rarity.Rare);
            if (WeaponModel.OutlineOf(w) == outline) return w;
        }
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator TheFistHoldsTheBarAndTheForearmTheLoop()
    {
        problems.Clear();
        var report = new System.Text.StringBuilder();
        var tiles = new List<Texture2D>();
        foreach (string outline in new[] { "heater", "kite", "redondo", "torre" })
            foreach (bool female in new[] { false, true })
                foreach (bool plate in new[] { false, true })
                {
                    Time.timeScale = 1;
                    var gear = new BossGear();
                    int n = 0;
                    gear.Backpack[n++] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Sword, 7, null, Rarity.Rare));
                    gear.Backpack[n++] = GearItem.OfWeapon(Shield(outline));
                    if (plate)
                        for (int i = 0; i < GearTuning.SlotCount; i++) gear.Backpack[n++] = GearItem.OfArmour((GearSlot)i, Armour.Plate, Rarity.Rare, 3 + i);
                    for (int i = 0; i < n; i++) gear.Equip(i);
                    var look = new CharacterLook { Name = "Prueba", Female = female, Values = new Dictionary<string, int> { { "chest", female ? 100 : 50 }, { "height", 50 } } };
                    ArenaBootstrap.BossGear = gear;
                    ArenaBootstrap.BossLook = look;
                    Assert.IsTrue(Arena.SelectBossLoadout());
                    Player.enabled = true;
                    Player.AttachBody(look, gear);
                    yield return Wait(0.6f);
                    Player.LookAt(Player.View.transform.position + Quaternion.Euler(0, Player.Yaw, 0) * Vector3.forward * 5f);
                    yield return Wait(0.4f);
                    Time.timeScale = 0;
                    yield return null;
                    Player.enabled = false;
                    foreach (var (what, action, progress, block) in new[] { ("reposo", ArenaPlayer.Action.Idle, 0f, false), ("guardia", ArenaPlayer.Action.Idle, 0f, true), ("golpe", ArenaPlayer.Action.Swing, CombatTuning.LightHitAt, false) })
                    {
                        Player.PoseForShot(action, progress, 0, 0, block);
                        Player.Body.Refresh();
                        yield return null;
                        Player.Body.Refresh();
                        var figure = Player.Body.Figure;
                        string name = $"{outline} {(female ? "mujer" : "hombre")} {(plate ? "placas" : "tela")} {what}";
                        var straps = Player.Rig.HeldShield(1).GetComponentInChildren<ShieldStraps>();
                        var elbow = figure.Human.Bone("LeftLowerArm").position;
                        var wrist = figure.Human.Bone("LeftHand").position;
                        float bend = Vector3.Angle(wrist - elbow, figure.FistWorld(1) - wrist);
                        report.AppendLine(WeaponPiecesGalleryTests.MeasureStraps(straps, figure.FistWorld(1), wrist, elbow, name, problems) + $", wrist {bend:0} deg");
                        if (bend > MaxWristBend + FistAside) problems.Add($"{name}: the wrist is bent {bend:0} degrees");
                        if (block)
                        {
                            var board = Player.Rig.HeldShield(1).GetComponentsInChildren<Renderer>();
                            var with = Tile(name).GetPixels32();
                            foreach (var r in board) r.enabled = false;
                            var without = Tile(name).GetPixels32();
                            foreach (var r in board) r.enabled = true;
                            float cover = Enumerable.Range(0, with.Length).Count(i => Mathf.Abs(with[i].r - without[i].r) + Mathf.Abs(with[i].g - without[i].g) + Mathf.Abs(with[i].b - without[i].b) > 24) / (float)with.Length;
                            report.AppendLine($"   covers {cover:0.00}");
                            if (cover > MaxCover) problems.Add($"{name}: the shield covers {cover:0.00} of the view");
                        }
                        if (plate != female) tiles.Add(Tile(name)); // a man in plate, a woman without
                    }
                }
        foreach (var (file, from) in new[] { ("primera_persona.jpg", 0), ("primera_persona_2.jpg", 12) })
        {
            var sheet = new Texture2D(W * 3, H * 4, TextureFormat.RGBA32, false);
            for (int i = 0; i < 12; i++) sheet.SetPixels(i % 3 * W, (3 - i / 3) * H, W, H, tiles[from + i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, file), sheet.EncodeToJPG(90));
            Object.Destroy(sheet);
        }
        Time.timeScale = 1;
        Debug.Log("[QA] first-person straps\n" + report);
        Assert.IsEmpty(problems, string.Join("\n", problems) + "\n" + report);
    }

    const float FistAside = 14f; // degrees the fist's hole lies off the hand's own line

    Texture2D Tile(string what)
    {
        var view = Player.View;
        var big = new RenderTexture(W * Supersample, H * Supersample, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.CopyFrom(view);
        cam.enabled = false;
        cam.targetTexture = null;
        var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = big };
        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
        var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(big, rt);
        var image = new Texture2D(W, H, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        big.Release();
        rt.Release();
        Object.Destroy(big);
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}

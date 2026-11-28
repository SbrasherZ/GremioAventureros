using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// The Boss's own body seen from its eyes (FirstPersonBody), in docs/galeria/camara: a sheet per character (a woman with the biggest
// bust, a man, each bare and in the heavy plate kit) looking straight, down, up and to the sides, and a sheet of the two ways
// to draw the arms (the body's own reaching for the fists, or the rig's sleeves) through idle, a swing, a charge and a block.
public class FirstPersonBodyGalleryTests : ArenaFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "camara"));
    const int W = 640, H = 400;
    readonly List<string> problems = new List<string>();

    static BossGear Gear(bool plate)
    {
        var gear = new BossGear();
        int n = 0;
        gear.Backpack[n++] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Sword, 7, null, Rarity.Rare));
        gear.Backpack[n++] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Shield, 8, null, Rarity.Rare));
        if (plate)
            for (int i = 0; i < GearTuning.SlotCount; i++) // armour slots only; Stockings and Gloves are civil accessories
                gear.Backpack[n++] = GearItem.OfArmour((GearSlot)i, AdventurersGuild.Core.Armour.Plate, Rarity.Rare, 3 + i);
        for (int i = 0; i < n; i++) gear.Equip(i);
        return gear;
    }

    static CharacterLook Look(bool female, int chest) =>
        new CharacterLook { Name = "Prueba", Female = female, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 } } };

    IEnumerator Build(CharacterLook look, bool plate)
    {
        var gear = Gear(plate);
        ArenaBootstrap.BossGear = gear;
        ArenaBootstrap.BossLook = look;
        Assert.IsNotNull(gear.MainHand, "main hand"); Assert.IsTrue(Arena.SelectBossLoadout());
        Player.AttachBody(look, gear);
        yield return null;
        Assert.IsNotNull(Player.Body, "the body is attached");
        foreach (var r in Object.FindObjectsByType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name != "EmptySlot" && (m.shader == null || m.shader.name.Contains("Error") || !m.shader.isSupported))
                    Debug.Log($"[QA] bad material on {PathOf(r.transform)} ({(m ? m.shader.name : "null")})");
        }
    }

    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;

    [TearDown]
    public void ClearBoss()
    {
        ArenaBootstrap.BossGear = null;
        ArenaBootstrap.BossLook = null;
        FirstPersonBody.Arms = FirstPersonBody.ArmStyle.Real;
        FirstPersonBody.BodyOn = true;
    }

    IEnumerator Look(float yaw, float pitchDown, float seconds = 0.6f)
    {
        var cam = Player.View.transform;
        Player.LookAt(cam.position + Quaternion.Euler(pitchDown, yaw, 0) * Vector3.forward * 5f);
        yield return Wait(seconds);
    }

    Texture2D Tile(string what)
    {
        var cam = Player.View.transform;
        return Render(what, cam.position, cam.rotation, Player.View.fieldOfView, W, H, Player.View.nearClipPlane);
    }

    static void Sheet(string file, List<Texture2D> tiles, int columns)
    {
        int rows = (tiles.Count + columns - 1) / columns;
        var sheet = new Texture2D(W * columns, H * rows, TextureFormat.RGBA32, false);
        for (int i = 0; i < tiles.Count; i++)
        {
            sheet.SetPixels(i % columns * W, (rows - 1 - i / columns) * H, W, H, tiles[i].GetPixels());
            Object.Destroy(tiles[i]);
        }
        sheet.Apply();
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, file), sheet.EncodeToJPG(88));
        Object.Destroy(sheet);
    }

    // Straight ahead, down 35 and 80 degrees, up 50, then the head alone 40 to each side and the body following past 50 (100 to each).
    IEnumerator Views(string file, CharacterLook look, bool plate)
    {
        yield return Build(look, plate);
        float baseYaw = Player.Yaw;
        var tiles = new List<Texture2D>();
        var views = new (string what, float yaw, float pitch)[]
        {
            ("recto", 0, 0), ("abajo 35", 0, 35), ("abajo 80", 0, 80), ("arriba 50", 0, -50),
            ("izquierda 40", -40, 0), ("izquierda 100", -100, 0), ("derecha 100", 100, 0), ("derecha 100 abajo 40", 100, 40),
        };
        foreach (var (what, yaw, pitch) in views)
        {
            yield return Look(baseYaw + yaw, pitch);
            tiles.Add(Tile($"{file} {what}"));
        }
        Sheet(file, tiles, 4);
        Debug.Log($"[QA] body yaw {Player.Body.BodyYawDegrees:0.0} eye height {Player.Body.EyeHeightAboveFeet:0.000}");
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureBodyViews()
    {
        problems.Clear();
        yield return Views("cuerpo_mujer_busto_grande.jpg", Look(true, 100), false);
        yield return Views("cuerpo_hombre.jpg", Look(false, 50), false);
        yield return Views("cuerpo_mujer_armadura_pesada.jpg", Look(true, 100), true);
        yield return Views("cuerpo_hombre_armadura_pesada.jpg", Look(false, 50), true);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Both arm styles with the sword and shield in the plate kit: idle, mid-swing, a charged heavy and the block, the view tilted down a little.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureArmStyles()
    {
        problems.Clear();
        yield return Build(Look(true, 100), true);
        yield return Look(Player.Yaw, 18, 0.3f);
        Time.timeScale = 0;
        foreach (var style in new[] { FirstPersonBody.ArmStyle.Real, FirstPersonBody.ArmStyle.Procedural })
        {
            FirstPersonBody.Arms = style;
            var tiles = new List<Texture2D>();
            var poses = new (string what, ArenaPlayer.Action action, float progress, int step, int charge, bool block)[]
            {
                ("reposo", ArenaPlayer.Action.Idle, 0, 0, 0, false),
                ("golpe", ArenaPlayer.Action.Swing, CombatTuning.LightHitAt, 0, 0, false),
                ("carga", ArenaPlayer.Action.Charge, 0, 0, CombatTuning.ChargeLevels, false),
                ("bloqueo", ArenaPlayer.Action.Idle, 0, 0, 0, true),
            };
            foreach (var p in poses)
            {
                Player.PoseForShot(p.action, p.progress, p.step, p.charge, p.block);
                Player.Body.Refresh();
                // no frame in between: an Update would work the frozen swing out as 0 / 0
                tiles.Add(Tile($"brazos {style} {p.what}"));
            }
            Sheet($"brazos_{(style == FirstPersonBody.ArmStyle.Real ? "A_reales" : "B_procedurales")}.jpg", tiles, 2);
        }
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    Texture2D Render(string name, Vector3 from, Quaternion rotation, float fov, int width, int height, float near)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = near;
        cam.farClipPlane = 600;
        cam.transform.SetPositionAndRotation(from, rotation);
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        int magenta = pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230);
        if (magenta > pixels.Length / 200) problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}

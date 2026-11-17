using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// Renders fixed viewpoints to PNG in Logs/screenshots (git-ignored). Camera -> RenderTexture, not ScreenCapture,
// so it also works in batch mode. Fails if a shot comes out blank or with missing-shader magenta.
public class ScreenshotTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots"));
    readonly List<string> problems = new List<string>();

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureGuildAndTerritory()
    {
        Time.timeScale = 20;
        yield return new WaitForSeconds(120); // let the NPCs spread out and maybe fill the storage
        Time.timeScale = 0; // freeze for the shots
        yield return null;
        Directory.CreateDirectory(Folder);

        var square = new Vector3(0, 1.7f, -25); // the open square in front of the south door
        Capture("01_inside_counter", new Vector3(0, 1.7f, -4), new Vector3(0, 1.2f, 7));
        Capture("02_inside_south_door", new Vector3(0, 1.7f, 5), new Vector3(0, 1.4f, -10));
        Capture("03_outside_door_south", new Vector3(0, 1.7f, -11.5f), new Vector3(0, 1.2f, -60));
        Capture("04_horizon_east_plots", square, square + new Vector3(100, -3, 0));
        Capture("05_horizon_west_plots", square, square + new Vector3(-100, -3, 0));
        Capture("06_horizon_north_over_guild", square, new Vector3(0, 6, 100));
        Capture("07_overview", new Vector3(0, 80, -110), Vector3.zero);
        Capture("08_high_overview", new Vector3(30, 260, -260), Vector3.zero);

        CaptureSword();
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    void CaptureSword()
    {
        var guild = Game.Guild;
        var shown = guild.Storage.Select(s => GameObject.Find(DisplayText.WeaponName(s))).FirstOrDefault(go => go);
        bool generated = shown == null;
        if (generated)
        {
            shown = WeaponModel.Create(WeaponGenerator.Generate(WeaponFamily.Sword, 7, forcedRarity: Rarity.Epic));
            shown.transform.position = new Vector3(-6, 1.6f, 6); // GuildBootstrap.Display + 1.6 m
        }
        Debug.Log($"[QA] sword shot: {(generated ? "generated (storage empty)" : "from storage")} {shown.name}, storage {guild.Storage.Count}");
        // The blade is flat along its local z: look at it face-on.
        var root = shown.transform;
        Vector3 middle = root.position + Vector3.up * 0.3f; // frames the pedestal top (1 m) up to a 1.4 m blade
        Capture("09_sword_on_display", middle - root.forward * 2.8f, middle, 50);
    }

    void Capture(string name, Vector3 from, Vector3 lookAt, float fov = 60)
    {
        var image = Render(name, from, lookAt, fov, 1600, 900, 1000, null);
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
        Object.Destroy(image);
    }

    // background null: the scene's own sky.
    Texture2D Render(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height, float far, Color? background)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = far;
        if (background is Color color) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = color; }
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }

        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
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

    // For review by eye: every family, a row of seeds across all rarities, one PNG each and one contact sheet per family
    // in Logs/screenshots/weapons. Each row shares one scale, so proportions compare within a family.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureWeaponGallery()
    {
        problems.Clear(); // NUnit reuses the fixture instance for every test in the class
        Time.timeScale = 0;
        yield return null;
        string folder = Path.Combine(Folder, "weapons");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        var stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.6f;
        fill.transform.rotation = Quaternion.Euler(25, 20, 0); // from behind the camera
        const int PerFamily = 8, TileWidth = 300, TileHeight = 450, Bar = 14;
        const float Fov = 30;
        var background = new Color(0.2f, 0.21f, 0.24f);

        foreach (WeaponFamily family in System.Enum.GetValues(typeof(WeaponFamily)))
        {
            var weapons = new List<Weapon>();
            var models = new List<GameObject>();
            float height = 0, width = 0;
            for (int i = 0; i < PerFamily; i++)
            {
                var w = WeaponGenerator.Generate(family, 1000 + 37 * i, null, (Rarity)(i * 6 / PerFamily));
                var model = WeaponModel.Create(w);
                model.transform.position = stage;
                var b = BoundsOf(model);
                height = Mathf.Max(height, b.size.y);
                width = Mathf.Max(width, Mathf.Max(b.size.x, b.size.z));
                model.SetActive(false);
                weapons.Add(w);
                models.Add(model);
            }
            float span = Mathf.Max(height, width * TileHeight / TileWidth) * 1.15f;
            float distance = span / 2 / Mathf.Tan(Fov / 2 * Mathf.Deg2Rad) + width;
            var sheet = new Texture2D(TileWidth * PerFamily, TileHeight + Bar, TextureFormat.RGBA32, false);
            for (int i = 0; i < PerFamily; i++)
            {
                models[i].SetActive(true);
                var center = BoundsOf(models[i]).center;
                var look = Quaternion.Euler(12, -25, 0) * Vector3.forward; // a three-quarter view of the side facing -z
                string name = $"{family}_{i}_{weapons[i].Rarity}_{weapons[i].BlueprintSeed}";
                var image = Render(name, center - look * distance, center, Fov, TileWidth, TileHeight, distance + 10, background);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                sheet.SetPixels(i * TileWidth, Bar, TileWidth, TileHeight, image.GetPixels());
                sheet.SetPixels(i * TileWidth, 0, TileWidth, Bar, Enumerable.Repeat(WeaponModel.RarityColor[(int)weapons[i].Rarity], TileWidth * Bar).ToArray());
                Object.Destroy(image);
                Debug.Log($"[QA] gallery {name}: {models[i].name}, {models[i].GetComponentsInChildren<Renderer>().Length} parts");
                models[i].SetActive(false); // Destroy waits for the end of the frame
                Object.Destroy(models[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder, $"{(int)family:00}_{family}.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            yield return null;
        }
        Object.Destroy(fill.gameObject);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}

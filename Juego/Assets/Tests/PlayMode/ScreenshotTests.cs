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

        var square = new Vector3(0, 1.7f, -17); // the open square in front of the entrance
        Capture("01_inside_counter", new Vector3(-4.5f, 1.7f, 6.0f), new Vector3(GuildHall.Counter.x + 1.0f, 1.2f, GuildHall.Counter.z));
        Capture("02_inside_south_door", new Vector3(0.5f, 1.7f, 1.0f), new Vector3(GuildHall.EntranceCenter.x, 1.4f, GuildHall.EntranceCenter.z));
        Capture("03_outside_door_south", new Vector3(GuildHall.EntranceCenter.x, 1.7f, GuildHall.EntranceCenter.z - 2.0f), new Vector3(0, 1.2f, -60));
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
            shown.transform.position = GuildHall.Display + Vector3.up * 1.6f;
        }
        Debug.Log($"[QA] sword shot: {(generated ? "generated (storage empty)" : "from storage")} {shown.name}, storage {guild.Storage.Count}");
        // The blade is flat along its local z: look at it from inside Reception.
        var root = shown.transform;
        Vector3 middle = root.position + Vector3.up * 0.3f; // frames the pedestal top (1 m) up to a 1.4 m blade
        Capture("09_sword_on_display", middle + Vector3.forward * 2.5f, middle, 50);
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

    // For review by eye: every furniture type, eight seeds across eight guild styles, one contact sheet per type in
    // Logs/screenshots/furniture. Banners and torches alternate standing and wall-mounted. Each row shares one scale.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureFurnitureGallery()
    {
        problems.Clear();
        Time.timeScale = 0;
        yield return null;
        string folder = Path.Combine(Folder, "furniture");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        var stage = new Vector3(0, 400, 0);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.7f;
        fill.transform.rotation = Quaternion.Euler(30, 30, 0);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 14);
        floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.4f, 0.38f);
        const int PerType = 8, Tile = 360;
        const float Fov = 30;
        var background = new Color(0.2f, 0.21f, 0.24f);
        var look = Quaternion.Euler(22, 32, 0) * Vector3.forward; // a three-quarter view of the front, which faces -z

        foreach (FurnitureType type in System.Enum.GetValues(typeof(FurnitureType)))
        {
            var models = new List<GameObject>();
            float size = 0;
            var center = new Vector3[PerType];
            for (int i = 0; i < PerType; i++)
            {
                bool mounted = (type == FurnitureType.Banner || type == FurnitureType.Torch) && i % 2 == 1;
                // Counters go through their three levels.
                var model = Furniture.Create(type, 1000 + 37 * i, FurnitureStyle.FromSeed(i + 1), mounted, width: type == FurnitureType.Counter ? GuildHall.CounterLength(i % CounterRules.MaxLevel + 1) : 0, caseSigns: type == FurnitureType.DisplayCase && i % 2 == 0 ? new[] { "madera_roble", "piedra", null, "piel_lobo", "pocion_menor" } : null);
                model.transform.position = stage;
                var b = BoundsOf(model);
                // Framed from the floor up, except what hangs (the chandelier): framed on itself.
                float bottom = b.min.y - stage.y > 1 ? b.min.y : stage.y;
                center[i] = new Vector3(b.center.x, (bottom + b.max.y) / 2, b.center.z) - stage;
                size = Mathf.Max(size, Mathf.Max(b.size.x, b.max.y - bottom, b.size.z));
                model.SetActive(false);
                models.Add(model);
            }
            float distance = size * 1.05f / 2 / Mathf.Tan(Fov / 2 * Mathf.Deg2Rad) + size * 0.35f;
            var sheet = new Texture2D(Tile * PerType, Tile, TextureFormat.RGBA32, false);
            for (int i = 0; i < PerType; i++)
            {
                models[i].SetActive(true);
                var b = BoundsOf(models[i]);
                var at = stage + center[i];
                string name = $"{type}_{i}";
                var image = Render(name, at - look * distance, at, Fov, Tile, Tile, distance + 20, background);
                sheet.SetPixels(i * Tile, 0, Tile, Tile, image.GetPixels());
                Object.Destroy(image);
                int triangles = models[i].GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
                Debug.Log($"[QA] furniture {name}: {models[i].GetComponentsInChildren<Renderer>().Length} renderers, {triangles} triangles, {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m");
                models[i].SetActive(false);
                Object.Destroy(models[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder, $"{(int)type:00}_{type}.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            yield return null;
        }
        Object.Destroy(fill.gameObject);
        Object.Destroy(floor);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The hall furnished as a guild some hours in would be (through a save, as the game loads it), from three guild seeds,
    // in Logs/screenshots/hall. The first seed also gets the view from above with the roof taken off.
    public static readonly int[] HallSeeds = { 7, 21, 42 };

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureFurnishedHalls()
    {
        problems.Clear();
        string folder = Path.Combine(Folder, "hall");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        foreach (int seed in HallSeeds)
        {
            Saves.Json = SaveFormat.Write(FurnishedSave(seed));
            yield return BootScene();
            Time.timeScale = 20;
            yield return new WaitForSeconds(25); // the NPCs spread out
            Time.timeScale = 0;
            yield return null;
            string prefix = Path.Combine("hall", $"seed{seed}_");
            Capture(prefix + "1_entrance", new Vector3(-0.5f, 1.9f, -3.2f), new Vector3(0.5f, 1.3f, 5.0f));
            Capture(prefix + "2_counter", new Vector3(-3.5f, 1.75f, GuildHall.Counter.z - 3.5f), new Vector3(GuildHall.Counter.x, 1.3f, GuildHall.Counter.z));
            Capture(prefix + "3_classroom", new Vector3(-9.8f, 2.0f, 0.5f), new Vector3(-12.5f, 0.9f, 1.2f));
            Capture(prefix + "4_summoning_circle", new Vector3(-14.0f, 2.4f, -1.2f), GuildHall.Circle + Vector3.up * 0.4f);
            Capture(prefix + "5_hearth_ne", new Vector3(-4.0f, 1.8f, 8.75f), new Vector3(-8.5f, 1.2f, 8.75f));
            Capture(prefix + "6_display_and_board", new Vector3(2.5f, 1.8f, GuildHall.MissionBoardSpot.z - 1.5f), new Vector3(GuildHall.MissionBoardSpot.x, 1.4f, GuildHall.MissionBoardSpot.z));
            Capture(prefix + "7_outside_front", new Vector3(9f, 5.0f, -19f), new Vector3(-0.5f, 2.8f, -1f));
            var roof = GameObject.Find("Tejado");
            roof.SetActive(false);
            Capture(prefix + "8_overview_no_roof", new Vector3(2f, 36f, -10f), new Vector3(2f, 0, 7.5f));
            roof.SetActive(true);
        }
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Three captures of the plan-driven guild building saved to docs/galeria/gremio/ for visual review:
    // 1) front from the road, 2) overhead with roofs hidden, 3) inside Reception looking at the counter and big board.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureGuildHallPlanViews()
    {
        problems.Clear();
        Time.timeScale = 20;
        yield return new WaitForSeconds(15);
        Time.timeScale = 0;
        yield return null;

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "gremio"));
        Directory.CreateDirectory(folder);

        void SaveToGallery(string name, Vector3 from, Vector3 lookAt, float fov = 58f)
        {
            var image = Render(name, from, lookAt, fov, 1600, 900, 1000f, null);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        SaveToGallery("01_frente_desde_camino", new Vector3(6f, 4.5f, -21f), new Vector3(-0.5f, 2.5f, -1f));
        var roof = GameObject.Find("Tejado");
        roof.SetActive(false);
        SaveToGallery("02_planta_sin_tejados", new Vector3(2f, 36f, -10f), new Vector3(2f, 0f, 7.5f));
        roof.SetActive(true);
        SaveToGallery("03_recepcion_mostrador_tablon", new Vector3(-5.0f, 1.8f, 5.0f), new Vector3(2.5f, 1.4f, 10.5f));

        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Every building and a few decorations, placed where a Boss might put them inside the new rooms.
    public static SaveData FurnishedSave(int hallSeed)
    {
        PlacementData B(Building b, float x, float z, float yaw, int seed) => new PlacementData { Type = b, X = x, Z = z, Yaw = yaw, Seed = seed };
        PlacementData D(FurnitureType t, float x, float z, float yaw, int seed) => new PlacementData { Piece = t.ToString(), X = x, Z = z, Yaw = yaw, Seed = seed };
        return new SaveData
        {
            Version = SaveFormat.Version, Copper = 2000, HallSeed = hallSeed, Built = new[] { 2, 1, 1, 0, 1 },
            Placements = new List<PlacementData>
            {
                B(Building.Table, 3.0f, -1.2f, 0, 11), B(Building.Table, -3.5f, -0.4f, 90, 12),
                B(Building.MissionBoard, 1.5f, -3.3f, 0, 21), B(Building.AppraisalCrystal, -14.0f, -1.0f, 0, 31),
                B(Building.DisplayCase, 2.6f, -3.2f, 180, 41),
                D(FurnitureType.Barrel, 13.0f, -3.1f, 0, 51), D(FurnitureType.Bench, 2.6f, 0.8f, 90, 52),
                D(FurnitureType.Rug, 3.0f, -1.2f, 0, 53), D(FurnitureType.Banner, 2.0f, 13.4f, 0, 54),
                D(FurnitureType.Torch, -5.0f, 13.15f, 0, 55), D(FurnitureType.Bookcase, -3.45f, 16.5f, -90, 57),
            },
        };
    }

    static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}

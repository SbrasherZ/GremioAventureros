using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// For review by eye, in Logs/screenshots/town: contact sheets of houses (three guild styles, every tier) and tents with an
// adventurer for scale, and the town in the scene: the camp, a street by day and at night, the view from above, and one plot
// through every construction stage. Fails on blank or magenta shots.
public class TownGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "town"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.62f, 0.72f, 0.84f);
    readonly List<string> problems = new List<string>();

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureHouseAndTentSheets()
    {
        problems.Clear();
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Directory.CreateDirectory(Folder);
        var set = StageSet(24);
        var figure = Stand(new Adventurer("Escala") { Class = AdventurerClass.Knight }, Stage, 200);

        // Houses: 3 guild styles (and 3 districts) x cottage, house, manor x 2 seeds.
        const int TileW = 520, TileH = 400, Columns = 6;
        var stages = new[] { HomeStage.Cottage, HomeStage.House, HomeStage.Manor };
        var districts = new[] { District.Noble, District.Middle, District.Outer };
        var sheet = new Texture2D(TileW * Columns, TileH * 3, TextureFormat.RGBA32, false);
        int tile = 0;
        for (int s = 0; s < ScreenshotTests.HallSeeds.Length; s++)
        {
            var style = FurnitureStyle.FromSeed(ScreenshotTests.HallSeeds[s]);
            var district = districts[s % districts.Length];
            foreach (var stage in stages)
                for (int v = 0; v < 2; v++)
                {
                    int seed = 100 + 17 * tile;
                    var house = Furniture.House(seed, style, stage, false, $"Casa {tile + 1}", district);
                    house.transform.position = Stage;
                    var L = Furniture.Layout(seed, stage, district);
                    PutFigure(figure, Stage + L.DoorStep + new Vector3(1.1f, 0, -0.7f), 200);
                    var look = Quaternion.Euler(20, 28, 0) * Vector3.forward;
                    var at = Stage + new Vector3(0, 3.0f, 0.3f);
                    var image = Shot($"house_{tile}", at - look * 21.5f, at, 40, TileW, TileH);
                    sheet.SetPixels(tile % Columns * TileW, (2 - tile / Columns) * TileH, TileW, TileH, image.GetPixels());
                    Object.Destroy(image);
                    LogPiece($"house {tile} {district} style {ScreenshotTests.HallSeeds[s]} {stage} seed {seed}: walls {L.Walls} roof {L.Roof}/{L.RoofKind} storeys {L.Storeys} {L.W:0.0}x{L.D:0.0} m", house);
                    house.SetActive(false);
                    Object.Destroy(house);
                    tile++;
                }
        }
        Write(sheet, "houses_sheet", true);

        // Tents: 12 owners, two guild styles.
        const int TentW = 420, TentH = 360;
        sheet = new Texture2D(TentW * 6, TentH * 2, TextureFormat.RGBA32, false);
        string[] owners = { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "xXDarkoXx" };
        for (int i = 0; i < owners.Length; i++)
        {
            var tent = Furniture.Tent(SaveFormat.StableHash(owners[i]), FurnitureStyle.FromSeed(ScreenshotTests.HallSeeds[i / 6]), owners[i]);
            tent.transform.SetPositionAndRotation(Stage, Quaternion.identity);
            PutFigure(figure, Stage + new Vector3(1.0f, 0, -1.9f), 210);
            var look = Quaternion.Euler(16, 28, 0) * Vector3.forward;
            var at = Stage + new Vector3(0, 1.1f, -0.3f);
            var image = Shot($"tent_{i}", at - look * 7.5f, at, 40, TentW, TentH);
            sheet.SetPixels(i % 6 * TentW, (1 - i / 6) * TentH, TentW, TentH, image.GetPixels());
            Object.Destroy(image);
            LogPiece($"tent {owners[i]}", tent);
            tent.SetActive(false);
            Object.Destroy(tent);
        }
        Write(sheet, "tents_sheet", true);
        Object.Destroy(figure);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // A guild a few days in: fourteen adventurers, twelve of them with a plot at every stage, the rest in the camp.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheTown()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var save = ScreenshotTests.FurnishedSave(7);
        save.Day = 3;
        save.DayTime = Guild.TimeAt(13);
        string[] names = { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "Ren", "Ana", "Bruno" };
        save.Adventurers = names.Select((n, i) => new AdventurerData { Name = n, Class = (AdventurerClass)(i % 8), Rank = (Rank)(i % 3), Level = Adventurer.MinLevel((Rank)(i % 3)) + 2, ViewerId = i >= 12 ? n.ToLowerInvariant() : null }).ToList();
        HomeStage[] stages = { HomeStage.House, HomeStage.Cottage, HomeStage.Manor, HomeStage.Cottage, HomeStage.House, HomeStage.Frame, HomeStage.Cottage, HomeStage.House, HomeStage.Foundation, HomeStage.Cottage, HomeStage.Plot, HomeStage.House };
        save.Homes = stages.Select((s, i) => new HomeData { Owner = i, Plot = i, Stage = s, Seed = 3000 + 101 * i, Building = i == 5 || i == 9 }).ToList();
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        Time.timeScale = 20;
        yield return new WaitForSeconds(6); // plots, houses and tents in place; the NPCs spread out
        Time.timeScale = 0;
        yield return null;
        if (Game.Houses.Count != stages.Length) problems.Add($"{Game.Houses.Count} houses in the scene for {stages.Length} homes");

        var campSpot = GuildBootstrap.Pitch(0);
        Scene("camp", new Vector3(0f, 3.2f, campSpot.z + 12f), campSpot + Vector3.up * 0.6f, 55);
        Scene("camp_side", campSpot + new Vector3(12f, 2.6f, 8f), campSpot + Vector3.up * 0.6f, 55);
        Scene("square_from_door", new Vector3(0, 2.2f, -11.5f), new Vector3(0, 1.2f, -30), 60);
        Scene("street_east_day", new Vector3(14, 1.9f, -18), new Vector3(17, 2.2f, 8), 60);
        Scene("street_north_day", new Vector3(30, 2.0f, 14), new Vector3(-6, 2.0f, 21), 60);
        Scene("aerial", new Vector3(55, 62, -85), new Vector3(2, 0, -8), 55);
        Scene("aerial_top", new Vector3(0, 125, -40), new Vector3(0, 0, -6), 55);

        // At night: lit windows and lanterns.
        Game.Guild.DayTime = Guild.TimeAt(0);
        yield return null;
        yield return null;
        Scene("street_east_night", new Vector3(14, 1.9f, -18), new Vector3(17, 2.2f, 8), 60);
        Scene("street_north_night", new Vector3(30, 2.0f, 14), new Vector3(-6, 2.0f, 21), 60);
        Scene("camp_night", new Vector3(0f, 3.2f, campSpot.z + 12f), campSpot + Vector3.up * 0.6f, 55);
        Game.Guild.DayTime = Guild.TimeAt(13);
        yield return null;
        yield return null;

        // One plot through every stage, built where the game builds it (the plot's house is hidden meanwhile).
        var home = Game.Guild.Homes.First(h => h.Plot == 1);
        var real = Game.Houses[home].house;
        real.SetActive(false);
        var plot = Territory.Plots[1].Center;
        var facing = real.transform.rotation * Vector3.back;
        var steps = new (HomeStage stage, bool building)[]
        {
            (HomeStage.Plot, false), (HomeStage.Plot, true), (HomeStage.Foundation, false), (HomeStage.Foundation, true), (HomeStage.Frame, false),
            (HomeStage.Frame, true), (HomeStage.Cottage, false), (HomeStage.Cottage, true), (HomeStage.House, false), (HomeStage.Manor, false),
        };
        const int W = 640, H = 420;
        var strip = new Texture2D(W * 5, H * 2, TextureFormat.RGBA32, false);
        var side = Vector3.Cross(Vector3.up, facing);
        for (int i = 0; i < steps.Length; i++)
        {
            var house = Furniture.House(home.Seed, FurnitureStyle.FromSeed(ScreenshotTests.HallSeeds[0]), steps[i].stage, steps[i].building, home.Owner.Name, Territory.Plots[1].District);
            house.transform.SetPositionAndRotation(plot, real.transform.rotation);
            var at = plot + Vector3.up * 2.2f;
            var image = Shot($"stage_{i}", at + facing * 12f - side * 7f + Vector3.up * 4f, at, 50, W, H); // from the square's side, clear of the hall
            strip.SetPixels(i % 5 * W, (1 - i / 5) * H, W, H, image.GetPixels());
            Object.Destroy(image);
            house.SetActive(false);
            Object.Destroy(house);
        }
        real.SetActive(true);
        Write(strip, "stages_on_one_plot", true);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // An open cottage near the Boss, door open: from the street, through the door, and from inside.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureAnOpenHouse()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var save = ScreenshotTests.FurnishedSave(7);
        save.DayTime = Guild.TimeAt(13);
        save.Adventurers = Enumerable.Range(0, 3).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1 }).ToList();
        save.Homes = new List<HomeData> { new HomeData { Owner = 0, Plot = 0, Stage = HomeStage.Cottage, Seed = 5 } };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        var home = Game.Guild.Homes.Single();
        var plot = Territory.PlotByPlanId(home.Plot);
        PutBossAt(plot.Center + plot.FacingDirection * 10f + Vector3.up * 1.1f);
        for (float t = 0; t < 5f && !Game.IsHouseOpen(home); t += Time.unscaledDeltaTime) yield return null;
        Assert.IsTrue(Game.IsHouseOpen(home), "the cottage opens near the Boss");
        var house = Game.Houses[home].house.transform;
        var L = Furniture.Layout(home.Seed, home.Stage, plot.District);
        PutBossAt(house.TransformPoint(L.DoorStep) + Vector3.up * 1.1f);
        yield return null;
        yield return Press(Key.E);
        yield return new WaitForSeconds(0.6f);
        PutBossAt(plot.Center + plot.FacingDirection * 25f + Vector3.up * 1.1f); // out of the shots, still within reach
        yield return null;
        Time.timeScale = 0;
        var door = house.TransformPoint(new Vector3(L.X + L.DoorX, L.Plinth + 1.2f, L.Front));
        var inside = house.TransformPoint(new Vector3(L.X, L.Plinth + 1.3f, L.Z));
        var outward = (door - inside).normalized;
        Scene("open_house_street", door + outward * 9f + Vector3.up * 1.5f + Vector3.Cross(Vector3.up, outward) * 4f, inside, 55);
        Scene("open_house_door", door + outward * 3f, inside, 60);
        Scene("open_house_inside", inside - outward * (L.D * 0.35f), door, 75);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // An open two-storey house near the Boss, door open: from the street (both floors), from inside looking at the stair, and upstairs from the top of the stair.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureAnOpenTwoStoreyHouse()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var save = ScreenshotTests.FurnishedSave(7);
        save.DayTime = Guild.TimeAt(13);
        save.Adventurers = Enumerable.Range(0, 3).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1 }).ToList();
        save.Homes = new List<HomeData> { new HomeData { Owner = 0, Plot = 0, Stage = HomeStage.House, Seed = 5 } };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        var home = Game.Guild.Homes.Single();
        var plot = Territory.PlotByPlanId(home.Plot);
        PutBossAt(plot.Center + plot.FacingDirection * 10f + Vector3.up * 1.1f);
        for (float t = 0; t < 5f && !Game.IsHouseOpen(home); t += Time.unscaledDeltaTime) yield return null;
        Assert.IsTrue(Game.IsHouseOpen(home), "the house opens near the Boss");
        var house = Game.Houses[home].house.transform;
        var L = Furniture.Layout(home.Seed, home.Stage, plot.District);
        PutBossAt(house.TransformPoint(L.DoorStep) + Vector3.up * 1.1f);
        yield return null;
        yield return Press(Key.E);
        yield return new WaitForSeconds(0.6f);
        PutBossAt(plot.Center + plot.FacingDirection * 25f + Vector3.up * 1.1f);
        yield return null;
        Time.timeScale = 0;
        var steps = Furniture.StairSteps(L);
        var (stairMinX, stairMaxX) = Furniture.StairSpanX(L);
        float stairMidX = (stairMinX + stairMaxX) * 0.5f;
        float backInnerZ = L.Z + L.D * 0.5f - Furniture.WallThickness;
        float frontInnerZ = L.Front + Furniture.WallThickness;
        var topStep = steps[steps.Count - 1];
        var botStep = steps[0];
        float climbSign = Mathf.Sign(topStep.center.x - botStep.center.x);

        Scene("open_house2_street",
            house.TransformPoint(new Vector3(L.X + 3.5f, L.Plinth + L.Storey + 0.6f, L.Front - 10.5f)),
            house.TransformPoint(new Vector3(L.X, L.Plinth + L.Storey * 0.95f, L.Z)), 55);
        Scene("open_house2_stairs",
            house.TransformPoint(new Vector3(Mathf.Lerp(L.X, L.X - (stairMidX - L.X), 0.35f), L.Plinth + 1.6f, frontInnerZ + 0.9f)),
            house.TransformPoint(new Vector3(stairMidX, L.Plinth + L.Storey * 0.45f, backInnerZ - Furniture.StairWidth * 0.5f)), 70);
        Scene("open_house2_upstairs",
            house.TransformPoint(new Vector3(topStep.center.x - climbSign * 0.45f, L.Plinth + L.Storey + 1.55f, backInnerZ - Furniture.StairWidth * 0.5f)),
            house.TransformPoint(new Vector3(L.X - climbSign * L.W * 0.28f, L.Plinth + L.Storey + 1.0f, L.Front + L.D * 0.25f)), 72);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureGuildSites()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(13);
        yield return null;
        Time.timeScale = 0;

        var plan = Territory.Plan;
        Assert.IsNotNull(plan, "Territory.Plan must be initialized");
        Game.Guild.SetSiteCount(plan);
        Game.Guild.Sites.Clear();

        var kinds = new[] { GuildSiteKind.Park, GuildSiteKind.Fair, GuildSiteKind.TrainingGround, GuildSiteKind.Temple };
        var shots = new List<(int siteId, string tag)>();
        for (int i = 0; i < kinds.Length && i < plan.GuildSites.Count; i++)
        {
            Game.Guild.Sites[i] = new GuildSiteState
            {
                SiteId = i,
                Kind = kinds[i],
                Building = false,
                Level = 1,
            };
            shots.Add((i, kinds[i].ToString().ToLowerInvariant()));
        }
        if (plan.GuildSites.Count > 4)
        {
            Game.Guild.Sites[4] = new GuildSiteState
            {
                SiteId = 4,
                Kind = GuildSiteKind.Temple,
                Building = true,
                BuildStartDay = Game.Guild.GameDays,
            };
            shots.Add((4, "obra"));
        }

        var extraFairStates = new (string tag, int level, bool upgrading)[]
        {
            ("fair_nivel2", 2, false),
            ("fair_nivel3", 3, false),
            ("fair_mejorando", 1, true),
        };
        var fallbackFairShots = new List<(string tag, int level, bool upgrading)>();
        for (int i = 0; i < extraFairStates.Length; i++)
        {
            int siteId = 5 + i;
            var (tag, level, upgrading) = extraFairStates[i];
            if (siteId < plan.GuildSites.Count)
            {
                Game.Guild.Sites[siteId] = new GuildSiteState
                {
                    SiteId = siteId,
                    Kind = GuildSiteKind.Fair,
                    Building = false,
                    Level = level,
                    Upgrading = upgrading,
                    UpgradeStartDay = upgrading ? Game.Guild.GameDays : 0,
                };
                shots.Add((siteId, tag));
            }
            else
            {
                fallbackFairShots.Add((tag, level, upgrading));
            }
        }

        Game.RefreshTown();
        yield return null;

        const float CameraDistance = 14f, CameraHeight = 6f, BoundsMargin = 0.3f;
        void CaptureSite(int siteId, string tag)
        {
            var site = plan.Site(siteId);
            Assert.IsNotNull(site, $"plan.Site({siteId}) must exist");
            var model = Game.GuildSiteModel(siteId);
            Assert.IsNotNull(model, $"site {siteId} ({tag}) model must exist");

            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            Assert.IsNotEmpty(renderers, $"site {siteId} ({tag}) must have renderers");
            Bounds bounds = renderers[0].bounds;
            for (int r = 1; r < renderers.Length; r++)
                bounds.Encapsulate(renderers[r].bounds);

            float limit = (float)site.HalfSize + BoundsMargin;
            Assert.GreaterOrEqual(bounds.min.x, (float)site.Center.X - limit, $"site {siteId} ({tag}) min.x exceeds site square");
            Assert.LessOrEqual(bounds.max.x, (float)site.Center.X + limit, $"site {siteId} ({tag}) max.x exceeds site square");
            Assert.GreaterOrEqual(bounds.min.z, (float)site.Center.Z - limit, $"site {siteId} ({tag}) min.z exceeds site square");
            Assert.LessOrEqual(bounds.max.z, (float)site.Center.Z + limit, $"site {siteId} ({tag}) max.z exceeds site square");

            Vector3 center = new Vector3((float)site.Center.X, 0f, (float)site.Center.Z);
            float rad = (float)site.FacingDegrees * Mathf.Deg2Rad;
            Vector3 facing = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            Vector3 side = Vector3.Cross(Vector3.up, facing);
            Vector3 awayDir = (facing * 0.90f + side * 0.42f).normalized;
            Vector3 from = center + awayDir * CameraDistance + Vector3.up * CameraHeight;
            Vector3 lookAt = center + Vector3.up * 1.6f;

            string fileName = $"sitio_{tag}";
            var image = Shot(fileName, from, lookAt, 50f, 1280, 800, null);
            Write(image, fileName, false);
            LogPiece(fileName, model);
        }

        foreach (var (siteId, tag) in shots)
            CaptureSite(siteId, tag);

        foreach (var (tag, level, upgrading) in fallbackFairShots)
        {
            int siteId = 1 % plan.GuildSites.Count;
            Game.Guild.Sites[siteId] = new GuildSiteState
            {
                SiteId = siteId,
                Kind = GuildSiteKind.Fair,
                Building = false,
                Level = level,
                Upgrading = upgrading,
                UpgradeStartDay = upgrading ? Game.Guild.GameDays : 0,
            };
            Game.RefreshTown();
            yield return null;
            CaptureSite(siteId, tag);
        }

        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    void Scene(string name, Vector3 from, Vector3 at, float fov)
    {
        var image = Shot(name, from, at, fov, 1600, 900, null);
        Write(image, name, true);
    }

    void Write(Texture2D image, string name, bool jpg)
    {
        image.Apply();
        File.WriteAllBytes(Path.Combine(Folder, name + (jpg ? ".jpg" : ".png")), jpg ? image.EncodeToJPG(88) : image.EncodeToPNG());
        Object.Destroy(image);
    }

    static void LogPiece(string what, GameObject piece)
    {
        int triangles = 0;
        foreach (var f in piece.GetComponentsInChildren<MeshFilter>())
            if (f.sharedMesh)
                for (int s = 0; s < f.sharedMesh.subMeshCount; s++)
                    triangles += (int)f.sharedMesh.GetIndexCount(s) / 3;
        Debug.Log($"[QA] {what}: {piece.GetComponentsInChildren<MeshRenderer>().Length} renderers, {triangles} triangles");
    }

    static GameObject Stand(Adventurer a, Vector3 feet, float yaw)
    {
        var go = new GameObject(a.Name);
        go.transform.position = feet + Vector3.up; // the NPC's root is 1 m over the floor
        AdventurerFigure.Create(go.transform, a).FaceNow(yaw);
        return go;
    }

    static void PutFigure(GameObject figure, Vector3 feet, float yaw)
    {
        figure.transform.position = feet + Vector3.up;
        figure.GetComponent<AdventurerFigure>().FaceNow(yaw);
    }

    // A grassy floor and a fill light on the stage (the scene's sun lights it too).
    static List<Object> StageSet(float size)
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.05f;
        floor.transform.localScale = new Vector3(size, 0.1f, size);
        floor.GetComponent<Renderer>().material.color = new Color(0.36f, 0.50f, 0.24f);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.5f;
        fill.transform.rotation = Quaternion.Euler(30, 160, 0);
        return new List<Object> { floor, fill.gameObject };
    }

    // background: a sky colour for the stage high above the scene; null for the scene's own sky.
    Texture2D Shot(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height, Color? background = default)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 1200;
        if (from.y > 300) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = background ?? Background; }
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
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

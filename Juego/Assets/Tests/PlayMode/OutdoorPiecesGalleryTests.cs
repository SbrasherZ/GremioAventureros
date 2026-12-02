using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Places all ten outdoor construction pieces onto the guild plaza, main avenue verges and main avenue using the Boss
// placement pipeline, verifies fitting and EntranceArch rules, and captures daylight gallery screenshots.
public class OutdoorPiecesGalleryTests : GuildSceneFixture
{
    const int ShotWidth = 1280, ShotHeight = 720;
    const double DaylightHour = 14.0;
    const float CloudCover = 0.1f;
    const float CloseUpDistance = 4.0f;
    const float ArchShotDistance = 16f;
    const float TreeShotDistance = 7f;
    const int ViewTurns = 12;
    const int StatueRow = 5; // consecutive seeds: one statue per class
    const float StatueRowGap = 3f, StatueRowZ = -44f;
    const float StatueFaceY = 2.1f, StatueCloseUp = 2.8f; // the figure's middle on its plinth, and how far the close-up stands
    const float PropMaxSize = 12f;
    const float EyeHeight = 1.7f;
    const float ShotFov = 55f;
    const float WideArchFov = 68f;
    const int TestCopperGrant = 10000;

    static readonly string OutputFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "construccion"));

    readonly List<string> problems = new List<string>();
    Camera shotCam;
    RenderTexture target;

    [UnityTest, Timeout(300000)]
    public IEnumerator PlacesOutdoorPiecesVerifiesArchRulesAndCapturesGallery()
    {
        problems.Clear();
        Directory.CreateDirectory(OutputFolder);

        Game.Guild.DayTime = Guild.TimeAt(DaylightHour);
        Game.Guild.WeatherToday = new WeatherDay { Cover = CloudCover };
        Game.Guild.Copper += TestCopperGrant;
        PutBossAt(AtCounter);

        yield return null;
        yield return null;

        var townPlan = Game.ActiveTownPlanForTest;
        Assert.IsNotNull(townPlan, "town plan should exist after boot");
        var sq = GuildHall.SquareRect();
        float cz = sq.center.y;
        float plazaSouthZ = sq.yMin;
        float mainHalf = (float)(townPlan.MainAvenue.Width * 0.5);
        float vergeX = Mathf.Round((mainHalf + 1.5f) * 2f) / 2f;
        float archZ = -((float)TownTuning.PlazaRadius + 18f);

        // Arch must be refused off the main avenue before any arch has been built.
        Log.Clear();
        Assert.IsFalse(Game.CanFitDecorationLikeBoss(FurnitureType.EntranceArch, new Vector3(0f, 0f, cz), 0f, snap: false),
            "arch must not fit on the plaza");
        Assert.IsFalse(Game.TryPlaceDecorationLikeBoss(FurnitureType.EntranceArch, new Vector3(0f, 0f, cz), 0f, out var rejectedOffAvenue, snap: false),
            "Boss placement must refuse arch off the main avenue");
        Assert.IsNull(rejectedOffAvenue);
        Assert.IsTrue(Log.Any(l => l.Contains("avenida principal")), "off-avenue arch refusal should log Spanish explanation");

        var placements = new (FurnitureType type, Vector3 pos, float yaw, float lookY, float fov)[]
        {
            (FurnitureType.PlazaBench, new Vector3(6.0f, 0f, cz + 4.5f), 0f, 0.5f, ShotFov),
            (FurnitureType.FlowerPot, new Vector3(-2.5f, 0f, cz), 0f, 0.45f, ShotFov),
            (FurnitureType.FlowerPots, new Vector3(2.0f, 0f, cz + 2.0f), 0f, 0.45f, ShotFov),
            (FurnitureType.Planter, new Vector3(7.0f, 0f, cz - 2.5f), 0f, 0.45f, ShotFov),
            (FurnitureType.Fountain, new Vector3(2.5f, 0f, cz - 2.5f), 0f, 0.85f, ShotFov),
            (FurnitureType.GuildStatue, new Vector3(10.0f, 0f, cz + 1.5f), 0f, 2.0f, ShotFov),
            (FurnitureType.StreetLamp, new Vector3(vergeX, 0f, plazaSouthZ - 6.0f), 90f, 1.45f, ShotFov),
            (FurnitureType.BannerLamp, new Vector3(-vergeX, 0f, plazaSouthZ - 6.0f), 270f, 1.45f, ShotFov),
            (FurnitureType.PlantedTree, new Vector3(vergeX + 0.5f, 0f, plazaSouthZ - 14.0f), 0f, 1.6f, WideArchFov),
            (FurnitureType.EntranceArch, new Vector3(0f, 0f, archZ), 0f, 3.8f, WideArchFov),
        };

        var built = new Dictionary<FurnitureType, (GameObject piece, float lookY, float fov)>();
        foreach (var (type, pos, yaw, lookY, fov) in placements)
        {
            Assert.IsTrue(Game.CanFitDecorationLikeBoss(type, pos, yaw), $"{type} should fit at {pos}");
            int copperBefore = Game.Guild.Copper;
            bool placedOk = Game.TryPlaceDecorationLikeBoss(type, pos, yaw, out var go);
            Assert.IsTrue(placedOk, $"{type} should build at {pos}");
            Assert.IsNotNull(go, $"{type} returned piece should not be null");
            Assert.Less(Game.Guild.Copper, copperBefore, $"{type} purchase should spend copper");
            built[type] = (go, lookY, fov);
        }

        // Only one entrance arch is allowed per guild.
        Log.Clear();
        Assert.IsFalse(Game.TryPlaceDecorationLikeBoss(FurnitureType.EntranceArch, new Vector3(0f, 0f, archZ - 14f), 0f, out var secondArch),
            "second entrance arch must be refused");
        Assert.IsNull(secondArch);
        Assert.IsTrue(Log.Any(l => l.Contains("Solo puede haber un")), "second arch refusal should log Spanish singleton message");

        // Let frame/light/grass state settle before capturing daylight gallery images.
        for (int i = 0; i < 4; i++) yield return null;

        yield return CaptureView("afuera_plaza",
            new Vector3(-7.5f, 3.6f, cz - 7.5f),
            new Vector3(1.5f, 1.2f, cz + 0.5f),
            ShotFov);

        yield return CaptureView("afuera_avenida",
            new Vector3(0f, 3.2f, plazaSouthZ + 1.5f),
            new Vector3(0f, 2.1f, archZ),
            ShotFov);

        // Small props only: the ground and the hall are large boxes the camera always sits in or looks past.
        var props = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.size.magnitude < PropMaxSize).ToArray();
        foreach (var entry in placements)
        {
            var (go, lookY, fov) = built[entry.type];
            Vector3 p = go.transform.position;
            Vector3 front = go.transform.rotation * Vector3.back;
            Vector3 side = go.transform.rotation * Vector3.right;
            Vector3 offsetDir = (front * 0.85f + side * 0.45f).normalized;
            float distance = entry.type == FurnitureType.EntranceArch ? ArchShotDistance
                : entry.type == FurnitureType.PlantedTree ? TreeShotDistance : CloseUpDistance;
            Vector3 at = p + Vector3.up * lookY;
            // Turn around the piece until no plaza prop (well roof, notice board) stands between the camera and it.
            Vector3 from = p + offsetDir * distance + Vector3.up * EyeHeight;
            for (int turn = 0; turn < ViewTurns; turn++)
            {
                var candidate = p + Quaternion.Euler(0f, turn * 360f / ViewTurns, 0f) * offsetDir * distance + Vector3.up * EyeHeight;
                // Renderer boxes, not colliders: the well roof and the notice board have no collider up there.
                var ray = new Ray(candidate, (at - candidate).normalized);
                float reach = Vector3.Distance(candidate, at);
                bool blocked = props.Any(r => r && !r.transform.IsChildOf(go.transform)
                    && r.bounds.IntersectRay(ray, out float hitAt) && hitAt < reach);
                if (!blocked) { from = candidate; break; }
            }
            yield return CaptureView($"afuera_{entry.type}", from, at, fov);
        }

        // A row of statues, one per seed, to see the heroes they show side by side.
        var statueStyle = FurnitureStyle.FromSeed(3);
        var row = new List<GameObject>();
        for (int i = 0; i < StatueRow; i++)
        {
            var statue = Furniture.Create(FurnitureType.GuildStatue, i + 1, statueStyle);
            statue.transform.position = new Vector3((i - (StatueRow - 1) * 0.5f) * StatueRowGap, 0f, StatueRowZ);
            row.Add(statue);
        }
        yield return CaptureView("afuera_estatuas", new Vector3(0f, 2.3f, StatueRowZ - 8.5f), new Vector3(0f, 2.0f, StatueRowZ), ShotFov);
        for (int i = 0; i < row.Count; i++)
        {
            var at = row[i].transform.position + Vector3.up * StatueFaceY;
            yield return CaptureView($"afuera_estatua_{i + 1}", at + new Vector3(0f, 0.3f, -StatueCloseUp), at, ShotFov);
        }
        foreach (var statue in row) Object.Destroy(statue);

        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    [TearDown]
    public void DropCamera()
    {
        var eye = EyeCamera();
        if (eye) eye.enabled = true;
        if (shotCam) Object.Destroy(shotCam.gameObject);
        if (target) target.Release();
        shotCam = null;
        target = null;
    }

    static Camera EyeCamera()
    {
        var boss = GameObject.Find("Jefe");
        return boss ? boss.GetComponentInChildren<Camera>(true) : null;
    }

    IEnumerator CaptureView(string name, Vector3 from, Vector3 at, float fov)
    {
        if (!shotCam)
        {
            var eye = EyeCamera();
            shotCam = new GameObject("Galeria exterior").AddComponent<Camera>();
            if (eye)
            {
                shotCam.CopyFrom(eye);
                eye.enabled = false;
            }
            shotCam.enabled = true;
            shotCam.tag = "MainCamera";
            target = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            shotCam.targetTexture = target;
        }
        shotCam.fieldOfView = fov;
        shotCam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        yield return null;
        yield return null;

        var image = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
        RenderTexture.active = target;
        image.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
        image.Apply();
        RenderTexture.active = null;

        var pixels = image.GetPixels32();
        if (pixels.All(px => px.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        int magenta = pixels.Count(px => px.r > 230 && px.g < 30 && px.b > 230);
        if (magenta > pixels.Length / 200) problems.Add($"{name}: {magenta} magenta pixels");

        File.WriteAllBytes(Path.Combine(OutputFolder, name + ".jpg"), image.EncodeToJPG(92));
        Object.Destroy(image);
    }
}

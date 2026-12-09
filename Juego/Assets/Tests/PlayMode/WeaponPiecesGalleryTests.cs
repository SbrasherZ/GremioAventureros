using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// For review by eye, docs/galeria/armas/unity: the assembled blades and shields (WeaponModel.Pieces.cs) by rarity, from near, under
// the noon, the night and a dungeon's torch, in the hand of a man and a woman in plate (carried, and the guard up) and sheathed.
public class WeaponPiecesGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "armas", "unity"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.2f, 0.21f, 0.24f);
    static readonly Color CaveAmbient = new Color(0.05f, 0.05f, 0.06f), Torch = new Color(1f, 0.62f, 0.3f);
    const int ClothFrames = 12, GuardFrames = 30, Supersample = 2;
    readonly List<string> problems = new List<string>();

    static Weapon Find(WeaponFamily family, Rarity rarity, Func<Weapon, bool> ok, int from = 1)
    {
        for (int seed = from; seed < from + 5000; seed++)
        {
            var w = WeaponGenerator.Generate(family, seed * 7919, null, rarity);
            if (ok(w)) return w;
        }
        throw new InvalidOperationException($"no {family} found");
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheWeapons()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(11);
        yield return null;
        var key = Sun(0.9f, Quaternion.Euler(38, -40, 0));
        var families = new[] { WeaponFamily.Sword, WeaponFamily.Sword, WeaponFamily.Sword, WeaponFamily.Sword, WeaponFamily.Katana, WeaponFamily.Rapier,
            WeaponFamily.Dagger, WeaponFamily.Dagger, WeaponFamily.Shield, WeaponFamily.Shield, WeaponFamily.Shield };
        float[] places = { 0.3f, 0.72f, 1.14f, 1.56f, 1.95f, 2.32f, 2.66f, 2.92f, 3.42f, 4.12f, 4.9f };

        // Every family by rarity, three rarities a sheet.
        var rows = new List<Texture2D>();
        for (int r = 0; r < 6; r++)
        {
            var models = new List<GameObject>();
            for (int i = 0; i < families.Length; i++)
            {
                int outline = i - 8, seed = 3100 + 211 * i + 17 * r;
                Weapon w;
                do w = WeaponGenerator.Generate(families[i], seed++, null, (Rarity)r);
                while (w.Length > 1.15f || (outline >= 0 && (w.HeadShape != outline || w.Length > 1.05f)) || (i < 4 && w.Curve > 0 != (i == 2)));
                var model = WeaponModel.Create(w);
                var b = BoundsOf(model);
                model.transform.position = Stage + new Vector3(places[i] - 2.65f, -b.center.y, 0);
                model.transform.rotation = Quaternion.Euler(0, outline >= 0 ? -15 : -8, 0);
                models.Add(model);
            }
            models.Add(Label(Names[r], WeaponModel.RarityColor[r], Stage + new Vector3(-2.62f, 0.84f, -0.5f), 0.1f));
            yield return null;
            rows.Add(Shot($"row {r}", Stage + new Vector3(0, 0.1f, -14f), Stage, 2 * Mathf.Atan(0.9f / 14f) * Mathf.Rad2Deg, 1600, 533));
            foreach (var m in models) Object.Destroy(m);
            yield return null;
        }
        Save(rows.Take(3).ToList(), 1, "todas.jpg");
        Save(rows.Skip(3).ToList(), 1, "todas_2.jpg");

        // The seeds of the old gallery (00_Sword.png and 13_Shield.png), one of each rarity, for antes_despues.jpg.
        foreach (var family in new[] { WeaponFamily.Sword, WeaponFamily.Shield })
        {
            var now = new List<Texture2D>();
            foreach (int i in new[] { 0, 2, 3, 4, 6, 7 }) yield return Near(now, WeaponGenerator.Generate(family, 1000 + 37 * i, null, (Rarity)(i * 6 / 8)), false, true);
            Save(now, 3, Path.Combine(Application.dataPath, "..", "Logs", $"ahora_{family}.jpg"));
        }

        // From near: the hilt of a sword and a shield of every rarity, and the other hilts.
        var near = new List<Texture2D>();
        for (int r = 0; r < 6; r++)
        {
            yield return Near(near, WeaponGenerator.Generate(WeaponFamily.Sword, 5200 + 31 * r, null, (Rarity)r));
            yield return Near(near, WeaponGenerator.Generate(WeaponFamily.Shield, 5300 + 37 * r, null, (Rarity)r));
        }
        foreach (var f in new[] { WeaponFamily.Katana, WeaponFamily.Rapier, WeaponFamily.Dagger, WeaponFamily.Shield }) yield return Near(near, WeaponGenerator.Generate(f, 4, null, Rarity.Rare), f == WeaponFamily.Shield);
        Save(near, 4, "cerca.jpg");

        // The six metals by day, by night and by a torch.
        var lights = new List<Texture2D>();
        for (int light = 0; light < 3; light++)
        {
            var ambient = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.reflectionIntensity);
            Light torch = null;
            if (light == 1) Game.Guild.DayTime = Guild.TimeAt(23);
            key.enabled = light == 0;
            Time.timeScale = 1; // the sky and its probe follow the hour
            yield return new WaitForSecondsRealtime(6f);
            Time.timeScale = 0;
            if (light == 2)
            {
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.enabled = false;
                foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) p.enabled = false; // an arena has none
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = CaveAmbient;
                torch = new GameObject("QA torch").AddComponent<Light>();
                torch.type = LightType.Point;
                torch.color = Torch;
                torch.intensity = 6;
                torch.range = 8;
                torch.transform.position = Stage + new Vector3(-1.2f, 0.8f, -1.6f);
            }
            var models = new List<GameObject>();
            for (int r = 0; r < 6; r++)
            {
                var model = WeaponModel.Create(Find(WeaponFamily.Sword, (Rarity)r, w => w.Type == WeaponType.Sword && w.Curve == 0, 40 + r));
                model.transform.position = Stage + new Vector3((r - 2.5f) * 0.36f, -0.3f, 0);
                model.transform.rotation = Quaternion.Euler(0, -20, 0);
                models.Add(model);
            }
            yield return null;
            lights.Add(Shot($"light {light}", Stage + new Vector3(0, 0.2f, -4f), Stage, 22, 1600 / 2, 560));
            foreach (var m in models) Object.Destroy(m);
            if (torch) Object.Destroy(torch.gameObject);
            (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.reflectionIntensity) = ambient;
            yield return null;
        }
        Save(lights, 2, "luces.jpg");
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheHandsAndTheSheaths()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Sun(0.45f, Quaternion.Euler(30, 160, 0));
        Sun(0.45f, Quaternion.Euler(25, 10, 0));
        var sword = Find(WeaponFamily.Sword, Rarity.Rare, w => w.Type == WeaponType.Sword);
        List<Texture2D> hands = new List<Texture2D>(), near = new List<Texture2D>();
        foreach (var (female, outline) in new[] { (false, WeaponType.Shield), (true, WeaponType.Buckler) })
        {
            var figure = Fighter(female, true, sword, Find(WeaponFamily.Shield, Rarity.Rare, w => w.Type == outline));
            for (int guard = 0; guard < 2; guard++)
            {
                yield return Pose(figure, guard == 1);
                if (hands.Count == 0) Object.Destroy(Shot("warm-up", Stage + new Vector3(0, 1, 3), Stage, 34, 64, 64));
                var chest = Stage + new Vector3(female ? -0.02f : -0.08f, 1.05f, 0);
                foreach (var from in new[] { new Vector3(0.45f, 0.25f, 2.5f), new Vector3(-0.6f, 0.3f, -2.5f) })
                    hands.Add(Shot($"hand {female} {guard}", chest + from, chest, 32, 400, 800));
                yield return Straps(near, figure, guard == 1);
            }
            Object.Destroy(figure.gameObject);
            yield return null;
        }
        Save(hands, 4, "en_mano.jpg");
        Save(near, 4, "agarre.jpg");

        // Put away: sword and shield, greatsword, katana, rapier, two daggers.
        var sheaths = new List<Texture2D>();
        foreach (var (main, off, female) in new[]
        {
            (sword, Find(WeaponFamily.Shield, Rarity.Rare, w => w.Type == WeaponType.Shield), false),
            (Find(WeaponFamily.Sword, Rarity.Epic, w => w.Type == WeaponType.Greatsword), null, true),
            (Find(WeaponFamily.Katana, Rarity.Rare, w => true), null, true),
            (Find(WeaponFamily.Rapier, Rarity.Legendary, w => true), null, false),
            (Find(WeaponFamily.Dagger, Rarity.Rare, w => true), Find(WeaponFamily.Dagger, Rarity.Epic, w => true), true),
            (Find(WeaponFamily.Sword, Rarity.Uncommon, w => w.Type == WeaponType.Saber), Find(WeaponFamily.Shield, Rarity.Legendary, w => w.Type == WeaponType.Buckler), false),
        })
        {
            var a = new Adventurer("Prueba", Rank.D) { Class = AdventurerClass.Warrior, Gender = female ? Gender.Female : Gender.Male };
            a.Equip(main, off);
            var go = new GameObject("Prueba");
            go.transform.position = Stage + Vector3.up;
            var figure = AdventurerFigure.Create(go.transform, a);
            Time.timeScale = 1;
            for (int frame = 0; frame < ClothFrames; frame++) yield return null;
            Time.timeScale = 0;
            figure.FaceNow(0);
            yield return null;
            foreach (var from in new[] { new Vector3(-1.2f, 1.3f, -2.9f), new Vector3(-3.1f, 1.3f, 0.5f) })
                sheaths.Add(Shot("sheathed", Stage + from, Stage + new Vector3(0, 0.95f, 0), 34, 400, 620));
            Object.Destroy(go);
            yield return null;
        }
        Save(sheaths, 4, "fundas.jpg");
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // A shield's strap in the fist and its loop round the forearm, for every outline, on a man and a woman, in plate and without,
    // with the arm hanging and the guard up.
    [UnityTest, Timeout(600000)]
    public IEnumerator TheStrapsHoldTheArm()
    {
        problems.Clear();
        Time.timeScale = 0;
        yield return null;
        var sword = Find(WeaponFamily.Sword, Rarity.Rare, w => w.Type == WeaponType.Sword);
        var report = new System.Text.StringBuilder();
        foreach (string outline in new[] { "heater", "kite", "redondo", "torre" })
        {
            var shield = Find(WeaponFamily.Shield, Rarity.Rare, w => WeaponModel.OutlineOf(w) == outline);
            foreach (bool female in new[] { false, true })
                foreach (bool plate in new[] { false, true })
                {
                    var figure = Fighter(female, plate, sword, shield);
                    for (int guard = 0; guard < 2; guard++)
                    {
                        yield return Pose(figure, guard == 1);
                        string what = $"{outline} {(female ? "mujer" : "hombre")} {(plate ? "placas" : "tela")} {(guard == 1 ? "guardia" : "colgando")}";
                        var straps = figure.GetComponentInChildren<ShieldStraps>();
                        var body = figure.GetComponentInChildren<HumanBody>();
                        report.AppendLine(MeasureStraps(straps, figure.FistWorld(1), body.Bone("LeftHand").position, body.Bone("LeftLowerArm").position, what, problems));
                    }
                    Object.Destroy(figure.gameObject);
                    yield return null;
                }
        }
        Debug.Log("[QA] straps\n" + report);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    const float MaxBarMiss = 0.015f; // m from the fist's hole to the bar's axis
    const float LoopRoom = 0.025f;   // m the loop must stand from the forearm's middle on both sides and over it

    // Measured on the straps' own vertices.
    public static string MeasureStraps(ShieldStraps straps, Vector3 hole, Vector3 wrist, Vector3 elbow, string what, List<string> problems)
    {
        var t = straps.transform;
        var v = straps.GetComponent<MeshFilter>().sharedMesh.vertices.Select(p => t.TransformPoint(p)).ToArray();
        // The bar: the hand strap's part that stands furthest off the board; its axis by power iteration.
        var hand = v.Take(straps.HandVertices).ToArray();
        float far = hand.Max(p => straps.Depth(p));
        var bar = hand.Where(p => straps.Depth(p) > far - 0.035f).ToArray();
        var middle = bar.Aggregate(Vector3.zero, (sum, p) => sum + p) / bar.Length;
        var axis = new Vector3(0.3f, 0.8f, 0.5f);
        for (int k = 0; k < 20; k++) axis = bar.Aggregate(Vector3.zero, (sum, p) => sum + (p - middle) * Vector3.Dot(p - middle, axis)).normalized;
        float miss = Vector3.ProjectOnPlane(hole - middle, axis).magnitude;
        if (miss > MaxBarMiss) problems.Add($"{what}: the fist is {miss * 100:0.0} cm from the bar");
        string text = $"{what}: bar {miss * 1000:0} mm";
        if (!straps.HasLoop) return text;
        var loop = v.Skip(straps.HandVertices).ToArray();
        var along = (elbow - wrist).normalized;
        var about = loop.Aggregate(Vector3.zero, (sum, p) => sum + p) / loop.Length;
        var arm = wrist + along * Vector3.Dot(about - wrist, along); // the forearm's middle under the loop
        var across = Vector3.Cross(along, t.forward).normalized;
        float left = loop.Max(p => Vector3.Dot(p - arm, across)), right = loop.Max(p => -Vector3.Dot(p - arm, across)), over = loop.Max(p => straps.Depth(p)) - straps.Depth(arm);
        if (left < LoopRoom || right < LoopRoom || over < LoopRoom) problems.Add($"{what}: the forearm is outside its loop (sides {left * 100:0.0} and {right * 100:0.0} cm, over {over * 100:0.0} cm)");
        return text + $", loop sides {left * 1000:0}/{right * 1000:0} mm, over {over * 1000:0} mm";
    }

    // In a fighter's hands, at the stage.
    static AdventurerFigure Fighter(bool female, bool plate, Weapon main, Weapon off)
    {
        var a = new Adventurer(female ? "Ana" : "Bruno", Rank.D) { Class = AdventurerClass.Knight, Gender = female ? Gender.Female : Gender.Male };
        if (plate) a.Plated();
        a.Equip(main, off);
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.CreateFighter(go.transform, Attire.Knight, 7, main, off, a);
    }

    static IEnumerator Pose(AdventurerFigure figure, bool guard)
    {
        figure.ShieldFront[1] = guard;
        figure.ArmOverride[0] = guard ? new Vector3(-35, 0, 14) : (Vector3?)null;
        figure.ArmOverride[1] = guard ? new Vector3(-57, 21, 0) : (Vector3?)null;
        Time.timeScale = 1;
        for (int frame = 0; frame < GuardFrames; frame++)
        {
            figure.Tick(Time.deltaTime, null, false);
            yield return null;
        }
        Time.timeScale = 0;
        yield return null;
        figure.Tick(0, null, false); // the pose of this very frame: the clips' players moved the bones again before it
    }

    // The shield hand from behind, from over it and from its own side, and the sword's.
    IEnumerator Straps(List<Texture2D> tiles, AdventurerFigure figure, bool guard)
    {
        var fist = figure.FistWorld(1);
        var at = guard ? fist + new Vector3(-0.08f, 0, -0.02f) : fist + new Vector3(0, 0.08f, 0);
        foreach (var from in guard ? new[] { new Vector3(0.48f, 0.08f, -0.06f), new Vector3(0.06f, 0.34f, -0.12f), new Vector3(0.05f, -0.36f, -0.1f) } : new[] { new Vector3(0.12f, 0.1f, -0.8f), new Vector3(0.35f, -0.25f, 0.65f), new Vector3(-0.1f, 0.85f, -0.35f) })
            tiles.Add(Shot("strap", at + from, at, guard ? 48 : 26, 400, 400));
        tiles.Add(Shot("grip", figure.FistWorld(0) + new Vector3(0.5f, 0.25f, 0.6f), figure.FistWorld(0), 24, 400, 400));
        yield return null;
    }

    // Every weapon type the generator makes (Skull is retired), three seeds each at Common, Rare and Epic: each must build a
    // visible, finite mesh; one tile per type in docs/galeria/armas/unity/tipos.jpg.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureEveryType()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(11);
        yield return null;
        var key = Sun(0.9f, Quaternion.Euler(38, -40, 0));
        var rarities = new[] { Rarity.Common, Rarity.Rare, Rarity.Epic };
        var found = new Dictionary<(WeaponType, Rarity), Weapon>();
        foreach (WeaponFamily family in Enum.GetValues(typeof(WeaponFamily)))
            foreach (var r in rarities)
                for (int seed = 1; seed < 4000; seed++)
                {
                    var w = WeaponGenerator.Generate(family, seed * 7919 + (int)r, null, r);
                    found.TryAdd((w.Type, r), w);
                }

        var tiles = new List<Texture2D>();
        foreach (WeaponType type in Enum.GetValues(typeof(WeaponType)))
        {
            if (type == WeaponType.Skull) continue;
            var models = new List<GameObject>();
            float x = 0, top = 0;
            foreach (var r in rarities)
            {
                if (!found.TryGetValue((type, r), out var w)) { problems.Add($"{type} {r}: never generated"); continue; }
                var model = WeaponModel.Create(w);
                var mesh = model.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh ? f.sharedMesh.vertexCount : 0)
                         + model.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0);
                if (mesh == 0) problems.Add($"{type} {r}: no mesh");
                var b = BoundsOf(model);
                if (float.IsNaN(b.size.x + b.size.y + b.size.z) || b.size.magnitude < 0.05f) problems.Add($"{type} {r}: bad bounds {b.size}");
                float width = Mathf.Max(b.size.x, b.size.z);
                model.transform.position = Stage + new Vector3(x + width / 2 - b.center.x, -b.min.y, 0);
                x += width + 0.15f;
                top = Mathf.Max(top, b.size.y);
                models.Add(model);
            }
            if (models.Count == 0) continue;
            foreach (var m in models) m.transform.position -= new Vector3(x / 2, 0, 0);
            float span = Mathf.Max(top, x) * 1.15f;
            models.Add(Label(type.ToString(), Color.white, Stage + new Vector3(-span / 2 * 0.95f, top + span * 0.07f, 0f), span * 0.06f));
            yield return null;
            var centre = Stage + new Vector3(0, top / 2 + 0.03f * span, 0);
            tiles.Add(Shot($"type {type}", centre + new Vector3(0, 0, -span / 2 / Mathf.Tan(15 * Mathf.Deg2Rad)), centre, 30, 400, 400));
            foreach (var m in models) Object.Destroy(m);
            yield return null;
        }
        Save(tiles, 6, "tipos.jpg");
        Object.Destroy(key.gameObject);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    static readonly string[] Names = { "Común (hierro)", "Poco común (acero)", "Raro (mitril)", "Épico (oricalco)", "Legendario (lunar)", "Mítico (adamantita)" };

    static GameObject Label(string text, Color colour, Vector3 at, float size)
    {
        var go = new GameObject("QA label");
        go.transform.position = at;
        var t = go.AddComponent<TextMesh>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = 64;
        t.characterSize = size * 0.16f;
        t.color = colour;
        go.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
        return go;
    }

    IEnumerator Near(List<Texture2D> tiles, Weapon w, bool behind = false, bool whole = false)
    {
        var model = WeaponModel.Create(w);
        bool shield = w.Family == WeaponFamily.Shield;
        var b = BoundsOf(model);
        model.transform.position = Stage;
        model.transform.rotation = Quaternion.Euler(0, behind ? 150 : -22, 0);
        yield return null;
        float span = whole || shield ? Mathf.Max(b.size.y, b.size.x) * 1.06f : w.Family == WeaponFamily.Dagger ? 0.42f : 0.5f;
        var at = Stage + (whole || shield ? b.center : new Vector3(0, w.Family == WeaponFamily.Dagger ? 0.06f : 0.07f, 0));
        tiles.Add(Shot($"near {w.Family} {w.Rarity}", at + new Vector3(0, 0.12f, -1) * span / 2 / Mathf.Tan(15 * Mathf.Deg2Rad), at, 30, whole ? 266 : 400, 400));
        Object.Destroy(model);
        yield return null;
    }

    static Light Sun(float intensity, Quaternion turn)
    {
        var l = new GameObject("QA light").AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = intensity;
        l.transform.rotation = turn;
        return l;
    }

    static Bounds BoundsOf(GameObject model)
    {
        var rs = model.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Save(List<Texture2D> tiles, int columns, string file)
    {
        int w = tiles[0].width, h = tiles[0].height, rows = (tiles.Count + columns - 1) / columns;
        var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGBA32, false);
        sheet.SetPixels32(Enumerable.Repeat((Color32)Background, sheet.width * sheet.height).ToArray());
        for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i % columns * w, (rows - 1 - i / columns) * h, w, h, tiles[i].GetPixels());
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, file), sheet.EncodeToJPG(90));
        Object.Destroy(sheet);
        foreach (var t in tiles) Object.Destroy(t);
    }

    Texture2D Shot(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 100;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var big = new RenderTexture(width * Supersample, height * Supersample, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        var request = new RenderPipeline.StandardRequest { destination = big };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = big; cam.Render(); }
        var rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(big, rt);
        big.Release();
        Object.Destroy(big);
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}

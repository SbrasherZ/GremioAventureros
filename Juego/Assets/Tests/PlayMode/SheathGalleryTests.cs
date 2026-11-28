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

// For review by eye, docs/galeria/armas/enfundado.jpg: every weapon family put away on a woman and a man (from behind and from
// the side it hangs on), the same on a woman with the largest bust and on both in the plate kit, and six moments of drawing a
// sword and two daggers. Fails on a blank or magenta shot, on a weapon that is not where its state says, and on a sheathed
// weapon or fitting sunk into the body or the armour.
public class SheathGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "enfundado"));
    static readonly string SheetFile = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "armas", "enfundado.jpg"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.2f, 0.21f, 0.24f);
    const int TileW = 300, TileH = 440, Columns = 8;
    const int SunkAllowed = 12;      // body or armour vertices inside a sheathed weapon's box before it counts as sunk in
    const float SunkMargin = 0.006f; // m the box is shrunk by: touching is not sinking
    readonly List<string> problems = new List<string>();

    static Weapon Find(WeaponFamily family, Func<Weapon, bool> ok)
    {
        for (int seed = 1; seed < 5000; seed++)
        {
            var w = WeaponGenerator.Generate(family, seed * 7919, null, Rarity.Rare);
            if (ok(w)) return w;
        }
        throw new InvalidOperationException($"no {family} found");
    }

    static bool One(Weapon w) => w.Hands == Handedness.OneHanded;

    static (string name, Weapon main, Weapon off)[] Loadouts() => new[]
    {
        ("espada_escudo", Find(WeaponFamily.Sword, w => w.Type == WeaponType.Sword), Find(WeaponFamily.Shield, w => w.Type == WeaponType.Shield)),
        ("katana", Find(WeaponFamily.Katana, w => true), null),
        ("estoque", Find(WeaponFamily.Rapier, w => true), null),
        ("dos_dagas", Find(WeaponFamily.Dagger, w => true), Find(WeaponFamily.Dagger, w => w.Curve > 0)),
        ("daga", Find(WeaponFamily.Dagger, w => true), null),
        ("hacha", Find(WeaponFamily.Axe, w => w.Type == WeaponType.Axe), null),
        ("maza", Find(WeaponFamily.Mace, One), null),
        ("varita_orbe", Find(WeaponFamily.Wand, w => true), Find(WeaponFamily.Orb, w => true)),
        ("grimorio_orbe", Find(WeaponFamily.Grimoire, w => true), Find(WeaponFamily.Orb, w => w.HeadShape == 1)),
        ("mandoble", Find(WeaponFamily.Sword, w => w.Type == WeaponType.Greatsword), null),
        ("lanza", Find(WeaponFamily.Spear, w => true), null),
        ("baston", Find(WeaponFamily.Staff, w => true), null),
        ("arco", Find(WeaponFamily.Bow, w => true), null),
        ("ballesta", Find(WeaponFamily.Crossbow, w => true), null),
        ("ballesta_repeticion", Find(WeaponFamily.RepeatingCrossbow, w => true), null),
        ("gran_hacha", Find(WeaponFamily.Axe, w => w.Type == WeaponType.GreatAxe), null),
        ("cetro", Find(WeaponFamily.HolySymbol, w => w.Type == WeaponType.Sceptre), null),
        ("totem", Find(WeaponFamily.DarkFocus, w => w.Type == WeaponType.Totem), null),
    };

    static CharacterLook Look(bool female, int chest) =>
        new CharacterLook { Name = "Prueba", Female = female, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 } } };

    static readonly Color Skin = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.25f, 0.17f, 0.12f), Eyes = new Color(0.3f, 0.45f, 0.7f);

    // An adventurer of the guild (school uniform, or the plate kit for a Knight): weapons put away, as every NPC goes.
    static AdventurerFigure Npc(bool female, bool plate, Weapon main, Weapon off, Vector3 feet, float yaw)
    {
        var a = new Adventurer(female ? "Ana" : "Bruno", Rank.D) { Class = plate ? AdventurerClass.Knight : AdventurerClass.Warrior, Gender = female ? Gender.Female : Gender.Male };
        a.Equip(main, off);
        var go = new GameObject(a.Name);
        go.transform.position = feet + Vector3.up;
        var figure = AdventurerFigure.Create(go.transform, a);
        figure.FaceNow(yaw);
        return figure;
    }

    // A made character (the creator's sliders): the bust at its largest, bare of the kit or in it.
    static AdventurerFigure Made(CharacterLook look, bool plate, Weapon main, Weapon off, Vector3 feet, float yaw)
    {
        var go = new GameObject("Hecha");
        go.transform.position = feet + Vector3.up;
        var figure = AdventurerFigure.CreatePlayer(go.transform, plate ? Attire.Knight : Attire.Worker, look, Skin, Hair, Eyes);
        figure.WearSheathed(main, off);
        figure.FaceNow(yaw);
        return figure;
    }

    [UnityTest, Timeout(900000)]
    public IEnumerator CaptureSheathedWeaponsAndTheDraw()
    {
        problems.Clear();
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Directory.CreateDirectory(Folder);
        var set = StageSet();
        var loadouts = Loadouts();
        var tiles = new List<Texture2D>();

        // Every family, woman then man: from behind, and from the side the main weapon hangs on.
        foreach (var (name, main, off) in loadouts)
            foreach (bool female in new[] { true, false })
            {
                var figure = Npc(female, false, main, off, Stage, 0);
                yield return null;
                Assert.IsTrue(figure.Sheathed, "an adventurer of the guild goes about with the weapon put away");
                CheckStowed(figure, $"{name} {(female ? "mujer" : "hombre")}");
                CheckSunk(figure, $"{name} {(female ? "mujer" : "hombre")}");
                tiles.Add(Back($"{name} back"));
                tiles.Add(Side($"{name} side", Sheath.SpotOf(main) == SheathSpot.Hip));
                Object.Destroy(figure.gameObject);
                yield return null;
            }
        Save(Grid(tiles.Skip(0).Take(72).ToList(), Columns), "1_familias");

        // The largest bust, and the plate kit on both: what clears a uniform must clear these too.
        var hard = new[] { loadouts[0], loadouts[3], loadouts[9], loadouts[5] };
        var bodies = new (string name, Func<Weapon, Weapon, AdventurerFigure> make)[]
        {
            ("busto 100", (m, o) => Made(Look(true, 100), false, m, o, Stage, 0)),
            ("busto 100 placas", (m, o) => Made(Look(true, 100), true, m, o, Stage, 0)),
            ("mujer placas", (m, o) => Npc(true, true, m, o, Stage, 0)),
            ("hombre placas", (m, o) => Npc(false, true, m, o, Stage, 0)),
        };
        foreach (var (bodyName, make) in bodies)
            foreach (var (name, main, off) in hard)
            {
                var figure = make(main, off);
                yield return null;
                CheckStowed(figure, $"{name} {bodyName}");
                CheckSunk(figure, $"{name} {bodyName}");
                tiles.Add(Back($"{name} {bodyName} back"));
                tiles.Add(Side($"{name} {bodyName} side", Sheath.SpotOf(main) == SheathSpot.Hip));
                Object.Destroy(figure.gameObject);
                yield return null;
            }
        Save(Grid(tiles.Skip(72).ToList(), Columns), "2_busto_y_placas");

        // Six moments of the draw: a sword from the left hip (seen from the front left), two daggers from the small of the back
        // with both hands at once (seen from behind).
        float[] moments = { 0.12f, 0.3f, 0.48f, 0.56f, 0.75f, 0.95f };
        var drawTiles = new List<Texture2D>();
        foreach (var (name, main, off, from) in new[] { ("espada", loadouts[0].main, (Weapon)null, new Vector3(-1.9f, 1.25f, 2.4f)), ("dagas", loadouts[3].main, loadouts[3].off, new Vector3(1.3f, 1.3f, -2.7f)) })
        {
            var go = new GameObject("Desenfunda");
            go.transform.position = Stage + Vector3.up;
            var figure = AdventurerFigure.CreatePlayer(go.transform, Attire.Worker, Look(true, 50), Skin, Hair, Eyes);
            figure.ShowBossHands(main, off);
            figure.SetSheathed(true);
            figure.FaceNow(0);
            yield return null;
            foreach (float t in moments)
            {
                figure.SetSheathed(t < Sheath.SwapAt);
                figure.SheathGesture = t;
                figure.FaceNow(0);
                yield return null; // the old models are gone and the bones are set
                figure.FaceNow(0);
                bool inSheath = figure.SheathGrip(0, out var grip, out _) && HeldNear(figure, grip);
                if (inSheath != t < Sheath.SwapAt) problems.Add($"{name} t={t}: the weapon is {(inSheath ? "in the sheath" : "out of it")}");
                if (Mathf.Abs(t - 0.48f) < 0.01f)
                {
                    float miss = Vector3.Distance(figure.FistWorld(0), grip);
                    Debug.Log($"[QA] {name}: hand to grip at the swap {miss * 100f:0.0} cm");
                    if (miss > 0.12f) problems.Add($"{name}: the hand is {miss * 100f:0} cm from the grip when the weapon changes place");
                }
                drawTiles.Add(Shot($"{name} {t}", Stage + from, Stage + new Vector3(0, 1.0f, 0), 30, 400, TileH));
            }
            Object.Destroy(go);
            yield return null;
        }
        var draw = Grid(drawTiles, 6);
        Save(draw, "3_desenfundar", keep: true);

        // One sheet: the families, the hard bodies, the draw.
        var all = Grid(tiles, Columns);
        var sheet = new Texture2D(all.width, all.height + draw.height, TextureFormat.RGBA32, false);
        var fill = Enumerable.Repeat((Color32)Background, sheet.width * sheet.height).ToArray();
        sheet.SetPixels32(fill);
        sheet.SetPixels(0, draw.height, all.width, all.height, all.GetPixels());
        sheet.SetPixels(0, 0, draw.width, draw.height, draw.GetPixels());
        sheet.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(SheetFile));
        File.WriteAllBytes(SheetFile, sheet.EncodeToJPG(88));
        foreach (var t in tiles) Object.Destroy(t);
        Object.Destroy(all);
        Object.Destroy(draw);
        Object.Destroy(sheet);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // A weapon model of the figure lies at the point (its sheath's grip).
    static bool HeldNear(AdventurerFigure figure, Vector3 point)
    {
        foreach (var r in figure.GetComponentsInChildren<MeshRenderer>())
            if (r.enabled && r.transform.parent && r.transform.parent.parent && r.transform.parent.parent.name == "Enfundada" && r.transform.parent.name != "Funda"
                && r.bounds.SqrDistance(point) < 0.03f * 0.03f) return true;
        return false;
    }

    // Put away means on the body: no weapon hangs from a hand.
    void CheckStowed(AdventurerFigure figure, string what)
    {
        var stowed = new HashSet<Transform>();
        foreach (var r in figure.GetComponentsInChildren<MeshRenderer>())
        {
            var root = r.transform.parent;
            if (root && root.parent && root.parent.name == "Enfundada" && root.name != "Funda") stowed.Add(root);
        }
        int want = new[] { figure.HeldMain, figure.HeldOff }.Count(w => w != null && Sheath.SpotOf(w) != SheathSpot.Worn);
        if (stowed.Count != want) problems.Add($"{what}: {stowed.Count} weapons on the body, {want} equipped");
    }

    // Body and armour vertices inside the box of each sheathed weapon and fitting (shrunk by SunkMargin). Hair hangs over the back
    // and is left out.
    void CheckSunk(AdventurerFigure figure, string what)
    {
        // Arms out to the sides: a hanging hand beside a hilt is not a weapon sunk into the body.
        figure.ArmOverride[0] = new Vector3(0, 0, 80);
        figure.ArmOverride[1] = new Vector3(0, 0, -80);
        figure.FaceNow(0);
        try { CountSunk(figure, what); }
        finally
        {
            figure.ArmOverride[0] = figure.ArmOverride[1] = null;
            figure.FaceNow(0);
        }
    }

    void CountSunk(AdventurerFigure figure, string what)
    {
        var boxes = new List<(Transform t, Bounds b, string name)>();
        foreach (var f in figure.GetComponentsInChildren<MeshFilter>())
        {
            var mount = f.transform.parent ? f.transform.parent.parent : null;
            if (!mount || mount.name != "Enfundada" || !f.sharedMesh) continue;
            if (f.transform.parent.name.StartsWith("Escudo")) continue; // a slung shield is hollow toward the back: the back is inside its box by design
            var b = f.sharedMesh.bounds;
            b.Expand(-2 * SunkMargin);
            if (b.size.x <= 0 || b.size.y <= 0 || b.size.z <= 0) continue;
            boxes.Add((f.transform, b, f.transform.parent.name));
        }
        var baked = new Mesh();
        var counts = new Dictionary<string, int>();
        foreach (var smr in figure.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.enabled || !smr.gameObject.activeInHierarchy || !smr.sharedMesh) continue;
            string n = (smr.name + " " + smr.sharedMesh.name).ToLowerInvariant();
            if (n.Contains("hair") || n.Contains("pelo") || n.Contains("sombra")) continue;
            smr.BakeMesh(baked, true);
            var toWorld = smr.transform.localToWorldMatrix;
            var verts = baked.vertices;
            foreach (var (t, b, name) in boxes)
            {
                var toBox = t.worldToLocalMatrix * toWorld;
                int inside = 0;
                for (int k = 0; k < verts.Length; k++) if (b.Contains(toBox.MultiplyPoint3x4(verts[k]))) inside++;
                if (inside == 0) continue;
                string key = $"{name} <- {smr.name}";
                counts[key] = counts.TryGetValue(key, out int c) ? c + inside : inside;
            }
        }
        Object.Destroy(baked);
        foreach (var pair in counts)
        {
            Debug.Log($"[QA] sunk {what}: {pair.Key} {pair.Value}");
            if (pair.Value > SunkAllowed) problems.Add($"{what}: {pair.Value} vertices of {pair.Key}");
        }
    }

    Texture2D Back(string name) => Shot(name, Stage + new Vector3(0.5f, 1.25f, -3.55f), Stage + new Vector3(0, 1.08f, 0), 34, TileW, TileH);
    Texture2D Side(string name, bool left) => Shot(name, Stage + new Vector3(left ? -3.5f : 3.5f, 1.2f, -0.7f), Stage + new Vector3(0, 1.08f, 0), 34, TileW, TileH);

    static List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 8);
        floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.4f, 0.38f);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.7f;
        fill.transform.rotation = Quaternion.Euler(25, 20, 0); // from behind the camera of the back views
        var key = new GameObject("QA key light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 0.8f;
        key.transform.rotation = Quaternion.Euler(40, 150, 0);
        return new List<Object> { floor, fill.gameObject, key.gameObject };
    }

    static Texture2D Grid(List<Texture2D> tiles, int columns)
    {
        int w = tiles[0].width, h = tiles[0].height, rows = (tiles.Count + columns - 1) / columns;
        var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGBA32, false);
        sheet.SetPixels32(Enumerable.Repeat((Color32)Background, sheet.width * sheet.height).ToArray());
        for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i % columns * w, (rows - 1 - i / columns) * h, w, h, tiles[i].GetPixels());
        sheet.Apply();
        return sheet;
    }

    void Save(Texture2D image, string name, bool keep = false)
    {
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), image.EncodeToJPG(90));
        if (!keep) Object.Destroy(image);
    }

    Texture2D Shot(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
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

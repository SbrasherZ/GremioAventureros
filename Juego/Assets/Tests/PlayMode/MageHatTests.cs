using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The mage's hat, the cloth head piece of casters, and its pictures (Logs/screenshots/sombrero_mago; sheets in docs/galeria/personajes/sombrero_mago).
public class MageHatTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "sombrero_mago"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color Skin = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.42f, 0.27f, 0.16f), Eyes = new Color(0.25f, 0.45f, 0.85f);

    static Adventurer Wearer(Gender gender, AdventurerClass cls, Rarity? rarity, int seed = 1)
    {
        var a = new Adventurer("Ana", Rank.D) { Class = cls, Gender = gender };
        if (rarity.HasValue) a.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, rarity.Value, seed);
        a.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, 1);
        return a;
    }

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? new string[0] : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();
    static bool Tucked(AdventurerFigure f) => f.Human.HairRenderer.sharedMesh.name.EndsWith("(tucked)");

    [UnityTest]
    public IEnumerator ACastersClothHeadPieceIsTheHat([Values(Gender.Female, Gender.Male)] Gender gender)
    {
        string sex = gender == Gender.Female ? "_f" : "_m";
        foreach (var rarity in new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic })
        {
            var f = Dress(Wearer(gender, AdventurerClass.Sorcerer, rarity));
            yield return null;
            CollectionAssert.Contains(Worn(f), "sombrero_mago" + sex, $"{rarity}");
            Assert.AreEqual(rarity >= Rarity.Rare, Worn(f).Contains("sombrero_adornos" + sex), $"{rarity} ornaments");
            Assert.AreEqual(rarity >= Rarity.Rare, f.Armour.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name.StartsWith("sombrero_adornos")), $"{rarity} ornaments drawn");
            Assert.IsTrue(Tucked(f), "the hair goes under the hat");
            if (rarity == Rarity.Epic)
            {
                var hair = f.Human.HairRenderer;
                Object.Destroy(f.Armour);
                yield return null;
                yield return null;
                Assert.IsTrue(hair.sharedMesh != null && !Tucked(f), "its own hair back");
                Assert.IsFalse(f.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => HeavyArmour.IsHat(r.name)), "no hat left");
            }
            Object.Destroy(f.gameObject);
            yield return null;
        }
        foreach (var bare in new[] { Wearer(gender, AdventurerClass.Sorcerer, null), Wearer(gender, AdventurerClass.Healer, Rarity.Rare) })
        {
            var f = Dress(bare);
            yield return null;
            Assert.IsFalse(Worn(f).Any(HeavyArmour.IsHat), $"{bare.Class}: no hat");
            Assert.IsFalse(Tucked(f));
            Object.Destroy(f.gameObject);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator TheSecondHatOnTheSameHairIsNotSolvedAgain()
    {
        var a = Wearer(Gender.Female, AdventurerClass.Sorcerer, Rarity.Rare);
        var first = Dress(a);
        yield return null;
        var tucked = first.Human.HairRenderer.sharedMesh.vertices;
        int solved = HeavyArmour.HatTucksSolved;
        float firstMs = first.Armour.HoodTuckMs;
        Object.Destroy(first.gameObject);
        yield return null;
        var second = Dress(a);
        yield return null;
        Assert.AreEqual(solved, HeavyArmour.HatTucksSolved, "kept from the first time");
        CollectionAssert.AreEqual(tucked, second.Human.HairRenderer.sharedMesh.vertices);
        Debug.Log($"Hat hair: {firstMs:0.0} ms first, {second.Armour.HoodTuckMs:0.0} ms again");
        Object.Destroy(second.gameObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator TheBossWearsItInTheArenaOnlyWithThePiece()
    {
        var build = typeof(GuildBootstrap).GetMethod("BuildBossCombatFigure", BindingFlags.NonPublic | BindingFlags.Static);
        foreach (bool worn in new[] { true, false })
        {
            var gear = BossGear.Starter();
            gear.Armour[(int)GearSlot.Head] = worn ? GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Rare, 5) : null;
            var go = new GameObject("Jefa");
            go.transform.position = Stage + Vector3.up;
            var f = (AdventurerFigure)build.Invoke(null, new object[] { go.transform, Look(true, 3), gear, false, null });
            yield return null;
            Assert.AreEqual(worn, Worn(f).Contains("sombrero_mago_f"));
            Assert.AreEqual(worn, Worn(f).Contains("sombrero_adornos_f"));
            Assert.IsNull(HeavyArmour.CivilPieces);
            Object.Destroy(go);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator TheInventoryShowsItAndHidesItWithTheHelmet()
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, Any);
        void Call(string name) => typeof(GuildBootstrap).GetMethod(name, Any, null, System.Type.EmptyTypes, null).Invoke(Game, null);
        Directory.CreateDirectory(Folder);
        Game.Guild.PlayerLook = Look(true, 5);
        Call("SpawnPlayerBody");
        Game.Guild.PlayerGear.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Epic, 3);
        Game.Guild.PlayerGear.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, 3);
        Time.timeScale = 1f;
        Call("OpenInventoryMenu");
        Field("inventoryCivilTab").SetValue(Game, false);
        AdventurerFigure Figure() => (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < 60; i++) yield return null;
        Assert.IsTrue(Figure() && Worn(Figure()).Contains("sombrero_mago_f"), "worn in the preview");
        var rt = (RenderTexture)Field("inventoryPreviewTex").GetValue(Game);
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Folder, "unity_inventario.jpg"), image.EncodeToJPG(88));
        Object.Destroy(image);
        Field("inventoryHideHelmet").SetValue(Game, true);
        // Rebuilt here: the panel does it in OnGUI, which a batch run does not always call.
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < 60; i++) yield return null;
        Debug.Log($"[QA] OnGUI rebuilt it: {!(bool)Field("inventoryPreviewDirty").GetValue(Game)}");
        typeof(GuildBootstrap).GetMethod("InventoryPreviewRebuild", Any).Invoke(Game, new object[] { false });
        yield return null;
        Assert.IsFalse(Worn(Figure()).Any(HeavyArmour.IsHat), "hidden with the helmet: " + string.Join(", ", Worn(Figure())));
    }

    [Test]
    public void SeedsAndRaritiesChangeItsColours()
    {
        var looks = Enumerable.Range(0, 40).Select(s => HeavyArmour.HatLookOf(Rarity.Rare, s)).ToArray();
        Assert.Greater(looks.Select(l => l.Felt).Distinct().Count(), 3);
        Assert.Greater(looks.Select(l => l.Lining).Distinct().Count(), 3);
        Assert.AreEqual(2, looks.Select(l => l.Metal).Distinct().Count(), "silver and old gold");
        Assert.AreEqual(HeavyArmour.HatLookOf(Rarity.Rare, 7).Felt, HeavyArmour.HatLookOf(Rarity.Rare, 7).Felt);
        Assert.AreNotEqual(HeavyArmour.HatLookOf(Rarity.Common, 7).Felt, HeavyArmour.HatLookOf(Rarity.Rare, 7).Felt);
        Assert.AreEqual(1, Enumerable.Range(0, 40).Select(s => HeavyArmour.HatLookOf(Rarity.Epic, s).Felt).Distinct().Count(), "night blue");
    }

    // ---------- Pictures (by eye) ----------

    static CharacterLook Look(bool female, int hairStyle) =>
        new CharacterLook { Name = "Prueba", Female = female, Values = new Dictionary<string, int> { { "chest", 35 }, { "height", 50 }, { "hair_style", hairStyle } } };

    static AdventurerFigure Model(bool female, int hairStyle, Rarity rarity, int seed)
    {
        var go = new GameObject("Modelo");
        go.transform.position = Stage + Vector3.up;
        var civil = AdventurerFigure.SchoolUniform(female, false).Skip(female ? 2 : 1).Concat(new[] { HeavyArmour.RobePiece, HeavyArmour.HatPiece }).ToArray();
        var f = AdventurerFigure.CreatePlayer(go.transform, Attire.Sorcerer, Look(female, hairStyle), Skin, Hair, Eyes, civil);
        f.Armour.DyeHat(GearItem.OfArmour(GearSlot.Head, Armour.Cloth, rarity, seed));
        return f;
    }

    static IEnumerator Run(AdventurerFigure f, int frames, float speed = 0f)
    {
        Time.timeScale = 1;
        for (int i = 0; i < frames; i++)
        {
            f.transform.position += Vector3.forward * (speed * Time.deltaTime);
            f.Tick(Time.deltaTime, speed > 0f ? (Vector3?)null : f.transform.position + Vector3.forward * 3f, false);
            yield return null;
        }
    }

    const float WalkSpeed = 1.4f, RunSpeed = 4.5f;

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureTheHat()
    {
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();
        var notes = new List<string>();
        foreach (bool female in new[] { true, false })
        {
            string sex = female ? "f" : "m";
            for (int style = 1; style <= 12; style++) // every creator hair: the sheet shows five, the notes measure all
            {
                var h = Model(female, style, Rarity.Rare, 4);
                if (h.Human.HairRenderer == null) { Object.Destroy(h.gameObject); continue; }
                notes.Add($"{sex} {style} {h.Human.HairStyle}: {h.Armour.HatCrossings} edges through, {h.Armour.HoodTuckMs:0} ms");
                yield return Run(h, 30);
                float eye = Eye(h);
                Shot($"unity_{sex}_pelo{style}_frente", h, 0, eye, 0.62f);
                Shot($"unity_{sex}_pelo{style}_34", h, -40, eye, 0.62f);
                Shot($"unity_{sex}_pelo{style}_atras", h, 160, eye - 0.05f, 0.75f);
                Object.Destroy(h.gameObject);
                yield return null;
            }
            foreach (int seed in new[] { 4, 7, 14 })
            {
                var v = Model(female, 3, Rarity.Rare, seed);
                yield return Run(v, 30);
                Shot($"unity_{sex}_semilla{seed}", v, -25, Eye(v), 0.62f);
                Object.Destroy(v.gameObject);
                yield return null;
            }
            foreach (var rarity in new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic })
            {
                var v = Model(female, female ? 5 : 2, rarity, 7);
                yield return Run(v, 30);
                Shot($"unity_{sex}_{rarity}", v, -25, Eye(v), 0.62f);
                Shot($"unity_{sex}_{rarity}_cuerpo", v, -25, 0.95f, 2.15f);
                Object.Destroy(v.gameObject);
                yield return null;
            }
            var f = Model(female, female ? 5 : 2, Rarity.Rare, 4);
            yield return Run(f, 60);
            Shot($"unity_{sex}_parado", f, -25, 0.95f, 2.15f);
            Shot($"unity_{sex}_parado_espalda", f, 155, 0.95f, 2.15f);
            f.SetDistant(true);
            yield return Run(f, 20);
            Shot($"unity_{sex}_lejos", f, -25, Eye(f), 0.62f);
            Shot($"unity_{sex}_lejos_atras", f, 155, Eye(f), 0.62f);
            f.SetDistant(false);
            yield return Run(f, 70, WalkSpeed);
            Shot($"unity_{sex}_caminando", f, -50, 0.95f, 2.15f);
            yield return Run(f, 70, RunSpeed);
            Shot($"unity_{sex}_corriendo", f, -60, 0.95f, 2.15f);
            Shot($"unity_{sex}_corriendo_atras", f, 150, Eye(f), 0.75f);
            Object.Destroy(f.gameObject);
            yield return null;
            f = Model(female, female ? 5 : 2, Rarity.Rare, 4);
            yield return Run(f, 60);
            f.Sit();
            yield return Run(f, 180);
            Shot($"unity_{sex}_sentado", f, -40, 0.75f, 1.8f, f.Human.Bone("Hips").position);
            Object.Destroy(f.gameObject);
            yield return null;

            var root = new GameObject("Guardia");
            root.transform.position = Stage + Vector3.up;
            var staff = WeaponGenerator.Generate(WeaponFamily.Staff, 7919, null, Rarity.Rare);
            var guard = AdventurerFigure.CreateFighter(root.transform, Attire.Sorcerer, 1, staff, null, Wearer(female ? Gender.Female : Gender.Male, AdventurerClass.Sorcerer, Rarity.Rare, 9));
            yield return Run(guard, 90);
            Shot($"unity_{sex}_guardia", guard, -25, 0.95f, 2.15f);
            Shot($"unity_{sex}_guardia_cerca", guard, -25, Eye(guard), 0.62f);
            Object.Destroy(root);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
        File.WriteAllLines(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "sombrero_unity.txt")), notes);
    }

    static float Eye(AdventurerFigure f) => f.Human.Bone("Head").position.y - Stage.y + 0.16f;

    // yaw as in the Blender sheets: 0 from the front, negative shows the left side.
    static void Shot(string name, AdventurerFigure f, float yaw, float height, float span, Vector3? at = null)
    {
        const float Distance = 6f;
        var p = at ?? f.transform.position;
        var aim = new Vector3(p.x, Stage.y + height, p.z);
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 2f * Mathf.Atan(span * 0.5f / Distance) * Mathf.Rad2Deg;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        var from = aim + Quaternion.Euler(0, yaw, 0) * Vector3.forward * Distance;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
        int width = span > 1f ? 800 : 1000, tall = span > 1f ? 1200 : 1000;
        var rt = new RenderTexture(width, tall, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
        var image = new Texture2D(width, tall, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, tall), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        rt.Release();
        Object.Destroy(rt);
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), image.EncodeToJPG(88));
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }

    static List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(40, 0.02f, 40);
        floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.4f, 0.38f);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.7f;
        fill.transform.rotation = Quaternion.Euler(25, 20, 0);
        var key = new GameObject("QA key light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 0.8f;
        key.transform.rotation = Quaternion.Euler(40, 150, 0);
        return new List<Object> { floor, fill.gameObject, key.gameObject };
    }
}

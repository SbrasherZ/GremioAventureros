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

// The woman's light leather sets, worn piece by piece by an adventurer, and the pictures of docs/galeria/personajes/cuero_unity.
public class LeatherSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "cuero_unity"));
    static readonly string Report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "cuero_unity.txt"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color Skin = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.42f, 0.27f, 0.16f), Eyes = new Color(0.85f, 0.35f, 0.15f);
    const int W = 900, H = 1600;

    static Adventurer Wearer(Rarity rarity, params GearSlot[] slots)
    {
        var a = new Adventurer("Ana", Rank.D) { Class = AdventurerClass.Thief, Gender = Gender.Female };
        foreach (var slot in slots.Length > 0 ? slots : ArmouryTuning.BuyOrder) a.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Leather, rarity, 1);
        return a;
    }

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? Array.Empty<string>() : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();
    static int Loose<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;

    [UnityTest]
    public IEnumerator ASetGoesOnPieceByPieceAndComesOffCleanly([Values(Rarity.Rare, Rarity.Uncommon)] Rarity rarity)
    {
        string set = rarity == Rarity.Rare ? "zarza" : "halcon";
        var figure = Dress(Wearer(rarity));
        yield return null;
        foreach (string piece in new[] { "pecho", "guantes", "piernas", "botas", "capucha" })
            CollectionAssert.Contains(Worn(figure), $"cuero_{piece}_{set}_f");
        Assert.IsFalse(Worn(figure).Any(n => n.StartsWith("uniforme")), "the set covers the whole uniform");
        Assert.AreEqual(1, figure.Armour.GetComponentsInChildren<Cloth>().Length, "only what hangs from the belt is cloth");
        var human = figure.Human;
        var hair = human.HairRenderer;
        Assert.IsTrue(hair.sharedMesh.name.EndsWith("(tucked)"), "the hair is tucked in the hood");
        Assert.IsTrue(human.SkinRenderer.HasPropertyBlock(), "the hood shades the face");
        Debug.Log($"[QA] {set} hood put on in {figure.Armour.HoodTuckMs:0.0} ms");
        var tucked = hair.sharedMesh;
        var pieces = figure.Armour.Renderers.ToArray();

        Object.Destroy(figure.Armour);
        yield return null;
        yield return null;
        Assert.IsTrue(tucked == null, "the tucked hair is freed");
        Assert.IsTrue(hair.sharedMesh != null && !hair.sharedMesh.name.EndsWith("(tucked)"), "its own hair back");
        Assert.IsFalse(human.SkinRenderer.HasPropertyBlock() || hair.HasPropertyBlock(), "no shade left on the face");
        Assert.IsTrue(pieces.All(p => p == null), "no piece left on the body");
        Object.Destroy(figure.gameObject);
        yield return null;

        // The second time over: nothing piles up.
        var warm = Dress(Wearer(rarity));
        yield return null;
        Object.Destroy(warm.gameObject);
        yield return null;
        yield return null;
        int meshes = Loose<Mesh>(), materials = Loose<Material>();
        var again = Dress(Wearer(rarity));
        yield return null;
        Object.Destroy(again.gameObject);
        yield return null;
        yield return null;
        Assert.LessOrEqual(Loose<Mesh>(), meshes, "loose meshes");
        Assert.LessOrEqual(Loose<Material>(), materials, "loose materials");
    }

    [UnityTest]
    public IEnumerator APieceAloneKeepsTheRestOfTheUniform()
    {
        var gloves = Dress(Wearer(Rarity.Rare, GearSlot.Hands));
        yield return null;
        CollectionAssert.Contains(Worn(gloves), "cuero_guantes_zarza_f");
        Assert.AreEqual(3, Worn(gloves).Count(n => n.StartsWith("uniforme")), "top, skirt and shoes");
        Object.Destroy(gloves.gameObject);

        var common = Dress(Wearer(Rarity.Common));
        yield return null;
        Assert.IsTrue(Worn(common).Any(n => n.Contains("_comun_s")), "Common leather wears the Sendero set since 2026-12-09 (3e51985c)");
        Object.Destroy(common.gameObject);

        var man = Wearer(Rarity.Uncommon);
        man.Gender = Gender.Male;
        var him = Dress(man);
        yield return null;
        Assert.IsTrue(Worn(him).Any(n => n.StartsWith("cuero_pecho_halcon_s")), "a man wears his own falcon since 2026-12-09 (LeatherManSetTests)");
        Object.Destroy(him.gameObject);
        yield return null;
    }

    // ---------- Pictures (by eye) ----------

    readonly List<string> notes = new List<string>();

    static string[] Pieces(string set) => new[] { "pecho", "piernas", "botas", "guantes", "capucha" }.Select(p => $"cuero_{p}_{set}").ToArray();

    static AdventurerFigure Model(string[] civil, int chest, int hairStyle = 3, params (string key, int value)[] more)
    {
        var look = new CharacterLook { Name = "Prueba", Female = true, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 }, { "hair_style", hairStyle } } };
        foreach (var (key, value) in more) look.Set(key, value);
        var go = new GameObject("Modelo");
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.CreatePlayer(go.transform, Attire.Thief, look, Skin, Hair, Eyes, civil);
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

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureTheSets()
    {
        notes.Clear();
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();
        foreach (string name in new[] { "zarza", "halcon" })
        {
            var f = Model(Pieces(name), 35);
            notes.Add($"{name}: hood put on in {f.Armour.HoodTuckMs:0.0} ms, triangles {f.Armour.Renderers.Sum(r => r.sharedMesh.triangles.Length / 3)}, cloth particles {f.Armour.GetComponentsInChildren<Cloth>().Sum(c => c.vertices.Length)}");
            yield return Run(f, 60);
            Body(f, name + "_frente", 0);
            Body(f, name + "_34", -35);
            Body(f, name + "_perfil", -90);
            Body(f, name + "_espalda", 180);
            Close(f, name + "_cara", -12, 1.53f, 0.42f);
            Close(f, name + "_hombros", -25, 1.35f, 0.55f);
            Close(f, name + "_cadera", -30, 0.92f, 0.60f);
            Close(f, name + "_espalda_cerca", 165, 1.25f, 0.65f);
            // At 13 m, the full pieces and the far ones: the same view enlarged, skin must not come through.
            Far(f, name + "_13m_cerca");
            f.SetDistant(true);
            yield return Run(f, 60);
            Far(f, name + "_13m_lejos");
            f.SetDistant(false);
            yield return Run(f, 90, AdventurerRunSpeed);
            Body(f, name + "_corriendo", -60, f.transform.position - Vector3.up);
            Body(f, name + "_corriendo_atras", 150, f.transform.position - Vector3.up);
            f.transform.position = Stage + Vector3.up;
            f.Sit();
            yield return Run(f, 180);
            var seat = f.Human.Bone("Hips").position;
            Body(f, name + "_sentada", -40, new Vector3(seat.x, Stage.y - 0.35f, seat.z));
            Object.Destroy(f.gameObject);
            yield return null;

            var rarity = name == "zarza" ? Rarity.Rare : Rarity.Uncommon;
            var root = new GameObject("Guardia");
            root.transform.position = Stage + Vector3.up;
            var weapon = WeaponGenerator.Generate(WeaponFamily.Sword, 7919, null, Rarity.Rare);
            var guard = AdventurerFigure.CreateFighter(root.transform, Attire.Warrior, 1, weapon, null, Wearer(rarity));
            yield return Run(guard, 90);
            Body(guard, name + "_guardia", -25);
            Body(guard, name + "_guardia_atras", 150);
            Object.Destroy(root);
            yield return null;

            foreach (int chest in new[] { 70, 100 })
            {
                var b = Model(Pieces(name), chest);
                yield return Run(b, 60);
                Body(b, $"{name}_busto{chest}", -35);
                Close(b, $"{name}_busto{chest}_frente", 0, 1.22f, 0.62f);
                Close(b, $"{name}_busto{chest}_perfil", -90, 1.22f, 0.62f);
                Object.Destroy(b.gameObject);
                yield return null;
            }
            var wide = Model(Pieces(name), 60, 3, ("hips", 100), ("shoulders", 100), ("arm_thickness", 100), ("glutes", 100), ("thighs", 100));
            yield return Run(wide, 60);
            Body(wide, name + "_cadera_musculo", -35);
            Body(wide, name + "_cadera_musculo_espalda", 180);
            Object.Destroy(wide.gameObject);
            yield return null;

            foreach (int style in new[] { 5, 8, 10, 2, 6, 9 })
            {
                var h = Model(Pieces(name), 35, style);
                if (h.Human.HairRenderer == null) { Object.Destroy(h.gameObject); continue; }
                notes.Add($"{name} hair {style} {h.Human.HairStyle}: {h.Human.HairRenderer.sharedMesh.vertexCount} vertices, {h.Armour.HoodTuckMs:0.0} ms");
                yield return Run(h, 40);
                Close(h, $"{name}_pelo{style}_frente", 0, 1.48f, 0.55f);
                Close(h, $"{name}_pelo{style}_34", -35, 1.48f, 0.55f);
                Close(h, $"{name}_pelo{style}_atras", 160, 1.42f, 0.65f);
                Object.Destroy(h.gameObject);
                yield return null;
            }
        }

        // Mixed with the uniform, as an adventurer who has bought a piece or two goes.
        foreach (var (label, slots) in new[] { ("pecho", new[] { GearSlot.Chest }), ("capucha_guantes", new[] { GearSlot.Head, GearSlot.Hands }), ("piernas_botas", new[] { GearSlot.Legs, GearSlot.Feet }) })
            foreach (var rarity in new[] { Rarity.Rare, Rarity.Uncommon })
            {
                var m = Dress(Wearer(rarity, slots));
                yield return Run(m, 60);
                Body(m, $"mezcla_{label}_{rarity}", -30);
                Body(m, $"mezcla_{label}_{rarity}_espalda", 155);
                Object.Destroy(m.gameObject);
                yield return null;
            }

        // First person, looking down.
        foreach (string name in new[] { "zarza", "halcon" })
        {
            var f = Model(Pieces(name), 35);
            var player = new GameObject("Jugadora").transform;
            player.position = Stage + Vector3.up;
            f.transform.SetParent(player, true);
            var camGo = new GameObject("QA eye");
            var cam = camGo.AddComponent<Camera>();
            camGo.transform.SetParent(player, false);
            var body = FirstPersonBody.Create(f, camGo.transform, player);
            camGo.transform.localPosition = new Vector3(0, body.EyeHeightAboveFeet - 1f, 0);
            foreach (int pitch in new[] { 45, 70 })
            {
                camGo.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                for (int i = 0; i < 20; i++) yield return null;
                body.Refresh();
                cam.fieldOfView = 70;
                Save(Render(cam, 1280, 800), $"{name}_primera_persona_{pitch}");
            }
            Object.Destroy(player.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
        File.WriteAllLines(Report, notes);
    }

    const float AdventurerRunSpeed = 4.5f;

    void Body(AdventurerFigure f, string name, float yaw, Vector3? at = null) => Shot(name, at ?? f.transform.position - Vector3.up, yaw, 0.84f, 1.95f, W, H);
    void Close(AdventurerFigure f, string name, float yaw, float height, float span) => Shot(name, f.transform.position - Vector3.up, yaw, height, span, 1200, 1200);
    void Far(AdventurerFigure f, string name) => Shot(name, f.transform.position - Vector3.up, -25, 0.84f, 1.95f, W, H, 13f);

    // yaw as in the Blender sheets: 0 from the front, negative shows her left side.
    void Shot(string name, Vector3 floor, float yaw, float height, float span, int width, int tall, float distance = 6f)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 2f * Mathf.Atan(span * 0.5f / distance) * Mathf.Rad2Deg;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        var aim = floor + Vector3.up * height;
        var from = aim + Quaternion.Euler(0, yaw, 0) * Vector3.forward * distance;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
        Save(Render(cam, width, tall), name);
        Object.Destroy(cam.gameObject);
    }

    static Texture2D Render(Camera cam, int width, int height)
    {
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        rt.Release();
        Object.Destroy(rt);
        return image;
    }

    static void Save(Texture2D image, string name)
    {
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), image.EncodeToJPG(90));
        Object.Destroy(image);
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

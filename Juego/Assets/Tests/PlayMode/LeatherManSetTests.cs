using System;
using System.Collections;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The man's Uncommon leather set "del Halcon de Alba" (cuero_halcon_m.py): every piece in eight cuts by seed; Rare and up wear it
// until his own exist. Logic: which pieces are chosen for whom. Capture: seeds 0, 1 and 2 (thigh pad, feather tail on Cloth, hip
// flaps), front and back, in docs/galeria/personajes/cuero_hombre/unity_*.jpg.
public class LeatherManSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "cuero_hombre"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    static readonly string[] SlotNames = { "cuero_pecho_halcon_s", "cuero_guantes_halcon_s", "cuero_piernas_halcon_s", "cuero_botas_halcon_s" };
    const int W = 900, H = 1600;
    const float ShotHeight = 0.9f, ShotSpan = 2.05f, ShotDistance = 6f; // m: the man is 1.80 m tall
    const int SettleFrames = 45;
    static readonly int[] CaptureSeeds = { 0, 1, 2 };
    const int TailSeed = 1; // LOOKS[1]: the feather tail, on a Cloth

    static GearItem Item(GearSlot slot, Rarity rarity, int seed = 0) => GearItem.OfArmour(slot, Armour.Leather, rarity, seed);

    static Adventurer Wearer(Rarity rarity, int seed = 0, Gender gender = Gender.Male)
    {
        var a = new Adventurer("Bruno", Rank.D) { Class = AdventurerClass.Thief, Gender = gender };
        foreach (var slot in Slots) a.Armour[(int)slot] = Item(slot, rarity, seed);
        return a;
    }

    // ---------- Logic ----------

    [Test]
    public void ManWearsTheFalconFromUncommonUp()
    {
        for (int seed = 0; seed < 2 * HeavyArmour.LeatherManVariantCount; seed++)
            for (int i = 0; i < Slots.Length; i++)
                Assert.AreEqual(SlotNames[i] + seed % HeavyArmour.LeatherManVariantCount, HeavyArmour.LeatherPiece(Item(Slots[i], Rarity.Uncommon, seed), false), $"Uncommon {Slots[i]} seed {seed}");
        Assert.IsNull(HeavyArmour.LeatherPiece(Item(GearSlot.Head, Rarity.Uncommon), false), "Uncommon: no hood for him");
        Assert.AreEqual(AdventurerFigure.ArmourModel.LeatherFalcon, AdventurerFigure.ModelOf(Item(GearSlot.Chest, Rarity.Uncommon), false), "Uncommon model");
        foreach (var rarity in new[] { Rarity.Rare, Rarity.Epic, Rarity.Legendary })
        {
            for (int seed = 0; seed < 2 * HeavyArmour.LeatherManVariantCount; seed++)
                for (int i = 0; i < Slots.Length; i++)
                    Assert.AreEqual(SlotNames[i].Replace("halcon_s", "zarza_s") + seed % HeavyArmour.LeatherManVariantCount, HeavyArmour.LeatherPiece(Item(Slots[i], rarity, seed), false), $"{rarity} {Slots[i]} seed {seed}");
            Assert.IsNull(HeavyArmour.LeatherPiece(Item(GearSlot.Head, rarity), false), $"{rarity}: no hood for him");
            Assert.AreEqual(AdventurerFigure.ArmourModel.LeatherThorn, AdventurerFigure.ModelOf(Item(GearSlot.Chest, rarity), false), $"{rarity} model");
        }
        Assert.AreEqual("cuero_jubon", HeavyArmour.LeatherPiece(Item(GearSlot.Chest, Rarity.Common), false), "his Common set is untouched");
    }

    [Test]
    public void HersIsUntouched()
    {
        Assert.AreEqual("cuero_pecho_halcon", HeavyArmour.LeatherPiece(Item(GearSlot.Chest, Rarity.Uncommon, 3), true));
        Assert.AreEqual("cuero_pecho_zarza", HeavyArmour.LeatherPiece(Item(GearSlot.Chest, Rarity.Rare, 3), true));
        Assert.AreEqual("cuero_capucha_halcon", HeavyArmour.LeatherPiece(Item(GearSlot.Head, Rarity.Uncommon), true));
        Assert.AreEqual(AdventurerFigure.ArmourModel.LeatherThorn, AdventurerFigure.ModelOf(Item(GearSlot.Chest, Rarity.Rare), true));
        Assert.AreEqual(AdventurerFigure.ArmourModel.LeatherFalcon, AdventurerFigure.ModelOf(Item(GearSlot.Chest, Rarity.Uncommon), true));
    }

    // ---------- Capture ----------

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? Array.Empty<string>() : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureTheSet()
    {
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();
        foreach (int seed in CaptureSeeds)
        {
            var f = Dress(Wearer(Rarity.Uncommon, seed));
            for (int i = 0; i < SettleFrames; i++) { f.Tick(Time.deltaTime, f.transform.position + Vector3.forward * 3f, false); yield return null; }

            var worn = Worn(f);
            foreach (var name in SlotNames)
                CollectionAssert.Contains(worn, name + seed + "_m", $"s{seed}");
            Assert.IsFalse(worn.Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"s{seed}: the set covers the uniform");
            Assert.AreEqual(seed == TailSeed, f.Armour.HasCloth, $"s{seed}: only the feather tail hangs on a Cloth");
            Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f, $"s{seed}: stands on the boot soles");
            foreach (var smr in f.Armour.Renderers.Where(r => r && r.name.StartsWith("cuero_", StringComparison.Ordinal)))
                foreach (var m in smr.sharedMaterials)
                    Assert.IsTrue(m != null && m.mainTexture != null, $"s{seed} {smr.name}: material {(m == null ? "null" : m.name)} has its base map");

            Shot(f, $"halcon_s{seed}_frente", 0);
            Shot(f, $"halcon_s{seed}_espalda", 180);
            Object.Destroy(f.gameObject);
            yield return null;
        }
        string zarzaDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "cuero_zarza_m"));
        Directory.CreateDirectory(zarzaDir);
        foreach (int seed in new[] { 0, 1 })
        {
            var f = Dress(Wearer(Rarity.Rare, seed));
            for (int i = 0; i < SettleFrames; i++) { f.Tick(Time.deltaTime, null, false); yield return null; }
            var worn = Worn(f);
            foreach (var name in SlotNames)
                CollectionAssert.Contains(worn, name.Replace("halcon_s", "zarza_s") + seed + "_m", $"zarza s{seed}");
            Assert.AreEqual(seed == TailSeed, f.Armour.HasCloth, $"zarza s{seed}: tail Cloth");
            Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f, $"zarza s{seed}: boot soles");
            Shot(f, $"zarza_s{seed}_frente", 0, zarzaDir);
            Shot(f, $"zarza_s{seed}_espalda", 180, zarzaDir);
            Object.Destroy(f.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    static void Shot(AdventurerFigure f, string name, float yaw, string folder = null)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 2f * Mathf.Atan(ShotSpan * 0.5f / ShotDistance) * Mathf.Rad2Deg;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        var aim = f.transform.position - Vector3.up + Vector3.up * ShotHeight;
        var from = aim + Quaternion.Euler(0, yaw, 0) * Vector3.forward * ShotDistance;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
        var image = new Texture2D(W, H, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(folder ?? Folder, "unity_" + name + ".jpg"), image.EncodeToJPG(90));
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }

    static Object[] StageSet()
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
        return new Object[] { floor, fill.gameObject, key.gameObject };
    }
}

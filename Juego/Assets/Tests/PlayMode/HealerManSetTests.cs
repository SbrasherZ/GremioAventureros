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

// The man Healer's cloth sets: Uncommon "del Peregrino" (peregrino_sanador_m.py) and Rare "de la Custodia" (custodia_sanador_m.py; Epic and up
// wear it too). Logic: which pieces are chosen for whom. Capture: s0 and two more seeds of each set, front and back, in
// docs/galeria/personajes/sanador_hombre/unity_*.jpg.
public class HealerManSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "sanador_hombre"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    const int W = 900, H = 1600;
    const float ShotHeight = 0.9f, ShotSpan = 2.05f, ShotDistance = 6f; // m: the man is 1.80 m tall
    const int SettleFrames = 45;
    static readonly int[] CaptureSeeds = { 0, 3, 6 };

    static GearItem Item(GearSlot slot, Rarity rarity, int seed = 0, Armour weight = Armour.Cloth) => GearItem.OfArmour(slot, weight, rarity, seed);

    static Adventurer Wearer(Rarity rarity, int seed = 0, AdventurerClass cls = AdventurerClass.Healer, Gender gender = Gender.Male)
    {
        var a = new Adventurer("Anselmo", Rank.D) { Class = cls, Gender = gender };
        foreach (var slot in Slots) a.Armour[(int)slot] = Item(slot, rarity, seed);
        return a;
    }

    static string[] Pieces(Rarity rarity, int seed, bool woman, AdventurerClass? cls) =>
        Slots.SelectMany(s => HeavyArmour.WitchPieces(Item(s, rarity, seed), woman, cls)).ToArray();

    // ---------- Logic ----------

    [Test]
    public void ManHealerChoosesPeregrinoInUncommonAndCustodiaFromRare()
    {
        foreach (var (rarity, top, legs, gloves, boots) in new[]
        {
            (Rarity.Uncommon, HeavyArmour.PilgrimTopPrefix, HeavyArmour.PilgrimLegsPrefix, HeavyArmour.PilgrimGloves, HeavyArmour.PilgrimBoots),
            (Rarity.Rare, HeavyArmour.CustodyTopPrefix, HeavyArmour.CustodyLegsPrefix, HeavyArmour.CustodyGloves, HeavyArmour.CustodyBoots),
            (Rarity.Epic, HeavyArmour.CustodyTopPrefix, HeavyArmour.CustodyLegsPrefix, HeavyArmour.CustodyGloves, HeavyArmour.CustodyBoots),
            (Rarity.Legendary, HeavyArmour.CustodyTopPrefix, HeavyArmour.CustodyLegsPrefix, HeavyArmour.CustodyGloves, HeavyArmour.CustodyBoots),
        })
        {
            for (int seed = 0; seed < 2 * HeavyArmour.HealerVariantCount; seed++)
            {
                int k = seed % HeavyArmour.HealerVariantCount;
                CollectionAssert.AreEqual(new[] { top + k }, HeavyArmour.WitchPieces(Item(GearSlot.Chest, rarity, seed), false, AdventurerClass.Healer), $"{rarity} chest seed {seed}");
                CollectionAssert.AreEqual(new[] { legs + k }, HeavyArmour.WitchPieces(Item(GearSlot.Legs, rarity, seed), false, AdventurerClass.Healer), $"{rarity} legs seed {seed}");
            }
            CollectionAssert.AreEqual(new[] { gloves }, HeavyArmour.WitchPieces(Item(GearSlot.Hands, rarity), false, AdventurerClass.Healer), $"{rarity} gloves");
            CollectionAssert.AreEqual(new[] { boots }, HeavyArmour.WitchPieces(Item(GearSlot.Feet, rarity), false, AdventurerClass.Healer), $"{rarity} boots");
            Assert.AreEqual(0, HeavyArmour.WitchPieces(Item(GearSlot.Head, rarity), false, AdventurerClass.Healer).Length, $"{rarity} head: no piece yet");
            Assert.IsTrue(Pieces(rarity, 0, false, AdventurerClass.Healer).All(HeavyArmour.IsHealer), $"{rarity}: all pieces are healer pieces");
        }
    }

    [Test]
    public void CommonStaysAndWomanAndOtherClassesAndOtherWeightsGetNone()
    {
        Assert.AreEqual(0, Pieces(Rarity.Common, 0, false, AdventurerClass.Healer).Length, "man Healer Common keeps tunica_maga");
        foreach (var rarity in new[] { Rarity.Uncommon, Rarity.Rare, Rarity.Epic })
        {
            Assert.IsFalse(Pieces(rarity, 0, true, AdventurerClass.Healer).Any(HeavyArmour.IsHealer), $"{rarity}: a woman Healer wears none of his sets");
            foreach (var cls in new[] { AdventurerClass.Sorcerer, AdventurerClass.Marksman, AdventurerClass.Brawler, AdventurerClass.Warrior })
                Assert.IsFalse(Pieces(rarity, 0, false, cls).Any(HeavyArmour.IsHealer), $"{rarity}: a man {cls} wears none of his sets");
            Assert.IsFalse(Pieces(rarity, 0, false, null).Any(HeavyArmour.IsHealer), $"{rarity}: no class, none");
            foreach (var weight in new[] { Armour.Leather, Armour.Mail, Armour.Plate })
                Assert.AreEqual(0, Slots.SelectMany(s => HeavyArmour.WitchPieces(Item(s, rarity, 0, weight), false, AdventurerClass.Healer)).Count(), $"{rarity} {weight}: none");
        }
        // The woman's Rare witch set is untouched, and the model reported for the man's pieces is the Witch cloth model.
        Assert.AreEqual(HeavyArmour.WitchTopPrefix + 0, HeavyArmour.WitchPieces(Item(GearSlot.Chest, Rarity.Rare), true, AdventurerClass.Sorcerer)[0]);
        Assert.AreEqual(AdventurerFigure.ArmourModel.Witch, AdventurerFigure.ModelOf(Item(GearSlot.Chest, Rarity.Rare), false, AdventurerClass.Healer));
        Assert.AreNotEqual(AdventurerFigure.ArmourModel.Witch, AdventurerFigure.ModelOf(Item(GearSlot.Chest, Rarity.Common), false, AdventurerClass.Healer));
    }

    [Test]
    public void TheNamesAreTheWitchPredicatesToo()
    {
        foreach (var rarity in new[] { Rarity.Uncommon, Rarity.Rare })
        {
            Assert.IsTrue(HeavyArmour.IsWitchTop(HeavyArmour.WitchPieces(Item(GearSlot.Chest, rarity), false, AdventurerClass.Healer)[0]));
            Assert.IsTrue(HeavyArmour.IsWitchLegs(HeavyArmour.WitchPieces(Item(GearSlot.Legs, rarity), false, AdventurerClass.Healer)[0]));
            Assert.IsTrue(HeavyArmour.IsWitchGloves(HeavyArmour.WitchPieces(Item(GearSlot.Hands, rarity), false, AdventurerClass.Healer)[0]));
            Assert.IsTrue(HeavyArmour.IsWitchBoots(HeavyArmour.WitchPieces(Item(GearSlot.Feet, rarity), false, AdventurerClass.Healer)[0]));
        }
        Assert.IsFalse(HeavyArmour.IsHealer(HeavyArmour.WitchTopPrefix + 0), "bruja is not his");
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
    public IEnumerator CaptureBothSets()
    {
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();
        foreach (var (rarity, label, top, legs, gloves, boots) in new[]
        {
            (Rarity.Uncommon, "peregrino", HeavyArmour.PilgrimTopPrefix, HeavyArmour.PilgrimLegsPrefix, HeavyArmour.PilgrimGloves, HeavyArmour.PilgrimBoots),
            (Rarity.Rare, "custodia", HeavyArmour.CustodyTopPrefix, HeavyArmour.CustodyLegsPrefix, HeavyArmour.CustodyGloves, HeavyArmour.CustodyBoots),
        })
        {
            foreach (int seed in CaptureSeeds)
            {
                var f = Dress(Wearer(rarity, seed));
                for (int i = 0; i < SettleFrames; i++) { f.Tick(Time.deltaTime, f.transform.position + Vector3.forward * 3f, false); yield return null; }

                var worn = Worn(f);
                CollectionAssert.Contains(worn, top + seed + "_m", $"{label} s{seed} chest");
                CollectionAssert.Contains(worn, legs + seed + "_m", $"{label} s{seed} legs");
                CollectionAssert.Contains(worn, gloves + "_m", $"{label} s{seed} gloves");
                CollectionAssert.Contains(worn, boots + "_m", $"{label} s{seed} boots");
                Assert.IsFalse(worn.Any(n => n.StartsWith(HeavyArmour.RobePiece, StringComparison.Ordinal)), $"{label} s{seed}: no tunica_maga");
                Assert.IsFalse(worn.Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"{label} s{seed}: the set covers the uniform");
                Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f, $"{label} s{seed}: stands on the boot soles");
                foreach (var smr in f.Armour.Renderers.Where(r => r && HeavyArmour.IsHealer(r.name)))
                    foreach (var m in smr.sharedMaterials)
                        Assert.IsTrue(m != null && m.mainTexture != null, $"{label} s{seed} {smr.name}: material {(m == null ? "null" : m.name)} has its base map");

                Shot(f, $"{label}_s{seed}_frente", 0);
                Shot(f, $"{label}_s{seed}_espalda", 180);
                Object.Destroy(f.gameObject);
                yield return null;
            }
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    static void Shot(AdventurerFigure f, string name, float yaw)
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
        File.WriteAllBytes(Path.Combine(Folder, "unity_" + name + ".jpg"), image.EncodeToJPG(90));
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

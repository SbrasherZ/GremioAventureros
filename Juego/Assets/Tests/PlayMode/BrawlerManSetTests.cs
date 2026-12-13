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

// The man Brawler's cloth set "de la Grulla" (luchador_comun_m.py): jacket and trousers in eight cuts by seed, one pair of wraps and
// sandals, dyed by the seed's palette (CranePaletteOf); every rarity wears it, as hers. Logic: which pieces are chosen for whom.
// Capture: cuts 0, 1 and 2 (the three sash ends) in three palettes, front and back, in docs/galeria/personajes/luchador_hombre/unity_*.jpg.
public class BrawlerManSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "luchador_hombre"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    const int W = 900, H = 1600;
    const float ShotHeight = 0.9f, ShotSpan = 2.05f, ShotDistance = 6f; // m: the man is 1.80 m tall
    const int SettleFrames = 45;
    static readonly int[] CaptureSeeds = { 0, 25, 26 }; // cuts s0, s1, s2 in palettes 0, 2, 1

    static GearItem Item(GearSlot slot, Rarity rarity, int seed = 0, Armour weight = Armour.Cloth) => GearItem.OfArmour(slot, weight, rarity, seed);

    static Adventurer Wearer(Rarity rarity, int seed = 0, AdventurerClass cls = AdventurerClass.Brawler, Gender gender = Gender.Male)
    {
        var a = new Adventurer("Bruno", Rank.D) { Class = cls, Gender = gender };
        foreach (var slot in Slots) a.Armour[(int)slot] = Item(slot, rarity, seed);
        return a;
    }

    // ---------- Logic ----------

    [Test]
    public void ManBrawlerWearsHisGrullaAtEveryRarity()
    {
        foreach (var rarity in new[] { Rarity.Common, Rarity.Uncommon })
        {
            for (int seed = 0; seed < 2 * HeavyArmour.CraneManVariantCount; seed++)
            {
                int k = seed % HeavyArmour.CraneManVariantCount;
                Assert.AreEqual("luchador_pecho_grulla_s" + k, HeavyArmour.CranePiece(Item(GearSlot.Chest, rarity, seed), false, AdventurerClass.Brawler), $"{rarity} chest seed {seed}");
                Assert.AreEqual("luchador_piernas_grulla_s" + k, HeavyArmour.CranePiece(Item(GearSlot.Legs, rarity, seed), false, AdventurerClass.Brawler), $"{rarity} legs seed {seed}");
            }
            Assert.AreEqual("luchador_vendas_grulla", HeavyArmour.CranePiece(Item(GearSlot.Hands, rarity, 5), false, AdventurerClass.Brawler), $"{rarity} wraps");
            Assert.AreEqual("luchador_sandalias_grulla", HeavyArmour.CranePiece(Item(GearSlot.Feet, rarity, 5), false, AdventurerClass.Brawler), $"{rarity} sandals");
            Assert.IsNull(HeavyArmour.CranePiece(Item(GearSlot.Head, rarity), false, AdventurerClass.Brawler), $"{rarity} head: no piece");
            Assert.AreEqual(AdventurerFigure.ArmourModel.Crane, AdventurerFigure.ModelOf(Item(GearSlot.Chest, rarity), false, AdventurerClass.Brawler), $"{rarity}: no mage tunic");
        }
        foreach (var rarity in new[] { Rarity.Rare, Rarity.Epic, Rarity.Legendary })
        {
            int k = HeavyArmour.CraneManVariantOf(2);
            Assert.AreEqual("luchador_pecho_rara_s" + k, HeavyArmour.CranePiece(Item(GearSlot.Chest, rarity, 2), false, AdventurerClass.Brawler), $"{rarity} chest");
            Assert.AreEqual("luchador_vendas_rara", HeavyArmour.CranePiece(Item(GearSlot.Hands, rarity, 2), false, AdventurerClass.Brawler), $"{rarity} wraps");
            Assert.AreEqual("luchador_piernas_rara_s" + k, HeavyArmour.CranePiece(Item(GearSlot.Legs, rarity, 2), false, AdventurerClass.Brawler), $"{rarity} legs");
            Assert.AreEqual("luchador_sandalias_rara", HeavyArmour.CranePiece(Item(GearSlot.Feet, rarity, 2), false, AdventurerClass.Brawler), $"{rarity} sandals");
            Assert.AreEqual(AdventurerFigure.ArmourModel.Crane, AdventurerFigure.ModelOf(Item(GearSlot.Chest, rarity), false, AdventurerClass.Brawler), $"{rarity}: no mage tunic");
        }
        Assert.AreEqual(-1 % HeavyArmour.CraneManVariantCount + HeavyArmour.CraneManVariantCount, HeavyArmour.CraneManVariantOf(-1), "negative seeds wrap");
    }

    [Test]
    public void HersIsUntouchedAndOtherClassesAndWeightsGetNone()
    {
        Assert.AreEqual("luchador_pecho_grulla", HeavyArmour.CranePiece(Item(GearSlot.Chest, Rarity.Uncommon, 3), true, AdventurerClass.Brawler), "hers Uncommon uses Common");
        Assert.AreEqual("luchador_pecho_rara_s3", HeavyArmour.CranePiece(Item(GearSlot.Chest, Rarity.Rare, 3), true, AdventurerClass.Brawler), "hers Rare uses Crimson Crane");
        Assert.AreEqual("luchador_piernas_grulla", HeavyArmour.CranePiece(Item(GearSlot.Legs, Rarity.Common, 3), true, AdventurerClass.Brawler));
        foreach (var cls in new AdventurerClass?[] { AdventurerClass.Healer, AdventurerClass.Sorcerer, AdventurerClass.Warrior, null })
            Assert.IsNull(HeavyArmour.CranePiece(Item(GearSlot.Chest, Rarity.Common), false, cls), $"a man {cls}");
        foreach (var weight in new[] { Armour.Leather, Armour.Mail, Armour.Plate })
            Assert.IsNull(HeavyArmour.CranePiece(Item(GearSlot.Chest, Rarity.Common, 0, weight), false, AdventurerClass.Brawler), $"{weight}");
        Assert.AreEqual(AdventurerFigure.ArmourModel.Robe, AdventurerFigure.ModelOf(Item(GearSlot.Chest, Rarity.Common), false, AdventurerClass.Sorcerer), "a man Sorcerer keeps the tunic");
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
            var f = Dress(Wearer(Rarity.Common, seed));
            for (int i = 0; i < SettleFrames; i++) { f.Tick(Time.deltaTime, f.transform.position + Vector3.forward * 3f, false); yield return null; }

            int k = HeavyArmour.CraneManVariantOf(seed);
            var worn = Worn(f);
            foreach (var name in new[] { $"luchador_pecho_grulla_s{k}_m", $"luchador_piernas_grulla_s{k}_m", $"luchador_piernas_tela_grulla_s{k}_m", "luchador_vendas_grulla_m", "luchador_sandalias_grulla_m" })
                CollectionAssert.Contains(worn, name, $"s{seed}");
            Assert.IsFalse(worn.Any(n => n.StartsWith(HeavyArmour.RobePiece, StringComparison.Ordinal)), $"s{seed}: no tunica_maga");
            Assert.IsFalse(worn.Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"s{seed}: the set covers the uniform");
            Assert.IsTrue(f.Armour.HasCloth, $"s{seed}: the sash ends hang on a Cloth");
            Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f, $"s{seed}: stands on the sandals' soles");
            var jacket = f.Armour.Renderers.Where(r => r && r.name.StartsWith("luchador_pecho_")).SelectMany(r => r.sharedMaterials).First(m => m.name.Contains("lino_chaqueta"));
            Assert.AreNotEqual(Color.white, jacket.GetColor("_BaseColor"), $"s{seed}: the jacket is dyed (palette {HeavyArmour.CranePaletteOf(seed)})");
            foreach (var smr in f.Armour.Renderers.Where(r => r && r.name.StartsWith("luchador_", StringComparison.Ordinal)))
                foreach (var m in smr.sharedMaterials)
                    Assert.IsTrue(m != null && m.mainTexture != null, $"s{seed} {smr.name}: material {(m == null ? "null" : m.name)} has its base map");

            Shot(f, $"grulla_s{k}_frente", 0);
            Shot(f, $"grulla_s{k}_espalda", 180);
            Object.Destroy(f.gameObject);
            yield return null;
        }
        var rare = Dress(Wearer(Rarity.Rare, 0));
        for (int i = 0; i < SettleFrames; i++) { rare.Tick(Time.deltaTime, null, false); yield return null; }
        var rareWorn = Worn(rare);
        foreach (var name in new[] { "luchador_pecho_rara_s0_m", "luchador_piernas_rara_s0_m", "luchador_piernas_tela_rara_s0_m", "luchador_vendas_rara_m", "luchador_sandalias_rara_m" })
            CollectionAssert.Contains(rareWorn, name, "Rare man brawler");
        Assert.IsTrue(rare.Armour.Heel.HasValue && rare.Armour.Heel.Value.hipLift > 0f, "Rare stands on the sandals' soles");
        foreach (var smr in rare.Armour.Renderers.Where(r => r && r.name.StartsWith("luchador_", StringComparison.Ordinal)))
            foreach (var m in smr.sharedMaterials)
                Assert.IsTrue(m != null && m.mainTexture != null, $"Rare {smr.name}: material {(m == null ? "null" : m.name)} has its base map");
        string rareDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "luchador_rara_m"));
        Directory.CreateDirectory(rareDir);
        Shot(rare, "rara_frente", 0, rareDir);
        Shot(rare, "rara_espalda", 180, rareDir);
        Shot(rare, "rara_34", -35, rareDir);
        Object.Destroy(rare.gameObject);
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

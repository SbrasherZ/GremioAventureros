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

// The man Marksman's Uncommon ranger cloth set "del Montaraz" (arquero_poco_m.py): every piece in eight cuts by seed; Rare wears it
// until his own exists. Logic: which pieces are chosen for whom. Capture: seeds 0, 1 and 2 (short mantle, long cloak, no mantle),
// front and back, in docs/galeria/personajes/arquero_hombre_poco/unity_*.jpg.
public class ArcherManUncommonSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "arquero_hombre_poco"));
    static readonly string WomanFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "arquera_montaraz"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    static readonly string[] SlotNames = { "arquero_poco_pecho_s", "arquero_poco_brazales_s", "arquero_poco_piernas_s", "arquero_poco_botas_s" };
    static readonly string[] WomanSlotNames = { "arquera_montaraz_pecho_s", "arquera_montaraz_brazales_s", "arquera_montaraz_piernas_s", "arquera_montaraz_botas_s" };
    const int W = 900, H = 1600;
    const float ShotHeight = 0.9f, ShotSpan = 2.05f, ShotDistance = 6f; // m: the man is 1.80 m tall
    // first seed only: the whole man at 3 m and the chest close up, three-quarter so the light rakes the weave
    const float TellYaw = 35f, TellDistance = 3f, CloseDistance = 0.9f, CloseSpan = 0.75f, CloseHeight = 1.25f;
    const int SettleFrames = 45;
    static readonly int[] CaptureSeeds = { 0, 1, 2 };

    static GearItem Item(GearSlot slot, Rarity rarity, int seed = 0) => GearItem.OfArmour(slot, Armour.Cloth, rarity, seed);

    static Adventurer Wearer(Rarity rarity, int seed = 0, Gender gender = Gender.Male)
    {
        var a = new Adventurer("Bruno", Rank.D) { Class = AdventurerClass.Marksman, Gender = gender };
        foreach (var slot in Slots) a.Armour[(int)slot] = Item(slot, rarity, seed);
        return a;
    }

    // ---------- Logic ----------

    [Test]
    public void ManWearsTheRangerAtUncommonAndRare()
    {
        foreach (var rarity in new[] { Rarity.Uncommon, Rarity.Rare })
        {
            for (int seed = 0; seed < 2 * HeavyArmour.ArcherManUncommonVariantCount; seed++)
                for (int i = 0; i < Slots.Length; i++)
                    CollectionAssert.AreEqual(new[] { SlotNames[i] + seed % HeavyArmour.ArcherManUncommonVariantCount },
                        HeavyArmour.ArcherPieces(Item(Slots[i], rarity, seed), false, AdventurerClass.Marksman), $"{rarity} {Slots[i]} seed {seed}");
            Assert.IsEmpty(HeavyArmour.ArcherPieces(Item(GearSlot.Head, rarity), false, AdventurerClass.Marksman), $"{rarity}: no head piece for him yet");
            Assert.AreEqual(AdventurerFigure.ArmourModel.Archer, AdventurerFigure.ModelOf(Item(GearSlot.Chest, rarity), false, AdventurerClass.Marksman), $"{rarity} model");
        }
        Assert.IsEmpty(HeavyArmour.ArcherPieces(Item(GearSlot.Chest, Rarity.Epic), false, AdventurerClass.Marksman), "Epic and up: not the archer set");
        Assert.IsEmpty(HeavyArmour.ArcherPieces(Item(GearSlot.Chest, Rarity.Uncommon), false, AdventurerClass.Thief), "other classes: not the archer set");
        Assert.IsEmpty(HeavyArmour.ArcherPieces(GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Uncommon, 0), false, AdventurerClass.Marksman), "leather is not cloth");
        StringAssert.StartsWith("arquera_pecho_s", HeavyArmour.ArcherPieces(Item(GearSlot.Chest, Rarity.Common), false, AdventurerClass.Marksman)[0], "his Common set is untouched");
    }

    [Test]
    public void HersIsUntouched()
    {
        StringAssert.StartsWith(HeavyArmour.ArcherUncommonTopPrefix, HeavyArmour.ArcherPieces(Item(GearSlot.Chest, Rarity.Uncommon, 3), true, AdventurerClass.Marksman)[0]);
        Assert.IsFalse(HeavyArmour.IsArcherManUncommon(HeavyArmour.ArcherPieces(Item(GearSlot.Chest, Rarity.Rare, 3), true, AdventurerClass.Marksman)[0]));
    }

    [Test]
    public void WomanWearsMontarazOnOddSeedBlocks()
    {
        for (int s = 0; s < HeavyArmour.ArcherManUncommonVariantCount; s++)
        {
            StringAssert.StartsWith(HeavyArmour.ArcherUncommonTopPrefix, HeavyArmour.ArcherPieces(Item(GearSlot.Chest, Rarity.Uncommon, s), true, AdventurerClass.Marksman)[0]);
            for (int i = 0; i < Slots.Length; i++)
                CollectionAssert.AreEqual(new[] { WomanSlotNames[i] + s },
                    HeavyArmour.ArcherPieces(Item(Slots[i], Rarity.Uncommon, s + HeavyArmour.ArcherManUncommonVariantCount), true, AdventurerClass.Marksman), $"woman {Slots[i]} seed {s + HeavyArmour.ArcherManUncommonVariantCount}");
        }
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
            Assert.IsFalse(worn.Any(n => n.StartsWith(HeavyArmour.RobePiece, StringComparison.Ordinal)), $"s{seed}: no mage tunic under it");
            Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f, $"s{seed}: stands on the boot soles");
            foreach (var smr in f.Armour.Renderers.Where(r => r && r.name.StartsWith(HeavyArmour.ArcherManUncommonPrefix, StringComparison.Ordinal)))
                foreach (var m in smr.sharedMaterials)
                    Assert.IsTrue(m != null && m.mainTexture != null, $"s{seed} {smr.name}: material {(m == null ? "null" : m.name)} has its base map");

            Shot(f, $"montaraz_s{seed}_frente", 0);
            Shot(f, $"montaraz_s{seed}_espalda", 180);
            if (seed == CaptureSeeds[0])
            {
                Shot(f, $"montaraz_s{seed}_3m", TellYaw, TellDistance);
                Shot(f, $"montaraz_s{seed}_cerca", TellYaw, CloseDistance, CloseSpan, CloseHeight);
            }
            Object.Destroy(f.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureWomanMontarazSet()
    {
        Directory.CreateDirectory(WomanFolder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();
        foreach (int k in CaptureSeeds)
        {
            int seed = k + HeavyArmour.ArcherManUncommonVariantCount;
            var f = Dress(Wearer(Rarity.Uncommon, seed, Gender.Female));
            for (int i = 0; i < SettleFrames; i++) { f.Tick(Time.deltaTime, f.transform.position + Vector3.forward * 3f, false); yield return null; }

            var worn = Worn(f);
            foreach (var name in WomanSlotNames)
                CollectionAssert.Contains(worn, name + k + "_f", $"woman s{k}");
            Assert.IsFalse(worn.Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"woman s{k}: the set covers the uniform");
            Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f, $"woman s{k}: stands on the boot soles");
            foreach (var smr in f.Armour.Renderers.Where(r => r && r.name.StartsWith(HeavyArmour.ArcherWomanMontarazPrefix, StringComparison.Ordinal)))
                foreach (var m in smr.sharedMaterials)
                    Assert.IsTrue(m != null && m.mainTexture != null, $"woman s{k} {smr.name}: material {(m == null ? "null" : m.name)} has its base map");

            Shot(f, $"montaraz_s{k}_frente", 0, folder: WomanFolder);
            Shot(f, $"montaraz_s{k}_espalda", 180, folder: WomanFolder);
            if (k == CaptureSeeds[0])
            {
                Shot(f, $"montaraz_s{k}_3m", TellYaw, TellDistance, folder: WomanFolder);
                Shot(f, $"montaraz_s{k}_cerca", TellYaw, CloseDistance, CloseSpan, CloseHeight, folder: WomanFolder);
            }
            Object.Destroy(f.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    static void Shot(AdventurerFigure f, string name, float yaw, float distance = ShotDistance, float span = ShotSpan, float height = ShotHeight, string folder = null)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 2f * Mathf.Atan(span * 0.5f / distance) * Mathf.Rad2Deg;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        var aim = f.transform.position - Vector3.up + Vector3.up * height;
        var from = aim + Quaternion.Euler(0, yaw, 0) * Vector3.forward * distance;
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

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

// The man's Common mail set "del Oso Gris" (malla_oso_m.py): every piece in eight cuts by seed, on a man whose class wears mail
// (Warrior, Knight), at every rarity until his own Uncommon and up exist. Logic: which pieces are chosen for whom. Capture: seeds 0
// (long surcoat, mantle), 6 (baldric) and 7 (sideless surcoat, on a Knight), front and back, in docs/galeria/personajes/malla_hombre/unity_*.jpg.
public class MailManSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "malla_hombre"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    static readonly string[] SlotNames = { HeavyArmour.MailManTop, HeavyArmour.MailManGloves, HeavyArmour.MailManLegs, HeavyArmour.MailManBoots };
    const int W = 900, H = 1600;
    const float ShotHeight = 0.9f, ShotSpan = 2.05f, ShotDistance = 6f; // m: the man is 1.80 m tall
    // first seed only: the whole man at 3 m and the chest close up, three-quarter so the light rakes the weave
    const float TellYaw = 35f, TellDistance = 3f, CloseDistance = 0.9f, CloseSpan = 0.75f, CloseHeight = 1.25f;
    const int SettleFrames = 45;
    static readonly int[] CaptureSeeds = { 0, 6, 7 };

    static GearItem Item(GearSlot slot, Rarity rarity, int seed = 0) => GearItem.OfArmour(slot, Armour.Mail, rarity, seed);

    static Adventurer Wearer(Rarity rarity, int seed = 0, AdventurerClass cls = AdventurerClass.Warrior)
    {
        var a = new Adventurer("Bruno", Rank.D) { Class = cls, Gender = Gender.Male };
        foreach (var slot in Slots) a.Armour[(int)slot] = Item(slot, rarity, seed);
        return a;
    }

    // ---------- Logic ----------

    [Test]
    public void ManInMailWearsTheBearAtEveryRarity()
    {
        foreach (var cls in new[] { AdventurerClass.Warrior, AdventurerClass.Knight })
            foreach (var rarity in new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Legendary })
            {
                for (int seed = -1; seed < 2 * HeavyArmour.MailManVariantCount; seed++)
                    for (int i = 0; i < Slots.Length; i++)
                        CollectionAssert.AreEqual(new[] { SlotNames[i] + HeavyArmour.MailManVariantOf(seed) },
                            HeavyArmour.WarriorPieces(Item(Slots[i], rarity, seed), false, cls), $"{cls} {rarity} {Slots[i]} seed {seed}");
                Assert.IsEmpty(HeavyArmour.WarriorPieces(Item(GearSlot.Head, rarity), false, cls), $"{cls} {rarity}: no coif on the head yet");
                Assert.AreEqual(AdventurerFigure.ArmourModel.Bear, AdventurerFigure.ModelOf(Item(GearSlot.Chest, rarity), false, cls), $"{cls} {rarity} model");
            }
        Assert.AreEqual(7, HeavyArmour.MailManVariantOf(-1), "a negative seed still picks a cut");
    }

    [Test]
    public void OnlyMenWhoWearMailAndHersIsUntouched()
    {
        Assert.IsEmpty(HeavyArmour.WarriorPieces(Item(GearSlot.Chest, Rarity.Common), false, AdventurerClass.Thief), "a thief cannot wear mail");
        Assert.IsEmpty(HeavyArmour.WarriorPieces(Item(GearSlot.Chest, Rarity.Common), false, null), "no class, no set");
        Assert.IsEmpty(HeavyArmour.WarriorPieces(GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Common, 0), false, AdventurerClass.Warrior), "leather is not mail");
        CollectionAssert.AreEqual(new[] { HeavyArmour.WarriorTop, HeavyArmour.WarriorShoulder },
            HeavyArmour.WarriorPieces(Item(GearSlot.Chest, Rarity.Common, 3), true, AdventurerClass.Warrior), "hers (Warrior)");
        CollectionAssert.AreEqual(new[] { HeavyArmour.WarriorTop, HeavyArmour.WarriorShoulder },
            HeavyArmour.WarriorPieces(Item(GearSlot.Chest, Rarity.Common, 3), true, AdventurerClass.Knight), "hers (Knight can wear mail)");
    }

    [Test]
    public void EveryCutLoads()
    {
        for (int k = 0; k < HeavyArmour.MailManVariantCount; k++)
            foreach (var name in SlotNames)
                Assert.IsNotNull(Resources.Load<GameObject>("Armaduras/" + name + k + "_m"), $"Armaduras/{name}{k}_m");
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
            var f = Dress(Wearer(Rarity.Common, seed, seed == 7 ? AdventurerClass.Knight : AdventurerClass.Warrior));
            for (int i = 0; i < SettleFrames; i++) { f.Tick(Time.deltaTime, f.transform.position + Vector3.forward * 3f, false); yield return null; }

            var worn = Worn(f);
            foreach (var name in SlotNames)
                CollectionAssert.Contains(worn, name + seed + "_m", $"s{seed}");
            Assert.IsFalse(worn.Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"s{seed}: the set covers the uniform");
            Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f, $"s{seed}: stands on the boot soles");
            foreach (var smr in f.Armour.Renderers.Where(r => r && r.name.StartsWith("malla_", StringComparison.Ordinal)))
                foreach (var m in smr.sharedMaterials)
                    Assert.IsTrue(m != null && m.mainTexture != null, $"s{seed} {smr.name}: material {(m == null ? "null" : m.name)} has its base map");

            Shot(f, $"oso_s{seed}_frente", 0);
            Shot(f, $"oso_s{seed}_espalda", 180);
            if (seed == CaptureSeeds[0])
            {
                Shot(f, $"oso_s{seed}_3m", TellYaw, TellDistance);
                Shot(f, $"oso_s{seed}_cerca", TellYaw, CloseDistance, CloseSpan, CloseHeight);
            }
            Object.Destroy(f.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    static void Shot(AdventurerFigure f, string name, float yaw, float distance = ShotDistance, float span = ShotSpan, float height = ShotHeight)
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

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

// The woman Marksman's Rare elven archer cloth set (arquera_rara.py): slot wiring, rarity/class rules, 8 seed variants and 5 palettes,
// Cloth on what hangs free, the seed's thread print on the silks, and the skin cover bands.
public class ArcherRareSetTests : GuildSceneFixture
{
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    const int CoverBoxCount = 4;
    const float StageOffsetUp = 1f, PrintColourTolerance = 0.01f, CoverSide = 0.15f;
    const int HalfHoodSeed = 0, LongCapeSeed = 2, ZoneSearchSeeds = 400;
    const string PrintShader = "Gremio/ClothPrint";

    static Adventurer Wearer(Rarity rarity = Rarity.Rare, int seed = 0, AdventurerClass cls = AdventurerClass.Marksman,
        Gender gender = Gender.Female, Armour weight = Armour.Cloth, params GearSlot[] slots)
    {
        var a = new Adventurer("Lyra", Rank.D) { Class = cls, Gender = gender };
        foreach (var slot in slots.Length > 0 ? slots : Slots) a.Armour[(int)slot] = GearItem.OfArmour(slot, weight, rarity, seed);
        return a;
    }

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up * StageOffsetUp;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? Array.Empty<string>() : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();
    static bool AnyRare(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsArcherRare);
    static bool AnyOtherArcher(AdventurerFigure f) => Worn(f).Any(n => HeavyArmour.IsArcher(n) && !HeavyArmour.IsArcherRare(n));
    static bool AnyWitch(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsWitch);
    static bool AnyMage(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsMage);
    static bool HasTunic(AdventurerFigure f) => Worn(f).Any(n => n.StartsWith(HeavyArmour.RobePiece, StringComparison.Ordinal));
    static SkinnedMeshRenderer Top(AdventurerFigure f) => f.Armour.Renderers.First(r => r && HeavyArmour.IsArcherRareTop(r.name));
    static SkinnedMeshRenderer Legs(AdventurerFigure f) => f.Armour.Renderers.First(r => r && HeavyArmour.IsArcherRareLegs(r.name));
    static bool HasCloth(AdventurerFigure f, Func<string, bool> piece) => f.Armour.Renderers.Any(r => r && piece(r.name) && r.GetComponent<Cloth>() != null);

    static bool Covers(AdventurerFigure f, float low, float high, float side)
    {
        var smr = f.Human.SkinRenderer;
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < smr.sharedMaterials.Length; i++)
        {
            if (!smr.sharedMaterials[i].name.Contains("Body")) continue;
            smr.GetPropertyBlock(block, i);
            for (int c = 0; c < CoverBoxCount; c++)
            {
                var box = block.GetVector("_Cover" + c);
                if (box.x <= low && box.y >= high && box.z <= 0f && box.w >= side) return true;
            }
        }
        return false;
    }

    [UnityTest]
    public IEnumerator EachSlotShowsAndComesOffCleanly()
    {
        var all = Dress(Wearer(seed: HalfHoodSeed));
        yield return null;
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherRareTopPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherRareBracers + "_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherRareLegsPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherRareBoots + "_f");
        Assert.IsFalse(AnyOtherArcher(all), "no Common or Uncommon piece mixed in");
        Assert.IsFalse(AnyWitch(all), "the woman Marksman's Rare cloth is not the witch set");
        Assert.IsFalse(AnyMage(all) || HasTunic(all));
        Assert.IsFalse(Worn(all).Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), "the full set covers the uniform");
        foreach (var smr in all.Armour.Renderers.Where(r => r)) Assert.Greater(smr.sharedMesh.triangles.Length, 0, smr.name);

        // What hangs free (libre > 0) is on a Unity Cloth: the s0 half hood and petal skirt; bracers and boots hang nothing.
        Assert.IsTrue(HasCloth(all, HeavyArmour.IsArcherRareLegs), "s0 petal skirt and sash tails hang on a Cloth");
        Assert.IsTrue(HasCloth(all, HeavyArmour.IsArcherRareTop), "s0 half hood hangs on a Cloth");
        Assert.IsFalse(HasCloth(all, HeavyArmour.IsArcherRareBracers), "bracers hang nothing");
        Assert.IsFalse(HasCloth(all, HeavyArmour.IsArcherRareBoots), "boots hang nothing");
        var longCape = Dress(Wearer(seed: LongCapeSeed, slots: GearSlot.Chest));
        yield return null;
        Assert.IsTrue(HasCloth(longCape, HeavyArmour.IsArcherRareTop), "the long open cape (s2) hangs on a Cloth");
        Object.Destroy(longCape.gameObject);
        yield return null;

        // Skin under it: the corset (s0) covers the waist and bust band; the boots cover the shin up to the knee.
        Assert.IsTrue(Covers(all, 0.96f, 1.20f, CoverSide), "corset covers waist and bust skin");
        Assert.IsTrue(Covers(all, 0.14f, 0.58f, CoverSide), "over-the-knee boots cover the skin");

        var pieces = all.Armour.Renderers.ToArray();
        Object.Destroy(all.Armour);
        yield return null;
        yield return null;
        Assert.IsTrue(pieces.All(p => p == null), "no piece left on the body");
        Assert.IsFalse(all.Human.SkinRenderer.HasPropertyBlock(), "the whole skin drawn again");
        Object.Destroy(all.gameObject);
        yield return null;

        // Slot by slot; Head reuses the Common head.
        var slotExpected = new (GearSlot slot, string expected)[]
        {
            (GearSlot.Chest, HeavyArmour.ArcherRareTopPrefix + "0_f"), (GearSlot.Hands, HeavyArmour.ArcherRareBracers + "_f"),
            (GearSlot.Legs, HeavyArmour.ArcherRareLegsPrefix + "0_f"), (GearSlot.Feet, HeavyArmour.ArcherRareBoots + "_f"),
            (GearSlot.Head, HeavyArmour.ArcherHeadPrefix + "0_f"),
        };
        foreach (var (slot, expected) in slotExpected)
        {
            var one = Dress(Wearer(slots: slot));
            yield return null;
            CollectionAssert.AreEquivalent(new[] { expected }, Worn(one).Where(n => HeavyArmour.IsArcher(n) && !n.EndsWith("_fijo", StringComparison.Ordinal)), $"slot {slot}"); // _fijo: the fitted half of a Cloth piece
            Assert.IsFalse(AnyWitch(one) || AnyMage(one) || HasTunic(one), $"slot {slot} adds no other set");
            Object.Destroy(one.gameObject);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator RarityGateAndClassRulesKeepTheRareSetToTheWomanMarksman()
    {
        foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
        {
            var f = Dress(Wearer(r));
            yield return null;
            Assert.AreEqual(r == Rarity.Rare, AnyRare(f), $"Marksman {r}: Rare archer set");
            Assert.AreEqual(r > Rarity.Rare, AnyWitch(f), $"Marksman {r}: witch set");
            Assert.AreEqual(r < Rarity.Rare, AnyOtherArcher(f), $"Marksman {r}: Common or Uncommon archer set");
            Object.Destroy(f.gameObject);
            yield return null;
        }

        var sorcerer = Dress(Wearer(cls: AdventurerClass.Sorcerer));
        var man = Dress(Wearer(gender: Gender.Male));
        var brawler = Dress(Wearer(cls: AdventurerClass.Brawler));
        var leather = Dress(Wearer(weight: Armour.Leather));
        yield return null;
        Assert.IsTrue(AnyWitch(sorcerer) && !AnyRare(sorcerer), "woman Sorcerer keeps the witch set");
        Assert.IsTrue(AnyRare(man), "a man wears his Rare archer set");
        Assert.IsFalse(AnyRare(brawler), "woman Brawler keeps Crane");
        Assert.IsFalse(AnyRare(leather), "leather is not cloth");
        foreach (var f in new[] { sorcerer, man, brawler, leather }) Object.Destroy(f.gameObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator AllEightSeedsLoadAndTheFivePalettesDyeTheSilk()
    {
        for (int k = 0; k < HeavyArmour.ArcherRareVariantCount; k++)
        {
            Assert.IsNotNull(Resources.Load<GameObject>($"Armaduras/{HeavyArmour.ArcherRareTopPrefix}{k}_f"), $"chest s{k} prefab");
            Assert.IsNotNull(Resources.Load<GameObject>($"Armaduras/{HeavyArmour.ArcherRareLegsPrefix}{k}_f"), $"legs s{k} prefab");
            var f = Dress(Wearer(seed: k, slots: new[] { GearSlot.Chest, GearSlot.Legs }));
            yield return null;
            CollectionAssert.Contains(Worn(f), $"{HeavyArmour.ArcherRareTopPrefix}{k}_f");
            CollectionAssert.Contains(Worn(f), $"{HeavyArmour.ArcherRareLegsPrefix}{k}_f");
            Object.Destroy(f.gameObject);
            yield return null;
        }

        var silks = new System.Collections.Generic.HashSet<Color>();
        for (int seed = 0; seed < 5; seed++)
        {
            var f = Dress(Wearer(seed: seed * HeavyArmour.ArcherRareVariantCount, slots: GearSlot.Legs)); // same cut (s0), palette seed % 5
            yield return null;
            var mat = Legs(f).sharedMaterials.First(m => m.name.StartsWith(HeavyArmour.ArcherRareMatSilk, StringComparison.Ordinal));
            silks.Add(mat.GetColor("_BaseColor"));
            Object.Destroy(f.gameObject);
            yield return null;
        }
        Assert.AreEqual(5, silks.Count, "five palettes give five silks");
    }

    // The print goes only where the seed puts it (cape, skirt, gloves); the bodice silk, the sash, the boots and the shorts stay plain.
    [UnityTest]
    public IEnumerator ThePrintGoesOnlyWhereTheSeedPutsItAndNeverOnTheBodice()
    {
        var picked = new System.Collections.Generic.Dictionary<HeavyArmour.PrintZone, int>();
        for (int seed = 0; seed < ZoneSearchSeeds; seed++) picked.TryAdd(HeavyArmour.ArcherRareZones(seed), seed);
        CollectionAssert.AreEquivalent(new[] { HeavyArmour.PrintZone.Cape, HeavyArmour.PrintZone.Skirt, HeavyArmour.PrintZone.Gloves,
            HeavyArmour.PrintZone.Cape | HeavyArmour.PrintZone.Gloves, HeavyArmour.PrintZone.Skirt | HeavyArmour.PrintZone.Gloves }, picked.Keys, "every zone option is reachable");
        Assert.IsTrue(Enumerable.Range(0, ZoneSearchSeeds).All(sd => (HeavyArmour.ArcherRareZones(sd) & HeavyArmour.PrintZone.Cape) == 0 || new[] { 0, 2, 4, 5, 7 }.Contains(sd % 8)), "no cape print where there is no cape");

        foreach (var (zones, seed) in picked)
        {
            var f = Dress(Wearer(seed: seed));
            yield return null;
            uint rgb = ArmourPrints.Thread(seed);
            string motif = ArmourPrints.ElvenMotifs[ArmourPrints.ElvenMotif(seed)];
            int printedSlots = 0;
            foreach (var smr in f.Armour.Renderers.Where(r => r))
            {
                var block = new MaterialPropertyBlock();
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string m = mats[i].name, piece = smr.name;
                    if (m.StartsWith(HeavyArmour.ArcherRareMatShorts, StringComparison.Ordinal)) Assert.AreNotEqual(PrintShader, mats[i].shader.name, "the shorts carry no print");
                    if (mats[i].shader.name != PrintShader) continue;
                    smr.GetPropertyBlock(block, i);
                    bool cape = HeavyArmour.IsArcherRareTop(piece) && m.StartsWith(HeavyArmour.ArcherRareMatCape, StringComparison.Ordinal);
                    bool skirt = HeavyArmour.IsArcherRareLegs(piece) && m.StartsWith(HeavyArmour.ArcherRareMatSilk, StringComparison.Ordinal);
                    bool gloves = HeavyArmour.IsArcherRareBracers(piece) && m.StartsWith(HeavyArmour.ArcherRareMatSilk, StringComparison.Ordinal);
                    bool expected = (cape && (zones & HeavyArmour.PrintZone.Cape) != 0) || (skirt && (zones & HeavyArmour.PrintZone.Skirt) != 0) || (gloves && (zones & HeavyArmour.PrintZone.Gloves) != 0);
                    Assert.AreEqual(expected, block.GetFloat("_PrintStrength") > 0f, $"seed {seed} {zones}: {piece} / {m}");
                    if (HeavyArmour.IsArcherRareTop(piece) && m.StartsWith(HeavyArmour.ArcherRareMatSilk, StringComparison.Ordinal))
                        Assert.AreEqual(0f, block.GetFloat("_PrintStrength"), $"seed {seed}: the bodice silk never prints");
                    if (!expected) continue;
                    printedSlots++;
                    Assert.AreEqual(((rgb >> 16) & 255) / 255f, block.GetColor("_PrintColor").r, PrintColourTolerance, $"seed {seed}: thread colour");
                    StringAssert.Contains(motif, block.GetTexture("_PrintMask").name, $"seed {seed}: an elven motif");
                }
            }
            Assert.Greater(printedSlots, 0, $"seed {seed} {zones}: its zone is printed");
            Object.Destroy(f.gameObject);
            yield return null;
        }
    }

    // ---------- Gallery screenshots ----------
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "arquera_rara"));
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color FloorColor = new Color(0.42f, 0.40f, 0.38f);
    const int ShotW = 900, ShotH = 1600, CloseSize = 1200, JpgQuality = 90, DepthBits = 24, AntiAliasingSamples = 4;
    const int SettleFrames = 60, SeedFrames = 30, MoveFrames = 90;
    const float FloorThickness = 0.02f, FloorSize = 40f, FarClip = 600f, FpsStepScale = 60f, DayNoonHour = 12f;
    const float BodyAimHeight = 0.84f, BodySpan = 1.95f, ShotDistance = 6f, BustShotY = 1.22f, BustShotSpan = 0.62f;
    const float FillIntensity = 0.7f, KeyIntensity = 0.8f, FillPitch = 25f, FillYaw = 20f, KeyPitch = 40f, KeyYaw = 150f;
    const float YawFront = 0f, YawThreeQuarter = -35f, YawBack = 180f, YawWalk = -60f, WalkSpeed = 1.4f, LookAheadDist = 3f;

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureTheSet()
    {
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(DayNoonHour);
        Time.captureDeltaTime = 1f / FpsStepScale;
        var set = StageSet();
        var f = Dress(Wearer());
        yield return Run(f, SettleFrames);
        Body(f, "frente", YawFront);
        Body(f, "34", YawThreeQuarter);
        Body(f, "espalda", YawBack);
        Close(f, "busto_frente", YawFront);
        Close(f, "busto_34", YawThreeQuarter);
        yield return Run(f, MoveFrames, WalkSpeed);
        Body(f, "caminando", YawWalk);
        Object.Destroy(f.gameObject);
        yield return null;
        for (int seed = 0; seed < HeavyArmour.ArcherRareVariantCount; seed++)
        {
            var v = Dress(Wearer(seed: seed));
            yield return Run(v, SeedFrames);
            Body(v, $"semilla_{seed}", YawThreeQuarter);
            Close(v, $"semilla_{seed}_busto", YawFront);
            Object.Destroy(v.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0f;
    }

    static readonly string ManFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "arquero_rara_m"));

    [UnityTest, Timeout(1800000)]
    public IEnumerator ManWearsAllEightRareSeedsAndCaptures()
    {
        for (int k = 0; k < HeavyArmour.ArcherRareVariantCount; k++)
        {
            var f = Dress(Wearer(seed: k, gender: Gender.Male));
            yield return null;
            CollectionAssert.Contains(Worn(f), $"{HeavyArmour.ArcherRareTopPrefix}{k}_m");
            CollectionAssert.Contains(Worn(f), $"{HeavyArmour.ArcherRareBracers}_s{k}_m");
            CollectionAssert.Contains(Worn(f), $"{HeavyArmour.ArcherRareLegsPrefix}{k}_m");
            CollectionAssert.Contains(Worn(f), $"{HeavyArmour.ArcherRareBoots}_s{k}_m");
            Assert.IsFalse(AnyOtherArcher(f), $"man s{k}: no Common or Uncommon piece");
            Object.Destroy(f.gameObject);
            yield return null;
        }

        var silks = new System.Collections.Generic.HashSet<Color>();
        for (int seed = 0; seed < 5; seed++)
        {
            var f = Dress(Wearer(seed: seed * HeavyArmour.ArcherRareVariantCount, gender: Gender.Male, slots: GearSlot.Chest));
            yield return null;
            var mat = Top(f).sharedMaterials.First(m => m.name.StartsWith(HeavyArmour.ArcherRareMatSilk, StringComparison.Ordinal));
            silks.Add(mat.GetColor("_BaseColor"));
            Object.Destroy(f.gameObject);
            yield return null;
        }
        Assert.AreEqual(5, silks.Count, "man: five palettes give five silks");

        Directory.CreateDirectory(ManFolder);
        Game.Guild.DayTime = Guild.TimeAt(DayNoonHour);
        Time.captureDeltaTime = 1f / FpsStepScale;
        var set = StageSet();
        foreach (int seed in new[] { 0, 1 })
        {
            var m = Dress(Wearer(seed: seed, gender: Gender.Male));
            yield return Run(m, SeedFrames);
            Shot($"rara_s{seed}_frente", m.transform.position - Vector3.up * StageOffsetUp, YawFront, BodyAimHeight, BodySpan, ShotW, ShotH, ManFolder);
            Shot($"rara_s{seed}_espalda", m.transform.position - Vector3.up * StageOffsetUp, YawBack, BodyAimHeight, BodySpan, ShotW, ShotH, ManFolder);
            Object.Destroy(m.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0f;
    }

    static IEnumerator Run(AdventurerFigure f, int frames, float speed = 0f)
    {
        Time.timeScale = 1f;
        for (int i = 0; i < frames; i++)
        {
            f.transform.position += Vector3.forward * (speed * Time.deltaTime);
            f.Tick(Time.deltaTime, speed > 0f ? (Vector3?)null : f.transform.position + Vector3.forward * LookAheadDist, false);
            yield return null;
        }
    }

    void Body(AdventurerFigure f, string name, float yaw) => Shot(name, f.transform.position - Vector3.up * StageOffsetUp, yaw, BodyAimHeight, BodySpan, ShotW, ShotH);
    void Close(AdventurerFigure f, string name, float yaw) => Shot(name, f.transform.position - Vector3.up * StageOffsetUp, yaw, BustShotY, BustShotSpan, CloseSize, CloseSize);

    static void Shot(string name, Vector3 floor, float yaw, float height, float span, int width, int tall, string folder = null)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 2f * Mathf.Atan(span * 0.5f / ShotDistance) * Mathf.Rad2Deg;
        cam.farClipPlane = FarClip;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        var aim = floor + Vector3.up * height;
        var from = aim + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * ShotDistance;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
        var rt = new RenderTexture(width, tall, DepthBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = AntiAliasingSamples };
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
        File.WriteAllBytes(Path.Combine(folder ?? Folder, "unity_" + name + ".jpg"), image.EncodeToJPG(JpgQuality));
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }

    static System.Collections.Generic.List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * (FloorThickness * 0.5f);
        floor.transform.localScale = new Vector3(FloorSize, FloorThickness, FloorSize);
        floor.GetComponent<Renderer>().material.color = FloorColor;
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = FillIntensity;
        fill.transform.rotation = Quaternion.Euler(FillPitch, FillYaw, 0f);
        var key = new GameObject("QA key light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = KeyIntensity;
        key.transform.rotation = Quaternion.Euler(KeyPitch, KeyYaw, 0f);
        return new System.Collections.Generic.List<Object> { floor, fill.gameObject, key.gameObject };
    }
}

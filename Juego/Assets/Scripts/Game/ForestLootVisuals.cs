using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// Numbers of the base loot models (ForestLoot) in the forest and meadow outings.
public static class LootVisualTuning
{
    public const float ItemScale = 1.35f;          // small finds are drawn a bit bigger than life so they read in the grass
    public const float GlintHeight = 0.32f, GlintSize = 0.05f, GlintPulseSpeed = 2.4f, GlintMinScale = 0.45f;
    public const float CrateLength = 0.62f, BarrelHeight = 0.72f;
    public const float ChestWidth = 0.72f, ChestDepth = 0.46f, ChestHeight = 0.36f, ChestLidHeight = 0.14f, ChestLidOpenDeg = -105f;
    public const float CoinRadius = 0.05f, CoinThickness = 0.012f, CoinSpread = 0.09f, CoinGlintSize = 0.1f, GlintBobHeight = 0.04f;
    public const int CoinCount = 5;
    public const int Splinters = 7;
    public static readonly Color CoinGold = new Color(1f, 0.78f, 0.12f);
    public const float SplinterSpread = 0.45f;

    public static readonly Color AppleRed = new Color(0.72f, 0.10f, 0.08f), LeafGreen = new Color(0.22f, 0.45f, 0.14f);
    public static readonly Color StemBrown = new Color(0.32f, 0.22f, 0.12f), MushroomCap = new Color(0.62f, 0.30f, 0.16f);
    public static readonly Color MushroomStem = new Color(0.90f, 0.86f, 0.76f), Berry = new Color(0.32f, 0.08f, 0.30f);
    public static readonly Color Carrot = new Color(0.92f, 0.46f, 0.10f), Cabbage = new Color(0.48f, 0.68f, 0.32f);
    public static readonly Color Potato = new Color(0.66f, 0.52f, 0.34f), Gold = new Color(0.95f, 0.76f, 0.30f);
    public static readonly Color Brass = new Color(0.82f, 0.66f, 0.32f), Copper = new Color(0.78f, 0.44f, 0.26f);
    public static readonly Color PolishedStone = new Color(0.48f, 0.56f, 0.62f), Feather = new Color(0.90f, 0.88f, 0.82f);
    public static readonly Color Antler = new Color(0.86f, 0.80f, 0.66f), Herb = new Color(0.30f, 0.52f, 0.20f);
    public static readonly Color HerbFlower = new Color(0.86f, 0.80f, 0.36f), Glint = new Color(1f, 0.93f, 0.62f);
}

// A faint pulse on a small find, so it can be spotted in the grass without a light of its own.
public sealed class LootGlint : MonoBehaviour
{
    float phase;
    void Start() => phase = (transform.position.x * 1.3f + transform.position.z * 0.7f) % 6.28f;
    void Update()
    {
        float s = Mathf.Lerp(LootVisualTuning.GlintMinScale, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * LootVisualTuning.GlintPulseSpeed + phase));
        transform.localScale = Vector3.one * s;
        var p = transform.localPosition;
        p.y = LootVisualTuning.GlintHeight + LootVisualTuning.GlintBobHeight * Mathf.Sin(Time.time * LootVisualTuning.GlintPulseSpeed + phase);
        transform.localPosition = p;
    }
}

// Procedural models of the base loot: small finds, crates, barrels and a chest whose lid opens.
public static class ForestLootVisuals
{
    public const string LidName = "Tapa";

    public static GameObject[] Build(ForestMap map, IReadOnlyList<LootNode> loot, Transform root)
    {
        if (map?.Nav == null || loot == null || loot.Count == 0) return System.Array.Empty<GameObject>();
        var lootRoot = new GameObject("Botin");
        lootRoot.transform.SetParent(root, false);
        var style = FurnitureStyle.FromSeed(map.Seed);
        var visuals = new GameObject[loot.Count];
        for (int i = 0; i < loot.Count; i++)
        {
            var n = loot[i];
            var go = BuildNode(n, unchecked(map.Seed * 151 + i * 409 + n.X * 13 + n.Z * 29), style);
            go.transform.SetParent(lootRoot.transform, false);
            go.transform.position = CellGround(map, n.X, n.Z);
            visuals[i] = go;
        }
        return visuals;
    }

    public static Vector3 CellGround(ForestMap map, int x, int z)
    {
        var (wx, wz) = map.Nav.CellToWorld(x, z);
        return new Vector3(wx, map.Nav.Relief ? Relief.GroundHeight(map.Nav, wx, wz) : 0f, wz);
    }

    // A crate or barrel broken open: a few loose staves on the ground, without collision.
    public static GameObject Splinters(int seed, Vector3 at, FurnitureStyle style)
    {
        var k = new FurnitureKit(seed, style);
        for (int i = 0; i < LootVisualTuning.Splinters; i++)
        {
            float a = k.Range(0f, 360f) * Mathf.Deg2Rad, d = k.Range(0.05f, LootVisualTuning.SplinterSpread);
            var c = new Vector3(Mathf.Cos(a) * d, 0.02f + i * 0.008f, Mathf.Sin(a) * d);
            k.Box(i % 3 == 0 ? style.DarkWood : style.Wood, c, new Vector3(k.Range(0.18f, 0.46f), 0.025f, k.Range(0.04f, 0.09f)),
                new Vector3(k.Range(-8f, 8f), k.Range(0f, 180f), k.Range(-8f, 8f)));
        }
        var go = k.Build("Astillas");
        go.transform.position = at;
        return go;
    }

    // Swings the chest's lid open (instant).
    public static void OpenLid(GameObject chest)
    {
        var lid = chest ? chest.transform.Find(LidName) : null;
        if (lid) lid.localRotation = Quaternion.Euler(LootVisualTuning.ChestLidOpenDeg, 0f, 0f);
    }

    static GameObject BuildNode(LootNode n, int seed, FurnitureStyle style)
    {
        switch (n.Kind)
        {
            case LootNodeKind.Crate: return Container(seed, style, barrel: false);
            case LootNodeKind.Barrel: return Container(seed, style, barrel: true);
            case LootNodeKind.Chest: return Chest(seed, style);
        }
        var k = new FurnitureKit(seed, style);
        string id = n.Contents.Count > 0 ? n.Contents[0].ItemId : null;
        k.Push(Vector3.zero, Quaternion.Euler(0f, k.Range(0f, 360f), 0f), LootVisualTuning.ItemScale);
        Item(k, id, style);
        k.Pop();
        var go = k.Build(id != null ? $"Botin_{id}" : "Botin_monedas");

        var glint = new FurnitureKit(seed + 1, style);
        glint.Ball(Furniture.Glow(id == null ? LootVisualTuning.CoinGold : LootVisualTuning.Glint, 1.6f), Vector3.zero,
            Vector3.one * (id == null ? LootVisualTuning.CoinGlintSize : LootVisualTuning.GlintSize));
        var g = glint.Build("Destello");
        g.transform.SetParent(go.transform, false);
        g.transform.localPosition = Vector3.up * LootVisualTuning.GlintHeight;
        g.AddComponent<LootGlint>();
        return go;
    }

    static void Item(FurnitureKit k, string id, FurnitureStyle style)
    {
        Finish Skin(Color c, Texture2D t, float smooth = 0.3f) => Furniture.Tinted(c, t, 0.2f, smooth);
        Finish MetalOf(Color c) => new Finish(ScannedProps.Metal(c, 0.9f, 0.7f), 1f);
        var leaf = Skin(LootVisualTuning.LeafGreen, Furniture.Burlap);
        var stem = Skin(LootVisualTuning.StemBrown, Furniture.Grain);
        switch (id)
        {
            case ForestLootTuning.AppleId:
                k.Ball(Skin(LootVisualTuning.AppleRed, Furniture.Plaster, 0.55f), new Vector3(0f, 0.045f, 0f), new Vector3(0.09f, 0.085f, 0.09f));
                k.Rod(stem, new Vector3(0f, 0.08f, 0f), new Vector3(0.005f, 0.105f, 0f), 0.005f);
                k.Ball(leaf, new Vector3(0.018f, 0.1f, 0f), new Vector3(0.035f, 0.006f, 0.018f));
                break;
            case ForestLootTuning.MushroomId:
                for (int i = 0; i < 3; i++)
                {
                    var at = new Vector3(k.Range(-0.06f, 0.06f), 0f, k.Range(-0.06f, 0.06f));
                    float h = k.Range(0.04f, 0.08f);
                    k.Rod(Skin(LootVisualTuning.MushroomStem, Furniture.Plaster), at, at + Vector3.up * h, 0.008f);
                    k.Shape(Skin(LootVisualTuning.MushroomCap, Furniture.Plaster, 0.4f),
                        k.Temp(Lathe(new[] { new Vector2(0.035f, 0f), new Vector2(0.03f, 0.015f), new Vector2(0.015f, 0.027f), new Vector2(0f, 0.03f) }, 10)),
                        at + Vector3.up * h);
                }
                break;
            case ForestLootTuning.BerryId:
                k.Rod(stem, Vector3.zero, new Vector3(0.02f, 0.12f, 0f), 0.005f);
                for (int i = 0; i < 7; i++)
                {
                    var at = new Vector3(k.Range(-0.04f, 0.05f), k.Range(0.04f, 0.12f), k.Range(-0.04f, 0.04f));
                    k.Ball(Skin(LootVisualTuning.Berry, Furniture.Plaster, 0.7f), at, Vector3.one * 0.018f);
                }
                for (int i = 0; i < 3; i++)
                    k.Ball(leaf, new Vector3(k.Range(-0.04f, 0.04f), k.Range(0.05f, 0.11f), k.Range(-0.03f, 0.03f)), new Vector3(0.04f, 0.006f, 0.02f));
                break;
            case ForestLootTuning.CarrotId:
                k.Shape(Skin(LootVisualTuning.Carrot, Furniture.Grain, 0.35f),
                    k.Temp(Lathe(new[] { new Vector2(0f, -0.09f), new Vector2(0.012f, -0.05f), new Vector2(0.02f, 0.02f), new Vector2(0f, 0.03f) }, 8)),
                    new Vector3(0f, 0.02f, 0f), new Vector3(90f, 0f, 0f));
                for (int i = -1; i <= 1; i++)
                    k.Rod(leaf, new Vector3(0f, 0.02f, -0.03f), new Vector3(i * 0.02f, 0.05f, -0.09f), 0.004f);
                break;
            case ForestLootTuning.CabbageId:
                k.Ball(Skin(LootVisualTuning.Cabbage, Furniture.Burlap, 0.35f), new Vector3(0f, 0.07f, 0f), new Vector3(0.14f, 0.13f, 0.14f));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    k.Ball(leaf, new Vector3(Mathf.Cos(a) * 0.06f, 0.06f, Mathf.Sin(a) * 0.06f), new Vector3(0.1f, 0.09f, 0.1f));
                }
                break;
            case ForestLootTuning.PotatoId:
                k.Ball(Skin(LootVisualTuning.Potato, Furniture.Dirt, 0.15f), new Vector3(0f, 0.03f, 0f), new Vector3(0.08f, 0.055f, 0.06f));
                k.Ball(Skin(LootVisualTuning.Potato, Furniture.Dirt, 0.15f), new Vector3(0.07f, 0.025f, 0.03f), new Vector3(0.06f, 0.045f, 0.05f));
                break;
            case ForestLootTuning.HerbId:
                for (int b = 0; b < 5; b++)
                {
                    float a = b * Mathf.PI * 2f / 5f;
                    var top = new Vector3(Mathf.Cos(a) * 0.07f, k.Range(0.12f, 0.2f), Mathf.Sin(a) * 0.07f);
                    k.Rod(Skin(LootVisualTuning.Herb, Furniture.Straw), new Vector3(Mathf.Cos(a) * 0.02f, 0f, Mathf.Sin(a) * 0.02f), top, 0.006f);
                    k.Ball(Skin(b % 2 == 0 ? LootVisualTuning.HerbFlower : LootVisualTuning.Herb, Furniture.Burlap), top, new Vector3(0.04f, 0.03f, 0.04f));
                }
                break;
            case "anillo_laton":
                k.Shape(MetalOf(LootVisualTuning.Brass), k.Temp(Ring(0.022f, 0.005f, 16)), new Vector3(0f, 0.006f, 0f), new Vector3(90f, 0f, 0f));
                break;
            case "pulsera_cobre":
                k.Shape(MetalOf(LootVisualTuning.Copper), k.Temp(Ring(0.04f, 0.006f, 18)), new Vector3(0f, 0.007f, 0f), new Vector3(90f, 0f, 0f));
                break;
            case "piedra_pulida":
                k.Ball(Furniture.Tinted(LootVisualTuning.PolishedStone, Furniture.Rock, 0.2f, 0.8f), new Vector3(0f, 0.018f, 0f), new Vector3(0.07f, 0.035f, 0.05f));
                break;
            case "pluma":
                k.Rod(Skin(LootVisualTuning.Feather, Furniture.Plaster), new Vector3(0f, 0.006f, -0.09f), new Vector3(0f, 0.01f, 0.09f), 0.003f);
                k.Ball(Skin(LootVisualTuning.Feather, Furniture.Weave), new Vector3(0f, 0.01f, 0.03f), new Vector3(0.04f, 0.005f, 0.13f));
                break;
            case "asta":
            {
                var bone = Furniture.Tinted(LootVisualTuning.Antler, Furniture.Grain, 0.2f, 0.35f);
                k.Rod(bone, new Vector3(-0.08f, 0.015f, 0f), new Vector3(0.05f, 0.02f, 0.02f), 0.013f);
                k.Rod(bone, new Vector3(0.05f, 0.02f, 0.02f), new Vector3(0.11f, 0.05f, 0.05f), 0.009f);
                k.Rod(bone, new Vector3(-0.01f, 0.02f, 0.005f), new Vector3(0.02f, 0.06f, -0.05f), 0.008f);
                break;
            }
            default: // loose coins
            {
                // Plain bright gold, not a metal: metal in the grass reflects nothing and reads dark.
                var gold = Skin(LootVisualTuning.CoinGold, Furniture.Plaster, 0.6f);
                float r = LootVisualTuning.CoinRadius, t = LootVisualTuning.CoinThickness;
                var coin = k.Temp(Lathe(new[] { new Vector2(0f, 0f), new Vector2(r, 0f), new Vector2(r, t), new Vector2(0f, t) }, 12, flat: true));
                for (int i = 0; i < LootVisualTuning.CoinCount; i++)
                    k.Shape(gold, coin, new Vector3(k.Range(-LootVisualTuning.CoinSpread, LootVisualTuning.CoinSpread), i * t * 1.2f, k.Range(-LootVisualTuning.CoinSpread, LootVisualTuning.CoinSpread)),
                        new Vector3(k.Range(-6f, 6f), 0f, k.Range(-6f, 6f)));
                break;
            }
        }
    }

    static GameObject Container(int seed, FurnitureStyle style, bool barrel)
    {
        var k = new FurnitureKit(seed, style);
        var iron = new Finish(ScannedProps.Metal(new Color(0.32f, 0.31f, 0.30f), 0.7f, 0.4f), 1f);
        string model = barrel ? "wine_barrel_01" : "wooden_crate_02";
        bool scanned = ScannedProps.Has(model);
        float yaw = k.Range(0f, 360f);
        if (!scanned && barrel)
        {
            k.Shape(style.Wood, k.Temp(Lathe(new[] { new Vector2(0.22f, 0f), new Vector2(0.28f, 0.36f), new Vector2(0.22f, 0.72f) }, 12)), Vector3.zero);
            k.Shape(iron, k.Temp(Ring(0.255f, 0.018f, 14)), new Vector3(0f, 0.14f, 0f), new Vector3(90f, 0f, 0f));
            k.Shape(iron, k.Temp(Ring(0.255f, 0.018f, 14)), new Vector3(0f, 0.58f, 0f), new Vector3(90f, 0f, 0f));
        }
        else if (!scanned)
        {
            k.Box(style.Wood, new Vector3(0f, 0.22f, 0f), new Vector3(0.56f, 0.44f, 0.46f), new Vector3(0f, yaw, 0f));
            k.Box(style.DarkWood, new Vector3(0f, 0.22f, 0f), new Vector3(0.58f, 0.06f, 0.48f), new Vector3(0f, yaw, 0f));
        }
        var go = k.Build(barrel ? "Barril" : "Caja");
        if (scanned)
            ScannedProps.Spawn(go.transform, model, Vector3.zero, yaw, barrel ? LootVisualTuning.BarrelHeight : LootVisualTuning.CrateLength,
                barrel ? ScannedProps.Fit.Height : ScannedProps.Fit.Longest);
        return go;
    }

    static GameObject Chest(int seed, FurnitureStyle style)
    {
        float w = LootVisualTuning.ChestWidth, d = LootVisualTuning.ChestDepth, h = LootVisualTuning.ChestHeight, lh = LootVisualTuning.ChestLidHeight;
        var iron = new Finish(ScannedProps.Metal(new Color(0.30f, 0.29f, 0.28f), 0.75f, 0.45f), 1f);
        var brass = new Finish(ScannedProps.Metal(LootVisualTuning.Brass, 0.9f, 0.6f), 1f);

        var body = new FurnitureKit(seed, style);
        body.Box(style.DarkWood, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d));
        foreach (float x in new[] { -w * 0.32f, w * 0.32f })
            body.Box(iron, new Vector3(x, h * 0.5f, 0f), new Vector3(0.04f, h + 0.01f, d + 0.012f));
        body.Box(brass, new Vector3(0f, h - 0.06f, d * 0.5f + 0.008f), new Vector3(0.08f, 0.09f, 0.015f));
        var go = body.Build("Cofre");

        // The lid is its own piece, pivoting on the back top edge.
        var lid = new FurnitureKit(seed + 1, style);
        lid.Box(style.DarkWood, new Vector3(0f, lh * 0.5f, d * 0.5f), new Vector3(w + 0.02f, lh, d + 0.02f));
        foreach (float x in new[] { -w * 0.32f, w * 0.32f })
            lid.Box(iron, new Vector3(x, lh * 0.5f, d * 0.5f), new Vector3(0.045f, lh + 0.012f, d + 0.032f));
        var lidGo = lid.Build(LidName);
        lidGo.transform.SetParent(go.transform, false);
        lidGo.transform.localPosition = new Vector3(0f, h, -d * 0.5f);
        go.transform.rotation = Quaternion.Euler(0f, body.Range(0f, 360f), 0f);
        return go;
    }
}

using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;
using Object = UnityEngine.Object;

/// <summary>
/// Named gameplay, lighting, HUD, and visual constants for playable forest errand outings.
/// </summary>
public static class ForestGameTuning
{
    // Test entry and outing flow
    public const int TestCompanionLevel = 1;
    public const int MaxRollAttempts = 64;
    public const int RollSeedStep = 7919;
    public const float ReturnUnlockSeconds = 10f;
    public const float PickupInteractRange = 2.5f;
    public const float PickupCancelMoveDistance = 0.35f;
    public const float StartBannerSeconds = 4f;
    public const float EnemySpawnSpreadFallbackMid = 1.1f;
    public const float EnemySpawnSpreadFallbackMin = 0.2f;
    public const float EnemyFallbackSearchRadius = 8f;

    // Outdoor day and night lighting
    public const float DaySunIntensity = 1.65f;
    public const float DaySunShadowStrength = 0.7f;
    public const int EntranceLookMetres = 25;
    public const float DaySunPitch = 46f;
    public const float DaySunYaw = -34f;
    public const float DayFogStart = 55f;
    public const float DayFogEnd = 155f;
    public static readonly Color DaySunColor = new Color(1.00f, 0.95f, 0.85f);
    public static readonly Color DaySkyColor = new Color(0.58f, 0.74f, 0.92f);
    public static readonly Color DayFogColor = new Color(0.64f, 0.77f, 0.88f);
    public static readonly Color DayAmbientSky = new Color(0.72f, 0.82f, 0.95f);
    public static readonly Color DayAmbientEquator = new Color(0.68f, 0.72f, 0.62f);
    public static readonly Color DayAmbientGround = new Color(0.42f, 0.45f, 0.32f);

    public const float NightMoonIntensity = 0.26f;
    public const float NightMoonPitch = 38f;
    public const float NightMoonYaw = 142f;
    public const float NightFogDensity = 0.032f;
    public static readonly Color NightMoonColor = new Color(0.45f, 0.58f, 0.88f);
    public static readonly Color NightSkyColor = new Color(0.03f, 0.05f, 0.11f);
    public static readonly Color NightFogColor = new Color(0.03f, 0.05f, 0.10f);
    public static readonly Color NightAmbientColor = new Color(0.06f, 0.09f, 0.16f);

    // HUD and result panel
    public static readonly Color PickupBarColor = new Color(0.32f, 0.72f, 0.38f);
    public static readonly Color ResultCompletedColor = new Color(0.28f, 0.84f, 0.46f);
    public static readonly Color ResultPartialColor = new Color(0.94f, 0.76f, 0.22f);
    public static readonly Color ResultFailedColor = new Color(0.88f, 0.28f, 0.26f);
    public const float ResultPanelWidth = 440f;
    public const float ResultPanelPadding = 22f;
    public const float ResultLineGap = 6f;

    // Ground chunks, margin, banks and water
    public const int ChunkSize = 20;
    public const int GroundTexelsPerCell = 4;
    public const float GroundMarginMetres = 64f;
    public const float GroundSmoothness = 0.08f;
    public const float ShallowBedDepth = 0.20f;
    public const float DeepBedDepth = 0.48f;
    public const float BridgeBedDepth = 0.32f;
    public const float BankEdgeDrop = 0.02f;
    public const float ShallowWaterY = -0.07f;
    public const float DeepWaterY = -0.09f;
    public const float WaterShoreOverlap = 0.14f;
    public const float WaterSmoothness = 0.90f;
    public const float NoiseFreqCoarse = 0.09f;
    public const float NoiseFreqFine = 0.28f;
    public const float FurrowFreq = 6.2f;
    public const float FurrowContrast = 0.11f;
    public const float GroundBlendRadius = 0.38f;

    public static readonly Color GrassColorA = new Color(0.30f, 0.50f, 0.20f);
    public static readonly Color GrassColorB = new Color(0.41f, 0.57f, 0.24f);
    public static readonly Color ThicketColorA = new Color(0.15f, 0.25f, 0.12f);
    public static readonly Color ThicketColorB = new Color(0.22f, 0.33f, 0.16f);
    public static readonly Color WoodsColorA = new Color(0.23f, 0.33f, 0.15f);
    public static readonly Color WoodsColorB = new Color(0.33f, 0.38f, 0.19f);
    public static readonly Color PathColorA = new Color(0.55f, 0.45f, 0.32f);
    public static readonly Color PathColorB = new Color(0.47f, 0.38f, 0.26f);
    public static readonly Color TrailColorA = new Color(0.56f, 0.50f, 0.34f);
    public static readonly Color TrailColorB = new Color(0.46f, 0.44f, 0.28f);
    public static readonly Color FieldColorA = new Color(0.39f, 0.28f, 0.17f);
    public static readonly Color FieldColorB = new Color(0.30f, 0.21f, 0.13f);
    public static readonly Color ShallowBedColor = new Color(0.44f, 0.41f, 0.31f);
    public static readonly Color DeepBedColor = new Color(0.18f, 0.21f, 0.18f);
    public static readonly Color BuildingGroundColor = new Color(0.44f, 0.38f, 0.30f);
    public static readonly Color ShallowWaterColor = new Color(0.24f, 0.56f, 0.64f, 0.72f);
    public static readonly Color DeepWaterColor = new Color(0.10f, 0.28f, 0.44f, 0.88f);

    // Bridge, fence and farm house
    public const float BridgeDeckY = 0.06f;
    public const float BridgePlankThickness = 0.08f;
    public const int BridgePlanksPerCell = 4;
    public const float BridgeRailPostHeight = 0.95f;
    public const float BridgeRailLowY = 0.46f;
    public const float BridgeRailHighY = 0.86f;
    public const float BridgeRailWidth = 0.09f;
    public const float BridgeStringerY = -0.06f;

    public const float FencePostWidth = 0.16f;
    public const float FencePostHeight = 1.05f;
    public const float FenceRailLowY = 0.42f;
    public const float FenceRailHighY = 0.82f;
    public const float FenceRailHeight = 0.09f;
    public const float FenceRailThick = 0.07f;

    public const float HousePlinthHeight = 0.30f;
    public const float HouseWallHeight = 2.55f;
    public const float HouseRoofPitchDeg = 36f;
    public const float HouseRoofOverhang = 0.35f;
    public const float HouseRoofThickness = 0.14f;
    public const float HouseInset = 0.30f;

    // Trees, pines, bushes, rocks and undergrowth (crowns kept <= 100 triangles each)
    public const int TrunkSides = 6;
    public const float TreeBaseRadius = 0.36f;
    public const float TreeMidRadius = 0.24f;
    public const float TreeTopRadius = 0.17f;
    public const float TreeTrunkHeight = 3.2f;
    public const float PineBaseRadius = 0.33f;
    public const float PineMidRadius = 0.22f;
    public const float PineTopRadius = 0.14f;
    public const float PineTrunkHeight = 3.2f;
    public const float OuterTreeBandMetres = 21f;
    public const int OuterTreeSpacingCells = 3;
    public const float PineConeBaseY = 2.4f; // above eye height, so skirts do not wall off the view
    public const float PineTierStepY = 1.15f;
    public const float PineTierHeight = 1.85f;
    public const float PineBaseConeRadius = 1.35f;
    public const float BushRadius = 0.56f;
    public const float BushHeight = 0.95f;
    public const float RockRadius = 0.52f;
    public const float RockHeight = 0.72f;
    public const float UndergrowthRadius = 0.54f;
    public const float UndergrowthHeight = 0.78f;

    public static readonly Color TrunkColor = new Color(0.52f, 0.36f, 0.22f);
    public static readonly Color PineTrunkColor = new Color(0.47f, 0.31f, 0.20f);
    public static readonly Color TreeLeafColorA = new Color(0.24f, 0.49f, 0.18f);
    public static readonly Color TreeLeafColorB = new Color(0.18f, 0.41f, 0.16f);
    public static readonly Color TreeLeafColorC = new Color(0.31f, 0.52f, 0.20f);
    public static readonly Color PineLeafColorA = new Color(0.12f, 0.31f, 0.15f);
    public static readonly Color PineLeafColorB = new Color(0.16f, 0.36f, 0.18f);
    public static readonly Color BushColorA = new Color(0.17f, 0.38f, 0.15f);
    public static readonly Color BushColorB = new Color(0.23f, 0.43f, 0.17f);
    public static readonly Color UndergrowthColor = new Color(0.14f, 0.29f, 0.12f);
    public static readonly Color RockColorA = new Color(0.46f, 0.44f, 0.41f);
    public static readonly Color RockColorB = new Color(0.38f, 0.37f, 0.35f);

    // Pickup markers
    public const float FishRippleShiftTowardWater = 0.58f;
    public static readonly Color HerbStemColor = new Color(0.22f, 0.62f, 0.24f);
    public static readonly Color HerbFlowerColor = new Color(0.94f, 0.84f, 0.30f);
    public static readonly Color CutWoodEndColor = new Color(0.76f, 0.60f, 0.38f);
    public static readonly Color RippleColor = new Color(0.75f, 0.90f, 0.98f);
    public static readonly Color SilverFishColor = new Color(0.74f, 0.82f, 0.88f);
    public static readonly Color GoldenCarpColor = new Color(0.98f, 0.78f, 0.18f);
    public static readonly Color SackClothColor = new Color(0.74f, 0.62f, 0.42f);
    public static readonly Color BundleClothColor = new Color(0.56f, 0.36f, 0.24f);
    public static readonly Color ParcelPaperColor = new Color(0.92f, 0.86f, 0.70f);
    public static readonly Color WaxSealColor = new Color(0.74f, 0.14f, 0.12f);
}

// Frees per-forest dynamically allocated meshes, textures and materials when the forest root is destroyed.
sealed class OwnedForestResources : MonoBehaviour
{
    public readonly List<Object> Assets = new List<Object>();

    void OnDestroy()
    {
        for (int i = 0; i < Assets.Count; i++)
            if (Assets[i]) Destroy(Assets[i]);
        Assets.Clear();
    }
}

/// <summary>
/// Procedural builder for a walkable errand forest: chunked textured ground with banks and outer skirt,
/// shallow and deep water, plank bridges with side rails, farm fences and house, low-poly trees/pines/bushes/rocks,
/// edge undergrowth so blocked cells read visually, and distinct pickup markers.
/// </summary>
public static class ForestVisuals
{
    static readonly (int dx, int dz)[] Dir4 = { (1, 0), (-1, 0), (0, 1), (0, -1) };
    static readonly (int dx, int dz)[] Dir8 = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

    struct Palette
    {
        public FurnitureStyle Style;
        public Material Trunk, PineTrunk, RockA, RockB, Undergrowth;
        public Material[] TreeLeaves, PineLeaves, Bushes;
        public Material Planks, DarkWood, Plaster, Stone, Roof, Window;
        public Material ShallowWater, DeepWater;
    }

    public static GameObject Build(ForestMap map, Errand errand, ErrandRun run, out GameObject[] pickupVisuals)
    {
        Init();
        var root = new GameObject("Bosque");
        var owned = root.AddComponent<OwnedForestResources>();
        var palette = CreatePalette(map.Seed, errand != null && errand.Night, owned);

        BuildGroundAndSkirt(map, root.transform, owned);
        BuildChunkedGeometry(map, palette, root.transform, owned);
        pickupVisuals = BuildPickups(map, run, palette.Style, root.transform);
        return root;
    }

    static Palette CreatePalette(int seed, bool night, OwnedForestResources owned)
    {
        var style = FurnitureStyle.FromSeed(seed);
        Material Mat(Color c, float smooth = 0.12f) => MaterialFor(c, 0f, Color.black, false, null, smooth);
        Material WaterMat(Color c)
        {
            var m = new Material(CombatFx.Transparent(c, Color.black)) { name = "AguaBosque" };
            m.SetFloat("_Smoothness", ForestGameTuning.WaterSmoothness);
            owned.Assets.Add(m);
            return m;
        }

        return new Palette
        {
            Style = style,
            Trunk = MaterialFor(ForestGameTuning.TrunkColor, 0f, Color.black, false, Furniture.Grain, 0.15f),
            PineTrunk = MaterialFor(ForestGameTuning.PineTrunkColor, 0f, Color.black, false, Furniture.Grain, 0.15f),
            RockA = MaterialFor(ForestGameTuning.RockColorA, 0f, Color.black, false, Furniture.Plaster, 0.10f),
            RockB = MaterialFor(ForestGameTuning.RockColorB, 0f, Color.black, false, Furniture.Plaster, 0.10f),
            Undergrowth = Mat(ForestGameTuning.UndergrowthColor, 0.08f),
            TreeLeaves = new[]
            {
                Mat(ForestGameTuning.TreeLeafColorA, 0.10f),
                Mat(ForestGameTuning.TreeLeafColorB, 0.10f),
                Mat(ForestGameTuning.TreeLeafColorC, 0.10f),
            },
            PineLeaves = new[]
            {
                Mat(ForestGameTuning.PineLeafColorA, 0.10f),
                Mat(ForestGameTuning.PineLeafColorB, 0.10f),
            },
            Bushes = new[]
            {
                Mat(ForestGameTuning.BushColorA, 0.10f),
                Mat(ForestGameTuning.BushColorB, 0.10f),
            },
            Planks = style.Planks.Material,
            DarkWood = style.DarkWood.Material,
            Plaster = style.Plaster.Material,
            Stone = style.Stone.Material,
            Roof = style.Roof.Material,
            Window = (night ? Furniture.WindowLit : Furniture.WindowDark).Material,
            ShallowWater = WaterMat(ForestGameTuning.ShallowWaterColor),
            DeepWater = WaterMat(ForestGameTuning.DeepWaterColor),
        };
    }

    // ---------- Ground chunks + outer margin skirt ----------

    static void BuildGroundAndSkirt(ForestMap map, Transform root, OwnedForestResources owned)
    {
        var groundRoot = new GameObject("Suelo");
        groundRoot.transform.SetParent(root, false);

        var nav = map.Nav;
        int w = nav.Width, h = nav.Height;
        int cs = ForestGameTuning.ChunkSize;
        float noiseOx = Hash01(map.Seed, 17) * 500f;
        float noiseOz = Hash01(map.Seed, 53) * 500f;

        for (int cz0 = 0; cz0 < h; cz0 += cs)
        {
            int cz1 = Math.Min(h, cz0 + cs);
            for (int cx0 = 0; cx0 < w; cx0 += cs)
            {
                int cx1 = Math.Min(w, cx0 + cs);
                BuildGroundChunk(map, cx0, cz0, cx1, cz1, noiseOx, noiseOz, groundRoot.transform, owned);
            }
        }

        BuildOuterSkirt(nav, noiseOx, noiseOz, groundRoot.transform, owned);
    }

    static void BuildGroundChunk(ForestMap map, int cx0, int cz0, int cx1, int cz1, float ox, float oz, Transform parent, OwnedForestResources owned)
    {
        var nav = map.Nav;
        int cw = cx1 - cx0, ch = cz1 - cz0;
        int cols = cw + 1, rows = ch + 1;
        int tpc = ForestGameTuning.GroundTexelsPerCell;
        int tw = cw * tpc + 1, th = ch * tpc + 1;

        var mb = new MeshBuilder();
        for (int lz = 0; lz < rows; lz++)
        {
            int gz = cz0 + lz;
            float wz = CornerWorldZ(nav, gz);
            float v = (lz * tpc + 0.5f) / th;
            for (int lx = 0; lx < cols; lx++)
            {
                int gx = cx0 + lx;
                float wx = CornerWorldX(nav, gx);
                float u = (lx * tpc + 0.5f) / tw;
                float y = GroundCornerHeight(map, gx, gz);
                mb.Add(new Vector3(wx, y, wz), new Vector2(u, v));
            }
        }
        for (int lz = 0; lz < ch; lz++)
            for (int lx = 0; lx < cw; lx++)
            {
                int a = lz * cols + lx;
                int b = a + 1;
                int c = a + cols;
                int d = c + 1;
                mb.Quad(a, c, d, b);
            }

        var pixels = new Color32[tw * th];
        for (int pz = 0; pz < th; pz++)
        {
            float fz = cz0 + pz / (float)tpc;
            for (int px = 0; px < tw; px++)
            {
                float fx = cx0 + px / (float)tpc;
                pixels[pz * tw + px] = SampleGroundColor(map, fx, fz, ox, oz);
            }
        }
        var tex = new Texture2D(tw, th, TextureFormat.RGBA32, true)
        {
            name = $"SueloTex_{cx0}_{cz0}",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4,
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        owned.Assets.Add(tex);

        var mat = new Material(MaterialFor(Color.white, 0f, Color.black, false, null, ForestGameTuning.GroundSmoothness))
        {
            name = $"SueloMat_{cx0}_{cz0}",
            mainTexture = tex,
        };
        owned.Assets.Add(mat);

        var mesh = mb.Build($"Suelo_{cx0}_{cz0}", flat: false);
        owned.Assets.Add(mesh);
        AttachMesh($"Suelo_{cx0}_{cz0}", mesh, mat, ShadowCastingMode.Off, parent);
    }

    static void BuildOuterSkirt(CaveMap nav, float ox, float oz, Transform parent, OwnedForestResources owned)
    {
        float xMin = CornerWorldX(nav, 0), xMax = CornerWorldX(nav, nav.Width);
        float zMin = CornerWorldZ(nav, 0), zMax = CornerWorldZ(nav, nav.Height);
        float m = ForestGameTuning.GroundMarginMetres;
        float x0 = xMin - m, x3 = xMax + m, z0 = zMin - m, z3 = zMax + m;

        var mb = new MeshBuilder();
        void AddStrip(float ax, float az, float bx, float bz)
        {
            int i0 = mb.Add(new Vector3(ax, 0f, az), new Vector2(0f, 0f), Vector3.up);
            int i1 = mb.Add(new Vector3(ax, 0f, bz), new Vector2(0f, 1f), Vector3.up);
            int i2 = mb.Add(new Vector3(bx, 0f, bz), new Vector2(1f, 1f), Vector3.up);
            int i3 = mb.Add(new Vector3(bx, 0f, az), new Vector2(1f, 0f), Vector3.up);
            mb.Quad(i0, i1, i2, i3);
        }
        AddStrip(x0, z0, x3, zMin);
        AddStrip(x0, zMax, x3, z3);
        AddStrip(x0, zMin, xMin, zMax);
        AddStrip(xMax, zMin, x3, zMax);

        Color skirtCol = Color.Lerp(ForestGameTuning.ThicketColorA, ForestGameTuning.ThicketColorB,
            0.5f * Mathf.PerlinNoise(ox * 0.1f, oz * 0.1f) + 0.25f);
        var mat = MaterialFor(skirtCol, 0f, Color.black, false, null, ForestGameTuning.GroundSmoothness);
        var mesh = mb.Build("BordeExterior", flat: false);
        owned.Assets.Add(mesh);
        AttachMesh("BordeExterior", mesh, mat, ShadowCastingMode.Off, parent);
    }

    static float GroundCornerHeight(ForestMap map, int gx, int gz)
    {
        int deep = 0, shallow = 0, bridge = 0, land = 0;
        for (int dz = -1; dz <= 0; dz++)
            for (int dx = -1; dx <= 0; dx++)
            {
                var g = map.At(gx + dx, gz + dz);
                if (g == ForestGround.Deep) deep++;
                else if (g == ForestGround.Shallow) shallow++;
                else if (g == ForestGround.Bridge) bridge++;
                else land++;
            }
        if (land > 0)
            return (deep > 0 || shallow > 0) ? -ForestGameTuning.BankEdgeDrop : 0f;
        if (bridge > 0) return -ForestGameTuning.BridgeBedDepth;
        if (deep == 4) return -ForestGameTuning.DeepBedDepth;
        if (deep > 0) return -Mathf.Lerp(ForestGameTuning.ShallowBedDepth, ForestGameTuning.DeepBedDepth, deep / 4f);
        if (shallow > 0) return -ForestGameTuning.ShallowBedDepth;
        return 0f;
    }

    static Color SampleGroundColor(ForestMap map, float fx, float fz, float ox, float oz)
    {
        int cx = Mathf.Clamp(Mathf.FloorToInt(fx), 0, map.Nav.Width - 1);
        int cz = Mathf.Clamp(Mathf.FloorToInt(fz), 0, map.Nav.Height - 1);
        var centreG = map.At(cx, cz);

        float nCoarse = Mathf.PerlinNoise(fx * ForestGameTuning.NoiseFreqCoarse + ox, fz * ForestGameTuning.NoiseFreqCoarse + oz);
        float nFine = Mathf.PerlinNoise(fx * ForestGameTuning.NoiseFreqFine + ox * 1.7f, fz * ForestGameTuning.NoiseFreqFine + oz * 1.3f);
        float noise = nCoarse * 0.65f + nFine * 0.35f;

        Color BaseColor(ForestGround g)
        {
            switch (g)
            {
                case ForestGround.Grass:
                case ForestGround.Fence:
                    return Color.Lerp(ForestGameTuning.GrassColorA, ForestGameTuning.GrassColorB, noise);
                case ForestGround.Thicket:
                    return Color.Lerp(ForestGameTuning.ThicketColorA, ForestGameTuning.ThicketColorB, noise);
                case ForestGround.Woods:
                    return Color.Lerp(ForestGameTuning.WoodsColorA, ForestGameTuning.WoodsColorB, noise);
                case ForestGround.Path:
                    return Color.Lerp(ForestGameTuning.PathColorA, ForestGameTuning.PathColorB, noise);
                case ForestGround.Trail:
                    return Color.Lerp(ForestGameTuning.TrailColorA, ForestGameTuning.TrailColorB, noise);
                case ForestGround.Field:
                {
                    float furrow = 0.5f + 0.5f * Mathf.Sin(fx * ForestGameTuning.FurrowFreq);
                    Color baseSoil = Color.Lerp(ForestGameTuning.FieldColorA, ForestGameTuning.FieldColorB, noise);
                    float shift = (furrow - 0.5f) * 2f * ForestGameTuning.FurrowContrast;
                    return new Color(
                        Mathf.Clamp01(baseSoil.r + shift),
                        Mathf.Clamp01(baseSoil.g + shift * 0.85f),
                        Mathf.Clamp01(baseSoil.b + shift * 0.7f));
                }
                case ForestGround.Shallow:
                    return Color.Lerp(ForestGameTuning.ShallowBedColor, ForestGameTuning.PathColorB, noise * 0.35f);
                case ForestGround.Deep:
                case ForestGround.Bridge:
                    return Color.Lerp(ForestGameTuning.DeepBedColor, ForestGameTuning.ShallowBedColor, noise * 0.25f);
                case ForestGround.Building:
                    return ForestGameTuning.BuildingGroundColor;
                default:
                    return ForestGameTuning.ThicketColorA;
            }
        }

        Color col = BaseColor(centreG);
        if (centreG == ForestGround.Field || centreG == ForestGround.Building || centreG == ForestGround.Deep)
            return col;

        // Soft organic edge blend across neighbouring ground cells.
        float fracX = fx - cx, fracZ = fz - cz;
        float blendR = ForestGameTuning.GroundBlendRadius;
        if (fracX < blendR)
        {
            var nb = map.At(cx - 1, cz);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (blendR - fracX) / (2f * blendR));
        }
        else if (fracX > 1f - blendR)
        {
            var nb = map.At(cx + 1, cz);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (fracX - (1f - blendR)) / (2f * blendR));
        }
        if (fracZ < blendR)
        {
            var nb = map.At(cx, cz - 1);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (blendR - fracZ) / (2f * blendR));
        }
        else if (fracZ > 1f - blendR)
        {
            var nb = map.At(cx, cz + 1);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (fracZ - (1f - blendR)) / (2f * blendR));
        }
        return col;
    }

    // ---------- Chunked static geometry: water, bridges, fences, house, props, undergrowth ----------

    static void BuildChunkedGeometry(ForestMap map, Palette pal, Transform root, OwnedForestResources owned)
    {
        var nav = map.Nav;
        int w = nav.Width, h = nav.Height, cs = ForestGameTuning.ChunkSize;
        int chunksX = (w + cs - 1) / cs, chunksZ = (h + cs - 1) / cs;

        var chunkBuckets = new Dictionary<Material, MeshBuilder>[chunksX * chunksZ];
        var chunkWater = new (MeshBuilder shallow, MeshBuilder deep)[chunksX * chunksZ];

        MeshBuilder Bucket(int gx, int gz, Material mat)
        {
            int cx = Mathf.Clamp(gx / cs, 0, chunksX - 1);
            int cz = Mathf.Clamp(gz / cs, 0, chunksZ - 1);
            int idx = cz * chunksX + cx;
            var dict = chunkBuckets[idx] ?? (chunkBuckets[idx] = new Dictionary<Material, MeshBuilder>());
            if (!dict.TryGetValue(mat, out var mb)) dict[mat] = mb = new MeshBuilder();
            return mb;
        }

        // Track which cells already have a prop so unmarked edge thickets get low undergrowth.
        var hasProp = new bool[w * h];
        for (int i = 0; i < map.Props.Count; i++)
        {
            var p = map.Props[i];
            if (nav.InBounds(p.X, p.Z)) hasProp[p.Z * w + p.X] = true;
        }

        // 1. Water surfaces, bridges, fences, and low undergrowth per cell.
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                var g = map.At(x, z);
                int cIdx = (z / cs) * chunksX + (x / cs);

                if (g == ForestGround.Shallow || g == ForestGround.Deep || g == ForestGround.Bridge)
                {
                    bool isDeep = g == ForestGround.Deep || (g == ForestGround.Bridge && TouchesGround(map, x, z, ForestGround.Deep));
                    if (isDeep)
                    {
                        chunkWater[cIdx].deep ??= new MeshBuilder();
                        AddWaterQuad(map, x, z, ForestGameTuning.DeepWaterY, chunkWater[cIdx].deep);
                    }
                    else
                    {
                        chunkWater[cIdx].shallow ??= new MeshBuilder();
                        AddWaterQuad(map, x, z, ForestGameTuning.ShallowWaterY, chunkWater[cIdx].shallow);
                    }
                }

                if (g == ForestGround.Bridge)
                    AddBridgeCell(map, x, z, pal, m => Bucket(x, z, m));
                else if (g == ForestGround.Fence)
                    AddFenceRailsAndFallbackPost(map, x, z, hasProp[z * w + x], pal, m => Bucket(x, z, m));
                else if (g == ForestGround.Thicket && !hasProp[z * w + x] && TouchesWalkable8(nav, x, z))
                    AddUndergrowth(nav, x, z, map.Seed, pal, m => Bucket(x, z, m));
            }

        // 2. Props (trees, pines, bushes, rocks, fence posts, farmhouse).
        for (int i = 0; i < map.Props.Count; i++)
        {
            var prop = map.Props[i];
            if (!nav.InBounds(prop.X, prop.Z)) continue;
            Func<Material, MeshBuilder> get = m => Bucket(prop.X, prop.Z, m);
            switch (prop.Kind)
            {
                case ForestPropKind.Tree:
                    AddTree(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Pine:
                    AddPine(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Bush:
                    AddBush(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Rock:
                    AddRock(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.FencePost:
                    AddFencePost(nav, prop, pal, get);
                    break;
                case ForestPropKind.House:
                    AddFarmHouse(map, prop, pal, get);
                    break;
            }
        }

        // A band of pines outside the map hides the bare skirt on the horizon.
        int band = Mathf.RoundToInt(ForestGameTuning.OuterTreeBandMetres / nav.CellSize);
        int step = ForestGameTuning.OuterTreeSpacingCells;
        for (int z = -band; z < h + band; z += step)
            for (int x = -band; x < w + band; x += step)
            {
                int px = x + (int)(Hash01(x * 53 + z, map.Seed) * step), pz = z + (int)(Hash01(z * 71 + x, map.Seed) * step);
                if (nav.InBounds(px, pz)) continue;
                var prop = new ForestProp { Kind = ForestPropKind.Pine, X = px, Z = pz, Scale = 0.9f + 0.4f * Hash01(px * 13 + pz, map.Seed), Turn = px * 37 + pz * 11 };
                AddPine(nav, prop, map.Seed, pal, m => Bucket(prop.X, prop.Z, m));
            }

        // 3. Emit combined GameObjects per chunk and material.
        var chunksRoot = new GameObject("Bloques");
        chunksRoot.transform.SetParent(root, false);

        for (int cz = 0; cz < chunksZ; cz++)
            for (int cx = 0; cx < chunksX; cx++)
            {
                int idx = cz * chunksX + cx;
                var dict = chunkBuckets[idx];
                var (shallowMb, deepMb) = chunkWater[idx];
                if (dict == null && shallowMb == null && deepMb == null) continue;

                var chunkGo = new GameObject($"Bloque_{cx}_{cz}");
                chunkGo.transform.SetParent(chunksRoot.transform, false);

                if (shallowMb != null && shallowMb.VertexCount > 0)
                {
                    var mesh = shallowMb.Build($"AguaBaja_{cx}_{cz}", flat: false);
                    owned.Assets.Add(mesh);
                    AttachMesh($"AguaBaja_{cx}_{cz}", mesh, pal.ShallowWater, ShadowCastingMode.Off, chunkGo.transform);
                }
                if (deepMb != null && deepMb.VertexCount > 0)
                {
                    var mesh = deepMb.Build($"AguaHonda_{cx}_{cz}", flat: false);
                    owned.Assets.Add(mesh);
                    AttachMesh($"AguaHonda_{cx}_{cz}", mesh, pal.DeepWater, ShadowCastingMode.Off, chunkGo.transform);
                }
                if (dict != null)
                {
                    int partIdx = 0;
                    foreach (var pair in dict)
                    {
                        if (pair.Value.VertexCount == 0) continue;
                        var mesh = pair.Value.Build($"Malla_{cx}_{cz}_{partIdx}", flat: false);
                        owned.Assets.Add(mesh);
                        AttachMesh($"Malla_{cx}_{cz}_{partIdx++}", mesh, pair.Key, ShadowCastingMode.On, chunkGo.transform);
                    }
                }
            }
    }

    static void AddWaterQuad(ForestMap map, int x, int z, float y, MeshBuilder mb)
    {
        var nav = map.Nav;
        float half = nav.CellSize * 0.5f;
        var (wx, wz) = nav.CellToWorld(x, z);
        float pad = ForestGameTuning.WaterShoreOverlap;
        bool IsWater(int gx, int gz)
        {
            var g = map.At(gx, gz);
            return g == ForestGround.Shallow || g == ForestGround.Deep || g == ForestGround.Bridge;
        }
        float x0 = wx - half - (IsWater(x - 1, z) ? 0f : pad);
        float x1 = wx + half + (IsWater(x + 1, z) ? 0f : pad);
        float z0 = wz - half - (IsWater(x, z - 1) ? 0f : pad);
        float z1 = wz + half + (IsWater(x, z + 1) ? 0f : pad);

        int i0 = mb.Add(new Vector3(x0, y, z0), new Vector2(x0 * 0.25f, z0 * 0.25f), Vector3.up);
        int i1 = mb.Add(new Vector3(x0, y, z1), new Vector2(x0 * 0.25f, z1 * 0.25f), Vector3.up);
        int i2 = mb.Add(new Vector3(x1, y, z1), new Vector2(x1 * 0.25f, z1 * 0.25f), Vector3.up);
        int i3 = mb.Add(new Vector3(x1, y, z0), new Vector2(x1 * 0.25f, z0 * 0.25f), Vector3.up);
        mb.Quad(i0, i1, i2, i3);
    }

    static void AddBridgeCell(ForestMap map, int x, int z, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        var (wx, wz) = nav.CellToWorld(x, z);
        float cell = nav.CellSize;
        var plankMb = bucket(pal.Planks);
        var beamMb = bucket(pal.DarkWood);

        int count = ForestGameTuning.BridgePlanksPerCell;
        float plankDepth = cell / count - 0.02f;
        for (int p = 0; p < count; p++)
        {
            float pz = wz - cell * 0.5f + (p + 0.5f) * (cell / count);
            AddBox(plankMb, new Vector3(wx, ForestGameTuning.BridgeDeckY, pz), Vector3.right, Vector3.forward, Vector3.up,
                cell * 0.98f, ForestGameTuning.BridgePlankThickness, plankDepth, 0.5f);
        }

        // Longitudinal support beams below deck.
        foreach (float side in new[] { -0.36f, 0.36f })
            AddBox(beamMb, new Vector3(wx + side * cell, ForestGameTuning.BridgeStringerY, wz), Vector3.right, Vector3.forward, Vector3.up,
                0.12f, 0.16f, cell, 0.5f);

        // Side rails along exposed west/east edges (bridges run north-south across east-west waterways).
        if (map.At(x - 1, z) != ForestGround.Bridge)
            AddBridgeSideRail(beamMb, wx - cell * 0.45f, wz, cell, (x + z) % 2 == 0);
        if (map.At(x + 1, z) != ForestGround.Bridge)
            AddBridgeSideRail(beamMb, wx + cell * 0.45f, wz, cell, (x + z) % 2 == 0);
    }

    static void AddBridgeSideRail(MeshBuilder mb, float railX, float wz, float cell, bool withPost)
    {
        float rw = ForestGameTuning.BridgeRailWidth;
        if (withPost)
            AddBox(mb, new Vector3(railX, ForestGameTuning.BridgeRailPostHeight * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up,
                rw * 1.25f, ForestGameTuning.BridgeRailPostHeight, rw * 1.25f, 0.8f);
        AddBox(mb, new Vector3(railX, ForestGameTuning.BridgeRailLowY, wz), Vector3.right, Vector3.forward, Vector3.up, rw, rw, cell, 0.8f);
        AddBox(mb, new Vector3(railX, ForestGameTuning.BridgeRailHighY, wz), Vector3.right, Vector3.forward, Vector3.up, rw, rw, cell, 0.8f);
    }

    static void AddFenceRailsAndFallbackPost(ForestMap map, int x, int z, bool hasPostProp, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        var (wx, wz) = nav.CellToWorld(x, z);
        var mb = bucket(pal.DarkWood);
        float cell = nav.CellSize;

        if (!hasPostProp && map.At(x - 1, z) != ForestGround.Fence && map.At(x + 1, z) != ForestGround.Fence
            && map.At(x, z - 1) != ForestGround.Fence && map.At(x, z + 1) != ForestGround.Fence)
        {
            AddBox(mb, new Vector3(wx, ForestGameTuning.FencePostHeight * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up,
                ForestGameTuning.FencePostWidth, ForestGameTuning.FencePostHeight, ForestGameTuning.FencePostWidth, 0.8f);
        }

        if (map.At(x + 1, z) == ForestGround.Fence)
        {
            AddBox(mb, new Vector3(wx + cell * 0.5f, ForestGameTuning.FenceRailLowY, wz), Vector3.right, Vector3.forward, Vector3.up,
                cell, ForestGameTuning.FenceRailHeight, ForestGameTuning.FenceRailThick, 0.8f);
            AddBox(mb, new Vector3(wx + cell * 0.5f, ForestGameTuning.FenceRailHighY, wz), Vector3.right, Vector3.forward, Vector3.up,
                cell, ForestGameTuning.FenceRailHeight, ForestGameTuning.FenceRailThick, 0.8f);
        }
        if (map.At(x, z + 1) == ForestGround.Fence)
        {
            AddBox(mb, new Vector3(wx, ForestGameTuning.FenceRailLowY, wz + cell * 0.5f), Vector3.right, Vector3.forward, Vector3.up,
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight, cell, 0.8f);
            AddBox(mb, new Vector3(wx, ForestGameTuning.FenceRailHighY, wz + cell * 0.5f), Vector3.right, Vector3.forward, Vector3.up,
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight, cell, 0.8f);
        }
    }

    static void AddFencePost(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float h = ForestGameTuning.FencePostHeight * prop.Scale;
        float w = ForestGameTuning.FencePostWidth;
        var mb = bucket(pal.DarkWood);
        AddBox(mb, new Vector3(wx, h * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up, w, h, w, 0.8f);
    }

    // Simple timber-and-plaster farmhouse with stone plinth, pitched roof and door facing prop.Turn.
    static void AddFarmHouse(ForestMap map, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        int minX = prop.X, maxX = prop.X, minZ = prop.Z, maxZ = prop.Z;
        for (int z = Math.Max(0, prop.Z - 5); z <= Math.Min(nav.Height - 1, prop.Z + 5); z++)
            for (int x = Math.Max(0, prop.X - 5); x <= Math.Min(nav.Width - 1, prop.X + 5); x++)
            {
                if (map.At(x, z) != ForestGround.Building) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (z < minZ) minZ = z;
                if (z > maxZ) maxZ = z;
            }

        var (wMinX, wMinZ) = nav.CellToWorld(minX, minZ);
        var (wMaxX, wMaxZ) = nav.CellToWorld(maxX, maxZ);
        float cx = (wMinX + wMaxX) * 0.5f;
        float cz = (wMinZ + wMaxZ) * 0.5f;
        float spanX = (maxX - minX + 1) * nav.CellSize - ForestGameTuning.HouseInset;
        float spanZ = (maxZ - minZ + 1) * nav.CellSize - ForestGameTuning.HouseInset;

        // Rotate house frame by prop.Turn so local +Z faces toward the farm field.
        Quaternion rot = Quaternion.Euler(0f, prop.Turn, 0f);
        Vector3 right = rot * Vector3.right;
        Vector3 forward = rot * Vector3.forward;
        bool rotatedQuarter = Mathf.Abs(forward.x) > 0.5f;
        float houseW = rotatedQuarter ? spanZ : spanX;
        float houseD = rotatedQuarter ? spanX : spanZ;
        float halfW = houseW * 0.5f, halfD = houseD * 0.5f;

        Vector3 ToWorld(float lx, float ly, float lz) => new Vector3(cx, 0f, cz) + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.HousePlinthHeight;
        float wallH = ForestGameTuning.HouseWallHeight;
        float wallTop = plinthH + wallH;

        var stoneMb = bucket(pal.Stone);
        var plasterMb = bucket(pal.Plaster);
        var frameMb = bucket(pal.DarkWood);
        var roofMb = bucket(pal.Roof);
        var plankMb = bucket(pal.Planks);
        var winMb = bucket(pal.Window);

        // Stone plinth and doorway step.
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up, houseW + 0.14f, plinthH, houseD + 0.14f, 0.5f);
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.45f, halfD + 0.24f), right, forward, Vector3.up, 1.35f, plinthH * 0.9f, 0.42f, 0.5f);

        // Plaster main walls.
        AddBox(plasterMb, ToWorld(0f, plinthH + wallH * 0.5f, 0f), right, forward, Vector3.up, houseW, wallH, houseD, 0.5f);

        // Timber corner posts, sill/eave plates, and side studs.
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                AddBox(frameMb, ToWorld(sx * (halfW - 0.06f), plinthH + wallH * 0.5f, sz * (halfD - 0.06f)), right, forward, Vector3.up,
                    0.20f, wallH, 0.20f, 0.8f);
        AddBox(frameMb, ToWorld(0f, plinthH + 0.08f, 0f), right, forward, Vector3.up, houseW + 0.06f, 0.16f, houseD + 0.06f, 0.8f);
        AddBox(frameMb, ToWorld(0f, wallTop - 0.08f, 0f), right, forward, Vector3.up, houseW + 0.06f, 0.18f, houseD + 0.06f, 0.8f);
        foreach (float sx in new[] { -1f, 1f })
            AddBox(frameMb, ToWorld(sx * (halfW + 0.01f), plinthH + wallH * 0.5f, 0f), right, forward, Vector3.up, 0.08f, wallH, 0.16f, 0.8f);

        // Framed wooden door on the front (+Z) face.
        AddBox(plankMb, ToWorld(0f, plinthH + 1.0f, halfD + 0.02f), right, forward, Vector3.up, 1.02f, 2.0f, 0.08f, 0.6f);
        foreach (float sx in new[] { -0.56f, 0.56f })
            AddBox(frameMb, ToWorld(sx, plinthH + 1.02f, halfD + 0.04f), right, forward, Vector3.up, 0.12f, 2.04f, 0.12f, 0.8f);
        AddBox(frameMb, ToWorld(0f, plinthH + 2.08f, halfD + 0.04f), right, forward, Vector3.up, 1.32f, 0.14f, 0.14f, 0.8f);

        // Windows on front and side walls.
        foreach (float sx in new[] { -halfW * 0.58f, halfW * 0.58f })
        {
            AddBox(winMb, ToWorld(sx, plinthH + 1.35f, halfD + 0.02f), right, forward, Vector3.up, 0.72f, 0.82f, 0.06f, 1f);
            AddBox(frameMb, ToWorld(sx, plinthH + 0.90f, halfD + 0.05f), right, forward, Vector3.up, 0.88f, 0.10f, 0.12f, 0.8f);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            AddBox(winMb, ToWorld(side * (halfW + 0.02f), plinthH + 1.35f, -0.5f), right, forward, Vector3.up, 0.06f, 0.82f, 0.76f, 1f);
            AddBox(frameMb, ToWorld(side * (halfW + 0.05f), plinthH + 0.90f, -0.5f), right, forward, Vector3.up, 0.12f, 0.10f, 0.92f, 0.8f);
        }

        // Pitched shingle roof along local X (gables on left/right, slopes toward front/back).
        float pitch = ForestGameTuning.HouseRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float over = ForestGameTuning.HouseRoofOverhang;
        float thick = ForestGameTuning.HouseRoofThickness;
        float rise = halfD * Mathf.Tan(rad);
        float slopeLen = (halfD + over) / Mathf.Cos(rad);
        float ridgeLen = houseW + over * 2f;

        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(side * pitch, 0f, 0f);
            Vector3 sx = slopeRot * Vector3.right;
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 sz = slopeRot * Vector3.forward;
            Vector3 mid = ToWorld(0f, wallTop + (rise - over * Mathf.Tan(rad)) * 0.5f, side * (halfD + over) * 0.5f) + sy * (thick * 0.5f);
            AddBox(roofMb, mid, sx, sz, sy, ridgeLen, thick, slopeLen, 0.5f);
        }
        AddBox(roofMb, ToWorld(0f, wallTop + rise + thick * 0.7f, 0f), right, forward, Vector3.up, ridgeLen + 0.06f, 0.14f, 0.30f, 0.5f);

        // Triangular plaster gables on the two end walls.
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 n = right * side;
            Vector3 pA = ToWorld(side * halfW, wallTop, -halfD);
            Vector3 pB = ToWorld(side * halfW, wallTop, halfD);
            Vector3 pC = ToWorld(side * halfW, wallTop + rise, 0f);
            int ia = plasterMb.Add(pA, new Vector2(0f, 0f), n);
            int ib = plasterMb.Add(pB, new Vector2(houseD * 0.5f, 0f), n);
            int ic = plasterMb.Add(pC, new Vector2(houseD * 0.25f, rise * 0.5f), n);
            if (side > 0f) plasterMb.Tri(ia, ic, ib);
            else plasterMb.Tri(ia, ib, ic);
        }

        // Small stone chimney rising through the rear slope.
        AddBox(stoneMb, ToWorld(halfW * 0.52f, wallTop + rise * 0.65f, -halfD * 0.35f), right, forward, Vector3.up,
            0.55f, rise * 1.15f + 0.5f, 0.55f, 0.5f);
    }

    // ---------- Trees, pines, bushes, rocks and undergrowth ----------

    static void AddTree(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float s = prop.Scale;
        float h = Hash01(prop.X * 97 + prop.Z * 31, mapSeed);
        float trunkH = ForestGameTuning.TreeTrunkHeight * Mathf.Lerp(0.85f, 1.20f, h) * s;

        // Flared trunk sized to visibly fill its 1m blocked cell.
        float rBase = Mathf.Clamp(ForestGameTuning.TreeBaseRadius * Mathf.Lerp(0.94f, 1.08f, s), 0.31f, 0.41f);
        float rMid = ForestGameTuning.TreeMidRadius * Mathf.Lerp(0.92f, 1.08f, s);
        float rTop = ForestGameTuning.TreeTopRadius * Mathf.Lerp(0.90f, 1.06f, s);
        AddTaperedTrunk(bucket(pal.Trunk), new Vector3(wx, 0f, wz), rBase, rMid, rTop, trunkH, prop.Turn);

        // Layered low-poly crown: 3 faceted dome blobs (36 + 36 + 24 = 96 tris <= 100).
        int leafIdx = Math.Abs(prop.X * 19 + prop.Z * 41 + mapSeed) % pal.TreeLeaves.Length;
        var crownMb = bucket(pal.TreeLeaves[leafIdx]);
        float yawRad = prop.Turn * Mathf.Deg2Rad;
        float cos = Mathf.Cos(yawRad), sin = Mathf.Sin(yawRad);

        float crownR = 1.48f * s;
        float crownH = 1.42f * s;
        AddFacetedBlob(crownMb, new Vector3(wx, trunkH + crownH * 0.18f, wz), crownR, crownH, 6, 3, yawRad);
        AddFacetedBlob(crownMb, new Vector3(wx + cos * 0.38f * s, trunkH + crownH * 0.68f, wz + sin * 0.38f * s), crownR * 0.78f, crownH * 0.80f, 6, 3, yawRad + 0.52f);
        AddFacetedBlob(crownMb, new Vector3(wx - cos * 0.48f * s, trunkH + crownH * 0.08f, wz - sin * 0.48f * s), crownR * 0.68f, crownH * 0.62f, 6, 2, yawRad + 1.05f);
    }

    static void AddPine(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float s = prop.Scale;
        float rBase = Mathf.Clamp(ForestGameTuning.PineBaseRadius * Mathf.Lerp(0.94f, 1.06f, s), 0.29f, 0.38f);
        float rMid = ForestGameTuning.PineMidRadius * Mathf.Lerp(0.92f, 1.06f, s);
        float rTop = ForestGameTuning.PineTopRadius * Mathf.Lerp(0.90f, 1.06f, s);
        float trunkH = ForestGameTuning.PineTrunkHeight * s;
        AddTaperedTrunk(bucket(pal.PineTrunk), new Vector3(wx, 0f, wz), rBase, rMid, rTop, trunkH, prop.Turn);

        // Three stacked 6-sided cones (3 * 12 = 36 tris <= 100).
        int leafIdx = Math.Abs(prop.X * 29 + prop.Z * 13 + mapSeed) % pal.PineLeaves.Length;
        var coneMb = bucket(pal.PineLeaves[leafIdx]);
        float yawRad = prop.Turn * Mathf.Deg2Rad;
        float baseY = ForestGameTuning.PineConeBaseY * s;
        for (int tier = 0; tier < 3; tier++)
        {
            float rad = ForestGameTuning.PineBaseConeRadius * s * (1f - tier * 0.24f);
            float height = ForestGameTuning.PineTierHeight * s * (1f - tier * 0.10f);
            float y = baseY + tier * ForestGameTuning.PineTierStepY * s;
            AddCone(coneMb, new Vector3(wx, y, wz), rad, height, 6, yawRad + tier * 0.35f);
        }
    }

    static void AddBush(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float s = prop.Scale;
        int idx = Math.Abs(prop.X * 17 + prop.Z * 37 + mapSeed) % pal.Bushes.Length;
        var mb = bucket(pal.Bushes[idx]);
        float yaw = prop.Turn * Mathf.Deg2Rad;
        float r = ForestGameTuning.BushRadius * s;
        float h = ForestGameTuning.BushHeight * s;
        AddFacetedBlob(mb, new Vector3(wx, h * 0.42f, wz), r, h * 0.84f, 6, 2, yaw);
        AddFacetedBlob(mb, new Vector3(wx + Mathf.Cos(yaw) * 0.24f * s, h * 0.34f, wz + Mathf.Sin(yaw) * 0.24f * s), r * 0.72f, h * 0.68f, 6, 2, yaw + 0.9f);
    }

    static void AddRock(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float s = prop.Scale;
        var mb = bucket(((prop.X + prop.Z + mapSeed) & 1) == 0 ? pal.RockA : pal.RockB);
        float yaw = prop.Turn * Mathf.Deg2Rad;
        float r = ForestGameTuning.RockRadius * s;
        float h = ForestGameTuning.RockHeight * s;
        AddFacetedBlob(mb, new Vector3(wx, h * 0.38f, wz), r, h * 0.85f, 6, 2, yaw);
        AddFacetedBlob(mb, new Vector3(wx - Mathf.Cos(yaw) * 0.22f * s, h * 0.26f, wz - Mathf.Sin(yaw) * 0.22f * s), r * 0.62f, h * 0.56f, 5, 2, yaw + 1.1f);
    }

    static void AddUndergrowth(CaveMap nav, int x, int z, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(x, z);
        float h0 = Hash01(x * 73 + z * 19, mapSeed);
        float h1 = Hash01(x * 41 + z * 89, mapSeed);
        float yaw = h0 * Mathf.PI * 2f;
        float scale = Mathf.Lerp(0.88f, 1.15f, h1);
        float r = ForestGameTuning.UndergrowthRadius * scale;
        float h = ForestGameTuning.UndergrowthHeight * scale;
        var mb = bucket(pal.Undergrowth);
        AddFacetedBlob(mb, new Vector3(wx, h * 0.36f, wz), r, h * 0.74f, 6, 2, yaw);
        AddFacetedBlob(mb, new Vector3(wx + Mathf.Cos(yaw) * 0.20f, h * 0.28f, wz + Mathf.Sin(yaw) * 0.20f), r * 0.68f, h * 0.56f, 5, 2, yaw + 1.3f);
    }

    // ---------- Procedural pickup markers ----------

    static GameObject[] BuildPickups(ForestMap map, ErrandRun run, FurnitureStyle style, Transform root)
    {
        if (run == null || run.Pickups.Count == 0) return Array.Empty<GameObject>();
        var pickupsRoot = new GameObject("ObjetosEncargo");
        pickupsRoot.transform.SetParent(root, false);

        var visuals = new GameObject[run.Pickups.Count];
        for (int i = 0; i < run.Pickups.Count; i++)
        {
            var p = run.Pickups[i];
            var (wx, wz) = map.Nav.CellToWorld(p.Position.X, p.Position.Z);
            var pos = new Vector3(wx, 0f, wz);
            var go = BuildPickupMarker(map, p, i, style, pos);
            go.transform.SetParent(pickupsRoot.transform, true);
            visuals[i] = go;
        }
        return visuals;
    }

    static GameObject BuildPickupMarker(ForestMap map, ErrandPickup pickup, int index, FurnitureStyle style, Vector3 cellWorld)
    {
        int seed = unchecked(map.Seed * 131 + index * 397 + pickup.Position.X * 17 + pickup.Position.Z * 31);
        var k = new FurnitureKit(seed, style);
        string id = (pickup.ItemId ?? "").ToLowerInvariant();
        Vector3 worldPos = cellWorld;

        switch (id)
        {
            case "hierbas":
            {
                var stem = Furniture.Plain(ForestGameTuning.HerbStemColor, 0f, 0.25f);
                var bud = Furniture.Plain(ForestGameTuning.HerbFlowerColor, 0f, 0.35f);
                for (int b = 0; b < 6; b++)
                {
                    float a = b * Mathf.PI * 2f / 6f + k.Range(-0.2f, 0.2f);
                    float dist = k.Range(0.06f, 0.24f);
                    float h = k.Range(0.32f, 0.52f);
                    var basePt = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
                    var topPt = new Vector3(Mathf.Cos(a) * (dist + 0.14f), h, Mathf.Sin(a) * (dist + 0.14f));
                    k.Rod(stem, basePt, topPt, 0.03f);
                    k.Ball(b % 2 == 0 ? bud : stem, topPt, new Vector3(0.14f, 0.12f, 0.14f));
                }
                break;
            }
            case "madera":
            {
                var bark = Furniture.Plain(ForestGameTuning.TrunkColor, 0f, 0.2f);
                var cut = Furniture.Plain(ForestGameTuning.CutWoodEndColor, 0f, 0.25f);
                Vector3[] offsets = { new Vector3(0f, 0.11f, -0.14f), new Vector3(0f, 0.11f, 0.14f), new Vector3(0f, 0.29f, 0f) };
                for (int l = 0; l < offsets.Length; l++)
                {
                    var c = offsets[l];
                    k.Rod(bark, c + new Vector3(-0.42f, 0f, 0f), c + new Vector3(0.42f, 0f, 0f), 0.11f);
                    k.Ball(cut, c + new Vector3(-0.42f, 0f, 0f), new Vector3(0.03f, 0.19f, 0.19f));
                    k.Ball(cut, c + new Vector3(0.42f, 0f, 0f), new Vector3(0.03f, 0.19f, 0.19f));
                }
                break;
            }
            case "piedra":
            {
                var stoneA = Furniture.Plain(ForestGameTuning.RockColorA, 0f, 0.15f);
                var stoneB = Furniture.Plain(ForestGameTuning.RockColorB, 0f, 0.15f);
                k.Ball(stoneA, new Vector3(-0.14f, 0.16f, 0.08f), new Vector3(0.36f, 0.28f, 0.32f));
                k.Ball(stoneB, new Vector3(0.18f, 0.13f, -0.06f), new Vector3(0.32f, 0.24f, 0.28f));
                k.Ball(stoneA, new Vector3(0.02f, 0.10f, -0.22f), new Vector3(0.24f, 0.18f, 0.22f));
                k.Ball(stoneB, new Vector3(0.02f, 0.28f, 0.02f), new Vector3(0.22f, 0.18f, 0.20f));
                break;
            }
            case "pez_rio":
            case "carpa_dorada":
            {
                bool golden = id == "carpa_dorada";
                var ripple = Furniture.Glow(ForestGameTuning.RippleColor, 0.45f);
                var fishFinish = golden
                    ? Furniture.Glow(ForestGameTuning.GoldenCarpColor, 1.3f)
                    : Furniture.Plain(ForestGameTuning.SilverFishColor, 0.3f, 0.7f);
                var reed = Furniture.Plain(ForestGameTuning.HerbStemColor, 0f, 0.2f);

                // Shift the ripple onto the adjacent Deep water edge while leaving a small reed marker at the bank.
                Vector3 waterDir = Vector3.forward;
                for (int d = 0; d < Dir4.Length; d++)
                    if (map.At(pickup.Position.X + Dir4[d].dx, pickup.Position.Z + Dir4[d].dz) == ForestGround.Deep)
                    {
                        waterDir = new Vector3(Dir4[d].dx, 0f, Dir4[d].dz);
                        break;
                    }
                Vector3 rippleOff = waterDir * ForestGameTuning.FishRippleShiftTowardWater;
                float ry = ForestGameTuning.DeepWaterY + 0.03f;
                k.Shape(ripple, k.Temp(Ring(0.36f, 0.022f, 16)), new Vector3(rippleOff.x, ry, rippleOff.z), new Vector3(90f, 0f, 0f));
                k.Shape(ripple, k.Temp(Ring(0.20f, 0.018f, 14)), new Vector3(rippleOff.x, ry + 0.01f, rippleOff.z), new Vector3(90f, 0f, 0f));
                k.Ball(fishFinish, new Vector3(rippleOff.x, ry + 0.14f, rippleOff.z), new Vector3(0.12f, 0.14f, 0.34f));
                k.Rod(reed, new Vector3(-waterDir.x * 0.18f, 0f, -waterDir.z * 0.18f), new Vector3(-waterDir.x * 0.10f, 0.72f, -waterDir.z * 0.10f), 0.025f);
                break;
            }
            case "saco_grano":
            {
                var sack = Furniture.Tinted(ForestGameTuning.SackClothColor, Furniture.Weave, 0.4f, 0.08f);
                var tie = style.DarkWood;
                k.Ball(sack, new Vector3(0f, 0.28f, 0f), new Vector3(0.54f, 0.56f, 0.48f));
                k.Ball(sack, new Vector3(0f, 0.58f, 0f), new Vector3(0.22f, 0.16f, 0.20f));
                k.Shape(tie, k.Temp(Ring(0.11f, 0.025f, 10)), new Vector3(0f, 0.50f, 0f), new Vector3(90f, 0f, 0f));
                break;
            }
            case "barril_cerveza":
            {
                var wood = style.Wood;
                var hoop = style.Metal;
                k.Shape(wood, k.Temp(Lathe(new[] { new Vector2(0.24f, 0f), new Vector2(0.30f, 0.34f), new Vector2(0.24f, 0.68f) }, 10)), Vector3.zero);
                k.Shape(hoop, k.Temp(Ring(0.27f, 0.02f, 12)), new Vector3(0f, 0.14f, 0f), new Vector3(90f, 0f, 0f));
                k.Shape(hoop, k.Temp(Ring(0.27f, 0.02f, 12)), new Vector3(0f, 0.54f, 0f), new Vector3(90f, 0f, 0f));
                break;
            }
            case "carga_robada":
            {
                var cloth = Furniture.Tinted(ForestGameTuning.BundleClothColor, Furniture.Weave, 0.4f, 0.1f);
                var rope = Furniture.Plain(ForestGameTuning.SackClothColor, 0f, 0.2f);
                k.Box(cloth, new Vector3(0f, 0.24f, 0f), new Vector3(0.70f, 0.44f, 0.52f), new Vector3(0f, 14f, 0f));
                k.Box(rope, new Vector3(0f, 0.24f, 0f), new Vector3(0.73f, 0.06f, 0.55f), new Vector3(0f, 14f, 0f));
                k.Box(rope, new Vector3(0f, 0.25f, 0f), new Vector3(0.08f, 0.47f, 0.55f), new Vector3(0f, 14f, 0f));
                break;
            }
            case "reliquia_familiar":
            {
                var chest = style.DarkWood;
                var gold = Furniture.Glow(ForestGameTuning.GoldenCarpColor, 0.6f);
                k.Box(chest, new Vector3(0f, 0.18f, 0f), new Vector3(0.56f, 0.34f, 0.38f));
                k.Box(gold, new Vector3(0f, 0.35f, 0f), new Vector3(0.58f, 0.05f, 0.40f));
                k.Box(gold, new Vector3(0f, 0.22f, -0.20f), new Vector3(0.10f, 0.10f, 0.03f));
                break;
            }
            case "paquete_cartas":
            {
                var paper = Furniture.Plain(ForestGameTuning.ParcelPaperColor, 0f, 0.12f);
                var twine = style.DarkWood;
                var seal = Furniture.Plain(ForestGameTuning.WaxSealColor, 0f, 0.35f);
                k.Box(paper, new Vector3(0f, 0.10f, 0f), new Vector3(0.44f, 0.18f, 0.32f), new Vector3(0f, 22f, 0f));
                k.Box(twine, new Vector3(0f, 0.11f, 0f), new Vector3(0.46f, 0.04f, 0.04f), new Vector3(0f, 22f, 0f));
                k.Box(twine, new Vector3(0f, 0.11f, 0f), new Vector3(0.04f, 0.04f, 0.34f), new Vector3(0f, 22f, 0f));
                k.Ball(seal, new Vector3(0f, 0.20f, 0f), new Vector3(0.08f, 0.03f, 0.08f));
                break;
            }
            default: // caja_herramientas and fallback crate
            {
                var wood = style.Wood;
                var metal = style.Metal;
                k.Box(wood, new Vector3(0f, 0.24f, 0f), new Vector3(0.62f, 0.46f, 0.48f), new Vector3(0f, 10f, 0f));
                k.Box(metal, new Vector3(-0.20f, 0.24f, 0f), new Vector3(0.05f, 0.48f, 0.50f), new Vector3(0f, 10f, 0f));
                k.Box(metal, new Vector3(0.20f, 0.24f, 0f), new Vector3(0.05f, 0.48f, 0.50f), new Vector3(0f, 10f, 0f));
                break;
            }
        }

        var go = k.Build($"Objeto_{index}_{pickup.ItemId}");
        go.transform.position = worldPos;
        return go;
    }

    // ---------- Low-poly mesh primitives ----------

    static void AddTaperedTrunk(MeshBuilder mb, Vector3 foot, float rBase, float rMid, float rTop, float height, float turnDeg)
    {
        int sides = ForestGameTuning.TrunkSides;
        float yaw = turnDeg * Mathf.Deg2Rad;
        float[] radii = { rBase, rMid, rTop };
        float[] ys = { -0.06f, Mathf.Min(0.75f, height * 0.28f), height };

        for (int ring = 0; ring < 2; ring++)
        {
            float y0 = ys[ring], y1 = ys[ring + 1];
            float r0 = radii[ring], r1 = radii[ring + 1];
            for (int s = 0; s < sides; s++)
            {
                float a0 = yaw + 2f * Mathf.PI * s / sides;
                float a1 = yaw + 2f * Mathf.PI * (s + 1) / sides;
                Vector3 p00 = foot + new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                Vector3 p10 = foot + new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                Vector3 p11 = foot + new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                Vector3 p01 = foot + new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                Vector3 n = Vector3.Cross(p10 - p00, p11 - p00).normalized;
                int i0 = mb.Add(p00, new Vector2(s / (float)sides, y0 * 0.5f), n);
                int i1 = mb.Add(p10, new Vector2(s / (float)sides, y1 * 0.5f), n);
                int i2 = mb.Add(p11, new Vector2((s + 1) / (float)sides, y1 * 0.5f), n);
                int i3 = mb.Add(p01, new Vector2((s + 1) / (float)sides, y0 * 0.5f), n);
                mb.Quad(i0, i1, i2, i3);
            }
        }
    }

    static void AddCone(MeshBuilder mb, Vector3 baseCentre, float radius, float height, int sides, float yawRad)
    {
        Vector3 tip = baseCentre + Vector3.up * height;
        for (int s = 0; s < sides; s++)
        {
            float a0 = yawRad + 2f * Mathf.PI * s / sides;
            float a1 = yawRad + 2f * Mathf.PI * (s + 1) / sides;
            Vector3 p0 = baseCentre + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
            Vector3 p1 = baseCentre + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
            Vector3 n = Vector3.Cross(tip - p0, p1 - p0).normalized;
            int i0 = mb.Add(p0, Vector2.zero, n);
            int i1 = mb.Add(tip, new Vector2(0.5f, 1f), n);
            int i2 = mb.Add(p1, Vector2.right, n);
            mb.Tri(i0, i1, i2);

            // Underside cap triangle so looking up under pines looks solid.
            int c0 = mb.Add(baseCentre, Vector2.zero, Vector3.down);
            int c1 = mb.Add(p0, Vector2.right, Vector3.down);
            int c2 = mb.Add(p1, Vector2.one, Vector3.down);
            mb.Tri(c0, c1, c2);
        }
    }

    // Faceted organic dome/boulder: rings=2 -> 4*sides tris; rings=3 -> 6*sides tris.
    static void AddFacetedBlob(MeshBuilder mb, Vector3 centre, float radiusXZ, float heightY, int sides, int rings, float yawRad)
    {
        float halfH = heightY * 0.5f;
        Vector3 bot = centre + Vector3.down * halfH;
        Vector3 top = centre + Vector3.up * halfH;

        var ringPts = new Vector3[rings][];
        for (int r = 0; r < rings; r++)
        {
            float v = (r + 1f) / (rings + 1f);
            float theta = (v - 0.5f) * Mathf.PI;
            float rr = radiusXZ * Mathf.Cos(theta);
            float yy = halfH * Mathf.Sin(theta);
            ringPts[r] = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = yawRad + 2f * Mathf.PI * s / sides + (r % 2) * (Mathf.PI / sides);
                ringPts[r][s] = centre + new Vector3(Mathf.Cos(a) * rr, yy, Mathf.Sin(a) * rr);
            }
        }

        // Bottom cap.
        for (int s = 0; s < sides; s++)
        {
            Vector3 a = bot, b = ringPts[0][s], c = ringPts[0][(s + 1) % sides];
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            mb.Tri(mb.Add(a, Vector2.zero, n), mb.Add(b, Vector2.right, n), mb.Add(c, Vector2.up, n));
        }

        // Middle bands.
        for (int r = 0; r + 1 < rings; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                Vector3 p00 = ringPts[r][s], p01 = ringPts[r][next];
                Vector3 p10 = ringPts[r + 1][s], p11 = ringPts[r + 1][next];
                Vector3 n1 = Vector3.Cross(p10 - p00, p11 - p00).normalized;
                mb.Tri(mb.Add(p00, Vector2.zero, n1), mb.Add(p10, Vector2.up, n1), mb.Add(p11, Vector2.one, n1));
                Vector3 n2 = Vector3.Cross(p11 - p00, p01 - p00).normalized;
                mb.Tri(mb.Add(p00, Vector2.zero, n2), mb.Add(p11, Vector2.one, n2), mb.Add(p01, Vector2.right, n2));
            }
        }

        // Top cap.
        int last = rings - 1;
        for (int s = 0; s < sides; s++)
        {
            Vector3 a = ringPts[last][s], b = top, c = ringPts[last][(s + 1) % sides];
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            mb.Tri(mb.Add(a, Vector2.zero, n), mb.Add(b, Vector2.up, n), mb.Add(c, Vector2.right, n));
        }
    }

    static void AddBox(MeshBuilder mb, Vector3 center, Vector3 dirX, Vector3 dirZ, Vector3 dirY, float sx, float sy, float sz, float uvTile)
    {
        Vector3 hx = dirX * (sx * 0.5f), hy = dirY * (sy * 0.5f), hz = dirZ * (sz * 0.5f);
        void Face(Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uSpan, float vSpan)
        {
            int i0 = mb.Add(a, Vector2.zero, normal);
            int i1 = mb.Add(b, new Vector2(0f, vSpan * uvTile), normal);
            int i2 = mb.Add(c, new Vector2(uSpan * uvTile, vSpan * uvTile), normal);
            int i3 = mb.Add(d, new Vector2(uSpan * uvTile, 0f), normal);
            mb.Quad(i0, i1, i2, i3);
        }
        Vector3 p000 = center - hx - hy - hz, p100 = center + hx - hy - hz;
        Vector3 p101 = center + hx - hy + hz, p001 = center - hx - hy + hz;
        Vector3 p010 = center - hx + hy - hz, p110 = center + hx + hy - hz;
        Vector3 p111 = center + hx + hy + hz, p011 = center - hx + hy + hz;
        Face(dirY, p010, p011, p111, p110, sx, sz);
        Face(-dirY, p001, p000, p100, p101, sx, sz);
        Face(-dirZ, p000, p010, p110, p100, sx, sy);
        Face(dirZ, p101, p111, p011, p001, sx, sy);
        Face(-dirX, p001, p011, p010, p000, sz, sy);
        Face(dirX, p100, p110, p111, p101, sz, sy);
    }

    static void AttachMesh(string name, Mesh mesh, Material mat, ShadowCastingMode shadows, Transform parent)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows;
    }

    static float CornerWorldX(CaveMap nav, int gx) => (gx - nav.Entrance.X - 0.5f) * nav.CellSize;
    static float CornerWorldZ(CaveMap nav, int gz) => (gz - nav.Entrance.Z - 0.5f) * nav.CellSize;

    static bool TouchesGround(ForestMap map, int x, int z, ForestGround target)
    {
        for (int i = 0; i < Dir4.Length; i++)
            if (map.At(x + Dir4[i].dx, z + Dir4[i].dz) == target) return true;
        return false;
    }

    static bool TouchesWalkable8(CaveMap nav, int x, int z)
    {
        for (int i = 0; i < Dir8.Length; i++)
            if (nav.Walkable(x + Dir8[i].dx, z + Dir8[i].dz)) return true;
        return false;
    }

    static float Hash01(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }
}

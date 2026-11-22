using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// Procedural 3D models for the guild's buildings on the stone esplanade (rules in Guild.Town.cs and TownPlan.cs).
// Modelled in local space with the entrance facing local +Z, ground at y = 0, and footprint within 10.5 x 10.5 m.
public static class GuildSiteModels
{
    public const float MaxFootprintSize = 10.5f;
    public const float MaxFootprintHalf = MaxFootprintSize * 0.5f;

    // Park constants
    public const float ParkFloorSize = 10.0f;
    public const float ParkFloorHeight = 0.04f;
    public const float ParkHedgeOffset = 4.60f;
    public const float ParkHedgeThickness = 0.48f;
    public const float ParkHedgeHeight = 0.72f;
    public const float ParkCornerBushSize = 0.58f;
    public const float ParkCornerBushHeight = 0.84f;
    public const float ParkEntranceGap = 2.60f;
    public const int ParkTreeCount = 4;
    public const float ParkTreeOffsetX = 3.10f;
    public const float ParkTreeOffsetZ = 2.95f;
    public const float ParkTreeTrunkHeight = 2.15f;
    public const float ParkTreeTrunkRadius = 0.15f;
    public const float ParkTreeMainCrownW = 1.55f;
    public const float ParkTreeMainCrownH = 1.35f;
    public const float ParkTreeTopCrownW = 1.15f;
    public const float ParkTreeTopCrownH = 1.05f;
    public const float ParkTreeSideCrownW = 1.02f;
    public const float ParkTreeSideCrownH = 0.92f;
    public const int ParkBenchCount = 2;
    public const float ParkBenchOffsetX = 2.35f;
    public const float ParkBenchLength = 1.56f;
    public const float ParkBenchDepth = 0.40f;
    public const float ParkBenchSeatHeight = 0.46f;
    public const float ParkBenchBackHeight = 0.86f;
    public const float ParkFountainOuterRadius = 1.35f;
    public const float ParkFountainInnerRadius = 1.10f;
    public const float ParkFountainRimHeight = 0.62f;
    public const float ParkFountainColumnHeight = 1.62f;

    // Fair constants
    public const int FairStallCount = 4;
    public const float FairStallOffsetX = 2.45f;
    public const float FairStallFrontRowZ = 1.70f;
    public const float FairStallBackRowZ = -2.00f;
    public const float FairStallWidth = 2.50f;
    public const float FairStallGapX = 0.50f;
    public const float FairStallStepX = FairStallWidth + FairStallGapX;
    public const float FairStallDepth = 1.50f;
    public const float FairStallPostSize = 0.10f;
    public const float FairStallFrontHeight = 2.05f;
    public const float FairStallBackHeight = 2.42f;
    public const float FairCounterHeight = 0.90f;
    public const float FairCounterDepth = 0.54f;
    public const float FairAwningWidth = 2.72f;
    public const float FairAwningDepth = 1.82f;
    public const float FairAwningThickness = 0.04f;
    public const int FairAwningStripeCount = 7;
    public const float FairPoleOffsetX = 3.85f;
    public const float FairPoleZ = 3.75f;
    public const float FairLevel2PoleOffsetX = 4.25f;
    public const float FairLevel2PoleZ = 3.85f;
    public const float FairLevel2BackClusterZ = -3.95f;
    public const float FairLevel3FrontRowZ = 2.65f;
    public const float FairLevel3MidRowZ = -0.15f;
    public const float FairLevel3BackRowZ = -3.00f;
    public const float FairLevel3MidOffsetX = 3.20f;
    public const float FairLevel3PoleOffsetX = 4.25f;
    public const float FairLevel3PoleZ = 4.35f;
    public const float FairLevel3BackClusterZ = -4.55f;
    public const float FairCentralAwningWidth = 2.50f;
    public const float FairCentralAwningDepth = 1.40f;
    public const float FairCentralAwningEaveY = 2.58f;
    public const float FairCentralAwningRidgeY = 3.05f;
    public const float FairCentralAwningPostSize = 0.11f;
    public const int FairCentralAwningPennantCount = 7;
    public const float FairUpgradeWorkZ = 4.20f;
    public const float FairUpgradeWorkerOffsetX = 1.05f;
    public const float FairPoleHeight = 3.45f;
    public const float FairPoleRadius = 0.055f;
    public const int FairPennantCount = 11;
    public const float FairPennantWidth = 0.24f;
    public const float FairPennantHeight = 0.34f;
    public const float FairKeeperOffsetZ = -0.25f;
    public static Vector3 FairUpgradeWorkCenter => new Vector3(0f, 0f, FairUpgradeWorkZ);

    public static Vector2[] FairStallCenters(int level) => level switch
    {
        <= 1 => new[]
        {
            new Vector2(-FairStallOffsetX, FairStallFrontRowZ),
            new Vector2( FairStallOffsetX, FairStallFrontRowZ),
            new Vector2(-FairStallOffsetX, FairStallBackRowZ),
            new Vector2( FairStallOffsetX, FairStallBackRowZ),
        },
        2 => new[]
        {
            new Vector2(-FairStallStepX, FairStallFrontRowZ),
            new Vector2( 0f,             FairStallFrontRowZ),
            new Vector2( FairStallStepX, FairStallFrontRowZ),
            new Vector2(-FairStallStepX, FairStallBackRowZ),
            new Vector2( 0f,             FairStallBackRowZ),
            new Vector2( FairStallStepX, FairStallBackRowZ),
        },
        _ => new[]
        {
            new Vector2(-FairStallStepX,       FairLevel3FrontRowZ),
            new Vector2( 0f,                   FairLevel3FrontRowZ),
            new Vector2( FairStallStepX,       FairLevel3FrontRowZ),
            new Vector2(-FairLevel3MidOffsetX, FairLevel3MidRowZ),
            new Vector2( FairLevel3MidOffsetX, FairLevel3MidRowZ),
            new Vector2(-FairStallStepX,       FairLevel3BackRowZ),
            new Vector2( 0f,                   FairLevel3BackRowZ),
            new Vector2( FairStallStepX,       FairLevel3BackRowZ),
        },
    };

    // TrainingGround constants
    public const float TrainingFloorSize = 10.0f;
    public const float TrainingFloorHeight = 0.04f;
    public const float TrainingFenceOffset = 4.70f;
    public const float TrainingFencePostSize = 0.14f;
    public const float TrainingFencePostHeight = 1.15f;
    public const float TrainingGatePostSize = 0.18f;
    public const float TrainingGatePostHeight = 1.65f;
    public const float TrainingGateWidth = 2.40f;
    public const float TrainingRingSize = 4.00f;
    public const float TrainingRingCenterZ = 0.35f;
    public const float TrainingRingPostSize = 0.13f;
    public const float TrainingRingPostHeight = 1.05f;
    public const float TrainingRingRopeRadius = 0.022f;
    public const int TrainingDummyCount = 3;
    public const float TrainingDummySpacingX = 2.25f;
    public const float TrainingDummyZ = -3.45f;
    public const float TrainingDummyHeight = 1.90f;
    public const float TrainingDummyArmSpan = 1.16f;
    public const float TrainingRackX = -3.65f;
    public const float TrainingRackZ = 0.40f;
    public const float TrainingRackWidth = 1.80f;
    public const float TrainingRackHeight = 1.32f;
    public const int TrainingSwordCount = 4;

    // Temple constants
    public const float TemplePlatformWidth = 8.80f;
    public const float TemplePlatformDepth = 8.20f;
    public const float TemplePlatformCenterZ = -0.30f;
    public const float TemplePlatformHeight = 0.56f;
    public const int TempleStepCount = 3;
    public const float TempleStepDepth = 0.32f;
    public const float TempleStepWidth = 4.20f;
    public const float TempleNaveWidth = 7.80f;
    public const float TempleNaveDepth = 5.80f;
    public const float TempleNaveCenterZ = -1.20f;
    public const float TempleNaveWallHeight = 4.44f;
    public const float TempleRoofPitchDeg = 28f;
    public const float TempleRoofOverhang = 0.28f;
    public const float TempleRoofThickness = 0.16f;
    public const int TempleColumnCount = 4;
    public const float TempleColumnZ = 3.32f;
    public const float TempleColumnRadius = 0.20f;
    public const float TempleColumnHeight = 3.54f;
    public const float TemplePorchBeamHeight = 0.32f;
    public const float TempleDoorWidth = 1.90f;
    public const float TempleDoorHeight = 3.15f;
    public const int TempleLampCount = 7;
    public const float TempleLampSpanX = 6.00f;
    public const float TempleLampZ = 3.68f;
    public const float TempleLampWidth = 0.18f;
    public const float TempleLampHeight = 0.26f;
    public const float TempleTowerZ = -2.45f;
    public const float TempleTowerSize = 1.44f;
    public const float TempleTowerBaseTopY = 7.75f;
    public const float TempleBelfryHeight = 0.92f;
    public const float TempleSpireHeight = 1.55f;

    // Under-construction constants
    public const float BuildFoundationOffset = 4.35f;
    public const float BuildFoundationBlockW = 0.82f;
    public const float BuildFoundationBlockH = 0.28f;
    public const float BuildFoundationBlockD = 0.44f;
    public const float BuildCornerStoneSize = 0.56f;
    public const float BuildCornerStoneHeight = 0.36f;
    public const float BuildEntranceGap = 2.40f;
    public const float BuildScaffoldWidth = 5.20f;
    public const float BuildScaffoldDepth = 4.20f;
    public const float BuildScaffoldCenterZ = -0.45f;
    public const float BuildScaffoldHeight = 3.10f;
    public const float BuildScaffoldPostSize = 0.16f;
    public const float BuildPlankPileX = -2.35f;
    public const float BuildPlankPileZ = 2.85f;
    public const float BuildStonePileX = 2.35f;
    public const float BuildStonePileZ = 2.85f;

    static readonly Color GrassColor = new Color(0.28f, 0.49f, 0.21f);
    static readonly Color HedgeColor = new Color(0.19f, 0.37f, 0.15f);
    static readonly Color LeafLightColor = new Color(0.32f, 0.54f, 0.22f);
    static readonly Color WaterColor = new Color(0.24f, 0.50f, 0.66f);
    static readonly Color SandColor = new Color(0.77f, 0.66f, 0.46f);
    static readonly Color SandRingColor = new Color(0.83f, 0.73f, 0.53f);
    static readonly Color LinenColor = new Color(0.84f, 0.76f, 0.60f);
    static readonly Color StrawColor = new Color(0.82f, 0.70f, 0.40f);
    static readonly Color LeatherColor = new Color(0.32f, 0.19f, 0.11f);
    static readonly Color WorkPadColor = new Color(0.50f, 0.42f, 0.31f);

    static readonly Color[] FairClothColors =
    {
        new Color(0.72f, 0.16f, 0.14f),
        new Color(0.16f, 0.32f, 0.64f),
        new Color(0.18f, 0.48f, 0.24f),
        new Color(0.84f, 0.58f, 0.14f),
        new Color(0.48f, 0.18f, 0.54f),
        new Color(0.14f, 0.50f, 0.52f),
    };

    static Vector2 V(float r, float y) => new Vector2(r, y);

    public static string SpanishName(GuildSiteKind kind, bool underConstruction)
    {
        if (underConstruction) return "Obra del gremio";
        return kind switch
        {
            GuildSiteKind.Park => "Parque",
            GuildSiteKind.Fair => "Feria",
            GuildSiteKind.TrainingGround => "Campo de entrenamiento",
            GuildSiteKind.Temple => "Templo",
            _ => "Obra del gremio",
        };
    }

    public static GameObject Build(GuildSiteKind kind, bool underConstruction, FurnitureStyle style, int seed, int level = 1, bool upgrading = false)
    {
        style ??= FurnitureStyle.FromSeed(seed);
        var k = new FurnitureKit(seed, style);
        string name = SpanishName(kind, underConstruction);
        var colliders = new List<(Vector3 center, Vector3 size)>();

        if (underConstruction)
        {
            BuildUnderConstruction(k, colliders);
        }
        else
        {
            switch (kind)
            {
                case GuildSiteKind.Park:
                    BuildPark(k, colliders);
                    break;
                case GuildSiteKind.Fair:
                    BuildFair(k, colliders, level, upgrading);
                    break;
                case GuildSiteKind.TrainingGround:
                    BuildTrainingGround(k, colliders);
                    break;
                case GuildSiteKind.Temple:
                    BuildTemple(k, colliders);
                    break;
            }
        }

        var go = k.Build(name);
        for (int i = 0; i < colliders.Count; i++)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = colliders[i].center;
            box.size = colliders[i].size;
        }
        return go;
    }

    // ---------- 1. Park ----------

    static void BuildPark(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders)
    {
        var s = k.S;
        var grass = Furniture.Tinted(GrassColor, Furniture.Plaster, 1.6f, 0.05f);
        var hedge = Furniture.Tinted(HedgeColor, Furniture.Weave, 0.5f, 0.05f);
        var leafDark = Furniture.Tinted( Color.Lerp(HedgeColor, GrassColor, 0.45f), Furniture.Weave, 0.6f, 0.05f);
        var leafLight = Furniture.Tinted(LeafLightColor, Furniture.Weave, 0.6f, 0.05f);
        var water = Furniture.Plain(WaterColor, 0.08f, 0.85f);

        // Thin grass patch at y = 0..0.04 m.
        k.Box(grass, new Vector3(0f, ParkFloorHeight * 0.5f, 0f), new Vector3(ParkFloorSize, ParkFloorHeight, ParkFloorSize));

        // Low hedge border open on the +Z entrance side, with taller corner and gate pillars so faces never overlap.
        const float baseY = 0.02f;
        float hedgeMidY = baseY + ParkHedgeHeight * 0.5f;
        float bushMidY = baseY + ParkCornerBushHeight * 0.5f;
        float span = 2f * ParkHedgeOffset - ParkCornerBushSize - 0.04f;
        float halfGap = ParkEntranceGap * 0.5f;
        float gatePostX = halfGap + ParkCornerBushSize * 0.5f;
        float frontWingMinX = gatePostX + ParkCornerBushSize * 0.5f + 0.02f;
        float frontWingMaxX = ParkHedgeOffset - ParkCornerBushSize * 0.5f - 0.02f;
        float frontWingLen = frontWingMaxX - frontWingMinX;
        float frontWingMidX = (frontWingMinX + frontWingMaxX) * 0.5f;

        // 4 corner hedge pillars and 2 entrance hedge pillars.
        foreach (float sx in new[] { -1f, 1f })
        {
            foreach (float sz in new[] { -1f, 1f })
                k.Box(hedge, new Vector3(sx * ParkHedgeOffset, bushMidY, sz * ParkHedgeOffset),
                    new Vector3(ParkCornerBushSize, ParkCornerBushHeight, ParkCornerBushSize));

            k.Box(hedge, new Vector3(sx * gatePostX, bushMidY, ParkHedgeOffset),
                new Vector3(ParkCornerBushSize, ParkCornerBushHeight, ParkCornerBushSize));
            k.Box(hedge, new Vector3(sx * frontWingMidX, hedgeMidY, ParkHedgeOffset),
                new Vector3(frontWingLen, ParkHedgeHeight, ParkHedgeThickness));

            // Left and right hedge runs.
            k.Box(hedge, new Vector3(sx * ParkHedgeOffset, hedgeMidY, 0f),
                new Vector3(ParkHedgeThickness, ParkHedgeHeight, span));

            colliders.Add((new Vector3(sx * ParkHedgeOffset, hedgeMidY, 0f),
                new Vector3(ParkHedgeThickness, ParkHedgeHeight, 2f * ParkHedgeOffset)));
            colliders.Add((new Vector3(sx * ((halfGap + ParkHedgeOffset) * 0.5f), hedgeMidY, ParkHedgeOffset),
                new Vector3(ParkHedgeOffset - halfGap, ParkHedgeHeight, ParkHedgeThickness)));
        }

        // Back hedge run (-Z).
        k.Box(hedge, new Vector3(0f, hedgeMidY, -ParkHedgeOffset),
            new Vector3(span, ParkHedgeHeight, ParkHedgeThickness));
        colliders.Add((new Vector3(0f, hedgeMidY, -ParkHedgeOffset),
            new Vector3(2f * ParkHedgeOffset, ParkHedgeHeight, ParkHedgeThickness)));

        // 4 trees in the four quadrants (trunk + 2 or 3 leafy crowns).
        for (int i = 0; i < ParkTreeCount; i++)
        {
            float sx = (i & 1) == 0 ? -1f : 1f;
            float sz = (i & 2) == 0 ? -1f : 1f;
            float tx = sx * ParkTreeOffsetX + k.Range(-0.14f, 0.14f);
            float tz = sz * ParkTreeOffsetZ + k.Range(-0.14f, 0.14f);
            int crowns = k.Int(2, 3);
            float trunkH = ParkTreeTrunkHeight + k.Range(-0.12f, 0.15f);

            k.Rod(s.DarkWood, new Vector3(tx, baseY, tz), new Vector3(tx, trunkH, tz), ParkTreeTrunkRadius);
            k.Ball(leafDark, new Vector3(tx, trunkH + 0.25f, tz),
                new Vector3(ParkTreeMainCrownW, ParkTreeMainCrownH, ParkTreeMainCrownW));
            k.Ball(leafLight, new Vector3(tx - sx * 0.24f, trunkH + 0.72f, tz - sz * 0.20f),
                new Vector3(ParkTreeTopCrownW, ParkTreeTopCrownH, ParkTreeTopCrownW));
            if (crowns == 3)
            {
                k.Ball(leafDark, new Vector3(tx + sx * 0.28f, trunkH + 0.48f, tz + sz * 0.24f),
                    new Vector3(ParkTreeSideCrownW, ParkTreeSideCrownH, ParkTreeSideCrownW));
            }
        }

        // 2 benches facing the central fountain.
        foreach (float sx in new[] { -1f, 1f })
        {
            Vector3 benchAt = new Vector3(sx * ParkBenchOffsetX, 0f, 0f);
            float yaw = sx < 0f ? 90f : -90f;
            ParkBench(k, benchAt, yaw);
            colliders.Add((new Vector3(sx * ParkBenchOffsetX, ParkBenchBackHeight * 0.5f, 0f),
                new Vector3(ParkBenchDepth + 0.10f, ParkBenchBackHeight, ParkBenchLength)));
        }

        // Small round stone fountain in the middle.
        float rOut = ParkFountainOuterRadius;
        float rIn = ParkFountainInnerRadius;
        float rimH = ParkFountainRimHeight;
        k.Shape(s.Stone, k.Temp(Lathe(new[]
        {
            V(rOut, baseY),
            V(rOut, rimH - 0.08f),
            V(rOut + 0.06f, rimH - 0.05f),
            V(rOut + 0.06f, rimH),
            V(rIn, rimH),
            V(rIn, 0.22f),
        }, 18)), Vector3.zero);

        k.Shape(water, k.Temp(Lathe(new[]
        {
            V(rIn - 0.02f, 0.24f),
            V(rIn - 0.02f, rimH - 0.12f),
        }, 18)), Vector3.zero);

        k.Shape(s.Stone, k.Temp(Lathe(new[]
        {
            V(0.32f, 0.20f),
            V(0.22f, 0.36f),
            V(0.19f, 1.10f),
            V(0.54f, 1.24f),
            V(0.56f, 1.32f),
            V(0.18f, 1.32f),
            V(0.14f, 1.54f),
            V(0.05f, ParkFountainColumnHeight),
        }, 14)), Vector3.zero);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.17f, 1.46f), V(0.17f, 1.50f) }, 12)), Vector3.zero);

        colliders.Add((new Vector3(0f, ParkFountainColumnHeight * 0.5f, 0f),
            new Vector3(rOut * 2f, ParkFountainColumnHeight, rOut * 2f)));
    }

    static void ParkBench(FurnitureKit k, Vector3 at, float yaw)
    {
        var s = k.S;
        k.Push(at, yaw);
        const float plankT = 0.05f;
        const float legW = 0.07f;
        float legH = ParkBenchSeatHeight - plankT;
        float legX = ParkBenchLength * 0.5f - 0.16f;
        float plankD = (ParkBenchDepth - 0.03f) * 0.5f;

        foreach (float sz in new[] { -1f, 1f })
        {
            k.Box(s.Wood, new Vector3(0f, ParkBenchSeatHeight - plankT * 0.5f, sz * (plankD * 0.5f + 0.015f)),
                new Vector3(ParkBenchLength, plankT, plankD));
        }

        foreach (float sx in new[] { -1f, 1f })
        {
            k.Box(s.DarkWood, new Vector3(sx * legX, 0.02f + (legH - 0.02f) * 0.5f, 0f),
                new Vector3(legW, legH - 0.02f, ParkBenchDepth - 0.06f));
            float backPostH = ParkBenchBackHeight - ParkBenchSeatHeight;
            k.Box(s.DarkWood, new Vector3(sx * legX, ParkBenchSeatHeight + backPostH * 0.5f, -ParkBenchDepth * 0.5f + 0.03f),
                new Vector3(0.05f, backPostH, 0.05f));
        }
        k.Box(s.Wood, new Vector3(0f, ParkBenchBackHeight - 0.10f, -ParkBenchDepth * 0.5f - 0.015f),
            new Vector3(ParkBenchLength - 0.06f, 0.14f, 0.04f));
        k.Pop();
    }

    // ---------- 2. Fair ----------

    static void BuildFair(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders, int level, bool upgrading)
    {
        var s = k.S;
        var linen = Furniture.Tinted(LinenColor, Furniture.Weave, 0.35f, 0.05f);
        var rope = Furniture.Plain(LinenColor);

        // Shuffle cloth palette by seed so adjacent stalls use distinct colors.
        var colorOrder = new List<int>(FairClothColors.Length);
        for (int i = 0; i < FairClothColors.Length; i++) colorOrder.Add(i);
        for (int i = colorOrder.Count - 1; i > 0; i--)
        {
            int j = k.Int(0, i);
            (colorOrder[i], colorOrder[j]) = (colorOrder[j], colorOrder[i]);
        }

        Vector2[] centers = FairStallCenters(level);
        for (int i = 0; i < centers.Length; i++)
        {
            var cloth = Furniture.Tinted(FairClothColors[colorOrder[i % colorOrder.Count]], Furniture.Weave, 0.4f, 0.05f);
            Vector3 at = new Vector3(centers[i].x, 0f, centers[i].y);
            FairStall(k, at, cloth, linen);
            colliders.Add((at + new Vector3(0f, FairStallBackHeight * 0.5f, 0f),
                new Vector3(FairStallWidth, FairStallBackHeight, FairStallDepth)));
        }

        // Crates and barrels positioned clear of the stalls for each level.
        if (level <= 1)
        {
            Crate(k, new Vector3(-4.15f, 0f, -0.10f), 14f, 0.72f, 0.62f, 0.68f);
            Crate(k, new Vector3(-4.15f, 0.62f, -0.10f), -8f, 0.50f, 0.44f, 0.48f);
            Barrel(k, new Vector3(-4.20f, 0f, 0.72f), 0.84f, 0.30f);
            colliders.Add((new Vector3(-4.18f, 0.55f, 0.26f), new Vector3(0.85f, 1.10f, 1.60f)));

            Barrel(k, new Vector3(4.18f, 0f, -0.45f), 0.86f, 0.31f);
            Crate(k, new Vector3(4.15f, 0f, 0.35f), -12f, 0.70f, 0.58f, 0.66f);
            colliders.Add((new Vector3(4.16f, 0.45f, -0.05f), new Vector3(0.85f, 0.90f, 1.55f)));

            Barrel(k, new Vector3(-0.48f, 0f, -3.75f), 0.88f, 0.32f);
            Barrel(k, new Vector3(0.22f, 0f, -3.82f), 0.80f, 0.28f);
            Crate(k, new Vector3(0.92f, 0f, -3.72f), 18f, 0.66f, 0.56f, 0.62f);
            colliders.Add((new Vector3(0.22f, 0.45f, -3.76f), new Vector3(2.10f, 0.90f, 0.85f)));
        }
        else
        {
            float backZ = level == 2 ? FairLevel2BackClusterZ : FairLevel3BackClusterZ;
            Crate(k, new Vector3(-3.35f, 0f, backZ), 12f, 0.70f, 0.58f, 0.64f);
            Crate(k, new Vector3(-3.35f, 0.58f, backZ), -8f, 0.48f, 0.42f, 0.46f);
            Barrel(k, new Vector3(-2.55f, 0f, backZ - 0.04f), 0.84f, 0.30f);
            colliders.Add((new Vector3(-2.95f, 0.52f, backZ), new Vector3(1.55f, 1.04f, 0.85f)));

            Barrel(k, new Vector3(-0.42f, 0f, backZ), 0.86f, 0.31f);
            Barrel(k, new Vector3(0.26f, 0f, backZ - 0.05f), 0.78f, 0.28f);
            colliders.Add((new Vector3(-0.08f, 0.45f, backZ), new Vector3(1.35f, 0.90f, 0.80f)));

            Crate(k, new Vector3(2.65f, 0f, backZ + 0.02f), -14f, 0.68f, 0.56f, 0.62f);
            Barrel(k, new Vector3(3.45f, 0f, backZ - 0.02f), 0.86f, 0.31f);
            colliders.Add((new Vector3(3.05f, 0.45f, backZ), new Vector3(1.50f, 0.90f, 0.85f)));
        }

        // String of small pennants between two poles near the entrance.
        float poleX = level <= 1 ? FairPoleOffsetX : level == 2 ? FairLevel2PoleOffsetX : FairLevel3PoleOffsetX;
        float poleZ = level <= 1 ? FairPoleZ : level == 2 ? FairLevel2PoleZ : FairLevel3PoleZ;
        Vector3 leftPole = new Vector3(-poleX, 0f, poleZ);
        Vector3 rightPole = new Vector3(poleX, 0f, poleZ);
        foreach (var pole in new[] { leftPole, rightPole })
        {
            k.Box(s.Stone, pole + new Vector3(0f, 0.08f, 0f), new Vector3(0.28f, 0.16f, 0.28f));
            k.Rod(s.DarkWood, pole + new Vector3(0f, 0.16f, 0f), pole + new Vector3(0f, FairPoleHeight, 0f), FairPoleRadius);
            k.Ball(s.Metal, pole + new Vector3(0f, FairPoleHeight + 0.05f, 0f), Vector3.one * 0.12f);
        }

        Vector3 ropeStart = leftPole + new Vector3(0f, FairPoleHeight - 0.18f, 0f);
        Vector3 ropeEnd = rightPole + new Vector3(0f, FairPoleHeight - 0.18f, 0f);
        k.Rod(rope, ropeStart, ropeEnd, 0.014f);

        var pennantMesh = k.Temp(Extrude(new[]
        {
            new Vector2(-FairPennantWidth * 0.5f, 0f),
            new Vector2(FairPennantWidth * 0.5f, 0f),
            new Vector2(0f, -FairPennantHeight),
        }, 0.008f));

        for (int i = 0; i < FairPennantCount; i++)
        {
            float t = (i + 1f) / (FairPennantCount + 1f);
            Vector3 p = Vector3.Lerp(ropeStart, ropeEnd, t);
            var flagCloth = Furniture.Tinted(FairClothColors[colorOrder[i % colorOrder.Count]], Furniture.Weave, 0.4f, 0.05f);
            k.Shape(flagCloth, pennantMesh, p + new Vector3(0f, -0.02f, 0f));
        }

        if (level >= 3)
            FairCentralAwning(k, colliders, colorOrder, linen, pennantMesh);

        if (upgrading)
            PlankPile(k, colliders, FairUpgradeWorkCenter, 4f, 0.85f);
    }

    static void FairCentralAwning(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders,
        List<int> colorOrder, Finish linen, Mesh pennantMesh)
    {
        var s = k.S;
        k.Push(new Vector3(0f, 0f, FairLevel3MidRowZ), 0f);

        float postX = FairCentralAwningWidth * 0.5f - 0.14f;
        float postZ = FairCentralAwningDepth * 0.5f - 0.12f;
        foreach (float sx in new[] { -1f, 1f })
        {
            foreach (float sz in new[] { -1f, 1f })
            {
                k.Box(s.Stone, new Vector3(sx * postX, 0.05f, sz * postZ), new Vector3(0.22f, 0.10f, 0.22f));
                k.Box(s.DarkWood, new Vector3(sx * postX, 0.10f + (FairCentralAwningEaveY - 0.10f) * 0.5f, sz * postZ),
                    new Vector3(FairCentralAwningPostSize, FairCentralAwningEaveY - 0.10f, FairCentralAwningPostSize));
                colliders.Add((new Vector3(sx * postX, FairCentralAwningEaveY * 0.5f, FairLevel3MidRowZ + sz * postZ),
                    new Vector3(0.24f, FairCentralAwningEaveY, 0.24f)));
            }
            k.Box(s.Wood, new Vector3(sx * postX, FairCentralAwningEaveY - 0.06f, 0f),
                new Vector3(0.08f, 0.10f, FairCentralAwningDepth - 0.08f));
        }
        foreach (float sz in new[] { -1f, 1f })
            k.Box(s.Wood, new Vector3(0f, FairCentralAwningEaveY - 0.06f, sz * postZ),
                new Vector3(FairCentralAwningWidth - 0.08f, 0.10f, 0.08f));

        float halfD = FairCentralAwningDepth * 0.5f;
        float rise = FairCentralAwningRidgeY - FairCentralAwningEaveY;
        float pitchDeg = Mathf.Atan2(rise, halfD) * Mathf.Rad2Deg;
        float slopeLen = Mathf.Sqrt(halfD * halfD + rise * rise) + 0.08f;
        float slopeMidY = (FairCentralAwningEaveY + FairCentralAwningRidgeY) * 0.5f + 0.03f;
        float slopeMidZ = halfD * 0.5f + 0.02f;
        float stripW = FairCentralAwningWidth / FairAwningStripeCount;

        for (int i = 0; i < FairAwningStripeCount; i++)
        {
            float cx = -FairCentralAwningWidth * 0.5f + (i + 0.5f) * stripW;
            Finish f = i % 2 == 0
                ? Furniture.Tinted(FairClothColors[colorOrder[i % colorOrder.Count]], Furniture.Weave, 0.4f, 0.05f)
                : linen;
            foreach (float sz in new[] { -1f, 1f })
                k.Box(f, new Vector3(cx, slopeMidY, sz * slopeMidZ),
                    new Vector3(stripW - 0.004f, FairAwningThickness, slopeLen),
                    new Vector3(sz * pitchDeg, 0f, 0f));
        }
        k.Box(s.DarkWood, new Vector3(0f, FairCentralAwningRidgeY + 0.04f, 0f),
            new Vector3(FairCentralAwningWidth + 0.08f, 0.08f, 0.10f));

        for (int i = 0; i < FairCentralAwningPennantCount; i++)
        {
            float t = (i + 1f) / (FairCentralAwningPennantCount + 1f);
            float px = Mathf.Lerp(-FairCentralAwningWidth * 0.44f, FairCentralAwningWidth * 0.44f, t);
            var flagCloth = Furniture.Tinted(FairClothColors[colorOrder[i % colorOrder.Count]], Furniture.Weave, 0.4f, 0.05f);
            k.Shape(flagCloth, pennantMesh, new Vector3(px, FairCentralAwningEaveY - 0.02f, halfD + 0.04f));
            k.Shape(flagCloth, pennantMesh, new Vector3(px, FairCentralAwningEaveY - 0.02f, -halfD - 0.04f));
        }

        k.Pop();
    }

    static void FairStall(FurnitureKit k, Vector3 at, Finish cloth, Finish stripe)
    {
        var s = k.S;
        k.Push(at, 0f);

        float postX = FairStallWidth * 0.5f - FairStallPostSize * 0.5f;
        float postZ = FairStallDepth * 0.5f - FairStallPostSize * 0.5f;

        // Four corner posts: taller at the back (-Z), lower at the front (+Z).
        foreach (float sx in new[] { -1f, 1f })
        {
            k.Box(s.DarkWood, new Vector3(sx * postX, FairStallFrontHeight * 0.5f, postZ),
                new Vector3(FairStallPostSize, FairStallFrontHeight, FairStallPostSize));
            k.Box(s.DarkWood, new Vector3(sx * postX, FairStallBackHeight * 0.5f, -postZ),
                new Vector3(FairStallPostSize, FairStallBackHeight, FairStallPostSize));
            k.Beam(s.Wood, new Vector3(sx * postX, FairStallBackHeight - 0.08f, -postZ + 0.06f),
                new Vector3(sx * postX, FairStallFrontHeight - 0.08f, postZ - 0.06f), 0.06f, 0.07f);
        }

        // Front counter between the front posts, with an overhanging dark-wood top.
        float counterBodyW = FairStallWidth - 2f * FairStallPostSize - 0.04f;
        float counterBodyH = FairCounterHeight - 0.06f;
        float counterZ = postZ - FairCounterDepth * 0.5f + 0.06f;
        k.Box(s.Wood, new Vector3(0f, counterBodyH * 0.5f, counterZ),
            new Vector3(counterBodyW, counterBodyH, FairCounterDepth - 0.08f));
        k.Box(s.DarkWood, new Vector3(0f, FairCounterHeight - 0.03f, counterZ),
            new Vector3(FairStallWidth + 0.08f, 0.06f, FairCounterDepth));

        // Display goods on the counter top.
        k.Box(cloth, new Vector3(-0.62f, FairCounterHeight + 0.05f, counterZ), new Vector3(0.42f, 0.10f, 0.30f));
        k.Box(stripe, new Vector3(-0.14f, FairCounterHeight + 0.04f, counterZ + 0.03f), new Vector3(0.36f, 0.08f, 0.28f));
        k.Box(s.Wood, new Vector3(0.52f, FairCounterHeight + 0.08f, counterZ - 0.02f), new Vector3(0.44f, 0.16f, 0.30f));

        // Sloped striped awning built from alternating side-by-side cloth strips (no coplanar overlap).
        float drop = FairStallBackHeight - FairStallFrontHeight;
        float pitchDeg = Mathf.Atan2(drop, FairStallDepth) * Mathf.Rad2Deg;
        float midY = (FairStallBackHeight + FairStallFrontHeight) * 0.5f + 0.07f;
        float stripW = FairAwningWidth / FairAwningStripeCount;

        for (int i = 0; i < FairAwningStripeCount; i++)
        {
            float cx = -FairAwningWidth * 0.5f + (i + 0.5f) * stripW;
            Finish f = i % 2 == 0 ? cloth : stripe;
            k.Box(f, new Vector3(cx, midY, 0f),
                new Vector3(stripW - 0.004f, FairAwningThickness, FairAwningDepth),
                new Vector3(pitchDeg, 0f, 0f));
        }

        // Front valance strip hanging at the awning's front edge (+Z).
        float frontEdgeZ = FairAwningDepth * 0.5f * Mathf.Cos(pitchDeg * Mathf.Deg2Rad);
        float frontEdgeY = midY - FairAwningDepth * 0.5f * Mathf.Sin(pitchDeg * Mathf.Deg2Rad) - 0.07f;
        k.Box(cloth, new Vector3(0f, frontEdgeY, frontEdgeZ + 0.02f),
            new Vector3(FairAwningWidth, 0.11f, 0.025f));

        k.Pop();
    }

    static void Crate(FurnitureKit k, Vector3 at, float yaw, float w, float h, float d)
    {
        var s = k.S;
        const float b = 0.05f;
        k.Push(at, yaw);
        k.Box(s.Wood, new Vector3(0f, h * 0.5f, 0f), new Vector3(w - 0.04f, h - 0.04f, d - 0.04f));
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(s.DarkWood, new Vector3(sx * (w * 0.5f - b * 0.5f), h * 0.5f, sz * (d * 0.5f - b * 0.5f)),
                    new Vector3(b, h, b));
        k.Pop();
    }

    static void Barrel(FurnitureKit k, Vector3 at, float h, float r)
    {
        var s = k.S;
        var profile = new[]
        {
            V(r * 0.90f, 0f),
            V(r, h * 0.25f),
            V(r * 1.06f, h * 0.50f),
            V(r, h * 0.75f),
            V(r * 0.90f, h),
        };
        k.Shape(s.Wood, k.Temp(Lathe(profile, 14, true)), at);
        foreach (float t in new[] { 0.18f, 0.82f })
        {
            float y = h * t;
            k.Shape(s.Metal, k.Temp(Lathe(new[] { V(r * 1.03f, y - 0.02f), V(r * 1.03f, y + 0.02f) }, 14, true)), at);
        }
    }

    // ---------- 3. TrainingGround ----------

    static void BuildTrainingGround(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders)
    {
        var s = k.S;
        var sand = Furniture.Tinted(SandColor, Furniture.Plaster, 1.5f, 0.05f);
        var ringSand = Furniture.Tinted(SandRingColor, Furniture.Plaster, 1.2f, 0.05f);
        var straw = Furniture.Tinted(StrawColor, Furniture.Weave, 0.35f, 0.05f);
        var rope = Furniture.Plain(LinenColor);
        var leather = Furniture.Plain(LeatherColor, 0f, 0.25f);

        // Packed sand floor at y = 0..0.04 m.
        k.Box(sand, new Vector3(0f, TrainingFloorHeight * 0.5f, 0f),
            new Vector3(TrainingFloorSize, TrainingFloorHeight, TrainingFloorSize));

        // Wooden fence around the perimeter with an open gate on +Z.
        BuildTrainingFence(k, colliders);

        // Roped square duel ring in the middle.
        float rHalf = TrainingRingSize * 0.5f;
        float rz = TrainingRingCenterZ;
        k.Box(ringSand, new Vector3(0f, 0.045f, rz), new Vector3(TrainingRingSize - 0.22f, 0.05f, TrainingRingSize - 0.22f));

        Vector3[] ringCorners =
        {
            new Vector3(-rHalf, 0f, rz - rHalf),
            new Vector3( rHalf, 0f, rz - rHalf),
            new Vector3( rHalf, 0f, rz + rHalf),
            new Vector3(-rHalf, 0f, rz + rHalf),
        };

        for (int i = 0; i < 4; i++)
        {
            Vector3 c = ringCorners[i];
            Vector3 next = ringCorners[(i + 1) % 4];
            k.Box(s.DarkWood, c + new Vector3(0f, 0.02f + TrainingRingPostHeight * 0.5f, 0f),
                new Vector3(TrainingRingPostSize, TrainingRingPostHeight, TrainingRingPostSize));
            k.Box(s.Metal, c + new Vector3(0f, 0.02f + TrainingRingPostHeight + 0.02f, 0f),
                new Vector3(TrainingRingPostSize + 0.03f, 0.04f, TrainingRingPostSize + 0.03f));

            foreach (float ropeY in new[] { 0.50f, 0.88f })
                k.Rod(rope, c + new Vector3(0f, ropeY, 0f), next + new Vector3(0f, ropeY, 0f), TrainingRingRopeRadius);
        }

        // 3 training dummies (post, crossbar arms, straw sack body and head).
        for (int i = 0; i < TrainingDummyCount; i++)
        {
            float dx = (i - 1) * TrainingDummySpacingX;
            Vector3 dummyAt = new Vector3(dx, 0f, TrainingDummyZ);
            TrainingDummy(k, dummyAt, straw, leather);
            colliders.Add((dummyAt + new Vector3(0f, TrainingDummyHeight * 0.5f, 0f),
                new Vector3(TrainingDummyArmSpan, TrainingDummyHeight, 0.55f)));
        }

        // Weapon rack with wooden swords.
        Vector3 rackAt = new Vector3(TrainingRackX, 0f, TrainingRackZ);
        TrainingWeaponRack(k, rackAt, 90f);
        colliders.Add((rackAt + new Vector3(0f, TrainingRackHeight * 0.5f, 0f),
            new Vector3(0.55f, TrainingRackHeight, TrainingRackWidth)));
    }

    static void BuildTrainingFence(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders)
    {
        var s = k.S;
        float ext = TrainingFenceOffset;
        float halfGate = TrainingGateWidth * 0.5f;
        const float baseY = 0.02f;
        float postMidY = baseY + TrainingFencePostHeight * 0.5f;
        float gateMidY = baseY + TrainingGatePostHeight * 0.5f;

        // Corner and intermediate posts along back (-Z), left (-X), right (+X).
        float[] grid = { -ext, -ext * 0.5f, 0f, ext * 0.5f, ext };
        for (int i = 0; i < grid.Length; i++)
        {
            // Back posts
            k.Box(s.DarkWood, new Vector3(grid[i], postMidY, -ext),
                new Vector3(TrainingFencePostSize, TrainingFencePostHeight, TrainingFencePostSize));
            // Left and right intermediate posts (skip corners already drawn)
            if (i > 0 && i < grid.Length - 1)
            {
                foreach (float sx in new[] { -1f, 1f })
                    k.Box(s.DarkWood, new Vector3(sx * ext, postMidY, grid[i]),
                        new Vector3(TrainingFencePostSize, TrainingFencePostHeight, TrainingFencePostSize));
            }
        }

        // Front corners and taller gate posts on +Z.
        foreach (float sx in new[] { -1f, 1f })
        {
            k.Box(s.DarkWood, new Vector3(sx * ext, postMidY, ext),
                new Vector3(TrainingFencePostSize, TrainingFencePostHeight, TrainingFencePostSize));
            k.Box(s.DarkWood, new Vector3(sx * halfGate, gateMidY, ext),
                new Vector3(TrainingGatePostSize, TrainingGatePostHeight, TrainingGatePostSize));
            k.Box(s.Metal, new Vector3(sx * halfGate, baseY + TrainingGatePostHeight + 0.03f, ext),
                new Vector3(TrainingGatePostSize + 0.04f, 0.06f, TrainingGatePostSize + 0.04f));
        }

        // Horizontal rails (thinner than posts so faces never coincide).
        float fullRailLen = 2f * ext - TrainingFencePostSize - 0.02f;
        float frontWingMinX = halfGate + TrainingGatePostSize * 0.5f + 0.01f;
        float frontWingMaxX = ext - TrainingFencePostSize * 0.5f - 0.01f;
        float frontWingLen = frontWingMaxX - frontWingMinX;
        float frontWingMidX = (frontWingMinX + frontWingMaxX) * 0.5f;

        foreach (float railY in new[] { 0.44f, 0.88f })
        {
            k.Box(s.Wood, new Vector3(0f, railY, -ext), new Vector3(fullRailLen, 0.09f, 0.05f));
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Box(s.Wood, new Vector3(sx * ext, railY, 0f), new Vector3(0.05f, 0.09f, fullRailLen));
                k.Box(s.Wood, new Vector3(sx * frontWingMidX, railY, ext), new Vector3(frontWingLen, 0.09f, 0.05f));
            }
        }

        // Fence colliders leaving the +Z gate walkable.
        colliders.Add((new Vector3(0f, postMidY, -ext), new Vector3(2f * ext, TrainingFencePostHeight, 0.20f)));
        foreach (float sx in new[] { -1f, 1f })
        {
            colliders.Add((new Vector3(sx * ext, postMidY, 0f), new Vector3(0.20f, TrainingFencePostHeight, 2f * ext)));
            colliders.Add((new Vector3(sx * ((halfGate + ext) * 0.5f), postMidY, ext),
                new Vector3(ext - halfGate, TrainingFencePostHeight, 0.20f)));
        }
    }

    static void TrainingDummy(FurnitureKit k, Vector3 at, Finish straw, Finish leather)
    {
        var s = k.S;
        k.Push(at, 0f);

        // Crossed base timbers at distinct heights so they do not flicker.
        k.Box(s.DarkWood, new Vector3(0f, 0.07f, 0f), new Vector3(0.76f, 0.06f, 0.14f));
        k.Box(s.DarkWood, new Vector3(0f, 0.13f, 0f), new Vector3(0.14f, 0.06f, 0.76f));

        // Central vertical post and crossbar arms.
        k.Rod(s.DarkWood, new Vector3(0f, 0.16f, 0f), new Vector3(0f, TrainingDummyHeight, 0f), 0.06f);
        float halfArm = TrainingDummyArmSpan * 0.5f;
        k.Rod(s.Wood, new Vector3(-halfArm, 1.32f, 0f), new Vector3(halfArm, 1.32f, 0f), 0.045f);
        foreach (float sx in new[] { -1f, 1f })
            k.Rod(straw, new Vector3(sx * (halfArm - 0.18f), 1.32f, 0f), new Vector3(sx * (halfArm - 0.03f), 1.32f, 0f), 0.065f);

        // Straw sack body with leather belt and straw sack head.
        k.Shape(straw, k.Temp(Lathe(new[]
        {
            V(0.18f, 0.68f),
            V(0.24f, 0.85f),
            V(0.22f, 1.15f),
            V(0.25f, 1.38f),
            V(0.16f, 1.48f),
        }, 12)), Vector3.zero);
        k.Shape(leather, k.Temp(Lathe(new[] { V(0.245f, 0.98f), V(0.245f, 1.05f) }, 12)), Vector3.zero);
        k.Ball(straw, new Vector3(0f, 1.68f, 0f), new Vector3(0.30f, 0.34f, 0.30f));

        k.Pop();
    }

    static void TrainingWeaponRack(FurnitureKit k, Vector3 at, float yaw)
    {
        var s = k.S;
        k.Push(at, yaw);

        float halfW = TrainingRackWidth * 0.5f - 0.08f;
        foreach (float sx in new[] { -1f, 1f })
        {
            k.Box(s.DarkWood, new Vector3(sx * halfW, 0.06f, 0f), new Vector3(0.10f, 0.06f, 0.48f));
            k.Box(s.DarkWood, new Vector3(sx * halfW, 0.09f + (TrainingRackHeight - 0.09f) * 0.5f, -0.08f),
                new Vector3(0.08f, TrainingRackHeight - 0.09f, 0.08f));
        }

        float barW = TrainingRackWidth - 0.24f;
        k.Box(s.Wood, new Vector3(0f, 0.18f, 0.04f), new Vector3(barW, 0.05f, 0.22f));
        k.Box(s.Wood, new Vector3(0f, 0.92f, -0.04f), new Vector3(barW, 0.07f, 0.06f));
        k.Box(s.DarkWood, new Vector3(0f, TrainingRackHeight + 0.03f, -0.08f), new Vector3(TrainingRackWidth, 0.06f, 0.14f));

        // Wooden practice swords resting in the rack.
        float span = barW - 0.22f;
        for (int i = 0; i < TrainingSwordCount; i++)
        {
            float sx = -span * 0.5f + (i + 0.5f) * (span / TrainingSwordCount);
            k.Push(new Vector3(sx, 0.22f, 0.03f), Quaternion.Euler(-8f, 0f, 0f));
            k.Box(s.Wood, new Vector3(0f, 0.38f, 0f), new Vector3(0.055f, 0.72f, 0.022f));
            k.Box(s.DarkWood, new Vector3(0f, 0.76f, 0f), new Vector3(0.22f, 0.04f, 0.045f));
            k.Rod(s.DarkWood, new Vector3(0f, 0.78f, 0f), new Vector3(0f, 0.94f, 0f), 0.020f);
            k.Ball(s.DarkWood, new Vector3(0f, 0.96f, 0f), Vector3.one * 0.055f);
            k.Pop();
        }

        k.Pop();
    }

    // ---------- 4. Temple ----------

    static void BuildTemple(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders)
    {
        var s = k.S;
        var lightStone = Furniture.Tinted(Color.Lerp(s.Stone.Material.color, Color.white, 0.22f), Furniture.Masonry, 1.5f, 0.12f);
        var lampGlow = Furniture.Glow(Furniture.WarmLight, 2.0f);

        // Stone platform (y = 0..0.56 m) and 3 steps on the +Z entrance side.
        k.Box(s.Stone, new Vector3(0f, TemplePlatformHeight * 0.5f, TemplePlatformCenterZ),
            new Vector3(TemplePlatformWidth, TemplePlatformHeight, TemplePlatformDepth));

        float frontPlatformZ = TemplePlatformCenterZ + TemplePlatformDepth * 0.5f;
        float stepRise = TemplePlatformHeight / (TempleStepCount + 1);
        for (int i = 0; i < TempleStepCount; i++)
        {
            float y0 = i * stepRise;
            float depth = (TempleStepCount - i) * TempleStepDepth;
            float width = TempleStepWidth - i * 0.18f;
            k.Box(lightStone, new Vector3(0f, y0 + stepRise * 0.5f, frontPlatformZ + depth * 0.5f),
                new Vector3(width, stepRise, depth));
        }

        // Solid nave body (~7.8 x 5.8 m, walls up to y = 5.0 m).
        float naveBottomY = TemplePlatformHeight;
        float naveTopY = naveBottomY + TempleNaveWallHeight;
        float naveMidY = (naveBottomY + naveTopY) * 0.5f;
        float naveFrontZ = TempleNaveCenterZ + TempleNaveDepth * 0.5f;
        float naveBackZ = TempleNaveCenterZ - TempleNaveDepth * 0.5f;

        k.Box(s.Stone, new Vector3(0f, naveMidY, TempleNaveCenterZ),
            new Vector3(TempleNaveWidth, TempleNaveWallHeight, TempleNaveDepth));

        // Corner pilasters and side buttresses (offset so no faces are coplanar with the nave walls).
        float pilasterH = TempleNaveWallHeight - 0.12f;
        float pilasterY = naveBottomY + pilasterH * 0.5f;
        foreach (float sx in new[] { -1f, 1f })
        {
            foreach (float sz in new[] { -1f, 1f })
            {
                k.Box(lightStone, new Vector3(sx * (TempleNaveWidth * 0.5f - 0.12f), pilasterY, TempleNaveCenterZ + sz * (TempleNaveDepth * 0.5f - 0.12f)),
                    new Vector3(0.42f, pilasterH, 0.42f));
            }

            // Side lancet windows along the nave.
            foreach (float wz in new[] { TempleNaveCenterZ - 1.45f, TempleNaveCenterZ + 1.45f })
            {
                k.Box(lightStone, new Vector3(sx * (TempleNaveWidth * 0.5f + 0.03f), naveBottomY + 2.35f, wz),
                    new Vector3(0.10f, 1.95f, 0.78f));
                k.Box(Furniture.WindowDark, new Vector3(sx * (TempleNaveWidth * 0.5f + 0.07f), naveBottomY + 2.35f, wz),
                    new Vector3(0.06f, 1.65f, 0.54f));
            }
        }

        // Pitched roof over the nave (ridge along Z, gables facing +Z and -Z).
        float halfSpanX = TempleNaveWidth * 0.5f + TempleRoofOverhang;
        float pitchRad = TempleRoofPitchDeg * Mathf.Deg2Rad;
        float roofRise = (TempleNaveWidth * 0.5f) * Mathf.Tan(pitchRad);
        float slopeLen = halfSpanX / Mathf.Cos(pitchRad);
        float roofLenZ = TempleNaveDepth + 2f * TempleRoofOverhang;

        foreach (float sx in new[] { -1f, 1f })
        {
            float midX = sx * halfSpanX * 0.5f;
            float midY = naveTopY + (roofRise - TempleRoofOverhang * Mathf.Tan(pitchRad)) * 0.5f + TempleRoofThickness * 0.5f;
            k.Box(s.Roof, new Vector3(midX, midY, TempleNaveCenterZ),
                new Vector3(slopeLen, TempleRoofThickness, roofLenZ),
                new Vector3(0f, 0f, -sx * TempleRoofPitchDeg));
        }
        k.Box(lightStone, new Vector3(0f, naveTopY + roofRise + TempleRoofThickness + 0.02f, TempleNaveCenterZ),
            new Vector3(0.32f, 0.16f, roofLenZ + 0.06f));

        // Front and back stone gables (inset by 4 cm in X so side faces do not overlap the nave walls).
        float gableHalfW = TempleNaveWidth * 0.5f - 0.04f;
        var gableMesh = k.Temp(Extrude(new[]
        {
            new Vector2(-gableHalfW, 0f),
            new Vector2( gableHalfW, 0f),
            new Vector2(0f, roofRise),
        }, 0.14f));
        k.Shape(s.Stone, gableMesh, new Vector3(0f, naveTopY, naveFrontZ - 0.14f));
        k.Shape(s.Stone, gableMesh, new Vector3(0f, naveTopY, naveBackZ + 0.14f));

        // Big door on the front wall (+Z) of the nave.
        float doorMidY = naveBottomY + TempleDoorHeight * 0.5f;
        k.Box(lightStone, new Vector3(0f, doorMidY + 0.08f, naveFrontZ + 0.08f),
            new Vector3(TempleDoorWidth + 0.44f, TempleDoorHeight + 0.16f, 0.20f));
        k.Box(s.DarkWood, new Vector3(0f, doorMidY, naveFrontZ + 0.16f),
            new Vector3(TempleDoorWidth, TempleDoorHeight, 0.10f));
        k.Box(s.Metal, new Vector3(0f, doorMidY, naveFrontZ + 0.22f),
            new Vector3(0.05f, TempleDoorHeight - 0.08f, 0.03f));
        foreach (float bandY in new[] { naveBottomY + 0.55f, naveBottomY + 1.60f, naveBottomY + 2.65f })
        {
            k.Box(s.Metal, new Vector3(0f, bandY, naveFrontZ + 0.22f),
                new Vector3(TempleDoorWidth - 0.12f, 0.06f, 0.025f));
        }
        foreach (float sx in new[] { -1f, 1f })
        {
            k.Shape(s.Metal, k.Temp(Ring(0.09f, 0.015f, 14)),
                new Vector3(sx * 0.26f, naveBottomY + 1.35f, naveFrontZ + 0.23f));
        }

        // 4 columns at the front porch supporting the porch entablature and roof.
        float[] colXs = { -2.85f, -0.95f, 0.95f, 2.85f };
        float colTopY = naveBottomY + TempleColumnHeight;
        var colProfile = new[]
        {
            V(TempleColumnRadius * 1.15f, 0f),
            V(TempleColumnRadius, 0.18f),
            V(TempleColumnRadius * 0.88f, TempleColumnHeight - 0.36f),
            V(TempleColumnRadius * 1.12f, TempleColumnHeight - 0.18f),
        };
        var colMesh = k.Temp(Lathe(colProfile, 14));

        for (int i = 0; i < TempleColumnCount; i++)
        {
            float cx = colXs[i];
            k.Box(lightStone, new Vector3(cx, naveBottomY + 0.10f, TempleColumnZ), new Vector3(0.54f, 0.20f, 0.54f));
            k.Shape(lightStone, colMesh, new Vector3(cx, naveBottomY + 0.20f, TempleColumnZ));
            k.Box(lightStone, new Vector3(cx, colTopY + 0.11f, TempleColumnZ), new Vector3(0.56f, 0.18f, 0.56f));
        }

        // Porch entablature beam and lower porch roof connecting to the nave front.
        float porchWidth = 6.60f;
        float porchDepth = TempleColumnZ + 0.32f - (naveFrontZ + 0.04f);
        float porchMidZ = (naveFrontZ + 0.04f + TempleColumnZ + 0.32f) * 0.5f;
        float beamBottomY = colTopY + 0.20f;
        k.Box(lightStone, new Vector3(0f, beamBottomY + TemplePorchBeamHeight * 0.5f, porchMidZ),
            new Vector3(porchWidth, TemplePorchBeamHeight, porchDepth));
        k.Box(s.Roof, new Vector3(0f, beamBottomY + TemplePorchBeamHeight + 0.16f, porchMidZ + 0.04f),
            new Vector3(porchWidth + 0.28f, 0.14f, porchDepth + 0.16f),
            new Vector3(8f, 0f, 0f));

        // 7 small lamps along the front porch (emissive warm material).
        float lampBaseY = beamBottomY + 0.14f;
        for (int i = 0; i < TempleLampCount; i++)
        {
            float lx = -TempleLampSpanX * 0.5f + i * (TempleLampSpanX / (TempleLampCount - 1));
            Vector3 lampPos = new Vector3(lx, lampBaseY, TempleLampZ);
            k.Box(s.Metal, lampPos + new Vector3(0f, 0.20f, -0.06f), new Vector3(0.05f, 0.05f, 0.16f));
            k.Box(s.Metal, lampPos + new Vector3(0f, TempleLampHeight * 0.5f + 0.025f, 0f),
                new Vector3(TempleLampWidth + 0.05f, 0.04f, TempleLampWidth + 0.05f));
            k.Box(lampGlow, lampPos, new Vector3(TempleLampWidth, TempleLampHeight, TempleLampWidth));
            k.Box(s.Metal, lampPos - new Vector3(0f, TempleLampHeight * 0.5f + 0.02f, 0f),
                new Vector3(TempleLampWidth + 0.03f, 0.035f, TempleLampWidth + 0.03f));
        }

        // Small bell tower and spire rising above the nave roof.
        float towerBottomY = naveTopY + roofRise * 0.55f;
        float towerH = TempleTowerBaseTopY - towerBottomY;
        k.Box(s.Stone, new Vector3(0f, towerBottomY + towerH * 0.5f, TempleTowerZ),
            new Vector3(TempleTowerSize, towerH, TempleTowerSize));
        k.Box(lightStone, new Vector3(0f, TempleTowerBaseTopY + 0.06f, TempleTowerZ),
            new Vector3(TempleTowerSize + 0.16f, 0.12f, TempleTowerSize + 0.16f));

        float belfryBaseY = TempleTowerBaseTopY + 0.12f;
        float belfryTopY = belfryBaseY + TempleBelfryHeight;
        float pillarOffset = TempleTowerSize * 0.5f - 0.11f;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(s.DarkWood, new Vector3(sx * pillarOffset, belfryBaseY + TempleBelfryHeight * 0.5f, TempleTowerZ + sz * pillarOffset),
                    new Vector3(0.16f, TempleBelfryHeight, 0.16f));

        // Bell hanging inside the belfry.
        k.Shape(s.Metal, k.Temp(Lathe(new[]
        {
            V(0.24f, belfryBaseY + 0.22f),
            V(0.18f, belfryBaseY + 0.34f),
            V(0.14f, belfryBaseY + 0.58f),
            V(0.05f, belfryBaseY + 0.68f),
        }, 12)), new Vector3(0f, 0f, TempleTowerZ));

        // 4-sided pyramidal spire with metal finial.
        k.Shape(s.Roof, k.Temp(Lathe(new[]
        {
            V(TempleTowerSize * 0.80f, belfryTopY),
            V(0.04f, belfryTopY + TempleSpireHeight),
        }, 4, true)), new Vector3(0f, 0f, TempleTowerZ), new Vector3(0f, 45f, 0f));
        k.Rod(s.Metal, new Vector3(0f, belfryTopY + TempleSpireHeight, TempleTowerZ),
            new Vector3(0f, belfryTopY + TempleSpireHeight + 0.38f, TempleTowerZ), 0.022f);
        k.Ball(s.Metal, new Vector3(0f, belfryTopY + TempleSpireHeight + 0.42f, TempleTowerZ), Vector3.one * 0.11f);

        // Solid collider for the temple body and porch (leaving the +Z entrance steps walkable).
        float bodyMinZ = naveBackZ - 0.15f;
        float bodyMaxZ = TempleColumnZ + 0.35f;
        colliders.Add((new Vector3(0f, naveTopY * 0.5f, (bodyMinZ + bodyMaxZ) * 0.5f),
            new Vector3(TempleNaveWidth + 0.20f, naveTopY, bodyMaxZ - bodyMinZ)));
    }

    // ---------- 5. Under Construction (any kind) ----------

    static void BuildUnderConstruction(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders)
    {
        var s = k.S;
        var dirt = Furniture.Tinted(WorkPadColor, Furniture.Plaster, 1.5f, 0.04f);

        // Work pad inside the foundation outline.
        k.Box(dirt, new Vector3(0f, 0.018f, 0f), new Vector3(8.20f, 0.036f, 8.20f));

        // Footprint outlined with foundation stones (open at the +Z entrance).
        float ext = BuildFoundationOffset;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(s.Stone, new Vector3(sx * ext, BuildCornerStoneHeight * 0.5f, sz * ext),
                    new Vector3(BuildCornerStoneSize, BuildCornerStoneHeight, BuildCornerStoneSize));

        const int sideBlocks = 7;
        float span = 2f * ext - BuildCornerStoneSize - 0.24f;
        float step = span / sideBlocks;
        float blockY = BuildFoundationBlockH * 0.5f;
        for (int i = 0; i < sideBlocks; i++)
        {
            float u = -span * 0.5f + (i + 0.5f) * step;
            // Back (-Z)
            k.Box(s.Stone, new Vector3(u, blockY, -ext),
                new Vector3(BuildFoundationBlockW, BuildFoundationBlockH, BuildFoundationBlockD));
            // Left (-X) and Right (+X)
            foreach (float sx in new[] { -1f, 1f })
                k.Box(s.Stone, new Vector3(sx * ext, blockY, u),
                    new Vector3(BuildFoundationBlockD, BuildFoundationBlockH, BuildFoundationBlockW));
            // Front (+Z), leaving the entrance open
            if (Mathf.Abs(u) > BuildEntranceGap * 0.5f + BuildFoundationBlockW * 0.5f)
            {
                k.Box(s.Stone, new Vector3(u, blockY, ext),
                    new Vector3(BuildFoundationBlockW, BuildFoundationBlockH, BuildFoundationBlockD));
            }
        }

        // Timber scaffold of posts and beams about 3 m high.
        float scHalfW = BuildScaffoldWidth * 0.5f;
        float scHalfD = BuildScaffoldDepth * 0.5f;
        float scZ = BuildScaffoldCenterZ;
        float[] postXs = { -scHalfW, 0f, scHalfW };
        float[] postZs = { scZ - scHalfD, scZ + scHalfD };
        const float footingH = 0.10f;
        float postH = BuildScaffoldHeight - footingH;

        foreach (float px in postXs)
            foreach (float pz in postZs)
            {
                k.Box(s.Stone, new Vector3(px, footingH * 0.5f, pz), new Vector3(0.32f, footingH, 0.32f));
                k.Box(s.DarkWood, new Vector3(px, footingH + postH * 0.5f, pz),
                    new Vector3(BuildScaffoldPostSize, postH, BuildScaffoldPostSize));
            }

        // Two levels of longitudinal and cross beams at distinct heights so they never overlap coplanar faces.
        foreach (float baseBeamY in new[] { 1.52f, 2.86f })
        {
            foreach (float pz in postZs)
                k.Box(s.Wood, new Vector3(0f, baseBeamY, pz),
                    new Vector3(BuildScaffoldWidth + 0.44f, 0.12f, 0.12f));

            float crossBeamY = baseBeamY + 0.14f;
            foreach (float px in postXs)
                k.Box(s.Wood, new Vector3(px, crossBeamY, scZ),
                    new Vector3(0.12f, 0.14f, BuildScaffoldDepth + 0.44f));
        }

        // Scaffold working platform planks and diagonal braces.
        const int deckPlanks = 4;
        float deckY = 1.76f;
        for (int i = 0; i < deckPlanks; i++)
        {
            float pz = scZ - 0.54f + i * 0.36f;
            k.Box(s.Planks, new Vector3(0f, deckY, pz), new Vector3(BuildScaffoldWidth + 0.20f, 0.06f, 0.30f));
        }

        foreach (float pz in postZs)
        {
            k.Beam(s.Wood, new Vector3(-scHalfW + 0.12f, 0.25f, pz), new Vector3(-0.12f, 1.44f, pz), 0.08f, 0.10f);
            k.Beam(s.Wood, new Vector3(scHalfW - 0.12f, 0.25f, pz), new Vector3(0.12f, 1.44f, pz), 0.08f, 0.10f);
        }

        colliders.Add((new Vector3(0f, BuildScaffoldHeight * 0.5f, scZ),
            new Vector3(BuildScaffoldWidth + 0.40f, BuildScaffoldHeight, BuildScaffoldDepth + 0.40f)));

        // Pile of planks.
        PlankPile(k, colliders, new Vector3(BuildPlankPileX, 0f, BuildPlankPileZ), 6f);

        // Pile of stones.
        Vector3 stoneCenter = new Vector3(BuildStonePileX, 0f, BuildStonePileZ);
        k.Push(stoneCenter, -5f);
        for (int i = 0; i < 6; i++)
        {
            float sx = ((i % 3) - 1) * 0.48f;
            float sz = ((i / 3) - 0.5f) * 0.44f;
            k.Box(s.Stone, new Vector3(sx, 0.16f, sz), new Vector3(0.42f, 0.24f, 0.36f),
                new Vector3(0f, (i * 19 % 15) - 7f, 0f));
        }
        for (int i = 0; i < 3; i++)
        {
            float sx = (i - 1) * 0.44f;
            k.Box(s.Stone, new Vector3(sx, 0.39f, 0f), new Vector3(0.38f, 0.22f, 0.34f),
                new Vector3(0f, (i * 23 % 17) - 8f, 0f));
        }
        k.Box(s.Stone, new Vector3(0f, 0.60f, 0.02f), new Vector3(0.36f, 0.20f, 0.32f), new Vector3(0f, 6f, 0f));
        k.Pop();
        colliders.Add((stoneCenter + new Vector3(0f, 0.35f, 0f), new Vector3(1.50f, 0.70f, 1.00f)));
    }

    static void PlankPile(FurnitureKit k, List<(Vector3 center, Vector3 size)> colliders, Vector3 center, float yaw, float scale = 1f)
    {
        var s = k.S;
        k.Push(center, yaw);
        foreach (float sx in new[] { -0.55f * scale, 0.55f * scale })
            k.Box(s.DarkWood, new Vector3(sx, 0.06f, 0f), new Vector3(0.10f * scale, 0.05f, 1.08f * scale));
        for (int row = 0; row < 3; row++)
        {
            int count = 4 - row;
            float py = 0.12f + row * 0.09f;
            for (int i = 0; i < count; i++)
            {
                float pz = (-(count - 1) * 0.13f + i * 0.26f) * scale;
                k.Box(row % 2 == 0 ? s.Wood : s.Planks, new Vector3(0f, py, pz),
                    new Vector3(1.68f * scale, 0.07f, 0.22f * scale));
            }
        }
        k.Pop();
        colliders.Add((center + new Vector3(0f, 0.22f, 0f), new Vector3(1.75f * scale, 0.44f, 1.15f * scale)));
    }
}

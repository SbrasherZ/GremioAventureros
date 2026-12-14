using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// The town around the guild, built from code like the furniture and in the guild's style: adventurers' tents, the houses on
// their plots (every construction stage), and the square in front of the door. Same seed, same piece.
// Houses: origin at the plot's centre on the ground, the usable space spans ±PlotHalfWidth by ±PlotHalfDepth, the street (front) towards -z.
// Tents: origin at the pitch's centre, the entrance towards -z, everything within ±1.5 m.
public static partial class Furniture
{
    public const float PlotHalfWidth = (float)(TownTuning.MinPlotFrontWidth * 0.5) - 1.0f;
    public const float PlotHalfDepth = (float)(TownTuning.RowDepth * 0.5) - 1.5f;
    public static Finish WindowDark => Plain(new Color(0.08f, 0.09f, 0.11f), 0, 0.85f);
    public static Finish WindowLit => Glow(new Color(1f, 0.70f, 0.36f), 1.7f);

    static readonly Color[] HouseTints = { new Color(0.98f, 0.93f, 0.82f), new Color(0.95f, 0.86f, 0.66f), new Color(0.93f, 0.80f, 0.74f), new Color(0.86f, 0.86f, 0.82f), new Color(0.99f, 0.97f, 0.92f) };
    static readonly Color[] Paints =
    {
        new Color(0.20f, 0.36f, 0.24f), new Color(0.18f, 0.28f, 0.48f), new Color(0.56f, 0.16f, 0.12f), new Color(0.48f, 0.38f, 0.16f),
        new Color(0.26f, 0.42f, 0.46f), new Color(0.40f, 0.22f, 0.30f),
    };
    static readonly Color ChimneyBrick = new Color(0.72f, 0.46f, 0.38f), Thatch = new Color(0.72f, 0.60f, 0.36f), Hedge = new Color(0.20f, 0.38f, 0.16f), Soil = new Color(0.36f, 0.25f, 0.16f);
    static readonly Color[] Blooms = { new Color(0.85f, 0.20f, 0.25f), new Color(0.95f, 0.80f, 0.25f), new Color(0.65f, 0.35f, 0.80f), new Color(0.95f, 0.95f, 0.92f) };

    // What a seed decides about a house, the same at every stage so it keeps its looks as it grows. The tier (0 cottage,
    // 1 house, 2 manor) sets its size and storeys (1 for cottage, 2 for house and manor); the foundation and the frame are a cottage's.
    public sealed class HouseLayout
    {
        public District District;
        public int Tier, Storeys, Walls, Roof, Chimney, Fence, Yard, Tint, Paint, RoofKind;
        public float W, D, X, Z, Pitch, DoorX, Plinth, Storey;
        public bool Jetty, Porch, ColumnedEntrance, Shutters, FlowerBoxes;
        public float WingW, WingD; public int WingSide; // a manor's lower side wing (WingW 0: none)
        public float FrontWingW, FrontWingD; public int FrontWings; // noble manor front wings: 0 none, -1 left, 1 right, 2 both
        public float Front => Z - D / 2;
        public float WallTop => Plinth + Storeys * Storey;
        public float FootprintArea => W * D + WingW * WingD + (FrontWings == 0 ? 0 : (FrontWings == 2 ? 2 : 1) * FrontWingW * FrontWingD);
        public Vector3 DoorStep => new Vector3(X + DoorX, 0, Front - (ColumnedEntrance ? 1.45f : 0.75f)); // where someone stands to go in

        public List<(float minX, float maxX, float minZ, float maxZ, float height)> FootprintRects()
        {
            var rects = new List<(float, float, float, float, float)>
            {
                (X - W * 0.5f, X + W * 0.5f, Z - D * 0.5f, Z + D * 0.5f, WallTop),
            };
            if (WingW > 0f)
            {
                float wx = X + WingSide * (W * 0.5f + WingW * 0.5f);
                float wz = Z + D * 0.5f - WingD * 0.5f;
                rects.Add((wx - WingW * 0.5f, wx + WingW * 0.5f, wz - WingD * 0.5f, wz + WingD * 0.5f, Plinth + Storey));
            }
            if (FrontWingW > 0f && FrontWings != 0)
            {
                float fz = Front - FrontWingD * 0.5f;
                foreach (float s in FrontWings == 2 ? new[] { -1f, 1f } : new[] { (float)FrontWings })
                {
                    float fx = X + s * (W * 0.5f - FrontWingW * 0.5f);
                    rects.Add((fx - FrontWingW * 0.5f, fx + FrontWingW * 0.5f, fz - FrontWingD * 0.5f, fz + FrontWingD * 0.5f, Plinth + Storey));
                }
            }
            return rects;
        }
    }

    public const float HouseStoreyHeight = 2.7f;
    public const float DoorWidth = 1.0f;
    public const float DoorHeight = 2.1f;
    public const float WallThickness = 0.2f;
    const float CeilingThickness = 0.08f;
    public const float StairWidth = 0.9f;
    public const float StairRise = 0.18f;
    public const float StairTread = 0.25f;
    public const float StairWallGap = 0.1f;
    public const float StairRailingHeight = 0.9f;
    public const float StairRailingColliderHeight = 1.0f;
    const float StairArrivalGap = 1.15f;

    const float OuterCottageW = 8.0f, OuterCottageD = 6.0f;
    const float MiddleCottageW = 10.0f, MiddleCottageD = 7.0f;
    const float NobleCottageW = 12.0f, NobleCottageD = 9.0f;
    const float SeedSizeSpread = 0.15f;

    const float OuterHouseWScale = 1.18f, OuterHouseDScale = 1.06f;
    const float MiddleOneStoreyHouseWScale = 1.08f, MiddleOneStoreyHouseDScale = 1.06f;
    const float MiddleTwoStoreyHouseWScale = 1.10f, MiddleTwoStoreyHouseDScale = 1.14f;
    const float NobleHouseWScale = 1.06f, NobleHouseDScale = 1.15f;
    const float MaxMainBodyW = 14.5f, MaxMainBodyD = 11.5f;

    const float OuterWingBaseW = 2.4f, OuterWingSpanW = 0.5f, OuterWingBaseD = 3.8f, OuterWingSpanD = 0.7f;
    const float MiddleWingBaseW = 2.5f, MiddleWingSpanW = 0.6f, MiddleWingBaseD = 4.2f, MiddleWingSpanD = 0.8f;
    const float NobleFrontWingBaseW = 3.2f, NobleFrontWingSpanW = 0.5f, NobleFrontWingBaseD = 1.9f, NobleFrontWingSpanD = 0.3f;
    const float SideWingPlotMargin = 1.2f, MinCourtyardGap = 4.4f;

    const float OuterWindowW = 0.64f, OuterWindowH = 0.85f, OuterWindowSill = 1.0f, OuterWindowSpacing = 2.1f;
    const float MiddleWindowW = 0.78f, MiddleWindowH = 1.0f, MiddleWindowSill = 0.95f, MiddleWindowSpacing = 1.6f;
    const float NobleWindowW = 0.92f, NobleWindowH = 1.22f, NobleWindowSill = 0.85f, NobleWindowSpacing = 1.95f;

    public static int TierOf(HomeStage stage) => Mathf.Clamp((int)stage - (int)HomeStage.Cottage, 0, 2);

    public static HouseLayout Layout(int seed, HomeStage stage, District district)
    {
        var r = new System.Random(seed);
        float U() => (float)r.NextDouble();
        var L = new HouseLayout { District = district, Tier = TierOf(stage), Storey = HouseStoreyHeight };
        // Character first, size after: every draw is made whatever the tier, so a house keeps its family looks as it grows.
        int wallsRoll = r.Next(6);      // 0-1 timber frame and plaster, 2-3 boards, 4-5 stone
        L.Roof = r.Next(3);             // 0 ridge along the front, 1 gable to the front, 2 hipped
        int roofKindRoll = r.Next(4);   // 0-1 the guild's roof, 2 darker, 3 thatch
        L.Tint = r.Next(HouseTints.Length);
        L.Paint = r.Next(Paints.Length);
        int chimneyRoll = r.Next(3) - 1;// -1 left end, 0 none, 1 right end
        int fenceRoll = r.Next(4);      // 0 none, 1 pickets, 2 low stone wall, 3 hedge
        int yardRoll = r.Next(4);       // 0 vegetable patch, 1 woodpile, 2 flowers and a bench, 3 a tree and a clothesline
        bool jettyRoll = U() < 0.5f;
        bool porchRoll = U() < 0.45f;
        bool columnedRoll = U() < 0.5f;
        bool shuttersRoll = U() < 0.6f;
        bool flowerBoxesRoll = U() < 0.45f;
        float w = U(), d = U(), side = U() * 2 - 1, door = U(), storeys = U(), pitch = U(), wing = U(), wingSide = U();
        L.Plinth = 0.3f + 0.15f * U();

        switch (district)
        {
            case District.Noble:
                L.Walls = wallsRoll < 3 ? 2 : 0; // stone or plaster with stone quoins and trim
                L.RoofKind = roofKindRoll == 3 ? (wallsRoll % 3) : roofKindRoll; // tiled roofs, never thatch
                L.Chimney = chimneyRoll == 0 ? (wingSide < 0.5f ? -1 : 1) : chimneyRoll;
                L.Fence = fenceRoll % 2 == 0 ? 2 : 3; // low stone wall or hedge
                L.Yard = 4; // garden with flowers, bench and small tree
                L.Jetty = false;
                L.ColumnedEntrance = columnedRoll;
                L.Porch = !L.ColumnedEntrance;
                L.Shutters = true;
                L.FlowerBoxes = flowerBoxesRoll;
                break;
            case District.Outer:
                L.Walls = wallsRoll < 3 ? 0 : 1; // timber frame or boards
                L.RoofKind = roofKindRoll;       // thatch allowed
                L.Chimney = chimneyRoll;
                L.Fence = fenceRoll % 2 == 0 ? 1 : 3; // pickets or hedge
                L.Yard = yardRoll % 2;           // vegetable patch or woodpile
                L.Jetty = jettyRoll;
                L.Porch = porchRoll && U() < 0.8f;
                L.Shutters = shuttersRoll;
                L.FlowerBoxes = !L.Shutters || flowerBoxesRoll; // always tidy: shutters or flower boxes
                break;
            default:
                L.Walls = wallsRoll / 2; // 0 timber frame, 1 boards, 2 stone
                L.RoofKind = L.Tier == 2 && roofKindRoll == 3 ? 2 : roofKindRoll;
                L.Chimney = chimneyRoll;
                L.Fence = fenceRoll;
                L.Yard = yardRoll;
                L.Jetty = jettyRoll;
                L.Porch = porchRoll;
                L.Shutters = shuttersRoll;
                L.FlowerBoxes = flowerBoxesRoll;
                break;
        }

        float baseW = district == District.Noble ? NobleCottageW : district == District.Middle ? MiddleCottageW : OuterCottageW;
        float baseD = district == District.Noble ? NobleCottageD : district == District.Middle ? MiddleCottageD : OuterCottageD;
        float cotW = baseW * (1f + SeedSizeSpread * w);
        float cotD = baseD * (1f + SeedSizeSpread * d);

        if (L.Tier == 0)
        {
            L.W = cotW;
            L.D = cotD;
            L.Storeys = 1;
        }
        else
        {
            L.Storeys = 2;
            if (district == District.Noble)
            {
                L.W = Mathf.Min(cotW * NobleHouseWScale, MaxMainBodyW);
                L.D = Mathf.Min(cotD * NobleHouseDScale, MaxMainBodyD);
                if (L.Tier == 2)
                {
                    float fwW = NobleFrontWingBaseW + NobleFrontWingSpanW * wing;
                    float fwD = NobleFrontWingBaseD + NobleFrontWingSpanD * wing;
                    L.FrontWingW = fwW;
                    L.FrontWingD = fwD;
                    bool twoFit = L.W - 2f * fwW >= MinCourtyardGap;
                    L.FrontWings = twoFit && wingSide < 0.75f ? 2 : (wingSide < 0.875f ? -1 : 1);
                }
            }
            else
            {
                bool middle = district == District.Middle;
                if (middle)
                {
                    bool wide = storeys < 0.5f; // preserves the task-69 middle house footprint split
                    L.W = cotW * (wide ? MiddleTwoStoreyHouseWScale : MiddleOneStoreyHouseWScale);
                    L.D = cotD * (wide ? MiddleTwoStoreyHouseDScale : MiddleOneStoreyHouseDScale);
                }
                else
                {
                    L.W = cotW * OuterHouseWScale;
                    L.D = cotD * OuterHouseDScale;
                }
                if (L.Tier == 2)
                {
                    float maxWing = Mathf.Max(0f, 2f * PlotHalfWidth - SideWingPlotMargin - L.W);
                    L.WingW = Mathf.Min((middle ? MiddleWingBaseW : OuterWingBaseW) + (middle ? MiddleWingSpanW : OuterWingSpanW) * wing, maxWing);
                    L.WingD = Mathf.Min((middle ? MiddleWingBaseD : OuterWingBaseD) + (middle ? MiddleWingSpanD : OuterWingSpanD) * wing, L.D - 0.5f);
                    L.WingSide = wingSide < 0.5f ? -1 : 1;
                }
            }
        }

        if (L.Roof == 1 && cotW > cotD * 1.45f) L.Roof = 0; // a front gable only on a narrower house (kept consistent as it grows)
        L.Pitch = (L.RoofKind == 3 ? 44 : L.Roof == 2 ? 30 : 34) + 10 * pitch;
        L.Z = PlotHalfDepth - 0.9f - L.D / 2;
        float total = L.W + L.WingW, room = Mathf.Max(0f, PlotHalfWidth - 0.55f - total / 2);
        L.X = room * side * 0.6f + (L.WingW > 0 ? -L.WingSide * L.WingW / 2 : 0);

        float minDoorX = -L.W / 2 + 1.0f, maxDoorX = L.W / 2 - 1.0f;
        if (L.FrontWings == 2)
        {
            float halfGap = Mathf.Max(0.8f, L.W / 2 - L.FrontWingW - (L.ColumnedEntrance ? 1.25f : 0.9f));
            minDoorX = -halfGap;
            maxDoorX = halfGap;
        }
        else if (L.FrontWings == -1)
        {
            minDoorX = -L.W / 2 + L.FrontWingW + (L.ColumnedEntrance ? 1.25f : 0.9f);
        }
        else if (L.FrontWings == 1)
        {
            maxDoorX = L.W / 2 - L.FrontWingW - (L.ColumnedEntrance ? 1.25f : 0.9f);
        }
        float rawDoorX = door < 0.45f ? 0 : (door - 0.725f) / 0.275f * (L.W / 2 - 1.0f);
        L.DoorX = Mathf.Clamp(rawDoorX, minDoorX, maxDoorX);
        if (L.District != District.Noble && L.Chimney != 0 && Mathf.Abs(L.DoorX) < 0.01f && L.Roof == 1) L.Chimney = 0;
        return L;
    }

    // ---------- Houses ----------

    // One house on its plot at a construction stage: stakes and string (Plot), the stone foundation, the timber frame, then the
    // cottage, house or manor. building: the next stage is paid and under way (scaffolding and materials on the plot).
    public static GameObject House(int seed, FurnitureStyle style, HomeStage stage, bool building, string owner, District district, bool open = false)
    {
        bool hollow = open && stage >= HomeStage.Cottage;
        var L = Layout(seed, stage, district);
        var k = new FurnitureKit(seed * 31 + (int)stage, style);
        var f = new HouseFinishes(style, L);
        if (stage == HomeStage.Plot) Stakes(k, L);
        else if (stage == HomeStage.Foundation) Foundation(k, f, L, true);
        else if (stage == HomeStage.Frame) { Foundation(k, f, L, true); Frame(k, f, L); }
        else Finished(k, f, L, hollow);
        if (building)
        {
            if (stage >= HomeStage.Cottage) Scaffolding(k, L);
            Materials(k, f, L, stage);
        }
        if (stage >= HomeStage.Cottage || building) Fence(k, f, L);
        if (stage >= HomeStage.Cottage) Yard(k, f, L);
        var signAt = new Vector3(Mathf.Clamp(L.X + L.DoorX - 1.3f, -PlotHalfWidth + 0.6f, PlotHalfWidth - 0.6f), 0, -PlotHalfDepth + 0.45f);
        float signHeight = stage >= HomeStage.Cottage ? YardSignHeight : 0.92f; // the yard hedge hid the board: up over it
        if (!string.IsNullOrEmpty(owner)) SignPost(k, signAt, signHeight);
        var go = k.Build("Casa");
        if (hollow) BuildOpenDoor(seed * 31 + (int)stage, style, f, L, go.transform);
        if (!string.IsNullOrEmpty(owner)) Label(go.transform, owner, signAt + new Vector3(0, signHeight, -0.045f), 0, 0.62f, 0.12f);
        return go;
    }

    public const float ShopWidth = 4.6f, ShopDepth = 4.6f, ShopHeight = 3.0f;
    public const float ShopDoorX = -0.85f;

    // A small cottage-style timber-and-plaster shop facing the street (-z): plinth, corner posts, eave beam, pitched roof,
    // a wide framed doorway with a hanging sign on a bracket, and a shop window with a striped cloth awning.
    public static GameObject Shop(int seed, FurnitureStyle style, string owner)
    {
        var k = new FurnitureKit(seed, style);
        int s = seed & int.MaxValue;
        var wall = Tinted(Color.Lerp(style.Plaster.Material.color, HouseTints[s % HouseTints.Length], 0.6f), Plaster, 2f, 0.05f);
        var frame = style.DarkWood;
        var doorway = Plain(new Color(0.06f, 0.05f, 0.05f));
        var cloth = Tinted(Canvas[s % Canvas.Length], Weave, 0.4f, 0.05f);
        var stripe = Tinted(Stripes[(s / Canvas.Length) % Stripes.Length], Weave, 0.4f, 0.05f);

        const float plinthH = 0.22f, wallH = ShopHeight - plinthH;
        const float halfW = ShopWidth / 2f, halfD = ShopDepth / 2f, frontZ = -halfD;
        const float doorX = ShopDoorX, doorW = 1.35f, doorH = 1.95f;
        const float winX = 0.95f, winSillY = 1.0f, winW = 1.2f, winH = 1.05f;

        // Stone plinth, step and plaster body with corner posts and plates.
        k.Box(style.Stone, new Vector3(0, plinthH / 2f, 0), new Vector3(ShopWidth + 0.12f, plinthH, ShopDepth + 0.12f));
        k.Box(style.Stone, new Vector3(doorX, 0.08f, frontZ - 0.18f), new Vector3(doorW + 0.36f, 0.16f, 0.36f));
        k.Box(wall, new Vector3(0, plinthH + wallH / 2f, 0), new Vector3(ShopWidth, wallH, ShopDepth));
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(frame, new Vector3(sx * (halfW - 0.07f), plinthH + wallH / 2f, sz * (halfD - 0.07f)), new Vector3(0.18f, wallH, 0.18f));
        k.Box(frame, new Vector3(0, plinthH + 0.07f, 0), new Vector3(ShopWidth + 0.04f, 0.14f, ShopDepth + 0.04f));
        k.Box(frame, new Vector3(0, ShopHeight - 0.08f, 0), new Vector3(ShopWidth + 0.04f, 0.16f, ShopDepth + 0.04f));

        // Pitched roof overhanging the eaves and gables, matching the house cottage roof.
        const float over = 0.35f, thick = 0.14f, pitch = 35f;
        float a = pitch * Mathf.Deg2Rad, tan = Mathf.Tan(a), rise = halfD * tan, slopeLen = (halfD + over) / Mathf.Cos(a);
        k.Push(new Vector3(0, ShopHeight, 0), 0);
        foreach (float side in new[] { -1f, 1f })
        {
            var normal = new Vector3(0, Mathf.Cos(a), side * Mathf.Sin(a));
            var mid = new Vector3(0, (rise - over * tan) / 2f, side * (halfD + over) / 2f);
            k.Box(style.Roof, mid + normal * thick / 2f, new Vector3(2f * (halfW + over), thick, slopeLen), new Vector3(side * pitch, 0, 0));
            k.Box(frame, mid + normal * thick / 2f + Vector3.right * (halfW + over), new Vector3(0.06f, thick + 0.12f, slopeLen), new Vector3(side * pitch, 0, 0));
            k.Box(frame, mid + normal * thick / 2f - Vector3.right * (halfW + over), new Vector3(0.06f, thick + 0.12f, slopeLen), new Vector3(side * pitch, 0, 0));
        }
        k.Box(style.Roof, new Vector3(0, rise + thick / Mathf.Cos(a) + 0.02f, 0), new Vector3(2f * (halfW + over) + 0.06f, 0.12f, 0.32f));
        var gable = new[] { new Vector2(-halfD, 0), new Vector2(halfD, 0), new Vector2(0, rise) };
        foreach (float side in new[] { -1f, 1f })
        {
            k.Shape(wall, k.Temp(Extrude(gable, 0.1f)), new Vector3(side * (halfW - 0.1f), 0, 0), new Vector3(0, 90, 0));
            k.Box(frame, new Vector3(side * (halfW + 0.01f), rise * 0.42f, 0), new Vector3(0.05f, 0.12f, halfD * 1.1f));
        }
        k.Pop();

        // Wide framed doorway on the left half.
        k.Box(doorway, new Vector3(doorX, plinthH + doorH / 2f, frontZ - 0.02f), new Vector3(doorW, doorH, 0.04f));
        foreach (float side in new[] { -1f, 1f })
            k.Box(frame, new Vector3(doorX + side * (doorW / 2f + 0.07f), plinthH + doorH / 2f, frontZ - 0.05f), new Vector3(0.14f, doorH, 0.12f));
        k.Box(frame, new Vector3(doorX, plinthH + doorH + 0.07f, frontZ - 0.05f), new Vector3(doorW + 0.36f, 0.14f, 0.14f));

        // Hanging sign board over the door on a small bracket.
        foreach (float side in new[] { -1f, 1f })
        {
            k.Box(frame, new Vector3(doorX + side * 0.52f, 2.8f, frontZ - 0.14f), new Vector3(0.07f, 0.07f, 0.28f));
            k.Box(style.Metal, new Vector3(doorX + side * 0.52f, 2.74f, frontZ - 0.2f), new Vector3(0.03f, 0.1f, 0.02f));
        }
        k.Box(style.Wood, new Vector3(doorX, 2.53f, frontZ - 0.2f), new Vector3(1.54f, 0.38f, 0.05f));

        // Shop window with sill on the right half and a two-piece striped cloth awning above it.
        WindowCore(k, WindowDark, frame, new Vector3(winX, winSillY, frontZ), 0, winW, winH);
        const float awningAngle = 24f, awningLen = 0.65f, awningTopY = 2.38f;
        float awRad = awningAngle * Mathf.Deg2Rad;
        k.Box(cloth, new Vector3(winX, awningTopY - awningLen * 0.5f * Mathf.Sin(awRad), frontZ - awningLen * 0.5f * Mathf.Cos(awRad)),
            new Vector3(winW + 0.38f, 0.04f, awningLen), new Vector3(-awningAngle, 0, 0));
        k.Box(stripe, new Vector3(winX, awningTopY - awningLen * Mathf.Sin(awRad) - 0.055f, frontZ - awningLen * Mathf.Cos(awRad) + 0.01f),
            new Vector3(winW + 0.38f, 0.13f, 0.03f));

        var go = k.Build("Tienda");
        float signZ = frontZ - 0.23f;
        if (!string.IsNullOrEmpty(owner))
        {
            Label(go.transform, owner, new Vector3(doorX, 2.6f, signZ), 0, 1.42f, 0.11f);
            Label(go.transform, "Tienda", new Vector3(doorX, 2.45f, signZ), 0, 1.42f, 0.1f);
        }
        else
        {
            Label(go.transform, "Tienda", new Vector3(doorX, 2.53f, signZ), 0, 1.42f, 0.12f);
        }
        return go;
    }

    // Shared materials for one house: the guild's woods, stone and roof, with this house's plaster tint and paint.
    sealed class HouseFinishes
    {
        public readonly Finish Wall, Upper, Roof, Paint, Window, Frame, Stone, Quoin, Wood, Planks, Metal, Chimney;
        public HouseFinishes(FurnitureStyle s, HouseLayout L)
        {
            var plaster = Tinted(Color.Lerp(s.Plaster.Material.color, HouseTints[L.Tint], 0.6f), Plaster, 2f, 0.05f);
            Stone = s.Stone;
            Quoin = Tinted(Color.Lerp(s.Stone.Material.color, Color.white, 0.3f), Masonry, 1f, 0.1f);
            Wood = s.Wood;
            Planks = s.Planks;
            Metal = s.Metal;
            Chimney = Tinted(ChimneyBrick, Bricks, 2f, 0.1f);
            Frame = s.DarkWood;
            Wall = L.Walls == 1 ? Tinted(Color.Lerp(s.Wood.Material.color, Color.black, 0.12f), Siding, 2f, 0.2f) : L.Walls == 2 ? s.Stone : plaster;
            Upper = L.Walls == 1 || L.District == District.Noble ? Wall : plaster;
            Roof = L.RoofKind == 2 ? Tinted(Color.Lerp(s.Roof.Material.color, Color.black, 0.3f), Slates, 2f, 0.15f)
                : L.RoofKind == 3 ? Tinted(Thatch, Straw, 0.7f, 0.05f) : s.Roof;
            Paint = Tinted(Paints[L.Paint], Grain, 1f, 0.3f);
            Window = WindowDark;
        }
    }

    // Corner stakes and string marking where the house will stand.
    static void Stakes(FurnitureKit k, HouseLayout L)
    {
        var string_ = Plain(Linen);
        var corners = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) };
        for (int i = 0; i < 4; i++)
        {
            var a = Corner(L, corners[i]);
            var b = Corner(L, corners[(i + 1) % 4]);
            k.Rod(k.S.Wood, a, a + Up * 0.7f, 0.03f);
            k.Beam(string_, a + Up * 0.55f, b + Up * 0.55f, 0.008f, 0.008f);
        }
    }

    static Vector3 Corner(HouseLayout L, Vector3 sign) => new Vector3(L.X + sign.x * L.W / 2, 0, L.Z + sign.z * L.D / 2);

    // The stone plinth (with steps up to the door) and, while it is all there is, the floorboards on top.
    static void Foundation(FurnitureKit k, HouseFinishes f, HouseLayout L, bool floor)
    {
        k.Box(f.Stone, new Vector3(L.X, L.Plinth / 2, L.Z), new Vector3(L.W + 0.16f, L.Plinth, L.D + 0.16f));
        if (floor) k.Box(f.Planks, new Vector3(L.X, L.Plinth + 0.02f, L.Z), new Vector3(L.W, 0.04f, L.D));
        if (L.WingW > 0)
        {
            var c = WingCenter(L);
            k.Box(f.Stone, new Vector3(c.x, L.Plinth / 2, c.z), new Vector3(L.WingW + 0.16f, L.Plinth, L.WingD + 0.16f));
        }
        if (L.FrontWingW > 0 && L.FrontWings != 0)
            foreach (float s in L.FrontWings == 2 ? new[] { -1f, 1f } : new[] { (float)L.FrontWings })
            {
                var c = FrontWingCenter(L, s);
                k.Box(f.Stone, new Vector3(c.x, L.Plinth / 2, c.z), new Vector3(L.FrontWingW + 0.16f, L.Plinth, L.FrontWingD + 0.16f));
            }
        foreach (var step in DoorStepBoxes(L))
            k.Box(f.Stone, step.center, step.size);
    }

    // The steps up the plinth to the door (not the columned entrance's landing): drawn above, and colliders for an open house.
    public static List<(Vector3 center, Vector3 size)> DoorStepBoxes(HouseLayout L)
    {
        var boxes = new List<(Vector3, Vector3)>();
        if (L.ColumnedEntrance)
        {
            boxes.Add((new Vector3(L.X + L.DoorX, L.Plinth * 0.28f, L.Front - 1.22f), new Vector3(1.56f, L.Plinth * 0.56f, 0.34f)));
            boxes.Add((new Vector3(L.X + L.DoorX, L.Plinth / 2, L.Front - 0.55f), new Vector3(2.04f, L.Plinth, 1.06f)));
            return boxes;
        }
        int steps = L.Plinth > 0.36f ? 2 : 1;
        for (int i = 0; i < steps; i++)
        {
            float h = L.Plinth * (steps - i) / steps;
            boxes.Add((new Vector3(L.X + L.DoorX, h / 2, L.Front - 0.08f - 0.3f * (i + 1)), new Vector3(1.4f - 0.15f * i, h, 0.32f)));
        }
        return boxes;
    }

    static Vector3 WingCenter(HouseLayout L) =>
        new Vector3(L.X + L.WingSide * (L.W / 2 + L.WingW / 2), 0, L.Z + L.D / 2 - L.WingD / 2);

    static Vector3 FrontWingCenter(HouseLayout L, float side) =>
        new Vector3(L.X + side * (L.W / 2 - L.FrontWingW / 2), 0, L.Front - L.FrontWingD / 2);

    // Posts, plates and rafters of a cottage on its foundation: the shape of the house without walls or roof.
    static void Frame(FurnitureKit k, HouseFinishes f, HouseLayout L)
    {
        float y0 = L.Plinth, top = L.WallTop;
        int bays = Mathf.Max(2, Mathf.RoundToInt(L.W / 1.5f)), sides = Mathf.Max(2, Mathf.RoundToInt(L.D / 1.5f));
        for (int i = 0; i <= bays; i++)
            foreach (float s in new[] { -1f, 1f })
            {
                float x = L.X - L.W / 2 + 0.08f + (L.W - 0.16f) * i / bays;
                k.Box(f.Wood, new Vector3(x, (y0 + top) / 2, L.Z + s * (L.D / 2 - 0.08f)), new Vector3(0.14f, top - y0, 0.14f));
            }
        for (int i = 1; i < sides; i++)
            foreach (float s in new[] { -1f, 1f })
                k.Box(f.Wood, new Vector3(L.X + s * (L.W / 2 - 0.08f), (y0 + top) / 2, L.Z - L.D / 2 + L.D * i / sides), new Vector3(0.14f, top - y0, 0.14f));
        foreach (float s in new[] { -1f, 1f })
        {
            k.Box(f.Frame, new Vector3(L.X, top + 0.08f, L.Z + s * (L.D / 2 - 0.08f)), new Vector3(L.W, 0.16f, 0.18f));
            k.Box(f.Frame, new Vector3(L.X + s * (L.W / 2 - 0.08f), top + 0.08f, L.Z), new Vector3(0.18f, 0.16f, L.D));
            if (L.Storeys > 1)
            {
                float midY = y0 + L.Storey;
                k.Box(f.Frame, new Vector3(L.X, midY, L.Z + s * (L.D / 2 - 0.08f)), new Vector3(L.W, 0.14f, 0.18f));
                k.Box(f.Frame, new Vector3(L.X + s * (L.W / 2 - 0.08f), midY, L.Z), new Vector3(0.18f, 0.14f, L.D));
            }
        }
        // Rafters in pairs along the ridge (always along the front for the frame) and the ridge beam.
        float rise = (L.D / 2) * Mathf.Tan(L.Pitch * Mathf.Deg2Rad);
        int pairs = Mathf.Max(3, Mathf.RoundToInt(L.W / 1.2f));
        for (int i = 0; i <= pairs; i++)
        {
            float x = L.X - L.W / 2 + 0.1f + (L.W - 0.2f) * i / pairs;
            var ridge = new Vector3(x, top + 0.16f + rise, L.Z);
            foreach (float s in new[] { -1f, 1f }) k.Beam(f.Wood, new Vector3(x, top + 0.16f, L.Z + s * (L.D / 2 + 0.2f)), ridge, 0.1f, 0.14f);
        }
        k.Box(f.Frame, new Vector3(L.X, top + 0.2f + rise, L.Z), new Vector3(L.W + 0.2f, 0.16f, 0.16f));
        // Braces at the corners, so it reads as a frame and not a fence.
        float braceTop = y0 + L.Storey - 0.1f;
        foreach (float s in new[] { -1f, 1f })
            k.Beam(f.Wood, new Vector3(L.X - L.W / 2 + 0.1f, y0 + 0.3f, L.Z + s * (L.D / 2 - 0.08f)), new Vector3(L.X - L.W / 2 + 1.0f, braceTop, L.Z + s * (L.D / 2 - 0.08f)), 0.08f, 0.1f);
    }

    static float StoreyJetty(HouseLayout L, int storey) =>
        storey > 0 && L.Jetty && L.Walls == 0 && L.District != District.Noble ? 0.35f : 0f;

    static int StairDirection(HouseLayout L) =>
        L.Chimney != 0 ? -L.Chimney : (L.DoorX >= 0f ? -1 : 1);

    static void StairGeometry(HouseLayout L, out int climbDir, out int steps, out float stepRise, out float botEdgeX, out float topEdgeX, out float backInnerZ)
    {
        climbDir = StairDirection(L);
        steps = Mathf.CeilToInt(L.Storey / StairRise - 1e-4f);
        stepRise = L.Storey / steps;
        float wallInnerX = L.X + climbDir * (L.W * 0.5f - WallThickness);
        topEdgeX = wallInnerX - climbDir * StairWallGap;
        botEdgeX = topEdgeX - climbDir * (steps * StairTread);
        backInnerZ = L.Z + L.D * 0.5f - WallThickness;
    }

    public static (float minX, float maxX) StairSpanX(HouseLayout L)
    {
        if (L.Storeys <= 1) return (0f, 0f);
        StairGeometry(L, out _, out _, out _, out float botEdgeX, out float topEdgeX, out _);
        return (Mathf.Min(botEdgeX, topEdgeX), Mathf.Max(botEdgeX, topEdgeX));
    }

    // Solid step boxes from the plinth floor up to the upper floor (empty for single-storey houses).
    public static List<(Vector3 center, Vector3 size)> StairSteps(HouseLayout L)
    {
        var boxes = new List<(Vector3 center, Vector3 size)>();
        if (L.Storeys <= 1) return boxes;
        StairGeometry(L, out int climbDir, out int steps, out float stepRise, out float botEdgeX, out _, out float backInnerZ);
        float stepZ = backInnerZ - StairWidth * 0.5f;
        for (int i = 0; i < steps; i++)
        {
            float h = (i + 1) * stepRise;
            float cx = botEdgeX + climbDir * ((i + 0.5f) * StairTread);
            boxes.Add((new Vector3(cx, L.Plinth + h * 0.5f, stepZ), new Vector3(StairTread, h, StairWidth)));
        }
        return boxes;
    }

    // Up to four boxes forming the upper floor (and ground-storey ceiling) around the stairwell hole.
    public static List<(Vector3 center, Vector3 size)> UpperFloorBoxes(HouseLayout L)
    {
        var boxes = new List<(Vector3 center, Vector3 size)>();
        if (L.Storeys <= 1) return boxes;
        float minX = L.X - L.W * 0.5f + WallThickness;
        float maxX = L.X + L.W * 0.5f - WallThickness;
        float minZ = L.Front - StoreyJetty(L, 1) + WallThickness;
        float maxZ = L.Z + L.D * 0.5f - WallThickness;
        var (holeMinX, holeMaxX) = StairSpanX(L);
        float holeMinZ = maxZ - StairWidth - 0.1f;
        float holeMaxZ = maxZ;
        float cy = L.Plinth + L.Storey - CeilingThickness * 0.5f;

        void AddStrip(float x0, float x1, float z0, float z1)
        {
            if (x1 - x0 <= 1e-4f || z1 - z0 <= 1e-4f) return;
            boxes.Add((new Vector3((x0 + x1) * 0.5f, cy, (z0 + z1) * 0.5f), new Vector3(x1 - x0, CeilingThickness, z1 - z0)));
        }

        AddStrip(minX, maxX, minZ, holeMinZ);
        AddStrip(minX, maxX, holeMaxZ, maxZ);
        AddStrip(minX, holeMinX, holeMinZ, holeMaxZ);
        AddStrip(holeMaxX, maxX, holeMinZ, holeMaxZ);
        return boxes;
    }

    // Across the short end of the stairwell hole upstairs (over the bottom step), so nobody walks into the hole from that side.
    static (Vector3 center, Vector3 size) StairEndRailing(HouseLayout L)
    {
        StairGeometry(L, out int climbDir, out _, out _, out float botEdgeX, out _, out float backInnerZ);
        float z0 = backInnerZ - StairWidth - 0.1f;
        return (new Vector3(botEdgeX - climbDir * 0.04f, L.Plinth + L.Storey + StairRailingColliderHeight * 0.5f, (z0 + backInnerZ) * 0.5f),
            new Vector3(0.08f, StairRailingColliderHeight, backInnerZ - z0));
    }

    static (Vector3 center, Vector3 size) StairRailingCollider(HouseLayout L)
    {
        StairGeometry(L, out int climbDir, out _, out _, out float botEdgeX, out float topEdgeX, out float backInnerZ);
        float railEndX = topEdgeX - climbDir * StairArrivalGap;
        float railZ = backInnerZ - StairWidth - 0.1f - 0.04f;
        float upperY = L.Plinth + L.Storey;
        return (
            new Vector3((botEdgeX + railEndX) * 0.5f, upperY + StairRailingColliderHeight * 0.5f, railZ),
            new Vector3(Mathf.Abs(railEndX - botEdgeX), StairRailingColliderHeight, 0.08f)
        );
    }

    // Every collider box of the open main body: all storeys' walls, plinth floor, door steps, and (when 2 storeys) stairs, upper floor and railing.
    public static List<(Vector3 center, Vector3 size)> OpenHouseColliderBoxes(HouseLayout L)
    {
        var boxes = new List<(Vector3 center, Vector3 size)>();
        for (int s = 0; s < L.Storeys; s++)
            boxes.AddRange(WallBoxes(L, s));
        boxes.Add((new Vector3(L.X, L.Plinth * 0.5f, L.Z), new Vector3(L.W, L.Plinth, L.D)));
        boxes.AddRange(DoorStepBoxes(L));
        if (L.Storeys > 1)
        {
            boxes.AddRange(StairSteps(L));
            boxes.AddRange(UpperFloorBoxes(L));
            boxes.Add(StairRailingCollider(L));
            boxes.Add(StairEndRailing(L));
        }
        return boxes;
    }

    static void Stairs(FurnitureKit k, HouseFinishes f, HouseLayout L)
    {
        foreach (var step in StairSteps(L))
            k.Box(f.Planks, step.center, step.size);

        StairGeometry(L, out int climbDir, out int steps, out float stepRise, out float botEdgeX, out float topEdgeX, out float backInnerZ);
        float sideZ = backInnerZ - StairWidth - 0.025f;
        k.Beam(f.Frame, new Vector3(botEdgeX, L.Plinth + 0.08f, sideZ), new Vector3(topEdgeX, L.Plinth + L.Storey - 0.05f, sideZ), 0.05f, 0.14f);

        // Stair handrail and posts on the room side up to the arrival opening at the top.
        float railEndX = topEdgeX - climbDir * StairArrivalGap;
        float endT = Mathf.Clamp01(Mathf.Abs(railEndX - botEdgeX) / (steps * StairTread));
        float startX = botEdgeX + climbDir * 0.06f;
        float startY = L.Plinth + stepRise;
        float endY = L.Plinth + Mathf.Lerp(stepRise, L.Storey, endT);
        for (int j = 0; j < 3; j++)
        {
            float u = j / 2f;
            float px = Mathf.Lerp(startX, railEndX, u);
            float py = Mathf.Lerp(startY, endY, u);
            float postBot = py - 0.06f, postTop = py + StairRailingHeight;
            k.Box(f.Frame, new Vector3(px, (postBot + postTop) * 0.5f, sideZ), new Vector3(0.05f, postTop - postBot, 0.05f));
        }
        k.Beam(f.Wood, new Vector3(startX, startY + StairRailingHeight, sideZ), new Vector3(railEndX, endY + StairRailingHeight, sideZ), 0.06f, 0.06f);

        // Upstairs railing along the open long side of the stairwell hole, leaving the arrival end open.
        float railZ = backInnerZ - StairWidth - 0.1f - 0.04f;
        float upperY = L.Plinth + L.Storey;
        float railLen = Mathf.Abs(railEndX - botEdgeX);
        float railMidX = (botEdgeX + railEndX) * 0.5f;
        for (int j = 0; j < 4; j++)
        {
            float px = Mathf.Lerp(botEdgeX + climbDir * 0.03f, railEndX - climbDir * 0.03f, j / 3f);
            k.Box(f.Frame, new Vector3(px, upperY + StairRailingHeight * 0.5f, railZ), new Vector3(0.06f, StairRailingHeight, 0.06f));
        }
        k.Box(f.Wood, new Vector3(railMidX, upperY + StairRailingHeight - 0.03f, railZ), new Vector3(railLen, 0.06f, 0.08f));
        k.Box(f.Wood, new Vector3(railMidX, upperY + StairRailingHeight * 0.5f, railZ), new Vector3(railLen, 0.04f, 0.04f));
        var end = StairEndRailing(L);
        k.Box(f.Frame, new Vector3(end.center.x, upperY + StairRailingHeight * 0.5f, backInnerZ - 0.05f), new Vector3(0.06f, StairRailingHeight, 0.06f));
        k.Box(f.Wood, new Vector3(end.center.x, upperY + StairRailingHeight - 0.03f, end.center.z), new Vector3(0.08f, 0.06f, end.size.z));
        k.Box(f.Wood, new Vector3(end.center.x, upperY + StairRailingHeight * 0.5f, end.center.z), new Vector3(0.04f, 0.04f, end.size.z));
    }

    static void Finished(FurnitureKit k, HouseFinishes f, HouseLayout L, bool open)
    {
        Foundation(k, f, L, false);
        float y = L.Plinth;
        bool noble = L.District == District.Noble;
        for (int s = 0; s < L.Storeys; s++)
        {
            bool upper = s > 0;
            float jetty = StoreyJetty(L, s);
            var wall = upper ? f.Upper : f.Wall;
            var center = new Vector3(L.X, y + L.Storey / 2, L.Z - jetty / 2);
            var size = new Vector3(L.W, L.Storey, L.D + jetty);
            if (open)
            {
                foreach (var box in WallBoxes(L, s))
                    k.Box(wall, box.center, box.size);
                if (s == 0)
                    k.Box(f.Planks, new Vector3(L.X, L.Plinth + 0.02f, L.Z), new Vector3(L.W - 2f * WallThickness, 0.04f, L.D - 2f * WallThickness));
                if (s == 0 && L.Storeys > 1)
                {
                    foreach (var box in UpperFloorBoxes(L))
                        k.Box(f.Planks, box.center, box.size);
                }
                else
                {
                    float ceilMinZ = L.Front - jetty + WallThickness, ceilMaxZ = L.Z + L.D * 0.5f - WallThickness;
                    k.Box(f.Planks, new Vector3(L.X, y + L.Storey - CeilingThickness * 0.5f, (ceilMinZ + ceilMaxZ) * 0.5f),
                        new Vector3(L.W - 2f * WallThickness, CeilingThickness, ceilMaxZ - ceilMinZ));
                }
            }
            else
            {
                k.Box(wall, center, size);
            }
            if (jetty > 0) for (float x = -L.W / 2 + 0.3f; x < L.W / 2; x += 0.6f) k.Box(f.Frame, new Vector3(L.X + x, y - 0.06f, L.Front - jetty / 2), new Vector3(0.12f, 0.12f, jetty + 0.1f));
            bool timber = !noble && (upper ? L.Walls != 1 : L.Walls == 0);
            bool quoins = noble || (L.Walls == 2 && !upper);
            Trim(k, f, L, center, size, timber, quoins, open, s);
            Openings(k, f, L, y, s, center.z - size.z / 2, center.z + size.z / 2, !open);
            y += L.Storey;
        }
        if (open && L.Storeys > 1) Stairs(k, f, L);
        float spanZ = L.D / 2 + StoreyJetty(L, L.Storeys - 1) * 0.5f;
        float roofZ = L.Z - (spanZ - L.D / 2);
        float ridgeY = Roof(k, f, L, new Vector3(L.X, L.WallTop, roofZ), L.W / 2, spanZ, L.Roof, L.Pitch, L.Walls == 1 ? f.Wall : f.Upper);
        if (L.WingW > 0)
        {
            var c = WingCenter(L);
            float h = L.Plinth + L.Storey;
            var center = new Vector3(c.x, (L.Plinth + h) / 2, c.z);
            var size = new Vector3(L.WingW, L.Storey, L.WingD);
            k.Box(f.Wall, center, size);
            Trim(k, f, L, center, size, !noble && L.Walls == 0, noble || L.Walls == 2);
            WingWindows(k, f, L, c);
            Roof(k, f, L, new Vector3(c.x, h, c.z), L.WingW / 2, L.WingD / 2, 1, L.Pitch, f.Wall);
        }
        if (L.FrontWingW > 0 && L.FrontWings != 0)
        {
            float h = L.Plinth + L.Storey;
            foreach (float s in L.FrontWings == 2 ? new[] { -1f, 1f } : new[] { (float)L.FrontWings })
            {
                var c = FrontWingCenter(L, s);
                var center = new Vector3(c.x, (L.Plinth + h) / 2, c.z);
                var size = new Vector3(L.FrontWingW, L.Storey, L.FrontWingD);
                k.Box(f.Wall, center, size);
                Trim(k, f, L, center, size, !noble && L.Walls == 0, noble || L.Walls == 2);
                FrontWingWindows(k, f, L, c, s);
                Roof(k, f, L, new Vector3(c.x, h, c.z), L.FrontWingW / 2, L.FrontWingD / 2, 1, L.Pitch, f.Wall);
            }
        }
        if (L.Chimney != 0)
        {
            float x = L.Roof == 1 ? L.X + L.Chimney * 0.55f : L.X + L.Chimney * (L.W / 2 - 0.5f);
            float z = L.Roof == 1 ? L.Z + L.D * 0.22f : L.Z + L.D * 0.12f;
            float chimneyBottom = open ? L.WallTop : L.WallTop - 0.4f;
            float chimneyTop = ridgeY + 0.7f;
            k.Box(f.Chimney, new Vector3(x, (chimneyBottom + chimneyTop) * 0.5f, z), new Vector3(0.6f, chimneyTop - chimneyBottom, 0.6f));
            k.Box(f.Chimney, new Vector3(x, ridgeY + 0.76f, z), new Vector3(0.74f, 0.12f, 0.74f));
            k.Box(k.S.Soot, new Vector3(x, ridgeY + 0.83f, z), new Vector3(0.36f, 0.03f, 0.36f));
        }
        Door(k, f, L, !open);
    }

    static (float sillOffset, float ww, float wh, float spacing) WindowMetrics(District district)
    {
        bool noble = district == District.Noble, outer = district == District.Outer;
        return (
            noble ? NobleWindowSill : outer ? OuterWindowSill : MiddleWindowSill,
            noble ? NobleWindowW : outer ? OuterWindowW : MiddleWindowW,
            noble ? NobleWindowH : outer ? OuterWindowH : MiddleWindowH,
            noble ? NobleWindowSpacing : outer ? OuterWindowSpacing : MiddleWindowSpacing
        );
    }

    // Window coordinates on a storey of the main body, shared between Openings, WallBoxes and Trim.
    public static void CollectWindows(HouseLayout L, int storey, List<float> frontXs, List<float> backXs, List<float> leftZs, List<float> rightZs)
    {
        bool noble = L.District == District.Noble;
        var (_, ww, _, spacing) = WindowMetrics(L.District);
        int n = Mathf.Max(1, Mathf.FloorToInt((L.W - 0.8f) / spacing));
        float doorClear = L.ColumnedEntrance ? 1.85f : 1.45f;
        var (stairMinX, stairMaxX) = L.Storeys > 1 && storey == 0 ? StairSpanX(L) : (0f, 0f);
        for (int i = 0; i < n; i++)
        {
            float x = L.X - L.W / 2 + L.W * (i + 0.5f) / n;
            bool frontFree = storey > 0 || Mathf.Abs(x - (L.X + L.DoorX)) >= doorClear;
            if (frontFree && storey == 0 && L.FrontWings != 0)
            {
                foreach (float s in L.FrontWings == 2 ? new[] { -1f, 1f } : new[] { (float)L.FrontWings })
                {
                    float wingCx = L.X + s * (L.W / 2 - L.FrontWingW / 2);
                    if (Mathf.Abs(x - wingCx) < L.FrontWingW / 2 + ww * 0.6f) { frontFree = false; break; }
                }
            }
            if (frontFree) frontXs?.Add(x);
            if (noble || i % 2 == 0)
            {
                bool blockedByStair = L.Storeys > 1 && storey == 0 && x + ww * 0.5f > stairMinX && x - ww * 0.5f < stairMaxX;
                if (!blockedByStair) backXs?.Add(x);
            }
        }
        float front = L.Front - StoreyJetty(L, storey), lenZ = L.D + StoreyJetty(L, storey);
        int sideCount = noble ? Mathf.Max(2, Mathf.FloorToInt((lenZ - 0.8f) / spacing)) : (lenZ >= 7.5f ? 2 : 1);
        foreach (float side in new[] { -1f, 1f })
        {
            if (L.WingW > 0 && side == L.WingSide && storey == 0) continue;
            if (L.Chimney == side && storey > 0 && L.Roof != 1) continue;
            var target = side < 0 ? leftZs : rightZs;
            if (target == null) continue;
            for (int i = 0; i < sideCount; i++)
                target.Add(front + lenZ * (i + 0.5f) / sideCount);
        }
    }

    // Builds one storey's hollow wall boxes (shared between mesh generation and wall colliders).
    public static List<(Vector3 center, Vector3 size)> WallBoxes(HouseLayout L, int storey)
    {
        var boxes = new List<(Vector3 center, Vector3 size)>();
        float y0 = L.Plinth + storey * L.Storey, y1 = y0 + L.Storey;
        float left = L.X - L.W * 0.5f, right = L.X + L.W * 0.5f;
        float front = L.Front - StoreyJetty(L, storey), back = L.Z + L.D * 0.5f;
        var (sillOffset, ww, wh, _) = WindowMetrics(L.District);
        float sill = y0 + sillOffset, winTop = sill + wh;

        var frontXs = new List<float>();
        var backXs = new List<float>();
        var leftZs = new List<float>();
        var rightZs = new List<float>();
        CollectWindows(L, storey, frontXs, backXs, leftZs, rightZs);

        float frontZ = front + WallThickness * 0.5f;
        if (storey == 0)
        {
            float doorCenterX = L.X + L.DoorX;
            float doorMinX = doorCenterX - DoorWidth * 0.5f, doorMaxX = doorCenterX + DoorWidth * 0.5f;
            var frontLeftWins = new List<float>();
            var frontRightWins = new List<float>();
            foreach (float wx in frontXs)
            {
                if (wx < doorCenterX) frontLeftWins.Add(wx);
                else frontRightWins.Add(wx);
            }
            AddWallSegment(boxes, true, frontZ, left, doorMinX, y0, y1, sill, winTop, frontLeftWins, ww);
            AddWallBox(boxes, true, frontZ, doorMinX, doorMaxX, y0 + DoorHeight, y1);
            AddWallSegment(boxes, true, frontZ, doorMaxX, right, y0, y1, sill, winTop, frontRightWins, ww);
        }
        else
        {
            AddWallSegment(boxes, true, frontZ, left, right, y0, y1, sill, winTop, frontXs, ww);
        }

        AddWallSegment(boxes, true, back - WallThickness * 0.5f, left, right, y0, y1, sill, winTop, backXs, ww);

        float sideMinZ = front + WallThickness, sideMaxZ = back - WallThickness;
        AddWallSegment(boxes, false, left + WallThickness * 0.5f, sideMinZ, sideMaxZ, y0, y1, sill, winTop, leftZs, ww);
        AddWallSegment(boxes, false, right - WallThickness * 0.5f, sideMinZ, sideMaxZ, y0, y1, sill, winTop, rightZs, ww);

        return boxes;
    }

    static void AddWallBox(List<(Vector3 center, Vector3 size)> boxes, bool alongX, float fixedCoord, float u0, float u1, float y0, float y1)
    {
        float uLen = u1 - u0, yLen = y1 - y0;
        if (uLen <= 1e-4f || yLen <= 1e-4f) return;
        float uMid = (u0 + u1) * 0.5f, yMid = (y0 + y1) * 0.5f;
        boxes.Add((
            alongX ? new Vector3(uMid, yMid, fixedCoord) : new Vector3(fixedCoord, yMid, uMid),
            alongX ? new Vector3(uLen, yLen, WallThickness) : new Vector3(WallThickness, yLen, uLen)
        ));
    }

    static void AddWallSegment(List<(Vector3 center, Vector3 size)> boxes, bool alongX, float fixedCoord,
        float u0, float u1, float y0, float y1, float sill, float winTop, List<float> winCenters, float ww)
    {
        if (winCenters.Count == 0)
        {
            AddWallBox(boxes, alongX, fixedCoord, u0, u1, y0, y1);
            return;
        }
        AddWallBox(boxes, alongX, fixedCoord, u0, u1, y0, sill);
        AddWallBox(boxes, alongX, fixedCoord, u0, u1, winTop, y1);
        winCenters.Sort();
        float cursor = u0;
        foreach (float wc in winCenters)
        {
            float wStart = Mathf.Max(u0, wc - ww * 0.5f);
            float wEnd = Mathf.Min(u1, wc + ww * 0.5f);
            AddWallBox(boxes, alongX, fixedCoord, cursor, wStart, sill, winTop);
            cursor = Mathf.Max(cursor, wEnd);
        }
        AddWallBox(boxes, alongX, fixedCoord, cursor, u1, sill, winTop);
    }

    // Corner posts and plates on every body; on timber-frame plaster, studs and braces; on stone or noble walls, corner quoins and stone trim.
    static void Trim(FurnitureKit k, HouseFinishes f, HouseLayout L, Vector3 c, Vector3 size, bool timber, bool quoins, bool hollow = false, int storey = 0)
    {
        float hx = size.x / 2, hz = size.z / 2, y0 = c.y - size.y / 2, y1 = c.y + size.y / 2;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                if (quoins)
                    for (float y = y0; y < y1 - 0.1f; y += 0.36f)
                    {
                        bool wide = Mathf.RoundToInt((y - y0) / 0.36f) % 2 == 0;
                        k.Box(f.Quoin, new Vector3(c.x + sx * (hx - (wide ? 0.2f : 0.14f)), y + 0.17f, c.z + sz * (hz - (wide ? 0.14f : 0.2f))),
                            new Vector3(wide ? 0.44f : 0.32f, 0.32f, wide ? 0.32f : 0.44f) + new Vector3(0.04f, 0, 0.04f));
                    }
                else k.Box(f.Frame, new Vector3(c.x + sx * (hx - 0.07f), c.y, c.z + sz * (hz - 0.07f)), new Vector3(0.18f, size.y, 0.18f));
            }
        bool hasDoor = storey == 0;
        float doorMinX = L.X + L.DoorX - DoorWidth * 0.5f, doorMaxX = L.X + L.DoorX + DoorWidth * 0.5f;
        if (quoins)
        {
            if (L.District == District.Noble)
            {
                if (hollow)
                    PerimeterPlates(k, f.Quoin, c, size, y0 + 0.07f, y1 - 0.07f, 0.14f, 0.04f, hasDoor, doorMinX, doorMaxX);
                else
                {
                    k.Box(f.Quoin, new Vector3(c.x, y0 + 0.07f, c.z), new Vector3(size.x + 0.08f, 0.14f, size.z + 0.08f));
                    k.Box(f.Quoin, new Vector3(c.x, y1 - 0.07f, c.z), new Vector3(size.x + 0.08f, 0.14f, size.z + 0.08f));
                }
            }
            return;
        }
        if (hollow)
            PerimeterPlates(k, f.Frame, c, size, y0 + 0.08f, y1 - 0.08f, 0.16f, 0.02f, hasDoor, doorMinX, doorMaxX);
        else
        {
            k.Box(f.Frame, new Vector3(c.x, y0 + 0.08f, c.z), new Vector3(size.x + 0.04f, 0.16f, size.z + 0.04f));
            k.Box(f.Frame, new Vector3(c.x, y1 - 0.08f, c.z), new Vector3(size.x + 0.04f, 0.16f, size.z + 0.04f));
        }
        if (!timber) return;
        List<float> frontWins = null, backWins = null;
        float ww = 0f;
        if (hollow)
        {
            frontWins = new List<float>();
            backWins = new List<float>();
            CollectWindows(L, storey, frontWins, backWins, null, null);
            (_, ww, _, _) = WindowMetrics(L.District);
        }
        bool OverlapsOpening(float x0, float x1, List<float> wins, bool checkDoor)
        {
            if (!hollow) return false;
            if (checkDoor && x1 > doorMinX && x0 < doorMaxX) return true;
            foreach (float wx in wins)
                if (x1 > wx - ww * 0.5f && x0 < wx + ww * 0.5f) return true;
            return false;
        }
        // Studs and a few braces on the front and back faces, between the openings' bays.
        foreach (float sz in new[] { -1f, 1f })
        {
            var faceWins = sz < 0 ? frontWins : backWins;
            bool checkDoor = hasDoor && sz < 0;
            int bays = Mathf.Max(2, Mathf.RoundToInt(size.x / 1.3f));
            for (int i = 1; i < bays; i++)
            {
                float x = c.x - hx + size.x * i / bays;
                if (!OverlapsOpening(x - 0.07f, x + 0.07f, faceWins, checkDoor))
                    k.Box(f.Frame, new Vector3(x, c.y, c.z + sz * (hz + 0.015f)), new Vector3(0.14f, size.y - 0.2f, 0.04f));
                if (k.Chance(0.35f))
                {
                    float nx = c.x - hx + size.x * (i + (k.Chance(0.5f) ? 1 : -1)) / bays;
                    if (!OverlapsOpening(Mathf.Min(x, nx) - 0.06f, Mathf.Max(x, nx) + 0.06f, faceWins, checkDoor))
                        k.Beam(f.Frame, new Vector3(x, y0 + 0.16f, c.z + sz * (hz + 0.02f)), new Vector3(nx, y1 - 0.16f, c.z + sz * (hz + 0.02f)), 0.03f, 0.12f);
                }
            }
        }
    }

    static void PerimeterPlates(FurnitureKit k, Finish mat, Vector3 c, Vector3 size, float botY, float topY, float plateH, float overhang, bool hasDoor, float doorMinX, float doorMaxX)
    {
        float hx = size.x * 0.5f, hz = size.z * 0.5f;
        float thick = WallThickness + overhang;
        float frontZ = c.z - hz - overhang * 0.5f + thick * 0.5f;
        float backZ = c.z + hz + overhang * 0.5f - thick * 0.5f;
        float fullW = size.x + 2f * overhang;
        float leftX = c.x - hx - overhang * 0.5f + thick * 0.5f;
        float rightX = c.x + hx + overhang * 0.5f - thick * 0.5f;
        float sideD = size.z - 2f * WallThickness;
        float minX = c.x - hx - overhang, maxX = c.x + hx + overhang;
        // Top plate runs all around; bottom plate leaves the ground-storey doorway threshold open.
        foreach (float y in hasDoor ? new[] { topY } : new[] { botY, topY })
            k.Box(mat, new Vector3(c.x, y, frontZ), new Vector3(fullW, plateH, thick));
        foreach (float y in new[] { botY, topY })
        {
            k.Box(mat, new Vector3(c.x, y, backZ), new Vector3(fullW, plateH, thick));
            k.Box(mat, new Vector3(leftX, y, c.z), new Vector3(thick, plateH, sideD));
            k.Box(mat, new Vector3(rightX, y, c.z), new Vector3(thick, plateH, sideD));
        }
        if (hasDoor)
        {
            float leftSpan = doorMinX - minX;
            if (leftSpan > 1e-3f) k.Box(mat, new Vector3((minX + doorMinX) * 0.5f, botY, frontZ), new Vector3(leftSpan, plateH, thick));
            float rightSpan = maxX - doorMaxX;
            if (rightSpan > 1e-3f) k.Box(mat, new Vector3((doorMaxX + maxX) * 0.5f, botY, frontZ), new Vector3(rightSpan, plateH, thick));
        }
    }

    // Windows on all four walls of one storey (the door's bay left free on the ground floor's front).
    static void Openings(FurnitureKit k, HouseFinishes f, HouseLayout L, float y, int storey, float front, float back, bool pane = true)
    {
        var (sillOffset, ww, wh, _) = WindowMetrics(L.District);
        float sill = y + sillOffset;
        var frontXs = new List<float>();
        var backXs = new List<float>();
        var leftZs = new List<float>();
        var rightZs = new List<float>();
        CollectWindows(L, storey, frontXs, backXs, leftZs, rightZs);
        foreach (float x in frontXs)
            Window(k, f, L, new Vector3(x, sill, front), 0, ww, wh, storey == 0 && L.FlowerBoxes, pane);
        foreach (float x in backXs)
            Window(k, f, L, new Vector3(x, sill, back), 180, ww, wh, false, pane);
        foreach (float sz in leftZs)
            Window(k, f, L, new Vector3(L.X - L.W / 2, sill, sz), 90, ww, wh, false, pane);
        foreach (float sz in rightZs)
            Window(k, f, L, new Vector3(L.X + L.W / 2, sill, sz), -90, ww, wh, false, pane);
    }

    static void WingWindows(FurnitureKit k, HouseFinishes f, HouseLayout L, Vector3 c)
    {
        float ww = L.District == District.Outer ? OuterWindowW : 0.7f;
        float wh = L.District == District.Outer ? OuterWindowH : 0.95f;
        float sill = L.Plinth + (L.District == District.Outer ? OuterWindowSill : 0.95f);
        Window(k, f, L, new Vector3(c.x, sill, c.z - L.WingD / 2), 0, ww, wh, L.FlowerBoxes);
        Window(k, f, L, new Vector3(c.x + L.WingSide * L.WingW / 2, sill, c.z), L.WingSide < 0 ? 90 : -90, ww, wh, false);
    }

    static void FrontWingWindows(FurnitureKit k, HouseFinishes f, HouseLayout L, Vector3 c, float side)
    {
        float sill = L.Plinth + NobleWindowSill;
        Window(k, f, L, new Vector3(c.x, sill, c.z - L.FrontWingD / 2), 0, NobleWindowW * 0.92f, NobleWindowH, L.FlowerBoxes);
        Window(k, f, L, new Vector3(c.x + side * L.FrontWingW / 2, sill, c.z), side < 0 ? 90 : -90, NobleWindowW * 0.92f, NobleWindowH, false);
    }

    // A window on a wall whose outside faces -z in the frame (at, yaw): pane, frame and mullions, sill, shutters, flowers.
    static void WindowCore(FurnitureKit k, Finish window, Finish frame, Vector3 at, float yaw, float w, float h, bool pane = true)
    {
        k.Push(at, yaw);
        if (pane) k.Box(window, new Vector3(0, h / 2, -0.02f), new Vector3(w, h, 0.06f));
        k.Box(frame, new Vector3(0, h + 0.05f, -0.04f), new Vector3(w + 0.2f, 0.1f, 0.08f));
        k.Box(frame, new Vector3(0, -0.04f, -0.07f), new Vector3(w + 0.24f, 0.08f, 0.16f));
        foreach (float s in new[] { -1f, 1f }) k.Box(frame, new Vector3(s * (w / 2 + 0.05f), h / 2, -0.04f), new Vector3(0.1f, h, 0.08f));
        k.Box(frame, new Vector3(0, h / 2, -0.05f), new Vector3(0.05f, h, 0.03f));
        k.Box(frame, new Vector3(0, h * 0.55f, -0.05f), new Vector3(w, 0.05f, 0.03f));
        k.Pop();
    }

    static void Window(FurnitureKit k, HouseFinishes f, HouseLayout L, Vector3 at, float yaw, float w, float h, bool flowers, bool pane = true)
    {
        WindowCore(k, f.Window, f.Frame, at, yaw, w, h, pane);
        if (!L.Shutters && !flowers) return;
        k.Push(at, yaw);
        if (L.Shutters)
        {
            float leafW = Mathf.Min(w * 0.42f, 0.36f);
            foreach (float s in new[] { -1f, 1f })
            {
                float cx = s * (w / 2 + 0.1f + leafW / 2 + 0.01f);
                k.Box(f.Paint, new Vector3(cx, h / 2, -0.05f), new Vector3(leafW, h, 0.04f));
                k.Box(f.Frame, new Vector3(cx, h * 0.25f, -0.075f), new Vector3(leafW - 0.06f, 0.04f, 0.015f));
                k.Box(f.Frame, new Vector3(cx, h * 0.75f, -0.075f), new Vector3(leafW - 0.06f, 0.04f, 0.015f));
            }
        }
        if (flowers)
        {
            k.Box(f.Wood, new Vector3(0, -0.17f, -0.2f), new Vector3(w + 0.1f, 0.2f, 0.22f));
            for (int i = 0; i < 5; i++)
                k.Ball(Plain(Blooms[k.Int(0, Blooms.Length - 1)], 0, 0.3f), new Vector3(-w / 2 + (i + 0.5f) * (w + 0.1f) / 5, -0.03f, -0.2f + k.Range(-0.04f, 0.04f)), Vector3.one * k.Range(0.12f, 0.18f));
        }
        k.Pop();
    }

    // The front door: frame, painted planks, iron studs and ring, a lintel; a porch roof on brackets or a columned portico.
    static void Door(FurnitureKit k, HouseFinishes f, HouseLayout L, bool withLeaf = true)
    {
        const float W = DoorWidth, H = DoorHeight;
        k.Push(new Vector3(L.X + L.DoorX, L.Plinth, L.Front), 0);
        if (withLeaf) DoorLeaf(k, f, -W * 0.5f);
        foreach (float s in new[] { -1f, 1f }) k.Box(f.Frame, new Vector3(s * (W / 2 + 0.07f), H / 2, -0.05f), new Vector3(0.14f, H, 0.12f));
        k.Box(f.Frame, new Vector3(0, H + 0.08f, -0.05f), new Vector3(W + 0.4f, 0.16f, 0.14f));
        if (L.ColumnedEntrance)
        {
            const float ColX = 0.78f, ColZ = -0.94f, PedH = 0.46f, PedHalf = 1.06f;
            foreach (float s in new[] { -1f, 1f })
            {
                k.Box(f.Quoin, new Vector3(s * ColX, 0.09f, ColZ), new Vector3(0.26f, 0.18f, 0.26f));
                k.Rod(f.Quoin, new Vector3(s * ColX, 0.18f, ColZ), new Vector3(s * ColX, H + 0.14f, ColZ), 0.10f);
                k.Box(f.Quoin, new Vector3(s * ColX, H + 0.19f, ColZ), new Vector3(0.28f, 0.10f, 0.28f));
            }
            k.Box(f.Quoin, new Vector3(0, H + 0.33f, -0.54f), new Vector3(2.02f, 0.18f, 1.12f));
            float pedA = Mathf.Atan2(PedH, PedHalf);
            float slopeW = Mathf.Sqrt(PedH * PedH + PedHalf * PedHalf) + 0.06f;
            foreach (float s in new[] { -1f, 1f })
                k.Box(f.Roof, new Vector3(s * PedHalf * 0.5f, H + 0.42f + PedH * 0.5f + 0.03f, -0.56f),
                    new Vector3(slopeW, 0.07f, 1.24f), new Vector3(0, 0, -s * pedA * Mathf.Rad2Deg));
            var pediment = new[] { new Vector2(-1.0f, 0), new Vector2(1.0f, 0), new Vector2(0, PedH) };
            k.Shape(f.Quoin, k.Temp(Extrude(pediment, 0.54f)), new Vector3(0, H + 0.42f, -0.54f));
        }
        else if (L.Porch)
        {
            const float Depth = 0.9f, Half = 0.85f;
            float a = 28 * Mathf.Deg2Rad;
            foreach (float s in new[] { -1f, 1f })
            {
                k.Box(f.Roof, new Vector3(s * Half / 2 * Mathf.Cos(a), H + 0.42f - Half / 2 * Mathf.Sin(a) + 0.04f, -Depth / 2),
                    new Vector3(Half / Mathf.Cos(a) + 0.05f, 0.06f, Depth + 0.1f), new Vector3(0, 0, -s * a * Mathf.Rad2Deg));
                k.Beam(f.Frame, new Vector3(s * (W / 2 + 0.07f), H - 0.4f, -0.08f), new Vector3(s * (W / 2 + 0.07f), H + 0.12f, -Depth + 0.05f), 0.08f, 0.08f);
            }
            k.Box(f.Frame, new Vector3(0, H + 0.42f + 0.06f, -Depth / 2), new Vector3(0.1f, 0.1f, Depth + 0.12f));
            var gable = new[] { new Vector2(-Half, H + 0.06f), new Vector2(Half, H + 0.06f), new Vector2(0, H + 0.06f + Half * Mathf.Tan(a)) };
            k.Shape(f.Frame, k.Temp(Extrude(gable, 0.03f)), new Vector3(0, 0, -Depth + 0.03f));
        }
        k.Pop();
    }

    static void DoorLeaf(FurnitureKit k, HouseFinishes f, float leftEdgeX)
    {
        const float W = DoorWidth, H = DoorHeight;
        float cx = leftEdgeX + W * 0.5f;
        k.Box(f.Paint, new Vector3(cx, H / 2, -0.04f), new Vector3(W, H, 0.08f));
        for (int i = 1; i < 4; i++) k.Box(f.Frame, new Vector3(leftEdgeX + W * i / 4, H / 2, -0.085f), new Vector3(0.025f, H - 0.1f, 0.01f));
        foreach (float y in new[] { 0.4f, 1.6f }) k.Box(f.Metal, new Vector3(cx, y, -0.09f), new Vector3(W - 0.1f, 0.05f, 0.015f));
        k.Shape(f.Metal, k.Temp(Ring(0.06f, 0.008f)), new Vector3(leftEdgeX + W * 0.8f, 1.0f, -0.1f));
    }

    static void BuildOpenDoor(int seed, FurnitureStyle style, HouseFinishes f, HouseLayout L, Transform parent)
    {
        var dk = new FurnitureKit(seed, style);
        DoorLeaf(dk, f, 0f);
        var doorGo = dk.Build("Puerta");
        doorGo.transform.SetParent(parent, false);
        doorGo.transform.localPosition = new Vector3(L.X + L.DoorX - DoorWidth * 0.5f, L.Plinth, L.Front);
        var col = doorGo.AddComponent<BoxCollider>();
        col.center = new Vector3(DoorWidth * 0.5f, DoorHeight * 0.5f, -0.04f);
        col.size = new Vector3(DoorWidth, DoorHeight, 0.08f);
    }

    // A roof over a body of half sizes hx (along x) and hz (along z) whose walls end at top: a gable with its ridge along x
    // (kind 0), along z (1, the gable faces the street) or a hipped roof (2). Returns the ridge's height.
    static float Roof(FurnitureKit k, HouseFinishes f, HouseLayout L, Vector3 top, float hx, float hz, int kind, float pitch, Finish gableWall)
    {
        const float Over = 0.4f, Thick = 0.14f;
        float a = pitch * Mathf.Deg2Rad, tan = Mathf.Tan(a);
        if (kind == 2)
        {
            float run = Mathf.Min(hx, hz), rise = run * tan;
            k.Shape(f.Roof, k.Temp(Hip(hx + Over, hz + Over, run + Over, (run + Over) * tan)), top + Vector3.down * Over * tan);
            k.Box(f.Frame, top + new Vector3(0, rise + 0.02f, 0), hx >= hz ? new Vector3(2 * (hx - run) + 0.2f, 0.1f, 0.1f) : new Vector3(0.1f, 0.1f, 2 * (hz - run) + 0.2f));
            return top.y + rise;
        }
        // Built along local x; turned a quarter for a ridge along z.
        float along = kind == 0 ? hx : hz, across = kind == 0 ? hz : hx;
        k.Push(top, kind == 0 ? 0 : 90);
        float riseAcross = across * tan, len = (across + Over) / Mathf.Cos(a);
        foreach (float s in new[] { -1f, 1f })
        {
            var normal = new Vector3(0, Mathf.Cos(a), s * Mathf.Sin(a));
            var mid = new Vector3(0, (riseAcross - Over * tan) / 2, s * (across + Over) / 2);
            k.Box(f.Roof, mid + normal * Thick / 2, new Vector3(2 * (along + Over), Thick, len), new Vector3(s * pitch, 0, 0));
            k.Box(f.Frame, mid + normal * Thick / 2 + new Vector3(0, 0, 0) + Vector3.right * (along + Over), new Vector3(0.06f, Thick + 0.12f, len), new Vector3(s * pitch, 0, 0));
            k.Box(f.Frame, mid + normal * Thick / 2 - Vector3.right * (along + Over), new Vector3(0.06f, Thick + 0.12f, len), new Vector3(s * pitch, 0, 0));
        }
        k.Box(f.Roof, new Vector3(0, riseAcross + Thick / Mathf.Cos(a) + 0.02f, 0), new Vector3(2 * (along + Over) + 0.06f, 0.12f, 0.32f));
        var triangle = new[] { new Vector2(-across, 0), new Vector2(across, 0), new Vector2(0, riseAcross) };
        foreach (float s in new[] { -1f, 1f })
        {
            k.Shape(gableWall, k.Temp(Extrude(triangle, 0.1f)), new Vector3(s * (along - 0.1f), 0, 0), new Vector3(0, 90, 0));
            k.Box(f.Frame, new Vector3(s * (along + 0.01f), riseAcross * 0.42f, 0), new Vector3(0.05f, 0.12f, across * 1.1f));
            k.Box(f.Frame, new Vector3(s * (along + 0.01f), riseAcross * 0.5f, 0), new Vector3(0.05f, riseAcross - 0.1f, 0.14f));
            // A small vent window high in the gable.
            if (riseAcross > 1.4f) k.Box(f.Window, new Vector3(s * (along + 0.02f), riseAcross * 0.62f, 0), new Vector3(0.04f, 0.42f, 0.36f));
        }
        k.Pop();
        return top.y + riseAcross;
    }

    // A closed hipped roof: rectangle ±ax, ±az at y 0, ridge at height h, each end sloping in by run.
    static Mesh Hip(float ax, float az, float run, float h)
    {
        var m = new MeshBuilder();
        bool alongX = ax >= az;
        float rx = alongX ? ax - run : 0, rz = alongX ? 0 : az - run;
        Vector3 b0 = new Vector3(-ax, 0, -az), b1 = new Vector3(ax, 0, -az), b2 = new Vector3(ax, 0, az), b3 = new Vector3(-ax, 0, az);
        Vector3 r0 = new Vector3(-rx, h, -rz), r1 = new Vector3(rx, h, rz);
        void Face(Vector3 outward, params Vector3[] p)
        {
            var idx = new int[p.Length];
            for (int i = 0; i < p.Length; i++) idx[i] = m.Add(p[i]);
            bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), outward) < 0;
            for (int i = 1; i + 1 < p.Length; i++)
                if (flip) m.Tri(idx[0], idx[i + 1], idx[i]); else m.Tri(idx[0], idx[i], idx[i + 1]);
        }
        if (alongX)
        {
            Face(new Vector3(0, 1, -1), b0, b1, r1, r0);
            Face(new Vector3(0, 1, 1), b2, b3, r0, r1);
            Face(new Vector3(-1, 1, 0), b3, b0, r0);
            Face(new Vector3(1, 1, 0), b1, b2, r1);
        }
        else
        {
            Face(new Vector3(-1, 1, 0), b3, b0, r0, r1);
            Face(new Vector3(1, 1, 0), b1, b2, r1, r0);
            Face(new Vector3(0, 1, -1), b0, b1, r0);
            Face(new Vector3(0, 1, 1), b2, b3, r1);
        }
        Face(Vector3.down, b0, b1, b2, b3);
        return m.Build("Tejado a cuatro aguas", true);
    }

    // Poles and boards round a house being enlarged.
    static void Scaffolding(FurnitureKit k, HouseLayout L)
    {
        var s = k.S;
        float h = L.WallTop + 1.2f;
        float x0 = Mathf.Max(-PlotHalfWidth + 0.15f, L.X - L.W / 2 - 0.5f);
        float x1 = Mathf.Min(PlotHalfWidth - 0.15f, L.X + L.W / 2 + 0.5f);
        float z = Mathf.Max(-PlotHalfDepth + 0.6f, L.Front - 0.6f);
        int n = Mathf.Max(2, Mathf.CeilToInt((x1 - x0) / 2f));
        for (int i = 0; i <= n; i++)
        {
            float x = x0 + (x1 - x0) * i / n;
            k.Rod(s.Wood, new Vector3(x, 0, z), new Vector3(x, h, z), 0.05f);
            k.Rod(s.Wood, new Vector3(x, 0, z + 0.9f), new Vector3(x, h, z + 0.9f), 0.05f);
        }
        for (float y = 1.4f; y < h - 0.3f; y += 1.6f)
        {
            k.Rod(s.Wood, new Vector3(x0, y, z), new Vector3(x1, y, z), 0.04f);
            k.Box(s.Planks, new Vector3((x0 + x1) / 2, y + 0.05f, z + 0.45f), new Vector3(x1 - x0, 0.05f, 0.8f));
        }
        k.Beam(s.Wood, new Vector3(x0, 0.3f, z), new Vector3(x0 + 2f, h - 0.5f, z), 0.05f, 0.05f);
    }

    // Piles in the yard: lumber, cut stone, sacks; what the next stage needs.
    static void Materials(FurnitureKit k, HouseFinishes f, HouseLayout L, HomeStage stage)
    {
        float x = L.X + L.DoorX >= 0 ? PlotHalfWidth - 1.3f : -PlotHalfWidth + 1.3f, z = -PlotHalfDepth + 1.7f; // the door's side: the yard has the other
        k.Push(new Vector3(x, 0, z), k.Range(-10f, 10f));
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 4 - row; i++)
                k.Box(i % 2 == 0 ? f.Wood : k.S.Wood, new Vector3(-0.42f + 0.28f * i + 0.14f * row, 0.07f + 0.14f * row, 0), new Vector3(0.24f, 0.13f, 2.2f));
        if (stage < HomeStage.Frame || k.Chance(0.5f))
            for (int i = 0; i < 5; i++)
                k.Box(f.Stone, new Vector3(0.75f + 0.2f * (i % 2), 0.15f + 0.3f * (i / 2), -0.6f + 0.42f * (i % 3)), new Vector3(0.38f, 0.28f, 0.38f), new Vector3(0, k.Range(-8f, 8f), 0));
        var sack = Tinted(Linen, Weave, 0.3f, 0.05f);
        k.Ball(sack, new Vector3(-0.8f, 0.24f, 0.7f), new Vector3(0.44f, 0.48f, 0.4f));
        k.Pop();
    }

    // Round the plot: pickets, a low stone wall or a hedge, open at the gate in front of the door; nothing for some.
    static void Fence(FurnitureKit k, HouseFinishes f, HouseLayout L)
    {
        if (L.Fence == 0) return;
        float ex = PlotHalfWidth - 0.3f, ez = PlotHalfDepth - 0.3f;
        float gate = Mathf.Clamp(L.X + L.DoorX, -ex + 0.8f, ex - 0.8f);
        var runs = new List<(Vector3 a, Vector3 b)>
        {
            (new Vector3(-ex, 0, -ez), new Vector3(gate - 0.65f, 0, -ez)), (new Vector3(gate + 0.65f, 0, -ez), new Vector3(ex, 0, -ez)),
            (new Vector3(-ex, 0, -ez), new Vector3(-ex, 0, ez)), (new Vector3(ex, 0, -ez), new Vector3(ex, 0, ez)),
        };
        if (L.Fence != 3) runs.Add((new Vector3(-ex, 0, ez), new Vector3(ex, 0, ez)));
        var hedge = Tinted(Hedge, Weave, 0.5f, 0.05f);
        foreach (var (a, b) in runs)
        {
            float len = Vector3.Distance(a, b);
            if (len < 0.2f) continue;
            var mid = (a + b) / 2;
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            switch (L.Fence)
            {
                case 1:
                    foreach (float y in new[] { 0.3f, 0.7f })
                        k.Box(f.Wood, mid + Up * y, alongX ? new Vector3(len, 0.06f, 0.04f) : new Vector3(0.04f, 0.06f, len));
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.22f));
                    for (int i = 0; i <= n; i++)
                    {
                        var p = Vector3.Lerp(a, b, i / (float)n);
                        bool post = i % 8 == 0 || i == n;
                        k.Box(post ? f.Frame : f.Wood, p + Up * (post ? 0.5f : 0.43f), post ? new Vector3(0.1f, 1.0f, 0.1f) : new Vector3(0.08f, 0.86f, 0.03f));
                    }
                    break;
                case 2:
                    k.Box(f.Stone, mid + Up * 0.3f, alongX ? new Vector3(len + 0.35f, 0.6f, 0.35f) : new Vector3(0.35f, 0.6f, len + 0.35f));
                    k.Box(f.Stone, mid + Up * 0.63f, alongX ? new Vector3(len + 0.4f, 0.07f, 0.42f) : new Vector3(0.42f, 0.07f, len + 0.4f));
                    break;
                default:
                    k.Box(hedge, mid + Up * 0.5f, alongX ? new Vector3(len, 1.0f, 0.5f) : new Vector3(0.5f, 1.0f, len));
                    for (float t = 0.5f; t < len; t += 1.1f)
                        k.Ball(hedge, Vector3.Lerp(a, b, t / len) + Up * 1.0f, new Vector3(0.55f, 0.4f, 0.55f));
                    break;
            }
        }
        if (L.Fence != 3)
            foreach (float s in new[] { -1f, 1f })
                k.Box(L.Fence == 2 ? f.Stone : f.Frame, new Vector3(gate + s * 0.7f, 0.55f, -ez), new Vector3(0.2f, 1.1f, 0.2f));
        // Stepping stones from the gate to the door.
        var door = L.DoorStep;
        int stones = Mathf.Max(2, Mathf.RoundToInt((door.z + ez) / 0.75f));
        for (int i = 0; i < stones; i++)
        {
            var p = Vector3.Lerp(new Vector3(gate, 0, -ez + 0.3f), door, (i + 0.5f) / stones);
            k.Box(f.Stone, new Vector3(p.x + k.Range(-0.06f, 0.06f), 0.04f, p.z), new Vector3(0.6f, 0.08f, 0.46f), new Vector3(0, k.Range(-12f, 12f), 0));
        }
    }

    // One thing in the yard, by the side of the house away from the door: vegetables, a woodpile, flowers and a bench,
    // a small tree and a clothesline, or (noble) a garden with flowers, a bench and a small tree.
    static void Yard(FurnitureKit k, HouseFinishes f, HouseLayout L)
    {
        float sideX = L.X + L.DoorX >= 0 ? -1 : 1;
        var spot = new Vector3(sideX * (PlotHalfWidth - 1.4f), 0, -PlotHalfDepth + 1.5f); // the front corner of the yard
        float strip = PlotHalfWidth - 0.2f - sideX * (L.X + sideX * L.W / 2);             // free width beside the house on that side
        switch (L.Yard)
        {
            case 0:
                k.Push(spot, 0);
                k.Box(Tinted(Soil, Plaster, 0.6f, 0.05f), new Vector3(0, 0.07f, 0), new Vector3(1.8f, 0.14f, 1.6f));
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 4; i++)
                        k.Ball(Tinted(Color.Lerp(Hedge, new Color(0.45f, 0.62f, 0.22f), k.Range(0f, 1f)), Weave, 0.3f, 0.05f), new Vector3(-0.6f + 0.4f * i, 0.22f, -0.5f + 0.5f * row), Vector3.one * k.Range(0.22f, 0.32f));
                k.Pop();
                break;
            case 1:
                // Logs stacked under a little lean-to roof, and a barrel.
                k.Push(spot + new Vector3(0, 0, -0.25f), 0);
                for (int row = 0; row < 4; row++)
                    for (int i = 0; i < 7 - row; i++)
                    {
                        var c = new Vector3(-0.78f + 0.26f * i + 0.13f * row, 0.13f + 0.22f * row, 0);
                        k.Rod(i % 3 == 0 ? k.S.DarkWood : f.Wood, c + Vector3.forward * 0.25f, c - Vector3.forward * 0.25f, 0.12f);
                    }
                foreach (float x in new[] { -1f, 1f }) k.Box(k.S.DarkWood, new Vector3(x, 0.6f, 0.3f), new Vector3(0.08f, 1.2f, 0.08f));
                k.Box(f.Roof, new Vector3(0, 1.15f, 0), new Vector3(2.2f, 0.06f, 0.8f), new Vector3(-12, 0, 0));
                k.Pop();
                BarrelAt(k, spot + new Vector3(-sideX * 1.4f, 0, 0.1f), Quaternion.Euler(0, k.Range(0, 360f), 0), 0.85f, 0.3f, false);
                break;
            case 2:
                k.Push(spot, 0);
                for (int i = 0; i < 9; i++)
                    k.Ball(Plain(Blooms[k.Int(0, Blooms.Length - 1)], 0, 0.3f), new Vector3(k.Range(-0.8f, 0.8f), 0.12f, k.Range(-0.5f, 0.5f)), Vector3.one * k.Range(0.2f, 0.32f));
                k.Pop();
                k.Push(spot + new Vector3(0, 0, -0.65f), 180); // against the front fence, looking at the house
                BenchAt(k, Bench(k, 1.3f, true));
                k.Pop();
                break;
            case 4:
            {
                // Noble garden: stone-edged flower bed, a bench, and a small ornamental tree in the front yard.
                float treeZ = -PlotHalfDepth + 1.25f;
                var treeAt = new Vector3(sideX * (PlotHalfWidth - 1.35f), 0, treeZ);
                k.Rod(k.S.DarkWood, treeAt, treeAt + Up * 1.45f, 0.09f);
                k.Ball(Tinted(Hedge, Weave, 0.5f, 0.05f), treeAt + Up * 1.95f, new Vector3(1.35f, 1.25f, 1.35f));
                k.Ball(Tinted(Color.Lerp(Hedge, Color.white, 0.12f), Weave, 0.5f, 0.05f), treeAt + new Vector3(-sideX * 0.28f, 2.3f, -0.15f), new Vector3(0.85f, 0.8f, 0.85f));

                var bedAt = new Vector3(sideX * (PlotHalfWidth - 3.0f), 0, -PlotHalfDepth + 1.25f);
                k.Push(bedAt, 0);
                k.Box(f.Stone, new Vector3(0, 0.06f, 0), new Vector3(1.56f, 0.12f, 0.96f));
                k.Box(Tinted(Soil, Plaster, 0.6f, 0.05f), new Vector3(0, 0.09f, 0), new Vector3(1.38f, 0.1f, 0.78f));
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 4; i++)
                        k.Ball(Plain(Blooms[(row * 3 + i + k.Int(0, Blooms.Length - 1)) % Blooms.Length], 0, 0.3f),
                            new Vector3(-0.48f + 0.32f * i, 0.22f, -0.18f + 0.36f * row), Vector3.one * k.Range(0.2f, 0.28f));
                k.Pop();

                k.Push(new Vector3(sideX * (PlotHalfWidth - 4.5f), 0, -PlotHalfDepth + 1.0f), 180);
                BenchAt(k, Bench(k, 1.35f, true));
                k.Pop();
                break;
            }
            default:
                k.Rod(k.S.DarkWood, spot, spot + Up * 1.6f, 0.11f);
                k.Ball(Tinted(Hedge, Weave, 0.5f, 0.05f), spot + Up * 2.2f, new Vector3(1.8f, 1.6f, 1.8f));
                k.Ball(Tinted(Color.Lerp(Hedge, Color.white, 0.12f), Weave, 0.5f, 0.05f), spot + new Vector3(0.4f, 2.6f, -0.2f), new Vector3(1.1f, 1.0f, 1.1f));
                if (strip < 1.0f) break; // no room beside the house for a clothesline
                var line0 = new Vector3(sideX * (PlotHalfWidth - 0.2f - strip / 2), 0, L.Z + L.D / 2 - 0.2f);
                var line1 = new Vector3(line0.x, 0, L.Z - L.D / 2 + 0.4f);
                foreach (var p in new[] { line0, line1 }) k.Rod(f.Wood, p, p + Up * 1.7f, 0.04f);
                k.Beam(Plain(Linen), line0 + Up * 1.62f, line1 + Up * 1.62f, 0.01f, 0.01f);
                for (int i = 0; i < 3; i++)
                    k.Box(Tinted(i == 1 ? Paints[L.Paint] : Linen, Weave, 0.3f, 0.05f), Vector3.Lerp(line0, line1, 0.25f + 0.25f * i) + Up * 1.3f, new Vector3(0.02f, 0.62f, 0.5f));
                break;
        }
    }

    // ---------- Tents ----------

    static readonly Color[] Canvas =
    {
        new Color(0.86f, 0.82f, 0.70f), new Color(0.76f, 0.68f, 0.50f), new Color(0.62f, 0.52f, 0.38f), new Color(0.56f, 0.58f, 0.52f),
        new Color(0.44f, 0.50f, 0.36f), new Color(0.42f, 0.50f, 0.62f), new Color(0.68f, 0.38f, 0.28f), new Color(0.52f, 0.26f, 0.28f),
    };
    static readonly Color[] Stripes =
    {
        new Color(0.82f, 0.62f, 0.22f), new Color(0.20f, 0.30f, 0.55f), new Color(0.62f, 0.14f, 0.12f), new Color(0.16f, 0.38f, 0.22f),
        new Color(0.92f, 0.90f, 0.84f), new Color(0.32f, 0.20f, 0.42f),
    };

    // The tents modelled in Blender (herramientas/blender/carpas.py, FALLOS 2026-12-07 #20): four shapes, three cuts of each,
    // door towards -z. Their materials are rebuilt by name: canvas and trim in the owner's colours, wood and rope.
    public const string TentModelPrefix = "Modelos/Carpas/carpa_";
    static readonly string[] TentModelShapes = { "conica", "campana", "piramide", "pared" }; // by the shape index below
    const int TentModelCuts = 3;
    static readonly float[] TentDoorReach = { 1.7f, 1.8f, 1.45f, 1.3f }; // m from the centre to the canvas at the door (widest cut)
    const float TentExtrasGap = 0.5f;      // m from that canvas to the bedroll, fire and sign
    const float TentOldExtrasZ = -1.25f;   // where the code-built tents kept them
    const float TentWidthSpread = 0.06f;   // ± per owner
    const float TentHeightSpread = 0.06f;  // ± per owner
    const float TentPennantBelowTop = 0.24f;

    // An adventurer's tent: a tipi, a bell tent, a pyramid or a wall tent with a porch, dyed in the owner's colours (from
    // their seed), a bedroll or a pack, sometimes a campfire or a lantern, and the name sign. Without the Blender models the
    // older code-built shapes stand in.
    static readonly Dictionary<string, GameObject> TentModelCache = new Dictionary<string, GameObject>(System.StringComparer.Ordinal);
    static GameObject LoadTentModel(string path)
    {
        if (TentModelCache.TryGetValue(path, out var cached) && cached) return cached;
        var loaded = Resources.Load<GameObject>(path);
        if (loaded) TentModelCache[path] = loaded;
        return loaded;
    }

    public static GameObject Tent(int seed, FurnitureStyle style, string owner)
    {
        var k = new FurnitureKit(seed, style);
        var cloth = Tinted(Canvas[k.Int(0, Canvas.Length - 1)], Weave, 0.4f, 0.05f);
        var stripe = Tinted(Stripes[k.Int(0, Stripes.Length - 1)], Weave, 0.4f, 0.05f);
        var rope = Plain(Linen);
        var dark = Plain(new Color(0.05f, 0.045f, 0.04f));
        var s = style;
        float top;
        int shape = (seed & int.MaxValue) % 4; // from the seed itself: the four shapes come up evenly among owners
        string modelPath = $"{TentModelPrefix}{TentModelShapes[shape]}_s{(seed & int.MaxValue) / 4 % TentModelCuts}";
        var model = LoadTentModel(modelPath);
        GameObject modelled = null;
        float extrasShift = 0f;
        if (model)
        {
            float across = 1 + k.Range(-TentWidthSpread, TentWidthSpread);
            modelled = Object.Instantiate(model);
            modelled.name = "Modelo";
            modelled.transform.localRotation = Quaternion.Euler(0, 180, 0); // the export brings Blender's -Y door in at +z
            modelled.transform.localScale = Vector3.Scale(modelled.transform.localScale, new Vector3(across, 1 + k.Range(-TentHeightSpread, TentHeightSpread), across));
            var canvasMat = Tinted(Canvas[k.Int(0, Canvas.Length - 1)], Burlap, 0.6f, 0.05f).Material;
            var trimMat = Tinted(Stripes[k.Int(0, Stripes.Length - 1)], Burlap, 0.6f, 0.05f).Material;
            top = 0f;
            foreach (var r in modelled.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] ? mats[i].name : "";
                    mats[i] = n.StartsWith("lona_ribete") ? trimMat : n.StartsWith("lona") ? canvasMat
                        : n.StartsWith("madera") ? s.Wood.Material : rope.Material;
                }
                r.sharedMaterials = mats;
                top = Mathf.Max(top, r.bounds.max.y);
            }
            extrasShift = -(TentDoorReach[shape] * across + TentExtrasGap) - TentOldExtrasZ;
        }
        else switch (shape)
        {
            case 0: // ridge tent, the ridge running front to back
            {
                float w = k.Range(2.0f, 2.6f), d = k.Range(2.0f, 2.3f), h = k.Range(1.6f, 1.95f), a = Mathf.Atan2(h, w / 2);
                float len = Mathf.Sqrt(h * h + w * w / 4);
                foreach (float side in new[] { -1f, 1f })
                {
                    var mid = new Vector3(side * w / 4, h / 2, 0);
                    k.Box(cloth, mid, new Vector3(len, 0.03f, d), new Vector3(0, 0, -side * a * Mathf.Rad2Deg));
                    k.Box(stripe, new Vector3(side * (w / 2 - 0.12f), 0.16f, 0), new Vector3(0.06f, 0.18f, d + 0.01f), new Vector3(0, 0, -side * a * Mathf.Rad2Deg));
                }
                var tri = new[] { new Vector2(-w / 2, 0), new Vector2(w / 2, 0), new Vector2(0, h) };
                k.Shape(cloth, k.Temp(Extrude(tri, 0.015f)), new Vector3(0, 0, d / 2 - 0.02f));
                k.Shape(cloth, k.Temp(Extrude(tri, 0.015f)), new Vector3(0, 0, -d / 2 + 0.03f));
                var door = new[] { new Vector2(-w * 0.26f, 0), new Vector2(w * 0.26f, 0), new Vector2(0, h * 0.82f) };
                k.Shape(dark, k.Temp(Extrude(door, 0.01f)), new Vector3(0, 0, -d / 2));
                foreach (float side in new[] { -1f, 1f }) // the door flaps, tied back
                {
                    var flap = new[] { new Vector2(0, 0), new Vector2(side * w * 0.14f, 0), new Vector2(0, h * 0.78f) };
                    k.Shape(cloth, k.Temp(Extrude(flap, 0.01f)), new Vector3(side * w * 0.2f, 0, -d / 2 - 0.03f), new Vector3(0, side * 8, 0));
                }
                foreach (float z in new[] { -d / 2 - 0.05f, d / 2 + 0.05f })
                {
                    k.Rod(s.Wood, new Vector3(0, 0, z), new Vector3(0, h + 0.18f, z), 0.025f);
                    k.Beam(rope, new Vector3(0, h + 0.1f, z), new Vector3(0, 0.02f, z + Mathf.Sign(z) * 0.3f), 0.012f, 0.012f);
                    Peg(k, new Vector3(0, 0, z + Mathf.Sign(z) * 0.3f));
                }
                foreach (float side in new[] { -1f, 1f })
                    foreach (float z in new[] { -d / 3, d / 3 })
                        Peg(k, new Vector3(side * (w / 2 + 0.05f), 0, z));
                top = h + 0.18f;
                break;
            }
            case 1: // bell tent: a low round wall and a cone on a centre pole
            {
                float r = k.Range(1.25f, 1.38f), wall = k.Range(0.55f, 0.75f), h = k.Range(2.3f, 2.7f);
                k.Shape(cloth, k.Temp(Lathe(new[] { V(r, 0), V(r, wall), V(0.1f, h), V(0.02f, h + 0.02f) }, 18)), Vector3.zero);
                k.Shape(stripe, k.Temp(Lathe(new[] { V(r + 0.012f, wall - 0.1f), V(r + 0.012f, wall) }, 18)), Vector3.zero);
                k.Box(dark, new Vector3(0, 0.62f, -r - 0.01f), new Vector3(0.68f, 1.24f, 0.04f));
                foreach (float side in new[] { -1f, 1f })
                    k.Box(cloth, new Vector3(side * 0.44f, 0.62f, -r - 0.04f), new Vector3(0.2f, 1.24f, 0.04f), new Vector3(0, side * 30, 0));
                k.Rod(s.Wood, new Vector3(0, h - 0.1f, 0), new Vector3(0, h + 0.4f, 0), 0.03f);
                for (int i = 0; i < 8; i++)
                {
                    float an = (i + 0.5f) * Mathf.PI / 4;
                    var dir = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an));
                    if (Vector3.Dot(dir, Vector3.back) > 0.85f) continue; // keep the door clear
                    var peg = dir * Mathf.Min(r + 0.3f, 1.45f);
                    k.Beam(rope, dir * r + Up * wall, peg + Up * 0.02f, 0.012f, 0.012f);
                    Peg(k, peg);
                }
                top = h + 0.4f;
                break;
            }
            case 2: // pyramid on a centre pole
            {
                float r = k.Range(1.35f, 1.6f), h = k.Range(2.0f, 2.5f);
                k.Shape(cloth, k.Temp(Lathe(new[] { V(r, 0), V(0.04f, h) }, 4, true)), Vector3.zero, new Vector3(0, 45, 0));
                float inset = r * 0.7071f;
                var door = new[] { new Vector2(-0.4f, 0), new Vector2(0.4f, 0), new Vector2(0, 1.25f) };
                float tilt = Mathf.Atan2(inset, h) * Mathf.Rad2Deg;
                k.Shape(dark, k.Temp(Extrude(door, 0.01f)), new Vector3(0, 0.02f, -inset - 0.02f), new Vector3(tilt, 0, 0));
                k.Box(stripe, new Vector3(0, 0.12f, -inset + 0.12f * Mathf.Tan(tilt * Mathf.Deg2Rad) - 0.02f), new Vector3(2 * inset - 0.25f, 0.1f, 0.03f), new Vector3(tilt, 0, 0));
                k.Rod(s.Wood, new Vector3(0, h - 0.1f, 0), new Vector3(0, h + 0.3f, 0), 0.03f);
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        Peg(k, new Vector3(sx * (inset + 0.05f), 0, sz * (inset + 0.05f)));
                top = h + 0.3f;
                break;
            }
            default: // wedge with an awning on two poles over the entrance
            {
                float w = k.Range(2.0f, 2.5f), d = k.Range(1.6f, 1.8f), hb = k.Range(1.15f, 1.35f), hf = k.Range(1.75f, 1.95f), aw = 0.55f;
                float back = d / 2, front = -d / 2;
                k.Box(cloth, new Vector3(0, hb / 2, back - 0.02f), new Vector3(w, hb, 0.04f));
                var sideOutline = new[] { new Vector2(front, 0), new Vector2(back, 0), new Vector2(back, hb), new Vector2(front, hf) };
                foreach (float sx in new[] { -1f, 1f })
                    k.Shape(cloth, k.Temp(Extrude(sideOutline, 0.02f)), new Vector3(sx * w / 2, 0, 0), new Vector3(0, -90, 0));
                float run = back - (front - aw), drop = hf + 0.12f - hb, len = Mathf.Sqrt(run * run + drop * drop), pitch = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
                k.Box(cloth, new Vector3(0, (hb + hf + 0.12f) / 2 + 0.02f, (back + front - aw) / 2), new Vector3(w + 0.1f, 0.03f, len), new Vector3(pitch, 0, 0));
                k.Box(stripe, new Vector3(0, hf + 0.04f, front - aw + 0.06f), new Vector3(w + 0.12f, 0.12f, 0.04f));
                // The front closed but for a doorway, its two flaps rolled up over it.
                k.Box(dark, new Vector3(0, hf * 0.4f, front - 0.01f), new Vector3(w * 0.34f, hf * 0.8f, 0.02f));
                foreach (float sx in new[] { -1f, 1f }) k.Box(cloth, new Vector3(sx * (w * 0.17f + (w * 0.33f) / 2), hf / 2, front + 0.01f), new Vector3(w * 0.33f, hf, 0.02f));
                k.Box(cloth, new Vector3(0, hf * 0.9f, front + 0.01f), new Vector3(w * 0.36f, hf * 0.2f, 0.02f));
                k.Rod(stripe, new Vector3(-w * 0.18f, hf * 0.8f + 0.06f, front - 0.05f), new Vector3(w * 0.18f, hf * 0.8f + 0.06f, front - 0.05f), 0.06f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    var foot = new Vector3(sx * (w / 2 - 0.05f), 0, front - aw + 0.05f);
                    k.Rod(s.Wood, foot, foot + Up * (hf + 0.2f), 0.025f);
                    k.Beam(rope, foot + Up * (hf + 0.12f), foot + new Vector3(sx * 0.3f, 0.02f, 0), 0.012f, 0.012f);
                    Peg(k, foot + new Vector3(sx * 0.3f, 0, 0));
                }
                top = hf + 0.2f;
                break;
            }
        }
        // A pennant on a centre pole, a bedroll or a pack, and now and then a campfire or a lantern, in front of the door.
        if (modelled ? shape == 1 || shape == 2 : shape != 3)
        {
            var pennant = new[] { new Vector2(0, 0), new Vector2(0, 0.22f), new Vector2(0.42f, 0.11f) };
            k.Shape(stripe, k.Temp(Extrude(pennant, 0.008f)), new Vector3(0.02f, top - TentPennantBelowTop, 0), new Vector3(0, k.Range(-60f, 60f), 0));
        }
        var ahead = new Vector3(0, 0, extrasShift);
        var roll = Tinted(Color.Lerp(Linen, Canvas[k.Int(0, Canvas.Length - 1)], 0.4f), Weave, 0.3f, 0.05f);
        if (k.Chance(0.5f)) k.Rod(roll, ahead + new Vector3(-0.9f, 0.12f, -1.2f), ahead + new Vector3(-0.35f, 0.12f, -1.3f), 0.12f);
        else
        {
            k.Ball(Tinted(Leather, Grain, 0.3f, 0.2f), ahead + new Vector3(-0.85f, 0.25f, -1.15f), new Vector3(0.38f, 0.5f, 0.3f));
            k.Box(s.Metal, ahead + new Vector3(-0.85f, 0.32f, -1.31f), new Vector3(0.2f, 0.04f, 0.02f));
        }
        if (k.Chance(0.3f)) CampfireAt(k, ahead + new Vector3(0.75f, 0, -1.15f));
        else if (k.Chance(0.4f))
        {
            var at = ahead + new Vector3(0.8f, 0, -1.25f);
            k.Rod(s.Wood, at, at + Up * 1.1f, 0.025f);
            k.Box(s.Metal, at + new Vector3(0, 1.0f, -0.08f), new Vector3(0.12f, 0.03f, 0.12f));
            k.Box(Glow(WarmLight, 1.4f), at + new Vector3(0, 0.91f, -0.08f), new Vector3(0.09f, 0.14f, 0.09f));
        }
        var signAt = ahead + new Vector3(modelled ? -0.95f : -1.15f, 0, -1.35f);
        SignPost(k, signAt, 0.55f);
        var go = k.Build("Carpa");
        if (modelled) modelled.transform.SetParent(go.transform, false);
        // the name on both faces of the board: read coming to the door and walking past from the other side
        Label(go.transform, owner, signAt + new Vector3(0, 0.55f, -0.047f), 0, 0.64f, 0.13f);
        Label(go.transform, owner, signAt + new Vector3(0, 0.55f, 0.007f), 180, 0.64f, 0.13f);
        return go;
    }

    static void Peg(FurnitureKit k, Vector3 at) => k.Box(k.S.DarkWood, at + Up * 0.04f, new Vector3(0.03f, 0.1f, 0.03f));

    // A ring of stones, two crossed logs and the flames.
    static void CampfireAt(FurnitureKit k, Vector3 at)
    {
        for (int i = 0; i < 7; i++)
        {
            float an = i * Mathf.PI * 2 / 7;
            k.Ball(k.S.Stone, at + new Vector3(Mathf.Cos(an) * 0.24f, 0.05f, Mathf.Sin(an) * 0.24f), new Vector3(0.14f, 0.1f, 0.12f));
        }
        k.Beam(k.S.DarkWood, at + new Vector3(-0.16f, 0.06f, -0.05f), at + new Vector3(0.16f, 0.06f, 0.05f), 0.07f, 0.07f);
        k.Beam(k.S.DarkWood, at + new Vector3(-0.05f, 0.1f, 0.16f), at + new Vector3(0.05f, 0.1f, -0.16f), 0.07f, 0.07f);
        Fire(k, at + Up * 0.08f, 0.07f, 3);
    }

    const float CampfireLightHeight = 0.5f, CampfireLightRange = 6f, CampfireLightIntensity = 1.5f;

    // A campfire standing on its own (the square's and the camp's), origin on the ground: one warm light, no collider.
    public static GameObject Campfire(FurnitureStyle style)
    {
        var k = new FurnitureKit(4244, style);
        CampfireAt(k, Vector3.zero);
        k.Light(Up * CampfireLightHeight, WarmLight, CampfireLightRange, CampfireLightIntensity);
        return k.Build("Fogata");
    }

    const float YardSignHeight = 1.75f; // over the hedge of a house with a yard (Cottage and up)

    // A stake with a small board facing -z; height is where the board's centre sits.
    static void SignPost(FurnitureKit k, Vector3 at, float height = 0.92f)
    {
        k.Box(k.S.DarkWood, at + Up * ((height + 0.14f) / 2), new Vector3(0.07f, height + 0.14f, 0.07f));
        k.Box(k.S.Wood, at + new Vector3(0, height, -0.02f), new Vector3(0.72f, 0.24f, 0.04f));
        k.Box(k.S.DarkWood, at + new Vector3(0, height + 0.13f, -0.02f), new Vector3(0.76f, 0.03f, 0.05f));
    }

    // Painted letters on a board: a TextMesh child, sized down to fit the width. Not lit: dark ink reads by day and by night.
    public static void Label(Transform parent, string text, Vector3 at, float yaw, float maxWidth, float lineHeight)
    {
        string safeText = (text ?? "").Trim();
        if (string.IsNullOrEmpty(safeText)) return;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("Letrero");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var t = go.AddComponent<TextMesh>();
        t.font = font;
        t.fontSize = 48;
        float height = Mathf.Min(lineHeight, maxWidth / Mathf.Max(1, safeText.Length * 0.5f));
        t.characterSize = height * 10f / t.fontSize;
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.color = new Color(0.16f, 0.1f, 0.05f);
        if (font != null) font.RequestCharactersInTexture(safeText, t.fontSize, t.fontStyle);
        t.text = safeText;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = LabelMaterial(font);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        TrackLabel(t, font);
    }

    // The font's own material draws over everything in the world (its depth test follows the GUI's global): this copy is
    // hidden by walls and by the board behind it. Also refreshes every TextMesh when Unity rebuilds the dynamic font atlas.
    static Material labelMaterial;
    static Font trackedLabelFont;
    static bool rebuildingLabelAtlas;
    static readonly List<TextMesh> trackedLabels = new List<TextMesh>();
    internal static Material PaintedLabelMaterial(Font font) => LabelMaterial(font);

    internal static void TrackLabel(TextMesh tm, Font font)
    {
        if (!tm || font == null) return;
        if (trackedLabelFont != font)
        {
            if (trackedLabelFont != null) Font.textureRebuilt -= OnLabelFontRebuilt;
            trackedLabelFont = font;
            Font.textureRebuilt += OnLabelFontRebuilt;
        }
        if (!trackedLabels.Contains(tm)) trackedLabels.Add(tm);
    }

    static void OnLabelFontRebuilt(Font rebuilt)
    {
        if (rebuildingLabelAtlas || rebuilt == null || rebuilt != trackedLabelFont) return;
        rebuildingLabelAtlas = true;
        try
        {
            if (labelMaterial && rebuilt.material && rebuilt.material.mainTexture)
                labelMaterial.mainTexture = rebuilt.material.mainTexture;
            for (int i = trackedLabels.Count - 1; i >= 0; i--)
            {
                var tm = trackedLabels[i];
                if (!tm) { trackedLabels.RemoveAt(i); continue; }
                string s = tm.text;
                if (string.IsNullOrEmpty(s)) continue;
                tm.text = string.Empty;
                tm.text = s;
            }
        }
        finally
        {
            rebuildingLabelAtlas = false;
        }
    }

    static Material LabelMaterial(Font font)
    {
        if (labelMaterial)
        {
            if (font != null && font.material != null && font.material.mainTexture != null)
                labelMaterial.mainTexture = font.material.mainTexture;
            return labelMaterial;
        }
        var depthShader = Resources.Load<Shader>("Interfaz/Text3D") ?? Shader.Find("Gremio/Text3D");
        if (depthShader != null && font != null && font.material != null)
        {
            labelMaterial = new Material(depthShader) { name = "Letras pintadas", mainTexture = font.material.mainTexture };
            labelMaterial.SetColor("_Color", Color.white);
            return labelMaterial;
        }
        labelMaterial = new Material(font.material) { name = "Letras pintadas" };
        labelMaterial.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
        return labelMaterial;
    }

    // ---------- The square ----------

    // Where the square and what other code walks to or keeps clear of stand, for a guild whose door is at entranceCenter.
    public static float PlazaCenterZ(Vector3 entranceCenter) => -19.2f + (entranceCenter.z + 10f); // old doorway sat at z = -10
    public static Vector3 WellSpot(Vector3 entranceCenter) => new Vector3(-5.5f, 0f, PlazaCenterZ(entranceCenter) + 1.8f);
    public static Vector3 PlazaCampfireSpot(Vector3 entranceCenter) => new Vector3(4.0f, 0f, PlazaCenterZ(entranceCenter) + 2.6f);
    public static Vector3 PlazaAlchemySpot(Vector3 entranceCenter) => new Vector3(-6.2f, 0f, PlazaCenterZ(entranceCenter) - 2.6f);

    // Cobbles from the guild's door through the square, a well, a notice post, benches and lantern posts;
    // the main road begins at the square's south kerb. One object, one mesh per material.
    public static GameObject Square(FurnitureStyle style) => Square(style, new Vector3(-0.5f, 0f, -4f));

    public static GameObject Square(FurnitureStyle style, Vector3 entranceCenter)
    {
        var k = new FurnitureKit(4242, style);
        var s = style;
        var cobbles = Tinted(Color.Lerp(s.Stone.Material.color, new Color(0.55f, 0.55f, 0.55f), 0.5f), Cobbles, 0.9f, 0.1f);
        var kerb = Tinted(Color.Lerp(s.Stone.Material.color, Color.black, 0.25f), Masonry, 1.5f, 0.1f);
        float doorX = entranceCenter.x, doorZ = entranceCenter.z;
        float plazaCenterZ = PlazaCenterZ(entranceCenter);
        float plazaNorthZ = plazaCenterZ + 5.0f;
        float plazaSouthZ = plazaCenterZ - 5.0f;
        float walkStartZ = doorZ - 0.35f;
        float walkLen = Mathf.Max(1.0f, walkStartZ - plazaNorthZ + 0.2f);
        k.Box(cobbles, new Vector3(doorX, -0.04f, (walkStartZ + plazaNorthZ) * 0.5f), new Vector3(3.4f, 0.14f, walkLen));
        k.Box(cobbles, new Vector3(0, -0.04f, plazaCenterZ), new Vector3(18f, 0.14f, 10f));
        foreach (float x in new[] { -9.05f, 9.05f }) k.Box(kerb, new Vector3(x, -0.02f, plazaCenterZ), new Vector3(0.2f, 0.14f, 10.1f));
        // North kerb leaves a gap aligned with the doorway walkway; south kerb opens cleanly to the full width of the main road.
        if (doorX - 1.7f > -9.1f)
            k.Box(kerb, new Vector3((-9.1f + (doorX - 1.7f)) * 0.5f, -0.02f, plazaNorthZ - 0.05f), new Vector3((doorX - 1.7f) - (-9.1f), 0.14f, 0.2f));
        if (9.1f > doorX + 1.7f)
            k.Box(kerb, new Vector3((9.1f + (doorX + 1.7f)) * 0.5f, -0.02f, plazaNorthZ - 0.05f), new Vector3(9.1f - (doorX + 1.7f), 0.14f, 0.2f));
        float roadHalf = GuildBootstrap.MainRoadWidth * 0.5f;
        foreach (float side in new[] { -1f, 1f })
            k.Box(kerb, new Vector3(side * (9.1f + roadHalf) / 2, -0.02f, plazaSouthZ + 0.05f), new Vector3(9.1f - roadHalf, 0.14f, 0.2f));

        // The well, off the path to the left (clear of StreetRow = -14).
        k.Push(WellSpot(entranceCenter), 15);
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(0.95f, 0), V(0.95f, 0.75f), V(1.02f, 0.8f), V(1.02f, 0.9f), V(0.78f, 0.9f), V(0.78f, 0.2f) }, 16)), Vector3.zero);
        k.Shape(k.S.Soot, k.Temp(Lathe(new[] { V(0.78f, 0.55f), V(0.78f, 0.56f) }, 16)), Vector3.zero);
        foreach (float x in new[] { -0.95f, 0.95f }) k.Box(s.DarkWood, new Vector3(x, 1.05f, 0), new Vector3(0.14f, 2.1f, 0.14f));
        k.Rod(s.Wood, new Vector3(-1.05f, 1.55f, 0), new Vector3(1.05f, 1.55f, 0), 0.06f);
        k.Box(s.Wood, new Vector3(1.12f, 1.42f, 0), new Vector3(0.04f, 0.3f, 0.04f));
        foreach (float side in new[] { -1f, 1f })
            k.Box(s.Roof, new Vector3(0, 2.25f, side * 0.38f), new Vector3(2.4f, 0.06f, 0.95f), new Vector3(side * 34, 0, 0));
        k.Beam(Plain(Linen), new Vector3(0.2f, 1.55f, 0), new Vector3(0.2f, 1.05f, 0), 0.015f, 0.015f);
        k.Shape(s.Wood, k.Temp(Lathe(new[] { V(0.13f, 0), V(0.16f, 0.24f) }, 10)), new Vector3(0.2f, 0.82f, 0));
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.165f, 0.18f), V(0.165f, 0.21f) }, 10)), new Vector3(0.2f, 0.82f, 0));
        k.Pop();

        // The notice post: two posts, a board with the town's notices under a little roof.
        k.Push(new Vector3(5.6f, 0, plazaCenterZ - 0.4f), 160); // the notices face the guild's door
        foreach (float x in new[] { -0.8f, 0.8f }) k.Box(s.DarkWood, new Vector3(x, 1.1f, 0), new Vector3(0.14f, 2.2f, 0.14f));
        k.Box(s.Wood, new Vector3(0, 1.45f, 0), new Vector3(1.5f, 1.0f, 0.06f));
        foreach (float side in new[] { -1f, 1f })
            k.Box(s.Roof, new Vector3(0, 2.28f, side * 0.18f), new Vector3(1.9f, 0.05f, 0.42f), new Vector3(side * 30, 0, 0));
        for (int i = 0; i < 7; i++)
            k.Box(PaperOf(k.Int(0, PaperColors.Length - 1)), new Vector3(k.Range(-0.55f, 0.55f), k.Range(1.1f, 1.8f), -0.04f - 0.002f * i), new Vector3(k.Range(0.2f, 0.32f), k.Range(0.25f, 0.36f), 0.004f), new Vector3(0, 0, k.Range(-8f, 8f)));
        k.Pop();
        CrateAt(k, new Vector3(7.3f, 0, plazaCenterZ + 0.8f), 12, 0.7f, 0.6f, 0.65f);
        BarrelAt(k, new Vector3(7.6f, 0, plazaCenterZ - 0.4f), Quaternion.identity, 0.9f, 0.3f, false);

        foreach (var (at, yaw) in new[] { (new Vector3(-5.5f, 0, plazaCenterZ + 2.9f), 180f), (new Vector3(-3.2f, 0, plazaCenterZ - 2.4f), -60f) })
        {
            k.Push(at, yaw);
            BenchAt(k, Bench(k, 1.6f, false));
            k.Pop();
        }

        // Lantern posts round the square: lit glass, no real light.
        foreach (var at in new[] { new Vector3(-9.2f, 0, plazaCenterZ + 0.2f), new Vector3(9.2f, 0, plazaCenterZ + 0.2f), new Vector3(-8.6f, 0, plazaCenterZ - 4.4f), new Vector3(8.6f, 0, plazaCenterZ - 4.4f), new Vector3(-(roadHalf + 0.45f), 0, plazaCenterZ - 5.4f) })
        {
            k.Box(s.DarkWood, at + Up * 1.25f, new Vector3(0.12f, 2.5f, 0.12f));
            k.Box(s.DarkWood, at + new Vector3(0, 2.45f, -0.2f), new Vector3(0.06f, 0.06f, 0.46f));
            k.Box(s.Metal, at + new Vector3(0, 2.36f, -0.4f), new Vector3(0.2f, 0.04f, 0.2f));
            k.Box(Glow(WarmLight, 1.5f), at + new Vector3(0, 2.22f, -0.4f), new Vector3(0.15f, 0.24f, 0.15f));
            k.Box(s.Metal, at + new Vector3(0, 2.08f, -0.4f), new Vector3(0.18f, 0.03f, 0.18f));
        }

        var square = k.Build("Plaza");
        // What stands on the square is solid, for the Boss and for those who walk it.
        AddSolid(square, WellSpot(entranceCenter), 1.9f, 1.9f);
        AddSolid(square, new Vector3(5.6f, 0, plazaCenterZ - 0.4f), 1.6f, 0.7f);
        AddSolid(square, new Vector3(7.3f, 0, plazaCenterZ + 0.8f), 0.8f, 0.8f);
        AddSolid(square, new Vector3(7.6f, 0, plazaCenterZ - 0.4f), 0.65f, 0.65f);
        AddSolid(square, new Vector3(-5.5f, 0, plazaCenterZ + 2.9f), 1.6f, 0.55f);
        AddSolid(square, new Vector3(-3.2f, 0, plazaCenterZ - 2.4f), 1.1f, 1.45f);
        foreach (var at in new[] { new Vector3(-9.2f, 0, plazaCenterZ + 0.2f), new Vector3(9.2f, 0, plazaCenterZ + 0.2f), new Vector3(-8.6f, 0, plazaCenterZ - 4.4f), new Vector3(8.6f, 0, plazaCenterZ - 4.4f), new Vector3(-(roadHalf + 0.45f), 0, plazaCenterZ - 5.4f) })
            AddSolid(square, at, 0.2f, 0.2f);
        return square;
    }

    public const float CampfireSolidMetres = 0.9f;

    // A waist-high invisible box on a piece that stays at the origin or has no rotation (at is relative to it).
    public static void AddSolid(GameObject piece, Vector3 at, float width, float depth)
    {
        var box = piece.AddComponent<BoxCollider>();
        box.center = at + Up * 0.6f;
        box.size = new Vector3(width, 1.2f, depth);
    }

    // Main road signpost: a dark post with wooden arrow arms along the road toward the guild, the gate and the camp.
    public static GameObject RoadSignpost(FurnitureStyle style)
    {
        var k = new FurnitureKit(4243, style);
        var s = style;
        k.Box(s.DarkWood, Up * 1.2f, new Vector3(0.12f, 2.4f, 0.12f));
        foreach (var (y, yaw, _) in RoadSignArms)
        {
            k.Push(Up * y, yaw);
            k.Box(s.Wood, new Vector3(0.55f, 0, 0), new Vector3(1.0f, 0.22f, 0.05f));
            var tip = new[] { new Vector2(0, -0.11f), new Vector2(0, 0.11f), new Vector2(0.16f, 0) };
            k.Shape(s.Wood, k.Temp(Extrude(tip, 0.025f)), new Vector3(1.05f, 0, 0));
            k.Pop();
        }
        var go = k.Build("Poste indicador");
        // One side painted per arm: facing -x (the road lane), readable to walkers coming from either end.
        var reader = Vector3.left;
        foreach (var (y, yaw, text) in RoadSignArms)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            bool front = Vector3.Dot(rotation * Vector3.back, reader) > 0; // a label reads from its -z side
            Label(go.transform, text, Up * y + rotation * new Vector3(0.55f, 0, front ? -0.03f : 0.03f), front ? yaw : yaw + 180, 0.85f, 0.13f);
        }
        return go;
    }

    // Arms of the main road signpost (height, yaw: the arm points along its local +x) and their words.
    static readonly (float y, float yaw, string text)[] RoadSignArms =
    {
        (2.15f, -90f, "Gremio"),
        (1.75f, 90f, "Portón"),
        (1.3f, 90f, "Campamento"),
    };
}

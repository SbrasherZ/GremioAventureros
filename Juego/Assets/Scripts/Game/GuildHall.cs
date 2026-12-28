using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// The guild building, generated from a GuildPlan and the guild's seed: plank floors, stone-based timber-framed plaster walls
// with open windows and framed doors, pitched shingle roofs per room (Reception tallest with trusses and emblem), colliders
// with walkable gaps at every door, fixed places computed from the plan, starting furniture, and a BFS door-route helper.
public static class GuildHall
{
    public const float Thick = 0.5f;
    const float HalfThick = Thick * 0.5f;
    const float PierStoneHalf = HalfThick + 0.04f; // 0.29 m -> 0.58 m pier stone plinth
    const float PierWoodHalf = HalfThick + 0.03f;  // 0.28 m -> 0.56 m pier timber post
    const float WallStoneThick = Thick + 0.06f;    // 0.56 m (1 cm recessed inside pier stone)
    const float WallWoodThick = Thick + 0.04f;     // 0.54 m (1 cm recessed inside pier wood)
    const float WallBraceThick = Thick + 0.02f;    // 0.52 m (1 cm recessed inside studs/sill/plate)
    const float WallPlasterThick = Thick - 0.06f;  // 0.44 m
    const float DoorHalf = 1.38f; // 2.76 m main entrance half-width
    const float EntranceJambWidth = 0.25f;
    const float EntranceFrameThick = Thick + 0.12f;
    public const float EntranceLeafWidth = DoorHalf;
    const float EntranceTorchLeafClearance = 0.4f;
    // Plan doors are GuildPlanTuning.DoorWidth (1 m), widened to 1.2 m clear in the mesh and colliders so the Boss's
    // CharacterController (0.5 m radius + 0.08 m skinWidth) and NPCs (0.32 m radius) pass through without snagging.
    public const float InnerDoorClear = 1.2f;
    const float InnerDoorHalf = InnerDoorClear * 0.5f;
    const float InnerDoorHeight = 2.4f;
    const float InnerDoorJambWidth = 0.12f;
    const float InnerDoorFrameThick = Thick + 0.10f; // 0.60 m (1 cm proud of pier stone, 2 cm proud of wall stone)
    // The Boss's office door (Reception side) is the showy one: wider, taller, heavy carved frame with the guild emblem.
    const float GrandDoorClear = 1.8f, GrandDoorHalf = GrandDoorClear * 0.5f, GrandDoorHeight = 2.9f;
    const float GrandDoorJambWidth = 0.24f, GrandDoorFrameThick = Thick + 0.22f;
    static readonly List<CellEdge> grandDoorWalls = new List<CellEdge>();
    static bool IsGrandDoorWall(CellEdge e) => grandDoorWalls.Contains(e);
    static bool IsGrandDoor(Door d) => grandDoorWalls.Exists(w => w.Contains(d.Edge));
    static bool modelled; // the building of Resources/GremioNuevo stands on this plan (GuildBuilding), not the code-built one
    const float Base = 1.2f;
    const float Win = 0.6f, SmallWin = 0.35f;
    const float WindowSpacing = 3.0f, WindowEdgeClearance = 0.8f;
    const float CircleEdgeClearance = 0.6f, CircleDaisRadius = 2.4f, CirclePylonOrbit = 2.86f, CirclePylonRadius = 0.15f;
    public static float CircleScale { get; private set; } = 1f;
    const float RoofOverhang = 0.5f;
    const float ReceptionTrussY = 4.0f;

    // Named wall and ridge heights per room kind; Reception is always the tallest.
    public const float ReceptionWallTop = 4.4f, ReceptionRidgeY = 7.4f;
    public const float ClassRoomWallTop = 5.2f, ClassRoomRidgeY = 7.6f;
    public const float BossOfficeWallTop = 3.4f, BossOfficeRidgeY = 5.0f;
    public const float BossQuartersWallTop = 3.4f, BossQuartersRidgeY = 5.0f;
    public const float StorageWallTop = 3.2f, StorageRidgeY = 4.3f;
    public const float DefaultWallTop = 3.4f, DefaultRidgeY = 5.0f;

    public static float WallTopOf(RoomKind kind) => kind switch
    {
        RoomKind.Reception => ReceptionWallTop,
        RoomKind.ClassRoom => ClassRoomWallTop,
        RoomKind.BossOffice => BossOfficeWallTop,
        RoomKind.BossQuarters => BossQuartersWallTop,
        RoomKind.Storage => StorageWallTop,
        _ => DefaultWallTop,
    };

    // The modelled building's roofs are a medieval hall's, 42 degrees (author, 2026-12-27); PITCH in distribucion.py. Every ridge runs along x.
    public const float RoofPitch = 0.9f;

    static float RidgeOf(Room room) => modelled ? WallTopOf(room.Kind) + RoofPitch * room.Rect.Depth * 0.5f : RidgeYOf(room.Kind);

    // Underside of the modelled roof's boards over a spot; NaN outdoors or in a code-built hall.
    public static float RoofOver(Vector3 p)
    {
        var room = modelled ? RoomAt(p) : null;
        return room == null ? float.NaN : RidgeOf(room) - RoofPitch * Mathf.Abs(p.z - (room.Rect.ZMin + room.Rect.ZMax) * 0.5f);
    }

    public static float RidgeYOf(RoomKind kind) => kind switch
    {
        RoomKind.Reception => ReceptionRidgeY,
        RoomKind.ClassRoom => ClassRoomRidgeY,
        RoomKind.BossOffice => BossOfficeRidgeY,
        RoomKind.BossQuarters => BossQuartersRidgeY,
        RoomKind.Storage => StorageRidgeY,
        _ => DefaultRidgeY,
    };

    public static GuildPlan CurrentPlan { get; private set; }
    public static Rect PlanBounds { get; private set; }
    public static Vector3 Circle { get; private set; }
    public static Vector3 Display { get; private set; }
    public static Vector3 StorageSpot { get; private set; } // middle of the storage room: E there opens the guild's storage
    public static Vector3 Counter { get; private set; }
    public static Vector3 ReceptionistSpot { get; private set; }
    public static Vector3 QueueCenter { get; private set; }
    public static Vector3 EntranceCenter { get; private set; }
    public static Vector3 EntrancePoint { get; private set; }
    public static Vector3 EntranceOutside { get; private set; }
    public static Vector3 CrystalSpot { get; private set; }
    public static Vector3 BossChairSpot { get; private set; }
    public static Seat BossSeat { get; private set; } // sitting on it opens the office (GuildBootstrap.AtBossChair)
    public static Vector3 MailboxSpot { get; private set; }
    public static float MailboxYaw { get; private set; }
    public static Vector3 MissionBoardSpot { get; private set; }
    public static float MissionBoardYaw { get; private set; }
    public static float MissionBoardWidth { get; private set; }
    public static Rect[] KeepClear { get; private set; }

    static Vector3 hearthSpot, hearthChimneySpot;
    static float hearthYaw;
    static WallSegment hearthSegment;
    static bool hasHearthSegment;
    // The mission board stays this far (m) from the hearth's centre along its wall, if the hearth is within reach of that wall.
    const float HearthBoardClearance = 1.6f, HearthBoardReach = 2.2f;
    static float displayYaw;
    static Rect receptionInner;

    static GuildHall() => ApplyPlan(GuildPlan.Starting());

    public static Rect InnerRect(CellRect r) =>
        Rect.MinMaxRect(r.XMin + HalfThick, r.ZMin + HalfThick, r.XMax - HalfThick, r.ZMax - HalfThick);

    public static Vector3 DoorCenter(Door d, float y = 1f) =>
        new Vector3((d.Edge.XMin + d.Edge.XMax) * 0.5f, y, (d.Edge.ZMin + d.Edge.ZMax) * 0.5f);

    public static bool Inside(Rect r)
    {
        foreach (var room in CurrentPlan.Rooms)
        {
            var inner = InnerRect(room.Rect);
            if (r.xMin >= inner.xMin && r.yMin >= inner.yMin && r.xMax <= inner.xMax && r.yMax <= inner.yMax)
                return true;
        }
        return false;
    }

    // The inner wall face nearest a floor point, in the room holding it, snapped along the wall to the half-metre grid, and the
    // yaw that turns a wall piece (back at z = 0, front towards -z) to face the room. Outside every room: the point unchanged.
    public static Vector3 SnapToWall(Vector3 point, out float yaw)
    {
        yaw = 0f;
        foreach (var room in CurrentPlan.Rooms)
        {
            var r = InnerRect(room.Rect);
            if (!r.Contains(new Vector2(point.x, point.z))) continue;
            float Along(float v) => Mathf.Round(v * 10f) / 10f;
            float north = r.yMax - point.z, south = point.z - r.yMin, east = r.xMax - point.x, west = point.x - r.xMin;
            float nearest = Mathf.Min(Mathf.Min(north, south), Mathf.Min(east, west));
            if (nearest == north) return new Vector3(Along(point.x), 0f, r.yMax);
            if (nearest == south) { yaw = 180f; return new Vector3(Along(point.x), 0f, r.yMin); }
            if (nearest == east) { yaw = 90f; return new Vector3(r.xMax, 0f, Along(point.z)); }
            yaw = -90f;
            return new Vector3(r.xMin, 0f, Along(point.z));
        }
        return new Vector3(point.x, 0f, point.z);
    }

    // The placement rule: inside one room's inner rectangle (never across a wall), off KeepClear, and off other pieces.
    public static bool Fits(Rect footprint, IEnumerable<Rect> taken)
    {
        if (!Inside(footprint)) return false;
        foreach (var r in KeepClear) if (r.Overlaps(footprint)) return false;
        foreach (var r in taken) if (r.Overlaps(footprint)) return false;
        return true;
    }

    // Outdoor build zone rules (for street lamps and other outdoor pieces; indoor pieces use Fits above).
    public const float OutdoorWallMargin = 0.3f;
    public const float OutdoorGuildMargin = 12f;
    public const float OutdoorSquareHalfWidth = 9f;
    public const float OutdoorSquareHalfDepth = 5f;
    public const float OutdoorSquareVerge = 2f;
    public const float OutdoorRoadLength = 25f;
    public const float OutdoorRoadVerge = 4f;
    public const float OutdoorStreetVerge = 1.5f;
    public const float OutdoorEntranceClearWidth = 2.5f;
    public const float EntranceArchPlazaClearance = 6f;
    public const float EntranceArchGateClearance = 12f;

    static float PlazaCenterZ() => Furniture.PlazaCenterZ(EntranceCenter);

    public static Rect SquareRect()
    {
        float cz = PlazaCenterZ();
        return Rect.MinMaxRect(-OutdoorSquareHalfWidth, cz - OutdoorSquareHalfDepth, OutdoorSquareHalfWidth, cz + OutdoorSquareHalfDepth);
    }

    public static Rect EntranceClearStrip()
    {
        float half = OutdoorEntranceClearWidth * 0.5f;
        float cz = PlazaCenterZ();
        return Rect.MinMaxRect(EntranceCenter.x - half, cz, EntranceCenter.x + half, EntranceCenter.z);
    }

    static Rect CenteredRect(float cx, float cz, float halfW, float halfD) =>
        Rect.MinMaxRect(cx - halfW, cz - halfD, cx + halfW, cz + halfD);

    // Outdoor placement rule: outside every guild room (+0.3 m), inside the square / guild yard (+12 m) / roadsides (up to 25 m
    // from the square), clear of plots, guild sites, square props, taken footprints, the 2.5 m entrance strip and all road lanes.
    public static bool FitsOutdoor(Rect footprint, TownPlan townPlan, IEnumerable<Rect> taken)
    {
        // (a) Must not overlap any guild room expanded by 0.3 m.
        foreach (var room in CurrentPlan.Rooms)
        {
            var r = room.Rect;
            var expanded = Rect.MinMaxRect(
                r.XMin - OutdoorWallMargin, r.ZMin - OutdoorWallMargin,
                r.XMax + OutdoorWallMargin, r.ZMax + OutdoorWallMargin);
            if (expanded.Overlaps(footprint)) return false;
        }

        float cz = PlazaCenterZ();
        float plazaSouthZ = cz - OutdoorSquareHalfDepth;
        float mainHalf = townPlan != null ? (float)(townPlan.MainAvenue.Width * 0.5) : GuildBootstrap.MainRoadWidth * 0.5f;

        // (b) Every corner of the footprint must fall inside the allowed outdoor build zone.
        var guildZone = Rect.MinMaxRect(
            PlanBounds.xMin - OutdoorGuildMargin, PlanBounds.yMin - OutdoorGuildMargin,
            PlanBounds.xMax + OutdoorGuildMargin, PlanBounds.yMax + OutdoorGuildMargin);
        var sq = SquareRect();
        var squareZone = Rect.MinMaxRect(
            sq.xMin - OutdoorSquareVerge, sq.yMin - OutdoorSquareVerge,
            sq.xMax + OutdoorSquareVerge, sq.yMax + OutdoorSquareVerge);
        var mainRoadZone = Rect.MinMaxRect(
            -(mainHalf + OutdoorRoadVerge), plazaSouthZ - OutdoorRoadLength,
            mainHalf + OutdoorRoadVerge, plazaSouthZ);

        if (!InOutdoorBuildZone(footprint.xMin, footprint.yMin, guildZone, squareZone, mainRoadZone, townPlan)
            || !InOutdoorBuildZone(footprint.xMax, footprint.yMin, guildZone, squareZone, mainRoadZone, townPlan)
            || !InOutdoorBuildZone(footprint.xMin, footprint.yMax, guildZone, squareZone, mainRoadZone, townPlan)
            || !InOutdoorBuildZone(footprint.xMax, footprint.yMax, guildZone, squareZone, mainRoadZone, townPlan))
            return false;

        // (d) Keep clear the 2.5 m strip in front of the guild entrance door toward the square centre.
        if (EntranceClearStrip().Overlaps(footprint)) return false;

        // (d) Keep clear the main road lane itself (south of the cobbled square).
        if (Rect.MinMaxRect(-mainHalf, -10000f, mainHalf, plazaSouthZ).Overlaps(footprint)) return false;

        // (d) Keep clear every minor avenue lane from PlazaRadius outward.
        if (townPlan != null)
        {
            float plazaR = (float)TownTuning.PlazaRadius;
            foreach (var av in townPlan.Avenues)
            {
                if (av.IsMain) continue;
                if (OverlapsAvenueLane(footprint, av, plazaR)) return false;
            }
        }

        // (c) Must not overlap the square's fixed props (well, campfire, benches, notice post, crates, barrel, posts).
        Vector3 well = Furniture.WellSpot(EntranceCenter), fire = Furniture.PlazaCampfireSpot(EntranceCenter), alchemy = Furniture.PlazaAlchemySpot(EntranceCenter);
        if (CenteredRect(well.x, well.z, 1.35f, 1.35f).Overlaps(footprint)) return false; // well
        if (CenteredRect(fire.x, fire.z, 0.35f, 0.35f).Overlaps(footprint)) return false; // campfire
        if (CenteredRect(alchemy.x, alchemy.z, 1.45f, 0.90f).Overlaps(footprint)) return false; // alchemy bench
        if (CenteredRect(-5.5f, cz + 2.9f, 0.90f, 0.40f).Overlaps(footprint)) return false; // north bench
        if (CenteredRect(-3.2f, cz - 2.4f, 0.70f, 0.85f).Overlaps(footprint)) return false; // south bench
        if (CenteredRect(5.6f, cz - 0.4f, 1.10f, 0.65f).Overlaps(footprint)) return false;  // notice post
        if (CenteredRect(7.3f, cz + 0.8f, 0.45f, 0.45f).Overlaps(footprint)) return false;  // crate
        if (CenteredRect(7.6f, cz - 0.4f, 0.40f, 0.40f).Overlaps(footprint)) return false;  // barrel
        if (CenteredRect(-9.2f, cz + 0.2f, 0.30f, 0.30f).Overlaps(footprint)) return false; // square posts
        if (CenteredRect(9.2f, cz + 0.2f, 0.30f, 0.30f).Overlaps(footprint)) return false;
        if (CenteredRect(-8.6f, cz - 4.4f, 0.30f, 0.30f).Overlaps(footprint)) return false;
        if (CenteredRect(8.6f, cz - 4.4f, 0.30f, 0.30f).Overlaps(footprint)) return false;
        if (CenteredRect(-(mainHalf + 0.45f), cz - 5.4f, 0.30f, 0.30f).Overlaps(footprint)) return false;

        // (c) Must not overlap any TownPlan plot (houses, shops, empty plots) or GuildSite.
        if (townPlan != null)
        {
            foreach (var site in townPlan.GuildSites)
            {
                var sr = CenteredRect((float)site.Center.X, (float)site.Center.Z, (float)site.HalfSize, (float)site.HalfSize);
                if (sr.Overlaps(footprint)) return false;
            }
            foreach (var plot in townPlan.Plots)
                if (OverlapsQuad(footprint, plot.Corners)) return false;
        }

        // (c) Must not overlap any other placed piece that takes floor (or the Boss during build mode).
        if (taken != null)
            foreach (var r in taken)
                if (r.Overlaps(footprint)) return false;

        return true;
    }

    static bool InOutdoorBuildZone(float x, float z, Rect guildZone, Rect squareZone, Rect mainRoadZone, TownPlan townPlan)
    {
        var pt = new Vector2(x, z);
        if (guildZone.Contains(pt) || squareZone.Contains(pt) || mainRoadZone.Contains(pt)) return true;
        if (townPlan == null) return false;

        // The whole town plaza, not just the cobbled square by the guild (author, 2026-12-07: «se puede construir en la plaza
        // principal pero no fuera de ella»); FitsOutdoor still keeps lanes, plots, guild sites and other pieces clear.
        float plazaR = (float)TownTuning.PlazaRadius;
        if (x * x + z * z <= plazaR * plazaR) return true;
        float maxAlong = plazaR + OutdoorRoadLength;
        foreach (var av in townPlan.Avenues)
        {
            if (av.IsMain) continue;
            float rad = (float)(av.AngleDegrees * Mathf.Deg2Rad);
            float dx = Mathf.Cos(rad), dz = Mathf.Sin(rad);
            float along = x * dx + z * dz;
            if (along < plazaR - 0.5f || along > maxAlong) continue;
            float across = Mathf.Abs(-x * dz + z * dx);
            if (across <= (float)(av.Width * 0.5) + OutdoorRoadVerge) return true;
        }
        // Any corner on a town street within OutdoorStreetVerge of a plot edge (sampled in 8 compass directions) is allowed;
        // FitsOutdoor still rejects plots, guild sites, avenue lanes and taken pieces.
        if (townPlan.IsStreet(x, z))
        {
            const float Diag = 0.70710678f;
            float d = OutdoorStreetVerge, diag = OutdoorStreetVerge * Diag;
            if (townPlan.PlotAt(x + d, z) != null || townPlan.PlotAt(x - d, z) != null
                || townPlan.PlotAt(x, z + d) != null || townPlan.PlotAt(x, z - d) != null
                || townPlan.PlotAt(x + diag, z + diag) != null || townPlan.PlotAt(x + diag, z - diag) != null
                || townPlan.PlotAt(x - diag, z + diag) != null || townPlan.PlotAt(x - diag, z - diag) != null)
                return true;
        }
        return false;
    }

    public static (Rect left, Rect right) EntranceArchPillarFootprints(Vector3 position, float spanWidth)
    {
        float span = spanWidth > 1f ? spanWidth : Furniture.DefaultEntranceArchSpan;
        float halfSpan = span * 0.5f;
        const float Slack = 0.02f;
        float hw = Furniture.EntranceArchPillarWidth * 0.5f - Slack;
        float hd = Furniture.EntranceArchPillarDepth * 0.5f - Slack;
        return (CenteredRect(position.x - halfSpan, position.z, hw, hd), CenteredRect(position.x + halfSpan, position.z, hw, hd));
    }

    // Placement rule for the single guild entrance arch: centred on TownPlan.MainAvenue (x = 0), facing along the avenue,
    // strictly between (plaza rim + 6 m) and (gate - 12 m), with neither pillar overlapping plots, guild sites or taken pieces.
    public static bool FitsEntranceArch(Vector3 position, float yawDegrees, float spanWidth, TownPlan townPlan, float gateZ, IEnumerable<Rect> taken)
    {
        if (townPlan == null) return false;
        if (Mathf.Abs(position.x) > 0.05f) return false;
        bool alongAvenue = Mathf.Abs(Mathf.DeltaAngle(yawDegrees, 0f)) < 5f || Mathf.Abs(Mathf.DeltaAngle(yawDegrees, 180f)) < 5f;
        if (!alongAvenue) return false;

        float maxZ = -(float)TownTuning.PlazaRadius - EntranceArchPlazaClearance;
        float minZ = gateZ + EntranceArchGateClearance;
        if (position.z > maxZ || position.z < minZ) return false;

        var (left, right) = EntranceArchPillarFootprints(position, spanWidth);
        foreach (var site in townPlan.GuildSites)
        {
            var sr = CenteredRect((float)site.Center.X, (float)site.Center.Z, (float)site.HalfSize, (float)site.HalfSize);
            if (sr.Overlaps(left) || sr.Overlaps(right)) return false;
        }
        foreach (var plot in townPlan.Plots)
            if (OverlapsQuad(left, plot.Corners) || OverlapsQuad(right, plot.Corners)) return false;
        if (taken != null)
            foreach (var r in taken)
                if (r.Overlaps(left) || r.Overlaps(right)) return false;
        return true;
    }

    static bool OverlapsAvenueLane(Rect footprint, Avenue av, float startRadius)
    {
        float rad = (float)(av.AngleDegrees * Mathf.Deg2Rad);
        float dx = Mathf.Cos(rad), dz = Mathf.Sin(rad);
        float cx = footprint.center.x, cz = footprint.center.y;
        float hw = footprint.width * 0.5f, hh = footprint.height * 0.5f;
        float centerAlong = cx * dx + cz * dz;
        float halfAlong = Mathf.Abs(dx) * hw + Mathf.Abs(dz) * hh;
        if (centerAlong + halfAlong <= startRadius) return false;
        float centerAcross = -cx * dz + cz * dx;
        float halfAcross = Mathf.Abs(dz) * hw + Mathf.Abs(dx) * hh;
        return Mathf.Abs(centerAcross) - halfAcross < (float)(av.Width * 0.5);
    }

    static bool OverlapsQuad(Rect r, IReadOnlyList<Point2> corners)
    {
        // Fast AABB reject first.
        float qMinX = float.MaxValue, qMaxX = float.MinValue, qMinZ = float.MaxValue, qMaxZ = float.MinValue;
        for (int i = 0; i < corners.Count; i++)
        {
            float px = (float)corners[i].X, pz = (float)corners[i].Z;
            if (px < qMinX) qMinX = px;
            if (px > qMaxX) qMaxX = px;
            if (pz < qMinZ) qMinZ = pz;
            if (pz > qMaxZ) qMaxZ = pz;
        }
        if (r.xMax <= qMinX || r.xMin >= qMaxX || r.yMax <= qMinZ || r.yMin >= qMaxZ) return false;

        // Exact SAT along the 4 quad edge normals (X and Z axes were already checked above).
        float rCx = r.center.x, rCz = r.center.y, rHw = r.width * 0.5f, rHh = r.height * 0.5f;
        for (int i = 0; i < corners.Count; i++)
        {
            var a = corners[i];
            var b = corners[(i + 1) % corners.Count];
            float nx = -(float)(b.Z - a.Z), nz = (float)(b.X - a.X);
            float rCenter = rCx * nx + rCz * nz;
            float rExtent = Mathf.Abs(nx) * rHw + Mathf.Abs(nz) * rHh;
            float qMin = float.MaxValue, qMax = float.MinValue;
            for (int j = 0; j < corners.Count; j++)
            {
                float proj = (float)corners[j].X * nx + (float)corners[j].Z * nz;
                if (proj < qMin) qMin = proj;
                if (proj > qMax) qMax = proj;
            }
            if (rCenter + rExtent <= qMin || rCenter - rExtent >= qMax) return false;
        }
        return true;
    }

    public static bool IsInBuilding(Vector3 p, float margin = 0.15f)
    {
        foreach (var room in CurrentPlan.Rooms)
        {
            var r = room.Rect;
            if (p.x >= r.XMin - margin && p.x <= r.XMax + margin && p.z >= r.ZMin - margin && p.z <= r.ZMax + margin)
                return true;
        }
        return false;
    }

    public static bool IsInReception(Vector3 p, float margin = 0f)
    {
        var r = CurrentPlan.Reception.Rect;
        return p.x >= r.XMin - margin && p.x <= r.XMax + margin && p.z >= r.ZMin - margin && p.z <= r.ZMax + margin;
    }

    public static Room RoomAt(Vector3 p) => CurrentPlan.RoomAt(p.x, p.z);
    public static int NodeAt(Vector3 p) => CurrentPlan.NodeAt(p.x, p.z);

    // Ordered door centres (y = 1 m) between the room of `from` and the room of `to` (Outside via Entrance).
    public static List<Vector3> Route(Vector3 from, Vector3 to)
    {
        var doors = CurrentPlan.DoorRoute(from.x, from.z, to.x, to.z);
        var points = new List<Vector3>(doors.Count);
        foreach (var d in doors) points.Add(DoorCenter(d, 1f));
        return points;
    }

    public static bool StartEmpty = true;
    public static float CounterYaw { get; private set; }
    public static bool HasCounterPlaced { get; private set; }
    public static bool HasCrystalPlaced { get; private set; }
    public static bool HasBossChairPlaced { get; private set; }

    // The one counter. Its own axes: x along it to the customer's right, z towards the staff. Missions take the left end, one queue
    // every two bays, and the shop the right end (distribucion.py has the same numbers).
    const float CounterBay = 0.938f, CounterEnds = 0.16f;
    static readonly int[] ShopBays = { 2, 2, 3 };
    public const float CounterStaffZ = 1.15f, CounterFrontZ = -1.45f; // staff and the first customer, from its middle
    public const float CounterQueueStepZ = 0.9f; // metres between customers queued single-file
    const float CounterStaffDepth = 3f;          // floor behind the counter that is not for customers

    public static Vector3 CounterDefault { get; private set; } // by the storeroom's door
    public static int CounterLevel { get; private set; } = 1;
    public static int CounterStaff { get; set; } // receptionists on duty: they take the queues from the left

    public static float CounterLength(int level) => CounterEnds + CounterBay * (2 * level + ShopBays[level - 1]);

    public static int CounterLevelOf(float length)
    {
        int level = 1;
        while (level < CounterRules.MaxLevel && length > CounterLength(level) + CounterBay) level++;
        return level;
    }

    // Middle of a queue along the counter: 0..level-1 for missions, `level` for the shop.
    public static float CounterLane(int level, int lane)
    {
        float left = -CounterBay * (2 * level + ShopBays[level - 1]) * 0.5f;
        return left + CounterBay * (lane < level ? 2 * lane + 1 : 2 * level + ShopBays[level - 1] * 0.5f);
    }

    static float ShopEdge(int level) => CounterLane(level, level) - CounterBay * ShopBays[level - 1] * 0.5f;

    public static Vector3 CounterPoint(float x, float z, float y = 1f) =>
        new Vector3(Counter.x, y, Counter.z) + Quaternion.Euler(0f, CounterYaw, 0f) * new Vector3(x, 0f, z);

    public static Vector3 CounterLocal(Vector3 world) =>
        Quaternion.Euler(0f, -CounterYaw, 0f) * new Vector3(world.x - Counter.x, 0f, world.z - Counter.z);

    const float ShopEdgeSlack = 0.05f; // right at the edge: missions
    public static bool OnShopEnd(Vector3 world) => CounterLocal(world).x > ShopEdge(CounterLevel) + ShopEdgeSlack;

    // The bit of counter right across from someone.
    public static Vector3 CounterAcross(Vector3 world) =>
        CounterPoint(Mathf.Clamp(CounterLocal(world).x, -CounterLength(CounterLevel) * 0.5f, CounterLength(CounterLevel) * 0.5f), 0f, world.y);

    const float CounterEndInset = 1f; // the reach is measured from the counter less a metre at each end
    public static bool NearCounter(Vector3 world, float reach)
    {
        var at = CounterLocal(world);
        at.x = Mathf.Max(0f, Mathf.Abs(at.x) - (CounterLength(CounterLevel) * 0.5f - CounterEndInset));
        return at.magnitude < reach;
    }

    public static void SetCounterPlacement(Vector3 pos, float yaw, int level)
    {
        Counter = new Vector3(pos.x, 0.6f, pos.z);
        CounterYaw = yaw;
        CounterLevel = level;
        HasCounterPlaced = true;
        ReceptionistSpot = CounterPoint(CounterLane(level, 0), CounterStaffZ);
        QueueCenter = CounterPoint(0f, CounterFrontZ);
    }

    public static void ClearCounterPlacement() => HasCounterPlaced = false;

    public static void SetCrystalPlacement(Vector3 pos)
    {
        CrystalSpot = new Vector3(pos.x, 0f, pos.z);
        HasCrystalPlaced = true;
    }

    public static void SetBossChairPlacement(Vector3 pos, Seat seat)
    {
        BossChairSpot = new Vector3(pos.x, 0f, pos.z);
        BossSeat = seat;
        HasBossChairPlaced = seat != null;
    }

    public static void SetHallBoard(GameObject board, Vector3 pos, float yaw)
    {
        HallBoard = board;
        MissionBoardSpot = pos;
        MissionBoardYaw = yaw;
    }

    // The Boss attends the first window without a receptionist; with every window staffed, the shop end.
    public static float BossLane => CounterLane(CounterLevel, Mathf.Min(CounterStaff, CounterLevel));
    public static float BossCounterSpotX => CounterPoint(BossLane, CounterStaffZ).x;
    public static Vector3 BossCounterSpot => CounterPoint(BossLane, CounterStaffZ);

    public static Vector3 WaitingSpot(int i) => QueueLineSpot(BossLane, i);
    public static Vector3 PlotRequestSpot => CounterPoint(ShopEdge(CounterLevel), CounterFrontZ);
    public static Vector3 QueueLineSpot(float lane, int depth) => ClampReceptionSpot(CounterPoint(lane, CounterFrontZ - depth * CounterQueueStepZ));

    public static int WindowCapacity => CounterLevel;

    // Behind the counter, where the receptionist of a window stands.
    public static Vector3 WindowSpot(int index) => CounterPoint(CounterLane(CounterLevel, Mathf.Clamp(index, 0, CounterLevel - 1)), CounterStaffZ);

    static bool BehindCounter(Vector3 p)
    {
        if (!HasCounterPlaced) return false;
        var at = CounterLocal(p);
        return Mathf.Abs(at.x) < CounterLength(CounterLevel) * 0.5f + 0.3f && at.z > -0.85f && at.z < CounterStaffDepth;
    }

    public static Vector3 ClampReceptionSpot(Vector3 p)
    {
        if (BehindCounter(p)) p = CounterPoint(CounterLocal(p).x, -0.85f);
        var inner = receptionInner;
        return new Vector3(Mathf.Clamp(p.x, inner.xMin + 0.7f, inner.xMax - 0.7f), 1f, Mathf.Clamp(p.z, inner.yMin + 0.7f, inner.yMax - 0.7f));
    }

    // Random walkable spot inside Reception (for idling NPCs: they never wander into office, quarters or storage).
    public static Vector3 RandomReceptionSpot()
    {
        var inner = receptionInner;
        float xMin = inner.xMin + 0.7f, xMax = inner.xMax - 0.7f;
        float zMin = inner.yMin + 0.7f, zMax = inner.yMax - 0.7f;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            float x = Random.Range(xMin, xMax);
            float z = Random.Range(zMin, zMax);
            var spot = new Vector3(x, 1f, z);
            if (BehindCounter(spot)) continue;
            if ((new Vector2(x, z) - new Vector2(Display.x, Display.z)).sqrMagnitude < 1.1f * 1.1f) continue;
            return spot;
        }
        return new Vector3(QueueCenter.x, 1f, Mathf.Max(zMin, QueueCenter.z - 1.2f));
    }

    // Finds the nearest half-metre grid spot inside any room where `piece` fits (trying all 4 cardinal yaws).
    public static bool TryNearestFreeSpot(GameObject piece, Vector3 near, bool takesFloor, IEnumerable<Rect> taken,
        out Vector3 bestPos, out Quaternion bestRot)
    {
        bestPos = near;
        bestRot = piece.transform.rotation;
        var startPos = piece.transform.position; // each try moves the piece: no spot, it goes back
        float baseYaw = Mathf.Round(piece.transform.eulerAngles.y / 90f) * 90f;
        float[] yaws = { baseYaw, baseYaw + 90f, baseYaw + 180f, baseYaw + 270f };

        var candidates = new List<Vector3>();
        foreach (var room in CurrentPlan.Rooms)
        {
            var inner = InnerRect(room.Rect);
            float x0 = Mathf.Ceil(inner.xMin * 2f) * 0.5f;
            float x1 = Mathf.Floor(inner.xMax * 2f) * 0.5f;
            float z0 = Mathf.Ceil(inner.yMin * 2f) * 0.5f;
            float z1 = Mathf.Floor(inner.yMax * 2f) * 0.5f;
            for (float x = x0; x <= x1 + 0.001f; x += 0.5f)
                for (float z = z0; z <= z1 + 0.001f; z += 0.5f)
                    candidates.Add(new Vector3(x, 0f, z));
        }
        candidates.Sort((a, b) =>
        {
            float da = (a.x - near.x) * (a.x - near.x) + (a.z - near.z) * (a.z - near.z);
            float db = (b.x - near.x) * (b.x - near.x) + (b.z - near.z) * (b.z - near.z);
            return da.CompareTo(db);
        });

        var takenList = taken as IList<Rect> ?? new List<Rect>(taken);
        foreach (var c in candidates)
        {
            foreach (float yaw in yaws)
            {
                var rot = Quaternion.Euler(0f, yaw, 0f);
                piece.transform.SetPositionAndRotation(c, rot);
                var fp = Furniture.Footprint(piece);
                bool ok = takesFloor ? Fits(fp, takenList) : Inside(fp);
                if (ok)
                {
                    bestPos = c;
                    bestRot = rot;
                    return true;
                }
            }
        }
        piece.transform.SetPositionAndRotation(startPos, bestRot);
        return false;
    }

    static int Hash(int seed, int i) => unchecked(seed * 486187739 + (i + 1) * 16777619) & int.MaxValue;

    public static void ApplyPlan(GuildPlan plan)
    {
        CurrentPlan = plan ?? GuildPlan.Starting();
        var (bxMin, bzMin, bxMax, bzMax) = CurrentPlan.Bounds();
        PlanBounds = Rect.MinMaxRect(bxMin, bzMin, bxMax, bzMax);

        var reception = CurrentPlan.Reception;
        receptionInner = InnerRect(reception.Rect);
        var entrance = CurrentPlan.Entrance;
        var entCenter = DoorCenter(entrance, 0f);
        EntranceCenter = new Vector3(entCenter.x, 1f, entCenter.z);
        EntrancePoint = new Vector3(entCenter.x, 1f, entCenter.z + 1.0f);
        EntranceOutside = new Vector3(entCenter.x, 1f, entCenter.z - 6.0f);

        modelled = GuildBuilding.Fits(CurrentPlan);
        grandDoorWalls.Clear();
        foreach (var room in CurrentPlan.Rooms)
            if ((room.Kind == RoomKind.BossOffice || (modelled && room.Kind == RoomKind.ClassRoom)) && reception.Rect.TrySharedEdge(room.Rect, out var shared)
                && CurrentPlan.Doors.Any(d => !d.IsEntrance && d.Connects(reception.Id) && d.Connects(room.Id)))
                grandDoorWalls.Add(shared);

        var storage = CurrentPlan.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Storage);
        Door storageDoor = storage != null
            ? CurrentPlan.Doors.FirstOrDefault(d => !d.IsEntrance && d.Connects(storage.Id))
            : null;
        var sDoor = storageDoor != null
            ? DoorCenter(storageDoor, 0f)
            : new Vector3(reception.Rect.XMin + reception.Rect.Width * 0.5f, 0f, reception.Rect.ZMax);

        // Counter across the north part of Reception in front of the Storage door, leaving >= 1.2 m passage at the west end.
        float counterX = Mathf.Clamp(sDoor.x - 0.5f, receptionInner.xMin + 4.3f, receptionInner.xMax - 3.3f);
        float counterZ = receptionInner.yMax - 2.05f;
        Counter = new Vector3(counterX, 0.6f, counterZ);
        CounterDefault = new Vector3(counterX, 0f, counterZ);
        ReceptionistSpot = new Vector3(counterX, 1f, counterZ + 1.15f);
        QueueCenter = new Vector3(counterX, 1f, counterZ - 1.45f);

        // Hearth on the longest non-south exterior wall of Reception (first: the board keeps clear of it).
        ComputeHearthPlacement(reception);

        // Big wall MissionBoard on the longest free inner wall run of Reception.
        ComputeMissionBoardPlacement(reception);

        // Display stand against a free exterior wall segment of Reception (south-west in the starting plan).
        ComputeDisplayPlacement(reception, entrance);

        // Mailbox beside the main entrance inside Reception, clear of walkways, doors and the display pedestal.
        ComputeMailboxPlacement(reception, entrance);

        // Summoning circle & class crystal in ClassRoom; keep >= CircleEdgeClearance free around the pylons and dais.
        var classRoom = CurrentPlan.Rooms.FirstOrDefault(r => r.Kind == RoomKind.ClassRoom);
        if (classRoom != null)
        {
            var cInner = InnerRect(classRoom.Rect);
            Circle = new Vector3((classRoom.Rect.XMin + classRoom.Rect.XMax) * 0.5f, 0f, (classRoom.Rect.ZMin + classRoom.Rect.ZMax) * 0.5f);
            CrystalSpot = modelled ? GuildBuilding.Crystal : new Vector3(cInner.xMin + 0.35f, 0f, cInner.yMax - 0.85f);
            float halfRoom = Mathf.Min(cInner.width, cInner.height) * 0.5f;
            float pylonScale = (halfRoom - CircleEdgeClearance - CirclePylonRadius) / (CirclePylonOrbit * Mathf.Sqrt(0.5f));
            float daisScale = (halfRoom - CircleEdgeClearance) / CircleDaisRadius;
            CircleScale = modelled ? 1f : Mathf.Clamp(Mathf.Min(pylonScale, daisScale), 0.3f, 1f);
        }
        else
        {
            Circle = new Vector3(receptionInner.center.x, 0f, receptionInner.center.y);
            CrystalSpot = Circle + new Vector3(-2f, 0f, 0f);
            CircleScale = 1f;
        }

        // KeepClear: entrance path, circle, 1 m both sides of every door. Hardcoded board/display zones only when pre-furnished.
        float circleClear = Mathf.Max(CircleDaisRadius, CirclePylonOrbit * Mathf.Sqrt(0.5f) + CirclePylonRadius) * CircleScale + 0.25f;
        var clear = new List<Rect>
        {
            Rect.MinMaxRect(entCenter.x - 1.2f, receptionInner.yMin, entCenter.x + 1.2f, entCenter.z + 2.4f),
            Rect.MinMaxRect(Circle.x - circleClear, Circle.z - circleClear, Circle.x + circleClear, Circle.z + circleClear),
        };
        if (!StartEmpty)
        {
            clear.Add(Rect.MinMaxRect(Display.x - 1.2f, receptionInner.yMin, Display.x + 1.2f, Display.z + 1.8f));
        }
        if (!StartEmpty)
        {
            // Front of the big wall MissionBoard.
            Vector3 boardForward = Quaternion.Euler(0f, MissionBoardYaw, 0f) * Vector3.back;
            if (Mathf.Abs(boardForward.x) > 0.5f)
            {
                float x0 = boardForward.x < 0 ? MissionBoardSpot.x - 1.2f : MissionBoardSpot.x;
                float x1 = boardForward.x < 0 ? MissionBoardSpot.x : MissionBoardSpot.x + 1.2f;
                clear.Add(Rect.MinMaxRect(x0, MissionBoardSpot.z - MissionBoardWidth * 0.5f, x1, MissionBoardSpot.z + MissionBoardWidth * 0.5f));
            }
            else
            {
                float z0 = boardForward.z < 0 ? MissionBoardSpot.z - 1.2f : MissionBoardSpot.z;
                float z1 = boardForward.z < 0 ? MissionBoardSpot.z : MissionBoardSpot.z + 1.2f;
                clear.Add(Rect.MinMaxRect(MissionBoardSpot.x - MissionBoardWidth * 0.5f, z0, MissionBoardSpot.x + MissionBoardWidth * 0.5f, z1));
            }
        }
        // 1 m in front of both sides of every door.
        foreach (var d in CurrentPlan.Doors)
        {
            var dc = DoorCenter(d, 0f);
            if (d.IsEntrance)
            {
                clear.Add(Rect.MinMaxRect(dc.x - DoorHalf, dc.z + HalfThick, dc.x + DoorHalf, dc.z + HalfThick + 1.0f));
                continue;
            }
            float dHalf = IsGrandDoor(d) ? GrandDoorHalf : InnerDoorHalf;
            if (d.Edge.IsHorizontal)
                clear.Add(Rect.MinMaxRect(dc.x - dHalf, dc.z - HalfThick - 1.0f, dc.x + dHalf, dc.z + HalfThick + 1.0f));
            else
                clear.Add(Rect.MinMaxRect(dc.x - HalfThick - 1.0f, dc.z - dHalf, dc.x + HalfThick + 1.0f, dc.z + dHalf));
        }
        KeepClear = clear.ToArray();
    }

    static void ComputeMissionBoardPlacement(Room reception)
    {
        var inner = InnerRect(reception.Rect);
        // Collect all shared wall spans of Reception, split by doors, and merge collinear adjacent spans.
        var bySide = new Dictionary<WallSide, List<(float a, float b)>>
        {
            [WallSide.North] = new List<(float, float)>(),
            [WallSide.South] = new List<(float, float)>(),
            [WallSide.West] = new List<(float, float)>(),
            [WallSide.East] = new List<(float, float)>(),
        };
        foreach (var other in CurrentPlan.Rooms)
        {
            if (other.Id == reception.Id || !reception.Rect.TrySharedEdge(other.Rect, out var shared)) continue;
            WallSide side = shared.IsHorizontal
                ? (shared.ZMin == reception.Rect.ZMax ? WallSide.North : WallSide.South)
                : (shared.XMin == reception.Rect.XMax ? WallSide.East : WallSide.West);
            float a = shared.IsHorizontal ? shared.XMin : shared.ZMin;
            float b = shared.IsHorizontal ? shared.XMax : shared.ZMax;
            bySide[side].Add((a, b));
        }

        WallSide bestSide = WallSide.East;
        float bestA = 0f, bestB = 0f, bestLen = 0f;
        foreach (var kv in bySide)
        {
            var spans = kv.Value;
            if (spans.Count == 0) continue;
            spans.Sort((p, q) => p.a.CompareTo(q.a));
            var merged = new List<(float a, float b)>();
            foreach (var s in spans)
            {
                if (merged.Count > 0 && Mathf.Approximately(merged[merged.Count - 1].b, s.a))
                    merged[merged.Count - 1] = (merged[merged.Count - 1].a, s.b);
                else
                    merged.Add(s);
            }
            // Clamp to Reception's inner wall range and subtract any doors on this wall.
            bool horiz = kv.Key is WallSide.North or WallSide.South;
            float limitMin = horiz ? inner.xMin : inner.yMin;
            float limitMax = horiz ? inner.xMax : inner.yMax;
            float wallCoord = kv.Key switch
            {
                WallSide.North => reception.Rect.ZMax,
                WallSide.South => reception.Rect.ZMin,
                WallSide.East => reception.Rect.XMax,
                _ => reception.Rect.XMin,
            };

            foreach (var raw in merged)
            {
                var pieces = new List<(float a, float b)> { (Mathf.Max(limitMin, raw.a), Mathf.Min(limitMax, raw.b)) };
                foreach (var d in CurrentPlan.Doors)
                {
                    if (d.IsEntrance || d.Edge.IsHorizontal != horiz) continue;
                    float dcCoord = horiz ? d.Edge.ZMin : d.Edge.XMin;
                    if (!Mathf.Approximately(dcCoord, wallCoord)) continue;
                    float dMid = horiz ? (d.Edge.XMin + d.Edge.XMax) * 0.5f : (d.Edge.ZMin + d.Edge.ZMax) * 0.5f;
                    float dCut = (IsGrandDoor(d) ? GrandDoorHalf + GrandDoorJambWidth : InnerDoorHalf + InnerDoorJambWidth) + 0.15f;
                    float cut0 = dMid - dCut, cut1 = dMid + dCut;
                    var next = new List<(float a, float b)>();
                    foreach (var p in pieces)
                    {
                        if (cut1 <= p.a || cut0 >= p.b) { next.Add(p); continue; }
                        if (cut0 > p.a) next.Add((p.a, cut0));
                        if (cut1 < p.b) next.Add((cut1, p.b));
                    }
                    pieces = next;
                }
                foreach (var p in pieces)
                {
                    float len = p.b - p.a;
                    if (len > bestLen) { bestLen = len; bestSide = kv.Key; bestA = p.a; bestB = p.b; }
                }
            }
        }

        if (bestLen <= 0.5f)
        {
            MissionBoardSpot = new Vector3(inner.xMax, 0f, inner.center.y);
            MissionBoardYaw = 90f;
            MissionBoardWidth = 3.5f;
            return;
        }
        // The wall is chosen without the hearth (the other pieces are laid out around the board); the chosen run is only
        // shortened so the whole board can be reached when the hearth is on that wall or just round the corner.
        bool bestHoriz = bestSide is WallSide.North or WallSide.South;
        float hearthAlong = bestHoriz ? hearthSpot.x : hearthSpot.z;
        float bestWall = bestSide switch { WallSide.North => inner.yMax, WallSide.South => inner.yMin, WallSide.East => inner.xMax, _ => inner.xMin };
        if (Mathf.Abs((bestHoriz ? hearthSpot.z : hearthSpot.x) - bestWall) < HearthBoardReach)
        {
            if (hearthAlong >= (bestA + bestB) * 0.5f) bestB = Mathf.Min(bestB, hearthAlong - HearthBoardClearance);
            else bestA = Mathf.Max(bestA, hearthAlong + HearthBoardClearance);
            bestLen = bestB - bestA;
        }
        float mid = (bestA + bestB) * 0.5f;
        MissionBoardWidth = Mathf.Clamp(bestLen - 0.6f, 2.0f, 3.8f);
        switch (bestSide)
        {
            case WallSide.North: MissionBoardSpot = new Vector3(mid, 0f, inner.yMax); MissionBoardYaw = 0f; break;
            case WallSide.South: MissionBoardSpot = new Vector3(mid, 0f, inner.yMin); MissionBoardYaw = 180f; break;
            case WallSide.East:  MissionBoardSpot = new Vector3(inner.xMax, 0f, mid); MissionBoardYaw = 90f; break;
            default:             MissionBoardSpot = new Vector3(inner.xMin, 0f, mid); MissionBoardYaw = -90f; break;
        }
    }

    static void ComputeHearthPlacement(Room reception)
    {
        var ext = CurrentPlan.ExteriorWalls(reception.Id);
        WallSegment best = default;
        float bestLen = -1f;
        foreach (var seg in ext)
        {
            if (seg.Side == WallSide.South) continue;
            if (seg.Length > bestLen) { bestLen = seg.Length; best = seg; }
        }
        if (bestLen < 0f && ext.Count > 0) { best = ext[0]; bestLen = best.Length; }
        hasHearthSegment = bestLen > 0f;
        hearthSegment = best;
        if (!hasHearthSegment)
        {
            hearthSpot = new Vector3(receptionInner.xMax - 1.5f, 0f, receptionInner.yMax);
            hearthChimneySpot = new Vector3(receptionInner.xMax - 1.5f, 0f, reception.Rect.ZMax + 0.62f);
            hearthYaw = 0f;
            return;
        }
        float mx = (best.XMin + best.XMax) * 0.5f, mz = (best.ZMin + best.ZMax) * 0.5f;
        switch (best.Side)
        {
            case WallSide.North:
                hearthSpot = new Vector3(mx, 0f, best.ZMin - HalfThick);
                hearthChimneySpot = new Vector3(mx, 0f, best.ZMin + 0.62f);
                hearthYaw = 0f;
                break;
            case WallSide.South:
                hearthSpot = new Vector3(mx, 0f, best.ZMin + HalfThick);
                hearthChimneySpot = new Vector3(mx, 0f, best.ZMin - 0.62f);
                hearthYaw = 180f;
                break;
            case WallSide.East:
                hearthSpot = new Vector3(best.XMin - HalfThick, 0f, mz);
                hearthChimneySpot = new Vector3(best.XMin + 0.62f, 0f, mz);
                hearthYaw = 90f;
                break;
            default:
                hearthSpot = new Vector3(best.XMin + HalfThick, 0f, mz);
                hearthChimneySpot = new Vector3(best.XMin - 0.62f, 0f, mz);
                hearthYaw = -90f;
                break;
        }
    }

    static void ComputeDisplayPlacement(Room reception, Door entrance)
    {
        // Place against the south wall to the west of the entrance if wide enough, otherwise pick a free exterior span.
        float leftSpan = entrance.Edge.XMin - reception.Rect.XMin;
        if (leftSpan >= 2.0f)
        {
            Display = new Vector3((reception.Rect.XMin + entrance.Edge.XMin) * 0.5f, 0f, receptionInner.yMin + 0.5f);
            displayYaw = 180f;
            return;
        }
        float rightSpan = reception.Rect.XMax - entrance.Edge.XMax;
        Display = new Vector3((entrance.Edge.XMax + reception.Rect.XMax) * 0.5f, 0f, receptionInner.yMin + 0.5f);
        displayYaw = 180f;
        if (rightSpan < 2.0f) Display = new Vector3(receptionInner.xMin + 1.0f, 0f, receptionInner.yMin + 0.5f);
    }

    static void ComputeMailboxPlacement(Room reception, Door entrance)
    {
        float z = receptionInner.yMin + 0.55f;
        float rightSpan = reception.Rect.XMax - entrance.Edge.XMax;
        if (rightSpan >= 2.2f)
        {
            float x = Mathf.Clamp(entrance.Edge.XMax + 1.6f, receptionInner.xMin + 0.6f, receptionInner.xMax - 0.6f);
            MailboxSpot = new Vector3(x, 0f, z);
            MailboxYaw = 180f;
            return;
        }
        float leftSpan = entrance.Edge.XMin - reception.Rect.XMin;
        float fallbackX = leftSpan >= 2.2f
            ? Mathf.Clamp(entrance.Edge.XMin - 1.6f, receptionInner.xMin + 0.6f, receptionInner.xMax - 0.6f)
            : receptionInner.xMax - 0.6f;
        MailboxSpot = new Vector3(fallbackX, 0f, z);
        MailboxYaw = 180f;
    }

    // Builds the whole guild building from `plan` under one root ("Salon"); `taken` receives the floor its furniture covers.
    public static GameObject Build(GuildPlan plan, int seed, List<Rect> taken, int openContracts = -1, Crest crest = null, bool hasUnreadMail = false)
    {
        ApplyPlan(plan);
        var style = FurnitureStyle.FromSeed(seed, crest);
        var root = new GameObject("Salon");
        var k = new FurnitureKit(seed, style);

        // 1. Plank floor per room.
        foreach (var room in CurrentPlan.Rooms)
        {
            var r = room.Rect;
            if (!modelled) k.Box(style.Planks, new Vector3((r.XMin + r.XMax) * 0.5f, -0.05f, (r.ZMin + r.ZMax) * 0.5f),
                new Vector3(r.Width, 0.1f, r.Depth));
        }

        // Entrance threshold.
        var entrance = CurrentPlan.Entrance;
        var entPos = DoorCenter(entrance, 0f);
        if (!modelled) k.Box(style.Stone, new Vector3(entPos.x, -0.02f, entPos.z - 0.05f), new Vector3(2 * DoorHalf, 0.06f, 0.7f));

        // 2. Corner piers at every unique wall vertex so corners of differing heights meet cleanly without z-fighting.
        var cornerHeights = new Dictionary<(int x, int z), float>();
        void NoteCorner(int x, int z, float top)
        {
            var key = (x, z);
            if (!cornerHeights.TryGetValue(key, out float prev) || top > prev) cornerHeights[key] = top;
        }
        foreach (var room in CurrentPlan.Rooms)
        {
            float top = WallTopOf(room.Kind);
            var r = room.Rect;
            NoteCorner(r.XMin, r.ZMin, top);
            NoteCorner(r.XMax, r.ZMin, top);
            NoteCorner(r.XMin, r.ZMax, top);
            NoteCorner(r.XMax, r.ZMax, top);
        }

        // 3. Exterior wall segments (windows, entrance doorway) and shared wall segments (built once, inner doors).
        var allWallSegments = new List<(CellEdge edge, float top, bool hasDoor, bool isEntrance, float doorMid, List<(float offset, bool small)> windows, float yaw)>();
        var quartersLongestExt = LongestExteriorWall(CurrentPlan.Rooms.FirstOrDefault(r => r.Kind == RoomKind.BossQuarters));

        foreach (var room in CurrentPlan.Rooms)
        {
            float top = WallTopOf(room.Kind);
            foreach (var seg in CurrentPlan.ExteriorWalls(room.Id))
            {
                NoteCorner(seg.XMin, seg.ZMin, top);
                NoteCorner(seg.XMax, seg.ZMax, top);
                bool hasEnt = entrance != null && seg.Edge.Contains(entrance.Edge);
                bool isHearthSeg = hasHearthSegment && room.Kind == RoomKind.Reception && seg.Equals(hearthSegment);
                var windows = modelled ? GuildBuilding.WindowsOf(seg) : ComputeWindows(seg, room, hasEnt, isHearthSeg, quartersLongestExt);
                float yaw = seg.Side switch { WallSide.North => 0f, WallSide.South => 180f, WallSide.East => 90f, _ => -90f };
                float segMid = seg.Edge.IsHorizontal ? (seg.XMin + seg.XMax) * 0.5f : (seg.ZMin + seg.ZMax) * 0.5f;
                float doorMid = hasEnt ? (entPos.x - segMid) : 0f;
                if (modelled) OuterFace(k, seg, yaw, top, windows, hasEnt ? doorMid : float.NaN);
                else BuildWallSegment(k, seg.Edge, yaw, top, windows, hasDoor: hasEnt, isEntrance: hasEnt, doorOffset: doorMid, isBossQuarters: room.Kind == RoomKind.BossQuarters);
                allWallSegments.Add((seg.Edge, top, hasEnt, hasEnt, doorMid, windows, yaw));
            }
        }

        var rooms = CurrentPlan.Rooms;
        for (int i = 0; i < rooms.Count; i++)
        {
            for (int j = i + 1; j < rooms.Count; j++)
            {
                if (!rooms[i].Rect.TrySharedEdge(rooms[j].Rect, out var shared)) continue;
                float top = Mathf.Max(WallTopOf(rooms[i].Kind), WallTopOf(rooms[j].Kind));
                NoteCorner(shared.XMin, shared.ZMin, top);
                NoteCorner(shared.XMax, shared.ZMax, top);
                var door = CurrentPlan.Doors.FirstOrDefault(d => !d.IsEntrance && d.Connects(rooms[i].Id) && d.Connects(rooms[j].Id));
                bool hasDoor = door != null && shared.Contains(door.Edge);
                float segMid = shared.IsHorizontal ? (shared.XMin + shared.XMax) * 0.5f : (shared.ZMin + shared.ZMax) * 0.5f;
                float doorMid = hasDoor
                    ? ((shared.IsHorizontal ? (door.Edge.XMin + door.Edge.XMax) * 0.5f : (door.Edge.ZMin + door.Edge.ZMax) * 0.5f) - segMid)
                    : 0f;
                float yaw = shared.IsHorizontal ? 0f : 90f;
                if (!modelled) BuildWallSegment(k, shared, yaw, top, null, hasDoor: hasDoor, isEntrance: false, doorOffset: doorMid, isBossQuarters: false);
                allWallSegments.Add((shared, top, hasDoor, false, doorMid, null, yaw));
            }
        }

        foreach (var kv in cornerHeights)
            if (!modelled || IsOuterCorner(kv.Key.x, kv.Key.z))
                CornerPier(k, new Vector3(kv.Key.x, 0f, kv.Key.z), kv.Value);

        // 4. Gables and Reception interior trusses + south entrance gable with guild emblem.
        foreach (var room in CurrentPlan.Rooms)
        {
            if (modelled) OuterGables(k, room); else RoomGables(k, room);
            if (room.Kind == RoomKind.Reception)
            {
                if (!modelled) Trusses(k, room);
                SouthEntranceGable(k, entPos, WallTopOf(room.Kind));
            }
        }

        // 5. Hearth chimney stack outside Reception.
        if (!modelled)
        {
            k.Box(style.Stone, hearthChimneySpot + Vector3.up * 3.8f, new Vector3(0.8f, 7.6f, 1.3f));
            k.Box(style.Stone, hearthChimneySpot + Vector3.up * 7.65f, new Vector3(0.95f, 0.12f, 1.45f));
        }

        // 6. Summoning circle in ClassRoom (scaled so >= 0.6 m floor stays free all round).
        if (modelled) GuildBuilding.GuildShields(k);
        else SummoningCircle(k);

        Attach(k.Build("Edificio"), root);
        BuildEntranceLeaves(root.transform, style);

        // 7. Roofs: one pitched shingle roof per room under one "Tejado" object so hiding Tejado reveals all rooms from above.
        var roofKit = new FurnitureKit(seed, style);
        foreach (var room in CurrentPlan.Rooms)
            RoomRoof(roofKit, room, entPos);
        Attach(roofKit.Build("Tejado"), root);

        // 8. Floor and wall colliders.
        Colliders(root, allWallSegments);
        if (modelled) GuildBuilding.Raise(root, taken);

        // 9. Starting furniture (free from the Crown).
        var entSeg = allWallSegments.FirstOrDefault(w => w.isEntrance);
        PlaceStartingFurniture(root, seed, style, taken, entPos, openContracts, hasUnreadMail, (entSeg.edge, entSeg.windows));
        return root;
    }

    static WallSegment LongestExteriorWall(Room room)
    {
        if (room == null) return default;
        var ext = CurrentPlan.ExteriorWalls(room.Id);
        WallSegment best = default;
        int bestLen = -1;
        foreach (var seg in ext)
            if (seg.Length > bestLen) { bestLen = seg.Length; best = seg; }
        return best;
    }

    static List<(float offset, bool small)> ComputeWindows(WallSegment seg, Room room, bool hasEntrance, bool hasHearth, WallSegment quartersBest)
    {
        var list = new List<(float, bool)>();
        if (hasHearth) return list;
        if (room.Kind == RoomKind.BossQuarters)
        {
            if (seg.Equals(quartersBest) && seg.Length >= 2f * (WindowEdgeClearance + SmallWin))
                list.Add((0f, true));
            return list;
        }

        float halfLen = seg.Length * 0.5f;
        var spans = new List<(float a, float b)>();
        if (hasEntrance)
        {
            float segMid = seg.Edge.IsHorizontal ? (seg.XMin + seg.XMax) * 0.5f : (seg.ZMin + seg.ZMax) * 0.5f;
            float dMid = (seg.Edge.IsHorizontal ? EntranceCenter.x : EntranceCenter.z) - segMid;
            spans.Add((-halfLen, dMid - DoorHalf - 0.25f));
            spans.Add((dMid + DoorHalf + 0.25f, halfLen));
        }
        else
        {
            spans.Add((-halfLen, halfLen));
        }

        foreach (var (a, b) in spans)
        {
            float minC = a + WindowEdgeClearance + Win;
            float maxC = b - WindowEdgeClearance - Win;
            if (maxC < minC - 0.001f) continue;
            float usable = Mathf.Max(0f, maxC - minC);
            int count = 1 + Mathf.FloorToInt(usable / WindowSpacing);
            if (count == 1) list.Add(((minC + maxC) * 0.5f, false));
            else
                for (int i = 0; i < count; i++)
                    list.Add((Mathf.Lerp(minC, maxC, i / (float)(count - 1)), false));
        }
        return list;
    }

    static void CornerPier(FurnitureKit k, Vector3 at, float top)
    {
        var s = k.S;
        k.Box(s.Stone, at + new Vector3(0f, Base * 0.5f, 0f), new Vector3(PierStoneHalf * 2f, Base, PierStoneHalf * 2f));
        k.Box(s.DarkWood, at + new Vector3(0f, (Base + top) * 0.5f, 0f), new Vector3(PierWoodHalf * 2f, top - Base, PierWoodHalf * 2f));
    }

    static void BuildWallSegment(FurnitureKit k, CellEdge edge, float yaw, float top, List<(float offset, bool small)> windows,
        bool hasDoor, bool isEntrance, float doorOffset, bool isBossQuarters)
    {
        var s = k.S;
        var center = new Vector3((edge.XMin + edge.XMax) * 0.5f, 0f, (edge.ZMin + edge.ZMax) * 0.5f);
        float fullLen = edge.Length;
        float stoneSpanMin = -fullLen * 0.5f + PierStoneHalf;
        float stoneSpanMax = fullLen * 0.5f - PierStoneHalf;
        float woodSpanMin = -fullLen * 0.5f + PierWoodHalf;
        float woodSpanMax = fullLen * 0.5f - PierWoodHalf;
        if (woodSpanMax <= woodSpanMin) return;

        float plate = top - 0.2f, low = Base + 0.2f, panel = WallPlasterThick;
        float sill = isBossQuarters ? top - 1.05f : Mathf.Min(2.0f, plate - 1.15f);
        float head = isBossQuarters ? top - 0.45f : Mathf.Min(3.2f, plate - 0.25f);

        // Offsets arrive along the world axis (+x or +z); the wall's own x runs the other way at yaw 180 and yaw 90.
        if (yaw == 180f || yaw == 90f)
        {
            doorOffset = -doorOffset;
            if (windows != null) windows = windows.ConvertAll(w => (-w.offset, w.small));
        }
        k.Push(center, yaw);
        var openings = new List<(float a, float b, bool door, bool small)>();
        if (hasDoor)
        {
            float half = isEntrance ? DoorHalf + EntranceJambWidth
                : IsGrandDoorWall(edge) ? GrandDoorHalf + GrandDoorJambWidth
                : InnerDoorHalf + InnerDoorJambWidth;
            float da = Mathf.Max(woodSpanMin, doorOffset - half);
            float db = Mathf.Min(woodSpanMax, doorOffset + half);
            if (db > da) openings.Add((da, db, true, false));
        }
        if (windows != null)
        {
            foreach (var (w, small) in windows)
            {
                float hw = small ? SmallWin : Win;
                float wa = Mathf.Max(woodSpanMin, w - hw);
                float wb = Mathf.Min(woodSpanMax, w + hw);
                if (wb > wa) openings.Add((wa, wb, false, small));
            }
        }
        openings.Sort((p, q) => p.a.CompareTo(q.a));

        var solid = new List<(float a, float b)>();
        float x = woodSpanMin;
        foreach (var o in openings)
        {
            if (o.a > x) solid.Add((x, o.a));
            x = Mathf.Max(x, o.b);
        }
        if (woodSpanMax > x) solid.Add((x, woodSpanMax));

        // Stone base (between stone pier faces) and sill beam (between wood pier faces) skip the door frame.
        static List<(float a, float b)> SubtractDoor(float min, float max, bool hasDoorOpen, (float a, float b, bool door, bool small) doorOpen)
        {
            var runs = new List<(float a, float b)>();
            if (hasDoorOpen)
            {
                if (doorOpen.a > min + 0.005f) runs.Add((min, Mathf.Min(max, doorOpen.a)));
                if (max > doorOpen.b + 0.005f) runs.Add((Mathf.Max(min, doorOpen.b), max));
            }
            else if (max > min + 0.005f) runs.Add((min, max));
            return runs;
        }
        var dOpen = hasDoor ? openings.Find(o => o.door) : default;
        bool hasDoorOpen = hasDoor && dOpen.door;
        foreach (var (a, b) in SubtractDoor(stoneSpanMin, stoneSpanMax, hasDoorOpen, dOpen))
            k.Box(s.Stone, new Vector3((a + b) * 0.5f, Base * 0.5f, 0f), new Vector3(b - a, Base, WallStoneThick));
        foreach (var (a, b) in SubtractDoor(woodSpanMin, woodSpanMax, hasDoorOpen, dOpen))
            k.Box(s.DarkWood, new Vector3((a + b) * 0.5f, Base + 0.1f, 0f), new Vector3(b - a, 0.2f, WallWoodThick));
        k.Box(s.DarkWood, new Vector3((woodSpanMin + woodSpanMax) * 0.5f, plate + 0.1f, 0f), new Vector3(woodSpanMax - woodSpanMin, 0.2f, WallWoodThick));

        const float StudWidth = 0.18f, StudHalf = StudWidth * 0.5f, BraceHalfHeight = 0.07f;
        foreach (var (a, b) in solid)
        {
            float w = b - a;
            if (w < 0.02f) continue;
            k.Box(s.Plaster, new Vector3((a + b) * 0.5f, (low + plate) * 0.5f, 0f), new Vector3(w, plate - low, panel));
            bool leftWin = openings.Exists(o => !o.door && Mathf.Abs(o.b - a) < 0.001f);
            bool rightWin = openings.Exists(o => !o.door && Mathf.Abs(o.a - b) < 0.001f);
            int bays = Mathf.Max(1, Mathf.CeilToInt(w / 2.6f));
            var bayLeftEdge = new float[bays + 1];
            var bayRightEdge = new float[bays + 1];
            for (int i = 0; i <= bays; i++)
            {
                bool emit = i == 0 ? (leftWin && w >= StudWidth + 0.04f)
                    : i == bays ? (rightWin && w >= StudWidth + 0.04f)
                    : (w / bays >= StudWidth + 0.08f);
                if (!emit)
                {
                    bayLeftEdge[i] = bayRightEdge[i] = i == 0 ? a : b;
                    continue;
                }
                float px = i == 0 ? a + StudHalf - 0.01f : i == bays ? b - StudHalf + 0.01f : a + w * i / bays; // 1 cm into the window opening: clear of the plaster's end face
                k.Box(s.DarkWood, new Vector3(px, (low + plate) * 0.5f, 0f), new Vector3(StudWidth, plate - low, WallWoodThick));
                bayLeftEdge[i] = px - StudHalf;
                bayRightEdge[i] = px + StudHalf;
            }
            for (int i = 0; i < bays; i++)
            {
                float bx0 = bayRightEdge[i], bx1 = bayLeftEdge[i + 1];
                float bw = bx1 - bx0, bh = plate - low;
                if (bw < 1.0f || !k.Chance(0.5f)) continue;
                float diagLen = Mathf.Sqrt(bw * bw + bh * bh);
                float insetX = BraceHalfHeight * (bh / diagLen) + 0.005f;
                float insetY = BraceHalfHeight * (bw / diagLen) + 0.005f;
                if (bw - 2f * insetX <= 0.2f || bh - 2f * insetY <= 0.2f) continue;
                bool up = k.Chance(0.5f);
                k.Beam(s.DarkWood,
                    new Vector3(bx0 + insetX, up ? low + insetY : plate - insetY, 0f),
                    new Vector3(bx1 - insetX, up ? plate - insetY : low + insetY, 0f),
                    WallBraceThick, BraceHalfHeight * 2f);
            }
        }

        foreach (var o in openings)
        {
            float c = (o.a + o.b) * 0.5f, w = o.b - o.a;
            if (o.door)
            {
                if (isEntrance)
                {
                    if (plate > 3.3f) k.Box(s.Plaster, new Vector3(c, (3.3f + plate) * 0.5f, 0f), new Vector3(w, plate - 3.3f, panel));
                    k.Push(new Vector3(c, 0f, 0f), 0f);
                    Doorway(k);
                    k.Pop();
                }
                else if (IsGrandDoorWall(edge))
                {
                    float lintelTop = GrandDoorHeight + 0.3f;
                    if (plate > lintelTop) k.Box(s.Plaster, new Vector3(c, (lintelTop + plate) * 0.5f, 0f), new Vector3(w, plate - lintelTop, panel));
                    GrandDoorFrame(k, c);
                }
                else
                {
                    float lintelTop = InnerDoorHeight + 0.16f;
                    if (plate > lintelTop) k.Box(s.Plaster, new Vector3(c, (lintelTop + plate) * 0.5f, 0f), new Vector3(w, plate - lintelTop, panel));
                    InnerDoorFrame(k, c);
                }
                continue;
            }
            // Plaster stops inside the sill board and inside the lintel: sharing their faces made the reveal flicker.
            float plasterTop = sill - 0.04f, plasterBottom = head + 0.07f;
            if (plasterTop > low) k.Box(s.Plaster, new Vector3(c, (low + plasterTop) * 0.5f, 0f), new Vector3(w, plasterTop - low, panel));
            if (plate > plasterBottom) k.Box(s.Plaster, new Vector3(c, (plasterBottom + plate) * 0.5f, 0f), new Vector3(w, plate - plasterBottom, panel));
            k.Box(s.DarkWood, new Vector3(c, sill - 0.04f, -0.04f), new Vector3(w + 0.2f, 0.08f, Thick + 0.14f));
            k.Box(s.DarkWood, new Vector3(c, head + 0.07f, 0f), new Vector3(w + 0.1f, 0.14f, WallStoneThick));
            k.Box(s.DarkWood, new Vector3(c, (sill + head) * 0.5f, 0f), new Vector3(0.06f, head - sill, 0.1f));
            k.Box(s.DarkWood, new Vector3(c, (sill + head) * 0.5f + 0.06f, 0f), new Vector3(w, 0.06f, 0.1f));
            if (!o.small)
                foreach (float side in new[] { -1f, 1f })
                {
                    // None where the entrance's leaves fold back.
                    if (isEntrance && Mathf.Abs(c + side * (Win + 0.36f) - doorOffset) < 2f * DoorHalf + 0.33f) continue;
                    k.Box(s.Painted, new Vector3(c + side * (Win + 0.36f), (sill + head) * 0.5f, Thick * 0.5f + 0.05f), new Vector3(0.56f, head - sill - 0.05f, 0.04f));
                }
        }
        k.Pop();
    }

    // ---- The modelled building's outside: Blender made the rooms and the walls' plaster; stone, timber and shutters go on here ----

    const float OuterWoodFace = 0.29f, OuterStoneFace = 0.31f, OuterDepth = 0.13f; // metres from the wall's middle; how deep they go in
    static float OuterZ(float face) => face - OuterDepth * 0.5f;

    // A building corner: only one room has a corner there, or the wall steps back. Where a side wall just meets a longer one, a pier would show inside.
    static bool IsOuterCorner(int x, int z)
    {
        bool xEdge = false, zEdge = false;
        foreach (var room in CurrentPlan.Rooms)
        {
            var r = room.Rect;
            if (z > r.ZMin && z < r.ZMax && (x == r.XMin || x == r.XMax)) zEdge = true;
            if (x > r.XMin && x < r.XMax && (z == r.ZMin || z == r.ZMax)) xEdge = true;
        }
        return !xEdge && !zEdge;
    }

    static void OuterFace(FurnitureKit k, WallSegment seg, float yaw, float top, List<(float offset, bool small)> windows, float door)
    {
        var s = k.S;
        float half = seg.Length * 0.5f, flip = yaw == 180f || yaw == 90f ? -1f : 1f; // offsets run along the world's axis
        const float WindowHalf = GuildBuilding.WindowHalf, Sill = GuildBuilding.WindowSill, Head = GuildBuilding.WindowHead, Post = 0.17f;
        float plate = top - 0.2f, low = Base + 0.16f, doorHalf = DoorHalf + 0.24f;
        k.Push(new Vector3((seg.XMin + seg.XMax) * 0.5f, 0f, (seg.ZMin + seg.ZMax) * 0.5f), yaw);
        void Timber(float x, float y, float w, float h) => k.Box(s.DarkWood, new Vector3(x, y, OuterZ(OuterWoodFace)), new Vector3(w, h, OuterDepth));
        bool hasDoor = !float.IsNaN(door);
        float d = hasDoor ? door * flip : 0f;
        foreach (var (a, b) in hasDoor ? new[] { (-half, d - doorHalf), (d + doorHalf, half) } : new[] { (-half, half) })
        {
            k.Box(s.Stone, new Vector3((a + b) * 0.5f, Base * 0.5f, OuterZ(OuterStoneFace)), new Vector3(b - a, Base, OuterDepth));
            Timber((a + b) * 0.5f, Base + 0.08f, b - a, 0.16f);
        }
        Timber(0f, plate + 0.1f, 2f * half, 0.2f);

        var posts = new List<float>();
        foreach (var (offset, _) in windows)
        {
            float c = offset * flip;
            foreach (float side in new[] { -1f, 1f })
            {
                posts.Add(c + side * (WindowHalf + Post * 0.5f));
                if (hasDoor && Mathf.Abs(c + side * (WindowHalf + 0.32f) - d) < 2f * DoorHalf + 0.33f) continue; // the entrance's leaves fold back there
                k.Box(s.Painted, new Vector3(c + side * (WindowHalf + 0.32f), (Sill + Head) * 0.5f, OuterWoodFace + 0.03f), new Vector3(0.56f, Head - Sill - 0.05f, 0.04f));
            }
            Timber(c, Head + 0.1f, 2f * WindowHalf, 0.16f);
        }
        bool lancets = GuildBuilding.HasLancets(seg);
        if (lancets) foreach (float x in new[] { -2.78f, -1.1f, 1.1f, 2.78f }) posts.Add(x);
        else
            for (float x = -half + 3f; x < half - 1f; x += 3f)
                if (!hasDoor || Mathf.Abs(x - d) > doorHalf + 0.2f) posts.Add(x);
        foreach (float x in posts) Timber(x, (low + plate) * 0.5f, Post, plate - low);

        // Braces in the bays without a window or door.
        posts.Add(-half + 0.28f);
        posts.Add(half - 0.28f);
        posts.Sort();
        for (int i = 0; i + 1 < posts.Count && !lancets; i++)
        {
            float a = posts[i] + Post * 0.5f, b = posts[i + 1] - Post * 0.5f, mid = (a + b) * 0.5f;
            if (b - a < 0.9f || (hasDoor && d > a - doorHalf && d < b + doorHalf) || windows.Exists(w => Mathf.Abs(w.offset * flip - mid) < WindowHalf)) continue;
            bool up = k.Chance(0.5f);
            k.Beam(s.DarkWood, new Vector3(a, up ? low : plate, OuterZ(OuterWoodFace - 0.01f)), new Vector3(b, up ? plate : low, OuterZ(OuterWoodFace - 0.01f)), OuterDepth, 0.14f);
        }
        k.Pop();
    }

    // The timber of the gables that face outdoors, clear of their windows. Every ridge runs along x.
    static void OuterGables(FurnitureKit k, Room room)
    {
        var s = k.S;
        var r = room.Rect;
        float top = WallTopOf(room.Kind), ridge = RidgeOf(room);
        float half = r.Depth * 0.5f, slope = RoofPitch, z = OuterZ(OuterWoodFace), railZ = OuterZ(OuterWoodFace + 0.01f);
        float[] rails = room.Kind switch // clear of the round window and of the lancets
        {
            RoomKind.Reception => new[] { 6.45f, 9.42f },
            RoomKind.ClassRoom => new[] { 7.3f },
            RoomKind.BossOffice => new[] { 5.4f },
            _ => new float[0],
        };
        foreach (float end in room.Kind == RoomKind.Reception ? new[] { -1f } : room.Kind == RoomKind.Storage ? new[] { -1f, 1f } : new[] { 1f })
        {
        k.Push(new Vector3(end < 0f ? r.XMin : r.XMax, 0f, (r.ZMin + r.ZMax) * 0.5f), end * 90f);
        foreach (float side in new[] { -1f, 1f })
        {
            k.Beam(s.DarkWood, new Vector3(0f, ridge - 0.1f, z), new Vector3(side * half, top - 0.1f, z), OuterDepth, 0.2f);
            foreach (float x in room.Kind switch
                     {
                         RoomKind.Reception => new[] { 1.32f, 2.9f, 4.5f, 6.1f },
                         RoomKind.ClassRoom => new[] { 1.1f, 2.78f },
                         _ => new[] { half * 0.45f },
                     })
            {
                float head = ridge - slope * x - 0.1f;
                k.Box(s.DarkWood, new Vector3(side * x, (top + head) * 0.5f, z), new Vector3(0.17f, head - top, OuterDepth));
            }
        }
        foreach (float y in rails) k.Box(s.DarkWood, new Vector3(0f, y, railZ), new Vector3(2f * ((ridge - y) / slope - 0.2f), 0.18f, OuterDepth));
        if (rails.Length > 0)
        {
            float from = rails[rails.Length - 1];
            k.Box(s.DarkWood, new Vector3(0f, (from + ridge - 0.1f) * 0.5f, z), new Vector3(0.17f, ridge - 0.1f - from, OuterDepth));
        }
        k.Pop();
        }
        if (room.Kind == RoomKind.Reception) InnerGable(k, room, ridge, z);
        if (room.Kind == RoomKind.ClassRoom) // its higher roof ends in a step over Reception's
        {
            k.Push(new Vector3(r.XMin, 0f, (r.ZMin + r.ZMax) * 0.5f), -90f);
            k.Beam(s.DarkWood, new Vector3(0f, ridge - 0.02f, z), new Vector3(half, top - 0.02f, z), OuterDepth, 0.2f); // yaw -90: local x is world z
            k.Pop();
        }
    }

    // Reception's east gable stands clear over the roofs of the two rooms behind it: timber only there, none may show inside them.
    static void InnerGable(FurnitureKit k, Room reception, float ridge, float z)
    {
        var s = k.S;
        var r = reception.Rect;
        const float Over = 0.35f, Rail = 9.42f, Post = 0.17f;
        float midZ = (r.ZMin + r.ZMax) * 0.5f, half = r.Depth * 0.5f, eave = ridge - RoofPitch * half;
        float Behind(float worldZ) => RoofOver(new Vector3(r.XMax + 1f, 0f, worldZ));
        k.Push(new Vector3(r.XMax, 0f, midZ), 90f); // local x is world -z
        foreach (float side in new[] { -1f, 1f })
        {
            float reach = half;
            while (reach > 0f && Behind(midZ - side * reach * 0.999f) + Over > ridge - RoofPitch * reach) reach -= 0.05f;
            k.Beam(s.DarkWood, new Vector3(0f, ridge - 0.1f, z), new Vector3(side * reach, ridge - RoofPitch * reach - 0.1f, z), OuterDepth, 0.2f);
            foreach (float x in new[] { 1.32f, 2.9f, 4.5f, 6.1f })
            {
                float foot = Mathf.Max(eave, Behind(midZ - side * x) + Over - 0.15f), head = ridge - RoofPitch * x - 0.1f;
                if (head - foot > 0.4f) k.Box(s.DarkWood, new Vector3(side * x, (foot + head) * 0.5f, z), new Vector3(Post, head - foot, OuterDepth));
            }
        }
        k.Box(s.DarkWood, new Vector3(0f, Rail, OuterZ(OuterWoodFace + 0.01f)), new Vector3(2f * ((ridge - Rail) / RoofPitch - 0.2f), 0.18f, OuterDepth));
        k.Box(s.DarkWood, new Vector3(0f, (Rail + ridge - 0.1f) * 0.5f, z), new Vector3(Post, ridge - 0.1f - Rail, OuterDepth));
        k.Pop();
    }

    // Simple timber frame around an inner 1.2 m clear doorway (jambs outside the 1.2 m clear gap).
    static void InnerDoorFrame(FurnitureKit k, float centerX)
    {
        var s = k.S;
        foreach (float side in new[] { -1f, 1f })
            k.Box(s.DarkWood, new Vector3(centerX + side * (InnerDoorHalf + InnerDoorJambWidth * 0.5f), InnerDoorHeight * 0.5f, 0f),
                new Vector3(InnerDoorJambWidth, InnerDoorHeight, InnerDoorFrameThick));
        k.Box(s.DarkWood, new Vector3(centerX, InnerDoorHeight + 0.08f, 0f),
            new Vector3(InnerDoorClear + 2f * InnerDoorJambWidth, 0.16f, InnerDoorFrameThick));
    }

    // The showy frame of the Boss's office door: stone plinths, thick studded jambs standing proud of the wall, a deep lintel
    // under a wider cornice, and the guild emblem over it on both faces. No leaves yet: they come with the lock.
    static void GrandDoorFrame(FurnitureKit k, float centerX)
    {
        var s = k.S;
        const float Jamb = GrandDoorJambWidth, Proud = GrandDoorFrameThick;
        foreach (float side in new[] { -1f, 1f })
        {
            float x = centerX + side * (GrandDoorHalf + Jamb * 0.5f);
            k.Box(s.Stone, new Vector3(x, 0.2f, 0f), new Vector3(Jamb + 0.1f, 0.4f, Proud + 0.1f));
            k.Box(s.DarkWood, new Vector3(x, 0.4f + (GrandDoorHeight - 0.4f) * 0.5f, 0f), new Vector3(Jamb, GrandDoorHeight - 0.4f, Proud));
            for (float y = 0.8f; y < GrandDoorHeight - 0.1f; y += 0.5f)
                foreach (float face in new[] { -1f, 1f })
                    k.Box(s.Metal, new Vector3(x, y, face * (Proud * 0.5f + 0.01f)), new Vector3(0.07f, 0.07f, 0.03f));
        }
        float span = GrandDoorClear + 2f * Jamb;
        k.Box(s.DarkWood, new Vector3(centerX, GrandDoorHeight + 0.15f, 0f), new Vector3(span, 0.3f, Proud));
        k.Box(s.DarkWood, new Vector3(centerX, GrandDoorHeight + 0.36f, 0f), new Vector3(span + 0.3f, 0.12f, Proud + 0.12f));
        foreach (float yaw in new[] { 0f, 180f })
        {
            // The emblem faces -z in its own frame.
            k.Push(new Vector3(centerX, GrandDoorHeight + 0.85f, (yaw == 0f ? -1f : 1f) * (Thick * 0.5f + 0.03f)), yaw);
            Furniture.HallEmblem(k, 0.6f);
            k.Pop();
        }
    }

    // Jambs and lintel round the 3 m gap. The leaves are pieces of their own (BuildEntranceLeaves).
    static void Doorway(FurnitureKit k)
    {
        var s = k.S;
        foreach (float side in new[] { -1f, 1f })
            k.Box(s.DarkWood, new Vector3(side * (DoorHalf + EntranceJambWidth * 0.5f), 1.5f, 0f), new Vector3(EntranceJambWidth, 3.0f, EntranceFrameThick));
        k.Box(s.DarkWood, new Vector3(0f, 3.15f, 0f), new Vector3(2f * (DoorHalf + EntranceJambWidth), 0.3f, EntranceFrameThick));
        k.Box(s.DarkWood, new Vector3(0f, 3.03f, EntranceFrameThick * 0.5f + 0.012f), new Vector3(2f * DoorHalf, 0.06f, 0.03f)); // what the leaves shut against
    }

    const float LeafPivotOut = 0.38f;  // metres outside the wall's middle: clear of the frame, the sills and the shutters
    const float LeafThick = 0.07f, LeafBottom = 0.03f, LeafTop = 3.06f;
    const float LeafHeel = 0.05f;      // past the hinge, over the jamb's edge, so no light comes in beside it
    public const float LeafColliderHalf = 0.07f;
    const float DoorwayDepth = 0.5f;   // of the collider that fills the shut doorway
    static readonly Transform[] leaves = new Transform[2]; // left (-x), right
    static BoxCollider doorwayCollider;

    // Two leaves of planks, iron bands and a ring on each face, hinged outside the jambs: shut they cover the gap side by side,
    // and swing outwards until they lie along the wall.
    static void BuildEntranceLeaves(Transform root, FurnitureStyle s)
    {
        for (int n = 0; n < 2; n++)
        {
            int side = n == 0 ? -1 : 1;
            var pivot = new GameObject("Hoja de entrada").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(EntranceCenter.x + side * DoorHalf, 0f, EntranceCenter.z - LeafPivotOut);
            if (modelled) GuildBuilding.EntranceLeaf(pivot, side);
            else {
            var k = new FurnitureKit(7400 + n, s);
            const int Planks = 6;
            const float Meeting = 0.004f; // half the slit between the leaves
            float plank = (EntranceLeafWidth + LeafHeel - Meeting) / Planks, tall = LeafTop - LeafBottom;
            for (int i = 0; i < Planks; i++)
                k.Box(s.Wood, new Vector3(-side * ((i + 0.5f) * plank - LeafHeel), LeafBottom + tall * 0.5f, 0f), new Vector3(plank - 0.004f, tall, LeafThick));
            k.Box(s.DarkWood, new Vector3(-side * (EntranceLeafWidth - LeafHeel) * 0.5f, LeafBottom + tall * 0.5f, 0f), new Vector3(EntranceLeafWidth + LeafHeel - 0.012f, tall - 0.004f, LeafThick - 0.02f)); // behind the gaps
            foreach (float face in new[] { -1f, 1f })
            {
                foreach (float y in new[] { 0.5f, 1.45f, 2.4f })
                {
                    k.Box(s.Metal, new Vector3(-side * 0.72f, y, face * (LeafThick * 0.5f + 0.004f)), new Vector3(1.36f, 0.08f, 0.012f));
                    for (int b = 0; b < 5; b++)
                        k.Ball(s.Metal, new Vector3(-side * (0.14f + b * 0.29f), y, face * (LeafThick * 0.5f + 0.01f)), new Vector3(0.035f, 0.035f, 0.02f));
                }
                k.Shape(s.Metal, k.Temp(Ring(0.075f, 0.009f)), new Vector3(-side * 1.3f, 1.14f, face * (LeafThick * 0.5f + 0.012f)));
                k.Ball(s.Metal, new Vector3(-side * 1.3f, 1.215f, face * (LeafThick * 0.5f + 0.008f)), new Vector3(0.05f, 0.05f, 0.03f));
            }
            foreach (float y in new[] { 0.5f, 2.4f }) // hinges
                k.Rod(s.Metal, new Vector3(0f, y - 0.09f, 0f), new Vector3(0f, y + 0.09f, 0f), 0.045f);
            k.Build("Hoja").transform.SetParent(pivot, false);
            }
            var box = pivot.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(-side * EntranceLeafWidth * 0.5f, 1.5f, 0f);
            box.size = new Vector3(EntranceLeafWidth, 3f, 2f * LeafColliderHalf);
            CrowdMember.Passable.Add(box); // who may pass, and when, is GuildBootstrap.HallDoor's
            leaves[n] = pivot;
        }
        doorwayCollider = root.gameObject.AddComponent<BoxCollider>();
        doorwayCollider.center = new Vector3(EntranceCenter.x, 1.5f, EntranceCenter.z - 0.15f);
        doorwayCollider.size = new Vector3(2f * DoorHalf, 3f, DoorwayDepth);
        doorwayCollider.enabled = false;
        CrowdMember.Passable.Add(doorwayCollider);
        SetDoorAngle(180f, false);
    }

    // 0 shut, 180 folded against the wall outside.
    public static void SetDoorAngle(float degrees, bool blocked)
    {
        for (int n = 0; n < 2; n++)
            if (leaves[n]) leaves[n].localRotation = Quaternion.Euler(0f, (n == 0 ? 1f : -1f) * degrees, 0f);
        if (doorwayCollider) doorwayCollider.enabled = blocked;
    }

    // Whether a body overlaps the left (-1) or right (1) leaf at that angle: how far ahead of its opening swing it is
    // (negative: behind it), and the push along the swing that frees it.
    public static bool TouchesLeaf(int side, float degrees, Vector3 at, float radius, out float ahead, out Vector3 away)
    {
        float a = degrees * Mathf.Deg2Rad;
        var along = new Vector2(-side * Mathf.Cos(a), -Mathf.Sin(a));  // from the hinge to the free edge
        var swing = new Vector2(side * Mathf.Sin(a), -Mathf.Cos(a));   // where an opening leaf goes
        var p = new Vector2(at.x - EntranceCenter.x - side * DoorHalf, at.z - EntranceCenter.z + LeafPivotOut);
        float t = Mathf.Clamp(Vector2.Dot(p, along), 0f, EntranceLeafWidth);
        float d = (p - along * t).magnitude;
        ahead = Vector2.Dot(p, swing);
        away = Vector3.zero;
        if (d >= radius) return false;
        away = new Vector3(swing.x, 0f, swing.y) * (radius - ahead);
        return true;
    }

    static void RoomGables(FurnitureKit k, Room room)
    {
        var s = k.S;
        var r = room.Rect;
        float wallTop = WallTopOf(room.Kind), ridgeY = RidgeYOf(room.Kind);
        bool alongX = r.Width >= r.Depth;
        float halfSpan = (alongX ? r.Depth : r.Width) * 0.5f;
        float slope = (ridgeY - wallTop) / halfSpan;

        foreach (int end in new[] { -1, 1 })
        {
            Vector3 center = alongX
                ? new Vector3(end < 0 ? r.XMin : r.XMax, 0f, (r.ZMin + r.ZMax) * 0.5f)
                : new Vector3((r.XMin + r.XMax) * 0.5f, 0f, end < 0 ? r.ZMin : r.ZMax);
            float yaw = alongX ? (end < 0 ? -90f : 90f) : (end < 0 ? 180f : 0f);
            k.Push(center, yaw);
            k.Shape(s.Plaster, k.Temp(Extrude(new[] { new Vector2(-halfSpan - HalfThick, wallTop), new Vector2(halfSpan + HalfThick, wallTop), new Vector2(0f, ridgeY) }, (Thick - 0.06f) * 0.5f)), Vector3.zero);
            k.Box(s.DarkWood, new Vector3(0f, (wallTop + ridgeY) * 0.5f, 0f), new Vector3(0.2f, ridgeY - wallTop, Thick + 0.04f));
            foreach (float frac in new[] { -0.55f, 0.55f })
            {
                float sx = frac * halfSpan;
                float top = ridgeY - slope * Mathf.Abs(sx) - 0.04f;
                if (top > wallTop + 0.25f)
                    k.Box(s.DarkWood, new Vector3(sx, (wallTop + top) * 0.5f, 0f), new Vector3(0.16f, top - wallTop, Thick + 0.04f));
            }
            float collar = wallTop + (ridgeY - wallTop) * 0.55f;
            float collarHalf = (ridgeY - collar) / slope;
            if (collarHalf > 0.4f)
                k.Box(s.DarkWood, new Vector3(0f, collar, 0f), new Vector3(2f * collarHalf - 0.16f, 0.16f, Thick + 0.04f));
            k.Pop();
        }
    }

    // Front gable over Reception's south entrance carrying the guild emblem.
    static (float halfWidth, float peakY) EntranceGable => modelled ? (2.6f, 8.6f) : (2.0f, 6.1f);

    static void SouthEntranceGable(FurnitureKit k, Vector3 entPos, float wallTop)
    {
        var s = k.S;
        var (HalfW, PeakY) = EntranceGable;
        k.Push(new Vector3(entPos.x, 0f, entPos.z), 180f);
        k.Shape(s.Plaster, k.Temp(Extrude(new[] { new Vector2(-HalfW, wallTop), new Vector2(HalfW, wallTop), new Vector2(0f, PeakY) }, (Thick - 0.06f) * 0.5f)), Vector3.zero);
        k.Box(s.DarkWood, new Vector3(0f, (wallTop + PeakY) * 0.5f, 0f), new Vector3(0.18f, PeakY - wallTop, Thick + 0.04f));
        k.Box(s.DarkWood, new Vector3(0f, wallTop + 0.08f, 0f), new Vector3(2f * HalfW, 0.16f, Thick + 0.04f));
        if (modelled)
        {
            const float Collar = 2.45f;
            k.Box(s.DarkWood, new Vector3(0f, wallTop + Collar, 0f), new Vector3(2f * HalfW * (1f - Collar / (PeakY - wallTop)), 0.16f, Thick + 0.05f));
        }
        k.Push(new Vector3(0f, wallTop + (modelled ? 1.25f : 0.7f), Thick * 0.5f + 0.03f), 180f);
        Furniture.HallEmblem(k, modelled ? 1.15f : 0.84f); // between the rafters
        k.Pop();
        k.Pop();
    }

    // Tie beams across Reception every ~2.5 m along its longer side; chandeliers hang from them.
    static void Trusses(FurnitureKit k, Room reception)
    {
        var s = k.S;
        var r = reception.Rect;
        float ridgeY = RidgeYOf(reception.Kind);
        float halfZ = r.Depth * 0.5f, slope = (ridgeY - ReceptionWallTop) / halfZ;
        float innerSpanZ = r.Depth - Thick;
        for (float x = r.XMin + 2.25f; x <= r.XMax - 2.24f; x += 2.5f)
        {
            k.Box(s.DarkWood, new Vector3(x, ReceptionTrussY, (r.ZMin + r.ZMax) * 0.5f), new Vector3(0.26f, 0.3f, innerSpanZ));
            k.Box(s.DarkWood, new Vector3(x, (ReceptionTrussY + 0.15f + ridgeY - 0.3f) * 0.5f, (r.ZMin + r.ZMax) * 0.5f), new Vector3(0.22f, ridgeY - 0.45f - ReceptionTrussY, 0.22f));
            foreach (float side in new[] { -1f, 1f })
                k.Beam(s.DarkWood,
                    new Vector3(x, ReceptionTrussY + 0.4f, (r.ZMin + r.ZMax) * 0.5f + side * 0.12f),
                    new Vector3(x, ridgeY - slope * 2.2f - 0.2f, (r.ZMin + r.ZMax) * 0.5f + side * 2.2f),
                    0.16f, 0.16f);
        }
    }

    static bool TouchesOnSide(Room room, WallSide side, float minNeighbourWallTop)
    {
        var r = room.Rect;
        foreach (var other in CurrentPlan.Rooms)
        {
            if (other.Id == room.Id || WallTopOf(other.Kind) < minNeighbourWallTop) continue;
            var o = other.Rect;
            switch (side)
            {
                case WallSide.West:  if (o.XMax == r.XMin && o.ZMax > r.ZMin && o.ZMin < r.ZMax) return true; break;
                case WallSide.East:  if (o.XMin == r.XMax && o.ZMax > r.ZMin && o.ZMin < r.ZMax) return true; break;
                case WallSide.South: if (o.ZMax == r.ZMin && o.XMax > r.XMin && o.XMin < r.XMax) return true; break;
                case WallSide.North: if (o.ZMin == r.ZMax && o.XMax > r.XMin && o.XMin < r.XMax) return true; break;
            }
        }
        return false;
    }

    // One pitched shingle roof per room under Tejado, ridge along the longer side, trimming overhangs where meeting a neighbour's wall.
    static void RoomRoof(FurnitureKit k, Room room, Vector3 entPos)
    {
        var s = k.S;
        var r = room.Rect;
        float wallTop = WallTopOf(room.Kind), ridgeY = RidgeOf(room);
        bool alongX = r.Width >= r.Depth;
        float halfAlong = (alongX ? r.Width : r.Depth) * 0.5f;
        float halfAcross = (alongX ? r.Depth : r.Width) * 0.5f;
        float slope = (ridgeY - wallTop) / halfAcross;
        float angle = Mathf.Atan(slope) * Mathf.Rad2Deg;

        float negEndOver = TouchesOnSide(room, alongX ? WallSide.West : WallSide.South, wallTop - 0.01f) ? 0.05f : RoofOverhang;
        float posEndOver = TouchesOnSide(room, alongX ? WallSide.East : WallSide.North, wallTop - 0.01f) ? 0.05f : RoofOverhang;
        if (modelled) // the ends that meet another room stop on its wall: any further and the boards show inside
        {
            if (room.Kind == RoomKind.Reception) posEndOver = GuildBuilding.GableHalf;
            else if (room.Kind != RoomKind.Storage) negEndOver = 0.05f;
        }
        float negSlopeOver = TouchesOnSide(room, alongX ? WallSide.North : WallSide.West, wallTop - 0.5f) ? 0f : RoofOverhang; // yaw 90 turns local -x to world +z
        float posSlopeOver = TouchesOnSide(room, alongX ? WallSide.South : WallSide.East, wallTop - 0.5f) ? 0f : RoofOverhang;

        float alongLen = 2f * halfAlong + negEndOver + posEndOver;
        float alongShift = (posEndOver - negEndOver) * 0.5f;
        Vector3 roomCenter = new Vector3((r.XMin + r.XMax) * 0.5f, 0f, (r.ZMin + r.ZMax) * 0.5f);

        k.Push(roomCenter, alongX ? 90f : 0f);
        foreach (float side in new[] { -1f, 1f })
        {
            float over = side < 0 ? negSlopeOver : posSlopeOver;
            float run = halfAcross + over;
            float len = run * Mathf.Sqrt(1f + slope * slope);
            var normal = new Vector3(side * slope, 1f, 0f).normalized;
            var mid = new Vector3(side * run * 0.5f, ridgeY - slope * run * 0.5f, alongShift);
            var tilt = new Vector3(0f, 0f, -side * angle);

            if (!modelled) k.Box(s.Roof, mid + normal * 0.07f, new Vector3(len, 0.14f, alongLen), tilt);
            else // over the modelled boards, open where they are
                foreach (var part in Cut(Rect.MinMaxRect(alongShift - alongLen * 0.5f, 0f, alongShift + alongLen * 0.5f, run), room.Kind == RoomKind.Reception ? GuildBuilding.RoofHoles(side > 0f) : null))
                    k.Box(s.Roof, new Vector3(side * part.center.y, ridgeY - slope * part.center.y, part.center.x) + normal * 0.12f, new Vector3(part.height * len / run, 0.14f, part.width), tilt);
            if (!modelled) k.Box(s.Planks, mid - normal * 0.005f, new Vector3(len, 0.01f, alongLen - 0.02f), tilt);
            for (float z = -halfAlong; z <= halfAlong + 0.01f && !modelled; z += 1f)
                k.Box(s.DarkWood, new Vector3(mid.x, mid.y, z) - normal * 0.09f, new Vector3(len - 0.2f, 0.16f, 0.09f), tilt);
            if (negEndOver > 0.1f)
                k.Box(s.DarkWood, mid + normal * 0.07f + new Vector3(0f, 0f, -alongLen * 0.5f), new Vector3(len, 0.22f, 0.06f), tilt);
            if (posEndOver > 0.3f)
                k.Box(s.DarkWood, mid + normal * 0.07f + new Vector3(0f, 0f, alongLen * 0.5f), new Vector3(len, 0.22f, 0.06f), tilt);
        }
        if (!modelled) k.Box(s.DarkWood, new Vector3(0f, ridgeY - 0.18f, alongShift), new Vector3(0.22f, 0.26f, alongLen - 0.1f));
        float capFrom = alongShift - alongLen * 0.5f - 0.03f, capTo = -capFrom + 2f * alongShift;
        const float LanternHalf = 0.8f;
        foreach (var (a, b) in modelled && room.Kind == RoomKind.Reception ? new[] { (capFrom, -LanternHalf), (LanternHalf, capTo) } : new[] { (capFrom, capTo) })
            k.Box(s.Roof, new Vector3(0f, ridgeY + 0.17f, (a + b) * 0.5f), new Vector3(0.42f, 0.12f, b - a));
        k.Pop();

        if (room.Kind == RoomKind.Reception)
        {
            // Small gable roof over the south entrance matching the front gable triangle.
            var (halfW, peakY) = EntranceGable;
            GableRoof(k, entPos, halfW + 0.35f, peakY, (peakY - wallTop) / halfW, wallTop, slope, 0.45f, modelled ? 5.4f : 2.6f);
            if (modelled) GuildBuilding.RoofTops(k, roomCenter, ridgeY);
        }
    }

    // A little roof that runs back into the main one from a gable or a dormer: `at` is on the wall it covers, where the main roof stands at mainY.
    internal static void GableRoof(FurnitureKit k, Vector3 at, float run, float peakY, float gSlope, float mainY, float mainSlope, float eave, float longest)
    {
        var s = k.S;
        float roofThick = modelled ? 0.19f : 0.14f; // of the main roof's slab, boards included
        int strips = modelled ? 24 : 8; // cut in strips along its slope, each only as deep as it stands over the main roof: none shows inside
        float gAngle = Mathf.Atan(gSlope) * Mathf.Rad2Deg, gLen = run * Mathf.Sqrt(1f + gSlope * gSlope);
        k.Push(new Vector3(at.x, 0f, at.z - eave), 0f);
        foreach (float side in new[] { -1f, 1f })
        {
            var n = new Vector3(side * gSlope, 1f, 0f).normalized;
            var mid = new Vector3(side * run * 0.5f, peakY - gSlope * run * 0.5f, 0f);
            var tilt = new Vector3(0f, 0f, -side * gAngle);
            for (int i = 0; i < strips; i++)
            {
                float x = run * (i + 0.5f) / strips, y = peakY - gSlope * x;
                float depth = Mathf.Clamp(eave + (y - mainY - roofThick) / mainSlope, eave - HalfThick, longest);
                k.Box(s.Roof, new Vector3(side * x, y, depth * 0.5f) + n * 0.06f, new Vector3(gLen / strips + 0.01f, 0.12f, depth), tilt);
            }
            k.Box(s.DarkWood, mid + n * 0.06f, new Vector3(gLen, 0.2f, 0.05f), tilt);
        }
        float ridge = Mathf.Min(longest, eave + (peakY + 0.15f - mainY) / mainSlope);
        k.Box(s.Roof, new Vector3(0f, peakY + 0.15f, ridge * 0.5f), new Vector3(0.36f, 0.1f, ridge + 0.06f));
        k.Pop();
    }

    // A rectangle less its holes, in rectangles.
    static List<Rect> Cut(Rect whole, IEnumerable<Rect> holes)
    {
        var parts = new List<Rect> { whole };
        if (holes == null) return parts;
        foreach (var h in holes)
        {
            var next = new List<Rect>();
            foreach (var p in parts)
            {
                if (!p.Overlaps(h)) { next.Add(p); continue; }
                float y0 = Mathf.Max(p.yMin, h.yMin), y1 = Mathf.Min(p.yMax, h.yMax);
                if (y0 > p.yMin) next.Add(Rect.MinMaxRect(p.xMin, p.yMin, p.xMax, y0));
                if (y1 < p.yMax) next.Add(Rect.MinMaxRect(p.xMin, y1, p.xMax, p.yMax));
                if (h.xMin > p.xMin) next.Add(Rect.MinMaxRect(p.xMin, y0, h.xMin, y1));
                if (h.xMax < p.xMax) next.Add(Rect.MinMaxRect(h.xMax, y0, p.xMax, y1));
            }
            parts = next;
        }
        return parts;
    }

    const float BannerDoorClearance = 1.2f; // from the middle of a door: half the door, its frame and half a banner

    // A banner on Reception's north wall, moved aside if it would hang over a doorway.
    static float ClearOfNorthDoors(float x)
    {
        int wall = CurrentPlan.Reception.Rect.ZMax;
        foreach (var d in CurrentPlan.Doors)
        {
            if (!d.Edge.IsHorizontal || d.Edge.ZMin != wall) continue;
            float dx = x - DoorCenter(d, 0f).x;
            if (Mathf.Abs(dx) < BannerDoorClearance) x += (dx < 0f ? -1f : 1f) * (BannerDoorClearance - Mathf.Abs(dx));
        }
        return x;
    }

    static void Attach(GameObject child, GameObject root) => child.transform.SetParent(root.transform, false);

    // Floor colliders (one per room) and one BoxCollider per solid wall run, with gaps at every door.
    static void Colliders(GameObject root, List<(CellEdge edge, float top, bool hasDoor, bool isEntrance, float doorMid, List<(float offset, bool small)> windows, float yaw)> walls)
    {
        var go = new GameObject("Colisiones");
        go.transform.SetParent(root.transform, false);
        void Box(Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }
        foreach (var room in CurrentPlan.Rooms)
        {
            var r = room.Rect;
            Box(new Vector3((r.XMin + r.XMax) * 0.5f, -0.5f, (r.ZMin + r.ZMax) * 0.5f), new Vector3(r.Width, 1f, r.Depth));
        }

        foreach (var w in walls)
        {
            float halfLen = w.edge.Length * 0.5f;
            var runs = new List<(float a, float b)>();
            if (w.hasDoor)
            {
                float dHalf = w.isEntrance ? DoorHalf : IsGrandDoorWall(w.edge) ? GrandDoorHalf : InnerDoorHalf;
                runs.Add((-halfLen - HalfThick, w.doorMid - dHalf));
                runs.Add((w.doorMid + dHalf, halfLen + HalfThick));
            }
            else
            {
                runs.Add((-halfLen - HalfThick, halfLen + HalfThick));
            }
            float cx = (w.edge.XMin + w.edge.XMax) * 0.5f, cz = (w.edge.ZMin + w.edge.ZMax) * 0.5f;
            foreach (var (a, b) in runs)
            {
                float len = b - a;
                if (len <= 0.01f) continue;
                float mid = (a + b) * 0.5f;
                if (w.edge.IsHorizontal)
                    Box(new Vector3(cx + mid, w.top * 0.5f, cz), new Vector3(len, w.top, Thick));
                else
                    Box(new Vector3(cx, w.top * 0.5f, cz + mid), new Vector3(Thick, w.top, len));
            }
        }
    }

    // A low stone dais with glowing rings, a six-pointed star and runes, four pylons with floating crystals and a cyan light.
    static void SummoningCircle(FurnitureKit k)
    {
        var s = k.S;
        var c = Circle;
        float sc = CircleScale;
        var glow = Furniture.Glow(new Color(0.35f, 0.85f, 1f), 2.2f);
        var faint = Furniture.Glow(new Color(0.3f, 0.7f, 1f), 1.2f);
        k.Shape(s.Stone, k.Temp(Lathe(new[] { new Vector2(CircleDaisRadius * sc, 0f), new Vector2(CircleDaisRadius * sc, 0.04f), new Vector2((CircleDaisRadius - 0.1f) * sc, 0.08f) }, 40)), c);
        k.Shape(Furniture.Plain(new Color(0.12f, 0.15f, 0.22f), 0, 0.6f), k.Temp(Lathe(new[] { new Vector2(1.7f * sc, 0.07f), new Vector2(1.7f * sc, 0.082f) }, 40)), c);
        k.Shape(glow, k.Temp(Ring(1.62f * sc, 0.03f, 48)), c + Vector3.up * 0.085f, new Vector3(90, 0, 0));
        k.Shape(glow, k.Temp(Ring(1.3f * sc, 0.02f, 40)), c + Vector3.up * 0.085f, new Vector3(90, 0, 0));
        for (int t = 0; t < 2; t++)
            for (int i = 0; i < 3; i++)
            {
                float a1 = (90 + 120 * i + 60 * t) * Mathf.Deg2Rad, a2 = a1 + 120 * Mathf.Deg2Rad;
                k.Beam(glow, c + new Vector3(Mathf.Cos(a1) * 1.3f * sc, 0.086f, Mathf.Sin(a1) * 1.3f * sc),
                    c + new Vector3(Mathf.Cos(a2) * 1.3f * sc, 0.086f, Mathf.Sin(a2) * 1.3f * sc), 0.035f, 0.006f);
            }
        for (int i = 0; i < 18; i++)
        {
            float a = i * 20 * Mathf.Deg2Rad;
            k.Box(faint, c + new Vector3(Mathf.Cos(a) * 1.46f * sc, 0.086f, Mathf.Sin(a) * 1.46f * sc),
                new Vector3(0.08f * sc, 0.006f, 0.025f), new Vector3(0, -i * 20 + k.Range(-40f, 40f), 0));
        }
        k.Shape(glow, k.Temp(Lathe(new[] { new Vector2(0.18f * sc, 0.08f), new Vector2(0.18f * sc, 0.088f) }, 20)), c);
        for (int i = 0; i < 4; i++)
        {
            float a = (45 + 90 * i) * Mathf.Deg2Rad;
            var p = c + new Vector3(Mathf.Cos(a) * CirclePylonOrbit * sc, 0, Mathf.Sin(a) * CirclePylonOrbit * sc);
            k.Shape(s.Stone, k.Temp(Lathe(new[] { new Vector2(CirclePylonRadius, 0), new Vector2(0.12f, 0.1f), new Vector2(0.09f, 0.52f), new Vector2(0.13f, 0.58f), new Vector2(0.11f, 0.62f) }, 8, true)), p);
            k.Shape(glow, k.Temp(Lathe(new[] { new Vector2(0, 0), new Vector2(0.065f, 0.11f), new Vector2(0, 0.28f) }, 6, true)), p + Vector3.up * 0.74f, new Vector3(0, 15 * i, 0));
        }
        k.Light(c + Vector3.up * 1.2f, new Color(0.4f, 0.8f, 1f), 6.5f, 2f);
    }

    static void PlaceStartingFurniture(GameObject root, int seed, FurnitureStyle style, List<Rect> taken, Vector3 entPos, int openContracts, bool hasUnreadMail, (CellEdge edge, List<(float offset, bool small)> windows) entranceWall)
    {
        int n = 0;
        GameObject Put(FurnitureType type, float x, float z, float yaw, bool mounted = false, int notices = -1, float width = 0f)
        {
            var piece = Furniture.Create(type, Hash(seed, n++), style, mounted, notices, width);
            bool floor = Furniture.TakesFloor(type) && !mounted;
            if (floor) Furniture.AddCollider(piece);
            piece.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
            piece.transform.SetParent(root.transform, true);
            if (floor) taken.Add(Furniture.Footprint(piece));
            return piece;
        }
        // The guild starts bare (author, 2026-12-07): decoration, chandeliers and the hearth are bought in build mode. What
        // works (counter, display, board, mailbox, crystal, Boss desk and chair, bed) and the wall torches stay. A piece taken
        // out still takes its seed, so the ones left keep their look in old games.
        void Removed(int pieces = 1) => n += pieces;
        void InnerTorch(float x, float z, float yaw) // the modelled building brings its lamps
        {
            if (modelled) Removed();
            else Put(FurnitureType.Torch, x, z, yaw, true);
        }

        // Reception
        HasCounterPlaced = false;
        HasCrystalPlaced = false;
        HasBossChairPlaced = false;
        HallBoard = null;
        BossSeat = null;
        CounterYaw = 0f;
        if (!StartEmpty)
        {
            Removed(); // the counter: the player's own piece
            Put(FurnitureType.Pedestal, Display.x, Display.z, displayYaw);
            Removed(); // hearth
            MissionBoardSeed = Hash(seed, n++);
            var board = CreateHallBoard(style, openContracts);
            board.transform.SetParent(root.transform, true);
            taken.Add(Furniture.Footprint(board));
            HallBoard = board;
        }
        else
        {
            Removed(); // hearth
            MissionBoardSeed = Hash(seed, n++);
        }

        Removed(8); // weapon rack, three banners, two chandeliers, two rugs
        InnerTorch(receptionInner.xMin, receptionInner.center.y, -90f);
        InnerTorch(receptionInner.xMax, receptionInner.center.y, 90f);
        InnerTorch(entPos.x - 2.0f, receptionInner.yMin, 180f);
        InnerTorch(entPos.x + 2.0f, receptionInner.yMin, 180f);
        // Outside torches flanking the main entrance, outside the open door leaves (or on the jamb faces if that lands on a window).
        float wallTorchOffset = DoorHalf + EntranceJambWidth + EntranceLeafWidth + EntranceTorchLeafClearance;
        float wallMinX = entranceWall.edge.XMin + PierWoodHalf + 0.1f;
        float wallMaxX = entranceWall.edge.XMax - PierWoodHalf - 0.1f;
        float wallMidX = (entranceWall.edge.XMin + entranceWall.edge.XMax) * 0.5f;
        foreach (float side in new[] { -1f, 1f })
        {
            float tx = entPos.x + side * wallTorchOffset;
            bool onWall = tx >= wallMinX && tx <= wallMaxX;
            // On a window: past its outer edge instead (the jamb is under the open leaf too).
            if (onWall && entranceWall.windows != null)
                foreach (var (offset, small) in entranceWall.windows)
                {
                    float wx = wallMidX + offset;
                    float clearHalf = (small ? SmallWin : Win + 0.64f) + 0.08f;
                    if (Mathf.Abs(tx - wx) <= clearHalf) tx = wx + side * (clearHalf + EntranceTorchLeafClearance);
                }
            if (tx >= wallMinX && tx <= wallMaxX) // no room on this side: no torch rather than one through a leaf or a window
                Put(FurnitureType.Torch, tx, entPos.z - (modelled ? OuterWoodFace : WallWoodThick * 0.5f), 0f, true);
        }
        Removed(); // barrel
        MailboxSeed = Hash(seed, n++);
        var mailbox = CreateHallMailbox(style, hasUnreadMail);
        mailbox.transform.SetParent(root.transform, true);
        taken.Add(Furniture.Footprint(mailbox));
        HallMailbox = mailbox;

        // ClassRoom
        if (modelled) { n++; HasCrystalPlaced = true; }
        else if (!StartEmpty)
        {
            var crystal = Furniture.CreateClassCrystal(Hash(seed, n++), style);
            Furniture.AddCollider(crystal);
            crystal.transform.SetPositionAndRotation(CrystalSpot, Quaternion.Euler(0f, -90f, 0f));
            crystal.transform.SetParent(root.transform, true);
            taken.Add(Furniture.Footprint(crystal));
            HasCrystalPlaced = true;
        }
        else n++;
        var classRoom = CurrentPlan.Rooms.FirstOrDefault(r => r.Kind == RoomKind.ClassRoom);
        if (classRoom != null)
        {
            var cInner = InnerRect(classRoom.Rect);
            Removed(); // banner
            InnerTorch(cInner.xMax, cInner.yMin + 1.0f, 90f);
            InnerTorch(cInner.xMin, cInner.yMin + 0.7f, -90f);
        }

        // BossOffice: wall torches always; desk and chair start empty when StartEmpty is true.
        BossChairSpot = Vector3.zero;
        var office = CurrentPlan.Rooms.FirstOrDefault(r => r.Kind == RoomKind.BossOffice);
        if (office != null)
        {
            var oInner = InnerRect(office.Rect);
            if (!StartEmpty)
            {
                float deskX = oInner.xMax - 2.3f, deskZ = oInner.center.y;
                Put(FurnitureType.BossDesk, deskX, deskZ, 90f);
                var bossChair = Put(FurnitureType.BossChair, deskX + 0.95f, deskZ, 90f); // facing the desk
                BossChairSpot = bossChair.transform.position;
                BossSeat = bossChair.GetComponentInChildren<Seat>();
                HasBossChairPlaced = BossSeat != null;
            }
            Removed(4); // the visitor chairs' seed, two bookcases, the rug
            InnerTorch(oInner.xMax - 1.55f, oInner.yMin, 180f);
            InnerTorch(oInner.xMax - 1.55f, oInner.yMax, 0f);
            Removed(3); // two banners, chandelier
        }

        // BossQuarters: bed and wall torch
        var quarters = CurrentPlan.Rooms.FirstOrDefault(r => r.Kind == RoomKind.BossQuarters);
        if (quarters != null)
        {
            var qInner = InnerRect(quarters.Rect);
            if (!StartEmpty) Put(FurnitureType.Bed, qInner.xMax - 0.85f, qInner.yMax - 1.15f, 0f);
            Removed(2); // crate, rug
            Put(FurnitureType.Torch, qInner.xMin, qInner.center.y, -90f, true);
            Removed(2); // banner, chandelier
        }

        // Storage: wall torch
        var storage = CurrentPlan.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Storage);
        StorageSpot = Display; // no storage room: the pedestal stays the way in
        if (storage != null)
        {
            var sInner = InnerRect(storage.Rect);
            StorageSpot = new Vector3(sInner.center.x, 0f, sInner.center.y);
            Removed(4); // two bookcases, crate, barrel
            InnerTorch(sInner.xMin + 0.7f, sInner.yMin, 180f);
        }
    }

    public static int MissionBoardSeed { get; private set; }
    public static GameObject HallBoard { get; private set; }
    public static int MailboxSeed { get; private set; }
    public static GameObject HallMailbox { get; private set; }

    static GameObject CreateHallBoard(FurnitureStyle style, int openContracts)
    {
        var board = Furniture.Create(FurnitureType.MissionBoard, MissionBoardSeed, style, true, openContracts, MissionBoardWidth);
        board.name = "Tablón de misiones del gremio";
        Furniture.AddCollider(board);
        board.transform.SetPositionAndRotation(MissionBoardSpot, Quaternion.Euler(0f, MissionBoardYaw, 0f));
        return board;
    }

    public static void RefreshHallBoard(GameObject hallRoot, FurnitureStyle style, int openContracts)
    {
        if (!hallRoot) return;
        if (HallBoard) Object.Destroy(HallBoard);
        HallBoard = CreateHallBoard(style, openContracts);
        HallBoard.transform.SetParent(hallRoot.transform, true);
        HallLook.Paint(HallBoard);
    }

    static GameObject CreateHallMailbox(FurnitureStyle style, bool hasUnreadMail)
    {
        var mailbox = Furniture.Create(FurnitureType.Mailbox, MailboxSeed, style, notices: hasUnreadMail ? 1 : 0);
        mailbox.name = "Buzón del gremio";
        Furniture.AddCollider(mailbox);
        mailbox.transform.SetPositionAndRotation(MailboxSpot, Quaternion.Euler(0f, MailboxYaw, 0f));
        return mailbox;
    }

    public static void RefreshHallMailbox(GameObject hallRoot, FurnitureStyle style, bool hasUnreadMail)
    {
        if (!hallRoot) return;
        if (HallMailbox)
        {
            Furniture.SetMailboxFlag(HallMailbox, hasUnreadMail);
            return;
        }
        HallMailbox = CreateHallMailbox(style, hasUnreadMail);
        HallMailbox.transform.SetParent(hallRoot.transform, true);
        HallLook.Paint(HallMailbox);
    }
}

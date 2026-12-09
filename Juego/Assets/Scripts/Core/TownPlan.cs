using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum District { Noble, Middle, Outer }

    // 2D horizontal point in metres: X east, Z north, origin at the guild centre.
    public readonly struct Point2 : IEquatable<Point2>
    {
        public readonly double X, Z;

        public Point2(double x, double z)
        {
            X = x;
            Z = z;
        }

        public double LengthSquared => X * X + Z * Z;
        public double Length => Math.Sqrt(LengthSquared);

        public double DistanceTo(Point2 other)
        {
            double dx = X - other.X, dz = Z - other.Z;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        public Point2 Normalized()
        {
            double len = Length;
            return len > 1e-12 ? new Point2(X / len, Z / len) : new Point2(1.0, 0.0);
        }

        public static Point2 operator +(Point2 a, Point2 b) => new Point2(a.X + b.X, a.Z + b.Z);
        public static Point2 operator -(Point2 a, Point2 b) => new Point2(a.X - b.X, a.Z - b.Z);
        public static Point2 operator *(Point2 a, double s) => new Point2(a.X * s, a.Z * s);
        public static Point2 operator *(double s, Point2 a) => new Point2(a.X * s, a.Z * s);

        public bool Equals(Point2 other) => X.Equals(other.X) && Z.Equals(other.Z);
        public override bool Equals(object obj) => obj is Point2 other && Equals(other);

        public override int GetHashCode()
        {
            unchecked { return (X.GetHashCode() * 397) ^ Z.GetHashCode(); }
        }

        public static bool operator ==(Point2 a, Point2 b) => a.Equals(b);
        public static bool operator !=(Point2 a, Point2 b) => !a.Equals(b);

        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2})", X, Z);
    }

    public readonly struct Avenue
    {
        public readonly double AngleDegrees;
        public readonly double Width;
        public readonly bool IsMain;

        public Avenue(double angleDegrees, double width, bool isMain)
        {
            AngleDegrees = angleDegrees;
            Width = width;
            IsMain = isMain;
        }
    }

    public static class TownTuning
    {
        public const double PlazaRadius = 46.0;
        public const double FirstBandGap = 5.0; // 3 before task 68: a 36 m straight plot front sags 3.4 m into the plaza
        public const double RowDepth = 20.0;
        public const double BackGap = 0.9; // wide enough that the straight backs of wide plots do not cross the other row; strip left between the two rows of a band (a hedge or fence line)
        public const int RowsPerBand = 2;
        public const double RingStreetWidth = 8.0;
        public const int MaxBands = 4;

        public const double PlotArc = 19.0;
        public const double BlockArc = 78.0;
        public const double AlleyWidth = 4.0;

        public const double MainAvenueWidthMin = 13.0;
        public const double MainAvenueWidthMax = 17.0;
        public const double AvenueWidthMin = 7.0;
        public const double AvenueWidthMax = 10.0;
        public const int AvenueCountMin = 4;
        public const int AvenueCountMax = 7;
        public const double MainAvenueAngle = 270.0; // due south, towards the town gate (CCW from +X)
        public const double AvenueJitter = 12.0;
        public const double MinAvenueSeparationDegrees = 35.0;
        public const double AvenueEndPadding = 0.5;

        public const double Wobble3AmplitudeMax = 0.045;
        public const int Wobble3Lobes = 3;
        public const double Wobble5AmplitudeMax = 0.03;
        public const int Wobble5Lobes = 5;
        // Minimum clearance kept between Band 0's warped inner edge and PlazaRadius when wobble troughs align.
        public const double Band0PlazaClearance = 0.5;

        public const double CampHalfAngle = 32.0;
        public const int CampFromBand = 3;
        public const double CampTentSpacing = 6.0;
        public const double CampTentEdgeMargin = 3.0;

        public const double NoblePriceFactor = 5.0;
        public const double MiddlePriceFactor = 3.0;
        public const double OuterPriceFactor = 1.0;
        public const double BusinessNoblePriceFactor = 8.0;
        public const double BusinessMiddlePriceFactor = 5.0;
        public const double BusinessOuterPriceFactor = 3.0;

        public const int OpenBandsAtStart = 3;
        public const int OpenNextBandWhenFreeBelow = 10;
        public const double WallMargin = 8.0;

        public const double PlotFrontOffset = 1.0;
        public const double RingStepMetres = 6.0;
        public const double BackOverlapMinShare = 1.0 / 3.0;
        public const int MaxMergedPlots = 4;

        // Door sides (author, 2026-12-07): a building may face any side of its plot with open ground beyond it.
        public const double DoorMinOpening = 2.0; // metres; a 4 m alley counts, the 0.9 m hedge strip between rows does not
        public const double DoorProbeStep = 0.5, DoorProbeMax = 20.0;

        public const double MinPlotFrontWidth = 18.0;
        public const double MaxPlotFrontWidth = 36.0;
        public const double MinBlockArc = 10.0;

        public const double SiteDistance = 34.0;
        public const double SiteOffsetStep = 13.0;
        public const double SiteHalfSize = 5.5;
        public const double SiteRimClearance = 2.0;
        public const double SiteEastFacingDegrees = 0.0;
        public const double SiteNorthFacingDegrees = 90.0;
        public const double SiteWestFacingDegrees = 180.0;

        public static double BandDepth => RowsPerBand * RowDepth;
        public static double BandStride => BandDepth + RingStreetWidth;
        public static double FirstBandBaseRadius => PlazaRadius + FirstBandGap;
        public static double OpenTownBaseRadius =>
            FirstBandBaseRadius + (OpenBandsAtStart - 1) * BandStride + BandDepth + RingStreetWidth + WallMargin;
        public static double WallBaseRadius =>
            FirstBandBaseRadius + (MaxBands - 1) * BandStride + BandDepth + RingStreetWidth + WallMargin;

        public static District DistrictOfBand(int band) =>
            band == 0 ? District.Noble : band == 1 ? District.Middle : District.Outer;

        public static double PriceFactor(District district) => PriceFactor(district, false);

        public static double PriceFactor(District district, bool business)
        {
            switch (district)
            {
                case District.Noble: return business ? BusinessNoblePriceFactor : NoblePriceFactor;
                case District.Middle: return business ? BusinessMiddlePriceFactor : MiddlePriceFactor;
                default: return business ? BusinessOuterPriceFactor : OuterPriceFactor;
            }
        }
    }

    public sealed class TownPlot
    {
        readonly Point2[] corners;
        readonly List<int> neighbours = new List<int>();

        public int Id { get; internal set; }
        public int Band { get; }
        public int Row { get; } // 0 inner, 1 outer
        public int Block { get; }
        public int Sector { get; }
        public int Slot { get; }
        public IReadOnlyList<Point2> Corners => corners; // inner-left, inner-right, outer-right, outer-left
        public Point2 Centre { get; }
        public double FacingDegrees { get; }
        public double AngleDegrees { get; }
        public District District { get; }
        public double PriceFactor { get; }
        public double FrontWidth { get; }
        public double Area { get; }
        public IReadOnlyList<int> Neighbours => neighbours;

        public double SectorAngleStart { get; }
        public double SectorAngleEnd { get; }

        internal TownPlot(
            int band,
            int row,
            int block,
            int sector,
            int slot,
            double sectorAngleStart,
            double sectorAngleEnd,
            Point2[] corners,
            Point2 centre,
            double facingDegrees,
            double angleDegrees,
            District district,
            double priceFactor,
            double frontWidth,
            double area)
        {
            Band = band;
            Row = row;
            Block = block;
            Sector = sector;
            Slot = slot;
            SectorAngleStart = sectorAngleStart;
            SectorAngleEnd = sectorAngleEnd;
            this.corners = corners;
            Centre = centre;
            FacingDegrees = facingDegrees;
            AngleDegrees = angleDegrees;
            District = district;
            PriceFactor = priceFactor;
            FrontWidth = frontWidth;
            Area = area;
        }

        internal void AddNeighbour(int id)
        {
            if (!neighbours.Contains(id))
                neighbours.Add(id);
        }

        internal void SortNeighbours() => neighbours.Sort();
    }

    public sealed class GuildSite
    {
        readonly Point2[] corners;

        public int Id { get; }
        public Point2 Center { get; }
        public Point2 Centre => Center;
        public double FacingDegrees { get; }
        public double HalfSize { get; }
        public IReadOnlyList<Point2> Corners => corners;

        public GuildSite(int id, Point2 center, double facingDegrees, double halfSize)
        {
            Id = id;
            Center = center;
            FacingDegrees = facingDegrees;
            HalfSize = halfSize;
            corners = new[]
            {
                new Point2(center.X - halfSize, center.Z - halfSize),
                new Point2(center.X + halfSize, center.Z - halfSize),
                new Point2(center.X + halfSize, center.Z + halfSize),
                new Point2(center.X - halfSize, center.Z + halfSize),
            };
        }
    }

    // Pure procedural town layout around the guild: fanned avenues, wobbled ring bands, back-to-back plot blocks,
    // an outer camp near the gate, and query/merge helpers with no Unity types.
    public sealed class TownPlan
    {
        const double DegToRad = Math.PI / 180.0;
        const double RadToDeg = 180.0 / Math.PI;
        const double GeometryEpsilon = 1e-9;

        readonly List<Avenue> avenues;
        readonly List<GuildSite> guildSites;
        readonly List<TownPlot> plots;
        readonly List<TownPlot> plotsInSaleOrder;
        readonly List<Point2> tentSpots;
        readonly int[] bandPlotCounts;
        readonly double wobble3Amp, wobble3Phase;
        readonly double wobble5Amp, wobble5Phase;
        readonly double outerStreetBaseRadius;
        readonly double wallBaseRadius;
        readonly double campInnerBaseRadius;
        readonly double campOuterBaseRadius;

        public int Seed { get; }
        public IReadOnlyList<Avenue> Avenues => avenues;
        public Avenue MainAvenue { get; }
        public IReadOnlyList<GuildSite> GuildSites => guildSites;
        public IReadOnlyList<TownPlot> Plots => plots;
        public IReadOnlyList<Point2> TentSpots => tentSpots;
        public int TentCapacity => tentSpots.Count;
        public Point2 CampfireSpot { get; }
        public double CampInnerBaseRadius => campInnerBaseRadius;
        public double CampOuterBaseRadius => campOuterBaseRadius;
        public static double BandStartRadius(int band) => BandBaseStart(band);
        public double OuterStreetBaseRadius(int openBands)
        {
            int clamped = Math.Clamp(openBands, 1, TownTuning.MaxBands);
            return BandBaseStart(clamped - 1) + TownTuning.BandDepth + TownTuning.RingStreetWidth;
        }
        public int PlotCountInOpenBands(int openBands)
        {
            int clamped = Math.Clamp(openBands, 0, TownTuning.MaxBands);
            int total = 0;
            for (int b = 0; b < clamped; b++) total += bandPlotCounts[b];
            return total;
        }
        public IReadOnlyList<TownPlot> PlotsInSaleOrder() => plotsInSaleOrder;
        public TownPlot MapSavedPlot(int savedIndex) =>
            savedIndex >= 0 && savedIndex < plotsInSaleOrder.Count ? plotsInSaleOrder[savedIndex] : null;

        TownPlan(
            int seed,
            List<Avenue> avenues,
            Avenue mainAvenue,
            List<GuildSite> guildSites,
            List<TownPlot> plots,
            List<Point2> tentSpots,
            int[] bandPlotCounts,
            double wobble3Amp,
            double wobble3Phase,
            double wobble5Amp,
            double wobble5Phase)
        {
            Seed = seed;
            this.avenues = avenues;
            MainAvenue = mainAvenue;
            this.guildSites = guildSites;
            this.plots = plots;
            plotsInSaleOrder = plots.OrderByDescending(p => p.PriceFactor).ThenBy(p => p.Id).ToList();
            this.tentSpots = tentSpots;
            CampfireSpot = FindCampfireSpot(tentSpots, mainAvenue);
            this.bandPlotCounts = bandPlotCounts;
            this.wobble3Amp = wobble3Amp;
            this.wobble3Phase = wobble3Phase;
            this.wobble5Amp = wobble5Amp;
            this.wobble5Phase = wobble5Phase;

            double lastBandOuter = BandBaseStart(TownTuning.MaxBands - 1) + TownTuning.BandDepth;
            outerStreetBaseRadius = lastBandOuter + TownTuning.RingStreetWidth;
            wallBaseRadius = outerStreetBaseRadius + TownTuning.WallMargin;
            campInnerBaseRadius = BandBaseStart(TownTuning.CampFromBand);
            campOuterBaseRadius = BandBaseStart(TownTuning.MaxBands - 1) + TownTuning.BandDepth;
        }

        public static TownPlan Generate(int seed)
        {
            var rng = new Random(seed);

            var avenues = GenerateAvenues(rng, out var mainAvenue);
            GenerateWobble(rng, out double a1, out double p1, out double a2, out double p2);

            double Warp(double baseRadius, double angleDegrees)
            {
                double t = angleDegrees * DegToRad;
                return baseRadius * (1.0
                    + a1 * Math.Sin(TownTuning.Wobble3Lobes * t + p1)
                    + a2 * Math.Sin(TownTuning.Wobble5Lobes * t + p2));
            }

            var generated = new List<TownPlot>();
            int nextBlockIndex = 0;

            for (int band = 0; band < TownTuning.MaxBands; band++)
            {
                double bandBaseStart = BandBaseStart(band);
                District district = TownTuning.DistrictOfBand(band);
                double priceFactor = TownTuning.PriceFactor(district);

                for (int row = 0; row < TownTuning.RowsPerBand; row++)
                {
                    double rInner = bandBaseStart + row * TownTuning.RowDepth;
                    double rOuter = rInner + TownTuning.RowDepth;
                    // Straight plot edges cut inside the curved row line, so back-to-back plots would overlap by a few centimetres.
                    if (row == 0) rOuter -= TownTuning.BackGap; else rInner += TownTuning.BackGap;
                    double rMid = 0.5 * (rInner + rOuter);

                    for (int sector = 0; sector < avenues.Count; sector++)
                    {
                        var aveStart = avenues[sector];
                        var aveEnd = avenues[(sector + 1) % avenues.Count];
                        double sectorSpan = PositiveMod(aveEnd.AngleDegrees - aveStart.AngleDegrees, 360.0);
                        double aStartUnwrapped = aveStart.AngleDegrees;
                        double aEndUnwrapped = aStartUnwrapped + sectorSpan;

                        double startAngle = aveStart.IsMain && band >= TownTuning.CampFromBand
                            ? aStartUnwrapped + TownTuning.CampHalfAngle
                            : aStartUnwrapped + AvenueClearanceAngle(aveStart, aStartUnwrapped, +1.0, rInner, Warp);

                        double endAngle = aveEnd.IsMain && band >= TownTuning.CampFromBand
                            ? aEndUnwrapped - TownTuning.CampHalfAngle
                            : aEndUnwrapped - AvenueClearanceAngle(aveEnd, aEndUnwrapped, -1.0, rInner, Warp);

                        double usableSpan = endAngle - startAngle;
                        if (usableSpan <= 0.0) continue;

                        double arcLen = rMid * usableSpan * DegToRad;
                        if (arcLen < TownTuning.MinBlockArc) continue;

                        int blockCount = Math.Max(1,
                            (int)Math.Round((arcLen + TownTuning.AlleyWidth) / (TownTuning.BlockArc + TownTuning.AlleyWidth)));

                        double alleyDeg = (TownTuning.AlleyWidth / rMid) * RadToDeg;
                        double totalAlleyDeg = (blockCount - 1) * alleyDeg;
                        double blockSpanDeg = (usableSpan - totalAlleyDeg) / blockCount;

                        if (blockSpanDeg <= 0.0) continue;

                        for (int b = 0; b < blockCount; b++)
                        {
                            double blockStart = startAngle + b * (blockSpanDeg + alleyDeg);
                            double blockEnd = blockStart + blockSpanDeg;
                            double blockArc = rMid * blockSpanDeg * DegToRad;

                            if (!TryChoosePlotCount(blockStart, blockEnd, blockArc, row, rInner, rOuter, Warp, out int plotCount))
                                continue;

                            int blockIndex = nextBlockIndex++;
                            double plotSpan = (blockEnd - blockStart) / plotCount;

                            for (int slot = 0; slot < plotCount; slot++)
                            {
                                double pa0 = blockStart + slot * plotSpan;
                                double pa1 = pa0 + plotSpan;
                                var plot = BuildPlot(
                                    band, row, blockIndex, sector, slot,
                                    pa0 - aStartUnwrapped, pa1 - aStartUnwrapped,
                                    pa0, pa1, rInner, rOuter,
                                    district, priceFactor, Warp);
                                generated.Add(plot);
                            }
                        }
                    }
                }
            }

            // Assign stable IDs strictly in order: band, row, angle.
            generated.Sort((a, b) =>
            {
                int cmp = a.Band.CompareTo(b.Band);
                if (cmp != 0) return cmp;
                cmp = a.Row.CompareTo(b.Row);
                if (cmp != 0) return cmp;
                return a.AngleDegrees.CompareTo(b.AngleDegrees);
            });

            var bandCounts = new int[TownTuning.MaxBands];
            for (int i = 0; i < generated.Count; i++)
            {
                generated[i].Id = i;
                bandCounts[generated[i].Band]++;
            }

            AssignNeighbours(generated);
            var tents = GenerateCampTents(mainAvenue, Warp);
            var guildSites = GenerateGuildSites();

            return new TownPlan(seed, avenues, mainAvenue, guildSites, generated, tents, bandCounts, a1, p1, a2, p2);
        }

        public GuildSite Site(int siteId) =>
            siteId >= 0 && siteId < guildSites.Count ? guildSites[siteId] : null;

        public TownPlot Plot(int plotId) =>
            plotId >= 0 && plotId < plots.Count ? plots[plotId] : null;

        public double Radius(double baseRadius, double angleDegrees)
        {
            double t = angleDegrees * DegToRad;
            return baseRadius * (1.0
                + wobble3Amp * Math.Sin(TownTuning.Wobble3Lobes * t + wobble3Phase)
                + wobble5Amp * Math.Sin(TownTuning.Wobble5Lobes * t + wobble5Phase));
        }

        public double WallRadius(double angleDegrees) => Radius(wallBaseRadius, angleDegrees);

        public Point2 TentSpot(int index)
        {
            if (index < 0 || index >= tentSpots.Count)
                throw new ArgumentOutOfRangeException(nameof(index), $"Tent index {index} out of range 0..{tentSpots.Count - 1}");
            return tentSpots[index];
        }

        public TownPlot PlotAt(double x, double z)
        {
            var p = new Point2(x, z);
            for (int i = 0; i < plots.Count; i++)
                if (PointInConvexQuad(p, plots[i].Corners))
                    return plots[i];
            return null;
        }

        public bool IsStreet(double x, double z)
        {
            double r2 = x * x + z * z;
            if (r2 <= TownTuning.PlazaRadius * TownTuning.PlazaRadius)
                return false;

            double angle = NormalizeAngle(Math.Atan2(z, x) * RadToDeg);
            double outerLimit = Radius(outerStreetBaseRadius, angle);
            if (r2 > outerLimit * outerLimit)
                return false;

            if (IsInCamp(x, z, Math.Sqrt(r2), angle))
                return false;

            return PlotAt(x, z) == null;
        }

        public bool IsInCamp(double x, double z)
        {
            double r = Math.Sqrt(x * x + z * z);
            double angle = NormalizeAngle(Math.Atan2(z, x) * RadToDeg);
            return IsInCamp(x, z, r, angle);
        }

        public int OpenBands(int ownedOrReservedPlots)
        {
            int open = Math.Min(TownTuning.OpenBandsAtStart, TownTuning.MaxBands);
            int totalInOpen = 0;
            for (int b = 0; b < open; b++)
                totalInOpen += bandPlotCounts[b];

            while (open < TownTuning.MaxBands && totalInOpen - ownedOrReservedPlots < TownTuning.OpenNextBandWhenFreeBelow)
            {
                totalInOpen += bandPlotCounts[open];
                open++;
            }
            return open;
        }

        public List<TownPlot> PlotsForSale(IEnumerable<int> ownedPlotIds)
        {
            var owned = ToOwnedSet(ownedPlotIds);
            int open = OpenBandsCountForSet(owned);
            var result = new List<TownPlot>();
            for (int i = 0; i < plots.Count; i++)
            {
                var p = plots[i];
                if (p.Band < open && !owned.Contains(p.Id))
                    result.Add(p);
            }
            return result;
        }

        // A building's door turn: quarter turns clockwise (seen from above) from the plot's front; 0 faces the street in front,
        // 2 the back of the plot. Its compass angle, counter-clockwise from +X like every angle here.
        public static double DoorDegrees(TownPlot plot, int turn) => plot.FacingDegrees - 90.0 * (((turn % 4) + 4) % 4);

        // Metres of open ground (no plot) beyond the side of the plot a door with this turn faces, up to DoorProbeMax.
        public double OpenGroundBeyond(int plotId, int turn)
        {
            var plot = Plot(plotId);
            if (plot == null) return 0;
            double rad = DoorDegrees(plot, turn) * DegToRad;
            var dir = new Point2(Math.Cos(rad), Math.Sin(rad));
            Point2 edge = default;
            double best = double.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                var mid = 0.5 * (plot.Corners[i] + plot.Corners[(i + 1) % 4]);
                double along = (mid.X - plot.Centre.X) * dir.X + (mid.Z - plot.Centre.Z) * dir.Z;
                if (along > best) { best = along; edge = mid; }
            }
            double open = 0;
            for (double d = TownTuning.DoorProbeStep; d <= TownTuning.DoorProbeMax; d += TownTuning.DoorProbeStep)
            {
                var p = edge + dir * d;
                if (PlotAt(p.X, p.Z) != null) break;
                open = d;
            }
            return open;
        }

        // The back never opens: the other row of the band is there, and the straight backs of curved rows leave 2 to 4 m
        // between them, as much as an alley, so measuring cannot tell the two apart.
        public bool DoorSideOpen(int plotId, int turn) =>
            ((turn % 4) + 4) % 4 != 2 && OpenGroundBeyond(plotId, turn) >= TownTuning.DoorMinOpening;

        // The side with the widest street, the front when tied: what an NPC owner picks.
        public int WidestDoorTurn(int plotId)
        {
            int best = 0;
            double bestOpen = OpenGroundBeyond(plotId, 0);
            foreach (int turn in new[] { 1, 3 })
            {
                double open = OpenGroundBeyond(plotId, turn);
                if (DoorSideOpen(plotId, turn) && open > bestOpen + TownTuning.DoorProbeStep) { best = turn; bestOpen = open; }
            }
            return best;
        }

        // The next side, clockwise, a door can face; the same turn when no other side is open.
        public int NextDoorTurn(int plotId, int turn)
        {
            for (int k = 1; k <= 3; k++)
            {
                int next = (turn + k) % 4;
                if (DoorSideOpen(plotId, next)) return next;
            }
            return turn;
        }

        public bool IsFull(int ownedOrReservedPlots) =>
            OpenBands(ownedOrReservedPlots) >= TownTuning.MaxBands && ownedOrReservedPlots >= plots.Count;

        public bool IsFull(IEnumerable<int> ownedPlotIds)
        {
            var owned = ToOwnedSet(ownedPlotIds);
            return OpenBandsCountForSet(owned) >= TownTuning.MaxBands && owned.Count >= plots.Count;
        }

        public List<Point2> RouteToGuild(int plotId)
        {
            var plot = Plot(plotId);
            if (plot == null)
                throw new ArgumentException($"Unknown plot id {plotId}", nameof(plotId));

            var waypoints = new List<Point2>();

            Point2 frontMid = plot.Row == 0
                ? 0.5 * (plot.Corners[0] + plot.Corners[1])
                : 0.5 * (plot.Corners[3] + plot.Corners[2]);
            double facingRad = plot.FacingDegrees * DegToRad;
            var facingDir = new Point2(Math.Cos(facingRad), Math.Sin(facingRad));
            waypoints.Add(frontMid + facingDir * TownTuning.PlotFrontOffset);

            double bandBase = BandBaseStart(plot.Band);
            double ringBaseR = plot.Row == 0
                ? bandBase + plot.Row * TownTuning.RowDepth - TownTuning.PlotFrontOffset
                : bandBase + (plot.Row + 1) * TownTuning.RowDepth + TownTuning.PlotFrontOffset;

            var aveStart = avenues[plot.Sector];
            var aveEnd = avenues[(plot.Sector + 1) % avenues.Count];
            double sectorSpan = PositiveMod(aveEnd.AngleDegrees - aveStart.AngleDegrees, 360.0);
            double plotMidRel = 0.5 * (plot.SectorAngleStart + plot.SectorAngleEnd);

            double targetAngle;
            double sweep;
            if (plotMidRel <= sectorSpan - plotMidRel)
            {
                targetAngle = aveStart.AngleDegrees;
                sweep = -plotMidRel;
            }
            else
            {
                targetAngle = aveStart.AngleDegrees + sectorSpan;
                sweep = sectorSpan - plotMidRel;
            }

            double plotStartAngle = aveStart.AngleDegrees + plotMidRel;
            double arcLen = Math.Abs(sweep) * DegToRad * ringBaseR;
            int steps = Math.Max(1, (int)Math.Ceiling(arcLen / TownTuning.RingStepMetres));

            for (int i = 1; i <= steps; i++)
            {
                double angle = plotStartAngle + sweep * (i / (double)steps);
                double r = Radius(ringBaseR, angle);
                if (plot.Band == 0 && plot.Row == 0 && r < TownTuning.PlazaRadius)
                    r = TownTuning.PlazaRadius;
                // A wide plot's straight front cuts inside the curved ring line: step towards the street until clear.
                double away = plot.Row == 0 ? -0.5 : 0.5;
                var pt = PolarPoint(r, angle);
                for (int k = 0; k < 8 && PlotAt(pt.X, pt.Z) != null; k++) pt = PolarPoint(r += away, angle);
                waypoints.Add(pt);
            }

            waypoints.Add(PolarPoint(TownTuning.PlazaRadius, targetAngle));
            return waypoints;
        }

        public List<Point2> RouteToGate(int plotId, double gateDistance)
        {
            var route = RouteToGuild(plotId);
            Point2 plazaArrival = route[route.Count - 1];
            double arrivalAngle = NormalizeAngle(Math.Atan2(plazaArrival.Z, plazaArrival.X) * RadToDeg);

            double delta = ShortestAngleDelta(arrivalAngle, TownTuning.MainAvenueAngle);
            if (Math.Abs(delta) > 1e-6)
            {
                double arcLen = Math.Abs(delta) * DegToRad * TownTuning.PlazaRadius;
                int steps = Math.Max(1, (int)Math.Ceiling(arcLen / TownTuning.RingStepMetres));
                for (int i = 1; i <= steps; i++)
                {
                    double angle = arrivalAngle + delta * (i / (double)steps);
                    route.Add(PolarPoint(TownTuning.PlazaRadius, angle));
                }
            }

            if (Math.Abs(gateDistance - TownTuning.PlazaRadius) > 1e-6)
                route.Add(PolarPoint(gateDistance, TownTuning.MainAvenueAngle));

            return route;
        }

        public static int Price(TownPlot plot, int basePrice)
        {
            if (plot == null) throw new ArgumentNullException(nameof(plot));
            return (int)Math.Round(basePrice * plot.PriceFactor, MidpointRounding.AwayFromZero);
        }

        public int Price(int plotId, int basePrice)
        {
            var plot = Plot(plotId);
            if (plot == null)
                throw new ArgumentException($"Unknown plot id {plotId}", nameof(plotId));
            return Price(plot, basePrice);
        }

        // Allowed merged shapes: 2 in a line (side-by-side or back-to-back), 3 in an L or in a line,
        // and 4 as a 2 x 2 square (two side-by-side plots and the two behind them).
        // A 2 x 2 square of 4 plots is the maximum allowed merge, by the author's decision.
        public bool CanMerge(IEnumerable<int> ownedPlotIds, int newPlotId)
        {
            if (ownedPlotIds == null) return false;
            var newPlot = Plot(newPlotId);
            if (newPlot == null) return false;

            var combined = new List<TownPlot>();
            var seen = new HashSet<int>();
            foreach (int id in ownedPlotIds)
            {
                if (id == newPlotId) return false;
                var p = Plot(id);
                if (p == null) return false;
                if (seen.Add(id))
                    combined.Add(p);
            }

            if (combined.Count == 0 || combined.Count >= TownTuning.MaxMergedPlots)
                return false;

            bool touchesOwned = false;
            for (int i = 0; i < combined.Count; i++)
            {
                if (ContainsId(combined[i].Neighbours, newPlotId))
                {
                    touchesOwned = true;
                    break;
                }
            }
            if (!touchesOwned) return false;

            combined.Add(newPlot);

            if (combined.Count == 2)
                return true;

            if (combined.Count == 3)
                return IsValidThreePlotMerge(combined);

            return IsValidTwoByTwoSquare(combined);
        }

        static bool IsValidThreePlotMerge(List<TownPlot> group)
        {
            int band = group[0].Band;
            for (int i = 1; i < group.Count; i++)
                if (group[i].Band != band) return false;

            // 3 in a line along one row of the same block.
            if (group[0].Row == group[1].Row && group[1].Row == group[2].Row)
            {
                if (group[0].Block != group[1].Block || group[1].Block != group[2].Block)
                    return false;
                var slots = new[] { group[0].Slot, group[1].Slot, group[2].Slot };
                Array.Sort(slots);
                return slots[1] == slots[0] + 1 && slots[2] == slots[1] + 1;
            }

            // 3 in an L: two side-by-side in one row of a block and one back-neighbour in the other row.
            var row0 = new List<TownPlot>(2);
            var row1 = new List<TownPlot>(2);
            for (int i = 0; i < group.Count; i++)
            {
                if (group[i].Row == 0) row0.Add(group[i]);
                else row1.Add(group[i]);
            }
            var pair = row0.Count == 2 ? row0 : row1;
            var single = row0.Count == 1 ? row0[0] : row1[0];
            if (pair[0].Block != pair[1].Block || Math.Abs(pair[0].Slot - pair[1].Slot) != 1)
                return false;

            return ContainsId(single.Neighbours, pair[0].Id) || ContainsId(single.Neighbours, pair[1].Id);
        }

        static bool IsValidTwoByTwoSquare(List<TownPlot> group)
        {
            int band = group[0].Band;
            var row0 = new List<TownPlot>(2);
            var row1 = new List<TownPlot>(2);
            for (int i = 0; i < group.Count; i++)
            {
                if (group[i].Band != band) return false;
                if (group[i].Row == 0) row0.Add(group[i]);
                else row1.Add(group[i]);
            }
            if (row0.Count != 2 || row1.Count != 2)
                return false;

            if (row0[0].Slot > row0[1].Slot) (row0[0], row0[1]) = (row0[1], row0[0]);
            if (row1[0].Slot > row1[1].Slot) (row1[0], row1[1]) = (row1[1], row1[0]);

            if (row0[0].Block != row0[1].Block || row0[1].Slot != row0[0].Slot + 1)
                return false;
            if (row1[0].Block != row1[1].Block || row1[1].Slot != row1[0].Slot + 1)
                return false;

            return ContainsId(row0[0].Neighbours, row1[0].Id) && ContainsId(row0[1].Neighbours, row1[1].Id);
        }

        static bool ContainsId(IReadOnlyList<int> list, int id)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == id) return true;
            return false;
        }

        HashSet<int> ToOwnedSet(IEnumerable<int> ownedPlotIds)
        {
            var set = new HashSet<int>();
            if (ownedPlotIds == null) return set;
            foreach (int id in ownedPlotIds)
                if (id >= 0 && id < plots.Count)
                    set.Add(id);
            return set;
        }

        int OpenBandsCountForSet(HashSet<int> owned)
        {
            int open = Math.Min(TownTuning.OpenBandsAtStart, TownTuning.MaxBands);
            while (open < TownTuning.MaxBands)
            {
                int free = 0;
                for (int i = 0; i < plots.Count; i++)
                {
                    var p = plots[i];
                    if (p.Band < open && !owned.Contains(p.Id))
                        free++;
                }
                if (free >= TownTuning.OpenNextBandWhenFreeBelow)
                    break;
                open++;
            }
            return open;
        }

        bool IsInCamp(double x, double z, double r, double angle)
        {
            double inner = Radius(campInnerBaseRadius, angle);
            double outer = Radius(campOuterBaseRadius, angle);
            if (r < inner || r > outer)
                return false;

            if (Math.Abs(ShortestAngleDelta(angle, TownTuning.MainAvenueAngle)) > TownTuning.CampHalfAngle)
                return false;

            double mainRad = MainAvenue.AngleDegrees * DegToRad;
            double perp = Math.Abs(-x * Math.Sin(mainRad) + z * Math.Cos(mainRad));
            return perp >= MainAvenue.Width * 0.5;
        }

        static double BandBaseStart(int band) =>
            TownTuning.FirstBandBaseRadius + band * TownTuning.BandStride;

        static List<Avenue> GenerateAvenues(Random rng, out Avenue mainAvenue)
        {
            int count = rng.Next(TownTuning.AvenueCountMin, TownTuning.AvenueCountMax + 1);
            double mainWidth = TownTuning.MainAvenueWidthMin
                + rng.NextDouble() * (TownTuning.MainAvenueWidthMax - TownTuning.MainAvenueWidthMin);
            mainAvenue = new Avenue(TownTuning.MainAvenueAngle, mainWidth, isMain: true);

            var placedAngles = new double[count];
            var avenues = new List<Avenue>(count) { mainAvenue };
            placedAngles[0] = TownTuning.MainAvenueAngle;

            double step = 360.0 / count;
            for (int i = 1; i < count; i++)
            {
                double baseAngle = NormalizeAngle(TownTuning.MainAvenueAngle + i * step);
                double jitter = (rng.NextDouble() * 2.0 - 1.0) * TownTuning.AvenueJitter;
                double angle = ResolveAvenueAngle(baseAngle, jitter, placedAngles, i);
                placedAngles[i] = angle;

                double width = TownTuning.AvenueWidthMin
                    + rng.NextDouble() * (TownTuning.AvenueWidthMax - TownTuning.AvenueWidthMin);
                avenues.Add(new Avenue(angle, width, isMain: false));
            }

            avenues.Sort((a, b) => a.AngleDegrees.CompareTo(b.AngleDegrees));
            return avenues;
        }

        // Inside the esplanade the avenues are only cobbles (IsStreet is false there) and NPCs walk the rim arc, so a site may close an avenue's vista.
        static List<GuildSite> GenerateGuildSites()
        {
            var sites = new List<GuildSite>();
            double d = TownTuning.SiteDistance;
            double step = TownTuning.SiteOffsetStep;
            double half = TownTuning.SiteHalfSize;
            double maxRadius = TownTuning.PlazaRadius - TownTuning.SiteRimClearance;
            double maxRadius2 = maxRadius * maxRadius;
            double plotHalf = GuildPlanTuning.PlotHalf;

            (Point2 center, double facing)[] candidates =
            {
                (new Point2(d, -step), TownTuning.SiteEastFacingDegrees),
                (new Point2(d, 0.0), TownTuning.SiteEastFacingDegrees),
                (new Point2(d, step), TownTuning.SiteEastFacingDegrees),
                (new Point2(-step, d), TownTuning.SiteNorthFacingDegrees),
                (new Point2(0.0, d), TownTuning.SiteNorthFacingDegrees),
                (new Point2(step, d), TownTuning.SiteNorthFacingDegrees),
                (new Point2(-d, -step), TownTuning.SiteWestFacingDegrees),
                (new Point2(-d, 0.0), TownTuning.SiteWestFacingDegrees),
                (new Point2(-d, step), TownTuning.SiteWestFacingDegrees),
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                var (center, facing) = candidates[i];
                if (Math.Abs(center.X) - half < plotHalf - GeometryEpsilon
                    && Math.Abs(center.Z) - half < plotHalf - GeometryEpsilon)
                    continue;

                var corners = new[]
                {
                    new Point2(center.X - half, center.Z - half),
                    new Point2(center.X + half, center.Z - half),
                    new Point2(center.X + half, center.Z + half),
                    new Point2(center.X - half, center.Z + half),
                };

                bool valid = true;
                for (int c = 0; c < corners.Length; c++)
                {
                    if (corners[c].LengthSquared > maxRadius2 + GeometryEpsilon)
                    {
                        valid = false;
                        break;
                    }
                }
                if (!valid) continue;

                sites.Add(new GuildSite(sites.Count, center, facing, half));
            }

            return sites;
        }

        static double ResolveAvenueAngle(double baseAngle, double jitter, double[] placedAngles, int placedCount)
        {
            double candidate = NormalizeAngle(baseAngle + jitter);
            if (IsAngleClear(candidate, placedAngles, placedCount))
                return candidate;

            // Clamp jitter back towards baseAngle to satisfy the 35-degree separation rule.
            for (int j = 0; j < placedCount; j++)
            {
                double diff = ShortestAngleDelta(placedAngles[j], candidate);
                if (Math.Abs(diff) < TownTuning.MinAvenueSeparationDegrees)
                {
                    double clamped = diff >= 0.0
                        ? placedAngles[j] + TownTuning.MinAvenueSeparationDegrees
                        : placedAngles[j] - TownTuning.MinAvenueSeparationDegrees;
                    clamped = NormalizeAngle(clamped);
                    double deltaFromBase = ShortestAngleDelta(baseAngle, clamped);
                    if (Math.Abs(deltaFromBase) <= TownTuning.AvenueJitter + 1e-9)
                        candidate = clamped;
                }
            }

            return IsAngleClear(candidate, placedAngles, placedCount) ? candidate : baseAngle;
        }

        static bool IsAngleClear(double angle, double[] placedAngles, int placedCount)
        {
            for (int j = 0; j < placedCount; j++)
                if (Math.Abs(ShortestAngleDelta(angle, placedAngles[j])) < TownTuning.MinAvenueSeparationDegrees - 1e-9)
                    return false;
            return true;
        }

        static void GenerateWobble(Random rng, out double a1, out double p1, out double a2, out double p2)
        {
            a1 = rng.NextDouble() * TownTuning.Wobble3AmplitudeMax;
            a2 = rng.NextDouble() * TownTuning.Wobble5AmplitudeMax;
            p1 = rng.NextDouble() * 2.0 * Math.PI;
            p2 = rng.NextDouble() * 2.0 * Math.PI;

            // Ensure Band 0's warped inner radius stays strictly outside PlazaRadius even when both sine troughs align.
            double minFactor = 1.0;
            const int Samples = 360;
            for (int i = 0; i < Samples; i++)
            {
                double t = i * (2.0 * Math.PI / Samples);
                double f = 1.0 + a1 * Math.Sin(TownTuning.Wobble3Lobes * t + p1)
                    + a2 * Math.Sin(TownTuning.Wobble5Lobes * t + p2);
                if (f < minFactor) minFactor = f;
            }

            double minAllowedFactor = (TownTuning.PlazaRadius + TownTuning.Band0PlazaClearance) / TownTuning.FirstBandBaseRadius;
            if (minFactor < minAllowedFactor && minFactor < 1.0)
            {
                double scale = (1.0 - minAllowedFactor) / (1.0 - minFactor);
                a1 *= scale;
                a2 *= scale;
            }
        }

        // Computes angular clearance from an avenue centerline so even the warped inner corner clears halfWidth + 0.5 m.
        static double AvenueClearanceAngle(
            Avenue avenue, double avenueAngle, double dirSign, double rInner, Func<double, double, double> warp)
        {
            double clearance = 0.5 * avenue.Width + TownTuning.AvenueEndPadding;
            double dTheta = clearance / rInner;
            for (int iter = 0; iter < 4; iter++)
            {
                double rCorner = warp(rInner, avenueAngle + dirSign * dTheta * RadToDeg);
                double ratio = Math.Min(0.95, clearance / rCorner);
                dTheta = Math.Asin(ratio);
            }
            return dTheta * RadToDeg;
        }

        static bool TryChoosePlotCount(
            double blockStart, double blockEnd, double blockArc, int row,
            double rInner, double rOuter, Func<double, double, double> warp, out int chosenCount)
        {
            int ideal = Math.Max(1, (int)Math.Round(blockArc / TownTuning.PlotArc));
            double rFront = row == 0 ? rInner : rOuter;

            if (AllPlotFrontsInRange(blockStart, blockEnd, ideal, rFront, warp))
            {
                chosenCount = ideal;
                return true;
            }

            for (int delta = 1; delta <= 4; delta++)
            {
                if (AllPlotFrontsInRange(blockStart, blockEnd, ideal + delta, rFront, warp))
                {
                    chosenCount = ideal + delta;
                    return true;
                }
                if (ideal - delta >= 1 && AllPlotFrontsInRange(blockStart, blockEnd, ideal - delta, rFront, warp))
                {
                    chosenCount = ideal - delta;
                    return true;
                }
            }

            chosenCount = 0;
            return false;
        }

        static bool AllPlotFrontsInRange(
            double blockStart, double blockEnd, int count, double rFront, Func<double, double, double> warp)
        {
            double span = (blockEnd - blockStart) / count;
            for (int i = 0; i < count; i++)
            {
                double a0 = blockStart + i * span;
                double a1 = a0 + span;
                Point2 p0 = PolarPoint(warp(rFront, a0), a0);
                Point2 p1 = PolarPoint(warp(rFront, a1), a1);
                double width = p0.DistanceTo(p1);
                if (width < TownTuning.MinPlotFrontWidth || width > TownTuning.MaxPlotFrontWidth)
                    return false;
            }
            return true;
        }

        static TownPlot BuildPlot(
            int band, int row, int block, int sector, int slot,
            double sectorAngleStart, double sectorAngleEnd,
            double a0, double a1, double rInner, double rOuter,
            District district, double priceFactor, Func<double, double, double> warp)
        {
            // Corners in cyclic perimeter order: inner-left, inner-right, outer-right, outer-left.
            var c0 = PolarPoint(warp(rInner, a0), a0);
            var c1 = PolarPoint(warp(rInner, a1), a1);
            var c2 = PolarPoint(warp(rOuter, a1), a1);
            var c3 = PolarPoint(warp(rOuter, a0), a0);
            var corners = new[] { c0, c1, c2, c3 };

            var centre = 0.25 * (c0 + c1 + c2 + c3);
            Point2 frontMid = row == 0 ? 0.5 * (c0 + c1) : 0.5 * (c3 + c2);
            double facing = NormalizeAngle(Math.Atan2(frontMid.Z - centre.Z, frontMid.X - centre.X) * RadToDeg);
            double plotAngle = NormalizeAngle(0.5 * (a0 + a1));
            double frontWidth = row == 0 ? c0.DistanceTo(c1) : c3.DistanceTo(c2);
            double area = QuadArea(c0, c1, c2, c3);

            return new TownPlot(
                band, row, block, sector, slot,
                sectorAngleStart, sectorAngleEnd,
                corners, centre, facing, plotAngle,
                district, priceFactor, frontWidth, area);
        }

        static void AssignNeighbours(List<TownPlot> plots)
        {
            // Side neighbours within each block, and back-neighbours across Row 0 and Row 1 of each (Band, Sector).
            var byBlock = new Dictionary<int, List<TownPlot>>();
            var byBandSectorRow = new Dictionary<(int band, int sector, int row), List<TownPlot>>();

            for (int i = 0; i < plots.Count; i++)
            {
                var p = plots[i];
                if (!byBlock.TryGetValue(p.Block, out var blockList))
                {
                    blockList = new List<TownPlot>();
                    byBlock[p.Block] = blockList;
                }
                blockList.Add(p);

                var key = (p.Band, p.Sector, p.Row);
                if (!byBandSectorRow.TryGetValue(key, out var rowList))
                {
                    rowList = new List<TownPlot>();
                    byBandSectorRow[key] = rowList;
                }
                rowList.Add(p);
            }

            foreach (var blockList in byBlock.Values)
            {
                blockList.Sort((a, b) => a.Slot.CompareTo(b.Slot));
                for (int i = 0; i < blockList.Count - 1; i++)
                {
                    var left = blockList[i];
                    var right = blockList[i + 1];
                    left.AddNeighbour(right.Id);
                    right.AddNeighbour(left.Id);
                }
            }

            for (int band = 0; band < TownTuning.MaxBands; band++)
            {
                for (int sector = 0; sector < TownTuning.AvenueCountMax; sector++)
                {
                    if (!byBandSectorRow.TryGetValue((band, sector, 0), out var row0)) continue;
                    if (!byBandSectorRow.TryGetValue((band, sector, 1), out var row1)) continue;

                    for (int i = 0; i < row0.Count; i++)
                    {
                        var a = row0[i];
                        double spanA = a.SectorAngleEnd - a.SectorAngleStart;
                        for (int j = 0; j < row1.Count; j++)
                        {
                            var b = row1[j];
                            double spanB = b.SectorAngleEnd - b.SectorAngleStart;
                            double overlap = Math.Min(a.SectorAngleEnd, b.SectorAngleEnd)
                                - Math.Max(a.SectorAngleStart, b.SectorAngleStart);
                            if (overlap <= 0.0) continue;

                            if (overlap >= spanA * TownTuning.BackOverlapMinShare - 1e-9
                                || overlap >= spanB * TownTuning.BackOverlapMinShare - 1e-9)
                            {
                                a.AddNeighbour(b.Id);
                                b.AddNeighbour(a.Id);
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < plots.Count; i++)
                plots[i].SortNeighbours();
        }

        static List<Point2> GenerateCampTents(Avenue mainAvenue, Func<double, double, double> warp)
        {
            var tents = new List<Point2>();
            double campInnerBase = BandBaseStart(TownTuning.CampFromBand);
            double campOuterBase = BandBaseStart(TownTuning.MaxBands - 1) + TownTuning.BandDepth;

            double mainRad = mainAvenue.AngleDegrees * DegToRad;
            var mainDir = new Point2(Math.Cos(mainRad), Math.Sin(mainRad));
            var sideDir = new Point2(-mainDir.Z, mainDir.X);

            double maxScale = 1.0 + TownTuning.Wobble3AmplitudeMax + TownTuning.Wobble5AmplitudeMax;
            double minScale = 1.0 - TownTuning.Wobble3AmplitudeMax - TownTuning.Wobble5AmplitudeMax;
            double startPerp = 0.5 * mainAvenue.Width + TownTuning.CampTentEdgeMargin;
            double maxPerp = campOuterBase * maxScale * Math.Sin(TownTuning.CampHalfAngle * DegToRad);
            double minAlong = campInnerBase * minScale * Math.Cos(TownTuning.CampHalfAngle * DegToRad);
            double maxAlong = campOuterBase * maxScale;

            for (double perp = startPerp; perp <= maxPerp; perp += TownTuning.CampTentSpacing)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (double along = minAlong; along <= maxAlong; along += TownTuning.CampTentSpacing)
                    {
                        var p = mainDir * along + sideDir * (side * perp);
                        double r = p.Length;
                        double angle = NormalizeAngle(Math.Atan2(p.Z, p.X) * RadToDeg);
                        double angleOffset = Math.Abs(ShortestAngleDelta(angle, mainAvenue.AngleDegrees));

                        if (angleOffset > TownTuning.CampHalfAngle) continue;

                        double edgeClearance = r * Math.Sin((TownTuning.CampHalfAngle - angleOffset) * DegToRad);
                        if (edgeClearance < TownTuning.CampTentEdgeMargin) continue;

                        double inner = warp(campInnerBase, angle) + TownTuning.CampTentEdgeMargin;
                        double outer = warp(campOuterBase, angle) - TownTuning.CampTentEdgeMargin;
                        if (r >= inner && r <= outer)
                            tents.Add(p);
                    }
                }
            }

            return tents;
        }

        // The centre of the first cell of the pitch grid (in list order) whose four corners are tent spots; without one, half a
        // spacing from the first spot towards the avenue.
        static Point2 FindCampfireSpot(List<Point2> tents, Avenue mainAvenue)
        {
            if (tents.Count == 0) return default;
            double mainRad = mainAvenue.AngleDegrees * DegToRad;
            var along = new Point2(Math.Cos(mainRad), Math.Sin(mainRad)) * TownTuning.CampTentSpacing;
            var side = new Point2(-along.Z, along.X);
            Point2 AwayFromAvenue(Point2 p) => side * Math.Sign(p.X * side.X + p.Z * side.Z);
            bool Pitched(Point2 p) => tents.Exists(t => t.DistanceTo(p) < 0.01);
            foreach (var spot in tents)
            {
                var away = AwayFromAvenue(spot);
                if (Pitched(spot + along) && Pitched(spot + away) && Pitched(spot + along + away))
                    return spot + (along + away) * 0.5;
            }
            return tents[0] - AwayFromAvenue(tents[0]) * 0.5;
        }

        static Point2 PolarPoint(double radius, double angleDegrees)
        {
            double rad = angleDegrees * DegToRad;
            return new Point2(radius * Math.Cos(rad), radius * Math.Sin(rad));
        }

        static double QuadArea(Point2 a, Point2 b, Point2 c, Point2 d) =>
            0.5 * Math.Abs(
                (a.X * b.Z - b.X * a.Z) +
                (b.X * c.Z - c.X * b.Z) +
                (c.X * d.Z - d.X * c.Z) +
                (d.X * a.Z - a.X * d.Z));

        static bool PointInConvexQuad(Point2 p, IReadOnlyList<Point2> q)
        {
            bool hasPos = false, hasNeg = false;
            for (int i = 0; i < 4; i++)
            {
                Point2 a = q[i];
                Point2 b = q[(i + 1) & 3];
                double cross = (b.X - a.X) * (p.Z - a.Z) - (b.Z - a.Z) * (p.X - a.X);
                if (cross > GeometryEpsilon) hasPos = true;
                else if (cross < -GeometryEpsilon) hasNeg = true;
                if (hasPos && hasNeg) return false;
            }
            return true;
        }

        static double PositiveMod(double value, double modulus)
        {
            double r = value % modulus;
            return r < 0.0 ? r + modulus : r;
        }

        static double NormalizeAngle(double angleDegrees) => PositiveMod(angleDegrees, 360.0);

        // Signed shortest delta from 'fromDeg' to 'toDeg' in (-180, 180].
        static double ShortestAngleDelta(double fromDeg, double toDeg)
        {
            double d = NormalizeAngle(toDeg - fromDeg);
            if (d > 180.0) d -= 360.0;
            return d;
        }
    }
}

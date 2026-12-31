using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class TownPlanTests
    {
        const int SeedStart = 1;
        const int SeedEnd = 30;
        const double DegToRad = Math.PI / 180.0;
        const double RadToDeg = 180.0 / Math.PI;

        static IEnumerable<int> AllSeeds() => Enumerable.Range(SeedStart, SeedEnd - SeedStart + 1);

        [Test]
        public void SameSeedIsIdenticalAndDifferentSeedsVaryInAvenues()
        {
            var signatures = new HashSet<string>();

            foreach (int seed in AllSeeds())
            {
                var a = TownPlan.Generate(seed);
                var b = TownPlan.Generate(seed);

                Assert.AreEqual(a.Avenues.Count, b.Avenues.Count, $"seed {seed}: avenue count");
                for (int i = 0; i < a.Avenues.Count; i++)
                {
                    Assert.AreEqual(a.Avenues[i].AngleDegrees, b.Avenues[i].AngleDegrees, 1e-12, $"seed {seed}: avenue {i} angle");
                    Assert.AreEqual(a.Avenues[i].Width, b.Avenues[i].Width, 1e-12, $"seed {seed}: avenue {i} width");
                    Assert.AreEqual(a.Avenues[i].IsMain, b.Avenues[i].IsMain, $"seed {seed}: avenue {i} isMain");
                }

                Assert.AreEqual(a.Plots.Count, b.Plots.Count, $"seed {seed}: plot count");
                for (int i = 0; i < a.Plots.Count; i++)
                {
                    Assert.AreEqual(a.Plots[i].Id, b.Plots[i].Id);
                    for (int c = 0; c < 4; c++)
                    {
                        Assert.AreEqual(a.Plots[i].Corners[c].X, b.Plots[i].Corners[c].X, 1e-12);
                        Assert.AreEqual(a.Plots[i].Corners[c].Z, b.Plots[i].Corners[c].Z, 1e-12);
                    }
                }

                string sig = a.Avenues.Count + ":" + string.Join(",", a.Avenues.Select(av => av.AngleDegrees.ToString("F4")));
                signatures.Add(sig);
            }

            Assert.Greater(signatures.Count, 20, "different seeds must vary in avenue count or angles");
            var s1 = TownPlan.Generate(1);
            var s2 = TownPlan.Generate(2);
            bool differs = s1.Avenues.Count != s2.Avenues.Count
                || Enumerable.Range(0, s1.Avenues.Count).Any(i => Math.Abs(s1.Avenues[i].AngleDegrees - s2.Avenues[i].AngleDegrees) > 1e-6);
            Assert.IsTrue(differs, "seed 1 and seed 2 must differ in avenue count or angles");
        }

        [Test]
        public void AvenuesRespectCountMainAngleWidthsAndMinimumSeparation()
        {
            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);
                Assert.That(plan.Avenues.Count, Is.InRange(TownTuning.AvenueCountMin, TownTuning.AvenueCountMax), $"seed {seed}");
                Assert.AreEqual(1, plan.Avenues.Count(av => av.IsMain), $"seed {seed}: one main avenue");
                Assert.AreEqual(TownTuning.MainAvenueAngle, plan.MainAvenue.AngleDegrees, 1e-9, $"seed {seed}: main avenue at 270");
                Assert.That(plan.MainAvenue.Width, Is.InRange(TownTuning.MainAvenueWidthMin, TownTuning.MainAvenueWidthMax), $"seed {seed}");

                foreach (var av in plan.Avenues)
                {
                    if (!av.IsMain)
                        Assert.That(av.Width, Is.InRange(TownTuning.AvenueWidthMin, TownTuning.AvenueWidthMax), $"seed {seed}");
                }

                for (int i = 0; i < plan.Avenues.Count; i++)
                {
                    for (int j = i + 1; j < plan.Avenues.Count; j++)
                    {
                        double sep = AngularDistance(plan.Avenues[i].AngleDegrees, plan.Avenues[j].AngleDegrees);
                        Assert.GreaterOrEqual(sep, TownTuning.MinAvenueSeparationDegrees - 1e-9,
                            $"seed {seed}: avenues {i} and {j} too close ({sep:F2} deg)");
                    }
                }
            }
        }

        [Test]
        public void AllSeedsGenerateAtLeastTwoHundredPlots()
        {
            int min = int.MaxValue;
            int max = int.MinValue;
            long total = 0;
            int seeds = 0;

            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);
                int count = plan.Plots.Count;
                Assert.GreaterOrEqual(count, 200, $"seed {seed}: expected at least 200 plots, got {count}");
                if (count < min) min = count;
                if (count > max) max = count;
                total += count;
                seeds++;
            }

            double avg = (double)total / seeds;
            TestContext.Out.WriteLine($"TownPlan plots over seeds {SeedStart}..{SeedEnd}: min={min}, max={max}, avg={avg:F1}");
        }

        [Test]
        public void AllSeedsGenerateAtLeast246Plots()
        {
            int min = int.MaxValue;
            int max = int.MinValue;
            long total = 0;
            int seeds = 0;

            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);
                int count = plan.Plots.Count;
                Assert.GreaterOrEqual(count, 246, $"seed {seed}: expected at least 246 plots inside the wall, got {count}");
                if (count < min) min = count;
                if (count > max) max = count;
                total += count;
                seeds++;
            }

            double avg = (double)total / seeds;
            TestContext.Out.WriteLine($"TownPlan plots (>=246 check) over seeds {SeedStart}..{SeedEnd}: min={min}, max={max}, avg={avg:F1}");
        }

        [Test]
        public void PlotsNeverOverlapOrEnterPlazaCampOrAvenues()
        {
            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);

                // Verify every plot is convex and stays clear of plaza, camp and every avenue.
                foreach (var plot in plan.Plots)
                {
                    Assert.IsTrue(IsStrictlyConvexQuad(plot.Corners), $"seed {seed}, plot {plot.Id} is not convex");
                    Assert.AreEqual(plot, plan.PlotAt(plot.Centre.X, plot.Centre.Z), $"seed {seed}, plot {plot.Id} centre lookup");

                    var samples = new List<Point2>(5);
                    samples.AddRange(plot.Corners);
                    samples.Add(plot.Centre);

                    foreach (var pt in samples)
                    {
                        double r = pt.Length;
                        Assert.GreaterOrEqual(r, TownTuning.PlazaRadius - 1e-6,
                            $"seed {seed}, plot {plot.Id}: point enters plaza disc (r={r:F3})");

                        if (plot.Band >= TownTuning.CampFromBand)
                        {
                            double ptAngle = NormalizeAngle(Math.Atan2(pt.Z, pt.X) * RadToDeg);
                            double campDist = AngularDistance(ptAngle, TownTuning.MainAvenueAngle);
                            Assert.GreaterOrEqual(campDist, TownTuning.CampHalfAngle - 1e-6,
                                $"seed {seed}, plot {plot.Id}: point enters camp sector (dist={campDist:F2} deg)");
                        }

                        foreach (var av in plan.Avenues)
                        {
                            double rad = av.AngleDegrees * DegToRad;
                            double dirX = Math.Cos(rad), dirZ = Math.Sin(rad);
                            double along = pt.X * dirX + pt.Z * dirZ;
                            if (along > 0.0)
                            {
                                double perp = Math.Abs(-pt.X * dirZ + pt.Z * dirX);
                                Assert.GreaterOrEqual(perp, av.Width * 0.5 - 1e-6,
                                    $"seed {seed}, plot {plot.Id}: point enters avenue at {av.AngleDegrees:F1} deg (perp={perp:F3}, half={av.Width * 0.5:F3})");
                            }
                        }
                    }
                }

                // Separating-axis test on every pair of plots in the same or adjacent bands.
                for (int i = 0; i < plan.Plots.Count; i++)
                {
                    var a = plan.Plots[i];
                    for (int j = i + 1; j < plan.Plots.Count; j++)
                    {
                        var b = plan.Plots[j];
                        if (Math.Abs(a.Band - b.Band) > 1) continue;

                        Assert.IsFalse(QuadsOverlap(a.Corners, b.Corners),
                            $"seed {seed}: plots {a.Id} (band {a.Band}, row {a.Row}) and {b.Id} (band {b.Band}, row {b.Row}) overlap");
                    }
                }
            }
        }

        [Test]
        public void PlotFrontWidthsAndDepthsAreWithinExpectedBounds()
        {
            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);
                foreach (var plot in plan.Plots)
                {
                    Assert.That(plot.FrontWidth, Is.InRange(TownTuning.MinPlotFrontWidth, TownTuning.MaxPlotFrontWidth),
                        $"seed {seed}, plot {plot.Id} FrontWidth={plot.FrontWidth:F3}");

                    double leftDepth = plot.Corners[0].DistanceTo(plot.Corners[3]);
                    double rightDepth = plot.Corners[1].DistanceTo(plot.Corners[2]);
                    Assert.That(leftDepth, Is.InRange(TownTuning.RowDepth * 0.88, TownTuning.RowDepth * 1.12),
                        $"seed {seed}, plot {plot.Id} left depth={leftDepth:F3}");
                    Assert.That(rightDepth, Is.InRange(TownTuning.RowDepth * 0.88, TownTuning.RowDepth * 1.12),
                        $"seed {seed}, plot {plot.Id} right depth={rightDepth:F3}");
                    Assert.Greater(plot.Area, 70.0, $"seed {seed}, plot {plot.Id} area");

                    // Front edge fits the usable plot width with >= 0.5 m per side, and even the narrower inner edge of Row 1 fits every house footprint.
                    double innerWidth = plot.Corners[0].DistanceTo(plot.Corners[1]);
                    double outerWidth = plot.Corners[3].DistanceTo(plot.Corners[2]);
#if UNITY_5_3_OR_NEWER
                    double requiredWidth = 2.0 * Furniture.PlotHalfWidth + 1.0;
                    Assert.GreaterOrEqual(plot.FrontWidth, requiredWidth,
                        $"seed {seed}, plot {plot.Id} front width={plot.FrontWidth:F3} < {requiredWidth:F1}");
#endif
                    Assert.GreaterOrEqual(Math.Min(innerWidth, outerWidth), 13.5,
                        $"seed {seed}, plot {plot.Id} narrow width={Math.Min(innerWidth, outerWidth):F3} < 13.5");
                }
            }
        }

        [Test]
        public void NeighboursAreSymmetricAndMultiPlotBlocksHaveSideNeighbours()
        {
            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);
                foreach (var plot in plan.Plots)
                {
                    Assert.AreEqual(plot.Neighbours.Count, plot.Neighbours.Distinct().Count(), $"seed {seed}, plot {plot.Id}: duplicate neighbours");
                    foreach (int nId in plot.Neighbours)
                    {
                        Assert.AreNotEqual(plot.Id, nId, $"seed {seed}, plot {plot.Id}: self neighbour");
                        var other = plan.Plot(nId);
                        Assert.IsNotNull(other);
                        CollectionAssert.Contains(other.Neighbours, plot.Id,
                            $"seed {seed}: neighbour relation {plot.Id} -> {nId} not symmetric");
                    }
                }

                foreach (var blockGroup in plan.Plots.GroupBy(p => p.Block))
                {
                    var blockPlots = blockGroup.ToList();
                    if (blockPlots.Count <= 1) continue;

                    foreach (var p in blockPlots)
                    {
                        bool hasSideNeighbour = p.Neighbours.Any(nId =>
                        {
                            var n = plan.Plot(nId);
                            return n.Block == p.Block && n.Row == p.Row && n.Band == p.Band;
                        });
                        Assert.IsTrue(hasSideNeighbour,
                            $"seed {seed}, plot {p.Id} in multi-plot block {p.Block} has no side neighbour");
                    }
                }
            }
        }

        [Test]
        public void RouteToGuildEndsOnPlazaEdgeAndStaysOutsideEveryPlot()
        {
            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);
                foreach (var plot in plan.Plots)
                {
                    var route = plan.RouteToGuild(plot.Id);
                    Assert.GreaterOrEqual(route.Count, 2, $"seed {seed}, plot {plot.Id}");

                    var end = route[route.Count - 1];
                    Assert.AreEqual(TownTuning.PlazaRadius, end.Length, 1e-6,
                        $"seed {seed}, plot {plot.Id}: route must end on plaza edge");

                    foreach (var pt in route)
                    {
                        var hit = plan.PlotAt(pt.X, pt.Z);
                        Assert.IsNull(hit, $"seed {seed}, plot {plot.Id}: route point {pt} lies inside plot {hit?.Id}");
                    }
                }

                // Spot-check RouteToGate on the first plot at the plan's gate radius.
                double gateDist = plan.WallRadius(TownTuning.MainAvenueAngle);
                var gateRoute = plan.RouteToGate(plan.Plots[0].Id, gateDist);
                var gateEnd = gateRoute[gateRoute.Count - 1];
                Assert.AreEqual(0.0, gateEnd.X, 1e-6);
                Assert.AreEqual(-gateDist, gateEnd.Z, 1e-6);
                foreach (var pt in gateRoute)
                    Assert.IsNull(plan.PlotAt(pt.X, pt.Z), $"seed {seed}: gate route point {pt} (r {pt.Length:0.0}) lies inside plot {plan.PlotAt(pt.X, pt.Z)?.Id}; gate at {gateDist:0.0}");
            }
        }

        [Test]
        public void OpenBandsGrowsAndPlotsForSaleNeverIncludesClosedBands()
        {
            foreach (int seed in new[] { 1, 7, 15, 30 })
            {
                var plan = TownPlan.Generate(seed);
                Assert.AreEqual(TownTuning.OpenBandsAtStart, plan.OpenBands(0), $"seed {seed}: starts at OpenBandsAtStart");

                var owned = new HashSet<int>();
                int previousOpen = plan.OpenBands(0);
                bool sawBand3 = false;
                bool sawBand4 = false;

                while (true)
                {
                    int open = plan.OpenBands(owned.Count);
                    Assert.GreaterOrEqual(open, previousOpen);
                    Assert.LessOrEqual(open, TownTuning.MaxBands);
                    if (open == 3) sawBand3 = true;
                    if (open == TownTuning.MaxBands) sawBand4 = true;
                    previousOpen = open;

                    var forSale = plan.PlotsForSale(owned);
                    foreach (var p in forSale)
                    {
                        Assert.Less(p.Band, open, $"seed {seed}: plot {p.Id} in closed band {p.Band} (open={open})");
                        Assert.IsFalse(owned.Contains(p.Id));
                    }

                    if (forSale.Count == 0)
                    {
                        Assert.IsTrue(plan.IsFull(owned), $"seed {seed}: must be full when no plots left for sale");
                        Assert.IsTrue(plan.IsFull(owned.Count));
                        break;
                    }

                    Assert.IsFalse(plan.IsFull(owned));
                    owned.Add(forSale[0].Id);
                }

                Assert.IsTrue(sawBand3, $"seed {seed}: open bands passed through 3");
                Assert.IsTrue(sawBand4, $"seed {seed}: open bands reached MaxBands");
                Assert.AreEqual(plan.Plots.Count, owned.Count);
            }
        }

        [Test]
        public void CanMergeAcceptsValidShapesAndRefusesInvalidOnes()
        {
            TownPlan plan = null;
            TownPlot a0 = null, a1 = null, a2 = null, a3 = null, b0 = null, b1 = null;
            foreach (int seed in AllSeeds())
            {
                var candidate = TownPlan.Generate(seed);
                if (TryFindMergeSample(candidate, out a0, out a1, out a2, out a3, out b0, out b1))
                {
                    plan = candidate;
                    break;
                }
            }
            Assert.IsNotNull(plan, "expected to find a 4-by-2 merge sample in seeds 1..30");

            // Valid: 2 in a line (side-by-side and back-to-back).
            Assert.IsTrue(plan.CanMerge(new[] { a0.Id }, a1.Id), "2 side-by-side");
            Assert.IsTrue(plan.CanMerge(new[] { a0.Id }, b0.Id), "2 back-to-back");

            // Valid: 3 in a line and 3 in an L.
            Assert.IsTrue(plan.CanMerge(new[] { a0.Id, a1.Id }, a2.Id), "3 in a line");
            Assert.IsTrue(plan.CanMerge(new[] { a0.Id, a1.Id }, b0.Id), "3 in an L (pair in row 0 + back)");
            Assert.IsTrue(plan.CanMerge(new[] { a0.Id, b0.Id }, a1.Id), "3 in an L (back pair + side)");

            // Valid: 2 x 2 square of 4.
            Assert.IsTrue(plan.CanMerge(new[] { a0.Id, a1.Id, b0.Id }, b1.Id), "2 x 2 square");

            // Invalid: 5th plot, non-neighbour, 4 in a line, empty owned, already owned.
            Assert.IsFalse(plan.CanMerge(new[] { a0.Id, a1.Id, b0.Id, b1.Id }, a2.Id), "5th plot refused");
            Assert.IsFalse(plan.CanMerge(new[] { a0.Id, a1.Id, a2.Id }, a3.Id), "4 in a line refused");
            Assert.IsFalse(plan.CanMerge(Array.Empty<int>(), a0.Id), "empty owned set refused");
            Assert.IsFalse(plan.CanMerge(new[] { a0.Id }, a0.Id), "already owned refused");

            var nonNeighbour = plan.Plots.First(p => p.Id != a0.Id && !a0.Neighbours.Contains(p.Id));
            Assert.IsFalse(plan.CanMerge(new[] { a0.Id }, nonNeighbour.Id), "non-neighbour refused");
        }

        [Test]
        public void PriceMatchesDistrictMultiplierForBandsZeroOneAndTwo()
        {
            var plan = TownPlan.Generate(1);
            var band0 = plan.Plots.First(p => p.Band == 0);
            var band1 = plan.Plots.First(p => p.Band == 1);
            var band2 = plan.Plots.First(p => p.Band == 2);
            var band3 = plan.Plots.First(p => p.Band == 3);

            Assert.AreEqual(District.Noble, band0.District);
            Assert.AreEqual(District.Middle, band1.District);
            Assert.AreEqual(District.Outer, band2.District);
            Assert.AreEqual(District.Outer, band3.District);

            const int BasePrice = 1000;
            Assert.AreEqual(5000, TownPlan.Price(band0, BasePrice));
            Assert.AreEqual(3000, TownPlan.Price(band1, BasePrice));
            Assert.AreEqual(1000, TownPlan.Price(band2, BasePrice));
            Assert.AreEqual(1000, plan.Price(band3.Id, BasePrice));
        }

        [Test]
        public void CampfireSpotIsClearOfEveryTent()
        {
            foreach (int seed in AllSeeds())
            {
                var plan = TownPlan.Generate(seed);
                for (int i = 0; i < plan.TentCapacity; i++)
                    Assert.GreaterOrEqual(plan.CampfireSpot.DistanceTo(plan.TentSpot(i)), 4.0, $"seed {seed}: campfire too close to tent {i}");
            }
        }

        [Test]
        public void CampTentsStayInCampSectorAndStreetsExcludePlotsPlazaAndCamp()
        {
            foreach (int seed in new[] { 1, 5, 12, 25 })
            {
                var plan = TownPlan.Generate(seed);
                Assert.Greater(plan.TentCapacity, 20, $"seed {seed}: camp must fit tents");

                for (int i = 0; i < plan.TentCapacity; i++)
                {
                    var spot = plan.TentSpot(i);
                    Assert.IsNull(plan.PlotAt(spot.X, spot.Z), $"seed {seed}: tent {i} on a plot");
                    Assert.IsFalse(plan.IsStreet(spot.X, spot.Z), $"seed {seed}: tent {i} on street");

                    double angle = NormalizeAngle(Math.Atan2(spot.Z, spot.X) * RadToDeg);
                    Assert.LessOrEqual(AngularDistance(angle, TownTuning.MainAvenueAngle), TownTuning.CampHalfAngle);

                    for (int j = i + 1; j < plan.TentCapacity; j++)
                        Assert.GreaterOrEqual(spot.DistanceTo(plan.TentSpot(j)), TownTuning.CampTentSpacing - 1e-9);
                }

                Assert.IsFalse(plan.IsStreet(0.0, 0.0), "guild centre is plaza, not street");
                Assert.IsFalse(plan.IsStreet(TownTuning.PlazaRadius - 1.0, 0.0), "inside plaza");
                Assert.IsTrue(plan.IsStreet(0.0, -(TownTuning.PlazaRadius + 20.0)), "on main avenue");
                Assert.IsFalse(plan.IsStreet(0.0, -(plan.WallRadius(270.0) + 10.0)), "outside wall");
            }
        }

        static bool TryFindMergeSample(
            TownPlan plan,
            out TownPlot a0, out TownPlot a1, out TownPlot a2, out TownPlot a3,
            out TownPlot b0, out TownPlot b1)
        {
            foreach (var blockGroup in plan.Plots.Where(p => p.Row == 0).GroupBy(p => p.Block))
            {
                var row0 = blockGroup.OrderBy(p => p.Slot).ToList();
                if (row0.Count < 4) continue;

                for (int i = 0; i <= row0.Count - 4; i++)
                {
                    var c0 = row0[i];
                    var c1 = row0[i + 1];
                    var back0 = c0.Neighbours.Select(plan.Plot).Where(p => p.Band == c0.Band && p.Row == 1).ToList();
                    var back1 = c1.Neighbours.Select(plan.Plot).Where(p => p.Band == c1.Band && p.Row == 1).ToList();

                    foreach (var r0 in back0)
                    {
                        foreach (var r1 in back1)
                        {
                            if (r0.Block == r1.Block && r1.Slot == r0.Slot + 1)
                            {
                                a0 = c0;
                                a1 = c1;
                                a2 = row0[i + 2];
                                a3 = row0[i + 3];
                                b0 = r0;
                                b1 = r1;
                                return true;
                            }
                        }
                    }
                }
            }

            a0 = a1 = a2 = a3 = b0 = b1 = null;
            return false;
        }

        static double NormalizeAngle(double angle)
        {
            double r = angle % 360.0;
            return r < 0.0 ? r + 360.0 : r;
        }

        static double AngularDistance(double a, double b)
        {
            double d = Math.Abs(NormalizeAngle(a - b));
            return d > 180.0 ? 360.0 - d : d;
        }

        static bool IsStrictlyConvexQuad(IReadOnlyList<Point2> q)
        {
            int sign = 0;
            for (int i = 0; i < 4; i++)
            {
                Point2 a = q[i];
                Point2 b = q[(i + 1) & 3];
                Point2 c = q[(i + 2) & 3];
                double cross = (b.X - a.X) * (c.Z - b.Z) - (b.Z - a.Z) * (c.X - b.X);
                if (Math.Abs(cross) < 1e-9) return false;
                int s = cross > 0 ? 1 : -1;
                if (sign == 0) sign = s;
                else if (sign != s) return false;
            }
            return true;
        }

        static bool QuadsOverlap(IReadOnlyList<Point2> a, IReadOnlyList<Point2> b) =>
            !HasSeparatingAxis(a, b) && !HasSeparatingAxis(b, a);

        static bool HasSeparatingAxis(IReadOnlyList<Point2> polyA, IReadOnlyList<Point2> polyB)
        {
            const double TouchTolerance = 1e-6;
            for (int i = 0; i < 4; i++)
            {
                Point2 p0 = polyA[i];
                Point2 p1 = polyA[(i + 1) & 3];
                double nx = -(p1.Z - p0.Z);
                double nz = p1.X - p0.X;
                double len = Math.Sqrt(nx * nx + nz * nz);
                if (len < 1e-12) continue;
                nx /= len;
                nz /= len;

                Project(polyA, nx, nz, out double minA, out double maxA);
                Project(polyB, nx, nz, out double minB, out double maxB);
                if (maxA <= minB + TouchTolerance || maxB <= minA + TouchTolerance)
                    return true;
            }
            return false;
        }

        static void Project(IReadOnlyList<Point2> poly, double nx, double nz, out double min, out double max)
        {
            min = max = poly[0].X * nx + poly[0].Z * nz;
            for (int i = 1; i < 4; i++)
            {
                double p = poly[i].X * nx + poly[i].Z * nz;
                if (p < min) min = p;
                if (p > max) max = p;
            }
        }
    }
}

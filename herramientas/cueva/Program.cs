using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AdventurersGuild.Core;

namespace CavePreview
{
    internal static class Program
    {
        const int PixelsPerCell = 8;

        struct Rgb
        {
            public byte R, G, B;
            public Rgb(byte r, byte g, byte b) { R = r; G = g; B = b; }
        }

        static readonly Rgb RockColor = new Rgb(20, 18, 22);
        static readonly Rgb BareFloorColor = new Rgb(150, 140, 125);
        static readonly Rgb WaterColor = new Rgb(60, 110, 190);

        static readonly Rgb FungusColor = new Rgb(75, 185, 145);
        static readonly Rgb CrystalColor = new Rgb(155, 95, 200);
        static readonly Rgb MossColor = new Rgb(80, 120, 65);
        static readonly Rgb RubbleColor = new Rgb(125, 95, 70);

        static readonly Rgb CopperVeinColor = new Rgb(255, 130, 30);
        static readonly Rgb IronVeinColor = new Rgb(145, 215, 255);
        static readonly Rgb CoalRimColor = new Rgb(245, 245, 245);
        static readonly Rgb CoalCoreColor = new Rgb(14, 14, 18);

        static readonly Rgb TubeLineColor = new Rgb(215, 215, 220);
        static readonly Rgb CanyonLineColor = new Rgb(240, 145, 45);
        static readonly Rgb SqueezeLineColor = new Rgb(245, 225, 60);
        static readonly Rgb StreamLineColor = new Rgb(75, 230, 240);

        static readonly Rgb EntranceMarkColor = new Rgb(255, 255, 255);
        static readonly Rgb CombatMarkColor = new Rgb(220, 50, 50);
        static readonly Rgb SafeMarkColor = new Rgb(60, 200, 80);
        static readonly Rgb ChestMarkColor = new Rgb(245, 200, 45);
        static readonly Rgb BossMarkColor = new Rgb(150, 20, 25);
        static readonly Rgb CoreMarkColor = new Rgb(235, 50, 220);

        static readonly Rgb StalagmiteRimColor = new Rgb(60, 56, 65);
        static readonly Rgb StalagmiteDotColor = new Rgb(6, 6, 8);
        static readonly Rgb FallenRocksBarColor = new Rgb(145, 85, 35);
        static readonly Rgb BonesDotColor = new Rgb(245, 245, 240);
        static readonly Rgb WebsXColor = new Rgb(205, 205, 212);
        static readonly Rgb DripPoolDotColor = new Rgb(45, 175, 255);
        static readonly Rgb LedgeTickColor = new Rgb(240, 50, 50);
        static readonly Rgb NarrowBridgeBarColor = new Rgb(70, 240, 240);
        static readonly Rgb TrapSpotSquareColor = new Rgb(250, 220, 40);
        static readonly Rgb PuzzleSpotSquareColor = new Rgb(240, 65, 230);
        static readonly Rgb SecretDoorColor = new Rgb(255, 35, 35);
        static readonly Rgb SecretHintDotColor = new Rgb(255, 235, 45);

        static void Main()
        {
            string outDir = ResolveOutputDir();
            Directory.CreateDirectory(outDir);

            var story = TryLoadStory();
            var specs = new[]
            {
                (rank: Rank.F, difficulty: 1.0),
                (rank: Rank.F, difficulty: 1.3),
                (rank: Rank.C, difficulty: 1.0),
                (rank: Rank.A, difficulty: 1.3),
            };
            var seeds = new[] { 1, 2, 3, 4 };

            var report = new StringBuilder();
            foreach (var (rank, difficulty) in specs)
            {
                int midLevel = Adventurer.MinLevel(rank) + Adventurer.TierSize(rank) / 2;
                var party = PartyProfile.Of(new[]
                {
                    new Adventurer("Aldric", rank) { Class = AdventurerClass.Warrior, Level = midLevel },
                    new Adventurer("Kaede", rank) { Class = AdventurerClass.Sorcerer, Level = midLevel },
                });

                foreach (int seed in seeds)
                {
                    var mission = new Mission($"Cueva {rank}", rank, true, 400, difficulty);
                    var plan = DungeonDirector.Plan(mission, party, seed, story);
                    var map = CaveGenerator.Generate(plan, seed + 7 * (int)rank + (int)(difficulty * 10));

                    string diffText = difficulty.ToString("0.0", CultureInfo.InvariantCulture);
                    string fileName = $"cueva_{rank}_{diffText}_{seed}.png";
                    string pngPath = Path.Combine(outDir, fileName);

                    RenderCavePng(map, pngPath);
                    AppendSummary(report, fileName, plan, map);
                }
            }

            const int maxSecretSearch = 400;
            int secretCavesFound = 0;
            int secretSeedsTried = 0;
            var secretMission = new Mission("Cueva secreta", Rank.C, true, 400, 1.0);
            int secretMidLevel = Adventurer.MinLevel(Rank.C) + Adventurer.TierSize(Rank.C) / 2;
            var secretParty = PartyProfile.Of(new[]
            {
                new Adventurer("Aldric", Rank.C) { Class = AdventurerClass.Warrior, Level = secretMidLevel },
                new Adventurer("Kaede", Rank.C) { Class = AdventurerClass.Sorcerer, Level = secretMidLevel },
            });
            var secretReport = new StringBuilder();
            for (int s = 100; secretCavesFound < 4 && secretSeedsTried < maxSecretSearch; s++)
            {
                secretSeedsTried++;
                var plan = DungeonDirector.Plan(secretMission, secretParty, s, story);
                if (plan.Secrets.Count == 0) continue;

                var map = CaveGenerator.Generate(plan, s + 7 * (int)Rank.C + 10);
                secretCavesFound++;
                string fileName = $"cueva_secreta_{secretCavesFound}_s{s}.png";
                string pngPath = Path.Combine(outDir, fileName);

                RenderCavePng(map, pngPath);
                AppendSummary(secretReport, fileName, plan, map);
            }
            report.AppendLine($"=== Cuevas extra con sala secreta: {secretCavesFound} encontradas probando {secretSeedsTried} semillas desde 100 (límite {maxSecretSearch}) ===");
            report.AppendLine();
            report.Append(secretReport);

            File.WriteAllText(Path.Combine(outDir, "cuevas.txt"), report.ToString(), Encoding.UTF8);
            Console.WriteLine($"Generated {16 + secretCavesFound} cave previews in {outDir} (tried {secretSeedsTried} seeds from 100 for {secretCavesFound} secret caves)");
        }

        static string ResolveOutputDir()
        {
            string fromRepoRoot = Path.Combine("herramientas", "cueva");
            if (Directory.Exists(fromRepoRoot))
                return Path.Combine(fromRepoRoot, "salida");
            return "salida";
        }

        static NarrativeData TryLoadStory()
        {
            string path = Path.Combine("Juego", "Assets", "Resources", "Narrativa.json");
            if (!File.Exists(path)) return null;
            return NarrativeData.Parse(File.ReadAllText(path, Encoding.UTF8));
        }

        static void RenderCavePng(CaveMap map, string pngPath)
        {
            int imgW = map.Width * PixelsPerCell;
            int imgH = map.Height * PixelsPerCell;
            var rgb = new byte[imgW * imgH * 3];

            var (minH, maxH) = WalkableHeightRange(map);
            float hSpan = maxH - minH;

            // Base cells: north is up (z = Height - 1 at py = 0), mouth is at the bottom (z = 0).
            for (int z = 0; z < map.Height; z++)
            {
                int py0 = (map.Height - 1 - z) * PixelsPerCell;
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = map.Cell(x, z);
                    var color = CellColor(cell, map.Biome(x, z));
                    if (cell != CaveCell.Rock)
                    {
                        float t = hSpan > 0.01f ? (map.HeightAt(x, z) - minH) / hSpan : 0.5f;
                        color = ShadeByHeight(color, 0.78f + t * 0.34f);
                        int cid = map.ChamberAt(x, z);
                        if (cid >= 0 && map.Chambers[cid].Secret)
                            color = TintSecretFloor(color);
                    }
                    int px0 = x * PixelsPerCell;
                    for (int dy = 0; dy < PixelsPerCell; dy++)
                    {
                        for (int dx = 0; dx < PixelsPerCell; dx++)
                            SetPixel(rgb, imgW, imgH, px0 + dx, py0 + dy, color);
                    }
                }
            }

            // Secret door cells: bright red squares on the rock cells that open into secret chambers.
            for (int i = 0; i < map.SecretDoors.Count; i++)
            {
                var door = map.SecretDoors[i];
                for (int c = 0; c < door.Cells.Count; c++)
                {
                    var (dx, dz) = door.Cells[c];
                    int px0 = dx * PixelsPerCell;
                    int py0 = (map.Height - 1 - dz) * PixelsPerCell;
                    for (int py = 0; py < PixelsPerCell; py++)
                        for (int px = 0; px < PixelsPerCell; px++)
                            SetPixel(rgb, imgW, imgH, px0 + px, py0 + py, SecretDoorColor);
                }
            }

            // Ore veins on rock walls: copper orange, iron pale blue, coal white-rimmed black.
            for (int i = 0; i < map.Veins.Count; i++)
            {
                var v = map.Veins[i];
                for (int c = 0; c < v.Cells.Count; c++)
                {
                    var (vx, vz) = v.Cells[c];
                    int cx = vx * PixelsPerCell + PixelsPerCell / 2;
                    int cy = (map.Height - 1 - vz) * PixelsPerCell + PixelsPerCell / 2;
                    if (v.Ore == CaveOre.Coal)
                    {
                        DrawSquare(rgb, imgW, imgH, cx, cy, 3, CoalRimColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, CoalCoreColor);
                    }
                    else
                    {
                        var oreColor = v.Ore == CaveOre.Copper ? CopperVeinColor : IronVeinColor;
                        DrawSquare(rgb, imgW, imgH, cx, cy, 2, oreColor);
                    }
                }
            }

            // Passage centre lines: 1 pixel wide, dashed and brightened when Closes.
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (p.CentreLine.Count == 0) continue;

                var lineColor = PassageColor(p.Kind);
                if (p.Closes) lineColor = Brighten(lineColor);

                int stepIndex = 0;
                for (int c = 0; c < p.CentreLine.Count; c++)
                {
                    var cur = p.CentreLine[c];
                    int cx = cur.X * PixelsPerCell + PixelsPerCell / 2;
                    int cy = (map.Height - 1 - cur.Z) * PixelsPerCell + PixelsPerCell / 2;

                    if (c == 0)
                    {
                        if (!p.Closes || (stepIndex / 4) % 2 == 0)
                            SetPixel(rgb, imgW, imgH, cx, cy, lineColor);
                        stepIndex++;
                        continue;
                    }

                    var prev = p.CentreLine[c - 1];
                    int px = prev.X * PixelsPerCell + PixelsPerCell / 2;
                    int py = (map.Height - 1 - prev.Z) * PixelsPerCell + PixelsPerCell / 2;
                    int dx = Math.Sign(cx - px);
                    int dy = Math.Sign(cy - py);

                    while (px != cx || py != cy)
                    {
                        px += dx;
                        py += dy;
                        if (!p.Closes || (stepIndex / 4) % 2 == 0)
                            SetPixel(rgb, imgW, imgH, px, py, lineColor);
                        stepIndex++;
                    }
                }
            }

            // Features along passages and inside large chambers.
            DrawFeatures(map, rgb, imgW, imgH);

            // Chamber centres: 5x5 pixel markers coloured by kind.
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var ch = map.Chambers[i];
                int cx = ch.X * PixelsPerCell + PixelsPerCell / 2;
                int cy = (map.Height - 1 - ch.Z) * PixelsPerCell + PixelsPerCell / 2;

                if (ch.Kind == DungeonRoomKind.Boss)
                {
                    DrawSquare(rgb, imgW, imgH, cx, cy, 2, EntranceMarkColor);
                    DrawSquare(rgb, imgW, imgH, cx, cy, 1, BossMarkColor);
                }
                else
                {
                    DrawSquare(rgb, imgW, imgH, cx, cy, 2, ChamberColor(ch.Kind));
                }
            }

            PngWriter.WriteRgb(pngPath, imgW, imgH, rgb);
        }

        static (float minH, float maxH) WalkableHeightRange(CaveMap map)
        {
            float minH = float.MaxValue;
            float maxH = float.MinValue;
            bool any = false;
            for (int z = 0; z < map.Height; z++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (!map.Walkable(x, z)) continue;
                    float h = map.HeightAt(x, z);
                    if (h < minH) minH = h;
                    if (h > maxH) maxH = h;
                    any = true;
                }
            }
            return any ? (minH, maxH) : (0f, 0f);
        }

        static Rgb ShadeByHeight(Rgb c, float factor) => new Rgb(
            (byte)Math.Clamp((int)Math.Round(c.R * factor), 0, 255),
            (byte)Math.Clamp((int)Math.Round(c.G * factor), 0, 255),
            (byte)Math.Clamp((int)Math.Round(c.B * factor), 0, 255));

        static Rgb TintSecretFloor(Rgb c) => new Rgb(
            (byte)Math.Min(255, c.R + 48),
            (byte)Math.Max(0, c.G - 26),
            (byte)Math.Max(0, c.B - 26));

        static Rgb CellColor(CaveCell cell, CaveBiome biome)
        {
            if (cell == CaveCell.Rock) return RockColor;
            if (cell == CaveCell.Water) return WaterColor;
            switch (biome)
            {
                case CaveBiome.Fungus: return FungusColor;
                case CaveBiome.Crystal: return CrystalColor;
                case CaveBiome.Moss: return MossColor;
                case CaveBiome.Rubble: return RubbleColor;
                default: return BareFloorColor;
            }
        }

        static Rgb PassageColor(PassageKind kind)
        {
            switch (kind)
            {
                case PassageKind.Canyon: return CanyonLineColor;
                case PassageKind.Squeeze: return SqueezeLineColor;
                case PassageKind.Stream: return StreamLineColor;
                default: return TubeLineColor;
            }
        }

        static Rgb ChamberColor(DungeonRoomKind kind)
        {
            switch (kind)
            {
                case DungeonRoomKind.Entrance: return EntranceMarkColor;
                case DungeonRoomKind.Combat: return CombatMarkColor;
                case DungeonRoomKind.Safe: return SafeMarkColor;
                case DungeonRoomKind.Chest: return ChestMarkColor;
                case DungeonRoomKind.Boss: return BossMarkColor;
                case DungeonRoomKind.Core: return CoreMarkColor;
                default: return BareFloorColor;
            }
        }

        static Rgb Brighten(Rgb c) => new Rgb(
            (byte)Math.Min(255, c.R + (255 - c.R) / 2),
            (byte)Math.Min(255, c.G + (255 - c.G) / 2),
            (byte)Math.Min(255, c.B + (255 - c.B) / 2));

        static void DrawSquare(byte[] rgb, int w, int h, int cx, int cy, int half, Rgb color)
        {
            for (int dy = -half; dy <= half; dy++)
                for (int dx = -half; dx <= half; dx++)
                    SetPixel(rgb, w, h, cx + dx, cy + dy, color);
        }

        static void DrawHollowSquare(byte[] rgb, int w, int h, int cx, int cy, int half, Rgb color)
        {
            for (int dy = -half; dy <= half; dy++)
            {
                for (int dx = -half; dx <= half; dx++)
                {
                    if (Math.Abs(dx) == half || Math.Abs(dy) == half)
                        SetPixel(rgb, w, h, cx + dx, cy + dy, color);
                }
            }
        }

        static void DrawBar(byte[] rgb, int w, int h, int cx, int cy, int halfW, int halfH, Rgb color)
        {
            for (int dy = -halfH; dy <= halfH; dy++)
                for (int dx = -halfW; dx <= halfW; dx++)
                    SetPixel(rgb, w, h, cx + dx, cy + dy, color);
        }

        static void DrawCrossX(byte[] rgb, int w, int h, int cx, int cy, int half, Rgb color)
        {
            for (int d = -half; d <= half; d++)
            {
                SetPixel(rgb, w, h, cx + d, cy + d, color);
                SetPixel(rgb, w, h, cx + d, cy - d, color);
            }
        }

        static void DrawTick(byte[] rgb, int w, int h, int cx, int cy, Rgb color)
        {
            for (int d = -2; d <= 2; d++)
            {
                SetPixel(rgb, w, h, cx + d, cy, color);
                SetPixel(rgb, w, h, cx + d, cy + 1, color);
            }
            SetPixel(rgb, w, h, cx + 1, cy - 1, color);
            SetPixel(rgb, w, h, cx + 2, cy - 1, color);
        }

        static void DrawFeatures(CaveMap map, byte[] rgb, int imgW, int imgH)
        {
            for (int i = 0; i < map.Features.Count; i++)
            {
                var f = map.Features[i];
                if (f.Kind == CaveFeatureKind.Alcove) continue; // Alcove is already carved into the map geometry.

                if (f.Kind == CaveFeatureKind.Stalagmites)
                {
                    if (f.Cells.Count > 0)
                    {
                        for (int c = 0; c < f.Cells.Count; c++)
                        {
                            int sx = f.Cells[c].X * PixelsPerCell + PixelsPerCell / 2;
                            int sy = (map.Height - 1 - f.Cells[c].Z) * PixelsPerCell + PixelsPerCell / 2;
                            DrawSquare(rgb, imgW, imgH, sx, sy, 2, StalagmiteRimColor);
                            DrawSquare(rgb, imgW, imgH, sx, sy, 1, StalagmiteDotColor);
                        }
                    }
                    else
                    {
                        int cx = f.X * PixelsPerCell + PixelsPerCell / 2;
                        int cy = (map.Height - 1 - f.Z) * PixelsPerCell + PixelsPerCell / 2;
                        DrawSquare(rgb, imgW, imgH, cx, cy, 2, StalagmiteRimColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, StalagmiteDotColor);
                    }
                    continue;
                }

                if (f.Kind == CaveFeatureKind.FallenRocks || f.Kind == CaveFeatureKind.NarrowBridge)
                {
                    var barColor = f.Kind == CaveFeatureKind.FallenRocks ? FallenRocksBarColor : NarrowBridgeBarColor;
                    if (f.Cells.Count > 0)
                    {
                        for (int c = 0; c < f.Cells.Count; c++)
                        {
                            int bx = f.Cells[c].X * PixelsPerCell + PixelsPerCell / 2;
                            int by = (map.Height - 1 - f.Cells[c].Z) * PixelsPerCell + PixelsPerCell / 2;
                            DrawBar(rgb, imgW, imgH, bx, by, 3, 1, barColor);
                        }
                    }
                    else
                    {
                        int cx = f.X * PixelsPerCell + PixelsPerCell / 2;
                        int cy = (map.Height - 1 - f.Z) * PixelsPerCell + PixelsPerCell / 2;
                        DrawBar(rgb, imgW, imgH, cx, cy, 3, 1, barColor);
                    }
                    continue;
                }

                if (f.Kind == CaveFeatureKind.DripPool)
                {
                    if (f.Cells.Count > 0)
                    {
                        for (int c = 0; c < f.Cells.Count; c++)
                        {
                            int dx = f.Cells[c].X * PixelsPerCell + PixelsPerCell / 2;
                            int dy = (map.Height - 1 - f.Cells[c].Z) * PixelsPerCell + PixelsPerCell / 2;
                            DrawSquare(rgb, imgW, imgH, dx, dy, 1, DripPoolDotColor);
                        }
                    }
                    else
                    {
                        int cx = f.X * PixelsPerCell + PixelsPerCell / 2;
                        int cy = (map.Height - 1 - f.Z) * PixelsPerCell + PixelsPerCell / 2;
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, DripPoolDotColor);
                    }
                    continue;
                }

                int px = f.X * PixelsPerCell + PixelsPerCell / 2;
                int py = (map.Height - 1 - f.Z) * PixelsPerCell + PixelsPerCell / 2;
                switch (f.Kind)
                {
                    case CaveFeatureKind.Bones:
                        DrawSquare(rgb, imgW, imgH, px, py, 1, BonesDotColor);
                        break;
                    case CaveFeatureKind.Webs:
                        DrawCrossX(rgb, imgW, imgH, px, py, 2, WebsXColor);
                        break;
                    case CaveFeatureKind.Ledge:
                        DrawTick(rgb, imgW, imgH, px, py, LedgeTickColor);
                        break;
                    case CaveFeatureKind.TrapSpot:
                        DrawHollowSquare(rgb, imgW, imgH, px, py, 2, TrapSpotSquareColor);
                        break;
                    case CaveFeatureKind.PuzzleSpot:
                        DrawHollowSquare(rgb, imgW, imgH, px, py, 2, PuzzleSpotSquareColor);
                        break;
                    case CaveFeatureKind.SecretHint:
                        DrawSquare(rgb, imgW, imgH, px, py, 2, SecretHintDotColor);
                        break;
                }
            }
        }

        static void SetPixel(byte[] rgb, int w, int h, int x, int y, Rgb c)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            int idx = (y * w + x) * 3;
            rgb[idx] = c.R;
            rgb[idx + 1] = c.G;
            rgb[idx + 2] = c.B;
        }

        static void AppendSummary(StringBuilder sb, string fileName, DungeonPlan plan, CaveMap map)
        {
            var (minH, maxH) = WalkableHeightRange(map);
            int longestPassage = 0;
            for (int i = 0; i < map.Passages.Count; i++)
            {
                if (map.Passages[i].CentreLine.Count > longestPassage)
                    longestPassage = map.Passages[i].CentreLine.Count;
            }
            int walkToBoss = map.MainRouteWalkingDistanceToBoss();

            sb.AppendLine($"=== {fileName} ===");
            sb.AppendLine(plan.Describe());
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "Mapa: {0}x{1} celdas ({2:0.#} m/celda) | diseño: {3} | anchura: {4} | pendiente: {5} | espaciado: {6} | tema: {7} | galerías: {8}\n",
                map.Width, map.Height, map.CellSize, map.Layout, map.Girth, map.Slope, map.Spacing, map.Theme, map.Chambers.FindAll(c => c.OnSpine && c.PlanRoom < 0).Count);
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "Boca: ({0},{1}) | altura: {2:+0.0;-0.0;0.0} m .. {3:+0.0;-0.0;0.0} m | arroyo: {4} | pasaje más largo: {5} celdas | distancia boca->jefe: {6} celdas | reparaciones: {7}\n",
                map.Entrance.X, map.Entrance.Z, minH, maxH, map.HasStream ? "sí" : "no", longestPassage, walkToBoss, map.Repairs);

            var featureCounts = new int[Enum.GetValues(typeof(CaveFeatureKind)).Length];
            for (int i = 0; i < map.Features.Count; i++)
                featureCounts[(int)map.Features[i].Kind]++;
            var featureParts = new List<string>(featureCounts.Length);
            foreach (CaveFeatureKind kind in Enum.GetValues(typeof(CaveFeatureKind)))
                featureParts.Add($"{kind}: {featureCounts[(int)kind]}");
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "Rasgos ({0} en total): {1}\n",
                map.Features.Count, string.Join(", ", featureParts));

            int copperCount = 0, copperUnits = 0;
            int ironCount = 0, ironUnits = 0;
            int coalCount = 0, coalUnits = 0;
            for (int i = 0; i < map.Veins.Count; i++)
            {
                var v = map.Veins[i];
                switch (v.Ore)
                {
                    case CaveOre.Copper: copperCount++; copperUnits += v.Units; break;
                    case CaveOre.Iron: ironCount++; ironUnits += v.Units; break;
                    case CaveOre.Coal: coalCount++; coalUnits += v.Units; break;
                }
            }
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "Vetas ({0} en total): cobre {1} ({2} u), hierro {3} ({4} u), carbón {5} ({6} u)\n",
                map.Veins.Count, copperCount, copperUnits, ironCount, ironUnits, coalCount, coalUnits);

            sb.AppendLine("Cámaras:");
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                var flags = new List<string>();
                if (c.OnSpine) flags.Add("espina");
                if (c.DeadEnd) flags.Add("sin salida");
                if (c.Breakdown) flags.Add("derrumbe");
                if (c.Giant) flags.Add("gigante");
                if (c.Secret) flags.Add("secreta");
                if (c.PlanRoom < 0) flags.Add("extra");
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "  #{0} {1} en ({2},{3}) radio={4:0.0} prof={5:+0.0;-0.0;0.0}m [{6}]\n",
                    c.Id, c.Kind, c.X, c.Z, c.Radius, c.Depth, string.Join(", ", flags));
            }

            var loops = new List<string>();
            var closing = new List<string>();
            sb.AppendLine("Pasajes:");
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                bool isLoop = map.Chambers[p.From].OnSpine && map.Chambers[p.To].OnSpine
                    && Math.Abs(p.To - p.From) > 1;
                if (isLoop) loops.Add($"{p.From}->{p.To}");
                if (p.Closes) closing.Add($"pasaje {i} ({p.From}->{p.To}) emparejado con {p.PairedPassage}");

                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "  [{0}] {1}->{2} {3} largo={4}{5}\n",
                    i, p.From, p.To, p.Kind, p.CentreLine.Count,
                    p.Closes ? $" [CIERRA, par={p.PairedPassage}]" : "");
            }

            sb.AppendLine($"Lazos reales: {(loops.Count > 0 ? string.Join(", ", loops) : "ninguno")}");
            sb.AppendLine($"Bifurcaciones con cierre: {(closing.Count > 0 ? string.Join("; ", closing) : "ninguna")}");

            var roomElites = new List<string>();
            for (int i = 0; i < plan.Rooms.Count; i++)
            {
                var r = plan.Rooms[i];
                for (int j = 0; j < r.Enemies.Count; j++)
                {
                    var e = r.Enemies[j];
                    if (e.Elite != EliteKind.None)
                        roomElites.Add($"sala {r.Index} ({r.Kind}): {e.Species} {e.Elite} ({e.Weapon}/{e.Element})");
                }
            }
            sb.AppendLine($"Élites en salas: {(roomElites.Count > 0 ? string.Join("; ", roomElites) : "ninguno")}");

            if (map.SecretDoors.Count > 0)
            {
                sb.AppendLine("Secretos en la cueva:");
                for (int i = 0; i < map.SecretDoors.Count; i++)
                {
                    var d = map.SecretDoors[i];
                    var ch = map.Chambers[d.ChamberId];
                    var host = map.Chambers[d.HostChamberId];
                    var doorCells = string.Join(", ", d.Cells.ConvertAll(pt => $"({pt.X},{pt.Z})"));
                    string content = "sin datos";
                    if (ch.SecretIndex >= 0 && ch.SecretIndex < plan.Secrets.Count)
                    {
                        var sr = plan.Secrets[ch.SecretIndex];
                        string rarityText = sr.Loot != null ? sr.Loot.Rarity.ToString() : "ninguno";
                        string eliteText = sr.Enemies.Count > 0
                            ? $"élite {sr.Enemies[0].Species} {sr.Enemies[0].Elite} ({sr.Enemies[0].Weapon}/{sr.Enemies[0].Element})"
                            : "sin élite";
                        content = $"cofre {rarityText}, {eliteText}";
                    }
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "  [{0}] cámara #{1} desde anfitriona #{2} ({3}) | disparador: {4} | pista: {5} en ({6},{7}) | puerta: [{8}] | contenido: {9}\n",
                        i, d.ChamberId, d.HostChamberId, host.Kind, d.Trigger, d.HintKind, d.HintCell.X, d.HintCell.Z, doorCells, content);
                }
            }
            else
            {
                sb.AppendLine("Secretos en la cueva: ninguno");
            }
            sb.AppendLine();
        }
    }
}

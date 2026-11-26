using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AdventurersGuild.Core;
using CavePreview;

namespace ForestPreview
{
    internal static class Program
    {
        const int PixelsPerCell = 8;

        struct Rgb
        {
            public byte R, G, B;
            public Rgb(byte r, byte g, byte b) { R = r; G = g; B = b; }
        }

        static readonly Rgb ThicketColor = new Rgb(28, 62, 32);
        static readonly Rgb WoodsColor = new Rgb(64, 112, 58);
        static readonly Rgb GrassColor = new Rgb(115, 170, 82);
        static readonly Rgb TrailColor = new Rgb(204, 196, 152);
        static readonly Rgb PathColor = new Rgb(162, 126, 82);
        static readonly Rgb ShallowColor = new Rgb(105, 185, 225);
        static readonly Rgb DeepColor = new Rgb(35, 82, 155);
        static readonly Rgb BridgeColor = new Rgb(196, 152, 92);
        static readonly Rgb FieldColor = new Rgb(215, 195, 78);
        static readonly Rgb BuildingColor = new Rgb(148, 64, 48);
        static readonly Rgb FenceColor = new Rgb(84, 52, 28);

        static readonly Rgb TreePropColor = new Rgb(16, 42, 18);
        static readonly Rgb PinePropColor = new Rgb(10, 32, 28);
        static readonly Rgb TrunkDotColor = new Rgb(8, 22, 10);
        static readonly Rgb BushPropColor = new Rgb(54, 102, 42);
        static readonly Rgb RockPropColor = new Rgb(134, 136, 140);
        static readonly Rgb HousePropColor = new Rgb(96, 36, 28);
        static readonly Rgb FencePostColor = new Rgb(48, 26, 12);

        static readonly Rgb OutlineColor = new Rgb(18, 18, 20);
        static readonly Rgb EntranceSpotColor = new Rgb(255, 255, 255);
        static readonly Rgb CampSpotColor = new Rgb(232, 42, 42);
        static readonly Rgb PatrolSpotColor = new Rgb(245, 145, 35);
        static readonly Rgb FarmSpotColor = new Rgb(255, 232, 55);
        static readonly Rgb BridgeOutlineColor = new Rgb(250, 250, 255);
        static readonly Rgb ClearingSpotColor = new Rgb(85, 235, 125);

        static readonly Rgb HerbSpotColor = new Rgb(45, 240, 85);
        static readonly Rgb WoodSpotColor = new Rgb(185, 102, 36);
        static readonly Rgb StoneSpotColor = new Rgb(218, 222, 230);
        static readonly Rgb FishSpotColor = new Rgb(55, 235, 245);
        static readonly Rgb ItemSpotColor = new Rgb(240, 75, 235);

        static void Main()
        {
            string outDir = ResolveOutputDir();
            Directory.CreateDirectory(outDir);

            var lib = LoadErrandLibrary();
            var recipes = lib.Maps
                .Where(m => string.Equals(m.Biome, "forest", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var seeds = new[] { 1, 2, 3 };
            var report = new StringBuilder();
            int count = 0;

            foreach (var recipe in recipes)
            {
                foreach (int seed in seeds)
                {
                    var map = ForestGenerator.Generate(recipe.Provides, seed);
                    string fileName = $"{recipe.Id}_{seed}.png";
                    RenderForestPng(map, Path.Combine(outDir, fileName));
                    AppendSummary(report, fileName, recipe, seed, map);
                    count++;
                }
            }

            File.WriteAllText(Path.Combine(outDir, "bosques.txt"), report.ToString(), Encoding.UTF8);
            Console.WriteLine($"Generated {count} forest previews in {outDir}");
        }

        static string ResolveOutputDir()
        {
            string fromRepoRoot = Path.Combine("herramientas", "bosque");
            if (Directory.Exists(fromRepoRoot))
                return Path.Combine(fromRepoRoot, "salida");
            return "salida";
        }

        static ErrandLibrary LoadErrandLibrary()
        {
            string dir = Path.Combine("Juego", "Assets", "Resources", "Encargos");
            if (!Directory.Exists(dir))
                dir = Path.Combine("..", "..", "Juego", "Assets", "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static void RenderForestPng(ForestMap map, string pngPath)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            int imgW = w * PixelsPerCell, imgH = h * PixelsPerCell;
            var rgb = new byte[imgW * imgH * 3];

            // Base ground cells (north up: z = h - 1 at py = 0).
            for (int z = 0; z < h; z++)
            {
                int py0 = (h - 1 - z) * PixelsPerCell;
                for (int x = 0; x < w; x++)
                {
                    var color = GroundColor(map.At(x, z));
                    int px0 = x * PixelsPerCell;
                    for (int dy = 0; dy < PixelsPerCell; dy++)
                        for (int dx = 0; dx < PixelsPerCell; dx++)
                            SetPixel(rgb, imgW, imgH, px0 + dx, py0 + dy, color);
                }
            }

            // Props layer.
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                int cx = p.X * PixelsPerCell + PixelsPerCell / 2;
                int cy = (h - 1 - p.Z) * PixelsPerCell + PixelsPerCell / 2;
                switch (p.Kind)
                {
                    case ForestPropKind.Tree:
                        DrawCircle(rgb, imgW, imgH, cx, cy, 4, TreePropColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, TrunkDotColor);
                        break;
                    case ForestPropKind.Pine:
                        DrawDiamond(rgb, imgW, imgH, cx, cy, 5, PinePropColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, TrunkDotColor);
                        break;
                    case ForestPropKind.Bush:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, BushPropColor);
                        break;
                    case ForestPropKind.Rock:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 2, RockPropColor);
                        break;
                    case ForestPropKind.House:
                        DrawHollowSquare(rgb, imgW, imgH, cx, cy, 3, HousePropColor);
                        break;
                    case ForestPropKind.FencePost:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, FencePostColor);
                        break;
                }
            }

            // Spots layer: resource dots first, landmark squares on top.
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                if (!IsResourceSpot(s.Kind)) continue;
                int cx = s.X * PixelsPerCell + PixelsPerCell / 2;
                int cy = (h - 1 - s.Z) * PixelsPerCell + PixelsPerCell / 2;
                DrawSquare(rgb, imgW, imgH, cx, cy, 2, OutlineColor);
                DrawSquare(rgb, imgW, imgH, cx, cy, 1, ResourceColor(s.Kind));
            }

            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                if (IsResourceSpot(s.Kind)) continue;
                int cx = s.X * PixelsPerCell + PixelsPerCell / 2;
                int cy = (h - 1 - s.Z) * PixelsPerCell + PixelsPerCell / 2;
                switch (s.Kind)
                {
                    case ForestSpotKind.Entrance:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 4, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 3, EntranceSpotColor);
                        break;
                    case ForestSpotKind.Camp:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 4, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 3, CampSpotColor);
                        break;
                    case ForestSpotKind.Patrol:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 4, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 3, PatrolSpotColor);
                        break;
                    case ForestSpotKind.Farm:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 4, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 3, FarmSpotColor);
                        break;
                    case ForestSpotKind.Bridge:
                        DrawHollowSquare(rgb, imgW, imgH, cx, cy, 4, OutlineColor);
                        DrawHollowSquare(rgb, imgW, imgH, cx, cy, 3, BridgeOutlineColor);
                        break;
                    case ForestSpotKind.Clearing:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 4, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 3, ClearingSpotColor);
                        break;
                }
            }

            PngWriter.WriteRgb(pngPath, imgW, imgH, rgb);
        }

        static void AppendSummary(StringBuilder sb, string fileName, ErrandMap recipe, int seed, ForestMap map)
        {
            int walkable = 0, woods = 0;
            for (int i = 0; i < map.Nav.Cells.Length; i++)
            {
                if (map.Nav.Cells[i] != CaveCell.Rock) walkable++;
                if (map.Ground[i] == ForestGround.Woods) woods++;
            }
            float pct = 100f * walkable / map.Nav.Cells.Length;

            var flow = new CaveFlow(map.Nav, map.Nav.Entrance.X, map.Nav.Entrance.Z, map.Nav.Cells.Length);
            var camp = map.SpotsOf(ForestSpotKind.Camp)[0];
            int campDist = flow.DistanceAt(camp.X, camp.Z);

            sb.AppendLine($"{fileName} | recipe={recipe.Id} seed={seed} tags=[{string.Join(",", recipe.Provides)}]");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  walkable={0:0.0}% woods={1} campDist={2} props={3} chambers={4}",
                pct, woods, campDist, map.Props.Count, map.Nav.Chambers.Count));

            var counts = new List<string>();
            foreach (ForestSpotKind kind in Enum.GetValues(typeof(ForestSpotKind)))
            {
                int n = map.SpotsOf(kind).Count;
                if (n > 0) counts.Add($"{kind}={n}");
            }
            sb.AppendLine($"  spots: {string.Join(", ", counts)}");
        }

        static bool IsResourceSpot(ForestSpotKind kind) =>
            kind == ForestSpotKind.Herb || kind == ForestSpotKind.Wood || kind == ForestSpotKind.Stone
            || kind == ForestSpotKind.Fish || kind == ForestSpotKind.Item;

        static Rgb GroundColor(ForestGround g)
        {
            switch (g)
            {
                case ForestGround.Grass: return GrassColor;
                case ForestGround.Woods: return WoodsColor;
                case ForestGround.Trail: return TrailColor;
                case ForestGround.Path: return PathColor;
                case ForestGround.Shallow: return ShallowColor;
                case ForestGround.Deep: return DeepColor;
                case ForestGround.Bridge: return BridgeColor;
                case ForestGround.Field: return FieldColor;
                case ForestGround.Building: return BuildingColor;
                case ForestGround.Fence: return FenceColor;
                default: return ThicketColor;
            }
        }

        static Rgb ResourceColor(ForestSpotKind k)
        {
            switch (k)
            {
                case ForestSpotKind.Herb: return HerbSpotColor;
                case ForestSpotKind.Wood: return WoodSpotColor;
                case ForestSpotKind.Stone: return StoneSpotColor;
                case ForestSpotKind.Fish: return FishSpotColor;
                default: return ItemSpotColor;
            }
        }

        static void SetPixel(byte[] rgb, int w, int h, int x, int y, Rgb c)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            int i = (y * w + x) * 3;
            rgb[i] = c.R; rgb[i + 1] = c.G; rgb[i + 2] = c.B;
        }

        static void DrawSquare(byte[] rgb, int w, int h, int cx, int cy, int r, Rgb c)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    SetPixel(rgb, w, h, cx + dx, cy + dy, c);
        }

        static void DrawHollowSquare(byte[] rgb, int w, int h, int cx, int cy, int r, Rgb c)
        {
            for (int d = -r; d <= r; d++)
            {
                SetPixel(rgb, w, h, cx + d, cy - r, c);
                SetPixel(rgb, w, h, cx + d, cy + r, c);
                SetPixel(rgb, w, h, cx - r, cy + d, c);
                SetPixel(rgb, w, h, cx + r, cy + d, c);
            }
        }

        static void DrawDiamond(byte[] rgb, int w, int h, int cx, int cy, int r, Rgb c)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (Math.Abs(dx) + Math.Abs(dy) <= r)
                        SetPixel(rgb, w, h, cx + dx, cy + dy, c);
        }

        static void DrawCircle(byte[] rgb, int w, int h, int cx, int cy, int r, Rgb c)
        {
            int r2 = r * r;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r2)
                        SetPixel(rgb, w, h, cx + dx, cy + dy, c);
        }
    }
}

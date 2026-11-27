using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        const string ForestPreviewBiome = "bosque";
        const string MeadowPreviewId = "pradera";
        const int SitePreviewSeed = 1;
        const int ManorMinSpan = 10;
        static readonly string[] ForestSitePreviewTags = { "path", "farm", "trees", "clearing" };
        static readonly string[] ForestLairPreviewTags = { "path", "trees", "rocks", "clearing" };
        static readonly string[] ForestClearingPreviewTags = { "path", "trees", "rocks", "clearing" };
        static readonly string[] MeadowPreviewTags = { "path", "stream", "farm", "ruins", "clearing", "herbs", "rocks" };
        static readonly string[] MeadowSitePreviewTags = { "path", "farm", "ruins", "clearing", "herbs", "rocks" };
        static readonly string[] MeadowLairPreviewTags = { "path", "clearing", "herbs", "rocks" };
        static readonly string[] MeadowClearingPreviewTags = { "path", "clearing", "herbs", "rocks" };

        // Hill shading and 1-metre contour parameters for Relief maps.
        const float ContourIntervalMetres = 1f;
        const float ContourBlend = 0.55f;
        const float HillShadeExaggeration = 1.8f;
        const float HillShadeSunX = -0.55f;
        const float HillShadeSunY = 0.70f;
        const float HillShadeSunZ = 0.45f;
        const float HillShadeAmbient = 0.58f;
        const float HillShadeDiffuse = 0.62f;
        const float HillShadeMin = 0.65f;
        const float HillShadeMax = 1.22f;

        struct Rgb
        {
            public byte R, G, B;
            public Rgb(byte r, byte g, byte b) { R = r; G = g; B = b; }
        }

        static readonly Rgb ThicketColor = new Rgb(28, 62, 32);
        static readonly Rgb WoodsColor = new Rgb(64, 112, 58);
        static readonly Rgb GrassColor = new Rgb(115, 170, 82);
        static readonly Rgb TallGrassColor = new Rgb(146, 166, 56);
        static readonly Rgb CliffColor = new Rgb(106, 98, 90);
        static readonly Rgb ContourLineColor = new Rgb(42, 36, 28);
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
        static readonly Rgb HousePropColor = new Rgb(186, 66, 52);
        static readonly Rgb ManorHousePropColor = new Rgb(154, 42, 42);
        static readonly Rgb CottagePropColor = new Rgb(218, 128, 62);
        static readonly Rgb BarnPropColor = new Rgb(128, 74, 38);
        static readonly Rgb StablePropColor = new Rgb(176, 134, 72);
        static readonly Rgb MillPropColor = new Rgb(238, 228, 198);
        static readonly Rgb MillSailColor = new Rgb(118, 76, 38);
        static readonly Rgb WellPropColor = new Rgb(142, 148, 156);
        static readonly Rgb WellWaterColor = new Rgb(64, 158, 218);
        static readonly Rgb ShedPropColor = new Rgb(152, 114, 82);
        static readonly Rgb WallPieceColor = new Rgb(168, 166, 158);
        static readonly Rgb CharredWallColor = new Rgb(56, 50, 48);
        static readonly Rgb StandingStoneColor = new Rgb(126, 134, 150);
        static readonly Rgb DoorTickColor = new Rgb(250, 238, 180);
        static readonly Rgb FencePostColor = new Rgb(48, 26, 12);

        static readonly Rgb FortWallColor = new Rgb(182, 178, 168);
        static readonly Rgb FortTowerColor = new Rgb(140, 138, 132);
        static readonly Rgb CollapsedTowerColor = new Rgb(108, 104, 98);
        static readonly Rgb RuinedKeepColor = new Rgb(122, 126, 138);
        static readonly Rgb RubbleColor = new Rgb(154, 148, 138);
        static readonly Rgb PalisadeColor = new Rgb(136, 86, 42);
        static readonly Rgb TentColor = new Rgb(216, 184, 118);
        static readonly Rgb LookoutColor = new Rgb(166, 108, 48);
        static readonly Rgb CrateStackColor = new Rgb(188, 138, 76);
        static readonly Rgb CampfireColor = new Rgb(255, 142, 28);
        static readonly Rgb BonfireColor = new Rgb(255, 82, 22);
        static readonly Rgb GoblinHutColor = new Rgb(138, 118, 66);
        static readonly Rgb SpikedStakesColor = new Rgb(92, 58, 30);
        static readonly Rgb BoneTotemColor = new Rgb(228, 220, 194);
        static readonly Rgb CaveOutcropColor = new Rgb(94, 92, 96);
        static readonly Rgb CaveMouthColor = new Rgb(22, 20, 26);
        static readonly Rgb BoulderColor = new Rgb(126, 126, 128);
        static readonly Rgb BonesColor = new Rgb(238, 232, 212);
        static readonly Rgb MausoleumColor = new Rgb(138, 144, 158);
        static readonly Rgb BrokenColumnColor = new Rgb(196, 198, 204);
        static readonly Rgb GraveColor = new Rgb(116, 112, 106);
        static readonly Rgb AltarColor = new Rgb(176, 170, 188);

        static readonly Rgb LogCabinColor = new Rgb(158, 92, 48);
        static readonly Rgb DryingRackColor = new Rgb(192, 144, 88);
        static readonly Rgb WoodpileColor = new Rgb(198, 154, 78);
        static readonly Rgb WoodShedColor = new Rgb(164, 118, 70);
        static readonly Rgb CharcoalMoundColor = new Rgb(76, 68, 62);
        static readonly Rgb LeanToColor = new Rgb(126, 94, 58);
        static readonly Rgb WaysideShrineColor = new Rgb(210, 208, 200);
        static readonly Rgb WreckedWagonColor = new Rgb(176, 112, 50);
        static readonly Rgb WatchtowerColor = new Rgb(186, 126, 44);
        static readonly Rgb ColdCampfireColor = new Rgb(124, 124, 130);
        static readonly Rgb FelledTrunkColor = new Rgb(116, 74, 38);
        static readonly Rgb TreeStumpColor = new Rgb(208, 172, 116);
        static readonly Rgb ChoppingBlockColor = new Rgb(186, 146, 88);
        static readonly Rgb AxeHeadColor = new Rgb(188, 198, 210);
        static readonly Rgb CharcoalSacksColor = new Rgb(92, 82, 70);
        static readonly Rgb FlowerBedColor = new Rgb(246, 208, 56);
        static readonly Rgb BrokenWheelColor = new Rgb(146, 94, 46);
        static readonly Rgb CargoCrateColor = new Rgb(202, 156, 88);
        static readonly Rgb CargoBarrelColor = new Rgb(154, 98, 52);

        const int SmallDecorRadius = 2;
        const int MediumDecorRadius = 3;
        const int TrunkHalfLenPx = 3;
        const int TrunkHalfWidthPx = 1;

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

        // Crypt preview settings and palette.
        static readonly Rarity[] CryptPreviewRarities =
        {
            Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Legendary,
        };
        static readonly int[] CryptPreviewSeeds = { 1, 2 };
        const int CryptSpotOutlineRadius = 3;
        const int CryptSpotInnerRadius = 2;
        const int CryptGuardianOutlineRadius = 4;
        const int CryptGuardianInnerRadius = 3;
        const int CryptHintDotRadius = 2;
        const int CryptStairStepSpacingPx = 2;
        const int CryptPropBorderPx = 1;
        const int CryptSarcophagusLidInsetPx = 3;

        static readonly Rgb CryptWallColor = new Rgb(24, 26, 32);
        static readonly Rgb CryptCorridorColor = new Rgb(106, 108, 116);
        static readonly Rgb CryptNicheColor = new Rgb(76, 72, 68);
        static readonly Rgb CryptRubbleGroundColor = new Rgb(146, 140, 128);
        static readonly Rgb CryptWaterDrainColor = new Rgb(48, 106, 140);
        static readonly Rgb CryptStairsColor = new Rgb(232, 228, 214);
        static readonly Rgb CryptStairsStepColor = new Rgb(118, 114, 106);
        static readonly Rgb CryptDoorColor = new Rgb(184, 122, 54);
        static readonly Rgb CryptSecretDoorColor = new Rgb(214, 72, 232);
        static readonly Rgb CryptSecretHintColor = new Rgb(255, 198, 255);

        static readonly Rgb CryptRoomEntranceColor = new Rgb(142, 166, 188);
        static readonly Rgb CryptRoomNichesColor = new Rgb(134, 126, 114);
        static readonly Rgb CryptRoomOssuaryColor = new Rgb(164, 156, 138);
        static readonly Rgb CryptRoomTrapHallColor = new Rgb(158, 112, 100);
        static readonly Rgb CryptRoomTreasureColor = new Rgb(172, 152, 102);
        static readonly Rgb CryptRoomAntechamberColor = new Rgb(108, 150, 126);
        static readonly Rgb CryptRoomSealedColor = new Rgb(126, 112, 162);
        static readonly Rgb CryptRoomSecretColor = new Rgb(84, 140, 152);
        static readonly Rgb CryptRoomTombColor = new Rgb(148, 102, 126);

        static readonly Rgb CryptColumnColor = new Rgb(56, 60, 70);
        static readonly Rgb CryptColumnCapColor = new Rgb(94, 98, 110);
        static readonly Rgb CryptSarcophagusColor = new Rgb(204, 198, 186);
        static readonly Rgb CryptSarcophagusLidColor = new Rgb(158, 152, 142);
        static readonly Rgb CryptBonesPropColor = new Rgb(238, 232, 210);
        static readonly Rgb CryptRubblePropColor = new Rgb(118, 114, 108);

        static readonly Rgb CryptTrapColor = new Rgb(255, 162, 24);
        static readonly Rgb CryptChestColor = new Rgb(255, 224, 48);
        static readonly Rgb CryptSarcophagusChestColor = new Rgb(255, 190, 28);
        static readonly Rgb CryptNoteColor = new Rgb(118, 244, 255);
        static readonly Rgb CryptZombieColor = new Rgb(176, 62, 62);
        static readonly Rgb CryptSkeletonColor = new Rgb(236, 48, 48);
        static readonly Rgb CryptArcherColor = new Rgb(248, 104, 52);
        static readonly Rgb CryptSpecterColor = new Rgb(138, 118, 255);
        static readonly Rgb CryptGuardianColor = new Rgb(255, 112, 24);
        static readonly Rgb CryptGreaterGuardianColor = new Rgb(255, 58, 154);
        static readonly Rgb CryptBossColor = new Rgb(255, 22, 92);
        static readonly Rgb CryptBossCoreColor = new Rgb(255, 255, 255);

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

            int meadowCount = 0;
            foreach (int seed in seeds)
            {
                // Water is optional: only the first preview has the stream.
                var tags = seed == seeds[0] ? MeadowPreviewTags : MeadowPreviewTags.Where(t => t != "stream").ToArray();
                var sw = Stopwatch.StartNew();
                var meadow = MeadowGenerator.Generate(tags, seed, out bool valid, out int attempts);
                sw.Stop();
                string fileName = $"{MeadowPreviewId}_{seed}.png";
                RenderForestPng(meadow, Path.Combine(outDir, fileName));
                string summaryLine = AppendMeadowSummary(report, fileName, tags, seed, meadow, valid, attempts, sw.ElapsedMilliseconds);
                Console.WriteLine(summaryLine);
                meadowCount++;
            }

            int siteCount = 0;
            var allFarmSites = (FarmSiteKind[])Enum.GetValues(typeof(FarmSiteKind));
            foreach (var site in allFarmSites)
            {
                string slug = SiteCatalog.SiteSlug(site);

                var forestSiteMap = ForestGenerator.Generate(ForestSitePreviewTags, SitePreviewSeed, site);
                string forestFile = $"sitio_{ForestPreviewBiome}_{slug}.png";
                RenderForestPng(forestSiteMap, Path.Combine(outDir, forestFile));
                AppendSiteSummary(report, forestFile, ForestPreviewBiome, slug, ForestSitePreviewTags, SitePreviewSeed, forestSiteMap);
                siteCount++;

                var sw = Stopwatch.StartNew();
                var meadowSiteMap = MeadowGenerator.Generate(MeadowSitePreviewTags, SitePreviewSeed, out bool valid, out int attempts, site);
                sw.Stop();
                string meadowFile = $"sitio_{MeadowPreviewId}_{slug}.png";
                RenderForestPng(meadowSiteMap, Path.Combine(outDir, meadowFile));
                string summaryLine = AppendMeadowSummary(report, meadowFile, MeadowSitePreviewTags, SitePreviewSeed, meadowSiteMap, valid, attempts, sw.ElapsedMilliseconds);
                Console.WriteLine(summaryLine);
                siteCount++;
            }

            int lairCount = 0;
            var allLairs = (LairSiteKind[])Enum.GetValues(typeof(LairSiteKind));
            foreach (var lair in allLairs)
            {
                string slug = SiteCatalog.LairSlug(lair);

                var forestLairMap = ForestGenerator.Generate(ForestLairPreviewTags, SitePreviewSeed, null, lair);
                string forestFile = $"guarida_{ForestPreviewBiome}_{slug}.png";
                RenderForestPng(forestLairMap, Path.Combine(outDir, forestFile));
                AppendSiteSummary(report, forestFile, ForestPreviewBiome, slug, ForestLairPreviewTags, SitePreviewSeed, forestLairMap);
                lairCount++;

                var sw = Stopwatch.StartNew();
                var meadowLairMap = MeadowGenerator.Generate(MeadowLairPreviewTags, SitePreviewSeed, out bool valid, out int attempts, null, null, lair);
                sw.Stop();
                string meadowFile = $"guarida_{MeadowPreviewId}_{slug}.png";
                RenderForestPng(meadowLairMap, Path.Combine(outDir, meadowFile));
                string summaryLine = AppendMeadowSummary(report, meadowFile, MeadowLairPreviewTags, SitePreviewSeed, meadowLairMap, valid, attempts, sw.ElapsedMilliseconds);
                Console.WriteLine(summaryLine);
                lairCount++;
            }

            int clearingCount = 0;
            var allClearings = (ClearingSiteKind[])Enum.GetValues(typeof(ClearingSiteKind));
            foreach (var clearing in allClearings)
            {
                string slug = SiteCatalog.ClearingSlug(clearing);

                var forestClearingMap = ForestGenerator.Generate(ForestClearingPreviewTags, SitePreviewSeed, null, null, clearing);
                string forestFile = $"lugar_{ForestPreviewBiome}_{slug}.png";
                RenderForestPng(forestClearingMap, Path.Combine(outDir, forestFile));
                AppendSiteSummary(report, forestFile, ForestPreviewBiome, slug, ForestClearingPreviewTags, SitePreviewSeed, forestClearingMap);
                clearingCount++;

                var sw = Stopwatch.StartNew();
                var meadowClearingMap = MeadowGenerator.Generate(MeadowClearingPreviewTags, SitePreviewSeed, out bool valid, out int attempts, null, null, null, clearing);
                sw.Stop();
                string meadowFile = $"lugar_{MeadowPreviewId}_{slug}.png";
                RenderForestPng(meadowClearingMap, Path.Combine(outDir, meadowFile));
                string summaryLine = AppendMeadowSummary(report, meadowFile, MeadowClearingPreviewTags, SitePreviewSeed, meadowClearingMap, valid, attempts, sw.ElapsedMilliseconds);
                Console.WriteLine(summaryLine);
                clearingCount++;
            }

            int cryptCount = 0;
            foreach (var rarity in CryptPreviewRarities)
            {
                string raritySlug = rarity.ToString().ToLowerInvariant();
                for (int i = 0; i < CryptPreviewSeeds.Length; i++)
                {
                    int seed = CryptPreviewSeeds[i];
                    var sw = Stopwatch.StartNew();
                    var crypt = CryptGenerator.Generate(rarity, seed, out bool valid, out int attempts);
                    sw.Stop();
                    string fileName = $"cripta_{raritySlug}_{i + 1}.png";
                    RenderCryptPng(crypt, Path.Combine(outDir, fileName));
                    string summaryLine = AppendCryptSummary(report, fileName, seed, crypt, valid, attempts, sw.ElapsedMilliseconds);
                    Console.WriteLine(summaryLine);
                    cryptCount++;
                }
            }

            File.WriteAllText(Path.Combine(outDir, "bosques.txt"), report.ToString(), Encoding.UTF8);
            Console.WriteLine($"Generated {count} forest previews, {meadowCount} meadow previews, {siteCount} site previews, {lairCount} lair previews, {clearingCount} clearing previews, and {cryptCount} crypt previews in {outDir}");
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
            if (map.Nav.Relief)
            {
                RenderReliefGround(map, rgb, imgW, imgH);
            }
            else
            {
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
                    case ForestPropKind.Barn:
                    case ForestPropKind.Stable:
                    case ForestPropKind.Mill:
                    case ForestPropKind.Cottage:
                    case ForestPropKind.Well:
                    case ForestPropKind.Shed:
                    case ForestPropKind.WallPiece:
                    case ForestPropKind.StandingStone:
                    case ForestPropKind.FortWall:
                    case ForestPropKind.FortTower:
                    case ForestPropKind.CollapsedTower:
                    case ForestPropKind.RuinedKeep:
                    case ForestPropKind.Palisade:
                    case ForestPropKind.Tent:
                    case ForestPropKind.Lookout:
                    case ForestPropKind.CrateStack:
                    case ForestPropKind.GoblinHut:
                    case ForestPropKind.CaveOutcrop:
                    case ForestPropKind.Boulder:
                    case ForestPropKind.Mausoleum:
                    case ForestPropKind.BrokenColumn:
                    case ForestPropKind.Altar:
                    case ForestPropKind.LogCabin:
                    case ForestPropKind.DryingRack:
                    case ForestPropKind.Woodpile:
                    case ForestPropKind.WoodShed:
                    case ForestPropKind.CharcoalMound:
                    case ForestPropKind.LeanTo:
                    case ForestPropKind.WaysideShrine:
                    case ForestPropKind.WreckedWagon:
                    case ForestPropKind.Watchtower:
                        DrawBuildingProp(rgb, imgW, imgH, h, p);
                        break;
                    case ForestPropKind.FencePost:
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, FencePostColor);
                        break;
                    case ForestPropKind.Rubble:
                        DrawSquare(rgb, imgW, imgH, cx, cy, SmallDecorRadius, RubbleColor);
                        break;
                    case ForestPropKind.Campfire:
                        DrawCircle(rgb, imgW, imgH, cx, cy, MediumDecorRadius, OutlineColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, SmallDecorRadius, CampfireColor);
                        break;
                    case ForestPropKind.Bonfire:
                        DrawCircle(rgb, imgW, imgH, cx, cy, 4, OutlineColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, MediumDecorRadius, BonfireColor);
                        break;
                    case ForestPropKind.SpikedStakes:
                        DrawDiamond(rgb, imgW, imgH, cx, cy, MediumDecorRadius, SpikedStakesColor);
                        break;
                    case ForestPropKind.BoneTotem:
                        DrawDiamond(rgb, imgW, imgH, cx, cy, MediumDecorRadius, OutlineColor);
                        DrawDiamond(rgb, imgW, imgH, cx, cy, SmallDecorRadius, BoneTotemColor);
                        break;
                    case ForestPropKind.Bones:
                        DrawSquare(rgb, imgW, imgH, cx, cy, SmallDecorRadius, BonesColor);
                        break;
                    case ForestPropKind.Grave:
                        DrawFilledRect(rgb, imgW, imgH, cx - SmallDecorRadius, cy - MediumDecorRadius, cx + SmallDecorRadius, cy + MediumDecorRadius, GraveColor);
                        DrawRectOutline(rgb, imgW, imgH, cx - SmallDecorRadius, cy - MediumDecorRadius, cx + SmallDecorRadius, cy + MediumDecorRadius, OutlineColor);
                        break;
                    case ForestPropKind.ColdCampfire:
                        DrawCircle(rgb, imgW, imgH, cx, cy, MediumDecorRadius, OutlineColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, SmallDecorRadius, ColdCampfireColor);
                        break;
                    case ForestPropKind.FelledTrunk:
                        DrawFilledRect(rgb, imgW, imgH, cx - TrunkHalfLenPx, cy - TrunkHalfWidthPx, cx + TrunkHalfLenPx, cy + TrunkHalfWidthPx, FelledTrunkColor);
                        DrawRectOutline(rgb, imgW, imgH, cx - TrunkHalfLenPx, cy - TrunkHalfWidthPx, cx + TrunkHalfLenPx, cy + TrunkHalfWidthPx, OutlineColor);
                        break;
                    case ForestPropKind.TreeStump:
                        DrawCircle(rgb, imgW, imgH, cx, cy, SmallDecorRadius, OutlineColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, 1, TreeStumpColor);
                        break;
                    case ForestPropKind.ChoppingBlock:
                        DrawCircle(rgb, imgW, imgH, cx, cy, MediumDecorRadius, OutlineColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, SmallDecorRadius, ChoppingBlockColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, AxeHeadColor);
                        break;
                    case ForestPropKind.CharcoalSacks:
                        DrawCircle(rgb, imgW, imgH, cx, cy, MediumDecorRadius, OutlineColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, SmallDecorRadius, CharcoalSacksColor);
                        break;
                    case ForestPropKind.FlowerBed:
                        DrawDiamond(rgb, imgW, imgH, cx, cy, MediumDecorRadius, OutlineColor);
                        DrawDiamond(rgb, imgW, imgH, cx, cy, SmallDecorRadius, FlowerBedColor);
                        break;
                    case ForestPropKind.BrokenWheel:
                        DrawCircle(rgb, imgW, imgH, cx, cy, MediumDecorRadius, BrokenWheelColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, 1, OutlineColor);
                        break;
                    case ForestPropKind.CargoCrate:
                        DrawSquare(rgb, imgW, imgH, cx, cy, SmallDecorRadius, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, CargoCrateColor);
                        break;
                    case ForestPropKind.CargoBarrel:
                        DrawCircle(rgb, imgW, imgH, cx, cy, SmallDecorRadius, OutlineColor);
                        DrawCircle(rgb, imgW, imgH, cx, cy, 1, CargoBarrelColor);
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

            string siteInfo = FormatSiteInfo(map);
            sb.AppendLine($"{fileName} | recipe={recipe.Id} seed={seed} tags=[{string.Join(",", recipe.Provides)}]{siteInfo}");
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

        static void AppendSiteSummary(StringBuilder sb, string fileName, string biome, string slug, string[] tags, int seed, ForestMap map)
        {
            int walkable = 0, buildingCells = 0;
            for (int i = 0; i < map.Nav.Cells.Length; i++)
            {
                if (map.Nav.Cells[i] != CaveCell.Rock) walkable++;
                if (map.Ground[i] == ForestGround.Building) buildingCells++;
            }
            float pct = 100f * walkable / map.Nav.Cells.Length;
            string siteInfo = FormatSiteInfo(map);
            sb.AppendLine($"{fileName} | biome={biome} forced={slug} seed={seed} tags=[{string.Join(",", tags)}]{siteInfo}");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  walkable={0:0.0}% buildingCells={1} props={2}",
                pct, buildingCells, map.Props.Count));
        }

        static string FormatSiteInfo(ForestMap map)
        {
            string s = "";
            if (map.FarmSite.HasValue) s += $" site={SiteCatalog.SiteSlug(map.FarmSite.Value)}";
            if (map.RuinsSite.HasValue) s += $" ruins={SiteCatalog.RuinsSlug(map.RuinsSite.Value)}";
            if (map.LairSite.HasValue) s += $" lair={SiteCatalog.LairSlug(map.LairSite.Value)}";
            if (map.ClearingSite.HasValue) s += $" clearing={SiteCatalog.ClearingSlug(map.ClearingSite.Value)}";
            return s;
        }

        static void RenderReliefGround(ForestMap map, byte[] rgb, int imgW, int imgH)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            var heights = new float[imgW * imgH];
            float halfCellPx = (PixelsPerCell - 1) * 0.5f;

            for (int py = 0; py < imgH; py++)
            {
                float gz = (h - 1) - (py - halfCellPx) / PixelsPerCell;
                float wz = (gz - nav.Entrance.Z) * nav.CellSize;
                int row = py * imgW;
                for (int px = 0; px < imgW; px++)
                {
                    float gx = (px - halfCellPx) / PixelsPerCell;
                    float wx = (gx - nav.Entrance.X) * nav.CellSize;
                    heights[row + px] = Relief.GroundHeight(nav, wx, wz);
                }
            }

            float sunLen = (float)Math.Sqrt(HillShadeSunX * HillShadeSunX + HillShadeSunY * HillShadeSunY + HillShadeSunZ * HillShadeSunZ);
            float sx = HillShadeSunX / sunLen, sy = HillShadeSunY / sunLen, sz = HillShadeSunZ / sunLen;
            float twoPxMetres = 2f * nav.CellSize / PixelsPerCell;

            for (int py = 0; py < imgH; py++)
            {
                int cellZ = h - 1 - (py / PixelsPerCell);
                int pyUp = py > 0 ? py - 1 : 0;
                int pyDown = py + 1 < imgH ? py + 1 : imgH - 1;
                int row = py * imgW;

                for (int px = 0; px < imgW; px++)
                {
                    int cellX = px / PixelsPerCell;
                    var g = map.At(cellX, cellZ);
                    var col = GroundColor(g);

                    if (g != ForestGround.Shallow && g != ForestGround.Deep)
                    {
                        int pxL = px > 0 ? px - 1 : 0;
                        int pxR = px + 1 < imgW ? px + 1 : imgW - 1;
                        float dhdX = (heights[row + pxR] - heights[row + pxL]) / twoPxMetres * HillShadeExaggeration;
                        float dhdZ = (heights[pyUp * imgW + px] - heights[pyDown * imgW + px]) / twoPxMetres * HillShadeExaggeration;
                        float nx = -dhdX, ny = 1f, nz = -dhdZ;
                        float nLen = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                        float dot = (nx * sx + ny * sy + nz * sz) / nLen;
                        float shade = HillShadeAmbient + HillShadeDiffuse * dot;
                        if (shade < HillShadeMin) shade = HillShadeMin;
                        else if (shade > HillShadeMax) shade = HillShadeMax;
                        col = ScaleColor(col, shade);

                        int band = (int)Math.Floor(heights[row + px] / ContourIntervalMetres);
                        bool contour = (px + 1 < imgW && (int)Math.Floor(heights[row + px + 1] / ContourIntervalMetres) != band)
                            || (py + 1 < imgH && (int)Math.Floor(heights[(py + 1) * imgW + px] / ContourIntervalMetres) != band);
                        if (contour) col = BlendColor(col, ContourLineColor, ContourBlend);
                    }

                    SetPixel(rgb, imgW, imgH, px, py, col);
                }
            }
        }

        static string AppendMeadowSummary(StringBuilder sb, string fileName, string[] tags, int seed, ForestMap map,
            bool valid, int attempts, long elapsedMs)
        {
            int walkable = 0, tallGrass = 0;
            for (int i = 0; i < map.Nav.Cells.Length; i++)
            {
                if (map.Nav.Cells[i] != CaveCell.Rock) walkable++;
                if (map.Ground[i] == ForestGround.TallGrass) tallGrass++;
            }
            float walkPct = 100f * walkable / map.Nav.Cells.Length;
            float tgPct = walkable > 0 ? 100f * tallGrass / walkable : 0f;
            Relief.WalkableHeightBounds(map.Nav, out float minH, out float maxH);
            float heightRange = maxH - minH;

            var flow = new CaveFlow(map.Nav, map.Nav.Entrance.X, map.Nav.Entrance.Z, map.Nav.Cells.Length);
            var camp = map.SpotsOf(ForestSpotKind.Camp)[0];
            int campDist = flow.DistanceAt(camp.X, camp.Z);

            string siteInfo = FormatSiteInfo(map);
            string summaryLine = string.Format(CultureInfo.InvariantCulture,
                "{0}: heightRange={1:0.00}m ({2:0.0}..{3:0.0}m) walkable={4:0.0}% campDist={5} tallGrass={6:0.0}% props={7}{8} valid={9} attempts={10} time={11}ms",
                fileName, heightRange, minH, maxH, walkPct, campDist, tgPct, map.Props.Count, siteInfo, valid, attempts, elapsedMs);

            sb.AppendLine($"{fileName} | recipe={MeadowPreviewId} seed={seed} tags=[{string.Join(",", tags)}]{siteInfo}");
            sb.AppendLine("  " + summaryLine);

            var counts = new List<string>();
            foreach (ForestSpotKind kind in Enum.GetValues(typeof(ForestSpotKind)))
            {
                int n = map.SpotsOf(kind).Count;
                if (n > 0) counts.Add($"{kind}={n}");
            }
            sb.AppendLine($"  spots: {string.Join(", ", counts)}");
            return summaryLine;
        }

        static Rgb ScaleColor(Rgb c, float factor) =>
            new Rgb(ClampByte(c.R * factor), ClampByte(c.G * factor), ClampByte(c.B * factor));

        static Rgb BlendColor(Rgb a, Rgb b, float t) =>
            new Rgb(ClampByte(a.R + (b.R - a.R) * t), ClampByte(a.G + (b.G - a.G) * t), ClampByte(a.B + (b.B - a.B) * t));

        static byte ClampByte(float v) => v <= 0f ? (byte)0 : v >= 255f ? (byte)255 : (byte)Math.Round(v);

        static bool IsResourceSpot(ForestSpotKind kind) =>
            kind == ForestSpotKind.Herb || kind == ForestSpotKind.Wood || kind == ForestSpotKind.Stone
            || kind == ForestSpotKind.Fish || kind == ForestSpotKind.Item;

        static Rgb GroundColor(ForestGround g)
        {
            switch (g)
            {
                case ForestGround.Grass: return GrassColor;
                case ForestGround.TallGrass: return TallGrassColor;
                case ForestGround.Cliff: return CliffColor;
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

        static void DrawBuildingProp(byte[] rgb, int imgW, int imgH, int mapH, ForestProp p)
        {
            SiteCatalog.PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
            int px0 = minX * PixelsPerCell;
            int px1 = (maxX + 1) * PixelsPerCell - 1;
            int py0 = (mapH - 1 - maxZ) * PixelsPerCell;
            int py1 = (mapH - minZ) * PixelsPerCell - 1;
            int cx = (px0 + px1) / 2;
            int cy = (py0 + py1) / 2;

            Rgb fill = BuildingPropColor(p);
            if (p.Kind == ForestPropKind.Mill)
            {
                int r = Math.Min(px1 - px0, py1 - py0) / 2;
                DrawCircle(rgb, imgW, imgH, cx, cy, r, OutlineColor);
                DrawCircle(rgb, imgW, imgH, cx, cy, Math.Max(1, r - 1), fill);
                int arm = r + 2;
                for (int d = -arm; d <= arm; d++)
                {
                    SetPixel(rgb, imgW, imgH, cx + d, cy + d, MillSailColor);
                    SetPixel(rgb, imgW, imgH, cx + d, cy - d, MillSailColor);
                }
            }
            else if (p.Kind == ForestPropKind.Well)
            {
                int r = Math.Min(px1 - px0, py1 - py0) / 2;
                DrawCircle(rgb, imgW, imgH, cx, cy, r, OutlineColor);
                DrawCircle(rgb, imgW, imgH, cx, cy, Math.Max(1, r - 1), fill);
                DrawCircle(rgb, imgW, imgH, cx, cy, Math.Max(1, r / 2), WellWaterColor);
            }
            else if (p.Kind == ForestPropKind.BrokenColumn || p.Kind == ForestPropKind.CharcoalMound)
            {
                int r = Math.Max(2, Math.Min(px1 - px0, py1 - py0) / 2);
                DrawCircle(rgb, imgW, imgH, cx, cy, r, OutlineColor);
                DrawCircle(rgb, imgW, imgH, cx, cy, Math.Max(1, r - 1), fill);
            }
            else if (p.Kind == ForestPropKind.CaveOutcrop)
            {
                DrawFilledRect(rgb, imgW, imgH, px0, py0, px1, py1, fill);
                DrawRectOutline(rgb, imgW, imgH, px0, py0, px1, py1, OutlineColor);
                var facing = SiteCatalog.TurnToFacing(p.Turn);
                int mw = Math.Max(3, (px1 - px0) / 3);
                if (facing == SiteFacing.South) DrawFilledRect(rgb, imgW, imgH, cx - mw / 2, py1 - 4, cx + mw / 2, py1, CaveMouthColor);
                else if (facing == SiteFacing.North) DrawFilledRect(rgb, imgW, imgH, cx - mw / 2, py0, cx + mw / 2, py0 + 4, CaveMouthColor);
                else if (facing == SiteFacing.East) DrawFilledRect(rgb, imgW, imgH, px1 - 4, cy - mw / 2, px1, cy + mw / 2, CaveMouthColor);
                else DrawFilledRect(rgb, imgW, imgH, px0, cy - mw / 2, px0 + 4, cy + mw / 2, CaveMouthColor);
            }
            else
            {
                DrawFilledRect(rgb, imgW, imgH, px0, py0, px1, py1, fill);
                DrawRectOutline(rgb, imgW, imgH, px0, py0, px1, py1, OutlineColor);
            }

            if (SiteCatalog.HasDoor(p.Kind) && p.Kind != ForestPropKind.CaveOutcrop)
            {
                var facing = SiteCatalog.TurnToFacing(p.Turn);
                int dx = cx, dy = cy;
                if (facing == SiteFacing.North) dy = py0;
                else if (facing == SiteFacing.South) dy = py1;
                else if (facing == SiteFacing.East) dx = px1;
                else dx = px0;
                DrawSquare(rgb, imgW, imgH, dx, dy, 1, DoorTickColor);
            }
        }

        static Rgb BuildingPropColor(ForestProp p)
        {
            switch (p.Kind)
            {
                case ForestPropKind.House:
                    return Math.Max(p.Width, p.Depth) >= ManorMinSpan ? ManorHousePropColor : HousePropColor;
                case ForestPropKind.Cottage: return CottagePropColor;
                case ForestPropKind.Barn: return BarnPropColor;
                case ForestPropKind.Stable: return StablePropColor;
                case ForestPropKind.Mill: return MillPropColor;
                case ForestPropKind.Well: return WellPropColor;
                case ForestPropKind.Shed: return ShedPropColor;
                case ForestPropKind.WallPiece: return p.Charred ? CharredWallColor : WallPieceColor;
                case ForestPropKind.StandingStone: return StandingStoneColor;
                case ForestPropKind.FortWall: return FortWallColor;
                case ForestPropKind.FortTower: return FortTowerColor;
                case ForestPropKind.CollapsedTower: return CollapsedTowerColor;
                case ForestPropKind.RuinedKeep: return RuinedKeepColor;
                case ForestPropKind.Palisade: return PalisadeColor;
                case ForestPropKind.Tent: return TentColor;
                case ForestPropKind.Lookout: return LookoutColor;
                case ForestPropKind.CrateStack: return CrateStackColor;
                case ForestPropKind.GoblinHut: return GoblinHutColor;
                case ForestPropKind.CaveOutcrop: return CaveOutcropColor;
                case ForestPropKind.Boulder: return BoulderColor;
                case ForestPropKind.Mausoleum: return MausoleumColor;
                case ForestPropKind.BrokenColumn: return BrokenColumnColor;
                case ForestPropKind.Altar: return AltarColor;
                case ForestPropKind.LogCabin: return LogCabinColor;
                case ForestPropKind.DryingRack: return DryingRackColor;
                case ForestPropKind.Woodpile: return WoodpileColor;
                case ForestPropKind.WoodShed: return WoodShedColor;
                case ForestPropKind.CharcoalMound: return CharcoalMoundColor;
                case ForestPropKind.LeanTo: return LeanToColor;
                case ForestPropKind.WaysideShrine: return WaysideShrineColor;
                case ForestPropKind.WreckedWagon: return WreckedWagonColor;
                case ForestPropKind.Watchtower: return WatchtowerColor;
                default: return BuildingColor;
            }
        }

        static void DrawFilledRect(byte[] rgb, int w, int h, int x0, int y0, int x1, int y1, Rgb c)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    SetPixel(rgb, w, h, x, y, c);
        }

        static void DrawRectOutline(byte[] rgb, int w, int h, int x0, int y0, int x1, int y1, Rgb c)
        {
            for (int x = x0; x <= x1; x++)
            {
                SetPixel(rgb, w, h, x, y0, c);
                SetPixel(rgb, w, h, x, y1, c);
            }
            for (int y = y0; y <= y1; y++)
            {
                SetPixel(rgb, w, h, x0, y, c);
                SetPixel(rgb, w, h, x1, y, c);
            }
        }

        static void DrawCircle(byte[] rgb, int w, int h, int cx, int cy, int r, Rgb c)
        {
            int r2 = r * r;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r2)
                        SetPixel(rgb, w, h, cx + dx, cy + dy, c);
        }

        static void RenderCryptPng(CryptMap map, string pngPath)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            int imgW = w * PixelsPerCell, imgH = h * PixelsPerCell;
            var rgb = new byte[imgW * imgH * 3];

            // Base ground and room-kind floor tints (north up: z = h - 1 at py = 0).
            for (int z = 0; z < h; z++)
            {
                int py0 = (h - 1 - z) * PixelsPerCell;
                for (int x = 0; x < w; x++)
                {
                    int px0 = x * PixelsPerCell;
                    var g = map.At(x, z);
                    Rgb col;
                    if (g == CryptGround.Floor)
                    {
                        int rid = map.RoomAt(x, z);
                        col = rid >= 0 ? CryptRoomFloorColor(map.Rooms[rid].Kind) : CryptCorridorColor;
                    }
                    else
                    {
                        col = CryptGroundColor(g);
                    }

                    DrawFilledRect(rgb, imgW, imgH, px0, py0, px0 + PixelsPerCell - 1, py0 + PixelsPerCell - 1, col);

                    if (g == CryptGround.Stairs)
                    {
                        DrawRectOutline(rgb, imgW, imgH, px0, py0, px0 + PixelsPerCell - 1, py0 + PixelsPerCell - 1, OutlineColor);
                        for (int dy = CryptStairStepSpacingPx; dy < PixelsPerCell - 1; dy += CryptStairStepSpacingPx)
                            DrawFilledRect(rgb, imgW, imgH, px0 + 1, py0 + dy, px0 + PixelsPerCell - 2, py0 + dy, CryptStairsStepColor);
                    }
                    else if (g == CryptGround.Door)
                    {
                        DrawRectOutline(rgb, imgW, imgH, px0, py0, px0 + PixelsPerCell - 1, py0 + PixelsPerCell - 1, OutlineColor);
                    }
                }
            }

            // Secret doors and their host-side hint markers.
            for (int i = 0; i < map.Nav.SecretDoors.Count; i++)
            {
                var sd = map.Nav.SecretDoors[i];
                for (int j = 0; j < sd.Cells.Count; j++)
                {
                    var (sx, sz) = sd.Cells[j];
                    int px0 = sx * PixelsPerCell;
                    int py0 = (h - 1 - sz) * PixelsPerCell;
                    DrawFilledRect(rgb, imgW, imgH, px0, py0, px0 + PixelsPerCell - 1, py0 + PixelsPerCell - 1, CryptSecretDoorColor);
                    DrawRectOutline(rgb, imgW, imgH, px0, py0, px0 + PixelsPerCell - 1, py0 + PixelsPerCell - 1, OutlineColor);
                }

                int hx = sd.HintCell.X * PixelsPerCell + PixelsPerCell / 2;
                int hy = (h - 1 - sd.HintCell.Z) * PixelsPerCell + PixelsPerCell / 2;
                DrawSquare(rgb, imgW, imgH, hx, hy, CryptHintDotRadius, OutlineColor);
                DrawSquare(rgb, imgW, imgH, hx, hy, 1, CryptSecretHintColor);
            }

            // Props layer (columns, sarcophagi, bones, rubble).
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                int px0 = p.X * PixelsPerCell;
                int px1 = (p.X + p.Width) * PixelsPerCell - 1;
                int py0 = (h - (p.Z + p.Depth)) * PixelsPerCell;
                int py1 = (h - p.Z) * PixelsPerCell - 1;
                int cx = (px0 + px1) / 2;
                int cy = (py0 + py1) / 2;

                switch (p.Kind)
                {
                    case CryptPropKind.Column:
                        DrawFilledRect(rgb, imgW, imgH, px0 + CryptPropBorderPx, py0 + CryptPropBorderPx, px1 - CryptPropBorderPx, py1 - CryptPropBorderPx, CryptColumnColor);
                        DrawRectOutline(rgb, imgW, imgH, px0 + CryptPropBorderPx, py0 + CryptPropBorderPx, px1 - CryptPropBorderPx, py1 - CryptPropBorderPx, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, CryptColumnCapColor);
                        break;
                    case CryptPropKind.Sarcophagus:
                        DrawFilledRect(rgb, imgW, imgH, px0 + CryptPropBorderPx, py0 + CryptPropBorderPx, px1 - CryptPropBorderPx, py1 - CryptPropBorderPx, CryptSarcophagusColor);
                        DrawRectOutline(rgb, imgW, imgH, px0 + CryptPropBorderPx, py0 + CryptPropBorderPx, px1 - CryptPropBorderPx, py1 - CryptPropBorderPx, OutlineColor);
                        DrawFilledRect(rgb, imgW, imgH, px0 + CryptSarcophagusLidInsetPx, py0 + CryptSarcophagusLidInsetPx, px1 - CryptSarcophagusLidInsetPx, py1 - CryptSarcophagusLidInsetPx, CryptSarcophagusLidColor);
                        break;
                    case CryptPropKind.Bones:
                        DrawSquare(rgb, imgW, imgH, cx, cy, SmallDecorRadius, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, 1, CryptBonesPropColor);
                        break;
                    case CryptPropKind.Rubble:
                        DrawSquare(rgb, imgW, imgH, cx, cy, SmallDecorRadius, CryptRubblePropColor);
                        break;
                }
            }

            // Spots layer: traps, notes, chests, foes, guardians, and boss.
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                int cx = s.X * PixelsPerCell + PixelsPerCell / 2;
                int cy = (h - 1 - s.Z) * PixelsPerCell + PixelsPerCell / 2;

                switch (s.Kind)
                {
                    case CryptSpotKind.Trap:
                        DrawDiamond(rgb, imgW, imgH, cx, cy, CryptSpotOutlineRadius, OutlineColor);
                        DrawDiamond(rgb, imgW, imgH, cx, cy, CryptSpotInnerRadius, CryptTrapColor);
                        break;
                    case CryptSpotKind.Note:
                        DrawSquare(rgb, imgW, imgH, cx, cy, CryptSpotOutlineRadius, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, CryptSpotInnerRadius, CryptNoteColor);
                        break;
                    case CryptSpotKind.Chest:
                        DrawSquare(rgb, imgW, imgH, cx, cy, CryptSpotOutlineRadius, OutlineColor);
                        DrawSquare(rgb, imgW, imgH, cx, cy, CryptSpotInnerRadius,
                            s.IsSarcophagus ? CryptSarcophagusChestColor : CryptChestColor);
                        break;
                    case CryptSpotKind.Foe:
                        if (s.Foe == CryptFoe.Boss)
                        {
                            DrawSquare(rgb, imgW, imgH, cx, cy, CryptGuardianOutlineRadius, OutlineColor);
                            DrawSquare(rgb, imgW, imgH, cx, cy, CryptGuardianInnerRadius, CryptBossColor);
                            DrawSquare(rgb, imgW, imgH, cx, cy, 1, CryptBossCoreColor);
                        }
                        else if (s.Foe == CryptFoe.Guardian || s.Foe == CryptFoe.GreaterGuardian)
                        {
                            DrawDiamond(rgb, imgW, imgH, cx, cy, CryptGuardianOutlineRadius, OutlineColor);
                            DrawDiamond(rgb, imgW, imgH, cx, cy, CryptGuardianInnerRadius,
                                s.Foe == CryptFoe.GreaterGuardian ? CryptGreaterGuardianColor : CryptGuardianColor);
                        }
                        else
                        {
                            DrawCircle(rgb, imgW, imgH, cx, cy, CryptSpotOutlineRadius, OutlineColor);
                            DrawCircle(rgb, imgW, imgH, cx, cy, CryptSpotInnerRadius, CryptFoeColor(s.Foe));
                        }
                        break;
                }
            }

            PngWriter.WriteRgb(pngPath, imgW, imgH, rgb);
        }

        static string AppendCryptSummary(StringBuilder sb, string fileName, int seed, CryptMap map,
            bool valid, int attempts, long elapsedMs)
        {
            int secretRooms = map.RoomsOf(CryptRoomKind.Secret).Count;
            var foes = map.SpotsOf(CryptSpotKind.Foe);
            int guardians = foes.Count(f => f.Foe == CryptFoe.Guardian || f.Foe == CryptFoe.GreaterGuardian);
            int bosses = foes.Count(f => f.Foe == CryptFoe.Boss);
            int traps = map.SpotsOf(CryptSpotKind.Trap).Count;
            int chests = map.SpotsOf(CryptSpotKind.Chest).Count;
            int notes = map.SpotsOf(CryptSpotKind.Note).Count;

            string summaryLine = string.Format(CultureInfo.InvariantCulture,
                "{0}: rarity={1} seed={2} size={3}x{4} rooms={5}(+{6} secret) corridors={7} loop={8} foes={9}(guardians={10},boss={11}) traps={12} chests={13} notes={14} valid={15} attempts={16} time={17}ms",
                fileName, map.Rarity, seed, map.Nav.Width, map.Nav.Height, map.MainRoomCount, secretRooms,
                map.Corridors.Count, map.HasLoop, foes.Count, guardians, bosses, traps, chests, notes,
                valid, attempts, elapsedMs);
            sb.AppendLine(summaryLine);
            return summaryLine;
        }

        static Rgb CryptGroundColor(CryptGround g)
        {
            switch (g)
            {
                case CryptGround.Floor: return CryptCorridorColor;
                case CryptGround.Niche: return CryptNicheColor;
                case CryptGround.Rubble: return CryptRubbleGroundColor;
                case CryptGround.WaterDrain: return CryptWaterDrainColor;
                case CryptGround.Stairs: return CryptStairsColor;
                case CryptGround.Door: return CryptDoorColor;
                default: return CryptWallColor;
            }
        }

        static Rgb CryptRoomFloorColor(CryptRoomKind kind)
        {
            switch (kind)
            {
                case CryptRoomKind.Entrance: return CryptRoomEntranceColor;
                case CryptRoomKind.Niches: return CryptRoomNichesColor;
                case CryptRoomKind.Ossuary: return CryptRoomOssuaryColor;
                case CryptRoomKind.TrapHall: return CryptRoomTrapHallColor;
                case CryptRoomKind.Treasure: return CryptRoomTreasureColor;
                case CryptRoomKind.Antechamber: return CryptRoomAntechamberColor;
                case CryptRoomKind.SealedChamber: return CryptRoomSealedColor;
                case CryptRoomKind.Secret: return CryptRoomSecretColor;
                case CryptRoomKind.Tomb: return CryptRoomTombColor;
                default: return CryptCorridorColor;
            }
        }

        static Rgb CryptFoeColor(CryptFoe foe)
        {
            switch (foe)
            {
                case CryptFoe.Zombie: return CryptZombieColor;
                case CryptFoe.Skeleton: return CryptSkeletonColor;
                case CryptFoe.SkeletonArcher: return CryptArcherColor;
                case CryptFoe.Specter: return CryptSpecterColor;
                case CryptFoe.Guardian: return CryptGuardianColor;
                case CryptFoe.GreaterGuardian: return CryptGreaterGuardianColor;
                default: return CryptBossColor;
            }
        }
    }
}

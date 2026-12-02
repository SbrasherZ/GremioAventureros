using UnityEngine;

// Catalog of painted underwear sets drawn on HumanBody by Gremio/AnimeToon.
// Every entry is an adult garment with HasBottom = true; indices are saved, so only append at the end.
public static class UnderwearCatalog
{
    // Support levels (decision of 2026-11-23: strings 0.2, bikini 0.4, bra 0.7, corset or tight top 1).
    public const float SupportNone = 0f;
    public const float SupportStrings = 0.2f;
    public const float SupportBikini = 0.4f;
    public const float SupportBra = 0.7f;
    public const float SupportSport = 0.8f;
    public const float SupportFull = 1f;

    // Trim band widths (m).
    public const float ElasticWidth = 0.010f; // standard elastic trim
    public const float ThinElasticWidth = 0.007f; // slim elastic for high-cut and racing suits
    public const float LaceTrimWidth = 0.018f; // geometric lace edging
    public const float PicotWidth = 0.006f; // delicate picot edge
    public const float CordWidth = 0.006f; // bikini tie cord
    public const float MicroCordWidth = 0.004f; // microbikini string cord
    public const float DrawstringWidth = 0.008f; // medieval braies waist drawstring

    // Classic briefs bottom metrics (m relative to crotch, u = |s| / HipHalfWidth).
    public const float ClassicWaistFront = 0.13f;
    public const float ClassicWaistBack = 0.15f;
    public const float ClassicSideHeight = 0.11f;
    public const float ClassicGussetFront = 0.24f;
    public const float ClassicGussetBack = 0.36f;
    public const float ClassicTaperFront = 0.60f;
    public const float ClassicTaperBack = 0.90f;
    public const float ClassicCurveFront = 1.40f;
    public const float ClassicCurveBack = 1.10f;

    // Lace / delicate briefs (slightly sleeker back).
    public const float LaceSideHeight = 0.12f;
    public const float LaceGussetFront = 0.22f;
    public const float LaceGussetBack = 0.30f;
    public const float LaceTaperFront = 0.50f;
    public const float LaceTaperBack = 0.70f;

    // High-cut cheeky satin bottom.
    public const float HighCutWaistFront = 0.16f;
    public const float HighCutWaistBack = 0.17f;
    public const float HighCutSideHeight = 0.16f;
    public const float HighCutGussetFront = 0.20f;
    public const float HighCutGussetBack = 0.18f;
    public const float HighCutTaperFront = 0.40f;
    public const float HighCutTaperBack = 0.45f;
    public const float HighCutCurveFront = 1.10f;
    public const float HighCutCurveBack = 0.75f;

    // Thong with side strings.
    public const float ThongWaistFront = 0.14f;
    public const float ThongWaistBack = 0.155f;
    public const float ThongSideHeight = 0.145f;
    public const float ThongGussetFront = 0.18f;
    public const float ThongGussetBack = 0.06f;
    public const float ThongTaperFront = 0.35f;
    public const float ThongTaperBack = 0.15f;
    public const float ThongCurveFront = 0.95f;
    public const float ThongCurveBack = 0.32f;

    // Culotte (boy shorts: low leg drop, straight leg openings).
    public const float CulotteWaistFront = 0.14f;
    public const float CulotteWaistBack = 0.16f;
    public const float CulotteLegDrop = 0.02f;

    // Fundoshi bottom (front loincloth panel, thong back).
    public const float FundoshiWaistFront = 0.15f;
    public const float FundoshiWaistBack = 0.16f;
    public const float FundoshiSideHeight = 0.145f;
    public const float FundoshiGussetFront = 0.28f;
    public const float FundoshiGussetBack = 0.08f;
    public const float FundoshiTaperFront = 0.10f;
    public const float FundoshiTaperBack = 0.12f;
    public const float FundoshiCurveFront = 0.45f;
    public const float FundoshiCurveBack = 0.30f;

    // Low string bikini bottom.
    public const float BikiniWaistFront = 0.11f;
    public const float BikiniWaistBack = 0.125f;
    public const float BikiniSideHeight = 0.115f;
    public const float BikiniGussetFront = 0.20f;
    public const float BikiniGussetBack = 0.24f;
    public const float BikiniTaperFront = 0.40f;
    public const float BikiniTaperBack = 0.50f;
    public const float BikiniCurveFront = 1.10f;
    public const float BikiniCurveBack = 0.90f;

    // Bandeau bikini bottom.
    public const float BandeauWaistFront = 0.12f;
    public const float BandeauWaistBack = 0.14f;

    // Microbikini bottom.
    public const float MicroWaistFront = 0.095f;
    public const float MicroWaistBack = 0.11f;
    public const float MicroSideHeight = 0.105f;
    public const float MicroGussetFront = 0.13f;
    public const float MicroGussetBack = 0.05f;
    public const float MicroTaperFront = 0.25f;
    public const float MicroTaperBack = 0.10f;
    public const float MicroCurveFront = 0.80f;
    public const float MicroCurveBack = 0.28f;

    // Standard bra cups, band and straps (m).
    public const float BraCupRadius = 0.078f;
    public const float BraCupLower = 0.85f;
    public const float BraCupUpper = 0.85f;
    public const float BraCupDepth = 0.11f;
    public const float BraBandWidth = 0.022f;
    public const float BraStrapWidth = 0.012f;
    public const float SlimStrapWidth = 0.010f;
    public const float WideBandWidth = 0.024f;
    public const float WideBraStrapWidth = 0.013f;
    public const float SatinBandWidth = 0.018f;

    // Bikini triangle top.
    public const float TriCupRadius = 0.068f;
    public const float TriCupLower = 0.75f;
    public const float TriCupUpper = 1.05f;
    public const float TriCupDepth = 0.10f;
    public const float TriBandWidth = 0.008f;
    public const float TriStrapWidth = 0.007f;
    public const float StringTriCupRadius = 0.066f;
    public const float StringTriBandWidth = 0.007f;
    public const float StringTriStrapWidth = 0.006f;

    // Microbikini triangle top.
    public const float MicroCupRadius = 0.048f;
    public const float MicroCupLower = 0.65f;
    public const float MicroCupUpper = 0.95f;
    public const float MicroCupDepth = 0.08f;
    public const float MicroBandWidth = 0.005f;
    public const float MicroStrapWidth = 0.005f;

    // Bandeau and sarashi wrap bands.
    public const float BandeauCupRadius = 0.078f;
    public const float BandeauCupLower = 0.78f;
    public const float BandeauCupUpper = 0.72f;
    public const float SarashiCupRadius = 0.085f;
    public const float SarashiCupLower = 1.15f;
    public const float SarashiCupUpper = 1.05f;

    // Corset and bustier.
    public const float CorsetLowHeight = 0.14f; // reaches down to upper hips
    public const float BustierLowHeight = 0.21f; // shorter, stops around the waist
    public const float CorsetCupUpper = 0.80f;
    public const float BustierCupUpper = 0.78f;
    public const float CorsetBriefWaistFront = 0.12f;
    public const float CorsetBriefWaistBack = 0.14f;

    // Babydoll sheer overlay.
    public const float BabydollHem = -0.02f; // ends just below the crotch on the upper thigh
    public const float BabydollSplit = 0.55f; // front split widens downward to 55% of hip half-width

    // One-piece swimsuits.
    public const float SuitSideHeight = 0.12f;
    public const float SuitNeckFront = 0.05f;
    public const float SuitScoopBack = -0.10f;
    public const float SuitArmholeU = 0.76f;
    public const float SuitStrapWidth = 0.022f;
    public const float SuitStrapOffset = 0.005f;

    public const float CompSideHeight = 0.16f;
    public const float CompNeckFront = 0.08f;
    public const float CompNeckBack = -0.04f;
    public const float CompArmholeU = 0.72f;
    public const float CompStrapWidth = 0.012f;

    // Slingshot swimsuit: uses Suit with ArmholeU tiny (0.06), deep NeckFront/NeckBack (-0.24) and high SideHeight (0.34),
    // leaving only the narrow crotch-to-belly central V and two wide straps running from the crotch V over the nipples to the shoulders.
    public const float SlingshotSideHeight = 0.34f;
    public const float SlingshotGussetFront = 0.20f;
    public const float SlingshotGussetBack = 0.06f;
    public const float SlingshotTaperFront = 0.0f;
    public const float SlingshotTaperBack = 0.10f;
    public const float SlingshotCurveFront = 0.60f;
    public const float SlingshotCurveBack = 0.32f;
    public const float SlingshotNeckFront = -0.24f;
    public const float SlingshotNeckBack = -0.24f;
    public const float SlingshotArmholeU = 0.06f;
    public const float SlingshotStrapWidth = 0.048f;

    // School swimsuits.
    public const float SchoolSideHeight = 0.09f;
    public const float SchoolGussetFront = 0.26f;
    public const float SchoolGussetBack = 0.42f;
    public const float SchoolTaperFront = 0.60f;
    public const float SchoolTaperBack = 1.00f;
    public const float SchoolCurveFront = 1.50f;
    public const float SchoolCurveBack = 1.20f;
    public const float SchoolNeckFront = 0.08f;
    public const float SchoolNeckBack = 0.02f;
    public const float SchoolArmholeU = 0.80f;
    public const float SchoolStrapWidth = 0.028f;
    public const float SchoolFlapHeight = 0.07f;
    public const string SchoolSwimsuitPiece = "banador_escolar"; // 3D cloth (banador_f.py), same cut as the paint
    public const string OldSchoolSwimsuitPiece = "banador_escolar_antiguo"; // + the front flap as a layer over the cloth
    public const string WhiteSchoolSwimsuitPiece = "banador_escolar_blanco";
    public const string OnePieceSwimsuitPiece = "banador_entero";
    public const string CompetitionSwimsuitPiece = "banador_competicion"; // with its trim as a ribbon over the openings
    public const string SlingshotSwimsuitPiece = "banador_slingshot";
    public const string CorsetPiece = "corse"; // satin with its lace trim, back lacing cords and briefs (banador_f.py)
    public const string BustierPiece = "bustier";

    // Men's bottoms (slip, boxer, medieval linen braies).
    public const float MenBriefWaistFront = 0.14f;
    public const float MenBriefWaistBack = 0.16f;
    public const float MenBriefSideHeight = 0.10f;
    public const float MenBriefGussetFront = 0.28f;
    public const float MenBriefGussetBack = 0.40f;
    public const float BoxerWaistFront = 0.15f;
    public const float BoxerWaistBack = 0.17f;
    public const float BoxerLegDrop = 0.12f;
    public const float BraiesWaistFront = 0.16f;
    public const float BraiesWaistBack = 0.18f;
    public const float BraiesLegDrop = 0.35f;

    // Palette colours (matching StockingCatalog / GloveCatalog style).
    static readonly Color Black = new Color(0.075f, 0.075f, 0.085f, 1f);
    static readonly Color CottonWhite = new Color(0.93f, 0.93f, 0.94f, 1f);
    static readonly Color PearlWhite = new Color(0.96f, 0.95f, 0.94f, 1f);
    static readonly Color LinenWhite = new Color(0.92f, 0.90f, 0.85f, 1f);
    static readonly Color UndyedLinen = new Color(0.84f, 0.79f, 0.69f, 1f);
    static readonly Color SoftGrey = new Color(0.56f, 0.57f, 0.61f, 1f);
    static readonly Color Charcoal = new Color(0.22f, 0.23f, 0.26f, 1f);
    static readonly Color PastelPink = new Color(0.97f, 0.72f, 0.82f, 1f);
    static readonly Color HotPink = new Color(0.92f, 0.18f, 0.52f, 1f);
    static readonly Color SkyBlue = new Color(0.52f, 0.78f, 0.95f, 1f);
    static readonly Color RoyalBlue = new Color(0.14f, 0.34f, 0.76f, 1f);
    static readonly Color Navy = new Color(0.11f, 0.15f, 0.30f, 1f);
    static readonly Color SchoolNavy = new Color(0.09f, 0.12f, 0.26f, 1f);
    static readonly Color Crimson = new Color(0.68f, 0.10f, 0.16f, 1f);
    static readonly Color WineRed = new Color(0.42f, 0.07f, 0.13f, 1f);
    static readonly Color Coral = new Color(0.92f, 0.34f, 0.32f, 1f);
    static readonly Color Turquoise = new Color(0.16f, 0.68f, 0.72f, 1f);
    static readonly Color Plum = new Color(0.38f, 0.12f, 0.34f, 1f);

    // Saves store a type by its index here: ONLY APPEND AT THE END, never reorder or remove.
    public static readonly (string Name, UnderwearLook Look)[] All =
    {
        // 0: default plain black set
        ("Básica negra", new UnderwearLook
        {
            Color = Black, Fabric = UnderFabric.Knit, Trim = UnderTrim.Elastic, BandWidth = ElasticWidth,
            HasBottom = true, WaistFront = ClassicWaistFront, WaistBack = ClassicWaistBack, SideHeight = ClassicSideHeight,
            GussetFront = ClassicGussetFront, GussetBack = ClassicGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = BraBandWidth, StrapWidth = BraStrapWidth, BustSupport = SupportBra,
        }),
        // 1: classic white cotton
        ("Clásica blanca", new UnderwearLook
        {
            Color = CottonWhite, Fabric = UnderFabric.Knit, Trim = UnderTrim.Elastic, BandWidth = ElasticWidth,
            HasBottom = true, WaistFront = ClassicWaistFront, WaistBack = ClassicWaistBack, SideHeight = ClassicSideHeight,
            GussetFront = ClassicGussetFront, GussetBack = ClassicGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = BraBandWidth, StrapWidth = BraStrapWidth, BustSupport = SupportBra,
        }),
        // 2: black floral lace (built-in scalloped edges & eyelash fringe)
        ("Encaje negro", new UnderwearLook
        {
            Color = Black, Fabric = UnderFabric.Lace, Trim = UnderTrim.None,
            HasBottom = true, WaistFront = ClassicWaistFront, WaistBack = ClassicWaistBack, SideHeight = LaceSideHeight,
            GussetFront = LaceGussetFront, GussetBack = LaceGussetBack, TaperFront = LaceTaperFront, TaperBack = LaceTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = BraBandWidth, StrapWidth = SlimStrapWidth, BustSupport = SupportBra,
        }),
        // 3: high-cut cheeky satin
        ("Corte alto", new UnderwearLook
        {
            Color = Plum, Fabric = UnderFabric.Satin, Trim = UnderTrim.Elastic, BandWidth = ThinElasticWidth,
            HasBottom = true, WaistFront = HighCutWaistFront, WaistBack = HighCutWaistBack, SideHeight = HighCutSideHeight,
            GussetFront = HighCutGussetFront, GussetBack = HighCutGussetBack, TaperFront = HighCutTaperFront, TaperBack = HighCutTaperBack,
            CurveFront = HighCutCurveFront, CurveBack = HighCutCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = SatinBandWidth, StrapWidth = SlimStrapWidth, BustSupport = SupportBra,
        }),
        // 4: tie-side thong with triangle top
        ("Tanga con lazos", new UnderwearLook
        {
            Color = Crimson, Fabric = UnderFabric.Knit, Trim = UnderTrim.Cord, BandWidth = CordWidth,
            HasBottom = true, WaistFront = ThongWaistFront, WaistBack = ThongWaistBack, SideHeight = ThongSideHeight,
            GussetFront = ThongGussetFront, GussetBack = ThongGussetBack, TaperFront = ThongTaperFront, TaperBack = ThongTaperBack,
            CurveFront = ThongCurveFront, CurveBack = ThongCurveBack,
            TopStyle = UnderTop.Triangle, CupRadius = TriCupRadius, CupLower = TriCupLower, CupUpper = TriCupUpper, CupDepth = TriCupDepth,
            TopBandWidth = TriBandWidth, StrapWidth = TriStrapWidth, Halter = true, BustSupport = SupportBikini,
        }),
        // 5: knit boy shorts (culotte)
        ("Culotte", new UnderwearLook
        {
            Color = SoftGrey, Fabric = UnderFabric.Knit, Trim = UnderTrim.Elastic, BandWidth = ElasticWidth,
            HasBottom = true, WaistFront = CulotteWaistFront, WaistBack = CulotteWaistBack, SideHeight = 0f,
            GussetFront = ClassicGussetFront, GussetBack = ClassicGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = 1f, CurveBack = 1f, LegDrop = CulotteLegDrop,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = WideBandWidth, StrapWidth = WideBraStrapWidth, BustSupport = SupportBra,
        }),
        // 6: pastel pink knit with picot trim
        ("Con volado", new UnderwearLook
        {
            Color = PastelPink, TrimColor = CottonWhite, Fabric = UnderFabric.Knit, Trim = UnderTrim.Picot, BandWidth = PicotWidth,
            HasBottom = true, WaistFront = ClassicWaistFront, WaistBack = ClassicWaistBack, SideHeight = ClassicSideHeight,
            GussetFront = ClassicGussetFront, GussetBack = ClassicGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = BraBandWidth, StrapWidth = SlimStrapWidth, BustSupport = SupportBra,
        }),
        // 7: traditional white linen fundoshi & sarashi chest wrap
        ("Fundoshi y sarashi", new UnderwearLook
        {
            Color = LinenWhite, Fabric = UnderFabric.Linen, Trim = UnderTrim.None,
            HasBottom = true, WaistFront = FundoshiWaistFront, WaistBack = FundoshiWaistBack, SideHeight = FundoshiSideHeight,
            GussetFront = FundoshiGussetFront, GussetBack = FundoshiGussetBack, TaperFront = FundoshiTaperFront, TaperBack = FundoshiTaperBack,
            CurveFront = FundoshiCurveFront, CurveBack = FundoshiCurveBack,
            TopStyle = UnderTop.Sarashi, CupRadius = SarashiCupRadius, CupLower = SarashiCupLower, CupUpper = SarashiCupUpper,
            StrapWidth = 0f, BustSupport = SupportFull,
        }),
        // 8: string bikini (nylon, cord, triangle halter)
        ("Bikini de tiras", new UnderwearLook
        {
            Color = Coral, Fabric = UnderFabric.Nylon, Trim = UnderTrim.Cord, BandWidth = CordWidth,
            HasBottom = true, WaistFront = BikiniWaistFront, WaistBack = BikiniWaistBack, SideHeight = BikiniSideHeight,
            GussetFront = BikiniGussetFront, GussetBack = BikiniGussetBack, TaperFront = BikiniTaperFront, TaperBack = BikiniTaperBack,
            CurveFront = BikiniCurveFront, CurveBack = BikiniCurveBack,
            TopStyle = UnderTop.Triangle, CupRadius = StringTriCupRadius, CupLower = TriCupLower, CupUpper = TriCupUpper, CupDepth = TriCupDepth,
            TopBandWidth = StringTriBandWidth, StrapWidth = StringTriStrapWidth, Halter = true, BustSupport = SupportStrings,
        }),
        // 9: strapless bandeau bikini
        ("Bandeau", new UnderwearLook
        {
            Color = Turquoise, Fabric = UnderFabric.Nylon, Trim = UnderTrim.None,
            HasBottom = true, WaistFront = BandeauWaistFront, WaistBack = BandeauWaistBack, SideHeight = ClassicSideHeight,
            GussetFront = LaceGussetFront, GussetBack = LaceGussetBack, TaperFront = LaceTaperFront, TaperBack = LaceTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Bandeau, CupRadius = BandeauCupRadius, CupLower = BandeauCupLower, CupUpper = BandeauCupUpper,
            StrapWidth = 0f, BustSupport = SupportBikini,
        }),
        // 10: microbikini
        ("Microbikini", new UnderwearLook
        {
            Color = HotPink, Fabric = UnderFabric.Nylon, Trim = UnderTrim.Cord, BandWidth = MicroCordWidth,
            HasBottom = true, WaistFront = MicroWaistFront, WaistBack = MicroWaistBack, SideHeight = MicroSideHeight,
            GussetFront = MicroGussetFront, GussetBack = MicroGussetBack, TaperFront = MicroTaperFront, TaperBack = MicroTaperBack,
            CurveFront = MicroCurveFront, CurveBack = MicroCurveBack,
            TopStyle = UnderTop.Triangle, CupRadius = MicroCupRadius, CupLower = MicroCupLower, CupUpper = MicroCupUpper, CupDepth = MicroCupDepth,
            TopBandWidth = MicroBandWidth, StrapWidth = MicroStrapWidth, Halter = true, BustSupport = SupportStrings,
        }),
        // 11: shimapan (white knit with light-blue horizontal stripes)
        ("Shimapan", new UnderwearLook
        {
            Color = CottonWhite, Color2 = SkyBlue, TrimColor = CottonWhite,
            Fabric = UnderFabric.Knit, Pattern = UnderPattern.Stripes, Trim = UnderTrim.Elastic, BandWidth = ElasticWidth,
            HasBottom = true, WaistFront = ClassicWaistFront, WaistBack = ClassicWaistBack, SideHeight = ClassicSideHeight,
            GussetFront = ClassicGussetFront, GussetBack = ClassicGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = BraBandWidth, StrapWidth = BraStrapWidth, BustSupport = SupportBra,
        }),
        // 12: white satin with geometric lace trim
        ("Satén blanco", new UnderwearLook
        {
            Color = PearlWhite, TrimColor = CottonWhite, Fabric = UnderFabric.Satin, Trim = UnderTrim.LaceTrim, BandWidth = LaceTrimWidth,
            HasBottom = true, WaistFront = ClassicWaistFront, WaistBack = ClassicWaistBack, SideHeight = LaceSideHeight,
            GussetFront = ClassicGussetFront, GussetBack = ClassicGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = BraBandWidth, StrapWidth = SlimStrapWidth, BustSupport = SupportBra,
        }),
        // 13: black satin corset
        ("Corsé", new UnderwearLook
        {
            Color = Black, Fabric = UnderFabric.Satin, Trim = UnderTrim.LaceTrim, BandWidth = LaceTrimWidth,
            HasBottom = true, WaistFront = CorsetBriefWaistFront, WaistBack = CorsetBriefWaistBack, SideHeight = LaceSideHeight,
            GussetFront = LaceGussetFront, GussetBack = LaceGussetBack, TaperFront = LaceTaperFront, TaperBack = LaceTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Corset, CorsetLow = CorsetLowHeight, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = CorsetCupUpper,
            CupDepth = BraCupDepth, StrapWidth = SlimStrapWidth, BustSupport = SupportFull, Piece = CorsetPiece,
        }),
        // 14: wine-red satin strapless bustier (shorter corset)
        ("Bustier", new UnderwearLook
        {
            Color = WineRed, Fabric = UnderFabric.Satin, Trim = UnderTrim.LaceTrim, BandWidth = LaceTrimWidth,
            HasBottom = true, WaistFront = CorsetBriefWaistFront, WaistBack = CorsetBriefWaistBack, SideHeight = LaceSideHeight,
            GussetFront = LaceGussetFront, GussetBack = LaceGussetBack, TaperFront = LaceTaperFront, TaperBack = LaceTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Corset, CorsetLow = BustierLowHeight, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BustierCupUpper,
            CupDepth = BraCupDepth, StrapWidth = 0f, BustSupport = SupportFull, Piece = BustierPiece,
        }),
        // 15: pink lace babydoll with sheer tulle front-split overlay
        ("Babydoll", new UnderwearLook
        {
            Color = PastelPink, Fabric = UnderFabric.Lace, Trim = UnderTrim.None,
            HasBottom = true, WaistFront = ClassicWaistFront, WaistBack = ClassicWaistBack, SideHeight = LaceSideHeight,
            GussetFront = LaceGussetFront, GussetBack = LaceGussetBack, TaperFront = LaceTaperFront, TaperBack = LaceTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Cups, CupRadius = BraCupRadius, CupLower = BraCupLower, CupUpper = BraCupUpper, CupDepth = BraCupDepth,
            TopBandWidth = BraBandWidth, StrapWidth = SlimStrapWidth,
            OverlayFabric = UnderFabric.Tulle, OverlayColor = PastelPink, OverlayHem = BabydollHem, OverlaySplit = BabydollSplit,
            BustSupport = SupportBra,
        }),
        // 16: navy one-piece swimsuit with scoop back
        ("Bañador entero", new UnderwearLook
        {
            Color = Navy, Fabric = UnderFabric.Nylon, Trim = UnderTrim.None,
            HasBottom = true, SideHeight = SuitSideHeight,
            GussetFront = ClassicGussetFront, GussetBack = ClassicGussetBack, TaperFront = LaceTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.Suit, NeckFront = SuitNeckFront, NeckBack = SuitScoopBack, ArmholeU = SuitArmholeU,
            StrapWidth = SuitStrapWidth, StrapOffset = SuitStrapOffset, BustSupport = SupportBra, Piece = OnePieceSwimsuitPiece,
        }),
        // 17: competition swimsuit (high-cut legs, racerback thin straps)
        ("Bañador de competición", new UnderwearLook
        {
            Color = RoyalBlue, TrimColor = CottonWhite, Fabric = UnderFabric.Nylon, Trim = UnderTrim.Elastic, BandWidth = ThinElasticWidth,
            HasBottom = true, SideHeight = CompSideHeight,
            GussetFront = LaceGussetFront, GussetBack = LaceGussetBack, TaperFront = LaceTaperFront, TaperBack = LaceTaperBack,
            CurveFront = HighCutCurveFront, CurveBack = BikiniCurveBack,
            TopStyle = UnderTop.Suit, NeckFront = CompNeckFront, NeckBack = CompNeckBack, ArmholeU = CompArmholeU,
            StrapWidth = CompStrapWidth, Halter = true, BustSupport = SupportSport, Piece = CompetitionSwimsuitPiece,
        }),
        // 18: slingshot swimsuit (Suit with ArmholeU tiny, low necklines, and high SideHeight -> central V + two wide shoulder straps)
        ("Bañador slingshot", new UnderwearLook
        {
            Color = Crimson, Fabric = UnderFabric.Nylon, Trim = UnderTrim.Cord, BandWidth = MicroCordWidth,
            HasBottom = true, SideHeight = SlingshotSideHeight,
            GussetFront = SlingshotGussetFront, GussetBack = SlingshotGussetBack, TaperFront = SlingshotTaperFront, TaperBack = SlingshotTaperBack,
            CurveFront = SlingshotCurveFront, CurveBack = SlingshotCurveBack,
            TopStyle = UnderTop.Suit, NeckFront = SlingshotNeckFront, NeckBack = SlingshotNeckBack, ArmholeU = SlingshotArmholeU,
            StrapWidth = SlingshotStrapWidth, BustSupport = SupportBikini, Piece = SlingshotSwimsuitPiece,
        }),
        // 19: old-style school swimsuit (navy knit, front flap, chest name tag)
        ("Escolar antiguo", new UnderwearLook
        {
            Color = SchoolNavy, Fabric = UnderFabric.Knit, Trim = UnderTrim.None,
            HasBottom = true, SideHeight = SchoolSideHeight,
            GussetFront = SchoolGussetFront, GussetBack = SchoolGussetBack, TaperFront = SchoolTaperFront, TaperBack = SchoolTaperBack,
            CurveFront = SchoolCurveFront, CurveBack = SchoolCurveBack,
            TopStyle = UnderTop.Suit, NeckFront = SchoolNeckFront, NeckBack = SchoolNeckBack, ArmholeU = SchoolArmholeU,
            StrapWidth = SchoolStrapWidth, NameTag = true, FrontFlap = true, FlapHeight = SchoolFlapHeight, BustSupport = SupportBra,
            Piece = OldSchoolSwimsuitPiece,
        }),
        // 20: modern school swimsuit (navy knit, chest name tag)
        ("Escolar nuevo", new UnderwearLook
        {
            Color = SchoolNavy, Fabric = UnderFabric.Knit, Trim = UnderTrim.None,
            HasBottom = true, SideHeight = SchoolSideHeight,
            GussetFront = SchoolGussetFront, GussetBack = SchoolGussetBack, TaperFront = SchoolTaperFront, TaperBack = SchoolTaperBack,
            CurveFront = SchoolCurveFront, CurveBack = SchoolCurveBack,
            TopStyle = UnderTop.Suit, NeckFront = SchoolNeckFront, NeckBack = SchoolNeckBack, ArmholeU = SchoolArmholeU,
            StrapWidth = SchoolStrapWidth, NameTag = true, BustSupport = SupportBra, Piece = SchoolSwimsuitPiece,
        }),
        // 21: white school swimsuit (white knit, chest name tag)
        ("Escolar blanco", new UnderwearLook
        {
            Color = CottonWhite, Fabric = UnderFabric.Knit, Trim = UnderTrim.None,
            HasBottom = true, SideHeight = SchoolSideHeight,
            GussetFront = SchoolGussetFront, GussetBack = SchoolGussetBack, TaperFront = SchoolTaperFront, TaperBack = SchoolTaperBack,
            CurveFront = SchoolCurveFront, CurveBack = SchoolCurveBack,
            TopStyle = UnderTop.Suit, NeckFront = SchoolNeckFront, NeckBack = SchoolNeckBack, ArmholeU = SchoolArmholeU,
            StrapWidth = SchoolStrapWidth, NameTag = true, BustSupport = SupportBra, Piece = WhiteSchoolSwimsuitPiece,
        }),
        // 22: men's knit briefs (slip)
        ("Slip", new UnderwearLook
        {
            Color = Black, Fabric = UnderFabric.Knit, Trim = UnderTrim.Elastic, BandWidth = ElasticWidth,
            HasBottom = true, WaistFront = MenBriefWaistFront, WaistBack = MenBriefWaistBack, SideHeight = MenBriefSideHeight,
            GussetFront = MenBriefGussetFront, GussetBack = MenBriefGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = ClassicCurveFront, CurveBack = ClassicCurveBack,
            TopStyle = UnderTop.None, BustSupport = SupportNone,
        }),
        // 23: men's knit boxers
        ("Bóxer", new UnderwearLook
        {
            Color = Navy, Fabric = UnderFabric.Knit, Trim = UnderTrim.Elastic, BandWidth = ElasticWidth,
            HasBottom = true, WaistFront = BoxerWaistFront, WaistBack = BoxerWaistBack, SideHeight = 0f,
            GussetFront = MenBriefGussetFront, GussetBack = MenBriefGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = 1f, CurveBack = 1f, LegDrop = BoxerLegDrop,
            TopStyle = UnderTop.None, BustSupport = SupportNone,
        }),
        // 24: men's medieval undyed linen braies with waist drawstring
        ("Calzas de lino", new UnderwearLook
        {
            Color = UndyedLinen, Fabric = UnderFabric.Linen, Trim = UnderTrim.Cord, BandWidth = DrawstringWidth,
            HasBottom = true, WaistFront = BraiesWaistFront, WaistBack = BraiesWaistBack, SideHeight = 0f,
            GussetFront = MenBriefGussetFront, GussetBack = MenBriefGussetBack, TaperFront = ClassicTaperFront, TaperBack = ClassicTaperBack,
            CurveFront = 1f, CurveBack = 1f, LegDrop = BraiesLegDrop,
            TopStyle = UnderTop.None, BustSupport = SupportNone,
        }),
    };

    public static readonly UnderwearLook Default = All[0].Look;
    public static readonly UnderwearLook DefaultMale = All[22].Look; // the plain black slip: a man never starts in the women's set

    public static UnderwearLook DefaultFor(bool female) => female ? Default : DefaultMale;
}

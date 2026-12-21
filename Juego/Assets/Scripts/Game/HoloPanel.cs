using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

public struct HoloStatRowData
{
    public Stat Stat;
    public string Label;
    public string Value;
    public bool CanSpend;
}

public struct HoloSkillSlotData
{
    public string Id;
    public SkillRecipe Recipe;
    public string Name;
    public string Blurb;
    public string Facts;
    public string Initial;
    public int KeyNumber;
    public bool IsLearned;
    public bool IsUltimate;
    public int LockedUntil; // the level an unlearned slot asks for; 0: reached
}

public struct HoloPassiveData
{
    public PassiveId Id;
    public string Name;
    public string Initial;
    public int Rank;
    public int MaxRank;
    public int NextCost;
    public bool CanRaise;
}

public sealed class HoloPanelData
{
    // Side panel
    public AdventurerClass PlayerClass;
    public bool ClassPending;
    public int Level;
    public string RankText;
    public string KingdomText;
    public string GuildName;
    public string DaysText;
    public string DungeonsText;

    // Main panel header and bars
    public string Name;
    public string Nickname;
    public string ClassName;
    public string TitleText;
    public string XpText;
    public float XpShare;
    public string HealthText;
    public float HealthShare;
    // What the class's skills spend (vigor, ki or mana); null label: none yet.
    public string ResourceLabel;
    public SkillResource ResourceKind;
    public string ResourceText;
    public float ResourceShare;
    public string StaminaText;
    public float StaminaShare;

    // Main panel columns
    public int UnspentStatPoints;
    public HoloStatRowData[] Stats;
    public HoloSkillSlotData[] Skills;
    public int PassivePointsLeft;
    public HoloPassiveData[] Passives;
}

// Single normalized [0..1, 0..1] top-down layout shared by the 3D HoloPanel geometry and IMGUI hit areas
// inside InventoryAreaRect(), guaranteeing identical alignment across resolutions.
public struct HoloPanelLayout
{
    public const float GapPx = 12f;
    public const float SideWidthShare = 0.23f;
    public const float SideHeightShare = 0.82f;
    public const float TopReserveShare = 0.022f;
    public const float MainPadXShare = 0.052f;
    public const float MainPadTopShare = 0.032f;
    public const float MainPadBotShare = 0.024f;
    public const float ColTopShare = 0.300f;
    public const float ColBottomShare = 0.994f;
    public static readonly int AttributeCount = StatBlock.Count;
    public const int SkillSlotCount = 5;

    public Rect SidePanel;
    public Rect MainPanel;
    public Rect AttributesHeader;
    public Rect SkillsHeader;
    public Rect PassivesHeader;
    public Rect[] StatPlusButtons;
    public Rect[] SkillSlots;
    public Rect[] PassiveSlots;

    public static HoloPanelLayout Compute(float areaWidthPx, float areaHeightPx, float tabReservePx, int passiveCount)
    {
        float areaW = Mathf.Max(1f, areaWidthPx);
        float areaH = Mathf.Max(1f, areaHeightPx);

        float bodyTop = TopReserveShare;
        float tabNorm = Mathf.Clamp(tabReservePx / areaH, 0.04f, 0.25f);
        float bodyBottom = Mathf.Max(bodyTop + 0.1f, 1f - tabNorm);
        float bodyH = bodyBottom - bodyTop;

        float sideW = SideWidthShare;
        float gapW = GapPx / areaW;
        float sideH = bodyH * SideHeightShare;
        float sideY = bodyTop + (bodyH - sideH) * 0.5f;
        var sidePanel = new Rect(0f, sideY, sideW, sideH);

        float mainX = sideW + gapW;
        var mainPanel = new Rect(mainX, bodyTop, Mathf.Max(0.1f, 1f - mainX), bodyH);

        float padX = mainPanel.width * MainPadXShare;
        float padTop = mainPanel.height * MainPadTopShare;
        float padBot = mainPanel.height * MainPadBotShare;
        float innerX = mainPanel.x + padX;
        float innerW = mainPanel.width - padX * 2f;
        float innerY = mainPanel.y + padTop;
        float innerH = mainPanel.height - padTop - padBot;

        float colTop = innerY + innerH * ColTopShare;
        float colBottom = innerY + innerH * ColBottomShare;
        float colH = Mathf.Max(0.05f, colBottom - colTop);

        float leftColW = innerW * 0.37f;
        float colGap = innerW * 0.055f;
        float rightColX = innerX + leftColW + colGap;
        float rightColW = Mathf.Max(0.05f, innerW - leftColW - colGap);

        float headingH = colH * 0.058f;
        var attributesHeader = new Rect(innerX, colTop, leftColW, headingH);
        var skillsHeader = new Rect(rightColX, colTop, rightColW, headingH);

        float attrTop = colTop + headingH + colH * 0.012f;
        float attrStep = (colBottom - attrTop) / AttributeCount;
        var statPlus = new Rect[AttributeCount];
        for (int i = 0; i < AttributeCount; i++)
        {
            float btnH = Mathf.Clamp(attrStep * 0.44f, 18f / areaH, 25f / areaH);
            float btnW = btnH * (areaH / areaW);
            float rowY = attrTop + i * attrStep;
            statPlus[i] = new Rect(innerX + leftColW - btnW, rowY + (attrStep - btnH) * 0.5f, btnW, btnH);
        }

        float skTop = colTop + headingH + colH * 0.010f;
        float skAvailH = colH * (passiveCount > 8 ? 0.605f : 0.66f); // one row of passives leaves the skills more
        float skGap = 5f / areaH;
        float skH = (skAvailH - skGap * (SkillSlotCount - 1)) / SkillSlotCount;
        var skillSlots = new Rect[SkillSlotCount];
        for (int i = 0; i < SkillSlotCount; i++)
            skillSlots[i] = new Rect(rightColX, skTop + i * (skH + skGap), rightColW, skH);

        float pasHeadY = skTop + skAvailH + colH * 0.018f;
        var passivesHeader = new Rect(rightColX, pasHeadY, rightColW, headingH);
        float pasGridY = pasHeadY + headingH + colH * 0.008f;
        float pasAvailH = Mathf.Max(0.02f, colBottom - pasGridY);

        int count = Mathf.Max(0, passiveCount);
        var passiveSlots = new Rect[count];
        if (count > 0)
        {
            float rightColPx = rightColW * areaW;
            float pasAvailPx = pasAvailH * areaH;
            int cols = count <= 8 ? count : 8;
            int rows = Mathf.CeilToInt((float)count / cols);
            int gridCols = Mathf.Max(8, cols);
            float rowGapPx = rows > 1 ? Mathf.Min(4f, pasAvailPx * 0.05f) : 0f;
            float tileGapPx = Mathf.Clamp(rightColPx * 0.018f, 4f, 10f);
            float tileWPx = (rightColPx - tileGapPx * (gridCols - 1)) / gridCols;
            float maxRowHPx = (pasAvailPx - rowGapPx * (rows - 1)) / rows;
            float tileHPx = rows == 1 ? Mathf.Min(maxRowHPx, tileWPx * 1.10f) : maxRowHPx;

            float tileWNorm = tileWPx / areaW;
            float tileHNorm = tileHPx / areaH;
            float gapXNorm = tileGapPx / areaW;
            float gapYNorm = rowGapPx / areaH;
            for (int i = 0; i < count; i++)
            {
                int r = i / cols;
                int c = i % cols;
                passiveSlots[i] = new Rect(
                    rightColX + c * (tileWNorm + gapXNorm),
                    pasGridY + r * (tileHNorm + gapYNorm),
                    tileWNorm,
                    tileHNorm);
            }
        }

        return new HoloPanelLayout
        {
            SidePanel = sidePanel,
            MainPanel = mainPanel,
            AttributesHeader = attributesHeader,
            SkillsHeader = skillsHeader,
            PassivesHeader = passivesHeader,
            StatPlusButtons = statPlus,
            SkillSlots = skillSlots,
            PassiveSlots = passiveSlots,
        };
    }

    public static Rect ScreenRect(Rect norm, Rect area) =>
        new Rect(area.x + norm.x * area.width, area.y + norm.y * area.height, norm.width * area.width, norm.height * area.height);

    public static void ToLocalRect(Rect norm, float contentW, float contentH, out Vector2 center, out Vector2 size)
    {
        center = new Vector2((norm.x + norm.width * 0.5f - 0.5f) * contentW, (0.5f - (norm.y + norm.height * 0.5f)) * contentH);
        size = new Vector2(norm.width * contentW, norm.height * contentH);
    }
}

// 3D isekai two-panel holographic status window rendered in world space:
// a side panel with class rune, level and world progression rows, and a main panel with
// name/title/bars, seven attributes, five skill slots and passive diamonds.
[DefaultExecutionOrder(200)]
public sealed class HoloPanel : MonoBehaviour
{
    public const float FrameMargin = 0.032f; // fraction of overall panel height reserved around each sub-panel for top arch, bottom diamond & blue halo
    public const float DefaultContentHeight = 0.50f;
    public const float DefaultAspect = 1040f / 640f;
    public const float DefaultTabReservePx = 46f;
    const int FontSize = 64;
    const float FontDrop = 0.12f; // em: Pagella's capitals stand above the middle of its line
    const float LayoutResizeEpsilon = 0.002f;
    const float MinShrinkScale = 0.70f;

    const float DividerZ = -0.0005f;
    const float TrackAndShapeZ = -0.0008f;
    const float BarFillZ = -0.0012f;
    const float TextZ = -0.0016f;

    const int OrderBackground = 0;
    const int OrderRuleAndTrack = 1;
    const int OrderBarFill = 2;
    const int OrderText = 3;

    public static readonly Color GoldColor = new Color(233f / 255f, 200f / 255f, 119f / 255f, 1f);
    public static readonly Color GoldTextColor = new Color(243f / 255f, 212f / 255f, 138f / 255f, 1f);
    public static readonly Color MintColor = new Color(0.56f, 0.94f, 0.72f, 1f);
    static readonly Color SystemBlue = new Color(0.561f, 0.816f, 1.0f, 1f);
    static readonly Color BackgroundColor = new Color(15f / 255f, 36f / 255f, 72f / 255f, 0.93f);
    static readonly Color RuneCenterBgColor = new Color(0.03f, 0.10f, 0.23f, 0.92f);
    static readonly Color TitleColor = new Color(0.914f, 0.957f, 1.0f, 1f);
    static readonly Color NicknameColor = new Color(0.663f, 0.847f, 1.0f, 1f);
    static readonly Color SubtextColor = new Color(0.663f, 0.796f, 0.910f, 1f);
    static readonly Color LabelColor = new Color(0.82f, 0.91f, 0.99f, 1f);
    static readonly Color SideValueColor = new Color(0.812f, 0.906f, 1.0f, 1f);
    static readonly Color ValueColor = new Color(0.96f, 0.985f, 1.0f, 1f);
    static readonly Color DimTextColor = new Color(0.58f, 0.67f, 0.76f, 0.62f);
    static readonly Color BarTrackColor = new Color(0.02f, 0.05f, 0.11f, 0.88f);
    static readonly Color HealthBarColor = new Color(0.86f, 0.24f, 0.28f, 0.95f);
    static readonly Color ManaBarColor = new Color(0.24f, 0.56f, 0.96f, 0.95f);
    static readonly Color VigorBarColor = new Color(0.94f, 0.56f, 0.20f, 0.95f);
    static readonly Color KiBarColor = new Color(0.30f, 0.82f, 0.86f, 0.95f);
    static readonly Color StaminaBarColor = new Color(0.24f, 0.78f, 0.46f, 0.95f);
    static readonly Color XpBarColor = new Color(0.92f, 0.68f, 0.26f, 0.95f);
    static readonly Color DiamondActiveFill = new Color(0.14f, 0.40f, 0.72f, 0.95f);
    static readonly Color DiamondDimFill = new Color(0.05f, 0.11f, 0.20f, 0.65f);
    static readonly Color DiamondDimBorder = new Color(0.40f, 0.47f, 0.53f, 0.75f);
    static readonly Color SkillRowHighlight = new Color(0.24f, 0.56f, 0.92f, 0.18f);
    static readonly Color SkillUltHighlight = new Color(0.85f, 0.66f, 0.25f, 0.16f);
    static readonly Color SkillUnlearnedHighlight = new Color(0.42f, 0.50f, 0.60f, 0.09f);
    static readonly Color SkillUnlearnedBar = new Color(0.45f, 0.52f, 0.60f, 0.45f);

    static readonly int LineId = Shader.PropertyToID("_Line");
    static readonly int FrameId = Shader.PropertyToID("_Frame");
    static readonly int ContentId = Shader.PropertyToID("_Content");
    static readonly int AccentId = Shader.PropertyToID("_Accent");
    static readonly int GoldId = Shader.PropertyToID("_Gold");
    static readonly int BackgroundId = Shader.PropertyToID("_Background");
    static readonly int AspectId = Shader.PropertyToID("_Aspect");
    static readonly int MarginId = Shader.PropertyToID("_Margin");
    static readonly int TopArchId = Shader.PropertyToID("_TopArch");
    static readonly int BottomDiamondId = Shader.PropertyToID("_BottomDiamond");
    static readonly int MagicCircleId = Shader.PropertyToID("_MagicCircle");
    static readonly int ShapeId = Shader.PropertyToID("_Shape");
    static readonly int ZTestId = Shader.PropertyToID("_ZTest");

    static Font sharedFont;

    internal Action OnLateUpdate;

    HoloPanelData data;
    bool alwaysOnTop;
    int panelLayer;
    float contentWidth = DefaultContentHeight * DefaultAspect;
    float contentHeight = DefaultContentHeight;
    float areaWidthPx = 1040f;
    float areaHeightPx = 640f;
    float tabReservePx = DefaultTabReservePx;
    float currentLine = 1f;
    float currentFrame = 1f;
    float currentContent = 1f;
    float currentTextAlpha = 1f;
    float currentDim = 1f;
    Color accentColor;
    HoloPanelLayout currentLayout;

    Transform sideBgQuad, mainBgQuad;
    Material sideBgMat, mainBgMat;
    Transform contentRoot;

    struct TextEntry
    {
        public TextMesh Mesh;
        public MeshRenderer Renderer;
        public Color BaseColor;
        public string Prefix;
        public Color PrefixColor;
        public string Body;
    }

    struct SolidEntry
    {
        public Material Mat;
        public MeshRenderer Renderer;
        public Color BaseAccent;
        public Color BaseBackground;
        public bool HasAccent;
    }

    readonly List<Mesh> ownedMeshes = new List<Mesh>();
    readonly List<Material> ownedMaterials = new List<Material>();
    readonly List<TextEntry> textEntries = new List<TextEntry>();
    readonly List<SolidEntry> solidEntries = new List<SolidEntry>();

    public float ContentWidth => contentWidth;
    public float ContentHeight => contentHeight;
    public float FrameReveal => currentFrame;
    public HoloPanelLayout Layout => currentLayout;

    public static string ClassInitial(AdventurerClass c, bool pending)
    {
        if (pending) return "?";
        string name = DisplayText.Of(c);
        return string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
    }

    public static string PassiveInitial(PassiveId id)
    {
        string name = DisplayText.Of(id);
        return string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
    }

    public static string SkillInitial(string skillName) =>
        string.IsNullOrEmpty(skillName) ? "?" : skillName.Substring(0, 1).ToUpperInvariant();

    public static HoloPanel Create(Transform parent, HoloPanelData data, bool alwaysOnTop, int layer)
    {
        EnsureFont();
        var go = new GameObject("HoloPanel");
        go.layer = layer;
        var panel = go.AddComponent<HoloPanel>();
        panel.data = data ?? new HoloPanelData();
        panel.alwaysOnTop = alwaysOnTop;
        panel.panelLayer = layer;
        panel.accentColor = ResolveAccent();

        panel.ComputeLayout();
        panel.BuildBackground();
        panel.RebuildContent();
        panel.SetReveal(1f, 1f, 1f);
        panel.SetTextAlpha(1f);

        if (parent)
            go.transform.SetParent(parent, false);
        return panel;
    }

    public void SetSize(float width, float height) =>
        SetSizeAndMetrics(width, height, areaWidthPx, areaHeightPx, tabReservePx);

    public void SetSizeAndMetrics(float width, float height, float screenAreaWidthPx, float screenAreaHeightPx, float screenTabReservePx)
    {
        width = Mathf.Max(0.05f, width);
        height = Mathf.Max(0.05f, height);
        bool changed = Mathf.Abs(width - contentWidth) > LayoutResizeEpsilon
            || Mathf.Abs(height - contentHeight) > LayoutResizeEpsilon
            || Mathf.Abs(screenAreaWidthPx - areaWidthPx) > 0.5f
            || Mathf.Abs(screenAreaHeightPx - areaHeightPx) > 0.5f
            || Mathf.Abs(screenTabReservePx - tabReservePx) > 0.5f;

        contentWidth = width;
        contentHeight = height;
        areaWidthPx = Mathf.Max(1f, screenAreaWidthPx);
        areaHeightPx = Mathf.Max(1f, screenAreaHeightPx);
        tabReservePx = Mathf.Max(0f, screenTabReservePx);

        ComputeLayout();
        UpdateBackgroundGeometry();
        if (changed)
        {
            RebuildContent();
            ApplyTextAlpha();
        }
    }

    public void SetData(HoloPanelData newData)
    {
        data = newData ?? new HoloPanelData();
        ComputeLayout();
        UpdateBackgroundGeometry();
        RebuildContent();
        ApplyTextAlpha();
    }

    public void SetReveal(float line, float frame, float content)
    {
        currentLine = Mathf.Clamp01(line);
        currentFrame = Mathf.Clamp01(frame);
        currentContent = Mathf.Clamp01(content);
        ApplyRevealTo(sideBgMat);
        ApplyRevealTo(mainBgMat);
    }

    public void SetTextAlpha(float alpha)
    {
        currentTextAlpha = Mathf.Clamp01(alpha);
        ApplyTextAlpha();
    }

    public void SetDim(float brightness)
    {
        float clamped = Mathf.Clamp01(brightness);
        if (Mathf.Abs(clamped - currentDim) < 0.001f) return;
        currentDim = clamped;
        ApplyFrameDim(sideBgMat);
        ApplyFrameDim(mainBgMat);
        ApplyTextAlpha();
    }

    void ApplyFrameDim(Material mat)
    {
        if (!mat) return;
        mat.SetColor(AccentId, ScaleRgb(accentColor, currentDim));
        mat.SetColor(GoldId, ScaleRgb(GoldColor, currentDim));
        mat.SetColor(BackgroundId, ScaleRgb(BackgroundColor, currentDim));
    }

    // Populates the four corners of the overall inventory rectangle in world space: TopLeft, TopRight, BottomRight, BottomLeft.
    public void GetContentWorldCorners(Vector3[] corners)
    {
        float hw = contentWidth * 0.5f;
        float hh = contentHeight * 0.5f;
        corners[0] = transform.TransformPoint(new Vector3(-hw, hh, 0f));
        corners[1] = transform.TransformPoint(new Vector3(hw, hh, 0f));
        corners[2] = transform.TransformPoint(new Vector3(hw, -hh, 0f));
        corners[3] = transform.TransformPoint(new Vector3(-hw, -hh, 0f));
    }

    // Populates the four world-space corners [TopLeft, TopRight, BottomRight, BottomLeft] of any normalized sub-rect inside Area.
    public void GetNormRectWorldCorners(Rect normRect, Vector3[] corners)
    {
        HoloPanelLayout.ToLocalRect(normRect, contentWidth, contentHeight, out Vector2 c, out Vector2 sz);
        float hw = sz.x * 0.5f;
        float hh = sz.y * 0.5f;
        corners[0] = transform.TransformPoint(new Vector3(c.x - hw, c.y + hh, 0f));
        corners[1] = transform.TransformPoint(new Vector3(c.x + hw, c.y + hh, 0f));
        corners[2] = transform.TransformPoint(new Vector3(c.x + hw, c.y - hh, 0f));
        corners[3] = transform.TransformPoint(new Vector3(c.x - hw, c.y - hh, 0f));
    }

    void ApplyRevealTo(Material mat)
    {
        if (!mat) return;
        mat.SetFloat(LineId, currentLine);
        mat.SetFloat(FrameId, currentFrame);
        mat.SetFloat(ContentId, currentContent);
    }

    void ComputeLayout()
    {
        int passiveCount = data?.Passives?.Length ?? 0;
        currentLayout = HoloPanelLayout.Compute(areaWidthPx, areaHeightPx, tabReservePx, passiveCount);
    }

    void LateUpdate() => OnLateUpdate?.Invoke();

    void OnDestroy()
    {
        OnLateUpdate = null;
        for (int i = 0; i < ownedMaterials.Count; i++)
            if (ownedMaterials[i]) Destroy(ownedMaterials[i]);
        ownedMaterials.Clear();
        for (int i = 0; i < ownedMeshes.Count; i++)
            if (ownedMeshes[i]) Destroy(ownedMeshes[i]);
        ownedMeshes.Clear();
        sideBgMat = null;
        mainBgMat = null;
    }

    static void EnsureFont()
    {
        if (!sharedFont)
            sharedFont = Resources.Load<Font>("Interfaz/texgyrepagella-regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    static Shader LoadHoloShader() =>
        Resources.Load<Shader>("Interfaz/HoloPanel") ?? Shader.Find("Gremio/HoloPanel");

    static Color ResolveAccent()
    {
        Color c = UiTheme.AccentColor;
        return c.b > c.r + 0.15f && c.b >= c.g ? c : SystemBlue;
    }

    void BuildBackground()
    {
        var quadMesh = BuildUnitQuadMesh();
        ownedMeshes.Add(quadMesh);

        (sideBgQuad, sideBgMat) = CreatePanelFrameQuad("MarcoLateral", quadMesh, topArch: false, bottomDiamond: false, magicCircle: false);
        (mainBgQuad, mainBgMat) = CreatePanelFrameQuad("MarcoPrincipal", quadMesh, topArch: true, bottomDiamond: true, magicCircle: true);
        UpdateBackgroundGeometry();
    }

    (Transform quad, Material mat) CreatePanelFrameQuad(string goName, Mesh quadMesh, bool topArch, bool bottomDiamond, bool magicCircle)
    {
        var go = new GameObject(goName);
        go.layer = panelLayer;
        go.transform.SetParent(transform, false);

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = quadMesh;

        var mat = new Material(LoadHoloShader()) { name = goName + "Mat" };
        mat.SetColor(AccentId, ScaleRgb(accentColor, currentDim));
        mat.SetColor(GoldId, ScaleRgb(GoldColor, currentDim));
        mat.SetColor(BackgroundId, ScaleRgb(BackgroundColor, currentDim));
        mat.SetFloat(TopArchId, topArch ? 1f : 0f);
        mat.SetFloat(BottomDiamondId, bottomDiamond ? 1f : 0f);
        mat.SetFloat(MagicCircleId, magicCircle ? 1f : 0f);
        mat.SetFloat(ShapeId, 0f);
        mat.SetFloat(ZTestId, alwaysOnTop ? (float)CompareFunction.Always : (float)CompareFunction.LessEqual);
        ownedMaterials.Add(mat);

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        ConfigureRenderer(mr, OrderBackground);
        return (go.transform, mat);
    }

    void UpdateBackgroundGeometry()
    {
        float marginWorld = contentHeight * FrameMargin;
        UpdatePanelFrameQuad(sideBgQuad, sideBgMat, currentLayout.SidePanel, marginWorld);
        UpdatePanelFrameQuad(mainBgQuad, mainBgMat, currentLayout.MainPanel, marginWorld);
    }

    void UpdatePanelFrameQuad(Transform quad, Material mat, Rect normRect, float marginWorld)
    {
        if (!quad || !mat) return;
        HoloPanelLayout.ToLocalRect(normRect, contentWidth, contentHeight, out Vector2 c, out Vector2 sz);
        float quadW = sz.x + marginWorld * 2f;
        float quadH = sz.y + marginWorld * 2f;
        quad.localPosition = new Vector3(c.x, c.y, 0f);
        quad.localScale = new Vector3(quadW, quadH, 1f);
        mat.SetFloat(AspectId, quadW / Mathf.Max(0.001f, quadH));
        mat.SetFloat(MarginId, marginWorld / Mathf.Max(0.001f, quadH));
    }

    void RebuildContent()
    {
        ClearContent();

        Transform prevParent = transform.parent;
        Vector3 prevPos = transform.localPosition;
        Quaternion prevRot = transform.localRotation;
        Vector3 prevScale = transform.localScale;
        if (prevParent) transform.SetParent(null, false);
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;

        var rootGo = new GameObject("Contenido");
        rootGo.layer = panelLayer;
        rootGo.transform.SetParent(transform, false);
        contentRoot = rootGo.transform;

        BuildSidePanel();
        BuildMainPanel();

        if (prevParent) transform.SetParent(prevParent, false);
        transform.localPosition = prevPos;
        transform.localRotation = prevRot;
        transform.localScale = prevScale;
    }

    void BuildSidePanel()
    {
        HoloPanelLayout.ToLocalRect(currentLayout.SidePanel, contentWidth, contentHeight, out Vector2 sc, out Vector2 ssz);
        float padX = ssz.x * 0.11f;
        float padY = ssz.y * 0.06f;
        float innerW = Mathf.Max(0.02f, ssz.x - padX * 2f);
        float topY = sc.y + ssz.y * 0.5f - padY;
        float botY = sc.y - ssz.y * 0.5f + padY;
        float leftX = sc.x - innerW * 0.5f;
        float rightX = sc.x + innerW * 0.5f;

        // Class rune: circles, octagram (two rotated squares), and class initial inside center medallion.
        float runeSize = Mathf.Min(innerW * 0.86f, ssz.y * 0.36f);
        float runeCenterY = topY - runeSize * 0.52f;
        AddShapeQuad("RunaClase", new Vector3(sc.x, runeCenterY, TrackAndShapeZ), new Vector2(runeSize, runeSize),
            shape: 1f, accent: accentColor, fill: RuneCenterBgColor, margin: 0.04f, OrderRuleAndTrack);

        string runeSymbol = ClassInitial(data.PlayerClass, data.ClassPending);
        AddText("RunaSimbolo", runeSymbol, new Vector3(sc.x, runeCenterY, TextZ), runeSize * 0.34f,
            TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Bold, TitleColor, runeSize * 0.42f);

        // Level label & big gold number.
        float nivelY = runeCenterY - runeSize * 0.5f - ssz.y * 0.052f;
        AddText("EtiquetaNivel", LetterSpace(Loc.T("NIVEL", "LEVEL")), new Vector3(sc.x, nivelY, TextZ), ssz.y * 0.042f,
            TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Normal, LabelColor, innerW);

        float bigLvY = nivelY - ssz.y * 0.092f;
        AddText("ValorNivel", Mathf.Max(1, data.Level).ToString(), new Vector3(sc.x, bigLvY, TextZ), ssz.y * 0.132f,
            TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Bold, GoldTextColor, innerW);

        // Info rows: only drawn when data is present.
        var rows = new List<(string label, string val, Color valColor)>(5);
        if (!string.IsNullOrWhiteSpace(data.RankText))
            rows.Add((Loc.T("Rango", "Rank"), data.RankText.Trim(), GoldTextColor));
        if (!string.IsNullOrWhiteSpace(data.KingdomText))
            rows.Add((Loc.T("Reino", "Kingdom"), Loc.IsEnglish ? data.KingdomText.Trim() : SpanishText.Polish(data.KingdomText.Trim()), SideValueColor));
        if (!string.IsNullOrWhiteSpace(data.GuildName))
            rows.Add((Loc.T("Gremio", "Guild"), Loc.IsEnglish ? data.GuildName.Trim() : SpanishText.Polish(data.GuildName.Trim()), SideValueColor));
        if (!string.IsNullOrWhiteSpace(data.DaysText))
            rows.Add((Loc.T("Días en el mundo", "Days in world"), data.DaysText.Trim(), SideValueColor));
        if (!string.IsNullOrWhiteSpace(data.DungeonsText))
            rows.Add((Loc.T("Mazmorras completadas", "Dungeons cleared"), data.DungeonsText.Trim(), SideValueColor));

        if (rows.Count > 0)
        {
            float rowsTop = bigLvY - ssz.y * 0.088f;
            float avail = Mathf.Max(0.02f, rowsTop - botY);
            float step = Mathf.Min(ssz.y * 0.082f, avail / rows.Count);
            float lineH = step * 0.44f;
            Color divCol = new Color(accentColor.r, accentColor.g, accentColor.b, 0.22f);

            for (int i = 0; i < rows.Count; i++)
            {
                float ry = rowsTop - (i + 0.5f) * step;
                AddFittedRowPair(
                    $"SideL{i}", rows[i].label, FontStyle.Normal, LabelColor,
                    $"SideV{i}", rows[i].val, FontStyle.Bold, rows[i].valColor,
                    leftX, rightX, ry, lineH, innerW * 0.04f);
                AddSolidQuad($"SideDiv{i}", new Vector3(sc.x, ry - step * 0.46f, DividerZ),
                    new Vector2(innerW, ssz.y * 0.0024f), divCol, OrderRuleAndTrack);
            }
        }
    }

    void BuildMainPanel()
    {
        HoloPanelLayout.ToLocalRect(currentLayout.MainPanel, contentWidth, contentHeight, out Vector2 mc, out Vector2 msz);
        float padX = msz.x * HoloPanelLayout.MainPadXShare;
        float padTop = msz.y * HoloPanelLayout.MainPadTopShare;
        float padBot = msz.y * HoloPanelLayout.MainPadBotShare;
        float innerW = Mathf.Max(0.04f, msz.x - padX * 2f);
        float innerH = Mathf.Max(0.04f, msz.y - padTop - padBot);
        float innerLeft = mc.x - innerW * 0.5f;
        float innerTop = mc.y + msz.y * 0.5f - padTop;

        // 1. Name and optional nickname.
        string title = string.IsNullOrWhiteSpace(data.Name) ? Loc.T("Jefe del gremio", "GuildMaster") : Loc.IsEnglish ? data.Name.Trim() : SpanishText.Polish(data.Name.Trim());
        AddText("Nombre", title, new Vector3(mc.x, innerTop - innerH * 0.042f, TextZ), innerH * 0.070f,
            TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Bold, TitleColor, innerW);

        if (!string.IsNullOrWhiteSpace(data.Nickname))
        {
            string trimmedNick = Loc.IsEnglish ? data.Nickname.Trim() : SpanishText.Polish(data.Nickname.Trim());
            string nick = Loc.IsEnglish ? $"\"{trimmedNick}\"" : $"«{trimmedNick}»";
            AddText("Apodo", nick, new Vector3(mc.x, innerTop - innerH * 0.103f, TextZ), innerH * 0.036f,
                TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Italic, NicknameColor, innerW);
        }

        // 2. Meta strip: three groups spread across width (Clase, Título, and Exp. + bar + numbers).
        Color stripRuleCol = new Color(accentColor.r, accentColor.g, accentColor.b, 0.45f);
        float metaTopY = innerTop - innerH * 0.132f;
        float metaBotY = innerTop - innerH * 0.188f;
        float metaY = (metaTopY + metaBotY) * 0.5f;
        AddSolidQuad("MetaReglaSup", new Vector3(mc.x, metaTopY, DividerZ), new Vector2(innerW, innerH * 0.0024f), stripRuleCol, OrderRuleAndTrack);
        AddSolidQuad("MetaReglaInf", new Vector3(mc.x, metaBotY, DividerZ), new Vector2(innerW, innerH * 0.0024f), stripRuleCol, OrderRuleAndTrack);

        BuildMetaStrip(innerLeft, innerW, innerH, metaY);

        // 3. Resource bars row: Vida, the class's own resource, Resist. (each measures label + numbers, bar takes what is left >= 18%).
        float barsY = innerTop - innerH * 0.244f;
        float segGap = innerW * 0.032f;
        int segments = data.ResourceLabel != null ? 3 : 2;
        float segW = (innerW - segGap * (segments - 1)) / segments;
        BuildResourceSegment("Vida", Loc.T("Vida", "Health"), innerLeft, barsY, segW, innerH * 0.031f, innerH * 0.019f, data.HealthShare, HealthBarColor, data.HealthText);
        if (data.ResourceLabel != null)
        {
            string resLabel = data.ResourceKind == SkillResource.Vigor ? Loc.T("Vigor", "Vigor") : data.ResourceLabel;
            BuildResourceSegment("Recurso", resLabel, innerLeft + segW + segGap, barsY, segW, innerH * 0.031f, innerH * 0.019f, data.ResourceShare,
                data.ResourceKind == SkillResource.Mana ? ManaBarColor : data.ResourceKind == SkillResource.Ki ? KiBarColor : VigorBarColor, data.ResourceText);
        }
        BuildResourceSegment("Resist", Loc.T("Resist.", "Stamina"), innerLeft + (segW + segGap) * (segments - 1), barsY, segW, innerH * 0.031f, innerH * 0.019f, data.StaminaShare, StaminaBarColor, data.StaminaText);

        // 4. Lower Left Column: ATRIBUTOS.
        BuildAttributesColumn();

        // 5. Lower Right Column: HABILIDADES & PASIVAS.
        BuildSkillsColumn();
        BuildPassivesGrid();
    }

    void BuildMetaStrip(float innerLeft, float innerW, float innerH, float metaY)
    {
        float stripPad = innerW * 0.012f;
        float stripLeft = innerLeft + stripPad;
        float stripRight = innerLeft + innerW - stripPad;
        float stripW = Mathf.Max(0.02f, stripRight - stripLeft);

        float metaFontH = innerH * 0.035f;
        string classVal = string.IsNullOrWhiteSpace(data.ClassName) ? Loc.T("Sin clase", "Unassigned") : data.ClassName;
        string titleVal = string.IsNullOrWhiteSpace(data.TitleText) ? Loc.T("Sin título", "Untitled") : data.TitleText;
        string xpVal = data.XpText ?? "";
        string classPrefix = Loc.T("Clase ", "Class ");
        string titlePrefix = Loc.T("Título ", "Title ");

        var (tmClase, mrClase) = CreateTextMesh("MetaClase", new Vector3(stripLeft, metaY, TextZ), metaFontH,
            TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, Color.white, richText: true);
        var (tmTitulo, mrTitulo) = CreateTextMesh("MetaTitulo", new Vector3(stripLeft, metaY, TextZ), metaFontH,
            TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, Color.white, richText: true);
        var (tmExpL, mrExpL) = CreateTextMesh("MetaExpLabel", new Vector3(stripLeft, metaY, TextZ), metaFontH,
            TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, LabelColor, richText: false);
        var (tmExpV, mrExpV) = CreateTextMesh("MetaExpVal", new Vector3(stripRight, metaY, TextZ), metaFontH * 0.92f,
            TextAnchor.MiddleRight, TextAlignment.Right, FontStyle.Normal, TitleColor, richText: false);

        tmClase.text = FormatRichPair(classPrefix, LabelColor, classVal, GoldTextColor, 1f);
        tmTitulo.text = FormatRichPair(titlePrefix, LabelColor, titleVal, GoldTextColor, 1f);
        tmExpL.text = Loc.T("Exp.", "XP");
        tmExpV.text = xpVal;

        float xpGap = innerW * 0.014f;
        float xpBarW = innerW * 0.145f;
        float xpBarH = innerH * 0.021f;
        float minGroupGap = innerW * 0.024f;

        float wG1 = mrClase.bounds.size.x;
        float wG2 = mrTitulo.bounds.size.x;
        float wExpL = mrExpL.bounds.size.x;
        float wExpV = mrExpV.bounds.size.x;
        float wG3 = wExpL + xpGap + xpBarW + xpGap + wExpV;
        float availW = Mathf.Max(0.02f, stripW - minGroupGap * 2f);

        if (wG1 + wG2 + wG3 > availW)
        {
            float scale = Mathf.Clamp((availW / Mathf.Max(0.0001f, wG1 + wG2 + wG3)) * 0.99f, MinShrinkScale, 1f);
            float scaledH = metaFontH * scale;
            SetLineHeight(tmClase, scaledH);
            SetLineHeight(tmTitulo, scaledH);
            SetLineHeight(tmExpL, scaledH);
            SetLineHeight(tmExpV, scaledH * 0.92f);

            wG1 = mrClase.bounds.size.x;
            wG2 = mrTitulo.bounds.size.x;
            wExpL = mrExpL.bounds.size.x;
            wExpV = mrExpV.bounds.size.x;
            wG3 = wExpL + xpGap + xpBarW + xpGap + wExpV;

            if (wG1 + wG2 + wG3 > availW)
            {
                float textAvail = Mathf.Max(0.01f, availW - wG3);
                float g1Max = Mathf.Min(wG1, textAvail * 0.45f);
                float g2Max = Mathf.Max(0.005f, textAvail - g1Max);
                classVal = FitBodyOnlyEllipsis(tmClase, mrClase, classVal, g1Max, s => FormatRichPair(classPrefix, LabelColor, s, GoldTextColor, 1f));
                titleVal = FitBodyOnlyEllipsis(tmTitulo, mrTitulo, titleVal, g2Max, s => FormatRichPair(titlePrefix, LabelColor, s, GoldTextColor, 1f));
                wG1 = mrClase.bounds.size.x;
                wG2 = mrTitulo.bounds.size.x;
            }
        }

        float freeSpace = Mathf.Max(0f, (stripRight - wG3) - (stripLeft + wG1) - wG2);
        tmClase.transform.localPosition = new Vector3(stripLeft, metaY, TextZ);
        tmTitulo.transform.localPosition = new Vector3(stripLeft + wG1 + freeSpace * 0.5f, metaY, TextZ);
        tmExpL.transform.localPosition = new Vector3(stripRight - wG3, metaY, TextZ);
        tmExpV.transform.localPosition = new Vector3(stripRight, metaY, TextZ);

        float xpBarX = stripRight - wExpV - xpGap - xpBarW * 0.5f;
        AddSimpleBar("BarraExp", xpBarX, metaY, xpBarW, xpBarH, data.XpShare, XpBarColor, GoldColor);

        textEntries.Add(new TextEntry
        {
            Mesh = tmClase,
            Renderer = mrClase,
            BaseColor = GoldTextColor,
            Prefix = classPrefix,
            PrefixColor = LabelColor,
            Body = classVal,
        });
        textEntries.Add(new TextEntry
        {
            Mesh = tmTitulo,
            Renderer = mrTitulo,
            BaseColor = GoldTextColor,
            Prefix = titlePrefix,
            PrefixColor = LabelColor,
            Body = titleVal,
        });
        textEntries.Add(new TextEntry { Mesh = tmExpL, Renderer = mrExpL, BaseColor = LabelColor });
        textEntries.Add(new TextEntry { Mesh = tmExpV, Renderer = mrExpV, BaseColor = TitleColor });
    }

    void BuildResourceSegment(string id, string label, float segLeft, float y, float segW, float fontH, float barH, float share, Color fillColor, string valueText)
    {
        float valFontH = fontH * 0.92f;
        float gap = segW * 0.03f;
        float minBarW = segW * 0.18f;
        float availTextW = Mathf.Max(0.01f, segW - minBarW - gap * 2f);

        var (tmL, mrL) = CreateTextMesh($"BarL_{id}", new Vector3(segLeft, y, TextZ), fontH,
            TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, LabelColor, richText: false);
        var (tmV, mrV) = CreateTextMesh($"BarV_{id}", new Vector3(segLeft + segW, y, TextZ), valFontH,
            TextAnchor.MiddleRight, TextAlignment.Right, FontStyle.Normal, ValueColor, richText: false);

        tmL.text = label ?? "";
        tmV.text = valueText ?? "";

        float wL = mrL.bounds.size.x;
        float wV = mrV.bounds.size.x;
        if (wL + wV > availTextW)
        {
            float scale = Mathf.Clamp((availTextW / Mathf.Max(0.0001f, wL + wV)) * 0.99f, MinShrinkScale, 1f);
            SetLineHeight(tmL, fontH * scale);
            SetLineHeight(tmV, valFontH * scale);
            wL = mrL.bounds.size.x;
            wV = mrV.bounds.size.x;

            if (wL + wV > availTextW)
            {
                float minValKeep = Mathf.Min(wV, availTextW * 0.45f);
                float labelMaxW = Mathf.Min(wL, Mathf.Max(0.005f, availTextW - minValKeep));
                float valMaxW = Mathf.Max(0.005f, availTextW - labelMaxW);
                FitBodyOnlyEllipsis(tmL, mrL, label ?? "", labelMaxW, s => s);
                FitBodyOnlyEllipsis(tmV, mrV, valueText ?? "", valMaxW, s => s);
                wL = mrL.bounds.size.x;
                wV = mrV.bounds.size.x;
            }
        }

        float barW = Mathf.Max(minBarW, segW - wL - wV - gap * 2f);
        float barX = segLeft + wL + gap + barW * 0.5f;
        AddSimpleBar($"Bar_{id}", barX, y, barW, barH, share, fillColor, accentColor);

        textEntries.Add(new TextEntry { Mesh = tmL, Renderer = mrL, BaseColor = LabelColor });
        textEntries.Add(new TextEntry { Mesh = tmV, Renderer = mrV, BaseColor = ValueColor });
    }

    void AddSimpleBar(string id, float centerX, float centerY, float width, float height, float share, Color fillColor, Color outlineColor)
    {
        AddShapeQuad($"{id}Marco", new Vector3(centerX, centerY, TrackAndShapeZ), new Vector2(width, height),
            shape: 3f, accent: new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.58f), fill: BarTrackColor, margin: 0.055f, OrderRuleAndTrack);

        float clamped = Mathf.Clamp01(share);
        if (clamped > 0.002f)
        {
            float innerW = width * 0.96f;
            float fillW = Mathf.Max(0.0005f, innerW * clamped);
            float fillX = centerX - (innerW - fillW) * 0.5f;
            AddSolidQuad($"{id}Relleno", new Vector3(fillX, centerY, BarFillZ), new Vector2(fillW, height * 0.74f), fillColor, OrderBarFill);
        }
    }

    static string PointsText(int points) => Loc.IsEnglish
        ? (points == 1 ? "1 point" : $"{points} points")
        : (points == 1 ? "1 punto" : $"{points} puntos");

    void BuildSectionHeader(string id, string headingText, Rect headerNorm, string mintSuffix = null)
    {
        HoloPanelLayout.ToLocalRect(headerNorm, contentWidth, contentHeight, out Vector2 hc, out Vector2 hsz);
        float leftX = hc.x - hsz.x * 0.5f;
        float fontH = hsz.y * 0.74f;
        string spaced = LetterSpace(headingText);
        float maxTitleW = hsz.x * (string.IsNullOrEmpty(mintSuffix) ? 0.85f : 0.62f);
        var titleMr = AddText($"Cab_{id}", spaced, new Vector3(leftX, hc.y, TextZ), fontH,
            TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, GoldTextColor, maxTitleW);

        float titleEndX = titleMr ? Mathf.Min(hc.x + hsz.x * 0.45f, titleMr.bounds.max.x + hsz.y * 0.25f) : leftX + hsz.x * 0.3f;
        if (!string.IsNullOrEmpty(mintSuffix))
        {
            titleEndX += hsz.y * 0.35f;
            var suffixMr = AddText($"CabSub_{id}", mintSuffix, new Vector3(titleEndX, hc.y, TextZ), fontH * 0.82f,
                TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, MintColor, hsz.x * 0.36f);
            if (suffixMr)
                titleEndX = Mathf.Min(hc.x + hsz.x * 0.88f, suffixMr.bounds.max.x + hsz.y * 0.25f);
        }

        float ruleLeft = titleEndX + hsz.y * 0.18f;
        float rightEdge = hc.x + hsz.x * 0.5f;
        float ruleW = rightEdge - ruleLeft;
        if (ruleW > hsz.y * 0.3f)
        {
            Color goldRuleCol = new Color(GoldTextColor.r, GoldTextColor.g, GoldTextColor.b, 0.55f);
            AddSolidQuad($"CabLinea_{id}", new Vector3(ruleLeft + ruleW * 0.5f, hc.y, DividerZ),
                new Vector2(ruleW, hsz.y * 0.06f), goldRuleCol, OrderRuleAndTrack);
        }
    }

    void BuildAttributesColumn()
    {
        BuildSectionHeader("Atributos", Loc.T("ATRIBUTOS", "ATTRIBUTES"), currentLayout.AttributesHeader,
            data.UnspentStatPoints > 0 ? PointsText(data.UnspentStatPoints) : null);

        var stats = data.Stats;
        if (stats == null) return;
        int count = Mathf.Min(stats.Length, currentLayout.StatPlusButtons.Length);
        if (count == 0) return;
        Color rowRuleCol = new Color(accentColor.r, accentColor.g, accentColor.b, 0.18f);

        HoloPanelLayout.ToLocalRect(currentLayout.AttributesHeader, contentWidth, contentHeight, out Vector2 hc, out Vector2 hsz);
        float colLeft = hc.x - hsz.x * 0.5f;
        float colRight = hc.x + hsz.x * 0.5f;
        float colW = hsz.x;

        HoloPanelLayout.ToLocalRect(currentLayout.StatPlusButtons[0], contentWidth, contentHeight, out Vector2 bc0, out Vector2 bsz0);
        float attrStepLocal = bsz0.y / 0.44f;
        if (count >= 2)
        {
            HoloPanelLayout.ToLocalRect(currentLayout.StatPlusButtons[1], contentWidth, contentHeight, out Vector2 bc1, out _);
            attrStepLocal = Mathf.Abs(bc0.y - bc1.y);
        }
        float plusGap = 10f * (contentWidth / Mathf.Max(1f, areaWidthPx));

        for (int i = 0; i < count; i++)
        {
            HoloPanelLayout.ToLocalRect(currentLayout.StatPlusButtons[i], contentWidth, contentHeight, out Vector2 bc, out Vector2 bsz);
            float rowY = bc.y;
            float lineH = attrStepLocal * 0.38f;
            float bulletSize = lineH * 0.38f;
            float bulletX = colLeft + bulletSize * 0.75f;
            AddRotatedSolidQuad($"StatBul{i}", new Vector3(bulletX, rowY, TrackAndShapeZ), new Vector2(bulletSize, bulletSize),
                45f, accentColor, OrderBarFill);

            float textLeft = bulletX + bulletSize * 1.4f;
            float valRight = data.UnspentStatPoints > 0 ? (bc.x - bsz.x * 0.5f - plusGap) : (colRight - bsz.x * 0.12f);
            AddFittedRowPair(
                $"StatL{i}", stats[i].Label ?? "", FontStyle.Normal, LabelColor,
                $"StatV{i}", stats[i].Value ?? "", FontStyle.Bold, ValueColor,
                textLeft, valRight, rowY, lineH, colW * 0.03f);

            if (data.UnspentStatPoints > 0)
            {
                bool canSpend = stats[i].CanSpend;
                Color plusBorder = canSpend ? accentColor : DiamondDimBorder;
                Color plusFill = canSpend ? new Color(0.06f, 0.15f, 0.30f, 0.85f) : DiamondDimFill;
                Color plusText = canSpend ? TitleColor : DimTextColor;
                AddShapeQuad($"StatPlusBox{i}", new Vector3(bc.x, bc.y, TrackAndShapeZ), bsz,
                    shape: 3f, accent: plusBorder, fill: plusFill, margin: 0.06f, OrderBarFill);
                AddText($"StatPlusSym{i}", "+", new Vector3(bc.x, bc.y, TextZ), bsz.y * 0.64f,
                    TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Bold, plusText, bsz.x * 0.9f);
            }

            AddSolidQuad($"StatDiv{i}", new Vector3(hc.x, rowY - attrStepLocal * 0.49f, DividerZ),
                new Vector2(colW, hsz.y * 0.045f), rowRuleCol, OrderRuleAndTrack);
        }
    }

    void BuildSkillsColumn()
    {
        BuildSectionHeader("Habilidades", Loc.T("HABILIDADES", "SKILLS"), currentLayout.SkillsHeader);

        var skills = data.Skills;
        if (skills == null) return;
        int count = Mathf.Min(skills.Length, currentLayout.SkillSlots.Length);

        for (int i = 0; i < count; i++)
        {
            var slot = skills[i];
            HoloPanelLayout.ToLocalRect(currentLayout.SkillSlots[i], contentWidth, contentHeight, out Vector2 sc, out Vector2 ssz);
            float leftEdge = sc.x - ssz.x * 0.5f;
            float rightEdge = sc.x + ssz.x * 0.5f;

            Color tint = slot.IsLearned ? (slot.IsUltimate ? SkillUltHighlight : SkillRowHighlight) : SkillUnlearnedHighlight;
            Color barCol = slot.IsLearned ? (slot.IsUltimate ? GoldTextColor : accentColor) : SkillUnlearnedBar;
            AddSolidQuad($"SkillBg{i}", new Vector3(sc.x, sc.y, DividerZ), ssz, tint, OrderRuleAndTrack);
            AddSolidQuad($"SkillBar{i}", new Vector3(leftEdge + ssz.y * 0.04f, sc.y, TrackAndShapeZ),
                new Vector2(ssz.y * 0.07f, ssz.y), barCol, OrderBarFill);

            // Diamond icon box on left.
            float diaSize = ssz.y * 0.90f;
            float diaX = leftEdge + diaSize * 0.62f;
            Color diaBorder = slot.IsLearned ? (slot.IsUltimate ? GoldTextColor : accentColor) : DiamondDimBorder;
            Color diaFill = slot.IsLearned ? DiamondActiveFill : DiamondDimFill;
            AddShapeQuad($"SkillDia{i}", new Vector3(diaX, sc.y, TrackAndShapeZ), new Vector2(diaSize, diaSize),
                shape: 2f, accent: diaBorder, fill: diaFill, margin: 0.04f, OrderBarFill);

            string diaChar = slot.IsLearned ? (slot.Initial ?? "?") : slot.LockedUntil > 0 ? "" : "+";
            Color diaTextCol = slot.IsLearned ? TitleColor : DimTextColor;
            AddText($"SkillSym{i}", diaChar, new Vector3(diaX, sc.y, TextZ), diaSize * 0.44f,
                TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Bold, diaTextCol, diaSize * 0.6f);

            // Key badge on right.
            float keySize = ssz.y * 0.56f;
            float keyX = rightEdge - keySize * 0.72f;
            Color keyBorder = slot.IsLearned ? (slot.IsUltimate ? GoldTextColor : new Color(accentColor.r, accentColor.g, accentColor.b, 0.75f)) : DiamondDimBorder;
            AddShapeQuad($"SkillKeyBox{i}", new Vector3(keyX, sc.y, TrackAndShapeZ), new Vector2(keySize, keySize),
                shape: 3f, accent: keyBorder, fill: new Color(0.03f, 0.08f, 0.16f, 0.55f), margin: 0.06f, OrderBarFill);
            AddText($"SkillKey{i}", slot.KeyNumber.ToString(), new Vector3(keyX, sc.y, TextZ), keySize * 0.56f,
                TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Normal, slot.IsLearned ? LabelColor : DimTextColor, keySize * 0.85f);

            if (!slot.IsLearned && slot.LockedUntil > 0)
                AddText($"SkillLock{i}", Loc.IsEnglish ? $"Lv. {slot.LockedUntil}" : $"Nivel {slot.LockedUntil}", new Vector3(diaX + diaSize * 0.66f, sc.y, TextZ), ssz.y * 0.36f,
                    TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, DimTextColor, ssz.x * 0.5f);

            // Learned skill name and blurb (a grey slot shows a '+' once it can be chosen, the level it asks before).
            if (slot.IsLearned)
            {
                float textX = diaX + diaSize * 0.66f;
                float textMaxW = Mathf.Max(0.01f, keyX - keySize * 0.65f - textX);
                bool hasBlurb = !string.IsNullOrWhiteSpace(slot.Blurb);
                float nameY = hasBlurb ? sc.y + ssz.y * 0.17f : sc.y;
                AddText($"SkillName{i}", slot.Name ?? "", new Vector3(textX, nameY, TextZ), ssz.y * 0.43f,
                    TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Bold, TitleColor, textMaxW);
                if (hasBlurb)
                {
                    AddText($"SkillDesc{i}", slot.Blurb, new Vector3(textX, sc.y - ssz.y * 0.19f, TextZ), ssz.y * 0.29f,
                        TextAnchor.MiddleLeft, TextAlignment.Left, FontStyle.Normal, SubtextColor, textMaxW);
                }
            }
        }
    }

    void BuildPassivesGrid()
    {
        BuildSectionHeader("Pasivas", Loc.T("PASIVAS", "PASSIVES"), currentLayout.PassivesHeader, PointsText(data.PassivePointsLeft));

        var passives = data.Passives;
        if (passives == null || passives.Length == 0) return;
        int count = Mathf.Min(passives.Length, currentLayout.PassiveSlots.Length);

        for (int i = 0; i < count; i++)
        {
            var p = passives[i];
            HoloPanelLayout.ToLocalRect(currentLayout.PassiveSlots[i], contentWidth, contentHeight, out Vector2 pc, out Vector2 psz);
            bool active = p.Rank > 0;

            float diaSize = Mathf.Min(psz.x * 0.88f, psz.y * 0.78f);
            float diaY = pc.y + psz.y * 0.5f - diaSize * 0.44f;
            Color border = active ? accentColor : DiamondDimBorder;
            Color fill = active ? DiamondActiveFill : DiamondDimFill;
            AddShapeQuad($"PasDia{i}", new Vector3(pc.x, diaY, TrackAndShapeZ), new Vector2(diaSize, diaSize),
                shape: 2f, accent: border, fill: fill, margin: 0.04f, OrderBarFill);

            AddText($"PasSym{i}", p.Initial ?? "?", new Vector3(pc.x, diaY, TextZ), diaSize * 0.40f,
                TextAnchor.MiddleCenter, TextAlignment.Center, FontStyle.Bold, active ? TitleColor : DimTextColor, diaSize * 0.58f);

            int ranks = Mathf.Max(1, p.MaxRank);
            float pipAreaW = Mathf.Min(psz.x * 0.94f, diaSize * 1.28f);
            float pipGap = pipAreaW * 0.045f;
            float pipSize = Mathf.Min((pipAreaW - pipGap * (ranks - 1)) / ranks, psz.y * 0.17f);
            float totalPipW = ranks * pipSize + (ranks - 1) * pipGap;
            float pipStartX = pc.x - totalPipW * 0.5f + pipSize * 0.5f;
            float pipY = pc.y - psz.y * 0.39f;

            for (int r = 0; r < ranks; r++)
            {
                float px = pipStartX + r * (pipSize + pipGap);
                bool filled = r < p.Rank;
                if (filled)
                {
                    AddSolidQuad($"PasPip{i}_{r}", new Vector3(px, pipY, BarFillZ), new Vector2(pipSize, pipSize), GoldTextColor, OrderBarFill);
                }
                else
                {
                    Color pipOutline = active ? GoldTextColor : new Color(GoldTextColor.r, GoldTextColor.g, GoldTextColor.b, 0.42f);
                    AddShapeQuad($"PasPip{i}_{r}", new Vector3(px, pipY, TrackAndShapeZ), new Vector2(pipSize, pipSize),
                        shape: 3f, accent: pipOutline, fill: new Color(0f, 0f, 0f, 0.35f), margin: 0.10f, OrderRuleAndTrack);
                }
            }
        }
    }

    void ClearContent()
    {
        textEntries.Clear();
        for (int i = 0; i < solidEntries.Count; i++)
        {
            var mat = solidEntries[i].Mat;
            if (mat)
            {
                ownedMaterials.Remove(mat);
                Destroy(mat);
            }
        }
        solidEntries.Clear();

        if (contentRoot)
        {
            contentRoot.gameObject.SetActive(false);
            Destroy(contentRoot.gameObject);
            contentRoot = null;
        }
    }

    void AddSolidQuad(string goName, Vector3 localPos, Vector2 size, Color color, int order) =>
        AddRotatedSolidQuad(goName, localPos, size, 0f, color, order);

    void AddRotatedSolidQuad(string goName, Vector3 localPos, Vector2 size, float angleDeg, Color color, int order)
    {
        var go = new GameObject(goName);
        go.layer = panelLayer;
        go.transform.SetParent(contentRoot, false);
        go.transform.localPosition = localPos;
        if (Mathf.Abs(angleDeg) > 0.01f)
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = ownedMeshes[0];

        var mat = new Material(LoadHoloShader()) { name = "HoloPanelSolidMat" };
        mat.SetColor(BackgroundId, ScaleRgb(color, currentDim));
        mat.SetFloat(MarginId, -1f);
        mat.SetFloat(ContentId, currentTextAlpha);
        mat.SetFloat(ZTestId, alwaysOnTop ? (float)CompareFunction.Always : (float)CompareFunction.LessEqual);
        ownedMaterials.Add(mat);

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        ConfigureRenderer(mr, order);
        solidEntries.Add(new SolidEntry { Mat = mat, Renderer = mr, BaseBackground = color });
    }

    void AddShapeQuad(string goName, Vector3 localPos, Vector2 size, float shape, Color accent, Color fill, float margin, int order)
    {
        var go = new GameObject(goName);
        go.layer = panelLayer;
        go.transform.SetParent(contentRoot, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = ownedMeshes[0];

        var mat = new Material(LoadHoloShader()) { name = "HoloPanelShapeMat" };
        mat.SetColor(AccentId, ScaleRgb(accent, currentDim));
        mat.SetColor(GoldId, ScaleRgb(GoldColor, currentDim));
        mat.SetColor(BackgroundId, ScaleRgb(fill, currentDim));
        mat.SetFloat(AspectId, size.x / Mathf.Max(0.0001f, size.y));
        mat.SetFloat(MarginId, margin);
        mat.SetFloat(ShapeId, shape);
        mat.SetFloat(ContentId, currentTextAlpha);
        mat.SetFloat(ZTestId, alwaysOnTop ? (float)CompareFunction.Always : (float)CompareFunction.LessEqual);
        ownedMaterials.Add(mat);

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        ConfigureRenderer(mr, order);
        solidEntries.Add(new SolidEntry { Mat = mat, Renderer = mr, BaseAccent = accent, BaseBackground = fill, HasAccent = true });
    }

    static string LetterSpace(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length == 1) return text ?? "";
        var sb = new System.Text.StringBuilder(text.Length * 2 - 1);
        for (int i = 0; i < text.Length; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(text[i]);
        }
        return sb.ToString();
    }

    void AddFittedRowPair(string labelName, string labelText, FontStyle labelStyle, Color labelColor,
        string valName, string valText, FontStyle valStyle, Color valColor,
        float leftX, float rightX, float y, float lineHeight, float minGap)
    {
        var (tmL, mrL) = CreateTextMesh(labelName, new Vector3(leftX, y, TextZ), lineHeight,
            TextAnchor.MiddleLeft, TextAlignment.Left, labelStyle, labelColor, richText: false);
        var (tmV, mrV) = CreateTextMesh(valName, new Vector3(rightX, y, TextZ), lineHeight,
            TextAnchor.MiddleRight, TextAlignment.Right, valStyle, valColor, richText: false);

        string safeL = labelText ?? "";
        string safeV = valText ?? "";
        tmL.text = safeL;
        tmV.text = safeV;

        float availW = Mathf.Max(0.01f, rightX - leftX - minGap);
        float wL = mrL.bounds.size.x;
        float wV = mrV.bounds.size.x;

        if (wL + wV > availW)
        {
            float scale = Mathf.Clamp((availW / Mathf.Max(0.0001f, wL + wV)) * 0.99f, MinShrinkScale, 1f);
            SetLineHeight(tmL, lineHeight * scale);
            SetLineHeight(tmV, lineHeight * scale);
            wL = mrL.bounds.size.x;
            wV = mrV.bounds.size.x;

            if (wL + wV > availW)
            {
                float minValKeep = Mathf.Min(wV, availW * 0.35f);
                float labelMaxW = Mathf.Min(wL, Mathf.Max(0.005f, availW - minValKeep));
                float valMaxW = Mathf.Max(0.005f, availW - labelMaxW);
                FitBodyOnlyEllipsis(tmL, mrL, safeL, labelMaxW, s => s);
                FitBodyOnlyEllipsis(tmV, mrV, safeV, valMaxW, s => s);
            }
        }

        textEntries.Add(new TextEntry { Mesh = tmL, Renderer = mrL, BaseColor = labelColor });
        textEntries.Add(new TextEntry { Mesh = tmV, Renderer = mrV, BaseColor = valColor });
    }

    MeshRenderer AddText(string goName, string content, Vector3 localPos, float lineHeight, TextAnchor anchor, TextAlignment alignment, FontStyle style, Color color, float maxWidth)
    {
        var (tm, mr) = CreateTextMesh(goName, localPos, lineHeight, anchor, alignment, style, color, richText: false);
        FitBodyToWidth(tm, mr, content, lineHeight, maxWidth, s => s);
        textEntries.Add(new TextEntry { Mesh = tm, Renderer = mr, BaseColor = color });
        return mr;
    }

    (TextMesh tm, MeshRenderer mr) CreateTextMesh(string goName, Vector3 localPos, float lineHeight, TextAnchor anchor, TextAlignment alignment, FontStyle style, Color color, bool richText)
    {
        var go = new GameObject(goName);
        go.layer = panelLayer;
        go.transform.SetParent(contentRoot, false);
        go.transform.localPosition = localPos + Vector3.down * (lineHeight * FontDrop);

        var tm = go.AddComponent<TextMesh>();
        tm.font = sharedFont;
        tm.fontSize = FontSize;
        tm.fontStyle = style;
        SetLineHeight(tm, lineHeight);
        tm.anchor = anchor;
        tm.alignment = alignment;
        tm.richText = richText;
        tm.color = color;

        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = sharedFont.material;
        ConfigureRenderer(mr, OrderText);
        return (tm, mr);
    }

    static void SetLineHeight(TextMesh tm, float lineHeight) =>
        tm.characterSize = lineHeight * 10f / FontSize;

    static string FitBodyToWidth(TextMesh tm, MeshRenderer mr, string body, float lineHeight, float maxWidth, Func<string, string> format)
    {
        body ??= "";
        SetLineHeight(tm, lineHeight);
        tm.text = format(body);
        if (maxWidth <= 0f || body.Length == 0 || mr.bounds.size.x <= maxWidth)
            return body;

        float scale = Mathf.Clamp((maxWidth / Mathf.Max(0.0001f, mr.bounds.size.x)) * 0.99f, MinShrinkScale, 1f);
        SetLineHeight(tm, lineHeight * scale);
        tm.text = format(body);
        if (mr.bounds.size.x <= maxWidth)
            return body;

        return FitBodyOnlyEllipsis(tm, mr, body, maxWidth, format);
    }

    static string FitBodyOnlyEllipsis(TextMesh tm, MeshRenderer mr, string body, float maxWidth, Func<string, string> format)
    {
        body ??= "";
        tm.text = format(body);
        if (maxWidth <= 0f || body.Length == 0 || mr.bounds.size.x <= maxWidth)
            return body;

        const string ellipsis = "…";
        int lo = 0;
        int hi = body.Length;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            string candidate = body.Substring(0, mid).TrimEnd() + ellipsis;
            tm.text = format(candidate);
            if (mr.bounds.size.x <= maxWidth) lo = mid;
            else hi = mid - 1;
        }
        string fitted = lo > 0 ? body.Substring(0, lo).TrimEnd() + ellipsis : ellipsis;
        tm.text = format(fitted);
        return fitted;
    }

    static Color ScaleRgb(Color color, float dim) =>
        new Color(color.r * dim, color.g * dim, color.b * dim, color.a);

    static Color WithAlpha(Color color, float alphaScale) =>
        new Color(color.r, color.g, color.b, color.a * alphaScale);

    static string FormatRichPair(string prefix, Color prefixColor, string body, Color bodyColor, float alphaScale) =>
        $"<color=#{ColorUtility.ToHtmlStringRGBA(WithAlpha(prefixColor, alphaScale))}>{prefix}</color><color=#{ColorUtility.ToHtmlStringRGBA(WithAlpha(bodyColor, alphaScale))}>{body}</color>";

    void ApplyTextAlpha()
    {
        bool visible = currentTextAlpha > 0.005f;
        for (int i = 0; i < textEntries.Count; i++)
        {
            var entry = textEntries[i];
            if (entry.Mesh)
            {
                if (entry.Prefix != null)
                {
                    entry.Mesh.color = new Color(1f, 1f, 1f, currentTextAlpha);
                    entry.Mesh.text = FormatRichPair(
                        entry.Prefix, ScaleRgb(entry.PrefixColor, currentDim),
                        entry.Body, ScaleRgb(entry.BaseColor, currentDim), currentTextAlpha);
                }
                else
                {
                    entry.Mesh.color = WithAlpha(ScaleRgb(entry.BaseColor, currentDim), currentTextAlpha);
                }
            }
            if (entry.Renderer) entry.Renderer.enabled = visible;
        }
        for (int i = 0; i < solidEntries.Count; i++)
        {
            var entry = solidEntries[i];
            if (entry.Mat)
            {
                entry.Mat.SetFloat(ContentId, currentTextAlpha);
                entry.Mat.SetColor(BackgroundId, ScaleRgb(entry.BaseBackground, currentDim));
                if (entry.HasAccent)
                {
                    entry.Mat.SetColor(AccentId, ScaleRgb(entry.BaseAccent, currentDim));
                    entry.Mat.SetColor(GoldId, ScaleRgb(GoldColor, currentDim));
                }
            }
            if (entry.Renderer) entry.Renderer.enabled = visible;
        }
    }

    static void ConfigureRenderer(MeshRenderer mr, int order)
    {
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.sortingOrder = order;
    }

    static Mesh BuildUnitQuadMesh()
    {
        var mesh = new Mesh { name = "HoloPanelQuad" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f),
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f),
        };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

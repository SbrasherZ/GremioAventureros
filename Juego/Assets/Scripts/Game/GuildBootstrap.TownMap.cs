using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// 2D interactive town map in the Parcelas tab of the Boss office menu.
// shortcut: rasterizes the town map into a CPU Texture2D and recolors at most once per second; move to a shader if zoom or pan is added.
public partial class GuildBootstrap
{
    public const int TownMapPixels = 512;
    const float TownMapRadiusPadding = 10f;
    const float TownMapSidePanelShare = 0.34f;
    const float TownMapRefreshInterval = 1f;
    const float TownMapEdgeDarken = 0.35f;
    const float TownMapHoverLighten = 0.25f;
    const float TownMapSwatchSize = 12f;
    const float TownMapHeaderFooterChrome = 165f;
    const float TownMapMinSize = 128f;

    const byte GroundGrass = 0;
    const byte GroundStreet = 1;
    const byte GroundEsplanade = 2;
    const byte GroundGuildLand = 3;

    static readonly Color MapGrassColor = new Color(0.22f, 0.36f, 0.20f);
    static readonly Color MapStreetColor = new Color(0.66f, 0.53f, 0.38f);
    static readonly Color MapEsplanadeColor = new Color(0.56f, 0.56f, 0.58f);
    static readonly Color MapGuildLandColor = new Color(0.24f, 0.28f, 0.34f);
    static readonly Color MapClosedPlotColor = new Color(0.38f, 0.38f, 0.40f);
    static readonly Color MapFreeHouseColor = new Color(0.58f, 0.78f, 0.50f);
    static readonly Color MapFreeShopColor = new Color(0.42f, 0.62f, 0.84f);
    static readonly Color MapSoldEmptyColor = new Color(0.88f, 0.78f, 0.28f);
    static readonly Color MapBuildingColor = new Color(0.90f, 0.52f, 0.18f);
    static readonly Color MapHouseColor = new Color(0.55f, 0.35f, 0.20f);
    static readonly Color MapShopColor = new Color(0.16f, 0.28f, 0.58f);
    static readonly Color MapForSaleColor = new Color(0.80f, 0.24f, 0.24f);
    static readonly Color MapFreeSiteColor = new Color(0.82f, 0.76f, 0.58f);
    static readonly Color MapParkColor = new Color(0.24f, 0.78f, 0.30f);
    static readonly Color MapFairColor = new Color(0.86f, 0.32f, 0.26f);
    static readonly Color MapTrainingGroundColor = new Color(0.72f, 0.54f, 0.34f);
    static readonly Color MapTempleColor = new Color(0.94f, 0.92f, 0.82f);
    static readonly Color MapSelectedOutlineColor = Color.white;

    static readonly (Color color, string label)[] TownMapLegend =
    {
        (MapClosedPlotColor, "Cerrada"),
        (MapFreeHouseColor, "Casa libre"),
        (MapFreeShopColor, "Tienda libre"),
        (MapSoldEmptyColor, "Vendida"),
        (MapBuildingColor, "En obra"),
        (MapHouseColor, "Casa"),
        (MapShopColor, "Tienda"),
        (MapForSaleColor, "En venta"),
        (MapFreeSiteColor, "Solar libre"),
        (MapParkColor, "Parque"),
        (MapFairColor, "Feria"),
        (MapTrainingGroundColor, "Campo"),
        (MapTempleColor, "Templo"),
    };

    static readonly string[] TownMapLegendEn =
    {
        "Closed", "Free house", "Free shop", "Sold", "Building", "House",
        "Shop", "For sale", "Free lot", "Park", "Fair", "Training", "Temple",
    };

    static string TownMapLegendLabel(int index) =>
        Loc.IsEnglish ? TownMapLegendEn[index] : TownMapLegend[index].label;

    static readonly GuildSiteKind[] AllGuildSiteKinds =
    {
        GuildSiteKind.Park,
        GuildSiteKind.Fair,
        GuildSiteKind.TrainingGround,
        GuildSiteKind.Temple,
    };

    int selectedMapPlot = -1;
    int hoveredMapPlot = -1;
    int selectedMapSite = -1;
    int hoveredMapSite = -1;
    bool confirmingSiteDemolish;
    int townMapDrawnSelected = -2;
    int townMapDrawnHovered = -2;
    int townMapDrawnSelectedSite = -2;
    int townMapDrawnHoveredSite = -2;
    int townMapCachedSeed = int.MinValue;
    TownPlan townMapCachedPlan;
    float townMapRadius;
    int[] townMapPlotIds;
    int[] townMapSiteIds;
    byte[] townMapGround;
    bool[] townMapPlotEdge;
    bool[] townMapSiteEdge;
    Color32[] townMapBuffer;
    Color32[] townMapPlotFillScratch;
    Color32[] townMapPlotEdgeScratch;
    Color32[] townMapSiteFillScratch;
    Color32[] townMapSiteEdgeScratch;
    Texture2D townMapTexture;
    bool townMapDirty = true;
    float townMapNextRefreshTime;
    Vector2 bossPlotsPanelScroll;
    GUIStyle townMapGuildLabelStyle;
    GUIStyle townMapTooltipStyle;
    int townMapStylesVersion = -1;

    public int SelectedMapPlot => selectedMapPlot;
    public int SelectedMapSite => selectedMapSite;

    public static string SiteKindName(GuildSiteKind kind) => kind switch
    {
        GuildSiteKind.Park => Loc.T("Parque", "Park"),
        GuildSiteKind.Fair => Loc.T("Feria", "Fair"),
        GuildSiteKind.TrainingGround => Loc.T("Campo de entrenamiento", "Training ground"),
        GuildSiteKind.Temple => Loc.T("Templo", "Temple"),
        _ => kind.ToString(),
    };

    static string SiteShortName(GuildSiteKind kind) => kind switch
    {
        GuildSiteKind.Park => Loc.T("Parque", "Park"),
        GuildSiteKind.Fair => Loc.T("Feria", "Fair"),
        GuildSiteKind.TrainingGround => Loc.T("Campo", "Ground"),
        GuildSiteKind.Temple => Loc.T("Templo", "Temple"),
        _ => kind.ToString(),
    };

    static string SiteKindDescription(GuildSiteKind kind) => kind switch
    {
        GuildSiteKind.Park => Loc.T("los aventureros van a charlar y descansar.", "adventurers gather here to talk and rest."),
        GuildSiteKind.Fair => Loc.T("puestos que los aventureros alquilan para vender.", "market stalls adventurers rent to sell goods."),
        GuildSiteKind.TrainingGround => Loc.T("entrenan y se baten a duelo sin morir.", "they spar and duel without lethal stakes."),
        GuildSiteKind.Temple => Loc.T("rezan; más adelante, los servicios del Templo de las Siete Lámparas.", "they pray; later unlocks the Temple of Seven Lamps services."),
        _ => "",
    };

    static string SiteKindEffect(GuildSiteKind kind) => kind switch
    {
        GuildSiteKind.Park => Loc.T("Efecto: reuniones al aire libre; quien se reúne aquí recupera ánimo y estrecha lazos.", "Effect: open-air gatherings restore morale and deepen bonds."),
        GuildSiteKind.Fair => Loc.T("Efecto: los aventureros sin tienda venden aquí lo que les sobra, mejor que a la carreta, y pagan el alquiler del puesto a la caja.", "Effect: adventurers without a shop sell spare wares here for better rates and pay stall rent into the coffers."),
        GuildSiteKind.TrainingGround => Loc.T("Efecto: los aventureros entrenan y ganan experiencia; los rivales se baten a duelo sin morir y se respetan un poco más.", "Effect: adventurers spar for XP; rivals duel safely and build mutual respect."),
        GuildSiteKind.Temple => Loc.T("Efecto: quien reza deja una ofrenda a la caja y sale bendecido: menos riesgo de morir en su próxima salida.", "Effect: visitors leave a tithe in the coffers and depart blessed, lowering lethality on their next run."),
        _ => Loc.T("(efecto: próximamente)", "(effect: coming soon)"),
    };

    public void OpenBossPlotsTab()
    {
        OpenBossMenu();
        bossTab = BossTab.Town;
        townMapDirty = true;
        RefreshTownMapTexture();
    }

    public void SelectMapPlot(int planId)
    {
        int next = HasTerritory() && territory.Plan?.Plot(planId) != null ? planId : -1;
        bool clearedSite = false;
        if (next >= 0 && selectedMapSite != -1)
        {
            selectedMapSite = -1;
            confirmingSiteDemolish = false;
            clearedSite = true;
        }
        if (selectedMapPlot == next && !clearedSite) return;
        selectedMapPlot = next;
        townMapDirty = true;
        RefreshTownMapTexture();
    }

    public void SelectMapSite(int siteId)
    {
        int next = HasTerritory() && territory.Plan?.Site(siteId) != null ? siteId : -1;
        bool clearedPlot = false;
        if (next >= 0 && selectedMapPlot != -1)
        {
            selectedMapPlot = -1;
            clearedPlot = true;
        }
        if (selectedMapSite == next && !clearedPlot) return;
        selectedMapSite = next;
        confirmingSiteDemolish = false;
        townMapDirty = true;
        RefreshTownMapTexture();
    }

    public bool BuildOnSelectedSite(GuildSiteKind kind)
    {
        if (selectedMapSite < 0 || guild == null || !HasTerritory() || territory.Plan == null) return false;
        guild.SetSiteCount(territory.Plan);
        if (!guild.StartSite(selectedMapSite, kind)) return false;
        confirmingSiteDemolish = false;
        int days = Guild.SiteCost(kind).days;
        Log($"Obra del gremio: {SiteKindName(kind)} en el solar {selectedMapSite + 1} ({(days == 1 ? "falta" : "faltan")} {days} {(days == 1 ? "día" : "días")})", LogTab.Town);
        Save();
        townMapDirty = true;
        RefreshTownMapTexture();
        return true;
    }

    public bool UpgradeSelectedFair()
    {
        if (selectedMapSite < 0 || guild == null || !guild.Sites.TryGetValue(selectedMapSite, out var site)) return false;
        if (!guild.StartFairUpgrade(selectedMapSite)) return false;
        confirmingSiteDemolish = false;
        int nextLevel = Math.Min(Guild.FairMaxLevel, site.Level + 1);
        int days = Guild.FairUpgradeCost(nextLevel).days;
        Log($"Obra del gremio: mejora de Feria a nivel {nextLevel} en el solar {selectedMapSite + 1} ({(days == 1 ? "falta" : "faltan")} {days} {(days == 1 ? "día" : "días")})", LogTab.Town);
        Save();
        RefreshTown();
        townMapDirty = true;
        RefreshTownMapTexture();
        return true;
    }

    public bool DemolishSelectedSite()
    {
        if (selectedMapSite < 0 || guild == null || !guild.Sites.TryGetValue(selectedMapSite, out var site)) return false;
        GuildSiteKind kind = site.Kind;
        string refundText = SiteRefundText(site);
        if (!guild.DemolishSite(selectedMapSite)) return false;
        confirmingSiteDemolish = false;
        Log($"Demolido: {SiteKindName(kind)} del solar {selectedMapSite + 1}, devuelve {refundText}", LogTab.Town);
        Save();
        townMapDirty = true;
        RefreshTownMapTexture();
        return true;
    }

    public void ToggleSelectedMapPlotUse()
    {
        if (selectedMapPlot < 0 || !HasTerritory()) return;
        var plot = territory.PlotByPlanId(selectedMapPlot);
        if (plot == null || plot.Occupied || guild.PlotTaken(plot.PlanId)) return;
        TogglePlotUse(plot);
        townMapDirty = true;
        RefreshTownMapTexture();
    }

    public bool BuildOnSelectedPlot()
    {
        if (selectedMapPlot < 0 || guild == null || !HasTerritory() || territory.Plan == null) return false;
        var openPlot = territory.PlotByPlanId(selectedMapPlot);
        var planPlot = territory.Plan.Plot(selectedMapPlot);
        if (openPlot == null || openPlot.Occupied || planPlot == null) return false;
        int seed = rng != null ? rng.Next() : UnityEngine.Random.Range(1, int.MaxValue);
        if (!guild.StartGuildBuild(planPlot, seed)) return false;
        PickWidestDoor(planPlot.Id);
        string kind = guild.IsBusiness(planPlot.Id) ? "tienda" : "casa";
        Log($"Obra del gremio: {kind} en la parcela {planPlot.Id + 1}, lista en {Guild.GuildBuildDays} días. En construcción, mirándola: {(kind == "casa" ? "F cambia el diseño, " : "")}R gira la puerta", LogTab.Town);
        Save();
        RefreshTown();
        townMapDirty = true;
        RefreshTownMapTexture();
        return true;
    }

    void EnsureTownMapStyles()
    {
        EnsureBossMenuStyles();
        if (townMapGuildLabelStyle != null && townMapStylesVersion == UiTheme.Version) return;
        townMapStylesVersion = UiTheme.Version;
        townMapGuildLabelStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
        };
        townMapGuildLabelStyle.normal.textColor = Color.white;
        townMapGuildLabelStyle.hover.textColor = Color.white;

        int padH = Mathf.RoundToInt(6f * UiTheme.Scale);
        int padV = Mathf.RoundToInt(3f * UiTheme.Scale);
        townMapTooltipStyle = new GUIStyle(UiTheme.Window)
        {
            fontSize = UiTheme.SmallFontSize,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            padding = new RectOffset(padH, padH, padV, padV),
        };
    }

    bool EnsureTownMapCache()
    {
        if (!HasTerritory() || territory.Plan == null) return false;
        TownPlan plan = territory.Plan;
        // shortcut: the guild learns the site count when the map is first built, move to territory setup when something else starts sites.
        guild?.SetSiteCount(territory.Plan);
        if (townMapPlotIds != null && townMapSiteIds != null && townMapGround != null && townMapPlotEdge != null && townMapSiteEdge != null
            && townMapCachedSeed == plan.Seed && townMapCachedPlan == plan)
            return true;

        townMapCachedSeed = plan.Seed;
        townMapCachedPlan = plan;

        float maxWallRadius = 0f;
        for (int deg = 0; deg <= 360; deg++)
        {
            float r = (float)plan.WallRadius(deg);
            if (r > maxWallRadius) maxWallRadius = r;
        }
        townMapRadius = maxWallRadius + TownMapRadiusPadding;

        int totalPixels = TownMapPixels * TownMapPixels;
        townMapPlotIds ??= new int[totalPixels];
        townMapSiteIds ??= new int[totalPixels];
        townMapGround ??= new byte[totalPixels];
        townMapPlotEdge ??= new bool[totalPixels];
        townMapSiteEdge ??= new bool[totalPixels];
        townMapBuffer ??= new Color32[totalPixels];
        Array.Fill(townMapPlotIds, -1);
        Array.Fill(townMapSiteIds, -1);

        float R = townMapRadius;
        float step = (2f * R) / TownMapPixels;
        var plots = plan.Plots;
        for (int i = 0; i < plots.Count; i++)
        {
            var plot = plots[i];
            var corners = plot.Corners;
            double minX = corners[0].X, maxX = corners[0].X;
            double minZ = corners[0].Z, maxZ = corners[0].Z;
            for (int c = 1; c < 4; c++)
            {
                double cx = corners[c].X, cz = corners[c].Z;
                if (cx < minX) minX = cx;
                if (cx > maxX) maxX = cx;
                if (cz < minZ) minZ = cz;
                if (cz > maxZ) maxZ = cz;
            }

            int pxMin = Mathf.Clamp(Mathf.FloorToInt(((float)minX + R) / step - 0.5f), 0, TownMapPixels - 1);
            int pxMax = Mathf.Clamp(Mathf.CeilToInt(((float)maxX + R) / step - 0.5f), 0, TownMapPixels - 1);
            int pyMin = Mathf.Clamp(Mathf.FloorToInt(((float)minZ + R) / step - 0.5f), 0, TownMapPixels - 1);
            int pyMax = Mathf.Clamp(Mathf.CeilToInt(((float)maxZ + R) / step - 0.5f), 0, TownMapPixels - 1);

            for (int py = pyMin; py <= pyMax; py++)
            {
                double wz = -R + (py + 0.5) * step;
                int rowOffset = py * TownMapPixels;
                for (int px = pxMin; px <= pxMax; px++)
                {
                    double wx = -R + (px + 0.5) * step;
                    if (PointInPlotCorners(wx, wz, corners))
                        townMapPlotIds[rowOffset + px] = plot.Id;
                }
            }
        }

        var sites = plan.GuildSites;
        for (int i = 0; i < sites.Count; i++)
        {
            var site = sites[i];
            var corners = site.Corners;
            double minX = corners[0].X, maxX = corners[0].X;
            double minZ = corners[0].Z, maxZ = corners[0].Z;
            for (int c = 1; c < 4; c++)
            {
                double cx = corners[c].X, cz = corners[c].Z;
                if (cx < minX) minX = cx;
                if (cx > maxX) maxX = cx;
                if (cz < minZ) minZ = cz;
                if (cz > maxZ) maxZ = cz;
            }

            int pxMin = Mathf.Clamp(Mathf.FloorToInt(((float)minX + R) / step - 0.5f), 0, TownMapPixels - 1);
            int pxMax = Mathf.Clamp(Mathf.CeilToInt(((float)maxX + R) / step - 0.5f), 0, TownMapPixels - 1);
            int pyMin = Mathf.Clamp(Mathf.FloorToInt(((float)minZ + R) / step - 0.5f), 0, TownMapPixels - 1);
            int pyMax = Mathf.Clamp(Mathf.CeilToInt(((float)maxZ + R) / step - 0.5f), 0, TownMapPixels - 1);

            for (int py = pyMin; py <= pyMax; py++)
            {
                double wz = -R + (py + 0.5) * step;
                int rowOffset = py * TownMapPixels;
                for (int px = pxMin; px <= pxMax; px++)
                {
                    double wx = -R + (px + 0.5) * step;
                    if (PointInPlotCorners(wx, wz, corners))
                        townMapSiteIds[rowOffset + px] = site.Id;
                }
            }
        }

        double plazaRadiusSq = TownTuning.PlazaRadius * TownTuning.PlazaRadius;
        double maxWallSq = (double)maxWallRadius * maxWallRadius;
        for (int py = 0; py < TownMapPixels; py++)
        {
            double wz = -R + (py + 0.5) * step;
            int rowOffset = py * TownMapPixels;
            for (int px = 0; px < TownMapPixels; px++)
            {
                int idx = rowOffset + px;
                int siteId = townMapSiteIds[idx];
                townMapSiteEdge[idx] = siteId >= 0 && (px == 0 || px == TownMapPixels - 1 || py == 0 || py == TownMapPixels - 1
                    || townMapSiteIds[idx - 1] != siteId
                    || townMapSiteIds[idx + 1] != siteId
                    || townMapSiteIds[idx - TownMapPixels] != siteId
                    || townMapSiteIds[idx + TownMapPixels] != siteId);

                int plotId = townMapPlotIds[idx];
                if (plotId >= 0)
                {
                    townMapPlotEdge[idx] = px == 0 || px == TownMapPixels - 1 || py == 0 || py == TownMapPixels - 1
                        || townMapPlotIds[idx - 1] != plotId
                        || townMapPlotIds[idx + 1] != plotId
                        || townMapPlotIds[idx - TownMapPixels] != plotId
                        || townMapPlotIds[idx + TownMapPixels] != plotId;
                    townMapGround[idx] = GroundGrass;
                    continue;
                }

                townMapPlotEdge[idx] = false;
                double wx = -R + (px + 0.5) * step;
                if (Territory.IsGuildLand(new Vector3((float)wx, 0f, (float)wz)))
                {
                    townMapGround[idx] = GroundGuildLand;
                }
                else
                {
                    double r2 = wx * wx + wz * wz;
                    if (r2 <= plazaRadiusSq)
                        townMapGround[idx] = GroundEsplanade;
                    else if (r2 <= maxWallSq && plan.IsStreet(wx, wz))
                        townMapGround[idx] = GroundStreet;
                    else
                        townMapGround[idx] = GroundGrass;
                }
            }
        }

        if (!townMapTexture)
        {
            townMapTexture = new Texture2D(TownMapPixels, TownMapPixels, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
        }

        if (selectedMapPlot >= plots.Count)
            selectedMapPlot = -1;
        if (selectedMapSite >= sites.Count)
        {
            selectedMapSite = -1;
            confirmingSiteDemolish = false;
        }
        townMapDirty = true;
        return true;
    }

    static bool PointInPlotCorners(double x, double z, IReadOnlyList<Point2> corners)
    {
        bool hasPos = false, hasNeg = false;
        for (int i = 0; i < 4; i++)
        {
            Point2 a = corners[i];
            Point2 b = corners[(i + 1) & 3];
            double cross = (b.X - a.X) * (z - a.Z) - (b.Z - a.Z) * (x - a.X);
            if (cross > 1e-9) hasPos = true;
            else if (cross < -1e-9) hasNeg = true;
            if (hasPos && hasNeg) return false;
        }
        return true;
    }

    void RefreshTownMapTexture()
    {
        if (!EnsureTownMapCache() || guild == null) return;

        var plots = territory.Plan.Plots;
        int plotCount = plots.Count;
        if (townMapPlotFillScratch == null || townMapPlotFillScratch.Length < plotCount)
        {
            townMapPlotFillScratch = new Color32[plotCount];
            townMapPlotEdgeScratch = new Color32[plotCount];
        }

        var homeByPlot = new Dictionary<int, Home>(guild.Homes.Count);
        foreach (var h in guild.Homes)
            homeByPlot[h.Plot] = h;

        for (int i = 0; i < plotCount; i++)
        {
            homeByPlot.TryGetValue(i, out var home);
            Color fill = PlotMapColor(i, home);
            if (i == hoveredMapPlot)
                fill = Color.Lerp(fill, Color.white, TownMapHoverLighten);
            townMapPlotFillScratch[i] = fill;
            townMapPlotEdgeScratch[i] = i == selectedMapPlot
                ? (Color32)MapSelectedOutlineColor
                : (Color32)Color.Lerp(fill, Color.black, TownMapEdgeDarken);
        }

        var sites = territory.Plan.GuildSites;
        int siteCount = sites.Count;
        if (townMapSiteFillScratch == null || townMapSiteFillScratch.Length < siteCount)
        {
            townMapSiteFillScratch = new Color32[siteCount];
            townMapSiteEdgeScratch = new Color32[siteCount];
        }

        for (int i = 0; i < siteCount; i++)
        {
            guild.Sites.TryGetValue(i, out var siteState);
            Color fill = SiteMapColor(siteState);
            if (i == hoveredMapSite)
                fill = Color.Lerp(fill, Color.white, TownMapHoverLighten);
            townMapSiteFillScratch[i] = fill;
            townMapSiteEdgeScratch[i] = i == selectedMapSite
                ? (Color32)MapSelectedOutlineColor
                : (Color32)Color.Lerp(fill, Color.black, TownMapEdgeDarken);
        }

        Color32 grass32 = MapGrassColor;
        Color32 street32 = MapStreetColor;
        Color32 esplanade32 = MapEsplanadeColor;
        Color32 guild32 = MapGuildLandColor;

        int totalPixels = TownMapPixels * TownMapPixels;
        for (int idx = 0; idx < totalPixels; idx++)
        {
            int plotId = townMapPlotIds[idx];
            if (plotId >= 0)
            {
                townMapBuffer[idx] = townMapPlotEdge[idx] ? townMapPlotEdgeScratch[plotId] : townMapPlotFillScratch[plotId];
            }
            else
            {
                int siteId = townMapSiteIds[idx];
                if (siteId >= 0)
                {
                    townMapBuffer[idx] = townMapSiteEdge[idx] ? townMapSiteEdgeScratch[siteId] : townMapSiteFillScratch[siteId];
                }
                else
                {
                    byte g = townMapGround[idx];
                    townMapBuffer[idx] = g switch
                    {
                        GroundStreet => street32,
                        GroundEsplanade => esplanade32,
                        GroundGuildLand => guild32,
                        _ => grass32,
                    };
                }
            }
        }

        townMapTexture.SetPixels32(townMapBuffer);
        townMapTexture.Apply(false);
        townMapDirty = false;
        townMapDrawnSelected = selectedMapPlot;
        townMapDrawnHovered = hoveredMapPlot;
        townMapDrawnSelectedSite = selectedMapSite;
        townMapDrawnHoveredSite = hoveredMapSite;
        townMapNextRefreshTime = Time.unscaledTime + TownMapRefreshInterval;
    }

    Color PlotMapColor(int planId, Home home)
    {
        if (territory.PlotByPlanId(planId) == null)
            return MapClosedPlotColor;
        if (home == null)
            return guild.IsBusiness(planId) ? MapFreeShopColor : MapFreeHouseColor;
        if (home.ForSale)
            return MapForSaleColor;
        if (home.Building)
            return MapBuildingColor;
        if (home.IsShop)
            return MapShopColor;
        if (home.Stage == HomeStage.Plot)
            return MapSoldEmptyColor;
        if (!home.Finished)
            return MapBuildingColor;
        return MapHouseColor;
    }

    static Color SiteMapColor(GuildSiteState site)
    {
        if (site == null) return MapFreeSiteColor;
        if (site.Building) return MapBuildingColor;
        return site.Kind switch
        {
            GuildSiteKind.Park => MapParkColor,
            GuildSiteKind.Fair => MapFairColor,
            GuildSiteKind.TrainingGround => MapTrainingGroundColor,
            GuildSiteKind.Temple => MapTempleColor,
            _ => MapFreeSiteColor,
        };
    }

    string PlotStateText(int planId, Territory.Plot openPlot, Home home)
    {
        if (openPlot == null) return Loc.T("Cerrada", "Closed");
        if (home == null) return Loc.T("Libre", "Vacant");
        if (home.ForSale)
            return home.GuildBuilt
                ? (Loc.IsEnglish ? $"For sale (guild-built): {Currency.Format(ResalePriceFor(home))}" : $"En venta (del gremio): {Currency.Format(ResalePriceFor(home))}")
                : Loc.T("En venta", "For sale");
        if (home.Building)
        {
            if (home.GuildBuilt && home.Owner == null) // once sold, the works are its owner's
                return Loc.IsEnglish ? $"Guild construction, {GuildBuildRemainingHours(home)}h left" : $"En obra del gremio, faltan {GuildBuildRemainingHours(home)} h";
            HomeStage targetStage = home.Stage < HomeStage.Manor ? home.Stage + 1 : home.Stage;
            return Loc.IsEnglish ? $"Building: {StageName(targetStage)}" : $"En obra: {StageName(targetStage)}";
        }
        if (home.IsShop) return Loc.T("Tienda", "Shop");
        if (home.Stage == HomeStage.Plot) return Loc.T("Vendida sin construir", "Sold, unbuilt");
        if (!home.Finished) return Loc.IsEnglish ? $"Building: {StageName(home.Stage)}" : $"En obra: {StageName(home.Stage)}";
        return Loc.IsEnglish ? $"House: {StageName(home.Stage)}" : $"Casa: {StageName(home.Stage)}";
    }

    int GuildBuildRemainingHours(Home home)
    {
        if (home == null || !home.Building || guild == null) return 0;
        double remainingDays = Math.Max(0.0, home.BuildStartDay + Guild.GuildBuildDays - guild.GameDays);
        return Math.Max(1, (int)Math.Ceiling(remainingDays * 24.0));
    }

    int SiteRemainingHours(GuildSiteState site)
    {
        if (site == null || !site.Building || guild == null) return 0;
        int totalDays = Guild.SiteCost(site.Kind).days;
        double remainingDays = Math.Max(0.0, site.BuildStartDay + totalDays - guild.GameDays);
        return Math.Max(1, (int)Math.Ceiling(remainingDays * 24.0));
    }

    string SiteTooltipText(int siteId, GuildSiteState site)
    {
        if (site == null) return Loc.IsEnglish ? $"Guild lot {siteId + 1} · vacant" : $"Solar {siteId + 1} · libre";
        if (site.Building) return Loc.IsEnglish ? $"Lot {siteId + 1} · Building: {SiteKindName(site.Kind)} ({SiteRemainingHours(site)}h left)" : $"Solar {siteId + 1} · En obra: {SiteKindName(site.Kind)} (faltan {SiteRemainingHours(site)} h)";
        if (site.Kind == GuildSiteKind.Fair)
        {
            int level = Math.Clamp(site.Level, 1, Guild.FairMaxLevel);
            return site.Upgrading
                ? (Loc.IsEnglish ? $"Lot {siteId + 1} · Fair Lv.{level} (upgrading to Lv.{level + 1})" : $"Solar {siteId + 1} · Feria nivel {level} (mejorando a nivel {level + 1})")
                : (Loc.IsEnglish ? $"Lot {siteId + 1} · Fair Lv.{level} ({Guild.FairStallsAt(level)} stalls)" : $"Solar {siteId + 1} · Feria nivel {level} ({Guild.FairStallsAt(level)} puestos)");
        }
        return Loc.IsEnglish ? $"Lot {siteId + 1} · {SiteKindName(site.Kind)}" : $"Solar {siteId + 1} · {SiteKindName(site.Kind)}";
    }

    int FairUpgradeRemainingDays(GuildSiteState site)
    {
        if (site == null || !site.Upgrading || guild == null) return 0;
        int totalDays = Guild.FairUpgradeCost(site.Level + 1).days;
        double remainingDays = Math.Max(0.0, site.UpgradeStartDay + totalDays - guild.GameDays);
        return Math.Max(1, (int)Math.Ceiling(remainingDays));
    }

    string FormatSiteResource(string id, int units)
    {
        if (Loc.IsEnglish)
        {
            if (id == Guild.WoodId) return $"{units} wood";
            if (id == Guild.StoneId) return $"{units} stone";
            string en = ResourceText.Name(guild, id, plural: units != 1);
            return $"{units} {(string.IsNullOrEmpty(en) ? id : en)}";
        }
        if (id == Guild.WoodId) return $"{units} de madera";
        if (id == Guild.StoneId) return $"{units} de piedra";
        var r = (guild?.Story ?? narrative)?.FindResource(id);
        string name = r != null ? (units == 1 ? r.Unit : r.Units) : id;
        return $"{units} {name}";
    }

    string FormatSiteCost((int wood, int stone, string extraId, int extraCount, int copper, int days) cost)
    {
        var (wood, stone, extraId, extraCount, copper, days) = cost;
        var parts = new List<string>(5);
        if (wood > 0) parts.Add(FormatSiteResource(Guild.WoodId, wood));
        if (stone > 0) parts.Add(FormatSiteResource(Guild.StoneId, stone));
        if (extraCount > 0 && !string.IsNullOrEmpty(extraId)) parts.Add(FormatSiteResource(extraId, extraCount));
        if (copper > 0) parts.Add(Currency.Format(copper));
        parts.Add(Loc.IsEnglish ? $"{days} {(days == 1 ? "day" : "days")}" : $"{days} {(days == 1 ? "día" : "días")}");
        return string.Join(" · ", parts);
    }

    string SiteCostText(GuildSiteKind kind) => FormatSiteCost(guild.SiteCostOf(kind));

    string FairUpgradeCostText(int toLevel) => FormatSiteCost(guild.FairUpgradeCostOf(toLevel));

    string FormatMissing((List<(string id, int units)> resources, int copper) missing, out bool anyMissing)
    {
        var (resources, copper) = missing;
        anyMissing = resources.Count > 0 || copper > 0;
        if (!anyMissing) return null;
        var parts = new List<string>(resources.Count + 1);
        for (int i = 0; i < resources.Count; i++)
            parts.Add(FormatSiteResource(resources[i].id, resources[i].units));
        if (copper > 0)
            parts.Add(Currency.Format(copper));
        return string.Join(" · ", parts);
    }

    string SiteMissingText(GuildSiteKind kind, out bool anyMissing) =>
        FormatMissing(guild.MissingForSite(kind), out anyMissing);

    string FairUpgradeMissingText(int siteId, out bool anyMissing) =>
        FormatMissing(guild.MissingForFairUpgrade(siteId), out anyMissing);

    string SiteRefundText(GuildSiteState site)
    {
        var (refundWood, refundStone, extraId, refundExtra, refundCopper) = guild.SiteDemolishRefundOf(site);
        var parts = new List<string>(4);
        if (refundWood > 0) parts.Add(FormatSiteResource(Guild.WoodId, refundWood));
        if (refundStone > 0) parts.Add(FormatSiteResource(Guild.StoneId, refundStone));
        if (refundExtra > 0 && !string.IsNullOrEmpty(extraId)) parts.Add(FormatSiteResource(extraId, refundExtra));
        if (refundCopper > 0) parts.Add(Currency.Format(refundCopper));
        return string.Join(" · ", parts);
    }

    void DrawBossPlotsTab(float menuWidth, float menuHeight)
    {
        EnsureTownMapStyles();
        if (!EnsureTownMapCache())
        {
            GUILayout.Label("El mapa del pueblo todavía no está listo.", pauseBodyStyle);
            return;
        }

        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smallW = Mathf.Round(BossSmallButtonWidth * s);
        float gap = Mathf.Round(BossPanelGap * s);

        float innerWidth = menuWidth - pauseBoxStyle.padding.horizontal;
        float panelWidth = Mathf.Round(innerWidth * TownMapSidePanelShare);
        float availLeftWidth = Mathf.Max(TownMapMinSize, innerWidth - panelWidth - gap);
        float availMapHeight = Mathf.Max(TownMapMinSize, menuHeight - Mathf.Round(TownMapHeaderFooterChrome * s));
        float mapSize = Mathf.Floor(Mathf.Min(availLeftWidth, availMapHeight));

        GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));

        // Left column: square map and legend row below it.
        GUILayout.BeginVertical(GUILayout.Width(availLeftWidth), GUILayout.ExpandHeight(true));
        Rect mapRect = GUILayoutUtility.GetRect(mapSize, mapSize, GUILayout.Width(mapSize), GUILayout.Height(mapSize));

        Vector2 mousePos = Event.current.mousePosition;
        bool insideMap = mapRect.Contains(mousePos);
        if (insideMap)
        {
            int px = Mathf.Clamp((int)((mousePos.x - mapRect.x) / mapRect.width * TownMapPixels), 0, TownMapPixels - 1);
            int py = Mathf.Clamp((int)((1f - (mousePos.y - mapRect.y) / mapRect.height) * TownMapPixels), 0, TownMapPixels - 1);
            int pixelIdx = py * TownMapPixels + px;
            hoveredMapPlot = townMapPlotIds[pixelIdx];
            hoveredMapSite = hoveredMapPlot < 0 ? townMapSiteIds[pixelIdx] : -1;
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                if (hoveredMapSite >= 0)
                {
                    SelectMapSite(hoveredMapSite);
                }
                else
                {
                    SelectMapSite(-1);
                    SelectMapPlot(hoveredMapPlot);
                }
                Event.current.Use();
            }
        }
        else
        {
            hoveredMapPlot = -1;
            hoveredMapSite = -1;
        }

        if (townMapDirty
            || selectedMapPlot != townMapDrawnSelected
            || hoveredMapPlot != townMapDrawnHovered
            || selectedMapSite != townMapDrawnSelectedSite
            || hoveredMapSite != townMapDrawnHoveredSite
            || Time.unscaledTime >= townMapNextRefreshTime)
        {
            RefreshTownMapTexture();
        }

        if (townMapTexture)
            GUI.DrawTexture(mapRect, townMapTexture);

        var gremioContent = new GUIContent(Loc.T("Gremio", "Guild"));
        Vector2 gremioSize = townMapGuildLabelStyle.CalcSize(gremioContent);
        var gremioRect = new Rect(
            mapRect.center.x - gremioSize.x * 0.5f,
            mapRect.center.y - gremioSize.y * 0.5f,
            gremioSize.x + 4f,
            gremioSize.y);
        GUI.Label(gremioRect, gremioContent, townMapGuildLabelStyle);

        if (townMapRadius > 0f && guild != null)
        {
            var planSites = territory.Plan.GuildSites;
            for (int i = 0; i < planSites.Count; i++)
            {
                var site = planSites[i];
                if (!guild.Sites.TryGetValue(site.Id, out var siteState) || siteState == null) continue;
                var siteLabel = new GUIContent(SiteShortName(siteState.Kind));
                Vector2 labelSize = townMapGuildLabelStyle.CalcSize(siteLabel);
                float cx = mapRect.x + (0.5f + (float)site.Center.X / (2f * townMapRadius)) * mapRect.width;
                float cy = mapRect.y + (0.5f - (float)site.Center.Z / (2f * townMapRadius)) * mapRect.height;
                var labelRect = new Rect(
                    cx - labelSize.x * 0.5f,
                    cy - labelSize.y * 0.5f,
                    labelSize.x + 4f,
                    labelSize.y);
                GUI.Label(labelRect, siteLabel, townMapGuildLabelStyle);
            }
        }

        GUILayout.Space(Mathf.Round(6f * s));
        DrawTownMapLegend(s, availLeftWidth);
        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();

        GUILayout.Space(gap);

        // Right column: plot price controls and selected plot or site details.
        bossPlotsPanelScroll = GUILayout.BeginScrollView(bossPlotsPanelScroll, GUILayout.Width(panelWidth), GUILayout.ExpandHeight(true));
        DrawBossPlotsSidePanel(s, btnH, smallW);
        GUILayout.EndScrollView();

        GUILayout.EndHorizontal();

        // Tooltip drawn last so it sits above the map and panel.
        string tip = null;
        if (hoveredMapPlot >= 0 && territory.Plan.Plot(hoveredMapPlot) is TownPlot hoveredPlanPlot)
        {
            var openPlot = territory.PlotByPlanId(hoveredMapPlot);
            var home = guild.Homes.Find(h => h.Plot == hoveredMapPlot);
            tip = Loc.IsEnglish
                ? $"Plot {hoveredMapPlot + 1} · {DisplayText.Of(hoveredPlanPlot.District)} · {PlotStateText(hoveredMapPlot, openPlot, home)}"
                : $"Parcela {hoveredMapPlot + 1} · {DisplayText.Of(hoveredPlanPlot.District)} · {PlotStateText(hoveredMapPlot, openPlot, home)}";
        }
        else if (hoveredMapSite >= 0 && territory.Plan.Site(hoveredMapSite) != null)
        {
            guild.Sites.TryGetValue(hoveredMapSite, out var hoveredSiteState);
            tip = SiteTooltipText(hoveredMapSite, hoveredSiteState);
        }

        if (tip != null)
        {
            var tipContent = new GUIContent(tip);
            Vector2 tipSize = townMapTooltipStyle.CalcSize(tipContent);
            float tipW = Mathf.Ceil(tipSize.x) + 4f;
            float tipH = Mathf.Ceil(tipSize.y) + 2f;
            float tipX = Mathf.Min(mousePos.x + 14f * s, menuWidth - tipW - 16f * s);
            float tipY = Mathf.Max(4f, mousePos.y - tipH - 6f * s);
            GUI.Label(new Rect(tipX, tipY, tipW, tipH), tipContent, townMapTooltipStyle);
        }
    }

    void DrawTownMapLegend(float s, float maxWidth)
    {
        float swatchSize = Mathf.Round(TownMapSwatchSize * s);
        float itemGap = Mathf.Round(8f * s);
        float swatchGap = Mathf.Round(3f * s);
        Texture2D white = Texture2D.whiteTexture;

        float rowWidth = 0f;
        GUILayout.BeginHorizontal();
        for (int i = 0; i < TownMapLegend.Length; i++)
        {
            var (color, _) = TownMapLegend[i];
            var content = new GUIContent(TownMapLegendLabel(i));
            Vector2 textSize = UiTheme.WindowSmall.CalcSize(content);
            float itemWidth = swatchSize + swatchGap + Mathf.Ceil(textSize.x);
            if (rowWidth > 0f && rowWidth + itemGap + itemWidth > maxWidth)
            {
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(2f * s));
                GUILayout.BeginHorizontal();
                rowWidth = 0f;
            }
            if (rowWidth > 0f)
            {
                GUILayout.Space(itemGap);
                rowWidth += itemGap;
            }
            float rowH = Mathf.Max(swatchSize, Mathf.Ceil(textSize.y));
            Rect swatchRect = GUILayoutUtility.GetRect(swatchSize, rowH, GUILayout.Width(swatchSize), GUILayout.Height(rowH));
            Rect box = new Rect(swatchRect.x, swatchRect.y + (rowH - swatchSize) * 0.5f, swatchSize, swatchSize);
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(box, white);
            GUI.color = prev;
            GUILayout.Space(swatchGap);
            GUILayout.Label(content, UiTheme.WindowSmall, GUILayout.Height(rowH), GUILayout.ExpandWidth(false));
            rowWidth += itemWidth;
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    void DrawBossPlotsSidePanel(float s, float btnH, float smallW)
    {
        GUILayout.BeginHorizontal();
        CoinIcons.LayoutLabel(
            Loc.IsEnglish
                ? $"Plot price: {Currency.Format(guild.PlotPrice)}"
                : $"Precio de la parcela: {Currency.Format(guild.PlotPrice)}",
            pauseBodyStyle, GUILayout.ExpandWidth(false));
        GUILayout.Space(Mathf.Round(8f * s));
        if (GUILayout.Button("−", UiTheme.Button, GUILayout.Width(smallW), GUILayout.Height(btnH)))
        {
            ChangePlotPrice(-1);
            townMapDirty = true;
            RefreshTownMapTexture();
        }
        if (GUILayout.Button("+", UiTheme.Button, GUILayout.Width(smallW), GUILayout.Height(btnH)))
        {
            ChangePlotPrice(1);
            townMapDirty = true;
            RefreshTownMapTexture();
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(2f * s));
        CoinIcons.LayoutLabel(
            (Loc.IsEnglish ? "Districts: " : "Barrios: ")
            + $"{DisplayText.Of(District.Noble)} {Currency.Format(guild.PriceFor(TownTuning.NoblePriceFactor))} · "
            + $"{DisplayText.Of(District.Middle)} {Currency.Format(guild.PriceFor(TownTuning.MiddlePriceFactor))} · "
            + $"{DisplayText.Of(District.Outer)} {Currency.Format(guild.PriceFor(TownTuning.OuterPriceFactor))}", pauseBodyStyle);

        GUILayout.Space(Mathf.Round(12f * s));

        var planSite = selectedMapSite >= 0 ? territory.Plan.Site(selectedMapSite) : null;
        if (planSite != null)
        {
            DrawSelectedSitePanel(planSite.Id, s, btnH);
            return;
        }

        var planPlot = selectedMapPlot >= 0 ? territory.Plan.Plot(selectedMapPlot) : null;
        if (planPlot == null)
        {
            GUILayout.Label(Loc.T("Haz clic en una parcela o un solar del mapa.", "Click a plot or site on the map."), pauseBodyStyle);
            return;
        }

        int planId = planPlot.Id;
        var openPlot = territory.PlotByPlanId(planId);
        var home = guild.Homes.Find(h => h.Plot == planId);
        bool isBusiness = (home != null && home.IsShop) || guild.IsBusiness(planId);
        int price = home != null && home.ForSale ? ResalePriceFor(home) : openPlot != null ? PlotPrice(openPlot) : guild.PriceFor(planPlot);
        string stateText = PlotStateText(planId, openPlot, home);
        string nobody = Loc.T("nadie", "nobody");
        string ownerName = home?.Owner != null ? home.Owner.ShownName : nobody;
        string residentName = home != null && !home.IsShop && home.Owner != null ? home.Owner.ShownName : nobody;

        var presentNames = new List<string>();
        foreach (var npc in NpcsThisFrame())
        {
            if (npc && npc.Data != null && territory.PlotAt(npc.transform.position)?.PlanId == planId)
                presentNames.Add(SeenName(npc.Data));
        }
        presentNames.Sort(StringComparer.CurrentCulture);
        string presentText = presentNames.Count > 0 ? string.Join(", ", presentNames) : nobody;

        GUILayout.Label(
            Loc.IsEnglish
                ? $"Plot {planId + 1} ({DisplayText.Of(planPlot.District)})"
                : $"Parcela {planId + 1} ({DisplayText.Of(planPlot.District)})",
            pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.Label(Loc.IsEnglish ? $"Zoning: {(isBusiness ? "Shop" : "House")}" : $"Uso: {(isBusiness ? "Tienda" : "Casa")}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        CoinIcons.LayoutLabel(Loc.IsEnglish ? $"Price: {Currency.Format(price)}" : $"Precio: {Currency.Format(price)}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(Loc.IsEnglish ? $"Status: {stateText}" : $"Estado: {stateText}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(Loc.IsEnglish ? $"Owner: {ownerName}" : $"Dueño: {ownerName}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(Loc.IsEnglish ? $"Residents: {residentName}" : $"Viven ahí: {residentName}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(Loc.IsEnglish ? $"Currently on plot: {presentText}" : $"Ahora en la parcela: {presentText}", pauseBodyStyle);

        bool isFree = openPlot != null && !openPlot.Occupied && !guild.PlotTaken(planId);
        if (isFree)
        {
            GUILayout.Space(Mathf.Round(10f * s));
            string buttonLabel = isBusiness ? Loc.T("Cambiar a casa", "Switch to house") : Loc.T("Cambiar a tienda", "Switch to shop");
            if (GUILayout.Button(buttonLabel, UiTheme.Button, GUILayout.Height(btnH)))
                ToggleSelectedMapPlotUse();

            GUILayout.Space(Mathf.Round(10f * s));
            GUILayout.Label(Loc.T("Construir para vender", "Build to sell"), pauseHeadingStyle);
            GUILayout.Space(Mathf.Round(2f * s));
            CoinIcons.LayoutLabel(GuildBuildCostText(planPlot), pauseBodyStyle);
            var previewHome = new Home
            {
                GuildBuilt = true,
                IsShop = isBusiness,
                Stage = isBusiness ? HomeStage.Plot : HomeStage.Cottage,
                Plot = planId,
            };
            int askingPrice = guild.ResalePrice(previewHome, territory.Plan);
            GUILayout.Space(Mathf.Round(2f * s));
            CoinIcons.LayoutLabel(Loc.IsEnglish ? $"Resale price: {Currency.Format(askingPrice)}" : $"Se venderá a: {Currency.Format(askingPrice)}", pauseBodyStyle);

            string missingText = GuildBuildMissingText(planPlot, out bool anyMissing);
            if (anyMissing)
            {
                GUILayout.Space(Mathf.Round(2f * s));
                CoinIcons.LayoutLabel(Loc.IsEnglish ? $"Missing: {missingText}" : $"Falta: {missingText}", pauseBodyStyle);
            }

            GUILayout.Space(Mathf.Round(4f * s));
            bool prevEnabled = GUI.enabled;
            GUI.enabled = prevEnabled && !anyMissing;
            if (GUILayout.Button(Loc.T("Construir", "Build"), UiTheme.Button, GUILayout.Height(btnH)))
                BuildOnSelectedPlot();
            GUI.enabled = prevEnabled;
        }
    }

    string GuildBuildCostText(TownPlot planPlot)
    {
        var (wood, stone, workers, days) = guild.GuildBuildCost(planPlot);
        return Loc.IsEnglish
            ? $"{FormatSiteResource(Guild.WoodId, wood)} · {FormatSiteResource(Guild.StoneId, stone)} · workers {Currency.Format(workers)} · {days} {(days == 1 ? "day" : "days")}"
            : $"{FormatSiteResource(Guild.WoodId, wood)} · {FormatSiteResource(Guild.StoneId, stone)} · obreros {Currency.Format(workers)} · {days} {(days == 1 ? "día" : "días")}";
    }

    string GuildBuildMissingText(TownPlot planPlot, out bool anyMissing)
    {
        var (wood, stone, copper) = guild.MissingForGuildBuild(planPlot);
        anyMissing = wood > 0 || stone > 0 || copper > 0;
        if (!anyMissing) return null;
        var parts = new List<string>(3);
        if (wood > 0) parts.Add(FormatSiteResource(Guild.WoodId, wood));
        if (stone > 0) parts.Add(FormatSiteResource(Guild.StoneId, stone));
        if (copper > 0) parts.Add(Currency.Format(copper));
        return string.Join(" · ", parts);
    }

    void DrawSelectedSitePanel(int siteId, float s, float btnH)
    {
        guild.Sites.TryGetValue(siteId, out var siteState);
        GUILayout.Label(Loc.IsEnglish ? $"Guild Lot {siteId + 1}" : $"Solar {siteId + 1}", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(6f * s));

        if (siteState == null)
        {
            GUILayout.Label(Loc.T("Estado: Libre", "Status: Vacant"), pauseBodyStyle);
            for (int i = 0; i < AllGuildSiteKinds.Length; i++)
            {
                var kind = AllGuildSiteKinds[i];
                GUILayout.Space(Mathf.Round(10f * s));
                GUILayout.Label(SiteKindName(kind), pauseHeadingStyle);
                GUILayout.Space(Mathf.Round(2f * s));
                GUILayout.Label($"{SiteKindDescription(kind)} {SiteKindEffect(kind)}", pauseBodyStyle);
                GUILayout.Space(Mathf.Round(2f * s));
                CoinIcons.LayoutLabel(SiteCostText(kind), pauseBodyStyle);

                string missingText = SiteMissingText(kind, out bool anyMissing);
                if (anyMissing)
                {
                    GUILayout.Space(Mathf.Round(2f * s));
                    CoinIcons.LayoutLabel(Loc.IsEnglish ? $"Missing: {missingText}" : $"Falta: {missingText}", pauseBodyStyle);
                }

                GUILayout.Space(Mathf.Round(4f * s));
                bool prevEnabled = GUI.enabled;
                GUI.enabled = prevEnabled && !anyMissing;
                if (GUILayout.Button(Loc.T("Construir", "Build"), UiTheme.Button, GUILayout.Height(btnH)))
                    BuildOnSelectedSite(kind);
                GUI.enabled = prevEnabled;
            }
            return;
        }

        if (siteState.Building)
        {
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"Status: Under construction — {SiteKindName(siteState.Kind)}, finishes in {SiteRemainingHours(siteState)}h"
                    : $"Estado: En obra: {SiteKindName(siteState.Kind)}, termina en {SiteRemainingHours(siteState)} h",
                pauseBodyStyle);
            return;
        }

        GUILayout.Label(Loc.IsEnglish ? $"Status: {SiteKindName(siteState.Kind)}" : $"Estado: {SiteKindName(siteState.Kind)}", pauseBodyStyle);
        if (siteState.Kind == GuildSiteKind.Fair)
        {
            int level = Math.Clamp(siteState.Level, 1, Guild.FairMaxLevel);
            int stalls = Guild.FairStallsAt(level);
            GUILayout.Space(Mathf.Round(2f * s));
            GUILayout.Label(Loc.IsEnglish ? $"Level {level} ({stalls} stalls)" : $"Nivel {level} ({stalls} puestos)", pauseBodyStyle);
        }
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(SiteKindEffect(siteState.Kind), pauseBodyStyle);
        if (siteState.Kind == GuildSiteKind.Fair)
        {
            int level = Math.Clamp(siteState.Level, 1, Guild.FairMaxLevel);
            if (siteState.Upgrading)
            {
                int nextLevel = Math.Min(Guild.FairMaxLevel, level + 1);
                int days = FairUpgradeRemainingDays(siteState);
                GUILayout.Space(Mathf.Round(6f * s));
                GUILayout.Label(
                    Loc.IsEnglish
                        ? $"Upgrading to level {nextLevel} (finishes in {days} {(days == 1 ? "day" : "days")})"
                        : $"Mejorando a nivel {nextLevel} (termina en {days} {(days == 1 ? "día" : "días")})",
                    pauseBodyStyle);
            }
            else if (level < Guild.FairMaxLevel)
            {
                int nextLevel = level + 1;
                GUILayout.Space(Mathf.Round(8f * s));
                CoinIcons.LayoutLabel(FairUpgradeCostText(nextLevel), pauseBodyStyle);
                string missingText = FairUpgradeMissingText(siteId, out bool anyMissing);
                if (anyMissing)
                {
                    GUILayout.Space(Mathf.Round(2f * s));
                    CoinIcons.LayoutLabel(Loc.IsEnglish ? $"Missing: {missingText}" : $"Falta: {missingText}", pauseBodyStyle);
                }
                GUILayout.Space(Mathf.Round(4f * s));
                bool prevEnabled = GUI.enabled;
                GUI.enabled = prevEnabled && !anyMissing;
                if (GUILayout.Button(Loc.IsEnglish ? $"Upgrade to level {nextLevel}" : $"Mejorar a nivel {nextLevel}", UiTheme.Button, GUILayout.Height(btnH)))
                    UpgradeSelectedFair();
                GUI.enabled = prevEnabled;
            }
        }
        if (siteState.Kind == GuildSiteKind.Temple)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            GUILayout.Label(Loc.T("Trasladar la llama (reasignar estadísticas): aún no.", "Transfer the flame (respec stats): coming soon."), pauseBodyStyle);
            GUILayout.Label(Loc.T("Lavar la Marca: aún no.", "Cleanse the Mark: coming soon."), pauseBodyStyle);
            GUILayout.Label(Loc.T("Agua bendita: aún no.", "Holy water: coming soon."), pauseBodyStyle);
            GUILayout.Label(Loc.T("Velas para el muro de caídos: aún no.", "Candles for the wall of the fallen: coming soon."), pauseBodyStyle);
        }
        GUILayout.Space(Mathf.Round(10f * s));
        string demolishLabel = confirmingSiteDemolish
            ? Loc.T("¿Seguro? Demoler", "Confirm demolish?")
            : Loc.T("Demoler (devuelve la mitad)", "Demolish (50% refund)");
        if (GUILayout.Button(demolishLabel, UiTheme.Button, GUILayout.Height(btnH)))
        {
            if (!confirmingSiteDemolish)
            {
                confirmingSiteDemolish = true;
                HudKit.Settle(); // the question is read before it is answered
            }
            else if (!HudKit.Settling) DemolishSelectedSite();
        }
    }
}

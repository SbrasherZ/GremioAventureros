using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using State = AdventurerNpc.State;

// Boss office menu opened with E at the Boss chair: adventurers, till and guild overview without pausing the simulation.
public partial class GuildBootstrap
{
    const float BossChairReach = 2.2f; // reachable from in front of the desk too (desk between the Boss and the chair)
    const float BossMenuWidth = 880f; // wide enough for four figures in a row and the hire rows on one line
    const float BossMenuHeight = 580f;
    const float BossFactLabelWidth = 170f, BossSettingValueWidth = 250f;
    const float BossHirePriceWidth = 100f, BossHireSpeedWidth = 170f, BossHireButtonWidth = 110f, BossShiftLeftWidth = 190f;
    const float BossStockUnitsWidth = 70f, BossStockPriceWidth = 110f;
    const float BossTabHeight = 28f;
    const float BossButtonHeight = 28f;
    const float BossSmallButtonWidth = 34f;
    const float BossSortButtonWidth = 80f;
    const float BossHappinessSortWidthFactor = 1.4f; // «Felicidad» is longer than «Rango» and «Plata»
    const float BossCloseButtonWidth = 90f;
    const float BossPanelGap = 10f;
    const float BossSheetScrollPadding = 16f;
    const float BossPlotsScreenShare = 0.92f;

    enum BossTab { Adventurers, Till, Guild, Town, Plots, Errands, Letters }
    static readonly int[] TillContributions = { 10, 100, 1000 }; // copper, from the Boss's purse

    enum BossAdventurerSort { Rank, Copper, Happiness }

    static readonly string[] BossTabNames = { "Aventureros", "Caja", "Gremio", "Pueblo", "Parcelas", "Encargos", "Cartas" };

    bool showBossMenu;
    BossTab bossTab = BossTab.Adventurers;

    public bool BossMenuShown => showBossMenu;
    public bool BossPlotsTabShown => showBossMenu && bossTab == BossTab.Plots;
    BossAdventurerSort bossAdventurerSort = BossAdventurerSort.Rank;
    Adventurer selectedBossAdventurer;
    Vector2 bossAdventurerScroll, bossSheetScroll, bossGuildScroll, bossTownScroll, bossTillScroll;
    GUIStyle bossListItemStyle, bossCalendarStyle;
    int bossMenuStylesVersion = -1;

    bool AtBossChair
    {
        get
        {
            if (!player || AdventurerMode || GuildHall.BossChairSpot == Vector3.zero) return false; // the chair is the Boss's
            Vector3 p = player.transform.position, c = GuildHall.BossChairSpot;
            float dx = p.x - c.x, dz = p.z - c.z;
            return dx * dx + dz * dz <= BossChairReach * BossChairReach;
        }
    }

    const float MailboxReach = BossChairReach; // 2.2 m
    const float MailboxCenterHeight = 0.9f;
    const float MailboxLookMinDot = 0.25f;

    bool AtMailbox
    {
        get
        {
            if (!player || AdventurerMode || GuildHall.MailboxSpot == Vector3.zero || !GuildHall.HallMailbox) return false;
            Vector3 p = player.transform.position, m = GuildHall.MailboxSpot;
            float dx = p.x - m.x, dz = p.z - m.z;
            if (dx * dx + dz * dz > MailboxReach * MailboxReach) return false;
            if (!cam) return true;
            Vector3 toBox = m + Vector3.up * MailboxCenterHeight - cam.position;
            return toBox.sqrMagnitude < 0.0001f || Vector3.Dot(cam.forward, toBox.normalized) >= MailboxLookMinDot;
        }
    }

    bool BossMenuOpen(Keyboard keyboard)
    {
        if (showBossMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseBossMenu();
            return true;
        }

        if (!building && keyboard.eKey.wasPressedThisFrame)
        {
            if (AtBossChair) { OpenBossMenu(); return true; }
            if (AtMailbox) { OpenBossMenu(BossTab.Letters); return true; }
        }
        return false;
    }

    void OpenBossMenu()
    {
        if (showBossMenu) return;
        showBossMenu = true;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        NotifyTutorialBossDeskOpened();
    }

    void OpenBossMenu(BossTab tab)
    {
        bossTab = tab;
        OpenBossMenu();
    }

    void CloseBossMenu()
    {
        if (!showBossMenu) return;
        showBossMenu = false;
        ClearModerationUiState();
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void EnsureBossMenuStyles()
    {
        EnsurePauseStyles();
        if (bossListItemStyle != null && bossMenuStylesVersion == UiTheme.Version) return;
        bossMenuStylesVersion = UiTheme.Version;
        int padH = Mathf.RoundToInt(8f * UiTheme.Scale);
        int padV = Mathf.RoundToInt(5f * UiTheme.Scale);
        bossListItemStyle = new GUIStyle(UiTheme.Button)
        {
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(padH, padH, padV, padV),
            wordWrap = false,
            clipping = TextClipping.Clip,
        };
        bossCalendarStyle = new GUIStyle(pauseBodyStyle) { richText = true };
    }

    void DrawCloseKeyHint()
    {
        float s = UiTheme.Scale;
        float minKeyW = Mathf.Round(22f * s);
        float gap = Mathf.Round(5f * s);
        var eContent = new GUIContent("E");
        Vector2 eSize = UiTheme.KeyCap.CalcSize(eContent);
        float eW = Mathf.Max(minKeyW, Mathf.Ceil(eSize.x) + 2f);
        var oContent = new GUIContent("o");
        Vector2 oSize = UiTheme.WindowSmall.CalcSize(oContent);
        var escContent = new GUIContent("Esc");
        Vector2 escSize = UiTheme.KeyCap.CalcSize(escContent);
        float escW = Mathf.Max(minKeyW, Mathf.Ceil(escSize.x) + 2f);
        float rowH = Mathf.Max(Mathf.Ceil(eSize.y), Mathf.Ceil(escSize.y));

        GUILayout.Label(eContent, UiTheme.KeyCap, GUILayout.Width(eW), GUILayout.Height(rowH));
        GUILayout.Space(gap);
        GUILayout.Label(oContent, UiTheme.WindowSmall, GUILayout.Width(Mathf.Ceil(oSize.x) + 2f), GUILayout.Height(rowH));
        GUILayout.Space(gap);
        GUILayout.Label(escContent, UiTheme.KeyCap, GUILayout.Width(escW), GUILayout.Height(rowH));
        GUILayout.Space(gap);
        GUILayout.Label("cerrar", UiTheme.WindowSmall, GUILayout.Height(rowH));
    }

    const float BossCrestSize = 38f;
    const int BossCrestPixels = 96;

    void DrawBossMenu()
    {
        if (!showBossMenu) return;
        EnsureBossMenuStyles();

        float s = UiTheme.Scale;
        bool isPlotsTab = bossTab == BossTab.Plots;
        float width = isPlotsTab
            ? Mathf.Round(Screen.width * BossPlotsScreenShare)
            : Mathf.Min(Mathf.Round(BossMenuWidth * s), Screen.width - 40f);
        float height = isPlotsTab
            ? Mathf.Round(Screen.height * BossPlotsScreenShare)
            : Mathf.Min(Mathf.Round(BossMenuHeight * s), Screen.height - 40f);
        float tabH = Mathf.Round(BossTabHeight * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, pauseBoxStyle);
        var bossTitle = new GUIContent($"[ {guild.Name} · Oficina del Jefe ]");
        GUILayout.Label(bossTitle, pauseTitleStyle);
        if (Event.current.type == EventType.Repaint && guild.Crest != null)
        {
            // The guild's shield, beside the centred title.
            var titleRect = GUILayoutUtility.GetLastRect();
            float side = Mathf.Round(BossCrestSize * s), half = Mathf.Min(pauseTitleStyle.CalcSize(bossTitle).x, titleRect.width) * 0.5f;
            float crestX = Mathf.Max(titleRect.x, titleRect.center.x - half - side - Mathf.Round(6f * s));
            GUI.DrawTexture(new Rect(crestX, titleRect.center.y - side * 0.5f, side, side), CrestArt.Shield(guild.Crest, BossCrestPixels), ScaleMode.ScaleToFit);
        }
        GUILayout.Space(Mathf.Round(8f * s));

        GUILayout.BeginHorizontal();
        for (int i = 0; i < BossTabNames.Length; i++)
        {
            var tab = (BossTab)i;
            GUI.contentColor = tab == bossTab ? UiTheme.AccentColor : Color.white;
            if (UiTheme.FitButton(BossTabNames[i], UiTheme.Button, tabH))
                bossTab = tab;
        }
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(8f * s));

        switch (bossTab)
        {
            case BossTab.Adventurers: DrawBossAdventurersTab(width); break;
            case BossTab.Till: DrawBossTillTab(); break;
            case BossTab.Guild: DrawBossGuildTab(); break;
            case BossTab.Town: DrawBossTownTab(); break;
            case BossTab.Plots: DrawBossPlotsTab(width, height); break;
            case BossTab.Errands: DrawBossErrandsTab(width); break;
            case BossTab.Letters: DrawBossLettersTab(width); break;
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton("Cerrar", UiTheme.Button, closeW, btnH))
            CloseBossMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        UiTheme.Corners(area);
    }

    // The roster tab's rows, built once per frame: OnGUI runs several events a frame and the search, sort and text are not cheap.
    readonly List<Adventurer> bossRosterRows = new List<Adventurer>();
    readonly List<string> bossRosterLines = new List<string>();
    readonly Dictionary<Adventurer, AdventurerNpc> bossRosterNpcs = new Dictionary<Adventurer, AdventurerNpc>();
    int bossRosterFrame = -1;

    void RebuildBossRoster()
    {
        bossRosterFrame = Time.frameCount;
        var npcByData = bossRosterNpcs;
        npcByData.Clear();
        foreach (var n in FindObjectsByType<AdventurerNpc>())
            if (n && n.Data != null) npcByData[n.Data] = n;

        var list = bossRosterRows;
        list.Clear();
        list.AddRange(guild.Adventurers);
        list.Sort((a, b) =>
        {
            int cmp = bossAdventurerSort == BossAdventurerSort.Copper ? b.Copper.CompareTo(a.Copper)
                : bossAdventurerSort == BossAdventurerSort.Happiness ? a.Happiness.CompareTo(b.Happiness) // the unhappiest first
                : b.Rank.CompareTo(a.Rank);
            if (cmp != 0) return cmp;
            cmp = b.Rank.CompareTo(a.Rank);
            if (cmp != 0) return cmp;
            cmp = b.Level.CompareTo(a.Level);
            if (cmp != 0) return cmp;
            return string.Compare(a.ShownName, b.ShownName, StringComparison.CurrentCulture);
        });
        bossRosterLines.Clear();
        foreach (var a in list)
        {
            npcByData.TryGetValue(a, out var npc);
            string marker = AdventurerLocationMarker(npc);
            string mood = a == guild.PlayerAdventurer ? "" : $" · felicidad {a.Happiness}"; // discontent: the row turns red
            bossRosterLines.Add($"{SpanishText.Polish(a.ShownName)} · {DisplayText.ClassOf(a)} · {a.Rank}·nv {a.Level}{mood} · {marker}");
        }
    }

    void DrawBossAdventurersTab(float menuWidth)
    {
        float s = UiTheme.Scale;
        float sortW = Mathf.Round(BossSortButtonWidth * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        if (bossRosterFrame != Time.frameCount) RebuildBossRoster();
        var npcByData = bossRosterNpcs;
        var list = bossRosterRows;

        if (selectedBossAdventurer != null && !guild.Adventurers.Contains(selectedBossAdventurer))
            selectedBossAdventurer = null;

        GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));

        // Left column: sort buttons and scrolling adventurer list.
        GUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        GUILayout.BeginHorizontal();
        GUILayout.Label("Orden:", pauseBodyStyle, GUILayout.ExpandWidth(false));
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Rank ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton("Rango", UiTheme.Button, sortW, btnH))
            bossAdventurerSort = BossAdventurerSort.Rank;
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Copper ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton("Plata", UiTheme.Button, sortW, btnH))
            bossAdventurerSort = BossAdventurerSort.Copper;
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Happiness ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton("Felicidad", UiTheme.Button, Mathf.Round(sortW * BossHappinessSortWidthFactor), btnH))
            bossAdventurerSort = BossAdventurerSort.Happiness;
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(4f * s));

        bossAdventurerScroll = GUILayout.BeginScrollView(bossAdventurerScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (list.Count == 0)
        {
            GUILayout.Label("No hay aventureros en el gremio.", pauseBodyStyle);
        }
        else
        {
            for (int row = 0; row < list.Count; row++)
            {
                var a = list[row];
                string line = bossRosterLines[row];
                GUI.contentColor = a == selectedBossAdventurer ? UiTheme.AccentColor
                    : a != guild.PlayerAdventurer && Guild.IsDiscontent(a) ? UiTheme.ToneColor(UiTheme.Tone.Risk, bossListItemStyle) : Color.white;
                if (UiTheme.FitButton(line, bossListItemStyle, Mathf.Ceil(bossListItemStyle.CalcSize(new GUIContent(line)).y)))
                {
                    if (selectedBossAdventurer != a) ClearModerationUiState();
                    selectedBossAdventurer = a;
                }
            }
            GUI.contentColor = Color.white;
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();

        GUILayout.Space(Mathf.Round(BossPanelGap * s));

        // Right column: sheet of the selected adventurer.
        float rightWidth = Mathf.Min(Mathf.Round((SheetWidth + BossSheetScrollPadding) * s), menuWidth * 0.5f);
        bossSheetScroll = GUILayout.BeginScrollView(bossSheetScroll, GUILayout.Width(rightWidth), GUILayout.ExpandHeight(true));
        if (selectedBossAdventurer != null)
        {
            npcByData.TryGetValue(selectedBossAdventurer, out var selectedNpc);
            DrawAdventurerSheet(selectedBossAdventurer, selectedNpc);
        }
        else
        {
            GUILayout.Label("Elegí un aventurero de la lista.", pauseBodyStyle);
        }
        GUILayout.EndScrollView();

        GUILayout.EndHorizontal();
    }

    static string AdventurerLocationMarker(AdventurerNpc npc)
    {
        if (npc == null) return "en el gremio";
        return npc.Current switch
        {
            State.ToDoor or State.OnMission or State.Returning or State.Escorting => "de misión",
            State.ToHome or State.Home => "en casa",
            State.Strolling => "en el pueblo",
            State.Gathering => "en la plaza",
            _ => "en el gremio",
        };
    }

    void DrawBossTillTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smallW = Mathf.Round(BossSmallButtonWidth * s);
        float factW = Mathf.Round(BossFactLabelWidth * s);
        float valueW = Mathf.Round(BossSettingValueWidth * s);
        float gap = Mathf.Round(4f * s);
        GUIStyle body = pauseBodyStyle;
        Color accent = UiTheme.AccentColor;

        bossTillScroll = GUILayout.BeginScrollView(bossTillScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        // The money, big.
        GUILayout.BeginHorizontal();
        UiTheme.Figure("Caja", Currency.Format(guild.Copper), null, body, UiTheme.Tone.Money);
        UiTheme.Figure("Deuda", Currency.Format(guild.Debt), null, body, guild.Debt > 0 ? UiTheme.Tone.Risk : UiTheme.Tone.Plain);
        UiTheme.Figure("Recursos", guild.StockUnits == 1 ? "1 unidad" : $"{guild.StockUnits} unidades",
            guild.StockUnits > 0 ? $"≈{Currency.Format(guild.StockValue)} hoy" : null, body);
        GUILayout.EndHorizontal();

        UiTheme.Block("Tu plata", body, accent);
        UiTheme.Fact("Tus monedas", Currency.Format(guild.BossCopper), body, factW, UiTheme.Tone.Money);
        UiTheme.Fact("Sueldo diario", $"{Currency.Format(guild.BossSalary)} de la Corona, al amanecer (rango {guild.Rank})", body, factW);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell("Aportar a la caja", body, factW, btnH, UiTheme.Tone.Dim);
        foreach (int amount in TillContributions)
        {
            bool can = guild.BossCopper >= amount;
            GUI.enabled = can;
            if (UiTheme.FitButton(Currency.Format(amount), can ? UiTheme.Button : UiTheme.ButtonOff, valueW / 2f, btnH) && guild.ContributeToTill(amount))
            {
                Log($"Aportaste {Currency.Format(amount)} a la caja del gremio", LogTab.Sales);
                Save();
            }
            GUI.enabled = true;
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        UiTheme.Note("Lo que aportás a la caja no se puede sacar.", body);

        UiTheme.Block("La Corona", body, accent);
        if (guild.ActiveCrownOrder is PriceEvent order)
        {
            string resName = guild.Story.FindResource(order.ResourceId)?.Units ?? order.ResourceId;
            int daysLeft = Math.Max(0, order.EndDay - guild.Day);
            UiTheme.Fact("Pedido de la Corona", Capital(resName), body, factW);
            UiTheme.Fact("Entregado", $"{order.Delivered}/{order.Wanted}", body, factW);
            UiTheme.Fact("Plazo", $"quedan {daysLeft} {(daysLeft == 1 ? "día" : "días")}", body, factW);
            GUILayout.Space(gap);
        }
        if (guild.Debt > 0)
        {
            UiTheme.Fact("Préstamo", $"deuda pendiente de {Currency.Format(guild.Debt)}", body, factW, UiTheme.Tone.Risk);
            UiTheme.Fact("Hasta saldarla", "la Corona retiene hasta un 25 % de los pagos", body, factW);
        }
        else
        {
            UiTheme.Fact("Préstamo disponible", Currency.Format(guild.Loan), body, factW, UiTheme.Tone.Money);
            UiTheme.Fact("Interés", $"{guild.LoanInterest} %", body, factW);
            UiTheme.Fact("Deuda total", Currency.Format(guild.DebtPerLoan), body, factW, UiTheme.Tone.Money);
        }

        GUILayout.Space(gap * 2f);
        GUILayout.BeginHorizontal();
        if (guild.SaleValue > 0 && UiTheme.FitButton("Vender recursos a la Corona", UiTheme.Button, btnH))
            SellResourcesToCrown();
        if (guild.Debt <= 0 && UiTheme.FitButton("Pedir préstamo", UiTheme.Button, btnH)) // Guild.TakeLoan refuses while in debt
            RequestLoanFromCrown();
        GUILayout.EndHorizontal();
        if (guild.Debt > 0)
            UiTheme.Note("La Corona no presta otra vez hasta saldar la deuda.", body);
        if (guild.StockUnits > 0 && guild.SaleValue <= 0)
            UiTheme.Note("El stock actual está a la venta en el Mostrador.", body);

        UiTheme.Block("Compra de armas", body, accent);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell("El gremio paga", body, factW, btnH, UiTheme.Tone.Dim);
        if (UiTheme.FitButton("−", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyShare(-Guild.WeaponBuyShareStep);
        UiTheme.ButtonRowCell($"{guild.WeaponBuyShare} % del valor", body, valueW, btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyShare(Guild.WeaponBuyShareStep);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell("Compra desde", body, factW, btnH, UiTheme.Tone.Dim);
        if (UiTheme.FitButton("◀", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyMinRarity(-1);
        UiTheme.ButtonRowCell(DisplayText.Of(guild.WeaponBuyMinRarity), body, valueW, btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("▶", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyMinRarity(1);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell("Legendarias y míticas", body, factW, btnH, UiTheme.Tone.Dim);
        GUILayout.Space(smallW);
        UiTheme.ButtonRowCell(guild.BuyTopWeapons ? "sí" : "no", body, valueW, btnH,
            guild.BuyTopWeapons ? UiTheme.Tone.Good : UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("Cambiar", UiTheme.Button, Mathf.Round(BossHireButtonWidth * s), btnH))
        {
            guild.BuyTopWeapons = !guild.BuyTopWeapons;
            Log($"Comprar armas legendarias y míticas: {(guild.BuyTopWeapons ? "sí" : "no")}", LogTab.Sales);
            Save();
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        UiTheme.Fact("Hoy al mercader", $"{guild.WeaponsToMerchantToday} armas · {Currency.Format(guild.WeaponMerchantPaidToday)}", body, factW);

        GUILayout.EndScrollView();
    }

    void ChangeWeaponBuyShare(int delta)
    {
        int before = guild.WeaponBuyShare;
        guild.SetWeaponBuyShare(guild.WeaponBuyShare + delta);
        if (guild.WeaponBuyShare == before) return;
        Log($"El gremio compra armas al {guild.WeaponBuyShare} % del valor", LogTab.Sales);
        Save();
    }

    void ChangeWeaponBuyMinRarity(int delta)
    {
        var before = guild.WeaponBuyMinRarity;
        guild.SetWeaponBuyMinRarity(guild.WeaponBuyMinRarity + delta);
        if (guild.WeaponBuyMinRarity == before) return;
        Log($"Compra de armas desde {DisplayText.Of(guild.WeaponBuyMinRarity)}", LogTab.Sales);
        Save();
    }

    void DrawBossGuildTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float factW = Mathf.Round(BossFactLabelWidth * s);
        float gap = Mathf.Round(4f * s);
        GUIStyle body = pauseBodyStyle;
        Color accent = UiTheme.AccentColor;
        var kingdom = Kingdoms.Of(guild.Kingdom);

        int maxWindows = MaxWindowCount();
        int usedWindows = Mathf.Min(guild.Receptionists.Count, maxWindows);
        int dismissIndex = -1, hireTier = -1;

        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));
        bossGuildScroll = GUILayout.BeginScrollView(bossGuildScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        // Where the guild stands, big.
        int night = guild.OpenNightContracts;
        GUILayout.BeginHorizontal();
        UiTheme.Figure("Rango", guild.Rank.ToString(), $"mazmorras hasta {guild.MaxDungeonRank}", body);
        UiTheme.Figure("Reputación",
            guild.Rank < Rank.S ? $"{guild.Reputation}/{guild.NextRankReputation}" : guild.Reputation.ToString(),
            guild.Rank < Rank.S ? $"faltan {Math.Max(0, guild.NextRankReputation - guild.Reputation)} para {guild.Rank + 1}" : "rango máximo", body);
        UiTheme.Figure("Cupo", $"{guild.Adventurers.Count}/{guild.Capacity}", "aventureros", body);
        int decor = AmbienceRules.HappinessPerDay(guild.Ambience), toNext = AmbienceRules.ToNextHappiness(guild.Ambience);
        UiTheme.Figure("Ambiente", guild.Ambience.ToString(),
            (decor > 0 ? $"+{decor} felicidad por día" : "sin efecto todavía") + (toNext > 0 ? $" · faltan {toNext} para +{decor + 1}" : " · máximo"), body);
        UiTheme.Figure("Contratos abiertos", guild.OpenContracts.ToString(),
            night == 0 ? null : $"{night} nocturnos" + (guild.IsNight ? "" : $" (desde las {Guild.PhaseHours[(int)DayPhase.Night]}:00)"), body);
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        GUILayout.Label(CalendarLine(), bossCalendarStyle);

        // What the Boss decides here: who serves the counter.
        UiTheme.Block($"Recepcionistas · {usedWindows} de {maxWindows} ventanillas", body, accent);
        UiTheme.Fact("Política", PolicyNames[(int)guild.Policy], body, factW);
        GUILayout.Space(gap);

        if (guild.Receptionists.Count == 0)
        {
            GUILayout.Label("Sin recepcionistas en turno.", body);
        }
        else
        {
            for (int i = 0; i < guild.Receptionists.Count; i++)
            {
                var shift = guild.Receptionists[i];
                double hoursLeft = Math.Max(0.0, shift.ShiftEnd - guild.ElapsedHours);
                int totalMinutes = Math.Max(0, Mathf.FloorToInt((float)(hoursLeft * 60.0 + 0.5)));
                int hours = totalMinutes / 60;
                int minutes = totalMinutes % 60;

                GUILayout.BeginHorizontal();
                UiTheme.ButtonRowCell($"{i + 1}. {ReceptionistTierName(shift.Tier)}", body, 0f, btnH, bold: true);
                UiTheme.ButtonRowCell($"quedan {hours} h {minutes:00} min", body, Mathf.Round(BossShiftLeftWidth * s), btnH, UiTheme.Tone.Dim, TextAnchor.MiddleRight);
                if (UiTheme.FitButton("Despedir", UiTheme.Button, Mathf.Round(BossHireButtonWidth * s), btnH))
                    dismissIndex = i;
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(3f * s));
            }
        }
        UiTheme.Note("Despedir antes de fin de turno no devuelve el pago.", body);
        GUILayout.Space(gap * 2f);

        for (int t = Guild.MinReceptionistTier; t <= Guild.MaxReceptionistTierCap; t++)
        {
            int price = Guild.ReceptionistPrice(t);
            double secs = Guild.ProcessSeconds(t);
            bool unlocked = t <= guild.MaxReceptionistTier;
            bool canAfford = guild.Copper >= price;
            bool hasWindow = guild.Receptionists.Count < maxWindows;
            bool canHire = unlocked && canAfford && hasWindow;

            GUILayout.BeginHorizontal();
            UiTheme.ButtonRowCell(ReceptionistTierName(t), body, 0f, btnH, canHire ? UiTheme.Tone.Plain : UiTheme.Tone.Dim, bold: true);
            UiTheme.ButtonRowCell(Currency.Format(price), body, Mathf.Round(BossHirePriceWidth * s), btnH, UiTheme.Tone.Money, TextAnchor.MiddleRight);
            UiTheme.ButtonRowCell($"{secs:0} s por solicitud", body, Mathf.Round(BossHireSpeedWidth * s), btnH, UiTheme.Tone.Dim, TextAnchor.MiddleRight);
            GUI.enabled = canHire;
            if (UiTheme.FitButton("Contratar", canHire ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(BossHireButtonWidth * s), btnH) && canHire)
                hireTier = t;
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            // Why the button is off, right under its row.
            if (!unlocked)
                UiTheme.Note($"Bloqueado: se desbloquea con el rango {Guild.UnlockRankForReceptionistTier(t)}", body, UiTheme.Tone.Dim, TextAnchor.UpperRight);
            else if (!hasWindow)
                UiTheme.Note("No hay ventanilla libre", body, UiTheme.Tone.Dim, TextAnchor.UpperRight);
            else if (!canAfford)
                UiTheme.Note("No alcanza la caja", body, UiTheme.Tone.Risk, TextAnchor.UpperRight);
            GUILayout.Space(Mathf.Round(3f * s));
        }

        UiTheme.Block("Números del gremio", body, accent);
        UiTheme.Fact("Tasación", $"{guild.Precision:P0}", body, factW);
        UiTheme.Fact("Margen Corona", $"{guild.Commission:P0}", body, factW);
        UiTheme.Fact("Recompensas", $"x{guild.RewardMultiplier:0.0}", body, factW);

        UiTheme.Block("Reino", body, accent);
        UiTheme.Fact("Gremio", guild.Name, body, factW);
        UiTheme.Fact("Reino", guild.Kingdom == KingdomId.None ? kingdom.Name : $"{kingdom.Name} (capital: {kingdom.Capital})", body, factW);
        if (guild.Kingdom != KingdomId.None)
        {
            UiTheme.Fact("Impuesto de venta", $"{Mathf.RoundToInt((float)(kingdom.SaleTax * 100.0))} %", body, factW);
            UiTheme.Fact("Ventaja", kingdom.ProText, body, factW, UiTheme.Tone.Good);
            UiTheme.Fact("Desventaja", kingdom.ConText, body, factW, UiTheme.Tone.Risk);
        }

        UiTheme.Block("Paneles del gremio", body, accent);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("Partes (L)", UiTheme.Button, btnH))
        {
            CloseBossMenu();
            showReports = true;
            showWall = showTown = false;
        }
        if (UiTheme.FitButton("Muro (M)", UiTheme.Button, btnH))
        {
            CloseBossMenu();
            showWall = true;
            showReports = showTown = false;
        }
        if (UiTheme.FitButton("Poblado (I)", UiTheme.Button, btnH))
        {
            CloseBossMenu();
            showTown = true;
            showReports = showWall = false;
        }
        if (UiTheme.FitButton("Salir en persona (O)", UiTheme.Button, btnH))
        {
            CloseBossMenu();
            OpenOutingPanel();
        }
        GUILayout.EndHorizontal();

        GUILayout.EndScrollView();
        GUILayout.EndVertical();

        if (dismissIndex >= 0) DismissReceptionistAt(dismissIndex);
        else if (hireTier >= 0) HireReceptionistTier(hireTier);
    }

    void DrawBossTownTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smallW = Mathf.Round(BossSmallButtonWidth * s);
        float useW = Mathf.Round(StorageUseButtonWidth * s);
        float factW = Mathf.Round(BossFactLabelWidth * s);
        GUIStyle body = pauseBodyStyle;
        Color accent = UiTheme.AccentColor;

        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));

        UiTheme.Block("Compra de recursos a los aventureros", body, accent);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell("El gremio paga", body, factW, btnH, UiTheme.Tone.Dim);
        if (UiTheme.FitButton("−", UiTheme.Button, smallW, btnH))
            ChangeBuyShare(-1);
        UiTheme.ButtonRowCell($"{guild.BuyShare} % del precio de la Corona", body, Mathf.Round(BossSettingValueWidth * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            ChangeBuyShare(1);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        UiTheme.Block("Recursos", body, accent);

        var rows = ResourceRows();
        bool anyAtShop = false;
        bossTownScroll = GUILayout.BeginScrollView(bossTownScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (rows.Count == 0)
        {
            GUILayout.Label("No hay recursos en el almacén.", body);
        }
        else
        {
            foreach (var r in rows)
            {
                int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                int price = guild.PriceToday(r);
                ResourceUse use = guild.UseOf(r.Id);

                GUILayout.BeginHorizontal();
                UiTheme.InlineIcon(GearIcons.OfResource(r.Id));
                UiTheme.ButtonRowCell(Capital(r.Units), body, 0f, btnH);
                UiTheme.ButtonRowCell($"×{units}", body, Mathf.Round(BossStockUnitsWidth * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleRight, bold: true);
                UiTheme.ButtonRowCell($"{Currency.Format(price)} c/u", body, Mathf.Round(BossStockPriceWidth * s), btnH, UiTheme.Tone.Money, TextAnchor.MiddleRight);
                bool prevEnabled = GUI.enabled;
                bool canToggle = use != ResourceUse.Shop;
                anyAtShop |= !canToggle;
                GUI.enabled = canToggle;
                if (UiTheme.FitButton(UseNames[(int)use], canToggle ? UiTheme.Button : UiTheme.ButtonOff, useW, btnH) && canToggle)
                {
                    var next = use == ResourceUse.Crown ? ResourceUse.NotBought : ResourceUse.Crown;
                    guild.SetUse(r.Id, next);
                    Log($"{Capital(r.Units)}: {UseNames[(int)next]}", LogTab.Sales);
                    Save();
                }
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }
        GUILayout.EndScrollView();
        if (anyAtShop)
            UiTheme.Note($"«{UseNames[(int)ResourceUse.Shop]}»: está a la venta en el Mostrador de Tienda; no se cambia desde acá.", body);
        GUILayout.EndVertical();
    }
}

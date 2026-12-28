using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using State = AdventurerNpc.State;

// Boss office menu opened with E seated in the Boss chair: adventurers, till and guild overview without pausing the simulation.
public partial class GuildBootstrap
{
    const float MailboxReach = 2.2f;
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

    enum BossTab { Adventurers, Till, Guild, Town, Plots, Errands, Letters, Supplies }
    static readonly int[] TillContributions = { 10, 100, 1000 }; // copper, from the Boss's purse

    enum BossAdventurerSort { Rank, Copper, Happiness }

    static string BossTabLabel(BossTab tab) => tab switch
    {
        BossTab.Adventurers => Loc.T("Aventureros", "Adventurers"),
        BossTab.Till => Loc.T("Caja", "Coffers"),
        BossTab.Guild => Loc.T("Gremio", "Guild"),
        BossTab.Town => Loc.T("Pueblo", "Town"),
        BossTab.Plots => Loc.T("Parcelas", "Plots"),
        BossTab.Errands => Loc.T("Encargos", "Errands"),
        BossTab.Letters => Loc.T("Cartas", "Letters"),
        BossTab.Supplies => Loc.T("Pedidos", "Orders"),
        _ => "",
    };

    bool showBossMenu;
    BossTab bossTab = BossTab.Adventurers;

    public bool BossMenuShown => showBossMenu;
    public bool BossPlotsTabShown => showBossMenu && bossTab == BossTab.Plots;
    BossAdventurerSort bossAdventurerSort = BossAdventurerSort.Rank;
    Adventurer selectedBossAdventurer;
    Vector2 bossAdventurerScroll, bossSheetScroll, bossGuildScroll, bossTownScroll, bossTillScroll;
    GUIStyle bossListItemStyle, bossCalendarStyle;
    int bossMenuStylesVersion = -1;

    // Seated in the Boss chair (GuildBootstrap.Seats): the office is the administrative work done from it.
    public bool BossSeated => AtBossChair;
    bool AtBossChair => seatPhase == SeatPhase.Seated && seat && seat == GuildHall.BossSeat && !AdventurerMode;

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
        var oContent = new GUIContent(Loc.T("o", "or"));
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
        GUILayout.Label(Loc.T("cerrar", "close"), UiTheme.WindowSmall, GUILayout.Height(rowH));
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
        var bossTitle = new GUIContent(Loc.IsEnglish ? $"[ {guild.Name} · Guildmaster's Office ]" : $"[ {guild.Name} · Oficina del Jefe ]");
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
        for (int i = 0; i < 8; i++)
        {
            var tab = (BossTab)i;
            GUI.contentColor = tab == bossTab ? UiTheme.AccentColor : Color.white;
            if (UiTheme.FitButton(BossTabLabel(tab), UiTheme.Button, tabH))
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
            case BossTab.Supplies: DrawBossSuppliesTab(); break;
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton(Loc.T("Cerrar", "Close"), UiTheme.Button, closeW, btnH))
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
        foreach (var n in NpcsThisFrame())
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
            string mood = a == guild.PlayerAdventurer ? "" : (Loc.IsEnglish ? $" · morale {a.Happiness}" : $" · felicidad {a.Happiness}"); // discontent: the row turns red
            bossRosterLines.Add(Loc.IsEnglish
                ? $"{a.ShownName} · {DisplayText.ClassOf(a)} · {a.Rank}·Lv {a.Level}{mood} · {marker}"
                : $"{SpanishText.Polish(a.ShownName)} · {DisplayText.ClassOf(a)} · {a.Rank}·nv {a.Level}{mood} · {marker}");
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
        GUILayout.Label(Loc.T("Orden:", "Sort:"), pauseBodyStyle, GUILayout.ExpandWidth(false));
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Rank ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton(Loc.T("Rango", "Rank"), UiTheme.Button, sortW, btnH))
            bossAdventurerSort = BossAdventurerSort.Rank;
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Copper ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton(Loc.T("Plata", "Coin"), UiTheme.Button, sortW, btnH))
            bossAdventurerSort = BossAdventurerSort.Copper;
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Happiness ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton(Loc.T("Felicidad", "Morale"), UiTheme.Button, Mathf.Round(sortW * BossHappinessSortWidthFactor), btnH))
            bossAdventurerSort = BossAdventurerSort.Happiness;
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(4f * s));

        bossAdventurerScroll = GUILayout.BeginScrollView(bossAdventurerScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (list.Count == 0)
        {
            GUILayout.Label(Loc.T("No hay aventureros en el gremio.", "No adventurers in the guild."), pauseBodyStyle);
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
            GUILayout.Label(Loc.T("Elige un aventurero de la lista.", "Select an adventurer from the list."), pauseBodyStyle);
        }
        GUILayout.EndScrollView();

        GUILayout.EndHorizontal();
    }

    static string AdventurerLocationMarker(AdventurerNpc npc)
    {
        if (npc == null) return Loc.T("en el gremio", "in the hall");
        return npc.Current switch
        {
            State.ToDoor or State.OnMission or State.Returning or State.Escorting => Loc.T("de misión", "on a contract"),
            State.ToHome or State.Home => Loc.T("en casa", "at home"),
            State.Strolling => Loc.T("en el pueblo", "in town"),
            State.Gathering => Loc.T("en la plaza", "in the square"),
            _ => Loc.T("en el gremio", "in the hall"),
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
        UiTheme.Figure(Loc.T("Caja", "Coffers"), Currency.Format(guild.Copper), null, body, UiTheme.Tone.Money);
        UiTheme.Figure(Loc.T("Deuda", "Debt"), Currency.Format(guild.Debt), null, body, guild.Debt > 0 ? UiTheme.Tone.Risk : UiTheme.Tone.Plain);
        UiTheme.Figure(Loc.T("Recursos", "Resources"),
            Loc.IsEnglish
                ? (guild.StockUnits == 1 ? "1 unit" : $"{guild.StockUnits} units")
                : (guild.StockUnits == 1 ? "1 unidad" : $"{guild.StockUnits} unidades"),
            guild.StockUnits > 0 ? (Loc.IsEnglish ? $"≈{Currency.Format(guild.StockValue)} today" : $"≈{Currency.Format(guild.StockValue)} hoy") : null, body);
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Tu plata", "Your purse"), body, accent);
        UiTheme.Fact(Loc.T("Tus monedas", "Your coin"), Currency.Format(guild.BossCopper), body, factW, UiTheme.Tone.Money);
        UiTheme.Fact(Loc.T("Sueldo diario", "Daily stipend"),
            Loc.IsEnglish
                ? $"{Currency.Format(guild.BossSalary)} from the Crown at dawn (rank {guild.Rank})"
                : $"{Currency.Format(guild.BossSalary)} de la Corona, al amanecer (rango {guild.Rank})",
            body, factW);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell(Loc.T("Aportar a la caja", "Deposit to coffers"), body, factW, btnH, UiTheme.Tone.Dim);
        foreach (int amount in TillContributions)
        {
            bool can = guild.BossCopper >= amount;
            GUI.enabled = can;
            if (UiTheme.FitButton(Currency.Format(amount), can ? UiTheme.Button : UiTheme.ButtonOff, valueW / 2f, btnH) && guild.ContributeToTill(amount))
            {
                Log(Loc.IsEnglish ? $"Deposited {Currency.Format(amount)} into guild coffers" : $"Aportaste {Currency.Format(amount)} a la caja del gremio", LogTab.Sales);
                Save();
            }
            GUI.enabled = true;
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        UiTheme.Note(Loc.T("Lo que aportas a la caja no se puede sacar.", "Coin deposited into the guild coffers cannot be withdrawn."), body);

        UiTheme.Block(Loc.T("La Corona", "The Crown"), body, accent);
        if (guild.ActiveCrownOrder is PriceEvent order)
        {
            string resName = ResourceText.Name(guild, order.ResourceId, plural: true);
            if (string.IsNullOrEmpty(resName)) resName = order.ResourceId;
            int daysLeft = Math.Max(0, order.EndDay - guild.Day);
            UiTheme.Fact(Loc.T("Pedido de la Corona", "Crown requisition"), Capital(resName), body, factW);
            UiTheme.Fact(Loc.T("Entregado", "Delivered"), $"{order.Delivered}/{order.Wanted}", body, factW);
            UiTheme.Fact(Loc.T("Plazo", "Time left"),
                Loc.IsEnglish
                    ? $"{daysLeft} {(daysLeft == 1 ? "day" : "days")} remaining"
                    : $"quedan {daysLeft} {(daysLeft == 1 ? "día" : "días")}",
                body, factW);
            GUILayout.Space(gap);
        }
        if (guild.Debt > 0)
        {
            UiTheme.Fact(Loc.T("Préstamo", "Loan"),
                Loc.IsEnglish ? $"outstanding debt of {Currency.Format(guild.Debt)}" : $"deuda pendiente de {Currency.Format(guild.Debt)}",
                body, factW, UiTheme.Tone.Risk);
            UiTheme.Fact(Loc.T("Hasta saldarla", "Until repaid"),
                Loc.T("la Corona retiene hasta un 25 % de los pagos", "the Crown withholds up to 25% of payouts"),
                body, factW);
        }
        else
        {
            UiTheme.Fact(Loc.T("Préstamo disponible", "Available loan"), Currency.Format(guild.Loan), body, factW, UiTheme.Tone.Money);
            UiTheme.Fact(Loc.T("Interés", "Interest"), $"{guild.LoanInterest} %", body, factW);
            UiTheme.Fact(Loc.T("Deuda total", "Total debt"), Currency.Format(guild.DebtPerLoan), body, factW, UiTheme.Tone.Money);
        }

        GUILayout.Space(gap * 2f);
        GUILayout.BeginHorizontal();
        if (guild.SaleValue > 0 && UiTheme.FitButton(Loc.T("Vender recursos a la Corona", "Sell resources to the Crown"), UiTheme.Button, btnH))
            SellResourcesToCrown();
        if (guild.Debt <= 0 && UiTheme.FitButton(Loc.T("Pedir préstamo", "Take loan"), UiTheme.Button, btnH)) // Guild.TakeLoan refuses while in debt
            RequestLoanFromCrown();
        GUILayout.EndHorizontal();
        if (guild.Debt > 0)
            UiTheme.Note(Loc.T("La Corona no presta otra vez hasta saldar la deuda.", "The Crown will not issue another loan until this one is repaid."), body);
        if (guild.StockUnits > 0 && guild.SaleValue <= 0)
            UiTheme.Note(Loc.T("El stock actual está a la venta en el Mostrador.", "Current stock is listed at the Shop Counter."), body);

        UiTheme.Block(Loc.T("Compra de armas", "Weapon purchasing"), body, accent);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell(Loc.T("El gremio paga", "Guild pays"), body, factW, btnH, UiTheme.Tone.Dim);
        if (UiTheme.FitButton("−", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyShare(-Guild.WeaponBuyShareStep);
        UiTheme.ButtonRowCell(Loc.IsEnglish ? $"{guild.WeaponBuyShare}% of value" : $"{guild.WeaponBuyShare} % del valor", body, valueW, btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyShare(Guild.WeaponBuyShareStep);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell(Loc.T("Compra desde", "Min rarity"), body, factW, btnH, UiTheme.Tone.Dim);
        if (UiTheme.FitButton("◀", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyMinRarity(-1);
        UiTheme.ButtonRowCell(DisplayText.Of(guild.WeaponBuyMinRarity), body, valueW, btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("▶", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyMinRarity(1);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell(Loc.T("Legendarias y míticas", "Top-tier weapons (post-Alpha)"), body, factW, btnH, UiTheme.Tone.Dim);
        GUILayout.Space(smallW);
        UiTheme.ButtonRowCell(guild.BuyTopWeapons ? Loc.T("sí", "yes") : Loc.T("no", "no"), body, valueW, btnH,
            guild.BuyTopWeapons ? UiTheme.Tone.Good : UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton(Loc.T("Cambiar", "Toggle"), UiTheme.Button, Mathf.Round(BossHireButtonWidth * s), btnH))
        {
            guild.BuyTopWeapons = !guild.BuyTopWeapons;
            Log(Loc.IsEnglish
                ? $"Buy top-tier weapons: {(guild.BuyTopWeapons ? "yes" : "no")}"
                : $"Comprar armas legendarias y míticas: {(guild.BuyTopWeapons ? "sí" : "no")}", LogTab.Sales);
            Save();
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        UiTheme.Fact(Loc.T("Hoy al mercader", "Sold to merchant today"),
            Loc.IsEnglish
                ? $"{guild.WeaponsToMerchantToday} weapons · {Currency.Format(guild.WeaponMerchantPaidToday)}"
                : $"{guild.WeaponsToMerchantToday} armas · {Currency.Format(guild.WeaponMerchantPaidToday)}",
            body, factW);

        GUILayout.EndScrollView();
    }

    void ChangeWeaponBuyShare(int delta)
    {
        int before = guild.WeaponBuyShare;
        guild.SetWeaponBuyShare(guild.WeaponBuyShare + delta);
        if (guild.WeaponBuyShare == before) return;
        Log(Loc.IsEnglish
            ? $"Guild now pays {guild.WeaponBuyShare}% of weapon value"
            : $"El gremio compra armas al {guild.WeaponBuyShare} % del valor", LogTab.Sales);
        Save();
    }

    void ChangeWeaponBuyMinRarity(int delta)
    {
        var before = guild.WeaponBuyMinRarity;
        guild.SetWeaponBuyMinRarity(guild.WeaponBuyMinRarity + delta);
        if (guild.WeaponBuyMinRarity == before) return;
        Log(Loc.IsEnglish
            ? $"Weapon purchases set to {DisplayText.Of(guild.WeaponBuyMinRarity)} and above"
            : $"Compra de armas desde {DisplayText.Of(guild.WeaponBuyMinRarity)}", LogTab.Sales);
        Save();
    }

    void DrawCounterUpgrade(GUIStyle body, Color accent, float s, float btnH)
    {
        int level = guild.CounterLevel;
        UiTheme.Block(Loc.T("Mostrador", "Counter"), body, accent);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell(Loc.T($"Nivel {level} de {CounterRules.MaxLevel} · {level} {(level == 1 ? "fila" : "filas")} de misiones y tienda",
            $"Level {level} of {CounterRules.MaxLevel} · {level} mission {(level == 1 ? "queue" : "queues")} and shop"), body, 0f, btnH, bold: true);
        var lack = guild.CounterUpgradeLack();
        bool can = lack == Guild.UpgradeLack.None && PlacedCounter >= 0, before = GUI.enabled;
        if (lack != Guild.UpgradeLack.Maxed)
        {
            GUI.enabled = can;
            if (UiTheme.FitButton(Loc.T($"Mejorar a nivel {level + 1}", $"Upgrade to level {level + 1}"), can ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(300f * s), btnH) && can)
                UpgradeCounter();
            GUI.enabled = before;
        }
        GUILayout.EndHorizontal();
        if (lack == Guild.UpgradeLack.Maxed) return;
        var next = CounterRules.Of(level + 1);
        string price = Loc.T($"Rango {next.Rank} · {Currency.Format(guild.CounterUpgradeCost)} · {next.Wood} de madera", $"Rank {next.Rank} · {Currency.Format(guild.CounterUpgradeCost)} · {next.Wood} wood")
            + (next.Stone > 0 ? Loc.T($" · {next.Stone} de piedra", $" · {next.Stone} stone") : "") + Loc.T(" del almacén", " from storage");
        string missing = lack switch
        {
            Guild.UpgradeLack.Rank => Loc.T("falta rango", "rank too low"),
            Guild.UpgradeLack.Copper => Loc.T("no alcanza la caja", "not enough coin"),
            Guild.UpgradeLack.Materials => Loc.T("faltan materiales", "not enough materials"),
            _ => PlacedCounter < 0 ? Loc.T("primero coloca el mostrador", "place the counter first") : null,
        };
        UiTheme.Note(missing == null ? price : $"{price} ({missing})", body, missing == null ? UiTheme.Tone.Good : UiTheme.Tone.Risk);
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
        UiTheme.Figure(Loc.T("Rango", "Rank"), guild.Rank.ToString(),
            Loc.IsEnglish ? $"dungeons up to {guild.MaxDungeonRank}" : $"mazmorras hasta {guild.MaxDungeonRank}", body);
        UiTheme.Figure(Loc.T("Reputación", "Reputation"),
            guild.Rank < Rank.S ? $"{guild.Reputation}/{guild.NextRankReputation}" : guild.Reputation.ToString(),
            guild.Rank < Rank.S
                ? (Loc.IsEnglish ? $"{Math.Max(0, guild.NextRankReputation - guild.Reputation)} to {guild.Rank + 1}" : $"faltan {Math.Max(0, guild.NextRankReputation - guild.Reputation)} para {guild.Rank + 1}")
                : Loc.T("rango máximo", "max rank"), body);
        UiTheme.Figure(Loc.T("Cupo", "Roster"), $"{guild.Adventurers.Count}/{guild.Capacity}", Loc.T("aventureros", "adventurers"), body);
        int decor = AmbienceRules.HappinessPerDay(guild.Ambience), toNext = AmbienceRules.ToNextHappiness(guild.Ambience);
        UiTheme.Figure(Loc.T("Ambiente", "Ambience"), guild.Ambience.ToString(),
            (decor > 0
                ? (Loc.IsEnglish ? $"+{decor} morale/day" : $"+{decor} felicidad por día")
                : Loc.T("sin efecto todavía", "no bonus yet"))
            + (toNext > 0
                ? (Loc.IsEnglish ? $" · {toNext} to +{decor + 1}" : $" · faltan {toNext} para +{decor + 1}")
                : Loc.T(" · máximo", " · max")), body);
        UiTheme.Figure(Loc.T("Contratos abiertos", "Open contracts"), guild.OpenContracts.ToString(),
            night == 0 ? null
                : (Loc.IsEnglish ? $"{night} night" : $"{night} nocturnos")
                  + (guild.IsNight ? "" : (Loc.IsEnglish ? $" (from {Guild.PhaseHours[(int)DayPhase.Night]}:00)" : $" (desde las {Guild.PhaseHours[(int)DayPhase.Night]}:00)")), body);
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);
        GUILayout.Label(CalendarLine(), bossCalendarStyle);

        DrawCounterUpgrade(body, accent, s, btnH);

        // What the Boss decides here: who serves the counter.
        UiTheme.Block(Loc.IsEnglish ? $"Receptionists · {usedWindows} of {maxWindows} desks" : $"Recepcionistas · {usedWindows} de {maxWindows} ventanillas", body, accent);
        UiTheme.Fact(Loc.T("Política", "Policy"), PolicyName(guild.Policy), body, factW);
        GUILayout.Space(gap);

        if (guild.Receptionists.Count == 0)
        {
            GUILayout.Label(Loc.T("Sin recepcionistas en turno.", "No receptionists on shift."), body);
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
                UiTheme.ButtonRowCell(Loc.IsEnglish ? $"{hours}h {minutes:00}m left" : $"quedan {hours} h {minutes:00} min", body, Mathf.Round(BossShiftLeftWidth * s), btnH, UiTheme.Tone.Dim, TextAnchor.MiddleRight);
                if (UiTheme.FitButton(Loc.T("Despedir", "Dismiss"), UiTheme.Button, Mathf.Round(BossHireButtonWidth * s), btnH))
                    dismissIndex = i;
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(3f * s));
            }
        }
        UiTheme.Note(Loc.T("Despedir antes de fin de turno no devuelve el pago.", "Dismissing mid-shift does not refund wages."), body);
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
            UiTheme.ButtonRowCell(Loc.IsEnglish ? $"{secs:0}s per request" : $"{secs:0} s por solicitud", body, Mathf.Round(BossHireSpeedWidth * s), btnH, UiTheme.Tone.Dim, TextAnchor.MiddleRight);
            GUI.enabled = canHire;
            if (UiTheme.FitButton(Loc.T("Contratar", "Hire"), canHire ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(BossHireButtonWidth * s), btnH) && canHire)
                hireTier = t;
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            // Why the button is off, right under its row.
            if (!unlocked)
                UiTheme.Note(Loc.IsEnglish ? $"Locked: unlocks at guild rank {Guild.UnlockRankForReceptionistTier(t)}" : $"Bloqueado: se desbloquea con el rango {Guild.UnlockRankForReceptionistTier(t)}", body, UiTheme.Tone.Dim, TextAnchor.UpperRight);
            else if (!hasWindow)
                UiTheme.Note(Loc.T("No hay ventanilla libre", "No open reception desk"), body, UiTheme.Tone.Dim, TextAnchor.UpperRight);
            else if (!canAfford)
                UiTheme.Note(Loc.T("No alcanza la caja", "Insufficient guild coffers"), body, UiTheme.Tone.Risk, TextAnchor.UpperRight);
            GUILayout.Space(Mathf.Round(3f * s));
        }

        UiTheme.Block(Loc.T("Números del gremio", "Guild ledger"), body, accent);
        UiTheme.Fact(Loc.T("Tasación", "Appraisal accuracy"), $"{guild.Precision:P0}", body, factW);
        UiTheme.Fact(Loc.T("Margen Corona", "Crown cut"), $"{guild.Commission:P0}", body, factW);
        UiTheme.Fact(Loc.T("Recompensas", "Reward bonus"), $"x{guild.RewardMultiplier:0.0}", body, factW);

        UiTheme.Block(Loc.T("Reino", "Kingdom"), body, accent);
        UiTheme.Fact(Loc.T("Gremio", "Guild"), guild.Name, body, factW);
        UiTheme.Fact(Loc.T("Reino", "Kingdom"), guild.Kingdom == KingdomId.None ? KingdomName(kingdom) : $"{KingdomName(kingdom)} ({Loc.T("capital", "capital")}: {KingdomCapital(kingdom)})", body, factW);
        if (guild.Kingdom != KingdomId.None)
        {
            UiTheme.Fact(Loc.T("Impuesto de venta", "Sales tax"), $"{Mathf.RoundToInt((float)(kingdom.SaleTax * 100.0))} %", body, factW);
            UiTheme.Fact(Loc.T("Ventaja", "Strength"), KingdomProText(kingdom), body, factW, UiTheme.Tone.Good);
            UiTheme.Fact(Loc.T("Desventaja", "Drawback"), KingdomConText(kingdom), body, factW, UiTheme.Tone.Risk);
        }

        UiTheme.Block(Loc.T("Paneles del gremio", "Guild panels"), body, accent);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton(Loc.T("Partes (L)", "Reports (L)"), UiTheme.Button, btnH))
        {
            CloseBossMenu();
            showReports = true;
            showWall = showTown = false;
        }
        if (UiTheme.FitButton(Loc.T("Muro (M)", "Noticeboard (M)"), UiTheme.Button, btnH))
        {
            CloseBossMenu();
            showWall = true;
            showReports = showTown = false;
        }
        if (UiTheme.FitButton(Loc.T("Poblado (I)", "Town (I)"), UiTheme.Button, btnH))
        {
            CloseBossMenu();
            showTown = true;
            showReports = showWall = false;
        }
        if (UiTheme.FitButton(Loc.T("Salir en persona (O)", "Head out (O)"), UiTheme.Button, btnH))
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

        UiTheme.Block(Loc.T("Defensas y Muralla del Pueblo", "Town Defenses & Wall"), body, accent);
        var wSpec = WallRules.SpecOf(guild.WallLevel);
        float gHp = WallRules.GateMaxHpFor(guild);
        string wName = Loc.IsEnglish ? wSpec.NameEn : wSpec.NameEs;
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell(
            Loc.T($"Muralla Nv {guild.WallLevel}/5: {wName} · Portón {gHp:0} HP",
                  $"Wall Lv {guild.WallLevel}/5: {wName} · Gate {gHp:0} HP"),
            body, 0f, btnH, UiTheme.Tone.Plain, TextAnchor.MiddleLeft, bold: true);
        bool canUpWall = guild.CanUpgradeWall();
        string upText;
        if (guild.WallLevel >= WallRules.MaxLevel)
            upText = Loc.T("Máximo (Imperial)", "Maxed (Imperial)");
        else
        {
            var nextW = WallRules.SpecOf(guild.WallLevel + 1);
            upText = Loc.T($"Mejorar a Nv {nextW.Level} ({Currency.Format(nextW.UpgradeCost)} · {nextW.MinReputation} Rep)",
                           $"Upgrade to Lv {nextW.Level} ({Currency.Format(nextW.UpgradeCost)} · {nextW.MinReputation} Rep)");
        }
        bool prevWallEn = GUI.enabled;
        GUI.enabled = canUpWall;
        if (UiTheme.FitButton(upText, canUpWall ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(300f * s), btnH) && canUpWall)
        {
            if (guild.TryUpgradeWall())
            {
                GuildSfx.PlayWoodPlace();
                Log(Loc.T($"¡Muralla del pueblo mejorada a nivel {guild.WallLevel}!", $"Town wall upgraded to level {guild.WallLevel}!"), LogTab.Town);
                Save();
            }
        }
        GUI.enabled = prevWallEn;
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Compra de recursos a los aventureros", "Resource buyback from adventurers"), body, accent);
        GUILayout.BeginHorizontal();
        UiTheme.ButtonRowCell(Loc.T("El gremio paga", "Guild pays"), body, factW, btnH, UiTheme.Tone.Dim);
        if (UiTheme.FitButton("−", UiTheme.Button, smallW, btnH))
            ChangeBuyShare(-1);
        UiTheme.ButtonRowCell(Loc.IsEnglish ? $"{guild.BuyShare}% of Crown rate" : $"{guild.BuyShare} % del precio de la Corona", body, Mathf.Round(BossSettingValueWidth * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            ChangeBuyShare(1);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Recursos", "Resources"), body, accent);

        var rows = ResourceRows();
        bool anyAtShop = false;
        bossTownScroll = GUILayout.BeginScrollView(bossTownScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (rows.Count == 0)
        {
            GUILayout.Label(Loc.T("No hay recursos en el almacén.", "No resources in storage."), body);
        }
        else
        {
            foreach (var r in rows)
            {
                int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                int price = guild.PriceToday(r);
                ResourceUse use = guild.UseOf(r.Id);
                string rName = ResourceText.Name(guild, r.Id, plural: true);

                GUILayout.BeginHorizontal();
                UiTheme.InlineIcon(GearIcons.OfResource(r.Id));
                UiTheme.ButtonRowCell(Capital(rName), body, 0f, btnH);
                UiTheme.ButtonRowCell($"×{units}", body, Mathf.Round(BossStockUnitsWidth * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleRight, bold: true);
                UiTheme.ButtonRowCell(Loc.IsEnglish ? $"{Currency.Format(price)} ea." : $"{Currency.Format(price)} c/u", body, Mathf.Round(BossStockPriceWidth * s), btnH, UiTheme.Tone.Money, TextAnchor.MiddleRight);
                bool prevEnabled = GUI.enabled;
                bool canToggle = use != ResourceUse.Shop;
                anyAtShop |= !canToggle;
                GUI.enabled = canToggle;
                if (UiTheme.FitButton(ResourceUseLabel(use), canToggle ? UiTheme.Button : UiTheme.ButtonOff, useW, btnH) && canToggle)
                {
                    var next = use == ResourceUse.Crown ? ResourceUse.NotBought : ResourceUse.Crown;
                    guild.SetUse(r.Id, next);
                    Log($"{Capital(rName)}: {ResourceUseLabel(next)}", LogTab.Sales);
                    Save();
                }
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }
        GUILayout.EndScrollView();
        if (anyAtShop)
            UiTheme.Note(Loc.IsEnglish
                ? $"\"{ResourceUseLabel(ResourceUse.Shop)}\": listed at the Shop Counter and cannot be changed here."
                : $"«{UseNames[(int)ResourceUse.Shop]}»: está a la venta en la tienda del mostrador; no se cambia desde acá.", body);
        GUILayout.EndVertical();
    }
}

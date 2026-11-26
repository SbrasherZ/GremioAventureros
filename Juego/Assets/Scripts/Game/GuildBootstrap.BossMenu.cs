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
    const float BossMenuWidth = 760f;
    const float BossMenuHeight = 520f;
    const float BossTabHeight = 28f;
    const float BossButtonHeight = 28f;
    const float BossSmallButtonWidth = 34f;
    const float BossSortButtonWidth = 80f;
    const float BossCloseButtonWidth = 90f;
    const float BossPanelGap = 10f;
    const float BossSheetScrollPadding = 16f;
    const float BossPlotsScreenShare = 0.92f;

    enum BossTab { Adventurers, Till, Guild, Town, Plots }
    enum BossAdventurerSort { Rank, Copper }

    static readonly string[] BossTabNames = { "Aventureros", "Caja", "Gremio", "Pueblo", "Parcelas" };

    bool showBossMenu;
    BossTab bossTab = BossTab.Adventurers;

    public bool BossMenuShown => showBossMenu;
    public bool BossPlotsTabShown => showBossMenu && bossTab == BossTab.Plots;
    BossAdventurerSort bossAdventurerSort = BossAdventurerSort.Rank;
    Adventurer selectedBossAdventurer;
    Vector2 bossAdventurerScroll, bossSheetScroll, bossGuildScroll, bossTownScroll;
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

    bool BossMenuOpen(Keyboard keyboard)
    {
        if (showBossMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseBossMenu();
            return true;
        }

        if (!building && AtBossChair && keyboard.eKey.wasPressedThisFrame)
        {
            OpenBossMenu();
            return true;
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

    void CloseBossMenu()
    {
        if (!showBossMenu) return;
        showBossMenu = false;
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
        GUILayout.Label($"[ {guild.Name} · Oficina del Jefe ]", pauseTitleStyle);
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

    void DrawBossAdventurersTab(float menuWidth)
    {
        float s = UiTheme.Scale;
        float sortW = Mathf.Round(BossSortButtonWidth * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        var npcs = FindObjectsByType<AdventurerNpc>();
        var npcByData = new Dictionary<Adventurer, AdventurerNpc>(npcs.Length);
        foreach (var n in npcs)
            if (n && n.Data != null) npcByData[n.Data] = n;

        var list = new List<Adventurer>(guild.Adventurers);
        list.Sort((a, b) =>
        {
            int cmp = bossAdventurerSort == BossAdventurerSort.Copper
                ? b.Copper.CompareTo(a.Copper)
                : b.Rank.CompareTo(a.Rank);
            if (cmp != 0) return cmp;
            cmp = b.Rank.CompareTo(a.Rank);
            if (cmp != 0) return cmp;
            cmp = b.Level.CompareTo(a.Level);
            if (cmp != 0) return cmp;
            return string.Compare(a.Name, b.Name, StringComparison.CurrentCulture);
        });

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
            foreach (var a in list)
            {
                npcByData.TryGetValue(a, out var npc);
                string marker = AdventurerLocationMarker(npc);
                string line = $"{a.Name} · {DisplayText.ClassOf(a)} · {a.Rank}·nv {a.Level} · {marker}";
                GUI.contentColor = a == selectedBossAdventurer ? UiTheme.AccentColor : Color.white;
                if (GUILayout.Button(line, bossListItemStyle))
                    selectedBossAdventurer = a;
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

        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));
        GUILayout.Label($"Caja: {Currency.Format(guild.Copper)}", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label($"Deuda: {Currency.Format(guild.Debt)}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(guild.StockUnits > 0
            ? $"Recursos: {guild.StockUnits} unidades (≈{Currency.Format(guild.StockValue)} hoy)"
            : "Recursos: 0 unidades", pauseBodyStyle);
        if (guild.ActiveCrownOrder is PriceEvent order)
        {
            string resName = guild.Story.FindResource(order.ResourceId)?.Units ?? order.ResourceId;
            int daysLeft = Math.Max(0, order.EndDay - guild.Day);
            GUILayout.Space(Mathf.Round(4f * s));
            GUILayout.Label($"Pedido de la Corona: {resName} ({order.Delivered}/{order.Wanted}, quedan {daysLeft} {(daysLeft == 1 ? "día" : "días")})", pauseBodyStyle);
        }
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(guild.Debt > 0
            ? $"Préstamo: deuda pendiente de {Currency.Format(guild.Debt)} (la Corona retiene hasta un 25 % de los pagos hasta saldarla)"
            : $"Préstamo disponible: {Currency.Format(guild.Loan)} (interés {guild.LoanInterest} %, deuda total {Currency.Format(guild.DebtPerLoan)})", pauseBodyStyle);

        GUILayout.Space(Mathf.Round(12f * s));
        GUILayout.BeginHorizontal();
        if (guild.SaleValue > 0 && UiTheme.FitButton("Vender recursos a la Corona", UiTheme.Button, btnH))
            SellResourcesToCrown();
        if (UiTheme.FitButton("Pedir préstamo", UiTheme.Button, btnH))
            RequestLoanFromCrown();
        GUILayout.EndHorizontal();

        if (guild.StockUnits > 0 && guild.SaleValue <= 0)
        {
            GUILayout.Space(Mathf.Round(4f * s));
            GUILayout.Label("El stock actual está reservado para las vitrinas.", pauseBodyStyle);
        }

        GUILayout.Space(Mathf.Round(12f * s));
        GUILayout.Label("Compra de armas", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label($"El gremio compra armas al {guild.WeaponBuyShare} % del valor, desde {DisplayText.Of(guild.WeaponBuyMinRarity)}", pauseBodyStyle);
        GUILayout.Label($"Legendarias y míticas: {(guild.BuyTopWeapons ? "sí" : "no")}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("−", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyShare(-Guild.WeaponBuyShareStep);
        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyShare(Guild.WeaponBuyShareStep);
        if (UiTheme.FitButton("◀", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyMinRarity(-1);
        if (UiTheme.FitButton("▶", UiTheme.Button, smallW, btnH))
            ChangeWeaponBuyMinRarity(1);
        if (UiTheme.FitButton("Comprar legendarias y míticas", UiTheme.Button, btnH))
        {
            guild.BuyTopWeapons = !guild.BuyTopWeapons;
            Log($"Comprar armas legendarias y míticas: {(guild.BuyTopWeapons ? "sí" : "no")}", LogTab.Sales);
            Save();
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label($"Hoy al mercader: {guild.WeaponsToMerchantToday} armas, {Currency.Format(guild.WeaponMerchantPaidToday)}", pauseBodyStyle);
        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();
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

        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));
        var kingdom = Kingdoms.Of(guild.Kingdom);
        int saleTaxPercent = Mathf.RoundToInt((float)(kingdom.SaleTax * 100.0));
        string kingdomLine = guild.Kingdom == KingdomId.None
            ? $"{guild.Name} · Reino: {kingdom.Name}"
            : $"{guild.Name} · Reino: {kingdom.Name} (capital: {kingdom.Capital}) · impuesto de venta {saleTaxPercent} %";
        GUILayout.Label(kingdomLine, pauseHeadingStyle);
        if (guild.Kingdom != KingdomId.None)
        {
            GUILayout.Label($"Ventaja: {kingdom.ProText}", pauseBodyStyle);
            GUILayout.Label($"Desventaja: {kingdom.ConText}", pauseBodyStyle);
        }
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label($"Rango {guild.Rank} · reputación {guild.Reputation}"
            + (guild.Rank < Rank.S
                ? $"/{guild.NextRankReputation} (faltan {Math.Max(0, guild.NextRankReputation - guild.Reputation)} para {guild.Rank + 1})"
                : " (rango máximo)")
            + $" · mazmorras hasta {guild.MaxDungeonRank}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        GUILayout.Label(CalendarLine(), bossCalendarStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        int night = guild.OpenNightContracts;
        GUILayout.Label($"Contratos abiertos: {guild.OpenContracts}"
            + (night == 0 ? "" : $", {night} nocturnos" + (guild.IsNight ? "" : $" (desde las {Guild.PhaseHours[(int)DayPhase.Night]}:00)")), pauseBodyStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        GUILayout.Label($"Cupo: {guild.Adventurers.Count}/{guild.Capacity}   Tasación: {guild.Precision:P0}   Margen Corona: {guild.Commission:P0}   Recompensas: x{guild.RewardMultiplier:0.0}", pauseBodyStyle);
        GUILayout.Space(Mathf.Round(8f * s));

        int maxWindows = MaxWindowCount();
        int usedWindows = Mathf.Min(guild.Receptionists.Count, maxWindows);
        int dismissIndex = -1, hireTier = -1;

        bossGuildScroll = GUILayout.BeginScrollView(bossGuildScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        GUILayout.Label($"Recepcionistas: {usedWindows} de {maxWindows} ventanillas · política {PolicyNames[(int)guild.Policy]}", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        if (guild.Receptionists.Count == 0)
        {
            GUILayout.Label("Sin recepcionistas en turno.", pauseBodyStyle);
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
                GUILayout.Label($"{i + 1}. {ReceptionistTierName(shift.Tier)} · quedan {hours} h {minutes:00} min", pauseBodyStyle, GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Despedir", UiTheme.Button, GUILayout.Height(btnH), GUILayout.ExpandWidth(false)))
                    dismissIndex = i;
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(3f * s));
            }
        }
        GUILayout.Label("Despedir antes de fin de turno no devuelve el pago.", UiTheme.WindowSmall);
        GUILayout.Space(Mathf.Round(6f * s));

        for (int t = Guild.MinReceptionistTier; t <= Guild.MaxReceptionistTierCap; t++)
        {
            int price = Guild.ReceptionistPrice(t);
            double secs = Guild.ProcessSeconds(t);
            string tierName = ReceptionistTierName(t);
            bool unlocked = t <= guild.MaxReceptionistTier;
            bool canAfford = guild.Copper >= price;
            bool hasWindow = guild.Receptionists.Count < maxWindows;
            bool canHire = unlocked && canAfford && hasWindow;
            string label = unlocked
                ? $"Contratar {tierName} · {Currency.Format(price)} · {secs:0} s/solic."
                : $"Contratar {tierName} · {Currency.Format(price)} · {secs:0} s/solic. (bloqueado: rango {Guild.UnlockRankForReceptionistTier(t)})";

            GUI.enabled = canHire;
            if (UiTheme.FitButton(label, canHire ? UiTheme.Button : UiTheme.ButtonOff, btnH) && canHire)
                hireTier = t;
            GUI.enabled = true;
            GUILayout.Space(Mathf.Round(3f * s));
        }

        if (guild.BuiltCount(Building.ShopCounter) > 0)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            string shopkeeperLabel = guild.ShopkeeperHired
                ? "Despedir tendero"
                : $"Contratar tendero ({Guild.ShopkeeperWage} c por día)";
            if (UiTheme.FitButton(shopkeeperLabel, UiTheme.Button, btnH))
                ToggleShopkeeper();
        }

        GUILayout.Space(Mathf.Round(10f * s));
        GUILayout.Label("Paneles del gremio", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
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

        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Compra de recursos a los aventureros: {guild.BuyShare} % del precio de la Corona", pauseBodyStyle, GUILayout.ExpandWidth(false));
        GUILayout.Space(Mathf.Round(8f * s));
        if (UiTheme.FitButton("−", UiTheme.Button, smallW, btnH))
            ChangeBuyShare(-1);
        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            ChangeBuyShare(1);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(Mathf.Round(10f * s));
        GUILayout.Label("Recursos", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        var rows = ResourceRows();
        bossTownScroll = GUILayout.BeginScrollView(bossTownScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (rows.Count == 0)
        {
            GUILayout.Label("No hay recursos en el almacén.", pauseBodyStyle);
        }
        else
        {
            foreach (var r in rows)
            {
                int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                int inShop = guild.ShopUnitsOf(r.Id);
                int price = guild.PriceToday(r);
                ResourceUse use = guild.UseOf(r.Id);

                GUILayout.BeginHorizontal();
                string shopSuffix = inShop > 0 ? $" (+{inShop} en vitrina)" : "";
                GUILayout.Label($"{Capital(r.Units)} · ×{units}{shopSuffix} · {Currency.Format(price)} c/u", pauseBodyStyle, GUILayout.ExpandWidth(true));
                if (UiTheme.FitButton(UseNames[(int)use], UiTheme.Button, useW, btnH))
                {
                    var next = (ResourceUse)(((int)use + 1) % UseNames.Length);
                    guild.SetUse(r.Id, next);
                    Log($"{Capital(r.Units)}: {UseNames[(int)next]}", LogTab.Sales);
                    Save();
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }
}

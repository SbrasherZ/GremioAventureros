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

    enum BossTab { Adventurers, Till, Guild, Town }
    enum BossAdventurerSort { Rank, Copper }

    static readonly string[] BossTabNames = { "Aventureros", "Caja", "Gremio", "Pueblo" };

    bool showBossMenu;
    BossTab bossTab = BossTab.Adventurers;
    BossAdventurerSort bossAdventurerSort = BossAdventurerSort.Rank;
    Adventurer selectedBossAdventurer;
    Vector2 bossAdventurerScroll, bossSheetScroll, bossTownScroll;
    GUIStyle bossListItemStyle, bossCalendarStyle;

    bool AtBossChair
    {
        get
        {
            if (!player || GuildHall.BossChairSpot == Vector3.zero) return false;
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
        if (bossListItemStyle != null) return;
        bossListItemStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(8, 8, 5, 5),
            wordWrap = false,
            clipping = TextClipping.Clip,
        };
        bossCalendarStyle = new GUIStyle(pauseBodyStyle) { richText = true };
    }

    void DrawBossMenu()
    {
        if (!showBossMenu) return;
        EnsureBossMenuStyles();

        float width = Mathf.Min(BossMenuWidth, Screen.width - 40f);
        float height = Mathf.Min(BossMenuHeight, Screen.height - 40f);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, pauseBoxStyle);
        GUILayout.Label("Oficina del Jefe", pauseTitleStyle);
        GUILayout.Space(8f);

        GUILayout.BeginHorizontal();
        for (int i = 0; i < BossTabNames.Length; i++)
        {
            var tab = (BossTab)i;
            GUI.contentColor = tab == bossTab ? Color.yellow : Color.white;
            if (GUILayout.Button(BossTabNames[i], GUILayout.Height(BossTabHeight)))
                bossTab = tab;
        }
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(8f);

        switch (bossTab)
        {
            case BossTab.Adventurers: DrawBossAdventurersTab(width); break;
            case BossTab.Till: DrawBossTillTab(); break;
            case BossTab.Guild: DrawBossGuildTab(); break;
            case BossTab.Town: DrawBossTownTab(); break;
        }

        GUILayout.Space(6f);
        GUILayout.BeginHorizontal();
        GUILayout.Label("E o Esc: cerrar", pauseBodyStyle);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Cerrar", GUILayout.Width(BossCloseButtonWidth), GUILayout.Height(BossButtonHeight)))
            CloseBossMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void DrawBossAdventurersTab(float menuWidth)
    {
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
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Rank ? Color.yellow : Color.white;
        if (GUILayout.Button("Rango", GUILayout.Width(BossSortButtonWidth)))
            bossAdventurerSort = BossAdventurerSort.Rank;
        GUI.contentColor = bossAdventurerSort == BossAdventurerSort.Copper ? Color.yellow : Color.white;
        if (GUILayout.Button("Plata", GUILayout.Width(BossSortButtonWidth)))
            bossAdventurerSort = BossAdventurerSort.Copper;
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(4f);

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
                string line = $"{a.Name} · {DisplayText.Of(a.Class)} · {a.Rank}·nv {a.Level} · {marker}";
                GUI.contentColor = a == selectedBossAdventurer ? Color.yellow : Color.white;
                if (GUILayout.Button(line, bossListItemStyle))
                    selectedBossAdventurer = a;
            }
            GUI.contentColor = Color.white;
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();

        GUILayout.Space(BossPanelGap);

        // Right column: sheet of the selected adventurer.
        float rightWidth = Mathf.Min(SheetWidth + BossSheetScrollPadding, menuWidth * 0.5f);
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
        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));
        GUILayout.Label($"Caja: {Currency.Format(guild.Copper)}", pauseHeadingStyle);
        GUILayout.Space(4f);
        GUILayout.Label($"Deuda: {Currency.Format(guild.Debt)}", pauseBodyStyle);
        GUILayout.Space(4f);
        GUILayout.Label(guild.StockUnits > 0
            ? $"Recursos: {guild.StockUnits} unidades (≈{Currency.Format(guild.StockValue)} hoy)"
            : "Recursos: 0 unidades", pauseBodyStyle);
        if (guild.ActiveCrownOrder is PriceEvent order)
        {
            string resName = guild.Story.FindResource(order.ResourceId)?.Units ?? order.ResourceId;
            int daysLeft = Math.Max(0, order.EndDay - guild.Day);
            GUILayout.Space(4f);
            GUILayout.Label($"Pedido de la Corona: {resName} ({order.Delivered}/{order.Wanted}, quedan {daysLeft} {(daysLeft == 1 ? "día" : "días")})", pauseBodyStyle);
        }
        GUILayout.Space(4f);
        GUILayout.Label(guild.Debt > 0
            ? $"Préstamo: deuda pendiente de {Currency.Format(guild.Debt)} (la Corona retiene hasta un 25 % de los pagos hasta saldarla)"
            : $"Préstamo disponible: {Currency.Format(guild.Loan)} (interés {guild.LoanInterest} %, deuda total {Currency.Format(guild.DebtPerLoan)})", pauseBodyStyle);

        GUILayout.Space(12f);
        GUILayout.BeginHorizontal();
        if (guild.SaleValue > 0 && GUILayout.Button("Vender recursos a la Corona", GUILayout.Height(BossButtonHeight)))
            SellResourcesToCrown();
        if (GUILayout.Button("Pedir préstamo", GUILayout.Height(BossButtonHeight)))
            RequestLoanFromCrown();
        GUILayout.EndHorizontal();

        if (guild.StockUnits > 0 && guild.SaleValue <= 0)
        {
            GUILayout.Space(4f);
            GUILayout.Label("El stock actual está reservado para las vitrinas.", pauseBodyStyle);
        }

        GUILayout.Space(12f);
        GUILayout.Label("Compra de armas", pauseHeadingStyle);
        GUILayout.Space(4f);
        GUILayout.Label($"El gremio compra armas al {guild.WeaponBuyShare} % del valor, desde {DisplayText.Of(guild.WeaponBuyMinRarity)}", pauseBodyStyle);
        GUILayout.Label($"Legendarias y míticas: {(guild.BuyTopWeapons ? "sí" : "no")}", pauseBodyStyle);
        GUILayout.Space(4f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("−", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangeWeaponBuyShare(-Guild.WeaponBuyShareStep);
        if (GUILayout.Button("+", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangeWeaponBuyShare(Guild.WeaponBuyShareStep);
        if (GUILayout.Button("◀", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangeWeaponBuyMinRarity(-1);
        if (GUILayout.Button("▶", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangeWeaponBuyMinRarity(1);
        if (GUILayout.Button("Comprar legendarias y míticas", GUILayout.Height(BossButtonHeight)))
        {
            guild.BuyTopWeapons = !guild.BuyTopWeapons;
            Log($"Comprar armas legendarias y míticas: {(guild.BuyTopWeapons ? "sí" : "no")}", LogTab.Sales);
            Save();
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(4f);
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
        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));
        GUILayout.Label($"Rango {guild.Rank} · reputación {guild.Reputation}"
            + (guild.Rank < Rank.S
                ? $"/{guild.NextRankReputation} (faltan {Math.Max(0, guild.NextRankReputation - guild.Reputation)} para {guild.Rank + 1})"
                : " (rango máximo)")
            + $" · mazmorras hasta {guild.MaxDungeonRank}", pauseBodyStyle);
        GUILayout.Space(4f);

        GUILayout.Label(CalendarLine(), bossCalendarStyle);
        GUILayout.Space(4f);

        int night = guild.OpenNightContracts;
        GUILayout.Label($"Contratos abiertos: {guild.OpenContracts}"
            + (night == 0 ? "" : $", {night} nocturnos" + (guild.IsNight ? "" : $" (desde las {Guild.PhaseHours[(int)DayPhase.Night]}:00)")), pauseBodyStyle);
        GUILayout.Space(4f);

        GUILayout.Label($"Cupo: {guild.Adventurers.Count}/{guild.Capacity}   Tasación: {guild.Precision:P0}   Margen Corona: {guild.Commission:P0}   Recompensas: x{guild.RewardMultiplier:0.0}", pauseBodyStyle);
        GUILayout.Space(8f);

        GUILayout.Label(guild.ReceptionistHired
            ? $"Recepcionista: contratada · política {PolicyNames[(int)guild.Policy]} ({Currency.Format(Guild.ReceptionistWage)}/día)"
            : $"Recepcionista: sin contratar ({Currency.Format(Guild.ReceptionistWage)}/día)", pauseBodyStyle);
        GUILayout.Space(4f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(guild.ReceptionistHired ? "Despedir recepcionista" : "Contratar recepcionista", GUILayout.Height(BossButtonHeight)))
            ToggleReceptionist();
        if (guild.BuiltCount(Building.ShopCounter) > 0)
        {
            string shopkeeperLabel = guild.ShopkeeperHired
                ? "Despedir tendero"
                : $"Contratar tendero ({Guild.ShopkeeperWage} c por día)";
            if (GUILayout.Button(shopkeeperLabel, GUILayout.Height(BossButtonHeight)))
                ToggleShopkeeper();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(12f);
        GUILayout.Label("Paneles del gremio", pauseHeadingStyle);
        GUILayout.Space(4f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Partes (L)", GUILayout.Height(BossButtonHeight)))
        {
            CloseBossMenu();
            showReports = true;
            showWall = showTown = false;
        }
        if (GUILayout.Button("Muro (M)", GUILayout.Height(BossButtonHeight)))
        {
            CloseBossMenu();
            showWall = true;
            showReports = showTown = false;
        }
        if (GUILayout.Button("Poblado (I)", GUILayout.Height(BossButtonHeight)))
        {
            CloseBossMenu();
            showTown = true;
            showReports = showWall = false;
        }
        if (GUILayout.Button("Salir en persona (O)", GUILayout.Height(BossButtonHeight)))
        {
            CloseBossMenu();
            OpenOutingPanel();
        }
        GUILayout.EndHorizontal();

        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();
    }

    void DrawBossTownTab()
    {
        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Precio de la parcela: {Currency.Format(guild.PlotPrice)}", pauseBodyStyle, GUILayout.ExpandWidth(false));
        GUILayout.Space(8f);
        if (GUILayout.Button("−", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangePlotPrice(-1);
        if (GUILayout.Button("+", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangePlotPrice(1);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(2f);
        GUILayout.Label($"Barrios: {DisplayText.Of(District.Noble)} {Currency.Format(guild.PriceFor(TownTuning.NoblePriceFactor))} · "
            + $"{DisplayText.Of(District.Middle)} {Currency.Format(guild.PriceFor(TownTuning.MiddlePriceFactor))} · "
            + $"{DisplayText.Of(District.Outer)} {Currency.Format(guild.PriceFor(TownTuning.OuterPriceFactor))}", pauseBodyStyle);

        GUILayout.Space(10f);
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Compra de recursos a los aventureros: {guild.BuyShare} % del precio de la Corona", pauseBodyStyle, GUILayout.ExpandWidth(false));
        GUILayout.Space(8f);
        if (GUILayout.Button("−", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangeBuyShare(-1);
        if (GUILayout.Button("+", GUILayout.Width(BossSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            ChangeBuyShare(1);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(10f);
        GUILayout.Label("Recursos", pauseHeadingStyle);
        GUILayout.Space(4f);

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
                if (GUILayout.Button(UseNames[(int)use], GUILayout.Width(StorageUseButtonWidth), GUILayout.Height(BossButtonHeight)))
                {
                    var next = (ResourceUse)(((int)use + 1) % UseNames.Length);
                    guild.SetUse(r.Id, next);
                    Log($"{Capital(r.Units)}: {UseNames[(int)next]}", LogTab.Sales);
                    Save();
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);
            }
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }
}

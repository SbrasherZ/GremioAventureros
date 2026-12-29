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
    const float BossTabHeight = 28f;
    const float BossButtonHeight = 28f;
    const float BossSmallButtonWidth = 34f;
    const float BossCloseButtonWidth = 90f;
    const float BossPanelGap = 10f;

    enum BossTab { Adventurers, Guild, Till, Supplies, Town, Mail }
    static readonly int[] TillContributions = { 10, 100, 1000 }; // copper, from the Boss's purse

    enum BossAdventurerSort { Rank, Copper, Happiness }

    static string BossTabLabel(BossTab tab) => tab switch
    {
        BossTab.Adventurers => Loc.T("Aventureros", "Adventurers"),
        BossTab.Guild => Loc.T("Gremio", "Guild"),
        BossTab.Till => Loc.T("Dinero", "Money"),
        BossTab.Supplies => Loc.T("Compras", "Purchases"),
        BossTab.Town => Loc.T("Pueblo", "Town"),
        BossTab.Mail => Loc.T("Correo", "Mail"),
        _ => "",
    };

    bool showBossMenu;
    BossTab bossTab = BossTab.Adventurers;

    public bool BossMenuShown => showBossMenu;
    public bool BossPlotsTabShown => showBossMenu && bossTab == BossTab.Town;
    BossAdventurerSort bossAdventurerSort = BossAdventurerSort.Rank;
    Adventurer selectedBossAdventurer;
    Vector2 bossAdventurerScroll, bossSheetScroll;
    GUIStyle bossListItemStyle;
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
            else if (bossTab == BossTab.Guild && renamingAdventurer == null) OfficeGuildKeys(keyboard);
            return true;
        }

        if (!building && keyboard.eKey.wasPressedThisFrame)
        {
            if (AtBossChair) { OpenBossMenu(); return true; }
            if (AtMailbox) { OpenBossMail(); return true; }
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

    void OpenBossMail()
    {
        mailErrands = false;
        OpenBossMenu(BossTab.Mail);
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

    const int BossCrestPixels = 96;

    // The roster tab's rows, built once per frame: OnGUI runs several events a frame and the search, sort and text are not cheap.
    readonly List<Adventurer> bossRosterRows = new List<Adventurer>();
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
    }

    static string AdventurerLocationMarker(AdventurerNpc npc)
    {
        if (npc == null) return Loc.T("en el gremio", "in the hall");
        return npc.Current switch
        {
            State.ToDoor when npc.Leaving => Loc.T("se va", "leaving"),
            State.ToDoor or State.OnMission or State.Returning or State.Escorting => Loc.T("de misión", "on a contract"),
            State.ToHome or State.Home => Loc.T("en casa", "at home"),
            State.Strolling => Loc.T("en el pueblo", "in town"),
            State.Gathering => Loc.T("en la plaza", "in the square"),
            _ => Loc.T("en el gremio", "in the hall"),
        };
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
}

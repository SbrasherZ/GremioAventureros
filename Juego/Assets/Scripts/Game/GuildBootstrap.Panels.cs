using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The hall's panels: one at a time, never over another menu. While one is open the player neither walks nor looks; its own key
// or Esc closes it, another panel's key switches to that one.
public partial class GuildBootstrap
{
    public enum Panel { None, Help, Licenses, Trades, Auction, Forge, Titles, World, Altar, Mannequin, Tailor, Gazette, Inspection }

    public Panel OpenedPanel { get; private set; }
    int panelOpenedFrame = -1;

    Dictionary<Panel, GuildPanel> panels;
    Dictionary<Panel, GuildPanel> Panels => panels ??= new Dictionary<Panel, GuildPanel>
    {
        [Panel.Forge] = new ForgePanel(this), [Panel.Titles] = new TitlesPanel(this), [Panel.World] = new WorldPanel(this),
        [Panel.Altar] = new AltarPanel(this), [Panel.Trades] = new TradesPanel(this), [Panel.Auction] = new AuctionPanel(this),
        [Panel.Mannequin] = new MannequinPanel(this), [Panel.Licenses] = new LicensesPanel(this), [Panel.Help] = new HelpPanel(this),
        [Panel.Tailor] = new TailorPanel(this),
        [Panel.Gazette] = new GazettePanel(this), [Panel.Inspection] = new InspectionPanel(this),
    };

    AuctionPanel AuctionHouse => (AuctionPanel)Panels[Panel.Auction];
    public void StartAuction(Weapon weapon, int startingBid) => AuctionHouse.StartAuction(weapon, startingBid);

    bool AwardTitles() => !guild.ClassPending && ((TitlesPanel)Panels[Panel.Titles]).Award();

    void TickPanels()
    {
        foreach (var p in Panels.Values) p.Tick(Keyboard.current);
    }

    void DrawPanels()
    {
        if (guild == null) return;
        foreach (var p in Panels.Values) p.DrawAlways();
        if (OpenedPanel != Panel.None && !CraftingMinigameHud.IsOpen) Panels[OpenedPanel].Draw();
    }

    static Panel PanelForKey(Keyboard k) =>
        k.shiftKey.isPressed ? Panel.None // Shift + F3 and Shift + F7 are the developer views
        : k.f1Key.wasPressedThisFrame ? Panel.Help
        : k.f3Key.wasPressedThisFrame ? Panel.Licenses
        : k.f5Key.wasPressedThisFrame ? Panel.Trades
        : k.f7Key.wasPressedThisFrame ? Panel.Auction
        : k.f9Key.wasPressedThisFrame ? Panel.Forge
        : k.f10Key.wasPressedThisFrame ? Panel.Titles
        : k.f11Key.wasPressedThisFrame ? Panel.World
        : Panel.None;

    internal bool CanOpenPanel => !building && !OtherGuildMenuOpen && !showFaceGestures && !chatOpen && !showMainMenu && !showCreator && !showKingdomMenu;

    GazettePanel Paper => (GazettePanel)Panels[Panel.Gazette];

    internal AdventurerFigure FigureOf(Adventurer a)
    {
        var npc = System.Array.Find(NpcsThisFrame(), n => n && n.Data == a);
        return npc ? npc.Figure : null;
    }

    // From an object of the hall (E) or a key. False when another menu is on screen.
    public bool OpenPanel(Panel panel)
    {
        if (panel == Panel.None || (OpenedPanel == Panel.None && !CanOpenPanel)) return false;
        OpenedPanel = panel;
        inspectedNpc = null; // a card left open lay under the panel and took its clicks
        ClearModerationUiState();
        showReports = showWall = showTown = showLog = false;
        ForgetGoods();
        panelOpenedFrame = Time.frameCount;
        Panels[panel].Opened();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        return true;
    }

    public void ClosePanel()
    {
        OpenedPanel = Panel.None;
        Cursor.lockState = chatOpen || OtherGuildMenuOpen || showFaceGestures ? CursorLockMode.None : CursorLockMode.Locked;
    }

    bool PanelOpen(Keyboard k)
    {
        if (CraftingMinigameHud.IsOpen) return true; // it reads its own keys
        var asked = PanelForKey(k);
        // A letter key: only from the hall or to close it, as another panel may have a name being typed.
        if (k.pKey.wasPressedThisFrame && (OpenedPanel == Panel.None && Paper.HasIssue || OpenedPanel == Panel.Gazette)) asked = Panel.Gazette;
        if (OpenedPanel == Panel.None) return OpenPanel(asked);
        if (panelOpenedFrame == Time.frameCount) return true; // the E that opened it
        bool closedByE = k.eKey.wasPressedThisFrame
            && OpenedPanel is Panel.Altar or Panel.Mannequin or Panel.Forge or Panel.Trades or Panel.Auction;
        if (k.escapeKey.wasPressedThisFrame || asked == OpenedPanel || closedByE) ClosePanel();
        else OpenPanel(asked);
        return true;
    }

    // ---- What a panel needs from the hall (GuildPanel) ----

    internal System.Random Rng => rng;

    // The Boss put on or took off a garment of the wardrobe.
    internal void ClothesChanged()
    {
        inventoryPreviewDirty = true;
        RefreshPlayerClothes();
        RefreshBossHoloPanel();
        Save();
    }

    internal int CountPlacedModel(FurnitureType type)
    {
        int n = 0;
        for (int i = 0; i < placed.Count; i++)
            if (Catalog[placed[i].entry].model == type && placed[i].piece) n++;
        return n;
    }

    // The placed piece of that kind nearest to the player; null when none is within reach.
    internal Transform NearestPiece(FurnitureType type, float reach = float.PositiveInfinity)
    {
        if (!player) return null;
        float bestSq = reach * reach;
        Transform best = null;
        for (int i = 0; i < placed.Count; i++)
        {
            if (Catalog[placed[i].entry].model != type || !placed[i].piece) continue;
            var d = player.transform.position - placed[i].piece.transform.position;
            float sq = d.x * d.x + d.z * d.z;
            if (sq <= bestSq) { bestSq = sq; best = placed[i].piece.transform; }
        }
        return best;
    }

    // Only who is in town can sit down: those out on a mission do not pay for a meal here.
    internal Adventurer[] DinersInTown() =>
        System.Array.ConvertAll(System.Array.FindAll(NpcsThisFrame(), n => n && !n.PlayerAvatar && n.Current != AdventurerNpc.State.OnMission), n => n.Data);

    internal Adventurer[] OutOnMission() =>
        System.Array.ConvertAll(System.Array.FindAll(NpcsThisFrame(), n => n && n.Current == AdventurerNpc.State.OnMission), n => n.Data);

    Mission OutOnContract(Adventurer a) =>
        System.Array.Find(NpcsThisFrame(), n => n && n.Data == a && n.Current == AdventurerNpc.State.OnMission) is AdventurerNpc npc ? npc.Mission : null;

    static string OrderFilledLine => Loc.T($"Pedido de la Corona cumplido (+{Guild.CrownOrderReputation} de reputación)", $"Crown order filled (+{Guild.CrownOrderReputation} reputation)");

    // With a mission but still on their way to the gate: a siege holds their departure.
    HashSet<Adventurer> StillLeaving() =>
        new HashSet<Adventurer>(NpcsThisFrame().Where(n => n && n.Mission != null && n.Current != AdventurerNpc.State.OnMission).Select(n => n.Data)
            .Concat(gatheringParties.SelectMany(g => g.Members).Where(n => n).Select(n => n.Data)));

    public void DefendGateInPerson()
    {
        if (!guild.OverflowActive) return;
        CallOffPreparedOuting();
        if (!SavedForSure()) return;
        ClosePanel();
        ArenaBootstrap.BossGuild = guild;
        ArenaBootstrap.BossPlateName = AdventurerMode ? guild.PlayerAdventurer.ShownName : null;
        ArenaBootstrap.BossGear = guild.PlayerGear;
        ArenaBootstrap.BossLook = guild.PlayerLook;
        ArenaBootstrap.BossStats = guild.PlayerStats;
        ArenaBootstrap.BossClass = guild.PlayerClass;
        ArenaBootstrap.BossSkillPicks = guild.ClassPending ? null : guild.PlayerSkillPicks.ToArray();
        ArenaBootstrap.BossPassives = guild.PlayerPassives.Ranks();
        ArenaBootstrap.BossKingdom = guild.Kingdom;
        ArenaBootstrap.PendingSiege = SiegeSession.Create(guild, rng.Next(), InFlight(null), StillLeaving());
        Save();
        SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot,
            Loc.T("Defensa del Portón", "Gate Defense"),
            Loc.T("Cambiando a Modo Combate…", "Switching to Combat Mode…"));
    }
}

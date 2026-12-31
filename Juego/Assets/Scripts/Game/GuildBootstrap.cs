using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Test guild, built from code so it does not depend on editing the scene: the hall and its furniture come from GuildHall.
// shortcut: everything in a single script and with OnGUI; split into scene, prefabs and real UI once the loop is validated.
// The viewers' chat commands live in GuildBootstrap.Chat.cs, build mode in GuildBootstrap.Build.cs.
public partial class GuildBootstrap : MonoBehaviour
{
    const float Sensitivity = 0.1f, CounterReach = 3f, ShopCounterReach = 3f, BuildReach = 8f, CameraFarClip = 3000f;
    const float BossStepOffset = 0.4f; // CharacterController step: a house door step is up to 0.36 m
    const float SheetReach = 3f, SheetAngle = 25f, SheetCloseExtra = 2f, SheetWidth = 340f, SheetMargin = 14f;
    static Vector3 Circle => GuildHall.Circle;
    static readonly string[] Names = { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "Ren" };

    Guild guild;
    int lastCapacity;
    // Where the game is saved; null means the player's file. The PlayMode tests put their own before booting.
    public static ISaveRepository Repository;
    bool skipNextSimFrame;
    // The guild's random source. Null (players): unseeded, as always. The PlayMode tests set a seed before booting so runs repeat.
    public static int? Seed;
    public static WorldEventKind ActiveWorldEventForSky;
    readonly System.Random rng = Seed is int seed ? new System.Random(seed) : new System.Random();
    readonly List<string> log = new List<string>(); // the last lines, for the PlayMode tests
    const int LogLines = 12;
    const float LogToastSeconds = 8f;
    const int LogToastCount = 3;
    readonly List<(string text, float until, Color tint)> logToasts = new List<(string, float, Color)>();
    ActivityLog activityLog = new ActivityLog(); // not saved; it goes along on an outing with the guild and comes back (Start)

    // Traits, report templates and hall chatter, from Assets/Resources/Narrativa.json (writers edit it). Without it the game
    // still runs: plain result lines and no traits.
    NarrativeData narrative = NarrativeData.Empty;
    Narrator narrator = new Narrator(NarrativeData.Empty);
    static readonly List<string> reports = new List<string>(); // the last narrated reports, for the L panel; kept through outings (Start)
    const int ReportHistory = 12;
    enum DevTab { Numbers, Adventurers, Log }
    bool showReports, showWall, showLog;
    DevTab devTab = DevTab.Numbers;
    static readonly string[] DevTabNames = { "Números", "Aventureros", "Registro" };
    static readonly string[] DevTabNamesEn = { "Overview", "Adventurers", "Log" };
    LogTab logTab = LogTab.Adventures;
    string logActorFilter;
    Vector2 logScroll, adventurerScroll, leftPanelScroll, numbersScroll, npcSheetScroll;
    static readonly string[] LogTabNames = { "Aventuras", "Comida y bebida", "Social", "Muertes", "Ventas", "Poblado" };
    static readonly string[] LogTabNamesEn = { "Adventures", "Food & Drink", "Social", "Deaths", "Sales", "Town" };

    static string DevTabLabel(int i) => Loc.IsEnglish ? DevTabNamesEn[i] : DevTabNames[i];
    static string LogTabLabel(int i) => Loc.IsEnglish ? LogTabNamesEn[i] : LogTabNames[i];
    string banner; // promotion of the guild, shown for a few seconds
    float bannerUntil;
    CharacterController player;
    Transform cam;
    float pitch;

    // Party for a dungeon, one at a time while forming: it recruits on the square, closes on arrival at the counter,
    // and enters counterRequests where its queue patience scales with the queue (or waits AwayPatience when nobody can serve).
    const float FormingTime = 12f, CounterPatience = (float)Guild.CounterPatienceSeconds, AwayPatience = (float)Guild.AwayPatienceSeconds, RequestBubbleEvery = 12f;
    const float PartyNoteWidth = 600f; // three figures side by side and the per-unit rows of a trade need the room
    const string ResistBubbleLine = "Quiero ir solo";
    const string AngryBubbleLine = "Haré lo que yo quiera";

    // Deterministic test hooks for solo dungeon company resistance/obedience rolls (null in gameplay).
    public static bool? ResistCompanyOverride;
    public static bool? ObeyDemandOverride;

    enum CounterRequestKind { Party, SoloJob, Plot, Trade }
    // WaitingToRecruit: the Boss asked it to look for one more while another party was recruiting; it keeps its place and
    // starts recruiting when that one finishes (UpdateParty). Nobody serves it and its patience does not run meanwhile.
    enum CounterRequestState { Queued, Processing, HeldForBoss, WaitingToRecruit }

    sealed class CounterRequest
    {
        public CounterRequestKind Kind;
        public CounterRequestState State = CounterRequestState.Queued;
        public readonly List<AdventurerNpc> Party = new List<AdventurerNpc>(); // Count==1 for SoloJob/Plot/Trade; Party[0] is leader/asker
        public Mission Mission;                                                // null for Plot and Trade
        public int Estimate;
        public (double success, double fall, double death) Risk;
        public double Power;          // the party's real power (MissionPower.Party)
        public double ShownThreat;    // the mission's threat as appraised: the one that gives Risk.success against Power
        public float Duration;
        public float QueueWait;       // accumulates while someone can serve (Queued with receptionist/Boss, or HeldForBoss with Boss at counter); paused while Processing
        public float AwayWait;        // accumulates when nobody can serve (Queued without receptionist and Boss away, or HeldForBoss with Boss away)
        public float PatienceCap;     // scaled queue cap for Party/SoloJob, PlotAskPatience for Plot, TradeAskPatience for Trade
        public float NextBubbleAt;
        public int WindowIndex = -1;  // -1 = unassigned/Boss, 0..MaxWindows-1 = receptionist slot
        public int QueueWindow = -1;  // assigned line while Queued (-1 = unassigned/Boss)
        public float ProcessTimer;    // counts up to ProcessTotal
        public float ProcessTotal;    // Guild.ProcessSeconds(shift.Tier)
        public int BubbleStep;        // tracks progress speech bubbles during processing
        public string HeldReason;     // non-null when State == HeldForBoss
        public bool Resisted;         // solo dungeon NPC resisted looking for company; transient (not saved)
        public bool LedByPlayer;      // the player's avatar was the leader when the request closed (an NPC leader losing its place never hands it over)
        public Vector3 SquareCenter;
        public float SquareBaseAngle;
        public bool Arrived;          // Plot and Trade: the asker has reached its spot at its counter
        // Plot-specific:
        public int PlotId = -1;
        public bool PlotNoOtherLeft, PlotRepicked;
        public readonly HashSet<int> OfferedPlotIds = new HashSet<int>();
        public TradeOffer Offer;      // Trade only; refreshed while it waits
        // A wish (Offer.Wish, HandSale.cs): asked to wait, seconds left, prices turned down, its last answer, what the Boss said no to.
        public bool Fetching;
        public float FetchLeft;
        public int OffersMade;
        public string Reply;
        public readonly List<Wish> Refused = new List<Wish>();
        public Vector3 Spot;          // Trade only: where it was sent, to follow a moved shop counter
    }

    static bool IsMissionRequest(CounterRequest r) => r.Kind is CounterRequestKind.Party or CounterRequestKind.SoloJob;

    readonly List<AdventurerNpc> party = new List<AdventurerNpc>();
    readonly List<AdventurerNpc> counterQueue = new List<AdventurerNpc>();
    readonly List<CounterRequest> counterRequests = new List<CounterRequest>();
    CounterRequest bossRequest; // claimed by the Boss only while in counter mode (or legacy party note)
    Mission partyMission;
    bool showPartyNote;
    AdventurerNpc inspectedNpc;
    Adventurer renamingAdventurer, confirmRemoveAdventurer;
    string renameInput = "", renameError;
    bool focusRename;
    float topHudBottomY;
    float partySince; // Time.time when the first one joined the forming party

    static bool IsClaimableByBoss(CounterRequest r) =>
        r != null && IsMissionRequest(r) && r.Party.Count > 0
        && (r.State == CounterRequestState.HeldForBoss || r.State == CounterRequestState.Queued);

    // Picks HeldForBoss first, then the oldest Queued request not being processed by a receptionist.
    CounterRequest PickBossMissionRequest()
    {
        if (AdventurerMode) return null; // no Boss: the receptionist answers everything
        CounterRequest fallback = null;
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (!IsMissionRequest(r) || r.Party.Count == 0 || r.State == CounterRequestState.Processing) continue;
            if (r.State == CounterRequestState.HeldForBoss) return r;
            if (fallback == null && r.State == CounterRequestState.Queued) fallback = r;
        }
        return fallback;
    }

    // Maintains the Boss's window claim while in counter mode; clears it outside counter mode and re-picks if a receptionist took it.
    CounterRequest SyncBossClaim()
    {
        if (!CounterModeActive && !showPartyNote)
        {
            bossRequest = null;
            return null;
        }
        if (bossRequest == null || !counterRequests.Contains(bossRequest) || !IsClaimableByBoss(bossRequest))
        {
            if (bossRequest != null) HudKit.Settle(); // a receptionist took it: another paper comes under his hand
            bossRequest = PickBossMissionRequest();
        }
        ShowPendingRequestBubble(bossRequest);
        return bossRequest;
    }

    // Current claimable mission request for the Boss (never a request in Processing).
    CounterRequest BossMissionRequest
    {
        get
        {
            if (CounterModeActive || showPartyNote) return SyncBossClaim();
            bossRequest = null;
            return PickBossMissionRequest();
        }
    }

    CounterRequest ActivePlotRequest => FirstRequestOf(CounterRequestKind.Plot);
    CounterRequest ActiveTradeRequest => FirstRequestOf(CounterRequestKind.Trade);
    CounterRequest ArrivedTradeRequest => ActiveTradeRequest is { Arrived: true } r ? r : null; // the one the Boss can answer

    CounterRequest FirstRequestOf(CounterRequestKind kind)
    {
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (r.Kind == kind && r.Party.Count > 0) return r;
        }
        return null;
    }

    bool HasActiveMissionRequest => BossMissionRequest != null;
    bool HasCounterRequest => BossRole && (HasActiveMissionRequest || ActivePlotRequest != null);

    static Vector3 Display => GuildHall.Display;
    Weapon shown; // first weapon in storage; null if it is empty
    GameObject shownModel;

    void Show(Weapon next)
    {
        if (shownModel) Destroy(shownModel);
        shown = next;
        if (shown == null) return;
        shownModel = WeaponModel.Create(shown);
        shownModel.transform.position = Display + Vector3.up * 1.6f;
    }

    const float StorageReach = 2.6f;
    bool AtStorage
    {
        get
        {
            if (!player) return false;
            var pos = player.transform.position;
            float reachSq = StorageReach * StorageReach;
            for (int i = 0; i < placed.Count; i++)
            {
                if (!IsStoreFurniture(Catalog[placed[i].entry].model) || !placed[i].piece) continue;
                var d = pos - placed[i].piece.transform.position;
                if (d.x * d.x + d.z * d.z <= reachSq) return true;
            }
            var storage = GuildHall.CurrentPlan?.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Storage); // the room itself keeps things, bare or not
            if (storage != null) return GuildHall.InnerRect(storage.Rect).Contains(new Vector2(pos.x, pos.z));
            if (!GuildHall.StartEmpty)
            {
                var d = pos - GuildHall.StorageSpot;
                return d.x * d.x + d.z * d.z < reachSq;
            }
            return false;
        }
    }

    void UpdateDisplayStand()
    {
        UpdateStoreroom();
        var current = guild.Storage.Count > 0 ? guild.Storage[0] : null;
        if (current != shown) Show(current);
        if (shownModel) shownModel.transform.Rotate(0, 40 * Time.deltaTime, 0);
    }

    // Not in the combat arena's scene, which has its own bootstrap (ArenaBootstrap).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != ArenaBootstrap.SceneName) Boot();
    }

    static void Boot() => new GameObject("Gremio").AddComponent<GuildBootstrap>();

    // The guild and its territory, as the game opens: used when coming back from the arena.
    public static void BootAll()
    {
        Boot();
        Territory.BootTerritory();
    }

    void Start()
    {
        if (inventoryHost) return;
        Paused = false;
        AdventurerNpc.ClearGatherings();
        GameSettings.Apply();
        if (Camera.main) Destroy(Camera.main.gameObject);

        var body = new GameObject("Jefe");
        body.transform.position = new Vector3(0, 1.1f, 0);
        player = body.AddComponent<CharacterController>();
        CrowdMember.Add(body, CrowdTuning.BossRadius, CrowdTuning.PlayerRank);
        player.stepOffset = BossStepOffset;
        cam = new GameObject("Camara", typeof(Camera), typeof(AudioListener)).transform;
        cam.SetParent(body.transform, false);
        cam.localPosition = new Vector3(0, 0.7f, 0);
        var guildCam = cam.GetComponent<Camera>();
        guildCam.farClipPlane = CameraFarClip;
        GraphicsApplier.SetGuildCamera(guildCam);
        GameSettings.Changed += OnGraphicsSettingsChanged;
        Cursor.lockState = CursorLockMode.Locked;

        // Loaded before summoning, so the capacity check counts the adventurers who came back.
        Repository ??= CurrentSlotRepository();
        ChatSource ??= CreateDefaultChatSource();
        narrative = LoadNarrative();
        LoadConversations();
        narrator = new Narrator(narrative);
        // Back from an outing the hall boots anew, but it is still the same session: its history goes on.
        bool backFromOuting = ArenaBootstrap.ReturningBoss?.Log != null;
        if (backFromOuting) activityLog = ArenaBootstrap.ReturningBoss.Log;
        else reports.Clear();
        guild = SaveFormat.Load(Repository, why => { Debug.LogWarning(why); saveSetAside = true; }, out var save, narrative);
        loadedFromSave = guild != null;
        if (guild == null)
        {
            guild = new Guild { Copper = Guild.StartingCopper, BossCopper = Guild.StartingBossCopper, Seed = rng.Next() };
            guild.PlayerGear.AddResource(ShowcaseTuning.TorchId, 1);
            guild.StockNewShop();
        }
        else
        {
            if (!backFromOuting) Log("Partida cargada");
            if (guild.PlayerLook == null) guild.PlayerLook = new CharacterLook { Name = "Jefe" };
            if (guild.Day > 0 && guild.BloodMoonToday)
            {
                if (guild.DayTime >= Guild.TimeAt(CalendarRules.BloodMoonWarnHour)) bloodMoonWarnedDay = guild.Day;
                if (guild.IsBloodMoon) bloodMoonStartedDay = guild.Day;
            }
            lastWeather = guild.Day > 0 && guild.WeatherToday != null ? guild.Weather : (Weather?)null;
        }
        guild.Story = narrative;
        guild.Errands = ArenaBootstrap.GetErrandLibrary();
        guild.Log = activityLog;
        guild.NeedsEvent += OnNeedsEvent;
        guild.OutOn = OutOnContract;
        guild.EnsureTraits(); // older saves: from each one's user id or name
        guild.EnsureNames();  // and their surnames and aliases
        int effectiveHallSeed = save?.HallSeed ?? rng.Next();
        if (save != null && guild.Homes.Count > 0)
            guild.MapSavedPlots(TownPlan.Generate(effectiveHallSeed));
        // An adventurer's game saved bare had no way to get a board or a counter: loading it brings them.
        GuildHall.StartEmpty = loadedFromSave ? save.BareHall && !guild.AdventurerMode : !FurnishedStartForTest;
        BuildHall(effectiveHallSeed);
        SpawnPlayerBody();
        ghostSeed = rng.Next();
        var taken = new List<Rect>(hallTaken);
        int refunded = 0;
        bool hasCounter = false, hasEntranceArch = false;
        storedPieces.Clear();
        foreach (var p in save?.StoredPieces ?? new List<PlacementData>())
        {
            int kept = p?.Piece == null ? -1 : System.Array.FindIndex(Catalog, c => c.building == null && c.model.ToString() == p.Piece);
            if (kept >= 0) storedPieces.Add((kept, p.Seed));
        }
        foreach (var p in save?.Placements ?? new List<PlacementData>())
        {
            if (p.Piece == null && p.Type == Building.DisplayCase) continue; // retired in v59: dropped without further refund
            int entry = p.Piece == null ? System.Array.FindIndex(Catalog, c => c.building == p.Type)
                : System.Array.FindIndex(Catalog, c => c.building == null && c.model.ToString() == p.Piece);
            if (entry < 0) { Debug.LogWarning($"Unknown piece in the save, left out: {p.Piece}"); continue; }
            bool isCounter = IsCounter(entry);
            if (isCounter && hasCounter) continue; // there is only one
            var model = Catalog[entry].model;
            if (model == FurnitureType.EntranceArch && hasEntranceArch)
            {
                guild.Copper += CostOf(entry);
                refunded++;
                continue;
            }
            bool takesFloor = Furniture.TakesFloor(model);
            var pos = new Vector3(p.X, p.Y, p.Z);
            var rot = Quaternion.Euler(0, p.Yaw, 0);
            var candidate = Make(entry, pos, rot, p.Seed);
            var fp = Furniture.Footprint(candidate);
            bool fits = model == FurnitureType.EntranceArch
                ? GuildHall.FitsEntranceArch(pos, p.Yaw, WidthOf(entry), ActiveTownPlan(), GateDoorwayZ(), taken)
                : Furniture.IsOutdoor(model)
                    ? GuildHall.FitsOutdoor(fp, ActiveTownPlan(), taken)
                    : (takesFloor ? GuildHall.Fits(fp, taken) : GuildHall.Inside(fp));
            if (!fits)
            {
                if (isCounter || Catalog[entry].building != null)
                {
                    if (GuildHall.TryNearestFreeSpot(candidate, pos, takesFloor, taken, out var movedPos, out var movedRot)
                        || (isCounter && GuildHall.TryNearestFreeSpot(candidate, CounterDefaultSpot(), takesFloor, taken, out movedPos, out movedRot)))
                    {
                        candidate.transform.SetPositionAndRotation(movedPos, movedRot);
                        SyncMovedEssentialPiece(entry, candidate);
                        fits = true;
                    }
                    else if (isCounter)
                    {
                        Destroy(candidate);
                        GuildHall.ClearCounterPlacement();
                        storedPieces.Add((entry, p.Seed));
                        Log("El mostrador no entra en ningún lado: quedó guardado en construcción");
                        continue;
                    }
                    else
                    {
                        Destroy(candidate);
                        guild.Refund(Catalog[entry].building.Value);
                        refunded++;
                        continue;
                    }
                }
                else
                {
                    Destroy(candidate);
                    guild.Copper += CostOf(entry);
                    refunded++;
                    continue;
                }
            }
            if (isCounter) hasCounter = true;
            if (model == FurnitureType.EntranceArch) hasEntranceArch = true;
            placed.Add((entry, p.Seed, candidate));
            if (takesFloor) AddOutdoorTakenRects(taken, model, candidate);
        }
        CountStoreFurniture();
        bool putAway = !AdventurerMode && storedPieces.Exists(p => IsCounter(p.entry)); // the Boss took it off: it waits in the build menu
        if (!hasCounter && !putAway && !GuildHall.StartEmpty) PlaceFurnishedCounter(taken);
        RefreshAmbience();
        if (refunded > 0)
            Log(refunded == 1 ? "Se devolvió 1 pieza que no cabía en el nuevo edificio y se reembolsó su costo"
                : $"Se devolvieron {refunded} piezas que no cabían en el nuevo edificio y se reembolsó su costo");
        var siege = ArenaBootstrap.ReturningSiege;
        var heldBack = SiegeDefenceRules.ResumeAway(guild, siege);
        var awayByAdventurer = new Dictionary<Adventurer, List<AdventurerNpc>>();
        var awayGroups = new List<(AwayParty party, List<AdventurerNpc> npcs)>();
        foreach (var aw in guild.Away)
        {
            var npcs = new List<AdventurerNpc>();
            awayGroups.Add((aw, npcs));
            foreach (var member in aw.Members)
                awayByAdventurer[member] = npcs;
        }
        foreach (var a in guild.Adventurers)
        {
            // shortcut: gatherings are not saved, a reload sends them back to the hall
            var npc = Spawn(a); // loaded adventurers start idle in Reception unless resumed away below
            if (awayByAdventurer.TryGetValue(a, out var npcs))
                npcs.Add(npc);
        }
        // The others' road went on too, as long as the town's clock will: an errand settled in person takes its full hours.
        var back = Outing.PendingReturn;
        double outing = back?.Outing == null ? 0 : back.Outing.Errand != null && !back.Abandoned ? ErrandBoardTuning.ElapsedOutingSeconds(back.Outing.Errand, back.ElapsedSeconds) : back.ElapsedSeconds;
        foreach (var (aw, npcs) in awayGroups)
        {
            var partyList = (aw.Mission.IsDungeon || aw.Mission.MinParty > 1 || npcs.Count > 1) ? npcs : null;
            foreach (var npc in npcs)
                npc.ResumeAway(aw.Mission, (float)System.Math.Max(0, aw.RemainingSeconds - outing), partyList);
        }
        guild.Away.Clear();
        SummonUpToCapacity();
        EnsureNpcCooksAndLog();
        EnsureNpcAlchemistsAndLog();
        CreateReceptionists();
        SyncCounterApproval(); // before an outing return hands resources in
        bool packAdopted = AdoptReturningBoss(); // before the experience: it levels up the stats that came back
        int outingKillExperience = ArenaBootstrap.PendingBossExperience;
        int levelBeforeReturn = guild.PlayerAdventurer?.Level ?? guild.PlayerStats?.Level ?? 0;
        CollectBossExperience(outingKillExperience);
        ArenaBootstrap.PendingBossExperience = 0;
        CollectBossGatheringExperience(ArenaBootstrap.PendingBossGatheringExperience);
        ArenaBootstrap.PendingBossGatheringExperience = 0;
        CollectBossWoodcuttingExperience(ArenaBootstrap.PendingBossWoodcuttingExperience);
        ArenaBootstrap.PendingBossWoodcuttingExperience = 0;
        CollectBossScars();
        CollectOutingConsumables(packAdopted);
        bool returningFromOuting = Outing.PendingReturn != null;
        if (returningFromOuting)
        {
            // Spawn inside the gate on the guild side, facing north (+z) toward the guild; again once the return has moved
            // the clock, since the sun it leaves decides how far the gate's shadow reaches.
            PlaceAtGateReturn();
            ApplyOutingReturn(outingKillExperience, levelBeforeReturn);
            PlaceAtGateReturn();
        }
        else AdvanceDay(0); // a new guild (or a save from before days) starts its first day now: the Crown posts the morning's contracts
        var laidUp = ApplySiegeReturn(heldBack);
        if (packAdopted && AwardTitles()) Save();
        if (guild.ClassPending) PlaceAtSummoningCircle(); // quit before reaching the crystal
        SyncTutorialAfterLoad();
        RefreshTown();
        foreach (var npc in NpcsThisFrame()) // once the town is there, with their tent or house
            if (laidUp.Contains(npc.Data)) npc.LieInBed();
        prevPlayerPos = player.transform.position;
        skipNextSimFrame = true;
        // Tests must not see the menu: it freezes the world.
        if (!MainMenuShown && !GameSettings.UnderTest)
        {
            MainMenuShown = true;
            OpenMainMenu();
        }
    }

    // Every Resources/Conversaciones/*.json adds its exchanges; loaded once per run.
    static void LoadConversations()
    {
        if (Conversations.All.Count > 0) return;
        foreach (var asset in Resources.LoadAll<TextAsset>("Conversaciones"))
        {
            try { Conversations.Add(Conversations.Parse(asset.text)); }
            catch (System.Exception e) { Debug.LogWarning($"Conversations {asset.name} unreadable: {e.Message}"); }
        }
        foreach (var asset in Resources.LoadAll<TextAsset>("Reclutamiento"))
        {
            try { Conversations.AddRecruit(Conversations.Parse(asset.text)); }
            catch (System.Exception e) { Debug.LogWarning($"Recruitment talks {asset.name} unreadable: {e.Message}"); }
        }
    }

    static NarrativeData LoadNarrative()
    {
        var asset = Resources.Load<TextAsset>("Narrativa");
        if (asset == null) { Debug.LogWarning("Narrative data missing (Resources/Narrativa.json): plain mission reports and no traits"); return NarrativeData.Empty; }
        try { return NarrativeData.Parse(asset.text); }
        catch (System.Exception e) { Debug.LogWarning($"Narrative data unreadable, plain mission reports and no traits: {e.Message}"); return NarrativeData.Empty; }
    }

    const float StaggeredArrivalInterval = 0.28f;
    bool staggerArrivals;
    float nextStaggeredArrivalAt;

    void BeginStaggeredArrivals()
    {
        if (ArrivalsOnHold) return;
        staggerArrivals = true;
        nextStaggeredArrivalAt = Time.unscaledTime;
    }

    // Lore: every new adventurer arrives from another world through the summoning circle.
    void SummonUpToCapacity(int maxBatch = int.MaxValue)
    {
        if (ArrivalsOnHold || maxBatch <= 0) return;
        SummonPending(); // viewers waiting in the queue get the new places first
        int spawned = 0;
        while (guild.NpcArrivalDue && spawned < maxBatch)
        {
            bool paced = guild.Adventurers.Count >= Guild.StartPopulation;
            SummonNpc();
            spawned++;
            guild.LastNpcArrivalHours = guild.ElapsedHours;
            if (paced) break; // past the first ones, one at a time: the next comes HoursPerSummon later
        }
        EnsureNpcCooksAndLog();
        EnsureNpcAlchemistsAndLog();
        lastCapacity = guild.Capacity;
    }

    void SummonNpc()
    {
        var used = guild.NamesTaken();
        string starter = System.Array.Find(Names, n => !used.Contains(n));
        Gender gender = starter != null
            ? (NameGen.StartingGender(starter) ?? NameGen.GuessGender(starter))
            : (rng.Next(2) == 0 ? Gender.Male : Gender.Female);
        string name = starter ?? NameGen.Make(rng, gender, used);
        used.Add(name);
        var adventurer = new Adventurer(name) { Gender = gender, Class = DuelRules.SkilledClasses[rng.Next(DuelRules.SkilledClasses.Length)], Traits = guild.RollTraits(rng.Next()) };
        Arrive(adventurer);
        guild.Adventurers.Add(adventurer);
        guild.EnsureNames();
        Say(Spawn(adventurer, onCircle: true), "arrival", 0.5);
        Log($"{adventurer.ShownName} fue invocado desde otro mundo", LogTab.Town, adventurer);
    }

    void EnsureNpcCooksAndLog()
    {
        if (guild == null) return;
        var promoted = new List<Adventurer>();
        if (guild.EnsureNpcCooks(promoted) <= 0) return;
        for (int i = 0; i < promoted.Count; i++)
        {
            var cook = promoted[i];
            Log($"{cook.ShownName} se hace {DisplayText.Gendered(cook, "cocinero", "cocinera")}", LogTab.Town, cook);
        }
    }

    void EnsureNpcAlchemistsAndLog()
    {
        if (guild == null) return;
        var promoted = new List<Adventurer>();
        if (guild.EnsureNpcAlchemists(promoted) <= 0) return;
        for (int i = 0; i < promoted.Count; i++)
        {
            var alc = promoted[i];
            Log($"{alc.ShownName} se hace {DisplayText.Gendered(alc, "alquimista", "alquimista")}", LogTab.Town, alc);
        }
    }

    // "Cobarde, Glotón" in the given format, or nothing for someone without traits.
    string TraitList(Adventurer a, string format = "{0}")
    {
        string names = string.Join(", ", guild.TraitsOf(a).Select(t => t.Name));
        return names == "" ? "" : string.Format(format, names);
    }

    // Only what the player has found out by talking (Guild.LearnAbout).
    string KnownTraitList(Adventurer a) => string.Join(", ", guild.KnownTraitsOf(a).Select(t => t.Name));

    // How to find out what is still unknown of them; null: nothing left.
    string GettingToKnow(Adventurer a) =>
        guild.KnowsAllOf(a) ? null
        : !a.Met ? Loc.T("Estréchale la mano y habla para conocerlo.", "Shake hands and talk to get to know them.").Replace("conocerlo", DisplayText.Gendered(a, "conocerlo", "conocerla"))
        : a.TalkedDay == guild.Day ? Loc.T("Mañana puede contarte algo más.", "They may tell you more tomorrow.")
        : Loc.T("Habla con esta persona para conocerla mejor.", "Talk to them to know them better.");

    // The NPC's root stays 1 m over the floor, where the old capsule's centre was; its figure hangs from it (AdventurerFigure).
    // Moved by transform and with no collider: its floor space is a CrowdMember, which parts it from the Boss and the others.
    AdventurerNpc Spawn(Adventurer adventurer, bool onCircle = false)
    {
        var npc = new GameObject(adventurer.Name);
        if (onCircle)
        {
            Vector2 spot = Random.insideUnitCircle * 1.4f;
            npc.transform.position = Circle + new Vector3(spot.x, 1, spot.y);
        }
        else
        {
            npc.transform.position = GuildHall.RandomReceptionSpot();
        }
        var routine = npc.AddComponent<AdventurerNpc>();
        routine.Init(this, adventurer);
        AttachAvatarIfPlayer(routine);
        return routine;
    }

    // Called at safe moments: after a mission resolves, building, appraising, selling, the Crown's loan or sale, and on quit.
    readonly SaveTimer saveTimer = new SaveTimer();

    // For what the town does on its own or a button pressed many times: written within SaveTimer.Delay, together with whatever
    // else comes meanwhile. What the player does, and anything before leaving the scene, calls Save.
    public void SaveSoon() => saveTimer.Ask(Time.unscaledTimeAsDouble);

    public void Save()
    {
        saveTimer.Written(); // it holds everything asked for so far, and one that fails is not tried again every frame
        if (inventoryHost) { InventoryHostChanged(); return; } // mid-outing: the save made at departure stays (quitting = abandoning)
        if (guild == null || (showCreator || showKingdomMenu) && !GameInPlay) return; // quit before Start or while founding: nothing loaded, nothing to overwrite
        if (showMainMenu && !GameInPlay) return; // quitting from the first main menu: no blank guild in slot 1
        Mission outingMission = Outing.Current?.Mission;
        var data = SaveFormat.Capture(guild, InFlight(outingMission), outingMission != null ? new[] { outingMission } : null);
        data.HallSeed = hallSeed;
        data.BareHall = GuildHall.StartEmpty;
        data.StoredPieces = storedPieces.ConvertAll(p => new PlacementData { Piece = Catalog[p.entry].model.ToString(), Seed = p.seed });
        data.Placements = placed.ConvertAll(p =>
        {
            var c = Catalog[p.entry];
            var t = p.piece.transform;
            return new PlacementData { Type = c.building ?? default, Piece = c.building == null ? c.model.ToString() : null, Seed = p.seed,
                X = t.position.x, Y = t.position.y, Z = t.position.z, Yaw = t.eulerAngles.y };
        });
        WriteSave(data);
    }

    // Every group with a mission still to resolve, but the one the Boss leads.
    List<AwayParty> InFlight(Mission outingMission)
    {
        var inFlight = new List<AwayParty>();
        var byMission = new Dictionary<Mission, AwayParty>();
        foreach (var npc in NpcsThisFrame())
        {
            var m = npc.Mission;
            if (m == null || m == outingMission) continue; // cleared on return, so only missions still out
            if (!byMission.TryGetValue(m, out var entry))
            {
                entry = new AwayParty { Mission = m, RemainingSeconds = npc.RemainingMissionSeconds };
                byMission[m] = entry;
                inFlight.Add(entry);
            }
            else
            {
                entry.RemainingSeconds = System.Math.Min(entry.RemainingSeconds, npc.RemainingMissionSeconds);
            }
            entry.Members.Add(npc.Data);
        }
        // Approved and still gathering on the square: they have the paper already, so a load finds them on their way.
        foreach (var g in gatheringParties)
        {
            var entry = new AwayParty { Mission = g.Mission, RemainingSeconds = AwayDuration(GuildHall.QueueCenter, g.Duration) };
            foreach (var npc in g.Members)
                if (npc && npc.Data != null) entry.Members.Add(npc.Data);
            if (entry.Members.Count >= g.Mission.MinParty) inFlight.Add(entry);
        }
        return inFlight;
    }

    void OnApplicationQuit()
    {
        if (inventoryHost) return;
        Save();
        DisposeTwitchChat();
    }

    // Starts over in place: the scene stays; the guild, its NPCs and its buildings go, and the hall is built anew in another style.
    // holdArrivals: a new Boss is alone until the tutorial lets the others in (ArrivalsOnHold).
    void NewGame(bool holdArrivals = false, KingdomId kingdom = KingdomId.None, string guildName = null, bool startBossTutorial = false,
        bool hardcore = false, Crest crest = null, bool streamer = false, bool adventurer = false)
    {
        MoveToNewGameSlot();
        staggerArrivals = false;
        nextStaggeredArrivalAt = 0f;
        pendingBuildAfterSeat = false;
        AdventurerNpc.ClearGatherings();
        foreach (var npc in NpcsThisFrame())
        {
            npc.gameObject.SetActive(false); // no more Updates this frame
            Destroy(npc.gameObject);
        }
        CancelBuildMove(restoreTransform: false);
        RestoreBuildCursor();
        aimedPlacedIndex = -1;
        foreach (var p in placed) Destroy(p.piece);
        placed.Clear();
        storedPieces.Clear();
        ClearTown();
        guild = new Guild
        {
            Copper = startBossTutorial ? 0 : Guild.StartingCopper,
            BossCopper = Guild.StartingBossCopper,
            Story = narrative,
            Errands = ArenaBootstrap.GetErrandLibrary(),
            Log = activityLog,
            Seed = rng.Next(),
            Kingdom = kingdom,
            Name = Guild.NormalizeName(guildName),
            Hardcore = hardcore,
            StreamerMode = streamer,
            Crest = crest,
        };
        guild.StockNewShop();
        guild.NeedsEvent += OnNeedsEvent;
        guild.OutOn = OutOnContract;
        guild.ClassPending = holdArrivals;
        if (startBossTutorial) guild.StartBossTutorial();
        ResetTutorialState(startBossTutorial);
        ArenaBootstrap.BossKingdom = kingdom;
        ArenaBootstrap.PendingBossExperience = 0;
        ArenaBootstrap.BossGatheringExperience = 0;
        ArenaBootstrap.PendingBossGatheringExperience = 0;
        ArenaBootstrap.BossWoodcuttingExperience = 0;
        ArenaBootstrap.PendingBossWoodcuttingExperience = 0;
        ArenaBootstrap.PendingBossScars.Clear();
        ArenaBootstrap.ClearConsumableHandover();
        // The Boss furnishes the bare hall himself. An adventurer cannot build (B is the Boss's): his guild already has its board and counter.
        GuildHall.StartEmpty = !adventurer;
        BuildHall(rng.Next());
        if (adventurer) PlaceFurnishedCounter(new List<Rect>(hallTaken));
        SpawnPlayerBody(); // the new guild has no character yet: the old body goes
        if (building) Select(selected); // the preview takes the new style
        ClosePartyNote();
        CloseCounterModeImmediate();
        CloseBossMenu();
        ResetBossErrandsAndLettersUiState();
        ResetTavernService();
        PutBack(); // a piece carried to a customer of the guild that is gone
        messengerLetters.Clear();
        currentLetter = null;
        currentLetterLeft = 0f;
        CloseStorageMenu();
        CloseShowcaseMenu();
        CloseHoloImmediate();
        CloseInventoryMenu();
        ClosePanel();
        panels = null; // an auction or a tournament of the game left behind must not go on (and be paid) here
        CloseShopMenu();
        CloseContractsMenu();
        CancelPlayerCooking();
        selectedBossAdventurer = null;
        inspectedNpc = null;
        ClearModerationUiState();
        ClearViewerNotices();
        playerAvatar = null;
        inviteMission = null;
        bossRequest = null;
        counterRequests.Clear();
        counterQueue.Clear();
        gatheringParties.Clear();
        ResetReceptionistState();
        ResetPartyState();
        ResetPlotState();
        bloodMoonWarnedDay = bloodMoonStartedDay = 0;
        nightToldDay = -1;
        lastWeather = null;
        showOuting = false;
        outingMission = null;
        outingPicked.Clear();
        PreparedOuting = null;
        RequestedSceneForTest = null;
        ResetGateState();
        ResetReturnSummaryState();
        showClassMenu = false;
        showKingdomMenu = false;
        pendingBossLook = null;
        Outing.Current = null;
        Outing.PendingReturn = null;
        outingPartyIndices = null;
        pendingSummons.Clear();
        log.Clear();
        logToasts.Clear();
        activityLog.Clear();
        logActorFilter = null;
        reports.Clear();
        bubbles.Clear();
        doorBubbles.Clear();
        milestones.Clear();
        banner = null;
        Log("Partida nueva");
        SummonUpToCapacity();
        CreateReceptionists();
        AdvanceDay(0);
        RefreshTown();
        nextTownCheck = Time.time + TownCheckSeconds;
        skipNextSimFrame = true;
        Save();
    }

    bool AtCounter => GuildHall.HasCounterPlaced && (counterMode || GuildHall.NearCounter(player.transform.position, CounterReach));

    // The shop's end of the counter; null while no counter stands.
    public Transform ShopCounterPiece
    {
        get
        {
            foreach (var (entry, _, piece) in placed)
                if (IsCounter(entry) && piece) return piece.transform.Find(GuildBuilding.ShopEnd);
            return null;
        }
    }

    bool AtShopCounter => NearShopCounter(false);

    // Opening the counter needs the Boss looking at it and closer than the range that keeps him "at the shop" for sales.
    bool AtShopCounterFacing => NearShopCounter(true);

    bool NearShopCounter(bool facing)
    {
        if (!player) return false;
        Vector3 pos = player.transform.position;
        float reach = facing ? ShopCounterOpenReach : ShopCounterReach;
        foreach (var (entry, _, piece) in placed)
            if (IsCounter(entry) && piece && Vector3.Distance(pos, piece.transform.Find(GuildBuilding.ShopEnd).position) <= reach
                && (!facing || (GuildHall.OnShopEnd(pos) && Facing(GuildHall.CounterAcross(pos)))))
                return true;
        return false;
    }

    const float ShopCounterOpenReach = 2f;

    // With no receptionist hired, the guild buys nothing from its adventurers behind the Boss's back (CounterTrade).
    void SyncCounterApproval() => guild.CounterApprovalNeeded = BossRole && !guild.ReceptionistHired;

    void Update()
    {
        if (inventoryHost)
        {
            TickHoloMenu();
            return; // the arena drives it (Tab, Esc)
        }
        if (saveTimer.Due(Time.unscaledTimeAsDouble)) Save();
        if (showMainMenu || showCreator || showKingdomMenu)
        {
            CloseHoloImmediate();
            CancelPlayerCooking();
            var menuKeys = Keyboard.current;
            if (showCreator)
            {
                if (menuKeys != null) HandleCreatorInput(menuKeys);
                else UpdateCreatorPreview();
            }
            else if (showKingdomMenu)
            {
                if (menuKeys != null) HandleKingdomMenuInput(menuKeys);
            }
            else if (menuKeys != null)
            {
                HandleMainMenuInput(menuKeys);
            }
            if (player) prevPlayerPos = player.transform.position;
            return;
        }

        float simDt = Time.deltaTime;
        if (skipNextSimFrame)
        {
            skipNextSimFrame = false;
            simDt = 0f;
        }

        RestoreEyeCamera(); // LateUpdate may have moved it behind the body for third person or toward the holo menu
        TickHoloMenu();
        guild.BossAtShop = BossRole && AtShopCounter;
        SyncCounterApproval();
        AdvanceDay(simDt);
        UpdateParty();
        UpdateGatheringParties();
        TickReceptionist();
        UpdateCounterRequests();
        UpdatePlotRequest();
        UpdateTradeRequest();
        SyncCounterQueuePositions();
        UpdateChat();
        UpdateStreamOverlay();
        ActiveWorldEventForSky = guild.ActiveWorldEvent;
        TickPanels();
        UpdateTavernService(Keyboard.current);
        UpdateStations(Keyboard.current);
        UpdateGuildPet(Keyboard.current);
        TickRumours();
        TickWelcome();
        TickHappiness();
        AdvanceViewerNotice();
        UpdateLight();
        RefreshBoards();
        UpdateTown();
        TickHallDoor();
        TickGate();
        RefreshMailbox();
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;
        TickCounterTransition();
        SyncTalkHold();
        if (hallTookE) { hallTookE = false; prevPlayerPos = player.transform.position; return; }
        if (!showPause)
        {
            // the skip-tutorial confirmation is modal: nothing opens under it
            if ((tutorialSkipConfirm && TutorialDialogueOpen(keyboard))
                || ChatPanelOpen(keyboard) // typing in the simulated chat: no walking, looking or game keys
                || RenameInputOpen(keyboard) // typing a viewer's new name: no walking, looking or game keys
                || ReturnSummaryPanelOpen(keyboard)
                || PanelOpen(keyboard)
                || MapPanelOpen(keyboard)
                || OutingPanelOpen(keyboard)
                || LogPanelOpen(keyboard)
                || PartyNoteOpen(keyboard)
                || PlotNoteOpen(keyboard)
                || TradeNoteOpen(keyboard)
                || ClassMenuOpen(keyboard)
                || BossMenuOpen(keyboard)
                || ShowcaseMenuOpen(keyboard)
                || StorageMenuOpen(keyboard)
                || FaceGestureMenuOpen(keyboard)
                || InventoryMenuOpen(keyboard)
                || ShopMenuOpen(keyboard))
            {
                CancelPlayerCooking();
                prevPlayerPos = player.transform.position;
                return;
            }
            if (ContractsMenuOpen(keyboard, mouse)) { CancelPlayerCooking(); SyncCounterCursor(); prevPlayerPos = player.transform.position; return; }
            if (CounterModeOpen(keyboard, mouse)) { CancelPlayerCooking(); prevPlayerPos = player.transform.position; return; }
            if (TutorialDialogueOpen(keyboard)) { CancelPlayerCooking(); prevPlayerPos = player.transform.position; return; }
        }
        CloseStaleNpcSheet();
        if (PauseMenuOpen(keyboard)) { CancelPlayerCooking(); prevPlayerPos = player.transform.position; return; }
        if (PlayerInviteKeys(keyboard)) { prevPlayerPos = player.transform.position; return; }
        ReceptionKeys(keyboard);
        QuickBarUpdate(keyboard);
        if (keyboard.kKey.wasPressedThisFrame) // to the combat arena; the guild is saved and boots again from it on the way back
        {
            CloseHoloImmediate();
            CancelPlayerCooking();
            CallOffPreparedOuting();
            if (!SavedForSure()) return; // the hall boots from the disk on the way back
            ArenaBootstrap.BossGear = guild.PlayerGear;
            ArenaBootstrap.BossGuild = guild;
            ArenaBootstrap.BossLook = guild.PlayerLook;
            ArenaBootstrap.BossStats = guild.PlayerStats;
            ArenaBootstrap.BossClass = guild.PlayerClass;
            ArenaBootstrap.BossSkillPicks = guild.ClassPending ? null : guild.PlayerSkillPicks.ToArray();
            ArenaBootstrap.BossPassives = guild.PlayerPassives.Ranks();
            ArenaBootstrap.BossKingdom = guild.Kingdom;
            ArenaBootstrap.BossPlateName = AdventurerMode ? guild.PlayerAdventurer.ShownName : null;
            ArenaBootstrap.BossGatheringExperience = guild.ActivePlayerJobExperience(GatherJob.Miner);
            ArenaBootstrap.BossWoodcuttingExperience = guild.ActivePlayerJobExperience(GatherJob.Woodcutter);
            SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot, "Arena", "Preparando la arena…");
            return;
        }

        SyncSheetCursor();
        if (!buildCursorFreed && !sheetCursorFreed)
        {
            Vector2 turn = mouse.delta.ReadValue() * (Sensitivity * GameSettings.MouseSensitivity);
            pitch = Mathf.Clamp(pitch - turn.y, -HeadLookTuning.LookUpMax, HeadLookTuning.LookDownMax);
            cam.localEulerAngles = new Vector3(pitch, 0, 0);
            player.transform.Rotate(0, turn.x, 0);
        }
        if (TickSeat(keyboard))
        {
            PlayerViewKeys(keyboard);
            PanelKeys(keyboard); // the Office opens these panels from the chair: the key they show has to close them there too
            if (playerCooking) UpdateCampfire(keyboard);
            prevPlayerPos = player.transform.position;
            return;
        }

        float x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
        float z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
        if (!building && keyboard.zKey.wasPressedThisFrame) walkToggled = !walkToggled;
        BossGait = keyboard.leftShiftKey.isPressed ? Gait.Run : walkToggled ? Gait.Walk : Gait.Trot;
        if (QuickItemInUse) BossGait = Gait.Walk; // eating or drinking: at a walk
        // shortcut: the guild has no stat sheet for the Boss yet, so the standard trot is the base speed and the run counts the body only.
        float speed = GaitRules.Speed(BossGait, GaitTuning.StandardSpeed, CombatRules.RunFactor(CombatTuning.PlayerBodyKg));
        if (playerFigure) playerFigure.Pace = BossGait;
        player.SimpleMove(player.transform.TransformDirection(new Vector3(x, 0, z).normalized) * speed);
        var moved = player.velocity;
        viewBob.Tick(new Vector2(moved.x, moved.z).magnitude, player.isGrounded, simDt, ViewBob.StrideFor(BossGait));
        cam.localPosition = EyeLocal + viewBob.Offset;
        UpdateGate(keyboard);
        UpdateHallDoor(keyboard);
        UpdateHouseDoors(keyboard);
        UpdateWell(keyboard);
        UpdateSummoningCircle(keyboard);
        UpdateCampfire(keyboard);
        prevPlayerPos = player.transform.position;

        if (HandshakeKey(keyboard) || HandleNpcSheetModerationKeys(keyboard))
        {
            UpdateDisplayStand();
            UpdateNpcSheet(keyboard);
            return;
        }

        UpdateDisplayStand();
        PlayerViewKeys(keyboard);
        if (keyboard.rKey.wasPressedThisFrame && !building) TryInviteLookedAt();
        if (keyboard.tKey.wasPressedThisFrame && !building) TryTalkLookedAt();
        PanelKeys(keyboard);
        if (keyboard.bKey.wasPressedThisFrame && BossRole) SetBuildMode(!building);
        if (building) Build(keyboard, mouse);
        if (AtCounter && BossRole) Serve(keyboard); // also in build mode: its keys (1-4, R, click, B) do not overlap E/Q/C
        UpdateNpcSheet(keyboard);
    }

    // Nearest visible adventurer within SheetReach and SheetAngle of the camera look; no raycast needed.
    AdventurerNpc LookedAtNpc()
    {
        if (!player || !cam) return null;
        AdventurerNpc best = null;
        float bestDist = SheetReach;
        Vector3 bossPos = player.transform.position;
        Vector3 camPos = cam.position;
        Vector3 look = cam.forward;
        foreach (var npc in NpcsThisFrame())
        {
            if (!npc || !npc.Visible || npc.Data == null || npc.PlayerAvatar) continue;
            float dist = Vector3.Distance(bossPos, npc.transform.position);
            if (dist > bestDist) continue;
            Vector3 toNpc = npc.transform.position + Vector3.up * 0.4f - camPos;
            if (toNpc.sqrMagnitude < 0.0001f || Vector3.Angle(look, toNpc) <= SheetAngle)
            {
                bestDist = dist;
                best = npc;
            }
        }
        return best;
    }

    // An open adventurer card (or the plaque, F8) frees the mouse for its buttons and holds the camera still; walking still works (and walking
    // away closes it). Re-checked every frame because a menu opened over the card locks the cursor again when it closes.
    bool sheetCursorFreed;

    void SyncSheetCursor()
    {
        bool want = inspectedNpc != null || showAdventurerCard;
        if (want && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!want && sheetCursorFreed && !buildCursorFreed)
            Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
        sheetCursorFreed = want;
    }

    AdventurerNpc heldForTalk;

    // Runs every frame, menus open or not, so an NPC is never left frozen after its card closes.
    void SyncTalkHold()
    {
        if (heldForTalk != inspectedNpc)
        {
            if (heldForTalk) heldForTalk.BossTalkFace = null;
            heldForTalk = inspectedNpc;
        }
        if (heldForTalk && player) heldForTalk.BossTalkFace = player.transform.position;
    }

    void CloseStaleNpcSheet()
    {
        if (inspectedNpc == null) { inspectedNpc = null; return; }
        if (!inspectedNpc.Visible || Vector3.Distance(player.transform.position, inspectedNpc.transform.position) > SheetReach + SheetCloseExtra)
        {
            inspectedNpc = null;
            if (!showBossMenu) ClearModerationUiState();
        }
    }

    void UpdateNpcSheet(Keyboard keyboard)
    {
        if (!keyboard.eKey.wasPressedThisFrame) return;
        // Only what the prompt offers E for: with the back to the fire or the counter it says "Ver estado", and that is what E does.
        if (NearGate() || (BossRole && AtCounterFacing) || AtBossChair || AtMailbox || AtStorage || AtShopCounterFacing || AtMissionBoard || AtWell || AtSummoningCircle || AtCampfireFacing || AtAlchemyFacing || NearbyShop() != null || NearbyOpenHouseDoor(out _) != null) return;
        if (inspectedNpc != null)
        {
            inspectedNpc = null;
            ClearModerationUiState();
            return;
        }
        if (!building)
        {
            inspectedNpc = LookedAtNpc();
            ClearModerationUiState();
            HearRealName(inspectedNpc);
        }
    }

    void StartRenameViewer(Adventurer a)
    {
        if (a == null || !BossRole || !Guild.IsChatViewer(a)) return;
        renamingAdventurer = a;
        renameInput = a.Name ?? "";
        renameError = null;
        focusRename = true;
        confirmRemoveAdventurer = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseRenameInput()
    {
        bool wasOpen = renamingAdventurer != null;
        renamingAdventurer = null;
        renameInput = "";
        renameError = null;
        focusRename = false;
        if (wasOpen && !showBossMenu && !showPause && !chatOpen && !showLog && !showPartyNote && !showPlotNote && !showTradeNote && !counterMode && !ReturnSummaryOpen && !MapOpen && !showOuting && OpenedPanel == Panel.None)
            Cursor.lockState = CursorLockMode.Locked;
    }

    void ClearModerationUiState()
    {
        CloseRenameInput();
        confirmRemoveAdventurer = null;
    }

    bool RenameInputOpen(Keyboard keyboard)
    {
        if (renamingAdventurer == null) return false;
        if (guild == null || !guild.Adventurers.Contains(renamingAdventurer))
        {
            CloseRenameInput();
            return false;
        }
        if (keyboard.escapeKey.wasPressedThisFrame)
            CloseRenameInput();
        return true;
    }

    bool HandleNpcSheetModerationKeys(Keyboard keyboard)
    {
        if (inspectedNpc == null || !BossRole || !Guild.IsChatViewer(inspectedNpc.Data)) return false;
        if (keyboard.nKey.wasPressedThisFrame)
        {
            StartRenameViewer(inspectedNpc.Data);
            return true;
        }
        if (keyboard.xKey.wasPressedThisFrame)
        {
            if (confirmRemoveAdventurer == inspectedNpc.Data)
            {
                var toRemove = inspectedNpc.Data;
                confirmRemoveAdventurer = null;
                RemoveViewerFromGuild(toRemove);
            }
            else
            {
                confirmRemoveAdventurer = inspectedNpc.Data;
            }
            return true;
        }
        return false;
    }

    void SellResourcesToCrown()
    {
        if (guild.SaleValue <= 0) return;
        int debtBefore = guild.Debt, units = guild.StockUnits;
        var rankBefore = guild.Rank;
        int collected = guild.SellResources();
        Log($"La Corona compró {SpanishText.Count(units - guild.StockUnits, "recurso", "recursos")} y pagó {Currency.Format(collected)}" + Withholding(debtBefore), LogTab.Sales);
        if (guild.TakeOrderFilled() != null) Log(OrderFilledLine);
        if (guild.Rank > rankBefore) Promote();
        Save();
    }

    // The action window for a fixed spot shows only while the Boss looks roughly toward it, not merely stands near it.
    bool Facing(Vector3 spot)
    {
        if (!cam) return true;
        Vector3 to = spot - player.transform.position, look = cam.forward;
        to.y = look.y = 0f;
        return to.sqrMagnitude < 0.01f || Vector3.Angle(look, to) <= ActionFacingAngle;
    }

    const float ActionFacingAngle = 60f;

    void RequestLoanFromCrown()
    {
        if (guild.TakeLoan()) { Log($"La Corona prestó {Currency.Format(guild.Loan)}; se deben {Currency.Format(guild.Debt)}"); Save(); }
        else Log($"La Corona no presta otra vez hasta saldar la deuda ({Currency.Format(guild.Debt)})");
    }

    void Serve(Keyboard keyboard)
    {
        // The stock, at today's prices (the I panel shows them), except what is kept for the display cases.
        if (keyboard.cKey.wasPressedThisFrame && guild.SaleValue > 0) SellResourcesToCrown();

        var missionReq = BossMissionRequest;
        if (missionReq != null)
        {
            if (keyboard.qKey.wasPressedThisFrame && !HudKit.Settling) DisbandParty(missionReq, "rechazado por el Jefe", refused: true, rejected: true);
            return;
        }
        var plotReq = ActivePlotRequest;
        if (plotReq != null)
        {
            if (keyboard.qKey.wasPressedThisFrame && !HudKit.Settling) CancelPlotRequest(plotReq);
        }
    }

    static bool CanApproveRequest(CounterRequest req) =>
        req != null && req.Mission != null && req.Party.Count > 0 && req.Party.Count >= req.Mission.MinParty;

    // By the Boss (from the parchment note) or by the receptionist (her line is logged before).
    void Approve(CounterRequest req, bool byBoss)
    {
        if (!CanApproveRequest(req)) return;
        if (req.Party.Exists(n => n && n.PlayerAvatar)) { PreparePlayerOuting(req); return; }
        bool wasPrimary = req == BossMissionRequest;
        var mission = req.Mission;
        var departing = new List<AdventurerNpc>(req.Party);
        float duration = req.Duration;
        if (byBoss) StampPaperOf(departing, mission);
        GuildSfx.PlayWaxStamp();
        counterRequests.Remove(req);
        if (bossRequest == req) bossRequest = null;
        RefreshCounterPatienceCaps();
        if (wasPrimary && BossMissionRequest == null) ClosePartyNote();
        SyncActivePartySquareCenter();
        SyncCounterQueuePositions();

        bool asParty = mission.IsDungeon || departing.Count > 1 || mission.MinParty > 1;
        if (asParty)
        {
            if (byBoss) Log($"Aprobado: grupo de {departing.Count} a {mission.Name}");
            if (departing.Count > 1)
            {
                // The members are about town: the group gathers on the square first (the paper stays reserved meanwhile).
                var g = new GatheringParty
                {
                    Mission = mission, Duration = duration, ByBoss = byBoss, Since = Time.time,
                    SquareCenter = req.SquareCenter != Vector3.zero ? req.SquareCenter : AdventurerNpc.PickPartySquareSpot(),
                    SquareBaseAngle = req.SquareBaseAngle,
                };
                g.Members.AddRange(departing);
                departing[0].DressThenWaitAtSquare(g.SquareCenter, g.SquareBaseAngle);
                g.ChangeSeconds = departing[0].ChangeSeconds;
                g.Called.Add(departing[0]);
                gatheringParties.Add(g);
                return;
            }
            LeaveAsParty(departing, mission, duration, byBoss);
        }
        else
        {
            StartApprovedMission(departing, mission);
            float awayWait = AwayDuration(GuildHall.QueueCenter, duration);
            foreach (var npc in departing)
            {
                npc.Depart(mission, awayWait);
                TellViewer(npc.Data, $"{(byBoss ? "el Jefe" : "la recepcionista")} aprobó el encargo: sale a «{mission.Name}»");
                Log($"{(byBoss ? "Aprobado: " : "")}{npc.Data.ShownName} sale a «{mission.Name}» (rango {mission.Rank})", actor: npc.Data);
            }
        }
    }

    void StartApprovedMission(List<AdventurerNpc> departing, Mission mission)
    {
        if (guild.IsBloodMoon) guild.EmpowerForBloodMoon(mission);
        guild.Authorize(departing[0].Data, mission); // all passed CanAccept when joining; this takes it off the board and out of Reserved
        guild.ReleaseReserved(mission);
        RefreshBoards();
        foreach (var npc in departing)
            if (npc && npc.Data != null && !npc.IsViewer) Guild.NoteApproved(npc.Data);
    }

    void LeaveAsParty(List<AdventurerNpc> departing, Mission mission, float duration, bool byBoss)
    {
        StartApprovedMission(departing, mission);
        float awayWait = AwayDuration(GuildHall.QueueCenter, duration);
        foreach (var npc in departing)
        {
            npc.Depart(mission, awayWait, departing);
            TellViewer(npc.Data, $"{(byBoss ? "el Jefe" : "la recepcionista")} aprobó el grupo: salen a «{mission.Name}»");
        }
    }

    const float QueueSpotOverlapTolerance = 0.45f;
    const float QueueSpotClampEpsilon = 0.05f;
    readonly List<Vector3> queueOccupiedScratch = new List<Vector3>();
    readonly int[] queueDepthByWindowScratch = new int[MaxReceptionistSlots];

    static bool QueueSpotsOverlap(Vector3 a, Vector3 b) =>
        Mathf.Abs(a.x - b.x) < QueueSpotOverlapTolerance && Mathf.Abs(a.z - b.z) < QueueSpotOverlapTolerance;

    // The first place of a queue, from `depth` back, that nobody has taken and nothing covers.
    Vector3 ClaimQueueSpot(float lane, int depth, List<Vector3> occupied)
    {
        Vector3 spot = GuildHall.QueueLineSpot(lane, depth);
        while (QueuePlaceCovered(lane, depth) || occupied.Exists(o => QueueSpotsOverlap(o, spot)))
        {
            Vector3 stepped = GuildHall.QueueLineSpot(lane, ++depth);
            if ((stepped - spot).sqrMagnitude < QueueSpotClampEpsilon * QueueSpotClampEpsilon) break;
            spot = stepped;
        }
        occupied.Add(spot);
        return spot;
    }

    int ShortestWindowLine(int activeWindows)
    {
        int best = 0;
        int bestCount = queueDepthByWindowScratch[0];
        for (int w = 1; w < activeWindows; w++)
        {
            if (queueDepthByWindowScratch[w] < bestCount)
            {
                bestCount = queueDepthByWindowScratch[w];
                best = w;
            }
        }
        return best;
    }

    void AssignQueueLineSpot(AdventurerNpc leader, ref int assignedWindow, int activeWindows, ref int bossDepth, bool forceBoss)
    {
        if (forceBoss || activeWindows == 0)
        {
            assignedWindow = -1;
            leader.SetCounterSpot(ClaimQueueSpot(GuildHall.BossLane, bossDepth++, queueOccupiedScratch));
            return;
        }
        int w = assignedWindow >= 0 && assignedWindow < activeWindows
            ? assignedWindow
            : ShortestWindowLine(activeWindows);
        assignedWindow = w;
        leader.SetCounterSpot(ClaimQueueSpot(GuildHall.CounterLane(GuildHall.CounterLevel, w), queueDepthByWindowScratch[w]++, queueOccupiedScratch));
    }

    // Assigns single-file queue positions in front of each active receptionist window (or the Boss spot when none is hired).
    void SyncCounterQueuePositions()
    {
        int activeWindows = Mathf.Min(ActiveWindowCount(), MaxReceptionistSlots);
        queueOccupiedScratch.Clear();
        for (int w = 0; w < MaxReceptionistSlots; w++)
            queueDepthByWindowScratch[w] = 0;
        int bossDepth = 0;

        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (!IsMissionRequest(r) && r.Party.Count > 0 && r.Party[0])
                queueOccupiedScratch.Add(r.Party[0].CounterDestination);
        }

        CounterRequest attended = (CounterModeActive || showPartyNote)
            ? BossMissionRequest
            : (activeWindows == 0 ? PickBossMissionRequest() : null);

        if (attended != null && attended.Party.Count > 0 && attended.Party[0])
            AssignQueueLineSpot(attended.Party[0], ref attended.QueueWindow, activeWindows, ref bossDepth, forceBoss: true);

        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (!IsMissionRequest(r) || r == attended || r.Party.Count == 0 || !r.Party[0]) continue;
            if (r.State != CounterRequestState.Processing) continue;
            if (activeWindows > 0 && r.WindowIndex >= 0 && r.WindowIndex < activeWindows)
            {
                r.QueueWindow = r.WindowIndex;
                AssignQueueLineSpot(r.Party[0], ref r.QueueWindow, activeWindows, ref bossDepth, forceBoss: false);
            }
        }

        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (!IsMissionRequest(r) || r == attended || r.Party.Count == 0 || !r.Party[0]) continue;
            if (r.State is CounterRequestState.Processing or CounterRequestState.WaitingToRecruit) continue;
            AssignQueueLineSpot(r.Party[0], ref r.QueueWindow, activeWindows, ref bossDepth, forceBoss: r.State == CounterRequestState.HeldForBoss);
        }

        if (party.Count > 0 && party[0] && (partyStage == PartyFormStage.WalkingToCounter || partyStage == PartyFormStage.AtCounter))
            AssignQueueLineSpot(party[0], ref partyQueueWindow, activeWindows, ref bossDepth, forceBoss: false);
    }

    public Vector3 NextCounterQueueSpot(AdventurerNpc forNpc)
    {
        int activeWindows = Mathf.Min(ActiveWindowCount(), MaxReceptionistSlots);
        SyncCounterQueuePositions();

        int bossDepth = 0;
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (IsMissionRequest(r) && r.QueueWindow < 0 && r.Party.Count > 0 && r.State != CounterRequestState.WaitingToRecruit)
                bossDepth++;
        }
        if (activeWindows == 0 && party.Count > 0 && (partyStage == PartyFormStage.WalkingToCounter || partyStage == PartyFormStage.AtCounter))
            bossDepth++;

        foreach (var other in NpcsThisFrame())
        {
            if (!other || other == forNpc || other.Current != AdventurerNpc.State.ToCounter) continue;
            queueOccupiedScratch.Add(other.CounterDestination);
            float along = GuildHall.CounterLocal(other.CounterDestination).x;
            if (activeWindows == 0)
            {
                if (Mathf.Abs(along - GuildHall.BossLane) < QueueSpotOverlapTolerance) bossDepth++;
            }
            else
            {
                for (int w = 0; w < activeWindows; w++)
                {
                    if (Mathf.Abs(along - GuildHall.CounterLane(GuildHall.CounterLevel, w)) < QueueSpotOverlapTolerance)
                    {
                        queueDepthByWindowScratch[w]++;
                        break;
                    }
                }
            }
        }

        if (activeWindows == 0)
            return ClaimQueueSpot(GuildHall.BossLane, bossDepth, queueOccupiedScratch);

        int bestW = ShortestWindowLine(activeWindows);
        return ClaimQueueSpot(GuildHall.CounterLane(GuildHall.CounterLevel, bestW), queueDepthByWindowScratch[bestW], queueOccupiedScratch);
    }

    const float BoardStandDistance = 1.0f;         // metres in front of the mission board wall
    const float BoardRowStep = 0.75f;              // extra depth when the front row along the board is full
    const float BoardEdgeMargin = 0.35f;           // inset from each end of the board width
    const float BoardSpotSpacing = 0.65f;          // lateral spacing between NPCs reading the board
    const float BoardSpotOverlapTolerance = 0.50f; // minimum flat distance between assigned board spots
    const int BoardMaxRows = 3;

    // A mission is still alive if personal, held in Reserved, or still open on Board.
    bool IsMissionActive(Mission mission) =>
        guild != null && mission != null && (mission.Personal || guild.Reserved.Contains(mission) || guild.Board.Contains(mission));

    // Time-of-day openness independent of reservation (Available is false while a paper is Reserved).
    bool IsMissionTimeOpen(Mission mission) =>
        guild != null && mission != null && (!mission.Night || guild.IsNight);

    void ReserveMission(Mission mission)
    {
        if (guild == null || mission == null) return;
        if (guild.Reserve(mission))
            RefreshBoards();
    }

    void ReturnMissionToBoard(Mission mission)
    {
        if (guild == null || mission == null) return;
        if (guild.ReturnToBoard(mission))
            RefreshBoards();
    }

    public Vector3 NextBoardSpot(AdventurerNpc forNpc)
    {
        Vector3 boardPos = GuildHall.MissionBoardSpot;
        Vector3 boardForward = Quaternion.Euler(0f, GuildHall.MissionBoardYaw, 0f) * Vector3.back;
        Vector3 boardRight = Quaternion.Euler(0f, GuildHall.MissionBoardYaw, 0f) * Vector3.right;
        float halfSpan = Mathf.Max(0f, GuildHall.MissionBoardWidth * 0.5f - BoardEdgeMargin);
        int maxSteps = Mathf.FloorToInt(halfSpan / BoardSpotSpacing);

        queueOccupiedScratch.Clear();
        foreach (var other in NpcsThisFrame())
        {
            if (!other || other == forNpc || other.Current != AdventurerNpc.State.ToBoard) continue;
            queueOccupiedScratch.Add(other.CounterDestination);
        }

        Vector3 fallback = GuildHall.ClampReceptionSpot(new Vector3(boardPos.x, 1f, boardPos.z) + boardForward * BoardStandDistance);
        float minDistSq = BoardSpotOverlapTolerance * BoardSpotOverlapTolerance;
        for (int row = 0; row < BoardMaxRows; row++)
        {
            float depth = BoardStandDistance + row * BoardRowStep;
            for (int step = 0; step <= maxSteps; step++)
            {
                for (int dir = 0; dir < (step == 0 ? 1 : 2); dir++)
                {
                    float lateral = step == 0 ? 0f : (dir == 0 ? -step : step) * BoardSpotSpacing;
                    Vector3 raw = new Vector3(boardPos.x, 1f, boardPos.z) + boardForward * depth + boardRight * lateral;
                    Vector3 candidate = GuildHall.ClampReceptionSpot(raw);
                    bool blocked = false;
                    for (int i = 0; i < queueOccupiedScratch.Count; i++)
                    {
                        float dx = queueOccupiedScratch[i].x - candidate.x;
                        float dz = queueOccupiedScratch[i].z - candidate.z;
                        if (dx * dx + dz * dz < minDistSq) { blocked = true; break; }
                    }
                    if (!blocked) return candidate;
                }
            }
        }
        return fallback;
    }

    CounterRequest EnqueueCounterRequest(CounterRequestKind kind, Mission mission, IReadOnlyList<AdventurerNpc> members,
        Vector3 squareCenter = default, float squareBaseAngle = 0f, int queueWindow = -1)
    {
        var req = new CounterRequest
        {
            Kind = kind,
            State = CounterRequestState.Queued,
            Mission = mission,
            QueueWindow = queueWindow,
            PatienceCap = 0f,
            SquareCenter = squareCenter,
            SquareBaseAngle = squareBaseAngle,
        };
        req.Party.AddRange(members);
        req.Estimate = guild.EstimateDifficulty(req.Mission, guild.Precision, rng);
        SetOdds(req);
        req.Duration = (float)(Guild.MissionHours(req.Mission, rng) * Guild.HourSeconds);

        counterRequests.Add(req);
        RefreshCounterPatienceCaps();
        return req;
    }

    // The real odds of who is in the group now (the same number the roll will use); the appraisal only blurs what is shown.
    void SetOdds(CounterRequest req)
    {
        var data = req.Party.ConvertAll(n => n.Data);
        var raw = guild.RealRisk(data, req.Mission);
        double precision = guild.Precision;
        // One appraisal error on the success; falling and dying follow it, so dying never shows above falling.
        double success = Guild.Appraise(raw.success, precision, rng);
        req.Power = MissionPower.Party(data, req.Mission);
        req.ShownThreat = MissionPower.ThreatFor(req.Power, success);
        double failScale = raw.success < 1 ? (1 - success) / (1 - raw.success) : 1;
        req.Risk = (success, System.Math.Min(1, raw.fall * failScale), System.Math.Min(1, raw.death * failScale));
    }

    void RefreshCounterPatienceCaps()
    {
        if (guild == null) return;
        int maxWindows = MaxWindowCount();
        double serviceSeconds = Guild.ExpectedCounterServiceSeconds(guild.Receptionists, maxWindows);
        int queuedAhead = 0;
        int heldAhead = 0;
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (!IsMissionRequest(r)) continue;
            if (r.State == CounterRequestState.Queued)
            {
                float cap = (float)Guild.QueuePatienceCap(queuedAhead, serviceSeconds);
                r.PatienceCap = Mathf.Max(r.PatienceCap, cap);
                queuedAhead++;
            }
            else if (r.State == CounterRequestState.HeldForBoss)
            {
                float cap = (float)Guild.QueuePatienceCap(heldAhead, Guild.CounterPatienceSeconds);
                r.PatienceCap = Mathf.Max(r.PatienceCap, cap);
                heldAhead++;
            }
        }
    }

    bool CanServeRequest(CounterRequest req)
    {
        if (req == null || !IsMissionRequest(req)) return AtCounter;
        if (req.State == CounterRequestState.Processing) return true;
        if (req.State == CounterRequestState.HeldForBoss) return AtCounter;
        return ActiveWindowCount() > 0 || AtCounter;
    }

    void CloseParty()
    {
        if (party.Count == 0 || partyMission == null) return;
        var kind = (partyMission.IsDungeon || party.Count > 1 || partyMission.MinParty > 1)
            ? CounterRequestKind.Party
            : CounterRequestKind.SoloJob;
        var req = EnqueueCounterRequest(kind, partyMission, party, partySquareCenter, partySquareBaseAngle, partyQueueWindow);
        req.LedByPlayer = partyLedByPlayer;
        ResetPartyState(returnMission: false);
        SyncCounterQueuePositions();
        Log($"Grupo de {req.Party.Count} pide permiso para {req.Mission.Name}");
    }

    void ShowRequestBubble(CounterRequest req)
    {
        if (req == null) return;
        if (req.Party.Count > 0 && req.Mission != null)
            ShowBubble(req.Party[0], req.Resisted ? ResistBubbleLine : $"Quiero registrarme para «{req.Mission.Name}»");
        req.NextBubbleAt = Time.time + RequestBubbleEvery;
    }

    // Any non-ascension mission below MaxParty (dungeon, job, gathering or personal trip) can be sent to look for one more.
    bool IsDungeonGroupRequest(CounterRequest req) =>
        req != null && (req.Kind == CounterRequestKind.Party || req.Kind == CounterRequestKind.SoloJob)
        && req.Party.Count > 0 && req.Party.Count < Mission.MaxParty
        && req.Mission != null && !req.Mission.IsAscension;

    // While another party recruits (only one recruiter walks the hall at a time) the request is queued, not refused.
    bool CanWaitForOneMore(CounterRequest req) => IsDungeonGroupRequest(req);

    float PatienceLeft(CounterRequest req)
    {
        if (req == null) return 0f;
        if (!IsMissionRequest(req)) return Mathf.Max(0f, req.PatienceCap - req.QueueWait);
        return CanServeRequest(req)
            ? Mathf.Max(0f, req.PatienceCap - req.QueueWait)
            : Mathf.Max(0f, AwayPatience - req.AwayWait);
    }

    void OpenPartyNote()
    {
        if (BossMissionRequest == null) return;
        showPartyNote = true;
        SyncBossClaim();
        showReports = showWall = showTown = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ClosePartyNote()
    {
        if (!showPartyNote) return;
        showPartyNote = false;
        if (!CounterModeActive) bossRequest = null;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    bool PartyNoteOpen(Keyboard keyboard)
    {
        if (!showPartyNote) return false;
        var req = BossMissionRequest;
        if (req == null) { ClosePartyNote(); return false; }
        if (keyboard.escapeKey.wasPressedThisFrame) { ClosePartyNote(); return true; }
        if (keyboard.eKey.wasPressedThisFrame) { if (CanApproveRequest(req)) { ClosePartyNote(); Approve(req, true); } return true; }
        if (keyboard.rKey.wasPressedThisFrame && CanWaitForOneMore(req)) { WaitForOneMore(req); return true; }
        if (keyboard.qKey.wasPressedThisFrame) { ClosePartyNote(); DisbandParty(req, "rechazado por el Jefe", refused: true, rejected: true); return true; }
        return true;
    }

    static bool IsSoloDungeonNpcRequest(CounterRequest req) =>
        req != null
        && (req.Kind == CounterRequestKind.SoloJob || req.Kind == CounterRequestKind.Party)
        && req.Mission != null && req.Mission.IsDungeon && !req.Mission.IsAscension
        && req.Party.Count == 1
        && req.Party[0] != null && req.Party[0].Data != null && !req.Party[0].IsViewer;

    void WaitForOneMore(CounterRequest req)
    {
        if (!CanWaitForOneMore(req)) return;
        if (IsSoloDungeonNpcRequest(req))
        {
            var leader = req.Party[0];
            if (!req.Resisted)
            {
                bool resists = ResistCompanyOverride ?? Guild.RollResistsCompany(leader.Data, req.Mission, rng);
                if (resists)
                {
                    req.Resisted = true;
                    ShowBubble(leader, ResistBubbleLine);
                    req.NextBubbleAt = Time.time + RequestBubbleEvery;
                    Log($"{leader.Data.ShownName} se resiste: quiere ir solo", actor: leader.Data);
                    return;
                }
            }
            else
            {
                bool obeyed = ObeyDemandOverride ?? Guild.RollObeysDemand(leader.Data, rng);
                Guild.ApplyDemand(leader.Data, obeyed);
                if (obeyed)
                {
                    req.Resisted = false;
                    Log($"{leader.Data.ShownName} acepta ir acompañado", actor: leader.Data);
                }
                else
                {
                    DisbandParty(req, "se enojó con el Jefe", refused: false, rejected: false, angry: true);
                    return;
                }
            }
        }
        if (party.Count > 0)
        {
            bool wasAttended = req == BossMissionRequest;
            req.State = CounterRequestState.WaitingToRecruit;
            req.HeldReason = null;
            if (bossRequest == req) bossRequest = null;
            RefreshCounterPatienceCaps();
            if (wasAttended && BossMissionRequest == null) ClosePartyNote();
            // The leader waits on the square, not in the counter line: the line is for those the Boss can serve now.
            // The members go on with their day meanwhile.
            if (req.SquareCenter == Vector3.zero)
            {
                req.SquareCenter = AdventurerNpc.PickPartySquareSpot();
                req.SquareBaseAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            }
            if (req.Party[0]) req.Party[0].WaitAtSquare(req.SquareCenter, req.SquareBaseAngle);
            SyncCounterQueuePositions();
            ShowBubble(req.Party[0], "Esperamos turno para buscar a uno más");
            Log($"{req.Party[0].Data.ShownName} espera a que el otro grupo termine de reclutar para buscar a uno más", actor: req.Party[0].Data);
            return;
        }
        BeginOneMoreRecruiting(req);
    }

    void BeginOneMoreRecruiting(CounterRequest req)
    {
        bool wasPrimary = req == BossMissionRequest;
        counterRequests.Remove(req);
        if (bossRequest == req) bossRequest = null;
        RefreshCounterPatienceCaps();
        if (wasPrimary && BossMissionRequest == null) ClosePartyNote();

        // Back to recruiting for exactly one more: the leader goes looking (anyone choosing this mission at the counter can
        // join too), the rest go on with their day, and the leader comes back to ask for the same mission. If nobody joins within
        // RecruitMaxSeconds they come back as they were (or give up if below MinParty).
        party.Clear();
        party.AddRange(req.Party);
        partyMission = req.Mission;
        partySquareCenter = req.SquareCenter != Vector3.zero ? req.SquareCenter : AdventurerNpc.PickPartySquareSpot();
        partySquareBaseAngle = req.SquareBaseAngle;
        partySizeBeforeOneMore = party.Count;
        partyStage = PartyFormStage.Recruiting;
        partyTarget = party.Count + 1;
        partyRequiresFull = true; // no early return after FormingTime: the Boss asked for one more
        partySince = Time.time;
        nextRecruitAskTime = recruitReplyAt = recruitChaseDeadline = 0f;
        pendingRecruit = chasingRecruit = null;
        recruitAsked.Clear(); // who was busy before may be free now
        SyncActivePartySquareCenter();
        SyncCounterQueuePositions();
        party[0].ApproachForRecruit(null);
        ShowBubble(party[0], "Voy a buscar a uno más");
    }

    void DisbandFormingParty(string reason)
    {
        if (party.Count == 0) { ResetPartyState(); return; }
        if (party.Exists(n => n && n.PlayerAvatar)) ShowFloatingNote($"El grupo se disolvió: {reason}");
        foreach (var npc in party)
        {
            if (!npc) continue;
            npc.Rest();
            TellViewer(npc.Data, $"el grupo se disolvió: {reason}");
        }
        ResetPartyState();
        Log($"Grupo disuelto: {reason}");
    }

    // refused: the Boss turned the request down or ignored it at the counter, which the Crown notes (reputation).
    // rejected: turned down with Q, which some traits take badly (they sulk: a longer rest before the counter again).
    // angry: solo dungeon NPC disobeyed a company demand and walked off in anger (sets AngryUntil rest, no Crown penalty).
    void DisbandParty(CounterRequest req, string reason, bool refused = false, bool rejected = false, bool angry = false)
    {
        if (req == null) return;
        bool wasPrimary = req == BossMissionRequest;
        var members = new List<AdventurerNpc>(req.Party);
        var refusedMission = req.Mission;
        counterRequests.Remove(req);
        if (bossRequest == req) bossRequest = null;
        ReturnMissionToBoard(refusedMission);
        RefreshCounterPatienceCaps();
        if (wasPrimary && BossMissionRequest == null) ClosePartyNote();
        SyncActivePartySquareCenter();
        SyncCounterQueuePositions();

        bool spoke = false;
        foreach (var npc in members)
        {
            if (!npc) continue;
            npc.Rest();
            if (angry)
            {
                npc.MarkAngryRest();
                ShowBubble(npc, AngryBubbleLine);
            }
            else if (rejected)
            {
                npc.RestBoost = (float)guild.RejectedRestFactor(npc.Data);
                spoke |= !spoke && Say(npc, "rejected");
            }
            TellViewer(npc.Data, rejected && members.Count == 1 && refusedMission != null
                ? $"el Jefe dijo que no a «{refusedMission.Name}»: busca grupo con !grupo"
                : members.Count == 1 ? $"tu pedido se canceló: {reason.Replace("los ignoró", "te ignoró")}" // nobody else was in it
                : $"el grupo se disolvió: {reason}");
        }
        var refusedParty = refused ? members.FindAll(n => n && n.Data != null).ConvertAll(n => n.Data) : null;
        if (refused && refusedParty.Count > 0 && refusedMission != null) guild.PartyRefused(refusedParty, refusedMission, byBoss: rejected);
        if (angry && members.Count > 0 && members[0] && members[0].Data != null)
            Log($"{members[0].Data.ShownName} se enoja con el Jefe y se va", actor: members[0].Data);
        else
            Log($"Grupo disuelto: {reason}" + (refused ? $" (la Corona lo anota: {Guild.RefusedPartyReputation} de reputación)" : ""));
    }

    void DisbandMissionRequests(Mission mission, string reason)
    {
        if (mission == null) return;
        if (party.Count > 0 && partyMission == mission) DisbandFormingParty(reason);
        for (int i = counterRequests.Count - 1; i >= 0; i--)
        {
            var req = counterRequests[i];
            if (IsMissionRequest(req) && req.Mission == mission)
                DisbandParty(req, reason);
        }
    }

    void PartyLostPatience(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0) return;
        if (req.Party.Exists(n => n && n.PlayerAvatar))
        {
            // nobody ignored the player: there is no Boss to hold a grudge against
            DisbandParty(req, req.Party[0].PlayerAvatar ? "te fuiste de la fila" : $"{req.Party[0].Data.ShownName} se cansó de esperar en la fila");
            return;
        }
        var members = new List<AdventurerNpc>(req.Party);
        ShowBubble(members[0], "¡Nos ignoró!");
        var leaving = members.FindAll(npc => guild.Snub(npc.Data)); // each snub costs Guild.SnubHappiness
        DisbandParty(req, "el Jefe los ignoró", refused: true);
        bool left = false;
        foreach (var npc in leaving)
        {
            LeaveGuild(npc);
            left = true;
        }
        if (left)
        {
            SummonUpToCapacity();
            RefreshTown();
        }
    }

    void LeaveGuild(AdventurerNpc npc)
    {
        if (!npc) return;
        var a = npc.Data;
        RemoveAdventurerNpc(a, npc, depositWeapons: false, walkOut: true, alreadyRemovedFromGuild: false);
        Log($"{a.ShownName} deja el gremio: no es feliz aquí (harto de esperar)", LogTab.Social, actor: a);
        TellViewer(a, "deja el gremio: no es feliz aquí (harto de esperar)");
    }

    void UpdateParty()
    {
        if (party.Count == 0)
        {
            // The Boss already sent this one to look for one more: it goes before anyone new.
            var waiting = counterRequests.Find(r => r.State == CounterRequestState.WaitingToRecruit && r.Party.Count > 0 && r.Party[0]);
            if (waiting != null) BeginOneMoreRecruiting(waiting);
        }
        if (party.Count == 0)
        {
            counterQueue.RemoveAll(n => !n || n.Data == null || !n.Visible || !guild.Adventurers.Contains(n.Data));
            if (counterQueue.Count > 0)
            {
                var next = counterQueue[0];
                counterQueue.RemoveAt(0);
                RequestMission(next);
            }
        }
        if (party.Count == 0) return;
        if (!IsMissionActive(partyMission)) DisbandFormingParty("la misión ya no está en el tablón");
        else if (!IsMissionTimeOpen(partyMission)) DisbandFormingParty("la mazmorra nocturna cerró al amanecer");
        else UpdatePartyForming();
    }

    void UpdateCounterRequests()
    {
        if (!GuildHall.HasCounterPlaced) return;
        RefreshCounterPatienceCaps();
        var primary = BossMissionRequest;
        bool hasReceptionist = ActiveWindowCount() > 0;
        for (int i = counterRequests.Count - 1; i >= 0; i--)
        {
            var req = counterRequests[i];
            if (!IsMissionRequest(req)) continue;
            bool left = req.Party.RemoveAll(n => !n || n.Data == null || !guild.Adventurers.Contains(n.Data)) > 0;
            if (left && req.Party.Count > 0) SetOdds(req);
            if (req.Party.Count > 0 && !req.LedByPlayer && req.Party[0].PlayerAvatar)
            {
                DisbandParty(req, "el líder dejó el grupo"); // the player never becomes leader by accident
                ShowFloatingNote("El líder del grupo se fue: el grupo se disolvió");
                continue;
            }
            if (req.Party.Count == 0)
            {
                bool wasPrimary = req == primary;
                counterRequests.RemoveAt(i);
                if (bossRequest == req) bossRequest = null;
                ReturnMissionToBoard(req.Mission);
                if (wasPrimary && BossMissionRequest == null) ClosePartyNote();
                SyncActivePartySquareCenter();
                continue;
            }
            if (!IsMissionActive(req.Mission))
            {
                DisbandParty(req, "la misión ya no está en el tablón");
                continue;
            }
            if (!IsMissionTimeOpen(req.Mission))
            {
                DisbandParty(req, "la mazmorra nocturna cerró al amanecer");
                continue;
            }
            bool bossReading = PartyNoteShown && req == primary;
            // Only the party whose turn it is at the counter speaks up; the rest of the line waits quietly.
            if (req == primary && req.Party[0].AtCounterSpot && !bossReading && Time.time >= req.NextBubbleAt)
                ShowRequestBubble(req);

            // Patience never ticks while a receptionist is actively processing this request, nor while it waits its recruiting turn.
            if (req.State is CounterRequestState.Processing or CounterRequestState.WaitingToRecruit) continue;

            if (req.State == CounterRequestState.HeldForBoss)
            {
                if (AtCounter)
                {
                    if (bossReading) continue;
                    req.QueueWait += Time.deltaTime;
                    if (req.QueueWait > req.PatienceCap) PartyLostPatience(req);
                }
                else
                {
                    req.AwayWait += Time.deltaTime;
                    if (req.AwayWait > AwayPatience) ReceptionistRejects(req);
                }
                continue;
            }

            bool someoneCanServe = hasReceptionist || AtCounter;
            if (someoneCanServe)
            {
                if (bossReading) continue;
                req.QueueWait += Time.deltaTime;
                if (req.QueueWait > req.PatienceCap) PartyLostPatience(req);
            }
            else
            {
                req.AwayWait += Time.deltaTime;
                if (req.AwayWait > AwayPatience)
                {
                    ShowBubble(req.Party[0], "Volvemos más tarde");
                    DisbandParty(req, "el Jefe no estaba en el mostrador");
                }
            }
        }
    }

    void RemoveNpcFromCounterRequests(AdventurerNpc npc)
    {
        for (int i = counterRequests.Count - 1; i >= 0; i--)
        {
            var req = counterRequests[i];
            if (!req.Party.Contains(npc)) continue;
            if (!IsMissionRequest(req))
            {
                ClearPlotRequest(req); // a trade request is simply removed too
                continue;
            }
            bool wasPrimary = req == BossMissionRequest;
            bool wasLeader = req.Party.Count > 0 && req.Party[0] == npc;
            req.Party.Remove(npc);
            if (req.Party.Count > 0 && !req.LedByPlayer && req.Party[0].PlayerAvatar)
            {
                DisbandParty(req, "el líder dejó el grupo"); // the player never becomes leader by accident
                ShowFloatingNote("El líder del grupo se fue: el grupo se disolvió");
                continue;
            }
            if (req.Party.Count == 0)
            {
                counterRequests.RemoveAt(i);
                if (bossRequest == req) bossRequest = null;
                ReturnMissionToBoard(req.Mission);
                RefreshCounterPatienceCaps();
                if (wasPrimary && BossMissionRequest == null) ClosePartyNote();
                SyncActivePartySquareCenter();
            }
            else if (req.Mission != null && req.Party.Count < req.Mission.MinParty)
            {
                DisbandParty(req, "faltan miembros para la misión");
            }
            else
            {
                if (req.Mission != null) SetOdds(req);
                if (!wasLeader) continue;
                SyncCounterQueuePositions();
                SyncActivePartySquareCenter();
            }
        }
    }

    // An NPC reached the mission board. Picks and reserves a contract: solo jobs head to the counter queue;
    // dungeons and party missions head to the square to recruit before the counter.
    // A viewer's adventurer does what its viewer asked: a job of its own rank (!mision) or a party (!grupo).
    public void RequestMission(AdventurerNpc npc)
    {
        if (!GuildHall.HallBoard || !GuildHall.HasCounterPlaced)
        {
            npc.Pending = AdventurerNpc.Order.None;
            TellViewer(npc.Data, NoBoardNote);
            npc.Rest();
            return;
        }
        var a = npc.Data;
        if (InAnyParty(npc)) // already in a group (a viewer's command, a walk to the board): it waits for that one
        {
            npc.Pending = AdventurerNpc.Order.None;
            TellViewer(a, "ya está en un grupo: sale cuando el Jefe lo apruebe");
            npc.Rest();
            return;
        }
        TryBuyBreadForNpc(a);
        var order = npc.Pending;
        npc.Pending = AdventurerNpc.Order.None;
        if (order != AdventurerNpc.Order.Mission && a.CanAscend && !guild.IsInjured(a) && TryAscension(npc)) return;
        // Takeable right now: a mission that needs the forming-party slot (dungeon, mandatory-party job, or the mission
        // already forming) only if it starts a party or joins the one still forming for it; a night contract only at night
        // (by day it waits on the board, and never leaves anyone without work). Ascensions only via TryAscension.
        // The forming party's mission is off guild.Board (in Reserved), so it is checked explicitly.
        bool NeedsPartySlot(Mission m) => m.IsDungeon || m.MinParty > 1 || (party.Count > 0 && m == partyMission);
        bool Takeable(Mission m) => !m.IsAscension && m != PreparedOuting?.Mission && guild.CanAccept(a, m)
            && (guild.Available(m) || (party.Count > 0 && m == partyMission && IsMissionTimeOpen(m)))
            && (!NeedsPartySlot(m) || CanJoinFormingParty(npc, m, order))
            && order switch { AdventurerNpc.Order.Mission => !m.IsDungeon && m.Rank == a.Rank, AdventurerNpc.Order.Party => m.IsDungeon, _ => true };
        bool canJoinCurrent = party.Count > 0 && partyMission != null && Takeable(partyMission);
        // Dungeons come only from the Crown's daily contracts; jobs never run out: with nothing they can take, the guild finds
        // them a job of their own rank (not a contract: it never expires), unless a mandatory-party job cannot form right now.
        // Never for the badly hurt: nothing is takeable for them, so the papers would pile up.
        if (!canJoinCurrent && !guild.IsInjured(a) && !guild.Board.Exists(Takeable) && order != AdventurerNpc.Order.Party
            && (party.Count == 0 || a.Rank < Mission.GroupJobMandatoryRank))
            guild.Board.Add(guild.Job(a.Rank, ContractName(a.Rank, false), rng: rng));

        var needed = ChoiceReason.None; // a need that decides before anything else is weighed
        var options = guild.Board.FindAll(Takeable);
        if (canJoinCurrent && !options.Contains(partyMission))
            options.Add(partyMission);
        // Guild NPCs who still need house materials prefer a takeable gathering mission for what they lack.
        if (a.ViewerId == null && order != AdventurerNpc.Order.Party && !options.Exists(Guild.IsNightDuty))
        {
            var (woodNeed, stoneNeed) = guild.MaterialsNeeded(a);
            bool needsWood = woodNeed > guild.Owned(a, Guild.WoodId), needsStone = stoneNeed > guild.Owned(a, Guild.StoneId);
            if (needsWood || needsStone)
            {
                var gather = options.FindAll(m => (needsWood && m.Gathers == Guild.WoodId) || (needsStone && m.Gathers == Guild.StoneId));
                if (gather.Count == 0) // no gathering job on the board fits: go to the forest on their own, unpaid
                {
                    string id = needsWood ? Guild.WoodId : Guild.StoneId;
                    gather.Add(guild.ForestTrip(id, ForestTripName(id)));
                }
                options = gather;
                needed = ChoiceReason.Materials;
            }
            else if (guild.CookGoesForWheat(a, turnedAway: tradeAskCooldownUntil.TryGetValue(a, out double askAgainAt) && CurrentGameDays() < askAgainAt))
            {
                var gather = options.FindAll(m => m.Gathers == NeedsTuning.WheatId);
                if (gather.Count == 0)
                    gather.Add(guild.ForestTrip(NeedsTuning.WheatId, ForestTripName(NeedsTuning.WheatId)));
                options = gather;
                needed = ChoiceReason.Wheat;
            }
        }
        // Empty only for a viewer's party order when no dungeon fits or another party is under way,
        // or a rank C+ adventurer when another party is forming and no solo mission fits.
        if (options.Count == 0)
        {
            if (order != AdventurerNpc.Order.None && guild.IsInjured(a))
                TellViewer(a, "todavía no se recupera de sus heridas graves");
            else if (order == AdventurerNpc.Order.Party)
                TellViewer(a, party.Count > 0
                    ? (party[0] && party[0].PlayerAvatar
                        ? "se está armando un grupo por invitación; prueba en un momento"
                        : guild.CanAccept(a, partyMission) ? $"ya se está armando un grupo para «{partyMission.Name}»; prueba en un momento" // full, on its way, or with somebody they do not get along with
                        : $"el grupo que se forma es para «{partyMission.Name}», fuera de tu alcance")
                    : guild.Board.Exists(m => m.IsDungeon && !m.IsAscension && !guild.Available(m) && guild.CanAccept(a, m)) ? $"las mazmorras nocturnas del tablón abren a las {Guild.PhaseHours[(int)DayPhase.Night]}:00; prueba !mision"
                    : guild.Board.Exists(m => m.IsDungeon && !m.IsAscension) ? $"ninguna mazmorra del tablón es para tu rango (la Corona le da hasta rango {guild.MaxDungeonRank} a este gremio)"
                    : "hoy no quedan mazmorras de la Corona en el tablón; mañana llegan más (prueba !mision)");
            else if (order == AdventurerNpc.Order.Mission && party.Count > 0)
                TellViewer(a, $"ya se está armando un grupo para «{partyMission.Name}»; prueba en un momento");
            npc.Rest();
            return;
        }
        // Traits may prefer some of them (never all away: the choice is always among what was takeable).
        var mission = guild.Choose(a, options, rng, out MissionReason why);
        if (needed != ChoiceReason.None) why = new MissionReason(needed);
        bool goesAlone = false;
        if (mission.IsDungeon && party.Count == 0 && order != AdventurerNpc.Order.Party)
        {
            var plan = guild.PlanSolo(a, mission, why.Kind == ChoiceReason.Duty ? new List<Mission>() : options, out goesAlone);
            if (goesAlone && plan != mission)
            {
                Log($"{a.ShownName} prefiere ir solo a «{plan.Name}», más seguro", actor: a);
                why = new MissionReason(ChoiceReason.Safe);
                mission = plan;
            }
        }
        npc.Why = why;
        npc.WhyMission = mission;
        SayWhy(npc, why);
        if (mission.IsDungeon)
        {
            if (goesAlone)
            {
                ReserveMission(mission);
                StartSoloRequest(npc, mission);
                TellViewer(a, AsksLeave(mission, why));
                return;
            }
            if (party.Count == 0) ReserveMission(mission);
            JoinParty(npc, mission);
            return;
        }
        if (party.Count > 0 && mission == partyMission)
        {
            JoinParty(npc, mission);
            return;
        }
        if (mission.MinParty > 1)
        {
            ReserveMission(mission);
            JoinParty(npc, mission);
            return;
        }
        if (order != AdventurerNpc.Order.Mission && WantsCompany(npc, mission))
        {
            ReserveMission(mission);
            JoinParty(npc, mission, OptionalPartyTarget);
            return;
        }
        ReserveMission(mission);
        StartSoloRequest(npc, mission);
        TellViewer(a, AsksLeave(mission, why));
    }

    static string AsksLeave(Mission mission, MissionReason why) =>
        $"pide permiso para «{mission.Name}»" + (DisplayText.WhySpanish(why) is string reason ? $" ({reason})" : "") + "; el Jefe decide";

    float AwayDuration(Vector3 from, float totalSeconds) =>
        Mathf.Max(0f, totalSeconds - AdventurerNpc.EstimateRoundTripSeconds(from, GateDoorwayCentre, HasGate));

    // Someone ready to ascend joins the ascension forming for their rank, or the guild opens one if a partner is free
    // (resting or already heading to the board/counter); recruitment happens on the square. Otherwise they keep doing normal missions.
    bool TryAscension(AdventurerNpc npc)
    {
        var a = npc.Data;
        if (party.Count > 0)
        {
            if (!CanJoinFormingAscension(npc, a)) return false;
            JoinParty(npc, partyMission);
            return true;
        }
        // A viewer's adventurer is never called over: it counts only if its viewer already sent it to the board/counter for a party.
        var partners = System.Array.FindAll(NpcsThisFrame(), n => n != npc && n.Data.CanAscend && !guild.IsInjured(n.Data) && n.Data.Rank == a.Rank
            && !InAnyParty(n) && !SaidYesToTheBoss(n) // already in another group, on its way or in line
            && !n.PlayerAvatar                        // the player says himself where he goes
            && guild.Affinity(a, n.Data) > Guild.FrictionAffinity
            && (n.IsViewer ? (n.Current is AdventurerNpc.State.ToCounter or AdventurerNpc.State.ToBoard) && n.Pending == AdventurerNpc.Order.Party
                : n.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting or AdventurerNpc.State.ToCounter or AdventurerNpc.State.ToBoard or AdventurerNpc.State.Gathering or AdventurerNpc.State.Strolling));
        if (partners.Length == 0) return false;

        var mission = guild.Board.Find(m => m.IsAscension && m.Rank == a.Rank); // one left over from a disbanded party or a save
        if (mission == null)
        {
            // Priced like a dungeon of its difficulty; not posted by the Crown, the guild asks for the contract.
            mission = guild.Ascension(a.Rank, $"Misión de ascenso de rango {a.Rank}");
            guild.Board.Add(mission);
        }
        ReserveMission(mission);
        JoinParty(npc, mission);
        // Free partners ready for the same ascension are told at once and join on the square (nobody needs to chase them).
        foreach (var partner in partners)
            if (!partner.IsViewer && party.Count < partyTarget
                && partner.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting or AdventurerNpc.State.ToBoard or AdventurerNpc.State.Gathering or AdventurerNpc.State.Strolling)
                JoinParty(partner, mission);
        return true;
    }

    public void ReturnFromMission(AdventurerNpc npc)
    {
        if (npc.Party != null) ReturnParty(npc);
        else ReturnAlone(npc);
        SaveSoon();
    }

    void ReturnAlone(AdventurerNpc npc)
    {
        var a = npc.Data;
        var m = npc.Mission;
        npc.Mission = null; // no longer in flight
        // Should not happen (rank does not change while away and MinParty > 1 missions go through ReturnParty), but ResolveAlone would throw.
        if (m == null || m.MinParty > 1 || !guild.CanAccept(a, m)) { Log($"{a.ShownName} volvió sin poder cumplir la misión", actor: a); return; }

        int copperBefore = guild.Copper, memberCopperBefore = a.Copper, debtBefore = guild.Debt, levelBefore = a.Level;
        var guildRankBefore = guild.Rank;
        var outcome = guild.ResolveAlone(a, m, rng);
        var result = outcome.Result;
        npc.CameBackWell = result == MissionResult.Success && !guild.IsInjured(a);
        bool died = outcome.Dead.Contains(a);
        int memberEarned = a.Copper - memberCopperBefore;
        int profit = guild.Copper - copperBefore - outcome.Tavern; // before the loot, which also moves the till
        bool paidOut = !m.Personal && (result == MissionResult.Success || result == MissionResult.Partial);
        int crownTotal = profit + memberEarned + outcome.Tavern;
        string payment = paidOut
            ? $" · la Corona pagó {Currency.Format(crownTotal)}, quedan {Currency.Format(profit)} al gremio" + Withholding(debtBefore) + TavernNote(outcome)
            : "";
        var found = !m.Personal && result == MissionResult.Success ? guild.DistributeLoot(a, m, rng, outcome) : null;
        var finds = Finds(a, found, result == MissionResult.Success ? guild.DistributeArmour(a, m, rng) : null);
        var haul = died ? new Haul() : guild.Gather(m, 1, result, rng);
        var survivors = died ? System.Array.Empty<Adventurer>() : new[] { a };
        if (!died) guild.HandIn(haul, survivors);
        int farmPrice = 0;
        int farmWheat = died ? 0 : guild.BuyWheatAtFarm(a, m, result, out farmPrice);
        string fromFarm = farmWheat == 0 ? "" : $" · compra {farmWheat} {(farmWheat == 1 ? "fardo" : "fardos")} de trigo en la granja por {Currency.Format(farmPrice)}";
        Log($"{a.ShownName} · {m.Name} · {DisplayText.Of(result)}" + payment + HaulNote(haul) + fromFarm + Supplies(survivors), actor: a);
        if (!died) PayShopInstallment(a, memberEarned);
        BuyAtShops(survivors);
        var report = new MissionReport { Mission = m, Party = new[] { a }, Outcome = outcome, Haul = haul, Place = guild.PlaceOf(m) };
        if (found != null) report.Found.Add((a, DisplayText.WeaponName(found), found.Rarity, DisplayText.Of(found.Rarity)));
        LogInjured(outcome, m);
        string story = Narrate(report, died ? System.Array.Empty<AdventurerNpc>() : new[] { npc }, new[] { levelBefore }, new[] { a.Rank }, guildRankBefore);
        string told = TellFinds(a, finds, m);
        if (died) BuryDead(new[] { npc }, m, story);
        else ReportToViewer(a, m, result, levelBefore, a.Rank, told, story);
    }

    // What somebody brought back and did with it (GearText.FoundPhrase). Built before the shops, where they may change what they wear.
    static List<(string text, Rarity rarity, GearItem armour)> Finds(Adventurer a, Weapon weapon, GearItem armour)
    {
        var finds = new List<(string, Rarity, GearItem)>();
        if (weapon != null) finds.Add((GearText.FoundPhrase(a, weapon), weapon.Rarity, null));
        if (armour != null) finds.Add((GearText.FoundPhrase(a, armour), armour.Rarity, armour));
        return finds;
    }

    // Announces them in the system log, one line each in its rarity's colour, and an armour from Legendary up on the wall of
    // deeds (a weapon's deed is recorded with the report). Returns them joined, or null.
    string TellFinds(Adventurer a, List<(string text, Rarity rarity, GearItem armour)> finds, Mission m)
    {
        foreach (var (text, rarity, armour) in finds)
        {
            Log($"{a.ShownName} {text}", actor: a, tint: WeaponModel.RarityColor[(int)rarity]);
            if (armour != null && rarity >= Rarity.Legendary)
                guild.Record(DeedKind.Find, m.Rank, $"{a.ShownName} halló {GearText.Name(armour)} [{DisplayText.Of(rarity)}] en «{m.Name}»");
        }
        return finds.Count == 0 ? null : string.Join("; ", finds.ConvertAll(f => f.text));
    }

    // The first member of the party to finish brings everyone back: resolved only once and in a single log line.
    void ReturnParty(AdventurerNpc npc)
    {
        var members = npc.Party;
        var m = npc.Mission;
        foreach (var other in members)
        {
            other.Party = null;
            other.Mission = null; // no longer in flight
            if (other != npc) other.Return(); // npc does it in its own Update
        }

        var data = members.ConvertAll(n => n.Data);
        if (m == null || data.Count < m.MinParty || data.Count > Mission.MaxParty || data.Exists(d => d == null || !guild.CanAccept(d, m)))
        {
            Log($"Grupo de {data.Count} volvió sin poder cumplir la misión");
            return;
        }
        var copperBefore = data.ConvertAll(d => d.Copper);
        var levelBefore = data.ConvertAll(d => d.Level);
        var rankBefore = data.ConvertAll(d => d.Rank);
        var finds = new List<(string text, Rarity rarity, GearItem armour)>[data.Count];
        int tillBefore = guild.Copper, debtBefore = guild.Debt;
        var guildRankBefore = guild.Rank;
        var outcome = guild.Resolve(data, m, rng); // all passed CanAccept when joining and rank has not changed since
        var result = outcome.Result;
        npc.CameBackWell = result == MissionResult.Success && !guild.IsInjured(npc.Data); // the others spoke before it was known
        var deadSet = new HashSet<Adventurer>(outcome.Dead);
        var survivors = data.FindAll(d => !deadSet.Contains(d));
        var report = new MissionReport { Mission = m, Party = data, Outcome = outcome, Place = guild.PlaceOf(m) };
        var earned = new int[data.Count];
        string text = $"Grupo de {data.Count} · {m.Name} · {DisplayText.Of(result)}";
        if (result == MissionResult.Success || result == MissionResult.Partial)
        {
            if (!m.Personal)
            {
                int profit = guild.Copper - tillBefore - outcome.Tavern; // before the loot, which also moves the till
                int partyPaid = outcome.Tavern;
                var details = new List<string>();
                for (int i = 0; i < data.Count; i++)
                {
                    earned[i] = data[i].Copper - copperBefore[i];
                    partyPaid += earned[i];
                    string line = $"{data[i].ShownName} +{Currency.Format(earned[i])}"; // measured before their loot
                    if (result == MissionResult.Success)
                    {
                        var found = guild.DistributeLoot(data[i], m, rng, outcome);
                        if (found != null) report.Found.Add((data[i], DisplayText.WeaponName(found), found.Rarity, DisplayText.Of(found.Rarity)));
                        finds[i] = Finds(data[i], found, guild.DistributeArmour(data[i], m, rng));
                    }
                    details.Add(line);
                }
                text += $" · la Corona pagó {Currency.Format(profit + partyPaid)}, quedan {Currency.Format(profit)} al gremio" + Withholding(debtBefore) + TavernNote(outcome);
                text += " · " + string.Join(", ", details);
            }
        }
        var haul = survivors.Count > 0 ? guild.Gather(m, survivors.Count, result, rng) : new Haul(); // after the payment line: buying their resources also moves the till
        if (survivors.Count > 0) guild.HandIn(haul, survivors);
        report.Haul = haul;
        text += HaulNote(haul) + Supplies(survivors);
        if (m.IsAscension) // last: the names close the line
            text += result == MissionResult.Success
                ? $" · ascienden a rango {data[0].Rank}: {string.Join(", ", data.ConvertAll(d => d.ShownName))}"
                : $" · nadie asciende; deben esperar {Guild.AscensionCooldownMissions} misiones para reintentar";
        Log(text);
        LogInjured(outcome, m);
        for (int i = 0; i < data.Count; i++)
            if (!deadSet.Contains(data[i])) PayShopInstallment(data[i], earned[i]);
        BuyAtShops(survivors);
        var aliveNpcs = members.FindAll(n => !deadSet.Contains(n.Data));
        string story = Narrate(report, aliveNpcs, levelBefore, rankBefore, guildRankBefore);
        for (int i = 0; i < data.Count; i++)
        {
            string told = finds[i] == null ? null : TellFinds(data[i], finds[i], m);
            if (!deadSet.Contains(data[i])) ReportToViewer(data[i], m, result, levelBefore[i], rankBefore[i], told, story);
        }
        if (deadSet.Count > 0) BuryDead(members.FindAll(n => deadSet.Contains(n.Data)), m, story);
    }

    void PayShopInstallment(Adventurer a, int earned)
    {
        int paid = guild.PayInstallment(a, earned);
        if (paid <= 0) return;
        int owed = guild.ShopOf(a)?.Owed ?? 0;
        string tail = owed > 0 ? $"faltan {Currency.Format(owed)}" : "tienda pagada";
        Log($"{a.ShownName} paga {Currency.Format(paid)} de su tienda, {tail}", LogTab.Town, a);
    }

    // "2 hierbas" or "30c": what was taken from someone left unconscious.
    string TheftText(Theft t)
    {
        if (t.ResourceId == null) return Currency.Format(t.Copper);
        if (t.ResourceId == Guild.BreadItem) return $"{t.Units} {(t.Units == 1 ? "pan" : "panes")}";
        if (t.ResourceId == Guild.WaterItem) return $"{t.Units} {(t.Units == 1 ? "cantimplora llena" : "cantimploras llenas")}";
        var res = narrative?.FindResource(t.ResourceId);
        return $"{t.Units} {(res == null ? t.ResourceId : t.Units == 1 ? res.Unit : res.Units)}";
    }

    void LogInjured(Outcome outcome, Mission m)
    {
        foreach (var t in outcome.Stolen)
            if (t.Who != null) Log($"A {t.Who.ShownName} le robaron {TheftText(t)} en {m.Name}", actor: t.Who);
        foreach (var a in outcome.Injured)
        {
            Log($"{a.ShownName} salió con heridas graves de {m.Name}: {Guild.InjuryDays} días sin misiones", LogTab.Deaths, a);
            TellViewer(a, $"salió con heridas graves de «{m.Name}»: {Guild.InjuryDays} días sin misiones");
        }
    }

    void BuryDead(IReadOnlyList<AdventurerNpc> deadNpcs, Mission m, string story)
    {
        if (deadNpcs == null || deadNpcs.Count == 0) return;
        foreach (var deadNpc in deadNpcs)
        {
            var a = deadNpc.Data;
            var home = guild.HomeOf(a);
            Log(m.IsDungeon
                ? $"{a.ShownName} murió en {m.Name}; la mazmorra de rango {m.Rank} ahora es más peligrosa (x{guild.DangerOf(m.Rank):0.00})"
                : $"{a.ShownName} murió en {m.Name}", LogTab.Deaths, a);
            guild.Bury(a, $"{a.ShownName} murió en «{m.Name}»", guild.MemoryPlaceOf(m));
            if (home != null)
                Log($"La parcela {home.Plot + 1}{DistrictSuffix(home.Plot)} de {a.ShownName} vuelve al gremio y queda en venta por {Currency.Format(ResalePriceFor(home))}", LogTab.Town, a);
            TellViewer(a, $"murió en «{m.Name}»" + (story != null ? $". {story}" : "") + "; puedes volver a entrar con !unirse");
            EnqueueViewerDeathNotice(a, m);
            CleanupAndDestroyNpc(deadNpc);
        }
        SummonUpToCapacity();
        RefreshTown();
    }

    void CleanupAndDestroyNpc(AdventurerNpc npc)
    {
        if (!npc) return;
        RemoveAdventurerNpc(npc.Data, npc, depositWeapons: false, walkOut: false, alreadyRemovedFromGuild: true);
    }

    // Shared cleanup for removing an adventurer in any state (Retire, LeaveGuild, BuryDead, dawn departure, moderation).
    void RemoveAdventurerNpc(Adventurer a, AdventurerNpc npc, bool depositWeapons, bool walkOut, bool alreadyRemovedFromGuild)
    {
        if (npc != null)
        {
            if (inspectedNpc == npc)
            {
                inspectedNpc = null;
                if (!showBossMenu) ClearModerationUiState();
            }
            OnNpcRemovedFromParty(npc);
            RemoveNpcFromCounterRequests(npc);
            counterQueue.Remove(npc);
            outingPicked.Remove(npc);

            var awayMission = npc.Mission;
            var awayParty = npc.Party;
            npc.Party = null;
            npc.Mission = null;
            if (awayParty != null)
            {
                awayParty.Remove(npc);
                awayParty.RemoveAll(m => !m);
                if (!alreadyRemovedFromGuild && awayMission != null && awayParty.Count < awayMission.MinParty)
                {
                    var remaining = new List<AdventurerNpc>(awayParty);
                    awayParty.Clear();
                    foreach (var other in remaining)
                    {
                        other.Party = null;
                        other.Mission = null;
                        if (other.Current == AdventurerNpc.State.OnMission) other.Return();
                        else other.Rest();
                    }
                    if (!awayMission.Personal && !guild.Board.Contains(awayMission))
                    {
                        guild.Board.Add(awayMission);
                        RefreshBoards();
                    }
                }
            }
            else if (!alreadyRemovedFromGuild && awayMission != null && !awayMission.Personal && !guild.Board.Contains(awayMission))
            {
                guild.Board.Add(awayMission);
                RefreshBoards();
            }

            bubbles.RemoveAll(b => b.npc == npc);
            npc.CancelChat();
            npc.LeaveGathering();
        }

        if (a != null)
        {
            if (selectedBossAdventurer == a) selectedBossAdventurer = null;
            if (renamingAdventurer == a) CloseRenameInput();
            if (confirmRemoveAdventurer == a) confirmRemoveAdventurer = null;
            plotAskCooldownUntil.Remove(a);
            if (IsPreparedForOuting(a))
            {
                var preparedMission = PreparedOuting.Mission;
                ReleasePreparedEscorts();
                PreparedOuting = null;
                ReturnMissionToBoard(preparedMission);
            }
            if (depositWeapons)
            {
                if (a.MainHand != null) guild.Storage.Add(a.MainHand);
                if (a.OffHand != null) guild.Storage.Add(a.OffHand);
                foreach (var piece in a.Armour)
                    if (piece != null) guild.ArmourStorage.Add(piece);
            }
            if (!alreadyRemovedFromGuild)
                guild.Depart(a);
        }

        if (npc != null)
        {
            if (walkOut)
            {
                npc.LeaveGuild();
            }
            else
            {
                npc.gameObject.SetActive(false);
                Destroy(npc.gameObject);
            }
        }
    }

    string Withholding(int debtBefore)
    {
        int withheld = debtBefore - guild.Debt;
        return withheld > 0 ? $" (retuvo {Currency.Format(withheld)} por la deuda)" : "";
    }

    static string TavernNote(Outcome o) => o.Tavern > 0 ? $" · la taberna del gremio cobró {Currency.Format(o.Tavern)}" : "";

    // The resources they brought, what the guild paid for them, and what they kept and why.
    static string HaulNote(Haul h) => HaulShares(h) + (h.SoldAway > 0 ? $"; venden {h.SoldAway} por su cuenta porque no les entran" : "");

    static string HaulShares(Haul h) => h.Units == 0 ? ""
        : $" · traen {h.Describe()}" + (h.Bought > 0 ? $"; el gremio les compra {h.Bought} por {Currency.Format(h.Paid)}" : "")
            + (h.Kept > 0 ? $"; se quedan con {h.Kept} ({(h.AwaitsBoss ? "esperan que el Jefe las compre en el mostrador" : h.NoMoney ? "la caja no alcanza" : h.Full ? "el almacén está lleno" : "el Jefe no los compra")})" : "")
            + (h.ToEat > 0 ? $"; guardan {h.ToEat} para comer" : "");

    // The guild's own NPCs buy a unit as supplies at the Shop Counter after a mission (viewers' adventurers do not).
    string Supplies(IEnumerable<Adventurer> party)
    {
        var bought = new List<string>();
        foreach (var a in party)
            if (a.ViewerId == null && guild.BuySupplies(a, out int paid) is Resource r) bought.Add($"{a.ShownName} ({r.Unit}, {Currency.Format(paid)})");
        return bought.Count == 0 ? "" : " · compran en el mostrador: " + string.Join(", ", bought);
    }

    // After a mission, each guild NPC in the party may buy a resource from a shop and a weapon from the guild or another NPC's shop.
    void BuyAtShops(IEnumerable<Adventurer> party)
    {
        foreach (var a in party) BuyAtShops(a);
    }

    public void BuyAtShops(Adventurer a)
    {
        if (a == null) return;
        if (a.ViewerId != null) { BuyAtCounter(a); return; } // a viewer's adventurer: only what the shop counter sells
        string needs = guild.BuyNeeds(a);
        if (needs != null)
        {
            Log(needs, LogTab.Sales, a);
        }
        else
        {
            var sale = guild.BuyAtShop(a, rng);
            if (sale.HasValue)
                Log($"{a.ShownName} compró {sale.Value.resource.Unit} en la tienda de {sale.Value.owner.ShownName} por {Currency.Format(sale.Value.price)}", LogTab.Sales, a);
        }
        var weaponSale = guild.BuyWeapon(a, rng);
        if (weaponSale.HasValue)
        {
            var (w, seller, price) = weaponSale.Value;
            string from = seller == null ? "el gremio" : seller.ShownName;
            Log($"{a.ShownName} compró {DisplayText.WeaponName(w)} a {from} por {Currency.Format(price)}", LogTab.Sales, a);
        }
        if (guild.BuyArmourAtShop(a) is (GearItem made, Adventurer maker, int cost))
            Log($"{a.ShownName} compró {GearText.ArmourPhrase(made)} en la tienda de {maker.ShownName} por {Currency.Format(cost)} y se {GearText.ArmourPronoun(made)} puso", LogTab.Sales, a);
        BuyAtCounter(a);
    }

    // What the guild's shop counter sells, bought without asking (with a receptionist; otherwise they queue, AskForTrade).
    void BuyAtCounter(Adventurer a)
    {
        if (guild.TryBuyJobBook(a, out int bookPrice))
            Log($"{a.ShownName} compró el Libro de {DisplayText.Of(a.PrimaryMainJob.Value)} Principiante en el mostrador por {Currency.Format(bookPrice)} y aprendió {DisplayText.Of(a.PrimaryMainJob.Value)} (nivel 1)", LogTab.Sales, a);
        BuyCanteen(a);
        if (guild.TryBuyArmour(a, out var piece, out int price))
            Log($"{a.ShownName} compró {GearText.ArmourPhrase(piece)} en el mostrador por {Currency.Format(price)} y se {GearText.ArmourPronoun(piece)} puso", LogTab.Sales, a);
        if (guild.TryBuyTorch(a, out int torchPrice))
            Log($"{a.ShownName} compró una antorcha en el mostrador por {Currency.Format(torchPrice)}", LogTab.Sales, a);
    }

    // An NPC with no canteen, or an experienced one wanting a spare up to CanteenCarry, buys one at the counter.
    public void BuyCanteen(Adventurer a)
    {
        if (guild.TryBuyCanteen(a, out int price))
            NotifyCanteenPurchase(a, price, spare: false);
        else if (guild.TryBuySpareCanteen(a, out int sparePrice))
            NotifyCanteenPurchase(a, sparePrice, spare: true);
    }

    void NotifyCanteenPurchase(Adventurer a, int price, bool spare)
    {
        Log($"{a.ShownName} compró {(spare ? "una cantimplora extra" : "una cantimplora")} en el mostrador por {Currency.Format(price)}", LogTab.Sales, a);
        var npc = System.Array.Find(NpcsThisFrame(), n => n && n.Data == a);
        if (npc != null)
        {
            npc.ShowTradeProp(ConsumableKind.Water, 2.2f);
            npc.Figure?.Gesture();
            ShowBubble(npc, spare ? "¡Otra cantimplora para el viaje!" : "¡Ya tengo cantimplora!");
        }
    }

    // An NPC at the well (AdventurerNpc's well trip).
    public void FillCanteensAtWell(Adventurer a)
    {
        int filled = guild.FillCanteens(a);
        if (filled > 0)
            Log($"{a.ShownName} llenó {(filled == 1 ? "su cantimplora" : "sus cantimploras")} en el pozo", LogTab.Needs, a);
    }

    // ---------- The player at the square's well ----------

    const float WellReach = 2.2f; // metres from the well's centre
    bool AtWell
    {
        get
        {
            if (!player) return false;
            Vector3 d = player.transform.position - Furniture.WellSpot(GuildHall.EntranceCenter);
            return d.x * d.x + d.z * d.z <= WellReach * WellReach;
        }
    }

    // A streamer game: the Boss invokes NPCs by hand at the circle, when the viewers are few. Free for now (author, 2026-12-03).
    const float SummoningCircleReach = 2.2f;

    bool AtSummoningCircle
    {
        get
        {
            if (!player || guild == null || !guild.StreamerMode || !BossRole || building) return false;
            Vector3 d = player.transform.position - Circle;
            return d.x * d.x + d.z * d.z <= SummoningCircleReach * SummoningCircleReach;
        }
    }

    void UpdateSummoningCircle(Keyboard keyboard)
    {
        if (!keyboard.eKey.wasPressedThisFrame || !AtSummoningCircle || AtClassCrystal) return;
        if (ArrivalsOnHold) { ShowFloatingNote(ArrivalsOnHoldNote()); return; }
        if (guild.NpcPlacesLeft <= 0) { ShowFloatingNote(NoNpcPlaceNote()); return; }
        SummonNpc();
        EnsureNpcCooksAndLog();
        EnsureNpcAlchemistsAndLog();
        RefreshTown();
        Save();
    }

    static string ArrivalsOnHoldNote() => Loc.T("Todavía no: termina primero la guía del consejero.", "Not yet: finish the advisor's guide first.");

    string NoNpcPlaceNote() => guild.Adventurers.Count >= guild.Capacity
        ? Loc.T($"El gremio está lleno ({guild.Capacity}).", $"The guild is full ({guild.Capacity}).")
        : Loc.T("No hay lugar para más reencarnados: compra mesas o sube de rango el gremio.", "No room for more reincarnated people: buy tables or raise the guild's rank.");

    void UpdateWell(Keyboard keyboard)
    {
        if (building || !keyboard.eKey.wasPressedThisFrame || !AtWell) return;
        int filled = guild.FillCanteens(guild.PlayerAdventurer); // null: the Boss
        ShowFloatingNote(filled > 0 ? $"Llenaste {filled} {(filled == 1 ? "cantimplora" : "cantimploras")}"
            : guild.PlayerCanteens() > 0 ? "No tienes cantimploras vacías."
            : "No tienes cantimploras: se compran en la tienda del mostrador.");
    }

    // ---------- Bread trade and campfires ----------

    const float CampfireReach = 2.5f; // metres from either campfire to cook or stay cooking
    bool playerCooking;
    float playerCookTimer;
    Vector3 playerCookSpot;

    static float FlatDistSq(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    public Vector3 NearestCampfireSpot(Vector3 from)
    {
        Vector3 plaza = Furniture.PlazaCampfireSpot(GuildHall.EntranceCenter);
        if (territory && territory.Plan != null)
        {
            Vector3 camp = new Vector3((float)territory.Plan.CampfireSpot.X, 0f, (float)territory.Plan.CampfireSpot.Z);
            if (FlatDistSq(from, camp) < FlatDistSq(from, plaza)) return camp;
        }
        return plaza;
    }

    bool AtCampfire => player && FlatDistSq(player.transform.position, NearestCampfireSpot(player.transform.position)) <= CampfireReach * CampfireReach;

    // The prompt and E need the fire in view: near it with the back turned (e.g. reading the board) shows nothing.
    bool AtCampfireFacing => AtCampfire && Facing(NearestCampfireSpot(player.transform.position));

    const float AlchemyReach = 2.4f;

    public Vector3 NearestAlchemySpot(Vector3 from) => NearestAlchemySpot(from, out _);

    // toFront: from the table to where one stands to use it, or zero for the one in the square, which keeps its own side.
    public Vector3 NearestAlchemySpot(Vector3 from, out Vector3 toFront)
    {
        toFront = Vector3.zero;
        Vector3 best = Furniture.PlazaAlchemySpot(GuildHall.EntranceCenter);
        float bestSq = FlatDistSq(from, best);
        for (int i = 0; i < placed.Count; i++)
        {
            var (entry, _, piece) = placed[i];
            if (!piece || Catalog[entry].model != FurnitureType.AlchemyTable) continue;
            float sq = FlatDistSq(from, piece.transform.position);
            if (sq >= bestSq) continue;
            bestSq = sq;
            best = piece.transform.position;
            toFront = piece.transform.forward * AlchemyStandDistance;
            if (GuildHall.NodeAt(best + toFront) != GuildHall.NodeAt(best)) toFront = -toFront; // its front against a wall
        }
        return best;
    }

    const float AlchemyStandDistance = 0.95f;

    bool AtAlchemyTable => player && FlatDistSq(player.transform.position, NearestAlchemySpot(player.transform.position)) <= AlchemyReach * AlchemyReach;
    bool AtAlchemyFacing => AtAlchemyTable && Facing(NearestAlchemySpot(player.transform.position));

    IEnumerable<Adventurer> PresentAdventurersInGuild()
    {
        var npcs = NpcsThisFrame();
        for (int i = 0; i < npcs.Length; i++)
        {
            var n = npcs[i];
            if (n && n.Visible && !n.PlayerAvatar && n.Data != null && n.Current != AdventurerNpc.State.OnMission)
                yield return n.Data;
        }
    }

    internal void ShowNpcTradeBubble(AdventurerNpc npc, string line)
    {
        if (npc != null && !string.IsNullOrEmpty(line)) ShowBubble(npc, line);
    }

    internal bool CompleteNpcBreadHandTrade(AdventurerNpc buyerNpc, AdventurerNpc cookNpc)
    {
        if (guild == null || buyerNpc?.Data == null || cookNpc?.Data == null) return false;
        var sales = guild.TryBuyBread(buyerNpc.Data, new[] { cookNpc.Data });
        if (sales.Count == 0) return false;
        int totalBought = 0, totalSpent = 0;
        foreach (var (seller, bought, spent) in sales)
        {
            totalBought += bought;
            totalSpent += spent;
            Log($"{buyerNpc.Data.ShownName} compró {bought} {(bought == 1 ? "pan" : "panes")} a {seller.ShownName} por {Currency.Format(spent)}", LogTab.Sales, buyerNpc.Data);
        }
        ShowBubble(buyerNpc, $"¡Gracias! Llevo {totalBought} {(totalBought == 1 ? "pan" : "panes")}.");
        ShowBubble(cookNpc, $"¡Que aproveche! (+{Currency.Format(totalSpent)})");
        return true;
    }

    internal bool CompleteNpcPotionHandTrade(AdventurerNpc buyerNpc, AdventurerNpc alchemistNpc)
    {
        if (guild == null || buyerNpc?.Data == null || alchemistNpc?.Data == null) return false;
        var sales = guild.TryBuyPotions(buyerNpc.Data, new[] { alchemistNpc.Data });
        if (sales.Count == 0) return false;
        int totalBought = 0, totalSpent = 0;
        foreach (var (seller, resId, bought, spent) in sales)
        {
            totalBought += bought;
            totalSpent += spent;
            var res = narrative?.FindResource(resId);
            string what = res != null ? (bought == 1 ? res.Unit : res.Units) : "pociones";
            Log($"{buyerNpc.Data.ShownName} compró {bought} {what} a {seller.ShownName} por {Currency.Format(spent)}", LogTab.Sales, buyerNpc.Data);
        }
        ShowBubble(buyerNpc, $"¡Gracias! Llevo {totalBought} {(totalBought == 1 ? "frasco" : "frascos")}.");
        ShowBubble(alchemistNpc, $"¡Que te ayude en la mazmorra! (+{Currency.Format(totalSpent)})");
        return true;
    }

    internal bool TryBuyReagentsForNpc(Adventurer alchemist)
    {
        if (guild == null || alchemist == null) return false;
        if (!guild.TryBuyAlchemistReagents(alchemist, out var recipe, out int bought, out int spent)) return false;
        var prod = narrative?.FindResource(recipe?.ProductId ?? Guild.PotionId);
        string forWhat = prod != null ? prod.Unit : "alquimia";
        Log($"{alchemist.ShownName} compró {bought} reactivos ({forWhat}) en el mostrador por {Currency.Format(spent)}", LogTab.Sales, alchemist);
        return true;
    }

    internal void FinishNpcAlchemy(Adventurer alchemist, int brewed)
    {
        if (guild == null || alchemist == null) return;
        guild.StockApothecaryShop(alchemist);
        if (brewed > 0)
            Log($"{alchemist.ShownName} preparó {brewed} {(brewed == 1 ? "poción" : "pociones")} en la mesa de alquimia", LogTab.Needs, alchemist);
    }

    internal void TryBuyPotionsForNpc(Adventurer buyer)
    {
        if (guild == null || buyer == null) return;
        var npcs = NpcsThisFrame();
        var buyerNpc = System.Array.Find(npcs, n => n && n.Data == buyer);
        foreach (var (seller, resId, bought, spent) in guild.TryBuyPotions(buyer, PresentAdventurersInGuild()))
        {
            var res = narrative?.FindResource(resId);
            string what = res != null ? (bought == 1 ? res.Unit : res.Units) : "poción";
            Log($"{buyer.ShownName} compró {bought} {what} a {seller.ShownName} por {Currency.Format(spent)}", LogTab.Sales, buyer);
            if (buyerNpc != null)
            {
                buyerNpc.ShowTradeProp(resId == Guild.AntidoteId ? ConsumableKind.Antidote : ConsumableKind.HealthPotion, 2.2f);
                buyerNpc.Figure?.UseItem();
                ShowBubble(buyerNpc, $"Compré {bought} {what} ({Currency.Format(spent)})");
            }
            var sellerNpc = System.Array.Find(npcs, n => n && n.Data == seller);
            if (sellerNpc != null)
            {
                sellerNpc.Figure?.Gesture();
                ShowBubble(sellerNpc, $"¡Poción vendida! (+{Currency.Format(spent)})");
            }
        }
    }

    internal void TryBuyBreadForNpc(Adventurer buyer)
    {
        if (guild == null || buyer == null) return;
        var npcs = NpcsThisFrame();
        var buyerNpc = System.Array.Find(npcs, n => n && n.Data == buyer);
        foreach (var (seller, bought, spent) in guild.TryBuyBread(buyer, PresentAdventurersInGuild()))
        {
            Log($"{buyer.ShownName} compró {bought} {(bought == 1 ? "pan" : "panes")} a {seller.ShownName} por {Currency.Format(spent)}", LogTab.Sales, buyer);
            if (buyerNpc != null)
            {
                buyerNpc.ShowTradeProp(ConsumableKind.Food, 2.2f);
                buyerNpc.Figure?.UseItem();
                ShowBubble(buyerNpc, $"Compré {bought} {(bought == 1 ? "pan" : "panes")} ({Currency.Format(spent)})");
            }
            var sellerNpc = System.Array.Find(npcs, n => n && n.Data == seller);
            if (sellerNpc != null)
            {
                sellerNpc.Figure?.Gesture();
                ShowBubble(sellerNpc, $"¡Pan vendido! (+{Currency.Format(spent)})");
            }
        }
        if (guild.TryBuyMeal(buyer, out int paid) is Resource meal)
        {
            Log($"{buyer.ShownName} tenía hambre y compró {SpanishText.Count(1, meal.Unit, meal.Units)} en el mostrador por {Currency.Format(paid)}", LogTab.Sales, buyer);
            if (buyerNpc != null)
            {
                buyerNpc.ShowTradeProp(ConsumableKind.Food, 2.2f);
                buyerNpc.Figure?.UseItem();
            }
        }
    }

    internal bool TryBuyWheatForNpc(Adventurer cook)
    {
        if (guild == null || cook == null) return false;
        if (!guild.TryBuyWheat(cook, out int bought, out int spent)) return false;
        Log($"{cook.ShownName} compró {bought} {(bought == 1 ? "fardo de trigo" : "fardos de trigo")} en el mostrador por {Currency.Format(spent)}", LogTab.Sales, cook);
        return true;
    }

    internal void FinishNpcCooking(Adventurer cook, int baked)
    {
        if (guild == null || cook == null) return;
        guild.StockFoodShop(cook);
        if (baked > 0)
            Log($"{cook.ShownName} horneó {baked} {(baked == 1 ? "pan" : "panes")} en la fogata", LogTab.Needs, cook);
    }

    // Why the player cannot bake a loaf right now; null when they can.
    string CookBlocker() =>
        guild.PlayerGear.CountResource(NeedsTuning.WheatId) < NeedsTuning.WheatPerBread ? $"Necesitas {NeedsTuning.WheatPerBread} fardos de trigo."
        : guild.CanCook(guild.PlayerAdventurer) ? null : "Sin espacio en la mochila.";

    void CancelPlayerCooking()
    {
        if (!playerCooking) return;
        playerCooking = false;
        playerCookTimer = 0f;
        if (floatingNote == "Cocinando...") gateNoteUntil = 0f;
    }

    void UpdateCampfire(Keyboard keyboard)
    {
        if (building) { CancelPlayerCooking(); return; }
        if (playerCooking)
        {
            if (!player || FlatDistSq(player.transform.position, playerCookSpot) > CampfireReach * CampfireReach)
            {
                CancelPlayerCooking();
                return;
            }
            playerCookTimer += Time.deltaTime;
            floatingNote = "Cocinando...";
            gateNoteUntil = Time.unscaledTime + 0.25f;
            if (playerCookTimer >= (float)NeedsTuning.CookSeconds)
            {
                playerCooking = false;
                playerCookTimer = 0f;
                if (guild.Cook(guild.PlayerAdventurer))
                {
                    ShowFloatingNote("Horneaste un pan.");
                    Save();
                }
                else ShowFloatingNote(CookBlocker()); // the wheat or the room went while baking
            }
            return;
        }
        if (!keyboard.eKey.wasPressedThisFrame || !AtCampfireFacing) return;
        if (CookBlocker() is string blocker)
        {
            ShowFloatingNote(blocker);
            return;
        }
        playerCooking = true;
        playerCookTimer = 0f;
        playerCookSpot = NearestCampfireSpot(player.transform.position);
        floatingNote = "Cocinando...";
        gateNoteUntil = Time.unscaledTime + 0.25f;
    }

    // The narrated report (null if the data had nothing that fits: the plain line above is then all there is), the wall of
    // deeds, a line someone says on the way back in, and the guild's promotion if this mission earned it.
    string Narrate(MissionReport r, IList<AdventurerNpc> npcs, IList<int> levelBefore, IList<Rank> rankBefore, Rank guildRankBefore)
    {
        var m = r.Mission;
        bool success = r.Outcome.Result == MissionResult.Success;
        guild.News.Hear(r, guild.Day);
        Paper.Hear(r);
        if (m.Personal)
        {
            var back = r.Party.Where(a => !r.Outcome.Dead.Contains(a)).ToList(); // each death has its own line
            string personalStory = success || back.Count == 0 ? null
                : back.Count > 1
                    ? $"{Narrator.Names(back)} se cruzaron con un animal salvaje cerca del pueblo y volvieron a medias."
                    : $"{back[0].ShownName} se cruzó con un animal salvaje cerca del pueblo y volvió a medias.";
            if (personalStory != null)
            {
                Log("   " + personalStory, actor: r.Party.Count == 1 ? r.Party[0] : null);
                reports.Add($"{m.Name} · {DisplayText.Of(r.Outcome.Result)}\n{personalStory}");
                if (reports.Count > ReportHistory) reports.RemoveAt(0);
            }
            if (npcs.Count > 0) Say(npcs[0], success ? "good" : "bad", 0.35);
            return personalStory;
        }
        for (int i = 0; i < r.Party.Count; i++)
        {
            var a = r.Party[i];
            if (r.Outcome.Dead.Contains(a)) continue;
            if (a.Rank == rankBefore[i] && a.Level > levelBefore[i]) r.LeveledUp.Add(a);
            if (success && a.ViewerId != null && rankBefore[i] == Rank.F && levelBefore[i] == 1) r.FirstVictory.Add(a);
        }
        ExpectHome(r);
        string story = narrator.Report(r, rng, null);
        if (story != null)
        {
            Log("   " + story, actor: r.Party.Count == 1 ? r.Party[0] : null);
            reports.Add($"{m.Name} · {DisplayText.Of(r.Outcome.Result)}\n{story}");
            if (reports.Count > ReportHistory) reports.RemoveAt(0);
        }

        if (success && m.IsAscension) guild.Record(DeedKind.Ascension, r.Party[0].Rank, $"Primer ascenso a rango {r.Party[0].Rank}: {Narrator.Names(r.Party)}");
        foreach (var f in r.Found)
            if (f.rarity >= Rarity.Legendary) guild.Record(DeedKind.Find, m.Rank, $"{f.who.Name} halló {f.weapon} [{f.rarityName}] en «{m.Name}»");
        foreach (var (who, weapon) in r.Lost) guild.Record(DeedKind.Loss, m.Rank, $"{who.Name} perdió {weapon} en «{m.Name}»");

        if (npcs.Count > 0)
        {
            var speaker = npcs[rng.Next(npcs.Count)];
            if (success && m.IsAscension) Say(speaker, "ascension", 0.6, new Dictionary<string, string> { ["K"] = speaker.Data.Rank.ToString() });
            else Say(speaker, success ? "good" : "bad", 0.35);
        }

        HearMilestones(r, levelBefore, rankBefore);
        if (guild.Rank > guildRankBefore) Promote();
        return story;
    }

    // The siege was fought on a copy of the guild: its report is paid here, once, and saved.
    // Returns those who fell, badly hurt and in bed. heldBack: contracts whose group can no longer leave.
    List<Adventurer> ApplySiegeReturn(List<Mission> heldBack)
    {
        var siege = ArenaBootstrap.ReturningSiege;
        ArenaBootstrap.ReturningSiege = null;
        if (siege == null) return new List<Adventurer>();
        var rankBefore = guild.Rank;
        siege.Apply(guild);
        Log(siege.Defeated
            ? Loc.T($"La horda venció en las puertas: -{SiegeSession.DefeatReputationLoss} de reputación, reparaciones {Currency.Format(siege.GuildRepairCost)}",
                    $"The horde won at the gate: -{SiegeSession.DefeatReputationLoss} reputation, repairs {Currency.Format(siege.GuildRepairCost)}")
            : Loc.T($"¡Pueblo defendido! +{Currency.Format(siege.RewardCopper)}, +{siege.RewardReputation} de reputación, reparaciones {Currency.Format(siege.GuildRepairCost)}",
                    $"Town defended! +{Currency.Format(siege.RewardCopper)}, +{siege.RewardReputation} reputation, repairs {Currency.Format(siege.GuildRepairCost)}"));
        if (guild.Rank > rankBefore) Promote();
        AdvanceOutingTime(siege.Seconds); // the horde is gone: a dawn on the way does not find it at the gate
        foreach (var npc in NpcsThisFrame()) // back while it lasted: what they did out there first, then their wounds
            if (npc && npc.Mission != null && siege.OnTheRoad.Contains(npc.Data.Name) && npc.RemainingMissionSeconds <= 0f)
            {
                ReturnFromMission(npc);
                if (npc && npc.gameObject.activeSelf) npc.Return();
            }
        var laidUp = SiegeDefenceRules.LayUp(guild, siege.Fallen);
        if (laidUp.Count > 0)
        {
            string who = Narrator.Names(laidUp);
            Log(Loc.T($"Caídos en la defensa: {who}. Guardan cama hasta recuperarse", $"Fell in the defence: {who}. They stay in bed until they recover"));
        }
        foreach (var m in heldBack)
            Log(Loc.T($"«{m.Name}» vuelve al tablón: su grupo quedó sin gente para salir", $"“{m.Name}” goes back to the board: its group is too short-handed to leave"));
        if (heldBack.Count > 0) RefreshBoards();
        Save();
        return laidUp;
    }

    // The Crown raises the guild's charter: a log line and a banner with what the new rank unlocks.
    internal void Promote()
    {
        string unlocks = $"mazmorras de la Corona hasta rango {guild.MaxDungeonRank} · préstamo de {Currency.Format(guild.Loan)} al {guild.LoanInterest} %";
        Log($"¡La Corona eleva al gremio a rango {guild.Rank}! Ahora: {unlocks}");
        banner = Loc.T($"¡EL GREMIO ASCIENDE A RANGO {guild.Rank}!\n{unlocks}",
            $"THE GUILD RISES TO RANK {guild.Rank}!\nCrown dungeons up to rank {guild.MaxDungeonRank} · loan of {Currency.Format(guild.Loan)} at {guild.LoanInterest} %");
        bannerUntil = Time.unscaledTime + 8;
    }

    // Hall chatter: a short line over an adventurer's head, now and then (one at a time, at least ChatterGap apart).
    const float ChatterGap = 6f, BubbleTime = 4f, BubbleWidth = 220f, BalloonBubbleWidth = 420f, BubbleScreenMargin = 8f;
    const float BalloonTintSaturation = 0.45f, BalloonTintValue = 1f;
    const int BalloonHueBuckets = 360;
    float nextChatter;
    const double WhyChance = 0.7;
    readonly HashSet<string> saidWhy = new HashSet<string>();
    readonly List<(AdventurerNpc npc, string text, float until, Color tint, float width, bool viewerBalloon)> bubbles = new List<(AdventurerNpc, string, float, Color, float, bool)>();
    readonly List<(Vector3 world, string text, float until)> doorBubbles = new List<(Vector3, string, float)>();

    public string LastKnockAnswer { get; private set; }
    public bool KnockPending => pendingKnockHome != null;

    /// <summary>Returns the currently visible speech bubble text for <paramref name="npc"/>, or null if none is active.</summary>
    public string BubbleTextOf(AdventurerNpc npc)
    {
        if (npc == null) return null;
        for (int i = bubbles.Count - 1; i >= 0; i--)
            if (bubbles[i].npc == npc && Time.time <= bubbles[i].until) return bubbles[i].text;
        return null;
    }

    static Color ViewerBubbleColor(string userId)
    {
        float hue = (SaveFormat.StableHash(userId) % BalloonHueBuckets) / (float)BalloonHueBuckets;
        return Color.HSVToRGB(hue, BalloonTintSaturation, BalloonTintValue);
    }

    void ShowBubble(AdventurerNpc npc, string line, float duration = BubbleTime, Color? tint = null, float width = BubbleWidth, bool viewerBalloon = false)
    {
        if (npc == null || string.IsNullOrEmpty(line)) return;
        bubbles.RemoveAll(b => b.npc == npc);
        bubbles.Add((npc, SpanishText.Polish(line), Time.time + duration, tint ?? Color.white, width, viewerBalloon));
    }

    void ShowDoorBubble(Vector3 world, string line, float duration = BubbleTime)
    {
        if (string.IsNullOrEmpty(line)) return;
        doorBubbles.RemoveAll(b => Vector3.SqrMagnitude(b.world - world) < 0.25f);
        doorBubbles.Add((world, line, Time.time + duration));
    }

    bool Say(AdventurerNpc npc, string moment, double chance = 1, Dictionary<string, string> slots = null)
    {
        if (npc == null || Time.time < nextChatter || rng.NextDouble() >= chance) return false;
        string line = narrator.Chatter(npc.Data.Traits, moment, rng, slots);
        if (line == null) return false;
        ShowBubble(npc, line);
        nextChatter = Time.time + ChatterGap;
        return true;
    }

    // Why it took that contract, in its own words. A line comes back only once the others that fit have been said.
    void SayWhy(AdventurerNpc npc, MissionReason why)
    {
        if (why.Moment == null || Time.time < nextChatter || rng.NextDouble() >= WhyChance) return;
        IList<string> traits = why.Trait != null ? new[] { why.Trait.Id } : npc.Data.Traits;
        var slots = why.Slots();
        string line = narrator.Chatter(traits, why.Moment, rng, slots, saidWhy);
        if (line == null)
        {
            saidWhy.Clear();
            line = narrator.Chatter(traits, why.Moment, rng, slots);
        }
        if (line == null) return;
        saidWhy.Add(line);
        ShowBubble(npc, line);
        nextChatter = Time.time + ChatterGap;
    }

    public ChatTone RollChatTone(Adventurer a, Adventurer b) =>
        guild != null ? guild.RollTone(a, b, rng) : ChatTone.Neutral;

    public void SaySmallTalk(AdventurerNpc npc, ChatTone tone = ChatTone.Neutral, string listener = null) =>
        ShowBubble(npc, SmallTalk.Line(tone, rng, DisplayText.Gendered(npc.Data, "o", "a"), listener, npc.LastMissionName),
            (float)NeedsTuning.ChatLineSeconds);

    // The exchange two adventurers will have (null when none are loaded: the old loose lines are used then).
    // data: the speaker's real slot values ({lugar}, {otro}, {veces}, {falta}, {meta}) for talks about a need or a memory.
    public Conversation PickConversation(Adventurer a, Adventurer b, ChatTone tone, out Dictionary<string, string> data)
    {
        var ctx = new TalkContext(guild, a, b);
        var conv = Conversations.Pick(tone, guild != null ? guild.Affinity(a, b) : 0, DisplayText.Of(a.Class), DisplayText.Of(b.Class), rng, ctx.HasNeed, ctx.HasMemory, ctx.HasSituation);
        data = ctx.DataFor(conv);
        return conv;
    }

    // Class as a lower-case word in the person's gender: guerrero / guerrera, ladrón / ladrona, sanador / sanadora.
    static string ClassWord(Adventurer a)
    {
        string w = DisplayText.Of(a.Class).ToLowerInvariant();
        if (DisplayText.Gendered(a, "o", "a") == "o") return w;
        return w.EndsWith("o") ? w.Substring(0, w.Length - 1) + "a" : w + "a";
    }

    public void SayConversationTurn(AdventurerNpc speaker, Conversation conv, int turn, AdventurerNpc listener, Dictionary<string, string> data = null) =>
        ShowBubble(speaker, Conversations.Turn(conv, turn, DisplayText.Gendered(speaker.Data, "o", "a"), listener.Data.ShownName,
            ClassWord(speaker.Data), ClassWord(listener.Data), data, DisplayText.Gendered(listener.Data, "o", "a")), (float)NeedsTuning.ChatLineSeconds);

    public const double StrollBubbleChance = 0.25, BackBubbleChance = 0.2;

    public void SayStroll(AdventurerNpc npc)
    {
        if (rng.NextDouble() < StrollBubbleChance) ShowBubble(npc, SmallTalk.Stroll(rng, DisplayText.Gendered(npc.Data, "o", "a"), !guild.IsNight && guild.Weather == Weather.Clear));
    }

    public void SayBack(AdventurerNpc npc)
    {
        if (rng.NextDouble() < BackBubbleChance) ShowBubble(npc, SmallTalk.Back(rng, DisplayText.Gendered(npc.Data, "o", "a"), npc.CameBackWell));
    }

    public void Greet(AdventurerNpc npc, string otherName) =>
        ShowBubble(npc, $"¡Ey, {otherName}!");

    public float RollChatDuration() =>
        (float)(NeedsTuning.ChatMinSeconds + rng.NextDouble() * (NeedsTuning.ChatMaxSeconds - NeedsTuning.ChatMinSeconds));

    public bool RollChatLeaveTogether() => rng.NextDouble() < NeedsTuning.ChatLeaveTogetherChance;

    public void LogSocialChatStart(Adventurer a, Adventurer b)
    {
        if (a == null || b == null) return;
        Log($"{a.ShownName} charla con {b.ShownName}", LogTab.Social, a);
        Log($"{b.ShownName} charla con {a.ShownName}", LogTab.Social, b);
    }

    public void LogSocialChatEnd(Adventurer a, Adventurer b, bool together)
    {
        if (a == null || b == null) return;
        string ending = together ? "se van juntos" : "se separan";
        Log($"{a.ShownName} y {b.ShownName} {ending}", LogTab.Social, a);
        Log($"{b.ShownName} y {a.ShownName} {ending}", LogTab.Social, b);
    }

    public void CompleteSocialChat(AdventurerNpc a, AdventurerNpc b, ChatTone tone, bool together)
    {
        if (a == null || b == null) return;
        LogSocialChatEnd(a.Data, b.Data, together);
        ApplyChatAndLogMilestone(a.Data, b.Data, tone, out string moment);
        if (moment == Guild.Couple)
        {
            ShowBubble(a, "¿Quieres salir a pasear conmigo?");
            ShowBubble(b, "¡Sí!");
        }
    }

    public void RecordGatheringChat(AdventurerNpc speaker, AdventurerNpc listener, ChatTone tone)
    {
        if (speaker == null || listener == null) return;
        LogSocialChatStart(speaker.Data, listener.Data);
        speaker.Data.Social = System.Math.Min(NeedsTuning.Full, speaker.Data.Social + NeedsTuning.ChatRestores * 0.25);
        listener.Data.Social = System.Math.Min(NeedsTuning.Full, listener.Data.Social + NeedsTuning.ChatRestores * 0.25);
        ApplyChatAndLogMilestone(speaker.Data, listener.Data, tone, out _);
    }

    void ApplyChatAndLogMilestone(Adventurer a, Adventurer b, ChatTone tone, out string moment)
    {
        moment = guild?.ApplyChat(a, b, tone, rng);
        string milestone = SocialMomentText(moment);
        if (milestone != null)
        {
            Log($"{a.ShownName} y {b.ShownName} {milestone}", LogTab.Social, a);
            Log($"{b.ShownName} y {a.ShownName} {milestone}", LogTab.Social, b);
            if (moment == Guild.Couple) milestones.Add(new Milestone(MilestoneKind.Couple, new[] { a, b }));
        }
    }

    static string SocialMomentText(string moment) => moment switch
    {
        Guild.NewFriends => "se hicieron amigos",
        Guild.NewRivals => "se volvieron rivales",
        Guild.Couple => "ahora son pareja",
        Guild.Breakup => "se separaron",
        _ => null,
    };

    // Read-only view for the PlayMode tests.
    public Guild Guild => guild;
    public int GatheringCount
    {
        get
        {
            int count = 0;
            foreach (var n in NpcsThisFrame())
                if (n.Current == AdventurerNpc.State.Gathering && !n.OnWellTrip && !n.OnCampfireTrip) count++;
            return count;
        }
    }
    public int PartySize => BossMissionRequest is CounterRequest req ? req.Party.Count : party.Count;
    public int CounterQueueCount
    {
        get
        {
            int totalWaiting = party.Count + counterQueue.Count;
            for (int i = 0; i < counterRequests.Count; i++)
            {
                var r = counterRequests[i];
                if (IsMissionRequest(r)) totalWaiting += r.Party.Count;
            }
            return totalWaiting - PartySize;
        }
    }
    // Who stands waiting: a forming party's and each request's leader (members go on with their day), the queue, and the
    // members of approved groups already called to the square.
    public int WaitingCount => (party.Count > 0 ? 1 : 0) + counterQueue.Count
        + counterRequests.Count(r => IsMissionRequest(r) && r.Party.Count > 0)
        + gatheringParties.Sum(g => g.Members.Count(g.Called.Contains));
    public bool PartyClosed => BossMissionRequest != null;
    public bool PartyResisted => BossMissionRequest?.Resisted ?? false;
    public int FormingPartyCount => party.Count;
    public int FormingPartyTarget => partyTarget;
    public bool PartyNoteShown => showPartyNote || (CounterModeActive && BossMissionRequest != null);
    public bool PlotNoteShown => showPlotNote || (CounterModeActive && BossMissionRequest == null && ActivePlotRequest != null);
    public AdventurerNpc PlotAsker => ActivePlotRequest?.Party[0];
    public AdventurerNpc TradeAsker => ActiveTradeRequest?.Party[0];
    public TradeOffer PendingTradeOffer => ActiveTradeRequest?.Offer;
    public bool TradeNoteShown => showTradeNote;
    public Mission PartyMission => BossMissionRequest is CounterRequest req ? req.Mission : (party.Count > 0 ? partyMission : null);
    public Narrator Narrator => narrator;
    public IReadOnlyList<string> Reports => reports;
    public IReadOnlyList<string> LogLinesForTest => log;
    public Vector3 BossPosition => player ? player.transform.position : Vector3.zero;
    public Vector3 BossForward => player ? player.transform.forward : Vector3.forward;
    public AdventurerFigure PlayerFigure => playerFigure;
    public Gait BossGait { get; private set; } = Gait.Trot;
    bool walkToggled; // Z: walk instead of the standard trot
    public event System.Action<string> Logged;

    void OnNeedsEvent(Adventurer a, string text) => Log($"{a.ShownName} {text}", LogTab.Needs, a);

    // tint: the colour of its line in the system box (a find's rarity).
    void Log(string line, LogTab tab = LogTab.Adventures, Adventurer actor = null, Color? tint = null)
    {
        line = SpanishText.Polish(line);
        Logged?.Invoke(line);
        log.Add(line);
        if (log.Count > LogLines) log.RemoveAt(0);
        if (tab is LogTab.Adventures or LogTab.Sales)
        {
            logToasts.Add((line, Time.unscaledTime + LogToastSeconds, tint ?? Color.white));
            if (logToasts.Count > LogToastCount) logToasts.RemoveAt(0);
        }
        activityLog.Add(tab, guild?.Day ?? 0, guild?.Hour ?? Guild.DawnHour, actor?.Name, line);
    }

    const float PanelWidth = 440, TextWidth = 410;
    const float LogPanelWidth = 620, LogTextWidth = 580, LogScrollGutter = 24, LogAllButtonWidth = 70;
    const float DevPanelMaxHeightRatio = 0.7f;
    const float TopHudMargin = 8, HintBottomMargin = 14;
    const float BannerBaseWidth = 520f, BannerMinHeight = 80f, BannerTopMargin = 40f;
    const float FloatingNoteBaseWidth = 480f, FloatingNoteMinHeight = 56f;
    const float NpcSheetBaseWidth = 400f, NpcSheetLabelWidth = 88f, RenameInputHeight = 30f;
    const float NpcSheetCountWidth = 64f; // right-aligned count column of the "Lleva" rows
    const int NpcSheetPackPreviewLimit = 6; // haul rows on the card in the world; the Boss office lists them all
    const float PauseHintWidth = 110, PauseHintHeight = 20;
    const int LogFontSize = 15, ToastFontSize = 12, PauseHintFontSize = 11, BubbleBaseFontSize = 14, ViewerBubbleFontSize = 22, BannerBaseFontSize = 20, NoteHintBaseFontSize = 11;
    static Texture2D hudBoxTex, noteBoxTex, noteButtonTex, noteButtonHoverTex;
    GUIStyle wrap, bubble, viewerBubble, bannerStyle, logStyle, logActorStyle, hudBoxStyle, hudLineStyle, toastStyle, pauseHintStyle, hintStyle;
    GUIStyle noteBoxStyle, noteTitleStyle, noteHeadingStyle, noteTextStyle, noteButtonStyle, noteHintStyle;
    int hudStylesVersion = -1, noteStylesVersion = -1;

    void EnsureHudStyles()
    {
        if (wrap != null && hudStylesVersion == UiTheme.Version) return;
        hudStylesVersion = UiTheme.Version;
        float s = UiTheme.Scale;
        int padH = Mathf.RoundToInt(12f * s);
        int padV = Mathf.RoundToInt(5f * s);
        int bubblePadH = Mathf.RoundToInt(6f * s);
        int bubblePadV = Mathf.RoundToInt(4f * s);

        wrap = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = UiTheme.BodyFontSize };
        bubble = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(BubbleBaseFontSize * s), padding = new RectOffset(bubblePadH, bubblePadH, bubblePadV, bubblePadV) };
        bannerStyle = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(BannerBaseFontSize * s), fontStyle = FontStyle.Bold, padding = new RectOffset(padH, padH, padV, padV) };
        // Viewer balloons read from a stream at 1080p: bigger and bold (the author found 14 too small, 2026-12-03).
        viewerBubble = new GUIStyle(bubble) { fontSize = Mathf.RoundToInt(ViewerBubbleFontSize * s), fontStyle = FontStyle.Bold, padding = new RectOffset(bubblePadH * 2, bubblePadH * 2, bubblePadV * 2, bubblePadV * 2) };
        logStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = Mathf.RoundToInt(LogFontSize * s) };
        logActorStyle = new GUIStyle(GUI.skin.label) { fontSize = UiTheme.BodyFontSize, fontStyle = FontStyle.Bold };
        logActorStyle.normal.textColor = new Color(1f, 0.86f, 0.35f);
        logActorStyle.hover.textColor = Color.white;
        hudBoxStyle = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = UiTheme.BodyFontSize, padding = new RectOffset(padH, padH, padV, padV) };
        hudBoxStyle.normal.background = SolidTex(ref hudBoxTex, new Color(0.06f, 0.06f, 0.08f, 0.72f));
        hudLineStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true, fontSize = UiTheme.BodyFontSize, padding = new RectOffset(0, 0, 1, 1) };
        toastStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = Mathf.RoundToInt(ToastFontSize * s), padding = new RectOffset(0, 0, 1, 1) };
        pauseHintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = Mathf.RoundToInt(PauseHintFontSize * s) };
    }

    void OnGUI()
    {
        if (UiTheme.Skin is GUISkin skin) GUI.skin = skin;
        if (LoadingScreen.Open) return; // no HUD ghosting through the loading screen's fade (pasada 3, n.º 13)
        if (inventoryHost) { DrawInventoryHost(); return; }
        if (showMainMenu || showCreator || showKingdomMenu)
        {
            GUI.depth = PauseGuiDepth;
            if (showCreator) DrawCreator();
            else if (showKingdomMenu) DrawKingdomMenu();
            else DrawMainMenu();
            return;
        }
        if (showPause) GUI.depth = PauseGuiDepth;
        EnsureHudStyles();
        topHudBottomY = TopHudMargin;
        if (!TutorialDialogueVisible)
        {
            DrawBubbles();
            DrawTopHud();
            DrawViewerNotice();
            DrawMessengerLetter();
        }

        float s = UiTheme.Scale;
        if (showOuting || showReports || showWall || showTown)
        {
            float top = Mathf.Min(Mathf.Round(78f * s), Screen.height * 0.16f);
            float bottomReserve = Mathf.Min(Mathf.Round(150f * s), Screen.height * 0.22f);
            float panelW = Mathf.Min(460f * s, Screen.width * 0.42f);
            float maxH = Mathf.Max(160f, Screen.height - top - bottomReserve);
            GUILayout.BeginArea(new Rect(10f, top, panelW, maxH));
            GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(panelW));
            leftPanelScroll = GUILayout.BeginScrollView(leftPanelScroll);
            if (showOuting) DrawOuting();
            else if (showReports) DrawReports();
            else if (showWall) DrawWall();
            else if (showTown) DrawTown();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }
        else if (showLog)
        {
            DrawDevPanel();
        }


        if (banner != null && Time.unscaledTime < bannerUntil)
        {
            float bw = Mathf.Min(Mathf.Round(BannerBaseWidth * s), Screen.width - 24f);
            float bh = Mathf.Min(Mathf.Max(Mathf.Round(BannerMinHeight * s), bannerStyle.CalcHeight(new GUIContent(banner), bw) + bannerStyle.padding.vertical), Screen.height * 0.35f);
            float by = Mathf.Clamp(Mathf.Max(Mathf.Round(BannerTopMargin * s), topHudBottomY + Mathf.Round(NoticeGapBelowHud * s)), 8f, Mathf.Max(8f, Screen.height - bh - 8f));
            GUI.Label(new Rect((Screen.width - bw) * 0.5f, by, bw, bh), banner, bannerStyle);
        }
        if (FloatingNote != null)
        {
            float fw = Mathf.Min(Mathf.Round(FloatingNoteBaseWidth * s), Screen.width - 24f);
            string measuredNote = CoinIcons.TextForMeasure(FloatingNote, bubble.richText);
            float fh = Mathf.Min(Mathf.Max(Mathf.Round(FloatingNoteMinHeight * s), bubble.CalcHeight(new GUIContent(measuredNote), fw) + bubble.padding.vertical), Screen.height * 0.3f);
            float fy = Mathf.Clamp(Screen.height * 0.22f, 8f, Mathf.Max(8f, Screen.height - fh - 8f));
            CoinIcons.Label(new Rect((Screen.width - fw) * 0.5f, fy, fw, fh), FloatingNote, bubble);
        }

        if (!TutorialDialogueVisible)
        {
            DrawNpcSheet();
            DrawLogToasts();
            DrawBottomHint();
            DrawChatPanel();
            DrawTwitchReplyFeed();
        }
        DrawCommandGuide();
        DrawReturnSummary();
        DrawDestinationMap();
        DrawPartyNote();
        DrawPlotNote();
        DrawBossMenu();
        DrawStorageMenu();
        DrawShowcaseMenu();
        DrawTradeNote(); // after the showcase: its button opens that window for the next GUI pass
        DrawInventoryMenu();
        DrawQuickBar();
        DrawFaceGestures();
        DrawShopMenu();
        DrawCounterBar();
        DrawContractsMenu();
        DrawStreamOverlay();
        DrawPanels();
        DrawTavernPrompt();
        DrawStationPrompt();
        DrawPetPrompt();
        DrawWaxStampFlash();
        DrawClassTutorial();
        DrawClassMenu();
        DrawBossTutorial();
        DrawPauseMenu();
    }

    void EnsurePartyNoteStyles()
    {
        if (noteBoxStyle != null && noteStylesVersion == UiTheme.Version) return;
        noteStylesVersion = UiTheme.Version;
        float s = UiTheme.Scale;
        var ink = new Color(0.24f, 0.15f, 0.08f, 1f);
        var mutedInk = new Color(0.42f, 0.30f, 0.18f, 1f);
        noteBoxStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(Mathf.RoundToInt(18f * s), Mathf.RoundToInt(18f * s), Mathf.RoundToInt(14f * s), Mathf.RoundToInt(14f * s)) };
        noteBoxStyle.normal.background = SolidTex(ref noteBoxTex, new Color(0.94f, 0.89f, 0.77f, 0.98f));
        noteTitleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = UiTheme.TitleFontSize, fontStyle = FontStyle.Bold, wordWrap = true };
        noteTitleStyle.normal.textColor = noteTitleStyle.hover.textColor = noteTitleStyle.active.textColor = noteTitleStyle.focused.textColor = ink; // the skin's light hover colour made the text vanish on parchment
        noteHeadingStyle = new GUIStyle(GUI.skin.label) { fontSize = UiTheme.BodyFontSize, fontStyle = FontStyle.Bold, wordWrap = true };
        noteHeadingStyle.normal.textColor = noteHeadingStyle.hover.textColor = noteHeadingStyle.active.textColor = noteHeadingStyle.focused.textColor = ink; // the skin's light hover colour made the text vanish on parchment
        noteTextStyle = new GUIStyle(GUI.skin.label) { fontSize = UiTheme.BodyFontSize, wordWrap = true };
        noteTextStyle.normal.textColor = noteTextStyle.hover.textColor = noteTextStyle.active.textColor = noteTextStyle.focused.textColor = ink; // the skin's light hover colour made the text vanish on parchment
        noteHintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(NoteHintBaseFontSize * s), wordWrap = true };
        noteHintStyle.normal.textColor = noteHintStyle.hover.textColor = noteHintStyle.active.textColor = noteHintStyle.focused.textColor = mutedInk; // the skin's light hover colour made the text vanish on parchment
        noteButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = UiTheme.BodyFontSize, fontStyle = FontStyle.Bold, padding = new RectOffset(Mathf.RoundToInt(10f * s), Mathf.RoundToInt(10f * s), Mathf.RoundToInt(6f * s), Mathf.RoundToInt(6f * s)) };
        noteButtonStyle.normal.background = SolidTex(ref noteButtonTex, new Color(0.84f, 0.75f, 0.58f, 1f));
        noteButtonStyle.hover.background = SolidTex(ref noteButtonHoverTex, new Color(0.77f, 0.66f, 0.48f, 1f));
        noteButtonStyle.active.background = noteButtonStyle.hover.background;
        noteButtonStyle.normal.textColor = ink;
        noteButtonStyle.hover.textColor = ink;
        noteButtonStyle.active.textColor = ink;
    }

    void DrawPartyNote()
    {
        var req = BossMissionRequest;
        if (!showPartyNote || req == null || req.Party.Count == 0 || req.Mission == null) return;
        EnsurePartyNoteStyles();

        HudKit.BeginOverlay();
        DrawRequestPaper(req, out bool approve, out bool waitMore, out bool reject, out bool leave);
        HudKit.EndOverlay();

        if (approve && CanApproveRequest(req)) { ClosePartyNote(); Approve(req, true); }
        else if (waitMore) WaitForOneMore(req);
        else if (reject) { ClosePartyNote(); DisbandParty(req, "rechazado por el Jefe", refused: true, rejected: true); }
        else if (leave) ClosePartyNote();
    }

    void DrawNpcSheet()
    {
        if (inspectedNpc == null || counterMode || showPause || showPartyNote || showPlotNote || showTradeNote || showBossMenu || showStorageMenu || showShowcaseMenu || openShop != null || showContractsMenu) return;
        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round((NpcSheetBaseWidth + 20f) * s), Screen.width - 28f);
        float areaH = Mathf.Max(120f, Screen.height - 32f);
        GUILayout.BeginArea(new Rect(Screen.width - width - SheetMargin, 16f, width, areaH));
        GUILayout.BeginVertical();
        GUILayout.FlexibleSpace();
        npcSheetScroll = GUILayout.BeginScrollView(npcSheetScroll, GUILayout.MaxHeight(areaH));
        DrawAdventurerSheet(inspectedNpc.Data, inspectedNpc);
        GUILayout.EndScrollView();
        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    // Reused by the right-side NPC card and the Boss menu; npc may be null for adventurers away or offline.
    void DrawAdventurerSheet(Adventurer a, AdventurerNpc npc)
    {
        if (a == null) return;
        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(NpcSheetBaseWidth * s), Screen.width - 28f);
        if (showBossMenu) width = Mathf.Min(width, Mathf.Round(SheetWidth * s));
        float labelWidth = Mathf.Round(NpcSheetLabelWidth * s);
        float colGap = Mathf.Round(6f * s);
        float countWidth = Mathf.Round(NpcSheetCountWidth * s);
        GUIStyle body = UiTheme.WindowText;
        Color accent = UiTheme.AccentColor;

        void Row(string label, string value, UiTheme.Tone tone = UiTheme.Tone.Plain) => UiTheme.Fact(label, value, body, labelWidth, tone);
        void Item(string resourceId, string name, int count)
        {
            if (count > 0) // an empty row says nothing and pushed the card off a 720p screen
                UiTheme.ItemRow(GearIcons.OfResource(resourceId), name, $"×{count}", body, countWidth);
        }

        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(width));
        GUILayout.Label(
            Loc.IsEnglish
                ? $"[ Status ] {(npc != null && !showBossMenu ? SeenName(a) : a.ShownName)}"
                : $"[ Estado ] {SpanishText.Polish(npc != null && !showBossMenu ? SeenName(a) : a.ShownName)}",
            UiTheme.WindowTitle); // the office reads the register: always the alias

        // Who it is and what it is doing, first.
        GUILayout.BeginHorizontal();
        UiTheme.Figure(Loc.T("Rango", "Rank"), a.Rank.ToString(),
            Loc.IsEnglish ? $"Lv {a.Level}{(a.IsHero ? " · Hero" : "")}" : $"nivel {a.Level}{(a.IsHero ? " · Héroe" : "")}", body);
        UiTheme.Figure(Loc.T("Plata", "Coin"), Currency.Format(a.Copper), null, body, UiTheme.Tone.Money);
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(4f * s));
        Row(Loc.T("Clase", "Class"), DisplayText.ClassOf(a));
        Row(Loc.T("Ahora", "Activity"), npc != null ? DisplayText.Of(npc.Current) : Loc.T("en el gremio", "in the hall"));
        if (a != guild.PlayerAdventurer) Row(Loc.T("Felicidad", "Morale"), HappinessText(a), HappinessTone(a));
        if (a != guild.PlayerAdventurer && DisplayText.MoodText(guild, a) is string mood) Row(Loc.T("Ánimo", "Mood"), mood);
        if (guild.KnowsGoalOf(a)) Row(Loc.T("Quiere", "Wants"), Goal(a));
        string traits = KnownTraitList(a);
        if (traits != "") Row(Loc.T("Es", "Is"), traits);
        if (GettingToKnow(a) is string more) UiTheme.Note(more, body);

        bool anyJob = false;
        for (int i = 0; i < GatherTuning.JobCount; i++)
            anyJob |= a.JobLevel((GatherJob)i) > GatherTuning.MinLevel;
        if (!anyJob) Row(Loc.T("Oficios", "Gathering"), Loc.T("todos nivel 1", "all level 1"));
        else
        {
            UiTheme.Block(Loc.T("Oficios", "Gathering"), body, accent);
            for (int i = 0; i < GatherTuning.JobCount; i++)
            {
                var job = (GatherJob)i;
                int level = a.JobLevel(job);
                if (level > GatherTuning.MinLevel) Row(DisplayText.Of(job), Loc.IsEnglish ? $"level {level}" : $"nivel {level}");
            }
        }
        if (a.HasMainJob)
        {
            UiTheme.Block(Loc.T("Profesión", "Trades"), body, accent);
            for (int i = 0; i < ShowcaseTuning.MainJobCount; i++)
            {
                var job = (MainJob)i;
                int level = a.MainJobLevel(job);
                if (level > 0) Row(DisplayText.Of(job), Loc.IsEnglish ? $"level {level}" : $"nivel {level}");
            }
        }

        // What it carries: one thing per row, the count in its own column.
        bool isPlayer = a == guild.PlayerAdventurer; // its canteens and bread are in the backpack
        int breadCount = isPlayer ? guild.PlayerGear.CountResource(NeedsTuning.BreadId) : a.Bread;
        int fullCanteens = isPlayer ? guild.PlayerGear.CountResource(ShowcaseTuning.FullCanteenId) : a.Water;
        int emptyCanteens = isPlayer ? guild.PlayerGear.CountResource(ShowcaseTuning.CanteenId) : a.EmptyCanteens;
        UiTheme.Block(Loc.T("Lleva", "Carrying"), body, accent);
        Row(Loc.T("Arma", "Weapon"), WeaponName(a));
        var worn = (isPlayer ? guild.PlayerGear.Armour : a.Armour).Where(p => p != null).ToList();
        Row(Loc.T("Armadura", "Armour"), worn.Count > 0 ? string.Join(", ", worn.ConvertAll(GearText.Name)) : Loc.T("ninguna", "none"));
        Item(NeedsTuning.BreadId, Loc.T("Panes", "Loaves"), breadCount);
        Item(ShowcaseTuning.FullCanteenId, Loc.T("Cantimploras llenas", "Full canteens"), fullCanteens);
        Item(ShowcaseTuning.CanteenId, Loc.T("Cantimploras vacías", "Empty canteens"), emptyCanteens);
        Item(Guild.PotionId, Loc.T("Pociones", "Potions"), a.Potions);
        Item(Guild.AntidoteId, Loc.T("Antídotos", "Antidotes"), a.Antidotes);
        if (a.MainJobLevel(MainJob.Cook) > 0)
            Item(NeedsTuning.WheatId, Loc.T("Trigo", "Wheat"), isPlayer ? guild.PlayerGear.CountResource(NeedsTuning.WheatId) : a.Wheat);
        if (a.BigPack)
            UiTheme.ItemRow(GearIcons.OfResource(Guild.BigPackId), Loc.T("Mochila grande", "Large backpack"), "", body, countWidth);
        var packed = a.Pack.Where(pair => pair.Value > 0).OrderByDescending(pair => pair.Value).ToList();
        int packShown = showBossMenu ? packed.Count : Mathf.Min(packed.Count, NpcSheetPackPreviewLimit);
        for (int i = 0; i < packShown; i++)
        {
            string resName = ResourceText.Name(guild, packed[i].Key, plural: packed[i].Value != 1);
            Item(packed[i].Key, !string.IsNullOrEmpty(resName) ? Capital(resName) : packed[i].Key, packed[i].Value);
        }
        if (packed.Count > packShown)
            UiTheme.Note(Loc.IsEnglish ? $"and {packed.Count - packShown} more" : $"y {packed.Count - packShown} más", body);

        var home = guild.HomeOf(a);
        var shop = guild.ShopOf(a);
        if (home == null && shop == null) Row(Loc.T("Casa", "Home"), Loc.T("ninguna · sin tienda", "none · no shop"));
        else UiTheme.Block(Loc.T("Casa y tienda", "Home & Shop"), body, accent);
        if (home != null || shop != null)
            Row(Loc.T("Casa", "Home"), home == null ? Loc.T("ninguna", "none")
                : (Loc.IsEnglish
                    ? $"plot {home.Plot + 1} · {DisplayText.Of(home.Stage)}{(home.Building ? " · under construction" : "")}"
                    : $"parcela {home.Plot + 1} · {DisplayText.Of(home.Stage)}{(home.Building ? " · en obra" : "")}"));
        if (home != null)
        {
            if (!home.Building && guild.NextStage(home) is HomeStage)
                Row(Loc.T("Siguiente", "Next stage"), NextStageCostText(home));
            Row(Loc.T("Baúl", "Chest"), Loc.IsEnglish
                ? $"{home.Chest.Values.Sum()}/{Guild.HomeChestCapacity} · weapons {home.Weapons.Count}/{Guild.HomeSpareWeapons}"
                : $"{home.Chest.Values.Sum()}/{Guild.HomeChestCapacity} · armas {home.Weapons.Count}/{Guild.HomeSpareWeapons}");
        }
        if (home != null || shop != null)
            Row(Loc.T("Tienda", "Shop"), shop == null ? Loc.T("ninguna", "none")
                : (Loc.IsEnglish
                    ? $"{DisplayText.Of(shop.Trade)} · plot {shop.Plot + 1}"
                    : $"{DisplayText.Of(shop.Trade)} · parcela {shop.Plot + 1}"));
        if (shop != null)
        {
            Row(Loc.T("Depósito", "Stockroom"), $"{shop.ShopStock.Values.Sum()}/{Guild.ShopStockCap}");
            Row(Loc.T("A la venta", "For sale"), shop.ShopForSale.Values.Sum().ToString());
            Row(Loc.T("Armas", "Weapons"), $"{shop.Weapons.Count}/{Guild.ShopDepositWeapons}");
            if (Guild.ArmourRecipes.Any(r => r.Job == Guild.JobOf(shop.Trade)))
                Row(Loc.T("Armaduras", "Armour"), $"{shop.Armour.Count}/{ArmourCraftTuning.ShopDeposit}");
            if (shop.Trade == Trade.Smith)
                Row(Loc.T("Chatarra", "Scrap"), $"{shop.Scrap.Count}/{Guild.ScrapCapacity}");
        }

        var partner = guild.PartnerOf(a);
        var friends = guild.FriendsOf(a).Take(4).Select(x => x.ShownName).ToList();
        var rivals = guild.RivalsOf(a).Take(4).Select(x => x.ShownName).ToList();
        if (partner == null && friends.Count == 0 && rivals.Count == 0) Row(Loc.T("Vínculos", "Bonds"), Loc.T("ninguno", "none"));
        else
        {
            UiTheme.Block(Loc.T("Vínculos", "Bonds"), body, accent);
            if (partner != null)
                Row(Loc.T("Pareja", "Partner"), Loc.IsEnglish ? partner.ShownName : SpanishText.Polish(partner.ShownName));
            Row(Loc.T("Amigos", "Friends"), friends.Count > 0 ? string.Join(", ", friends) : Loc.T("ninguno", "none"));
            Row(Loc.T("Rivales", "Rivals"), rivals.Count > 0 ? string.Join(", ", rivals) : Loc.T("ninguno", "none"));
        }

        GUILayout.Space(Mathf.Round(6f * s));
        float actionBtnH = Mathf.Round(DevTabButtonHeight * s);
        if (npc != null && !npc.PlayerAvatar)
        {
            if (!showBossMenu && CanShakeHands(npc))
            {
                if (UiTheme.FitButton(Loc.T("Estrechar la mano", "Shake hands"), UiTheme.Button, actionBtnH))
                    ShakeHandsWith(npc);
                GUILayout.Space(Mathf.Round(4f * s));
            }
            if (UiTheme.FitButton(Loc.T("Invitar al grupo", "Invite to party"), UiTheme.Button, actionBtnH))
                InviteToGroup(npc);
            GUILayout.Space(Mathf.Round(4f * s));
            string breadPriceText = Currency.Format(NeedsTuning.BreadPrice);
            // Hand to hand, so only from the card in the world. Both are decided before either button changes the bread (IMGUI layout).
            bool offerShown = !showBossMenu && !isPlayer && guild.PlayerGear.CountResource(NeedsTuning.BreadId) > 0;
            bool buyShown = !showBossMenu && AdventurerMode && !isPlayer && a.MainJobLevel(MainJob.Cook) > 0 && a.Bread > NeedsTuning.CookKeepBread;
            if (offerShown)
            {
                bool canOffer = a.Bread < NeedsTuning.CarryBread && a.Copper >= NeedsTuning.BreadPrice;
                string offerLabel = Loc.IsEnglish ? $"Offer bread ({breadPriceText})" : $"Ofrecer pan ({breadPriceText})";
                bool prevEnabled = GUI.enabled;
                GUI.enabled = canOffer;
                if (UiTheme.FitButton(offerLabel, canOffer ? UiTheme.Button : UiTheme.ButtonOff, actionBtnH) && guild.PlayerOffersBread(a))
                {
                    string seller = AdventurerMode ? $"a {guild.PlayerAdventurer.ShownName}" : "al Jefe";
                    Log($"{a.ShownName} compró 1 pan {seller} por {breadPriceText}", LogTab.Sales, a);
                    Save();
                }
                GUI.enabled = prevEnabled;
                if (!canOffer)
                    UiTheme.Note(a.Bread >= NeedsTuning.CarryBread
                        ? Loc.T("No se puede ofrecer: ya lleva pan", "Cannot offer: already carrying bread")
                        : Loc.T("No se puede ofrecer: no tiene cobre", "Cannot offer: not enough copper"), body);
                GUILayout.Space(Mathf.Round(4f * s));
            }
            if (buyShown)
            {
                bool canBuy = guild.PlayerAdventurer.Copper >= NeedsTuning.BreadPrice && guild.PlayerGear.RoomFor(NeedsTuning.BreadId) >= 1;
                string buyLabel = Loc.IsEnglish ? $"Buy bread ({breadPriceText})" : $"Comprar pan ({breadPriceText})";
                bool prevEnabled = GUI.enabled;
                GUI.enabled = canBuy;
                if (UiTheme.FitButton(buyLabel, canBuy ? UiTheme.Button : UiTheme.ButtonOff, actionBtnH) && guild.PlayerAsksBread(a))
                {
                    Log($"{guild.PlayerAdventurer.ShownName} compró 1 pan a {a.ShownName} por {breadPriceText}", LogTab.Sales, guild.PlayerAdventurer);
                    Save();
                }
                GUI.enabled = prevEnabled;
                if (!canBuy)
                    UiTheme.Note(guild.PlayerAdventurer.Copper < NeedsTuning.BreadPrice
                        ? Loc.T("No se puede comprar: no tienes cobre", "Cannot buy: not enough copper")
                        : Loc.T("No se puede comprar: no tienes espacio", "Cannot buy: backpack full"), body);
                GUILayout.Space(Mathf.Round(4f * s));
            }
            var potionRes = guild.Story?.FindResource(Guild.PotionId);
            int potionPrice = potionRes != null ? Guild.ShopSellPrice(potionRes) : 0;
            string potionPriceText = Currency.Format(potionPrice);
            bool offerPotionShown = !showBossMenu && !isPlayer && potionPrice > 0 && guild.PlayerGear.CountResource(Guild.PotionId) > 0;
            bool buyPotionShown = !showBossMenu && AdventurerMode && !isPlayer && potionPrice > 0 && a.MainJobLevel(MainJob.Alchemist) > 0 && a.Potions > Guild.AlchemistKeepPotions;
            if (offerPotionShown)
            {
                bool canOffer = a.Potions < Guild.CarryPotions && a.Copper >= potionPrice;
                string offerLabel = Loc.IsEnglish ? $"Offer potion ({potionPriceText})" : $"Ofrecer poción ({potionPriceText})";
                bool prevEnabled = GUI.enabled;
                GUI.enabled = canOffer;
                if (UiTheme.FitButton(offerLabel, canOffer ? UiTheme.Button : UiTheme.ButtonOff, actionBtnH) && guild.PlayerOffersPotion(a, Guild.PotionId))
                {
                    string seller = AdventurerMode ? $"a {guild.PlayerAdventurer.ShownName}" : "al Jefe";
                    Log($"{a.ShownName} compró 1 poción menor {seller} por {potionPriceText}", LogTab.Sales, a);
                    Save();
                }
                GUI.enabled = prevEnabled;
                if (!canOffer)
                    UiTheme.Note(a.Potions >= Guild.CarryPotions
                        ? Loc.T("No se puede ofrecer: ya lleva pociones", "Cannot offer: already carrying potions")
                        : Loc.T("No se puede ofrecer: no tiene cobre", "Cannot offer: not enough copper"), body);
                GUILayout.Space(Mathf.Round(4f * s));
            }
            if (buyPotionShown)
            {
                bool canBuy = guild.PlayerAdventurer.Copper >= potionPrice && guild.PlayerGear.RoomFor(Guild.PotionId) >= 1;
                string buyLabel = Loc.IsEnglish ? $"Buy potion ({potionPriceText})" : $"Comprar poción ({potionPriceText})";
                bool prevEnabled = GUI.enabled;
                GUI.enabled = canBuy;
                if (UiTheme.FitButton(buyLabel, canBuy ? UiTheme.Button : UiTheme.ButtonOff, actionBtnH) && guild.PlayerAsksPotion(a, Guild.PotionId))
                {
                    Log($"{guild.PlayerAdventurer.ShownName} compró 1 poción menor a {a.ShownName} por {potionPriceText}", LogTab.Sales, guild.PlayerAdventurer);
                    Save();
                }
                GUI.enabled = prevEnabled;
                if (!canBuy)
                    UiTheme.Note(guild.PlayerAdventurer.Copper < potionPrice
                        ? Loc.T("No se puede comprar: no tienes cobre", "Cannot buy: not enough copper")
                        : Loc.T("No se puede comprar: no tienes espacio", "Cannot buy: backpack full"), body);
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }
        GUILayout.BeginHorizontal();
        UiTheme.FitButton(Loc.T("Llamar", "Call"), UiTheme.ButtonOff, actionBtnH);
        GUILayout.Space(colGap);
        UiTheme.FitButton(Loc.T("Inventario", "Inventory"), UiTheme.ButtonOff, actionBtnH);
        GUILayout.Space(colGap);
        bool canTalk = npc != null && !npc.PlayerAvatar;
        if (UiTheme.FitButton(Loc.T("Hablar (T)", "Talk (T)"), canTalk ? UiTheme.Button : UiTheme.ButtonOff, actionBtnH) && canTalk) TalkWith(npc);
        GUILayout.EndHorizontal();
        UiTheme.Note(Loc.T("Llamar e Inventario: bloqueados", "Call & Inventory: locked"), body);

        bool canModerate = BossRole && Guild.IsChatViewer(a);
        bool doRemove = false;
        if (canModerate)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            if (renamingAdventurer == a)
            {
                var e = Event.current;
                bool enter = e.type == EventType.KeyDown
                    && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                    && GUI.GetNameOfFocusedControl() == "rename_viewer";
                float inputH = Mathf.Round(RenameInputHeight * s);
                GUI.SetNextControlName("rename_viewer");
                renameInput = GUILayout.TextField(renameInput ?? "", ChatCommands.MaxNameLength, UiTheme.Window, GUILayout.Height(inputH));
                if (focusRename) { GUI.FocusControl("rename_viewer"); focusRename = false; }
                GUILayout.Space(Mathf.Round(3f * s));
                GUILayout.BeginHorizontal();
                bool accept = UiTheme.FitButton(Loc.T("Aceptar", "Confirm"), UiTheme.Button, actionBtnH);
                GUILayout.Space(colGap);
                bool cancelRename = UiTheme.FitButton(Loc.T("Cancelar", "Cancel"), UiTheme.Button, actionBtnH);
                GUILayout.EndHorizontal();
                if (!string.IsNullOrEmpty(renameError))
                {
                    Color prevCol = GUI.contentColor;
                    GUI.contentColor = UiTheme.WarningColor;
                    GUILayout.Label(renameError, UiTheme.WindowSmall);
                    GUI.contentColor = prevCol;
                }
                if (cancelRename) CloseRenameInput();
                else if (accept || enter)
                {
                    if (TryRenameViewer(a, renameInput, out string err)) CloseRenameInput();
                    else renameError = err;
                }
                if (enter) e.Use();
            }
            else
            {
                GUILayout.BeginHorizontal();
                if (UiTheme.FitButton(Loc.T("Renombrar", "Rename"), UiTheme.Button, actionBtnH))
                    StartRenameViewer(a);
                GUILayout.Space(colGap);
                bool confirming = confirmRemoveAdventurer == a;
                Color prevCol = GUI.contentColor;
                if (confirming) GUI.contentColor = UiTheme.WarningColor;
                if (UiTheme.FitButton(confirming ? Loc.T("Confirmar quitar", "Confirm remove") : Loc.T("Quitar del gremio", "Dismiss from guild"), UiTheme.Button, actionBtnH))
                {
                    if (!confirming)
                    {
                        confirmRemoveAdventurer = a;
                        HudKit.Settle(); // the question is read before it is answered
                    }
                    else if (!HudKit.Settling) doRemove = true;
                }
                GUI.contentColor = prevCol;
                GUILayout.EndHorizontal();
            }
        }

        if (inspectedNpc != null && npc == inspectedNpc)
        {
            GUILayout.Space(Mathf.Round(4f * s));
            float minKeyW = Mathf.Round(22f * s);
            float gap = Mathf.Round(5f * s);
            var rContent = new GUIContent("R");
            Vector2 rSize = UiTheme.KeyCap.CalcSize(rContent);
            float rW = Mathf.Max(minKeyW, Mathf.Ceil(rSize.x) + 2f);
            var eContent = new GUIContent("E");
            Vector2 eSize = UiTheme.KeyCap.CalcSize(eContent);
            float eW = Mathf.Max(minKeyW, Mathf.Ceil(eSize.x) + 2f);
            var oContent = new GUIContent(Loc.T("o", "or"));
            Vector2 oSize = UiTheme.WindowSmall.CalcSize(oContent);
            var escContent = new GUIContent("Esc");
            Vector2 escSize = UiTheme.KeyCap.CalcSize(escContent);
            float escW = Mathf.Max(minKeyW, Mathf.Ceil(escSize.x) + 2f);
            float rowH = Mathf.Max(Mathf.Ceil(rSize.y), Mathf.Max(Mathf.Ceil(eSize.y), Mathf.Ceil(escSize.y)));

            GUILayout.BeginHorizontal();
            if (CanShakeHands(npc))
            {
                var fContent = new GUIContent("F");
                GUILayout.Label(fContent, UiTheme.KeyCap, GUILayout.Width(Mathf.Max(minKeyW, Mathf.Ceil(UiTheme.KeyCap.CalcSize(fContent).x) + 2f)), GUILayout.Height(rowH));
                GUILayout.Space(gap);
                GUILayout.Label(Loc.T("dar la mano   ", "shake hands   "), UiTheme.WindowSmall, GUILayout.Height(rowH));
            }
            GUILayout.Label(rContent, UiTheme.KeyCap, GUILayout.Width(rW), GUILayout.Height(rowH));
            GUILayout.Space(gap);
            GUILayout.Label(Loc.T("invitar   ", "invite   "), UiTheme.WindowSmall, GUILayout.Height(rowH));
            GUILayout.Label(eContent, UiTheme.KeyCap, GUILayout.Width(eW), GUILayout.Height(rowH));
            GUILayout.Space(gap);
            GUILayout.Label(oContent, UiTheme.WindowSmall, GUILayout.Width(Mathf.Ceil(oSize.x) + 2f), GUILayout.Height(rowH));
            GUILayout.Space(gap);
            GUILayout.Label(escContent, UiTheme.KeyCap, GUILayout.Width(escW), GUILayout.Height(rowH));
            GUILayout.Space(gap);
            GUILayout.Label(Loc.T("cerrar", "close"), UiTheme.WindowSmall, GUILayout.Height(rowH));
            GUILayout.EndHorizontal();

            if (canModerate)
            {
                GUILayout.Space(Mathf.Round(3f * s));
                var nContent = new GUIContent("N");
                Vector2 nSize = UiTheme.KeyCap.CalcSize(nContent);
                float nW = Mathf.Max(minKeyW, Mathf.Ceil(nSize.x) + 2f);
                var xContent = new GUIContent("X");
                Vector2 xSize = UiTheme.KeyCap.CalcSize(xContent);
                float xW = Mathf.Max(minKeyW, Mathf.Ceil(xSize.x) + 2f);
                float modRowH = Mathf.Max(Mathf.Ceil(nSize.y), Mathf.Ceil(xSize.y));
                GUILayout.BeginHorizontal();
                GUILayout.Label(nContent, UiTheme.KeyCap, GUILayout.Width(nW), GUILayout.Height(modRowH));
                GUILayout.Space(gap);
                GUILayout.Label(Loc.T("renombrar   ", "rename   "), UiTheme.WindowSmall, GUILayout.Height(modRowH));
                GUILayout.Label(xContent, UiTheme.KeyCap, GUILayout.Width(xW), GUILayout.Height(modRowH));
                GUILayout.Space(gap);
                GUILayout.Label(confirmRemoveAdventurer == a ? Loc.T("confirmar quitar", "confirm remove") : Loc.T("quitar", "remove"), UiTheme.WindowSmall, GUILayout.Height(modRowH));
                GUILayout.EndHorizontal();
            }
        }
        GUILayout.EndVertical();

        if (doRemove)
        {
            confirmRemoveAdventurer = null;
            RemoveViewerFromGuild(a);
        }
    }

    string Goal(Adventurer a)
    {
        if (a.Drive.Goal is not (GoalKind.None or GoalKind.Home)) return DisplayText.GoalText(guild, a);
        var home = guild.HomeOf(a);
        if (home == null)
        {
            bool freeBusiness = Guild.IsMerchant(a) && guild.ShopOf(a) == null && guild.BusinessPlots.Any(id => !guild.PlotTaken(id));
            return freeBusiness ? Loc.T("ahorrar para una tienda", "saving up for a shop") : Loc.T("ahorrar para una parcela", "saving up for a plot");
        }
        if (home.Building) return home.Finished
            ? (Loc.IsEnglish ? $"upgrading home to {DisplayText.Of(home.Stage + 1)}" : $"mejorar su casa a {DisplayText.Of(home.Stage + 1)}")
            : Loc.T("terminar su casa", "finishing home");
        if (!home.Finished && guild.NextStage(home) is HomeStage next)
        {
            var (woodNeed, stoneNeed) = Guild.MaterialsFor(next);
            int wood = guild.Owned(a, Guild.WoodId), stone = guild.Owned(a, Guild.StoneId);
            int fee = guild.WorkerFee(PlotPriceFactor(home.Plot));
            var mats = new List<string>();
            if (woodNeed > 0) mats.Add(Loc.IsEnglish ? $"wood {wood}/{woodNeed}" : $"madera {wood}/{woodNeed}");
            if (stoneNeed > 0) mats.Add(Loc.IsEnglish ? $"stone {stone}/{stoneNeed}" : $"piedra {stone}/{stoneNeed}");
            return Loc.IsEnglish
                ? $"gathering materials for {DisplayText.Of(next)} ({string.Join(", ", mats)}; workers {Currency.Format(fee)})"
                : $"juntar materiales para {DisplayText.Of(next)} ({string.Join(", ", mats)}; obreros {Currency.Format(fee)})";
        }
        if (a.CanAscend) return Loc.T("prepararse para el ascenso", "preparing for ascension");
        if (a.Level >= BossXp.MaxLevel) return Loc.T("mantenerse en lo más alto", "staying at the very top"); // no higher level is open
        if (a.Level >= a.LevelCap) return Loc.T("volver a intentar el ascenso", "trying the ascension again"); // failed: some missions first
        return Loc.T("subir de nivel", "levelling up");
    }

    readonly List<(string key, string label)> actionRows = new List<(string, string)>();

    bool ActionTarget(out string title, List<(string key, string label)> rows)
    {
        title = null;
        rows.Clear();
        if (SeatBodyPlaced) return SeatActionTarget(ref title, rows);
        if (AtClassCrystal)
        {
            title = Loc.T("Cristal de vocación", "Vocation Crystal");
            rows.Add(("E", Loc.T("Verificar tu clase", "Verify your class")));
            return true;
        }
        if (NearGate())
        {
            title = Loc.T("Portón del pueblo", "Town Gate");
            if (GateOpen)
            {
                if (PreparedOuting != null)
                    rows.Add(("W", Loc.IsEnglish
                        ? $"Walk through threshold to depart ({PreparedOuting.Mission.Name})"
                        : $"Cruzar el umbral para partir ({PreparedOuting.Mission.Name})"));
                else
                {
                    if (BossRole)
                        rows.Add(("O", Loc.T("Elegir mazmorra o encargo para salir en persona", "Choose a dungeon or errand to head out")));
                    rows.Add(("W", Loc.T("Cruzar el umbral para abrir el mapa de destinos", "Walk through threshold to open destination map")));
                }
            }
            rows.Add(("E", GateOpen ? Loc.T("Cerrar hojas del portón", "Close gate doors") : Loc.T("Abrir hojas del portón", "Open gate doors")));
            return true; // no locked "talk to the guard" row: it read as a contradiction under the open/close action
        }
        if (BossRole && AtCounterFacing)
        {
            title = Loc.T("Mostrador", "Counter");
            rows.Add(("E", Loc.T("Ponerse al mostrador", "Step behind counter")));
            if (guild.SaleValue > 0)
                rows.Add(("C", Loc.T("Vender recursos a la Corona", "Sell resources to the Crown")));
            rows.Add((null, Loc.T("Tocar la campana", "Ring the bell")));
            return true;
        }
        if (BossRole && AtStorage)
        {
            title = Loc.T("Almacén del gremio", "Guild Storage");
            rows.Add(("E", Loc.T("Abrir almacén", "Open storage")));
            return true;
        }
        if (AtShopCounterFacing)
        {
            title = Loc.T("Tienda del gremio", "Guild Shop");
            rows.Add(("E", BossRole && ArrivedTradeRequest is CounterRequest trade
                ? (Loc.IsEnglish ? $"Serve {trade.Party[0].Data.ShownName}" : $"Atender a {trade.Party[0].Data.ShownName}")
                : Loc.T("Abrir mostrador", "Open counter")));
            return true;
        }
        if (AdventurerMode && AtStorage)
        {
            title = Loc.T("Taller", "Workshop");
            rows.Add(("E", Loc.T("Fundir y fabricar", "Smelt & craft")));
            return true;
        }
        if (AtMailbox)
        {
            title = Loc.T("Buzón del gremio", "Guild Mailbox");
            int unread = UnreadLetterCount();
            string unreadLabel = Loc.IsEnglish
                ? (unread == 1 ? "1 new letter" : $"{unread} new letters")
                : (unread == 1 ? "1 carta nueva" : $"{unread} cartas nuevas");
            rows.Add(("E", Loc.IsEnglish ? $"Check mailbox ({unreadLabel})" : $"Revisar el buzón ({unreadLabel})"));
            return true;
        }
        if (AtMissionBoard)
        {
            title = Loc.T("Tablón de contratos", "Contract Board");
            rows.Add(("E", Loc.T("Ver los contratos del tablón", "View board contracts")));
            return true;
        }
        switch (NearestTownInteractable(out var shop, out var doorHome))
        {
            case TownInteractableKind.Shop:
                title = Loc.IsEnglish ? $"{shop.Owner.ShownName}'s Shop" : $"Tienda de {shop.Owner.ShownName}";
                rows.Add(("E", Loc.T("Entrar", "Browse shop")));
                rows.Add((null, Loc.T("Preguntar precios", "Ask prices")));
                return true;
            case TownInteractableKind.HouseDoor:
                title = doorHome.Owner == null
                    ? Loc.T("Casa vacía", "Empty house")
                    : doorHome.Owner.WorldName is string resident
                        ? (Loc.IsEnglish ? $"{resident}'s House" : $"Casa de {resident}")
                        : Loc.T("Casa de alguien que no conoces", "Stranger's house");
                rows.Add(("E", houseDoors[doorHome].TargetOpen ? Loc.T("Cerrar la puerta", "Close door")
                    : permittedHouses.Contains(doorHome) ? Loc.T("Abrir la puerta", "Open door")
                    : Loc.T("Tocar la puerta", "Knock on door")));
                rows.Add((null, Loc.T("Espiar por la ventana", "Peek through window")));
                rows.Add((null, Loc.T("Cerrar con llave", "Lock door")));
                return true;
        }
        if (AtSummoningCircle && !AtClassCrystal)
        {
            title = Loc.T("Círculo de invocación", "Summoning Circle");
            int left = guild.NpcPlacesLeft;
            rows.Add(ArrivalsOnHold ? (null, ArrivalsOnHoldNote()) : left > 0
                ? ("E", Loc.IsEnglish ? $"Summon reincarnated ({left} left)" : $"Invocar reencarnado (quedan {left})")
                : (null, NoNpcPlaceNote()));
            return true;
        }
        if (AtWell)
        {
            title = Loc.T("Pozo de la plaza", "Square Well");
            rows.Add(("E", Loc.T("Llenar cantimploras", "Refill canteens")));
            return true;
        }
        if (AtCampfireFacing)
        {
            title = Loc.T("Fogata", "Campfire");
            rows.Add(("E", Loc.T("Cocinar pan", "Bake bread")));
            return true;
        }
        if (AtAlchemyFacing)
        {
            title = Loc.T("Mesa de alquimia", "Alchemy Bench");
            rows.Add(("E", Loc.T("Preparar pociones", "Brew potions")));
            return true;
        }
        if (HallDoorInReach())
        {
            title = Loc.T("Puerta del gremio", "Guild Door");
            rows.Add(("E", guild.HallDoorClosed ? Loc.T("Abrir la puerta", "Open door") : Loc.T("Cerrar la puerta", "Close door")));
            return true;
        }
        if (inspectedNpc == null && LookedAtNpc() is AdventurerNpc target)
        {
            title = SeenName(target.Data);
            rows.Add(("E", CanShakeHands(target)
                ? Loc.T("Ver estado y estrechar la mano", "Inspect & shake hands")
                : Loc.T("Ver estado", "Inspect")));
            rows.Add(("R", Loc.T("Invitar al grupo", "Invite to party")));
            rows.Add(("T", Loc.T("Hablar", "Talk")));
            rows.Add((null, Loc.T("Invitar a un trago", "Buy a drink")));
            return true;
        }
        return inspectedNpc == null && SeatActionTarget(ref title, rows); // with a card open E closes it
    }

    void DrawBottomHint()
    {
        if (counterMode || showPartyNote || showPlotNote || showTradeNote || showBossMenu || showStorageMenu || showShowcaseMenu || openShop != null || showContractsMenu || showClassMenu || TutorialDialogueShown || MapOpen || ReturnSummaryOpen) return;
        float s = UiTheme.Scale;
        if (building)
        {
            DrawBuildMenu();
            return;
        }

        DrawActionHint();
    }

    void DrawReports()
    {
        float panelW = Mathf.Min(460f * UiTheme.Scale, Screen.width * 0.42f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        GUILayout.Label(Loc.T("Últimos partes", "Latest Reports"), UiTheme.WindowTitle, GUILayout.Width(textW));
        if (reports.Count == 0) GUILayout.Label(Loc.T("Nadie volvió de una misión desde que abriste la partida.", "Nobody has returned from a contract since you opened this game."), UiTheme.WindowText, GUILayout.Width(textW));
        for (int i = reports.Count - 1; i >= 0; i--) GUILayout.Label(reports[i], UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(Loc.T("L: cerrar", "L: close"), UiTheme.WindowSmall, GUILayout.Width(textW));
    }

    void DrawWall()
    {
        float panelW = Mathf.Min(460f * UiTheme.Scale, Screen.width * 0.42f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        GUILayout.Label(Loc.T("Muro de hazañas", "Wall of Deeds"), UiTheme.WindowTitle, GUILayout.Width(textW));
        if (guild.Deeds.Count == 0) GUILayout.Label(Loc.T("Nada todavía: aquí quedan los primeros ascensos, los hallazgos legendarios y las armas perdidas.", "Nothing yet — first ascensions, major finds, and fallen blades are recorded here."), UiTheme.WindowText, GUILayout.Width(textW));
        for (int i = guild.Deeds.Count - 1; i >= 0; i--) GUILayout.Label("· " + guild.Deeds[i].Text, UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(Loc.T("M: cerrar", "M: close"), UiTheme.WindowSmall, GUILayout.Width(textW));
    }

    bool LogPanelOpen(Keyboard keyboard)
    {
        bool toggleable = showLog || (!OtherGuildMenuOpen && !showFaceGestures); // never opened over another menu
        if (keyboard.f3Key.wasPressedThisFrame && keyboard.shiftKey.isPressed && toggleable)
        {
            if (showLog) CloseLogPanel();
            else OpenLogPanel();
            return true;
        }
        if (keyboard.gKey.wasPressedThisFrame && toggleable)
        {
            if (showLog && devTab == DevTab.Log) CloseLogPanel();
            else OpenLogPanel(DevTab.Log);
            return true;
        }
        if (!showLog) return false;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseLogPanel();
            return true;
        }
        ReceptionKeys(keyboard);
        if (devTab == DevTab.Log)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame)
                SelectLogTab((LogTab)(((int)logTab + LogTabNames.Length - 1) % LogTabNames.Length));
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
                SelectLogTab((LogTab)(((int)logTab + 1) % LogTabNames.Length));
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) SelectLogTab(LogTab.Adventures);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) SelectLogTab(LogTab.Needs);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) SelectLogTab(LogTab.Social);
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) SelectLogTab(LogTab.Deaths);
            else if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) SelectLogTab(LogTab.Sales);
            else if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame) SelectLogTab(LogTab.Town);
        }
        return true;
    }

    void SelectLogTab(LogTab tab)
    {
        if (logTab == tab) return;
        logTab = tab;
        logScroll = Vector2.zero;
    }

    void OpenLogPanel(DevTab? tab = null)
    {
        if (tab is DevTab chosen) devTab = chosen;
        showLog = true;
        showReports = showWall = showTown = false;
        if (building) SetBuildMode(false);
        logScroll = Vector2.zero;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseLogPanel()
    {
        showLog = false;
        Cursor.lockState = chatOpen || OtherGuildMenuOpen || showFaceGestures ? CursorLockMode.None : CursorLockMode.Locked;
    }

    const float DevTabButtonHeight = 28f;

    void DrawDevPanel()
    {
        float s = UiTheme.Scale;
        float top = Mathf.Min(Mathf.Round(78f * s), Screen.height * 0.16f);
        float bottomReserve = Mathf.Min(Mathf.Round(150f * s), Screen.height * 0.22f);
        float panelW = Mathf.Min(LogPanelWidth * s, Screen.width * 0.5f);
        float maxH = Mathf.Max(160f, Screen.height - top - bottomReserve);
        float tabH = Mathf.Round(DevTabButtonHeight * s);
        Color prevColor = GUI.contentColor;

        GUILayout.BeginArea(new Rect(10f, top, panelW, maxH));
        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(panelW));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < DevTabNames.Length; i++)
        {
            var tab = (DevTab)i;
            GUI.contentColor = tab == devTab ? UiTheme.AccentColor : prevColor;
            if (UiTheme.FitButton(DevTabLabel(i), UiTheme.Button, tabH)) devTab = tab;
        }
        GUI.contentColor = prevColor;
        GUILayout.EndHorizontal();
        GUILayout.Space(6);

        if (devTab == DevTab.Numbers) DrawNumbersTab();
        else if (devTab == DevTab.Adventurers) DrawAdventurersTab();
        else DrawLog();
        GUILayout.EndVertical();
        GUILayout.FlexibleSpace();
        GUILayout.EndArea();
    }

    void DrawNumbersTab()
    {
        float s = UiTheme.Scale;
        float panelW = Mathf.Min(LogPanelWidth * s, Screen.width * 0.5f);
        float textW = panelW - UiTheme.Window.padding.horizontal - Mathf.Round(LogScrollGutter * s);
        numbersScroll = GUILayout.BeginScrollView(numbersScroll);
        GUILayout.Label(
            Loc.IsEnglish
                ? $"Coffers: {Currency.Format(guild.Copper)}   Debt: {Currency.Format(guild.Debt)}"
                  + (guild.StockValue > 0 ? $"   Resources: {guild.StockUnits} (≈{Currency.Format(guild.StockValue)} today)" : "")
                : $"Caja: {Currency.Format(guild.Copper)}   Deuda: {Currency.Format(guild.Debt)}"
                  + (guild.StockValue > 0 ? $"   Recursos: {guild.StockUnits} (≈{Currency.Format(guild.StockValue)} hoy)" : ""),
            UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(
            Loc.IsEnglish
                ? $"Roster {guild.Adventurers.Count}/{guild.Capacity}   Appraisal {guild.Precision:P0}   Crown Cut {guild.Commission:P0}   Rewards x{guild.RewardMultiplier:0.0}"
                : $"Cupo {guild.Adventurers.Count}/{guild.Capacity}   Tasación {guild.Precision:P0}   Margen Corona {guild.Commission:P0}   Recompensas x{guild.RewardMultiplier:0.0}",
            UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(
            Loc.IsEnglish
                ? $"{guild.Name} ({Kingdoms.Of(guild.Kingdom).Name}) · rank {guild.Rank} · reputation {guild.Reputation}"
                  + (guild.Rank < Rank.S ? $"/{guild.NextRankReputation} for {guild.Rank + 1}" : "") + $" · dungeons up to {guild.MaxDungeonRank}"
                : $"{guild.Name} ({Kingdoms.Of(guild.Kingdom).Name}) · rango {guild.Rank} · reputación {guild.Reputation}"
                  + (guild.Rank < Rank.S ? $"/{guild.NextRankReputation} para {guild.Rank + 1}" : "") + $" · mazmorras hasta {guild.MaxDungeonRank}",
            UiTheme.WindowText, GUILayout.Width(textW));
        int night = guild.OpenNightContracts; // shown as closed by day: nobody can take them until night
        GUILayout.Label(
            Loc.IsEnglish
                ? $"Day {guild.Day} · {Clock(guild.Hour)} ({PhaseName(guild.Phase)}) · open contracts: {ContractList.Count(guild)}"
                  + (night == 0 ? "" : $", {night} night" + (guild.IsNight ? "" : $" (from {Guild.PhaseHours[(int)DayPhase.Night]}:00)"))
                : $"Día {guild.Day} · {Clock(guild.Hour)} ({PhaseNames[(int)guild.Phase]}) · contratos abiertos: {ContractList.Count(guild)}"
                  + (night == 0 ? "" : $", {night} nocturnos" + (guild.IsNight ? "" : $" (desde las {Guild.PhaseHours[(int)DayPhase.Night]}:00)")),
            UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(guild.ReceptionistHired
            ? (Loc.IsEnglish
                ? $"Receptionist: {PolicyName(guild.Policy)} ({ActiveWindowCount()}/{MaxWindowCount()}) · H policy · J dismiss"
                : $"Recepcionista: {PolicyNames[(int)guild.Policy]} ({ActiveWindowCount()}/{MaxWindowCount()}) · H política · J despedir")
            : (Loc.IsEnglish
                ? $"No receptionist · J hire ({Currency.Format(Guild.ReceptionistPrice(0))})"
                : $"Sin recepcionista · J contratar ({Currency.Format(Guild.ReceptionistPrice(0))})"),
            UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Space(6);
        if (GUILayout.Button(Loc.T("Dar equipo de prueba", "Give test gear"), UiTheme.Button)) GiveTestGear();
        GUILayout.EndScrollView();
    }

    void DrawAdventurersTab()
    {
        float s = UiTheme.Scale;
        float panelW = Mathf.Min(LogPanelWidth * s, Screen.width * 0.5f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        float gutter = Mathf.Round(LogScrollGutter * s);
        adventurerScroll = GUILayout.BeginScrollView(adventurerScroll);
        foreach (var a in guild.Adventurers)
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"{a.ShownName}  {Describe(a)}{TraitList(a, " · {0}")} · hunger {Mathf.RoundToInt((float)a.Hunger)}% thirst {Mathf.RoundToInt((float)a.Thirst)}% social {Mathf.RoundToInt((float)a.Social)}%"
                    : $"{a.ShownName}  {Describe(a)}{TraitList(a, " · {0}")} · hambre {Mathf.RoundToInt((float)a.Hunger)}% sed {Mathf.RoundToInt((float)a.Thirst)}% social {Mathf.RoundToInt((float)a.Social)}%",
                UiTheme.WindowText, GUILayout.Width(textW - gutter));
        GUILayout.EndScrollView();

        var missionReq = BossMissionRequest ?? FirstProcessingMissionRequest();
        if (missionReq != null)
        {
            GUILayout.Space(8);
            Color prevColor = GUI.contentColor;
            GUI.contentColor = UiTheme.AccentColor;
            string members = string.Join("\n", missionReq.Party.ConvertAll(n => $"   {n.Data.ShownName}  {Describe(n.Data)}"));
            string timing = missionReq.State == CounterRequestState.Processing
                ? (Loc.IsEnglish ? $"processing, {Mathf.Max(0f, missionReq.ProcessTotal - missionReq.ProcessTimer):0}s" : $"en trámite, {Mathf.Max(0f, missionReq.ProcessTotal - missionReq.ProcessTimer):0} s")
                : $"{PatienceLeft(missionReq):0} s";
            GUILayout.Label(
                (Loc.IsEnglish
                    ? $"Party waiting at counter for \"{missionReq.Mission.Name}\" ({timing}) — E at counter to inspect\n{members}"
                    : $"Grupo esperando en el mostrador para «{missionReq.Mission.Name}» ({timing}) — E en el mostrador para ver la solicitud\n{members}")
                + (missionReq.HeldReason != null ? (Loc.IsEnglish ? $"\nHeld by receptionist: {missionReq.HeldReason}" : $"\nLa recepcionista la guarda para ti: {missionReq.HeldReason}") : ""),
                UiTheme.WindowText, GUILayout.Width(textW));
            GUI.contentColor = prevColor;
        }
        if (party.Count > 0)
        {
            GUILayout.Space(8);
            Color prevColor = GUI.contentColor;
            GUI.contentColor = UiTheme.AccentColor;
            string members = string.Join("\n", party.ConvertAll(n => $"   {n.Data.ShownName}  {Describe(n.Data)}"));
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"Party forming for \"{partyMission.Name}\" ({party.Count}/{partyTarget})\n{members}"
                    : $"Grupo en formación para «{partyMission.Name}» ({party.Count}/{partyTarget})\n{members}",
                UiTheme.WindowText, GUILayout.Width(textW));
            GUI.contentColor = prevColor;
        }
    }

    void DrawLog()
    {
        float s = UiTheme.Scale;
        float panelW = Mathf.Min(LogPanelWidth * s, Screen.width * 0.5f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        float tabH = Mathf.Round(DevTabButtonHeight * s);
        Color prevColor = GUI.contentColor;
        GUILayout.Label(Loc.T("Registro de actividad", "Activity Log"), UiTheme.WindowTitle, GUILayout.Width(textW));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < LogTabNames.Length; i++)
        {
            var tab = (LogTab)i;
            GUI.contentColor = tab == logTab ? UiTheme.AccentColor : prevColor;
            if (UiTheme.FitButton($"{LogTabLabel(i)} ({activityLog.Count(tab)})", UiTheme.Button, tabH))
                SelectLogTab(tab);
        }
        GUI.contentColor = prevColor;
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label(logActorFilter != null
            ? (Loc.IsEnglish ? $"Filter: {guild.ShownNameOf(logActorFilter)}" : $"Filtro: {guild.ShownNameOf(logActorFilter)}")
            : Loc.T("Filtro: todos", "Filter: all"), UiTheme.WindowSmall);
        GUI.enabled = logActorFilter != null;
        if (UiTheme.FitButton(Loc.T("Todos", "All"), logActorFilter != null ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(LogAllButtonWidth * s), tabH))
        {
            logActorFilter = null;
            logScroll = Vector2.zero;
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        var entries = activityLog.Entries(logTab, logActorFilter);
        float gutter = Mathf.Round(LogScrollGutter * s);
        logScroll = GUILayout.BeginScrollView(logScroll);
        if (entries.Count == 0)
        {
            GUILayout.Label(Loc.T("No hay entradas todavía.", "No entries yet."), UiTheme.WindowText, GUILayout.Width(textW - gutter));
        }
        else
        {
            logActorStyle.fontSize = UiTheme.BodyFontSize;
            foreach (var entry in entries)
            {
                string stamp = Loc.IsEnglish ? $"[Day {entry.Day} {Clock(entry.Hour)}]" : $"[Día {entry.Day} {Clock(entry.Hour)}]";
                if (entry.Actor != null)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(stamp, UiTheme.WindowText, GUILayout.ExpandWidth(false));
                    if (GUILayout.Button(guild.ShownNameOf(entry.Actor) + ":", logActorStyle, GUILayout.ExpandWidth(false)))
                    {
                        logActorFilter = entry.Actor;
                        logScroll = Vector2.zero;
                    }
                    GUILayout.Label(entry.Text.TrimStart(), UiTheme.WindowText);
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.Label($"{stamp} {entry.Text}", UiTheme.WindowText, GUILayout.Width(textW - gutter));
                }
            }
        }
        GUILayout.EndScrollView();
        GUILayout.Label(Loc.T("G / Esc: cerrar   1-6 o ←→: pestañas", "G / Esc: close   1-6 or ←→: tabs"), UiTheme.WindowSmall, GUILayout.Width(textW));
    }

    void DrawBubbles()
    {
        bubbles.RemoveAll(b => !b.npc || Time.time > b.until);
        doorBubbles.RemoveAll(b => Time.time > b.until);
        var view = cam ? cam.GetComponent<Camera>() : null;
        if (view == null) return;
        float s = UiTheme.Scale;
        float maxW = Mathf.Max(80f, Screen.width - BubbleScreenMargin * 2f);
        Color prevColor = GUI.color;
        foreach (var (npc, text, _, tint, width, viewerBalloon) in bubbles)
        {
            if (!npc.Visible) continue;
            var style = viewerBalloon ? viewerBubble : bubble;
            Vector3 p = view.WorldToScreenPoint(npc.BubbleAnchor); // just over the name tag
            if (p.z <= 0 || p.z > 25) continue;
            GUI.color = tint == Color.white ? prevColor : tint;
            float scaledW = Mathf.Min(Mathf.Round(width * s), maxW);
            float height = style.CalcHeight(new GUIContent(text), scaledW);
            float bx = Mathf.Clamp(p.x - scaledW * 0.5f, BubbleScreenMargin, Mathf.Max(BubbleScreenMargin, Screen.width - scaledW - BubbleScreenMargin));
            float by = Mathf.Clamp(Screen.height - p.y - height, BubbleScreenMargin, Mathf.Max(BubbleScreenMargin, Screen.height - height - BubbleScreenMargin));
            GUI.Label(new Rect(bx, by, scaledW, height), text, style);
        }
        GUI.color = prevColor;
        float scaledDoorW = Mathf.Min(Mathf.Round(BubbleWidth * s), maxW);
        foreach (var (world, text, _) in doorBubbles)
        {
            Vector3 p = view.WorldToScreenPoint(world);
            if (p.z <= 0 || p.z > 25) continue;
            float height = bubble.CalcHeight(new GUIContent(text), scaledDoorW);
            float bx = Mathf.Clamp(p.x - scaledDoorW * 0.5f, BubbleScreenMargin, Mathf.Max(BubbleScreenMargin, Screen.width - scaledDoorW - BubbleScreenMargin));
            float by = Mathf.Clamp(Screen.height - p.y - height, BubbleScreenMargin, Mathf.Max(BubbleScreenMargin, Screen.height - height - BubbleScreenMargin));
            GUI.Label(new Rect(bx, by, scaledDoorW, height), text, bubble);
        }
        DrawReceptionistOverlay(view, scaledDoorW);
    }

    // Both hands when the off hand is used: "Daga de hierro + Daga de acero".
    static string WeaponName(Adventurer a) =>
        a.MainHand == null && a.OffHand == null ? Loc.T("sin arma", "unarmed")
        : string.Join(" + ", new[] { a.MainHand, a.OffHand }.Where(w => w != null).Select(DisplayText.WeaponName));

    // Short, for the 440 px panel: "Guerrero F·nv 7  Espada de hierro"; "S·nv 100 Héroe" at the level cap.
    static string Describe(Adventurer a) => Loc.IsEnglish
        ? $"{DisplayText.ClassOf(a)} {a.Rank}·Lv {a.Level}{(a.IsHero ? " Hero" : "")}  {WeaponName(a)}"
        : $"{DisplayText.ClassOf(a)} {a.Rank}·nv {a.Level}{(a.IsHero ? " Héroe" : "")}  {WeaponName(a)}";
}

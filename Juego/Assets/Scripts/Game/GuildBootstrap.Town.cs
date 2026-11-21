using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The town outside the guild (rules in Guild.Town.cs): the square, the camp near the gate where everyone without a finished
// house has a tent, the plots from TownPlan and the houses built on them, the way home along the streets, the I panel and prices.
public partial class GuildBootstrap
{
    public static int Pitches
    {
        get
        {
            var t = FindAnyObjectByType<Territory>();
            return t && t.Plan != null && t.Plan.TentCapacity > 0 ? t.Plan.TentCapacity : 24;
        }
    }

    public static Vector3 Pitch(int i)
    {
        var t = FindAnyObjectByType<Territory>();
        if (t && t.Plan != null && t.Plan.TentCapacity > 0)
        {
            var spot = t.Plan.TentSpot(Mathf.Abs(i) % t.Plan.TentCapacity);
            return new Vector3((float)spot.X, 0f, (float)spot.Z);
        }
        return Vector3.zero;
    }

    const float TownCheckSeconds = 3, PlotPaintReach = 30f;
    const float OpenHouseReach = 30f, OpenHouseHysteresis = 5f;
    const int OpenHouseRebuildsPerFrame = 1;
    const float DoorReach = 1.8f, DoorSwingSeconds = 0.4f, DoorOpenAngle = -95f;
    const float OwnerAroundDistance = 20f, AutoCloseDistance = 5f, DoorBubbleHeight = 2.2f;
    public const string KnockBubbleLine = "*toc toc*";
    public const string KnockNobodyLine = "Parece que no hay nadie.";
    public const string KnockWelcomeLine = "¡Jefe! Pase, pase.";
    public const string KnockNeutralLine = "¿Qué necesita? Pase.";
    public const string KnockAlreadyTalkedLine = "Ya hablamos hoy, jefe.";
    public const string KnockRefusedLine = "No es buen momento.";
    public const string KnockSleepyOpenLine = "Zzz... ¿Jefe? Ya voy, ya voy.";
    public const string KnockSleepyRefusedLine = "Zzz... ¿quién es a esta hora? Váyase.";
    const int WorkersPerBuild = 2;
    const float WorkerAnimReach = 80f, HammerPeriod = 0.9f, HammerUpAngle = -100f, HammerDownAngle = -40f;
    const float WorkerTorsoPitch = 8f, WorkerWallOffset = 0.6f, WorkerDoorSideOffset = 1.15f;
    const float PlotAskPatience = 180f;
    const double PlotAskCooldownDays = 2.0, PlotTimeoutCooldownDays = 1.0;
    Territory territory;
    GameObject square;
    readonly Dictionary<Adventurer, (GameObject tent, int pitch)> tents = new Dictionary<Adventurer, (GameObject, int)>();
    readonly Dictionary<Home, (GameObject house, HomeStage stage, bool building, int seed)> houses = new Dictionary<Home, (GameObject, HomeStage, bool, int)>();
    readonly Dictionary<Home, Adventurer> houseOwners = new Dictionary<Home, Adventurer>();
    readonly HashSet<Home> openHouses = new HashSet<Home>();
    sealed class HouseDoorState
    {
        public Transform Pivot;
        public BoxCollider Collider;
        public Vector3 LocalDoorStep;
        public bool TargetOpen;
        public float Fraction;
    }
    readonly Dictionary<Home, HouseDoorState> houseDoors = new Dictionary<Home, HouseDoorState>();
    readonly HashSet<Home> permittedHouses = new HashSet<Home>();
    // shortcut: knock days are not saved, a reload lets the Boss knock again; save them if it matters
    readonly Dictionary<Home, int> knockedDay = new Dictionary<Home, int>();
    Home pendingKnockHome;
    KnockAnswer pendingKnockAnswer;
    float pendingKnockResolveAt;
    enum TownInteractableKind { None, Shop, PlotSign, HouseDoor }
    struct BuildWorker
    {
        public GameObject House;
        public AdventurerFigure Figure;
        public Vector3 WallPoint;
        public float PhaseOffset;
    }
    readonly List<BuildWorker> workers = new List<BuildWorker>();
    readonly List<Renderer> windows = new List<Renderer>();
    readonly HashSet<Adventurer> waitingMaterials = new HashSet<Adventurer>();
    int waitingMaterialsDay = -1;
    bool windowsLit, showTown;
    float nextTownCheck;

    // shortcut: not saved, a reload lets them ask again; save them if that matters.
    AdventurerNpc plotAsker;
    int askedPlotId = -1;
    bool showPlotNote, plotNoOtherLeft, plotRepicked;
    float plotArrivedAt = -1f, nextPlotBubble;
    readonly HashSet<int> offeredPlotIds = new HashSet<int>();
    readonly Dictionary<Adventurer, double> plotAskCooldownUntil = new Dictionary<Adventurer, double>();

    // Read-only view for the PlayMode tests.
    public IReadOnlyDictionary<Home, (GameObject house, HomeStage stage, bool building, int seed)> Houses => houses;
    public int VisibleWorkers => workers.Count(w => w.Figure && w.Figure.Visible);
    public GameObject TentOf(Adventurer a) => tents.TryGetValue(a, out var t) ? t.tent : null;
    public bool IsHouseOpen(Home h) => h != null && openHouses.Contains(h);
    public bool IsDoorOpen(Home h) => h != null && openHouses.Contains(h) && houseDoors.TryGetValue(h, out var d) && d.TargetOpen && d.Fraction >= 0.85f;

    void BuildSquare()
    {
        if (square) Destroy(square);
        square = Furniture.Square(style, GuildHall.EntranceCenter);
    }

    void UpdateTown()
    {
        if (Time.time >= nextTownCheck)
        {
            nextTownCheck = Time.time + TownCheckSeconds;
            ShopForHomes();
            RefreshTown();
        }
        TickOpenHouses();
        TickHouseDoors();
        TickWorkers();
        // Windows light up in the evening and stay lit through the night.
        bool lit = guild.Hour >= 19 || guild.Hour < 6.5;
        if (lit == windowsLit) return;
        windowsLit = lit;
        foreach (var r in windows) if (r) r.sharedMaterial = (lit ? Furniture.WindowLit : Furniture.WindowDark).Material;
    }

    void TickOpenHouses()
    {
        if (!player || !HasTerritory() || houses.Count == 0) return;
        Vector3 p = player.transform.position;
        float openSq = OpenHouseReach * OpenHouseReach;
        float closeSq = (OpenHouseReach + OpenHouseHysteresis) * (OpenHouseReach + OpenHouseHysteresis);
        for (int step = 0; step < OpenHouseRebuildsPerFrame; step++)
        {
            Home target = null;
            bool nextOpen = false;
            float bestOpenSq = float.MaxValue;
            foreach (var pair in houses)
            {
                var h = pair.Key;
                bool isOpen = openHouses.Contains(h);
                if (!h.Finished || h.IsShop)
                {
                    if (isOpen) { target = h; nextOpen = false; break; }
                    continue;
                }
                var plot = territory.PlotByPlanId(h.Plot);
                if (plot == null) continue;
                float dx = p.x - plot.Center.x, dz = p.z - plot.Center.z;
                float distSq = dx * dx + dz * dz;
                if (!isOpen && distSq <= openSq)
                {
                    if (distSq < bestOpenSq)
                    {
                        bestOpenSq = distSq;
                        target = h;
                        nextOpen = true;
                    }
                }
                else if (isOpen && distSq > closeSq && target == null)
                {
                    target = h;
                    nextOpen = false;
                }
            }
            if (target == null) break;
            if (nextOpen) openHouses.Add(target);
            else
            {
                openHouses.Remove(target);
                houseDoors.Remove(target);
                permittedHouses.Remove(target);
                if (pendingKnockHome == target) pendingKnockHome = null;
            }
            RebuildHouse(target, nextOpen);
        }
    }

    void TickHouseDoors()
    {
        if (pendingKnockHome != null && Time.time >= pendingKnockResolveAt)
            ResolvePendingKnock();
        if (houseDoors.Count == 0) return;
        float dt = Time.deltaTime;
        float autoCloseSq = AutoCloseDistance * AutoCloseDistance;
        Vector3 bossPos = player ? player.transform.position : Vector3.zero;
        foreach (var pair in houseDoors)
        {
            var h = pair.Key;
            var d = pair.Value;
            if (d.TargetOpen && !h.ForSale && player && houses.TryGetValue(h, out var entry) && entry.house && HasTerritory())
            {
                Vector3 doorWorld = entry.house.transform.TransformPoint(d.LocalDoorStep);
                float dx = bossPos.x - doorWorld.x, dz = bossPos.z - doorWorld.z;
                if (dx * dx + dz * dz > autoCloseSq && !IsBossInsideHouse(h, entry.house.transform, bossPos))
                    d.TargetOpen = false;
            }
            float target = d.TargetOpen ? 1f : 0f;
            if (Mathf.Approximately(d.Fraction, target)) continue;
            d.Fraction = Mathf.MoveTowards(d.Fraction, target, dt / DoorSwingSeconds);
            ApplyHouseDoorState(d);
        }
    }

    bool IsBossInsideHouse(Home h, Transform houseTf, Vector3 bossWorld)
    {
        var plot = territory.PlotByPlanId(h.Plot);
        if (plot == null) return false;
        var L = Furniture.Layout(h.Seed, h.Stage, plot.District);
        Vector3 local = houseTf.InverseTransformPoint(bossWorld);
        return local.x >= L.X - L.W * 0.5f && local.x <= L.X + L.W * 0.5f
            && local.z >= L.Front && local.z <= L.Front + L.D;
    }

    static void ApplyHouseDoorState(HouseDoorState state)
    {
        if (state.Pivot)
            state.Pivot.localRotation = Quaternion.Euler(0f, DoorOpenAngle * state.Fraction, 0f);
        if (state.Collider)
            state.Collider.enabled = !state.TargetOpen && state.Fraction < 0.5f;
    }

    Home NearbyOpenHouseDoor(out float bestSq)
    {
        bestSq = float.MaxValue;
        if (!player || openHouses.Count == 0) return null;
        Vector3 p = player.transform.position;
        Home best = null;
        float maxSq = DoorReach * DoorReach;
        foreach (var h in openHouses)
        {
            if (!houses.TryGetValue(h, out var entry) || !entry.house || !houseDoors.TryGetValue(h, out var door)) continue;
            Vector3 doorWorld = entry.house.transform.TransformPoint(door.LocalDoorStep);
            float dx = p.x - doorWorld.x, dz = p.z - doorWorld.z;
            float sq = dx * dx + dz * dz;
            if (sq <= maxSq && sq < bestSq)
            {
                bestSq = sq;
                best = h;
            }
        }
        return best;
    }

    TownInteractableKind NearestTownInteractable(out Home shop, out Territory.Plot signPlot, out Home doorHome)
    {
        shop = NearbyShop(out float shopSq);
        signPlot = NearbyFreePlotSign(out float signSq);
        doorHome = NearbyOpenHouseDoor(out float doorSq);
        // Shop door and plot sign win ties against a house door; only a strictly nearer house door wins over them.
        if (shop != null && (doorHome == null || shopSq <= doorSq)) return TownInteractableKind.Shop;
        if (signPlot != null && (doorHome == null || signSq <= doorSq)) return TownInteractableKind.PlotSign;
        if (doorHome != null) return TownInteractableKind.HouseDoor;
        return TownInteractableKind.None;
    }

    void UpdateHouseDoors(Keyboard keyboard)
    {
        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame) return;
        if (building || NearGate() || (AtCounter && (partyClosed || plotAsker != null)) || AtBossChair || AtDisplay || AtShopCounter) return;
        if (NearestTownInteractable(out _, out _, out var doorHome) != TownInteractableKind.HouseDoor) return;
        if (!houseDoors.TryGetValue(doorHome, out var state)) return;
        if (state.TargetOpen)
        {
            state.TargetOpen = false;
            ApplyHouseDoorState(state);
            return;
        }
        if (pendingKnockHome != null) return;
        if (permittedHouses.Contains(doorHome))
        {
            state.TargetOpen = true;
            ApplyHouseDoorState(state);
            return;
        }
        if (!houses.TryGetValue(doorHome, out var entry) || !entry.house) return;
        Vector3 doorStepWorld = entry.house.transform.TransformPoint(state.LocalDoorStep);
        var owner = doorHome.Owner;
        var ownerNpc = owner != null ? System.Array.Find(FindObjectsByType<AdventurerNpc>(), n => n && n.Data == owner) : null;
        bool inHome = ownerNpc != null && ownerNpc.Current == AdventurerNpc.State.Home;
        bool nearbyVisible = ownerNpc != null && ownerNpc.Visible
            && (new Vector2(ownerNpc.transform.position.x - doorStepWorld.x, ownerNpc.transform.position.z - doorStepWorld.z)).sqrMagnitude <= OwnerAroundDistance * OwnerAroundDistance;
        bool ownerAround = inHome || nearbyVisible;
        bool asleep = inHome && guild.SleepTime(owner);
        int regard = DoorKnock.Regard(owner);
        bool knockedToday = knockedDay.TryGetValue(doorHome, out int lastDay) && lastDay == guild.Day;
        var answer = DoorKnock.Answer(doorHome, ownerAround, asleep, regard, knockedToday);
        if (answer == KnockAnswer.NoKnock)
        {
            state.TargetOpen = true;
            ApplyHouseDoorState(state);
            return;
        }
        pendingKnockHome = doorHome;
        pendingKnockAnswer = answer;
        pendingKnockResolveAt = Time.time + (float)DoorKnock.AnswerDelay;
        ShowDoorBubble(doorStepWorld + Vector3.up * DoorBubbleHeight, KnockBubbleLine);
    }

    void ResolvePendingKnock()
    {
        var home = pendingKnockHome;
        var answer = pendingKnockAnswer;
        pendingKnockHome = null;
        if (home == null || !openHouses.Contains(home) || !houseDoors.TryGetValue(home, out var state)) return;
        knockedDay[home] = guild.Day;
        string line = KnockLine(answer);
        LastKnockAnswer = line;
        var owner = home.Owner;
        var ownerNpc = owner != null ? System.Array.Find(FindObjectsByType<AdventurerNpc>(), n => n && n.Data == owner) : null;
        if (ownerNpc != null && ownerNpc.Visible)
            ShowBubble(ownerNpc, line);
        else if (houses.TryGetValue(home, out var entry) && entry.house)
            ShowDoorBubble(entry.house.transform.TransformPoint(state.LocalDoorStep) + Vector3.up * DoorBubbleHeight, line);
        if (DoorKnock.Opens(answer))
        {
            permittedHouses.Add(home);
            state.TargetOpen = true;
            ApplyHouseDoorState(state);
        }
        DoorKnock.RememberVisit(owner, answer, guild.Day, null);
    }

    static string KnockLine(KnockAnswer a) => a switch
    {
        KnockAnswer.Nobody => KnockNobodyLine,
        KnockAnswer.Welcome => KnockWelcomeLine,
        KnockAnswer.Neutral => KnockNeutralLine,
        KnockAnswer.AlreadyTalked => KnockAlreadyTalkedLine,
        KnockAnswer.Refused => KnockRefusedLine,
        KnockAnswer.SleepyOpen => KnockSleepyOpenLine,
        KnockAnswer.SleepyRefused => KnockSleepyRefusedLine,
        _ => null,
    };

    // The guild's own NPCs buy a plot, then pay for each stage, when they can comfortably afford it (Guild.CanComfortablyPay).
    void ShopForHomes()
    {
        if (!HasTerritory() || territory.Plots.Count == 0) return;
        if (waitingMaterialsDay != guild.Day) { waitingMaterialsDay = guild.Day; waitingMaterials.Clear(); }
        bool bought = false;
        foreach (var a in guild.Adventurers)
        {
            if (a.ViewerId != null) continue; // a viewer's adventurer spends only when its viewer says so (!parcela)
            bool merchant = Guild.IsMerchant(a);
            // A merchant saves for its shop first, but only while the Boss has a free business plot: else it lives like anyone.
            bool savingForShop = merchant && guild.ShopOf(a) == null && guild.BusinessPlots.Any(id => !guild.PlotTaken(id));
            if (!savingForShop)
            {
                var home = guild.HomeOf(a);
                if (home == null)
                {
                    if (plotAsker == null && !IsPlotAskOnCooldown(a)
                        && guild.PickPlotFor(a, OpenPlotChoices(), comfortably: true) is int plotId
                        && territory.PlotByPlanId(plotId) != null)
                    {
                        var npc = System.Array.Find(FindObjectsByType<AdventurerNpc>(), n => n.Data == a);
                        if (npc != null && npc.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting
                            && !IsPreparedForOuting(a) && !GoesToBed(npc))
                            StartPlotRequest(npc, plotId);
                    }
                }
                else if (guild.NextStage(home) is HomeStage next)
                {
                    if (guild.BuyMaterials(a) is string boughtMat)
                    {
                        Log(boughtMat, LogTab.Sales, a);
                        bought = true;
                    }
                    double factor = PlotPriceFactor(home.Plot);
                    int upgradeCost = guild.UpgradeCostOf(next, factor), fee = guild.WorkerFee(factor), totalCost = upgradeCost + fee;
                    if (guild.CanComfortablyPay(a, totalCost))
                    {
                        if (guild.StartBuilding(a, factor))
                        {
                            waitingMaterials.Remove(a);
                            Log(upgradeCost > 0
                                ? $"{a.Name} paga {Currency.Format(upgradeCost)} y {Currency.Format(fee)} a los obreros para mejorar su casa a {StageName(next)}"
                                : $"{a.Name} paga {Currency.Format(fee)} a los obreros por {StageName(next)} en la parcela {home.Plot + 1}{DistrictSuffix(home.Plot)}: estará lista en 8 horas", LogTab.Town, a);
                            bought = true;
                        }
                        else
                        {
                            var (woodNeed, stoneNeed) = guild.MaterialsNeeded(a);
                            if ((woodNeed > 0 || stoneNeed > 0) && waitingMaterials.Add(a))
                            {
                                int lackWood = Mathf.Max(0, woodNeed - guild.Owned(a, Guild.WoodId));
                                int lackStone = Mathf.Max(0, stoneNeed - guild.Owned(a, Guild.StoneId));
                                Log($"{a.Name} espera materiales para {StageName(next)} en la parcela {home.Plot + 1}{DistrictSuffix(home.Plot)} (faltan {DisplayText.MissingMaterials(lackWood, lackStone)})", LogTab.Town, a);
                            }
                        }
                    }
                }
            }
            if (plotAsker?.Data != a && guild.ShopOf(a) == null && territory.Plan != null
                && guild.PickShopPlotFor(a, territory.Plan) is TownPlot shopPlot
                && (merchant || (SaveFormat.StableHash(a.Name + "/" + guild.Day) & 0x7fffffff) % 100 < Guild.ShopOpenChance * 100)) // one roll per NPC per day for non-merchants: this runs every second
            {
                double factor = TownTuning.PriceFactor(shopPlot.District, true);
                int price = guild.PriceFor(factor);
                if (guild.BuyShopPlot(a, shopPlot.Id, rng.Next(), factor))
                {
                    var shop = guild.ShopOf(a);
                    Log(shop != null && shop.Owed > 0
                        ? $"{a.Name} abre una tienda en la parcela {shopPlot.Id + 1} (anticipo {Currency.Format(price - shop.Owed)}, debe {Currency.Format(shop.Owed)})"
                        : $"{a.Name} abre una tienda en la parcela {shopPlot.Id + 1} por {Currency.Format(price)}", LogTab.Town, a);
                    bought = true;
                }
            }
        }
        if (bought) Save();
    }

    IEnumerable<(int id, double priceFactor, bool free)> OpenPlotChoices(HashSet<int> excluding = null)
    {
        if (!HasTerritory()) yield break;
        foreach (var p in territory.Plots)
            if (excluding == null || !excluding.Contains(p.PlanId))
                yield return (p.PlanId, p.PriceFactor, !guild.PlotTaken(p.PlanId));
    }

    double CurrentGameDays() => guild.Day + guild.DayFraction;

    bool IsPlotAskOnCooldown(Adventurer a) =>
        a != null && plotAskCooldownUntil.TryGetValue(a, out double until) && CurrentGameDays() < until;

    void StartPlotRequest(AdventurerNpc npc, int plotId)
    {
        plotAsker = npc;
        askedPlotId = plotId;
        showPlotNote = false;
        plotNoOtherLeft = false;
        plotRepicked = false;
        plotArrivedAt = -1f;
        nextPlotBubble = 0f;
        offeredPlotIds.Clear();
        offeredPlotIds.Add(plotId);
        npc.AskForPlot(GuildHall.PlotRequestSpot);
    }

    void ClearPlotRequest()
    {
        ClosePlotNote();
        plotAsker = null;
        askedPlotId = -1;
        plotNoOtherLeft = false;
        plotRepicked = false;
        plotArrivedAt = -1f;
        nextPlotBubble = 0f;
        offeredPlotIds.Clear();
    }

    void ResetPlotState()
    {
        ClearPlotRequest();
        plotAskCooldownUntil.Clear();
    }

    bool IsAskedPlotValid()
    {
        if (plotAsker == null || plotAsker.Data == null || guild.HomeOf(plotAsker.Data) != null) return false;
        if (!HasTerritory() || territory.PlotByPlanId(askedPlotId) == null) return false;
        if (guild.IsBusiness(askedPlotId)) return false;
        return guild.ResaleHome(askedPlotId) != null || !guild.PlotTaken(askedPlotId);
    }

    void ShowPlotBubble()
    {
        if (plotAsker != null) ShowBubble(plotAsker, "Quiero comprar una parcela");
        nextPlotBubble = Time.time + RequestBubbleEvery;
    }

    void UpdatePlotRequest()
    {
        if (plotAsker == null) return;
        if (!plotAsker || plotAsker.Current != AdventurerNpc.State.AskingPlot)
        {
            ClearPlotRequest();
            return;
        }
        if (GoesToBed(plotAsker))
        {
            var sleeper = plotAsker;
            ClearPlotRequest();
            sleeper.SendToBed();
            return;
        }
        if (!IsAskedPlotValid())
        {
            if (!plotRepicked && guild.PickPlotFor(plotAsker.Data, OpenPlotChoices(offeredPlotIds), comfortably: true) is int replacementId)
            {
                plotRepicked = true;
                askedPlotId = replacementId;
                offeredPlotIds.Add(replacementId);
                plotNoOtherLeft = false;
            }
            else
            {
                var asker = plotAsker;
                ClearPlotRequest();
                asker.Rest();
                return;
            }
        }
        if (!plotAsker.AtPlotSpot) return;
        if (plotArrivedAt < 0f)
        {
            plotArrivedAt = Time.time;
            ShowPlotBubble();
        }
        else if (Time.time >= nextPlotBubble)
        {
            ShowPlotBubble();
        }
        if (Time.time - plotArrivedAt >= PlotAskPatience)
        {
            var asker = plotAsker;
            var a = asker.Data;
            Log($"{a.Name} se cansó de esperar la parcela", LogTab.Town, a);
            plotAskCooldownUntil[a] = CurrentGameDays() + PlotTimeoutCooldownDays;
            ClearPlotRequest();
            asker.Rest();
        }
    }

    void OpenPlotNote()
    {
        if (plotAsker == null) return;
        showPlotNote = true;
        showReports = showWall = showTown = false;
        confirmingNewGame = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ClosePlotNote()
    {
        if (!showPlotNote) return;
        showPlotNote = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    bool PlotNoteOpen(Keyboard keyboard)
    {
        if (!showPlotNote) return false;
        if (plotAsker == null) { ClosePlotNote(); return false; }
        if (keyboard.escapeKey.wasPressedThisFrame) { ClosePlotNote(); return true; }
        if (keyboard.eKey.wasPressedThisFrame) { SellAskedPlot(); return true; }
        if (keyboard.rKey.wasPressedThisFrame) { if (!plotNoOtherLeft) AskAnotherPlot(); return true; }
        if (keyboard.qKey.wasPressedThisFrame) { CancelPlotRequest(); return true; }
        return true;
    }

    void SellAskedPlot()
    {
        if (plotAsker == null) return;
        var asker = plotAsker;
        var a = asker.Data;
        var plot = HasTerritory() ? territory.PlotByPlanId(askedPlotId) : null;
        if (plot == null || !IsAskedPlotValid())
        {
            ClearPlotRequest();
            asker.Rest();
            return;
        }
        var resale = guild.ResaleHome(askedPlotId);
        int price = resale != null ? guild.ResalePrice(resale, plot.PriceFactor) : guild.PriceFor(plot.PriceFactor);
        if (guild.BuyPlot(a, askedPlotId, rng.Next(), plot.PriceFactor))
        {
            Log(resale != null
                ? $"{a.Name} compró la casa en reventa de la parcela {askedPlotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}"
                : $"{a.Name} compró la parcela {askedPlotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}", LogTab.Town, a);
            RefreshTown();
            Save();
        }
        ClearPlotRequest();
        asker.Rest();
    }

    void AskAnotherPlot()
    {
        if (plotAsker == null || plotNoOtherLeft) return;
        var a = plotAsker.Data;
        if (guild.PickPlotFor(a, OpenPlotChoices(offeredPlotIds), comfortably: true) is int nextPlotId)
        {
            askedPlotId = nextPlotId;
            offeredPlotIds.Add(nextPlotId);
            Log($"{a.Name} pide otra parcela", LogTab.Town, a);
        }
        else
        {
            plotNoOtherLeft = true;
        }
    }

    void CancelPlotRequest()
    {
        if (plotAsker == null) return;
        var asker = plotAsker;
        var a = asker.Data;
        Log($"El Jefe no le vendió la parcela a {a.Name}", LogTab.Town, a);
        plotAskCooldownUntil[a] = CurrentGameDays() + PlotAskCooldownDays;
        ClearPlotRequest();
        asker.Rest();
    }

    void DrawPlotNote()
    {
        if (!showPlotNote || plotAsker == null) return;
        var plot = HasTerritory() ? territory.PlotByPlanId(askedPlotId) : null;
        if (plot == null) return;
        EnsurePartyNoteStyles();

        var a = plotAsker.Data;
        var resale = guild.ResaleHome(askedPlotId);
        int price = resale != null ? guild.ResalePrice(resale, plot.PriceFactor) : guild.PriceFor(plot.PriceFactor);
        string kind = resale != null ? "casa en reventa" : "para casa";

        float width = Mathf.Min(PartyNoteWidth, Screen.width - 40f);
        GUILayout.BeginArea(new Rect(0f, 0f, Screen.width, Screen.height));
        GUILayout.BeginVertical();
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        GUILayout.BeginVertical(noteBoxStyle, GUILayout.Width(width));

        GUILayout.Label("Solicitud de parcela", noteTitleStyle);
        GUILayout.Space(6f);
        GUILayout.Label($"{a.Name} quiere la parcela {askedPlotId + 1} ({DisplayText.Of(plot.District)}, {kind}) por {Currency.Format(price)}. Tiene {Currency.Format(a.Copper)}.", noteTextStyle);
        if (plotNoOtherLeft)
        {
            GUILayout.Space(4f);
            GUILayout.Label("No puede pagar otra parcela libre", noteTextStyle);
        }
        GUILayout.Space(8f);

        bool sell = false, another = false, cancel = false;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Vender (E)", noteButtonStyle)) sell = true;
        GUI.enabled = !plotNoOtherLeft;
        if (GUILayout.Button("Que pida otra (R)", noteButtonStyle) && !plotNoOtherLeft) another = true;
        GUI.enabled = true;
        if (GUILayout.Button("Cancelar (Q)", noteButtonStyle)) cancel = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(4f);
        GUILayout.Label("Esc: cerrar sin decidir", noteHintStyle);

        GUILayout.EndVertical();
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();
        GUILayout.EndArea();

        if (sell) SellAskedPlot();
        else if (another) AskAnotherPlot();
        else if (cancel) CancelPlotRequest();
    }

    double PlotPriceFactor(int plotId) => (HasTerritory() ? territory.PlotByPlanId(plotId) : null)?.PriceFactor ?? 1.0;

    string NextStageCostText(Home h)
    {
        if (!(guild.NextStage(h) is HomeStage next)) return "";
        var (woodNeed, stoneNeed) = Guild.MaterialsFor(next);
        return DisplayText.HomeStageCost(next, woodNeed, stoneNeed, guild.UpgradeCostOf(next, PlotPriceFactor(h.Plot)), guild.WorkerFee(PlotPriceFactor(h.Plot)));
    }

    string DistrictSuffix(int plotId)
    {
        var p = HasTerritory() ? territory.PlotByPlanId(plotId) : null;
        return p != null ? $" ({DisplayText.Of(p.District)})" : "";
    }

    string DistrictPriceSuffix(int plotId)
    {
        var p = HasTerritory() ? territory.PlotByPlanId(plotId) : null;
        return p != null ? $" ({DisplayText.Of(p.District)}, {Currency.Format(guild.PriceFor(p.PriceFactor))})" : "";
    }

    Vector3 TentSpotWorld(int pitch)
    {
        if (!HasTerritory() || territory.Plan == null || territory.Plan.TentCapacity == 0) return Vector3.zero;
        var spot = territory.Plan.TentSpot(Mathf.Abs(pitch) % territory.Plan.TentCapacity);
        return new Vector3((float)spot.X, 0f, (float)spot.Z);
    }

    bool HasTerritory()
    {
        if (!territory) territory = FindAnyObjectByType<Territory>();
        return territory;
    }

    static bool NeedsTent(Guild g, Adventurer a) => g.HomeOf(a)?.Finished != true;

    // Sleep (Guild.SleepTime): each of the guild's own NPCs at its own hours. Bedtime comes only while more than MinAwake
    // adventurers stay up, so the hall is never left empty; a viewer's adventurer is never sent to bed.
    public bool SleepTime(AdventurerNpc npc) => guild.SleepTime(npc.Data);
    public bool GoesToBed(AdventurerNpc npc) =>
        guild.SleepTime(npc.Data) && HomeOnTheMap(npc.Data) && FindObjectsByType<AdventurerNpc>().Count(n => n.Current is not (AdventurerNpc.State.Home or AdventurerNpc.State.ToHome)) > Guild.MinAwake;

    // Tents for everyone without a finished house (each keeps its pitch), the houses at their current stage, the plots'
    // markers. Rebuilds only what changed.
    public void RefreshTown()
    {
        bool ready = HasTerritory() && territory.Plan != null && territory.Plan.TentCapacity > 0;
        if (ready)
        {
            territory.SyncTown(guild);
            int tentCap = territory.Plan.TentCapacity;
            var used = new HashSet<int>();
            foreach (var a in guild.Adventurers)
            {
                if (!NeedsTent(guild, a)) a.Tent = null; // moved into the house: the tent is struck
                else if (a.Tent is int p && (p < 0 || p >= tentCap || !used.Add(p))) a.Tent = null; // a pitch twice (a hand-edited save): pitched again
            }
            foreach (var a in guild.Adventurers)
                if (NeedsTent(guild, a) && a.Tent == null)
                {
                    int p = 0;
                    while (used.Contains(p) && p < tentCap) p++;
                    a.Tent = p % tentCap;
                    used.Add(p);
                }
            foreach (var a in tents.Keys.ToList())
                if (!guild.Adventurers.Contains(a) || a.Tent != tents[a].pitch) { Destroy(tents[a].tent); tents.Remove(a); }
            foreach (var a in guild.Adventurers)
                if (a.Tent is int pitch && !tents.ContainsKey(a)) tents[a] = (PitchTent(a, pitch), pitch);
        }

        bool changed = false;
        foreach (var h in houses.Keys.ToList())
        {
            var (house, stage, building, seed) = houses[h];
            houseOwners.TryGetValue(h, out var owner);
            if (guild.Homes.Contains(h) && h.Stage == stage && h.Building == building && h.Seed == seed && h.Owner == owner) continue;
            Destroy(house);
            houses.Remove(h);
            houseOwners.Remove(h);
            if (!guild.Homes.Contains(h) || !h.Finished || h.IsShop)
            {
                openHouses.Remove(h);
                houseDoors.Remove(h);
            }
            workers.RemoveAll(w => w.House == house || !w.Figure);
            changed = true;
        }
        if (ready)
        {
            foreach (var h in guild.Homes)
                if (!houses.ContainsKey(h) && territory.PlotByPlanId(h.Plot) != null)
                {
                    bool open = h.Finished && !h.IsShop && openHouses.Contains(h);
                    houses[h] = (PlaceHouse(h, open), h.Stage, h.Building, h.Seed);
                    houseOwners[h] = h.Owner;
                    changed = true;
                }
            bool occupancyChanged = false;
            foreach (var plot in territory.Plots)
            {
                bool taken = guild.PlotTaken(plot.PlanId);
                if (plot.Occupied != taken)
                {
                    plot.Occupied = taken;
                    occupancyChanged = true;
                }
            }
            if (occupancyChanged) territory.OnPlotsOccupiedChanged();
        }
        if (!changed) return;
        windows.Clear();
        var dark = Furniture.WindowDark.Material;
        foreach (var (house, _, _, _) in houses.Values)
            foreach (var r in house.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial == dark) windows.Add(r);
        windowsLit = !windowsLit; // the next UpdateTown sets every window, the new ones included
    }

    GameObject PitchTent(Adventurer a, int pitch)
    {
        int seed = SaveFormat.StableHash(a.ViewerId ?? a.Name);
        var go = Furniture.Tent(seed, style, a.Name);
        Vector3 spot = TentSpotWorld(pitch);
        float baseYaw = spot.x < 0f ? -90f : 90f; // entrance (-z) faces towards the main avenue
        var jitter = new Vector3((seed % 7 - 3) * 0.06f, 0, (seed / 7 % 5 - 2) * 0.06f);
        go.transform.SetPositionAndRotation(spot + jitter, Quaternion.Euler(0, baseYaw + (seed / 35 % 17 - 8), 0));
        return go;
    }

    int ResalePriceFor(Home h)
    {
        var plot = HasTerritory() ? territory.PlotByPlanId(h.Plot) : null;
        return guild.ResalePrice(h, plot?.PriceFactor ?? 1.0);
    }

    void RebuildHouse(Home h, bool open)
    {
        if (!houses.TryGetValue(h, out var old)) return;
        var oldHouse = old.house;
        if (oldHouse)
        {
            workers.RemoveAll(w => w.House == oldHouse || !w.Figure);
            windows.RemoveAll(r => !r || r.transform.IsChildOf(oldHouse.transform));
            Destroy(oldHouse);
        }
        else
        {
            workers.RemoveAll(w => !w.Figure);
            windows.RemoveAll(r => !r);
        }
        var newHouse = PlaceHouse(h, open);
        houses[h] = (newHouse, h.Stage, h.Building, h.Seed);
        RegisterHouseWindows(newHouse);
    }

    void RegisterHouseWindows(GameObject house)
    {
        if (!house) return;
        var dark = Furniture.WindowDark.Material;
        var targetMat = (windowsLit ? Furniture.WindowLit : Furniture.WindowDark).Material;
        foreach (var r in house.GetComponentsInChildren<MeshRenderer>())
            if (r.sharedMaterial == dark)
            {
                windows.Add(r);
                r.sharedMaterial = targetMat;
            }
    }

    static void AddHouseBoxCollider(GameObject go, Vector3 center, Vector3 size)
    {
        var box = go.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }

    static void AddFootprintCollider(GameObject go, (float minX, float maxX, float minZ, float maxZ, float height) rect) =>
        AddHouseBoxCollider(go,
            new Vector3((rect.minX + rect.maxX) * 0.5f, rect.height * 0.5f, (rect.minZ + rect.maxZ) * 0.5f),
            new Vector3(rect.maxX - rect.minX, rect.height, rect.maxZ - rect.minZ));

    GameObject PlaceHouse(Home h, bool open = false)
    {
        var plot = territory.PlotByPlanId(h.Plot);
        if (h.IsShop)
        {
            var shopGo = Furniture.Shop(h.Seed, style, h.Owner?.Name);
            shopGo.name = h.Owner != null ? $"Tienda de {h.Owner.Name}" : $"Tienda (parcela {h.Plot + 1})";
            shopGo.transform.SetPositionAndRotation(plot.Center, Quaternion.LookRotation(-plot.FacingDirection));
            var collider = shopGo.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, Furniture.ShopHeight / 2f, 0f);
            collider.size = new Vector3(Furniture.ShopWidth, Furniture.ShopHeight, Furniture.ShopDepth);
            return shopGo;
        }
        bool hollow = open && h.Finished;
        string sign = h.Owner != null ? h.Owner.Name : h.ForSale ? $"EN VENTA {Currency.Format(ResalePriceFor(h))}" : null;
        var go = Furniture.House(h.Seed, style, h.Stage, h.Building, sign, plot.District, hollow);
        go.name = h.Owner != null ? $"Casa de {h.Owner.Name}" : h.ForSale ? $"Casa en venta (parcela {h.Plot + 1})" : $"Casa (parcela {h.Plot + 1})";
        go.transform.SetPositionAndRotation(plot.Center, Quaternion.LookRotation(-plot.FacingDirection));
        if (h.Stage >= HomeStage.Frame)
        {
            // The Boss walks round houses, not through them (the yard stays open).
            var L = Furniture.Layout(h.Seed, h.Stage, plot.District);
            var rects = L.FootprintRects();
            if (hollow)
            {
                // Open main body colliders (walls, plinth, steps, stairs, upper floor and railing); wings stay solid.
                foreach (var box in Furniture.OpenHouseColliderBoxes(L))
                    AddHouseBoxCollider(go, box.center, box.size);
                for (int i = 1; i < rects.Count; i++)
                    AddFootprintCollider(go, rects[i]);

                var doorTf = go.transform.Find("Puerta");
                if (!houseDoors.TryGetValue(h, out var doorState))
                    doorState = houseDoors[h] = new HouseDoorState();
                doorState.Pivot = doorTf;
                doorState.Collider = doorTf ? doorTf.GetComponent<BoxCollider>() : null;
                doorState.LocalDoorStep = L.DoorStep;
                ApplyHouseDoorState(doorState);
            }
            else
            {
                foreach (var rect in rects)
                    AddFootprintCollider(go, rect);
                houseDoors.Remove(h);
            }
        }
        else houseDoors.Remove(h);
        if (h.Building) SpawnBuildWorkers(go, h, Furniture.Layout(h.Seed, h.Stage, plot.District));
        return go;
    }

    void SpawnBuildWorkers(GameObject house, Home h, Furniture.HouseLayout L)
    {
        float wallPad = h.Stage == HomeStage.Foundation ? 0.08f : 0f;
        float frontEdge = L.Front - wallPad;
        float doorSide = L.DoorX >= 0f ? -1f : 1f;
        float minFrontX = L.X - L.W * 0.5f + 0.5f + (L.FrontWingW > 0f && (L.FrontWings == -1 || L.FrontWings == 2) ? L.FrontWingW + 0.4f : 0f);
        float maxFrontX = L.X + L.W * 0.5f - 0.5f - (L.FrontWingW > 0f && (L.FrontWings == 1 || L.FrontWings == 2) ? L.FrontWingW + 0.4f : 0f);
        if (minFrontX > maxFrontX) minFrontX = maxFrontX = L.X + L.DoorX;
        float frontX = Mathf.Clamp(L.X + L.DoorX + doorSide * WorkerDoorSideOffset, minFrontX, maxFrontX);
        float side = L.WingW > 0f ? -L.WingSide : (L.X >= 0f ? -1f : 1f);
        float sideWallX = L.X + side * (L.W * 0.5f + wallPad);

        var spots = new (Vector3 pos, Vector3 wall)[]
        {
            (new Vector3(frontX, 1f, frontEdge - WorkerWallOffset), new Vector3(frontX, 1f, frontEdge)),
            (new Vector3(sideWallX + side * WorkerWallOffset, 1f, L.Z), new Vector3(sideWallX, 1f, L.Z)),
        };
        for (int i = 0; i < WorkersPerBuild; i++)
        {
            int workerSeed = unchecked(h.Seed * 31 + i);
            var root = new GameObject("Obrero del gremio").transform;
            root.SetParent(house.transform, false);
            root.localPosition = spots[i].pos;
            var fig = AdventurerFigure.CreateStaff(root, Attire.Worker, workerSeed, "Obrero del gremio");
            fig.HoldHammer();
            fig.TorsoPitch = WorkerTorsoPitch;
            fig.ArmOverride[0] = new Vector3(HammerDownAngle, 0f, 0f);
            Vector3 wallWorld = house.transform.TransformPoint(spots[i].wall);
            Vector3 dir = wallWorld - root.position;
            fig.FaceNow(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            float phaseOffset = ((workerSeed & 0x7fffffff) % 1000) * 0.001f * HammerPeriod;
            workers.Add(new BuildWorker { House = house, Figure = fig, WallPoint = wallWorld, PhaseOffset = phaseOffset });
        }
    }

    void TickWorkers()
    {
        if (workers.Count == 0) return;
        var view = cam ? cam : Camera.main ? Camera.main.transform : null;
        Vector3 camPos = view ? view.position : Vector3.zero;
        float reachSqr = WorkerAnimReach * WorkerAnimReach;
        float dt = Time.deltaTime;
        float now = Time.time;
        for (int i = workers.Count - 1; i >= 0; i--)
        {
            var w = workers[i];
            if (!w.Figure) { workers.RemoveAt(i); continue; }
            if (view && (w.Figure.transform.position - camPos).sqrMagnitude > reachSqr)
            {
                w.Figure.SetLod(true);
                continue;
            }
            w.Figure.SetLod(false);
            float cycle = Mathf.Repeat((now + w.PhaseOffset) / HammerPeriod, 1f);
            float swing = 0.5f - 0.5f * Mathf.Cos(cycle * Mathf.PI * 2f);
            w.Figure.ArmOverride[0] = new Vector3(Mathf.Lerp(HammerUpAngle, HammerDownAngle, swing), 0f, 0f);
            w.Figure.TorsoPitch = WorkerTorsoPitch;
            w.Figure.Tick(dt, w.WallPoint, false);
        }
    }

    // A house's plot is on the map a moment after loading (Territory lays them out): until then its owner stays up.
    bool HomeOnTheMap(Adventurer a) => !(guild.HomeOf(a) is Home h && h.Finished) || HasTerritory() && territory.PlotByPlanId(h.Plot) != null;

    // From the hall's door to where they go in: along the main avenue to the camp (tents), or along the esplanade and
    // TownPlan.RouteToGuild reversed to the house's own plot and door, never across another plot or the hall.
    public List<Vector3> HomeRoute(Adventurer a)
    {
        var route = new List<Vector3> { GuildHall.EntranceOutside };
        var home = guild.HomeOf(a);
        if (home != null && home.Finished && HasTerritory() && territory.Plan != null
            && territory.PlotByPlanId(home.Plot) is Territory.Plot plot
            && territory.Plan.Plot(home.Plot) is TownPlot planPlot)
        {
            TryAppendPlotFrontRoute(route, TownTuning.MainAvenueAngle, home.Plot, out _);
            Point2 frontMid = planPlot.Row == 0
                ? 0.5 * (planPlot.Corners[0] + planPlot.Corners[1])
                : 0.5 * (planPlot.Corners[3] + planPlot.Corners[2]);
            route.Add(new Vector3((float)frontMid.X, 1f, (float)frontMid.Z));
            var door = plot.Center + Quaternion.LookRotation(-plot.FacingDirection) * Furniture.Layout(home.Seed, home.Stage, plot.District).DoorStep;
            route.Add(new Vector3(door.x, 1f, door.z));
            return route;
        }
        if (home != null && home.Finished) return route; // its plot is not on the map yet (the first second after loading)
        if (a.Tent == null) RefreshTown(); // just summoned: pitched now
        if (HasTerritory() && territory.Plan != null && territory.Plan.TentCapacity > 0)
        {
            var plan = territory.Plan;
            int pitch = Mathf.Abs(a.Tent ?? 0) % plan.TentCapacity;
            var spot = plan.TentSpot(pitch);
            double spotAngle = NormalizeDeg(System.Math.Atan2(spot.Z, spot.X) * Mathf.Rad2Deg);
            double innerAtSpot = plan.Radius(plan.CampInnerBaseRadius, spotAngle);
            double outerAtSpot = plan.Radius(plan.CampOuterBaseRadius, spotAngle);
            double frac = outerAtSpot > innerAtSpot
                ? System.Math.Clamp((spot.Length - innerAtSpot) / (outerAtSpot - innerAtSpot), 0.05, 0.95)
                : 0.5;

            double innerAtMain = plan.Radius(plan.CampInnerBaseRadius, TownTuning.MainAvenueAngle);
            double outerAtMain = plan.Radius(plan.CampOuterBaseRadius, TownTuning.MainAvenueAngle);
            double rAtMain = innerAtMain + frac * (outerAtMain - innerAtMain);
            route.Add(new Vector3(0f, 1f, -(float)rAtMain));

            double delta = ShortestAngleDeltaDeg(TownTuning.MainAvenueAngle, spotAngle);
            double arcLen = System.Math.Abs(delta) * Mathf.Deg2Rad * rAtMain;
            int steps = System.Math.Max(1, (int)System.Math.Ceiling(arcLen / TownTuning.RingStepMetres));
            for (int i = 1; i <= steps; i++)
            {
                double ang = TownTuning.MainAvenueAngle + delta * (i / (double)steps);
                double innerA = plan.Radius(plan.CampInnerBaseRadius, ang);
                double outerA = plan.Radius(plan.CampOuterBaseRadius, ang);
                double r = innerA + frac * (outerA - innerA);
                double rad = ang * Mathf.Deg2Rad;
                route.Add(new Vector3((float)(r * System.Math.Cos(rad)), 1f, (float)(r * System.Math.Sin(rad))));
            }
            float dirToAvenue = spot.X < 0 ? 1f : -1f;
            route.Add(new Vector3((float)spot.X + dirToAvenue * 1.7f, 1f, (float)spot.Z));
            return route;
        }
        return route;
    }

    public struct StrollStop
    {
        public int PlotId; // -1 for a plaza spot
        public float PlazaAngle;
        public Vector3 FaceTarget;
        public bool IsShop;
    }

    public Vector3 PlazaSpot(float angle)
    {
        double rad = angle * Mathf.Deg2Rad;
        return new Vector3((float)(TownTuning.PlazaRadius * System.Math.Cos(rad)), 1f, (float)(TownTuning.PlazaRadius * System.Math.Sin(rad)));
    }

    public Vector3 PlazaSpot(System.Random rng) =>
        PlazaSpot(rng != null ? (float)(rng.NextDouble() * 360.0) : Random.Range(0f, 360f));

    // From the hall's door to the street front of the given plot, along the plaza esplanade and TownPlan.RouteToGuild reversed.
    public List<Vector3> RouteToPlotFront(int planPlotId)
    {
        var route = new List<Vector3> { GuildHall.EntranceOutside };
        TryAppendPlotFrontRoute(route, TownTuning.MainAvenueAngle, planPlotId, out _);
        return route;
    }

    bool TryAppendPlotFrontRoute(List<Vector3> route, double fromPlazaDeg, int planPlotId, out double arrivalAngle)
    {
        arrivalAngle = fromPlazaDeg;
        if (!HasTerritory() || territory.Plan == null || territory.Plan.Plot(planPlotId) == null) return false;
        var planRoute = territory.Plan.RouteToGuild(planPlotId);
        var plazaEntry = planRoute[planRoute.Count - 1];
        arrivalAngle = NormalizeDeg(System.Math.Atan2(plazaEntry.Z, plazaEntry.X) * Mathf.Rad2Deg);
        AppendPlazaArc(route, fromPlazaDeg, arrivalAngle);
        for (int i = planRoute.Count - 1; i >= 0; i--)
        {
            var pt = new Vector3((float)planRoute[i].X, 1f, (float)planRoute[i].Z);
            if (i == planRoute.Count - 1 && route.Count > 0 && (route[route.Count - 1] - pt).sqrMagnitude < 0.001f) continue;
            route.Add(pt);
        }
        return true;
    }

    // Picks up to `count` stroll stops from: plaza arc, own plot/house, another's shop, random plot.
    public List<StrollStop> PickStrollStops(Adventurer a, int count)
    {
        var stops = new List<StrollStop>(count);
        if (count <= 0) return stops;

        var plan = HasTerritory() ? territory.Plan : null;
        // Only plots on the map (inside the open bands and the wall): the plan also has the bands still closed.
        var plots = plan?.Plots?.Where(p => territory.PlotByPlanId(p.Id) != null).ToList();
        var own = a != null ? guild.HomeOf(a) : null;
        bool hasOwn = own != null && plan != null && plan.Plot(own.Plot) != null;
        var otherShops = new List<Home>();
        if (plan != null)
            foreach (var h in guild.Homes)
                if (h.IsShop && h.Owner != null && h.Owner != a && plan.Plot(h.Plot) != null)
                    otherShops.Add(h);

        bool pickedOwn = false;
        var pickedShops = new HashSet<int>();
        int prevPlotId = int.MinValue;
        float prevAngle = (float)TownTuning.MainAvenueAngle;

        for (int s = 0; s < count; s++)
        {
            var kinds = new List<int>(4) { 0 };
            if (hasOwn && !pickedOwn) kinds.Add(1);
            if (otherShops.Exists(h => !pickedShops.Contains(h.Plot) && h.Plot != prevPlotId)) kinds.Add(2);
            // No random plots: nobody wanders to a stranger's plot for no reason (author, 2026-11-20).

            int kind = kinds[rng.Next(kinds.Count)];
            if (kind == 0)
            {
                float angle = (float)NormalizeDeg(prevAngle + 45.0 + rng.NextDouble() * 270.0);
                stops.Add(new StrollStop
                {
                    PlotId = -1,
                    PlazaAngle = angle,
                    FaceTarget = new Vector3(GuildHall.EntranceCenter.x, 1f, GuildHall.EntranceCenter.z),
                });
                prevPlotId = -1;
                prevAngle = angle;
                continue;
            }

            int plotId;
            if (kind == 1)
            {
                plotId = own.Plot;
                pickedOwn = true;
            }
            else if (kind == 2)
            {
                var candidates = otherShops.FindAll(h => !pickedShops.Contains(h.Plot) && h.Plot != prevPlotId);
                plotId = candidates[rng.Next(candidates.Count)].Plot;
                pickedShops.Add(plotId);
            }
            else
            {
                int tries = 0;
                do { plotId = plots[rng.Next(plots.Count)].Id; }
                while (plotId == prevPlotId && ++tries < 8);
            }

            var planRoute = plan.RouteToGuild(plotId);
            var plazaEntry = planRoute[planRoute.Count - 1];
            float plazaAngle = (float)NormalizeDeg(System.Math.Atan2(plazaEntry.Z, plazaEntry.X) * Mathf.Rad2Deg);
            var plot = territory.PlotByPlanId(plotId);
            var tp = plan.Plot(plotId);
            Vector3 face = plot != null
                ? new Vector3(plot.Center.x, 1f, plot.Center.z)
                : new Vector3((float)tp.Centre.X, 1f, (float)tp.Centre.Z);
            bool isShop = otherShops.Exists(h => h.Plot == plotId);
            stops.Add(new StrollStop { PlotId = plotId, PlazaAngle = plazaAngle, FaceTarget = face, IsShop = isShop });
            prevPlotId = plotId;
            prevAngle = plazaAngle;
        }
        return stops;
    }

    public List<Vector3> PlotStreetToPlaza(int planPlotId)
    {
        var pts = new List<Vector3>();
        if (!HasTerritory() || territory.Plan == null || territory.Plan.Plot(planPlotId) == null) return pts;
        var planRoute = territory.Plan.RouteToGuild(planPlotId);
        for (int i = 1; i < planRoute.Count; i++)
            pts.Add(new Vector3((float)planRoute[i].X, 1f, (float)planRoute[i].Z));
        return pts;
    }

    public List<Vector3> PlotStreetFromPlaza(int planPlotId)
    {
        var pts = new List<Vector3>();
        if (!HasTerritory() || territory.Plan == null || territory.Plan.Plot(planPlotId) == null) return pts;
        var planRoute = territory.Plan.RouteToGuild(planPlotId);
        for (int i = planRoute.Count - 2; i >= 0; i--)
            pts.Add(new Vector3((float)planRoute[i].X, 1f, (float)planRoute[i].Z));
        return pts;
    }

    public List<Vector3> PlazaArcPoints(double fromDeg, double toDeg)
    {
        var pts = new List<Vector3>();
        AppendPlazaArc(pts, fromDeg, toDeg);
        return pts;
    }

    public List<Vector3> StrollReturnToEntrance(Vector3 fromPos, int activePlotId)
    {
        var route = new List<Vector3>();
        if (activePlotId >= 0 && HasTerritory() && territory.Plan != null && territory.Plan.Plot(activePlotId) != null)
        {
            var planRoute = territory.Plan.RouteToGuild(activePlotId);
            int nearest = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < planRoute.Count; i++)
            {
                float dx = fromPos.x - (float)planRoute[i].X;
                float dz = fromPos.z - (float)planRoute[i].Z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr) { bestSqr = sqr; nearest = i; }
            }
            for (int i = nearest; i < planRoute.Count; i++)
                route.Add(new Vector3((float)planRoute[i].X, 1f, (float)planRoute[i].Z));
            var plazaEntry = planRoute[planRoute.Count - 1];
            double plazaAngle = NormalizeDeg(System.Math.Atan2(plazaEntry.Z, plazaEntry.X) * Mathf.Rad2Deg);
            AppendPlazaArc(route, plazaAngle, TownTuning.MainAvenueAngle);
        }
        else
        {
            bool onMainAvenue = Mathf.Abs(fromPos.x - GuildHall.EntranceOutside.x) < 10f
                && fromPos.z <= GuildHall.EntranceOutside.z + 1f
                && fromPos.z >= -(float)TownTuning.PlazaRadius + 1f;
            if (!onMainAvenue)
            {
                double curAngle = NormalizeDeg(System.Math.Atan2(fromPos.z, fromPos.x) * Mathf.Rad2Deg);
                AppendPlazaArc(route, curAngle, TownTuning.MainAvenueAngle);
            }
        }
        if (route.Count == 0 || (route[route.Count - 1] - GuildHall.EntranceOutside).sqrMagnitude >= 0.001f)
            route.Add(GuildHall.EntranceOutside);
        return route;
    }

    void AppendPlazaArc(List<Vector3> route, double fromDeg, double toDeg)
    {
        var start = PlazaSpot((float)fromDeg);
        if (route.Count == 0 || (route[route.Count - 1] - start).sqrMagnitude >= 0.001f) route.Add(start);
        double delta = ShortestAngleDeltaDeg(fromDeg, toDeg);
        if (System.Math.Abs(delta) <= 1e-4) return;
        double arcLen = System.Math.Abs(delta) * Mathf.Deg2Rad * TownTuning.PlazaRadius;
        int steps = System.Math.Max(1, (int)System.Math.Ceiling(arcLen / TownTuning.RingStepMetres));
        for (int i = 1; i <= steps; i++)
        {
            double ang = fromDeg + delta * (i / (double)steps);
            route.Add(PlazaSpot((float)ang));
        }
    }

    static double NormalizeDeg(double angle)
    {
        double r = angle % 360.0;
        return r < 0.0 ? r + 360.0 : r;
    }

    static double ShortestAngleDeltaDeg(double fromDeg, double toDeg)
    {
        double d = NormalizeDeg(toDeg - fromDeg);
        if (d > 180.0) d -= 360.0;
        return d;
    }

    void ClearTown()
    {
        foreach (var (tent, _) in tents.Values) Destroy(tent);
        foreach (var (house, _, _, _) in houses.Values) Destroy(house);
        tents.Clear();
        houses.Clear();
        houseOwners.Clear();
        openHouses.Clear();
        houseDoors.Clear();
        permittedHouses.Clear();
        knockedDay.Clear();
        pendingKnockHome = null;
        LastKnockAnswer = null;
        workers.Clear();
        windows.Clear();
    }

    // Finished after StageBuildDays or UpgradeBuildDays: a line per house, and the town redrawn at once.
    void LogBuilt()
    {
        if (guild.BuiltPending.Count == 0) return;
        foreach (var h in guild.BuiltPending)
        {
            if (h.Owner == null) continue;
            Log($"Obra terminada: {StageName(h.Stage)} de {h.Owner.Name} (parcela {h.Plot + 1}{DistrictSuffix(h.Plot)})", LogTab.Town, h.Owner);
            TellViewer(h.Owner, $"tu obra terminó: {StageName(h.Stage)} en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}");
        }
        guild.BuiltPending.Clear();
        RefreshTown();
    }

    static string StageName(HomeStage stage) => DisplayText.Of(stage);

    // ---------- Viewers: !parcela ----------

    // Buys a free plot, or pays for the next stage of the house on it. Says the district, the price and how it went.
    string PlotCommand(Adventurer a)
    {
        var h = guild.HomeOf(a);
        if (h == null)
        {
            if (!HasTerritory() || territory.Plots.Count == 0)
                return "no quedan parcelas libres: el poblado crece cuando llegan más habitantes";

            Territory.Plot cheapest = null;
            int cheapestPrice = int.MaxValue;
            foreach (var p in territory.Plots)
            {
                if (guild.PlotTaken(p.PlanId) || guild.IsBusiness(p.PlanId)) continue;
                int cp = guild.PriceFor(p.PriceFactor);
                if (cheapest == null || cp < cheapestPrice || (cp == cheapestPrice && p.PlanId < cheapest.PlanId))
                {
                    cheapest = p;
                    cheapestPrice = cp;
                }
            }
            if (cheapest == null) return "no quedan parcelas libres: el poblado crece cuando llegan más habitantes";

            if (!(guild.PickPlotFor(a, OpenPlotChoices(), comfortably: false, includeResale: false) is int plotId))
                return $"una parcela en el {DisplayText.Of(cheapest.District)} cuesta {Currency.Format(cheapestPrice)} y tienes {Currency.Format(a.Copper)}";

            var plot = territory.PlotByPlanId(plotId);
            int price = guild.PriceFor(plot.PriceFactor);
            if (!guild.BuyPlot(a, plotId, rng.Next(), plot.PriceFactor))
                return $"una parcela en el {DisplayText.Of(plot.District)} cuesta {Currency.Format(price)} y tienes {Currency.Format(a.Copper)}";

            Log($"{a.Name} compró la parcela {plotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}", LogTab.Town, a);
            RefreshTown();
            Save();
            int foundationFee = guild.WorkerFee(plot.PriceFactor);
            return $"compraste la parcela {plotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}; con !parcela otra vez pagas {DisplayText.HomeStageCost(HomeStage.Foundation, Guild.FoundationWood, Guild.FoundationStone, 0, foundationFee)}";
        }
        if (h.Building) return $"la obra de {StageName(h.Stage + 1)} sigue en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}: tarda un día desde que empezó";
        if (!(guild.NextStage(h) is HomeStage next)) return $"tu {StageName(h.Stage)} en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)} ya es lo mejor que se puede construir";
        double factor = PlotPriceFactor(h.Plot);
        int upgradeCost = guild.UpgradeCostOf(next, factor), fee = guild.WorkerFee(factor), totalCost = upgradeCost + fee;
        if (a.Copper < totalCost)
            return upgradeCost > 0
                ? $"{StageName(next)} cuesta {Currency.Format(upgradeCost)} y {Currency.Format(fee)} de obreros ({Currency.Format(totalCost)}) y tienes {Currency.Format(a.Copper)}"
                : $"{StageName(next)} cuesta {Currency.Format(fee)} de obreros y tienes {Currency.Format(a.Copper)}";
        if (!guild.StartBuilding(a, factor))
        {
            var (woodNeed, stoneNeed) = guild.MaterialsNeeded(a);
            int lackWood = Mathf.Max(0, woodNeed - guild.Owned(a, Guild.WoodId));
            int lackStone = Mathf.Max(0, stoneNeed - guild.Owned(a, Guild.StoneId));
            return $"{StageName(next)} necesita {DisplayText.MissingMaterials(lackWood, lackStone)} más";
        }
        Log(upgradeCost > 0
            ? $"{a.Name} paga {Currency.Format(upgradeCost)} y {Currency.Format(fee)} a los obreros para mejorar su casa a {StageName(next)}"
            : $"{a.Name} paga {Currency.Format(fee)} a los obreros por {StageName(next)} en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}: estará lista en 8 horas", LogTab.Town, a);
        RefreshTown();
        Save();
        return upgradeCost > 0
            ? $"pagaste {Currency.Format(upgradeCost)} y {Currency.Format(fee)} a los obreros para mejorar tu casa a {StageName(next)}: estará lista en un día"
            : $"pagaste {Currency.Format(fee)} a los obreros por {StageName(next)} en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}: estará lista en 8 horas";
    }

    int NextHomeSeed(int current)
    {
        int next = rng.Next();
        return next != current ? next : rng.Next();
    }

    string StyleCommand(Adventurer a)
    {
        var h = guild.HomeOf(a);
        if (h == null) return "primero compra una parcela con !parcela";
        h.Seed = NextHomeSeed(h.Seed);
        Log($"{a.Name} cambió el estilo de su casa en la parcela {h.Plot + 1}", LogTab.Town, a);
        RefreshTown();
        Save();
        return $"cambiaste el estilo de tu casa en la parcela {h.Plot + 1}";
    }

    string HomeStatus(Adventurer a)
    {
        var h = guild.HomeOf(a);
        if (h == null) return "duerme en su carpa";
        string nextText = !h.Building && guild.NextStage(h) is HomeStage ? $", siguiente: {NextStageCostText(h)}" : "";
        return $"parcela {h.Plot + 1}{DistrictPriceSuffix(h.Plot)}: {(h.Stage == HomeStage.Plot ? "sin construir" : StageName(h.Stage))}"
            + (h.Building ? $", obra de {StageName(h.Stage + 1)} en curso" : nextText) + (h.Finished ? "" : "; duerme en su carpa");
    }

    // ---------- The I panel: the plot price and what the guild does with resources ----------

    static readonly string[] UseNames = { "Corona", "vitrina", "no compra" }; // ResourceUse order
    int townRow; // what ←→ change in the I panel: 0 the buying price, 1 display case summary (read-only), then each resource listed

    // The resources the guild deals with: in stock, on display or with a setting of their own, in the data's order.
    List<Resource> ResourceRows() => narrative.Resources.FindAll(r => guild.Stock.ContainsKey(r.Id) || guild.ShopUnitsOf(r.Id) > 0 || guild.Uses.ContainsKey(r.Id));

    int PlotPrice(Territory.Plot plot)
    {
        if (plot == null) return guild.PlotPrice;
        var tp = HasTerritory() ? territory.Plan?.Plot(plot.PlanId) : null;
        return tp != null
            ? guild.PriceFor(tp)
            : guild.PriceFor(guild.IsBusiness(plot.PlanId) ? TownTuning.PriceFactor(plot.District, true) : plot.PriceFactor);
    }

    Territory.Plot LookedAtPlot()
    {
        if (!cam || !HasTerritory()) return null;
        var ray = new Ray(cam.position, cam.forward);
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance) || distance > PlotPaintReach)
            return null;
        return territory.PlotAt(ray.GetPoint(distance));
    }

    Territory.Plot LookedAtFreePlot()
    {
        var plot = LookedAtPlot();
        return plot != null && !plot.Occupied && !guild.PlotTaken(plot.PlanId) ? plot : null;
    }

    Home LookedAtHome()
    {
        if (!cam || !HasTerritory()) return null;
        var ray = new Ray(cam.position, cam.forward);
        if (Physics.Raycast(ray, out var hit, PlotPaintReach))
            foreach (var pair in houses)
                if (pair.Value.house == hit.collider.gameObject)
                    return pair.Key.IsShop ? null : pair.Key;
        var plot = LookedAtPlot();
        return plot != null ? guild.Homes.Find(h => h.Plot == plot.PlanId && !h.IsShop) : null;
    }

    void TogglePlotUse(Territory.Plot target)
    {
        if (target == null || guild == null || !HasTerritory()) return;
        bool nextUse = !guild.IsBusiness(target.PlanId);
        if (!guild.SetPlotUse(target.PlanId, nextUse)) return;
        territory.RefreshSign(target.PlanId);
        Log($"Parcela {target.PlanId + 1} ({DisplayText.Of(target.District)}): para {(nextUse ? "negocio" : "casa")} ({Currency.Format(PlotPrice(target))})", LogTab.Town);
        Save();
    }

    void TownKeys(Keyboard keyboard)
    {
        if (keyboard.iKey.wasPressedThisFrame) { showTown = !showTown; showReports = showWall = false; }
        if (!showTown) return;
        if (keyboard.tKey.wasPressedThisFrame && LookedAtFreePlot() is Territory.Plot target)
            TogglePlotUse(target);
        var rows = ResourceRows();
        townRow = Mathf.Clamp(townRow + (keyboard.downArrowKey.wasPressedThisFrame ? 1 : keyboard.upArrowKey.wasPressedThisFrame ? -1 : 0), 0, rows.Count + 1);
        int change = keyboard.rightArrowKey.wasPressedThisFrame ? 1 : keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 0;
        if (change != 0)
        {
            if (townRow == 0)
            {
                guild.SetBuyShare(guild.BuyShare + change * Guild.BuyShareStep);
                Log($"El gremio compra recursos al {guild.BuyShare} % del precio de la Corona", LogTab.Sales);
                Save();
            }
            else if (townRow >= 2)
            {
                var r = rows[townRow - 2];
                if (guild.UseOf(r.Id) != ResourceUse.Shop)
                {
                    var use = guild.UseOf(r.Id) == ResourceUse.Crown ? ResourceUse.NotBought : ResourceUse.Crown;
                    guild.SetUse(r.Id, use);
                    Log($"{Capital(r.Units)}: {UseNames[(int)use]}", LogTab.Sales);
                    Save();
                }
            }
        }
        int step = keyboard.uKey.wasPressedThisFrame ? 1 : keyboard.yKey.wasPressedThisFrame ? -1 : 0;
        if (step == 0) return;
        int before = guild.PlotPrice;
        guild.SetPlotPrice(guild.PlotPrice + step * Guild.PlotPriceStep);
        if (guild.PlotPrice == before) return;
        Log($"Precio de la parcela: {Currency.Format(guild.PlotPrice)}", LogTab.Town);
        if (HasTerritory()) territory.RefreshSignPrices();
        Save();
    }

    static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

    void DrawTown()
    {
        float panelW = Mathf.Min(460f * UiTheme.Scale, Screen.width * 0.42f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        int sold = guild.Homes.Count(h => !h.ForSale), plots = territory ? territory.Plots.Count : 0;
        GUILayout.Label("[ Poblado ]", UiTheme.WindowTitle, GUILayout.Width(textW));
        var aimed = LookedAtFreePlot();
        if (aimed != null)
        {
            bool business = guild.IsBusiness(aimed.PlanId);
            GUILayout.Label($"Parcela bajo la mira: #{aimed.PlanId + 1} · {DisplayText.Of(aimed.District)} · "
                + $"{(business ? "negocio" : "casa")} · {Currency.Format(PlotPrice(aimed))} (T: pasar a {(business ? "casa" : "negocio")})", UiTheme.WindowText, GUILayout.Width(textW));
        }
        else
        {
            GUILayout.Label("Parcela bajo la mira: ninguna (apunta a una parcela libre a menos de 30 m)", UiTheme.WindowText, GUILayout.Width(textW));
        }
        GUILayout.Label($"Parcelas: {sold} vendidas, {Mathf.Max(0, plots - sold)} libres · precio base {Currency.Format(guild.PlotPrice)} "
            + $"({Currency.Format(Guild.MinPlotPrice)}-{Currency.Format(Guild.MaxPlotPrice)}) · {tents.Count} carpas", UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label($"Barrios: {DisplayText.Of(District.Noble)} {Currency.Format(guild.PriceFor(TownTuning.NoblePriceFactor))} · "
            + $"{DisplayText.Of(District.Middle)} {Currency.Format(guild.PriceFor(TownTuning.MiddlePriceFactor))} · "
            + $"{DisplayText.Of(District.Outer)} {Currency.Format(guild.PriceFor(TownTuning.OuterPriceFactor))}", UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label($"Hoy: Corona {Currency.Format(guild.ResourceIncomeToday)} · vitrina {Currency.Format(guild.ShopIncomeToday)} · parcelas y obras "
            + $"{Currency.Format(guild.TownIncomeToday)} · pagado por recursos {Currency.Format(guild.PaidForResourcesToday)}", UiTheme.WindowText, GUILayout.Width(textW));
        foreach (var h in guild.Homes)
            GUILayout.Label(h.IsShop
                ? $"   {h.Owner?.Name ?? "?"}: tienda en parcela {h.Plot + 1}{DistrictSuffix(h.Plot)} ({h.ShopForSale.Values.Sum()}/{Guild.ShopSaleUnits} a la venta)" + (h.Owed > 0 ? $" · debe {Currency.Format(h.Owed)}" : "")
                : h.Owner != null
                ? $"   {h.Owner.Name}: {HomeStatus(h.Owner)}"
                : $"   EN VENTA: parcela {h.Plot + 1}{DistrictSuffix(h.Plot)} ({(h.Stage == HomeStage.Plot ? "sin construir" : StageName(h.Stage))}) · {Currency.Format(ResalePriceFor(h))}",
                UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Space(6);
        string Mark(int row) => row == townRow ? ">" : "  ";
        GUILayout.Label($"Recursos · almacén {guild.StockUnits}/{Guild.StockCapacity}, hoy valen {Currency.Format(guild.StockValue)}", UiTheme.WindowTitle, GUILayout.Width(textW));
        GUILayout.Label("↑↓: elegir   ←→: cambiar   C en el mostrador: vender a la Corona todo menos lo de la vitrina", UiTheme.WindowSmall, GUILayout.Width(textW));
        Color prevColor = GUI.contentColor;
        GUI.contentColor = townRow == 0 ? UiTheme.AccentColor : prevColor;
        GUILayout.Label($"{Mark(0)} Compra a los aventureros al {guild.BuyShare} % del precio de la Corona ({Guild.MinBuyShare}-{Guild.MaxBuyShare} %)", UiTheme.WindowText, GUILayout.Width(textW));
        GUI.contentColor = townRow == 1 ? UiTheme.AccentColor : prevColor;
        GUILayout.Label($"{Mark(1)} Vitrinas: {guild.BuiltCount(Building.DisplayCase)} · {guild.ShopUnits}/{guild.ShopCapacity} a la venta · E en una vitrina para elegir qué vender", UiTheme.WindowText, GUILayout.Width(textW));
        var rows = ResourceRows();
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0, shown = guild.ShopUnitsOf(r.Id);
            int today = guild.PriceToday(r), yesterday = guild.PriceOn(r, guild.Day - 1);
            string trend = today > yesterday ? "▲" : today < yesterday ? "▼" : "=";
            var use = guild.UseOf(r.Id);
            string useLabel = use == ResourceUse.Shop ? "en vitrina" : UseNames[(int)use];
            GUI.contentColor = townRow == i + 2 ? UiTheme.AccentColor : prevColor;
            GUILayout.Label($"{Mark(i + 2)} {units} {(units == 1 ? r.Unit : r.Units)}{(shown > 0 ? $" (+{shown} en vitrina)" : "")}: {Currency.Format(today)} {trend}"
                + $" · paga {Currency.Format(guild.BuyPrice(r))} · {useLabel}", UiTheme.WindowText, GUILayout.Width(textW));
        }
        GUI.contentColor = prevColor;
        GUILayout.Label("I: cerrar   Y/U: precio de la parcela   T: casa o negocio en la parcela apuntada", UiTheme.WindowSmall, GUILayout.Width(textW));
    }
}

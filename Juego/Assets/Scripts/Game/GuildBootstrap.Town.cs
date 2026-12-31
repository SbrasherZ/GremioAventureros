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
    const float SideDoorStreetOffset = 1.5f; // metres out into the street or alley when walking round to a side door
    const float PlotAskPatience = 180f;
    const double PlotAskCooldownDays = 2.0, PlotTimeoutCooldownDays = 1.0;
    const float TradeAskPatience = 180f;
    const double TradeAskCooldownDays = 0.5; // after an accept, a reject or a timeout
    Territory territory;
    GameObject square;
    GameObject plazaCampfire, campCampfire, plazaAlchemyTable; // the plaza's go with the square; the camp's with the town
    public GameObject PlazaCampfire => plazaCampfire; // read-only, for the PlayMode tests
    public GameObject CampCampfire => campCampfire;
    public GameObject PlazaAlchemyTable => plazaAlchemyTable;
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
    enum TownInteractableKind { None, Shop, HouseDoor }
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
    bool showPlotNote, showTradeNote;
    readonly Dictionary<Adventurer, double> plotAskCooldownUntil = new Dictionary<Adventurer, double>();
    readonly Dictionary<Adventurer, double> tradeAskCooldownUntil = new Dictionary<Adventurer, double>();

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
        plazaCampfire = Furniture.Campfire(style);
        plazaCampfire.transform.position = Furniture.PlazaCampfireSpot(GuildHall.EntranceCenter);
        Furniture.AddSolid(plazaCampfire, Vector3.zero, Furniture.CampfireSolidMetres, Furniture.CampfireSolidMetres);
        plazaCampfire.transform.SetParent(square.transform, true);

        plazaAlchemyTable = Furniture.Create(FurnitureType.AlchemyTable, 7711, style);
        plazaAlchemyTable.transform.SetPositionAndRotation(Furniture.PlazaAlchemySpot(GuildHall.EntranceCenter), Quaternion.Euler(0f, 35f, 0f));
        Furniture.AddCollider(plazaAlchemyTable);
        plazaAlchemyTable.transform.SetParent(square.transform, true);
    }

    void UpdateTown()
    {
        if (Time.time >= nextTownCheck)
        {
            nextTownCheck = Time.time + TownCheckSeconds;
            ShopForHomes();
            AskForTrade(); // after the homes: whoever has both asks for the plot first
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

    // Only the houses open to walk into have an inside.
    public bool IsInTownHouse(Vector3 p)
    {
        if (openHouses.Count == 0 || !HasTerritory()) return false;
        foreach (var h in openHouses)
            if (houses.TryGetValue(h, out var entry) && entry.house && IsBossInsideHouse(h, entry.house.transform, p)) return true;
        return false;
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

    TownInteractableKind NearestTownInteractable(out Home shop, out Home doorHome)
    {
        shop = NearbyShop(out float shopSq);
        doorHome = NearbyOpenHouseDoor(out float doorSq);
        // Shop door wins ties against a house door; only a strictly nearer house door wins over it.
        if (shop != null && (doorHome == null || shopSq <= doorSq)) return TownInteractableKind.Shop;
        if (doorHome != null) return TownInteractableKind.HouseDoor;
        return TownInteractableKind.None;
    }

    void UpdateHouseDoors(Keyboard keyboard)
    {
        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame) return;
        if (building || NearGate() || (AtCounter && HasCounterRequest) || AtBossChair || AtStorage || (BossRole && AtShopCounter)) return;
        if (NearestTownInteractable(out _, out var doorHome) != TownInteractableKind.HouseDoor) return;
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
        var ownerNpc = owner != null ? System.Array.Find(NpcsThisFrame(), n => n && n.Data == owner) : null;
        bool inHome = ownerNpc != null && ownerNpc.Current == AdventurerNpc.State.Home;
        bool nearbyVisible = ownerNpc != null && ownerNpc.Visible
            && (new Vector2(ownerNpc.transform.position.x - doorStepWorld.x, ownerNpc.transform.position.z - doorStepWorld.z)).sqrMagnitude <= OwnerAroundDistance * OwnerAroundDistance;
        bool ownerAround = inHome || nearbyVisible;
        bool asleep = inHome && guild.SleepTime(owner);
        int regard = DoorKnock.Regard(guild, owner);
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
        var ownerNpc = owner != null ? System.Array.Find(NpcsThisFrame(), n => n && n.Data == owner) : null;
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
        if (!AdventurerMode) DoorKnock.RememberVisit(owner, answer, guild.Day, null);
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
                    if (ActivePlotRequest == null && !IsPlotAskOnCooldown(a)
                        && guild.PickPlotFor(a, OpenPlotChoices(), comfortably: true) is int plotId
                        && territory.PlotByPlanId(plotId) != null)
                    {
                        var npc = System.Array.Find(NpcsThisFrame(), n => n.Data == a);
                        if (npc != null && npc.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting
                            && !IsPreparedForOuting(a) && !SaidYesToTheBoss(npc) && !GoesToBed(npc) && !InAnyParty(npc))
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
                                ? $"{a.ShownName} paga {Currency.Format(upgradeCost)} y {Currency.Format(fee)} a los obreros para mejorar su casa a {StageName(next)}"
                                : $"{a.ShownName} paga {Currency.Format(fee)} a los obreros por {StageName(next)} en la parcela {home.Plot + 1}{DistrictSuffix(home.Plot)}: estará lista en 8 horas", LogTab.Town, a);
                            bought = true;
                        }
                        else
                        {
                            var (woodNeed, stoneNeed) = guild.MaterialsNeeded(a);
                            if ((woodNeed > 0 || stoneNeed > 0) && waitingMaterials.Add(a))
                            {
                                int lackWood = Mathf.Max(0, woodNeed - guild.Owned(a, Guild.WoodId));
                                int lackStone = Mathf.Max(0, stoneNeed - guild.Owned(a, Guild.StoneId));
                                Log($"{a.ShownName} espera materiales para {StageName(next)} en la parcela {home.Plot + 1}{DistrictSuffix(home.Plot)} (faltan {DisplayText.MissingMaterials(lackWood, lackStone)})", LogTab.Town, a);
                            }
                        }
                    }
                }
            }
            if (ActivePlotRequest?.Party[0]?.Data != a && guild.ShopOf(a) == null && territory.Plan != null
                && guild.PickShopPlotFor(a, territory.Plan) is TownPlot shopPlot
                && (merchant || (SaveFormat.StableHash(a.Name + "/" + guild.Day) & 0x7fffffff) % 100 < Guild.ShopOpenChance * 100)) // one roll per NPC per day for non-merchants: this runs every second
            {
                double factor = TownTuning.PriceFactor(shopPlot.District, true);
                var resaleShop = guild.ResaleHome(shopPlot.Id);
                int price = resaleShop != null && resaleShop.IsShop && resaleShop.GuildBuilt
                    ? guild.ResalePrice(resaleShop, factor)
                    : guild.PriceFor(factor);
                if (guild.BuyShopPlot(a, shopPlot.Id, rng.Next(), factor))
                {
                    if (resaleShop == null) PickWidestDoor(shopPlot.Id);
                    var shop = guild.ShopOf(a);
                    Log(shop != null && shop.Owed > 0
                        ? $"{a.ShownName} abre una tienda en la parcela {shopPlot.Id + 1} (anticipo {Currency.Format(price - shop.Owed)}, debe {Currency.Format(shop.Owed)})"
                        : $"{a.ShownName} abre una tienda en la parcela {shopPlot.Id + 1} por {Currency.Format(price)}", LogTab.Town, a);
                    bought = true;
                }
            }
        }
        if (bought) SaveSoon();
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
        var req = new CounterRequest
        {
            Kind = CounterRequestKind.Plot,
            State = CounterRequestState.Queued,
            PlotId = plotId,
            PatienceCap = PlotAskPatience,
        };
        req.Party.Add(npc);
        req.OfferedPlotIds.Add(plotId);
        counterRequests.Add(req);
        showPlotNote = false;
        npc.AskForPlot(GuildHall.PlotRequestSpot);
    }

    void ClearPlotRequest(CounterRequest req)
    {
        if (req == null) return;
        bool wasActive = req == ActivePlotRequest;
        counterRequests.Remove(req);
        if (wasActive && ActivePlotRequest == null) ClosePlotNote();
    }

    void ResetPlotState()
    {
        ClosePlotNote();
        CloseTradeNote();
        counterRequests.RemoveAll(r => !IsMissionRequest(r));
        plotAskCooldownUntil.Clear();
        tradeAskCooldownUntil.Clear();
    }

    bool IsAskedPlotValid(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0) return false;
        var asker = req.Party[0];
        if (asker == null || asker.Data == null || guild.HomeOf(asker.Data) != null) return false;
        if (!HasTerritory() || territory.PlotByPlanId(req.PlotId) == null) return false;
        if (guild.IsBusiness(req.PlotId)) return false;
        return guild.ResaleHome(req.PlotId) != null || !guild.PlotTaken(req.PlotId);
    }

    void ShowPlotBubble(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0) return;
        var asker = req.Party[0];
        if (asker != null) ShowBubble(asker, "Quiero comprar una parcela");
        req.NextBubbleAt = Time.time + RequestBubbleEvery;
    }

    void UpdatePlotRequest()
    {
        for (int i = counterRequests.Count - 1; i >= 0; i--)
        {
            var req = counterRequests[i];
            if (req.Kind != CounterRequestKind.Plot) continue;
            var asker = req.Party.Count > 0 ? req.Party[0] : null;
            if (!asker || asker.Current != AdventurerNpc.State.AskingPlot)
            {
                ClearPlotRequest(req);
                continue;
            }
            if (GoesToBed(asker) && !(PlotNoteShown && req == ActivePlotRequest)) // not with its paper in the Boss's hands
            {
                ClearPlotRequest(req);
                asker.SendToBed();
                continue;
            }
            if (!IsAskedPlotValid(req))
            {
                if (!req.PlotRepicked && guild.PickPlotFor(asker.Data, OpenPlotChoices(req.OfferedPlotIds), comfortably: true) is int replacementId)
                {
                    req.PlotRepicked = true;
                    req.PlotId = replacementId;
                    req.OfferedPlotIds.Add(replacementId);
                    req.PlotNoOtherLeft = false;
                }
                else
                {
                    ClearPlotRequest(req);
                    asker.Rest();
                    continue;
                }
            }
            if (!asker.AtPlotSpot) continue;
            if (!req.Arrived)
            {
                req.Arrived = true;
                ShowPlotBubble(req);
            }
            else if (req.State != CounterRequestState.Processing && Time.time >= req.NextBubbleAt)
            {
                ShowPlotBubble(req);
            }
            if (req.State == CounterRequestState.Processing) continue;
            if (!(PlotNoteShown && req == ActivePlotRequest)) req.QueueWait += Time.deltaTime; // deciding is not waiting
            if (req.QueueWait >= req.PatienceCap)
            {
                var a = asker.Data;
                Log($"{a.ShownName} se cansó de esperar la parcela", LogTab.Town, a);
                plotAskCooldownUntil[a] = CurrentGameDays() + PlotTimeoutCooldownDays;
                ClearPlotRequest(req);
                asker.Rest();
            }
        }
    }

    // ---------- Purchases and sales asked at the counter, with no receptionist (rules in CounterTrade.cs) ----------

    // One idle adventurer with something to buy or sell walks to the shop counter and asks.
    void AskForTrade()
    {
        var counter = ShopCounterPiece;
        if (!counter || !HasTerritory() || territory.Plots.Count == 0 || ActiveTradeRequest != null) return;
        AdventurerNpc[] npcs = null;
        AdventurerNpc FreeNpc(Adventurer a)
        {
            npcs ??= NpcsThisFrame();
            var npc = System.Array.Find(npcs, n => n.Data == a);
            return npc != null && npc.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting
                && !IsPreparedForOuting(a) && !SaidYesToTheBoss(npc) && !GoesToBed(npc) && !InAnyParty(npc) ? npc : null; // a group called away in the middle of a deal leaves without a word
        }
        if (!(guild.NextTradeAsker(tradeAskCooldownUntil, CurrentGameDays(), a => FreeNpc(a) != null, WishesDue) is TradeOffer offer)) return;
        if (offer.Wish != null) nextWishAt = Time.time + WishEvery;
        var req = new CounterRequest { Kind = CounterRequestKind.Trade, Offer = offer, PatienceCap = TradeAskPatience };
        req.Party.Add(FreeNpc(offer.Adventurer));
        counterRequests.Add(req);
        SendToShopCounter(req, counter);
    }

    // In front of the shop counter (its front is local -z), as far from it as the reception queue is from its own counter.
    static Vector3 ShopAskSpot(Transform counter)
    {
        var spot = counter.position + counter.rotation * Vector3.forward * GuildHall.CounterFrontZ;
        spot.y = 1f;
        return spot;
    }

    void SendToShopCounter(CounterRequest req, Transform counter)
    {
        req.Spot = ShopAskSpot(counter);
        req.Arrived = false;
        req.Party[0].AskForPlot(req.Spot, new Vector3(counter.position.x, 1f, counter.position.z));
    }

    void UpdateTradeRequest()
    {
        var req = ActiveTradeRequest;
        if (req == null) return;
        var asker = req.Party[0];
        if (!asker || asker.Current != AdventurerNpc.State.AskingPlot)
        {
            counterRequests.Remove(req);
            PutBack();
            return;
        }
        if (GoesToBed(asker) && !req.Fetching && !showTradeNote)
        {
            counterRequests.Remove(req);
            asker.SendToBed();
            return;
        }
        if (req.Offer.Wish != null) { UpdateWish(req, ShopCounterPiece); return; }
        var offer = guild.NextTradeOffer(asker.Data); // null too once a receptionist is hired
        var counter = ShopCounterPiece;
        if (!counter || offer == null || offer.Selling != req.Offer.Selling)
        {
            counterRequests.Remove(req);
            asker.Rest();
            return;
        }
        req.Offer = offer;
        if (ShopAskSpot(counter) != req.Spot) SendToShopCounter(req, counter); // the Boss moved it
        if (!asker.AtPlotSpot) return;
        if (!req.Arrived || Time.time >= req.NextBubbleAt)
        {
            req.Arrived = true;
            ShowBubble(asker, offer.Selling ? "Quiero vender" : "Quiero comprar");
            req.NextBubbleAt = Time.time + RequestBubbleEvery;
        }
        if (showTradeNote || showShowcaseMenu) return; // deciding is not waiting, nor is looking at the prices from its paper
        req.QueueWait += Time.deltaTime;
        if (req.QueueWait < req.PatienceCap) return;
        Log($"{asker.Data.ShownName} se cansó de esperar en el mostrador", LogTab.Sales, asker.Data);
        EndTradeRequest(req);
    }

    // "9 fardos de trigo", "5 tablones de roble y 2 bloques de piedra".
    string TradeItems(TradeOffer offer, IReadOnlyDictionary<string, int> chosenUnits = null)
    {
        if (offer.Armour != null) return GearText.ArmourPhrase(offer.Armour);
        var haul = new Haul();
        foreach (var (id, units) in offer.Items)
        {
            int take = chosenUnits != null && chosenUnits.TryGetValue(id, out int u) ? Mathf.Clamp(u, 0, units) : units;
            if (take > 0 && guild.Story.FindResource(id) is Resource r)
                haul.Items.Add((r, take));
        }
        return haul.Describe();
    }

    void AcceptTradeRequest(CounterRequest req)
    {
        var offer = req.Offer;
        var a = offer.Adventurer;
        if (offer.Selling) SyncTradeSelection(offer);
        var chosen = offer.Selling ? tradeSelectedUnits : null;
        int paid = guild.TradePrice(offer, chosen);
        string itemsDesc = TradeItems(offer, chosen);
        if (!guild.AcceptTrade(offer, chosen)) return;
        Log($"El Jefe le {(offer.Selling ? "compró" : "vendió")} {itemsDesc} a {a.ShownName} por {Currency.Format(paid)}", LogTab.Sales, a);
        if (!offer.Selling && offer.Items.Count > 0 && offer.Items[0].resourceId == ShowcaseTuning.CanteenId)
        {
            req.Party[0].ShowTradeProp(ConsumableKind.Water, 2.2f);
            req.Party[0].Figure?.Gesture();
            ShowBubble(req.Party[0], "¡Listo para el camino!");
        }
        EndTradeRequest(req);
        Save();
    }

    void RejectTradeRequest(CounterRequest req)
    {
        var a = req.Offer.Adventurer;
        Log($"El Jefe rechazó la {(req.Offer.Selling ? "venta" : "compra")} de {a.ShownName}", LogTab.Sales, a);
        EndTradeRequest(req);
    }

    // Answered or timed out: the asker leaves and waits before asking again.
    void EndTradeRequest(CounterRequest req)
    {
        var asker = req.Party[0];
        tradeAskCooldownUntil[asker.Data] = CurrentGameDays() + TradeAskCooldownDays;
        counterRequests.Remove(req);
        CloseTradeNote();
        asker.Rest();
    }

    void OpenTradeNote()
    {
        ResetTradeSelection();
        LayOnCounter();
        showTradeNote = true;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseTradeNote()
    {
        if (!showTradeNote) return;
        showTradeNote = false;
        HudKit.Settle(); // a second Q would turn away the group in line, whose paper nobody has opened
        ResetTradeSelection();
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    bool TradeNoteOpen(Keyboard keyboard)
    {
        if (!showTradeNote) return false;
        var req = ArrivedTradeRequest;
        if (req == null) { CloseTradeNote(); return false; }
        if (req.Offer.Wish != null) { WishNoteKeys(keyboard, req); return true; }
        if (keyboard.escapeKey.wasPressedThisFrame) CloseTradeNote();
        else if (keyboard.eKey.wasPressedThisFrame) AcceptTradeRequest(req); // does nothing while blocked
        else if (keyboard.rKey.wasPressedThisFrame) { CloseTradeNote(); OpenShowcaseMenu(); }
        else if (keyboard.qKey.wasPressedThisFrame) RejectTradeRequest(req);
        return true;
    }

    void OpenPlotNote()
    {
        if (ActivePlotRequest == null) return;
        showPlotNote = true;
        showReports = showWall = showTown = false;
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
        var req = ActivePlotRequest;
        if (req == null) { ClosePlotNote(); return false; }
        if (keyboard.escapeKey.wasPressedThisFrame) { ClosePlotNote(); return true; }
        if (keyboard.eKey.wasPressedThisFrame) { SellAskedPlot(req); return true; }
        if (keyboard.rKey.wasPressedThisFrame) { if (!req.PlotNoOtherLeft) AskAnotherPlot(req); return true; }
        if (keyboard.qKey.wasPressedThisFrame) { CancelPlotRequest(req); return true; }
        return true;
    }

    void SellAskedPlot(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0) return;
        var asker = req.Party[0];
        var a = asker.Data;
        var plot = HasTerritory() ? territory.PlotByPlanId(req.PlotId) : null;
        if (plot == null || !IsAskedPlotValid(req))
        {
            ClearPlotRequest(req);
            asker.Rest();
            return;
        }
        var resale = guild.ResaleHome(req.PlotId);
        int price = resale != null ? guild.ResalePrice(resale, plot.PriceFactor) : guild.PriceFor(plot.PriceFactor);
        if (a.Copper < price)
        {
            Log($"A {a.ShownName} ya no le alcanza para la parcela {req.PlotId + 1} ({Currency.Format(price)})", LogTab.Town, a);
            return; // the note stays: another plot can still be offered
        }
        if (guild.BuyPlot(a, req.PlotId, rng.Next(), plot.PriceFactor))
        {
            if (resale == null) PickWidestDoor(req.PlotId);
            Log(resale != null
                ? $"{a.ShownName} compró la casa en reventa de la parcela {req.PlotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}"
                : $"{a.ShownName} compró la parcela {req.PlotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}", LogTab.Town, a);
            CardForFinishedHome(resale);
            RefreshTown();
            Save();
        }
        ClearPlotRequest(req);
        asker.Rest();
    }

    void AskAnotherPlot(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0 || req.PlotNoOtherLeft) return;
        var a = req.Party[0].Data;
        int? next = guild.PickPlotFor(a, OpenPlotChoices(req.OfferedPlotIds), comfortably: true);
        if (next == null && req.OfferedPlotIds.Count > 1) // all seen: round again, for one passed over by mistake
        {
            req.OfferedPlotIds.Clear();
            req.OfferedPlotIds.Add(req.PlotId);
            next = guild.PickPlotFor(a, OpenPlotChoices(req.OfferedPlotIds), comfortably: true);
        }
        if (next is int nextPlotId)
        {
            req.PlotId = nextPlotId;
            req.OfferedPlotIds.Add(nextPlotId);
            Log($"{a.ShownName} pide otra parcela", LogTab.Town, a);
        }
        else
        {
            req.PlotNoOtherLeft = true;
        }
    }

    void CancelPlotRequest(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0) return;
        var asker = req.Party[0];
        var a = asker.Data;
        Log($"El Jefe no le vendió la parcela a {a.ShownName}", LogTab.Town, a);
        plotAskCooldownUntil[a] = CurrentGameDays() + PlotAskCooldownDays;
        ClearPlotRequest(req);
        asker.Rest();
    }

    Vector2 centredNoteScroll; // party, plot and trade notes: only one is open at a time
    // Content height per note (party, plot, trade), measured on the last repaint, so each note is as tall as what it holds.
    readonly float[] centredNoteContentHeight = new float[3];
    int centredNoteKind;
    const int PartyNoteKind = 0, PlotNoteKind = 1, TradeNoteKind = 2;
    const float UnmeasuredNoteHeight = 320f; // first frame of a note, before its rows were measured

    void DrawPlotNote()
    {
        var req = ActivePlotRequest;
        if (!showPlotNote || req == null) return;
        var plot = HasTerritory() ? territory.PlotByPlanId(req.PlotId) : null;
        if (plot == null) return;
        HudKit.BeginOverlay();
        DrawPlotPaper(req, out bool sell, out bool another, out bool cancel);
        HudKit.EndOverlay();

        if (sell) SellAskedPlot(req);
        else if (another) AskAnotherPlot(req);
        else if (cancel) CancelPlotRequest(req);
    }

    void DrawTradeNote()
    {
        var req = ArrivedTradeRequest;
        if (!showTradeNote || req == null) return;
        if (req.Offer.Wish != null) { DrawWishNote(req); return; }

        BeginCentredNote(TradeNoteKind);
        DrawTradeRequestContent(req, out bool accept, out bool refuse);
        float s = UiTheme.Scale;
        GUILayout.Space(Mathf.Round(4f * s));
        bool browse = UiTheme.FitButton("Abrir el mostrador (R)", noteButtonStyle, Mathf.Round(BossButtonHeight * s));
        EndCentredNote();

        if (accept) AcceptTradeRequest(req);
        else if (refuse) RejectTradeRequest(req);
        else if (browse) { CloseTradeNote(); OpenShowcaseMenu(); }
    }

    // A parchment note in the middle of the screen; EndCentredNote adds the Esc hint and closes it.
    void BeginCentredNote(int kind, bool left = false)
    {
        centredNoteKind = kind;
        EnsurePartyNoteStyles();

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(PartyNoteWidth * s), Screen.width - 40f);
        float maxH = Screen.height - 40f - noteBoxStyle.padding.vertical;
        // A scroll view fills all the height it may take; giving it the measured content height keeps the note
        // as tall as its rows (more items, taller note) and scrolls only past the screen.
        float measured = centredNoteContentHeight[kind];
        float h = Mathf.Min(measured > 0f ? measured : Mathf.Round(UnmeasuredNoteHeight * s), maxH);
        GUILayout.BeginArea(new Rect(0f, 0f, Screen.width, Screen.height));
        GUILayout.BeginVertical();
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (left) GUILayout.Space(Mathf.Round(20f * s)); else GUILayout.FlexibleSpace();
        GUILayout.BeginVertical(noteBoxStyle, GUILayout.Width(width));
        bool fits = measured > 0f && measured <= maxH; // no scroll bar when every row is on screen
        centredNoteScroll = GUILayout.BeginScrollView(centredNoteScroll, false, false, GUIStyle.none,
            fits ? GUIStyle.none : GUI.skin.verticalScrollbar, GUILayout.Height(h));
        GUILayout.BeginVertical();
    }

    void EndCentredNote()
    {
        GUILayout.Space(Mathf.Round(4f * UiTheme.Scale));
        GUILayout.Label("Esc: cerrar sin decidir", noteHintStyle);
        GUILayout.EndVertical();
        if (Event.current.type == EventType.Repaint)
            centredNoteContentHeight[centredNoteKind] = GUILayoutUtility.GetLastRect().height + 2f;
        GUILayout.EndScrollView();
        GUILayout.EndVertical();
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();
        GUILayout.EndArea();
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
    // Whoever is called up for a night dungeon (GuildBootstrap.Night.cs) is up until it is taken.
    public bool SleepTime(AdventurerNpc npc) => guild.SleepTime(npc.Data) && !calledUp.Contains(npc.Data);
    // A group member stays up until its group leaves (InAnyParty).
    public bool GoesToBed(AdventurerNpc npc) =>
        HomeOnTheMap(npc.Data) && !InAnyParty(npc)
        && (guild.KeepsToBed(npc.Data) || SleepTime(npc) && AwakeNpcCount() > Guild.MinAwake);

    // States are read on every call: an NPC sent to bed earlier in the frame already counts as asleep.
    int AwakeNpcCount()
    {
        int awake = 0;
        foreach (var n in NpcsThisFrame())
            if (n.Current is not (AdventurerNpc.State.Home or AdventurerNpc.State.ToHome)) awake++;
        return awake;
    }

    // The scene's NPCs, scanned at most once per frame (GoesToBed runs per idle NPC per frame), so it holds what a fresh
    // scan would: Spawn clears it (AttachAvatarIfPlayer), Destroy waits for the frame's end, and an NPC switched off before
    // it (one leaving) is out of a fresh scan, so one found off scans again. Read-only callers only.
    AdventurerNpc[] npcsThisFrame;
    int npcsFrame = -1;
    internal AdventurerNpc[] NpcsThisFrame()
    {
        if (npcsFrame == Time.frameCount && npcsThisFrame != null)
        {
            bool stale = false;
            foreach (var n in npcsThisFrame)
                if (!n || !n.gameObject.activeInHierarchy) { stale = true; break; }
            if (!stale) return npcsThisFrame;
        }
        npcsThisFrame = FindObjectsByType<AdventurerNpc>();
        npcsFrame = Time.frameCount;
        return npcsThisFrame;
    }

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

            var spot = territory.Plan.CampfireSpot;
            var fireAt = new Vector3((float)spot.X, 0f, (float)spot.Z);
            if (campCampfire && campCampfire.transform.position != fireAt) { Destroy(campCampfire); campCampfire = null; } // another town plan
            if (!campCampfire)
            {
                campCampfire = Furniture.Campfire(style);
                campCampfire.transform.position = fireAt;
                Furniture.AddSolid(campCampfire, Vector3.zero, Furniture.CampfireSolidMetres, Furniture.CampfireSolidMetres);
            }
        }

        bool changed = false;
        foreach (var h in houses.Keys.ToList())
        {
            var (house, stage, building, seed) = houses[h];
            houseOwners.TryGetValue(h, out var owner);
            if (guild.Homes.Contains(h) && h.Stage == stage && h.Building == building && LookKey(h) == seed && h.Owner == owner) continue;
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
                    houses[h] = (PlaceHouse(h, open), h.Stage, h.Building, LookKey(h));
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
        UpdateGuildSites();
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
        if (HasTerritory() && territory.Plan != null)
            return guild.ResalePrice(h, territory.Plan);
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
        houses[h] = (newHouse, h.Stage, h.Building, LookKey(h));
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

    // A new house or shop faces the widest street round its plot (an NPC owner's pick; the Boss changes it with R).
    void PickWidestDoor(int planPlotId)
    {
        var h = guild.Homes.Find(x => x.Plot == planPlotId);
        if (h != null && territory?.Plan != null) h.DoorTurn = territory.Plan.WidestDoorTurn(planPlotId);
    }

    // What the cached model depends on besides stage and building: its design and the side its door faces.
    static int LookKey(Home h) => unchecked(h.Seed * 4 + (h.DoorTurn & 3));

    GameObject PlaceHouse(Home h, bool open = false)
    {
        var plot = territory.PlotByPlanId(h.Plot);
        // A shop signs with its owner's alias; a house tells who lives there only to someone who met them.
        string sign = h.Owner != null ? (h.IsShop ? h.Owner.ShownName : h.Owner.WorldName) : h.ForSale ? $"EN VENTA {Currency.Format(ResalePriceFor(h))}" : null;
        if (h.IsShop && !h.Building)
        {
            var shopGo = Furniture.Shop(h.Seed, FurnitureStyle.FromSeed(hallSeed), sign); // not the guild's: no crest
            shopGo.name = h.Owner != null ? $"Tienda de {h.Owner.ShownName}" : $"Tienda (parcela {h.Plot + 1})";
            shopGo.transform.SetPositionAndRotation(plot.Center, plot.BuildingRotation(territory.DoorTurnOf(h)));
            var collider = shopGo.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, Furniture.ShopHeight / 2f, 0f);
            collider.size = new Vector3(Furniture.ShopWidth, Furniture.ShopHeight, Furniture.ShopDepth);
            return shopGo;
        }
        bool hollow = open && h.Finished;
        var go = Furniture.House(h.Seed, FurnitureStyle.FromSeed(hallSeed), h.Stage, h.Building, sign, plot.District, hollow); // not the guild's: no crest
        go.name = h.Owner != null ? $"Casa de {h.Owner.ShownName}" : h.ForSale ? $"Casa en venta (parcela {h.Plot + 1})" : $"Casa (parcela {h.Plot + 1})";
        go.transform.SetPositionAndRotation(plot.Center, plot.BuildingRotation(territory.DoorTurnOf(h)));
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
            SpawnHammerWorker(house, spots[i].pos, spots[i].wall, workerSeed);
        }
    }

    void SpawnHammerWorker(GameObject parent, Vector3 localPos, Vector3 localLookTarget, int workerSeed)
    {
        var root = new GameObject("Obrero del gremio").transform;
        root.SetParent(parent.transform, false);
        root.localPosition = localPos;
        var fig = AdventurerFigure.CreateStaff(root, Attire.Worker, workerSeed, "Obrero del gremio");
        fig.HoldHammer();
        fig.TorsoPitch = WorkerTorsoPitch;
        fig.ArmOverride[0] = new Vector3(HammerDownAngle, 0f, 0f);
        Vector3 targetWorld = parent.transform.TransformPoint(localLookTarget);
        Vector3 dir = targetWorld - root.position;
        fig.FaceNow(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
        float phaseOffset = ((workerSeed & 0x7fffffff) % 1000) * 0.001f * HammerPeriod;
        workers.Add(new BuildWorker { House = parent, Figure = fig, WallPoint = targetWorld, PhaseOffset = phaseOffset });
    }

    void RemoveWorkersFor(GameObject owner) =>
        workers.RemoveAll(w => w.House == owner || !w.Figure);

    void TickWorkers()
    {
        if (workers.Count == 0) return;
        var view = cam ? cam : GraphicsApplier.ActiveCamera is Camera active && active ? active.transform : null;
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

    // The way to their finished house, where they put the armour on; null without one, or while its plot is not on the map yet.
    public List<Vector3> HouseRoute(Adventurer a) => guild.HomeOf(a) is { Finished: true } && HomeRoute(a) is { Count: > 1 } way ? way : null;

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
            int turn = territory.DoorTurnOf(home);
            if (turn != 0)
            {
                // A door on a side: round the front corner along the street, then along that side's alley or avenue.
                var doorDir = plot.DoorDirection(turn);
                var (sa, sb) = plot.SideFacing(doorDir);
                var corner = Vector3.Dot(sa - sb, plot.FacingDirection) > 0f ? sa : sb;
                var c = corner + plot.FacingDirection * SideDoorStreetOffset + doorDir * SideDoorStreetOffset;
                var m = 0.5f * (sa + sb) + doorDir * SideDoorStreetOffset;
                route.Add(new Vector3(c.x, 1f, c.z));
                route.Add(new Vector3(m.x, 1f, m.z));
            }
            var door = plot.Center + plot.BuildingRotation(turn) * Furniture.Layout(home.Seed, home.Stage, plot.District).DoorStep;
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
        if (campCampfire) Destroy(campCampfire);
        campCampfire = null;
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
            if (h.Owner == null)
            {
                if (h.GuildBuilt && h.ForSale)
                {
                    string kind = h.IsShop ? "tienda" : "casa";
                    Log($"Terminó la obra del gremio: {kind} en venta en la parcela {h.Plot + 1} por {Currency.Format(ResalePriceFor(h))}", LogTab.Town);
                }
                continue;
            }
            Log($"Obra terminada: {StageName(h.Stage)} de {h.Owner.ShownName} (parcela {h.Plot + 1}{DistrictSuffix(h.Plot)})", LogTab.Town, h.Owner);
            if (h.Stage == HomeStage.Cottage) CardForFinishedHome(h); // later stages are improvements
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
            var cheapest = CheapestFreePlot(out int cheapestPrice);
            if (cheapest == null) return "no quedan parcelas libres: el poblado crece cuando llegan más habitantes";

            if (!(guild.PickPlotFor(a, OpenPlotChoices(), comfortably: false, includeResale: false) is int plotId))
                return $"una parcela en el {DisplayText.Of(cheapest.District)} cuesta {Currency.Format(cheapestPrice)} y tienes {Currency.Format(a.Copper)}";

            var plot = territory.PlotByPlanId(plotId);
            int price = guild.PriceFor(plot.PriceFactor);
            if (!guild.BuyPlot(a, plotId, rng.Next(), plot.PriceFactor))
                return $"una parcela en el {DisplayText.Of(plot.District)} cuesta {Currency.Format(price)} y tienes {Currency.Format(a.Copper)}";

            PickWidestDoor(plotId);
            Log($"{a.ShownName} compró la parcela {plotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}", LogTab.Town, a);
            RefreshTown();
            SaveSoon();
            int foundationFee = guild.WorkerFee(plot.PriceFactor);
            return $"compraste la parcela {plotId + 1} ({DisplayText.Of(plot.District)}) por {Currency.Format(price)}; con !parcela otra vez pagas {DisplayText.HomeStageCost(HomeStage.Foundation, Guild.FoundationWood, Guild.FoundationStone, 0, foundationFee)}";
        }
        if (h.Building) return $"la obra de {StageName(h.Stage + 1)} sigue en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}: {(h.Stage < HomeStage.Cottage ? "cada etapa tarda 8 horas" : "tarda un día")} desde que empezó";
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
            ? $"{a.ShownName} paga {Currency.Format(upgradeCost)} y {Currency.Format(fee)} a los obreros para mejorar su casa a {StageName(next)}"
            : $"{a.ShownName} paga {Currency.Format(fee)} a los obreros por {StageName(next)} en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}: estará lista en 8 horas", LogTab.Town, a);
        RefreshTown();
        SaveSoon();
        return upgradeCost > 0
            ? $"pagaste {Currency.Format(upgradeCost)} y {Currency.Format(fee)} a los obreros para mejorar tu casa a {StageName(next)}: estará lista en un día"
            : $"pagaste {Currency.Format(fee)} a los obreros por {StageName(next)} en la parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}: estará lista en 8 horas";
    }

    Territory.Plot CheapestFreePlot(out int price)
    {
        Territory.Plot cheapest = null;
        price = int.MaxValue;
        if (!HasTerritory()) return null;
        foreach (var p in territory.Plots)
        {
            if (guild.PlotTaken(p.PlanId) || guild.IsBusiness(p.PlanId)) continue;
            int cp = guild.PriceFor(p.PriceFactor);
            if (cheapest == null || cp < price || (cp == price && p.PlanId < cheapest.PlanId))
            {
                cheapest = p;
                price = cp;
            }
        }
        return cheapest;
    }

    // !bolsa: the viewer's money and what it is for (a plot, or the next stage of the house).
    string PurseCommand(Adventurer a)
    {
        string text = $"{a.ShownName} tiene {Currency.Format(a.Copper)}";
        if (guild.HomeOf(a) != null) return $"{text}; {HomeStatus(a)}";
        var cheapest = CheapestFreePlot(out int price);
        return cheapest == null ? $"{text}; no quedan parcelas libres"
            : $"{text}; la parcela más barata cuesta {Currency.Format(price)} ({DisplayText.Of(cheapest.District)}), cómprala con !parcela";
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
        Log($"{a.ShownName} cambió el estilo de su casa en la parcela {h.Plot + 1}", LogTab.Town, a);
        RefreshTown();
        SaveSoon();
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

    // ---------- The I panel: town overview (read-only) ----------

    static readonly string[] UseNames = { "Corona", "mostrador", "no compra" }; // ResourceUse order
    static string ResourceUseLabel(ResourceUse use) => Loc.IsEnglish
        ? use switch
        {
            ResourceUse.Crown => "Crown",
            ResourceUse.Shop => "Counter",
            _ => "Not buying",
        }
        : UseNames[(int)use];

    // The resources the guild deals with: in stock, listed for sale or with a setting of their own, in the data's order.
    List<Resource> ResourceRows() => narrative.Resources.FindAll(r => guild.Stock.ContainsKey(r.Id) || guild.IsListed(r.Id) || guild.Uses.ContainsKey(r.Id));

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

    Home LookedAtHome(bool shops = false)
    {
        if (!cam || !HasTerritory()) return null;
        var ray = new Ray(cam.position, cam.forward);
        if (Physics.Raycast(ray, out var hit, PlotPaintReach))
            foreach (var pair in houses)
                if (pair.Value.house && hit.collider.transform.IsChildOf(pair.Value.house.transform)) // an open house's door has its own collider
                    return pair.Key.IsShop && !shops ? null : pair.Key;
        var plot = LookedAtPlot();
        return plot != null ? guild.Homes.Find(h => h.Plot == plot.PlanId && (shops || !h.IsShop)) : null;
    }

    // R in build mode on a house or shop: its door faces the next side of the plot that opens onto a street.
    void TurnHomeDoor(Home h)
    {
        if (h == null || territory?.Plan == null) return;
        int turn = territory.DoorTurnOf(h), next = territory.Plan.NextDoorTurn(h.Plot, turn);
        string what = h.IsShop ? "tienda" : "casa";
        if (next == turn)
        {
            Log($"La {what} de la parcela {h.Plot + 1} solo da a una calle: la puerta no puede mirar a otro lado", LogTab.Town, h.Owner);
            return;
        }
        h.DoorTurn = next;
        var plot = territory.PlotByPlanId(h.Plot);
        string side = plot == null ? "a otro lado" : DoorSideText(plot.DoorDirection(next), plot.Center);
        Log($"La puerta de la {what} de la parcela {h.Plot + 1} ahora mira {side}", LogTab.Town, h.Owner);
        RefreshTown();
        Save();
    }

    static string DoorSideText(Vector3 doorDir, Vector3 plotCentre)
    {
        var toGuild = new Vector3(-plotCentre.x, 0f, -plotCentre.z).normalized;
        float d = Vector3.Dot(doorDir, toGuild);
        return d > DoorSideCos ? "hacia el gremio" : d < -DoorSideCos ? "hacia la muralla" : "a un costado";
    }

    const float DoorSideCos = 0.7f; // within about 45 degrees of facing the guild or the wall

    // A see-through finished house over one still being built, so the Boss judges its design and door before it stands.
    GameObject homePreview;
    (Home home, int look) homePreviewKey;

    void ShowHomePreview(Home h)
    {
        bool want = h != null && !h.IsShop && h.Stage < HomeStage.Cottage && HasTerritory() && territory.PlotByPlanId(h.Plot) != null;
        if (!want)
        {
            if (homePreview) Destroy(homePreview);
            homePreviewKey = default;
            return;
        }
        if (homePreview && homePreviewKey.home == h && homePreviewKey.look == LookKey(h)) return;
        if (homePreview) Destroy(homePreview);
        var plot = territory.PlotByPlanId(h.Plot);
        homePreview = Furniture.House(h.Seed, FurnitureStyle.FromSeed(hallSeed), HomeStage.Cottage, false, null, plot.District, false);
        homePreview.name = "Vista previa de casa";
        homePreview.transform.SetPositionAndRotation(plot.Center, plot.BuildingRotation(territory.DoorTurnOf(h)));
        var see = CombatFx.Transparent(HomePreviewTint, Color.black);
        foreach (var r in homePreview.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = see;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach (var c in homePreview.GetComponentsInChildren<Collider>()) Destroy(c);
        homePreviewKey = (h, LookKey(h));
    }

    static readonly Color HomePreviewTint = new Color(0.55f, 0.8f, 1f, 0.35f);

    void TogglePlotUse(Territory.Plot target)
    {
        if (target == null || guild == null || !HasTerritory()) return;
        bool nextUse = !guild.IsBusiness(target.PlanId);
        if (!guild.SetPlotUse(target.PlanId, nextUse)) return;
        territory.RefreshSign(target.PlanId);
        Log($"Parcela {target.PlanId + 1} ({DisplayText.Of(target.District)}): para {(nextUse ? "negocio" : "casa")} ({Currency.Format(PlotPrice(target))})", LogTab.Town);
        Save();
    }

    void PanelKeys(Keyboard keyboard)
    {
        if (keyboard.lKey.wasPressedThisFrame) { showReports = !showReports; showWall = showTown = false; }
        if (keyboard.mKey.wasPressedThisFrame && !building) { showWall = !showWall; showReports = showTown = false; }
        if (keyboard.iKey.wasPressedThisFrame) { showTown = !showTown; showReports = showWall = false; }
    }

    public void ChangePlotPrice(int steps)
    {
        if (steps == 0) return;
        int before = guild.PlotPrice;
        guild.SetPlotPrice(guild.PlotPrice + steps * Guild.PlotPriceStep);
        if (guild.PlotPrice == before) return;
        Log($"Precio de la parcela: {Currency.Format(guild.PlotPrice)}", LogTab.Town);
        if (HasTerritory()) territory.RefreshSignPrices();
        SaveSoon();
    }

    public void ChangeBuyShare(int steps)
    {
        if (steps == 0) return;
        guild.SetBuyShare(guild.BuyShare + steps * Guild.BuyShareStep);
        Log($"El gremio compra recursos al {guild.BuyShare} % del precio de la Corona", LogTab.Sales);
        SaveSoon();
    }

    static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

    void DrawTown()
    {
        float panelW = Mathf.Min(460f * UiTheme.Scale, Screen.width * 0.42f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        int sold = guild.Homes.Count(h => h.Owner != null), ours = guild.Homes.Count - sold;
        int vacant = Mathf.Max(0, (territory ? territory.Plots.Count : 0) - guild.Homes.Count);
        GUILayout.Label(Loc.IsEnglish ? $"Town · {guild.Name}" : $"Poblado · {guild.Name}", UiTheme.WindowTitle, GUILayout.Width(textW));
        if (territory)
            GUILayout.Label(Loc.IsEnglish ? $"Inhabitants: {territory.Inhabitants} · town radius {territory.BoundaryRadius:0} m" : $"Habitantes: {territory.Inhabitants} · límite del pueblo a {territory.BoundaryRadius:0} m", UiTheme.WindowText, GUILayout.Width(textW));
        var aimed = LookedAtFreePlot();
        if (aimed != null)
        {
            bool business = guild.IsBusiness(aimed.PlanId);
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"Aimed plot: #{aimed.PlanId + 1} · {DisplayText.Of(aimed.District)} · {(business ? "shop" : "house")} · {Currency.Format(PlotPrice(aimed))}"
                    : $"Parcela bajo la mira: #{aimed.PlanId + 1} · {DisplayText.Of(aimed.District)} · {(business ? "negocio" : "casa")} · {Currency.Format(PlotPrice(aimed))}",
                UiTheme.WindowText, GUILayout.Width(textW));
        }
        else
        {
            GUILayout.Label(Loc.T("Parcela bajo la mira: ninguna (apunta a una parcela libre a menos de 30 m)", "Aimed plot: none (look at a vacant plot within 30m)"), UiTheme.WindowText, GUILayout.Width(textW));
        }
        GUILayout.Label(
            Loc.IsEnglish
                ? $"Plots: {sold} sold, {ours} the guild's, {vacant} vacant · base price {Currency.Format(guild.PlotPrice)} "
                  + $"({Currency.Format(Guild.MinPlotPrice)}-{Currency.Format(Guild.MaxPlotPrice)}) · {tents.Count} tents"
                : $"Parcelas: {sold} vendidas, {ours} del gremio, {vacant} libres · precio base {Currency.Format(guild.PlotPrice)} "
                  + $"({Currency.Format(Guild.MinPlotPrice)}-{Currency.Format(Guild.MaxPlotPrice)}) · {tents.Count} carpas",
            UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(
            (Loc.IsEnglish ? "Districts: " : "Barrios: ")
            + $"{DisplayText.Of(District.Noble)} {Currency.Format(guild.PriceFor(TownTuning.NoblePriceFactor))} · "
            + $"{DisplayText.Of(District.Middle)} {Currency.Format(guild.PriceFor(TownTuning.MiddlePriceFactor))} · "
            + $"{DisplayText.Of(District.Outer)} {Currency.Format(guild.PriceFor(TownTuning.OuterPriceFactor))}",
            UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(
            Loc.IsEnglish
                ? $"Today: Crown {Currency.Format(guild.ResourceIncomeToday)} · counter {Currency.Format(guild.ShopIncomeToday)} · plots & works "
                  + $"{Currency.Format(guild.TownIncomeToday)} · paid for resources {Currency.Format(guild.PaidForResourcesToday)}"
                : $"Hoy: Corona {Currency.Format(guild.ResourceIncomeToday)} · mostrador {Currency.Format(guild.ShopIncomeToday)} · parcelas y obras "
                  + $"{Currency.Format(guild.TownIncomeToday)} · pagado por recursos {Currency.Format(guild.PaidForResourcesToday)}",
            UiTheme.WindowText, GUILayout.Width(textW));
        foreach (var h in guild.Homes)
            GUILayout.Label(h.IsShop
                ? h.Owner != null
                    ? (Loc.IsEnglish
                        ? $"   {h.Owner.ShownName}: shop on plot {h.Plot + 1}{DistrictSuffix(h.Plot)} ({h.ShopForSale.Values.Sum()}/{Guild.ShopSaleUnits} for sale)" + (h.Owed > 0 ? $" · owes {Currency.Format(h.Owed)}" : "")
                        : $"   {h.Owner.ShownName}: tienda en parcela {h.Plot + 1}{DistrictSuffix(h.Plot)} ({h.ShopForSale.Values.Sum()}/{Guild.ShopSaleUnits} a la venta)" + (h.Owed > 0 ? $" · debe {Currency.Format(h.Owed)}" : ""))
                    : h.Building
                    ? (Loc.IsEnglish ? $"   guild building: shop on plot {h.Plot + 1}{DistrictSuffix(h.Plot)}" : $"   en obra del gremio: tienda en parcela {h.Plot + 1}{DistrictSuffix(h.Plot)}")
                    : (Loc.IsEnglish ? $"   FOR SALE: shop on plot {h.Plot + 1}{DistrictSuffix(h.Plot)} · {Currency.Format(ResalePriceFor(h))}" : $"   EN VENTA: tienda en parcela {h.Plot + 1}{DistrictSuffix(h.Plot)} · {Currency.Format(ResalePriceFor(h))}")
                : h.Owner != null
                ? $"   {h.Owner.ShownName}: {HomeStatus(h.Owner)}"
                : (Loc.IsEnglish
                    ? $"   {(h.Building ? "guild building" : "FOR SALE")}: plot {h.Plot + 1}{DistrictSuffix(h.Plot)} ({(h.Stage == HomeStage.Plot ? "unbuilt" : StageName(h.Stage))}) · {Currency.Format(ResalePriceFor(h))}"
                    : $"   {(h.Building ? "en obra del gremio" : "EN VENTA")}: parcela {h.Plot + 1}{DistrictSuffix(h.Plot)} ({(h.Stage == HomeStage.Plot ? "sin construir" : StageName(h.Stage))}) · {Currency.Format(ResalePriceFor(h))}"),
                UiTheme.WindowText, GUILayout.Width(textW));
        int listedResources = guild.Listings.Count;
        GUILayout.Label(
            Loc.IsEnglish
                ? $"Listed at counter: {listedResources} {(listedResources == 1 ? "resource" : "resources")} · managed at Shop Counter"
                : $"En venta en el mostrador: {listedResources} {(listedResources == 1 ? "recurso" : "recursos")} · se gestionan en la tienda del mostrador",
            UiTheme.WindowText, GUILayout.Width(textW));
        GUILayout.Label(Loc.T("I: cerrar", "I: close"), UiTheme.WindowSmall, GUILayout.Width(textW));
    }
}

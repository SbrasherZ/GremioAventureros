using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;

// How one Boss runs the guild. All of it is an assumption (LEEME.md).
sealed class Style
{
    public string Name;
    public double BossFrom, BossTo;               // hours of the day the Boss serves the counter
    public int ReceptionistShifts;                // shifts of 8 h it pays for each day
    public ReceptionPolicy Policy;
    public double RejectUnder;                    // the Boss turns down a request whose shown odds are under this
    public int SellEvery = 1;                     // days between sales of the stock to the Crown
    public int BuyShare = Guild.DefaultBuyShare, WeaponShare = Guild.DefaultWeaponBuyShare;
    public Rarity WeaponMin = Guild.DefaultWeaponBuyMinRarity;
    public bool ListsWeapons, ListsStock, OrdersGoods = true, BusinessPlots = true, MeetsHorde = true, TakesLoans = true;
    public int Boards, Taverns, Tables, Crystals; // the most it builds of each
    public bool Sites;

    public static readonly Style[] All =
    {
        new Style { Name = "prudente", BossFrom = 8, BossTo = 18, ReceptionistShifts = 1, Policy = ReceptionPolicy.Cautious, RejectUnder = 0.5, Boards = 1, Taverns = 1, Tables = 4, Crystals = 2 },
        new Style { Name = "comerciante", BossFrom = 8, BossTo = 18, ReceptionistShifts = 1, Policy = ReceptionPolicy.Cautious, RejectUnder = 0.4, BuyShare = Guild.MinBuyShare, WeaponShare = 30, WeaponMin = Rarity.Common,
            ListsWeapons = true, ListsStock = true, Boards = 1, Taverns = 1, Tables = 6, Crystals = 4 },
        new Style { Name = "misiones", BossFrom = 8, BossTo = 22, ReceptionistShifts = 2, Policy = ReceptionPolicy.Trusting, RejectUnder = 0.25, Boards = 3, Taverns = 4, Tables = 15, Crystals = 1 },
        new Style { Name = "constructor", BossFrom = 9, BossTo = 18, ReceptionistShifts = 2, Policy = ReceptionPolicy.Trusting, RejectUnder = 0.4, ListsWeapons = true, Boards = 6, Taverns = 4, Tables = 30, Crystals = 4, Sites = true },
        new Style { Name = "descuidado", BossFrom = 18, BossTo = 20, ReceptionistShifts = 0, Policy = ReceptionPolicy.BossOnly, RejectUnder = 0, SellEvery = 7, OrdersGoods = false, BusinessPlots = false, MeetsHorde = false, TakesLoans = false },
    };
    public Style Clone() => (Style)MemberwiseClone();
}

sealed class DayRow
{
    public int Copper, Boss, Reputation, Roster, Stock, Weapons, Homes, Shops, Board, Impossible, Debt;
    public double Level, Happiness, NpcCopper;
    public Rank Rank;
}

sealed class RunResult
{
    public string Style;
    public int Seed;
    public readonly DayRow[] Days;
    public readonly SortedDictionary<string, long> Ledger = new SortedDictionary<string, long>(StringComparer.Ordinal);
    public readonly SortedDictionary<string, int> Milestones = new SortedDictionary<string, int>(StringComparer.Ordinal);
    public readonly SortedDictionary<string, int> Counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
    public readonly SortedDictionary<string, double[]> LevelsByClass = new SortedDictionary<string, double[]>(StringComparer.Ordinal);
    public readonly SortedDictionary<Rank, int> Posted = new SortedDictionary<Rank, int>(), Expired = new SortedDictionary<Rank, int>();
    public RunResult(int days) { Days = new DayRow[days + 1]; }
    public void Book(string source, long copper) { if (copper != 0) Ledger[source] = (Ledger.TryGetValue(source, out long v) ? v : 0) + copper; }
    public void Count(string what, int n = 1) => Counts[what] = (Counts.TryGetValue(what, out int v) ? v : 0) + n;
    public void Mark(string milestone, int day) { if (!Milestones.ContainsKey(milestone)) Milestones[milestone] = day; }
    public int Of(string what) => Counts.TryGetValue(what, out int v) ? v : 0;
}

// Drives the real Guild hour by hour as GuildBootstrap and AdventurerNpc do, without the walking.
sealed class GuildSim
{
    sealed class Request { public List<Adventurer> Party; public Mission Mission; public double Wait, Cap, Away, Served; public bool Held, Asked; public int Estimate; public double Shown; }
    sealed class Trip { public List<Adventurer> Party; public Mission Mission; public double Back; }

    static readonly NarrativeData Story;
    static readonly string[] ErrandFiles;
    static string Resources([System.Runtime.CompilerServices.CallerFilePath] string here = null) =>
        Path.Combine(Environment.GetEnvironmentVariable("SIMULADOR_ASSETS") ?? Path.Combine(Path.GetDirectoryName(here), "..", "..", "Juego", "Assets"), "Resources");
    static GuildSim()
    {
        Story = NarrativeData.Parse(File.ReadAllText(Path.Combine(Resources(), "Narrativa.json")));
        ErrandFiles = Directory.GetFiles(Path.Combine(Resources(), "Encargos"), "*.json").OrderBy(f => f, StringComparer.Ordinal).Select(File.ReadAllText).ToArray();
    }

    public static NarrativeData LoadStory() => Story;

    readonly Guild g;
    readonly Style style;
    readonly Random rng;
    readonly RunResult r;
    readonly TownPlan town;
    readonly Dictionary<Adventurer, double> freeAt = new Dictionary<Adventurer, double>();
    readonly HashSet<Adventurer> busy = new HashSet<Adventurer>();
    readonly List<Request> queue = new List<Request>();
    readonly List<Trip> trips = new List<Trip>();
    readonly HashSet<Adventurer> hungry = new HashSet<Adventurer>(), thirsty = new HashSet<Adventurer>();
    readonly HashSet<Adventurer> away = new HashSet<Adventurer>();
    readonly List<Adventurer> forming = new List<Adventurer>();
    readonly HashSet<Mission> askedOnce = new HashSet<Mission>(); // the Boss already sent that group for company
    Mission formingFor;
    double formingSince, bossBudget;
    int shiftsToday;

    double Now => g.ElapsedHours;
    static string ContractName(Rank tier, bool dungeon, bool night) => (dungeon ? "Mazmorra " : "Encargo ") + (night ? "nocturna " : "") + tier;

    GuildSim(Style s, int seed, int days, KingdomId kingdom)
    {
        style = s;
        rng = new Random(seed * 7919 + 17);
        r = new RunResult(days) { Style = s.Name, Seed = seed };
        g = new Guild { Copper = Guild.StartingCopper, BossCopper = Guild.StartingBossCopper, Seed = rng.Next(), Story = Story, Errands = ErrandLibrary.Parse(ErrandFiles), Kingdom = kingdom };
        g.StockNewShop();
        g.Policy = s.Policy;
        g.SetBuyShare(s.BuyShare);
        g.SetWeaponBuyShare(s.WeaponShare);
        g.SetWeaponBuyMinRarity(s.WeaponMin);
        town = TownPlan.Generate(seed);
        g.SetSiteCount(town);
        if (s.BusinessPlots) foreach (var p in town.PlotsForSale(Array.Empty<int>()).AsEnumerable().Reverse().Where(p => p.District == District.Outer).Take(Assumptions.BusinessPlots)) g.SetPlotUse(p.Id, true);
        if (s.OrdersGoods)
        {
            g.SetStandingOrder(ShowcaseTuning.CanteenId, 10);
            g.SetStandingOrder(ShowcaseTuning.TorchId, 5);
        }
    }

    public static RunResult Run(Style s, int seed, int days, KingdomId kingdom = KingdomId.Selvarda) => new GuildSim(s, seed, days, kingdom).Play(days);

    void Booked(string source, Action act) { int before = g.Copper; act(); r.Book(source, g.Copper - before); }

    RunResult Play(int days)
    {
        int ticks = (int)(days * 24 / Assumptions.TickHours);
        for (int t = 0; t <= ticks; t++)
        {
            Clock();
            Arrivals();
            Returns();
            bool boss = InHours(g.Hour, style.BossFrom, style.BossTo);
            g.BossAtShop = boss;
            g.CounterApprovalNeeded = false; // whoever is at the counter says yes to every trade
            if (boss) g.FillShop();
            Counter(boss);
            Hall();
            if (g.Day > days) break;
        }
        foreach (var c in g.Adventurers.GroupBy(a => a.Class)) r.LevelsByClass[c.Key.ToString()] = c.Select(a => (double)(a.Level)).ToArray();
        return r;
    }

    static bool InHours(double h, double from, double to) => h >= from && h < to;

    void Clock()
    {
        int before = g.Copper;
        bool horde = g.OverflowActive;
        var board = new List<Mission>(g.Board);
        foreach (var a in g.Adventurers) { if (a.Hunger <= 0) hungry.Add(a); if (a.Thirst <= 0) thirsty.Add(a); }
        if (g.Day > 0 && g.DayTime + Assumptions.TickHours * Guild.HourSeconds >= Guild.DaySeconds) // the last tick of the day
        {
            r.Count("dias de aventurero", g.Adventurers.Count);
            r.Count("dias de aventurero con hambre a cero", hungry.Count);
            r.Count("dias de aventurero con sed a cero", thirsty.Count);
            hungry.Clear();
            thirsty.Clear();
        }
        var dawn = g.Advance(g.Day == 0 ? 0 : Assumptions.TickHours * Guild.HourSeconds, rng, ContractName, formingFor, id => "Recolectar " + id);
        foreach (var m in g.LastPosted) r.Posted[m.Rank] = (r.Posted.TryGetValue(m.Rank, out int n) ? n : 0) + 1;
        if (dawn == null) { r.Book("otros", g.Copper - before); return; }
        foreach (var m in board) if (m.PostedDay > 0 && !g.Board.Contains(m)) r.Expired[m.Rank] = (r.Expired.TryGetValue(m.Rank, out int n) ? n : 0) + 1;
        r.Book("alquiler de tiendas", dawn.Rent);
        int breach = dawn.InvasionBreached ? -Math.Min(DungeonOverflowTuning.BreachRepairCost, before) : 0;
        r.Book("saqueo de la horda", breach);
        r.Book("mercaderia pedida a la Corona", g.Copper - before - dawn.Rent - breach);
        r.Count("contratos vencidos", dawn.Expired);
        if (dawn.InvasionStarted) r.Count("hordas");
        if (dawn.InvasionBreached) r.Count("saqueos");
        r.Count("se fueron", dawn.Left.Count);
        foreach (var a in dawn.Left) Gone(a);
        shiftsToday = 0;
        if (g.Day - 1 >= 1 && g.Day - 1 < r.Days.Length) Snapshot(g.Day - 1);
        BossMorning();
    }

    void Snapshot(int day)
    {
        r.Days[day] = new DayRow
        {
            Copper = g.Copper, Boss = g.BossCopper, Reputation = g.Reputation, Rank = g.Rank, Roster = g.Adventurers.Count, Stock = g.StockUnits, Weapons = g.Storage.Count,
            Homes = g.Homes.Count(h => !h.IsShop && h.Owner != null), Shops = g.Homes.Count(h => h.IsShop && h.Owner != null), Debt = g.Debt,
            Level = g.Adventurers.Count == 0 ? 0 : g.Adventurers.Average(a => a.Level), Happiness = g.Adventurers.Count == 0 ? 0 : g.Adventurers.Average(a => a.Happiness),
            NpcCopper = g.Adventurers.Count == 0 ? 0 : g.Adventurers.Average(a => a.Copper),
            Board = g.OpenContracts, Impossible = g.Board.Count(m => m.PostedDay > 0 && !g.Adventurers.Any(a => g.CanAccept(a, m))),
        };
        for (int k = 1; k <= (int)g.Rank; k++) r.Mark("gremio rango " + (Rank)k, day);
        if (g.Copper >= 10000) r.Mark("caja 1 oro (10.000)", day);
        if (g.Copper >= 100000) r.Mark("caja 10 oros (100.000)", day);
        if (g.Adventurers.Any(a => a.Rank >= Rank.E)) r.Mark("primer aventurero rango E", day);
        if (g.Adventurers.Any(a => a.Level >= BossXp.MaxLevel)) r.Mark("primer aventurero nivel 20", day);
        if (g.Homes.Any(h => !h.IsShop)) r.Mark("primera casa", day);
        if (g.Homes.Any(h => h.IsShop)) r.Mark("primera tienda", day);
        if (g.Adventurers.Count >= g.Capacity && g.Capacity > Guild.StartPopulation) r.Mark("gremio lleno", day);
        if (g.Copper < 100) r.Count("dias con menos de 1 plata");
        if (g.Debt > 0) r.Count("dias con deuda");
    }

    void Gone(Adventurer a)
    {
        freeAt.Remove(a);
        busy.Remove(a);
        forming.Remove(a);
        foreach (var q in queue) q.Party.Remove(a);
        foreach (var t in trips) t.Party.Remove(a);
    }

    // What the Boss does each morning with the money, by style.
    void BossMorning()
    {
        if (g.OverflowActive && style.MeetsHorde) { DungeonOverflowRules.EndInvasion(g); r.Count("hordas enfrentadas"); }
        if (g.Day % style.SellEvery == 0) Booked("recursos vendidos a la Corona", () => g.SellResources());
        if (style.OrdersGoods) // after selling, so there is room for it
        {
            int wheat = Math.Min(g.SupplyRoom(NeedsTuning.WheatId), Assumptions.WheatPerHead * g.Adventurers.Count - g.Stored(NeedsTuning.WheatId));
            if (wheat > 0) Booked("mercaderia pedida a la Corona", () => g.OrderSupplies(NeedsTuning.WheatId, Math.Min(wheat, Assumptions.WheatOrderMax)));
        }
        if (style.TakesLoans && g.Copper < 100 && g.Debt == 0) { Booked("prestamos", () => g.TakeLoan()); r.Count("prestamos"); }
        foreach (var w in g.Storage.ToList())
        {
            if (w.Rarity >= Rarity.Rare)
            {
                if (w.AppraisedValue == null && g.Copper >= g.AppraisalCostOf(w)) Booked("tasaciones", () => g.Appraise(w, rng));
                if (w.AppraisedValue != null && style.ListsWeapons && g.Rank == Rank.F && g.ShopSlotsFree > 1 && g.PutOnSale(w, g.SuggestedPrice(w))) continue;
                Booked("armas vendidas a la Corona", () => g.Sell(w));
            }
            else if (style.ListsWeapons && g.ShopSlotsFree > 1) g.PutOnSale(w, g.SuggestedPrice(w));
        }
        foreach (var o in g.SaleList.Where(o => o.Weapon.Rarity >= Rarity.Rare).ToList())
            if (g.Day % 4 == 0) { g.TakeOffSale(o.Weapon); Booked("armas vendidas a la Corona", () => g.Sell(o.Weapon)); }
        if (style.ListsStock)
            foreach (var id in new[] { Guild.WoodId, Guild.StoneId }) if (!g.IsListed(id)) g.ListResource(id);
        g.FillShop();
        bool built = true;
        while (built)
        {
            built = false;
            foreach (var (b, most) in new[] { (Building.MissionBoard, style.Boards), (Building.Table, style.Tables), (Building.Tavern, style.Taverns), (Building.AppraisalCrystal, style.Crystals) })
                if (g.BuiltCount(b) < most && g.Copper >= g.CostOf(b) + Assumptions.TillReserve)
                {
                    Booked("edificios", () => g.Build(b));
                    built = true;
                }
        }
        if (g.CounterUpgradeLack() == Guild.UpgradeLack.None) Booked("edificios", () => g.UpgradeCounter());
        if (style.Sites)
        {
            for (int id = 0; id < g.SiteCount; id++)
                if (g.Site(id) == null)
                {
                    foreach (var kind in new[] { GuildSiteKind.Park, GuildSiteKind.TrainingGround, GuildSiteKind.Fair, GuildSiteKind.Temple })
                        if (g.FinishedSiteCount(kind) == 0 && !g.Sites.Values.Any(s => s.Kind == kind) && g.Copper > g.SiteCostOf(kind).copper + Assumptions.TillReserve) { int k = id; Booked("obras", () => g.StartSite(k, kind)); break; }
                }
            if (g.CanUpgradeWall() && g.Copper > WallRules.SpecOf(g.WallLevel + 1).UpgradeCost * 2) Booked("obras", () => g.TryUpgradeWall());
        }
    }

    void Arrivals()
    {
        while (g.NpcArrivalDue)
        {
            bool paced = g.Adventurers.Count >= Guild.StartPopulation;
            var used = new HashSet<string>(g.Adventurers.Select(a => a.Name), StringComparer.OrdinalIgnoreCase);
            var gender = rng.Next(2) == 0 ? Gender.Male : Gender.Female;
            var a = new Adventurer(NameGen.Make(rng, gender, used)) { Gender = gender, Class = DuelRules.SkilledClasses[rng.Next(DuelRules.SkilledClasses.Length)], Traits = g.RollTraits(rng.Next()) };
            Guild.GiveStarterKit(a, rng);
            g.GiveArrivalKit(a);
            g.Adventurers.Add(a);
            freeAt[a] = Now + rng.NextDouble();
            g.LastNpcArrivalHours = Now;
            r.Count("llegaron");
            if (paced) break;
        }
        g.EnsureNpcCooks();
        g.EnsureNpcAlchemists();
    }

    void Returns()
    {
        foreach (var t in trips.Where(t => t.Back <= Now).ToList())
        {
            trips.Remove(t);
            var party = t.Party;
            var m = t.Mission;
            foreach (var a in party) { busy.Remove(a); freeAt[a] = Now + Assumptions.TurnaroundHours * g.RestFactor(a) * g.HomeRestFactor(a) * (0.5 + rng.NextDouble()); }
            if (party.Count < Math.Max(1, m.MinParty) || party.Any(a => !g.CanAccept(a, m))) continue;
            var before = party.ToDictionary(a => a, a => a.Copper);
            int till = g.Copper;
            if (!m.Personal) { r.Count("salidas"); if (party.Exists(a => a.IsStarving)) r.Count("salidas con alguien hambriento o sediento"); }
            var o = party.Count == 1 && !m.IsDungeon ? g.ResolveAlone(party[0], m, rng) : g.Resolve(party, m, rng);
            r.Book("taberna", o.Tavern);
            r.Book(m.IsDungeon ? "margen de mazmorras" : "margen de encargos", g.Copper - till - o.Tavern);
            string kind = m.IsAscension ? "ascenso" : m.Personal ? "viaje personal " + m.Gathers : (m.IsDungeon ? "mazmorra " : m.Gathers != null ? "recoleccion " : "encargo ") + m.Rank;
            r.Count(kind);
            if (o.Result == MissionResult.Success) r.Count(kind + " ok");
            if (m.IsDungeon && party.Count == 1) { r.Count("mazmorra a solas"); if (o.Result == MissionResult.Success) r.Count("mazmorra a solas ok"); }
            r.Count("heridos graves", o.Injured.Count);
            r.Count("muertos", o.Dead.Count);
            var alive = party.Where(a => !o.Dead.Contains(a)).ToList();
            till = g.Copper;
            if (o.Result == MissionResult.Success && !m.Personal)
                foreach (var a in alive)
                {
                    var found = g.DistributeLoot(a, m, rng, o);
                    if (found != null) r.Count("arma " + found.Rarity);
                    g.DistributeArmour(a, m, rng);
                }
            r.Book("compra de armas a aventureros", g.Copper - till);
            till = g.Copper;
            if (alive.Count > 0) g.HandIn(g.Gather(m, alive.Count, o.Result, rng), alive);
            r.Book("compra de recursos a aventureros", g.Copper - till);
            foreach (var a in alive)
            {
                if (a.ViewerId == null) Booked("mostrador: recursos", () => g.BuySupplies(a, out _));
                Booked("cuotas de tiendas", () => g.PayInstallment(a, a.Copper - before[a]));
                Shop(a);
            }
            foreach (var a in o.Dead) { g.Bury(a, "murio"); Gone(a); }
        }
    }

    // GuildBootstrap.BuyAtShops and BuyAtCounter.
    void Shop(Adventurer a)
    {
        if (g.BuyNeeds(a) == null) g.BuyAtShop(a, rng);
        Booked("armas vendidas a aventureros", () => g.BuyWeapon(a, rng));
        g.BuyArmourAtShop(a);
        Booked("mostrador: libros, agua, trigo", () =>
        {
            g.TryBuyJobBook(a, out _);
            g.TryBuyCanteen(a, out _);
            if (a.Wheat < NeedsTuning.WheatPerBread) g.TryBuyWheat(a);
        });
    }


    void Counter(bool boss)
    {
        if (!boss && !g.ReceptionistHired && shiftsToday < style.ReceptionistShifts && g.Copper >= Guild.ReceptionistPrice(0) + 50 && !InHours(g.Hour, style.BossFrom - 2, style.BossTo))
        {
            Booked("recepcionistas", () => g.HireReceptionist(0, rng));
            shiftsToday++;
        }
        int windows = Math.Min(g.Receptionists.Count, g.MaxWindows);
        double real = Assumptions.TickHours * Guild.HourSeconds; // real seconds in a tick
        bossBudget = boss ? Math.Min(real * 2, bossBudget + real) : 0;
        for (int i = 0; i < queue.Count; i++)
        {
            var q = queue[i];
            q.Party.RemoveAll(a => !g.Adventurers.Contains(a));
            bool off = q.Party.Count < Math.Max(1, q.Mission.MinParty) || (q.Mission.Night && !g.IsNight);
            if (off) { Disband(q, false, false); i--; continue; }
            if (boss && bossBudget >= Assumptions.BossServeSeconds)
            {
                bossBudget -= Assumptions.BossServeSeconds;
                bool poor = q.Shown < style.RejectUnder && !q.Mission.IsAscension;
                if (poor && q.Mission.IsDungeon && q.Party.Count < Mission.MaxParty && !q.Asked)
                {
                    if (!SendsForCompany(q)) continue; // another group is recruiting: this one waits its turn
                }
                else if (poor && q.Mission.IsDungeon) { r.Count("rechazos del Jefe"); Disband(q, true, true); }
                else Leave(q, true);
                i--;
                continue;
            }
            if (!q.Held && windows > 0)
            {
                windows--;
                q.Served += real;
                if (q.Served >= Guild.ProcessSeconds(0))
                {
                    if (g.Review(q.Party, q.Mission, q.Estimate).Approve) { Leave(q, false); i--; continue; }
                    q.Held = true;
                }
                continue;
            }
            if (q.Held || (!boss && !g.ReceptionistHired))
            {
                q.Away += real;
                if (q.Away > Guild.AwayPatienceSeconds)
                {
                    if (q.Held) r.Count("rechazos de la recepcionista");
                    else r.Count("volvieron mas tarde");
                    Disband(q, q.Held, false);
                    i--;
                }
                continue;
            }
            q.Wait += real;
            q.Cap = Math.Max(q.Cap, g.QueuePatienceCap(i, g.MaxWindows));
            if (q.Wait > q.Cap)
            {
                r.Count("plantones");
                foreach (var a in q.Party.ToList())
                    if (g.Snub(a) && g.Depart(a)) { r.Count("se fueron"); Gone(a); }
                Disband(q, true, false);
                i--;
            }
        }
    }

    // «Busca a uno más» (GuildBootstrap.WaitForOneMore): somebody alone may resist, obey or walk off angry. False: not now.
    bool SendsForCompany(Request q)
    {
        var a = q.Party[0];
        if (forming.Count > 0) return false;
        if (q.Party.Count == 1 && Guild.RollResistsCompany(a, q.Mission, rng))
        {
            bool obeyed = Guild.RollObeysDemand(a, rng);
            Guild.ApplyDemand(a, obeyed);
            if (!obeyed) { r.Count("se enojaron"); Disband(q, false, false); freeAt[a] = Now + Guild.AngryRestSeconds / Guild.HourSeconds; return true; }
        }
        queue.Remove(q);
        forming.AddRange(q.Party);
        formingFor = q.Mission;
        formingSince = Now;
        askedOnce.Add(q.Mission);
        Recruit();
        return true;
    }

    void Disband(Request q, bool refused, bool byBoss)
    {
        queue.Remove(q);
        g.ReturnToBoard(q.Mission);
        foreach (var a in q.Party) { busy.Remove(a); freeAt[a] = Now + Assumptions.TurnaroundHours; }
        if (refused && q.Party.Count > 0) g.PartyRefused(q.Party, q.Mission, byBoss);
    }

    void Leave(Request q, bool byBoss)
    {
        queue.Remove(q);
        g.ReleaseReserved(q.Mission);
        g.Board.Remove(q.Mission);
        if (byBoss) foreach (var a in q.Party) Guild.NoteApproved(a);
        if (g.IsBloodMoon) g.EmpowerForBloodMoon(q.Mission);
        trips.Add(new Trip { Party = q.Party, Mission = q.Mission, Back = Now + Guild.MissionHours(q.Mission, rng) });
    }

    void Ask(List<Adventurer> party, Mission m)
    {
        var shown = Guild.Appraise(g.RealRisk(party, m).success, g.Precision, rng);
        queue.Add(new Request { Asked = askedOnce.Contains(m), Party = party, Mission = m, Estimate = g.EstimateDifficulty(m, g.Precision, rng), Shown = shown });
    }

    bool Free(Adventurer a) => !busy.Contains(a) && freeAt[a] <= Now && !g.SleepTime(a);

    void Hall()
    {
        CloseParty(false);
        bool onTheHour = Math.Abs(g.DayTime % Guild.HourSeconds) < 1;
        away.Clear();
        foreach (var t in trips) away.UnionWith(t.Party);
        foreach (var a in g.Adventurers.ToList())
        {
            if (!g.Adventurers.Contains(a) || busy.Contains(a)) continue;
            if (onTheHour) Needs(a);
            if (Free(a)) Choose(a);
        }
        if (onTheHour) Homes();
    }

    // Water, food, potions and talk, once an hour for whoever is in the guild.
    void Needs(Adventurer a)
    {
        if (a.EmptyCanteens > 0) g.FillCanteens(a);
        if (a.Water == 0 && a.EmptyCanteens == 0) Booked("mostrador: libros, agua, trigo", () => g.TryBuyCanteen(a, out _));
        var here = g.Adventurers.Where(b => b != a && !away.Contains(b)).ToList();
        if (a.MainJobLevel(MainJob.Cook) > 0)
        {
            if (a.Wheat < NeedsTuning.WheatPerBread) Booked("mostrador: libros, agua, trigo", () => g.TryBuyWheat(a));
            while (a.Bread < NeedsTuning.CookStockBread && g.Cook(a)) { }
            g.StockFoodShop(a);
        }
        if (g.PickNpcBrewRecipe(a) == null && a.MainJobLevel(MainJob.Alchemist) > 0 && a.Potions < Guild.AlchemistStockPotions) Booked("mostrador: recursos", () => g.TryBuyAlchemistReagents(a, out _, out _, out _));
        for (var brew = g.PickNpcBrewRecipe(a); brew != null && g.NpcBrewPotion(a, brew); brew = g.PickNpcBrewRecipe(a)) { }
        if (a.Bread < NeedsTuning.BuyBelow) g.TryBuyBread(a, here);
        if (a.Potions < Guild.CarryPotions) g.TryBuyPotions(a, here);
        if (rng.NextDouble() < Assumptions.ChatsPerDay / 24)
        {
            var other = g.Adventurers[rng.Next(g.Adventurers.Count)];
            if (other != a) g.ApplyChat(a, other, rng);
            a.Social = NeedsTuning.Full;
        }
    }

    // GuildBootstrap.ShopForHomes, once an hour.
    void Homes()
    {
        foreach (var a in g.Adventurers.ToList())
        {
            if (a.Copper < g.PlotPrice / 4 && g.HomeOf(a) == null) continue; // cannot pay any plot nor down payment
            bool saving = Guild.IsMerchant(a) && g.ShopOf(a) == null && g.BusinessPlots.Any(id => !g.PlotTaken(id));
            if (!saving)
            {
                var home = g.HomeOf(a);
                if (home == null)
                {
                    if (g.PickPlotFor(a, town, comfortably: true) is TownPlot plot) Booked("parcelas y casas", () => g.BuyPlot(a, plot.Id, rng.Next(), TownTuning.PriceFactor(plot.District)));
                }
                else if (g.NextStage(home) != null)
                {
                    double factor = TownTuning.PriceFactor(town.Plots.First(p => p.Id == home.Plot).District);
                    Booked("materiales vendidos a aventureros", () => g.BuyMaterials(a));
                    if (g.CanComfortablyPay(a, g.UpgradeCostOf(g.NextStage(home).Value, factor) + g.WorkerFee(factor))) Booked("parcelas y casas", () => g.StartBuilding(a, factor));
                }
            }
            if (g.ShopOf(a) == null && (Guild.IsMerchant(a) || (SaveFormat.StableHash(a.Name + "/" + g.Day) & 0x7fffffff) % 100 < Guild.ShopOpenChance * 100) && g.PickShopPlotFor(a, town) is TownPlot shop)
                Booked("parcelas y casas", () => g.BuyShopPlot(a, shop.Id, rng.Next(), TownTuning.PriceFactor(shop.District, true)));
        }
    }

    // GuildBootstrap.RequestMission without the walking.
    void Choose(Adventurer a)
    {
        if (rng.NextDouble() < Assumptions.StrollShare) { freeAt[a] = Now + Assumptions.StrollHours; return; }
        if (g.MoodOf(a) == Mood.Sad && rng.NextDouble() < DriveTuning.SadStayChance) { freeAt[a] = Now + 0.5; return; }
        if (a.CanAscend && !g.IsInjured(a) && Ascend(a)) return;
        bool Takeable(Mission m) => !m.IsAscension && g.CanAccept(a, m) && (g.Available(m) || (forming.Count > 0 && m == formingFor))
            && (!(m.IsDungeon || m.MinParty > 1 || (forming.Count > 0 && m == formingFor)) || forming.Count == 0 || (m == formingFor && forming.Count < Mission.MaxParty && !Friction(a)));
        if (!g.IsInjured(a) && !g.Board.Exists(Takeable) && !(forming.Count > 0 && Takeable(formingFor)) && (forming.Count == 0 || a.Rank < Mission.GroupJobMandatoryRank))
            g.Board.Add(g.Job(a.Rank, ContractName(a.Rank, false, false), rng: rng));
        var options = g.Board.FindAll(Takeable);
        if (forming.Count > 0 && Takeable(formingFor)) options.Add(formingFor);
        if (!options.Exists(Guild.IsNightDuty))
        {
            var (wood, stone) = g.MaterialsNeeded(a);
            bool needsWood = wood > g.Owned(a, Guild.WoodId), needsStone = stone > g.Owned(a, Guild.StoneId);
            if (needsWood || needsStone)
            {
                var gather = options.FindAll(m => (needsWood && m.Gathers == Guild.WoodId) || (needsStone && m.Gathers == Guild.StoneId));
                if (gather.Count == 0) { string id = needsWood ? Guild.WoodId : Guild.StoneId; gather.Add(g.ForestTrip(id, "Ir por " + id)); }
                options = gather;
            }
            else if (a.MainJobLevel(MainJob.Cook) > 0 && a.Wheat < NeedsTuning.WheatPerBread && g.OnShelf(NeedsTuning.WheatId) < NeedsTuning.WheatPerBread)
                options = new List<Mission> { g.ForestTrip(NeedsTuning.WheatId, "Ir por trigo") };
        }
        if (options.Count == 0) { freeAt[a] = Now + 0.5; return; }
        var mission = g.Choose(a, options, rng, out _);
        bool alone = false;
        if (mission.IsDungeon && forming.Count == 0) mission = g.PlanSolo(a, mission, options, out alone);
        busy.Add(a);
        if (mission.Personal) { Ask(new List<Adventurer> { a }, mission); return; }
        if (mission == formingFor && forming.Count > 0) { forming.Add(a); if (forming.Count >= Mission.MaxParty) CloseParty(true); return; }
        g.Reserve(mission);
        if ((mission.IsDungeon && !alone) || mission.MinParty > 1) { forming.Add(a); formingFor = mission; formingSince = Now; Recruit(); return; }
        Ask(new List<Adventurer> { a }, mission);
    }

    bool Friction(Adventurer a) => forming.Any(b => g.Affinity(a, b) <= Guild.FrictionAffinity);

    void Recruit()
    {
        foreach (var b in g.Adventurers.Where(b => Free(b) && !forming.Contains(b) && !b.CanAscend && g.CanAccept(b, formingFor) && !Friction(b)).OrderByDescending(b => g.Affinity(forming[0], b)).ToList())
        {
            if (forming.Count >= Mission.MaxParty) break;
            if (rng.NextDouble() >= Assumptions.RecruitChance * Assumptions.TickHours / Assumptions.PartyFormHours * 2) continue;
            busy.Add(b);
            forming.Add(b);
        }
        if (forming.Count >= Mission.MaxParty) CloseParty(true);
    }

    void CloseParty(bool now)
    {
        if (forming.Count == 0) return;
        forming.RemoveAll(a => !g.Adventurers.Contains(a));
        if (forming.Count > 0 && !now && Now - formingSince < Assumptions.PartyFormHours) { Recruit(); return; }
        var party = forming.ToList();
        var m = formingFor;
        forming.Clear();
        formingFor = null;
        if (party.Count >= Math.Max(1, m.MinParty) && (!m.Night || g.IsNight)) { Ask(party, m); return; }
        g.ReturnToBoard(m);
        foreach (var a in party) { busy.Remove(a); freeAt[a] = Now + 0.5; }
    }

    bool Ascend(Adventurer a)
    {
        if (forming.Count > 0) return false;
        var ready = g.Adventurers.Where(b => b != a && Free(b) && b.CanAscend && b.Rank == a.Rank && !g.IsInjured(b)).Take(Mission.MaxParty - 1).ToList();
        if (ready.Count == 0) return false;
        ready.Insert(0, a);
        foreach (var b in ready) busy.Add(b);
        Ask(ready, g.Ascension(a.Rank, "Ascenso " + a.Rank));
        return true;
    }
}

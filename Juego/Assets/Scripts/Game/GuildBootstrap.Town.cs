using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The town outside the guild (rules in Guild.Town.cs): the square, the camp where everyone without a finished house has a
// tent, the plots the guild sells and the houses built on them, the way home at night, the I panel and the plot price.
public partial class GuildBootstrap
{
    // The camp: four rows of six pitches south of the square, inside the land Territory keeps free of plots (|x| < 15,
    // -40 < z < 15), facing north across 1 m lanes. Tents are within ±1.5 m of their pitch.
    // shortcut: 24 pitches; a 25th adventurer without a house shares a pitch. Grow the camp if capacity passes ~24 for real.
    public const int Pitches = 24;
    static readonly float[] PitchX = { -3.5f, 3.5f, -7.5f, 7.5f, -11.5f, 11.5f };
    static readonly float[] PitchZ = { -29f, -33f, -37f, -41f };
    public static Vector3 Pitch(int i) => new Vector3(PitchX[i % 6], 0, PitchZ[i / 6 % 4]);
    static readonly Vector3 DoorPoint = new Vector3(0, 1, -9), SquarePoint = new Vector3(0, 1, -16); // AdventurerNpc's Door and Outside
    const float StreetRow = -14, Street = 14; // the street row along the square's north side; streets run every 14 m

    const float TownCheckSeconds = 3;
    Territory territory;
    GameObject square;
    readonly Dictionary<Adventurer, (GameObject tent, int pitch)> tents = new Dictionary<Adventurer, (GameObject, int)>();
    readonly Dictionary<Home, (GameObject house, HomeStage stage, bool building)> houses = new Dictionary<Home, (GameObject, HomeStage, bool)>();
    readonly List<Renderer> windows = new List<Renderer>();
    bool windowsLit, showTown;
    float nextTownCheck;

    // Read-only view for the PlayMode tests.
    public IReadOnlyDictionary<Home, (GameObject house, HomeStage stage, bool building)> Houses => houses;
    public GameObject TentOf(Adventurer a) => tents.TryGetValue(a, out var t) ? t.tent : null;

    void BuildSquare()
    {
        if (square) Destroy(square);
        square = Furniture.Square(style);
    }

    void UpdateTown()
    {
        if (Time.time >= nextTownCheck)
        {
            nextTownCheck = Time.time + TownCheckSeconds;
            ShopForHomes();
            RefreshTown();
        }
        // Windows light up in the evening and stay lit through the night.
        bool lit = guild.Hour >= 19 || guild.Hour < 6.5;
        if (lit == windowsLit) return;
        windowsLit = lit;
        foreach (var r in windows) if (r) r.sharedMaterial = (lit ? Furniture.WindowLit : Furniture.WindowDark).Material;
    }

    // The guild's own NPCs buy a plot, then pay for each stage, when they can comfortably afford it (Guild.CanComfortablyPay).
    void ShopForHomes()
    {
        bool bought = false;
        foreach (var a in guild.Adventurers)
        {
            if (a.ViewerId != null) continue; // a viewer's adventurer spends only when its viewer says so (!parcela)
            var home = guild.HomeOf(a);
            if (home == null)
            {
                int plot = FreePlot();
                if (plot < 0 || !guild.CanComfortablyPay(a, guild.PlotPrice)) continue;
                int price = guild.PlotPrice;
                if (!guild.BuyPlot(a, plot, rng.Next())) continue;
                Log($"{a.Name} compró la parcela {plot + 1} por {Currency.Format(price)}");
                bought = true;
            }
            else if (guild.NextStage(home) is HomeStage next && guild.CanComfortablyPay(a, Guild.CostOf(next)) && guild.StartBuilding(a))
            {
                Log($"{a.Name} paga {Currency.Format(Guild.CostOf(next))} por {StageName(next)} en la parcela {home.Plot + 1}: estará lista al amanecer");
                bought = true;
            }
        }
        if (bought) Save();
    }

    // The first plot nobody owns, from the centre outwards; -1 if all the plots there are have an owner.
    int FreePlot()
    {
        if (!HasTerritory()) return -1;
        for (int i = 0; i < territory.Plots.Count; i++)
            if (!guild.PlotTaken(i)) return i;
        return -1;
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
    // markers. Rebuilt only what changed.
    void RefreshTown()
    {
        var used = new HashSet<int>();
        foreach (var a in guild.Adventurers)
        {
            if (!NeedsTent(guild, a)) a.Tent = null; // moved into the house: the tent is struck
            else if (a.Tent is int p && (p < 0 || p >= Pitches || !used.Add(p))) a.Tent = null; // a pitch twice (a hand-edited save): pitched again
        }
        foreach (var a in guild.Adventurers)
            if (NeedsTent(guild, a) && a.Tent == null)
            {
                int p = 0;
                while (used.Contains(p) && p < Pitches) p++;
                a.Tent = p % Pitches;
                used.Add(p);
            }
        foreach (var a in tents.Keys.ToList())
            if (!guild.Adventurers.Contains(a) || a.Tent != tents[a].pitch) { Destroy(tents[a].tent); tents.Remove(a); }
        foreach (var a in guild.Adventurers)
            if (a.Tent is int pitch && !tents.ContainsKey(a)) tents[a] = (PitchTent(a, pitch), pitch);

        bool changed = false;
        foreach (var h in houses.Keys.ToList())
        {
            var (house, stage, building) = houses[h];
            if (guild.Homes.Contains(h) && h.Stage == stage && h.Building == building) continue;
            Destroy(house);
            houses.Remove(h);
            changed = true;
        }
        if (HasTerritory())
        {
            foreach (var h in guild.Homes)
                if (!houses.ContainsKey(h) && h.Plot < territory.Plots.Count)
                {
                    houses[h] = (PlaceHouse(h), h.Stage, h.Building);
                    changed = true;
                }
            foreach (var plot in territory.Plots) plot.Occupied = guild.PlotTaken(plot.Index);
        }
        if (!changed) return;
        windows.Clear();
        var dark = Furniture.WindowDark.Material;
        foreach (var (house, _, _) in houses.Values)
            foreach (var r in house.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial == dark) windows.Add(r);
        windowsLit = !windowsLit; // the next UpdateTown sets every window, the new ones included
    }

    GameObject PitchTent(Adventurer a, int pitch)
    {
        int seed = SaveFormat.StableHash(a.ViewerId ?? a.Name);
        var go = Furniture.Tent(seed, style, a.Name);
        var jitter = new Vector3((seed % 7 - 3) * 0.06f, 0, (seed / 7 % 5 - 2) * 0.06f);
        go.transform.SetPositionAndRotation(Pitch(pitch) + jitter, Quaternion.Euler(0, 180 + (seed / 35 % 17 - 8), 0)); // the entrance towards the lane
        return go;
    }

    GameObject PlaceHouse(Home h)
    {
        var go = Furniture.House(h.Seed, style, h.Stage, h.Building, h.Owner.Name);
        go.name = $"Casa de {h.Owner.Name}";
        var c = territory.Plots[h.Plot].Center;
        go.transform.SetPositionAndRotation(c, Quaternion.LookRotation(-Facing(c)));
        if (h.Stage >= HomeStage.Frame)
        {
            // The Boss walks round houses, not through them (the yard stays open).
            var L = Furniture.Layout(h.Seed, h.Stage);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(L.X, L.WallTop / 2, L.Z);
            box.size = new Vector3(L.W, L.WallTop, L.D);
        }
        return go;
    }

    // A house faces the street between it and the guild: along x for plots more east or west than north or south.
    static Vector3 Facing(Vector3 plot) =>
        Mathf.Abs(plot.x) > Mathf.Abs(plot.z) ? new Vector3(-Mathf.Sign(plot.x), 0, 0) : new Vector3(0, 0, -Mathf.Sign(plot.z));

    // A house's plot is on the map a moment after loading (Territory lays them out): until then its owner stays up.
    bool HomeOnTheMap(Adventurer a) => !(guild.HomeOf(a) is Home h && h.Finished) || HasTerritory() && h.Plot < territory.Plots.Count;

    // From the hall's door to where they go in: the tent's entrance, or the house's door once it has a roof. Out through
    // the square, then along the streets (every 14 m between the plots), never across a plot or the hall.
    public List<Vector3> HomeRoute(Adventurer a)
    {
        var route = new List<Vector3> { DoorPoint, SquarePoint };
        var home = guild.HomeOf(a);
        if (home != null && home.Finished && HasTerritory() && home.Plot < territory.Plots.Count)
        {
            var c = territory.Plots[home.Plot].Center;
            var d = Facing(c);
            var door = c + Quaternion.LookRotation(-d) * Furniture.Layout(home.Seed, home.Stage).DoorStep;
            var street = c + d * (Furniture.PlotHalf + 2);
            if (d.x != 0) route.AddRange(new[] { new Vector3(street.x, 1, StreetRow), new Vector3(street.x, 1, door.z) });
            else
            {
                float column = Street * (c.x > 0 ? Mathf.Ceil(c.x / Street) : Mathf.Floor(c.x / Street)); // the street beside it, away from the hall
                route.AddRange(new[] { new Vector3(column, 1, StreetRow), new Vector3(column, 1, street.z), new Vector3(door.x, 1, street.z) });
            }
            route.Add(new Vector3(door.x, 1, door.z));
            return route;
        }
        if (home != null && home.Finished) return route; // its plot is not on the map yet (the first second after loading)
        if (a.Tent == null) RefreshTown(); // just summoned: pitched now
        var pitch = Pitch(a.Tent ?? 0);
        float lane = pitch.z + 2;
        route.AddRange(new[] { new Vector3(0, 1, lane), new Vector3(pitch.x, 1, lane), new Vector3(pitch.x, 1, pitch.z + 1.7f) });
        return route;
    }

    void ClearTown()
    {
        foreach (var (tent, _) in tents.Values) Destroy(tent);
        foreach (var (house, _, _) in houses.Values) Destroy(house);
        tents.Clear();
        houses.Clear();
        windows.Clear();
    }

    // Finished overnight: a line per house, and the town redrawn at once.
    void LogBuilt(Dawn dawn)
    {
        foreach (var h in dawn.Built)
        {
            Log($"Obra terminada al amanecer: {StageName(h.Stage)} de {h.Owner.Name} (parcela {h.Plot + 1})");
            TellViewer(h.Owner, $"tu obra terminó: {StageName(h.Stage)} en la parcela {h.Plot + 1}");
        }
        if (dawn.Built.Count > 0) RefreshTown();
    }

    static string StageName(HomeStage stage) => DisplayText.Of(stage);

    // ---------- Viewers: !parcela ----------

    // Buys a free plot, or pays for the next stage of the house on it. Says the price and how it went.
    string PlotCommand(Adventurer a)
    {
        var h = guild.HomeOf(a);
        if (h == null)
        {
            int price = guild.PlotPrice, plot = FreePlot();
            if (plot < 0) return "no quedan parcelas libres: el poblado crece cuando llegan más habitantes";
            if (!guild.BuyPlot(a, plot, rng.Next())) return $"una parcela cuesta {Currency.Format(price)} y tienes {Currency.Format(a.Copper)}";
            Log($"{a.Name} compró la parcela {plot + 1} por {Currency.Format(price)}");
            RefreshTown();
            Save();
            return $"compraste la parcela {plot + 1} por {Currency.Format(price)}; con !parcela otra vez pagas {StageName(HomeStage.Foundation)} ({Currency.Format(Guild.CostOf(HomeStage.Foundation))})";
        }
        if (h.Building) return $"la obra de {StageName(h.Stage + 1)} sigue en la parcela {h.Plot + 1}: termina al amanecer";
        if (!(guild.NextStage(h) is HomeStage next)) return $"tu {StageName(h.Stage)} ya es lo mejor que se puede construir";
        int cost = Guild.CostOf(next);
        if (!guild.StartBuilding(a)) return $"{StageName(next)} cuesta {Currency.Format(cost)} y tienes {Currency.Format(a.Copper)}";
        Log($"{a.Name} paga {Currency.Format(cost)} por {StageName(next)} en la parcela {h.Plot + 1}: estará lista al amanecer");
        RefreshTown();
        Save();
        return $"pagaste {Currency.Format(cost)} por {StageName(next)}: estará lista al amanecer";
    }

    string HomeStatus(Adventurer a)
    {
        var h = guild.HomeOf(a);
        if (h == null) return "duerme en su carpa";
        return $"parcela {h.Plot + 1}: {(h.Stage == HomeStage.Plot ? "sin construir" : StageName(h.Stage))}"
            + (h.Building ? $", obra de {StageName(h.Stage + 1)} en curso" : "") + (h.Finished ? "" : "; duerme en su carpa");
    }

    // ---------- The I panel: the plot price and what the guild does with resources ----------

    static readonly string[] UseNames = { "Corona", "vitrina", "no compra" }; // ResourceUse order
    int townRow; // what ←→ change in the I panel: 0 the buying price, 1 the shop's markup, then each resource listed

    // The resources the guild deals with: in stock, on display or with a setting of their own, in the data's order.
    List<Resource> ResourceRows() => narrative.Resources.FindAll(r => guild.Stock.ContainsKey(r.Id) || guild.Shop.ContainsKey(r.Id) || guild.Uses.ContainsKey(r.Id));

    void TownKeys(Keyboard keyboard)
    {
        if (keyboard.iKey.wasPressedThisFrame) { showTown = !showTown; showReports = showWall = false; }
        if (!showTown) return;
        var rows = ResourceRows();
        townRow = Mathf.Clamp(townRow + (keyboard.downArrowKey.wasPressedThisFrame ? 1 : keyboard.upArrowKey.wasPressedThisFrame ? -1 : 0), 0, rows.Count + 1);
        int change = keyboard.rightArrowKey.wasPressedThisFrame ? 1 : keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 0;
        if (change != 0)
        {
            if (townRow == 0)
            {
                guild.SetBuyShare(guild.BuyShare + change * Guild.BuyShareStep);
                Log($"El gremio compra recursos al {guild.BuyShare} % del precio de la Corona");
            }
            else if (townRow == 1)
            {
                guild.SetShopMarkup(guild.ShopMarkup + change * Guild.ShopMarkupStep);
                Log($"La vitrina vende a la Corona +{guild.ShopMarkup} %");
            }
            else
            {
                var r = rows[townRow - 2];
                var use = (ResourceUse)(((int)guild.UseOf(r.Id) + change + 3) % 3);
                guild.SetUse(r.Id, use);
                Log($"{Capital(r.Units)}: {UseNames[(int)use]}");
            }
            Save();
        }
        int step = keyboard.uKey.wasPressedThisFrame ? 1 : keyboard.yKey.wasPressedThisFrame ? -1 : 0;
        if (step == 0) return;
        int before = guild.PlotPrice;
        guild.SetPlotPrice(guild.PlotPrice + step * Guild.PlotPriceStep);
        if (guild.PlotPrice == before) return;
        Log($"Precio de la parcela: {Currency.Format(guild.PlotPrice)}");
        Save();
    }

    static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

    void DrawTown()
    {
        int sold = guild.Homes.Count, plots = territory ? territory.Plots.Count : 0;
        GUILayout.Label("POBLADO (I: cerrar · Y/U: bajar/subir el precio de la parcela)");
        GUILayout.Label($"Parcelas: {sold} vendidas, {Mathf.Max(0, plots - sold)} libres · precio {Currency.Format(guild.PlotPrice)} "
            + $"({Currency.Format(Guild.MinPlotPrice)}-{Currency.Format(Guild.MaxPlotPrice)}) · {tents.Count} carpas", wrap, GUILayout.Width(TextWidth));
        GUILayout.Label($"Hoy: Corona {Currency.Format(guild.ResourceIncomeToday)} · vitrina {Currency.Format(guild.ShopIncomeToday)} · parcelas y obras "
            + $"{Currency.Format(guild.TownIncomeToday)} · pagado por recursos {Currency.Format(guild.PaidForResourcesToday)}", wrap, GUILayout.Width(TextWidth));
        foreach (var h in guild.Homes)
            GUILayout.Label($"   {h.Owner.Name}: {HomeStatus(h.Owner)}", wrap, GUILayout.Width(TextWidth));
        GUILayout.Space(6);
        string Mark(int row) => row == townRow ? ">" : "  ";
        GUILayout.Label($"RECURSOS (↑↓ elegir · ←→ cambiar) · almacén {guild.StockUnits}/{Guild.StockCapacity}, hoy valen {Currency.Format(guild.StockValue)}"
            + " · C en el mostrador: vender a la Corona todo menos lo de la vitrina", wrap, GUILayout.Width(TextWidth));
        GUILayout.Label($"{Mark(0)} Compra a los aventureros al {guild.BuyShare} % del precio de la Corona ({Guild.MinBuyShare}-{Guild.MaxBuyShare} %)", wrap, GUILayout.Width(TextWidth));
        GUILayout.Label($"{Mark(1)} Vitrinas: {guild.BuiltCount(Building.DisplayCase)}, {guild.ShopUnits}/{guild.ShopCapacity} a la venta · precio: Corona +{guild.ShopMarkup} %", wrap, GUILayout.Width(TextWidth));
        var rows = ResourceRows();
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0, shown = guild.Shop.TryGetValue(r.Id, out int s) ? s : 0;
            int today = guild.PriceToday(r), yesterday = guild.PriceOn(r, guild.Day - 1);
            string trend = today > yesterday ? "▲" : today < yesterday ? "▼" : "=";
            GUILayout.Label($"{Mark(i + 2)} {units} {(units == 1 ? r.Unit : r.Units)}{(shown > 0 ? $" (+{shown} en vitrina)" : "")}: {Currency.Format(today)} {trend}"
                + $" · paga {Currency.Format(guild.BuyPrice(r))} · vitrina {Currency.Format(guild.ShopPrice(r))} · {UseNames[(int)guild.UseOf(r.Id)]}", wrap, GUILayout.Width(TextWidth));
        }
    }
}

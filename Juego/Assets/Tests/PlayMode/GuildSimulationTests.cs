using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

public class GuildSimulationTests : GuildSceneFixture
{
    // A whole day and night (24 real minutes) and a quarter of the next morning.
    const float TimeScale = 20f, SimulatedSeconds = 30 * 60f;
    const float MaxSecondsInOneState = 280f; // asleep at home is apart
    // Patience grows with the place in the line (Guild.QueuePatienceCap): the third request, left unanswered on purpose below,
    // may have joined third and keep that patience (360 s) while the line waits behind it; plus forming and walking.
    static readonly float MaxSecondsInLine = (float)Guild.QueuePatienceCap(2, Guild.CounterPatienceSeconds) + 60f;
    // The longest the hall may go without one of the guild's adventurers in it. 30 s before they walked to the gate for every
    // mission (task 14): each outing now keeps them out of the hall a minute or more, so 90 s and half an adventurer on average.
    const float MaxEmptyHall = 90f, MinHallAverage = 0.3f; // 0.3 since gathering jobs (task 20) send more of them out
    const float MaxAscensionWait = 600f; // 10 game hours at most at the counter waiting for an ascension; 20 left for it to come back
    const int HallStretchHours = 3; // the average is taken by stretches of this many hours (task 64: missions last hours)

    [UnityTest, Timeout(900000)]
    public IEnumerator GuildRunsADayAndANightAndTheLoopKeepsMoving()
    {
        var problems = new List<string>();
        void Problem(string text) { if (problems.Count < 40) problems.Add($"t={Time.time:0}s {text}"); }

        var guild = Game.Guild;
        // Phase 0 tests the Boss serving requests alone (2nd rejected, 3rd ignored); receptionists are hired at phase 1.
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        var founders = new HashSet<AdventurerNpc>(Npcs()); // the population grows during the run; latecomers may not finish a trip
        // Missions last hours since task 64: nobody reaches the top of rank F within 30 hours (LongGameTests sees rank E by day 5).
        // Three founders start there, as on a later day, so an ascension can be asked for, approved and resolved in this run.
        foreach (var a in guild.Adventurers.Take(3)) { a.Level = Adventurer.MaxLevel(Rank.F); a.Experience = 0; }
        var startLevel = guild.Adventurers.ToDictionary(a => a, a => a.Level);
        // Since plots cost 1-5 gold a single day no longer pays one; the Boss's lowest price keeps the plot-and-house loop in reach here.
        guild.SetPlotPrice(Guild.MinPlotPrice);
        int startCopper = guild.Copper, minCopper = guild.Copper;
        var last = new Dictionary<AdventurerNpc, (State state, float since)>();
        var trips = new Dictionary<AdventurerNpc, int>();
        var longest = new Dictionary<State, float>();
        int turnedAway = 0, requests = 0, approvedByUs = 0;
        bool answered = false, eHeld = false, secondE = false;
        AdventurerNpc answeredLeader = null;
        Mission answeredMission = null;
        float nextSample = Time.time;
        // Rank may only change through an ascension logged in the same frame; level stays inside the rank.
        var rankSeen = guild.Adventurers.ToDictionary(a => a, a => a.Rank);
        var promoted = new Dictionary<string, Rank>();
        int logRead = 0;
        float firstCap = -1, firstAscensionRequest = -1, firstAscensionResolved = -1;

        // Days and the Crown's contracts: day 1 dawned on booting, with the morning wave plus daily gather and night contracts on the board.
        if (guild.Day != 1) Problem($"a new guild starts on day {guild.Day}, not day 1");
        int batch = guild.Board.Count(m => m.PostedDay == 1);
        int rule = Guild.WaveShare(guild.DailyJobCount, (int)DayPhase.Morning)
            + Guild.WaveShare(guild.DailyDungeonCount, (int)DayPhase.Morning)
            + Guild.DailyGatherJobs + Guild.NightJobs + guild.NightDungeonCount;
        if (batch != rule) Problem($"day 1 posted {batch} contracts, the rule says {rule}");
        int dawns = 0;
        var rankAtLastFrame = guild.Rank;

        // The receptionist, while the Boss is away from the counter. Phases of the Boss: 0, at the counter for requests 1-3
        // (approve, reject, leave to time out); 1, away with her policy "only the Boss" until she rejects one; 2, away with the
        // trusting policy until she approves one; 3, back at the counter with the cautious policy, approving everything.
        int phase = 0, herApprovals = 0, herRejections = 0;
        var keys = new Queue<Key>();
        bool keyHeld = false, bossBack = false;
        var away = new Vector3(3.2f, 1.1f, -2.5f);

        // The town: resources bought from the adventurers and sold (the Boss presses C at the counter once a minute), the till's
        // curve, plots bought and houses built, everyone home at their own hours and back after.
        var till = new List<(float t, int copper)>();
        int stockSeen = 0, gathered = 0, salesAccepted = 0;
        bool sellWeapons = false;
        var weaponSales = new List<(int weapons, int copper)>();
        var wentHome = new HashSet<AdventurerNpc>();
        bool nightSeen = false, wasNight = false;
        // The guild never closes: who is in the hall and who is asleep, by the hour; night contracts taken only at night.
        var inHallByHour = new float[24];
        var asleepByHour = new float[24];
        var secondsByHour = new float[24];
        float lastInHall = Time.time, longestEmpty = 0;
        string emptyHallSnapshot = "";
        var nightTaken = new HashSet<Mission>();
        var nightReports = new List<string>();

        PutBossAt(AtCounter);
        Time.timeScale = TimeScale;
        float start = Time.time, end = Time.time + SimulatedSeconds;
        while (Time.time < end)
        {
            yield return null;

            for (; logRead < Log.Count; logRead++)
            {
                string line = Log[logRead];
                if (line.StartsWith("   ") && logRead > 0 && Log[logRead - 1].Contains("nocturna") && nightReports.Count < 8) nightReports.Add(Log[logRead - 1] + "\n" + line);
                var dawn = Regex.Match(line, @"^Amanece el día (\d+): la Corona trae (\d+) contratos?");
                if (dawn.Success)
                {
                    dawns++;
                    int day = int.Parse(dawn.Groups[1].Value), posted = int.Parse(dawn.Groups[2].Value);
                    int expected(Rank r) => Guild.WaveShare(Guild.DailyJobs + (int)r, (int)DayPhase.Morning)
                        + Guild.WaveShare(Guild.DailyDungeons + (int)r + guild.BuiltCount(Building.MissionBoard), (int)DayPhase.Morning)
                        + Guild.DailyGatherJobs + Guild.NightJobs + guild.NightDungeonCount;
                    if (day != guild.Day) Problem($"dawn of day {day} logged on day {guild.Day}");
                    if (posted != expected(rankAtLastFrame) && posted != expected(guild.Rank)) Problem($"day {day} posted {posted} contracts for a guild of rank {guild.Rank}");
                    if (guild.Board.Count(m => m.PostedDay == day) == 0) Problem($"day {day}'s contracts are not on the board");
                }
                var decision = Regex.Match(line, @"^Recepcionista \((prudente|confiada|solo el Jefe)\): (aprueba|rechaza|guarda)");
                if (decision.Success)
                {
                    string policy = decision.Groups[1].Value, verb = decision.Groups[2].Value;
                    if (phase == 0) Problem($"receptionist decided in phase 0 with none on shift: {line}");
                    bool high = line.Contains("dificultad alta"), below = line.Contains("por debajo del rango");
                    if (verb == "aprueba")
                    {
                        herApprovals++;
                        if (policy == "solo el Jefe" || (policy == "prudente" && (high || below)) || (policy == "confiada" && high && below)) Problem($"approved against her policy: {line}");
                    }
                    else if (policy == "prudente" && !high && !below || policy == "confiada" && !(high && below)) Problem($"held or rejected against her policy: {line}");
                    if (verb == "rechaza") herRejections++;
                }
                if (firstAscensionRequest < 0 && Regex.IsMatch(line, @"^Grupo de \d+ pide permiso para Misión de ascenso")) firstAscensionRequest = Time.time - start;
                if (firstAscensionResolved < 0 && Regex.IsMatch(line, @"^Grupo de \d+ · Misión de ascenso")) firstAscensionResolved = Time.time - start;
                var ascended = Regex.Match(line, @"ascienden a rango (\w): (.+)$");
                if (ascended.Success)
                    foreach (var name in ascended.Groups[2].Value.Split(new[] { ", " }, System.StringSplitOptions.None))
                        promoted[name] = (Rank)System.Enum.Parse(typeof(Rank), ascended.Groups[1].Value);
            }
            foreach (var a in guild.Adventurers)
            {
                if (a.Level < Adventurer.MinLevel(a.Rank) || a.Level > Adventurer.MaxLevel(a.Rank)) Problem($"{a.Name} at level {a.Level} with rank {a.Rank}");
                if (firstCap < 0 && a.Level == Adventurer.MaxLevel(Rank.F)) firstCap = Time.time - start;
                if (!rankSeen.TryGetValue(a, out var before)) { rankSeen[a] = a.Rank; continue; }
                if (a.Rank == before) continue;
                bool matched = promoted.TryGetValue(a.ShownName, out var to) || promoted.TryGetValue(a.Name, out to);
                if (!matched || to != a.Rank || a.Rank != before + 1)
                    Problem($"{a.Name} went from rank {before} to {a.Rank} without an ascension");
                promoted.Remove(a.ShownName);
                promoted.Remove(a.Name);
                rankSeen[a] = a.Rank;
            }

            // The Boss: at the counter approves every party request, except the 2nd (rejected) and the 3rd (left to time out);
            // then leaves the counter to the receptionist for a while (see phase above), and comes back.
            if (eHeld)
            {
                KeysUp();
                eHeld = false;
                var at = Boss.transform.position;
                // Several requests can wait now: only the one we answered counts; if another is now the Boss's, ours was resolved.
                bool sameRequest = Game.PartyClosed && Game.PartyLeader == answeredLeader && Game.PartyMission == answeredMission;
                if (sameRequest && Game.PartyNoteShown) secondE = true; // E opened the note of this same request (task 31); E again, next frame, approves
                else if (sameRequest) Problem($"key ignored: Boss at {at}, {Vector3.Distance(at, CounterCenter):0.00} m from the counter (reach 3)");
            }
            else if (secondE) { secondE = false; KeyDown(Key.E); eHeld = true; approvedByUs++; }
            else if (keyHeld) { KeysUp(); keyHeld = false; }
            else if (keys.Count > 0) { KeyDown(keys.Dequeue()); keyHeld = true; }
            else if (sellWeapons && (phase == 0 || phase == 3) && Game.PartySize == 0)
            {
                // Every few minutes the Boss sells to the Crown what it buys (Rare or better), as he would from the storage menu over a
                // whole day; time stands still meanwhile, and no party is waiting for him. The menu itself is IMGUI: not clickable here.
                sellWeapons = false;
                Time.timeScale = 0;
                int count = guild.Storage.Count, before = guild.Copper;
                foreach (var w in guild.Storage.Where(Guild.CrownBuys).ToList()) guild.Sell(w);
                weaponSales.Add((count - guild.Storage.Count, guild.Copper - before));
                yield return null;
                Time.timeScale = TimeScale;
            }
            // The Boss stays at the counter until he approves an ascension (or for a while): under "solo el Jefe" she would reject
            // it, and an ascension of 8 to 12 hours approved late does not come back within the run.
            else if (phase == 0 && Log.Any(l => l.Contains("el Jefe los ignoró"))
                && (Time.time - start > MaxAscensionWait || Log.Any(l => l.StartsWith("Aprobado:") && l.Contains("Misión de ascenso"))))
            {
                phase = 1;
                if (Game.InCounterMode) Game.CloseCounterModeImmediate();
                PutBossAt(away);
                if (!guild.ReceptionistHired) keys.Enqueue(Key.J);
                keys.Enqueue(Key.H); // prudente -> confiada
                keys.Enqueue(Key.H); // -> solo el Jefe
            }
            else if (phase == 1 && !guild.ReceptionistHired && guild.Copper >= Guild.ReceptionistPrice(0)) keys.Enqueue(Key.J);
            else if (phase == 1 && herRejections > 0)
            {
                phase = 2;
                keys.Enqueue(Key.H); // -> prudente
                keys.Enqueue(Key.H); // -> confiada
            }
            else if (phase == 2 && !guild.ReceptionistHired && guild.Copper >= Guild.ReceptionistPrice(0)) keys.Enqueue(Key.J);
            else if (phase == 2 && herApprovals > 0)
            {
                phase = 3;
                keys.Enqueue(Key.H); // -> solo el Jefe
                keys.Enqueue(Key.H); // -> prudente
            }
            else if (phase == 3 && !bossBack && guild.Policy == ReceptionPolicy.Cautious) { PutBossAt(AtCounter); bossBack = true; }
            else if ((phase == 0 || phase == 3) && Game.PartyClosed && !answered && Vector3.Distance(Boss.transform.position, CounterCenter) < 3)
            {
                answered = true;
                answeredLeader = Game.PartyLeader;
                answeredMission = Game.PartyMission;
                // An ascension is always approved and does not count as request 2 or 3: rejected or ignored, none might come back.
                bool ascension = answeredMission?.IsAscension == true;
                if (!ascension) requests++;
                if (ascension || requests != 3)
                {
                    if (Game.InCounterMode) Game.CloseCounterModeImmediate();
                    PutBossAt(AtCounter);
                    KeyDown(!ascension && requests == 2 ? Key.Q : Key.E);
                    eHeld = true;
                }
            }
            if (!Game.PartyClosed || Game.PartyLeader != answeredLeader || Game.PartyMission != answeredMission)
            {
                // The request left unanswered joined another group before it timed out: leave the next one unanswered instead.
                if (answered && requests == 3 && !Log.Any(l => l.Contains("el Jefe los ignoró"))) requests = 2;
                answered = false;
                answeredLeader = null;
                answeredMission = null;
            }
            if (phase == 1 && Game.Guild.Policy != ReceptionPolicy.BossOnly && keys.Count == 0 && !keyHeld) Problem($"H did not reach 'solo el Jefe': {Game.Guild.Policy}");
            rankAtLastFrame = guild.Rank;

            // With no receptionist the guild trades only what the Boss accepts: he takes every request that reaches the counter
            // (the panel and its keys are TownPlayTests').
            if (Game.TradeAsker && Game.TradeAsker.AtPlotSpot && Game.PendingTradeOffer is TradeOffer trade
                && guild.AcceptTrade(trade) && trade.Selling) salesAccepted++;

            if (guild.Copper < 0 || guild.Debt < 0) Problem($"money went negative: copper {guild.Copper}, debt {guild.Debt}");
            minCopper = Mathf.Min(minCopper, guild.Copper);
            foreach (var a in guild.Adventurers) if (a.Copper < 0) Problem($"{a.Name} has {a.Copper} copper");
            gathered += Mathf.Max(0, guild.StockUnits - stockSeen);
            stockSeen = guild.StockUnits;

            var npcs = Npcs();
            int waiting = npcs.Count(n => n.Current == State.Waiting);
            // Since every job goes through the counter note, those in line behind the current request also wait; only a party's
            // leader stands in line, its members go on with their day until the approved group gathers on the square (JoinParty).
            if (waiting != Game.WaitingCount) Problem($"{waiting} NPCs Waiting but {Game.WaitingCount} should (party {Game.PartySize}, line {Game.CounterQueueCount})");

            foreach (var npc in npcs)
            {
                var p = npc.transform.position;
                // Visible NPCs stay in the building or on the path out of the entrance door to the square;
                // on the way home and back, inside the town's boundary and outside the building's walls.
                bool inHall = GuildHall.IsInBuilding(p, 0.25f);
                bool onDoorPath = Mathf.Abs(p.x - GuildHall.EntranceCenter.x) <= 1.75f
                    && p.z >= GuildHall.EntranceOutside.z - 0.15f && p.z <= GuildHall.EntranceCenter.z + 0.15f;
                bool inTown = npc.InTown && Territory.IsInsideTownBounds(p) && !GuildHall.IsInBuilding(p, 0.4f);
                if (npc.Visible && (!(inHall || onDoorPath || inTown) || Mathf.Abs(p.y - 1) > 0.01f))
                    Problem($"{npc.name} ({npc.Current}) out of the hall, the door path and the town at {p}");
                if (npc.Current == State.Idle && npc.Visible && !npc.InTown && GuildHall.RoomAt(p) is Room idleRoom
                    && idleRoom.Kind is RoomKind.BossOffice or RoomKind.BossQuarters or RoomKind.Storage)
                    Problem($"{npc.name} idled in restricted room {idleRoom.Kind} at {p}");
                if (npc.Current == State.Home) wentHome.Add(npc);
                if (!last.TryGetValue(npc, out var prev)) { last[npc] = (npc.Current, Time.time); continue; }
                if (prev.state == npc.Current) continue;

                float spent = Time.time - prev.since;
                longest[prev.state] = Mathf.Max(longest.TryGetValue(prev.state, out var l) ? l : 0, spent);
                if ((prev.state == State.ToBoard || prev.state == State.ToCounter) && npc.Current == State.Returning
                    && !Game.InAnyParty(npc)) // the board had nothing for them; one called into a group on its way also turns back, with work
                {
                    turnedAway++;
                    Debug.Log($"[QA] turned away: {npc.name} rank {npc.Data.Rank}, party {(Game.PartyClosed ? "closed" : Game.PartySize > 0 ? "forming" : "none")}, "
                        + "board: " + string.Join(", ", guild.Board.Select(m => $"{m.Rank}{(m.IsDungeon ? " dungeon" : " job")}")));
                }
                if (prev.state == State.OnMission || (prev.state == State.ToDoor && npc.Current == State.Returning))
                    trips[npc] = (trips.TryGetValue(npc, out var t) ? t : 0) + 1;
                last[npc] = (npc.Current, Time.time);
            }
            // Each sleeps at home at its own hours on purpose: that is not stuck. Out of them, it is up within moments.
            foreach (var npc in npcs)
            {
                bool sleepTime = Game.SleepTime(npc);
                if (npc.Current is State.Home or State.ToHome && sleepTime) last[npc] = (npc.Current, Time.time);
                else if (npc.Current == State.Home && Time.time - last[npc].since > 15) Problem($"{npc.name} still at home {Time.time - last[npc].since:0}s after its sleep");
            }
            // Never empty of the guild's adventurers for long, at any hour; some asleep meanwhile. A party forming on the square
            // right outside counts too (since 2026-11-20 parties gather there instead of at the counter).
            int present = npcs.Count(n => !n.IsViewer && n.Visible
                && ((!n.InTown && GuildHall.IsInBuilding(n.transform.position, 0.25f)) || n.AtPartySquare));
            if (present > 0) lastInHall = Time.time;
            if (Time.time - lastInHall > MaxEmptyHall * 0.8f && Time.time - lastInHall > longestEmpty) // what everyone is doing while the hall stays empty, for the report
                emptyHallSnapshot = $"at {guild.Hour:0.0}h: " + string.Join(", ", npcs.Where(n => !n.IsViewer).GroupBy(n => n.Current).Select(g => $"{g.Key} {g.Count()}"));
            longestEmpty = Mathf.Max(longestEmpty, Time.time - lastInHall);
            int hour = (int)guild.Hour;
            inHallByHour[hour] += present * Time.deltaTime;
            asleepByHour[hour] += npcs.Count(n => n.Current == State.Home) * Time.deltaTime;
            secondsByHour[hour] += Time.deltaTime;
            // Night contracts: taken only at night (this frame or the last, should dawn have come in between).
            foreach (var npc in npcs)
                if (npc.Mission is Mission nm && nm.Night && nightTaken.Add(nm) && !guild.IsNight && !wasNight)
                    Problem($"night contract {nm.Name} taken by day, at {guild.Hour:0.00}h");
            nightSeen |= guild.IsNight;
            wasNight = guild.IsNight;
            foreach (var pair in last)
            {
                float limit = pair.Value.state == State.OnMission ? (float)(Guild.AscensionMaxHours * Guild.HourSeconds)
                    : pair.Value.state == State.Waiting ? MaxSecondsInLine : MaxSecondsInOneState;
                if (pair.Key && Time.time - pair.Value.since > limit) // the dead are destroyed (task 19)
                    Problem($"{pair.Key.name} stuck in {pair.Value.state} for {Time.time - pair.Value.since:0}s ({pair.Key.MoveDebug})");
            }

            if (Time.time >= nextSample)
            {
                nextSample += 60;
                sellWeapons |= till.Count % 5 == 4; // every 5 minutes
                till.Add((Time.time - start, guild.Copper));
                if (Vector3.Distance(Boss.transform.position, CounterCenter) < 3 && guild.StockValue > 0) keys.Enqueue(Key.C); // the Boss sells to the Crown
                Debug.Log($"[QA] t={Time.time:0}s copper={guild.Copper} board={guild.Board.Count} storage={guild.Storage.Count} "
                    + $"stock={guild.StockUnits} (~{guild.StockValue}c) homes={string.Join(",", guild.Homes.Select(h => $"{(h.Owner?.Name ?? "en venta")}:{h.Stage}{(h.Building ? "+" : "")}"))} "
                    + "ranks=" + string.Join(",", guild.Adventurers.Select(a => $"{a.Rank}{a.Level}{(a.AscensionCooldown > 0 ? "w" : "")}"))
                    + " adventurerCopper=" + string.Join(",", guild.Adventurers.Select(a => a.Copper)));
            }
        }
        Time.timeScale = 1;

        int partyResolved = Log.Count(l => Regex.IsMatch(l, @"^Grupo de \d+ · "));
        int approved = Log.Count(l => l.StartsWith("Aprobado:"));
        var results = Log.Select(l => Regex.Match(l, @" · (Exito|Fracaso|Derrota|Parcial)")).Where(m => m.Success)
            .GroupBy(m => m.Groups[1].Value).Select(g => $"{g.Key}={g.Count()}");
        Debug.Log($"[QA] summary: requests={requests} approved={approved} partyResolved={partyResolved} turnedAway={turnedAway} "
            + $"results: {string.Join(" ", results)} minCopper={minCopper} finalCopper={guild.Copper} "
            + $"longest: {string.Join(" ", longest.Select(p => $"{p.Key}={p.Value:0}s"))} "
            + $"disbanded: {string.Join(" | ", Log.Where(l => l.StartsWith("Grupo disuelto")))}");

        if (requests < 3) Problem($"only {requests} party requests reached the Boss");
        if (approved != approvedByUs) Problem($"the Boss pressed E {approvedByUs} times but {approved} parties were approved");
        int stillOut = Npcs().Where(n => n.Party != null).Select(n => n.Party).Distinct().Count();
        // Since 2026-11-21 solo jobs go through the note too: their results read "Name · Mission · Result" and they travel without a party.
        // Errands (task 95) may also end "Parcial".
        int soloResolved = Log.Count(l => !l.StartsWith("Grupo de") && Regex.IsMatch(l, @"^[^·]+ · [^·]+ · (Exito|Fracaso|Derrota|Parcial)"));
        int soloOut = Npcs().Count(n => n.Party == null && n.Current is State.ToDoor or State.OnMission);
        if (approved + herApprovals != partyResolved + stillOut + soloResolved + soloOut)
            Problem($"{approved} requests approved by the Boss and {herApprovals} by the receptionist, but {partyResolved} parties and {soloResolved} solo jobs resolved, {stillOut} parties and {soloOut} solo still out");
        Debug.Log($"[QA] days: day {guild.Day} at {guild.DayTime:0}s ({guild.Phase}), {dawns} dawns seen; "
            + $"receptionist: {herApprovals} approved, {herRejections} rejected; phase {phase}; open contracts {guild.OpenContracts}; "
            + string.Join(" | ", Log.Where(l => l.StartsWith("Amanece") || l.StartsWith("Recepcionista") || l.StartsWith("Política"))));
        if (guild.Day < 2 || dawns < 1) Problem($"the days did not advance: day {guild.Day}, {dawns} dawns seen");
        if (phase < 3) Problem($"the receptionist part stopped at phase {phase} (1: no rejection under 'solo el Jefe', 2: no approval under 'confiada')");
        if (partyResolved < 1) Problem("no party dungeon was resolved");
        if (!Log.Any(l => l.Contains("rechazado por el Jefe"))) Problem("Q did not reject the 2nd party");
        if (!Log.Any(l => l.Contains("el Jefe los ignoró"))) Problem("the unanswered 3rd party did not time out");
        foreach (var npc in Npcs().Where(founders.Contains))
            if (!trips.ContainsKey(npc)) Problem($"{npc.name} never went on a mission and came back");
        if (turnedAway > 0) Problem($"{turnedAway} counter visits found nothing to take (board had no job for an idle adventurer)");
        // Loot buy-backs turn the till into storage; what the Crown would pay once appraised, less the appraisal, is still the guild's.
        int netWorth = guild.Copper + guild.Storage.Sum(s => Guild.CrownBuys(s)
            ? System.Math.Max(0, (int)(s.Value * guild.PriceIndex * Guild.CrownAppraisedShare) - guild.AppraisalCostOf(s)) : 0);
        Debug.Log($"[QA] net worth {netWorth} (till {guild.Copper}, {guild.Storage.Count} weapons in storage)");
        if (netWorth <= startCopper) Problem($"guild net worth did not grow: {startCopper} -> {netWorth} (till {guild.Copper})");
        int ascensionsTried = Log.Count(l => Regex.IsMatch(l, @"^Grupo de \d+ · Misión de ascenso"));
        int ascensionsWon = Log.Count(l => l.Contains("ascienden a rango"));
        Debug.Log($"[QA] levels: first F cap at {firstCap:0}s, first ascension request at {firstAscensionRequest:0}s, resolved at {firstAscensionResolved:0}s; "
            + $"ascensions {ascensionsWon}/{ascensionsTried}; highest rank {guild.Adventurers.Max(a => a.Rank)}; "
            + "requests: " + string.Join(" | ", Log.Where(l => l.Contains("pide permiso"))));
        if (!guild.Adventurers.Any(a => a.Level > (startLevel.TryGetValue(a, out var l0) ? l0 : 1))) Problem("nobody leveled up");
        if (firstAscensionRequest < 0) Problem("no ascension reached the Boss");
        // By the Boss or, while he was away, by the receptionist.
        if (!Log.Any(l => (l.StartsWith("Aprobado:") || Regex.IsMatch(l, @"^Recepcionista \([^)]*\): aprueba")) && l.Contains("Misión de ascenso"))) Problem("no ascension was approved");
        if (ascensionsTried < 1) Problem("no ascension was resolved");
        if (!guild.Adventurers.Any(a => a.Copper > 0)) Problem("no adventurer earned money");

        // Resources and the till: handed in, sold to the Crown, and enough for the guild to pay its receptionist every dawn.
        till.Add((Time.time - start, guild.Copper));
        float meanT = till.Average(p => p.t), meanC = (float)till.Average(p => p.copper);
        float slope = till.Sum(p => (p.t - meanT) * (p.copper - meanC)) / Mathf.Max(1, till.Sum(p => (p.t - meanT) * (p.t - meanT))) * 60;
        int sales = Log.Count(l => l.StartsWith("La Corona compró"));
        Debug.Log($"[QA] till curve (s:copper): {string.Join(" ", till.Select(p => $"{p.t:0}:{p.copper}"))}; trend {slope:+0;-0} copper/min; "
            + $"min {minCopper}; resources gathered {gathered}, {sales} sales: " + string.Join(" | ", Log.Where(l => l.StartsWith("La Corona compró"))));
        if (gathered == 0) Problem("no resources were handed in");
        if (sales == 0) Problem("the Boss never sold resources to the Crown");
        Debug.Log($"[QA] weapons sold from the storage every 5 minutes: {string.Join(" ", weaponSales.Select(w => $"{w.weapons}:{w.copper}c"))}");
        if (slope <= 0 || guild.Copper <= startCopper) Problem($"the till did not trend up: {startCopper} -> {guild.Copper}, {slope:0} copper/min");

        // Plots and houses: bought with the adventurers' money, and built overnight.
        Debug.Log("[QA] town: " + string.Join(" | ", Log.Where(l => l.Contains("compró la parcela") || l.Contains(" paga ") || l.StartsWith("Obra terminada"))));
        // Author, 2026-11-19: the town grows slowly and missions last hours, so one day earns nobody a plot; reported only.
        // TownPlayTests.AnNpcWithTheMoneyAsksForAPlotAndTheBossSellsIt checks the buying in play.
        // Houses need 10 wood and 10 stone since task 20: one day is too short to start one; LongGameTests checks them over days.
        Debug.Log("[QA] homes: " + string.Join(", ", guild.Homes.Select(h => $"{(h.Owner?.Name ?? "en venta")} {h.Stage}")));
        if (!nightSeen) Problem("no night was seen");
        Debug.Log($"[QA] sleep: {wentHome.Count} of {Npcs().Length} slept at home and came back; longest the hall went without a guild adventurer {longestEmpty:0.0}s; "
            + "in the hall / asleep by hour: " + string.Join(" ", Enumerable.Range(0, 24).Where(h => secondsByHour[h] > 0)
                .Select(h => $"{h:00}h {inHallByHour[h] / secondsByHour[h]:0.0}/{asleepByHour[h] / secondsByHour[h]:0.0}")));
        if (wentHome.Count < Npcs().Length / 2) Problem($"only {wentHome.Count} of {Npcs().Length} adventurers slept at home");
        // Author, 2026-11-20: an empty hall is fine (they are on missions or living their lives); reported only.
        if (longestEmpty > MaxEmptyHall) Debug.Log($"[QA] the hall went {longestEmpty:0}s without one of the guild's adventurers ({emptyHallSnapshot})");
        for (int h = 0; h < 24; h++)
            if (secondsByHour[h] == 0) Problem($"the run never saw {h:00}h");
        // By stretches of 3 hours: one hour is a single 60 s sample, and since task 64 one adventurer's absence lasts hours.
        for (int h = 0; h < 24; h += HallStretchHours)
        {
            float present = 0, seconds = 0;
            for (int k = h; k < h + HallStretchHours; k++) { present += inHallByHour[k]; seconds += secondsByHour[k]; }
            if (seconds == 0 || present / seconds < MinHallAverage) Problem($"from {h:00}h to {h + HallStretchHours:00}h the hall had {(seconds == 0 ? 0 : present / seconds):0.0} guild adventurers on average");
        }
        if (asleepByHour.Count(x => x > 0) < 12) Problem($"someone was asleep in only {asleepByHour.Count(x => x > 0)} of the 24 hours");
        Debug.Log($"[QA] night contracts taken: {nightTaken.Count} ({string.Join(", ", nightTaken.Select(m => m.Name))}); "
            + string.Join(" | ", Log.Where(l => l.Contains("nocturna") && !l.StartsWith("   "))));
        foreach (var r in nightReports) Debug.Log("[QA] night report: " + r);
        if (nightTaken.Count == 0) Problem("no night contract was taken");

        // Resources: bought from the adventurers who brought them.
        Debug.Log("[QA] resources: " + string.Join(" | ", Log.Where(l => l.Contains("el gremio les compra") || l.Contains("se quedan con") || l.Contains("mercader")).Take(12)));
        if (salesAccepted == 0 && !Log.Any(l => l.Contains("el gremio les compra"))) Problem("the guild never bought resources from the adventurers");

        // Traits, reports and the guild's rank: every mission is narrated from the data, and the record with the Crown grows.
        var story = Game.Narrator;
        Debug.Log($"[QA] story: guild rank {guild.Rank}, reputation {guild.Reputation}; reports {story.Reports}, fallbacks {story.Fallbacks}, "
            + $"trait lines {story.TraitLines}, relation lines {story.RelationLines}, flavour {story.FlavorLines}; deeds {guild.Deeds.Count}; "
            + "promotions: " + string.Join(" | ", Log.Where(l => l.StartsWith("¡La Corona eleva"))) + "; traits: "
            + string.Join(", ", guild.Adventurers.Select(a => $"{a.Name}={string.Join("+", a.Traits ?? new List<string>())}")) + "; relations: "
            + string.Join(", ", guild.Relations().Where(r => r.affinity != 0).Select(r => $"{r.a.Name}-{r.b.Name} {r.affinity}")));
        foreach (var line in Log.Where(l => l.StartsWith("   "))) Debug.Log("[QA] report:" + line);
        foreach (var deed in guild.Deeds) Debug.Log("[QA] deed: " + deed.Text);
        if (story.Reports == 0) Problem("no mission was narrated");
        if (story.Fallbacks > 0) Problem($"{story.Fallbacks} missions fell back to the plain line with the real data");
        if (guild.Adventurers.Any(a => a.Traits == null || a.Traits.Count != Guild.TraitsPerAdventurer)) Problem("an adventurer has no traits");
        if (guild.Reputation == 0) Problem("the guild earned no reputation with the Crown");
        if (guild.Storage.Count + guild.Adventurers.Count(a => a.MainHand != null || a.OffHand != null) == 0) Problem("no weapon appeared");

        // The storage at the end of the day: appraise and sell to the Crown what it buys (Rare or better), as the storage menu does;
        // the cheaper ones stay for the guild's shop. Frozen: a mission coming back mid-sale would add weapons to the storage.
        Time.timeScale = 0;
        int stored = guild.Storage.Count, copperBefore = guild.Copper;
        var forCrown = guild.Storage.Where(Guild.CrownBuys).ToList();
        foreach (var w in forCrown) { guild.Appraise(w, new System.Random(1)); guild.Sell(w); }
        if (guild.Storage.Any(Guild.CrownBuys)) Problem($"{guild.Storage.Count(Guild.CrownBuys)} weapons the Crown buys were left in storage");
        if (forCrown.Count > 0 && guild.Copper <= copperBefore) Problem("selling the storage to the Crown did not pay");
        yield return null;
        yield return null;
        var display = GuildHall.Display + Vector3.up * 1.6f;
        int models = Object.FindObjectsByType<Transform>().Count(t => t.parent == null && (t.position - display).sqrMagnitude < 0.01f);
        if (guild.Storage.Count == 0 && models != 0) Problem($"{models} weapon models left on the empty display stand");
        Debug.Log($"[QA] display: sold {stored} weapons for {guild.Copper - copperBefore} copper");

        // The reports (L) and the wall of deeds (M) panels open and close; an error drawing them fails the test.
        foreach (var key in new[] { Key.L, Key.M, Key.M })
        {
            yield return Press(key);
            yield return null;
        }
        if (Game.Reports.Count == 0) Problem("the reports panel has nothing to show");

        // The territory counts its inhabitants once a second: one summoned just before the freeze is counted on its next check.
        Time.timeScale = 1;
        for (float until = Time.time + 3; Time.time < until && Territory.Inhabitants != Npcs().Length;) yield return null;
        Time.timeScale = 0;
        CheckTerritory(problems);

        // J dismisses the receptionist and H turns her policy; that, the day and the Crown's contracts survive saving and rebooting.
        if (Game.InCounterMode) Game.CloseCounterModeImmediate(); // hall keys such as J do not work while the Boss stands behind the counter
        if (!guild.ReceptionistHired) yield return Press(Key.J); // she left at a dawn the till could not pay: hire her back first
        yield return Press(Key.J);
        if (!guild.ReceptionistHired) Problem("one J dismissed the receptionist without asking again");
        yield return Press(Key.J); // the second J confirms
        static bool AtTheCounter() => GameObject.Find("Recepcionista").GetComponent<AdventurerFigure>().Visible;
        if (guild.ReceptionistHired || AtTheCounter()) Problem("J did not dismiss the receptionist");
        yield return Press(Key.H); // prudente -> confiada
        Time.timeScale = 0; // nothing moves between saving and the reboot
        yield return null;
        static string Contracts(IEnumerable<Mission> missions) => string.Join(",", missions.Select(m => $"{m.Name}@{m.PostedDay}").OrderBy(s => s)); // contracts, jobs on demand, ascensions
        var inFlight = Npcs().Where(n => n.Mission != null).Select(n => n.Mission).Distinct().ToList();
        // The town too: the stock, the plot price, homes, and each one's tent pitch.
        static string Units(Dictionary<string, int> units) => string.Join(",", units.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}"));
        static string Listings(Guild g) => string.Join(",", g.Listings.OrderBy(p => p.Key).Select(p => $"{p.Key}@{p.Value}"));
        static string Town(Guild g) => $"price {g.PlotPrice}; buy {g.BuyShare}%; stock " + Units(g.Stock) + "; listings " + Listings(g)
            + "; uses " + string.Join(",", g.Uses.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}")) + "; packs " + string.Join(",", g.Adventurers.Select(a => Units(a.Pack)))
            + "; homes " + string.Join(",", g.Homes.Select(h => $"{(h.Owner?.Name ?? "en venta")}@{h.Plot}:{h.Stage}{(h.Building ? "+" : "")}#{h.Seed}"))
            + "; tents " + string.Join(",", g.Adventurers.Select(a => $"{a.Name}:{a.Tent}"));
        var saved = (guild.Day, System.Math.Round(guild.DayTime, 2), guild.Policy, guild.ReceptionistHired, Contracts(guild.Board.Concat(guild.Reserved)), Contracts(inFlight), guild.Copper, Town(guild));
        Game.Save();
        yield return BootScene();
        var back = Game.Guild;
        var backInFlight = Npcs().Where(n => n.Mission != null).Select(n => n.Mission).Distinct().ToList();
        var loaded = (back.Day, System.Math.Round(back.DayTime, 2), back.Policy, back.ReceptionistHired, Contracts(back.Board), Contracts(backInFlight), back.Copper, Town(back));
        if (loaded != saved) Problem($"saved {saved} but loaded {loaded}");
        if (saved.Policy != ReceptionPolicy.Trusting) Problem($"H after 'prudente' gave {saved.Policy}");
        if (AtTheCounter()) Problem("the dismissed receptionist is back at the counter after loading");
        yield return Press(Key.J);
        if (!back.ReceptionistHired || !AtTheCounter()) Problem("J did not hire the receptionist again");
        Time.timeScale = 1;
        yield return new WaitForSeconds(3.5f); // the town's check places the houses once the plots are back
        if (Game.Houses.Count != back.Homes.Count) Problem($"{back.Homes.Count} homes but {Game.Houses.Count} houses in the scene after loading");
        foreach (var a in back.Adventurers)
            if ((back.HomeOf(a)?.Finished != true) != (Game.TentOf(a) != null)) Problem($"{a.Name}: a tent {(Game.TentOf(a) ? "with" : "without")} a finished house");
        Debug.Log($"[QA] save and reload: {saved}");
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    void CheckTerritory(List<string> problems)
    {
        int inhabitants = Npcs().Length;
        if (Territory.Inhabitants != inhabitants) problems.Add($"Territory counts {Territory.Inhabitants} inhabitants, scene has {inhabitants}");
        int expectedPlots = Territory.Plan.PlotCountInOpenBands(Territory.OpenBands);
        if (Territory.Plots.Count != expectedPlots) problems.Add($"{Territory.Plots.Count} plots for {Territory.OpenBands} open bands (expected {expectedPlots})");
        if (Territory.BoundaryRadius <= 0f) problems.Add($"invalid boundary {Territory.BoundaryRadius}");

        foreach (var plot in Territory.Plots)
        {
            var c = plot.Center;
            if (Territory.IsGuildLand(c))
                problems.Add($"plot {plot.Index} lies on guild land at {c}");
            if (!Territory.IsInsideTownBounds(c))
                problems.Add($"plot {plot.Index} sticks out of the boundary");
            // Ground under the plot must be flat at y = 0. The terrain's, not a house's: a built plot has the house's collider on top.
            var hit = Physics.RaycastAll(c + Vector3.up * 100, Vector3.down, 200).FirstOrDefault(h => h.collider.name == "Terreno");
            if (!hit.collider || Mathf.Abs(hit.point.y) > 0.05f)
                problems.Add($"plot {plot.Index} ground at {(hit.collider ? hit.point.y.ToString("0.00") : "none")}");
        }
    }

    // The player stands where a player would: in front of the counter, where the NPCs line up and walk past.
    [UnityTest, Timeout(300000)]
    public IEnumerator BossStandingInFrontOfTheCounterIsNotShovedByAdventurers()
    {
        PutBossAt(InFrontOfCounter);
        yield return null;
        Vector3 start = Boss.transform.position;
        float worst = 0;
        string culprit = null;
        Time.timeScale = TimeScale;
        float end = Time.time + 180;
        while (Time.time < end)
        {
            yield return null;
            float moved = Vector3.Distance(Boss.transform.position, start);
            if (moved <= worst) continue;
            worst = moved;
            var nearest = Npcs().OrderBy(n => Vector3.Distance(n.transform.position, Boss.transform.position)).First();
            culprit = $"{nearest.name} ({nearest.Current}) at {nearest.transform.position}";
        }
        Time.timeScale = 1;
        Debug.Log($"[QA] Boss shoved {worst:0.00} m, last by {culprit}; ends {Vector3.Distance(Boss.transform.position, CounterCenter):0.00} m from the counter");
        Assert.Less(worst, 0.5f, $"the Boss (no input) was moved {worst:0.00} m; nearest NPC then: {culprit}");
    }

    // Decorations come from the mouse wheel and cost a little; F rolls another variant of the preview; nothing can be placed
    // on another piece or on a path that must stay free, and a refused click costs nothing.
    [UnityTest, Timeout(300000)]
    public IEnumerator BuildModePlacesDecorationsRerollsAndRefusesOverlaps()
    {
        var guild = Game.Guild;
        PutBossAt(new Vector3(3.0f, 1.1f, -3.0f));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Press(Key.X); // next tab (Adentro): starts on the first indoor decoration, the chair
        string first = Fingerprint(GameObject.Find("Vista previa"));
        yield return Press(Key.F);
        Assert.AreNotEqual(first, Fingerprint(GameObject.Find("Vista previa")), "F should roll another variant");
        yield return Click();
        Assert.IsNotNull(GameObject.Find("Silla"), "the chair was not placed");
        Assert.AreEqual(500 - 10, guild.Copper);
        Assert.AreEqual(10, guild.Capacity, "a decoration has no rule effect"); // start population is 10 now

        yield return Click(); // the same spot again
        Assert.AreEqual(490, guild.Copper, "a refused placement must not charge");
        Assert.IsTrue(Log.Any(l => l.StartsWith("No cabe ahí")), "the refusal is told in the log");
        yield return Press(Key.Digit1); // a table on top of the chair
        yield return Click();
        Assert.AreEqual(0, guild.BuiltCount(Building.Table), "a table was built over the chair");

        PutBossAt(new Vector3(GuildHall.Circle.x, 1.1f, GuildHall.Circle.z - 1.8f)); // now looking at the summoning circle, which must stay free
        yield return null;
        yield return Click();
        Assert.AreEqual(0, guild.BuiltCount(Building.Table), "a table was built on the summoning circle");
        Assert.AreEqual(490, guild.Copper);
        yield return Press(Key.B);
        Assert.IsNull(GameObject.Find("Vista previa"), "the preview stays after leaving build mode");
        Assert.IsNull(GameObject.Find("Huella"), "the footprint marker stays after leaving build mode");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator BuildModeMovesRerollsRemovesAndPersistsPosition()
    {
        var guild = Game.Guild;
        int startCopper = guild.Copper;
        int initialPlaced = Game.PlacedCount;

        PutBossAt(new Vector3(3.0f, 1.1f, -3.0f));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Press(Key.X); // Adentro tab -> Chair (cost 10)
        yield return Click();

        var chair = Game.PlacedPiece(initialPlaced); // the hall may hold other chairs
        Assert.IsNotNull(chair, "the chair was not placed");
        Vector3 firstPos = chair.transform.position;
        Assert.AreEqual(startCopper - 10, guild.Copper);
        Assert.AreEqual(initialPlaced + 1, Game.PlacedCount);

        var beforeVariant = chair;
        yield return Press(Key.F); // change variant in place while aiming at the placed chair
        chair = Game.PlacedPiece(initialPlaced);
        Assert.IsNotNull(chair);
        // Some chair seeds share a mesh, so the rebuild itself is what is checked, not the shape.
        Assert.AreNotSame(beforeVariant, chair, "F should rebuild the aimed piece with a new seed");
        Assert.AreEqual(firstPos, chair.transform.position, "the new variant stays where the old one was");
        Assert.AreEqual(startCopper - 10, guild.Copper, "changing variant on a placed piece must be free");
        Assert.IsTrue(Log.Any(l => l.StartsWith("Variante nueva")));

        yield return Press(Key.M); // pick up to move
        PutBossAt(new Vector3(2.0f, 1.1f, -3.0f));
        yield return null;
        yield return Click(); // drop at new spot

        Vector3 movedPos = Game.PlacedPiece(initialPlaced).transform.position;
        Assert.Greater(Vector3.Distance(firstPos, movedPos), 0.4f, "the chair should move to the new floor spot");
        Assert.AreEqual(initialPlaced + 1, Game.PlacedCount, "moving must keep the placed count unchanged");
        Assert.AreEqual(startCopper - 10, guild.Copper, "moving a piece must be free");
        Assert.IsTrue(Log.Any(l => l.StartsWith("Movido")));

        yield return Press(Key.B);
        yield return BootScene();

        var reloadedChair = Game.PlacedPiece(initialPlaced);
        Assert.IsNotNull(reloadedChair, "save and load must preserve the placed chair");
        Assert.Less(Vector3.Distance(movedPos, reloadedChair.transform.position), 0.05f, "save and load must preserve the moved position");
        Assert.AreEqual(initialPlaced + 1, Game.PlacedCount);

        PutBossAt(new Vector3(2.0f, 1.1f, -3.0f));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Press(Key.Delete);

        Assert.IsFalse(reloadedChair, "Delete should remove the aimed chair");
        Assert.AreEqual(initialPlaced, Game.PlacedCount);
        // Decision 2026-12-08: a decoration taken down is kept, not refunded, and goes back down for free.
        Assert.AreEqual(startCopper - 10, Game.Guild.Copper, "removing a decoration gives no copper back");
        Assert.AreEqual(1, Game.StoredPieceCount, "the chair is kept");
        Assert.IsTrue(Log.Any(l => l.StartsWith("Guardado:")));
        yield return Press(Key.X); // Adentro tab -> Chair again: the kept one
        yield return Click();
        Assert.AreEqual(initialPlaced + 1, Game.PlacedCount, "the kept chair goes back down");
        Assert.AreEqual(0, Game.StoredPieceCount);
        Assert.AreEqual(startCopper - 10, Game.Guild.Copper, "placing a kept piece is free");
        Assert.IsTrue(Log.Any(l => l.StartsWith("Colocado:")));
        yield return Press(Key.B);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator BuildingATableSummonsTwoAndGrowsPlotsAndBoundary()
    {
        var guild = Game.Guild;
        int plotsBefore = Territory.Plots.Count;
        Assert.AreEqual(10, guild.Capacity); // start population is 10 now
        Assert.AreEqual(Territory.Plan.PlotCountInOpenBands(TownTuning.OpenBandsAtStart), plotsBefore);

        // The Boss looks 45 degrees down at the floor, enters build mode (Table is the default), clicks and leaves.
        PutBossAt(new Vector3(3.0f, 1.1f, -3.0f));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Click();
        yield return Press(Key.B);

        Assert.AreEqual(1, guild.BuiltCount(Building.Table), "the click did not build a Table");
        Assert.AreEqual(500 - Guild.Cost(Building.Table), guild.Copper);
        Assert.AreEqual(12, guild.Capacity); // start population is 10 now: 10 + 2 per table
        // Since 2026-12-03 a table only makes room: they come one every HoursPerSummon game hours. Make both due now.
        Assert.AreEqual(10, guild.Adventurers.Count, "a table alone summons no one at once");
        guild.LastNpcArrivalHours = guild.ElapsedHours - Guild.HoursPerSummon;
        yield return null;
        Assert.AreEqual(11, guild.Adventurers.Count, "one arrives once the wait is over");
        guild.LastNpcArrivalHours = guild.ElapsedHours - Guild.HoursPerSummon;
        yield return null;
        Assert.AreEqual(12, guild.Adventurers.Count);
        Assert.IsNotNull(GameObject.Find(DisplayText.Of(Building.Table)), "no Table piece in the scene");

        yield return new WaitForSeconds(2.5f); // Territory checks once per second
        Assert.AreEqual(12, Npcs().Length);
        Assert.AreEqual(12, Territory.Inhabitants);
        Assert.AreEqual(plotsBefore, Territory.Plots.Count, "open-band plot count stays steady until the band fills");
        Debug.Log($"[QA] inhabitants 10 -> {Territory.Inhabitants}, open plots {Territory.Plots.Count}, boundary {Territory.BoundaryRadius:0.0} m");
    }
}

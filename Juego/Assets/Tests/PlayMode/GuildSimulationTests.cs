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
    const float TimeScale = 20f, SimulatedSeconds = 15 * 60f;
    const float MaxSecondsInOneState = 90f; // longest legit: Waiting = 12 s forming + 40 s for the Boss + walking

    [UnityTest, Timeout(600000)]
    public IEnumerator GuildRunsFifteenMinutesAndTheLoopKeepsMoving()
    {
        var problems = new List<string>();
        void Problem(string text) { if (problems.Count < 40) problems.Add($"t={Time.time:0}s {text}"); }

        var guild = Game.Guild;
        int startCopper = guild.Copper, minCopper = guild.Copper;
        var last = new Dictionary<AdventurerNpc, (State state, float since)>();
        var trips = new Dictionary<AdventurerNpc, int>();
        var longest = new Dictionary<State, float>();
        int turnedAway = 0, requests = 0, approvedByUs = 0;
        bool answered = false, eHeld = false;
        float nextSample = Time.time;
        // Rank may only change through an ascension logged in the same frame; level stays inside the rank.
        var rankSeen = guild.Adventurers.ToDictionary(a => a, a => a.Rank);
        var promoted = new Dictionary<string, Rank>();
        int logRead = 0;
        float firstCap = -1, firstAscensionRequest = -1, firstAscensionResolved = -1;

        PutBossAt(AtCounter);
        Time.timeScale = TimeScale;
        float start = Time.time, end = Time.time + SimulatedSeconds;
        while (Time.time < end)
        {
            yield return null;

            for (; logRead < Log.Count; logRead++)
            {
                string line = Log[logRead];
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
                if (!promoted.TryGetValue(a.Name, out var to) || to != a.Rank || a.Rank != before + 1)
                    Problem($"{a.Name} went from rank {before} to {a.Rank} without an ascension");
                promoted.Remove(a.Name);
                rankSeen[a] = a.Rank;
            }

            // The Boss: approves every party request at the counter, except the 2nd (rejected) and the 3rd (left to time out).
            if (eHeld)
            {
                KeysUp();
                eHeld = false;
                var at = Boss.transform.position;
                if (Game.PartyClosed) Problem($"key ignored: Boss at {at}, {Vector3.Distance(at, CounterCenter):0.00} m from the counter (reach 3)");
            }
            else if (Game.PartyClosed && !answered)
            {
                answered = true;
                requests++;
                if (requests != 3)
                {
                    PutBossAt(AtCounter);
                    KeyDown(requests == 2 ? Key.Q : Key.E);
                    eHeld = true;
                    if (requests != 2) approvedByUs++;
                }
            }
            if (!Game.PartyClosed) answered = false;

            if (guild.Copper < 0 || guild.Debt < 0) Problem($"money went negative: copper {guild.Copper}, debt {guild.Debt}");
            minCopper = Mathf.Min(minCopper, guild.Copper);

            var npcs = Npcs();
            int waiting = npcs.Count(n => n.Current == State.Waiting);
            if (waiting != Game.PartySize) Problem($"{waiting} NPCs Waiting but the party has {Game.PartySize}");

            foreach (var npc in npcs)
            {
                var p = npc.transform.position;
                // Visible NPCs stay in the hall or on the path out of the south door (gap |x| <= 1.5) to the square, up to z = -16.
                bool inHall = Mathf.Abs(p.x) <= 10 && Mathf.Abs(p.z) <= 10, onDoorPath = Mathf.Abs(p.x) <= 1.5f && p.z >= -16.01f && p.z <= -10;
                if (npc.GetComponent<Renderer>().enabled && (!(inHall || onDoorPath) || Mathf.Abs(p.y - 1) > 0.01f))
                    Problem($"{npc.name} out of the hall and the door path at {p}");
                if (!last.TryGetValue(npc, out var prev)) { last[npc] = (npc.Current, Time.time); continue; }
                if (prev.state == npc.Current) continue;

                float spent = Time.time - prev.since;
                longest[prev.state] = Mathf.Max(longest.TryGetValue(prev.state, out var l) ? l : 0, spent);
                if (prev.state == State.ToCounter && npc.Current == State.Returning) // the counter had nothing for them
                {
                    turnedAway++;
                    Debug.Log($"[QA] turned away: {npc.name} rank {npc.Data.Rank}, party {(Game.PartyClosed ? "closed" : Game.PartySize > 0 ? "forming" : "none")}, "
                        + "board: " + string.Join(", ", guild.Board.Select(m => $"{m.Rank}{(m.IsDungeon ? " dungeon" : " job")}")));
                }
                if (prev.state == State.OnMission || (prev.state == State.ToDoor && npc.Current == State.Returning))
                    trips[npc] = (trips.TryGetValue(npc, out var t) ? t : 0) + 1;
                last[npc] = (npc.Current, Time.time);
            }
            foreach (var pair in last)
                if (Time.time - pair.Value.since > MaxSecondsInOneState)
                    Problem($"{pair.Key.name} stuck in {pair.Value.state} for {Time.time - pair.Value.since:0}s");

            if (Time.time >= nextSample)
            {
                nextSample += 60;
                Debug.Log($"[QA] t={Time.time:0}s copper={guild.Copper} board={guild.Board.Count} storage={guild.Storage.Count} "
                    + "ranks=" + string.Join(",", guild.Adventurers.Select(a => $"{a.Rank}{a.Level}{(a.AscensionCooldown > 0 ? "w" : "")}"))
                    + " adventurerCopper=" + string.Join(",", guild.Adventurers.Select(a => a.Copper)));
            }
        }
        Time.timeScale = 1;

        int partyResolved = Log.Count(l => Regex.IsMatch(l, @"^Grupo de \d+ · "));
        int approved = Log.Count(l => l.StartsWith("Aprobado:"));
        var results = Log.Select(l => Regex.Match(l, @" · (Exito|Fracaso|Derrota)")).Where(m => m.Success)
            .GroupBy(m => m.Groups[1].Value).Select(g => $"{g.Key}={g.Count()}");
        Debug.Log($"[QA] summary: requests={requests} approved={approved} partyResolved={partyResolved} turnedAway={turnedAway} "
            + $"results: {string.Join(" ", results)} minCopper={minCopper} finalCopper={guild.Copper} "
            + $"longest: {string.Join(" ", longest.Select(p => $"{p.Key}={p.Value:0}s"))} "
            + $"disbanded: {string.Join(" | ", Log.Where(l => l.StartsWith("Grupo disuelto")))}");

        if (requests < 3) Problem($"only {requests} party requests reached the Boss");
        if (approved != approvedByUs) Problem($"the Boss pressed E {approvedByUs} times but {approved} parties were approved");
        int stillOut = Npcs().Where(n => n.Party != null).Select(n => n.Party).Distinct().Count();
        if (approved != partyResolved + stillOut) Problem($"{approved} parties approved but {partyResolved} resolved and {stillOut} still out");
        if (partyResolved < 1) Problem("no party dungeon was resolved");
        if (!Log.Any(l => l.Contains("rechazado por el Jefe"))) Problem("Q did not reject the 2nd party");
        if (!Log.Any(l => l.Contains("el Jefe no respondió"))) Problem("the unanswered 3rd party did not time out");
        foreach (var npc in Npcs())
            if (!trips.ContainsKey(npc)) Problem($"{npc.name} never went on a mission and came back");
        if (turnedAway > 0) Problem($"{turnedAway} counter visits found nothing to take (board had no job for an idle adventurer)");
        // Loot buy-backs turn the till into storage; what the merchant would pay for it (unappraised: half) is still the guild's.
        int netWorth = guild.Copper + guild.Storage.Sum(s => s.EstimatedValue * 5 / 10);
        Debug.Log($"[QA] net worth {netWorth} (till {guild.Copper}, {guild.Storage.Count} weapons in storage)");
        if (netWorth <= startCopper) Problem($"guild net worth did not grow: {startCopper} -> {netWorth} (till {guild.Copper})");
        int ascensionsTried = Log.Count(l => Regex.IsMatch(l, @"^Grupo de \d+ · Misión de ascenso"));
        int ascensionsWon = Log.Count(l => l.Contains("ascienden a rango"));
        Debug.Log($"[QA] levels: first F cap at {firstCap:0}s, first ascension request at {firstAscensionRequest:0}s, resolved at {firstAscensionResolved:0}s; "
            + $"ascensions {ascensionsWon}/{ascensionsTried}; highest rank {guild.Adventurers.Max(a => a.Rank)}; "
            + "requests: " + string.Join(" | ", Log.Where(l => l.Contains("pide permiso"))));
        if (!guild.Adventurers.Any(a => a.Level > 1)) Problem("nobody leveled up");
        if (firstAscensionRequest < 0) Problem("no ascension reached the Boss");
        if (!Log.Any(l => l.StartsWith("Aprobado:") && l.Contains("Misión de ascenso"))) Problem("no ascension was approved");
        if (ascensionsTried < 1) Problem("no ascension was resolved");
        if (!guild.Adventurers.Any(a => a.Copper > 0)) Problem("no adventurer earned money");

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

        // The display stand with a full storage: browse back from the first (wraps to the last), appraise, sell all.
        PutBossAt(new Vector3(-6, 1.1f, 4));
        int stored = guild.Storage.Count, copperBefore = guild.Copper;
        foreach (var key in new[] { Key.Z, Key.X, Key.Z, Key.T })
            yield return Press(key);
        for (int i = 0; i < stored; i++) yield return Press(Key.V);
        if (guild.Storage.Count != 0) Problem($"sold {stored} times with V but {guild.Storage.Count} weapons remain");
        if (stored > 0 && guild.Copper <= copperBefore) Problem("selling the storage did not pay");
        var display = new Vector3(-6, 1.6f, 6);
        int models = Object.FindObjectsByType<Transform>().Count(t => t.parent == null && (t.position - display).sqrMagnitude < 0.01f);
        if (models != 0) Problem($"{models} weapon models left on the empty display stand");
        Debug.Log($"[QA] display: sold {stored} weapons for {guild.Copper - copperBefore} copper");

        // The reports (L) and the wall of deeds (M) panels open and close; an error drawing them fails the test.
        foreach (var key in new[] { Key.L, Key.M, Key.M })
        {
            yield return Press(key);
            yield return null;
        }
        if (Game.Reports.Count == 0) Problem("the reports panel has nothing to show");

        CheckTerritory(problems);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    void CheckTerritory(List<string> problems)
    {
        int inhabitants = Npcs().Length;
        if (Territory.Inhabitants != inhabitants) problems.Add($"Territory counts {Territory.Inhabitants} inhabitants, scene has {inhabitants}");
        if (Territory.Plots.Count != Mathf.Min(2 * inhabitants, 200)) problems.Add($"{Territory.Plots.Count} plots for {inhabitants} inhabitants");
        if (!Mathf.Approximately(Territory.BoundaryRadius, ExpectedBoundary(Territory)))
            problems.Add($"boundary {Territory.BoundaryRadius} expected {ExpectedBoundary(Territory)}");

        foreach (var plot in Territory.Plots)
        {
            var c = plot.Center;
            if (Mathf.Abs(c.x) < 15 && Mathf.Abs(c.z) < 15) problems.Add($"plot {plot.Index} overlaps the guild hall at {c}");
            if (c.magnitude + 10f * 0.7072f > Territory.BoundaryRadius) problems.Add($"plot {plot.Index} sticks out of the boundary");
            // Ground under the plot must be flat at y = 0 (the marker floats 3 cm above it, without collider).
            if (!Physics.Raycast(c + Vector3.up * 100, Vector3.down, out var hit, 200) || Mathf.Abs(hit.point.y) > 0.05f)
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
        PutBossAt(new Vector3(-4, 1.1f, -6));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        for (int i = 0; i < 4; i++) yield return Scroll(-120); // past the four buildings to the first decoration, the chair
        string first = Fingerprint(GameObject.Find("Vista previa"));
        yield return Press(Key.F);
        Assert.AreNotEqual(first, Fingerprint(GameObject.Find("Vista previa")), "F should roll another variant");
        yield return Click();
        Assert.IsNotNull(GameObject.Find("Silla"), "the chair was not placed");
        Assert.AreEqual(500 - 10, guild.Copper);
        Assert.AreEqual(8, guild.Capacity, "a decoration has no rule effect");

        yield return Click(); // the same spot again
        Assert.AreEqual(490, guild.Copper, "a refused placement must not charge");
        Assert.IsTrue(Log.Any(l => l.StartsWith("No cabe ahí")), "the refusal is told in the log");
        yield return Press(Key.Digit1); // a table on top of the chair
        yield return Click();
        Assert.AreEqual(0, guild.BuiltCount(Building.Table), "a table was built over the chair");

        PutBossAt(new Vector3(0, 1.1f, -6)); // now looking at the summoning circle, which must stay free
        yield return null;
        yield return Click();
        Assert.AreEqual(0, guild.BuiltCount(Building.Table), "a table was built on the summoning circle");
        Assert.AreEqual(490, guild.Copper);
        yield return Press(Key.B);
        Assert.IsNull(GameObject.Find("Vista previa"), "the preview stays after leaving build mode");
        Assert.IsNull(GameObject.Find("Huella"), "the footprint marker stays after leaving build mode");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator BuildingATableSummonsTwoAndGrowsPlotsAndBoundary()
    {
        var guild = Game.Guild;
        int plotsBefore = Territory.Plots.Count;
        float boundaryBefore = Territory.BoundaryRadius;
        Assert.AreEqual(8, guild.Capacity);
        Assert.AreEqual(16, plotsBefore);

        // The Boss looks 45 degrees down at the floor, enters build mode (Table is the default), clicks and leaves.
        PutBossAt(new Vector3(-4, 1.1f, -6));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Click();
        yield return Press(Key.B);

        Assert.AreEqual(1, guild.BuiltCount(Building.Table), "the click did not build a Table");
        Assert.AreEqual(500 - Guild.Cost(Building.Table), guild.Copper);
        Assert.AreEqual(10, guild.Capacity);
        Assert.AreEqual(10, guild.Adventurers.Count);
        Assert.IsNotNull(GameObject.Find(DisplayText.Of(Building.Table)), "no Table piece in the scene");

        yield return new WaitForSeconds(2.5f); // Territory checks once per second
        Assert.AreEqual(10, Npcs().Length);
        Assert.AreEqual(10, Territory.Inhabitants);
        Assert.AreEqual(20, Territory.Plots.Count);
        Assert.Greater(Territory.BoundaryRadius, boundaryBefore);
        Assert.AreEqual(ExpectedBoundary(Territory), Territory.BoundaryRadius, 0.001f);
        Debug.Log($"[QA] boundary {boundaryBefore:0.0} m -> {Territory.BoundaryRadius:0.0} m, plots {plotsBefore} -> {Territory.Plots.Count}");
    }
}

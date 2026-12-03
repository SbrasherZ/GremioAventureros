using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

public class LongGameTests : GuildSceneFixture
{
    const float TimeScale = 20f;
    const int SimulationDays = 5;
    const int BusinessPlotsMarked = 4;
    const double StuckPositionSeconds = 120.0;
    const float StuckPositionThreshold = 0.2f;
    const double OldSaveRunSeconds = 60.0;

    static double GameSeconds(Guild guild) => (guild.Day - 1) * Guild.DaySeconds + guild.DayTime;

    sealed class CounterApprover
    {
        bool answered;
        bool eHeld, secondE;

        public void Reset()
        {
            answered = false;
            eHeld = false;
            secondE = false;
        }

        public void Step(GuildBootstrap game, Action<Key> keyDown, Action keysUp,
            Action<Vector3> putBossAt, Vector3 atCounter, Vector3 bossPos, Vector3 counterCenter,
            Action<string> reportProblem = null)
        {
            if (eHeld)
            {
                keysUp();
                eHeld = false;
                if (game.PartyNoteShown) secondE = true; // E opened the note (task 31); E again, next frame, approves
                else if (game.PartyClosed)
                    reportProblem?.Invoke($"key E ignored: Boss at {bossPos}, {Vector3.Distance(bossPos, counterCenter):0.00} m from the counter");
            }
            else if (secondE) { secondE = false; keyDown(Key.E); eHeld = true; }
            else if (game.PartyClosed && !answered)
            {
                answered = true;
                putBossAt(atCounter);
                keyDown(Key.E);
                eHeld = true;
            }
            if (!game.PartyClosed) answered = false;
        }
    }

    [UnityTest, Timeout(1500000)]
    public IEnumerator LongGameRunsSeveralDaysWithoutGettingStuck()
    {
        var problems = new List<string>();
        void Problem(string text) { if (problems.Count < 40) problems.Add($"t={Time.time:0}s {text}"); }

        var errorLogs = new List<string>();
        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
                errorLogs.Add($"{type}: {condition}");
        }

        Application.logMessageReceived += OnLog;
        try
        {
            var guild = Game.Guild;
            // As the Boss would with T: a few plots for business, so merchants can open shops (tasks 21 and 25).
            foreach (var p in Territory.Plots.Where(p => !p.Occupied).Reverse().Take(BusinessPlotsMarked)) guild.SetPlotUse(p.PlanId, true);
            Game.RefreshTown();
            // No reception bread since task 113, and this game has no receptionist, so the counter that sells wheat stays shut:
            // the cooks start with a stocked pantry, then bake and sell as the game does.
            foreach (var cook in guild.Adventurers.Where(a => a.MainJobLevel(MainJob.Cook) > 0)) cook.Wheat = 60 * NeedsTuning.WheatPerBread;
            double startGameSeconds = GameSeconds(guild);
            double targetGameSeconds = startGameSeconds + SimulationDays * Guild.DaySeconds;

            PutBossAt(AtCounter);
            var approver = new CounterApprover();

            var posTrack = new Dictionary<AdventurerNpc, (Vector3 anchor, double since)>();
            var stateTrack = new Dictionary<AdventurerNpc, (State state, double since)>();
            var reportedStuckPos = new HashSet<AdventurerNpc>();
            var reportedStuckState = new HashSet<AdventurerNpc>();

            int logRead = 0;
            bool sawBreadPurchase = false;
            bool sawPlotPurchase = false;
            bool midGameSaved = false;
            int deaths = 0;
            int loggedDays = 0;

            void ConsumeLog()
            {
                for (; logRead < Log.Count; logRead++)
                {
                    string line = Log[logRead];
                    if (line.Contains(" compró ") && (line.Contains(" pan a") || line.Contains(" panes a"))) sawBreadPurchase = true; // from a cook or a shop
                    if (line.Contains("compró la parcela")) sawPlotPurchase = true;
                    if (line.Contains(" murió en ")) deaths++;
                }
            }

            void LogDaySummary(int dayNumber)
            {
                int pop = guild.Adventurers.Count;
                double avgCopper = pop > 0 ? guild.Adventurers.Average(a => a.Copper) : 0;
                int maxCopper = pop > 0 ? guild.Adventurers.Max(a => a.Copper) : 0;
                int plotsOwned = guild.Homes.Count(h => h.Owner != null);
                string byStage = string.Join(", ", Enum.GetValues(typeof(HomeStage)).Cast<HomeStage>()
                    .Select(s => $"{s}={guild.Homes.Count(h => !h.IsShop && h.Stage == s)}"));
                int shops = guild.Homes.Count(h => h.IsShop);
                Debug.Log($"[QA] day {dayNumber}: pop={pop}/{guild.Capacity}, avgCopper={avgCopper:0}, maxCopper={maxCopper}, "
                    + $"plotsOwned={plotsOwned}, houses=[{byStage}], shops={shops}, deaths={deaths}, guildCopper={guild.Copper}");
            }

            Time.timeScale = TimeScale;

            while (GameSeconds(guild) < targetGameSeconds)
            {
                yield return null;
                ConsumeLog();

                while (loggedDays < guild.Day - 1 && loggedDays < SimulationDays)
                {
                    loggedDays++;
                    LogDaySummary(loggedDays);
                }

                // Mid-game save at the start of day 3, then reboot from the same Saves repository.
                if (!midGameSaved && guild.Day >= 3)
                {
                    midGameSaved = true;
                    KeysUp();
                    approver.Reset();
                    Time.timeScale = 0f;
                    yield return null;
                    ConsumeLog();

                    int savedDay = guild.Day;
                    var savedAdventurers = guild.Adventurers.Select(a => (a.Name, a.Copper)).ToList();
                    Game.Save();

                    yield return BootScene();
                    guild = Game.Guild;
                    logRead = 0;

                    if (guild.Day != savedDay)
                        Problem($"mid-game reboot changed day from {savedDay} to {guild.Day}");
                    if (guild.Adventurers.Count != savedAdventurers.Count)
                        Problem($"mid-game reboot changed adventurer count from {savedAdventurers.Count} to {guild.Adventurers.Count}");
                    else
                    {
                        for (int i = 0; i < savedAdventurers.Count; i++)
                        {
                            var expected = savedAdventurers[i];
                            var actual = guild.Adventurers[i];
                            if (actual.Name != expected.Name || actual.Copper != expected.Copper)
                                Problem($"mid-game reboot mismatch at index {i}: expected {expected.Name} ({expected.Copper}c), got {actual.Name} ({actual.Copper}c)");
                        }
                    }

                    posTrack.Clear();
                    stateTrack.Clear();
                    reportedStuckPos.Clear();
                    reportedStuckState.Clear();
                    PutBossAt(AtCounter);
                    Time.timeScale = TimeScale;
                    continue;
                }

                approver.Step(Game, KeyDown, KeysUp, PutBossAt, AtCounter, Boss.transform.position, CounterCenter, Problem);

                double gameNow = GameSeconds(guild);
                foreach (var npc in Npcs())
                {
                    var pos = npc.transform.position;
                    if (npc.Current is State.Home or State.OnMission or State.Waiting or State.AskingPlot)
                    {
                        posTrack[npc] = (pos, gameNow);
                        reportedStuckPos.Remove(npc);
                    }
                    else if (!posTrack.TryGetValue(npc, out var pt) || Vector3.Distance(pos, pt.anchor) > StuckPositionThreshold)
                    {
                        posTrack[npc] = (pos, gameNow);
                        reportedStuckPos.Remove(npc);
                    }
                    else if (gameNow - pt.since > StuckPositionSeconds && reportedStuckPos.Add(npc))
                    {
                        Problem($"stuck position: {npc.name} in {npc.Current} at {pos} for {gameNow - pt.since:0}s");
                    }

                    if (!stateTrack.TryGetValue(npc, out var st) || st.state != npc.Current)
                    {
                        stateTrack[npc] = (npc.Current, gameNow);
                        reportedStuckState.Remove(npc);
                    }
                    else if (gameNow - st.since > Guild.DaySeconds && reportedStuckState.Add(npc))
                    {
                        Problem($"stuck state: {npc.name} remained in {npc.Current} at {pos} for {gameNow - st.since:0}s");
                    }
                }
            }

            ConsumeLog();
            while (loggedDays < SimulationDays)
            {
                loggedDays++;
                LogDaySummary(loggedDays);
            }

            if (!midGameSaved)
                Problem("simulation did not reach day 3 for the mid-game save");
            if (errorLogs.Count > 0)
                Problem($"{errorLogs.Count} error/exception(s) logged: {string.Join(" | ", errorLogs.Take(3))}");
            // Since 2026-12-03 only tables and the guild's rank make room, so a guild that builds none stays at StartPopulation.
            if (guild.Adventurers.Count > guild.Capacity)
                Problem($"population {guild.Adventurers.Count} > capacity {guild.Capacity}");
            if (guild.Adventurers.Count < Math.Min(guild.Capacity, Guild.StartPopulation))
                Problem($"population {guild.Adventurers.Count} below the starting {Guild.StartPopulation}");
            if (!sawBreadPurchase)
                Problem("no log line with 'compró ... pan(es) a' (food purchase)");
            // Author, 2026-11-19: missions last hours or days (task 64) and the town grows slowly on purpose; plots and houses by
            // day 5 are reported, no longer required.
            string roster = string.Join(", ", guild.Adventurers.Select(a => $"{a.Name} ({a.Rank}, {a.Copper}c)"));
            Debug.Log($"[QA] plot bought by day {SimulationDays}: {sawPlotPurchase} (plot price {guild.PlotPrice}): {roster}");
            // Author, 2026-11-19: a slow town is wanted (the Boss keeps control, thinks about taxes and laws); a shop by day 5 is no
            // longer required, only reported.
            Debug.Log($"[QA] shops by day {SimulationDays}: {guild.Homes.Count(h => h.IsShop)} with {BusinessPlotsMarked} business plots marked");
            // Some house past its bare plot (needs 10 wood and 10 stone, task 20): reported only, as above.
            if (!guild.Homes.Any(h => !h.IsShop && (h.Stage > HomeStage.Plot || h.Building)))
                Debug.Log("[QA] no house got past its plot: " + string.Join(", ", guild.Homes.Select(h =>
                    $"{h.Owner?.Name ?? "en venta"} wood {guild.Owned(h.Owner, Guild.WoodId)} stone {guild.Owned(h.Owner, Guild.StoneId)} {h.Owner?.Copper}c")));
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
        }

        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator OldSavesLoadAndPlay()
    {
        var errorLogs = new List<string>();
        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
                errorLogs.Add($"{type}: {condition}");
        }

        Application.logMessageReceived += OnLog;
        try
        {
            var approver = new CounterApprover();
            PutBossAt(AtCounter);
            Time.timeScale = TimeScale;

            double shortStart = GameSeconds(Game.Guild);
            while (GameSeconds(Game.Guild) - shortStart < OldSaveRunSeconds)
            {
                yield return null;
                approver.Step(Game, KeyDown, KeysUp, PutBossAt, AtCounter, Boss.transform.position, CounterCenter);
            }

            KeysUp();
            approver.Reset();
            Time.timeScale = 0f;
            yield return null;

            Game.Save();
            string baseJson = Saves.Read();
            Assert.IsNotNull(baseJson, "expected current save JSON after short run");
            int expectedDay = Game.Guild.Day;
            int expectedAdventurers = Game.Guild.Adventurers.Count;
            Assert.Greater(expectedAdventurers, 0);

            foreach (int version in new[] { 8, 9, 10 })
            {
                errorLogs.Clear();
                string oldJson = BuildOldSaveJson(baseJson, version);
                Saves.SetAsideJson = null;
                Saves.Write(oldJson);

                yield return BootScene();
                Assert.IsNull(Saves.SetAsideJson, $"version {version} save was set aside as unreadable");
                Assert.AreEqual(expectedAdventurers, Game.Guild.Adventurers.Count, $"version {version}: adventurers did not load");
                Assert.AreEqual(expectedDay, Game.Guild.Day, $"version {version}: guild Day was not kept");

                PutBossAt(AtCounter);
                approver.Reset();
                Time.timeScale = TimeScale;

                double runStart = GameSeconds(Game.Guild);
                while (GameSeconds(Game.Guild) - runStart < OldSaveRunSeconds)
                {
                    yield return null;
                    approver.Step(Game, KeyDown, KeysUp, PutBossAt, AtCounter, Boss.transform.position, CounterCenter);
                }

                KeysUp();
                Time.timeScale = 0f;
                Assert.IsEmpty(errorLogs, $"version {version} logged error(s): {string.Join(" | ", errorLogs.Take(3))}");
                Debug.Log($"[QA] old save v{version}: loaded {Game.Guild.Adventurers.Count} adventurers on day {Game.Guild.Day}");
            }
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
        }
    }

    // Rewrites a current save JSON into an older version by setting root Version and dropping fields added later.
    static string BuildOldSaveJson(string currentJson, int targetVersion)
    {
        var drop = new HashSet<string>(StringComparer.Ordinal)
        {
            // Added in versions 11-15 (did not exist in 8, 9, or 10).
            "Hunger", "Thirst", "Bread", "Water", // v11 (AdventurerData)
            "Social",                           // v12 (AdventurerData)
            "DungeonDanger", "ForSale",         // v13 (SaveData, HomeData)
            "Gathers",                          // v14 (MissionData)
            "IsShop", "ShopStock",              // v15 (HomeData)
            "Chest", "ShopForSale",             // v21 (HomeData)
            "EmptyCanteens",                    // v60 (AdventurerData)
            "Wheat", "MainJobExperience", "PlayerMainJobExperience", // v61 (AdventurerData, SaveData)
        };
        if (targetVersion < 10)
            drop.Add("BusinessPlots");          // v10 (SaveData)

        var sb = new StringBuilder(currentJson.Length);
        int i = 0;

        void SkipWs()
        {
            while (i < currentJson.Length && char.IsWhiteSpace(currentJson[i])) i++;
        }

        string ReadString(bool emit, out string rawLiteral)
        {
            int start = i;
            i++; // opening quote
            while (i < currentJson.Length)
            {
                char c = currentJson[i++];
                if (c == '\\') { if (i < currentJson.Length) i++; }
                else if (c == '"') break;
            }
            rawLiteral = currentJson.Substring(start, i - start);
            if (emit) sb.Append(rawLiteral);
            return rawLiteral.Length >= 2 ? rawLiteral.Substring(1, rawLiteral.Length - 2) : "";
        }

        void ProcessValue(bool emit, bool isRoot = false)
        {
            SkipWs();
            if (i >= currentJson.Length) return;
            char ch = currentJson[i];
            if (ch == '{')
            {
                i++;
                if (emit) sb.Append('{');
                bool first = true;
                SkipWs();
                while (i < currentJson.Length && currentJson[i] != '}')
                {
                    string key = ReadString(false, out string rawKey);
                    SkipWs();
                    if (i < currentJson.Length && currentJson[i] == ':') i++;
                    bool keep = emit && !drop.Contains(key);
                    if (keep)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        sb.Append(rawKey).Append(':');
                        if (isRoot && key == "Version")
                        {
                            ProcessValue(false);
                            sb.Append(targetVersion);
                        }
                        else
                        {
                            ProcessValue(true);
                        }
                    }
                    else
                    {
                        ProcessValue(false);
                    }
                    SkipWs();
                    if (i < currentJson.Length && currentJson[i] == ',') i++;
                    SkipWs();
                }
                if (i < currentJson.Length && currentJson[i] == '}') i++;
                if (emit) sb.Append('}');
            }
            else if (ch == '[')
            {
                i++;
                if (emit) sb.Append('[');
                bool first = true;
                SkipWs();
                while (i < currentJson.Length && currentJson[i] != ']')
                {
                    if (emit)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                    }
                    ProcessValue(emit);
                    SkipWs();
                    if (i < currentJson.Length && currentJson[i] == ',') i++;
                    SkipWs();
                }
                if (i < currentJson.Length && currentJson[i] == ']') i++;
                if (emit) sb.Append(']');
            }
            else if (ch == '"')
            {
                ReadString(emit, out _);
            }
            else
            {
                int start = i;
                while (i < currentJson.Length && currentJson[i] != ',' && currentJson[i] != '}' && currentJson[i] != ']' && !char.IsWhiteSpace(currentJson[i]))
                    i++;
                if (emit) sb.Append(currentJson, start, i - start);
            }
        }

        ProcessValue(true, isRoot: true);
        return sb.ToString();
    }
}

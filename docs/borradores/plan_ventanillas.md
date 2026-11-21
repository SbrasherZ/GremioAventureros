# Plan de ventanillas del mostrador (agy Argon, 2026-11-21, revisado por el coordinador)

Pasos: 1) CounterRequest y trámite con demora para una recepcionista; 2) varias ventanillas; 3) ventanilla paralela del Jefe; 4) paciencia solo en fila. Cada paso deja el juego compilando y las pruebas en verde.

### Refactor Plan: Multi-Window Counter & Receptionist Shifts

#### (a) Data Structures & Field/Function Changes

**1. New Data Structures (`GuildBootstrap.cs` / `GuildBootstrap.Counter.cs`)**
Replace the singleton counter request fields (`partyClosed`, `partyEstimate`, `partyRisk`, `partyDuration`, `partyCounterWait`, `partyAwayWait`, `nextRequestBubble`, `reviewed`, `heldReason`, `plotAsker`, `askedPlotId`, `plotNoOtherLeft`, `plotRepicked`, `plotArrivedAt`, `nextPlotBubble`, `offeredPlotIds`) while keeping **recruitment/forming** fields (`party`, `partyMission`, `partyStage`, `partyTarget`, `partyRequiresFull`, `partySquareCenter`, etc. in `GuildBootstrap.Recruit.cs`) solely for the one forming dungeon party before it enters the counter queue:

```csharp
enum CounterRequestKind { Party, SoloJob, Plot }
enum CounterRequestState { Queued, Processing, HeldForBoss }

sealed class CounterRequest
{
    public CounterRequestKind Kind;
    public CounterRequestState State = CounterRequestState.Queued;
    public readonly List<AdventurerNpc> Party = new(); // Count==1 for SoloJob/Plot; Party[0] is leader/asker
    public Mission Mission;                            // null for Plot
    public int Estimate;
    public (double success, double fall, double death) Risk;
    public float Duration;
    public float QueueWait;       // accumulates ONLY while State == Queued
    public float PatienceCap;     // scaled to expected wait at enqueue time
    public float NextBubbleAt;
    public int WindowIndex = -1;  // -1 = unassigned/Boss, 0..MaxWindows-1 = receptionist slot
    public float ProcessTimer;    // counts up to ProcessTotal
    public float ProcessTotal;    // Guild.ProcessSeconds(shift.Tier)
    public int BubbleStep;        // tracks progress speech bubbles during processing
    public string HeldReason;     // non-null when State == HeldForBoss
    // Plot-specific:
    public int PlotId = -1;
    public bool PlotNoOtherLeft, PlotRepicked;
    public readonly HashSet<int> OfferedPlotIds = new();
}
```
- **Collections on `GuildBootstrap`**:
  - `readonly List<CounterRequest> counterRequests = new();` (ordered queue of `Queued`, `Processing`, and `HeldForBoss` requests; replaces `counterQueue` of raw NPCs once requests are formed).
  - `readonly List<AdventurerNpc> pendingArrivals = new();` (or keep `counterQueue` only for NPCs who arrived via `RequestMission` to start/join a *forming* dungeon while another dungeon party is still forming).
  - `CounterRequest bossRequest;` (the request currently open at the Boss's window/note, or first `HeldForBoss` / `Queued` request inspected).
  - `AdventurerFigure[] receptionists = new AdventurerFigure[4];` (up to `Guild.MaxWindows`, positioned along the counter `Counter.x - 1.5f + i * 0.9f`, synced to `guild.Receptionists[i].Seed`).
- **Backwards-compatible test properties** (`GuildBootstrap.cs:1320-1326`):
  - `PartyClosed` $\to$ `BossTargetRequest is { Kind: not CounterRequestKind.Plot }` (or any active non-plot request ready for Boss).
  - `PartySize` $\to$ `BossTargetRequest?.Party.Count ?? party.Count`.
  - `PartyMission` $\to$ `BossTargetRequest?.Mission ?? (party.Count > 0 ? partyMission : null)`.
  - `PlotAsker` $\to$ `counterRequests.FirstOrDefault(r => r.Kind == CounterRequestKind.Plot)?.Party[0]`.
  - `CounterQueueCount` $\to$ number of queued/active request leaders waiting at the counter outside the primary slot + `counterQueue.Count`.
  - `TryGetPartySlot(npc, out i, out c)` (`GuildBootstrap.Recruit.cs:46`) $\to$ checks `BossTargetRequest?.Party`, then any `counterRequests` party, then forming `party`.

**2. Function Changes**
- **`StartSoloRequest(npc, mission)` (`Recruit.cs:104`) & `CloseParty()` (`GuildBootstrap.cs:625`)**: Instead of mutating singleton `partyClosed`, build a `CounterRequest` (`Kind = Party` or `SoloJob`), appraise `Estimate`, `Risk`, `Duration` once, compute `PatienceCap = BasePatience + QueuedAhead * ExpectedServiceSeconds`, add to `counterRequests`, and clear forming `party` state (`ResetPartyState()`) when `Kind == Party` so another party can form while this leader waits at the counter.
- **`StartPlotRequest(npc, plotId)` (`Town.cs:427`)**: Enqueues a `CounterRequest { Kind = Plot, PlotId = plotId }` into `counterRequests` (no longer blocked by a party request; plot requests are Boss-only and skipped by receptionists, or held immediately for the Boss).
- **`TickReceptionist()` (`Day.cs:127`)**: Syncs `receptionists[0..guild.Receptionists.Count-1]` figures with `guild.Receptionists[i]` (`Seed`, visibility, position). For each active receptionist window `w`: if she has no `Processing` request, she claims the first `Queued` non-plot `CounterRequest`, sets `State = Processing`, `WindowIndex = w`, `ProcessTotal = (float)Guild.ProcessSeconds(shift.Tier)`, and triggers an initial speech bubble (`"A ver ese contrato..."`). Advances `ProcessTimer += Time.deltaTime`; emits mid-way speech bubbles over her head and draws a world-to-screen progress bar in `DrawBubbles()`; on `ProcessTimer >= ProcessTotal`, calls `Review(req, w)`. If a shift expires mid-process, the request reverts to `Queued` (`WindowIndex = -1`, `ProcessTimer = 0`).
- **`Review(CounterRequest req, int windowIndex)` (`Day.cs:196`)**: Runs `guild.Review(req.Party.ConvertAll(n => n.Data), req.Mission, req.Estimate)`. Note: receptionists now process in parallel even when `AtCounter` is true (unless the Boss already claimed `req`). If `verdict.Approve`, logs and calls `Approve(req, byBoss: false)`; otherwise sets `req.State = HeldForBoss`, `req.HeldReason = why`, `req.WindowIndex = -1` (frees the receptionist window to take the next queued request while `req` waits for the Boss!).
- **`ReceptionistRejects(CounterRequest req)` (`Day.cs:217`)**: Only if `HeldForBoss` has a timeout when the Boss is away, or removed/gated if held requests wait indefinitely (or `AwayPatience` after being held) — see Step 1 vs Step 3 below.
- **`Approve(CounterRequest req, bool byBoss)` (`GuildBootstrap.cs:595`)**: Authorizes `req.Mission`, calls `npc.Depart` on `req.Party`, removes `req` from `counterRequests`, and clears `bossRequest` if equal.
- **`DisbandParty(CounterRequest req, string reason, bool refused, bool rejected)` (`GuildBootstrap.cs:708`)**: Sends `req.Party` to `Rest()`, applies `PartyRefused` if `refused`, removes `req` from `counterRequests`.
- **`WaitForOneMore(CounterRequest req)` (`GuildBootstrap.cs:682`)**: Only valid when forming `party.Count == 0`. Removes `req` from `counterRequests`, copies `req.Party` and `req.Mission` back into forming `party` / `partyMission` at `PartyFormStage.Recruiting` with `partyTarget = req.Party.Count + 1`.
- **`Serve(Keyboard)` (`GuildBootstrap.cs:578`), `PartyNoteOpen(Keyboard)` (`671`), `PlotNoteOpen(Keyboard)` (`Town.cs:543`)**: Operate on `BossTargetRequest` (prioritizing `HeldForBoss`, then oldest `Queued`). `Q`/`E`/`R` act on that request.
- **`DrawPartyNote()` (`1476`), `DrawPlotNote()` (`Town.cs:607`), `DrawCounterBar()` (`Counter.cs:305`)**: `DrawCounterBar` shows the Boss's current window request (`bossRequest`, or auto-picks the first `HeldForBoss` / `Queued` request not being processed by a receptionist, with ability to cycle or take next queued request in parallel with receptionists), plus the active receptionist windows with their progress bars and held reasons in the queue column.

---

#### (b) 4 Incremental Implementation Steps

1. **Step 1 — `CounterRequest` extraction & single-receptionist processing delay (compiles, tests green)**
   - **Files**: [GuildBootstrap.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs) (`578-880`, `1320-1326`, `1476-1502`), [GuildBootstrap.Recruit.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Recruit.cs) (`46-145`), [GuildBootstrap.Day.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Day.cs) (`115-222`), [GuildBootstrap.Counter.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Counter.cs) (`262-470`), [GuildBootstrap.Town.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Town.cs) (`427-634`).
   - **Changes**: Introduce `CounterRequest` and `counterRequests` list. Move singleton closed-request fields into `CounterRequest`. Keep 1 receptionist figure (`guild.Receptionists[0]`). When a request closes and the Boss is not holding it in the note, the receptionist enters `Processing` for `Guild.ProcessSeconds(guild.Receptionists[0].Tier)` with a progress bar and speech bubbles over her head (`DrawBubbles` in `GuildBootstrap.cs:2052`), then calls `Review(req)`. While `State == Processing`, queue patience does not tick.
2. **Step 2 — Multi-window receptionists & non-blocking `HeldForBoss`**
   - **Files**: [GuildHall.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildHall.cs) (`158-161`, `272`), [GuildBootstrap.Day.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Day.cs) (`118-222`), [GuildBootstrap.BossMenu.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.BossMenu.cs) (`385-400`).
   - **Changes**: Replace single `receptionist` figure with up to `Guild.MaxWindows` (4) figures spawned/shown from `guild.Receptionists[i].Seed` and `Tier`, spaced along `GuildHall.ReceptionistSpot(i)`. Each window independently pulls the next `Queued` request and processes it for `ProcessSeconds(shift.Tier)`. When `Review(req)` holds a request for the Boss (`State = HeldForBoss`), `req.WindowIndex` resets to `-1` so the receptionist immediately takes the next queued request. Update `WaitingSpot(i)` so leaders stand at their assigned window or queue line.
3. **Step 3 — Boss parallel window in Counter Mode**
   - **Files**: [GuildBootstrap.Counter.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Counter.cs) (`247-470`), [GuildBootstrap.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs) (`578-680`, `767-804`).
   - **Changes**: Remove the `if (!AtCounter)` gate on receptionists so receptionists keep processing their windows while the Boss is at the counter or in Counter Mode. Give the Boss his own window slot: in Counter Mode (`CounterModeOpen`, `DrawCounterBar`), the Boss automatically claims the next `HeldForBoss` or `Queued` (unclaimed) request (or clicks one in the queue column) and can `Approve(req, true)` (`E`), `WaitForOneMore(req)` (`R`), or `DisbandParty` / `CancelPlotRequest` (`Q`) instantly in parallel.
4. **Step 4 — Queue-only scaled patience & simulation test adjustments**
   - **Files**: [GuildBootstrap.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs) (`625-653`, `783-803`), [GuildSimulationTests.cs](file:///E:/GremioAventureros/Juego/Assets/Tests/PlayMode/GuildSimulationTests.cs), [TownPlayTests.cs](file:///E:/GremioAventureros/Juego/Assets/Tests/PlayMode/TownPlayTests.cs).
   - **Changes**: `req.QueueWait` ticks *only* while `req.State == CounterRequestState.Queued` (paused during `Processing`; `HeldForBoss` waits for the Boss, or uses `AwayPatience` when the Boss is away and policy is `BossOnly`). Scale `req.PatienceCap` by `(1 + queuedAhead) * expectedWindowSeconds` so a long queue with a 30 s receptionist doesn't cause false grudge walkouts.

---

#### (c) Affected Tests & How They Change

- **EditMode (`DayTests.cs:185-245`, `ReceptionistTests.cs:1-205`, `ReceptionTests.cs`)**: Untouched (`Core` already has `Receptionists`, `ProcessSeconds`, `Review`).
- **`GuildSimulationTests.cs`**:
  - **Line 16 (`MaxSecondsInOneState = 220f`)**: With a 30 s processing time + queue wait, an NPC in `State.Waiting` can legitimately wait >220 s if several requests queue up, unless patience or `MaxSecondsInOneState` accounts for queue depth.
  - **Line 109 (`if (Vector3.Distance(Boss.transform.position, CounterCenter) < 3 && verb != "rechaza") Problem(...)`)**: In Step 3, receptionists work *in parallel* with the Boss at the counter. This assertion must be removed or restricted to requests claimed by the Boss.
  - **Lines 173, 180 (`!guild.ReceptionistHired ... keys.Enqueue(Key.J)`)**: Since `J` (`ToggleReceptionist` in `Day.cs:153`) dismisses when any receptionist is hired and hires tier 0 when none is hired, `J` still works for 1 receptionist, but phase 1 (`BossOnly` rejection) takes `30 s + AwayPatience` (210 s) instead of `180 s`.
  - **Line 215 (`waiting != Game.PartySize + Game.CounterQueueCount`)**: Update `Game.PartySize` + `Game.CounterQueueCount` (or a new `Game.TotalWaitingAtCounter`) so it sums all members of forming `party` + all `counterRequests` parties + `counterQueue`, keeping this invariant green.
  - **Line 430 (`GameObject.Find("Recepcionista")`)**: Keep the first window's GameObject named `"Recepcionista"` (and `"Recepcionista 2"`, etc. for `i > 0`) so line 430 finds it without breaking.
- **`ViewerChatTests.cs` (`39`, `220-250`, `270-292`, `319-354`) & `LongGameTests.cs` (`44-57`)**: All use `Game.PartyClosed`, `Game.PartySize`, `Game.PartyMission`, `Game.PartyNoteShown`, `Game.TryGetPartySlot`. Routing these properties to `BossTargetRequest` (falling back to forming `party`) keeps every test passing without test edits.
- **`TownPlayTests.cs` (`219-263`, `301-312`)**:
  - Lines `219-263` check `Game.PlotAsker` and `Game.PlotNoteShown`; routing `PlotAsker` to the active `CounterRequestKind.Plot` keeps them green.
  - Line `301` (`TheBossOpensADisplayCase...`) hires one tier-0 receptionist (30 s per request) with ` timeout = 900` game seconds; at ~30 s per solo job, ~20 missions still complete within 900 s.

---

#### (d) Riskiest Points

1. **`GuildSimulationTests.cs:109` & `215` invariants**: Line 109 explicitly fails if a receptionist logs `aprueba` or `guarda` while the Boss is within 3 m of the counter (`she decided with the Boss at the counter`). Enabling parallel receptionist processing while the Boss is at the counter (Target 2) **will fail this check** unless line 109 is updated in Step 3. Line 215 requires `Game.PartySize + Game.CounterQueueCount` to equal total `State.Waiting` NPCs every frame.
2. **Forming party vs. queued parties (`WaitForOneMore` & `TryGetPartySlot`)**: While a closed party waits in `counterRequests`, a second dungeon party may start forming in `party`. If the Boss presses `R` (`WaitForOneMore`) on a held party while another party is already `Recruiting` on the square (`AdventurerNpc.SetActivePartySquareCenter`), their square rings and `party` fields would collide. **Mitigation**: disable `CanWaitForOneMore(req)` whenever `party.Count > 0` (another party is currently recruiting).
3. **Shift expiration or dismissal mid-processing**: When `guild.Advance` calls `ExpireReceptionists()` (`Guild.Day.cs:105,119`) or the Boss presses `J`, `guild.Receptionists` shrinks. `TickReceptionist` must detect when a window's shift disappears or changes `Seed` and return its in-flight `Processing` request to `Queued` (`WindowIndex = -1`, `ProcessTimer = 0`) so the request is never orphaned.
4. **Throughput in `GuildSimulationTests` / `LongGameTests` with 30 s processing**: With 10–25 NPCs and every solo job going through the counter, a single 30 s receptionist processes at most 2 requests/min (48/day). If the Boss is away for long stretches with 1 receptionist, the queue can grow to 6–10 NPCs; scaling `PatienceCap` to queue depth and pausing patience during `Processing` is essential to prevent mass `LeaveGuild` grudges.

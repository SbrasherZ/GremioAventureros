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
    const float Speed = 5f, Sensitivity = 0.1f, CounterReach = 3f, BuildReach = 8f, CameraFarClip = 2500f;
    static readonly Vector3 Circle = GuildHall.Circle;
    static readonly string[] Names = { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "Ren" };

    const int StartingCopper = 500;
    Guild guild;
    // Where the game is saved; null means the player's file. The PlayMode tests put their own before booting.
    public static ISaveRepository Repository;
    bool confirmingNewGame;
    // The guild's random source. Null (players): unseeded, as always. The PlayMode tests set a seed before booting so runs repeat.
    public static int? Seed;
    readonly System.Random rng = Seed is int seed ? new System.Random(seed) : new System.Random();
    readonly List<string> log = new List<string>();
    const int LogLines = 12;

    // Traits, report templates and hall chatter, from Assets/Resources/Narrativa.json (writers edit it). Without it the game
    // still runs: plain result lines and no traits.
    NarrativeData narrative = NarrativeData.Empty;
    Narrator narrator = new Narrator(NarrativeData.Empty);
    readonly List<string> reports = new List<string>(); // the last narrated reports, for the L panel
    const int ReportHistory = 12;
    bool showReports, showWall;
    string banner; // promotion of the guild, shown for a few seconds
    float bannerUntil;
    CharacterController player;
    Transform cam;
    float pitch;

    // Party for a dungeon, one at a time: it forms next to the counter, closes at 4 or after FormingTime,
    // and waits for the Boss up to ApprovalTime; then it disbands so nobody is left waiting forever.
    const float FormingTime = 12f, ApprovalTime = 40f;
    readonly List<AdventurerNpc> party = new List<AdventurerNpc>();
    Mission partyMission;
    bool partyClosed;
    float partySince; // Time.time when the first one joined; reset on closing for the Boss's wait
    int partyEstimate; // difficulty estimated by the receptionist, only once on closing

    static readonly Vector3 Display = GuildHall.Display;
    Weapon shown; // the one selected from storage; null if it is empty
    GameObject shownModel;
    int selection;

    void Show(Weapon next)
    {
        if (shownModel) Destroy(shownModel);
        shown = next;
        if (shown == null) return;
        shownModel = WeaponModel.Create(shown);
        shownModel.transform.position = Display + Vector3.up * 1.6f;
    }

    bool AtDisplay => Vector3.Distance(player.transform.position, Display) < 4f;

    // The display stand is the guild's storage: Z/X select, T appraises, V sells to the merchant.
    void UseDisplay(Keyboard keyboard)
    {
        var storage = guild.Storage;
        int total = storage.Count;
        if (AtDisplay && total > 0)
        {
            if (keyboard.zKey.wasPressedThisFrame) selection += total - 1;
            if (keyboard.xKey.wasPressedThisFrame) selection++;
            selection %= total;
            var s = storage[selection];
            if (keyboard.tKey.wasPressedThisFrame)
            {
                Log(guild.Appraise(s, rng) ? $"Tasado: {DisplayText.WeaponName(s)} ≈{Currency.Format(s.AppraisedValue.Value)}"
                    : s.AppraisedValue != null ? $"{DisplayText.WeaponName(s)}: ya estaba tasado"
                    : $"Falta dinero para tasar ({Currency.Format(Guild.AppraisalCost)})");
                Save();
            }
            else if (keyboard.vKey.wasPressedThisFrame)
            {
                Log($"El mercader pagó {Currency.Format(guild.Sell(s))} por {DisplayText.WeaponName(s)}");
                Save();
            }
        }
        selection = Mathf.Clamp(selection, 0, Mathf.Max(0, storage.Count - 1));
        var current = storage.Count > 0 ? storage[selection] : null;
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
        if (Camera.main) Destroy(Camera.main.gameObject);

        var body = new GameObject("Jefe");
        body.transform.position = new Vector3(0, 1.1f, 0);
        player = body.AddComponent<CharacterController>();
        cam = new GameObject("Camara", typeof(Camera), typeof(AudioListener)).transform;
        cam.SetParent(body.transform, false);
        cam.localPosition = new Vector3(0, 0.7f, 0);
        cam.GetComponent<Camera>().farClipPlane = CameraFarClip;
        Cursor.lockState = CursorLockMode.Locked;

        // Loaded before summoning, so the capacity check counts the adventurers who came back.
        Repository ??= new FileSaveRepository(Path.Combine(Application.persistentDataPath, "save.json"));
        ChatSource ??= new SimulatedChat();
        narrative = LoadNarrative();
        narrator = new Narrator(narrative);
        guild = SaveFormat.Load(Repository, Debug.LogWarning, out var save);
        if (guild == null) guild = new Guild { Copper = StartingCopper, Seed = rng.Next() };
        else Log("Partida cargada");
        guild.Story = narrative;
        guild.EnsureTraits(); // older saves: from each one's user id or name
        BuildHall(save?.HallSeed ?? rng.Next());
        ghostSeed = rng.Next();
        foreach (var p in save?.Placements ?? new List<PlacementData>())
        {
            int entry = p.Piece == null ? System.Array.FindIndex(Catalog, c => c.building == p.Type)
                : System.Array.FindIndex(Catalog, c => c.building == null && c.model.ToString() == p.Piece);
            if (entry < 0) { Debug.LogWarning($"Unknown piece in the save, left out: {p.Piece}"); continue; }
            Place(entry, new Vector3(p.X, p.Y, p.Z), Quaternion.Euler(0, p.Yaw, 0), p.Seed);
        }
        foreach (var a in guild.Adventurers) Spawn(a); // everyone starts idle in the hall
        SummonUpToCapacity();
        CreateReceptionist();
        bool returningFromOuting = Outing.PendingReturn != null;
        if (returningFromOuting)
        {
            // Spawn just inside the gate on the guild side, facing north (+z) toward the guild.
            player.enabled = false;
            player.transform.SetPositionAndRotation(new Vector3(0f, 1.1f, GateDoorwayCentre.z + GateReturnOffsetZ), Quaternion.identity);
            player.enabled = true;
            ApplyOutingReturn();
        }
        else AdvanceDay(0); // a new guild (or a save from before days) starts its first day now: the Crown posts the morning's contracts
        RefreshTown();
        prevPlayerPos = player.transform.position;
    }

    static NarrativeData LoadNarrative()
    {
        var asset = Resources.Load<TextAsset>("Narrativa");
        if (asset == null) { Debug.LogWarning("Narrative data missing (Resources/Narrativa.json): plain mission reports and no traits"); return NarrativeData.Empty; }
        try { return NarrativeData.Parse(asset.text); }
        catch (System.Exception e) { Debug.LogWarning($"Narrative data unreadable, plain mission reports and no traits: {e.Message}"); return NarrativeData.Empty; }
    }

    // Lore: every new adventurer arrives from another world through the summoning circle.
    void SummonUpToCapacity()
    {
        SummonPending(); // viewers waiting in the queue get the new places first
        while (guild.Adventurers.Count < guild.Capacity)
        {
            int n = guild.Adventurers.Count;
            string name = n < Names.Length ? Names[n] : $"Invocado {n + 1}";
            var adventurer = new Adventurer(name) { Class = DuelRules.SkilledClasses[rng.Next(DuelRules.SkilledClasses.Length)], Traits = guild.RollTraits(rng.Next()) };
            guild.Adventurers.Add(adventurer);
            Say(Spawn(adventurer), "arrival", 0.5);
            Log($"{name} fue invocado desde otro mundo{TraitList(adventurer, " ({0})")}");
        }
    }

    // "Cobarde, Glotón" in the given format, or nothing for someone without traits.
    string TraitList(Adventurer a, string format = "{0}")
    {
        string names = string.Join(", ", guild.TraitsOf(a).Select(t => t.Name));
        return names == "" ? "" : string.Format(format, names);
    }

    // The NPC's root stays 1 m over the floor, where the old capsule's centre was; its figure hangs from it (AdventurerFigure).
    // Moved by transform and with no collider anywhere: a collider would make the Boss's CharacterController get shoved.
    AdventurerNpc Spawn(Adventurer adventurer)
    {
        var npc = new GameObject(adventurer.Name);
        Vector2 spot = Random.insideUnitCircle * 4f;
        npc.transform.position = Circle + new Vector3(spot.x, 1, spot.y);
        var routine = npc.AddComponent<AdventurerNpc>();
        routine.Init(this, adventurer);
        return routine;
    }

    // Called at safe moments: after a mission resolves, building, appraising, selling, the Crown's loan or sale, and on quit.
    public void Save()
    {
        if (guild == null) return; // quit before Start: nothing loaded, nothing to overwrite
        var inFlight = new List<Mission>();
        foreach (var npc in FindObjectsByType<AdventurerNpc>())
            if (npc.Mission != null) inFlight.Add(npc.Mission); // cleared on return, so only missions still out
        var data = SaveFormat.Capture(guild, inFlight);
        data.HallSeed = hallSeed;
        data.Placements = placed.ConvertAll(p =>
        {
            var c = Catalog[p.entry];
            var t = p.piece.transform;
            return new PlacementData { Type = c.building ?? default, Piece = c.building == null ? c.model.ToString() : null, Seed = p.seed,
                X = t.position.x, Y = t.position.y, Z = t.position.z, Yaw = t.eulerAngles.y };
        });
        try { Repository.Write(SaveFormat.Write(data)); }
        catch (System.Exception e) { Debug.LogWarning($"Could not save the game: {e.Message}"); }
    }

    void OnApplicationQuit() => Save();

    // Starts over in place: the scene stays; the guild, its NPCs and its buildings go, and the hall is built anew in another style.
    void NewGame()
    {
        foreach (var npc in FindObjectsByType<AdventurerNpc>())
        {
            npc.gameObject.SetActive(false); // no more Updates this frame
            Destroy(npc.gameObject);
        }
        foreach (var p in placed) Destroy(p.piece);
        placed.Clear();
        ClearTown();
        BuildHall(rng.Next());
        if (building) Select(selected); // the preview takes the new style
        party.Clear();
        partyClosed = false;
        ForgetReview();
        showOuting = false;
        outingMission = null;
        outingPicked.Clear();
        PreparedOuting = null;
        RequestedSceneForTest = null;
        ResetGateState();
        ResetReturnSummaryState();
        Outing.Current = null;
        Outing.PendingReturn = null;
        outingPartyIndices = null;
        pendingSummons.Clear();
        log.Clear();
        reports.Clear();
        bubbles.Clear();
        banner = null;
        selection = 0;
        guild = new Guild { Copper = StartingCopper, Story = narrative, Seed = rng.Next() };
        Log("Partida nueva");
        SummonUpToCapacity();
        receptionist.Show(guild.ReceptionistHired);
        AdvanceDay(0);
        RefreshTown();
        Save();
    }

    bool AtCounter => Vector3.Distance(player.transform.position, GuildHall.Counter) < CounterReach;

    void Update()
    {
        AdvanceDay(Time.deltaTime);
        UpdateParty();
        UpdateChat();
        TickReceptionist();
        UpdateLight();
        RefreshBoards();
        UpdateTown();
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;
        if (ChatPanelOpen(keyboard)) { prevPlayerPos = player.transform.position; return; } // typing in the simulated chat: no walking, looking or game keys
        if (ReturnSummaryPanelOpen(keyboard)) { prevPlayerPos = player.transform.position; return; }
        if (MapPanelOpen(keyboard)) { prevPlayerPos = player.transform.position; return; }
        if (OutingPanelOpen(keyboard)) { prevPlayerPos = player.transform.position; return; }
        ReceptionKeys(keyboard);
        if (keyboard.kKey.wasPressedThisFrame) // to the combat arena; the guild is saved and boots again from it on the way back
        {
            Save();
            SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot);
            return;
        }

        Vector2 turn = mouse.delta.ReadValue() * Sensitivity;
        pitch = Mathf.Clamp(pitch - turn.y, -80, 80);
        cam.localEulerAngles = new Vector3(pitch, 0, 0);
        player.transform.Rotate(0, turn.x, 0);

        float x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
        float z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
        player.SimpleMove(player.transform.TransformDirection(new Vector3(x, 0, z).normalized) * Speed);
        UpdateGate(keyboard);
        prevPlayerPos = player.transform.position;

        // N twice starts over; any other key in between cancels.
        if (keyboard.nKey.wasPressedThisFrame)
        {
            if (confirmingNewGame) NewGame();
            confirmingNewGame = !confirmingNewGame;
        }
        else if (confirmingNewGame && keyboard.anyKey.wasPressedThisFrame) confirmingNewGame = false;

        UseDisplay(keyboard);
        if (keyboard.lKey.wasPressedThisFrame) { showReports = !showReports; showWall = showTown = false; }
        if (keyboard.mKey.wasPressedThisFrame) { showWall = !showWall; showReports = showTown = false; }
        TownKeys(keyboard);
        if (keyboard.bKey.wasPressedThisFrame) SetBuildMode(!building);
        if (building) Build(keyboard, mouse);
        if (AtCounter) Serve(keyboard); // also in build mode: its keys (1-4, R, click, B) do not overlap E/Q/P/C
    }

    void Serve(Keyboard keyboard)
    {
        // The stock, at today's prices (the I panel shows them), except what is kept for the display cases.
        if (keyboard.cKey.wasPressedThisFrame && guild.SaleValue > 0)
        {
            int debtBefore = guild.Debt, units = guild.StockUnits;
            int collected = guild.SellResources();
            Log($"La Corona compró {units - guild.StockUnits} recursos y pagó {Currency.Format(collected)}" + Withholding(debtBefore));
            Save();
        }
        else if (keyboard.pKey.wasPressedThisFrame)
        {
            if (guild.TakeLoan()) { Log($"La Corona prestó {Currency.Format(guild.Loan)}; se deben {Currency.Format(guild.Debt)}"); Save(); }
            else Log($"La Corona no presta otra vez hasta saldar la deuda ({Currency.Format(guild.Debt)})");
        }

        if (!partyClosed) return;
        if (keyboard.eKey.wasPressedThisFrame) Approve(true);
        else if (keyboard.qKey.wasPressedThisFrame) DisbandParty("rechazado por el Jefe", refused: true, rejected: true);
    }

    // By the Boss (E at the counter) or by the receptionist (her line is logged before).
    void Approve(bool byBoss)
    {
        guild.Authorize(party[0].Data, partyMission); // all passed CanAccept when joining; this takes it off the board
        var departing = new List<AdventurerNpc>(party);
        float duration = Random.Range(6f, 14f);
        foreach (var npc in departing)
        {
            npc.Depart(partyMission, duration, departing);
            TellViewer(npc.Data, $"{(byBoss ? "el Jefe" : "la recepcionista")} aprobó el grupo: salen a «{partyMission.Name}»");
        }
        if (byBoss) Log($"Aprobado: grupo de {departing.Count} a {partyMission.Name}");
        party.Clear();
        partyClosed = false;
        ForgetReview();
    }

    static Vector3 WaitingSpot(int i) => new Vector3(4f + 1.3f * i, 1, 5.5f); // beside the counter, in a row

    // An NPC that picked a dungeon joins the forming party (or starts it) and waits next to the counter.
    void JoinParty(AdventurerNpc npc, Mission mission)
    {
        if (party.Count == 0)
        {
            partyMission = mission;
            partySince = Time.time;
            Log($"{npc.Data.Name} arma un grupo para {mission.Name}");
        }
        party.Add(npc);
        npc.Wait(WaitingSpot(party.Count - 1));
        TellViewer(npc.Data, $"se une al grupo para «{mission.Name}» ({party.Count}/{Mission.MaxParty}); al cerrarse, el Jefe decide");
        if (party.Count == Mission.MaxParty) CloseParty();
    }

    void CloseParty()
    {
        partyClosed = true;
        partySince = Time.time;
        partyEstimate = guild.EstimateDifficulty(partyMission, guild.Precision, rng);
        ForgetReview();
        Log($"Grupo de {party.Count} pide permiso para {partyMission.Name}");
    }

    // refused: the Boss turned the request down or let it expire, which the Crown notes (reputation). rejected: turned down with Q,
    // which some traits take badly (they sulk: a longer rest before the counter again).
    void DisbandParty(string reason, bool refused = false, bool rejected = false)
    {
        bool spoke = false;
        foreach (var npc in party)
        {
            npc.Rest();
            if (rejected)
            {
                npc.RestBoost = (float)guild.RejectedRestFactor(npc.Data);
                spoke |= !spoke && Say(npc, "rejected");
            }
            TellViewer(npc.Data, $"el grupo se disolvió: {reason}");
        }
        party.Clear();
        partyClosed = false;
        ForgetReview();
        if (refused) guild.PartyRefused();
        Log($"Grupo disuelto: {reason}" + (refused ? $" (la Corona lo anota: {Guild.RefusedPartyReputation} de reputación)" : ""));
    }

    void UpdateParty()
    {
        if (party.Count == 0) return;
        if (!guild.Board.Contains(partyMission)) DisbandParty("la mazmorra ya no está en el tablón");
        else if (!guild.Available(partyMission)) DisbandParty("la mazmorra nocturna cerró al amanecer");
        else if (!partyClosed && Time.time - partySince > FormingTime)
        {
            if (party.Count >= partyMission.MinParty) CloseParty();
            else DisbandParty("no llegó nadie más para el ascenso");
        }
        else if (partyClosed)
        {
            // With the Boss away from the counter, the receptionist looks at it once (and again if her policy changes).
            if (!reviewed && guild.ReceptionistHired && !AtCounter) Review();
            if (!partyClosed) return; // she approved it
            if (Time.time - partySince <= ApprovalTime) return;
            if (heldReason != null) ReceptionistRejects();
            else DisbandParty("el Jefe no respondió", refused: true);
        }
    }

    // An NPC reached the counter. Jobs they take on their own; a dungeon adds them to the party, which goes through the Boss.
    // A viewer's adventurer does what its viewer asked: a job of its own rank (!mision) or a party (!grupo).
    public void RequestMission(AdventurerNpc npc)
    {
        var a = npc.Data;
        var order = npc.Pending;
        npc.Pending = AdventurerNpc.Order.None;
        if (order != AdventurerNpc.Order.Mission && a.CanAscend && TryAscension(npc)) return;
        // Takeable right now: a dungeon only if it starts a party or joins the one still forming for it; a night contract only at
        // night (by day it waits on the board, and never leaves anyone without work). Ascensions only via TryAscension.
        bool Takeable(Mission m) => !m.IsAscension && m != PreparedOuting?.Mission && guild.CanAccept(a, m) && guild.Available(m) && (!m.IsDungeon || party.Count == 0 || (!partyClosed && m == partyMission))
            && order switch { AdventurerNpc.Order.Mission => !m.IsDungeon && m.Rank == a.Rank, AdventurerNpc.Order.Party => m.IsDungeon, _ => true };
        // Dungeons come only from the Crown's daily contracts; jobs never run out: with nothing they can take, the guild finds
        // them a job of their own rank (not a contract: it never expires).
        if (!guild.Board.Exists(Takeable) && order != AdventurerNpc.Order.Party) guild.Board.Add(guild.Job(a.Rank, ContractName(a.Rank, false)));

        // Never empty, except a viewer's party order when no dungeon fits or another party is under way.
        var options = guild.Board.FindAll(Takeable);
        if (options.Count == 0)
        {
            TellViewer(a, party.Count > 0 ? (partyClosed ? "hay un grupo esperando al Jefe; prueba !grupo en un rato" : $"el grupo que se forma es para «{partyMission.Name}», fuera de tu alcance")
                : guild.Board.Exists(m => m.IsDungeon && !m.IsAscension && !guild.Available(m) && guild.CanAccept(a, m)) ? $"las mazmorras nocturnas del tablón abren a las {Guild.PhaseHours[(int)DayPhase.Night]}:00; prueba !mision"
                : guild.Board.Exists(m => m.IsDungeon && !m.IsAscension) ? $"ninguna mazmorra del tablón es para tu rango (la Corona le da hasta rango {guild.MaxDungeonRank} a este gremio)"
                : "hoy no quedan mazmorras de la Corona en el tablón; mañana llegan más (prueba !mision)");
            npc.Rest();
            return;
        }
        // Traits may prefer some of them (never all away: the choice is always among what was takeable).
        var mission = guild.Choose(a, options, rng, out var preferred);
        if (preferred != null) Say(npc, "board", 0.5);
        if (mission.IsDungeon) { JoinParty(npc, mission); return; }
        guild.Authorize(a, mission); // options already filtered by CanAccept
        npc.Depart(mission, Random.Range(6f, 14f));
        TellViewer(a, $"sale a «{mission.Name}»");
    }

    // Someone ready to ascend joins the ascension forming for their rank, or the guild opens one if a partner is free
    // (resting or already heading to the counter) and calls the resting ones over. Otherwise they keep doing normal missions.
    bool TryAscension(AdventurerNpc npc)
    {
        var a = npc.Data;
        if (party.Count > 0)
        {
            if (partyClosed || !partyMission.IsAscension || partyMission.Rank != a.Rank) return false;
            JoinParty(npc, partyMission);
            return true;
        }
        // A viewer's adventurer is never called over: it counts only if its viewer already sent it to the counter for a party.
        var partners = System.Array.FindAll(FindObjectsByType<AdventurerNpc>(), n => n != npc && n.Data.CanAscend && n.Data.Rank == a.Rank
            && (n.IsViewer ? n.Current == AdventurerNpc.State.ToCounter && n.Pending == AdventurerNpc.Order.Party
                : n.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.ToCounter));
        if (partners.Length == 0) return false;

        var mission = guild.Board.Find(m => m.IsAscension && m.Rank == a.Rank); // one left over from a disbanded party or a save
        if (mission == null)
        {
            // Priced like a dungeon of its difficulty; not posted by the Crown, the guild asks for the contract.
            mission = new Mission($"Misión de ascenso de rango {a.Rank}", a.Rank, true,
                (int)(400 * ((int)a.Rank + 1) * Guild.AscensionDifficulty * guild.RewardMultiplier), Guild.AscensionDifficulty) { IsAscension = true };
            guild.Board.Add(mission);
        }
        JoinParty(npc, mission);
        foreach (var partner in partners)
            if (partner.Current == AdventurerNpc.State.Idle) partner.GoToCounter();
        return true;
    }

    public void ReturnFromMission(AdventurerNpc npc)
    {
        if (npc.Party != null) ReturnParty(npc);
        else ReturnAlone(npc);
        Save();
    }

    void ReturnAlone(AdventurerNpc npc)
    {
        var a = npc.Data;
        var m = npc.Mission;
        npc.Mission = null; // no longer in flight
        // Should not happen (rank does not change while away), but Resolve would throw.
        if (m == null || !guild.CanAccept(a, m)) { Log($"{a.Name} volvió sin poder cumplir la misión"); return; }

        int copperBefore = guild.Copper, debtBefore = guild.Debt, levelBefore = a.Level;
        var held = a.MainHand ?? a.OffHand; // before resolving: defeat removes the weapons
        var guildRankBefore = guild.Rank;
        var outcome = guild.ResolveAlone(a, m, rng);
        var result = outcome.Result;
        int profit = guild.Copper - copperBefore - outcome.Tavern; // before the loot, which also moves the till
        string payment = result == MissionResult.Success
            ? $" · la Corona pagó {Currency.Format(profit + m.Reward)}, quedan {Currency.Format(profit)} al gremio" + Withholding(debtBefore) + TavernNote(outcome)
            : "";
        var found = result == MissionResult.Success ? guild.DistributeLoot(a, m, rng, outcome) : null;
        var haul = guild.Gather(m, 1, result, rng);
        guild.HandIn(haul, new[] { a });
        Log($"{a.Name} · {m.Name} · {DisplayText.Of(result)}" + payment + (found != null ? $" · halló {DisplayText.WeaponName(found)} [{DisplayText.Of(found.Rarity)}]" : "")
            + HaulNote(haul) + Supplies(new[] { a }));
        var report = new MissionReport { Mission = m, Party = new[] { a }, Outcome = outcome, Haul = haul };
        if (found != null) report.Found.Add((a, DisplayText.WeaponName(found), found.Rarity, DisplayText.Of(found.Rarity)));
        if (outcome.Defeated.Contains(a) && held != null) report.Lost.Add((a, DisplayText.WeaponName(held)));
        string story = Narrate(report, new[] { npc }, new[] { levelBefore }, new[] { a.Rank }, guildRankBefore);
        ReportToViewer(a, m, result, levelBefore, a.Rank, found, story);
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
        var copperBefore = data.ConvertAll(d => d.Copper);
        var held = data.ConvertAll(d => d.MainHand ?? d.OffHand); // before resolving: defeat removes the weapons
        var levelBefore = data.ConvertAll(d => d.Level);
        var rankBefore = data.ConvertAll(d => d.Rank);
        var found = new Weapon[data.Count];
        int tillBefore = guild.Copper, debtBefore = guild.Debt;
        var guildRankBefore = guild.Rank;
        var outcome = guild.Resolve(data, m, rng); // all passed CanAccept when joining and rank has not changed since
        var (result, defeated) = outcome;
        var report = new MissionReport { Mission = m, Party = data, Outcome = outcome };
        string text = $"Grupo de {data.Count} · {m.Name} · {DisplayText.Of(result)}";
        if (result == MissionResult.Success)
        {
            int profit = guild.Copper - tillBefore - outcome.Tavern; // before the loot, which also moves the till
            text += $" · la Corona pagó {Currency.Format(profit + m.Reward)}, quedan {Currency.Format(profit)} al gremio" + Withholding(debtBefore) + TavernNote(outcome);
            var details = new List<string>();
            for (int i = 0; i < data.Count; i++)
            {
                string line = $"{data[i].Name} +{Currency.Format(data[i].Copper - copperBefore[i])}"; // measured before their loot
                found[i] = guild.DistributeLoot(data[i], m, rng, outcome);
                if (found[i] != null) report.Found.Add((data[i], DisplayText.WeaponName(found[i]), found[i].Rarity, DisplayText.Of(found[i].Rarity)));
                details.Add(found[i] != null ? $"{line} y halló {DisplayText.WeaponName(found[i])} [{DisplayText.Of(found[i].Rarity)}]" : line);
            }
            text += " · " + string.Join(", ", details);
        }
        else
        {
            var lost = defeated.FindAll(d => held[data.IndexOf(d)] != null);
            foreach (var d in lost) report.Lost.Add((d, DisplayText.WeaponName(held[data.IndexOf(d)])));
            if (lost.Count > 0) text += " · pierden su arma: " + string.Join(", ", lost.ConvertAll(d => d.Name));
        }
        var haul = guild.Gather(m, data.Count, result, rng); // after the payment line: buying their resources also moves the till
        guild.HandIn(haul, data);
        report.Haul = haul;
        text += HaulNote(haul) + Supplies(data);
        if (m.IsAscension) // last: the names close the line
            text += result == MissionResult.Success
                ? $" · ascienden a rango {data[0].Rank}: {string.Join(", ", data.ConvertAll(d => d.Name))}"
                : $" · nadie asciende; deben esperar {Guild.AscensionCooldownMissions} misiones para reintentar";
        Log(text);
        string story = Narrate(report, members, levelBefore, rankBefore, guildRankBefore);
        for (int i = 0; i < data.Count; i++) ReportToViewer(data[i], m, result, levelBefore[i], rankBefore[i], found[i], story);
    }

    string Withholding(int debtBefore)
    {
        int withheld = debtBefore - guild.Debt;
        return withheld > 0 ? $" (retuvo {Currency.Format(withheld)} por la deuda)" : "";
    }

    static string TavernNote(Outcome o) => o.Tavern > 0 ? $" · la taberna del gremio cobró {Currency.Format(o.Tavern)}" : "";

    // The resources they brought, what the guild paid for them, and what they kept and why.
    static string HaulNote(Haul h) => h.Units == 0 ? ""
        : $" · traen {h.Describe()}" + (h.Bought > 0 ? $"; el gremio les compra {h.Bought} por {Currency.Format(h.Paid)}" : "")
            + (h.Kept > 0 ? $"; se quedan con {h.Kept} ({(h.NoMoney ? "la caja no alcanza" : h.Full ? "el almacén está lleno" : "el Jefe no los compra")})" : "");

    // The guild's own NPCs buy a unit as supplies at the display cases after a mission (viewers' adventurers do not).
    string Supplies(IEnumerable<Adventurer> party)
    {
        var bought = new List<string>();
        foreach (var a in party)
            if (a.ViewerId == null && guild.BuySupplies(a) is Resource r) bought.Add($"{a.Name} ({r.Unit}, {Currency.Format(guild.ShopPrice(r))})");
        return bought.Count == 0 ? "" : " · compran en la vitrina: " + string.Join(", ", bought);
    }

    // The narrated report (null if the data had nothing that fits: the plain line above is then all there is), the wall of
    // deeds, a line someone says on the way back in, and the guild's promotion if this mission earned it.
    string Narrate(MissionReport r, IList<AdventurerNpc> npcs, IList<int> levelBefore, IList<Rank> rankBefore, Rank guildRankBefore)
    {
        var m = r.Mission;
        bool success = r.Outcome.Result == MissionResult.Success;
        for (int i = 0; i < r.Party.Count; i++)
        {
            var a = r.Party[i];
            if (a.Rank == rankBefore[i] && a.Level > levelBefore[i]) r.LeveledUp.Add(a);
            if (success && a.ViewerId != null && rankBefore[i] == Rank.F && levelBefore[i] == 1) r.FirstVictory.Add(a);
        }
        string story = narrator.Report(r, rng, null);
        if (story != null)
        {
            Log("   " + story);
            reports.Add($"{m.Name} · {DisplayText.Of(r.Outcome.Result)}\n{story}");
            if (reports.Count > ReportHistory) reports.RemoveAt(0);
        }

        if (success && m.IsAscension) guild.Record(DeedKind.Ascension, r.Party[0].Rank, $"Primer ascenso a rango {r.Party[0].Rank}: {Narrator.Names(r.Party)}");
        foreach (var f in r.Found)
            if (f.rarity >= Rarity.Legendary) guild.Record(DeedKind.Find, m.Rank, $"{f.who.Name} halló {f.weapon} [{f.rarityName}] en «{m.Name}»");
        foreach (var (who, weapon) in r.Lost) guild.Record(DeedKind.Loss, m.Rank, $"{who.Name} perdió {weapon} en «{m.Name}»");

        var speaker = npcs[rng.Next(npcs.Count)];
        if (success && m.IsAscension) Say(speaker, "ascension", 0.6, new Dictionary<string, string> { ["K"] = speaker.Data.Rank.ToString() });
        else Say(speaker, success ? "good" : "bad", 0.35);

        if (guild.Rank > guildRankBefore) Promote();
        return story;
    }

    // The Crown raises the guild's charter: a log line and a banner with what the new rank unlocks.
    void Promote()
    {
        string unlocks = $"mazmorras de la Corona hasta rango {guild.MaxDungeonRank} · préstamo de {Currency.Format(guild.Loan)} al {guild.LoanInterest} %";
        Log($"¡La Corona eleva al gremio a rango {guild.Rank}! Ahora: {unlocks}");
        banner = $"¡EL GREMIO ASCIENDE A RANGO {guild.Rank}!\n{unlocks}";
        bannerUntil = Time.unscaledTime + 8;
    }

    // Hall chatter: a short line over an adventurer's head, now and then (one at a time, at least ChatterGap apart).
    const float ChatterGap = 6f, BubbleTime = 4f;
    float nextChatter;
    readonly List<(AdventurerNpc npc, string text, float until)> bubbles = new List<(AdventurerNpc, string, float)>();

    bool Say(AdventurerNpc npc, string moment, double chance = 1, Dictionary<string, string> slots = null)
    {
        if (npc == null || Time.time < nextChatter || rng.NextDouble() >= chance) return false;
        string line = narrator.Chatter(npc.Data.Traits, moment, rng, slots);
        if (line == null) return false;
        bubbles.Add((npc, line, Time.time + BubbleTime));
        nextChatter = Time.time + ChatterGap;
        return true;
    }

    // Read-only view for the PlayMode tests.
    public Guild Guild => guild;
    public int PartySize => party.Count;
    public bool PartyClosed => partyClosed;
    public Narrator Narrator => narrator;
    public IReadOnlyList<string> Reports => reports;
    public Vector3 BossPosition => player ? player.transform.position : Vector3.zero;
    public Vector3 BossForward => player ? player.transform.forward : Vector3.forward;
    public event System.Action<string> Logged;

    void Log(string line)
    {
        Logged?.Invoke(line);
        log.Add(line);
        if (log.Count > LogLines) log.RemoveAt(0);
    }

    const float PanelWidth = 440, TextWidth = 410;
    GUIStyle wrap, bubble, bannerStyle;

    void OnGUI()
    {
        if (wrap == null)
        {
            wrap = new GUIStyle(GUI.skin.label) { wordWrap = true };
            bubble = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter };
            bannerStyle = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold };
        }
        DrawBubbles();
        GUILayout.BeginArea(new Rect(10, 10, PanelWidth, Mathf.Max(300, Screen.height - 50)), GUI.skin.box);
        GUILayout.Label($"Caja: {Currency.Format(guild.Copper)}   Deuda: {Currency.Format(guild.Debt)}"
            + (guild.StockValue > 0 ? $"   Recursos: {guild.StockUnits} (≈{Currency.Format(guild.StockValue)} hoy)" : ""));
        GUILayout.Label($"Cupo {guild.Adventurers.Count}/{guild.Capacity}   Tasación {guild.Precision:P0}   Margen Corona {guild.Commission:P0}   Recompensas x{guild.RewardMultiplier:0.0}");
        GUILayout.Label($"Gremio de rango {guild.Rank} · reputación {guild.Reputation}"
            + (guild.Rank < Rank.S ? $"/{guild.NextRankReputation} para {guild.Rank + 1}" : "") + $" · mazmorras hasta {guild.MaxDungeonRank}", wrap, GUILayout.Width(TextWidth));
        int night = guild.OpenNightContracts; // shown as closed by day: nobody can take them until night
        GUILayout.Label($"Día {guild.Day} · {Clock(guild.Hour)} ({PhaseNames[(int)guild.Phase]}) · contratos abiertos: {guild.OpenContracts}"
            + (night == 0 ? "" : $", {night} nocturnos" + (guild.IsNight ? "" : $" (desde las {Guild.PhaseHours[(int)DayPhase.Night]}:00)")), wrap, GUILayout.Width(TextWidth));
        GUILayout.Label(guild.ReceptionistHired
            ? $"Recepcionista: {PolicyNames[(int)guild.Policy]} ({Currency.Format(Guild.ReceptionistWage)}/día) · H política · J despedir"
            : $"Sin recepcionista · J contratar ({Currency.Format(Guild.ReceptionistWage)}/día)", wrap, GUILayout.Width(TextWidth));
        if (PreparedOuting != null)
        {
            GUI.contentColor = Color.yellow;
            GUILayout.Label($"Misión lista: {PreparedOuting.Mission.Name} · salí por el portón", wrap, GUILayout.Width(TextWidth));
            GUI.contentColor = Color.white;
        }
        GUILayout.Space(8);

        if (building) DrawCatalog();
        else if (showOuting) DrawOuting();
        else if (showReports) DrawReports();
        else if (showWall) DrawWall();
        else if (showTown) DrawTown();
        else
            foreach (var a in guild.Adventurers)
                GUILayout.Label($"{a.Name}  {Describe(a)}{TraitList(a, " · {0}")}", wrap, GUILayout.Width(TextWidth));

        if (party.Count > 0)
        {
            GUILayout.Space(8);
            GUI.contentColor = Color.yellow;
            string members = string.Join("\n", party.ConvertAll(n => $"   {n.Data.Name}  {Describe(n.Data)}"));
            string what = partyMission.IsAscension
                ? $"«{partyMission.Name}» para subir a rango {partyMission.Rank + 1} (recompensa {Currency.Format(partyMission.Reward)} a repartir)"
                : $"«{partyMission.Name}» (dificultad ~{DisplayText.Difficulty(partyEstimate)}, recompensa {Currency.Format(partyMission.Reward)} a repartir)";
            GUILayout.Label(partyClosed
                ? $"SOLICITUD: grupo de {party.Count} para {what}\n{members}\nE aprobar / Q rechazar en el mostrador ({ApprovalTime - (Time.time - partySince):0} s)"
                    + (heldReason != null ? $"\nLa recepcionista la guarda para ti: {heldReason}" : "")
                : $"Grupo en formación para «{partyMission.Name}» ({party.Count}/{Mission.MaxParty})\n{members}", wrap, GUILayout.Width(TextWidth));
            GUI.contentColor = Color.white;
        }

        if (confirmingNewGame)
        {
            GUILayout.Space(8);
            GUI.contentColor = Color.yellow;
            GUILayout.Label("¿Empezar una partida nueva? Se pierde la actual.\nN: confirmar   cualquier otra tecla: cancelar");
            GUI.contentColor = Color.white;
        }

        GUILayout.Space(8);
        // Pinned to the newest line: older ones scroll off the top instead of being cut at the bottom.
        GUILayout.BeginScrollView(new Vector2(0, float.MaxValue), GUIStyle.none, GUIStyle.none);
        foreach (var line in log) GUILayout.Label(line, wrap, GUILayout.Width(TextWidth));
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (banner != null && Time.unscaledTime < bannerUntil)
            GUI.Label(new Rect(Screen.width / 2f - 260, 40, 520, 80), banner, bannerStyle);
        if (FloatingNote != null)
            GUI.Label(new Rect(Screen.width / 2f - 240, Screen.height * 0.22f, 480, 56), FloatingNote, bubble);

        // Sheet of the weapon selected from storage, status-window style.
        GUILayout.BeginArea(new Rect(Screen.width - 380, 10, 370, 330), GUI.skin.box);
        if (shown == null) GUILayout.Label("Almacén vacío: aquí llegan las armas que les sobran a los aventureros.");
        else
        {
            GUILayout.Label($"Almacén {selection + 1}/{guild.Storage.Count}");
            GUI.contentColor = WeaponModel.RarityColor[(int)shown.Rarity];
            GUILayout.Label($"{DisplayText.WeaponName(shown)}\n[{DisplayText.Of(shown.Rarity)}]");
            GUI.contentColor = Color.white;
            GUILayout.Label(DisplayText.Traits(shown));
            GUILayout.Label($"Daño {shown.Damage}");
            foreach (var (type, value) in shown.Effects)
                GUILayout.Label($"+{value} % {DisplayText.Effect(type)}");
            if (shown.Passive is int passive) GUILayout.Label($"Pasiva: {DisplayText.Passive(passive)}");
            if (shown.Active is int active) GUILayout.Label($"Activa: {DisplayText.Active(active)}");
            GUILayout.Label(shown.AppraisedValue == null ? "Valor: sin tasar" : $"Valor tasado: ≈{Currency.Format(shown.AppraisedValue.Value)}");
            if (AtDisplay) GUILayout.Label($"Z/X: elegir   T: tasar ({Currency.Format(Guild.AppraisalCost)})   V: vender");
        }
        GUILayout.EndArea();

        string help = building ? (AtCounter && partyClosed ? "E: aprobar grupo   Q: rechazar   " : "") + "1-4 o rueda: elegir   F: otra variante   R: girar   Clic: colocar   B: salir"
            : NearGate() ? (GateOpen ? "E: cerrar portón   " : "E: abrir portón   ") + "WASD y ratón"
            : AtCounter ? (partyClosed ? "E: aprobar grupo   Q: rechazar   " : "")
                + (guild.SaleValue > 0 ? "C: vender recursos a la Corona   " : "") + "P: préstamo   B: construir"
            : AtDisplay ? "Z/X: elegir arma   T: tasar   V: vender   B: construir"
            : "WASD y ratón. Los aventureros toman encargos y arman grupos; en el mostrador apruebas grupos y pides préstamos.   B: construir";
        if (showTown) help = "Y/U: precio de la parcela   ↑↓←→: recursos   " + help;
        GUI.Label(new Rect(10, Screen.height - 30, Screen.width - 430, 25), help + "   H/J: recepción   L: partes   M: muro   I: poblado   O: salir en persona   N: partida nueva   F2: chat simulado   K: arena de combate");
        DrawChatPanel();
        DrawReturnSummary();
        DrawDestinationMap();
    }

    void DrawReports()
    {
        GUILayout.Label("ÚLTIMOS PARTES (L: cerrar)");
        if (reports.Count == 0) GUILayout.Label("Todavía no volvió nadie de una misión.", wrap, GUILayout.Width(TextWidth));
        for (int i = reports.Count - 1; i >= 0; i--) GUILayout.Label(reports[i], wrap, GUILayout.Width(TextWidth));
    }

    void DrawWall()
    {
        GUILayout.Label("MURO DE HAZAÑAS (M: cerrar)");
        if (guild.Deeds.Count == 0) GUILayout.Label("Nada todavía: aquí quedan los primeros ascensos, los hallazgos legendarios y las armas perdidas.", wrap, GUILayout.Width(TextWidth));
        for (int i = guild.Deeds.Count - 1; i >= 0; i--) GUILayout.Label("· " + guild.Deeds[i].Text, wrap, GUILayout.Width(TextWidth));
    }

    void DrawBubbles()
    {
        bubbles.RemoveAll(b => !b.npc || Time.time > b.until);
        var view = cam ? cam.GetComponent<Camera>() : null;
        if (view == null) return;
        foreach (var (npc, text, _) in bubbles)
        {
            if (!npc.Visible) continue;
            Vector3 p = view.WorldToScreenPoint(npc.BubbleAnchor); // just over the name tag
            if (p.z <= 0 || p.z > 25) continue;
            const float width = 220;
            float height = bubble.CalcHeight(new GUIContent(text), width);
            GUI.Label(new Rect(p.x - width / 2, Screen.height - p.y - height, width, height), text, bubble);
        }
    }

    // Both hands when the off hand is used: "Daga de hierro + Daga de acero".
    static string WeaponName(Adventurer a) =>
        a.MainHand == null && a.OffHand == null ? "sin arma"
        : string.Join(" + ", new[] { a.MainHand, a.OffHand }.Where(w => w != null).Select(DisplayText.WeaponName));

    // Short, for the 440 px panel: "Guerrero F·nv 7  Espada de hierro"; "S·nv 100 Héroe" at the level cap.
    static string Describe(Adventurer a) => $"{DisplayText.Of(a.Class)} {a.Rank}·nv {a.Level}{(a.IsHero ? " Héroe" : "")}  {WeaponName(a)}";
}

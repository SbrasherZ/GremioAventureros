using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Gray-box test guild, built from code so it does not depend on editing the scene.
// shortcut: everything in a single script and with OnGUI; split into scene, prefabs and real UI once the loop is validated.
// The viewers' chat commands live in GuildBootstrap.Chat.cs.
public partial class GuildBootstrap : MonoBehaviour
{
    const float Speed = 5f, Sensitivity = 0.1f, CounterReach = 3f, BuildReach = 8f;
    static readonly Vector3 Circle = new Vector3(0, 0, -4);

    // Shape, size, color and text of each building (same order as the Building enum).
    static readonly (PrimitiveType shape, Vector3 scale, Color color, string effect)[] Pieces =
    {
        (PrimitiveType.Cube, new Vector3(1.5f, 0.8f, 1.5f), new Color(0.55f, 0.35f, 0.2f), "+2 de cupo: se invocan más aventureros"),
        (PrimitiveType.Cube, new Vector3(2f, 2.2f, 0.2f), new Color(0.35f, 0.22f, 0.1f), "+20 % de recompensa en las misiones"),
        (PrimitiveType.Sphere, new Vector3(0.9f, 0.9f, 0.9f), new Color(0.5f, 0.3f, 1f), "+15 % de acierto al tasar armas y mazmorras"),
        (PrimitiveType.Cube, new Vector3(3f, 1.1f, 0.8f), new Color(0.5f, 0.12f, 0.12f), "+5 % de margen sobre los contratos de la Corona"),
    };
    static readonly string[] Names = { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "Ren" };

    const int StartingCopper = 500;
    Guild guild;
    // Where the game is saved; null means the player's file. The PlayMode tests put their own before booting.
    public static ISaveRepository Repository;
    readonly List<(Building type, GameObject piece)> placed = new List<(Building, GameObject)>();
    bool confirmingNewGame;
    readonly System.Random rng = new System.Random();
    readonly List<string> log = new List<string>();
    CharacterController player;
    Transform cam, counter;
    float pitch;

    // Party for a dungeon, one at a time: it forms next to the counter, closes at 4 or after FormingTime,
    // and waits for the Boss up to ApprovalTime; then it disbands so nobody is left waiting forever.
    const float FormingTime = 12f, ApprovalTime = 40f;
    readonly List<AdventurerNpc> party = new List<AdventurerNpc>();
    Mission partyMission;
    bool partyClosed;
    float partySince; // Time.time when the first one joined; reset on closing for the Boss's wait
    int partyEstimate; // difficulty estimated by the receptionist, only once on closing

    bool building;
    Building selected;
    GameObject ghost;
    float ghostRotation;

    static readonly Vector3 Display = new Vector3(-6, 0, 6);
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Gremio").AddComponent<GuildBootstrap>();

    void Start()
    {
        if (Camera.main) Destroy(Camera.main.gameObject);

        Box("Piso", new Vector3(0, -0.5f, 0), new Vector3(20, 1, 20));
        Box("Pared N", new Vector3(0, 2, 10), new Vector3(20, 4, 0.5f));
        // South wall in two sections: the 3 m gap in the middle is the door to the territory.
        Box("Pared S izq", new Vector3(-5.75f, 2, -10), new Vector3(8.5f, 4, 0.5f));
        Box("Pared S der", new Vector3(5.75f, 2, -10), new Vector3(8.5f, 4, 0.5f));
        Box("Pared E", new Vector3(10, 2, 0), new Vector3(0.5f, 4, 20));
        Box("Pared O", new Vector3(-10, 2, 0), new Vector3(0.5f, 4, 20));
        counter = Box("Mostrador", new Vector3(0, 0.6f, 7), new Vector3(6, 1.2f, 1)).transform;

        var circle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        circle.name = "Circulo de invocacion";
        circle.transform.position = Circle;
        circle.transform.localScale = new Vector3(3, 0.02f, 3);
        circle.GetComponent<Renderer>().material.color = new Color(0.2f, 0.9f, 1f);
        Destroy(circle.GetComponent<Collider>());

        var body = new GameObject("Jefe");
        body.transform.position = new Vector3(0, 1.1f, 0);
        player = body.AddComponent<CharacterController>();
        cam = new GameObject("Camara", typeof(Camera), typeof(AudioListener)).transform;
        cam.SetParent(body.transform, false);
        cam.localPosition = new Vector3(0, 0.7f, 0);
        Cursor.lockState = CursorLockMode.Locked;

        // Loaded before summoning, so the capacity check counts the adventurers who came back.
        Repository ??= new FileSaveRepository(Path.Combine(Application.persistentDataPath, "save.json"));
        ChatSource ??= new SimulatedChat();
        guild = SaveFormat.Load(Repository, Debug.LogWarning, out var save);
        if (guild == null) guild = new Guild { Copper = StartingCopper };
        else Log("Partida cargada");
        foreach (var p in save?.Placements ?? new List<PlacementData>())
            Place(p.Type, new Vector3(p.X, p.Y, p.Z), Quaternion.Euler(0, p.Yaw, 0));
        foreach (var a in guild.Adventurers) Spawn(a); // everyone starts idle in the hall
        SummonUpToCapacity();

        Box("Expositor", Display + Vector3.up * 0.5f, new Vector3(1, 1, 1));
    }

    static GameObject Box(string name, Vector3 position, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.position = position;
        box.transform.localScale = scale;
        return box;
    }

    static GameObject CreatePiece(Building type)
    {
        var p = Pieces[(int)type];
        var piece = GameObject.CreatePrimitive(p.shape);
        piece.name = DisplayText.Of(type);
        piece.transform.localScale = p.scale;
        piece.GetComponent<Renderer>().material.color = p.color;
        return piece;
    }

    // Lore: every new adventurer arrives from another world through the summoning circle.
    void SummonUpToCapacity()
    {
        SummonPending(); // viewers waiting in the queue get the new places first
        while (guild.Adventurers.Count < guild.Capacity)
        {
            int n = guild.Adventurers.Count;
            string name = n < Names.Length ? Names[n] : $"Invocado {n + 1}";
            var adventurer = new Adventurer(name) { Class = (AdventurerClass)rng.Next(System.Enum.GetValues(typeof(AdventurerClass)).Length) };
            guild.Adventurers.Add(adventurer);
            Spawn(adventurer);
            Log($"{name} fue invocado desde otro mundo");
        }
    }

    void Spawn(Adventurer adventurer)
    {
        var npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npc.name = adventurer.Name;
        // Moved by transform, so a collider would make the Boss's CharacterController get shoved; Immediate: Update moves him this frame.
        DestroyImmediate(npc.GetComponent<Collider>());
        Vector2 spot = Random.insideUnitCircle * 4f;
        npc.transform.position = Circle + new Vector3(spot.x, 1, spot.y);
        npc.AddComponent<AdventurerNpc>().Init(this, adventurer);
    }

    void Place(Building type, Vector3 position, Quaternion rotation)
    {
        var piece = CreatePiece(type);
        piece.transform.SetPositionAndRotation(position, rotation);
        placed.Add((type, piece));
    }

    // Called at safe moments: after a mission resolves, building, appraising, selling, the Crown's loan or sale, and on quit.
    public void Save()
    {
        if (guild == null) return; // quit before Start: nothing loaded, nothing to overwrite
        var inFlight = new List<Mission>();
        foreach (var npc in FindObjectsByType<AdventurerNpc>())
            if (npc.Mission != null) inFlight.Add(npc.Mission); // cleared on return, so only missions still out
        var data = SaveFormat.Capture(guild, inFlight);
        data.Placements = placed.ConvertAll(p => new PlacementData { Type = p.type,
            X = p.piece.transform.position.x, Y = p.piece.transform.position.y, Z = p.piece.transform.position.z,
            Yaw = p.piece.transform.eulerAngles.y });
        try { Repository.Write(SaveFormat.Write(data)); }
        catch (System.Exception e) { Debug.LogWarning($"Could not save the game: {e.Message}"); }
    }

    void OnApplicationQuit() => Save();

    // Starts over in place: the scene stays; the guild, its NPCs and its buildings go.
    void NewGame()
    {
        foreach (var npc in FindObjectsByType<AdventurerNpc>())
        {
            npc.gameObject.SetActive(false); // no more Updates this frame
            Destroy(npc.gameObject);
        }
        foreach (var p in placed) Destroy(p.piece);
        placed.Clear();
        party.Clear();
        partyClosed = false;
        pendingSummons.Clear();
        log.Clear();
        selection = 0;
        guild = new Guild { Copper = StartingCopper };
        Log("Partida nueva");
        SummonUpToCapacity();
        Save();
    }

    void PostMissions(Rank rank)
    {
        int level = (int)rank;
        float bonus = (float)guild.RewardMultiplier;
        guild.Board.Add(new Mission($"Encargo de rango {rank}", rank, false, (int)(100 * (level + 1) * bonus)));
        // The Crown's scout sets tier and difficulty, and the price follows both.
        // Design: F contract of 5p with 4p to the party and 1p to the guild (25 % margin). With the base Commission (20 %), the average
        // reward of 400 gives a 480 contract: the party earns the same and the guild 80c; with one Tavern (25 %) it matches the example.
        double difficulty = Mission.MinDifficulty + (Mission.MaxDifficulty - Mission.MinDifficulty) * rng.NextDouble();
        guild.Board.Add(new Mission($"Limpiar mazmorra de rango {rank}", rank, true, (int)(400 * (level + 1) * difficulty * bonus), difficulty));
    }

    bool AtCounter => Vector3.Distance(player.transform.position, counter.position) < CounterReach;

    void Update()
    {
        UpdateParty();
        UpdateChat();
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;
        if (ChatPanelOpen(keyboard)) return; // typing in the simulated chat: no walking, looking or game keys

        Vector2 turn = mouse.delta.ReadValue() * Sensitivity;
        pitch = Mathf.Clamp(pitch - turn.y, -80, 80);
        cam.localEulerAngles = new Vector3(pitch, 0, 0);
        player.transform.Rotate(0, turn.x, 0);

        float x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
        float z = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
        player.SimpleMove(player.transform.TransformDirection(new Vector3(x, 0, z).normalized) * Speed);

        // N twice starts over; any other key in between cancels.
        if (keyboard.nKey.wasPressedThisFrame)
        {
            if (confirmingNewGame) NewGame();
            confirmingNewGame = !confirmingNewGame;
        }
        else if (confirmingNewGame && keyboard.anyKey.wasPressedThisFrame) confirmingNewGame = false;

        UseDisplay(keyboard);
        if (keyboard.bKey.wasPressedThisFrame) SetBuildMode(!building);
        if (building) Build(keyboard, mouse);
        if (AtCounter) Serve(keyboard); // also in build mode: its keys (1-4, R, click, B) do not overlap E/Q/P/C
    }

    void Serve(Keyboard keyboard)
    {
        // Nothing feeds ResourceValue yet (reserved for a later feature), so C cannot fire for now.
        if (keyboard.cKey.wasPressedThisFrame && guild.ResourceValue > 0)
        {
            int debtBefore = guild.Debt;
            int collected = guild.SellResources();
            Log($"La Corona pagó {Currency.Format(collected)}" + Withholding(debtBefore));
            Save();
        }
        else if (keyboard.pKey.wasPressedThisFrame)
        {
            if (guild.TakeLoan()) { Log($"La Corona prestó {Currency.Format(Guild.Loan)}; se deben {Currency.Format(guild.Debt)}"); Save(); }
            else Log($"La Corona no presta otra vez hasta saldar la deuda ({Currency.Format(guild.Debt)})");
        }

        if (!partyClosed) return;
        if (keyboard.eKey.wasPressedThisFrame)
        {
            guild.Authorize(party[0].Data, partyMission); // all passed CanAccept when joining; this takes it off the board
            var departing = new List<AdventurerNpc>(party);
            float duration = Random.Range(6f, 14f);
            foreach (var npc in departing)
            {
                npc.Depart(partyMission, duration, departing);
                TellViewer(npc.Data, $"el Jefe aprobó el grupo: salen a «{partyMission.Name}»");
            }
            Log($"Aprobado: grupo de {departing.Count} a {partyMission.Name}");
            party.Clear();
            partyClosed = false;
        }
        else if (keyboard.qKey.wasPressedThisFrame) DisbandParty("rechazado por el Jefe");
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
        Log($"Grupo de {party.Count} pide permiso para {partyMission.Name}");
    }

    void DisbandParty(string reason)
    {
        foreach (var npc in party)
        {
            npc.Rest();
            TellViewer(npc.Data, $"el grupo se disolvió: {reason}");
        }
        party.Clear();
        partyClosed = false;
        Log($"Grupo disuelto: {reason}");
    }

    void UpdateParty()
    {
        if (party.Count == 0) return;
        if (!guild.Board.Contains(partyMission)) DisbandParty("la mazmorra ya no está en el tablón");
        else if (!partyClosed && Time.time - partySince > FormingTime)
        {
            if (party.Count >= partyMission.MinParty) CloseParty();
            else DisbandParty("no llegó nadie más para el ascenso");
        }
        else if (partyClosed && Time.time - partySince > ApprovalTime) DisbandParty("el Jefe no respondió");
    }

    void SetBuildMode(bool active)
    {
        building = active;
        if (ghost) Destroy(ghost);
        if (active) Select(selected);
    }

    void Select(Building type)
    {
        selected = type;
        if (ghost) Destroy(ghost);
        ghost = CreatePiece(type);
        ghost.name = "Vista previa";
        Destroy(ghost.GetComponent<Collider>()); // so we do not collide with the preview
    }

    void Build(Keyboard keyboard, Mouse mouse)
    {
        Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        for (int i = 0; i < keys.Length; i++)
            if (keyboard[keys[i]].wasPressedThisFrame) Select((Building)i);
        if (keyboard.rKey.wasPressedThisFrame) ghostRotation += 90;

        // Floor point the camera looks at, snapped to a half-meter grid.
        var ray = new Ray(cam.position, cam.forward);
        bool valid = new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance) && distance < BuildReach;
        ghost.SetActive(valid);
        if (!valid) return;

        Vector3 point = ray.GetPoint(distance);
        float height = Pieces[(int)selected].scale.y / 2;
        ghost.transform.SetPositionAndRotation(
            new Vector3(Mathf.Round(point.x * 2) / 2, height, Mathf.Round(point.z * 2) / 2),
            Quaternion.Euler(0, ghostRotation, 0));

        if (!mouse.leftButton.wasPressedThisFrame) return;
        if (!guild.Build(selected)) { Log($"Falta dinero para {DisplayText.Of(selected)} ({Currency.Format(Guild.Cost(selected))})"); return; }

        Place(selected, ghost.transform.position, ghost.transform.rotation);
        Log($"Construido: {DisplayText.Of(selected)}");
        SummonUpToCapacity();
        Save();
    }

    // An NPC reached the counter. Jobs they take on their own; a dungeon adds them to the party, which goes through the Boss.
    // A viewer's adventurer does what its viewer asked: a job of its own rank (!mision) or a party (!grupo).
    public void RequestMission(AdventurerNpc npc)
    {
        var a = npc.Data;
        var order = npc.Pending;
        npc.Pending = AdventurerNpc.Order.None;
        if (order != AdventurerNpc.Order.Mission && a.CanAscend && TryAscension(npc)) return;
        // Takeable right now: a dungeon only if it starts a party or joins the one still forming for it. Ascensions only via TryAscension.
        bool Takeable(Mission m) => !m.IsAscension && guild.CanAccept(a, m) && (!m.IsDungeon || party.Count == 0 || (!partyClosed && m == partyMission))
            && order switch { AdventurerNpc.Order.Mission => !m.IsDungeon && m.Rank == a.Rank, AdventurerNpc.Order.Party => m.IsDungeon, _ => true };
        if (!guild.Board.Exists(Takeable))
        {
            guild.Board.RemoveAll(m => party.Count == 0 || m != partyMission); // does not delete the dungeon of the current party
            PostMissions(a.Rank);
        }

        // Never empty (PostMissions adds a job of their rank), except a viewer's party order while another party is under way.
        var options = guild.Board.FindAll(Takeable);
        if (options.Count == 0)
        {
            TellViewer(a, partyClosed ? "hay un grupo esperando al Jefe; prueba !grupo en un rato" : $"el grupo que se forma es para «{partyMission.Name}», fuera de tu alcance");
            npc.Rest();
            return;
        }
        var mission = options[rng.Next(options.Count)];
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
        var result = guild.Resolve(a, m, rng);
        int profit = guild.Copper - copperBefore; // before the loot, which also moves the till
        string payment = result == MissionResult.Success
            ? $" · la Corona pagó {Currency.Format(profit + m.Reward)}, quedan {Currency.Format(profit)} al gremio" + Withholding(debtBefore)
            : "";
        var found = result == MissionResult.Success ? guild.DistributeLoot(a, m, rng) : null;
        Log($"{a.Name} · {m.Name} · {DisplayText.Of(result)}" + payment + (found != null ? $" · halló {DisplayText.WeaponName(found)} [{DisplayText.Of(found.Rarity)}]" : ""));
        ReportToViewer(a, m, result, levelBefore, a.Rank, found);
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
        var armed = data.FindAll(d => d.MainHand != null || d.OffHand != null); // before resolving: defeat removes the weapons
        var levelBefore = data.ConvertAll(d => d.Level);
        var rankBefore = data.ConvertAll(d => d.Rank);
        var found = new Weapon[data.Count];
        int tillBefore = guild.Copper, debtBefore = guild.Debt;
        var (result, defeated) = guild.Resolve(data, m, rng); // all passed CanAccept when joining and rank has not changed since
        string text = $"Grupo de {data.Count} · {m.Name} · {DisplayText.Of(result)}";
        if (result == MissionResult.Success)
        {
            int profit = guild.Copper - tillBefore; // before the loot, which also moves the till
            text += $" · la Corona pagó {Currency.Format(profit + m.Reward)}, quedan {Currency.Format(profit)} al gremio" + Withholding(debtBefore);
            var details = new List<string>();
            for (int i = 0; i < data.Count; i++)
            {
                string line = $"{data[i].Name} +{Currency.Format(data[i].Copper - copperBefore[i])}"; // measured before their loot
                found[i] = guild.DistributeLoot(data[i], m, rng);
                details.Add(found[i] != null ? $"{line} y halló {DisplayText.WeaponName(found[i])} [{DisplayText.Of(found[i].Rarity)}]" : line);
            }
            text += " · " + string.Join(", ", details);
        }
        else
        {
            var lost = defeated.FindAll(armed.Contains);
            if (lost.Count > 0) text += " · pierden su arma: " + string.Join(", ", lost.ConvertAll(d => d.Name));
        }
        if (m.IsAscension)
            text += result == MissionResult.Success
                ? $" · ascienden a rango {data[0].Rank}: {string.Join(", ", data.ConvertAll(d => d.Name))}"
                : $" · nadie asciende; deben esperar {Guild.AscensionCooldownMissions} misiones para reintentar";
        Log(text);
        for (int i = 0; i < data.Count; i++) ReportToViewer(data[i], m, result, levelBefore[i], rankBefore[i], found[i]);
    }

    string Withholding(int debtBefore)
    {
        int withheld = debtBefore - guild.Debt;
        return withheld > 0 ? $" (retuvo {Currency.Format(withheld)} por la deuda)" : "";
    }

    // Read-only view for the PlayMode tests.
    public Guild Guild => guild;
    public int PartySize => party.Count;
    public bool PartyClosed => partyClosed;
    public event System.Action<string> Logged;

    void Log(string line)
    {
        Logged?.Invoke(line);
        log.Add(line);
        if (log.Count > 8) log.RemoveAt(0);
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 440, 620), GUI.skin.box);
        GUILayout.Label($"Caja: {Currency.Format(guild.Copper)}   Deuda: {Currency.Format(guild.Debt)}"
            + (guild.ResourceValue > 0 ? $"   Depósito: {Currency.Format(guild.ResourceValue)}" : ""));
        GUILayout.Label($"Cupo {guild.Adventurers.Count}/{guild.Capacity}   Tasación {guild.Precision:P0}   Margen Corona {guild.Commission:P0}   Recompensas x{guild.RewardMultiplier:0.0}");
        GUILayout.Space(8);

        if (building)
        {
            GUILayout.Label("MODO CONSTRUCCIÓN");
            for (int i = 0; i < Pieces.Length; i++)
            {
                var type = (Building)i;
                string mark = type == selected ? ">" : "  ";
                GUILayout.Label($"{mark} {i + 1}. {DisplayText.Of(type)} ({Currency.Format(Guild.Cost(type))}, tienes {guild.BuiltCount(type)}): {Pieces[i].effect}");
            }
        }
        else
            foreach (var a in guild.Adventurers)
                GUILayout.Label($"{a.Name}  {Describe(a)}");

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
                : $"Grupo en formación para «{partyMission.Name}» ({party.Count}/{Mission.MaxParty})\n{members}");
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
        foreach (var line in log) GUILayout.Label(line);
        GUILayout.EndArea();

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

        string help = building ? (AtCounter && partyClosed ? "E: aprobar grupo   Q: rechazar   " : "") + "1-4: elegir   R: girar   Clic: colocar   B: salir"
            : AtCounter ? (partyClosed ? "E: aprobar grupo   Q: rechazar   " : "")
                + (guild.ResourceValue > 0 ? "C: vender recursos a la Corona   " : "") + "P: préstamo   B: construir"
            : AtDisplay ? "Z/X: elegir arma   T: tasar   V: vender   B: construir"
            : "WASD y ratón. Los aventureros toman encargos solos y arman grupos para las mazmorras; en el mostrador apruebas los grupos y pides préstamos.   B: construir";
        GUI.Label(new Rect(10, Screen.height - 30, Screen.width - 430, 25), help + "   N: partida nueva   F2: chat simulado");
        DrawChatPanel();
    }

    // Both hands when the off hand is used: "Daga de hierro + Daga de acero".
    static string WeaponName(Adventurer a) =>
        a.MainHand == null && a.OffHand == null ? "sin arma"
        : string.Join(" + ", new[] { a.MainHand, a.OffHand }.Where(w => w != null).Select(DisplayText.WeaponName));

    // Short, for the 440 px panel: "Guerrero F·nv 7  Espada de hierro"; "S·nv 100 Héroe" at the level cap.
    static string Describe(Adventurer a) => $"{DisplayText.Of(a.Class)} {a.Rank}·nv {a.Level}{(a.IsHero ? " Héroe" : "")}  {WeaponName(a)}";
}

using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Live 2-Phase Siege Defense (Modo Descanso <-> Modo Combate):
// - Phase 1 (GateDefense): defend the progressive Blender wall/gate (levels 0..5) against a wave per corrupted dungeon. Who
//   comes and when is SiegeQueue's: only so many stand at once, and one comes in for each that falls.
//   Enemies prioritize breaking the gate and leaving the field behind it, into the town.
// - Phase 2 (TownDefense): if any enemies breached (or the player falls at the gate), respawn in the
//   town plaza and protect town houses/shops from property-damaging invaders before returning to the guild.
public sealed partial class ArenaBootstrap
{
    public static SiegeSession PendingSiege;
    public static SiegeSession ReturningSiege; // the fought siege, for the hall to settle (GuildBootstrap.ApplySiegeReturn)

    const float SiegeGateZ = -8.0f;
    const float SiegeBreachReach = 0.2f; // how near the far edge of the field an invader is through: the arena lets nobody past it
    const float SiegeWallFallSeconds = 0.9f, SiegeWallFallDegrees = 84f;
    const float SiegeEngageRange = 3.2f;
    const float SiegeEnemyMoveSpeed = 3.1f;
    static readonly Vector3 TownPlaza = new Vector3(0f, 0f, -2.5f); // where phase 2 starts

    SiegeSession activeSiege;
    GameObject siegeRoot;
    Transform siegeWall;
    float siegeWallFall; // 0 standing, 1 on the ground
    readonly List<SiegeHouseNode> siegeHouses = new List<SiegeHouseNode>();
    readonly Dictionary<ArenaEnemy, SiegeEnemyEntry> siegeEnemyMeta = new Dictionary<ArenaEnemy, SiegeEnemyEntry>();
    readonly Dictionary<ArenaEnemy, float> siegeHitTimers = new Dictionary<ArenaEnemy, float>();
    readonly Dictionary<ArenaEnemy, Adventurer> siegeDefenders = new Dictionary<ArenaEnemy, Adventurer>();
    float siegeWaveDelay;
    int siegeArrivals; // spreads the newcomers along the line
    const float SiegeWaveDelay = 2f, SiegeLaneWidth = 2.1f, SiegeRowDepth = 1.6f, SiegeGateArrivalZ = 8.5f, SiegeTownArrivalZ = 6.5f;
    const int SiegeLanes = 5, SiegeFiles = 8;
    const float SiegeFileWidth = 2.2f, SiegeRankDepth = 1.8f, SiegeDefenceZ = -5.2f;
    const float SiegeReturnZ = 10f; // behind the invaders of either phase

    sealed class SiegeHouseNode
    {
        public Vector3 Position;
        public string OwnerName;
        public GameObject Root;
    }

    public bool InSiege => activeSiege != null;
    public SiegePhase? SiegePhaseNow => activeSiege?.Phase;

    // Leaving before the end is losing: otherwise walking out would undo a bad fight.
    void HandOverSiege()
    {
        if (activeSiege == null) return;
        if (activeSiege.Phase != SiegePhase.Finished)
        {
            activeSiege.Defeated = true;
            activeSiege.Conclude();
        }
        ReturningSiege = activeSiege;
    }

    void BeginSiege(SiegeSession session)
    {
        activeSiege = session;
        siegeEnemyMeta.Clear();
        siegeHitTimers.Clear();
        siegeHouses.Clear();
        siegeWaveDelay = 0f;
        siegeArrivals = 0;

        if (siegeRoot) Destroy(siegeRoot);
        siegeRoot = new GameObject("SiegeRoot");
        siegeRoot.transform.SetParent(transform, false);

        BuildSiegeWallProp(session.WallLevel);
        SpawnSiegeDefenders();
        if (Player)
            Player.transform.position = new Vector3(0f, 0f, -3.5f);

        Banner(Loc.T(
            $"FASE 1: DEFENSA DEL PORTÓN · Muralla Nv {session.WallLevel}",
            $"PHASE 1: GATE DEFENSE · Wall Lv {session.WallLevel}"), 3.2f);
        Fx?.OverflowHorn();
        AnnounceSiegeWave();
        AdmitSiegeEnemies(standing: 0);
    }

    // The gate broken: the wall falls on the town side and stays there, so whoever walks over it is seen to.
    void TickSiegeWall(float dt)
    {
        if (!siegeWall || !activeSiege.GateBroken || siegeWallFall >= 1f) return;
        float before = siegeWallFall * siegeWallFall;
        siegeWallFall = Mathf.Min(1f, siegeWallFall + dt / SiegeWallFallSeconds);
        siegeWall.RotateAround(new Vector3(0f, 0f, SiegeGateZ), Vector3.right, -SiegeWallFallDegrees * (siegeWallFall * siegeWallFall - before));
        if (siegeWallFall >= 1f)
            for (int x = -4; x <= 4; x += 4) Fx?.ElementalReactionBurst(new Vector3(x, 0.4f, SiegeGateZ - 1.5f), ElementalReactionKind.Overload, 1.1f);
    }

    void BuildSiegeWallProp(int wallLevel)
    {
        siegeWall = null;
        siegeWallFall = 0f;
        if (wallLevel <= 0) return;
        var wall = BlenderPropLoader.Instantiate($"Modelos/Gremio/Muralla_v{Mathf.Clamp(wallLevel, 1, 5)}", $"SiegeWall_v{wallLevel}");
        if (wall)
        {
            wall.transform.SetParent(siegeRoot.transform, false);
            wall.transform.position = new Vector3(0f, 0f, SiegeGateZ);
            siegeWall = wall.transform;
        }
        else
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(siegeRoot.transform, false);
            bar.transform.position = new Vector3(0f, 1.4f, SiegeGateZ);
            bar.transform.localScale = new Vector3(14f, 2.8f, 0.8f);
            siegeWall = bar.transform;
        }
    }

    void BuildSiegeTownHouses()
    {
        if (siegeRoot) Destroy(siegeRoot);
        siegeRoot = new GameObject("SiegeTownRoot");
        siegeRoot.transform.SetParent(transform, false);
        siegeHouses.Clear();

        string[] owners = new string[4];
        for (int i = 0; i < owners.Length; i++)
        {
            if (BossGuild?.Homes != null && i < BossGuild.Homes.Count && BossGuild.Homes[i]?.Owner != null)
                owners[i] = BossGuild.Homes[i].Owner.ShownName;
            else
                owners[i] = i == 0 ? Loc.T("Gremio", "Guild") : Loc.T($"Casa del Pueblo {i}", $"Town House {i}");
        }

        Vector3[] spots =
        {
            new Vector3(-6.5f, 0f, -6.5f),
            new Vector3(6.5f, 0f, -6.5f),
            new Vector3(-7.0f, 0f, 3.0f),
            new Vector3(7.0f, 0f, 3.0f),
        };

        for (int i = 0; i < spots.Length; i++)
        {
            var h = GameObject.CreatePrimitive(PrimitiveType.Cube);
            h.name = $"SiegeHouse_{owners[i]}";
            h.transform.SetParent(siegeRoot.transform, false);
            h.transform.position = spots[i] + Vector3.up * 1.6f;
            h.transform.localScale = new Vector3(3.2f, 3.2f, 3.2f);
            var r = h.GetComponent<Renderer>();
            if (r) r.sharedMaterial = ProceduralMesh.MaterialFor(
                i == 0 ? new Color(0.62f, 0.48f, 0.34f) : new Color(0.56f, 0.50f, 0.44f), 0.1f, Color.black, false);
            siegeHouses.Add(new SiegeHouseNode { Position = spots[i], OwnerName = owners[i], Root = h });
        }
    }

    // In ranks around the player, as themselves: their class, level and skills, as on an outing.
    void SpawnSiegeDefenders()
    {
        siegeDefenders.Clear();
        for (int i = 0; i < activeSiege.Defenders.Count; i++)
        {
            int file = i % SiegeFiles, rank = i / SiegeFiles;
            SpawnSiegeDefender(activeSiege.Defenders[i], new Vector3((file - (SiegeFiles - 1) * 0.5f) * SiegeFileWidth, 0f, SiegeDefenceZ + rank * SiegeRankDepth), 0f);
        }
    }

    void SpawnSiegeDefender(Adventurer a, Vector3 at, float yaw)
    {
        var d = OutingRules.Companion(a);
        var ally = Spawn(new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(d), Duelist = d, Seed = rng.Next(1, int.MaxValue) }, at, ally: true, yaw: yaw);
        ally.Name = ally.gameObject.name = a.ShownName;
        siegeDefenders[ally] = a;
    }

    // Back from a mission to find the horde at the gate: they fall on it from behind.
    void SpawnSiegeReturns(List<Adventurer> back)
    {
        if (back.Count == 0) return;
        for (int i = 0; i < back.Count; i++)
            SpawnSiegeDefender(back[i], new Vector3((i - (back.Count - 1) * 0.5f) * SiegeFileWidth, 0f, SiegeReturnZ), 180f);
        string who = Narrator.Names(back);
        Banner(back.Count == 1
            ? Loc.T($"¡{who} vuelve de su salida y se une a la defensa!", $"{who} is back and joins the defence!")
            : Loc.T($"¡{who} vuelven de su salida y se unen a la defensa!", $"{who} are back and join the defence!"), 3f);
    }

    // The player or an adventurer still standing within reach: invaders fight whoever stands in their way.
    bool SiegeDefenderNear(Vector3 at)
    {
        if (Player && Player.Alive && FlatDistance(at, Player.transform.position) <= SiegeEngageRange) return true;
        foreach (var ally in siegeDefenders.Keys)
            if (ally && ally.Alive && FlatDistance(at, ally.transform.position) <= SiegeEngageRange) return true;
        return false;
    }

    void AnnounceSiegeWave()
    {
        var q = activeSiege.Queue;
        string from = string.IsNullOrEmpty(q.Wave.Dungeon) ? "" : Loc.T($" · vienen de «{q.Wave.Dungeon}»", $" · they come from “{q.Wave.Dungeon}”");
        string wave = Loc.T($"¡Oleada {q.WaveNumber} de {q.TotalWaves}!", $"Wave {q.WaveNumber} of {q.TotalWaves}!");
        Note(wave + from);
        if (q.WaveNumber > 1) Banner(wave + from, 3f);
        else PushLootFeed(wave, string.IsNullOrEmpty(q.Wave.Dungeon) ? Loc.T("A las murallas", "To the walls") : Loc.T($"Vienen de «{q.Wave.Dungeon}»", $"They come from “{q.Wave.Dungeon}”")); // the banner is the phase's
    }

    int SiegeDefenders => (Player && Player.Alive ? 1 : 0) + Enemies.Count(e => e && e.Ally && e.Alive);

    // Lets in whoever there is room for. Returns how many invaders stand then.
    int AdmitSiegeEnemies(int standing)
    {
        float z = activeSiege.Phase == SiegePhase.TownDefense ? SiegeTownArrivalZ : SiegeGateArrivalZ;
        for (int defenders = SiegeDefenders; activeSiege.Queue.Next(standing, defenders) is SiegeEnemyEntry entry; standing++)
        {
            int lane = siegeArrivals % SiegeLanes, row = siegeArrivals / SiegeLanes % 2;
            siegeArrivals++;
            var at = new Vector3((lane - (SiegeLanes - 1) * 0.5f) * SiegeLaneWidth, 0f, z + row * SiegeRowDepth);
            var enemy = Spawn(entry.Spec ?? new EnemySpec { Species = entry.Species, Elite = entry.Elite, Seed = activeSiege.Seed + siegeArrivals }, at, ally: false, yaw: 180f);
            if (enemy) siegeEnemyMeta[enemy] = entry;
        }
        return standing;
    }

    void OnSiegeEnemyKilled(ArenaEnemy e)
    {
        if (activeSiege == null || !e || e.Ally) return;
        if (activeSiege.Phase == SiegePhase.GateDefense) activeSiege.KilledAtGate++;
        else if (activeSiege.Phase == SiegePhase.TownDefense) activeSiege.KilledInTown++;
        siegeEnemyMeta.Remove(e);
        siegeHitTimers.Remove(e);
    }

    void TickSiege()
    {
        if (activeSiege == null) return;
        var k = Keyboard.current;

        float dt = Time.deltaTime;
        TickSiegeWall(dt); // it goes on falling behind the report
        if (activeSiege.Phase == SiegePhase.Finished)
        {
            if (k != null && (k.lKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                ToGuild();
            return;
        }

        SpawnSiegeReturns(activeSiege.Tick(BossGuild, dt));
        int aliveEnemies = 0;
        var toBreach = new List<ArenaEnemy>();

        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (!e || !e.Alive || e.Ally) continue;
            aliveEnemies++;
            if (!siegeEnemyMeta.TryGetValue(e, out var meta)) continue;

            // Knocked down, in the air or stunned it goes nowhere and breaks nothing.
            bool engaged = SiegeDefenderNear(e.transform.position) || !e.OnItsFeet;
            e.SiegeHeading = null;

            if (activeSiege.Phase == SiegePhase.GateDefense)
            {
                // Engaged closely by a defender -> stay in normal combat; otherwise push the gate / breach line.
                if (!engaged)
                {
                    if (!activeSiege.GateBroken && e.transform.position.z > SiegeGateZ + 0.8f)
                    {
                        Vector3 pos = e.transform.position;
                        Vector3 dir = (new Vector3(0f, pos.y, SiegeGateZ + 0.5f) - pos).normalized;
                        e.transform.position = pos + dir * (SiegeEnemyMoveSpeed * dt);
                        e.SiegeHeading = dir;
                    }
                    else if (!activeSiege.GateBroken)
                    {
                        e.SiegeHeading = Vector3.back;
                        float t = (siegeHitTimers.TryGetValue(e, out float prev) ? prev : 0f) - dt;
                        if (t <= 0f)
                        {
                            t = 1.6f;
                            float dmg = meta.IsBoss ? 48f : (meta.Elite != EliteKind.None ? 28f : 16f);
                            activeSiege.DamageGate(dmg);
                            Fx?.ElementalReactionBurst(new Vector3(e.transform.position.x, 1.2f, SiegeGateZ), ElementalReactionKind.Overload, 0.7f);
                            if (activeSiege.GateBroken)
                            {
                                Banner(Loc.T("¡EL PORTÓN HA CAÍDO!", "THE GATE HAS FALLEN!"), 3.0f);
                                Fx?.OverflowHorn();
                            }
                        }
                        siegeHitTimers[e] = t;
                    }
                    else
                    {
                        Vector3 pos = e.transform.position;
                        pos.z -= SiegeEnemyMoveSpeed * 1.15f * dt;
                        e.transform.position = pos;
                        e.SiegeHeading = Vector3.back;
                        if (pos.z <= -(Half - e.Radius) + SiegeBreachReach)
                            toBreach.Add(e);
                    }
                }
            }
            else if (activeSiege.Phase == SiegePhase.TownDefense && siegeHouses.Count > 0)
            {
                if (!engaged)
                {
                    SiegeHouseNode nearest = siegeHouses[0];
                    float bestSq = (nearest.Position - e.transform.position).sqrMagnitude;
                    for (int h = 1; h < siegeHouses.Count; h++)
                    {
                        float sq = (siegeHouses[h].Position - e.transform.position).sqrMagnitude;
                        if (sq < bestSq) { bestSq = sq; nearest = siegeHouses[h]; }
                    }
                    e.SiegeHeading = nearest.Position - e.transform.position;
                    if (bestSq > 6.5f)
                    {
                        Vector3 dir = (nearest.Position - e.transform.position).normalized;
                        e.transform.position += dir * (SiegeEnemyMoveSpeed * dt);
                    }
                    else
                    {
                        float t = (siegeHitTimers.TryGetValue(e, out float prev) ? prev : 0f) - dt;
                        if (t <= 0f)
                        {
                            t = 1.8f;
                            activeSiege.RecordPropertyHit(meta.PropertyDamagePerHit, nearest.OwnerName);
                            Fx?.ElementalReactionBurst(nearest.Position + Vector3.up * 1.4f, ElementalReactionKind.Overload, 0.8f);
                        }
                        siegeHitTimers[e] = t;
                    }
                }
            }
        }

        // Process enemies that crossed the invisible breach line.
        for (int i = 0; i < toBreach.Count; i++)
        {
            var e = toBreach[i];
            if (siegeEnemyMeta.TryGetValue(e, out var meta))
                activeSiege.RecordBreach(meta);
            siegeEnemyMeta.Remove(e);
            siegeHitTimers.Remove(e);
            Enemies.Remove(e);
            Destroy(e.gameObject);
            aliveEnemies--;
            PushLootFeed(Loc.T("¡Un invasor cruzó al pueblo!", "An invader breached into town!"),
                Loc.T($"Infiltrados: {activeSiege.BreachedEnemies.Count}", $"Breached: {activeSiege.BreachedEnemies.Count}"));
        }

        // Player fallen check.
        if (Player && !Player.Alive)
        {
            if (activeSiege.Phase == SiegePhase.GateDefense)
            {
                var remaining = new List<SiegeEnemyEntry>(siegeEnemyMeta.Values);
                ClearEnemiesForPhaseSwap();
                activeSiege.AdvanceToTownPhase(remaining);
                StartTownPhase();
                return;
            }
            activeSiege.Defeated = true;
            activeSiege.Conclude();
            Banner(Loc.T("¡LA CIUDAD HA CAÍDO! Pulsa [L] para volver.", "THE TOWN FELL! Press [L] to return."), 5f);
            return;
        }

        // Wave / Phase progression.
        aliveEnemies = AdmitSiegeEnemies(aliveEnemies);
        if (aliveEnemies == 0)
        {
            if (!activeSiege.Queue.Empty)
            {
                siegeWaveDelay += dt;
                if (siegeWaveDelay < SiegeWaveDelay) return;
                siegeWaveDelay = 0f;
                if (activeSiege.Queue.TryNextWave(aliveEnemies)) AnnounceSiegeWave();
            }
            else if (activeSiege.Phase == SiegePhase.GateDefense)
            {
                if (activeSiege.BreachedEnemies.Count > 0)
                {
                    activeSiege.AdvanceToTownPhase();
                    StartTownPhase();
                }
                else
                {
                    activeSiege.Conclude();
                    GuildSfx.PlayGachaChime(Rarity.Legendary);
                    Banner(Loc.T("¡VICTORIA PERFECTA EN MURALLAS! Pulsa [L] para volver.", "PERFECT WALL VICTORY! Press [L] to return."), 5f);
                }
            }
            else if (activeSiege.Phase == SiegePhase.TownDefense)
            {
                activeSiege.Conclude();
                GuildSfx.PlayGachaChime(Rarity.Rare);
                Banner(Loc.T("¡PUEBLO DEFENDIDO! Pulsa [L] para volver al gremio.", "TOWN DEFENDED! Press [L] to return."), 5f);
            }
        }
    }

    void ClearEnemiesForPhaseSwap()
    {
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            if (Enemies[i] && !Enemies[i].Ally)
                Destroy(Enemies[i].gameObject);
        }
        Enemies.RemoveAll(e => !e || !e.Ally);
        siegeEnemyMeta.Clear();
        siegeHitTimers.Clear();
    }

    void StartTownPhase()
    {
        BuildSiegeTownHouses();
        if (Player)
        {
            // Fallen at the gate: Heal does nothing on the dead, so the player gets up whole in the plaza.
            if (Player.Alive) Player.Heal(Player.MaxHealth);
            else Player.Restore(TownPlaza, 0f);
            Player.Teleport(TownPlaza);
        }
        siegeArrivals = 0;
        AdmitSiegeEnemies(standing: 0);
        Banner(Loc.T($"FASE 2: ¡DEFENSA DE LA CIUDAD! ({activeSiege.BreachedEnemies.Count} infiltrados)",
                     $"PHASE 2: TOWN DEFENSE! ({activeSiege.BreachedEnemies.Count} breached)"), 3.5f);
        Fx?.OverflowHorn();
    }

    static string RetreatHint => Loc.T("[K] Retirarse (cuenta como derrota) · [Esc] Pausa", "[K] Retreat (counts as a defeat) · [Esc] Pause");

    string DefendersLine => Loc.T($"Defensores en pie: {SiegeDefenders}", $"Defenders standing: {SiegeDefenders}");

    Rect SiegeWindow
    {
        get
        {
            float s = UiTheme.Scale, w = 390f * s;
            return new Rect((Screen.width - w) * 0.5f, 12f * s, w, (activeSiege?.Phase == SiegePhase.Finished ? 210f : 118f) * s);
        }
    }

    void DrawSiegeHud()
    {
        if (activeSiege == null) return;
        float s = UiTheme.Scale;
        var box = SiegeWindow;
        HudKit.Window(box, HudKit.Danger);
        float pad = 12f * s, x = box.x + pad, y = box.y + pad, iw = box.width - pad * 2f;

        if (activeSiege.Phase == SiegePhase.GateDefense)
        {
            GUI.Label(new Rect(x, y, iw, 22f * s),
                Loc.T($"ASEDIO · FASE 1 (PORTÓN) · Oleada {activeSiege.Queue.WaveNumber}/{activeSiege.Queue.TotalWaves}",
                      $"SIEGE · PHASE 1 (GATE) · Wave {activeSiege.Queue.WaveNumber}/{activeSiege.Queue.TotalWaves}"), UiTheme.WindowTitle);
            y += 24f * s;
            string gateStr = activeSiege.WallLevel <= 0
                ? Loc.T("Sin muralla (abierto)", "No wall (open)")
                : Loc.T($"Portón: {activeSiege.GateHp:0}/{activeSiege.GateMaxHp:0} HP", $"Gate: {activeSiege.GateHp:0}/{activeSiege.GateMaxHp:0} HP");
            GUI.Label(new Rect(x, y, iw, 20f * s), $"{gateStr} · {DefendersLine}", UiTheme.WindowSmall);
            y += 22f * s;
            GUI.Label(new Rect(x, y, iw, 20f * s),
                Loc.T($"Infiltrados en pueblo: {activeSiege.BreachedEnemies.Count} · Bajas: {activeSiege.KilledAtGate} · Faltan: {activeSiege.Queue.Waiting}",
                      $"Breached into town: {activeSiege.BreachedEnemies.Count} · Killed: {activeSiege.KilledAtGate} · To come: {activeSiege.Queue.Waiting}"), UiTheme.WindowSmall);
            y += 22f * s;
            GUI.Label(new Rect(x, y, iw, 20f * s), RetreatHint, UiTheme.WindowSmall);
        }
        else if (activeSiege.Phase == SiegePhase.TownDefense)
        {
            GUI.Label(new Rect(x, y, iw, 22f * s),
                Loc.T($"ASEDIO · FASE 2 (CIUDAD) · Oleada {activeSiege.Queue.WaveNumber}/{activeSiege.Queue.TotalWaves}", $"SIEGE · PHASE 2 (TOWN) · Wave {activeSiege.Queue.WaveNumber}/{activeSiege.Queue.TotalWaves}"), UiTheme.WindowTitle);
            y += 24f * s;
            GUI.Label(new Rect(x, y, iw, 20f * s), $"{DefendersLine} · {Loc.T("Faltan", "To come")}: {activeSiege.Queue.Waiting}", UiTheme.WindowSmall);
            y += 22f * s;
            GUI.Label(new Rect(x, y, iw, 20f * s),
                Loc.T($"Daño a propiedad: {activeSiege.PropertyDamageCopper}c · Casas afectadas: {activeSiege.DamagedHomeOwners.Count}",
                      $"Property damage: {activeSiege.PropertyDamageCopper}c · Homes hit: {activeSiege.DamagedHomeOwners.Count}"), UiTheme.WindowSmall);
            y += 22f * s;
            GUI.Label(new Rect(x, y, iw, 20f * s), RetreatHint, UiTheme.WindowSmall);
        }
        else
        {
            GUI.Label(new Rect(x, y, iw, 26f * s),
                activeSiege.Defeated
                    ? Loc.T("PARTE DE ASEDIO · DERROTA", "SIEGE REPORT · DEFEAT")
                    : (activeSiege.PerfectGateDefense
                        ? Loc.T("PARTE DE ASEDIO · VICTORIA PERFECTA", "SIEGE REPORT · PERFECT VICTORY")
                        : Loc.T("PARTE DE ASEDIO · VICTORIA", "SIEGE REPORT · VICTORY")), UiTheme.WindowTitle);
            y += 30f * s;
            string prize = activeSiege.Defeated
                ? Loc.T($"Reputación: -{SiegeSession.DefeatReputationLoss}", $"Reputation: -{SiegeSession.DefeatReputationLoss}")
                : Loc.T($"Recompensa: +{activeSiege.RewardCopper}c · +{activeSiege.RewardReputation} Rep · +{activeSiege.RewardShardCount} Fragmentos",
                        $"Reward: +{activeSiege.RewardCopper}c · +{activeSiege.RewardReputation} Rep · +{activeSiege.RewardShardCount} Shards");
            GUI.Label(new Rect(x, y, iw, 110f * s),
                Loc.T($"Detenidos en portón: {activeSiege.KilledAtGate}\nAbatidos en pueblo: {activeSiege.KilledInTown}\nFactura reparaciones: {activeSiege.GuildRepairCost}c\n{prize}\n\n[L] Volver al Gremio (Modo Descanso)",
                      $"Stopped at gate: {activeSiege.KilledAtGate}\nCleared in town: {activeSiege.KilledInTown}\nRepair bill: {activeSiege.GuildRepairCost}c\n{prize}\n\n[L] Return to Guild (Rest Mode)"), UiTheme.WindowSmall);
        }
    }
}
using System;
using System.Collections.Generic;
using Stopwatch = System.Diagnostics.Stopwatch;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;

public sealed partial class ArenaBootstrap
{
    sealed class CavePropEntry
    {
        public int ChamberId;
        public DungeonRoom Room;
        public Vector3 Position;
        public GameObject Root;
        public Transform ChestLid;
        public Transform CoreOrb;
        public Light CampfireLight;
        public bool Used;
    }

    sealed class FlowEntry
    {
        public (int X, int Z) Cell;
        public float NextBuildAt;
        public CaveFlow Flow;
    }

    sealed class DripEmitter
    {
        public AudioSource Source;
        public float NextDripAt;
        public System.Random Rng;
    }

    sealed class CaveVeinCellEntry
    {
        public CaveVein Vein;
        public int VeinIndex;
        public int CellIndex;
        public int CellX;
        public int CellZ;
        public Vector3 WallSpot;
        public Vector3 WallNormal;
        public Vector3 WalkableSpot;
        public GameObject VisualRoot;
        public bool Mined;
    }

    public sealed class DroppedTorchEntry
    {
        public GameObject Root;
        public Light Light;
        public float Phase;
        public float RemainingSeconds;
        public Vector3 Velocity;
        public bool Settled;
        public bool BurnedOut;
    }

    public CaveMap Cave { get; private set; }
    public float LastCaveBuildSeconds { get; private set; }
    public bool PlayerTorchLit { get; private set; }
    public Light PlayerTorchLight => playerTorchLight;
    public IReadOnlyList<DroppedTorchEntry> DroppedTorchesForTest => droppedTorches;
    public float PlayerTorchRemainingSeconds =>
        BossGuild != null && BossGear != null ? BossGear.OffHandTorchFuel : (testTorchEquipped ? testTorchFuel : 0f);
    public bool HasActiveTorchInHand =>
        BossGuild != null && BossGear != null ? (BossGear.OffHand != null && BossGear.OffHand.IsTorch && BossGear.OffHand.Fuel > 0f)
        : (testTorchEquipped && testTorchFuel > 0f);
    public IReadOnlyList<GameObject> CaveFeatureVisualsForTest => caveFeatureVisuals;
    public GameObject CaveRootForTest => caveRoot;
    public IReadOnlyList<GameObject> CaveRockPropsForTest => caveRockPropRoots;
    // Real gathering level and experience: handed over from the guild plus what was earned mining in this outing.
    public int PlayerGatheringExperience => BossGatheringExperience + sessionGatheringExperience;
    public int PlayerGatheringLevel => GatheringRules.LevelFromExperience(PlayerGatheringExperience);
    public bool IsMining => miningVeinCell != null;
    public bool Gathering => IsMining || activeFellPropIndex >= 0;
    public float MineProgress => miningVeinCell != null && mineDuration > 0f ? Mathf.Clamp01(mineHoldTime / mineDuration) : 0f;
    public float MineRemainingSeconds => miningVeinCell != null ? Mathf.Max(0f, mineDuration - mineHoldTime) : 0f;
    public CaveOre? MiningOre => miningVeinCell?.Vein?.Ore;
    public int CaveVeinCellCountForTest => caveVeinCells.Count;

    readonly List<CavePropEntry> caveProps = new List<CavePropEntry>();
    readonly List<CaveVeinCellEntry> caveVeinCells = new List<CaveVeinCellEntry>();
    readonly List<GameObject> caveFeatureVisuals = new List<GameObject>();
    readonly List<GameObject> caveRockPropRoots = new List<GameObject>();
    readonly List<(Vector3 pos, Renderer[] renderers, bool visible)> caveRockCullEntries = new List<(Vector3, Renderer[], bool)>();
    readonly List<GameObject> secretDoorVisuals = new List<GameObject>();
    readonly List<(ArenaEnemy ally, Light light, float phase)> companionTorches = new List<(ArenaEnemy, Light, float)>();
    readonly List<(ArenaEnemy ally, GameObject prop)> companionTorchProps = new List<(ArenaEnemy, GameObject)>();
    readonly List<DroppedTorchEntry> droppedTorches = new List<DroppedTorchEntry>();
    readonly List<DripEmitter> dripEmitters = new List<DripEmitter>();
    const float CaveBridgeTop = 0.05f; // m: a narrow bridge's top, over the dry floor's y = 0
    readonly Dictionary<(int cx0, int cz0), GameObject> caveChunks = new Dictionary<(int, int), GameObject>();
    readonly Dictionary<ArenaEnemy, FlowEntry> targetFlows = new Dictionary<ArenaEnemy, FlowEntry>();
    readonly Dictionary<ArenaEnemy, FlowEntry> investigateFlows = new Dictionary<ArenaEnemy, FlowEntry>();
    FlowEntry playerFlow;
    GameObject caveRoot, caveVeinsRoot, playerTorchRoot;
    Light playerTorchLight;
    float playerTorchPhase;
    bool testTorchEquipped;
    float testTorchFuel;
    Mesh veinOutcropMesh;
    CaveVeinCellEntry miningVeinCell;
    Vector3 mineStartPos;
    float mineHoldTime, mineDuration, nextPickSoundAt;
    bool mineNeedsRelease;
    int mineSwingsCompleted;
    int sessionGatheringExperience;
    Material[] caveFloorMats;
    Material caveWaterMat, caveWallMat, caveCeilMat;

    void BeginCaveOuting(Outing outing)
    {
        if (!OutingUsesCave) return;
        ClearCaveVisualsAndState();
        ControlsHelpOpen = false;
        Cave = CaveGenerator.Generate(OutingPlan, outing.Seed);
        BuildCave(Cave);

        var (ex, ez) = Cave.CellToWorld(Cave.Entrance.X, Cave.Entrance.Z);
        var entrancePos = new Vector3(ex, 0, ez);
        var face = Cave.EntranceFacing;
        float entranceYaw = (face.X != 0 || face.Z != 0) ? Mathf.Atan2(face.X, face.Z) * Mathf.Rad2Deg : 0f;
        var forward = Quaternion.Euler(0, entranceYaw, 0) * Vector3.forward;
        var side = Quaternion.Euler(0, entranceYaw, 0) * Vector3.right;

        Player.PlaceAt(entrancePos, entranceYaw);
        int livingCount = 0;
        for (int i = 0; i < Party.Length; i++)
            if (Party[i] && Party[i].Alive) livingCount++;
        int livingIndex = 0;
        for (int i = 0; i < Party.Length; i++)
        {
            var c = Party[i];
            if (!c) continue;
            if (c.Alive)
            {
                var spot = Clamp(CompanionSpot(entrancePos, side, forward, livingIndex++, livingCount), 0.6f);
                c.PlaceAt(spot, entranceYaw);
            }
            else
            {
                c.gameObject.SetActive(false);
            }
        }

        SetupCaveTorches(outing.Seed);
        UpdateCaveRockPropCulling();
        if (Fx)
        {
            Fx.StartCaveAmbience(CaveTuningGame.CaveAmbienceVolume);
            if (Player) Fx.StartAmbientMotes(Player.transform, cave: true);
        }
        SpawnCaveContents();
        OutingGateOpen = false;
        outingState = OutingState.RoomActive;
        AnnounceDungeon();
    }

    void ClearCaveVisualsAndState()
    {
        if (caveRoot) Destroy(caveRoot);
        ClearCaveTorches();
        if (Fx && Fx.CaveAmbiencePlaying) Fx.StopCaveAmbience();
        if (Fx) Fx.StopAmbientMotes();
        caveRoot = null;
        caveVeinsRoot = null;
        secretHoldTime = 0f;
        miningVeinCell = null;
        mineHoldTime = 0f;
        mineDuration = 0f;
        nextPickSoundAt = 0f;
        mineNeedsRelease = false;
        mineSwingsCompleted = 0;
        sessionGatheringExperience = 0;
        caveProps.Clear();
        ClearLivingDungeonNodes();
        caveVeinCells.Clear();
        caveFeatureVisuals.Clear();
        caveRockPropRoots.Clear();
        caveRockCullEntries.Clear();
        caveWallLayout = null;
        secretDoorVisuals.Clear();
        dripEmitters.Clear();
        caveChunks.Clear();
        targetFlows.Clear();
        investigateFlows.Clear();
        playerFlow = null;
    }

    void ClearCaveTorches()
    {
        if (playerTorchLight) playerTorchLight.enabled = false;
        if (playerTorchRoot) Destroy(playerTorchRoot);
        for (int i = 0; i < companionTorches.Count; i++)
            if (companionTorches[i].light)
            {
                companionTorches[i].light.enabled = false;
                Destroy(companionTorches[i].light.gameObject);
            }
        for (int i = 0; i < companionTorchProps.Count; i++)
            if (companionTorchProps[i].prop) Destroy(companionTorchProps[i].prop);
        for (int i = 0; i < droppedTorches.Count; i++)
            if (droppedTorches[i].Root) Destroy(droppedTorches[i].Root);
        playerTorchRoot = null;
        playerTorchLight = null;
        PlayerTorchLit = false;
        testTorchEquipped = false;
        testTorchFuel = 0f;
        if (Player && Player.Rig) Player.Rig.TorchHeld = false;
        companionTorches.Clear();
        companionTorchProps.Clear();
        droppedTorches.Clear();
    }

    // A torch thrown down stays where it was thrown: the forest keeps its own while the party is in the crypt, and the crypt its own.
    readonly List<DroppedTorchEntry> forestTorches = new List<DroppedTorchEntry>(), cryptTorches = new List<DroppedTorchEntry>();

    void LeaveTorches(List<DroppedTorchEntry> place)
    {
        foreach (var t in droppedTorches)
            if (t.Root)
            {
                t.Root.SetActive(false);
                place.Add(t);
            }
        droppedTorches.Clear();
    }

    void FindTorches(List<DroppedTorchEntry> place)
    {
        foreach (var t in place)
            if (t.Root)
            {
                t.Root.SetActive(true);
                droppedTorches.Add(t);
            }
        place.Clear();
    }

    void SetupCaveTorches(int seed)
    {
        ClearCaveTorches();
        if (BossGuild != null && BossGear != null)
        {
            if (BossGear.OffHand != null && BossGear.OffHand.IsTorch && BossGear.OffHand.Fuel > 0f)
                PlayerTorchLit = true;
            else if (BossGear.OffHand == null && BossGear.CanHoldTorchInOffHand && BossGear.EquipTorchFromBackpack())
                PlayerTorchLit = true;
            else
                PlayerTorchLit = false;
        }
        else
        {
            testTorchEquipped = true;
            testTorchFuel = ShowcaseTuning.TorchBurnSeconds;
            PlayerTorchLit = true;
        }
        if (Player && Player.Rig) Player.Rig.TorchHeld = PlayerTorchLit && HasActiveTorchInHand;
        playerTorchPhase = (seed & 0xff) * 0.13f;
        playerTorchRoot = new GameObject("AntorchaJugador");
        playerTorchRoot.transform.SetParent(Player.transform, false);
        playerTorchRoot.transform.localPosition = new Vector3(
            CaveTuningGame.PlayerTorchOffsetX,
            CaveTuningGame.PlayerTorchHeight - 0.9f, // Player.transform sits at CharacterController centre (y = 0.9m)
            CaveTuningGame.PlayerTorchOffsetZ);
        playerTorchLight = playerTorchRoot.AddComponent<Light>();
        playerTorchLight.type = LightType.Point;
        playerTorchLight.color = CaveTuningGame.TorchColor;
        playerTorchLight.range = CaveTuningGame.TorchRange;
        playerTorchLight.intensity = CaveTuningGame.TorchIntensity;
        playerTorchLight.shadows = LightShadows.None;
        playerTorchLight.enabled = PlayerTorchLit;

        for (int i = 0; i < Party.Length; i++)
        {
            var ally = Party[i];
            if (!ally || !outingCompanions.TryGetValue(ally, out var adv) || !adv.HasTorch) continue;
            if (adv.OffHand != null || adv.MainHand?.Hands == Handedness.TwoHanded) continue;
            var torchGo = new GameObject("AntorchaAliado");
            torchGo.transform.SetParent(ally.transform, false);
            torchGo.transform.localPosition = new Vector3(0f, CaveTuningGame.CompanionTorchHeight, CaveTuningGame.CompanionTorchOffsetZ);
            var light = torchGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = CaveTuningGame.TorchColor;
            light.range = CaveTuningGame.CompanionTorchRange;
            light.intensity = CaveTuningGame.CompanionTorchIntensity;
            light.shadows = LightShadows.None;
            light.enabled = ally.Alive && ally.gameObject.activeSelf;
            companionTorches.Add((ally, light, ((ally.Spec.Seed + i * 37) & 0xff) * 0.17f));
        }
    }

    void EnsureCompanionTorchProps()
    {
        if (companionTorchProps.Count == companionTorches.Count) return;
        for (int i = companionTorchProps.Count; i < companionTorches.Count; i++)
        {
            var ally = companionTorches[i].ally;
            if (!ally) continue;
            var fig = ally.GetComponentInChildren<AdventurerFigure>();
            var hand = fig ? fig.Hand(1) : null;
            var prop = Furniture.BuildHandheldTorch("AntorchaAliadoProp", 0.85f);
            if (hand)
            {
                prop.transform.SetParent(hand, false);
                prop.transform.localPosition = Vector3.zero;
                prop.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
            }
            else
            {
                prop.transform.SetParent(ally.transform, false);
                prop.transform.localPosition = new Vector3(-0.28f, 1.35f, 0.25f);
                prop.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            }
            foreach (var r in prop.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            companionTorchProps.Add((ally, prop));
        }
    }

    static bool CompanionTorchActive(ArenaEnemy ally)
    {
        if (!ally || !ally.Alive || !ally.gameObject.activeSelf) return false;
        if (ally.Foe != null && ally.Foe.Alive) return false;
        return ally.State == EnemyState.Spawning || ally.State == EnemyState.Engage;
    }

    void UpdateCompanionTorchState()
    {
        bool held = PlayerTorchLit && HasActiveTorchInHand;
        if (Player && Player.Rig && Player.Rig.TorchHeld != held)
            Player.Rig.TorchHeld = held;
        EnsureCompanionTorchProps();
        for (int i = 0; i < companionTorches.Count; i++)
        {
            var (ally, light, phase) = companionTorches[i];
            if (!light) continue;
            bool on = CompanionTorchActive(ally);
            light.enabled = on;
            if (on) light.intensity = CaveTuningGame.CompanionTorchIntensity * TorchFlicker(phase);
        }
        for (int i = 0; i < companionTorchProps.Count; i++)
        {
            var (ally, prop) = companionTorchProps[i];
            if (!prop) continue;
            bool on = CompanionTorchActive(ally);
            if (prop.activeSelf != on) prop.SetActive(on);
        }
    }

    void SyncPlayerTorchFromGear(bool hadTorchBefore = true)
    {
        if (BossGuild == null || BossGear == null) return;
        bool hasTorch = HasActiveTorchInHand;
        if (!hasTorch) PlayerTorchLit = false;
        else if (!hadTorchBefore && !PlayerTorchLit && Cave != null && (!InForestOuting || ForestIsNight)) PlayerTorchLit = true;
        if (playerTorchLight) playerTorchLight.enabled = PlayerTorchLit && hasTorch;
        if (Player && Player.Rig) Player.Rig.TorchHeld = PlayerTorchLit && hasTorch;
    }

    public void TogglePlayerTorch()
    {
        if (Cave == null || (InForestOuting && !ForestIsNight)) return;
        if (BossGuild != null && BossGear != null)
        {
            if (!HasActiveTorchInHand)
            {
                if (BossGear.EquipTorchFromBackpack())
                {
                    Player?.EquipBoss(BossGear);
                    PlayerTorchLit = true;
                    if (playerTorchLight) playerTorchLight.enabled = true;
                    if (Player && Player.Rig) Player.Rig.TorchHeld = true;
                    Note("Antorcha equipada y encendida");
                    return;
                }
                PlayerTorchLit = false;
                if (playerTorchLight) playerTorchLight.enabled = false;
                if (Player && Player.Rig) Player.Rig.TorchHeld = false;
                Note(BossGear.CountResource(ShowcaseTuning.TorchId) > 0
                    ? "Libera la mano secundaria para equipar una antorcha"
                    : "No llevas antorchas");
                return;
            }
        }
        else if (!HasActiveTorchInHand)
        {
            PlayerTorchLit = false;
            Note("Sin antorcha");
            return;
        }
        PlayerTorchLit = !PlayerTorchLit;
        if (playerTorchLight) playerTorchLight.enabled = PlayerTorchLit;
        if (Player && Player.Rig) Player.Rig.TorchHeld = PlayerTorchLit;
        Note(PlayerTorchLit ? "Antorcha encendida" : "Antorcha apagada");
    }

    const float TorchThrowSpeed = 5.2f;
    const float TorchThrowUp = 2.0f;
    const float TorchThrowGravity = 14f;
    const float TorchFloorY = 0.06f;

    public bool ThrowPlayerTorch()
    {
        if (Cave == null || (InForestOuting && !ForestIsNight) || !Player || !HasActiveTorchInHand) return false;
        float remaining = BossGuild != null && BossGear != null
            ? BossGear.ConsumeOffHandTorch()
            : testTorchFuel;
        if (BossGuild != null && BossGear != null) Player.EquipBoss(BossGear);
        else { testTorchEquipped = false; testTorchFuel = 0f; }

        if (remaining <= 0f) return false;
        PlayerTorchLit = false;
        if (playerTorchLight) playerTorchLight.enabled = false;
        if (Player.Rig) Player.Rig.TorchHeld = false;

        Vector3 forward = Player.View ? Player.View.transform.forward : Player.Forward;
        Vector3 start = Player.transform.position + Vector3.up * 0.45f + Player.Forward * 0.45f;
        var root = Furniture.BuildHandheldTorch("AntorchaSuelo", 1f);
        root.transform.position = start;
        root.transform.rotation = Quaternion.Euler(35f, Player.transform.eulerAngles.y, 0f);
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        var light = root.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = CaveTuningGame.TorchColor;
        light.range = CaveTuningGame.TorchRange;
        light.intensity = CaveTuningGame.TorchIntensity;
        light.shadows = LightShadows.None;

        droppedTorches.Add(new DroppedTorchEntry
        {
            Root = root,
            Light = light,
            Phase = droppedTorches.Count * 1.13f,
            RemainingSeconds = remaining,
            Velocity = forward.normalized * TorchThrowSpeed + Vector3.up * TorchThrowUp,
            Settled = false,
            BurnedOut = false,
        });
        Note("Lanzas la antorcha al suelo");
        return true;
    }

    public int NearestDroppedTorch()
    {
        if (Cave == null || !Player || droppedTorches.Count == 0) return -1;
        int best = -1;
        float bestSq = ForestGameTuning.PickupInteractRange * ForestGameTuning.PickupInteractRange;
        Vector3 p = Player.transform.position;
        for (int i = 0; i < droppedTorches.Count; i++)
        {
            var entry = droppedTorches[i];
            if (entry.BurnedOut || !entry.Root) continue;
            float sq = FlatDistanceSq(p, entry.Root.transform.position);
            if (sq <= bestSq && HasClearLine(p, entry.Root.transform.position))
            {
                bestSq = sq;
                best = i;
            }
        }
        return best;
    }

    static float FlatDistanceSq(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    public bool PickupDroppedTorch(int index)
    {
        if (index < 0 || index >= droppedTorches.Count) return false;
        var entry = droppedTorches[index];
        if (entry.BurnedOut || !entry.Root) return false;
        float fuel = entry.RemainingSeconds;
        if (BossGuild != null && BossGear != null)
        {
            if (BossGear.EquipTorchDirect(fuel))
            {
                Player?.EquipBoss(BossGear);
                PlayerTorchLit = true;
                if (playerTorchLight) playerTorchLight.enabled = true;
                if (Player && Player.Rig) Player.Rig.TorchHeld = true;
            }
            else if (!BossGear.TryAddToBackpack(GearItem.OfTorch(fuel)))
            {
                Note("Mochila llena: no puedes guardar la antorcha");
                return false;
            }
        }
        else
        {
            testTorchEquipped = true;
            testTorchFuel = fuel;
            PlayerTorchLit = true;
            if (playerTorchLight) playerTorchLight.enabled = true;
            if (Player && Player.Rig) Player.Rig.TorchHeld = true;
        }
        Destroy(entry.Root);
        droppedTorches.RemoveAt(index);
        Note("Recoges la antorcha");
        return true;
    }

    void UpdateTorchesBurnAndGround(float dt)
    {
        if (PlayerTorchLit && HasActiveTorchInHand && dt > 0f)
        {
            bool burnedOut;
            if (BossGuild != null && BossGear != null)
                burnedOut = BossGear.DrainOffHandTorch(dt);
            else
            {
                testTorchFuel = Mathf.Max(0f, testTorchFuel - dt);
                burnedOut = testTorchFuel <= 0f;
                if (burnedOut) testTorchEquipped = false;
            }
            if (burnedOut)
            {
                PlayerTorchLit = false;
                if (playerTorchLight) playerTorchLight.enabled = false;
                if (Player && Player.Rig) Player.Rig.TorchHeld = false;
                if (BossGuild != null && BossGear != null) Player?.EquipBoss(BossGear);
                if (inventoryHost && inventoryHost.InventoryMenuShown) inventoryHost.MarkInventoryPreviewDirty();
                Note("Tu antorcha se agotó");
            }
        }

        for (int i = droppedTorches.Count - 1; i >= 0; i--)
        {
            var t = droppedTorches[i];
            if (!t.Root) { droppedTorches.RemoveAt(i); continue; }
            if (!t.Settled && dt > 0f)
            {
                t.Velocity.y -= TorchThrowGravity * dt;
                Vector3 pos = t.Root.transform.position;
                Vector3 nextX = pos + new Vector3(t.Velocity.x * dt, 0f, 0f);
                var (nx, nz) = Cave.WorldToCell(nextX.x, pos.z);
                if (Cave.Walkable(nx, nz)) pos.x = nextX.x;
                else t.Velocity.x = 0f;

                Vector3 nextZ = pos + new Vector3(0f, 0f, t.Velocity.z * dt);
                var (zx, zz) = Cave.WorldToCell(pos.x, nextZ.z);
                if (Cave.Walkable(zx, zz)) pos.z = nextZ.z;
                else t.Velocity.z = 0f;

                pos.y += t.Velocity.y * dt;
                float floor = GroundY(pos.x, pos.z) + TorchFloorY; // a meadow is not flat
                if (pos.y <= floor)
                {
                    pos.y = floor;
                    t.Velocity = Vector3.zero;
                    t.Settled = true;
                    t.Root.transform.rotation = Quaternion.Euler(72f, t.Root.transform.eulerAngles.y, 0f);
                }
                t.Root.transform.position = pos;
            }
            if (!t.BurnedOut && dt > 0f)
            {
                t.RemainingSeconds = Mathf.Max(0f, t.RemainingSeconds - dt);
                if (t.RemainingSeconds <= 0f)
                {
                    t.BurnedOut = true;
                    if (t.Light) t.Light.enabled = false;
                    Destroy(t.Root);
                    droppedTorches.RemoveAt(i);
                    Note("Una antorcha del suelo se agotó");
                    continue;
                }
            }
            if (t.Light && t.Light.enabled)
                t.Light.intensity = CaveTuningGame.TorchIntensity * Mathf.Clamp01(t.RemainingSeconds / 15f + 0.15f) * TorchFlicker(t.Phase);
        }

        if (playerTorchLight)
        {
            bool lit = PlayerTorchLit && HasActiveTorchInHand;
            playerTorchLight.enabled = lit;
            if (lit)
                playerTorchLight.intensity = CaveTuningGame.TorchIntensity * Mathf.Clamp01(PlayerTorchRemainingSeconds / 15f + 0.15f) * TorchFlicker(playerTorchPhase);
        }
        UpdateCompanionTorchState();
    }

    public bool CompanionTorchLit(ArenaEnemy ally)
    {
        if (Cave == null || !ally || !ally.Alive) return false;
        for (int i = 0; i < companionTorches.Count; i++)
            if (companionTorches[i].ally == ally)
                return companionTorches[i].light && companionTorches[i].light.enabled;
        return false;
    }

    public bool IsLitByTorchOrCampfire(Vector3 worldPos)
    {
        if (Cave == null || (InForestOuting && !ForestIsNight)) return true;
        if (PlayerTorchLit && HasActiveTorchInHand && Player && FlatDistance(Player.transform.position, worldPos) <= CaveTuningGame.TorchRange
            && HasClearSight(Player.transform.position, worldPos))
            return true;
        for (int i = 0; i < droppedTorches.Count; i++)
        {
            var t = droppedTorches[i];
            if (!t.BurnedOut && t.Root && t.Light && t.Light.enabled
                && FlatDistance(t.Root.transform.position, worldPos) <= CaveTuningGame.TorchRange
                && HasClearSight(t.Root.transform.position + Vector3.up * 0.35f, worldPos))
                return true;
        }
        for (int i = 0; i < companionTorches.Count; i++)
        {
            var (ally, light, _) = companionTorches[i];
            if (ally && ally.Alive && light && light.enabled
                && FlatDistance(ally.transform.position, worldPos) <= CaveTuningGame.CompanionTorchRange
                && HasClearSight(ally.transform.position, worldPos))
                return true;
        }
        for (int i = 0; i < caveProps.Count; i++)
        {
            var p = caveProps[i];
            if (p.CampfireLight && p.CampfireLight.enabled && p.CampfireLight.intensity > 0f
                && FlatDistance(p.Position, worldPos) <= p.CampfireLight.range
                && HasClearSight(p.Position, worldPos))
                return true;
        }
        if (IsLitByCryptLight(worldPos))
            return true;
        return false;
    }

    public float SightLightFactorAt(Vector3 targetPos, bool carriesLitTorch)
    {
        if (Cave == null || CaveFullyLitForTest || (InForestOuting && !ForestIsNight)) return 1f;
        if (carriesLitTorch || IsLitByTorchOrCampfire(targetPos)) return 1f;
        return SenseTuning.DarkSightFactor;
    }

    void SpawnCaveContents()
    {
        int compensationChamberId = CaveEncounters.CompensationChamber(Cave);
        for (int i = 0; i < Cave.Chambers.Count; i++)
        {
            var ch = Cave.Chambers[i];
            DungeonRoom room = null;
            if (ch.Secret)
            {
                if (ch.SecretIndex >= 0 && ch.SecretIndex < OutingPlan.Secrets.Count)
                    room = OutingPlan.Secrets[ch.SecretIndex];
            }
            else if (ch.PlanRoom >= 0 && ch.PlanRoom < OutingPlan.Rooms.Count)
            {
                room = OutingPlan.Rooms[ch.PlanRoom];
            }
            if (room == null) continue;

            var (wx, wz) = Cave.CellToWorld(ch.X, ch.Z);
            var centre = new Vector3(wx, FloorSurfaceHeight(Cave, wx, wz), wz);

            if (room.Enemies.Count > 0 && (room.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss || ch.Secret))
                SpawnCaveChamberEnemies(ch, room, ch.Id == compensationChamberId);

            switch (room.Kind)
            {
                case DungeonRoomKind.Safe:
                {
                    var (root, light) = BuildCampfireProp(centre);
                    root.transform.SetParent(caveRoot.transform, true);
                    caveProps.Add(new CavePropEntry { ChamberId = ch.Id, Room = room, Position = centre, Root = root, CampfireLight = light });
                    SpawnCaveShrine(centre, ch.Id, caveRoot.transform);
                    break;
                }
                case DungeonRoomKind.Chest:
                {
                    var (root, lid) = BuildChestProp(centre, room.Loot?.Rarity ?? Rarity.Common);
                    root.transform.SetParent(caveRoot.transform, true);
                    caveProps.Add(new CavePropEntry { ChamberId = ch.Id, Room = room, Position = centre, Root = root, ChestLid = lid });
                    break;
                }
                case DungeonRoomKind.Core:
                {
                    var (root, orb) = BuildCoreProp(centre);
                    root.transform.SetParent(caveRoot.transform, true);
                    caveProps.Add(new CavePropEntry { ChamberId = ch.Id, Room = room, Position = centre, Root = root, CoreOrb = orb });
                    SpawnLockedBossChest(centre, ch.Id, caveRoot.transform);
                    break;
                }
            }
        }
        PopulateCaveTraps(Cave, caveRoot.transform);
    }

    void SpawnCaveChamberEnemies(CaveChamber ch, DungeonRoom room, bool isCompensation = false)
    {
        var openCells = new List<Vector3>();
        var edgeCells = new List<Vector3>();
        for (int z = 0; z < Cave.Height; z++)
        {
            for (int x = 0; x < Cave.Width; x++)
            {
                if (!Cave.Walkable(x, z) || Cave.ChamberAt(x, z) != ch.Id) continue;
                var (wx, wz) = Cave.CellToWorld(x, z);
                var p = new Vector3(wx, 0, wz);
                bool interior = Cave.Walkable(x - 1, z) && Cave.Walkable(x + 1, z) && Cave.Walkable(x, z - 1) && Cave.Walkable(x, z + 1);
                if (interior) openCells.Add(p);
                else edgeCells.Add(p);
            }
        }

        var roomRng = new System.Random(unchecked(ActiveOuting.Seed * 397 ^ (ch.Id * 7919 + 13)));
        Shuffle(openCells, roomRng);
        Shuffle(edgeCells, roomRng);
        var candidates = new List<Vector3>(openCells.Count + edgeCells.Count);
        candidates.AddRange(openCells);
        candidates.AddRange(edgeCells);

        IReadOnlyList<EnemySpec> specs = room.Enemies;
        List<Vector3>[] groupCandidates = null;
        if (ch.Giant)
        {
            specs = CaveEncounters.GiantCavernEnemies(room.Enemies, roomRng);
            int groups = roomRng.Next(CaveEncounters.GiantMinGroups, CaveEncounters.GiantMaxGroups + 1);
            var centres = CaveEncounters.GiantGroupCentres(Cave, ch, groups, roomRng);
            if (centres.Count > 0)
            {
                float maxRadiusWorld = CaveEncounters.GiantGroupRadiusCells * Cave.CellSize;
                float maxRadiusSq = maxRadiusWorld * maxRadiusWorld;
                groupCandidates = new List<Vector3>[centres.Count];
                for (int g = 0; g < centres.Count; g++)
                {
                    var (gx, gz) = Cave.CellToWorld(centres[g].X, centres[g].Z);
                    var list = new List<Vector3>();
                    for (int c = 0; c < candidates.Count; c++)
                    {
                        var cand = candidates[c];
                        float dx = cand.x - gx;
                        float dz = cand.z - gz;
                        if (dx * dx + dz * dz <= maxRadiusSq)
                            list.Add(cand);
                    }
                    groupCandidates[g] = list;
                }
            }
        }
        else if (isCompensation)
        {
            var trimmed = new List<EnemySpec>(room.Enemies);
            int toRemove = CaveEncounters.CompensationRemoved;
            for (int i = trimmed.Count - 1; i >= 0 && toRemove > 0 && trimmed.Count > 1; i--)
            {
                if (CaveEncounters.IsPlainMinion(trimmed[i]))
                {
                    trimmed.RemoveAt(i);
                    toRemove--;
                }
            }
            specs = trimmed;
        }

        var (cx, cz) = Cave.CellToWorld(ch.X, ch.Z);
        var chamberCentre = Clamp(new Vector3(cx, 0, cz), 0.6f);
        var spots = new List<Vector3>(specs.Count);

        for (int i = 0; i < specs.Count; i++)
        {
            var spec = specs[i];
            Vector3 spot;
            if (room.Kind == DungeonRoomKind.Boss && spec.IsBoss)
            {
                spot = chamberCentre;
            }
            else if (groupCandidates != null)
            {
                var groupPool = groupCandidates[i % groupCandidates.Length];
                spot = PickCaveEnemySpotWithSpread(groupPool, spots)
                    ?? PickCaveEnemySpotWithSpread(candidates, spots)
                    ?? chamberCentre;
            }
            else
            {
                spot = PickCaveEnemySpotWithSpread(candidates, spots)
                    ?? chamberCentre;
            }
            spots.Add(spot);
            float yaw = (float)(roomRng.NextDouble() * 360.0);
            var e = Spawn(spec, spot, yaw: yaw);
            e.SetDormant(ch.Id);
        }
    }

    static Vector3? PickCaveEnemySpotWithSpread(List<Vector3> candidates, List<Vector3> used) =>
        PickCaveEnemySpot(candidates, used, CaveTuningGame.MinEnemySpawnSpread)
        ?? PickCaveEnemySpot(candidates, used, 1.1f)
        ?? PickCaveEnemySpot(candidates, used, 0.2f);

    static Vector3? PickCaveEnemySpot(List<Vector3> candidates, List<Vector3> used, float minSpread)
    {
        float minSq = minSpread * minSpread;
        for (int i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            bool ok = true;
            for (int j = 0; j < used.Count; j++)
            {
                if ((used[j] - c).sqrMagnitude < minSq) { ok = false; break; }
            }
            if (ok) return c;
        }
        return null;
    }

    static void Shuffle<T>(List<T> list, System.Random r)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = r.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // Builds the walkable cave geometry in chunks of at most 32x32 cells: textured undulating floor/rubble skirt, sloped water bed and smooth surface, 9-ring organic walls, arched/domed roofs, features, rock props, veins, and secret doors.
    // shortcut: the cave is walked flat at y = 0; upgrade when slopes are built.
    void BuildCave(CaveMap map)
    {
        if (!OutingUsesCave || map == null) return;
        var sw = Stopwatch.StartNew();

        caveRoot = new GameObject("Cueva");

        ApplyCaveLighting();
        foreach (var l in FindObjectsByType<Light>())
            if (l.type == LightType.Directional) l.enabled = false;

        InitCaveMaterials();
        caveWallLayout = BuildCaveWallLayout(map);

        int chunkSize = CaveTuningGame.CaveMeshChunkSize;
        for (int cz0 = 0; cz0 < map.Height; cz0 += chunkSize)
        {
            int cz1 = Math.Min(map.Height, cz0 + chunkSize);
            for (int cx0 = 0; cx0 < map.Width; cx0 += chunkSize)
            {
                int cx1 = Math.Min(map.Width, cx0 + chunkSize);
                BuildCaveChunk(map, cx0, cz0, cx1, cz1);
            }
        }

        BuildCaveFeatures(map);
        BuildCaveVeins(map);
        BuildCaveSecretDoors(map);

        sw.Stop();
        LastCaveBuildSeconds = (float)sw.Elapsed.TotalSeconds;
    }

    // Called every frame (whatever else touched the lighting is put back), so each setting is written only when it differs.
    void ApplyCaveLighting()
    {
        if (RenderSettings.ambientMode != AmbientMode.Flat) RenderSettings.ambientMode = AmbientMode.Flat;
        bool lit = CaveFullyLitForTest;
        if (RenderSettings.fog == lit) RenderSettings.fog = !lit;
        var ambient = lit ? CaveTuningGame.TemporaryAmbientColor
            : PlayerTorchLit || !playerTorchLight ? CaveTuningGame.CaveDarkAmbient : CaveTuningGame.CaveTorchOffAmbient;
        if (RenderSettings.ambientLight != ambient) RenderSettings.ambientLight = ambient;
        if (lit) return;
        if (RenderSettings.fogMode != FogMode.ExponentialSquared) RenderSettings.fogMode = FogMode.ExponentialSquared;
        if (RenderSettings.fogColor != CaveTuningGame.CaveFogColor) RenderSettings.fogColor = CaveTuningGame.CaveFogColor;
        if (RenderSettings.fogDensity != CaveTuningGame.CaveFogDensity) RenderSettings.fogDensity = CaveTuningGame.CaveFogDensity;
    }

    static readonly string[] BiomeMeshPrefixes = { "Suelo", "Hongos", "Cristal", "Musgo", "Escombros", "SueloParche" };

    void RebuildCaveChunksForCells(IReadOnlyList<(int X, int Z)> cells)
    {
        if (Cave == null || !caveRoot || cells == null || cells.Count == 0) return;
        caveWallLayout = BuildCaveWallLayout(Cave);
        int cs = CaveTuningGame.CaveMeshChunkSize;
        var dirty = new HashSet<(int cx0, int cz0)>();
        void Mark(int gx, int gz)
        {
            if (!Cave.InBounds(gx, gz)) return;
            dirty.Add(((gx / cs) * cs, (gz / cs) * cs));
        }
        for (int i = 0; i < cells.Count; i++)
        {
            var (x, z) = cells[i];
            for (int dz = -2; dz <= 2; dz++)
            for (int dx = -2; dx <= 2; dx++)
                Mark(x + dx, z + dz);
        }
        foreach (var (cx0, cz0) in dirty)
        {
            if (caveChunks.TryGetValue((cx0, cz0), out var oldChunk) && oldChunk)
                Destroy(oldChunk);
            int cx1 = Math.Min(Cave.Width, cx0 + cs);
            int cz1 = Math.Min(Cave.Height, cz0 + cs);
            BuildCaveChunk(Cave, cx0, cz0, cx1, cz1);
        }
    }

    void AttachCaveMesh(string name, Mesh mesh, Material mat, OwnedMeshes owned, Transform parent)
    {
        owned.Meshes.Add(mesh);
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- Procedural cave features, ore veins, and secret doors ----------

    void BuildCaveFeatures(CaveMap map)
    {
        if (!OutingUsesCave || map == null || !caveRoot) return;
        var featuresRoot = new GameObject("Rasgos");
        featuresRoot.transform.SetParent(caveRoot.transform, false);
        var featuresOwned = featuresRoot.AddComponent<OwnedMeshes>();

        var rockFinish = new Finish(caveWallMat, CaveTuningGame.RockTextureMetres);
        var wetRockFinish = new Finish(caveWetWallMat, CaveTuningGame.RockTextureMetres);
        var darkRockFinish = new Finish(caveCeilMat, CaveTuningGame.RockTextureMetres);
        var boneFinish = Furniture.Plain(new Color(0.84f, 0.80f, 0.70f), 0f, 0.35f);
        var wetDiscFinish = Furniture.Plain(new Color(0.11f, 0.24f, 0.35f), 0f, 0.94f);
        var rippleFinish = Furniture.Plain(new Color(0.24f, 0.42f, 0.56f), 0f, 0.90f);
        var trapMarkFinish = new Finish(caveCeilMat, CaveTuningGame.RockTextureMetres);
        var puzzleMarkFinish = Furniture.Plain(new Color(0.24f, 0.34f, 0.44f), 0f, 0.30f);
        var secretHintFinish = new Finish(caveFloorMats[(int)CaveFloorSlot.Rubble], CaveTuningGame.FloorTextureMetres);
        var webMat = MaterialFor(new Color(0.82f, 0.82f, 0.80f), 0f, Color.black, true, null, 0.1f);

        int remainingFallenFeatures = 0;
        for (int i = 0; i < map.Features.Count; i++)
            if (map.Features[i].Kind == CaveFeatureKind.FallenRocks) remainingFallenFeatures++;

        string[] dryRockModels = { "rock_07", "rock_09" };
        string[] wetRockModels = { "rock_07", "rock_09", "rock_moss_set_01", "rock_moss_set_02" };

        for (int i = 0; i < map.Features.Count; i++)
        {
            var f = map.Features[i];
            var (fx, fz) = map.CellToWorld(f.X, f.Z);
            var cellRng = new System.Random(unchecked(map.Seed * 911 + i * 7919 + (int)f.Kind * 31));

            if (f.Kind == CaveFeatureKind.Alcove)
            {
                var empty = new GameObject($"Rasgo_{i}_Alcove");
                empty.transform.SetParent(featuresRoot.transform, false);
                empty.transform.position = new Vector3(fx, 0f, fz);
                caveFeatureVisuals.Add(empty);
                continue;
            }

            if (f.Kind == CaveFeatureKind.Webs)
            {
                var webGo = BuildWebFeature(map, f, i, webMat, featuresOwned);
                webGo.transform.SetParent(featuresRoot.transform, false);
                caveFeatureVisuals.Add(webGo);
                continue;
            }

            var cells = f.Cells.Count > 0 ? f.Cells : new List<(int X, int Z)> { (f.X, f.Z) };

            if (f.Kind == CaveFeatureKind.FallenRocks)
            {
                remainingFallenFeatures--;
                var rockGroup = new GameObject($"Rasgo_{i}_FallenRocks");
                rockGroup.transform.SetParent(featuresRoot.transform, false);
                rockGroup.transform.position = new Vector3(fx, 0f, fz);

                int spawned = 0;
                int softLimit = CaveTuningGame.RockPropsPerCaveMax - CaveTuningGame.BouldersPerCaveMax - remainingFallenFeatures;
                for (int c = 0; c < cells.Count; c++)
                {
                    var (cx, cz) = cells[c];
                    var (wx, wz) = map.CellToWorld(cx, cz);
                    bool isWetOrMoss = (caveWallLayout != null && map.InBounds(cx, cz) && caveWallLayout.WetCells[cz * map.Width + cx]) ||
                                       map.Biome(cx, cz) == CaveBiome.Moss;
                    string[] pool = isWetOrMoss ? wetRockModels : dryRockModels;

                    int countForCell = spawned == 0 ? 2 : 1;
                    for (int r = 0; r < countForCell; r++)
                    {
                        if (spawned > 0 && caveRockPropRoots.Count >= softLimit - 8) break;
                        if (caveRockPropRoots.Count >= softLimit) break;

                        Vector2? chosenXZ = null;
                        float baseAng = (float)(cellRng.NextDouble() * Math.PI * 2.0);
                        for (int attempt = 0; attempt < 6; attempt++)
                        {
                            float ang = baseAng + attempt * 1.05f;
                            float dist = CaveTuningGame.RockPropMinCentreClearance + 0.04f + (float)cellRng.NextDouble() * 0.16f;
                            Vector2 cand = new Vector2(wx + Mathf.Cos(ang) * dist, wz + Mathf.Sin(ang) * dist);
                            if (IsSafeFromWalkableCellCentres(map, cand, CaveTuningGame.RockPropMinCentreClearance))
                            {
                                chosenXZ = cand;
                                break;
                            }
                        }
                        if (!chosenXZ.HasValue) continue;

                        float yBase = FloorSurfaceHeight(map, chosenXZ.Value.x, chosenXZ.Value.y);
                        string modelId = pool[cellRng.Next(pool.Length)];
                        float size = Mathf.Lerp(CaveTuningGame.FallenRockMinScale, CaveTuningGame.FallenRockMaxScale, (float)cellRng.NextDouble());
                        float yaw = (float)cellRng.NextDouble() * 360f;
                        float tx = ((float)cellRng.NextDouble() - 0.5f) * 18f;
                        float tz = ((float)cellRng.NextDouble() - 0.5f) * 18f;
                        if (TrySpawnScannedRockProp(modelId, new Vector3(chosenXZ.Value.x, 0f, chosenXZ.Value.y), yBase, size, yaw, tx, tz, false, rockGroup.transform))
                            spawned++;
                    }
                }

                if (spawned == 0)
                {
                    var fallbackKit = new FurnitureKit(unchecked(map.Seed + i * 131), null);
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        for (int r = 0; r < 3; r++)
                        {
                            float ang = r * 2.1f + (float)cellRng.NextDouble() * 0.8f;
                            float dist = 0.28f + (float)cellRng.NextDouble() * 0.14f;
                            float sx = 0.18f + (float)cellRng.NextDouble() * 0.20f;
                            float sy = 0.09f + (float)cellRng.NextDouble() * 0.12f;
                            float sz = 0.18f + (float)cellRng.NextDouble() * 0.20f;
                            float rx = wx + Mathf.Cos(ang) * dist;
                            float rz = wz + Mathf.Sin(ang) * dist;
                            float ry = FloorSurfaceHeight(map, rx, rz);
                            fallbackKit.Ball(r % 2 == 0 ? rockFinish : darkRockFinish,
                                new Vector3(rx - fx, ry + sy * 0.35f, rz - fz),
                                new Vector3(sx, sy, sz));
                        }
                    }
                    var fallbackGo = fallbackKit.Build("EscombroRespaldo");
                    fallbackGo.transform.SetParent(rockGroup.transform, false);
                    foreach (var r in fallbackGo.GetComponentsInChildren<MeshRenderer>())
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    ApplyWorldRockUVs(fallbackGo, CaveTuningGame.RockTextureMetres);
                }

                caveFeatureVisuals.Add(rockGroup);
                continue;
            }

            var kit = new FurnitureKit(unchecked(map.Seed + i * 131), null);
            bool usesRockUVs = false;

            switch (f.Kind)
            {
                case CaveFeatureKind.Stalagmites:
                    usesRockUVs = true;
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        bool wet = caveWallLayout != null && map.InBounds(cx, cz) && caveWallLayout.WetCells[cz * map.Width + cx];
                        var colFinish = wet ? wetRockFinish : rockFinish;
                        float yFloor = FloorSurfaceHeight(map, wx, wz) - 0.05f;
                        float roofH = RoofSurfaceHeight(map, caveWallLayout, wx, wz);
                        // Broad central cone + flanking perimeter cones so tapered tips read around the 1m rock column.
                        float mainH = Mathf.Min(2.6f + (float)cellRng.NextDouble() * 0.9f, roofH - yFloor + 0.15f);
                        kit.Shape(colFinish, kit.Temp(Lathe(new[] { new Vector2(0.72f, 0f), new Vector2(0.40f, mainH * 0.45f), new Vector2(0.06f, mainH) }, 7, true)),
                            new Vector3(wx - fx, yFloor, wz - fz));
                        for (int s = 0; s < 3; s++)
                        {
                            float ang = s * (Mathf.PI * 2f / 3f) + (float)cellRng.NextDouble() * 0.6f;
                            float dist = 0.40f + (float)cellRng.NextDouble() * 0.14f;
                            float r = 0.22f + (float)cellRng.NextDouble() * 0.12f;
                            float h = 0.85f + (float)cellRng.NextDouble() * 0.85f;
                            float sx = wx + Mathf.Cos(ang) * dist;
                            float sz = wz + Mathf.Sin(ang) * dist;
                            float syFloor = FloorSurfaceHeight(map, sx, sz) - 0.04f;
                            kit.Shape(darkRockFinish, kit.Temp(Lathe(new[] { new Vector2(r, 0f), new Vector2(r * 0.48f, h * 0.55f), new Vector2(0f, h) }, 6, true)),
                                new Vector3(sx - fx, syFloor, sz - fz));
                        }
                    }
                    break;

                case CaveFeatureKind.Bones:
                    for (int b = 0; b < 4; b++)
                    {
                        float ang = (float)cellRng.NextDouble() * Mathf.PI * 2f;
                        float len = 0.28f + (float)cellRng.NextDouble() * 0.22f;
                        float ox = ((float)cellRng.NextDouble() - 0.5f) * 0.45f;
                        float oz = ((float)cellRng.NextDouble() - 0.5f) * 0.45f;
                        float ax = ox - Mathf.Cos(ang) * len * 0.5f, az = oz - Mathf.Sin(ang) * len * 0.5f;
                        float ex = ox + Mathf.Cos(ang) * len * 0.5f, ez = oz + Mathf.Sin(ang) * len * 0.5f;
                        var a = new Vector3(ax, FloorSurfaceHeight(map, fx + ax, fz + az) + 0.025f, az);
                        var e = new Vector3(ex, FloorSurfaceHeight(map, fx + ex, fz + ez) + 0.025f, ez);
                        kit.Rod(boneFinish, a, e, 0.022f);
                        kit.Ball(boneFinish, a, new Vector3(0.06f, 0.045f, 0.06f));
                        kit.Ball(boneFinish, e, new Vector3(0.06f, 0.045f, 0.06f));
                    }
                    kit.Ball(boneFinish, new Vector3(0.08f, FloorSurfaceHeight(map, fx + 0.08f, fz - 0.06f) + 0.06f, -0.06f), new Vector3(0.14f, 0.11f, 0.16f));
                    break;

                case CaveFeatureKind.DripPool:
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        float yBase = map.Cell(cx, cz) == CaveCell.Water
                            ? -CaveTuningGame.WaterSurfaceDrop + 0.008f
                            : FloorSurfaceHeight(map, wx, wz) + 0.012f;
                        kit.Shape(wetDiscFinish, kit.Temp(Lathe(new[] { new Vector2(0.38f, 0f), new Vector2(0.34f, 0.015f), new Vector2(0f, 0.018f) }, 16)),
                            new Vector3(wx - fx, yBase, wz - fz));
                        kit.Shape(rippleFinish, kit.Temp(Ring(0.24f, 0.01f, 16)),
                            new Vector3(wx - fx, yBase + 0.016f, wz - fz), new Vector3(90f, 0f, 0f));
                    }
                    break;

                case CaveFeatureKind.Ledge:
                {
                    usesRockUVs = true;
                    float hx = map.Walkable(f.X + 1, f.Z) ? map.HeightAt(f.X + 1, f.Z) - map.HeightAt(f.X, f.Z)
                        : map.Walkable(f.X - 1, f.Z) ? map.HeightAt(f.X, f.Z) - map.HeightAt(f.X - 1, f.Z) : 0f;
                    float hz = map.Walkable(f.X, f.Z + 1) ? map.HeightAt(f.X, f.Z + 1) - map.HeightAt(f.X, f.Z)
                        : map.Walkable(f.X, f.Z - 1) ? map.HeightAt(f.X, f.Z) - map.HeightAt(f.X, f.Z - 1) : 0f;
                    float stepYaw = (Mathf.Abs(hx) + Mathf.Abs(hz)) > 1e-4f ? Mathf.Atan2(hx, hz) * Mathf.Rad2Deg : 0f;
                    float yFloor = FloorSurfaceHeight(map, fx, fz);
                    kit.Push(new Vector3(0f, yFloor, 0f), stepYaw);
                    kit.Box(darkRockFinish, new Vector3(0f, 0.04f, -0.18f), new Vector3(0.92f, 0.08f, 0.42f));
                    kit.Box(rockFinish, new Vector3(0f, 0.08f, 0.20f), new Vector3(0.92f, 0.16f, 0.40f));
                    kit.Pop();
                    break;
                }

                case CaveFeatureKind.NarrowBridge:
                    usesRockUVs = true;
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        float lx = wx - fx, lz = wz - fz;
                        // A causeway of wet rock up from the pool's bed: the old flat brown slab sat 13 cm over the water,
                        // a plank in the air (FALLOS 2026-12-07 #12).
                        float bridgeH = CaveBridgeTop + CaveTuningGame.WaterBedDepth;
                        kit.Box(wetRockFinish, new Vector3(lx, CaveBridgeTop - bridgeH / 2, lz), new Vector3(0.90f, bridgeH, 0.90f));
                        if (map.Cell(cx + 1, cz) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx + 0.42f, 0.06f, lz), new Vector3(0.08f, 0.08f, 0.92f));
                        if (map.Cell(cx - 1, cz) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx - 0.42f, 0.06f, lz), new Vector3(0.08f, 0.08f, 0.92f));
                        if (map.Cell(cx, cz + 1) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx, 0.06f, lz + 0.42f), new Vector3(0.92f, 0.08f, 0.08f));
                        if (map.Cell(cx, cz - 1) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx, 0.06f, lz - 0.42f), new Vector3(0.92f, 0.08f, 0.08f));
                    }
                    break;

                case CaveFeatureKind.TrapSpot:
                    usesRockUVs = true;
                    {
                        float yFloor = FloorSurfaceHeight(map, fx, fz);
                        kit.Box(trapMarkFinish, new Vector3(0f, yFloor + 0.01f, 0f), new Vector3(0.62f, 0.016f, 0.62f));
                        kit.Box(darkRockFinish, new Vector3(0f, yFloor + 0.016f, 0f), new Vector3(0.46f, 0.016f, 0.46f));
                    }
                    break;

                case CaveFeatureKind.PuzzleSpot:
                    {
                        float yFloor = FloorSurfaceHeight(map, fx, fz);
                        kit.Shape(puzzleMarkFinish, kit.Temp(Ring(0.34f, 0.02f, 16)), new Vector3(0f, yFloor + 0.012f, 0f), new Vector3(90f, 0f, 0f));
                        kit.Box(puzzleMarkFinish, new Vector3(0f, yFloor + 0.012f, 0f), new Vector3(0.32f, 0.014f, 0.05f), new Vector3(0f, 45f, 0f));
                        kit.Box(puzzleMarkFinish, new Vector3(0f, yFloor + 0.012f, 0f), new Vector3(0.32f, 0.014f, 0.05f), new Vector3(0f, -45f, 0f));
                    }
                    break;

                case CaveFeatureKind.SecretHint:
                    usesRockUVs = true;
                    {
                        float yFloor = FloorSurfaceHeight(map, fx, fz);
                        kit.Box(secretHintFinish, new Vector3(0f, yFloor + 0.012f, 0f), new Vector3(0.76f, 0.024f, 0.68f), new Vector3(0f, (float)cellRng.NextDouble() * 40f - 20f, 0f));
                        kit.Ball(darkRockFinish, new Vector3(0.18f, yFloor + 0.03f, -0.14f), new Vector3(0.16f, 0.06f, 0.14f));
                    }
                    break;
            }

            var go = kit.Build($"Rasgo_{i}_{f.Kind}");
            go.transform.SetParent(featuresRoot.transform, false);
            go.transform.position = new Vector3(fx, 0f, fz);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;
            if (usesRockUVs)
                ApplyWorldRockUVs(go, CaveTuningGame.RockTextureMetres);

            if (f.Kind == CaveFeatureKind.DripPool && Fx && Fx.DripClip)
            {
                var src = go.AddComponent<AudioSource>();
                src.clip = Fx.DripClip;
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.minDistance = 1f;
                src.maxDistance = CaveTuningGame.DripAudibleRange;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.volume = CaveTuningGame.DripVolume * GameAudio.AmbienceScale;
                float firstDelay = (float)cellRng.NextDouble() * CaveTuningGame.DripMaxInterval;
                dripEmitters.Add(new DripEmitter { Source = src, NextDripAt = Time.time + firstDelay, Rng = cellRng });
            }

            caveFeatureVisuals.Add(go);
        }

        BuildCaveBreakdownRubbleAndBoulders(map, featuresRoot.transform);
    }

    GameObject BuildWebFeature(CaveMap map, CaveFeature f, int index, Material webMat, OwnedMeshes owned)
    {
        var (fx, fz) = map.CellToWorld(f.X, f.Z);
        float half = map.CellSize * 0.5f;
        int rockDx = 1, rockDz = 1;
        if (map.Cell(f.X + 1, f.Z) == CaveCell.Rock) rockDx = 1;
        else if (map.Cell(f.X - 1, f.Z) == CaveCell.Rock) rockDx = -1;
        if (map.Cell(f.X, f.Z + 1) == CaveCell.Rock) rockDz = 1;
        else if (map.Cell(f.X, f.Z - 1) == CaveCell.Rock) rockDz = -1;

        Vector2 faceN = new Vector2(-rockDx, -rockDz).normalized;
        float wallTopY = WallTopHeightAt(map, fx + rockDx * half, fz + rockDz * half);
        float lowY = Mathf.Min(1.38f, wallTopY - 0.25f);
        Vector3 refWall = new Vector3(fx + rockDx * half, lowY, fz + rockDz * half);
        ProjectOntoDisplacedWall(refWall, faceN, lowY, out var hitLow, out _);
        float roofY = RoofSurfaceHeight(map, caveWallLayout, hitLow.x, hitLow.z);
        float topY = Mathf.Max(lowY + 0.25f, Mathf.Min(wallTopY, roofY) - 0.08f);
        ProjectOntoDisplacedWall(refWall, faceN, topY, out var hitTop, out _);

        var mb = new MeshBuilder();
        var anchor = new Vector3(hitTop.x - fx, topY, hitTop.z - fz);
        float edgeAX = fx - rockDx * half * 0.55f;
        float edgeBZ = fz - rockDz * half * 0.55f;
        var edgeA = new Vector3(edgeAX - fx, RoofSurfaceHeight(map, caveWallLayout, edgeAX, hitTop.z) - 0.16f, hitTop.z - fz);
        var edgeB = new Vector3(hitTop.x - fx, RoofSurfaceHeight(map, caveWallLayout, hitTop.x, edgeBZ) - 0.16f, edgeBZ - fz);
        var edgeDown = new Vector3(hitLow.x - fx, lowY - 0.04f, hitLow.z - fz);

        void Strand(Vector3 p, Vector3 q, float w)
        {
            var perp = Vector3.Cross((q - p).normalized, Vector3.up);
            if (perp.sqrMagnitude < 1e-4f) perp = Vector3.right;
            perp = perp.normalized * w;
            int v0 = mb.Add(p - perp);
            int v1 = mb.Add(p + perp);
            int v2 = mb.Add(q + perp);
            int v3 = mb.Add(q - perp);
            mb.Quad(v0, v1, v2, v3);
        }

        const int Spokes = 5;
        var tips = new Vector3[Spokes];
        for (int s = 0; s < Spokes; s++)
        {
            float t = s / (float)(Spokes - 1);
            var across = Vector3.Lerp(edgeA, edgeB, t);
            tips[s] = Vector3.Lerp(across, edgeDown, 0.35f * Mathf.Sin(t * Mathf.PI));
            Strand(anchor, tips[s], 0.012f);
        }
        for (int ring = 1; ring <= 3; ring++)
        {
            float r = ring / 3.5f;
            for (int s = 0; s + 1 < Spokes; s++)
                Strand(Vector3.Lerp(anchor, tips[s], r), Vector3.Lerp(anchor, tips[s + 1], r), 0.009f);
        }

        var mesh = mb.Build($"Telarana_{index}", true);
        owned.Meshes.Add(mesh);
        var go = new GameObject($"Rasgo_{index}_Webs", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.position = new Vector3(fx, 0f, fz);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = webMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    Mesh GetVeinOutcropMesh()
    {
        if (veinOutcropMesh) return veinOutcropMesh;
        float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
        Vector3[] v =
        {
            new Vector3(-1f,  phi, 0f).normalized, new Vector3( 1f,  phi, 0f).normalized,
            new Vector3(-1f, -phi, 0f).normalized, new Vector3( 1f, -phi, 0f).normalized,
            new Vector3(0f, -1f,  phi).normalized, new Vector3(0f,  1f,  phi).normalized,
            new Vector3(0f, -1f, -phi).normalized, new Vector3(0f,  1f, -phi).normalized,
            new Vector3( phi, 0f, -1f).normalized, new Vector3( phi, 0f,  1f).normalized,
            new Vector3(-phi, 0f, -1f).normalized, new Vector3(-phi, 0f,  1f).normalized,
        };
        int[] idx =
        {
            0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
            1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
            3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
            4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1,
        };
        var mb = new MeshBuilder();
        for (int i = 0; i < v.Length; i++) mb.Add(v[i] * 0.5f);
        for (int i = 0; i < idx.Length; i += 3)
        {
            int a = idx[i], b = idx[i + 1], c = idx[i + 2];
            Vector3 cross = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            Vector3 outward = v[a] + v[b] + v[c];
            if (Vector3.Dot(cross, outward) < 0f) mb.Tri(a, c, b);
            else mb.Tri(a, b, c);
        }
        veinOutcropMesh = mb.Build("RocaVeta", flat: true);
        return veinOutcropMesh;
    }

    static GameObject AddOutcropPiece(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 localScale, Vector3 localEuler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    void BuildCaveVeins(CaveMap map)
    {
        caveVeinCells.Clear();
        caveVeinsRoot = null;
        if (!OutingUsesCave || map == null || !caveRoot || map.Veins.Count == 0) return;

        caveVeinsRoot = new GameObject("Vetas");
        caveVeinsRoot.transform.SetParent(caveRoot.transform, false);

        var outcropMesh = GetVeinOutcropMesh();
        var rockMat = MaterialFor(CaveTuningGame.VeinOutcropRockColor, 0f, Color.black, false, Furniture.Plaster, CaveTuningGame.RockSmoothness);
        var copperMat = MaterialFor(CaveTuningGame.CopperOreColor, 0.72f, CaveTuningGame.CopperOreColor * CaveTuningGame.VeinOreSpeckleEmission, false, Furniture.Plaster, 0.80f);
        var ironMat = MaterialFor(CaveTuningGame.IronOreColor, 0.78f, CaveTuningGame.IronOreColor * CaveTuningGame.VeinOreSpeckleEmission, false, Furniture.Plaster, 0.82f);
        var coalMat = MaterialFor(CaveTuningGame.CoalOreColor, 0.20f, CaveTuningGame.CoalGlintColor * CaveTuningGame.VeinCoalSpeckleEmission, false, Furniture.Plaster, 0.65f);

        float half = map.CellSize * 0.5f;
        (int dx, int dz)[] card = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        for (int i = 0; i < map.Veins.Count; i++)
        {
            var v = map.Veins[i];
            if (v.Ore == CaveOre.None) continue;
            var oreMat = v.Ore switch
            {
                CaveOre.Copper => copperMat,
                CaveOre.Iron => ironMat,
                _ => coalMat,
            };
            var vr = new System.Random(unchecked(map.Seed * 521 + i * 7919));

            for (int c = 0; c < v.Cells.Count; c++)
            {
                var (vx, vz) = v.Cells[c];
                var (wx, wz) = map.CellToWorld(vx, vz);

                // Pick the first adjacent walkable neighbour to anchor this vein cell's rock outcrop.
                int openDir = -1;
                for (int d = 0; d < card.Length; d++)
                {
                    if (map.Walkable(vx + card[d].dx, vz + card[d].dz))
                    {
                        openDir = d;
                        break;
                    }
                }
                if (openDir < 0) continue;

                int nx = vx + card[openDir].dx;
                int nz = vz + card[openDir].dz;
                var (nwx, nwz) = map.CellToWorld(nx, nz);

                Vector2 faceN = new Vector2(card[openDir].dx, card[openDir].dz);
                Vector2 tangentXZ = new Vector2(faceN.y, -faceN.x);
                float baseFaceX = wx + card[openDir].dx * half;
                float baseFaceZ = wz + card[openDir].dz * half;
                float maxY = Mathf.Max(CaveTuningGame.VeinOutcropHeightMin + 0.25f,
                    Mathf.Min(CaveTuningGame.VeinOutcropHeightMax, WallTopHeightAt(map, baseFaceX, baseFaceZ) - 0.30f));

                float lx = ((float)vr.NextDouble() - 0.5f) * 0.34f;
                float ly = Mathf.Lerp(CaveTuningGame.VeinOutcropHeightMin, maxY, (float)vr.NextDouble());
                Vector3 refPos = new Vector3(baseFaceX + tangentXZ.x * lx, ly, baseFaceZ + tangentXZ.y * lx);

                ProjectOntoDisplacedWall(refPos, faceN, ly, out var hitPos, out var hitN);
                Vector3 wallNormal = new Vector3(hitN.x, 0f, hitN.y).normalized;
                if (wallNormal.sqrMagnitude < 1e-4f) wallNormal = new Vector3(faceN.x, 0f, faceN.y).normalized;
                float yawFace = Mathf.Atan2(wallNormal.x, wallNormal.z) * Mathf.Rad2Deg;
                Vector3 wallSpot = hitPos + wallNormal * (CaveTuningGame.VeinOutcropDepth * 0.25f);

                var cellGo = new GameObject($"Veta_{i}_{c}_{v.Ore}");
                cellGo.transform.SetParent(caveVeinsRoot.transform, false);
                cellGo.transform.SetPositionAndRotation(wallSpot, Quaternion.Euler(0f, yawFace, 0f));

                float wScale = CaveTuningGame.VeinOutcropWidth * Mathf.Lerp(0.86f, 1.14f, (float)vr.NextDouble());
                float hScale = CaveTuningGame.VeinOutcropHeight * Mathf.Lerp(0.86f, 1.14f, (float)vr.NextDouble());
                float dScale = CaveTuningGame.VeinOutcropDepth * Mathf.Lerp(0.88f, 1.12f, (float)vr.NextDouble());

                // Main squashed rock outcrop lump + two merged shoulder lumps.
                AddOutcropPiece(cellGo.transform, "RocaPrincipal", outcropMesh, rockMat,
                    Vector3.zero,
                    new Vector3(wScale, hScale, dScale),
                    new Vector3(((float)vr.NextDouble() - 0.5f) * 18f, ((float)vr.NextDouble() - 0.5f) * 20f, ((float)vr.NextDouble() - 0.5f) * 22f));

                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? -1f : 1f;
                    float sub = CaveTuningGame.VeinSecondaryLumpScale * Mathf.Lerp(0.85f, 1.15f, (float)vr.NextDouble());
                    Vector3 offset = new Vector3(
                        side * wScale * Mathf.Lerp(0.28f, 0.42f, (float)vr.NextDouble()),
                        ((float)vr.NextDouble() - 0.5f) * hScale * 0.42f,
                        -dScale * 0.08f);
                    AddOutcropPiece(cellGo.transform, $"RocaSecundaria_{s}", outcropMesh, rockMat,
                        offset,
                        new Vector3(wScale * sub, hScale * sub, dScale * sub * 0.92f),
                        new Vector3((float)vr.NextDouble() * 35f, (float)vr.NextDouble() * 35f, (float)vr.NextDouble() * 35f));
                }

                // Small emissive ore crystal speckles embedded on the visible front of the outcrop.
                for (int k = 0; k < CaveTuningGame.VeinSpeckleCount; k++)
                {
                    float ang = (k + (float)vr.NextDouble() * 0.65f) * (Mathf.PI * 2f / CaveTuningGame.VeinSpeckleCount);
                    float rad = Mathf.Lerp(0.14f, 0.44f, (float)vr.NextDouble());
                    float sx = Mathf.Cos(ang) * wScale * rad;
                    float sy = Mathf.Sin(ang) * hScale * rad;
                    float dome = Mathf.Sqrt(Mathf.Max(0.12f, 1f - rad * rad * 2.4f));
                    float sz = dScale * 0.44f * dome;
                    float crystal = Mathf.Lerp(CaveTuningGame.VeinSpeckleSizeMin, CaveTuningGame.VeinSpeckleSizeMax, (float)vr.NextDouble());
                    AddOutcropPiece(cellGo.transform, $"VetaBrillo_{k}", outcropMesh, oreMat,
                        new Vector3(sx, sy, sz),
                        new Vector3(crystal * 0.85f, crystal * 1.25f, crystal * 0.78f),
                        new Vector3(((float)vr.NextDouble() - 0.5f) * 50f, ((float)vr.NextDouble() - 0.5f) * 50f, ((float)vr.NextDouble() - 0.5f) * 70f));
                }

                caveVeinCells.Add(new CaveVeinCellEntry
                {
                    Vein = v,
                    VeinIndex = i,
                    CellIndex = c,
                    CellX = vx,
                    CellZ = vz,
                    WallSpot = wallSpot,
                    WallNormal = wallNormal,
                    WalkableSpot = Clamp(new Vector3(nwx, 0f, nwz), ArenaPlayer.Radius),
                    VisualRoot = cellGo,
                    Mined = v.IsCellMined(vx, vz),
                });
            }
        }
    }

    void ReplaceVeinWithRubble(CaveVeinCellEntry entry)
    {
        if (entry == null) return;
        if (entry.VisualRoot) Destroy(entry.VisualRoot);
        entry.VisualRoot = null;
        entry.Mined = true;
        if (!caveVeinsRoot) return;

        var rubbleGo = new GameObject($"VetaEscombro_{entry.VeinIndex}_{entry.CellIndex}");
        rubbleGo.transform.SetParent(caveVeinsRoot.transform, false);
        Vector3 basePos = entry.WallSpot + entry.WallNormal * 0.14f;
        float floorY = Cave != null ? FloorSurfaceHeight(Cave, basePos.x, basePos.z) : 0f;
        rubbleGo.transform.position = new Vector3(basePos.x, floorY, basePos.z);

        var outcropMesh = GetVeinOutcropMesh();
        var rubbleMat = MaterialFor(CaveTuningGame.VeinRubbleRockColor, 0f, Color.black, false, Furniture.Plaster, CaveTuningGame.RockSmoothness);
        var rr = new System.Random(unchecked((Cave?.Seed ?? 1) * 911 + entry.VeinIndex * 53 + entry.CellIndex * 19));

        for (int p = 0; p < CaveTuningGame.VeinRubblePieces; p++)
        {
            float size = Mathf.Lerp(CaveTuningGame.VeinRubbleSizeMin, CaveTuningGame.VeinRubbleSizeMax, (float)rr.NextDouble());
            float ang = (p + (float)rr.NextDouble() * 0.6f) * (Mathf.PI * 2f / CaveTuningGame.VeinRubblePieces);
            float dist = Mathf.Lerp(0.03f, 0.22f, (float)rr.NextDouble());
            float h = size * Mathf.Lerp(0.55f, 0.85f, (float)rr.NextDouble());
            AddOutcropPiece(rubbleGo.transform, $"Escombro_{p}", outcropMesh, rubbleMat,
                new Vector3(Mathf.Cos(ang) * dist, h * 0.35f, Mathf.Sin(ang) * dist),
                new Vector3(size, h, size * Mathf.Lerp(0.75f, 1.15f, (float)rr.NextDouble())),
                new Vector3((float)rr.NextDouble() * 40f, (float)rr.NextDouble() * 360f, (float)rr.NextDouble() * 40f));
        }

        entry.VisualRoot = rubbleGo;
    }

    void BuildCaveSecretDoors(CaveMap map)
    {
        if (!OutingUsesCave || map == null || !caveRoot || map.SecretDoors.Count == 0) return;
        var secretsRoot = new GameObject("Secretos");
        secretsRoot.transform.SetParent(caveRoot.transform, false);
        var stoneFinish = new Finish(caveWallMat, CaveTuningGame.RockTextureMetres);
        float half = map.CellSize * 0.5f;
        (int dx, int dz)[] card = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        for (int i = 0; i < map.SecretDoors.Count; i++)
        {
            var door = map.SecretDoors[i];
            GameObject go = null;
            if (!door.IsOpen && door.Cells.Count > 0)
            {
                var (dxCell, dzCell) = door.Cells[0];
                var (wx, wz) = map.CellToWorld(dxCell, dzCell);
                int faceDx = 0, faceDz = 0;
                for (int d = 0; d < card.Length; d++)
                {
                    int nx = dxCell + card[d].dx;
                    int nz = dzCell + card[d].dz;
                    if (!map.Walkable(nx, nz)) continue;
                    if (map.ChamberAt(nx, nz) == door.HostChamberId || faceDx == 0 && faceDz == 0)
                    {
                        faceDx = card[d].dx;
                        faceDz = card[d].dz;
                        if (map.ChamberAt(nx, nz) == door.HostChamberId) break;
                    }
                }
                if (faceDx != 0 || faceDz != 0)
                {
                    Vector3 refPos = new Vector3(wx + faceDx * half, 1.15f, wz + faceDz * half);
                    ProjectOntoDisplacedWall(refPos, new Vector2(faceDx, faceDz), 1.15f, out var hitPos, out var hitN);
                    var kit = new FurnitureKit(unchecked(map.Seed + i * 71), null);
                    float yawFace = Mathf.Atan2(hitN.x, hitN.y) * Mathf.Rad2Deg;
                    kit.Push(new Vector3(hitPos.x, 0f, hitPos.z), yawFace);
                    kit.Box(stoneFinish, new Vector3(0f, 1.15f, 0.05f), new Vector3(0.46f, 0.34f, 0.16f), new Vector3(4f, -3f, 2f));
                    kit.Pop();
                    go = kit.Build($"PiedraSecreta_{i}");
                    go.transform.SetParent(secretsRoot.transform, false);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    ApplyWorldRockUVs(go, CaveTuningGame.RockTextureMetres);
                }
            }
            secretDoorVisuals.Add(go);
        }
    }

    // ---------- Cave bounds, water, flow fields, and chamber queries ----------

    static bool InsideCave(CaveMap cave, float wx, float wz, float margin)
    {
        var (cx, cz) = cave.WorldToCell(wx, wz);
        // Projectiles query with negative margin and may fly over deep water or fences (SeeOver cells).
        if (margin < 0f) return !cave.BlocksSight(cx, cz);
        if (!cave.Walkable(cx, cz)) return false;
        if (margin <= 0f) return true;

        float cell = cave.CellSize;
        float half = cell * 0.5f;
        float marginSq = margin * margin;
        int reach = Mathf.CeilToInt(margin / cell) + 1;
        for (int dz = -reach; dz <= reach; dz++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                int nx = cx + dx, nz = cz + dz;
                if (cave.Walkable(nx, nz)) continue;
                var (rx, rz) = cave.CellToWorld(nx, nz);
                float distX = Mathf.Max(0f, Mathf.Abs(wx - rx) - half);
                float distZ = Mathf.Max(0f, Mathf.Abs(wz - rz) - half);
                if (distX * distX + distZ * distZ < marginSq) return false;
            }
        }
        return true;
    }

    Vector3 ClampCave(Vector3 p, float radius, bool hasPrevious, Vector3 previous)
    {
        // Cap wall clearance below half a cell so wider enemies can traverse 1-cell squeeze passages.
        float clearance = Mathf.Clamp(radius, 0f, Cave.CellSize * CaveTuningGame.MaxWallClearanceShare);
        if (InsideCave(Cave, p.x, p.z, clearance)) return p;

        if (hasPrevious)
        {
            var tryX = new Vector3(p.x, p.y, previous.z);
            var tryZ = new Vector3(previous.x, p.y, p.z);
            bool okX = InsideCave(Cave, tryX.x, tryX.z, clearance);
            bool okZ = InsideCave(Cave, tryZ.x, tryZ.z, clearance);
            if (okX && okZ)
                return (tryX - p).sqrMagnitude <= (tryZ - p).sqrMagnitude ? tryX : tryZ;
            if (okX) return tryX;
            if (okZ) return tryZ;
        }

        var (cx, cz) = Cave.WorldToCell(p.x, p.z);
        var nearest = Cave.NearestWalkable(cx, cz, Math.Max(Cave.Width, Cave.Height));
        if (nearest == null) return p;

        var (cellX, cellZ) = Cave.CellToWorld(nearest.Value.X, nearest.Value.Z);
        float half = Cave.CellSize * 0.5f;
        float pushClear = clearance + 1e-3f;
        float x = Mathf.Clamp(p.x, cellX - half, cellX + half);
        float z = Mathf.Clamp(p.z, cellZ - half, cellZ + half);

        if (!Cave.Walkable(nearest.Value.X - 1, nearest.Value.Z)) x = Mathf.Max(x, cellX - (half - pushClear));
        if (!Cave.Walkable(nearest.Value.X + 1, nearest.Value.Z)) x = Mathf.Min(x, cellX + (half - pushClear));
        if (!Cave.Walkable(nearest.Value.X, nearest.Value.Z - 1)) z = Mathf.Max(z, cellZ - (half - pushClear));
        if (!Cave.Walkable(nearest.Value.X, nearest.Value.Z + 1)) z = Mathf.Min(z, cellZ + (half - pushClear));

        for (int dz = -1; dz <= 1; dz += 2)
        {
            for (int dx = -1; dx <= 1; dx += 2)
            {
                if (Cave.Walkable(nearest.Value.X + dx, nearest.Value.Z + dz)) continue;
                float rx = cellX + dx * half;
                float rz = cellZ + dz * half;
                float ox = x - rx, oz = z - rz;
                float dSq = ox * ox + oz * oz;
                if (dSq < pushClear * pushClear)
                {
                    if (dSq > 1e-8f)
                    {
                        float d = Mathf.Sqrt(dSq);
                        x = rx + ox / d * pushClear;
                        z = rz + oz / d * pushClear;
                    }
                    else
                    {
                        x = cellX;
                        z = cellZ;
                    }
                }
            }
        }

        var candidate = new Vector3(x, p.y, z);
        return InsideCave(Cave, candidate.x, candidate.z, clearance) ? candidate : new Vector3(cellX, p.y, cellZ);
    }

    public bool HasClearLine(Vector3 from, Vector3 to) =>
        Cave == null || CaveNav.ClearLine(Cave, from.x, from.z, to.x, to.z);

    public bool HasClearSight(Vector3 from, Vector3 to) =>
        Cave == null || CaveNav.ClearSight(Cave, from.x, from.z, to.x, to.z);

    public bool CanSpot(Vector3 observer, Vector3 target) =>
        ForestMap != null && ForestMap.Nav == Cave // the forest stays loaded, suspended, while in its crypt
            ? CaveNav.CanSpot(ForestMap, observer.x, observer.z, target.x, target.z)
            : HasClearSight(observer, target);

    public float WaterFactorAt(Vector3 position)
    {
        if (Cave == null) return 1f;
        var (cx, cz) = Cave.WorldToCell(position.x, position.z);
        return Cave.Cell(cx, cz) == CaveCell.Water ? CaveTuningGame.WaterSpeedFactor : 1f;
    }

    public CaveFlow FlowToward(ArenaEnemy target)
    {
        if (Cave == null) return null;
        if (target == null)
        {
            if (!Player) return null;
            return GetOrBuildFlow(ref playerFlow, Player.transform.position);
        }
        if (!target.Alive) return null;

        if (!targetFlows.TryGetValue(target, out var entry))
            entry = null;
        var flow = GetOrBuildFlow(ref entry, target.transform.position);
        targetFlows[target] = entry;
        return flow;
    }

    CaveFlow GetOrBuildFlow(ref FlowEntry entry, Vector3 worldPos)
    {
        var cell = Cave.WorldToCell(worldPos.x, worldPos.z);
        if (!Cave.Walkable(cell.X, cell.Z))
        {
            var snapped = Cave.NearestWalkable(cell.X, cell.Z, 4);
            if (snapped == null) return entry?.Flow;
            cell = snapped.Value;
        }

        if (entry == null)
        {
            entry = new FlowEntry
            {
                Cell = cell,
                NextBuildAt = Time.time + CaveNavTuning.RebuildSeconds,
                Flow = CaveFlow.Build(Cave, cell),
            };
        }
        else if (cell != entry.Cell && Time.time >= entry.NextBuildAt)
        {
            entry.Cell = cell;
            entry.NextBuildAt = Time.time + CaveNavTuning.RebuildSeconds;
            entry.Flow = CaveFlow.Build(Cave, cell);
        }
        return entry.Flow;
    }

    public CaveFlow FlowTowardPoint(ArenaEnemy requester, Vector3 worldPos)
    {
        if (Cave == null || requester == null) return null;
        if (!investigateFlows.TryGetValue(requester, out var entry))
            entry = null;
        var flow = GetOrBuildFlow(ref entry, worldPos);
        investigateFlows[requester] = entry;
        return flow;
    }

    public void CallOthers(ArenaEnemy caller, Vector3 intruderPos)
    {
        if (caller == null || caller.Ally || caller.Spec.IsPrey) return;
        var profile = SenseCatalog.Of(caller.Spec.Species);
        if (profile.CallsOthers == AlarmCall.None || profile.CallRange <= 0f) return;

        for (int i = 0; i < Enemies.Count; i++)
        {
            var other = Enemies[i];
            if (!other || other == caller || !other.Alive || other.Ally || other.Spec.IsPrey || !other.Dormant) continue;
            bool clearLine = HasClearSight(caller.transform.position, other.transform.position);
            float maxRange = profile.CallRange * (clearLine ? 1f : SenseTuning.RockDampening);
            float dist = FlatDistance(caller.transform.position, other.transform.position);
            if (dist > maxRange) continue;
            bool sameChamberSeen = caller.ChamberId >= 0 && other.ChamberId == caller.ChamberId && clearLine;
            other.ReceiveAlarm(intruderPos, sameChamberSeen, fromPlayer: caller.AlertedByPlayer);
        }
    }

    public void WakeChamber(int chamberId)
    {
        if (chamberId < 0) return;
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e && e.Alive && !e.Ally && !e.Spec.IsPrey && e.ChamberId == chamberId && e.Dormant)
                e.Wake(propagate: false);
        }
    }

    int CurrentCaveChamberId()
    {
        if (Cave == null || !Player) return -1;
        var (px, pz) = Cave.WorldToCell(Player.transform.position.x, Player.transform.position.z);
        return Cave.ChamberAt(px, pz);
    }

    CaveChamber CurrentCaveChamber()
    {
        int cid = CurrentCaveChamberId();
        return cid >= 0 && cid < Cave.Chambers.Count ? Cave.Chambers[cid] : null;
    }

    CavePropEntry NearestCaveProp(bool unusedOnly = true)
    {
        if (Cave == null || !Player) return null;
        CavePropEntry best = null;
        float bestDist = OutingTuning.InteractRange;
        var p = Player.transform.position;
        for (int i = 0; i < caveProps.Count; i++)
        {
            var entry = caveProps[i];
            if (unusedOnly && entry.Used) continue;
            float d = FlatDistance(p, entry.Position);
            if (d <= bestDist) { bestDist = d; best = entry; }
        }
        return best;
    }

    int NearestClosedSecretDoor()
    {
        if (Cave == null || !Player || Cave.SecretDoors.Count == 0) return -1;
        int bestIdx = -1;
        float bestDist = OutingTuning.InteractRange;
        var p = Player.transform.position;
        for (int i = 0; i < Cave.SecretDoors.Count; i++)
        {
            var door = Cave.SecretDoors[i];
            if (door.IsOpen || door.Cells.Count == 0) continue;
            for (int c = 0; c < door.Cells.Count; c++)
            {
                var (wx, wz) = Cave.CellToWorld(door.Cells[c].X, door.Cells[c].Z);
                float d = FlatDistance(p, new Vector3(wx, 0f, wz));
                if (d <= bestDist) { bestDist = d; bestIdx = i; }
            }
        }
        return bestIdx;
    }

    public bool OpenSecretForTest(int secretIndex) => InCrypt ? OpenCryptSecret(secretIndex) : OpenCaveSecret(secretIndex);

    bool OpenCaveSecret(int secretIndex)
    {
        if (Cave == null || secretIndex < 0 || secretIndex >= Cave.SecretDoors.Count) return false;
        var door = Cave.SecretDoors[secretIndex];
        if (!Cave.OpenSecret(secretIndex)) return false;

        if (secretIndex < secretDoorVisuals.Count && secretDoorVisuals[secretIndex])
        {
            Destroy(secretDoorVisuals[secretIndex]);
            secretDoorVisuals[secretIndex] = null;
        }
        RebuildCaveChunksForCells(door.Cells);
        playerFlow = null;
        targetFlows.Clear();
        investigateFlows.Clear();

        if (door.Cells.Count > 0)
        {
            var (wx, wz) = Cave.CellToWorld(door.Cells[0].X, door.Cells[0].Z);
            Floating(new Vector3(wx, 1.4f, wz), "Pasaje secreto", new Color(1f, 0.9f, 0.45f));
        }
        Note("Pasaje secreto");
        return true;
    }

    static float TorchFlicker(float phase) =>
        1f + CaveTuningGame.TorchFlickerAmplitude * (
            0.6f * Mathf.Sin(Time.time * CaveTuningGame.TorchFlickerSpeed + phase) +
            0.4f * Mathf.Sin(Time.time * (CaveTuningGame.TorchFlickerSpeed * 2.31f) + phase * 1.7f));

    void UpdateCaveOuting()
    {
        if (!OutingUsesCave || Cave == null) return;
        ApplyCaveLighting();
        UpdateCaveRockPropCulling();

        UpdateTorchesBurnAndGround(Time.deltaTime);

        for (int i = 0; i < dripEmitters.Count; i++)
        {
            var emitter = dripEmitters[i];
            if (!emitter.Source || Time.time < emitter.NextDripAt) continue;
            emitter.Source.pitch = 0.85f + (float)emitter.Rng.NextDouble() * 0.35f;
            emitter.Source.Play();
            float span = CaveTuningGame.DripMaxInterval - CaveTuningGame.DripMinInterval;
            emitter.NextDripAt = Time.time + CaveTuningGame.DripMinInterval + (float)emitter.Rng.NextDouble() * span;
        }

        for (int i = 0; i < caveProps.Count; i++)
        {
            var p = caveProps[i];
            if (p.Room.Kind == DungeonRoomKind.Core && p.CoreOrb && p.CoreOrb.gameObject.activeSelf)
            {
                float pulse = 0.38f * (1f + 0.15f * Mathf.Sin(Time.time * 4f));
                p.CoreOrb.localScale = Vector3.one * pulse;
                p.CoreOrb.localPosition = new Vector3(0, 1.58f + 0.06f * Mathf.Sin(Time.time * 2.5f), 0);
            }
        }

        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null && Player.Alive && Player.InputEnabled && CanExplore)
        {
            TickLivingDungeon();
            if (!k.eKey.isPressed) mineNeedsRelease = false;
            if (k.eKey.wasPressedThisFrame && UseLivingNode())
            {
                coreHoldTime = secretHoldTime = 0f;
                CancelCaveMining(requireRelease: true);
                return;
            }

            var near = NearestCaveProp();
            if (near != null)
            {
                secretHoldTime = 0f;
                CancelCaveMining();
                if (near.Room.Kind == DungeonRoomKind.Safe && k.eKey.wasPressedThisFrame)
                    RestAtCaveCampfire(near);
                else if (near.Room.Kind == DungeonRoomKind.Chest && k.eKey.wasPressedThisFrame)
                    OpenCaveChest(near);
                else if (near.Room.Kind == DungeonRoomKind.Core)
                {
                    // Like mining: a blow, a stagger, an attack or a cast breaks the hold.
                    if (k.eKey.isPressed && Player.Current == ArenaPlayer.Action.Idle && Player.Cast == null)
                    {
                        coreHoldTime += Time.deltaTime;
                        if (coreHoldTime >= OutingTuning.CoreTakeSeconds) TakeCaveCore(near);
                    }
                    else coreHoldTime = 0f;
                }
            }
            else
            {
                coreHoldTime = 0f;
                int doorIdx = NearestClosedSecretDoor();
                if (doorIdx >= 0)
                {
                    CancelCaveMining();
                    if (k.eKey.isPressed)
                    {
                        secretHoldTime += Time.deltaTime;
                        if (secretHoldTime >= CaveTuningGame.SecretOpenSeconds)
                        {
                            secretHoldTime = 0f;
                            OpenCaveSecret(doorIdx);
                        }
                    }
                    else
                    {
                        secretHoldTime = 0f;
                    }
                }
                else
                {
                    secretHoldTime = 0f;
                    int dropTorch = NearestDroppedTorch();
                    if (dropTorch >= 0 && k.eKey.wasPressedThisFrame)
                    {
                        CancelCaveMining();
                        PickupDroppedTorch(dropTorch);
                    }
                    else
                        UpdateCaveMining(k);
                }
            }
        }
        else
        {
            secretHoldTime = 0f;
            CancelCaveMining();
            if (k == null || !k.eKey.isPressed) mineNeedsRelease = false;
        }
    }

    CaveVeinCellEntry NearestMineableVeinCell()
    {
        if (Cave == null || !Player || caveVeinCells.Count == 0) return null;
        CaveVeinCellEntry best = null;
        float bestDist = OutingTuning.InteractRange;
        var p = Player.transform.position;
        for (int i = 0; i < caveVeinCells.Count; i++)
        {
            var entry = caveVeinCells[i];
            if (entry.Mined || entry.Vein == null || entry.Vein.IsCellMined(entry.CellX, entry.CellZ)) continue;
            float d = FlatDistance(p, entry.WallSpot);
            if (d > bestDist) continue;
            if (!HasClearLine(p, entry.WalkableSpot)) continue;
            bestDist = d;
            best = entry;
        }
        return best;
    }

    public bool TryGetVeinCellForTest(int index, out Vector3 walkableSpot, out Vector3 wallSpot, out CaveOre ore, out bool mined, out GameObject visual)
    {
        if (index >= 0 && index < caveVeinCells.Count)
        {
            var e = caveVeinCells[index];
            walkableSpot = e.WalkableSpot;
            wallSpot = e.WallSpot;
            ore = e.Vein.Ore;
            mined = e.Mined || e.Vein.IsCellMined(e.CellX, e.CellZ);
            visual = e.VisualRoot;
            return true;
        }
        walkableSpot = Vector3.zero;
        wallSpot = Vector3.zero;
        ore = CaveOre.None;
        mined = false;
        visual = null;
        return false;
    }

    public void CancelCaveMining(bool requireRelease = false, string reason = null)
    {
        CancelForestPickup(requireRelease);
        bool wasMining = miningVeinCell != null;
        miningVeinCell = null;
        mineHoldTime = 0f;
        mineDuration = 0f;
        nextPickSoundAt = 0f;
        if (requireRelease) mineNeedsRelease = true;
        if (wasMining && !string.IsNullOrEmpty(reason)) Note(reason);
    }

    // Companions do not mine for now; only the Boss uses the pickaxe.
    void UpdateCaveMining(UnityEngine.InputSystem.Keyboard k)
    {
        if (!k.eKey.isPressed)
        {
            if (miningVeinCell != null) CancelCaveMining();
            return;
        }
        if (mineNeedsRelease) return;

        if (ActiveOuting != null && !ActiveOuting.HasPickaxe)
        {
            CancelCaveMining();
            if (k.eKey.wasPressedThisFrame && NearestMineableVeinCell() != null)
            {
                Note("Necesitas un pico");
                Floating(Player.transform.position + Player.Forward * 1.1f + Vector3.up * 0.4f, "Necesitas un pico", UiTheme.WarningColor);
            }
            return;
        }

        if (Player.Current != ArenaPlayer.Action.Idle || Player.Cast != null)
        {
            CancelCaveMining(requireRelease: true);
            return;
        }

        if (miningVeinCell == null)
        {
            var target = NearestMineableVeinCell();
            if (target == null) return;
            miningVeinCell = target;
            mineStartPos = Player.transform.position;
            mineHoldTime = 0f;
            mineDuration = GatheringRules.MineSeconds(PlayerGatheringLevel);
            nextPickSoundAt = Time.time;
            swing.Restart(PlayerGatheringLevel);
        }

        if (miningVeinCell.Mined || miningVeinCell.Vein == null || miningVeinCell.Vein.IsCellMined(miningVeinCell.CellX, miningVeinCell.CellZ))
        {
            CancelCaveMining();
            return;
        }

        if (FlatDistance(Player.transform.position, mineStartPos) > CaveTuningGame.MiningCancelMoveDistance
            || FlatDistance(Player.transform.position, miningVeinCell.WallSpot) > OutingTuning.InteractRange)
        {
            CancelCaveMining(requireRelease: true, reason: "Minado cancelado");
            return;
        }

        // Mining strikes are loud enough for nearby hostiles to hear.
        Player.MarkActionNoise();
        if (Time.time >= nextPickSoundAt)
        {
            if (Fx) Fx.Pick(miningVeinCell.WallSpot);
            nextPickSoundAt = Time.time + CaveTuningGame.PickSwingIntervalSeconds;
        }

        mineHoldTime += Time.deltaTime + SwingGain(CaveTuningGame.PickSwingIntervalSeconds, mineDuration, miningVeinCell.WallSpot, () => { if (Fx) Fx.Pick(miningVeinCell.WallSpot); });
        if (mineHoldTime >= mineDuration)
            CompleteCaveMining(miningVeinCell);
    }

    void CompleteCaveMining(CaveVeinCellEntry entry)
    {
        if (entry == null || entry.Vein == null)
        {
            CancelCaveMining(requireRelease: true);
            return;
        }
        int seed = unchecked((ActiveOuting?.Seed ?? 1) * 7919 ^ (entry.VeinIndex * 397) ^ (entry.CellX * 31) ^ (entry.CellZ * 17) ^ (++mineSwingsCompleted * 101));
        var mineRng = new System.Random(seed);
        if (!GatheringRules.TryMineCell(entry.Vein, entry.CellX, entry.CellZ, mineRng, out var drop, PlayerGatheringLevel, ActiveKingdom))
        {
            CancelCaveMining(requireRelease: true);
            return;
        }

        if (drop.OreUnits > 0) OutingHaul.AddResource(drop.OreResourceId, drop.OreUnits - CarryResource(drop.OreResourceId, drop.OreUnits));
        if (drop.StoneUnits > 0) OutingHaul.AddResource(drop.StoneResourceId, drop.StoneUnits - CarryResource(drop.StoneResourceId, drop.StoneUnits));
        ReplaceVeinWithRubble(entry);
        if (Fx) Fx.Pick(entry.WallSpot);

        int levelBefore = PlayerGatheringLevel;
        int gatherXp = GatheringRules.XpForOre(entry.Vein.Ore);
        if (gatherXp > 0)
        {
            sessionGatheringExperience += gatherXp;
            if (ActiveOuting != null) PendingBossGatheringExperience += gatherXp;
        }
        int levelAfter = PlayerGatheringLevel;

        string summary = FormatMineDropNote(drop);
        if (!string.IsNullOrEmpty(summary))
        {
            Floating(entry.WallSpot + Vector3.up * 0.35f, summary, CaveTuningGame.MineDropFloaterColor);
            Note($"Minado: {summary}");
        }
        if (levelAfter > levelBefore)
        {
            string levelUpLine = $"Minero nivel {levelAfter}";
            Note(levelUpLine);
            Floating(entry.WallSpot + Vector3.up * 0.7f, levelUpLine, UiTheme.AccentColor);
            Banner(levelUpLine, 2.5f);
        }
        CancelCaveMining(requireRelease: true);
    }

    string FormatMineDropNote(MineDrop drop)
    {
        var parts = new List<string>(2);
        if (drop.OreUnits > 0) parts.Add($"+{drop.OreUnits} {ShortMineResourceName(drop.OreResourceId)}");
        if (drop.StoneUnits > 0) parts.Add($"+{drop.StoneUnits} {ShortMineResourceName(drop.StoneResourceId)}");
        return string.Join(", ", parts);
    }

    string ShortMineResourceName(string resourceId) => resourceId switch
    {
        "mineral_cobre" => "mineral de cobre",
        "mineral_hierro" => "mineral de hierro",
        "carbon" => "carbón",
        Guild.StoneId => "piedra",
        _ => narrative?.FindResource(resourceId)?.Unit ?? resourceId ?? "",
    };

    static string VeinOreDisplayName(CaveOre ore) => ore switch
    {
        CaveOre.Copper => Loc.T("veta de cobre", "copper vein"),
        CaveOre.Iron => Loc.T("veta de hierro", "iron vein"),
        CaveOre.Coal => Loc.T("veta de carbón", "coal vein"),
        _ => Loc.T("veta", "vein"),
    };

    void RestAtCaveCampfire(CavePropEntry prop)
    {
        if (prop == null || prop.Used || prop.Room.Kind != DungeonRoomKind.Safe) return;
        prop.Used = true;
        ApplyCampfireRest();
        if (prop.CampfireLight) prop.CampfireLight.intensity = 0.8f;
    }

    void OpenCaveChest(CavePropEntry prop)
    {
        if (prop == null || prop.Used || prop.Room.Kind != DungeonRoomKind.Chest) return;
        GameAudio.Play(Snd.Chest);
        prop.Used = true;
        if (prop.ChestLid) prop.ChestLid.localRotation = Quaternion.Euler(-75f, 0, 0);
        ApplyOpenChest(prop.Room);
    }

    void TakeCaveCore(CavePropEntry prop)
    {
        if (prop == null || prop.Used || OutingEnded || prop.Room.Kind != DungeonRoomKind.Core) return;
        prop.Used = true;
        if (prop.CoreOrb) prop.CoreOrb.gameObject.SetActive(false);
        ApplyTakeCore();
    }

    Vector3 FindCaveReinforceSpot(ArenaEnemy caller)
    {
        Vector3 best = caller.transform.position;
        float bestDistSq = -1f;
        var playerPos = Player.transform.position;
        int cid = caller.ChamberId;

        for (int z = 0; z < Cave.Height; z++)
        {
            for (int x = 0; x < Cave.Width; x++)
            {
                if (!Cave.Walkable(x, z)) continue;
                if (cid >= 0 && Cave.ChamberAt(x, z) != cid) continue;
                var (wx, wz) = Cave.CellToWorld(x, z);
                var cand = OnGround(wx, wz);
                float dx = cand.x - playerPos.x, dz = cand.z - playerPos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq > bestDistSq) { bestDistSq = dSq; best = cand; }
            }
        }
        return Clamp(best, 0.6f);
    }
}

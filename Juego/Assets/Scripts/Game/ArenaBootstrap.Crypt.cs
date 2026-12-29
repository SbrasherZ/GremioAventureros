using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Walkable underground crypt inside the Arena scene: reuses Cave navigation (Cave = CryptMap.Nav), clamping,
// line of sight, companions, torches (T toggles), and hold-E secret doors. Supports both Entry A (test key L
// cycling Common..Legendary) and Entry B (descending from a forest OldCrypt mausoleum while keeping the forest intact).
public sealed partial class ArenaBootstrap
{
    sealed class CryptTestRequest
    {
        public Rarity Rarity;
        public int Seed;
    }

    enum CryptFadePhase { None, FadeOut, FadeIn }
    enum CryptTransitionKind { None, EnterFromForest, ExitToForest, ExitStandalone }

    static readonly Rarity[] CryptTestRarityCycle =
    {
        Rarity.Common,
        Rarity.Uncommon,
        Rarity.Rare,
        Rarity.Epic,
        Rarity.Legendary,
    };

    static CryptTestRequest pendingCryptTest;
    static readonly Dictionary<int, HashSet<int>> openedCryptSecretsByZoneSeed = new Dictionary<int, HashSet<int>>();

    public CryptMap CryptMap { get; private set; }
    public bool InCrypt => CryptMap != null;
    public bool InStandaloneCrypt => CryptMap != null && !hasSuspendedForest;
    public bool HasSuspendedForest => hasSuspendedForest;
    public bool HasForestCryptEntrance => InForestOuting && hasForestMausoleumDoor;
    public Vector3 ForestMausoleumDoorWorld => forestMausoleumDoorWorld;
    public Vector3 CryptStairsWorld => cryptStairsWorld;
    public GameObject CryptRootForTest => cryptRoot;
    public IReadOnlyList<GameObject> CryptSecretDoorVisualsForTest => cryptSecretDoorVisuals;
    public int CryptBrazierLightCountForTest => cryptBrazierLights.Count;

    GameObject cryptRoot;
    GameObject[] cryptSecretDoorVisuals = Array.Empty<GameObject>();
    readonly List<(Light Light, float Phase)> cryptBrazierLights = new List<(Light, float)>();
    Light cryptStairLight;
    Vector3 cryptStairsWorld;
    Vector3 cryptStairsForward;
    bool cryptNeedsReleaseE;

    // Forest-to-crypt transition and preservation state
    bool hasForestMausoleumDoor;
    Vector3 forestMausoleumDoorWorld;
    float forestMausoleumOutwardYaw;
    bool hasSuspendedForest;
    bool hasCachedForestCrypt;
    CryptMap cachedForestCryptMap;
    int cachedForestCryptZoneSeed;
    readonly List<ArenaEnemy> suspendedForestEnemies = new List<ArenaEnemy>();
    readonly Dictionary<int, ArenaEnemy> cryptFoes = new Dictionary<int, ArenaEnemy>(); // by its number among the crypt's foe spots
    readonly HashSet<int> fallenCryptFoes = new HashSet<int>();                         // of the forest's crypt: they stay dead on the next visit

    // Brief black fade when stepping between the mausoleum door and the crypt stairs
    CryptFadePhase cryptFadePhase;
    CryptTransitionKind cryptTransitionKind;
    float cryptFadeTimer;

    bool IsCryptFadeBlocking => cryptFadePhase == CryptFadePhase.FadeOut;

    static void ClearCryptHandover()
    {
        pendingCryptTest = null;
        openedCryptSecretsByZoneSeed.Clear();
    }

    static bool HasPendingCryptTest => pendingCryptTest != null;

    public static Rarity NextTestCryptRarity(Rarity current)
    {
        var eff = CryptTuning.EffectiveRarity(current);
        for (int i = 0; i < CryptTestRarityCycle.Length; i++)
            if (CryptTestRarityCycle[i] == eff)
                return CryptTestRarityCycle[(i + 1) % CryptTestRarityCycle.Length];
        return Rarity.Common;
    }

    /// <summary>
    /// Entry A: reloads the Arena scene directly into a standalone generated crypt of the requested rarity and seed.
    /// </summary>
    public static void StartCryptTestOuting(Rarity rarity, int seed)
    {
        Time.timeScale = 1f;
        Outing.Current = null;
        Outing.PendingReturn = null;
        pendingCryptTest = new CryptTestRequest
        {
            Rarity = CryptTuning.EffectiveRarity(rarity),
            Seed = seed,
        };
        string rarityLabel = CryptRaritySpanish(pendingCryptTest.Rarity);
        SceneSwitch.Load(SceneName, Boot, $"Cripta · {rarityLabel}", "Descendiendo a la cripta…");
    }

    void BeginPendingCryptTest()
    {
        var req = pendingCryptTest;
        pendingCryptTest = null;
        if (req == null) return;

        ClearCaveVisualsAndState();
        ClearForestVisualsAndState();
        ClearCryptVisualsAndState();
        ControlsHelpOpen = false;
        narrative = LoadNarrative();

        var warrior = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior, Level = CryptGameTuning.TestCompanionLevel };
        var marksman = new Adventurer("Lira", Rank.F) { Class = AdventurerClass.Marksman, Level = CryptGameTuning.TestCompanionLevel };
        var members = new[] { warrior, marksman };
        var mission = new Mission($"Cripta · {CryptRaritySpanish(req.Rarity)}", Rank.F, false, 0, 1.0);
        var outing = new Outing(mission, members, req.Seed);

        ActiveOuting = outing;
        OutingPlan = null;
        OutingHaul = new OutingHaul();
        sessionGatheringExperience = 0;
        OutingRoomIndex = 0;
        outingState = OutingState.RoomActive;
        outingFallen.Clear();
        outingCompanions.Clear();
        Dragged = null;
        waking.Clear();
        outingCompanionExperience = new int[members.Length];

        var duelists = new Duelist[members.Length];
        var names = new string[members.Length];
        for (int i = 0; i < members.Length; i++)
        {
            duelists[i] = OutingRules.Companion(members[i]);
            names[i] = members[i].ShownName;
        }
        SpawnParty(duelists, names);
        for (int i = 0; i < Party.Length && i < members.Length; i++)
            outingCompanions[Party[i]] = members[i];

        var map = CryptGenerator.Generate(req.Rarity, req.Seed, out bool cryptValid, out _, narrative);
        if (!cryptValid) Debug.LogWarning($"Crypt seed {req.Seed} did not validate; using the last attempt.");
        hasSuspendedForest = false;
        EnterCryptInstance(map, req.Seed);
    }

    // ---------- Entry B: Forest OldCrypt mausoleum descent and ascent ----------

    void DetectForestMausoleumEntrance()
    {
        hasForestMausoleumDoor = false;
        forestMausoleumDoorWorld = Vector3.zero;
        forestMausoleumOutwardYaw = 180f;

        if (ForestMap == null || ForestMap.Nav == null || ForestMap.LairSite != LairSiteKind.OldCrypt)
            return;

        ForestProp mausoleum = null;
        for (int i = 0; i < ForestMap.Props.Count; i++)
        {
            if (ForestMap.Props[i].Kind == ForestPropKind.Mausoleum)
            {
                mausoleum = ForestMap.Props[i];
                break;
            }
        }
        if (mausoleum == null) return;

        var doorCell = SiteCatalog.DoorCell(mausoleum);
        if (!ForestMap.Nav.Walkable(doorCell.X, doorCell.Z))
        {
            var near = ForestMap.Nav.NearestWalkable(doorCell.X, doorCell.Z, 3);
            if (!near.HasValue) return;
            doorCell = near.Value;
        }

        var (wx, wz) = ForestMap.Nav.CellToWorld(doorCell.X, doorCell.Z);
        forestMausoleumDoorWorld = OnGround(wx, wz);
        forestMausoleumOutwardYaw = mausoleum.Turn;
        hasForestMausoleumDoor = true;
    }

    void ResetForestCryptState()
    {
        hasForestMausoleumDoor = false;
        forestMausoleumDoorWorld = Vector3.zero;
        forestMausoleumOutwardYaw = 180f;
        hasSuspendedForest = false;
        hasCachedForestCrypt = false;
        cryptFoes.Clear();
        fallenCryptFoes.Clear();
        cachedForestCryptMap = null;
        cachedForestCryptZoneSeed = 0;
        for (int i = 0; i < suspendedForestEnemies.Count; i++)
            if (suspendedForestEnemies[i]) Destroy(suspendedForestEnemies[i].gameObject);
        suspendedForestEnemies.Clear();
    }

    bool CanEnterForestCrypt()
    {
        if (!HasForestCryptEntrance || IsCryptFadeBlocking) return false;
        if (outingState != OutingState.RoomActive || ForestOutcome != null || !Player || !Player.Alive) return false;
        return FlatDistance(Player.transform.position, forestMausoleumDoorWorld) <= CryptGameTuning.MausoleumInteractRange;
    }

    // The doorway reads as an opening, so walking into it goes down as E does.
    bool WalkingIntoCryptDoor() =>
        FlatDistance(Player.transform.position, forestMausoleumDoorWorld) <= CryptGameTuning.MausoleumWalkInRange
        && Mathf.Abs(Mathf.DeltaAngle(Player.Yaw, forestMausoleumOutwardYaw + 180f)) <= CryptGameTuning.MausoleumWalkInAngle;

    bool CanAscendCryptStairs()
    {
        if (!InCrypt || IsCryptFadeBlocking) return false;
        if (outingState != OutingState.RoomActive || !Player || !Player.Alive) return false;
        return FlatDistance(Player.transform.position, cryptStairsWorld) <= CryptGameTuning.StairsInteractRange;
    }

    void BeginEnterCryptFromForest()
    {
        if (!HasForestCryptEntrance || IsCryptFadeBlocking) return;
        CancelForestPickup(requireRelease: true);
        StartCryptTransition(CryptTransitionKind.EnterFromForest);
    }

    void BeginExitCrypt()
    {
        if (!InCrypt || IsCryptFadeBlocking) return;
        secretHoldTime = 0f;
        StartCryptTransition(hasSuspendedForest ? CryptTransitionKind.ExitToForest : CryptTransitionKind.ExitStandalone);
    }

    void StartCryptTransition(CryptTransitionKind kind)
    {
        cryptTransitionKind = kind;
        cryptFadePhase = CryptFadePhase.FadeOut;
        cryptFadeTimer = 0f;
        if (Player) Player.InputEnabled = false;
    }

    void UpdateCryptFade()
    {
        if (cryptFadePhase == CryptFadePhase.None) return;

        cryptFadeTimer += Time.unscaledDeltaTime;
        if (cryptFadePhase == CryptFadePhase.FadeOut)
        {
            if (cryptFadeTimer < CryptGameTuning.CryptFadeOutSeconds) return;

            var kind = cryptTransitionKind;
            // Fell on the way through the door, or the errand was decided meanwhile: the outing ends where it is.
            if (kind != CryptTransitionKind.ExitStandalone && (!Player || !Player.Alive || ForestOutcome != null))
            {
                cryptFadePhase = CryptFadePhase.None;
                cryptTransitionKind = CryptTransitionKind.None;
                return;
            }
            switch (kind)
            {
                case CryptTransitionKind.EnterFromForest:
                    EnterCryptFromForestImmediate();
                    break;
                case CryptTransitionKind.ExitToForest:
                    ExitCryptToForestImmediate();
                    break;
                case CryptTransitionKind.ExitStandalone:
                    ExitStandaloneCryptImmediate();
                    cryptFadePhase = CryptFadePhase.None;
                    cryptTransitionKind = CryptTransitionKind.None;
                    return;
            }

            cryptFadePhase = CryptFadePhase.FadeIn;
            cryptFadeTimer = 0f;
            if (Player && outingState == OutingState.RoomActive)
            {
                // A panel open over the fade keeps the keys and hands them back when it closes.
                if (inventoryShown) inventoryInputBefore = true;
                else if (BuildPanelOpen) inputBefore = true;
                else if (investigateAccuseOpen) investigateInputBefore = true;
                else Player.InputEnabled = true;
            }
        }
        else if (cryptFadePhase == CryptFadePhase.FadeIn)
        {
            if (cryptFadeTimer >= CryptGameTuning.CryptFadeInSeconds)
            {
                cryptFadePhase = CryptFadePhase.None;
                cryptTransitionKind = CryptTransitionKind.None;
            }
        }
    }

    void DrawCryptFade(float w, float h)
    {
        if (cryptFadePhase == CryptFadePhase.None) return;
        float alpha = cryptFadePhase == CryptFadePhase.FadeOut
            ? Mathf.Clamp01(cryptFadeTimer / CryptGameTuning.CryptFadeOutSeconds)
            : 1f - Mathf.Clamp01(cryptFadeTimer / CryptGameTuning.CryptFadeInSeconds);
        if (alpha <= 0.001f) return;

        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    bool EnterCryptFromForestImmediate()
    {
        if (!InForestOuting || ForestMap == null || ForestMap.LairSite != LairSiteKind.OldCrypt)
            return false;

        CancelForestPickup(requireRelease: true);
        DropDragged();
        ClearPuddles();
        tokens.Clear();

        LeaveTorches(forestTorches);

        // Hide the forest intact without destroying it: keep enemies, pickups, goals, and errand run untouched.
        if (forestRoot) forestRoot.SetActive(false);

        suspendedForestEnemies.Clear();
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            var e = Enemies[i];
            if (!e || e.Ally) continue;
            suspendedForestEnemies.Add(e);
            Enemies.RemoveAt(i);
            e.gameObject.SetActive(false);
        }

        int zoneSeed = ActiveOuting?.Errand?.Zone != null
            ? ActiveOuting.Errand.Zone.Seed
            : (ActiveOuting?.Errand != null ? ActiveOuting.Errand.Seed : ForestMap.Seed);

        if (!hasCachedForestCrypt || cachedForestCryptMap == null || cachedForestCryptZoneSeed != zoneSeed)
        {
            Rarity rarity = CryptTuning.RollRarityFromSeed(zoneSeed);
            int cryptSeed = CryptTuning.DeriveCryptSeed(zoneSeed);
            cachedForestCryptMap = CryptGenerator.Generate(rarity, cryptSeed, out bool cryptValid, out _, narrative);
            if (!cryptValid) Debug.LogWarning($"Crypt seed {cryptSeed} did not validate; using the last attempt.");
            cachedForestCryptZoneSeed = zoneSeed;
            hasCachedForestCrypt = true;
            fallenCryptFoes.Clear();

            if (openedCryptSecretsByZoneSeed.TryGetValue(zoneSeed, out var opened))
            {
                foreach (int doorIdx in opened)
                    cachedForestCryptMap.OpenSecret(doorIdx);
            }
        }

        hasSuspendedForest = true;
        EnterCryptInstance(cachedForestCryptMap, cachedForestCryptMap.Seed);
        return true;
    }

    bool ExitCryptToForestImmediate()
    {
        if (!InCrypt || !hasSuspendedForest || ForestMap == null)
            return false;

        // The undead stay below: they neither follow the party up nor come back once killed.
        foreach (var pair in cryptFoes)
        {
            var foe = pair.Value;
            if (!foe || !foe.Alive) fallenCryptFoes.Add(pair.Key);
            if (!foe) continue;
            tokens.Remove(foe);
            Enemies.Remove(foe);
            foe.gameObject.SetActive(false);
            Destroy(foe.gameObject);
        }
        cryptFoes.Clear();

        DestroyCryptVisualsOnly();
        CryptMap = null;
        hasSuspendedForest = false;
        secretHoldTime = 0f;
        cryptNeedsReleaseE = true;
        LeaveTorches(cryptTorches);

        // Restore forest navigation, visuals, enemies, lighting, and torches.
        Cave = ForestMap.Nav;
        playerFlow = null;
        targetFlows.Clear();
        investigateFlows.Clear();

        if (forestRoot) forestRoot.SetActive(true);

        for (int i = 0; i < suspendedForestEnemies.Count; i++)
        {
            var e = suspendedForestEnemies[i];
            if (!e) continue;
            e.gameObject.SetActive(true);
            if (!Enemies.Contains(e)) Enemies.Add(e);
        }
        suspendedForestEnemies.Clear();

        SetupForestLighting(ForestIsNight);
        if (ForestIsNight)
        {
            if (!playerTorchRoot) SetupCaveTorches(ActiveOuting != null ? ActiveOuting.Seed : ForestMap.Seed);
        }
        else
        {
            ClearCaveTorches();
        }
        FindTorches(forestTorches);
        if (Fx && Fx.CaveAmbiencePlaying) Fx.StopCaveAmbience();

        // Place player and living companions back at the mausoleum door facing outward.
        PlacePartyAtPosition(forestMausoleumDoorWorld, forestMausoleumOutwardYaw, behindPlayer: false);
        Note("Vuelves a la superficie");
        return true;
    }

    bool ExitStandaloneCryptImmediate()
    {
        if (!InStandaloneCrypt) return false;

        ClearCaveTorches();
        ClearCryptVisualsAndState();
        Cave = null;
        outingState = OutingState.Abandoned;
        Outing.PendingReturn = null;
        if (!StayInArenaOnReturnForTest)
        {
            Time.timeScale = 1f;
            SceneSwitch.Load(SceneName, Boot, "Arena", "Subiendo de la cripta…");
        }
        return true;
    }

    // ---------- Shared crypt entry, placement, lighting, update, and secrets ----------

    void EnterCryptInstance(CryptMap map, int torchSeed)
    {
        if (map == null || map.Nav == null) return;

        DestroyCryptVisualsOnly();
        CryptMap = map;
        Cave = map.Nav;
        secretHoldTime = 0f;
        cryptNeedsReleaseE = true;
        playerFlow = null;
        targetFlows.Clear();
        investigateFlows.Clear();

        var built = CryptVisuals.Build(map);
        cryptRoot = built.Root;
        cryptSecretDoorVisuals = built.SecretDoorVisuals ?? Array.Empty<GameObject>();
        cryptBrazierLights.Clear();
        cryptBrazierLights.AddRange(built.BrazierLights);
        cryptStairLight = built.StairLight;
        cryptStairsWorld = built.StairsWorld;
        cryptStairsForward = built.StairsForward;

        // Spawn real undead guardians inside Crypt foe spots (Skeleton, Zombie, Specter).
        if (map.Spots != null)
        {
            cryptFoes.Clear();
            int foeIdx = -1;
            foreach (var spot in map.Spots)
            {
                if (spot.Kind != CryptSpotKind.Foe) continue;
                foeIdx++;
                if (map == cachedForestCryptMap && fallenCryptFoes.Contains(foeIdx)) continue;
                var sp = spot.Foe switch
                {
                    CryptFoe.Specter => Species.Specter,
                    CryptFoe.Zombie => Species.Zombie,
                    _ => Species.Skeleton,
                };
                var (wx, wz) = map.Nav.CellToWorld(spot.X, spot.Z);
                var foe = Spawn(new EnemySpec { Species = sp, Seed = unchecked(map.Seed * 73 ^ foeIdx * 197), Element = sp == Species.Specter ? Element.Dark : Element.None }, new Vector3(wx, 0f, wz));
                if (foe) { foe.ChamberId = -1; foe.StandGuard(); }
                cryptFoes[foeIdx] = foe;
            }
        }

        // Disable directional lights and apply dark underground crypt ambience.
        foreach (var l in FindObjectsByType<Light>())
            if (l.type == LightType.Directional) l.enabled = false;
        ApplyCryptLighting();

        float entranceYaw = cryptStairsForward.sqrMagnitude > 0.01f
            ? Mathf.Atan2(cryptStairsForward.x, cryptStairsForward.z) * Mathf.Rad2Deg
            : 0f;
        PlacePartyAtPosition(cryptStairsWorld, entranceYaw, behindPlayer: false);

        SetupCaveTorches(torchSeed);
        FindTorches(cryptTorches);
        if (Fx && !Fx.CaveAmbiencePlaying) Fx.StartCaveAmbience(CaveTuningGame.CaveAmbienceVolume);

        string rarityLabel = CryptRaritySpanish(map.EffectiveRarity);
        Banner(Loc.T($"Cripta · {rarityLabel}", $"Crypt · {rarityLabel}"), CryptGameTuning.StartBannerSeconds);
        Note(Loc.T($"Entras en una cripta {rarityLabel.ToLowerInvariant()} ({map.MainRoomCount} salas)", $"You enter a {rarityLabel.ToLowerInvariant()} crypt ({map.MainRoomCount} rooms)"));
    }

    void PlacePartyAtPosition(Vector3 anchorWorld, float yaw, bool behindPlayer)
    {
        var facing = Quaternion.Euler(0f, yaw, 0f);
        var side = facing * Vector3.right;
        var forward = facing * (behindPlayer ? Vector3.back : Vector3.forward);

        if (Player) Player.PlaceAt(Clamp(anchorWorld, ArenaPlayer.Radius), yaw);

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
                var spot = Clamp(CompanionSpot(anchorWorld, side, forward, livingIndex++, livingCount), CryptGameTuning.CompanionSpawnRadius);
                c.PlaceAt(spot, yaw);
            }
            else
            {
                c.DragTo(Clamp(anchorWorld - forward * CryptGameTuning.FallenBehind + side * (i - 1), CryptGameTuning.CompanionSpawnRadius)); // the group carries its fallen
            }
        }
    }

    void ApplyCryptLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        if (CaveFullyLitForTest)
        {
            RenderSettings.fog = false;
            RenderSettings.ambientLight = CaveTuningGame.TemporaryAmbientColor;
            return;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = CryptGameTuning.CryptFogColor;
        RenderSettings.fogDensity = CryptGameTuning.CryptFogDensity;
        RenderSettings.ambientLight = PlayerTorchLit || !playerTorchLight ? CryptGameTuning.CryptDarkAmbient : CryptGameTuning.CryptTorchOffAmbient;

        if (Player && Player.View)
        {
            Player.View.clearFlags = CameraClearFlags.SolidColor;
            Player.View.backgroundColor = CryptGameTuning.CryptFogColor;
        }
    }

    void DestroyCryptVisualsOnly()
    {
        if (cryptRoot) Destroy(cryptRoot);
        cryptRoot = null;
        cryptSecretDoorVisuals = Array.Empty<GameObject>();
        cryptBrazierLights.Clear();
        cryptStairLight = null;
    }

    void ClearCryptVisualsAndState()
    {
        DestroyCryptVisualsOnly();
        if (Fx && Fx.CaveAmbiencePlaying) Fx.StopCaveAmbience();
        CryptMap = null;
        cryptStairsWorld = Vector3.zero;
        cryptStairsForward = Vector3.forward;
        cryptNeedsReleaseE = false;
        cryptFadePhase = CryptFadePhase.None;
        cryptTransitionKind = CryptTransitionKind.None;
        cryptFadeTimer = 0f;
        secretHoldTime = 0f;
    }

    void UpdateCryptOuting()
    {
        if (!InCrypt || Cave == null) return;

        ApplyCryptLighting();

        UpdateTorchesBurnAndGround(Time.deltaTime);
        for (int i = 0; i < cryptBrazierLights.Count; i++)
        {
            var (light, phase) = cryptBrazierLights[i];
            if (!light) continue;
            float flicker = 1f + CryptGameTuning.BrazierFlickerAmplitude * (
                0.6f * Mathf.Sin(Time.time * CryptGameTuning.BrazierFlickerSpeed + phase) +
                0.4f * Mathf.Sin(Time.time * (CryptGameTuning.BrazierFlickerSpeed * 2.13f) + phase * 1.4f));
            light.intensity = CryptGameTuning.BrazierLightIntensity * flicker;
        }

        var k = Keyboard.current;
        if (k == null || !Player || !Player.Alive || !Player.InputEnabled || outingState != OutingState.RoomActive || IsCryptFadeBlocking)
        {
            secretHoldTime = 0f;
            if (k == null || !k.eKey.isPressed) cryptNeedsReleaseE = false;
            return;
        }

        if (!k.eKey.isPressed) cryptNeedsReleaseE = false;

        int secretIdx = NearestClosedCryptSecretDoor();
        if (secretIdx >= 0)
        {
            if (k.eKey.isPressed && !cryptNeedsReleaseE)
            {
                secretHoldTime += Time.deltaTime;
                if (secretHoldTime >= CaveTuningGame.SecretOpenSeconds)
                {
                    secretHoldTime = 0f;
                    cryptNeedsReleaseE = true;
                    OpenCryptSecret(secretIdx);
                }
            }
            else
            {
                secretHoldTime = 0f;
            }
            return;
        }

        secretHoldTime = 0f;

        int dropTorch = NearestDroppedTorch();
        if (dropTorch >= 0 && !cryptNeedsReleaseE && k.eKey.wasPressedThisFrame)
        {
            cryptNeedsReleaseE = true;
            PickupDroppedTorch(dropTorch);
            return;
        }

        if (CanAscendCryptStairs() && !cryptNeedsReleaseE && k.eKey.wasPressedThisFrame)
        {
            BeginExitCrypt();
        }
    }

    int NearestClosedCryptSecretDoor()
    {
        if (!InCrypt || !Player || CryptMap.Nav.SecretDoors.Count == 0) return -1;
        int bestIdx = -1;
        float bestDist = OutingTuning.InteractRange;
        var p = Player.transform.position;
        var doors = CryptMap.Nav.SecretDoors;

        for (int i = 0; i < doors.Count; i++)
        {
            var door = doors[i];
            if (door.IsOpen || door.Cells.Count == 0) continue;

            var (hx, hz) = CryptMap.Nav.CellToWorld(door.HintCell.X, door.HintCell.Z);
            float hd = FlatDistance(p, new Vector3(hx, 0f, hz));
            if (hd <= bestDist) { bestDist = hd; bestIdx = i; }

            for (int c = 0; c < door.Cells.Count; c++)
            {
                var (wx, wz) = CryptMap.Nav.CellToWorld(door.Cells[c].X, door.Cells[c].Z);
                float d = FlatDistance(p, new Vector3(wx, 0f, wz));
                if (d <= bestDist) { bestDist = d; bestIdx = i; }
            }
        }
        return bestIdx;
    }

    bool OpenCryptSecret(int doorIndex)
    {
        if (!InCrypt || doorIndex < 0 || doorIndex >= CryptMap.Nav.SecretDoors.Count) return false;
        var door = CryptMap.Nav.SecretDoors[doorIndex];
        if (!CryptMap.OpenSecret(doorIndex)) return false;

        if (doorIndex < cryptSecretDoorVisuals.Length && cryptSecretDoorVisuals[doorIndex])
        {
            Destroy(cryptSecretDoorVisuals[doorIndex]);
            cryptSecretDoorVisuals[doorIndex] = null;
        }

        if (hasSuspendedForest && hasCachedForestCrypt)
        {
            if (!openedCryptSecretsByZoneSeed.TryGetValue(cachedForestCryptZoneSeed, out var set))
                openedCryptSecretsByZoneSeed[cachedForestCryptZoneSeed] = set = new HashSet<int>();
            set.Add(doorIndex);
        }

        playerFlow = null;
        targetFlows.Clear();
        investigateFlows.Clear();

        if (door.Cells.Count > 0)
        {
            var (wx, wz) = CryptMap.Nav.CellToWorld(door.Cells[0].X, door.Cells[0].Z);
            Floating(new Vector3(wx, 1.4f, wz), "Pasaje secreto", new Color(1f, 0.9f, 0.45f));
        }
        Note("Pasaje secreto");
        return true;
    }

    bool IsLitByCryptLight(Vector3 worldPos)
    {
        if (!InCrypt) return false;
        if (cryptStairLight && cryptStairLight.enabled
            && FlatDistance(cryptStairLight.transform.position, worldPos) <= cryptStairLight.range
            && HasClearSight(cryptStairsWorld, worldPos))
            return true;

        for (int i = 0; i < cryptBrazierLights.Count; i++)
        {
            var (light, _) = cryptBrazierLights[i];
            if (light && light.enabled && light.intensity > 0f
                && FlatDistance(light.transform.position, worldPos) <= light.range
                && HasClearSight(light.transform.position, worldPos))
                return true;
        }
        return false;
    }

    // ---------- Crypt HUD & Spanish labels ----------

    CryptRoom CurrentCryptRoom()
    {
        if (!InCrypt || !Player) return null;
        var (px, pz) = CryptMap.Nav.WorldToCell(Player.transform.position.x, Player.transform.position.z);
        return CryptMap.RoomById(CryptMap.RoomAt(px, pz));
    }

    void DrawCryptHud(float w, float h, float s, out float topRightBottom)
    {
        string rarity = CryptRaritySpanish(CryptMap.EffectiveRarity);
        string roomName = CryptRoomNameSpanish(CurrentCryptRoom());
        topRightBottom = DrawTopRightLine(Loc.T($"Cripta ({rarity}) · {roomName}", $"Crypt ({rarity}) · {roomName}"), w, s);

        float dist = Player ? FlatDistance(Player.transform.position, cryptStairsWorld) : 0f;
        string secondLine;
        if (hasSuspendedForest && ForestRun != null)
        {
            string goals = FormatForestGoalsInline();
            secondLine = string.IsNullOrEmpty(goals)
                ? Loc.T($"Escaleras a {dist:0} m", $"Stairs {dist:0} m")
                : Loc.T($"{goals} · Escaleras a {dist:0} m", $"{goals} · Stairs {dist:0} m");
        }
        else
        {
            secondLine = Loc.T($"Escaleras a {dist:0} m", $"Stairs {dist:0} m");
        }
        topRightBottom = DrawTopRightLine(secondLine, w, s, topRightBottom + Mathf.Round(4f * s));

        if (outingState != OutingState.RoomActive || IsCryptFadeBlocking) return;

        int secretIdx = NearestClosedCryptSecretDoor();
        if (secretIdx >= 0)
        {
            string prompt = secretHoldTime > 0f
                ? Loc.T($"Mantén E para abrir el pasaje ({secretHoldTime:0.0}/{CaveTuningGame.SecretOpenSeconds:0.0} s)", $"Hold E to open the passage ({secretHoldTime:0.0}/{CaveTuningGame.SecretOpenSeconds:0.0} s)")
                : Loc.T("Mantén E para examinar la pared", "Hold E to examine the wall");
            DrawInteractPrompt(w, h, s, prompt);
        }
        else if (NearestDroppedTorch() >= 0) DrawInteractPrompt(w, h, s, PickUpTorchPrompt);
        else if (CanAscendCryptStairs())
        {
            DrawInteractPrompt(w, h, s, Loc.T("E: subir", "E: climb up"));
        }
    }

    public static string CryptRaritySpanish(Rarity rarity) => CryptTuning.EffectiveRarity(rarity) switch
    {
        Rarity.Common => Loc.T("Común", "Common"),
        Rarity.Uncommon => Loc.T("Poco común", "Uncommon"),
        Rarity.Rare => Loc.T("Rara", "Rare"),
        Rarity.Epic => Loc.T("Épica", "Epic"),
        _ => Loc.T("Legendaria", "Legendary"),
    };

    static string CryptRoomNameSpanish(CryptRoom room)
    {
        if (room == null) return Loc.T("Pasillo", "Corridor");
        return room.Kind switch
        {
            CryptRoomKind.Entrance => Loc.T("Entrada", "Entrance"),
            CryptRoomKind.Niches => Loc.T("Sala de nichos", "Niche Hall"),
            CryptRoomKind.Ossuary => Loc.T("Osario", "Ossuary"),
            CryptRoomKind.TrapHall => Loc.T("Sala de trampas", "Trap Hall"),
            CryptRoomKind.Treasure => Loc.T("Sala del tesoro", "Treasure Room"),
            CryptRoomKind.Antechamber => Loc.T("Antecámara", "Antechamber"),
            CryptRoomKind.SealedChamber => Loc.T("Cámara sellada", "Sealed Chamber"),
            CryptRoomKind.Secret => Loc.T("Cámara secreta", "Secret Chamber"),
            CryptRoomKind.Tomb => Loc.T("Tumba", "Tomb"),
            _ => Loc.T("Pasillo", "Corridor"),
        };
    }

    // ---------- Test hooks ----------

    public bool EnterForestCryptForTest() => EnterCryptFromForestImmediate();

    public bool ExitCryptForTest() =>
        hasSuspendedForest ? ExitCryptToForestImmediate() : ExitStandaloneCryptImmediate();
}

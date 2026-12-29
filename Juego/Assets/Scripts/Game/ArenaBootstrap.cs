using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The combat prototype: a training yard of its own scene (Arena), built from code like the guild, isolated from the guild's
// simulation and save. V starts a duel to watch (ArenaBootstrap.Duel.cs). Waves are chosen with F1-F7, loadouts with Alt+1-8, the Warrior's skills with 1-5, the character's build with C, and K goes back to the guild.
// The yard is in ArenaBootstrap.Build.cs, the HUD in ArenaBootstrap.Hud.cs, the build panel in ArenaBootstrap.Stats.cs.
public sealed partial class ArenaBootstrap : MonoBehaviour
{
    public const string SceneName = "Arena", GuildScene = "SampleScene";
    public const float Half = 10.5f; // half size of the fighting floor; props stand between it and the walls
    public static bool OutingUsesCave = true;
    public static bool CaveFullyLitForTest;
    const int Tokens = 2;            // enemies that may be attacking at once
    const float YardRainSunDim = 0.4f;
    static readonly Vector3 PlayerStart = new Vector3(0, 0, -6.5f);

    RainFx rainFx;
    Light yardSun;
    float yardSunBaseIntensity;
    Color yardSunBaseColor;

    public ArenaPlayer Player { get; private set; }
    public CombatFx Fx { get; private set; }
    public readonly List<ArenaEnemy> Enemies = new List<ArenaEnemy>();
    public ArenaEnemy[] Party { get; private set; } = Array.Empty<ArenaEnemy>();
    readonly List<ArenaEnemy> tokens = new List<ArenaEnemy>();

    public WaveKind Wave { get; private set; }
    public int WaveSeed { get; private set; } = 1;
    public bool WaveCleared { get; private set; }
    public int WaveXp { get; private set; }
    public int TotalXp { get; private set; }
    public int Deaths { get; private set; }
    public int Kills { get; private set; }
    public bool ShowNumbers;
    public int LoadoutIndex { get; private set; }
    // Set by the guild before it sends the Boss here: the Boss fights with their own equipment (Alt + 9 returns to it).
    // Null (tests, a bare arena): the numbered test loadouts only.
    public static BossGear BossGear;
    // The departing guild itself (BossGear, BossStats and BossLook are its objects): the Tab inventory works on it here, and the
    // guild, booting again from its save, takes the Boss's things back from it (ReturningBoss, Guild.AdoptBossFrom).
    public static Guild BossGuild;
    public static Guild ReturningBoss;
    public static CharacterLook BossLook; // the Boss's made character, handed over with the gear; null outside the guild (no body then)
    public static StatBlock BossStats; // the Boss's stats, handed over with the gear; null outside the guild
    public static AdventurerClass? BossClass; // the class verified at the guild's crystal, handed over with the stats
    public static string[] BossSkillPicks; // the skills the player chose (Guild.PlayerSkillPicks) and their passives, handed over with the stats
    public static Dictionary<string, int> BossPassives;
    public static KingdomId BossKingdom = KingdomId.None; // the guild's kingdom, handed over for enemy health, combat XP and ore chance
    public static string BossPlateName; // the player adventurer's name for the HUD plate; null for the Boss
    // Experience the Boss earned by kills since leaving the guild; the guild reboots from its save, so it collects this on the way back.
    public static int PendingBossExperience;
    // Carry Miner experience handed over from the guild and earned mining in this outing.
    public static int BossGatheringExperience;
    public static int PendingBossGatheringExperience;
    // Carry Woodcutter experience handed over from the guild and earned felling in this outing.
    public static int BossWoodcuttingExperience;
    public static int PendingBossWoodcuttingExperience;
    // Scars the Boss gained from knock-downs since leaving the guild; applied to guild.PlayerLook on return.
    public static readonly List<ScarMark> PendingBossScars = new List<ScarMark>();

    // Forgets everything passed between the guild and the arena. Statics outlive a Play session in the editor (domain reload is
    // off) and a whole test run is one session: without this the next arena fights with the last guild's Boss.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ClearHandover()
    {
        BossGear = null;
        GuildBootstrap.bannedViewerIds.Clear();
        BossGuild = null;
        ReturningBoss = null;
        PendingSiege = ReturningSiege = null;
        BossLook = null;
        BossStats = null;
        BossClass = null;
        BossSkillPicks = null;
        BossPassives = null;
        BossKingdom = KingdomId.None;
        BossPlateName = null;
        BossGatheringExperience = PendingBossExperience = PendingBossGatheringExperience = 0;
        BossWoodcuttingExperience = PendingBossWoodcuttingExperience = 0;
        PendingBossScars.Clear();
        Outing.Current = null;
        Outing.PendingReturn = null;
        ClearCryptHandover();
        ClearConsumableHandover();
    }

    public const int BossLoadout = -1;
    public int Variant { get; private set; }
    enum OutingState { None, RoomActive, RoomTransition, Won, Lost, Abandoned }

    public Outing ActiveOuting { get; private set; }
    public KingdomId ActiveKingdom => ActiveOuting != null ? ActiveOuting.Kingdom : BossKingdom;
    public DungeonPlan OutingPlan { get; private set; }

    Outing synergyOf;
    PartySynergyResult synergy;
    // Titles, path, pet, party, world event, feast and chat blessing, as the fight reads them. The practice arena has them too.
    public BossBonuses Bonuses
    {
        get
        {
            if (BossGuild == null) return GuildBonuses.None;
            if (synergyOf != ActiveOuting)
            {
                synergyOf = ActiveOuting;
                synergy = GuildBonuses.SynergyOf(BossGuild.PlayerClass, ActiveOuting?.Party);
            }
            return GuildBonuses.Of(BossGuild, synergy, GuildBootstrap.StreamHype.BlessingActive);
        }
    }

    // Copper found on an outing goes through here: the dungeon's modifiers and the guild's bonuses count for every coin.
    int FindCopper(int copper)
    {
        float factor = DungeonModifierRules.CopperMultiplier(OutingPlan?.Modifiers) * Bonuses.Copper;
        copper = Math.Max(0, (int)Math.Round(copper * factor, MidpointRounding.AwayFromZero)); // shared with the party on the way back
        OutingHaul.Copper += copper;
        return copper;
    }
    public int OutingRoomIndex { get; private set; }
    public int OutingRoomCount => OutingPlan?.Rooms.Count ?? 0;
    public DungeonRoom CurrentRoom => OutingPlan != null && OutingRoomIndex >= 0 && OutingRoomIndex < OutingPlan.Rooms.Count ? OutingPlan.Rooms[OutingRoomIndex] : null;
    public bool OutingGateOpen { get; private set; }
    public OutingHaul OutingHaul { get; private set; } = new OutingHaul();
    public bool Spectate;
    public bool StayInArenaOnReturnForTest;
    public bool PlayerSneakingForTest;
    public bool ControlsHelpOpen { get; private set; } = false;
    public readonly DungeonKeyState DungeonKeys = new DungeonKeyState();
    public bool OutingWon => outingState == OutingState.Won;
    public bool OutingLost => outingState == OutingState.Lost;
    public bool OutingEnded => outingState is OutingState.Won or OutingState.Lost or OutingState.Abandoned;
    public bool CoreRecoveredReadyToExit { get; private set; }
    // The rooms still answer to E: until the outing ends and, with the core taken, until the player leaves with L.
    bool CanExplore => outingState == OutingState.RoomActive || (CoreRecoveredReadyToExit && outingState == OutingState.Won);
    // Test equipment and levels (Alt + number, panel C) belong here only, never in a real outing.
    public bool PracticeArena => !IsGuildOuting && !InSiege;
    bool IsGuildOuting => ActiveOuting != null && !ActiveOuting.IsTest && !InStandaloneCrypt;
    public IReadOnlyList<Adventurer> OutingFallen => outingFallen;
    public Awareness HighestPlayerPerception
    {
        get
        {
            var highest = Awareness.Calm;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e || !e.Alive || e.Ally || e.Dueling || (e.Spec.IsPrey && !e.IsHostilePrey)) continue;
                var p = e.PerceptionOfPlayer;
                if (p == Awareness.Alert) return Awareness.Alert;
                if (p == Awareness.Suspicious) highest = Awareness.Suspicious;
            }
            return highest;
        }
    }
    public bool AllHostilesDormantForTest
    {
        get
        {
            foreach (var e in Enemies)
                if (e && e.Alive && !e.Ally && !e.Dueling && (!e.Spec.IsPrey || e.IsHostilePrey) && !e.Dormant) return false;
            return true;
        }
    }

    public event Action<ArenaEnemy> EnemyKilled;
    float restartAt = -1;
    OutingState outingState;
    NarrativeData narrative = NarrativeData.Empty;
    float outingStartUnscaled, nextOutingStepAt, coreHoldTime, secretHoldTime;
    bool roomCleared, propUsed;
    readonly List<Adventurer> outingFallen = new List<Adventurer>();
    readonly Dictionary<ArenaEnemy, Adventurer> outingCompanions = new Dictionary<ArenaEnemy, Adventurer>();
    int[] outingCompanionExperience = Array.Empty<int>();
    readonly System.Random rng = new System.Random();

    // Booted only when this is the scene being played (opened in the editor and Play pressed). From the guild, K loads it
    // through SceneSwitch, which boots it.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (SceneManager.GetActiveScene().name == SceneName) Boot();
    }

    internal static void Boot() => new GameObject("Arena").AddComponent<ArenaBootstrap>();

    // Whoever gets pushed by another character stays on the floor: inside the walls, off the rock.
    void OnEnable() => CrowdMember.Walls = (x, z, radius) => Inside(new Vector3(x, 0f, z), radius);
    void OnDisable() => CrowdMember.Walls = null;

    void Start()
    {
        MainThreadWatchdog.Mark("arena Start");
        GameSettings.SetMenuFrameCap(false);
        PruneCaveStaticCaches();
        ProceduralMesh.PruneDead();
        CombatFx.PruneDead();
        FurnitureStyle.ForgetAllBut(YardSeed);
        if (Camera.main) Destroy(Camera.main.gameObject);
        bool forestOuting = IsForestOuting(Outing.Current);
        bool cryptOuting = HasPendingCryptTest;
        bool caveOuting = Outing.Current != null && OutingUsesCave && !forestOuting && !cryptOuting;
        if (!caveOuting && !forestOuting && !cryptOuting) BuildYard();
        Fx = CombatFx.Create(transform);
        Player = ArenaPlayer.Create(this, PlayerStart, 0);
        Player.Moved += m => { for (int i = 0; i < Enemies.Count; i++) if (Enemies[i]) Enemies[i].See(m); };
        Player.Note += Note;
        if (!SelectBossLoadout()) SelectLoadout(0, 0);
        // No character made (the free arena, tests): a default body, so the hands are always the character's own, never the
        // rig's blocks (author, 2026-11-28).
        Player.AttachBody(BossLook ?? new CharacterLook { Name = "Jefe" }, BossGear, BossClass);
        Cursor.lockState = CursorLockMode.Locked;
        outingStartUnscaled = Time.unscaledTime;
        if (PendingSiege != null)
        {
            var s = PendingSiege;
            PendingSiege = null;
            BeginSiege(s);
        }
        else if (HasPendingCryptTest)
        {
            BeginPendingCryptTest();
        }
        else if (Outing.Current != null)
        {
            var outing = Outing.Current;
            Outing.Current = null;
            BeginOuting(outing);
        }
        else
        {
            StartWave(WaveKind.OneSlime);
        }
        if (!caveOuting && !cryptOuting)
        {
            rainFx = RainFx.Create(transform);
            UpdateYardRain();
        }
    }

    void Update()
    {
        MainThreadWatchdog.Beat();
        if (outingPauseOpen) { Keys(Keyboard.current); return; } // the pause freezes the outing, unscaled timers included
        UpdateYardRain();
        tokens.RemoveAll(e => !e || !e.Alive || e.Ally || (!e.Dueling && e.Foe != null));
        Enemies.RemoveAll(e => !e);
        if (Party.Length > 0 && Array.TrueForAll(Party, p => !p)) Party = Array.Empty<ArenaEnemy>();
        UpdatePuddles();
        if (InSiege) TickSiege();
        if (ActiveOuting != null)
        {
            UpdateCryptFade();
            if (CanExplore)
            {
                if (CoreRecoveredReadyToExit && Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
                {
                    FinishOutingAndReturn();
                    return;
                }
                UpdateDowned(Keyboard.current);
                if (InCrypt)
                {
                    UpdateCryptOuting();
                }
                else if (InForestOuting)
                {
                    UpdateForestOuting();
                }
                else if (Cave != null && OutingUsesCave)
                {
                    UpdateCaveOuting();
                }
                else if (outingState == OutingState.RoomActive)
                {
                    if (CurrentRoom?.Kind == DungeonRoomKind.Core && coreOrb && coreOrb.gameObject.activeSelf)
                    {
                        float pulse = 0.38f * (1f + 0.15f * Mathf.Sin(Time.time * 4f));
                        coreOrb.localScale = Vector3.one * pulse;
                        coreOrb.localPosition = new Vector3(0, 1.58f + 0.06f * Mathf.Sin(Time.time * 2.5f), 0);
                    }

                    CheckOutingRoomCleared();

                    var k = Keyboard.current;
                    if (k != null && Player.Alive && Player.InputEnabled && CurrentRoom != null && !propUsed)
                    {
                        if (CurrentRoom.Kind == DungeonRoomKind.Safe && k.eKey.wasPressedThisFrame && PlayerNearProp())
                            RestAtCampfire();
                        else if (CurrentRoom.Kind == DungeonRoomKind.Chest && k.eKey.wasPressedThisFrame && PlayerNearProp())
                            OpenChest();
                        else if (CurrentRoom.Kind == DungeonRoomKind.Core)
                        {
                            // Like mining: a blow, a stagger, an attack or a cast breaks the hold.
                            if (k.eKey.isPressed && PlayerNearProp() && Player.Current == ArenaPlayer.Action.Idle && Player.Cast == null)
                            {
                                coreHoldTime += Time.deltaTime;
                                if (coreHoldTime >= OutingTuning.CoreTakeSeconds) TakeCore();
                            }
                            else coreHoldTime = 0f;
                        }
                    }

                    if (OutingGateOpen && CurrentRoom != null && CurrentRoom.Kind != DungeonRoomKind.Core
                        && OutingRoomIndex + 1 < OutingRoomCount && Player.Alive
                        && FlatDistance(Player.transform.position, GatePosition) <= OutingTuning.GateEnterRange)
                    {
                        outingState = OutingState.RoomTransition;
                        nextOutingStepAt = Time.unscaledTime + OutingTuning.RoomTransitionSeconds;
                    }
                }
            }
            else if (outingState == OutingState.RoomTransition && Time.unscaledTime >= nextOutingStepAt)
            {
                EnterOutingRoom(OutingRoomIndex + 1);
            }
            else if ((!InForestOuting || (ActiveOuting != null && !ActiveOuting.IsTest)) && !InCrypt && (outingState == OutingState.Lost || (outingState == OutingState.Won && ActiveOuting?.IsTest == true)) && Time.unscaledTime >= nextOutingStepAt)
            {
                FinishOutingAndReturn();
                return;
            }
        }
        else if (!InSiege)
        {
            if (restartAt > 0 && Time.unscaledTime >= restartAt) { restartAt = -1; StartWave(Wave, WaveSeed); }
            if (!WaveCleared && restartAt < 0 && Enemies.Exists(e => !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey)) && !Enemies.Exists(e => !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && e.Alive))
            {
                WaveCleared = true;
                Banner(Loc.T($"¡Oleada superada!  +{WaveXp} de experiencia", $"Wave cleared!  +{WaveXp} XP"), 4);
            }
        }
        TickConsumables(Time.deltaTime);
        Keys(Keyboard.current);
        Floaters();
    }

    static readonly Key[] WaveKeys = { Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7 };
    static readonly Key[] LoadoutKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };

    void Keys(Keyboard k)
    {
        if (k == null) return;
        if (InventoryKeys(k)) return;
        if (OutingPauseKeys(k)) return;
        bool inOuting = ActiveOuting != null || InSiege; // the practice keys would swap the siege's horde for a wave of slimes
        if (!inOuting)
        {
            for (int i = 0; i < WaveKeys.Length; i++)
                if (k[WaveKeys[i]].wasPressedThisFrame) StartWave((WaveKind)i, (WaveKind)i == WaveKind.Mixed && Wave == WaveKind.Mixed ? WaveSeed : (int?)null);
            if (k.gKey.wasPressedThisFrame) StartWave(WaveKind.Mixed, rng.Next(1, 100000));
            if (k.rKey.wasPressedThisFrame) StartWave(Wave, WaveSeed);
            if (k.vKey.wasPressedThisFrame) StartDuel();
            if (k.bKey.wasPressedThisFrame) StartSkilledDuel();
            if (k.pKey.wasPressedThisFrame) ToggleParty();
        }
        // Alt + 1-8: loadouts; Alt + 9: the Boss's own equipment; 1-5 alone: the skills.
        bool alt = k.altKey.isPressed;
        if (alt && PracticeArena && k.digit9Key.wasPressedThisFrame && !SelectBossLoadout()) Note("El Jefe no tiene un arma en la mano principal");
        for (int i = 0; i < LoadoutKeys.Length; i++)
        {
            if (!k[LoadoutKeys[i]].wasPressedThisFrame) continue;
            if (alt)
            {
                if (PracticeArena) SelectLoadout(i, i == LoadoutIndex ? Variant + 1 : 0);
            }
            else if (i < Player.Skills.Slots.Length && SkillsAvailable && Player.InputEnabled && !Dragged && !CarryingCargo) Player.UseSkill(i);
        }
        if ((!inOuting || (InForestOuting && ActiveOuting.IsTest)) && k.jKey.wasPressedThisFrame)
        {
            StartForestTestOuting(rng.Next(1, int.MaxValue));
            return;
        }
        if ((!inOuting || (InForestOuting && ActiveOuting.IsTest)) && k.mKey.wasPressedThisFrame)
        {
            StartMeadowTestOuting(rng.Next(1, int.MaxValue));
            return;
        }
        if ((!inOuting || InStandaloneCrypt) && k.lKey.wasPressedThisFrame)
        {
            Rarity nextRarity = InCrypt ? NextTestCryptRarity(CryptMap.Rarity) : Rarity.Common;
            StartCryptTestOuting(nextRarity, rng.Next(1, int.MaxValue));
            return;
        }
        QuickBarKeys(k);
        if (k.nKey.wasPressedThisFrame && Player.InputEnabled && !BuildPanelOpen) CycleAmmo();
        if (k.oKey.wasPressedThisFrame) ShowNumbers = !ShowNumbers; // Tab is the inventory (ArenaBootstrap.Inventory)
        if (PracticeArena && k.cKey.wasPressedThisFrame) ToggleBuildPanel();
        if (k.hKey.wasPressedThisFrame) ControlsHelpOpen = !ControlsHelpOpen;
        if (Cave != null && k.tKey.wasPressedThisFrame) TogglePlayerTorch();
        if (Cave != null && k.gKey.wasPressedThisFrame && (!InForestOuting || ForestIsNight)
            && Player.Alive && Player.InputEnabled && !CarryingCargo)
            ThrowPlayerTorch();
        if (k.escapeKey.wasPressedThisFrame && !BuildPanelOpen) Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ? CursorLockMode.None : CursorLockMode.Locked;
        if (InForestOuting && ActiveOuting != null && !ActiveOuting.IsTest && ForestOutcome != null
            && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
        {
            FinishOutingAndReturn();
            return;
        }
        if (ActiveOuting == null && k.kKey.wasPressedThisFrame) ToGuild(); // in an outing, leaving goes through the Esc pause
    }

    // Back to the guild: the guild boots again from its save, as when the game opens.
    public static void ToGuild()
    {
        Time.timeScale = 1;
        FindAnyObjectByType<ArenaPlayer>()?.RecoverAmmo(); // what was shot in a fight still on: half comes back before the pack is handed over
        FindAnyObjectByType<ArenaBootstrap>()?.HandOverSiege();
        ReturningBoss = BossGuild;
        SceneSwitch.Load(GuildScene, GuildBootstrap.BootAll, "GuildMaster Respawn", Loc.T("Volviendo al gremio…", "Returning to the guild…"));
    }

    // ---------- Loadouts ----------

    // Eight ways to hold weapons, each in three versions (fixed seeds across rarities) to see the generator's variety.
    public static readonly string[] LoadoutNames = { "Espada y escudo", "Dos armas", "A dos manos", "Arco", "Bastón", "Ballesta de repetición", "Varita y orbe", "Grimorio y orbe" };
    static readonly string[] LoadoutNamesEn = { "Sword & shield", "Dual wield", "Two-handed", "Bow", "Staff", "Repeating crossbow", "Wand & orb", "Grimoire & orb" };
    public static string LoadoutName(int i) => Loc.IsEnglish ? LoadoutNamesEn[i] : LoadoutNames[i];
    static Loadout[][] loadouts;

    public static Loadout LoadoutFor(int index, int variant)
    {
        loadouts ??= BuildLoadouts();
        var set = loadouts[index];
        return set[((variant % set.Length) + set.Length) % set.Length];
    }

    static Loadout[][] BuildLoadouts()
    {
        Weapon Find(WeaponFamily f, Rarity r, Func<Weapon, bool> ok, int salt)
        {
            for (int i = 1; i < 6000; i++)
            {
                var w = WeaponGenerator.Generate(f, 7919 * i + salt, null, r);
                if (ok(w)) return w;
            }
            throw new InvalidOperationException($"no {f} {r}");
        }
        bool One(Weapon w) => w.Hands == Handedness.OneHanded;
        return new[]
        {
            new[]
            {
                new Loadout(Find(WeaponFamily.Sword, Rarity.Common, w => w.Type == WeaponType.Sword, 1), Find(WeaponFamily.Shield, Rarity.Common, w => w.Type == WeaponType.Shield, 2)),
                new Loadout(Find(WeaponFamily.Mace, Rarity.Rare, w => w.Type == WeaponType.Mace, 3), Find(WeaponFamily.Shield, Rarity.Uncommon, w => w.Type == WeaponType.Buckler, 4)),
                new Loadout(Find(WeaponFamily.Sword, Rarity.Epic, w => w.Type == WeaponType.Saber, 5), Find(WeaponFamily.Shield, Rarity.Rare, w => w.Type == WeaponType.Shield, 6)),
            },
            new[]
            {
                new Loadout(Find(WeaponFamily.Sword, Rarity.Common, w => w.Type == WeaponType.Sword, 7), Find(WeaponFamily.Dagger, Rarity.Common, One, 8)),
                new Loadout(Find(WeaponFamily.Axe, Rarity.Uncommon, w => w.Type == WeaponType.Axe, 9), Find(WeaponFamily.Axe, Rarity.Common, w => w.Type == WeaponType.Axe, 10)),
                new Loadout(Find(WeaponFamily.Sword, Rarity.Legendary, w => w.Type == WeaponType.ShortSword, 11), Find(WeaponFamily.Dagger, Rarity.Epic, One, 12)),
            },
            new[]
            {
                new Loadout(Find(WeaponFamily.Sword, Rarity.Common, w => w.Type == WeaponType.Greatsword, 13)),
                new Loadout(Find(WeaponFamily.Axe, Rarity.Rare, w => w.Type == WeaponType.GreatAxe, 14)),
                new Loadout(Find(WeaponFamily.Mace, Rarity.Epic, w => w.Type == WeaponType.GreatHammer, 15)),
            },
            new[]
            {
                new Loadout(Find(WeaponFamily.Bow, Rarity.Common, w => w.Type == WeaponType.ShortBow, 16)),
                new Loadout(Find(WeaponFamily.Bow, Rarity.Rare, w => w.Type == WeaponType.RecurveBow, 17)),
                new Loadout(Find(WeaponFamily.Bow, Rarity.Mythic, w => w.Type == WeaponType.LongBow, 18)),
            },
            new[]
            {
                new Loadout(Find(WeaponFamily.Staff, Rarity.Common, w => w.Type == WeaponType.Staff, 19)),
                new Loadout(Find(WeaponFamily.Staff, Rarity.Rare, w => w.Type == WeaponType.Staff && w.Effects.Exists(e => e.type <= 2), 20)),
                new Loadout(Find(WeaponFamily.Staff, Rarity.Epic, w => w.Type == WeaponType.Crook, 21)),
            },
            new[]
            {
                new Loadout(Find(WeaponFamily.RepeatingCrossbow, Rarity.Common, w => true, 22)),
                new Loadout(Find(WeaponFamily.RepeatingCrossbow, Rarity.Rare, w => true, 23)),
                new Loadout(Find(WeaponFamily.RepeatingCrossbow, Rarity.Epic, w => true, 24)),
            },
            // The third version is the second's wand alone, to feel what the orb adds.
            new[]
            {
                new Loadout(Find(WeaponFamily.Wand, Rarity.Common, w => true, 25), Find(WeaponFamily.Orb, Rarity.Common, w => true, 26)),
                new Loadout(Find(WeaponFamily.Wand, Rarity.Rare, w => true, 27), Find(WeaponFamily.Orb, Rarity.Uncommon, w => true, 28)),
                new Loadout(Find(WeaponFamily.Wand, Rarity.Rare, w => true, 27)),
            },
            new[]
            {
                new Loadout(Find(WeaponFamily.Grimoire, Rarity.Common, w => true, 29), Find(WeaponFamily.Orb, Rarity.Common, w => true, 30)),
                new Loadout(Find(WeaponFamily.Grimoire, Rarity.Rare, w => w.Effects.Exists(e => e.type <= 2), 31), Find(WeaponFamily.Orb, Rarity.Rare, w => true, 32)),
                new Loadout(Find(WeaponFamily.Grimoire, Rarity.Epic, w => true, 33), Find(WeaponFamily.Orb, Rarity.Epic, w => true, 34)),
            },
        };
    }

    // The Boss's equipment from the guild, fists when the main hand is empty: false when it was not handed over, or in the practice
    // arena with no weapon (the test loadouts are there for that; an outing never gives any).
    public bool SelectBossLoadout()
    {
        bool practice = PracticeArena && (Outing.Current == null || Outing.Current.IsTest); // Start asks before the outing begins
        if (BossGear == null || (practice && BossGear.ToLoadout() == null)) return false;
        if (BossStats != null)
        {
            preset = BossClass;
            BuildName = "tu personaje";
            Player.Passives.Build.SetClass(preset ?? AdventurerClass.Warrior);
            Player.Passives.Build.Load(BossPassives);
            var c = preset ?? AdventurerClass.Warrior;
            if (BossSkillPicks != null) Player.UseSkillSet(SkillChoice.Order(c, BossSkillPicks), SkillChoice.Clean(c, BossSkillPicks).Count);
            else if (SkillSet != null) Player.UseSkillSet(SkillSet);
            Player.SetStats(BossStats.Copy()); // before the gear: SetStats refills health to the new maximum
        }
        Player.EquipBoss(BossGear);
        LoadoutIndex = BossLoadout;
        var l = Player.Loadout;
        Note($"Tu equipo: {DisplayText.WeaponName(l.Main)}" + (l.Main.Bare ? "" : $" [{DisplayText.Of(l.Main.Rarity)}]") + (l.Off != null ? $" + {DisplayText.WeaponName(l.Off)} [{DisplayText.Of(l.Off.Rarity)}]" : "")
            + $" · defensa {Player.Sheet.Reduction(false):P0} física, {Player.Sheet.Reduction(true):P0} mágica");
        return true;
    }

    public void SelectLoadout(int index, int variant)
    {
        LoadoutIndex = index;
        Variant = variant % 3;
        Player.Equip(LoadoutFor(index, Variant));
        var l = Player.Loadout;
        Note($"{LoadoutName(index)}: {DisplayText.WeaponName(l.Main)} [{DisplayText.Of(l.Main.Rarity)}]" + (l.Off != null ? $" + {DisplayText.WeaponName(l.Off)} [{DisplayText.Of(l.Off.Rarity)}]" : "") + Loc.T($" · equipo {DisplayText.Of(l.WeightClass)}", $" · gear {DisplayText.Of(l.WeightClass)}"));
    }

    // ---------- Waves ----------

    public static readonly string[] WaveNames = { "Un slime", "Tres slimes", "Banda de goblins", "Manada de lobos", "Mixta", "Jefe: caudillo hobgoblin", "Aprendiz de chamán" };

    // Clears the floor (keeping living companions), puts the player back at full and spawns the wave in front of them. seed null: a new one.
    public void StartWave(WaveKind kind, int? seed = null)
    {
        ResetFloorKeepParty();
        Wave = kind;
        WaveSeed = seed ?? rng.Next(1, 100000);
        Time.timeScale = 1;
        var specs = EnemyGenerator.Wave(kind, WaveSeed);
        for (int i = 0; i < specs.Count; i++)
        {
            float x = (i - (specs.Count - 1) / 2f) * 2.4f;
            float z = 3.5f + (i % 2) * 1.6f + (specs[i].Species == Species.Wolf ? 2 : 0);
            Spawn(specs[i], new Vector3(x, 0, z));
        }
        string waveName = DisplayText.WaveName((int)kind, WaveNames[(int)kind]);
        Banner(waveName + (kind == WaveKind.Mixed ? $" ({Loc.T("semilla", "seed")} {WaveSeed})" : ""), 2.5f);
        Note(Loc.T($"Oleada: {waveName} · {SpanishText.Count(specs.Count, "enemigo", "enemigos")}", $"Wave: {waveName} · {SpanishText.Count(specs.Count, "enemy", "enemies")}"));
    }

    // An empty floor (keeping living companions), the player at full and where a wave starts (tests and screenshots spawn their own).
    public void Clear() => ResetFloorKeepParty();

    void ResetFloorKeepParty()
    {
        var kept = new List<ArenaEnemy>();
        foreach (var e in Enemies)
        {
            if (e && e.Ally && e.Alive) kept.Add(e);
            else if (e) Destroy(e.gameObject);
        }
        Enemies.Clear();
        Enemies.AddRange(kept);
        Party = kept.ToArray();
        tokens.Clear();
        ClearPuddles();
        ClearRoomProp();
        SetOutingGate(false, false);
        Duelists = null;
        DuelWinner = null;
        WaveCleared = false;
        WaveXp = 0;
        restartAt = -1;
        Player.Restore(PlayerStart, 0);
        for (int i = 0; i < Party.Length; i++)
            Party[i].Restore(Clamp(CompanionSpot(PlayerStart, Vector3.right, Vector3.forward, i, Party.Length), 0.6f), 0);
    }

    void ToggleParty()
    {
        if (Array.Exists(Party, p => p && p.Alive)) DismissParty();
        else SpawnParty(DuelRules.RollParty(new System.Random(rng.Next())));
    }

    public void SpawnParty(Duelist[] members) => SpawnParty(members, null);

    public void SpawnParty(Duelist[] members, string[] names)
    {
        DismissParty();
        if (Duelists != null) Clear();
        if (members == null || members.Length == 0) return;
        var counts = new int[DuelRules.Classes.Length];
        foreach (var m in members) counts[(int)m.Class]++;
        var seen = new int[DuelRules.Classes.Length];
        var spawned = new ArenaEnemy[members.Length];
        var playerFlat = OnGround(Player.transform.position);
        var side = Player.transform.right;
        var forward = Player.Forward;
        for (int i = 0; i < members.Length; i++)
        {
            var d = members[i];
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(d), Duelist = d, Seed = rng.Next(1, int.MaxValue) };
            var c = Spawn(spec, CompanionSpot(playerFlat, side, forward, i, members.Length), ally: true);
            int ci = (int)d.Class;
            seen[ci]++;
            c.Name = names != null && i < names.Length && !string.IsNullOrEmpty(names[i])
                ? names[i]
                : counts[ci] > 1 ? $"{DisplayText.Of(d.Class)} aliado {seen[ci]}" : $"{DisplayText.Of(d.Class)} aliado";
            c.gameObject.name = c.Name;
            spawned[i] = c;
        }
        Party = spawned;
        Note($"Aliados: {string.Join(", ", Array.ConvertAll(Party, p => p.Name))}");
    }

    static NarrativeData LoadNarrative()
    {
        var asset = Resources.Load<TextAsset>("Narrativa");
        if (asset == null) { Debug.LogWarning("Narrative data missing (Resources/Narrativa.json): plain dungeon loot"); return NarrativeData.Empty; }
        try { return NarrativeData.Parse(asset.text); }
        catch (Exception e) { Debug.LogWarning($"Narrative data unreadable: {e.Message}"); return NarrativeData.Empty; }
    }

    void UpdateYardRain()
    {
        if (!rainFx) return;
        if (InCrypt) { rainFx.Set(0f, false, false); return; }
        float rain = ActiveOuting != null ? Mathf.Clamp01(ActiveOuting.Rain) : 0f;
        bool storm = ActiveOuting != null && ActiveOuting.Storm;
        rainFx.Set(rain, storm, false);
        if (yardSun)
        {
            float flash = rainFx.FlashIntensity;
            yardSun.intensity = yardSunBaseIntensity * (1f - YardRainSunDim * rain) + flash * RainFx.LightningSunBoost;
            yardSun.color = Color.Lerp(yardSunBaseColor, RainFx.LightningColor, flash);
        }
    }

    void BeginOuting(Outing outing)
    {
        ActiveOuting = outing;
        narrative = LoadNarrative();
        bool forest = IsForestOuting(outing);
        if (forest)
        {
            OutingPlan = null;
        }
        else
        {
            OutingPlan = outing.Plan ?? OutingRules.PlanFor(outing, narrative);
            Debug.Log(OutingPlan.Describe());
        }
        OutingHaul = new OutingHaul();
        forestTorches.Clear();
        cryptTorches.Clear();
        sessionGatheringExperience = 0;
        sessionWoodcuttingExperience = 0;
        OutingRoomIndex = 0;
        outingState = OutingState.RoomActive;
        CoreRecoveredReadyToExit = false;
        DungeonKeys.Reset();
        outingFallen.Clear();
        outingCompanions.Clear();
        Dragged = null;
        waking.Clear();
        var members = outing.Party ?? Array.Empty<Adventurer>();
        outingCompanionExperience = new int[members.Length];
        if (!forest && !OutingUsesCave)
        {
            Cave = null;
            ClearCaveVisualsAndState();
            ClearForestVisualsAndState();
            ClearCryptVisualsAndState();
            EnsureOutingGate();
        }

        if (members.Length > 0)
        {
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
        }
        else
        {
            DismissParty();
        }

        if (forest) BeginForestOuting(outing);
        else if (OutingUsesCave) BeginCaveOuting(outing);
        else EnterOutingRoom(0);
    }

    void EnterOutingRoom(int index)
    {
        // shortcut: every room uses the arena floor; room.HalfSize is not used yet, upgrade when rooms get their own shape.
        var kept = new List<ArenaEnemy>();
        foreach (var e in Enemies)
        {
            if (e && e.Ally) kept.Add(e);
            else if (e) Destroy(e.gameObject);
        }
        Enemies.Clear();
        Enemies.AddRange(kept);
        Party = kept.ToArray();
        tokens.Clear();
        ClearPuddles();
        ClearRoomProp();
        Duelists = null;
        DuelWinner = null;
        WaveCleared = false;
        WaveXp = 0;
        restartAt = -1;

        OutingRoomIndex = index;
        outingState = OutingState.RoomActive;
        CoreRecoveredReadyToExit = false;
        DungeonKeys.Reset();
        roomCleared = false;
        propUsed = false;
        coreHoldTime = 0f;

        Player.PlaceAt(PlayerStart, 0);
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
                var spot = Clamp(CompanionSpot(PlayerStart, Vector3.right, Vector3.forward, livingIndex++, livingCount), 0.6f);
                c.PlaceAt(spot, 0);
            }
            else if (c == Dragged) // carried through the gate; the others stay behind
            {
                c.DragTo(Clamp(PlayerStart + Vector3.right * OutingTuning.DragDistance, 0.6f));
            }
            else
            {
                c.gameObject.SetActive(false);
            }
        }

        var room = CurrentRoom;
        if (room == null) return;

        switch (room.Kind)
        {
            case DungeonRoomKind.Entrance:
                OutingGateOpen = true;
                AnnounceDungeon();
                break;
            case DungeonRoomKind.Combat:
            case DungeonRoomKind.Boss:
                OutingGateOpen = false;
                SpawnRoomEnemies(room);
                CheckOutingRoomCleared();
                break;
            case DungeonRoomKind.Safe:
                OutingGateOpen = true;
                SpawnCampfireProp();
                break;
            case DungeonRoomKind.Chest:
                OutingGateOpen = true;
                SpawnChestProp(room.Loot?.Rarity ?? Rarity.Common);
                break;
            case DungeonRoomKind.Core:
                OutingGateOpen = false;
                SpawnCoreProp();
                break;
        }
        SetOutingGate(room.Kind != DungeonRoomKind.Core, OutingGateOpen);
    }

    void SpawnRoomEnemies(DungeonRoom room)
    {
        const float MinSpread = 1.8f, XMax = 7.5f, ZMin = 2.5f, ZMax = 8.5f;
        var roomRng = new System.Random(unchecked(ActiveOuting.Seed * 397 ^ (room.Index * 7919 + 13)));
        var spots = new List<Vector3>(room.Enemies.Count);
        for (int i = 0; i < room.Enemies.Count; i++)
        {
            var spec = room.Enemies[i];
            Vector3 spot;
            if (room.Kind == DungeonRoomKind.Boss && spec.IsBoss)
            {
                spot = new Vector3(0, 0, 6f);
            }
            else
            {
                spot = Vector3.zero;
                for (int attempt = 0; attempt < 16; attempt++)
                {
                    float x = -XMax + (float)roomRng.NextDouble() * (2f * XMax);
                    float z = ZMin + (float)roomRng.NextDouble() * (ZMax - ZMin);
                    spot = new Vector3(x, 0, z);
                    bool clear = true;
                    for (int j = 0; j < spots.Count; j++)
                        if ((spots[j] - spot).sqrMagnitude < MinSpread * MinSpread) { clear = false; break; }
                    if (clear) break;
                }
            }
            spots.Add(spot);
            Spawn(spec, spot);
        }
    }

    void CheckOutingRoomCleared()
    {
        if (roomCleared || CurrentRoom == null) return;
        if (CurrentRoom.Kind is not (DungeonRoomKind.Combat or DungeonRoomKind.Boss)) return;
        if (Enemies.Exists(e => e && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && e.Alive)) return;
        roomCleared = true;
        WaveCleared = true;
        OutingGateOpen = true;
        SetOutingGate(true, true);
        Banner(Loc.T("Sala despejada", "Room cleared"), 3f);
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    bool PlayerNearProp() => roomProp != null && FlatDistance(Player.transform.position, roomProp.transform.position) <= OutingTuning.InteractRange;

    void RestAtCampfire()
    {
        if (propUsed || CurrentRoom?.Kind != DungeonRoomKind.Safe) return;
        propUsed = true;
        ApplyCampfireRest();
        DimCampfireProp();
    }

    void ApplyCampfireRest()
    {
        Player.Rest();
        for (int i = 0; i < Party.Length; i++)
            if (Party[i] && Party[i].Alive) Party[i].RestHeal(); // the unconscious must be dragged to the fire (UpdateDowned)
        Banner(Loc.T("El grupo descansa", "The party rests"), 3f);
        Note(Loc.T("El grupo descansa en la hoguera", "The party rests by the campfire"));
    }

    void OpenChest()
    {
        if (propUsed || CurrentRoom?.Kind != DungeonRoomKind.Chest) return;
        propUsed = true;
        GameAudio.Play(Snd.Chest);
        OpenChestProp();
        ApplyOpenChest(CurrentRoom);
    }

    void ApplyOpenChest(DungeonRoom room)
    {
        var loot = room?.Loot;
        if (loot != null)
        {
            if (IsGuildOuting && !InForestOuting && !InCrypt && OutingPlan != null
                && (loot.IsMimic || DungeonModifierRules.RollMimic(unchecked(ActiveOuting.Seed * 31 + room.Index * 997), loot.Rarity)))
            {
                loot.IsMimic = false;
                int upgraded = Math.Min((int)Rarity.Mythic, (int)loot.Rarity + 1);
                loot.Rarity = (Rarity)upgraded;
                loot.Copper = (int)Math.Round(loot.Copper * DungeonModifierTuning.MimicCopperFactor, MidpointRounding.AwayFromZero);
                var mimicSpec = new EnemySpec
                {
                    Species = Species.Goblin,
                    Elite = EliteKind.Swift,
                    Weapon = GoblinWeapon.Daggers,
                    Element = Element.Dark,
                    Seed = unchecked(ActiveOuting.Seed + room.Index * 409),
                };
                var mimicSpawn = Player ? Player.transform.position + Player.Forward * 2.2f : Vector3.zero;
                var mimic = Spawn(mimicSpec, mimicSpawn);
                if (mimic)
                {
                    mimic.Name = Loc.T("Mímico del Cofre", "Chest Mimic");
                    mimic.ChamberId = CurrentCaveChamber()?.Id ?? -1;
                }
                Fx.ElementalReactionBurst(mimicSpawn + Vector3.up, ElementalReactionKind.CursedHemorrhage, 2.8f);
                Fx.Horn();
                Fx.HitStop(0.1f);
                Player?.AddShake(0.32f);
                Banner(Loc.T("¡ES UN MÍMICO! (Botín mejorado)", "IT'S A MIMIC! (Upgraded loot)"), 3.5f);
                Note(Loc.T("¡Emboscada de Mímico! El botín del cofre sube una rareza.", "Mimic ambush! Chest loot upgraded by one rarity."));
            }
            int chestCopper = FindCopper(loot.Copper);
            foreach (var (id, units) in loot.Resources) OutingHaul.AddResource(id, units - CarryResource(id, units));
            if (loot.Weapon != null && !CarryWeapon(loot.Weapon)) OutingHaul.Weapons.Add(loot.Weapon);
            CarryArmour(loot.Armour);
            string rarity = DisplayText.Of(loot.Rarity);
            var parts = new List<string>();
            if (chestCopper > 0) parts.Add(Currency.Format(chestCopper));
            for (int i = 0; i < loot.Resources.Count; i++)
            {
                var (id, units) = loot.Resources[i];
                var res = narrative?.FindResource(id);
                string resName = res != null ? (units == 1 ? res.Unit : res.Units) : id;
                parts.Add($"{units} {resName}");
            }
            if (loot.Weapon != null)
                parts.Add($"{DisplayText.WeaponName(loot.Weapon)} [{DisplayText.Of(loot.Weapon.Rarity)}]");
            if (loot.Armour != null)
                parts.Add($"{GearText.Name(loot.Armour)} [{DisplayText.Of(loot.Armour.Rarity)}]");
            string summary = parts.Count > 0 ? string.Join(", ", parts) : Loc.T("vacío", "empty");
            string title = Loc.T($"Cofre [{rarity}]", $"Chest [{rarity}]");
            string msg = $"{title}: {summary}";
            PushLootFeed(title, summary, parts.Count == 0);
            Banner(msg, 3.5f);
            Note(msg);
        }
        else
        {
            string title = Loc.T("Cofre", "Chest");
            string empty = Loc.T("vacío", "empty");
            PushLootFeed(title, empty, true);
            Banner($"{title}: {empty}", 2.5f);
            Note($"{title}: {empty}");
        }
    }

    void TakeCore()
    {
        if (propUsed || OutingEnded || CurrentRoom?.Kind != DungeonRoomKind.Core) return;
        propUsed = true;
        if (coreOrb) coreOrb.gameObject.SetActive(false);
        ApplyTakeCore();
    }

    void ApplyTakeCore()
    {
        Vector3 origin = coreOrb ? coreOrb.position : (Player ? Player.transform.position + Player.Forward * 1.4f + Vector3.up * 1.4f : Vector3.up * 1.5f);
        SpawnCoreShatterFx(origin);
        OutingHaul.HasCore = true;
        CoreRecoveredReadyToExit = true;
        outingState = OutingState.Won;
        nextOutingStepAt = Time.unscaledTime + OutingTuning.ReturnDelaySeconds;
        Banner(Loc.T("Núcleo astillado · +1 Fragmento · [L] Salir", "Core shattered · +1 Shard · [L] Exit"), 6f);
        Note(Loc.T("El núcleo se astilló: cada miembro recibió 1 fragmento (3 fragmentos = 1 núcleo). Pulsa L para salir cuando quieras.",
                   "The core shattered: every party member received 1 shard (3 shards = 1 core). Press L to exit anytime."));
    }

    // Visual shatter animation: crystal shards burst outward from the core and arc toward the player and every living party ally.
    void SpawnCoreShatterFx(Vector3 origin)
    {
        ProceduralMesh.Init();
        var targets = new List<Transform>();
        if (Player) targets.Add(Player.transform);
        if (Party != null)
            for (int i = 0; i < Party.Length; i++)
                if (Party[i] && Party[i].Alive) targets.Add(Party[i].transform);
        if (targets.Count == 0) return;

        var mat = CombatFx.Transparent(new Color(0.32f, 0.88f, 1f, 0.92f), new Color(0.38f, 0.92f, 1f) * 2.8f);
        int shardCount = Mathf.Max(8, targets.Count * 2);
        var host = new GameObject("CoreShatterFx");
        var runner = host.AddComponent<CoreShatterRunner>();
        runner.Init(origin, targets, mat, shardCount);
    }

    sealed class CoreShatterRunner : MonoBehaviour
    {
        readonly List<(Transform shard, Transform target, Vector3 burstDir, float delay)> items = new List<(Transform, Transform, Vector3, float)>();
        float elapsed;
        const float Duration = 1.65f;

        public void Init(Vector3 origin, List<Transform> targets, Material mat, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Fragmento_{i}", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.transform.position = origin;
                go.transform.localScale = new Vector3(0.11f, 0.24f, 0.08f);
                go.transform.rotation = UnityEngine.Random.rotation;
                go.GetComponent<MeshFilter>().sharedMesh = ProceduralMesh.cube;
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f;
                items.Add((go.transform, targets[i % targets.Count], dir.normalized, i * 0.03f));
            }
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            for (int i = 0; i < items.Count; i++)
            {
                var (shard, target, dir, delay) = items[i];
                if (!shard) continue;
                float t = Mathf.Clamp01((elapsed - delay) / (Duration - 0.25f));
                if (t < 0.35f)
                {
                    shard.position += dir * (Time.deltaTime * 4.5f * (1f - t));
                }
                else if (target)
                {
                    Vector3 goal = target.position + Vector3.up * 1.1f;
                    shard.position = Vector3.Lerp(shard.position, goal, Time.deltaTime * 8.5f);
                }
                shard.Rotate(180f * Time.deltaTime, 240f * Time.deltaTime, 90f * Time.deltaTime);
                float scale = t > 0.85f ? Mathf.Lerp(1f, 0f, (t - 0.85f) / 0.15f) : 1f;
                shard.localScale = new Vector3(0.11f, 0.24f, 0.08f) * scale;
            }
            if (elapsed >= Duration) Destroy(gameObject);
        }
    }

    public void TeleportPartyToChamberForTest(int chamberId)
    {
        if (Cave == null || chamberId < 0 || chamberId >= Cave.Chambers.Count) return;
        var ch = Cave.Chambers[chamberId];
        var (wx, wz) = Cave.CellToWorld(ch.X, ch.Z);
        var centre = Clamp(OnGround(wx, wz), ArenaPlayer.Radius);
        var forward = Player.Forward;
        var side = Quaternion.Euler(0, Player.Yaw, 0) * Vector3.right;
        Player.PlaceAt(centre, Player.Yaw);

        int livingCount = 0;
        for (int i = 0; i < Party.Length; i++)
            if (Party[i] && Party[i].Alive) livingCount++;
        int livingIndex = 0;
        for (int i = 0; i < Party.Length; i++)
        {
            var c = Party[i];
            if (!c || !c.Alive) continue;
            var spot = Clamp(CompanionSpot(centre, side, forward, livingIndex++, livingCount), 0.6f);
            c.PlaceAt(spot, Player.Yaw);
        }
    }

    public void ClearRoomForTest()
    {
        if (ActiveOuting == null) return;
        if (Cave != null)
        {
            int cid = CurrentCaveChamberId();
            if (cid < 0) return;
            for (int pass = 0; pass < 16 && Enemies.Exists(e => e && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && e.Alive && e.ChamberId == cid); pass++)
            {
                foreach (var e in Enemies.ToArray())
                    if (e && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && e.Alive && e.ChamberId == cid) e.KillForTest();
            }
            return;
        }
        for (int pass = 0; pass < 16 && Enemies.Exists(e => e && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && e.Alive); pass++)
        {
            foreach (var e in Enemies.ToArray())
                if (e && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && e.Alive) e.KillForTest();
        }
        CheckOutingRoomCleared();
    }

    public void EnterNextRoomForTest()
    {
        if (ActiveOuting == null || OutingPlan == null || !OutingGateOpen) return;
        if (OutingRoomIndex + 1 >= OutingRoomCount) return;
        EnterOutingRoom(OutingRoomIndex + 1);
    }

    public void InteractForTest()
    {
        if (ActiveOuting == null) return;
        if (Cave != null)
        {
            int cid = CurrentCaveChamberId();
            if (cid < 0) return;
            var prop = caveProps.Find(p => p.ChamberId == cid);
            if (prop == null) return;
            switch (prop.Room.Kind)
            {
                case DungeonRoomKind.Safe: RestAtCaveCampfire(prop); break;
                case DungeonRoomKind.Chest: OpenCaveChest(prop); break;
                case DungeonRoomKind.Core: TakeCaveCore(prop); break;
            }
            return;
        }
        if (CurrentRoom == null) return;
        switch (CurrentRoom.Kind)
        {
            case DungeonRoomKind.Safe: RestAtCampfire(); break;
            case DungeonRoomKind.Chest: OpenChest(); break;
            case DungeonRoomKind.Core: TakeCore(); break;
        }
    }

    public void AbandonOutingForTest() => AbandonOuting();

    void AbandonOuting()
    {
        if (ActiveOuting == null || ActiveOuting.IsTest || InStandaloneCrypt)
        {
            cryptFadePhase = CryptFadePhase.None;
            cryptTransitionKind = CryptTransitionKind.None;
            if (outingState != OutingState.Won && outingState != OutingState.Lost)
                outingState = OutingState.Abandoned;
            FinishOutingAndReturn();
            return;
        }
        if (outingState == OutingState.Won || outingState == OutingState.Lost)
        {
            FinishOutingAndReturn();
            return;
        }
        if (outingState == OutingState.Abandoned) return;
        cryptFadePhase = CryptFadePhase.None;
        cryptTransitionKind = CryptTransitionKind.None;
        CancelForestPickup();
        outingState = OutingState.Abandoned;
        Banner(Loc.T("Salida abandonada: el contrato vuelve al tablón", "Outing abandoned: contract returned to board"), 2);
        Note(Loc.T("Salida abandonada: el contrato vuelve al tablón", "Outing abandoned: contract returned to board"));
        FinishOutingAndReturn();
    }

    void FinishOutingAndReturn()
    {
        nextOutingStepAt = float.PositiveInfinity;
        if (ActiveOuting == null || ActiveOuting.IsTest || InStandaloneCrypt)
        {
            Outing.PendingReturn = null;
            if (!StayInArenaOnReturnForTest) ToGuild();
            return;
        }
        bool abandoned = outingState == OutingState.Abandoned;
        double elapsed = Math.Max(0, Time.unscaledTime - outingStartUnscaled);
        // Only a forest or meadow errand is played as one; an errand of another biome (a cave) runs as a plain outing.
        if (IsForestOuting(ActiveOuting))
        {
            var outcome = abandoned ? null : ForestOutcome;
            var gathered = abandoned ? null : DeliverableGatheredForReturn();
            var done = abandoned ? null : ForestRun?.Done;
            bool won = !abandoned && outcome != null && outcome.Result != ErrandResult.Failed;
            Outing.PendingReturn = new OutingReturn(
                ActiveOuting,
                won,
                abandoned,
                outingFallen.ToArray(),
                elapsed,
                new OutingHaul(),
                outingCompanionExperience,
                outcome,
                gathered,
                done,
                forestGroupFell,
                abandoned ? 0 : ForestRun?.LootCopper ?? 0);
            if (!StayInArenaOnReturnForTest) ToGuild();
            return;
        }
        var haul = outingState == OutingState.Won ? OutingHaul : new OutingHaul();
        Outing.PendingReturn = new OutingReturn(
            ActiveOuting,
            outingState == OutingState.Won,
            abandoned,
            outingFallen.ToArray(),
            elapsed,
            haul,
            outingCompanionExperience);
        if (!StayInArenaOnReturnForTest) ToGuild();
    }

    public void DismissParty()
    {
        if (Party.Length == 0) return;
        foreach (var e in Party)
        {
            if (!e) continue;
            tokens.Remove(e);
            Enemies.Remove(e);
            Destroy(e.gameObject);
        }
        Party = Array.Empty<ArenaEnemy>();
    }

    static Vector3 CompanionSpot(Vector3 origin, Vector3 side, Vector3 forward, int index, int count)
    {
        float x = (index - (count - 1) / 2f) * 2.2f;
        return origin + side * x + forward * 1.2f;
    }

    public ArenaEnemy Spawn(EnemySpec spec, Vector3 at, bool ally = false, float? yaw = null)
    {
        if (!ally && !spec.IsPrey && ActiveOuting?.Mission is { BloodMoon: true }) spec.Empower = Mathf.Max(spec.Empower, CalendarRules.BloodMoonEnemyFactor); // keeps a stronger errand beast
        var d = Player.transform.position - at;
        float facingYaw = yaw ?? (ally ? Player.Yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        var e = ArenaEnemy.Spawn(this, spec, Clamp(at, 0.6f), facingYaw, ally);
        Enemies.Add(e);
        return e;
    }

    // The name of the dungeon at its entrance, with what is special about it.
    void AnnounceDungeon()
    {
        string text = ActiveOuting.Mission.Name;
        if (OutingPlan != null && OutingPlan.Modifiers.Count > 0)
            text += $"\n[{string.Join(" · ", OutingPlan.Modifiers.ConvertAll(m => DungeonModifierRules.Name(m, Loc.IsEnglish)))}]";
        Banner(text, 3.8f);
        Note(text.Replace("\n", " "));
    }

    public void Killed(ArenaEnemy e) => Killed(e, predator: null);

    public void Killed(ArenaEnemy e, ArenaEnemy predator)
    {
        if (e.Dueling) { DuelOver(e); return; }
        if (e.Ally)
        {
            if (ActiveOuting != null && ForestOutcome == null && outingCompanions.TryGetValue(e, out var adv) && !outingFallen.Contains(adv))
                outingFallen.Add(adv);
            if (InSiege && siegeDefenders.TryGetValue(e, out var defender)) activeSiege.Fallen.Add(defender.Name);
            Note($"{e.Name} cae");
            if (InSiege) PushLootFeed(e.Name, Loc.T("Cae en la defensa", "Falls in the defence"), empty: true);
            return;
        }
        if (predator != null)
        {
            Note($"Un lobo cazó: {DisplayText.Of(e.Spec.Species).ToLowerInvariant()}");
            OnForestEnemyKilled(e);
            return;
        }
        Kills++;
        if (BossGuild != null && (IsGuildOuting || InSiege)) // practice kills teach nothing
            BossGuild.Bestiary.RecordKill(e.Spec.Species, e.Spec.Elite != EliteKind.None, e.Spec.IsBoss, BossGuild.Day);
        // Once the outing is decided (the Boss fell: defeat, DECISIONES 2026-11-26) the fight still on screen earns nobody experience.
        // Nor does a siege, which pays none.
        int xp = InSiege || ActiveOuting != null && OutingEnded && !CoreRecoveredReadyToExit ? 0 : e.Spec.XpFor(ActiveKingdom);
        xp = (int)Math.Round(xp * DungeonModifierRules.XpMultiplier(OutingPlan?.Modifiers) * Bonuses.Xp, MidpointRounding.AwayFromZero);
        WaveXp += xp;
        TotalXp += xp;
        // Guild outings (dungeons and board errands) award kill XP; the practice arena, test crypts and test forest errands do not.
        int bossXp = Player ? (int)Math.Round(xp * Player.Combo.XpMultiplier, MidpointRounding.AwayFromZero) : xp; // the style bonus the HUD shows is the player's own
        if (BossStats != null && IsGuildOuting) PendingBossExperience += bossXp; // shortcut: no x0.5 / x1.3 for a mission a rank below / above (enemigos.md 6.2)
        if (IsGuildOuting && ActiveOuting.Party != null)
            for (int i = 0; i < ActiveOuting.Party.Length && i < outingCompanionExperience.Length; i++)
                if (ActiveOuting.Party[i] != null && !outingFallen.Contains(ActiveOuting.Party[i]))
                    outingCompanionExperience[i] += xp;
        if (xp > 0) Floating(e, $"+{(IsGuildOuting ? bossXp : xp)} exp", new Color(0.6f, 1f, 0.6f)); // what the summary will add up
        Note(xp > 0 ? $"{e.Name} derrotado: +{xp} de experiencia" : $"{e.Name} derrotado");
        if (IsGuildOuting && !InForestOuting && !InCrypt && OutingPlan != null)
        {
            var dropRng = new System.Random(unchecked(ActiveOuting.Seed * 7919 + Kills));
            if (DungeonLoot.Drop(e.Spec, OutingPlan, narrative, dropRng) is { } drop)
            {
                OutingHaul.AddResource(drop.resourceId, drop.units - CarryResource(drop.resourceId, drop.units));
                var res = narrative?.FindResource(drop.resourceId);
                string resName = res != null ? (drop.units == 1 ? res.Unit : res.Units) : drop.resourceId;
                Floating(e, $"+{drop.units} {resName}", new Color(1f, 0.85f, 0.35f));
                Note($"Botín: +{drop.units} {resName}");
            }
        }
        // A big slime splits in two small ones; an elemental slime leaves a puddle of its element.
        if (e.Spec.Splits)
            for (int i = 0; i < 2; i++)
            {
                var small = new EnemySpec { Species = Species.Slime, Element = e.Spec.Element, Small = true, Seed = e.Spec.Seed + i + 1 };
                var child = Spawn(small, e.transform.position + new Vector3(i == 0 ? -0.6f : 0.6f, 0, 0));
                child.ChamberId = e.ChamberId;
            }
        if (e.Spec.Species == Species.Slime && e.Spec.Element != Element.None) Puddle(e.transform.position, e.Spec.Element, e.Spec.Small ? 0.8f : 1.3f);
        OnForestEnemyKilled(e);
        TryDropBossKey(e);
        OnSiegeEnemyKilled(e);
        EnemyKilled?.Invoke(e);
    }

    // A coward's call or the chief's horn: more come through the gate furthest from the player (or a chamber edge in cave mode).
    public void Reinforce(ArenaEnemy caller, int count)
    {
        if (caller.Ally) return;
        Vector3 from;
        if (Cave != null)
        {
            from = FindCaveReinforceSpot(caller);
        }
        else
        {
            var gates = new[] { new Vector3(0, 0, Half - 0.6f), new Vector3(Half - 0.6f, 0, 0), new Vector3(-Half + 0.6f, 0, 0) };
            from = gates[0];
            foreach (var g in gates) if ((g - Player.transform.position).sqrMagnitude > (from - Player.transform.position).sqrMagnitude) from = g;
        }
        for (int i = 0; i < count; i++)
        {
            var r = Spawn(EnemyGenerator.Reinforcement(caller.Spec, rng.Next()), from + new Vector3(i * 1.2f, 0, 0));
            r.ChamberId = caller.ChamberId;
        }
    }

    public void PlayerDied()
    {
        Deaths++;
        if (ActiveOuting != null)
        {
            if (outingState is OutingState.Won or OutingState.Lost or OutingState.Abandoned) return;
            if (InForestOuting || (InCrypt && HasSuspendedForest))
            {
                if (InCrypt) ExitCryptToForestImmediate();
                FinishForestOuting(groupFell: true);
                return;
            }
            if (InCrypt)
            {
                outingState = OutingState.Lost;
                Banner(Loc.T("Derrota", "Defeat"), OutingTuning.ReturnDelaySeconds);
                Note(Loc.T("Derrota", "Defeat"));
                return;
            }
            outingState = OutingState.Lost;
            nextOutingStepAt = Time.unscaledTime + OutingTuning.ReturnDelaySeconds;
            Banner(Loc.T("Derrota", "Defeat"), OutingTuning.ReturnDelaySeconds);
            Note(Loc.T("Derrota", "Defeat"));
            return;
        }
        if (InSiege) return; // TickSiege moves the fight to the town, or ends it there: no practice wave to restart
        Banner(Loc.T("Has caído. La oleada empieza de nuevo…", "You fell. Restarting wave…"), 2.5f);
        restartAt = Time.unscaledTime + 2.5f;
    }

    // ---------- Shared rules of the floor ----------

    public bool TakeToken(ArenaEnemy e, bool force = false)
    {
        if (e.Ally || (!e.Dueling && e.Foe != null)) return false;
        if (tokens.Contains(e)) return true;
        if (tokens.Count >= Tokens && !force) return false;
        tokens.Add(e);
        return true;
    }

    public void ReleaseToken(ArenaEnemy e) => tokens.Remove(e);
    public int TokensTaken => tokens.Count;

    public float GroundY(float x, float z)
    {
        float y = Cave != null && Cave.Relief ? Relief.GroundHeight(Cave, x, z) : 0f;
        // Walkers wade on the carved bed of a ford or a brook (RiverWater), not on the water's surface.
        if (ForestMap != null && ReferenceEquals(Cave, ForestMap.Nav)) y -= RiverWater.WadeDrop(ForestMap, x, z);
        return y;
    }
    public float GroundY(Vector3 p) => GroundY(p.x, p.z);
    public Vector3 OnGround(Vector3 p, float yOffset = 0f) => new Vector3(p.x, GroundY(p.x, p.z) + yOffset, p.z);
    public Vector3 OnGround(float x, float z, float yOffset = 0f) => new Vector3(x, GroundY(x, z) + yOffset, z);

    public Vector3 Clamp(Vector3 p, float radius) =>
        Cave != null ? ClampCave(p, radius, false, Vector3.zero) : ClampSquare(p, radius);

    public Vector3 Clamp(Vector3 p, float radius, Vector3 previous) =>
        Cave != null ? ClampCave(p, radius, true, previous) : ClampSquare(p, radius);

    static Vector3 ClampSquare(Vector3 p, float radius)
    {
        float m = Half - radius;
        return new Vector3(Mathf.Clamp(p.x, -m, m), p.y, Mathf.Clamp(p.z, -m, m));
    }

    public bool Inside(Vector3 p, float margin) =>
        Cave != null ? InsideCave(Cave, p.x, p.z, margin) : Mathf.Abs(p.x) <= Half - margin && Mathf.Abs(p.z) <= Half - margin;

    // The living enemy nearest to origin within range and within angle degrees of dir (flat).
    public ArenaEnemy NearestInCone(Vector3 origin, Vector3 dir, float range, float angle)
    {
        ArenaEnemy best = null;
        float bestDistance = float.MaxValue;
        dir.y = 0;
        foreach (var e in Enemies)
        {
            if (!e || !e.Alive || e.Ally) continue;
            var d = e.transform.position - origin;
            d.y = 0;
            float distance = d.magnitude - e.Radius;
            if (distance > range || distance >= bestDistance) continue;
            if (distance > 0.3f && Vector3.Angle(dir, d) > angle) continue;
            best = e;
            bestDistance = distance;
        }
        return best;
    }

    // ---------- Puddles ----------

    struct Pool { public Vector3 At; public float Radius, Until, NextTick; public Element Element; public GameObject Visual; }
    readonly List<Pool> puddles = new List<Pool>();

    void Puddle(Vector3 at, Element e, float radius)
    {
        var go = new GameObject("Charco");
        var k = new FurnitureKit(0, null);
        var c = CombatFx.ElementColor(e);
        k.Shape(new Finish(CombatFx.Transparent(new Color(c.r, c.g, c.b, 0.55f), c * 0.6f), 1), k.Temp(ProceduralMesh.Lathe(new[] { new Vector2(1, 0), new Vector2(0.9f, 0.02f), new Vector2(0, 0.025f) }, 18)), Vector3.zero);
        var visual = k.Build("Charco");
        visual.transform.SetParent(go.transform, false);
        var spot = OnGround(at);
        go.transform.position = new Vector3(spot.x, spot.y + 0.01f, spot.z);
        go.transform.localScale = new Vector3(radius, 1, radius);
        CombatFx.Aura(go.transform, e, 0.5f, 0.2f);
        puddles.Add(new Pool { At = spot, Radius = radius, Element = e, Until = Time.time + 6, Visual = go });
    }

    void UpdatePuddles()
    {
        for (int i = puddles.Count - 1; i >= 0; i--)
        {
            var p = puddles[i];
            if (Time.time > p.Until) { Destroy(p.Visual); puddles.RemoveAt(i); continue; }
            var d = Player.transform.position - p.At;
            d.y = 0;
            if (d.magnitude > p.Radius || Time.time < p.NextTick || !Player.Alive || (Spectate && ActiveOuting != null)) continue;
            p.NextTick = Time.time + (p.Element == Element.Lightning ? 1.2f : 0.5f);
            Player.Afflict(p.Element switch { Element.Fire => Status.Burn, Element.Ice => Status.Chill, Element.Lightning => Status.Shock, _ => Status.Poison });
            puddles[i] = p;
        }
    }

    void ClearPuddles()
    {
        foreach (var p in puddles) if (p.Visual) Destroy(p.Visual);
        puddles.Clear();
    }
}

// Loads a scene and boots its game once it is there: [RuntimeInitializeOnLoadMethod] runs only for the first scene of a session.
public static class SceneSwitch
{
    public static bool Loading { get; private set; }

    public static void Load(string scene, Action boot, string title = null, string line = null)
    {
        LoadingScreen screen = title != null ? LoadingScreen.Show(title, line) : null;
        void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != scene) return;
            SceneManager.sceneLoaded -= Loaded;
            Loading = false;
            MainThreadWatchdog.Mark($"scene {scene} loaded, booting");
            try
            {
                boot();
            }
            finally
            {
                if (screen) screen.MarkBooted();
                if (scene != ArenaBootstrap.SceneName) MainThreadWatchdog.Disarm(); // only the arena beats every frame
            }
        }
        SceneManager.sceneLoaded += Loaded;
        Loading = true;
        MainThreadWatchdog.Arm($"scene {scene} requested (old scene still up)");
        AfterDestroys(() => SceneManager.LoadScene(scene));
    }

    static Action afterDestroys;

    // Runs once at the end of this frame, when everything destroyed in it is gone. A scene asked for earlier starts to be read while those
    // objects are still being destroyed, and the editor hangs: each thread waits for the other's lock (FALLOS 25). A coroutine's
    // WaitForEndOfFrame never comes in batch runs.
    static void AfterDestroys(Action act)
    {
        afterDestroys = act;
        var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
        int last = Array.FindIndex(loop.subSystemList, s => s.type == typeof(UnityEngine.PlayerLoop.PostLateUpdate));
        var steps = loop.subSystemList[last].subSystemList;
        if (Array.Exists(steps, s => s.type == typeof(SceneSwitch))) return;
        Array.Resize(ref steps, steps.Length + 1);
        steps[steps.Length - 1] = new UnityEngine.LowLevel.PlayerLoopSystem { type = typeof(SceneSwitch), updateDelegate = RunAfterDestroys };
        loop.subSystemList[last].subSystemList = steps;
        UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
    }

    // The scene alone, without a boot: for the test fixtures. Read in one go: over several frames, something would be destroyed meanwhile.
    public static System.Collections.IEnumerator LoadAfterDestroys(string scene)
    {
        bool loaded = false;
        void Loaded(Scene s, LoadSceneMode mode) => loaded |= s.name == scene;
        SceneManager.sceneLoaded += Loaded;
        AfterDestroys(() => SceneManager.LoadScene(scene));
        while (!loaded) yield return null;
        SceneManager.sceneLoaded -= Loaded;
    }

    static void RunAfterDestroys()
    {
        var act = afterDestroys;
        afterDestroys = null;
        act?.Invoke();
    }
}

// FALLOS 25: Unity hung with an idle CPU around loading outing maps (after the 1st, before the 3rd, after the 6th). A
// background thread logs when the arena's main thread has been silent for long, with the last step it passed. No line at
// all during a hang means the whole runtime froze (GC, driver), not a loop of ours. Batch runs and built players only:
// a paused editor would trip it.
public static class MainThreadWatchdog
{
    public const float StallWarnSeconds = 30f; // a forest map boots in under 5 s
    const int CheckEveryMs = 5000;

    static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    static long lastBeatMs;
    static volatile string step = "";
    static volatile bool armed;
    static System.Threading.Thread thread;

    // Main thread only (reads Application).
    public static void Arm(string where)
    {
        if (Application.isEditor && !Application.isBatchMode) return;
        Mark(where);
        armed = true;
        if (thread != null) return;
        thread = new System.Threading.Thread(Watch) { IsBackground = true, Name = "MainThreadWatchdog" };
        thread.Start();
    }

    public static void Disarm() => armed = false;
    public static void Mark(string where) { step = where; Beat(); }
    public static void Beat() => System.Threading.Interlocked.Exchange(ref lastBeatMs, clock.ElapsedMilliseconds);

    static void Watch()
    {
        long warnedFor = -1;
        while (true)
        {
            System.Threading.Thread.Sleep(CheckEveryMs);
            long beat = System.Threading.Interlocked.Read(ref lastBeatMs);
            float silent = (clock.ElapsedMilliseconds - beat) / 1000f;
            if (!armed || silent < StallWarnSeconds || beat == warnedFor) continue;
            warnedFor = beat; // once per stall
            Debug.LogWarning($"[watchdog] main thread silent for {silent:0} s; last step: {step}");
        }
    }
}

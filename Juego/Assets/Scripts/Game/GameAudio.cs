using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Every sound the game asks for by key. The files are Resources/Sonido/<folder>/<key>_<n>.ogg, n from 1 with no gaps
// (herramientas/sonido_armar.py builds them from the CC0 packs listed in Terceros/LEEME.md). GameAudioTests checks that
// each key here has its first file.
public static class Snd
{
    public const string MusicGuild = "music_guild", MusicTown = "music_town", MusicNight = "music_night", MusicCave = "music_cave",
        MusicForest = "music_forest", MusicCrypt = "music_crypt", MusicCombat = "music_combat", MusicBoss = "music_boss";
    public const string AmbTavern = "amb_tavern", AmbFire = "amb_fire", AmbWind = "amb_wind", AmbBirds = "amb_birds", AmbCave = "amb_cave",
        AmbRiver = "amb_river";
    public const string Swing = "swing", SwingSword = "swing_sword", SwingBlade = "swing_blade", SwingDagger = "swing_dagger",
        SwingAxe = "swing_axe", SwingSpear = "swing_spear", SwingHeavy = "swing_heavy";
    public const string HitFlesh = "hit_flesh", HitArmour = "hit_armour", HitSlime = "hit_slime", Block = "block", Parry = "parry",
        Hurt = "hurt", Shout = "shout";
    public const string BowDraw = "bow_draw", BowRelease = "bow_release", CrossbowRelease = "crossbow_release", ArrowHit = "arrow_hit";
    public const string CastFire = "cast_fire", ImpactFire = "impact_fire", CastIce = "cast_ice", ImpactIce = "impact_ice",
        CastLightning = "cast_lightning", ImpactLightning = "impact_lightning", CastDark = "cast_dark", ImpactDark = "impact_dark",
        CastLight = "cast_light", ImpactLight = "impact_light", CastMana = "cast_mana", ImpactMana = "impact_mana",
        Heal = "heal", Buff = "buff";
    public const string StepWood = "step_wood", StepStone = "step_stone", StepDirt = "step_dirt", StepGrass = "step_grass";
    public const string UiClick = "ui_click", UiOpen = "ui_open", UiClose = "ui_close", UiError = "ui_error", Coins = "coins",
        LevelUp = "level_up", QuestAccept = "quest_accept", QuestComplete = "quest_complete", GroupReturn = "group_return";
    public const string DoorOpen = "door_open", DoorClose = "door_close", Chest = "chest", Pickup = "pickup", Mining = "mining",
        WoodChop = "wood_chop", Drink = "drink", Eat = "eat",
        Splash = "splash", Reel = "reel"; // both synthesized by herramientas/sonido_agua.py

    public static readonly (string folder, string[] keys)[] Folders =
    {
        ("musica", new[] { MusicGuild, MusicTown, MusicNight, MusicCave, MusicForest, MusicCrypt, MusicCombat, MusicBoss }),
        ("ambiente", new[] { AmbTavern, AmbFire, AmbWind, AmbBirds, AmbCave, AmbRiver }),
        ("combate", new[] { Swing, SwingSword, SwingBlade, SwingDagger, SwingAxe, SwingSpear, SwingHeavy, HitFlesh, HitArmour, HitSlime,
            Block, Parry, Hurt, Shout, BowDraw, BowRelease, CrossbowRelease, ArrowHit }),
        ("magia", new[] { CastFire, ImpactFire, CastIce, ImpactIce, CastLightning, ImpactLightning, CastDark, ImpactDark,
            CastLight, ImpactLight, CastMana, ImpactMana, Heal, Buff }),
        ("pasos", new[] { StepWood, StepStone, StepDirt, StepGrass }),
        ("ui", new[] { UiClick, UiOpen, UiClose, UiError, Coins, LevelUp, QuestAccept, QuestComplete, GroupReturn }),
        ("mundo", new[] { DoorOpen, DoorClose, Chest, Pickup, Mining, WoodChop, Drink, Eat, Splash, Reel }),
    };

    public static string PathOf(string folder, string key, int n) => $"Sonido/{folder}/{key}_{n}";

    public static string CastOf(Element e) => e switch
    {
        Element.Fire => CastFire, Element.Ice => CastIce, Element.Lightning => CastLightning,
        Element.Dark => CastDark, Element.Light => CastLight, _ => CastMana, // nature and pure mana share one
    };

    public static string ImpactOf(Element e) => e switch
    {
        Element.Fire => ImpactFire, Element.Ice => ImpactIce, Element.Lightning => ImpactLightning,
        Element.Dark => ImpactDark, Element.Light => ImpactLight, _ => ImpactMana,
    };

    public static string SwingOf(WeaponFamily f) => f switch
    {
        WeaponFamily.Sword => SwingSword,
        WeaponFamily.Katana or WeaponFamily.Rapier => SwingBlade,
        WeaponFamily.Dagger => SwingDagger,
        WeaponFamily.Axe => SwingAxe,
        WeaponFamily.Spear => SwingSpear,
        WeaponFamily.Mace or WeaponFamily.Shield => SwingHeavy,
        _ => Swing,
    };
}

// The game's one sound service: recorded clips by key with a random take and a little pitch drift, pooled sources for
// one-shots, music and ambience that cross-fade with where the player is, and footsteps. It watches the two scenes
// (GuildBootstrap, ArenaBootstrap) instead of being called from them, so the few calls it does get are one-liners.
// A key with no file plays nothing and says so (false): the caller keeps its synthesized sound. Never runs under test.
public sealed class GameAudio : MonoBehaviour
{
    public const string MusicVolumeKey = "gremio.volume.music", SfxVolumeKey = "gremio.volume.sfx", AmbienceVolumeKey = "gremio.volume.ambience";
    public const float DefaultMusicVolume = 0.5f, DefaultSfxVolume = 1f, DefaultAmbienceVolume = 0.6f;
    // Mix: the share of its slider each kind of sound plays at.
    const float MusicGain = 0.6f, AmbienceGain = 0.5f, StepGain = 0.4f, UiGain = 0.5f, JingleGain = 0.8f, WorldGain = 0.8f;
    const float SynthPitchShare = 0.3f;   // how much of a synthesized call's pitch a recorded clip follows
    const float PitchDrift = 0.04f;       // random pitch either way on every one-shot
    const float MusicFadeSeconds = 2.5f, AmbienceFadeSeconds = 1.5f;
    // The river is heard by the water: full within RiverNearMetres, gone past RiverFarMetres.
    const float RiverNearMetres = 3f, RiverFarMetres = 22f, RiverGain = 1.3f;
    const float CombatHoldSeconds = 6f;   // combat music stays this long after the last enemy stops chasing
    const float SpellImpactWindow = 4f;   // an area burst this soon after a cast sounds of that cast's element
    const float WalkStride = 0.72f, TrotStride = 1.05f, RunStride = 1.38f, StepMinSpeed = 0.8f, StepMaxSpeed = 20f; // metres per step, metres per second
    AdventurerFigure lastStepFigure;
    int lastFigureSteps;
    bool figureDrivenSteps;
    Vector3 lastWalkerPos;
    const float RepeatGuardSeconds = 1.5f; // the same notice jingle is not repeated sooner
    const int PoolSize = 16, MaxTakes = 12;

    static GameAudio instance;
    static readonly Dictionary<string, AudioClip[]> Loaded = new Dictionary<string, AudioClip[]>();
    static Dictionary<string, string> folderOf;
    static string nextKey;
    static int nextFrame = -1;

    public static float MusicVolume { get => PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume); set => SetVolume(MusicVolumeKey, DefaultMusicVolume, value); }
    public static float SfxVolume { get => PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume); set => SetVolume(SfxVolumeKey, DefaultSfxVolume, value); }
    public static float AmbienceVolume { get => PlayerPrefs.GetFloat(AmbienceVolumeKey, DefaultAmbienceVolume); set => SetVolume(AmbienceVolumeKey, DefaultAmbienceVolume, value); }

    // For the sources that play on their own: 1 with the slider where it comes, so they sound as they were mixed.
    public static float AmbienceScale => AmbienceVolume / DefaultAmbienceVolume;

    // The sliders set these on every GUI event: written and saved only when the value moved (as GameSettings.Volume).
    static void SetVolume(string key, float fallback, float value)
    {
        value = Mathf.Clamp01(value);
        if (PlayerPrefs.HasKey(key) && Mathf.Approximately(PlayerPrefs.GetFloat(key, fallback), value)) return;
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    // Statics outlive a Play session when the editor skips the domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        Loaded.Clear();
        nextKey = null;
        nextFrame = -1;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    static bool Ensure()
    {
        if (instance) return true;
        if (!Application.isPlaying || GameSettings.UnderTest) return false;
        var go = new GameObject("Sonido");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
        return true;
    }

    // ---------- Clips ----------

    public static bool Has(string key) => Takes(key).Length > 0;

    static AudioClip[] Takes(string key)
    {
        if (key == null) return System.Array.Empty<AudioClip>();
        if (Loaded.TryGetValue(key, out var takes)) return takes;
        if (folderOf == null)
        {
            folderOf = new Dictionary<string, string>();
            foreach (var (folder, keys) in Snd.Folders)
                foreach (var k in keys) folderOf[k] = folder;
        }
        var list = new List<AudioClip>();
        if (folderOf.TryGetValue(key, out var f))
            for (int n = 1; n <= MaxTakes; n++)
            {
                var clip = Resources.Load<AudioClip>(Snd.PathOf(f, key, n));
                if (!clip) break;
                list.Add(clip);
            }
        return Loaded[key] = list.ToArray();
    }

    static AudioClip Take(string key)
    {
        var takes = Takes(key);
        return takes.Length == 0 ? null : takes[Random.Range(0, takes.Length)];
    }

    // ---------- One-shots ----------

    // Plays a take of the key flat (no position). False when there is no such clip or no service (tests).
    public static bool Play(string key, float volume = 1f, float pitch = 1f) => Ensure() && instance.Emit(key, null, volume, pitch);

    // The same, heard from a place in the world.
    public static bool PlayAt(string key, Vector3 at, float volume = 1f, float pitch = 1f) => Ensure() && instance.Emit(key, at, volume, pitch);

    // Names the recorded sound for the next synthesized one of this frame: the caller knows what the blow is
    // (an axe on a trunk) where CombatFx only knows "a thud".
    public static void Next(string key)
    {
        nextKey = key;
        nextFrame = Time.frameCount;
    }

    // CombatFx's synthesized clips come through here: the recorded sound that stands for one, if its file exists.
    public static bool TrySynth(AudioClip synth, float volume, float pitch)
    {
        if (!synth || !Ensure()) return false;
        string key;
        if (nextKey != null && nextFrame == Time.frameCount) { key = nextKey; nextKey = null; }
        else key = instance.KeyForSynth(synth.name, volume, pitch);
        return key != null && instance.Emit(key, null, volume, Mathf.Lerp(1f, pitch, SynthPitchShare));
    }

    // CombatFx gives no more than the clip it would play; its two metal sounds and its two rings are told apart by how
    // it plays them (Block 0.8 against Deflect 0.6; Parry at pitch 1 against AreaBurst at 0.7).
    // shortcut: breaks if CombatFx changes those numbers, upgrade to explicit keys when vfx.patch has landed.
    string KeyForSynth(string synthName, float volume, float pitch)
    {
        switch (synthName)
        {
            case "whoosh": return Snd.Swing;
            case "thud": return Snd.HitFlesh;
            case "slosh": return Snd.HitSlime;
            case "clank": return volume >= 0.75f ? Snd.Block : Snd.HitArmour;
            case "ring": return pitch >= 0.9f ? Snd.Parry : Snd.ImpactOf(Time.time - lastCastAt <= SpellImpactWindow ? lastCastElement : Element.None);
            case "hurt": return Snd.Hurt;
            case "pick": return Snd.Mining;
            default: return null; // the horn, the drip: no recording, they stay synthesized
        }
    }

    AudioSource[] pool;
    int poolNext;

    bool Emit(string key, Vector3? at, float volume, float pitch)
    {
        var clip = Take(key);
        if (!clip) return false;
        AudioSource src = null;
        for (int i = 0; i < pool.Length && !src; i++)
        {
            var candidate = pool[(poolNext + i) % pool.Length];
            if (!candidate.isPlaying) src = candidate;
        }
        if (!src) src = pool[poolNext]; // all busy: the oldest gives way
        poolNext = (System.Array.IndexOf(pool, src) + 1) % pool.Length;
        src.transform.position = at ?? Vector3.zero;
        src.spatialBlend = at.HasValue ? 1f : 0f;
        src.pitch = pitch * Random.Range(1f - PitchDrift, 1f + PitchDrift);
        src.volume = Mathf.Clamp01(volume) * SfxVolume;
        src.clip = clip;
        src.Play();
        return true;
    }

    // ---------- Music and ambience ----------

    // A looping bed that cross-fades between keys. A track pushed out keeps its place for when it comes back
    // (the forest theme goes on after a fight instead of starting over).
    sealed class Bed
    {
        readonly AudioSource[] src = new AudioSource[2];
        readonly float[] level = new float[2];
        int live;
        string key;

        public Bed(GameObject host)
        {
            for (int i = 0; i < 2; i++)
            {
                src[i] = host.AddComponent<AudioSource>();
                src[i].playOnAwake = false;
                src[i].loop = true;
                src[i].spatialBlend = 0f;
                src[i].ignoreListenerPause = true;
                src[i].volume = 0f;
            }
        }

        public void Set(string next)
        {
            if (next == key) return;
            key = next;
            var clip = Take(next);
            int other = live ^ 1;
            live = other;
            if (clip && src[live].clip == clip) src[live].UnPause();
            else
            {
                src[live].Stop();
                src[live].clip = clip;
                level[live] = 0f;
            }
            if (clip && !src[live].isPlaying) src[live].Play();
        }

        public void Tick(float dt, float volume, float seconds)
        {
            for (int i = 0; i < 2; i++)
            {
                float target = i == live && src[i].clip ? 1f : 0f;
                level[i] = Mathf.MoveTowards(level[i], target, dt / seconds);
                src[i].volume = level[i] * volume;
                if (i != live && level[i] <= 0f && src[i].isPlaying) src[i].Pause();
            }
        }
    }

    Bed music, ambienceA, ambienceB, riverBed;
    float riverLevel, riverHeard;
    GuildBootstrap guild;
    ArenaBootstrap arena;
    ArenaPlayer arenaPlayer;
    CharacterController walker;
    float nextLookAt, lastFightAt = float.NegativeInfinity, lastCastAt = float.NegativeInfinity, stepLeft = TrotStride;
    Element lastCastElement;
    bool cursorFree = true;
    int lastHot;
    float sceneFoundAt;
    UnityEngine.SceneManagement.Scene searchedScene;
    readonly Dictionary<string, float> lastNoticeAt = new Dictionary<string, float>();

    void Awake()
    {
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("Voz");
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 3f;
            s.maxDistance = 35f;
            s.dopplerLevel = 0f;
            pool[i] = s;
        }
        music = new Bed(gameObject);
        ambienceA = new Bed(gameObject);
        ambienceB = new Bed(gameObject);
        riverBed = new Bed(gameObject);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        riverHeard = Mathf.MoveTowards(riverHeard, riverLevel, dt * 0.5f); // walking to the bank swells it, not steps
        if (Time.unscaledTime >= nextLookAt)
        {
            nextLookAt = Time.unscaledTime + 0.5f;
            FindScene();
            ChooseBeds();
        }
        music.Tick(dt, MusicVolume * MusicGain, MusicFadeSeconds);
        ambienceA.Tick(dt, AmbienceVolume * AmbienceGain, AmbienceFadeSeconds);
        ambienceB.Tick(dt, AmbienceVolume * AmbienceGain, AmbienceFadeSeconds);
        riverBed.Tick(dt, AmbienceVolume * AmbienceGain * RiverGain * riverHeard, AmbienceFadeSeconds);
        Footsteps();
        Interface();
    }

    void FindScene()
    {
        if (!guild && !arena) walker = null;
        // Once a scene's bootstrap is found the other one is not looked for again until the scene changes.
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        bool search = (!guild && !arena) || scene != searchedScene;
        searchedScene = scene;
        if (search && !arena)
        {
            arena = FindAnyObjectByType<ArenaBootstrap>();
            if (arena) { sceneFoundAt = Time.unscaledTime; lastFightAt = float.NegativeInfinity; }
        }
        if (search && !guild)
        {
            guild = FindAnyObjectByType<GuildBootstrap>();
            if (guild && guild.IsInventoryHost) guild = null; // the arena's Tab inventory, not a guild
            if (guild) { sceneFoundAt = Time.unscaledTime; guild.Logged += OnGuildLog; }
        }
        var player = arena ? arena.Player : null;
        if (player != arenaPlayer)
        {
            arenaPlayer = player;
            walker = null;
            if (player) { player.Swung += OnSwung; player.Moved += OnMoved; }
        }
        if (!walker)
        {
            if (arenaPlayer) walker = arenaPlayer.GetComponent<CharacterController>();
            else if (guild)
            {
                var listener = FindAnyObjectByType<AudioListener>();
                if (listener) walker = listener.GetComponentInParent<CharacterController>();
            }
        }
    }

    void ChooseBeds()
    {
        string track = null, a = null, b = null;
        if (arena)
        {
            bool boss = false, fight = false;
            foreach (var e in arena.Enemies)
            {
                if (!e || e.PerceptionOfPlayer != Awareness.Alert) continue;
                fight = true;
                if (e.Spec != null && e.Spec.IsBoss) boss = true;
            }
            if (fight) lastFightAt = Time.time;
            bool fighting = Time.time - lastFightAt <= CombatHoldSeconds && (!arena.Player || arena.Player.Alive);
            if (arena.InCrypt) { track = Snd.MusicCrypt; a = Snd.AmbCave; }
            else if (arena.InForestOuting) { track = Snd.MusicForest; a = arena.ForestIsNight ? null : Snd.AmbBirds; b = Snd.AmbWind; }
            else if (arena.Cave != null) { track = Snd.MusicCave; a = Snd.AmbCave; }
            else a = Snd.AmbWind; // the training yard: quiet until someone attacks
            if (fighting) track = boss ? Snd.MusicBoss : Snd.MusicCombat;
        }
        else if (guild)
        {
            if (guild.MainMenuOpen) track = Snd.MusicGuild;
            else
            {
                bool indoors = GuildHall.IsInBuilding(guild.BossPosition);
                bool night = guild.Guild != null && guild.Guild.IsNight;
                track = night ? Snd.MusicNight : indoors ? Snd.MusicGuild : Snd.MusicTown;
                // amb_tavern (a pub recording) carries its own music under the murmur and clashed with ours: fire only indoors.
                if (indoors) a = Snd.AmbFire;
                else if (!guild.IsInTownHouse(guild.BossPosition)) { a = Snd.AmbWind; b = night ? null : Snd.AmbBirds; }
            }
        }
        music.Set(track);
        ambienceA.Set(a);
        ambienceB.Set(b);
        ChooseRiver();
    }

    void ChooseRiver()
    {
        var map = arena && arena.InForestOuting ? arena.ForestMap : null;
        var p = arena && arena.Player ? arena.Player.transform.position : Vector3.zero;
        float d = map != null ? RiverWater.NearestWaterMetres(map, p.x, p.z, RiverFarMetres) : RiverFarMetres;
        riverLevel = 1f - Mathf.InverseLerp(RiverNearMetres, RiverFarMetres, d);
        riverBed.Set(riverLevel > 0f ? Snd.AmbRiver : null);
    }

    // ---------- The player's weapon ----------

    // ArenaPlayer raises Swung just before it asks CombatFx for the whoosh: name what that whoosh really is.
    void OnSwung(int hand, bool heavy)
    {
        var p = arenaPlayer;
        if (!p || p.Loadout == null) return;
        var recipe = p.Cast?.Recipe;
        if (recipe != null)
        {
            bool magic = SkillRules.NeedsFocus(recipe) || recipe.Element != Element.None;
            string cast = SkillRules.Heals(recipe) ? Snd.Heal
                : recipe.Has(SkillEffectKind.Provoke) ? Snd.Shout
                : recipe.Has(SkillEffectKind.Grant) && recipe.Shape is SkillShape.Self or SkillShape.Ally ? Snd.Buff
                : magic ? Snd.CastOf(recipe.Element)
                : null; // a skill of the weapon itself: its swing, below
            if (cast != null)
            {
                if (magic) { lastCastElement = recipe.Element; lastCastAt = Time.time; }
                Next(cast);
                return;
            }
        }
        if (p.Loadout.IsMagic) { Next(Snd.CastMana); lastCastElement = Element.None; lastCastAt = Time.time; return; }
        var weapon = hand == 1 && p.Loadout.Off != null ? p.Loadout.Off : p.Loadout.Main;
        if (p.Loadout.IsRanged) Next(weapon.Family == WeaponFamily.Bow ? Snd.BowRelease : Snd.CrossbowRelease);
        else Next(Snd.SwingOf(weapon.Family));
    }

    void OnMoved(PlayerMove move)
    {
        if (move == PlayerMove.ChargeStart && arenaPlayer && arenaPlayer.Loadout != null && arenaPlayer.Loadout.Draws)
            Emit(Snd.BowDraw, null, WorldGain, 1f);
    }

    // ---------- Footsteps ----------

    void Footsteps()
    {
        if (!walker || !walker.enabled || !walker.isGrounded || Time.timeScale <= 0f) return;
        if (arenaPlayer && !arenaPlayer.Alive) return;
        // Real displacement, not walker.velocity: that keeps the last Move's value when a menu stops calling Move,
        // so steps went on sounding with the board or the counter open.
        Vector3 pos = walker.transform.position, moved = pos - lastWalkerPos;
        lastWalkerPos = pos;
        float speed = Time.deltaTime > 0f ? new Vector2(moved.x, moved.z).magnitude / Time.deltaTime : 0f;
        if (speed > StepMaxSpeed) speed = 0f; // a teleport (door, scene change), not a step

        bool sprint = (arenaPlayer && arenaPlayer.Sprinting) || (guild && guild.BossGait == Gait.Run);
        bool sneak = arenaPlayer && arenaPlayer.Sneaking;
        bool walk = (arenaPlayer && arenaPlayer.WalkToggled && !sprint) || (guild && guild.BossGait == Gait.Walk);
        float stride = sprint ? RunStride : walk ? WalkStride : TrotStride;

        var fig = arenaPlayer && arenaPlayer.Body ? arenaPlayer.Body.Figure : guild ? guild.PlayerFigure : null;
        if (fig != lastStepFigure)
        {
            lastStepFigure = fig;
            lastFigureSteps = fig ? fig.LocomotionStepCount : 0;
            figureDrivenSteps = false;
        }
        if (fig != null && fig.Clips != null && fig.Clips.LocomotionWeight <= 0.05f)
            figureDrivenSteps = false;

        if (speed < StepMinSpeed)
        {
            if (fig) lastFigureSteps = fig.LocomotionStepCount;
            stepLeft = Mathf.Min(stepLeft, stride * 0.5f);
            return;
        }

        if (fig != null)
        {
            int curSteps = fig.LocomotionStepCount;
            if (curSteps != lastFigureSteps)
            {
                lastFigureSteps = curSteps;
                figureDrivenSteps = true;
                stepLeft = stride;
                Emit(Ground(), null, StepGain * (sneak ? 0.35f : sprint ? 1.3f : 1f), 1f);
                return;
            }
        }

        stepLeft -= speed * Time.deltaTime;
        if (figureDrivenSteps && stepLeft > -stride * 0.45f) return;
        if (stepLeft > 0f) return;
        figureDrivenSteps = false;
        stepLeft = stride;
        Emit(Ground(), null, StepGain * (sneak ? 0.35f : sprint ? 1.3f : 1f), 1f);
    }

    // shortcut: the floor is guessed from the place, not from what is underfoot (a stone road in town sounds of
    // earth); upgrade to a ray and a surface tag per floor when the town gets paving that matters.
    string Ground()
    {
        if (arena) return arena.InCrypt || (!arena.InForestOuting && arena.Cave != null) ? Snd.StepStone : arena.InForestOuting ? Snd.StepGrass : Snd.StepDirt;
        return GuildHall.IsInBuilding(walker.transform.position) ? Snd.StepWood : Snd.StepDirt;
    }

    // ---------- Interface ----------

    // The menus are IMGUI and have no shared button: a control taking the mouse is a click, and the pointer being
    // freed or caught is a panel opening or closing.
    void Interface()
    {
        bool free = Cursor.lockState != CursorLockMode.Locked;
        int hot = GUIUtility.hotControl;
        if (free && hot != 0 && lastHot == 0) Emit(Snd.UiClick, null, UiGain, 1f);
        lastHot = hot;
        if (free == cursorFree) return;
        cursorFree = free;
        if ((guild || arena) && Time.unscaledTime - sceneFoundAt > 1f) Emit(free ? Snd.UiOpen : Snd.UiClose, null, UiGain, 1f);
    }

    // The guild tells what happens only as lines of its log; the jingles hang from their wording.
    // shortcut: tied to the text of GuildBootstrap's Log calls (most are Spanish in both languages), upgrade to a typed event if those lines get reworded.
    void OnGuildLog(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        string key =
            line.Contains("sube a nivel") || line.Contains("Aprendiste") || line.StartsWith("Learned ") ? Snd.LevelUp
            : line.Contains("Falta dinero") || line.StartsWith("Not enough coin") || line.Contains("No se pudo") || line.Contains("está llena") || line.Contains("no presta") ? Snd.UiError
            : line.Contains("volvió") || line.Contains("vuelve ·") ? Snd.GroupReturn
            : line.Contains("cumplido") || line.Contains("Terminó la obra") ? Snd.QuestComplete
            : line.Contains("Misión lista") || line.Contains("aprueba el grupo") ? Snd.QuestAccept
            : line.Contains("compró") || line.Contains("pagó") || line.Contains(" bought ") || line.Contains(" paid ") || line.Contains("Botín en cobre") || line.Contains("prestó") ? Snd.Coins
            : null;
        if (key == null) return;
        if (lastNoticeAt.TryGetValue(key, out float at) && Time.unscaledTime - at < RepeatGuardSeconds) return;
        lastNoticeAt[key] = Time.unscaledTime;
        Emit(key, null, key == Snd.Coins || key == Snd.UiError ? UiGain : JingleGain, 1f);
    }

    // ---------- Options ----------

    // Three sliders for the options panel, under the master volume (GuildBootstrap.Pause).
    public static void DrawVolumeSliders()
    {
        MusicVolume = Slider(Loc.T("Música", "Music"), MusicVolume);
        SfxVolume = Slider(Loc.T("Efectos", "Sound effects"), SfxVolume);
        AmbienceVolume = Slider(Loc.T("Ambiente", "Ambience"), AmbienceVolume);
    }

    static float Slider(string label, float value)
    {
        float s = UiTheme.Scale;
        float rowGap = Mathf.Round(6f * s);
        float ctrlW = Mathf.Round(340f * s);
        float valW = Mathf.Round(52f * s);
        GUILayout.Space(rowGap);
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, UiTheme.WindowText, GUILayout.ExpandWidth(true));
        float next = GUILayout.HorizontalSlider(value, 0f, 1f, GUILayout.Width(ctrlW - valW));
        GUILayout.Label($"{Mathf.RoundToInt(value * 100f)}%", UiTheme.WindowText, GUILayout.Width(valW));
        GUILayout.EndHorizontal();
        return next;
    }
}

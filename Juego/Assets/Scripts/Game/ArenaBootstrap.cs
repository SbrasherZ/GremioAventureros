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
    const int Tokens = 2;            // enemies that may be attacking at once
    static readonly Vector3 PlayerStart = new Vector3(0, 0, -6.5f);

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
    public int Variant { get; private set; }
    enum OutingState { None, Fighting, WaveBreak, Won, Lost, Abandoned }

    public Outing ActiveOuting { get; private set; }
    public int OutingWaveIndex { get; private set; }
    public int OutingWaveCount => outingWaves?.Length ?? 0;
    public bool OutingWon => outingState == OutingState.Won;
    public bool OutingLost => outingState == OutingState.Lost;
    public bool OutingEnded => outingState is OutingState.Won or OutingState.Lost or OutingState.Abandoned;
    public IReadOnlyList<Adventurer> OutingFallen => outingFallen;

    public event Action<ArenaEnemy> EnemyKilled;
    float restartAt = -1;
    OutingState outingState;
    WaveKind[] outingWaves;
    float outingStartUnscaled, nextOutingStepAt;
    readonly List<Adventurer> outingFallen = new List<Adventurer>();
    readonly Dictionary<ArenaEnemy, Adventurer> outingCompanions = new Dictionary<ArenaEnemy, Adventurer>();
    readonly System.Random rng = new System.Random();

    // Booted only when this is the scene being played (opened in the editor and Play pressed). From the guild, K loads it
    // through SceneSwitch, which boots it.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (SceneManager.GetActiveScene().name == SceneName) Boot();
    }

    internal static void Boot() => new GameObject("Arena").AddComponent<ArenaBootstrap>();

    void Start()
    {
        if (Camera.main) Destroy(Camera.main.gameObject);
        BuildYard();
        Fx = CombatFx.Create(transform);
        Player = ArenaPlayer.Create(this, PlayerStart, 0);
        Player.Moved += m => { for (int i = 0; i < Enemies.Count; i++) if (Enemies[i]) Enemies[i].See(m); };
        Player.Note += Note;
        SelectLoadout(0, 0);
        Cursor.lockState = CursorLockMode.Locked;
        outingStartUnscaled = Time.unscaledTime;
        if (Outing.Current != null)
        {
            var outing = Outing.Current;
            Outing.Current = null;
            BeginOuting(outing);
        }
        else
        {
            StartWave(WaveKind.OneSlime);
        }
    }

    void Update()
    {
        tokens.RemoveAll(e => !e || !e.Alive || e.Ally || (!e.Dueling && e.Foe != null));
        Enemies.RemoveAll(e => !e);
        if (Party.Length > 0 && Array.TrueForAll(Party, p => !p)) Party = Array.Empty<ArenaEnemy>();
        UpdatePuddles();
        if (ActiveOuting != null)
        {
            if (outingState == OutingState.Fighting && !WaveCleared && !Enemies.Exists(e => !e.Ally && e.Alive))
            {
                WaveCleared = true;
                if (OutingWaveIndex + 1 < outingWaves.Length)
                {
                    outingState = OutingState.WaveBreak;
                    nextOutingStepAt = Time.unscaledTime + OutingTuning.WaveBreakSeconds;
                    Banner($"¡Oleada {OutingWaveIndex + 1} de {outingWaves.Length} superada!  +{WaveXp} de experiencia", OutingTuning.WaveBreakSeconds);
                }
                else
                {
                    outingState = OutingState.Won;
                    nextOutingStepAt = Time.unscaledTime + OutingTuning.ReturnDelaySeconds;
                    Banner("Contrato cumplido", OutingTuning.ReturnDelaySeconds);
                    Note("Contrato cumplido");
                }
            }
            else if (outingState == OutingState.WaveBreak && Time.unscaledTime >= nextOutingStepAt)
            {
                outingState = OutingState.Fighting;
                StartOutingWave(OutingWaveIndex + 1);
            }
            else if ((outingState == OutingState.Won || outingState == OutingState.Lost) && Time.unscaledTime >= nextOutingStepAt)
            {
                FinishOutingAndReturn();
                return;
            }
        }
        else
        {
            if (restartAt > 0 && Time.unscaledTime >= restartAt) { restartAt = -1; StartWave(Wave, WaveSeed); }
            if (!WaveCleared && restartAt < 0 && Enemies.Exists(e => !e.Ally) && !Enemies.Exists(e => !e.Ally && e.Alive))
            {
                WaveCleared = true;
                Banner($"¡Oleada superada!  +{WaveXp} de experiencia", 4);
            }
        }
        Keys(Keyboard.current);
        Floaters();
    }

    static readonly Key[] WaveKeys = { Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7 };
    static readonly Key[] LoadoutKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };

    void Keys(Keyboard k)
    {
        if (k == null) return;
        bool inOuting = ActiveOuting != null;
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
        // Alt + 1-8: loadouts; 1-5 alone: the skills.
        bool alt = k.altKey.isPressed;
        for (int i = 0; i < LoadoutKeys.Length; i++)
        {
            if (!k[LoadoutKeys[i]].wasPressedThisFrame) continue;
            if (alt) SelectLoadout(i, i == LoadoutIndex ? Variant + 1 : 0);
            else if (i < Player.Skills.Slots.Length && SkillsAvailable && Player.InputEnabled) Player.UseSkill(i);
        }
        if (k.tabKey.wasPressedThisFrame) ShowNumbers = !ShowNumbers;
        if (k.cKey.wasPressedThisFrame) ToggleBuildPanel();
        if (k.escapeKey.wasPressedThisFrame && !BuildPanelOpen) Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ? CursorLockMode.None : CursorLockMode.Locked;
        if (k.kKey.wasPressedThisFrame)
        {
            if (inOuting) AbandonOuting();
            else ToGuild();
        }
    }

    // Back to the guild: the guild boots again from its save, as when the game opens.
    public static void ToGuild()
    {
        Time.timeScale = 1;
        SceneSwitch.Load(GuildScene, GuildBootstrap.BootAll);
    }

    // ---------- Loadouts ----------

    // Eight ways to hold weapons, each in three versions (fixed seeds across rarities) to see the generator's variety.
    public static readonly string[] LoadoutNames = { "Espada y escudo", "Dos armas", "A dos manos", "Arco", "Bastón", "Ballesta de repetición", "Varita y orbe", "Grimorio y orbe" };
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

    public void SelectLoadout(int index, int variant)
    {
        LoadoutIndex = index;
        Variant = variant % 3;
        Player.Equip(LoadoutFor(index, Variant));
        var l = Player.Loadout;
        Note($"{LoadoutNames[index]}: {DisplayText.WeaponName(l.Main)} [{DisplayText.Of(l.Main.Rarity)}]" + (l.Off != null ? $" + {DisplayText.WeaponName(l.Off)} [{DisplayText.Of(l.Off.Rarity)}]" : "") + $" · equipo {DisplayText.Of(l.WeightClass)}");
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
        Banner($"{WaveNames[(int)kind]}" + (kind == WaveKind.Mixed ? $" (semilla {WaveSeed})" : ""), 2.5f);
        Note($"Oleada: {WaveNames[(int)kind]} · {specs.Count} enemigos");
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
        var playerFlat = new Vector3(Player.transform.position.x, 0, Player.transform.position.z);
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

    void BeginOuting(Outing outing)
    {
        ActiveOuting = outing;
        outingWaves = OutingRules.Waves(outing.Mission, new System.Random(outing.Seed));
        OutingWaveIndex = 0;
        outingState = OutingState.Fighting;
        outingFallen.Clear();
        outingCompanions.Clear();

        var duelists = new Duelist[outing.Party.Length];
        var names = new string[outing.Party.Length];
        for (int i = 0; i < outing.Party.Length; i++)
        {
            duelists[i] = OutingRules.Companion(outing.Party[i]);
            names[i] = outing.Party[i].Name;
        }
        SpawnParty(duelists, names);
        for (int i = 0; i < Party.Length && i < outing.Party.Length; i++)
            outingCompanions[Party[i]] = outing.Party[i];

        StartOutingWave(0);
    }

    void StartOutingWave(int index)
    {
        OutingWaveIndex = index;
        var kind = outingWaves[index];
        int waveSeed = 1 + Math.Abs((ActiveOuting.Seed * 397) ^ (index * 7919)) % 99999;
        StartWave(kind, waveSeed);
        Banner($"Oleada {index + 1} de {outingWaves.Length}: {WaveNames[(int)kind]}", 2.5f);
    }

    void AbandonOuting()
    {
        if (outingState == OutingState.Won || outingState == OutingState.Lost)
        {
            FinishOutingAndReturn();
            return;
        }
        if (outingState == OutingState.Abandoned) return;
        outingState = OutingState.Abandoned;
        Banner("Salida abandonada: el contrato vuelve al tablón", 2);
        Note("Salida abandonada: el contrato vuelve al tablón");
        FinishOutingAndReturn();
    }

    void FinishOutingAndReturn()
    {
        Outing.PendingReturn = new OutingReturn(
            ActiveOuting,
            outingState == OutingState.Won,
            outingState == OutingState.Abandoned,
            outingFallen.ToArray(),
            Math.Max(0, Time.unscaledTime - outingStartUnscaled));
        ToGuild();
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

    public ArenaEnemy Spawn(EnemySpec spec, Vector3 at, bool ally = false)
    {
        var d = Player.transform.position - at;
        float yaw = ally ? Player.Yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        var e = ArenaEnemy.Spawn(this, spec, Clamp(at, 0.6f), yaw, ally);
        Enemies.Add(e);
        return e;
    }

    public void Killed(ArenaEnemy e)
    {
        if (e.Dueling) { DuelOver(e); return; }
        if (e.Ally)
        {
            if (ActiveOuting != null && outingCompanions.TryGetValue(e, out var adv) && !outingFallen.Contains(adv))
                outingFallen.Add(adv);
            Note($"{e.Name} cae");
            return;
        }
        Kills++;
        WaveXp += e.Spec.Xp;
        TotalXp += e.Spec.Xp;
        Floating(e, $"+{e.Spec.Xp} exp", new Color(0.6f, 1f, 0.6f));
        Note($"{e.Name} derrotado: +{e.Spec.Xp} de experiencia");
        // A big slime splits in two small ones; an elemental slime leaves a puddle of its element.
        if (e.Spec.Splits)
            for (int i = 0; i < 2; i++)
            {
                var small = new EnemySpec { Species = Species.Slime, Element = e.Spec.Element, Small = true, Seed = e.Spec.Seed + i + 1 };
                Spawn(small, e.transform.position + new Vector3(i == 0 ? -0.6f : 0.6f, 0, 0));
            }
        if (e.Spec.Species == Species.Slime && e.Spec.Element != Element.None) Puddle(e.transform.position, e.Spec.Element, e.Spec.Small ? 0.8f : 1.3f);
        EnemyKilled?.Invoke(e);
    }

    // A coward's call or the chief's horn: more come through the gate furthest from the player.
    public void Reinforce(ArenaEnemy caller, int count)
    {
        if (caller.Ally) return;
        var gates = new[] { new Vector3(0, 0, Half - 0.6f), new Vector3(Half - 0.6f, 0, 0), new Vector3(-Half + 0.6f, 0, 0) };
        var from = gates[0];
        foreach (var g in gates) if ((g - Player.transform.position).sqrMagnitude > (from - Player.transform.position).sqrMagnitude) from = g;
        for (int i = 0; i < count; i++)
            Spawn(EnemyGenerator.Reinforcement(caller.Spec, rng.Next()), from + new Vector3(i * 1.2f, 0, 0));
    }

    public void PlayerDied()
    {
        Deaths++;
        if (ActiveOuting != null)
        {
            if (outingState is OutingState.Won or OutingState.Lost or OutingState.Abandoned) return;
            outingState = OutingState.Lost;
            nextOutingStepAt = Time.unscaledTime + OutingTuning.ReturnDelaySeconds;
            Banner("Derrota", OutingTuning.ReturnDelaySeconds);
            Note("Derrota");
            return;
        }
        Banner("Has caído. La oleada empieza de nuevo…", 2.5f);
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

    public Vector3 Clamp(Vector3 p, float radius)
    {
        float m = Half - radius;
        return new Vector3(Mathf.Clamp(p.x, -m, m), p.y, Mathf.Clamp(p.z, -m, m));
    }

    public bool Inside(Vector3 p, float margin) => Mathf.Abs(p.x) <= Half - margin && Mathf.Abs(p.z) <= Half - margin;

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
        go.transform.position = new Vector3(at.x, 0.01f, at.z);
        go.transform.localScale = new Vector3(radius, 1, radius);
        CombatFx.Aura(go.transform, e, 0.5f, 0.2f);
        puddles.Add(new Pool { At = at, Radius = radius, Element = e, Until = Time.time + 6, Visual = go });
    }

    void UpdatePuddles()
    {
        for (int i = puddles.Count - 1; i >= 0; i--)
        {
            var p = puddles[i];
            if (Time.time > p.Until) { Destroy(p.Visual); puddles.RemoveAt(i); continue; }
            var d = Player.transform.position - p.At;
            d.y = 0;
            if (d.magnitude > p.Radius || Time.time < p.NextTick || !Player.Alive) continue;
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
    public static void Load(string scene, Action boot)
    {
        void Loaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != scene) return;
            SceneManager.sceneLoaded -= Loaded;
            boot();
        }
        SceneManager.sceneLoaded += Loaded;
        SceneManager.LoadScene(scene);
    }
}

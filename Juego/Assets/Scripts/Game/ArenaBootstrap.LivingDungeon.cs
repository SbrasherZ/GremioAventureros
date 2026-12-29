using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class ArenaBootstrap
{
    sealed class ActiveTrapNode
    {
        public Vector3 Position;
        public TrapState State;
        public GameObject Marker;
    }

    sealed class ActiveShrineNode
    {
        public Vector3 Position;
        public ShrineKind Kind;
        public bool Used;
        public GameObject Root;
        public Light Glow;
    }

    sealed class ActiveLockedChestNode
    {
        public Vector3 Position;
        public GameObject Root;
        public Transform Lid;
        public Light Glow;
        public bool Opened;
    }

    readonly List<ActiveTrapNode> caveTraps = new List<ActiveTrapNode>();
    readonly List<ActiveShrineNode> caveShrines = new List<ActiveShrineNode>();
    readonly List<ActiveLockedChestNode> lockedChests = new List<ActiveLockedChestNode>();

    void ClearLivingDungeonNodes()
    {
        caveTraps.Clear();
        caveShrines.Clear();
        lockedChests.Clear();
        DungeonKeys.Reset();
    }

    void SpawnLockedBossChest(Vector3 centre, int chamberIndex, Transform parent)
    {
        var pos = BesideCentre(centre, ChestOffsets);
        var root = BlenderPropLoader.Instantiate($"Modelos/Mazmorra/CofreJefe_v{Mathf.Abs(chamberIndex) & 1}", "LockedBossChest");
        Transform lid = null;
        if (root)
        {
            root.transform.SetParent(parent, true);
            root.transform.position = pos;
            lid = root.transform.Find("Tapa") ?? root.transform.Find("Lid");
        }
        else
        {
            root = new GameObject("LockedBossChest");
            root.transform.SetParent(parent, true);
            root.transform.position = pos;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body.transform.localScale = new Vector3(0.95f, 0.65f, 0.65f);
            var br = body.GetComponent<Renderer>();
            if (br) br.sharedMaterial = ProceduralMesh.MaterialFor(new Color(0.55f, 0.38f, 0.14f), 0.35f, Color.black, false);
            lid = body.transform;
        }

        var lGo = new GameObject("LockedChestGlow");
        lGo.transform.SetParent(root.transform, false);
        lGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.80f, 0.25f);
        l.range = 5.5f;
        l.intensity = 1.4f;
        l.shadows = LightShadows.None;

        lockedChests.Add(new ActiveLockedChestNode { Position = pos, Root = root, Lid = lid, Glow = l, Opened = false });
    }

    void TryDropBossKey(ArenaEnemy e)
    {
        if (e == null || !IsGuildOuting || DungeonKeys.HasBossKey) return;
        if (!lockedChests.Exists(c => !c.Opened)) return; // an errand's forest or crypt has no sealed chest to look for
        if (!e.Spec.IsBoss && e.Spec.Elite == EliteKind.None) return;
        if (!DungeonKeys.GrantKey()) return;
        GuildSfx.PlayCoinClink();
        Floating(e, Loc.T("¡Llave de Jefe!", "Boss Key!"), new Color(1f, 0.86f, 0.24f));
        Banner(Loc.T("¡OBTUVISTE LA LLAVE DE JEFE!", "BOSS KEY OBTAINED!"), 2.8f);
        Note(Loc.T("Encontraste una Llave de Jefe. Busca el Cofre Sellado.", "Found a Boss Key. Look for the Locked Boss Chest."));
    }

    static readonly (float x, float z)[] ShrineOffsets = { (2.4f, 1.2f), (-2.4f, 1.2f), (2.4f, -1.2f), (-2.4f, -1.2f) };

    static readonly (float x, float z)[] ChestOffsets = { (-2.4f, 1.4f), (2.4f, 1.4f), (-2.4f, -1.4f), (2.4f, -1.4f) };

    // Beside the campfire or the core, on whichever side is not rock.
    Vector3 BesideCentre(Vector3 centre, (float x, float z)[] sides)
    {
        var pos = centre;
        foreach (var (x, z) in sides)
        {
            pos = centre + new Vector3(x, 0f, z);
            var (cx, cz) = Cave.WorldToCell(pos.x, pos.z);
            if (Cave.Walkable(cx, cz)) break;
        }
        return pos;
    }

    void SpawnCaveShrine(Vector3 centre, int chamberIndex, Transform parent)
    {
        var kind = ShrineRules.Roll(ActiveOuting?.Seed ?? 1, chamberIndex);
        var pos = BesideCentre(centre, ShrineOffsets);
        var root = new GameObject($"Shrine_{kind}");
        root.transform.SetParent(parent, true);
        root.transform.position = pos;

        Color tint = kind switch
        {
            ShrineKind.WarAltar => new Color(1f, 0.35f, 0.25f),
            ShrineKind.ManaSpring => new Color(0.28f, 0.72f, 1f),
            ShrineKind.FortuneShrine => new Color(1f, 0.84f, 0.22f),
            ShrineKind.BloodPact => new Color(0.75f, 0.12f, 0.32f),
            _ => new Color(0.42f, 1f, 0.72f),
        };

        var ped = BlenderPropLoader.Instantiate($"Modelos/Mazmorra/Santuario_v{Mathf.Abs(chamberIndex) & 1}", "SantuarioBase");
        if (ped)
        {
            ped.transform.SetParent(root.transform, false);
            ped.transform.localPosition = Vector3.zero;
        }
        else
        {
            ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(ped.GetComponent<Collider>());
            ped.transform.SetParent(root.transform, false);
            ped.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            ped.transform.localScale = new Vector3(0.75f, 0.45f, 0.75f);
            var pedR = ped.GetComponent<Renderer>();
            if (pedR) pedR.sharedMaterial = ProceduralMesh.MaterialFor(new Color(0.28f, 0.28f, 0.32f), 0.1f, Color.black, false);
        }

        var crystal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(crystal.GetComponent<Collider>());
        crystal.transform.SetParent(root.transform, false);
        crystal.transform.localPosition = new Vector3(0f, 1.38f, 0f);
        crystal.transform.localScale = new Vector3(0.32f, 0.54f, 0.32f);
        var cryR = crystal.GetComponent<Renderer>();
        if (cryR) cryR.sharedMaterial = CombatFx.Transparent(new Color(tint.r, tint.g, tint.b, 0.88f), tint * 2.2f);

        var lGo = new GameObject("ShrineGlow");
        lGo.transform.SetParent(root.transform, false);
        lGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = tint;
        l.range = 6.5f;
        l.intensity = 1.6f;
        l.shadows = LightShadows.None;

        caveShrines.Add(new ActiveShrineNode { Position = pos, Kind = kind, Root = root, Glow = l });
    }

    void PopulateCaveTraps(CaveMap map, Transform parent)
    {
        caveTraps.Clear();
        if (map == null || map.Features == null) return;
        int seed = ActiveOuting?.Seed ?? 1;
        int idx = 0;
        foreach (var f in map.Features)
        {
            if (f.Kind != CaveFeatureKind.TrapSpot) continue;
            var (wx, wz) = map.CellToWorld(f.X, f.Z);
            var pos = new Vector3(wx, FloorSurfaceHeight(map, wx, wz), wz);
            var kind = TrapRules.Roll(seed, idx++);
            int trapVariant = kind is TrapKind.FrostRune or TrapKind.FireVent ? 1 : 0;
            var marker = BlenderPropLoader.Instantiate($"Modelos/Mazmorra/Trampa_v{trapVariant}", $"TrapRune_{kind}");
            if (marker)
            {
                marker.transform.SetParent(parent, true);
                marker.transform.position = pos + Vector3.up * 0.01f;
            }
            else
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                marker.name = $"TrapRune_{kind}";
                Object.Destroy(marker.GetComponent<Collider>());
                marker.transform.SetParent(parent, true);
                marker.transform.position = pos + Vector3.up * 0.03f;
                marker.transform.localScale = new Vector3(0.85f, 0.015f, 0.85f);
                var r = marker.GetComponent<Renderer>();
                if (r) r.sharedMaterial = CombatFx.Transparent(new Color(0.95f, 0.25f, 0.2f, 0.22f), new Color(1f, 0.22f, 0.15f) * 0.9f);
            }
            marker.SetActive(false); // revealed on detection!
            caveTraps.Add(new ActiveTrapNode { Position = pos, State = new TrapState(kind), Marker = marker });
        }
    }

    void TickLivingDungeon()
    {
        if (!Player || !Player.Alive || ActiveOuting == null || OutingPlan == null) return;
        var p = Player.transform.position;
        float detectR = TrapRules.DetectRadius(BossGuild?.PlayerClass ?? AdventurerClass.Warrior, (int)(Player.Stats?.E(Stat.Luck) ?? 10f));
        Rank rank = OutingPlan.Rank;

        for (int i = 0; i < caveTraps.Count; i++)
        {
            var t = caveTraps[i];
            if (!t.State.Armed || t.State.Disarmed) continue;
            float dist = FlatDistance(p, t.Position);
            if (!t.State.Detected && dist <= detectR)
            {
                t.State.Detected = true;
                if (t.Marker) t.Marker.SetActive(true);
                Note(Loc.T($"¡Trampa detectada: {TrapRules.Name(t.State.Kind)}! [E] Desactivar", $"Trap detected: {TrapRules.Name(t.State.Kind, true)}! [E] Disarm"));
            }
            if (dist <= TrapTuning.TriggerRadius)
            {
                var res = TrapRules.Trigger(t.State, rank);
                if (t.Marker) t.Marker.SetActive(false);
                if (res.Damage > 0f)
                {
                    Player.StruckForTest(null, res.Damage);
                    if (res.StatusInflicted is Status st) Player.Afflict(st);
                    Fx.ElementalReactionBurst(t.Position + Vector3.up * 0.5f, res.Element == Element.Ice ? ElementalReactionKind.Superconduct : ElementalReactionKind.Overload, 1.8f);
                    Banner(Loc.T($"¡TRAMPA: {TrapRules.Name(t.State.Kind)}!", $"TRAP: {TrapRules.Name(t.State.Kind, true)}!"), 2.2f);
                    Note(Loc.T($"¡Activaste {TrapRules.Name(t.State.Kind)}! (−{res.Damage:0})", $"Triggered {TrapRules.Name(t.State.Kind, true)}! (-{res.Damage:0})"));
                }
            }
        }

        // Organic flicker on unused shrines so safe rooms feel alive.
        float time = Time.time;
        for (int i = 0; i < caveShrines.Count; i++)
        {
            var sh = caveShrines[i];
            if (!sh.Used && sh.Glow)
                sh.Glow.intensity = 1.45f + 0.32f * Mathf.Sin(time * 2.6f + i * 1.7f) + 0.14f * Mathf.Sin(time * 6.3f + i);
        }
    }

    enum LivingNode { None, Trap, SealedChest, Shrine }

    // What E works on besides the rooms' own props. A closer campfire, chest or core keeps the key: one press, one thing.
    LivingNode NearestLivingNode(out int index)
    {
        index = -1;
        if (!Player || Cave == null) return LivingNode.None;
        var kind = LivingNode.None;
        var p = Player.transform.position;
        float best = OutingTuning.InteractRange;
        void Offer(LivingNode what, int i, Vector3 at, ref int chosen)
        {
            float d = FlatDistance(p, at);
            if (d > best) return;
            (best, kind, chosen) = (d, what, i);
        }
        for (int i = 0; i < caveTraps.Count; i++)
            if (caveTraps[i].State is { Armed: true, Disarmed: false, Detected: true }) Offer(LivingNode.Trap, i, caveTraps[i].Position, ref index);
        for (int i = 0; i < lockedChests.Count; i++)
            if (!lockedChests[i].Opened) Offer(LivingNode.SealedChest, i, lockedChests[i].Position, ref index);
        for (int i = 0; i < caveShrines.Count; i++)
            if (!caveShrines[i].Used) Offer(LivingNode.Shrine, i, caveShrines[i].Position, ref index);
        if (kind != LivingNode.None && NearestCaveProp() is CavePropEntry prop && FlatDistance(p, prop.Position) < best) return LivingNode.None;
        return kind;
    }

    string LivingNodePrompt()
    {
        switch (NearestLivingNode(out int i))
        {
            case LivingNode.Trap:
                return Loc.T($"Pulsa E para desactivar: {TrapRules.Name(caveTraps[i].State.Kind)}", $"Press E to disarm: {TrapRules.Name(caveTraps[i].State.Kind, true)}");
            case LivingNode.SealedChest:
                return DungeonKeys.HasBossKey ? Loc.T("Pulsa E para abrir el Cofre Sellado", "Press E to open the Locked Boss Chest")
                    : Loc.T("Cofre Sellado: necesitas la Llave de Jefe", "Locked Boss Chest: you need the Boss Key");
            case LivingNode.Shrine:
                int cost = Mathf.RoundToInt(ShrineRules.Activate(caveShrines[i].Kind).HealthCostShare * 100f);
                return Loc.T($"Pulsa E para activar: {ShrineRules.Name(caveShrines[i].Kind, false)}{(cost > 0 ? $" (cuesta {cost} % de tu vida)" : "")}",
                             $"Press E to activate: {ShrineRules.Name(caveShrines[i].Kind, true)}{(cost > 0 ? $" (costs {cost}% of your health)" : "")}");
            default:
                return null;
        }
    }

    // True when E was pressed on one of them: nothing else answers to that press.
    bool UseLivingNode()
    {
        if (OutingPlan == null) return false;
        var kind = NearestLivingNode(out int i);
        if (kind == LivingNode.None || (kind == LivingNode.SealedChest && !DungeonKeys.HasBossKey)) return false; // locked: the prompt says it
        mineNeedsRelease = true;
        if (kind == LivingNode.Trap) DisarmTrap(caveTraps[i], OutingPlan.Rank);
        else if (kind == LivingNode.SealedChest) OpenSealedChest(lockedChests[i], OutingPlan.Rank);
        else ActivateShrine(caveShrines[i], OutingPlan.Rank);
        return true;
    }

    void DisarmTrap(ActiveTrapNode t, Rank rank)
    {
        var (xp, copper) = TrapRules.Disarm(t.State, rank);
        if (t.Marker) t.Marker.SetActive(false);
        if (xp > 0)
        {
            PendingBossExperience += xp;
            TotalXp += xp;
            copper = FindCopper(copper);
            Floating(Player.transform.position + Vector3.up * 1.4f, $"+{xp} exp · +{copper}c", new Color(0.6f, 1f, 0.65f));
            Note(Loc.T($"Trampa desactivada: {TrapRules.Name(t.State.Kind)} (+{xp} EXP, +{copper}c)", $"Trap disarmed: {TrapRules.Name(t.State.Kind, true)} (+{xp} XP, +{copper}c)"));
        }
    }

    void OpenSealedChest(ActiveLockedChestNode ch, Rank rank)
    {
        var (unlocked, loot, bonusCopper, shardTier) = DungeonKeys.TryUnlockChest(rank, new System.Random(ActiveOuting.Seed + 909), ActiveOuting.Seed + 909);
        if (!unlocked) return;
        ch.Opened = true;
        if (ch.Lid) ch.Lid.localRotation = Quaternion.Euler(-75f, 0f, 0f);
        if (ch.Glow) ch.Glow.intensity = 2.6f;
        bonusCopper = FindCopper(bonusCopper);
        string shard = CoreRules.ShardIdForTier(shardTier);
        if (CarryResource(shard, 1) == 0) OutingHaul.AddResource(shard, 1);
        if (loot != null && !CarryWeapon(loot)) OutingHaul.Weapons.Add(loot);
        GuildSfx.PlayGachaChime(loot?.Rarity ?? Rarity.Rare);
        Fx.ElementalReactionBurst(ch.Position + Vector3.up * 0.9f, ElementalReactionKind.SacredPurge, 2.4f);
        Banner(Loc.T($"¡COFRE DE JEFE ABIERTO! (+{bonusCopper}c)", $"BOSS CHEST OPENED! (+{bonusCopper}c)"), 3.0f);
        string found = $"{(loot != null ? $"{DisplayText.WeaponName(loot)} [{DisplayText.Of(loot.Rarity)}], " : "")}{Currency.Format(bonusCopper)}, {CoreRules.ShardDisplayName(shardTier, Loc.IsEnglish)}";
        string title = Loc.T("Cofre de Jefe", "Boss Chest");
        PushLootFeed(title, found);
        Note($"{title}: {found}");
    }

    void ActivateShrine(ActiveShrineNode sh, Rank rank)
    {
        sh.Used = true;
        if (sh.Glow) sh.Glow.intensity = 0.2f;
        var fx = ShrineRules.Activate(sh.Kind, rank);
        if (fx.HealthCostShare > 0f) Player.StruckForTest(null, Mathf.Min(Player.MaxHealth * fx.HealthCostShare, Player.Health - 1f)); // a pact, not a death
        if (fx.HealShare > 0f) Player.Heal(Player.MaxHealth * fx.HealShare);
        if (fx.ManaRestoreShare > 0f) Player.Mana.Gain(Player.Mana.Max * fx.ManaRestoreShare);
        if (fx.CleanseAll) Player.Statuses.Clear();
        if (fx.BuffGranted is Buff bf) Player.Buffs.Apply(bf, fx.BuffSeconds);
        if (fx.BonusCopper > 0) FindCopper(fx.BonusCopper);
        Fx.ElementalReactionBurst(sh.Position + Vector3.up * 1.2f, ElementalReactionKind.SacredPurge, 2.2f);
        string sName = ShrineRules.Name(sh.Kind, Loc.IsEnglish);
        Banner(Loc.T($"¡{sName} activado!", $"{sName} activated!"), 2.8f);
        Note(Loc.T($"Santuario activado: {sName}", $"Shrine activated: {sName}"));
    }
}

using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Runtime of the rank E verbs (brief 121): breeding nests, the marked beast that flees between lairs, the raided camp's
// alarm horn and the cargo crate carried against the clock. Rules and progress live in Core (ErrandRun); this drives the scene.
public sealed partial class ArenaBootstrap
{
    const int NestSpawnSearchCells = 6; // how far a brood spawn looks for a walkable cell, as the raid horn's reinforcements
    const string BeastFleeLine = "¡La bestia huye herida! Sigue el rastro de sangre.";
    const string HornBlownLine = "¡Sonó el cuerno!";
    const string CargoBrokenLine = "¡Se rompió la carga!";
    const string CargoLateLine = "¡Se acabó el tiempo! La carga ya no sirve";

    // Nests: when each nest breeds next (only while the player is near) and its living brood.
    readonly Dictionary<int, float> nestNextSpawnAt = new Dictionary<int, float>();
    readonly Dictionary<int, List<ArenaEnemy>> nestBrood = new Dictionary<int, List<ArenaEnemy>>();

    // Marked beast
    ArenaEnemy beast;
    int beastFlees;
    bool beastRunning;
    Vector3 beastLastDrop;

    // Raid horn
    float raidAlarmAt = -1f;
    ArenaEnemy raidRunner;
    bool raidRunnerSent;
    readonly List<ArenaEnemy> raidReinforcements = new List<ArenaEnemy>();

    // Cargo
    bool cargoFailNoted;

    public bool CarryingCargo => InForestOuting && ForestRun != null && ForestRun.CargoCarrying;

    void ClearRankEVerbsState()
    {
        nestNextSpawnAt.Clear();
        nestBrood.Clear();
        beast = null;
        beastFlees = 0;
        beastRunning = false;
        beastLastDrop = Vector3.zero;
        raidAlarmAt = -1f;
        raidRunner = null;
        raidRunnerSent = false;
        raidReinforcements.Clear();
        cargoFailNoted = false;
        cargoHeld = false;
    }

    int RankESeed => unchecked(ActiveOuting?.Seed ?? ForestRun?.Errand?.Seed ?? 1);

    Vector3 SiteGroundWorld(int siteIndex)
    {
        var site = ForestRun.Sites[siteIndex];
        var (wx, wz) = Cave.CellToWorld(site.Position.X, site.Position.Z);
        return OnGround(wx, wz);
    }

    void InitRankEVerbs()
    {
        if (ForestRun?.Errand == null || Cave == null) return;
        int lair = ForestRun.BeastLair;
        if (lair >= 0 && HasGoalKind(ForestRun.Errand, ErrandGoalKind.Beast))
        {
            var at = SiteGroundWorld(lair);
            beast = Spawn(ErrandEncounters.BeastSpec(ForestRun.Errand, RankESeed), at, yaw: 0f);
            if (beast.Body && beast.Spec.Species != Species.Bear) beast.Body.transform.localScale *= ErrandSiteTuning.BeastScale; // a bear is big already
            var cell = Cave.WorldToCell(at.x, at.z);
            beast.SetDormant(Cave.ChamberAt(cell.X, cell.Z));
            ForestSpawnedEnemyCount++;
        }
    }

    void UpdateForestRankEVerbs()
    {
        if (ForestRun?.Sites == null || Cave == null) return;
        UpdateForestNests();
        UpdateForestBeast();
        UpdateForestRaid();
        UpdateForestCargo();
    }

    // ---------- Nests ----------

    void UpdateForestNests()
    {
        if (ErrandRunRules.NestSpecies(ForestRun.Errand) is not ErrandSpecies species || !Player) return;
        var sites = ForestRun.Sites;
        for (int i = 0; i < sites.Count; i++)
        {
            if (sites[i].Kind != ErrandGoalKind.Nest) continue;
            if (sites[i].Done) { nestNextSpawnAt.Remove(i); continue; }
            var nest = SiteGroundWorld(i);
            if (FlatDistance(Player.transform.position, nest) > ErrandSiteTuning.NestActiveRadius)
            {
                nestNextSpawnAt.Remove(i); // the clock starts again when the party comes back
                continue;
            }
            if (!nestNextSpawnAt.TryGetValue(i, out float next))
            {
                nestNextSpawnAt[i] = Time.time + ErrandSiteTuning.NestSpawnSeconds;
                continue;
            }
            if (Time.time < next) continue;
            nestNextSpawnAt[i] = Time.time + ErrandSiteTuning.NestSpawnSeconds;
            if (!nestBrood.TryGetValue(i, out var brood)) nestBrood[i] = brood = new List<ArenaEnemy>();
            brood.RemoveAll(e => !e || !e.Alive);
            if (brood.Count >= ErrandSiteTuning.NestMaxAlive) continue;
            int seed = unchecked(RankESeed ^ ErrandRunTuning.NestSeedSalt) + i * 7919 + brood.Count * 131 + Mathf.FloorToInt(Time.time);
            var toPlayer = Player.transform.position - nest;
            toPlayer.y = 0f;
            var at = nest + (toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : Vector3.forward) * ErrandSiteTuning.NestSpawnOffset;
            // the offset can land in a tree or rock: the nearest walkable cell, as the raid horn's reinforcements do
            var atCell = Cave.WorldToCell(at.x, at.z);
            var near = Cave.NearestWalkable(atCell.X, atCell.Z, NestSpawnSearchCells);
            if (near.HasValue) (at.x, at.z) = Cave.CellToWorld(near.Value.X, near.Value.Z);
            // Spawned awake: it hunts the party at once, like a defend wave reaching the gate.
            var e = Spawn(ErrandEncounters.Spawned(species, ForestRun.Errand.Rank, seed), OnGround(at.x, at.z));
            brood.Add(e);
            ForestSpawnedEnemyCount++;
        }
    }

    // ---------- Marked beast ----------

    void UpdateForestBeast()
    {
        if (!beast || ForestRun.BeastDown) return;
        if (!beast.Alive)
        {
            if (ForestRun.BeastKilled())
            {
                Note("¡La bestia marcada cayó!");
                Floating(beast.transform.position + Vector3.up * 1.4f, Loc.T("¡Bestia abatida!", "Beast down!"), ForestGameTuning.PickupBarColor);
            }
            return;
        }

        float share = beast.MaxHealth > 0f ? beast.Health / beast.MaxHealth : 1f;
        if (!beastRunning && ErrandRunRules.BeastFleesAt(beastFlees, share))
        {
            beastFlees++;
            int next = ForestRun.BeastFled();
            if (next >= 0)
            {
                beast.RunTo(SiteGroundWorld(next));
                beastRunning = true;
                beastLastDrop = beast.transform.position;
                forestSiteVisuals?.AddBloodDrop(beastLastDrop);
                Note(BeastFleeLine);
                Floating(beast.transform.position + Vector3.up * 1.6f, Loc.T("¡Huye!", "It flees!"), UiTheme.WarningColor);
            }
        }

        if (beastRunning)
        {
            if (FlatDistance(beast.transform.position, beastLastDrop) >= ErrandSiteTuning.BeastTrailSpacing)
            {
                beastLastDrop = beast.transform.position;
                forestSiteVisuals?.AddBloodDrop(beastLastDrop);
            }
            if (beast.RunTarget.HasValue) return;
            // Reached the lair: it lies down and waits for the party there.
            beastRunning = false;
            var cell = Cave.WorldToCell(beast.transform.position.x, beast.transform.position.z);
            beast.SetDormant(Cave.ChamberAt(cell.X, cell.Z));
        }

        if (beastFlees > 0 && beast.Dormant && !PlayerOrAllyWithin(beast.transform.position, ErrandSiteTuning.BeastCalmRadius))
            beast.Regenerate(beast.MaxHealth * ErrandSiteTuning.BeastRegenPerSecond * Time.deltaTime);
    }

    bool PlayerOrAllyWithin(Vector3 at, float radius)
    {
        if (Player && Player.Alive && FlatDistance(Player.transform.position, at) <= radius) return true;
        for (int i = 0; i < Party.Length; i++)
            if (Party[i] && Party[i].Alive && FlatDistance(Party[i].transform.position, at) <= radius) return true;
        return false;
    }

    // ---------- Raid horn ----------

    void UpdateForestRaid()
    {
        int horn = ForestRun.HornSite;
        if (horn < 0) return;
        if (ForestRun.HornSabotaged || ForestRun.HornBlown)
        {
            if (raidRunner && raidRunner.RunTarget.HasValue) raidRunner.StopRun();
            return;
        }
        var hornWorld = SiteGroundWorld(horn);

        if (raidRunnerSent)
        {
            // One sentinel tries for the horn; cut him down and the camp fights on without help.
            if (!raidRunner || !raidRunner.Alive) return;
            if (FlatDistance(raidRunner.transform.position, hornWorld) > ErrandSiteTuning.RunArriveRadius + 0.5f)
            {
                if (!raidRunner.RunTarget.HasValue) raidRunner.RunTo(hornWorld); // a stagger or block does not make him forget
                return;
            }
            raidRunner.StopRun();
            if (ForestRun.BlowHorn()) BlowRaidHorn(hornWorld);
            return;
        }

        if (raidAlarmAt < 0f)
        {
            if (AnyCampEnemy(awakeOnly: true)) raidAlarmAt = Time.time + ErrandSiteTuning.RaidAlarmDelay;
            return;
        }
        if (Time.time < raidAlarmAt) return;

        raidRunner = NearestCampEnemy(hornWorld);
        raidRunnerSent = true;
        if (!raidRunner) return;
        if (raidRunner.Dormant) raidRunner.Wake(propagate: false);
        raidRunner.RunTo(hornWorld);
        Note("¡Un centinela corre al cuerno!");
        Floating(raidRunner.transform.position + Vector3.up * 1.6f, Loc.T("¡Al cuerno!", "To the horn!"), UiTheme.WarningColor);
    }

    bool AnyCampEnemy(bool awakeOnly)
    {
        foreach (var pair in forestEnemySpots)
            if (pair.Value == ErrandSpot.Camp && pair.Key && pair.Key.Alive && (!awakeOnly || !pair.Key.Dormant)) return true;
        return false;
    }

    ArenaEnemy NearestCampEnemy(Vector3 to)
    {
        ArenaEnemy best = null;
        float bestDist = float.MaxValue;
        foreach (var pair in forestEnemySpots)
        {
            if (pair.Value != ErrandSpot.Camp || !pair.Key || !pair.Key.Alive) continue;
            float d = FlatDistance(pair.Key.transform.position, to);
            if (d < bestDist) { bestDist = d; best = pair.Key; }
        }
        return best;
    }

    void BlowRaidHorn(Vector3 hornWorld)
    {
        GameAudio.Play(Snd.Pickup);
        Note(HornBlownLine);
        Banner(HornBlownLine, 2.5f);
        if (ErrandRunRules.RaidCampSpecies(ForestRun.Errand) is not ErrandSpecies species) return;

        // Reinforcements come up the road: between the camp and the entrance.
        var camps = ForestMap.SpotsOf(ForestSpotKind.Camp);
        Vector3 camp = hornWorld;
        if (camps.Count > 0)
        {
            var (cx, cz) = Cave.CellToWorld(camps[0].X, camps[0].Z);
            camp = OnGround(cx, cz);
        }
        var toEntrance = forestEntranceWorld - camp;
        toEntrance.y = 0f;
        float span = Mathf.Min(ErrandSiteTuning.RaidReinforceDistance, toEntrance.magnitude * 0.6f);
        var anchor = camp + (toEntrance.sqrMagnitude > 0.01f ? toEntrance.normalized : Vector3.forward) * span;
        var anchorCell = Cave.WorldToCell(anchor.x, anchor.z);
        int seed = unchecked(RankESeed ^ ErrandRunTuning.RaidSeedSalt);
        for (int i = 0; i < ErrandSiteTuning.RaidReinforcements; i++)
        {
            var near = Cave.NearestWalkable(anchorCell.X + (i - 1) * 2, anchorCell.Z + (i % 2) * 2, 6);
            Vector3 at = anchor;
            if (near.HasValue)
            {
                var (wx, wz) = Cave.CellToWorld(near.Value.X, near.Value.Z);
                at = OnGround(wx, wz);
            }
            var e = Spawn(ErrandEncounters.Spawned(species, ForestRun.Errand.Rank, seed + i * 7919), at);
            raidReinforcements.Add(e);
            ForestSpawnedEnemyCount++;
        }
    }

    // ---------- Cargo ----------

    bool cargoHeld; // in his hands at the last frame: a blow or the clock takes it from them

    void UpdateForestCargo()
    {
        if (!forestSiteVisuals || !forestSiteVisuals.CargoCrate || !Player) return;
        bool held = cargoHeld;
        ForestRun.TickCargo(Time.deltaTime);
        cargoHeld = ForestRun.CargoCarrying;
        if (ForestRun.CargoFailed && !cargoFailNoted)
        {
            cargoFailNoted = true;
            string line = ForestRun.CargoBroken ? CargoBrokenLine : CargoLateLine;
            Note(line);
            Floating(Player.transform.position + Vector3.up * 1.4f, line, UiTheme.WarningColor);
            if (ForestRun.CargoBroken) forestSiteVisuals.BreakCargoVisual();
            if (held) SetCargoDownVisual(); // left on the ground, it stays where it is
            return;
        }
        if (!ForestRun.CargoCarrying) return;

        var hold = Player.transform.position + Player.Forward * ErrandSiteTuning.CargoCarryForward + Vector3.up * ErrandSiteTuning.CargoCarryHeight;
        forestSiteVisuals.PlaceCargo(hold, Player.Yaw, carried: true);
        if (FlatDistance(Player.transform.position, forestSiteVisuals.CargoDestinationWorld) > ErrandRunTuning.ReturnRadiusMetres) return;
        if (!ForestRun.DeliverCargo()) return;
        GameAudio.Play(Snd.Pickup);
        Note("¡Carga entregada a tiempo!");
        Floating(forestSiteVisuals.CargoDestinationWorld + Vector3.up * 1.2f, Loc.T("¡Entregada!", "Delivered!"), ForestGameTuning.PickupBarColor);
        SetCargoDownVisual();
    }

    void SetCargoDown()
    {
        if (ForestRun == null || !ForestRun.DropCargo()) return;
        cargoHeld = false;
        SetCargoDownVisual();
        siteNeedsRelease = true;
        Note("Dejas la carga en el suelo");
    }

    void SetCargoDownVisual()
    {
        if (!forestSiteVisuals || !Player) return;
        var at = Player.transform.position + Player.Forward * ErrandSiteTuning.CargoCarryForward;
        forestSiteVisuals.PlaceCargo(Clamp(at, 0.4f), Player.Yaw, carried: false);
    }

    bool CompleteRankESite(int siteIndex, Vector3 siteWorld)
    {
        var site = ForestRun.Sites[siteIndex];
        switch (site.Kind)
        {
            case ErrandGoalKind.Nest:
                if (!ForestRun.BurnNest(siteIndex)) return false;
                nestNextSpawnAt.Remove(siteIndex);
                forestSiteVisuals?.BurnSiteVisual(siteIndex);
                GameAudio.Play(Snd.Pickup);
                Note("Nido quemado");
                Floating(siteWorld + Vector3.up * 1.0f, Loc.T("¡Nido quemado!", "Nest burnt!"), ErrandSiteTuning.NestBarColor);
                return true;
            case ErrandGoalKind.Raid when site.Order == ErrandRunTuning.RaidHornOrder:
                if (!ForestRun.SabotageHorn()) return false;
                if (raidRunner) raidRunner.StopRun();
                forestSiteVisuals?.SabotageHornVisual();
                GameAudio.Play(Snd.WoodChop);
                Note("Cuerno roto: ya no pueden pedir ayuda");
                Floating(siteWorld + Vector3.up * 1.6f, "Cuerno roto", ErrandSiteTuning.HornBarColor);
                return true;
            case ErrandGoalKind.Raid:
                if (!ForestRun.BurnSupply(siteIndex)) return false;
                forestSiteVisuals?.BurnSiteVisual(siteIndex);
                GameAudio.Play(Snd.Pickup);
                Note("Pertrechos quemados");
                Floating(siteWorld + Vector3.up * 1.0f, Loc.T("¡Quemados!", "Burnt!"), ErrandSiteTuning.NestBarColor);
                return true;
            case ErrandGoalKind.Cargo:
                bool first = !ForestRun.CargoLifted;
                if (!ForestRun.LiftCargo()) return false;
                Note(first ? $"Levantaste la carga: tienes {FormatCargoClock(ForestRun.CargoSecondsLeft)} para llevarla" : "Levantaste la carga");
                return true;
        }
        return false;
    }

    // A blow from an enemy landed on the player: it breaks any E hold, and it cracks a carried crate.
    public void OnPlayerStruck()
    {
        if (!InForestOuting || ForestRun == null) return;
        if (activeSiteIndex >= 0) CancelForestSiteHold(requireRelease: true);
        if (!ForestRun.CargoCarrying) return;
        if (ForestRun.CargoHit()) return; // UpdateForestCargo reports the break
        Floating(Player.transform.position + Vector3.up * 1.3f, $"La carga cruje ({ForestRun.CargoHits}/{ErrandRunTuning.CargoMaxHits})", UiTheme.WarningColor);
    }

    static string FormatCargoClock(double seconds)
    {
        int s = Mathf.CeilToInt((float)seconds);
        return $"{s / 60}:{s % 60:00}";
    }

    string RankEVerbsStatusLine()
    {
        if (ForestRun?.Errand == null) return null;
        var parts = new List<string>();
        if (HasGoalKind(ForestRun.Errand, ErrandGoalKind.Cargo))
        {
            parts.Add(ForestRun.CargoDelivered ? Loc.T("Carga entregada", "Cargo delivered")
                : ForestRun.CargoBroken ? Loc.T("Carga rota", "Cargo broken")
                : ForestRun.CargoLate ? Loc.T("Carga: sin tiempo", "Cargo: out of time")
                : ForestRun.CargoLifted ? Loc.T($"Carga: {FormatCargoClock(ForestRun.CargoSecondsLeft)} · golpes {ForestRun.CargoHits}/{ErrandRunTuning.CargoMaxHits}", $"Cargo: {FormatCargoClock(ForestRun.CargoSecondsLeft)} · hits {ForestRun.CargoHits}/{ErrandRunTuning.CargoMaxHits}")
                : Loc.T("Carga: esperando a la entrada", "Cargo: waiting at entrance"));
            if (ForestRun.CargoLifted && !ForestRun.CargoDelivered && !ForestRun.CargoFailed && forestSiteVisuals && WayTo(forestSiteVisuals.CargoDestinationWorld) is string way)
                parts.Add(Loc.T($"Destino a {way}", $"Destination {way}"));
        }
        if (ForestRun.HornSite >= 0)
            parts.Add(ForestRun.HornSabotaged ? Loc.T("Cuerno roto", "Horn broken") : ForestRun.HornBlown ? Loc.T("Cuerno: sonó", "Horn: sounded") : Loc.T("Cuerno: intacto", "Horn: intact"));
        if (beast && !ForestRun.BeastDown && beastFlees > 0)
            parts.Add(Loc.T($"Bestia herida: {Mathf.CeilToInt(beast.Health / Mathf.Max(1f, beast.MaxHealth) * 100f)} %", $"Beast wounded: {Mathf.CeilToInt(beast.Health / Mathf.Max(1f, beast.MaxHealth) * 100f)}%"));
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    // ---------- Test helpers ----------

    public ArenaEnemy BeastForTest => beast;
    public ArenaEnemy RaidRunnerForTest => raidRunner;
    public IReadOnlyList<ArenaEnemy> RaidReinforcementsForTest => raidReinforcements;
    public int NestBroodForTest(int siteIndex) => nestBrood.TryGetValue(siteIndex, out var b) ? b.FindAll(e => e && e.Alive).Count : 0;

    public void WakeRaidCampForTest()
    {
        foreach (var pair in forestEnemySpots)
            if (pair.Value == ErrandSpot.Camp && pair.Key && pair.Key.Alive && pair.Key.Dormant) pair.Key.Wake(propagate: false);
    }
}

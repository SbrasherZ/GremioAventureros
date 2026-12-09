using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Shaking tall grass in the forest and meadow outings (GrassRustle): over each sleeping hostile standing in tall grass
// (gone once it wakes or leaves the grass), and over a seeded share of the pickups lying there (gone once taken).
public sealed partial class ArenaBootstrap
{
    readonly Dictionary<ArenaEnemy, GrassRustle> enemyRustles = new();
    readonly Dictionary<int, GrassRustle> pickupRustles = new();

    public int GrassRustleCountForTest => enemyRustles.Count + pickupRustles.Count;
    public int EnemyGrassRustleCountForTest => enemyRustles.Count;
    public bool HasGrassRustleForTest(ArenaEnemy e) => enemyRustles.ContainsKey(e);

    void UpdateForestGrassRustles()
    {
        if (ForestMap == null || ForestRun == null || Cave == null || !forestRoot) return;
        List<ArenaEnemy> gone = null;
        foreach (var pair in enemyRustles)
            if (!HiddenInTallGrass(pair.Key))
                (gone ??= new List<ArenaEnemy>()).Add(pair.Key);
        if (gone != null)
            foreach (var e in gone)
            {
                if (enemyRustles[e]) Destroy(enemyRustles[e].gameObject);
                enemyRustles.Remove(e);
            }
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (enemyRustles.ContainsKey(e) || !HiddenInTallGrass(e)) continue;
            var r = GrassRustle.Create(forestRoot.transform, e.transform.position, ForestMap.Seed * 31 + i, e.transform);
            if (r) enemyRustles[e] = r;
        }

        var pickups = ForestRun.Pickups;
        for (int i = 0; i < pickups.Count; i++)
        {
            var pk = pickups[i];
            bool has = pickupRustles.TryGetValue(i, out var rustle);
            if (pk.Taken)
            {
                if (has)
                {
                    if (rustle) Destroy(rustle.gameObject);
                    pickupRustles.Remove(i);
                }
                continue;
            }
            if (has || pk.Carcass || ForestMap.At(pk.Position.X, pk.Position.Z) != ForestGround.TallGrass
                || ForestVisuals.Hash01(i * 7 + 3, ForestMap.Seed) >= GrassRustleTuning.LootShare) continue;
            var (wx, wz) = Cave.CellToWorld(pk.Position.X, pk.Position.Z);
            pickupRustles[i] = GrassRustle.Create(forestRoot.transform, OnGround(wx, wz), ForestMap.Seed * 37 + i);
        }
    }

    bool HiddenInTallGrass(ArenaEnemy e)
    {
        if (!e || !e.Alive || e.Ally || !e.Dormant || (e.Spec.IsPrey && !e.IsHostilePrey)) return false;
        var (x, z) = Cave.WorldToCell(e.transform.position.x, e.transform.position.z);
        return ForestMap.At(x, z) == ForestGround.TallGrass;
    }

    void ClearForestGrassRustles()
    {
        enemyRustles.Clear(); // the clumps live under forestRoot, destroyed with it
        pickupRustles.Clear();
    }
}

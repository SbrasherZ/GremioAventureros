using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class HerdSheepCornerTests
{
    [UnityTest, Timeout(30000)]
    public IEnumerator CorneredSheepBoltsOutOfNinetyDegreeFenceCorner()
    {
        // Build a small CaveMap with a 90-degree L-corner (north wall at z >= 5, east wall at x >= 5)
        // and open meadow to the south-west, reproducing a sheep pinned in a farm fence corner.
        var nav = new CaveMap
        {
            Width = 10,
            Height = 10,
            CellSize = 1f,
            Cells = new CaveCell[100],
        };
        for (int z = 0; z < 10; z++)
            for (int x = 0; x < 10; x++)
                nav.Cells[z * 10 + x] = (x < 5 && z < 5) ? CaveCell.Floor : CaveCell.Rock;

        var map = new ForestMap { Nav = nav, Seed = 42 };
        var (sx, sz) = nav.CellToWorld(4, 4); // deep inside the 90-degree corner
        var (px, pz) = nav.CellToWorld(3, 3); // player pushing straight into the corner from SW
        var (penX, penZ) = nav.CellToWorld(1, 1);

        var playerGo = new GameObject("TestPlayer");
        playerGo.transform.position = new Vector3(px, 0f, pz);

        var sheep = HerdSheep.Spawn(
            null, map, siteIndex: 0, seed: 42,
            startPos: new Vector3(sx, 0f, sz),
            penCenter: new Vector3(penX, 0f, penZ),
            player: playerGo.transform,
            onPennedCallback: null);

        Vector3 startCorner = sheep.transform.position;
        float deadline = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (Vector3.Distance(sheep.transform.position, startCorner) > 1.2f) break;
            yield return null;
        }

        float escapedDist = Vector3.Distance(sheep.transform.position, startCorner);
        Object.Destroy(sheep.gameObject);
        Object.Destroy(playerGo);

        Assert.Greater(escapedDist, 1.2f, $"Cornered sheep should escape the 90-degree corner instead of staying pinned (moved only {escapedDist:F2} m)");
    }
}

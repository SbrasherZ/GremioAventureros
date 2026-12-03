using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Rank E verb sites (brief 121): wolf dens and slime pools, the marked beast's lairs and blood trail, raid supply piles and
// the alarm horn, and the cargo crate with its drop-off. Scanned rocks and props where loaded, scanned-texture finishes else.
public sealed partial class ErrandSiteVisuals
{
    sealed class FireEntry
    {
        public Transform Root;
        public Light Light;
        public float Left;
    }

    readonly Dictionary<int, GameObject> rankEBySite = new Dictionary<int, GameObject>();
    readonly List<FireEntry> fires = new List<FireEntry>();
    readonly List<GameObject> bloodDrops = new List<GameObject>();
    readonly HashSet<int> charred = new HashSet<int>();
    Transform hornModel;
    Finish? bloodFinish;

    public Transform CargoCrate { get; private set; }
    public Vector3 CargoDestinationWorld { get; private set; }
    public int BloodDropCount => bloodDrops.Count;
    public GameObject BloodDropForTest(int i) => i >= 0 && i < bloodDrops.Count ? bloodDrops[i] : null;
    public GameObject HornForTest => hornModel ? hornModel.gameObject : null;
    public bool IsCharred(int siteIndex) => charred.Contains(siteIndex);

    void BuildRankESite(ErrandSite site, int siteIndex, int seed, Vector3 pos, FurnitureStyle style, Finish planks, Finish darkWood, Finish rope, Finish sackCloth)
    {
        float faceYaw = CageDoorYaw(site);
        Vector3 dir = Quaternion.Euler(0f, faceYaw, 0f) * Vector3.forward; // toward the entrance, where the player comes from
        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
        var root = new GameObject(site.Kind switch
        {
            ErrandGoalKind.Nest => $"Nido_{siteIndex}",
            ErrandGoalKind.Beast => $"Guarida_{site.Order}_{siteIndex}",
            ErrandGoalKind.Raid => site.Order == ErrandRunTuning.RaidHornOrder ? $"Cuerno_{siteIndex}" : $"Pertrechos_{siteIndex}",
            _ => site.Order == 0 ? "CargaEncargo" : $"DestinoCarga_{siteIndex}",
        });
        root.transform.SetParent(transform, false);
        root.transform.position = pos;
        var k = new FurnitureKit(seed, style);

        switch (site.Kind)
        {
            case ErrandGoalKind.Nest:
                if (ErrandRunRules.NestSpecies(run.Errand) == ErrandSpecies.Slime) BuildSlimePool(root.transform, k, pos, dir, perp, seed);
                else BuildWolfDen(root.transform, k, pos, dir, perp, seed);
                break;
            case ErrandGoalKind.Beast:
                BuildLair(root.transform, k, pos, dir, perp, seed);
                break;
            case ErrandGoalKind.Raid:
                if (site.Order == ErrandRunTuning.RaidHornOrder) BuildHornPost(root.transform, k, pos, dir, perp, seed, style, darkWood, rope);
                else BuildSupplyPile(root.transform, k, pos, dir, perp, seed, planks, rope, sackCloth);
                break;
            case ErrandGoalKind.Cargo:
                if (site.Order == 0)
                {
                    BuildCargoCrate(root.transform, pos, faceYaw, seed, style, planks, rope);
                    CargoCrate = root.transform;
                }
                else
                {
                    CargoDestinationWorld = pos;
                    k.Box(darkWood, WithLocalY(pos, Vector3.zero, 1.0f), new Vector3(0.14f, 2.0f, 0.14f), new Vector3(0f, faceYaw, 0f));
                    k.Box(planks, WithLocalY(pos, Vector3.zero, 1.72f) + perp * 0.28f, new Vector3(0.62f, 0.22f, 0.06f), new Vector3(0f, faceYaw + 90f, 0f));
                    // Where it is awaited: a basket and an empty crate by the sign.
                    if (!ScannedProps.Spawn(root.transform, "wicker_basket_02", WithLocalY(pos, dir * 0.45f + perp * 0.35f, 0f), faceYaw, 0.5f, ScannedProps.Fit.Longest))
                        k.Ball(sackCloth, WithLocalY(pos, dir * 0.45f + perp * 0.3f, 0.18f), new Vector3(0.42f, 0.36f, 0.46f));
                    if (!ScannedProps.Spawn(root.transform, "wooden_crate_01", WithLocalY(pos, dir * 0.4f - perp * 0.35f, 0f), faceYaw + 20f, 0.55f, ScannedProps.Fit.Longest))
                        k.Box(planks, WithLocalY(pos, dir * 0.4f - perp * 0.35f, 0.2f), new Vector3(0.4f, 0.4f, 0.4f), new Vector3(0f, faceYaw, 0f));
                }
                break;
        }

        var meshGo = k.Build("Detalles");
        meshGo.transform.SetParent(root.transform, false);
        rankEBySite[siteIndex] = root;
        allSiteObjects.Add(root);
    }

    // Scanned rock: false when the model is not in Resources (the caller then adds a textured blob).
    bool SpawnRock(Transform parent, string id, Vector3 ground, float yaw, float size)
    {
        var prefab = ArenaBootstrap.LoadRockModelPrefab(id);
        return prefab && ScannedProps.Spawn(parent, prefab, ArenaBootstrap.MaterialForRockModel(id), ground, yaw, size, out _, ScannedProps.Fit.Longest);
    }

    void RockOrBlob(Transform parent, FurnitureKit k, string id, Vector3 pos, Vector3 offset, float yaw, float size)
    {
        if (SpawnRock(parent, id, WithLocalY(pos, offset, -0.08f * size), yaw, size)) return;
        var stone = Furniture.Tinted(ForestGameTuning.RockColorA, Furniture.Rock, 1f, 0.1f);
        k.Ball(stone, WithLocalY(pos, offset, size * 0.3f), new Vector3(size, size * 0.62f, size * 0.8f));
    }

    void AddBones(FurnitureKit k, Vector3 pos, Vector3 dir, Vector3 perp, int seed, int count)
    {
        var bone = Furniture.Tinted(ForestGameTuning.BoneColor, Furniture.Plaster, 0.28f, 0.3f);
        for (int b = 0; b < count; b++)
        {
            float a = (b * 2.39996f) + (seed & 0xf) * 0.3f;
            Vector3 c = dir * (0.6f + 0.35f * Mathf.Sin(a)) + perp * (0.7f * Mathf.Cos(a * 1.3f));
            Vector3 along = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f) * dir * (0.22f + 0.06f * (b % 2));
            Vector3 p0 = WithLocalY(pos, c - along, 0.035f), p1 = WithLocalY(pos, c + along, 0.035f);
            k.Rod(bone, p0, p1, 0.026f);
            k.Ball(bone, p0, new Vector3(0.07f, 0.06f, 0.07f));
            k.Ball(bone, p1, new Vector3(0.07f, 0.06f, 0.07f));
        }
    }

    // A den dug under a big rock: scanned rocks in a horseshoe, a dark hollow at the foot, a trodden mud apron and bones.
    void BuildWolfDen(Transform root, FurnitureKit k, Vector3 pos, Vector3 dir, Vector3 perp, int seed)
    {
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        RockOrBlob(root, k, "rock_07", pos, -dir * 1.0f, yaw + (seed & 0x3f), ErrandSiteTuning.WolfDenRockSize);
        RockOrBlob(root, k, "rock_09", pos, -dir * 0.35f - perp * 1.2f, yaw + 70f, ErrandSiteTuning.WolfDenSideRockSize);
        // The burrow: a dark mouth dug in at the foot of the rock, the dug-out earth heaped on both sides of it.
        var dark = Furniture.Tinted(ForestGameTuning.CaveDarkColor, Furniture.Rock, 1f, 0.02f);
        var mud = MudFinish();
        k.Ball(mud, WithLocalY(pos, -dir * 0.15f + perp * 0.75f, 0.05f), new Vector3(0.9f, 0.32f, 0.8f));
        k.Ball(mud, WithLocalY(pos, dir * 0.05f - perp * 0.55f, 0.04f), new Vector3(0.7f, 0.26f, 0.7f));
        k.Ball(mud, WithLocalY(pos, -dir * 0.25f, 0.0f), new Vector3(1.4f, 0.22f, 0.9f));
        k.Ball(dark, WithLocalY(pos, -dir * 0.2f, 0.06f), new Vector3(0.95f, 0.22f, 0.7f));
        AddBones(k, pos, dir, perp, seed, 3);
    }

    // A low wet mound by the water with a sheen of green slime over scanned mud, and a few slime beads.
    void BuildSlimePool(Transform root, FurnitureKit k, Vector3 pos, Vector3 dir, Vector3 perp, int seed)
    {
        float r = ErrandSiteTuning.SlimePoolRadius;
        var mound = MudFinish(ErrandSiteTuning.SlimeMoundTint, 0.45f, "LodoLimo");
        var film = MudFinish(ErrandSiteTuning.SlimePoolTint, 1f, "PelículaLimo");
        const float MoundLift = 0.04f, MoundHalf = 0.16f, MoundDepth = 0.875f, RimSink = 0.06f, FilmLift = 0.012f;
        var centre = WithLocalY(pos, Vector3.zero, 0f);
        // A smooth dome whose rim dips just under the ground (a low ball showed its ten facets), and one ragged film lying on
        // it rather than overlapping ovals, whose curved rims drew dark seams where they met.
        float MoundY(float x, float z)
        {
            float q = 1f - (x / r) * (x / r) - (z / (r * MoundDepth)) * (z / (r * MoundDepth));
            return q > 0f ? MoundLift + MoundHalf * Mathf.Sqrt(q) - RimSink * (1f - q) * (1f - q) : MoundLift - RimSink;
        }
        k.Shape(mound, k.Temp(SplatMesh(seed + 7, r, r * MoundDepth, 0f, (x, z, f) => MoundY(x, z))), centre);
        k.Shape(film, k.Temp(SplatMesh(seed, r * 0.85f, r * 0.7f, 0.22f, (x, z, f) => MoundY(x, z) + FilmLift)), centre);
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        for (int b = 0; b < 4; b++)
        {
            float a = b * 1.7f + (seed & 7) * 0.4f;
            Vector3 off = dir * Mathf.Cos(a) * r * 0.95f + perp * Mathf.Sin(a) * r * 0.85f;
            float s = 0.16f + 0.05f * (b % 3);
            k.Ball(film, WithLocalY(pos, off, s * 0.35f), new Vector3(s, s * 0.7f, s));
        }
        RockOrBlob(root, k, "rock_09", pos, -dir * r * 1.05f + perp * 0.4f, yaw + 25f, 0.75f);
        RockOrBlob(root, k, "rock_09", pos, perp * r * 1.1f, yaw - 60f, 0.55f);
    }

    // A stain with a ragged rim (a slime film, a blood splash): rings of vertices out to a wandering rim, one mesh, so no
    // seams. `ragged` is how far the rim wanders (share of the radius); `height` gives each vertex's rise from its position
    // in the mesh and its ring share (0 centre, 1 rim).
    internal static Mesh SplatMesh(int seed, float radiusX, float radiusZ, float ragged, System.Func<float, float, float, float> height)
    {
        const int Rim = 28, Rings = 6;
        var rng = new System.Random(seed);
        float p1 = (float)rng.NextDouble() * 6.283f, p2 = (float)rng.NextDouble() * 6.283f, p3 = (float)rng.NextDouble() * 6.283f;
        var v = new Vector3[1 + Rim * Rings];
        var t = new System.Collections.Generic.List<int>(Rim * 3 * (2 * Rings - 1));
        v[0] = new Vector3(0f, height(0f, 0f, 0f), 0f);
        for (int i = 0; i < Rim; i++)
        {
            float a = i * 6.283f / Rim;
            // Three waves of different count give lobes and notches that never repeat evenly.
            float w = 1f + ragged * (0.55f * Mathf.Sin(3f * a + p1) + 0.3f * Mathf.Sin(5f * a + p2) + 0.15f * Mathf.Sin(9f * a + p3));
            for (int j = 1; j <= Rings; j++)
            {
                float f = (float)j / Rings;
                float x = Mathf.Sin(a) * radiusX * w * f, z = Mathf.Cos(a) * radiusZ * w * f;
                v[1 + i * Rings + (j - 1)] = new Vector3(x, height(x, z, f), z);
            }
        }
        for (int i = 0; i < Rim; i++)
        {
            int c = 1 + i * Rings, d = 1 + (i + 1) % Rim * Rings;
            t.Add(0); t.Add(c); t.Add(d);
            for (int j = 0; j < Rings - 1; j++)
            {
                t.Add(c + j); t.Add(c + j + 1); t.Add(d + j + 1);
                t.Add(c + j); t.Add(d + j + 1); t.Add(d + j);
            }
        }
        var m = new Mesh { name = "Mancha", vertices = v };
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // Where the marked beast sleeps: scanned rocks, a flattened straw bed and gnawed bones.
    void BuildLair(Transform root, FurnitureKit k, Vector3 pos, Vector3 dir, Vector3 perp, int seed)
    {
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        RockOrBlob(root, k, "rock_07", pos, -dir * 1.2f + perp * 0.3f, yaw + (seed & 0x3f), ErrandSiteTuning.LairRockSize);
        RockOrBlob(root, k, "rock_09", pos, -dir * 0.6f - perp * 1.1f, yaw + 110f, ErrandSiteTuning.LairRockSize * 0.6f);
        var straw = Furniture.Tinted(ErrandSiteTuning.LairStrawTint, Furniture.Straw, 0.5f, 0.1f);
        IrregularPatch(k, straw, pos, dir, perp, seed, 0.02f, 1.5f, 1.2f, 0.08f);
        AddBones(k, pos, dir, perp, seed, 2);
    }

    // A flat patch with a ragged outline: three overlapping turned ellipses instead of one even disc.
    void IrregularPatch(FurnitureKit k, Finish f, Vector3 pos, Vector3 dir, Vector3 perp, int seed, float lift, float length, float width, float thick)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.1f + (seed & 15) * 0.37f;
            Vector3 off = (dir * Mathf.Cos(a) * length + perp * Mathf.Sin(a) * width) * 0.22f;
            float s = 0.62f + 0.12f * ((seed >> i) & 3) / 3f;
            var turn = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + a * 40f, 0f);
            k.Push(WithLocalY(pos, off, lift + 0.004f * i), turn);
            k.Ball(f, Vector3.zero, new Vector3(width * s, thick, length * s));
            k.Pop();
        }
    }

    // Stolen goods by the camp: scanned crates (one on the other), a barrel and burlap sacks.
    void BuildSupplyPile(Transform root, FurnitureKit k, Vector3 pos, Vector3 dir, Vector3 perp, int seed, Finish planks, Finish rope, Finish sackCloth)
    {
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + (seed & 0x1f);
        float c = ErrandSiteTuning.SupplyCrateSize;
        Vector3 crateAt = WithLocalY(pos, -perp * 0.4f, 0f);
        if (ScannedProps.Spawn(root, "wooden_crate_01", crateAt, yaw, c, out Bounds low, ScannedProps.Fit.Longest))
            ScannedProps.Spawn(root, "wooden_crate_02", new Vector3(crateAt.x + 0.04f, low.max.y, crateAt.z), yaw + 17f, c * 0.8f, ScannedProps.Fit.Longest);
        else
        {
            k.Box(planks, crateAt + Vector3.up * c * 0.5f, new Vector3(c, c, c), new Vector3(0f, yaw, 0f));
            k.Box(planks, crateAt + Vector3.up * c * 1.4f, new Vector3(c * 0.8f, c * 0.8f, c * 0.8f), new Vector3(0f, yaw + 17f, 0f));
        }
        if (!ScannedProps.Spawn(root, "wine_barrel_01", WithLocalY(pos, perp * 0.55f + dir * 0.1f, 0f), yaw, ErrandSiteTuning.SupplyBarrelSize, ScannedProps.Fit.Height))
            k.Rod(planks, WithLocalY(pos, perp * 0.55f, 0f), WithLocalY(pos, perp * 0.55f, ErrandSiteTuning.SupplyBarrelSize), 0.3f);
        k.Ball(sackCloth, WithLocalY(pos, dir * 0.55f - perp * 0.1f, 0.2f), new Vector3(0.5f, 0.42f, 0.62f));
        k.Ball(sackCloth, WithLocalY(pos, dir * 0.5f + perp * 0.35f, 0.17f), new Vector3(0.44f, 0.36f, 0.5f));
        k.Box(rope, WithLocalY(pos, dir * 0.55f - perp * 0.1f, 0.38f), new Vector3(0.08f, 0.06f, 0.08f));
    }

    // A rough post with a crossarm and a hanging bone horn (the horn alone falls when sabotaged).
    void BuildHornPost(Transform root, FurnitureKit k, Vector3 pos, Vector3 dir, Vector3 perp, int seed, FurnitureStyle style, Finish darkWood, Finish rope)
    {
        float h = ErrandSiteTuning.HornPostHeight;
        Vector3 basePt = WithLocalY(pos, Vector3.zero, -0.12f);
        Vector3 top = basePt + Vector3.up * (h + 0.12f);
        k.Beam(darkWood, basePt, top, 0.17f, 0.17f);
        k.Beam(darkWood, WithLocalY(pos, -perp * 0.6f, -0.05f), basePt + Vector3.up * 0.9f, 0.08f, 0.08f);
        Vector3 armEnd = top - Vector3.up * 0.18f + perp * 0.7f;
        k.Beam(darkWood, top - Vector3.up * 0.18f - perp * 0.12f, armEnd, 0.1f, 0.1f);
        k.Box(rope, top - Vector3.up * 0.18f, new Vector3(0.22f, 0.1f, 0.22f));
        Vector3 hang = armEnd - perp * 0.08f;
        k.Rod(rope, hang, hang - Vector3.up * 0.32f, 0.014f);

        var horn = new GameObject("CuernoAlarma");
        horn.transform.SetParent(root, false);
        horn.transform.localPosition = hang - Vector3.up * 0.36f;
        var hk = new FurnitureKit(seed ^ 0x4C0, style);
        var bone = Furniture.Tinted(new Color(0.78f, 0.70f, 0.55f), Furniture.Plaster, 0.3f, 0.45f);
        Vector3 prev = -dir * 0.32f;
        for (int s = 1; s <= 5; s++)
        {
            float t = s / 5f;
            Vector3 p = -dir * 0.32f + dir * (0.64f * t) + Vector3.up * (0.16f * Mathf.Sin(t * Mathf.PI * 0.9f));
            hk.Rod(bone, prev, p, Mathf.Lerp(0.03f, 0.075f, t));
            prev = p;
        }
        hk.Ball(bone, prev, new Vector3(0.17f, 0.17f, 0.17f));
        hk.Box(rope, Vector3.zero, new Vector3(0.1f, 0.05f, 0.1f));
        var hornMesh = hk.Build("Cuerno");
        hornMesh.transform.SetParent(horn.transform, false);
        hornModel = horn.transform;
    }

    // The errand crate: a scanned wooden crate with two rope bands.
    // Built unturned around the root (its bottom centre); the root carries the yaw, so it can be lifted and set down whole.
    void BuildCargoCrate(Transform root, Vector3 pos, float yaw, int seed, FurnitureStyle style, Finish planks, Finish rope)
    {
        float c = ErrandSiteTuning.CargoCrateSize;
        var ck = new FurnitureKit(seed ^ 0xCA6, style);
        if (!ScannedProps.Spawn(root, "wooden_crate_02", Vector3.zero, 0f, c, out Bounds b, ScannedProps.Fit.Longest))
        {
            b = new Bounds(new Vector3(0f, c * 0.4f, 0f), new Vector3(c, c * 0.8f, c * 0.8f));
            ck.Box(planks, b.center, b.size);
        }
        // Two rope bands, 1.5 cm proud of the crate so they show.
        const float band = 0.035f;
        for (int i = -1; i <= 1; i += 2)
            ck.Box(rope, new Vector3(b.center.x + i * b.size.x * 0.25f, b.center.y, b.center.z), new Vector3(band, b.size.y + 0.03f, b.size.z + 0.03f));
        var go = ck.Build("CuerdasCarga");
        go.transform.SetParent(root, false);
        root.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    // ---------- Runtime hooks ----------

    // A nest or supply pile burned: its materials char and a small fire flares up and dies out.
    public void BurnSiteVisual(int siteIndex)
    {
        if (!rankEBySite.TryGetValue(siteIndex, out var root) || !root || !charred.Add(siteIndex)) return;
        CharRenderers(root);
        AddFire(root.transform.position);
    }

    public void SabotageHornVisual()
    {
        if (!hornModel) return;
        // Cut down: the horn lies cracked at the foot of the post.
        float gy = GroundAt(map, hornModel.position.x, hornModel.position.z);
        hornModel.position = new Vector3(hornModel.position.x, gy + 0.08f, hornModel.position.z);
        hornModel.localRotation = Quaternion.Euler(0f, 35f, 12f);
        CharRenderers(hornModel.gameObject, ErrandSiteTuning.FoundClueDimFactor);
    }

    // A drop of blood as it lands: one ragged splash with two or three specks flung ahead of it.
    internal static void BloodSplash(FurnitureKit k, Finish f, Vector3 at, int seed, float size)
    {
        var rng = new System.Random(seed);
        float yaw = (float)rng.NextDouble() * 360f;
        float r = ErrandSiteTuning.BloodSplashRadius * size;
        k.Shape(f, k.Temp(SplatMesh(seed, r, r * 1.25f, 0.35f, (x, z, s) => 0.004f * (1f - s * s))), at, new Vector3(0f, yaw, 0f));
        var ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        int specks = 2 + rng.Next(2);
        for (int i = 0; i < specks; i++)
        {
            float d = r * (2.1f + 0.7f * i + (float)rng.NextDouble() * 0.4f); // clear of the ragged splash
            var side = Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 50f, 0f) * ahead;
            float s = r * (0.28f - 0.06f * i);
            k.Shape(f, k.Temp(SplatMesh(seed + 101 * (i + 1), s, s * 1.3f, 0.25f, (x, z, q) => 0.002f * (1f - q * q))), at + side * d, new Vector3(0f, yaw, 0f));
        }
    }

    public void AddBloodDrop(Vector3 world)
    {
        bloodFinish ??= MudFinish(ErrandSiteTuning.TrackBloodTint, ErrandSiteTuning.BloodGloss, "Sangre");
        var go = new GameObject($"Sangre_{bloodDrops.Count}");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(world.x, GroundAt(map, world.x, world.z) + ErrandSiteTuning.BloodDropLift, world.z);
        var k = new FurnitureKit(bloodDrops.Count * 31 + 7, FurnitureStyle.FromSeed(map.Seed));
        int n = bloodDrops.Count;
        BloodSplash(k, bloodFinish.Value, Vector3.zero, map.Seed * 17 + n * 31, 1f);
        var mesh = k.Build("Gotas");
        mesh.transform.SetParent(go.transform, false);
        bloodDrops.Add(go);
    }

    // The crate's root is its bottom centre: on the ground at `world`, or held there (`world` already lifted) when carried.
    public void PlaceCargo(Vector3 world, float yaw, bool carried)
    {
        if (!CargoCrate) return;
        CargoCrate.position = carried ? world : new Vector3(world.x, GroundAt(map, world.x, world.z), world.z);
        CargoCrate.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    public void BreakCargoVisual()
    {
        if (!CargoCrate) return;
        CargoCrate.rotation *= Quaternion.Euler(0f, 0f, 18f);
        CharRenderers(CargoCrate.gameObject, ErrandSiteTuning.FoundClueDimFactor);
    }

    void CharRenderers(GameObject root, float factor = ErrandSiteTuning.BurnCharFactor)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (!r) continue;
            var mats = r.sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                if (!mats[m]) continue;
                var mat = new Material(mats[m]);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.GetColor("_BaseColor") * factor);
                else mat.color *= factor;
                owned?.Assets.Add(mat);
                mats[m] = mat;
            }
            r.sharedMaterials = mats;
        }
    }

    // A flame tongue: round at the foot, pointed at the tip; 1 wide, 1 tall, its root at the origin.
    static Mesh flameTongue;
    static Mesh FlameTongue => flameTongue ? flameTongue : flameTongue = ProceduralMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.32f, 0.06f),
        new Vector2(0.5f, 0.2f), new Vector2(0.44f, 0.4f), new Vector2(0.26f, 0.66f), new Vector2(0.09f, 0.88f), new Vector2(0f, 1f) }, 10);

    void AddFire(Vector3 at)
    {
        var go = new GameObject("FuegoQuema");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(at.x, GroundAt(map, at.x, at.z), at.z);
        // Tongues of flame: pointed, leaning orange teardrops around a yellow core over a dull red ember bed.
        var flame = Furniture.Glow(ForestGameTuning.FlameColor * new Color(1f, 0.55f, 0.3f), 0.7f);
        var core = Furniture.Glow(ForestGameTuning.FlameColor, 0.6f);
        var ember = Furniture.Glow(new Color(0.55f, 0.12f, 0.04f), 0.8f);
        var k = new FurnitureKit(Mathf.RoundToInt(at.x * 13f + at.z * 7f), FurnitureStyle.FromSeed(map.Seed));
        k.Ball(ember, new Vector3(0f, 0.04f, 0f), new Vector3(0.7f, 0.08f, 0.6f));
        for (int t = 0; t < 5; t++)
        {
            float a = t * 1.256f;
            float h = 0.42f + 0.16f * (t % 3);
            var lean = Quaternion.Euler(Mathf.Sin(a) * 14f, 0f, -Mathf.Cos(a) * 14f); // tips lean outward
            k.Add(flame, FlameTongue, new Vector3(Mathf.Cos(a) * 0.15f, 0.04f, Mathf.Sin(a) * 0.13f), lean, new Vector3(0.24f, h, 0.24f));
        }
        k.Add(core, FlameTongue, new Vector3(0f, 0.04f, 0f), Quaternion.identity, new Vector3(0.22f, 0.4f, 0.22f));
        var mesh = k.Build("FuegoMalla");
        mesh.transform.SetParent(go.transform, false);
        var lightGo = new GameObject("LuzQuema");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = Vector3.up * 0.8f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = ForestGameTuning.CampfireLightColor;
        light.range = ErrandSiteTuning.BurnFireLightRange;
        light.intensity = ErrandSiteTuning.BurnFireLightIntensity;
        light.shadows = LightShadows.None;
        fires.Add(new FireEntry { Root = go.transform, Light = light, Left = ErrandSiteTuning.BurnFireSeconds });
    }

    void UpdateFires(float dt)
    {
        for (int i = fires.Count - 1; i >= 0; i--)
        {
            var f = fires[i];
            if (!f.Root) { fires.RemoveAt(i); continue; }
            f.Left -= dt;
            float t = Mathf.Clamp01(f.Left / ErrandSiteTuning.BurnFireSeconds);
            f.Root.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, t);
            if (f.Light) f.Light.intensity = ErrandSiteTuning.BurnFireLightIntensity * t;
            if (f.Left > 0f) continue;
            f.Root.gameObject.SetActive(false); // burned out: only the charred site is left
            fires.RemoveAt(i);
        }
    }

    public bool FireBurningForTest => fires.Count > 0;
}

using System;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

/// <summary>
/// Named gameplay and visual constants for herding sheep into the corral during forest and meadow outings.
/// </summary>
public static class HerdTuning
{
    public const float HerdFleeRadius = 6.5f;
    public const float HerdFleeSpeed = 4.8f;
    public const float HerdPenRadius = 3.0f;
    public const float HerdIdleSpeed = 0.85f;
    public const float HerdPenSettleSpeed = 3.0f;
    public const float CorralFunnelBias = 0.28f; // gentle steering toward the corral when already herded in its general direction
    public const float HerdIdleStepMin = 0.8f;
    public const float HerdIdleStepMax = 2.1f;
    public const float HerdIdleWaitMin = 1.6f;
    public const float HerdIdleWaitMax = 4.0f;
    public const float HerdPenRoamRadius = 1.1f;
    public const float HerdTurnSpeed = 8.0f;
    public const float CornerStuckCheckSeconds = 0.35f; // time window to detect a fleeing sheep pinned in a corner
    public const float CornerStuckMinTravel = 0.22f;    // metres of net travel below which the sheep triggers corner escape
    public const float CornerEscapeSeconds = 0.95f;     // commitment duration to bolt out of a corner without oscillating
    public const float CornerEscapeProbeDist = 2.4f;    // lookahead distance when scoring 360-degree escape directions
    public const float CornerEscapeStepDist = 0.6f;     // probe step size along each candidate escape ray
    public const float CornerClearanceMargin = 0.32f;   // nav clearance check around the sheep's body
    public const float LostTipDeg = 90.0f;   // a sheep killed by wolves lies on its side
    public const float LostLiftY = 0.24f;    // keeps the tipped wool body above the ground

    public const float CorralSize = 6.0f;
    public const float CorralHalfSpan = 3.0f;
    public const float CorralGateHalfWidth = 1.25f;

    public const float WoolScaleXZ = 0.34f;
    public const float WoolLengthZ = 0.56f;
    public const float WoolHeightY = 0.38f;
    public const float WoolCenterY = 0.48f;
    public const float LegLength = 0.34f;
    public const float LegRadius = 0.032f;
    public const float WalkBobAmp = 0.045f;
    public const float WalkBobFreq = 11.0f;
    public const float LegSwingDeg = 28.0f;

    public static readonly Color WoolColor = ForestGameTuning.WoolColor;
    public static readonly Color HeadColor = new Color(0.24f, 0.23f, 0.22f);
    public static readonly Color EarColor = new Color(0.18f, 0.17f, 0.17f);
}

/// <summary>
/// Peaceful non-combat sheep at a Herd errand site. Grazes slowly when alone, flees away from the player inside
/// HerdFleeRadius, and settles permanently inside the corral once brought within HerdPenRadius of the pen.
/// </summary>
public sealed class HerdSheep : MonoBehaviour
{
    public int SiteIndex { get; private set; }
    public bool Penned { get; private set; }
    public bool Lost { get; private set; }

    ForestMap map;
    Vector3 penCenter;
    Vector3 settledSpot;
    Transform playerTransform;
    Func<int, Vector3> onPenned;
    System.Random rng;

    Transform bodyPivot;
    Transform[] legPivots;
    Vector3 idleTarget;
    bool hasIdleTarget;
    float idleWait;
    float walkPhase;
    float moveTimer;
    bool movingThisFrame;
    Vector3 fleeAnchor;
    float fleeStuckTimer;
    Vector3 escapeDir;
    float escapeTimer;

    // Shared wool body lathe profile (unit half-height 0.5 around Y, scaled by wool dimensions).
    static readonly Vector2[] WoolProfile =
    {
        new Vector2(0.00f, -0.50f),
        new Vector2(0.32f, -0.44f),
        new Vector2(0.47f, -0.24f),
        new Vector2(0.50f,  0.00f),
        new Vector2(0.47f,  0.24f),
        new Vector2(0.32f,  0.44f),
        new Vector2(0.00f,  0.50f),
    };

    public static HerdSheep Spawn(
        Transform parent,
        ForestMap map,
        int siteIndex,
        int seed,
        Vector3 startPos,
        Vector3 penCenter,
        Transform player,
        Func<int, Vector3> onPennedCallback)
    {
        var root = new GameObject($"Oveja_{siteIndex}");
        if (parent) root.transform.SetParent(parent, false);
        float y = GroundAt(map, startPos.x, startPos.z);
        root.transform.position = new Vector3(startPos.x, y, startPos.z);
        root.transform.rotation = Quaternion.Euler(0f, ((seed & 0xff) / 255f) * 360f, 0f);

        var sheep = root.AddComponent<HerdSheep>();
        sheep.SiteIndex = siteIndex;
        sheep.map = map;
        sheep.penCenter = penCenter;
        sheep.settledSpot = penCenter;
        sheep.playerTransform = player;
        sheep.onPenned = onPennedCallback;
        sheep.rng = new System.Random(unchecked(seed * 7919 + siteIndex * 313));
        sheep.idleWait = sheep.NextRange(0.4f, HerdTuning.HerdIdleWaitMax);

        sheep.BuildVisual(seed);
        return sheep;
    }

    public void SetPlayer(Transform player) => playerTransform = player;

    public void MarkPenned(Vector3 corralSpot)
    {
        Penned = true;
        settledSpot = corralSpot;
        hasIdleTarget = false;
        idleWait = NextRange(HerdTuning.HerdIdleWaitMin, HerdTuning.HerdIdleWaitMax);
    }

    // Killed by wolves: falls on its side and stays there; it no longer moves or reaches the pen.
    public void MarkLost()
    {
        if (Lost || Penned) return;
        Lost = true;
        transform.SetPositionAndRotation(transform.position + Vector3.up * HerdTuning.LostLiftY,
            transform.rotation * Quaternion.Euler(0f, 0f, HerdTuning.LostTipDeg));
    }

    void Update()
    {
        if (map == null || Lost) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        movingThisFrame = false;
        Vector3 pos = transform.position;

        // The whole fenced square counts (a sheep in a corner, 4.2 m from the centre, was left out by the old 3 m circle).
        if (!Penned && (FlatDist(pos, penCenter) <= HerdTuning.HerdPenRadius
            || (Mathf.Abs(pos.x - penCenter.x) <= HerdTuning.CorralHalfSpan && Mathf.Abs(pos.z - penCenter.z) <= HerdTuning.CorralHalfSpan)))
        {
            Vector3 targetSpot = onPenned != null ? onPenned(SiteIndex) : penCenter;
            MarkPenned(targetSpot);
        }

        if (Penned)
        {
            UpdatePenned(pos, dt);
        }
        else
        {
            bool fleeing = false;
            if (playerTransform)
            {
                Vector3 diff = pos - playerTransform.position;
                diff.y = 0f;
                float dist = diff.magnitude;
                if (dist < HerdTuning.HerdFleeRadius)
                {
                    fleeing = true;
                    hasIdleTarget = false;
                    Vector3 fleeDir = dist > 0.01f ? diff / dist : transform.forward;
                    Vector3 toPen = penCenter - pos;
                    toPen.y = 0f;
                    if (toPen.sqrMagnitude > 1f)
                    {
                        toPen.Normalize();
                        if (Vector3.Dot(fleeDir, toPen) > 0.25f)
                            fleeDir = (fleeDir + toPen * HerdTuning.CorralFunnelBias).normalized;
                    }
                    if (escapeTimer > 0f)
                    {
                        escapeTimer -= dt;
                        if (!MoveAlongWalkable(escapeDir, HerdTuning.HerdFleeSpeed * dt, dt))
                        {
                            escapeDir = ChooseEscapeDirection(pos, fleeDir);
                            MoveAlongWalkable(escapeDir, HerdTuning.HerdFleeSpeed * dt, dt);
                        }
                    }
                    else
                    {
                        bool moved = MoveAlongWalkable(fleeDir, HerdTuning.HerdFleeSpeed * dt, dt);
                        if (fleeStuckTimer <= 0f) fleeAnchor = pos;
                        fleeStuckTimer += dt;
                        bool pinned = !moved || (fleeStuckTimer >= HerdTuning.CornerStuckCheckSeconds
                            && FlatDist(transform.position, fleeAnchor) < HerdTuning.CornerStuckMinTravel);
                        if (pinned)
                        {
                            escapeDir = ChooseEscapeDirection(pos, fleeDir);
                            escapeTimer = HerdTuning.CornerEscapeSeconds;
                            fleeStuckTimer = 0f;
                            MoveAlongWalkable(escapeDir, HerdTuning.HerdFleeSpeed * dt, dt);
                        }
                        else if (fleeStuckTimer >= HerdTuning.CornerStuckCheckSeconds)
                        {
                            fleeStuckTimer = 0f;
                            fleeAnchor = transform.position;
                        }
                    }
                }
            }

            if (!fleeing)
            {
                fleeStuckTimer = 0f;
                escapeTimer = 0f;
                UpdateIdleGrazing(pos, dt);
            }
        }

        UpdateAnimation(dt);
    }

    void UpdatePenned(Vector3 pos, float dt)
    {
        Vector3 toSpot = settledSpot - pos;
        toSpot.y = 0f;
        if (toSpot.sqrMagnitude > 0.04f)
        {
            MoveAlongWalkable(toSpot.normalized, HerdTuning.HerdPenSettleSpeed * dt, dt);
            return;
        }

        // Small peaceful grazing shifts near its settled spot inside the corral.
        if (hasIdleTarget)
        {
            Vector3 toIdle = idleTarget - pos;
            toIdle.y = 0f;
            moveTimer += dt;
            if (toIdle.sqrMagnitude < 0.04f || moveTimer > 3.5f || !MoveAlongWalkable(toIdle.normalized, HerdTuning.HerdIdleSpeed * 0.7f * dt, dt))
            {
                hasIdleTarget = false;
                idleWait = NextRange(HerdTuning.HerdIdleWaitMin, HerdTuning.HerdIdleWaitMax);
            }
            return;
        }

        idleWait -= dt;
        if (idleWait <= 0f)
        {
            float a = NextRange(0f, Mathf.PI * 2f);
            float r = NextRange(0.25f, HerdTuning.HerdPenRoamRadius);
            Vector3 cand = settledSpot + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (CanStand(cand.x, cand.z))
            {
                idleTarget = cand;
                hasIdleTarget = true;
                moveTimer = 0f;
            }
            else
            {
                idleWait = 0.8f;
            }
        }
    }

    void UpdateIdleGrazing(Vector3 pos, float dt)
    {
        if (hasIdleTarget)
        {
            Vector3 toTarget = idleTarget - pos;
            toTarget.y = 0f;
            moveTimer += dt;
            if (toTarget.sqrMagnitude < 0.04f || moveTimer > 4.0f || !MoveAlongWalkable(toTarget.normalized, HerdTuning.HerdIdleSpeed * dt, dt))
            {
                hasIdleTarget = false;
                idleWait = NextRange(HerdTuning.HerdIdleWaitMin, HerdTuning.HerdIdleWaitMax);
            }
            return;
        }

        idleWait -= dt;
        if (idleWait > 0f) return;

        float angle = NextRange(0f, Mathf.PI * 2f);
        float dist = NextRange(HerdTuning.HerdIdleStepMin, HerdTuning.HerdIdleStepMax);
        Vector3 cand = pos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
        if (CanStand(cand.x, cand.z))
        {
            idleTarget = cand;
            hasIdleTarget = true;
            moveTimer = 0f;
        }
        else
        {
            idleWait = 0.6f;
        }
    }

    bool MoveAlongWalkable(Vector3 desiredDir, float step, float dt)
    {
        desiredDir.y = 0f;
        if (desiredDir.sqrMagnitude < 1e-6f || step <= 0f) return false;
        desiredDir.Normalize();

        Vector3 pos = transform.position;
        Vector3 moved = Vector3.zero;
        // Try primary direction first, then steered angles all the way around so sheep never deadlock in 90-degree corners.
        float[] steerAngles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f, 180f };
        for (int i = 0; i < steerAngles.Length; i++)
        {
            Vector3 candidateDir = Quaternion.Euler(0f, steerAngles[i], 0f) * desiredDir;
            float nx = pos.x + candidateDir.x * step;
            float nz = pos.z + candidateDir.z * step;
            if (CanStand(nx, nz))
            {
                moved = new Vector3(nx - pos.x, 0f, nz - pos.z);
                break;
            }
        }

        // Axis slide fallback against diagonal obstacles.
        if (moved.sqrMagnitude < 1e-8f)
        {
            float nx = pos.x + desiredDir.x * step;
            float nz = pos.z + desiredDir.z * step;
            if (Mathf.Abs(desiredDir.x) > 0.1f && CanStand(nx, pos.z))
                moved = new Vector3(nx - pos.x, 0f, 0f);
            else if (Mathf.Abs(desiredDir.z) > 0.1f && CanStand(pos.x, nz))
                moved = new Vector3(0f, 0f, nz - pos.z);
        }

        if (moved.sqrMagnitude < 1e-8f) return false;

        Vector3 nextPos = new Vector3(pos.x + moved.x, GroundAt(map, pos.x + moved.x, pos.z + moved.z), pos.z + moved.z);
        transform.position = nextPos;

        Vector3 face = moved.normalized;
        Quaternion targetRot = Quaternion.LookRotation(face, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(dt * HerdTuning.HerdTurnSpeed));
        movingThisFrame = true;
        return true;
    }

    void UpdateAnimation(float dt)
    {
        if (movingThisFrame)
        {
            walkPhase += dt * HerdTuning.WalkBobFreq;
            float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * HerdTuning.WalkBobAmp;
            if (bodyPivot) bodyPivot.localPosition = new Vector3(0f, bob, 0f);
            if (legPivots != null && legPivots.Length == 4)
            {
                float swing = Mathf.Sin(walkPhase) * HerdTuning.LegSwingDeg;
                legPivots[0].localRotation = Quaternion.Euler(swing, 0f, 0f);
                legPivots[1].localRotation = Quaternion.Euler(-swing, 0f, 0f);
                legPivots[2].localRotation = Quaternion.Euler(-swing, 0f, 0f);
                legPivots[3].localRotation = Quaternion.Euler(swing, 0f, 0f);
            }
        }
        else
        {
            if (bodyPivot) bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, Vector3.zero, Mathf.Clamp01(dt * 10f));
            if (legPivots != null)
                for (int i = 0; i < legPivots.Length; i++)
                    if (legPivots[i])
                        legPivots[i].localRotation = Quaternion.Slerp(legPivots[i].localRotation, Quaternion.identity, Mathf.Clamp01(dt * 10f));
        }
    }

    // Scores 12 directions around 360 degrees by open walkable runway so a cornered sheep bolts into open space
    // (even circling past the player when backed into a 90-degree fence corner) instead of pushing into the corner.
    Vector3 ChooseEscapeDirection(Vector3 pos, Vector3 fleeDir)
    {
        Vector3 toPen = penCenter - pos;
        toPen.y = 0f;
        if (toPen.sqrMagnitude > 0.01f) toPen.Normalize();

        Vector3 bestDir = -fleeDir;
        float bestScore = float.NegativeInfinity;
        const int Rays = 12;
        for (int i = 0; i < Rays; i++)
        {
            float rad = i * (Mathf.PI * 2f / Rays);
            var dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            float runway = 0f;
            for (float d = HerdTuning.CornerEscapeStepDist; d <= HerdTuning.CornerEscapeProbeDist + 0.01f; d += HerdTuning.CornerEscapeStepDist)
            {
                if (!HasClearance(pos.x + dir.x * d, pos.z + dir.z * d)) break;
                runway = d;
            }
            float score = runway * 2.0f + Vector3.Dot(dir, fleeDir) * 0.45f + Vector3.Dot(dir, toPen) * 0.35f;
            if (score > bestScore)
            {
                bestScore = score;
                bestDir = dir;
            }
        }
        return bestDir;
    }

    bool HasClearance(float wx, float wz)
    {
        if (!CanStand(wx, wz)) return false;
        float m = HerdTuning.CornerClearanceMargin;
        return CanStand(wx + m, wz) && CanStand(wx - m, wz) && CanStand(wx, wz + m) && CanStand(wx, wz - m);
    }

    bool CanStand(float wx, float wz)
    {
        if (map?.Nav == null) return true;
        var (cx, cz) = map.Nav.WorldToCell(wx, wz);
        return map.Nav.Walkable(cx, cz);
    }

    static float GroundAt(ForestMap map, float wx, float wz)
    {
        if (map?.Nav != null && map.Nav.Relief) return Relief.GroundHeight(map.Nav, wx, wz);
        return 0f;
    }

    static float FlatDist(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    float NextRange(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    void BuildVisual(int seed)
    {
        var style = FurnitureStyle.FromSeed(seed);
        var wool = Furniture.Tinted(HerdTuning.WoolColor, Furniture.Burlap, 0.45f, 0.04f);
        var headMat = Furniture.Tinted(HerdTuning.HeadColor, Furniture.Weave, 0.35f, 0.08f);
        var earMat = Furniture.Tinted(HerdTuning.EarColor, Furniture.Weave, 0.35f, 0.08f);

        var bodyGo = new GameObject("Cuerpo");
        bodyGo.transform.SetParent(transform, false);
        bodyPivot = bodyGo.transform;

        var bk = new FurnitureKit(seed, style);
        // Fleece torso (rotated lathe along local Z so sheep body faces forward +Z).
        var woolMesh = bk.Temp(Lathe(WoolProfile, 12));
        bk.Add(wool, woolMesh, new Vector3(0f, HerdTuning.WoolCenterY, 0f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(HerdTuning.WoolScaleXZ * 1.45f, HerdTuning.WoolLengthZ, HerdTuning.WoolHeightY * 1.25f));
        bk.Add(wool, woolMesh, new Vector3(0f, HerdTuning.WoolCenterY + 0.05f, 0.10f), Quaternion.Euler(78f, 0f, 0f),
            new Vector3(HerdTuning.WoolScaleXZ * 1.25f, HerdTuning.WoolLengthZ * 0.65f, HerdTuning.WoolHeightY * 1.15f));
        // Tail puff and fleece crown.
        bk.Ball(wool, new Vector3(0f, HerdTuning.WoolCenterY + 0.02f, -0.32f), new Vector3(0.14f, 0.14f, 0.14f));
        bk.Ball(wool, new Vector3(0f, 0.68f, 0.34f), new Vector3(0.16f, 0.13f, 0.16f));

        // Dark grey head, snout and drooping ears.
        bk.Add(headMat, woolMesh, new Vector3(0f, 0.56f, 0.39f), Quaternion.Euler(65f, 0f, 0f),
            new Vector3(0.20f, 0.28f, 0.20f));
        bk.Add(headMat, woolMesh, new Vector3(0f, 0.50f, 0.49f), Quaternion.Euler(75f, 0f, 0f),
            new Vector3(0.13f, 0.16f, 0.13f));
        bk.Box(earMat, new Vector3(-0.12f, 0.59f, 0.34f), new Vector3(0.11f, 0.045f, 0.07f), new Vector3(0f, 15f, -24f));
        bk.Box(earMat, new Vector3(0.12f, 0.59f, 0.34f), new Vector3(0.11f, 0.045f, 0.07f), new Vector3(0f, -15f, 24f));

        var builtBody = bk.Build("Lana");
        builtBody.transform.SetParent(bodyPivot, false);

        // Four thin leg pivots under the body.
        Vector3[] legOrigins =
        {
            new Vector3(-0.11f, HerdTuning.LegLength, 0.18f),
            new Vector3(0.11f, HerdTuning.LegLength, 0.18f),
            new Vector3(-0.11f, HerdTuning.LegLength, -0.18f),
            new Vector3(0.11f, HerdTuning.LegLength, -0.18f),
        };
        legPivots = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var lk = new FurnitureKit(seed + i + 17, style);
            lk.Rod(earMat, Vector3.zero, new Vector3(0f, -HerdTuning.LegLength, 0f), HerdTuning.LegRadius);
            var legGo = lk.Build($"Pata_{i}");
            legGo.transform.SetParent(transform, false);
            legGo.transform.localPosition = legOrigins[i];
            legPivots[i] = legGo.transform;
        }
    }
}

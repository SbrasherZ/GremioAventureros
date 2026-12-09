using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Gives a character its place on the floor (Core/Crowd): while enabled and present nobody overlaps it. Also what a walker
// asks of the scene: whether a spot is clear of walls and objects.
public sealed class CrowdMember : MonoBehaviour
{
    public readonly CrowdBody Body = new CrowdBody();
    public Func<bool> Presence; // null: present while enabled (hidden or flying characters take no floor space)

    internal static readonly List<CrowdMember> All = new List<CrowdMember>();
    static readonly List<CrowdBody> present = new List<CrowdBody>();
    static readonly Collider[] hits = new Collider[16];
    static CrowdSystem system;
    CharacterController controller;
    bool isPresent; // Body is in present (set by Gather): saves a list search per member in Resolve

    public static IReadOnlyList<CrowdBody> Bodies => present; // those present this frame
    public static SpotFree Walls; // further limits of a scene (the cave's rock, the arena's walls); null in the guild
    public static readonly HashSet<Collider> Passable = new HashSet<Collider>(); // doors that open for whoever walks up
    public static readonly SpotFree Free = IsFree;

    public static CrowdMember Add(GameObject go, float radius = CrowdTuning.BodyRadius, int rank = CrowdTuning.IdleRank)
    {
        var m = go.AddComponent<CrowdMember>();
        m.Body.Radius = radius;
        m.Body.Rank = rank;
        return m;
    }

    void Awake() => controller = GetComponent<CharacterController>();

    void OnEnable()
    {
        All.Add(this);
        if (!system) system = new GameObject("Multitud").AddComponent<CrowdSystem>();
    }

    void OnDisable()
    {
        All.Remove(this);
        present.Remove(Body);
    }

    static bool IsFree(float x, float z, float radius)
    {
        if (Walls != null && !Walls(x, z, radius)) return false;
        int n = Physics.OverlapCapsuleNonAlloc(new Vector3(x, 0.45f, z), new Vector3(x, 1.55f, z), radius, hits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (IsObstacle(hits[i])) return false;
        return true;
    }

    // Walls are boxes; furniture is boxes or its own shape (mesh or capsule, registered in FurnitureShapes, so terrain and
    // armour meshes never count); floors lie under the knees, arches over the heads, and characters are not objects.
    static bool IsObstacle(Collider c) =>
        (c is BoxCollider || FurnitureShapes.Contains(c)) && c.bounds.max.y > 0.12f && c.bounds.min.y < 1.85f && !Passable.Contains(c);

    static readonly HashSet<Collider> FurnitureShapes = new HashSet<Collider>();
    static int pruneShapesAt = 256;

    // Furniture.AddCollider hands over every mesh or capsule collider it makes (decision 2026-12-08: walk around the real shape).
    public static void AddFurnitureShape(Collider c)
    {
        if (FurnitureShapes.Count >= pruneShapesAt)
        {
            FurnitureShapes.RemoveWhere(x => !x); // pieces destroyed by a rebuild or a new scene
            pruneShapesAt = Mathf.Max(256, FurnitureShapes.Count * 2);
        }
        FurnitureShapes.Add(c);
    }

    // Where a straight step from one point towards another can end without entering a wall or object: all the way, along one
    // axis, or nowhere. Someone already inside one is let out.
    public static Vector3 Slide(Vector3 from, Vector3 to, float radius)
    {
        float r = Mathf.Min(radius, CrowdTuning.ObstacleRadius);
        if (IsFree(to.x, to.z, r) || !IsFree(from.x, from.z, r)) return to;
        if (IsFree(to.x, from.z, r)) return new Vector3(to.x, to.y, from.z);
        if (IsFree(from.x, to.z, r)) return new Vector3(from.x, to.y, to.z);
        return new Vector3(from.x, to.y, from.z);
    }

    // shortcut: every pair is compared (100 characters are 5000 pairs); a grid of cells if the town ever holds several hundred.
    internal static void Gather()
    {
        present.Clear();
        foreach (var m in All)
        {
            m.isPresent = false;
            if (m.Presence != null && !m.Presence()) continue;
            var p = m.transform.position;
            m.Body.X = p.x;
            m.Body.Z = p.z;
            present.Add(m.Body);
            m.isPresent = true;
        }
    }

    internal static void Resolve()
    {
        Gather();
        Crowd.Separate(present, Free);
        foreach (var m in All)
        {
            var p = m.transform.position;
            float dx = m.Body.X - p.x, dz = m.Body.Z - p.z;
            if (dx * dx + dz * dz < 1e-8f || !m.isPresent) continue;
            if (m.controller)
            {
                if (m.controller.enabled) m.controller.Move(new Vector3(dx, 0f, dz));
            }
            else m.transform.position = new Vector3(m.Body.X, p.y, m.Body.Z);
        }
    }
}

// Runs before everyone else in the frame: Update lists who is present, LateUpdate parts whoever ended up overlapping.
[DefaultExecutionOrder(-500)]
public sealed class CrowdSystem : MonoBehaviour
{
    void Update() => CrowdMember.Gather();

    void LateUpdate()
    {
        // A menu that froze time this very frame still finds its deltaTime here: the scale says nobody moves any more.
        if (Time.deltaTime > 0f && Time.timeScale > 0f) CrowdMember.Resolve();
    }
}

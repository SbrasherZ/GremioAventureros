using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class HairSpringConfig
{
    public float scale = 1f;
    public HairSpringGroupConfig[] groups;
}

[Serializable]
public sealed class HairSpringGroupConfig
{
    public float stiffness;
    public float gravityPower;
    public Vector3 gravityDir;
    public float drag;
    public float hitRadius;
    public string[] roots;
}

public enum HairZone
{
    Bangs,
    Sides,
    Back,
    Locks,
}

// VRMSpringBone-style Verlet hair physics driven in LateUpdate after body posing.
public sealed class HairSpring : MonoBehaviour
{
    public const float LeafTail = 0.07f;
    public const float MaxStep = 1f / 30f;
    public const float TeleportDistance = 0.5f;
    public const float SimulateDistance = 20f;
    // Share of the body's own travel the hair follows rigidly; only the rest makes it trail. At 0 a slow walk swept
    // long hair back as if running (Verlet keeps the whole world-space displacement as lag).
    public const float BodyTravelFollow = 0.93f; // 0.85 still swung waist-long hair 24 cm off the back at 1 m/s

    const float HeadRadius = 0.100f;
    const float HeadUpOffset = 0.10f;
    const float HeadBackOffset = 0.013f;
    const float NeckRadius = 0.050f;
    const float NeckUpOffset = 0.028f;
    const float UpperChestCenterRadius = 0.100f;
    const float UpperChestSideRadius = 0.070f;
    const float UpperChestSideOffset = 0.05f;
    const float UpperChestUpOffset = 0.06f;
    const float UpperChestBackOffset = 0.03f;
    const float SpineRadius = 0.120f;
    const float UpperArmRadius = 0.050f;
    const float MinVectorSqrLength = 1e-12f;
    public const float BustMargin = 0.012f; // m the hair stays off the bust's skin: the cloth over it and the card's own thickness
    public const int BustSettleSteps = 45;  // 1.5 s at 30 Hz: the locks come to rest on the bust when it or the hair changes
    public const float BustSettleDt = 1f / 30f;
    const float BackOffset = 0.02f;
    const float ChinDrop = 0.04f;
    const float BangsForward = 0.03f;
    // One side longer (creator «Lado más largo», «Flequillo de lado»): lean 1 makes the right side this much longer and the left this much shorter.
    public const float SideLeanMax = 0.4f;
    public const float BangsLeanMax = 0.4f;
    const float SideLeanFullOffset = 0.04f;  // m from the head's middle where a side chain gets the whole lean
    const float BangsLeanFullOffset = 0.05f; // wider, so the bangs grade across the forehead instead of jumping at the middle

    static readonly float[] UpperArmFractions = { 0f, 0.4f, 0.8f };

    struct GroupData
    {
        public float stiffness;
        public float gravityPower;
        public Vector3 gravityDir;
        public float drag;
        public float hitRadius;
    }

    struct ChainRootData
    {
        public Transform transform;
        public HairZone zone;
        public float side; // m from the head's middle along the body's right at build time (+ = character's right)
    }

    struct JointData
    {
        public Transform transform;
        public Transform parent;
        public Quaternion initialLocalRotation;
        public Vector3 restLocalPosition; // lengthening a strand moves its joints apart along it, so the strand keeps its width
        public Vector3 boneAxis;
        public float length;
        public Quaternion bindLocalRotation; // as modelled; initialLocalRotation is the rest pose, which Settle moves
        public Vector3 prevTail;
        public Vector3 currentTail;
        public int groupIndex;
        public int rootIndex;
        public int restInside; // bit c: the rest tail sits inside body sphere c, which then leaves this joint alone
    }

    struct SphereColliderData
    {
        public Transform bone;
        public Vector3 localOffset;
        public float radius;
        public bool exact; // radius already counts the hair's thickness (armour spheres): no hitRadius on top
    }

    GroupData[] groups;
    ChainRootData[] chainRoots;
    JointData[] joints;
    Dictionary<Transform, HairZone> rootZones;
    SphereColliderData[] colliders;
    int bodyColliderCount; // the first ones are the body's; the bust's and the extras follow them (JoinColliders)
    SphereColliderData[] bustColliders = Array.Empty<SphereColliderData>(), extraColliders = Array.Empty<SphereColliderData>();
    Vector3[] colliderCenters;

    Renderer hairRenderer;
    Transform trackedHead;
    Vector3 lastHeadPosition;
    Transform trackedBody;
    Vector3 lastBodyPosition;
    float fitScale = 1f;
    bool initialized;
    bool needsReset;
    bool resetOnSkipDone;
    bool[] pinned; // joints held at rest (inside a helmet)

    public void Init(
        HairSpringGroupConfig[] groupConfigs,
        float scale,
        IReadOnlyList<Transform> roots,
        Transform bodyRoot,
        Transform head,
        Transform neck = null,
        Transform upperChest = null,
        Transform spine = null,
        Transform leftUpperArm = null,
        Transform rightUpperArm = null,
        Transform leftLowerArm = null,
        Transform rightLowerArm = null,
        bool enableColliders = true)
    {
        hairRenderer = GetComponent<Renderer>();
        trackedHead = head != null ? head : (bodyRoot != null ? bodyRoot : transform);
        trackedBody = bodyRoot;

        fitScale = scale > 0f ? scale : 1f;
        BuildGroupsAndJoints(groupConfigs, fitScale, roots, bodyRoot, head);

        if (enableColliders && bodyRoot != null)
            BuildColliders(fitScale, bodyRoot, head, neck, upperChest, spine, leftUpperArm, rightUpperArm, leftLowerArm, rightLowerArm);
        else
            colliders = Array.Empty<SphereColliderData>();

        colliderCenters = colliders.Length > 0 ? new Vector3[colliders.Length] : Array.Empty<Vector3>();
        bodyColliderCount = colliders.Length;

        initialized = joints.Length > 0;
        ResetPose();
        needsReset = true;
    }

    public HairZone ZoneOf(Transform root) =>
        root != null && rootZones != null && rootZones.TryGetValue(root, out var zone) ? zone : HairZone.Sides;

    // sideLean and bangsLean run -1..1: + makes the character's right side longer and the left shorter (sides and locks, or bangs).
    // Bumped by every call that reshapes or re-rests the hair, so a caller can tell whether its last setup still stands.
    public int Changes { get; private set; }

    public void SetZoneScales(float bangs, float sides, float back, float locks, float sideLean = 0f, float bangsLean = 0f)
    {
        if (chainRoots == null || joints == null) return;
        Changes++;

        var rootScales = new float[chainRoots.Length];
        for (int i = 0; i < chainRoots.Length; i++)
        {
            rootScales[i] = ScaleForZone(chainRoots[i].zone, bangs, sides, back, locks) * LeanFactor(chainRoots[i], sideLean, bangsLean);
            var root = chainRoots[i].transform;
            if (root != null)
                root.localScale = Vector3.one; // a scaled root also fattened the strand (author, 2026-11-25: «se ve muy grueso»)
        }

        for (int i = 0; i < joints.Length; i++)
        {
            var j = joints[i].transform;
            if (j != null && j != chainRoots[joints[i].rootIndex].transform)
                j.localPosition = joints[i].restLocalPosition * rootScales[joints[i].rootIndex];
        }

        for (int i = 0; i < joints.Length; i++)
        {
            ref JointData joint = ref joints[i];
            var j = joint.transform;
            if (j == null) continue;
            if (j.childCount > 0)
            {
                joint.length = Vector3.Distance(j.position, j.GetChild(0).position);
            }
            else
            {
                joint.length = LeafTail * fitScale * rootScales[joint.rootIndex];
            }
        }

        ResetPose();
    }

    // Joints whose rest position is inside a helmet stay at rest so the hair squashed under it stays there; the rest swing.
    public void PinJoints(System.Predicate<Vector3> inside)
    {
        if (joints == null) return;
        Changes++;
        ResetPose();
        pinned = new bool[joints.Length];
        PinnedCount = 0;
        for (int i = 0; i < joints.Length; i++)
            if (joints[i].transform != null && inside(joints[i].transform.position)) { pinned[i] = true; PinnedCount++; }
    }

    public int PinnedCount { get; private set; }

    // Extra spheres (world centre at the current pose, each following its bone), e.g. armour plates measured by HeavyArmour;
    // a new call replaces the previous extras, the body's own spheres stay.
    public void SetExtraColliders(IReadOnlyList<(Transform bone, Vector3 centre, float radius)> extra)
    {
        if (colliders == null) return;
        Changes++;
        var list = new List<SphereColliderData>();
        foreach (var (bone, centre, radius) in extra)
            if (bone != null) list.Add(new SphereColliderData { bone = bone, localOffset = bone.InverseTransformPoint(centre), radius = radius, exact = true });
        extraColliders = list.ToArray();
        JoinColliders();
    }

    // The bust (BodyJiggle.BustSpheres: centre in the bone's space, so it rides the jiggle). Unlike the body's own spheres, a
    // lock resting inside one is pushed out: the hair is modelled on a flat chest and sinks into a big one (author, 2026-11-28).
    // A new call replaces the previous ones; the armour's extras stay.
    public void SetBustColliders(IReadOnlyList<(Transform bone, Vector3 local, float radius)> bust)
    {
        if (colliders == null) return;
        Changes++;
        var list = new List<SphereColliderData>();
        foreach (var (bone, local, radius) in bust)
            if (bone != null) list.Add(new SphereColliderData { bone = bone, localOffset = local, radius = radius, exact = true });
        bustColliders = list.ToArray();
        JoinColliders();
    }

    void JoinColliders()
    {
        var list = new List<SphereColliderData>(bodyColliderCount + bustColliders.Length + extraColliders.Length);
        for (int i = 0; i < bodyColliderCount; i++) list.Add(colliders[i]);
        list.AddRange(bustColliders);
        list.AddRange(extraColliders);
        colliders = list.ToArray();
        colliderCenters = new Vector3[colliders.Length];
    }

    // Back to the modelled rest pose, before settling again on something that changed (the bust bar going down).
    public void Unsettle()
    {
        if (joints == null) return;
        Changes++;
        for (int i = 0; i < joints.Length; i++)
            if (pinned == null || !pinned[i]) joints[i].initialLocalRotation = joints[i].bindLocalRotation;
        ResetPose();
    }

    // Lets the hair fall onto what it rests on (armour spheres) and keeps that as its rest pose: unsimulated (far, low
    // graphics) it stays there, and the stiffness pulls toward it instead of back through the plates. Pinned joints keep theirs.
    // shortcut: settled in the pose at the call (Equip: rest pose); a later SetZoneScales keeps the old drape.
    public void Settle(int steps, float dt)
    {
        if (!initialized) return;
        Changes++;
        ResetPose();
        for (int s = 0; s < steps; s++) Simulate(dt);
        for (int i = 0; i < joints.Length; i++)
            if (joints[i].transform != null && (pinned == null || !pinned[i]))
                joints[i].initialLocalRotation = joints[i].transform.localRotation;
        ResetPose();
    }

    public void ResetPose()
    {
        if (joints == null) return;
        for (int i = 0; i < joints.Length; i++)
        {
            var j = joints[i].transform;
            if (j == null) continue;
            j.localRotation = joints[i].initialLocalRotation;
            Vector3 restDir = j.rotation * joints[i].boneAxis;
            Vector3 tail = j.position + restDir * joints[i].length;
            joints[i].prevTail = tail;
            joints[i].currentTail = tail;
            // Long cards rest 12 mm off the back, inside the body spheres (bigger than the body): pushing them out
            // stuck strands out sideways (flequillo_largo) and swung a panel over the shoulder (despeinado_largo).
            joints[i].restInside = 0;
            if (colliders == null) continue;
            float hit = groups[joints[i].groupIndex].hitRadius;
            for (int c = 0; c < bodyColliderCount && c < 32; c++)
            {
                var bone = colliders[c].bone;
                if (bone == null) continue;
                float r = colliders[c].radius + hit;
                if ((tail - bone.TransformPoint(colliders[c].localOffset)).sqrMagnitude < r * r) joints[i].restInside |= 1 << c;
            }
        }
        lastHeadPosition = trackedHead != null ? trackedHead.position : transform.position;
        if (trackedBody != null) lastBodyPosition = trackedBody.position;
        needsReset = false;
        resetOnSkipDone = false;
    }

    public void Simulate(float dt)
    {
        if (!initialized || dt <= 0f) return;

        Vector3 headPos = trackedHead != null ? trackedHead.position : transform.position;
        if (needsReset || (headPos - lastHeadPosition).sqrMagnitude > TeleportDistance * TeleportDistance)
        {
            ResetPose();
            return;
        }
        lastHeadPosition = headPos;
        resetOnSkipDone = false;

        Vector3 carried = Vector3.zero;
        if (trackedBody != null)
        {
            carried = (trackedBody.position - lastBodyPosition) * BodyTravelFollow;
            lastBodyPosition = trackedBody.position;
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            var bone = colliders[i].bone;
            colliderCenters[i] = bone != null ? bone.TransformPoint(colliders[i].localOffset) : Vector3.zero;
        }

        for (int i = 0; i < joints.Length; i++)
        {
            ref JointData joint = ref joints[i];
            if (joint.transform == null || (pinned != null && pinned[i])) continue;

            GroupData group = groups[joint.groupIndex];
            Quaternion parentRotation = joint.parent != null ? joint.parent.rotation : Quaternion.identity;
            Quaternion restRotation = parentRotation * joint.initialLocalRotation;
            Vector3 restDir = restRotation * joint.boneAxis;
            Vector3 jointPos = joint.transform.position;
            // both tails ride with the body: walking adds no new lag, a swing already going keeps its speed
            joint.currentTail += carried;
            joint.prevTail += carried;

            Vector3 nextTail = joint.currentTail
                + (joint.currentTail - joint.prevTail) * (1f - group.drag)
                + restDir * (group.stiffness * dt)
                + group.gravityDir * (group.gravityPower * dt);

            nextTail = ConstrainLength(jointPos, nextTail, restDir, joint.length);

            for (int c = 0; c < colliders.Length; c++)
            {
                if (colliders[c].bone == null || (c < 32 && (joint.restInside & (1 << c)) != 0)) continue; // bits only below bodyColliderCount
                float combinedRadius = colliders[c].radius + (colliders[c].exact ? 0f : group.hitRadius);
                Vector3 diff = nextTail - colliderCenters[c];
                float sqrDist = diff.sqrMagnitude;
                if (sqrDist < combinedRadius * combinedRadius)
                {
                    Vector3 normal = sqrDist > MinVectorSqrLength ? diff / Mathf.Sqrt(sqrDist) : Vector3.up;
                    nextTail = colliderCenters[c] + normal * combinedRadius;
                    nextTail = ConstrainLength(jointPos, nextTail, restDir, joint.length);
                }
            }

            joint.prevTail = joint.currentTail;
            joint.currentTail = nextTail;
            joint.transform.rotation = Quaternion.FromToRotation(restDir, nextTail - jointPos) * restRotation;
        }
    }

    void LateUpdate()
    {
        if (!initialized) return;
        if (hairRenderer != null && !hairRenderer.isVisible)
        {
            MarkSkipped();
            return;
        }

        float maxDist = GameSettings.EffectiveHairPhysicsDistance;
        if (maxDist <= 0f)
        {
            MarkSkipped();
            return;
        }

        var cam = GraphicsApplier.ActiveCamera;
        if (cam != null)
        {
            Vector3 headPos = trackedHead != null ? trackedHead.position : transform.position;
            if ((cam.transform.position - headPos).sqrMagnitude > maxDist * maxDist)
            {
                MarkSkipped();
                return;
            }
        }

        float dt = Time.deltaTime;
        if (dt > MaxStep) dt = MaxStep;
        Simulate(dt);
    }

    void MarkSkipped()
    {
        needsReset = true;
        if (resetOnSkipDone) return;
        for (int i = 0; i < joints.Length; i++)
        {
            if (joints[i].transform != null)
                joints[i].transform.localRotation = joints[i].initialLocalRotation;
        }
        resetOnSkipDone = true;
    }

    static Vector3 ConstrainLength(Vector3 origin, Vector3 point, Vector3 fallbackDir, float length)
    {
        Vector3 delta = point - origin;
        float sqrMag = delta.sqrMagnitude;
        Vector3 dir = sqrMag > MinVectorSqrLength ? delta / Mathf.Sqrt(sqrMag) : fallbackDir;
        return origin + dir * length;
    }

    void BuildGroupsAndJoints(HairSpringGroupConfig[] groupConfigs, float scale, IReadOnlyList<Transform> roots, Transform bodyRoot, Transform head)
    {
        if (groupConfigs == null || groupConfigs.Length == 0 || roots == null || roots.Count == 0)
        {
            groups = Array.Empty<GroupData>();
            chainRoots = Array.Empty<ChainRootData>();
            joints = Array.Empty<JointData>();
            rootZones = null;
            return;
        }

        Transform frame = bodyRoot != null ? bodyRoot : (head != null ? head : transform);
        Vector3 frameUp = frame.up;
        Vector3 frameForward = frame.forward;
        Vector3 headPos = head != null ? head.position : frame.position;

        var groupList = new List<GroupData>(groupConfigs.Length);
        var rootList = new List<ChainRootData>();
        var jointList = new List<JointData>();
        var zoneMap = new Dictionary<Transform, HairZone>();
        var visited = new HashSet<Transform>();

        for (int g = 0; g < groupConfigs.Length; g++)
        {
            var cfg = groupConfigs[g];
            if (cfg == null || cfg.roots == null || cfg.roots.Length == 0) continue;

            int groupIndex = groupList.Count;
            groupList.Add(new GroupData
            {
                stiffness = cfg.stiffness,
                gravityPower = cfg.gravityPower,
                gravityDir = cfg.gravityDir,
                drag = cfg.drag,
                hitRadius = cfg.hitRadius,
            });

            for (int r = 0; r < cfg.roots.Length; r++)
            {
                var root = FindRoot(roots, cfg.roots[r]);
                if (root == null) continue;

                int rootStart = jointList.Count;
                int rootIndex = rootList.Count;
                CollectChain(root, groupIndex, rootIndex, scale, jointList, visited);
                if (jointList.Count == rootStart) continue;

                var lastJoint = jointList[jointList.Count - 1];
                Vector3 tipPos = lastJoint.transform.position + (lastJoint.transform.rotation * lastJoint.boneAxis) * lastJoint.length;
                HairZone zone = ClassifyZone(root.position, tipPos, headPos, frameUp, frameForward);
                rootList.Add(new ChainRootData { transform = root, zone = zone, side = Vector3.Dot(root.position - headPos, frame.right) });
                zoneMap[root] = zone;
            }
        }

        groups = groupList.ToArray();
        chainRoots = rootList.ToArray();
        joints = jointList.ToArray();
        rootZones = zoneMap;
    }

    static HairZone ClassifyZone(Vector3 rootPos, Vector3 tipPos, Vector3 headPos, Vector3 up, Vector3 forward)
    {
        float rootForward = Vector3.Dot(rootPos - headPos, forward);
        if (rootForward < -BackOffset)
            return HairZone.Back;

        float tipUp = Vector3.Dot(tipPos - headPos, up);
        if (tipUp < -ChinDrop)
            return HairZone.Locks;

        if (rootForward > BangsForward)
            return HairZone.Bangs;

        return HairZone.Sides;
    }

    static float LeanFactor(ChainRootData root, float sideLean, float bangsLean) => root.zone switch
    {
        HairZone.Sides or HairZone.Locks => 1f + SideLeanMax * sideLean * Mathf.Clamp(root.side / SideLeanFullOffset, -1f, 1f),
        HairZone.Bangs => 1f + BangsLeanMax * bangsLean * Mathf.Clamp(root.side / BangsLeanFullOffset, -1f, 1f),
        _ => 1f,
    };

    static float ScaleForZone(HairZone zone, float bangs, float sides, float back, float locks) => zone switch
    {
        HairZone.Bangs => bangs,
        HairZone.Sides => sides,
        HairZone.Back => back,
        HairZone.Locks => locks,
        _ => 1f,
    };

    static Transform FindRoot(IReadOnlyList<Transform> roots, string rootName)
    {
        if (string.IsNullOrEmpty(rootName)) return null;
        for (int i = 0; i < roots.Count; i++)
        {
            var t = roots[i];
            if (t != null && string.Equals(t.name, rootName, StringComparison.Ordinal))
                return t;
        }
        return null;
    }

    static void CollectChain(Transform current, int groupIndex, int rootIndex, float scale, List<JointData> jointList, HashSet<Transform> visited)
    {
        if (current == null || !visited.Add(current)) return;

        Vector3 boneAxis;
        float length;
        if (current.childCount > 0)
        {
            var child = current.GetChild(0);
            Vector3 localPos = child.localPosition;
            boneAxis = localPos.sqrMagnitude > MinVectorSqrLength ? localPos.normalized : Vector3.down;
            length = Vector3.Distance(current.position, child.position);
        }
        else
        {
            Vector3 worldDir = Vector3.down;
            if (current.parent != null)
            {
                Vector3 fromParent = current.position - current.parent.position;
                if (fromParent.sqrMagnitude > MinVectorSqrLength)
                    worldDir = fromParent.normalized;
            }
            Vector3 localDir = Quaternion.Inverse(current.rotation) * worldDir;
            boneAxis = localDir.sqrMagnitude > MinVectorSqrLength ? localDir.normalized : Vector3.down;
            length = LeafTail * scale;
        }

        jointList.Add(new JointData
        {
            transform = current,
            parent = current.parent,
            initialLocalRotation = current.localRotation,
            bindLocalRotation = current.localRotation,
            restLocalPosition = current.localPosition,
            boneAxis = boneAxis,
            length = length,
            groupIndex = groupIndex,
            rootIndex = rootIndex,
        });

        for (int i = 0; i < current.childCount; i++)
            CollectChain(current.GetChild(i), groupIndex, rootIndex, scale, jointList, visited);
    }

    void BuildColliders(
        float fitScale,
        Transform bodyRoot,
        Transform head,
        Transform neck,
        Transform upperChest,
        Transform spine,
        Transform leftUpperArm,
        Transform rightUpperArm,
        Transform leftLowerArm,
        Transform rightLowerArm)
    {
        // shortcut: assumes an upright body at Init so bodyRoot axes convert cleanly to each bone's local space.
        Vector3 right = bodyRoot.right;
        Vector3 up = bodyRoot.up;
        Vector3 back = -bodyRoot.forward;

        var list = new List<SphereColliderData>(12);

        if (head != null)
            AddOffsetCollider(list, head, (up * HeadUpOffset + back * HeadBackOffset) * fitScale, HeadRadius * fitScale);

        if (neck != null)
            AddOffsetCollider(list, neck, up * (NeckUpOffset * fitScale), NeckRadius * fitScale);

        if (upperChest != null)
        {
            AddOffsetCollider(list, upperChest, Vector3.zero, UpperChestCenterRadius * fitScale);
            AddOffsetCollider(list, upperChest, (-right * UpperChestSideOffset + up * UpperChestUpOffset + back * UpperChestBackOffset) * fitScale, UpperChestSideRadius * fitScale);
            AddOffsetCollider(list, upperChest, (right * UpperChestSideOffset + up * UpperChestUpOffset + back * UpperChestBackOffset) * fitScale, UpperChestSideRadius * fitScale);
        }

        if (spine != null)
            AddOffsetCollider(list, spine, Vector3.zero, SpineRadius * fitScale);

        AddArmColliders(list, leftUpperArm, leftLowerArm, fitScale);
        AddArmColliders(list, rightUpperArm, rightLowerArm, fitScale);

        colliders = list.ToArray();
    }

    static void AddOffsetCollider(List<SphereColliderData> list, Transform bone, Vector3 worldOffset, float radius)
    {
        list.Add(new SphereColliderData
        {
            bone = bone,
            localOffset = worldOffset.sqrMagnitude > 0f ? bone.InverseTransformVector(worldOffset) : Vector3.zero,
            radius = radius,
        });
    }

    static void AddArmColliders(List<SphereColliderData> list, Transform upperArm, Transform lowerArm, float fitScale)
    {
        if (upperArm == null) return;
        float radius = UpperArmRadius * fitScale;
        if (lowerArm == null)
        {
            AddOffsetCollider(list, upperArm, Vector3.zero, radius);
            return;
        }
        Vector3 armSpan = lowerArm.position - upperArm.position;
        for (int i = 0; i < UpperArmFractions.Length; i++)
            AddOffsetCollider(list, upperArm, armSpan * UpperArmFractions[i], radius);
    }
}

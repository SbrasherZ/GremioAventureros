using UnityEngine;

// Elbows and knees for the arena's goblins (the guild's people keep their straight one-piece limbs). Rig() cuts the arm and
// leg meshes at the elbow, knee and ankle into pivots of their own; then each frame the hand goes, by two-bone IK, where the
// straight arm's pose put it, a little nearer the shoulder so the elbow bends, smoothed so poses flow instead of snapping;
// and the feet stay planted, sliding back under the hips exactly as fast as the body moves while down, swinging forward
// lifted, with the hips sinking just enough for both to reach.
public partial class AdventurerFigure
{
    const float ElbowDrop = 0.3f, KneeY = 0.48f, AnkleY = 0.12f; // figure units: shoulder to elbow; knee and ankle heights
    const float ArmBlendRate = 25;      // 1/s: how fast the arm catches up with a new pose (95% in 0.12 s)
    public const float RestArmExtend = 0.88f;  // the hand this fraction of the straight arm's reach from the shoulder: a bent elbow
    const float GaitStride = 0.5f;      // figure units the body travels per step
    const float StepLift = 0.07f;       // figure units a foot rises at the middle of its swing
    const float KneeRestBend = 0.015f;  // figure units the hips sit below straight legs when standing

    readonly Transform[] forearms = new Transform[2], knees = new Transform[2], feet = new Transform[2];
    readonly Quaternion[] armSmooth = new Quaternion[2], handSmooth = new Quaternion[2];
    readonly float[] extendSmooth = new float[2];
    Vector3 moveDir = Vector3.forward;

    // How far the hand reaches, as a fraction of the straight arm (1: straight, as at the blow).
    public readonly float[] ArmExtend = { RestArmExtend, RestArmExtend };
    // The shield on that hand held square in front, upright and facing forward, wherever the arm puts the hand (a guard). Otherwise
    // the hand keeps the straight arm's turn, and a shield strapped to it faces out to the side as it hangs or swings.
    public readonly bool[] ShieldFront = new bool[2];

    bool Rigged => forearms[0] != null;

    // Before Equip: the shield then straps to the hand, which hangs from the forearm.
    void Rig()
    {
        var limb = new Vector3(1.1f, legLength, 1.1f); // the goblins' short legs, now on the parts instead of the pivots
        for (int i = 0; i < 2; i++)
        {
            var arm = arms[i].Find(arms[i].name);
            forearms[i] = Split(arm, -ElbowDrop, "Antebrazo");
            hands[i].SetParent(forearms[i], false);
            hands[i].localPosition = new Vector3(0, ElbowDrop - ArmReach, 0);
            armSmooth[i] = handSmooth[i] = arms[i].localRotation;
            extendSmooth[i] = RestArmExtend;

            legs[i].localScale = Vector3.one;
            var thigh = legs[i].Find(legs[i].name);
            thigh.localScale = Vector3.Scale(thigh.localScale, limb);
            knees[i] = Split(thigh, KneeY - HipY, "Rodilla");
            feet[i] = Split(knees[i].GetChild(0), AnkleY - HipY, "Tobillo");
        }
    }

    // Moves the triangles of a part below height cut (the part's own coordinates) to a copy under a new pivot at that height,
    // child of the part's pivot: the joint the lower piece turns on. Returns the new pivot.
    static Transform Split(Transform part, float cut, string name)
    {
        var s = part.localScale;
        var joint = Node(name, part.parent, part.localPosition + new Vector3(0, cut * s.y, 0));
        var lower = new GameObject(part.name).transform;
        lower.SetParent(joint, false);
        lower.localPosition = part.localPosition - joint.localPosition;
        lower.localScale = s;
        var owned = lower.gameObject.AddComponent<OwnedMeshes>();
        foreach (var f in part.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = f.sharedMesh;
            var v = mesh.vertices;
            var t = mesh.triangles;
            var above = new System.Collections.Generic.List<int>();
            var below = new System.Collections.Generic.List<int>();
            for (int i = 0; i < t.Length; i += 3)
            {
                var into = v[t[i]].y + v[t[i + 1]].y + v[t[i + 2]].y < 3 * cut ? below : above;
                into.Add(t[i]); into.Add(t[i + 1]); into.Add(t[i + 2]);
            }
            if (below.Count == 0) continue;
            var copy = Subset(mesh, below);
            owned.Meshes.Add(copy);
            var upper = Subset(mesh, above);
            part.GetComponent<OwnedMeshes>().Meshes.Add(upper);
            f.sharedMesh = upper; // the original stays in its owner's list and is freed with it
            var go = new GameObject(f.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(lower, false);
            go.transform.localPosition = f.transform.localPosition;
            go.GetComponent<MeshFilter>().sharedMesh = copy;
            go.GetComponent<MeshRenderer>().sharedMaterial = f.GetComponent<MeshRenderer>().sharedMaterial;
        }
        return joint;
    }

    // A mesh of only these triangles and the vertices they use, so its bounds fit the piece.
    static Mesh Subset(Mesh source, System.Collections.Generic.List<int> triangles)
    {
        var v = source.vertices;
        var n = source.normals;
        var uv = source.uv;
        var map = new System.Collections.Generic.Dictionary<int, int>();
        var nv = new System.Collections.Generic.List<Vector3>();
        var nn = new System.Collections.Generic.List<Vector3>();
        var nuv = new System.Collections.Generic.List<Vector2>();
        var nt = new int[triangles.Count];
        for (int i = 0; i < nt.Length; i++)
        {
            int old = triangles[i];
            if (!map.TryGetValue(old, out int index))
            {
                map[old] = index = nv.Count;
                nv.Add(v[old]);
                if (n.Length > 0) nn.Add(n[old]);
                if (uv.Length > 0) nuv.Add(uv[old]);
            }
            nt[i] = index;
        }
        var mesh = new Mesh { name = source.name };
        mesh.SetVertices(nv);
        if (nn.Count > 0) mesh.SetNormals(nn);
        if (nuv.Count > 0) mesh.SetUVs(0, nuv);
        mesh.SetTriangles(nt, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // The arm toward pose (its straight-arm rotation in torso space): the hand where that pose puts it (nearer by ArmExtend),
    // keeping the pose's orientation, so the weapon in it points as before.
    void SolveArm(int i, Quaternion pose, float dt)
    {
        float k = dt > 0 ? 1 - Mathf.Exp(-ArmBlendRate * dt) : 1; // frozen time (screenshots): straight to the pose
        var q = armSmooth[i] = Quaternion.Slerp(armSmooth[i], pose, k);
        // The hand's own turn: the pose's (then it equals q), or the one that squares a strapped shield to the front.
        var turn = ShieldFront[i] ? Quaternion.AngleAxis(180, Vector3.up) * Quaternion.Inverse(ShieldWant(i)) * ArmRest(i) : pose;
        var h = handSmooth[i] = Quaternion.Slerp(handSmooth[i], turn, k);
        float extend = extendSmooth[i] = Mathf.Lerp(extendSmooth[i], ArmExtend[i], k);
        var shoulder = arms[i].localPosition;
        float side = i == 0 ? 1 : -1;
        var (elbow, hand) = TwoBoneIk.Solve(shoulder, shoulder + q * new Vector3(0, -ArmReach * extend, 0), q * new Vector3(side * 0.5f, 0, -1),
            ElbowDrop, ArmReach - ElbowDrop);
        var along = q * Vector3.down;
        var upper = Quaternion.FromToRotation(along, elbow - shoulder) * q;
        var lower = Quaternion.FromToRotation(along, hand - elbow) * q;
        arms[i].localRotation = upper;
        forearms[i].localRotation = Quaternion.Inverse(upper) * lower;
        hands[i].localRotation = Quaternion.Inverse(lower) * h;
    }

    // Feet from the gait phase in the body's own frame; returns how far forward each thigh points (degrees), and sets the body's
    // height. Hips space, figure units.
    (float left, float right) PlaceLegs()
    {
        float thigh = (HipY - KneeY) * legLength, shin = (KneeY - AnkleY) * legLength, stand = (HipY - AnkleY) * legLength;
        var dir = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * moveDir;
        float a = GaitStride / 2, drop = KneeRestBend * legLength;
        var ankles = new Vector3[2];
        for (int i = 0; i < 2; i++)
        {
            // Down from c = 0 to pi (the foot goes from a ahead to a behind as the body passes over it), then lifted forward.
            float c = Mathf.Repeat(phase + (i == 0 ? 0.5f : -0.5f) * Mathf.PI, 2 * Mathf.PI), off, lift = 0;
            if (c < Mathf.PI) off = a * (1 - 2 * c / Mathf.PI);
            else
            {
                float u = (c - Mathf.PI) / Mathf.PI;
                off = a * (2 * Mathf.SmoothStep(0, 1, u) - 1);
                lift = StepLift * Mathf.Sin(u * Mathf.PI);
            }
            off *= walk;
            lift *= walk;
            ankles[i] = legs[i].localPosition + new Vector3(0, -stand + lift, 0) + dir * off;
            float reach = (thigh + shin) * 0.995f;
            drop = Mathf.Max(drop, stand - lift - Mathf.Sqrt(Mathf.Max(0, reach * reach - off * off)));
        }
        body.localPosition = new Vector3(0, -RootHeight - HipY * scale * (1 - legLength) - drop * scale, 0);
        var pitch = new float[2];
        for (int i = 0; i < 2; i++)
        {
            var hip = legs[i].localPosition;
            var (knee, ankle) = TwoBoneIk.Solve(hip, ankles[i] + Vector3.up * drop, Vector3.forward, thigh, shin);
            var rt = Quaternion.FromToRotation(Vector3.down, knee - hip);
            var rs = Quaternion.FromToRotation(Vector3.down, ankle - knee);
            legs[i].localRotation = rt;
            knees[i].localRotation = Quaternion.Inverse(rt) * rs;
            feet[i].localRotation = Quaternion.Inverse(rs); // flat on the floor
            pitch[i] = Mathf.Atan2((knee - hip).z, hip.y - knee.y) * Mathf.Rad2Deg;
        }
        return (pitch[1], pitch[0]);
    }
}

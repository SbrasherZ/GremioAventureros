using System.Collections.Generic;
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
        // A VRoid duelist's guard points the fist forward, knuckles to the board (PlaceShield squares the board in front of it).
        var turn = TryReachTurn(i, out var reachedTurn) ? reachedTurn
            : !ShieldFront[i] ? pose
            : heldShield[i] != null ? Quaternion.Euler(-ShieldGuardWrist, 0, 0) * Quaternion.Euler(0, 0, armRoll[i])
            : Quaternion.AngleAxis(180, Vector3.up) * Quaternion.Inverse(ShieldWant(i)) * ArmRest(i);
        var h = handSmooth[i] = Quaternion.Slerp(handSmooth[i], turn, k);
        shieldFrontSmooth[i] = Mathf.Lerp(shieldFrontSmooth[i], ShieldFront[i] ? 1 : 0, k);
        float extend = extendSmooth[i] = Mathf.Lerp(extendSmooth[i], ArmExtend[i], k);
        var shoulder = arms[i].localPosition;
        float side = i == 0 ? 1 : -1;
        var (elbow, hand) = TwoBoneIk.Solve(shoulder, shoulder + q * new Vector3(0, -ArmReach * extend, 0), q * new Vector3(side * ElbowFlare, 0, -1),
            ElbowDrop, ArmReach - ElbowDrop);
        var along = q * Vector3.down;
        var upper = Quaternion.FromToRotation(along, elbow - shoulder) * q;
        var lower = Quaternion.FromToRotation(along, hand - elbow) * q;
        arms[i].localRotation = upper;
        forearms[i].localRotation = Quaternion.Inverse(upper) * lower;
        hands[i].localRotation = Quaternion.Inverse(lower) * h;
    }

    // ---------- Fists, and the shield hand of a VRoid duelist ----------
    // Every VRoid hand holding something closes into a fist (CurlFist, from Hold); an open palm only for an orb.
    // The fist closes on the shield's grip and the board is laid each frame just outside the hand and forearm: beside them,
    // facing out, as it hangs or is held ready (arm through the straps), and square in front of the knuckles in the block (the
    // centre grip behind the boss). Measured in ArmourGalleryTests.ShieldHandBehindBoard.
    const float ShieldBackFace = 0.016f;  // m from the board's middle plane to its back (WeaponModel Shield: face 0.012, rim 0.004 further back)
    const float ShieldGap = 0.004f;       // m between the board's back and the nearest hand or forearm skin under it
    const float ShieldCarryRaise = ArmReach - 0.42f; // figure units from the fist up the forearm to the board's middle when carried (as before)
    const float ShieldGuardWrist = 70f;   // degrees the fist is raised from hanging in the block: the forearm points ~67 deg forward of down
    const float ShieldElbowReach = 0.1f;  // m: upper-arm skin this near the elbow also keeps the board off
    const float ShieldLeanFrom = 0.02f;   // m up the forearm from the fist where the arm may lean the board out (the bracer, the elbow cop)
    const float ShieldMaxLean = 25f;      // degrees the board may lean out over the forearm so the fist stays on its grip
    static readonly float[] FistCurl = { 65f, 80f, 55f };  // degrees toward the palm (proximal, intermediate, distal): closed round a 3 cm grip
    static readonly float[] ThumbCurl = { 40f, 50f, 45f }; // degrees toward the palm and across it, over the fingers
    static readonly string[] FingerNames = { "Thumb", "Index", "Middle", "Ring", "Little" };
    static readonly string[] FingerJoints = { "Proximal", "Intermediate", "Distal" };

    readonly Transform[] heldShield = new Transform[2];
    readonly Vector3[] shieldGrip = new Vector3[2];      // the board's middle in the shield's own space (m)
    readonly Bounds[] shieldBox = new Bounds[2];          // the shield's extent in its own space (m)
    readonly (Transform bone, Vector3 local, bool hand)[][] shieldArm = new (Transform, Vector3, bool)[2][]; // the arm's skin, by bone
    readonly float[] shieldFrontSmooth = new float[2];
    readonly Vector2[][] shieldHv = new Vector2[2][]; // PlaceShield's scratch, per arm point: out along the face, up the forearm
    readonly bool[][] shieldUnder = new bool[2][];
    readonly Dictionary<Transform, Quaternion> fingerRest = new Dictionary<Transform, Quaternion>();

    // Closes (or opens) a VRoid hand into a fist: each finger joint turned toward the palm in the bind pose (VRoid's T pose has
    // the palms down), so no assumption about the bones' axes.
    void CurlFist(int i, bool on)
    {
        if (human == null || human.SkinRenderer == null) return;
        var skin = human.SkinRenderer;
        var bones = skin.bones;
        var binds = skin.sharedMesh.bindposes;
        Vector3 palm = skin.transform.InverseTransformDirection(-human.transform.up);
        string side = i == 0 ? "Right" : "Left";
        // The thumb closes over the fingers: toward the palm and across it, from the index to the little finger.
        Vector3 across = BindAt(skin, side + "LittleProximal") - BindAt(skin, side + "IndexProximal");
        Vector3 thumbWay = across.sqrMagnitude > 1e-8f ? (palm + across.normalized).normalized : palm;
        foreach (var finger in FingerNames)
        {
            var curl = finger == "Thumb" ? ThumbCurl : FistCurl;
            var toward = finger == "Thumb" ? thumbWay : palm;
            var joint = new Transform[3];
            var at = new Vector3[3];
            var rot = new Quaternion[3];
            bool bound = true;
            for (int j = 0; j < 3; j++)
            {
                joint[j] = human.Bone(side + finger + FingerJoints[j]);
                int b = joint[j] != null ? System.Array.IndexOf(bones, joint[j]) : -1;
                if (b < 0 || b >= binds.Length) { bound = false; continue; }
                var toMesh = binds[b].inverse;
                at[j] = toMesh.MultiplyPoint3x4(Vector3.zero);
                rot[j] = toMesh.rotation;
            }
            for (int j = 0; j < 3; j++)
            {
                var bone = joint[j];
                if (bone == null) continue;
                if (!fingerRest.TryGetValue(bone, out var rest)) fingerRest[bone] = rest = bone.localRotation;
                bone.localRotation = rest;
                if (!on || !bound) continue;
                var dir = (j < 2 ? at[j + 1] - at[j] : at[j] - at[j - 1]).normalized;
                var bent = Quaternion.FromToRotation(dir, Vector3.RotateTowards(dir, toward, curl[j] * Mathf.Deg2Rad, 0f));
                bone.localRotation = rest * (Quaternion.Inverse(rot[j]) * bent * rot[j]);
            }
        }
    }

    // A bone's place in the skin mesh's space at bind (VRoid's T pose); zero if the skin does not use it.
    Vector3 BindAt(SkinnedMeshRenderer skin, string bone)
    {
        var t = human.Bone(bone);
        int b = t != null ? System.Array.IndexOf(skin.bones, t) : -1;
        var binds = skin.sharedMesh.bindposes;
        return b >= 0 && b < binds.Length ? binds[b].inverse.MultiplyPoint3x4(Vector3.zero) : Vector3.zero;
    }

    // The middle of the closed fist (where a grip goes) in hands[i] space: the mean of the four fingers' joints. hands[i] is
    // the hand bone turned by restRel and moved PalmOffset down it (SyncBones), so this holds in any pose.
    Vector3 FistHole(int i)
    {
        string side = i == 0 ? "Right" : "Left";
        var hb = handBones[i];
        var sum = Vector3.zero;
        int n = 0;
        for (int f = 1; f < FingerNames.Length; f++)
            foreach (var joint in FingerJoints)
            {
                var b = human.Bone(side + FingerNames[f] + joint);
                if (b != null) { sum += b.position; n++; }
            }
        if (hb == null || n == 0) return new Vector3(0, -0.01f, 0.012f);
        var rel = Quaternion.Inverse(hb.rotation) * (sum / n - hb.position);
        return (restRel[side + "Hand"] * rel - Vector3.down * PalmOffset) / scale;
    }

    // The shield in hand i: fist closed, and the arm's skin (hand, fingers, forearm, the upper arm by the elbow) kept by bone so
    // PlaceShield can lay the board just outside it in any pose.
    void StrapShield(int i, Transform shield, Vector3 grip, Bounds box)
    {
        CurlFist(i, true);
        heldShield[i] = shield;
        shieldGrip[i] = grip;
        shieldBox[i] = box;
        string side = i == 0 ? "Right" : "Left";
        var elbow = lowerArmBones[i] != null ? lowerArmBones[i].position : Vector3.zero;
        var list = new List<(Transform, Vector3, bool)>();
        var skins = new List<SkinnedMeshRenderer> { human.SkinRenderer }; // the skin and the plates on it (bracers, elbow cops)
        if (armour != null)
            foreach (var r in armour.Renderers)
                if (r != null && r.GetComponent<Cloth>() == null) skins.Add(r);
        var baked = new Mesh();
        foreach (var smr in skins)
        {
            if (smr == null || smr.sharedMesh == null) continue;
            smr.BakeMesh(baked, true);
            var v = baked.vertices;
            var weights = smr.sharedMesh.boneWeights;
            var bones = smr.bones;
            var tr = smr.transform;
            for (int k = 0; k < v.Length && k < weights.Length; k++)
            {
                var bone = bones[weights[k].boneIndex0]; // the bone that weighs most
                if (bone == null || !bone.name.StartsWith(side)) continue;
                var p = tr.position + tr.rotation * v[k];
                bool keep = bone.name.EndsWith("LowerArm") || bone.name.EndsWith("Hand")
                    || (bone.name.EndsWith("UpperArm") && Vector3.Distance(p, elbow) < ShieldElbowReach);
                bool hand = bone.name.EndsWith("Hand");
                foreach (var finger in FingerNames) hand |= bone.name.StartsWith(side + finger);
                if (keep || hand) list.Add((bone, bone.InverseTransformPoint(p), hand));
            }
        }
        DestroyNow(baked);
        shieldArm[i] = list.ToArray();
        shieldHv[i] = new Vector2[list.Count];
        shieldUnder[i] = new bool[list.Count];
    }

    // The board facing out beside the forearm (carried, ready, parry) or square to the front before the fist (the block),
    // blended as the guard comes up; its back laid on the fist's outer side, leaning out over the bracer and elbow (at most
    // ShieldMaxLean) and pushed out until all the arm under it is ShieldGap behind it.
    void PlaceShield(int i)
    {
        var t = heldShield[i];
        if (t == null || lowerArmBones[i] == null || handBones[i] == null) return;
        var along = (lowerArmBones[i].position - handBones[i].position).normalized; // up the forearm
        var outward = Vector3.ProjectOnPlane(body.rotation * (ShieldWant(i) * Vector3.back), along).normalized;
        var ahead = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
        float w = shieldFrontSmooth[i];
        var n = Vector3.Slerp(outward, ahead, w).normalized; // the board's face
        var up = Vector3.ProjectOnPlane(Vector3.Slerp(along, Vector3.up, w), n).normalized;
        var rot = Quaternion.LookRotation(-n, up); // the shield's front is its -z
        var anchor = hands[i].position + along * (ShieldCarryRaise * scale * (1 - w));
        var right = rot * Vector3.right;
        var box = shieldBox[i];
        Vector2 off = (Vector2)(box.center - shieldGrip[i]);
        var fist = hands[i].position;
        // The board's back as a line h = a + b v over the arm under it (h out along n, v up from the fist): through the fist's
        // outer side, leaning out (b) just enough to clear the bracer and elbow, then pushed out (a) past anything still in it.
        var arm = shieldArm[i];
        var hv = shieldHv[i];
        var under = shieldUnder[i];
        float a = float.NegativeInfinity;
        for (int k = 0; k < arm.Length; k++)
        {
            var p = arm[k].bone.TransformPoint(arm[k].local);
            var rel = p - anchor;
            under[k] = Mathf.Abs(Vector3.Dot(rel, right) - off.x) <= box.extents.x && Mathf.Abs(Vector3.Dot(rel, up) - off.y) <= box.extents.y;
            hv[k] = new Vector2(Vector3.Dot(p - fist, n), Vector3.Dot(p - fist, up));
            if (under[k] && arm[k].hand) a = Mathf.Max(a, hv[k].x);
        }
        if (float.IsNegativeInfinity(a)) a = 0f;
        float b = 0f;
        for (int k = 0; k < arm.Length; k++)
            if (under[k] && !arm[k].hand && hv[k].y > ShieldLeanFrom) b = Mathf.Max(b, (hv[k].x - a) / hv[k].y);
        b = Mathf.Min(b, Mathf.Tan(ShieldMaxLean * Mathf.Deg2Rad));
        for (int k = 0; k < arm.Length; k++)
            if (under[k]) a = Mathf.Max(a, hv[k].x - b * hv[k].y);
        var lean = Quaternion.FromToRotation(up, (up + b * n).normalized); // the board's top leans out by atan(b)
        var nl = lean * n;
        rot = lean * rot;
        float rise = Vector3.Dot(anchor - fist, up);
        var back = fist + up * rise + n * (a + b * rise); // on the board's back line, level with the board's middle
        t.SetPositionAndRotation(back + nl * (ShieldBackFace + ShieldGap) - rot * shieldGrip[i], rot);
        if (clips != null && clips.Falling) LayShield(t, box, along, fist);
    }

    // Falling, the board ends flat on the floor by the fist, face up: upright beside the forearm it stood half buried.
    const float ShieldDropAside = 0.15f; // m further from the hips than the fist
    void LayShield(Transform t, Bounds box, Vector3 along, Vector3 fist)
    {
        float k = LyingShare(0.25f, 0.6f) * (1f - Risen(0f, 0.35f)); // back on the arm as it gets up
        if (k <= 0f) return;
        var head = Vector3.ProjectOnPlane(along, Vector3.up);
        var flat = Quaternion.LookRotation(Vector3.down, head.sqrMagnitude > 1e-4f ? head.normalized : body.forward);
        var from = t.TransformPoint(box.center);
        var aside = Vector3.ProjectOnPlane(fist - hipsBone.position, Vector3.up).normalized * ShieldDropAside;
        var to = new Vector3(fist.x + aside.x, FloorY + box.extents.z * t.lossyScale.z, fist.z + aside.z);
        t.rotation = Quaternion.Slerp(t.rotation, flat, k);
        t.position += Vector3.Lerp(from, to, k) - t.TransformPoint(box.center);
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

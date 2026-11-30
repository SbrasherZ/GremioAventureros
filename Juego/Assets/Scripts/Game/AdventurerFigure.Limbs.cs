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
            if (solesKnown) kneeFromPivot[i] -= Vector3.Scale(knees[i].localPosition, legs[i].lossyScale); // learnt from the hip: now from the knee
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
            : !ShieldFront[i] ? pose * wrist[i]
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
    // A hand on a weapon closes by how thick the grip is (WeaponModel.GripOf): the finger joints lie on a circle round the grip's
    // axis, half a finger off its surface, so the fingers go round it and stop on it (GripCurl); the grip goes at that circle's
    // middle (FistHole).
    const float ThinGripRadius = 0.011f, ThickGripRadius = 0.032f;      // m: a wand's handle; a great hammer's haft (the thumb's two ends)
    static readonly float[] PhalanxLength = { 0.036f, 0.022f, 0.020f }; // m: a VRoid finger's three bones (the index at bind)
    const float MaxFistRadius = 0.06f;                                  // m: a wider circle of joints is an open hand, not a fist
    static readonly float[] MaxGripCurl = { 75f, 100f, 70f };           // degrees: no joint closes further, however thin the grip
    // The thumb on a grip: its base (in the palm) comes ThumbOut degrees out of the palm, and its two phalanges point, as
    // (along the fingers, across to the little finger, out of the palm). A thin handle: the first lies over it beside the
    // forefinger, the second bends back down round it (pointing out of the palm, before, both stood off the handle like a spike).
    // A thick one: the first up past the haft, the second over it.
    const float ThumbOut = 30f;
    const float ThickThumbOut = 55f; // the same round a thick handle (PalmPad): the web between thumb and forefinger opens over it
    const float FistGripRadius = 0.015f; // m: what a plain fist (a shield's straps) closes round, for its thumb
    static readonly Vector3[] ThinThumbAim = { new Vector3(1.10f, 0.40f, -0.05f), new Vector3(1.01f, -0.07f, -0.51f) };
    static readonly Vector3[] ThickThumbAim = { new Vector3(0.30f, 0.15f, 0.95f), new Vector3(0.70f, 0.30f, 0.60f) };
    static readonly Vector3[] StoutThumbAim = { new Vector3(0.71f, 0.10f, 0.70f), new Vector3(0.90f, 0.10f, -0.30f) }; // over a handle that lies out of the palm (a bow's)
    const float BookCoverRelief = 0.01f;   // m between the palm and a book's cover, for the emblem and studs on it
    static readonly float[] BookCurl = { 8f, 82f, 12f };                // a hook: the book stands on the last two phalanges
    static readonly float[] NoCurl = { 0f, 0f, 0f };                    // the thumb lies on the book's cover
    const float FingerHalf = 0.008f;                                    // m: half a finger's thickness
    const float WristMax = 35f;            // degrees the wrist turns the fist to lay its hole along the grip
    const float UprightElbowBend = 40f;    // degrees a straight-armed figure bends the elbow to hold a staff upright
    const float LowElbowBend = 15f;        // degrees it bends it with a blade carried low
    readonly Quaternion[] wrist = { Quaternion.identity, Quaternion.identity }; // the hand's turn from the straight arm's pose
    readonly float[] elbowBend = new float[2];                          // degrees, for figures without the elbow rig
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
    void CurlFist(int i, bool on, WeaponModel.Grip? grip = null)
    {
        float[] fingers = FistCurl, thumb = ThumbCurl;
        Vector3[] thumbAim = null; // round a handle or in a fist: where the thumb's phalanges point, instead of the plain curl
        bool book = grip is WeaponModel.Grip g && g.Kind == WeaponModel.GripKind.Book;
        bool stout = grip is WeaponModel.Grip s && s.Stout;
        if (grip.HasValue) fingers = book ? BookCurl : GripCurl(grip.Value.Radius, stout);
        heldRadius[i] = on && stout ? grip.Value.Radius : 0f;
        if (book) thumb = NoCurl;
        else
        {
            float thick = Mathf.InverseLerp(ThinGripRadius, ThickGripRadius, grip?.Radius ?? FistGripRadius);
            thumbAim = stout ? StoutThumbAim : new[] { Vector3.Lerp(ThinThumbAim[0], ThickThumbAim[0], thick), Vector3.Lerp(ThinThumbAim[1], ThickThumbAim[1], thick) };
        }
        if (human == null || human.SkinRenderer == null) return;
        var skin = human.SkinRenderer;
        var bones = skin.bones;
        var binds = skin.sharedMesh.bindposes;
        Vector3 palm = skin.transform.InverseTransformDirection(-human.transform.up);
        string side = i == 0 ? "Right" : "Left";
        // The thumb closes over the fingers: toward the palm and across it, from the index to the little finger.
        Vector3 across = BindAt(skin, side + "LittleProximal") - BindAt(skin, side + "IndexProximal");
        Vector3 thumbWay = across.sqrMagnitude > 1e-8f ? (palm + across.normalized).normalized : palm;
        Vector3 along = (BindAt(skin, side + "IndexIntermediate") - BindAt(skin, side + "IndexProximal")).normalized;
        if (across.sqrMagnitude < 1e-8f || along.sqrMagnitude < 0.5f) thumbAim = null;
        var knuckles = Vector3.zero; // the middle of the four, at bind
        for (int f = 1; f < FingerNames.Length; f++) knuckles += BindAt(skin, side + FingerNames[f] + "Proximal") * 0.25f;
        float toMetres = skin.transform.lossyScale.x;
        foreach (var finger in FingerNames)
        {
            var curl = finger == "Thumb" ? thumb : fingers;
            var toward = finger == "Thumb" ? thumbWay : palm;
            var joint = new Transform[3];
            var at = new Vector3[3];
            var rot = new Quaternion[3];
            bool bound = true;
            var turned = Quaternion.identity; // the thumb's turn so far, in the mesh's space
            for (int j = 0; j < 3; j++)
            {
                joint[j] = human.Bone(side + finger + FingerJoints[j]);
                int b = joint[j] != null ? System.Array.IndexOf(bones, joint[j]) : -1;
                if (b < 0 || b >= binds.Length) { bound = false; continue; }
                var toMesh = binds[b].inverse;
                at[j] = toMesh.MultiplyPoint3x4(Vector3.zero);
                rot[j] = toMesh.rotation;
            }
            if (stout && on && bound && finger != "Thumb")
                curl = StoutCurl(grip.Value.Radius, new Vector2(Vector3.Dot(at[0] - knuckles, along), Vector3.Dot(at[0] - knuckles, palm)) * toMetres,
                    (at[1] - at[0]).magnitude * toMetres, (at[2] - at[1]).magnitude * toMetres);
            for (int j = 0; j < 3; j++)
            {
                var bone = joint[j];
                if (bone == null) continue;
                if (!fingerRest.TryGetValue(bone, out var rest)) fingerRest[bone] = rest = bone.localRotation;
                bone.localRotation = rest;
                if (!on || !bound) continue;
                var dir = (j < 2 ? at[j + 1] - at[j] : at[j] - at[j - 1]).normalized;
                var bent = Quaternion.FromToRotation(dir, Vector3.RotateTowards(dir, toward, curl[j] * Mathf.Deg2Rad, 0f));
                if (finger == "Thumb" && thumbAim != null)
                {
                    var aim = j == 0 ? Vector3.RotateTowards(dir, palm, (stout ? ThickThumbOut : ThumbOut) * Mathf.Deg2Rad, 0f)
                        : (along * thumbAim[j - 1].x + across.normalized * thumbAim[j - 1].y + palm * thumbAim[j - 1].z).normalized;
                    var whole = Quaternion.FromToRotation(dir, aim);
                    bent = Quaternion.Inverse(turned) * whole; // each joint adds to its parent's turn
                    turned = whole;
                }
                bone.localRotation = rest * (Quaternion.Inverse(rot[j]) * bent * rot[j]);
            }
        }
    }

    // A stout handle (a bow's) and the palm: the palm's flesh lies PalmPad out from the knuckles' line, more than a finger's
    // half, so with the handle at the middle of the fingers' circle the palm lay 13 mm inside the wood (measured on the bow,
    // FirstPersonBodyGalleryTests). The handle goes against the palm, PalmPad out from the knuckles, and the fingers go round
    // it from there, each by its own length and knuckle (StoutCurl); the thumb comes over it from the wrist's side (StoutThumbAim).
    // Only for a grip marked Stout (the bow): every other weapon's fist stays as it was fitted and approved.
    const float PalmPad = 0.025f;                 // m
    // m from the end of each finger bone to the pad under it: the bones run along the back of the finger, which thins to its tip
    // (measured on the bow: with FingerHalf for all three the pads lay 12 mm in the wood, with 19, 13 and 9 mm still 7 mm; with 19 for all three the tips stood off it).
    static readonly float[] StoutFingerPad = { 0.019f, 0.019f, 0.015f };
    readonly float[] heldRadius = new float[2];   // the stout handle each fist is closed on (0: none)

    // One finger round a stout handle, in the plane across the handle (x along the open fingers, y out of the palm; m):
    // its knuckle from the middle of the four, its first two bones' lengths. Each bone goes along the tangent to the circle
    // its pad (StoutFingerPad) off the wood while it ends short of it, and with its end on that circle once it reaches (a short little
    // finger with the others' curl went 11 mm into the wood).
    static float[] StoutCurl(float radius, Vector2 knuckle, float first, float second)
    {
        var centre = new Vector2(0f, PalmPad + radius);
        float heading = 0f;
        float[] length = { first, second, second * PhalanxLength[2] / PhalanxLength[1] };
        var curl = new float[3];
        var at = knuckle;
        for (int j = 0; j < 3; j++)
        {
            var to = centre - at;
            float d = Mathf.Max(to.magnitude, 1e-4f), l = length[j], round = radius + StoutFingerPad[j];
            float tangent = d > round ? Mathf.Sqrt(d * d - round * round) : 0f;
            float aside = l <= tangent ? Mathf.Asin(round / d) : Mathf.Acos(Mathf.Clamp((d * d + l * l - round * round) / (2f * d * l), -1f, 1f));
            float turn = Mathf.Repeat(Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg - heading, 360f) - aside * Mathf.Rad2Deg;
            curl[j] = Mathf.Clamp(turn, 0f, MaxGripCurl[j]);
            heading += curl[j];
            at += new Vector2(Mathf.Cos(heading * Mathf.Deg2Rad), Mathf.Sin(heading * Mathf.Deg2Rad)) * l;
        }
        return curl;
    }

    // Fingers round a grip of that radius: each bone a chord of the circle FingerHalf off its surface, the knuckle on the circle
    // (a stout handle, WeaponModel.Grip.Stout: StoutCurl).
    static float[] GripCurl(float radius, bool stout = false)
    {
        if (stout) return StoutCurl(radius, Vector2.zero, PhalanxLength[0], PhalanxLength[1]); // CurlFist then fits each finger
        float Half(int j) => Mathf.Asin(Mathf.Clamp01(PhalanxLength[j] / (2f * (radius + FingerHalf)))) * Mathf.Rad2Deg;
        return new[] { Mathf.Min(MaxGripCurl[0], Half(0)), Mathf.Min(MaxGripCurl[1], Half(0) + Half(1)), Mathf.Min(MaxGripCurl[2], Half(1) + Half(2)) };
    }

    // The hand's turn in body space that lays the fist's hole (the knuckle line: the hand's z, the thumb's side forward) along the
    // grip of a weapon turned want in body space, as far as the wrist gives; a figure without the elbow rig also bends its elbow.
    // Kept as wrist and elbowBend for the poses (SolveArm, SyncBones).
    Quaternion GripTurn(int hand, Carry carry, Quaternion want)
    {
        var rest = ArmRest(hand);
        if (carry == Carry.Book) return rest; // its bottom edge already runs along the knuckles
        elbowBend[hand] = Rigged ? 0f : carry == Carry.Upright ? UprightElbowBend : carry == Carry.Low && !combatCarry ? LowElbowBend : 0f;
        var bent = rest * Quaternion.Euler(-elbowBend[hand], 0, 0);
        Vector3 axis = want * Vector3.up, hole = bent * Vector3.forward;
        if (Vector3.Dot(hole, axis) < 0) hole = -hole; // the blade out of the little finger's side
        var turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(hole, axis), WristMax) * bent;
        wrist[hand] = Quaternion.Inverse(rest) * turn;
        return turn;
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
    // from 1: without the knuckles, the floor of a hook (a book).
    Vector3 FistHole(int i, int from = 0)
    {
        string side = i == 0 ? "Right" : "Left";
        var hb = handBones[i];
        var at = new Vector3[FingerJoints.Length]; // each joint, the mean of the four fingers
        int n = 0;
        for (int j = 0; j < FingerJoints.Length; j++)
            for (int f = 1; f < FingerNames.Length; f++)
            {
                var b = human.Bone(side + FingerNames[f] + FingerJoints[j]);
                if (b != null) { at[j] += b.position * 0.25f; n++; }
            }
        if (hb == null || n < 12) return new Vector3(0, -0.01f, 0.012f);
        // A fist: the middle of the circle through the three joints, where the fingers leave room for the grip (GripCurl).
        var hole = from > 0 ? (at[1] + at[2]) * 0.5f : Circumcentre(at[0], at[1], at[2]);
        // A stout handle lies against the palm: out of it from the knuckles' line, the side the fingers close to.
        if (from == 0 && heldRadius[i] > 0f)
        {
            var outOfPalm = Vector3.Cross(at[0] - hb.position, human.Bone(side + "LittleProximal").position - human.Bone(side + "IndexProximal").position).normalized;
            if (Vector3.Dot(at[1] - at[0], outOfPalm) < 0) outOfPalm = -outOfPalm;
            hole = at[0] + outOfPalm * (PalmPad + heldRadius[i]);
        }
        var rel = Quaternion.Inverse(hb.rotation) * (hole - hb.position);
        return (restRel[side + "Hand"] * rel - Vector3.down * PalmOffset) / scale;
    }

    static Vector3 Circumcentre(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 u = a - c, v = b - c, w = Vector3.Cross(u, v);
        var mean = (a + b + c) / 3f;
        if (w.sqrMagnitude < 1e-12f) return mean; // straight fingers: no circle
        var from = Vector3.Cross(u.sqrMagnitude * v - v.sqrMagnitude * u, w) / (2f * w.sqrMagnitude);
        return from.magnitude > MaxFistRadius ? mean : c + from; // an open hand: its joints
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
    float walkDrop; // m of body.localPosition that is the procedural step's bob: a clip brings its own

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
        walkDrop = (drop - KneeRestBend * legLength) * scale;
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

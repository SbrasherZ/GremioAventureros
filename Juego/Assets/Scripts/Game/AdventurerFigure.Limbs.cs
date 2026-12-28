using System.Collections.Generic;
using AdventurersGuild.Core;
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
    public float ShieldFrontSeconds;                      // > 0: it comes up in about this long, eased (a stance); 0: at the arm's own snap (a block)
    readonly float[] shieldFrontSpeed = new float[2];
    readonly Vector3[] shieldWay = new Vector3[2], shieldWaySpeed = new Vector3[2]; // body space: what the fist gives for the board to clear the body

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
        shieldFrontSmooth[i] = ShieldFrontSeconds > 0f && dt > 0f
            ? Mathf.SmoothDamp(shieldFrontSmooth[i], ShieldFront[i] ? 1 : 0, ref shieldFrontSpeed[i], ShieldFrontSeconds, Mathf.Infinity, dt)
            : Mathf.Lerp(shieldFrontSmooth[i], ShieldFront[i] ? 1 : 0, k);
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
    const float ShieldBackFace = 0.016f;  // m from the board's middle plane to its back (the boards' 0.011 and the planks' relief)
    const float ShieldGap = 0.004f;       // m between the board's back and the nearest hand or forearm skin under it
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
    // Bone names made once, not per frame: [hand (0 right, 1 left), finger, joint] and each hand's own.
    static readonly string[,,] FingerBones = FingerBoneNames();
    static readonly string[] HandBoneNames = { "RightHand", "LeftHand" };
    static string[,,] FingerBoneNames()
    {
        var names = new string[2, FingerNames.Length, FingerJoints.Length];
        for (int h = 0; h < 2; h++)
            for (int f = 0; f < FingerNames.Length; f++)
                for (int j = 0; j < FingerJoints.Length; j++)
                    names[h, f, j] = (h == 0 ? "Right" : "Left") + FingerNames[f] + FingerJoints[j];
        return names;
    }
    readonly Vector3[] fistJoints = new Vector3[FingerJoints.Length]; // FistHole's sums, kept between calls
    readonly Vector3[] legAnkles = new Vector3[2];                    // PlaceLegs' working arrays, kept between frames
    readonly float[] legPitch = new float[2];

    readonly Transform[] heldShield = new Transform[2];
    readonly (Vector3 carry, Vector3 guard, float bar, Vector3 hole)[] shieldGrip = new (Vector3, Vector3, float, Vector3)[2]; // where the hand straps are in the shield's own space (WeaponModel.ShieldHand), how far behind the board its bar is (m), and the fist's hole in hands[i]
    readonly bool[] armStrapped = new bool[2];            // the forearm goes through a strap: the guard lays it across the board (BraceShield)
    readonly Bounds[] shieldBox = new Bounds[2];          // the shield's extent in its own space (m)
    readonly (Transform bone, Vector3 local, bool hand)[][] shieldArm = new (Transform, Vector3, bool)[2][]; // the arm's skin, by bone
    readonly float[] shieldFrontSmooth = new float[2];
    readonly Vector2[][] shieldHv = new Vector2[2][]; // PlaceShield's scratch, per arm point: out along the face, up the forearm
    readonly bool[][] shieldUnder = new bool[2][];
    readonly Dictionary<Transform, Quaternion> fingerRest = new Dictionary<Transform, Quaternion>();

    // Closes (or opens) a VRoid hand into a fist: each finger joint turned toward the palm in the bind pose (VRoid's T pose has
    // the palms down), so no assumption about the bones' axes. slantDeg tilts the grip diagonally across the palm (handshake grip).
    public void SetFirstPersonGripSlant(int i, Weapon w, float slantDeg)
    {
        if (human == null || w == null || w.Bare || w.Family == WeaponFamily.Gauntlets) return;
        var g = WeaponModel.GripOf(w);
        if (!g.PalmFit) return;
        CurlFist(i, true, g, slantDeg);
    }

    void CurlFist(int i, bool on, WeaponModel.Grip? grip = null, float slantDeg = 0f)
    {
        bookLaid[i] = false; // the fingers are posed again here, from their rest (CradleBook's kept turns are stale)
        float[] fingers = FistCurl, thumb = ThumbCurl;
        Vector3[] thumbAim = null; // round a handle or in a fist: where the thumb's phalanges point, instead of the plain curl
        bool book = grip is WeaponModel.Grip g && g.Kind == WeaponModel.GripKind.Book;
        bool stout = grip is WeaponModel.Grip s && s.Stout;
        bool palmFit = grip is WeaponModel.Grip pf && pf.PalmFit;
        if (grip.HasValue) fingers = book ? BookCurl : GripCurl(grip.Value.Radius, stout || palmFit);
        heldRadius[i] = on && (stout || palmFit) ? grip.Value.Radius : 0f;
        heldPad[i] = on ? (stout ? PalmPad : palmFit ? HandlePalmPad : 0f) : 0f;
        if (book) thumb = NoCurl;
        else if (!palmFit)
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
        Vector3 acrossNorm = across.sqrMagnitude > 1e-8f ? across.normalized : Vector3.zero;
        Vector3 thumbWay = across.sqrMagnitude > 1e-8f ? (palm + acrossNorm).normalized : palm;
        Vector3 along = (BindAt(skin, side + "IndexIntermediate") - BindAt(skin, side + "IndexProximal")).normalized;
        bool validAxes = across.sqrMagnitude >= 1e-8f && along.sqrMagnitude >= 0.5f;
        if (!validAxes) thumbAim = null;
        var knuckles = Vector3.zero; // the middle of the fingers, at bind (four on a person, three on the goblin)
        int knuckleCount = 0;
        for (int f = 1; f < FingerNames.Length; f++)
            if (human.Bone(side + FingerNames[f] + "Proximal") != null) { knuckles += BindAt(skin, side + FingerNames[f] + "Proximal"); knuckleCount++; }
        if (knuckleCount > 0) knuckles /= knuckleCount;
        float toMetres = skin.transform.lossyScale.x;
        float slantRad = (palmFit ? slantDeg : 0f) * Mathf.Deg2Rad;
        foreach (var finger in FingerNames)
        {
            var curl = finger == "Thumb" ? thumb : fingers;
            var toward = finger == "Thumb" ? thumbWay : palm;
            var joint = new Transform[3];
            var at = new Vector3[3];
            var rot = new Quaternion[3];
            int count = 0; // joints bound, from the knuckle: three on a person, two on the goblin (HumanBody.Creature)
            var turned = Quaternion.identity; // the thumb's turn so far, in the mesh's space
            for (int j = 0; j < 3; j++)
            {
                joint[j] = human.Bone(side + finger + FingerJoints[j]);
                int b = joint[j] != null ? System.Array.IndexOf(bones, joint[j]) : -1;
                if (b < 0 || b >= binds.Length || count < j) continue;
                var toMesh = binds[b].inverse;
                at[j] = toMesh.MultiplyPoint3x4(Vector3.zero);
                rot[j] = toMesh.rotation;
                count++;
            }
            bool bound = count >= 2;
            if ((stout || palmFit) && on && bound && finger != "Thumb")
            {
                float u = validAxes ? Vector3.Dot(at[0] - knuckles, acrossNorm) * toMetres : 0f;
                float centreAlong = palmFit ? -u * Mathf.Tan(slantRad) : 0f;
                float effRadius = palmFit ? grip.Value.Radius / Mathf.Max(0.85f, Mathf.Cos(slantRad)) : grip.Value.Radius;
                curl = StoutCurl(effRadius, new Vector2(Vector3.Dot(at[0] - knuckles, along), Vector3.Dot(at[0] - knuckles, palm)) * toMetres,
                    (at[1] - at[0]).magnitude * toMetres, count > 2 ? (at[2] - at[1]).magnitude * toMetres : (at[1] - at[0]).magnitude * toMetres * PhalanxLength[1] / PhalanxLength[0],
                    stout ? PalmPad : HandlePalmPad, stout ? StoutFingerPad : HandleFingerPad, centreAlong);
            }
            // A two-bone finger: its last bone spans two phalanges, a chord over both arcs, so it turns by the second joint's curl
            // and half the third's (each curl is half the arc before and after the joint, GripCurl).
            if (count == 2 && finger != "Thumb") curl = new[] { curl[0], curl[1] + curl[2] * 0.5f, 0f };

            Vector3[] handleThumbDirs = null;
            if (finger == "Thumb" && palmFit && on && bound && validAxes)
            {
                // Step the three thumb phalanges as chords around the outer circle R_c = grip.Radius + HandleThumbPad
                // so the thumb forms a rounded arc hugging the handle and locking over the index finger without cutting into the wood.
                Vector3 hUp = (-acrossNorm * Mathf.Cos(slantRad) + along * Mathf.Sin(slantRad)).normalized;
                Vector3 hOrigin = knuckles + palm * ((HandlePalmPad + grip.Value.Radius) / toMetres);
                Vector3 hFwd = Vector3.ProjectOnPlane(along, hUp).normalized;
                Vector3 hOut = Vector3.ProjectOnPlane(palm, hUp).normalized;
                float rCircle = (grip.Value.Radius + HandleThumbPad) / toMetres;
                float l0 = (at[1] - at[0]).magnitude;
                float l1 = count > 2 ? (at[2] - at[1]).magnitude : l0 * 0.85f;
                float l2 = l1 * 0.82f;

                Vector3 bindDir0 = (at[1] - at[0]).normalized;
                float indexUp = Vector3.Dot(BindAt(skin, side + "IndexProximal") - knuckles, hUp);
                float phi1Target = -18f * Mathf.Deg2Rad;
                Vector3 want1 = hOrigin + hUp * (indexUp * 0.82f) + (Mathf.Sin(phi1Target) * hFwd + Mathf.Cos(phi1Target) * hOut) * (rCircle + 0.002f / toMetres);
                Vector3 dir0 = Vector3.RotateTowards(bindDir0, (want1 - at[0]).normalized, HandleThumbRootMax * Mathf.Deg2Rad, 0f).normalized;
                Vector3 p1 = at[0] + dir0 * l0;
                Vector3 p1Rad = Vector3.ProjectOnPlane(p1 - hOrigin, hUp);
                if (p1Rad.magnitude < rCircle)
                {
                    p1 = hOrigin + Vector3.Project(p1 - hOrigin, hUp) + (p1Rad.sqrMagnitude > 1e-10f ? p1Rad.normalized : hOut) * rCircle;
                    dir0 = (p1 - at[0]).normalized;
                    p1 = at[0] + dir0 * l0;
                }

                float phi1 = Mathf.Atan2(Vector3.Dot(p1 - hOrigin, hFwd), Vector3.Dot(p1 - hOrigin, hOut));
                float dPhi1 = 1.95f * Mathf.Asin(Mathf.Clamp(l1 / (2f * rCircle), 0.1f, 0.85f));
                float phi2Target = phi1 + dPhi1;
                Vector3 want2 = hOrigin + hUp * (indexUp * 0.72f) + (Mathf.Sin(phi2Target) * hFwd + Mathf.Cos(phi2Target) * hOut) * (rCircle - 0.002f / toMetres);
                Vector3 dir1 = (want2 - p1).normalized;
                Vector3 p2 = p1 + dir1 * l1;

                float phi2 = Mathf.Atan2(Vector3.Dot(p2 - hOrigin, hFwd), Vector3.Dot(p2 - hOrigin, hOut));
                float dPhi2 = 2.20f * Mathf.Asin(Mathf.Clamp(l2 / (2f * rCircle), 0.1f, 0.85f));
                float phi3Target = phi2 + dPhi2;
                Vector3 want3 = hOrigin + hUp * (indexUp * 0.48f) + (Mathf.Sin(phi3Target) * hFwd + Mathf.Cos(phi3Target) * hOut) * (rCircle - 0.005f / toMetres);
                Vector3 dir2 = (want3 - p2).normalized;
                handleThumbDirs = new[] { dir0, dir1, dir2 };
            }

            for (int j = 0; j < 3; j++)
            {
                var bone = joint[j];
                if (bone == null) continue;
                if (!fingerRest.TryGetValue(bone, out var rest)) fingerRest[bone] = rest = bone.localRotation;
                bone.localRotation = rest;
                if (!on || !bound || j >= count) continue;
                var dir = (j < count - 1 ? at[j + 1] - at[j] : at[j] - at[j - 1]).normalized;
                var bent = Quaternion.FromToRotation(dir, Vector3.RotateTowards(dir, toward, curl[j] * Mathf.Deg2Rad, 0f));
                if (finger == "Thumb" && handleThumbDirs != null)
                {
                    var whole = Quaternion.FromToRotation(dir, handleThumbDirs[j]);
                    bent = Quaternion.Inverse(turned) * whole;
                    turned = whole;
                }
                else if (finger == "Thumb" && thumbAim != null)
                {
                    var aim = j == 0 ? Vector3.RotateTowards(dir, palm, (stout ? ThickThumbOut : ThumbOut) * Mathf.Deg2Rad, 0f)
                        : (along * thumbAim[j - 1].x + acrossNorm * thumbAim[j - 1].y + palm * thumbAim[j - 1].z).normalized;
                    var whole = Quaternion.FromToRotation(dir, aim);
                    bent = Quaternion.Inverse(turned) * whole; // each joint adds to its parent's turn
                    turned = whole;
                }
                bone.localRotation = rest * (Quaternion.Inverse(rot[j]) * bent * rot[j]);
            }
        }
    }

    // A stout handle (a bow's) or a cylindrical weapon handle (PalmFit) rests against the palm flesh rather than sinking into
    // the circumcircle of the finger bones, and each finger wraps tangent to the handle surface by its own length and knuckle.
    const float PalmPad = 0.025f;                 // m: bow riser offset from the knuckles' line
    const float HandlePalmPad = 0.027f;           // m: melee/staff cylindrical handle offset from the knuckles' line
    const float HandleThumbPad = 0.015f;          // m: thumb bone circle offset outside the handle surface
    const float HandleThumbRootMax = 54f;         // degrees: thumb metacarpal turn limit so the thenar skin stays smooth
    // m from the end of each finger bone to the pad under it: the bones run along the back of the finger, which thins to its tip.
    static readonly float[] StoutFingerPad = { 0.019f, 0.019f, 0.015f };
    static readonly float[] HandleFingerPad = { 0.020f, 0.019f, 0.016f };
    readonly float[] heldRadius = new float[2];   // the palm-contact handle radius each fist is closed on (0: none)
    readonly float[] heldPad = new float[2];      // PalmPad or HandlePalmPad for the active grip

    // One finger round a handle against the palm, in the plane across the handle (x along the open fingers, y out of the palm; m):
    // its knuckle from the middle of the four, its first two bones' lengths.
    static float[] StoutCurl(float radius, Vector2 knuckle, float first, float second, float pad = PalmPad, float[] fingerPads = null, float centreAlong = 0f)
    {
        var pads = fingerPads ?? StoutFingerPad;
        var centre = new Vector2(centreAlong, pad + radius);
        float heading = 0f;
        float[] length = { first, second, second * PhalanxLength[2] / PhalanxLength[1] };
        var curl = new float[3];
        var at = knuckle;
        for (int j = 0; j < 3; j++)
        {
            var to = centre - at;
            float d = Mathf.Max(to.magnitude, 1e-4f), l = length[j], round = radius + pads[j];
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
        var hb = handBones[i];
        var at = fistJoints; // each joint, the mean of the fingers
        System.Array.Clear(at, 0, at.Length);
        int n = 0;
        for (int f = 1; f < FingerNames.Length; f++)
        {
            Transform knuckle = human.Bone(FingerBones[i, f, 0]), middle = human.Bone(FingerBones[i, f, 1]);
            if (knuckle == null || middle == null) continue;
            var last = human.Bone(FingerBones[i, f, 2]);
            // The goblin's fingers have two bones: the third point is the end of the second, along its own axis as the
            // first runs along its parent's (both bones of the chain share their axis convention).
            at[0] += knuckle.position;
            at[1] += middle.position;
            at[2] += last != null ? last.position
                : middle.position + middle.TransformDirection(middle.localPosition.normalized) * Vector3.Distance(knuckle.position, middle.position);
            n++;
        }
        if (hb == null || n < 2) return new Vector3(0, -0.01f, 0.012f);
        for (int j = 0; j < at.Length; j++) at[j] /= n;
        // A fist: the middle of the circle through the three joints, where the fingers leave room for the grip (GripCurl).
        var hole = from > 0 ? (at[1] + at[2]) * 0.5f : Circumcentre(at[0], at[1], at[2]);
        // A palm-fitted or stout handle lies against the palm: out of it from the knuckles' line, the side the fingers close to.
        if (from == 0 && heldRadius[i] > 0f)
        {
            var outOfPalm = Vector3.Cross(at[0] - hb.position, human.Bone(FingerBones[i, 4, 0]).position - human.Bone(FingerBones[i, 1, 0]).position).normalized;
            if (Vector3.Dot(at[1] - at[0], outOfPalm) < 0) outOfPalm = -outOfPalm;
            float pad = heldPad[i] > 0f ? heldPad[i] : PalmPad;
            hole = at[0] + outOfPalm * (pad + heldRadius[i]);
        }
        var rel = Quaternion.Inverse(hb.rotation) * (hole - hb.position);
        // In metres here; hands[i]'s units also carry the scale outside the figure (a goblin's size, GoblinBody), not only its own.
        return (restRel[HandBoneNames[i]] * rel - Vector3.down * PalmOffset) / hands[i].lossyScale.x;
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
    void StrapShield(int i, Transform shield, Weapon w, Bounds box)
    {
        CurlFist(i, true, WeaponModel.GripOf(w)); // round the bar of the strap
        heldShield[i] = shield;
        armStrapped[i] = WeaponModel.HasArmStrap(w);
        shieldGrip[i] = (WeaponModel.ShieldHand(w, true), Vector3.Scale(WeaponModel.ShieldHand(w, false), new Vector3(i == 1 ? 1 : -1, 1, 1)), WeaponModel.ShieldBar(w), FistHole(i));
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
                var p = tr.TransformPoint(v[k]); // with its scale: the goblin's skin is scaled 1.4 (it lay inside the board)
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
        var chest = GuardTurn(); // a take bowing the torso carries the guard with it
        var ahead = Vector3.ProjectOnPlane(chest * body.forward, chest * Vector3.up).normalized;
        float w = shieldFrontSmooth[i];
        if (armStrapped[i]) ahead = Vector3.ProjectOnPlane(ahead, along).normalized; // flat on the forearm across it
        var n = Vector3.Slerp(outward, ahead, w).normalized; // the board's face
        var up = Vector3.ProjectOnPlane(Vector3.Slerp(along, chest * Vector3.up, w), n).normalized;
        var grip = Vector3.Lerp(shieldGrip[i].carry, shieldGrip[i].guard, w); // the hand under the board's middle, or beside it
        float push = LayBoard(i, t, n, up, grip, true);
        var clear = FistClear(i);
        // In a stance the way out eases (the spheres and the board's edge meet or miss from one frame to the next: the arm jumped).
        bool eased = ShieldFrontSeconds > 0f && Time.deltaTime > 0f, needed = push > ShieldPushSlack || clear.sqrMagnitude > ShieldPushSlack * ShieldPushSlack;
        var way = Quaternion.Inverse(body.rotation) * (needed ? n * push + clear : Vector3.zero);
        shieldWay[i] = eased ? Vector3.SmoothDamp(shieldWay[i], way, ref shieldWaySpeed[i], ShieldWaySeconds) : way;
        var step = body.rotation * shieldWay[i];
        if (eased) step = EaseReach(i, step);
        if ((eased ? shieldWay[i].sqrMagnitude > 1e-6f : needed) && FistOut(i, step))
            LayBoard(i, t, n, up, grip, true); // the arm carries the board clear of the body
        if (clips != null && clips.Falling) LayShield(t, shieldBox[i], along, hands[i].position);
        FitStraps(i, t);
    }

    // A step of the fist that nears the arm's full length gives out little by little: at the end of its reach the elbow snapped straight.
    const float ReachKnee = 0.88f, ReachMost = 0.985f; // of the arm's length
    Vector3 EaseReach(int i, Vector3 step)
    {
        Vector3 root = upperArmBones[i].position, elbow = lowerArmBones[i].position, from = handBones[i].position - root, to = from + step;
        float arm = Vector3.Distance(root, elbow) + Vector3.Distance(elbow, handBones[i].position), far = to.magnitude, knee = ReachKnee * arm, room = (ReachMost - ReachKnee) * arm;
        if (far <= knee || far < 1e-4f) return step;
        return to / far * Mathf.Max(Mathf.Min(from.magnitude, far), knee + room * (1f - Mathf.Exp((knee - far) / room))) - from;
    }

    // The board of shield t on arm i, its face along n and its top along up, the place `grip` of it (its own space) at the fist.
    // Returns how far past the arm the body (head, trunk, thighs) made it push the board out: 0 when only the arm set it.
    float LayBoard(int i, Transform t, Vector3 n, Vector3 up, Vector3 grip, bool body = false)
    {
        var rot = Quaternion.LookRotation(-n, up); // the shield's front is its -z
        var anchor = hands[i].position;
        var right = rot * Vector3.right;
        var box = shieldBox[i];
        Vector2 off = (Vector2)(box.center - grip);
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
        // The body behind the board too: a take that bows the head over a raised guard, or drops into a lunge under it, pushes
        // the board out (the shield went through the whole face: the author, 2026-12-09).
        float armOnly = a, push = 0f;
        if (body)
            foreach (var (middle, r) in BodySpheres(i))
            {
                var rel = middle - anchor;
                if (Mathf.Abs(Vector3.Dot(rel, right) - off.x) > box.extents.x + r || Mathf.Abs(Vector3.Dot(rel, up) - off.y) > box.extents.y + r) continue;
                float need = Vector3.Dot(middle - fist, n) + r - b * Vector3.Dot(middle - fist, up);
                if (need > a) { push = Mathf.Max(push, need - armOnly); a = need; }
            }
        // No nearer than leaves the bar of the strap in the fist's hole.
        a = Mathf.Max(a, Vector3.Dot(hands[i].TransformPoint(shieldGrip[i].hole) - fist, n) + shieldGrip[i].bar - ShieldBackFace - ShieldGap);
        var lean = Quaternion.FromToRotation(up, (up + b * n).normalized); // the board's top leans out by atan(b)
        var nl = lean * n;
        rot = lean * rot;
        float rise = Vector3.Dot(anchor - fist, up);
        var back = fist + up * rise + n * (a + b * rise); // on the board's back line, level with the board's middle
        t.SetPositionAndRotation(back + nl * (ShieldBackFace + ShieldGap) - rot * grip, rot);
        return push;
    }

    const float ShieldWaySeconds = 0.5f; // about how long the fist takes to give way in a stance
    const float ShieldPushSlack = 0.005f; // m of push the fist does not follow (the strap's play)
    const float FistRadius = 0.15f;       // of the upper arm's length: the fist and the straps round it

    // How far the shield's fist must move to come out of the body (not the head: a guard under the chin is fine). A deep lunge
    // bowed the guard down until the fist, and the straps on it, sank into the front thigh (the knight's back cut, 2026-12-09).
    Vector3 FistClear(int i)
    {
        if (!handBones[i] || !upperArmBones[i] || !lowerArmBones[i]) return Vector3.zero;
        float fist = FistRadius * Vector3.Distance(upperArmBones[i].position, lowerArmBones[i].position);
        return OutOfBody(i, handBones[i].position, fist, Vector3.zero);
    }

    // The fist and, below it, the handle down to the butt (a dagger's pommel, a club's grip): a fist close before the chest
    // left them in it (the goblins' cuts and slams, 2026-12-09). Not a spear's long butt (AimSpear and TakeShaft keep it).
    const int ButtSamples = 3;
    const float ButtRadius = 0.12f; // of the upper arm's length: the handle and the pommel round its line
    // And the forearm, with what it wears (a brawler's gauntlet runs up it): a hook folded back across the chest put it in.
    Vector3 WeaponClear(int i)
    {
        var step = FistClear(i);
        if (shaft[i] || !upperArmBones[i] || !lowerArmBones[i] || !handBones[i]) return step;
        float limb = Vector3.Distance(upperArmBones[i].position, lowerArmBones[i].position);
        for (int k = 1; k < ButtSamples; k++)
            step = OutOfBody(i, Vector3.Lerp(handBones[i].position, lowerArmBones[i].position, k / (float)ButtSamples), ButtRadius * limb, step);
        var w = combatHeld[i];
        if (!w) return step;
        Vector3 grip = w.TransformPoint(heldGrip[i].grip), butt = w.TransformPoint(heldGrip[i].butt);
        for (int k = 1; k <= ButtSamples; k++) step = OutOfBody(i, Vector3.Lerp(grip, butt, k / (float)ButtSamples), ButtRadius * limb, step);
        return step;
    }

    // Adds to step what takes a point of radius `margin` (moved by step already) out of the body's spheres, the head left out.
    Vector3 OutOfBody(int i, Vector3 point, float margin, Vector3 step)
    {
        var spheres = BodySpheres(i);
        for (int k = 1; k < spheres.Count; k++)
        {
            var (middle, r) = spheres[k];
            var d = point + step - middle;
            float gap = d.magnitude;
            if (gap < r + margin && gap > 1e-5f) step += d / gap * (r + margin - gap);
        }
        return step;
    }

    // The fist moved by a step, the arm bent to it (out of reach, as far as it goes); false when it cannot be moved.
    bool FistOut(int i, Vector3 step)
    {
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        if (!upper || !lower || !hand) return false;
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
        var handTurn = hand.rotation;
        var (elbow, end) = TwoBoneIk.Solve(upper.position, hand.position + step, lower.position - (upper.position + hand.position) * 0.5f, a, b);
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation;
        hand.rotation = handTurn; // the fist keeps its turn, so the board's face does not swing
        hands[i].rotation = hand.rotation * Quaternion.Inverse(restRel[HandBoneNames[i]]);
        hands[i].position = hand.position + hands[i].rotation * Vector3.down * PalmOffset;
        return true;
    }

    // The shield the first-person rig holds, on the real arm (FirstPersonBody): flat on the forearm that goes through its strap,
    // or facing where the rig keyed it (a fist on a bar), and its straps fitted.
    public void HoldBoard(int i, Transform t, Vector3 facing)
    {
        if (!t || shieldArm[i] == null || lowerArmBones[i] == null || handBones[i] == null) return;
        var n = facing;
        if (armStrapped[i])
        {
            var along = (lowerArmBones[i].position - handBones[i].position).normalized;
            n = Vector3.Cross(along, hands[i].rotation * Vector3.forward);
            if (Vector3.Dot(n, facing) < 0) n = -n;
        }
        n.Normalize();
        LayBoard(i, t, n, Vector3.ProjectOnPlane(Vector3.up, n).normalized, shieldGrip[i].guard);
        FitStraps(i, t);
    }

    // The straps of a shield on arm i where that arm is: the bar through the fist's hole, the loop round the forearm over its
    // skin and its bracer.
    void FitStraps(int i, Transform shield)
    {
        if (!shield || shieldArm[i] == null || lowerArmBones[i] == null || handBones[i] == null) return;
        if (strapsOf[i].shield != shield) strapsOf[i] = (shield, shield.GetComponentInChildren<ShieldStraps>());
        var straps = strapsOf[i].straps;
        if (!straps) return;
        straps.Fit(FistWorld(i), hands[i].rotation * Vector3.forward, handBones[i].position, lowerArmBones[i].position, out var loop, out var along);
        float top = straps.Depth(loop) + ForearmHalf; // how far behind the board the arm under the loop comes (a bare one has few vertices)
        foreach (var p in shieldArm[i])
        {
            if (p.hand) continue;
            var at = p.bone.TransformPoint(p.local);
            if (Mathf.Abs(Vector3.Dot(at - loop, along)) < StrapWidth) top = Mathf.Max(top, straps.Depth(at));
        }
        straps.FitLoop(top + StrapSlack);
    }

    readonly (Transform shield, ShieldStraps straps)[] strapsOf = new (Transform, ShieldStraps)[2];
    const float ForearmHalf = 0.034f; // m: a bare forearm, half through
    const float StrapWidth = 0.02f;  // m along the forearm to each side of the loop's middle where the arm is looked at
    const float StrapSlack = 0.006f; // m the loop stands over the arm

    // The guard of an arm that goes through a strap: the fist before the chest and the forearm across it, the elbow out, so
    // that the board lies on the forearm. Shares of the arm's length from the shoulder: toward the other arm, up, forward.
    // As a strapped shield is held: the fist close before the chest, past its middle, the elbow bent near square, so the
    // forearm runs level across the chest and the board faces straight ahead, its top about the shoulder. The fist far
    // forward (0.62) left the forearm, and the board on it, slanting out to the side (the author, 2026-12-08).
    static readonly Vector3 BraceFist = new Vector3(0.42f, -0.3f, 0.4f), BraceElbow = new Vector3(1f, -0.25f, 0f);

    // The body the shield must stay off, as spheres in lengths of the upper arm (they scale with the figure): the head over
    // its joint, the chest, the belly and hips, and each thigh down to the knee.
    const float HeadRadius = 0.42f, HeadMiddleUp = 0.35f, TrunkRadius = 0.42f, HipsRadius = 0.48f, ThighRadius = 0.3f;
    const int ThighSpheres = 6; // steps from hip joint to knee
    readonly List<(Vector3, float)> bodySpheres = new List<(Vector3, float)>();
    List<(Vector3 middle, float r)> BodySpheres(int i)
    {
        bodySpheres.Clear();
        if (!headBone || !spineBone || !hipsBone || !upperArmBones[i] || !lowerArmBones[i]) return bodySpheres;
        float limb = Vector3.Distance(upperArmBones[i].position, lowerArmBones[i].position);
        var neck = upperArmBones[0] && upperArmBones[1] ? (upperArmBones[0].position + upperArmBones[1].position) * 0.5f : headBone.position;
        bodySpheres.Add((headBone.position + ChestTurn() * Vector3.up * (HeadMiddleUp * limb), HeadRadius * limb));
        // Close enough that the chain is nearly a capsule: three spheres down a thigh, the hip joint left out, let a knight's
        // low shield into the top of the thigh and between the spheres through a lunge (2026-12-09).
        for (int k = 0; k <= 4; k++) bodySpheres.Add((Vector3.Lerp(spineBone.position, neck, k / 5f), TrunkRadius * limb));
        bodySpheres.Add((hipsBone.position, HipsRadius * limb));
        for (int leg = 0; leg < 2; leg++)
            if (upperLegBones[leg] && lowerLegBones[leg])
                for (int k = 0; k <= ThighSpheres; k++) bodySpheres.Add((Vector3.Lerp(upperLegBones[leg].position, lowerLegBones[leg].position, k / (float)ThighSpheres), ThighRadius * limb));
        return bodySpheres;
    }

    // The chest's frame (shoulders across, spine to head up), and how far a take has turned it from where it stood at rest:
    // identity standing straight.
    Quaternion chestRest = Quaternion.identity; // RawChest in the model's space, at rest (Build)
    Quaternion RawChest()
    {
        var up = headBone.position - spineBone.position;
        var ahead = Vector3.Cross(upperArmBones[0].position - upperArmBones[1].position, up); // right shoulder minus left
        return ahead.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(ahead, up) : model.rotation;
    }
    Quaternion ChestTurn() => headBone && spineBone && upperArmBones[0] && upperArmBones[1]
        ? RawChest() * Quaternion.Inverse(model.rotation * chestRest) : Quaternion.identity;

    // The chest's turn as a shield guard follows it: all its twist, but bowed no further than GuardMaxBow. Bowed with a deep
    // lunge (the knight's back cut), the board faced the floor and lay on the front thigh (2026-12-09).
    const float GuardMaxBow = 30f; // degrees below level
    Quaternion GuardTurn()
    {
        var turn = ChestTurn();
        var ahead = turn * body.forward;
        var level = Vector3.ProjectOnPlane(ahead, Vector3.up);
        if (level.sqrMagnitude < 1e-6f) return turn;
        float bow = Vector3.Angle(level, ahead);
        if (ahead.y >= 0f || bow <= GuardMaxBow) return turn;
        var kept = Vector3.RotateTowards(level.normalized, ahead, GuardMaxBow * Mathf.Deg2Rad, 0f);
        return Quaternion.FromToRotation(ahead, kept) * turn;
    }

    void BraceShield(int i)
    {
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        float w = shieldFrontSmooth[i];
        if (!armStrapped[i] || heldShield[i] == null || w < 0.01f || !upper || !lower || !hand || TryReachTurn(i, out _) || (clips != null && clips.Falling)) return;
        var facing = GuardTurn() * body.rotation; // the guard bows with the torso
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position), outward = i == 0 ? 1 : -1;
        var at = Vector3.Lerp(hand.position, upper.position + facing * new Vector3(-outward * BraceFist.x, BraceFist.y, BraceFist.z) * (a + b), w);
        var (elbow, end) = TwoBoneIk.Solve(upper.position, at, facing * new Vector3(outward * BraceElbow.x, BraceElbow.y, BraceElbow.z), a, b);
        upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation, w);
        lower.rotation = Quaternion.Slerp(lower.rotation, Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation, w);
        // The fist straight on the forearm, its hole upright.
        var down = (hand.position - lower.position).normalized;
        hand.rotation = Quaternion.Slerp(hand.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing * Vector3.up, down), -down) * restRel[HandBoneNames[i]], w);
        hands[i].rotation = hand.rotation * Quaternion.Inverse(restRel[HandBoneNames[i]]);
        hands[i].position = hand.position + hands[i].rotation * Vector3.down * PalmOffset;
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
        var ankles = legAnkles;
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
        var pitch = legPitch;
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

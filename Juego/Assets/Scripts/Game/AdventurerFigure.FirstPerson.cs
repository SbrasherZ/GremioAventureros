using UnityEngine;

// What the Boss's own first-person body (FirstPersonBody) needs from a figure: its skeleton, hands that reach for a point in the
// world, and the weapons in them kept out of sight (the first-person rig draws the weapon).
public partial class AdventurerFigure
{
    const float MinReachExtend = 0.35f;

    // Hands that go to a world point (the first-person rig's fists) instead of a pose: a null point leaves the arm as it was.
    // The hand's own turn is the world rotation; the elbow bends where the two-bone IK puts it (SolveArm).
    readonly Vector3?[] reachAt = new Vector3?[2];
    readonly Quaternion[] reachTurn = new Quaternion[2];

    public HumanBody Human => human;
    public bool IsRigged => Rigged;
    public bool Reaching => reachAt[0].HasValue || reachAt[1].HasValue;
    public Quaternion BoneRest(string boneName) => restRel.TryGetValue(boneName, out var q) ? q : Quaternion.identity;
    public Transform Root => transform;
    public const float FeetBelowRoot = RootHeight; // the figure's feet hang this far below its root

    // Rigs the arms (elbows) once; the Boss's hands then take a world point each.
    public void RigArms()
    {
        if (!Rigged) Rig();
    }

    public void ReachFor(int hand, Vector3? worldPoint, Quaternion worldTurn)
    {
        reachAt[hand] = worldPoint;
        reachTurn[hand] = worldTurn;
    }

    // The arm that puts the hand on the point: a straight-arm rotation toward it (its roll is irrelevant to the IK), the reach set to the distance.
    Quaternion ReachPose(int i, Vector3 worldPoint)
    {
        var v = torso.InverseTransformPoint(worldPoint) - arms[i].localPosition;
        float dist = v.magnitude;
        ArmExtend[i] = Mathf.Clamp(dist / ArmReach, MinReachExtend, 1f);
        return Quaternion.FromToRotation(Vector3.down, dist > 1e-4f ? v / dist : Vector3.down);
    }

    // The hand's turn in torso space, for SolveArm, when the hand is reaching.
    bool TryReachTurn(int i, out Quaternion turn)
    {
        turn = Quaternion.identity;
        if (!reachAt[i].HasValue) return false;
        turn = Quaternion.Inverse(torso.rotation) * reachTurn[i];
        return true;
    }

    const float ElbowDownBias = 0.02f; // m: a straight arm bends its elbow down rather than anywhere
    const float ForearmTwistShare = 0.65f; // share of pronation/supination carried by radius/ulna twist along the forearm

    // Tick poses the arm on the figure's own proportions; the VRoid arm is shorter and its shoulder sits elsewhere, so the real
    // fist missed the point by centimetres. This puts the real arm bones on it: call after Tick and after the figure last moved.
    // Returns how far short of the point the wrist is left (0 within reach), in metres. weight under 1: part of the way from
    // where Tick left the arm (a hand coming into view).
    public float SnapReach(int i, float weight = 1f, Vector3? bend = null)
    {
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        if (reachAt[i] is not Vector3 at || !upper || !lower || !hand) return 0f;
        var turn = reachTurn[i];
        var wrist = at - turn * Vector3.down * PalmOffset;
        float upperLen = Vector3.Distance(upper.position, lower.position);
        float lowerLen = Vector3.Distance(lower.position, hand.position);
        var reachDir = (wrist - upper.position).normalized;
        var defaultBend = (i == 0 ? 1f : -1f) * model.right * 0.65f - model.forward * 0.75f - model.up * 0.25f;
        Vector3 pole;
        if (bend is Vector3 forcedBend)
        {
            pole = forcedBend;
        }
        else
        {
            // Keep the elbow naturally down, slightly outward and back (matching TakeShaft) so the forearm rises diagonally
            // from the lower corner instead of entering horizontally from the side edge of the screen.
            Vector3 outward = (i == 0 ? 1f : -1f) * model.right;
            pole = outward * 0.62f + Vector3.down * 0.72f - model.forward * 0.24f;
            if (Mathf.Abs(Vector3.Dot(pole.normalized, reachDir)) > 0.92f)
                pole = outward * 0.65f - model.forward * 0.75f - model.up * 0.25f;
        }
        var (elbow, end) = TwoBoneIk.Solve(upper.position, wrist, pole, upperLen, lowerLen);
        var fromUpper = (lower.position - upper.position).normalized;
        var toUpper = (elbow - upper.position).normalized;
        var upperSwing = Vector3.Dot(fromUpper, toUpper) < -0.98f
            ? Quaternion.AngleAxis(180f, model.right)
            : Quaternion.FromToRotation(fromUpper, toUpper);
        upper.rotation = Quaternion.Slerp(upper.rotation, upperSwing * upper.rotation, weight);
        lower.rotation = Quaternion.Slerp(lower.rotation, Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation, weight);

        // Share axial pronation/supination along the forearm bone so the wrist mesh doesn't pinch, while keeping hand.rotation
        // strictly coaxial with hands[i]/turn so the weapon handle always passes straight through the curled fingers' tunnel.
        Quaternion lowerToHandRest = Quaternion.Inverse(restRel[LowerArmOf[i]]) * restRel[HandBoneNames[i]];
        Quaternion targetHandWorld = turn * restRel[HandBoneNames[i]];
        Quaternion straightHandWorld = lower.rotation * lowerToHandRest;
        Vector3 forearmAxis = (end - elbow).normalized;
        if (forearmAxis.sqrMagnitude > 1e-6f)
        {
            Quaternion delta = targetHandWorld * Quaternion.Inverse(straightHandWorld);
            if (delta.w < 0f) delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);
            Vector3 proj = Vector3.Project(new Vector3(delta.x, delta.y, delta.z), forearmAxis);
            Quaternion twist = new Quaternion(proj.x, proj.y, proj.z, delta.w);
            float tMag = Mathf.Sqrt(twist.x * twist.x + twist.y * twist.y + twist.z * twist.z + twist.w * twist.w);
            if (tMag > 1e-5f)
            {
                twist = new Quaternion(twist.x / tMag, twist.y / tMag, twist.z / tMag, twist.w / tMag);
                Quaternion sharedTwist = Quaternion.Slerp(Quaternion.identity, twist, ForearmTwistShare);
                lower.rotation = Quaternion.Slerp(lower.rotation, sharedTwist * lower.rotation, weight);
            }
        }

        hand.rotation = Quaternion.Slerp(hand.rotation, targetHandWorld, weight);
        hands[i].rotation = Quaternion.Slerp(hands[i].rotation, turn, weight);
        hands[i].position = hand.position + turn * Vector3.down * PalmOffset;
        return Vector3.Distance(end, wrist);
    }

    // The real arm with its fist's hole at a world point and the fist straight on the forearm, its hole upright, as a shield is
    // held: after Tick, in place of SnapReach. forearm: which way it is wanted to run, elbow to fist (the elbow turns to it as
    // far as the reach lets it); none: wherever Tick left the elbow.
    public float SnapShieldArm(int i, Vector3 fist, Vector3? forearm, float weight = 1f)
    {
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        if (!upper || !lower || !hand) return 0f;
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
        var along = forearm ?? (fist - lower.position).normalized;
        var turn = Quaternion.identity;
        for (int pass = 0; pass < ShieldArmPasses; pass++) // the fist's turn follows the forearm, whose end the fist's turn moves
        {
            turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, along), -along);
            var wrist = fist - turn * (FistOffset(i) + Vector3.down * PalmOffset);
            var bend = forearm is Vector3 f ? wrist - f * b - upper.position : lower.position - upper.position + Vector3.down * ElbowDownBias;
            var (elbow, end) = TwoBoneIk.Solve(upper.position, wrist, bend, a, b);
            along = (end - elbow).normalized;
        }
        reachTurn[i] = turn;
        reachAt[i] = fist - turn * FistOffset(i);
        return SnapReach(i, weight, forearm is Vector3 want ? (Vector3?)(reachAt[i].Value - turn * Vector3.down * PalmOffset - want * b - upper.position) : null);
    }

    const int ShieldArmPasses = 4;
    // Estimates the real TwoBoneIk forearm direction (elbow -> wrist) at the current body position so FirstPersonBody can roll
    // the fist about a round handle into the true forearm-grip plane with zero sideways wrist kink.
    public Vector3 SolveForearmDirection(int i, Vector3 wristTarget)
    {
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        if (!upper || !lower || !hand) return Vector3.forward;
        float upperLen = Vector3.Distance(upper.position, lower.position);
        float lowerLen = Vector3.Distance(lower.position, hand.position);
        var reachDir = (wristTarget - upper.position).normalized;
        Vector3 outward = (i == 0 ? 1f : -1f) * model.right;
        Vector3 pole = outward * 0.62f + Vector3.down * 0.72f - model.forward * 0.24f;
        if (Mathf.Abs(Vector3.Dot(pole.normalized, reachDir)) > 0.92f)
            pole = outward * 0.65f - model.forward * 0.75f - model.up * 0.25f;
        var (elbow, end) = TwoBoneIk.Solve(upper.position, wristTarget, pole, upperLen, lowerLen);
        var dir = end - elbow;
        return dir.sqrMagnitude > 1e-6f ? dir.normalized : reachDir;
    }
    public bool ArmStrapped(int i) => armStrapped[i];

    // The middle of the closed fist (where the grip goes): in the world, and from the hand's own point in the hand's axes (metres).
    public Vector3 FistWorld(int i) => human != null ? hands[i].TransformPoint(FistHole(i)) : hands[i].position;
    public Vector3 FistOffset(int i) => human != null ? Vector3.Scale(FistHole(i), hands[i].lossyScale) : Vector3.zero;

    // The weapons the figure holds (they still curl the fist) shown or not.
    public void SetHeldVisible(bool visible)
    {
        foreach (var go in held)
            if (go) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
    }

    // ---------- Drawing a bow ----------
    // Figure units, from the middle of the shoulders: the bow's grip held out ahead, the drawing hand brought back to the jaw on
    // its own side, both on one line to the target, a little over the shoulders.
    public const float BowGripAhead = 0.54f, BowAnchorAhead = -0.05f, BowAimSide = 0.12f, BowAimRise = 0.05f;
    // Drawing, the archer turns side-on, the bow's shoulder to the target, the head kept on it: square to it, the string ran
    // through the chest (2026-12-09). Degrees the spine turns, and how fast the stance comes and goes (per second).
    public const float BowStanceYaw = 45f, BowStanceRate = 5f;
    float bowStance;
    // Loosed, the drawing hand flies on back past the jaw (figure units, over BowFollowSlide seconds), the fingers open, and
    // stays there BowFollowSeconds before its arm takes its own pose again: it had been flung out at the target (2026-12-09).
    public const float BowFollowBack = 0.12f, BowFollowSlide = 0.08f, BowFollowSeconds = 0.35f;
    float loosedAge = BowFollowSeconds;

    BowString bowString; // of the bow in a hand (Hold)
    int bowHand;
    bool drawingBow;

    /// The moving parts of the bow in the hand: null with no bow, or with the bow slung.
    public BowString BowString => bowString;
    public int BowDrawHand => 1 - bowHand;

    /// Call every frame before Tick. target: what the archer shoots at (null: the bow is lowered); the bow is held up at it,
    /// upright, and the free hand goes to the string and brings it back to the jaw as progress goes 0 to 1 (0 lets go).
    /// After Tick, SnapBow puts the real arms on it.
    public void DrawBow(Vector3? target, float progress, bool arrow)
    {
        if (!bowString || !bowString.isActiveAndEnabled) return;
        int other = 1 - bowHand;
        if (target is not Vector3 point)
        {
            if (aimingBow && Rigged) { ReachFor(bowHand, null, Quaternion.identity); ReachFor(other, null, Quaternion.identity); }
            if (drawingBow && human != null) CurlFist(other, false);
            aimingBow = drawingBow = false;
            loosedAge = BowFollowSeconds;
            bowString.Loose();
            return;
        }
        aimingBow = true;
        if (drawingBow != progress > 0 && human != null) CurlFist(other, progress > 0); // the fingers on the string
        bool wasDrawing = drawingBow;
        drawingBow = progress > 0;
        if (wasDrawing && !drawingBow) loosedAge = 0f;
        else if (!drawingBow) loosedAge += Time.deltaTime;
        if (Rigged)
        {
            var ahead = point - transform.position;
            ahead.y = 0;
            ahead = ahead.sqrMagnitude > 1e-4f ? ahead.normalized : transform.forward;
            var aside = Vector3.Cross(Vector3.up, ahead) * (other == 0 ? 1f : -1f); // to the drawing hand's side
            var middle = (arms[0].position + arms[1].position) * 0.5f + (Vector3.up * BowAimRise + aside * BowAimSide) * scale
                + Vector3.up * (clips != null ? walkDrop * clips.Weight : 0f); // as SyncBones: not shaken by the procedural step
            // The bow upright, its string (+x) toward the archer: the hand turned so the bow it holds stands so.
            var bow = bowString.transform;
            var upright = Quaternion.LookRotation(Vector3.Cross(-ahead, Vector3.up), Vector3.up);
            var gripTurn = upright * Quaternion.Inverse(Quaternion.Inverse(hands[bowHand].rotation) * bow.rotation);
            ReachFor(bowHand, middle + ahead * BowGripAhead * scale - gripTurn * FistOffset(bowHand), gripTurn);
            // The forearm in line with the arrow; the anchor by the jaw, level with where the arrow lies on the bow.
            var turn = Quaternion.LookRotation(Vector3.up, -ahead);
            var anchor = bowString.ArrowRestWorld - ahead * (BowGripAhead - BowAnchorAhead) * scale;
            if (drawingBow)
            {
                // To the string first, then back along the arrow.
                var at = Vector3.Lerp(bowString.RestNockWorld, anchor, Mathf.InverseLerp(BowString.NockReach, 1f, progress));
                ReachFor(other, at - turn * FistOffset(other), turn);
            }
            else if (loosedAge < BowFollowSeconds)
            {
                var back = anchor - ahead * (BowFollowBack * scale * Mathf.SmoothStep(0, 1, loosedAge / BowFollowSlide));
                ReachFor(other, back - turn * FistOffset(other), turn);
            }
            else ReachFor(other, null, Quaternion.identity);
        }
        if (drawingBow) bowString.Pull(() => FistWorld(other), progress, arrow);
        else bowString.Loose();
    }

    bool aimingBow;

    /// After Tick, while DrawBow has a target: the real arm bones on the points (as the Boss's own body does).
    public void SnapBow()
    {
        if (!aimingBow || !Rigged) return;
        SnapReach(bowHand);
        // The drawing elbow goes back in line with the arrow, a little over the shoulder: hanging, the string stopped before the chin.
        if (drawingBow) SnapReach(1 - bowHand, 1f, body.rotation * new Vector3(bowHand == 0 ? -0.75f : 0.75f, 0.25f, -0.85f));
    }

    // ---------- A grimoire cradled (first person) ----------
    // Held as a hymnal (FirstPersonRig.Cradle): the palm under the middle of the spine, the fore-edge up; the fingers close up the
    // cover on their side and the thumb lies up the other, a V round the spine. Opened, the halves fall to the sides onto them and
    // the hand only eases open under the spine. Solved each frame from where the book and the bones are: each finger joint, from
    // the straight finger, closes toward the palm until its bone comes within its pad (CradlePad) of the book, or as far as
    // it goes; the thumb lays its last phalanx up the outer cover on its side (ThumbUpCover from the spine), the first two
    // reaching that phalanx's joint by two-bone IK, bowed out from the cover; the pad (the side CurlFist closes the thumb to)
    // toward it. Third person keeps CurlFist's fingers. The model: y up the spine, x from the spine to the fore-edge, the
    // covers at z = +-HeadSize/2 (WeaponModel.Grimoire), each half hinged on x = z = 0 (WeaponModel.GrimoireLeaves).
    const float ThumbUpCover = 0.035f;  // m up the outer cover from the spine's edge to the thumb's tip
    const float ThumbRootTurn = 50f;     // degrees the thumb's root bone may turn from its rest toward the cover (at 35 its tip stopped 12 mm short)
    const float ThumbClearOfCorner = 0.3f; // of the book's smaller side: how far from its foot and head the thumb lies (the fittings take 0.2; at the foot one met the thumb's base)
    const float CradleStep = 2f;        // degrees a finger joint closes per test
    const float PalmSkin = 0.015f;      // m from the line of the hand's bones out to the skin of the palm
    // m from each finger bone to the pad under it, on a book (a stout handle's StoutFingerPad, 19 mm, held fingers lying flat
    // under the spine as touching already, and they never closed up the cover)
    static readonly float[] CradlePad = { 0.012f, 0.012f, 0.012f };
    readonly bool[] bookLaid = new bool[2];
    readonly Quaternion[][] bookKept = { new Quaternion[15], new Quaternion[15] };
    readonly Transform[] thumbJoint = new Transform[3];
    readonly Vector3[] thumbAlong = new Vector3[3], thumbHinge = new Vector3[3];
    readonly Transform[] cradleJoint = new Transform[3];
    readonly float[] cradleDepth = new float[2], cradleGap = new float[2];
    Transform cradleBook;
    float cradleHalf, cradleBack, cradleWidth, cradleBottom, cradleTop, cradleLeaf;

    /// m the deepest finger or thumb bone is inside the cradled book (0: none); for the tests.
    public float CradleDepth(int i) => cradleDepth[i];
    /// m the finger furthest from the book is off it, past its pad (a finger that touches nowhere floats); for the tests.
    public float CradleGap(int i) => cradleGap[i];

    // Which way the palm faces, in the world: VRoid's T pose has the palms down.
    public Vector3 PalmNormal(int i) => BindDown(handBones[i]) ?? -hands[i].right;

    // The way that faced down at bind (the palm's, in VRoid's T pose), as the bone is turned now; null if the skin lacks it.
    Vector3? BindDown(Transform bone)
    {
        var skin = human?.SkinRenderer;
        int b = skin && bone ? System.Array.IndexOf(skin.bones, bone) : -1;
        if (b < 0 || b >= skin.sharedMesh.bindposes.Length) return null;
        return bone.TransformDirection(skin.sharedMesh.bindposes[b].MultiplyVector(skin.transform.InverseTransformDirection(-human.transform.up))).normalized;
    }

    // The middle of the palm's skin, between the wrist and the root of the middle finger.
    public Vector3 PalmCentre(int i)
    {
        var hand = handBones[i];
        var middle = human?.Bone(FingerBones[i, 2, 0]);
        if (!hand || !middle) return FistWorld(i);
        return (hand.position + middle.position) * 0.5f + PalmNormal(i) * PalmSkin;
    }

    // After SnapReach: the arm again, so the middle of the palm (not the fist's hole) is on the point.
    public float SnapPalm(int i, Vector3 palmAt, float weight = 1f)
    {
        if (reachAt[i] is not Vector3 at) return 0f;
        reachAt[i] = at + palmAt - PalmCentre(i); // the palm keeps its place on the hand, so moved by the miss it lands on the point
        return SnapReach(i, weight);
    }

    // How far a point is outside the book (negative inside), the halves open by cradleLeaf degrees.
    float BookDistance(Vector3 world)
    {
        var p = cradleBook.InverseTransformPoint(world);
        float spine = BoxDistance(p, new Vector3(-cradleBack, cradleBottom, -cradleHalf), new Vector3(0f, cradleTop, cradleHalf));
        float front = BoxDistance(Quaternion.AngleAxis(-cradleLeaf, Vector3.up) * p, new Vector3(0f, cradleBottom, -cradleHalf), new Vector3(cradleWidth, cradleTop, 0f));
        float back = BoxDistance(Quaternion.AngleAxis(cradleLeaf, Vector3.up) * p, new Vector3(0f, cradleBottom, 0f), new Vector3(cradleWidth, cradleTop, cradleHalf));
        return Mathf.Min(spine, Mathf.Min(front, back)) * cradleBook.lossyScale.x; // the rig may draw the book smaller
    }

    static float BoxDistance(Vector3 p, Vector3 min, Vector3 max)
    {
        var q = new Vector3(Mathf.Abs(p.x - (min.x + max.x) * 0.5f), Mathf.Abs(p.y - (min.y + max.y) * 0.5f), Mathf.Abs(p.z - (min.z + max.z) * 0.5f)) - (max - min) * 0.5f;
        return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f);
    }

    // leaf: degrees each half is open (FirstPersonRig.BookLeaf).
    public void CradleBook(int i, Transform book, AdventurersGuild.Core.Weapon w, float leaf)
    {
        if (human == null || human.SkinRenderer == null || book == null || w == null) return;
        if (!bookLaid[i])
        {
            for (int f = 0; f < FingerNames.Length; f++)
                for (int j = 0; j < 3; j++)
                {
                    var bone = human.Bone(FingerBones[i, f, j]);
                    if (bone) bookKept[i][f * 3 + j] = bone.localRotation;
                }
            bookLaid[i] = true;
        }
        cradleBook = book;
        cradleHalf = w.HeadSize * 0.5f;
        cradleBack = WeaponModel.GrimoireBack(w);
        cradleWidth = w.Width;
        cradleBottom = WeaponModel.GripOf(w).Centre.y;
        cradleTop = cradleBottom + w.Length;
        cradleLeaf = leaf;
        cradleDepth[i] = cradleGap[i] = 0f;
        var palm = PalmNormal(i);
        for (int f = 1; f < FingerNames.Length; f++) CradleFinger(i, f, palm);
        LayThumbOnCover(i, w);
    }

    // One finger, from straight: each joint closes about the finger's own hinge until its bone (its middle or its end) comes
    // within its pad of the book.
    void CradleFinger(int i, int f, Vector3 palm)
    {
        for (int j = 0; j < 3; j++)
        {
            cradleJoint[j] = human.Bone(FingerBones[i, f, j]);
            if (!cradleJoint[j]) return; // a finger of three bones only (not the goblin's)
            if (fingerRest.TryGetValue(cradleJoint[j], out var rest)) cradleJoint[j].localRotation = rest;
        }
        Vector3 root = cradleJoint[0].position, knuckle = cradleJoint[1].position;
        // No bone past the last joint: the tip by the finger's proportions, kept in the last bone's axes.
        var tipLocal = cradleJoint[2].InverseTransformPoint(cradleJoint[2].position + (cradleJoint[2].position - knuckle) * (PhalanxLength[2] / PhalanxLength[1]));
        var hinge = Vector3.Cross(knuckle - root, palm);
        if (hinge.sqrMagnitude < 1e-10f) return;
        hinge.Normalize();
        float gap = float.MaxValue;
        for (int j = 0; j < 3; j++)
        {
            var bone = cradleJoint[j];
            var start = bone.rotation;
            float closed = 0f;
            for (float a = 0f; a <= MaxGripCurl[j]; a += CradleStep)
            {
                bone.rotation = Quaternion.AngleAxis(a, hinge) * start;
                bool touches = false;
                for (int k = j; k < 3; k++)
                    if (Clearance(k, tipLocal) < CradlePad[k]) { touches = true; break; }
                if (touches) break;
                closed = a;
            }
            bone.rotation = Quaternion.AngleAxis(closed, hinge) * start;
            cradleDepth[i] = Mathf.Max(cradleDepth[i], -Clearance(j, tipLocal));
            gap = Mathf.Min(gap, Clearance(j, tipLocal) - CradlePad[j]);
        }
        cradleGap[i] = Mathf.Max(cradleGap[i], gap);
    }

    // m between the book and the finger bone j at its middle and its end.
    float Clearance(int j, Vector3 tipLocal)
    {
        Vector3 from = cradleJoint[j].position, to = j < 2 ? cradleJoint[j + 1].position : cradleJoint[2].TransformPoint(tipLocal);
        return Mathf.Min(BookDistance((from + to) * 0.5f), BookDistance(to));
    }

    // The thumb up the outer cover of the half on its side, from the spine's edge.
    void LayThumbOnCover(int i, AdventurersGuild.Core.Weapon w)
    {
        var skin = human.SkinRenderer;
        var bones = skin.bones;
        var binds = skin.sharedMesh.bindposes;
        string side = i == 0 ? "Right" : "Left";
        // The pad's way at bind, in the mesh's space, as CurlFist closes the thumb: toward the palm and across it.
        Vector3 palm = skin.transform.InverseTransformDirection(-human.transform.up);
        Vector3 across = BindAt(skin, side + "LittleProximal") - BindAt(skin, side + "IndexProximal");
        if (across.sqrMagnitude < 1e-8f) return;
        Vector3 pad = (palm + across.normalized).normalized;
        var at = new Vector3[3];
        var toBone = new Quaternion[3];
        for (int j = 0; j < 3; j++)
        {
            thumbJoint[j] = human.Bone(FingerBones[i, 0, j]);
            int b = thumbJoint[j] != null ? System.Array.IndexOf(bones, thumbJoint[j]) : -1;
            if (b < 0 || b >= binds.Length) return; // a thumb of three bones only (not the goblin's)
            var toMesh = binds[b].inverse;
            at[j] = toMesh.MultiplyPoint3x4(Vector3.zero);
            toBone[j] = Quaternion.Inverse(toMesh.rotation);
        }
        for (int j = 0; j < 3; j++)
        {
            var dir = (j < 2 ? at[j + 1] - at[j] : at[2] - at[1]).normalized;
            thumbAlong[j] = toBone[j] * dir;                         // the bone's length, in its own axes
            thumbHinge[j] = toBone[j] * Vector3.Cross(dir, pad);     // the axis it closes about, toward the pad
        }

        var book = cradleBook;
        for (int j = 0; j < 3; j++) thumbJoint[j].localRotation = bookKept[i][j]; // from the thumb CurlFist left, not last frame's
        var restWay = thumbJoint[1].position - thumbJoint[0].position;
        var root = thumbJoint[0].position;
        var local = book.InverseTransformPoint(root);
        float face = local.z >= 0f ? 1f : -1f;
        var half = Quaternion.AngleAxis(-face * cradleLeaf, Vector3.up); // the front half (-z) opens by +leaf, the back one by -leaf
        // Along the spine where the thumb is, but clear of the corner fittings (a fifth of the book's smaller side).
        float corner = Mathf.Min(cradleWidth, cradleTop - cradleBottom) * ThumbClearOfCorner;
        var edge = book.TransformPoint(half * new Vector3(0f, Mathf.Clamp(local.y, cradleBottom + corner, cradleTop - corner), face * cradleHalf));
        Vector3 up = book.TransformDirection(half * Vector3.right).normalized, outward = book.TransformDirection(half * new Vector3(0, 0, face)).normalized;
        float first = Vector3.Distance(thumbJoint[0].position, thumbJoint[1].position);
        float second = Vector3.Distance(thumbJoint[1].position, thumbJoint[2].position);
        float last = second * PhalanxLength[2] / PhalanxLength[1]; // no bone past the last joint: the tip by the finger's proportions
        var tip = edge + up * ThumbUpCover + outward * CradlePad[2]; // the bone runs behind the pad, the pad on the cover
        var lastJoint = tip - up * last;
        var (middle, _) = TwoBoneIk.Solve(root, lastJoint, outward, first, second);
        // Its root bone in the palm turns only so far from where it was (bent further, under an open half, the skin of the
        // ball of the thumb folded inside out); the two phalanges then reach for the cover from there.
        AimThumb(0, Vector3.RotateTowards(restWay, middle - root, ThumbRootTurn * Mathf.Deg2Rad, 0f), outward);
        AimThumb(1, lastJoint - thumbJoint[1].position, outward);
        AimThumb(2, up, outward);
        for (int j = 0; j < 3; j++) cradleDepth[i] = Mathf.Max(cradleDepth[i], -BookDistance(thumbJoint[j].position));
        cradleGap[i] = Mathf.Max(cradleGap[i], Vector3.Distance(thumbJoint[2].position, lastJoint)); // short of the cover: it floats
    }

    // One thumb bone along dir, its pad toward the cover (closing about dir x -outward).
    void AimThumb(int j, Vector3 dir, Vector3 outward)
    {
        if (dir.sqrMagnitude < 1e-10f) return;
        var hinge = Vector3.Cross(dir, -outward);
        if (hinge.sqrMagnitude < 1e-8f) hinge = Vector3.Cross(dir, Vector3.up);
        thumbJoint[j].rotation = Quaternion.LookRotation(dir, hinge) * Quaternion.Inverse(Quaternion.LookRotation(thumbAlong[j], thumbHinge[j]));
    }

    // The fingers back as CurlFist left them (no book in first person any more).
    public void ReleaseBook(int i)
    {
        if (!bookLaid[i] || human == null) return;
        bookLaid[i] = false;
        for (int f = 0; f < FingerNames.Length; f++)
            for (int j = 0; j < 3; j++)
            {
                var bone = human.Bone(FingerBones[i, f, j]);
                if (bone != null) bone.localRotation = bookKept[i][f * 3 + j];
            }
    }

    // Where the eyes are: between the two eye bones, in world space.
    public Vector3 EyePoint()
    {
        var l = human?.Bone("LeftEye");
        var r = human?.Bone("RightEye");
        if (l && r) return (l.position + r.position) * 0.5f;
        var h = headBone ? headBone : head;
        return h.position + h.up * 0.08f;
    }

    // Eye height above the feet when standing, measured at the current pose.
    public float EyeHeightAboveFeet => EyePoint().y - (transform.position.y - RootHeight);
}

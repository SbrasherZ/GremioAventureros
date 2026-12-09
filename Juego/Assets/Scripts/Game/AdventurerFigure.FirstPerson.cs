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
        var (elbow, end) = TwoBoneIk.Solve(upper.position, wrist, bend ?? lower.position - upper.position + Vector3.down * ElbowDownBias,
            Vector3.Distance(upper.position, lower.position), Vector3.Distance(lower.position, hand.position));
        upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation, weight);
        lower.rotation = Quaternion.Slerp(lower.rotation, Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation, weight);
        hand.rotation = Quaternion.Slerp(hand.rotation, turn * restRel[HandBoneNames[i]], weight);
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
    public const float BowGripAhead = 0.48f, BowAnchorAhead = 0.06f, BowAimSide = 0.08f, BowAimRise = 0.05f;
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
        if (drawingBow) SnapReach(1 - bowHand);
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

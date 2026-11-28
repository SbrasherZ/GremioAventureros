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
    public float SnapReach(int i, float weight = 1f)
    {
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        if (reachAt[i] is not Vector3 at || !upper || !lower || !hand) return 0f;
        var turn = reachTurn[i];
        var wrist = at - turn * Vector3.down * PalmOffset;
        var (elbow, end) = TwoBoneIk.Solve(upper.position, wrist, lower.position - upper.position + Vector3.down * ElbowDownBias,
            Vector3.Distance(upper.position, lower.position), Vector3.Distance(lower.position, hand.position));
        upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation, weight);
        lower.rotation = Quaternion.Slerp(lower.rotation, Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation, weight);
        hand.rotation = Quaternion.Slerp(hand.rotation, turn * restRel[(i == 0 ? "Right" : "Left") + "Hand"], weight);
        hands[i].rotation = Quaternion.Slerp(hands[i].rotation, turn, weight);
        hands[i].position = hand.position + turn * Vector3.down * PalmOffset;
        return Vector3.Distance(end, wrist);
    }

    // The middle of the closed fist (where the grip goes): in the world, and from the hand's own point in the hand's axes (metres).
    public Vector3 FistWorld(int i) => human != null ? hands[i].TransformPoint(FistHole(i)) : hands[i].position;
    public Vector3 FistOffset(int i) => human != null ? Vector3.Scale(FistHole(i), hands[i].lossyScale) : Vector3.zero;

    // The weapons the figure holds (they still curl the fist) shown or not.
    public void SetHeldVisible(bool visible)
    {
        foreach (var go in held)
            if (go) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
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

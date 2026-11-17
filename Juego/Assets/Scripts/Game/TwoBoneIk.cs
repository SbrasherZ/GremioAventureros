using UnityEngine;

// Two-bone inverse kinematics by the law of cosines: where the middle joint (elbow, knee) goes so that a limb of two
// segments reaches a target, bending toward a hint direction. Out of reach, the limb points straight at the target.
public static class TwoBoneIk
{
    // root: the first joint (shoulder, hip); upper, lower: the segments' lengths; bendToward: a direction the middle joint
    // should stick out toward (only its part across the limb counts). Returns the middle joint and the end actually reached.
    public static (Vector3 joint, Vector3 end) Solve(Vector3 root, Vector3 target, Vector3 bendToward, float upper, float lower)
    {
        var to = target - root;
        float d = to.magnitude;
        var dir = d > 1e-6f ? to / d : Vector3.down;
        d = Mathf.Clamp(d, Mathf.Abs(upper - lower) + 1e-4f, upper + lower);
        float along = (upper * upper - lower * lower + d * d) / (2 * d); // from the root to the joint's foot on the root-end line
        float across = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
        var bend = Vector3.ProjectOnPlane(bendToward, dir);
        if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(Mathf.Abs(dir.z) < 0.9f ? Vector3.forward : Vector3.up, dir);
        return (root + dir * along + bend.normalized * across, root + dir * d);
    }
}

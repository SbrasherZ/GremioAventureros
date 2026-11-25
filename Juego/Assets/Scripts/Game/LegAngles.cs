using UnityEngine;

// Leg flexion angles measured from a HumanBody skeleton and its bind poses (no assumption about local bone axes).
// Shared by HeavyArmour (Sit_ / Knee_ corrective keys) and HumanBody (painted stocking stretch drive).
public sealed class LegAngles
{
    static readonly string[] Sides = { "Left", "Right" };

    // Per side (0 Left, 1 Right): rest thigh (UpperLeg to LowerLeg) in Hips space, and rest shin-to-foot angle (deg).
    readonly Vector3[] thighRest = new Vector3[2];
    readonly float[] ankleRest = new float[2];
    readonly Transform[] upperLegs = new Transform[2];
    readonly Transform[] lowerLegs = new Transform[2];
    readonly Transform[] feet = new Transform[2];
    readonly Transform[] toes = new Transform[2];
    Transform hipsBone;
    Vector3 hipsAxis; // Hips left-right axis (Hips space): thigh flexion turns about it
    float flexSign = 1f; // makes forward (toward the toes) positive

    public bool Valid { get; private set; }

    public static LegAngles Create(HumanBody body)
    {
        var angles = new LegAngles();
        if (body == null) return angles;
        var skin = body.SkinRenderer;
        var hips = body.Bone("Hips");
        if (skin == null || skin.sharedMesh == null || hips == null || !TryBind(skin, "Hips", out var toHips))
            return angles;

        angles.hipsBone = hips;
        bool ok = true;
        Vector3 Rest(string bone, ref bool found)
        {
            if (!TryBind(skin, bone, out var bind)) { found = false; return Vector3.zero; }
            return toHips.MultiplyPoint3x4(bind.inverse.MultiplyPoint3x4(Vector3.zero));
        }

        for (int side = 0; side < 2; side++)
        {
            string s = Sides[side];
            Vector3 restUpper = Rest(s + "UpperLeg", ref ok);
            Vector3 restLower = Rest(s + "LowerLeg", ref ok);
            angles.thighRest[side] = restLower - restUpper;
            angles.upperLegs[side] = body.Bone(s + "UpperLeg");
            angles.lowerLegs[side] = body.Bone(s + "LowerLeg");
            angles.feet[side] = body.Bone(s + "Foot");
            angles.toes[side] = body.Bone(s + "Toes");
            ok &= angles.upperLegs[side] != null && angles.lowerLegs[side] != null && angles.feet[side] != null;

            bool hasAnkle = true;
            Vector3 restFoot = Rest(s + "Foot", ref hasAnkle);
            Vector3 restToes = Rest(s + "Toes", ref hasAnkle);
            angles.ankleRest[side] = hasAnkle ? Vector3.Angle(restFoot - restLower, restToes - restFoot) : 0f;
        }
        angles.hipsAxis = (Rest("LeftUpperLeg", ref ok) - Rest("RightUpperLeg", ref ok)).normalized;
        if (!ok || angles.hipsAxis.sqrMagnitude < 1e-6f) return angles;

        bool hasToes = true;
        Vector3 forward = Rest("LeftToes", ref hasToes) - Rest("LeftFoot", ref hasToes); // the toes point forward
        if (!hasToes) forward = hips.InverseTransformDirection(body.transform.forward); // no toe bone: the body's facing
        angles.flexSign = Vector3.Dot(Vector3.Cross(Vector3.ProjectOnPlane(angles.thighRest[0], angles.hipsAxis), forward), angles.hipsAxis) >= 0f ? 1f : -1f;
        angles.Valid = true;
        return angles;
    }

    // Forward flexion (deg) of a thigh (0 Left, 1 Right) in Hips space about its left-right axis: 0 at rest, 90 seated.
    public float ThighFlex(int side)
    {
        if (!Valid || hipsBone == null || upperLegs[side] == null || lowerLegs[side] == null) return 0f;
        Vector3 now = hipsBone.InverseTransformVector(lowerLegs[side].position - upperLegs[side].position);
        return flexSign * Vector3.SignedAngle(Vector3.ProjectOnPlane(thighRest[side], hipsAxis), Vector3.ProjectOnPlane(now, hipsAxis), hipsAxis);
    }

    // Knee flexion (deg) of a leg (0 Left, 1 Right): the angle between thigh and shin, 0 straight.
    public float KneeFlex(int side)
    {
        if (!Valid || upperLegs[side] == null || lowerLegs[side] == null || feet[side] == null) return 0f;
        Vector3 knee = lowerLegs[side].position;
        return Vector3.Angle(knee - upperLegs[side].position, feet[side].position - knee);
    }

    // Ankle plantar flexion (deg) of a leg (0 Left, 1 Right): shin-to-foot angle relative to rest, positive when toes go down.
    public float AnkleFlex(int side)
    {
        if (!Valid || lowerLegs[side] == null || feet[side] == null || toes[side] == null) return 0f;
        Vector3 footPos = feet[side].position;
        Vector3 shin = footPos - lowerLegs[side].position;
        Vector3 foot = toes[side].position - footPos;
        return ankleRest[side] - Vector3.Angle(shin, foot);
    }

    public static bool TryBind(SkinnedMeshRenderer smr, string bone, out Matrix4x4 bind)
    {
        var bones = smr.bones;
        var binds = smr.sharedMesh.bindposes;
        for (int i = 0; i < bones.Length && i < binds.Length; i++)
            if (bones[i] != null && bones[i].name == bone)
            {
                bind = binds[i];
                return true;
            }
        bind = Matrix4x4.identity;
        return false;
    }
}

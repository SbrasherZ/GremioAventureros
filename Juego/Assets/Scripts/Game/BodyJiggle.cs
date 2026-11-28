using System.Collections.Generic;
using UnityEngine;

public enum JiggleZone
{
    Bust,
}

// Secondary motion of soft body parts: a damped mass-spring at the tip of each jiggle bone (VRoid's LeftBust1/RightBust1),
// stepped in LateUpdate after the body is posed, like HairSpring, so it answers any clip. The bone swings toward the
// lagging mass; its rest pose (with its sag) is the spring's target, so standing still it stays exactly at rest.
// Runs after the Animator and after AdventurerFigure's LateUpdate (order -10), which pose the chest and the arms it reads.
[DefaultExecutionOrder(10)]
public sealed class BodyJiggle : MonoBehaviour
{
    public enum Level { Off, Subtle, Anime }

    // shortcut: not saved nor shown in Pausa → Opciones yet; wire it there when the options page gets the body physics row.
    public static Level Setting = Level.Anime;

    // Bigger is heavier: slower and wider. Size 0..1 is the creator's chest slider.
    public const float SmallFrequency = 4.5f; // Hz
    public const float LargeFrequency = 2.6f;
    public const float SmallMaxSwing = 0.010f; // m at the bone's tip, soft cap
    public const float LargeMaxSwing = 0.035f;
    public const float AnimeDamping = 0.18f; // damping ratio: about two visible rebounds after a stop
    public const float SubtleDamping = 0.40f;
    public const float SubtleSwingShare = 0.5f;
    // Along the bone (forward on the bust: a dash's push and brake) the bone slides instead of turning, by this share.
    public const float AxialShare = 0.5f;
    // Across the bone the bust mostly slides too: the bone is 65 mm but a big bust reaches 85 mm past the chest, so
    // turning by the whole swing (28° at the cap) sank its front 26 mm into the chest. Turning by the rest keeps a lead.
    public const float SlideShare = 0.8f;
    public const float SubStep = 1f / 120f;
    public const float MaxStep = 1f / 30f;
    public const float TeleportDistance = 0.5f;
    const float HardSwingFactor = 3f; // state never drifts past this many soft caps (no blow-up after a hitch)
    // Held from below (half-cup plate, author 2026-11-24): no up-and-down bounce, a small quick wobble ("gelatina")
    // across and forward that shows only when looked at closely.
    public const float HeldFrequencyScale = 1.8f;
    public const float HeldSwingShare = 0.3f;
    // The forearms and hands push the bust up (idle Cruzada, author 2026-11-24): plain-math colliders from the arm bones,
    // sizes measured in the Blender preview. A capsule LowerArm -> Hand and a sphere on the palm, per side.
    public const float ForearmRadius = 0.032f; // m
    public const float HandRadius = 0.040f;
    public const float PalmAlong = 0.5f; // the hand sphere's centre, from the wrist toward the middle finger's knuckle
    // The bust's sample sphere, fitted to the skin when the Bust bar changes: centred on the vertices the bust bones carry
    // (weight at least FitMinWeight) and reaching down to the lowest of them, the underside the forearms meet.
    public const float FitMinWeight = 0.5f;
    const int FitMinVertices = 20;
    // Without a skin (EditMode tests): a point along Bust1 -> Bust2 near the tip, its radius by the Bust bar (size 0..1).
    public const float SampleAlong = 0.8f;
    public const float SmallSampleRadius = 0.015f;
    public const float LargeSampleRadius = 0.050f;
    // The arms' lift stays under the soft cap (tanh never reaches it): at the biggest bust 0.9 x 35 mm = 31.5 mm.
    public const float MaxLiftShare = 0.9f;
    const int PushIterations = 4;

    struct Part
    {
        public Transform bone;
        public JiggleZone zone;
        public Quaternion restLocal;
        public Vector3 restLocalPosition;
        public Vector3 tipLocal;
        public Vector3 mass;
        public Vector3 velocity;
        public Vector3 lastTarget;
        public Vector3 sampleLocal;
        public float sampleRadius; // m at body scale 1
        public float support; // lift the arms hold it at (m along the body's up), 0 when they do not touch it
    }

    readonly List<Part> parts = new List<Part>();
    readonly HashSet<JiggleZone> suppressed = new HashSet<JiggleZone>();
    readonly HashSet<JiggleZone> held = new HashSet<JiggleZone>();
    readonly List<(Transform lowerArm, Transform hand, Transform knuckle)> arms = new List<(Transform, Transform, Transform)>();
    Renderer skin;
    float size = 0.5f;
    bool needsReset = true;
    bool atRest = true;

    public int PartCount => parts.Count;
    public float Size => size;

    public void Init(Renderer skinRenderer, IEnumerable<(Transform bone, Transform tip, JiggleZone zone)> bones)
    {
        skin = skinRenderer;
        parts.Clear();
        foreach (var (bone, tip, zone) in bones)
        {
            if (bone == null || tip == null) continue;
            Vector3 tipLocal = bone.InverseTransformPoint(tip.position);
            parts.Add(new Part { bone = bone, zone = zone, restLocal = bone.localRotation, restLocalPosition = bone.localPosition, tipLocal = tipLocal, sampleLocal = tipLocal * SampleAlong, sampleRadius = Mathf.Lerp(SmallSampleRadius, LargeSampleRadius, size) });
        }
        needsReset = true;
    }

    // The arms that can lift the bust: LowerArm, Hand and the middle finger's first bone (null: the palm sits on the wrist).
    public void SetArms(IEnumerable<(Transform lowerArm, Transform hand, Transform knuckle)> list)
    {
        arms.Clear();
        foreach (var a in list)
            if (a.lowerArm != null && a.hand != null) arms.Add(a);
    }

    // How high the arms hold that part now (m), 0 when free.
    public float Support(int part) => parts[part].support;

    public void SetSize(float size01)
    {
        size = Mathf.Clamp01(size01);
        FitSamples();
    }

    public float SampleRadius(int part) => parts[part].sampleRadius;

    // The sample sphere of each part from the skin as its keys stand now (bone-local, so the pose does not matter).
    void FitSamples()
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            p.sampleLocal = p.tipLocal * SampleAlong;
            p.sampleRadius = Mathf.Lerp(SmallSampleRadius, LargeSampleRadius, size);
            parts[i] = p;
        }
        if (!(skin is SkinnedMeshRenderer smr) || smr.sharedMesh == null || parts.Count == 0) return;
        var bones = smr.bones;
        var weights = smr.sharedMesh.boneWeights;
        var baked = new Mesh();
        smr.BakeMesh(baked);
        var verts = baked.vertices;
        if (Application.isPlaying) Destroy(baked); else DestroyImmediate(baked);
        if (weights.Length != verts.Length) return;
        Matrix4x4 toWorld = smr.transform.localToWorldMatrix;
        var points = new List<Vector3>();
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            var own = new HashSet<int>();
            for (int b = 0; b < bones.Length; b++)
                if (bones[b] != null && (bones[b] == p.bone || bones[b].IsChildOf(p.bone))) own.Add(b);
            points.Clear();
            for (int v = 0; v < verts.Length; v++)
            {
                var w = weights[v];
                float sum = (own.Contains(w.boneIndex0) ? w.weight0 : 0f) + (own.Contains(w.boneIndex1) ? w.weight1 : 0f)
                    + (own.Contains(w.boneIndex2) ? w.weight2 : 0f) + (own.Contains(w.boneIndex3) ? w.weight3 : 0f);
                if (sum >= FitMinWeight) points.Add(p.bone.InverseTransformPoint(toWorld.MultiplyPoint3x4(verts[v])));
            }
            if (points.Count < FitMinVertices) continue;
            Vector3 centre = Vector3.zero;
            foreach (var pt in points) centre += pt;
            centre /= points.Count;
            Vector3 down = p.bone.InverseTransformDirection(-transform.up).normalized;
            float reach = 0f;
            foreach (var pt in points) reach = Mathf.Max(reach, Vector3.Dot(pt - centre, down));
            p.sampleLocal = centre;
            p.sampleRadius = reach * p.bone.lossyScale.x / Mathf.Max(transform.lossyScale.y, 1e-6f);
            parts[i] = p;
        }
    }

    // Off under a rigid plate over that zone (HeavyArmour); a piece with cloth or leather there leaves it on.
    public void SetZoneEnabled(JiggleZone zone, bool on)
    {
        if (on) suppressed.Remove(zone);
        else suppressed.Add(zone);
        needsReset = true;
    }

    public bool ZoneEnabled(JiggleZone zone) => !suppressed.Contains(zone);

    // Held from below by a piece or supportive underwear: keeps a small horizontal wobble with no vertical bounce,
    // while still letting arm colliders lift the zone.
    public void SetZoneHeld(JiggleZone zone, bool on)
    {
        if (on) held.Add(zone);
        else held.Remove(zone);
        needsReset = true;
    }

    public bool ZoneHeld(JiggleZone zone) => held.Contains(zone);

    // Tip offset from rest, world space (what the tests and the gallery measure). Against the bone's rest position, not
    // its current one: Simulate slides the bone (AxialShare, SlideShare), and measuring from there hid the slide.
    public Vector3 Swing(int part)
    {
        var p = parts[part];
        Vector3 restPosition = p.bone.parent != null ? p.bone.parent.TransformPoint(p.restLocalPosition) : p.restLocalPosition;
        return p.bone.TransformPoint(p.tipLocal) - (RestTip(p) - p.bone.position + restPosition);
    }

    public float Frequency => Mathf.Lerp(SmallFrequency, LargeFrequency, size);
    public float Damping => Setting == Level.Subtle ? SubtleDamping : AnimeDamping;
    public float MaxSwing => Mathf.Lerp(SmallMaxSwing, LargeMaxSwing, size) * (Setting == Level.Subtle ? SubtleSwingShare : 1f);

    public void Simulate(float dt)
    {
        if (parts.Count == 0 || dt <= 0f) return;
        if (Setting == Level.Off) { Rest(); return; }
        if (needsReset) { Restart(); return; }

        Vector3 up = transform.up;
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            bool isHeld = held.Contains(p.zone);
            float w = 2f * Mathf.PI * Frequency * (isHeld ? HeldFrequencyScale : 1f);
            float c = 2f * Damping * w;
            float cap = MaxSwing * (isHeld ? HeldSwingShare : 1f);
            p.bone.localPosition = p.restLocalPosition;
            Vector3 target = RestTip(p);
            if (suppressed.Contains(p.zone))
            {
                p.bone.localRotation = p.restLocal;
                p.mass = target;
                p.lastTarget = target;
                p.velocity = Vector3.zero;
                parts[i] = p;
                continue;
            }
            if ((target - p.lastTarget).sqrMagnitude > TeleportDistance * TeleportDistance) { Restart(); return; }

            // Damping against the body's own velocity, not the world's: steady running adds no lag, only speeding up,
            // slowing down and each footfall's bounce do. The target slides across the sub-steps.
            int steps = Mathf.CeilToInt(dt / SubStep);
            float h = dt / steps;
            Vector3 targetVelocity = (target - p.lastTarget) / dt;
            for (int s = 0; s < steps; s++)
            {
                Vector3 t = Vector3.Lerp(p.lastTarget, target, (s + 1f) / steps);
                p.velocity += (w * w * (t - p.mass) - c * (p.velocity - targetVelocity)) * h; // semi-implicit Euler
                p.mass += p.velocity * h;
            }
            p.lastTarget = target;
            float lift = 0f;
            if (arms.Count > 0)
            {
                // Contact is tested on the rest pose, so the lift does not feed back into it: no jitter. While the arms
                // hold it the lift keeps the highest push since they met (a loop's arms dip; the bust stays up on them).
                // Held zones (bra, half-cup) still rise onto crossed forearms: the hold only stops vertical bounce.
                float need = LiftNeeded(RestPoint(p, p.sampleLocal), p.sampleRadius * transform.lossyScale.y, up);
                p.support = need > 0f ? Mathf.Max(p.support, need) : 0f;
                lift = Mathf.Min(p.support, MaxLiftShare * MaxSwing);
                if (!isHeld && lift > 0f) // a floor for the spring: it cannot sink below the arm, nor keep speed into it
                {
                    float floor = cap * Atanh(lift / cap); // raw offset whose soft-capped value is the lift
                    float rise = Vector3.Dot(p.mass - target, up);
                    if (rise < floor)
                    {
                        p.mass += up * (floor - rise);
                        float into = Vector3.Dot(p.velocity - targetVelocity, up);
                        if (into < 0f) p.velocity -= up * into;
                    }
                }
            }
            else p.support = 0f;
            if (isHeld) // the cup/bra holds it: no vertical swing, nor vertical speed left to build one
            {
                p.mass -= Vector3.Project(p.mass - target, up);
                p.velocity -= Vector3.Project(p.velocity - targetVelocity, up);
            }
            Vector3 offset = p.mass - target;
            float len = offset.magnitude;
            if (len > HardSwingFactor * cap)
            {
                p.mass = target + offset * (HardSwingFactor * cap / len);
                offset = p.mass - target;
                len = HardSwingFactor * cap;
            }
            // Soft cap (tanh): no kink in the motion when it gets near the limit.
            Vector3 shown = len > 1e-6f ? offset * (cap * Tanh(len / cap) / len) : Vector3.zero;

            Quaternion restRot = (p.bone.parent != null ? p.bone.parent.rotation : Quaternion.identity) * p.restLocal;
            Vector3 restDir = target - p.bone.position;
            Vector3 axial = Vector3.Project(shown, restDir);
            Vector3 side = shown - axial;
            p.bone.position += axial * AxialShare + side * SlideShare;
            p.bone.rotation = Quaternion.FromToRotation(restDir, restDir + side * (1f - SlideShare)) * restRot;
            if (lift > 0f) // part of the spring's lift turns instead of sliding: slide the sample point the rest of the way
            {
                Vector3 restSample = target - restRot * Vector3.Scale(p.tipLocal - p.sampleLocal, p.bone.lossyScale);
                float shownLift = Vector3.Dot(p.bone.TransformPoint(p.sampleLocal) - restSample, up);
                if (shownLift < lift) p.bone.position += up * (lift - shownLift);
            }
            parts[i] = p;
        }
        atRest = false;
    }

    void LateUpdate()
    {
        if (parts.Count == 0) return;
        if (skin != null && !skin.isVisible) { Rest(); return; }
        float maxDist = GameSettings.EffectiveHairPhysicsDistance;
        var cam = Camera.main;
        if (maxDist <= 0f || (cam != null && (cam.transform.position - transform.position).sqrMagnitude > maxDist * maxDist))
        {
            Rest();
            return;
        }
        Simulate(Mathf.Min(Time.deltaTime, MaxStep));
    }

    // Unsimulated (hidden, far, off): bones at rest, and a fresh start next time it runs.
    void Rest()
    {
        needsReset = true;
        if (atRest) return;
        for (int i = 0; i < parts.Count; i++)
            if (parts[i].bone != null)
            {
                parts[i].bone.localRotation = parts[i].restLocal;
                parts[i].bone.localPosition = parts[i].restLocalPosition;
            }
        atRest = true;
    }

    void Restart()
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            p.bone.localRotation = p.restLocal;
            p.bone.localPosition = p.restLocalPosition;
            p.mass = RestTip(p);
            p.lastTarget = p.mass;
            p.velocity = Vector3.zero;
            p.support = 0f;
            parts[i] = p;
        }
        needsReset = false;
        atRest = true;
    }

    static Vector3 RestTip(Part p) => RestPoint(p, p.tipLocal);

    static Vector3 RestPoint(Part p, Vector3 local)
    {
        Quaternion restRot = (p.bone.parent != null ? p.bone.parent.rotation : Quaternion.identity) * p.restLocal;
        return p.bone.position + restRot * Vector3.Scale(local, p.bone.lossyScale);
    }

    // How far along up a sphere at centre must slide to clear every arm collider (0: no contact). The capsule's
    // closest point moves as it rises, hence a few rounds.
    float LiftNeeded(Vector3 centre, float radius, Vector3 up)
    {
        float scale = transform.lossyScale.y, lift = 0f;
        for (int round = 0; round < PushIterations; round++)
        {
            float before = lift;
            foreach (var (lowerArm, hand, knuckle) in arms)
            {
                Vector3 elbow = lowerArm.position, wrist = hand.position, seg = wrist - elbow;
                Vector3 c = centre + up * lift;
                float t = seg.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(c - elbow, seg) / seg.sqrMagnitude) : 0f;
                lift += PushUp(c, elbow + seg * t, radius + ForearmRadius * scale, up);
                Vector3 palm = knuckle != null ? Vector3.Lerp(wrist, knuckle.position, PalmAlong) : wrist;
                lift += PushUp(centre + up * lift, palm, radius + HandRadius * scale, up);
            }
            if (lift - before < 1e-5f) break;
        }
        return lift;
    }

    // Slide along up that takes point c out of the sphere (s, r); 0 when already outside.
    static float PushUp(Vector3 c, Vector3 s, float r, Vector3 up)
    {
        Vector3 d = c - s;
        float dd = d.sqrMagnitude;
        if (dd >= r * r) return 0f;
        float b = Vector3.Dot(d, up);
        return -b + Mathf.Sqrt(b * b - dd + r * r);
    }

    static float Atanh(float x) => 0.5f * Mathf.Log((1f + x) / (1f - x));

    static float Tanh(float x)
    {
        float e = Mathf.Exp(-2f * x);
        return (1f - e) / (1f + e);
    }
}

using AdventurersGuild.Core;
using UnityEngine;

// Walking in first person: the eyes go up and down once per step, so moving reads as steps and not as a glide (author request
// 2026-12-03). Up and down only, no sway nor tilt, as the usual open-source first-person controllers do (GTroubley's
// FPHeadBobbing: 0.04 m, x1.3 sprinting). Fed the ground speed each frame; it eases out when the body stops or leaves the
// ground. With the time frozen (screenshot tests) it stays still.
public sealed class ViewBob
{
    const float WalkStrideMetres = 0.72f, TrotStrideMetres = 1.05f, RunStrideMetres = 1.38f;
    const float DipMetres = 0.04f;     // up and down at FullAtSpeed
    const float FullAtSpeed = 3f;      // m/s at which the bob is whole; a slower walk bobs less
    const float MostScale = 1.3f;      // a run bobs this much more than FullAtSpeed, no further
    const float EaseRate = 10f;        // 1/s, how fast the bob comes in
    const float StopEaseRate = 32f;    // 1/s, crisp settle back to eye level on stop

    float phase, weight;

    public Vector3 Offset { get; private set; }

    public static float StrideFor(Gait gait) => gait == Gait.Run ? RunStrideMetres : gait == Gait.Walk ? WalkStrideMetres : TrotStrideMetres;

    public void Tick(float speed, bool grounded, float dt, float stepMetres = 0f)
    {
        if (dt <= 0f) return;
        float target = grounded ? Mathf.Min(speed / FullAtSpeed, MostScale) : 0f;
        float rate = target > 0f ? EaseRate : StopEaseRate;
        weight = Mathf.Lerp(weight, target, 1f - Mathf.Exp(-rate * dt));
        if (weight < 1e-5f && target <= 0f) weight = 0f;
        float stride = stepMetres > 0f ? stepMetres
            : speed <= GaitTuning.WalkSpeed * 1.25f ? WalkStrideMetres
            : speed > GaitTuning.StandardSpeed * 1.15f ? RunStrideMetres : TrotStrideMetres;
        if (target > 0f) phase += speed * dt / stride * 2f * Mathf.PI;
        Offset = new Vector3(0f, DipMetres * Mathf.Sin(phase) * weight, 0f);
    }
}

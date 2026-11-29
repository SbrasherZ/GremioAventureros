using System;
using UnityEngine;

// The parts of a bow that move when it is drawn (WeaponModel.Bow builds them under this object, apart from the rest of the
// model): the string in two runs from the limb tips to the hand that draws, the limbs bent a little toward the archer, the
// arrow on the string, and the string's short shiver when it is let go.
// Whoever holds the bow calls Pull every frame while drawing; a frame without it (or a pull of 0) looses the string.
[DefaultExecutionOrder(1000)] // after the figures and the first-person rig have placed the hands
public sealed class BowString : MonoBehaviour
{
    public const float LimbBendDegrees = 7f;   // each limb turns this far toward the archer at full draw
    public const float NockReach = 0.2f;       // of the draw: by then the string is in the fingers (before, the hand is still reaching it)
    public const float TwangSeconds = 0.22f;   // the string shivers this long after the release
    public const float TwangHertz = 28f;
    public const float TwangAmplitude = 0.018f; // m at the middle of the string, right after a full draw
    public const float ArrowLength = 0.72f;    // m, nock to point
    public const float ArrowPastBow = 0.06f;   // m of arrow kept ahead of the bow on a draw longer than the arrow
    const float StringRadius = 0.003f;

    Transform upper, lower, arrow;
    readonly Transform[] run = new Transform[2];
    Vector3 upperTip, lowerTip, rest; // the tips in their limb's own space; the arrow's rest beside the grip (this object's space)

    Func<Vector3> hand;
    float pull, twangFrom, twangAge = TwangSeconds;
    bool nocked;
    int pulledAt = -10;

    /// How far the bow is drawn, 0 to 1.
    public float Drawn => pull;
    public bool ArrowShown => arrow && arrow.gameObject.activeSelf;
    public Vector3 TipWorld(int i) => i == 0 ? upper.TransformPoint(upperTip) : lower.TransformPoint(lowerTip);
    /// Where the two runs of the string meet: in the drawing hand at full draw, between the tips at rest.
    public Vector3 NockWorld { get; private set; }
    /// The middle of the string with the bow at rest, in the world.
    public Vector3 RestNockWorld => (TipWorld(0) + TipWorld(1)) * 0.5f;
    /// Where the arrow lies on the bow, beside the grip, in the world.
    public Vector3 ArrowRestWorld => transform.TransformPoint(rest);
    /// The arrow's direction in the world (nock to point).
    public Vector3 ArrowAim => arrow.up;

    public void Build(Transform upperLimb, Vector3 upperTipLocal, Transform lowerLimb, Vector3 lowerTipLocal, Transform stringA, Transform stringB,
        Transform arrowRoot, Vector3 arrowRest)
    {
        upper = upperLimb; lower = lowerLimb; upperTip = upperTipLocal; lowerTip = lowerTipLocal;
        run[0] = stringA; run[1] = stringB; arrow = arrowRoot; rest = arrowRest;
        Apply(0);
    }

    /// Called every frame of the draw: where the drawing hand is, how far the draw has come (0..1) and whether there is an arrow.
    public void Pull(Func<Vector3> drawingHand, float progress, bool withArrow)
    {
        if (progress <= 0) { Loose(); return; }
        hand = drawingHand;
        pull = Mathf.Clamp01(progress);
        nocked = withArrow;
        pulledAt = Time.frameCount;
        twangAge = TwangSeconds;
    }

    public void Loose()
    {
        if (pull <= 0) return;
        twangFrom = pull;
        twangAge = 0;
        pull = 0;
        nocked = false;
    }

    void LateUpdate()
    {
        if (pull > 0 && Time.frameCount > pulledAt + 1) Loose(); // nobody is drawing any more
        Apply(Time.deltaTime);
    }

    /// Places limbs, string and arrow now (LateUpdate does it; the screenshot tests call it with the time frozen).
    public void Apply(float dt)
    {
        if (!upper) return;
        float bend = LimbBendDegrees * pull;
        upper.localRotation = Quaternion.Euler(0, 0, -bend); // the string is on +x: the tips come toward it
        lower.localRotation = Quaternion.Euler(0, 0, bend);
        Vector3 a = transform.InverseTransformPoint(TipWorld(0)), b = transform.InverseTransformPoint(TipWorld(1));
        var nock = (a + b) * 0.5f;
        if (pull > 0 && hand != null)
            nock = Vector3.Lerp(nock, transform.InverseTransformPoint(hand()), Mathf.SmoothStep(0, 1, pull / NockReach));
        else if (twangAge < TwangSeconds)
        {
            twangAge += dt;
            float left = 1 - Mathf.Clamp01(twangAge / TwangSeconds);
            nock.x += TwangAmplitude * twangFrom * left * left * Mathf.Cos(twangAge * TwangHertz * 2 * Mathf.PI);
        }
        NockWorld = transform.TransformPoint(nock);
        Span(run[0], a, nock);
        Span(run[1], b, nock);
        bool show = nocked && pull > 0;
        if (arrow.gameObject.activeSelf != show) arrow.gameObject.SetActive(show);
        if (!show) return;
        var along = rest - nock;
        float reach = along.magnitude;
        arrow.localPosition = nock;
        arrow.localRotation = Quaternion.FromToRotation(Vector3.up, reach > 1e-4f ? along / reach : Vector3.left);
        arrow.localScale = new Vector3(1, Mathf.Max(1, (reach + ArrowPastBow) / ArrowLength), 1);
    }

    // A unit cylinder (2 m tall, 1 m across) laid from one point to the other.
    static void Span(Transform rod, Vector3 from, Vector3 to)
    {
        var d = to - from;
        rod.localPosition = (from + to) * 0.5f;
        if (d.sqrMagnitude > 1e-10f) rod.localRotation = Quaternion.FromToRotation(Vector3.up, d);
        rod.localScale = new Vector3(2 * StringRadius, d.magnitude * 0.5f, 2 * StringRadius);
    }
}

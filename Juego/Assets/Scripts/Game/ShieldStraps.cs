using UnityEngine;

// The straps behind a shield (WeaponModel.Pieces.cs), bent each time to where the arm that holds it is (AdventurerFigure.FitStraps):
// the hand's bar turned along the fist's hole and as far from the board as it is, the forearm's loop across the forearm and over
// it, and the feet of both on the board's curve. With no arm they lie as a board waits for one (the hand beside its middle).
public class ShieldStraps : MonoBehaviour
{
    const float BoardBack = 0.011f;               // m from the board's middle surface to its back, where the straps are nailed
    const float LoopTop = 0.1219f;                // m: the loop's outside as modelled, from the middle surface
    const float LoopWall = 0.005f;                // m of leather
    const float MinDepth = 0.5f, MaxDepth = 1.9f; // of the modelled depth a strap is drawn in or let out to
    const float FlatArm = 0.55f;                  // share of the forearm's length that must run along the board for the loop to follow it
    const float Moved = 0.002f, Turned = 1.5f;    // m, degrees: less is left as it was

    Mesh mesh;
    Vector3[] v, n, outV, outN;
    Vector4[] t, outT;
    int handCount;
    float cx, cy, lift, bar, toArm;
    Vector3 handRest;

    struct At { public Vector2 xy; public float angle, depth; }
    At hand, arm, bentHand, bentArm;
    bool bent;

    public void Init(Mesh mesh, Vector3[] v, Vector3[] n, Vector4[] t, int handCount, float cx, float cy, float lift, float bar, Vector3 handRest, float toArm)
    {
        (this.mesh, this.v, this.n, this.t, this.handCount, this.cx, this.cy, this.lift, this.bar, this.handRest, this.toArm) = (mesh, v, n, t, handCount, cx, cy, lift, bar, handRest, toArm);
        (outV, outN, outT) = (new Vector3[v.Length], new Vector3[v.Length], new Vector4[v.Length]);
        hand = new At { xy = handRest, depth = 1 };
        arm = new At { xy = (Vector2)handRest + Vector2.right * toArm, depth = 1 };
        Bend();
    }

    public bool HasLoop => v.Length > handCount;
    public int HandVertices => handCount;

    // The board's middle surface under a place, and how far behind it a world point is.
    float Surface(Vector2 p) => cx * p.x * p.x + cy * (p.y - lift) * (p.y - lift);
    public float Depth(Vector3 world)
    {
        var p = transform.InverseTransformPoint(world);
        return p.z - Surface(p);
    }

    // World: the fist's hole and the way it runs, the wrist and the elbow. Out: where the forearm's loop goes and the way the forearm runs.
    public void Fit(Vector3 hole, Vector3 axis, Vector3 wrist, Vector3 elbow, out Vector3 loop, out Vector3 along)
    {
        along = (elbow - wrist).normalized;
        loop = wrist + along * Mathf.Min(toArm * transform.lossyScale.x - Vector3.Distance(hole, wrist), 0.6f * Vector3.Distance(wrist, elbow));
        Vector3 h = transform.InverseTransformPoint(hole), d = transform.InverseTransformDirection(axis), f = transform.InverseTransformDirection(along);
        hand.xy = h;
        // The bar lies along y as modelled; either way round, its +x is toward the elbow.
        if (new Vector2(d.x, d.y).sqrMagnitude > 0.1f) hand.angle = Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg;
        if (Vector2.Dot(new Vector2(Mathf.Cos(hand.angle * Mathf.Deg2Rad), Mathf.Sin(hand.angle * Mathf.Deg2Rad)), f) < 0) hand.angle += 180;
        hand.depth = Mathf.Clamp((Depth(hole) - BoardBack) / (bar - BoardBack), MinDepth, MaxDepth);
        var flat = new Vector2(f.x, f.y);
        if (flat.magnitude >= FlatArm)
        {
            arm.xy = transform.InverseTransformPoint(loop);
            arm.angle = Mathf.Atan2(flat.y, flat.x) * Mathf.Rad2Deg;
        }
        else // the forearm stands off the board (a bare fist's punch): the loop hangs where the board keeps it
        {
            arm.angle = hand.angle;
            arm.xy = hand.xy + new Vector2(Mathf.Cos(arm.angle * Mathf.Deg2Rad), Mathf.Sin(arm.angle * Mathf.Deg2Rad)) * toArm;
        }
    }

    // top: m behind the board's middle surface that the loop must clear.
    public void FitLoop(float top)
    {
        arm.depth = Mathf.Clamp((top + LoopWall - BoardBack) / (LoopTop - BoardBack), MinDepth, MaxDepth);
        if (Differs(hand, bentHand) || (HasLoop && Differs(arm, bentArm))) Bend();
    }

    static bool Differs(At a, At b) => (a.xy - b.xy).magnitude > Moved || Mathf.Abs(Mathf.DeltaAngle(a.angle, b.angle)) > Turned || Mathf.Abs(a.depth - b.depth) > Moved * 10;

    void Bend()
    {
        for (int i = 0; i < v.Length; i++)
        {
            var at = i < handCount ? hand : arm;
            float c = Mathf.Cos(at.angle * Mathf.Deg2Rad), s = Mathf.Sin(at.angle * Mathf.Deg2Rad);
            Vector3 p = v[i], m = n[i];
            Vector4 g = t[i];
            p = new Vector3(c * p.x - s * p.y + at.xy.x, s * p.x + c * p.y + at.xy.y, BoardBack + (p.z - BoardBack) * at.depth);
            m = new Vector3(c * m.x - s * m.y, s * m.x + c * m.y, m.z / at.depth);
            m.x -= m.z * 2 * cx * p.x;
            m.y -= m.z * 2 * cy * (p.y - lift);
            p.z += Surface(p);
            outV[i] = p;
            outN[i] = m.normalized;
            outT[i] = new Vector4(c * g.x - s * g.y, s * g.x + c * g.y, g.z, g.w);
        }
        mesh.SetVertices(outV);
        mesh.SetNormals(outN);
        mesh.SetTangents(outT);
        mesh.RecalculateBounds();
        (bentHand, bentArm, bent) = (hand, arm, true);
    }

    void OnDestroy() { if (mesh) Destroy(mesh); }
}

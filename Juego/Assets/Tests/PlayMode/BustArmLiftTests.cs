using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The idle Cruzada (arms crossed under the bust) lifts the biggest bust through BodyJiggle's arm colliders, and keeps it up.
public class BustArmLiftTests
{
    const float Dt = 1f / 60f;
    const float SettleSeconds = 3f;
    const float WindowSeconds = 1f;
    const float MinLift = 0.015f; // m
    const float MaxLift = 0.035f;
    const float MaxSideGap = 0.010f;
    const float MaxWobble = 0.003f;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly Vector3 Apart = new Vector3(3f, 0f, 0f);

    [UnityTest, Timeout(60000)]
    public IEnumerator CrossedArmsHoldTheBustUp()
    {
        var normal = Build("Normal", Stage);
        var crossed = Build("Cruzada", Stage + Apart);
        Time.captureDeltaTime = Dt;
        try
        {
            Assert.IsNotNull(crossed.jiggle, "the woman has no BodyJiggle");
            Assert.IsNotNull(normal.jiggle, "the woman has no BodyJiggle");
            float[] min = { float.MaxValue, float.MaxValue }, max = { float.MinValue, float.MinValue }, last = new float[2];
            int settle = Mathf.RoundToInt(SettleSeconds / Dt), window = Mathf.RoundToInt(WindowSeconds / Dt);
            for (int f = 0; f < settle + window; f++)
            {
                normal.figure.Tick(Dt, null, false);
                crossed.figure.Tick(Dt, null, false);
                yield return null; // the clip and the figure's LateUpdate pose the arms; then the spring reads them
                normal.jiggle.Simulate(Dt);
                crossed.jiggle.Simulate(Dt);
                if (f < settle) continue;
                for (int side = 0; side < 2; side++)
                {
                    last[side] = Lift(normal, crossed, side == 0 ? "LeftBust2" : "RightBust2");
                    min[side] = Mathf.Min(min[side], last[side]);
                    max[side] = Mathf.Max(max[side], last[side]);
                }
            }
            Assert.AreEqual("Cruzada", crossed.figure.Clips.Stance);
            Debug.Log($"[QA] Cruzada bust lift: left {last[0] * 1000f:0.0} mm ({min[0] * 1000f:0.0}..{max[0] * 1000f:0.0}), right {last[1] * 1000f:0.0} mm ({min[1] * 1000f:0.0}..{max[1] * 1000f:0.0}), support {crossed.jiggle.Support(0) * 1000f:0.0} / {crossed.jiggle.Support(1) * 1000f:0.0} mm, sample radius {crossed.jiggle.SampleRadius(0) * 1000f:0} / {crossed.jiggle.SampleRadius(1) * 1000f:0} mm, clip {crossed.figure.Clips.State} weight {crossed.figure.Clips.Weight:0.00}");
            for (int side = 0; side < 2; side++)
            {
                string name = side == 0 ? "left" : "right";
                Assert.That(last[side], Is.InRange(MinLift, MaxLift), $"{name} breast lift");
                Assert.Less(max[side] - min[side], MaxWobble, $"{name} breast does not stay up on the arms");
            }
            Assert.Less(Mathf.Abs(last[0] - last[1]), MaxSideGap, "the two sides are lifted unevenly");
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(normal.go);
            Object.Destroy(crossed.go);
        }
    }

    // The tip's rise against the same figure in the Normal stance, in the chest's frame (the clips bend the torso differently).
    static float Lift((GameObject go, AdventurerFigure figure, HumanBody body, BodyJiggle jiggle) n, (GameObject go, AdventurerFigure figure, HumanBody body, BodyJiggle jiggle) c, string tip)
    {
        Transform chestN = n.body.Bone("UpperChest"), chestC = c.body.Bone("UpperChest");
        Vector3 delta = chestC.InverseTransformPoint(c.body.Bone(tip).position) - chestN.InverseTransformPoint(n.body.Bone(tip).position);
        return Vector3.Dot(chestC.TransformVector(delta), c.go.transform.up);
    }

    static (GameObject go, AdventurerFigure figure, HumanBody body, BodyJiggle jiggle) Build(string stance, Vector3 at)
    {
        var look = new CharacterLook { Female = true };
        look.Set("chest", 100);
        var go = new GameObject("Bust " + stance);
        go.transform.position = at + Vector3.up; // the NPC's root is 1 m over the floor
        var figure = AdventurerFigure.CreatePlayer(go.transform, Attire.Worker, look, new Color(0.96f, 0.82f, 0.72f), new Color(0.35f, 0.22f, 0.14f), Color.blue);
        figure.FaceNow(0f);
        Assert.IsNotNull(figure.Clips, "Expected FigureClips on a rigged human figure.");
        figure.SetStance(stance);
        var body = go.GetComponentInChildren<HumanBody>();
        var jiggle = body.Jiggle;
        if (jiggle != null) jiggle.enabled = false; // stepped by hand: its LateUpdate rests it when no camera sees the skin
        return (go, figure, body, jiggle);
    }

}

using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// What read as robotic (author, 2026-11-30): under a clip the hips took the procedural step's bob as well (up to 9 cm, at its own
/// beat), so the body was raised off the floor by jumps; everybody marched in step; a change of pace tipped the trunk at once.
/// </summary>
public class GaitSmoothnessTests
{
    const float Dt = 1f / 60f;
    const float MaxLift = 0.07f, MaxLiftStep = 0.035f; // m, m per frame: they were 0.14 and 0.08
    const float MaxTrunkStep = 9f;                     // degrees a frame changing pace: the thief's was 16-18
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    static AdventurerFigure Make(string name, Attire attire, bool female)
    {
        var go = new GameObject(name);
        go.transform.position = Stage + Vector3.up;
        var look = new CharacterLook { Name = name, Female = female };
        var figure = AdventurerFigure.CreatePlayer(go.transform, attire, look, Color.white, Color.black, Color.blue);
        figure.FaceNow(0f);
        figure.Tick(Dt, null, false);
        return figure;
    }

    [SetUp]
    public void Clock()
    {
        Time.timeScale = 1f;
        Time.captureDeltaTime = Dt;
    }

    [TearDown]
    public void Restore()
    {
        Time.captureDeltaTime = 0f;
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator ClipsCarryTheirOwnBob([Values(false, true)] bool female)
    {
        foreach (var (pace, speed) in new[] { (Gait.Walk, 1.4f), (Gait.Trot, 4.4f), (Gait.Run, 7f) })
        {
            var figure = Make("Andar", Attire.Worker, female);
            figure.Pace = pace;
            float last = 0f, lift = 0f, jump = 0f;
            for (int i = 0; i < 180; i++)
            {
                figure.transform.position += Vector3.forward * (speed * Dt);
                figure.Tick(Dt, null, false);
                yield return null;
                if (i > 60)
                {
                    lift = Mathf.Max(lift, figure.GroundLift);
                    jump = Mathf.Max(jump, Mathf.Abs(figure.GroundLift - last));
                }
                last = figure.GroundLift;
            }
            Object.Destroy(figure.gameObject);
            Assert.Less(lift, MaxLift, $"{pace}: raised off the floor.");
            Assert.Less(jump, MaxLiftStep, $"{pace}: the body jumps.");
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator PeopleDoNotMarchInStep()
    {
        var a = Make("Ana", Attire.Worker, true);
        var b = Make("Beto", Attire.Worker, true);
        for (int i = 0; i < 30; i++)
        {
            foreach (var f in new[] { a, b })
            {
                f.transform.position += Vector3.forward * (1.4f * Dt);
                f.Tick(Dt, null, false);
            }
            yield return null;
        }
        float apart = Mathf.Abs(Mathf.DeltaAngle(a.Clips.LocoPhase * 360f, b.Clips.LocoPhase * 360f));
        Object.Destroy(a.gameObject);
        Object.Destroy(b.gameObject);
        Assert.Greater(apart, 5f);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TheTrunkTipsWithThePace()
    {
        var figure = Make("Ladron", Attire.Thief, false);
        var spine = figure.GetComponentInChildren<HumanBody>().Bone("Spine");
        var last = spine.rotation;
        float worst = 0f;
        for (int i = 0; i < 180; i++)
        {
            figure.Pace = i < 90 ? Gait.Trot : Gait.Run;
            figure.transform.position += Vector3.forward * ((i < 90 ? 4.4f : 7f) * Dt);
            figure.Tick(Dt, null, false);
            yield return null;
            if (i > 60) worst = Mathf.Max(worst, Quaternion.Angle(last, spine.rotation));
            last = spine.rotation;
        }
        Object.Destroy(figure.gameObject);
        Assert.Less(worst, MaxTrunkStep);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator RoundingACornerIsStillWalking()
    {
        var figure = Make("Esquina", Attire.Worker, false);
        float lowest = 1f;
        for (int i = 0; i < 120; i++)
        {
            figure.transform.position += (i < 60 ? Vector3.forward : Vector3.right) * (1.4f * Dt);
            figure.Tick(Dt, null, false);
            yield return null;
            if (i > 30) lowest = Mathf.Min(lowest, figure.Clips.LocomotionWeight);
        }
        Object.Destroy(figure.gameObject);
        Assert.AreEqual(1f, lowest, 0.01f);
    }
}

using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Fighters walk and run on the captured legs under arms posed by code (author, 2026-11-30: they stepped like robots in a fight),
/// the townspeople's visible bodies pick up and drop their pace instead of jumping to it, and knee cops ride the real knee.
/// </summary>
public class CombatGaitTests
{
    const float Dt = 1f / 60f;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    [SetUp]
    public void Clock()
    {
        Time.timeScale = 1f;
        Time.captureDeltaTime = Dt;
    }

    [TearDown]
    public void Restore() => Time.captureDeltaTime = 0f;

    static GoblinBody Fighter(AdventurerClass cls, int seed)
    {
        var root = new GameObject("Fighter");
        root.transform.position = Stage;
        var body = (GoblinBody)EnemyBody.Create(root.transform, new EnemySpec
        {
            Species = Species.Goblin, Weapon = DuelRules.Style(cls), Seed = seed, Duelist = new Duelist { Class = cls },
        });
        body.Pose(null, EnemyState.Engage, 0f, 0f, Stage + Vector3.forward * 4f);
        return body;
    }

    static IEnumerator Go(GoblinBody body, Vector3 velocity, float seconds, System.Action frame = null, EnemyState state = EnemyState.Engage)
    {
        var root = body.transform.parent;
        for (float t = 0f; t < seconds; t += Dt)
        {
            root.position += velocity * Dt;
            body.Pose(null, state, 0f, Dt, root.position + Vector3.forward * 4f);
            yield return null;
            frame?.Invoke();
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator LegsFollowTheClipUnderAGuard()
    {
        var body = Fighter(AdventurerClass.Knight, 4); // blocking, its guard is posed by code (the stances: FightingStanceTests)
        var figure = body.Figure;
        var hand = body.GetComponentInChildren<HumanBody>().Bone("RightHand");
        yield return Go(body, Vector3.zero, 0.5f, state: EnemyState.Block);
        float off = 0f, lowest = 1f;
        yield return Go(body, Vector3.forward * 4.4f, 0.5f, state: EnemyState.Block);
        var guard = hand.rotation; // already running: at rest the class's stance turns the trunk under it
        yield return Go(body, Vector3.forward * 4.4f, 1f, () =>
        {
            off = Mathf.Max(off, Quaternion.Angle(guard, hand.rotation));
            lowest = Mathf.Min(lowest, figure.Clips.LocomotionWeight);
        }, EnemyState.Block);
        Assert.AreEqual(1f, lowest, 0.01f, "chasing, the legs are the clip's");
        Assert.Less(off, 12f, "the guard stays as posed");
        yield return Go(body, Vector3.right * 1.6f, 0.8f, state: EnemyState.Block);
        Assert.AreEqual(1f, figure.Clips.LocomotionWeight, 0.01f, "a sidestep walks on the clips too, the hips turned"); // since the 360-degree locomotion
        Object.Destroy(body.transform.parent.gameObject);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ChangingDirectionDoesNotJump()
    {
        var body = Fighter(AdventurerClass.Thief, 7);
        var root = body.transform.parent;
        var human = body.GetComponentInChildren<HumanBody>();
        var feet = new[] { human.Bone("LeftFoot"), human.Bone("RightFoot") };
        var last = new Vector3[2];
        float worst = 0f;
        void Watch()
        {
            for (int i = 0; i < 2; i++)
            {
                var at = feet[i].position - root.position;
                if (last[i] != Vector3.zero) worst = Mathf.Max(worst, (at - last[i]).magnitude);
                last[i] = at;
            }
        }
        yield return Go(body, Vector3.zero, 0.3f);
        foreach (var v in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.forward, Vector3.left, Vector3.forward })
            yield return Go(body, v * 1.6f, 0.7f, Watch);
        Object.Destroy(root.gameObject);
        Assert.Less(worst, 0.12f, "a foot's place under the body, m in a frame");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator AnEasedFigureNeitherJumpsToItsPaceNorIsLeftBehind()
    {
        var go = new GameObject("Npc");
        go.transform.position = Stage + Vector3.up;
        var figure = AdventurerFigure.Create(go.transform, new Adventurer("Nora", Rank.C) { Class = AdventurerClass.Thief });
        figure.EaseSeconds = 0.12f;
        figure.FaceNow(0f);
        var model = go.GetComponentInChildren<HumanBody>().transform;
        Vector3 last = model.position;
        float speed = 0f, jump = 0f, turn = 0f, lastYaw = 0f;
        for (int i = 0; i < 240; i++)
        {
            go.transform.position += (i < 20 || i >= 180 ? Vector3.zero : i < 100 ? Vector3.forward : Vector3.right) * (1.4f * Dt);
            figure.Tick(Dt, null, false);
            yield return null;
            var moved = model.position - last;
            moved.y = 0f;
            last = model.position;
            float yaw = Mathf.Atan2(figure.Facing.x, figure.Facing.z) * Mathf.Rad2Deg;
            if (i > 1)
            {
                jump = Mathf.Max(jump, Mathf.Abs(moved.magnitude / Dt - speed));
                turn = Mathf.Max(turn, Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)));
            }
            speed = moved.magnitude / Dt;
            lastYaw = yaw;
        }
        var left = last - go.transform.position;
        left.y = 0f;
        Object.Destroy(go);
        Assert.Less(jump, 0.4f, "m/s in a frame: it was 1.4");
        Assert.Less(turn, 5.5f, "degrees in a frame: it was 9");
        Assert.Less(left.magnitude, 0.01f, "it ends where the walker is");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator KneeCopsRideTheKnee()
    {
        var body = Fighter(AdventurerClass.Thief, 7);
        var human = body.GetComponentInChildren<HumanBody>();
        var shin = human.Bone("LeftLowerLeg");
        Transform cop = null;
        foreach (var t in body.GetComponentsInChildren<Transform>())
            if (t.name == "Rodilla" && t.IsChildOf(body.transform) && t.parent.name == "Pierna I") cop = t;
        Assert.NotNull(cop);
        yield return Go(body, Vector3.zero, 0.3f);
        var at = shin.InverseTransformPoint(cop.position);
        float off = 0f;
        yield return Go(body, Vector3.forward * 4.4f, 0.5f);
        yield return Go(body, Vector3.forward * 4.4f, 1f, () => off = Mathf.Max(off, Vector3.Distance(shin.TransformPoint(at), cop.position)));
        Object.Destroy(body.transform.parent.gameObject);
        Assert.Less(off, 0.04f, "m off where it stands (its knee bends a little there)");
    }
}

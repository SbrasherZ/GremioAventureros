using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class FigureClipTests
{
    // A guild scene left in its main menu or creator freezes time (Time.timeScale 0) and, with no domain reload between runs (the
    // Unity MCP), the clips would never advance: every test here starts with time running.
    [SetUp]
    public void TimeRuns() => Time.timeScale = 1f;

    const float Dt = 1f / 60f;
    const float WalkSpeed = 1.4f;
    const float StillTestSeconds = 2f;
    const float MoveTestSeconds = 1f;
    const float SitWaitSeconds = 4f;
    const float MaxStandWaitSeconds = 6f;
    const float MinForearmAngleDiff = 10f;
    const float MinSitHipDrop = 0.3f;
    const float WeightEpsilon = 1e-3f;
    const float RunSpeed = 3f;
    const float RunTestSeconds = 1.5f;
    const float MinMoveWeight = 0.9f;
    const float MaxSidewaysWeight = 0.1f;
    const float FarAhead = 10f;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    [UnityTest, Timeout(60000)]
    public IEnumerator IdleCrossfadeWalkAndSitFlowWorks()
    {
        var a = new Adventurer("ClipTester", Rank.C) { Class = AdventurerClass.Warrior, Gender = Gender.Male };
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        Time.captureDeltaTime = Dt;

        try
        {
            var figure = AdventurerFigure.Create(go.transform, a);
            figure.FaceNow(0f);
            figure.SetStance("Cruzado");
            var body = go.GetComponentInChildren<HumanBody>();
            Assert.IsNotNull(body, "Expected a HumanBody on the figure.");
            Assert.IsNotNull(figure.Clips, "Expected FigureClips on a rigged human figure.");

            Transform forearm = body.Bone("RightLowerArm");
            Transform hips = body.Bone("Hips");
            Assert.IsNotNull(forearm, "RightLowerArm bone missing.");
            Assert.IsNotNull(hips, "Hips bone missing.");

            figure.Tick(Dt, null, false);
            yield return null;
            Quaternion standingForearm = forearm.rotation;
            float standingHipsY = hips.position.y;

            int stillFrames = Mathf.RoundToInt(StillTestSeconds / Dt);
            for (int i = 0; i < stillFrames; i++)
            {
                figure.Tick(Dt, null, false);
                yield return null;
            }
            Assert.AreEqual(1f, figure.Clips.Weight, WeightEpsilon, "Weight should reach 1 after standing still.");
            Assert.Greater(Quaternion.Angle(standingForearm, forearm.rotation), MinForearmAngleDiff,
                "Cruzado stance should rotate the right forearm by more than 10 degrees.");

            int moveFrames = Mathf.RoundToInt(MoveTestSeconds / Dt);
            for (int i = 0; i < moveFrames; i++)
            {
                go.transform.position += Vector3.forward * (WalkSpeed * Dt);
                figure.Tick(Dt, null, false);
                yield return null;
            }
            // Forward walking now plays the walk clip, so Weight stays up; the idle stance itself is gone.
            Assert.Greater(figure.Clips.LocomotionWeight, MinMoveWeight, "Walking forward should hand the body to the walk clip.");
            Assert.AreEqual(FigureClips.ClipState.None, figure.Clips.State, "State should return to None after walking.");

            figure.Sit();
            int sitFrames = Mathf.RoundToInt(SitWaitSeconds / Dt);
            for (int i = 0; i < sitFrames; i++)
            {
                figure.Tick(Dt, null, false);
                yield return null;
            }
            Assert.LessOrEqual(hips.position.y, standingHipsY - MinSitHipDrop,
                "Hips bone should drop by at least 0.3 m when sitting on the floor.");

            figure.Stand(true);
            yield return WaitForNoneCoroutine(figure);
            float fastSeconds = lastStandSeconds;
            Assert.AreEqual(FigureClips.ClipState.None, figure.Clips.State, "Stand(true) should return to None.");

            figure.Sit();
            for (int i = 0; i < sitFrames; i++)
            {
                figure.Tick(Dt, null, false);
                yield return null;
            }

            figure.Stand(false);
            yield return WaitForNoneCoroutine(figure);
            float slowSeconds = lastStandSeconds;
            Assert.AreEqual(FigureClips.ClipState.None, figure.Clips.State, "Stand(false) should return to None.");
            Assert.Less(fastSeconds, slowSeconds, "Stand(true) should finish faster than Stand(false).");
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(go);
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ForwardRunUsesClipsAndSidewaysFallsBackToProcedural()
    {
        var a = new Adventurer("RunTester", Rank.C) { Class = AdventurerClass.Warrior, Gender = Gender.Male };
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        Time.captureDeltaTime = Dt;

        try
        {
            var figure = AdventurerFigure.Create(go.transform, a);
            figure.FaceNow(0f);
            Assert.IsNotNull(figure.Clips, "Expected FigureClips on a rigged human figure.");

            int runFrames = Mathf.RoundToInt(RunTestSeconds / Dt);
            for (int i = 0; i < runFrames; i++)
            {
                go.transform.position += Vector3.forward * (RunSpeed * Dt);
                figure.Tick(Dt, null, false);
                yield return null;
            }
            Assert.Greater(figure.Clips.Weight, MinMoveWeight, "Running forward should hand the body to the locomotion clips.");
            Assert.That(figure.Clips.WalkRate, Is.InRange(FigureClips.MinPlaybackRate, FigureClips.MaxPlaybackRate), "Walk rate outside the clamp.");
            Assert.That(figure.Clips.RunRate, Is.InRange(FigureClips.MinPlaybackRate, FigureClips.MaxPlaybackRate), "Run rate outside the clamp.");

            figure.FaceWhileWalking = true;
            int sideFrames = Mathf.RoundToInt(MoveTestSeconds / Dt);
            for (int i = 0; i < sideFrames; i++)
            {
                go.transform.position += Vector3.right * (WalkSpeed * Dt);
                figure.Tick(Dt, go.transform.position + Vector3.forward * FarAhead, false);
                yield return null;
            }
            Assert.Greater(figure.Clips.Weight, MinMoveWeight, "Sideways steps should stay on the orientation-warped locomotion clips.");
            Assert.Greater(figure.Clips.StrideYaw, 45f, "Sideways steps to the right should turn StrideYaw toward travel.");
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(go);
        }
    }

    const float DashSeconds = 0.4f;
    const float DashCheckSeconds = 0.1f;
    const float DashOverSeconds = 0.6f;

    [UnityTest, Timeout(60000)]
    public IEnumerator ForwardDashPlaysItsClipAndHandsBack()
    {
        var a = new Adventurer("DashTester", Rank.C) { Class = AdventurerClass.Warrior, Gender = Gender.Male };
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        Time.captureDeltaTime = Dt;

        try
        {
            var figure = AdventurerFigure.Create(go.transform, a);
            figure.FaceNow(0f);
            Assert.IsNotNull(figure.Clips, "Expected FigureClips on a rigged human figure.");

            figure.Dash(figure.Facing, DashSeconds);
            float elapsed = 0f;
            for (; elapsed < DashCheckSeconds; elapsed += Dt)
            {
                figure.Tick(Dt, null, false);
                yield return null;
            }
            Assert.IsTrue(figure.Clips.Dashing, "The dash should be playing.");
            Assert.Greater(figure.Clips.Weight, MinMoveWeight, "The dash clip should take the body at once.");

            for (; elapsed < DashOverSeconds; elapsed += Dt)
            {
                figure.Tick(Dt, null, false);
                yield return null;
            }
            Assert.IsFalse(figure.Clips.Dashing, "The dash should be over after its duration.");
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(go);
        }
    }

    // Every baked pose keeps the body facing the figure's way. Bone frames, not joint positions: with a stale avatar T-pose
    // the joints stayed in place while the hips and chest frames (and the skinned torso) turned 180°.
    const float MaxFacingDeg = 20f;
    const float SampleSeconds = 1f;
    const float StanceSettleSeconds = 0.5f;
    const float MaxStateWaitSeconds = 8f;

    [UnityTest, Timeout(180000)]
    public IEnumerator FemaleClipsKeepTheBodyFacingForward() => ClipsKeepTheBodyFacingForward(true);

    [UnityTest, Timeout(180000)]
    public IEnumerator MaleClipsKeepTheBodyFacingForward() => ClipsKeepTheBodyFacingForward(false);

    IEnumerator ClipsKeepTheBodyFacingForward(bool female)
    {
        var a = new Adventurer("FacingTester", Rank.C) { Class = AdventurerClass.Warrior, Gender = female ? Gender.Female : Gender.Male };
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        Time.captureDeltaTime = Dt;
        var problems = new System.Collections.Generic.List<string>();

        try
        {
            var figure = AdventurerFigure.Create(go.transform, a);
            figure.FaceNow(0f);
            figure.Tick(Dt, null, false);
            var body = go.GetComponentInChildren<HumanBody>();
            Transform hips = body.Bone("Hips"), chest = body.Bone("UpperChest"), head = body.Bone("Head");
            // The local axis that points along the facing in the procedural (rest-like) pose.
            Vector3 hipsAxis = Quaternion.Inverse(hips.rotation) * figure.Facing;
            Vector3 chestAxis = Quaternion.Inverse(chest.rotation) * figure.Facing;

            void Check(string what)
            {
                float hipsDeg = Vector3.Angle(Flat(hips.rotation * hipsAxis), figure.Facing);
                float chestDeg = Vector3.Angle(Flat(chest.rotation * chestAxis), figure.Facing);
                if (hipsDeg > MaxFacingDeg) problems.Add($"{what}: hips turned {hipsDeg:F0}°");
                if (chestDeg > MaxFacingDeg) problems.Add($"{what}: chest turned {chestDeg:F0}°");
                if (head.position.y <= hips.position.y) problems.Add($"{what}: head not above the hips");
            }
            IEnumerator Sample(string what, System.Action move = null)
            {
                int before = problems.Count;
                for (float t = 0f; t < SampleSeconds; t += Dt)
                {
                    move?.Invoke();
                    figure.Tick(Dt, null, false);
                    yield return null;
                    if (problems.Count == before) Check(what); // one report per sample run
                }
            }
            IEnumerator WaitFor(System.Func<bool> done, string what)
            {
                for (float t = 0f; t < MaxStateWaitSeconds && !done(); t += Dt)
                {
                    figure.Tick(Dt, null, false);
                    yield return null;
                }
                if (!done()) problems.Add($"{what}: never reached");
            }

            var stances = female ? FigureClips.FemaleStances : FigureClips.MaleStances;
            for (int i = 0; i < stances.Length; i++)
            {
                figure.SetStance(stances[i]);
                if (i == 0) yield return WaitFor(() => figure.Clips.State == FigureClips.ClipState.IdleLoop && figure.Clips.Weight >= 1f, stances[i]);
                else for (float t = 0f; t < StanceSettleSeconds; t += Dt) { figure.Tick(Dt, null, false); yield return null; }
                Assert.AreEqual(FigureClips.ClipState.IdleLoop, figure.Clips.State, $"{stances[i]} should loop.");
                yield return Sample(stances[i]);
            }

            for (float t = 0f; t < StanceSettleSeconds; t += Dt)
            {
                go.transform.position += Vector3.forward * (WalkSpeed * Dt);
                figure.Tick(Dt, null, false);
                yield return null;
            }
            Assert.Greater(figure.Clips.LocomotionWeight, MinMoveWeight, "Walking forward should play the walk clip.");
            yield return Sample("Walk", () => go.transform.position += Vector3.forward * (WalkSpeed * Dt));
            yield return WaitFor(() => figure.Clips.Weight <= 0f, "Stop after walking");

            figure.Sit();
            yield return WaitFor(() => figure.Clips.State == FigureClips.ClipState.SitLoop && figure.Clips.Weight >= 1f, "SitLoop");
            yield return Sample("SitLoop");
            figure.Stand(true);
            yield return WaitFor(() => figure.Clips.State == FigureClips.ClipState.None, "Stand up");

            figure.Dash(figure.Facing, DashSeconds);
            for (float t = 0f; t < DashSeconds; t += Dt)
            {
                figure.Tick(Dt, null, false);
                yield return null;
                if (figure.Clips.Weight >= MinMoveWeight) Check("Dash forward");
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(go);
        }
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.normalized;
    }

    // Front and side shots of the crossed-arms loops, for a person to look at (Logs/clip_check_*.png).
    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureCrossedArmsLoops()
    {
        var problems = new System.Collections.Generic.List<string>();
        var light = new GameObject("QA Clip Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(30f, -30f, 0f);
        Time.captureDeltaTime = Dt;
        try
        {
            foreach (bool female in new[] { true, false })
            {
                var a = new Adventurer("ShotTester", Rank.C) { Class = AdventurerClass.Warrior, Gender = female ? Gender.Female : Gender.Male };
                var go = new GameObject(a.Name);
                go.transform.position = Stage + Vector3.up;
                var figure = AdventurerFigure.Create(go.transform, a);
                figure.FaceNow(0f);
                string stance = female ? "Cruzada" : "Cruzado";
                figure.SetStance(stance);
                for (float t = 0f; t < MaxStateWaitSeconds && !(figure.Clips.State == FigureClips.ClipState.IdleLoop && figure.Clips.Weight >= 1f); t += Dt)
                {
                    figure.Tick(Dt, null, false);
                    yield return null;
                }
                Assert.AreEqual(FigureClips.ClipState.IdleLoop, figure.Clips.State, $"{stance} should loop.");
                var chest = go.GetComponentInChildren<HumanBody>().Bone("Spine").position + Vector3.up * 0.1f;
                string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs"));
                foreach (var (view, from) in new[] { ("front", chest + Vector3.forward * 2.6f), ("side", chest + Vector3.right * 2.6f) })
                {
                    string name = $"clip_check_{stance}_{view}";
                    var shot = HumanBodyGalleryTests.Shot(name, from, chest, 40f, 400, 500, problems);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), shot.EncodeToPNG());
                    Object.Destroy(shot);
                }
                Object.Destroy(go);
                yield return null;
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(light.gameObject);
        }
    }

    // Contact sheets of the walk and the run in the game's own pipeline (clips + procedural blend), for a person to look at:
    // one row of side frames and one of front frames per gait and sex (Logs/clip_check_<gait>_<m|f>.png).
    [UnityTest, Timeout(720000)]
    public IEnumerator CaptureWalkAndRunSheets()
    {
        const int Frames = 6;
        const float FrameStep = 0.09f, WarmUp = 1.6f;
        var problems = new System.Collections.Generic.List<string>();
        var light = new GameObject("QA Clip Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(30f, -30f, 0f);
        Time.captureDeltaTime = Dt;
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs"));
        try
        {
            var kits = new[]
            {
                ("mago", AdventurerClass.Sorcerer, WeaponFamily.Staff, (WeaponFamily?)null),
                ("arquero", AdventurerClass.Marksman, WeaponFamily.Bow, (WeaponFamily?)null),
                ("caballero", AdventurerClass.Knight, WeaponFamily.Sword, WeaponFamily.Shield),
                ("ladron", AdventurerClass.Thief, WeaponFamily.Dagger, WeaponFamily.Dagger),
                ("luchador", AdventurerClass.Brawler, WeaponFamily.Gauntlets, (WeaponFamily?)null),
            };
            // The three paces at the game's speeds (Core Gait): walk 1.4 for everyone, the base trot 4.4 and its run (no gear).
            var paces = new[] { ("caminar", GaitTuning.WalkSpeed, Gait.Walk), ("trote", GaitTuning.StandardSpeed, Gait.Trot),
                ("correr", GaitTuning.StandardSpeed * CombatTuning.RunFactorAtBody, Gait.Run) };
            var combos = new System.Collections.Generic.List<(string kit, AdventurerClass cls, WeaponFamily main, WeaponFamily? off, bool female, string gait, float speed, Gait pace)>();
            foreach (var (kit, cls, mainFamily, offFamily) in kits.Append(("sinarmas", AdventurerClass.Warrior, WeaponFamily.Sword, (WeaponFamily?)null)))
                foreach (bool female in new[] { false, true })
                    foreach (var (gait, speed, pace) in paces)
                        combos.Add((kit, cls, mainFamily, offFamily, female, gait, speed, pace));
            foreach (var (kit, cls, mainFamily, offFamily, female, gait, speed, pace) in combos)
            {
                var a = new Adventurer("ShotTester", Rank.C) { Class = cls, Gender = female ? Gender.Female : Gender.Male };
                if (cls == AdventurerClass.Knight) a.Plated(); // the kit it has always been measured in
                if (kit != "sinarmas") a.Equip(WeaponGenerator.Generate(mainFamily, 7), offFamily.HasValue ? WeaponGenerator.Generate(offFamily.Value, 9) : null);
                var go = new GameObject(a.Name);
                go.transform.position = Stage + Vector3.up;
                var figure = AdventurerFigure.Create(go.transform, a);
                figure.FaceNow(0f);
                figure.Pace = pace;
                var shots = new System.Collections.Generic.List<Texture2D>();
                float t = 0f, next = WarmUp;
                while (shots.Count < Frames * 2)
                {
                    go.transform.position += Vector3.forward * (speed * Dt);
                    figure.Tick(Dt, null, false);
                    yield return null;
                    t += Dt;
                    if (t < next) continue;
                    next += FrameStep;
                    var mid = go.transform.position + Vector3.up * 0.1f; // the figure's root sits at its hips: aim lower so the legs stay in frame
                    bool side = shots.Count < Frames;
                    var from = mid + (side ? Vector3.right * 4.4f : Vector3.forward * 4.4f);
                    shots.Add(HumanBodyGalleryTests.Shot($"clip_check_{kit}_{gait}_{(female ? "f" : "m")}_{shots.Count}", from, mid, 40f, 300, 420, problems));
                }
                var sheet = new Texture2D(300 * Frames, 420 * 2, TextureFormat.RGB24, false);
                for (int i = 0; i < shots.Count; i++)
                {
                    sheet.SetPixels(300 * (i % Frames), i < Frames ? 420 : 0, 300, 420, shots[i].GetPixels());
                    Object.Destroy(shots[i]);
                }
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"clip_check_{kit}_{gait}_{(female ? "f" : "m")}.png"), sheet.EncodeToPNG());
                Object.Destroy(sheet);
                Object.Destroy(go);
                yield return null;
            }
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(light.gameObject);
        }
    }

    float lastStandSeconds;

    IEnumerator WaitForNoneCoroutine(AdventurerFigure figure)
    {
        lastStandSeconds = 0f;
        int maxFrames = Mathf.RoundToInt(MaxStandWaitSeconds / Dt);
        for (int i = 0; i < maxFrames; i++)
        {
            figure.Tick(Dt, null, false);
            yield return null;
            lastStandSeconds += Dt;
            if (figure.Clips.State == FigureClips.ClipState.None) yield break;
        }
        Assert.Fail($"Figure did not return to None within {MaxStandWaitSeconds} s (stuck in {figure.Clips.State}).");
    }
}

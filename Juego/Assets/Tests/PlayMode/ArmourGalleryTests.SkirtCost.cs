using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// What the arm capsules on the skirts cost: SkirtCostWomen women in skirts walking, Cloth time per frame from the profiler's
// Cloth markers, with the leg capsules only (as before) and with legs, forearms and hands (as built). A report, no limit.
public partial class ArmourGalleryTests
{
    const int SkirtCostWomen = 10;
    const int SkirtCostFrames = 240;
    const float SkirtCostSpacing = 1.5f; // m between the women, side by side

    [UnityTest, Timeout(300000)]
    public IEnumerator CostOfSkirtArmColliders()
    {
        var cleanup = new List<Object>();
        var recorders = new List<(string name, ProfilerRecorder rec)>();
        Time.captureDeltaTime = SkirtFrameDt;
        float projectStep = Time.fixedDeltaTime;
        Time.fixedDeltaTime = SkirtFrameDt; // one physics step per frame, as GameSettings.ApplyScreen sets it
        try
        {
            BuildStageAndLights(cleanup);
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (var h in handles)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.Name.IndexOf("Cloth", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    recorders.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name, 1, ProfilerRecorderOptions.Default)));
            }
            var figures = new List<(Transform root, AdventurerFigure figure, Cloth cloth)>();
            int s = 1;
            for (int i = 0; i < SkirtCostWomen; i++)
            {
                var want = i % 2 == 0 ? HeavyArmour.Lower.ShortSkirt : HeavyArmour.Lower.LongSkirt;
                while (HeavyArmour.LowerFor(s, true) != want) s += 2;
                var rootGo = new GameObject($"Coste_{i}");
                rootGo.transform.SetPositionAndRotation(Stage + new Vector3(SkirtStartX, KnightRootHeight, (i - SkirtCostWomen / 2) * SkirtCostSpacing), Quaternion.Euler(0f, WalkInitialYaw, 0f));
                cleanup.Add(rootGo);
                var figure = AdventurerFigure.CreateStaff(rootGo.transform, Attire.Knight, s, "Caballera");
                s += 2;
                figures.Add((rootGo.transform, figure, rootGo.GetComponentInChildren<Cloth>()));
            }
            var report = new StringBuilder($"[SkirtCost] {SkirtCostWomen} women walking, {SkirtCostFrames} frames each; Cloth markers: ");
            foreach (var (name, _) in recorders) report.Append(name + "; ");
            var allCaps = new Dictionary<Cloth, CapsuleCollider[]>();
            foreach (var f in figures) if (f.cloth != null) allCaps[f.cloth] = f.cloth.capsuleColliders;
            for (int run = 0; run < 2; run++)
            {
                bool legsOnly = run == 0;
                foreach (var kv in allCaps)
                    kv.Key.capsuleColliders = legsOnly ? System.Array.FindAll(kv.Value, c => c.name.Contains("Thigh") || c.name.Contains("Shin")) : kv.Value;
                var sums = new double[recorders.Count];
                float frameMs = 0f;
                for (int frame = -30; frame < SkirtCostFrames; frame++)
                {
                    yield return null;
                    foreach (var f in figures)
                    {
                        f.root.position += Vector3.right * (WalkSpeed * Time.deltaTime);
                        f.figure.Tick(Time.deltaTime, null, false);
                    }
                    if (frame < 0) continue; // settle
                    frameMs += Time.unscaledDeltaTime * 1000f;
                    for (int r = 0; r < recorders.Count; r++) sums[r] += recorders[r].rec.LastValue;
                }
                report.Append($"\n  {(legsOnly ? "legs only (before)" : "legs, forearms and hands (after)")}: frame {frameMs / SkirtCostFrames:0.00} ms;");
                for (int r = 0; r < recorders.Count; r++)
                    if (sums[r] > 0) report.Append($" {recorders[r].name} {sums[r] / SkirtCostFrames / 1e6:0.000} ms;");
            }
            Debug.Log(report.ToString());
        }
        finally
        {
            foreach (var (_, rec) in recorders) rec.Dispose();
            Time.fixedDeltaTime = projectStep;
            Time.captureDeltaTime = 0f;
            CleanupObjects(cleanup);
        }
    }
}

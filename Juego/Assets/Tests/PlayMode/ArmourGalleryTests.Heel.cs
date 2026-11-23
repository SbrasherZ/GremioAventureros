using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The women's plate boots (grebas_f, a sabaton over a heeled shoe) with the heel pose (AdventurerFigure.SyncBones): every
// vertex of the boot and of the body's foot that follows the foot must stay where it is relative to the Foot bone while she
// walks and runs, as a guild figure (straight legs) and as a duelist (knees and ankles bend).
public partial class ArmourGalleryTests
{
    const float HeelRigidMax = 0.002f; // m: a foot vertex may drift this much relative to the Foot bone over the gait
    const float HeelGaitSeconds = 2f;
    const float HeelFootCamDistance = 0.9f, HeelFootCamUp = 0.15f, HeelShotFov = 18f;
    const int HeelWorst = 5; // worst vertices listed per piece
    const float HeelBelowAnkle = 0.03f; // m: vertices this far below the ankle joint (first frame) are the shoe, heel and sole: they must not drift
    const string ShoeMaterial = "cuero"; // the boot's leather: upper, heel block and sole (the steel is the greave and the sabaton)

    [UnityTest, Timeout(300000)]
    public IEnumerator FemaleHeelHoldsToFoot()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var report = new StringBuilder();
        var shots = new Texture2D[4];
        Time.captureDeltaTime = SkirtFrameDt;
        try
        {
            BuildStageAndLights(cleanup);
            var runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(runway.GetComponent<Collider>());
            runway.transform.position = Stage + new Vector3(RunwayStartX + RunwayLength * 0.5f, -FloorDropY * 2f, 0f);
            runway.transform.localScale = new Vector3(RunwayLength, FloorSizeY, RunwayWidth);
            cleanup.Add(runway);
            var mainCamGo = new GameObject("QA Main Camera") { tag = "MainCamera" };
            mainCamGo.AddComponent<Camera>().clearFlags = CameraClearFlags.Skybox;
            cleanup.Add(mainCamGo);
            new SkyPainter().Paint(new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized, MiddayFraction, AdventurersGuild.Core.Season.Spring,
                SkySeed, ClearCloudCover, ClearRainStrength, false, false, DefaultMoonPhase);

            int seed = FemaleSeedFor(HeavyArmour.Lower.Plate);
            for (int kind = 0; kind < 2; kind++)
            {
                bool duelist = kind == 1;
                var rootGo = new GameObject(duelist ? "Tacon_duelista" : "Tacon_gremio");
                rootGo.transform.SetPositionAndRotation(Stage + new Vector3(SkirtStartX, KnightRootHeight, 0f), Quaternion.Euler(0f, WalkInitialYaw, 0f));
                cleanup.Add(rootGo);
                var figure = duelist ? AdventurerFigure.CreateFighter(rootGo.transform, Attire.Knight, seed, null, null)
                    : AdventurerFigure.CreateStaff(rootGo.transform, Attire.Knight, seed, "Caballera");
                var body = rootGo.GetComponentInChildren<HumanBody>();
                var armour = rootGo.GetComponentInChildren<HeavyArmour>();
                if (body == null || !body.Female || armour == null) { problems.Add($"{rootGo.name}: no armoured woman"); continue; }
                SkinnedMeshRenderer boot = null;
                foreach (var r in armour.Renderers) if (r != null && r.name.StartsWith("grebas")) boot = r;
                if (boot == null) { problems.Add($"{rootGo.name}: no grebas piece"); continue; }
                var tracks = new[] { new FootTrack(boot, ShoeMaterial), new FootTrack(body.SkinRenderer, null) };
                var left = body.Bone("LeftLowerLeg");
                var right = body.Bone("RightLowerLeg");
                for (int phase = 0; phase < 2; phase++)
                {
                    float speed = phase == 0 ? WalkSpeed : SkirtRunSpeed, maxGap = 0f;
                    bool shot = false;
                    for (float t = 0f; t < HeelGaitSeconds; t += Time.deltaTime)
                    {
                        yield return null;
                        rootGo.transform.position += Vector3.right * (speed * Time.deltaTime);
                        figure.Tick(Time.deltaTime, null, false);
                        if (t < 0.3f) continue; // the gait gets going
                        foreach (var track in tracks) track.Add(body, rootGo.transform.forward);
                        float gap = Mathf.Abs(Vector3.Dot(left.position - right.position, Vector3.right));
                        if (!shot && t > 1f && gap >= SkirtMidStrideShare * maxGap && maxGap > 0f)
                        {
                            var foot = body.Bone(left.position.x > right.position.x ? "RightFoot" : "LeftFoot").position; // the back foot, on its toes
                            shots[kind * 2 + phase] = Shot($"tacon_{rootGo.name}_{phase}", foot + new Vector3(0f, HeelFootCamUp, -HeelFootCamDistance), foot, HeelShotFov, SkirtPanel, SkirtPanel, problems);
                            shot = true;
                        }
                        maxGap = Mathf.Max(maxGap, gap);
                    }
                }
                foreach (var track in tracks)
                {
                    report.AppendLine($"[Heel] {rootGo.name} {track.Summary()}");
                    if (track.Checked && track.Worst > HeelRigidMax) problems.Add($"{rootGo.name} {track.Name}: the shoe ({ShoeMaterial}) drifts up to {track.Worst * 1000f:0.0} mm against the foot over the gait (want <= {HeelRigidMax * 1000f:0} mm).");
                }
                Object.Destroy(rootGo);
                yield return null;
            }
            var sheet = Grid(shots, 2, 2);
            string sheetPath = Path.Combine(Folder, "unity_tacon_f.png");
            File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
            File.Copy(sheetPath, Path.Combine(GalleryFolder, "unity_tacon_f.png"), true);
            Object.Destroy(sheet);
            Debug.Log(report.ToString());
            Assert.IsEmpty(problems, string.Join("\n", problems) + "\n" + report);
        }
        finally
        {
            foreach (var s in shots) if (s != null) Object.Destroy(s);
            Time.captureDeltaTime = 0f;
            CleanupObjects(cleanup);
        }
    }

    // Every vertex of a renderer weighted to a lower leg, foot or toes, measured against a few vertices held wholly by the Foot
    // bone (spread over the foot): a part that follows the foot rigidly keeps its distances to them from the bind pose (the
    // T pose, no heel) through every frame. Drift: the largest change of any of those distances. Grouped by place (below the
    // ankle, behind it: the heel block; below, in front: the sole and toes) and by the bones it is weighted to.
    sealed class FootTrack
    {
        const int Anchors = 4;
        const float Behind = 0.01f; // m behind the ankle joint (along the body's facing) is the heel
        readonly SkinnedMeshRenderer smr;
        readonly List<int> verts = new List<int>();
        readonly List<int> sideOf = new List<int>(); // 0 Left, 1 Right
        readonly int[][] anchors = new int[2][];
        readonly float[][] bindDist;
        float[] drift, bindDrift; // change of the distances to the anchors since the first frame of the gait; since the bind pose
        float[][] firstDist;
        string[] place;
        readonly Mesh baked = new Mesh();
        readonly string[] material; // per mesh vertex: its submesh's material
        readonly string check; // the material whose vertices must not drift (null: a report)
        public string Name => smr.name;
        public bool Checked => check != null;
        public float Worst;

        public FootTrack(SkinnedMeshRenderer smr, string check)
        {
            this.smr = smr;
            this.check = check;
            var mesh = smr.sharedMesh;
            material = new string[mesh.vertexCount];
            var mats = smr.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount; s++)
                foreach (int t in mesh.GetTriangles(s)) material[t] = s < mats.Length && mats[s] != null ? mats[s].name.Split(' ')[0] : "?";
            var w = smr.sharedMesh.boneWeights;
            var bones = smr.bones;
            var bind = smr.sharedMesh.vertices;
            var held = new[] { new List<int>(), new List<int>() };
            for (int i = 0; i < w.Length; i++)
            {
                int side = -1;
                foreach (var (b, wt) in new[] { (w[i].boneIndex0, w[i].weight0), (w[i].boneIndex1, w[i].weight1), (w[i].boneIndex2, w[i].weight2), (w[i].boneIndex3, w[i].weight3) })
                    if (wt > 0f && bones[b] != null && (bones[b].name.EndsWith("Foot") || bones[b].name.EndsWith("Toes") || bones[b].name.EndsWith("LowerLeg")))
                        side = bones[b].name.StartsWith("Left") ? 0 : 1;
                if (side < 0) continue;
                verts.Add(i);
                sideOf.Add(side);
                var top = bones[w[i].boneIndex0];
                if (w[i].weight0 >= 0.999f && top != null && top.name.EndsWith("Foot")) held[side].Add(i);
            }
            for (int s = 0; s < 2; s++)
            {
                // Farthest-point picks over the foot-held vertices, in the bind pose.
                var pick = new List<int>();
                if (held[s].Count > 0) pick.Add(held[s][0]);
                while (pick.Count < Anchors && pick.Count < held[s].Count)
                {
                    int best = -1;
                    float bestD = -1f;
                    foreach (int c in held[s])
                    {
                        float d = float.PositiveInfinity;
                        foreach (int p in pick) d = Mathf.Min(d, (bind[c] - bind[p]).sqrMagnitude);
                        if (d > bestD) { bestD = d; best = c; }
                    }
                    pick.Add(best);
                }
                anchors[s] = pick.ToArray();
            }
            bindDist = new float[verts.Count][];
            for (int k = 0; k < verts.Count; k++)
            {
                var a = anchors[sideOf[k]];
                bindDist[k] = new float[a.Length];
                for (int j = 0; j < a.Length; j++) bindDist[k][j] = Vector3.Distance(bind[verts[k]], bind[a[j]]);
            }
        }

        public void Add(HumanBody body, Vector3 forward)
        {
            smr.BakeMesh(baked, true);
            var v = baked.vertices;
            var tr = smr.transform;
            Vector3 W(int i) => tr.position + tr.rotation * v[i];
            if (drift == null)
            {
                drift = new float[verts.Count];
                bindDrift = new float[verts.Count];
                firstDist = new float[verts.Count][];
                place = new string[verts.Count];
                var feet = new[] { body.Bone("LeftFoot").position, body.Bone("RightFoot").position };
                for (int k = 0; k < verts.Count; k++)
                {
                    var rel = W(verts[k]) - feet[sideOf[k]];
                    place[k] = rel.y > -HeelBelowAnkle ? "ankle and above" : Vector3.Dot(rel, forward) < -Behind ? "heel (below, behind the ankle)" : "sole and toes (below, ahead)";
                }
            }
            var anchorAt = new Vector3[2][];
            for (int s = 0; s < 2; s++)
            {
                anchorAt[s] = new Vector3[anchors[s].Length];
                for (int j = 0; j < anchors[s].Length; j++) anchorAt[s][j] = W(anchors[s][j]);
            }
            for (int k = 0; k < verts.Count; k++)
            {
                var p = W(verts[k]);
                var a = anchorAt[sideOf[k]];
                if (firstDist[k] == null) { firstDist[k] = new float[a.Length]; for (int j = 0; j < a.Length; j++) firstDist[k][j] = Vector3.Distance(p, a[j]); }
                for (int j = 0; j < a.Length; j++)
                {
                    float d = Vector3.Distance(p, a[j]);
                    drift[k] = Mathf.Max(drift[k], Mathf.Abs(d - firstDist[k][j]));
                    bindDrift[k] = Mathf.Max(bindDrift[k], Mathf.Abs(d - bindDist[k][j]));
                }
            }
        }

        public string Summary()
        {
            if (drift == null) return $"{Name}: not measured";
            var w = smr.sharedMesh.boneWeights;
            var bones = smr.bones;
            string Bones(BoneWeight bw)
            {
                var names = new SortedSet<string>();
                foreach (var (b, x) in new[] { (bw.boneIndex0, bw.weight0), (bw.boneIndex1, bw.weight1), (bw.boneIndex2, bw.weight2), (bw.boneIndex3, bw.weight3) })
                    if (x >= 0.05f && bones[b] != null) names.Add(bones[b].name.Replace("Left", "").Replace("Right", ""));
                return string.Join("+", names);
            }
            var groups = new SortedDictionary<string, (int n, int moving, float worst, float bind)>();
            var order = new List<int>();
            for (int k = 0; k < verts.Count; k++)
            {
                string key = $"{place[k]} / {material[verts[k]]} / {Bones(w[verts[k]])}";
                var cur = groups.TryGetValue(key, out var c) ? c : (0, 0, 0f, 0f);
                groups[key] = (cur.Item1 + 1, cur.Item2 + (drift[k] > HeelRigidMax ? 1 : 0), Mathf.Max(cur.Item3, drift[k]), Mathf.Max(cur.Item4, bindDrift[k]));
                // The boot's shaft (ankle and above) follows the shin inside the greave, and the instep leather in front of the ankle
                // blends Foot -> LowerLeg (femenina_piernas SHOE_RIGID_Z / SHOE_BLEND_Z): both bend with the ankle on purpose. The heel
                // block (all of it) and the rigid sole must hold to the foot.
                var bk = w[verts[k]];
                bool shin = false;
                foreach (var (b, x) in new[] { (bk.boneIndex0, bk.weight0), (bk.boneIndex1, bk.weight1), (bk.boneIndex2, bk.weight2), (bk.boneIndex3, bk.weight3) })
                    if (x > 0f && bones[b] != null && bones[b].name.EndsWith("LowerLeg")) shin = true;
                bool flexes = place[k] == "ankle and above" || (place[k].StartsWith("sole") && shin);
                if (check != null ? material[verts[k]] == null || !material[verts[k]].StartsWith(check) || flexes : place[k] == "ankle and above") continue;
                order.Add(k);
                Worst = Mathf.Max(Worst, drift[k]);
            }
            order.Sort((a, b) => drift[b].CompareTo(drift[a]));
            var sb = new StringBuilder($"{Name}: {(check != null ? $"{check} (heel block and rigid sole)" : "below the ankle")} drift max over the gait {Worst * 1000f:0.0} mm (anchors: {anchors[0].Length}+{anchors[1].Length} foot-held vertices); by place / bones (n, drifting over the gait > {HeelRigidMax * 1000f:0} mm, max over the gait, max against the bind pose):");
            foreach (var kv in groups) sb.Append($"\n    {kv.Key}: {kv.Value.n}, {kv.Value.moving}, {kv.Value.worst * 1000f:0.0} mm, {kv.Value.bind * 1000f:0.0} mm");
            for (int j = 0; j < Mathf.Min(HeelWorst, order.Count); j++)
            {
                int k = order[j];
                var bw = w[verts[k]];
                string Wt(int b, float x) => x > 0f ? $"{bones[b].name} {x:0.00} " : "";
                sb.Append($"\n    worst v{verts[k]} ({place[k]}) {drift[k] * 1000f:0.0} mm (bind {bindDrift[k] * 1000f:0.0} mm): {Wt(bw.boneIndex0, bw.weight0)}{Wt(bw.boneIndex1, bw.weight1)}{Wt(bw.boneIndex2, bw.weight2)}{Wt(bw.boneIndex3, bw.weight3)}");
            }
            return sb.ToString();
        }
    }
}

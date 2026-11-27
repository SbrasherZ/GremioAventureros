using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The women's plate kit (humano_f): what skin the leg plates leave bare around the knee, the Sit_L / Sit_R keys of the lower
// bodies driven by thigh flexion (HeavyArmour.DriveSitKeys), and the duel's guard with the elbows out (AdventurerFigure.ElbowsOut).
public partial class ArmourGalleryTests
{
    const float KneeReach = 0.15f; // skin within this of the knee joint (m) is checked for cover
    const float CoverRay = 0.08f; // a plate within this along the skin normal (m) covers that skin
    const float CoverRayLift = 0.003f; // rays start this far inside the skin (m): stockings hug it closer than that
    const float SectorDot = 0.5f; // skin normal against the facing: over this is front, under minus this is back
    const float FemaleSeatedArmSpread = 0.33f; // seated arms: ~18 deg from vertical, as the kit's arms (book 12)
    const float SitWeightMin = 0.9f; // seated: each Sit key at least this
    const float KneeWeightSeatedMin = 0.3f; // seated (~90 deg knees): Knee key at least this (0.41 at 90 of a 120 key)
    const float KneeWeightTol = 0.02f; // each Knee (and Elbow) key within this of HeavyArmour.KneeKeyWeight (ElbowKeyWeight)
    const float ElbowWeightGuardMin = 0.15f; // in guard the more bent elbow's key at least this (the arm bones are read); duel guard elbows bend ~57 deg = 0.18
    const float SitWeightWalkMax = 0.001f; // walking: the keys stay at 0
    const float SitWalkSeconds = 2f;
    const float ArmPokeDepth = 0.002f; // a breastplate vertex this far behind the nearest arm skin's normal is inside the arm (m)
    const float ArmDeep = 0.01f; // deeper than this: through the plate, not grazing it (m)
    const float ArmGridCell = 0.04f; // spatial hash cell for the nearest arm skin vertex (m)
    const int GuardSeedSearch = 400;
    const float GuardFaceDistance = 4f;
    static readonly float[] GuardOutSweep = { float.NaN, 10f, 15f, 20f, 30f }; // NaN first: the duel's own poses
    static readonly float[] GuardFlareSweep = { 0.5f, 1f, 2f, 4f }; // 0.5 first: the elbow as for everyone else
    const int GuardImprovement = 10; // the game's guard: at most a tenth of the duel poses' breastplate vertices in the arms (measured 1707 -> 103)
    static readonly EnemyState[] GuardStates = { EnemyState.Engage, EnemyState.Block, EnemyState.ParryStance };
    static readonly HeavyArmour.Lower[] AllLowers = { HeavyArmour.Lower.Plate, HeavyArmour.Lower.ShortSkirt, HeavyArmour.Lower.LongSkirt };
    static readonly Vector3 SitFrontCam = new Vector3(0f, 1.0f, 3.6f);
    static readonly Vector3 SitSideCam = new Vector3(-3.6f, 0.9f, 0.12f);
    static readonly Vector3 SitThreeQuarterCam = new Vector3(-2.2f, 1.3f, 3.0f);
    static readonly Vector3 SitLook = new Vector3(0f, 0.75f, 0.15f);
    static readonly Vector3 GuardFrontCam = new Vector3(0f, 1.3f, 2.6f);
    static readonly Vector3 GuardSideCam = new Vector3(-2.6f, 1.25f, 0.2f);
    static readonly Vector3 GuardThreeQuarterCam = new Vector3(-1.6f, 1.5f, 2.1f);
    static readonly Vector3 GuardLook = new Vector3(0f, 1.15f, 0f);

    static int FemaleSeedFor(HeavyArmour.Lower lower)
    {
        for (int s = 1; s < SkirtSeedSearch; s += 2)
            if (HeavyArmour.LowerFor(s, true) == lower) return s;
        return -1;
    }

    // Task: the skin patch behind the knee in the dash shots. Skin within KneeReach of each knee joint, ray along its normal
    // against the kit's plates (Cloth pieces left out): uncovered vertices by sector, standing and mid-stride. A report.
    [UnityTest, Timeout(300000)]
    public IEnumerator FemaleKneeSkinCover()
    {
        var cleanup = new List<Object>();
        var report = new StringBuilder();
        var problems = new List<string>();
        Time.captureDeltaTime = SkirtFrameDt;
        try
        {
            BuildStageAndLights(cleanup);
            foreach (var lower in AllLowers)
            {
                int seed = FemaleSeedFor(lower);
                var rootGo = new GameObject($"Rodilla_{lower}");
                rootGo.transform.SetPositionAndRotation(Stage + new Vector3(SkirtStartX, KnightRootHeight, 0f), Quaternion.Euler(0f, WalkInitialYaw, 0f));
                cleanup.Add(rootGo);
                var figure = AdventurerFigure.CreateStaff(rootGo.transform, Attire.Knight, seed, "Caballera");
                var body = rootGo.GetComponentInChildren<HumanBody>();
                var armour = rootGo.GetComponentInChildren<HeavyArmour>();
                if (body == null || !body.Female || armour == null) { problems.Add($"{lower}: no armoured woman"); continue; }
                for (int f = 0; f < 3; f++) { yield return null; figure.Tick(Time.deltaTime, null, false); }
                report.AppendLine($"[Knee] {lower} seed {seed} standing: {BareKneeSkin(body, armour, rootGo.transform)}");
                float t = 0f, best = 0f;
                string stride = "";
                while (t < 1.5f)
                {
                    yield return null;
                    t += Time.deltaTime;
                    rootGo.transform.position += Vector3.right * (WalkSpeed * Time.deltaTime);
                    figure.Tick(Time.deltaTime, null, false);
                    float gap = Mathf.Abs(Vector3.Dot(body.Bone("LeftLowerLeg").position - body.Bone("RightLowerLeg").position, Vector3.right));
                    if (t > 0.5f && gap > best) { best = gap; stride = BareKneeSkin(body, armour, rootGo.transform); }
                }
                report.AppendLine($"[Knee] {lower} mid-stride (knees {best * 100f:0} cm apart): {stride}");
                Object.Destroy(rootGo);
                yield return null;
            }
            Debug.Log(report.ToString());
            Assert.IsEmpty(problems, string.Join("\n", problems) + "\n" + report);
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            CleanupObjects(cleanup);
        }
    }

    // Uncovered skin around both knees: "bare back/side/front of N checked", and which bone the bare vertices follow.
    static string BareKneeSkin(HumanBody body, HeavyArmour armour, Transform facing)
    {
        var shells = new List<MeshCollider>();
        var names = new List<string>();
        foreach (var smr in armour.Renderers)
        {
            if (smr == null || smr.GetComponent<Cloth>() != null) continue;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var go = new GameObject("CoverShell") { layer = 2 };
            go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = baked;
            shells.Add(col);
            names.Add(smr.name);
        }
        Physics.SyncTransforms();
        bool backfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true; // single-layer cloth (the stockings) faces out: seen from the skin it is a back face
        var skin = body.SkinRenderer;
        var bakedSkin = new Mesh();
        skin.BakeMesh(bakedSkin, true);
        var sv = bakedSkin.vertices;
        var sn = bakedSkin.normals;
        var weights = skin.sharedMesh.boneWeights;
        var bones = skin.bones;
        var tr = skin.transform;
        var paintUvs = new List<Vector4>();
        skin.sharedMesh.GetUVs(3, paintUvs);
        bool hasStocking = body.HasStocking;
        float stockingTop = body.StockingTopLegPos;
        var knees = new[] { body.Bone("LeftLowerLeg").position, body.Bone("RightLowerLeg").position };
        int back = 0, side = 0, front = 0, total = 0, backTotal = 0;
        var byBone = new SortedDictionary<string, int>();
        float lowBack = float.PositiveInfinity, highBack = float.NegativeInfinity;
        for (int i = 0; i < sv.Length; i++)
        {
            string bone = bones[weights[i].boneIndex0].name;
            if (!bone.EndsWith("UpperLeg") && !bone.EndsWith("LowerLeg")) continue;
            var p = tr.position + tr.rotation * sv[i];
            var knee = knees[bone.StartsWith("Left") ? 0 : 1];
            if (Vector3.Distance(p, knee) > KneeReach) continue;
            var n = (tr.rotation * sn[i]).normalized;
            float dot = Vector3.Dot(n, facing.forward);
            total++;
            if (dot < -SectorDot) backTotal++;
            bool covered = false;
            // Behaviour change: short-skirt stockings are now painted in the skin shader rather than separate geometry,
            // so leg-zone skin (zone 3) below the stocking top counts as covered by the stocking.
            if (hasStocking && i < paintUvs.Count && Mathf.RoundToInt(paintUvs[i].x) == 3 && paintUvs[i].w < stockingTop)
                covered = true;
            if (!covered)
            {
                var ray = new Ray(p - n * CoverRayLift, n);
                foreach (var col in shells)
                    if (col.Raycast(ray, out _, CoverRay + CoverRayLift)) { covered = true; break; }
            }
            if (covered) continue;
            if (dot > SectorDot) front++;
            else if (dot < -SectorDot)
            {
                back++;
                float h = p.y - knee.y;
                lowBack = Mathf.Min(lowBack, h);
                highBack = Mathf.Max(highBack, h);
            }
            else side++;
            byBone[bone] = byBone.TryGetValue(bone, out int c) ? c + 1 : 1;
        }
        Physics.queriesHitBackfaces = backfaces;
        foreach (var col in shells)
        {
            Object.Destroy(col.sharedMesh);
            Object.Destroy(col.gameObject);
        }
        Object.Destroy(bakedSkin);
        var parts = new List<string>();
        foreach (var kv in byBone) parts.Add($"{kv.Key} {kv.Value}");
        string span = back > 0 ? $", bare back from {lowBack * 100f:0} to {highBack * 100f:0} cm about the knee joint" : "";
        return $"bare skin back {back}/{backTotal}, side {side}, front {front} of {total} within {KneeReach * 100f:0} cm of the knees{span}; by bone [{string.Join(", ", parts)}]; plates [{string.Join(", ", names)}]";
    }

    // Sit_L / Sit_R: seated (the gallery's seated pose on a bare woman) both keys near 1 and the plate faulds out of the thighs;
    // walking both 0. Saves unity_armadura_sentada_f.png: plate faulds, short skirt, long skirt (front, side, 3/4).
    [UnityTest, Timeout(300000)]
    public IEnumerator FemaleSitKeysFollowThighs()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var report = new StringBuilder();
        var shots = new Texture2D[9];
        Time.captureDeltaTime = SkirtFrameDt;
        try
        {
            BuildStageAndLights(cleanup);
            var mainCamGo = new GameObject("QA Main Camera") { tag = "MainCamera" };
            mainCamGo.AddComponent<Camera>().clearFlags = CameraClearFlags.Skybox;
            mainCamGo.transform.position = Stage + SitFrontCam;
            cleanup.Add(mainCamGo);
            new SkyPainter().Paint(new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized, MiddayFraction, Season.Spring,
                SkySeed, ClearCloudCover, ClearRainStrength, false, false, DefaultMoonPhase);

            for (int c = 0; c < AllLowers.Length; c++)
            {
                var lower = AllLowers[c];
                int seed = FemaleSeedFor(lower);
                string want = lower == HeavyArmour.Lower.Plate ? "faldar" : lower == HeavyArmour.Lower.ShortSkirt ? "falda_tela" : "falda_larga";

                // Walking: the keys stay at 0.
                var walker = new GameObject($"Caminante_{lower}");
                walker.transform.SetPositionAndRotation(Stage + new Vector3(SkirtStartX, KnightRootHeight, 0f), Quaternion.Euler(0f, WalkInitialYaw, 0f));
                cleanup.Add(walker);
                var figure = AdventurerFigure.CreateStaff(walker.transform, Attire.Knight, seed, "Caballera");
                var walkArmour = walker.GetComponentInChildren<HeavyArmour>();
                float maxWalk = 0f, maxFlex = 0f;
                for (float t = 0f; t < SitWalkSeconds; t += Time.deltaTime)
                {
                    yield return null;
                    walker.transform.position += Vector3.right * (SkirtRunSpeed * Time.deltaTime);
                    figure.Tick(Time.deltaTime, null, false);
                    walkArmour.DriveSitKeys();
                    maxFlex = Mathf.Max(maxFlex, walkArmour.ThighFlex(0), walkArmour.ThighFlex(1));
                    maxWalk = Mathf.Max(maxWalk, SitWeights(walkArmour, want).l, SitWeights(walkArmour, want).r);
                }
                report.AppendLine($"[Sit] {lower} running at {SkirtRunSpeed:0.0} m/s: thigh flex max {maxFlex:0.0} deg, Sit weight max {maxWalk:0.000}");
                if (lower != HeavyArmour.Lower.Plate && maxWalk > SitWeightWalkMax) problems.Add($"{lower}: Sit key at {maxWalk:0.000} while running (flex max {maxFlex:0.0}).");
                Object.Destroy(walker);
                yield return null;

                // Seated.
                var holder = new GameObject($"Sentada_{lower}");
                holder.transform.position = Stage;
                cleanup.Add(holder);
                var body = HumanBody.Create(holder.transform, true);
                var armour = HeavyArmour.Equip(body, seed);
                var skinMesh = body.SkinRenderer.sharedMesh;
                if (skinMesh.GetBlendShapeIndex("Sit_L") >= 0 || skinMesh.GetBlendShapeIndex("Sit_R") >= 0)
                    problems.Add("The body carries a Sit key: SyncShapes would overwrite the driven weight.");
                SkinnedMeshRenderer piece = null;
                foreach (var r in armour.Renderers) if (r != null && r.name.StartsWith(want)) piece = r;
                bool keyed = piece != null && piece.sharedMesh.GetBlendShapeIndex("Sit_L") >= 0 && piece.sharedMesh.GetBlendShapeIndex("Sit_R") >= 0;
                if (piece == null) { problems.Add($"{lower}: no {want} piece."); continue; }
                // Only the plate skirt variant (femenina_piernas falda_placas) and the cloth skirts are built with Sit keys;
                // the base faldar_f (belly plate and hip plates) is not.
                if (!keyed && lower != HeavyArmour.Lower.Plate) { problems.Add($"{lower}: {piece.name} has no Sit_L / Sit_R."); continue; }
                var topo = piece.GetComponent<Cloth>() != null ? BuildTopology(piece.GetComponent<Cloth>()) : null; // before any frame
                if (!keyed) report.AppendLine($"[Sit] {lower}: {piece.name} carries no Sit keys ({piece.sharedMesh.blendShapeCount} blend shapes)");
                int standingInside = piece.GetComponent<Cloth>() == null ? PieceInsideBody(piece, body.SkinRenderer, new Mesh()) : -1;
                armour.DriveSitKeys();
                var stand = SitWeights(armour, want);
                report.AppendLine($"[Sit] {lower} seed {seed} standing (T pose): flex L {armour.ThighFlex(0):0.0} R {armour.ThighFlex(1):0.0}, weights {stand.l:0.000}/{stand.r:0.000}");

                foreach (var side in new[] { "Left", "Right" })
                {
                    var upperArm = body.Bone(side + "UpperArm");
                    var lowerArm = body.Bone(side + "LowerArm");
                    var along = (lowerArm.position - upperArm.position).normalized;
                    var down = new Vector3(Mathf.Sign(along.x) * FemaleSeatedArmSpread, -1f, 0f).normalized;
                    upperArm.rotation = Quaternion.FromToRotation(along, down) * upperArm.rotation;
                }
                var lu = body.Bone("LeftUpperLeg"); var ru = body.Bone("RightUpperLeg");
                var ll = body.Bone("LeftLowerLeg"); var rl = body.Bone("RightLowerLeg");
                var lf = body.Bone("LeftFoot"); var rf = body.Bone("RightFoot");
                float hipY = lu.position.y - Stage.y, kneeY = ll.position.y - Stage.y;
                float seatHeight = Mathf.Max(MinSeatHeight, kneeY - SeatThighClearance);
                var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(seat.GetComponent<Collider>());
                seat.transform.position = Stage + new Vector3(0f, seatHeight * 0.5f, SeatBackOffsetZ);
                seat.transform.localScale = new Vector3(SeatWidthX, seatHeight, SeatDepthZ);
                seat.GetComponent<Renderer>().material.color = new Color(SeatColorR, SeatColorG, SeatColorB);
                cleanup.Add(seat);
                holder.transform.position = Stage + new Vector3(0f, -Mathf.Max(0f, hipY - kneeY), 0f);
                var (luR, llR) = PickSittingLegRotations(holder.transform, lu, ll, lf);
                var (ruR, rlR) = PickSittingLegRotations(holder.transform, ru, rl, rf);
                ApplySittingPose(lu, ru, ll, rl, luR, ruR, llR, rlR);
                armour.ResetCloth();
                for (float t = 0f; t < SitSettleSeconds; t += Time.deltaTime)
                {
                    ApplySittingPose(lu, ru, ll, rl, luR, ruR, llR, rlR);
                    yield return null;
                }
                armour.DriveSitKeys();
                var sat = SitWeights(armour, want);
                report.AppendLine($"[Sit] {lower} seated: flex L {armour.ThighFlex(0):0.0} R {armour.ThighFlex(1):0.0}, weights {sat.l:0.000}/{sat.r:0.000}");
                if (keyed && (sat.l < SitWeightMin || sat.r < SitWeightMin)) problems.Add($"{lower}: seated Sit weights {sat.l:0.00}/{sat.r:0.00} (want >= {SitWeightMin}).");
                // Knee_L / Knee_R on the knee cops follow the knee flexion (HeavyArmour.KneeKeyWeight): seated, knees at ~90 deg,
                // ~0.41 of a key made at 120 (it was near 1 while the key was made at 90, before 2026-11-26).
                SkinnedMeshRenderer knees = null;
                foreach (var r in armour.Renderers) if (r != null && r.name.StartsWith("rodilleras")) knees = r;
                int kneeL = knees != null ? knees.sharedMesh.GetBlendShapeIndex("Knee_L") : -1;
                int kneeR = knees != null ? knees.sharedMesh.GetBlendShapeIndex("Knee_R") : -1;
                if (kneeL < 0 || kneeR < 0) problems.Add($"{lower}: no rodilleras with Knee_L / Knee_R.");
                else
                {
                    float kl = knees.GetBlendShapeWeight(kneeL) / 100f, kr = knees.GetBlendShapeWeight(kneeR) / 100f;
                    report.AppendLine($"[Knee] {lower} seated: knee flex L {armour.KneeFlex(0):0.0} R {armour.KneeFlex(1):0.0}, weights {kl:0.000}/{kr:0.000}");
                    float wl = HeavyArmour.KneeKeyWeight(armour.KneeFlex(0)), wr = HeavyArmour.KneeKeyWeight(armour.KneeFlex(1));
                    if (wl < KneeWeightSeatedMin || Mathf.Abs(kl - wl) > KneeWeightTol || Mathf.Abs(kr - wr) > KneeWeightTol)
                        problems.Add($"{lower}: seated Knee weights {kl:0.00}/{kr:0.00} (want {wl:0.00}/{wr:0.00}, at least {KneeWeightSeatedMin}).");
                }

                var bakedSkin = new Mesh();
                cleanup.Add(bakedSkin);
                var cloth = piece.GetComponent<Cloth>();
                if (cloth == null && !keyed)
                    report.AppendLine($"[Sit] {lower} {piece.name} vertices inside the body seated (no keys): {PieceInsideBody(piece, body.SkinRenderer, bakedSkin)} of {piece.sharedMesh.vertexCount}; standing (T pose): {standingInside}");
                else if (cloth == null)
                {
                    int on = PieceInsideBody(piece, body.SkinRenderer, bakedSkin);
                    SetSit(piece, 0f);
                    int off = PieceInsideBody(piece, body.SkinRenderer, bakedSkin);
                    armour.DriveSitKeys();
                    report.AppendLine($"[Sit] {lower} {piece.name} vertices inside the body seated: keys driven {on}, keys at 0 {off} (of {piece.sharedMesh.vertexCount})");
                    if (on >= off) problems.Add($"{lower}: the Sit keys did not take the plates out of the body ({on} inside driven, {off} at 0).");
                }
                else
                {
                    // Seated long and short skirt: what the Sit keys ask for (the skinned target) against what Cloth makes of it, then
                    // the same seat without the leg capsules, without the backstop and with every vertex held to its target.
                    float seatTop = Stage.y + seatHeight;
                    { string line = $"[SitDiag] {lower} as built: {SeatedDiag(cloth, piece, topo, body, seatTop, bakedSkin, cleanup)}"; report.AppendLine(line); Debug.Log(line); }
                    var keepCaps = cloth.capsuleColliders;
                    var keepCoeffs = cloth.coefficients;
                    for (int variant = 0; variant < 3; variant++)
                    {
                        var co = (ClothSkinningCoefficient[])keepCoeffs.Clone();
                        if (variant == 0) cloth.capsuleColliders = new CapsuleCollider[0];
                        for (int i = 0; i < co.Length; i++)
                        {
                            if (variant == 1) co[i].collisionSphereDistance = BackstopOff;
                            if (variant == 2) co[i].maxDistance = Mathf.Min(co[i].maxDistance, HeldToTarget); // not 0: Unity refuses to pin a simulating cloth whole
                        }
                        cloth.coefficients = co;
                        for (float t = 0f; t < SitSettleSeconds; t += Time.deltaTime)
                        {
                            ApplySittingPose(lu, ru, ll, rl, luR, ruR, llR, rlR);
                            yield return null;
                        }
                        string name = variant == 0 ? "no leg capsules" : variant == 1 ? "no backstop" : "every vertex held to its target";
                        { string line = $"[SitDiag] {lower} {name}: {SeatedDiag(cloth, piece, topo, body, seatTop, bakedSkin, cleanup)}"; report.AppendLine(line); Debug.Log(line); }
                        cloth.capsuleColliders = keepCaps;
                        cloth.coefficients = keepCoeffs;
                    }
                    for (float t = 0f; t < SitSettleSeconds; t += Time.deltaTime)
                    {
                        ApplySittingPose(lu, ru, ll, rl, luR, ruR, llR, rlR);
                        yield return null;
                    }
                    var shaped = PinnedError(cloth, HandSkin(piece, true));
                    var bare = PinnedError(cloth, HandSkin(piece, false));
                    var rb = piece.rootBone;
                    var cv = cloth.vertices;
                    var world = new Vector3[cv.Length];
                    for (int i = 0; i < cv.Length; i++) world[i] = rb.position + rb.rotation * cv[i];
                    int poke = SkinThrough(world, body.SkinRenderer, bakedSkin);
                    // How far the Sit keys move the pinned (libre 0) and the free mesh vertices.
                    var mesh = piece.sharedMesh;
                    var delta = new Vector3[mesh.vertexCount];
                    var colors = mesh.colors;
                    float pinnedMove = 0f, freeMove = 0f;
                    foreach (var key in new[] { "Sit_L", "Sit_R" })
                    {
                        int k = mesh.GetBlendShapeIndex(key);
                        mesh.GetBlendShapeFrameVertices(k, mesh.GetBlendShapeFrameCount(k) - 1, delta, null, null);
                        for (int i = 0; i < delta.Length; i++)
                        {
                            bool pinned = i >= colors.Length || colors[i].r <= 0f;
                            if (pinned) pinnedMove = Mathf.Max(pinnedMove, delta[i].magnitude); else freeMove = Mathf.Max(freeMove, delta[i].magnitude);
                        }
                    }
                    // The same seat with the keys held at 0.
                    armour.enabled = false; // no LateUpdate driving
                    SetSit(piece, 0f);
                    for (float t = 0f; t < SitSettleSeconds; t += Time.deltaTime)
                    {
                        ApplySittingPose(lu, ru, ll, rl, luR, ruR, llR, rlR);
                        yield return null;
                    }
                    cv = cloth.vertices;
                    for (int i = 0; i < cv.Length; i++) world[i] = rb.position + rb.rotation * cv[i];
                    int pokeOff = SkinThrough(world, body.SkinRenderer, bakedSkin);
                    armour.enabled = true;
                    armour.DriveSitKeys();
                    for (float t = 0f; t < SitSettleSeconds; t += Time.deltaTime)
                    {
                        ApplySittingPose(lu, ru, ll, rl, luR, ruR, llR, rlR);
                        yield return null;
                    }
                    report.AppendLine($"[Sit] {lower} Cloth pinned vertices vs skinning with the Sit keys: median {shaped.median * 1000f:0.0} mm, worst {shaped.worst * 1000f:0.0} mm; without the keys: median {bare.median * 1000f:0.0} mm, worst {bare.worst * 1000f:0.0} mm; the keys move pinned vertices up to {pinnedMove * 1000f:0} mm, free ones up to {freeMove * 1000f:0} mm; Cloth vertices behind the skin seated: keys driven {poke}, keys at 0 {pokeOff} (of {cv.Length})");
                    if (poke >= pokeOff) problems.Add($"{lower}: seated, the Sit keys did not take the skirt off the thighs ({poke} behind the skin driven, {pokeOff} at 0).");
                }

                var look = Stage + SitLook;
                shots[c * 3 + 0] = Shot($"sentada_{lower}_frente", Stage + SitFrontCam, look, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                shots[c * 3 + 1] = Shot($"sentada_{lower}_perfil", Stage + SitSideCam, look, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                shots[c * 3 + 2] = Shot($"sentada_{lower}_tres_cuartos", Stage + SitThreeQuarterCam, look, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                Object.Destroy(holder);
                Object.Destroy(seat);
                yield return null;
            }

            var sheet = Grid(shots, 3, 3);
            string sheetPath = Path.Combine(Folder, "unity_armadura_sentada_f.png");
            File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
            File.Copy(sheetPath, Path.Combine(GalleryFolder, "unity_armadura_sentada_f.png"), true);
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

    const float HeldToTarget = 0.001f; // m: maxDistance for "every vertex held to its target"
    const float BackstopOff = 10f; // collisionSphereDistance (m): the backstop sphere this far behind is out of reach
    const float PileBehind = 0.12f; // cloth this far behind the Hips joint (m) and above the seat is the pile behind the hips
    const float ThighTopUp = 0.5f; // thigh skin whose normal has at least this much up is the top of the thigh (seated)
    const float ThighTopFrom = 0.15f, ThighTopTo = 0.95f; // ...between these shares of the hip-to-knee length
    const float CoverReach = 0.5f; // rays straight up from the thigh top this long (m)

    // A seated Cloth skirt against its target (the mesh skinned with its Sit keys by hand): how far the free particles are
    // from it (and past their maxDistance), skin through, inside the leg capsules (A), the pile behind the hips, the share of
    // the thigh tops covered seen from above, and whether the Sit keys carry normals.
    static string SeatedDiag(Cloth cloth, SkinnedMeshRenderer piece, ClothTopology topo, HumanBody body, float seatTop, Mesh bakedSkin, List<Object> cleanup)
    {
        var target = HandSkin(piece, true);
        var rb = piece.rootBone;
        var cv = cloth.vertices;
        var world = new Vector3[cv.Length];
        for (int i = 0; i < cv.Length; i++) world[i] = rb.position + rb.rotation * cv[i];
        var tgt = new Vector3[cv.Length];
        var has = new bool[cv.Length];
        for (int v = 0; v < topo.ParticleOf.Length; v++)
        {
            int p = topo.ParticleOf[v];
            if (p >= 0 && !has[p]) { tgt[p] = target[v]; has[p] = true; }
        }
        var coeffs = cloth.coefficients;
        int free = 0, over = 0;
        float sum = 0f, worstOver = 0f;
        for (int p = 0; p < cv.Length; p++)
        {
            if (!has[p] || coeffs[p].maxDistance <= 0f) continue;
            free++;
            float d = Vector3.Distance(world[p], tgt[p]);
            sum += d;
            if (d > coeffs[p].maxDistance + 0.01f) over++;
            worstOver = Mathf.Max(worstOver, d - coeffs[p].maxDistance);
        }
        var legs = new List<CapsuleCollider>();
        foreach (var c in cloth.capsuleColliders) if (c != null && (c.name.Contains("Thigh") || c.name.Contains("Shin"))) legs.Add(c);
        if (legs.Count == 0) foreach (var c in piece.transform.root.GetComponentsInChildren<CapsuleCollider>()) if (c.name.Contains("Thigh") || c.name.Contains("Shin")) legs.Add(c);
        CountInside(world, legs.ToArray(), out int aCloth, out int bCloth, out _);
        CountInside(tgt, legs.ToArray(), out int aTgt, out int bTgt, out _);
        var hips = body.Bone("Hips").position;
        var fwd = body.transform.forward;
        int Pile(Vector3[] pts) { int n = 0; foreach (var q in pts) if (Vector3.Dot(q - hips, fwd) < -PileBehind && q.y > seatTop) n++; return n; }
        // Thigh tops covered from above.
        body.SkinRenderer.BakeMesh(bakedSkin, true);
        var sv = bakedSkin.vertices;
        var sn = bakedSkin.normals;
        var weights = body.SkinRenderer.sharedMesh.boneWeights;
        var bones = body.SkinRenderer.bones;
        var tr = body.SkinRenderer.transform;
        var tops = new List<Vector3>();
        foreach (var side in new[] { "Left", "Right" })
        {
            var a = body.Bone(side + "UpperLeg").position;
            var b = body.Bone(side + "LowerLeg").position;
            for (int i = 0; i < sv.Length; i++)
            {
                if (bones[weights[i].boneIndex0].name != side + "UpperLeg") continue;
                var n = tr.rotation * sn[i];
                if (n.normalized.y < ThighTopUp) continue;
                var p = tr.position + tr.rotation * sv[i];
                SegmentDistance(p, a, b, out float u);
                if (u >= ThighTopFrom && u <= ThighTopTo) tops.Add(p);
            }
        }
        float Cover(Vector3[] pts)
        {
            var m = new Mesh { vertices = pts, triangles = topo.Tris };
            var go = new GameObject("CoverCloth") { layer = 2 };
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = m;
            Physics.SyncTransforms();
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            int hit = 0;
            foreach (var p in tops) if (col.Raycast(new Ray(p + Vector3.up * 0.003f, Vector3.up), out _, CoverReach)) hit++;
            Physics.queriesHitBackfaces = backfaces;
            Object.Destroy(go);
            Object.Destroy(m);
            return tops.Count > 0 ? (float)hit / tops.Count : float.NaN;
        }
        // Do the Sit keys move normals? (the backstop pushes along the skinned normals)
        var mesh = piece.sharedMesh;
        var dv = new Vector3[mesh.vertexCount];
        var dn = new Vector3[mesh.vertexCount];
        float normalMove = 0f;
        int k = mesh.GetBlendShapeIndex("Sit_L");
        if (k >= 0)
        {
            mesh.GetBlendShapeFrameVertices(k, mesh.GetBlendShapeFrameCount(k) - 1, dv, dn, null);
            foreach (var d in dn) normalMove = Mathf.Max(normalMove, d.magnitude);
        }
        return $"free particles {free}: mean {(free > 0 ? sum / free * 1000f : 0f):0} mm from the target, {over} more than 1 cm past their maxDistance (worst {worstOver * 1000f:0} mm past)"
            + $"; behind the skin cloth {SkinThrough(world, body.SkinRenderer, bakedSkin)} target {SkinThrough(tgt, body.SkinRenderer, bakedSkin)}"
            + $"; in the leg capsules (A) cloth {aCloth} target {aTgt}, in the real legs (B) cloth {bCloth} target {bTgt}"
            + $"; behind the hips above the seat cloth {Pile(world)} target {Pile(tgt)}"
            + $"; thigh tops covered from above cloth {Cover(world):P0} target {Cover(tgt):P0} ({tops.Count} skin vertices)"
            + $"; Sit_L normal deltas max {normalMove:0.00}; mesh normals {mesh.normals.Length}";
    }

    static (float l, float r) SitWeights(HeavyArmour armour, string piece)
    {
        foreach (var smr in armour.Renderers)
            if (smr != null && smr.name.StartsWith(piece))
            {
                int l = smr.sharedMesh.GetBlendShapeIndex("Sit_L"), r = smr.sharedMesh.GetBlendShapeIndex("Sit_R");
                return (l >= 0 ? smr.GetBlendShapeWeight(l) / 100f : -1f, r >= 0 ? smr.GetBlendShapeWeight(r) / 100f : -1f);
            }
        return (-1f, -1f);
    }

    static void SetSit(SkinnedMeshRenderer smr, float weight)
    {
        smr.SetBlendShapeWeight(smr.sharedMesh.GetBlendShapeIndex("Sit_L"), weight);
        smr.SetBlendShapeWeight(smr.sharedMesh.GetBlendShapeIndex("Sit_R"), weight);
    }

    // A rigid piece's vertices behind the body's skin (nearest skin vertex and its normal), as baked now.
    static int PieceInsideBody(SkinnedMeshRenderer piece, SkinnedMeshRenderer skin, Mesh bakedSkin)
    {
        var baked = new Mesh();
        piece.BakeMesh(baked, true);
        var v = baked.vertices;
        var world = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++) world[i] = piece.transform.position + piece.transform.rotation * v[i];
        Object.Destroy(baked);
        return SkinThrough(world, skin, bakedSkin);
    }

    // The duel's armoured woman (a Knight duelist, as ArenaBootstrap spawns her) in her guard poses: breastplate vertices inside
    // her bare arms, with the poses as GoblinBody sets them and turned out by AdventurerFigure.ElbowsOut to each angle of
    // GuardOutSweep and every elbow flare of GuardFlareSweep. Saves unity_guardia_caballera.png: ready, block, parry (front, side, 3/4).
    [UnityTest, Timeout(300000)]
    public IEnumerator FemaleGuardElbowsOut()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var report = new StringBuilder();
        var shots = new Texture2D[9];
        try
        {
            BuildStageAndLights(cleanup);
            var mainCamGo = new GameObject("QA Main Camera") { tag = "MainCamera" };
            mainCamGo.AddComponent<Camera>().clearFlags = CameraClearFlags.Skybox;
            mainCamGo.transform.position = Stage + GuardFrontCam;
            cleanup.Add(mainCamGo);
            new SkyPainter().Paint(new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized, MiddayFraction, Season.Spring,
                SkySeed, ClearCloudCover, ClearRainStrength, false, false, DefaultMoonPhase);

            // GoblinBody.Build draws the skin, the weapons' seed, then the figure's seed: an odd one is a woman.
            int specSeed = -1;
            for (int s = 1; s < GuardSeedSearch && specSeed < 0; s++)
            {
                var r = new System.Random(s);
                r.Next(4);
                r.Next();
                if ((r.Next() & 1) == 1) specSeed = s;
            }
            var holder = new GameObject("Duelista");
            holder.transform.position = Stage;
            cleanup.Add(holder);
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(AdventurerClass.Knight), Duelist = new Duelist { Class = AdventurerClass.Knight }, Seed = specSeed };
            var enemyBody = EnemyBody.Create(holder.transform, spec);
            var body = holder.GetComponentInChildren<HumanBody>();
            var figure = holder.GetComponentInChildren<AdventurerFigure>();
            var armour = holder.GetComponentInChildren<HeavyArmour>();
            if (body == null || !body.Female || armour == null || figure == null || !figure.FemaleKit)
            {
                Assert.Fail($"Spec seed {specSeed}: no armoured woman (body {body != null}, female {body != null && body.Female}, armour {armour != null}).");
                yield break;
            }
            SkinnedMeshRenderer peto = null;
            foreach (var r in armour.Renderers) if (r != null && r.name.StartsWith("peto_")) peto = r; // closed plate, half cup or corset, by bust
            var face = Stage + Vector3.forward * GuardFaceDistance;
            yield return null;

            var bakedSkin = new Mesh();
            var bakedPeto = new Mesh();
            cleanup.Add(bakedSkin);
            cleanup.Add(bakedPeto);
            figure.ArmOverride[0] = figure.ArmOverride[1] = null;
            figure.FaceNow(0f);
            report.AppendLine($"[Guard] arms down (no override): [{PetoInArms(body, peto, bakedSkin, bakedPeto).detail}]");
            // Every turn-out (GuardOut) and elbow flare: the total over the three poses; the game's pair is asserted below the
            // duel's own poses (GuardOut NaN, flare 0.5: the "before").
            float gameOut = figure.GuardOut, gameFlare = figure.ElbowFlare;
            var totals = new Dictionary<(float, float), int>();
            foreach (float g in GuardOutSweep)
                foreach (float f in GuardFlareSweep)
                {
                    figure.GuardOut = g;
                    figure.ElbowFlare = f;
                    int total = 0;
                    var line = new StringBuilder($"[Guard] out {(float.IsNaN(g) ? "as the duel sets it" : $">= {g:0}")}, elbow flare {f:0.0}:");
                    foreach (var state in GuardStates)
                    {
                        enemyBody.Pose(null, state, 0.5f, 0f, face);
                        var (right, left, detail) = PetoInArms(body, peto, bakedSkin, bakedPeto);
                        total += right + left;
                        line.Append($" | {state} R {right} L {left}");
                    }
                    totals[(g, f)] = total;
                    report.AppendLine($"{line} | total {total}");
                }
            figure.GuardOut = gameOut;
            figure.ElbowFlare = gameFlare;
            int before = totals[(float.NaN, GuardFlareSweep[0])], after = 0;
            for (int k = 0; k < GuardStates.Length; k++)
            {
                var state = GuardStates[k];
                enemyBody.Pose(null, state, 0.5f, 0f, face);
                yield return null; // the skin is skinned for rendering in the frame: shots taken before it show the last frame's pose
                var (right, left, detail) = PetoInArms(body, peto, bakedSkin, bakedPeto);
                after += right + left;
                report.AppendLine($"[Guard] game ({gameOut:0} deg out, flare {gameFlare:0.0}) {state}: arms R {figure.ArmOverride[0]} L {figure.ArmOverride[1]}; upper arm R {right} L {left} [{detail}]; bones {ArmDirections(body, holder.transform)}");
                // Elbow_L / Elbow_R on the elbow cops follow the elbow flexion (HeavyArmour.ElbowKeyWeight): the guard bends them.
                armour.DriveSitKeys();
                SkinnedMeshRenderer couters = null;
                foreach (var r in armour.Renderers) if (r != null && r.name.StartsWith("coderas")) couters = r;
                int elbowL = couters != null ? couters.sharedMesh.GetBlendShapeIndex("Elbow_L") : -1;
                int elbowR = couters != null ? couters.sharedMesh.GetBlendShapeIndex("Elbow_R") : -1;
                if (elbowL < 0 || elbowR < 0) problems.Add($"Guard {state}: no coderas with Elbow_L / Elbow_R.");
                else
                {
                    float el = couters.GetBlendShapeWeight(elbowL) / 100f, er = couters.GetBlendShapeWeight(elbowR) / 100f;
                    float xl = HeavyArmour.ElbowKeyWeight(armour.ElbowFlex(0)), xr = HeavyArmour.ElbowKeyWeight(armour.ElbowFlex(1));
                    report.AppendLine($"[Elbow] {state}: elbow flex L {armour.ElbowFlex(0):0.0} R {armour.ElbowFlex(1):0.0}, weights {el:0.000}/{er:0.000}");
                    if (Mathf.Abs(el - xl) > KneeWeightTol || Mathf.Abs(er - xr) > KneeWeightTol || Mathf.Max(xl, xr) < ElbowWeightGuardMin)
                        problems.Add($"Guard {state}: Elbow weights {el:0.00}/{er:0.00} (want {xl:0.00}/{xr:0.00}, the larger at least {ElbowWeightGuardMin}).");
                }
                shots[k * 3 + 0] = Shot($"guardia_{state}_frente", Stage + GuardFrontCam, Stage + GuardLook, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                shots[k * 3 + 1] = Shot($"guardia_{state}_perfil", Stage + GuardSideCam, Stage + GuardLook, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                shots[k * 3 + 2] = Shot($"guardia_{state}_tres_cuartos", Stage + GuardThreeQuarterCam, Stage + GuardLook, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
            }
            report.AppendLine($"[Guard] breastplate vertices inside the upper arms over the three poses: duel's poses {before}, game {after}");
            if (after * GuardImprovement > before) problems.Add($"Guard: {after} breastplate vertices inside the upper arms, against {before} with the duel's poses (want at most 1/{GuardImprovement}).");

            var sheet = Grid(shots, 3, 3);
            string sheetPath = Path.Combine(Folder, "unity_guardia_caballera.png");
            File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
            File.Copy(sheetPath, Path.Combine(GalleryFolder, "unity_guardia_caballera.png"), true);
            Object.Destroy(sheet);
            Debug.Log(report.ToString());
            Assert.IsEmpty(problems, string.Join("\n", problems) + "\n" + report);
        }
        finally
        {
            foreach (var s in shots) if (s != null) Object.Destroy(s);
            CleanupObjects(cleanup);
        }
    }

    // The duel's armoured knights, a woman and a man, in ready, block and parry: no skin of the shield hand (hand and fingers)
    // in or in front of the shield's board (AdventurerFigure.PlaceShield). The forearm and its plates are reported.
    // Saves unity_guardia_caballero.png (the man; the woman's sheet is FemaleGuardElbowsOut's).
    [UnityTest, Timeout(300000)]
    public IEnumerator ShieldHandBehindBoard()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var report = new StringBuilder();
        var shots = new Texture2D[9];
        var hands = new Texture2D[6];
        try
        {
            BuildStageAndLights(cleanup);
            var mainCamGo = new GameObject("QA Main Camera") { tag = "MainCamera" };
            mainCamGo.AddComponent<Camera>().clearFlags = CameraClearFlags.Skybox;
            mainCamGo.transform.position = Stage + GuardFrontCam;
            cleanup.Add(mainCamGo);
            new SkyPainter().Paint(new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized, MiddayFraction, Season.Spring,
                SkySeed, ClearCloudCover, ClearRainStrength, false, false, DefaultMoonPhase);
            var face = Stage + Vector3.forward * GuardFaceDistance;
            var bakedSkin = new Mesh();
            cleanup.Add(bakedSkin);
            foreach (bool female in new[] { true, false })
            {
                // GoblinBody.Build draws the skin, the weapons' seed, then the figure's seed: odd is a woman.
                int specSeed = -1;
                for (int s = 1; s < GuardSeedSearch && specSeed < 0; s++)
                {
                    var r = new System.Random(s);
                    r.Next(4);
                    r.Next();
                    if (((r.Next() & 1) == 1) == female) specSeed = s;
                }
                var holder = new GameObject(female ? "Duelista" : "Duelista_hombre");
                holder.transform.position = Stage;
                cleanup.Add(holder);
                var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(AdventurerClass.Knight), Duelist = new Duelist { Class = AdventurerClass.Knight }, Seed = specSeed };
                var enemyBody = EnemyBody.Create(holder.transform, spec);
                var body = holder.GetComponentInChildren<HumanBody>();
                var figure = holder.GetComponentInChildren<AdventurerFigure>();
                if (body == null || body.Female != female || figure == null || holder.GetComponentInChildren<HeavyArmour>() == null)
                {
                    problems.Add($"Spec seed {specSeed}: no armoured {(female ? "woman" : "man")}.");
                    continue;
                }
                yield return null;
                for (int k = 0; k < GuardStates.Length; k++)
                {
                    var state = GuardStates[k];
                    enemyBody.Pose(null, state, 0.5f, 0f, face);
                    yield return null; // the skin is skinned for rendering in the frame: shots taken before it show the last frame's pose
                    var c = HandThroughShield(body, figure, bakedSkin);
                    report.AppendLine($"[Shield] {(female ? "woman" : "man")} seed {specSeed} {state}: hand skin in front of the board {c.handFront}, inside it {c.handInside} (of {c.hand}); forearm skin and plates in front {c.foreFront}, inside {c.foreInside} (of {c.fore}); hand children [{HandChildren(figure)}]");
                    if (c.hand == 0) problems.Add($"{(female ? "Woman" : "Man")} {state}: no shield or no hand skin found.");
                    if (c.handFront + c.handInside > 0) problems.Add($"{(female ? "Woman" : "Man")} {state}: {c.handFront} hand vertices in front of the shield board, {c.handInside} inside it.");
                    float bendR = FistBend(body, "Right"), bendL = FistBend(body, "Left");
                    report.AppendLine($"[Fist] {(female ? "woman" : "man")} {state}: finger bend (hand to proximal to intermediate, mean of four) mace hand {bendR:0} deg, shield hand {bendL:0} deg; mace grip: distal joints {MaceGrip(body, figure)} from the handle axis");
                    if (bendR < FistBendMin || bendL < FistBendMin) problems.Add($"{(female ? "Woman" : "Man")} {state}: open hand (finger bend R {bendR:0} L {bendL:0} deg, want >= {FistBendMin}).");
                    if (female)
                    {
                        var rh = body.Bone("RightHand").position;
                        var lh = body.Bone("LeftHand").position;
                        hands[k * 2 + 0] = Shot($"mano_derecha_{state}", rh + new Vector3(HandCamSide, HandCamUp, HandCamFront), rh, HandShotFov, SkirtPanel, SkirtPanel, problems);
                        hands[k * 2 + 1] = Shot($"mano_izquierda_{state}", lh + new Vector3(-HandCamSide, HandCamUp, -HandCamFront), lh, HandShotFov, SkirtPanel, SkirtPanel, problems);
                    }
                    if (!female)
                    {
                        shots[k * 3 + 0] = Shot($"guardia_hombre_{state}_frente", Stage + GuardFrontCam, Stage + GuardLook, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                        shots[k * 3 + 1] = Shot($"guardia_hombre_{state}_perfil", Stage + GuardSideCam, Stage + GuardLook, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                        shots[k * 3 + 2] = Shot($"guardia_hombre_{state}_tres_cuartos", Stage + GuardThreeQuarterCam, Stage + GuardLook, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
                    }
                }
                Object.Destroy(holder);
                yield return null;
            }
            var sheet = Grid(shots, 3, 3);
            var handSheet = Grid(hands, 2, 3);
            File.WriteAllBytes(Path.Combine(Folder, "unity_manos_guardia.png"), handSheet.EncodeToPNG());
            File.Copy(Path.Combine(Folder, "unity_manos_guardia.png"), Path.Combine(GalleryFolder, "unity_manos_guardia.png"), true);
            Object.Destroy(handSheet);
            string sheetPath = Path.Combine(Folder, "unity_guardia_caballero.png");
            File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
            File.Copy(sheetPath, Path.Combine(GalleryFolder, "unity_guardia_caballero.png"), true);
            Object.Destroy(sheet);
            Debug.Log(report.ToString());
            Assert.IsEmpty(problems, string.Join("\n", problems) + "\n" + report);
        }
        finally
        {
            foreach (var s in shots) if (s != null) Object.Destroy(s);
            foreach (var s in hands) if (s != null) Object.Destroy(s);
            CleanupObjects(cleanup);
        }
    }

    const float FistBendMin = 110f; // deg: open VRoid fingers bend ~0-20 deg; FistCurl 65 + 80 gives ~145

    // How far a hand is closed: per finger (index to little) the angle from the hand to the proximal phalanx plus from it to the
    // intermediate one, by joint positions; the mean of the four.
    static float FistBend(HumanBody body, string side)
    {
        var hand = body.Bone(side + "Hand").position;
        float sum = 0f;
        int n = 0;
        foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
        {
            var p = body.Bone(side + f + "Proximal"); var i = body.Bone(side + f + "Intermediate"); var d = body.Bone(side + f + "Distal");
            if (p == null || i == null || d == null) continue;
            sum += Vector3.Angle(p.position - hand, i.position - p.position) + Vector3.Angle(i.position - p.position, d.position - i.position);
            n++;
        }
        return n > 0 ? sum / n : 0f;
    }

    // The mace in the right hand: its handle is the model's own up axis (WeaponModel builds the shaft on it);
    // the four distal finger joints' distances from that line (mm), a closed fist wraps it.
    static string MaceGrip(HumanBody body, AdventurerFigure figure)
    {
        Transform weapon = null;
        float biggest = 0f; // the mace: the biggest model in the hand
        foreach (Transform c in figure.Hand(0))
            foreach (var r in c.GetComponentsInChildren<Renderer>())
                if (r.bounds.size.magnitude > biggest) { biggest = r.bounds.size.magnitude; weapon = c; }
        if (weapon == null) return "no weapon";
        var parts = new List<string>();
        var fist = Vector3.zero;
        int n = 0;
        foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
        {
            var d = body.Bone("Right" + f + "Distal");
            if (d != null) parts.Add($"{Vector3.Cross(d.position - weapon.position, weapon.up).magnitude * 1000f:0}");
            foreach (var j in new[] { "Proximal", "Intermediate", "Distal" }) { var b = body.Bone("Right" + f + j); if (b != null) { fist += b.position; n++; } }
        }
        float along = n > 0 ? Vector3.Dot(fist / n - weapon.position, weapon.up) : float.NaN;
        float bottom = float.PositiveInfinity;
        foreach (var mf in weapon.GetComponentsInChildren<MeshFilter>())
            foreach (var v in mf.sharedMesh.vertices) bottom = Mathf.Min(bottom, Vector3.Dot(mf.transform.TransformPoint(v) - weapon.position, weapon.up));
        return string.Join("/", parts) + $" mm; the fist's middle {along * 1000f:0} mm along the shaft from the model's origin, its butt at {bottom * 1000f:0} mm (WeaponModel Haft: leather grip from butt + 40 mm, GripLength long)";
    }

    const float HandCamSide = 0.3f, HandCamUp = 0.12f, HandCamFront = 0.3f, HandShotFov = 30f; // close-ups of the woman's fists (unity_manos_guardia.png)
    static readonly SortedDictionary<string, int> ShieldOthers = new SortedDictionary<string, int>(); // other skin in or before the board, by bone
    static string ShieldName = "";

    static string HandChildren(AdventurerFigure figure)
    {
        var names = new List<string> { $"measured against {ShieldName}" };
        foreach (var kv in ShieldOthers) names.Add($"other skin in or before the board: {kv.Key} {kv.Value}");
        foreach (Transform c in figure.Hand(1)) names.Add($"{c.name} {(c.gameObject.activeInHierarchy ? "on" : "off")} {c.GetComponentsInChildren<Renderer>().Length} renderers");
        return string.Join(", ", names);
    }

    const float BoardFrontZ = -0.012f; // the shield's face, in its own space (m; WeaponModel Shield: the front is -z)
    const float BoardBackZ = 0.016f;   // the back of its rim (m)
    const float BoardRay = 0.1f;       // rays through the board's thickness this long (m)

    // Left-hand skin (hand and fingers) and forearm skin and plates against the shield in the left hand: in front of the board's face
    // with the board behind them (a ray toward its back hits it), or within its thickness and outline.
    static (int handFront, int handInside, int hand, int foreFront, int foreInside, int fore) HandThroughShield(HumanBody body, AdventurerFigure figure, Mesh baked)
    {
        Transform shield = null;
        float biggest = 0f; // the shield: the biggest model in the hand (the outfit's own hand pieces hang there too)
        foreach (Transform c in figure.Hand(1))
            foreach (var r in c.GetComponentsInChildren<Renderer>())
                if (r.bounds.size.magnitude > biggest) { biggest = r.bounds.size.magnitude; shield = c; }
        ShieldOthers.Clear();
        if (shield == null) return (0, 0, 0, 0, 0, 0);
        ShieldName = $"{shield.name} ({biggest:0.00} m)";
        var cols = new List<MeshCollider>();
        foreach (var f in shield.GetComponentsInChildren<MeshFilter>())
        {
            var go = new GameObject("ShieldShell") { layer = 2 };
            go.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation);
            go.transform.localScale = f.transform.lossyScale;
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = f.sharedMesh;
            cols.Add(col);
        }
        Physics.SyncTransforms();
        bool backfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        bool Hits(Ray ray, float length) { foreach (var col in cols) if (col.Raycast(ray, out _, length)) return true; return false; }
        int handFront = 0, handInside = 0, hand = 0, foreFront = 0, foreInside = 0, fore = 0;
        string[] handParts = { "LeftHand", "LeftThumb", "LeftIndex", "LeftMiddle", "LeftRing", "LeftLittle" };
        var renderers = new List<SkinnedMeshRenderer> { body.SkinRenderer };
        var armour = body.GetComponent<HeavyArmour>();
        if (armour != null) foreach (var r in armour.Renderers) if (r != null && r.GetComponent<Cloth>() == null) renderers.Add(r);
        foreach (var smr in renderers)
        {
            bool skin = smr == body.SkinRenderer;
            smr.BakeMesh(baked, true);
            var v = baked.vertices;
            var weights = smr.sharedMesh.boneWeights;
            var bones = smr.bones;
            var tr = smr.transform;
            for (int i = 0; i < v.Length && i < weights.Length; i++)
            {
                var bone = bones[weights[i].boneIndex0];
                if (bone == null) continue;
                bool isHand = skin && System.Array.Exists(handParts, h => bone.name.StartsWith(h));
                bool isFore = bone.name == "LeftLowerArm";
                if (!isHand && !isFore && !skin) continue;
                if (isHand) hand++; else if (isFore) fore++;
                var p = tr.position + tr.rotation * v[i];
                var local = shield.InverseTransformPoint(p);
                bool front = local.z < BoardFrontZ, inside = !front && local.z <= BoardBackZ;
                if (!front && !inside) continue;
                var back = shield.forward; // toward the board's back
                bool hit = front ? Hits(new Ray(p, back), BoardBackZ - local.z + 0.01f) : Hits(new Ray(p - back * BoardRay * 0.5f, back), BoardRay);
                if (!hit) continue;
                if (!isHand && !isFore) { ShieldOthers[bone.name] = ShieldOthers.TryGetValue(bone.name, out int o) ? o + 1 : 1; continue; }
                if (isHand) { if (front) handFront++; else handInside++; }
                else { if (front) foreFront++; else foreInside++; }
            }
        }
        Physics.queriesHitBackfaces = backfaces;
        foreach (var col in cols) Object.Destroy(col.gameObject);
        return (handFront, handInside, hand, foreFront, foreInside, fore);
    }

    // Each arm's segments in the figure's frame: elevation above horizontal, and how far forward / out (deg) they point.
    static string ArmDirections(HumanBody body, Transform frame)
    {
        var parts = new List<string>();
        foreach (var side in new[] { "Right", "Left" })
        {
            float outSign = side == "Right" ? 1f : -1f;
            string Seg(string a, string b)
            {
                var d = frame.InverseTransformDirection(body.Bone(b).position - body.Bone(a).position).normalized;
                return $"up {Mathf.Asin(d.y) * Mathf.Rad2Deg:0} fwd {Mathf.Asin(d.z) * Mathf.Rad2Deg:0} out {Mathf.Asin(d.x * outSign) * Mathf.Rad2Deg:0}";
            }
            parts.Add($"{side} upper ({Seg(side + "UpperArm", side + "LowerArm")}) fore ({Seg(side + "LowerArm", side + "Hand")})");
        }
        return string.Join("; ", parts);
    }

    // Breastplate vertices inside each bare arm: behind the nearest arm skin vertex's normal. (right, left) count those whose
    // nearest arm vertex follows the upper arm and lies past ShoulderSkip from its joint (the bare arm on the bust, not the
    // shoulder under the pauldron); detail splits every hit by side and part (upper arm near the joint / beyond, forearm, hand).
    const float ShoulderSkip = 0.08f;
    static (int right, int left, string detail) PetoInArms(HumanBody body, SkinnedMeshRenderer peto, Mesh bakedSkin, Mesh bakedPeto)
    {
        var skin = body.SkinRenderer;
        skin.BakeMesh(bakedSkin, true);
        var sv = bakedSkin.vertices;
        var sn = bakedSkin.normals;
        var weights = skin.sharedMesh.boneWeights;
        var bones = skin.bones;
        var tr = skin.transform;
        var grid = new Dictionary<Vector3Int, List<int>>();
        var pos = new Vector3[sv.Length];
        var part = new string[sv.Length];
        Vector3Int Cell(Vector3 p) => new Vector3Int(Mathf.FloorToInt(p.x / ArmGridCell), Mathf.FloorToInt(p.y / ArmGridCell), Mathf.FloorToInt(p.z / ArmGridCell));
        string[] hand = { "Hand", "Thumb", "Index", "Middle", "Ring", "Little" };
        var shoulders = new[] { body.Bone("RightUpperArm").position, body.Bone("LeftUpperArm").position };
        for (int i = 0; i < sv.Length; i++)
        {
            string bone = bones[weights[i].boneIndex0].name;
            string kind = bone.Contains("UpperArm") ? "upper" : bone.Contains("LowerArm") ? "fore" : null;
            if (kind == null) foreach (var h in hand) if (bone.Contains(h)) { kind = "hand"; break; }
            if (kind == null) continue;
            pos[i] = tr.position + tr.rotation * sv[i];
            bool rightArm = bone.StartsWith("Right");
            if (kind == "upper") kind = Vector3.Distance(pos[i], shoulders[rightArm ? 0 : 1]) > ShoulderSkip ? "upper" : "shoulder";
            part[i] = (rightArm ? "R " : "L ") + kind;
            var c = Cell(pos[i]);
            if (!grid.TryGetValue(c, out var list)) grid[c] = list = new List<int>();
            list.Add(i);
        }
        peto.BakeMesh(bakedPeto, true);
        var pv = bakedPeto.vertices;
        var counts = new SortedDictionary<string, int>();
        foreach (var v in pv)
        {
            var p = peto.transform.position + peto.transform.rotation * v;
            var c = Cell(p);
            int best = -1;
            float bestD = float.PositiveInfinity;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                        if (grid.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out var list))
                            foreach (int i in list)
                            {
                                float d = (pos[i] - p).sqrMagnitude;
                                if (d < bestD) { bestD = d; best = i; }
                            }
            float depth = best < 0 ? 0f : -Vector3.Dot(p - pos[best], tr.rotation * sn[best]);
            if (depth <= ArmPokeDepth) continue;
            counts[part[best]] = counts.TryGetValue(part[best], out int n) ? n + 1 : 1;
            if (depth > ArmDeep) counts[part[best] + " >1cm"] = counts.TryGetValue(part[best] + " >1cm", out int m) ? m + 1 : 1;
        }
        var parts = new List<string>();
        foreach (var kv in counts) parts.Add($"{kv.Key} {kv.Value}");
        counts.TryGetValue("R upper", out int right);
        counts.TryGetValue("L upper", out int left);
        return (right, left, string.Join(", ", parts));
    }
}

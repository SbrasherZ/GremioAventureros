using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Verifies painted stockings on HumanBody: baked UV5 stretch masks, per-frame joint drive weights,
// bind-pose top height conversion, thigh-thickness band dent scaling, opaque coverage and gallery shots.
public class StockingTests
{
    const float StageHeightY = 400f; // elevated stage height in metres above the world
    const float FloorDropY = 0.01f; // half-thickness drop so the floor cube top sits at StageHeightY
    const float FloorSizeX = 8f; // stage floor width in metres
    const float FloorSizeY = 0.02f; // stage floor thickness in metres
    const float FloorSizeZ = 8f; // stage floor depth in metres
    const float FloorColorR = 0.42f; // neutral warm grey floor red channel
    const float FloorColorG = 0.40f; // neutral warm grey floor green channel
    const float FloorColorB = 0.38f; // neutral warm grey floor blue channel

    const float KeyLightIntensity = 1.0f; // directional key light intensity
    const float KeyLightPitch = 38f; // key light pitch angle in degrees
    const float KeyLightYaw = 25f; // key light yaw angle in degrees
    const float FillLightIntensity = 0.45f; // directional fill light intensity
    const float FillLightPitch = 22f; // fill light pitch angle in degrees
    const float FillLightYaw = 155f; // fill light yaw angle in degrees

    const float TestStockingTop = HeavyArmour.ShortSkirtStockingTop; // 0.725 m bind height above floor
    const float StockingColorR = 0.075f; // charcoal stocking red channel
    const float StockingColorG = 0.075f; // charcoal stocking green channel
    const float StockingColorB = 0.085f; // charcoal stocking blue channel

    const float KneeCheckRadius = 0.10f; // metres around the knee bind joint inspected for UV5 stretch
    const float KneeSectorDot = 0.5f; // normal dot threshold for front (> +dot) and back (< -dot) of knee
    const float MinFrontKneeStretch = 0.5f; // minimum expected peak UV5.x stretch on the front of each knee
    const float ZeroUvTolerance = 1e-6f; // tolerance for zero UV5 on arms and head

    const float PoseSignProbeDeg = 5f; // small probe angle used to pick geometric rotation sign (deg)
    const float KneeNinetyDeg = 90f; // right-angle knee bend test pose (deg)
    const float KneeSeizaDeg = 150f; // seiza knee bend test pose (deg)
    const float DriveNinetyTolerance = 0.05f; // allowed error around 1.0 at 90 deg knee flexion
    const float DriveExactTolerance = 0.01f; // allowed error at 0 deg and capped seiza drive
    const float TopHeightTolerance = 0.002f; // 2 mm allowed error on bind-pose height conversion

    const int ThighsNeutralSlider = 50; // creator slider value for Thighs_Thick = 0
    const int ThighsThickSlider = 100; // creator slider value for Thighs_Thick = 100
    const float BlendShapeFull = 100f; // Unity blend shape weight for full thickness

    const int OpaqueCaptureWidth = 400; // width of the opaque-coverage check render
    const int OpaqueCaptureHeight = 500; // height of the opaque-coverage check render
    const float OpaqueCamDist = 1.05f; // camera distance in front of the legs (m)
    const float OpaqueCamLookY = 0.38f; // vertical aim point below the stocking band (m)
    const float OpaqueCamFov = 30f; // field of view framing ankle to mid-thigh below the band (deg)
    const float BandScanMargin = 0.02f; // safety margin below the band bottom when scanning pixels (m)
    const byte SkinMinR = 130; // minimum red byte of lit or shaded base skin
    const int SkinMinRedBlueDiff = 25; // minimum R - B byte spread of warm peach skin
    const int MinBareSkinPixels = 100; // minimum skin pixels expected when bare to prove detector works

    const int GalleryPanelWidth = 512; // width of each gallery panel in pixels
    const int GalleryPanelHeight = 640; // height of each gallery panel in pixels
    const float KneeShotDist = 1.15f; // front camera distance for knee stretch gallery panels (m)
    const float KneeShotFov = 32f; // vertical FOV for knee stretch gallery panels (deg)
    const float KneeShotLiftY = 0.06f; // slight camera lift for bent-knee front view (m)
    const float SitHipDeg = 90f; // hip flexion for the 90 deg seated knee panel (deg)
    const float SeizaHipDeg = 15f; // slight forward hip lean for the seiza knee panel (deg)
    const float SeizaAnkleDeg = 40f; // plantar ankle flexion in seiza (deg)
    const float BandShotDist = 0.55f; // close-up side camera distance for thigh band panels (m)
    const float BandShotFrontBias = 0.08f; // slight front shift so the key light models the band dent (m)
    const float BandShotLiftY = 0.06f; // slight upward camera lift so the top band lip surface is clearly in frame (m)
    const float BandShotFov = 26f; // tight vertical FOV framing the thigh band dent, lip and bulge (deg)

    const float RingFlagTolerance = 1e-4f; // tolerance on UV5.w == 1 for band ring vertices
    const float RingLegPosTolerance = 1e-4f; // allowed leg-position slack outside [top - band, top]
    const float RingWeightSumTolerance = 1e-3f; // allowed bone-weight sum error on ring vertices
    const float RingMinBlendMove = 0.001f; // minimum baked ring vertex movement (1 mm) for Thighs_Thick 0 -> 100
    const float RingTopShift = 0.05f; // 5 cm top height shift tested for ring rebuild (m)

    const float StylesShotDist = 0.58f; // close front-three-quarter camera distance for the band styles sheet (m)
    const float StylesShotFov = 26f; // vertical FOV framing the full lace band height plus sheer knit below (deg)
    const float StylesFrontWeight = 0.82f; // front component of the front-three-quarter camera direction
    const float StylesSideWeight = 0.55f; // outer-side component of the front-three-quarter camera direction
    const float StylesUpWeight = 0.14f; // upward tilt showing the top lip thickness in the styles sheet
    const float StylesKeyFrontWeight = 0.35f; // front component of the side key light vector for band edge and sheen
    const float StylesKeySideWeight = 0.85f; // raking side component of the key light vector
    const float StylesKeyUpWeight = 0.45f; // elevation component of the side key light vector
    const float StylesKeyIntensity = 1.15f; // side key light intensity for the band styles gallery sheet
    const float StylesFillIntensity = 0.40f; // opposite fill light intensity keeping shadowed lace/ribs readable

    static readonly Vector3 Stage = new Vector3(0f, StageHeightY, 0f);
    static readonly Color TestStockingColor = new Color(StockingColorR, StockingColorG, StockingColorB, 1f);
    static readonly Color DefaultHairColor = new Color(0.22f, 0.16f, 0.12f, 1f);
    static readonly Color DefaultEyeColor = new Color(0.32f, 0.22f, 0.14f, 1f);
    static readonly string GalleryFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes"));

    // (a) Painted female mesh carries UV5: stretched (> 0.5) on the front of each knee, negative on the back, 0 on arms and head.
    [UnityTest]
    public IEnumerator FemaleMeshHasUv5StretchMask()
    {
        var cleanup = new List<Object>();
        try
        {
            var holder = new GameObject("StockingUv5Test");
            holder.transform.position = Stage;
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            yield return null;

            var smr = body.SkinRenderer;
            var mesh = smr.sharedMesh;
            Assert.IsNotNull(mesh, "Painted female mesh is null.");
            Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord5), "Painted female mesh lacks UV5.");

            var uv5 = new List<Vector4>();
            var uv3 = new List<Vector4>();
            mesh.GetUVs(5, uv5);
            mesh.GetUVs(3, uv3);
            Assert.AreEqual(mesh.vertexCount, uv5.Count, "UV5 count does not match vertex count.");

            var verts = mesh.vertices;
            var normals = mesh.normals;
            var weights = mesh.boneWeights;
            var bones = smr.bones;

            Vector3 BindPos(string name)
            {
                Assert.IsTrue(LegAngles.TryBind(smr, name, out var bind), $"Missing bind pose for bone '{name}'.");
                return bind.inverse.MultiplyPoint3x4(Vector3.zero);
            }

            Vector3 up = (BindPos("Head") - BindPos("Hips")).normalized;
            Vector3 meshForward = Vector3.ProjectOnPlane(BindPos("LeftToes") - BindPos("LeftFoot"), up).normalized;
            var kneePos = new[] { BindPos("LeftLowerLeg"), BindPos("RightLowerLeg") };
            var maxFront = new[] { float.NegativeInfinity, float.NegativeInfinity };
            var minBack = new[] { float.PositiveInfinity, float.PositiveInfinity };
            int armCount = 0, headCount = 0;

            for (int i = 0; i < verts.Length; i++)
            {
                int zone = Mathf.RoundToInt(uv3[i].x);
                if (zone == 3)
                {
                    int side = verts[i].x > 0f ? 1 : 0; // mesh space: Right bones sit at +x
                    if (Vector3.Distance(verts[i], kneePos[side]) <= KneeCheckRadius)
                    {
                        float dot = Vector3.Dot(normals[i], meshForward);
                        if (dot > KneeSectorDot)
                            maxFront[side] = Mathf.Max(maxFront[side], uv5[i].x);
                        else if (dot < -KneeSectorDot)
                            minBack[side] = Mathf.Min(minBack[side], uv5[i].x);
                    }
                }
                else
                {
                    string domBone = i < weights.Length && weights[i].boneIndex0 < bones.Length && bones[weights[i].boneIndex0] != null
                        ? bones[weights[i].boneIndex0].name
                        : string.Empty;
                    if (zone == 2) armCount++;
                    if (domBone.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0) headCount++;
                    if (zone == 2 || domBone.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Vector4 strain = uv5[i];
                        if (zone == 2)
                        {
                            Assert.That(strain.x, Is.InRange(0f, 1f + ZeroUvTolerance), $"Arm vertex {i} finger weight {strain.x} out of 0..1.");
                            strain.x = 0f; // arms carry the gloves' finger weight in x
                        }
                        Assert.LessOrEqual(strain.magnitude, ZeroUvTolerance,
                            $"Non-leg vertex {i} ({domBone}, zone {zone}) had non-zero UV5 {uv5[i]}.");
                    }
                }
            }

            Assert.Greater(armCount, 0, "Expected arm vertices to be checked.");
            Assert.Greater(headCount, 0, "Expected head vertices to be checked.");
            Assert.Greater(maxFront[0], MinFrontKneeStretch, $"Left front knee peak stretch {maxFront[0]:0.000} <= {MinFrontKneeStretch}.");
            Assert.Greater(maxFront[1], MinFrontKneeStretch, $"Right front knee peak stretch {maxFront[1]:0.000} <= {MinFrontKneeStretch}.");
            Assert.Less(minBack[0], 0f, $"Left back knee min stretch {minBack[0]:0.000} was not negative.");
            Assert.Less(minBack[1], 0f, $"Right back knee min stretch {minBack[1]:0.000} was not negative.");
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    // (b) Posing the left knee updates _StockingDriveL.x in the same frame: ~1 at 90 deg, StockingDriveMax at 150 deg, 0 straight; right stays 0.
    [UnityTest]
    public IEnumerator StockingDriveFollowsLeftKnee()
    {
        var cleanup = new List<Object>();
        try
        {
            var holder = new GameObject("StockingDriveTest");
            holder.transform.position = Stage;
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            body.SetStocking(new StockingLook { Color = TestStockingColor, Top = TestStockingTop, Sheer = HumanBody.StockingSheerBase });
            var skinMat = FindBodySkinMaterial(body);
            Assert.IsNotNull(skinMat, "Body skin material not found.");

            var lu = body.Bone("LeftUpperLeg");
            var ru = body.Bone("RightUpperLeg");
            var ll = body.Bone("LeftLowerLeg");
            var lf = body.Bone("LeftFoot");
            var lt = body.Bone("LeftToes");
            Quaternion llRest = ll.localRotation;

            Vector3 lrAxis = (lu.position - ru.position).normalized;
            Vector3 worldForward = Vector3.ProjectOnPlane(lt.position - lf.position, Vector3.up).normalized;
            float kneeSign = PickSign(ll, lf, lrAxis, -worldForward);

            // 90 deg: LateUpdate runs at the end of this frame, so after one yield _StockingDriveL reflects the pose with zero lag.
            ll.localRotation = llRest;
            ll.rotation = Quaternion.AngleAxis(kneeSign * KneeNinetyDeg, lrAxis) * ll.rotation;
            yield return null;
            Vector4 driveL90 = skinMat.GetVector("_StockingDriveL");
            Vector4 driveR90 = skinMat.GetVector("_StockingDriveR");
            Assert.AreEqual(1f, driveL90.x, DriveNinetyTolerance, $"90 deg knee gave _StockingDriveL.x = {driveL90.x:0.000}.");
            Assert.AreEqual(0f, driveR90.x, DriveExactTolerance, $"Right knee moved when only left bent: {driveR90.x:0.000}.");

            // 150 deg (seiza): clamped to StockingDriveMax.
            ll.localRotation = llRest;
            ll.rotation = Quaternion.AngleAxis(kneeSign * KneeSeizaDeg, lrAxis) * ll.rotation;
            yield return null;
            Vector4 driveL150 = skinMat.GetVector("_StockingDriveL");
            Vector4 driveR150 = skinMat.GetVector("_StockingDriveR");
            Assert.AreEqual(HumanBody.StockingDriveMax, driveL150.x, DriveExactTolerance,
                $"150 deg knee gave _StockingDriveL.x = {driveL150.x:0.000}, expected {HumanBody.StockingDriveMax:0.000}.");
            Assert.AreEqual(0f, driveR150.x, DriveExactTolerance, $"Right knee drifted at 150 deg: {driveR150.x:0.000}.");

            // Straight: returns to 0.
            ll.localRotation = llRest;
            yield return null;
            Vector4 driveL0 = skinMat.GetVector("_StockingDriveL");
            Vector4 driveR0 = skinMat.GetVector("_StockingDriveR");
            Assert.AreEqual(0f, driveL0.x, DriveExactTolerance, $"Straight knee gave _StockingDriveL.x = {driveL0.x:0.000}.");
            Assert.AreEqual(0f, driveR0.x, DriveExactTolerance, $"Right knee non-zero straight: {driveR0.x:0.000}.");
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    // (c) Top height conversion: 0.725 m maps to the leg position whose bind height above the floor is 0.725 m within 2 mm.
    [UnityTest]
    public IEnumerator TopHeightMapsToBindHeightWithinTwoMm()
    {
        var cleanup = new List<Object>();
        try
        {
            var holder = new GameObject("StockingTopTest");
            holder.transform.position = Stage;
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            body.SetStocking(new StockingLook { Color = TestStockingColor, Top = TestStockingTop, Sheer = HumanBody.StockingSheerBase });
            yield return null;

            var skinMat = FindBodySkinMaterial(body);
            Assert.IsNotNull(skinMat, "Body skin material not found.");
            float stockingTop = skinMat.GetFloat("_StockingTop");

            var smr = body.SkinRenderer;
            var mesh = smr.sharedMesh;
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            var uv3 = new List<Vector4>();
            mesh.GetUVs(3, uv3);

            Assert.IsTrue(LegAngles.TryBind(smr, "Hips", out var hipsBind));
            Assert.IsTrue(LegAngles.TryBind(smr, "Head", out var headBind));
            Vector3 up = (headBind.inverse.MultiplyPoint3x4(Vector3.zero) - hipsBind.inverse.MultiplyPoint3x4(Vector3.zero)).normalized;

            float floor = float.PositiveInfinity;
            for (int i = 0; i < verts.Length; i++)
                floor = Mathf.Min(floor, Vector3.Dot(verts[i], up));

            // Interpolate bind height along every leg-zone triangle edge crossing _StockingTop.
            float sumHeight = 0f;
            int crossings = 0;
            void CheckEdge(int a, int b)
            {
                if (Mathf.RoundToInt(uv3[a].x) != 3 || Mathf.RoundToInt(uv3[b].x) != 3) return;
                float ua = uv3[a].w, ub = uv3[b].w;
                if ((ua - stockingTop) * (ub - stockingTop) > 0f || Mathf.Abs(ub - ua) < 1e-6f) return;
                float t = (stockingTop - ua) / (ub - ua);
                float ha = Vector3.Dot(verts[a], up) - floor;
                float hb = Vector3.Dot(verts[b], up) - floor;
                sumHeight += Mathf.Lerp(ha, hb, t);
                crossings++;
            }
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                CheckEdge(tris[i], tris[i + 1]);
                CheckEdge(tris[i + 1], tris[i + 2]);
                CheckEdge(tris[i + 2], tris[i]);
            }

            Assert.Greater(crossings, 0, "No leg-zone mesh edges crossed _StockingTop.");
            float measuredHeight = sumHeight / crossings;
            Assert.AreEqual(TestStockingTop, measuredHeight, TopHeightTolerance,
                $"_StockingTop ({stockingTop:0.0000}) landed at bind height {measuredHeight:0.0000} m, expected {TestStockingTop:0.0000} m.");
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    // (d) Band dent with Thighs_Thick at 100 is larger than at 0.
    [UnityTest]
    public IEnumerator DentGrowsWithThighsThick()
    {
        var cleanup = new List<Object>();
        try
        {
            var holder = new GameObject("StockingDentTest");
            holder.transform.position = Stage;
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            body.SetStocking(new StockingLook { Color = TestStockingColor, Top = TestStockingTop, Sheer = HumanBody.StockingSheerBase });
            var skinMat = FindBodySkinMaterial(body);
            Assert.IsNotNull(skinMat, "Body skin material not found.");

            var thinLook = new CharacterLook { Female = true };
            thinLook.Set("thighs", ThighsNeutralSlider);
            body.Apply(thinLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            float dentZero = skinMat.GetFloat("_StockingDent");

            var thickLook = new CharacterLook { Female = true };
            thickLook.Set("thighs", ThighsThickSlider);
            body.Apply(thickLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            float dentFull = skinMat.GetFloat("_StockingDent");

            Assert.Greater(dentZero, 0f, "Base stocking dent should be positive.");
            Assert.Greater(dentFull, dentZero, $"Expected thicker thigh dent ({dentFull:0.0000} m) > base dent ({dentZero:0.0000} m).");

            // Also verify direct blend shape weight updates via LateUpdate.
            int idx = body.SkinRenderer.sharedMesh.GetBlendShapeIndex("Thighs_Thick");
            Assert.GreaterOrEqual(idx, 0, "Thighs_Thick blend shape missing.");
            body.SkinRenderer.SetBlendShapeWeight(idx, 0f);
            yield return null;
            float directZero = skinMat.GetFloat("_StockingDent");
            body.SkinRenderer.SetBlendShapeWeight(idx, BlendShapeFull);
            yield return null;
            float directFull = skinMat.GetFloat("_StockingDent");
            Assert.Greater(directFull, directZero, $"Direct blend shape dent ({directFull:0.0000} m) <= zero ({directZero:0.0000} m).");
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    // (e) Opaque stocking (Sheer 1, Stretch 0) leaves 0 skin-coloured pixels below the top band;
    // also saves gallery sheets unity_medias_rodilla.png and unity_medias_banda.png.
    [UnityTest, Timeout(180000)]
    public IEnumerator OpaqueCoverageAndGalleryShots()
    {
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var rodillaPanels = new Texture2D[3];
        var bandaPanels = new Texture2D[2];
        try
        {
            BuildStageAndLights(cleanup);

            var holder = new GameObject("StockingCaptureWoman");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);

            var body = HumanBody.Create(holder.transform, true);
            var neutralLook = new CharacterLook { Female = true };
            neutralLook.Set("thighs", ThighsNeutralSlider);
            body.Apply(neutralLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null; // a fresh body is not drawn in its first frame after a domain reload: the first shot came out with only the ring

            var lu = body.Bone("LeftUpperLeg");
            var ru = body.Bone("RightUpperLeg");
            var ll = body.Bone("LeftLowerLeg");
            var rl = body.Bone("RightLowerLeg");
            var lf = body.Bone("LeftFoot");
            var rf = body.Bone("RightFoot");
            var lt = body.Bone("LeftToes");
            var rt = body.Bone("RightToes");

            Quaternion lu0 = lu.localRotation, ru0 = ru.localRotation;
            Quaternion ll0 = ll.localRotation, rl0 = rl.localRotation;
            Quaternion lf0 = lf.localRotation, rf0 = rf.localRotation;

            Vector3 lrAxis = (lu.position - ru.position).normalized;
            Vector3 worldForward = Vector3.ProjectOnPlane(lt.position - lf.position, Vector3.up).normalized;

            // --- Part 1: Opaque stocking coverage below the top band ---
            Vector3 legLook = Stage + Vector3.up * OpaqueCamLookY;
            Vector3 legCamFrom = legLook + worldForward * OpaqueCamDist;
            float cutoffWorldY = Stage.y + TestStockingTop - HumanBody.StockingBandHeight - BandScanMargin;

            // Bare baseline first to confirm the skin detector sees bare legs in this framing.
            body.SetStocking(StockingLook.None);
            yield return null;
            var bareShot = HumanBodyGalleryTests.Shot("medias_desnuda", legCamFrom, legLook, OpaqueCamFov, OpaqueCaptureWidth, OpaqueCaptureHeight, problems);
            int bareSkin = CountSkinPixelsBelowY(bareShot, legCamFrom, legLook, OpaqueCamFov, cutoffWorldY);
            File.WriteAllBytes(Path.Combine(Application.dataPath, "..", "Logs", "medias_desnuda.png"), bareShot.EncodeToPNG()); // kept for checking the framing by eye
            Object.Destroy(bareShot);
            Assert.Greater(bareSkin, MinBareSkinPixels, $"Bare leg check only saw {bareSkin} skin pixels (framing/threshold issue).");

            // Opaque stocking (Sheer 1, Stretch 0, Plain band): 0 skin-coloured pixels below the top band.
            body.SetStocking(new StockingLook { Color = TestStockingColor, Top = TestStockingTop, Sheer = 1f, Band = StockingBand.Plain }, 0f);
            yield return null;
            var opaqueShot = HumanBodyGalleryTests.Shot("medias_opaca", legCamFrom, legLook, OpaqueCamFov, OpaqueCaptureWidth, OpaqueCaptureHeight, problems);
            int opaqueSkin = CountSkinPixelsBelowY(opaqueShot, legCamFrom, legLook, OpaqueCamFov, cutoffWorldY);
            Object.Destroy(opaqueShot);
            Assert.AreEqual(0, opaqueSkin, $"Opaque stocking left {opaqueSkin} skin-coloured pixels below the top band.");

            // --- Part 2: Gallery unity_medias_rodilla.png (front: knee 0, 90, seiza ~150 deg) ---
            body.SetStocking(new StockingLook { Color = TestStockingColor, Top = TestStockingTop, Sheer = HumanBody.StockingSheerBase });
            float hipSignL = PickSign(lu, ll, lrAxis, worldForward);
            float hipSignR = PickSign(ru, rl, lrAxis, worldForward);
            float kneeSignL = PickSign(ll, lf, lrAxis, -worldForward);
            float kneeSignR = PickSign(rl, rf, lrAxis, -worldForward);
            float ankleSignL = PickSign(lf, lt, lrAxis, Vector3.down);
            float ankleSignR = PickSign(rf, rt, lrAxis, Vector3.down);

            // Panel 0: standing (knee 0 deg)
            yield return null;
            Vector3 knees0 = 0.5f * (ll.position + rl.position);
            rodillaPanels[0] = HumanBodyGalleryTests.Shot("medias_rodilla_0",
                knees0 + worldForward * KneeShotDist, knees0, KneeShotFov, GalleryPanelWidth, GalleryPanelHeight, problems);

            // Panel 1: seated / knee 90 deg
            lu.rotation = Quaternion.AngleAxis(hipSignL * SitHipDeg, lrAxis) * lu.rotation;
            ru.rotation = Quaternion.AngleAxis(hipSignR * SitHipDeg, lrAxis) * ru.rotation;
            ll.rotation = Quaternion.AngleAxis(kneeSignL * KneeNinetyDeg, lrAxis) * ll.rotation;
            rl.rotation = Quaternion.AngleAxis(kneeSignR * KneeNinetyDeg, lrAxis) * rl.rotation;
            yield return null;
            Vector3 knees90 = 0.5f * (ll.position + rl.position);
            rodillaPanels[1] = HumanBodyGalleryTests.Shot("medias_rodilla_90",
                knees90 + worldForward * KneeShotDist + Vector3.up * KneeShotLiftY, knees90, KneeShotFov, GalleryPanelWidth, GalleryPanelHeight, problems);

            // Panel 2: seiza (knee ~150 deg, toes pointed)
            lu.localRotation = lu0; ru.localRotation = ru0;
            ll.localRotation = ll0; rl.localRotation = rl0;
            lf.localRotation = lf0; rf.localRotation = rf0;
            lu.rotation = Quaternion.AngleAxis(hipSignL * SeizaHipDeg, lrAxis) * lu.rotation;
            ru.rotation = Quaternion.AngleAxis(hipSignR * SeizaHipDeg, lrAxis) * ru.rotation;
            ll.rotation = Quaternion.AngleAxis(kneeSignL * KneeSeizaDeg, lrAxis) * ll.rotation;
            rl.rotation = Quaternion.AngleAxis(kneeSignR * KneeSeizaDeg, lrAxis) * rl.rotation;
            lf.rotation = Quaternion.AngleAxis(ankleSignL * SeizaAnkleDeg, lrAxis) * lf.rotation;
            rf.rotation = Quaternion.AngleAxis(ankleSignR * SeizaAnkleDeg, lrAxis) * rf.rotation;
            yield return null;
            Vector3 knees150 = 0.5f * (ll.position + rl.position);
            rodillaPanels[2] = HumanBodyGalleryTests.Shot("medias_rodilla_150",
                knees150 + worldForward * KneeShotDist + Vector3.up * KneeShotLiftY, knees150, KneeShotFov, GalleryPanelWidth, GalleryPanelHeight, problems);
            // The same seiza bare, to Logs: tells skinning artefacts of the body at 150 deg from the stocking's own.
            var seizaLook = body.Stocking;
            body.SetStocking(StockingLook.None);
            yield return null;
            var bareSeiza = HumanBodyGalleryTests.Shot("medias_rodilla_150_desnuda",
                knees150 + worldForward * KneeShotDist + Vector3.up * KneeShotLiftY, knees150, KneeShotFov, GalleryPanelWidth, GalleryPanelHeight, problems);
            File.WriteAllBytes(Path.Combine(Application.dataPath, "..", "Logs", "medias_rodilla_150_desnuda.png"), bareSeiza.EncodeToPNG());
            Object.Destroy(bareSeiza);
            body.SetStocking(seizaLook);
            yield return null;

            var rodillaSheet = CombineHorizontal(rodillaPanels);
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_rodilla.png"), rodillaSheet.EncodeToPNG());
            Object.Destroy(rodillaSheet);

            // --- Part 3: Gallery unity_medias_banda.png (side view of the band and lip: Thighs_Thick 0 and 100) ---
            lu.localRotation = lu0; ru.localRotation = ru0;
            ll.localRotation = ll0; rl.localRotation = rl0;
            lf.localRotation = lf0; rf.localRotation = rf0;

            Vector3 bandCenter = new Vector3(ru.position.x, Stage.y + TestStockingTop - 0.5f * HumanBody.StockingBandHeight, ru.position.z);
            Vector3 sideFrom = bandCenter - lrAxis * BandShotDist + worldForward * BandShotFrontBias + Vector3.up * BandShotLiftY;

            body.Apply(neutralLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null; // a fresh body is not drawn in its first frame after a domain reload: the first shot came out with only the ring
            bandaPanels[0] = HumanBodyGalleryTests.Shot("medias_banda_0",
                sideFrom, bandCenter, BandShotFov, GalleryPanelWidth, GalleryPanelHeight, problems);

            var thickLook = new CharacterLook { Female = true };
            thickLook.Set("thighs", ThighsThickSlider);
            body.Apply(thickLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            bandaPanels[1] = HumanBodyGalleryTests.Shot("medias_banda_100",
                sideFrom, bandCenter, BandShotFov, GalleryPanelWidth, GalleryPanelHeight, problems);

            var bandaSheet = CombineHorizontal(bandaPanels);
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_banda.png"), bandaSheet.EncodeToPNG());
            Object.Destroy(bandaSheet);

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in rodillaPanels) if (t != null) Object.Destroy(t);
            foreach (var t in bandaPanels) if (t != null) Object.Destroy(t);
            CleanupObjects(cleanup);
        }
    }

    // (g) Band ring mesh: exists with stocking on, UV5.w = 1 vertices lie inside [top - band, top],
    // bone weights sum to 1, Thighs_Thick 0 -> 100 moves BakeMesh > 1 mm, Top shift by 5 cm rebuilds it,
    // and SetStocking(None) removes it.
    [UnityTest]
    public IEnumerator BandRingMeshAndLifecycle()
    {
        var cleanup = new List<Object>();
        try
        {
            var holder = new GameObject("StockingRingTest");
            holder.transform.position = Stage;
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            body.SetStocking(new StockingLook
            {
                Color = TestStockingColor,
                Top = TestStockingTop,
                Sheer = HumanBody.StockingSheerBase,
                Band = StockingBand.Plain,
            });
            yield return null;

            var ring = body.StockingRingRenderer;
            Assert.IsNotNull(ring, "Stocking band ring renderer was not created.");
            var ringMesh = ring.sharedMesh;
            Assert.IsNotNull(ringMesh, "Stocking band ring mesh is null.");
            Assert.Greater(ringMesh.vertexCount, 0, "Stocking band ring mesh has no vertices.");
            Assert.Greater(ringMesh.triangles.Length, 0, "Stocking band ring mesh has no triangles.");

            var uv3 = new List<Vector4>();
            var uv5 = new List<Vector4>();
            ringMesh.GetUVs(3, uv3);
            ringMesh.GetUVs(5, uv5);
            Assert.AreEqual(ringMesh.vertexCount, uv3.Count, "Ring UV3 count mismatch.");
            Assert.AreEqual(ringMesh.vertexCount, uv5.Count, "Ring UV5 count mismatch.");

            float span = body.LegSpan;
            float topLeg = TestStockingTop / span;
            float bandLeg = HumanBody.StockingBandHeight / span;
            int ringFlagged = 0;
            for (int i = 0; i < ringMesh.vertexCount; i++)
            {
                Assert.AreEqual(1f, uv5[i].w, RingFlagTolerance, $"Ring vertex {i} UV5.w was {uv5[i].w:0.000}, expected 1.");
                if (uv5[i].w > 0.5f)
                {
                    ringFlagged++;
                    Assert.GreaterOrEqual(uv3[i].w, topLeg - bandLeg - RingLegPosTolerance,
                        $"Ring vertex {i} legPos {uv3[i].w:0.0000} below band bottom {topLeg - bandLeg:0.0000}.");
                    Assert.LessOrEqual(uv3[i].w, topLeg + RingLegPosTolerance,
                        $"Ring vertex {i} legPos {uv3[i].w:0.0000} above band top {topLeg:0.0000}.");
                }
            }
            Assert.AreEqual(ringMesh.vertexCount, ringFlagged, "Not all ring vertices carried UV5.w = 1.");

            var weights = ringMesh.boneWeights;
            Assert.AreEqual(ringMesh.vertexCount, weights.Length, "Ring boneWeights length mismatch.");
            for (int i = 0; i < weights.Length; i++)
            {
                float sum = weights[i].weight0 + weights[i].weight1 + weights[i].weight2 + weights[i].weight3;
                Assert.AreEqual(1f, sum, RingWeightSumTolerance, $"Ring vertex {i} bone weight sum {sum:0.0000} != 1.");
            }

            Assert.Greater(ringMesh.blendShapeCount, 0, "Ring mesh copied no blend shapes.");
            int ttIdx = body.SkinRenderer.sharedMesh.GetBlendShapeIndex("Thighs_Thick");
            Assert.GreaterOrEqual(ttIdx, 0, "Thighs_Thick blend shape missing on body.");

            body.SkinRenderer.SetBlendShapeWeight(ttIdx, 0f);
            yield return null;
            var bakedThin = new Mesh();
            var bakedThick = new Mesh();
            cleanup.Add(bakedThin);
            cleanup.Add(bakedThick);
            ring.BakeMesh(bakedThin, true);
            var thinVerts = bakedThin.vertices;

            body.SkinRenderer.SetBlendShapeWeight(ttIdx, BlendShapeFull);
            yield return null;
            ring.BakeMesh(bakedThick, true);
            var thickVerts = bakedThick.vertices;
            Assert.AreEqual(thinVerts.Length, thickVerts.Length, "Baked ring vertex count changed.");

            float maxMove = 0f;
            for (int i = 0; i < thinVerts.Length; i++)
                maxMove = Mathf.Max(maxMove, Vector3.Distance(thinVerts[i], thickVerts[i]));
            Assert.Greater(maxMove, RingMinBlendMove,
                $"Thighs_Thick 0 -> 100 moved baked ring by only {maxMove * 1000f:0.00} mm (need > 1 mm).");

            // Changing Top by 5 cm rebuilds the ring at the new height.
            float shiftedTop = TestStockingTop - RingTopShift;
            body.SetStocking(new StockingLook
            {
                Color = TestStockingColor,
                Top = shiftedTop,
                Sheer = HumanBody.StockingSheerBase,
                Band = StockingBand.Plain,
            });
            yield return null;

            var rebuiltRing = body.StockingRingRenderer;
            Assert.IsNotNull(rebuiltRing, "Ring renderer missing after Top shift.");
            Assert.AreNotSame(ringMesh, rebuiltRing.sharedMesh, "Ring mesh was not rebuilt after 5 cm Top shift.");
            var shiftedUv3 = new List<Vector4>();
            var shiftedUv5 = new List<Vector4>();
            rebuiltRing.sharedMesh.GetUVs(3, shiftedUv3);
            rebuiltRing.sharedMesh.GetUVs(5, shiftedUv5);
            float shiftedTopLeg = shiftedTop / span;
            float maxShiftedLeg = float.NegativeInfinity;
            for (int i = 0; i < shiftedUv3.Count; i++)
            {
                if (shiftedUv5[i].w > 0.5f)
                {
                    Assert.GreaterOrEqual(shiftedUv3[i].w, shiftedTopLeg - bandLeg - RingLegPosTolerance,
                        $"Rebuilt ring vertex {i} legPos {shiftedUv3[i].w:0.0000} below shifted bottom.");
                    Assert.LessOrEqual(shiftedUv3[i].w, shiftedTopLeg + RingLegPosTolerance,
                        $"Rebuilt ring vertex {i} legPos {shiftedUv3[i].w:0.0000} above shifted top.");
                    maxShiftedLeg = Mathf.Max(maxShiftedLeg, shiftedUv3[i].w);
                }
            }
            Assert.AreEqual(shiftedTopLeg, maxShiftedLeg, RingLegPosTolerance,
                $"Rebuilt ring top landed at {maxShiftedLeg:0.0000}, expected {shiftedTopLeg:0.0000}.");

            // SetStocking(None) removes the ring renderer.
            body.SetStocking(StockingLook.None);
            yield return null;
            Assert.IsTrue(body.StockingRingRenderer == null, "SetStocking(None) did not remove the ring renderer.");
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    // (h) Gallery sheet unity_medias_estilos.png: Plain, Ribbed and Lace side by side,
    // close front-three-quarter view of the band with side key light showing the band edge and nylon sheen.
    [UnityTest, Timeout(180000)]
    public IEnumerator BandStylesGalleryShot()
    {
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var stylePanels = new Texture2D[4];
        try
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.position = Stage + Vector3.down * FloorDropY;
            floor.transform.localScale = new Vector3(FloorSizeX, FloorSizeY, FloorSizeZ);
            floor.GetComponent<Renderer>().material.color = new Color(FloorColorR, FloorColorG, FloorColorB);
            cleanup.Add(floor);

            var holder = new GameObject("StockingStylesWoman");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);

            var body = HumanBody.Create(holder.transform, true);
            var neutralLook = new CharacterLook { Female = true };
            neutralLook.Set("thighs", ThighsNeutralSlider);
            body.Apply(neutralLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null; // a fresh body is not drawn in its first frame after a domain reload: the first shot came out with only the ring

            var lu = body.Bone("LeftUpperLeg");
            var ru = body.Bone("RightUpperLeg");
            var lf = body.Bone("LeftFoot");
            var lt = body.Bone("LeftToes");
            Vector3 lrAxis = (lu.position - ru.position).normalized;
            Vector3 worldForward = Vector3.ProjectOnPlane(lt.position - lf.position, Vector3.up).normalized;

            // Side key light raking across the front-three-quarter thigh so the 2 mm band lip and nylon sheen stand out.
            Vector3 keyFromDir = (worldForward * StylesKeyFrontWeight - lrAxis * StylesKeySideWeight + Vector3.up * StylesKeyUpWeight).normalized;
            var keyLight = new GameObject("QA Stocking Styles Key Light").AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = StylesKeyIntensity;
            keyLight.transform.rotation = Quaternion.LookRotation(-keyFromDir, Vector3.up);
            cleanup.Add(keyLight.gameObject);

            Vector3 fillFromDir = (worldForward * StylesKeyFrontWeight + lrAxis * StylesKeySideWeight + Vector3.up * StylesKeyUpWeight).normalized;
            var fillLight = new GameObject("QA Stocking Styles Fill Light").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = StylesFillIntensity;
            fillLight.transform.rotation = Quaternion.LookRotation(-fillFromDir, Vector3.up);
            cleanup.Add(fillLight.gameObject);

            Vector3 bandCenter = new Vector3(
                ru.position.x,
                Stage.y + TestStockingTop - 0.5f * HumanBody.StockingLaceBandHeight,
                ru.position.z);
            Vector3 camDir = (worldForward * StylesFrontWeight - lrAxis * StylesSideWeight + Vector3.up * StylesUpWeight).normalized;
            Vector3 camFrom = bandCenter + camDir * StylesShotDist;

            var styles = new[] { StockingBand.Plain, StockingBand.Ribbed, StockingBand.Lace, StockingBand.LaceWave };
            body.SetStocking(new StockingLook { Color = TestStockingColor, Top = TestStockingTop, Sheer = HumanBody.StockingSheerBase });
            yield return null;
            Object.Destroy(HumanBodyGalleryTests.Shot("medias_estilo_calentar", camFrom, bandCenter, StylesShotFov, GalleryPanelWidth, GalleryPanelHeight, problems)); // the first shot of a fresh body in the editor came out empty
            for (int i = 0; i < styles.Length; i++)
            {
                body.SetStocking(new StockingLook
                {
                    Color = TestStockingColor,
                    Top = TestStockingTop,
                    Sheer = HumanBody.StockingSheerBase,
                    Band = styles[i],
                });
                yield return null;
                stylePanels[i] = HumanBodyGalleryTests.Shot($"medias_estilo_{styles[i]}",
                    camFrom, bandCenter, StylesShotFov, GalleryPanelWidth, GalleryPanelHeight, problems);
            }

            var stylesSheet = CombineHorizontal(stylePanels);
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_estilos.png"), stylesSheet.EncodeToPNG());
            Object.Destroy(stylesSheet);

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in stylePanels) if (t != null) Object.Destroy(t);
            CleanupObjects(cleanup);
        }
    }

    const int CatalogPanelWidth = 300; // width of each catalogue gallery panel (px)
    const int CatalogPanelHeight = 600; // height of each catalogue gallery panel (px)
    const int CatalogPanelsPerSheet = 6; // panels per catalogue gallery sheet
    const float CatalogThighLookY = 0.55f; // rare-stocking close-ups aim at mid thigh (m)
    const float CatalogDetailDist = 0.6f; // rare-stocking close-up camera distance (m)
    const float CatalogFeetLookY = 0.06f; // stirrup close-up aims at the feet (m)
    const float CatalogFeetLift = 0.15f; // ...from a little above, so the toes and heel read
    const float CatalogPartsBandDrop = 0.03f; // batch 2 close-ups aim a little under the band top (m)
    const float CatalogPartsFrontShare = 0.4f; // outer-side camera keeps a little of the front
    const float CatalogPlatesLookY = 0.40f; // armour close-up aims at the knee (m)
    const float CatalogPlatesDist = 1.0f; // and shows the whole lower leg (m)
    const float CatalogLacingLift = 0.22f; // the laced slit sits about 62 cm up (m)
    const float CatalogSeatedAimShare = 0.6f; // seated close-up aims between the hip and the knee
    const float CatalogSeatedDist = 0.75f; // from the outer side (m)
    const float CatalogSeatedLift = 0.12f; // a little from above (m)
    const float CatalogSeatedFov = 34f; // thigh and knee in frame (deg)
    const float CatalogSeatedPlatesDist = 1.0f; // armour: knee, shin and thigh plates in frame (m)
    static readonly Color LegPlateSteel = new Color(0.70f, 0.72f, 0.76f, 1f);
    const float CatalogCamDist = 1.9f; // front camera distance for the catalogue sheet (m)
    const float CatalogLookY = 0.55f; // aim height above the floor: feet to waist in frame (m)
    const float CatalogFov = 36f; // vertical FOV of the catalogue sheet (deg)
    const float CatalogThreeQuarter = 0.35f; // side share of the catalogue camera so both leg sides read
    const float CatalogCloseDist = 0.5f; // bow close-up camera distance (m)
    const float CatalogCloseFov = 30f; // bow close-up vertical FOV (deg)
    const float CatalogGarterLookY = 0.85f; // garter close-up aim height: band to belt (m)
    const float CatalogGarterDist = 1.0f; // garter close-up camera distance (m)

    // Every catalogue stocking turns on, rebuilds or drops its band ring, fishnet shows skin through its holes; gallery sheets.
    [UnityTest, Timeout(240000)]
    public IEnumerator CatalogGallerySheets()
    {
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var panels = new List<Texture2D>();
        try
        {
            BuildStageAndLights(cleanup);
            var holder = new GameObject("StockingCatalogWoman");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            var neutralLook = new CharacterLook { Female = true };
            neutralLook.Set("thighs", ThighsNeutralSlider);
            body.Apply(neutralLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null; // a fresh body is not drawn in its first frame after a domain reload

            var lu = body.Bone("LeftUpperLeg");
            var ru = body.Bone("RightUpperLeg");
            Vector3 lrAxis = (lu.position - ru.position).normalized;
            Vector3 worldForward = Vector3.ProjectOnPlane(body.Bone("LeftToes").position - body.Bone("LeftFoot").position, Vector3.up).normalized;
            Vector3 look = Stage + Vector3.up * CatalogLookY;
            Vector3 camFrom = look + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogCamDist;
            Vector3 legLook = Stage + Vector3.up * OpaqueCamLookY;
            Vector3 legCamFrom = legLook + worldForward * OpaqueCamDist;
            body.SetStocking(StockingCatalog.All[0].Look);
            yield return null;
            Object.Destroy(HumanBodyGalleryTests.Shot("medias_catalogo_calentar", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems)); // the first shot of a fresh body came out ghostly from behind

            for (int i = 0; i < StockingCatalog.All.Length; i++)
            {
                var (name, sl) = StockingCatalog.All[i];
                body.SetStocking(sl);
                yield return null;
                if (!body.HasStocking) problems.Add($"{name}: stocking did not turn on");
                if (sl.Tights != (body.StockingRingRenderer == null)) problems.Add($"{name}: band ring {(sl.Tights ? "left on tights" : "missing")}");
                if (body.StockingRingRendererRight != null) problems.Add($"{name}: the same stocking on both legs built two rings");
                if (body.StockingRingRenderer != null)
                {
                    var uv5 = new List<Vector4>();
                    body.StockingRingRenderer.sharedMesh.GetUVs(5, uv5);
                    int bowVerts = uv5.FindAll(u => Mathf.Abs(u.w - 2f) < 0.1f).Count;
                    bool wantsParts = sl.Trim != StockingTrim.None || sl.Bell || sl.Strap != StockingStrap.None;
                    int partVerts = uv5.FindAll(u => u.w > 2.5f).Count;
                    if (wantsParts != (partVerts > 0)) problems.Add($"{name}: {partVerts} part vertices (trim, strap, bell, plates) in the band ring");
                    if ((sl.BowColor.a > 0.5f) != (bowVerts > 0)) problems.Add($"{name}: {bowVerts} bow vertices in the band ring");
                }
                if (sl.Pattern == StockingPattern.FishnetWide && !sl.Tights)
                {
                    var shot = HumanBodyGalleryTests.Shot("medias_red_piel", legCamFrom, legLook, OpaqueCamFov, OpaqueCaptureWidth, OpaqueCaptureHeight, problems);
                    float cutoff = Stage.y + sl.Top - HumanBody.StockingBandHeight - BandScanMargin;
                    int skin = CountSkinPixelsBelowY(shot, legCamFrom, legLook, OpaqueCamFov, cutoff);
                    Object.Destroy(shot);
                    if (skin < MinBareSkinPixels) problems.Add($"{name}: only {skin} skin pixels through the net");
                }
                panels.Add(HumanBodyGalleryTests.Shot($"medias_catalogo_{i}", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            }

            // One-leg option, then close-ups of the bow and the garter straps.
            var stripes = System.Array.Find(StockingCatalog.All, e => e.Look.Pattern == StockingPattern.Stripes).Look;
            stripes.Sides = StockingSides.LeftOnly;
            body.SetStocking(stripes);
            yield return null;
            panels.Add(HumanBodyGalleryTests.Shot("medias_catalogo_un_lado", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));

            // On the right thigh: the camera sits toward its outer front, where its bow is.
            Vector3 bandLook = new Vector3(ru.position.x, Stage.y + StockingCatalog.ThighHighTop - 0.5f * HumanBody.StockingWideBandHeight, ru.position.z);
            Vector3 bandFrom = bandLook + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogCloseDist;
            body.SetStocking(System.Array.Find(StockingCatalog.All, e => e.Look.BowColor.a > 0.5f).Look);
            yield return null;
            panels.Add(HumanBodyGalleryTests.Shot("medias_catalogo_mono", bandFrom, bandLook, CatalogCloseFov, CatalogPanelWidth, CatalogPanelHeight, problems));

            Vector3 garterLook = Stage + Vector3.up * CatalogGarterLookY;
            Vector3 garterFrom = garterLook + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogGarterDist;
            body.SetStocking(System.Array.Find(StockingCatalog.All, e => e.Look.Garters).Look);
            yield return null;
            panels.Add(HumanBodyGalleryTests.Shot("medias_catalogo_ligas", garterFrom, garterLook, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));

            // Rare stockings up close: stocking and bandages, then the details that do not read from afar.
            var details = new List<Texture2D>();
            StockingLook Rare(StockingPattern p) => System.Array.Find(StockingCatalog.All, e => e.Look.Pattern == p).Look;
            var thighHigh = System.Array.Find(StockingCatalog.All, e => e.Look.Pattern == StockingPattern.Plain && e.Look.Band == StockingBand.Ribbed).Look;
            body.SetStocking(thighHigh, Rare(StockingPattern.Bandage));
            yield return null;
            details.Add(HumanBodyGalleryTests.Shot("medias_raras_vendas", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            Vector3 thighLook = new Vector3(ru.position.x, Stage.y + CatalogThighLookY, ru.position.z);
            Vector3 thighFrom = thighLook + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogDetailDist;
            Vector3 backFrom = thighLook + (-worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogDetailDist;
            Vector3 feetLook = Stage + Vector3.up * CatalogFeetLookY;
            Vector3 feetFrom = feetLook + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogDetailDist + Vector3.up * CatalogFeetLift;
            var closeUps = new (StockingPattern pattern, Vector3 from, Vector3 at)[]
            {
                (StockingPattern.Ripped, thighFrom, thighLook),
                (StockingPattern.BackSeam, backFrom, thighLook),
                (StockingPattern.Runes, thighFrom, thighLook),
                (StockingPattern.Damask, thighFrom, thighLook),
                (StockingPattern.Stirrup, feetFrom, feetLook),
            };
            foreach (var (pattern, from, at) in closeUps)
            {
                body.SetStocking(Rare(pattern));
                yield return null;
                details.Add(HumanBodyGalleryTests.Shot($"medias_raras_{pattern}", from, at, CatalogCloseFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            }
            var detailSheet = CombineHorizontal(details.ToArray());
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_raras_detalle.png"), detailSheet.EncodeToPNG());
            Object.Destroy(detailSheet);
            foreach (var t in details) Object.Destroy(t);

            // Batch 2, the mesh parts, up close: outer side of the right thigh, the band, the whole leg for the plates.
            var parts = new List<Texture2D>();
            StockingLook Named(string n) => System.Array.Find(StockingCatalog.All, e => e.Name == n).Look;
            Vector3 bandAt = new Vector3(ru.position.x, Stage.y + StockingCatalog.ThighHighTop - CatalogPartsBandDrop, ru.position.z);
            Vector3 outerFrom = bandAt + (worldForward * CatalogPartsFrontShare - lrAxis).normalized * CatalogDetailDist;
            Vector3 partBandFrom = bandAt + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogDetailDist;
            Vector3 legAt = new Vector3(ru.position.x, Stage.y + CatalogPlatesLookY, ru.position.z);
            Vector3 legFrom = legAt + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogPlatesDist;
            var gold = Named("Medias con correa de muslo");
            gold.Strap = StockingStrap.Gold;
            var partShots = new (string name, StockingLook look, Vector3 from, Vector3 at)[]
            {
                ("cordon", Named("Medias con cordón cruzado"), outerFrom, legAt + Vector3.up * CatalogLacingLift),
                ("alas", Named("Medias de alas de murciélago"), outerFrom, bandAt),
                ("piel", Named("Medias con ribete de piel"), partBandFrom, bandAt),
                ("volante", Named("Medias con volante"), partBandFrom, bandAt),
                ("cascabel", Named("Medias con cascabel"), partBandFrom, bandAt),
                ("armada", Named("Medias de lana"), legFrom, legAt),
                ("correa", Named("Medias con correa de muslo"), outerFrom, bandAt),
                ("correa_oro", gold, outerFrom, bandAt),
            };
            foreach (var (shotName, shotLook, from, at) in partShots)
            {
                body.SetStocking(shotLook);
                body.SetLegPlates(shotName == "armada", LegPlateSteel); // leg armour now, worn over any stocking
                yield return null;
                parts.Add(HumanBodyGalleryTests.Shot($"medias_raras_{shotName}", from, at, CatalogCloseFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            }
            body.SetLegPlates(false, LegPlateSteel);
            var partsSheet = CombineHorizontal(parts.ToArray());
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_raras_detalle_2.png"), partsSheet.EncodeToPNG());
            Object.Destroy(partsSheet);
            foreach (var t in parts) Object.Destroy(t);

            // Seated (hip and knee at 90 deg): the mesh parts must bend with the leg, seen from the outer side.
            var seated = new List<Texture2D>();
            var ll = body.Bone("LeftLowerLeg");
            var rl = body.Bone("RightLowerLeg");
            var lf = body.Bone("LeftFoot");
            var rf = body.Bone("RightFoot");
            Quaternion lu0 = lu.localRotation, ru0 = ru.localRotation, ll0 = ll.localRotation, rl0 = rl.localRotation;
            float hipL = PickSign(lu, ll, lrAxis, worldForward), hipR = PickSign(ru, rl, lrAxis, worldForward);
            lu.rotation = Quaternion.AngleAxis(hipL * SitHipDeg, lrAxis) * lu.rotation;
            ru.rotation = Quaternion.AngleAxis(hipR * SitHipDeg, lrAxis) * ru.rotation;
            float kneeL = PickSign(ll, lf, lrAxis, -worldForward), kneeR = PickSign(rl, rf, lrAxis, -worldForward);
            ll.rotation = Quaternion.AngleAxis(kneeL * KneeNinetyDeg, lrAxis) * ll.rotation;
            rl.rotation = Quaternion.AngleAxis(kneeR * KneeNinetyDeg, lrAxis) * rl.rotation;
            Vector3 kneeAt = Vector3.Lerp(ru.position, rl.position, CatalogSeatedAimShare);
            Vector3 sideFrom = kneeAt - lrAxis * CatalogSeatedDist + Vector3.up * CatalogSeatedLift;
            foreach (var n in new[] { "Medias de lana", "Medias de alas de murciélago", "Medias con volante", "Medias con ribete de piel", "Medias con correa de muslo" })
            {
                body.SetStocking(Named(n));
                bool plates = n == "Medias de lana"; // leg armour over the wool stockings: aim at the knee and shin
                body.SetLegPlates(plates, LegPlateSteel);
                yield return null;
                Vector3 at = plates ? rl.position : kneeAt;
                Vector3 from = plates ? at - lrAxis * CatalogSeatedPlatesDist + Vector3.up * CatalogSeatedLift : sideFrom;
                seated.Add(HumanBodyGalleryTests.Shot("medias_raras_sentada", from, at, CatalogSeatedFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            }
            lu.localRotation = lu0; ru.localRotation = ru0; ll.localRotation = ll0; rl.localRotation = rl0;
            body.SetLegPlates(false, LegPlateSteel);

            // Leg armour stands on its own: on bare legs, and gone when taken off.
            body.SetStocking(StockingLook.None);
            body.SetLegPlates(true, LegPlateSteel);
            yield return null;
            if (body.LegPlatesRenderer == null || body.LegPlatesRenderer.sharedMesh.vertexCount == 0) problems.Add("leg plates did not build on bare legs");
            body.SetLegPlates(false, LegPlateSteel);
            if (body.LegPlatesRenderer != null) problems.Add("leg plates stayed after taking them off");
            var seatedSheet = CombineHorizontal(seated.ToArray());
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_raras_sentada.png"), seatedSheet.EncodeToPNG());
            Object.Destroy(seatedSheet);
            foreach (var t in seated) Object.Destroy(t);

            for (int s = 0; s * CatalogPanelsPerSheet < panels.Count; s++)
            {
                int n = Mathf.Min(CatalogPanelsPerSheet, panels.Count - s * CatalogPanelsPerSheet);
                var sheet = CombineHorizontal(panels.GetRange(s * CatalogPanelsPerSheet, n).ToArray());
                File.WriteAllBytes(Path.Combine(GalleryFolder, $"unity_medias_catalogo_{s + 1}.png"), sheet.EncodeToPNG());
                Object.Destroy(sheet);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in panels) if (t != null) Object.Destroy(t);
            CleanupObjects(cleanup);
        }
    }

    const string FirstMenEntry = "Calcetines tobilleros"; // the men's socks and hose start here in the catalog

    // The men's socks and hose on a man: each turns on and keeps its ring or tights; one gallery sheet.
    [UnityTest, Timeout(120000)]
    public IEnumerator MenSocksGallerySheet()
    {
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var panels = new List<Texture2D>();
        try
        {
            BuildStageAndLights(cleanup);
            var holder = new GameObject("StockingCatalogMan");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, false);
            body.Apply(new CharacterLook { Female = false }, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null;

            var lu = body.Bone("LeftUpperLeg");
            var ru = body.Bone("RightUpperLeg");
            Vector3 lrAxis = (lu.position - ru.position).normalized;
            Vector3 worldForward = Vector3.ProjectOnPlane(body.Bone("LeftToes").position - body.Bone("LeftFoot").position, Vector3.up).normalized;
            Vector3 look = Stage + Vector3.up * CatalogLookY;
            Vector3 camFrom = look + (worldForward - lrAxis * CatalogThreeQuarter).normalized * CatalogCamDist;
            int first = System.Array.FindIndex(StockingCatalog.All, e => e.Name == FirstMenEntry);
            Assert.GreaterOrEqual(first, 0, "the men's socks are missing from the catalog");
            body.SetStocking(StockingCatalog.All[first].Look);
            yield return null;
            Object.Destroy(HumanBodyGalleryTests.Shot("medias_hombre_calentar", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            for (int i = first; i < StockingCatalog.All.Length; i++)
            {
                var (name, sl) = StockingCatalog.All[i];
                body.SetStocking(sl);
                yield return null;
                if (!body.HasStocking) problems.Add($"{name}: stocking did not turn on");
                if (sl.Tights != (body.StockingRingRenderer == null)) problems.Add($"{name}: band ring {(sl.Tights ? "left on tights" : "missing")}");
                panels.Add(HumanBodyGalleryTests.Shot($"medias_hombre_{i}", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            }
            var sheet = CombineHorizontal(panels.ToArray());
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_hombre.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in panels) if (t != null) Object.Destroy(t);
            CleanupObjects(cleanup);
        }
    }

    const float HairShotLift = 0.08f; // camera height above the head bone for the hair check (m)
    const float HairShotDist = 0.7f; // hair check camera distance in front of the head (m)
    const float HairShotFov = 30f; // hair check field of view (deg)
    const int HairShotSize = 256; // hair check render size (px)
    const int MinHairPixels = 500; // pixels that must change when the hair is hidden
    const string HairCheckStyle = "lacio_cintura"; // long straight hair

    // Hair has no UV5: the shader read its missing w as 1 (band ring) and clipped all of it. It must draw with and without stockings.
    [UnityTest]
    public IEnumerator HairIsNotTakenForABandRing()
    {
        var cleanup = new List<Object>();
        var problems = new List<string>();
        try
        {
            BuildStageAndLights(cleanup);
            var holder = new GameObject("StockingHairWoman");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            body.Apply(new CharacterLook { Female = true }, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            body.SetHair(HairCheckStyle);
            yield return null;
            yield return null;
            Assert.IsNotNull(body.HairRenderer, "the body has no hair to check");
            var head = body.Bone("Head");
            Vector3 forward = Vector3.ProjectOnPlane(body.Bone("LeftToes").position - body.Bone("LeftFoot").position, Vector3.up).normalized;
            Vector3 at = head.position + Vector3.up * HairShotLift;
            Vector3 from = at + forward * HairShotDist;
            foreach (var look in new[] { StockingLook.None, StockingCatalog.All[0].Look, StockingCatalog.All[5].Look })
            {
                body.SetStocking(look);
                body.HairRenderer.enabled = true;
                yield return null;
                var withHair = HumanBodyGalleryTests.Shot("medias_pelo_con", from, at, HairShotFov, HairShotSize, HairShotSize, problems);
                body.HairRenderer.enabled = false;
                yield return null;
                var without = HumanBodyGalleryTests.Shot("medias_pelo_sin", from, at, HairShotFov, HairShotSize, HairShotSize, problems);
                body.HairRenderer.enabled = true;
                var a = withHair.GetPixels32();
                var b = without.GetPixels32();
                int changed = 0;
                for (int i = 0; i < a.Length; i++)
                    if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 30) changed++;
                Object.Destroy(withHair);
                Object.Destroy(without);
                if (changed < MinHairPixels) problems.Add($"stocking on = {look.Color.a > 0.5f}: hair changed only {changed} pixels");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    static Material FindBodySkinMaterial(HumanBody body)
    {
        foreach (var mat in body.SkinRenderer.sharedMaterials)
            if (mat != null && mat.HasProperty("_SkinPart") && Mathf.Abs(mat.GetFloat("_SkinPart") - 1f) < 0.1f)
                return mat;
        return null;
    }

    const float MixedNearDist = 0.9f; // close camera for the fine fishnet distance panels (m)
    const float MixedFarDist = 6f; // far camera for the fine fishnet distance panels (m)
    const float MixedMidDist = 3.5f; // middle camera for the fine fishnet distance panels (m)

    // A different stocking on each leg: one band ring per leg holding only that leg; tights go on both legs;
    // gallery sheet with mixed pairs and the fine fishnet near, middle and far.
    [UnityTest, Timeout(240000)]
    public IEnumerator MixedLegsAndFarNet()
    {
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var panels = new List<Texture2D>();
        try
        {
            BuildStageAndLights(cleanup);
            var holder = new GameObject("StockingMixedWoman");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            var neutralLook = new CharacterLook { Female = true };
            neutralLook.Set("thighs", ThighsNeutralSlider);
            body.Apply(neutralLook, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null; // a fresh body is not drawn in its first frame after a domain reload

            var lu = body.Bone("LeftUpperLeg");
            var ru = body.Bone("RightUpperLeg");
            Vector3 lrAxis = (lu.position - ru.position).normalized;
            Vector3 worldForward = Vector3.ProjectOnPlane(body.Bone("LeftToes").position - body.Bone("LeftFoot").position, Vector3.up).normalized;
            Vector3 look = Stage + Vector3.up * CatalogLookY;
            Vector3 camDir = (worldForward - lrAxis * CatalogThreeQuarter).normalized;
            Vector3 camFrom = look + camDir * CatalogCamDist;
            StockingLook Find(string name) => System.Array.Find(StockingCatalog.All, e => e.Name == name).Look;
            body.SetStocking(Find("Medias de rayas"));
            yield return null;
            Object.Destroy(HumanBodyGalleryTests.Shot("medias_piernas_calentar", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));

            var pink = Find("Medias de colegiala");
            pink.Color = new Color(0.97f, 0.58f, 0.72f, 1f);
            var pairs = new (string name, StockingLook left, StockingLook right)[]
            {
                ("rayas_colegiala", Find("Medias de rayas"), pink),
                ("mono_red", Find("Medias con moño"), Find("Medias de red")),
                ("ligas_nada", Find("Medias con ligas"), StockingLook.None),
                ("nada_bucanera", StockingLook.None, Find("Bucaneras de dos rayas")),
            };
            foreach (var (name, left, right) in pairs)
            {
                body.SetStocking(left, right);
                yield return null;
                bool onL = left.Color.a > 0.5f, onR = right.Color.a > 0.5f;
                if (body.StockingLeft.Color.a > 0.5f != onL || body.StockingRight.Color.a > 0.5f != onR)
                    problems.Add($"{name}: worn legs do not match the request");
                var ringL = onL ? body.StockingRingRenderer : null;
                var ringR = onR ? (onL ? body.StockingRingRendererRight : body.StockingRingRenderer) : null;
                if (onL) CheckOneLegRing(name + " left", ringL, -1f, left.BowColor.a > 0.5f, problems);
                if (onR) CheckOneLegRing(name + " right", ringR, 1f, right.BowColor.a > 0.5f, problems);
                if (!onL && !onR && body.StockingRingRenderer != null) problems.Add($"{name}: ring left on bare legs");
                panels.Add(HumanBodyGalleryTests.Shot($"medias_piernas_{name}", camFrom, look, CatalogFov, CatalogPanelWidth, CatalogPanelHeight, problems));
            }

            // Tights are one garment: asked for on one leg, they go on both and need no ring.
            body.SetStocking(Find("Pantimedias gruesas"), StockingLook.None);
            yield return null;
            if (!body.StockingLeft.Tights || !body.StockingRight.Tights) problems.Add("tights on one leg did not go on both");
            if (body.StockingRingRenderer != null) problems.Add("tights built a band ring");

            // Fine fishnet near, middle and far: it should read as a dark net far away, not pale skin.
            body.SetStocking(Find("Medias de red"));
            yield return null;
            foreach (float dist in new[] { MixedNearDist, CatalogCamDist, MixedMidDist, MixedFarDist })
                panels.Add(HumanBodyGalleryTests.Shot($"medias_piernas_red_{dist:0.0}", look + camDir * dist, look, CatalogFov,
                    CatalogPanelWidth, CatalogPanelHeight, problems)); // same FOV: the legs shrink with distance

            var sheet = CombineHorizontal(panels.ToArray());
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_medias_piernas.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in panels) if (t != null) Object.Destroy(t);
            CleanupObjects(cleanup);
        }
    }

    // A one-leg band ring: present, every vertex on that leg's side (sign of mesh x), a bow only when asked.
    static void CheckOneLegRing(string name, SkinnedMeshRenderer ring, float sign, bool bow, List<string> problems)
    {
        if (ring == null || ring.sharedMesh == null) { problems.Add($"{name}: band ring missing"); return; }
        var verts = ring.sharedMesh.vertices;
        int wrong = 0;
        foreach (var v in verts) if (v.x * sign < 0f) wrong++;
        if (wrong > 0) problems.Add($"{name}: {wrong} of {verts.Length} ring vertices on the other leg");
        var uv5 = new List<Vector4>();
        ring.sharedMesh.GetUVs(5, uv5);
        int bowVerts = uv5.FindAll(u => u.w > 1.5f).Count;
        if (bow != (bowVerts > 0)) problems.Add($"{name}: {bowVerts} bow vertices");
    }

    static float PickSign(Transform joint, Transform child, Vector3 worldAxis, Vector3 desiredMoveDir)
    {
        Quaternion saved = joint.localRotation;
        Vector3 restChild = child.position;
        joint.rotation = Quaternion.AngleAxis(PoseSignProbeDeg, worldAxis) * joint.rotation;
        Vector3 delta = child.position - restChild;
        joint.localRotation = saved;
        return Vector3.Dot(delta, desiredMoveDir) >= 0f ? 1f : -1f;
    }

    static int CountSkinPixelsBelowY(Texture2D image, Vector3 camFrom, Vector3 camLook, float fov, float cutoffWorldY)
    {
        float dist = Vector3.Distance(camFrom, camLook);
        float halfH = dist * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        float frac = Mathf.Clamp01((cutoffWorldY - (camLook.y - halfH)) / (2f * halfH));
        int maxRow = Mathf.Clamp(Mathf.FloorToInt(frac * image.height), 0, image.height);
        var pixels = image.GetPixels32();
        int width = image.width;
        int count = 0;
        for (int y = 0; y < maxRow; y++)
        {
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                Color32 p = pixels[row + x];
                if (p.r >= SkinMinR && p.r > p.g && p.g >= p.b && (p.r - p.b) >= SkinMinRedBlueDiff)
                    count++;
            }
        }
        return count;
    }

    static Texture2D CombineHorizontal(Texture2D[] panels)
    {
        int totalWidth = 0;
        int height = 0;
        for (int i = 0; i < panels.Length; i++)
        {
            totalWidth += panels[i].width;
            height = Mathf.Max(height, panels[i].height);
        }
        var combined = new Texture2D(totalWidth, height, TextureFormat.RGBA32, false);
        int x = 0;
        for (int i = 0; i < panels.Length; i++)
        {
            combined.SetPixels32(x, 0, panels[i].width, panels[i].height, panels[i].GetPixels32());
            x += panels[i].width;
        }
        combined.Apply();
        return combined;
    }

    static void BuildStageAndLights(List<Object> cleanup)
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * FloorDropY;
        floor.transform.localScale = new Vector3(FloorSizeX, FloorSizeY, FloorSizeZ);
        floor.GetComponent<Renderer>().material.color = new Color(FloorColorR, FloorColorG, FloorColorB);
        cleanup.Add(floor);

        var keyLight = new GameObject("QA Stocking Key Light").AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.intensity = KeyLightIntensity;
        keyLight.transform.rotation = Quaternion.Euler(KeyLightPitch, KeyLightYaw, 0f);
        cleanup.Add(keyLight.gameObject);

        var fillLight = new GameObject("QA Stocking Fill Light").AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = FillLightIntensity;
        fillLight.transform.rotation = Quaternion.Euler(FillLightPitch, FillLightYaw, 0f);
        cleanup.Add(fillLight.gameObject);
    }

    static void CleanupObjects(List<Object> cleanup)
    {
        for (int i = 0; i < cleanup.Count; i++)
            if (cleanup[i] != null) Object.Destroy(cleanup[i]);
    }
}

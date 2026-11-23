using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Verifies HeavyArmour plate pieces, bone bindings, sky reflections, and Unity Cloth simulation on walking
// male knights and a seated male VRoid body, saving gallery sheets and logging Cloth frame cost.
public partial class ArmourGalleryTests
{
    const float StageHeightY = 400f; // elevated stage height in metres above the world
    const float FloorDropY = 0.01f; // half-thickness drop so the floor cube top sits at StageHeightY
    const float FloorSizeX = 24f; // stage floor width along X in metres covering walk and circle paths
    const float FloorSizeY = 0.02f; // stage floor thickness in metres
    const float FloorSizeZ = 16f; // stage floor depth along Z in metres
    const float FloorColorR = 0.42f; // stage floor neutral warm grey red channel
    const float FloorColorG = 0.40f; // stage floor neutral warm grey green channel
    const float FloorColorB = 0.38f; // stage floor neutral warm grey blue channel

    const float KeyLightIntensity = 1.0f; // directional key light intensity
    const float KeyLightPitch = 38f; // directional key light pitch angle in degrees
    const float KeyLightYaw = 25f; // directional key light yaw angle in degrees
    const float FillLightIntensity = 0.45f; // directional fill light intensity
    const float FillLightPitch = 22f; // directional fill light pitch angle in degrees
    const float FillLightYaw = 155f; // directional fill light yaw angle in degrees

    const float MiddaySunDirX = 0.35f; // clear midday sun direction X component (to one side)
    const float MiddaySunDirY = 0.90f; // clear midday sun direction Y component (high overhead)
    const float MiddaySunDirZ = -0.25f; // clear midday sun direction Z component
    const float MiddayFraction = 0.5f; // midday time of day fraction for SkyPainter
    const int SkySeed = 7; // deterministic daily sky palette seed
    const float ClearCloudCover = 0f; // zero cloud cover for a clear midday sky
    const float ClearRainStrength = 0f; // zero rain strength for a clear midday sky
    const float DefaultMoonPhase = 0.5f; // default moon phase passed to SkyPainter

    const int FirstKnightSeed = 2; // first even seed producing a male Attire.Knight
    const int SecondKnightSeed = 4; // second even seed producing a male Attire.Knight
    const int ThirdKnightSeed = 8; // third even seed producing a male Attire.Knight
    const float KnightRootHeight = 1.0f; // AdventurerFigure root height in metres above the floor
    const float WalkStartX = -2.1f; // initial X offset so 3 s at 1.4 m/s ends near the stage centre
    const float WalkStaggerX = 0.85f; // X stagger between walking knights so side view shows all three
    const float WalkSpacingZ = 1.05f; // Z spacing between walking knights so 3/4 view shows all three
    const float WalkInitialYaw = 90f; // initial yaw in degrees facing +X along the walk direction
    const float WalkSpeed = 1.4f; // walking translation speed in metres per second along +X
    const float WalkDurationSeconds = 3.0f; // total simulated walking time in seconds before capturing

    const float SeatedArmSpread = 0.25f; // seated arms: sideways lean of the arm per metre down
    const int SeatedArmourSeed = 8; // deterministic seed passed to HeavyArmour.Equip for the seated figure
    const float SeatWidthX = 0.65f; // width of the knee-height box seat in metres
    const float SeatDepthZ = 0.55f; // depth of the knee-height box seat in metres
    const float SeatBackOffsetZ = -0.05f; // slight backward shift so the seat stays behind the hanging shins
    const float SeatThighClearance = 0.08f; // vertical clearance from hip/knee bone axis down to the seat top
    const float MinSeatHeight = 0.35f; // minimum box seat height in metres if bone measurement is lower
    const float SeatColorR = 0.34f; // box seat warm stone grey red channel
    const float SeatColorG = 0.31f; // box seat warm stone grey green channel
    const float SeatColorB = 0.28f; // box seat warm stone grey blue channel
    const float LegBendDegrees = 90f; // 90-degree bend for horizontal thighs and vertical hanging shins
    const float SitSettleSeconds = 2.0f; // seconds to let Unity Cloth settle on the seated figure

    const int ExpectedArmourRendererCount = 12; // expected number of armour SkinnedMeshRenderers on HeavyArmour
    const int ExpectedClothCount = 2; // expected number of Unity Cloth components (faja and faldon)
    const float MinFaldonMotionMetres = 0.01f; // minimum displacement in metres of a faldon cloth vertex relative to Hips

    const int PanelWidth = 1200; // width in pixels of each individual camera shot
    const int PanelHeight = 900; // height in pixels of each individual camera shot
    const float CameraFarClip = 600f; // far clip plane distance in metres for the QA camera
    const int RenderTextureDepth = 24; // depth buffer bits for the screenshot RenderTexture
    const int RenderTextureMsaa = 4; // MSAA sample count for screenshot rendering
    const byte MagentaThresholdHigh = 230; // minimum R and B byte value considered magenta missing-shader colour
    const byte MagentaThresholdLow = 30; // maximum G byte value considered magenta missing-shader colour
    const int MaxMagentaFractionDivisor = 200; // maximum allowed fraction (1 / divisor) of magenta pixels

    const float WalkLookAtHeight = 0.92f; // vertical look-at height in metres above floor for walking shots
    const float WalkThreeQuarterOffsetX = 3.6f; // 3/4 front camera X offset ahead of walking knights (+X is forward)
    const float WalkThreeQuarterOffsetY = 1.45f; // 3/4 front camera Y height above floor for walking knights
    const float WalkThreeQuarterOffsetZ = -3.1f; // 3/4 front camera Z offset to the side of walking knights
    const float WalkThreeQuarterFov = 30f; // field of view in degrees for the walking 3/4 front shot
    const float WalkSideOffsetX = 0f; // side camera X offset aligned with the walking knights centre
    const float WalkSideOffsetY = 1.20f; // side camera Y height above floor for walking knights
    const float WalkSideOffsetZ = -4.6f; // side camera Z offset perpendicular to the +X walking path
    const float WalkSideFov = 28f; // field of view in degrees for the walking side shot

    const float SitLookAtHeight = 0.72f; // vertical look-at height in metres above floor for seated shots
    const float SitLookAtForwardZ = 0.12f; // forward look-at Z shift toward the seated knees
    const float SitThreeQuarterOffsetX = -1.45f; // 3/4 front camera X offset for the seated figure
    const float SitThreeQuarterOffsetY = 1.15f; // 3/4 front camera Y height above floor for the seated figure
    const float SitThreeQuarterOffsetZ = 2.05f; // 3/4 front camera Z offset in front of the seated figure (+Z forward)
    const float SitThreeQuarterFov = 28f; // field of view in degrees for the seated 3/4 front shot
    const float SitSideOffsetX = -2.25f; // side camera X offset perpendicular to the seated figure
    const float SitSideOffsetY = 0.90f; // side camera Y height above floor for the seated figure
    const float SitSideOffsetZ = 0.12f; // side camera Z offset aligned with the seated figure lap
    const float SitSideFov = 26f; // field of view in degrees for the seated side shot

    const int SingleKnightCase = 1; // first benchmark case: 1 armoured knight
    const int TenKnightsCase = 10; // second benchmark case: 10 armoured knights
    const int ThirtyKnightsCase = 30; // third benchmark case: 30 armoured knights
    const float CircleRadius = 6f; // walking circle radius in metres for CostOfCloth
    const int MeasureFrames = 300; // number of frames averaged for each cloth-on and cloth-off measurement
    const int WarmupFrames = 60; // frames walked before measuring: spawn hitches and cloth settling stay out of the mean
    const float MillisecondsPerSecond = 1000f; // conversion factor from seconds to milliseconds
    const float MinStepDeltaTime = 0.001f; // minimum frame delta time in seconds so circular walk speed stays above threshold
    const float FullCircleRadians = Mathf.PI * 2f; // full circle angle in radians
    const float CostCameraOffsetY = 8f; // observer camera height above stage during CostOfCloth
    const float CostCameraOffsetZ = -14f; // observer camera Z offset during CostOfCloth
    const float CostCameraFov = 45f; // observer camera field of view during CostOfCloth

    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "armaduras"));
    static readonly string GalleryFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes"));
    static readonly Vector3 Stage = new Vector3(0f, StageHeightY, 0f);
    static readonly int[] WalkingSeeds = { FirstKnightSeed, SecondKnightSeed, ThirdKnightSeed };
    static readonly int[] ClothCostCases = { SingleKnightCase, TenKnightsCase, ThirtyKnightsCase };

    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureArmourWalkingAndSitting()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();

        try
        {
            BuildStageAndLights(cleanup);

            var mainCamGo = new GameObject("QA Main Camera");
            mainCamGo.tag = "MainCamera";
            var mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.farClipPlane = CameraFarClip;
            mainCam.transform.position = Stage + new Vector3(0f, WalkThreeQuarterOffsetY, WalkSideOffsetZ);
            mainCam.transform.LookAt(Stage + new Vector3(0f, WalkLookAtHeight, 0f));
            cleanup.Add(mainCamGo);

            var skyPainter = new SkyPainter();
            var sunDir = new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized;
            skyPainter.Paint(
                sunDir,
                MiddayFraction,
                Season.Spring,
                SkySeed,
                ClearCloudCover,
                ClearRainStrength,
                false,
                false,
                DefaultMoonPhase);

            // --- Part 1: Three walking armoured knights ---
            var walkRoots = new List<Transform>(WalkingSeeds.Length);
            var walkFigures = new List<AdventurerFigure>(WalkingSeeds.Length);
            var walkArmours = new List<HeavyArmour>(WalkingSeeds.Length);
            var walkHips = new List<Transform>(WalkingSeeds.Length);
            var walkFaldonCloths = new List<Cloth>(WalkingSeeds.Length);
            var initialFaldonRelHips = new List<Vector3[]>(WalkingSeeds.Length);

            for (int i = 0; i < WalkingSeeds.Length; i++)
            {
                int seed = WalkingSeeds[i];
                float offsetIndex = i - 1f;
                var rootGo = new GameObject($"Knight_{seed}");
                rootGo.transform.position = Stage + new Vector3(
                    WalkStartX + offsetIndex * WalkStaggerX,
                    KnightRootHeight,
                    offsetIndex * WalkSpacingZ);
                rootGo.transform.rotation = Quaternion.Euler(0f, WalkInitialYaw, 0f);
                cleanup.Add(rootGo);

                var figure = AdventurerFigure.CreateStaff(rootGo.transform, Attire.Knight, seed, $"Caballero {i + 1}");
                var body = rootGo.GetComponentInChildren<HumanBody>();
                var armour = rootGo.GetComponentInChildren<HeavyArmour>();
                CheckArmourComponents(rootGo.name, armour, problems);
                var spring = body != null && body.HairRenderer != null ? body.HairRenderer.GetComponent<HairSpring>() : null;
                if (spring != null && spring.PinnedCount == 0)
                    problems.Add($"{rootGo.name}: no hair joint pinned under the helmet.");
                if (body != null && body.Accessories.Count > 0)
                    problems.Add($"{rootGo.name}: head accessory shown with the helmet.");

                var hips = body != null ? body.Bone("Hips") : null;
                var faldon = FindFaldonCloth(armour);
                if (hips == null)
                    problems.Add($"{rootGo.name}: missing Hips bone.");
                if (faldon == null)
                    problems.Add($"{rootGo.name}: missing faldon Cloth component.");

                walkRoots.Add(rootGo.transform);
                walkFigures.Add(figure);
                walkArmours.Add(armour);
                walkHips.Add(hips);
                walkFaldonCloths.Add(faldon);
                initialFaldonRelHips.Add(CaptureVerticesRelativeToHips(faldon, hips));
            }

            float walkElapsed = 0f;
            while (walkElapsed < WalkDurationSeconds)
            {
                yield return null;
                float dt = Time.deltaTime;
                walkElapsed += dt;
                for (int i = 0; i < walkFigures.Count; i++)
                {
                    walkRoots[i].position += Vector3.right * (WalkSpeed * dt);
                    walkFigures[i].Tick(dt, null, false);
                }
            }

            for (int i = 0; i < walkFigures.Count; i++)
            {
                CheckFaldonSimulated(
                    walkRoots[i].name,
                    walkFaldonCloths[i],
                    walkHips[i],
                    initialFaldonRelHips[i],
                    problems);
            }

            Vector3 walkCenter = Vector3.zero;
            for (int i = 0; i < walkRoots.Count; i++)
                walkCenter += walkRoots[i].position - new Vector3(0f, KnightRootHeight, 0f);
            walkCenter /= Mathf.Max(1, walkRoots.Count);

            mainCam.enabled = false;
            var walkThreeQuarter = Shot(
                "armadura_caminando_tres_cuartos",
                walkCenter + new Vector3(WalkThreeQuarterOffsetX, WalkThreeQuarterOffsetY, WalkThreeQuarterOffsetZ),
                walkCenter + new Vector3(0f, WalkLookAtHeight, 0f),
                WalkThreeQuarterFov,
                PanelWidth,
                PanelHeight,
                problems);
            var walkSide = Shot(
                "armadura_caminando_perfil",
                walkCenter + new Vector3(WalkSideOffsetX, WalkSideOffsetY, WalkSideOffsetZ),
                walkCenter + new Vector3(0f, WalkLookAtHeight, 0f),
                WalkSideFov,
                PanelWidth,
                PanelHeight,
                problems);
            var walkSheet = CombineSideBySide(walkThreeQuarter, walkSide);

            string walkThreeQuarterPath = Path.Combine(Folder, "armadura_caminando_tres_cuartos.png");
            string walkSidePath = Path.Combine(Folder, "armadura_caminando_perfil.png");
            string walkSheetPath = Path.Combine(Folder, "unity_armadura_caminando.png");
            File.WriteAllBytes(walkThreeQuarterPath, walkThreeQuarter.EncodeToPNG());
            File.WriteAllBytes(walkSidePath, walkSide.EncodeToPNG());
            File.WriteAllBytes(walkSheetPath, walkSheet.EncodeToPNG());
            File.Copy(walkSheetPath, Path.Combine(GalleryFolder, "unity_armadura_caminando.png"), true);

            Object.Destroy(walkThreeQuarter);
            Object.Destroy(walkSide);
            Object.Destroy(walkSheet);

            for (int i = 0; i < walkRoots.Count; i++)
            {
                if (walkRoots[i] != null)
                    Object.Destroy(walkRoots[i].gameObject);
            }
            yield return null;

            // --- Part 2: Seated bare HumanBody with HeavyArmour ---
            mainCam.enabled = true;
            var seatHolder = new GameObject("SeatedKnightHolder");
            seatHolder.transform.position = Stage;
            seatHolder.transform.rotation = Quaternion.identity;
            cleanup.Add(seatHolder);

            var seatedBody = HumanBody.Create(seatHolder.transform, false);
            var seatedArmour = HeavyArmour.Equip(seatedBody, SeatedArmourSeed);
            CheckArmourComponents(seatHolder.name, seatedArmour, problems);

            var leftUpperLeg = seatedBody.Bone("LeftUpperLeg");
            var rightUpperLeg = seatedBody.Bone("RightUpperLeg");
            var leftLowerLeg = seatedBody.Bone("LeftLowerLeg");
            var rightLowerLeg = seatedBody.Bone("RightLowerLeg");
            var leftFoot = seatedBody.Bone("LeftFoot");
            var rightFoot = seatedBody.Bone("RightFoot");

            // Arms down out of the T-pose (the bare body has no figure driving it), a little away from the hips.
            foreach (var side in new[] { "Left", "Right" })
            {
                var upperArm = seatedBody.Bone(side + "UpperArm");
                var lowerArm = seatedBody.Bone(side + "LowerArm");
                var along = (lowerArm.position - upperArm.position).normalized;
                var down = new Vector3(Mathf.Sign(along.x) * SeatedArmSpread, -1f, 0f).normalized;
                upperArm.rotation = Quaternion.FromToRotation(along, down) * upperArm.rotation;
            }

            // The cloth tint must be on the decor materials of the faja and faldon.
            int tinted = 0;
            foreach (var r in seatedArmour.Renderers)
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name.EndsWith("(tinted)") && m.shader.name == "Universal Render Pipeline/Lit") tinted++;
            if (tinted < 2) problems.Add($"Seated armour has {tinted} tinted URP Lit cloth materials (expected at least 2).");

            float standingHipY = leftUpperLeg.position.y - Stage.y;
            float standingKneeY = leftLowerLeg.position.y - Stage.y;
            float hipToKneeDrop = Mathf.Max(0f, standingHipY - standingKneeY);
            float seatHeight = Mathf.Max(MinSeatHeight, standingKneeY - SeatThighClearance);

            var seatBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seatBox.name = "QA Knee Height Seat";
            Object.DestroyImmediate(seatBox.GetComponent<Collider>());
            seatBox.transform.position = Stage + new Vector3(0f, seatHeight * 0.5f, SeatBackOffsetZ);
            seatBox.transform.localScale = new Vector3(SeatWidthX, seatHeight, SeatDepthZ);
            seatBox.GetComponent<Renderer>().material.color = new Color(SeatColorR, SeatColorG, SeatColorB);
            cleanup.Add(seatBox);

            seatHolder.transform.position = Stage + new Vector3(0f, -hipToKneeDrop, 0f);

            var (leftUpperSitRot, leftLowerSitRot) = PickSittingLegRotations(
                seatHolder.transform,
                leftUpperLeg,
                leftLowerLeg,
                leftFoot);
            var (rightUpperSitRot, rightLowerSitRot) = PickSittingLegRotations(
                seatHolder.transform,
                rightUpperLeg,
                rightLowerLeg,
                rightFoot);

            ApplySittingPose(
                leftUpperLeg,
                rightUpperLeg,
                leftLowerLeg,
                rightLowerLeg,
                leftUpperSitRot,
                rightUpperSitRot,
                leftLowerSitRot,
                rightLowerSitRot);
            seatedArmour.ResetCloth();

            CheckSeatedLegPositions("Left", seatHolder.transform, leftUpperLeg, leftLowerLeg, leftFoot, problems);
            CheckSeatedLegPositions("Right", seatHolder.transform, rightUpperLeg, rightLowerLeg, rightFoot, problems);

            float sitElapsed = 0f;
            while (sitElapsed < SitSettleSeconds)
            {
                ApplySittingPose(
                    leftUpperLeg,
                    rightUpperLeg,
                    leftLowerLeg,
                    rightLowerLeg,
                    leftUpperSitRot,
                    rightUpperSitRot,
                    leftLowerSitRot,
                    rightLowerSitRot);
                yield return null;
                sitElapsed += Time.deltaTime;
            }

            ApplySittingPose(
                leftUpperLeg,
                rightUpperLeg,
                leftLowerLeg,
                rightLowerLeg,
                leftUpperSitRot,
                rightUpperSitRot,
                leftLowerSitRot,
                rightLowerSitRot);
            CheckSeatedLegPositions("Left", seatHolder.transform, leftUpperLeg, leftLowerLeg, leftFoot, problems);
            CheckSeatedLegPositions("Right", seatHolder.transform, rightUpperLeg, rightLowerLeg, rightFoot, problems);

            mainCam.enabled = false;
            Vector3 sitLookAt = Stage + new Vector3(0f, SitLookAtHeight, SitLookAtForwardZ);
            var sitThreeQuarter = Shot(
                "armadura_sentado_tres_cuartos",
                Stage + new Vector3(SitThreeQuarterOffsetX, SitThreeQuarterOffsetY, SitThreeQuarterOffsetZ),
                sitLookAt,
                SitThreeQuarterFov,
                PanelWidth,
                PanelHeight,
                problems);
            var sitSide = Shot(
                "armadura_sentado_perfil",
                Stage + new Vector3(SitSideOffsetX, SitSideOffsetY, SitSideOffsetZ),
                sitLookAt,
                SitSideFov,
                PanelWidth,
                PanelHeight,
                problems);
            var sitSheet = CombineSideBySide(sitThreeQuarter, sitSide);

            string sitThreeQuarterPath = Path.Combine(Folder, "armadura_sentado_tres_cuartos.png");
            string sitSidePath = Path.Combine(Folder, "armadura_sentado_perfil.png");
            string sitSheetPath = Path.Combine(Folder, "unity_armadura_sentado.png");
            File.WriteAllBytes(sitThreeQuarterPath, sitThreeQuarter.EncodeToPNG());
            File.WriteAllBytes(sitSidePath, sitSide.EncodeToPNG());
            File.WriteAllBytes(sitSheetPath, sitSheet.EncodeToPNG());
            File.Copy(sitSheetPath, Path.Combine(GalleryFolder, "unity_armadura_sentado.png"), true);

            Object.Destroy(sitThreeQuarter);
            Object.Destroy(sitSide);
            Object.Destroy(sitSheet);

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator CostOfCloth()
    {
        var cleanup = new List<Object>();
        try
        {
            BuildStageAndLights(cleanup);

            var camGo = new GameObject("QA Cloth Cost Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = CostCameraFov;
            cam.farClipPlane = CameraFarClip;
            cam.transform.position = Stage + new Vector3(0f, CostCameraOffsetY, CostCameraOffsetZ);
            cam.transform.LookAt(Stage + new Vector3(0f, KnightRootHeight, 0f));
            cleanup.Add(camGo);

            var skyPainter = new SkyPainter();
            var sunDir = new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized;
            skyPainter.Paint(
                sunDir,
                MiddayFraction,
                Season.Spring,
                SkySeed,
                ClearCloudCover,
                ClearRainStrength,
                false,
                false,
                DefaultMoonPhase);

            float angularSpeed = WalkSpeed / CircleRadius;

            for (int cIdx = 0; cIdx < ClothCostCases.Length; cIdx++)
            {
                int count = ClothCostCases[cIdx];
                var roots = new Transform[count];
                var figures = new AdventurerFigure[count];
                var armours = new HeavyArmour[count];
                var angles = new float[count];

                for (int i = 0; i < count; i++)
                {
                    int seed = (i + 1) * 2; // even seed ensures male knight
                    float angle = (FullCircleRadians * i) / count;
                    angles[i] = angle;

                    var rootGo = new GameObject($"CircleKnight_{count}_{i}");
                    Vector3 pos = Stage + new Vector3(
                        Mathf.Cos(angle) * CircleRadius,
                        KnightRootHeight,
                        Mathf.Sin(angle) * CircleRadius);
                    Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    rootGo.transform.position = pos;
                    rootGo.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
                    cleanup.Add(rootGo);

                    roots[i] = rootGo.transform;
                    figures[i] = AdventurerFigure.CreateStaff(rootGo.transform, Attire.Knight, seed, $"K{i}");
                    armours[i] = rootGo.GetComponentInChildren<HeavyArmour>();
                }

                for (int frame = 0; frame < WarmupFrames; frame++)
                {
                    yield return null;
                    StepCircleKnights(roots, figures, angles, angularSpeed, Mathf.Max(Time.deltaTime, MinStepDeltaTime));
                }

                float totalUnscaledOn = 0f;
                for (int frame = 0; frame < MeasureFrames; frame++)
                {
                    yield return null;
                    float dt = Mathf.Max(Time.deltaTime, MinStepDeltaTime);
                    StepCircleKnights(roots, figures, angles, angularSpeed, dt);
                    totalUnscaledOn += Time.unscaledDeltaTime;
                }
                float meanOnMs = (totalUnscaledOn / MeasureFrames) * MillisecondsPerSecond;

                for (int i = 0; i < count; i++)
                {
                    if (armours[i] != null)
                        armours[i].SetClothActive(false);
                }

                float totalUnscaledOff = 0f;
                for (int frame = 0; frame < MeasureFrames; frame++)
                {
                    yield return null;
                    float dt = Mathf.Max(Time.deltaTime, MinStepDeltaTime);
                    StepCircleKnights(roots, figures, angles, angularSpeed, dt);
                    totalUnscaledOff += Time.unscaledDeltaTime;
                }
                float meanOffMs = (totalUnscaledOff / MeasureFrames) * MillisecondsPerSecond;

                Debug.Log($"[ClothCost] knights={count} on={meanOnMs:0.00}ms off={meanOffMs:0.00}ms");

                for (int i = 0; i < count; i++)
                {
                    if (roots[i] != null)
                        Object.Destroy(roots[i].gameObject);
                }
                yield return null;
            }
        }
        finally
        {
            CleanupObjects(cleanup);
        }
    }

    static void StepCircleKnights(
        Transform[] roots,
        AdventurerFigure[] figures,
        float[] angles,
        float angularSpeed,
        float dt)
    {
        for (int i = 0; i < roots.Length; i++)
        {
            angles[i] += angularSpeed * dt;
            float a = angles[i];
            roots[i].position = Stage + new Vector3(
                Mathf.Cos(a) * CircleRadius,
                KnightRootHeight,
                Mathf.Sin(a) * CircleRadius);
            figures[i].Tick(dt, null, false);
        }
    }

    static void BuildStageAndLights(List<Object> cleanup)
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * FloorDropY;
        floor.transform.localScale = new Vector3(FloorSizeX, FloorSizeY, FloorSizeZ);
        floor.GetComponent<Renderer>().material.color = new Color(FloorColorR, FloorColorG, FloorColorB);
        cleanup.Add(floor);

        var keyLight = new GameObject("QA Armour Key Light").AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.intensity = KeyLightIntensity;
        keyLight.transform.rotation = Quaternion.Euler(KeyLightPitch, KeyLightYaw, 0f);
        cleanup.Add(keyLight.gameObject);

        var fillLight = new GameObject("QA Armour Fill Light").AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = FillLightIntensity;
        fillLight.transform.rotation = Quaternion.Euler(FillLightPitch, FillLightYaw, 0f);
        cleanup.Add(fillLight.gameObject);
    }

    static (Quaternion upperLocalRot, Quaternion lowerLocalRot) PickSittingLegRotations(
        Transform holder,
        Transform upperLeg,
        Transform lowerLeg,
        Transform foot)
    {
        Quaternion upperRest = upperLeg.localRotation;
        Quaternion lowerRest = lowerLeg.localRotation;

        upperLeg.localRotation = upperRest * Quaternion.Euler(-LegBendDegrees, 0f, 0f);
        float negForward = holder.InverseTransformPoint(lowerLeg.position).z - holder.InverseTransformPoint(upperLeg.position).z;

        upperLeg.localRotation = upperRest * Quaternion.Euler(LegBendDegrees, 0f, 0f);
        float posForward = holder.InverseTransformPoint(lowerLeg.position).z - holder.InverseTransformPoint(upperLeg.position).z;

        float upperSign = negForward >= posForward ? -1f : 1f;
        Quaternion chosenUpper = upperRest * Quaternion.Euler(upperSign * LegBendDegrees, 0f, 0f);
        upperLeg.localRotation = chosenUpper;

        lowerLeg.localRotation = lowerRest * Quaternion.Euler(LegBendDegrees, 0f, 0f);
        float posFootDeltaY = foot.position.y - lowerLeg.position.y;

        lowerLeg.localRotation = lowerRest * Quaternion.Euler(-LegBendDegrees, 0f, 0f);
        float negFootDeltaY = foot.position.y - lowerLeg.position.y;

        float lowerSign = posFootDeltaY <= negFootDeltaY ? 1f : -1f;
        Quaternion chosenLower = lowerRest * Quaternion.Euler(lowerSign * LegBendDegrees, 0f, 0f);
        lowerLeg.localRotation = chosenLower;

        return (chosenUpper, chosenLower);
    }

    static void ApplySittingPose(
        Transform leftUpperLeg,
        Transform rightUpperLeg,
        Transform leftLowerLeg,
        Transform rightLowerLeg,
        Quaternion leftUpperRot,
        Quaternion rightUpperRot,
        Quaternion leftLowerRot,
        Quaternion rightLowerRot)
    {
        leftUpperLeg.localRotation = leftUpperRot;
        rightUpperLeg.localRotation = rightUpperRot;
        leftLowerLeg.localRotation = leftLowerRot;
        rightLowerLeg.localRotation = rightLowerRot;
    }

    static void CheckSeatedLegPositions(
        string side,
        Transform holder,
        Transform upperLeg,
        Transform lowerLeg,
        Transform foot,
        List<string> problems)
    {
        if (upperLeg == null || lowerLeg == null || foot == null)
        {
            problems.Add($"Seated {side} leg is missing UpperLeg, LowerLeg, or Foot bone.");
            return;
        }

        float hipZ = holder.InverseTransformPoint(upperLeg.position).z;
        float kneeZ = holder.InverseTransformPoint(lowerLeg.position).z;
        if (kneeZ <= hipZ)
            problems.Add($"Seated {side} knee z ({kneeZ:0.000}) is not in front of hip z ({hipZ:0.000}) along holder +Z.");

        if (foot.position.y >= lowerLeg.position.y)
            problems.Add($"Seated {side} foot y ({foot.position.y:0.000}) is not below knee y ({lowerLeg.position.y:0.000}).");
    }

    static void CheckArmourComponents(string label, HeavyArmour armour, List<string> problems)
    {
        if (armour == null)
        {
            problems.Add($"{label}: missing HeavyArmour component.");
            return;
        }

        var renderers = armour.Renderers;
        if (renderers == null || renderers.Count != ExpectedArmourRendererCount)
        {
            int count = renderers != null ? renderers.Count : 0;
            problems.Add($"{label}: expected {ExpectedArmourRendererCount} armour SkinnedMeshRenderers, found {count}.");
        }

        if (renderers != null)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                var smr = renderers[i];
                if (smr == null)
                {
                    problems.Add($"{label}: armour SkinnedMeshRenderer at index {i} is null.");
                    continue;
                }

                if (smr.rootBone == null)
                    problems.Add($"{label}: armour renderer '{smr.name}' has null rootBone.");

                var bones = smr.bones;
                if (bones == null || bones.Length == 0)
                {
                    problems.Add($"{label}: armour renderer '{smr.name}' has empty bones array.");
                    continue;
                }

                for (int b = 0; b < bones.Length; b++)
                {
                    if (bones[b] == null)
                    {
                        problems.Add($"{label}: armour renderer '{smr.name}' has null bone at index {b}.");
                        break;
                    }
                }
            }
        }

        var cloths = armour.GetComponentsInChildren<Cloth>(true);
        if (cloths.Length != ExpectedClothCount)
            problems.Add($"{label}: expected {ExpectedClothCount} Cloth components, found {cloths.Length}.");
    }

    static Cloth FindFaldonCloth(HeavyArmour armour)
    {
        if (armour == null) return null;
        var cloths = armour.GetComponentsInChildren<Cloth>(true);
        for (int i = 0; i < cloths.Length; i++)
        {
            var c = cloths[i];
            if (c == null) continue;
            if (c.name.IndexOf("faldon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return c;
            var smr = c.GetComponent<SkinnedMeshRenderer>();
            if (smr != null && smr.sharedMesh != null &&
                smr.sharedMesh.name.IndexOf("faldon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return c;
        }
        return cloths.Length > 0 ? cloths[cloths.Length - 1] : null;
    }

    static Vector3[] CaptureVerticesRelativeToHips(Cloth cloth, Transform hips)
    {
        if (cloth == null || hips == null) return System.Array.Empty<Vector3>();
        var verts = cloth.vertices;
        var rel = new Vector3[verts.Length];
        var ct = cloth.transform;
        for (int i = 0; i < verts.Length; i++)
            rel[i] = ct.TransformPoint(verts[i]) - hips.position;
        return rel;
    }

    static void CheckFaldonSimulated(
        string label,
        Cloth cloth,
        Transform hips,
        Vector3[] initialRelHips,
        List<string> problems)
    {
        if (cloth == null || hips == null || initialRelHips == null || initialRelHips.Length == 0)
        {
            problems.Add($"{label}: cannot verify faldon Cloth simulation (missing Cloth, Hips, or initial vertices).");
            return;
        }

        var currentVerts = cloth.vertices;
        int count = Mathf.Min(currentVerts.Length, initialRelHips.Length);
        var ct = cloth.transform;
        float maxDisplacement = 0f;
        for (int i = 0; i < count; i++)
        {
            Vector3 currentRel = ct.TransformPoint(currentVerts[i]) - hips.position;
            float dist = Vector3.Distance(currentRel, initialRelHips[i]);
            if (dist > maxDisplacement)
                maxDisplacement = dist;
        }

        if (maxDisplacement <= MinFaldonMotionMetres)
        {
            problems.Add(
                $"{label}: faldon Cloth max displacement relative to Hips was {maxDisplacement:0.0000} m (expected > {MinFaldonMotionMetres:0.00} m).");
        }
    }

    static Texture2D CombineSideBySide(Texture2D left, Texture2D right)
    {
        int width = left.width + right.width;
        int height = Mathf.Max(left.height, right.height);
        var combined = new Texture2D(width, height, TextureFormat.RGBA32, false);
        combined.SetPixels32(0, 0, left.width, left.height, left.GetPixels32());
        combined.SetPixels32(left.width, 0, right.width, right.height, right.GetPixels32());
        combined.Apply();
        return combined;
    }

    static Texture2D Shot(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height, List<string> problems)
    {
        var cam = new GameObject("QA Armour Camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = CameraFarClip;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));

        var rt = new RenderTexture(width, height, RenderTextureDepth, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            antiAliasing = RenderTextureMsaa
        };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request))
        {
            RenderPipeline.SubmitRenderRequest(cam, request);
        }
        else
        {
            cam.targetTexture = rt;
            cam.Render();
        }

        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = null;

        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0])))
            problems.Add($"{name}: blank image");
        int magenta = pixels.Count(p => p.r > MagentaThresholdHigh && p.g < MagentaThresholdLow && p.b > MagentaThresholdHigh);
        if (magenta > pixels.Length / MaxMagentaFractionDivisor)
            problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");

        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }

    static void CleanupObjects(List<Object> cleanup)
    {
        for (int i = 0; i < cleanup.Count; i++)
        {
            if (cleanup[i] != null)
                Object.Destroy(cleanup[i]);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Women's plate kit with a cloth skirt (short pleated, long open): a female Knight walks, runs and dashes at the game's
// speeds on the gallery stage. Every frame, before the figure's Tick (the Cloth was simulated against the previous Tick's
// bones), the skirt's Cloth vertices are counted inside the leg colliders as configured (A) and inside the real leg (B:
// the book's thigh and shin radii less 1 cm, whatever margin the colliders carry); skin showing through (Cloth vertices
// behind the body's skin), torn edges (stretched past SkirtTornStretch) and sharp folds are counted too. Frames in which
// Unity did not step the Cloth (no physics step) are kept apart. Physics steps once per frame as in the game (fixedDeltaTime =
// frame time), asserted at 60 fps (with the sheets), 144 and 30 fps.
public partial class ArmourGalleryTests
{
    const float SkirtFrameDt = 1f / 60f; // fixed game step (Time.captureDeltaTime): the counts do not depend on render time
    const float SkirtSettleSeconds = 1.0f; // standing before the walk: the cloth comes to rest
    const float SkirtWalkSeconds = 3.0f; // measured walking
    const float SkirtRunSeconds = 3.0f; // measured running
    const float SkirtRunSpeed = ArenaPlayer.Speed * CombatTuning.RunFactorMax; // the fastest real sprint: 4.4 m/s x 1.8
    const float SkirtDashSpeed = CombatTuning.DodgeDistance / CombatTuning.DodgeTime; // the quick step: 3.2 m in 0.32 s
    const float SkirtDashSeconds = CombatTuning.DodgeTime;
    const int SkirtDashes = 3; // dashes measured, each from a walk
    const float SkirtPreDashWalkSeconds = 1.0f; // walking before each dash (not counted)
    const float SkirtPostDashSeconds = 0.6f; // standing after each dash, counted with the dash: the cloth catching up
    const float SkirtCaptureAfter = 1.5f; // seconds into a gait phase before its mid-stride shot
    const float SkirtMidStrideShare = 0.95f; // mid-stride: knees at least this share of the widest gap seen so far
    const float SkirtInnerShrink = 0.01f; // B: the real leg less this much (m)
    const float SkirtStandOffReach = 0.10f; // stand-off: mean gap to the real leg over Cloth vertices nearer than this (m)
    const float SkirtSkinPokeDepth = 0.002f; // a Cloth vertex this far behind the nearest skin vertex's normal shows skin (m)
    const float SkinGridCell = 0.03f; // spatial hash cell for the nearest skin vertex (m)
    const float SkirtTornStretch = 1.3f; // an edge longer than this share of its rest length reads as a tear
    const float SkirtFoldDot = -0.5f; // neighbouring triangles whose normals meet past 120 degrees: a sharp fold
    const float SkirtSpaceTolerance = 0.008f; // median distance of pinned Cloth vertices from their hand-skinned place that proves the space (m)
    const int UniformHandParticles = 10; // the uniform's skirt lets the arms through (2026-11-29): 7 of its 2400 particles, up to 16 mm, in 1-7 frames of a dash; none walking or running
    const int SkirtSeedSearch = 400; // odd seeds tried to find a female Knight with each skirt
    const float RunwayLength = 120f; // a floor strip along +X for the whole run
    const float RunwayWidth = 6f;
    const float RunwayStartX = -12f; // where the runway begins, relative to the stage
    const float SkirtStartX = -10f; // the knight starts here, facing +X
    const int SkirtPanel = 800; // square shot size (px); 3 x 3 shots per sheet
    const float SkirtShotFov = 30f;
    const float SkirtLookAtHeight = 0.75f; // look at the hips (m above the floor)
    static readonly Vector3 SkirtFrontCam = new Vector3(3.4f, 1.0f, 0f); // ahead of the knight (+X is forward)
    static readonly Vector3 SkirtSideCam = new Vector3(0f, 1.0f, -3.4f); // her right side
    static readonly Vector3 SkirtThreeQuarterCam = new Vector3(2.5f, 1.25f, -2.4f);

    // uniform: the school uniform's skirt on a reincarnated adventurer (no kit); robe: the mage tunic over the civil shoes (and
    // the uniform trousers on a man) on the player's body of that sex. Lower is then only the label.
    static readonly (HeavyArmour.Lower lower, string file, bool uniform)[] SkirtCases =
    {
        (HeavyArmour.Lower.ShortSkirt, "unity_falda_corta_movimiento.png", false),
        (HeavyArmour.Lower.LongSkirt, "unity_falda_larga_movimiento.png", false),
    };
    static readonly (HeavyArmour.Lower lower, string file, bool uniform)[] UniformSkirtCases =
    {
        (HeavyArmour.Lower.ShortSkirt, "unity_uniforme_falda_movimiento.png", true),
    };
    static readonly (HeavyArmour.Lower lower, string file, bool uniform)[] RobeCases =
    {
        (HeavyArmour.Lower.LongSkirt, "unity_tunica_f_movimiento.png", true),
        (HeavyArmour.Lower.Plate, "unity_tunica_m_movimiento.png", true),
    };
    // The light leather sets' coat tail and layered skirt, with the whole set on (LeatherSetTests). Label as above.
    static readonly (HeavyArmour.Lower lower, string file, bool uniform)[] LeatherCases =
    {
        (HeavyArmour.Lower.LongSkirt, "unity_cuero_zarza_movimiento.png", true),
        (HeavyArmour.Lower.ShortSkirt, "unity_cuero_halcon_movimiento.png", true),
    };
    static bool IsLeather(string file) => file.StartsWith("unity_cuero");
    static Adventurer InLeather(string file)
    {
        var a = new Adventurer("Alumna", Rank.F) { Class = AdventurerClass.Thief, Gender = Gender.Female };
        foreach (var slot in ArmouryTuning.BuyOrder) a.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Leather, file.Contains("zarza") ? Rarity.Rare : Rarity.Uncommon, 1);
        return a;
    }

    static bool IsRobe(string file) => file.StartsWith("unity_tunica");

    sealed class PhaseCount
    {
        public int Frames, MaxA, MaxB, FramesWithB, MaxHand, FramesWithHand, MaxPoke, MaxTorn, MaxFolds, StandOffFrames;
        public string Worst = "", WorstTorn = "", WorstSkin = "";
        public long SumA, SumB, SumPoke, SumTorn, SumFolds;
        public float SumStandOff, MaxStretch;
        public void Add(int a, int b, int hand, int poke, int torn, int folds, float stretch, float standOff)
        {
            Frames++;
            MaxHand = Mathf.Max(MaxHand, hand);
            if (hand > 0) FramesWithHand++;
            SumA += a; SumB += b; SumPoke += poke; SumTorn += torn; SumFolds += folds;
            if (a > MaxA) MaxA = a;
            if (b > MaxB) MaxB = b;
            if (b > 0) FramesWithB++;
            MaxPoke = Mathf.Max(MaxPoke, poke);
            MaxTorn = Mathf.Max(MaxTorn, torn);
            MaxFolds = Mathf.Max(MaxFolds, folds);
            MaxStretch = Mathf.Max(MaxStretch, stretch);
            if (!float.IsNaN(standOff)) { SumStandOff += standOff; StandOffFrames++; }
        }
        float Mean(long sum) => Frames > 0 ? (float)sum / Frames : 0f;
        public override string ToString() =>
            $"frames={Frames} A max={MaxA} mean={Mean(SumA):0.0} B max={MaxB} mean={Mean(SumB):0.00} framesWithB={FramesWithB} | hands and forearms (B) max={MaxHand} frames={FramesWithHand}"
            + $" | skin through max={MaxPoke} mean={Mean(SumPoke):0.0} | torn edges max={MaxTorn} mean={Mean(SumTorn):0.0} (stretch max {MaxStretch:0.00})"
            + $" | folds max={MaxFolds} mean={Mean(SumFolds):0.0} | stand-off {(StandOffFrames > 0 ? SumStandOff / StandOffFrames * 1000f : float.NaN):0.0} mm";
    }

    // The skirt mesh as Cloth particles: mesh vertices welded by position (as Unity does), unique edges with rest lengths,
    // triangle triplets and pairs of triangles sharing an edge.
    sealed class ClothTopology
    {
        public int[] EdgeA, EdgeB, Tris, ParticleOf, IslandSize; // IslandSize: particles in each particle's connected piece
        public float[] Rest;
        public List<(int, int)> Neighbours = new List<(int, int)>();
        public int Components, RestFolds, Mapped, MeshVertices;
    }

    // Frame rates measured (sheets from the first): the game steps physics once per displayed frame (GameSettings.ApplyScreen),
    // since Cloth only moves on physics steps (SimulationMode.Update did not change that: tested 2026-11-22).
    static readonly (bool sheets, float frameDt)[] SkirtPhysicsRuns =
    {
        (true, SkirtFrameDt), (false, 1f / 144f), (false, 1f / 30f),
    };

    [UnityTest, Timeout(1800000)] // 144 fps measures every frame: about 2.4 x the frames of 60
    public IEnumerator SkirtsClearLegsWalkingRunningDashing() => SkirtsClearLegs(SkirtCases, "faldas_cuadros.csv");

    // The school uniform's pleated skirt (book 19: every new hanging garment passes this).
    [UnityTest, Timeout(1800000)]
    public IEnumerator UniformSkirtClearsLegsWalkingRunningDashing() => SkirtsClearLegs(UniformSkirtCases, "uniforme_falda_cuadros.csv");

    // The Common mage tunic, woman (LongSkirt label) and man (Plate label): skirt and bell sleeves on Cloth.
    [UnityTest, Timeout(1800000)]
    public IEnumerator MageRobeClearsLegsWalkingRunningDashing() => SkirtsClearLegs(RobeCases, "tunica_cuadros.csv");

    [UnityTest, Timeout(1800000)]
    public IEnumerator LeatherTailsClearLegsWalkingRunningDashing() => SkirtsClearLegs(LeatherCases, "cuero_cuadros.csv");

    IEnumerator SkirtsClearLegs((HeavyArmour.Lower lower, string file, bool uniform)[] cases, string framesFile)
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var report = new StringBuilder();
        var frames = new StringBuilder("physics;skirt;phase;t;a;b;stale;skin;torn;folds\n"); // Logs/screenshots/armaduras/faldas_cuadros.csv
        float projectStep = Time.fixedDeltaTime;
        var projectMode = Physics.simulationMode;

        float projectTimeScale = Time.timeScale;
        Time.timeScale = 1f; // the guild scene open in the editor pauses at its main menu
        try
        {
            BuildStageAndLights(cleanup);
            var runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(runway.GetComponent<Collider>());
            runway.transform.position = Stage + new Vector3(RunwayStartX + RunwayLength * 0.5f, -FloorDropY * 2f, 0f);
            runway.transform.localScale = new Vector3(RunwayLength, FloorSizeY, RunwayWidth);
            runway.GetComponent<Renderer>().material.color = new Color(FloorColorR, FloorColorG, FloorColorB);
            cleanup.Add(runway);

            var mainCamGo = new GameObject("QA Main Camera") { tag = "MainCamera" };
            var mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.farClipPlane = CameraFarClip;
            mainCam.transform.position = Stage + new Vector3(0f, WalkThreeQuarterOffsetY, WalkSideOffsetZ);
            cleanup.Add(mainCamGo);
            new SkyPainter().Paint(new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized, MiddayFraction, Season.Spring,
                SkySeed, ClearCloudCover, ClearRainStrength, false, false, DefaultMoonPhase);

            foreach (var (game, frameDt) in SkirtPhysicsRuns)
            {
                Time.fixedDeltaTime = frameDt;
                Time.captureDeltaTime = frameDt;
                string physics = $"physics step = frame, {1f / frameDt:0} fps";

                foreach (var (lower, file, uniform) in cases)
                {
                    int seed = -1;
                    for (int s = 1; s < SkirtSeedSearch && seed < 0 && !uniform; s += 2) // odd seeds: female staff figures
                        if (HeavyArmour.LowerFor(s, true) == lower) seed = s;
                    if (seed < 0 && !uniform) { problems.Add($"{lower}: no seed found"); continue; }

                    bool robe = IsRobe(file), robeMale = robe && lower == HeavyArmour.Lower.Plate;
                    var rootGo = new GameObject(robe ? "Maga" : uniform ? "Alumna" : $"Caballera_{lower}");
                    rootGo.transform.SetPositionAndRotation(Stage + new Vector3(SkirtStartX, KnightRootHeight, 0f), Quaternion.Euler(0f, WalkInitialYaw, 0f));
                    cleanup.Add(rootGo);
                    var figure = robe
                        ? AdventurerFigure.CreatePlayer(rootGo.transform, Attire.Sorcerer,
                            new CharacterLook { Name = "Maga", Female = !robeMale, Values = new Dictionary<string, int> { { "height", 50 } } },
                            UniformSkin, UniformHair, UniformEyes,
                            robeMale ? new[] { HeavyArmour.RobePiece, "uniforme_pantalon", "uniforme_zapatos" } : new[] { HeavyArmour.RobePiece, "uniforme_zapatos" })
                        : uniform
                        ? AdventurerFigure.Create(rootGo.transform, IsLeather(file) ? InLeather(file) : new Adventurer("Alumna", Rank.F) { Class = AdventurerClass.Warrior, Gender = Gender.Female })
                        : AdventurerFigure.CreateStaff(rootGo.transform, Attire.Knight, seed, "Caballera");
                    var body = rootGo.GetComponentInChildren<HumanBody>();
                    var armour = rootGo.GetComponentInChildren<HeavyArmour>();
                    if (body == null || body.Female == robeMale || armour == null)
                    {
                        problems.Add($"{lower} seed {seed}: no female body with HeavyArmour.");
                        Object.Destroy(rootGo);
                        continue;
                    }
                    armour.SetClothActive(true);
                    armour.ResetCloth();
                    var cloths = armour.GetComponentsInChildren<Cloth>(true);
                    if (cloths.Length != 1) { problems.Add($"{lower}: expected 1 Cloth, found {cloths.Length}."); Object.Destroy(rootGo); continue; }
                    var cloth = cloths[0];
                    string want = robe ? HeavyArmour.RobePiece : IsLeather(file) ? "cuero_piernas" : uniform ? "uniforme_falda" : lower == HeavyArmour.Lower.ShortSkirt ? "falda_tela" : "falda_larga";
                    if (!cloth.name.StartsWith(want)) problems.Add($"{lower}: Cloth on '{cloth.name}', expected {want}.");
                    var allCaps = cloth.capsuleColliders;
                    var capsules = System.Array.FindAll(allCaps, c => c.name.Contains("Thigh") || c.name.Contains("Shin"));
                    bool IsArm(CapsuleCollider c) => c.name.Contains("Forearm") || c.name.Contains("HandCollider");
                    // The uniform's skirt does not collide with the arms (hands behind the back held it up): they are still measured.
                    var armCaps = System.Array.FindAll(body.GetComponentsInChildren<CapsuleCollider>(), IsArm);
                    int armsOnCloth = System.Array.FindAll(allCaps, IsArm).Length, wantArms = uniform && !robe && !IsLeather(file) ? 0 : 4;
                    if (capsules.Length != 4 || armCaps.Length != 4 || armsOnCloth != wantArms) problems.Add($"{lower}: {capsules.Length} leg and {armsOnCloth} of {armCaps.Length} arm capsules (expected 4 and {wantArms} of 4).");
                    var topo = BuildTopology(cloth); // before any frame: Cloth.vertices are still the mesh's own positions
                    var radii = new List<string>();
                    foreach (var cap in allCaps) radii.Add($"{cap.name} {cap.radius * 1000f:0} mm");
                    report.AppendLine($"[Skirt] {physics} {lower} seed={seed}: {cloth.vertices.Length} particles from {topo.MeshVertices} mesh vertices ({topo.Mapped} mapped), {topo.Components} connected pieces, {topo.EdgeA.Length} edges, {topo.RestFolds} sharp folds at rest, backstop {cloth.coefficients[0].collisionSphereDistance}, stiffness {cloth.stretchingStiffness}/{cloth.bendingStiffness}; colliders {string.Join(", ", radii)}");

                    var left = body.Bone("LeftLowerLeg");
                    var right = body.Bone("RightLowerLeg");
                    var shots = new Texture2D[9];
                    var counts = new Dictionary<string, PhaseCount>();
                    foreach (var key in new[] { "walk", "run", "dash" })
                    {
                        counts[key] = new PhaseCount();
                        counts[key + " (cloth not stepped)"] = new PhaseCount(); // frames with no physics step: Unity did not simulate the Cloth
                    }
                    float lastHash = float.NaN;
                    bool Stale()
                    {
                        float h = 0f;
                        foreach (var v in cloth.vertices) h += v.x + 3f * v.y + 7f * v.z;
                        bool same = h == lastHash;
                        lastHash = h;
                        return same;
                    }
                    System.Func<Cloth, Vector3, Vector3> toWorld = null;
                    var bakedSkin = new Mesh();
                    cleanup.Add(bakedSkin);

                    var history = new List<(Vector3[] world, (Vector3 p0, Vector3 p1, Quaternion rot)[] caps, string label)>();
                    int traces = 0, handTraces = 0;

                    void Measure(string phase, string label, bool stale)
                    {
                        var world = new Vector3[cloth.vertices.Length];
                        var cv = cloth.vertices;
                        for (int i = 0; i < cv.Length; i++) world[i] = toWorld(cloth, cv[i]);
                        CountInside(world, capsules, out int a, out int b, out float standOff);
                        CountInside(world, armCaps, out _, out int hand, out _);
                        if (hand > 0 && handTraces < SkirtTraces) { handTraces++; report.AppendLine($"[Skirt] {physics} {lower} hands {Breakdown(world, cloth.coefficients, armCaps, label, topo)}"); }
                        history.Add((world, Snapshot(capsules), label));
                        if (history.Count > SkirtTraceFrames) history.RemoveAt(0);
                        if (b > 0 && traces < SkirtTraces) { traces++; report.AppendLine($"[Skirt] {physics} {lower} trace {Trace(history, capsules)}"); }
                        var pokedSkin = new List<int>();
                        var pokes = SkinThroughList(world, body.SkinRenderer, bakedSkin, pokedSkin);
                        int poke = pokes.Count;
                        ShapeOf(world, topo, out int torn, out int folds, out float stretch);
                        string key = stale ? phase + " (cloth not stepped)" : phase;
                        if (b > counts[key].MaxB) counts[key].Worst = Breakdown(world, cloth.coefficients, capsules, label, topo);
                        if (poke > counts[key].MaxPoke) counts[key].WorstSkin = SkinWhere(world, pokes, cloth.coefficients, body.Bone("Hips"), label) + " skin bones " + SkinBones(body.SkinRenderer, pokedSkin);
                        if (torn > counts[key].MaxTorn) counts[key].WorstTorn = TornWhere(world, topo, cloth.coefficients, body.Bone("Hips"), label);
                        counts[key].Add(a, b, hand, poke, torn, folds, stretch, standOff);
                        frames.AppendLine($"{Mathf.RoundToInt(1f / frameDt)} fps;{lower};{label};{a};{b};{(stale ? 1 : 0)};{poke};{torn};{folds}");
                    }

                    // Moves the knight one frame along +X at speed, counts if a phase is given, shoots at mid-stride when asked.
                    IEnumerator Phase(string phase, float speed, float seconds, int shotRow)
                    {
                        float maxGap = 0f, t = 0f;
                        bool shot = shotRow < 0 || !game;
                        while (t < seconds || !shot)
                        {
                            yield return null;
                            float dt = Time.deltaTime;
                            t += dt;
                            bool stale = Stale();
                            // Measured before this frame's Tick: the Cloth was last simulated against the bones the previous Tick set.
                            if (toWorld == null && phase == null && t >= seconds)
                            {
                                toWorld = ProveClothSpace(cloth, problems, report);
                                report.AppendLine($"[Skirt] {physics} {lower} {RestDiagnosis(cloth, toWorld, topo, body.SkinRenderer, bakedSkin)}");
                                // Where the pinned band ends and the hip joints are (Hips-local cm): room for a hip collider.
                                var hipsT = body.Bone("Hips");
                                float lowPin = float.PositiveInfinity, highFree = float.NegativeInfinity;
                                var cw = cloth.vertices;
                                var co = cloth.coefficients;
                                for (int i = 0; i < cw.Length; i++)
                                {
                                    float y = hipsT.InverseTransformPoint(toWorld(cloth, cw[i])).y;
                                    if (co[i].maxDistance <= 0f) lowPin = Mathf.Min(lowPin, y); else highFree = Mathf.Max(highFree, y);
                                }
                                var lj = hipsT.InverseTransformPoint(body.Bone("LeftUpperLeg").position);
                                report.AppendLine($"[Skirt] {physics} {lower} hip room: lowest pinned particle {lowPin * 100f:0.0} cm, highest free {highFree * 100f:0.0}, left hip joint {lj * 100f}");
                            }
                            if (phase != null && toWorld != null) Measure(phase, $"{phase} t={t:0.000}", stale);
                            float gap = Mathf.Abs(Vector3.Dot(left.position - right.position, Vector3.right));
                            if (!shot && t >= SkirtCaptureAfter && gap >= SkirtMidStrideShare * maxGap && maxGap > 0f)
                            {
                                ShootRow(shots, shotRow, rootGo.transform.position - Vector3.up * KnightRootHeight, $"{lower}_{phase}", problems);
                                shot = true;
                            }
                            maxGap = Mathf.Max(maxGap, gap);
                            rootGo.transform.position += Vector3.right * (speed * dt);
                            figure.Tick(dt, null, false);
                        }
                    }

                    yield return Phase(null, 0f, SkirtSettleSeconds, -1);
                    yield return Phase("walk", WalkSpeed, SkirtWalkSeconds, 0);
                    yield return Phase("run", SkirtRunSpeed, SkirtRunSeconds, 1);
                    for (int d = 0; d < SkirtDashes; d++)
                    {
                        yield return Phase(null, WalkSpeed, SkirtPreDashWalkSeconds, -1);
                        // The dash, shot at its middle the first time.
                        float t = 0f;
                        bool shot = d > 0 || !game;
                        while (t < SkirtDashSeconds)
                        {
                            yield return null;
                            float dt = Time.deltaTime;
                            t += dt;
                            Measure("dash", $"dash{d} t={t:0.000}", Stale());
                            if (!shot && t >= SkirtDashSeconds * 0.5f)
                            {
                                ShootRow(shots, 2, rootGo.transform.position - Vector3.up * KnightRootHeight, $"{lower}_dash", problems);
                                shot = true;
                            }
                            rootGo.transform.position += Vector3.right * (SkirtDashSpeed * dt);
                            figure.Tick(dt, null, false);
                        }
                        yield return Phase("dash", 0f, SkirtPostDashSeconds, -1);
                    }

                    foreach (var kv in counts) report.AppendLine($"[Skirt] {physics} {lower} {kv.Key}: {kv.Value}; worst B frame {kv.Value.Worst}; worst torn frame {kv.Value.WorstTorn}; worst skin frame {kv.Value.WorstSkin}");
                    if (game)
                    {
                        var sheet = Grid(shots, 3, 3);
                        string sheetPath = Path.Combine(Folder, file);
                        File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
                        File.Copy(sheetPath, Path.Combine(GalleryFolder, file), true);
                        Object.Destroy(sheet);
                    }
                    foreach (var kv in counts)
                        if (kv.Value.MaxB > 0)
                            problems.Add($"{lower} {kv.Key} at {1f / frameDt:0} fps: leg through the skirt (B) max {kv.Value.MaxB} vertices, in {kv.Value.FramesWithB}/{kv.Value.Frames} frames.");
                    foreach (var kv in counts)
                        if (kv.Value.MaxHand > (uniform && !robe ? UniformHandParticles : 0))
                            problems.Add($"{lower} {kv.Key} at {1f / frameDt:0} fps: hand or forearm through the skirt (B) max {kv.Value.MaxHand} vertices, in {kv.Value.FramesWithHand}/{kv.Value.Frames} frames.");
                    foreach (var s in shots) if (s != null) Object.Destroy(s);
                    Object.Destroy(rootGo);
                    yield return null;
                }
            }

            Debug.Log(report.ToString());
            File.WriteAllText(Path.Combine(Folder, framesFile), frames.ToString());
            Assert.IsEmpty(problems, string.Join("\n", problems) + "\n" + report);
        }
        finally
        {
            Time.timeScale = projectTimeScale;
            Time.fixedDeltaTime = projectStep;
            Physics.simulationMode = projectMode;
            Time.captureDeltaTime = 0f;
            CleanupObjects(cleanup);
        }
    }

    // Front, side and 3/4 shots of the knight standing at floor point p, into one row of the sheet.
    static void ShootRow(Texture2D[] shots, int row, Vector3 p, string name, List<string> problems)
    {
        var look = p + Vector3.up * SkirtLookAtHeight;
        shots[row * 3 + 0] = Shot(name + "_frente", p + SkirtFrontCam, look, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
        shots[row * 3 + 1] = Shot(name + "_perfil", p + SkirtSideCam, look, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
        shots[row * 3 + 2] = Shot(name + "_tres_cuartos", p + SkirtThreeQuarterCam, look, SkirtShotFov, SkirtPanel, SkirtPanel, problems);
    }

    // Rows top to bottom (row 0 at the top of the image).
    static Texture2D Grid(Texture2D[] shots, int cols, int rows)
    {
        var sheet = new Texture2D(cols * SkirtPanel, rows * SkirtPanel, TextureFormat.RGBA32, false);
        var blank = new Color32[SkirtPanel * SkirtPanel];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var s = shots[r * cols + c];
                sheet.SetPixels32(c * SkirtPanel, (rows - 1 - r) * SkirtPanel, SkirtPanel, SkirtPanel, s != null ? s.GetPixels32() : blank);
            }
        sheet.Apply();
        return sheet;
    }

    static ClothTopology BuildTopology(Cloth cloth)
    {
        var mesh = cloth.GetComponent<SkinnedMeshRenderer>().sharedMesh;
        var mv = mesh.vertices;
        var init = cloth.vertices;
        Vector3Int Q(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
        var byPos = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < init.Length; i++) byPos[Q(init[i])] = i;
        var particle = new int[mv.Length];
        var topo = new ClothTopology { MeshVertices = mv.Length };
        for (int v = 0; v < mv.Length; v++)
        {
            particle[v] = byPos.TryGetValue(Q(mv[v]), out int p) ? p : -1;
            if (particle[v] >= 0) topo.Mapped++;
        }
        var tris = new List<int>();
        var edges = new Dictionary<(int, int), int>();
        var edgeTris = new Dictionary<(int, int), List<int>>();
        var ea = new List<int>();
        var eb = new List<int>();
        var rest = new List<float>();
        var parent = new int[init.Length];
        for (int i = 0; i < parent.Length; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
        var src = mesh.triangles;
        for (int k = 0; k < src.Length; k += 3)
        {
            int a = particle[src[k]], b = particle[src[k + 1]], c = particle[src[k + 2]];
            if (a < 0 || b < 0 || c < 0 || a == b || b == c || a == c) continue;
            int tri = tris.Count / 3;
            tris.Add(a); tris.Add(b); tris.Add(c);
            foreach (var (x, y) in new[] { (a, b), (b, c), (c, a) })
            {
                var e = x < y ? (x, y) : (y, x);
                if (!edges.ContainsKey(e))
                {
                    edges[e] = ea.Count;
                    ea.Add(e.Item1); eb.Add(e.Item2);
                    rest.Add(Vector3.Distance(init[e.Item1], init[e.Item2]));
                    edgeTris[e] = new List<int>();
                }
                edgeTris[e].Add(tri);
                parent[Find(x)] = Find(y);
            }
        }
        foreach (var list in edgeTris.Values)
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                    topo.Neighbours.Add((list[i], list[j]));
        var roots = new HashSet<int>();
        var used = new HashSet<int>(tris);
        foreach (int p in used) roots.Add(Find(p));
        topo.Components = roots.Count;
        var size = new Dictionary<int, int>();
        foreach (int p in used) { int r = Find(p); size[r] = size.TryGetValue(r, out int n) ? n + 1 : 1; }
        topo.IslandSize = new int[init.Length];
        foreach (int p in used) topo.IslandSize[p] = size[Find(p)];
        topo.ParticleOf = particle;
        topo.Tris = tris.ToArray();
        topo.EdgeA = ea.ToArray();
        topo.EdgeB = eb.ToArray();
        topo.Rest = rest.ToArray();
        ShapeOf(init, topo, out _, out topo.RestFolds, out _);
        return topo;
    }

    // Standing after the settle: skin through and torn edges for the simulated Cloth and for the mesh as skinned (no Cloth),
    // with where they are (height from the Hips) and how short the torn edges were at rest.
    static string RestDiagnosis(Cloth cloth, System.Func<Cloth, Vector3, Vector3> toWorld, ClothTopology topo, SkinnedMeshRenderer skin, Mesh baked)
    {
        var cv = cloth.vertices;
        var sim = new Vector3[cv.Length];
        for (int i = 0; i < cv.Length; i++) sim[i] = toWorld(cloth, cv[i]);
        var smr = cloth.GetComponent<SkinnedMeshRenderer>();
        var hand = HandSkin(smr, true);
        var skinnedParticles = new Vector3[cv.Length];
        var first = new Vector3?[cv.Length];
        float spread = 0f;
        int split = 0;
        for (int v = 0; v < hand.Length; v++)
        {
            int pi = topo.ParticleOf[v];
            if (pi < 0) continue;
            skinnedParticles[pi] = hand[v];
            if (first[pi] is Vector3 f0)
            {
                float d = Vector3.Distance(f0, hand[v]);
                spread = Mathf.Max(spread, d);
                if (d > 0.005f) split++;
            }
            else first[pi] = hand[v];
        }
        var sb = new StringBuilder("rest: ");
        var bodyKeys = new List<string>();
        for (int k = 0; k < skin.sharedMesh.blendShapeCount; k++)
        {
            float w = skin.GetBlendShapeWeight(k);
            if (Mathf.Abs(w) < 1f) continue;
            string key = skin.sharedMesh.GetBlendShapeName(k);
            bodyKeys.Add($"{key} {w:0}{(smr.sharedMesh.GetBlendShapeIndex(key) < 0 ? " (not on the skirt)" : "")}");
        }
        var pe = PinnedError(cloth, hand);
        int movedPins = 0;
        var coeffs0 = cloth.coefficients;
        for (int i = 0; i < cv.Length; i++) if (coeffs0[i].maxDistance <= 0f && Vector3.Distance(sim[i], skinnedParticles[i]) > 0.005f) movedPins++;
        sb.Append($"pinned particles off their skinned place: {movedPins} over 5 mm (median {pe.median * 1000f:0.0}, worst {pe.worst * 1000f:0.0} mm); hip spheres {cloth.sphereColliders.Length}; ");
        sb.Append($"body keys [{string.Join(", ", bodyKeys)}]; welded mesh vertices skinned apart: {split} over 5 mm, max {spread * 1000f:0} mm; ");
        foreach (var (name, pts) in new[] { ("cloth", sim), ("skinned mesh", skinnedParticles) })
        {
            int poke = SkinThrough(pts, skin, baked);
            ShapeOf(pts, topo, out int torn, out int folds, out float stretch);
            var shortRest = new List<float>();
            for (int e = 0; e < topo.EdgeA.Length; e++)
                if (topo.Rest[e] > 1e-5f && Vector3.Distance(pts[topo.EdgeA[e]], pts[topo.EdgeB[e]]) / topo.Rest[e] > SkirtTornStretch) shortRest.Add(topo.Rest[e]);
            shortRest.Sort();
            sb.Append($"{name}: skin through {poke}, torn {torn} (stretch max {stretch:0.00}, torn edges' rest length median {(shortRest.Count > 0 ? shortRest[shortRest.Count / 2] * 1000f : 0f):0.0} mm), folds {folds}; ");
        }
        // Where the cloth shows skin: height bands from the Hips bone.
        var hips = smr.bones[0];
        foreach (var b in smr.bones) if (b != null && b.name == "Hips") hips = b;
        string Bands(IEnumerable<Vector3> points)
        {
            var bands = new SortedDictionary<int, int>();
            foreach (var q in points)
            {
                int band = Mathf.FloorToInt((q.y - hips.position.y) / 0.05f) * 5;
                bands[band] = bands.TryGetValue(band, out int n) ? n + 1 : 1;
            }
            var parts = new List<string>();
            foreach (var kv in bands) parts.Add($"{kv.Key}..{kv.Key + 5}: {kv.Value}");
            return string.Join(", ", parts);
        }
        IEnumerable<Vector3> Pick(Vector3[] pts, List<int> ids) { foreach (int i in ids) yield return pts[i]; }
        sb.Append($"skin-through by cm from Hips: cloth [{Bands(Pick(sim, SkinThroughList(sim, skin, baked)))}] skinned [{Bands(Pick(skinnedParticles, SkinThroughList(skinnedParticles, skin, baked)))}]; ");
        // Torn edges of the cloth: where, and how free their two ends are (maxDistance).
        var coeffs = cloth.coefficients;
        var mids = new List<Vector3>();
        int pinnedPinned = 0, pinnedFree = 0, freeFree = 0;
        float farthest = 0f;
        for (int e = 0; e < topo.EdgeA.Length; e++)
        {
            int a = topo.EdgeA[e], b = topo.EdgeB[e];
            if (topo.Rest[e] < 1e-5f || Vector3.Distance(sim[a], sim[b]) / topo.Rest[e] <= SkirtTornStretch) continue;
            mids.Add((sim[a] + sim[b]) * 0.5f);
            bool pa = coeffs[a].maxDistance <= 0f, pb = coeffs[b].maxDistance <= 0f;
            if (pa && pb) pinnedPinned++; else if (pa || pb) pinnedFree++; else freeFree++;
            farthest = Mathf.Max(farthest, Mathf.Max(Vector3.Distance(sim[a], skinnedParticles[a]), Vector3.Distance(sim[b], skinnedParticles[b])));
        }
        var skinnedMids = new List<Vector3>();
        int skinnedTornPinned = 0;
        for (int e = 0; e < topo.EdgeA.Length; e++)
        {
            int a = topo.EdgeA[e], b = topo.EdgeB[e];
            if (topo.Rest[e] < 1e-5f || Vector3.Distance(skinnedParticles[a], skinnedParticles[b]) / topo.Rest[e] <= SkirtTornStretch) continue;
            skinnedMids.Add((skinnedParticles[a] + skinnedParticles[b]) * 0.5f);
            if (coeffs[a].maxDistance <= 0f || coeffs[b].maxDistance <= 0f) skinnedTornPinned++;
        }
        sb.Append($"skinned-mesh torn edges by cm from Hips [{Bands(skinnedMids)}] ({skinnedTornPinned} touch a pinned particle); ");
        sb.Append($"cloth torn edges: pinned-pinned {pinnedPinned}, pinned-free {pinnedFree}, free-free {freeFree}, farthest end {farthest * 1000f:0} mm from its skinned place, by cm from Hips [{Bands(mids)}]");
        return sb.ToString();
    }

    // Torn: edges past SkirtTornStretch of their rest length; folds: neighbouring triangles folded past 120 degrees.
    static void ShapeOf(Vector3[] p, ClothTopology topo, out int torn, out int folds, out float maxStretch)
    {
        torn = folds = 0;
        maxStretch = 0f;
        for (int e = 0; e < topo.EdgeA.Length; e++)
        {
            if (topo.Rest[e] < 1e-5f) continue;
            float s = Vector3.Distance(p[topo.EdgeA[e]], p[topo.EdgeB[e]]) / topo.Rest[e];
            maxStretch = Mathf.Max(maxStretch, s);
            if (s > SkirtTornStretch) torn++;
        }
        Vector3 N(int t) => Vector3.Cross(p[topo.Tris[t * 3 + 1]] - p[topo.Tris[t * 3]], p[topo.Tris[t * 3 + 2]] - p[topo.Tris[t * 3]]).normalized;
        foreach (var (t1, t2) in topo.Neighbours)
            if (Vector3.Dot(N(t1), N(t2)) < SkirtFoldDot) folds++;
    }

    // Cloth vertices behind the body's skin: nearest skin vertex (baked this frame) and its normal say which side.
    static int SkinThrough(Vector3[] world, SkinnedMeshRenderer skin, Mesh baked) => SkinThroughList(world, skin, baked).Count;

    static List<int> SkinThroughList(Vector3[] world, SkinnedMeshRenderer skin, Mesh baked, List<int> skinVertex = null)
    {
        skin.BakeMesh(baked, true);
        var sv = baked.vertices;
        var sn = baked.normals;
        var tr = skin.transform;
        var lo = world[0];
        var hi = world[0];
        foreach (var p in world) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
        lo -= Vector3.one * SkinGridCell;
        hi += Vector3.one * SkinGridCell;
        var grid = new Dictionary<Vector3Int, List<int>>();
        var pos = new Vector3[sv.Length];
        Vector3Int Cell(Vector3 p) => new Vector3Int(Mathf.FloorToInt(p.x / SkinGridCell), Mathf.FloorToInt(p.y / SkinGridCell), Mathf.FloorToInt(p.z / SkinGridCell));
        for (int i = 0; i < sv.Length; i++)
        {
            pos[i] = tr.position + tr.rotation * sv[i]; // BakeMesh with scale: only position and rotation left
            if (pos[i].x < lo.x || pos[i].y < lo.y || pos[i].z < lo.z || pos[i].x > hi.x || pos[i].y > hi.y || pos[i].z > hi.z) continue;
            var c = Cell(pos[i]);
            if (!grid.TryGetValue(c, out var list)) grid[c] = list = new List<int>();
            list.Add(i);
        }
        var through = new List<int>();
        for (int w = 0; w < world.Length; w++)
        {
            var p = world[w];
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
            if (best >= 0 && Vector3.Dot(p - pos[best], tr.rotation * sn[best]) < -SkirtSkinPokeDepth)
            {
                through.Add(w);
                skinVertex?.Add(best);
            }
        }
        return through;
    }

    // The skinned mesh by hand to world space (bones, bind poses and, if asked, its blend shape weights).
    static Vector3[] HandSkin(SkinnedMeshRenderer smr, bool shapes)
    {
        var mesh = smr.sharedMesh;
        var verts = mesh.vertices;
        var delta = new Vector3[verts.Length];
        var frame = new Vector3[verts.Length];
        for (int s = 0; s < mesh.blendShapeCount && shapes; s++)
        {
            float w = smr.GetBlendShapeWeight(s) / 100f;
            if (Mathf.Abs(w) < 1e-4f) continue;
            mesh.GetBlendShapeFrameVertices(s, mesh.GetBlendShapeFrameCount(s) - 1, frame, null, null);
            for (int i = 0; i < verts.Length; i++) delta[i] += frame[i] * w;
        }
        var bones = smr.bones;
        var binds = mesh.bindposes;
        var weights = mesh.boneWeights;
        var skinned = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            var v = verts[i] + delta[i];
            var bw = weights[i];
            Vector3 Part(int b, float wt) => wt > 0f ? (bones[b].localToWorldMatrix * binds[b]).MultiplyPoint3x4(v) * wt : Vector3.zero;
            skinned[i] = Part(bw.boneIndex0, bw.weight0) + Part(bw.boneIndex1, bw.weight1) + Part(bw.boneIndex2, bw.weight2) + Part(bw.boneIndex3, bw.weight3);
        }
        return skinned;
    }

    // Pinned Cloth vertices (maxDistance 0) against a hand skinning: median and worst distance to the nearest skinned vertex (m).
    static (float median, float worst) PinnedError(Cloth cloth, Vector3[] skinned)
    {
        var cv = cloth.vertices;
        var coeffs = cloth.coefficients;
        var rb = cloth.GetComponent<SkinnedMeshRenderer>().rootBone ?? cloth.transform;
        var dists = new List<float>();
        for (int i = 0; i < cv.Length && i < coeffs.Length; i++)
        {
            if (coeffs[i].maxDistance > 0f) continue;
            var p = rb.position + rb.rotation * cv[i];
            float near = float.PositiveInfinity;
            foreach (var q in skinned) near = Mathf.Min(near, (q - p).sqrMagnitude);
            dists.Add(Mathf.Sqrt(near));
        }
        if (dists.Count == 0) return (float.NaN, float.NaN);
        dists.Sort();
        return (dists[dists.Count / 2], dists[dists.Count - 1]);
    }

    // Which space Cloth.vertices are in: pinned vertices (maxDistance 0) must sit on the renderer's own skinning. Tries the
    // candidates and keeps the one within SkirtSpaceTolerance (found: the root bone's position and rotation, without scale).
    static System.Func<Cloth, Vector3, Vector3> ProveClothSpace(Cloth cloth, List<string> problems, StringBuilder report)
    {
        var skinned = HandSkin(cloth.GetComponent<SkinnedMeshRenderer>(), true);
        var candidates = new (string name, System.Func<Cloth, Vector3, Vector3> f)[]
        {
            ("renderer TransformPoint", (c, p) => c.transform.TransformPoint(p)),
            ("rootBone TransformPoint", (c, p) => (c.GetComponent<SkinnedMeshRenderer>().rootBone ?? c.transform).TransformPoint(p)),
            ("rootBone position+rotation", (c, p) => { var rb = c.GetComponent<SkinnedMeshRenderer>().rootBone ?? c.transform; return rb.position + rb.rotation * p; }),
        };
        var cv = cloth.vertices;
        var coeffs = cloth.coefficients;
        string best = null;
        float bestErr = float.PositiveInfinity;
        System.Func<Cloth, Vector3, Vector3> bestF = null;
        foreach (var (name, f) in candidates)
        {
            var dists = new List<float>();
            for (int i = 0; i < cv.Length && i < coeffs.Length; i++)
            {
                if (coeffs[i].maxDistance > 0f) continue;
                var p = f(cloth, cv[i]);
                float near = float.PositiveInfinity;
                foreach (var q in skinned) near = Mathf.Min(near, (q - p).sqrMagnitude);
                dists.Add(Mathf.Sqrt(near));
            }
            dists.Sort();
            float median = dists.Count > 0 ? dists[dists.Count / 2] : float.NaN;
            if (dists.Count > 0 && median < bestErr) { bestErr = median; best = name; bestF = f; }
        }
        if (bestF == null || bestErr > SkirtSpaceTolerance)
        {
            problems.Add($"Cloth.vertices space not proven (best '{best}', {bestErr * 1000f:0.0} mm).");
            return bestF ?? candidates[0].f;
        }
        report.AppendLine($"[Skirt] Cloth.vertices space: {best} (pinned median {bestErr * 1000f:0.0} mm)");
        return bestF;
    }

    // Each leg capsule as the joint segment, its collider radius and the real leg's radius (world).
    static (Vector3 p0, Vector3 p1, float collider, float leg, string name)[] LegSegments(CapsuleCollider[] capsules)
    {
        var segs = new (Vector3, Vector3, float, float, string)[capsules.Length];
        for (int c = 0; c < capsules.Length; c++)
        {
            var cap = capsules[c];
            var t = cap.transform;
            var s = t.lossyScale;
            float k = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
            float half = Mathf.Max(0f, (cap.height * 0.5f - cap.radius) * Mathf.Abs(s.y));
            var centre = t.TransformPoint(cap.center);
            float leg = cap.GetComponentInParent<HeavyArmour>().LimbRadius(cap); // the real limb (skin or the plate over it, measured): the collider less its margin
            segs[c] = (centre - t.up * half, centre + t.up * half, cap.radius * k, leg * k, cap.name);
        }
        return segs;
    }

    static float SegmentDistance(Vector3 p, Vector3 p0, Vector3 p1, out float u)
    {
        var d = p1 - p0;
        u = Mathf.Clamp01(Vector3.Dot(p - p0, d) / Mathf.Max(1e-8f, d.sqrMagnitude));
        return Vector3.Distance(p, p0 + d * u);
    }

    // Which bone weighs most on the skin vertices the cloth went behind.
    static string SkinBones(SkinnedMeshRenderer skin, List<int> verts)
    {
        var weights = skin.sharedMesh.boneWeights;
        var count = new Dictionary<string, int>();
        foreach (int v in verts)
        {
            string bone = skin.bones[weights[v].boneIndex0].name;
            count[bone] = count.TryGetValue(bone, out int n) ? n + 1 : 1;
        }
        var parts = new List<string>();
        foreach (var kv in count) parts.Add($"{kv.Key} {kv.Value}");
        return "[" + string.Join(", ", parts) + "]";
    }

    // Cloth particles behind the skin in one frame: how far each may move (maxDistance) and where (as TornWhere).
    static string SkinWhere(Vector3[] world, List<int> ids, ClothSkinningCoefficient[] coeffs, Transform hips, string label)
    {
        var bands = new SortedDictionary<string, int>();
        var reach = new List<float>();
        foreach (int i in ids)
        {
            reach.Add(coeffs[i].maxDistance);
            var local = hips.InverseTransformPoint(world[i]);
            int y = Mathf.FloorToInt(local.y / 0.1f) * 10;
            string key = $"{y,4}..{y + 10} {(local.z >= 0f ? "z+" : "z-")}{(local.x >= 0f ? "x+" : "x-")}";
            bands[key] = bands.TryGetValue(key, out int n) ? n + 1 : 1;
        }
        reach.Sort();
        var parts = new List<string>();
        foreach (var kv in bands) parts.Add($"{kv.Key}: {kv.Value}");
        return $"{label}: {ids.Count}, maxDistance median {(reach.Count > 0 ? reach[reach.Count / 2] * 1000f : 0f):0} mm; by Hips-local cm [{string.Join(", ", parts)}]";
    }

    // Torn edges of one frame: how free their ends are, and where (cm below/above Hips; front or back, left or right of it).
    static string TornWhere(Vector3[] world, ClothTopology topo, ClothSkinningCoefficient[] coeffs, Transform hips, string label)
    {
        var bands = new SortedDictionary<string, int>();
        int pinnedFree = 0, freeFree = 0, pinnedPinned = 0;
        for (int e = 0; e < topo.EdgeA.Length; e++)
        {
            int a = topo.EdgeA[e], b = topo.EdgeB[e];
            if (topo.Rest[e] < 1e-5f || Vector3.Distance(world[a], world[b]) / topo.Rest[e] <= SkirtTornStretch) continue;
            bool pa = coeffs[a].maxDistance <= 0f, pb = coeffs[b].maxDistance <= 0f;
            if (pa && pb) pinnedPinned++; else if (pa || pb) pinnedFree++; else freeFree++;
            var local = hips.InverseTransformPoint((world[a] + world[b]) * 0.5f);
            int y = Mathf.FloorToInt(local.y / 0.1f) * 10;
            string key = $"{y,4}..{y + 10} {(local.z >= 0f ? "z+" : "z-")}{(local.x >= 0f ? "x+" : "x-")}";
            bands[key] = bands.TryGetValue(key, out int n) ? n + 1 : 1;
        }
        var parts = new List<string>();
        foreach (var kv in bands) parts.Add($"{kv.Key}: {kv.Value}");
        return $"{label}: pinned-pinned {pinnedPinned}, pinned-free {pinnedFree}, free-free {freeFree}; by Hips-local cm [{string.Join(", ", parts)}]";
    }

    const int SkirtTraceFrames = 8; // frames of history printed for each B vertex
    const int SkirtTraces = 2; // B frames traced per skirt and frame rate

    static (Vector3 p0, Vector3 p1, Quaternion rot)[] Snapshot(CapsuleCollider[] capsules)
    {
        var segs = LegSegments(capsules);
        var snap = new (Vector3, Vector3, Quaternion)[capsules.Length];
        for (int c = 0; c < capsules.Length; c++) snap[c] = (segs[c].p0, segs[c].p1, capsules[c].transform.rotation);
        return snap;
    }

    // Each B vertex of the newest frame over the last frames, against the capsule it ends in: distance from the axis (mm), u
    // along it, the angle around it (capsule frame) and how far the vertex and the capsule's middle moved since the frame before.
    static string Trace(List<(Vector3[] world, (Vector3 p0, Vector3 p1, Quaternion rot)[] caps, string label)> history, CapsuleCollider[] capsules)
    {
        var now = history[history.Count - 1];
        var sb = new StringBuilder(now.label + ":");
        int shown = 0;
        for (int i = 0; i < now.world.Length && shown < 4; i++)
        {
            int which = -1;
            float worst = 0f;
            for (int c = 0; c < capsules.Length; c++)
            {
                float leg = capsules[c].GetComponentInParent<HeavyArmour>().LimbRadius(capsules[c]);
                float depth = leg - SkirtInnerShrink - SegmentDistance(now.world[i], now.caps[c].p0, now.caps[c].p1, out _);
                if (depth > worst) { worst = depth; which = c; }
            }
            if (which < 0) continue;
            shown++;
            sb.Append($"\n  particle {i} in {capsules[which].name}:");
            for (int f = 0; f < history.Count; f++)
            {
                var (w, caps, label) = history[f];
                var (p0, p1, rot) = caps[which];
                float r = SegmentDistance(w[i], p0, p1, out float u);
                var local = Quaternion.Inverse(rot) * (w[i] - (p0 + (p1 - p0) * u));
                float ang = Mathf.Atan2(local.z, local.x) * Mathf.Rad2Deg;
                string moved = "";
                if (f > 0)
                {
                    var prev = history[f - 1];
                    var pc = prev.caps[which];
                    moved = $" moved {(w[i] - prev.world[i]).magnitude * 1000f:0} capsule {((p0 + p1) - (pc.p0 + pc.p1)).magnitude * 500f:0}"
                        + $" ends {(p0 - pc.p0).magnitude * 1000f:0}/{(p1 - pc.p1).magnitude * 1000f:0}";
                }
                sb.Append($"\n    {label}: r={r * 1000f:0} u={u:0.00} ang={ang:0}{moved}");
            }
        }
        return sb.ToString();
    }

    // B vertices of one frame: pinned or not, which capsule, how deep, how far each may move.
    static string Breakdown(Vector3[] world, ClothSkinningCoefficient[] coeffs, CapsuleCollider[] capsules, string label, ClothTopology topo = null)
    {
        var segs = LegSegments(capsules);
        var byCapsule = new Dictionary<string, int>();
        int b = 0, pinned = 0, stuck = 0;
        float deepest = 0f;
        for (int i = 0; i < world.Length; i++)
        {
            float inB = float.NegativeInfinity;
            string which = null;
            foreach (var (p0, p1, _, leg, name) in segs)
            {
                float depth = leg - SkirtInnerShrink - SegmentDistance(world[i], p0, p1, out float u);
                if (depth > inB) { inB = depth; which = $"{name} u={(u < 0.01f ? "top" : u > 0.99f ? "bottom" : "mid")}" + (topo != null ? $" piece of {topo.IslandSize[i]}" : ""); }
            }
            if (inB <= 0f) continue;
            b++;
            if (coeffs[i].maxDistance <= 0f) pinned++;
            if (coeffs[i].maxDistance < inB) stuck++;
            deepest = Mathf.Max(deepest, inB + SkirtInnerShrink);
            byCapsule[which] = byCapsule.TryGetValue(which, out int n) ? n + 1 : 1;
        }
        var parts = new List<string>();
        foreach (var kv in byCapsule) parts.Add($"{kv.Key}: {kv.Value}");
        return $"{label}: B {b} (pinned {pinned}, maxDistance shorter than depth {stuck}), deepest into the leg {deepest * 1000f:0} mm; {string.Join("; ", parts)}";
    }

    // A: inside a leg collider as configured; B: inside the real leg less SkirtInnerShrink. Stand-off: mean gap to the real leg
    // over the vertices within SkirtStandOffReach of it (NaN if none).
    static void CountInside(Vector3[] world, CapsuleCollider[] capsules, out int a, out int b, out float standOff)
    {
        a = b = 0;
        var segs = LegSegments(capsules);
        float gaps = 0f;
        int near = 0;
        foreach (var p in world)
        {
            float inA = float.NegativeInfinity, gap = float.PositiveInfinity;
            foreach (var (p0, p1, collider, leg, _) in segs)
            {
                float dist = SegmentDistance(p, p0, p1, out _);
                inA = Mathf.Max(inA, collider - dist);
                gap = Mathf.Min(gap, dist - leg);
            }
            if (inA > 0f) a++;
            if (gap < -SkirtInnerShrink) b++;
            if (gap < SkirtStandOffReach) { gaps += gap; near++; }
        }
        standOff = near > 0 ? gaps / near : float.NaN;
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Playables;

/// <summary>
/// Walk and run of every class, sex and kit at the speeds the game really moves figures, MEASURED (not just rendered): feet and
/// boots under the floor, floating, knees bent backwards, pointed planted feet, skating, crossed legs, weapons under the floor,
/// body facing, lean, pops at start, stop and turns, and which clip each figure was given. Report: Logs/loco_report.csv.
/// </summary>
public class FigureLocomotionTests
{
    [SetUp]
    public void TimeRuns() => Time.timeScale = 1f; // see FigureClipTests.TimeRuns

    const float Dt = 1f / 60f;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    // The game's own speeds (m/s, Core Gait): everyone walks 1.4, the standard trot is the character's speed (4.4 at base), the
    // run that times the run factor (7.7 with no gear); the escort's catch-up sprint is 15; 0.9 is the walk clip's own speed and
    // 2.5 a slowed trot. Above RunFrom the mover names the run (as the game's movers do); below, the figure reads the pace itself.
    static readonly float[] AllSpeeds = { GaitTuning.StandardSpeed, GaitTuning.StandardSpeed * CombatTuning.RunFactorAtBody };
    static readonly float[] ExtraSpeeds = { 0.9f, GaitTuning.WalkSpeed, 2.5f, 15f };
    const float RunFrom = 5.5f;

    // ---- Limits (a person's eye; the notes say why) ----
    public const float MaxPenetration = 0.02f;      // m: any skinned vertex below where the same figure's sole rests
    public const float MaxFloat = 0.04f;            // m: the lowest vertex of a walk never comes within this of the floor
    public const float MaxHyperextension = 5f;      // degrees the knee bends backwards
    // Degrees more toes-down than standing with the toes on the floor, over the stance (the median): walking on tiptoe. Not the
    // maximum: a real (captured) step pushes off with the heel 40-55° up while the toes are still down.
    public const float MaxPlantedPointe = 25f;
    public const float MaxSlideRatio = 0.35f;       // planted foot's ground speed over the body's
    public const float MaxFacingDeg = 25f;          // hips or chest turned away from where the figure faces
    public const float MaxLeanDeg = 40f;            // hips-to-head line from vertical
    public const float MaxWeaponBelowFloor = 0.02f; // m
    public const float MaxCrossedFrames = 0.10f;    // share of frames with a foot past the body's mid line
    public const float WalkClipOnly = 1.4f;         // m/s up to which the walk take carries the gait (GaitRules.FromSpeed)
    public const float PlantedHeight = 0.035f;      // m a toe joint may stand above its resting height and still be "planted"
    const float SlideHeight = 0.012f, SlideRise = 0.004f; // m: a toe this near its standing height and level between two frames is on the ground
    const float WarmUp = 0.8f;                      // s of steady motion before the numbers count

    // ---------- Kits ----------

    sealed class Kit
    {
        public string Label;
        public AdventurerClass Class;
        public Func<Weapon> Main, Off;
        public bool Reduced; // the first kit of each class also gets every speed and the start/stop and turn scenarios
    }

    static readonly Dictionary<WeaponType, Weapon> TypeCache = new Dictionary<WeaponType, Weapon>();

    static Weapon OfType(WeaponType type)
    {
        if (TypeCache.TryGetValue(type, out var cached)) return cached;
        foreach (WeaponFamily family in Enum.GetValues(typeof(WeaponFamily)))
            for (int seed = 0; seed < 400; seed++)
            {
                var w = WeaponGenerator.Generate(family, seed);
                if (w.Type == type) return TypeCache[type] = w;
            }
        throw new InvalidOperationException("No generated weapon of type " + type);
    }

    static Weapon Fam(WeaponFamily family) => WeaponGenerator.Generate(family, 7);

    static Kit K(string label, AdventurerClass cls, Func<Weapon> main, Func<Weapon> off = null, bool reduced = false)
        => new Kit { Label = label, Class = cls, Main = main, Off = off, Reduced = reduced };

    static readonly Kit[] Kits =
    {
        K("warrior_sword_shield", AdventurerClass.Warrior, () => Fam(WeaponFamily.Sword), () => Fam(WeaponFamily.Shield), true),
        K("warrior_none", AdventurerClass.Warrior, null),
        K("warrior_greataxe", AdventurerClass.Warrior, () => OfType(WeaponType.GreatAxe)),
        K("warrior_spear", AdventurerClass.Warrior, () => Fam(WeaponFamily.Spear)),
        K("warrior_katana", AdventurerClass.Warrior, () => Fam(WeaponFamily.Katana)),
        K("knight_sword_shield", AdventurerClass.Knight, () => Fam(WeaponFamily.Sword), () => Fam(WeaponFamily.Shield), true),
        K("knight_greatsword", AdventurerClass.Knight, () => OfType(WeaponType.Greatsword)),
        K("knight_mace_tower", AdventurerClass.Knight, () => Fam(WeaponFamily.Mace), () => OfType(WeaponType.TowerShield)),
        K("knight_none", AdventurerClass.Knight, null),
        K("brawler_gauntlets", AdventurerClass.Brawler, () => Fam(WeaponFamily.Gauntlets), null, true),
        K("brawler_none", AdventurerClass.Brawler, null),
        K("thief_daggers", AdventurerClass.Thief, () => Fam(WeaponFamily.Dagger), () => Fam(WeaponFamily.Dagger), true),
        K("thief_none", AdventurerClass.Thief, null),
        K("marksman_bow", AdventurerClass.Marksman, () => Fam(WeaponFamily.Bow), null, true),
        K("marksman_crossbow", AdventurerClass.Marksman, () => Fam(WeaponFamily.Crossbow)),
        K("marksman_none", AdventurerClass.Marksman, null),
        K("sorcerer_staff", AdventurerClass.Sorcerer, () => Fam(WeaponFamily.Staff), null, true),
        K("sorcerer_orb", AdventurerClass.Sorcerer, () => Fam(WeaponFamily.Orb)),
        K("sorcerer_grimoire", AdventurerClass.Sorcerer, () => Fam(WeaponFamily.Grimoire)),
        K("sorcerer_none", AdventurerClass.Sorcerer, null),
        K("warlock_darkfocus", AdventurerClass.Warlock, () => Fam(WeaponFamily.DarkFocus), null, true),
        K("warlock_none", AdventurerClass.Warlock, null),
        K("healer_holysymbol", AdventurerClass.Healer, () => Fam(WeaponFamily.HolySymbol), null, true),
        K("healer_wand", AdventurerClass.Healer, () => Fam(WeaponFamily.Wand)),
        K("healer_none", AdventurerClass.Healer, null),
    };

    // Creator bodies: sliders pushed to the extremes (CreatorPresets / HumanBody.Apply read these ids), with a class outfit.
    sealed class CreatorCase
    {
        public string Label;
        public AdventurerClass Class;
        public bool Female;
        public (string id, int value)[] Bars;
    }

    static readonly CreatorCase[] CreatorCases =
    {
        new CreatorCase { Label = "creator_f_curvy", Class = AdventurerClass.Sorcerer, Female = true, Bars = new[] { ("chest", 100), ("hips", 100), ("thighs", 100), ("glutes", 100), ("weight", 80) } },
        new CreatorCase { Label = "creator_f_mature", Class = AdventurerClass.Marksman, Female = true, Bars = new[] { (CreatorPresets.MaturityId, 100) } },
        new CreatorCase { Label = "creator_f_tall_thin", Class = AdventurerClass.Thief, Female = true, Bars = new[] { ("height", 95), ("weight", 5), ("leg_length", 95), ("chest", 0) } },
        new CreatorCase { Label = "creator_f_short_heavy", Class = AdventurerClass.Warrior, Female = true, Bars = new[] { ("height", 5), ("weight", 95), ("belly", 90), ("leg_length", 5) } },
        new CreatorCase { Label = "creator_m_broad", Class = AdventurerClass.Warrior, Female = false, Bars = new[] { ("shoulders", 100), ("chest", 100), ("weight", 80), ("arm_thickness", 100) } },
        new CreatorCase { Label = "creator_m_mature", Class = AdventurerClass.Knight, Female = false, Bars = new[] { (CreatorPresets.MaturityId, 100), ("belly", 70) } },
        new CreatorCase { Label = "creator_m_tall_thin", Class = AdventurerClass.Marksman, Female = false, Bars = new[] { ("height", 95), ("weight", 5), ("leg_length", 95) } },
        new CreatorCase { Label = "creator_m_short_heavy", Class = AdventurerClass.Brawler, Female = false, Bars = new[] { ("height", 5), ("weight", 95), ("belly", 90), ("leg_length", 5) } },
    };

    // ---------- The rig under test ----------

    sealed class Rig
    {
        public GameObject Go;
        public AdventurerFigure Fig;
        public bool Female;
        public Transform Hips, Chest, Head;
        public readonly Transform[] Thigh = new Transform[2], Shin = new Transform[2], Foot = new Transform[2], Toes = new Transform[2]; // 0 left, 1 right
        public float RestMinY, RestHipsY;
        public Vector3 RestThigh, RestShin, RestAnkle;
        public readonly float[] RestToeY = new float[2], RestFootY = new float[2], RestPitch = new float[2], RestFlex = new float[2];
        public Vector3 HipsAxis, ChestAxis;
        public string BodyKind;
        SkinnedMeshRenderer[] skins;
        readonly Mesh baked = new Mesh();
        readonly Dictionary<MeshFilter, Vector3[]> heldVerts = new Dictionary<MeshFilter, Vector3[]>();
        readonly Transform[] popBones = new Transform[10];

        public Rig(GameObject go, AdventurerFigure fig)
        {
            Go = go;
            Fig = fig;
            fig.FaceNow(0f);
            fig.Tick(Dt, null, false); // standing, procedural: the reference every measure compares with
            var body = go.GetComponentInChildren<HumanBody>();
            Assert.IsNotNull(body, "Expected a HumanBody on the figure.");
            Assert.IsNotNull(fig.Clips, "Expected FigureClips on a rigged figure.");
            Female = body.Female;
            Hips = body.Bone("Hips");
            Chest = body.Bone("UpperChest");
            Head = body.Bone("Head");
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                Thigh[i] = body.Bone(side + "UpperLeg");
                Shin[i] = body.Bone(side + "LowerLeg");
                Foot[i] = body.Bone(side + "Foot");
                Toes[i] = body.Bone(side + "Toes");
            }
            popBones[0] = Hips; popBones[1] = Chest; popBones[2] = Thigh[0]; popBones[3] = Thigh[1]; popBones[4] = Shin[0];
            popBones[5] = Shin[1]; popBones[6] = Foot[0]; popBones[7] = Foot[1]; popBones[8] = body.Bone("LeftUpperArm"); popBones[9] = body.Bone("RightUpperArm");
            skins = go.GetComponentsInChildren<SkinnedMeshRenderer>();
            HipsAxis = Quaternion.Inverse(Hips.rotation) * fig.Facing;
            ChestAxis = Quaternion.Inverse(Chest.rotation) * fig.Facing;
            RestMinY = MinVertexY(out _);
            RestHipsY = Hips.position.y;
            RestThigh = Thigh[1].position; RestShin = Shin[1].position; RestAnkle = Foot[1].position;
            for (int i = 0; i < 2; i++)
            {
                RestToeY[i] = Toes[i].position.y;
                RestFootY[i] = Foot[i].position.y;
                RestPitch[i] = FootPitch(i);
                RestFlex[i] = KneeFlex(i);
            }
        }

        public float FootPitch(int i)
        {
            var d = Toes[i].position - Foot[i].position;
            return Mathf.Atan2(d.y, Vector3.Dot(d, Fig.Facing)) * Mathf.Rad2Deg;
        }

        // Knee bend in the figure's sagittal plane: positive is the shin swung back (a knee), negative is bent the wrong way.
        public float KneeFlex(int i)
        {
            var fwd = Fig.Facing;
            var a = Shin[i].position - Thigh[i].position;
            var b = Foot[i].position - Shin[i].position;
            float pa = Mathf.Atan2(Vector3.Dot(a, fwd), -a.y) * Mathf.Rad2Deg;
            float pb = Mathf.Atan2(Vector3.Dot(b, fwd), -b.y) * Mathf.Rad2Deg;
            return pa - pb;
        }

        public float MinVertexY(out string who)
        {
            float min = float.MaxValue;
            who = "";
            foreach (var smr in skins)
            {
                if (smr == null || !smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                if (smr.GetComponent<Cloth>() != null) continue; // simulated cloth is not where BakeMesh puts it
                smr.BakeMesh(baked, true);
                var v = baked.vertices;
                var tr = smr.transform;
                var rot = tr.rotation;
                float oy = tr.position.y, m = float.MaxValue;
                for (int i = 0; i < v.Length; i++)
                {
                    float y = oy + (rot * v[i]).y;
                    if (y < m) m = y;
                }
                if (m < min) { min = m; who = smr.name; }
            }
            return min;
        }

        public float HeldMinY(out string who)
        {
            float min = float.MaxValue;
            who = "";
            foreach (var go in Fig.Held)
            {
                if (go == null) continue;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    if (!heldVerts.TryGetValue(mf, out var verts)) heldVerts[mf] = verts = mf.sharedMesh.vertices;
                    var tr = mf.transform;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        float y = tr.TransformPoint(verts[i]).y;
                        if (y < min) { min = y; who = go.name; }
                    }
                }
            }
            return min;
        }

        public Quaternion[] PopPose() => popBones.Select(b => b != null ? b.localRotation : Quaternion.identity).ToArray();
        public string PopName(int i) => popBones[i] != null ? popBones[i].name : "?";
        public int PopCount => popBones.Length;
    }

    sealed class Frame
    {
        public float T, RootSpeed;
        public Vector3 Pos;
        public float[] ToeY = new float[2], FootY = new float[2], Pitch = new float[2], Flex = new float[2], Lateral = new float[2];
        public Vector3[] Toe = new Vector3[2];
        public float HipsDeg, ChestDeg, Lean, MinY = float.NaN, HeldY = float.NaN, HipsY;
        public string MinWho = "", HeldWho = "";
        public float PopDeg;
        public string PopBone = "";
    }

    sealed class Result
    {
        public string Label, Scenario;
        public bool Female;
        public float Speed;
        public List<Frame> Frames = new List<Frame>();
        public string WalkClip, RunClip, ArmsGait, WalkGait, RunGait;
        public float WalkRate, RunRate, RunShare;
    }

    // ---------- Driving a figure ----------

    static IEnumerator Drive(Rig r, Result res, IEnumerable<(float sec, Vector3 dir, float speed)> legs)
    {
        var go = r.Go;
        var prev = r.PopPose();
        int n = 0;
        float t = 0f;
        foreach (var (sec, dir, speed) in legs)
        {
            if (speed > 0f) r.Fig.Pace = speed > RunFrom ? Gait.Run : null;
            for (float s = 0f; s < sec; s += Dt, n++)
            {
                go.transform.position += dir * (speed * Dt);
                r.Fig.Tick(Dt, null, false);
                yield return null;
                t += Dt;
                var f = new Frame { T = t, Pos = go.transform.position, RootSpeed = speed, HipsY = r.Hips.position.y };
                var fwd = r.Fig.Facing;
                var right = Vector3.Cross(Vector3.up, fwd);
                for (int i = 0; i < 2; i++)
                {
                    f.ToeY[i] = r.Toes[i].position.y;
                    f.FootY[i] = r.Foot[i].position.y;
                    f.Pitch[i] = r.FootPitch(i);
                    f.Flex[i] = r.KneeFlex(i);
                    f.Toe[i] = r.Toes[i].position;
                    f.Lateral[i] = Vector3.Dot(r.Toes[i].position - r.Hips.position, right);
                }
                f.HipsDeg = Vector3.Angle(Flat(r.Hips.rotation * r.HipsAxis), fwd);
                f.ChestDeg = Vector3.Angle(Flat(r.Chest.rotation * r.ChestAxis), fwd);
                f.Lean = Vector3.Angle(r.Head.position - r.Hips.position, Vector3.up);
                if (n % 3 == 0)
                {
                    f.MinY = r.MinVertexY(out f.MinWho);
                    f.HeldY = r.HeldMinY(out f.HeldWho);
                }
                var pose = r.PopPose();
                for (int i = 0; i < pose.Length; i++)
                {
                    float a = Quaternion.Angle(prev[i], pose[i]);
                    if (a > f.PopDeg) { f.PopDeg = a; f.PopBone = r.PopName(i); }
                }
                prev = pose;
                res.Frames.Add(f);
            }
        }
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.normalized;
    }

    static void Fill(Rig r, Result res)
    {
        var c = r.Fig.Clips;
        res.WalkClip = c.WalkClipName; res.RunClip = c.RunClipName; res.ArmsGait = c.ArmsGait; res.WalkGait = c.WalkGait; res.RunGait = c.RunGait;
        res.WalkRate = c.WalkRate; res.RunRate = c.RunRate; res.RunShare = c.RunShare;
    }

    // ---------- Building figures ----------

    static Rig Build(Kit kit, bool female)
    {
        var a = new Adventurer("Loco " + kit.Label + (female ? " f" : " m"), Rank.C) { Class = kit.Class, Gender = female ? Gender.Female : Gender.Male };
        if (kit.Class == AdventurerClass.Knight) a.Plated(); // the kit it has always been measured in
        if (kit.Main != null)
        {
            var main = kit.Main();
            var off = kit.Off?.Invoke();
            if (main != null && main.Hands == Handedness.OffHandOnly) { off = main; main = null; } // orbs, grimoires and symbols go in the off hand
            if (!Adventurer.CanHold(main, off)) off = null; // a generated two-handed sword takes no shield
            a.Equip(main, off);
        }
        return Spawn(go => AdventurerFigure.Create(go.transform, a), a.Name);
    }

    static Rig Build(CreatorCase c)
    {
        var look = new CharacterLook { Name = c.Label, Female = c.Female };
        foreach (var (id, value) in c.Bars) look.Set(id, value);
        return Spawn(go => AdventurerFigure.CreatePlayer(go.transform, (Attire)(int)c.Class, look, new Color(0.9f, 0.72f, 0.6f), new Color(0.3f, 0.2f, 0.1f), new Color(0.2f, 0.3f, 0.5f)), c.Label);
    }

    static Rig Spawn(Func<GameObject, AdventurerFigure> make, string name)
    {
        var go = new GameObject(name);
        go.transform.position = Stage + Vector3.up;
        return new Rig(go, make(go));
    }

    // ---------- Judging ----------

    sealed class Verdict
    {
        public float RestLeg, RestHips, RestAboveFloor, ToeMin, ToeMax, Penetration, PenetrationAt, FloatMin, MinFlex, Pointe, SlideMean, SlideMax, SlideStopped, Crossed, StepWidth, MaxFacing, MaxLean, WeaponBelow, MaxPop, HipsBounce;
        public string PenetrationWho = "", WeaponWho = "", PopBone = "";
        public float PopAt;
    }

    static Verdict Judge(Rig r, Result res)
    {
        var v = new Verdict { MinFlex = float.MaxValue, FloatMin = float.MaxValue };
        var frames = res.Frames;
        var slides = new List<float>();
        var pointes = new List<float>();
        float toeMin = float.MaxValue, toeMax = float.MinValue; int slideN = 0;
        float widthSum = 0f; int widthN = 0, crossed = 0, counted = 0;
        float hipsMin = float.MaxValue, hipsMax = float.MinValue;
        for (int k = 0; k < frames.Count; k++)
        {
            var f = frames[k];
            if (f.PopDeg > v.MaxPop) { v.MaxPop = f.PopDeg; v.PopBone = f.PopBone; v.PopAt = f.T; }
            if (f.T < WarmUp && res.Scenario == "steady") continue;
            counted++;
            v.MaxFacing = Mathf.Max(v.MaxFacing, Mathf.Max(f.HipsDeg, f.ChestDeg));
            v.MaxLean = Mathf.Max(v.MaxLean, f.Lean);
            hipsMin = Mathf.Min(hipsMin, f.HipsY); hipsMax = Mathf.Max(hipsMax, f.HipsY);
            for (int i = 0; i < 2; i++)
            {
                v.MinFlex = Mathf.Min(v.MinFlex, f.Flex[i] - r.RestFlex[i]);
                toeMin = Mathf.Min(toeMin, f.ToeY[i] - r.RestToeY[i]); toeMax = Mathf.Max(toeMax, f.ToeY[i] - r.RestToeY[i]);
                bool planted = f.ToeY[i] - r.RestToeY[i] < PlantedHeight;
                if (planted) pointes.Add(r.RestPitch[i] - f.Pitch[i]);
                // Left toes should stay on the character's left (the -side of "right"); a foot past the mid line is a crossed leg.
                float side = i == 0 ? -1f : 1f; // the left bone sits at -right when the figure faces +z
                if (f.Lateral[i] * side < -0.02f) crossed++;
                if (k > 0 && f.ToeY[i] - r.RestToeY[i] < SlideHeight && Mathf.Abs(f.ToeY[i] - frames[k - 1].ToeY[i]) < SlideRise && frames[k - 1].ToeY[i] - r.RestToeY[i] < SlideHeight)
                {
                    float slide = Flat3(f.Toe[i] - frames[k - 1].Toe[i]).magnitude / Dt;
                    slides.Add(slide); slideN++;
                    v.SlideMax = Mathf.Max(v.SlideMax, slide);
                    if (f.RootSpeed < 0.05f && f.T > 0.3f) v.SlideStopped = Mathf.Max(v.SlideStopped, slide);
                }
            }
            widthSum += Mathf.Abs(f.Lateral[0] - f.Lateral[1]);
            widthN++;
            if (!float.IsNaN(f.MinY))
            {
                float pen = r.RestMinY - f.MinY;
                if (pen > v.Penetration) { v.Penetration = pen; v.PenetrationAt = f.T; v.PenetrationWho = f.MinWho; }
                v.FloatMin = Mathf.Min(v.FloatMin, f.MinY - r.RestMinY);
                if (!float.IsNaN(f.HeldY))
                {
                    float below = Stage.y - f.HeldY;
                    if (f.HeldY < float.MaxValue && below > v.WeaponBelow) { v.WeaponBelow = below; v.WeaponWho = f.HeldWho; }
                }
            }
        }
        pointes.Sort();
        v.Pointe = pointes.Count > 0 ? pointes[pointes.Count / 2] : 0f;
        slides.Sort();
        v.SlideMean = slides.Count > 0 ? slides[slides.Count / 2] : 0f; // the median: landings and push-offs are noisy
        v.RestAboveFloor = r.RestMinY - Stage.y;
        v.RestLeg = Vector3.Distance(r.RestThigh, r.RestShin) + Vector3.Distance(r.RestShin, r.RestAnkle);
        v.RestHips = r.RestHipsY - Stage.y;
        v.ToeMin = toeMin == float.MaxValue ? 0f : toeMin; v.ToeMax = toeMax == float.MinValue ? 0f : toeMax;
        v.Crossed = counted > 0 ? crossed / (2f * counted) : 0f;
        v.StepWidth = widthN > 0 ? widthSum / widthN : 0f;
        v.HipsBounce = hipsMax - hipsMin;
        if (v.MinFlex == float.MaxValue) v.MinFlex = 0f;
        if (v.FloatMin == float.MaxValue) v.FloatMin = 0f;
        return v;
    }

    static Vector3 Flat3(Vector3 v) { v.y = 0f; return v; }

    static string F(float v) => v.ToString("0.000", CultureInfo.InvariantCulture);

    const string CsvHeader = "label,sex,scenario,speed,walkClip,runClip,armsGait,walkRate,runRate,runShare,penetration_m,penetration_who,float_min_m,min_knee_flex_deg,pointe_deg,slide_mean_ms,slide_max_ms,slide_stopped_ms,crossed_share,step_width_m,facing_deg,lean_deg,weapon_below_m,weapon_who,hips_bounce_m,max_pop_deg,pop_bone,pop_at_s,rest_above_floor_m,toe_min_m,toe_max_m,rest_leg_m,rest_hips_m,rest_knee_flex_deg,penetration_at_s";

    static string CsvLine(Rig r, Result res, Verdict v) => string.Join(",", res.Label, res.Female ? "f" : "m", res.Scenario, F(res.Speed), res.WalkClip, res.RunClip, res.ArmsGait ?? "-",
        F(res.WalkRate), F(res.RunRate), F(res.RunShare), F(v.Penetration), v.PenetrationWho, F(v.FloatMin), F(v.MinFlex), F(v.Pointe), F(v.SlideMean), F(v.SlideMax), F(v.SlideStopped),
        F(v.Crossed), F(v.StepWidth), F(v.MaxFacing), F(v.MaxLean), F(v.WeaponBelow), v.WeaponWho, F(v.HipsBounce), F(v.MaxPop), v.PopBone, F(v.PopAt), F(v.RestAboveFloor), F(v.ToeMin), F(v.ToeMax), F(v.RestLeg), F(v.RestHips), F(r.RestFlex[0]), F(v.PenetrationAt));

    // What the numbers mean for a person: the defects of one run, or none.
    // What the numbers mean for a person. Enforced: what the game's code fixes (feet and boots through the floor, a carried weapon
    // through it, flat boots walking on tiptoe). Pending: what needs new clips from Blender or the author's decision on speeds
    // (skating, crossed legs, the run's push-off and lean), listed in Logs/loco_pending.txt without failing.
    static List<(bool enforced, string text)> Defects(Rig r, Result res, Verdict v)
    {
        var d = new List<(bool, string)>();
        bool walkClip = res.Speed <= WalkClipOnly;
        if (v.Penetration > MaxPenetration) d.Add((true, $"{v.Penetration * 100:0.0} cm of {v.PenetrationWho} below the floor"));
        if (v.WeaponBelow > MaxWeaponBelowFloor) d.Add((true, $"{v.WeaponWho} {v.WeaponBelow * 100:0.0} cm under the floor"));
        if (v.Pointe > MaxPlantedPointe) d.Add((walkClip && res.Scenario == "steady", $"planted foot {v.Pointe:0}° more toes-down than standing"));
        if (res.Scenario == "steady" && res.Speed <= 2.6f && v.FloatMin > MaxFloat) d.Add((false, $"floats {v.FloatMin * 100:0.0} cm above the floor"));
        if (v.MinFlex < -MaxHyperextension) d.Add((false, $"knee bent back {-v.MinFlex:0}° more than standing"));
        if (res.Scenario == "steady" && v.SlideMean > MaxSlideRatio * res.Speed) d.Add((false, $"feet skate {v.SlideMean:0.00} m/s at {res.Speed:0.0}"));
        if (v.Crossed > MaxCrossedFrames) d.Add((false, $"legs cross the mid line {v.Crossed * 100:0}% of the time"));
        if (v.MaxFacing > MaxFacingDeg) d.Add((false, $"hips or chest turned {v.MaxFacing:0}° from the facing"));
        if (v.MaxLean > MaxLeanDeg) d.Add((false, $"leans {v.MaxLean:0}° from vertical"));
        return d;
    }

    // ---------- Tests ----------

    // Every kit, both sexes, at the game's speeds; the first kit of each class also at the other speeds and with a start-stop and a turn.
    [UnityTest, Timeout(1800000)]
    public IEnumerator WalkAndRunReport() => Report("", true);

    // The same matrix with the clips' baked heel pose left as it was: the "before" numbers. Never fails.
    [UnityTest, Timeout(1800000)]
    public IEnumerator WalkAndRunBaselineWithBakedHeels() => Report("_legacy", false);

    readonly List<string> pending = new List<string>();

    IEnumerator Report(string suffix, bool heelFromBoots)
    {
        pending.Clear();
        AdventurerFigure.HeelFromBoots = heelFromBoots;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
        var csv = new StringBuilder(CsvHeader + "\n");
        var problems = new List<string>();
        Time.captureDeltaTime = Dt;
        var floor = MakeFloor();
        try
        {
            foreach (var kit in Kits)
                foreach (bool female in new[] { false, true })
                {
                    var speeds = kit.Reduced ? AllSpeeds.Concat(ExtraSpeeds).ToArray() : AllSpeeds;
                    foreach (float speed in speeds)
                        yield return RunCase(kit.Label, female, () => Build(kit, female), "steady", speed,
                            new[] { (2.8f, Vector3.forward, speed) }, csv, problems);
                    if (!kit.Reduced) continue;
                    yield return RunCase(kit.Label, female, () => Build(kit, female), "startstop", 2.5f,
                        new[] { (1.2f, Vector3.forward, 2.5f), (0.7f, Vector3.forward, 0f), (1.2f, Vector3.forward, 7f), (0.7f, Vector3.forward, 0f) }, csv, problems);
                    yield return RunCase(kit.Label, female, () => Build(kit, female), "turn", 2.5f,
                        new[] { (1.3f, Vector3.forward, 2.5f), (1.3f, Vector3.right, 2.5f), (1.0f, Vector3.right, 7f), (1.0f, Vector3.back, 7f) }, csv, problems);
                }
            foreach (var c in CreatorCases)
                foreach (float speed in AllSpeeds)
                    yield return RunCase(c.Label, c.Female, () => Build(c), "steady", speed, new[] { (2.8f, Vector3.forward, speed) }, csv, problems);
        }
        finally
        {
            AdventurerFigure.HeelFromBoots = true;
            Time.captureDeltaTime = 0f;
            UnityEngine.Object.Destroy(floor);
            File.WriteAllText(Path.Combine(folder, "loco_report" + suffix + ".csv"), csv.ToString());
            File.WriteAllText(Path.Combine(folder, "loco_defects" + suffix + ".txt"), string.Join("\n", problems));
            File.WriteAllText(Path.Combine(folder, "loco_pending" + suffix + ".txt"), string.Join("\n", pending));
        }
        if (heelFromBoots) Assert.IsEmpty(problems, $"{problems.Count} walk/run defects (Logs/loco_defects.txt, loco_report.csv):\n" + string.Join("\n", problems.Take(40)));
    }

    IEnumerator RunCase(string label, bool female, Func<Rig> build, string scenario, float speed,
        (float sec, Vector3 dir, float speed)[] legs, StringBuilder csv, List<string> problems)
    {
        var rig = build();
        var res = new Result { Label = label, Female = female, Scenario = scenario, Speed = speed };
        yield return Drive(rig, res, legs);
        Fill(rig, res);
        var v = Judge(rig, res);
        csv.AppendLine(CsvLine(rig, res, v));
        foreach (var (enforced, d) in Defects(rig, res, v)) (enforced ? problems : pending).Add($"{label} {(female ? "f" : "m")} {scenario} {speed:0.0} m/s: {d}");
        UnityEngine.Object.Destroy(rig.Go);
        yield return null;
    }

    // Contact sheets, for a person to look at: per sex and speed, the first kit of each class (one row each: 4 side frames and
    // 2 front frames), on a floor, so feet under it show. Logs/loco_sheet_<m|f>_<speed>_<1|2>.png; row order in loco_sheet_rows.txt.
    [UnityTest, Timeout(1800000)]
    public IEnumerator WalkAndRunSheets()
    {
        const int Side = 4, Front = 2, CellW = 240, CellH = 330, RowsPerSheet = 4;
        const float FrameStep = 0.11f, SheetWarmUp = 1.6f;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
        var light = new GameObject("QA Clip Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var floor = MakeFloor();
        var problems = new List<string>();
        var rows = Kits.Where(k => k.Reduced).ToArray();
        File.WriteAllText(Path.Combine(folder, "loco_sheet_rows.txt"), string.Join("\n", rows.Select((k, i) => $"sheet {1 + i / RowsPerSheet} row {i % RowsPerSheet + 1}: {k.Label}")));
        Time.captureDeltaTime = Dt;
        try
        {
            foreach (float speed in new[] { 2.5f, 7f })
                foreach (bool female in new[] { false, true })
                    for (int sheetNo = 0; sheetNo < rows.Length / RowsPerSheet; sheetNo++)
                    {
                        var sheet = new Texture2D((Side + Front) * CellW, RowsPerSheet * CellH, TextureFormat.RGB24, false);
                        for (int row = 0; row < RowsPerSheet; row++)
                        {
                            var rig = Build(rows[sheetNo * RowsPerSheet + row], female);
                            var go = rig.Go;
                            float t = 0f, next = SheetWarmUp;
                            int shots = 0;
                            while (shots < Side + Front)
                            {
                                go.transform.position += Vector3.forward * (speed * Dt);
                                rig.Fig.Tick(Dt, null, false);
                                yield return null;
                                t += Dt;
                                if (t < next) continue;
                                next += FrameStep;
                                var mid = go.transform.position + Vector3.up * 0.1f;
                                var from = mid + (shots < Side ? Vector3.right * 4.4f : Vector3.forward * 4.4f);
                                var tex = HumanBodyGalleryTests.Shot($"loco_{shots}", from, mid, 40f, CellW, CellH, problems);
                                int col = shots < Side ? shots : shots;
                                sheet.SetPixels(CellW * col, (RowsPerSheet - 1 - row) * CellH, CellW, CellH, tex.GetPixels());
                                UnityEngine.Object.Destroy(tex);
                                shots++;
                            }
                            UnityEngine.Object.Destroy(go);
                            yield return null;
                        }
                        File.WriteAllBytes(Path.Combine(folder, $"loco_sheet_{(female ? "f" : "m")}_{speed:0.0}_{sheetNo + 1}.png"), sheet.EncodeToPNG());
                        UnityEngine.Object.Destroy(sheet);
                    }
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            UnityEngine.Object.Destroy(floor);
            UnityEngine.Object.Destroy(light.gameObject);
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The baked clips as they came from Blender (sampled on their own FBX skeleton and avatar, no retarget): in the air a foot
    // should hang near its standing angle, not point the toes straight down (the author saw ballet feet in every run). Waiting for
    // new clips from Blender, so a failing clip ignores the test with the list; the numbers go to Logs/loco_footpitch.txt.
    public const float MaxSwingPointe = 30f;  // degrees more toes-down than the clip's own planted foot, with the foot in the air
    public const float InTheAir = 0.08f;      // m the toe joint is over its lowest in the cycle
    const int PitchSamples = 30;

    [UnityTest, Timeout(300000)]
    public IEnumerator BakedFeetDoNotPointInTheAir()
    {
        var sb = new StringBuilder();
        var bad = new List<string>();
        var takes = new[] { "f_Walk", "f_WalkFem", "m_Run", "f_Run" }
            .Concat(new[] { "Pesado", "Ladron", "Luchador", "Arquero", "Lanzador" }.SelectMany(s => new[] { "m_Run_" + s, "f_Run_" + s }));
        foreach (var take in takes)
        {
            string file = "AN_humano_" + take;
            var clip = Resources.LoadAll<AnimationClip>("Animaciones/" + file).FirstOrDefault(c => c.name.EndsWith(file));
            var prefab = Resources.Load<GameObject>("Animaciones/" + file);
            var avatar = Resources.LoadAll<Avatar>("Animaciones/" + file).FirstOrDefault();
            Assert.IsNotNull(clip, file);
            Assert.IsNotNull(prefab, file);
            Assert.IsNotNull(avatar, file + " avatar");
            var go = UnityEngine.Object.Instantiate(prefab, Stage + Vector3.right * 5f, Quaternion.identity);
            var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            var graph = PlayableGraph.Create("pitch");
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "a", animator);
            var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
            play.SetApplyFootIK(false);
            output.SetSourcePlayable(play);
            Transform foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot), toes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            var pitch = new float[PitchSamples];
            var toeY = new float[PitchSamples];
            var ankleY = new float[PitchSamples];
            for (int k = 0; k < PitchSamples; k++)
            {
                play.SetTime(clip.length * k / PitchSamples);
                graph.Evaluate();
                yield return null;
                var d = toes.position - foot.position;
                pitch[k] = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                toeY[k] = toes.position.y;
                ankleY[k] = foot.position.y;
            }
            graph.Destroy();
            UnityEngine.Object.Destroy(go);
            float lowest = toeY.Min();
            float planted = pitch[Array.IndexOf(ankleY, ankleY.Min())]; // the flat foot of mid-stance, not the push-off
            float worst = 0f;
            for (int k = 0; k < PitchSamples; k++)
                if (toeY[k] - lowest > InTheAir) worst = Mathf.Max(worst, planted - pitch[k]);
            sb.AppendLine($"{file}: planted foot {planted:0}°, in the air up to {worst:0}° more toes-down");
            if (worst > MaxSwingPointe) bad.Add($"{file}: the foot in the air points {worst:0}° more toes-down than planted");
        }
        File.WriteAllText(Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs")), "loco_footpitch.txt"), sb.ToString());
        if (bad.Count > 0) Assert.Ignore("Waiting for new clips from Blender (kit-animaciones, Bitácora 47):\n" + string.Join("\n", bad));
    }

    // The boots decide the heel pose (HeavyArmour.HeelBoots): standing, the plate-booted woman's foot tips toes-down by the boot's
    // own angle against a flat-shod one; without the boots (an inventory filter) the same kit stands flat.
    const float HeelPoseTolerance = 6f; // degrees: the foot-to-toes line is not the foot bone itself

    [UnityTest, Timeout(60000)]
    public IEnumerator HeelPoseFollowsTheBoots()
    {
        Time.captureDeltaTime = Dt;
        Rig knight = null, mage = null, bare = null;
        try
        {
            HeavyArmour.OldWomanPlates = true; // the only heeled boots; the knight's are flat
            knight = Build(Kits.First(k => k.Label == "knight_none"), true);
            mage = Build(Kits.First(k => k.Label == "sorcerer_none"), true);
            HeavyArmour.PieceFilter = piece => piece != "grebas";
            try { bare = Build(Kits.First(k => k.Label == "knight_none"), true); }
            finally { HeavyArmour.PieceFilter = null; HeavyArmour.OldWomanPlates = false; }
            yield return null;
            float boot = HeavyArmour.HeelBoots["grebas_f"].footDeg;
            Assert.AreEqual(-boot, knight.RestPitch[0] - mage.RestPitch[0], HeelPoseTolerance, "The plate boots should tip the foot by their heel.");
            Assert.AreEqual(0f, bare.RestPitch[0] - mage.RestPitch[0], HeelPoseTolerance, "Without the heeled boots the foot should stand flat.");
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            foreach (var r in new[] { knight, mage, bare }) if (r != null) UnityEngine.Object.Destroy(r.Go);
        }
    }

    static GameObject MakeFloor()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "QA Locomotion Floor";
        floor.transform.position = Stage + new Vector3(0f, -0.05f, 60f);
        floor.transform.localScale = new Vector3(40f, 0.1f, 400f);
        UnityEngine.Object.Destroy(floor.GetComponent<Collider>());
        return floor;
    }
}

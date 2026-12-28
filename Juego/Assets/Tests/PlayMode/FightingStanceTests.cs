using System;
using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Every class in a fight holds its living stance: low, never still, and it neither lets go of it nor jumps when it walks,
// stops or strikes.
public class FightingStanceTests
{
    const float Dt = 1f / 60f;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    [SetUp] public void Clock() { Time.timeScale = 1f; Time.captureDeltaTime = Dt; }
    [TearDown] public void Restore() => Time.captureDeltaTime = 0f;

    public static GoblinBody Fighter(AdventurerClass cls, bool female, Vector3 at, bool oneDagger = false)
    {
        var who = new Adventurer("Prueba", Rank.D) { Class = cls, Gender = female ? Gender.Female : Gender.Male };
        foreach (var slot in ArmouryTuning.BuyOrder)
            who.Armour[(int)slot] = GearItem.OfArmour(slot, cls == AdventurerClass.Thief ? Armour.Leather : Armour.Mail, Rarity.Rare, 1);
        if (oneDagger) who.MainHand = WeaponGenerator.Generate(WeaponFamily.Dagger, 3, null, Rarity.Rare);
        var root = new GameObject("Fighter");
        root.transform.position = at;
        return (GoblinBody)EnemyBody.Create(root.transform, new EnemySpec
        {
            Species = Species.Goblin, Weapon = DuelRules.Style(cls, true), Seed = 4, Duelist = new Duelist { Class = cls, Who = who },
        });
    }

    // Standing, a walk, a chase, a sidestep, a step back and a heavy cut: (seconds, velocity, blow).
    public static readonly (float seconds, Vector3 velocity, bool blow)[] Fight =
    {
        (3f, Vector3.zero, false), (1.6f, Vector3.forward * 1.4f, false), (1.4f, Vector3.forward * 3f, false), (1.2f, Vector3.zero, false),
        (1.4f, Vector3.right * 1.4f, false), (1.4f, Vector3.back * 1.4f, false), (1.2f, Vector3.zero, false), (2.6f, Vector3.zero, true),
    };

    public static void Step(GoblinBody body, Vector3 velocity)
    {
        var root = body.transform.parent;
        root.position += velocity * Dt;
        body.Pose(null, EnemyState.Engage, 0f, Dt, root.position + Vector3.forward * 4f);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator TheStanceHoldsThroughAFightWithoutAJump([Values] AdventurerClass cls, [Values(false, true)] bool female)
    {
        yield return Holds(Fighter(cls, female, Stage), cls, FigureClips.ActionTake.DaggerRight);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator WithOneDaggerItLeavesTheOtherHandFree([Values(false, true)] bool female)
    {
        var body = Fighter(AdventurerClass.Thief, female, Stage, oneDagger: true);
        Step(body, Vector3.zero);
        Assert.IsTrue(body.Figure.SetFightingStance(true, FigureClips.ThiefOneStance), "its stance is the one-dagger one");
        yield return Holds(body, AdventurerClass.Thief, FigureClips.ActionTake.DaggerBack);
    }

    static IEnumerator Holds(GoblinBody body, AdventurerClass cls, FigureClips.ActionTake cut)
    {
        var human = body.GetComponentInChildren<HumanBody>();
        var figure = body.Figure;
        var hips = human.Bone("Hips");
        body.Pose(null, EnemyState.Spawning, 0f, 0f, Stage + Vector3.forward * 4f);
        for (int i = 0; i < 40; i++) { body.Pose(null, EnemyState.Spawning, 0f, Dt, Stage + Vector3.forward * 4f); yield return null; }
        float standing = hips.position.y - body.transform.position.y;

        string[] names = { "Hips", "Spine", "Head", "RightUpperArm", "RightLowerArm", "RightHand", "LeftUpperArm", "LeftUpperLeg", "RightUpperLeg" };
        var last = new Quaternion[names.Length];
        var speed = new float[names.Length];
        float worst = 0f, highest = 0f;
        string where = "";
        int frame = 0;
        for (int part = 0; part < Fight.Length; part++)
        {
            var (seconds, velocity, blow) = Fight[part];
            if (blow)
            {
                if (DuelRules.Style(cls, true) == GoblinWeapon.Focus) figure.Cast(FigureClips.CastTake.Palm, 0.8f, 1f, Element.Fire);
                else Assert.IsTrue(figure.Act(cls == AdventurerClass.Thief ? cut : cls == AdventurerClass.Knight ? FigureClips.ActionTake.ShieldBash
                    : cls == AdventurerClass.Brawler ? FigureClips.ActionTake.Cross : FigureClips.ActionTake.HeavyRight, 0.8f, 1f));
            }
            for (float t = 0f; t < seconds; t += Dt, frame++)
            {
                Step(body, velocity);
                yield return null;
                for (int i = 0; i < names.Length; i++)
                {
                    var now = human.Bone(names[i]).rotation;
                    float turned = Quaternion.Angle(last[i], now);
                    // A jump is a change of speed in one frame; the cut itself is meant to be sudden.
                    if (frame > 2 && !blow && Mathf.Abs(turned - speed[i]) > worst)
                        (worst, where) = (Mathf.Abs(turned - speed[i]), $"{names[i]}, part {part}, {t:0.00} s");
                    speed[i] = turned;
                    last[i] = now;
                }
                if (part > 0 && !blow) highest = Mathf.Max(highest, hips.position.y - body.transform.position.y);
            }
            Assert.IsTrue(figure.Clips.InFightingStance, $"part {part}: still in its stance");
        }
        Debug.Log($"stance {cls} {cut}: worst jump {worst:0.0} deg/frame ({where}); hips {standing:0.000} standing, {highest:0.000} highest fighting");
        Assert.Less(highest, standing - 0.02f, "it never stands up straight in a fight, walking included");
        Assert.Less(worst, 5f, $"degrees a frame gained in one frame: {where}");

        body.Pose(null, EnemyState.Flee, 0f, Dt, Stage + Vector3.forward * 4f);
        Assert.IsFalse(figure.Clips.InFightingStance, "running away it drops the stance");
        UnityEngine.Object.Destroy(body.transform.parent.gameObject);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator StandingStillItIsNeverStill()
    {
        var body = Fighter(AdventurerClass.Warrior, false, Stage);
        var human = body.GetComponentInChildren<HumanBody>();
        for (int i = 0; i < 120; i++) { Step(body, Vector3.zero); yield return null; }
        foreach (string name in new[] { "Hips", "Spine", "Head", "RightHand", "LeftHand" })
        {
            var bone = human.Bone(name);
            var start = bone.position;
            float moved = 0f;
            for (int i = 0; i < 90; i++) { Step(body, Vector3.zero); yield return null; moved = Mathf.Max(moved, (bone.position - start).magnitude); }
            Assert.Greater(moved, 0.003f, $"{name} breathes with the rest");
        }
        UnityEngine.Object.Destroy(body.transform.parent.gameObject);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TheLessHealthTheHarderItBreathes([Values] AdventurerClass cls)
    {
        Assert.AreEqual(0f, GoblinBody.DistressOf(0.8f));
        Assert.AreEqual(1f, GoblinBody.DistressOf(0.1f));
        Assert.Greater(GoblinBody.DistressOf(0.25f), GoblinBody.DistressOf(0.45f));
        var body = Fighter(cls, false, Stage);
        var human = body.GetComponentInChildren<HumanBody>();
        Transform chest = human.Bone("Spine"), hips = human.Bone("Hips");
        var moved = new float[2];
        var height = new float[2];
        float worst = 0f;
        for (int hurt = 0; hurt < 2; hurt++)
        {
            body.Figure.Distress = hurt;
            for (int i = 0; i < 180; i++) { Step(body, Vector3.zero); yield return null; }
            var last = chest.rotation;
            float speed = 0f;
            for (int i = 0; i < 240; i++)
            {
                Step(body, Vector3.zero);
                yield return null;
                float turned = Quaternion.Angle(last, chest.rotation);
                if (i > 0) worst = Mathf.Max(worst, Mathf.Abs(turned - speed));
                speed = turned;
                last = chest.rotation;
                moved[hurt] += turned;
                height[hurt] += hips.position.y / 240f;
            }
        }
        Debug.Log($"hurt {cls}: chest {moved[0]:0} -> {moved[1]:0} deg in 4 s, hips {height[0] - height[1]:0.000} m lower, worst jump {worst:0.00}");
        Assert.Greater(moved[1], moved[0] + 40f, "hurt, the chest works harder");
        Assert.Less(height[1], height[0] - 0.015f, "and the knees give");
        Assert.Less(worst, 1.5f, "without jerks");
        UnityEngine.Object.Destroy(body.transform.parent.gameObject);
    }

    // What each class holds, held as it is used: shield and bow upright and to the front, the bow's string towards the archer,
    // staff, sceptre and focus standing, the gauntlets along the forearms (the author, 2026-12-28).
    [UnityTest, Timeout(120000)]
    public IEnumerator EveryWeaponIsHeldTheRightWay([Values(false, true)] bool female)
    {
        var wrong = new System.Collections.Generic.List<string>();
        void Along(string what, Vector3 is_, Vector3 wanted, float most)
        {
            float off = Vector3.Angle(is_, wanted);
            Debug.Log($"held {what}: {off:0} deg off");
            if (off > most) wrong.Add($"{what}: {off:0} degrees off");
        }
        foreach (var cls in new[] { AdventurerClass.Knight, AdventurerClass.Brawler, AdventurerClass.Marksman, AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer })
        {
            var body = Fighter(cls, female, Stage);
            using var gone = new Gone(body.transform.parent.gameObject);
            for (int i = 0; i < 90; i++) { Step(body, Vector3.zero); yield return null; }
            var human = body.GetComponentInChildren<HumanBody>();
            var held = (System.Collections.Generic.List<GameObject>)typeof(AdventurerFigure).GetField("held", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(body.Figure);
            if (cls == AdventurerClass.Brawler)
            {
                foreach (var (side, piece) in new[] { ("Right", "LuchadorDer"), ("Left", "LuchadorIzq") })
                {
                    Transform fist = null;
                    foreach (var h in held) fist = fist ? fist : h.transform.Find(piece);
                    Along($"{cls} {side}", fist.up, human.Bone(side + "Hand").position - human.Bone(side + "LowerArm").position, 25f);
                }
            }
            else if (cls == AdventurerClass.Knight)
            {
                var shield = held[1].transform;
                Along("shield up", shield.up, Vector3.up, 25f);
                Along("shield face", Vector3.ProjectOnPlane(-shield.forward, Vector3.up), Vector3.forward, 45f);
            }
            else
            {
                Along($"{cls} up", held[0].transform.up, Vector3.up, cls is AdventurerClass.Healer or AdventurerClass.Marksman ? 25f : 15f);
                float slip = Vector3.Distance(body.Figure.FistWorld(0), human.Bone("RightHand").position);
                Assert.Less(slip, 0.14f, $"{cls}: the fist on its hand");
                if (cls != AdventurerClass.Marksman) continue;
                Along("string", held[0].transform.right, Vector3.back, 25f);
                var bow = body.Figure.BowString;
                float reach = Vector3.Distance(body.Figure.FistWorld(1), bow.RestNockWorld), brace = Vector3.Distance(body.Figure.FistWorld(0), bow.RestNockWorld);
                Debug.Log($"held string hand {reach * 100:0.0} cm off it, the string {brace * 100:0.0} cm from the grip");
                if (reach > 0.04f) wrong.Add($"the drawing hand {reach * 100:0} cm off the string");
                if (brace < 0.1f) wrong.Add($"the string {brace * 100:0} cm from the grip");
            }
        }
        Assert.IsEmpty(wrong, string.Join("\n", wrong));
    }

    sealed class Gone : System.IDisposable
    {
        readonly GameObject go;
        public Gone(GameObject go) => this.go = go;
        public void Dispose() => UnityEngine.Object.Destroy(go);
    }

    // Every class in its stance, standing and walking, for the author: Logs/screenshots/poses.
    [UnityTest, Timeout(200000)]
    public IEnumerator CaptureEveryClass([Values(false, true)] bool female)
    {
        const int W = 380, H = 520;
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "poses"));
        System.IO.Directory.CreateDirectory(folder);
        var light = new GameObject("QA light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(40, 160, 0);
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 34f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.21f, 0.24f);
        var target = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var classes = (AdventurerClass[])Enum.GetValues(typeof(AdventurerClass));
        var sheet = new Texture2D(W * classes.Length, H * 3, TextureFormat.RGB24, false);
        for (int c = 0; c < classes.Length; c++)
        {
            var body = Fighter(classes[c], female, Stage + Vector3.right * (c * 6f));
            for (int shot = 0; shot < 3; shot++) // front, side, walking
            {
                for (int i = 0; i < 90; i++) { Step(body, shot == 2 ? Vector3.forward * 1.4f : Vector3.zero); yield return null; }
                Assert.IsTrue(body.Figure.Clips.InFightingStance, $"{classes[c]} has a stance");
                var at = body.GetComponentInChildren<HumanBody>().transform.position + Vector3.up * 0.95f;
                cam.transform.position = at + Quaternion.Euler(0, shot == 1 ? 90 : 30, 0) * Vector3.forward * 4.1f;
                cam.transform.LookAt(at);
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, W, H), c * W, (2 - shot) * H);
                RenderTexture.active = null;
            }
            UnityEngine.Object.Destroy(body.transform.parent.gameObject);
        }
        sheet.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, female ? "mujer.jpg" : "hombre.jpg"), sheet.EncodeToJPG(90));
        UnityEngine.Object.Destroy(sheet);
        UnityEngine.Object.Destroy(cam.gameObject);
        UnityEngine.Object.Destroy(light.gameObject);
        target.Release();
    }
}

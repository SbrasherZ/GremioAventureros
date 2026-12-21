using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

public class FirstPersonWeaponGripTests : ArenaFixture
{
    static readonly string LogFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
    const int W = 800, H = 450, Supersample = 2;

    [TearDown]
    public void ClearBoss()
    {
        ArenaBootstrap.BossGear = null;
        ArenaBootstrap.BossLook = null;
        FirstPersonBody.Arms = FirstPersonBody.ArmStyle.Real;
        FirstPersonBody.BodyOn = true;
    }

    static Weapon FindWeapon(WeaponFamily family, System.Func<Weapon, bool> predicate)
    {
        for (int s = 1; s < 5000; s++)
        {
            var w = WeaponGenerator.Generate(family, s * 7919, null, Rarity.Rare);
            if (predicate(w)) return w;
        }
        throw new System.InvalidOperationException($"No {family} matched");
    }

    static float DistToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var d = b - a;
        float t = d.sqrMagnitude > 1e-9f ? Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude) : 0f;
        return Vector3.Distance(p, a + d * t);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator HandsWrapAroundMeleeHandlesWithNaturalWristAndNoClipping()
    {
        return HandsWrapAroundMeleeHandlesWithNaturalWristAndNoClippingImpl();
    }

    IEnumerator HandsWrapAroundMeleeHandlesWithNaturalWristAndNoClippingImpl()
    {
        var cases = new (string label, Weapon weapon)[]
        {
            ("Mandoble", FindWeapon(WeaponFamily.Sword, w => w.Type == WeaponType.Greatsword)),
            ("Espada 1M", WeaponGenerator.Generate(WeaponFamily.Sword, 7, null, Rarity.Rare)),
            ("Daga", WeaponGenerator.Generate(WeaponFamily.Dagger, 4, null, Rarity.Rare)),
            ("Gran Martillo", FindWeapon(WeaponFamily.Mace, w => w.Type == WeaponType.GreatHammer)),
        };

        var fpTiles = new List<Texture2D>();
        var closeTiles = new List<Texture2D>();
        var problems = new List<string>();
        var report = new System.Text.StringBuilder();
        var look = new CharacterLook
        {
            Name = "Prueba",
            Female = false,
            Values = new Dictionary<string, int> { { "chest", 50 }, { "height", 50 } }
        };

        foreach (var (label, weapon) in cases)
        {
            Time.timeScale = 1f;
            if (Player) Player.enabled = true;
            var gear = new BossGear();
            gear.Backpack[0] = GearItem.OfWeapon(weapon);
            gear.Equip(0);
            ArenaBootstrap.BossGear = gear;
            ArenaBootstrap.BossLook = look;
            Assert.IsTrue(Arena.SelectBossLoadout());
            Player.AttachBody(look, gear);
            Player.Sheath.DrawNow();
            yield return null;

            var cam = Player.View.transform;
            Player.LookAt(cam.position + Quaternion.Euler(0f, Player.Yaw, 0f) * Vector3.forward * 5f);
            yield return Wait(0.35f);
            Time.timeScale = 0f;
            yield return null;

            Player.enabled = false;
            Player.PoseForShot(ArenaPlayer.Action.Idle, 0f, 0, 0, false);
            for (int pass = 0; pass < 3; pass++)
            {
                Player.Body.Refresh(0f);
                yield return null;
            }

            var figure = Player.Body.Figure;
            var human = figure.Human;
            var heldModel = Player.Rig.Hand(0).GetChild(Player.Rig.Hand(0).childCount - 1);
            var grip = WeaponModel.GripOf(weapon);
            bool twoHanded = weapon.Hands == Handedness.TwoHanded;

            Transform lowerR = human.Bone("RightLowerArm"), handR = human.Bone("RightHand");
            Transform idxProx = human.Bone("RightIndexProximal"), litProx = human.Bone("RightLittleProximal");
            Transform midProx = human.Bone("RightMiddleProximal"), thumbDist = human.Bone("RightThumbDistal");
            Transform thumbInt = human.Bone("RightThumbIntermediate");

            Vector3 forearmDir = (handR.position - lowerR.position).normalized;
            Vector3 handDir = (midProx.position - handR.position).normalized;
            float wristBend = Vector3.Angle(forearmDir, handDir);

            Vector3 knuckleLine = (idxProx.position - litProx.position).normalized;
            float knuckleToHandleAngle = Vector3.Angle(knuckleLine, heldModel.up);

            // Bake skin around right hand to measure penetration into cylindrical handle
            var fist = figure.FistWorld(0);
            var skinPts = new List<Vector3>();
            var baked = new Mesh();
            foreach (var smr in figure.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || !smr.sharedMesh) continue;
                smr.BakeMesh(baked, true);
                var toWorld = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                foreach (var v in baked.vertices)
                {
                    var p = toWorld.MultiplyPoint3x4(v);
                    if (DistToSegment(p, handR.position, fist) < 0.065f) skinPts.Add(p);
                }
            }
            Object.Destroy(baked);

            float maxSunk = 0f;
            foreach (var p in skinPts)
            {
                var q = heldModel.InverseTransformPoint(p) - grip.Centre;
                if (Mathf.Abs(q.y) > 0.038f) continue;
                float radial = new Vector2(q.x, q.z).magnitude;
                float sunk = grip.Radius - radial;
                if (sunk > maxSunk) maxSunk = sunk;
            }

            float maxOff = 0f;
            string looseBone = "";
            foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
                foreach (var j in new[] { "Intermediate", "Distal" })
                {
                    var b = human.Bone("Right" + f + j);
                    var q = heldModel.InverseTransformPoint(b.position) - grip.Centre;
                    float off = new Vector2(q.x, q.z).magnitude - grip.Radius;
                    if (off > maxOff) { maxOff = off; looseBone = f + j; }
                }

            var thumbTipLocal = heldModel.InverseTransformPoint(thumbDist.position + (thumbDist.position - thumbInt.position) * 0.8f);
            var indexLocal = heldModel.InverseTransformPoint(idxProx.position);
            float highestFingerY = Mathf.Max(thumbTipLocal.y, indexLocal.y);
            float thumbRadial = new Vector2(thumbTipLocal.x - grip.Centre.x, thumbTipLocal.z - grip.Centre.z).magnitude;

            Vector3 vpMain = Player.View.WorldToViewportPoint(fist);
            Vector3 vpOff = twoHanded ? Player.View.WorldToViewportPoint(figure.FistWorld(1)) : Vector3.zero;
            Vector3 vpTip = Player.View.WorldToViewportPoint(Player.Rig.TipWorld(0));

            bool hasGuard = weapon.Family is WeaponFamily.Sword or WeaponFamily.Katana or WeaponFamily.Rapier or WeaponFamily.Dagger;
            report.AppendLine($"{label}: wrist={wristBend:0.0}deg, knuckleAlign={knuckleToHandleAngle:0.0}deg, sunk={maxSunk * 1000f:0.0}mm, fingerOff={maxOff * 1000f:0.0}mm ({looseBone}), topY={highestFingerY * 1000f:0.0}mm, thumbRad={thumbRadial * 1000f:0.0}mm (gripR={grip.Radius * 1000f:0.0}mm), missR={Player.Body.ReachMiss(0):0.000}m, missL={Player.Body.ReachMiss(1):0.000}m, vpR=({vpMain.x:0.00},{vpMain.y:0.00}), vpL=({vpOff.x:0.00},{vpOff.y:0.00}), vpTip=({vpTip.x:0.00},{vpTip.y:0.00})");

            if (knuckleToHandleAngle > 26f)
                problems.Add($"{label}: knuckles misaligned {knuckleToHandleAngle:0.0} deg from handle axis");
            if (wristBend > 34f)
                problems.Add($"{label}: wrist bent {wristBend:0.0} deg");
            if (maxSunk > 0.0035f)
                problems.Add($"{label}: hand skin penetrates {maxSunk * 1000f:0.0} mm into handle");
            if (maxOff > 0.025f)
                problems.Add($"{label}: finger {looseBone} floats {maxOff * 1000f:0.0} mm off handle");
            if (hasGuard && highestFingerY > -0.006f)
                problems.Add($"{label}: finger/thumb clips into crossguard (y={highestFingerY * 1000f:0.0} mm)");
            if (thumbRadial < grip.Radius * 0.95f || thumbRadial > grip.Radius + 0.032f)
                problems.Add($"{label}: thumb tip radial distance {thumbRadial * 1000f:0.0} mm invalid for grip radius {grip.Radius * 1000f:0.0} mm");
            if (Player.Body.ReachMiss(0) > 0.02f)
                problems.Add($"{label}: right hand misses grip by {Player.Body.ReachMiss(0):0.000} m");
            if (twoHanded && Player.Body.ReachMiss(1) > 0.025f)
                problems.Add($"{label}: left hand misses grip by {Player.Body.ReachMiss(1):0.000} m");
            if (twoHanded && vpOff.y < 0.04f)
                problems.Add($"{label}: off-hand cut off at bottom of screen (vpOff.y={vpOff.y:0.00})");

            fpTiles.Add(RenderShot(cam.position, cam.rotation, Player.View.fieldOfView, W, H, Player.View.nearClipPlane));
            closeTiles.Add(RenderShot(cam.position, Quaternion.LookRotation(fist - cam.position, cam.up), 24f, 480, 400, 0.03f));
            Vector3 sideFrom = fist - cam.right * 0.28f - cam.forward * 0.14f + cam.up * 0.08f;
            closeTiles.Add(RenderShot(sideFrom, Quaternion.LookRotation(fist - sideFrom, Vector3.up), 28f, 480, 400, 0.03f));
        }

        Time.timeScale = 1f;
        Directory.CreateDirectory(LogFolder);
        SaveSheet(Path.Combine(LogFolder, "fp_grip_check.jpg"), fpTiles, 2, W, H);
        SaveSheet(Path.Combine(LogFolder, "fp_grip_closeup.jpg"), closeTiles, 4, 480, 400);
        Debug.Log("[QA] FirstPersonWeaponGripTests:\n" + report);
        Assert.IsEmpty(problems, string.Join("\n", problems) + "\n\n" + report);
    }

    static void SaveSheet(string path, List<Texture2D> tiles, int cols, int w, int h)
    {
        int rows = (tiles.Count + cols - 1) / cols;
        var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGBA32, false);
        for (int i = 0; i < tiles.Count; i++)
        {
            sheet.SetPixels((i % cols) * w, (rows - 1 - i / cols) * h, w, h, tiles[i].GetPixels());
            Object.Destroy(tiles[i]);
        }
        sheet.Apply();
        File.WriteAllBytes(path, sheet.EncodeToJPG(92));
        Object.Destroy(sheet);
    }

    static Texture2D RenderShot(Vector3 pos, Quaternion rot, float fov, int w, int h, float near)
    {
        var cam = new GameObject("QA Grip Cam").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = near;
        cam.farClipPlane = 600f;
        cam.transform.SetPositionAndRotation(pos, rot);
        var big = new RenderTexture(w * Supersample, h * Supersample, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        var req = new RenderPipeline.StandardRequest { destination = big };
        if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
        else { cam.targetTexture = big; cam.Render(); }
        var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(big, rt);
        var img = new Texture2D(w, h, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        img.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        img.Apply();
        RenderTexture.active = null;
        big.Release();
        rt.Release();
        Object.Destroy(big);
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return img;
    }
}

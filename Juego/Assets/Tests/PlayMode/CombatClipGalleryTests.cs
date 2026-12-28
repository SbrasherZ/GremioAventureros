using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// The captured attacks, reactions and gestures (FigureClips.Act) on a man and a woman armed for each: one contact sheet per
// sex, a row per take (ready, wound, contact, following through).
public class CombatClipGalleryTests
{
    const float Dt = 1f / 60f;
    const int W = 260, H = 320;
    const float Windup = 0.6f, After = 0.5f;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "combat"));
    static readonly FigureClips.ActionTake[] Takes = (FigureClips.ActionTake[])Enum.GetValues(typeof(FigureClips.ActionTake));
    readonly List<string> problems = new List<string>();

    // The contact frame falls at the end of the wind-up whatever its length, and the take never runs backwards.
    [Test]
    public void TheContactFrameLandsAtTheEndOfTheWindup()
    {
        foreach (var take in Takes)
        {
            var (natural, rest) = FigureClips.ActionLength(take);
            float start = FigureClips.ActionClipTime(take, natural, rest, 0f);
            float hit = start + natural;
            foreach (float windup in new[] { 0.15f, 0.3f, 0.7f, 1.4f, 3f })
                foreach (float after in new[] { 0.05f, 0.25f, 2f })
                {
                    Assert.AreEqual(hit, FigureClips.ActionClipTime(take, windup, after, windup), 1e-4f, $"{take}: contact at the end of a {windup} s wind-up");
                    float last = start;
                    for (float t = 0f; t < windup + after + 0.5f; t += 0.01f)
                    {
                        float now = FigureClips.ActionClipTime(take, windup, after, t);
                        Assert.GreaterOrEqual(now, last - 1e-4f, $"{take}: runs forward at {t:0.00} s (wind-up {windup}, after {after})");
                        last = now;
                    }
                    Assert.AreEqual(hit + rest, last, 1e-3f, $"{take}: ends on its last frame");
                }
        }
    }

    [UnityTest, Timeout(900000)]
    public IEnumerator EveryTakeOnBothSexes()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 14);
        var light = new GameObject("QA light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(40, 160, 0);
        Time.captureDeltaTime = Dt;
        try
        {
            foreach (bool female in new[] { false, true })
            {
                var sheet = new Texture2D(W * 4, H * Takes.Length, TextureFormat.RGBA32, false);
                for (int row = 0; row < Takes.Length; row++) yield return Capture(female, Takes[row], sheet, Takes.Length - 1 - row);
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(Folder, $"14_tomas_{(female ? "mujer" : "hombre")}.jpg"), sheet.EncodeToJPG(88));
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

    // An action covers the whole body standing and only trunk and arms walking: the hips stay up and the walk keeps playing.
    [UnityTest]
    public IEnumerator AnActionKeepsTheBodyStandingAndWalking()
    {
        var (go, figure) = Fighter(false, FigureClips.ActionTake.SlashA);
        Time.captureDeltaTime = Dt;
        try
        {
            var hips = go.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            for (int i = 0; i < 30; i++) { figure.Tick(Dt, null, false); yield return null; }
            float standing = hips.position.y;
            Assert.IsTrue(figure.Act(FigureClips.ActionTake.Chop, Windup, After), "the take is imported");
            float lowest = float.MaxValue;
            for (int i = 0; i < 120; i++)
            {
                figure.Tick(Dt, null, false);
                yield return null;
                lowest = Mathf.Min(lowest, hips.position.y);
            }
            Assert.Greater(lowest, standing - 0.6f, "the hips stay up through the whole blow and its fade");
            Assert.IsFalse(figure.Acting, "the blow is over");

            for (int i = 0; i < 60; i++) { go.transform.position += Vector3.forward * (2f * Dt); figure.Tick(Dt, null, false); yield return null; }
            Assert.Greater(figure.Clips.LocomotionWeight, 0.9f, "walking on its clips");
            Assert.IsTrue(figure.Act(FigureClips.ActionTake.SlashA, 0.4f, 0.3f));
            for (int i = 0; i < 24; i++) { go.transform.position += Vector3.forward * (2f * Dt); figure.Tick(Dt, null, false); yield return null; }
            Assert.IsTrue(figure.Acting, "the blow plays while walking");
            Assert.Greater(figure.Clips.LocomotionWeight, 0.9f, "the legs keep walking under the blow");
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            UnityEngine.Object.Destroy(go);
        }
    }

    IEnumerator Capture(bool female, FigureClips.ActionTake take, Texture2D sheet, int row)
    {
        var (go, figure) = Fighter(female, take);
        for (int i = 0; i < 20; i++) { figure.Tick(Dt, null, false); yield return null; }
        if (!figure.Act(take, Windup, After)) problems.Add($"{take}: the take {FigureClips.ActionClipName(take)} is missing");
        float[] at = { 0.02f, Windup - 0.15f, Windup, Windup + 0.2f };
        float clock = 0f;
        for (int col = 0; col < at.Length; col++)
        {
            while (clock < at[col]) { figure.Tick(Dt, null, false); clock += Dt; yield return null; }
            if (col == 2 && !figure.Acting) problems.Add($"{(female ? "woman" : "man")} {take}: nothing playing at the contact");
            var dir = Quaternion.Euler(0, 180f - 35f, 0) * Vector3.forward;   // the figure faces +Z; the camera looks back at it
            var centre = go.transform.position + Vector3.up * 0.1f;
            var image = Render($"{take}_{col}", centre - dir * 4.2f, centre, 34f);
            sheet.SetPixels(col * W, row * H, W, H, image.GetPixels());
            UnityEngine.Object.Destroy(image);
        }
        UnityEngine.Object.Destroy(go);
    }

    // A fighter of the sex asked for, armed as the take wants: fists, mace and shield, two daggers, or a sword.
    static (GameObject go, AdventurerFigure figure) Fighter(bool female, FigureClips.ActionTake take)
    {
        Weapon Find(WeaponFamily family, Func<Weapon, bool> ok)
        {
            for (int i = 0; i < 4000; i++)
            {
                var w = WeaponGenerator.Generate(family, 977 + i * 104729, null, Rarity.Rare);
                if (ok(w)) return w;
            }
            return WeaponGenerator.Generate(family, 977, null, Rarity.Rare);
        }
        Attire attire;
        Weapon main, off = null;
        switch (take)
        {
            case FigureClips.ActionTake.Hook: case FigureClips.ActionTake.Cross: case FigureClips.ActionTake.Jab:
                attire = Attire.Brawler;
                main = Find(WeaponFamily.Gauntlets, w => true);
                break;
            case FigureClips.ActionTake.ShieldBash: case FigureClips.ActionTake.ShieldCharge:
                attire = Attire.Knight;
                main = Find(WeaponFamily.Mace, w => w.Hands == Handedness.OneHanded);
                off = Find(WeaponFamily.Shield, w => w.Type == WeaponType.Shield);
                break;
            case FigureClips.ActionTake.DaggerRight: case FigureClips.ActionTake.DaggerLeft: case FigureClips.ActionTake.DaggerBack: case FigureClips.ActionTake.Throw: case FigureClips.ActionTake.Pounce:
                attire = Attire.Thief;
                main = Find(WeaponFamily.Dagger, w => true);
                off = Find(WeaponFamily.Dagger, w => w != main);
                break;
            default:
                attire = Attire.Warrior;
                main = Find(WeaponFamily.Sword, w => w.Hands == Handedness.OneHanded);
                break;
        }
        for (int seed = 1; ; seed++)
        {
            var go = new GameObject("Fighter");
            go.transform.position = Stage + Vector3.up; // the figure's origin is a metre above its soles
            var figure = AdventurerFigure.CreateFighter(go.transform, attire, seed, main, off);
            var human = go.GetComponentInChildren<HumanBody>();
            if (seed >= 40 || (human != null && human.Female == female))
            {
                figure.FaceNow(0f);
                return (go, figure);
            }
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    Texture2D Render(string name, Vector3 from, Vector3 lookAt, float fov)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.21f, 0.24f);
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(W, H, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        rt.Release();
        UnityEngine.Object.Destroy(rt);
        UnityEngine.Object.Destroy(cam.gameObject);
        return image;
    }
}

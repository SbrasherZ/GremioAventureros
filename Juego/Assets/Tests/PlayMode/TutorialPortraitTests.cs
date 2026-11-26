using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Saves the advisor's bust portrait so it can be judged by eye (works in batch mode: it reads the portrait texture).
public class TutorialPortraitTests : GuildSceneFixture
{
    [UnityTest, Timeout(60000)]
    public IEnumerator TheAdvisorPortraitRendersAndIsSaved()
    {
        yield return null;
        Game.Guild.StartBossTutorial();
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(GuildBootstrap);
        type.GetMethod("EnsureTutorialPortrait", Hidden).Invoke(Game, null);
        for (int i = 0; i < 10; i++) yield return null;
        var texture = (RenderTexture)type.GetField("tutorialPortraitTex", Hidden).GetValue(Game);
        var cam = (Camera)type.GetField("tutorialPortraitCam", Hidden).GetValue(Game);
        Assert.IsNotNull(texture);
        cam.Render();

        var body = (HumanBody)type.GetField("tutorialPortraitBody", Hidden).GetValue(Game);
        var glasses = body.GetComponentInChildren<GlassesAccessory>(true);
        Assert.IsNotNull(glasses, "the advisor wears her glasses");
        var inverse = body.transform;
        foreach (var bone in new[] { "Head", "LeftEye", "RightEye" })
        {
            var t = body.Bone(bone);
            Debug.Log($"[Portrait] {bone} {(t == null ? "missing" : inverse.InverseTransformPoint(t.position).ToString("F4"))}");
        }
        foreach (var r in glasses.GetComponentsInChildren<MeshRenderer>(true))
            Debug.Log($"[Portrait] {r.name} center {inverse.InverseTransformPoint(r.bounds.center).ToString("F4")} size {r.bounds.size.ToString("F4")} on {r.enabled && r.gameObject.activeInHierarchy} {r.sharedMaterial.shader.name}");
        foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var eye = body.Bone("LeftEye");
            if (eye == null) continue;
            var eyeLocal = inverse.InverseTransformPoint(eye.position);
            float front = float.MinValue;
            foreach (var v in baked.vertices)
            {
                var p = inverse.InverseTransformPoint(skin.transform.TransformPoint(v));
                if (Mathf.Abs(p.y - eyeLocal.y) < 0.02f && Mathf.Abs(Mathf.Abs(p.x) - 0.035f) < 0.025f) front = Mathf.Max(front, p.z);
            }
            if (front > float.MinValue) Debug.Log($"[Portrait] {skin.name} front at eye height z={front:F4}");
        }

        var previous = RenderTexture.active;
        RenderTexture.active = texture;
        var picture = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
        picture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
        picture.Apply();
        RenderTexture.active = previous;

        string folder = Path.Combine(Application.dataPath, "../Logs/screenshots/tutorial");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "consejera.png"), picture.EncodeToPNG());
        Object.Destroy(picture);
    }
}

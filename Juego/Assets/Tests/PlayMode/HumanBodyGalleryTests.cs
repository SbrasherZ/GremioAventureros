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

// Spawns the neutral male/female VRoid human bases plus 6 random males and 6 random females (seeds 1..6)
// on an elevated stage, verifies blend shapes and bounds, and saves front and 3/4 view screenshot sheets.
public class HumanBodyGalleryTests
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "humanos"));
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly Color Background = new Color(0.20f, 0.21f, 0.24f);

    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureHumanLineups()
    {
        Directory.CreateDirectory(Folder);
        var cleanup = new List<Object>();
        var problems = new List<string>();

        try
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.position = Stage + Vector3.down * 0.01f;
            floor.transform.localScale = new Vector3(14f, 0.02f, 8f);
            floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.40f, 0.38f);
            cleanup.Add(floor);

            var keyLight = new GameObject("QA Human Key Light").AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.0f;
            keyLight.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
            cleanup.Add(keyLight.gameObject);

            var fillLight = new GameObject("QA Human Fill Light").AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.45f;
            fillLight.transform.rotation = Quaternion.Euler(22f, 155f, 0f);
            cleanup.Add(fillLight.gameObject);

            const float SpacingX = 0.95f;
            const float BackRowZ = 0.85f;
            const float FrontRowZ = -0.85f;

            var bodies = new List<(HumanBody body, bool isNeutral)>();

            for (int row = 0; row < 2; row++)
            {
                bool female = row == 1;
                float z = female ? FrontRowZ : BackRowZ;

                for (int col = 0; col < 7; col++)
                {
                    float x = (col - 3f) * SpacingX;
                    var holder = new GameObject(female ? $"Female_{col}" : $"Male_{col}");
                    holder.transform.position = Stage + new Vector3(x, 0f, z);
                    holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    cleanup.Add(holder);

                    var body = HumanBody.Create(holder.transform, female);
                    if (col == 0)
                    {
                        var neutralLook = new CharacterLook { Female = female };
                        body.Apply(
                            neutralLook,
                            HumanBody.BaseSkinTone,
                            new Color(0.22f, 0.16f, 0.12f),
                            new Color(0.32f, 0.22f, 0.14f));
                        bodies.Add((body, true));
                    }
                    else
                    {
                        int seed = col;
                        var rng = new System.Random(seed * 100 + (female ? 1 : 0));
                        var look = HumanBody.RandomLook(seed, female);
                        body.Apply(
                            look,
                            HumanBody.RandomSkin(rng),
                            HumanBody.RandomHair(rng),
                            HumanBody.RandomEyes(rng));
                        bodies.Add((body, false));
                    }
                }
            }

            yield return null;

            foreach (var (body, isNeutral) in bodies)
            {
                Assert.AreEqual(0, body.MissingBlendShapeCount,
                    $"{body.transform.parent.name} is missing creator blend shapes.");

                var smr = body.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(smr, $"{body.transform.parent.name} has no SkinnedMeshRenderer.");

                // facing: the holder turns the body 180 degrees to face the camera, so a body facing Unity +Z has its left hand at world +X
                var leftHand = System.Array.Find(body.GetComponentsInChildren<Transform>(), t => t.name == "LeftHand");
                if (leftHand == null || leftHand.position.x - body.transform.parent.position.x < 0.3f)
                    problems.Add($"{body.transform.parent.name} does not face Unity +Z (left hand not on its left).");

                Bounds bounds = smr.bounds;
                float floorDelta = Mathf.Abs(bounds.min.y - Stage.y);
                if (floorDelta > 0.03f)
                    problems.Add($"{body.transform.parent.name} min bounds y ({bounds.min.y:0.000}) is {floorDelta:0.000} m from floor ({Stage.y:0.000}).");

                if (isNeutral)
                {
                    // the renderer's bounds are a loose bone-based box: measure the posed vertices instead
                    var baked = new Mesh();
                    smr.BakeMesh(baked, true);
                    float lo = float.MaxValue, hi = float.MinValue;
                    foreach (var v in baked.vertices)
                    {
                        float y = (smr.transform.rotation * v).y;
                        lo = Mathf.Min(lo, y);
                        hi = Mathf.Max(hi, y);
                    }
                    Object.Destroy(baked);
                    bounds.size = new Vector3(bounds.size.x, hi - lo, bounds.size.z);
                    float heightDelta = Mathf.Abs(bounds.size.y - body.Height);
                    if (heightDelta > 0.04f)
                        problems.Add($"{body.transform.parent.name} bounds height ({bounds.size.y:0.000}) differs by {heightDelta:0.000} m from HumanBody.Height ({body.Height:0.000}).");
                }
            }

            const int Width = 1600, Height = 900;
            var frontShot = Shot("humanos_frente",
                Stage + new Vector3(0f, 1.45f, -6.2f),
                Stage + new Vector3(0f, 0.95f, 0f),
                28f, Width, Height, problems);
            File.WriteAllBytes(Path.Combine(Folder, "humanos_frente.png"), frontShot.EncodeToPNG());
            Object.Destroy(frontShot);

            var threeQuarterShot = Shot("humanos_tres_cuartos",
                Stage + new Vector3(-4.2f, 1.85f, -5.2f),
                Stage + new Vector3(0f, 0.95f, 0f),
                30f, Width, Height, problems);
            File.WriteAllBytes(Path.Combine(Folder, "humanos_tres_cuartos.png"), threeQuarterShot.EncodeToPNG());
            Object.Destroy(threeQuarterShot);

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            for (int i = 0; i < cleanup.Count; i++)
            {
                if (cleanup[i] != null)
                    Object.Destroy(cleanup[i]);
            }
        }
    }

    internal static Texture2D Shot(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height, List<string> problems)
    {
        var cam = new GameObject("QA Human Camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 600f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));

        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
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
        int magenta = pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230);
        if (magenta > pixels.Length / 200)
            problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");

        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}

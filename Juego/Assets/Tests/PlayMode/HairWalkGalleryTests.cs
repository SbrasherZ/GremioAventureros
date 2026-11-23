using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Twin braids (trenzas) on a figure walking slowly past the camera, seen from the side: at rest, then mid-walk.
// The braids must not sweep back as if running nor sink into the neck (HairSpring.BodyTravelFollow).
public class HairWalkGalleryTests
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "humanos"));
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    const float Dt = 1f / 60f;
    const float SlowWalk = 1.0f; // m/s
    const float MaxBraidSweep = 0.10f; // m a braid joint may move off its rest spot (relative to the body) mid-walk
    const float NeckColliderUp = 0.028f; // HairSpring.NeckUpOffset

    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureBraidsWalkingSlowly()
    {
        Directory.CreateDirectory(Folder);
        var problems = new List<string>();
        var cleanup = new List<Object>();
        try
        {
            var key = new GameObject("QA Braid Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
            cleanup.Add(key.gameObject);

            var a = new Adventurer("Mira", Rank.C) { Class = AdventurerClass.Sorcerer, Gender = Gender.Female };
            var go = new GameObject(a.Name);
            go.transform.position = Stage + Vector3.up; // the NPC's root is 1 m over the floor
            cleanup.Add(go);
            var figure = AdventurerFigure.Create(go.transform, a);
            figure.FaceNow(90f); // walks along +X, the camera looks along +Z at her left side
            var body = go.GetComponentInChildren<HumanBody>();
            body.SetHair("trenzas");
            yield return null;
            var spring = go.GetComponentInChildren<HairSpring>();
            Assert.IsNotNull(spring, "trenzas has no HairSpring");
            var hairMesh = body.HairRenderer.sharedMesh;
            Assert.IsTrue(hairMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color),
                "trenzas lost its vertex colours: the braids would take the angel ring (pelos_vroid.py braid())");

            var braid = new List<Transform>();
            Transform neck = null;
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("HairJoint-trenza_") && !t.name.EndsWith("_0")) braid.Add(t); // _0 hides under the bob
                if (t.name == "Neck") neck = t;
            }
            Assert.Greater(braid.Count, 4, "no braid joints found");
            Assert.IsNotNull(neck, "no Neck bone");

            void Step(Vector3 move)
            {
                go.transform.position += move;
                figure.Tick(Dt, null, false);
                spring.Simulate(Dt);
            }
            float NeckClearance()
            {
                Vector3 c = neck.position + Vector3.up * NeckColliderUp;
                float min = float.MaxValue;
                foreach (var b in braid) min = Mathf.Min(min, Vector3.Distance(b.position, c));
                return min;
            }

            for (int i = 0; i < 30; i++) Step(Vector3.zero);
            var rest = new Vector3[braid.Count];
            for (int i = 0; i < braid.Count; i++) rest[i] = go.transform.InverseTransformPoint(braid[i].position);
            float restClearance = NeckClearance();
            var cam = new Vector3(0f, 1.45f, -2.6f);
            var at = new Vector3(0f, 1.3f, 0f);
            var shots = new List<Texture2D> { HumanBodyGalleryTests.Shot("trenzas_quieta", Stage + cam, Stage + at, 30f, 640, 640, problems) };
            // close-ups at rest of where each braid leaves the bob: from her left side, her front-left and from below
            Vector3 nape = neck.position + Vector3.up * 0.06f;
            var close = new List<Texture2D>
            {
                HumanBodyGalleryTests.Shot("trenzas_cuello_lado", nape + new Vector3(0f, 0.02f, -0.75f), nape, 22f, 640, 640, problems),
                HumanBodyGalleryTests.Shot("trenzas_cuello_frente", nape + new Vector3(0.55f, 0.05f, -0.45f), nape, 22f, 640, 640, problems),
                HumanBodyGalleryTests.Shot("trenzas_cuello_abajo", nape + new Vector3(-0.1f, -0.12f, -0.45f), nape, 22f, 640, 640, problems), // from below the bob edge
            };
            var closeSheet = new Texture2D(640 * close.Count, 640, TextureFormat.RGBA32, false);
            for (int i = 0; i < close.Count; i++) closeSheet.SetPixels32(640 * i, 0, 640, 640, close[i].GetPixels32());
            closeSheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "trenzas_cuello.png"), closeSheet.EncodeToPNG());
            foreach (var t in close) Object.Destroy(t);
            Object.Destroy(closeSheet);

            float sweep = 0f, walkClearance = float.MaxValue;
            for (int i = 0; i < 90; i++)
            {
                Step(new Vector3(SlowWalk * Dt, 0f, 0f));
                if (i < 30) continue; // past the first steps, while walking steadily
                for (int b = 0; b < braid.Count; b++)
                    sweep = Mathf.Max(sweep, Vector3.Distance(go.transform.InverseTransformPoint(braid[b].position), rest[b]));
                walkClearance = Mathf.Min(walkClearance, NeckClearance());
            }
            Vector3 walked = go.transform.position - (Stage + Vector3.up);
            shots.Add(HumanBodyGalleryTests.Shot("trenzas_caminando", Stage + walked + cam, Stage + walked + at, 30f, 640, 640, problems));

            var sheet = new Texture2D(640 * shots.Count, 640, TextureFormat.RGBA32, false);
            for (int i = 0; i < shots.Count; i++) sheet.SetPixels32(640 * i, 0, 640, 640, shots[i].GetPixels32());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "trenzas_caminando.png"), sheet.EncodeToPNG());
            foreach (var t in shots) Object.Destroy(t);
            Object.Destroy(sheet);

            Debug.Log($"[QA] trenzas walking {SlowWalk} m/s: braid sweep {sweep:0.000} m, neck clearance rest {restClearance:0.000} m, walking {walkClearance:0.000} m");
            if (sweep > MaxBraidSweep) problems.Add($"braids sweep {sweep:0.000} m off rest at a slow walk (max {MaxBraidSweep})");
            if (walkClearance < restClearance - 0.01f) problems.Add($"braids close in on the neck while walking ({walkClearance:0.000} m vs {restClearance:0.000} at rest)");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }
}

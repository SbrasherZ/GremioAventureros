using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Every VRoid hairstyle on both bare bodies: close-ups of the neck from the side and from below the hair edge (hair that
// seems to grow out of the neck), plus how far its spring joints sweep at a slow walk and how close they come to the neck.
// Sheets Logs/screenshots/humanos/peinados_cuello_<f|m>_<lado|abajo>.png, styles in alphabetical order, 6 per row.
public class HairStylesNeckSurveyTests
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "humanos"));
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    const float Dt = 1f / 60f;
    const float SlowWalk = 1.0f; // m/s
    const float NeckColliderUp = 0.028f; // HairSpring.NeckUpOffset
    const int Cell = 300, Columns = 6;

    [UnityTest, Timeout(300000)]
    public IEnumerator SurveyNeckAndWalkForEveryStyle()
    {
        Directory.CreateDirectory(Folder);
        var styles = Directory.GetFiles(Path.Combine(Application.dataPath, "Resources", "Personajes"), "pelo_*_f.fbx")
            .Select(p => Path.GetFileNameWithoutExtension(p).Substring(5, Path.GetFileNameWithoutExtension(p).Length - 7))
            .OrderBy(s => s, System.StringComparer.Ordinal).ToArray();
        Debug.Log("[QA] hair survey order: " + string.Join(", ", styles));
        var problems = new List<string>();
        var cleanup = new List<Object>();
        try
        {
            var key = new GameObject("QA Survey Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
            cleanup.Add(key.gameObject);

            foreach (bool female in new[] { true, false })
            {
                var holders = new List<GameObject>();
                var springs = new List<HairSpring>();
                var necks = new List<Transform>();
                var joints = new List<Transform[]>();
                for (int i = 0; i < styles.Length; i++)
                {
                    var holder = new GameObject($"Survey_{styles[i]}");
                    holder.transform.position = Stage + new Vector3(i * 3f, 0f, female ? 0f : 6f);
                    holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // faces -Z
                    cleanup.Add(holder);
                    var body = HumanBody.Create(holder.transform, female);
                    body.Apply(new CharacterLook { Female = female }, HumanBody.BaseSkinTone, new Color(0.30f, 0.20f, 0.14f), new Color(0.32f, 0.22f, 0.14f));
                    // arms down as in the game before the hair (and its arm spheres) is built: the T-pose put the shoulder spheres in long hair
                    var bones = holder.GetComponentsInChildren<Transform>();
                    foreach (var armSide in new[] { "Left", "Right" })
                    {
                        var upper = bones.First(t => t.name == armSide + "UpperArm");
                        var lower = bones.First(t => t.name == armSide + "LowerArm");
                        Vector3 dir = lower.position - upper.position;
                        Vector3 outward = Vector3.ProjectOnPlane(dir, Vector3.up).normalized;
                        upper.rotation = Quaternion.FromToRotation(dir, Vector3.down + outward * 0.25f) * upper.rotation;
                    }
                    body.SetHair(styles[i]);
                    holders.Add(holder);
                    springs.Add(holder.GetComponentInChildren<HairSpring>());
                    necks.Add(bones.First(t => t.name == "Neck"));
                    joints.Add(holder.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("HairJoint-")).ToArray());
                }
                yield return null;

                void Step(Vector3 move)
                {
                    for (int i = 0; i < holders.Count; i++)
                    {
                        holders[i].transform.position += move;
                        if (springs[i] != null) springs[i].Simulate(Dt);
                    }
                }
                for (int s = 0; s < 30; s++) Step(Vector3.zero);

                var side = new Texture2D(Cell * Columns, Cell * ((styles.Length + Columns - 1) / Columns), TextureFormat.RGBA32, false);
                var below = new Texture2D(side.width, side.height, TextureFormat.RGBA32, false);
                var front = new Texture2D(side.width, side.height, TextureFormat.RGBA32, false);
                var walking = new Texture2D(side.width, side.height, TextureFormat.RGBA32, false);
                var rest = new List<Vector3[]>();
                var restClear = new float[styles.Length];
                for (int i = 0; i < styles.Length; i++)
                {
                    Vector3 nape = necks[i].position + Vector3.up * 0.06f;
                    int x = (i % Columns) * Cell, y = side.height - Cell - (i / Columns) * Cell;
                    var a = HumanBodyGalleryTests.Shot($"{styles[i]}_lado", nape + new Vector3(0.75f, 0.02f, 0f), nape, 24f, Cell, Cell, problems);
                    var b = HumanBodyGalleryTests.Shot($"{styles[i]}_abajo", nape + new Vector3(0.45f, -0.12f, -0.1f), nape, 24f, Cell, Cell, problems);
                    var f = HumanBodyGalleryTests.Shot($"{styles[i]}_frente", nape + new Vector3(0.4f, 0.0f, -0.6f), nape, 26f, Cell, Cell, problems);
                    front.SetPixels32(x, y, Cell, Cell, f.GetPixels32());
                    Object.Destroy(f);
                    side.SetPixels32(x, y, Cell, Cell, a.GetPixels32());
                    below.SetPixels32(x, y, Cell, Cell, b.GetPixels32());
                    Object.Destroy(a);
                    Object.Destroy(b);
                    rest.Add(joints[i].Select(j => holders[i].transform.InverseTransformPoint(j.position)).ToArray());
                    restClear[i] = NeckClearance(joints[i], necks[i]);
                }
                string sex = female ? "f" : "m";
                side.Apply();
                below.Apply();
                File.WriteAllBytes(Path.Combine(Folder, $"peinados_cuello_{sex}_lado.png"), side.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(Folder, $"peinados_cuello_{sex}_abajo.png"), below.EncodeToPNG());
                front.Apply();
                File.WriteAllBytes(Path.Combine(Folder, $"peinados_cuello_{sex}_frente.png"), front.EncodeToPNG());
                Object.Destroy(front);
                Object.Destroy(side);
                Object.Destroy(below);

                var sweep = new float[styles.Length];
                var walkClear = Enumerable.Repeat(float.MaxValue, styles.Length).ToArray();
                for (int s = 0; s < 90; s++)
                {
                    Step(new Vector3(0f, 0f, -SlowWalk * Dt)); // forward (the bodies face -Z)
                    if (s < 30) continue;
                    for (int i = 0; i < styles.Length; i++)
                    {
                        for (int j = 0; j < joints[i].Length; j++)
                            sweep[i] = Mathf.Max(sweep[i], Vector3.Distance(holders[i].transform.InverseTransformPoint(joints[i][j].position), rest[i][j]));
                        walkClear[i] = Mathf.Min(walkClear[i], NeckClearance(joints[i], necks[i]));
                    }
                }
                for (int i = 0; i < styles.Length; i++)
                {
                    // whole figure from her left side, mid-walk: how far the hair trails
                    Vector3 mid = holders[i].transform.position + Vector3.up * 1.1f;
                    var w = HumanBodyGalleryTests.Shot($"{styles[i]}_caminando", mid + new Vector3(2.6f, 0.1f, 0f), mid, 30f, Cell, Cell, problems);
                    walking.SetPixels32((i % Columns) * Cell, walking.height - Cell - (i / Columns) * Cell, Cell, Cell, w.GetPixels32());
                    Object.Destroy(w);
                }
                walking.Apply();
                File.WriteAllBytes(Path.Combine(Folder, $"peinados_cuello_{sex}_caminando.png"), walking.EncodeToPNG());
                Object.Destroy(walking);
                for (int i = 0; i < styles.Length; i++)
                    Debug.Log($"[QA] hair survey {sex} {styles[i],-20} joints {joints[i].Length,3}  walk sweep {sweep[i]:0.000} m  " +
                              $"neck clearance rest {(restClear[i] < 9f ? restClear[i].ToString("0.000") : "-")} walking {(walkClear[i] < 9f ? walkClear[i].ToString("0.000") : "-")}");
                foreach (var h in holders) Object.Destroy(h);
                yield return null;
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }

    // closest hair joint hanging below the jaw (a joint above it sits in the hair mass) to the neck collider centre
    static float NeckClearance(Transform[] joints, Transform neck)
    {
        Vector3 c = neck.position + Vector3.up * NeckColliderUp;
        float min = float.MaxValue;
        foreach (var j in joints)
            if (j.position.y < c.y + 0.04f) min = Mathf.Min(min, Vector3.Distance(j.position, c));
        return min;
    }
}

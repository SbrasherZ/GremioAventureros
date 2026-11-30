using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The bust spring (BodyJiggle) on the real VRoid woman at the creator's smallest, middle and biggest bust: walking, then
// braking out of a dash. Measures the swing and shoots her left side close up: at rest and 4, 11 and 60 frames after the stop.
public class BodyJiggleGalleryTests
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "humanos"));
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    const float Dt = 1f / 60f;
    const float Walk = 1.4f; // m/s
    const float DashSpeed = 5f;
    const int DashFrames = 18;
    static readonly int[] ShotFrames = { 4, 11, 60 };
    const int Px = 400;

    // The creator's biggest bust at Bust_Big × 1, 1.5, 2 and 2.5 (the key scales the bust about its centre, so past 100 %
    // it just keeps growing): base body from her front-left and from the side, then in the plate kit (its cups copy the key).
    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureBiggestBustOptions()
    {
        Directory.CreateDirectory(Folder);
        var problems = new List<string>();
        var cleanup = new List<Object>();
        var shots = new List<Texture2D>();
        float[] weights = { 100f, 150f, 200f, 250f };
        try
        {
            var key = new GameObject("QA Bust Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(30f, -60f, 0f);
            cleanup.Add(key.gameObject);

            for (int row = 0; row < 3; row++)
                foreach (float weight in weights)
                {
                    var a = new Adventurer("Mira", Rank.C) { Class = AdventurerClass.Sorcerer, Gender = Gender.Female };
                    var go = new GameObject(a.Name + weight);
                    go.transform.position = Stage + Vector3.up;
                    var figure = AdventurerFigure.Create(go.transform, a);
                    figure.FaceNow(90f); // faces +X
                    var body = go.GetComponentInChildren<HumanBody>();
                    body.SetOutfit(default);
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        if (r != body.SkinRenderer) r.enabled = false;
                    yield return null; // the figure applies its own look on its first frame: set the key after it
                    figure.Tick(Dt, null, false);
                    var mesh = body.SkinRenderer.sharedMesh;
                    body.SkinRenderer.SetBlendShapeWeight(mesh.GetBlendShapeIndex("Bust_Small"), 0f);
                    body.SkinRenderer.SetBlendShapeWeight(mesh.GetBlendShapeIndex("Bust_Big"), weight);
                    if (row == 2) HeavyArmour.Equip(body, 1).SyncShapes();
                    if (body.SkinRenderer.GetBlendShapeWeight(mesh.GetBlendShapeIndex("Bust_Big")) != weight) problems.Add($"Bust_Big did not stay at {weight}");

                    Vector3 c = body.Bone("UpperChest").position + Vector3.down * 0.06f;
                    Vector3 from = row == 1 ? c + new Vector3(0.10f, 0.03f, -1.0f) : c + new Vector3(0.75f, 0.10f, -0.65f);
                    shots.Add(HumanBodyGalleryTests.Shot($"busto_max_{weight}_{row}", from, c, 30f, Px, Px, problems));
                    Object.Destroy(go);
                    yield return null;
                }

            int cols = weights.Length;
            var sheet = new Texture2D(Px * cols, Px * 3, TextureFormat.RGBA32, false);
            for (int i = 0; i < shots.Count; i++)
                sheet.SetPixels32(Px * (i % cols), Px * (2 - i / cols), Px, Px, shots[i].GetPixels32());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "busto_maximo_opciones.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in shots) if (t != null) Object.Destroy(t);
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureBustWalkingAndBrakingADash()
    {
        Directory.CreateDirectory(Folder);
        var problems = new List<string>();
        var cleanup = new List<Object>();
        var rows = new List<List<Texture2D>>();
        try
        {
            var key = new GameObject("QA Jiggle Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
            cleanup.Add(key.gameObject);

            foreach (int chest in new[] { 0, 50, 100 })
            {
                var a = new Adventurer("Mira", Rank.C) { Class = AdventurerClass.Sorcerer, Gender = Gender.Female };
                var go = new GameObject(a.Name + chest);
                go.transform.position = Stage + Vector3.up; // the NPC's root is 1 m over the floor
                var figure = AdventurerFigure.Create(go.transform, a);
                figure.FaceNow(90f); // walks along +X, the camera looks along +Z at her left side
                var body = go.GetComponentInChildren<HumanBody>();
                var look = new CharacterLook { Female = true };
                look.Set("chest", chest);
                body.Apply(look, new Color(0.96f, 0.82f, 0.72f), new Color(0.35f, 0.22f, 0.14f), new Color(0.3f, 0.45f, 0.6f));
                var jiggle = body.Jiggle;
                Assert.IsNotNull(jiggle, "the woman has no BodyJiggle (LeftBust1/2, RightBust1/2 missing?)");
                Assert.AreEqual(2, jiggle.PartCount);
                Transform tip = body.Bone("LeftBust2");
                body.SetOutfit(default); // painted underwear only, and nothing in front of the bust: hair, staff, cloak
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    if (r != body.SkinRenderer) r.enabled = false;
                yield return null;

                void Step(Vector3 move)
                {
                    go.transform.position += move;
                    figure.Tick(Dt, null, false);
                    jiggle.Simulate(Dt);
                }
                float Swing() => Mathf.Max(jiggle.Swing(0).magnitude, jiggle.Swing(1).magnitude);
                Vector3 restTip = Vector3.zero; // in her root's space, standing
                // Left side, a bit from the front so the bust stands against the background; a red line at the
                // standing tip height shows how far it rides up or down.
                Texture2D Side(string name)
                {
                    Vector3 c = go.transform.TransformPoint(restTip) + Vector3.down * 0.05f;
                    Vector3 from = c + new Vector3(0.30f, 0.02f, -0.80f);
                    var tex = HumanBodyGalleryTests.Shot(name, from, c, 26f, Px, Px, problems);
                    var probe = new GameObject("QA probe").AddComponent<Camera>();
                    probe.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
                    probe.fieldOfView = 26f;
                    probe.aspect = 1f;
                    probe.enabled = false;
                    int y = Mathf.RoundToInt(probe.WorldToViewportPoint(go.transform.TransformPoint(restTip)).y * Px);
                    Object.Destroy(probe.gameObject);
                    for (int x = 0; x < Px; x += 1) if (y >= 0 && y < Px && (x / 6) % 2 == 0) tex.SetPixel(x, y, Color.red);
                    tex.Apply();
                    return tex;
                }

                var fill = new GameObject("QA fill").AddComponent<Light>();
                fill.type = LightType.Directional;
                fill.intensity = 0.6f;
                fill.transform.rotation = Quaternion.LookRotation(new Vector3(-0.3f, -0.3f, 0.8f));
                fill.transform.SetParent(go.transform, true);

                for (int i = 0; i < 30; i++) Step(Vector3.zero);
                restTip = go.transform.InverseTransformPoint(tip.position);
                var row = new List<Texture2D> { Side($"busto_{chest}_quieta") };
                float walk = 0f;
                for (int i = 0; i < 120; i++)
                {
                    Step(new Vector3(Walk * Dt, 0f, 0f));
                    if (i >= 40) walk = Mathf.Max(walk, Swing());
                }
                float dash = 0f;
                for (int i = 0; i < DashFrames; i++) Step(new Vector3(DashSpeed * Dt, 0f, 0f));
                for (int i = 1; i <= 90; i++)
                {
                    Step(Vector3.zero);
                    dash = Mathf.Max(dash, Swing());
                    if (System.Array.IndexOf(ShotFrames, i) >= 0) row.Add(Side($"busto_{chest}_frena_{i}"));
                }
                float after = Swing();
                rows.Add(row);
                Debug.Log($"[QA] bust {chest}: {jiggle.Frequency:0.0} Hz, cap {jiggle.MaxSwing * 100f:0.0} cm, lever {Vector3.Distance(body.Bone("LeftBust1").position, tip.position) * 100f:0.0} cm, walk {walk * 100f:0.00} cm, dash brake {dash * 100f:0.00} cm, 1.5 s later {after * 1000f:0.0} mm");
                if (dash > jiggle.MaxSwing + 1e-3f) problems.Add($"bust {chest}: swing {dash:0.000} m over its cap {jiggle.MaxSwing:0.000}");
                if (after > 0.001f) problems.Add($"bust {chest}: still swinging {after * 1000f:0.0} mm 1.5 s after the stop");
                if (dash < 0.002f) problems.Add($"bust {chest}: braking a dash barely moves it ({dash * 1000f:0.0} mm)");

                // Heavy armour picks the female torso piece by bust bar (BustBar.TorsoPiece): closed plate up to 35,
                // half-cup from 36 to 69, and under-bust corset from 70 up.
                HeavyArmour.OldWomanPlates = true; // the knight's breastplate closes over any bust (KnightPlatesTests)
                try { HeavyArmour.Equip(body, 1); }
                finally { HeavyArmour.OldWomanPlates = false; }
                string torso = BustBar.TorsoPiece(chest, body.Bound);
                if (torso == BustBar.ClosedPlate && jiggle.ZoneEnabled(JiggleZone.Bust))
                    problems.Add($"bust {chest}: the closed plate ({torso}) left the bust spring on");
                if (torso == BustBar.HalfCup && (!jiggle.ZoneEnabled(JiggleZone.Bust) || !jiggle.ZoneHeld(JiggleZone.Bust)))
                    problems.Add($"bust {chest}: the half-cup plate ({torso}) should keep the bust spring on and held");
                if (torso == BustBar.Corset && (!jiggle.ZoneEnabled(JiggleZone.Bust) || jiggle.ZoneHeld(JiggleZone.Bust)))
                    problems.Add($"bust {chest}: the under-bust corset ({torso}) should leave the bust spring free");
                Object.Destroy(go);
                yield return null;
            }

            var sheet = new Texture2D(Px * rows[0].Count, Px * rows.Count, TextureFormat.RGBA32, false);
            for (int r = 0; r < rows.Count; r++)
                for (int c = 0; c < rows[r].Count; c++)
                    sheet.SetPixels32(Px * c, Px * (rows.Count - 1 - r), Px, Px, rows[r][c].GetPixels32()); // smallest bust on top
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "busto_rebote.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var row in rows) foreach (var t in row) if (t != null) Object.Destroy(t);
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }
}

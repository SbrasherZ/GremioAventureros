using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Three VRoid bodies with the skin on Low (as before), Medium and High: by day, the face up close, and at night by a torch.
public class SkinGalleryTests
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "humanos"));
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureSkinLowMediumHigh()
    {
        Directory.CreateDirectory(Folder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var savedProbe = RenderSettings.ambientProbe;
        try
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.position = Stage + Vector3.down * 0.01f;
            floor.transform.localScale = new Vector3(12f, 0.02f, 6f);
            floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.40f, 0.38f);
            cleanup.Add(floor);

            var sun = new GameObject("QA Skin Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
            cleanup.Add(sun.gameObject);

            var looks = new (bool female, Color skin, Color hair, string style)[]
            {
                (true, new Color(1.00f, 0.90f, 0.84f), new Color(0.92f, 0.78f, 0.45f), "lacio_largo"),
                (false, HumanBody.BaseSkinTone * 0.86f + new Color(0f, 0f, 0f, 0.14f), new Color(0.22f, 0.14f, 0.10f), "despeinado"),
                (true, new Color(0.55f, 0.38f, 0.28f), new Color(0.10f, 0.08f, 0.08f), "coletas"),
            };
            var bodies = new List<HumanBody>();
            for (int i = 0; i < looks.Length; i++)
            {
                var holder = new GameObject($"Skin_{i}");
                holder.transform.position = Stage + new Vector3((i - 1f) * 3f, 0f, 0f);
                holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                cleanup.Add(holder);
                var body = HumanBody.Create(holder.transform, looks[i].female);
                body.Apply(new CharacterLook { Female = looks[i].female }, looks[i].skin, looks[i].hair, new Color(0.32f, 0.22f, 0.14f));
                body.SetHair(looks[i].style);
                bodies.Add(body);
            }

            var torch = new GameObject("QA Skin Torch").AddComponent<Light>();
            torch.type = LightType.Point;
            torch.color = new Color(1.0f, 0.62f, 0.30f);
            torch.range = 6f;
            torch.intensity = 0f;
            cleanup.Add(torch.gameObject);
            yield return null;

            // rows: Low, Medium, High (top to bottom); per body: whole body by day, face by day, body at night by a torch
            const int Cell = 300, PerBody = 3;
            int w = Cell * PerBody * bodies.Count, h = Cell;
            var rows = new Color32[3][];
            for (int level = 0; level < 3; level++)
            {
                Shader.SetGlobalFloat(GraphicsApplier.SkinQualityId, level - 2);
                var row = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int i = 0; i < bodies.Count; i++)
                {
                    var bones = bodies[i].GetComponentsInChildren<Transform>();
                    var head = System.Array.Find(bones, t => t.name == "Head");
                    var hips = System.Array.Find(bones, t => t.name == "Hips");
                    Assert.IsNotNull(head, "no Head bone");
                    Assert.IsNotNull(hips, "no Hips bone");

                    SetDay(sun, torch);
                    var bodyAt = hips.position + Vector3.up * 0.1f;
                    var closeAt = hips.position + Vector3.up * 0.05f; // knees to shoulders, elbows in frame
                    Paste(row, i * PerBody + 0, HumanBodyGalleryTests.Shot($"piel_{level}_{i}_cuerpo", closeAt + new Vector3(0.5f, 0.15f, -1.5f), closeAt, 55f, Cell, Cell, problems));
                    var faceAt = head.position + Vector3.up * 0.06f;
                    Paste(row, i * PerBody + 1, HumanBodyGalleryTests.Shot($"piel_{level}_{i}_cara", faceAt + new Vector3(0.18f, 0.04f, -0.55f), faceAt, 30f, Cell, Cell, problems));

                    SetNight(sun, torch, hips.position + new Vector3(-0.9f, 0.6f, -0.7f));
                    Paste(row, i * PerBody + 2, HumanBodyGalleryTests.Shot($"piel_{level}_{i}_noche", bodyAt + new Vector3(0.9f, 0.3f, -2.6f), bodyAt, 38f, Cell, Cell, problems));
                }
                rows[level] = row.GetPixels32();
                Object.Destroy(row);
            }

            // Medium and High must change the picture, and at night the torch must light them more than Low
            if (Changed(rows[0], rows[1]) < rows[0].Length / 200) problems.Add("Medium skin barely differs from Low");
            if (Changed(rows[1], rows[2]) < rows[0].Length / 400) problems.Add("High skin barely differs from Medium");
            if (NightBrightness(rows[1], w, Cell, PerBody, bodies.Count) <= NightBrightness(rows[0], w, Cell, PerBody, bodies.Count))
                problems.Add("the torch does not light the Medium skin more than the Low one");

            var sheet = new Texture2D(w, h * 3, TextureFormat.RGBA32, false);
            for (int level = 0; level < 3; level++)
                sheet.SetPixels32(0, (2 - level) * h, w, h, rows[level]);
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "piel_bajo_medio_alto.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            Shader.SetGlobalFloat(GraphicsApplier.SkinQualityId, 0f);
            RenderSettings.ambientProbe = savedProbe;
            foreach (var o in cleanup)
                if (o != null) Object.Destroy(o);
        }
    }

    static void SetDay(Light sun, Light torch)
    {
        sun.color = new Color(1f, 0.97f, 0.92f);
        sun.intensity = 1.0f;
        torch.intensity = 0f;
        RenderSettings.ambientProbe = Ambient(new Color(0.36f, 0.38f, 0.42f));
    }

    static void SetNight(Light sun, Light torch, Vector3 torchAt)
    {
        sun.color = new Color(0.45f, 0.55f, 0.85f);
        sun.intensity = 0.15f;
        torch.transform.position = torchAt;
        torch.intensity = 2.5f;
        RenderSettings.ambientProbe = Ambient(new Color(0.08f, 0.09f, 0.13f));
    }

    static SphericalHarmonicsL2 Ambient(Color c)
    {
        var sh = new SphericalHarmonicsL2();
        sh.AddAmbientLight(c);
        return sh;
    }

    static void Paste(Texture2D row, int cell, Texture2D shot)
    {
        row.SetPixels32(cell * shot.width, 0, shot.width, shot.height, shot.GetPixels32());
        Object.Destroy(shot);
    }

    static int Changed(Color32[] a, Color32[] b)
    {
        int changed = 0;
        for (int p = 0; p < a.Length; p++)
            if (Mathf.Abs(a[p].r + a[p].g + a[p].b - b[p].r - b[p].g - b[p].b) > 24) changed++;
        return changed;
    }

    static long NightBrightness(Color32[] row, int w, int cell, int perBody, int count)
    {
        long sum = 0;
        for (int i = 0; i < count; i++)
        {
            int x0 = (i * perBody + 2) * cell;
            for (int y = 0; y < cell; y++)
                for (int x = x0; x < x0 + cell; x++)
                {
                    var c = row[y * w + x];
                    sum += c.r + c.g + c.b;
                }
        }
        return sum;
    }
}

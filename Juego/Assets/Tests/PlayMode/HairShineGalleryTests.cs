using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Same VRoid heads drawn with the hair shine off (Low graphics) and on (Medium and High), stacked in one sheet.
public class HairShineGalleryTests
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "humanos"));
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureHairShineLowVersusHigh()
    {
        Directory.CreateDirectory(Folder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        try
        {
            var key = new GameObject("QA Hair Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.0f;
            key.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
            cleanup.Add(key.gameObject);

            var looks = new (string hair, Color colour, bool female)[]
            {
                ("lacio_largo", new Color(0.92f, 0.78f, 0.45f), true),
                ("melena", new Color(0.22f, 0.14f, 0.10f), false),
                ("coletas", new Color(0.75f, 0.20f, 0.22f), true),
                ("despeinado", new Color(0.30f, 0.45f, 0.80f), false),
                ("media_melena", new Color(0.85f, 0.85f, 0.88f), true),
            };
            var heads = new List<Transform>();
            for (int i = 0; i < looks.Length; i++)
            {
                var holder = new GameObject($"Hair_{looks[i].hair}");
                holder.transform.position = Stage + new Vector3((i - 2f) * 2.2f, 0f, 0f);
                holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                cleanup.Add(holder);
                var body = HumanBody.Create(holder.transform, looks[i].female);
                body.Apply(new CharacterLook { Female = looks[i].female }, HumanBody.BaseSkinTone, looks[i].colour, new Color(0.32f, 0.22f, 0.14f));
                body.SetHair(looks[i].hair);
                Assert.IsNotNull(body.HairRenderer, $"{looks[i].hair}: no hair renderer");
                heads.Add(System.Array.Find(body.GetComponentsInChildren<Transform>(), t => t.name == "Head"));
            }
            yield return null;

            // one close-up per head, slightly from above and to the side so the crown shows: top row Low, bottom row Medium/High
            const int Cell = 360, W = Cell * 5, H = Cell;
            var low = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var high = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int i = 0; i < heads.Count; i++)
            {
                Assert.IsNotNull(heads[i], $"{looks[i].hair}: no Head bone");
                var at = heads[i].position + Vector3.up * 0.08f;
                var from = at + new Vector3(0.35f, 0.38f, -0.85f);
                for (int pass = 0; pass < 2; pass++)
                {
                    Shader.SetGlobalFloat(GraphicsApplier.HairShineOffId, pass == 0 ? 1f : 0f);
                    var shot = HumanBodyGalleryTests.Shot($"pelo_{looks[i].hair}_{pass}", from, at, 28f, Cell, Cell, problems);
                    (pass == 0 ? low : high).SetPixels32(i * Cell, 0, Cell, Cell, shot.GetPixels32());
                    Object.Destroy(shot);
                }
            }

            // the shine must change the picture, and only by brightening (never a broken, darker hair)
            var lowPx = low.GetPixels32();
            var highPx = high.GetPixels32();
            int changed = 0;
            long sumLow = 0, sumHigh = 0;
            for (int p = 0; p < lowPx.Length; p++)
            {
                int a = lowPx[p].r + lowPx[p].g + lowPx[p].b;
                int b = highPx[p].r + highPx[p].g + highPx[p].b;
                if (Mathf.Abs(a - b) > 24) changed++;
                sumLow += a;
                sumHigh += b;
            }
            if (changed < lowPx.Length / 400) problems.Add($"shine barely changes the image ({changed} pixels)");
            if (sumHigh < sumLow) problems.Add("the High hair came out darker than Low overall");

            var sheet = new Texture2D(W, H * 2, TextureFormat.RGBA32, false);
            sheet.SetPixels32(0, H, W, H, lowPx); // top: Low
            sheet.SetPixels32(0, 0, W, H, highPx); // bottom: Medium/High
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "pelo_bajo_vs_alto.png"), sheet.EncodeToPNG());
            Object.Destroy(sheet);
            Object.Destroy(low);
            Object.Destroy(high);

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            Shader.SetGlobalFloat(GraphicsApplier.HairShineOffId, 0f);
            foreach (var o in cleanup)
                if (o != null) Object.Destroy(o);
        }
    }
}

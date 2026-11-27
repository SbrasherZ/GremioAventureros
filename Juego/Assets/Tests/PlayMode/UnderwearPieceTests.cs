using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// 3D underwear garments (banador_f.py): an entry with UnderwearLook.Piece is worn as a thin cloth piece over its painted
// fallback. The sheet puts the painted look (before) next to the 3D piece (after), front and back, bust base and 100.
public class UnderwearPieceTests
{
    const float StageHeightY = 400f;
    const int ShotW = 300;
    const int ShotH = 560;
    const float ShotDist = 1.85f;
    const float ShotFov = 36f;
    const int MaxBust = 100;
    const int WarmFrames = 4;
    static readonly Vector3 Stage = new Vector3(0f, StageHeightY, 0f);
    static readonly int[] PieceEntries = { 20 }; // modern school swimsuit first (author: show the first one before the rest)
    static readonly string GalleryFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes"));

    [UnityTest, Timeout(300000)]
    public IEnumerator PieceEntriesWearTheirClothAndSheet()
    {
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var shots = new List<Texture2D>();
        try
        {
            var sun = new GameObject("UnderwearPieceSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
            cleanup.Add(sun.gameObject);
            var holder = new GameObject("UnderwearPieceWoman");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            var look = new CharacterLook { Female = true };
            body.Apply(look, HumanBody.BaseSkinTone, new Color(0.22f, 0.16f, 0.12f), new Color(0.32f, 0.22f, 0.14f));
            yield return null;
            yield return null;

            Vector3 fwd = Vector3.ProjectOnPlane(body.Bone("LeftToes").position - body.Bone("LeftFoot").position, Vector3.up).normalized;
            float loY = Mathf.Lerp(body.Bone("LeftLowerLeg").position.y, body.Bone("Hips").position.y, 0.25f);
            Vector3 at = new Vector3(Stage.x, 0.5f * (loY + body.Bone("Neck").position.y), Stage.z);

            // warm-up: the first load of a piece is not drawn in the frames right after it (the first front shot came out
            // identical to the painted one, pixel for pixel)
            body.SetUnderwear(UnderwearCatalog.All[PieceEntries[0]].Look);
            HeavyArmour.Equip(body, 0, System.Array.Empty<string>(), kit: false);
            for (int f = 0; f < WarmFrames; f++) yield return null;

            foreach (int idx in PieceEntries)
            {
                var entry = UnderwearCatalog.All[idx].Look;
                Assert.IsFalse(string.IsNullOrEmpty(entry.Piece), $"entry {idx} should name its 3D piece");
                foreach (int bust in new[] { 0, MaxBust })
                {
                    look.Values["chest"] = bust;
                    body.Apply(look, HumanBody.BaseSkinTone, new Color(0.22f, 0.16f, 0.12f), new Color(0.32f, 0.22f, 0.14f));
                    body.SetUnderwear(entry);
                    var old = body.GetComponent<HeavyArmour>();
                    if (old != null) Object.DestroyImmediate(old);
                    foreach (Transform c in body.transform)
                        if (c.name.StartsWith(entry.Piece)) Object.Destroy(c.gameObject);
                    yield return null;
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_antes_frente", at + fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_antes_espalda", at - fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                    HeavyArmour.Equip(body, 0, System.Array.Empty<string>(), kit: false);
                    for (int f = 0; f < WarmFrames; f++) yield return null;
                    var worn = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    Assert.IsTrue(System.Array.Exists(worn, r => r.name.StartsWith(entry.Piece)), $"entry {idx}: {entry.Piece} not worn");
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_ahora_frente", at + fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_ahora_espalda", at - fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                }
            }

            // rows: one per (entry, bust); columns: before front, before back, after front, after back
            int rows = shots.Count / 4;
            var grid = new Texture2D(4 * ShotW, rows * ShotH, TextureFormat.RGBA32, false);
            for (int i = 0; i < shots.Count; i++)
                grid.SetPixels32((i % 4) * ShotW, (rows - 1 - i / 4) * ShotH, ShotW, ShotH, shots[i].GetPixels32());
            grid.Apply();
            File.WriteAllBytes(Path.Combine(GalleryFolder, "unity_banador_escolar_crudo.png"), grid.EncodeToPNG());
            Object.Destroy(grid);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in shots) if (t != null) Object.Destroy(t);
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }
}

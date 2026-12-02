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
    const float CloseDist = 0.42f; // close-up of the cloth (author: show the 2k maps up close)
    const float CloseFov = 30f;
    const int CloseSize = 700;
    const float KeyYaw = 25f;   // the sun comes from beside the camera: it lit the back and every front came out dark
    const float KeyDrop = 0.6f;
    static readonly Vector3 Stage = new Vector3(0f, StageHeightY, 0f);
    static readonly int[] PieceEntries = { 20, 19, 21, 16, 17, 18, 13, 14 }; // school swimsuits, the other suits, corset, bustier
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
            System.Action<Vector3> lit = view => sun.transform.rotation =
                Quaternion.LookRotation(Quaternion.AngleAxis(KeyYaw, Vector3.up) * view + Vector3.down * KeyDrop);

            // warm-up: the first load of a piece is not drawn in the frames right after it (the first front shot came out
            // identical to the painted one, pixel for pixel): every piece once
            foreach (int idx in PieceEntries)
            {
                body.SetUnderwear(UnderwearCatalog.All[idx].Look);
                TakeOff(body);
                yield return null;
                HeavyArmour.Equip(body, 0, System.Array.Empty<string>(), kit: false);
                for (int f = 0; f < WarmFrames; f++) yield return null;
            }

            foreach (int idx in PieceEntries)
            {
                var entry = UnderwearCatalog.All[idx].Look;
                Assert.IsFalse(string.IsNullOrEmpty(entry.Piece), $"entry {idx} should name its 3D piece");
                foreach (int bust in new[] { 0, MaxBust })
                {
                    look.Values["chest"] = bust;
                    body.Apply(look, HumanBody.BaseSkinTone, new Color(0.22f, 0.16f, 0.12f), new Color(0.32f, 0.22f, 0.14f));
                    body.SetUnderwear(entry);
                    TakeOff(body);
                    yield return null;
                    lit(-fwd);
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_antes_frente", at + fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                    lit(fwd);
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_antes_espalda", at - fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                    HeavyArmour.Equip(body, 0, System.Array.Empty<string>(), kit: false);
                    for (int f = 0; f < WarmFrames; f++) yield return null;
                    var worn = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    Assert.IsTrue(System.Array.Exists(worn, r => r.name.StartsWith(entry.Piece)), $"entry {idx}: {entry.Piece} not worn");
                    lit(-fwd);
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_ahora_frente", at + fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                    lit(fwd);
                    shots.Add(HumanBodyGalleryTests.Shot($"pieza_{idx}_{bust}_ahora_espalda", at - fwd * ShotDist, at, ShotFov, ShotW, ShotH, problems));
                    if (bust == 0)
                    {
                        Vector3 chest = body.Bone("Chest").position;
                        Vector3 side = Vector3.Cross(Vector3.up, fwd);
                        lit(-(fwd + 0.6f * side).normalized);
                        var close = HumanBodyGalleryTests.Shot($"pieza_{idx}_cerca", chest + (fwd + 0.6f * side).normalized * CloseDist, chest,
                            CloseFov, CloseSize, CloseSize, problems);
                        File.WriteAllBytes(Path.Combine(GalleryFolder, $"unity_{entry.Piece}_cerca.png"), close.EncodeToPNG());
                        Object.Destroy(close);
                    }
                }
                WriteSheet(shots, $"unity_{entry.Piece}_crudo.png");
                foreach (var t in shots) Object.Destroy(t);
                shots.Clear();
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in shots) if (t != null) Object.Destroy(t);
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }

    // back to the painted look: the kit component and every worn 3D underwear piece
    static void TakeOff(HumanBody body)
    {
        var old = body.GetComponent<HeavyArmour>();
        if (old != null) Object.DestroyImmediate(old);
        foreach (Transform c in body.transform)
            if (System.Array.Exists(PieceEntries, i => c.name.StartsWith(UnderwearCatalog.All[i].Look.Piece))) Object.Destroy(c.gameObject);
    }

    // one sheet per entry: a row per bust; columns: before front, before back, after front, after back
    static void WriteSheet(List<Texture2D> shots, string file)
    {
        int rows = shots.Count / 4;
        var grid = new Texture2D(4 * ShotW, rows * ShotH, TextureFormat.RGBA32, false);
        for (int i = 0; i < shots.Count; i++)
            grid.SetPixels32((i % 4) * ShotW, (rows - 1 - i / 4) * ShotH, ShotW, ShotH, shots[i].GetPixels32());
        grid.Apply();
        File.WriteAllBytes(Path.Combine(GalleryFolder, file), grid.EncodeToPNG());
        Object.Destroy(grid);
    }
}

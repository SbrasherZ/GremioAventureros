using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The Boss's civil hats (herramientas/blender/sombreros_civiles.py): worn in 3D on both sexes, the hair gathered under them.
// Pictures in Logs/screenshots/sombreros.
public class CivilHatTests
{
    const int CrossingsAllowed = 3; // of some thousands of hair triangles: a grazing one is not seen
    static readonly int[] HairStyles = { 0, 3, 6, 9 };

    [UnityTest, Timeout(240000)]
    public IEnumerator BothHatsAreWornOverTheHair()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "sombreros"));
        Directory.CreateDirectory(dir);
        var light = new GameObject("light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(35f, 25f, 0f);
        var cam = new GameObject("cam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.6f, 0.66f);
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 22f;
        cam.aspect = 1f;
        var problems = new List<string>();
        foreach (bool woman in new[] { true, false })
            for (int style = 0; style < GarmentStyles.Count(GearSlot.Head); style++)
                foreach (int hair in HairStyles)
                {
                    string who = $"{(woman ? "f" : "m")}{style}_{hair}";
                    var gear = new BossGear();
                    gear.Civil[(int)GearSlot.Head] = GearItem.OfGarment(GearSlot.Head, style, 0);
                    gear.Civil[(int)GearSlot.Chest] = GearItem.OfGarment(GearSlot.Chest, GearTuning.BossShirtStyle, 0);
                    var root = new GameObject("boss").transform;
                    root.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 180f, 0f));
                    var look = new CharacterLook { Name = "P", Female = woman, Values = new Dictionary<string, int> { { "hair_style", hair } } };
                    var f = AdventurerFigure.CreateBoss(root, look, new Color(0.96f, 0.84f, 0.74f), new Color(0.35f, 0.2f, 0.1f), Color.blue, gear);
                    for (int i = 0; i < 8; i++) { f.Tick(1f / 30f, null, false); yield return null; }
                    string piece = GarmentStyles.Piece(GearSlot.Head, style, woman) + (woman ? "_f" : "_m");
                    var worn = f.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name.StartsWith(piece));
                    if (worn == null) problems.Add($"{who}: {piece} is not worn");
                    else if (worn.sharedMaterials.Any(m => m == null || m.GetTexture("_BaseMap") == null)) problems.Add($"{who}: a material without its map");
                    if (f.Armour != null && f.Armour.HatCrossings > CrossingsAllowed) problems.Add($"{who}: {f.Armour.HatCrossings} hair triangles cross the hat");
                    var at = f.Human.Bone("Head").position + Vector3.up * 0.06f;
                    var rt = new RenderTexture(420, 420, 24) { antiAliasing = 4 };
                    cam.targetTexture = rt;
                    var picture = new Texture2D(840, 420, TextureFormat.RGB24, false);
                    for (int side = 0; side < 2; side++)
                    {
                        cam.transform.position = at + (side == 0 ? new Vector3(0.6f, 0.15f, -1.5f) : new Vector3(-0.9f, 0.3f, 1.3f));
                        cam.transform.LookAt(at);
                        cam.Render();
                        RenderTexture.active = rt;
                        picture.ReadPixels(new Rect(0, 0, 420, 420), side * 420, 0);
                    }
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    File.WriteAllBytes($"{dir}/{who}.jpg", picture.EncodeToJPG(92));
                    rt.Release();
                    Object.Destroy(rt);
                    Object.Destroy(picture);
                    Object.Destroy(root.gameObject);
                    yield return null;
                }
        Object.Destroy(light.gameObject);
        Object.Destroy(cam.gameObject);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }
}

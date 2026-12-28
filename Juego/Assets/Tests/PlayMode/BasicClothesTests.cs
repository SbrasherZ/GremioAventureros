using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The Boss's basic clothes in 3D (herramientas/blender/ropa_basica.py) on several bodies, mixed with the other civil pieces,
// standing, walking, seated and armed. Pictures in Logs/screenshots/ropa_basica.
public class BasicClothesTests
{
    enum Pose { Stand, Walk, Sit, Armed }

    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);

    [UnityTest, Timeout(240000)]
    public IEnumerator Women() => Wear(true);

    [UnityTest, Timeout(240000)]
    public IEnumerator Men() => Wear(false);

    static IEnumerator Wear(bool woman)
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "ropa_basica"));
        Directory.CreateDirectory(dir);
        var made = new List<Object>();
        foreach (var other in Object.FindObjectsByType<Light>()) other.enabled = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);
        foreach (var (pitch, yaw, power) in new[] { (38f, 25f, 1f), (20f, 200f, 0.4f) })
        {
            var light = new GameObject("light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = power;
            light.shadows = pitch > 30f ? LightShadows.Soft : LightShadows.None;
            light.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            made.Add(light.gameObject);
        }
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = Stage + Vector3.down * 0.05f;
        floor.transform.localScale = new Vector3(60f, 0.1f, 60f);
        made.Add(floor);
        var cam = new GameObject("cam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.6f, 0.66f);
        cam.nearClipPlane = 0.05f;
        made.Add(cam.gameObject);

        int skirt = GarmentStyles.UniformSkirt, knight = GarmentStyles.KnightSkirt;
        // chest, legs, feet, hands (-1: none), the body's bars, pose
        var cases = new (string name, int chest, int legs, int feet, int hands, string bars, Pose pose)[]
        {
            ("a", 0, 0, 0, 0, "", Pose.Stand),
            ("b", 1, 1, 1, 1, "", Pose.Walk),
            ("c", 2, skirt, 0, -1, "", Pose.Stand),
            ("d", 3, 2, 1, -1, "", Pose.Sit),
            ("e", 0, 2, 0, 0, "chest=100 weight=90", Pose.Stand),
            ("f", 1, 0, 0, 0, "chest=100", Pose.Walk),
            ("g", 3, 1, 1, 0, "chest=20 weight=10", Pose.Stand),
            ("h", GearTuning.BossShirtStyle, 1, GarmentStyles.UniformShoes, -1, "", Pose.Walk),
            ("i", GarmentStyles.UniformTop, 0, 0, 1, "", Pose.Stand),
            ("j", 0, knight, 1, 1, "", Pose.Walk),
            ("k", 2, GearTuning.BossTrousersStyle, 0, 0, "", Pose.Armed),
            ("l", GearTuning.BossShirtStyle, 0, 0, 0, "", Pose.Stand),
            ("m", GearTuning.BossShirtStyle, GearTuning.BossTrousersStyle, 0, -1, "", Pose.Walk),
        };
        var problems = new List<string>();
        Time.captureDeltaTime = 1f / 30f;
        foreach (var c in cases)
        {
            var gear = new BossGear();
            foreach (var (slot, style) in new[] { (GearSlot.Chest, c.chest), (GearSlot.Legs, c.legs), (GearSlot.Feet, c.feet), (GearSlot.Hands, c.hands) })
                if (style >= 0) gear.Civil[(int)slot] = GearItem.OfGarment(slot, style, 0);
            var root = new GameObject("boss").transform;
            root.SetPositionAndRotation(Stage + Vector3.up, Quaternion.Euler(0f, 180f, 0f));
            var bars = c.bars.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Select(b => b.Split('=')).ToDictionary(b => b[0], b => int.Parse(b[1]));
            bars["hair_style"] = 3;
            var look = new CharacterLook { Name = "P", Female = woman, Values = bars };
            var f = AdventurerFigure.CreateBoss(root, look, new Color(0.96f, 0.84f, 0.74f), new Color(0.35f, 0.2f, 0.1f), Color.blue, gear);
            if (c.pose == Pose.Armed) f.ShowBossHands(WeaponGenerator.Generate(WeaponFamily.Sword, 1), null);
            if (c.pose == Pose.Sit) f.Sit(true);
            for (int i = 0; i < 40; i++)
            {
                if (c.pose == Pose.Walk) root.position += Vector3.back * 0.044f;
                f.Tick(1f / 30f, null, false);
                yield return null;
            }
            string sex = woman ? "f" : "m";
            foreach (var piece in AdventurerFigure.CivilPieces(gear, woman))
            {
                var worn = f.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.StartsWith(piece)).ToArray();
                if (worn.Length == 0) { problems.Add($"{sex}_{c.name}: {piece} is not worn"); continue; }
                foreach (var m in worn.SelectMany(r => r.sharedMaterials))
                    if (m == null || m.GetTexture("_BaseMap") == null) problems.Add($"{sex}_{c.name}: {piece} has a material without its map");
                if (c.pose != Pose.Stand || !(piece == GarmentStyles.CivilBoots || piece.StartsWith("uniforme_zapatos"))) continue;
                var baked = new Mesh();
                worn[0].BakeMesh(baked, true);
                float low = baked.vertices.Min(v => worn[0].transform.TransformPoint(v).y) - Stage.y;
                Object.Destroy(baked);
                Debug.Log($"[QA] {sex}_{c.name} {piece}: sole {low * 1000f:F0} mm over the floor");
            }
            var at = new Vector3(root.position.x, Stage.y, root.position.z);
            var chest = f.Human.Bone("UpperChest").position;
            var hand = f.Human.Bone("RightHand").position;
            var views = new (Vector3 at, Vector3 from, float fov)[]
            {
                (at + Vector3.up * 0.86f, new Vector3(1.3f, 0.25f, -4f), 26f),
                (chest + Vector3.down * 0.1f, new Vector3(0.6f, 0.12f, -1.5f), 28f),
                (at + Vector3.up * 0.86f, new Vector3(-1.6f, 0.3f, 3.9f), 26f),
                c.pose == Pose.Armed || c.name == "a" ? (hand, new Vector3(-0.45f, 0.15f, -0.6f), 22f) : (at + Vector3.up * 0.32f, new Vector3(0.9f, 0.25f, -1.6f), 28f),
            };
            const int size = 460;
            var rt = new RenderTexture(size, size, 24) { antiAliasing = 4 };
            var sheet = new Texture2D(size * views.Length, size, TextureFormat.RGB24, false);
            cam.aspect = 1f;
            cam.targetTexture = rt;
            for (int i = 0; i < views.Length; i++)
            {
                cam.transform.position = views[i].at + views[i].from;
                cam.transform.LookAt(views[i].at);
                cam.fieldOfView = views[i].fov;
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, size, size), i * size, 0);
            }
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes($"{dir}/{sex}_{c.name}.jpg", sheet.EncodeToJPG(90));
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(sheet);
            Object.Destroy(root.gameObject);
            yield return null;
        }
        Time.captureDeltaTime = 0f;
        foreach (var o in made) Object.Destroy(o);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }
}

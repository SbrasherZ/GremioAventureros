using System.Collections.Generic;
using UnityEngine;
using static ProceduralMesh;

// The guild hall, generated from the guild's seed: stone base and timber-framed plaster walls with open windows, a plank floor,
// a pitched roof on trusses, the doorway in the south wall, the summoning circle, the reception counter, the display stand
// and some default furniture. The positions the rules, the NPCs and the territory rely on are fixed here and never move.
public static class GuildHall
{
    public const float Inner = 9.75f; // half size of the floor inside the walls (0.5 m thick, centred on ±10)
    public static readonly Vector3 Circle = new Vector3(0, 0, -4), Display = new Vector3(-6, 0, 6), Counter = new Vector3(0, 0.6f, 7);
    const float WallTop = 4f, RidgeY = 8.1f, Slope = (RidgeY - WallTop) / 10f, DoorHalf = 1.5f, Thick = 0.5f;
    const float Base = 1.2f, Plate = 3.8f, Win = 0.65f, Sill = 2.0f, Head = 3.2f;

    // Floor that must stay free for people: the way from the door past the summoning circle to the counter, the queue in front
    // of it, the receptionist's place behind it and the space round the display stand (x, z rectangles).
    public static readonly Rect[] KeepClear =
    {
        Rect.MinMaxRect(-1.6f, -Inner, 1.6f, 6.6f),
        Rect.MinMaxRect(-2.2f, -6.2f, 2.2f, -1.8f),
        Rect.MinMaxRect(-3.2f, 4.4f, 3.2f, 6.6f),
        Rect.MinMaxRect(-1.6f, 7.4f, 1.6f, Inner),
        Rect.MinMaxRect(-7.6f, 3.4f, -4.4f, 7.6f),
    };

    public static bool Inside(Rect r) => r.xMin >= -Inner && r.yMin >= -Inner && r.xMax <= Inner && r.yMax <= Inner;

    // The placement rule: inside the walls, off the paths that must stay free, and on nobody else's floor.
    public static bool Fits(Rect footprint, IEnumerable<Rect> taken)
    {
        if (!Inside(footprint)) return false;
        foreach (var r in KeepClear) if (r.Overlaps(footprint)) return false;
        foreach (var r in taken) if (r.Overlaps(footprint)) return false;
        return true;
    }

    static int Hash(int seed, int i) => unchecked(seed * 486187739 + (i + 1) * 16777619) & int.MaxValue;

    // Builds the whole hall under one root; taken receives the floor its own furniture covers.
    public static GameObject Build(int seed, List<Rect> taken)
    {
        var style = FurnitureStyle.FromSeed(seed);
        var root = new GameObject("Salon");
        var k = new FurnitureKit(seed, style);
        k.Box(style.Planks, new Vector3(0, -0.05f, 0), new Vector3(20, 0.1f, 20));
        k.Box(style.Stone, new Vector3(0, -0.02f, -10.05f), new Vector3(2 * DoorHalf, 0.06f, 0.7f)); // threshold
        Wall(k, new Vector3(0, 0, 10), 0, 20.5f, new[] { -7f, 7f }, false);
        Wall(k, new Vector3(0, 0, -10), 180, 20.5f, new[] { -6f, 6f }, true);
        Wall(k, new Vector3(10, 0, 0), 90, 19.5f, new[] { 6f, 1f, -4f }, false);   // world z -6, -1, 4
        Wall(k, new Vector3(-10, 0, 0), -90, 19.5f, new[] { -8f, 0.5f, 6.5f }, false);
        Gable(k, new Vector3(0, 0, 10), 0, false);
        Gable(k, new Vector3(0, 0, -10), 180, true);
        Trusses(k);
        SummoningCircle(k);
        k.Box(style.Stone, new Vector3(-10.62f, 3.7f, -4), new Vector3(0.8f, 7.4f, 1.3f)); // the hearth's chimney stack, outside
        k.Box(style.Stone, new Vector3(-10.62f, 7.45f, -4), new Vector3(0.95f, 0.12f, 1.45f));
        Attach(k.Build("Edificio"), root);
        var roof = new FurnitureKit(seed, style);
        Roof(roof);
        Attach(roof.Build("Tejado"), root);
        Colliders(root);

        int n = 0;
        void Put(FurnitureType type, float x, float z, float yaw, bool mounted = false)
        {
            var piece = Furniture.Create(type, Hash(seed, n++), style, mounted);
            bool floor = Furniture.TakesFloor(type) && !mounted;
            if (floor) Furniture.AddCollider(piece);
            piece.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0));
            piece.transform.SetParent(root.transform, true);
            if (floor) taken.Add(Furniture.Footprint(piece));
        }
        Put(FurnitureType.Counter, Counter.x, Counter.z, 0);
        Put(FurnitureType.Pedestal, Display.x, Display.z, 0);
        Put(FurnitureType.Bookcase, -2.4f, Inner, 0);
        Put(FurnitureType.Bookcase, 2.4f, Inner, 0);
        Put(FurnitureType.Banner, 0, Inner, 0, true);
        Put(FurnitureType.Hearth, -Inner, -4, -90);
        Put(FurnitureType.Banner, -Inner, -1.5f, -90, true);
        Put(FurnitureType.Banner, Inner, -3.5f, 90, true);
        Put(FurnitureType.WeaponRack, -Inner + 0.3f, 3.5f, -90);
        Put(FurnitureType.Chandelier, -4.5f, 2.5f, 0);
        Put(FurnitureType.Chandelier, 4.5f, 2.5f, 0);
        Put(FurnitureType.Torch, -2.6f, -Inner, 180, true);
        Put(FurnitureType.Torch, 2.6f, -Inner, 180, true);
        Put(FurnitureType.Torch, Inner, 1.5f, 90, true);
        Put(FurnitureType.Torch, -Inner, -6.3f, -90, true);
        Put(FurnitureType.Torch, -2.4f, -10.27f, 0, true); // outside, flanking the door
        Put(FurnitureType.Torch, 2.4f, -10.27f, 0, true);
        Put(FurnitureType.Rug, 0, 5.1f, 0);
        Put(FurnitureType.Rug, 0, -8.0f, 90);
        Put(FurnitureType.Crate, 7.8f, -8.6f, 0);
        Put(FurnitureType.Barrel, 8.9f, -6.7f, 0);
        Put(FurnitureType.Barrel, -8.8f, -8.8f, 0);
        return root;
    }

    static void Attach(GameObject child, GameObject root) => child.transform.SetParent(root.transform, false);

    // The same boxes the gray-box hall had: floor and four walls, the south one split by the 3 m door.
    static void Colliders(GameObject root)
    {
        var go = new GameObject("Colisiones");
        go.transform.SetParent(root.transform, false);
        void Box(Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }
        Box(new Vector3(0, -0.5f, 0), new Vector3(20, 1, 20));
        Box(new Vector3(0, 2, 10), new Vector3(20, 4, Thick));
        Box(new Vector3(-5.75f, 2, -10), new Vector3(8.5f, 4, Thick));
        Box(new Vector3(5.75f, 2, -10), new Vector3(8.5f, 4, Thick));
        Box(new Vector3(10, 2, 0), new Vector3(Thick, 4, 20));
        Box(new Vector3(-10, 2, 0), new Vector3(Thick, 4, 20));
    }

    // One wall along local x with the room towards -z: a stone base, a sill beam, plaster panels framed by posts and braces,
    // open windows with a cross of mullions and painted shutters folded against the outside, and the doorway if asked.
    static void Wall(FurnitureKit k, Vector3 center, float yaw, float length, float[] windows, bool door)
    {
        var s = k.S;
        k.Push(center, yaw);
        var openings = new List<(float a, float b, bool door)>();
        if (door) openings.Add((-DoorHalf - 0.25f, DoorHalf + 0.25f, true));
        foreach (float w in windows) openings.Add((w - Win, w + Win, false));
        openings.Sort((p, q) => p.a.CompareTo(q.a));
        var solid = new List<(float a, float b)>();
        float x = -length / 2;
        foreach (var o in openings) { solid.Add((x, o.a)); x = o.b; }
        solid.Add((x, length / 2));

        var runs = door ? new[] { (-length / 2, -DoorHalf - 0.25f), (DoorHalf + 0.25f, length / 2) } : new[] { (-length / 2, length / 2) };
        foreach (var (a, b) in runs)
        {
            k.Box(s.Stone, new Vector3((a + b) / 2, Base / 2, 0), new Vector3(b - a, Base, Thick + 0.06f));
            k.Box(s.DarkWood, new Vector3((a + b) / 2, Base + 0.1f, 0), new Vector3(b - a, 0.2f, Thick + 0.04f));
        }
        k.Box(s.DarkWood, new Vector3(0, Plate + 0.1f, 0), new Vector3(length, 0.2f, Thick + 0.04f));
        float low = Base + 0.2f, panel = Thick - 0.06f;
        foreach (var (a, b) in solid)
        {
            k.Box(s.Plaster, new Vector3((a + b) / 2, (low + Plate) / 2, 0), new Vector3(b - a, Plate - low, panel));
            int bays = Mathf.Max(1, Mathf.CeilToInt((b - a) / 2.6f));
            for (int i = 0; i <= bays; i++)
            {
                float px = Mathf.Clamp(a + (b - a) * i / bays, a + 0.1f, b - 0.1f);
                k.Box(s.DarkWood, new Vector3(px, (low + Plate) / 2, 0), new Vector3(0.2f, Plate - low, Thick + 0.04f));
                if (i == bays || (b - a) / bays < 1.2f || !k.Chance(0.5f)) continue;
                float nx = Mathf.Clamp(a + (b - a) * (i + 1) / bays, a + 0.1f, b - 0.1f);
                bool up = k.Chance(0.5f);
                k.Beam(s.DarkWood, new Vector3(px + 0.1f, up ? low : Plate, 0), new Vector3(nx - 0.1f, up ? Plate : low, 0), Thick + 0.02f, 0.14f);
            }
        }
        foreach (var o in openings)
        {
            float c = (o.a + o.b) / 2, w = o.b - o.a;
            if (o.door)
            {
                k.Box(s.Plaster, new Vector3(0, (3.3f + Plate) / 2, 0), new Vector3(w, Plate - 3.3f, panel));
                Doorway(k);
                continue;
            }
            k.Box(s.Plaster, new Vector3(c, (low + Sill) / 2, 0), new Vector3(w, Sill - low, panel));
            k.Box(s.Plaster, new Vector3(c, (Head + Plate) / 2, 0), new Vector3(w, Plate - Head, panel));
            k.Box(s.DarkWood, new Vector3(c, Sill - 0.04f, -0.04f), new Vector3(w + 0.2f, 0.08f, Thick + 0.14f));
            k.Box(s.DarkWood, new Vector3(c, Head + 0.07f, 0), new Vector3(w + 0.1f, 0.14f, Thick + 0.04f));
            k.Box(s.DarkWood, new Vector3(c, (Sill + Head) / 2, 0), new Vector3(0.07f, Head - Sill, 0.1f));
            k.Box(s.DarkWood, new Vector3(c, (Sill + Head) / 2 + 0.1f, 0), new Vector3(w, 0.07f, 0.1f));
            foreach (float side in new[] { -1f, 1f })
                k.Box(s.Painted, new Vector3(c + side * (Win + 0.36f), (Sill + Head) / 2, Thick / 2 + 0.05f), new Vector3(0.6f, Head - Sill - 0.05f, 0.04f));
        }
        k.Pop();
    }

    // Jambs and lintel round the 3 m gap, and the two leaves folded open against the outside (+z in the wall's frame).
    static void Doorway(FurnitureKit k)
    {
        var s = k.S;
        foreach (float side in new[] { -1f, 1f }) k.Box(s.DarkWood, new Vector3(side * (DoorHalf + 0.125f), 1.5f, 0), new Vector3(0.25f, 3.0f, Thick + 0.1f));
        k.Box(s.DarkWood, new Vector3(0, 3.15f, 0), new Vector3(2 * DoorHalf + 0.5f, 0.3f, Thick + 0.1f));
        foreach (float side in new[] { -1f, 1f })
        {
            k.Push(new Vector3(side * (DoorHalf + 0.25f), 0, 0.35f), 0);
            for (int i = 0; i < 6; i++) k.Box(s.Wood, new Vector3(side * (0.125f + i * 0.25f), 1.42f, 0), new Vector3(0.245f, 2.84f, 0.06f));
            foreach (float y in new[] { 0.5f, 1.45f, 2.4f }) k.Box(s.Metal, new Vector3(side * 0.75f, y, 0.035f), new Vector3(1.4f, 0.07f, 0.012f));
            k.Shape(s.Metal, k.Temp(Ring(0.07f, 0.008f)), new Vector3(side * 1.25f, 1.2f, 0.05f));
            k.Pop();
        }
    }

    // The triangle of wall under the roof at the north and south ends: plaster, a king post, studs, a collar, two small
    // windows, and on the front (south) the guild's shield over the door.
    static void Gable(FurnitureKit k, Vector3 center, float yaw, bool front)
    {
        var s = k.S;
        k.Push(center, yaw);
        k.Shape(s.Plaster, k.Temp(Extrude(new[] { new Vector2(-10.25f, WallTop), new Vector2(10.25f, WallTop), new Vector2(0, RidgeY) }, (Thick - 0.06f) / 2)), Vector3.zero);
        k.Box(s.DarkWood, new Vector3(0, (WallTop + RidgeY) / 2, 0), new Vector3(0.22f, RidgeY - WallTop, Thick + 0.04f));
        foreach (float x in new[] { -6.8f, -3.4f, 3.4f, 6.8f })
        {
            float top = RidgeY - 0.4f * Mathf.Abs(x) - 0.05f;
            k.Box(s.DarkWood, new Vector3(x, (WallTop + top) / 2, 0), new Vector3(0.18f, top - WallTop, Thick + 0.04f));
        }
        float collar = 6.0f, half = (RidgeY - collar) / 0.4f;
        k.Box(s.DarkWood, new Vector3(0, collar, 0), new Vector3(2 * half - 0.2f, 0.18f, Thick + 0.04f));
        var pane = Furniture.Plain(new Color(0.07f, 0.08f, 0.1f), 0, 0.9f);
        foreach (float x in new[] { -2.1f, 2.1f })
        {
            k.Box(pane, new Vector3(x, 5.0f, 0), new Vector3(0.7f, 0.8f, Thick));
            k.Box(s.DarkWood, new Vector3(x, 5.43f, 0), new Vector3(0.86f, 0.08f, Thick + 0.04f));
            k.Box(s.DarkWood, new Vector3(x, 4.57f, 0), new Vector3(0.86f, 0.08f, Thick + 0.04f));
            foreach (float e in new[] { -0.39f, 0.39f }) k.Box(s.DarkWood, new Vector3(x + e, 5.0f, 0), new Vector3(0.08f, 0.8f, Thick + 0.04f));
            k.Box(s.DarkWood, new Vector3(x, 5.0f, 0), new Vector3(0.05f, 0.8f, Thick + 0.02f));
        }
        if (front)
        {
            k.Push(new Vector3(0, 5.15f, Thick / 2 + 0.03f), 180); // the shield faces -z in its own frame: turn it to face out
            Furniture.HallEmblem(k, 1.1f);
            k.Pop();
        }
        k.Pop();
    }

    // Tie beams across the hall every 2.5 m with a king post and two struts each; chandeliers hang from them.
    static void Trusses(FurnitureKit k)
    {
        var s = k.S;
        for (float z = -7.5f; z <= 7.51f; z += 2.5f)
        {
            k.Box(s.DarkWood, new Vector3(0, WallTop, z), new Vector3(2 * Inner, 0.3f, 0.26f));
            k.Box(s.DarkWood, new Vector3(0, (WallTop + 0.15f + RidgeY - 0.3f) / 2, z), new Vector3(0.22f, RidgeY - 0.45f - WallTop, 0.22f));
            foreach (float side in new[] { -1f, 1f })
                k.Beam(s.DarkWood, new Vector3(side * 0.12f, WallTop + 0.4f, z), new Vector3(side * 4.3f, RidgeY - Slope * 4.3f - 0.2f, z), 0.16f, 0.16f);
        }
    }

    // Two slopes of shingles with an overhang, rafters every metre, purlins and the ridge beam. Hidden as one object
    // (Tejado) for the cut-away view from above.
    static void Roof(FurnitureKit k)
    {
        var s = k.S;
        const float Run = 10.7f, Depth = 21.4f;
        float len = Run * Mathf.Sqrt(1 + Slope * Slope), angle = Mathf.Atan(Slope) * Mathf.Rad2Deg;
        foreach (float side in new[] { -1f, 1f })
        {
            var normal = new Vector3(side * Slope, 1, 0).normalized;
            var mid = new Vector3(side * Run / 2, RidgeY - Slope * Run / 2, 0);
            var tilt = new Vector3(0, 0, -side * angle);
            k.Box(s.Roof, mid + normal * 0.07f, new Vector3(len, 0.14f, Depth), tilt);
            k.Box(s.Planks, mid - normal * 0.005f, new Vector3(len, 0.01f, Depth - 0.02f), tilt); // boards seen from inside
            for (float z = -10f; z <= 10.01f; z += 1f)
                k.Box(s.DarkWood, mid - normal * 0.09f + new Vector3(0, 0, z), new Vector3(len - 0.2f, 0.18f, 0.1f), tilt);
            foreach (float x in new[] { 3.5f, 7f })
                k.Box(s.DarkWood, new Vector3(side * x, RidgeY - Slope * x - 0.3f, 0), new Vector3(0.18f, 0.2f, 20.4f));
            k.Box(s.DarkWood, mid + normal * 0.07f + new Vector3(0, 0, -Depth / 2), new Vector3(len, 0.24f, 0.06f), tilt); // barge boards
            k.Box(s.DarkWood, mid + normal * 0.07f + new Vector3(0, 0, Depth / 2), new Vector3(len, 0.24f, 0.06f), tilt);
        }
        k.Box(s.DarkWood, new Vector3(0, RidgeY - 0.2f, 0), new Vector3(0.25f, 0.3f, 20.4f));
        k.Box(s.Roof, new Vector3(0, RidgeY + 0.17f, 0), new Vector3(0.45f, 0.12f, Depth + 0.1f));
    }

    // A low stone dais with glowing rings, a six-pointed star and runes, four pylons with floating crystals and a cyan light.
    static void SummoningCircle(FurnitureKit k)
    {
        var s = k.S;
        var c = Circle;
        var glow = Furniture.Glow(new Color(0.35f, 0.85f, 1f), 2.2f);
        var faint = Furniture.Glow(new Color(0.3f, 0.7f, 1f), 1.2f);
        k.Shape(s.Stone, k.Temp(Lathe(new[] { new Vector2(2.05f, 0), new Vector2(2.05f, 0.04f), new Vector2(1.95f, 0.08f) }, 40)), c);
        k.Shape(Furniture.Plain(new Color(0.12f, 0.15f, 0.22f), 0, 0.6f), k.Temp(Lathe(new[] { new Vector2(1.7f, 0.07f), new Vector2(1.7f, 0.082f) }, 40)), c);
        k.Shape(glow, k.Temp(Ring(1.62f, 0.03f, 48)), c + Vector3.up * 0.085f, new Vector3(90, 0, 0));
        k.Shape(glow, k.Temp(Ring(1.3f, 0.02f, 40)), c + Vector3.up * 0.085f, new Vector3(90, 0, 0));
        for (int t = 0; t < 2; t++)
            for (int i = 0; i < 3; i++)
            {
                float a1 = (90 + 120 * i + 60 * t) * Mathf.Deg2Rad, a2 = a1 + 120 * Mathf.Deg2Rad;
                k.Beam(glow, c + new Vector3(Mathf.Cos(a1) * 1.3f, 0.086f, Mathf.Sin(a1) * 1.3f), c + new Vector3(Mathf.Cos(a2) * 1.3f, 0.086f, Mathf.Sin(a2) * 1.3f), 0.035f, 0.006f);
            }
        for (int i = 0; i < 18; i++)
        {
            float a = i * 20 * Mathf.Deg2Rad;
            k.Box(faint, c + new Vector3(Mathf.Cos(a) * 1.46f, 0.086f, Mathf.Sin(a) * 1.46f), new Vector3(0.08f, 0.006f, 0.025f), new Vector3(0, -i * 20 + k.Range(-40f, 40f), 0));
        }
        k.Shape(glow, k.Temp(Lathe(new[] { new Vector2(0.18f, 0.08f), new Vector2(0.18f, 0.088f) }, 20)), c);
        for (int i = 0; i < 4; i++)
        {
            float a = (45 + 90 * i) * Mathf.Deg2Rad;
            var p = c + new Vector3(Mathf.Cos(a) * 2.45f, 0, Mathf.Sin(a) * 2.45f);
            k.Shape(s.Stone, k.Temp(Lathe(new[] { new Vector2(0.17f, 0), new Vector2(0.14f, 0.1f), new Vector2(0.1f, 0.55f), new Vector2(0.15f, 0.62f), new Vector2(0.12f, 0.66f) }, 8, true)), p);
            k.Shape(glow, k.Temp(Lathe(new[] { new Vector2(0, 0), new Vector2(0.07f, 0.12f), new Vector2(0, 0.3f) }, 6, true)), p + Vector3.up * 0.78f, new Vector3(0, 15 * i, 0));
        }
        k.Light(c + Vector3.up * 1.2f, new Color(0.4f, 0.8f, 1f), 7f, 2f);
    }
}

using System.Collections.Generic;
using UnityEngine;
using static ProceduralMesh;

// Office pieces the Boss buys in build mode (author, 2026-12-07: «Sí, esa lista»). Origin on the floor, front towards -z.
// Wall pieces (OnWall) have their back at z = 0 and hang at WallPieceHeight; build mode snaps them to the nearest wall.
public static partial class Furniture
{
    const float WallPieceHeight = 1.85f; // m, centre of a portrait or trophy on the wall: just above eye height

    static readonly Color Bone = new Color(0.84f, 0.78f, 0.64f), HornColor = new Color(0.32f, 0.25f, 0.18f), Gold = new Color(0.88f, 0.68f, 0.30f);
    static readonly Color Sand = new Color(0.90f, 0.74f, 0.46f), Skin = new Color(0.90f, 0.72f, 0.58f);
    static readonly Color[] HairColors = { new Color(0.12f, 0.09f, 0.07f), new Color(0.45f, 0.28f, 0.14f), new Color(0.75f, 0.62f, 0.38f), new Color(0.55f, 0.55f, 0.58f), new Color(0.50f, 0.14f, 0.08f) };

    static Finish BoneFinish => Tinted(Bone, Plaster, 0.3f, 0.25f);
    static Finish HornFinish => Tinted(HornColor, Plaster, 0.3f, 0.4f);
    static Finish Gilt => WeaponModel.ArmourMetal(Gold);
    static Finish GoldCoin => Plain(Gold, 0.9f, 0.65f); // small and shiny

    public static bool OnWall(FurnitureType t) => t == FurnitureType.BeastSkull || t == FurnitureType.BossPortrait;

    static Vector2[] Oval(float rx, float ry, int n)
    {
        var p = new Vector2[n];
        for (int i = 0; i < n; i++) p[i] = new Vector2(rx * Mathf.Cos(2 * Mathf.PI * i / n), ry * Mathf.Sin(2 * Mathf.PI * i / n));
        return p;
    }

    // ---------- Archivador de contratos: a filing cabinet of labelled drawers, rolled contracts on top ----------
    static void ContractCabinet(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(0.85f, 1.0f), d = k.Range(0.48f, 0.55f), h = k.Range(1.2f, 1.35f);
        int cols = 2, rows = k.Int(3, 4);
        k.Box(s.DarkWood, new Vector3(0, 0.05f, 0), new Vector3(w + 0.04f, 0.1f, d + 0.04f));
        k.Box(s.Wood, new Vector3(0, (0.1f + h) / 2, 0.01f), new Vector3(w, h - 0.1f, d - 0.02f));
        k.Box(s.DarkWood, new Vector3(0, h + 0.02f, 0), new Vector3(w + 0.06f, 0.04f, d + 0.06f));
        k.Box(s.DarkWood, new Vector3(0, h - 0.015f, -0.005f), new Vector3(w + 0.03f, 0.03f, d + 0.02f));
        float front = -d / 2 + 0.02f, x0 = -w / 2 + 0.04f, y0 = 0.13f, cw = (w - 0.08f) / cols, rh = (h - 0.17f - y0 + 0.1f) / rows;
        k.Box(s.DarkWood, new Vector3(0, y0 + rows * rh / 2, front - 0.008f), new Vector3(0.025f, rows * rh, 0.016f)); // middle stile
        var ring = k.Temp(Ring(0.022f, 0.0045f, 14));
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
            {
                var at = new Vector3(x0 + (c + 0.5f) * cw, y0 + (r + 0.5f) * rh, front - 0.01f);
                k.Box(s.DarkWood, at, new Vector3(cw - 0.035f, rh - 0.03f, 0.02f));
                var label = at + new Vector3(0, rh * 0.2f, -0.012f);
                k.Box(s.Metal, label, new Vector3(0.12f, 0.055f, 0.004f));
                k.Box(PaperOf(k.Int(0, 3)), label + new Vector3(0, 0, -0.003f), new Vector3(0.1f, 0.04f, 0.003f));
                k.Box(s.Ink, label + new Vector3(0, 0, -0.005f), new Vector3(k.Range(0.04f, 0.075f), 0.007f, 0.001f));
                var pull = at + new Vector3(0, -rh * 0.15f, -0.016f);
                k.Shape(s.Metal, ring, pull);
                k.Ball(s.Metal, pull + Up * 0.022f, new Vector3(0.016f, 0.016f, 0.012f));
            }
        if (s.Studded)
            foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { 0.16f, h - 0.06f })
                    k.Box(s.Metal, new Vector3(x * (w / 2 + 0.002f), y, -d / 2 + 0.05f), new Vector3(0.008f, 0.08f, 0.1f));

        // On top: rolled contracts tied with red ribbon, and a pile of sheets under a seal.
        int scrolls = k.Int(2, 4);
        float top = h + 0.04f;
        var ribbon = k.Temp(Ring(0.027f, 0.004f, 12));
        for (int i = 0; i < scrolls; i++)
        {
            float len = k.Range(0.26f, 0.34f), x = -w / 2 + 0.2f + k.Range(-0.03f, 0.03f), z = -d / 2 + 0.1f + i * 0.058f;
            var c = new Vector3(x, top + 0.025f, z);
            k.Rod(PaperOf(k.Int(0, 3)), c - Vector3.right * len / 2, c + Vector3.right * len / 2, 0.025f);
            k.Shape(Plain(Wax, 0, 0.4f), ribbon, c, new Vector3(0, 90, 0));
        }
        var pile = new Vector3(w / 4, top, 0);
        int sheets = k.Int(6, 12);
        for (int i = 0; i < sheets; i++)
            k.Box(PaperOf(k.Int(0, 3)), pile + Up * (0.002f + i * 0.004f), new Vector3(0.21f, 0.0035f, 0.29f), new Vector3(0, k.Range(-6f, 6f), 0));
        k.Shape(Plain(Wax, 0, 0.6f), k.Temp(Lathe(new[] { V(0.024f, 0), V(0.024f, 0.004f), V(0.016f, 0.007f) }, 12)), pile + Up * (sheets * 0.004f + 0.002f) + new Vector3(0.04f, 0, -0.08f));
    }

    // ---------- Mesa de mapas con figuras: a war table with the realm's map, army pawns and flags ----------
    static void MapTable(FurnitureKit k)
    {
        var s = k.S;
        float l = k.Range(1.5f, 1.8f), w = k.Range(0.95f, 1.1f), h = k.Range(0.86f, 0.92f), t = 0.08f * s.Heft;
        var leg = LegMesh(k, h - 0.06f, t);
        float lx = l / 2 - 0.1f, lz = w / 2 - 0.1f;
        foreach (float x in new[] { -lx, lx })
            foreach (float z in new[] { -lz, lz })
                k.Shape(s.DarkWood, leg, new Vector3(x, 0, z), new Vector3(0, 45, 0));
        k.Box(s.DarkWood, new Vector3(0, h - 0.11f, -lz), new Vector3(2 * lx, 0.1f, 0.03f));
        k.Box(s.DarkWood, new Vector3(0, h - 0.11f, lz), new Vector3(2 * lx, 0.1f, 0.03f));
        k.Box(s.DarkWood, new Vector3(-lx, h - 0.11f, 0), new Vector3(0.03f, 0.1f, 2 * lz));
        k.Box(s.DarkWood, new Vector3(lx, h - 0.11f, 0), new Vector3(0.03f, 0.1f, 2 * lz));
        k.Box(s.Wood, new Vector3(0, 0.2f, 0), new Vector3(2 * lx - 0.02f, 0.025f, 2 * lz - 0.02f)); // shelf for rolled maps
        k.Box(s.Wood, new Vector3(0, h - 0.03f, 0), new Vector3(l, 0.06f, w));
        // A raised rim keeps the pieces on the table.
        float rim = 0.04f;
        k.Box(s.DarkWood, new Vector3(0, h + 0.015f, -w / 2 + rim / 2), new Vector3(l, 0.03f, rim));
        k.Box(s.DarkWood, new Vector3(0, h + 0.015f, w / 2 - rim / 2), new Vector3(l, 0.03f, rim));
        k.Box(s.DarkWood, new Vector3(-l / 2 + rim / 2, h + 0.015f, 0), new Vector3(rim, 0.03f, w - 2 * rim));
        k.Box(s.DarkWood, new Vector3(l / 2 - rim / 2, h + 0.015f, 0), new Vector3(rim, 0.03f, w - 2 * rim));
        if (s.Studded)
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    k.Box(s.Metal, new Vector3(x * (l / 2 - 0.02f), h + 0.032f, z * (w / 2 - 0.02f)), new Vector3(0.06f, 0.006f, 0.06f));

        // The map: coasts and roads in ink, mountains, forests, towns.
        float ml = l - 2 * rim - 0.02f, mw = w - 2 * rim - 0.02f, my = h + 0.0015f;
        k.Box(Tinted(new Color(0.62f, 0.72f, 0.74f), Plaster, 0.5f, 0.05f), new Vector3(0, my, 0), new Vector3(ml, 0.003f, mw)); // the sea
        k.Push(new Vector3(0, my + 0.0016f, 0), 0);
        // The realm: one land mass with a ragged coast outlined in ink, and a river.
        int coast = 20;
        var land = new Vector2[coast];
        for (int i = 0; i < coast; i++)
        {
            float a = 2 * Mathf.PI * i / coast, r = k.Range(0.72f, 1.08f);
            land[i] = new Vector2(Mathf.Cos(a) * ml * 0.4f * r, Mathf.Sin(a) * mw * 0.4f * r);
        }
        k.Shape(PaperOf(1), k.Temp(Extrude(land, 0.0008f)), Vector3.zero, new Vector3(90, 0, 0));
        for (int i = 0; i < coast; i++)
        {
            Vector2 p0 = land[i], p1 = land[(i + 1) % coast];
            k.Beam(s.Ink, new Vector3(p0.x, 0.001f, p0.y), new Vector3(p1.x, 0.001f, p1.y), 0.005f, 0.001f);
        }
        var river = Plain(new Color(0.3f, 0.45f, 0.6f), 0, 0.3f);
        Vector2 from = Vector2.zero, mouth = land[k.Int(0, coast - 1)];
        for (int i = 0; i < 4; i++)
        {
            var to = Vector2.Lerp(Vector2.zero, mouth, (i + 1) / 4f) + (i < 3 ? new Vector2(k.Range(-0.04f, 0.04f), k.Range(-0.04f, 0.04f)) : Vector2.zero);
            k.Beam(river, new Vector3(from.x, 0.0012f, from.y), new Vector3(to.x, 0.0012f, to.y), 0.008f, 0.001f);
            from = to;
        }
        ml *= 0.55f; mw *= 0.55f; // what stands on the map stays on the land
        var mountain = k.Temp(Lathe(new[] { V(0.04f, 0), V(0, 0.05f) }, 5));
        var tree = k.Temp(Lathe(new[] { V(0.018f, 0), V(0, 0.045f) }, 6));
        var forest = Tinted(new Color(0.2f, 0.32f, 0.16f), Plaster, 0.3f, 0.1f);
        int mountains = k.Int(5, 8), forests = k.Int(2, 3);
        for (int i = 0; i < mountains; i++)
            k.Shape(s.Stone, mountain, new Vector3(k.Range(-ml / 2 + 0.06f, ml / 2 - 0.06f), 0, k.Range(-mw / 2 + 0.06f, mw / 2 - 0.06f)), new Vector3(0, k.Range(0, 72f), 0), k.Range(0.8f, 1.3f));
        for (int g = 0; g < forests; g++)
        {
            var c = new Vector3(k.Range(-ml / 2 + 0.1f, ml / 2 - 0.1f), 0, k.Range(-mw / 2 + 0.1f, mw / 2 - 0.1f));
            for (int i = 0; i < 6; i++) k.Shape(forest, tree, c + new Vector3(k.Range(-0.06f, 0.06f), 0, k.Range(-0.06f, 0.06f)));
        }
        var town = k.Temp(Lathe(new[] { V(0.012f, 0), V(0.012f, 0.002f) }, 8));
        for (int i = 0; i < 5; i++) k.Shape(Plain(Wax, 0, 0.4f), town, new Vector3(k.Range(-ml / 2 + 0.05f, ml / 2 - 0.05f), 0, k.Range(-mw / 2 + 0.05f, mw / 2 - 0.05f)));
        k.Pop();

        // Army pawns of two sides, command flags and the general's dividers.
        var pawn = k.Temp(Lathe(new[] { V(0.02f, 0), V(0.02f, 0.008f), V(0.011f, 0.016f), V(0.008f, 0.045f), V(0.014f, 0.05f), V(0.006f, 0.055f) }, 10));
        for (int side = 0; side < 2; side++)
        {
            var f = side == 0 ? Gilt : WeaponModel.ArmourMetal(new Color(0.35f, 0.36f, 0.4f)); // the guild's gold against grey iron
            float bx = (side == 0 ? -1 : 1) * k.Range(0.15f, 0.4f), bz = k.Range(-0.2f, 0.2f);
            int n = k.Int(4, 7);
            for (int i = 0; i < n; i++)
            {
                var at = new Vector3(bx + k.Range(-0.12f, 0.12f), my + 0.0015f, bz + k.Range(-0.12f, 0.12f));
                k.Shape(f, pawn, at);
                k.Ball(f, at + Up * 0.068f, Vector3.one * 0.026f);
            }
            var pole = new Vector3(bx, my, bz + 0.17f);
            k.Rod(s.Metal, pole, pole + Up * 0.14f, 0.003f);
            k.Box(side == 0 ? s.Cloth : s.Cloth2, pole + new Vector3(0.03f, 0.115f, 0), new Vector3(0.055f, 0.04f, 0.002f));
        }
        var hinge = new Vector3(k.Range(-0.3f, 0.3f), my + 0.006f, -mw / 2 + 0.12f);
        k.Ball(Gilt, hinge, Vector3.one * 0.016f);
        k.Beam(s.Metal, hinge, hinge + new Vector3(0.16f, -0.004f, 0.06f), 0.006f, 0.004f);
        k.Beam(s.Metal, hinge, hinge + new Vector3(0.15f, -0.004f, -0.05f), 0.006f, 0.004f);

        // Rolled maps on the shelf below.
        int rolls = k.Int(3, 5);
        for (int i = 0; i < rolls; i++)
        {
            float len = k.Range(0.5f, 0.75f), z = -lz + 0.1f + i * 0.07f;
            var c = new Vector3(k.Range(-0.2f, 0.2f), 0.2125f + 0.03f, z);
            k.Rod(PaperOf(k.Int(0, 3)), c - Vector3.right * len / 2, c + Vector3.right * len / 2, 0.03f);
        }
    }

    // ---------- Orbe del reino en pedestal: a glass orb with a glowing heart, in gilt meridian rings on a stone column ----------
    static void RealmOrb(FurnitureKit k)
    {
        var s = k.S;
        var color = CrystalColors[k.Int(0, CrystalColors.Length - 1)];
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(0.4f, 0), V(0.4f, 0.08f), V(0.33f, 0.1f), V(0.33f, 0.16f), V(0.25f, 0.2f) }, 8, true)), Vector3.zero, new Vector3(0, 22.5f, 0));
        float colTop = k.Range(0.85f, 0.95f);
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(0.25f, 0.2f), V(0.13f, 0.26f), V(0.11f, 0.32f), V(0.11f, colTop - 0.12f), V(0.14f, colTop - 0.08f), V(0.22f, colTop) }, 8, true)),
            Vector3.zero, new Vector3(0, 22.5f, 0));
        var runes = Glow(color, 1.1f);
        for (int i = 0; i < 8; i++) // a rune on every face of the column
        {
            float a = (i + 0.5f) * 45f * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Cos(a) * 0.103f, k.Range(0.45f, 0.6f), Mathf.Sin(a) * 0.103f);
            k.Box(runes, at, new Vector3(0.012f, k.Range(0.06f, 0.1f), 0.03f), new Vector3(0, -a * Mathf.Rad2Deg, k.Range(-15f, 15f)));
        }
        // A gilt cup with claws holds the orb.
        k.Shape(Gilt, k.Temp(Lathe(new[] { V(0.16f, colTop), V(0.16f, colTop + 0.02f), V(0.1f, colTop + 0.05f), V(0.12f, colTop + 0.09f) }, 16)), Vector3.zero);
        float orbR = k.Range(0.17f, 0.2f), oy = colTop + 0.07f + orbR;
        var center = Up * oy;
        int claws = k.Int(3, 4);
        for (int i = 0; i < claws; i++)
        {
            float a = 2 * Mathf.PI * i / claws;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var path = new List<Vector3>();
            for (int j = 0; j <= 6; j++)
            {
                float ang = Mathf.Lerp(-70f, 10f, j / 6f) * Mathf.Deg2Rad;
                path.Add(center + dir * (orbR + 0.012f) * Mathf.Cos(ang) + Up * (orbR + 0.012f) * Mathf.Sin(ang));
            }
            k.Shape(Gilt, k.Temp(Tube(path, 0.014f, 0.005f, 6)), Vector3.zero);
        }
        // Glass shell, glowing heart and the realm's meridian and horizon rings.
        k.Ball(new Finish(CombatFx.Transparent(new Color(color.r, color.g, color.b, 0.35f), color * 0.6f), 1), center, Vector3.one * 2 * orbR);
        k.Ball(Glow(color, 1.3f), center, Vector3.one * orbR * 0.9f);
        k.Ball(Glow(Color.Lerp(color, Color.white, 0.4f), 1.8f), center, Vector3.one * orbR * 0.35f);
        k.Shape(Gilt, k.Temp(Ring(orbR + 0.03f, 0.008f, 32)), center, new Vector3(0, k.Range(0, 180f), 0));
        k.Shape(Gilt, k.Temp(Ring(orbR + 0.03f, 0.008f, 32)), center, new Vector3(90, 0, 0));
        k.Shape(runes, k.Temp(Ring(orbR + 0.07f, 0.004f, 36)), center, new Vector3(90 + k.Range(-25f, 25f), k.Range(0, 180f), 0));
        k.Ball(Gilt, center + Up * (orbR + 0.04f), Vector3.one * 0.04f);
        k.Light(center, color, 3f, 1.2f);
    }

    // ---------- Vitrina de trofeos de monstruos: a tall glazed cabinet with horns, fangs, cores and a goblin skull ----------
    static void TrophyCase(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(0.95f, 1.15f), d = k.Range(0.42f, 0.5f), h = k.Range(1.75f, 1.95f), post = 0.06f * s.Heft;
        k.Box(s.DarkWood, new Vector3(0, 0.06f, 0), new Vector3(w + 0.04f, 0.12f, d + 0.04f));
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(s.DarkWood, new Vector3(sx * (w / 2 - post / 2), (0.1f + h) / 2, sz * (d / 2 - post / 2)), new Vector3(post, h - 0.1f, post));
        k.Box(s.DarkWood, new Vector3(0, h + 0.025f, 0), new Vector3(w + 0.06f, 0.05f, d + 0.06f));
        Carving(k, new Vector3(0, h - 0.04f, -d / 2 - 0.006f), w - 2 * post - 0.04f, 0.05f);
        k.Box(s.DarkWood, new Vector3(0, h - 0.04f, -d / 2 + 0.005f), new Vector3(w - 2 * post + 0.01f, 0.08f, 0.02f));
        // Velvet back in the guild's dye.
        k.Box(s.Cloth, new Vector3(0, (0.12f + h - 0.08f) / 2, d / 2 - post / 2), new Vector3(w - 2 * post + 0.01f, h - 0.2f, 0.02f));
        float inW = w - 2 * post, inD = d - 2 * post;
        int shelves = 3;
        var kinds = new[] { 0, 1, 2, 3, 4, 5 }; // every trophy once before any repeats, in this case's own order
        for (int i = kinds.Length - 1; i > 0; i--) { int j = k.Int(0, i); (kinds[i], kinds[j]) = (kinds[j], kinds[i]); }
        float bottom = 0.14f, step = (h - 0.12f - bottom) / shelves;
        var glass = CaseGlass;
        k.Box(glass, new Vector3(0, (0.12f + h - 0.08f) / 2, -(d / 2 - post / 2)), new Vector3(inW + 0.01f, h - 0.2f, 0.008f));
        foreach (float sx in new[] { -1f, 1f })
            k.Box(glass, new Vector3(sx * (w / 2 - post / 2), (0.12f + h - 0.08f) / 2, 0), new Vector3(0.008f, h - 0.2f, inD + 0.01f));
        for (int i = 0; i < shelves; i++)
        {
            float y = bottom + i * step;
            k.Box(s.Wood, new Vector3(0, y - 0.0125f, 0.005f), new Vector3(inW, 0.025f, inD + 0.02f));
            k.Box(s.DarkWood, new Vector3(0, y - 0.02f, -inD / 2 + 0.01f), new Vector3(inW, 0.04f, 0.02f));
            int n = k.Int(2, 3);
            for (int j = 0; j < n; j++)
            {
                float x = -inW / 2 + (j + 0.5f) * inW / n;
                Trophy(k, kinds[(i * 3 + j) % kinds.Length], new Vector3(x, y, 0.02f), Mathf.Min(inW / n, step) - 0.05f);
                k.Box(Gilt, new Vector3(x, y - 0.02f, -inD / 2 - 0.002f), new Vector3(0.08f, 0.022f, 0.003f)); // name plate
            }
        }
    }

    // One monster trophy standing on a shelf at `at`, fitting in about `room` metres.
    static void Trophy(FurnitureKit k, int kind, Vector3 at, float room)
    {
        var s = k.S;
        float sc = Mathf.Clamp(room / 0.2f, 0.8f, 1.6f);
        var stand = k.Temp(Lathe(new[] { V(0.07f, 0), V(0.07f, 0.015f), V(0.05f, 0.025f) }, 12));
        switch (kind)
        {
            case 0: // a great curved horn on a wooden cradle
            {
                k.Box(s.DarkWood, at + Up * 0.012f, new Vector3(0.16f * sc, 0.024f, 0.08f));
                var path = new List<Vector3>();
                for (int i = 0; i <= 10; i++)
                {
                    float t = i / 10f;
                    path.Add(at + new Vector3((-0.12f + 0.24f * t) * sc, (0.05f + 0.16f * t * t) * sc, 0.02f * Mathf.Sin(t * Mathf.PI)));
                }
                k.Shape(HornFinish, k.Temp(Tube(path, 0.032f * sc, 0.004f, 10)), Vector3.zero);
                k.Box(BoneFinish, at + new Vector3(-0.12f * sc, 0.05f * sc, 0), new Vector3(0.012f, 0.07f * sc, 0.07f * sc)); // the cut base
                break;
            }
            case 1: // a row of fangs and claws on a cloth pad
            {
                k.Box(s.Cloth2, at + Up * 0.006f, new Vector3(0.2f * sc, 0.012f, 0.12f));
                var fang = k.Temp(Lathe(new[] { V(0.014f, 0), V(0.011f, 0.03f), V(0, 0.085f) }, 8));
                for (int i = 0; i < 4; i++)
                    k.Shape(BoneFinish, fang, at + new Vector3((-0.07f + i * 0.047f) * sc, 0.016f, 0), new Vector3(k.Range(-25f, 25f), 0, k.Range(-60f, -80f)), sc * k.Range(0.8f, 1.2f));
                break;
            }
            case 2: // a slime core: a glowing jelly ball on a stand
            {
                var c = Color.Lerp(CrystalColors[3], Color.white, 0.2f);
                k.Shape(Gilt, stand, at);
                k.Ball(CaseGlass, at + Up * (0.025f + 0.06f * sc), Vector3.one * 0.13f * sc);
                k.Ball(Glow(c, 0.9f), at + Up * (0.025f + 0.06f * sc), Vector3.one * 0.09f * sc);
                break;
            }
            case 3: // a mana stone cut from a beast's heart
            {
                var c = CrystalColors[k.Int(0, 2)];
                k.Shape(s.Metal, stand, at);
                k.Shape(Glow(c, 1.4f), k.Temp(Lathe(new[] { V(0, 0), V(0.04f * sc, 0.05f * sc), V(0.035f * sc, 0.11f * sc), V(0, 0.16f * sc) }, 6, true)), at + Up * 0.025f, new Vector3(0, k.Range(0, 60f), 0));
                break;
            }
            case 4: // a goblin skull with its fangs
            {
                k.Shape(s.DarkWood, stand, at);
                var c = at + Up * (0.025f + 0.065f * sc);
                k.Ball(BoneFinish, c, new Vector3(0.12f, 0.11f, 0.13f) * sc);
                k.Ball(BoneFinish, c + new Vector3(0, -0.04f, -0.05f) * sc, new Vector3(0.08f, 0.06f, 0.08f) * sc);
                foreach (float x in new[] { -1f, 1f })
                {
                    k.Ball(s.Soot, c + new Vector3(x * 0.028f, 0.004f, -0.055f) * sc, new Vector3(0.035f, 0.03f, 0.02f) * sc);
                    k.Shape(BoneFinish, k.Temp(Lathe(new[] { V(0, -0.025f), V(0.006f, 0) }, 6)), c + new Vector3(x * 0.022f, -0.06f, -0.075f) * sc);
                }
                break;
            }
            default: // a wyvern scale, big as a shield, leaning on a stand
            {
                k.Box(s.DarkWood, at + Up * 0.012f, new Vector3(0.12f, 0.024f, 0.08f));
                var scale = new[] { V(0, -0.11f), V(0.08f, -0.05f), V(0.09f, 0.05f), V(0.05f, 0.1f), V(-0.05f, 0.1f), V(-0.09f, 0.05f), V(-0.08f, -0.05f) };
                for (int i = 0; i < scale.Length; i++) scale[i] *= sc;
                var tint = k.Pick(new Color(0.18f, 0.34f, 0.28f), new Color(0.45f, 0.12f, 0.1f), new Color(0.2f, 0.2f, 0.3f));
                k.Shape(Tinted(tint, Hide, 0.2f, 0.55f), k.Temp(Extrude(scale, 0.008f)), at + new Vector3(0, 0.12f * sc, 0.01f), new Vector3(-12f, 0, 0));
                break;
            }
        }
    }

    // ---------- Cráneo de bestia en la pared: a horned beast skull on a carved plaque (wall piece) ----------
    static void BeastSkull(FurnitureKit k)
    {
        var s = k.S;
        float y = WallPieceHeight, sc = k.Range(0.9f, 1.15f);
        var plaque = new Vector2[ShieldOutline.Length];
        for (int i = 0; i < plaque.Length; i++) plaque[i] = ShieldOutline[i] * 0.5f * sc;
        k.Shape(s.DarkWood, k.Temp(Extrude(plaque, 0.02f)), new Vector3(0, y, -0.02f));
        var rim = new Vector2[ShieldOutline.Length];
        for (int i = 0; i < rim.Length; i++) rim[i] = ShieldOutline[i] * 0.54f * sc;
        k.Shape(s.Wood, k.Temp(Extrude(rim, 0.012f)), new Vector3(0, y, -0.012f));
        foreach (float x in new[] { -0.16f, 0.16f }) k.Ball(Gilt, new Vector3(x * sc, y + 0.2f * sc, -0.04f), new Vector3(0.03f, 0.03f, 0.015f));

        var bone = BoneFinish;
        Vector3 P(float px, float py, float pz) => new Vector3(px * sc, y + py * sc, pz * sc);
        // A mounted skull, face tilted down towards the room: a wide cranium, a long flattened face, sunken eyes and nose holes.
        k.Ball(bone, P(0, 0.1f, -0.1f), new Vector3(0.24f, 0.17f, 0.16f) * sc);
        Vector3 brow = P(0, 0.08f, -0.13f), tip = P(0, -0.26f, -0.27f);
        k.Add(bone, k.Temp(Lathe(new[] { V(0.11f, 0), V(0.108f, 0.08f), V(0.085f, 0.2f), V(0.068f, 0.31f), V(0.05f, 0.36f), V(0.03f, 0.375f) }, 10)),
            brow, Quaternion.FromToRotation(Up, tip - brow), new Vector3(sc, (tip - brow).magnitude / 0.375f, 0.55f * sc));
        k.Beam(bone, P(0, 0.03f, -0.195f), P(0, -0.22f, -0.3f), 0.045f * sc, 0.02f * sc); // nasal ridge
        foreach (float x in new[] { -1f, 1f })
        {
            k.Ball(bone, P(x * 0.085f, 0.075f, -0.175f), new Vector3(0.075f, 0.03f, 0.05f) * sc); // brow ridge
            k.Ball(s.Soot, P(x * 0.088f, 0.03f, -0.165f), new Vector3(0.055f, 0.048f, 0.05f) * sc); // sunken eye socket
            k.Ball(s.Soot, P(x * 0.02f, -0.235f, -0.3f), new Vector3(0.018f, 0.03f, 0.012f) * sc); // nose hole
            k.Shape(bone, k.Temp(Lathe(new[] { V(0, -0.055f), V(0.011f, 0) }, 6)), P(x * 0.04f, -0.25f, -0.25f), default, sc); // fang
        }
        // Horns: bull horns sweep out and up with the tips forward; drake horns sweep up and back.
        bool bull = k.Chance(0.5f);
        float len = k.Range(0.9f, 1.2f);
        foreach (float x in new[] { -1f, 1f })
        {
            var path = new List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f;
                path.Add(bull
                    ? P(x * (0.1f + 0.3f * len * Mathf.Sin(t * Mathf.PI / 2)), 0.13f + 0.22f * len * t * t, -0.1f - 0.12f * t * t)
                    : P(x * (0.09f + 0.1f * t), 0.13f + 0.32f * len * Mathf.Sin(t * Mathf.PI / 2), -0.11f + 0.08f * t));
            }
            k.Shape(HornFinish, k.Temp(Tube(path, 0.045f * sc, 0.005f, 10)), Vector3.zero);
            k.Shape(bone, k.Temp(Lathe(new[] { V(0.05f, 0), V(0.05f, 0.03f) }, 10)), path[0], new Vector3(0, 0, -x * 70f), sc); // horn base ring
        }
    }

    // ---------- Cofre del tesoro reforzado: a planked chest with an arched lid, iron bands, lock and a few spilled coins ----------
    static void TreasureChest(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(0.85f, 1.0f), d = k.Range(0.5f, 0.58f), bh = k.Range(0.38f, 0.44f), lidH = d * k.Range(0.28f, 0.36f);
        k.Box(s.Planks, new Vector3(0, bh / 2 + 0.03f, 0), new Vector3(w, bh, d));
        var arch = new List<Vector2>();
        for (int i = 0; i <= 12; i++)
        {
            float a = Mathf.PI * i / 12;
            arch.Add(V(d / 2 * Mathf.Cos(a), lidH * Mathf.Sin(a)));
        }
        float top = bh + 0.03f;
        k.Shape(s.Planks, k.Temp(Extrude(arch, w / 2)), new Vector3(0, top, 0), new Vector3(0, 90, 0));
        // Iron: bands over lid and body, corner brackets, feet.
        var bandArch = new List<Vector2>();
        for (int i = 0; i <= 12; i++)
        {
            float a = Mathf.PI * i / 12;
            bandArch.Add(V((d / 2 + 0.008f) * Mathf.Cos(a), (lidH + 0.008f) * Mathf.Sin(a)));
        }
        var band = k.Temp(Extrude(bandArch, 0.025f));
        int bands = k.Int(2, 3);
        for (int i = 0; i < bands; i++)
        {
            float x = bands == 2 ? (i == 0 ? -1 : 1) * w * 0.3f : (i - 1) * w * 0.36f;
            k.Shape(s.Metal, band, new Vector3(x, top, 0), new Vector3(0, 90, 0));
            k.Box(s.Metal, new Vector3(x, (0.03f + top) / 2, 0), new Vector3(0.05f, top - 0.03f, d + 0.016f));
            if (s.Studded)
                foreach (float z in new[] { -1f, 1f })
                    for (int r = 0; r < 3; r++)
                        k.Ball(s.Metal, new Vector3(x, 0.1f + r * (bh - 0.1f) / 2.5f, z * (d / 2 + 0.01f)), Vector3.one * 0.018f);
        }
        k.Box(s.Metal, new Vector3(0, top - 0.015f, 0), new Vector3(w + 0.016f, 0.03f, d + 0.016f)); // rim band where the lid closes
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
            {
                k.Box(s.Metal, new Vector3(x * (w / 2 - 0.035f), (0.03f + top) / 2, z * (d / 2 + 0.003f)), new Vector3(0.08f, top - 0.03f, 0.012f));
                k.Box(s.Metal, new Vector3(x * (w / 2 + 0.003f), (0.03f + top) / 2, z * (d / 2 - 0.035f)), new Vector3(0.012f, top - 0.03f, 0.08f));
                k.Box(s.DarkWood, new Vector3(x * (w / 2 - 0.05f), 0.015f, z * (d / 2 - 0.05f)), new Vector3(0.09f, 0.03f, 0.09f));
            }
        // Side handles and the front lock with a hasp and padlock.
        foreach (float x in new[] { -1f, 1f })
        {
            k.Box(s.Metal, new Vector3(x * (w / 2 + 0.01f), top - 0.1f, 0), new Vector3(0.012f, 0.05f, 0.14f));
            k.Shape(s.Metal, k.Temp(Ring(0.05f, 0.008f, 14)), new Vector3(x * (w / 2 + 0.022f), top - 0.14f, 0), new Vector3(0, 90, 0));
        }
        k.Box(s.Metal, new Vector3(0, top - 0.06f, -d / 2 - 0.008f), new Vector3(0.14f, 0.16f, 0.014f));
        k.Box(s.Metal, new Vector3(0, top + 0.02f, -d / 2 - 0.014f), new Vector3(0.05f, 0.12f, 0.012f)); // hasp from the lid
        k.Shape(s.Metal, k.Temp(Ring(0.025f, 0.006f, 12)), new Vector3(0, top - 0.04f, -d / 2 - 0.03f), new Vector3(0, 90, 0));
        k.Box(Gilt, new Vector3(0, top - 0.09f, -d / 2 - 0.03f), new Vector3(0.07f, 0.06f, 0.03f));
        k.Box(s.Soot, new Vector3(0, top - 0.1f, -d / 2 - 0.046f), new Vector3(0.01f, 0.02f, 0.002f)); // keyhole
        // A few gold coins and a gem spilled in front, as if the Boss just counted them.
        var coin = k.Temp(Lathe(new[] { V(0.016f, 0), V(0.016f, 0.003f) }, 10));
        int coins = k.Int(4, 9);
        for (int i = 0; i < coins; i++)
            k.Shape(GoldCoin, coin, new Vector3(k.Range(-w / 3, w / 3), (i % 3) * 0.003f, -d / 2 - k.Range(0.06f, 0.16f)), new Vector3(k.Range(-6f, 6f), 0, k.Range(-6f, 6f)));
        k.Shape(Glow(CrystalColors[k.Int(0, CrystalColors.Length - 1)], 0.6f), k.Temp(Lathe(new[] { V(0, 0), V(0.016f, 0.012f), V(0, 0.026f) }, 6, true)),
            new Vector3(k.Range(-w / 4, w / 4), 0.012f, -d / 2 - 0.1f), new Vector3(80, k.Range(0, 60f), 0)); // lying on its side: lifted by its radius
    }

    // ---------- Reloj de arena grande: a floor hourglass in a turned frame, sand running ----------
    static void Hourglass(FurnitureKit k)
    {
        var s = k.S;
        float r = k.Range(0.19f, 0.23f), H = k.Range(1.3f, 1.5f), fill = k.Range(0.2f, 0.75f);
        k.Shape(s.DarkWood, k.Temp(Lathe(new[] { V(r * 1.6f, 0), V(r * 1.6f, 0.08f), V(r * 1.4f, 0.1f), V(r * 1.4f, 0.14f) }, 8, true)), Vector3.zero, new Vector3(0, 22.5f, 0));
        k.Shape(s.Wood, k.Temp(Lathe(new[] { V(r * 1.3f, 0.14f), V(r * 1.3f, 0.2f) }, 16)), Vector3.zero);
        k.Shape(s.Wood, k.Temp(Lathe(new[] { V(r * 1.3f, H - 0.06f), V(r * 1.3f, H) }, 16)), Vector3.zero);
        k.Shape(s.DarkWood, k.Temp(Lathe(new[] { V(r * 1.4f, H), V(r * 1.4f, H + 0.03f), V(r * 0.6f, H + 0.06f) }, 8, true)), Vector3.zero, new Vector3(0, 22.5f, 0));
        k.Ball(Gilt, Up * (H + 0.09f), Vector3.one * 0.06f);
        var gem = CrystalColors[k.Int(0, CrystalColors.Length - 1)];
        k.Shape(Glow(gem, 1.2f), k.Temp(Lathe(new[] { V(0, 0), V(0.02f, 0.03f), V(0, 0.07f) }, 6, true)), Up * (H + 0.11f));
        foreach (float y in new[] { 0.2f, H - 0.06f }) k.Shape(Gilt, k.Temp(Ring(r * 1.3f, 0.006f, 24)), Up * (y + (y < 1 ? 0.003f : -0.003f)), new Vector3(90, 0, 0));

        int posts = k.Int(3, 4);
        float postT = 0.05f * s.Heft, y0 = 0.2f, L = H - 0.06f - y0;
        var leg = LegMesh(k, L, postT);
        for (int i = 0; i < posts; i++)
        {
            float a = 2 * Mathf.PI * (i + 0.5f) / posts;
            k.Shape(s.DarkWood, leg, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * 1.1f + Up * y0, new Vector3(0, 45, 0));
        }
        // Glass: two bulbs joined at a thin neck, gilt collars at the ends.
        k.Shape(CaseGlass, k.Temp(Lathe(new[] { V(r * 0.3f, y0), V(r * 0.85f, y0 + 0.12f * L), V(r * 0.9f, y0 + 0.3f * L), V(r * 0.45f, y0 + 0.44f * L),
            V(0.016f, y0 + 0.5f * L), V(r * 0.45f, y0 + 0.56f * L), V(r * 0.9f, y0 + 0.7f * L), V(r * 0.85f, y0 + 0.88f * L), V(r * 0.3f, y0 + L) }, 20)), Vector3.zero);
        k.Shape(Gilt, k.Temp(Lathe(new[] { V(r * 0.4f, y0), V(r * 0.4f, y0 + 0.04f) }, 14)), Vector3.zero);
        k.Shape(Gilt, k.Temp(Lathe(new[] { V(r * 0.4f, y0 + L - 0.04f), V(r * 0.4f, y0 + L) }, 14)), Vector3.zero);
        k.Shape(Gilt, k.Temp(Lathe(new[] { V(0.03f, y0 + 0.48f * L), V(0.03f, y0 + 0.52f * L) }, 12)), Vector3.zero);
        // Sand: the fallen heap below grows as the top empties; a thin stream between them.
        var sand = Tinted(Sand, Plaster, 0.2f, 0.1f);
        float heap = Mathf.Lerp(0.18f, 0.36f, fill);
        k.Shape(sand, k.Temp(Lathe(new[] { V(r * 0.5f, y0 + 0.06f * L), V(r * 0.82f, y0 + 0.13f * L), V(r * 0.55f, y0 + (0.13f + heap * 0.5f) * L), V(0, y0 + (0.13f + heap) * L) }, 16)), Vector3.zero);
        float left = Mathf.Lerp(0.66f, 0.56f, fill); // top of the sand still to fall, as a share of the glass height
        float glassAt = left < 0.56f ? Mathf.Lerp(0.016f, r * 0.45f, (left - 0.5f) / 0.06f) : Mathf.Lerp(r * 0.45f, r * 0.9f, (left - 0.56f) / 0.14f);
        k.Shape(sand, k.Temp(Lathe(new[] { V(0.012f, y0 + 0.51f * L), V(glassAt * 0.9f, y0 + left * L) }, 16)), Vector3.zero);
        k.Rod(sand, Up * (y0 + 0.5f * L), Up * (y0 + (0.13f + heap) * L), 0.004f);
    }

    // ---------- Mesita de licores: a round side table with a tray, decanter, bottles and goblets ----------
    static void LiquorTable(FurnitureKit k)
    {
        var s = k.S;
        float r = k.Range(0.3f, 0.36f), h = k.Range(0.62f, 0.7f);
        k.Shape(s.Wood, k.Temp(Lathe(new[] { V(r, h - 0.045f), V(r + 0.01f, h - 0.02f), V(r, h) }, 20)), Vector3.zero);
        k.Shape(s.Wood, k.Temp(Lathe(new[] { V(r * 0.85f, 0.2f), V(r * 0.85f, 0.225f) }, 18)), Vector3.zero); // lower shelf
        k.Shape(s.DarkWood, k.Temp(Lathe(new[] { V(0.05f, 0.05f), V(0.035f, 0.1f), V(0.045f, 0.2f), V(0.03f, 0.35f), V(0.045f, h - 0.15f), V(0.03f, h - 0.1f), V(0.07f, h - 0.045f) }, 10)), Vector3.zero);
        for (int i = 0; i < 3; i++)
        {
            float a = 2 * Mathf.PI * i / 3;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            k.Beam(s.DarkWood, dir * 0.03f + Up * 0.1f, dir * r * 0.9f + Up * 0.015f, 0.04f, 0.04f);
            k.Ball(s.Metal, dir * r * 0.9f + Up * 0.015f, Vector3.one * 0.04f);
        }
        // A brass gallery rail around the top.
        k.Shape(s.Metal, k.Temp(Ring(r - 0.015f, 0.005f, 28)), Up * (h + 0.04f), new Vector3(90, 0, 0));
        for (int i = 0; i < 8; i++)
        {
            float a = 2 * Mathf.PI * i / 8;
            var at = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (r - 0.015f);
            k.Rod(s.Metal, at + Up * h, at + Up * (h + 0.04f), 0.004f);
        }
        // On top: a tray with a cut-glass decanter and goblets; bottles at the side and on the shelf below.
        var tray = new Vector3(k.Range(-0.04f, 0.04f), h, k.Range(-0.04f, 0.04f));
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.15f, 0), V(0.15f, 0.01f), V(0.16f, 0.018f) }, 18)), tray);
        var amber = Plain(GlassColors[1] * 1.4f, 0, 0.9f);
        k.Shape(amber, k.Temp(Lathe(new[] { V(0.05f, 0.01f), V(0.07f, 0.06f), V(0.06f, 0.12f), V(0.02f, 0.17f), V(0.018f, 0.22f), V(0.026f, 0.23f) }, 8, true)), tray);
        k.Ball(CaseGlass, tray + Up * 0.25f, new Vector3(0.04f, 0.05f, 0.04f));
        int goblets = k.Int(2, 3);
        var goblet = k.Temp(Lathe(new[] { V(0.03f, 0), V(0.03f, 0.005f), V(0.006f, 0.012f), V(0.006f, 0.06f), V(0.028f, 0.075f), V(0.035f, 0.12f) }, 12));
        for (int i = 0; i < goblets; i++)
        {
            float a = (i + 0.5f) * 2 * Mathf.PI / goblets + 0.8f;
            k.Shape(Gilt, goblet, tray + new Vector3(Mathf.Cos(a) * 0.1f, 0.018f, Mathf.Sin(a) * 0.1f));
        }
        Bottle(k, new Vector3(-r * 0.55f, h, r * 0.3f), 0.85f);
        if (k.Chance(0.6f)) Bottle(k, new Vector3(r * 0.5f, h, r * 0.4f), 0.75f);
        int below = k.Int(2, 3);
        for (int i = 0; i < below; i++)
        {
            float a = 2 * Mathf.PI * i / below + 0.5f;
            Bottle(k, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * 0.55f + Up * 0.225f, 0.75f);
        }
    }

    // ---------- Retrato del Jefe: a painted bust of the Boss in a gilt frame, hung from a cord (wall piece) ----------
    static void BossPortrait(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(0.62f, 0.75f), h = w * k.Range(1.25f, 1.35f), y = WallPieceHeight, fw = 0.07f, depth = 0.07f;
        var gilt = Gilt;
        // Frame: gilt outer moulding and dark inner slip.
        k.Box(gilt, new Vector3(0, y + h / 2 + fw / 2, -depth / 2), new Vector3(w + 2 * fw, fw, depth));
        k.Box(gilt, new Vector3(0, y - h / 2 - fw / 2, -depth / 2), new Vector3(w + 2 * fw, fw, depth));
        k.Box(gilt, new Vector3(-w / 2 - fw / 2, y, -depth / 2), new Vector3(fw, h, depth));
        k.Box(gilt, new Vector3(w / 2 + fw / 2, y, -depth / 2), new Vector3(fw, h, depth));
        foreach (float x in new[] { -1f, 1f })
            foreach (float yy in new[] { -1f, 1f })
                k.Ball(gilt, new Vector3(x * (w / 2 + fw / 2), y + yy * (h / 2 + fw / 2), -depth - 0.005f), new Vector3(0.06f, 0.06f, 0.025f)); // corner rosettes
        float slip = 0.02f;
        // The slip stands proud of every painted layer (they reach about 4.5 cm off the wall).
        k.Box(s.DarkWood, new Vector3(0, y + h / 2 - slip / 2, -0.04f), new Vector3(w, slip, 0.05f));
        k.Box(s.DarkWood, new Vector3(0, y - h / 2 + slip / 2, -0.04f), new Vector3(w, slip, 0.05f));
        k.Box(s.DarkWood, new Vector3(-w / 2 + slip / 2, y, -0.04f), new Vector3(slip, h - 2 * slip, 0.05f));
        k.Box(s.DarkWood, new Vector3(w / 2 - slip / 2, y, -0.04f), new Vector3(slip, h - 2 * slip, 0.05f));
        // Canvas: a dark warm ground, a drape of the guild's second dye on one side.
        float cz = -0.009f, cw = w - 2 * slip, ch = h - 2 * slip;
        k.Box(Tinted(Color.Lerp(s.ClothColor, new Color(0.12f, 0.09f, 0.07f), 0.75f), Weave, 0.3f, 0.05f), new Vector3(0, y, cz), new Vector3(cw, ch, 0.006f));
        float side = k.Chance(0.5f) ? -1 : 1;
        var drape = new[] { V(0, ch / 2), V(cw * 0.3f, ch / 2), V(cw * 0.12f, 0), V(cw * 0.22f, -ch / 2), V(0, -ch / 2) };
        for (int i = 0; i < drape.Length; i++) drape[i] = new Vector2(side * (cw / 2 - drape[i].x), drape[i].y);
        k.Shape(Dim(s.Cloth2, s.Cloth2Color * 1.3f), k.Temp(Extrude(drape, 0.001f)), new Vector3(0, y, cz - 0.004f));

        // The Boss, painted from the chest up, lit from the right: a warm glow behind, mantle over a coat in the guild's dye,
        // gilt shoulder plates, a medallion, face with ears, eyes, nose and mouth, and one of three hair styles (beard by chance).
        Finish Paint(Color c) => Tinted(c, Weave, 0.3f, 0.08f);
        int layer = 0;
        float L() => cz - 0.0065f - 0.0009f * layer++; // each painted layer a hair in front of the last
        void Blob(Finish f, IList<Vector2> outline, Vector2 at) => k.Shape(f, k.Temp(Extrude(outline, 0.0003f)), new Vector3(at.x, y + at.y, L()));
        Vector2[] Poly(params float[] xy) { var q = new Vector2[xy.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = V(xy[2 * i] * cw, xy[2 * i + 1] * ch); return q; }
        Vector2[] Mirror(params float[] xy) // right half from the bottom up; the left half is mirrored
        {
            var q = new List<Vector2>();
            for (int i = 0; i < xy.Length; i += 2) q.Add(V(xy[i] * cw, xy[i + 1] * ch));
            for (int i = xy.Length - 2; i >= 0; i -= 2) if (xy[i] != 0) q.Add(V(-xy[i] * cw, xy[i + 1] * ch));
            return q.ToArray();
        }
        var ground = Color.Lerp(s.ClothColor, new Color(0.12f, 0.09f, 0.07f), 0.75f);
        Blob(Paint(Color.Lerp(ground, new Color(0.85f, 0.65f, 0.4f), 0.14f)), Oval(cw * 0.46f, ch * 0.44f, 32), V(cw * 0.08f, ch * 0.12f)); // soft light on the wall behind
        var skinColor = Skin * k.Range(0.72f, 1.05f);
        var hairColor = HairColors[k.Int(0, HairColors.Length - 1)];
        int hairStyle = k.Int(0, 2);
        bool beard = k.Chance(0.4f);
        Vector2 head = V(0, ch * 0.13f);
        float hx = cw * 0.12f, hy = ch * 0.13f;
        if (hairStyle == 1) // long hair falls behind the shoulders
            Blob(Paint(hairColor * 0.85f), Mirror(0.17f, -0.12f, 0.16f, 0.1f, 0.12f, 0.25f, 0, 0.29f), V(0, 0));
        Blob(Paint(s.Cloth2Color * 0.9f), Mirror(0.47f, -0.5f, 0.45f, -0.2f, 0.32f, -0.08f, 0.1f, -0.06f), V(0, 0)); // mantle
        Blob(Paint(s.Cloth2Color * 0.6f), Poly(-0.47f, -0.5f, -0.36f, -0.5f, -0.36f, -0.22f, -0.42f, -0.17f, -0.45f, -0.2f), V(0, 0)); // its shadow side
        Blob(Paint(s.ClothColor * 0.85f), Mirror(0.3f, -0.5f, 0.28f, -0.2f, 0.2f, -0.1f, 0.08f, -0.08f), V(0, 0)); // coat
        Blob(Paint(s.ClothColor * 0.55f), Poly(-0.3f, -0.5f, -0.17f, -0.5f, -0.13f, -0.13f, -0.2f, -0.1f, -0.28f, -0.2f), V(0, 0));
        foreach (float x in new[] { -1f, 1f })
        {
            Blob(Paint(Gold * (x > 0 ? 1f : 0.7f)), Oval(cw * 0.1f, ch * 0.045f, 16), V(x * cw * 0.32f, -ch * 0.11f)); // shoulder plate
            k.Box(Paint(s.TrimColor), new Vector3(x * cw * 0.11f, y - ch * 0.3f, L()), new Vector3(cw * 0.025f, ch * 0.4f, 0.0008f), new Vector3(0, 0, x * 10f)); // lapel trim
        }
        Blob(Paint(new Color(0.88f, 0.86f, 0.8f)), Poly(-0.09f, -0.07f, 0.09f, -0.07f, 0, -0.26f), V(0, 0)); // shirt
        Blob(Paint(Gold * 0.8f), Poly(-0.08f, -0.08f, -0.07f, -0.09f, 0.005f, -0.3f, -0.005f, -0.3f), V(0, 0)); // medallion chain
        Blob(Paint(Gold * 0.8f), Poly(0.08f, -0.08f, 0.07f, -0.09f, -0.005f, -0.3f, 0.005f, -0.3f), V(0, 0));
        Blob(Paint(Gold), Oval(cw * 0.035f, cw * 0.035f, 14), V(0, -ch * 0.32f));
        Blob(Paint(CrystalColors[k.Int(0, CrystalColors.Length - 1)] * 0.8f), Oval(cw * 0.015f, cw * 0.015f, 10), V(0, -ch * 0.32f));
        Blob(Paint(skinColor), Poly(-0.05f, -0.08f, 0.05f, -0.08f, 0.05f, 0.04f, -0.05f, 0.04f), V(0, 0)); // neck
        Blob(Paint(skinColor * 0.7f), Poly(-0.05f, -0.03f, 0.05f, -0.01f, 0.05f, 0.04f, -0.05f, 0.04f), V(0, 0)); // shade under the jaw
        foreach (float x in new[] { -1f, 1f }) Blob(Paint(skinColor * 0.85f), Oval(cw * 0.025f, ch * 0.035f, 12), head + V(x * hx, 0)); // ears
        Blob(Paint(skinColor), Oval(hx, hy, 24), head);
        Blob(Paint(skinColor * 0.82f), Oval(hx * 0.45f, hy * 0.7f, 16), head + V(-hx * 0.5f, -hy * 0.1f)); // the cheek away from the light
        Blob(Paint(skinColor * 0.7f), Poly(0, 0.02f, 0.012f, -0.035f, -0.012f, -0.035f), head); // nose
        foreach (float x in new[] { -1f, 1f })
        {
            Blob(Paint(new Color(0.92f, 0.9f, 0.86f)), Oval(cw * 0.022f, ch * 0.009f, 12), head + V(x * cw * 0.045f, ch * 0.015f));
            Blob(Paint(new Color(0.2f, 0.15f, 0.12f)), Oval(cw * 0.01f, ch * 0.009f, 10), head + V(x * cw * 0.045f, ch * 0.015f));
            k.Box(Paint(hairColor), new Vector3(head.x + x * cw * 0.045f, y + head.y + ch * 0.037f, L()), new Vector3(cw * 0.05f, ch * 0.009f, 0.0008f), new Vector3(0, 0, -x * 8f)); // brow
        }
        Blob(Paint(new Color(0.6f, 0.32f, 0.3f)), Oval(cw * 0.03f, ch * 0.007f, 12), head + V(0, -ch * 0.065f)); // mouth
        if (beard)
            Blob(Paint(hairColor), Mirror(0, -0.145f, 0.06f, -0.13f, 0.105f, -0.08f, 0.118f, -0.03f, 0.1f, -0.045f, 0.045f, -0.08f, 0, -0.085f), head);
        if (hairStyle != 2) // short or long: a cap of hair with a side part and locks over the temples
        {
            var cap = new List<Vector2>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.PI * i / 12;
                cap.Add(V(hx * 1.12f * Mathf.Cos(a), hy * 0.25f + hy * 0.85f * Mathf.Sin(a)));
            }
            cap.Add(V(-hx * 1.1f, -hy * 0.2f));
            cap.Add(V(-hx * 0.95f, -hy * 0.2f));
            cap.Add(V(-hx * 0.9f, hy * 0.35f));
            cap.Add(V(hx * 0.3f, hy * 0.5f));
            cap.Add(V(hx * 0.95f, hy * 0.3f));
            cap.Add(V(hx * 0.97f, -hy * 0.1f));
            cap.Add(V(hx * 1.12f, -hy * 0.1f));
            Blob(Paint(hairColor), cap, head);
        }
        else // close-cropped: a thin band of hair round the back of the head
            Blob(Paint(hairColor * 0.9f), Poly(-0.13f, 0.0f, -0.11f, 0.06f, -0.06f, 0.08f, -0.09f, 0.02f), head);

        // A brass name plate on the bottom of the frame and the cord to the nail.
        k.Box(gilt, new Vector3(0, y - h / 2 - fw / 2, -depth - 0.004f), new Vector3(w * 0.36f, fw * 0.55f, 0.006f));
        k.Box(s.Ink, new Vector3(0, y - h / 2 - fw / 2, -depth - 0.008f), new Vector3(w * 0.26f, 0.008f, 0.002f));
        var nail = new Vector3(0, y + h / 2 + fw + 0.18f, -0.01f);
        k.Ball(s.Metal, nail, Vector3.one * 0.02f);
        foreach (float x in new[] { -1f, 1f })
            k.Rod(Tinted(Linen, Weave, 0.2f, 0.05f), nail, new Vector3(x * w * 0.3f, y + h / 2 + fw * 0.7f, -0.01f), 0.004f);
    }

    // ---------- Mesa de alquimia: workbench with cauldron, copper alembic, mortar and potions ----------
    static void AlchemyTable(FurnitureKit k)
    {
        var s = k.S;
        float w = 1.28f, d = 0.66f, h = 0.78f, top = 0.05f, leg = 0.07f;
        k.Box(s.DarkWood, new Vector3(0f, h - top * 0.5f, 0f), new Vector3(w, top, d));
        k.Box(s.Planks, new Vector3(0f, 0.22f, 0f), new Vector3(w - 0.14f, 0.03f, d - 0.14f));
        foreach (float lx in new[] { -w * 0.44f, w * 0.44f })
            foreach (float lz in new[] { -d * 0.40f, d * 0.40f })
                k.Box(s.DarkWood, new Vector3(lx, (h - top) * 0.5f, lz), new Vector3(leg, h - top, leg));

        // Left: iron trivet + cauldron with glowing emerald brew + copper alembic head and condenser tube.
        var potAt = new Vector3(-0.34f, h, 0.04f);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.11f, 0f), V(0.18f, 0.08f), V(0.17f, 0.20f), V(0.12f, 0.26f), V(0.135f, 0.28f) }, 14)), potAt);
        k.Shape(Glow(new Color(0.16f, 0.80f, 0.48f), 1.35f), k.Temp(Lathe(new[] { V(0f, 0.245f), V(0.115f, 0.245f) }, 12)), potAt);
        var copper = Plain(new Color(0.76f, 0.44f, 0.22f), 0.82f, 0.52f);
        var capAt = new Vector3(0.02f, h, -0.06f);
        k.Shape(copper, k.Temp(Lathe(new[] { V(0.09f, 0f), V(0.105f, 0.07f), V(0.075f, 0.16f), V(0.03f, 0.22f), V(0.012f, 0.25f) }, 12)), capAt);
        k.Beam(copper, capAt + new Vector3(0.02f, 0.22f, 0f), new Vector3(0.24f, h + 0.10f, -0.06f), 0.012f, 0.008f);

        // Right: stone mortar & pestle + parchment + 3 corked reagent bottles (ruby, sapphire, emerald).
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(0.06f, 0f), V(0.085f, 0.07f), V(0.075f, 0.09f), V(0.055f, 0.04f) }, 12)), new Vector3(0.42f, h, 0.12f));
        k.Beam(s.Stone, new Vector3(0.42f, h + 0.04f, 0.12f), new Vector3(0.48f, h + 0.14f, 0.16f), 0.015f, 0.012f);
        k.Box(s.Paper, new Vector3(0.10f, h + 0.004f, 0.16f), new Vector3(0.26f, 0.006f, 0.18f), new Vector3(0f, -9f, 0f));

        Color[] flaskColors = { new Color(0.84f, 0.18f, 0.20f), new Color(0.22f, 0.46f, 0.88f), new Color(0.20f, 0.72f, 0.36f) };
        for (int i = 0; i < flaskColors.Length; i++)
        {
            var fAt = new Vector3(0.24f + i * 0.12f, h, -0.15f + (i % 2) * 0.09f);
            var glass = Plain(flaskColors[i], 0f, 0.85f);
            k.Rod(glass, fAt, fAt + Up * 0.07f, 0.032f);
            k.Rod(glass, fAt + Up * 0.07f, fAt + Up * 0.115f, 0.012f);
            k.Ball(Plain(new Color(0.56f, 0.38f, 0.22f)), fAt + Up * 0.122f, new Vector3(0.024f, 0.02f, 0.024f));
        }

        // Shelf underneath: crate & glass carboy.
        k.Box(s.Wood, new Vector3(-0.28f, 0.235f + 0.11f, 0f), new Vector3(0.32f, 0.22f, 0.28f));
        k.Shape(Plain(new Color(0.16f, 0.56f, 0.36f), 0f, 0.85f),
            k.Temp(Lathe(new[] { V(0.08f, 0f), V(0.11f, 0.10f), V(0.09f, 0.22f), V(0.03f, 0.29f), V(0.035f, 0.32f) }, 12)),
            new Vector3(0.26f, 0.235f, 0.02f));
        k.Light(potAt + Up * 0.42f, new Color(0.28f, 0.90f, 0.58f), 2.5f, 0.9f);
    }
}

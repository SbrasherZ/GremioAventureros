using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// Builds a weapon's 3D model from its numbers. No prefab models.
// Every family follows the same frame: y up, the main hand's grip at the origin, the broad or telling side facing ±z,
// and nothing more than about 0.6 m below the origin (the display stand puts the origin 0.6 m over its top).
// Blades and shields are assembled from modelled parts (WeaponModel.Pieces.cs); the rest have a builder per family in
// WeaponModel.Families.cs. This file holds what those share: colours, materials and meshes.
public static partial class WeaponModel
{
    // Iron, steel, mithril, orichalcum, lunar, adamantite (author, 2026-11-20 and 21; docs/MUNDO.md): dark grey, bright, pale bluish
    // silver, reddish gold, moon pale, dark violet.
    static readonly Color[] MaterialColor =
    {
        new Color(0.45f, 0.45f, 0.47f), new Color(0.75f, 0.77f, 0.80f), new Color(0.82f, 0.88f, 0.96f),
        new Color(1f, 0.72f, 0.42f), new Color(0.93f, 0.95f, 0.98f), new Color(0.33f, 0.20f, 0.46f),
    };
    static readonly Color[] EffectColor =
    {
        new Color(1f, 0.35f, 0.1f), new Color(0.4f, 0.8f, 1f), new Color(1f, 0.95f, 0.3f), new Color(0.8f, 0.05f, 0.15f),
        new Color(1f, 0.2f, 0.6f), new Color(0.5f, 1f, 0.6f), new Color(0.8f, 0.8f, 0.8f), new Color(1f, 1f, 0.8f),
    };
    public static readonly Color[] RarityColor =
    {
        // Author's palette (2026-11-23): white, green, blue, violet, gold, and a vivid galactic fuchsia-violet for Mythic.
        Color.white, new Color(0.3f, 1f, 0.3f), new Color(0.3f, 0.6f, 1f),
        new Color(0.65f, 0.35f, 1f), new Color(1f, 0.82f, 0.2f), new Color(0.95f, 0.3f, 1f),
    };
    static readonly Color WoodColor = new Color(0.45f, 0.29f, 0.16f), LeatherColor = new Color(0.3f, 0.18f, 0.1f),
        BoneColor = new Color(0.86f, 0.82f, 0.7f), StringColor = new Color(0.92f, 0.9f, 0.8f), DarkColor = new Color(0.09f, 0.08f, 0.09f);

    public static GameObject Create(Weapon w)
    {
        Init();
        var root = new GameObject(DisplayText.WeaponName(w));
        var k = new Kit(root.transform, w);
        switch (w.Family)
        {
            case WeaponFamily.Sword:
            case WeaponFamily.Katana:
            case WeaponFamily.Rapier:
            case WeaponFamily.Dagger:
            case WeaponFamily.Shield: Assemble(root, w); break;
            case WeaponFamily.Axe: Axe(k); break;
            case WeaponFamily.Mace: Mace(k); break;
            case WeaponFamily.Spear: Spear(k); break;
            case WeaponFamily.Bow: Bow(k); break;
            case WeaponFamily.Crossbow: Crossbow(k); break;
            case WeaponFamily.Staff: Staff(k); break;
            case WeaponFamily.Wand: Wand(k); break;
            case WeaponFamily.DarkFocus: DarkFocus(k); break;
            case WeaponFamily.HolySymbol: HolySymbol(k); break;
            case WeaponFamily.Gauntlets: Gauntlets(k); break;
            case WeaponFamily.RepeatingCrossbow: RepeatingCrossbow(k); break;
            case WeaponFamily.Grimoire: Grimoire(k); break;
            case WeaponFamily.Orb: Orb(k); break;
        }
        return root;
    }

    static Color Dim(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, 1);

    const float RuneGlow = 1.8f; // brighter washes the effect colour out to white without bloom

    // What a builder places parts with: the weapon, its tier colours and the root.
    // shortcut: generated meshes are not destroyed with the model (a few KB per model shown); pool or destroy them if models churn a lot.
    sealed class Kit
    {
        public readonly Transform Root;
        public Transform Into; // where the next pieces hang, when not on the root (a bow's moving parts)
        public readonly Weapon W;
        public readonly Color Metal, Trim, Wood;

        public Kit(Transform root, Weapon w)
        {
            Root = root;
            W = w;
            Metal = MaterialColor[w.Material];
            Trim = Dim(Metal, 0.7f);
            Wood = Color.Lerp(WoodColor, Metal, 0.07f * w.Material); // higher tiers stain the wood toward their metal
        }

        public Transform Piece(string name, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Color color, float metallic,
            Color? glow = null, bool twoSided = false)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            var t = go.transform;
            t.SetParent(Into ? Into : Root, false);
            t.localPosition = position;
            t.localRotation = rotation;
            t.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(color, metallic, glow ?? Color.black, twoSided);
            return t;
        }

        public Transform Mesh(string name, Mesh mesh, Vector3 position, Color color, float metallic, Vector3 euler = default, Color? glow = null, bool twoSided = false) =>
            Piece(name, mesh, position, Quaternion.Euler(euler), Vector3.one, color, metallic, glow, twoSided);

        public Transform Box(string name, Vector3 position, Vector3 size, Color color, float metallic, Vector3 euler = default) =>
            Piece(name, cube, position, Quaternion.Euler(euler), size, color, metallic);

        public Transform Ball(string name, Vector3 position, Vector3 size, Color color, float metallic, Color? glow = null) =>
            Piece(name, sphere, position, Quaternion.identity, size, color, metallic, glow);

        // A cylinder from one point to another.
        public Transform Rod(string name, Vector3 from, Vector3 to, float radius, Color color, float metallic)
        {
            var d = to - from;
            return Piece(name, cylinder, (from + to) / 2, Quaternion.FromToRotation(Vector3.up, d), new Vector3(2 * radius, d.magnitude / 2, 2 * radius), color, metallic);
        }

        // A flat disc of the given radius whose face looks along the axis.
        public Transform Disc(string name, Vector3 position, Vector3 axis, float radius, float thickness, Color color, float metallic) =>
            Piece(name, cylinder, position, Quaternion.FromToRotation(Vector3.up, axis), new Vector3(2 * radius, thickness / 2, 2 * radius), color, metallic);

        // The glowing mark of effect i: a flattened bead through a surface that faces ±z (or as rotated), thick enough to show on both faces.
        // depth: how thick the mark is (0: thick enough to show on both sides of a blade).
        public void Rune(int i, Vector3 position, float size, Vector3 euler = default, float depth = 0)
        {
            var c = EffectColor[W.Effects[i].type];
            Piece("Runa", sphere, position, Quaternion.Euler(euler), new Vector3(size, size, depth > 0 ? depth : Mathf.Max(size * 0.45f, 0.032f)), c, 0, c * RuneGlow);
        }

        public int Runes => W.Effects.Count;

        // Foci and gems take the colour of the first effect and glow; with no effect they are a dull pale stone.
        public Color GemColor => W.Effects.Count > 0 ? EffectColor[W.Effects[0].type] : new Color(0.72f, 0.78f, 0.85f);
        public Color? GemGlow => W.Effects.Count > 0 ? GemColor * 1.3f : (Color?)null;
        public Color EffectColorOf(int i) => EffectColor[W.Effects[i].type];
    }

    // Diamond-section blade along y: four flat faces per segment, width and sideways offset by height t (0 base, 1 tip).
    static Mesh Blade(float length, System.Func<float, float> width, System.Func<float, float> offset, float thickness, int segments = 12)
    {
        float widest = 0;
        for (int i = 0; i <= segments; i++) widest = Mathf.Max(widest, width(i / (float)segments));
        var m = new MeshBuilder();

        Vector3[] Ring(float t)
        {
            float x = offset(t), y = t * length, half = width(t) / 2, depth = thickness * width(t) / widest;
            return new[] { new Vector3(x - half, y, 0), new Vector3(x, y, depth), new Vector3(x + half, y, 0), new Vector3(x, y, -depth) };
        }

        for (int i = 0; i < segments; i++)
        {
            var below = Ring(i / (float)segments);
            var above = Ring((i + 1) / (float)segments);
            for (int c = 0; c < 4; c++)
            {
                int d = (c + 1) % 4;
                int n = m.Add(below[c]);
                m.Add(above[c]);
                m.Add(above[d]);
                m.Add(below[d]);
                m.Tri(n, n + 2, n + 1);
                m.Tri(n, n + 3, n + 2);
            }
        }
        return m.Build("Filo", true);
    }
}

using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Builds a sword's 3D model from code, from its numbers. No prefab models.
// The sword stands vertical: grip downwards from y=0, blade upwards.
public static class SwordModel
{
    const int Segments = 12;
    const float Thickness = 0.015f;

    static readonly Color[] MaterialColor =
    {
        new Color(0.45f, 0.45f, 0.47f), new Color(0.7f, 0.72f, 0.75f), new Color(0.92f, 0.92f, 0.95f),
        new Color(0.55f, 0.85f, 1f), new Color(1f, 0.65f, 0.25f), new Color(0.4f, 0.2f, 0.6f),
    };
    static readonly Color[] EffectColor =
    {
        new Color(1f, 0.35f, 0.1f), new Color(0.4f, 0.8f, 1f), new Color(1f, 0.95f, 0.3f), new Color(0.8f, 0.05f, 0.15f),
        new Color(1f, 0.2f, 0.6f), new Color(0.5f, 1f, 0.6f), new Color(0.8f, 0.8f, 0.8f), new Color(1f, 1f, 0.8f),
    };
    public static readonly Color[] RarityColor =
    {
        Color.white, new Color(0.3f, 1f, 0.3f), new Color(0.3f, 0.6f, 1f),
        new Color(0.75f, 0.35f, 1f), new Color(1f, 0.6f, 0.1f), new Color(1f, 0.25f, 0.25f),
    };

    public static GameObject Create(Sword s)
    {
        var root = new GameObject(DisplayText.SwordName(s));
        Color metal = MaterialColor[s.Material];

        var blade = Piece(PrimitiveType.Cube, root, "Filo", Vector3.zero, Vector3.one, metal, 0.9f);
        blade.GetComponent<MeshFilter>().mesh = BladeMesh(s);

        PrimitiveType[] shapes = { PrimitiveType.Cube, PrimitiveType.Cylinder, PrimitiveType.Sphere };
        var guard = Piece(shapes[s.GuardShape], root, "Guarda", Vector3.zero,
            s.GuardShape == 1 ? new Vector3(0.04f, s.GuardWidth / 2, 0.04f) : new Vector3(s.GuardWidth, 0.035f, 0.05f), metal * 0.7f, 0.8f);
        if (s.GuardShape == 1) guard.transform.localRotation = Quaternion.Euler(0, 0, 90);

        Piece(PrimitiveType.Cylinder, root, "Mango", new Vector3(0, -s.GripLength / 2, 0),
            new Vector3(0.03f, s.GripLength / 2, 0.03f), new Color(0.3f, 0.18f, 0.1f), 0f);

        var pommel = Piece(shapes[s.PommelShape], root, "Pomo", new Vector3(0, -s.GripLength, 0),
            Vector3.one * s.PommelSize * (s.PommelShape == 1 ? 0.6f : 1f), metal * 0.7f, 0.8f);
        if (s.PommelShape == 0) pommel.transform.localRotation = Quaternion.Euler(45, 0, 45);
        if (s.PommelShape == 1) pommel.transform.localScale = new Vector3(s.PommelSize, s.PommelSize * 0.3f, s.PommelSize);

        // One glowing rune per effect, spread along the blade.
        for (int i = 0; i < s.Effects.Count; i++)
        {
            float t = (i + 1f) / (s.Effects.Count + 1) * (1 - s.Tip);
            var rune = Piece(PrimitiveType.Sphere, root, "Runa", new Vector3(Offset(s, t), t * s.BladeLength, 0),
                new Vector3(s.BladeWidth * 0.35f, s.BladeWidth * 0.35f, Thickness * 2.2f), EffectColor[s.Effects[i].type], 0f);
            var material = rune.GetComponent<Renderer>().material;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", EffectColor[s.Effects[i].type] * 3f);
        }
        return root;
    }

    static GameObject Piece(PrimitiveType shape, GameObject parent, string name, Vector3 position, Vector3 scale, Color color, float metallic)
    {
        var piece = GameObject.CreatePrimitive(shape);
        piece.name = name;
        Object.Destroy(piece.GetComponent<Collider>());
        piece.transform.SetParent(parent.transform, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = scale;
        var material = piece.GetComponent<Renderer>().material;
        material.color = color;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", metallic > 0 ? 0.8f : 0.2f);
        return piece;
    }

    // How far the blade shifts sideways at height t (0 base, 1 tip): gives the saber its curve.
    static float Offset(Sword s, float t) => s.Curve * t * t;

    static float Width(Sword s, float t)
    {
        float tipStart = 1 - s.Tip;
        return t < tipStart ? s.BladeWidth : s.BladeWidth * (1 - (t - tipStart) / s.Tip);
    }

    // Diamond-section blade: four flat faces per segment, tapering to the tip.
    static Mesh BladeMesh(Sword s)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        Vector3[] Ring(float t)
        {
            float x = Offset(s, t), y = t * s.BladeLength, half = Width(s, t) / 2, thickness = Thickness * Width(s, t) / s.BladeWidth;
            return new[] { new Vector3(x - half, y, 0), new Vector3(x, y, thickness), new Vector3(x + half, y, 0), new Vector3(x, y, -thickness) };
        }

        for (int i = 0; i < Segments; i++)
        {
            var below = Ring(i / (float)Segments);
            var above = Ring((i + 1) / (float)Segments);
            for (int c = 0; c < 4; c++)
            {
                int n = vertices.Count, d = (c + 1) % 4;
                vertices.AddRange(new[] { below[c], above[c], above[d], below[d] });
                triangles.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
            }
        }

        var mesh = new Mesh { name = "Filo" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

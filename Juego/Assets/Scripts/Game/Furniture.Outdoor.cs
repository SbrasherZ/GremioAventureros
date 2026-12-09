using UnityEngine;
using static ProceduralMesh;

// Outdoor pieces added with the materials rule (author, 2026-12-07). Origin on the ground, front towards -z.
public static partial class Furniture
{
    // A small stone well (author: «un pozo más pequeño»): a ring of stone with a coping, and either a little roof with a
    // winch or an iron arch with a pulley; a bucket waits on the rim.
    static void SmallWell(FurnitureKit k)
    {
        var s = k.S;
        float r = k.Range(0.5f, 0.6f), h = k.Range(0.65f, 0.75f);
        bool roofed = k.Chance(0.55f);
        int sides = k.Pick(10, 12, 14);
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(r + 0.04f, 0), V(r, 0.08f), V(r, h - 0.06f), V(r + 0.05f, h - 0.04f), V(r + 0.05f, h), V(r - 0.14f, h), V(r - 0.14f, 0.2f) }, sides)), Vector3.zero);
        k.Shape(Plain(new Color(0.06f, 0.08f, 0.09f), 0, 0.8f), k.Temp(Lathe(new[] { V(r - 0.14f, 0.35f), V(r - 0.14f, 0.36f) }, sides)), Vector3.zero); // dark water
        float postX = r + 0.02f;
        if (roofed)
        {
            float top = k.Range(1.55f, 1.75f);
            foreach (float x in new[] { -postX, postX }) k.Box(s.DarkWood, new Vector3(x, top / 2, 0), new Vector3(0.1f, top, 0.1f));
            k.Rod(s.Wood, new Vector3(-postX - 0.06f, top - 0.45f, 0), new Vector3(postX + 0.06f, top - 0.45f, 0), 0.045f); // winch drum
            k.Box(s.Wood, new Vector3(postX + 0.09f, top - 0.55f, 0), new Vector3(0.03f, 0.22f, 0.03f));                 // crank
            foreach (float side in new[] { -1f, 1f })
                k.Box(s.Roof, new Vector3(0, top + 0.12f, side * 0.3f), new Vector3(2 * postX + 0.4f, 0.05f, 0.75f), new Vector3(side * 34, 0, 0));
            k.Beam(Tinted(Linen, Weave, 0.2f, 0.05f), new Vector3(0.12f, top - 0.45f, 0), new Vector3(0.12f, h + 0.25f, 0), 0.012f, 0.012f);
            WellBucket(k, new Vector3(0.12f, h + 0.05f, 0));
        }
        else
        {
            float top = k.Range(1.35f, 1.5f);
            var arch = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.PI * i / 12;
                arch.Add(new Vector3(-postX * Mathf.Cos(a), h + (top - h) * Mathf.Sin(a), 0));
            }
            k.Shape(s.Metal, k.Temp(Tube(arch, 0.022f, 0.022f, 6)), Vector3.zero);
            k.Shape(s.Metal, k.Temp(Ring(0.07f, 0.012f, 14)), new Vector3(0, top - 0.09f, 0), new Vector3(0, 90, 0)); // pulley
            k.Beam(Tinted(Linen, Weave, 0.2f, 0.05f), new Vector3(0, top - 0.16f, 0), new Vector3(0, h + 0.3f, 0), 0.012f, 0.012f);
            WellBucket(k, new Vector3(0, h + 0.1f, 0));
        }
        WellBucket(k, new Vector3(r * 0.7f, h, -r * 0.55f)); // a spare one on the rim
    }

    static void WellBucket(FurnitureKit k, Vector3 at)
    {
        k.Shape(k.S.Wood, k.Temp(Lathe(new[] { V(0.1f, 0), V(0.12f, 0.2f), V(0.106f, 0.2f), V(0.088f, 0.03f), V(0, 0.03f) }, 10)), at); // open: wall folds inside to a floor
        foreach (float y in new[] { 0.04f, 0.16f }) k.Shape(k.S.Metal, k.Temp(Lathe(new[] { V(0.104f + y * 0.1f, y), V(0.104f + y * 0.1f, y + 0.02f) }, 10)), at);
    }
}

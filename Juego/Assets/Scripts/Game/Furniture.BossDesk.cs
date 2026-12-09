using UnityEngine;
using static ProceduralMesh;

// The Boss's executive desk (author, 2026-12-07: «tiene que ser un escritorio tipo Ejecutivo, con planos, libros y cosas tipo
// isekai, grande; pluma y un libro de cuentas justo delante; hojas en pila parecidas a contratos; imponente»).
// Centred on the origin, length along x; the Boss sits at +z facing -z, visitors at -z.
public static partial class Furniture
{
    const float DeskHeight = 0.78f, DeskTop = 0.06f;
    const float DeskKneeWidth = 0.95f; // m of open knee room between the drawer pedestals, on the Boss's side

    static void BossDesk(FurnitureKit k)
    {
        var s = k.S;
        float l = k.Range(2.3f, 2.5f), d = k.Range(1.05f, 1.15f), h = DeskHeight, top = h - DeskTop;
        float pw = (l - DeskKneeWidth) / 2 - 0.04f; // pedestal width
        var leather = Tinted(Leather * 0.8f, Hide, 0.4f, 0.35f);

        // Two drawer pedestals on a plinth: drawers face the Boss, carved panels face the visitors.
        foreach (float side in new[] { -1f, 1f })
        {
            float cx = side * (l / 2 - 0.04f - pw / 2);
            k.Box(s.DarkWood, new Vector3(cx, 0.05f, 0), new Vector3(pw + 0.04f, 0.1f, d - 0.04f));
            k.Box(s.Wood, new Vector3(cx, (0.1f + top) / 2, 0), new Vector3(pw, top - 0.1f, d - 0.1f));
            for (int i = 0; i < 3; i++)
            {
                float y0 = 0.14f + i * (top - 0.16f) / 3, dh = (top - 0.16f) / 3 - 0.02f;
                k.Box(s.DarkWood, new Vector3(cx, y0 + dh / 2, d / 2 - 0.045f), new Vector3(pw - 0.06f, dh, 0.02f));
                k.Box(s.Metal, new Vector3(cx, y0 + dh * 0.6f, d / 2 - 0.03f), new Vector3(0.12f, 0.018f, 0.02f));
            }
            k.Box(s.DarkWood, new Vector3(cx, (0.1f + top) / 2, -d / 2 + 0.045f), new Vector3(pw - 0.06f, top - 0.2f, 0.02f));
            Carving(k, new Vector3(cx, top - 0.09f, -d / 2 + 0.03f), pw - 0.12f, 0.05f);
            foreach (float x in new[] { cx - pw / 2, cx + pw / 2 }) // corner pilasters
                foreach (float z in new[] { -d / 2 + 0.05f, d / 2 - 0.05f })
                    k.Box(s.DarkWood, new Vector3(x, (0.1f + top) / 2, z), new Vector3(0.06f, top - 0.1f, 0.06f));
        }

        // Modesty panel towards the visitors, carved, with the guild's emblem in the middle.
        float panelZ = -d / 2 + 0.06f, panelBottom = 0.16f;
        k.Box(s.Wood, new Vector3(0, (panelBottom + top) / 2, panelZ), new Vector3(DeskKneeWidth + 0.08f, top - panelBottom, 0.04f));
        k.Box(s.DarkWood, new Vector3(0, panelBottom + 0.02f, panelZ - 0.01f), new Vector3(DeskKneeWidth + 0.1f, 0.04f, 0.05f));
        Carving(k, new Vector3(0, top - 0.06f, panelZ - 0.025f), DeskKneeWidth - 0.1f, 0.05f);
        Emblem(k, new Vector3(0, (panelBottom + top) / 2 - 0.02f, panelZ - 0.03f), 0.24f);

        // Top: thick moulded slab and a leather writing field with a gilt border.
        k.Box(s.DarkWood, new Vector3(0, top + 0.012f, 0), new Vector3(l + 0.06f, 0.024f, d + 0.06f));
        k.Box(s.DarkWood, new Vector3(0, h - 0.018f, 0), new Vector3(l, 0.036f, d));
        k.Box(leather, new Vector3(0, h + 0.002f, 0.06f), new Vector3(l * 0.55f, 0.004f, d * 0.6f));
        k.Push(new Vector3(0, h - 0.0085f, 0.06f), 0);
        Frame(k, s.Trim, l * 0.55f, d * 0.6f, 0.012f);
        k.Pop();
        if (s.Studded)
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    k.Ball(s.Metal, new Vector3(x * (l / 2 + 0.01f), h - 0.02f, z * (d / 2 + 0.01f)), Vector3.one * 0.04f);

        DeskThings(k, l, d, h);
    }

    // What lies on the desk, seen by the Boss: the ledger and quill right in front, contracts piled at the right hand, plans and
    // a map at the left, books at the far corners, a mana orb, rank plates and the guild's approval seal.
    static void DeskThings(FurnitureKit k, float l, float d, float h)
    {
        var s = k.S;
        // The Boss faces -z, so their right hand is at -x.
        Ledger(k, new Vector3(0, h + 0.004f, 0.2f), k.Range(-6f, 6f));
        Inkwell(k, new Vector3(-0.3f, h, 0.24f));

        // Contracts: two piles of sheets, the top one sealed in wax.
        for (int p = 0; p < 2; p++)
        {
            var at = new Vector3(-0.55f - p * 0.28f, h, 0.18f + p * 0.05f);
            int sheets = k.Int(8, 16);
            for (int i = 0; i < sheets; i++)
                k.Box(PaperOf(k.Int(0, 3)), at + Up * (0.002f + i * 0.004f), new Vector3(0.21f, 0.0035f, 0.29f), new Vector3(0, k.Range(-7f, 7f), 0));
            var topSheet = at + Up * (sheets * 0.004f + 0.002f);
            for (int r = 0; r < 4; r++)
                k.Box(s.Ink, topSheet + new Vector3(k.Range(-0.02f, 0.02f), 0.0005f, 0.09f - r * 0.035f), new Vector3(k.Range(0.1f, 0.15f), 0.001f, 0.006f));
            k.Shape(Plain(Wax, 0, 0.6f), k.Temp(Lathe(new[] { V(0.024f, 0), V(0.024f, 0.004f), V(0.016f, 0.007f) }, 12)), topSheet + new Vector3(0.04f, 0, -0.1f));
        }

        // Plans: a map spread under two paperweights, and rolled plans in a holder.
        var map = new Vector3(0.62f, h + 0.003f, 0.12f);
        k.Box(PaperOf(1), map, new Vector3(0.5f, 0.003f, 0.38f), new Vector3(0, k.Range(-8f, 8f), 0));
        k.Push(map + Up * 0.0025f, k.Range(-8f, 8f));
        for (int i = 0; i < 7; i++)
            k.Box(s.Ink, new Vector3(k.Range(-0.2f, 0.2f), 0, k.Range(-0.15f, 0.15f)), new Vector3(k.Range(0.06f, 0.18f), 0.001f, 0.005f), new Vector3(0, k.Range(0, 180f), 0));
        for (int i = 0; i < 4; i++) // marks on the map: towns, dungeons
            k.Shape(Plain(BookColors[k.Int(0, 2)], 0, 0.4f), k.Temp(Lathe(new[] { V(0.012f, 0), V(0.012f, 0.002f) }, 8)), new Vector3(k.Range(-0.2f, 0.2f), 0, k.Range(-0.14f, 0.14f)));
        k.Pop();
        foreach (float x in new[] { -0.24f, 0.24f })
            k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.03f, 0), V(0.03f, 0.02f), V(0.012f, 0.035f), V(0.016f, 0.05f), V(0, 0.055f) }, 10)), map + new Vector3(x, 0, -0.16f));
        var holder = new Vector3(0.95f, h, -0.3f);
        k.Shape(s.DarkWood, k.Temp(Lathe(new[] { V(0.08f, 0), V(0.085f, 0.18f), V(0.075f, 0.19f), V(0.07f, 0.01f) }, 14)), holder);
        int rolls = k.Int(4, 6);
        for (int i = 0; i < rolls; i++)
        {
            float a = i * 2 * Mathf.PI / rolls;
            var foot = holder + new Vector3(Mathf.Cos(a) * 0.035f, 0.01f, Mathf.Sin(a) * 0.035f);
            k.Rod(PaperOf(k.Int(0, 3)), foot, foot + new Vector3(Mathf.Cos(a) * 0.05f, k.Range(0.32f, 0.42f), Mathf.Sin(a) * 0.05f), 0.02f);
        }

        // Books: a pile lying flat at the left and a row standing between bookends at the far right.
        var pile = new Vector3(0.98f, h, 0f);
        int lying = k.Int(3, 5);
        float y = 0f;
        for (int i = 0; i < lying; i++)
        {
            float bh = k.Range(0.035f, 0.06f);
            k.Box(Book(k.Int(0, BookColors.Length - 1)), pile + Up * (y + bh / 2), new Vector3(k.Range(0.17f, 0.21f), bh, k.Range(0.22f, 0.26f)), new Vector3(0, k.Range(-12f, 12f), 0));
            y += bh;
        }
        float row = -1.08f;
        k.Box(s.Metal, new Vector3(row - 0.01f, h + 0.09f, -0.3f), new Vector3(0.015f, 0.18f, 0.14f));
        int standing = k.Int(5, 8);
        for (int i = 0; i < standing; i++)
        {
            float bw = k.Range(0.03f, 0.055f), bh = k.Range(0.2f, 0.27f);
            row += bw / 2 + 0.002f;
            k.Box(Book(k.Int(0, BookColors.Length - 1)), new Vector3(row, h + bh / 2, -0.3f), new Vector3(bw, bh, k.Range(0.15f, 0.19f)));
            k.Box(s.Trim, new Vector3(row, h + bh * 0.82f, -0.21f), new Vector3(bw + 0.002f, 0.012f, 0.004f));
            row += bw / 2;
        }
        k.Box(s.Metal, new Vector3(row + 0.012f, h + 0.09f, -0.3f), new Vector3(0.015f, 0.18f, 0.14f));

        // Isekai things: a mana orb on a claw stand, the guild's rank plates and the approval seal.
        var orbColor = CrystalColors[k.Int(0, CrystalColors.Length - 1)];
        var orb = new Vector3(-0.35f, h, -0.3f);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.07f, 0), V(0.07f, 0.015f), V(0.03f, 0.03f), V(0.025f, 0.07f), V(0.05f, 0.09f) }, 12)), orb);
        k.Ball(Glow(orbColor, 1.5f), orb + Up * 0.15f, Vector3.one * 0.13f);
        k.Shape(Glow(orbColor, 1.1f), k.Temp(Ring(0.1f, 0.004f, 24)), orb + Up * 0.15f, new Vector3(70, k.Range(0, 180f), 0));
        k.Light(orb + Up * 0.15f, orbColor, 2.5f, 0.8f);

        Color[] ranks = { new Color(0.72f, 0.45f, 0.25f), new Color(0.78f, 0.8f, 0.84f), new Color(0.95f, 0.78f, 0.3f), new Color(0.6f, 0.85f, 0.95f) };
        for (int i = 0; i < ranks.Length; i++) // copper, silver, gold, mithril
            k.Box(Plain(ranks[i], 0.8f, 0.6f), new Vector3(0.25f + i * 0.07f, h + 0.003f, -0.18f), new Vector3(0.05f, 0.005f, 0.08f), new Vector3(0, k.Range(-10f, 10f), 0));

        var seal = new Vector3(0.3f, h, 0.4f);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.035f, 0), V(0.035f, 0.02f), V(0.012f, 0.03f), V(0.012f, 0.08f) }, 12)), seal);
        k.Ball(s.DarkWood, seal + Up * 0.1f, new Vector3(0.045f, 0.05f, 0.045f));
        k.Shape(Plain(Wax, 0, 0.5f), k.Temp(Lathe(new[] { V(0.04f, 0), V(0.04f, 0.012f) }, 12)), seal + new Vector3(0.08f, 0, 0.02f)); // ink pad

        // A candlestick at the near left corner for late accounts.
        var candle = new Vector3(1.05f, h, 0.38f);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.06f, 0), V(0.06f, 0.01f), V(0.015f, 0.02f), V(0.012f, 0.14f), V(0.03f, 0.15f), V(0.03f, 0.16f) }, 12)), candle);
        Candle(k, candle + Up * 0.16f, k.Range(0.08f, 0.14f));
    }

    // An open account book: leather cover, two pages in ruled columns of figures.
    static void Ledger(FurnitureKit k, Vector3 at, float yaw)
    {
        var s = k.S;
        k.Push(at, yaw);
        k.Box(Tinted(Leather, Hide, 0.4f, 0.35f), Vector3.zero, new Vector3(0.5f, 0.008f, 0.34f));
        foreach (float side in new[] { -1f, 1f })
        {
            k.Box(PaperOf(0), new Vector3(side * 0.12f, 0.012f, 0), new Vector3(0.23f, 0.016f, 0.31f), new Vector3(0, 0, side * -3f));
            for (int r = 0; r < 9; r++)
            {
                float z = 0.12f - r * 0.028f;
                k.Box(s.Ink, new Vector3(side * 0.09f, 0.0215f, z), new Vector3(k.Range(0.07f, 0.13f), 0.001f, 0.004f));
                k.Box(s.Ink, new Vector3(side * 0.2f, 0.0215f, z), new Vector3(0.04f, 0.001f, 0.004f)); // the figures column
            }
        }
        k.Box(Plain(Wax, 0, 0.4f), new Vector3(0.02f, 0.021f, 0.1f), new Vector3(0.012f, 0.001f, 0.2f)); // ribbon bookmark
        k.Pop();
    }

    // Inkwell with a quill standing in it.
    static void Inkwell(FurnitureKit k, Vector3 at)
    {
        var s = k.S;
        k.Shape(Plain(GlassColors[3] * 0.5f, 0, 0.85f), k.Temp(Lathe(new[] { V(0.04f, 0), V(0.045f, 0.03f), V(0.02f, 0.05f), V(0.022f, 0.06f) }, 12)), at);
        k.Shape(s.Ink, k.Temp(Lathe(new[] { V(0.018f, 0.055f), V(0.018f, 0.058f) }, 10)), at);
        var tip = at + Up * 0.03f;
        var end = tip + new Vector3(0.08f, 0.25f, 0.06f);
        k.Rod(Plain(new Color(0.92f, 0.9f, 0.84f), 0, 0.3f), tip, end, 0.003f);
        var mid = Vector3.Lerp(tip, end, 0.62f);
        k.Shape(Plain(new Color(0.96f, 0.95f, 0.9f), 0, 0.25f), k.Temp(Lathe(new[] { V(0, -0.1f), V(0.018f, -0.05f), V(0.014f, 0.05f), V(0, 0.1f) }, 6)), mid,
            Quaternion.FromToRotation(Up, end - tip).eulerAngles, 1f);
    }
}

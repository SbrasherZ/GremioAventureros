using AdventurersGuild.Core;
using UnityEngine;

// The errands' highway bandits (FALLOS 2026-12-07 #22): worn civil clothes and a face cloth instead of their class's kit.
// Two looks by seed: A, a bandana over nose and mouth (sometimes the hood up); B, hood and mask, darker.
// Pieces and dyes are herramientas/blender/bandido.py's, same lists and order (its sheets show these colours). A dye is the
// material's _BaseColor: it multiplies the piece's base map, so a dark map (the trousers) takes a ratio over 1.
public static class BanditClothes
{
    const int MaskOneIn = 2;            // one bandit in two wears the hood and mask (look B)
    const int HoodOneIn = 3;            // look A: one in three with the hood up (bandido.py HOOD_ONE_IN)
    const int FemaleBootVariants = 8;   // cuero_botas_comun_s0..s7 keep their own leather, undyed
    // Own streams for sex and look: with the bare seed, its parity and the first draw went together (every woman A, every man B).
    const int SexSalt = 0x5E7B, LookSalt = 0x1D0B;
    public const string Hood = "bandido_capucha", Bandana = "bandido_panuelo", Mask = "bandido_mascara";
    const string TunicMaterial = "ropa_tunica_trabajo", TrousersMaterial = "uniforme_pantalon";

    static readonly Color[] TunicA = { C(0.55f, 0.45f, 0.33f), C(0.46f, 0.47f, 0.36f), C(0.42f, 0.41f, 0.40f), C(0.56f, 0.38f, 0.29f), C(0.66f, 0.60f, 0.48f), C(0.37f, 0.41f, 0.44f) };
    static readonly Color[] TunicB = { C(0.26f, 0.25f, 0.24f), C(0.30f, 0.26f, 0.21f), C(0.22f, 0.24f, 0.22f), C(0.34f, 0.31f, 0.28f) };
    static readonly Color[] TrousersA = { C(1.9f, 1.3f, 0.8f), C(1.5f, 1.45f, 1.35f), C(1.7f, 1.6f, 1.0f), C(1.2f, 1.1f, 1.0f) };
    static readonly Color[] TrousersB = { C(1.0f, 1.0f, 1.0f), C(1.3f, 1.1f, 0.85f), C(1.1f, 1.1f, 1.05f) };
    static readonly Color[] BandanaDyes = { C(0.55f, 0.14f, 0.11f), C(0.16f, 0.16f, 0.17f), C(0.50f, 0.37f, 0.24f), C(0.30f, 0.37f, 0.26f), C(0.31f, 0.35f, 0.47f), C(0.62f, 0.55f, 0.44f) };
    static readonly Color[] MaskDyes = { C(0.10f, 0.10f, 0.11f), C(0.20f, 0.17f, 0.14f), C(0.30f, 0.08f, 0.07f), C(0.17f, 0.19f, 0.17f) };
    static readonly Color[] HoodA = { C(0.40f, 0.34f, 0.26f), C(0.24f, 0.24f, 0.26f), C(0.34f, 0.36f, 0.28f), C(0.46f, 0.42f, 0.36f) };
    static readonly Color[] HoodB = { C(0.13f, 0.13f, 0.14f), C(0.22f, 0.19f, 0.16f), C(0.16f, 0.18f, 0.16f) };

    static Color C(float r, float g, float b) => new Color(r, g, b);
    static Color Pick(System.Random r, Color[] list) => list[r.Next(list.Length)];

    public static Gender SexOf(int seed) => new System.Random(seed ^ SexSalt).Next(2) == 0 ? Gender.Female : Gender.Male;

    // The 3D civil pieces (HeavyArmour civil names) and the dyes (material name prefix, colour) of one bandit.
    public static (string[] Pieces, (string Material, Color Dye)[] Dyes) For(int seed, bool female)
    {
        var r = new System.Random(seed ^ LookSalt);
        r.Next(); // the first draw of nearby seeds runs together
        bool masked = r.Next(MaskOneIn) == 0;
        bool hooded = masked || r.Next(HoodOneIn) == 0;
        string boots = female ? "cuero_botas_comun_s" + r.Next(FemaleBootVariants) : "cuero_botas";
        var pieces = new System.Collections.Generic.List<string>
            { "tunica_trabajo", female ? "pantalon_corto" : "uniforme_pantalon", boots, masked ? Mask : Bandana };
        if (hooded) pieces.Add(Hood);
        var dyes = new System.Collections.Generic.List<(string, Color)>
        {
            (TunicMaterial, Pick(r, masked ? TunicB : TunicA)),
            (TrousersMaterial, Pick(r, masked ? TrousersB : TrousersA)),
            (masked ? Mask : Bandana, Pick(r, masked ? MaskDyes : BandanaDyes)),
        };
        if (hooded) dyes.Add((Hood, Pick(r, masked ? HoodB : HoodA)));
        return (pieces.ToArray(), dyes.ToArray());
    }
}

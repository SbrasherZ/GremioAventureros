using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The woman's plates "del Caballero" (herramientas/blender/placas_caballero.py): one piece per slot, worn as the kit (PieceFilter);
// one mesh for every rarity, its metal, leather and cloth by material. The skirt is a civil garment (GarmentStyles.KnightSkirt).
public sealed partial class HeavyArmour
{
    public const string KnightHelm = "placas_yelmo_caballero", KnightTop = "placas_pecho_caballero", KnightGloves = "placas_guanteletes_caballero",
        KnightLegs = "placas_piernas_caballero", KnightBoots = "placas_botas_caballero", KnightSkirtPiece = "placas_falda_caballero";
    static readonly string[] KnightPieceNames = { KnightTop, KnightGloves, KnightLegs, KnightBoots, KnightHelm };
    const float KnightSole = 0.0125f;          // m the shoes' soles reach under the foot
    const float KnightSkirtReach = 0.18f;      // m its free hem swings (the front is half free: Blender's libre)
    const float KnightSkirtReachPower = 1.5f, KnightSkirtPlatesPower = 6f; // under the tassets only its tail (libre 1) moves: in front the legs' capsules pushed it out over them
    const int KnightSeedMix = 0x3B9ACA07;      // neighbouring seeds drew the same cloth

    // The plates women wore before, for the tests and pictures that are about them.
    public static bool OldWomanPlates;

    static bool IsKnight(string piece) => piece.StartsWith("placas_", StringComparison.Ordinal);
    public static bool IsHelmetPiece(string piece) => piece == HelmetPiece || piece.StartsWith(KnightHelm, StringComparison.Ordinal);

    // ---------- Colours ----------

    // By rarity (sRGB; placas_caballero.py LOOKS, the author's of 2026-11-30): iron, steel with brass edges, mithril with ornaments,
    // black and gold with wings, and the same in moon metal and adamantite with a glow in the ornaments.
    readonly struct KnightLook
    {
        public readonly Color Steel, Edge, Bronze, Ink, Adorn, Leather, Hem, Glow;
        public readonly float Smooth;
        public KnightLook(Color steel, Color edge, Color bronze, Color ink, Color adorn, Color leather, Color hem, float smooth, Color glow = default)
        {
            (Steel, Edge, Bronze, Ink, Adorn, Leather, Hem, Smooth, Glow) = (steel, edge, bronze, ink, adorn, leather, hem, smooth, glow);
        }
    }
    static readonly Color KnightGold = new Color(0.80f, 0.58f, 0.22f), KnightBrass = new Color(0.72f, 0.54f, 0.26f), KnightMoon = new Color(0.93f, 0.95f, 0.98f),
        KnightBrown = new Color(0.22f, 0.135f, 0.080f), KnightBlack = new Color(0.075f, 0.060f, 0.058f), KnightGoldThread = new Color(0.62f, 0.45f, 0.18f);
    static readonly KnightLook[] KnightLooks =
    {
        new KnightLook(new Color(0.62f, 0.64f, 0.68f), new Color(0.80f, 0.82f, 0.86f), new Color(0.36f, 0.34f, 0.31f), new Color(0.19f, 0.19f, 0.20f), default, KnightBrown, new Color(0.46f, 0.43f, 0.36f), 1f),
        new KnightLook(new Color(0.74f, 0.76f, 0.79f), KnightBrass, KnightBrass, KnightBrass, default, KnightBrown, new Color(0.50f, 0.46f, 0.36f), 1.06f),
        new KnightLook(new Color(0.72f, 0.82f, 0.95f), new Color(0.95f, 0.97f, 1f), KnightMoon, new Color(0.95f, 0.97f, 1f), new Color(0.95f, 0.97f, 1f), new Color(0.11f, 0.13f, 0.19f), new Color(0.62f, 0.66f, 0.72f), 1.12f),
        new KnightLook(new Color(0.150f, 0.165f, 0.215f), new Color(0.78f, 0.57f, 0.22f), KnightGold, KnightGold, KnightGold, KnightBlack, KnightGoldThread, 1.06f),
        new KnightLook(new Color(0.180f, 0.205f, 0.290f), KnightMoon, KnightMoon, KnightMoon, KnightMoon, KnightBlack, new Color(0.66f, 0.70f, 0.78f), 1.12f, new Color(0.30f, 0.42f, 0.60f)),
        new KnightLook(new Color(0.230f, 0.130f, 0.330f), KnightGold, KnightGold, KnightGold, new Color(0.95f, 0.45f, 1f), KnightBlack, KnightGoldThread, 1.12f, new Color(0.75f, 0.12f, 0.85f)),
    };
    const float KnightDark = 0.30f;       // vents and slits: this much of the steel
    const float KnightEdgeSmooth = 1.06f; // rolled edges and ornaments are polished
    const float KnightMapGrey = 0.73f;    // the base maps' grey
    const float KnightMailDark = 0.55f;   // of the mail's own map, Epic and up
    // Seed: the padding, and the skirt's cloth.
    static readonly Color[] KnightPads = { new Color(0.085f, 0.085f, 0.095f), new Color(0.16f, 0.055f, 0.060f), new Color(0.060f, 0.085f, 0.155f), new Color(0.095f, 0.105f, 0.070f) };
    static readonly Color[] KnightSkirts = { new Color(0.065f, 0.135f, 0.330f), new Color(0.300f, 0.040f, 0.060f), new Color(0.058f, 0.182f, 0.132f), new Color(0.124f, 0.115f, 0.148f) };

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    static readonly Dictionary<(Material imported, Rarity rarity, int cloth), Material> KnightMaterials = new Dictionary<(Material, Rarity, int), Material>();
    readonly List<(SkinnedMeshRenderer smr, Material[] imported)> knight = new List<(SkinnedMeshRenderer, Material[])>();

    public static int KnightClothOf(int seed) => seed == 0 ? 0 : new System.Random(unchecked(seed * KnightSeedMix)).Next(KnightPads.Length);

    // The ornaments are the last submeshes: a renderer draws as many as it has materials.
    static bool KnightHidden(string material, Rarity rarity) => material.Contains("_ala") ? rarity < Rarity.Epic : material.Contains("_adorno") && rarity < Rarity.Rare;

    static Material KnightMaterial(Material m, Rarity rarity, int cloth)
    {
        if (KnightMaterials.TryGetValue((m, rarity, cloth), out var dyed) && dyed != null) return dyed; // (statics outlive play sessions, materials do not)
        var look = KnightLooks[(int)rarity];
        string n = m.name;
        dyed = new Material(m) { name = n };
        void Tint(Color c) => dyed.SetColor(BaseColorId, new Color(c.r / KnightMapGrey, c.g / KnightMapGrey, c.b / KnightMapGrey, 1f));
        void Metal(Color c, float smooth)
        {
            Tint(c);
            dyed.SetFloat(SmoothnessId, look.Smooth * smooth);
        }
        bool adorn = n.Contains("_adorno");
        if (n.Contains("malla")) dyed.SetColor(BaseColorId, rarity < Rarity.Epic ? Color.white : new Color(KnightMailDark, KnightMailDark, KnightMailDark));
        else if (n.Contains("cuero")) Tint(look.Leather * (n.Contains("ribete") ? 0.5f : 1f));
        else if (n.Contains("lienzo_ribete")) Tint(look.Hem);
        else if (n.Contains("lienzo")) Tint(KnightPads[cloth]);
        else if (n.Contains("tela")) Tint(KnightSkirts[cloth]);
        else if (adorn) Metal(look.Adorn, KnightEdgeSmooth);
        else if (n.Contains("tinta")) Metal(look.Ink, KnightEdgeSmooth);
        else if (n.Contains("borde")) Metal(look.Edge, KnightEdgeSmooth);
        else if (n.Contains("hebilla") || n.Contains("bronce")) Metal(look.Bronze, 1f);
        else if (n.Contains("oscuro")) Metal(look.Steel * KnightDark, 1f);
        else Metal(look.Steel, 1f);
        if (adorn && look.Glow.maxColorComponent > 0f)
        {
            dyed.SetColor(EmissionColorId, look.Glow);
            dyed.EnableKeyword("_EMISSION");
            dyed.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return KnightMaterials[(m, rarity, cloth)] = dyed;
    }

    void DyeKnight(string piece, Rarity rarity, int seed)
    {
        int cloth = KnightClothOf(seed);
        foreach (var (smr, imported) in knight)
        {
            if (smr == null || !smr.name.StartsWith(piece, StringComparison.Ordinal)) continue;
            var shown = Array.FindAll(imported, m => m != null && !KnightHidden(m.name, rarity));
            smr.sharedMaterials = Array.ConvertAll(shown, m => KnightMaterial(m, rarity, cloth));
        }
    }

    // Each worn piece in its seed's cloth. This model is the Common one and rarity never recolours (author, 2026-12-01). After Equip.
    // shortcut: the other rarities wear it too until their own models are made.
    public void DyeKnight(IEnumerable<GearItem> worn)
    {
        foreach (var item in worn)
            if (item != null && item.Kind == GearKind.Armour && item.Weight == Armour.Plate && KnightPieceOf(item.Slot) is string piece) DyeKnight(piece, Rarity.Common, item.Seed);
    }

    public void DyeKnightSkirt(int seed) => DyeKnight(KnightSkirtPiece, Rarity.Common, seed);

    static string KnightPieceOf(GearSlot slot) => slot switch
    {
        GearSlot.Head => KnightHelm,
        GearSlot.Chest => KnightTop,
        GearSlot.Hands => KnightGloves,
        GearSlot.Legs => KnightLegs,
        GearSlot.Feet => KnightBoots,
        _ => null,
    };

    // ---------- Arms over the plates ----------

    const float HipsOutPlates = 3f, HipsOutWide = 6f, HipsOutHeavy = 8f; // degrees: the gauntlets' bells ran into the hips' tassets

    // Degrees the hanging arms open further: plates on the legs, and the body's own wide hips or weight under them.
    public float HipsOut
    {
        get
        {
            if (!renderers.Exists(r => r != null && r.name.StartsWith(KnightLegs, StringComparison.Ordinal))) return 0f;
            float Key(string name)
            {
                int i = body.SkinRenderer.sharedMesh.GetBlendShapeIndex(name);
                return i < 0 ? 0f : Mathf.Clamp01(body.SkinRenderer.GetBlendShapeWeight(i) / BlendShapeFull);
            }
            return HipsOutPlates + HipsOutWide * Key("Hips_Wide") + HipsOutHeavy * Key("Weight_Heavy");
        }
    }

    // ---------- The skin under it (CoverSkin) ----------

    static readonly Vector4 CoverKnightTorso = new Vector4(1.06f, 1.36f, 0f, 0.20f), CoverKnightArms = new Vector4(1.20f, 1.50f, 0.17f, 0.42f),
        CoverKnightHands = new Vector4(1.20f, 1.50f, 0.415f, 1.0f), CoverKnightBreeches = new Vector4(0.83f, 1.06f, 0f, 0.30f),
        CoverKnightHose = new Vector4(0.475f, 0.672f, 0f, 0.30f), CoverKnightBoots = new Vector4(0.12f, 0.495f, 0f, 0.30f);

    static Vector4[] CoverOf(string piece) => piece switch
    {
        KnightTop => new[] { CoverKnightTorso, CoverKnightArms },
        KnightGloves => new[] { CoverKnightHands },
        KnightLegs => new[] { CoverKnightBreeches, CoverKnightHose },
        KnightBoots => new[] { CoverKnightBoots },
        _ => Array.Empty<Vector4>(),
    };

    // The shader holds four: those that match on one axis and overlap along the other are one.
    static void MergeCovers(List<Vector4> c)
    {
        for (int i = 0; i < c.Count; i++)
            for (int k = c.Count - 1; k > i; k--)
            {
                Vector4 a = c[i], b = c[k];
                bool sides = a.z == b.z && a.w == b.w && a.x <= b.y && b.x <= a.y, heights = a.x == b.x && a.y == b.y && a.z <= b.w && b.z <= a.w;
                if (!sides && !heights) continue;
                c[i] = new Vector4(Mathf.Min(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Min(a.z, b.z), Mathf.Max(a.w, b.w));
                c.RemoveAt(k);
            }
    }
}

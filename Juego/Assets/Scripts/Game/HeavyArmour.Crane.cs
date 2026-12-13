using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The brawler's cloth set "de la Grulla" (herramientas/blender/luchador_grulla.py; his, luchador_comun_m.py), worn piece by piece over the civil clothes
// as the leather sets are; what hangs is its own mesh of the piece's file (CraneCloth), on Cloth. Dyed by seed and rarity.
public sealed partial class HeavyArmour
{
    const string CraneTop = "luchador_pecho_", CraneWraps = "luchador_vendas_", CraneLegs = "luchador_piernas_", CraneSandals = "luchador_sandalias_";
    const string CraneSet = "grulla", CraneRareSet = "rara", CraneHanging = "_tela_";
    const float CraneSole = 0.0125f;       // m the sandals' soles reach under the foot
    const float CraneSkirtReach = 0.05f;   // the jacket's 7-10 cm skirt swings this far at its hem (m)
    const float CraneSashReach = 0.18f;    // the sash's 37-44 cm ends: with 0.25 a running knee threw them over the chest
    const float CraneSashReachPower = 1.5f;

    static bool IsCraneTop(string piece) => piece.StartsWith(CraneTop, StringComparison.Ordinal);
    static bool IsCraneLegs(string piece) => piece.StartsWith(CraneLegs, StringComparison.Ordinal);
    public static bool IsCraneRare(string piece) => piece != null && piece.StartsWith("luchador_", StringComparison.Ordinal) && piece.Contains(CraneRareSet);
    static bool IsCraneCloth(string renderer) => renderer.StartsWith("luchador_", StringComparison.Ordinal) && renderer.Contains(CraneHanging) && !IsCraneRare(renderer);

    // The model of a cloth piece on a brawler (the name under Resources/Armaduras without its sex), or null when it has none. His
    // jacket and trousers come in eight cuts by the item's seed (luchador_comun_m.py LOOKS: luchador_{pecho,piernas}_grulla_s<k>_m),
    // his wraps and sandals in one; the palette is the seed's (CranePaletteOf), as hers.
    // shortcut: every rarity wears the Common model, in the same cloth, until its own is made.
    public static string CranePiece(GearItem piece, bool woman, AdventurerClass? cls)
    {
        if (cls != AdventurerClass.Brawler || piece == null || piece.Kind != GearKind.Armour || piece.Weight != Armour.Cloth) return null;
        string slot = piece.Slot switch
        {
            GearSlot.Chest => CraneTop,
            GearSlot.Hands => CraneWraps,
            GearSlot.Legs => CraneLegs,
            GearSlot.Feet => CraneSandals,
            _ => null,
        };
        if (slot == null) return null;
        if (piece.Rarity >= Rarity.Rare)
            return slot == CraneTop || slot == CraneLegs
                ? slot + CraneRareSet + CraneVariantTag + CraneManVariantOf(piece.Seed)
                : slot + CraneRareSet;
        return woman || slot == CraneWraps || slot == CraneSandals ? slot + CraneSet : slot + CraneSet + CraneVariantTag + CraneManVariantOf(piece.Seed);
    }

    const string CraneVariantTag = "_s";
    public const int CraneManVariantCount = 8;
    public static int CraneManVariantOf(int seed) => ((seed % CraneManVariantCount) + CraneManVariantCount) % CraneManVariantCount;
    static bool IsCraneMan(string piece) => piece.Contains(CraneSet + CraneVariantTag);

    // ---------- Colours ----------

    // luchador_grulla.py's palettes (sRGB): jacket, collar and trims, sash, trousers, beads.
    static readonly (Color Jacket, Color Trim, Color Sash, Color Trousers, Color Wood)[] CranePalettes =
    {
        (new Color(0.080f, 0.190f, 0.220f), new Color(0.78f, 0.74f, 0.65f), new Color(0.46f, 0.055f, 0.065f), new Color(0.80f, 0.77f, 0.70f), new Color(0.20f, 0.095f, 0.050f)),
        (new Color(0.185f, 0.070f, 0.130f), new Color(0.74f, 0.70f, 0.63f), new Color(0.52f, 0.34f, 0.10f), new Color(0.52f, 0.49f, 0.46f), new Color(0.11f, 0.075f, 0.060f)),
        (new Color(0.105f, 0.175f, 0.095f), new Color(0.74f, 0.72f, 0.60f), new Color(0.22f, 0.095f, 0.060f), new Color(0.66f, 0.61f, 0.48f), new Color(0.30f, 0.17f, 0.08f)),
        (new Color(0.66f, 0.63f, 0.57f), new Color(0.085f, 0.085f, 0.095f), new Color(0.46f, 0.055f, 0.065f), new Color(0.115f, 0.120f, 0.135f), new Color(0.14f, 0.06f, 0.04f)),
    };
    public static int CranePaletteCount => CranePalettes.Length;

    // Richer cloth by rarity (Common first, Epic and up last): the undyed trousers towards the jacket's colour, sheen over the linen's
    // own, trims and cords to gold. The jacket and the sash keep theirs: it is in their embroidered maps too.
    static readonly (float Dyed, float Sheen, float Gold)[] CraneCloths = { (0f, 1f, 0f), (0.3f, 1.6f, 0f), (0.6f, 2.3f, 0.45f), (0.85f, 3f, 0.9f) };
    static readonly Color CraneGold = new Color(0.72f, 0.54f, 0.24f);
    const float CraneThreadSheen = 1.6f;    // the embroidered cloth's sheen goes no further
    const float CraneMapGrey = 0.73f;       // the plain base maps' grey
    const float CraneDarkTrim = 0.55f;      // cords and seams: this much of the sash, of the jacket
    const float CraneJacketBump = 0.8f;     // of its map's normals: in raking light the weave came out in patches on a bust
    const string CraneTextures = ResourcePrefix + "texturas/";
    static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness"), BaseMapTexId = Shader.PropertyToID("_BaseMap"), MainTexId = Shader.PropertyToID("_MainTex"), BumpScaleId = Shader.PropertyToID("_BumpScale");

    // A hashed seed: System.Random's first draw on small seeds gave palettes 0 and 2 and never 1.
    public static int CranePaletteOf(int seed) => ArmourPrints.Choice(seed, CranePalettes.Length);
    static int CraneClothOf(Rarity rarity) => Mathf.Clamp((int)rarity, 0, CraneCloths.Length - 1);

    // One material per cloth, palette and richness, shared by every one worn.
    static readonly Dictionary<(Material cloth, int palette, int richness), Material> CraneMaterials = new Dictionary<(Material, int, int), Material>();

    static Material CraneMaterial(Material m, int palette, int richness)
    {
        if (m == null) return null;
        if (CraneMaterials.TryGetValue((m, palette, richness), out var dyed) && dyed != null) return dyed; // (statics outlive play sessions, materials do not)
        var p = CranePalettes[palette];
        var (trousersDye, sheen, gold) = CraneCloths[richness];
        Color Dyed(Color c) => Over(c, CraneMapGrey);
        Color cord = Color.Lerp(p.Sash * CraneDarkTrim, CraneGold, gold);
        string n = m.name;
        dyed = new Material(m) { name = n };
        void Tint(Color c) => dyed.SetColor(BaseColorId, new Color(c.r, c.g, c.b, 1f));
        void Base(string name)
        {
            var map = palette == 0 ? null : Resources.Load<Texture2D>($"{CraneTextures}{name}_c{palette}_base");
            if (map == null) return; // a palette that shares the first one's (the fourth's sash)
            dyed.SetTexture(BaseMapTexId, map);
            dyed.SetTexture(MainTexId, map);
        }
        if (n.Contains("lino_chaqueta")) { Tint(Dyed(p.Jacket)); dyed.SetFloat(BumpScaleId, CraneJacketBump); }
        else if (n.Contains("lino_costura")) Tint(Dyed(p.Jacket * CraneDarkTrim));
        else if (n.Contains("lino_cuello")) Tint(Dyed(Color.Lerp(p.Trim, CraneGold, gold)));
        else if (n.Contains("lino_faja")) Tint(Dyed(p.Sash));
        else if (n.Contains("pantalon")) Tint(Dyed(Color.Lerp(p.Trousers, p.Jacket, trousersDye)));
        else if (n.Contains("madera")) Tint(Dyed(p.Wood));
        else if (n.Contains("cordon")) Tint(Dyed(cord));
        else if (n.Contains("plumas_cuello")) Base("luchador_plumas_cuello");
        else if (n.Contains("plumas_faja")) Base("luchador_plumas_faja");
        else if (n.Contains("grulla")) Base("luchador_grulla");
        bool plain = n.Contains("venda") || n.Contains("paja") || n.Contains("madera");
        bool embroidered = n.Contains("plumas") || n.Contains("luchador_grulla"); // its thread shines already
        if (!plain) dyed.SetFloat(SmoothnessId, embroidered ? Mathf.Min(sheen, CraneThreadSheen) : sheen);
        return CraneMaterials[(m, palette, richness)] = dyed;
    }

    // A colour over a grey map; one lighter than the grey stays its hue.
    static Color Over(Color c, float grey)
    {
        float k = Mathf.Max(grey, c.maxColorComponent);
        return new Color(c.r / k, c.g / k, c.b / k);
    }

    // Each worn piece in its own seed's palette (the knight's plates with them). After Equip.
    public void DyeCrane(IEnumerable<GearItem> worn, bool woman, AdventurerClass? cls)
    {
        if (woman) DyeKnight(worn);
        foreach (var item in worn)
        {
            string piece = CranePiece(item, woman, cls);
            if (piece == null || IsCraneRare(piece)) continue;
            string slot = piece.Substring(0, piece.IndexOf(CraneSet, StringComparison.Ordinal));
            int palette = CranePaletteOf(item.Seed), richness = CraneClothOf(Rarity.Common);
            foreach (var smr in renderers)
            {
                if (smr == null || !smr.name.StartsWith(slot, StringComparison.Ordinal)) continue;
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = CraneMaterial(mats[i], palette, richness);
                smr.sharedMaterials = mats;
            }
        }
    }

    // The skin under it (CoverSkin): the jacket from its cord to under the neckline's crossing
    // (the middle no nearer: looking down it, her own eyes saw into the hole), the trousers from the shin's tie to the sash.
    static readonly Vector4 CoverJacket = new Vector4(1.178f, 1.210f, 0f, 0.20f), CoverJacketSides = new Vector4(1.21f, 1.262f, 0.06f, 0.20f), CoverTrousers = new Vector4(0.20f, 0.985f, 0f, 0.30f);
}

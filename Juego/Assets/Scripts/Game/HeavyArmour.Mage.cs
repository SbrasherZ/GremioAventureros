using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The woman's Common mage cloth set (herramientas/blender/maga_comun.py): 8 tunic+capelet+skirt+hip-gear chest variants
// (maga_comun_pecho_s0..s7_f) and leather cuff boots (maga_comun_botas_f), as plain skinned meshes with bone weights and
// shape keys (including Sentada on chest; no Unity Cloth). The woman brawler's Crane cloth set keeps priority; men keep tunica_maga.
public sealed partial class HeavyArmour
{
    public const string MageTopPrefix = "maga_comun_pecho_s",
        MageBoots = "maga_comun_botas";
    const string MagePrefix = "maga_comun_";
    public const int MageVariantCount = 8;

    const float MageSole = 0.018f; // m the boot heel reaches under the bare foot (maga_comun.py BOOT["heel"])

    // Material slot names from maga_comun.py (ordered longest prefix first when matching).
    public const string MageMatStitch = "maga_comun_pespunte",
        MageMatWool = "maga_comun_lana",
        MageMatLinen = "maga_comun_lino",
        MageMatCream = "maga_comun_crema",
        MageMatSash = "maga_comun_faja",
        MageMatLeather2 = "maga_comun_cuero2",
        MageMatLeather = "maga_comun_cuero",
        MageMatBrass = "maga_comun_laton",
        MageMatCrystal = "maga_comun_cristal",
        MageMatPaper = "maga_comun_papel";

    public static bool IsMage(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(MagePrefix, StringComparison.Ordinal);
    public static bool IsMageTop(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(MageTopPrefix, StringComparison.Ordinal);
    public static bool IsMageBoots(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(MageBoots, StringComparison.Ordinal);

    public static int MageVariantOf(int seed) => ((seed % MageVariantCount) + MageVariantCount) % MageVariantCount;

    // The Uncommon: the sorceress dress (vestido_maga.py, vestido_exportar.py: vestido_maga_s0..s7_f, the base's colours baked),
    // on Cloth as the tunic; the Common boots under it.
    public const string DressPrefix = "vestido_maga_s";
    public const int DressVariantCount = 8;
    public static bool IsDress(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(DressPrefix, StringComparison.Ordinal);
    static readonly Vector4 CoverDressWaist = new Vector4(0.950f, 1.100f, 0f, 0.20f); // under the bodice and its band at any neckline (V bottom 1.10)

    // The meshes of a cloth piece on a woman wearing the Common mage set (names under Resources/Armaduras without _f),
    // or empty when none applies. The woman brawler's Crane cloth set keeps priority where it applies; Rare and up wear the Witch set.
    public static string[] MagePieces(GearItem piece, bool woman, AdventurerClass? cls)
    {
        if (!woman || piece == null || piece.Kind != GearKind.Armour || piece.Weight != Armour.Cloth || piece.Rarity >= Rarity.Rare)
            return Array.Empty<string>();
        if (CranePiece(piece, woman, cls) != null) return Array.Empty<string>();
        if (ArcherPieces(piece, woman, cls).Length > 0) return Array.Empty<string>();
        return piece.Slot switch
        {
            GearSlot.Chest => new[] { (piece.Rarity == Rarity.Uncommon ? Imported(DressPrefix + ((piece.Seed % DressVariantCount) + DressVariantCount) % DressVariantCount, true) : null) ?? MageTopPrefix + MageVariantOf(piece.Seed) },
            GearSlot.Feet => new[] { MageBoots },
            _ => Array.Empty<string>(),
        };
    }

    // ---------- Colours ----------

    // Muted robe colours matching maga_comun.py ROBE_COLOURS (sRGB): slate blue, plum, forest green, charcoal, wine.
    public static readonly Color MageSlateBlue = new Color(0.105f, 0.155f, 0.295f),
        MagePlum = new Color(0.245f, 0.115f, 0.220f),
        MageForestGreen = new Color(0.105f, 0.225f, 0.140f),
        MageCharcoal = new Color(0.145f, 0.150f, 0.165f),
        MageWine = new Color(0.295f, 0.095f, 0.115f);

    static readonly Color[] MageRobeColours = { MageSlateBlue, MagePlum, MageForestGreen, MageCharcoal, MageWine };

    // Capelet wool is a little lighter than the robe (maga_comun.py PAL["cape"] for slate blue; scaled up for the other robes).
    static readonly Color MageCapeSlateBlue = new Color(0.170f, 0.235f, 0.405f);
    const float MageCapeLighterScale = 1.35f, MageCapeLighterBias = 0.03f;

    // Sash accent colours matching maga_comun.py SASH_COLOURS (paired to contrast each robe colour).
    static readonly Color MageSashWine = new Color(0.440f, 0.100f, 0.120f),
        MageSashSlate = new Color(0.140f, 0.220f, 0.380f),
        MageSashPlum = new Color(0.300f, 0.140f, 0.260f),
        MageSashOchre = new Color(0.420f, 0.210f, 0.115f);
    static readonly Color[] MageSashForRobe = { MageSashWine, MageSashSlate, MageSashOchre, MageSashPlum, MageSashSlate };

    // Fixed accent colours matching maga_comun.py PAL (sRGB).
    static readonly Color MageTrimColour = new Color(0.84f, 0.79f, 0.67f),
        MageBrassColour = new Color(0.64f, 0.46f, 0.22f),
        MageLeatherColour = new Color(0.34f, 0.20f, 0.11f),
        MageLeather2Colour = new Color(0.22f, 0.13f, 0.075f),
        MageCrystalColour = new Color(0.52f, 0.76f, 0.92f),
        MagePaperColour = new Color(0.76f, 0.70f, 0.56f);

    const float MageMapGrey = 0.73f; // grey base maps' colour level (maga_comun.py GREY / WarriorMapGrey)

    public static int MageColourIndexOf(int seed) => ((seed % MageRobeColours.Length) + MageRobeColours.Length) % MageRobeColours.Length;

    public static Color MageRobeColourOf(int seed) => MageRobeColours[MageColourIndexOf(seed)];

    static Color MageCapeColour(int robeIdx)
    {
        if (robeIdx == 0) return MageCapeSlateBlue;
        Color robe = MageRobeColours[robeIdx];
        return new Color(
            Mathf.Min(1f, robe.r * MageCapeLighterScale + MageCapeLighterBias),
            Mathf.Min(1f, robe.g * MageCapeLighterScale + MageCapeLighterBias),
            Mathf.Min(1f, robe.b * MageCapeLighterScale + MageCapeLighterBias));
    }

    static readonly Dictionary<(Material mat, int robeIdx), Material> MageMaterials = new Dictionary<(Material, int), Material>();

    static Material MageMaterial(Material m, int seed)
    {
        if (m == null) return null;
        int robeIdx = MageColourIndexOf(seed);
        if (MageMaterials.TryGetValue((m, robeIdx), out var dyed) && dyed != null) return dyed;
        string n = m.name;
        dyed = new Material(m) { name = n };
        void Tint(Color c)
        {
            Color d = Over(c, MageMapGrey);
            dyed.SetColor(BaseColorId, new Color(d.r, d.g, d.b, 1f));
        }

        if (n.StartsWith(MageMatStitch, StringComparison.OrdinalIgnoreCase) || n.StartsWith(MageMatWool, StringComparison.OrdinalIgnoreCase))
            Tint(MageCapeColour(robeIdx));
        else if (n.StartsWith(MageMatLinen, StringComparison.OrdinalIgnoreCase))
            Tint(MageRobeColours[robeIdx]);
        else if (n.StartsWith(MageMatCream, StringComparison.OrdinalIgnoreCase))
            Tint(MageTrimColour);
        else if (n.StartsWith(MageMatSash, StringComparison.OrdinalIgnoreCase))
            Tint(MageSashForRobe[robeIdx]);
        else if (n.StartsWith(MageMatLeather2, StringComparison.OrdinalIgnoreCase))
            Tint(MageLeather2Colour);
        else if (n.StartsWith(MageMatLeather, StringComparison.OrdinalIgnoreCase))
            Tint(MageLeatherColour);
        else if (n.StartsWith(MageMatBrass, StringComparison.OrdinalIgnoreCase))
            Tint(MageBrassColour);
        else if (n.StartsWith(MageMatCrystal, StringComparison.OrdinalIgnoreCase))
            Tint(MageCrystalColour);
        else if (n.StartsWith(MageMatPaper, StringComparison.OrdinalIgnoreCase))
            Tint(MagePaperColour);
        return MageMaterials[(m, robeIdx)] = dyed;
    }

    // Dyes every worn Common mage piece by its own item seed (after Equip).
    public void DyeMage(IEnumerable<GearItem> worn, bool woman, AdventurerClass? cls)
    {
        if (!woman || worn == null) return;
        foreach (var item in worn)
        {
            string[] names = MagePieces(item, woman, cls);
            if (names.Length == 0) continue;
            foreach (var smr in renderers)
            {
                if (smr == null) continue;
                bool match = false;
                foreach (var target in names)
                    if (smr.name.StartsWith(target, StringComparison.Ordinal)) { match = true; break; }
                if (!match) continue;
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = MageMaterial(mats[i], item.Seed);
                smr.sharedMaterials = mats;
            }
        }
    }

    // ---------- The skin under it (CoverSkin) ----------
    // Measured from maga_comun.py constants: bodice bottom BODICE_BOT=0.950, collar above 1.320, off/keyhole below
    // OFF_TOP_Z[1]=1.262 / KEYHOLE_Z[0]=1.270, deep V below V_NECK_Z[0]-V_NECK_DROP_MAX=1.170 (sides |x|>=0.080),
    // slit skirt top SKIRT_SLIT_Z=0.720 (leaves slit legs visible), mini hem SKIRT_MINI_Z=0.675, boot top BOOT["z1"]=0.385.
    static readonly Vector4 CoverMageBodiceCollar = new Vector4(0.950f, 1.320f, 0f, 0.20f),
        CoverMageBodiceOpen = new Vector4(0.950f, 1.255f, 0f, 0.20f),
        CoverMageBodiceV = new Vector4(0.950f, 1.165f, 0f, 0.20f),
        CoverMageBodiceVSides = new Vector4(1.165f, 1.255f, 0.080f, 0.20f),
        CoverMageSkirtSlit = new Vector4(0.735f, 0.955f, 0f, 0.30f),
        CoverMageSkirtMini = new Vector4(0.690f, 0.955f, 0f, 0.30f),
        CoverMageBoots = new Vector4(0.120f, 0.375f, 0f, 0.30f);

    static IEnumerable<Vector4> MageChestCovers(string piece)
    {
        if (!int.TryParse(piece.Substring(MageTopPrefix.Length), out int k))
            return new[] { CoverMageBodiceOpen, CoverMageSkirtSlit };
        // s3 and s6 have the closed mini hem (SKIRT_MINI_Z=0.675); the other variants have high side slits (SKIRT_SLIT_Z=0.720).
        Vector4 skirt = k == 3 || k == 6 ? CoverMageSkirtMini : CoverMageSkirtSlit;
        // s0 and s7 have closed collar; s3 and s5 have deep V; s1, s2, s4, s6 have off-shoulder or keyhole openings.
        if (k == 0 || k == 7) return new[] { CoverMageBodiceCollar, skirt };
        if (k == 3 || k == 5) return new[] { CoverMageBodiceV, CoverMageBodiceVSides, skirt };
        return new[] { CoverMageBodiceOpen, skirt };
    }
}

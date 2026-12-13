using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The woman Marksman's Common archer cloth set (herramientas/blender/arquera_comun.py): 8 tunic/crop chest variants
// (arquera_pecho_s0..s7_f), 8 shorts+belt+skirt legs variants (arquera_piernas_s0..s7_f), laced leather bracers
// (arquera_brazales_f), and leather knee boots with linen cuff (arquera_botas_f), as plain skinned meshes with bone
// weights and shape keys (including Sentada on tunic chests and legs). What hangs free (libre > 0: capelets, hems, skirts) moves
// on a Unity Cloth (see IsArcherClothPiece); the fitted part stays a plain skinned mesh. The brawler's Crane cloth set
// keeps priority; Rare and up wear the Witch set; Sorcerer/other Common+Uncommon keep maga_comun. The man Marksman wears the
// same twelve looks in Common (arquero_comun_m.py: arquera_*_m); his Uncommon and Rare wear the ranger set (HeavyArmour.ArcherManUncommon.cs).
public sealed partial class HeavyArmour
{
    public const string ArcherTopPrefix = "arquera_pecho_s",
        ArcherLegsPrefix = "arquera_piernas_s",
        ArcherBracers = "arquera_brazales",
        ArcherBoots = "arquera_botas";
    const string ArcherPrefix = "arquera_";
    // s0..s7 are the elven looks; s8..s11 the human ones (arquera_comun.py HUMAN_SHEET_SEEDS 100, 170, 125, 123: straight
    // hems, no leaf clasps or vine), which also wear plain bracers and straight-cuff boots (arquera_brazales_h, arquera_botas_h).
    public const int ArcherVariantCount = 12, ArcherElvenVariants = 8;
    public const string ArcherHumanTag = "_h";

    // The dress (GearItem.IsDress, author 2026-12-08): the six tunic looks (elven s0, s2, s4, s7; human s8, s9) sewn in one with their
    // own skirt and shorts (arquera_comun.py `vestido`, arquera_vestido_s<k>_f), the woman's only; a plain Chest shows the twelve tops,
    // the tunics cut short so the belly shows over a separate skirt.
    public const string ArcherDressPrefix = "arquera_vestido_s";
    public static readonly int[] ArcherDressLooks = { 0, 2, 4, 7, 8, 9 };
    public static bool IsArcherDress(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherDressPrefix, StringComparison.Ordinal);
    // A tunic seed keeps its own look (an old tunic stays the same dress); a crop-top seed takes the tunic in its place (elven to elven, human to human).
    static readonly int[] ArcherCropLooks = { 1, 3, 5, 6, 10, 11 };
    public static int ArcherDressLookOf(int seed)
    {
        int v = ArcherVariantOf(seed);
        return Array.IndexOf(ArcherDressLooks, v) >= 0 ? v : ArcherDressLooks[Array.IndexOf(ArcherCropLooks, v)];
    }

    // The Head slot (arquera_cabeza.py): four shapes the player picks, kept in GearItem.Style (family "de cazador").
    public const string ArcherHeadPrefix = "arquera_cabeza_s";
    public const int ArcherHeadShapeCount = 4, ArcherHeadBand = 0, ArcherHeadCap = 1, ArcherHeadHood = 2, ArcherHeadCirclet = 3;
    public static readonly string[] ArcherHeadNames = { "Vincha de cazador", "Gorro de cazador", "Capucha de cazador", "Diadema de cazador" };
    // The cap's frame (arquera_cabeza.SIT_GORRO, as the mage hat's HatBandFemale from sombrero_mago.SIT): the band plane's middle over
    // the Head joint (x, back, up; m) = the hat's 0.1333 + its drop 0.090 - the cap's drop 0.088, tilted back this many degrees.
    static readonly Vector3 ArcherCapBand = new Vector3(0f, 0.006f, 0.1353f);
    const float ArcherCapTilt = 6f; // deg

    const float ArcherSole = 0.022f; // m the boot heel reaches under the bare foot (arquera_comun.py BOOT_HEEL = -0.0220)

    // Material slot names from arquera_comun.py (ordered longest prefix first when matching).
    public const string ArcherMatLinen2 = "arquera_lino2",
        ArcherMatLinen = "arquera_lino",
        ArcherMatWool = "arquera_lana",
        ArcherMatTrim = "arquera_ribete",
        ArcherMatCord = "arquera_cordon",
        ArcherMatLeather2 = "arquera_cuero2",
        ArcherMatLeather = "arquera_cuero",
        ArcherMatLeaf = "arquera_hoja";

    public static bool IsArcher(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherPrefix, StringComparison.Ordinal);
    public static bool IsArcherTop(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherTopPrefix, StringComparison.Ordinal)) || IsArcherDress(piece) || IsArcherUncommonTop(piece) || IsArcherRareTop(piece) || IsArcherManUncommonPart(piece, "pecho_s") || IsArcherWomanMontarazPart(piece, "pecho_s");
    public static bool IsArcherLegs(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherLegsPrefix, StringComparison.Ordinal)) || IsArcherUncommonLegs(piece) || IsArcherRareLegs(piece) || IsArcherManUncommonPart(piece, "piernas_s") || IsArcherWomanMontarazPart(piece, "piernas_s");
    public static bool IsArcherBracers(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherBracers, StringComparison.Ordinal)) || IsArcherUncommonBracers(piece) || IsArcherRareBracers(piece) || IsArcherManUncommonPart(piece, "brazales_s") || IsArcherWomanMontarazPart(piece, "brazales_s");
    public static bool IsArcherBoots(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherBoots, StringComparison.Ordinal)) || IsArcherUncommonBoots(piece) || IsArcherRareBoots(piece) || IsArcherManUncommonPart(piece, "botas_s") || IsArcherWomanMontarazPart(piece, "botas_s");

    // The woman's chest, legs and dress meshes whose vertex colour R (libre) hangs cloth: Common, Uncommon and Rare. They move on a
    // Cloth like the robe's hem; the fitted part stays a skinned mesh.
    public static bool IsArcherClothPiece(string piece) => IsArcherTop(piece) || IsArcherLegs(piece);

    const float ArcherClothReach = 0.08f;      // m: a free hem of the archer's cape, skirt or tail swings this far (a few cm; the robe's 0.4 is for long hems)
    const float ArcherClothReachPower = 1.5f;  // reach = ArcherClothReach x libre^this: the half-free tunic skirt (libre 0.65) moves 4 cm, the pinned top none

    static readonly Dictionary<Mesh, bool> FreeClothMeshes = new Dictionary<Mesh, bool>();

    // True when some mesh of the prefab has libre (vertex colour R) above 0; only those pieces get a Cloth.
    static bool HasFreeCloth(GameObject prefab)
    {
        foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mesh = smr.sharedMesh;
            if (mesh == null) continue;
            if (!FreeClothMeshes.TryGetValue(mesh, out bool free))
                FreeClothMeshes[mesh] = free = Array.Exists(mesh.colors, c => c.r > 0f);
            if (free) return true;
        }
        return false;
    }

    public static bool IsArcherHead(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherHeadPrefix, StringComparison.Ordinal);
    // The shape (0..3) of a worn head piece's name, or -1.
    static int ArcherHeadShapeOf(string piece) => IsArcherHead(piece) && int.TryParse(piece.Substring(ArcherHeadPrefix.Length, 1), out int k) ? k : -1;

    public static int ArcherVariantOf(int seed) => ((seed % ArcherVariantCount) + ArcherVariantCount) % ArcherVariantCount;
    public static bool IsArcherHuman(int seed) => ArcherVariantOf(seed) >= ArcherElvenVariants;
    public static int ArcherHeadShape(GearItem piece) => ((piece.Style % ArcherHeadShapeCount) + ArcherHeadShapeCount) % ArcherHeadShapeCount;

    // The meshes of a cloth piece on a Marksman wearing the Common, Uncommon or Rare archer set (names under Resources/Armaduras
    // without _f / _m), or empty when none applies. The woman brawler's Crane cloth set keeps priority where it applies; Epic and up
    // wear Witch. A man wears the Common set (arquero_comun_m.py: the same 12 looks, s0..s7 elven, s8..s11 human) and from Uncommon
    // the ranger (arquero_poco_m.py); his head piece does not exist yet, so that slot falls back to what he wore before.
    public static string[] ArcherPieces(GearItem piece, bool woman, AdventurerClass? cls)
    {
        if (cls != AdventurerClass.Marksman || piece == null || piece.Kind != GearKind.Armour || piece.Weight != Armour.Cloth || piece.Rarity > Rarity.Rare)
            return Array.Empty<string>();
        if (CranePiece(piece, woman, cls) != null) return Array.Empty<string>();
        if (piece.Rarity == Rarity.Uncommon) return woman
            ? (IsArcherWomanMontarazSeed(piece.Seed) ? ArcherWomanMontarazPieces(piece) : ArcherUncommonPieces(piece))
            : ArcherManUncommonPieces(piece);
        // shortcut: his Rare wears the Uncommon ranger until his own Rare set is made.
        if (piece.Rarity == Rarity.Rare) return woman ? ArcherRarePieces(piece) : ArcherManUncommonPieces(piece);
        if (!woman && piece.Slot == GearSlot.Head) return Array.Empty<string>();
        return piece.Slot switch
        {
            GearSlot.Chest => piece.IsDress
                ? new[] { (woman ? ArcherDressPrefix : ArcherTopPrefix) + ArcherDressLookOf(piece.Seed) }
                : new[] { ArcherTopPrefix + ArcherVariantOf(piece.Seed) },
            GearSlot.Hands => new[] { ArcherBracers + (IsArcherHuman(piece.Seed) ? ArcherHumanTag : "") },
            // a dress's legs (DressLegs: a man's) keep the dress's look
            GearSlot.Legs => new[] { ArcherLegsPrefix + (piece.Style == GearTuning.DressStyle ? ArcherDressLookOf(piece.Seed) : ArcherVariantOf(piece.Seed)) },
            GearSlot.Feet => new[] { ArcherBoots + (IsArcherHuman(piece.Seed) ? ArcherHumanTag : "") },
            GearSlot.Head => new[] { ArcherHeadPrefix + ArcherHeadShape(piece) },
            _ => Array.Empty<string>(),
        };
    }

    // What a dress shows on the legs when the wearer has no one-piece model of it (a man, another class or rarity): the Legs piece of
    // its look, marked with the dress style; null otherwise.
    public static GearItem DressLegs(GearItem chest, bool woman, AdventurerClass? cls) =>
        chest is { IsDress: true } && !Array.Exists(ArcherPieces(chest, woman, cls), IsArcherDress)
            ? GearItem.OfArmour(GearSlot.Legs, chest.Weight, chest.Rarity, chest.Seed, chest.Maker, GearTuning.DressStyle) : null;

    // The worn pieces as they are drawn: an empty Legs slot under a dress shows DressLegs.
    public static GearItem[] ShownArmour(GearItem[] worn, bool woman, AdventurerClass? cls)
    {
        var legs = worn != null && worn[(int)GearSlot.Legs] == null ? DressLegs(worn[(int)GearSlot.Chest], woman, cls) : null;
        if (legs == null) return worn;
        var shown = (GearItem[])worn.Clone();
        shown[(int)GearSlot.Legs] = legs;
        return shown;
    }

    // ---------- Colours ----------

    // Eight palettes matching arquera_comun.py PALS (linen, linen2, wool): elven forest, moss, teal, rust; then the human
    // village dyes crudo (undyed oatmeal), glasto (woad blue), rubia (madder red), ocre.
    static readonly (Color Linen, Color Linen2, Color Wool)[] ArcherPalettes =
    {
        (new Color(0.145f, 0.255f, 0.115f), new Color(0.085f, 0.165f, 0.068f), new Color(0.240f, 0.305f, 0.130f)),
        (new Color(0.205f, 0.265f, 0.145f), new Color(0.118f, 0.172f, 0.082f), new Color(0.275f, 0.320f, 0.175f)),
        (new Color(0.080f, 0.215f, 0.185f), new Color(0.048f, 0.135f, 0.115f), new Color(0.150f, 0.255f, 0.215f)),
        (new Color(0.310f, 0.135f, 0.070f), new Color(0.190f, 0.080f, 0.042f), new Color(0.355f, 0.210f, 0.088f)),
        (new Color(0.470f, 0.390f, 0.270f), new Color(0.260f, 0.185f, 0.115f), new Color(0.300f, 0.205f, 0.120f)),
        (new Color(0.110f, 0.165f, 0.290f), new Color(0.062f, 0.090f, 0.160f), new Color(0.280f, 0.255f, 0.215f)),
        (new Color(0.370f, 0.090f, 0.068f), new Color(0.195f, 0.058f, 0.040f), new Color(0.255f, 0.180f, 0.110f)),
        (new Color(0.420f, 0.300f, 0.100f), new Color(0.230f, 0.165f, 0.068f), new Color(0.205f, 0.225f, 0.130f)),
    };
    const int ArcherPalettesPerStyle = 4;

    const float ArcherMapGrey = 0.73f; // grey shared maps' colour level (luchador_lino_*, placas_tela_*)

    // Elven looks take an elven palette, human looks a village dye.
    public static int ArcherPaletteIndexOf(int seed) =>
        ((seed % ArcherPalettesPerStyle) + ArcherPalettesPerStyle) % ArcherPalettesPerStyle + (IsArcherHuman(seed) ? ArcherPalettesPerStyle : 0);

    // A piece's palette: a top, legs or dress takes its look's style from its name (a dress's look is not seed % 12).
    public static int ArcherPaletteIndexOf(string piece, int seed)
    {
        string prefix = IsArcherDress(piece) ? ArcherDressPrefix : piece.StartsWith(ArcherTopPrefix, StringComparison.Ordinal) ? ArcherTopPrefix
            : piece.StartsWith(ArcherLegsPrefix, StringComparison.Ordinal) ? ArcherLegsPrefix : null;
        int digits = 0;
        while (prefix != null && prefix.Length + digits < piece.Length && char.IsDigit(piece[prefix.Length + digits])) digits++;
        if (digits == 0 || !int.TryParse(piece.Substring(prefix.Length, digits), out int look)) return ArcherPaletteIndexOf(seed);
        return ((seed % ArcherPalettesPerStyle) + ArcherPalettesPerStyle) % ArcherPalettesPerStyle + (look >= ArcherElvenVariants ? ArcherPalettesPerStyle : 0);
    }

    static readonly Dictionary<(Material mat, int palIdx), Material> ArcherMaterials = new Dictionary<(Material, int), Material>();

    static Material ArcherMaterial(Material m, int seed) => ArcherMaterial(m, seed, ArcherPaletteIndexOf(seed));

    static Material ArcherMaterial(Material m, int seed, int palIdx)
    {
        if (m == null) return null;
        if (ArcherMaterials.TryGetValue((m, palIdx), out var dyed) && dyed != null) return dyed;
        string n = m.name;
        // Only lino, lino2 and lana use shared grey maps tinted in Unity; ribete, cordon, cuero, cuero2 and hoja carry coloured maps.
        bool isLinen2 = n.StartsWith(ArcherMatLinen2, StringComparison.OrdinalIgnoreCase);
        bool isLinen = !isLinen2 && n.StartsWith(ArcherMatLinen, StringComparison.OrdinalIgnoreCase);
        bool isWool = n.StartsWith(ArcherMatWool, StringComparison.OrdinalIgnoreCase);
        if (!isLinen && !isLinen2 && !isWool) return m;

        var pal = ArcherPalettes[palIdx];
        Color c = isLinen2 ? pal.Linen2 : isLinen ? pal.Linen : pal.Wool;
        Color d = Over(c, ArcherMapGrey);
        dyed = new Material(m) { name = n };
        dyed.SetColor(BaseColorId, new Color(d.r, d.g, d.b, 1f));
        return ArcherMaterials[(m, palIdx)] = dyed;
    }

    // Dyes every worn Common archer piece by its own item seed (after Equip).
    public void DyeArcher(IEnumerable<GearItem> worn, bool woman, AdventurerClass? cls)
    {
        if (worn == null) return;
        foreach (var item in worn)
        {
            string[] names = ArcherPieces(item, woman, cls);
            if (names.Length == 0) continue;
            foreach (var smr in renderers)
            {
                if (smr == null) continue;
                bool match = false;
                foreach (var target in names)
                    if (smr.name.StartsWith(target, StringComparison.Ordinal)) { match = true; break; }
                if (!match) continue;
                bool uncommon = IsArcherUncommon(smr.name), rare = IsArcherRare(smr.name);
                var mats = smr.sharedMaterials;
                int pal = ArcherPaletteIndexOf(smr.name, item.Seed);
                for (int i = 0; i < mats.Length; i++) mats[i] = rare ? ArcherRareMaterial(mats[i], item.Seed) : uncommon ? ArcherUncommonMaterial(mats[i], item.Seed) : ArcherMaterial(mats[i], item.Seed, pal);
                smr.sharedMaterials = mats;
            }
        }
    }

    // ---------- The skin under it (CoverSkin) ----------
    // Conservative bands covered by every variant without hiding the belly, thighs above the boots, bare backs or bare shoulders:
    // - Chest: collar variants (s0, s5) cover the bust up to under the collarbones/armpits; deep-V variants (s1, s4) cover only
    //   the under-bust band below V_NECK_Z[0]=1.192 and above CROP_BOT_H (~1.158); one_shoulder (s2, s6) and halter (s3, s7)
    //   leave a shoulder, upper chest or upper back bare so they add no all-round chest band (SHEET_SEEDS: 0,25,58,13,70,44,23,16).
    // - Legs: dark linen shorts from SHORTS_TOP=0.976 down to crotch/outer-hip SHORTS_OUT (+0.016 above crotch ~0.88).
    // - Bracers: T-pose forearm between scalloped BRACER_S0=0.24 (+zig 0.014) and BRACER_S1=0.88.
    // - Boots: from foot up to BOOT_Z1=0.444.
    static readonly Vector4 CoverArcherChestCollar = new Vector4(1.165f, 1.260f, 0f, 0.20f),
        CoverArcherChestV = new Vector4(1.165f, 1.190f, 0f, 0.20f),
        CoverArcherLegs = new Vector4(0.880f, 0.970f, 0f, 0.30f),
        CoverArcherBracers = new Vector4(1.200f, 1.500f, 0.425f, 0.545f),
        CoverArcherBoots = new Vector4(0.120f, 0.440f, 0f, 0.30f);

    static IEnumerable<Vector4> ArcherChestCovers(string piece)
    {
        bool dress = IsArcherDress(piece);
        string prefix = dress ? ArcherDressPrefix : ArcherTopPrefix;
        int digits = 0;
        while (prefix.Length + digits < piece.Length && char.IsDigit(piece[prefix.Length + digits])) digits++;
        if (digits == 0 || !int.TryParse(piece.Substring(prefix.Length, digits), out int k))
            return Array.Empty<Vector4>();
        if (dress) return ArcherLookCovers(k).Append(CoverArcherLegs); // the dress has the legs' shorts inside
        return ArcherLookCovers(k);
    }

    static IEnumerable<Vector4> ArcherLookCovers(int k)
    {
        // human s8 = tunic+collar (seed 100), s9 = tunic+V (170), s10 = crop+V (125), s11 = crop+one shoulder (123)
        if (k == 0 || k == 5 || k == 8) return new[] { CoverArcherChestCollar };
        if (k == 1 || k == 4 || k == 9 || k == 10) return new[] { CoverArcherChestV };
        return Array.Empty<Vector4>();
    }
}

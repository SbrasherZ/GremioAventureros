using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The woman warrior's Common mail set "del Oso Gris" (herramientas/blender/guerrero_oso.py): torso wears cuirass and fur mantle together,
// legs carry hanging strips and wool as a plain skinned mesh with bone weights and Sit keys (no Unity Cloth: with it they broke into
// shards at a run and kneeling), and boots stand flat on a 17.5 mm heel-to-toe sole. One colour until the smith's picker exists.
public sealed partial class HeavyArmour
{
    public const string WarriorTop = "guerrero_pecho_oso",
        WarriorShoulder = "guerrero_hombrera_oso",
        WarriorBracers = "guerrero_brazales_oso",
        WarriorLegs = "guerrero_piernas_oso",
        WarriorBoots = "guerrero_botas_oso";
    const string WarriorPrefix = "guerrero_";

    // His Common mail set "del Oso Gris" (herramientas/blender/malla_oso_m.py): every piece in eight cuts by the item's seed, exported
    // as malla_<slot>_oso_s<k>_m, on any man whose class wears mail (Warrior, Knight). Same material names as hers (guerrero_*).
    public const string MailManTop = "malla_pecho_oso_s", MailManGloves = "malla_guantes_oso_s", MailManLegs = "malla_piernas_oso_s",
        MailManBoots = "malla_botas_oso_s";
    const string MailManPrefix = "malla_";
    public const int MailManVariantCount = 8;
    public static int MailManVariantOf(int seed) => ((seed % MailManVariantCount) + MailManVariantCount) % MailManVariantCount;
    const float MailManSole = 0.021f;              // m: malla_oso_m.py builds his boots with cuero_ligero's boots, as the falcon's (LeatherSole)

    const float WarriorSole = 0.0175f;             // m the boot heel reaches under the bare foot (guerrero_oso.py SOLE["heel"])

    // Material slot names from guerrero_oso.py (ordered longest prefix first when matching).
    public const string WarriorMatLeatherTrim = "guerrero_cuero_ribete",
        WarriorMatLeather2 = "guerrero_cuero2",
        WarriorMatLeather = "guerrero_cuero",
        WarriorMatIronEdge = "guerrero_hierro_borde",
        WarriorMatIron = "guerrero_hierro",
        WarriorMatMail = "guerrero_malla",
        WarriorMatFurBase = "guerrero_piel_base",
        WarriorMatFur = "guerrero_pelo",
        WarriorMatDarkSteel = "guerrero_acero_oscuro",
        WarriorMatPadded = "guerrero_acolchado",   // his gambeson and padded trousers
        WarriorMatWoolTrim = "guerrero_lana_ribete", // his surcoat's border and cross
        WarriorMatWool = "guerrero_lana";

    static bool IsWarrior(string piece) => piece.StartsWith(WarriorPrefix, StringComparison.Ordinal) || IsMailMan(piece);
    static bool IsMailMan(string piece) => piece.StartsWith(MailManPrefix, StringComparison.Ordinal) && piece.Contains("_oso_s");
    static bool IsWarriorTop(string piece) => piece.StartsWith(WarriorTop, StringComparison.Ordinal) || piece.StartsWith(MailManTop, StringComparison.Ordinal);
    static bool IsWarriorShoulder(string piece) => piece.StartsWith(WarriorShoulder, StringComparison.Ordinal);
    static bool IsWarriorBracers(string piece) => piece.StartsWith(WarriorBracers, StringComparison.Ordinal) || piece.StartsWith(MailManGloves, StringComparison.Ordinal);
    static bool IsWarriorLegs(string piece) => piece.StartsWith(WarriorLegs, StringComparison.Ordinal) || piece.StartsWith(MailManLegs, StringComparison.Ordinal);
    static bool IsWarriorBoots(string piece) => piece.StartsWith(WarriorBoots, StringComparison.Ordinal) || piece.StartsWith(MailManBoots, StringComparison.Ordinal);

    // The meshes of a mail piece on a woman warrior (names under Resources/Armaduras without _f), or empty when none applies.
    // shortcut: every rarity wears this Common model until its own is made.
    // Chest wears pecho and hombrera together; Head keeps whatever head gear the wearer already has.
    public static string[] WarriorPieces(GearItem piece, bool woman, AdventurerClass? cls)
    {
        if (piece == null || piece.Kind != GearKind.Armour || piece.Weight != Armour.Mail) return Array.Empty<string>();
        if (!woman) return MailManPieces(piece, cls);
        if (cls != AdventurerClass.Warrior) return Array.Empty<string>();
        return piece.Slot switch
        {
            GearSlot.Chest => new[] { WarriorTop, WarriorShoulder },
            GearSlot.Hands => new[] { WarriorBracers },
            GearSlot.Legs => new[] { WarriorLegs },
            GearSlot.Feet => new[] { WarriorBoots },
            _ => Array.Empty<string>(),
        };
    }

    // shortcut: every rarity wears his Common model until his Uncommon and up are made.
    static string[] MailManPieces(GearItem piece, AdventurerClass? cls)
    {
        if (cls == null || !ArmouryTuning.CanWear(cls.Value, Armour.Mail)) return Array.Empty<string>();
        string slot = piece.Slot switch
        {
            GearSlot.Chest => MailManTop,
            GearSlot.Hands => MailManGloves,
            GearSlot.Legs => MailManLegs,
            GearSlot.Feet => MailManBoots,
            _ => null,
        };
        return slot == null ? Array.Empty<string>() : new[] { slot + MailManVariantOf(piece.Seed) };
    }

    // ---------- Colours ----------

    // shortcut: one colour until the smith's colour picker exists, then the item's own tints.
    static readonly Color WarriorLeatherColour = new Color(0.215f, 0.140f, 0.092f),
        WarriorLeather2Colour = new Color(0.395f, 0.250f, 0.145f),
        WarriorWoolColour = new Color(0.120f, 0.200f, 0.320f),
        WarriorWoolTrimColour = new Color(0.620f, 0.550f, 0.400f),   // malla_oso_m.py BORDER_COL (ochre)
        WarriorPaddedColour = new Color(0.200f, 0.210f, 0.170f),     // malla_oso_m.py PADDED_COL (olive grey: oatmeal read as bare legs)
        WarriorFurColour = new Color(0.345f, 0.300f, 0.255f),
        WarriorSteelColour = new Color(0.345f, 0.345f, 0.365f),
        WarriorEdgeColour = new Color(0.500f, 0.500f, 0.520f),
        WarriorDarkColour = new Color(0.120f, 0.120f, 0.135f),
        WarriorMailColour = new Color(0.240f, 0.250f, 0.270f);

    const float WarriorMapGrey = 0.73f;            // grey base maps' colour level (as CraneMapGrey)
    const float WarriorLeatherTrimShare = 0.5f;    // guerrero_cuero_ribete is half the main leather's tone

    // His mail set's own tones where they differ from hers (malla_oso_m.py MAIL_COL, TONE[1]): her dark mail read black on him.
    static readonly Color MailManMailColour = new Color(0.520f, 0.530f, 0.560f),
        MailManLeather2Colour = new Color(0.120f, 0.088f, 0.066f);

    static readonly Dictionary<(Material, bool), Material> WarriorMaterials = new Dictionary<(Material, bool), Material>();

    static Material WarriorMaterial(Material m, bool man = false)
    {
        if (m == null) return null;
        if (WarriorMaterials.TryGetValue((m, man), out var dyed) && dyed != null) return dyed;
        string n = m.name;
        dyed = new Material(m) { name = n };
        void Tint(Color c)
        {
            Color d = Over(c, WarriorMapGrey);
            dyed.SetColor(BaseColorId, new Color(d.r, d.g, d.b, 1f));
        }

        if (n.StartsWith(WarriorMatLeatherTrim, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorLeatherColour * WarriorLeatherTrimShare);
        else if (n.StartsWith(WarriorMatLeather2, StringComparison.OrdinalIgnoreCase))
            Tint(man ? MailManLeather2Colour : WarriorLeather2Colour);
        else if (n.StartsWith(WarriorMatLeather, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorLeatherColour);
        else if (n.StartsWith(WarriorMatIronEdge, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorEdgeColour);
        else if (n.StartsWith(WarriorMatIron, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorSteelColour);
        else if (n.StartsWith(WarriorMatDarkSteel, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorDarkColour);
        else if (n.StartsWith(WarriorMatMail, StringComparison.OrdinalIgnoreCase))
            Tint(man ? MailManMailColour : WarriorMailColour);
        else if (n.StartsWith(WarriorMatFurBase, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorFurColour);
        else if (n.StartsWith(WarriorMatFur, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorFurColour);
        else if (n.StartsWith(WarriorMatPadded, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorPaddedColour);
        else if (n.StartsWith(WarriorMatWoolTrim, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorWoolTrimColour);
        else if (n.StartsWith(WarriorMatWool, StringComparison.OrdinalIgnoreCase))
            Tint(WarriorWoolColour);
        return WarriorMaterials[(m, man)] = dyed;
    }

    // ---------- The skin under it (CoverSkin) ----------

    static readonly Vector4 CoverWarriorTorso = new Vector4(0.945f, 1.320f, 0f, 0.20f),
        // Thigh cover starts at 0.86 instead of the old 0.715, which left a cut thigh visible at a run.
        CoverWarriorLegs = new Vector4(0.860f, 0.930f, 0f, 0.30f),
        CoverWarriorBoots = new Vector4(0.120f, 0.450f, 0f, 0.30f);
}

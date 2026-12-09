using System.Collections.Generic;
using UnityEngine;

// Scanned 2K surfaces (Poly Haven, CC0; see Assets/Terceros/LEEME.md) that stand in for the small grey textures drawn by
// code. A caller still asks for Furniture.Boards, Furniture.Masonry and so on with its own tint: ProceduralMesh.MaterialFor
// swaps the drawn texture for the scanned set of the same name when the set is in Resources, and keeps the drawn one when
// it is not. The maps are packed by herramientas/pbr_edificios.py: base (grey, AO baked in), OpenGL normal, and a mask
// whose alpha is smoothness (URP Lit "Metallic Alpha"). Only the _NORMALMAP and _METALLICSPECGLOSSMAP shader keywords are
// used, the same pair the armour materials ship, so a build keeps the variant.
public static class PbrSets
{
    public const string Folder = "Terceros/Edificios";

    // Metres one UV unit is taken to span on a mesh using these materials. Furniture finishes are laid out to exactly this
    // (Tile below); meshes with their own UVs (crypt, forest ruins, esplanade) run at 1.25 to 2.2 m per unit, close enough.
    public const float UvMetres = 2f;
    public const float NormalStrength = 1f;
    public const float SmoothnessScale = 1f; // multiplies the scanned smoothness
    const float BeamGloss = 0.35f;           // at full gloss the hall's beams mirrored the open sky, blue

    // Road strips map U across the street and V along it (Territory.AddRingStreet, GuildBootstrap main road).
    const float RoadUMetres = 8f;          // about one street width (TownTuning.RingStreetWidth)
    const float RoadVMetres = 1f / 0.15f;  // their V is metres * 0.15
    const float PlainDirtUvMetres = 4f;    // Territory.AddPolarBand: UV = metres * 0.25
    // The road textures carried their own colour and are used with a white material: these tints give it back.
    static readonly Color RoadTint = new Color(0.57f, 0.45f, 0.31f);
    static readonly Color PlainDirtTint = new Color(0.66f, 0.55f, 0.40f);

    readonly struct Use
    {
        public readonly string Id;
        public readonly float Metres; // side of one repeat of the scan in the world
        public readonly Vector2 Span; // metres one UV unit spans on the meshes that use this texture name
        public readonly Color Tint;
        public readonly float Gloss;  // multiplies the scanned smoothness
        public Use(string id, float metres, float spanU = UvMetres, float spanV = UvMetres, Color? tint = null, float gloss = SmoothnessScale)
        {
            Gloss = gloss;
            Id = id;
            Metres = metres;
            Span = new Vector2(spanU, spanV);
            Tint = tint ?? Color.white;
        }
    }

    // Name of the code-drawn texture -> the set that replaces it. Sizes are Poly Haven's own, except where noted.
    static readonly Dictionary<string, Use> Uses = new Dictionary<string, Use>
    {
        { "Veta", new Use("oak_veneer_01", 1.83f) },
        { "Viga", new Use("rough_wood", 1f, gloss: BeamGloss) }, // scanned at 0.5 m; doubled so a long beam does not repeat its cracks
        { "Corteza", new Use("bark_willow", 1f) },
        { "Tablones", new Use("wooden_planks", 2f) },
        { "Tablas", new Use("weathered_planks", 2f) },
        { "Revoque", new Use("plastered_wall", 2f) },
        { "Sillares", new Use("stone_brick_wall_001", 2.5f) },
        { "Adoquines", new Use("cobblestone_floor_08", 2f) },
        { "LosasCripta", new Use("large_floor_tiles_02", 3f) },
        { "Tierra", new Use("dirt_floor", 2.07f) },
        { "Textura camino", new Use("dirt_floor", 2.07f, RoadUMetres, RoadVMetres, RoadTint) },
        { "Textura tierra llana", new Use("dirt_floor", 2.07f, PlainDirtUvMetres, PlainDirtUvMetres, PlainDirtTint) },
        { "Pasto", new Use("leafy_grass", 2f) },
        { "Tejas", new Use("clay_roof_tiles_02", 2.5f) },
        { "Pizarra", new Use("roof_slates_03", 3f) },
        { "Paja", new Use("thatch_roof_angled", 0.54f) },
        { "Ladrillo", new Use("medieval_red_brick", 2f) },
        { "Tejido", new Use("rough_linen", 0.271f) },
        { "Roca", new Use("mossy_rock", 2f) },
        { "SillaresMusgo", new Use("mossy_stone_wall", 2.5f) },
        { "CortezaPino", new Use("pine_bark", 1f) },
        { "Lona", new Use("hessian_230", 0.6f) }, // burlap canvas: tents, wagon cover, hides, sacks, cloth bundles
        { "Cuero", new Use("brown_leather", 0.4f) }, // book covers, the Boss desk's leather (Poly Haven: 400 mm)
    };

    // Set id -> base, normal, mask; null when the set is not in Resources.
    static readonly Dictionary<string, Texture2D[]> Loaded = new Dictionary<string, Texture2D[]>();

    // Domain reload is off: forget what was missing, so sets imported between two plays are found.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Loaded.Clear();

    static bool Find(Texture texture, out Use use, out Texture2D[] maps)
    {
        maps = null;
        use = default;
        if (!texture || !Uses.TryGetValue(texture.name, out use)) return false;
        if (!Loaded.TryGetValue(use.Id, out maps) || (maps != null && !maps[0]))
        {
            var baseMap = Resources.Load<Texture2D>($"{Folder}/{use.Id}/{use.Id}_base");
            maps = baseMap
                ? new[] { baseMap, Resources.Load<Texture2D>($"{Folder}/{use.Id}/{use.Id}_nor"), Resources.Load<Texture2D>($"{Folder}/{use.Id}/{use.Id}_mask") }
                : null;
            Loaded[use.Id] = maps;
        }
        return maps != null;
    }

    public static bool Has(Texture texture) => Find(texture, out _, out _);

    // Metres one repeat of a finish's UVs must cover: UvMetres when a scanned set stands in (it then shows at its real
    // size on a part of any size), the caller's own tile for the drawn texture.
    public static float Tile(Texture texture, float tile) => Has(texture) ? UvMetres : tile;

    // Dresses a URP Lit material with the set that replaces the drawn texture. False (and nothing touched) when there is none.
    public static bool Apply(Material m, Texture texture)
    {
        if (!Find(texture, out var use, out var maps)) return false;
        m.SetTexture("_BaseMap", maps[0]);
        m.SetTextureScale("_BaseMap", new Vector2(use.Span.x / use.Metres, use.Span.y / use.Metres));
        m.color *= use.Tint;
        if (maps[1])
        {
            m.SetTexture("_BumpMap", maps[1]);
            m.SetFloat("_BumpScale", NormalStrength);
            m.EnableKeyword("_NORMALMAP");
        }
        if (maps[2])
        {
            m.SetTexture("_MetallicGlossMap", maps[2]); // RGB 0: no metal; alpha: smoothness
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetFloat("_Smoothness", use.Gloss);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        return true;
    }
}

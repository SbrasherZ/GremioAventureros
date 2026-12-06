using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// The surfaces of the assembled weapons (WeaponModel.Pieces.cs): 2K maps tinted per weapon, shared by tint.
public static partial class WeaponModel
{
    // Trims by rarity: what guards, pommels, rims and figures are made of, always apart from the blade's own metal.
    static readonly Color[][] TrimColors =
    {
        new[] { new Color(0.44f, 0.435f, 0.43f), new Color(0.50f, 0.49f, 0.48f) },
        new[] { new Color(0.56f, 0.57f, 0.60f), new Color(0.56f, 0.44f, 0.27f) },
        new[] { new Color(0.86f, 0.68f, 0.34f), new Color(0.80f, 0.80f, 0.82f) },
        new[] { new Color(0.84f, 0.84f, 0.88f), new Color(0.94f, 0.82f, 0.50f) },
        new[] { new Color(0.95f, 0.78f, 0.46f), new Color(0.62f, 0.68f, 0.80f) },
        new[] { new Color(0.80f, 0.62f, 0.28f), new Color(0.74f, 0.74f, 0.80f) },
    };
    static readonly Color[] LeatherColors =
    {
        new Color(0.42f, 0.25f, 0.14f), new Color(0.24f, 0.15f, 0.10f), new Color(0.36f, 0.10f, 0.08f), new Color(0.16f, 0.15f, 0.15f), new Color(0.30f, 0.26f, 0.16f),
    };
    static readonly Color RayskinColor = new Color(0.86f, 0.80f, 0.68f), CordColor = new Color(0.50f, 0.38f, 0.26f);
    static readonly Color PlankColor = new Color(0.50f, 0.40f, 0.29f), OakColor = new Color(0.42f, 0.30f, 0.19f); // over the grey scans of Terceros/Edificios
    static readonly Color[] Stones = { new Color(0.10f, 0.28f, 0.85f), new Color(0.80f, 0.08f, 0.10f), new Color(0.10f, 0.62f, 0.25f), new Color(0.55f, 0.15f, 0.80f) };
    static readonly string[] Painted = { "rojo", "azul", "verde", "negro", "crema" };

    const float FlatShade = 0.80f;          // the blade's flats under its metal's colour, so that the edge reads apart
    const float EdgeLight = 0.34f;          // how far the edge goes to white
    const float FlatGloss = 0.92f, EdgeGloss = 1f, TrimGloss = 0.92f; // of the metal map's smoothness (mean 0.86, its metal 0.9)
    const float MetalTiling = 4f, LeatherTiling = 5f, WoodTiling = 2.2f, WireTiling = 65.789f;
    const float MetalBump = 0.6f, LeatherBump = 0.8f, PaintBump = 0.8f, WoodBump = 0.9f;
    const float LeatherMapLevel = 0.74f;    // mean of the leather's own colour, taken out of the tint
    const float StoneGloss = 0.85f, StoneGlow = 0.12f; // a stone with no effect behind it barely glows
    const int LunarMetal = 4;
    static readonly Color MoonGlow = new Color(0.055f, 0.068f, 0.092f); // lunar metal by itself

    static readonly Dictionary<(Color, string), Material> kitMaterials = new Dictionary<(Color, string), Material>();
    static Material stoneMaterial;

    static Material MaterialOf(Slot slot, Weapon w, Choice c)
    {
        var metal = MaterialColor[Mathf.Clamp(w.Material, 0, MaterialColor.Length - 1)];
        var trims = TrimColors[Mathf.Clamp((int)w.Rarity, 0, TrimColors.Length - 1)];
        var trim = trims[c.Trim % trims.Length];
        bool katana = w.Family == WeaponFamily.Katana, moon = w.Material == LunarMetal;
        switch (slot)
        {
            case Slot.Metal: return MetalSurface(Dim(metal, FlatShade), FlatGloss, moon);
            case Slot.Edge: return MetalSurface(Color.Lerp(metal, Color.white, EdgeLight), EdgeGloss, moon);
            case Slot.Trim: return TrimSurface(trim);
            case Slot.Wire: return Textured(trim, "alambre", "Armas/texturas/alambre_base", "Armas/texturas/alambre_nor", "Armas/texturas/metal_ms", TrimGloss, WireTiling, 1);
            case Slot.Leather: return LeatherSurface(katana ? WrapColor[Mathf.Clamp(w.Detail, 0, WrapColor.Length - 1)] : LeatherColors[c.Leather % LeatherColors.Length]);
            case Slot.Leather2: return LeatherSurface(katana ? RayskinColor : CordColor);
            case Slot.Wood: return w.Rarity < Rarity.Rare ? WoodSurface("rough_wood", PlankColor) : WoodSurface("oak_veneer_01", OakColor);
            case Slot.Paint: return PaintSurface(Painted[c.Paint]);
            case Slot.Paint2: return PaintSurface(Painted[c.Paint2]);
            default: return StoneSurface();
        }
    }

    static Material MetalSurface(Color tint, float gloss, bool moon = false) =>
        Textured(tint, moon ? "luna" : "metal", "Armas/texturas/metal_base", "Armas/texturas/metal_nor", "Armas/texturas/metal_ms", gloss, MetalTiling, MetalBump, moon ? MoonGlow : (Color?)null);

    // Scanned metal and leather for code-built armour, enemies and fittings (FurnitureKit projects UVs in metres): the same maps as the
    // weapons, matte enough not to read as plastic. Separate cache names, since Textured keys on tint and name only.
    const float ArmourMetalGloss = 0.55f;
    internal static Finish ArmourMetal(Color tint) =>
        new Finish(Textured(tint, "metal armadura", "Armas/texturas/metal_base", "Armas/texturas/metal_nor", "Armas/texturas/metal_ms", ArmourMetalGloss, MetalTiling, MetalBump), 1);
    internal static Finish ArmourLeather(Color tint) => new Finish(LeatherSurface(tint), 1);

    static Material TrimSurface(Color tint) =>
        Textured(tint, "adorno", "Armas/texturas/adorno_base", "Armas/texturas/metal_nor", "Armas/texturas/metal_ms", TrimGloss, MetalTiling, MetalBump);

    static Material LeatherSurface(Color tint) =>
        Textured(tint / LeatherMapLevel, "cuero", "Armas/texturas/cuero_base", "Armas/texturas/cuero_nor", "Armas/texturas/cuero_ms", 1, LeatherTiling, LeatherBump);

    static Material WoodSurface(string scan, Color tint)
    {
        string path = "Terceros/Edificios/" + scan + "/" + scan;
        return Textured(tint, scan, path + "_base", path + "_nor", path + "_mask", 1, WoodTiling, WoodBump);
    }

    static Material PaintSurface(string paint) =>
        Textured(Color.white, paint, "Armas/texturas/pintura_" + paint, "Armas/texturas/pintura_nor", "Armas/texturas/pintura_ms", 1, 1, PaintBump);

    static Material Textured(Color tint, string name, string colour, string normal, string mask, float gloss, float tiling, float bump, Color? glow = null)
    {
        tint.a = 1;
        if (kitMaterials.TryGetValue((tint, name), out var m) && m) return m;
        m = new Material(MaterialFor(Color.white, 0, glow ?? Color.black, false, null, gloss)) { name = "Arma " + name, color = tint };
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>(colour));
        m.SetTexture("_BumpMap", Resources.Load<Texture2D>(normal));
        m.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(mask)); // red: metal; alpha: smoothness
        m.SetFloat("_BumpScale", bump);
        m.SetFloat("_SmoothnessTextureChannel", 0);
        m.SetTextureScale("_BaseMap", Vector2.one * tiling);
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        return kitMaterials[(tint, name)] = m;
    }

    // One material for every stone and inlay: its maps are a strip of the effects' colours and the plain stones', and the UV picks one.
    static Material StoneSurface()
    {
        if (stoneMaterial) return stoneMaterial;
        int cells = EffectColor.Length + Stones.Length;
        Texture2D Strip(string name) => new Texture2D(cells, 1, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Texture2D colour = Strip("Gemas"), glow = Strip("Brillo de gemas");
        for (int i = 0; i < cells; i++)
        {
            bool effect = i < EffectColor.Length;
            var c = effect ? EffectColor[i] : Stones[i - EffectColor.Length];
            colour.SetPixel(i, 0, c);
            glow.SetPixel(i, 0, effect ? c : c * StoneGlow);
        }
        colour.Apply(false, true);
        glow.Apply(false, true);
        stoneMaterial = new Material(MaterialFor(Color.white, 0, Color.white * RuneGlow, false, null, StoneGloss)) { name = "Arma gemas" };
        stoneMaterial.SetTexture("_BaseMap", colour);
        stoneMaterial.SetTexture("_EmissionMap", glow);
        return stoneMaterial;
    }

    static int EffectCell(Weapon w, int i) => w.Effects[i].type;
    static int StoneCell(int roll) => EffectColor.Length + roll % Stones.Length;
    static Vector2 Cell(int cell) => new Vector2((cell + 0.5f) / (EffectColor.Length + Stones.Length), 0.5f);
}

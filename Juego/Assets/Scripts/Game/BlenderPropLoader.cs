using System.Collections.Generic;
using UnityEngine;
using static ProceduralMesh;

// Loads Blender-authored FBX models from Resources/Modelos/ and binds their material slots
// to the project's shared 2K URP Lit PBR textures (diffuse + normal maps).
public static class BlenderPropLoader
{
    static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

    public static GameObject Instantiate(string resourcePath, string instanceName = null, float scale = 1f)
    {
        var prefab = Resources.Load<GameObject>(resourcePath);
        if (!prefab) return null;
        var go = Object.Instantiate(prefab);
        // A model of a single mesh carries its own height and turn on the root, which every caller then overwrites when it puts
        // the piece in place: the rack sank a metre and the anvil lay on its side. The mesh goes under a clean root.
        if (go.TryGetComponent<MeshFilter>(out _))
        {
            var root = new GameObject(go.name);
            go.name = "Malla";
            go.transform.SetParent(root.transform, false);
            go = root;
        }
        // The chairs were modelled with the back on the side a sitter faces (-z), the Boss's desk with its drawers on the visitors' side.
        if (resourcePath.Contains("/Silla_") || resourcePath.Contains("/SillonJefe_") || resourcePath.Contains("/EscritorioJefe_"))
            foreach (Transform child in go.transform) child.RotateAround(go.transform.position, Vector3.up, 180f);
        if (!string.IsNullOrEmpty(instanceName)) go.name = instanceName;
        if (Mathf.Abs(scale - 1f) > 1e-4f) go.transform.localScale = Vector3.one * scale;
        BindMaterials(go);
        return go;
    }

    public static Transform FindChildRecursive(Transform root, string name)
    {
        if (!root) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindChildRecursive(root.GetChild(i), name);
            if (found) return found;
        }
        return null;
    }

    static void BindMaterials(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int r = 0; r < renderers.Length; r++)
        {
            var rend = renderers[r];
            var mats = rend.sharedMaterials;
            if (mats == null || mats.Length == 0) continue;
            bool changed = false;
            var mapped = new Material[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                string key = mats[i] ? mats[i].name : "";
                int inst = key.IndexOf(" (Instance)");
                if (inst >= 0) key = key.Substring(0, inst);
                var bound = ResolveMaterial(key);
                if (bound)
                {
                    mapped[i] = bound;
                    changed = true;
                }
                else
                {
                    mapped[i] = mats[i];
                }
            }
            if (changed) rend.sharedMaterials = mapped;
        }
    }

    static Material ResolveMaterial(string matName)
    {
        if (string.IsNullOrEmpty(matName)) return null;
        if (MatCache.TryGetValue(matName, out var cached) && cached) return cached;

        Material m = matName switch
        {
            // Woods
            "ChestWood2K" or "WoodA" or "GuildWood" or "WoodOak" or "WallWood" or "WoodBlock" or "PodiumOak" or "Firewood" => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", "Terceros/Edificios/oak_veneer_01/oak_veneer_01_nor", new Color(0.92f, 0.78f, 0.62f), 0f, 0.28f),
            "DarkWoodA" or "GuildDarkWood" or "WoodDark" or "WallDarkWood" => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", "Terceros/Edificios/oak_veneer_01/oak_veneer_01_nor", new Color(0.54f, 0.36f, 0.24f), 0f, 0.26f),
            "ChestNobleWood2K" or "WoodB" or "GuildNobleWood" => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", "Terceros/Edificios/oak_veneer_01/oak_veneer_01_nor", new Color(0.66f, 0.34f, 0.20f), 0f, 0.48f),
            "DarkWoodB" or "GuildNobleDark" => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", "Terceros/Edificios/oak_veneer_01/oak_veneer_01_nor", new Color(0.36f, 0.18f, 0.10f), 0f, 0.45f),
            "CampBark2K" => MakePbr(matName, "Terceros/Edificios/pine_bark/pine_bark_base", "Terceros/Edificios/pine_bark/pine_bark_nor", new Color(0.80f, 0.70f, 0.60f), 0f, 0.15f),

            // Stones & Rocks
            "CampRock2K" => MakePbr(matName, "Terceros/Cueva/modelos/boulder_01/textures/boulder_01_diff_2k", "Terceros/Cueva/modelos/boulder_01/textures/boulder_01_nor_gl_2k", new Color(0.84f, 0.82f, 0.78f), 0f, 0.15f),
            "CampAsh2K" => MakePbr(matName, "Terceros/Cueva/texturas/dark_rock/dark_rock_diff_2k", "Terceros/Cueva/texturas/dark_rock/dark_rock_nor_gl_2k", new Color(0.32f, 0.30f, 0.30f), 0f, 0.08f),
            "AltarStone2K" or "Stone" or "CounterStone" or "WallStone" or "WallAshlar" or "HearthStone" => MakePbr(matName, "Terceros/Edificios/stone_brick_wall_001/stone_brick_wall_001_base", "Terceros/Edificios/stone_brick_wall_001/stone_brick_wall_001_nor", new Color(0.76f, 0.74f, 0.70f), 0f, 0.18f),
            "StoneDark" => MakePbr(matName, "Terceros/Edificios/stone_brick_wall_001/stone_brick_wall_001_base", "Terceros/Edificios/stone_brick_wall_001/stone_brick_wall_001_nor", new Color(0.50f, 0.49f, 0.47f), 0f, 0.18f),

            // Metals
            "ChestIron2K" or "CastIron2K" or "IronA" or "GuildIron" or "Iron" or "WallIron" or "AnvilIron" or "CauldronIron" => MakePbr(matName, "Armaduras/texturas/acero_base", "Armaduras/texturas/acero_nor", new Color(0.30f, 0.32f, 0.36f), 0.88f, 0.56f),
            "ChestBrass2K" or "BrassA" or "GuildBrass" or "AltarGold2K" or "ChestBronze2K" or "BronzeB" or "GuildBronze" or "BrassBand" => MakePbr(matName, "Armaduras/texturas/acero_borde_base", "Armaduras/texturas/acero_borde_nor", new Color(0.90f, 0.70f, 0.28f), 0.92f, 0.70f),
            "ChestGold2K" or "GoldB" or "GuildGold" or "Gold" or "WallGold" or "PodiumGold" => MakePbr(matName, "Armaduras/texturas/acero_borde_base", "Armaduras/texturas/acero_borde_nor", new Color(0.96f, 0.78f, 0.32f), 0.94f, 0.74f),

            // Leather, Linen, Paper, Books, Rope
            "PodiumVelvet" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.58f, 0.09f, 0.14f), 0f, 0.12f),
            "ChestLining2K" or "Leather" or "GuildLeather" or "BookLeather" => MakePbr(matName, "Terceros/Edificios/brown_leather/brown_leather_base", "Terceros/Edificios/brown_leather/brown_leather_nor", new Color(0.55f, 0.32f, 0.18f), 0f, 0.28f),
            "BookRed" => MakePbr(matName, "Terceros/Edificios/brown_leather/brown_leather_base", "Terceros/Edificios/brown_leather/brown_leather_nor", new Color(0.72f, 0.16f, 0.14f), 0f, 0.28f),
            "BookBlue" => MakePbr(matName, "Terceros/Edificios/brown_leather/brown_leather_base", "Terceros/Edificios/brown_leather/brown_leather_nor", new Color(0.16f, 0.28f, 0.62f), 0f, 0.28f),
            "BookGreen" => MakePbr(matName, "Terceros/Edificios/brown_leather/brown_leather_base", "Terceros/Edificios/brown_leather/brown_leather_nor", new Color(0.16f, 0.46f, 0.24f), 0f, 0.28f),
            "ChestVelvet2K" or "Blanket" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.62f, 0.16f, 0.16f), 0f, 0.14f),
            "Linen" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.94f, 0.90f, 0.82f), 0f, 0.12f),
            "Rope" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.74f, 0.62f, 0.44f), 0f, 0.14f),
            "WaxSeal" => MakePbr(matName, null, null, new Color(0.72f, 0.12f, 0.12f), 0f, 0.65f),
            "ClothA" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.62f, 0.14f, 0.14f), 0f, 0.15f),
            "ClothB" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.14f, 0.24f, 0.52f), 0f, 0.18f),
            "PaperW" or "Parchment" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", null, new Color(0.94f, 0.88f, 0.74f), 0f, 0.12f),
            "PaperG" => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", null, new Color(0.95f, 0.84f, 0.56f), 0f, 0.14f),

            // Glass & Bottles & Potions
            "BottleGreen" => MakePbr(matName, null, null, new Color(0.12f, 0.42f, 0.16f), 0.05f, 0.88f),
            "BottleAmber" => MakePbr(matName, null, null, new Color(0.60f, 0.28f, 0.06f), 0.05f, 0.86f),
            "Cork" => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", null, new Color(0.62f, 0.44f, 0.26f), 0f, 0.15f),
            "PotionRed" => MakeEmissive(matName, new Color(0.78f, 0.10f, 0.14f), new Color(0.78f, 0.10f, 0.14f) * 0.45f),
            "PotionBlue" => MakeEmissive(matName, new Color(0.10f, 0.38f, 0.88f), new Color(0.10f, 0.38f, 0.88f) * 0.45f),
            "PotionGreen" => MakeEmissive(matName, new Color(0.12f, 0.68f, 0.28f), new Color(0.12f, 0.68f, 0.28f) * 0.45f),
            "PotionAmber" => MakeEmissive(matName, new Color(0.88f, 0.56f, 0.10f), new Color(0.88f, 0.56f, 0.10f) * 0.45f),
            "WaterPool" => MakePbr(matName, null, null, new Color(0.18f, 0.62f, 0.78f), 0.12f, 0.94f),
            "WaterFoam" => MakeGlass(matName, new Color(0.76f, 0.88f, 0.94f, 0.28f), 0.95f),
            "RoofSlate" => MakePbr(matName, "Terceros/Edificios/roof_slates_03/roof_slates_03_base", "Terceros/Edificios/roof_slates_03/roof_slates_03_nor", new Color(0.68f, 0.70f, 0.76f), 0f, 0.28f),
            "RoofClay" => MakePbr(matName, "Terceros/Edificios/clay_roof_tiles_02/clay_roof_tiles_02_base", "Terceros/Edificios/clay_roof_tiles_02/clay_roof_tiles_02_nor", new Color(0.84f, 0.54f, 0.38f), 0f, 0.25f),
            "Terracotta" => MakePbr(matName, null, null, new Color(0.74f, 0.38f, 0.24f), 0f, 0.42f),

            // Emissive
            "CoalEmber" or "EmberGlow" => MakeEmissive(matName, new Color(0.95f, 0.38f, 0.06f), new Color(1.0f, 0.36f, 0.06f) * 2.6f),
            "FlameCore" => MakeEmissive(matName, new Color(1.0f, 0.82f, 0.30f), new Color(1.0f, 0.76f, 0.22f) * 3.5f),
            "CoreCrystal" or "ManaGem" => MakeEmissive(matName, new Color(0.18f, 0.80f, 1.0f), new Color(0.20f, 0.82f, 1.0f) * 2.2f),
            "AppraisalGem" => MakeEmissive(matName, new Color(0.36f, 0.58f, 1.0f), new Color(0.32f, 0.56f, 1.0f) * 2.0f),
            "AppraisalGemGold" => MakeEmissive(matName, new Color(0.28f, 0.88f, 0.92f), new Color(0.24f, 0.85f, 0.95f) * 2.2f),
            "WarmLamp" or "WarmGlow" or "LanternGlassWarm" or "ShopLanternGlow" => MakeEmissive(matName, new Color(1.0f, 0.86f, 0.52f), new Color(1.0f, 0.74f, 0.25f) * 2.6f),

            // v0.2.6 Counters, Mission Board & Storage Rack
            "OakDark" or "WalnutDark" or "OakTrim" or "BoardFrameDark" or "RackPostDark"
                => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", "Terceros/Edificios/oak_veneer_01/oak_veneer_01_nor", new Color(0.46f, 0.30f, 0.20f), 0f, 0.32f),
            "OakPanel" or "MahoganyPanel" or "HoneyOak" or "CedarWarm" or "RackShelfPlank"
                => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", "Terceros/Edificios/oak_veneer_01/oak_veneer_01_nor", new Color(0.84f, 0.64f, 0.44f), 0f, 0.36f),
            "BoardFrameWalnut" or "RackPostWalnut" // the second look of the board and the rack: darker, redder wood
                => MakePbr(matName, "Terceros/Edificios/oak_veneer_01/oak_veneer_01_base", "Terceros/Edificios/oak_veneer_01/oak_veneer_01_nor", new Color(0.36f, 0.20f, 0.13f), 0f, 0.32f),
            "WarmCork" or "DeepCork"
                => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", null, new Color(0.56f, 0.40f, 0.24f), 0f, 0.08f),
            "PlinthStone" or "ShopBase"
                => MakePbr(matName, "Terceros/Edificios/stone_brick_wall_001/stone_brick_wall_001_base", "Terceros/Edificios/stone_brick_wall_001/stone_brick_wall_001_nor", new Color(0.58f, 0.56f, 0.53f), 0f, 0.20f),
            "CopperGold" or "MerchantBrass" or "BoardBrass" or "RackBrass"
                => MakePbr(matName, "Armaduras/texturas/acero_borde_base", "Armaduras/texturas/acero_borde_nor", new Color(0.90f, 0.70f, 0.28f), 0.92f, 0.70f),
            "GoldIngot"
                => MakePbr(matName, "Armaduras/texturas/acero_borde_base", "Armaduras/texturas/acero_borde_nor", new Color(0.98f, 0.80f, 0.26f), 0.95f, 0.78f),
            "SilverIngot"
                => MakePbr(matName, "Armaduras/texturas/acero_base", "Armaduras/texturas/acero_nor", new Color(0.86f, 0.88f, 0.92f), 0.94f, 0.80f),
            "WroughtIron" or "RackIron"
                => MakePbr(matName, "Armaduras/texturas/acero_base", "Armaduras/texturas/acero_nor", new Color(0.24f, 0.25f, 0.28f), 0.86f, 0.52f),
            "MerchantEmerald"
                => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.10f, 0.44f, 0.26f), 0f, 0.14f),
            "MerchantBurgundy"
                => MakePbr(matName, "Terceros/Edificios/rough_linen/rough_linen_base", "Terceros/Edificios/rough_linen/rough_linen_nor", new Color(0.54f, 0.12f, 0.18f), 0f, 0.14f),
            "LedgerLeather"
                => MakePbr(matName, "Terceros/Edificios/brown_leather/brown_leather_base", "Terceros/Edificios/brown_leather/brown_leather_nor", new Color(0.32f, 0.14f, 0.10f), 0f, 0.30f),
            "SealCrimson" or "BoardCrimson"
                => MakePbr(matName, null, null, new Color(0.68f, 0.12f, 0.12f), 0f, 0.60f),
            "CaseGlass"
                => MakeGlass(matName, new Color(0.84f, 0.94f, 0.97f, 0.28f), 0.95f),
            _ => null
        };

        if (m) MatCache[matName] = m;
        return m;
    }

    static Material MakePbr(string name, string basePath, string normalPath, Color tint, float metallic, float smoothness)
    {
        var baseTex = !string.IsNullOrEmpty(basePath) ? Resources.Load<Texture2D>(basePath) : null;
        var normTex = !string.IsNullOrEmpty(normalPath) ? Resources.Load<Texture2D>(normalPath) : null;
        var mat = new Material(MaterialFor(Color.white, metallic, Color.black, false, baseTex, smoothness))
        {
            name = $"Blender2K_{name}",
            color = tint,
        };
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (baseTex) mat.SetTexture("_BaseMap", baseTex);
        if (normTex)
        {
            mat.SetTexture("_BumpMap", normTex);
            mat.SetFloat("_BumpScale", 0.9f);
            mat.EnableKeyword("_NORMALMAP");
        }
        return mat;
    }

    internal static Material MakeGlass(string name, Color tint, float smoothness)
    {
        var mat = new Material(MaterialFor(tint, 0.05f, Color.black, true, null, smoothness)) { name = name };
        return mat;
    }

    static Material MakeEmissive(string name, Color baseColor, Color emission)
    {
        var mat = new Material(MaterialFor(baseColor, 0f, emission, false, null, 0.85f))
        {
            name = $"BlenderEm_{name}",
        };
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        return mat;
    }
}

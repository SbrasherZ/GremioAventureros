using UnityEngine;

// The downloaded goblin (Resources/Personajes/goblin.fbx, CC-BY 4.0 C. Anastasiadis, made ready by
// herramientas/blender/goblin_unity.py) as a body: the VRoid bones' names and a Humanoid avatar, so FigureClips and the
// figure's procedural arms drive it as they drive a person. It has no creator keys, painted clothes, hair or face: those
// calls do nothing on it. Its look follows the shared style (docs/borradores/enemigos_rango_e.md, «Un solo estilo»): the
// painted values in grey, tinted by the game, the sculpted normal maps, the scanned leather's grain over everything.
public sealed partial class HumanBody
{
    const string GoblinModelPath = "Personajes/goblin";
    const string GoblinMaps = "Personajes/goblin/";
    const string GrainMap = "Armas/texturas/cuero_nor"; // the weapons' scanned leather (WeaponModel.Surfaces)
    public const float GoblinBaseHeight = 1.225f;       // the model's own, ear tips included (goblin_unity.py prints it)
    const float GoblinSkinGloss = 0.12f, GoblinLeatherGloss = 0.3f, GoblinMetalGloss = 0.55f, GoblinMetallic = 0.8f;
    const float GoblinSkinBump = 1f, GoblinGearBump = 1f;
    const float SkinGrainTiling = 6f, GearGrainTiling = 4f; // repeats of the grain over each atlas
    const float SkinGrainBump = 1f, GearGrainBump = 0.8f;
    const float GoblinSkinSaturation = 0.7f; // of the caller's tint: the old shell's greens were toy-bright next to the scans
    const float GoblinEyeGlow = 2.2f;
    static readonly Color GoblinEyeYellow = new Color(0.95f, 0.85f, 0.35f); // multiplies the painted eyeball: a yellow sclera

    public bool Creature { get; private set; }
    public string ModelPath => Creature ? GoblinModelPath : Female ? FemaleModelPath : MaleModelPath;

    // What the goblin wears over its skin, chosen by the figure's tailor from its modifiers.
    public struct GoblinGear
    {
        public bool Shoulders, Bracers, MetalShoulders, MetalBracers;
        public Color Belt, Bracer, Shoulder;
        // Its own face and build, 0..1 per shape key of goblin_unity.py; Head and Chest scale those bones (1: as modelled).
        public float EarsLong, EarsShort, EarsDroop, NoseLong, NoseFlat, Jaw, Brow, Belly;
        public float Head, Chest;
        // Clothes from goblin references, cheap but read from afar (the author, 2026-12-06): the folk tale's pointed red cap,
        // a scavenged cooking pot for a helmet (the chief's with horns), a necklace of teeth.
        public GoblinHat Hat;
        public Color Cap;
        public bool Teeth;
    }

    public enum GoblinHat { None, Cap, Pot, HornedPot }

    // Measured on the model's rest pose (goblin_medidas.py; model metres, +Z forward): the skull's widest ring and the neck.
    static readonly Vector3 SkullRing = new Vector3(0, 1.15f, -0.02f), NeckRing = new Vector3(0, 0.955f, -0.03f);
    static readonly Vector2 SkullRadii = new Vector2(0.1f, 0.083f), NeckRadii = new Vector2(0.07f, 0.075f); // x, z
    const float CapTilt = 18, CapDroop = 55; // degrees back: the cap's base, then its floppy tip
    const int NecklaceTeeth = 7;
    static readonly Color PotSteel = new Color(0.56f, 0.54f, 0.5f), ToothBone = new Color(0.88f, 0.84f, 0.72f);

    public static HumanBody CreateGoblin(Transform parent, float height)
    {
        var prefab = Resources.Load<GameObject>(GoblinModelPath);
        if (prefab == null)
            throw new System.InvalidOperationException($"Goblin model resource not found at '{GoblinModelPath}'.");
        var instance = Instantiate(prefab, parent);
        instance.name = "Goblin";
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        var body = instance.AddComponent<HumanBody>();
        body.Creature = true;
        body.heightScale = height / GoblinBaseHeight;
        instance.transform.localScale = Vector3.one * body.heightScale;
        body.skinnedRenderer = body.Part("Goblin");
        body.cullOffscreen = IsNpcBody(instance.transform);
        foreach (var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)) body.SetOffscreenSkinning(r);
        body.CacheBones();
        body.legAngles = LegAngles.Create(body);
        body.neutralFootHeight = body.GetLowestFootWorldY() - instance.transform.position.y;
        return body;
    }

    SkinnedMeshRenderer Part(string name)
    {
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.name == name) return r;
        throw new System.InvalidOperationException($"Goblin model has no part '{name}'.");
    }

    // Skin tint, glowing eyes (null: plain yellow), gear, face and build: every material its own instance, freed with the body.
    public void DressGoblin(Color skin, Color? eye, GoblinGear gear)
    {
        void Key(string name, float w)
        {
            int i = skinnedRenderer.sharedMesh.GetBlendShapeIndex(name);
            if (i >= 0) skinnedRenderer.SetBlendShapeWeight(i, Mathf.Clamp01(w) * 100f);
            else Debug.LogWarning($"Goblin model has no shape key '{name}': re-export it (goblin_unity.py).");
        }
        Key("Orejas_Largas", gear.EarsLong);
        Key("Orejas_Cortas", gear.EarsShort);
        Key("Orejas_Caidas", gear.EarsDroop);
        Key("Nariz_Larga", gear.NoseLong);
        Key("Nariz_Chata", gear.NoseFlat);
        Key("Mandibula", gear.Jaw);
        Key("Ceja", gear.Brow);
        Key("Panza", gear.Belly);
        WearGoblinClothes(gear); // before the bones are scaled: the pieces scale with them
        // A broad chest carries broad shoulders and arms; the neck takes it back off the head.
        float chest = gear.Chest > 0 ? gear.Chest : 1f;
        SetBoneUniformScale("Chest", chest);
        SetBoneUniformScale("Neck", 1f / chest);
        SetBoneUniformScale("Head", gear.Head > 0 ? gear.Head : 1f);

        var eyes = Owned(Surface(GoblinMaps + "ojos_base", null, eye ?? GoblinEyeYellow, GoblinSkinGloss, 0, 0, 0, 0));
        if (eye is Color glow)
        {
            eyes.EnableKeyword("_EMISSION");
            eyes.SetTexture("_EmissionMap", eyes.GetTexture("_BaseMap"));
            eyes.SetColor("_EmissionColor", glow * GoblinEyeGlow);
        }
        float grey = skin.grayscale;
        skin = Color.Lerp(new Color(grey, grey, grey), skin, GoblinSkinSaturation);
        skinnedRenderer.sharedMaterials = new[]
        {
            Owned(Surface(GoblinMaps + "piel_base", GoblinMaps + "piel_nor", skin, GoblinSkinGloss, 0, GoblinSkinBump, SkinGrainTiling, SkinGrainBump)),
            eyes,
        };
        Part("Goblin_Cinto").sharedMaterial = Owned(Gear("cinto", gear.Belt, false));
        var bracers = Part("Goblin_Brazales");
        bracers.gameObject.SetActive(gear.Bracers);
        bracers.sharedMaterial = Owned(Gear("brazales", gear.Bracer, gear.MetalBracers));
        var shoulder = Owned(Gear("hombrera", gear.Shoulder, gear.MetalShoulders));
        foreach (var side in new[] { "Goblin_Hombrera_I", "Goblin_Hombrera_D" })
        {
            var r = Part(side);
            r.gameObject.SetActive(gear.Shoulders);
            r.sharedMaterial = shoulder;
        }
    }

    void WearGoblinClothes(GoblinGear gear)
    {
        static Vector2 V(float r, float y) => new Vector2(r, y);
        if (gear.Hat != GoblinHat.None)
        {
            var k = new FurnitureKit(0, null);
            var tilt = Quaternion.Euler(-CapTilt, 0, 0);
            var ring = new Vector3(SkullRadii.x, 1, SkullRadii.y);
            if (gear.Hat == GoblinHat.Cap)
            {
                var cloth = Furniture.Tinted(gear.Cap, Furniture.Weave, 0.12f, 0.08f);
                var crown = new[] { V(1.06f, -0.02f), V(1.05f, 0.02f), V(0.95f, 0.06f), V(0.78f, 0.1f), V(0.6f, 0.13f), V(0, 0.145f) }; // closed: seen from above it showed a hole
                k.Add(cloth, k.Temp(ProceduralMesh.Lathe(crown, 14)), SkullRing, tilt, ring);
                // The tip flops back from the top of the crown.
                var top = SkullRing + tilt * new Vector3(0, 0.115f, 0); // sunk into the crown
                var tip = new[] { V(0.074f, -0.01f), V(0.068f, 0.01f), V(0.05f, 0.07f), V(0.03f, 0.14f), V(0.012f, 0.2f), V(0, 0.23f) }; // wider than the crown top: the seam faces down, away from the player
                k.Add(cloth, k.Temp(ProceduralMesh.Lathe(tip, 10)), top, tilt * Quaternion.Euler(-CapDroop, 0, 0), new Vector3(1, 1, 0.85f));
            }
            else
            {
                var metal = WeaponModel.ArmourMetal(PotSteel);
                var bowl = new[] { V(1.12f, -0.03f), V(1.12f, 0.05f), V(1.05f, 0.1f), V(0.8f, 0.135f), V(0, 0.145f) };
                k.Add(metal, k.Temp(ProceduralMesh.Lathe(bowl, 16)), SkullRing, tilt, ring);
                var rim = new[] { V(1.25f, -0.03f), V(1.25f, -0.018f), V(1.12f, -0.018f) };
                k.Add(metal, k.Temp(ProceduralMesh.Lathe(rim, 16)), SkullRing, tilt, ring);
                // The pot's handle sticks out at one side; the chief's has a horn at each.
                k.Box(metal, SkullRing + tilt * new Vector3(0.135f, 0.03f, 0), new Vector3(0.05f, 0.015f, 0.03f), new Vector3(-CapTilt, 0, 0));
                if (gear.Hat == GoblinHat.HornedPot)
                {
                    var horn = Furniture.Tinted(ToothBone, Furniture.Plaster, 0.28f, 0.3f);
                    var shape = new[] { V(0.026f, 0), V(0.02f, 0.06f), V(0.011f, 0.12f), V(0, 0.17f) };
                    for (int s = -1; s <= 1; s += 2)
                        k.Add(horn, k.Temp(ProceduralMesh.Lathe(shape, 8)), SkullRing + tilt * new Vector3(s * 0.085f, 0.08f, 0), Quaternion.Euler(-10, 0, -s * 55), Vector3.one);
                }
            }
            Attach(k.Build("Sombrero"), "Head");
        }
        if (gear.Teeth)
        {
            var k = new FurnitureKit(0, null);
            var bone = Furniture.Tinted(ToothBone, Furniture.Plaster, 0.28f, 0.3f);
            var cord = WeaponModel.ArmourLeather(new Color(0.24f, 0.15f, 0.1f));
            var tooth = new[] { V(0.011f, 0), V(0.007f, 0.025f), V(0, 0.045f) };
            Vector3 At(float deg) => NeckRing + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * NeckRadii.x, 0, Mathf.Cos(deg * Mathf.Deg2Rad) * NeckRadii.y);
            for (int i = 0; i < NecklaceTeeth; i++)
            {
                float a = Mathf.Lerp(-70, 70, i / (NecklaceTeeth - 1f));
                k.Add(bone, k.Temp(ProceduralMesh.Lathe(tooth, 6)), At(a) + new Vector3(0, -0.005f, 0.006f), Quaternion.Euler(180 - 12, a, 0), Vector3.one);
            }
            for (int a = -80; a < 80; a += 20) k.Rod(cord, At(a), At(a + 20), 0.004f);
            Attach(k.Build("Collar"), "Neck");
        }
    }

    // A piece built in the model's rest frame, carried by a bone from now on.
    void Attach(GameObject piece, string bone)
    {
        piece.transform.SetParent(transform, false);
        piece.transform.SetParent(Bone(bone), true);
    }

    Material Owned(Material m)
    {
        ownedMaterials.Add(m);
        return m;
    }

    static Material Gear(string part, Color tint, bool metal) =>
        Surface(GoblinMaps + part + "_base", GoblinMaps + part + "_nor", tint, metal ? GoblinMetalGloss : GoblinLeatherGloss,
            metal ? GoblinMetallic : 0, GoblinGearBump, GearGrainTiling, GearGrainBump);

    // URP Lit: the grey value map tinted, the model's normal map, and the scanned grain as a detail normal.
    static Material Surface(string baseMap, string normalMap, Color tint, float gloss, float metallic, float bump, float grainTiling, float grainBump)
    {
        var m = new Material(ProceduralMesh.MaterialFor(Color.white, 0, Color.black, false, null, gloss)) { name = "Goblin " + baseMap, color = tint };
        m.SetFloat("_Metallic", metallic);
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>(baseMap));
        if (normalMap == null) return m;
        m.SetTexture("_BumpMap", Resources.Load<Texture2D>(normalMap));
        m.SetFloat("_BumpScale", bump);
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_DetailNormalMap", Resources.Load<Texture2D>(GrainMap));
        m.SetFloat("_DetailNormalMapScale", grainBump);
        m.SetTextureScale("_DetailAlbedoMap", Vector2.one * grainTiling); // the detail maps share this tiling
        m.EnableKeyword("_DETAIL_MULX2");
        return m;
    }
}

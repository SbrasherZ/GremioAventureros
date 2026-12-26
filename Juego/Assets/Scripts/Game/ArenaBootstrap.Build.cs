using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// The training yard, from code and the guild's own furniture kit: a sanded ring on a packed-earth floor framed by flagstones,
// stone walls with timber caps and buttresses, a closed gate to the south, torches and banners on the walls, weapon racks,
// barrels and crates in the corners, straw training dummies and archery targets along the sides. Open to the sky and lit by the sun.
public sealed partial class ArenaBootstrap
{
    const int YardSeed = 4242;
    const float Wall = 12.5f, WallHeight = 3.4f, WallThick = 0.6f, GateHalf = 1.8f;
    const float YardSunIntensity = 1.6f;
    static readonly Color YardSunColor = new Color(1f, 0.96f, 0.88f);

    void BuildYard()
    {
        var style = FurnitureStyle.FromSeed(YardSeed);
        var guildStyle = FurnitureStyle.FromSeed(YardSeed, CrestArt.Guild ?? Crest.FromSeed(YardSeed)); // the yard is the guild's: its banners too
        var root = new GameObject("Patio").transform;
        var k = new FurnitureKit(YardSeed, style);
        var earth = Furniture.Tinted(new Color(0.62f, 0.5f, 0.36f), Furniture.Dirt, 3f, 0.05f);
        var sand = Furniture.Tinted(new Color(0.86f, 0.76f, 0.56f), Furniture.Dirt, 2f, 0.05f);
        k.Box(earth, new Vector3(0, -0.05f, 0), new Vector3(80, 0.1f, 80));
        k.Box(style.Stone, new Vector3(0, -0.04f, 0), new Vector3(2 * Wall, 0.1f, 2 * Wall));
        k.Shape(sand, k.Temp(Lathe(new[] { new Vector2(Half + 0.3f, 0), new Vector2(Half + 0.2f, 0.02f), new Vector2(0, 0.025f) }, 48)), Vector3.zero);
        k.Shape(style.DarkWood, k.Temp(Ring(Half + 0.3f, 0.06f, 64)), new Vector3(0, 0.03f, 0), new Vector3(90, 0, 0));

        for (int side = 0; side < 4; side++) WallSide(k, side);
        Gate(k, style);
        Attach(k.Build("Muros"), root);

        // Torches on the buttresses, banners between them, a few props in the corners and along the sides.
        int n = 0;
        void Put(FurnitureType type, Vector3 at, float yaw, bool mounted = false, bool collide = true)
        {
            var piece = Furniture.Create(type, YardSeed + 31 * n++, type == FurnitureType.Banner ? guildStyle : style, mounted);
            if (collide && !mounted && Furniture.TakesFloor(type)) Furniture.AddCollider(piece);
            piece.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            piece.transform.SetParent(root, true);
        }
        float face = Wall - WallThick / 2;
        foreach (float x in new[] { -7.5f, 7.5f })
        {
            Put(FurnitureType.Torch, new Vector3(x, 0, face - 0.35f), 0, true);
            Put(FurnitureType.Torch, new Vector3(x, 0, -face + 0.35f), 180, true);
            Put(FurnitureType.Torch, new Vector3(face - 0.35f, 0, x), 90, true);
            Put(FurnitureType.Torch, new Vector3(-face + 0.35f, 0, x), -90, true);
        }
        foreach (float x in new[] { -5.5f, 0f, 5.5f }) Put(FurnitureType.Banner, new Vector3(x, 0, face), 0, true);
        Put(FurnitureType.Banner, new Vector3(face, 0, 0), 90, true);
        Put(FurnitureType.Banner, new Vector3(-face, 0, 0), -90, true);
        Put(FurnitureType.WeaponRack, new Vector3(-2.6f, 0, face - 0.45f), 180);
        Put(FurnitureType.WeaponRack, new Vector3(2.6f, 0, face - 0.45f), 180);
        Put(FurnitureType.Barrel, new Vector3(face - 0.7f, 0, face - 0.7f), 0);
        Put(FurnitureType.Crate, new Vector3(face - 0.9f, 0, -face + 0.9f), 20);
        Put(FurnitureType.Barrel, new Vector3(-face + 0.7f, 0, -face + 0.8f), 0);
        Put(FurnitureType.Crate, new Vector3(-face + 0.9f, 0, face - 0.9f), -15);
        Put(FurnitureType.Bench, new Vector3(-4.6f, 0, -face + 0.6f), 0);
        Put(FurnitureType.Bench, new Vector3(4.6f, 0, -face + 0.6f), 0);
        for (int i = 0; i < 3; i++) Dummy(root, style, new Vector3(face - 0.9f, 0, -5 + 3.2f * i), YardSeed + i);
        for (int i = 0; i < 2; i++) Target(root, style, new Vector3(-face + 0.7f, 0, -3 + 6 * i), YardSeed + 10 + i);

        Colliders(root);
        yardSun = Sun();
        yardSunBaseIntensity = yardSun ? yardSun.intensity : YardSunIntensity;
        yardSunBaseColor = yardSun ? yardSun.color : YardSunColor;
    }

    void WallSide(FurnitureKit k, int side)
    {
        var s = k.S;
        k.Push(Vector3.zero, side * 90);
        // Along x at z = +Wall in this frame, the yard towards -z. The south wall (side 2) leaves the gate open.
        float z = Wall;
        var runs = side == 2 ? new[] { (-Wall - WallThick / 2, -GateHalf), (GateHalf, Wall + WallThick / 2) } : new[] { (-Wall - WallThick / 2, Wall + WallThick / 2) };
        foreach (var (a, b) in runs)
        {
            float mid = (a + b) / 2, len = b - a;
            k.Box(s.Stone, new Vector3(mid, WallHeight / 2, z), new Vector3(len, WallHeight, WallThick));
            k.Box(s.DarkWood, new Vector3(mid, WallHeight + 0.1f, z), new Vector3(len, 0.2f, WallThick + 0.1f));
            // Crenels along the top.
            for (float x = a + 0.4f; x < b - 0.3f; x += 1.1f)
                k.Box(s.Stone, new Vector3(x + 0.25f, WallHeight + 0.45f, z + 0.1f), new Vector3(0.55f, 0.5f, WallThick * 0.6f));
        }
        // Buttresses on the yard side, where the torches hang.
        foreach (float x in new[] { -7.5f, 7.5f })
        {
            k.Box(s.Stone, new Vector3(x, WallHeight / 2 - 0.2f, z - WallThick / 2 - 0.2f), new Vector3(0.9f, WallHeight - 0.4f, 0.4f));
            k.Box(s.DarkWood, new Vector3(x, WallHeight - 0.35f, z - WallThick / 2 - 0.22f), new Vector3(1.0f, 0.15f, 0.46f));
        }
        k.Pop();
    }

    // A closed double gate of planks with iron bands under a timber lintel, in the south wall.
    void Gate(FurnitureKit k, FurnitureStyle s)
    {
        float z = -Wall;
        foreach (float side in new[] { -1f, 1f })
        {
            k.Box(s.DarkWood, new Vector3(side * (GateHalf + 0.15f), 1.9f, z), new Vector3(0.3f, 3.8f, WallThick + 0.15f));
            for (int i = 0; i < 6; i++) k.Box(s.Wood, new Vector3(side * (0.15f + i * 0.29f), 1.5f, z), new Vector3(0.28f, 3.0f, 0.1f));
            foreach (float y in new[] { 0.6f, 1.6f, 2.6f }) k.Box(s.Metal, new Vector3(side * GateHalf / 2, y, z - 0.07f), new Vector3(GateHalf - 0.1f, 0.08f, 0.02f));
        }
        k.Box(s.DarkWood, new Vector3(0, 3.15f, z), new Vector3(2 * GateHalf + 0.6f, 0.3f, WallThick + 0.15f));
        k.Box(s.Stone, new Vector3(0, 3.3f + 0.25f, z), new Vector3(2 * GateHalf, 0.5f, WallThick));
    }

    // A straw dummy on a post with a crossbar for arms and a sack for a head.
    static void Dummy(Transform root, FurnitureStyle s, Vector3 at, int seed)
    {
        var k = new FurnitureKit(seed, s);
        var straw = Furniture.Tinted(new Color(0.85f, 0.72f, 0.4f), Furniture.Weave, 0.2f, 0.05f);
        var sack = Furniture.Tinted(new Color(0.72f, 0.62f, 0.46f), Furniture.Weave, 0.2f, 0.05f);
        k.Rod(s.DarkWood, new Vector3(0, 0, 0), new Vector3(0, 1.75f, 0), 0.05f);
        k.Box(s.DarkWood, new Vector3(0, 0.05f, 0), new Vector3(0.7f, 0.1f, 0.12f));
        k.Box(s.DarkWood, new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.1f, 0.7f));
        k.Ball(straw, new Vector3(0, 1.15f, 0), new Vector3(0.42f, 0.7f, 0.32f));
        k.Beam(s.DarkWood, new Vector3(-0.45f, 1.38f, 0), new Vector3(0.45f, 1.38f, 0), 0.07f, 0.07f);
        k.Ball(straw, new Vector3(-0.42f, 1.38f, 0), new Vector3(0.14f, 0.14f, 0.14f));
        k.Ball(straw, new Vector3(0.42f, 1.38f, 0), new Vector3(0.14f, 0.14f, 0.14f));
        k.Ball(sack, new Vector3(0, 1.72f, 0), new Vector3(0.26f, 0.3f, 0.26f));
        k.Box(Furniture.Plain(new Color(0.45f, 0.1f, 0.08f)), new Vector3(0, 1.2f, -0.165f), new Vector3(0.14f, 0.14f, 0.01f));
        var go = k.Build("Muñeco de práctica");
        Furniture.AddCollider(go);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, -90, 0));
        go.transform.SetParent(root, true);
    }

    // A round straw target with painted rings, on a tripod, leaning back.
    static void Target(Transform root, FurnitureStyle s, Vector3 at, int seed)
    {
        var k = new FurnitureKit(seed, s);
        k.Push(new Vector3(0, 1.15f, 0), Quaternion.Euler(-12, 0, 0));
        var colours = new[] { new Color(0.85f, 0.75f, 0.45f), new Color(0.9f, 0.9f, 0.85f), new Color(0.2f, 0.35f, 0.7f), new Color(0.8f, 0.15f, 0.1f), new Color(0.95f, 0.8f, 0.2f) };
        for (int i = 0; i < colours.Length; i++)
            k.Shape(Furniture.Plain(colours[i], 0, 0.3f), k.Temp(Lathe(new[] { new Vector2(0.55f - 0.11f * i, 0), new Vector2(0.55f - 0.11f * i, 0.08f + 0.004f * i) }, 24)),
                Vector3.zero, new Vector3(-90, 0, 0));
        k.Pop();
        foreach (var leg in new[] { new Vector3(-0.45f, 0, 0.25f), new Vector3(0.45f, 0, 0.25f), new Vector3(0, 0, -0.55f) })
            k.Rod(s.DarkWood, leg, new Vector3(0, 1.35f, 0.05f), 0.035f);
        var go = k.Build("Diana");
        Furniture.AddCollider(go);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0));
        go.transform.SetParent(root, true);
    }

    static void Attach(GameObject child, Transform root) => child.transform.SetParent(root, false);

    static void Colliders(Transform root)
    {
        var go = new GameObject("Colisiones");
        go.transform.SetParent(root, false);
        void Box(Vector3 c, Vector3 size)
        {
            var b = go.AddComponent<BoxCollider>();
            b.center = c;
            b.size = size;
        }
        Box(new Vector3(0, -0.5f, 0), new Vector3(80, 1, 80));
        Box(new Vector3(0, 2.5f, Wall), new Vector3(2 * Wall + 1, 5, WallThick));
        Box(new Vector3(Wall, 2.5f, 0), new Vector3(WallThick, 5, 2 * Wall + 1));
        Box(new Vector3(-Wall, 2.5f, 0), new Vector3(WallThick, 5, 2 * Wall + 1));
        Box(new Vector3(0, 2.5f, -Wall), new Vector3(2 * Wall + 1, 5, WallThick)); // the gate is shut
    }

    // The scene's sun, set for a clear late morning; the sky's ambient does the rest. No fog in a yard this size.
    static Light Sun()
    {
        RenderSettings.fog = false;
        foreach (var l in FindObjectsByType<Light>())
        {
            if (l.type != LightType.Directional) continue;
            l.transform.rotation = Quaternion.Euler(52, -38, 0);
            l.intensity = YardSunIntensity;
            l.color = YardSunColor;
            l.shadows = LightShadows.Soft;
            return l;
        }
        var sun = new GameObject("Sol").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(52, -38, 0);
        sun.intensity = YardSunIntensity;
        sun.color = YardSunColor;
        sun.shadows = LightShadows.Soft;
        return sun;
    }

    // ---------- Outing room props and north gate ----------

    static readonly Vector3 GatePosition = new Vector3(0, 0, Wall - WallThick / 2 - 0.2f);
    GameObject gateRoot;
    MeshRenderer gatePortalRenderer, gatePadRenderer;
    Material gateClosedMat, gateOpenMat;
    GameObject roomProp;
    Transform chestLid, coreOrb;
    Light campfireLight;

    void EnsureOutingGate()
    {
        if (gateRoot) return;
        var style = FurnitureStyle.FromSeed(YardSeed);
        var k = new FurnitureKit(YardSeed, style);
        // Stone doorway frame on the north wall.
        k.Box(style.Stone, new Vector3(-1.35f, 1.5f, 0), new Vector3(0.35f, 3.0f, 0.4f));
        k.Box(style.Stone, new Vector3(1.35f, 1.5f, 0), new Vector3(0.35f, 3.0f, 0.4f));
        k.Box(style.DarkWood, new Vector3(0, 3.05f, 0), new Vector3(3.1f, 0.3f, 0.45f));
        gateRoot = k.Build("PuertaNorte");
        gateRoot.transform.position = GatePosition;

        gateClosedMat = CombatFx.Transparent(new Color(0.9f, 0.12f, 0.1f, 0.45f), new Color(1.4f, 0.12f, 0.1f));
        gateOpenMat = CombatFx.Transparent(new Color(0.15f, 0.9f, 0.25f, 0.45f), new Color(0.15f, 1.4f, 0.25f));

        var portal = new GameObject("Velo", typeof(MeshFilter), typeof(MeshRenderer));
        portal.transform.SetParent(gateRoot.transform, false);
        portal.transform.localPosition = new Vector3(0, 1.45f, 0);
        portal.transform.localScale = new Vector3(2.3f, 2.8f, 0.12f);
        portal.GetComponent<MeshFilter>().sharedMesh = cube;
        gatePortalRenderer = portal.GetComponent<MeshRenderer>();
        gatePortalRenderer.sharedMaterial = gateClosedMat;

        var pad = new GameObject("Umbral", typeof(MeshFilter), typeof(MeshRenderer));
        pad.transform.SetParent(gateRoot.transform, false);
        pad.transform.localPosition = new Vector3(0, 0.025f, -0.45f);
        pad.transform.localScale = new Vector3(2.4f, 0.04f, 0.9f);
        pad.GetComponent<MeshFilter>().sharedMesh = cube;
        gatePadRenderer = pad.GetComponent<MeshRenderer>();
        gatePadRenderer.sharedMaterial = gateClosedMat;

        gateRoot.SetActive(false);
    }

    void SetOutingGate(bool visible, bool open)
    {
        if (!gateRoot) return;
        gateRoot.SetActive(visible);
        if (!visible) return;
        var mat = open ? gateOpenMat : gateClosedMat;
        if (gatePortalRenderer) gatePortalRenderer.sharedMaterial = mat;
        if (gatePadRenderer) gatePadRenderer.sharedMaterial = mat;
    }

    void ClearRoomProp()
    {
        if (roomProp) Destroy(roomProp);
        roomProp = null;
        chestLid = null;
        coreOrb = null;
        campfireLight = null;
    }

    void SpawnCampfireProp()
    {
        ClearRoomProp();
        (roomProp, campfireLight) = BuildCampfireProp(Vector3.zero);
        Furniture.AddCollider(roomProp);
    }

    static (GameObject root, Light light) BuildCampfireProp(Vector3 at)
    {
        int variant = Mathf.Abs(Mathf.RoundToInt(at.x * 7f + at.z * 13f)) & 1;
        var fbx = BlenderPropLoader.Instantiate($"Modelos/Mazmorra/Fogata_v{variant}", "Hoguera");
        if (fbx)
        {
            fbx.transform.position = at;
            var lightGo = new GameObject("CampfireLight");
            lightGo.transform.SetParent(fbx.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.55f, 0.2f);
            pt.range = 8f;
            pt.intensity = 3.5f;
            pt.shadows = LightShadows.None;
            CombatFx.AttachFireFx(fbx.transform, new Vector3(0f, 0.18f, 0f), 0.72f, smoke: true);
            return (fbx, pt);
        }

        var style = FurnitureStyle.FromSeed(YardSeed);
        var k = new FurnitureKit(YardSeed + 101, style);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            k.Box(style.Stone, new Vector3(Mathf.Cos(a) * 0.55f, 0.09f, Mathf.Sin(a) * 0.55f), new Vector3(0.24f, 0.18f, 0.24f), new Vector3(0, a * Mathf.Rad2Deg, 0));
        }
        k.Rod(style.DarkWood, new Vector3(-0.35f, 0.06f, -0.15f), new Vector3(0.35f, 0.18f, 0.15f), 0.07f);
        k.Rod(style.DarkWood, new Vector3(-0.35f, 0.06f, 0.15f), new Vector3(0.35f, 0.18f, -0.15f), 0.07f);
        var embers = Furniture.Glow(new Color(0.95f, 0.32f, 0.06f), 1.8f);
        k.Ball(embers, new Vector3(0, 0.10f, 0), new Vector3(0.42f, 0.16f, 0.42f));
        k.Light(new Vector3(0, 0.6f, 0), new Color(1f, 0.55f, 0.2f), 8f, 3.5f);
        var root = k.Build("Hoguera");
        root.transform.position = at;
        var light = root.GetComponentInChildren<Light>();
        CombatFx.AttachFireFx(root.transform, new Vector3(0f, 0.16f, 0f), 0.72f, smoke: true);
        return (root, light);
    }

    void DimCampfireProp()
    {
        if (campfireLight) campfireLight.intensity = 0.8f;
    }

    void SpawnChestProp(Rarity rarity)
    {
        ClearRoomProp();
        (roomProp, chestLid) = BuildChestProp(Vector3.zero, rarity);
        Furniture.AddCollider(roomProp);
    }

    static (GameObject root, Transform lid) BuildChestProp(Vector3 at, Rarity rarity)
    {
        int variant = rarity >= Rarity.Rare ? 1 : 0;
        var fbx = BlenderPropLoader.Instantiate($"Modelos/Mazmorra/Cofre_v{variant}", "Cofre");
        if (fbx)
        {
            fbx.transform.position = at;
            var lidT = BlenderPropLoader.FindChildRecursive(fbx.transform, "Tapa");
            if (rarity >= Rarity.Uncommon)
            {
                var glowGo = new GameObject("ChestRarityLight");
                glowGo.transform.SetParent(fbx.transform, false);
                glowGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                var light = glowGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = WeaponModel.RarityColor[(int)rarity];
                light.range = 3.0f + (int)rarity * 0.75f;
                light.intensity = 0.7f + (int)rarity * 0.45f;
                light.shadows = LightShadows.None;
                if (rarity >= Rarity.Rare) AddChestLightPillar(fbx.transform, WeaponModel.RarityColor[(int)rarity], rarity);
            }
            return (fbx, lidT);
        }

        var style = FurnitureStyle.FromSeed(YardSeed);
        var k = new FurnitureKit(YardSeed + 202, style);
        k.Box(style.Wood, new Vector3(0, 0.24f, 0), new Vector3(0.95f, 0.48f, 0.62f));
        k.Box(style.Metal, new Vector3(-0.32f, 0.24f, 0), new Vector3(0.06f, 0.5f, 0.64f));
        k.Box(style.Metal, new Vector3(0.32f, 0.24f, 0), new Vector3(0.06f, 0.5f, 0.64f));
        var rarityColor = WeaponModel.RarityColor[(int)rarity];
        var accent = Furniture.Glow(rarityColor, rarity >= Rarity.Rare ? 2.2f : 1.4f);
        k.Box(accent, new Vector3(0, 0.36f, -0.32f), new Vector3(0.14f, 0.14f, 0.04f));
        if (rarity >= Rarity.Rare)
        {
            // Glowing side trim on Rare+ chests so they stand out in dark caves.
            k.Box(accent, new Vector3(-0.48f, 0.24f, 0), new Vector3(0.03f, 0.44f, 0.58f));
            k.Box(accent, new Vector3(0.48f, 0.24f, 0), new Vector3(0.03f, 0.44f, 0.58f));
        }
        var root = k.Build("Cofre");
        root.transform.position = at;

        // Separate hinged lid so opening the chest tilts it open.
        var lidKit = new FurnitureKit(YardSeed + 203, style);
        lidKit.Box(style.DarkWood, new Vector3(0, 0.08f, -0.31f), new Vector3(0.98f, 0.16f, 0.64f));
        lidKit.Box(style.Metal, new Vector3(-0.32f, 0.08f, -0.31f), new Vector3(0.07f, 0.18f, 0.66f));
        lidKit.Box(style.Metal, new Vector3(0.32f, 0.08f, -0.31f), new Vector3(0.07f, 0.18f, 0.66f));
        if (rarity >= Rarity.Uncommon)
            lidKit.Box(accent, new Vector3(0, 0.165f, -0.31f), new Vector3(0.94f, 0.025f, 0.06f));
        var lid = lidKit.Build("Tapa");
        lid.transform.SetParent(root.transform, false);
        lid.transform.localPosition = new Vector3(0, 0.48f, 0.31f);

        if (rarity >= Rarity.Uncommon)
        {
            var glowGo = new GameObject("ChestRarityLight");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            var light = glowGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = rarityColor;
            light.range = 3.0f + (int)rarity * 0.75f;
            light.intensity = 0.7f + (int)rarity * 0.45f;
            light.shadows = LightShadows.None;
            if (rarity >= Rarity.Rare) AddChestLightPillar(root.transform, rarityColor, rarity);
        }
        return (root, lid.transform);
    }

    static void AddChestLightPillar(Transform parent, Color color, Rarity rarity)
    {
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pillar.name = "ChestRarityPillar";
        Object.Destroy(pillar.GetComponent<Collider>());
        pillar.transform.SetParent(parent, false);
        float height = rarity >= Rarity.Legendary ? 6.5f : rarity >= Rarity.Epic ? 5.0f : 3.8f;
        pillar.transform.localPosition = new Vector3(0f, height * 0.5f + 0.3f, 0f);
        pillar.transform.localScale = new Vector3(0.32f, height * 0.5f, 0.32f);
        var r = pillar.GetComponent<Renderer>();
        if (r) r.sharedMaterial = CombatFx.Transparent(new Color(color.r, color.g, color.b, 0.14f), color * 1.15f);
    }

    void OpenChestProp()
    {
        if (chestLid) chestLid.localRotation = Quaternion.Euler(-75f, 0, 0);
    }

    void SpawnCoreProp()
    {
        ClearRoomProp();
        (roomProp, coreOrb) = BuildCoreProp(Vector3.zero);
        Furniture.AddCollider(roomProp);
    }

    static (GameObject root, Transform orb) BuildCoreProp(Vector3 at)
    {
        int variant = Mathf.Abs(Mathf.RoundToInt(at.x * 5f + at.z * 11f)) & 1;
        var fbx = BlenderPropLoader.Instantiate($"Modelos/Mazmorra/Nucleo_v{variant}", "Pedestal");
        if (fbx)
        {
            fbx.transform.position = at;
            var lightGo = new GameObject("CoreLight");
            lightGo.transform.SetParent(fbx.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.35f, 0.85f, 1f);
            light.range = 7f;
            light.intensity = 3.0f;
            light.shadows = LightShadows.None;
            var orbT = BlenderPropLoader.FindChildRecursive(fbx.transform, "Orbe");
            return (fbx, orbT);
        }

        var style = FurnitureStyle.FromSeed(YardSeed);
        var k = new FurnitureKit(YardSeed + 303, style);
        k.Box(style.Stone, new Vector3(0, 0.12f, 0), new Vector3(1.1f, 0.24f, 1.1f));
        k.Box(style.Stone, new Vector3(0, 0.66f, 0), new Vector3(0.55f, 0.85f, 0.55f));
        k.Box(style.DarkWood, new Vector3(0, 1.14f, 0), new Vector3(0.85f, 0.12f, 0.85f));
        k.Light(new Vector3(0, 1.65f, 0), new Color(0.35f, 0.85f, 1f), 7f, 3.0f);
        var root = k.Build("Pedestal");
        root.transform.position = at;

        var orb = new GameObject("Nucleo", typeof(MeshFilter), typeof(MeshRenderer));
        orb.transform.SetParent(root.transform, false);
        orb.transform.localPosition = new Vector3(0, 1.58f, 0);
        orb.transform.localScale = Vector3.one * 0.38f;
        orb.GetComponent<MeshFilter>().sharedMesh = sphere;
        orb.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(new Color(0.4f, 0.88f, 1f), 0.2f, new Color(0.6f, 1.5f, 2.2f), false);
        return (root, orb.transform);
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;

// Every piece of furniture the guild can hold. Built from code from a seed and the guild's style, like the weapons.
public enum FurnitureType
{
    Table, TableSet, Chair, Bench, Counter, MissionBoard, Bookcase, Barrel, Crate, Bar, WeaponRack, Crystal, Pedestal,
    Chandelier, Torch, Hearth, Banner, Rug, DisplayCase, Bed, BossChair, ManaLamp,
    PlazaBench, FlowerPot, FlowerPots, Planter, StreetLamp, BannerLamp, Fountain, GuildStatue, PlantedTree, EntranceArch,
    Mailbox, BossDesk,
    VisitorChair, ContractCabinet, MapTable, RealmOrb, TrophyCase, BeastSkull, TreasureChest, Hourglass, LiquorTable, BossPortrait,
    StoneBench, StonePlanter, SmallWell, AlchemyTable,
    StorageRack, ClassCrystal, PurificationAltar,
    BossTrophy, DisplayMannequin, TreasuryVault, TrainingDummy,
    RunicAnvil, KitchenHearth, AuctionPodium
}

// A surface: one shared material and the metres one repeat of its texture covers.
public readonly struct Finish
{
    public readonly Material Material;
    public readonly float Tile;
    public Finish(Material material, float tile) { Material = material; Tile = tile; }
}

// The look of one guild: its woods, stone, metal and dyes. Every piece takes its own seed inside it,
// so the whole hall looks made by one hand and two guilds do not look alike.
public sealed class FurnitureStyle
{
    public Finish Wood, DarkWood, Planks, Metal, Stone, Plaster, Cloth, Cloth2, Trim, Roof, Soot, Painted, Paper, Ink, Candle;
    public Color ClothColor, Cloth2Color, TrimColor, StoneColor;
    public float Heft;  // thickness: 0.85 slender .. 1.3 massive
    public int Legs;    // 0 square tapered, 1 turned, 2 chunky (trestles and slabs)
    public bool Studded; // iron brackets and studs on the furniture
    public AdventurersGuild.Core.Crest Crest; // the player's guild: its banners and shields carry it, its colours dye the cloth; null elsewhere

    static readonly Color[] Woods = { new Color(0.86f, 0.64f, 0.40f), new Color(0.52f, 0.34f, 0.21f), new Color(0.74f, 0.38f, 0.24f), new Color(0.70f, 0.58f, 0.44f) };
    static readonly Color[] Stones = { new Color(0.66f, 0.64f, 0.60f), new Color(0.84f, 0.74f, 0.56f), new Color(0.56f, 0.59f, 0.63f), new Color(0.86f, 0.82f, 0.72f) };
    static readonly Color[] Plasters = { new Color(0.98f, 0.90f, 0.74f), new Color(0.98f, 0.93f, 0.82f), new Color(0.97f, 0.82f, 0.60f) }; // warm: the sky's ambient is blue
    static readonly Color[] Dyes =
    {
        new Color(0.62f, 0.10f, 0.10f), new Color(0.14f, 0.24f, 0.56f), new Color(0.16f, 0.40f, 0.20f),
        new Color(0.82f, 0.56f, 0.16f), new Color(0.40f, 0.16f, 0.46f), new Color(0.10f, 0.42f, 0.45f),
    };
    static readonly Color[] Trims = { new Color(0.88f, 0.70f, 0.26f), new Color(0.92f, 0.87f, 0.72f), new Color(0.13f, 0.12f, 0.11f) };
    static readonly Color[] Roofs = { new Color(0.42f, 0.46f, 0.53f), new Color(0.72f, 0.36f, 0.22f), new Color(0.42f, 0.31f, 0.22f) };
    static readonly (Color color, float metallic, float smooth)[] Metals =
        { (new Color(0.30f, 0.30f, 0.32f), 0.7f, 0.45f), (new Color(0.80f, 0.60f, 0.30f), 0.85f, 0.6f), (new Color(0.16f, 0.16f, 0.17f), 0.6f, 0.35f) };

    static readonly Dictionary<(int seed, string crest), FurnitureStyle> Cache = new Dictionary<(int, string), FurnitureStyle>();

    // A new scene: every map and enemy seed would stay cached forever; only the styles of keepSeed (the yard's) are kept.
    internal static void ForgetAllBut(int keepSeed)
    {
        var keep = new List<KeyValuePair<(int, string), FurnitureStyle>>();
        foreach (var kv in Cache) if (kv.Key.seed == keepSeed) keep.Add(kv);
        Cache.Clear();
        foreach (var kv in keep) Cache.Add(kv.Key, kv.Value);
    }

    public static FurnitureStyle FromSeed(int seed, AdventurersGuild.Core.Crest crest = null)
    {
        var key = (seed, crest?.Key());
        // Domain reload is off in this project: a cached style can outlive its materials between play sessions.
        if (Cache.TryGetValue(key, out var s) && s.Wood.Material) return s;
        var r = new System.Random(seed);
        int wood = r.Next(Woods.Length), dark = (wood + 1 + r.Next(Woods.Length - 1)) % Woods.Length;
        int dye = r.Next(Dyes.Length), dye2 = (dye + 1 + r.Next(Dyes.Length - 1)) % Dyes.Length;
        var metal = Metals[r.Next(Metals.Length)];
        s = new FurnitureStyle
        {
            Heft = 0.85f + 0.45f * (float)r.NextDouble(),
            Legs = r.Next(3),
            Studded = r.NextDouble() < 0.5,
            ClothColor = Dyes[dye], Cloth2Color = Dyes[dye2], TrimColor = Trims[r.Next(Trims.Length)],
        };
        if (crest != null)
        {
            s.Crest = crest.Clone();
            s.ClothColor = CrestArt.ColorOf(crest.FieldColor);
            s.Cloth2Color = CrestArt.ColorOf(crest.Field == AdventurersGuild.Core.CrestField.Plain ? crest.BorderColor : crest.SecondColor);
            s.TrimColor = CrestArt.ColorOf(AdventurersGuild.Core.CrestRules.Contrast(crest.FigureColor, crest.FieldColor) >= TrimContrast ? crest.FigureColor
                : AdventurersGuild.Core.CrestRules.BestAgainst(crest.FieldColor));
        }
        var darkWood = Color.Lerp(Woods[dark], Color.black, 0.35f);
        s.Wood = Textured(Woods[wood], Furniture.Grain, 1f, 0.3f);
        s.DarkWood = Textured(darkWood, Furniture.Timber, 1f, 0.25f);
        s.Planks = Textured(Color.Lerp(Woods[wood], Woods[dark], 0.3f), Furniture.Boards, 2f, 0.2f);
        s.StoneColor = Stones[r.Next(Stones.Length)];
        s.Stone = Textured(s.StoneColor, Furniture.Masonry, 2f, 0.1f);
        s.Plaster = Textured(Plasters[r.Next(Plasters.Length)], Furniture.Plaster, 2f, 0.05f);
        s.Cloth = Textured(s.ClothColor, Furniture.Weave, 0.4f, 0.05f);
        s.Cloth2 = Textured(s.Cloth2Color, Furniture.Weave, 0.4f, 0.05f);
        s.Trim = Textured(s.TrimColor, Furniture.Weave, 0.4f, 0.1f);
        s.Roof = Textured(Roofs[r.Next(Roofs.Length)], Furniture.Shingles, 2f, 0.15f);
        s.Painted = Textured(Color.Lerp(s.ClothColor, Color.white, 0.15f), Furniture.Grain, 1f, 0.3f);
        s.Metal = WeaponModel.ArmourMetal(metal.color); // scanned iron for bands, studs, lamp posts
        s.Soot = Furniture.Plain(new Color(0.07f, 0.06f, 0.06f));
        s.Paper = Textured(new Color(0.98f, 0.93f, 0.80f), Furniture.Plaster, 0.5f, 0.05f);
        s.Ink = Furniture.Plain(new Color(0.18f, 0.14f, 0.12f));
        s.Candle = Furniture.Plain(new Color(0.95f, 0.90f, 0.78f), 0, 0.4f);
        return Cache[key] = s;
    }

    const double TrimContrast = 1.8; // the crest's figure colour trims the cloth when it shows on it

    static Finish Textured(Color c, Texture2D texture, float tile, float smooth) => new Finish(MaterialFor(c, 0, Color.black, false, texture, smooth), PbrSets.Tile(texture, tile));
}

public static partial class Furniture
{
    // Spanish names for the HUD and the scene, same order as FurnitureType.
    public static readonly string[] Names =
    {
        "Mesa de taberna", "Mesa con asientos", "Silla", "Banco", "Mostrador", "Tablón de misiones", "Estantería", "Barril", "Cajas",
        "Barra de taberna", "Armero", "Cristal de tasación", "Expositor", "Candelabro", "Antorcha", "Chimenea", "Estandarte", "Alfombra", "Vitrina", "Cama", "Sillón del Jefe",
        "Farol de maná",
        "Banco de plaza de madera", "Maceta con flores", "Macetas con flores", "Jardinera larga de madera", "Farol común", "Farol con estandarte",
        "Fuente chica", "Estatua del gremio", "Árbol plantado", "Arco de entrada con escudo",
        "Buzón", "Escritorio del Jefe",
        "Silla de visita", "Archivador de contratos", "Mesa de mapas", "Orbe del reino", "Vitrina de trofeos", "Cráneo de bestia",
        "Cofre del tesoro", "Reloj de arena", "Mesita de licores", "Retrato del Jefe",
        "Banco de plaza de piedra", "Jardinera larga de piedra", "Pozo chico", "Mesa de alquimia",
        "Estantería de almacén", "Cristal de vocación", "Altar de purificación",
        "Trofeo de jefe", "Maniquí de exhibición", "Bóveda del tesoro", "Muñeco de entrenamiento",
        "Yunque rúnico", "Fogón de cocina", "Podio de subastas",
    };

    // Pieces that do not take floor: they can sit under or over others and need no collider.
    public static bool TakesFloor(FurnitureType t) => t != FurnitureType.Rug && t != FurnitureType.Chandelier && !OnWall(t);

    // Pieces placed outdoors (square and roads); indoor pieces keep the room-only rules.
    public static bool IsOutdoor(FurnitureType t)
    {
        switch (t)
        {
            case FurnitureType.ManaLamp:
            case FurnitureType.PlazaBench:
            case FurnitureType.FlowerPot:
            case FurnitureType.FlowerPots:
            case FurnitureType.Planter:
            case FurnitureType.StreetLamp:
            case FurnitureType.BannerLamp:
            case FurnitureType.Fountain:
            case FurnitureType.GuildStatue:
            case FurnitureType.PlantedTree:
            case FurnitureType.EntranceArch:
            case FurnitureType.StoneBench:
            case FurnitureType.StonePlanter:
            case FurnitureType.SmallWell:
                return true;
            default:
                return false;
        }
    }

    public const float ShopCounterLength = 3f;
    public const float MissionBoardBottom = 0.78f; // hung on the wall, its lower edge at waist height

    // DisplayCase and EntranceArch stay in code: their models show neither the stock nor its signs, and span 3.7 m of a 14 to 18 m avenue.
    // Pieces modelled in Blender: the same model in every guild, whatever its style. The rest are built by code from the style.
    public static bool IsModelled(FurnitureType type) =>
        type is FurnitureType.TableSet or FurnitureType.FlowerPots || ModelPath(type, 0, false, 0f) != null;

    static string ModelPath(FurnitureType type, int variant, bool mounted, float width) => type switch
    {
        FurnitureType.Table => $"Modelos/Gremio/Mesa_v{variant}",
        FurnitureType.Chair => $"Modelos/Gremio/Silla_v{variant}",
        FurnitureType.Counter => width > 0.2f ? $"Modelos/Gremio/MostradorTienda_v{variant}" : $"Modelos/Gremio/MostradorMisiones_v{variant}",
        FurnitureType.MissionBoard => $"Modelos/Gremio/Tablon_v{variant}",
        FurnitureType.StorageRack => $"Modelos/Gremio/Almacen_v{variant}",
        FurnitureType.PurificationAltar => $"Modelos/Gremio/AltarPurificacion_v{variant}",
        FurnitureType.BossTrophy => $"Modelos/Gremio/TrofeoJefe_v{variant}",
        FurnitureType.DisplayMannequin => $"Modelos/Gremio/Maniqui_v{variant}",
        FurnitureType.TreasuryVault => $"Modelos/Gremio/Tesoro_v{variant}",
        FurnitureType.TrainingDummy => $"Modelos/Gremio/Muneco_v{variant}",
        FurnitureType.RunicAnvil => $"Modelos/Gremio/Yunque_v{variant}",
        FurnitureType.KitchenHearth => $"Modelos/Gremio/Fogon_v{variant}",
        FurnitureType.AuctionPodium => $"Modelos/Gremio/PodioSubasta_v{variant}",
        FurnitureType.Crystal => $"Modelos/Gremio/Cristal_v{variant}",
        FurnitureType.Bar => $"Modelos/Gremio/Barra_v{variant}",
        FurnitureType.BossDesk => $"Modelos/Gremio/EscritorioJefe_v{variant}",
        FurnitureType.BossChair => $"Modelos/Gremio/SillonJefe_v{variant}",
        FurnitureType.AlchemyTable => $"Modelos/Gremio/MesaAlquimia_v{variant}",
        FurnitureType.WeaponRack => $"Modelos/Gremio/Armero_v{variant}",
        FurnitureType.Bed => $"Modelos/Gremio/Cama_v{variant}",
        FurnitureType.Torch when mounted => $"Modelos/Gremio/Antorcha_v{variant}",
        FurnitureType.Torch => $"Modelos/Gremio/Brasero_v{variant}",
        FurnitureType.MapTable => $"Modelos/Gremio/MesaMapas_v{variant}",
        FurnitureType.Mailbox => $"Modelos/Gremio/Buzon_v{variant}",
        FurnitureType.Barrel => $"Modelos/Gremio/Barril_v{variant}",
        FurnitureType.Crate => $"Modelos/Gremio/Caja_v{variant}",
        FurnitureType.Bookcase => $"Modelos/Gremio/Estanteria_v{variant}",
        FurnitureType.Chandelier => $"Modelos/Gremio/Candelabro_v{variant}",
        FurnitureType.Fountain => $"Modelos/Gremio/Fuente_v{variant}",
        FurnitureType.StreetLamp => $"Modelos/Gremio/Farol_v{variant}",
        FurnitureType.PlazaBench => $"Modelos/Gremio/BancoPlaza_v{variant}",
        FurnitureType.SmallWell => $"Modelos/Gremio/Pozo_v{variant}",
        FurnitureType.Bench => $"Modelos/Gremio/BancoTaberna_v{variant}",
        FurnitureType.Pedestal => $"Modelos/Gremio/Expositor_v{variant}",
        FurnitureType.Hearth => $"Modelos/Gremio/Chimenea_v{variant}",
        FurnitureType.ContractCabinet => $"Modelos/Gremio/Archivador_v{variant}",
        FurnitureType.RealmOrb => $"Modelos/Gremio/OrbeReino_v{variant}",
        FurnitureType.TrophyCase => $"Modelos/Gremio/VitrinaTrofeos_v{variant}",
        FurnitureType.Hourglass => $"Modelos/Gremio/RelojArena_v{variant}",
        FurnitureType.LiquorTable => $"Modelos/Gremio/MesitaLicores_v{variant}",
        FurnitureType.VisitorChair => $"Modelos/Gremio/Silla_v{variant}",
        FurnitureType.TreasureChest => $"Modelos/Mazmorra/Cofre_v{variant}",
        FurnitureType.ManaLamp => $"Modelos/Gremio/FarolMana_v{variant}",
        FurnitureType.StoneBench => $"Modelos/Gremio/BancoPiedra_v{variant}",
        FurnitureType.FlowerPot => $"Modelos/Gremio/Maceta_v{variant}",
        FurnitureType.Planter => $"Modelos/Gremio/Jardinera_v{variant}",
        FurnitureType.StonePlanter => $"Modelos/Gremio/JardineraPiedra_v{variant}",
        _ => null
    };

    // mounted: hung on a wall (banner, torch) instead of standing on the floor; the back is then at z = 0, the front towards -z.
    // Pieces meant for walls (bookcase, hearth) always have their back at z = 0; the rest are centred on the origin.
    // notices: how many paper notices a mission board carries (the open contracts), or goods a display case shows (the units on
    // sale); -1: as many as its seed says. width > 0 overrides MissionBoard width for the wide wall-mounted guild board and also
    // sets the counter length. caseSigns: stall resource ids for DisplayCase (null entry for an empty stall).
    public static GameObject Create(FurnitureType type, int seed, FurnitureStyle style, bool mounted = false, int notices = -1, float width = 0, IReadOnlyList<string> caseSigns = null)
    {
        int variant = (seed & 1);
        if (type == FurnitureType.TableSet)
        {
            var set = BuildBlenderTableSet(variant, seed);
            if (set) return set;
        }
        if (type == FurnitureType.FlowerPots)
        {
            var cluster = BuildBlenderFlowerPots(variant, seed);
            if (cluster) return cluster;
        }
        if (type == FurnitureType.ClassCrystal)
        {
            var crystal = CreateClassCrystal(seed, style);
            crystal.name = Names[(int)type];
            return crystal;
        }
        string fbxPath = ModelPath(type, variant, mounted, width);
        if (fbxPath != null)
        {
            var fbx = BlenderPropLoader.Instantiate(fbxPath, Names[(int)type]);
            if (fbx)
            {
                if (type == FurnitureType.Counter && width > 0.2f && Mathf.Abs(width - 3.00f) > 0.05f)
                {
                    fbx.transform.localScale = new Vector3(width / 3.00f, 1f, 1f);
                }
                else if (type == FurnitureType.MissionBoard || (type == FurnitureType.Torch && mounted))
                {
                    // Always wrap so EnsureWallPropFacesFront / AlignBottomY / OffsetChildrenY transform the FBX mesh
                    // even when the imported FBX has its MeshFilter directly on the root object.
                    var propRoot = new GameObject(Names[(int)type]);
                    fbx.name = type == FurnitureType.MissionBoard ? "Marco" : "AntorchaMalla";
                    fbx.transform.SetParent(propRoot.transform, false);
                    if (type == FurnitureType.MissionBoard && width > 0.2f && Mathf.Abs(width - 2.15f) > 0.05f)
                        fbx.transform.localScale = new Vector3(width / 2.15f, 1f, 1f);
                    fbx = propRoot;
                }
                ConfigureBlenderProp(fbx, type, notices, mounted, seed, width);
                return fbx;
            }
        }

        var k = new FurnitureKit(seed, style, mounted);
        switch (type)
        {
            case FurnitureType.Table: Table(k); break;
            case FurnitureType.TableSet: TableSet(k); break;
            case FurnitureType.Chair: Chair(k, backed: notices > 0); break;
            case FurnitureType.Bench: Bench(k); break;
            case FurnitureType.Counter: Counter(k, width); break;
            case FurnitureType.MissionBoard: MissionBoard(k, notices, width); break;
            case FurnitureType.Bookcase: Bookcase(k); break;
            case FurnitureType.Barrel: Barrels(k); break;
            case FurnitureType.Crate: Crates(k); break;
            case FurnitureType.Bar: Bar(k); break;
            case FurnitureType.WeaponRack: WeaponRack(k); break;
            case FurnitureType.Crystal: Crystal(k); break;
            case FurnitureType.Pedestal: Pedestal(k); break;
            case FurnitureType.Chandelier: Chandelier(k); break;
            case FurnitureType.Torch: Torch(k); break;
            case FurnitureType.Hearth: Hearth(k); break;
            case FurnitureType.Banner: Banner(k); break;
            case FurnitureType.Rug: Rug(k); break;
            case FurnitureType.DisplayCase: DisplayCase(k, notices, caseSigns); break;
            case FurnitureType.Bed: Bed(k); break;
            case FurnitureType.BossChair: BossChair(k); break;
            case FurnitureType.ManaLamp: ManaLamp(k); break;
            case FurnitureType.PlazaBench: PlazaBench(k, stone: false); break;
            case FurnitureType.FlowerPot: FlowerPot(k); break;
            case FurnitureType.FlowerPots: FlowerPots(k); break;
            case FurnitureType.Planter: Planter(k, stone: false); break;
            case FurnitureType.StreetLamp: StreetLamp(k); break;
            case FurnitureType.BannerLamp: BannerLamp(k); break;
            case FurnitureType.Fountain: Fountain(k); break;
            case FurnitureType.GuildStatue: GuildStatue(k); break;
            case FurnitureType.PlantedTree: PlantedTree(k); break;
            case FurnitureType.EntranceArch: EntranceArch(k, width); break;
            case FurnitureType.Mailbox: Mailbox(k, notices > 0); break;
            case FurnitureType.BossDesk: BossDesk(k); break;
            case FurnitureType.VisitorChair: Chair(k, backed: true); break;
            case FurnitureType.ContractCabinet: ContractCabinet(k); break;
            case FurnitureType.MapTable: MapTable(k); break;
            case FurnitureType.RealmOrb: RealmOrb(k); break;
            case FurnitureType.TrophyCase: TrophyCase(k); break;
            case FurnitureType.BeastSkull: BeastSkull(k); break;
            case FurnitureType.TreasureChest: TreasureChest(k); break;
            case FurnitureType.Hourglass: Hourglass(k); break;
            case FurnitureType.LiquorTable: LiquorTable(k); break;
            case FurnitureType.BossPortrait: BossPortrait(k); break;
            case FurnitureType.StoneBench: PlazaBench(k, stone: true); break;
            case FurnitureType.StonePlanter: Planter(k, stone: true); break;
            case FurnitureType.SmallWell: SmallWell(k); break;
            case FurnitureType.AlchemyTable: AlchemyTable(k); break;
        }
        return k.Build(Names[(int)type]);
    }

    // Adds gameplay hooks (lights, fire FX, seats, ceiling/wall vertical offsets, foliage, notices, storage tiers, and mailbox flag pivot) to Blender FBX props.
    static void ConfigureBlenderProp(GameObject root, FurnitureType type, int notices, bool mounted, int seed, float width = 0f)
    {
        switch (type)
        {
            case FurnitureType.Counter:
                if (width > 0.2f)
                    AddPointLight(root.transform, new Vector3(1.28f, 1.62f, -0.02f), WarmLight, 5.2f, 1.5f, false);
                else
                {
                    AddPointLight(root.transform, new Vector3(-2.15f, 1.64f, -0.05f), WarmLight, 5.2f, 1.4f, false);
                    AddPointLight(root.transform, new Vector3(2.15f, 1.64f, -0.05f), WarmLight, 5.2f, 1.4f, false);
                }
                break;

            case FurnitureType.MissionBoard:
                EnsureWallPropFacesFront(root.transform);
                AlignBottomY(root.transform, MissionBoardBottom);
                AttachBlenderMissionNotices(root, notices, width, seed);
                break;

            case FurnitureType.StorageRack:
                root.AddComponent<StorageRackVisual>().BuildTiers(seed);
                break;

            case FurnitureType.AuctionPodium: // its model faces +z; furniture faces -z
                root.transform.GetChild(0).RotateAround(root.transform.position, Vector3.up, 180f);
                break;

            case FurnitureType.BossTrophy:
                AlignBottomY(root.transform, 0f);
                break;

            case FurnitureType.PurificationAltar:
                AddPointLight(root.transform, new Vector3(0f, 1.85f, 0f), new Color(0.28f, 0.86f, 1.0f), 6.5f, 2.2f, false);
                break;

            case FurnitureType.TreasuryVault:
                root.AddComponent<TreasuryVaultVisual>().BuildTiers();
                break;

            case FurnitureType.Chair:
            case FurnitureType.VisitorChair:
                AddSeatMarker(root.transform, ChairBackTop);
                break;
            case FurnitureType.BossChair:
                AddSeatMarker(root.transform, new Vector3(0f, 0.48f, 0.17f));
                break;

            case FurnitureType.PlazaBench:
            case FurnitureType.Bench:
            case FurnitureType.StoneBench:
                foreach (float x in new[] { -0.50f, 0f, 0.50f })
                    AddSeatMarker(root.transform, new Vector3(x, 0.48f, 0.14f));
                break;

            case FurnitureType.Hearth:
                CombatFx.AttachFireFx(root.transform, new Vector3(0f, 0.28f, -0.44f), 0.55f, true);
                AddPointLight(root.transform, new Vector3(0f, 0.62f, -0.95f), new Color(1f, 0.55f, 0.25f), 8f, 3.0f, false);
                break;

            case FurnitureType.RealmOrb:
                AddPointLight(root.transform, new Vector3(0f, 1.32f, 0f), new Color(0.28f, 0.80f, 1.0f), 3.0f, 1.2f, false);
                break;

            case FurnitureType.ManaLamp:
                AddPointLight(root.transform, new Vector3(0f, 2.70f, 0f), new Color(0.32f, 0.84f, 1.0f), ManaLampLightRange, ManaLampLightIntensity, true);
                break;

            case FurnitureType.FlowerPot:
                SpawnPotFoliage(root.transform, new Vector3(0f, 0.43f, 0f), 0.46f, 0.24f, new System.Random(seed));
                break;

            case FurnitureType.Planter:
            case FurnitureType.StonePlanter:
                SpawnPlanterFoliage(root.transform, 1.44f, 0.36f, 0.48f, new System.Random(seed));
                break;

            case FurnitureType.Torch:
                if (mounted)
                {
                    EnsureWallPropFacesFront(root.transform);
                    OffsetChildrenY(root.transform, 1.75f);
                    CombatFx.AttachFireFx(root.transform, new Vector3(0f, 1.75f + 0.62f, -0.28f), 0.22f, false);
                }
                else
                {
                    CombatFx.AttachFireFx(root.transform, new Vector3(0f, 1.48f, 0f), 0.40f, true);
                }
                break;

            case FurnitureType.Chandelier:
                OffsetChildrenY(root.transform, 2.36f);
                AddPointLight(root.transform, new Vector3(0f, 2.90f, 0f), WarmLight, 13f, 3.2f, false);
                root.AddComponent<HangingChain>();
                break;

            case FurnitureType.StreetLamp:
                AddPointLight(root.transform, new Vector3(0f, 2.66f, 0f), WarmLight, StreetLampLightRange, StreetLampLightIntensity, true);
                break;

            case FurnitureType.Mailbox:
            {
                var flag = new GameObject(MailboxFlagName);
                flag.transform.SetParent(root.transform, false);
                flag.transform.localPosition = new Vector3(0.225f, 1.15f, -0.06f);
                foreach (var name in new[] { "FlagArm", "FlagTip" })
                {
                    var part = FindDeepChild(root.transform, name);
                    if (part) part.SetParent(flag.transform, true);
                }
                flag.transform.localRotation = notices > 0 ? MailboxFlagUpRot : MailboxFlagDownRot;
                break;
            }
        }
    }

    // Guarantees wall-mounted Blender FBX props (MissionBoard, Torch) protrude toward -Z (into the room)
    // and sit flush against z <= 0 so they never clip behind plaster walls or stone plinths.
    public static void EnsureWallPropFacesFront(Transform root)
    {
        if (!root) return;
        float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;
        bool any = false;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            var b = mf.sharedMesh.bounds;
            Vector3 c = b.center, e = b.extents;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 localPt = root.InverseTransformPoint(mf.transform.TransformPoint(c + new Vector3(sx * e.x, sy * e.y, sz * e.z)));
                        if (localPt.z < minZ) minZ = localPt.z;
                        if (localPt.z > maxZ) maxZ = localPt.z;
                        any = true;
                    }
        }
        if (!any) return;

        float centerZ = (minZ + maxZ) * 0.5f;
        if (centerZ > 0.005f)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var ch = root.GetChild(i);
                var p = ch.localPosition;
                ch.localPosition = new Vector3(-p.x, p.y, -p.z);
                ch.localRotation = Quaternion.Euler(0f, 180f, 0f) * ch.localRotation;
            }
            float oldMin = minZ;
            minZ = -maxZ;
            maxZ = -oldMin;
        }

        if (maxZ > 0.01f)
        {
            float shiftZ = -maxZ;
            for (int i = 0; i < root.childCount; i++)
            {
                var ch = root.GetChild(i);
                var p = ch.localPosition;
                ch.localPosition = new Vector3(p.x, p.y, p.z + shiftZ);
            }
        }
    }

    static void AlignBottomY(Transform root, float targetMinY)
    {
        if (!root) return;
        float minY = float.PositiveInfinity;
        bool any = false;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            var b = mf.sharedMesh.bounds;
            Vector3 c = b.center, e = b.extents;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 localPt = root.InverseTransformPoint(mf.transform.TransformPoint(c + new Vector3(sx * e.x, sy * e.y, sz * e.z)));
                        if (localPt.y < minY) minY = localPt.y;
                        any = true;
                    }
        }
        if (any && Mathf.Abs(targetMinY - minY) > 0.01f)
            OffsetChildrenY(root, targetMinY - minY);
    }

    static void AttachBlenderMissionNotices(GameObject root, int notices, float width, int seed)
    {
        ProceduralMesh.Init();
        float w = width > 0.2f ? width : 2.15f;
        const float h = 1.45f;
        const float bottom = 0.85f;
        const float zFront = -0.082f;
        float usableW = Mathf.Max(0.8f, w - 0.22f);
        int cols = Mathf.Max(2, Mathf.RoundToInt(usableW / 0.30f));
        int rows = Mathf.Max(2, Mathf.RoundToInt((h - 0.16f) / 0.36f));
        int totalCells = cols * rows;
        var cells = new List<int>(totalCells);
        for (int i = 0; i < totalCells; i++) cells.Add(i);

        var r = new System.Random(seed ^ 0x51A7);
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = r.Next(i + 1);
            (cells[i], cells[j]) = (cells[j], cells[i]);
        }

        int defaultPapers = width > 0.2f ? 12 : 8;
        int papers = notices >= 0 ? Mathf.Min(totalCells, notices) : Mathf.Min(totalCells, defaultPapers);
        var paperMat = MaterialFor(new Color(0.96f, 0.91f, 0.78f), 0f, Color.black, false, Plaster, 0.08f);
        var pinMat = MaterialFor(new Color(0.86f, 0.67f, 0.26f), 0.9f, Color.black, false, null, 0.65f);
        var waxMat = MaterialFor(new Color(0.66f, 0.12f, 0.12f), 0f, Color.black, false, null, 0.55f);

        for (int i = 0; i < papers; i++)
        {
            int c = cells[i] % cols;
            int row = cells[i] / cols;
            float pw = 0.18f + (float)r.NextDouble() * 0.05f;
            float ph = 0.22f + (float)r.NextDouble() * 0.06f;
            float cx = -usableW * 0.5f + (c + 0.5f) * usableW / cols + ((float)r.NextDouble() - 0.5f) * 0.04f;
            float cy = bottom + 0.08f + (row + 0.5f) * (h - 0.16f) / rows + ((float)r.NextDouble() - 0.5f) * 0.04f;
            float angle = ((float)r.NextDouble() - 0.5f) * 12f;

            var slotGo = new GameObject("NoticeSlot");
            slotGo.transform.SetParent(root.transform, false);
            slotGo.transform.SetLocalPositionAndRotation(new Vector3(cx, cy, zFront - 0.002f * i), Quaternion.Euler(0f, 0f, angle));
            var marker = slotGo.AddComponent<NoticeSlot>();
            marker.Width = pw;
            marker.Height = ph;

            var sheet = new GameObject("Papel", typeof(MeshFilter), typeof(MeshRenderer));
            sheet.transform.SetParent(slotGo.transform, false);
            sheet.transform.localScale = new Vector3(pw, ph, 0.002f);
            sheet.GetComponent<MeshFilter>().sharedMesh = cube;
            sheet.GetComponent<MeshRenderer>().sharedMaterial = paperMat;

            var pin = new GameObject("Chincheta", typeof(MeshFilter), typeof(MeshRenderer));
            pin.transform.SetParent(slotGo.transform, false);
            pin.transform.localPosition = new Vector3(0f, ph * 0.5f - 0.02f, -0.003f);
            pin.transform.localScale = new Vector3(0.016f, 0.016f, 0.008f);
            pin.GetComponent<MeshFilter>().sharedMesh = sphere;
            pin.GetComponent<MeshRenderer>().sharedMaterial = pinMat;

            if (r.NextDouble() < 0.30)
            {
                var seal = new GameObject("Sello", typeof(MeshFilter), typeof(MeshRenderer));
                seal.transform.SetParent(slotGo.transform, false);
                seal.transform.localPosition = new Vector3(pw * 0.26f, -ph * 0.35f, -0.003f);
                seal.transform.localScale = new Vector3(0.032f, 0.032f, 0.006f);
                seal.GetComponent<MeshFilter>().sharedMesh = sphere;
                seal.GetComponent<MeshRenderer>().sharedMaterial = waxMat;
            }
        }
    }

    static readonly Vector3 ChairBackTop = new Vector3(0f, 0.48f, 0.21f); // Silla_v: its back's inner face is 0.217 m behind the middle

    static void AddSeatMarker(Transform parent, Vector3 localPos)
    {
        var seat = new GameObject("Asiento").AddComponent<Seat>();
        seat.transform.SetParent(parent, false);
        seat.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(0f, 180f, 0f));
    }

    static void AddPointLight(Transform parent, Vector3 localPos, Color color, float range, float intensity, bool shadows)
    {
        var light = new GameObject("Luz").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = localPos;
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
    }

    static void OffsetChildrenY(Transform root, float deltaY)
    {
        for (int i = 0; i < root.childCount; i++)
            root.GetChild(i).localPosition += new Vector3(0f, deltaY, 0f);
    }

    static Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            var hit = FindDeepChild(child, name);
            if (hit) return hit;
        }
        return null;
    }

    static GameObject BuildBlenderTableSet(int variant, int seed)
    {
        var table = BlenderPropLoader.Instantiate($"Modelos/Gremio/Mesa_v{variant}", "Mesa");
        if (!table) return null;
        var root = new GameObject(Names[(int)FurnitureType.TableSet]);
        table.transform.SetParent(root.transform, false);
        var r = new System.Random(seed);
        bool useBenches = r.NextDouble() < 0.4;
        foreach (int side in new[] { -1, 1 })
        {
            float yaw = side < 0 ? 180f : 0f;
            if (useBenches)
            {
                var bench = BlenderPropLoader.Instantiate($"Modelos/Gremio/BancoTaberna_v{variant}", Seat.BenchPiece);
                if (!bench) continue;
                bench.transform.SetParent(root.transform, false);
                bench.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, side * 0.72f), Quaternion.Euler(0f, yaw, 0f));
                foreach (float x in new[] { -0.45f, 0f, 0.45f })
                {
                    var s = new GameObject("Asiento").AddComponent<Seat>();
                    s.transform.SetParent(bench.transform, false);
                    s.transform.SetLocalPositionAndRotation(new Vector3(x, 0.47f, 0.12f), Quaternion.Euler(0f, 180f, 0f));
                    s.Chair = bench.transform;
                }
            }
            else
            {
                foreach (float x in new[] { -0.46f, 0.46f })
                {
                    var chair = BlenderPropLoader.Instantiate($"Modelos/Gremio/Silla_v{variant}", "Silla");
                    if (!chair) continue;
                    chair.transform.SetParent(root.transform, false);
                    chair.transform.SetLocalPositionAndRotation(new Vector3(x, 0f, side * 0.70f), Quaternion.Euler(0f, yaw, 0f));
                    var s = new GameObject("Asiento").AddComponent<Seat>();
                    s.transform.SetParent(chair.transform, false);
                    s.transform.SetLocalPositionAndRotation(ChairBackTop, Quaternion.Euler(0f, 180f, 0f));
                    s.Chair = chair.transform;
                }
            }
        }
        return root;
    }

    static GameObject BuildBlenderFlowerPots(int variant, int seed)
    {
        var first = BlenderPropLoader.Instantiate($"Modelos/Gremio/Maceta_v{variant}", "Maceta0");
        if (!first) return null;
        var root = new GameObject(Names[(int)FurnitureType.FlowerPots]);
        var r = new System.Random(seed);
        int count = r.Next(2, 4);
        Vector3[] offsets = count == 2
            ? new[] { new Vector3(-0.18f, 0f, -0.05f), new Vector3(0.22f, 0f, 0.08f) }
            : new[] { new Vector3(-0.10f, 0f, 0.18f), new Vector3(0.22f, 0f, -0.04f), new Vector3(-0.20f, 0f, -0.18f) };
        float[] scales = count == 2 ? new[] { 1.0f, 0.74f } : new[] { 1.0f, 0.80f, 0.64f };
        for (int i = 0; i < count; i++)
        {
            var pot = i == 0 ? first : BlenderPropLoader.Instantiate($"Modelos/Gremio/Maceta_v{(variant + i) & 1}", $"Maceta{i}");
            if (!pot) continue;
            pot.transform.SetParent(root.transform, false);
            pot.transform.localPosition = offsets[i];
            pot.transform.localScale = Vector3.one * scales[i];
            SpawnPotFoliage(pot.transform, new Vector3(0f, 0.43f, 0f), 0.46f * scales[i], 0.24f * scales[i], r);
        }
        return root;
    }

    static void SpawnPotFoliage(Transform parent, Vector3 soilLocal, float potH, float topR, System.Random r)
    {
        var flowers = Greenery.Of(GreeneryRole.Flower);
        var grass = Greenery.Of(GreeneryRole.Grass);
        if (flowers.Length == 0) return;
        int flowerKind = flowers[r.Next(flowers.Length)];
        float yaw = (float)(r.NextDouble() * 360.0);
        SpawnNonCollidingPlant(parent, flowerKind, soilLocal, yaw, potH * 0.90f, topR * PotPlantSpread);
        if (grass.Length > 0)
            SpawnNonCollidingPlant(parent, grass[r.Next(grass.Length)], soilLocal + new Vector3(0.04f, -0.005f, 0.02f), yaw + 75f, potH * 0.55f, topR * PotGrassSpread);
    }

    static void SpawnPlanterFoliage(Transform parent, float length, float width, float soilY, System.Random r)
    {
        var flowers = Greenery.Of(GreeneryRole.Flower);
        var grass = Greenery.Of(GreeneryRole.Grass);
        if (flowers.Length == 0) return;
        int clumps = 4;
        for (int i = 0; i < clumps; i++)
        {
            float fx = Mathf.Lerp(-length * 0.38f, length * 0.38f, (i + 0.5f) / clumps);
            float fz = ((float)r.NextDouble() - 0.5f) * width * 0.4f;
            SpawnNonCollidingPlant(parent, flowers[r.Next(flowers.Length)], new Vector3(fx, soilY, fz), (float)(r.NextDouble() * 360.0), 0.30f);
            if (grass.Length > 0 && i % 2 == 0)
                SpawnNonCollidingPlant(parent, grass[r.Next(grass.Length)], new Vector3(fx + 0.04f, soilY, fz * 0.5f), (float)(r.NextDouble() * 360.0), 0.20f);
        }
    }

    // The piece collides with its own shape (author, 2026-12-07: one box around everything kept him off benches and lamps):
    // every mesh of it gets a MeshCollider; a mesh the runtime cannot read gets a box around that mesh alone.
    // Pieces that declare explicit colliders (pillars of an arch, trunk capsule of a planted tree) receive only those;
    // potted foliage marked NonCollidingPlant never contributes to the collider or floor footprint.
    public static void AddCollider(GameObject piece)
    {
        if (piece.TryGetComponent<PieceColliders>(out var custom))
        {
            custom.ApplyTo(piece);
            return;
        }
        bool any = false;
        foreach (var filter in piece.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = filter.sharedMesh;
            if (!mesh || filter.GetComponentInParent<NonCollidingPlant>() || !filter.TryGetComponent<MeshRenderer>(out _)) continue;
            if (mesh.isReadable)
            {
                var shape = filter.gameObject.AddComponent<MeshCollider>();
                shape.cookingOptions |= MeshColliderCookingOptions.UseFastMidphase;
                shape.sharedMesh = mesh;
                CrowdMember.AddFurnitureShape(shape);
            }
            else
            {
                var part = filter.gameObject.AddComponent<BoxCollider>();
                part.center = mesh.bounds.center;
                part.size = mesh.bounds.size;
            }
            any = true;
        }
        if (any) return;
        var b = LocalBounds(piece);
        var box = piece.AddComponent<BoxCollider>();
        box.center = b.center;
        box.size = b.size;
    }

    static Bounds LocalBounds(GameObject piece)
    {
        var b = FloorRendererBounds(piece);
        b.center -= piece.transform.position; // only ever called at the origin, unrotated
        return b;
    }

    // The floor a placed piece covers, as an x/z rectangle (Rect.y is world z), a little inside its edges so pieces may touch.
    public static Rect Footprint(GameObject piece)
    {
        var b = FloorRendererBounds(piece);
        const float Slack = 0.02f;
        return Rect.MinMaxRect(b.min.x + Slack, b.min.z + Slack, b.max.x - Slack, b.max.z - Slack);
    }

    static Bounds FloorRendererBounds(GameObject piece)
    {
        var renderers = piece.GetComponentsInChildren<Renderer>();
        var b = new Bounds();
        bool any = false;
        foreach (var r in renderers)
        {
            if (r.GetComponentInParent<NonCollidingPlant>() != null || r.GetComponentInParent<QueuePreviewMarker>() != null) continue; // exclude tree crown & queue preview overlays
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!any && renderers.Length > 0)
        {
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        }
        return b;
    }

    public static Finish Plain(Color c, float metallic = 0, float smooth = 0.3f) => new Finish(MaterialFor(c, metallic, Color.black, false, null, smooth), 1);
    public static Finish Glow(Color c, float strength = 2f) => new Finish(MaterialFor(c, 0, c * strength, false, null, 0.5f), 1);

    // Dedicated emissive materials for outdoor mana street lamps so day/night fade only scales their crystals and rune rings.
    static readonly Dictionary<(Color color, float strength), Material> ManaLampGlows = new Dictionary<(Color, float), Material>();
    static float manaLampEmissionScale = 1f;

    static Finish ManaLampGlow(Color c, float strength)
    {
        var key = (c, strength);
        if (!ManaLampGlows.TryGetValue(key, out var mat) || !mat)
        {
            mat = new Material(MaterialFor(c, 0, c * strength, false, null, 0.5f)) { name = "Brillo farol de mana" };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * (strength * manaLampEmissionScale));
            ManaLampGlows[key] = mat;
        }
        return new Finish(mat, 1);
    }

    public static bool IsManaGlow(Material m) => ManaLampGlows.ContainsValue(m);

    public static void SetManaLampEmissionScale(float scale)
    {
        manaLampEmissionScale = scale;
        foreach (var pair in ManaLampGlows)
            if (pair.Value) pair.Value.SetColor("_EmissionColor", pair.Key.color * (pair.Key.strength * scale));
    }

    // ---------- Textures: small, grey, tileable, tinted by the material colour ----------

    static Texture2D grain, boards, masonry, plaster, weave, shingles;
    public static Texture2D Grain => grain ? grain : grain = Make("Veta", 128, (x, y) =>
        0.82f + 0.10f * (Noise(x, y, 4, 32, 1, 128) - 0.5f) * 2 - (Frac(y / 128f * 9 + 0.6f * Noise(x, y, 2, 8, 2, 128)) < 0.12f ? 0.10f : 0));
    public static Texture2D Boards => boards ? boards : boards = Make("Tablones", 256, (x, y) =>
    {
        int row = y / 32;
        float joint = Hash(row, 7) * 256, shade = 0.74f + 0.2f * Hash(row, 3);
        float d = Mathf.Abs(Mathf.Repeat(x - joint + 128, 128) - 64);
        if (y % 32 < 2 || d > 62.5f) return 0.38f;
        return shade + 0.08f * (Noise(x, y, 4, 64, row, 256) - 0.5f) * 2;
    });
    public static Texture2D Masonry => masonry ? masonry : masonry = Make("Sillares", 256, (x, y) =>
    {
        int row = y / 64;
        float offset = Hash(row, 11) * 256;
        float u = Mathf.Repeat(x + offset, 256);
        int block = (int)(u / 85.4f);
        if (y % 64 < 4 || Mathf.Repeat(u, 85.4f) < 4) return 0.55f;
        return 0.70f + 0.22f * Hash(row * 7 + block, 5) + 0.10f * (Noise(x, y, 16, 16, 3, 256) - 0.5f);
    });
    public static Texture2D Plaster => plaster ? plaster : plaster = Make("Revoque", 128, (x, y) =>
        0.86f + 0.08f * (Noise(x, y, 4, 4, 4, 128) - 0.5f) * 2 + 0.04f * (Noise(x, y, 32, 32, 5, 128) - 0.5f));
    public static Texture2D Weave => weave ? weave : weave = Make("Tejido", 64, (x, y) =>
    {
        bool across = ((x / 4) + (y / 4)) % 2 == 0;
        float t = (across ? y % 4 : x % 4) / 4f;
        return 0.72f + 0.2f * Mathf.Sin(Mathf.PI * t) + 0.05f * Hash(x, y);
    });
    public static Texture2D Shingles => shingles ? shingles : shingles = Make("Tejas", 256, (x, y) =>
    {
        int row = y / 32;
        float u = Mathf.Repeat(x + (row % 2) * 16, 256);
        if (Mathf.Repeat(u, 32) < 2) return 0.35f;
        return 0.55f + 0.35f * (y % 32) / 32f * (0.8f + 0.2f * Hash(row * 9 + (int)(u / 32), 2));
    });

    // The same drawings under other names. PbrSets gives each name its own scanned surface (timber, bark, cobbles...);
    // without the scans they look like the texture they copy.
    static Texture2D timber, bark, siding, cobbles, dirt, grass, slates, straw, bricks;
    public static Texture2D Timber => timber ? timber : timber = Alias(Grain, "Viga");
    public static Texture2D Bark => bark ? bark : bark = Alias(Grain, "Corteza");
    public static Texture2D Siding => siding ? siding : siding = Alias(Boards, "Tablas");
    public static Texture2D Cobbles => cobbles ? cobbles : cobbles = Alias(Masonry, "Adoquines");
    public static Texture2D Dirt => dirt ? dirt : dirt = Alias(Plaster, "Tierra");
    public static Texture2D Grass => grass ? grass : grass = Alias(Plaster, "Pasto");
    public static Texture2D Slates => slates ? slates : slates = Alias(Shingles, "Pizarra");
    public static Texture2D Straw => straw ? straw : straw = Alias(Grain, "Paja");
    public static Texture2D Bricks => bricks ? bricks : bricks = Alias(Masonry, "Ladrillo");
    // Outdoor errand zones: loose rock and cliffs, the mossy walls of ruins, pine trunks.
    static Texture2D rock, mossyMasonry, pineBark, burlap;
    // Burlap canvas (PbrSets "Lona" = hessian_230, one repeat about 0.6 m): tents, wagon cover, hides, sacks, cloth bundles.
    public static Texture2D Burlap => burlap ? burlap : burlap = Alias(Weave, "Lona");
    public static Texture2D Rock => rock ? rock : rock = Alias(Plaster, "Roca");
    public static Texture2D MossyMasonry => mossyMasonry ? mossyMasonry : mossyMasonry = Alias(Masonry, "SillaresMusgo");
    public static Texture2D PineBark => pineBark ? pineBark : pineBark = Alias(Grain, "CortezaPino");
    static Texture2D hide;
    // Leather (PbrSets "Cuero" = brown_leather, one repeat 0.4 m): book covers, the Boss desk's writing field.
    public static Texture2D Hide => hide ? hide : hide = Alias(Weave, "Cuero");

    static Texture2D Alias(Texture2D source, string name)
    {
        var t = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
        t.SetPixels32(source.GetPixels32());
        t.Apply();
        return t;
    }

    static Texture2D Make(string name, int size, System.Func<int, int, float> value)
    {
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte g = (byte)(Mathf.Clamp01(value(x, y)) * 255);
                pixels[y * size + x] = new Color32(g, g, g, 255);
            }
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
        t.SetPixels32(pixels);
        t.Apply();
        return t;
    }

    static float Frac(float v) => v - Mathf.Floor(v);

    static float Hash(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    // Value noise on a lattice of cellsX by cellsY cells that wraps at the image edge, so the texture tiles. x, y in pixels.
    static float Noise(int x, int y, int cellsX, int cellsY, int salt, int size)
    {
        float fx = x * (float)cellsX / size, fy = y * (float)cellsY / size;
        int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
        float tx = Mathf.SmoothStep(0, 1, fx - x0), ty = Mathf.SmoothStep(0, 1, fy - y0);
        float At(int i, int j) => Hash(((i % cellsX) + cellsX) % cellsX + 1000 * salt, ((j % cellsY) + cellsY) % cellsY);
        return Mathf.Lerp(Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), tx), Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), tx), ty);
    }
}

// Collects a piece's parts and merges them into one mesh per material when built.
// UVs are projected per part in metres (texture grain along each part's longest side), so a texture keeps its scale on any size.
sealed class FurnitureKit
{
    public readonly int Seed; // the piece's own seed, for choices a player steps through (the statue's class)
    public readonly System.Random R;
    public readonly FurnitureStyle S;
    public readonly bool Mounted;

    sealed class Part
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int> T = new List<int>();
        public bool Mapped; // has its own UVs and a normal map laid out on them
    }

    Dictionary<Material, Part> parts = new Dictionary<Material, Part>();
    readonly List<(string name, Matrix4x4 at, Dictionary<Material, Part> parts)> movables = new List<(string, Matrix4x4, Dictionary<Material, Part>)>();
    readonly List<(Vector3 at, Quaternion rot, int piece, bool table)> seats = new List<(Vector3, Quaternion, int, bool)>();
    (Dictionary<Material, Part> parts, Matrix4x4 frame) outer;
    int piece = -1;
    readonly Stack<Matrix4x4> frames = new Stack<Matrix4x4>();
    readonly List<Mesh> temps = new List<Mesh>();
    readonly List<(Vector3 at, Color color, float range, float intensity)> lights = new List<(Vector3, Color, float, float)>();
    readonly List<(Vector3 at, float scale, bool smoke)> fireFxs = new List<(Vector3, float, bool)>();
    readonly List<(Vector3 at, Quaternion rot, float width, float height)> noticeSlots = new List<(Vector3, Quaternion, float, float)>();
    readonly List<(Vector3 center, Vector3 size)> colliderBoxes = new List<(Vector3, Vector3)>();
    readonly List<(Vector3 center, float radius, float height)> colliderCapsules = new List<(Vector3, float, float)>();
    readonly List<System.Action<GameObject>> onBuilt = new List<System.Action<GameObject>>();
    Matrix4x4 frame = Matrix4x4.identity;
    int count;

    public FurnitureKit(int seed, FurnitureStyle style, bool mounted = false)
    {
        Init();
        Seed = seed;
        R = new System.Random(seed);
        S = style;
        Mounted = mounted;
    }

    public float Range(float a, float b) => a + (float)R.NextDouble() * (b - a);
    public int Int(int min, int max) => R.Next(min, max + 1); // both inclusive
    public bool Chance(float p) => R.NextDouble() < p;
    public T Pick<T>(params T[] options) => options[R.Next(options.Length)];

    // Later parts are placed relative to this frame until Pop.
    public void Push(Vector3 at, float yaw) => Push(at, Quaternion.Euler(0, yaw, 0));
    public void Push(Vector3 at, Quaternion rotation, float scale = 1f)
    {
        frames.Push(frame);
        frame = frame * Matrix4x4.TRS(at, rotation, Vector3.one * scale);
    }
    public void Pop() => frame = frames.Pop();

    // The parts until EndPiece make a child object of their own at the current frame (a chair that slides out from its table).
    public void BeginPiece(string name)
    {
        movables.Add((name, frame, new Dictionary<Material, Part>()));
        piece = movables.Count - 1;
        outer = (parts, frame);
        parts = movables[piece].parts;
        frame = Matrix4x4.identity;
    }

    public void EndPiece()
    {
        (parts, frame) = outer;
        piece = -1;
    }

    // A place to sit: backTop is the seat's top where the sitter's back rests; the sitter faces -z. table: inside a piece, the
    // piece is a chair that slides out from its table.
    public void Seat(Vector3 backTop, bool table = false) =>
        seats.Add((frame.MultiplyPoint3x4(backTop), frame.rotation * Quaternion.Euler(0, 180, 0), piece, table));

    public Mesh Temp(Mesh m) { temps.Add(m); return m; } // a generated mesh, freed once its parts are merged

    // Lighter than Unity's sphere (768 triangles) and cylinder: furniture uses hundreds of them.
    static Mesh ball, rod;
    static Mesh LowBall => ball ? ball : ball = Lathe(new[] { new Vector2(0, -0.5f), new Vector2(0.25f, -0.433f), new Vector2(0.433f, -0.25f), new Vector2(0.5f, 0),
        new Vector2(0.433f, 0.25f), new Vector2(0.25f, 0.433f), new Vector2(0, 0.5f) }, 10);
    static Mesh LowRod => rod ? rod : rod = Lathe(new[] { new Vector2(0.5f, -1), new Vector2(0.5f, 1) }, 10); // same size as Unity's: 2 tall, 1 wide

    public void Box(Finish f, Vector3 center, Vector3 size, Vector3 euler = default) => Add(f, cube, center, Quaternion.Euler(euler), size);
    public void Ball(Finish f, Vector3 center, Vector3 size) => Add(f, LowBall, center, Quaternion.identity, size);
    public void Shape(Finish f, Mesh mesh, Vector3 at, Vector3 euler = default, float scale = 1) => Add(f, mesh, at, Quaternion.Euler(euler), Vector3.one * scale);

    // A mesh that brings its own UVs (the guild's crest) instead of the projected grain.
    public void Mapped(Finish f, Mesh mesh, Vector3 at)
    {
        if (!parts.TryGetValue(f.Material, out var p)) parts[f.Material] = p = new Part();
        p.Mapped = true;
        var m = frame * Matrix4x4.Translate(at);
        int start = p.V.Count;
        foreach (var v in mesh.vertices) p.V.Add(m.MultiplyPoint3x4(v));
        foreach (var n in mesh.normals) p.N.Add(m.MultiplyVector(n).normalized);
        p.UV.AddRange(mesh.uv);
        foreach (int t in mesh.triangles) p.T.Add(start + t);
    }

    // A cylinder from one point to another.
    public void Rod(Finish f, Vector3 from, Vector3 to, float radius)
    {
        var d = to - from;
        Add(f, LowRod, (from + to) / 2, Quaternion.FromToRotation(Vector3.up, d), new Vector3(2 * radius, d.magnitude / 2, 2 * radius));
    }

    // A box from one point to another, width across and height up (as far as the direction allows).
    public void Beam(Finish f, Vector3 from, Vector3 to, float width, float height)
    {
        var d = to - from;
        Add(f, cube, (from + to) / 2, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.99f ? Vector3.forward : Vector3.up), new Vector3(width, height, d.magnitude));
    }

    public bool LightsCastShadows; // outdoor mana lamps need real shadows; the render quality level decides whether they are drawn
    public void Light(Vector3 at, Color color, float range, float intensity) => lights.Add((frame.MultiplyPoint3x4(at), color, range, intensity));
    public void FireFx(Vector3 at, float scale, bool smoke = true) => fireFxs.Add((frame.MultiplyPoint3x4(at), scale, smoke));

    public void NoticeSlot(float width, float height) => noticeSlots.Add((frame.MultiplyPoint3x4(Vector3.zero), frame.rotation, width, height));

    public void AddColliderBox(Vector3 center, Vector3 size) => colliderBoxes.Add((frame.MultiplyPoint3x4(center), size));
    public void AddColliderCapsule(Vector3 center, float radius, float height) => colliderCapsules.Add((frame.MultiplyPoint3x4(center), radius, height));
    public void OnBuilt(System.Action<GameObject> action) => onBuilt.Add(action);

    static readonly Dictionary<Mesh, (Vector3[] v, Vector3[] n, int[] t)> Primitives = new Dictionary<Mesh, (Vector3[], Vector3[], int[])>();

    public void Add(Finish f, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        if (!Primitives.TryGetValue(mesh, out var data))
        {
            data = (mesh.vertices, mesh.normals, mesh.triangles);
            if (mesh == cube || mesh == sphere || mesh == cylinder || mesh == ball || mesh == rod) Primitives[mesh] = data;
        }
        if (!parts.TryGetValue(f.Material, out var p)) parts[f.Material] = p = new Part();
        var m = frame * Matrix4x4.TRS(position, rotation, Vector3.one);
        var size = Vector3.Scale(mesh.bounds.size, scale);
        size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        var inverse = new Vector3(Inv(scale.x), Inv(scale.y), Inv(scale.z));
        var shift = new Vector2(count * 0.618f % 1, count * 0.382f % 1); // parts of one material do not line their grain up
        count++;
        int start = p.V.Count;
        for (int i = 0; i < data.v.Length; i++)
        {
            var q = Vector3.Scale(data.v[i], scale);
            var n = Vector3.Scale(data.n[i], inverse).normalized;
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            Vector2 uv = ax >= ay && ax >= az ? Along(q.z, q.y, size.z, size.y) : ay >= az ? Along(q.x, q.z, size.x, size.z) : Along(q.x, q.y, size.x, size.y);
            p.UV.Add(uv / f.Tile + shift);
            p.V.Add(m.MultiplyPoint3x4(q));
            p.N.Add(m.MultiplyVector(n).normalized);
        }
        foreach (int t in data.t) p.T.Add(start + t);
    }

    static float Inv(float s) => Mathf.Abs(s) < 1e-6f ? 1e6f : 1 / s;
    static Vector2 Along(float a, float b, float sizeA, float sizeB) => sizeA >= sizeB ? new Vector2(a, b) : new Vector2(b, a);

    public GameObject Build(string name)
    {
        var root = new GameObject(name);
        var owned = root.AddComponent<OwnedMeshes>();
        AddMeshes(root.transform, parts, owned, name);
        var pieceObjects = new Transform[movables.Count];
        for (int i = 0; i < movables.Count; i++)
        {
            var (pieceName, at, pieceParts) = movables[i];
            pieceObjects[i] = new GameObject(pieceName).transform;
            pieceObjects[i].SetParent(root.transform, false);
            pieceObjects[i].SetLocalPositionAndRotation(at.GetPosition(), at.rotation);
            AddMeshes(pieceObjects[i], pieceParts, owned, name);
        }
        foreach (var (at, rot, pieceIndex, table) in seats)
        {
            var parent = pieceIndex >= 0 ? pieceObjects[pieceIndex] : root.transform;
            var seat = new GameObject("Asiento").AddComponent<Seat>();
            seat.transform.SetParent(parent, false);
            seat.transform.SetLocalPositionAndRotation(at, rot);
            if (table && pieceIndex >= 0) seat.Chair = parent;
        }
        foreach (var (at, color, range, intensity) in lights)
        {
            var light = new GameObject("Luz").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightsCastShadows ? LightShadows.Soft : LightShadows.None; // the hall's own lights stay without shadows
        }
        foreach (var (at, scale, smoke) in fireFxs)
            CombatFx.AttachFireFx(root.transform, at, scale, smoke);
        foreach (var (at, rot, width, height) in noticeSlots)
        {
            var slot = new GameObject("NoticeSlot");
            slot.transform.SetParent(root.transform, false);
            slot.transform.SetLocalPositionAndRotation(at, rot);
            var marker = slot.AddComponent<NoticeSlot>();
            marker.Width = width;
            marker.Height = height;
        }
        if (colliderBoxes.Count > 0 || colliderCapsules.Count > 0)
        {
            var custom = root.AddComponent<PieceColliders>();
            custom.Boxes.AddRange(colliderBoxes);
            custom.Capsules.AddRange(colliderCapsules);
        }
        foreach (var action in onBuilt) action(root);
        foreach (var t in temps) Object.DestroyImmediate(t);
        return root;
    }

    static void AddMeshes(Transform parent, Dictionary<Material, Part> parts, OwnedMeshes owned, string name)
    {
        foreach (var pair in parts)
        {
            var p = pair.Value;
            var mesh = new Mesh { name = name, indexFormat = p.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(p.V);
            mesh.SetNormals(p.N);
            mesh.SetUVs(0, p.UV);
            mesh.SetTriangles(p.T, 0);
            mesh.RecalculateBounds();
            if (p.Mapped) mesh.RecalculateTangents();
            owned.Meshes.Add(mesh);
            var go = new GameObject(pair.Key.mainTexture ? pair.Key.mainTexture.name : "Pieza", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = pair.Key;
        }
    }
}

// Marks scanned foliage spawned inside pots, planters or planted trees so it never enters colliders or floor footprints.
public sealed class NonCollidingPlant : MonoBehaviour { }

// Marks holographic queue-preview overlays on counter ghosts so they never inflate floor footprints.
public sealed class QueuePreviewMarker : MonoBehaviour { }

// Progressively fills a Blender Almacen storage rack across 4 tiers as guild storage grows.
public sealed class StorageRackVisual : MonoBehaviour
{
    readonly List<GameObject> tiers = new List<GameObject>(4);
    int lastTier = -1;

    public void BuildTiers(int seed)
    {
        ProceduralMesh.Init();
        var r = new System.Random(seed ^ 0xA14C);
        var crateMat = MaterialFor(new Color(0.56f, 0.40f, 0.23f), 0f, Color.black, false, Furniture.Grain, 0.22f);
        var darkCrateMat = MaterialFor(new Color(0.38f, 0.26f, 0.15f), 0f, Color.black, false, Furniture.Timber, 0.24f);
        var sackMat = MaterialFor(new Color(0.76f, 0.67f, 0.48f), 0f, Color.black, false, Furniture.Weave, 0.06f);
        var ironMat = MaterialFor(new Color(0.55f, 0.58f, 0.62f), 0.88f, Color.black, false, null, 0.55f);
        var goldMat = MaterialFor(new Color(0.92f, 0.74f, 0.24f), 0.92f, Color.black, false, null, 0.68f);

        GameObject MakeTier(string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.SetActive(false);
            tiers.Add(g);
            return g;
        }

        void AddProp(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, float yaw = 0f)
        {
            var go = new GameObject("Carga", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // Tier 1 (1..14 items): a small crate & grain sack on the bottom shelf.
        var t1 = MakeTier("Nivel1").transform;
        AddProp(t1, cube, crateMat, new Vector3(-0.62f, 0.46f, 0f), new Vector3(0.46f, 0.36f, 0.44f), (float)(r.NextDouble() - 0.5) * 8f);
        AddProp(t1, sphere, sackMat, new Vector3(-0.10f, 0.44f, 0.04f), new Vector3(0.30f, 0.34f, 0.28f));

        // Tier 2 (15..49 items): crates & barrel on bottom + iron ingots on middle shelf.
        var t2 = MakeTier("Nivel2").transform;
        AddProp(t2, cube, darkCrateMat, new Vector3(0.55f, 0.48f, -0.02f), new Vector3(0.52f, 0.40f, 0.46f), 4f);
        AddProp(t2, cylinder, darkCrateMat, new Vector3(-0.72f, 1.15f, 0f), new Vector3(0.34f, 0.20f, 0.34f));
        for (int i = 0; i < 3; i++)
            AddProp(t2, cube, ironMat, new Vector3(-0.18f + i * 0.14f, 1.00f, -0.04f), new Vector3(0.11f, 0.09f, 0.22f), 5f);

        // Tier 3 (50..149 items): fuller middle shelf + top supply bundles.
        var t3 = MakeTier("Nivel3").transform;
        AddProp(t3, cube, crateMat, new Vector3(0.58f, 1.16f, 0.02f), new Vector3(0.48f, 0.38f, 0.42f), -6f);
        AddProp(t3, sphere, sackMat, new Vector3(0.18f, 1.12f, 0.06f), new Vector3(0.28f, 0.32f, 0.26f));
        AddProp(t3, cube, darkCrateMat, new Vector3(-0.56f, 1.78f, 0f), new Vector3(0.44f, 0.32f, 0.40f), 3f);

        // Tier 4 (150+ items): gold ingots & overflowing top crates/sacks.
        var t4 = MakeTier("Nivel4").transform;
        AddProp(t4, cube, crateMat, new Vector3(0.56f, 1.79f, 0f), new Vector3(0.46f, 0.34f, 0.42f), -4f);
        AddProp(t4, sphere, sackMat, new Vector3(0.05f, 1.77f, 0.02f), new Vector3(0.32f, 0.32f, 0.28f));
        for (int i = 0; i < 2; i++)
            AddProp(t4, cube, goldMat, new Vector3(-0.16f + i * 0.15f, 1.08f, -0.06f), new Vector3(0.11f, 0.08f, 0.20f), -8f);
        AddProp(t4, cube, crateMat, new Vector3(-0.62f, 0.77f, 0f), new Vector3(0.34f, 0.26f, 0.34f), 9f);

        SetFillLevel(0);
    }

    public void SetFillLevel(int totalItems)
    {
        int tier = totalItems <= 0 ? 0 : totalItems < 15 ? 1 : totalItems < 50 ? 2 : totalItems < 150 ? 3 : 4;
        if (tier == lastTier) return;
        lastTier = tier;
        for (int i = 0; i < tiers.Count; i++)
            if (tiers[i]) tiers[i].SetActive(i < tier);
    }
}

// Progressively fills a Blender TreasuryVault dais with growing gold coin mounds & bars as guild.Copper rises.
public sealed class TreasuryVaultVisual : MonoBehaviour
{
    readonly List<GameObject> tiers = new List<GameObject>(4);
    int lastTier = -1;

    public void BuildTiers()
    {
        ProceduralMesh.Init();
        var goldMat = MaterialFor(new Color(0.96f, 0.78f, 0.22f), 0.94f, new Color(0.25f, 0.18f, 0.04f), false, null, 0.72f);
        var gemMat = MaterialFor(new Color(0.26f, 0.82f, 1.0f), 0.1f, new Color(0.25f, 0.80f, 1.0f) * 1.8f, false, null, 0.92f);

        GameObject MakeTier(string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.SetActive(false);
            tiers.Add(g);
            return g;
        }

        void Add(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, float yaw = 0f)
        {
            var go = new GameObject("Oro", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // Tier 1 (500+): small coin stacks.
        var t1 = MakeTier("Oro1").transform;
        Add(t1, cylinder, goldMat, new Vector3(-0.34f, 0.34f, -0.18f), new Vector3(0.18f, 0.07f, 0.18f));
        Add(t1, cylinder, goldMat, new Vector3(-0.14f, 0.32f, -0.22f), new Vector3(0.16f, 0.05f, 0.16f));

        // Tier 2 (2000+): gold ingot row + taller piles.
        var t2 = MakeTier("Oro2").transform;
        for (int i = 0; i < 3; i++)
            Add(t2, cube, goldMat, new Vector3(0.12f + i * 0.16f, 0.33f, -0.16f), new Vector3(0.13f, 0.08f, 0.24f), 6f);
        Add(t2, cylinder, goldMat, new Vector3(-0.42f, 0.38f, -0.10f), new Vector3(0.22f, 0.11f, 0.22f));

        // Tier 3 (8000+): overflowing mound + gems.
        var t3 = MakeTier("Oro3").transform;
        Add(t3, sphere, goldMat, new Vector3(-0.08f, 0.34f, -0.18f), new Vector3(0.56f, 0.22f, 0.38f));
        Add(t3, sphere, gemMat, new Vector3(0.05f, 0.45f, -0.14f), Vector3.one * 0.09f);

        // Tier 4 (25000+): massive royal hoard.
        var t4 = MakeTier("Oro4").transform;
        Add(t4, sphere, goldMat, new Vector3(0.24f, 0.42f, -0.14f), new Vector3(0.62f, 0.34f, 0.42f));
        Add(t4, sphere, goldMat, new Vector3(-0.34f, 0.40f, -0.14f), new Vector3(0.54f, 0.28f, 0.38f));
        Add(t4, sphere, gemMat, new Vector3(-0.22f, 0.56f, -0.12f), Vector3.one * 0.11f);

        SetCopper(0);
    }

    public void SetCopper(int copper)
    {
        int tier = copper < 500 ? 0 : copper < 2000 ? 1 : copper < 8000 ? 2 : copper < 25000 ? 3 : 4;
        if (tier == lastTier) return;
        lastTier = tier;
        for (int i = 0; i < tiers.Count; i++)
            if (tiers[i]) tiers[i].SetActive(i < tier);
    }
}

// Stores custom collider geometry (pillar boxes for EntranceArch, trunk capsule for PlantedTree) resolved by Furniture.AddCollider.
sealed class PieceColliders : MonoBehaviour
{
    public readonly List<(Vector3 center, Vector3 size)> Boxes = new List<(Vector3, Vector3)>();
    public readonly List<(Vector3 center, float radius, float height)> Capsules = new List<(Vector3, float, float)>();

    public void ApplyTo(GameObject piece)
    {
        for (int i = 0; i < Boxes.Count; i++)
        {
            var (center, size) = Boxes[i];
            var box = piece.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }
        for (int i = 0; i < Capsules.Count; i++)
        {
            var (center, radius, height) = Capsules[i];
            var cap = piece.AddComponent<CapsuleCollider>();
            cap.center = center;
            cap.radius = radius;
            cap.height = height;
            cap.direction = 1;
            CrowdMember.AddFurnitureShape(cap);
        }
    }
}

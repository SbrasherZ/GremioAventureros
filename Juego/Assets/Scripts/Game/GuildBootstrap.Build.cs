using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Build mode: the Boss places furniture on a half-metre grid where the camera looks. The four buildings carry a rule effect;
// the decorations do nothing but cost a little. Every placed piece keeps its own seed, so repeated pieces vary.
public partial class GuildBootstrap
{
    const int ManaLampCost = 40;
    const int PlazaBenchCost = 20;
    const int FlowerPotCost = 10;
    const int FlowerPotsCost = 20;
    const int PlanterCost = 25;
    const int StreetLampCost = 20;
    const int BannerLampCost = 50;
    const int FountainCost = 150;
    const int GuildStatueCost = 250;
    const int PlantedTreeCost = 30;
    const int EntranceArchCost = 300;
    // Office pieces (author, 2026-12-07), copper.
    const int VisitorChairCost = 15, ContractCabinetCost = 50, MapTableCost = 120, RealmOrbCost = 150, TrophyCaseCost = 120,
        BeastSkullCost = 80, TreasureChestCost = 90, HourglassCost = 70, LiquorTableCost = 40, BossPortraitCost = 50;
    // Stone versions split from the wooden ones, and the small well (author, 2026-12-07), copper.
    const int StoneBenchCost = 30, StonePlanterCost = 25, SmallWellCost = 80, AlchemyTableCost = 90;
    // Storeroom furniture (provisional, 2026-12-27), copper.
    const int StoreShelfCost = 120, StoreWeaponRackCost = 100, StoreArmourStandCost = 40;
    const int TailorTableCost = 90; // as the alchemist's (provisional, 2026-12-28), copper
    const float MarkerY = 0.05f; // clears square cobbles (0.03 m) and main road crown (0.036 m) as well as hall planks

    enum BuildTab { Functional, Indoor, Outdoor }
    static readonly string[] BuildTabNames = { "Funcionales", "Adentro", "Afuera" };

    // What build mode offers, in HUD order: keys 1-4 pick the buildings, tabs split functional, indoor and outdoor pieces.
    static readonly (FurnitureType model, Building? building, int cost, string effect)[] Catalog =
    {
        (FurnitureType.TableSet, Building.Table, 0, "+2 de cupo: se invocan más aventureros"),
        (FurnitureType.MissionBoard, Building.MissionBoard, 0, "+20 % de recompensa y +1 mazmorra al día"),
        (FurnitureType.Crystal, Building.AppraisalCrystal, 0, "+15 % de acierto al tasar armas y mazmorras"),
        (FurnitureType.Bar, Building.Tavern, 0, "+5 % de margen sobre los contratos de la Corona"),
        (FurnitureType.Chair, null, 10, null),
        (FurnitureType.Bench, null, 15, null),
        (FurnitureType.Barrel, null, 15, null),
        (FurnitureType.Crate, null, 10, null),
        (FurnitureType.Bookcase, null, 40, null),
        (FurnitureType.WeaponRack, null, 40, null),
        (FurnitureType.Banner, null, 30, null),
        (FurnitureType.Rug, null, 25, null),
        (FurnitureType.Torch, null, 20, null),
        (FurnitureType.Chandelier, null, 60, null),
        (FurnitureType.Hearth, null, 120, null),
        (FurnitureType.ManaLamp, null, ManaLampCost, null),
        (FurnitureType.PlazaBench, null, PlazaBenchCost, null),
        (FurnitureType.FlowerPot, null, FlowerPotCost, null),
        (FurnitureType.FlowerPots, null, FlowerPotsCost, null),
        (FurnitureType.Planter, null, PlanterCost, null),
        (FurnitureType.StreetLamp, null, StreetLampCost, null),
        (FurnitureType.BannerLamp, null, BannerLampCost, null),
        (FurnitureType.Fountain, null, FountainCost, null),
        (FurnitureType.GuildStatue, null, GuildStatueCost, null),
        (FurnitureType.PlantedTree, null, PlantedTreeCost, null),
        (FurnitureType.EntranceArch, null, EntranceArchCost, null),
        (FurnitureType.VisitorChair, null, VisitorChairCost, null),
        (FurnitureType.ContractCabinet, null, ContractCabinetCost, null),
        (FurnitureType.MapTable, null, MapTableCost, null),
        (FurnitureType.RealmOrb, null, RealmOrbCost, null),
        (FurnitureType.TrophyCase, null, TrophyCaseCost, null),
        (FurnitureType.BeastSkull, null, BeastSkullCost, null),
        (FurnitureType.TreasureChest, null, TreasureChestCost, null),
        (FurnitureType.Hourglass, null, HourglassCost, null),
        (FurnitureType.LiquorTable, null, LiquorTableCost, null),
        (FurnitureType.BossPortrait, null, BossPortraitCost, null),
        (FurnitureType.StoneBench, null, StoneBenchCost, null),
        (FurnitureType.StonePlanter, null, StonePlanterCost, null),
        (FurnitureType.SmallWell, null, SmallWellCost, null),
        (FurnitureType.AlchemyTable, null, AlchemyTableCost, "Estación de alquimia (E): prepara pociones y antídotos"),
        // Essential free guild pieces for empty-start customizable halls (appended last so saved catalog indices stay valid).
        (FurnitureType.Counter, null, 0, "Mostrador (gratis): misiones a la izquierda y tienda a la derecha, con vista previa de filas"),
        (FurnitureType.StorageRack, null, StoreShelfCost, "+100 recursos en el almacén; muestra 12 productos con su nombre"),
        (FurnitureType.ClassCrystal, null, 0, "Cristal de Vocación (gratis): permite verificar o elegir tu clase"),
        (FurnitureType.BossDesk, null, 0, "Escritorio y Sillón del Jefe (gratis): abre la Oficina del Jefe"),
        (FurnitureType.PurificationAltar, null, 0, "Altar de Purificación (gratis): abre Núcleos de Mazmorra (gacha) con Sellos Purificadores"),
        (FurnitureType.BossTrophy, null, 1000, "Trofeo de jefe: +18 de defensa contra las hordas (hasta 3)"),
        (FurnitureType.DisplayMannequin, null, 1200, "Maniquí de exhibición: muestra un arma del almacén"),
        (FurnitureType.TreasuryVault, null, 1500, "Bóveda del tesoro: muestra tu riqueza en montañas de oro crecientes"),
        (FurnitureType.TrainingDummy, null, 800, "Muñeco de entrenamiento: +15 EXP/día a cada aventurero del gremio (hasta 3)"),
        (FurnitureType.RunicAnvil, null, 2000, "Yunque rúnico (E): abre Forja Rúnica, temple e infusión elemental [F9]"),
        (FurnitureType.KitchenHearth, null, 1200, "Fogón de cocina (E): abre Cocina, Oficios y Taberna Viva [F5]"),
        (FurnitureType.AuctionPodium, null, 3000, "Podio de subastas (E): abre Subastas en Vivo y Torneos [F7]"),
        (FurnitureType.StoreWeaponRack, null, StoreWeaponRackCost, "+10 armas en el almacén; muestra las armas guardadas"),
        (FurnitureType.StoreArmourStand, null, StoreArmourStandCost, "+5 piezas de armadura en el almacén; muestra un conjunto guardado"),
        (FurnitureType.TailorTable, null, TailorTableCost, "Mesa de sastre (E): cose ropa civil, guarda tus diseños y tu ropero"),
    };

    static readonly int[][] TabEntries =
    {
        BuildTabList(BuildTab.Functional),
        BuildTabList(BuildTab.Indoor),
        BuildTabList(BuildTab.Outdoor),
    };

    static BuildTab TabOf(int entry)
    {
        var item = Catalog[entry];
        if (item.building != null) return BuildTab.Functional;
        if (IsStoreFurniture(item.model) || item.model is FurnitureType.ClassCrystal or FurnitureType.BossDesk or FurnitureType.PurificationAltar
            or FurnitureType.BossTrophy or FurnitureType.DisplayMannequin or FurnitureType.TreasuryVault or FurnitureType.TrainingDummy
            or FurnitureType.RunicAnvil or FurnitureType.KitchenHearth or FurnitureType.AuctionPodium or FurnitureType.TailorTable)
            return BuildTab.Functional;
        if (item.model == FurnitureType.Counter) return BuildTab.Functional;
        return Furniture.IsOutdoor(item.model) ? BuildTab.Outdoor : BuildTab.Indoor;
    }

    static int[] BuildTabList(BuildTab tab)
    {
        var list = new List<int>();
        for (int i = 0; i < Catalog.Length; i++)
            if (TabOf(i) == tab && Catalog[i].model != FurnitureType.ClassCrystal) list.Add(i); // the class room brings its own
        return list.ToArray();
    }

    static readonly string[] BuildTabNamesEn = { "Functional", "Indoors", "Outdoors" };
    static string BuildTabLabel(int i) => Loc.IsEnglish ? BuildTabNamesEn[i] : BuildTabNames[i];

    static readonly string[] FurnitureNamesEn =
    {
        "Tavern Table", "Table & Chairs", "Chair", "Bench", "Counter", "Contract Board", "Bookcase", "Barrel", "Crates",
        "Bar Counter", "Weapon Rack", "Appraisal Crystal", "Display Stand", "Chandelier", "Torch", "Hearth", "Banner", "Rug", "Showcase", "Bed", "Guildmaster's Chair",
        "Mana Lamp",
        "Wooden Plaza Bench", "Flower Pot", "Flower Pots", "Long Wooden Planter", "Street Lamp", "Banner Lamp",
        "Small Fountain", "Guild Statue", "Planted Tree", "Entrance Arch with Crest",
        "Mailbox", "Guildmaster's Desk",
        "Visitor Chair", "Contract Cabinet", "Map Table", "Realm Orb", "Trophy Case", "Beast Skull",
        "Treasure Chest", "Hourglass", "Drinks Table", "Guildmaster Portrait",
        "Stone Plaza Bench", "Long Stone Planter", "Small Well", "Alchemy Table",
        "Storage Rack", "Vocation Crystal", "Purification Altar",
        "Boss Trophy", "Display Mannequin", "Treasury Vault", "Training Dummy",
        "Runic Anvil", "Kitchen Hearth", "Auction Podium",
        "Storeroom Weapon Rack", "Armour Stand", "Tailor's Table",
    };

    static string FurnitureLabel(FurnitureType type) =>
        Loc.IsEnglish && (int)type >= 0 && (int)type < FurnitureNamesEn.Length
            ? FurnitureNamesEn[(int)type]
            : Furniture.Names[(int)type];

    static string EffectOf(int entry)
    {
        if (!Loc.IsEnglish) return Catalog[entry].effect;
        return Catalog[entry].building switch
        {
            Building.Table => "+2 roster slots: attract more adventurers",
            Building.MissionBoard => "+20% reward and +1 dungeon per day",
            Building.AppraisalCrystal => "+15% weapon and dungeon appraisal accuracy",
            Building.Tavern => "+5% guild share on Crown contracts",
            _ when Catalog[entry].model == FurnitureType.StorageRack => "+100 resources in the storeroom; shows 12 products with their names",
            _ when Catalog[entry].model == FurnitureType.StoreWeaponRack => "+10 weapons in the storeroom; shows the stored weapons",
            _ when Catalog[entry].model == FurnitureType.StoreArmourStand => "+5 armour pieces in the storeroom; shows a stored outfit",
            _ when Catalog[entry].model == FurnitureType.TailorTable => "Tailor's table (E): sew civil clothes, keep your designs and your wardrobe",
            _ => Catalog[entry].model == FurnitureType.AlchemyTable
                ? "Alchemy station (E): brew potions and antidotes"
                : Catalog[entry].effect,
        };
    }

    static string NameOf(int entry) => Catalog[entry].building is Building b ? DisplayText.Of(b) : FurnitureLabel(Catalog[entry].model);
    int CostOf(int entry)
    {
        return Catalog[entry].building is Building b
            ? (guild != null ? guild.CostOf(b) : Guild.Cost(b))
            : (guild != null ? guild.DecorationCost(Catalog[entry].cost) : Catalog[entry].cost);
    }
    float WidthOf(int entry)
    {
        var item = Catalog[entry];
        if (item.model == FurnitureType.Counter) return GuildHall.CounterLength(guild?.CounterLevel ?? 1);
        if (item.model == FurnitureType.EntranceArch)
        {
            var plan = ActiveTownPlan();
            return plan != null ? (float)plan.MainAvenue.Width + 1f : Furniture.DefaultEntranceArchSpan;
        }
        return 0f;
    }

    float GateDoorwayZ() => ActiveTownPlan() is TownPlan plan
        ? -(float)plan.WallRadius(TownTuning.MainAvenueAngle)
        : GateDoorwayCentre.z;

    bool HasEntranceArch(int ignorePlacedIndex = -1)
    {
        for (int i = 0; i < placed.Count; i++)
        {
            if (i == ignorePlacedIndex || !placed[i].piece) continue;
            if (Catalog[placed[i].entry].model == FurnitureType.EntranceArch) return true;
        }
        return false;
    }

    void AddOutdoorTakenRects(List<Rect> target, FurnitureType model, GameObject piece)
    {
        if (!Furniture.TakesFloor(model)) return;
        if (model == FurnitureType.EntranceArch)
        {
            var (left, right) = GuildHall.EntranceArchPillarFootprints(piece.transform.position, WidthOf(System.Array.FindIndex(Catalog, c => c.model == FurnitureType.EntranceArch)));
            target.Add(left);
            target.Add(right);
            return;
        }
        target.Add(Furniture.Footprint(piece));
    }

    static bool IsCounter(int entry) => Catalog[entry].model == FurnitureType.Counter;
    int PlacedCounter => placed.FindIndex(q => IsCounter(q.entry) && q.piece);

    static Vector3 CounterDefaultSpot() => GuildHall.CounterDefault;

    // Guilds founded before the bare hall start with their counter standing.
    void PlaceFurnishedCounter(List<Rect> taken)
    {
        int entry = System.Array.FindIndex(Catalog, c => c.model == FurnitureType.Counter), seed = rng != null ? rng.Next() : hallSeed;
        var piece = Make(entry, CounterDefaultSpot(), Quaternion.identity, seed);
        if (!GuildHall.Fits(Furniture.Footprint(piece), taken)
            && GuildHall.TryNearestFreeSpot(piece, CounterDefaultSpot(), takesFloor: true, taken, out var spot, out var rot))
        {
            piece.transform.SetPositionAndRotation(spot, rot);
            SyncMovedEssentialPiece(entry, piece);
        }
        placed.Add((entry, seed, piece));
        taken.Add(Furniture.Footprint(piece));
        nextLampScan = 0f;
    }

    static readonly float[] CounterShifts = { 0f, -0.5f, 0.5f, -1f, 1f, -1.5f, 1.5f }; // metres along itself, to make room for a longer one

    // The next level in the counter's place, moved along itself if that makes it fit. Says why not, and then costs nothing.
    public bool UpgradeCounter()
    {
        int at = PlacedCounter;
        if (guild.CounterUpgradeLack() != Guild.UpgradeLack.None) return false;
        if (at < 0) { Log("Coloca primero el mostrador (B → Funcionales)"); return false; }
        var (entry, seed, old) = placed[at];
        int level = guild.CounterLevel + 1;
        var trial = Furniture.Create(FurnitureType.Counter, seed, style, width: GuildHall.CounterLength(level));
        var rot = old.transform.rotation;
        Vector3? place = null;
        foreach (float shift in CounterShifts)
        {
            var pos = old.transform.position + rot * Vector3.right * shift;
            trial.transform.SetPositionAndRotation(pos, rot);
            if (!Fits(entry, pos, rot.eulerAngles.y, Furniture.Footprint(trial), at)) continue;
            place = pos;
            break;
        }
        trial.SetActive(false);
        Destroy(trial);
        if (!(place is Vector3 spot))
        {
            Log($"El mostrador de nivel {level} mide {GuildHall.CounterLength(level):0.0} m y no entra ahí: hazle lugar o muévelo (no se cobró nada)");
            return false;
        }
        if (!guild.UpgradeCounter()) return false;
        old.SetActive(false);
        Destroy(old);
        placed[at] = (entry, seed, Make(entry, spot, rot, seed));
        nextLampScan = 0f;
        GuildSfx.PlayWoodPlace();
        Log($"Mostrador mejorado a nivel {level}: {level} filas de misiones");
        WarnOfCoveredQueues();
        Save();
        return true;
    }

    void WarnOfCoveredQueues()
    {
        nextQueueCheck = 0f;
        int at = PlacedCounter;
        if (at < 0) return;
        var piece = placed[at].piece.transform;
        if (QueueWarning(piece.position, piece.eulerAngles.y, guild.CounterLevel) is string warning) Log(warning);
    }

    readonly List<(int entry, int seed, GameObject piece)> placed = new List<(int, int, GameObject)>();
    // Decorative pieces taken down: kept with their seed and placed again for free from the build menu (decision 2026-12-08).
    readonly List<(int entry, int seed)> storedPieces = new List<(int, int)>();
    int StoredIndex(int entry) => Catalog[entry].building == null ? storedPieces.FindIndex(p => p.entry == entry) : -1;
    int StoredCount(int entry) => Catalog[entry].building == null ? storedPieces.FindAll(p => p.entry == entry).Count : 0;
    public int StoredPieceCount => storedPieces.Count;

    // The decorations' ambience for the rules (AmbienceRules): every placed piece that is not a building, by its type name.
    void RefreshAmbience()
    {
        if (guild == null) return;
        var pieces = new List<string>();
        foreach (var p in placed)
            if (p.piece && Catalog[p.entry].building == null) pieces.Add(Catalog[p.entry].model.ToString());
        guild.Ambience = AmbienceRules.Of(pieces);
    }
    readonly List<Rect> hallTaken = new List<Rect>(); // floor the hall's own furniture covers
    GameObject hall;
    int hallSeed;
    FurnitureStyle style;
    TownPlan activeTownPlan;

    TownPlan ActiveTownPlan() => HasTerritory() && territory.Plan != null ? territory.Plan : activeTownPlan;

    public int HallSeed => hallSeed;
    public bool HasHallSeed { get; private set; }
    const float AimSlack = 0.25f; // metres around a placed piece's footprint that still count as aiming at it (half the snap step)
    public int PlacedCount => placed.Count;
    public GameObject PlacedPiece(int index) => index >= 0 && index < placed.Count ? placed[index].piece : null;

    bool building;
    int selected, ghostSeed;
    BuildTab buildTab = BuildTab.Functional;
    readonly int[] tabSelected = { -1, -1, -1 };
    GameObject ghost, marker;
    float ghostRotation;
    int aimedPlacedIndex = -1;
    int movingPieceIndex = -1;
    Vector3 moveSavedPosition;
    Quaternion moveSavedRotation;
    float moveRotation;
    bool buildCursorFreed;
    CursorLockMode savedBuildCursorLock;
    bool savedBuildCursorVisible;

    void BuildHall(int seed)
    {
        if (hall) Destroy(hall);
        hallTaken.Clear();
        hallSeed = seed;
        HasHallSeed = true;
        if (guild != null) guild.Crest ??= Crest.FromSeed(seed);
        CrestArt.Guild = guild?.Crest ?? Crest.FromSeed(seed);
        style = FurnitureStyle.FromSeed(seed, CrestArt.Guild);
        var townPlan = TownPlan.Generate(seed);
        activeTownPlan = townPlan;
        ApplyRoadAndGatePlan(townPlan);
        hall = GuildHall.Build(GuildPlan.Starting(), seed, hallTaken, guild != null ? ContractList.Count(guild) : -1, CrestArt.Guild, HasUnreadLetters());
        ResetHallDoor();
        shownMailboxUnread = HasUnreadLetters();
        if (guild != null)
        {
            var rows = ContractList.Build(guild);
            BoardNotices.Attach(GuildHall.HallBoard, rows);
            shownNotices = ContractList.Count(guild);
            shownNoticeKey = NoticeKey(rows);
            shownNoticeHour = NoticeHourStamp(guild);
        }
        else
        {
            shownNotices = -1;
            shownNoticeKey = null;
            shownNoticeHour = -1;
        }
        HallLook.Attach(hall);
        nextLampScan = 0f;
        BuildSquare(); // the square outside the door, in the same style
        BuildRoadAndGate(townPlan);
        if (HasTerritory()) territory.BindGuild(seed, guild);
    }

    void Place(int entry, Vector3 position, Quaternion rotation, int seed)
    {
        placed.Add((entry, seed, Make(entry, position, rotation, seed)));
        CountStoreFurniture();
        RefreshAmbience();
        nextLampScan = 0f; // register any new light on the next frame so day/night scaling applies immediately
    }

    // Mission boards carry one paper notice per contract of the Crown still open.
    GameObject Make(int entry, Vector3 position, Quaternion rotation, int seed)
    {
        var model = Catalog[entry].model;
        var piece = Furniture.Create(model, seed, style,
            notices: model == FurnitureType.MissionBoard ? (guild != null ? ContractList.Count(guild) : -1) : -1,
            width: WidthOf(entry));
        piece.name = NameOf(entry);
        if (Furniture.TakesFloor(model)) Furniture.AddCollider(piece);
        if (model == FurnitureType.MissionBoard && guild != null)
            BoardNotices.Attach(piece, ContractList.Build(guild));
        piece.transform.SetPositionAndRotation(position, rotation);
        WireEssentialPiece(entry, piece, position, rotation, seed);
        if (GuildHall.IsInBuilding(position)) HallLook.Paint(piece);
        return piece;
    }

    void WireEssentialPiece(int entry, GameObject piece, Vector3 position, Quaternion rotation, int seed)
    {
        var item = Catalog[entry];
        float yaw = rotation.eulerAngles.y;
        if (item.building == null && item.model == FurnitureType.Counter)
        {
            GuildHall.SetCounterPlacement(position, yaw, guild?.CounterLevel ?? 1);
        }
        else if (item.model == FurnitureType.ClassCrystal)
        {
            GuildHall.SetCrystalPlacement(position);
        }
        else if (item.model == FurnitureType.MissionBoard && !GuildHall.HallBoard)
        {
            GuildHall.SetHallBoard(piece, position, yaw);
        }
        else if (item.model == FurnitureType.BossDesk)
        {
            var chair = AddBossChair(piece, seed);
            Furniture.AddCollider(chair);
            var seat = chair.GetComponentInChildren<Seat>();
            GuildHall.SetBossChairPlacement(chair.transform.position, seat);
        }
    }

    GameObject AddBossChair(GameObject desk, int seed)
    {
        var chair = Furniture.Create(FurnitureType.BossChair, seed ^ 0xB055, style);
        chair.name = "Sillón del Jefe";
        chair.transform.SetParent(desk.transform, false);
        chair.transform.localPosition = new Vector3(0f, 0f, 0.95f);
        chair.transform.localRotation = Quaternion.identity; // facing the desk
        return chair;
    }

    int shownNotices = -1;
    int shownNoticeHour = -1;
    string shownNoticeKey;
    bool shownMailboxUnread;

    int UnreadLetterCount()
    {
        if (guild == null || guild.Letters == null) return 0;
        int n = 0;
        for (int i = 0; i < guild.Letters.Count; i++)
            if (guild.Letters[i].State == LetterState.Unread) n++;
        return n;
    }

    bool HasUnreadLetters() => UnreadLetterCount() > 0;

    void RefreshMailbox()
    {
        if (guild == null) return;
        bool unread = HasUnreadLetters();
        if (unread != shownMailboxUnread || (GuildHall.HallMailbox && Furniture.IsMailboxFlagUp(GuildHall.HallMailbox) != unread))
        {
            shownMailboxUnread = unread;
            GuildHall.RefreshHallMailbox(hall, style, unread);
        }
    }

    static int NoticeHourStamp(Guild g) => g.Day * 24 + (int)(g.DayTime / Guild.HourSeconds);

    static string NoticeKey(IReadOnlyList<ContractRow> rows)
    {
        if (rows == null || rows.Count == 0) return "";
        var sb = new System.Text.StringBuilder(rows.Count * 20);
        for (int i = 0; i < rows.Count; i++)
        {
            if (i > 0) sb.Append('|');
            sb.Append(rows[i].Name).Append(':').Append(rows[i].DaysLeft);
        }
        return sb.ToString();
    }

    // Rebuilt only when the open contracts (count or hourly key) change.
    void RefreshBoards()
    {
        if (guild == null) return;
        int open = ContractList.Count(guild);
        int hour = NoticeHourStamp(guild);
        if (open != shownNotices || hour != shownNoticeHour)
        {
            var rows = ContractList.Build(guild);
            string key = NoticeKey(rows);
            shownNoticeHour = hour;
            if (open != shownNotices || key != shownNoticeKey)
            {
                shownNotices = open;
                shownNoticeKey = key;
                if (GuildHall.HallBoard != null && !GuildHall.StartEmpty)
                {
                    GuildHall.RefreshHallBoard(hall, style, open);
                    BoardNotices.Attach(GuildHall.HallBoard, rows);
                }
                Rebuild(FurnitureType.MissionBoard);
            }
        }
    }

    void Rebuild(FurnitureType model)
    {
        for (int i = 0; i < placed.Count; i++)
        {
            var (entry, seed, piece) = placed[i];
            if (Catalog[entry].model != model) continue;
            var rebuilt = Make(entry, piece.transform.position, piece.transform.rotation, seed);
            if (movingPieceIndex == i) rebuilt.SetActive(false);
            if (model == FurnitureType.MissionBoard)
            {
                if (guild != null) BoardNotices.Attach(rebuilt, ContractList.Build(guild));
                if (piece == GuildHall.HallBoard)
                    GuildHall.SetHallBoard(rebuilt, rebuilt.transform.position, rebuilt.transform.eulerAngles.y);
            }
            placed[i] = (entry, seed, rebuilt);
            Destroy(piece);
        }
    }

    int OwnedCount(int entry)
    {
        if (Catalog[entry].building is Building b)
            return guild != null ? guild.BuiltCount(b) : 0;
        var model = Catalog[entry].model;
        int count = 0;
        for (int i = 0; i < placed.Count; i++)
            if (placed[i].piece && Catalog[placed[i].entry].model == model) count++;
        return count;
    }

    void EnsureMarker()
    {
        if (marker) return;
        // The footprint under the preview or aimed piece: green where valid, red where blocked.
        marker = new GameObject("Huella");
        for (int i = 0; i < 4; i++)
        {
            var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            edge.name = "Borde" + i;
            edge.transform.SetParent(marker.transform, false);
            DestroyImmediate(edge.GetComponent<Collider>());
        }
        var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fill.name = "Relleno";
        fill.transform.SetParent(marker.transform, false);
        DestroyImmediate(fill.GetComponent<Collider>());
    }

    const float MarkerBorderThickness = 0.06f;

    void ShowMarker(Rect footprint, bool green)
    {
        EnsureMarker();
        marker.SetActive(true);
        marker.transform.position = new Vector3(footprint.center.x, MarkerY, footprint.center.y);
        marker.transform.localScale = Vector3.one;
        var mat = Furniture.Glow(green ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.2f, 0.15f), 0.8f).Material;
        float w = footprint.width;
        float h = footprint.height;
        float t = MarkerBorderThickness;
        var b0 = marker.transform.GetChild(0);
        b0.localPosition = new Vector3(0f, 0f, h * 0.5f);
        b0.localScale = new Vector3(w + t, 0.012f, t);
        var b1 = marker.transform.GetChild(1);
        b1.localPosition = new Vector3(0f, 0f, -h * 0.5f);
        b1.localScale = new Vector3(w + t, 0.012f, t);
        var b2 = marker.transform.GetChild(2);
        b2.localPosition = new Vector3(w * 0.5f, 0f, 0f);
        b2.localScale = new Vector3(t, 0.012f, h);
        var b3 = marker.transform.GetChild(3);
        b3.localPosition = new Vector3(-w * 0.5f, 0f, 0f);
        b3.localScale = new Vector3(t, 0.012f, h);
        for (int i = 0; i < 4; i++)
            marker.transform.GetChild(i).GetComponent<Renderer>().sharedMaterial = mat;

        // Keep the centre transparent when valid so rugs and furniture show their real pattern/colour.
        var fill = marker.transform.GetChild(4);
        fill.gameObject.SetActive(!green);
        if (!green)
        {
            fill.localPosition = Vector3.zero;
            fill.localScale = new Vector3(w, 0.01f, h);
            fill.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }

    void CreateGhost(int entry, int seed)
    {
        if (ghost) Destroy(ghost);
        var model = Catalog[entry].model;
        ghost = MeasurePiece(entry, seed);
        ghost.name = "Vista previa"; // no collider: the Boss walks through the preview
        if (model == FurnitureType.Counter) AttachQueuePreview(ghost, guild?.CounterLevel ?? 1);
        EnsureMarker();
    }

    // The piece as Make builds it, the desk's chair included, wired to nothing: to preview it or to measure it.
    GameObject MeasurePiece(int entry, int seed)
    {
        var model = Catalog[entry].model;
        var piece = Furniture.Create(model, seed, style,
            notices: model == FurnitureType.MissionBoard ? (guild != null ? ContractList.Count(guild) : -1) : -1,
            width: WidthOf(entry));
        if (model == FurnitureType.BossDesk) AddBossChair(piece, seed);
        return piece;
    }

    static readonly Color LaneMissions = new Color(0.20f, 0.80f, 1f), LaneShop = new Color(0.98f, 0.80f, 0.24f), LaneStaff = new Color(0.98f, 0.56f, 0.16f), LaneCovered = new Color(1f, 0.16f, 0.12f);
    const float LaneAlpha = 0.42f, LaneGlow = 1.3f, LaneWidth = 0.82f, LanePlace = 0.56f;
    readonly List<Material> previewLanes = new List<Material>(); // one per queue: it turns red when something stands in it
    string previewQueueWarning;

    // Lights on the floor where customers will queue (missions blue, shop gold) and the staff stand (amber).
    void AttachQueuePreview(GameObject ghost, int level)
    {
        ProceduralMesh.Init();
        var root = new GameObject("VistaPreviaFila");
        root.transform.SetParent(ghost.transform, false);
        root.AddComponent<QueuePreviewMarker>();
        foreach (var old in previewLanes) Destroy(old);
        previewLanes.Clear();
        previewQueueWarning = null;

        void Strip(string name, Material mat, Vector3 pos, Vector3 scale, Mesh mesh)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        const float y = 0.045f;
        float run = (QueuePlacesChecked - 1) * GuildHall.CounterQueueStepZ;
        for (int lane = 0; lane <= level; lane++)
        {
            var mat = LaneMaterial(lane == level ? LaneShop : LaneMissions);
            previewLanes.Add(mat);
            float x = GuildHall.CounterLane(level, lane);
            Strip($"Carril_{lane}", mat, new Vector3(x, y, QueueFirstZ - run * 0.5f), new Vector3(LaneWidth, 0.01f, run + LaneWidth), ProceduralMesh.cube);
            for (int i = 0; i < QueuePlacesChecked; i++)
                Strip($"Lugar_{lane}_{i}", mat, new Vector3(x, y + 0.01f, QueueFirstZ - i * GuildHall.CounterQueueStepZ), new Vector3(LanePlace, 0.012f, LanePlace), ProceduralMesh.cylinder);
        }
        Strip("ZonaPersonal", LaneMaterial(LaneStaff), new Vector3(0f, y, GuildHall.CounterStaffZ), new Vector3(GuildHall.CounterLength(level) - 0.4f, 0.01f, 0.85f), ProceduralMesh.cube);
    }

    // Its own copy: CombatFx hands the same material to everyone who asks for a colour, and these are tinted one by one.
    static Material LaneMaterial(Color c) => new Material(CombatFx.Transparent(new Color(c.r, c.g, c.b, LaneAlpha), c * LaneGlow));

    static void TintLane(Material m, Color c)
    {
        m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, LaneAlpha));
        m.SetColor("_EmissionColor", c * LaneGlow);
    }

    // For tests: the preview of a piece at a place, as the Boss sees it while building.
    public GameObject PreviewForPictures(FurnitureType model, Vector3 position, float yaw)
    {
        int entry = CatalogEntryOf(model);
        CreateGhost(entry, ghostSeed);
        ghost.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        SyncQueuePreview(entry);
        return ghost;
    }

    // Each frame the counter's preview moves: red queues where something stands, and the words for it.
    void SyncQueuePreview(int entry)
    {
        if (!IsCounter(entry)) { previewQueueWarning = null; return; }
        int level = guild.CounterLevel;
        var at = ghost.transform.position;
        float yaw = ghost.transform.eulerAngles.y;
        for (int lane = 0; lane <= level && lane < previewLanes.Count; lane++)
            TintLane(previewLanes[lane], QueueBlocker(at, yaw, level, lane) != null ? LaneCovered : lane == level ? LaneShop : LaneMissions);
        previewQueueWarning = QueueWarning(at, yaw, level);
    }

    void SyncBuildCursor(bool freeCursor)
    {
        if (freeCursor == buildCursorFreed) return;
        if (freeCursor)
        {
            savedBuildCursorLock = Cursor.lockState;
            savedBuildCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            buildCursorFreed = true;
        }
        else
        {
            RestoreBuildCursor();
        }
    }

    void RestoreBuildCursor()
    {
        if (!buildCursorFreed) return;
        Cursor.lockState = savedBuildCursorLock;
        Cursor.visible = savedBuildCursorVisible;
        buildCursorFreed = false;
    }

    bool CancelBuildMoveIfActive()
    {
        if (movingPieceIndex < 0) return false;
        CancelBuildMove(restoreTransform: true);
        if (building) Select(selected);
        return true;
    }

    void CancelBuildMove(bool restoreTransform)
    {
        if (movingPieceIndex >= 0 && movingPieceIndex < placed.Count && placed[movingPieceIndex].piece)
        {
            var piece = placed[movingPieceIndex].piece;
            if (restoreTransform) piece.transform.SetPositionAndRotation(moveSavedPosition, moveSavedRotation);
            piece.SetActive(true);
        }
        movingPieceIndex = -1;
    }

    void SetBuildMode(bool active)
    {
        bool changed = building != active;
        if (!active)
        {
            CancelBuildMove(restoreTransform: true);
            RestoreBuildCursor();
            CloseBuildThumbStage();
            aimedPlacedIndex = -1;
        }
        else // a card on screen would hold the camera, and its clicks and keys would reach the pieces behind it
        {
            inspectedNpc = null;
            ClearModerationUiState();
            showAdventurerCard = false;
        }
        building = active;
        ShowHomePreview(null);
        if (ghost) Destroy(ghost);
        if (marker) Destroy(marker);
        if (active) Select(selected);
        if (changed) NotifyTutorialBuildModeChanged(active);
    }

    void Select(int entry)
    {
        selected = entry;
        buildTab = TabOf(entry);
        tabSelected[(int)buildTab] = entry;
        int stored = StoredIndex(entry);
        if (stored >= 0) ghostSeed = storedPieces[stored].seed; // the kept piece is the one that goes down
        if (movingPieceIndex < 0) CreateGhost(entry, ghostSeed);
    }

    void SetBuildTab(BuildTab tab)
    {
        var entries = TabEntries[(int)tab];
        if (entries.Length == 0) return;
        int candidate = tabSelected[(int)tab];
        if (candidate < 0 || System.Array.IndexOf(entries, candidate) < 0) candidate = entries[0];
        Select(candidate);
    }

    void SwitchBuildTab(int delta)
    {
        int count = BuildTabNames.Length;
        int next = (((int)buildTab + delta) % count + count) % count;
        SetBuildTab((BuildTab)next);
    }

    void StepInCurrentTab(int delta)
    {
        var entries = TabEntries[(int)buildTab];
        int idx = System.Array.IndexOf(entries, selected);
        if (idx < 0) idx = 0;
        int next = ((idx + delta) % entries.Length + entries.Length) % entries.Length;
        Select(entries[next]);
    }

    // Footprints placement must not overlap: the hall's furniture, every placed piece that takes floor, and the Boss himself.
    Rect PlayerFootprint()
    {
        var p = player.transform.position;
        return Rect.MinMaxRect(p.x - 0.45f, p.z - 0.45f, p.x + 0.45f, p.z + 0.45f);
    }

    bool Fits(int entry, Vector3 position, float yawDegrees, Rect footprint, int ignorePlacedIndex = -1, bool ignorePlayer = false)
    {
        var model = Catalog[entry].model;
        var standing = ignorePlayer ? new Rect(1e6f, 1e6f, 0f, 0f) : PlayerFootprint();
        if (model == FurnitureType.EntranceArch)
        {
            if (HasEntranceArch(ignorePlacedIndex)) return false;
            var archTaken = new List<Rect> { standing };
            for (int i = 0; i < placed.Count; i++)
            {
                if (i == ignorePlacedIndex || !placed[i].piece) continue;
                AddOutdoorTakenRects(archTaken, Catalog[placed[i].entry].model, placed[i].piece);
            }
            return GuildHall.FitsEntranceArch(position, yawDegrees, WidthOf(entry), ActiveTownPlan(), GateDoorwayZ(), archTaken);
        }
        if (Furniture.IsOutdoor(model))
        {
            var outdoorTaken = new List<Rect> { standing };
            for (int i = 0; i < placed.Count; i++)
            {
                if (i == ignorePlacedIndex || !placed[i].piece) continue;
                AddOutdoorTakenRects(outdoorTaken, Catalog[placed[i].entry].model, placed[i].piece);
            }
            return GuildHall.FitsOutdoor(footprint, ActiveTownPlan(), outdoorTaken);
        }
        // Rugs, chandeliers and wall pieces go over or under others, but not inside one like themselves (a double click paid two).
        if (Furniture.OnWall(model) || !Furniture.TakesFloor(model))
            for (int i = 0; i < placed.Count; i++)
                if (i != ignorePlacedIndex && placed[i].entry == entry && placed[i].piece
                    && (placed[i].piece.transform.position - position).sqrMagnitude < BuildGridStep * BuildGridStep) return false;
        // shortcut: wall pieces only keep off doors (KeepClear), not off the board or each other; check those if players stack them.
        if (Furniture.OnWall(model)) return GuildHall.Fits(footprint, System.Array.Empty<Rect>());
        if (!Furniture.TakesFloor(model)) return GuildHall.Inside(footprint); // rugs and chandeliers go under or over
        var taken = new List<Rect>(hallTaken) { standing };
        bool movingCounter = IsCounter(entry);
        for (int i = 0; i < placed.Count; i++)
        {
            if (i == ignorePlacedIndex || !placed[i].piece) continue;
            var q = placed[i];
            if (movingCounter && IsCounter(q.entry)) continue;
            if (Furniture.TakesFloor(Catalog[q.entry].model)) taken.Add(Furniture.Footprint(q.piece));
        }
        return GuildHall.Fits(footprint, taken);
    }

    int FindAimedPlacedPiece(Ray ray, bool hasFloorHit, Vector3 floorPoint)
    {
        if (Physics.Raycast(ray, out var hit, BuildReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            for (int i = 0; i < placed.Count; i++)
            {
                var piece = placed[i].piece;
                if (piece && piece.activeInHierarchy && hit.collider.transform.IsChildOf(piece.transform))
                    return i;
            }
        }
        if (!hasFloorHit) return -1;
        // The grid snap can leave a piece just past the aimed floor point, so the footprint gets half a snap step of slack.
        Vector2 xz = new Vector2(floorPoint.x, floorPoint.z);
        int best = -1;
        float bestSq = float.MaxValue;
        for (int i = 0; i < placed.Count; i++)
        {
            var piece = placed[i].piece;
            if (!piece || !piece.activeInHierarchy) continue;
            var fp = Furniture.Footprint(piece);
            var near = Rect.MinMaxRect(fp.xMin - AimSlack, fp.yMin - AimSlack, fp.xMax + AimSlack, fp.yMax + AimSlack);
            if (!near.Contains(xz)) continue;
            float sq = (fp.center - xz).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = i; }
        }
        return best;
    }

    const float BuildGridStep = 0.1f;

    static Vector3 SnapFloorPoint(Vector3 point) =>
        new Vector3(Mathf.Round(point.x / BuildGridStep) * BuildGridStep, 0, Mathf.Round(point.z / BuildGridStep) * BuildGridStep);

    static void SnapPieceTransform(FurnitureType model, Vector3 floorPoint, float rawYaw, out Vector3 snappedPos, out float snappedYaw)
    {
        if (model == FurnitureType.EntranceArch)
        {
            snappedPos = new Vector3(0f, 0f, Mathf.Round(floorPoint.z * 2f) / 2f);
            snappedYaw = Mathf.Round(rawYaw / 180f) * 180f;
            return;
        }
        if (Furniture.OnWall(model))
        {
            snappedPos = GuildHall.SnapToWall(floorPoint, out snappedYaw);
            return;
        }
        snappedPos = SnapFloorPoint(floorPoint);
        snappedYaw = rawYaw;
    }

    void LogRefusal(int entry, int ignorePlacedIndex = -1)
    {
        var model = Catalog[entry].model;
        if (model == FurnitureType.EntranceArch)
        {
            Log(HasEntranceArch(ignorePlacedIndex)
                ? $"Solo puede haber un {NameOf(entry)} por gremio"
                : $"No se puede colocar ahí: {NameOf(entry)} solo va en la avenida principal, entre la plaza y la puerta");
            return;
        }
        Log(Furniture.IsOutdoor(model)
            ? $"No se puede colocar ahí: {NameOf(entry)} va en la plaza del pueblo o al costado de avenidas y calles, sin tapar pasos ni parcelas"
            : $"No cabe ahí: {NameOf(entry)} pisaría otra pieza, la pared o un paso que debe quedar libre");
    }

    void StartBuildMove(int index)
    {
        var (entry, seed, piece) = placed[index];
        movingPieceIndex = index;
        aimedPlacedIndex = -1;
        moveSavedPosition = piece.transform.position;
        moveSavedRotation = piece.transform.rotation;
        float step = Catalog[entry].model == FurnitureType.EntranceArch ? 180f : 90f;
        moveRotation = Mathf.Round(moveSavedRotation.eulerAngles.y / step) * step;
        piece.SetActive(false);
        CreateGhost(entry, seed);
    }

    void BuildMoveStep(Keyboard keyboard, Mouse mouse, bool hasFloorHit, Vector3 floorPoint, bool altHeld, bool justPicked = false)
    {
        if (movingPieceIndex < 0 || movingPieceIndex >= placed.Count || !placed[movingPieceIndex].piece)
        {
            movingPieceIndex = -1;
            Select(selected);
            return;
        }
        if (!justPicked && keyboard.mKey.wasPressedThisFrame)
        {
            CancelBuildMoveIfActive();
            return;
        }
        int entry = placed[movingPieceIndex].entry;
        var model = Catalog[entry].model;
        if (keyboard.rKey.wasPressedThisFrame) moveRotation += model == FurnitureType.EntranceArch ? 180f : 90f;

        ghost.SetActive(hasFloorHit);
        if (!hasFloorHit)
        {
            marker.SetActive(false);
            return;
        }

        SnapPieceTransform(model, floorPoint, moveRotation, out var snapPos, out float snapYaw);
        ghost.transform.SetPositionAndRotation(snapPos, Quaternion.Euler(0, snapYaw, 0));
        var footprint = Furniture.Footprint(ghost);
        bool fits = Fits(entry, snapPos, snapYaw, footprint, movingPieceIndex);
        ShowMarker(footprint, green: fits);
        SyncQueuePreview(entry);

        if (justPicked || altHeld || !mouse.leftButton.wasPressedThisFrame) return;
        if (!fits) { LogRefusal(entry, movingPieceIndex); return; }

        var moved = placed[movingPieceIndex];
        moved.piece.transform.SetPositionAndRotation(ghost.transform.position, ghost.transform.rotation);
        moved.piece.SetActive(true);
        SyncMovedEssentialPiece(moved.entry, moved.piece);
        movingPieceIndex = -1;
        nextLampScan = 0f;
        Log($"Movido: {NameOf(moved.entry)}");
        WarnOfCoveredQueues();
        Select(selected);
        Save();
    }

    void SyncMovedEssentialPiece(int entry, GameObject piece)
    {
        if (!piece) return;
        var item = Catalog[entry];
        Vector3 pos = piece.transform.position;
        float yaw = piece.transform.rotation.eulerAngles.y;
        if (item.building == null && item.model == FurnitureType.Counter)
            GuildHall.SetCounterPlacement(pos, yaw, guild?.CounterLevel ?? 1);
        else if (item.model == FurnitureType.ClassCrystal)
            GuildHall.SetCrystalPlacement(pos);
        else if (item.model == FurnitureType.MissionBoard && GuildHall.HallBoard == piece)
            GuildHall.SetHallBoard(piece, pos, yaw);
        else if (item.model == FurnitureType.BossDesk)
        {
            var seat = piece.GetComponentInChildren<Seat>();
            if (seat) GuildHall.SetBossChairPlacement(seat.transform.position, seat);
        }
    }

    void RemovePlacedPiece(int index)
    {
        if (index < 0 || index >= placed.Count || !placed[index].piece) return;
        var (entryIndex, seed, piece) = placed[index];
        var entry = Catalog[entryIndex];
        int refund = 0;
        if (entry.building is Building b)
        {
            if (b == Building.ShopCounter || b == Building.DisplayCase)
            {
                Log($"No se puede quitar {NameOf(entryIndex)}: es permanente");
                return;
            }
            refund = guild.Demolish(b);
            if (refund < 0) return;
            if (b == Building.Table) lastCapacity = Mathf.Min(lastCapacity, guild.Capacity);
        }
        else storedPieces.Add((entryIndex, seed)); // kept, not refunded: no copper from selling back what materials paid for
        if (IsCounter(entryIndex)) GuildHall.ClearCounterPlacement();
        bool wasBoard = piece == GuildHall.HallBoard;
        if (wasBoard)
            GuildHall.SetHallBoard(null, Vector3.zero, 0f);
        if (entry.building == null && entry.model == FurnitureType.BossDesk) GuildHall.SetBossChairPlacement(Vector3.zero, null); // another desk standing takes over below
        piece.SetActive(false);
        Destroy(piece);
        placed.RemoveAt(index);
        // Another counter, board or desk still standing takes over.
        var gone = entry.model;
        if (gone == FurnitureType.Counter || wasBoard || gone == FurnitureType.BossDesk)
            foreach (var other in placed)
            {
                if (!other.piece || Catalog[other.entry].model != gone) continue;
                var at = other.piece.transform;
                if (wasBoard) GuildHall.SetHallBoard(other.piece, at.position, at.eulerAngles.y);
                else if (gone == FurnitureType.Counter) GuildHall.SetCounterPlacement(at.position, at.eulerAngles.y, guild?.CounterLevel ?? 1);
                else if (other.piece.GetComponentInChildren<Seat>() is Seat seat) GuildHall.SetBossChairPlacement(seat.transform.position, seat);
                break;
            }
        CountStoreFurniture();
        RefreshAmbience();
        nextLampScan = 0f;
        Log(entry.building != null ? $"Quitado: {NameOf(entryIndex)} (devuelve {Currency.Format(refund)})"
            : $"Guardado: {NameOf(entryIndex)} (se vuelve a colocar gratis desde construcción)");
        if (IsCounter(entryIndex) && !GuildHall.HasCounterPlaced) DismissCounterQueue();
        Save();
    }

    // With no counter nobody can answer: whoever waited there goes back to the hall, with no reputation or happiness lost.
    void DismissCounterQueue()
    {
        const string reason = "el Jefe quitó el mostrador";
        if (party.Count > 0) DisbandFormingParty(reason);
        foreach (var npc in counterQueue)
            if (npc) npc.Rest();
        counterQueue.Clear();
        foreach (var req in counterRequests.ToArray()) // the shop counter's trades go on
        {
            if (IsMissionRequest(req)) DisbandParty(req, reason);
            else if (req.Kind == CounterRequestKind.Plot)
            {
                ClearPlotRequest(req);
                if (req.Party.Count > 0 && req.Party[0]) req.Party[0].Rest();
            }
        }
    }

    // The Blender pieces have two models, by the seed's last bit: F always shows the other one.
    int NextLook(int seed) => (rng.Next() & ~1) | (~seed & 1);

    const int RerollAttempts = 12;

    void RerollPlacedPiece(int index)
    {
        if (index < 0 || index >= placed.Count || !placed[index].piece) return;
        var (entry, oldSeed, piece) = placed[index];
        bool statue = Catalog[entry].model == FurnitureType.GuildStatue;
        // The statue steps to the next class (its seed picks the class); everything else gets a random variant.
        // A variant may be bigger: one that does not fit here would be gone on the next load.
        int newSeed = oldSeed;
        bool fits = false;
        for (int i = 0; i < RerollAttempts && !fits; i++)
        {
            newSeed = statue ? unchecked(newSeed + 1) : NextLook(oldSeed);
            var trial = MeasurePiece(entry, newSeed);
            trial.transform.SetPositionAndRotation(piece.transform.position, piece.transform.rotation);
            fits = Fits(entry, piece.transform.position, piece.transform.eulerAngles.y, Furniture.Footprint(trial), index, ignorePlayer: true);
            trial.SetActive(false);
            Destroy(trial);
        }
        if (!fits) { Log(Loc.T($"{NameOf(entry)}: ninguna otra variante entra aquí", $"{NameOf(entry)}: no other variant fits here")); return; }
        var rebuilt = Make(entry, piece.transform.position, piece.transform.rotation, newSeed);
        if (piece == GuildHall.HallBoard)
            GuildHall.SetHallBoard(rebuilt, rebuilt.transform.position, rebuilt.transform.eulerAngles.y);
        piece.SetActive(false);
        Destroy(piece);
        placed[index] = (entry, newSeed, rebuilt);
        CountStoreFurniture();
        nextLampScan = 0f;
        Log(statue ? $"{NameOf(entry)}: ahora {DisplayText.Of(Furniture.StatueClassOf(newSeed))}" : $"Variante nueva: {NameOf(entry)}");
        Save();
    }

    void PlaceSelected(bool fits)
    {
        var entry = Catalog[selected];
        if (Catalog[selected].model == FurnitureType.EntranceArch && HasEntranceArch())
        {
            LogRefusal(selected);
            return;
        }
        if (!fits) { LogRefusal(selected); return; }
        if (IsCounter(selected) && PlacedCounter is int existing && existing >= 0) // there is only one: it moves
        {
            placed[existing].piece.transform.SetPositionAndRotation(ghost.transform.position, ghost.transform.rotation);
            SyncMovedEssentialPiece(selected, placed[existing].piece);
            GuildSfx.PlayWoodPlace();
            Log($"Movido: {NameOf(selected)}");
            WarnOfCoveredQueues();
            Save();
            return;
        }
        int stored = StoredIndex(selected);
        if (stored >= 0)
        {
            ghostSeed = storedPieces[stored].seed;
            storedPieces.RemoveAt(stored);
        }
        else if (entry.building == null && payWithMaterials)
        {
            string piece = entry.model.ToString();
            if (FurnitureMaterials.Of(piece).Count == 0) { Log($"{NameOf(selected)} solo se compra con cobre (T: pagar con cobre)"); return; }
            if (!FurnitureMaterials.Pay(guild, piece)) { Log($"Faltan materiales para {NameOf(selected)}: {MaterialsText(selected)}"); return; }
        }
        else
        {
            bool paid = entry.building is Building b ? guild.Build(b) : guild.Spend(CostOf(selected));
            if (!paid) { Log($"Falta dinero para {NameOf(selected)} ({Currency.Format(CostOf(selected))})"); return; }
        }

        Place(selected, ghost.transform.position, ghost.transform.rotation, ghostSeed);
        GuildSfx.PlayWoodPlace();
        Log(stored >= 0 ? $"Colocado: {NameOf(selected)} (guardado)" : $"Construido: {NameOf(selected)}");
        if (IsCounter(selected) || (Furniture.TakesFloor(entry.model) && !Furniture.IsOutdoor(entry.model))) WarnOfCoveredQueues();
        if (stored < 0 && entry.building == null && Furniture.IsOutdoor(entry.model))
            guild.News.Add(guild.Day, NewsKind.NewPiece, ("X", NameOf(selected)));
        ghostSeed = rng.Next(); // the next one is another variant
        Select(selected);
        if (entry.building != null) SummonUpToCapacity();
        Save();
    }

    void Build(Keyboard keyboard, Mouse mouse)
    {
        bool altHeld = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
        if (keyboard.hKey.wasPressedThisFrame) showBuildGuide = !showBuildGuide;
        SyncBuildCursor(altHeld);
        TickBuildThumbs();

        var ray = new Ray(cam.position, cam.forward);
        bool hasFloorHit = new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance) && distance < BuildReach;
        Vector3 floorPoint = hasFloorHit ? ray.GetPoint(distance) : Vector3.zero;

        if (movingPieceIndex >= 0)
        {
            BuildMoveStep(keyboard, mouse, hasFloorHit, floorPoint, altHeld);
            return;
        }

        Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        for (int i = 0; i < keys.Length; i++)
            if (keyboard[keys[i]].wasPressedThisFrame) Select(i);
        // Q is used at the counter (Serve) and E for world interactions (Gate, Well, Campfire) even in build mode, so Z/X switch tabs.
        if (keyboard.zKey.wasPressedThisFrame) SwitchBuildTab(-1);
        if (keyboard.xKey.wasPressedThisFrame) SwitchBuildTab(1);
        if (keyboard.tKey.wasPressedThisFrame)
        {
            payWithMaterials = !payWithMaterials;
            Log(payWithMaterials ? "Ahora pagas los muebles con materiales del almacén" : "Ahora pagas los muebles con cobre");
        }
        float wheel = mouse.scroll.ReadValue().y;
        if (wheel != 0) StepInCurrentTab(wheel < 0 ? 1 : -1);

        aimedPlacedIndex = FindAimedPlacedPiece(ray, hasFloorHit, floorPoint);

        if (keyboard.fKey.wasPressedThisFrame)
        {
            if (aimedPlacedIndex >= 0)
            {
                RerollPlacedPiece(aimedPlacedIndex);
            }
            else if (LookedAtHome() is Home aimedHome)
            {
                aimedHome.Seed = NextHomeSeed(aimedHome.Seed);
                Log(aimedHome.Owner != null
                    ? $"El Jefe cambió el estilo de la casa de {aimedHome.Owner.ShownName}"
                    : $"El Jefe cambió el estilo de la casa en la parcela {aimedHome.Plot + 1}", LogTab.Town, aimedHome.Owner);
                RefreshTown();
                Save();
            }
            else
            {
                ghostSeed = NextLook(ghostSeed);
                Select(selected);
            }
            aimedPlacedIndex = FindAimedPlacedPiece(ray, hasFloorHit, floorPoint);
        }

        if (aimedPlacedIndex >= 0)
        {
            if (keyboard.mKey.wasPressedThisFrame)
            {
                StartBuildMove(aimedPlacedIndex);
                BuildMoveStep(keyboard, mouse, hasFloorHit, floorPoint, altHeld, justPicked: true);
                return;
            }
            if (keyboard.deleteKey.wasPressedThisFrame)
            {
                RemovePlacedPiece(aimedPlacedIndex);
                Select(selected); // the ghost takes the look of a piece that just went into storage
                aimedPlacedIndex = FindAimedPlacedPiece(ray, hasFloorHit, floorPoint);
            }
        }

        // A house or shop in sight: R turns its door, F (above) its design, and an unfinished house shows itself finished.
        var aimedBuilding = aimedPlacedIndex < 0 ? LookedAtHome(shops: true) : null;
        if (keyboard.rKey.wasPressedThisFrame)
        {
            if (aimedBuilding != null) TurnHomeDoor(aimedBuilding);
            else ghostRotation += Catalog[selected].model == FurnitureType.EntranceArch ? 180f : 90f;
        }
        ShowHomePreview(aimedBuilding);
        if (aimedBuilding != null)
        {
            ghost.SetActive(false);
            marker.SetActive(false);
            return;
        }

        bool hoveringPlaced = aimedPlacedIndex >= 0 && aimedPlacedIndex < placed.Count && placed[aimedPlacedIndex].piece;
        if (!hasFloorHit)
        {
            ghost.SetActive(false);
            if (hoveringPlaced) ShowMarker(Furniture.Footprint(placed[aimedPlacedIndex].piece), green: true);
            else marker.SetActive(false);
            return;
        }

        ghost.SetActive(true); // active before measuring Furniture.Footprint so Renderer.bounds updates
        SnapPieceTransform(Catalog[selected].model, floorPoint, ghostRotation, out var snapPos, out float snapYaw);
        ghost.transform.SetPositionAndRotation(snapPos, Quaternion.Euler(0, snapYaw, 0));
        var footprint = Furniture.Footprint(ghost);
        bool fits = Fits(selected, snapPos, snapYaw, footprint);
        if (hoveringPlaced && !fits)
        {
            ghost.SetActive(false);
            ShowMarker(Furniture.Footprint(placed[aimedPlacedIndex].piece), green: true);
        }
        else // also over another piece where it fits: the click places it there, so it has to be seen
        {
            ShowMarker(footprint, green: fits);
            SyncQueuePreview(selected);
        }

        if (altHeld || !mouse.leftButton.wasPressedThisFrame) return;
        PlaceSelected(fits);
    }

    string BuildBottomHintText()
    {
        if (movingPieceIndex >= 0)
            return Loc.T("Clic: soltar aquí   R: girar   M o Esc: devolver a su sitio", "Click: drop here   R: rotate   M or Esc: return");
        if (aimedPlacedIndex >= 0 && aimedPlacedIndex < placed.Count)
        {
            string removeHint = Catalog[placed[aimedPlacedIndex].entry].building == Building.ShopCounter ? "" : Loc.T("   Supr: quitar", "   Del: remove");
            string fAimed = Catalog[placed[aimedPlacedIndex].entry].model == FurnitureType.GuildStatue ? Loc.T("F: otra clase", "F: swap class") : Loc.T("F: otra variante", "F: variant");
            return Loc.IsEnglish
                ? $"M: move   {fAimed}{removeHint}   Alt: cursor   B: exit"
                : $"M: mover   {fAimed}{removeHint}   Alt: cursor   B: salir";
        }
        if (LookedAtHome(shops: true) is Home aimedHome)
            return aimedHome.IsShop
                ? Loc.T("R: girar la puerta   Alt: cursor   B: salir", "R: rotate door   Alt: cursor   B: exit")
                : Loc.T("F: otro estilo de casa   R: girar la puerta   Alt: cursor   B: salir", "F: house style   R: rotate door   Alt: cursor   B: exit");
        string fHint = Loc.T("F: otra variante", "F: variant");
        return Loc.IsEnglish
            ? $"Click: place   R: rotate   {fHint}   T: pay with {(payWithMaterials ? "copper" : "materials")}   Scroll or 1-4: pick   Alt: cursor   B: exit"
            : $"Clic: colocar   R: girar   {fHint}   T: pagar con {(payWithMaterials ? "cobre" : "materiales")}   Rueda o 1-4: elegir   Alt: cursor   B: salir";
    }

    bool payWithMaterials; // T in build mode: decorations are paid from the guild's stock instead of copper

    // "2 tablones de roble + 1 trozo de mineral de hierro"; null for buildings and copper-only pieces.
    string MaterialsText(int entry)
    {
        if (Catalog[entry].building != null) return null;
        var bill = FurnitureMaterials.Of(Catalog[entry].model.ToString());
        if (bill.Count == 0) return null;
        return string.Join(" + ", bill.Select(b =>
        {
            string unit = ResourceText.Name(guild, b.Id, plural: b.Units != 1);
            if (string.IsNullOrEmpty(unit)) unit = b.Id;
            return $"{b.Units} {unit}";
        }));
    }

    // The card's short form: "6 madera + 4 hierro".
    string ShortMaterials(int entry)
    {
        if (Catalog[entry].building != null) return null;
        var bill = FurnitureMaterials.Of(Catalog[entry].model.ToString());
        if (bill.Count == 0) return null;
        return string.Join(" + ", bill.Select(b => $"{b.Units} {(b.Id == Guild.WoodId ? Loc.T("madera", "wood") : b.Id == "mineral_hierro" ? Loc.T("hierro", "iron") : b.Id)}"));
    }

    public int CatalogEntryOf(FurnitureType model) =>
        System.Array.FindIndex(Catalog, c => c.model == model && c.building == null);

    public TownPlan ActiveTownPlanForTest => ActiveTownPlan();
    public float MainGateZ => GateDoorwayZ();

    // Places a decoration through the exact same snap, ghost, footprint, Fits, spend, log and Save path the Boss uses in Build mode.
    public bool TryPlaceDecorationLikeBoss(FurnitureType model, Vector3 floorPoint, float yawDegrees, out GameObject piece, bool snap = true)
    {
        piece = null;
        int entry = CatalogEntryOf(model);
        if (entry < 0) return false;
        Select(entry);
        Vector3 pos;
        float yaw;
        if (snap) SnapPieceTransform(model, floorPoint, yawDegrees, out pos, out yaw);
        else { pos = floorPoint; yaw = yawDegrees; }
        ghost.SetActive(true);
        ghost.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var footprint = Furniture.Footprint(ghost);
        bool fits = Fits(entry, pos, yaw, footprint);
        int countBefore = placed.Count;
        PlaceSelected(fits);
        if (ghost) Destroy(ghost);
        if (marker) Destroy(marker);
        if (placed.Count <= countBefore) return false;
        piece = placed[placed.Count - 1].piece;
        return piece != null;
    }

    public bool CanFitDecorationLikeBoss(FurnitureType model, Vector3 floorPoint, float yawDegrees = 0f, bool snap = true)
    {
        int entry = CatalogEntryOf(model);
        if (entry < 0) return false;
        Vector3 pos;
        float yaw;
        if (snap) SnapPieceTransform(model, floorPoint, yawDegrees, out pos, out yaw);
        else { pos = floorPoint; yaw = yawDegrees; }
        var candidate = MeasurePiece(entry, ghostSeed);
        candidate.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var footprint = Furniture.Footprint(candidate);
        bool fits = Fits(entry, pos, yaw, footprint);
        DestroyImmediate(candidate);
        return fits;
    }
}

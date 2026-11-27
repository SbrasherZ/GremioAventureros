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
    const float MarkerY = 0.05f; // clears square cobbles (0.03 m) and main road crown (0.036 m) as well as hall planks
    const int MinCatalogWindow = 7;

    // What build mode offers, in HUD order: keys 1-4 pick the buildings, the mouse wheel walks the whole list.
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
        // Last, so the keys and the order of the four buildings above stay as they were.
        (FurnitureType.DisplayCase, Building.DisplayCase, 0, $"vende recursos a los aventureros en {Guild.CaseStallsByLevel[0]} puestos de hasta {Guild.CaseStockByLevel[0]} (E en la vitrina) y +{Guild.CaseSaleSlots} armas en la tienda"),
        (FurnitureType.Counter, Building.ShopCounter, 0, "mueve el mostrador existente gratis (no se compra otro)"),
        (FurnitureType.ManaLamp, null, ManaLampCost, null),
    };

    static string NameOf(int entry) => Catalog[entry].building is Building b ? DisplayText.Of(b) : Furniture.Names[(int)Catalog[entry].model];
    int CostOf(int entry) => Catalog[entry].building is Building b
        ? (guild != null ? guild.CostOf(b) : Guild.Cost(b))
        : (guild != null ? guild.DecorationCost(Catalog[entry].cost) : Catalog[entry].cost);
    static float WidthOf(int entry) => Catalog[entry].building == Building.ShopCounter ? Furniture.ShopCounterLength : 0;

    static Vector3 ShopCounterDefaultSpot() => new Vector3(GuildHall.Counter.x + 4.5f, 0f, GuildHall.Counter.z);

    void EnsureShopCounterPlaced(List<Rect> taken)
    {
        int entry = System.Array.FindIndex(Catalog, c => c.building == Building.ShopCounter);
        if (entry < 0) return;
        for (int i = 0; i < placed.Count; i++)
            if (Catalog[placed[i].entry].building == Building.ShopCounter && placed[i].piece) return;

        int seed = rng != null ? rng.Next() : hallSeed;
        var desired = ShopCounterDefaultSpot();
        var rot = Quaternion.identity; // front (-z) faces south into Reception
        var candidate = Make(entry, desired, rot, seed);
        var fp = Furniture.Footprint(candidate);
        if (!GuildHall.Fits(fp, taken)
            && GuildHall.TryNearestFreeSpot(candidate, desired, takesFloor: true, taken, out var spot, out var freeRot))
        {
            candidate.transform.SetPositionAndRotation(spot, freeRot);
            fp = Furniture.Footprint(candidate);
        }
        placed.Add((entry, seed, candidate));
        taken.Add(fp);
        nextLampScan = 0f;
    }

    readonly List<(int entry, int seed, GameObject piece)> placed = new List<(int, int, GameObject)>();
    readonly List<Rect> hallTaken = new List<Rect>(); // floor the hall's own furniture covers
    GameObject hall;
    int hallSeed;
    FurnitureStyle style;
    TownPlan activeTownPlan;

    TownPlan ActiveTownPlan() => HasTerritory() && territory.Plan != null ? territory.Plan : activeTownPlan;

    public int HallSeed => hallSeed;
    public bool HasHallSeed { get; private set; }

    bool building;
    int selected, ghostSeed;
    GameObject ghost, marker;
    float ghostRotation;

    void BuildHall(int seed)
    {
        if (hall) Destroy(hall);
        hallTaken.Clear();
        hallSeed = seed;
        HasHallSeed = true;
        style = FurnitureStyle.FromSeed(seed);
        var townPlan = TownPlan.Generate(seed);
        activeTownPlan = townPlan;
        ApplyRoadAndGatePlan(townPlan);
        hall = GuildHall.Build(GuildPlan.Starting(), seed, hallTaken, guild?.OpenContracts ?? -1);
        if (guild != null)
        {
            var rows = ContractList.Build(guild);
            BoardNotices.Attach(GuildHall.HallBoard, rows);
            shownNotices = guild.OpenContracts;
            shownNoticeKey = NoticeKey(rows);
            shownNoticeHour = NoticeHourStamp(guild);
        }
        else
        {
            shownNotices = -1;
            shownNoticeKey = null;
            shownNoticeHour = -1;
        }
        shownCaseUnits = null;
        BuildSquare(); // the square outside the door, in the same style
        BuildRoadAndGate(townPlan);
        if (HasTerritory()) territory.BindGuild(seed, guild);
    }

    void Place(int entry, Vector3 position, Quaternion rotation, int seed)
    {
        placed.Add((entry, seed, Make(entry, position, rotation, seed)));
        nextLampScan = 0f; // register any new light on the next frame so day/night scaling applies immediately
    }

    // Mission boards carry one paper notice per contract of the Crown still open; display cases show the goods on sale.
    GameObject Make(int entry, Vector3 position, Quaternion rotation, int seed, int goods = 0, IReadOnlyList<string> caseSigns = null)
    {
        var model = Catalog[entry].model;
        if (model == FurnitureType.DisplayCase && caseSigns == null)
            caseSigns = CaseSigns(placed.Count(p => Catalog[p.entry].model == FurnitureType.DisplayCase));
        var piece = Furniture.Create(model, seed, style,
            notices: model == FurnitureType.MissionBoard ? (guild?.OpenContracts ?? -1) : model == FurnitureType.DisplayCase ? goods : -1,
            width: WidthOf(entry),
            caseSigns: caseSigns);
        piece.name = NameOf(entry);
        if (Furniture.TakesFloor(model)) Furniture.AddCollider(piece);
        if (model == FurnitureType.MissionBoard && guild != null)
            BoardNotices.Attach(piece, ContractList.Build(guild));
        piece.transform.SetPositionAndRotation(position, rotation);
        return piece;
    }

    IReadOnlyList<string> CaseSigns(int caseIndex)
    {
        if (guild == null || caseIndex < 0 || caseIndex >= guild.Cases.Count) return null;
        var stalls = guild.Cases[caseIndex].Stalls;
        var ids = new string[stalls.Count];
        for (int i = 0; i < stalls.Count; i++) ids[i] = stalls[i].Resource;
        return ids;
    }

    string CaseKey(int caseIndex)
    {
        if (guild == null || caseIndex < 0 || caseIndex >= guild.Cases.Count) return "0:";
        var stalls = guild.Cases[caseIndex].Stalls;
        return $"{stalls.Sum(s => s.Units)}:{stalls.Count}:{string.Join(",", stalls.Select(s => s.Resource ?? ""))}";
    }

    int shownNotices = -1;
    int shownNoticeHour = -1;
    string shownNoticeKey;
    int[] shownCaseUnits;
    string[] shownCaseKeys;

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

    // Rebuilt only when what they show changes: the open contracts (count or hourly key), or any display case's
    // total units, stall resources, stall count, or the number of placed cases.
    void RefreshBoards()
    {
        if (guild == null) return;
        int open = guild.OpenContracts;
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
                GuildHall.RefreshHallBoard(hall, style, open);
                BoardNotices.Attach(GuildHall.HallBoard, rows);
                Rebuild(FurnitureType.MissionBoard, () => 0);
            }
        }
        int placedCases = placed.Count(p => Catalog[p.entry].model == FurnitureType.DisplayCase);
        bool changed = shownCaseUnits == null || shownCaseUnits.Length != placedCases || shownCaseKeys == null || shownCaseKeys.Length != placedCases;
        if (!changed)
            for (int n = 0; n < placedCases; n++)
                if (shownCaseKeys[n] != CaseKey(n)) { changed = true; break; }
        if (!changed) return;
        shownCaseUnits = new int[placedCases];
        shownCaseKeys = new string[placedCases];
        for (int n = 0; n < placedCases; n++)
        {
            shownCaseUnits[n] = n < guild.Cases.Count ? guild.Cases[n].Stalls.Sum(s => s.Units) : 0;
            shownCaseKeys[n] = CaseKey(n);
        }
        int goodsIdx = 0, signsIdx = 0;
        Rebuild(FurnitureType.DisplayCase,
            () => Mathf.Min(goodsIdx < shownCaseUnits.Length ? shownCaseUnits[goodsIdx++] : 0, Furniture.CaseSlots),
            () => CaseSigns(signsIdx++));
    }

    void Rebuild(FurnitureType model, System.Func<int> goods, System.Func<IReadOnlyList<string>> caseSigns = null)
    {
        for (int i = 0; i < placed.Count; i++)
        {
            var (entry, seed, piece) = placed[i];
            if (Catalog[entry].model != model) continue;
            placed[i] = (entry, seed, Make(entry, piece.transform.position, piece.transform.rotation, seed, goods(), caseSigns?.Invoke()));
            Destroy(piece);
        }
    }

    void SetBuildMode(bool active)
    {
        bool changed = building != active;
        building = active;
        if (ghost) Destroy(ghost);
        if (marker) Destroy(marker);
        if (active) Select(selected);
        if (changed) NotifyTutorialBuildModeChanged(active);
    }

    void Select(int entry)
    {
        selected = entry;
        if (ghost) Destroy(ghost);
        ghost = Furniture.Create(Catalog[entry].model, ghostSeed, style, width: WidthOf(entry));
        ghost.name = "Vista previa"; // no collider: the Boss walks through the preview
        if (marker) return;
        // The footprint under the preview: green where it fits, red where it does not.
        marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = "Huella";
        DestroyImmediate(marker.GetComponent<Collider>());
    }

    // Footprints placement must not overlap: the hall's furniture, every placed piece that takes floor, and the Boss himself.
    bool Fits(int entry, Rect footprint)
    {
        var model = Catalog[entry].model;
        if (Furniture.IsOutdoor(model))
        {
            var op = player.transform.position;
            var outdoorTaken = new List<Rect> { Rect.MinMaxRect(op.x - 0.45f, op.z - 0.45f, op.x + 0.45f, op.z + 0.45f) };
            foreach (var q in placed)
                if (Furniture.TakesFloor(Catalog[q.entry].model)) outdoorTaken.Add(Furniture.Footprint(q.piece));
            return GuildHall.FitsOutdoor(footprint, ActiveTownPlan(), outdoorTaken);
        }
        if (!Furniture.TakesFloor(model)) return GuildHall.Inside(footprint); // rugs and chandeliers go under or over
        var p = player.transform.position;
        var taken = new List<Rect>(hallTaken) { Rect.MinMaxRect(p.x - 0.45f, p.z - 0.45f, p.x + 0.45f, p.z + 0.45f) };
        bool movingShopCounter = Catalog[entry].building == Building.ShopCounter;
        foreach (var q in placed)
        {
            if (movingShopCounter && Catalog[q.entry].building == Building.ShopCounter) continue;
            if (Furniture.TakesFloor(Catalog[q.entry].model)) taken.Add(Furniture.Footprint(q.piece));
        }
        return GuildHall.Fits(footprint, taken);
    }

    void Build(Keyboard keyboard, Mouse mouse)
    {
        Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        for (int i = 0; i < keys.Length; i++)
            if (keyboard[keys[i]].wasPressedThisFrame) Select(i);
        float wheel = mouse.scroll.ReadValue().y;
        if (wheel != 0) Select((selected + (wheel < 0 ? 1 : Catalog.Length - 1)) % Catalog.Length);
        if (keyboard.fKey.wasPressedThisFrame)
        {
            if (LookedAtHome() is Home aimedHome)
            {
                aimedHome.Seed = NextHomeSeed(aimedHome.Seed);
                Log(aimedHome.Owner != null
                    ? $"El Jefe cambió el estilo de la casa de {aimedHome.Owner.Name}"
                    : $"El Jefe cambió el estilo de la casa en la parcela {aimedHome.Plot + 1}", LogTab.Town, aimedHome.Owner);
                RefreshTown();
                Save();
            }
            else
            {
                ghostSeed = rng.Next();
                Select(selected);
            }
        }
        if (keyboard.rKey.wasPressedThisFrame) ghostRotation += 90;

        // Floor point the camera looks at, snapped to a half-meter grid.
        var ray = new Ray(cam.position, cam.forward);
        bool valid = new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance) && distance < BuildReach;
        ghost.SetActive(valid);
        marker.SetActive(valid);
        if (!valid) return;

        Vector3 point = ray.GetPoint(distance);
        ghost.transform.SetPositionAndRotation(new Vector3(Mathf.Round(point.x * 2) / 2, 0, Mathf.Round(point.z * 2) / 2), Quaternion.Euler(0, ghostRotation, 0));
        var footprint = Furniture.Footprint(ghost);
        bool fits = Fits(selected, footprint);
        marker.transform.position = new Vector3(footprint.center.x, MarkerY, footprint.center.y);
        marker.transform.localScale = new Vector3(footprint.width, 0.01f, footprint.height);
        marker.GetComponent<Renderer>().sharedMaterial = Furniture.Glow(fits ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.2f, 0.15f), 0.8f).Material;

        if (!mouse.leftButton.wasPressedThisFrame) return;
        var entry = Catalog[selected];
        if (!fits)
        {
            Log(Furniture.IsOutdoor(entry.model)
                ? $"No se puede colocar ahí: {NameOf(selected)} va en la plaza o al costado del camino, sin tapar pasos ni parcelas"
                : $"No cabe ahí: {NameOf(selected)} pisaría otra pieza, la pared o un paso que debe quedar libre");
            return;
        }
        if (entry.building == Building.ShopCounter)
        {
            int existing = placed.FindIndex(q => Catalog[q.entry].building == Building.ShopCounter && q.piece);
            if (existing >= 0)
                placed[existing].piece.transform.SetPositionAndRotation(ghost.transform.position, ghost.transform.rotation);
            else
                Place(selected, ghost.transform.position, ghost.transform.rotation, ghostSeed);
            Log($"Movido: {NameOf(selected)}");
            Save();
            return;
        }
        bool paid = entry.building is Building b ? guild.Build(b) : guild.Spend(CostOf(selected));
        if (!paid) { Log($"Falta dinero para {NameOf(selected)} ({Currency.Format(CostOf(selected))})"); return; }

        Place(selected, ghost.transform.position, ghost.transform.rotation, ghostSeed);
        Log($"Construido: {NameOf(selected)}");
        ghostSeed = rng.Next(); // the next one is another variant
        Select(selected);
        if (entry.building != null) SummonUpToCapacity();
        Save();
    }

    void DrawCatalog()
    {
        float s = UiTheme.Scale;
        float panelW = Mathf.Min(460f * s, Screen.width * 0.42f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        float maxH = Mathf.Max(160f, Screen.height - Mathf.Round(78f * s) - Mathf.Round(150f * s));
        int visible = Mathf.Clamp(Mathf.FloorToInt((maxH - 100f * s) / (34f * s)), MinCatalogWindow, Catalog.Length);
        int start = visible < Catalog.Length ? Mathf.Clamp(selected - visible / 2, 0, Catalog.Length - visible) : 0;
        int end = Mathf.Min(Catalog.Length, start + visible);

        GUILayout.Label("[ Construcción ]", UiTheme.WindowTitle, GUILayout.Width(textW));
        if (start > 0)
            GUILayout.Label($"▲ {start} más arriba (rueda)", UiTheme.WindowSmall, GUILayout.Width(textW));
        Color prevColor = GUI.contentColor;
        for (int i = start; i < end; i++)
        {
            bool isSelected = i == selected;
            string mark = isSelected ? ">" : "  ";
            GUI.contentColor = isSelected ? UiTheme.AccentColor : prevColor;
            GUILayout.Label(Catalog[i].building is Building b
                ? (b == Building.ShopCounter
                    ? $"{mark}     {DisplayText.Of(b)} (mover gratis): {Catalog[i].effect}"
                    : $"{mark} {(i < 4 ? $"{i + 1}." : "  ")} {DisplayText.Of(b)} ({Currency.Format(CostOf(i))}, tienes {guild.BuiltCount(b)}): {Catalog[i].effect}")
                : $"{mark}     {NameOf(i)} ({Currency.Format(CostOf(i))}): decoración", UiTheme.WindowText, GUILayout.Width(textW));
        }
        GUI.contentColor = prevColor;
        if (end < Catalog.Length)
            GUILayout.Label($"▼ {Catalog.Length - end} más abajo (rueda)", UiTheme.WindowSmall, GUILayout.Width(textW));
        GUILayout.Label("B o Esc: salir", UiTheme.WindowSmall, GUILayout.Width(textW));
    }
}

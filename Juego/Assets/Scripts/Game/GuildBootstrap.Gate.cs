using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static ProceduralMesh;

// The main dirt road from the guild path to the town's edge and the giant medieval gate at its end:
// swinging timber-and-iron doors (E within GateInteractRange), doorway crossing detection to launch a prepared outing,
// and return placement just inside the gate facing the guild.
public partial class GuildBootstrap
{
    public static float MainRoadWidth { get; private set; } = 15f;
    public static float MainRoadLength { get; private set; } = (float)TownTuning.WallBaseRadius - (-MainRoadStartZ);
    public const float MainRoadStartZ = -18.2f; // south edge of the cobbled guild square in Furniture.Town.cs
    public const float GateWidth = 7f;
    public const float GateHeight = 6.5f;
    public const float GateInteractRange = 4f;
    public const float GateSwingSeconds = 2.5f;

    const float RoadTransitionLength = 3.5f;
    const float RoadStartOverlap = 0.3f;
    internal const float MainRoadContinuePastGate = 14f;
    const float TowerSize = 4f, TowerHeight = 11f;
    const float WallStubLength = 6f, WallStubHeight = 6.2f, WallStubThickness = 1.6f;
    const float ArchSpringY = 2.2f, ArchDepth = 2.4f, ArchWallTopY = 8.4f;
    const float GateOpenAngle = 92f;
    const float GateReturnOffsetZ = 3.5f; // at night, or when the sun's shadow falls outward
    const float GateReturnShadowMargin = 1.5f; // past the tip of the gate's shadow
    const float GateReturnMaxOffsetZ = 40f; // a sun barely over the horizon casts a shadow longer than this
    const float GateShadowMinSunElevation = 2f; // degrees: lower, the sun gives no shadow worth avoiding
    const float GateStepInsideZ = 1.5f;
    const float FloatingNoteSeconds = 4f;
    const float MaxStepCrossDistanceSq = 9f; // ignore teleport jumps > 3 m when detecting doorway walking
    const float RoadSignpostEdgeOffset = 0.45f;
    const float RoadSignpostNoGateDistance = 25f;

    public const string DungeonDestinationId = "dungeon";
    public const string OtherTownDestinationId = "other_town";
    public const string NearbyForestDestinationId = "nearby_forest";

    public readonly struct DestinationEntry
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Description;
        public readonly bool Available;

        public DestinationEntry(string id, string title, string description, bool available)
        {
            Id = id;
            Title = title;
            Description = description;
            Available = available;
        }
    }

    float gateDistance = (float)TownTuning.WallBaseRadius;
    public static readonly Vector3 MainRoadStart = new Vector3(0f, 0f, MainRoadStartZ);
    public Vector3 GateDoorwayCentre => new Vector3(0f, 0f, -gateDistance);
    public bool HasGate => HasTerritory() && gateRoot;
    public bool GateOpen { get; private set; } = true;
    public bool MapOpen { get; private set; }
    public IReadOnlyList<DestinationEntry> DestinationsForTest => BuildDestinations();
    public string FloatingNote => Time.unscaledTime < gateNoteUntil ? floatingNote : null;

    GameObject mainRoad, gateRoot, roadSignpost;
    Transform leftDoorPivot, rightDoorPivot;
    BoxCollider doorwayBlocker;
    AudioSource gateAudio;
    static AudioClip gateCreakClip;

    bool gateTargetOpen = true;
    float gateOpenFraction = 1f;
    Vector3 prevPlayerPos;
    string floatingNote;
    float gateNoteUntil;

    public void ToggleGateForTest()
    {
        gateTargetOpen = !gateTargetOpen;
        gateOpenFraction = gateTargetOpen ? 1f : 0f;
        GateOpen = gateTargetOpen;
        ApplyGateDoorState();
        PlayGateCreak();
    }

    public void CrossGateForTest()
    {
        if (!GateOpen) return;
        HandleGateCrossing();
    }

    public void ChooseDestinationForTest(string id) => ChooseDestination(id);

    public void CloseMapForTest() => CloseMap();

    internal void ApplyRoadAndGatePlan(TownPlan plan)
    {
        if (plan == null) return;
        MainRoadWidth = (float)plan.MainAvenue.Width;
        gateDistance = (float)plan.WallRadius(TownTuning.MainAvenueAngle);
        MainRoadLength = MainRoadStartZ - (-gateDistance);
    }

    void BuildRoadAndGate(TownPlan plan = null)
    {
        if (plan != null) ApplyRoadAndGatePlan(plan);
        if (mainRoad) Destroy(mainRoad);
        if (gateRoot) Destroy(gateRoot);
        if (roadSignpost) Destroy(roadSignpost);
        mainRoad = BuildMainRoad(style, plan);
        gateRoot = BuildGate(style);
        roadSignpost = BuildRoadSignpost(style);
        gateTargetOpen = true;
        gateOpenFraction = 1f;
        GateOpen = true;
        ApplyGateDoorState();
    }

    GameObject BuildRoadSignpost(FurnitureStyle s)
    {
        var go = Furniture.RoadSignpost(s);
        float x = MainRoadWidth * 0.5f + RoadSignpostEdgeOffset;
        float z = HasGate
            ? (GuildHall.EntranceOutside.z + GateDoorwayCentre.z) * 0.5f
            : GuildHall.EntranceOutside.z - RoadSignpostNoGateDistance;
        go.transform.position = new Vector3(x, 0f, z);
        return go;
    }

    void ResetGateState()
    {
        floatingNote = null;
        gateNoteUntil = 0f;
        MapOpen = false;
        gateTargetOpen = true;
        gateOpenFraction = 1f;
        GateOpen = true;
        ApplyGateDoorState();
    }

    bool NearGate()
    {
        if (!player) return false;
        Vector3 p = player.transform.position;
        Vector3 c = GateDoorwayCentre;
        float dx = Mathf.Max(0f, Mathf.Abs(p.x - c.x) - GateWidth * 0.5f);
        float dz = p.z - c.z;
        // Facing the doorway too: back from an outing the Boss stands 3.5 m inside with the gate behind him, and E there
        // dismissed the summary and swung the unseen gate at once (pasada 3 #12).
        return dx * dx + dz * dz <= GateInteractRange * GateInteractRange
            && Facing(new Vector3(Mathf.Clamp(p.x, c.x - GateWidth * 0.5f, c.x + GateWidth * 0.5f), 0f, c.z));
    }

    const float GateWalkerReach = 2.6f, GateWalkerDelay = 0.6f;
    float gateBusyUntil;
    bool GateSwingsOpen => gateTargetOpen || Time.time < gateBusyUntil;

    // Runs with a menu open too, or the leaves stop halfway. A shut gate opens for an adventurer who goes through and shuts behind.
    void TickGate()
    {
        if (!gateTargetOpen && SomeoneWalksThroughGate())
        {
            bool wasShut = !GateSwingsOpen;
            gateBusyUntil = Time.time + GateWalkerDelay;
            if (wasShut) PlayGateCreak();
        }
        float target = GateSwingsOpen ? 1f : 0f;
        if (!Mathf.Approximately(gateOpenFraction, target))
        {
            gateOpenFraction = Mathf.MoveTowards(gateOpenFraction, target, Time.deltaTime / GateSwingSeconds);
            ApplyGateDoorState();
        }
        GateOpen = gateTargetOpen && gateOpenFraction >= 0.85f;
    }

    bool SomeoneWalksThroughGate()
    {
        foreach (var m in CrowdMember.All)
        {
            if (!m || (player && m.gameObject == player.gameObject) || (m.Presence != null && !m.Presence())) continue;
            var to = m.transform.position - GateDoorwayCentre;
            if (Mathf.Abs(to.x) > GateWidth * 0.5f || Mathf.Abs(to.z) > GateWalkerReach) continue;
            if (m.GetComponent<AdventurerNpc>() is AdventurerNpc npc && npc && npc.Current == AdventurerNpc.State.Escorting) continue; // follows the player, who has hands
            return true;
        }
        return false;
    }

    void UpdateGate(Keyboard keyboard)
    {
        if (!player) return;

        if (keyboard != null && keyboard.eKey.wasPressedThisFrame && NearGate())
        {
            gateTargetOpen = !gateTargetOpen;
            PlayGateCreak();
        }

        Vector3 curr = player.transform.position;
        float gateZ = GateDoorwayCentre.z;
        // Shut doors stop a body by rule as well as by collider: the collider alone let the Boss through.
        bool shut = !GateSwingsOpen && gateOpenFraction < 0.35f;
        if (shut && (prevPlayerPos.z > gateZ) != (curr.z > gateZ) && Mathf.Abs(curr.x - GateDoorwayCentre.x) <= GateWidth * 0.5f
            && (curr - prevPlayerPos).sqrMagnitude <= MaxStepCrossDistanceSq)
        {
            player.enabled = false; // a CharacterController ignores a transform move while enabled
            player.transform.position = new Vector3(curr.x, curr.y, gateZ + (prevPlayerPos.z > gateZ ? 0.6f : -0.6f));
            player.enabled = true;
            curr = player.transform.position;
        }
        if (GateOpen && prevPlayerPos.z > gateZ && curr.z <= gateZ
            && (curr - prevPlayerPos).sqrMagnitude <= MaxStepCrossDistanceSq)
        {
            float t = (gateZ - prevPlayerPos.z) / (curr.z - prevPlayerPos.z);
            float crossX = Mathf.Lerp(prevPlayerPos.x, curr.x, t);
            if (Mathf.Abs(crossX) <= GateWidth * 0.5f)
                HandleGateCrossing();
        }
    }

    void HandleGateCrossing()
    {
        if (PreparedOuting == null && outingPicked.Count > 0 && outingMission != null && HasValidOutingPartyCount(outingMission, outingPicked.Count))
            ConfirmOuting();
        if (!MapOpen) OpenDestinationMap();
    }

    List<DestinationEntry> BuildDestinations()
    {
        // Keep destinations as a small list of entries (id, title, description, available) so real destinations plug in later.
        bool hasOuting = PreparedOuting != null && PreparedOuting.Mission != null && PreparedOuting.Party != null && HasValidOutingPartyCount(PreparedOuting.Mission, PreparedOuting.Party.Length);
        string dungeonTitle = hasOuting ? PreparedOuting.Mission.Name : Loc.T("Mazmorra o encargo", "Dungeon or errand");
        string dungeonDesc = hasOuting
            ? (Loc.IsEnglish
                ? $"Rank {PreparedOuting.Mission.Rank} · {FormatPartyNames(PreparedOuting.Party)}"
                : $"Rango {PreparedOuting.Mission.Rank} · {FormatPartyNames(PreparedOuting.Party)}")
            : AdventurerMode
                ? Loc.T("Toma una mazmorra o encargo del tablón de contratos y arma tu grupo", "Take a dungeon or errand from the contract board and gather your party")
                : Loc.T("Tu grupo no eligió misión (tecla O) · también puedes tomarla en el tablón de contratos", "No mission selected (press O) · you can also pick one from the hall's contract board");
        return new List<DestinationEntry>
        {
            new DestinationEntry(DungeonDestinationId, dungeonTitle, dungeonDesc, hasOuting),
            new DestinationEntry(OtherTownDestinationId, Loc.T("Otro pueblo (visitar otro gremio)", "Another town (visit rival guild)"), Loc.T("Próximamente", "Coming soon"), false),
            new DestinationEntry(NearbyForestDestinationId, Loc.T("Bosque cercano (salida libre sin contrato)", "Nearby forest (free roam without contract)"), Loc.T("Próximamente", "Coming soon"), false),
        };
    }

    void OpenDestinationMap()
    {
        MapOpen = true;
        showOuting = showReports = showWall = showTown = showLog = false;
        if (building) SetBuildMode(false);
        Cursor.lockState = CursorLockMode.None;
    }

    void CloseMap()
    {
        if (!MapOpen) return;
        MapOpen = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
        if (player)
        {
            Vector3 p = player.transform.position;
            float clampedX = Mathf.Clamp(p.x, -GateWidth * 0.4f, GateWidth * 0.4f);
            player.enabled = false; // CharacterController ignores direct transform moves while enabled
            player.transform.position = new Vector3(clampedX, p.y, GateDoorwayCentre.z + GateStepInsideZ);
            player.enabled = true;
            prevPlayerPos = player.transform.position;
        }
    }

    // How far inside the gate a returning party appears: past the tip of the towers' shadow, which the fixed-yaw sun
    // throws into town all day, so the player does not arrive facing a dark band on the road.
    float GateReturnOffset()
    {
        if (!sun) ScanSunAndLamps(force: false);
        float elevation = SunElevationNow();
        float inward = sun ? Mathf.Cos(sunYaw * Mathf.Deg2Rad) : 0f; // share of the shadow pointing toward +z (the guild)
        if (elevation < GateShadowMinSunElevation || inward <= 0f) return GateReturnOffsetZ;
        float reach = TowerSize * 0.5f + TowerHeight / Mathf.Tan(elevation * Mathf.Deg2Rad) * inward + GateReturnShadowMargin;
        return Mathf.Clamp(reach, GateReturnOffsetZ, GateReturnMaxOffsetZ);
    }

    void PlaceAtGateReturn()
    {
        player.enabled = false; // CharacterController ignores direct transform moves while enabled
        player.transform.SetPositionAndRotation(new Vector3(0f, 1.1f, GateDoorwayCentre.z + GateReturnOffset()), Quaternion.identity);
        player.enabled = true;
    }

    void ChooseDestination(string id)
    {
        if (!MapOpen) return;
        var destinations = BuildDestinations();
        for (int i = 0; i < destinations.Count; i++)
        {
            var entry = destinations[i];
            if (entry.Id != id || !entry.Available) continue;
            if (entry.Id == DungeonDestinationId)
            {
                var prepared = PreparedOuting;
                MapOpen = false;
                Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
                StartPreparedOuting();
                if (Outing.Current != prepared) { MapOpen = true; CloseMap(); } // refused (its note is shown): back inside the gate, as Esc does
            }
            return;
        }
    }

    bool MapPanelOpen(Keyboard keyboard)
    {
        if (!MapOpen) return false;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseMap();
            return true;
        }
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            ChooseDestination(DungeonDestinationId);
            return true;
        }
        return true;
    }

    static Texture2D mapBackdropTex, mapParchmentTex, mapBorderTex, mapCardTex, mapDisabledCardTex, mapTownTex, mapRoadTex, mapActiveTex, mapActiveHoverTex;
    GUIStyle mapTitleStyle, mapLargeTitleStyle, mapLargeDescStyle, mapCardTitleStyle, mapMutedStyle, mapTownStyle, mapMarkerStyle, mapActiveMarkerStyle;

    static Texture2D SolidTex(ref Texture2D slot, Color color)
    {
        if (slot) return slot;
        slot = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        slot.SetPixel(0, 0, color);
        slot.Apply();
        return slot;
    }

    int mapStylesVersion = -1;
    Vector2 mapListScroll;

    void EnsureMapStyles()
    {
        if (mapTitleStyle != null && mapStylesVersion == UiTheme.Version) return;
        mapStylesVersion = UiTheme.Version;
        float s = UiTheme.Scale;
        Color ink = new Color(0.18f, 0.12f, 0.08f);
        Color mutedInk = new Color(0.42f, 0.36f, 0.28f);
        mapTitleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(26f * s), fontStyle = FontStyle.Bold };
        mapTitleStyle.normal.textColor = ink;
        mapLargeTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20f * s), fontStyle = FontStyle.Bold, wordWrap = true };
        mapLargeTitleStyle.normal.textColor = ink;
        mapLargeDescStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15f * s), wordWrap = true };
        mapLargeDescStyle.normal.textColor = ink;
        mapCardTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14f * s), fontStyle = FontStyle.Bold, wordWrap = true };
        mapCardTitleStyle.normal.textColor = mutedInk;
        mapMutedStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13f * s), fontStyle = FontStyle.Italic, wordWrap = true };
        mapMutedStyle.normal.textColor = mutedInk;
        mapTownStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(13f * s), fontStyle = FontStyle.Bold };
        mapTownStyle.normal.background = SolidTex(ref mapTownTex, new Color(0.76f, 0.63f, 0.41f, 1f));
        mapTownStyle.normal.textColor = ink;
        mapMarkerStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(12f * s), wordWrap = true };
        mapMarkerStyle.normal.textColor = ink;
        mapActiveMarkerStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(13f * s), fontStyle = FontStyle.Bold, wordWrap = true };
        mapActiveMarkerStyle.normal.background = SolidTex(ref mapActiveTex, new Color(0.96f, 0.78f, 0.30f, 1f));
        mapActiveMarkerStyle.hover.background = mapActiveMarkerStyle.active.background = SolidTex(ref mapActiveHoverTex, new Color(1f, 0.88f, 0.48f, 1f));
        mapActiveMarkerStyle.normal.textColor = mapActiveMarkerStyle.hover.textColor = mapActiveMarkerStyle.active.textColor = ink;
    }

    static Vector2 ClipRayFromRectCenter(Rect rect, Vector2 target)
    {
        Vector2 center = rect.center;
        Vector2 dir = target - center;
        if (dir.sqrMagnitude < 1e-4f) return center;
        float halfW = rect.width * 0.5f;
        float halfH = rect.height * 0.5f;
        float tx = Mathf.Abs(dir.x) > 1e-5f ? halfW / Mathf.Abs(dir.x) : float.PositiveInfinity;
        float ty = Mathf.Abs(dir.y) > 1e-5f ? halfH / Mathf.Abs(dir.y) : float.PositiveInfinity;
        float t = Mathf.Min(1f, Mathf.Min(tx, ty));
        return center + dir * t;
    }

    static void DrawMapLine(Rect boxA, Rect boxB, Texture2D tex, float thickness)
    {
        Vector2 a = ClipRayFromRectCenter(boxA, boxB.center);
        Vector2 b = ClipRayFromRectCenter(boxB, boxA.center);
        Vector2 diff = b - a;
        float len = diff.magnitude;
        if (len < 1f) return;
        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
        Matrix4x4 prev = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, a);
        GUI.DrawTexture(new Rect(a.x, a.y - thickness * 0.5f, len, thickness), tex);
        GUI.matrix = prev;
    }

    void DrawDestinationMap()
    {
        if (!MapOpen) return;
        EnsureMapStyles();

        var backdrop = SolidTex(ref mapBackdropTex, new Color(0.05f, 0.04f, 0.03f, 0.75f));
        var border = SolidTex(ref mapBorderTex, new Color(0.42f, 0.30f, 0.17f, 1f));
        var parchment = SolidTex(ref mapParchmentTex, new Color(0.91f, 0.84f, 0.68f, 1f));
        var card = SolidTex(ref mapCardTex, new Color(0.84f, 0.75f, 0.57f, 1f));
        var cardDisabled = SolidTex(ref mapDisabledCardTex, new Color(0.78f, 0.73f, 0.63f, 0.85f));
        var road = SolidTex(ref mapRoadTex, new Color(0.50f, 0.37f, 0.22f, 0.7f));

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), backdrop);

        float margin = 28f;
        Rect outer = new Rect(margin, margin, Screen.width - margin * 2f, Screen.height - margin * 2f);
        GUI.DrawTexture(outer, border);
        Rect inner = new Rect(outer.x + 4f, outer.y + 4f, outer.width - 8f, outer.height - 8f);
        GUI.DrawTexture(inner, parchment);

        var destinations = BuildDestinations();
        var dungeon = destinations[0];
        var otherTown = destinations[1];
        var nearbyForest = destinations[2];

        float s = UiTheme.Scale;
        GUILayout.BeginArea(new Rect(inner.x + 24f, inner.y + 18f, inner.width - 48f, inner.height - 36f));
        GUILayout.Label(Loc.T("Destinos", "Destinations"), mapTitleStyle, GUILayout.Height(Mathf.Round(36f * s)));
        GUILayout.Space(8f);

        // Drawn map area with the town at the centre and the three destinations around it.
        float canvasH = Mathf.Clamp(inner.height * 0.34f, 140f, 240f);
        Rect canvas = GUILayoutUtility.GetRect(inner.width - 48f, canvasH, GUILayout.ExpandWidth(true), GUILayout.Height(canvasH));
        GUI.DrawTexture(canvas, border);
        GUI.DrawTexture(new Rect(canvas.x + 2f, canvas.y + 2f, canvas.width - 4f, canvas.height - 4f), parchment);

        Vector2 centre = new Vector2(canvas.x + canvas.width * 0.5f, canvas.y + canvas.height * 0.54f);
        Vector2 dungeonPos = new Vector2(canvas.x + canvas.width * 0.22f, canvas.y + canvas.height * 0.36f);
        Vector2 townPos = new Vector2(canvas.x + canvas.width * 0.80f, canvas.y + canvas.height * 0.30f);
        Vector2 forestPos = new Vector2(canvas.x + canvas.width * 0.77f, canvas.y + canvas.height * 0.76f);

        float townW = Mathf.Min(Mathf.Round(150f * s), canvas.width * 0.28f), townH = Mathf.Min(Mathf.Round(40f * s), canvas.height * 0.32f);
        float dngW = Mathf.Min(Mathf.Round(230f * s), canvas.width * 0.38f), dngH = Mathf.Min(Mathf.Round(60f * s), canvas.height * 0.45f);
        float mrkW = Mathf.Min(Mathf.Round(190f * s), canvas.width * 0.32f), mrkH = Mathf.Min(Mathf.Round(48f * s), canvas.height * 0.38f);
        Rect guildTownRect = new Rect(centre.x - townW * 0.5f, centre.y - townH * 0.5f, townW, townH);
        Rect dungeonMarker = new Rect(Mathf.Max(canvas.x + 6f, dungeonPos.x - dngW * 0.5f), Mathf.Max(canvas.y + 6f, dungeonPos.y - dngH * 0.5f), dngW, dngH);
        Rect townMarker = new Rect(Mathf.Min(canvas.xMax - mrkW - 6f, townPos.x - mrkW * 0.5f), Mathf.Max(canvas.y + 6f, townPos.y - mrkH * 0.5f), mrkW, mrkH);
        Rect forestMarker = new Rect(Mathf.Min(canvas.xMax - mrkW - 6f, forestPos.x - mrkW * 0.5f), Mathf.Min(canvas.yMax - mrkH - 6f, forestPos.y - mrkH * 0.5f), mrkW, mrkH);

        DrawMapLine(guildTownRect, dungeonMarker, road, 4f);
        DrawMapLine(guildTownRect, townMarker, road, 2f);
        DrawMapLine(guildTownRect, forestMarker, road, 2f);

        GUI.Box(guildTownRect, Loc.T("Pueblo del Gremio", "Guild Town"), mapTownStyle);

        Color prevBg = GUI.backgroundColor;
        Color prevContent = GUI.contentColor;

        // The prepared dungeon is a bright button you can click to leave; tinting the dark box skin made it look as grey as the locked places.
        if (dungeon.Available)
        {
            string departMarker = Loc.IsEnglish
                ? $"{dungeon.Title}\n(Rank {PreparedOuting.Mission.Rank}) · click to depart"
                : $"{dungeon.Title}\n(Rango {PreparedOuting.Mission.Rank}) · clic para partir";
            if (GUI.Button(dungeonMarker, departMarker, mapActiveMarkerStyle))
                ChooseDestination(dungeon.Id);
        }
        else
        {
            GUI.backgroundColor = new Color(0.75f, 0.70f, 0.62f);
            GUI.Box(dungeonMarker, Loc.T("Mazmorra o encargo\n(sin misión elegida)", "Dungeon or errand\n(no mission picked)"), mapMarkerStyle);
        }

        GUI.backgroundColor = new Color(0.72f, 0.69f, 0.63f);
        GUI.contentColor = new Color(0.35f, 0.32f, 0.28f);
        GUI.Box(townMarker, Loc.T("Otro pueblo\nPróximamente", "Another town\nComing soon"), mapMarkerStyle);
        GUI.Box(forestMarker, Loc.T("Bosque cercano\nPróximamente", "Nearby forest\nComing soon"), mapMarkerStyle);
        GUI.backgroundColor = prevBg;
        GUI.contentColor = prevContent;

        GUILayout.Space(Mathf.Round(10f * s));
        mapListScroll = GUILayout.BeginScrollView(mapListScroll, GUILayout.ExpandHeight(true));

        // First and LARGE: the prepared outing's dungeon (or notice that no mission was chosen).
        float dngCardH = Mathf.Round(128f * s);
        float dngBtnH = Mathf.Round(36f * s);
        float dngBtnW = Mathf.Round(200f * s);
        Rect dungeonCardRect = GUILayoutUtility.GetRect(inner.width - 72f, dngCardH, GUILayout.ExpandWidth(true), GUILayout.Height(dngCardH));
        GUI.DrawTexture(dungeonCardRect, border);
        GUI.DrawTexture(new Rect(dungeonCardRect.x + 2f, dungeonCardRect.y + 2f, dungeonCardRect.width - 4f, dungeonCardRect.height - 4f),
            dungeon.Available ? card : cardDisabled);
        // Plain GUI calls on the card's rect: a GUILayout area inside a GetRect rect lost its contents (no Partir button).
        float cx = dungeonCardRect.x + 16f, cw = dungeonCardRect.width - 32f;
        GUI.Label(new Rect(cx, dungeonCardRect.y + Mathf.Round(8f * s), cw, Mathf.Round(28f * s)), dungeon.Title, mapLargeTitleStyle);
        GUI.Label(new Rect(cx, dungeonCardRect.y + Mathf.Round(38f * s), cw, Mathf.Round(38f * s)), dungeon.Description, mapLargeDescStyle);
        bool prevEnabled = GUI.enabled;
        GUI.enabled = dungeon.Available;
        if (UiTheme.FitButton(new Rect(cx, dungeonCardRect.yMax - dngBtnH - Mathf.Round(10f * s), dngBtnW, dngBtnH), Loc.T("Partir (Enter)", "Depart (Enter)"), UiTheme.NoteButton))
            ChooseDestination(dungeon.Id);
        GUI.enabled = prevEnabled;

        GUILayout.Space(Mathf.Round(8f * s));

        // Secondary greyed-out destinations.
        float secRowH = Mathf.Round(56f * s);
        foreach (var entry in new[] { otherTown, nearbyForest })
        {
            Rect rowRect = GUILayoutUtility.GetRect(inner.width - 72f, secRowH, GUILayout.ExpandWidth(true), GUILayout.Height(secRowH));
            GUI.DrawTexture(rowRect, border);
            GUI.DrawTexture(new Rect(rowRect.x + 1f, rowRect.y + 1f, rowRect.width - 2f, rowRect.height - 2f), cardDisabled);
            GUI.enabled = false;
            GUI.Label(new Rect(rowRect.x + 14f, rowRect.y + 8f, rowRect.width * 0.62f, rowRect.height - 16f), entry.Title, mapCardTitleStyle);
            GUI.Label(new Rect(rowRect.x + rowRect.width * 0.66f, rowRect.y + 8f, rowRect.width * 0.32f, rowRect.height - 16f), entry.Description, mapMutedStyle);
            GUI.enabled = prevEnabled;
            GUILayout.Space(6f);
        }
        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.Label(dungeon.Available
            ? Loc.T("Por ahora esta es la única salida abierta; los demás destinos se irán abriendo.", "For now this is the only open route; more destinations will unlock later.")
            : AdventurerMode
                ? Loc.T("No tienes salida preparada: vuelve al salón, toma una mazmorra o encargo en el tablón de contratos y aprueba tu grupo.", "No outing prepared: head back to the hall, take a dungeon or errand at the contract board, and get your party cleared.")
                : Loc.T("No tienes salida preparada: elige una mazmorra o encargo con la tecla O o en el tablón de contratos del salón.", "No outing prepared: choose a dungeon or errand with key O or at the hall's contract board."),
            mapMutedStyle);
        GUILayout.EndScrollView();

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton(Loc.T("Volver (Esc)", "Back (Esc)"), UiTheme.NoteButton, Mathf.Round(180f * s), Mathf.Round(36f * s)))
            CloseMap();
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void ShowFloatingNote(string text)
    {
        text = SpanishText.Polish(text);
        floatingNote = text;
        gateNoteUntil = Time.unscaledTime + FloatingNoteSeconds;
        Log(text);
    }

    void ApplyGateDoorState()
    {
        float angle = Mathf.SmoothStep(0f, GateOpenAngle, gateOpenFraction);
        if (leftDoorPivot) leftDoorPivot.localRotation = Quaternion.Euler(0f, angle, 0f);
        if (rightDoorPivot) rightDoorPivot.localRotation = Quaternion.Euler(0f, -angle, 0f);
        if (doorwayBlocker) doorwayBlocker.enabled = !GateSwingsOpen && gateOpenFraction < 0.35f;
    }

    void PlayGateCreak()
    {
        if (!gateAudio) return;
        if (GameAudio.PlayAt(GateSwingsOpen ? Snd.DoorOpen : Snd.DoorClose, gateAudio.transform.position)) return;
        gateCreakClip ??= SynthesizeGateCreak();
        gateAudio.PlayOneShot(gateCreakClip, 0.85f * GameAudio.SfxVolume);
    }

    static AudioClip SynthesizeGateCreak()
    {
        const int Rate = 44100;
        const float Duration = 1.05f;
        int n = (int)(Rate * Duration);
        var data = new float[n];
        var rng = new System.Random(404);
        float lp = 0f;
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Sin(Mathf.PI * t / Duration);
            // Stick-slip wooden groan modulated by irregular pulses.
            float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (14f + 5f * Mathf.Sin(t * 7f)) * t);
            float freq = 92f + 26f * Mathf.Sin(t * 4.5f) + 12f * pulse;
            phase += 2f * Mathf.PI * freq / Rate;
            float groan = Mathf.Sin(phase) + 0.45f * Mathf.Sin(2.03f * phase) + 0.25f * Mathf.Sin(3.11f * phase);
            float noise = (float)rng.NextDouble() * 2f - 1f;
            lp += (noise - lp) * 0.04f;
            data[i] = Mathf.Clamp((groan * 0.38f + lp * 0.8f) * pulse * env, -1f, 1f);
        }
        var clip = AudioClip.Create("gate_creak", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ---------- Main road ----------

    static GameObject BuildMainRoad(FurnitureStyle s, TownPlan plan)
    {
        var root = new GameObject("Camino principal");

        const float LengthStep = 2f;
        const int WidthDivs = 8;
        // The dirt starts where the cobbled esplanade ends (at the road's edges), so it no longer cuts across the square.
        float halfWidth = MainRoadWidth * 0.5f, plaza = (float)TownTuning.PlazaRadius;
        float startZ = -Mathf.Sqrt(plaza * plaza - halfWidth * halfWidth) + RoadStartOverlap;
        float endZ = MainRoadStartZ - MainRoadLength - MainRoadContinuePastGate;
        int rows = Mathf.CeilToInt((startZ - endZ) / LengthStep) + 1;
        int cols = WidthDivs + 1;

        var mb = new MeshBuilder();
        float halfW = MainRoadWidth * 0.5f;
        for (int r = 0; r < rows; r++)
        {
            float z = Mathf.Max(endZ, startZ - r * LengthStep);
            // Smooth transition from the south edge of the cobbled square (height, ruts and natural edge jitter).
            float blend = Mathf.SmoothStep(0f, 1f, (startZ - z) / RoadTransitionLength);
            float leftEdge = (Mathf.PerlinNoise(z * 0.23f + 7.1f, 2.3f) - 0.5f) * 0.65f * blend;
            float rightEdge = (Mathf.PerlinNoise(z * 0.23f + 31.7f, 9.4f) - 0.5f) * 0.65f * blend;

            for (int c = 0; c < cols; c++)
            {
                float u = c / (float)WidthDivs;
                float sPos = u * 2f - 1f; // -1 .. +1
                float edgeJitter = sPos < 0f ? leftEdge * (-sPos) : rightEdge * sPos;
                float x = sPos * halfW + edgeJitter;

                // Subtle crown and depressed wheel tracks along u ≈ 0.33 and u ≈ 0.67.
                float rutDist = Mathf.Min(Mathf.Abs(u - 0.33f), Mathf.Abs(u - 0.67f));
                float rutDip = Mathf.Exp(-(rutDist * rutDist) / (0.045f * 0.045f)) * 0.008f;
                float crown = (1f - sPos * sPos) * 0.014f;
                float roadY = 0.022f + (crown - rutDip) * blend;
                float y = Mathf.Lerp(0.028f, roadY, blend);
                mb.Add(new Vector3(x, y, z), new Vector2(u, (MainRoadStartZ - z) * 0.15f), Vector3.up);
            }
        }
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < cols - 1; c++)
            {
                int a = r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                mb.Quad(a, b, e, d);
            }

        if (!Territory.PaintsGround) // else the road is part of the painted floor
        {
            var roadSurf = new GameObject("Calzada", typeof(MeshFilter), typeof(MeshRenderer));
            roadSurf.transform.SetParent(root.transform, false);
            roadSurf.GetComponent<MeshFilter>().sharedMesh = mb.Build("Calzada camino", false);
            var roadMat = MaterialFor(Color.white, 0f, Color.black, false, RoadTexture(), 0.04f);
            roadSurf.GetComponent<MeshRenderer>().sharedMaterial = roadMat;
        }

        // Border stones and grass tufts scattered along the road edges (clear of ring-street intersections and the plaza).
        var k = new FurnitureKit(6102, s);
        var stoneA = Furniture.Plain(Color.Lerp(s.Stone.Material.color, new Color(0.42f, 0.41f, 0.39f), 0.5f), 0f, 0.1f);
        var stoneB = Furniture.Plain(Color.Lerp(s.Stone.Material.color, new Color(0.55f, 0.52f, 0.46f), 0.4f), 0f, 0.12f);
        var grassA = Furniture.Plain(new Color(0.24f, 0.42f, 0.16f), 0f, 0.08f);
        var grassB = Furniture.Plain(new Color(0.34f, 0.48f, 0.18f), 0f, 0.08f);
        float gateZ = MainRoadStartZ - MainRoadLength;

        bool CrossesRingStreet(float dist)
        {
            if (plan == null) return false;
            if (dist < TownTuning.PlazaRadius + 1.5f) return true;
            for (int b = 0; b < TownTuning.MaxBands; b++)
            {
                double r0 = plan.Radius(TownPlan.BandStartRadius(b) + TownTuning.BandDepth, TownTuning.MainAvenueAngle) - 1.2;
                double r1 = plan.Radius(TownPlan.BandStartRadius(b) + TownTuning.BandDepth + TownTuning.RingStreetWidth, TownTuning.MainAvenueAngle) + 1.2;
                if (dist >= r0 && dist <= r1) return true;
            }
            return false;
        }

        for (float z = MainRoadStartZ - 1.5f; z > endZ + 1f; z -= 3.2f)
        {
            if (Mathf.Abs(z - gateZ) < 3.5f || CrossesRingStreet(-z)) continue; // keep the gate threshold, plaza and ring crossings clear
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = side * (MainRoadWidth * 0.5f + k.Range(0.2f, 1.05f));
                float bz = z + k.Range(-1.1f, 1.1f);
                if (k.Chance(0.55f))
                {
                    k.Push(new Vector3(bx, 0f, bz), k.Range(0f, 360f));
                    k.Ball(k.Chance(0.5f) ? stoneA : stoneB, new Vector3(0f, 0.05f, 0f),
                        new Vector3(k.Range(0.22f, 0.48f), k.Range(0.10f, 0.22f), k.Range(0.20f, 0.44f)));
                    k.Pop();
                }
                if (!Greenery.Ready && k.Chance(0.7f)) // else Territory plants the verges
                {
                    float tx = side * (MainRoadWidth * 0.5f + k.Range(0.15f, 1.25f));
                    float tz = z + k.Range(-1.2f, 1.2f);
                    k.Push(new Vector3(tx, 0f, tz), k.Range(0f, 360f));
                    var g = k.Chance(0.5f) ? grassA : grassB;
                    for (int b = 0; b < 3; b++)
                        k.Box(g, new Vector3(k.Range(-0.08f, 0.08f), k.Range(0.08f, 0.15f), k.Range(-0.08f, 0.08f)),
                            new Vector3(0.06f, k.Range(0.18f, 0.34f), 0.05f),
                            new Vector3(k.Range(-22f, 22f), b * 55f, k.Range(-22f, 22f)));
                    k.Pop();
                }
            }
        }
        var details = k.Build("Bordes del camino");
        details.transform.SetParent(root.transform, false);
        return root;
    }

    internal static Texture2D SharedRoadTexture => RoadTexture();
    static Texture2D roadTexture;
    static Texture2D RoadTexture()
    {
        if (roadTexture) return roadTexture;
        const int W = 128, H = 256;
        var pixels = new Color32[W * H];
        Color dirtLight = new Color(0.54f, 0.44f, 0.31f);
        Color dirtBase = new Color(0.47f, 0.37f, 0.25f);
        Color dirtWorn = new Color(0.35f, 0.27f, 0.18f);
        Color dirtRut = new Color(0.30f, 0.22f, 0.14f);

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)(W - 1);
                float v = y / (float)H;
                // Tile seamlessly along v using periodic sampling.
                float n1 = Mathf.PerlinNoise(u * 12f + 1.3f, Mathf.Sin(v * 2f * Mathf.PI) * 2.5f + Mathf.Cos(v * 2f * Mathf.PI) * 2.5f + 5f);
                float n2 = Mathf.PerlinNoise(u * 30f + 9.7f, Mathf.Sin(v * 4f * Mathf.PI) * 4f + 12f);
                Color c = Color.Lerp(dirtBase, dirtLight, n1 * 0.6f + n2 * 0.25f);

                float edgeFade = Mathf.SmoothStep(0.04f, 0.16f, u) * Mathf.SmoothStep(0.96f, 0.84f, u);
                c = Color.Lerp(dirtLight, c, edgeFade);

                float centerWear = Mathf.Exp(-((u - 0.5f) * (u - 0.5f)) / (0.12f * 0.12f));
                c = Color.Lerp(c, dirtWorn, centerWear * 0.55f);

                float rutL = Mathf.Exp(-((u - 0.33f) * (u - 0.33f)) / (0.048f * 0.048f));
                float rutR = Mathf.Exp(-((u - 0.67f) * (u - 0.67f)) / (0.048f * 0.048f));
                c = Color.Lerp(c, dirtRut, Mathf.Max(rutL, rutR) * 0.7f);

                pixels[y * W + x] = c;
            }

        roadTexture = new Texture2D(W, H, TextureFormat.RGBA32, true)
        {
            name = "Textura camino",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 8,
        };
        roadTexture.SetPixels32(pixels);
        roadTexture.Apply();
        return roadTexture;
    }

    // ---------- Medieval gate ----------

    GameObject BuildGate(FurnitureStyle s)
    {
        var root = new GameObject("Porton");
        root.transform.position = GateDoorwayCentre;

        var k = new FurnitureKit(8080, s);
        var darkStone = Furniture.Tinted(Color.Lerp(s.Stone.Material.color, Color.black, 0.22f), Furniture.Masonry, 2f, 0.08f);
        var soot = s.Soot;
        var fireGlow = Furniture.Glow(new Color(1f, 0.55f, 0.15f), 2.5f);

        float towerX = GateWidth * 0.5f + TowerSize * 0.5f; // ±5.5 m
        foreach (int side in new[] { -1, 1 })
            BuildGateTower(k, darkStone, soot, fireGlow, side * towerX, side);

        BuildPointedArch(k, darkStone);

        foreach (int side in new[] { -1, 1 })
            BuildWallStub(k, darkStone, side);

        var masonry = k.Build("Piedra del porton");
        masonry.transform.SetParent(root.transform, false);

        // Colliders: towers and wall stubs always block; overhead arch blocks above GateHeight.
        foreach (int side in new[] { -1, 1 })
        {
            var towerCol = root.AddComponent<BoxCollider>();
            towerCol.center = new Vector3(side * towerX, TowerHeight * 0.5f, 0f);
            towerCol.size = new Vector3(TowerSize, TowerHeight, TowerSize);

            var stubCol = root.AddComponent<BoxCollider>();
            stubCol.center = new Vector3(side * (GateWidth * 0.5f + TowerSize + WallStubLength * 0.5f), WallStubHeight * 0.5f, 0f);
            stubCol.size = new Vector3(WallStubLength, WallStubHeight, WallStubThickness);
        }
        var archCol = root.AddComponent<BoxCollider>();
        archCol.center = new Vector3(0f, GateHeight + 1.1f, 0f);
        archCol.size = new Vector3(GateWidth, 2.2f, ArchDepth);

        doorwayBlocker = root.AddComponent<BoxCollider>();
        doorwayBlocker.center = new Vector3(0f, GateHeight * 0.5f, 0f);
        doorwayBlocker.size = new Vector3(GateWidth, GateHeight, 0.6f);
        doorwayBlocker.enabled = false;
        CrowdMember.Passable.Add(doorwayBlocker); // adventurers come and go through the gate

        leftDoorPivot = BuildGateDoorLeaf(root.transform, s, -1);
        rightDoorPivot = BuildGateDoorLeaf(root.transform, s, 1);

        gateAudio = root.AddComponent<AudioSource>();
        gateAudio.playOnAwake = false;
        gateAudio.spatialBlend = 0.85f;
        gateAudio.minDistance = 4f;
        gateAudio.maxDistance = 30f;
        gateAudio.rolloffMode = AudioRolloffMode.Linear;

        return root;
    }

    // Hook for the perimeter wall along TownPlan.WallRadius(angle); intentionally left uncalled until the town is full.
    void BuildTownWall() { }

    static void BuildGateTower(FurnitureKit k, Finish darkStone, Finish soot, Finish fireGlow, float cx, int side)
    {
        var s = k.S;
        k.Push(new Vector3(cx, 0f, 0f), 0f);

        // Plinth, main shaft, stringcourse and parapet corbel.
        k.Box(darkStone, new Vector3(0f, 0.45f, 0f), new Vector3(TowerSize + 0.35f, 0.9f, TowerSize + 0.35f));
        k.Box(s.Stone, new Vector3(0f, 5.55f, 0f), new Vector3(TowerSize, 9.3f, TowerSize));
        k.Box(darkStone, new Vector3(0f, 5.6f, 0f), new Vector3(TowerSize + 0.18f, 0.22f, TowerSize + 0.18f));
        k.Box(darkStone, new Vector3(0f, 10.1f, 0f), new Vector3(TowerSize + 0.4f, 0.35f, TowerSize + 0.4f));

        // Battlements (parapet sill + crenelated merlons around all four edges, top at ~11 m).
        float pHalf = (TowerSize + 0.2f) * 0.5f - 0.22f;
        k.Box(s.Stone, new Vector3(0f, 10.35f, 0f), new Vector3(TowerSize + 0.25f, 0.25f, TowerSize + 0.25f));
        float[] merlonOffsets = { -1.55f, 0f, 1.55f };
        foreach (float m in merlonOffsets)
        {
            k.Box(s.Stone, new Vector3(m, 10.75f, pHalf), new Vector3(0.85f, 0.72f, 0.42f));
            k.Box(s.Stone, new Vector3(m, 10.75f, -pHalf), new Vector3(0.85f, 0.72f, 0.42f));
        }
        k.Box(s.Stone, new Vector3(pHalf, 10.75f, 0f), new Vector3(0.42f, 0.72f, 0.85f));
        k.Box(s.Stone, new Vector3(-pHalf, 10.75f, 0f), new Vector3(0.42f, 0.72f, 0.85f));

        // Arrow slits on front (+z), back (-z) and outer face.
        foreach (float y in new[] { 3.9f, 7.6f })
        {
            foreach (int zFace in new[] { -1, 1 })
                AddArrowSlit(k, darkStone, soot, new Vector3(0f, y, zFace * (TowerSize * 0.5f)), zFace > 0 ? 0f : 180f);
            AddArrowSlit(k, darkStone, soot, new Vector3(side * (TowerSize * 0.5f), y, 0f), side > 0 ? 90f : -90f);
        }

        // Wall-mounted iron brazier flanking the arch on the guild side (+z) and a rooftop brazier light.
        AddBrazier(k, s.Metal, fireGlow, new Vector3(-side * 1.45f, 4.1f, TowerSize * 0.5f + 0.35f));
        AddBrazier(k, s.Metal, fireGlow, new Vector3(0f, 10.55f, 0f));

        k.Pop();
    }

    static void AddArrowSlit(FurnitureKit k, Finish frame, Finish soot, Vector3 at, float yaw)
    {
        k.Push(at, yaw);
        k.Box(soot, new Vector3(0f, 0f, 0.02f), new Vector3(0.16f, 1.15f, 0.08f));
        k.Box(frame, new Vector3(-0.14f, 0f, 0.04f), new Vector3(0.12f, 1.3f, 0.1f));
        k.Box(frame, new Vector3(0.14f, 0f, 0.04f), new Vector3(0.12f, 1.3f, 0.1f));
        k.Box(frame, new Vector3(0f, 0.62f, 0.04f), new Vector3(0.40f, 0.12f, 0.1f));
        k.Box(frame, new Vector3(0f, -0.62f, 0.04f), new Vector3(0.40f, 0.12f, 0.1f));
        k.Pop();
    }

    static void AddBrazier(FurnitureKit k, Finish metal, Finish glow, Vector3 at)
    {
        k.Push(at, 0f);
        k.Box(metal, new Vector3(0f, -0.25f, -0.15f), new Vector3(0.10f, 0.10f, 0.35f));
        k.Shape(metal, k.Temp(Lathe(new[]
        {
            new Vector2(0.06f, 0f), new Vector2(0.18f, 0.08f), new Vector2(0.28f, 0.24f), new Vector2(0.24f, 0.26f), new Vector2(0.12f, 0.10f),
        }, 10)), Vector3.zero);
        k.Ball(glow, new Vector3(0f, 0.25f, 0f), new Vector3(0.26f, 0.22f, 0.26f));
        k.Light(new Vector3(0f, 0.45f, 0f), new Color(1f, 0.65f, 0.28f), 18f, 4f);
        k.Pop();
    }

    static void BuildPointedArch(FurnitureKit k, Finish darkStone)
    {
        var s = k.S;
        float halfW = GateWidth * 0.5f;
        float h = GateHeight - ArchSpringY;
        float c = (h * h - halfW * halfW) / (2f * halfW);
        float r = halfW + c;
        float apexAngle = Mathf.Acos(Mathf.Clamp(c / r, -1f, 1f));

        // Build the stone spandrel wall above the pointed arch opening.
        var outline = new List<Vector2>();
        const int ArcSteps = 12;
        for (int i = 0; i <= ArcSteps; i++)
        {
            float a = Mathf.Lerp(0f, apexAngle, i / (float)ArcSteps);
            outline.Add(new Vector2(c - r * Mathf.Cos(a), ArchSpringY + r * Mathf.Sin(a)));
        }
        for (int i = 1; i <= ArcSteps; i++)
        {
            float a = Mathf.Lerp(apexAngle, 0f, i / (float)ArcSteps);
            outline.Add(new Vector2(-c + r * Mathf.Cos(a), ArchSpringY + r * Mathf.Sin(a)));
        }
        outline.Add(new Vector2(halfW, ArchWallTopY));
        outline.Add(new Vector2(-halfW, ArchWallTopY));

        k.Shape(s.Stone, k.Temp(Extrude(outline, ArchDepth * 0.5f)), Vector3.zero);

        // Side piers inside the arch opening up to the springing height.
        foreach (int side in new[] { -1, 1 })
            k.Box(darkStone, new Vector3(side * (halfW - 0.12f), ArchSpringY * 0.5f, 0f), new Vector3(0.24f, ArchSpringY, ArchDepth + 0.12f));

        // Carved voussoirs and keystone along the arch face.
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(0.08f, apexAngle - 0.08f, i / 5f);
                float px = side < 0 ? c - r * Mathf.Cos(a) : -c + r * Mathf.Cos(a);
                float py = ArchSpringY + r * Mathf.Sin(a);
                float deg = side < 0 ? -(a * Mathf.Rad2Deg) : (a * Mathf.Rad2Deg);
                k.Box(darkStone, new Vector3(px, py, 0f), new Vector3(0.32f, 0.44f, ArchDepth + 0.16f), new Vector3(0f, 0f, deg));
            }
        k.Box(darkStone, new Vector3(0f, GateHeight + 0.22f, 0f), new Vector3(0.45f, 0.58f, ArchDepth + 0.22f));

        // Walkway parapet and merlons bridging the towers over the arch.
        k.Box(darkStone, new Vector3(0f, ArchWallTopY + 0.12f, 0f), new Vector3(GateWidth + 0.2f, 0.24f, ArchDepth + 0.25f));
        for (float x = -2.7f; x <= 2.71f; x += 1.35f)
        {
            k.Box(s.Stone, new Vector3(x, ArchWallTopY + 0.55f, ArchDepth * 0.5f - 0.12f), new Vector3(0.68f, 0.65f, 0.32f));
            k.Box(s.Stone, new Vector3(x, ArchWallTopY + 0.55f, -ArchDepth * 0.5f + 0.12f), new Vector3(0.68f, 0.65f, 0.32f));
        }
    }

    static void BuildWallStub(FurnitureKit k, Finish darkStone, int side)
    {
        var s = k.S;
        float startX = side * (GateWidth * 0.5f + TowerSize);
        // Intact 4 m section next to the tower.
        k.Box(darkStone, new Vector3(startX + side * 2.0f, 0.4f, 0f), new Vector3(4.0f, 0.8f, WallStubThickness + 0.2f));
        k.Box(s.Stone, new Vector3(startX + side * 2.0f, 3.4f, 0f), new Vector3(4.0f, 5.2f, WallStubThickness));
        for (int i = 0; i < 3; i++)
            k.Box(s.Stone, new Vector3(startX + side * (0.65f + i * 1.35f), WallStubHeight + 0.25f, 0f), new Vector3(0.75f, 0.6f, WallStubThickness * 0.4f));

        // Stepped ragged broken end reaching WallStubLength (6 m) from the tower.
        k.Box(darkStone, new Vector3(startX + side * 5.0f, 1.1f, 0f), new Vector3(2.0f, 2.2f, WallStubThickness + 0.1f));
        k.Box(s.Stone, new Vector3(startX + side * 4.6f, 3.1f, 0f), new Vector3(1.2f, 1.8f, WallStubThickness));
        k.Box(s.Stone, new Vector3(startX + side * 4.28f, 4.7f, 0f), new Vector3(0.55f, 1.4f, WallStubThickness * 0.9f));

        // Fallen masonry blocks past the broken end.
        for (int i = 0; i < 4; i++)
            k.Box(i % 2 == 0 ? s.Stone : darkStone,
                new Vector3(startX + side * k.Range(6.2f, 7.6f), 0.22f, k.Range(-1.1f, 1.1f)),
                new Vector3(k.Range(0.45f, 0.85f), k.Range(0.32f, 0.52f), k.Range(0.40f, 0.72f)),
                new Vector3(k.Range(-12f, 12f), k.Range(0f, 180f), k.Range(-12f, 12f)));
    }

    static Transform BuildGateDoorLeaf(Transform parent, FurnitureStyle s, int side)
    {
        float halfW = GateWidth * 0.5f;
        var pivot = new GameObject(side < 0 ? "Hoja izquierda" : "Hoja derecha").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = new Vector3(side * halfW, 0f, 0f);

        float h = GateHeight - ArchSpringY;
        float c = (h * h - halfW * halfW) / (2f * halfW);
        float r = halfW + c;
        float ArchHeightAt(float distFromCenter)
        {
            float dx = Mathf.Abs(distFromCenter) + c;
            return ArchSpringY + Mathf.Sqrt(Mathf.Max(0f, r * r - dx * dx));
        }

        // Build vertical heavy timber planks shaped along the top to fit the pointed arch.
        var k = new FurnitureKit(side < 0 ? 9001 : 9002, s);
        const int Planks = 7;
        float plankW = halfW / Planks;
        float dir = -side; // left hinge (-3.5) extends toward +x; right hinge (+3.5) extends toward -x
        for (int i = 0; i < Planks; i++)
        {
            float localX = dir * ((i + 0.5f) * plankW);
            float distFromCenter = halfW - (i + 1f) * plankW;
            float plankH = Mathf.Min(GateHeight - 0.05f, ArchHeightAt(distFromCenter) - 0.06f);
            k.Box(i % 2 == 0 ? s.DarkWood : s.Wood, new Vector3(localX, plankH * 0.5f, 0f), new Vector3(plankW - 0.02f, plankH, 0.22f));
        }

        // Heavy iron reinforcement bands and rows of iron studs on both sides of the door.
        foreach (float bandY in new[] { 0.65f, 1.45f, 2.20f })
        {
            float bandSpan = halfW - 0.08f;
            float bandCenter = dir * bandSpan * 0.5f;
            k.Box(s.Metal, new Vector3(bandCenter, bandY, 0f), new Vector3(bandSpan, 0.16f, 0.27f));
            int studs = Mathf.Max(2, Mathf.FloorToInt(bandSpan / 0.55f));
            for (int st = 0; st <= studs; st++)
            {
                float sx = dir * Mathf.Lerp(0.18f, bandSpan - 0.14f, st / (float)studs);
                foreach (float zFace in new[] { -0.145f, 0.145f })
                    k.Box(s.Metal, new Vector3(sx, bandY, zFace), new Vector3(0.06f, 0.06f, 0.03f));
            }
        }
        // Upper iron cross-strap fitting inside the pointed arch.
        const float UpperBandY = 3.85f;
        float upperMaxFromCenter = Mathf.Sqrt(Mathf.Max(0f, r * r - (UpperBandY - ArchSpringY) * (UpperBandY - ArchSpringY))) - c - 0.15f;
        if (upperMaxFromCenter > 0.6f)
        {
            float startFromHinge = halfW - upperMaxFromCenter;
            float endFromHinge = halfW - 0.08f;
            float span = endFromHinge - startFromHinge;
            k.Box(s.Metal, new Vector3(dir * (startFromHinge + span * 0.5f), UpperBandY, 0f), new Vector3(span, 0.15f, 0.27f));
            int upperStuds = Mathf.Max(2, Mathf.FloorToInt(span / 0.55f));
            for (int st = 0; st <= upperStuds; st++)
            {
                float sx = dir * Mathf.Lerp(startFromHinge + 0.12f, endFromHinge - 0.12f, st / (float)upperStuds);
                foreach (float zFace in new[] { -0.145f, 0.145f })
                    k.Box(s.Metal, new Vector3(sx, UpperBandY, zFace), new Vector3(0.06f, 0.06f, 0.03f));
            }
        }

        // Heavy iron pull ring near the center edge.
        foreach (float zFace in new[] { -0.15f, 0.15f })
            k.Shape(s.Metal, k.Temp(Ring(0.14f, 0.022f)), new Vector3(dir * (halfW - 0.45f), 1.65f, zFace));

        var leafMesh = k.Build("Hoja");
        leafMesh.transform.SetParent(pivot, false);

        var col = pivot.gameObject.AddComponent<BoxCollider>();
        CrowdMember.Passable.Add(col);
        col.center = new Vector3(dir * halfW * 0.5f, GateHeight * 0.5f, 0f);
        col.size = new Vector3(halfW, GateHeight, 0.36f);

        return pivot;
    }
}

using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Build menu on screen (author's mockup, 2026-12-03): a strip of picture cards at the bottom with the three tabs and the
// guild's ambience, and a detail panel above it on the right with the chosen piece and the keys. The pictures are the real
// pieces, drawn once each by an off-screen camera (one per frame while the menu is open) and kept for the hall's style.
public partial class GuildBootstrap
{
    const float BuildCardWidth = 118f, BuildCardHeight = 156f, BuildCardGap = 9f, BuildCardRaise = 8f;
    const float BuildThumbHeight = 80f;
    const float BuildStripPadding = 12f, BuildStripHeader = 38f, BuildStripBottom = 10f, BuildStripSide = 20f;
    const float BuildDetailWidth = 400f, BuildDetailGap = 10f;
    const float BuildTabHeight = 26f;
    const int BuildThumbWidthPx = 276, BuildThumbHeightPx = 208;
    const float BuildThumbFov = 30f, BuildThumbPitch = 22f, BuildThumbYaw = 35f, BuildThumbFill = 0.9f; // fill: share of the picture the piece's box takes
    const float BuildThumbStageX = -60f, BuildThumbStageY = 1000f; // far from the play area and from the inventory stage (x 60)
    const int BuildThumbSeed = 7;
    const float BuildThumbPlantSpread = 0.5f;
    static readonly Color BuildThumbBackdrop = new Color(0.17f, 0.22f, 0.30f, 1f);
    static readonly Color BuildCardColor = new Color(0.09f, 0.12f, 0.19f, 0.96f);
    static readonly Color BuildCardSelectedColor = new Color(0.13f, 0.19f, 0.30f, 1f);
    static readonly Color BuildBadgeColor = new Color(0.16f, 0.36f, 0.24f, 1f);
    static readonly Color BuildBadgeText = new Color(0.55f, 0.88f, 0.62f, 1f);
    static readonly Color BuildPriceColor = new Color(0.95f, 0.81f, 0.45f, 1f);

    readonly Dictionary<int, RenderTexture> buildThumbs = new Dictionary<int, RenderTexture>();
    FurnitureStyle buildThumbStyle;
    GameObject buildThumbStage, buildThumbPiece;
    Camera buildThumbCam;
    int buildThumbPending = -1;
    float buildStripTop; // where the strip starts, for the log toasts
    GUIStyle buildCardName, buildCardSmall, buildCardBadge, buildDetailTitle, buildDetailValue;
    int buildMenuStylesVersion = -1;

    // ---- Pictures ----

    // One piece per frame: the camera draws last frame's piece into its texture, then the next one goes on the stage.
    void TickBuildThumbs()
    {
        if (buildThumbStyle != style) ClearBuildThumbs();
        buildThumbStyle = style;
        if (buildThumbPending >= 0 && buildThumbPiece)
        {
            buildThumbPiece.SetActive(false);
            Destroy(buildThumbPiece);
            buildThumbPiece = null;
            buildThumbPending = -1;
        }
        int next = NextMissingThumb();
        if (next < 0)
        {
            if (buildThumbStage) Destroy(buildThumbStage);
            return;
        }
        EnsureBuildThumbStage();
        var rt = new RenderTexture(BuildThumbWidthPx, BuildThumbHeightPx, 24, RenderTextureFormat.ARGB32) { name = "Miniatura " + NameOf(next) };
        rt.Create();
        buildThumbs[next] = rt;
        buildThumbPending = next;
        buildThumbPiece = Furniture.Create(Catalog[next].model, BuildThumbSeed, style, width: WidthOf(next));
        buildThumbPiece.transform.SetParent(buildThumbStage.transform, false);
        FrameBuildThumb(buildThumbPiece);
        buildThumbCam.targetTexture = rt;
    }

    int NextMissingThumb()
    {
        foreach (int e in TabEntries[(int)buildTab])
            if (!buildThumbs.ContainsKey(e)) return e;
        for (int e = 0; e < Catalog.Length; e++)
            if (!buildThumbs.ContainsKey(e)) return e;
        return -1;
    }

    void EnsureBuildThumbStage()
    {
        if (buildThumbStage) return;
        buildThumbStage = new GameObject("MiniaturasEscenario");
        buildThumbStage.transform.position = new Vector3(BuildThumbStageX, BuildThumbStageY, 0f);
        buildThumbCam = new GameObject("MiniaturasCamara").AddComponent<Camera>();
        buildThumbCam.transform.SetParent(buildThumbStage.transform, false);
        buildThumbCam.clearFlags = CameraClearFlags.SolidColor;
        buildThumbCam.backgroundColor = BuildThumbBackdrop;
        buildThumbCam.fieldOfView = BuildThumbFov;
        buildThumbCam.nearClipPlane = 0.05f;
        buildThumbCam.farClipPlane = 60f;
        // The inventory stage's lights, so the pictures look the same at night.
        CreateBuildThumbLight(InventoryKeyLightPos, InventoryKeyLightColor, InventoryKeyLightIntensity);
        CreateBuildThumbLight(InventoryRimLightPos, InventoryRimLightColor, InventoryRimLightIntensity);
    }

    void CreateBuildThumbLight(Vector3 localPos, Color color, float intensity)
    {
        var light = new GameObject("MiniaturasLuz", typeof(StageLight)).AddComponent<Light>();
        light.transform.SetParent(buildThumbStage.transform, false);
        light.transform.localPosition = localPos * 2f; // the pieces are bigger than a body: twice as far, four times the range
        light.type = LightType.Point;
        light.color = color;
        light.range = InventoryKeyLightRange * 4f;
        light.intensity = intensity * 3f;
        light.shadows = LightShadows.None;
    }

    // Sees the piece from its front (-z), a little from the left and above, at the distance where its box just fits.
    void FrameBuildThumb(GameObject piece)
    {
        var renderers = piece.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds b = ThumbBounds(renderers[0]);
        foreach (var r in renderers) b.Encapsulate(ThumbBounds(r));
        var dir = Quaternion.Euler(BuildThumbPitch, BuildThumbYaw, 0f) * Vector3.back;
        var rot = Quaternion.LookRotation(-dir);
        Vector3 right = rot * Vector3.right, up = rot * Vector3.up, fwd = rot * Vector3.forward;
        float tanV = Mathf.Tan(BuildThumbFov * 0.5f * Mathf.Deg2Rad);
        float tanH = tanV * BuildThumbWidthPx / BuildThumbHeightPx;
        float dist = 0.3f;
        for (int i = 0; i < 8; i++)
        {
            var v = Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            float z = Vector3.Dot(v, fwd);
            dist = Mathf.Max(dist, Mathf.Abs(Vector3.Dot(v, right)) / tanH - z, Mathf.Abs(Vector3.Dot(v, up)) / tanV - z);
        }
        buildThumbCam.transform.SetPositionAndRotation(b.center + dir * dist / BuildThumbFill, rot);
    }

    // Potted plants' meshes report about twice their leaves' real spread (a daisy in a 0.5 m pot, 2.2 m wide), which left the
    // pots tiny in their pictures: their width counts half.
    static Bounds ThumbBounds(Renderer r)
    {
        var b = r.bounds;
        if (r.GetComponentInParent<NonCollidingPlant>() != null)
            b.extents = new Vector3(b.extents.x * BuildThumbPlantSpread, b.extents.y, b.extents.z * BuildThumbPlantSpread);
        return b;
    }

    void ClearBuildThumbs()
    {
        foreach (var rt in buildThumbs.Values)
            if (rt) { rt.Release(); Destroy(rt); }
        buildThumbs.Clear();
        if (buildThumbStage) Destroy(buildThumbStage);
        buildThumbPiece = null;
        buildThumbPending = -1;
    }

    void CloseBuildThumbStage()
    {
        if (buildThumbPending >= 0 && buildThumbs.TryGetValue(buildThumbPending, out var rt))
        {
            // Never drawn: forget it so it is drawn next time.
            buildThumbs.Remove(buildThumbPending);
            if (rt) { rt.Release(); Destroy(rt); }
        }
        if (buildThumbStage) Destroy(buildThumbStage);
        buildThumbPiece = null;
        buildThumbPending = -1;
    }

    // ---- Strip and detail ----

    void EnsureBuildMenuStyles()
    {
        if (buildCardName != null && buildMenuStylesVersion == UiTheme.Version) return;
        buildMenuStylesVersion = UiTheme.Version;
        buildCardName = new GUIStyle(HudKit.Style(13f)) { wordWrap = true, alignment = TextAnchor.UpperLeft, padding = new RectOffset(0, 0, 0, 0) };
        buildCardSmall = new GUIStyle(HudKit.Style(13f)) { wordWrap = false, padding = new RectOffset(0, 0, 0, 0) };
        buildCardBadge = new GUIStyle(buildCardSmall) { alignment = TextAnchor.MiddleCenter };
        buildDetailTitle = new GUIStyle(HudKit.Style(18f, big: true)) { alignment = TextAnchor.UpperLeft, wordWrap = false };
        buildDetailValue = new GUIStyle(HudKit.Style(13.5f)) { wordWrap = true };
    }

    // Draws the whole menu; called from DrawBottomHint while building.
    void DrawBuildMenu()
    {
        EnsureBuildMenuStyles();
        float s = UiTheme.Scale;
        float cw = Mathf.Round(BuildCardWidth * s), ch = Mathf.Round(BuildCardHeight * s), gap = Mathf.Round(BuildCardGap * s);
        float pad = Mathf.Round(BuildStripPadding * s), header = Mathf.Round(BuildStripHeader * s);
        int[] entries = TabEntries[(int)buildTab];

        // As many cards as the screen holds, around the chosen one (the wheel walks the rest).
        float room = Screen.width - 2f * Mathf.Round(BuildStripSide * s) - 2f * pad;
        int fit = Mathf.Max(3, Mathf.FloorToInt((room + gap) / (cw + gap)));
        int shown = Mathf.Min(fit, entries.Length);
        int local = Mathf.Max(0, System.Array.IndexOf(entries, selected));
        int start = shown < entries.Length ? Mathf.Clamp(local - shown / 2, 0, entries.Length - shown) : 0;

        float rowW = shown * cw + (shown - 1) * gap;
        float minW = Mathf.Round(760f * s); // the tabs and the ambience line need this much even with few cards
        float stripW = Mathf.Min(Screen.width - 2f * Mathf.Round(BuildStripSide * s), Mathf.Max(rowW + 2f * pad, minW));
        float stripH = header + ch + Mathf.Round(BuildCardRaise * s) + pad + Mathf.Round(BuildStripBottom * s);
        var strip = new Rect(Mathf.Round((Screen.width - stripW) * 0.5f), Screen.height - stripH - Mathf.Round(BuildStripBottom * s), stripW, stripH);
        buildStripTop = strip.y;
        HudKit.Window(strip, HudKit.Light);

        // Tabs.
        float tabH = Mathf.Round(BuildTabHeight * s);
        float tx = strip.x + pad, ty = strip.y + Mathf.Round(8f * s);
        Color prevContent = GUI.contentColor;
        for (int t = 0; t < BuildTabNames.Length; t++)
        {
            string tabLabel = BuildTabLabel(t);
            float tw = HudKit.Measure(tabLabel, 15f).x + HudKit.Px(30f);
            var tab = new Rect(tx, ty, tw, tabH);
            bool on = (BuildTab)t == buildTab;
            HudKit.Glass(tab, on ? HudKit.Gold : HudKit.Light);
            HudKit.Text(tab, tabLabel, 15f, on ? HudKit.Pale : HudKit.White, anchor: TextAnchor.MiddleCenter);
            if (GUI.Button(tab, GUIContent.none, GUIStyle.none) && movingPieceIndex < 0)
                SetBuildTab((BuildTab)t);
            tx += tw + Mathf.Round(8f * s);
        }
        GUI.contentColor = prevContent;
        GUI.Label(new Rect(tx + Mathf.Round(4f * s), ty, Mathf.Round(60f * s), tabH), "Z / X", UiTheme.WindowSmall);

        // The guild's ambience and what the chosen piece would add.
        string amb = AmbienceLine();
        var ambSize = buildCardSmall.CalcSize(new GUIContent(amb));
        float ambX = Mathf.Max(tx + Mathf.Round(70f * s), strip.xMax - pad - ambSize.x);
        GUI.Label(new Rect(ambX, ty + (tabH - ambSize.y) * 0.5f, strip.xMax - pad - ambX, ambSize.y), amb, buildCardSmall); // on one line: wrapped, the row cut it

        // Cards.
        float cx = strip.x + Mathf.Round((strip.width - rowW) * 0.5f);
        float cy = strip.y + header + Mathf.Round(BuildCardRaise * s);
        for (int k = 0; k < shown; k++)
        {
            int entry = entries[start + k];
            bool on = entry == selected;
            var card = new Rect(cx + k * (cw + gap), on ? cy - Mathf.Round(BuildCardRaise * s) : cy, cw, ch);
            if (DrawBuildCard(card, entry, on) && movingPieceIndex < 0) Select(entry);
        }
        if (start > 0) GUI.Label(new Rect(strip.x + Mathf.Round(2f * s), cy + ch * 0.4f, pad, Mathf.Round(30f * s)), "◀", UiTheme.WindowSmall);
        if (start + shown < entries.Length) GUI.Label(new Rect(strip.xMax - pad, cy + ch * 0.4f, pad, Mathf.Round(30f * s)), "▶", UiTheme.WindowSmall);

        DrawBuildDetail(strip);
    }

    string AmbienceLine()
    {
        int now = guild?.Ambience ?? 0;
        int happy = AmbienceRules.HappinessPerDay(now);
        int points = Catalog[selected].building == null ? AmbienceRules.PointsOf(Catalog[selected].model.ToString()) : 0;
        if (points > 0 && OwnedCount(selected) < AmbienceRules.PiecesCountedPerKind)
        {
            int after = now + points, happyAfter = AmbienceRules.HappinessPerDay(after);
            string mood = Loc.IsEnglish
                ? (happyAfter > happy ? $"+{happy} → +{happyAfter} morale/day" : $"+{happy} morale/day")
                : (happyAfter > happy ? $"+{happy} → +{happyAfter} felicidad por día" : $"+{happy} felicidad por día");
            return Loc.IsEnglish
                ? $"Guild ambience {now}  →  {after} with {NameOf(selected)}  ({mood})"
                : $"Ambiente del gremio {now}  →  {after} con {NameOf(selected)}  ({mood})";
        }
        return Loc.IsEnglish
            ? $"Guild ambience {now}  (+{happy} morale/day)"
            : $"Ambiente del gremio {now}  (+{happy} felicidad por día)";
    }

    bool DrawBuildCard(Rect card, int entry, bool on)
    {
        float s = UiTheme.Scale;
        Color prev = GUI.color;
        GUI.color = on ? BuildCardSelectedColor : BuildCardColor;
        GUI.DrawTexture(card, Texture2D.whiteTexture);
        GUI.color = on ? HudKit.Gold : new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, 0.45f);
        float line = on ? Mathf.Max(2f, Mathf.Round(3f * s)) : 1f;
        DrawFrame(card, line);
        GUI.color = prev;

        float inset = Mathf.Round(6f * s);
        var pic = new Rect(card.x + inset, card.y + inset, card.width - 2f * inset, Mathf.Round(BuildThumbHeight * s));
        if (buildThumbs.TryGetValue(entry, out var rt) && rt && entry != buildThumbPending)
            GUI.DrawTexture(pic, rt, ScaleMode.ScaleAndCrop);
        else
        {
            GUI.color = BuildThumbBackdrop;
            GUI.DrawTexture(pic, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        Color prevContent = GUI.contentColor;
        GUI.contentColor = on ? HudKit.Pale : HudKit.White;
        string name = entry < 4 ? $"{entry + 1}. {NameOf(entry)}" : NameOf(entry);
        float nameY = pic.yMax + Mathf.Round(4f * s);
        float bottomH = Mathf.Round(24f * s);
        GUI.Label(new Rect(card.x + inset + 2f, nameY, card.width - 2f * inset - 2f, card.yMax - bottomH - nameY - inset), name, buildCardName);

        // Price at the bottom left, the ambience badge or the count at the bottom right.
        var bottom = new Rect(card.x + inset + 2f, card.yMax - bottomH - inset + Mathf.Round(2f * s), card.width - 2f * inset - 2f, bottomH);
        bool counter = IsCounter(entry);
        GUI.contentColor = BuildPriceColor;
        int keptCount = StoredCount(entry);
        CoinIcons.Label(bottom, counter || keptCount == 0 && CostOf(entry) == 0 ? Loc.T("gratis", "free")
            : keptCount > 0 ? (Loc.IsEnglish ? $"stored ×{keptCount}" : $"guardado ×{keptCount}")
            : payWithMaterials && Catalog[entry].building == null ? (ShortMaterials(entry) ?? Loc.T("solo cobre", "copper only"))
            : Currency.Format(CostOf(entry)), buildCardSmall);
        int points = Catalog[entry].building == null ? AmbienceRules.PointsOf(Catalog[entry].model.ToString()) : 0;
        string badge = points > 0 ? $"+{points}" : $"×{OwnedCount(entry)}";
        var badgeSize = buildCardSmall.CalcSize(new GUIContent(badge));
        float bw = badgeSize.x + Mathf.Round(12f * s), bh = badgeSize.y + Mathf.Round(2f * s);
        var badgeRect = new Rect(bottom.xMax - bw, bottom.y + (bottom.height - bh) * 0.5f, bw, bh);
        if (points > 0)
        {
            GUI.color = BuildBadgeColor;
            GUI.DrawTexture(badgeRect, Texture2D.whiteTexture);
            GUI.color = prev;
        }
        GUI.contentColor = points > 0 ? BuildBadgeText : UiTheme.TextColor;
        GUI.Label(badgeRect, badge, buildCardBadge);
        GUI.contentColor = prevContent;

        return GUI.Button(card, GUIContent.none, GUIStyle.none);
    }

    static void DrawFrame(Rect r, float w)
    {
        var t = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, w), t);
        GUI.DrawTexture(new Rect(r.x, r.yMax - w, r.width, w), t);
        GUI.DrawTexture(new Rect(r.x, r.y, w, r.height), t);
        GUI.DrawTexture(new Rect(r.xMax - w, r.y, w, r.height), t);
    }

    // The chosen piece (or the one being moved / aimed at) and the keys that work now, above the strip on the right.
    void DrawBuildDetail(Rect strip)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(16f * s);
        float w = Mathf.Min(Mathf.Round(BuildDetailWidth * s), Screen.width - 2f * Mathf.Round(BuildStripSide * s));
        float innerW = w - 2f * pad;

        int entry = selected;
        string state = null;
        if (movingPieceIndex >= 0 && movingPieceIndex < placed.Count && placed[movingPieceIndex].piece)
        {
            entry = placed[movingPieceIndex].entry;
            state = Loc.T("Moviendo esta pieza", "Moving this piece");
        }
        else if (aimedPlacedIndex >= 0 && aimedPlacedIndex < placed.Count && placed[aimedPlacedIndex].piece)
        {
            entry = placed[aimedPlacedIndex].entry;
            state = Loc.T("Bajo la mira", "Aimed at");
        }

        var rows = new List<(string key, string value)>();
        bool counter = IsCounter(entry);
        int kept = StoredCount(entry);
        rows.Add((Loc.T("Precio", "Price"), counter || kept == 0 && CostOf(entry) == 0 ? Loc.T("gratis", "free")
            : kept > 0 ? (Loc.IsEnglish ? $"free: {kept} stored" : $"gratis: tienes {kept} guardado{(kept > 1 ? "s" : "")}")
            : Currency.Format(CostOf(entry))));
        if (Catalog[entry].building == null)
            rows.Add((Loc.T("Materiales", "Materials"), (MaterialsText(entry) ?? Loc.T("solo con cobre", "copper only")) + (payWithMaterials ? Loc.T("   (pagas con materiales)", "   (paying with materials)") : "")));
        if (counter && previewQueueWarning != null && ghost && ghost.activeInHierarchy)
            rows.Add((Loc.T("Aviso", "Warning"), previewQueueWarning));
        int owned = OwnedCount(entry);
        if (Catalog[entry].building != null)
        {
            rows.Add((Loc.T("Efecto", "Effect"), guild.AtFullEffect(Catalog[entry].building.Value) ? Loc.T("ya está al máximo: otro no suma nada", "already at its best: one more adds nothing") : EffectOf(entry)));
            rows.Add((Loc.T("Tienes", "Owned"), owned.ToString()));
        }
        else
        {
            int points = AmbienceRules.PointsOf(Catalog[entry].model.ToString());
            rows.Add((Loc.T("Tipo", "Type"), points <= 0 ? Loc.T("Mueble de uso (estación funcional del gremio)", "Utility fixture (guild workstation)") : Loc.T("Decoración", "Decoration")));
            rows.Add((Loc.T("Ambiente", "Ambience"), points <= 0 ? Loc.T("no suma puntos de ambiente", "grants no ambience points")
                : (Loc.IsEnglish ? $"+{points}   (owned {owned} · up to {AmbienceRules.PiecesCountedPerKind} count)" : $"+{points}   (tienes {owned} · cuentan hasta {AmbienceRules.PiecesCountedPerKind})")));
            if (!string.IsNullOrEmpty(Catalog[entry].effect))
                rows.Add((Loc.T("Uso", "Use"), EffectOf(entry)));
            rows.Add((Loc.T("Va", "Placement"), Furniture.IsOutdoor(Catalog[entry].model) ? Loc.T("afuera", "outdoors") : Loc.T("adentro", "indoors")));
        }

        var titleC = new GUIContent(NameOf(entry));
        float titleH = buildDetailTitle.CalcHeight(titleC, innerW);
        float labelW = Mathf.Round(90f * s);
        var valueStyle = buildDetailValue;
        float rowsH = 0f;
        foreach (var r in rows) rowsH += valueStyle.CalcHeight(new GUIContent(r.value), innerW - labelW) + Mathf.Round(2f * s);
        float stateH = state != null ? UiTheme.WindowSmall.CalcSize(new GUIContent(state)).y : 0f;
        var chips = KeyChips(BuildBottomHintText(), innerW, out float chipsH);

        float h = pad + stateH + titleH + Mathf.Round(6f * s) + rowsH + Mathf.Round(10f * s) + chipsH + pad;
        var box = new Rect(strip.xMax - w, strip.y - Mathf.Round(BuildDetailGap * s) - h, w, h);
        HudKit.Window(box, HudKit.Light);

        float x = box.x + pad, y = box.y + pad;
        Color prevContent = GUI.contentColor;
        if (state != null)
        {
            GUI.Label(new Rect(x, y, innerW, stateH), state, UiTheme.WindowSmall);
            y += stateH;
        }
        GUI.contentColor = HudKit.Pale;
        GUI.Label(new Rect(x, y, innerW, titleH), titleC, buildDetailTitle);
        GUI.contentColor = prevContent;
        y += titleH + Mathf.Round(6f * s);
        foreach (var r in rows)
        {
            float rh = valueStyle.CalcHeight(new GUIContent(CoinIcons.TextForMeasure(r.value, valueStyle.richText)), innerW - labelW);
            HudKit.Text(new Rect(x, y, labelW, rh), r.key, 13f, HudKit.Dim);
            CoinIcons.Label(new Rect(x + labelW, y, innerW - labelW, rh), r.value, valueStyle);
            y += rh + Mathf.Round(2f * s);
        }
        y += Mathf.Round(10f * s);
        foreach (var c in chips)
        {
            var at = new Rect(x + c.rect.x, y + c.rect.y, c.rect.width, c.rect.height);
            float lx = c.key.Length > 0 ? HudKit.Key(at.x, at.center.y, c.key) : at.x;
            HudKit.Text(new Rect(lx, at.y, at.width, at.height), c.label, 14f, HudKit.White);
        }
        if (HudButton(box.xMax - pad * 0.5f, box.y + pad + titleH * 0.5f + stateH, "H", showBuildGuide ? Loc.T("Cerrar guía", "Close guide") : Loc.T("Guía", "Guide"), secondary: true))
            showBuildGuide = !showBuildGuide;
        if (showBuildGuide) DrawBuildFurnitureGuide(s);
    }

    bool showBuildGuide;

    void DrawBuildFurnitureGuide(float s)
    {
        float w = Mathf.Min(560f * s, Screen.width - 40f);
        float top = (TutorialHintVisible ? TutorialHintTop + TutorialHintHeight + 10f : 90f) * s; // under the tutorial's own hint, which sends here
        float h = Mathf.Min(360f * s, Screen.height - top - 50f);
        var panel = new Rect(20f * s, top, w, h);
        GUI.Box(panel, GUIContent.none, UiTheme.Window);
        GUI.Box(panel, GUIContent.none, UiTheme.Window);

        float pad = 14f * s;
        float x = panel.x + pad, y = panel.y + pad, iw = w - pad * 2f;
        GUI.Label(new Rect(x, y, iw, 26f * s), Loc.T("Guía de muebles esenciales", "Essential furniture guide"), buildDetailTitle);
        y += 32f * s;
        string[] lines = Loc.IsEnglish
            ? new[]
            {
                "• Counter (Free): missions on the left, shop on the right. Blue lanes: missions; gold: shop; amber: staff; red: something is in the way.",
                "• The Boss's office upgrades it: each level adds a queue and makes it longer.",
                "• Storage Rack: +100 resources in the storeroom, and shows what is kept.",
                "• Contract Board (1st Free): displays live contracts visually on cork. +20% reward & +1 dungeon/day per extra board.",
                "• Stations, used with E: Runic Anvil, Kitchen Hearth, Alchemy Table, Tailor's Table and Auction Podium.",
                "• Boss Desk & Chair (Free): sit & press E to manage guild taxes, staff & plots.",
                "• Tables & Chairs / Tavern / Appraisal Crystal: expand roster cap, profit margin & appraisal accuracy.",
                "Keys: [B] Build  [R] Rotate  [M] Move  [Del] Remove  [H] Toggle guide",
            }
            : new[]
            {
                "• Mostrador (Gratis): misiones a la izquierda, tienda a la derecha. Celeste = misiones, dorado = tienda, ámbar = personal, rojo = fila tapada.",
                "• Se mejora en la Oficina del Jefe: cada nivel suma una fila y lo alarga.",
                "• Estantería de almacén: +100 recursos en el almacén, y muestra lo guardado.",
                "• Tablón de Contratos (1.º Gratis): muestra los contratos reales en el corcho. Extras: +20% recompensa y +1 mazmorra/día.",
                "• Estaciones, se usan con E: Yunque rúnico, Fogón de cocina, Mesa de alquimia, Mesa de sastre y Podio de subastas.",
                "• Escritorio y Sillón del Jefe (Gratis): siéntate y aprieta E para administrar el gremio.",
                "• Mesas / Taberna / Cristal de tasación: amplían cupo, margen de ganancia y precisión al tasar.",
                "Teclas: [B] Construir  [R] Rotar  [M] Mover  [Supr] Quitar  [H] Guía",
            };
        foreach (var line in lines)
        {
            float lh = UiTheme.WindowText.CalcHeight(new GUIContent(line), iw);
            GUI.Label(new Rect(x, y, iw, lh), line, UiTheme.WindowText);
            y += lh + 6f * s;
        }
    }

    // Lays the hint parts ("Key: label", split by three spaces) out as key caps that wrap inside width.
    List<(Rect rect, float keyW, string key, string label)> KeyChips(string hint, float width, out float height)
    {
        float s = UiTheme.Scale;
        var list = new List<(Rect, float, string, string)>();
        float x = 0f, y = 0f, lineH = 0f, gapX = Mathf.Round(14f * s), gapY = Mathf.Round(6f * s);
        foreach (string raw in hint.Split(new[] { "   " }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            string part = raw.Trim();
            int colon = part.IndexOf(": ", System.StringComparison.Ordinal);
            string key = colon > 0 ? part.Substring(0, colon) : "";
            string label = colon > 0 ? part.Substring(colon + 2) : part;
            float keyW = key.Length > 0 ? Mathf.Max(HudKit.Px(23f), HudKit.Measure(key, 14f).x + HudKit.Px(12f)) + HudKit.Px(9f) : 0f;
            float w = keyW + HudKit.Measure(label, 14f).x + 2f, h = HudKit.Px(26f);
            if (x > 0f && x + w > width) { x = 0f; y += lineH + gapY; lineH = 0f; }
            list.Add((new Rect(x, y, w, h), keyW, key, label));
            x += w + gapX;
            lineH = Mathf.Max(lineH, h);
        }
        height = y + lineH;
        return list;
    }
}

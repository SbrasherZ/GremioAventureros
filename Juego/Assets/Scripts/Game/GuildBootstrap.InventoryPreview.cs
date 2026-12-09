using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// Off-screen 3D character preview stage for the Boss's inventory window.
// Manual verification once the inventory window exists:
// 1. Open the inventory window (calls InventoryPreviewOpen) with a created Boss and confirm the figure renders upright inside the preview rect on a dark blue-grey backdrop.
// 2. Drag horizontally inside the preview to spin the figure, scroll the mouse wheel to zoom between whole body and close-up, and click Frente / Espalda / Izq. / Der. to verify smooth shortest-path turns.
// 3. In the combat tab, equip/unequip Plate pieces per slot and weapons in main/off hand (setting inventoryPreviewDirty = true), and toggle Cabeza to confirm head piece visibility updates immediately.
// 4. Switch to the civil tab (inventoryCivilTab = true), equip civil garments (Chest, Legs, Feet, Hands) and verify the painted outfit updates with no weapons shown.
// 5. Close the inventory window (calls InventoryPreviewClose) and verify no preview camera, lights, figure or RenderTexture remain active, and open with a null PlayerLook to check the Spanish fallback note.
public partial class GuildBootstrap
{
    const int InventoryPreviewWidth = 720;
    const int InventoryPreviewHeight = 400;
    const int InventoryPreviewDepth = 24;

    const float InventoryStageX = 60f;
    const float InventoryStageY = 1000f;
    const float InventoryStageZ = 0f;
    const float InventoryPreviewFov = 30f;
    const float InventoryPreviewNear = 0.05f;
    const float InventoryPreviewFar = 30f;
    const float InventoryFigureRootY = 1f; // AdventurerFigure hangs 1 m below its root; this stands its feet on stage y = 0
    const float InventoryDefaultHeight = 1.7f;
    const float InventoryBodyDistance = 4.0f;
    const float InventoryCloseDistance = 1.25f;
    const float InventoryBodyAimHeight = 0.50f;
    const float InventoryCloseAimHeight = 0.85f;
    const float InventoryYawEase = 14f;
    const float InventoryZoomEase = 10f;
    const float InventoryEaseSnapEps = 0.01f;
    const float InventoryDragDegreesPerPixel = 0.4f;
    const float InventoryZoomWheelStep = 0.05f;
    const float InventoryPreviewButtonHeight = 22f;
    const float InventoryPreviewButtonGap = 4f;
    const float InventoryPreviewControlsGap = 4f;
    const float InventoryPreviewNotePadding = 12f;
    const float InventoryPreviewBorderWidth = 1f;

    const float InventoryKeyLightRange = 10f;
    const float InventoryKeyLightIntensity = 12f;
    const float InventoryRimLightRange = 10f;
    const float InventoryRimLightIntensity = 6f;

    static readonly Color InventoryBackdrop = new Color(0.08f, 0.11f, 0.17f, 1f);
    static readonly Vector3 InventoryKeyLightPos = new Vector3(1.5f, 2.3f, 2.2f);
    static readonly Color InventoryKeyLightColor = new Color(1f, 0.96f, 0.91f);
    static readonly Vector3 InventoryRimLightPos = new Vector3(-1.4f, 2.0f, -2.0f);
    static readonly Color InventoryRimLightColor = new Color(0.75f, 0.86f, 1f);

    static readonly string[] InventoryYawPresetLabels = { "Frente", "Espalda", "Izq.", "Der." };
    static readonly float[] InventoryYawPresetAngles = { 0f, 180f, 90f, 270f };

    bool inventoryPreviewDirty;
    bool inventoryCivilTab;
    // Expresividad shows the combat look with empty hands: a weapon would cut through the stances that touch the face, and
    // the civil worker's apron is procedural and stays behind when a clip moves the body (it floats over a seated figure).
    bool PreviewCivil => inventoryCivilTab && inventoryPage != InventoryPage.Expression;
    bool inventoryBuiltBareHands;
    bool inventoryHideHelmet;
    bool inventoryBuiltCivilTab;
    bool inventoryDragging;
    int inventoryLastUpdateFrame = -1;
    int inventoryLastRebuildFrame = -1;
    float inventoryYaw;
    float inventoryYawTarget;
    float inventoryZoom;
    float inventoryZoomTarget;

    GameObject inventoryPreviewStage;
    Camera inventoryPreviewCam;
    RenderTexture inventoryPreviewTex;
    AdventurerFigure inventoryPreviewFigure;

    void InventoryPreviewOpen()
    {
        InventoryPreviewDestroy();

        inventoryYaw = 0f;
        inventoryYawTarget = 0f;
        inventoryZoom = 0f;
        inventoryZoomTarget = 0f;
        inventoryDragging = false;
        inventoryPreviewDirty = false;
        inventoryLastUpdateFrame = -1;
        inventoryLastRebuildFrame = -1;

        inventoryPreviewTex = new RenderTexture(InventoryPreviewWidth, InventoryPreviewHeight, InventoryPreviewDepth, RenderTextureFormat.ARGB32);
        inventoryPreviewTex.Create();

        inventoryPreviewStage = new GameObject("InventarioEscenario");
        inventoryPreviewStage.transform.position = new Vector3(InventoryStageX, InventoryStageY, InventoryStageZ);

        inventoryPreviewCam = new GameObject("InventarioCamara").AddComponent<Camera>();
        inventoryPreviewCam.transform.SetParent(inventoryPreviewStage.transform, false);
        inventoryPreviewCam.targetTexture = inventoryPreviewTex;
        inventoryPreviewCam.clearFlags = CameraClearFlags.SolidColor;
        inventoryPreviewCam.backgroundColor = InventoryBackdrop;
        inventoryPreviewCam.fieldOfView = InventoryPreviewFov;
        inventoryPreviewCam.nearClipPlane = InventoryPreviewNear;
        inventoryPreviewCam.farClipPlane = InventoryPreviewFar;

        CreateInventoryPointLight("InventarioLuzClave", InventoryKeyLightPos, InventoryKeyLightColor, InventoryKeyLightRange, InventoryKeyLightIntensity);
        CreateInventoryPointLight("InventarioLuzContra", InventoryRimLightPos, InventoryRimLightColor, InventoryRimLightRange, InventoryRimLightIntensity);

        InventoryPreviewRebuild(inventoryCivilTab);
        ApplyInventoryPreviewTransform();
    }

    void InventoryPreviewClose()
    {
        InventoryPreviewDestroy();
    }

    void InventoryPreviewDestroy()
    {
        if (inventoryPreviewCam != null) inventoryPreviewCam.targetTexture = null;
        if (inventoryPreviewStage != null) Destroy(inventoryPreviewStage);
        inventoryPreviewStage = null;
        inventoryPreviewCam = null;
        inventoryPreviewFigure = null;
        inventoryDragging = false;
        inventoryPreviewDirty = false;
        inventoryLastUpdateFrame = -1;
        inventoryLastRebuildFrame = -1;

        if (inventoryPreviewTex != null)
        {
            inventoryPreviewTex.Release();
            Destroy(inventoryPreviewTex);
            inventoryPreviewTex = null;
        }
    }

    void CreateInventoryPointLight(string name, Vector3 localPos, Color color, float range, float intensity)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(inventoryPreviewStage.transform, false);
        light.transform.localPosition = localPos;
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
    }

    void InventoryPreviewRebuild(bool civilTab)
    {
        if (inventoryPreviewFigure != null) Destroy(inventoryPreviewFigure.gameObject);
        inventoryPreviewFigure = null;
        inventoryBuiltCivilTab = civilTab;
        inventoryBuiltBareHands = inventoryPage == InventoryPage.Expression;

        if (inventoryPreviewStage == null) return;
        var look = guild?.PlayerLook;
        if (look == null) return;

        var root = new GameObject("InventarioFigura").transform;
        root.SetParent(inventoryPreviewStage.transform, false);
        root.localPosition = new Vector3(0f, InventoryFigureRootY, 0f);

        var skin = PaletteAt(SkinPalette, look.Get("skin_color"));
        var hair = PaletteAt(HairPalette, look.Get("hair_color"));
        var eyes = PaletteAt(EyePalette, look.Get("eye_color"));
        var gear = guild.PlayerGear;

        if (civilTab)
        {
            inventoryPreviewFigure = AdventurerFigure.CreateBoss(root, look, skin, hair, eyes, gear);
        }
        else
        {
            gear = ShownGear(gear, look.Female, guild.PlayerClass); // its weapons: guild.PlayerGear, below
            // Cloth and Leather armour have no 3D model yet; only equipped Plate slots enable their kit pieces.
            HeavyArmour.PieceFilter = piece =>
            {
                if (inventoryHideHelmet && HeavyArmour.IsHelmetPiece(piece)) return false;
                var slot = SlotForArmourPiece(piece);
                return slot.HasValue && IsPlateEquipped(gear, slot.Value);
            };
            // The 3D civil clothes show where no armour covers them (armour rules over civil clothes, author 2026-11-25).
            // A cloth chest piece is the mage tunic for now: it covers the civil top and, on a woman, the skirt (Cloth under Cloth
            // has no recipe yet); trousers, stockings and shoes show through its slits.
            var chestModel = AdventurerFigure.ModelOf(gear?.Armour[(int)GearSlot.Chest], look.Female, guild.PlayerClass);
            bool robe = chestModel == AdventurerFigure.ArmourModel.Robe;
            bool mageSkirt = chestModel == AdventurerFigure.ArmourModel.MageCommon;
            var civil = AdventurerFigure.CivilPieces(gear, look.Female, slot => !IsPlateEquipped(gear, slot)
                && HeavyArmour.CranePiece(gear.Armour[(int)slot], look.Female, guild.PlayerClass) == null
                && HeavyArmour.WarriorPieces(gear.Armour[(int)slot], look.Female, guild.PlayerClass).Length == 0
                && HeavyArmour.WitchPieces(gear.Armour[(int)slot], look.Female, guild.PlayerClass).Length == 0
                && HeavyArmour.ArcherPieces(gear.Armour[(int)slot], look.Female, guild.PlayerClass).Length == 0
                && HeavyArmour.MagePieces(gear.Armour[(int)slot], look.Female, guild.PlayerClass).Length == 0
                && !((robe || mageSkirt) && (slot == GearSlot.Chest || (look.Female && slot == GearSlot.Legs))));
            civil = CranePieces(gear, look.Female, guild.PlayerClass)
                .Concat(WarriorPieces(gear, look.Female, guild.PlayerClass))
                .Concat(WitchPieces(gear, look.Female, guild.PlayerClass))
                .Concat(ArcherPieces(gear, look.Female, guild.PlayerClass))
                .Concat(MagePieces(gear, look.Female, guild.PlayerClass))
                .Concat(civil).ToArray();
            if (robe) civil = civil.Append(HeavyArmour.RobePieceOf(gear.Armour[(int)GearSlot.Chest].Seed, look.Female)).ToArray();
            if (AdventurerFigure.SkirtUnderPlates(gear, look.Female) is string skirt) civil = civil.Append(skirt).ToArray();
            var hat = inventoryHideHelmet ? null : ClothHat(gear, look.Female, guild.PlayerClass);
            HeavyArmour.CivilPieces = hat != null ? civil.Append(HeavyArmour.HatPiece).ToArray() : civil;
            try
            {
                inventoryPreviewFigure = AdventurerFigure.CreatePlayer(root, Attire.Knight, look, skin, hair, eyes);
            }
            finally
            {
                HeavyArmour.PieceFilter = null;
                HeavyArmour.CivilPieces = null;
            }
            if (hat != null) inventoryPreviewFigure.Armour.DyeHat(hat);
            if (gear != null)
            {
                inventoryPreviewFigure.Armour.DyeCrane(gear.Armour, look.Female, guild.PlayerClass);
                inventoryPreviewFigure.Armour.DyeMage(gear.Armour, look.Female, guild.PlayerClass);
                if (robe) inventoryPreviewFigure.Armour.DyeRobe(gear.Armour[(int)GearSlot.Chest], look.Female);
                inventoryPreviewFigure.Armour.DyeArcher(gear.Armour, look.Female, guild.PlayerClass);
                inventoryPreviewFigure.Armour.DyePrints(gear.Armour, look.Female, guild.PlayerClass);
            }
            inventoryPreviewFigure.ShowBossAccessories(guild.PlayerGear);
            inventoryPreviewFigure.ShowBossHands(inventoryBuiltBareHands ? null : guild.PlayerGear?.MainHand?.Weapon,
                inventoryBuiltBareHands ? null : guild.PlayerGear?.OffHand?.Weapon);
        }

        inventoryPreviewFigure.transform.localRotation = Quaternion.Euler(0f, inventoryYaw, 0f);
    }

    static bool IsPlateEquipped(BossGear gear, GearSlot slot)
    {
        if (gear == null) return false;
        var item = gear.Armour[(int)slot];
        return item != null && item.Kind == GearKind.Armour && item.Weight == Armour.Plate;
    }

    internal static GearSlot? SlotForArmourPiece(string piece) => piece switch
    {
        "casco" or HeavyArmour.KnightHelm => GearSlot.Head,
        "peto_placas" or "peto_media_copa" or "peto_corse" or "jubon_armar" or "camisa" or "hombreras" or HeavyArmour.KnightTop or HeavyArmour.WarriorTop or HeavyArmour.WarriorShoulder => GearSlot.Chest,
        "coderas" or "brazales" or HeavyArmour.KnightGloves or HeavyArmour.WarriorBracers or HeavyArmour.WitchGloves or HeavyArmour.PilgrimGloves or HeavyArmour.CustodyGloves or HeavyArmour.ArcherBracers or HeavyArmour.ArcherBracers + HeavyArmour.ArcherHumanTag or HeavyArmour.ArcherUncommonBracers or HeavyArmour.ArcherRareBracers => GearSlot.Hands,
        "pantalon" or "faldar" or "faldon" or "faja" or "rodilleras" or "falda_tela" or "falda_larga" or HeavyArmour.KnightLegs or HeavyArmour.WarriorLegs => GearSlot.Legs,
        "grebas" or "medias" or HeavyArmour.KnightBoots or HeavyArmour.WarriorBoots or HeavyArmour.MageBoots or HeavyArmour.WitchBoots or HeavyArmour.PilgrimBoots or HeavyArmour.CustodyBoots or HeavyArmour.ArcherBoots or HeavyArmour.ArcherBoots + HeavyArmour.ArcherHumanTag or HeavyArmour.ArcherUncommonBoots or HeavyArmour.ArcherRareBoots => GearSlot.Feet,
        _ when HeavyArmour.IsMageTop(piece) || HeavyArmour.IsWitchTop(piece) || HeavyArmour.IsArcherTop(piece) => GearSlot.Chest,
        _ when HeavyArmour.IsWitchLegs(piece) || HeavyArmour.IsArcherLegs(piece) => GearSlot.Legs,
        _ when HeavyArmour.IsArcherHead(piece) => GearSlot.Head,
        _ => null,
    };

    void SetInventoryYawPreset(float presetDegrees)
    {
        inventoryYawTarget = inventoryYaw + Mathf.DeltaAngle(inventoryYaw, presetDegrees);
    }

    void InventoryPreviewUpdate()
    {
        if (Time.frameCount == inventoryLastUpdateFrame) return;
        inventoryLastUpdateFrame = Time.frameCount;

        float dt = Time.unscaledDeltaTime;
        float yawAlpha = 1f - Mathf.Exp(-InventoryYawEase * dt);
        inventoryYaw = Mathf.Lerp(inventoryYaw, inventoryYawTarget, yawAlpha);
        if (Mathf.Abs(inventoryYawTarget - inventoryYaw) < InventoryEaseSnapEps)
            inventoryYaw = inventoryYawTarget;

        inventoryZoomTarget = Mathf.Clamp01(inventoryZoomTarget);
        float zoomAlpha = 1f - Mathf.Exp(-InventoryZoomEase * dt);
        inventoryZoom = Mathf.Clamp01(Mathf.Lerp(inventoryZoom, inventoryZoomTarget, zoomAlpha));
        if (Mathf.Abs(inventoryZoomTarget - inventoryZoom) < InventoryEaseSnapEps)
            inventoryZoom = inventoryZoomTarget;

        ApplyInventoryPreviewTransform();
    }

    void ApplyInventoryPreviewTransform()
    {
        if (inventoryPreviewFigure != null)
            inventoryPreviewFigure.transform.localRotation = Quaternion.Euler(0f, inventoryYaw, 0f);

        if (inventoryPreviewCam == null) return;
        float h = inventoryPreviewFigure != null && inventoryPreviewFigure.Height > 0.1f
            ? inventoryPreviewFigure.Height
            : InventoryDefaultHeight;
        float k = Mathf.SmoothStep(0f, 1f, inventoryZoom);
        float aimY = h * Mathf.Lerp(InventoryBodyAimHeight, InventoryCloseAimHeight, k);
        float distance = Mathf.Lerp(InventoryBodyDistance, InventoryCloseDistance, k);
        inventoryPreviewCam.transform.localPosition = new Vector3(0f, aimY, distance);
        inventoryPreviewCam.transform.localRotation = Quaternion.LookRotation(Vector3.back);
    }

    GUIStyle inventoryPreviewButtonStyle;
    int inventoryPreviewButtonVersion = -1;

    // The theme's button with a smaller one-line label: the view buttons are narrow and "Espalda" wrapped to two lines.
    GUIStyle InventoryPreviewButtonStyle()
    {
        if (inventoryPreviewButtonStyle != null && inventoryPreviewButtonVersion == UiTheme.Version) return inventoryPreviewButtonStyle;
        inventoryPreviewButtonVersion = UiTheme.Version;
        inventoryPreviewButtonStyle = new GUIStyle(UiTheme.Button)
        {
            fontSize = Mathf.RoundToInt(12f * UiTheme.Scale),
            wordWrap = false,
            clipping = TextClipping.Clip,
            padding = new RectOffset(2, 2, 0, 0),
        };
        return inventoryPreviewButtonStyle;
    }

    void InventoryPreviewDraw(Rect rect)
    {
        EnsureBossMenuStyles();

        float s = UiTheme.Scale;
        float btnH = Mathf.Round(InventoryPreviewButtonHeight * s);
        float btnGap = Mathf.Round(InventoryPreviewButtonGap * s);
        float controlsGap = Mathf.Round(InventoryPreviewControlsGap * s);
        float controlsH = btnH + controlsGap;
        var imageRect = new Rect(rect.x, rect.y, rect.width, Mathf.Max(0f, rect.height - controlsH));
        var controlsRect = new Rect(rect.x, imageRect.yMax + controlsGap, rect.width, btnH);

        if (guild == null || guild.PlayerLook == null)
        {
            GUI.Box(imageRect, GUIContent.none, pauseBoxStyle);
            float pad = Mathf.Round(InventoryPreviewNotePadding * s);
            var noteRect = new Rect(imageRect.x + pad, imageRect.y + pad, Mathf.Max(0f, imageRect.width - pad * 2f), Mathf.Max(0f, imageRect.height - pad * 2f));
            GUI.Label(noteRect, "Todavía no creaste la apariencia del Jefe.", pauseBodyStyle);
            return;
        }

        if (inventoryPreviewStage == null) return;

        if ((inventoryPreviewDirty || inventoryBuiltCivilTab != PreviewCivil
                || inventoryBuiltBareHands != (inventoryPage == InventoryPage.Expression)) && Time.frameCount != inventoryLastRebuildFrame)
        {
            inventoryPreviewDirty = false;
            inventoryLastRebuildFrame = Time.frameCount;
            InventoryPreviewRebuild(PreviewCivil);
        }

        var evt = Event.current;
        if (evt != null)
        {
            if (evt.type == EventType.MouseDown && evt.button == 0 && imageRect.Contains(evt.mousePosition))
            {
                inventoryDragging = true;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && evt.button == 0 && (inventoryDragging || imageRect.Contains(evt.mousePosition)))
            {
                inventoryYawTarget -= evt.delta.x * InventoryDragDegreesPerPixel;
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && evt.button == 0 && inventoryDragging)
            {
                inventoryDragging = false;
            }
            else if (evt.type == EventType.ScrollWheel && imageRect.Contains(evt.mousePosition))
            {
                inventoryZoomTarget = Mathf.Clamp01(inventoryZoomTarget - evt.delta.y * InventoryZoomWheelStep);
                evt.Use();
            }
        }

        InventoryPreviewUpdate();

        DrawSolidRect(imageRect, InventoryBackdrop);
        if (inventoryPreviewTex != null)
            GUI.DrawTexture(imageRect, inventoryPreviewTex, // Expresividad's tall narrow view crops the sides instead of shrinking the figure
                inventoryPage == InventoryPage.Expression ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit);
        DrawRectOutline(imageRect, UiTheme.BorderColor, InventoryPreviewBorderWidth);

        bool canBind = guild?.PlayerLook != null && guild.PlayerLook.Female; // the binding is hers only (DECISIONES 2026-11-24)
        int count = InventoryYawPresetLabels.Length + (PreviewCivil ? 0 : 1) + (canBind ? 1 : 0);
        float totalGaps = btnGap * (count - 1);
        float btnW = count > 0 ? Mathf.Max(1f, (controlsRect.width - totalGaps) / count) : 0f;
        for (int i = 0; i < InventoryYawPresetLabels.Length; i++)
        {
            var r = new Rect(controlsRect.x + i * (btnW + btnGap), controlsRect.y, btnW, btnH);
            if (GUI.Button(r, InventoryYawPresetLabels[i], InventoryPreviewButtonStyle()))
                SetInventoryYawPreset(InventoryYawPresetAngles[i]);
        }

        if (!PreviewCivil)
        {
            var r = new Rect(controlsRect.x + InventoryYawPresetLabels.Length * (btnW + btnGap), controlsRect.y, btnW, btnH);
            var prevColor = GUI.contentColor;
            GUI.contentColor = !inventoryHideHelmet ? UiTheme.AccentColor : Color.white;
            if (GUI.Button(r, "Cabeza", InventoryPreviewButtonStyle()))
            {
                inventoryHideHelmet = !inventoryHideHelmet;
                InventoryPreviewRebuild(PreviewCivil);
                inventoryPreviewDirty = false;
                inventoryLastRebuildFrame = Time.frameCount;
            }
            GUI.contentColor = prevColor;
        }

        if (canBind)
        {
            var look = guild.PlayerLook;
            bool bound = look.Get(HumanBody.BindingLookId) == 1;
            var r = new Rect(controlsRect.x + (count - 1) * (btnW + btnGap), controlsRect.y, btnW, btnH);
            var prevColor = GUI.contentColor;
            GUI.contentColor = bound ? UiTheme.AccentColor : Color.white;
            if (GUI.Button(r, "Venda", InventoryPreviewButtonStyle()))
            {
                look.Set(HumanBody.BindingLookId, bound ? 0 : 1);
                InventoryPreviewRebuild(PreviewCivil);
                inventoryPreviewDirty = false;
                inventoryLastRebuildFrame = Time.frameCount;
                SpawnPlayerBody();
            }
            GUI.contentColor = prevColor;
        }
    }
}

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
    const int InventoryPreviewWidth = 1000;
    const int InventoryPreviewHeight = 900;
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

    static readonly Color InventoryBackdrop = new Color(0.045f, 0.085f, 0.235f, 1f);
    static readonly Vector3 InventoryKeyLightPos = new Vector3(1.5f, 2.3f, 2.2f);
    static readonly Color InventoryKeyLightColor = new Color(1f, 0.96f, 0.91f);
    static readonly Vector3 InventoryRimLightPos = new Vector3(-1.4f, 2.0f, -2.0f);
    static readonly Color InventoryRimLightColor = new Color(0.75f, 0.86f, 1f);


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
        previewPet = null;
        previewPetKind = GuildPetKind.None;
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
        var light = new GameObject(name, typeof(StageLight)).AddComponent<Light>();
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
            inventoryPreviewFigure = BuildBossCombatFigure(root, look, gear, inventoryHideHelmet, guild.PlayerClass);
            inventoryPreviewFigure.ShowBossHands(inventoryBuiltBareHands ? null : guild.PlayerGear?.MainHand?.Weapon,
                inventoryBuiltBareHands ? null : guild.PlayerGear?.OffHand?.Weapon,
                !inventoryBuiltBareHands && guild.PlayerGear?.OffHand is { IsTorch: true, Fuel: > 0f },
                combatStance: false);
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
        if (previewPet)
        {
            previewPet.transform.localRotation = Quaternion.Euler(0f, inventoryYaw, 0f);
            float half = Mathf.Max(previewPetBounds.extents.magnitude, 0.1f);
            float away = half / Mathf.Sin(InventoryPreviewFov * 0.5f * Mathf.Deg2Rad) * Mathf.Lerp(1f, 0.6f, inventoryZoom);
            inventoryPreviewCam.transform.localPosition = new Vector3(0f, previewPetBounds.center.y + away * 0.18f, away);
            inventoryPreviewCam.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.18f, -1f));
            return;
        }
        float h = inventoryPreviewFigure != null && inventoryPreviewFigure.Height > 0.1f
            ? inventoryPreviewFigure.Height
            : InventoryDefaultHeight;
        float k = Mathf.SmoothStep(0f, 1f, inventoryZoom);
        float aimY = h * Mathf.Lerp(InventoryBodyAimHeight, InventoryCloseAimHeight, k);
        float distance = Mathf.Lerp(InventoryBodyDistance, InventoryCloseDistance, k);
        inventoryPreviewCam.transform.localPosition = new Vector3(0f, aimY, distance);
        inventoryPreviewCam.transform.localRotation = Quaternion.LookRotation(Vector3.back);
    }

    public void ChooseArmourAtHome(bool shown)
    {
        guild.PlayerGear.ArmourAtHome = shown;
        RefreshPlayerClothes();
        Save();
    }

    // The live figure (or the pet of the page) filling rect: drag to turn, wheel to come closer. buttons: what it can show, below.
    void InventoryPreviewDraw(Rect rect, bool buttons = true)
    {
        bool homeChoice = buttons && !PreviewCivil && !inventoryHost && guild?.PlayerGear != null; // the armour in the guild: shown or not
        float btnH = HudKit.Px(25f), gap = HudKit.Px(6f);
        var image = rect;
        if (buttons) image.height = Mathf.Max(0f, image.height - (btnH + gap) * (homeChoice ? 2f : 1f));

        DrawSolidRect(image, InventoryBackdrop);
        if (guild == null || guild.PlayerLook == null)
        {
            HudKit.Text(image, Loc.T("Todavía no creaste la apariencia del Jefe", "You have not created the Boss's looks yet"), 14f, HudKit.Dim, anchor: TextAnchor.MiddleCenter, wrap: true);
            return;
        }
        if (inventoryPreviewStage == null) return;

        if ((inventoryPreviewDirty || inventoryBuiltCivilTab != PreviewCivil
                || inventoryBuiltBareHands != (inventoryPage == InventoryPage.Expression)) && Time.frameCount != inventoryLastRebuildFrame)
            RebuildInventoryPreviewNow();

        var evt = Event.current;
        if (evt.type == EventType.MouseDown && evt.button == 0 && image.Contains(evt.mousePosition))
        {
            inventoryDragging = true;
            evt.Use();
        }
        else if (evt.type == EventType.MouseDrag && evt.button == 0 && inventoryDragging)
        {
            inventoryYawTarget -= evt.delta.x * InventoryDragDegreesPerPixel;
            evt.Use();
        }
        else if (evt.type == EventType.MouseUp && evt.button == 0) inventoryDragging = false;
        else if (evt.type == EventType.ScrollWheel && image.Contains(evt.mousePosition))
        {
            inventoryZoomTarget = Mathf.Clamp01(inventoryZoomTarget - evt.delta.y * InventoryZoomWheelStep);
            evt.Use();
        }

        InventoryPreviewUpdate();
        if (inventoryPreviewTex != null) GUI.DrawTexture(image, inventoryPreviewTex, ScaleMode.ScaleAndCrop);
        HudKit.Outline(image, new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, 0.35f));
        if (!buttons) return;

        var look = guild.PlayerLook;
        bool canBind = look.Female, bound = look.Get(HumanBody.BindingLookId) == 1; // the binding is hers only (DECISIONES 2026-11-24)
        int count = 2 + (PreviewCivil ? 0 : 1) + (canBind ? 1 : 0);
        float w = (image.width - gap * (count - 1)) / count;
        var r = new Rect(image.x, image.yMax + gap, w, btnH);
        if (HudKit.Button(r, Loc.T("Frente", "Front"), HudKit.Look.Dark, size: 12.5f)) SetInventoryYawPreset(0f);
        r.x += w + gap;
        if (HudKit.Button(r, Loc.T("Espalda", "Back"), HudKit.Look.Dark, size: 12.5f)) SetInventoryYawPreset(180f);
        if (!PreviewCivil)
        {
            r.x += w + gap;
            if (HudKit.Button(r, Loc.T("Casco", "Helmet"), inventoryHideHelmet ? HudKit.Look.Dark : HudKit.Look.Gold, size: 12.5f))
            {
                inventoryHideHelmet = !inventoryHideHelmet;
                RebuildInventoryPreviewNow();
            }
        }
        if (canBind)
        {
            r.x += w + gap;
            if (HudKit.Button(r, Loc.T("Venda", "Binding"), bound ? HudKit.Look.Gold : HudKit.Look.Dark, size: 12.5f))
            {
                look.Set(HumanBody.BindingLookId, bound ? 0 : 1);
                RebuildInventoryPreviewNow();
                SpawnPlayerBody();
            }
        }
        if (homeChoice)
        {
            var gear = guild.PlayerGear;
            if (HudKit.Button(new Rect(image.x, r.yMax + gap, image.width, btnH),
                    gear.ArmourAtHome ? Loc.T("En el gremio: con armadura", "In the guild: armour") : Loc.T("En el gremio: de civil", "In the guild: civil clothes"), HudKit.Look.Dark, size: 12.5f))
                ChooseArmourAtHome(!gear.ArmourAtHome);
        }
    }

    void RebuildInventoryPreviewNow()
    {
        inventoryPreviewDirty = false;
        inventoryLastRebuildFrame = Time.frameCount;
        InventoryPreviewRebuild(PreviewCivil);
    }

    // ---- The pet of the "Mascota" page, on the figure's stage ----

    GameObject previewPet;
    GuildPetKind previewPetKind;
    Bounds previewPetBounds;

    // None: the figure is back.
    void ShowPreviewPet(GuildPetKind kind)
    {
        if (inventoryPreviewStage == null) return;
        if (kind != previewPetKind)
        {
            if (previewPet) Destroy(previewPet);
            previewPet = null;
            previewPetKind = kind;
            if (kind != GuildPetKind.None)
            {
                previewPet = BlenderPropLoader.Instantiate(PetModel(kind), "InventarioMascota");
                if (previewPet)
                {
                    previewPet.transform.SetParent(inventoryPreviewStage.transform, false);
                    previewPet.transform.localPosition = Vector3.zero;
                    previewPetBounds = new Bounds(new Vector3(0f, 0.3f, 0f), Vector3.one * 0.6f);
                    bool first = true;
                    foreach (var part in previewPet.GetComponentsInChildren<Renderer>())
                    {
                        var b = new Bounds(part.bounds.center - inventoryPreviewStage.transform.position, part.bounds.size);
                        if (first) previewPetBounds = b; else previewPetBounds.Encapsulate(b);
                        first = false;
                    }
                }
            }
        }
        if (inventoryPreviewFigure != null && inventoryPreviewFigure.gameObject.activeSelf != (kind == GuildPetKind.None))
            inventoryPreviewFigure.gameObject.SetActive(kind == GuildPetKind.None);
    }
}

// On the lights of the little stages (inventory, thumbnails, portraits): the hall's lamps grow brighter at night, these do not.
public class StageLight : MonoBehaviour { }

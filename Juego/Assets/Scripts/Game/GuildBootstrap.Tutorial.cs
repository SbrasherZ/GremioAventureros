using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Boss onboarding tutorial led by the kingdom's advisor: visual-novel dialogue box with a live VRoid bust portrait,
// non-blocking action hints for steps 2 to 4, starting gold handoff in step 5, and a skip option with confirmation.
public partial class GuildBootstrap
{
    // Off-screen stage well clear of the creator (x = 0) and inventory preview (x = 60).
    const float TutorialPortraitStageX = 120f;
    const float TutorialPortraitStageY = 1000f;
    const float TutorialPortraitStageZ = 0f;
    const int TutorialPortraitTexSize = 512;
    const int TutorialPortraitTexDepth = 24;
    const float TutorialPortraitFov = 24f;
    const float TutorialPortraitNear = 0.05f;
    const float TutorialPortraitFar = 12f;
    const float TutorialPortraitYawDeg = 14f;
    const float TutorialPortraitCamDist = 0.98f;
    const float TutorialPortraitAimBelowEyes = 0.045f;
    const string TutorialBowMaterialPrefix = "uniforme_mono";
    const float TutorialPortraitCamLift = 0.02f;
    const float TutorialPortraitAimChestToHead = 0.72f;
    const float TutorialPortraitFallbackAimY = 1.50f;
    const float TutorialPortraitKeyRange = 8f;
    const float TutorialPortraitKeyIntensity = 10f;
    const float TutorialPortraitRimRange = 8f;
    const float TutorialPortraitRimIntensity = 5f;

    static readonly Color TutorialPortraitBackdrop = new Color(0.08f, 0.11f, 0.17f, 1f);
    static readonly Vector3 TutorialPortraitKeyPos = new Vector3(0.95f, 1.95f, 1.75f);
    static readonly Color TutorialPortraitKeyColor = new Color(1f, 0.96f, 0.91f);
    static readonly Vector3 TutorialPortraitRimPos = new Vector3(-1.05f, 1.85f, -1.10f);
    static readonly Color TutorialPortraitRimColor = new Color(0.75f, 0.86f, 1f);

    // Visual-novel dialogue box and non-blocking hint layout (scaled by UiTheme.Scale).
    const float TutorialBoxWidth = 920f;
    const float TutorialBoxHeight = 224f;
    const float TutorialBoxBottomMargin = 24f;
    const float TutorialBoxPad = 14f;
    const float TutorialPortraitDisplaySize = 188f;
    const float TutorialPortraitGap = 16f;
    const float TutorialButtonHeight = 36f;
    const float TutorialNextButtonWidth = 178f;
    const float TutorialSkipButtonWidth = 148f;
    const float TutorialHintTop = 92f;
    const float TutorialHintWidth = 660f;
    const float TutorialHintHeight = 88f;
    const float TutorialMarkerWidth = 244f;
    const float TutorialMarkerHeight = 44f;
    const float TutorialBossChairMarkerHeight = 1.55f;
    const float TutorialSkipModalWidth = 520f;
    const float TutorialSkipModalHeight = 210f;
    const float TutorialPortraitBorderWidth = 1f;
    const int TutorialTotalSteps = 6;

    // Test switch: set by GuildSceneFixture so existing PlayMode tests boot and verify class without advisor dialogue blocking them.
    public static bool SkipTutorialForTest;
    public static bool FurnishedStartForTest; // a new hall with its counter, board and desk in place, as guilds founded before 0.2.6

    bool tutorialDialogueOpen;
    bool tutorialSkipConfirm;
    int tutorialLineIndex;
    KingdomId tutorialPortraitKingdom = (KingdomId)(-1);

    GameObject tutorialPortraitStage;
    Camera tutorialPortraitCam;
    RenderTexture tutorialPortraitTex;
    HumanBody tutorialPortraitBody;

    GUIStyle tutorialNameStyle, tutorialBodyStyle, tutorialHintAccentStyle, tutorialHintBodyStyle, tutorialMarkerStyle, tutorialStepStyle;
    int tutorialStylesVersion = -1;

    public bool BossTutorialActive => guild != null && !AdventurerMode && guild.Tutorial.IsActive;
    public bool TutorialDialogueShown => TutorialDialogueVisible || tutorialSkipConfirm;

    bool TutorialOverlaysClear =>
        !showMainMenu && !showCreator && !showKingdomMenu && !showPause
        && !showClassMenu && !showBossMenu && !showStorageMenu && !showShowcaseMenu && !showInventoryMenu
        && openShop == null && !showContractsMenu && !counterMode
        && !showPartyNote && !showPlotNote && !showTradeNote && !MapOpen && !ReturnSummaryOpen && !chatOpen;

    bool TutorialDialogueVisible => BossTutorialActive && tutorialDialogueOpen && TutorialOverlaysClear;

    void ResetTutorialState(bool startActive)
    {
        tutorialSkipConfirm = false;
        tutorialLineIndex = 0;
        tutorialDialogueOpen = startActive;
        if (!startActive) DestroyTutorialPortrait();
    }

    void SyncTutorialAfterLoad()
    {
        tutorialSkipConfirm = false;
        tutorialLineIndex = 0;
        if (!BossTutorialActive)
        {
            tutorialDialogueOpen = false;
            DestroyTutorialPortrait();
            return;
        }
        // If a save already verified the class while still tagged at ClassCrystal, catch up to BossDesk.
        if (guild.Tutorial.Step == TutorialStep.ClassCrystal && !guild.ClassPending)
            guild.AdvanceTutorial(TutorialEvent.ClassVerified);

        var step = guild.Tutorial.Step;
        tutorialDialogueOpen = step == TutorialStep.Welcome
            || step == TutorialStep.BossDesk
            || (step == TutorialStep.BuildMode && !guild.Tutorial.BuildModeOpened)
            || step == TutorialStep.StartingGold
            || step == TutorialStep.NpcTutorial;
    }

    // ---- Step triggers from gameplay hooks ----------------------------------------------------------------------------

    void NotifyTutorialClassVerified()
    {
        if (!BossTutorialActive || guild.Tutorial.Step != TutorialStep.ClassCrystal) return;
        if (!guild.AdvanceTutorial(TutorialEvent.ClassVerified)) return;
        tutorialLineIndex = 0;
        tutorialDialogueOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void NotifyTutorialBossDeskOpened()
    {
        if (!BossTutorialActive || guild.Tutorial.Step != TutorialStep.BossDesk) return;
        if (!guild.AdvanceTutorial(TutorialEvent.BossDeskOpened)) return;
        // Dialogue opens automatically once the Boss closes the office menu (TutorialOverlaysClear).
        tutorialLineIndex = 0;
        tutorialDialogueOpen = true;
        Save();
    }

    void NotifyTutorialBuildModeChanged(bool active)
    {
        if (!BossTutorialActive || guild.Tutorial.Step != TutorialStep.BuildMode) return;
        var ev = active ? TutorialEvent.BuildModeOpened : TutorialEvent.BuildModeClosed;
        if (!guild.AdvanceTutorial(ev)) return;
        if (guild.Tutorial.Step == TutorialStep.StartingGold)
        {
            tutorialLineIndex = 0;
            tutorialDialogueOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Save();
        }
    }

    void OpenTutorialSkipConfirmFromPause()
    {
        if (!BossTutorialActive) return;
        ClosePauseMenu();
        tutorialSkipConfirm = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void FinishTutorialBySkip()
    {
        if (guild == null) return;
        bool grantedGold = !guild.Tutorial.GoldGranted;
        guild.SkipTutorial();
        tutorialSkipConfirm = false;
        tutorialDialogueOpen = false;
        tutorialLineIndex = 0;
        DestroyTutorialPortrait();
        if (grantedGold)
        {
            Log($"La Corona entregó {Currency.Format(Guild.StartingCopper)} como capital inicial del gremio", LogTab.Town);
            ShowFloatingNote($"Tutorial saltado. Recibiste {Currency.Format(Guild.StartingCopper)} y " + (guild.StreamerMode ? "tus viewers ya pueden entrar con !unirse." : "los aventureros ya empiezan a llegar."));
        }
        BeginStaggeredArrivals();
        if (TutorialOverlaysClear)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
        Save();
    }

    void AdvanceTutorialDialogue()
    {
        if (!BossTutorialActive) return;
        string[] lines = TutorialLinesFor(guild.Tutorial.Step);
        if (tutorialLineIndex + 1 < lines.Length)
        {
            tutorialLineIndex++;
            return;
        }

        switch (guild.Tutorial.Step)
        {
            case TutorialStep.Welcome:
                guild.AdvanceTutorial(TutorialEvent.WelcomeCompleted);
                tutorialDialogueOpen = false;
                tutorialLineIndex = 0;
                RestoreGameplayCursorAfterTutorialDialogue();
                Save();
                break;

            case TutorialStep.BossDesk:
            case TutorialStep.BuildMode:
                // Collapse the explanation box into the small non-blocking hint while the player performs the action.
                tutorialDialogueOpen = false;
                tutorialLineIndex = 0;
                RestoreGameplayCursorAfterTutorialDialogue();
                break;

            case TutorialStep.StartingGold:
                bool grantedNow = !guild.Tutorial.GoldGranted;
                if (guild.AdvanceTutorial(TutorialEvent.GoldHandedOver))
                {
                    if (grantedNow)
                    {
                        Log($"La Corona entregó {Currency.Format(Guild.StartingCopper)} como capital inicial del gremio", LogTab.Town);
                        ShowFloatingNote($"Recibiste 5 de plata ({Currency.Format(Guild.StartingCopper)}) para la caja del gremio.");
                    }
                    BeginStaggeredArrivals();
                    tutorialLineIndex = 0;
                    tutorialDialogueOpen = true;
                    Save();
                }
                break;

            case TutorialStep.NpcTutorial:
                guild.AdvanceTutorial(TutorialEvent.NpcTutorialCompleted);
                tutorialDialogueOpen = false;
                tutorialLineIndex = 0;
                DestroyTutorialPortrait();
                RestoreGameplayCursorAfterTutorialDialogue();
                Save();
                break;
        }
    }

    void RestoreGameplayCursorAfterTutorialDialogue()
    {
        if (!TutorialOverlaysClear) return;
        Cursor.lockState = CursorLockMode.Locked; // locked already hides it; menus only unlock
    }

    // ---- Input handling ----------------------------------------------------------------------------------------------

    bool TutorialDialogueOpen(Keyboard keyboard)
    {
        if (tutorialSkipConfirm)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                tutorialSkipConfirm = false;
                if (!TutorialDialogueVisible) RestoreGameplayCursorAfterTutorialDialogue();
            }
            return true;
        }

        if (!TutorialDialogueVisible)
        {
            if (tutorialPortraitCam != null && tutorialPortraitCam.enabled)
                tutorialPortraitCam.enabled = false;
            return false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            OpenPauseMenu();
            return true;
        }
        if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            AdvanceTutorialDialogue();
            return true;
        }
        return true;
    }

    // ---- Portrait RenderTexture stage --------------------------------------------------------------------------------

    void EnsureTutorialPortrait()
    {
        if (guild == null) return;
        if (tutorialPortraitStage != null && tutorialPortraitTex != null && tutorialPortraitKingdom == guild.Kingdom)
        {
            if (tutorialPortraitCam != null && !tutorialPortraitCam.enabled)
                tutorialPortraitCam.enabled = true;
            return;
        }

        DestroyTutorialPortrait();
        tutorialPortraitKingdom = guild.Kingdom;
        var profile = KingdomAdvisors.For(guild.Kingdom);

        tutorialPortraitTex = new RenderTexture(TutorialPortraitTexSize, TutorialPortraitTexSize, TutorialPortraitTexDepth, RenderTextureFormat.ARGB32);
        tutorialPortraitTex.Create();

        tutorialPortraitStage = new GameObject("TutorialRetratoEscenario");
        tutorialPortraitStage.transform.position = new Vector3(TutorialPortraitStageX, TutorialPortraitStageY, TutorialPortraitStageZ);

        tutorialPortraitCam = new GameObject("TutorialRetratoCamara").AddComponent<Camera>();
        tutorialPortraitCam.transform.SetParent(tutorialPortraitStage.transform, false);
        tutorialPortraitCam.targetTexture = tutorialPortraitTex;
        tutorialPortraitCam.clearFlags = CameraClearFlags.SolidColor;
        tutorialPortraitCam.backgroundColor = TutorialPortraitBackdrop;
        tutorialPortraitCam.fieldOfView = TutorialPortraitFov;
        tutorialPortraitCam.nearClipPlane = TutorialPortraitNear;
        tutorialPortraitCam.farClipPlane = TutorialPortraitFar;

        CreateTutorialPortraitLight("TutorialLuzClave", TutorialPortraitKeyPos, TutorialPortraitKeyColor, TutorialPortraitKeyRange, TutorialPortraitKeyIntensity);
        CreateTutorialPortraitLight("TutorialLuzContra", TutorialPortraitRimPos, TutorialPortraitRimColor, TutorialPortraitRimRange, TutorialPortraitRimIntensity);

        tutorialPortraitBody = HumanBody.Create(tutorialPortraitStage.transform, profile.Female);
        tutorialPortraitBody.Apply(profile.BuildLook(), profile.Skin, profile.Hair, profile.Eyes);
        tutorialPortraitBody.SetHair(profile.HairStyle);
        tutorialPortraitBody.SetAccessories(null);
        tutorialPortraitBody.SetFaceMood(FaceMoods.IndexOf(profile.FaceMoodId));

        var outfitPieces = profile.OutfitPieces();
        if (outfitPieces != null && outfitPieces.Length > 0)
        {
            var outfit = HeavyArmour.Equip(tutorialPortraitBody, 0, outfitPieces, kit: false);
            outfit.SetClothActive(false);
            HideTutorialBow();
        }

        if (profile.HasGlasses)
            GlassesAccessory.Attach(tutorialPortraitBody, profile.GlassesFrameColor, profile.GlassesLensTint);

        // Lower arms from T-pose (as in the character creator) and give a slight 3/4 turn toward the dialogue text.
        var rightArm = tutorialPortraitBody.Bone("RightUpperArm");
        var leftArm = tutorialPortraitBody.Bone("LeftUpperArm");
        if (rightArm != null) rightArm.rotation = Quaternion.AngleAxis(-CreatorArmDropDegrees, Vector3.forward) * rightArm.rotation;
        if (leftArm != null) leftArm.rotation = Quaternion.AngleAxis(CreatorArmDropDegrees, Vector3.forward) * leftArm.rotation;

        float aimY = TutorialPortraitFallbackAimY;
        var headBone = tutorialPortraitBody.Bone("Head");
        var chestBone = tutorialPortraitBody.Bone("UpperChest") ?? tutorialPortraitBody.Bone("Chest");
        if (headBone != null && chestBone != null)
        {
            float headLocalY = headBone.position.y - tutorialPortraitStage.transform.position.y;
            float chestLocalY = chestBone.position.y - tutorialPortraitStage.transform.position.y;
            aimY = Mathf.Lerp(chestLocalY, headLocalY, TutorialPortraitAimChestToHead);
        }
        else if (headBone != null)
        {
            aimY = headBone.position.y - tutorialPortraitStage.transform.position.y;
        }

        var eyeBone = tutorialPortraitBody.Bone("LeftEye");
        if (eyeBone != null) // the whole head fits when the eyes sit just above the middle of the picture
            aimY = eyeBone.position.y - tutorialPortraitStage.transform.position.y - TutorialPortraitAimBelowEyes;

        tutorialPortraitBody.transform.localRotation = Quaternion.Euler(0f, TutorialPortraitYawDeg, 0f);
        Vector3 camLocalPos = new Vector3(0f, aimY + TutorialPortraitCamLift, TutorialPortraitCamDist);
        Vector3 lookTarget = new Vector3(0f, aimY, 0f);
        tutorialPortraitCam.transform.localPosition = camLocalPos;
        tutorialPortraitCam.transform.localRotation = Quaternion.LookRotation(lookTarget - camLocalPos, Vector3.up);
    }

    readonly System.Collections.Generic.List<Material> tutorialPortraitMaterials = new System.Collections.Generic.List<Material>();

    // The author wants her without the school bow: its material slot is swapped for the invisible one, on this body only.
    void HideTutorialBow()
    {
        var invisible = new Material(Resources.Load<Shader>("Personajes/EmptySlot")) { name = "EmptySlot" };
        tutorialPortraitMaterials.Add(invisible);
        foreach (var smr in tutorialPortraitBody.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mats = smr.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].name.StartsWith(TutorialBowMaterialPrefix, System.StringComparison.OrdinalIgnoreCase)) continue;
                mats[i] = invisible;
                changed = true;
            }
            if (changed) smr.sharedMaterials = mats;
        }
    }

    void CreateTutorialPortraitLight(string lightName, Vector3 localPos, Color color, float range, float intensity)
    {
        var light = new GameObject(lightName).AddComponent<Light>();
        light.transform.SetParent(tutorialPortraitStage.transform, false);
        light.transform.localPosition = localPos;
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
    }

    void DestroyTutorialPortrait()
    {
        if (tutorialPortraitCam != null)
        {
            tutorialPortraitCam.enabled = false;
            tutorialPortraitCam.targetTexture = null;
            tutorialPortraitCam = null;
        }
        if (tutorialPortraitStage != null)
        {
            Destroy(tutorialPortraitStage);
            tutorialPortraitStage = null;
        }
        tutorialPortraitBody = null;
        foreach (var material in tutorialPortraitMaterials) if (material) Destroy(material);
        tutorialPortraitMaterials.Clear();
        tutorialPortraitKingdom = (KingdomId)(-1);

        if (tutorialPortraitTex != null)
        {
            tutorialPortraitTex.Release();
            Destroy(tutorialPortraitTex);
            tutorialPortraitTex = null;
        }
    }

    // ---- Dialogue text (lore from docs/MUNDO.md, Spanish with Argentine voseo) ---------------------------------------

    string[] TutorialLinesFor(TutorialStep step)
    {
        var profile = KingdomAdvisors.For(guild.Kingdom);
        string guildName = string.IsNullOrWhiteSpace(guild?.Name) ? Guild.DefaultGuildName : guild.Name;
        string realmPhrase = guild != null && Kingdoms.IsPlayable(guild.Kingdom)
            ? $"en {Kingdoms.Of(guild.Kingdom).Name}"
            : "en estas tierras";

        switch (step)
        {
            case TutorialStep.Welcome:
                return new[]
                {
                    $"Te doy la bienvenida a Ervalia. Soy {profile.Name}, {profile.RoleTitle.ToLowerInvariant()} {realmPhrase}. Acabas de cruzar el círculo de invocación desde otro mundo.",
                    $"Tu nuevo salón de «{guildName}» empieza completamente vacío. Antes de que los aventureros puedan tomar misiones o formar grupos, debes colocar los muebles esenciales desde B → Funcionales (son gratis): 1) Tablón de Contratos (apúntalo a una pared para colgarlo), 2) Mostrador de Misiones (mira las franjas de vista previa de filas), 3) Estantería de Almacén, 4) Cristal de Vocación, 5) Escritorio con Sillón del Jefe y 6) Altar de Purificación.",
                    "Además, recuerda colocar también el Mostrador de Tienda desde B → Funcionales cuando quieras vender equipo, recursos y parcelas. Hasta que no coloques el Tablón en la pared y el Mostrador de Misiones, los aventureros esperarán en el salón sin tomar contratos.",
                };

            case TutorialStep.BossDesk:
                return new[]
                {
                    "Perfecto: ya tienes tu clase y tu primera arma guardada en el inventario (Tab). Ahora te muestro dónde se gobierna el gremio.",
                    "En tu oficina están el escritorio y el Sillón del Jefe: desde ahí revisas a tus aventureros, la caja, los impuestos del reino, las parcelas y en la pestaña «Pueblo» mejoras las Murallas del Pueblo (Nv 0–5) para defender el portón ante invasiones. Siéntate en el sillón con E y, sentado, aprieta E otra vez para abrir la Oficina del Jefe.",
                };

            case TutorialStep.BuildMode:
                return new[]
                {
                    "Sin el Tablón de Contratos colgado en una pared y el Mostrador de Misiones en el salón, los aventureros NO pueden ver encargos ni pedir permiso. Coloca primero ambos (gratis en B → Funcionales) y luego el Mostrador de Tienda para vender equipo, recursos y parcelas.",
                    "Más adelante podrás colocar estaciones 3D interactivas con E: Yunque Rúnico (Forja F9), Fogón de Cocina (Oficios y Taberna F5), Podio de Subastas (F7), Maniquí de Exhibición (+15% valor en 3D), Bóveda del Tesoro y Muñeco de Entrenamiento (+15 EXP/día). Aprieta B para construir y H para ver la guía rápida de muebles.",
                };

            case TutorialStep.StartingGold:
                return new[]
                {
                    $"Ya conoces tu oficina y cómo amueblar el salón. Solo te falta el fondo inicial para poner en marcha «{guildName}».",
                    $"La Corona me encargó entregarte 5 de plata ({Currency.Format(Guild.StartingCopper)}) para la caja del gremio. Administralos bien: sirven para mejoras, recepcionistas y lo que les compres a los aventureros. Tus cosas las pagas con tu propia plata, que ves en el inventario (Tab).",
                    "Cuida tu Hambre y Sed (barras sobre la EXP): la sed baja tu estamina y el hambre tu fuerza y maná. El pan solo sacia; en Cocina (F5) preparas platos con buffs. Al terminar mazmorras obtendrás Fragmentos de Núcleo (junta 3 para fusionar 1 Núcleo en el Altar de Purificación con Sellos Purificadores).",
                };

            case TutorialStep.NpcTutorial when guild != null && guild.StreamerMode: // author, 2026-12-03: the streamer's own step 6
                return new[]
                {
                    "¡Escucha! El círculo se activó, pero este gremio no se llena con desconocidos: se llena con la gente de tu mundo que te está mirando.",
                    "Conecta tu canal en Pausa → Opciones → Twitch o Kick. Ellos entran escribiendo !unirse y una clase, por ejemplo «!unirse guerrero».",
                    "Aprieta F4 para mostrarles los comandos. Lo que el gremio les responde sale en el panel de abajo a la izquierda.",
                    "¿Pocos viewers? Ven al círculo de invocación y aprieta E para traer un reencarnado. Las mesas y el rango del gremio dan más lugar.",
                    "Para las mazmorras arman grupo frente al mostrador y esperan tu permiso (E). Si tú quieres salir a combatir o talar (los árboles del pueblo no se talan), elige encargo o mazmorra en el tablón o con O y cruza el portón con el hacha del Mostrador de Tienda en tu mochila. Al completar una mazmorra puedes seguir buscando cofres/llaves y pulsar L para salir.",
                    "Atajos clave para el stream: F1 Guía rápida · F3 Licencias, Invasiones de 2 Fases y Mascotas por Tier · F5 Cocina, Oficios y Taberna Viva · F6 Overlay Hype · F7 Subastas (!pujar) y Torneos (!torneo) · F8 Placa PNG · F9 Forja Rúnica. ¡Éxitos, Jefe!",
                };

            case TutorialStep.NpcTutorial:
                return new[]
                {
                    "¡Escucha! El círculo se activó y ya están llegando los primeros aventureros. Cada uno verificará su clase en el cristal y después pasará por el tablón de contratos.",
                    "Los encargos simples los toman solos, pero para las mazmorras arman grupo frente al mostrador y esperan tu permiso: acércate al mostrador y aprieta E para aprobar o rechazar.",
                    "Si quieres salir en persona a combatir, minar o talar (los árboles del pueblo no se talan), elige una mazmorra o encargo en el tablón o con la tecla O y cruza el portón; el hacha y otros utensilios se compran en el Mostrador de Tienda y basta llevarlos en la mochila. Al completar la mazmorra pulsa L cuando quieras salir.",
                    "Atajos clave: F1 Guía rápida · F3 Licencias, Invasiones de 2 Fases y Mascotas por Tier · F5 Cocina, Oficios y Taberna Viva · F7 Subastas y Torneos · F9 Forja Rúnica · F10 Títulos y Vías · F11 Eventos del Mundo. ¡Éxitos con tu gremio, Jefe!",
                };

            default:
                return System.Array.Empty<string>();
        }
    }

    string TutorialNextButtonLabel(TutorialStep step, bool lastLine)
    {
        if (!lastLine) return "Siguiente";
        return step switch
        {
            TutorialStep.Welcome => "Ir al cristal",
            TutorialStep.BossDesk => "Entendido",
            TutorialStep.BuildMode => "Entendido",
            TutorialStep.StartingGold => "Recibir 5 de plata",
            TutorialStep.NpcTutorial => "Empezar",
            _ => "Siguiente",
        };
    }

    static int TutorialStepNumber(TutorialStep step) => Mathf.Clamp((int)step + 1, 1, TutorialTotalSteps);

    // ---- Drawing -----------------------------------------------------------------------------------------------------

    void EnsureTutorialStyles()
    {
        if (tutorialNameStyle != null && tutorialStylesVersion == UiTheme.Version) return;
        tutorialStylesVersion = UiTheme.Version;
        float s = UiTheme.Scale;

        tutorialNameStyle = new GUIStyle(UiTheme.WindowTitle)
        {
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            fontSize = Mathf.RoundToInt(20f * s),
        };
        tutorialBodyStyle = new GUIStyle(UiTheme.WindowText)
        {
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            fontSize = Mathf.RoundToInt(17f * s),
        };
        tutorialStepStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            alignment = TextAnchor.MiddleRight,
            wordWrap = false,
        };
        tutorialHintAccentStyle = new GUIStyle(UiTheme.WindowText)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
        };
        SetInventoryStyleTextColor(tutorialHintAccentStyle, UiTheme.AccentColor);
        tutorialHintBodyStyle = new GUIStyle(UiTheme.WindowText)
        {
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
        };
        tutorialMarkerStyle = new GUIStyle(UiTheme.WindowText)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
        };
    }

    void DrawBossTutorial()
    {
        if (!BossTutorialActive && !tutorialSkipConfirm) return;
        if (showPause || showMainMenu || showCreator || showKingdomMenu) return;

        EnsureTutorialStyles();

        if (tutorialSkipConfirm)
        {
            DrawTutorialSkipConfirm();
            return;
        }

        if (TutorialDialogueVisible)
        {
            DrawTutorialDialogueBox();
            return;
        }

        if (TutorialOverlaysClear && guild.Tutorial.RequiresPlayerAction)
            DrawTutorialActionHint();
    }

    void DrawTutorialDialogueBox()
    {
        EnsureTutorialPortrait();

        float s = UiTheme.Scale;
        float w = Mathf.Min(TutorialBoxWidth * s, Screen.width - 32f);
        float h = Mathf.Round(TutorialBoxHeight * s);
        float pad = Mathf.Round(TutorialBoxPad * s);
        float gap = Mathf.Round(TutorialPortraitGap * s);
        float portraitSize = Mathf.Min(Mathf.Round(TutorialPortraitDisplaySize * s), h - pad * 2f);
        float btnH = Mathf.Round(TutorialButtonHeight * s);
        float nextW = Mathf.Round(TutorialNextButtonWidth * s);
        float skipW = Mathf.Round(TutorialSkipButtonWidth * s);

        var box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - Mathf.Round(TutorialBoxBottomMargin * s), w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window); // twice for crisp dialogue contrast over the 3D hall
        UiTheme.Corners(box);

        var portraitRect = new Rect(box.x + pad, box.y + Mathf.Round((h - portraitSize) * 0.5f), portraitSize, portraitSize);
        DrawSolidRect(portraitRect, TutorialPortraitBackdrop);
        if (tutorialPortraitTex != null)
            GUI.DrawTexture(portraitRect, tutorialPortraitTex, ScaleMode.ScaleToFit);
        DrawRectOutline(portraitRect, UiTheme.BorderColor, TutorialPortraitBorderWidth);

        float textX = portraitRect.xMax + gap;
        float textW = box.xMax - pad - textX;
        var profile = KingdomAdvisors.For(guild.Kingdom);
        var step = guild.Tutorial.Step;
        string[] lines = TutorialLinesFor(step);
        int clampedIndex = lines.Length > 0 ? Mathf.Clamp(tutorialLineIndex, 0, lines.Length - 1) : 0;
        string bodyText = lines.Length > 0 ? lines[clampedIndex] : "";

        float headerH = Mathf.Round(30f * s);
        float headerRightW = skipW + Mathf.Round(86f * s);
        UiTheme.FitLabel(new Rect(textX, box.y + pad, Mathf.Max(80f, textW - headerRightW), headerH),
            $"[ {profile.Name} ]", tutorialNameStyle);

        GUI.Label(new Rect(box.xMax - pad - skipW - Mathf.Round(80f * s), box.y + pad, Mathf.Round(72f * s), headerH),
            $"Paso {TutorialStepNumber(step)}/{TutorialTotalSteps}", tutorialStepStyle);

        var skipRect = new Rect(box.xMax - pad - skipW, box.y + pad, skipW, Mathf.Round(28f * s));
        if (GUI.Button(skipRect, "Saltar tutorial", UiTheme.Button))
            tutorialSkipConfirm = true;

        float bodyTop = box.y + pad + headerH + Mathf.Round(8f * s);
        float footerY = box.yMax - pad - btnH;
        float bodyH = Mathf.Max(40f, footerY - bodyTop - Mathf.Round(6f * s));
        CoinIcons.Label(new Rect(textX, bodyTop, textW, bodyH), bodyText, tutorialBodyStyle);

        string keyHint = lines.Length > 1
            ? $"({clampedIndex + 1}/{lines.Length}) · Espacio o Enter para continuar"
            : "Espacio o Enter para continuar";
        GUI.Label(new Rect(textX, footerY, Mathf.Max(80f, textW - nextW - 10f), btnH), keyHint, UiTheme.WindowSmall);

        string nextLabel = TutorialNextButtonLabel(step, clampedIndex + 1 >= lines.Length);
        var nextRect = new Rect(box.xMax - pad - nextW, footerY, nextW, btnH);
        if (GUI.Button(nextRect, nextLabel, UiTheme.Button))
            AdvanceTutorialDialogue();
    }

    void DrawTutorialActionHint()
    {
        if (!player) return;
        float s = UiTheme.Scale;
        float w = Mathf.Min(TutorialHintWidth * s, Screen.width - 40f);
        float h = Mathf.Round(TutorialHintHeight * s);
        float pad = Mathf.Round(12f * s);
        var box = new Rect((Screen.width - w) * 0.5f, Mathf.Round(TutorialHintTop * s), w, h);

        string title;
        string body;
        Vector3? markerWorld = null;
        string markerLabel = null;
        bool hideMarker = false;

        switch (guild.Tutorial.Step)
        {
            case TutorialStep.ClassCrystal:
                title = $"[ Tutorial · Paso 2/{TutorialTotalSteps} ] Verifica tu clase";
                if (!GuildHall.HasCrystalPlaced)
                {
                    body = "Aprieta B → Funcionales y coloca el Cristal de vocación (gratis) donde quieras; luego aprieta E en él. (H: guía de muebles)";
                }
                else
                {
                    body = "Acércate al Cristal de vocación, frente al círculo, y aprieta E para elegir tu clase. (Esc → Saltar tutorial)";
                    markerWorld = GuildHall.CrystalSpot + Vector3.up * CrystalMarkerHeight;
                    markerLabel = $"▼ Cristal de vocación · {CrystalDistance:0} m";
                    hideMarker = AtClassCrystal;
                }
                break;

            case TutorialStep.BossDesk:
                title = $"[ Tutorial · Paso 3/{TutorialTotalSteps} ] Abre la Oficina del Jefe";
                if (!GuildHall.HasBossChairPlaced)
                {
                    body = "Aprieta B → Funcionales y coloca el Escritorio y Sillón del Jefe (gratis) donde prefieras. (Esc → Saltar tutorial)";
                }
                else
                {
                    body = "Ve a tu escritorio, siéntate en el Sillón del Jefe (E) y aprieta E otra vez. (Esc → Saltar tutorial)";
                    if (GuildHall.BossChairSpot != Vector3.zero)
                    {
                        Vector3 d = GuildHall.BossChairSpot - player.transform.position;
                        d.y = 0f;
                        markerWorld = GuildHall.BossChairSpot + Vector3.up * TutorialBossChairMarkerHeight;
                        markerLabel = $"▼ Oficina del Jefe · {d.magnitude:0} m";
                        hideMarker = AtBossChair;
                    }
                }
                break;

            case TutorialStep.BuildMode:
                title = $"[ Tutorial · Paso 4/{TutorialTotalSteps} ] Prueba el modo construcción";
                body = guild.Tutorial.BuildModeOpened
                    ? "Bien. Mira el catálogo con la rueda o 1–4 y vuelve a apretar B para cerrar el modo construcción."
                    : "Aprieta B para abrir el modo construcción (no necesitas gastar nada todavía). (Esc → Saltar tutorial)";
                break;

            default:
                return;
        }

        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);
        float x = box.x + pad;
        float innerW = w - pad * 2f;
        UiTheme.FitLabel(new Rect(x, box.y + 6f * s, innerW, 24f * s), title, tutorialHintAccentStyle);
        GUI.Label(new Rect(x, box.y + 32f * s, innerW, h - 36f * s), body, tutorialHintBodyStyle);

        if (markerWorld.HasValue && !hideMarker)
            DrawTutorialWorldMarker(markerWorld.Value, markerLabel, box.yMax + 8f, s);
    }

    void DrawTutorialWorldMarker(Vector3 worldPos, string label, float minY, float s)
    {
        var view = cam ? cam.GetComponent<Camera>() : null;
        if (!view) return;
        Vector3 at = view.WorldToScreenPoint(worldPos);
        float mw = TutorialMarkerWidth * s;
        float mh = TutorialMarkerHeight * s;
        float mx = at.z > 0f ? at.x : Screen.width - at.x;
        float my = at.z > 0f ? Screen.height - at.y : Screen.height;
        var marker = new Rect(
            Mathf.Clamp(mx - mw * 0.5f, 8f, Screen.width - mw - 8f),
            Mathf.Clamp(my - mh, minY, Screen.height - mh - 60f * s),
            mw,
            mh);
        GUI.Box(marker, GUIContent.none, UiTheme.Window);
        UiTheme.FitLabel(marker, label, tutorialMarkerStyle);
    }

    void DrawTutorialSkipConfirm()
    {
        DrawSolidRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
        float s = UiTheme.Scale;
        float w = Mathf.Min(TutorialSkipModalWidth * s, Screen.width - 32f);
        float h = Mathf.Round(TutorialSkipModalHeight * s);
        float pad = Mathf.Round(18f * s);
        float btnH = Mathf.Round(TutorialButtonHeight * s);
        var window = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        GUI.Box(window, GUIContent.none, UiTheme.Window);
        GUI.Box(window, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(window);

        var inner = new Rect(window.x + pad, window.y + pad, w - pad * 2f, h - pad * 2f);
        UiTheme.FitLabel(new Rect(inner.x, inner.y, inner.width, 28f * s), "[ Saltar tutorial ]", UiTheme.WindowTitle);
        string msg = guild != null && !guild.Tutorial.GoldGranted
            ? $"¿Seguro que quieres saltar el tutorial? Vas a recibir las 5 de plata iniciales ({Currency.Format(Guild.StartingCopper)}) y los aventureros empezarán a llegar al gremio."
            : "¿Seguro que quieres saltar el resto del tutorial? Los aventureros empezarán a llegar al gremio de inmediato.";
        CoinIcons.Label(new Rect(inner.x, inner.y + 38f * s, inner.width, inner.height - btnH - 46f * s), msg, tutorialBodyStyle);

        float gap = Mathf.Round(10f * s);
        float btnW = (inner.width - gap) * 0.5f;
        float btnY = inner.yMax - btnH;
        if (GUI.Button(new Rect(inner.x, btnY, btnW, btnH), "Sí, saltar", UiTheme.Button))
            FinishTutorialBySkip();
        if (GUI.Button(new Rect(inner.x + btnW + gap, btnY, btnW, btnH), "No, seguir", UiTheme.Button))
        {
            tutorialSkipConfirm = false;
            if (!TutorialDialogueVisible) RestoreGameplayCursorAfterTutorialDialogue();
        }
    }
}

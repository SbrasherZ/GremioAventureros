using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 3D isekai holographic window for the Boss's TAB inventory menu: animates a world-space HoloPanel
// in front of the player, glides the camera onto it so the panel matches InventoryAreaRect exactly,
// blurs the world behind it with Gaussian DoF, and renders the panel on an Overlay camera so it stays sharp.
public partial class GuildBootstrap
{
    enum HoloState { Closed, Opening, Open, Closing }

    const float HoloLineStartSeconds = 0.00f;
    const float HoloLineEndSeconds = 0.12f;
    const float HoloFrameStartSeconds = 0.10f;
    const float HoloFrameEndSeconds = 0.25f;
    const float HoloContentStartSeconds = 0.20f;
    const float HoloCameraStartSeconds = 0.10f;
    const float HoloOpenSeconds = 0.35f;
    const float HoloImguiFadeSeconds = 0.08f;
    const float HoloCloseSeconds = 0.18f;
    const float HoloCancelSeconds = 0.08f;

    const float HoloTeleportDistance = 1.5f;
    const float HoloPanelHeight = 0.50f;
    const float HoloPanelDistance = 1.25f;
    const float HoloWallProbeRadius = 0.15f;
    const float HoloWallClearance = 0.25f;
    const float HoloWallProbeMaxDistance = 3.0f;
    const float HoloThirdPersonArcOffset = 0.55f;

    const int HoloLayer = 31;
    const float HoloOverlayNearClip = 0.01f;
    const float HoloDofVolumePriority = 150f; // above GraphicsApplier's PostProcessVolumePriority (100)
    const float HoloDofGaussianStart = 0.1f;
    const float HoloDofGaussianEnd = 2.5f;
    const float HoloDofGaussianMaxRadius = 1.0f;

    // Test hook: when set, replaces the elapsed seconds of the Opening timeline so tests can inspect exact moments.
    internal static float? HoloClockForTest;

    // Off since the menus wear the HUD's dress (DECISIONES 2026-12-28): Tab opens on "Personaje". On, Tab opens on the 3D panel.
    internal static bool TabOpensOnHoloPanel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetHoloMenuStatics() { HoloClockForTest = null; TabOpensOnHoloPanel = false; }

    HoloState holoState = HoloState.Closed;
    float holoElapsed;
    float holoOpenElapsed;
    float holoCloseDuration = HoloCloseSeconds;

    float holoCameraWeight;
    float holoCameraBlendStartWeight;
    float holoCloseStartWeight;
    float holoCloseStartLine, holoCloseStartFrame, holoCloseStartContent, holoCloseStartTextAlpha;
    float holoCurLine, holoCurFrame, holoCurContent, holoCurTextAlpha;
    float holoPageWindowAlpha = 1f;
    float holoPop = 1f; // how far the window has opened, 0..1

    bool holoMovedCamera;
    bool holoReopeningFromClosing;
    Vector3 holoReopenStartPos;
    Quaternion holoReopenStartRot;
    bool holoClosingFromReopen;
    Vector3 holoCloseFromPos;
    Quaternion holoCloseFromRot;
    Vector3 holoLastAppliedCamPos;
    Quaternion holoLastAppliedCamRot;
    bool holoHasLastAppliedCam;

    Vector3 holoEyeOrigin;
    float holoPanelYaw;
    Vector3 holoPanelForward = Vector3.forward;
    Vector3 holoPanelRight = Vector3.right;
    float holoFreeDistance = float.PositiveInfinity;
    Vector3 holoMenuCamPos;
    Quaternion holoMenuCamRot = Quaternion.identity;
    Vector3 holoLastPlayerPos;
    bool holoHasLastPlayerPos;

    HoloPanel holoPanel;
    Camera holoOverlayCam;
    bool holoCullingMaskModified;
    bool holoSavedHadLayerBit;
    GameObject holoDofVolumeObj;
    Volume holoDofVolume;
    VolumeProfile holoDofProfile;

    public bool HoloMenuAnimating => holoState == HoloState.Opening || holoState == HoloState.Closing;
    public string HoloMenuStateName => holoState.ToString();
    public float HoloTextAlpha => holoCurTextAlpha;
    public float HoloFrameReveal => holoCurFrame;
    public float HoloWindowAlpha => holoState == HoloState.Closed ? 1f : holoPageWindowAlpha;
    public string CurrentInventoryPage => inventoryPage.ToString();

    public float HoloImguiAlpha
    {
        get
        {
            if (holoState == HoloState.Closed) return 1f;
            if (inventoryPage != InventoryPage.State) return holoPop;
            if (holoState == HoloState.Open) return Smooth01(holoOpenElapsed / HoloImguiFadeSeconds);
            return 0f;
        }
    }

    static float Smooth01(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

    void BeginHoloOpening()
    {
        if (!player || !cam || guild == null) return;
        var baseCam = cam.GetComponent<Camera>();
        if (!baseCam) return;

        inventoryPage = TabOpensOnHoloPanel ? InventoryPage.State : InventoryPage.Stats;
        stateSkillPickerSlot = -1;
        inventoryForcedPassiveHover = -1;
        SyncInventoryCameras();
        holoPageWindowAlpha = inventoryPage == InventoryPage.State ? 0f : 1f;
        holoPop = 0f;

        bool fromClosing = holoState == HoloState.Closing && holoHasLastAppliedCam;
        holoCameraBlendStartWeight = holoState == HoloState.Closing ? holoCameraWeight : 0f;
        holoReopeningFromClosing = fromClosing;
        holoClosingFromReopen = false;
        if (fromClosing)
        {
            holoReopenStartPos = holoLastAppliedCamPos;
            holoReopenStartRot = holoLastAppliedCamRot;
        }

        if (holoPanel)
        {
            holoPanel.OnLateUpdate = null;
            holoPanel.gameObject.SetActive(false);
            Destroy(holoPanel.gameObject);
            holoPanel = null;
        }

        holoEyeOrigin = player.transform.TransformPoint(EyeLocal);
        holoPanelYaw = player.transform.eulerAngles.y;
        Quaternion levelRot = Quaternion.Euler(0f, holoPanelYaw, 0f);
        holoPanelForward = levelRot * Vector3.forward;
        holoPanelRight = levelRot * Vector3.right;
        holoFreeDistance = ProbeHoloWallDistance(holoEyeOrigin, holoPanelForward);
        holoLastPlayerPos = player.transform.position;
        holoHasLastPlayerPos = true;

        cachedBossHoloData = BuildBossHoloData();
        holoPanel = HoloPanel.Create(null, cachedBossHoloData, alwaysOnTop: true, HoloLayer);
        holoPanel.OnLateUpdate = ApplyHoloLateUpdate;

        EnsureHoloOverlayCamera(baseCam);
        EnsureHoloDofVolume(baseCam);

        holoState = HoloState.Opening;
        holoElapsed = 0f;
        holoOpenElapsed = 0f;

        UpdateHoloLayout(baseCam);
        EvaluateHoloOpening();
        holoPanel.SetReveal(holoCurLine, holoCurFrame, holoCurContent);
        holoPanel.SetTextAlpha(holoCurTextAlpha);
        holoPanel.SetDim(inventoryPage == InventoryPage.State && stateSkillPickerSlot >= 0 ? 0.35f : 1f);
        if (holoDofVolume) holoDofVolume.weight = holoCameraWeight;
    }

    void BeginHoloClosing(float duration)
    {
        if (holoState == HoloState.Closed) return;

        holoCloseStartWeight = holoCameraWeight;
        holoCloseStartLine = holoCurLine;
        holoCloseStartFrame = holoCurFrame;
        holoCloseStartContent = holoCurContent;
        holoCloseStartTextAlpha = holoCurTextAlpha;

        if (holoReopeningFromClosing && holoHasLastAppliedCam)
        {
            holoClosingFromReopen = true;
            holoCloseFromPos = holoLastAppliedCamPos;
            holoCloseFromRot = holoLastAppliedCamRot;
        }
        else
        {
            holoClosingFromReopen = false;
        }

        holoReopeningFromClosing = false;
        holoCloseDuration = Mathf.Max(0.01f, duration);
        holoElapsed = 0f;
        holoState = HoloState.Closing;
    }

    void OnInventoryMenuClosed()
    {
        if (holoState == HoloState.Opening || holoState == HoloState.Open)
            BeginHoloClosing(HoloCloseSeconds);
    }

    void CloseHoloImmediate()
    {
        if (holoState == HoloState.Closed && !holoPanel && !holoOverlayCam && !holoDofVolumeObj
            && !holoDofProfile && !holoCullingMaskModified && !holoMovedCamera)
            return;

        DestroyHoloResources();

        holoState = HoloState.Closed;
        holoElapsed = 0f;
        holoOpenElapsed = 0f;
        holoCameraWeight = 0f;
        holoCameraBlendStartWeight = 0f;
        holoCloseStartWeight = 0f;
        holoCurLine = holoCurFrame = holoCurContent = holoCurTextAlpha = 0f;
        holoPageWindowAlpha = holoPop = 1f;
        holoReopeningFromClosing = false;
        holoClosingFromReopen = false;
        holoHasLastAppliedCam = false;
        holoHasLastPlayerPos = false;

        RestoreEyeCamera();
    }

    void TickHoloMenu()
    {
        if (holoState == HoloState.Closed) return;

        if (!player || !cam || showMainMenu || showCreator || showKingdomMenu || showPause)
        {
            bool wasUp = holoState == HoloState.Opening || holoState == HoloState.Open;
            CloseHoloImmediate();
            if (wasUp && showInventoryMenu) CloseInventoryMenu();
            return;
        }

        Vector3 currentPos = player.transform.position;
        if (!inventoryHost && holoHasLastPlayerPos && Vector3.Distance(currentPos, holoLastPlayerPos) > HoloTeleportDistance)
        {
            bool wasUp = holoState == HoloState.Opening || holoState == HoloState.Open;
            CloseHoloImmediate();
            if (wasUp && showInventoryMenu) CloseInventoryMenu();
            return;
        }
        holoLastPlayerPos = currentPos;
        holoHasLastPlayerPos = true;

        float dt = Time.unscaledDeltaTime;
        switch (holoState)
        {
            case HoloState.Opening:
                if (!HoloClockForTest.HasValue)
                {
                    holoElapsed += dt;
                    if (holoElapsed >= HoloOpenSeconds)
                    {
                        holoState = HoloState.Open;
                        holoOpenElapsed = 0f;
                        holoReopeningFromClosing = false;
                        holoCameraWeight = 1f;
                        holoPop = 1f;
                        holoCurLine = holoCurFrame = holoCurContent = holoCurTextAlpha = inventoryPage == InventoryPage.State ? 1f : 0f;
                        holoPageWindowAlpha = inventoryPage == InventoryPage.State ? 0f : 1f;
                        break;
                    }
                }
                EvaluateHoloOpening();
                break;

            case HoloState.Open:
                holoOpenElapsed += dt;
                float fadeStep = dt / Mathf.Max(0.001f, HoloImguiFadeSeconds);
                float panelTarget = inventoryPage == InventoryPage.State ? 1f : 0f;
                float windowTarget = inventoryPage == InventoryPage.State ? 0f : 1f;
                holoCurLine = Mathf.MoveTowards(holoCurLine, panelTarget, fadeStep);
                holoCurFrame = Mathf.MoveTowards(holoCurFrame, panelTarget, fadeStep);
                holoCurContent = Mathf.MoveTowards(holoCurContent, panelTarget, fadeStep);
                holoCurTextAlpha = Mathf.MoveTowards(holoCurTextAlpha, panelTarget, fadeStep);
                holoPageWindowAlpha = Mathf.MoveTowards(holoPageWindowAlpha, windowTarget, fadeStep);
                holoCameraWeight = 1f;
                break;

            case HoloState.Closing:
                holoElapsed += dt;
                float p = Mathf.Clamp01(holoElapsed / holoCloseDuration);
                if (p >= 1f)
                {
                    CloseHoloImmediate();
                    return;
                }
                float contentOut = 1f - Smooth01(p / 0.40f);
                float frameOut = 1f - Smooth01((p - 0.05f) / 0.60f);
                float lineOut = 1f - Smooth01((p - 0.55f) / 0.45f);
                holoCurContent = holoCloseStartContent * contentOut;
                holoCurTextAlpha = holoCloseStartTextAlpha * contentOut;
                holoCurFrame = holoCloseStartFrame * frameOut;
                holoCurLine = holoCloseStartLine * lineOut;
                holoCameraWeight = holoCloseStartWeight * (1f - Smooth01(p));
                break;
        }
    }

    void EvaluateHoloOpening()
    {
        float elapsed = Mathf.Max(0f, HoloClockForTest ?? holoElapsed);
        holoCurLine = Smooth01(Mathf.InverseLerp(HoloLineStartSeconds, HoloLineEndSeconds, elapsed));
        holoCurFrame = Smooth01(Mathf.InverseLerp(HoloFrameStartSeconds, HoloFrameEndSeconds, elapsed));
        holoCurContent = Smooth01(Mathf.InverseLerp(HoloContentStartSeconds, HoloOpenSeconds, elapsed));
        holoCurTextAlpha = holoCurContent;
        holoPop = holoCurFrame;
        if (inventoryPage != InventoryPage.State) holoCurLine = holoCurFrame = holoCurContent = holoCurTextAlpha = 0f; // the window opens, not the panel
        float camT = Smooth01(Mathf.InverseLerp(HoloCameraStartSeconds, HoloOpenSeconds, elapsed));
        holoCameraWeight = Mathf.Lerp(holoCameraBlendStartWeight, 1f, camT);
    }

    // Invoked from HoloPanel.LateUpdate (DefaultExecutionOrder 200), after GuildBootstrap.LateUpdate (0) and FirstPersonBody (100).
    void ApplyHoloLateUpdate()
    {
        if (holoState == HoloState.Closed || !cam || !holoPanel) return;
        var baseCam = cam.GetComponent<Camera>();
        if (!baseCam) return;

        if (holoState == HoloState.Opening && HoloClockForTest.HasValue)
            EvaluateHoloOpening();

        UpdateHoloLayout(baseCam);

        holoPanel.SetReveal(holoCurLine, holoCurFrame, holoCurContent);
        holoPanel.SetTextAlpha(holoCurTextAlpha);
        holoPanel.SetDim(inventoryPage == InventoryPage.State && stateSkillPickerSlot >= 0 ? 0.35f : 1f);

        if (holoOverlayCam)
            holoOverlayCam.fieldOfView = baseCam.fieldOfView;
        if (holoDofVolume)
            holoDofVolume.weight = holoCameraWeight;

        if (inventoryHost)
        {
            holoHasLastAppliedCam = false;
            return;
        }

        Vector3 gameplayPos = cam.position;
        Quaternion gameplayRot = cam.rotation;
        float w = holoCameraWeight;

        if (w > 0f)
        {
            Vector3 pos;
            Quaternion rot;
            if (holoState == HoloState.Opening && holoReopeningFromClosing)
            {
                float elapsed = Mathf.Max(0f, HoloClockForTest ?? holoElapsed);
                float camT = Smooth01(Mathf.InverseLerp(HoloCameraStartSeconds, HoloOpenSeconds, elapsed));
                pos = Vector3.Lerp(holoReopenStartPos, holoMenuCamPos, camT);
                rot = Quaternion.Slerp(holoReopenStartRot, holoMenuCamRot, camT);
            }
            else if (holoState == HoloState.Closing && holoClosingFromReopen)
            {
                float p = Mathf.Clamp01(holoElapsed / holoCloseDuration);
                float remain = 1f - Smooth01(p);
                pos = Vector3.Lerp(gameplayPos, holoCloseFromPos, remain);
                rot = Quaternion.Slerp(gameplayRot, holoCloseFromRot, remain);
            }
            else
            {
                pos = Vector3.Lerp(gameplayPos, holoMenuCamPos, w);
                if (thirdPerson)
                    pos += holoPanelRight * (Mathf.Sin(Mathf.PI * w) * HoloThirdPersonArcOffset);
                rot = Quaternion.Slerp(gameplayRot, holoMenuCamRot, w);
            }

            cam.SetPositionAndRotation(pos, rot);
            holoMovedCamera = true;
            holoLastAppliedCamPos = pos;
            holoLastAppliedCamRot = rot;
            holoHasLastAppliedCam = true;
        }
        else
        {
            holoHasLastAppliedCam = false;
        }
    }

    void UpdateHoloLayout(Camera baseCam)
    {
        Rect area = InventoryAreaRect();
        float screenW = Mathf.Max(1f, Screen.width);
        float screenH = Mathf.Max(1f, Screen.height);
        float areaW = Mathf.Max(1f, area.width);
        float areaH = Mathf.Max(1f, area.height);
        float contentW = HoloPanelHeight * (areaW / areaH);

        float halfFovRad = baseCam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float tanHalfFov = Mathf.Max(0.001f, Mathf.Tan(halfFovRad));
        float d = (HoloPanelHeight / (2f * tanHalfFov)) * (screenH / areaH);

        float desiredTravel = HoloPanelDistance - d;
        float maxTravel = Mathf.Max(0f, holoFreeDistance - HoloWallClearance);
        float travel = Mathf.Min(desiredTravel, maxTravel);
        float panelDist = travel + d;

        float viewH = 2f * d * tanHalfFov;
        float viewW = viewH * baseCam.aspect;
        float centerScreenX = area.x + areaW * 0.5f;
        float centerScreenY = screenH - (area.y + areaH * 0.5f); // GUI y goes down, screen y goes up
        float dxPx = centerScreenX - screenW * 0.5f;
        float dyPx = centerScreenY - screenH * 0.5f;
        float camOffsetX = -(dxPx / screenW) * viewW;
        float camOffsetY = -(dyPx / screenH) * viewH;

        if (inventoryHost)
        {
            Vector3 hostedPanelPos = baseCam.transform.position
                + baseCam.transform.forward * d
                - baseCam.transform.right * camOffsetX
                - baseCam.transform.up * camOffsetY;
            if (holoPanel)
            {
                holoPanel.SetSizeAndMetrics(contentW, HoloPanelHeight, areaW, areaH, InventoryStateTabReservePx());
                holoPanel.transform.SetPositionAndRotation(hostedPanelPos, baseCam.transform.rotation);
            }
            return;
        }

        Vector3 panelPos = holoEyeOrigin + holoPanelForward * panelDist;
        Quaternion panelRot = Quaternion.Euler(0f, holoPanelYaw, 0f);

        if (holoPanel)
        {
            holoPanel.SetSizeAndMetrics(contentW, HoloPanelHeight, areaW, areaH, InventoryStateTabReservePx());
            holoPanel.transform.SetPositionAndRotation(panelPos, panelRot);
        }

        holoMenuCamPos = panelPos - holoPanelForward * d + holoPanelRight * camOffsetX + Vector3.up * camOffsetY;
        holoMenuCamRot = panelRot;
    }

    float ProbeHoloWallDistance(Vector3 origin, Vector3 forward)
    {
        var hits = Physics.SphereCastAll(origin, HoloWallProbeRadius, forward, HoloWallProbeMaxDistance, ~0, QueryTriggerInteraction.Ignore);
        float closest = float.PositiveInfinity;
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i].collider;
            if (!col || (player && col.transform.IsChildOf(player.transform))) continue;
            if (hits[i].distance < closest)
                closest = hits[i].distance;
        }
        return closest;
    }

    HoloPanelData cachedBossHoloData;

    HoloPanelData BossHoloData() => cachedBossHoloData ??= BuildBossHoloData();

    internal void RefreshBossHoloPanel()
    {
        if (guild == null) return;
        if (inventoryHost) InventoryHostChanged(); // every inventory change passes here: the arena re-equips its player
        cachedBossHoloData = BuildBossHoloData();
        if (holoPanel)
            holoPanel.SetData(cachedBossHoloData);
    }

    HoloPanelData BuildBossHoloData()
    {
        var stats = guild.PlayerStats;
        var me = guild.PlayerAdventurer;

        var survival = PlayerSurvival();
        float maxHealth = StatRules.MaxHealth(stats) * survival.MaxHealthMult;
        var (resource, resourceNow, resourceMax) = BossResource();
        float maxStamina = StatRules.MaxStamina(stats) * survival.MaxStaminaMult;

        int cap = me?.LevelCap ?? BossXp.MaxLevel;
        bool atCap = stats.Level >= cap;
        int need = atCap ? 0 : BossXp.ToNextLevel(stats.Level);
        float xpShare = atCap ? 1f : (need > 0 ? Mathf.Clamp01((float)guild.PlayerExperience / need) : 1f);
        string xpText = atCap ? Loc.T("Máx.", "Max") : $"{guild.PlayerExperience} / {need}";

        var statRows = new HoloStatRowData[StatBlock.Count];
        for (int i = 0; i < StatBlock.Count; i++)
        {
            var stat = (Stat)i;
            statRows[i] = new HoloStatRowData
            {
                Stat = stat,
                Label = DisplayText.Of(stat),
                Value = stats[stat].ToString(),
                CanSpend = stats.CanSpend(stat),
            };
        }

        var skillSlots = new HoloSkillSlotData[HoloPanelLayout.SkillSlotCount];
        bool classPending = guild.ClassPending;
        if (classPending)
        {
            for (int i = 0; i < skillSlots.Length; i++)
            {
                skillSlots[i] = new HoloSkillSlotData { KeyNumber = i + 1, Initial = "+", IsLearned = false };
            }
        }
        else
        {
            var order = SkillChoice.Order(guild.PlayerClass, guild.PlayerSkillPicks);
            int pickedCount = Mathf.Min(guild.PlayerSkillPicks.Count, 3);
            bool ultUnlocked = stats.Level >= SkillTuning.UnlockLevels[4];
            for (int i = 0; i < skillSlots.Length; i++)
            {
                bool learned = i == 0 || (i <= 3 && i <= pickedCount) || (i == 4 && ultUnlocked);
                var recipe = i < order.Length ? order[i] : null;
                string skillName = learned && recipe != null && recipe.Id != null ? DisplayText.Skill(recipe) : "";
                skillSlots[i] = new HoloSkillSlotData
                {
                    Id = learned && recipe != null ? recipe.Id : null,
                    Recipe = learned ? recipe : null,
                    Name = skillName,
                    Blurb = learned && recipe != null && recipe.Id != null ? DisplayText.SkillBlurb(recipe) : null,
                    Initial = learned ? HoloPanel.SkillInitial(skillName) : "+",
                    KeyNumber = i + 1,
                    IsLearned = learned,
                    IsUltimate = learned && i == 4,
                    LockedUntil = !learned && stats.Level < SkillTuning.UnlockLevels[i] ? SkillTuning.UnlockLevels[i] : 0,
                };
            }
        }

        var passivesList = new System.Collections.Generic.List<HoloPassiveData>();
        var build = guild.PlayerPassives;
        foreach (var d in PassiveCatalog.All)
        {
            if (d.Class == null || !build.Usable(d.Id)) continue; // the class's eight; the general ones are in Habilidades
            int rank = build.Rank(d.Id);
            bool atMax = rank >= PassiveTuning.Ranks;
            passivesList.Add(new HoloPassiveData
            {
                Id = d.Id,
                Name = DisplayText.Of(d.Id),
                Initial = HoloPanel.PassiveInitial(d.Id),
                Rank = rank,
                MaxRank = PassiveTuning.Ranks,
                NextCost = !atMax ? PassiveTuning.RankCost[rank] : 0,
                CanRaise = build.CanRaise(d.Id),
            });
        }

        return new HoloPanelData
        {
            PlayerClass = guild.PlayerClass,
            ClassPending = classPending,
            Level = stats?.Level ?? StatTuning.MinLevel,
            RankText = me != null ? me.Rank.ToString() : null,
            KingdomText = Kingdoms.IsPlayable(guild.Kingdom) ? Kingdoms.Of(guild.Kingdom).Name : null,
            GuildName = !string.IsNullOrWhiteSpace(guild.Name) ? guild.Name : null,
            DaysText = guild.Day > 0 ? guild.Day.ToString() : null,
            DungeonsText = guild.DungeonsCompleted.ToString(),

            Name = InventoryInfoValue(InventoryInfoField.Name),
            Nickname = guild.PlayerLook?.Alias,
            ClassName = classPending ? Loc.T("Sin clase", "No class") : DisplayText.Of(guild.PlayerClass),
            TitleText = TitleCatalog.Of(guild.EquippedTitle) is { Id: not TitleId.None } title ? Loc.T(title.NameEs, title.NameEn) : Loc.T("Sin título", "No title"),
            XpText = xpText,
            XpShare = xpShare,
            HealthText = $"{maxHealth:0} / {maxHealth:0}",
            HealthShare = 1f,
            ResourceLabel = resource is SkillResource kind ? DisplayText.Of(kind) : null,
            ResourceKind = resource ?? default,
            ResourceText = $"{resourceNow:0} / {resourceMax:0}",
            ResourceShare = resourceMax > 0f ? resourceNow / resourceMax : 0f,
            StaminaText = $"{maxStamina:0} / {maxStamina:0}",
            StaminaShare = 1f,

            UnspentStatPoints = stats?.Unspent ?? 0,
            Stats = statRows,
            Skills = skillSlots,
            PassivePointsLeft = build.Left,
            Passives = passivesList.ToArray(),
        };
    }

    // What the Boss's class spends on skills and how much of it they start a fight with (null: no class yet).
    (SkillResource? kind, float now, float max) BossResource()
    {
        if (guild.ClassPending) return (null, 0f, 0f);
        var skills = SkillChoice.Order(guild.PlayerClass, guild.PlayerSkillPicks);
        if (skills.Length == 0) return (null, 0f, 0f);
        switch (skills[0].Resource)
        {
            case SkillResource.Mana:
                float mana = StatRules.MaxMana(guild.PlayerStats) * PlayerSurvival().MaxManaMult;
                return (SkillResource.Mana, mana, mana);
            case SkillResource.Ki:
                return (SkillResource.Ki, new PassiveCombat(guild.PlayerPassives).StartingKi, CombatTuning.KiMax);
            default:
                return (SkillResource.Vigor, CombatTuning.SkillVigorMax, CombatTuning.SkillVigorMax);
        }
    }

    string BossClassAndLevelLine()
    {
        if (guild == null) return null;
        string className = guild.ClassPending ? Loc.T("Sin clase", "No class") : DisplayText.Of(guild.PlayerClass);
        int level = guild.PlayerStats?.Level ?? StatTuning.MinLevel;
        return Loc.T($"{className} · Nivel {level}", $"{className} · Level {level}");
    }

    void EnsureHoloOverlayCamera(Camera baseCam)
    {
        int layerBit = 1 << HoloLayer;
        if (!holoCullingMaskModified)
        {
            holoSavedHadLayerBit = (baseCam.cullingMask & layerBit) != 0;
            holoCullingMaskModified = true;
        }
        baseCam.cullingMask &= ~layerBit;

        if (!holoOverlayCam)
        {
            var go = new GameObject("HoloMenuOverlayCam");
            go.transform.SetParent(cam, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            holoOverlayCam = go.AddComponent<Camera>();
            holoOverlayCam.fieldOfView = baseCam.fieldOfView;
            holoOverlayCam.nearClipPlane = HoloOverlayNearClip;
            holoOverlayCam.farClipPlane = baseCam.farClipPlane;
            holoOverlayCam.cullingMask = layerBit;
            holoOverlayCam.allowHDR = baseCam.allowHDR;
            holoOverlayCam.allowMSAA = baseCam.allowMSAA;

            var overlayData = holoOverlayCam.GetUniversalAdditionalCameraData();
            if (overlayData != null)
            {
                overlayData.renderType = CameraRenderType.Overlay;
                overlayData.renderPostProcessing = false;
                overlayData.renderShadows = false;
            }
        }

        var baseData = baseCam.GetUniversalAdditionalCameraData();
        if (baseData != null && baseData.cameraStack != null && !baseData.cameraStack.Contains(holoOverlayCam))
            baseData.cameraStack.Add(holoOverlayCam);
    }

    void EnsureHoloDofVolume(Camera baseCam)
    {
        if (holoDofVolumeObj) return;
        var baseData = baseCam.GetUniversalAdditionalCameraData();
        if (baseData == null || !baseData.renderPostProcessing) return;

        holoDofVolumeObj = new GameObject("HoloMenuDofVolume");
        holoDofVolumeObj.hideFlags = HideFlags.DontSave;

        holoDofVolume = holoDofVolumeObj.AddComponent<Volume>();
        holoDofVolume.isGlobal = true;
        holoDofVolume.priority = HoloDofVolumePriority;
        holoDofVolume.weight = 0f;

        holoDofProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        holoDofProfile.name = "HoloMenuDofProfile";
        holoDofProfile.hideFlags = HideFlags.DontSave;
        holoDofVolume.sharedProfile = holoDofProfile;

        var dof = holoDofProfile.Add<DepthOfField>(overrides: true);
        dof.active = true;
        dof.mode.overrideState = true;
        dof.mode.value = DepthOfFieldMode.Gaussian;
        dof.gaussianStart.overrideState = true;
        dof.gaussianStart.value = HoloDofGaussianStart;
        dof.gaussianEnd.overrideState = true;
        dof.gaussianEnd.value = HoloDofGaussianEnd;
        dof.gaussianMaxRadius.overrideState = true;
        dof.gaussianMaxRadius.value = HoloDofGaussianMaxRadius;
        dof.highQualitySampling.overrideState = true;
        dof.highQualitySampling.value = false;
    }

    void DestroyHoloResources()
    {
        if (holoPanel)
        {
            holoPanel.OnLateUpdate = null;
            holoPanel.gameObject.SetActive(false);
            Destroy(holoPanel.gameObject);
            holoPanel = null;
        }

        var baseCam = cam ? cam.GetComponent<Camera>() : null;
        if (holoOverlayCam)
        {
            var baseData = baseCam ? baseCam.GetUniversalAdditionalCameraData() : null;
            if (baseData != null && baseData.cameraStack != null)
                baseData.cameraStack.Remove(holoOverlayCam);
            holoOverlayCam.enabled = false;
            holoOverlayCam.gameObject.SetActive(false);
            Destroy(holoOverlayCam.gameObject);
            holoOverlayCam = null;
        }

        if (holoCullingMaskModified)
        {
            if (baseCam)
            {
                int layerBit = 1 << HoloLayer;
                if (holoSavedHadLayerBit) baseCam.cullingMask |= layerBit;
                else baseCam.cullingMask &= ~layerBit;
            }
            holoCullingMaskModified = false;
        }

        if (holoDofVolumeObj)
        {
            holoDofVolumeObj.SetActive(false);
            Destroy(holoDofVolumeObj);
            holoDofVolumeObj = null;
            holoDofVolume = null;
        }

        if (holoDofProfile)
        {
            Destroy(holoDofProfile);
            holoDofProfile = null;
        }
    }
}

using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild Licenses & Invasion Defense Panel (F3):
// - Unlock permanent Guild Licenses with copper & reputation for passive economic/crafting/combat bonuses.
// - Trigger Guild Invasion Defense raids pitting your roster + trophies + dummies against dungeon hordes.
public partial class GuildBootstrap
{
    bool showLicensesPanel;
    int licensesTab; // 0 = Licencias, 1 = Invasión, 2 = Mascotas
    Vector2 petsScroll;
    string licensesFeedback;

    void UpdateLicensesShortcut()
    {
        var k = Keyboard.current;
        if (k == null || CraftingMinigameHud.IsOpen) return;
        if (k.f3Key.wasPressedThisFrame && !showMainMenu && !showCreator && !showPause)
        {
            showLicensesPanel = !showLicensesPanel;
            Cursor.lockState = showLicensesPanel ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = showLicensesPanel;
        }
        else if (showLicensesPanel && k.escapeKey.wasPressedThisFrame)
        {
            showLicensesPanel = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    int CountPlacedModel(FurnitureType type)
    {
        int n = 0;
        for (int i = 0; i < placed.Count; i++)
            if (Catalog[placed[i].entry].model == type && placed[i].piece) n++;
        return n;
    }

    void DrawLicensesPanel()
    {
        if (!showLicensesPanel || guild == null) return;
        float s = UiTheme.Scale;
        float w = 590f * s, h = 460f * s;
        var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);

        float pad = 16f * s, x = box.x + pad, y = box.y + pad, iw = w - pad * 2f;
        GUI.Label(new Rect(x, y, iw, 28f * s), Loc.T("[ Licencias y Defensa del Gremio ]", "[ Guild Licenses & Defense ]"), UiTheme.WindowTitle);
        y += 32f * s;

        float third = (iw - 16f * s) / 3f;
        if (GUI.Button(new Rect(x, y, third, 26f * s), Loc.T("Licencias", "Licenses"), UiTheme.Button)) licensesTab = 0;
        if (GUI.Button(new Rect(x + third + 8f * s, y, third, 26f * s), Loc.T("Invasión", "Invasion"), UiTheme.Button)) licensesTab = 1;
        if (GUI.Button(new Rect(x + (third + 8f * s) * 2f, y, third, 26f * s), Loc.T("Mascotas", "Mascots"), UiTheme.Button)) licensesTab = 2;
        y += 36f * s;

        if (licensesTab == 0)
        {
            for (int i = 0; i < GuildLicenseCatalog.All.Count; i++)
            {
                var def = GuildLicenseCatalog.All[i];
                bool owned = guild.HasLicense(def.License);
                bool canBuy = guild.CanBuyLicense(def.License);
                string title = Loc.IsEnglish ? def.TitleEn : def.TitleEs;
                string eff = Loc.IsEnglish ? def.EffectEn : def.EffectEs;
                GUI.Label(new Rect(x, y, iw * 0.68f, 38f * s),
                    $"{title} ({def.CopperCost}c · {def.MinReputation} Rep)\n<size=11>{eff}</size>", UiTheme.WindowSmall);
                GUI.enabled = !owned && canBuy;
                if (GUI.Button(new Rect(x + iw * 0.70f, y + 4f * s, iw * 0.30f, 28f * s),
                    owned ? Loc.T("Desbloqueada", "Unlocked") : Loc.T("Desbloquear", "Unlock"), UiTheme.Button))
                {
                    if (guild.TryBuyLicense(def.License))
                    {
                        GuildSfx.PlayGachaChime(Rarity.Epic);
                        licensesFeedback = Loc.T($"¡Licencia «{title}» desbloqueada!", $"Unlocked license: {title}!");
                        Save();
                    }
                }
                GUI.enabled = true;
                y += 44f * s;
            }
        }
        else if (licensesTab == 1)
        {
            int trophies = CountPlacedModel(FurnitureType.BossTrophy);
            int dummies = CountPlacedModel(FurnitureType.TrainingDummy);
            int defPwr = GuildInvasionRules.ComputeDefensePower(guild, trophies, dummies);
            int threat = GuildInvasionRules.ComputeThreatPower(guild);
            var wSpec = WallRules.SpecOf(guild.WallLevel);
            float gHp = WallRules.GateMaxHpFor(guild);
            string wName = Loc.IsEnglish ? wSpec.NameEn : wSpec.NameEs;
            GUI.Label(new Rect(x, y, iw, 54f * s),
                Loc.T($"Muralla Nv {guild.WallLevel}/5: {wName} (Portón {gHp:0} HP)\nDefensa: {defPwr} · Amenaza estimada (Día {guild.Day}): {threat}",
                      $"Wall Lv {guild.WallLevel}/5: {wName} (Gate {gHp:0} HP)\nDefense: {defPwr} · Estimated threat (Day {guild.Day}): {threat}"),
                UiTheme.WindowText);
            y += 60f * s;

            bool canUpWall = guild.CanUpgradeWall();
            string upText;
            if (guild.WallLevel >= WallRules.MaxLevel)
                upText = Loc.T("Muralla al máximo (Imperial)", "Wall maxed (Imperial)");
            else
            {
                var nextW = WallRules.SpecOf(guild.WallLevel + 1);
                upText = Loc.T($"Mejorar Muralla a Nv {nextW.Level} ({nextW.UpgradeCost}c · {nextW.MinReputation} Rep)",
                               $"Upgrade Wall to Lv {nextW.Level} ({nextW.UpgradeCost}c · {nextW.MinReputation} Rep)");
            }
            GUI.enabled = canUpWall;
            if (GUI.Button(new Rect(x, y, iw, 30f * s), upText, UiTheme.Button))
            {
                if (guild.TryUpgradeWall())
                {
                    GuildSfx.PlayWoodPlace();
                    licensesFeedback = Loc.T($"¡Muralla mejorada a nivel {guild.WallLevel}!", $"Wall upgraded to level {guild.WallLevel}!");
                    Save();
                }
            }
            GUI.enabled = true;
            y += 40f * s;

            if (GUI.Button(new Rect(x, y, iw, 38f * s), Loc.T("¡Defender el Portón en Persona! (Modo Combate)", "Defend the Gate Live! (Combat Mode)"), UiTheme.Button))
            {
                showLicensesPanel = false;
                ArenaBootstrap.BossGuild = guild;
                ArenaBootstrap.BossGear = guild.PlayerGear;
                ArenaBootstrap.BossLook = guild.PlayerLook;
                ArenaBootstrap.BossStats = guild.PlayerStats;
                ArenaBootstrap.BossClass = guild.PlayerClass;
                ArenaBootstrap.BossSkillPicks = guild.ClassPending ? null : guild.PlayerSkillPicks.ToArray();
                ArenaBootstrap.BossPassives = guild.PlayerPassives.Ranks();
                ArenaBootstrap.BossKingdom = guild.Kingdom;
                ArenaBootstrap.PendingSiege = SiegeSession.Create(guild, rng.Next());
                Save();
                SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot,
                    Loc.T("Defensa del Portón", "Gate Defense"),
                    Loc.T("Cambiando a Modo Combate…", "Switching to Combat Mode…"));
                return;
            }
            y += 46f * s;

            if (GUI.Button(new Rect(x, y, iw, 30f * s), Loc.T("Resolución rápida (delegar a aventureros)", "Quick resolve (delegate to roster)"), UiTheme.Button))
            {
                var res = GuildInvasionRules.ResolveDefense(guild, trophies, dummies, rng);
                if (res.Victory && res.ShardCount > 0)
                {
                    string sid = CoreRules.ShardIdForTier(res.ShardTier);
                    if (guild.PlayerGear.AddResource(sid, res.ShardCount) < res.ShardCount)
                        guild.Stock[sid] = (guild.Stock.TryGetValue(sid, out int c) ? c : 0) + res.ShardCount;
                    GuildSfx.PlayGachaChime(Rarity.Legendary);
                }
                else
                {
                    GuildSfx.PlayWaxStamp();
                }
                licensesFeedback = Loc.IsEnglish ? res.SummaryEn : res.SummaryEs;
                Save();
            }
        }
        else
        {
            var curSpec = GuildPetRules.SpecOf(guild.ActivePet);
            GUI.Label(new Rect(x, y, iw, 24f * s),
                curSpec != null
                    ? Loc.T($"Activa: <color={GuildPetRules.TierHex(curSpec.Tier)}>[{GuildPetRules.TierLabel(curSpec.Tier)}]</color> {curSpec.NameEs} · Vínculo {guild.PetBond}/100",
                            $"Active: <color={GuildPetRules.TierHex(curSpec.Tier)}>[{GuildPetRules.TierLabel(curSpec.Tier, true)}]</color> {curSpec.NameEn} · Bond {guild.PetBond}/100")
                    : Loc.T("No tienes mascota adoptada aún.", "No guild mascot adopted yet."),
                UiTheme.WindowSmall);
            y += 28f * s;

            float viewH = (box.yMax - pad - 68f * s) - y;
            float rowH = 48f * s;
            float contentH = GuildPetRules.All.Count * rowH;
            petsScroll = GUI.BeginScrollView(new Rect(x, y, iw, viewH), petsScroll, new Rect(0f, 0f, iw - 20f * s, contentH));
            float ry = 0f;
            for (int i = 0; i < GuildPetRules.All.Count; i++)
            {
                var sp = GuildPetRules.All[i];
                bool isActive = guild.ActivePet == sp.Kind;
                string name = Loc.IsEnglish ? sp.NameEn : sp.NameEs;
                string aura = Loc.IsEnglish ? sp.AuraEn : sp.AuraEs;
                string tLabel = GuildPetRules.TierLabel(sp.Tier, Loc.IsEnglish);
                string tHex = GuildPetRules.TierHex(sp.Tier);
                GUI.Label(new Rect(0f, ry, (iw - 24f * s) * 0.70f, 42f * s),
                    $"<color={tHex}><b>[{tLabel}]</b></color> {name} ({sp.CostCopper}c · {sp.MinReputation} Rep)\n<size=11>{aura}</size>", UiTheme.WindowSmall);
                GUI.enabled = !isActive && GuildPetRules.CanAdopt(guild, sp.Kind);
                if (GUI.Button(new Rect((iw - 24f * s) * 0.72f, ry + 6f * s, (iw - 24f * s) * 0.28f, 28f * s),
                    isActive ? Loc.T("Activa", "Active") : Loc.T("Adoptar", "Adopt"), UiTheme.Button))
                {
                    if (GuildPetRules.TryAdopt(guild, sp.Kind))
                    {
                        GuildSfx.PlayGachaChime(sp.Tier);
                        licensesFeedback = Loc.T($"¡Adoptaste a {name}! Acaríciala en el salón con [E].", $"Adopted {name}! Pet it in the hall with [E].");
                        Save();
                    }
                }
                GUI.enabled = true;
                ry += rowH;
            }
            GUI.EndScrollView();
        }

        if (!string.IsNullOrEmpty(licensesFeedback))
            GUI.Label(new Rect(x, box.yMax - pad - 60f * s, iw, 28f * s), licensesFeedback, UiTheme.WindowSmall);

        if (GUI.Button(new Rect(box.xMax - pad - 110f * s, box.yMax - pad - 28f * s, 110f * s, 28f * s), Loc.T("Cerrar [F3]", "Close [F3]"), UiTheme.Button))
        {
            showLicensesPanel = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
}

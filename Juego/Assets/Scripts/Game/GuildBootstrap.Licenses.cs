using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild Licenses & Invasion Defense Panel (F3):
// - Unlock permanent Guild Licenses with copper & reputation for passive economic/crafting/combat bonuses.
// - Trigger Guild Invasion Defense raids pitting your roster + trophies + dummies against dungeon hordes.
public partial class GuildBootstrap
{
    bool showLicensesPanel;
    int licensesTab; // 0 = Licencias, 1 = Invasión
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

        float half = (iw - 8f * s) * 0.5f;
        if (GUI.Button(new Rect(x, y, half, 26f * s), Loc.T("Licencias", "Licenses"), UiTheme.Button)) licensesTab = 0;
        if (GUI.Button(new Rect(x + half + 8f * s, y, half, 26f * s), Loc.T("Invasión al Gremio", "Guild Invasion"), UiTheme.Button)) licensesTab = 1;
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
        else
        {
            int trophies = CountPlacedModel(FurnitureType.BossTrophy);
            int dummies = CountPlacedModel(FurnitureType.TrainingDummy);
            int defPwr = GuildInvasionRules.ComputeDefensePower(guild, trophies, dummies);
            int threat = GuildInvasionRules.ComputeThreatPower(guild);
            GUI.Label(new Rect(x, y, iw, 52f * s),
                Loc.T($"Defensa actual: {defPwr} (aventureros + {trophies} trofeos + {dummies} muñecos)\nAmenaza estimada de horda (Día {guild.Day}): {threat}",
                      $"Current defense: {defPwr} (roster + {trophies} trophies + {dummies} dummies)\nEstimated horde threat (Day {guild.Day}): {threat}"),
                UiTheme.WindowText);
            y += 66f * s;
            if (GUI.Button(new Rect(x, y, iw, 36f * s), Loc.T("¡Defender el Pueblo de la Invasión!", "Defend the Town from Invasion!"), UiTheme.Button))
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

        if (!string.IsNullOrEmpty(licensesFeedback))
            GUI.Label(new Rect(x, box.yMax - pad - 60f * s, iw, 28f * s), licensesFeedback, UiTheme.WindowSmall);

        if (GUI.Button(new Rect(box.xMax - pad - 110f * s, box.yMax - pad - 28f * s, 110f * s, 28f * s), Loc.T("Cerrar [F3]", "Close [F3]"), UiTheme.Button))
        {
            showLicensesPanel = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
}

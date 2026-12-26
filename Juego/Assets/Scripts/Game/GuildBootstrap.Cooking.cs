using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive Guild Kitchen & Trades Panel (F5):
// - Cook elaborated buff dishes using the CookFlameSession minigame (high score boosts buff duration!).
// - Craft Purifier Seals using the AlchemistCauldronSession minigame (high score grants +1 bonus Seal!).
// - Practice Tailor (TailorSeamSession) & Tanner (TannerCutSession) minigames for XP & quality.
public partial class GuildBootstrap
{
    const int PracticeCost = 10; // scraps spent on each practice piece
    bool showTradesPanel;
    string tradesFeedback;

    void UpdateTradesShortcut()
    {
        var k = Keyboard.current;
        if (k == null || CraftingMinigameHud.IsOpen) return;
        if (k.f5Key.wasPressedThisFrame && !showMainMenu && !showCreator && !showPause)
        {
            showTradesPanel = !showTradesPanel;
            tradesFeedback = null;
            Cursor.lockState = showTradesPanel ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = showTradesPanel;
        }
        else if (showTradesPanel && k.escapeKey.wasPressedThisFrame)
        {
            showTradesPanel = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    void DrawTradesPanel()
    {
        if (!showTradesPanel || guild == null) return;
        float s = UiTheme.Scale;
        float w = 520f * s, h = 500f * s;
        var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);

        float pad = 16f * s, x = box.x + pad, y = box.y + pad, iw = w - pad * 2f;
        GUI.Label(new Rect(x, y, iw, 28f * s), Loc.T("[ Cocina y Oficios · Minijuegos ]", "[ Kitchen & Trades · Minigames ]"), UiTheme.WindowTitle);
        y += 34f * s;

        GUI.Label(new Rect(x, y, iw, 22f * s), guild.PlayerMainJobLevel(MainJob.Cook) > 0
            ? Loc.T("Cocina (comidas con buffs · Minijuego de Llama):", "Kitchen (buff meals · Flame Control):")
            : Loc.T("Cocina: necesitas el Libro de Cocinero Principiante.", "Kitchen: you need the Beginner Cook's Book."), UiTheme.WindowSmall);
        y += 24f * s;

        (string id, string label, int cost, bool elaborated)[] dishes =
        {
            (NeedsTuning.BreadId, Loc.T("Pan básico (sin buff)", "Basic Bread (no buff)"), 12, false),
            (SurvivalTuning.StewId, Loc.T("Estofado (+15% Vida, +12% Fue)", "Hearty Stew (+15% HP, +12% Str)"), 35, true),
            (SurvivalTuning.RoastId, Loc.T("Asado (+20% Res, +10% Crít)", "Hunter's Roast (+20% Sta, +10% Crit)"), 40, true),
            (SurvivalTuning.ArcaneSoupId, Loc.T("Sopa Arcana (+20% Maná, +25% Reg)", "Arcane Soup (+20% MP, +25% Reg)"), 45, true),
            (SurvivalTuning.FeastId, Loc.T("Banquete (+12% Fue, +15% Res/MP)", "Guild Feast (+12% Str, +15% Sta/MP)"), 75, true),
        };

        int cookLv = guild.PlayerMainJobLevel(MainJob.Cook);
        foreach (var d in dishes)
        {
            GUI.enabled = cookLv > 0 && guild.Copper >= d.cost;
            if (GUI.Button(new Rect(x, y, iw, 26f * s), $"{d.label} · {d.cost}c", UiTheme.Button))
            {
                var dish = d;
                CraftingMinigameHud.Open(new CookFlameSession(cookLv, dish.elaborated), Loc.T("Cocina · Control de Llama", "Cook · Flame Control"), done =>
                {
                    if (guild.Copper >= dish.cost)
                    {
                        guild.Copper -= dish.cost;
                        guild.PlayerGear.AddResource(dish.id, 1);
                        guild.GainPlayerMainJobExperience(MainJob.Cook, dish.elaborated ? 24 : 10);
                        GuildSfx.PlayCoinClink();
                        tradesFeedback = Loc.T(
                            $"¡Cocinaste {dish.label}! ({done.Quality} · {done.NormalizedScore * 100f:0}%)",
                            $"Cooked {dish.label}! ({done.Quality} · {done.NormalizedScore * 100f:0}%)");
                        Save();
                    }
                });
            }
            GUI.enabled = true;
            y += 30f * s;
        }

        y += 8f * s;
        GUI.Label(new Rect(x, y, iw, 22f * s), Loc.T("Alquimia, Sastrería y Curtiduría:", "Alchemy, Tailor & Tanner:"), UiTheme.WindowSmall);
        y += 24f * s;

        int alchLv = guild.PlayerMainJobLevel(MainJob.Alchemist);
        GUI.enabled = alchLv > 0 && guild.Copper >= 15;
        if (GUI.Button(new Rect(x, y, iw, 28f * s), Loc.T("Alquimia · Destilar Sello Purificador (15c)", "Alchemy · Brew Purifier Seal (15c)"), UiTheme.Button))
        {
            CraftingMinigameHud.Open(new AlchemistCauldronSession(alchLv, 1), Loc.T("Alquimia · Caldero", "Alchemy · Cauldron"), done =>
            {
                int bonus = done is AlchemistCauldronSession al ? al.BonusUnits : 0;
                if (guild.Copper >= 15)
                {
                    guild.Copper -= 15;
                    guild.PlayerGear.AddResource(CoreRules.PurifierSealId, 1 + bonus);
                    guild.GainPlayerMainJobExperience(MainJob.Alchemist, 20);
                    GuildSfx.PlayGachaChime(bonus > 0 ? Rarity.Rare : Rarity.Common);
                    tradesFeedback = Loc.T(
                        $"Destilado: +{1 + bonus} Sello(s) Purificador(es) ({done.Quality})",
                        $"Brewed: +{1 + bonus} Purifier Seal(s) ({done.Quality})");
                    Save();
                }
            });
        }
        GUI.enabled = true;
        y += 32f * s;

        float half = (iw - 8f * s) * 0.5f;
        int tailorLv = guild.PlayerMainJobLevel(MainJob.Tailor);
        GUI.enabled = tailorLv > 0 && guild.Copper >= PracticeCost;
        if (GUI.Button(new Rect(x, y, half, 28f * s), Loc.T($"Sastrería · Práctica ({PracticeCost}c)", $"Tailor · Practice ({PracticeCost}c)"), UiTheme.Button))
        {
            CraftingMinigameHud.Open(new TailorSeamSession(tailorLv, Rarity.Common), Loc.T("Sastrería · Costura de Patrón", "Tailor · Seam Pattern"), done =>
            {
                if (guild.Copper < PracticeCost) return;
                guild.Copper -= PracticeCost;
                guild.GainPlayerMainJobExperience(MainJob.Tailor, 18 + (done.Quality == CraftQuality.Masterwork ? 12 : 0));
                tradesFeedback = Loc.T($"Costura completada: {done.Quality} ({done.NormalizedScore * 100f:0}%)", $"Seam completed: {done.Quality} ({done.NormalizedScore * 100f:0}%)");
                Save();
            });
        }
        int tannerLv = guild.PlayerMainJobLevel(MainJob.Tanner);
        GUI.enabled = tannerLv > 0 && guild.Copper >= PracticeCost;
        if (GUI.Button(new Rect(x + half + 8f * s, y, half, 28f * s), Loc.T($"Curtiduría · Práctica ({PracticeCost}c)", $"Tanner · Practice ({PracticeCost}c)"), UiTheme.Button))
        {
            CraftingMinigameHud.Open(new TannerCutSession(tannerLv, Rarity.Common), Loc.T("Curtiduría · Corte de Cuero", "Tanner · Hide Cut"), done =>
            {
                if (guild.Copper < PracticeCost) return;
                guild.Copper -= PracticeCost;
                guild.GainPlayerMainJobExperience(MainJob.Tanner, 18 + (done.Quality == CraftQuality.Masterwork ? 12 : 0));
                tradesFeedback = Loc.T($"Corte completado: {done.Quality} ({done.NormalizedScore * 100f:0}%)", $"Cut completed: {done.Quality} ({done.NormalizedScore * 100f:0}%)");
                Save();
            });
        }
        GUI.enabled = true;
        y += 38f * s;

        GUI.Label(new Rect(x, y, iw, 20f * s),
            Loc.T($"Taberna Viva · Manchas activas: {TavernService.ActiveMessCount}/{TavernServiceState.MaxMesses}",
                  $"Living Tavern · Active messes: {TavernService.ActiveMessCount}/{TavernServiceState.MaxMesses}"), UiTheme.WindowSmall);
        y += 22f * s;
        GUI.enabled = !TavernService.HasWaiter && guild.Copper >= TavernServiceState.WaiterHireCost;
        if (GUI.Button(new Rect(x, y, half, 26f * s),
            TavernService.HasWaiter ? Loc.T("Ayudante contratado", "Waiter hired") : Loc.T($"Contratar ayudante ({Currency.Format(TavernServiceState.WaiterHireCost)})", $"Hire waiter ({Currency.Format(TavernServiceState.WaiterHireCost)})"), UiTheme.Button))
        {
            if (TavernService.HireWaiter(guild))
            {
                GuildSfx.PlayCoinClink();
                tradesFeedback = Loc.T("¡Ayudante contratado! Limpiará la taberna automáticamente.", "Waiter hired! Will auto-clean the tavern.");
                Save();
            }
        }
        GUI.enabled = true;
        if (GUI.Button(new Rect(x + half + 8f * s, y, half, 26f * s), Loc.T("Servir plato cocinado", "Serve cooked dish"), UiTheme.Button))
        {
            string[] order = { SurvivalTuning.FeastId, SurvivalTuning.ArcaneSoupId, SurvivalTuning.RoastId, SurvivalTuning.StewId, NeedsTuning.BreadId };
            bool servedAny = false;
            // Only who is in town can sit down: those out on a mission do not pay for a meal here.
            var diners = System.Array.ConvertAll(System.Array.FindAll(NpcsThisFrame(), n => n && !n.PlayerAvatar && n.Current != AdventurerNpc.State.OnMission), n => n.Data);
            foreach (var dishId in order)
            {
                var (served, earned) = TavernService.ServeDish(dishId, guild, diners);
                if (!served) continue;
                servedAny = true;
                GuildSfx.PlayCoinClink();
                tradesFeedback = Loc.T($"¡Plato servido! Ganaste +{earned}c.", $"Dish served! Earned +{earned}c.");
                Save();
                break;
            }
            if (!servedAny) tradesFeedback = Loc.T("No tienes platos cocinados, o nadie con hambre puede pagarlos.", "No cooked dishes, or nobody hungry can pay for them.");
        }
        y += 32f * s;

        if (!string.IsNullOrEmpty(tradesFeedback))
            GUI.Label(new Rect(x, y, iw, 34f * s), tradesFeedback, UiTheme.WindowText);

        if (GUI.Button(new Rect(box.xMax - pad - 110f * s, box.yMax - pad - 28f * s, 110f * s, 28f * s), Loc.T("Cerrar [F5]", "Close [F5]"), UiTheme.Button))
        {
            showTradesPanel = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
}

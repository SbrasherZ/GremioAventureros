using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class GuildBootstrap
{
    bool showEnchantingPanel;
    bool enchantProtectCrystal;
    string enchantStatus;
    float enchantStatusUntil;
    WeaponFamily forgeFamily = WeaponFamily.Gauntlets;
    Rarity forgeRarity = Rarity.Common;

    void UpdateEnchantingShortcut()
    {
        var k = Keyboard.current;
        if (k != null && k.f9Key.wasPressedThisFrame && !building && !showCreator && !showClassMenu)
        {
            showEnchantingPanel = !showEnchantingPanel;
            if (showEnchantingPanel)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }

    void DrawEnchantingPanel()
    {
        if (!showEnchantingPanel || guild == null) return;
        float s = UiTheme.Scale;
        float pw = Mathf.Min(Mathf.Round(520f * s), Screen.width - 40f);
        float ph = Mathf.Min(Mathf.Round(420f * s), Screen.height - 40f);
        var rect = new Rect((Screen.width - pw) * 0.5f, (Screen.height - ph) * 0.5f, pw, ph);

        GUILayout.BeginArea(rect, UiTheme.Window);
        GUILayout.Label(Loc.T("FORJA RÚNICA Y TEMPLE (F9)", "RUNIC FORGE & TEMPERING (F9)"), UiTheme.WindowTitle);
        var setBonus = ArmourSetRules.Evaluate(guild.PlayerGear?.Armour);
        if (setBonus.DominantSet != ArmourSetKind.None)
            GUILayout.Label(Loc.T($"Conjunto activo: {ArmourSetRules.Name(setBonus.DominantSet)} ({setBonus.Pieces}/4)", $"Active set: {ArmourSetRules.Name(setBonus.DominantSet, true)} ({setBonus.Pieces}/4)"), UiTheme.WindowSmall);
        else
            GUILayout.Label(Loc.T("Conjunto activo: ninguno (equipa 2 o 4 piezas del mismo peso)", "Active set: none (equip 2 or 4 pieces of the same weight)"), UiTheme.WindowSmall);

        GUILayout.Space(8f * s);
        var main = guild.PlayerGear?.MainHand?.Weapon;
        if (main == null)
        {
            GUILayout.Label(Loc.T("Equipa un arma en tu mano principal para templarla o encantarla.", "Equip a main-hand weapon to temper or enchant it."), UiTheme.WindowSmall);
        }
        else
        {
            int t = main.History?.TemperLevel ?? 0;
            string ep = WeaponHistoryRules.Epithet(main, Loc.IsEnglish);
            GUILayout.Label($"{DisplayText.WeaponName(main)} {(t > 0 ? $"+{t}" : "")}", UiTheme.WindowTitle);
            if (!string.IsNullOrEmpty(ep)) GUILayout.Label(ep, UiTheme.WindowSmall);
            GUILayout.Label(Loc.T($"Daño por temple: +{t * 6}% · Monedas del Jefe: {Currency.Format(guild.PlayerCopper)}", $"Temper dmg: +{t * 6}% · Coins: {Currency.Format(guild.PlayerCopper)}"), UiTheme.WindowSmall);

            enchantProtectCrystal = GUILayout.Toggle(enchantProtectCrystal, Loc.T($" Cristal protector (+{EnchantTuning.ProtectionCrystalCost}c evita bajar nivel)", $" Protection crystal (+{EnchantTuning.ProtectionCrystalCost}c prevents downgrade)"));

            int nextCost = EnchantRules.TemperCost(t) + (enchantProtectCrystal ? EnchantTuning.ProtectionCrystalCost : 0);
            if (t < WeaponHistoryRules.MaxTemperLevel && GUILayout.Button(Loc.T($"Templar a +{t + 1} ({Currency.Format(nextCost)})", $"Temper to +{t + 1} ({Currency.Format(nextCost)})"), UiTheme.Button))
            {
                int copper = guild.PlayerCopper;
                var res = EnchantRules.TryTemper(main, ref copper, rng, enchantProtectCrystal);
                guild.PlayerCopper = copper;
                enchantStatus = res switch
                {
                    EnchantResult.Success => Loc.T($"¡Éxito! Tu arma ahora es +{main.History.TemperLevel}", $"Success! Weapon is now +{main.History.TemperLevel}"),
                    EnchantResult.FailedSafe => Loc.T("Falló el temple (cristal protegió / nivel ajustado).", "Temper failed."),
                    EnchantResult.NotEnoughCopper => Loc.T("No tienes suficiente cobre.", "Not enough copper."),
                    _ => Loc.T("No se pudo templar.", "Cannot temper."),
                };
                enchantStatusUntil = Time.unscaledTime + 4f;
                if (res == EnchantResult.Success) Save();
            }

            GUILayout.Space(8f * s);
            GUILayout.Label(Loc.T($"Infundir runa elemental ({Currency.Format(EnchantTuning.InfuseCopperCost)}):", $"Infuse elemental rune ({Currency.Format(EnchantTuning.InfuseCopperCost)}):"), UiTheme.WindowSmall);
            GUILayout.BeginHorizontal();
            Element[] opts = { Element.Fire, Element.Ice, Element.Lightning, Element.Light, Element.Dark };
            for (int i = 0; i < opts.Length; i++)
            {
                if (GUILayout.Button(DisplayText.Of(opts[i]), UiTheme.Button))
                {
                    int copper = guild.PlayerCopper;
                    var res = EnchantRules.InfuseElement(main, opts[i], ref copper);
                    guild.PlayerCopper = copper;
                    enchantStatus = res == EnchantResult.Success
                        ? Loc.T($"¡Arma imbuida con {DisplayText.Of(opts[i])}!", $"Weapon infused with {DisplayText.Of(opts[i])}!")
                        : Loc.T("No tienes suficiente cobre.", "Not enough copper.");
                    enchantStatusUntil = Time.unscaledTime + 4f;
                    if (res == EnchantResult.Success) Save();
                }
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(10f * s);
        GUILayout.Label(Loc.T("FORJAR ARMA (todas las familias, incl. Luchador):", "FORGE WEAPON (all families, incl. Brawler):"), UiTheme.WindowTitle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("<", UiTheme.Button, GUILayout.Width(32f * s)))
            forgeFamily = (WeaponFamily)(((int)forgeFamily + WeaponCrafting.CraftableFamilies.Length - 1) % WeaponCrafting.CraftableFamilies.Length);
        GUILayout.Label(DisplayText.Of(forgeFamily), UiTheme.WindowSmall);
        if (GUILayout.Button(">", UiTheme.Button, GUILayout.Width(32f * s)))
            forgeFamily = (WeaponFamily)(((int)forgeFamily + 1) % WeaponCrafting.CraftableFamilies.Length);
        if (GUILayout.Button(DisplayText.Of(forgeRarity), UiTheme.Button, GUILayout.Width(110f * s)))
            forgeRarity = (Rarity)(((int)forgeRarity + 1) % 3);
        GUILayout.EndHorizontal();
        var forgeRecipe = WeaponCrafting.RecipeFor(forgeRarity);
        if (forgeRecipe != null)
        {
            if (GUILayout.Button(Loc.T($"Forjar {DisplayText.Of(forgeFamily)} ({Currency.Format(forgeRecipe.CopperCost * 3)} · Minijuego)", $"Forge {DisplayText.Of(forgeFamily)} ({Currency.Format(forgeRecipe.CopperCost * 3)} · Minigame)"), UiTheme.Button))
            {
                var fam = forgeFamily;
                var rar = forgeRarity;
                int bsLv = guild.PlayerMainJobLevel(MainJob.Blacksmith);
                CraftingMinigameHud.Open(new BlacksmithRingSession(rar, bsLv, guild.HasLicense(GuildLicense.RoyalForge)), Loc.T("Herrería · Anillos de Forja", "Blacksmith · Forge Rings"), done =>
                {
                    var forged = WeaponCrafting.Forge(guild, fam, rar, rng, forceFromCopperOnly: true);
                    if (forged != null)
                    {
                        var hist = WeaponHistoryRules.Ensure(forged);
                        int bonusTemper = done.Quality == CraftQuality.Masterwork ? 2 : done.Quality == CraftQuality.Refined ? 1 : 0;
                        hist.TemperLevel = Mathf.Min(WeaponHistoryRules.MaxTemperLevel, hist.TemperLevel + bonusTemper);
                        enchantStatus = Loc.T(
                            $"¡Forjada ({done.Quality} · {done.NormalizedScore * 100f:0}% · +{hist.TemperLevel}): {DisplayText.WeaponName(forged)}!",
                            $"Forged ({done.Quality} · {done.NormalizedScore * 100f:0}% · +{hist.TemperLevel}): {DisplayText.WeaponName(forged)}!");
                        Save();
                    }
                    else
                    {
                        enchantStatus = Loc.T("No tienes suficiente cobre o nivel de Herrería.", "Not enough copper or Blacksmith level.");
                    }
                    enchantStatusUntil = Time.unscaledTime + 5f;
                });
            }
        }

        if (!string.IsNullOrEmpty(enchantStatus) && Time.unscaledTime < enchantStatusUntil)
        {
            GUILayout.Space(6f * s);
            GUILayout.Label(enchantStatus, UiTheme.WindowSmall);
        }

        GUILayout.FlexibleSpace();
        if (GUILayout.Button(Loc.T("Cerrar", "Close"), UiTheme.Button))
            showEnchantingPanel = false;
        GUILayout.EndArea();
        UiTheme.Corners(rect);
    }
}

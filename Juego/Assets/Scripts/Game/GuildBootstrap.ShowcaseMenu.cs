using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Permanent guild Shop Counter showcase window opened with E at the counter without pausing the simulation.
public partial class GuildBootstrap
{
    const float ShowcaseMenuWidth = 760f;
    const float ShowcaseMenuHeight = 520f;
    const float ShowcasePriceWidth = 96f;
    const float ShowcaseBuyButtonWidth = 92f;
    const float ShowcaseBulkButtonWidth = 58f;
    const int ShowcaseBulkUnits = 10;

    static readonly string[] ShowcaseTabNames = { "Recursos", "Libros de trabajo", "Utensilios" };

    bool showShowcaseMenu;
    ShowcaseTab showcaseTab = ShowcaseTab.Resources;
    Vector2 showcaseScroll;
    string showcaseFeedback;

    public bool ShowcaseMenuShown => showShowcaseMenu;

    bool ShowcaseMenuOpen(Keyboard keyboard)
    {
        if (showShowcaseMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseShowcaseMenu();
            return true;
        }

        if (!building && !NearGate() && !(AtCounter && HasCounterRequest) && !(BossRole && AtCounterFacing)
            && !AtBossChair && !AtStorage && AtShopCounter && keyboard.eKey.wasPressedThisFrame)
        {
            OpenShowcaseMenu();
            return true;
        }
        return false;
    }

    void OpenShowcaseMenu()
    {
        if (showShowcaseMenu) return;
        showShowcaseMenu = true;
        showcaseScroll = Vector2.zero;
        showcaseFeedback = null;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseShowcaseMenu()
    {
        if (!showShowcaseMenu) return;
        showShowcaseMenu = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    string ShowcaseCannotBuyReason(Resource r, int units)
    {
        if (guild == null || r == null || units <= 0) return "No disponible";
        if (AdventurerMode && !guild.GuildShopOpen)
            return "Tienda cerrada (sin recepcionista)";
        if (r.Id == ShowcaseTuning.CanteenId
            && guild.PlayerGear.CountResource(ShowcaseTuning.CanteenId) + units > ShowcaseTuning.CanteenCarry)
            return $"Máximo {ShowcaseTuning.CanteenCarry} cantimploras en la mochila";
        if (guild.PlayerGear.RoomFor(r.Id) < units)
            return "Sin espacio en la mochila";
        long total = (long)guild.ShowcasePlayerPrice(r) * units;
        int money = AdventurerMode ? (guild.PlayerAdventurer?.Copper ?? 0) : guild.Copper;
        if (money < total)
            return AdventurerMode ? "No te alcanzan las monedas" : "No alcanza la caja del gremio";
        return null;
    }

    void BuyShowcaseItem(Resource r, int units)
    {
        if (guild == null || r == null || units <= 0) return;
        if (!guild.BuyFromShowcase(r, units)) return;
        int paid = guild.ShowcasePlayerPrice(r) * units;
        string itemLabel = units == 1 ? r.Unit : $"{units} {r.Units}";
        showcaseFeedback = $"Compraste {itemLabel} por {Currency.Format(paid)}.";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void DrawShowcaseMenu()
    {
        if (!showShowcaseMenu || guild == null) return;
        EnsureBossMenuStyles();

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(ShowcaseMenuWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(ShowcaseMenuHeight * s), Screen.height - 40f);
        float tabH = Mathf.Round(BossTabHeight * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        float priceW = Mathf.Round(ShowcasePriceWidth * s);
        float buyW = Mathf.Round(ShowcaseBuyButtonWidth * s);
        float bulkW = Mathf.Round(ShowcaseBulkButtonWidth * s);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        bool switchToWeapons = false;
        GUILayout.BeginArea(area, pauseBoxStyle);
        GUILayout.Label("[ Mostrador de Tienda ]", pauseTitleStyle);
        GUILayout.Space(Mathf.Round(6f * s));

        GUILayout.BeginHorizontal();
        for (int i = 0; i < ShowcaseTabNames.Length; i++)
        {
            var tab = (ShowcaseTab)i;
            GUI.contentColor = tab == showcaseTab ? UiTheme.AccentColor : Color.white;
            if (UiTheme.FitButton(ShowcaseTabNames[i], UiTheme.Button, tabH))
            {
                showcaseTab = tab;
                showcaseScroll = Vector2.zero;
                showcaseFeedback = null;
            }
        }
        GUI.contentColor = Color.white;
        if (BossRole && UiTheme.FitButton("Armas en venta", UiTheme.Button, tabH))
            switchToWeapons = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));

        string moneyLine = AdventurerMode
            ? $"Tus monedas: {Currency.Format(guild.PlayerAdventurer?.Copper ?? 0)} · huecos libres en mochila: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize}"
            : $"Caja del gremio: {Currency.Format(guild.Copper)} · huecos libres en mochila: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize} · al costo de la Corona";
        GUILayout.Label(moneyLine, pauseHeadingStyle);

        if (AdventurerMode && !guild.GuildShopOpen)
        {
            GUI.contentColor = UiTheme.WarningColor;
            GUILayout.Label("La tienda está cerrada: no hay recepcionista atendiendo.", pauseHeadingStyle);
            GUI.contentColor = Color.white;
        }
        if (!string.IsNullOrEmpty(showcaseFeedback))
        {
            GUI.contentColor = UiTheme.AccentColor;
            GUILayout.Label(showcaseFeedback, pauseBodyStyle);
            GUI.contentColor = Color.white;
        }

        GUILayout.Space(Mathf.Round(6f * s));
        var items = guild.ShowcaseItems(showcaseTab);
        if (items.Count == 0)
        {
            GUILayout.Label("No hay artículos disponibles en esta pestaña.", pauseBodyStyle);
            GUILayout.FlexibleSpace();
        }
        else
        {
            showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            bool showBulk = showcaseTab == ShowcaseTab.Resources;
            for (int i = 0; i < items.Count; i++)
            {
                var r = items[i];
                int unitPrice = guild.ShowcasePlayerPrice(r);
                string reason1 = ShowcaseCannotBuyReason(r, 1);
                bool canBuy1 = reason1 == null;
                string reason10 = showBulk ? ShowcaseCannotBuyReason(r, ShowcaseBulkUnits) : null;
                bool canBuy10 = showBulk && reason10 == null;
                string label = !string.IsNullOrEmpty(r.Unit) ? Capital(r.Unit) : ResourceText.Name(guild, r.Id);
                if (r.Id == ShowcaseTuning.CanteenId)
                    label += $" ({guild.PlayerGear.CountResource(ShowcaseTuning.CanteenId)}/{ShowcaseTuning.CanteenCarry})";

                GUILayout.BeginHorizontal();
                GUILayout.Label(label, pauseBodyStyle, GUILayout.ExpandWidth(true));
                GUILayout.Label(Currency.Format(unitPrice), pauseHeadingStyle, GUILayout.Width(priceW));

                bool prevEnabled = GUI.enabled;
                GUI.enabled = canBuy1;
                if (UiTheme.FitButton("Comprar", canBuy1 ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canBuy1)
                    BuyShowcaseItem(r, 1);
                if (showBulk)
                {
                    GUI.enabled = canBuy10;
                    if (UiTheme.FitButton($"x{ShowcaseBulkUnits}", canBuy10 ? UiTheme.Button : UiTheme.ButtonOff, bulkW, btnH) && canBuy10)
                        BuyShowcaseItem(r, ShowcaseBulkUnits);
                }
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();

                if (reason1 != null)
                {
                    GUI.contentColor = UiTheme.WarningColor;
                    GUILayout.Label(reason1, UiTheme.WindowSmall);
                    GUI.contentColor = Color.white;
                }
                GUILayout.Space(Mathf.Round(4f * s));
            }
            GUILayout.EndScrollView();
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton("Cerrar", UiTheme.Button, closeW, btnH))
            CloseShowcaseMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        UiTheme.Corners(area);

        if (switchToWeapons)
        {
            CloseShowcaseMenu();
            OpenStorageWeaponsTab();
        }
    }
}

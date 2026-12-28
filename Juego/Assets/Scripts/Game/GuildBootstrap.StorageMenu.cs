using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild storage window for weapons and resources, opened with E at the display stand without pausing the simulation.
public partial class GuildBootstrap
{
    const float StorageSmallButtonWidth = 28f;
    const float StorageTakeOffButtonWidth = 72f;
    const int StorageToBagUnits = 10;
    const float StorageSmeltButtonWidth = 176f;
    const double SalePriceStepShare = 0.1;

    enum StorageTab { Weapons, Resources, Smelting, Ammo, Armour, Alchemy }

    static string StorageTabLabel(StorageTab tab) => tab switch
    {
        StorageTab.Weapons => Loc.T("Armas", "Weapons"),
        StorageTab.Resources => Loc.T("Recursos", "Resources"),
        StorageTab.Smelting => Loc.T("Fundición", "Smelting"),
        StorageTab.Ammo => Loc.T("Munición", "Ammo"),
        StorageTab.Armour => Loc.T("Armaduras", "Armour"),
        StorageTab.Alchemy => Loc.T("Alquimia", "Alchemy"),
        _ => "",
    };

    bool showStorageMenu;
    bool storageAlchemyOnly;
    StorageTab storageTab = StorageTab.Weapons;
    Vector2 storageSmeltingScroll;
    Vector2 storageAlchemyScroll;
    string smeltFeedback;
    string alchemyFeedback;
    bool alchemyWithGuildStock;

    bool StorageMenuOpen(Keyboard keyboard)
    {
        if (showStorageMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseStorageMenu();
            return true;
        }

        bool canOpenBossStorage = BossRole && AtStorage;
        bool canOpenAdventurerSmelt = AdventurerMode && AtStorage;
        if (!building && !NearGate() && !(AtCounter && HasCounterRequest) && !(BossRole && AtCounterFacing) && !AtBossChair && keyboard.eKey.wasPressedThisFrame)
        {
            if (AtAlchemyFacing)
            {
                OpenStorageAlchemyTab();
                return true;
            }
            if (canOpenBossStorage || canOpenAdventurerSmelt)
            {
                if (canOpenBossStorage) storageTab = FetchingForCustomer ? (PendingWish.ForWeapon ? StorageTab.Weapons : StorageTab.Armour) : NearStorageTab();
                OpenStorageMenu();
                return true;
            }
        }
        return false;
    }

    void OpenStorageAlchemyTab()
    {
        storageAlchemyOnly = true;
        storageTab = StorageTab.Alchemy;
        OpenStorageMenu();
    }

    void OpenStorageWeaponsTab()
    {
        storageAlchemyOnly = false;
        storageTab = StorageTab.Weapons;
        OpenStorageMenu();
    }

    void OpenStorageMenu()
    {
        if (showStorageMenu) return;
        showStorageMenu = true;
        ForgetGoods();
        storageSmeltingScroll = Vector2.zero;
        storageAlchemyScroll = Vector2.zero;
        smeltFeedback = null;
        fletchFeedback = null;
        alchemyFeedback = null;
        craftResult = null;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseStorageMenu()
    {
        if (!showStorageMenu) return;
        showStorageMenu = false;
        storageAlchemyOnly = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void DrawStorageMenu()
    {
        if (!showStorageMenu) return;
        EnsureBossMenuStyles(); // the crafts' lists
        var r = HudKit.BeginMenu(GoodsWidth, GoodsHeight, AdventurerMode ? Loc.T("Taller", "Workshop") : storageAlchemyOnly ? Loc.T("Mesa de alquimia", "Alchemy table") : Loc.T("Almacén", "Storeroom"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(68f), r.width - P(52f), r.height - P(88f));

        var tabs = AdventurerMode ? new[] { StorageTab.Smelting, StorageTab.Armour, StorageTab.Alchemy } // the rest is the guild's
            : storageAlchemyOnly ? new[] { StorageTab.Alchemy } : new[] { StorageTab.Resources, StorageTab.Weapons, StorageTab.Armour };
        if (Array.IndexOf(tabs, storageTab) < 0) storageTab = tabs[tabs.Length > 1 && !AdventurerMode ? 1 : 0];
        if (tabs.Length > 1)
        {
            var now = tabs[HudKit.Tabs(page.x, r.y + P(24f), Array.ConvertAll(tabs, StorageTabLabel), Array.IndexOf(tabs, storageTab))];
            if (now != storageTab) { storageTab = now; ForgetGoods(); }
        }

        if (AdventurerMode || storageAlchemyOnly)
        {
            GUILayout.BeginArea(page);
            if (storageTab == StorageTab.Armour) DrawStorageArmourTab();
            else if (storageTab == StorageTab.Alchemy) DrawStorageAlchemyTab();
            else DrawStorageSmeltingTab();
            GUILayout.EndArea();
        }
        else DrawStoreroom(page, r.y + P(24f));
        HudKit.EndMenu();
        if (close) CloseStorageMenu();
    }

    void DrawStoreroom(Rect page, float top)
    {
        string holds = storageTab switch
        {
            StorageTab.Weapons => Loc.T($"{guild.Storage.Count} de {guild.WeaponStorageCapacity} armas", $"{guild.Storage.Count} of {guild.WeaponStorageCapacity} weapons"),
            StorageTab.Armour => Loc.T($"{guild.ArmourStorage.Count} de {guild.ArmourStorageCapacity} armaduras", $"{guild.ArmourStorage.Count} of {guild.ArmourStorageCapacity} pieces"),
            _ => Loc.T($"{guild.StockUnits} de {guild.StockCapacity} recursos", $"{guild.StockUnits} of {guild.StockCapacity} resources"),
        };
        HudKit.Text(new Rect(page.x, top, page.width - P(110f), P(28f)), holds + "     " + Loc.T($"Caja {Currency.Format(guild.Copper)}", $"Coffers {Currency.Format(guild.Copper)}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);

        var line = new Rect(page.x + P(5f), page.yMax - P(34f), P(330f), P(34f));
        if (storageTab == StorageTab.Resources)
        {
            if (guild.SaleValue > 0)
            {
                page.yMax -= P(44f);
                if (HudKit.Button(line, Loc.T($"Vender a la Corona · {Currency.Format(guild.SaleValue)}", $"Sell to the Crown · {Currency.Format(guild.SaleValue)}"), HudKit.Look.Gold)) SellResourcesToCrown();
            }
            DrawGoods(page, StoredResources(), Loc.T("No hay recursos en el almacén ni en tu mochila.", "No resources in storage or your bag."));
            return;
        }

        bool weapons = storageTab == StorageTab.Weapons;
        if (ActiveTradeRequest is { Fetching: true } req && req.Offer.Wish is Wish wish && wish.ForWeapon == weapons)
        {
            HudKit.Fit(new Rect(page.x, page.y, page.width, P(24f)), Loc.T($"{wish.Customer.ShownName} busca: {WishShort(wish)}", $"{wish.Customer.ShownName} wants: {WishShort(wish)}"), 16f, HudKit.Gold, big: true);
            page.yMin += P(32f);
        }
        if (weapons)
        {
            int count = 0, cost = 0;
            foreach (var w in guild.Storage)
            {
                if (w == null || w.AppraisedValue != null) continue;
                count++;
                cost += guild.AppraisalCostOf(w);
            }
            if (count > 0)
            {
                page.yMax -= P(44f);
                if (HudKit.Button(line, Loc.T($"Tasar todo ({count}) · {Currency.Format(cost)}", $"Appraise all ({count}) · {Currency.Format(cost)}"))) AppraiseAllInStorage();
            }
            DrawGoods(page, StoredWeapons(), Loc.T("No hay armas en el almacén ni en tu mochila.", "No weapons in storage or your bag."));
            return;
        }
        var goods = new List<Good>();
        ForCustomer(goods, false);
        StoredArmour(goods);
        foreach (var offer in guild.ArmourSaleList.ToList()) ArmourOnSale(goods, offer);
        DrawGoods(page, goods, Loc.T("No hay armaduras guardadas.", "No armour stored."));
    }

    void AppraiseAllInStorage()
    {
        bool any = false;
        Weapon firstUnpaid = null;
        foreach (var w in guild.Storage)
        {
            if (w == null || w.AppraisedValue != null) continue;
            if (guild.Appraise(w, rng))
            {
                Log(Loc.IsEnglish ? $"Appraised: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}" : $"Tasado: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}", LogTab.Sales);
                any = true;
            }
            else
            {
                firstUnpaid ??= w;
                break;
            }
        }
        if (any) Save();
        else if (firstUnpaid != null)
            Log(Loc.IsEnglish ? $"Not enough coin to appraise ({Currency.Format(guild.AppraisalCostOf(firstUnpaid))})" : $"Falta dinero para tasar ({Currency.Format(guild.AppraisalCostOf(firstUnpaid))})", LogTab.Sales);
    }

    int CrownWeaponOffer(Weapon w) => guild.CrownOffer(w);

    void AdjustSalePrice(SaleOffer offer, int direction)
    {
        if (offer?.Weapon == null) return;
        int step = Math.Max(1, (int)Math.Round(offer.Price * SalePriceStepShare));
        int next = Math.Max(1, offer.Price + direction * step);
        if (next == offer.Price) return;
        offer.Price = next;
        Log(Loc.IsEnglish ? $"Price for {DisplayText.WeaponName(offer.Weapon)}: {Currency.Format(offer.Price)}" : $"Precio de {DisplayText.WeaponName(offer.Weapon)}: {Currency.Format(offer.Price)}", LogTab.Sales);
        Save();
    }

    static string SmeltButtonLabel(int ingots) => Loc.IsEnglish
        ? (ingots == 1 ? "Smelt (1 ingot)" : $"Smelt ({ingots} ingots)")
        : (ingots == 1 ? "Fundir (1 lingote)" : $"Fundir ({ingots} lingotes)");

    static string SmeltResultMessage(SmeltOutcome outcome) => Loc.IsEnglish
        ? (outcome.Ingots == 1
            ? $"Smelted {outcome.OreUsed} ore into 1 ingot"
            : $"Smelted {outcome.OreUsed} ore into {outcome.Ingots} ingots")
        : (outcome.Ingots == 1
            ? $"Fundiste {outcome.OreUsed} minerales en 1 lingote"
            : $"Fundiste {outcome.OreUsed} minerales en {outcome.Ingots} lingotes");

    string SmeltResourceLabel(string resourceId)
    {
        string name = ResourceText.Name(guild, resourceId, plural: true);
        if (!string.IsNullOrEmpty(name)) return Capital(name);
        return resourceId ?? "";
    }

    // ---------- Wooden arrows and bolts out of the storeroom's planks (Guild.FletchStock) ----------
    const float FletchNameWidth = 190f, FletchCountWidth = 90f, FletchButtonWidth = 190f, FletchFigureWidth = 170f;
    const int FletchPlanksMax = 99; // planks in one go
    int fletchPlanks = 1;
    string fletchFeedback;

    void OpenStorageAmmoTab()
    {
        storageTab = StorageTab.Ammo;
        OpenStorageMenu();
    }

    void DrawStorageAmmoTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s), small = Mathf.Round(StorageSmallButtonWidth * s);
        int wood = guild.Stock.TryGetValue(Guild.WoodId, out int w) ? w : 0;
        int planks = Mathf.Clamp(fletchPlanks, 1, Mathf.Clamp(wood, 1, FletchPlanksMax));
        fletchPlanks = planks;
        int made = planks * Crafting.CraftArrowsPerWood;
        bool can = wood >= planks;

        GUILayout.BeginHorizontal();
        UiTheme.Figure(Loc.T("En el almacén", "In storage"), wood.ToString(), SmeltResourceLabel(Guild.WoodId).ToLowerInvariant(), pauseBodyStyle, wood > 0 ? UiTheme.Tone.Plain : UiTheme.Tone.Risk, Mathf.Round(FletchFigureWidth * s));
        UiTheme.Figure(Loc.T("Gastas", "Cost"), planks.ToString(), Loc.IsEnglish ? (planks == 1 ? "plank" : "planks") : (planks == 1 ? "tablón" : "tablones"), pauseBodyStyle, can ? UiTheme.Tone.Plain : UiTheme.Tone.Risk, Mathf.Round(FletchFigureWidth * s));
        UiTheme.Figure(Loc.T("Sale", "Output"), made.ToString(), Loc.T("flechas o virotes de madera", "wooden arrows or bolts"), pauseBodyStyle, UiTheme.Tone.Good);
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Cuántos tablones", "How many planks"), pauseBodyStyle);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("−", UiTheme.Button, small, btnH)) fletchPlanks = Mathf.Max(1, planks - 1);
        UiTheme.ButtonRowCell(planks.ToString(), pauseBodyStyle, Mathf.Round(44f * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, true);
        if (UiTheme.FitButton("+", UiTheme.Button, small, btnH)) fletchPlanks = Mathf.Min(Mathf.Clamp(wood, 1, FletchPlanksMax), planks + 1);
        GUILayout.Space(Mathf.Round(8f * s));
        if (UiTheme.FitButton(Loc.T("Todos", "All"), UiTheme.Button, Mathf.Round(StorageTakeOffButtonWidth * s), btnH)) fletchPlanks = Mathf.Clamp(wood, 1, FletchPlanksMax);
        GUILayout.Space(Mathf.Round(12f * s));
        UiTheme.ButtonRowCell(Loc.IsEnglish ? $"1 plank = {Crafting.CraftArrowsPerWood}" : $"1 tablón = {Crafting.CraftArrowsPerWood}", pauseBodyStyle, 0f, btnH, UiTheme.Tone.Dim);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Fabricar", "Craft"), pauseBodyStyle);
        foreach (var kind in new[] { AmmoKind.Arrow, AmmoKind.Bolt })
        {
            string id = Ammo.Ids(kind)[0];
            int have = guild.Stock.TryGetValue(id, out int n) ? n : 0;
            GUILayout.BeginHorizontal();
            UiTheme.ButtonRowCell(SmeltResourceLabel(id), pauseBodyStyle, Mathf.Round(FletchNameWidth * s), btnH);
            UiTheme.ButtonRowCell(Loc.IsEnglish ? $"have {have}" : $"hay {have}", pauseBodyStyle, Mathf.Round(FletchCountWidth * s), btnH, UiTheme.Tone.Dim);
            UiTheme.ButtonRowCell($"→ {have + made}", pauseBodyStyle, Mathf.Round(FletchCountWidth * s), btnH, can ? UiTheme.Tone.Good : UiTheme.Tone.Dim, TextAnchor.MiddleLeft, true);
            GUILayout.FlexibleSpace();
            bool prevEnabled = GUI.enabled;
            GUI.enabled = can;
            string craftAmmoBtn = Loc.IsEnglish
                ? $"Craft {made} {(kind == AmmoKind.Arrow ? "arrows" : "bolts")}"
                : $"Fabricar {made} {(kind == AmmoKind.Arrow ? "flechas" : "virotes")}";
            if (UiTheme.FitButton(craftAmmoBtn, can ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(FletchButtonWidth * s), btnH))
            {
                int done = guild.FletchStock(id, planks);
                if (done > 0)
                {
                    fletchFeedback = Loc.IsEnglish
                        ? $"Crafted {done} {SmeltResourceLabel(id).ToLowerInvariant()} using {done / Crafting.CraftArrowsPerWood} {(done == Crafting.CraftArrowsPerWood ? "plank" : "planks")}"
                        : $"Fabricaste {done} {SmeltResourceLabel(id).ToLowerInvariant()} con {done / Crafting.CraftArrowsPerWood} {(done == Crafting.CraftArrowsPerWood ? "tablón" : "tablones")}";
                    Log(fletchFeedback, LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(4f * s));
        }
        if (!can) UiTheme.Note(Loc.T("Faltan tablones de roble en el almacén.", "Not enough oak planks in storage."), pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperRight);
        else if (!string.IsNullOrEmpty(fletchFeedback)) UiTheme.Note(fletchFeedback, pauseBodyStyle, UiTheme.Tone.Good, TextAnchor.UpperRight);
        UiTheme.Note(Loc.T("Las de hierro y acero no se fabrican: se compran.", "Iron and steel ammo cannot be crafted — buy them at the counter."), pauseBodyStyle);
        GUILayout.FlexibleSpace();
    }

    void DrawStorageSmeltingTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smeltBtnW = Mathf.Round(StorageSmeltButtonWidth * s);

        GUILayout.Label(
            Loc.IsEnglish
                ? $"Smelting · {Crafting.OrePerIngot} ore per ingot (leftover ore is kept)"
                : $"Fundición · {Crafting.OrePerIngot} minerales por lingote (el sobrante se conserva)",
            pauseHeadingStyle);
        if (!string.IsNullOrEmpty(smeltFeedback))
        {
            Color prevColor = GUI.contentColor;
            GUI.contentColor = UiTheme.AccentColor;
            GUILayout.Label(smeltFeedback, pauseBodyStyle);
            GUI.contentColor = prevColor;
        }
        GUILayout.Space(Mathf.Round(6f * s));

        storageSmeltingScroll = GUILayout.BeginScrollView(storageSmeltingScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        if (BossRole)
        {
            GUILayout.Label(Loc.T("Almacén del gremio", "Guild storage"), pauseHeadingStyle);
            GUILayout.Space(Mathf.Round(4f * s));
            for (int i = 0; i < Crafting.SmeltableOres.Length; i++)
            {
                string oreId = Crafting.SmeltableOres[i];
                int oreUnits = guild.Stock.TryGetValue(oreId, out int n) ? n : 0;
                var plan = Crafting.Smelt(oreId, oreUnits);
                int ingotUnits = guild.Stock.TryGetValue(plan.IngotId, out int ing) ? ing : 0;

                GUILayout.BeginHorizontal();
                string lackNote = oreUnits > 0 && plan.Ingots == 0
                    ? (Loc.IsEnglish ? $" · need {Crafting.OrePerIngot - oreUnits} more" : $" · faltan {Crafting.OrePerIngot - oreUnits}")
                    : "";
                GUILayout.Label(
                    $"{SmeltResourceLabel(oreId)} · ×{oreUnits} → {SmeltResourceLabel(plan.IngotId)} (×{ingotUnits}){lackNote}",
                    pauseBodyStyle, GUILayout.ExpandWidth(true));

                bool prevEnabled = GUI.enabled;
                bool canSmelt = plan.Ingots > 0;
                GUI.enabled = canSmelt;
                if (UiTheme.FitButton(SmeltButtonLabel(plan.Ingots), canSmelt ? UiTheme.Button : UiTheme.ButtonOff, smeltBtnW, btnH))
                {
                    var outcome = guild.SmeltStock(oreId);
                    if (outcome.Smelted)
                    {
                        smeltFeedback = SmeltResultMessage(outcome);
                        Log(smeltFeedback, LogTab.Sales);
                        Save();
                    }
                }
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }

            GUILayout.Space(Mathf.Round(8f * s));
        }
        GUILayout.Label(Loc.T("Mochila", "Backpack"), pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        for (int i = 0; i < Crafting.SmeltableOres.Length; i++)
        {
            string oreId = Crafting.SmeltableOres[i];
            int oreUnits = guild.PlayerGear.CountResource(oreId);
            string ingotId = Crafting.IngotForOre(oreId);
            int ingotUnits = guild.PlayerGear.CountResource(ingotId);
            int smeltable = guild.PlayerGear.MaxSmeltableIngots(oreId);
            bool fullBag = oreUnits >= Crafting.OrePerIngot && smeltable == 0;

            GUILayout.BeginHorizontal();
            string note = fullBag
                ? Loc.T(" · mochila llena", " · bag full")
                : oreUnits > 0 && oreUnits < Crafting.OrePerIngot
                    ? (Loc.IsEnglish ? $" · need {Crafting.OrePerIngot - oreUnits} more" : $" · faltan {Crafting.OrePerIngot - oreUnits}")
                    : "";
            GUILayout.Label(
                $"{SmeltResourceLabel(oreId)} · ×{oreUnits} → {SmeltResourceLabel(ingotId)} (×{ingotUnits}){note}",
                pauseBodyStyle, GUILayout.ExpandWidth(true));

            bool prevEnabled = GUI.enabled;
            bool canSmelt = smeltable > 0;
            GUI.enabled = canSmelt;
            if (UiTheme.FitButton(SmeltButtonLabel(smeltable), canSmelt ? UiTheme.Button : UiTheme.ButtonOff, smeltBtnW, btnH))
            {
                Rarity ingotRarity = narrative?.FindResource(ingotId)?.Rarity ?? Rarity.Common;
                var outcome = guild.PlayerGear.SmeltOre(oreId, ingotRarity);
                if (outcome.Smelted)
                {
                    smeltFeedback = SmeltResultMessage(outcome);
                    Log(smeltFeedback, LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(4f * s));
        }

        GUILayout.EndScrollView();
    }

    string LocalizedPotionBlocker(CraftRecipe recipe, bool guildStock)
    {
        if (!Loc.IsEnglish) return guild.PotionBrewBlocker(recipe, guildStock);
        if (recipe == null || recipe.Trade != Trade.Apothecary || string.IsNullOrEmpty(recipe.ProductId))
            return "Invalid alchemy recipe.";
        if (guild.PlayerMainJobLevel(MainJob.Alchemist) <= 0)
            return "Requires the Beginner Alchemist Tome.";
        foreach (var (id, need) in recipe.Inputs)
        {
            int have = guildStock
                ? (guild.Stock.TryGetValue(id, out int s) ? s : 0)
                : guild.PlayerGear.CountResource(id);
            if (have < need)
            {
                string name = ResourceText.Name(guild, id, plural: true);
                if (string.IsNullOrEmpty(name)) name = id;
                return $"Missing {name} ({have}/{need}).";
            }
        }
        if (guild.PlayerGear.RoomFor(recipe.ProductId) < 1)
            return "No space in backpack.";
        return null;
    }

    void DrawStorageAlchemyTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float craftBtnW = Mathf.Round(StorageSmeltButtonWidth * s);
        int level = guild.PlayerMainJobLevel(MainJob.Alchemist);
        bool guildStock = alchemyWithGuildStock && BossRole;

        GUILayout.BeginHorizontal();
        GUILayout.Label(level > 0
            ? (Loc.IsEnglish
                ? $"Alchemy · level {level} · each potion grants +{Guild.BrewExperience} XP"
                : $"Alquimia · nivel {level} · cada poción da +{Guild.BrewExperience} exp.")
            : Loc.T("Alquimia · sin aprender", "Alchemy · unlearned"), pauseHeadingStyle, GUILayout.ExpandWidth(true));
        if (BossRole)
        {
            if (CraftChoice(Loc.T("Con tu mochila", "From backpack"), !guildStock, btnH)) alchemyWithGuildStock = false;
            if (CraftChoice(Loc.T("Con el almacén", "From storage"), guildStock, btnH)) alchemyWithGuildStock = true;
        }
        GUILayout.EndHorizontal();

        if (level <= 0)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            UiTheme.Note(Loc.T(
                "Para preparar pociones hace falta el Libro de Alquimista Principiante (tienda del mostrador, Libros de trabajo).",
                "Brewing potions requires the Beginner Alchemist Tome (Shop Counter → Trade manuals)."),
                pauseBodyStyle, UiTheme.Tone.Risk);
        }
        if (!string.IsNullOrEmpty(alchemyFeedback))
        {
            GUILayout.Space(Mathf.Round(4f * s));
            UiTheme.Note(alchemyFeedback, pauseBodyStyle, UiTheme.Tone.Good);
        }
        GUILayout.Space(Mathf.Round(6f * s));

        storageAlchemyScroll = GUILayout.BeginScrollView(storageAlchemyScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        foreach (var recipe in Guild.AlchemistRecipes)
        {
            string prodUnit = ResourceText.Name(guild, recipe.ProductId, plural: false);
            string prodName = !string.IsNullOrEmpty(prodUnit) ? Capital(prodUnit) : recipe.ProductId;
            int carried = guild.PlayerGear.CountResource(recipe.ProductId);
            int stockCount = BossRole && guild.Stock.TryGetValue(recipe.ProductId, out int st) ? st : 0;
            string haveLine = BossRole
                ? (Loc.IsEnglish ? $"in bag {carried} · storage {stockCount}" : $"en mochila {carried} · almacén {stockCount}")
                : (Loc.IsEnglish ? $"in bag {carried}" : $"en mochila {carried}");

            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < recipe.Inputs.Count; i++)
            {
                var (id, need) = recipe.Inputs[i];
                int have = guildStock
                    ? (guild.Stock.TryGetValue(id, out int gHave) ? gHave : 0)
                    : guild.PlayerGear.CountResource(id);
                string iname = ResourceText.Name(guild, id, plural: true);
                if (string.IsNullOrEmpty(iname)) iname = id;
                parts.Add($"{iname} {have}/{need}");
            }
            string blocker = LocalizedPotionBlocker(recipe, guildStock);

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label($"{prodName} ({haveLine})", pauseHeadingStyle);
            UiTheme.Note(string.Join(" · ", parts), pauseBodyStyle);
            GUILayout.EndVertical();

            bool prevEnabled = GUI.enabled;
            bool canBrew = blocker == null;
            GUI.enabled = canBrew;
            if (UiTheme.FitButton(Loc.T("Preparar", "Brew"), canBrew ? UiTheme.Button : UiTheme.ButtonOff, craftBtnW, btnH) && guild.BrewPotion(recipe, guildStock))
            {
                alchemyFeedback = Loc.IsEnglish
                    ? $"Brewed 1 {prodUnit}."
                    : $"Preparaste 1 {prodUnit}.";
                Log(alchemyFeedback, LogTab.Sales, guild.PlayerAdventurer);
                playerFigure?.Gesture();
                int now = guild.PlayerMainJobLevel(MainJob.Alchemist);
                if (now > level)
                {
                    Log(Loc.IsEnglish
                        ? $"Your {DisplayText.Of(MainJob.Alchemist)} trade rose to level {now}"
                        : $"Tu oficio de {DisplayText.Of(MainJob.Alchemist)} subió a nivel {now}",
                        LogTab.Adventures);
                }
                Save();
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
            if (blocker != null) UiTheme.Note(blocker, pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperRight);
            GUILayout.Space(Mathf.Round(6f * s));
        }
        GUILayout.EndScrollView();
    }
}

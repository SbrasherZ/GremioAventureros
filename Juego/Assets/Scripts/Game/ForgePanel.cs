using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The forge (F9 or the anvil): temper and rune the weapon in hand, forge new ones, smelt, and make armour and arrows.
public sealed class ForgePanel : GuildPanel
{
    public ForgePanel(GuildBootstrap hall) : base(hall) { }

    enum Tab { Temper, Weapons, Smelting, Armour, Arrows }

    const float Width = 1120f, Height = 630f;
    const int BoughtMetalFactor = 3; // forging with no materials of one's own: the price times this (WeaponCrafting.Forge)
    static readonly Element[] Runes = { Element.Fire, Element.Ice, Element.Lightning, Element.Light, Element.Dark };

    Tab tab;
    bool enchantProtectCrystal;
    Rarity forgeRarity = Rarity.Common;

    static float P(float v) => HudKit.Px(v);

    // Pays and rolls one temper; a failure is saved too, so a reload does not give the coins and the level back.
    public EnchantResult Temper(Weapon main)
    {
        int copper = guild.PlayerCopper;
        var res = EnchantRules.TryTemper(main, ref copper, rng, enchantProtectCrystal);
        guild.PlayerCopper = copper;
        if (res is EnchantResult.Success or EnchantResult.FailedSafe) Save();
        return res;
    }

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, Loc.T("Forja", "Forge"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(68f), r.width - P(52f), r.height - P(88f));
        var tabs = hall.BossRole ? new[] { Tab.Temper, Tab.Weapons, Tab.Smelting, Tab.Armour, Tab.Arrows } : new[] { Tab.Temper, Tab.Weapons, Tab.Smelting, Tab.Armour }; // arrows come out of the storeroom
        var now = tabs[HudKit.Tabs(page.x, r.y + P(24f), Array.ConvertAll(tabs, t => t switch
        {
            Tab.Temper => Loc.T("Tu arma", "Your weapon"),
            Tab.Weapons => Loc.T("Armas", "Weapons"),
            Tab.Smelting => Loc.T("Fundición", "Smelting"),
            Tab.Armour => Loc.T("Armaduras", "Armour"),
            _ => Loc.T("Flechas", "Arrows"),
        }), Mathf.Max(0, Array.IndexOf(tabs, tab)))];
        if (now != tab) { tab = now; hall.ForgetGoods(); }
        switch (tab)
        {
            case Tab.Temper: DrawTemper(page); break;
            case Tab.Weapons: DrawWeapons(page); break;
            case Tab.Smelting: hall.DrawSmelting(page); break;
            case Tab.Armour: hall.DrawArmourWork(page); break;
            default: hall.DrawFletching(page); break;
        }
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    // The weapon in hand: how tempered it is, the next blow's price and chance, and the runes.
    void DrawTemper(Rect page)
    {
        var main = guild.PlayerGear?.MainHand?.Weapon;
        if (main == null)
        {
            HudKit.Text(page, Loc.T("Equipa un arma en tu mano principal para templarla o ponerle una runa.", "Equip a main-hand weapon to temper it or give it a rune."), 17f, HudKit.Dim, anchor: TextAnchor.MiddleCenter, wrap: true);
            return;
        }
        int level = main.History?.TemperLevel ?? 0;
        var rune = main.History?.EnchantmentElement ?? Element.None;
        Color rarity = WeaponModel.RarityColor[(int)main.Rarity], light = rune == Element.None ? new Color(1f, 0.6f, 0.2f) : CombatFx.ElementColor(rune);

        // Left: the weapon over the fire.
        float leftW = P(400f);
        var left = new Rect(page.x, page.y, leftW, page.height);
        HudKit.Card(left);
        var c = new Vector2(left.center.x, left.y + P(190f));
        HudKit.Flame(new Rect(c.x - P(120f), c.y + P(20f), P(240f), P(130f)), 0.35f + 0.12f * level);
        HudKit.Glow(c, P(150f), new Color(light.r, light.g, light.b, 0.25f + 0.08f * level));
        HudKit.Turned(c + Vector2.up * Mathf.Sin(Time.unscaledTime * 1.8f) * P(5f), P(230f), P(230f), GearIcons.OfWeapon(main), Color.white, 0f);
        float y = left.yMax - P(150f);
        string epithet = WeaponHistoryRules.Epithet(main, Loc.IsEnglish);
        HudKit.Fit(new Rect(left.x, y, leftW, P(34f)), DisplayText.WeaponName(main) + (level > 0 ? $" +{level}" : ""), 22f, rarity, big: true, anchor: TextAnchor.MiddleCenter, pad: 16f);
        HudKit.Fit(new Rect(left.x, y + P(32f), leftW, P(20f)), epithet, 13.5f, HudKit.Pale, anchor: TextAnchor.MiddleCenter, pad: 16f);
        for (int i = 0; i < WeaponHistoryRules.MaxTemperLevel; i++)
        {
            var at = new Vector2(left.center.x + (i - (WeaponHistoryRules.MaxTemperLevel - 1) * 0.5f) * P(40f), y + P(76f));
            if (i < level) HudKit.Glow(at, P(24f), new Color(1f, 0.75f, 0.25f, 0.45f));
            HudKit.Diamond(at, P(20f), i < level ? HudKit.Gold : new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, 0.5f), full: i < level);
        }
        HudKit.Text(new Rect(left.x, y + P(100f), leftW, P(24f)), level > 0 ? Loc.T($"+{level * 6} % de daño por el temple", $"+{level * 6} % damage from the temper") : Loc.T("Sin templar", "Not tempered"), 15f, HudKit.White, anchor: TextAnchor.MiddleCenter);

        // Right: the next temper, then the runes.
        float x = left.xMax + P(26f), w = page.xMax - x;
        y = page.y;
        HudKit.Text(new Rect(x, y, w, P(22f)), Loc.T($"Tus monedas: {Currency.Format(guild.PlayerCopper)}", $"Your coins: {Currency.Format(guild.PlayerCopper)}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);
        y = HudKit.Heading(x, y, w, Loc.T("Templar", "Temper"));
        if (level >= WeaponHistoryRules.MaxTemperLevel) y = HudKit.Note(x, y, w, Loc.T("Ya está en su temple máximo.", "It is at its best temper."), HudKit.Good, 15f) + P(20f);
        else
        {
            float chance = (float)EnchantTuning.TemperSuccessChance[level];
            int cost = EnchantRules.TemperCost(level) + (enchantProtectCrystal ? EnchantTuning.ProtectionCrystalCost : 0);
            HudKit.Dial(new Rect(x + P(4f), y + P(6f), P(96f), P(96f)), chance, chance > 0.75f ? HudKit.Good : chance > 0.5f ? HudKit.Gold : HudKit.Danger);
            HudKit.Text(new Rect(x + P(4f), y + P(6f), P(96f), P(96f)), $"{chance * 100f:0} %", 21f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter);
            float tx = x + P(122f), tw = w - P(122f);
            HudKit.Text(new Rect(tx, y, tw, P(28f)), $"+{level} → +{level + 1}", 21f, HudKit.Gold, big: true);
            HudKit.Note(tx, y + P(30f), tw, level > 0 && !enchantProtectCrystal ? Loc.T($"Si falla, baja a +{level - 1}.", $"If it fails, it drops to +{level - 1}.") : Loc.T("Si falla, no pierde nada.", "If it fails, nothing is lost."), level > 0 && !enchantProtectCrystal ? HudKit.Danger : HudKit.Good, 14.5f);
            var box = new Rect(tx, y + P(56f), tw, P(42f));
            if (HudKit.Pick(box, enchantProtectCrystal)) enchantProtectCrystal = !enchantProtectCrystal;
            HudKit.Diamond(new Vector2(box.x + P(22f), box.center.y), P(14f), HudKit.Light, full: enchantProtectCrystal);
            HudKit.Fit(new Rect(box.x + P(42f), box.y, box.width - P(50f), box.height), Loc.T($"Cristal protector: no baja si falla · +{Currency.Format(EnchantTuning.ProtectionCrystalCost)}", $"Protection crystal: never drops · +{Currency.Format(EnchantTuning.ProtectionCrystalCost)}"), 14.5f, HudKit.White);
            y += P(114f);
            bool can = guild.PlayerCopper >= cost;
            if (HudKit.Button(new Rect(x + P(5f), y, w - P(10f), P(42f)), can ? Loc.T($"Templar · {Currency.Format(cost)}", $"Temper · {Currency.Format(cost)}") : Loc.T($"Te faltan monedas · {Currency.Format(cost)}", $"Not enough coins · {Currency.Format(cost)}"), HudKit.Look.Gold, can))
            {
                bool won = Temper(main) == EnchantResult.Success;
                int after = main.History.TemperLevel;
                HudKit.Reveal(HudKit.Scene.Anvil, GearIcons.OfWeapon(main), GearIcons.OfWeapon(main), won ? $"{DisplayText.WeaponName(main)} +{after}" : Loc.T("El temple falló", "The temper failed"),
                    won ? Loc.T($"+{after * 6} % de daño", $"+{after * 6} % damage") : after < level ? Loc.T($"Bajó a +{after}", $"Dropped to +{after}") : Loc.T("No perdió nada", "Nothing was lost"), won ? HudKit.Gold : HudKit.Danger);
                if (won) GuildSfx.PlayGachaChime(main.Rarity); else GuildSfx.PlayWaxStamp();
            }
            y += P(62f);
        }

        y = HudKit.Heading(x, y, w, Loc.T("Runa elemental", "Elemental rune"));
        HudKit.Note(x, y, w, Loc.T($"Cada runa cuesta {Currency.Format(EnchantTuning.InfuseCopperCost)} y reemplaza a la anterior.", $"Each rune costs {Currency.Format(EnchantTuning.InfuseCopperCost)} and replaces the last."), size: 14f);
        y += P(28f);
        float gap = P(8f), cell = (w - gap * (Runes.Length - 1)) / Runes.Length;
        bool pays = guild.PlayerCopper >= EnchantTuning.InfuseCopperCost;
        for (int i = 0; i < Runes.Length; i++)
        {
            var el = Runes[i];
            var at = new Rect(x + i * (cell + gap), y, cell, Mathf.Min(P(118f), page.yMax - y));
            Color col = CombatFx.ElementColor(el);
            bool has = rune == el, over = HudKit.Hovered(at);
            if (HudKit.Pick(at, has, pays) && !has)
            {
                int copper = guild.PlayerCopper;
                var res = EnchantRules.InfuseElement(main, el, ref copper);
                guild.PlayerCopper = copper;
                if (res != EnchantResult.Success) HudKit.Toast(Loc.T("Te faltan monedas", "Not enough coins"), false);
                else
                {
                    HudKit.Reveal(HudKit.Scene.Magic, GearIcons.OfWeapon(main), GearIcons.OfWeapon(main), Loc.T($"Runa de {DisplayText.DamageOf(el)}", $"Rune of {DisplayText.DamageOf(el)}"), DisplayText.WeaponName(main), col);
                    GuildSfx.PlayGachaChime(Rarity.Rare);
                    Save();
                }
            }
            var mid = new Vector2(at.center.x, at.y + at.height * 0.40f);
            float beat = over || has ? 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
            HudKit.Glow(mid, P(40f) * beat, new Color(col.r, col.g, col.b, over || has ? 0.75f : 0.40f));
            HudKit.Diamond(mid, P(26f) * beat, new Color(col.r, col.g, col.b, pays || has ? 1f : 0.45f));
            HudKit.Fit(new Rect(at.x, at.yMax - P(32f), at.width, P(24f)), ResourceText.Capital(DisplayText.DamageOf(el)), 14.5f, has ? HudKit.Gold : HudKit.White, anchor: TextAnchor.MiddleCenter, pad: 4f);
        }
    }

    void DrawWeapons(Rect page)
    {
        int level = guild.PlayerMainJobLevel(MainJob.Blacksmith);
        hall.WorkStrip(ref page, hall.TradeLine(MainJob.Blacksmith));
        var rarities = new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare };
        forgeRarity = rarities[HudKit.Tabs(page.x, page.y, Array.ConvertAll(rarities, r => $"{DisplayText.Of(r)} · {DisplayText.MetalOf(r)}"), Array.IndexOf(rarities, forgeRarity), size: 13f)];
        page.yMin += P(38f);
        var recipe = WeaponCrafting.RecipeFor(forgeRarity);
        int needs = ArmourCraftTuning.LevelFor(forgeRarity), bought = recipe.CopperCost * BoughtMetalFactor;
        bool stock = hall.WorkFromStock;
        string tooGreen = Mathf.Max(1, level) < needs ? Loc.T($"Pide {DisplayText.Of(MainJob.Blacksmith)} nivel {needs}", $"Needs {DisplayText.Of(MainJob.Blacksmith)} level {needs}") : null;
        bool parts = Array.TrueForAll(recipe.Inputs, i => hall.AtHand(i.resourceId) >= i.units);
        string noParts = tooGreen ?? (!parts ? Loc.T("Faltan materiales", "Missing materials") : (stock ? guild.Copper : guild.PlayerCopper) < recipe.CopperCost ? stock ? Loc.T("No alcanza la caja", "The coffers fall short") : Loc.T("Te faltan monedas", "Not enough coins") : null);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var f in WeaponCrafting.CraftableFamilies)
        {
            var family = f;
            var g = new GuildBootstrap.Good
            {
                Id = "forjar" + family, Icon = GearIcons.OfResource("arma_" + family.ToString().ToLowerInvariant()), Name = DisplayText.Of(family), Rarity = WeaponModel.RarityColor[(int)forgeRarity],
                Kind = $"{DisplayText.Of(forgeRarity)}\n{DisplayText.MetalOf(forgeRarity)}", Foot = Currency.Format(recipe.CopperCost), Corner = noParts == null ? Loc.T("listo", "ready") : null,
                Text = Loc.T("Golpea bien y saldrá templada: +1 si es un buen trabajo, +2 si es una obra maestra.", "Strike well and it comes out tempered: +1 for fine work, +2 for a masterwork."),
            };
            foreach (var (id, units) in recipe.Inputs) g.Needs.Add(hall.NeedOf(id, units));
            goods.Add(g.Can(Loc.T($"Forjar con materiales · {Currency.Format(recipe.CopperCost)}", $"Forge with materials · {Currency.Format(recipe.CopperCost)}"), () => Forge(family, false), noParts, HudKit.Look.Gold)
                .Can(Loc.T($"Comprar el metal · {Currency.Format(bought)}", $"Buy the metal · {Currency.Format(bought)}"), () => Forge(family, true), tooGreen != null ? "" : guild.PlayerCopper < bought ? Loc.T("Te faltan monedas", "Not enough coins") : null));
        }
        hall.DrawGoods(page, goods, "");
    }

    void Forge(WeaponFamily family, bool buyMetal)
    {
        var rarity = forgeRarity;
        bool stock = hall.WorkFromStock;
        int level = guild.PlayerMainJobLevel(MainJob.Blacksmith);
        CraftingMinigameHud.Open(new BlacksmithRingSession(rarity, level, guild.HasLicense(GuildLicense.RoyalForge), rng.Next()), $"{DisplayText.Of(MainJob.Blacksmith)} · {DisplayText.Of(family)}", done =>
        {
            var forged = WeaponCrafting.Forge(guild, family, rarity, rng, stock, buyMetal);
            if (forged == null) { HudKit.Toast(GuildBootstrap.WorkBlocked, good: false); return; }
            var hist = WeaponHistoryRules.Ensure(forged);
            hist.TemperLevel = Mathf.Min(WeaponHistoryRules.MaxTemperLevel, hist.TemperLevel + (int)done.Quality);
            HudKit.Reveal(HudKit.Scene.Magic, null, GearIcons.OfWeapon(forged), DisplayText.WeaponName(forged) + (hist.TemperLevel > 0 ? $" +{hist.TemperLevel}" : ""),
                $"{GuildBootstrap.QualityWord(done.Quality)} · {Loc.T("daño", "damage")} {WeaponHistoryRules.EffectiveDamage(forged)}", WeaponModel.RarityColor[(int)rarity], CraftingMinigameHud.StarsOf(done.Quality));
            GuildSfx.PlayGachaChime(rarity);
            hall.TellTradeLevel(MainJob.Blacksmith, level);
            Save();
        }, GearIcons.OfResource("arma_" + family.ToString().ToLowerInvariant()));
    }
}

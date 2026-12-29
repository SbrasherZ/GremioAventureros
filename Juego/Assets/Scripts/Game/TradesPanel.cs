using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The kitchen (F5 or the hearth): cook, serve the tavern, brew, and practise the needle and the knife.
public sealed class TradesPanel : GuildPanel
{
    public TradesPanel(GuildBootstrap hall) : base(hall) { }

    enum Tab { Kitchen, Tavern, Alchemy, Practice }

    const float Width = 1120f, Height = 610f;
    const int PracticeCost = 10; // scraps spent on each practice piece
    static readonly (string id, int cost, bool elaborated)[] Dishes =
    {
        (NeedsTuning.BreadId, 12, false), (SurvivalTuning.StewId, 35, true), (SurvivalTuning.RoastId, 40, true), (SurvivalTuning.ArcaneSoupId, 45, true), (SurvivalTuning.FeastId, 75, true),
    };

    Tab tab;

    static float P(float v) => HudKit.Px(v);
    TavernServiceState TavernService => hall.TavernService;
    static string NoCoffers => Loc.T("No alcanza la caja", "The coffers fall short");
    static string NoTrade => Loc.T("Falta el oficio", "Trade not learned");

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, Loc.T("Cocina y taberna", "Kitchen & tavern"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(68f), r.width - P(52f), r.height - P(88f));
        int now = HudKit.Tabs(page.x, r.y + P(24f), new[] { Loc.T("Cocinar", "Cook"), Loc.T("Taberna", "Tavern"), Loc.T("Alquimia", "Alchemy"), Loc.T("Practicar", "Practise") }, (int)tab);
        if (now != (int)tab) { tab = (Tab)now; hall.ForgetGoods(); }
        HudKit.Text(new Rect(page.x, r.y + P(24f), page.width - P(110f), P(28f)), Loc.T($"Caja {Currency.Format(guild.Copper)}", $"Coffers {Currency.Format(guild.Copper)}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);
        switch (tab)
        {
            case Tab.Kitchen: DrawKitchen(page); break;
            case Tab.Tavern: DrawTavern(page); break;
            case Tab.Alchemy: hall.DrawAlchemy(page); break;
            default: DrawPractice(page); break;
        }
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    GuildBootstrap.Good DishGood(string id)
    {
        var g = hall.ResourceGood("plato", new Resource { Id = id, Rarity = guild.Story?.FindResource(id)?.Rarity ?? Rarity.Common }, making: true);
        int have = guild.PlayerGear.CountResource(id);
        if (have > 0) g.Corner = Loc.T($"tienes {have}", $"you have {have}");
        return g;
    }

    void DrawKitchen(Rect page)
    {
        HudKit.Fit(new Rect(page.x, page.y, page.width, P(30f)), hall.TradeLine(MainJob.Cook), 14.5f, HudKit.Dim);
        page.yMin += P(42f);
        int level = guild.PlayerMainJobLevel(MainJob.Cook);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var d in Dishes)
        {
            var dish = d;
            var g = DishGood(dish.id);
            g.Foot = Currency.Format(dish.cost);
            g.Text += "\n" + Loc.T("Si queda una obra maestra, salen dos porciones.", "A masterwork serves two.");
            goods.Add(g.Can(Loc.T($"Cocinar · {Currency.Format(dish.cost)}", $"Cook · {Currency.Format(dish.cost)}"), () =>
                CraftingMinigameHud.Open(new CookFlameSession(Mathf.Max(1, level), dish.elaborated, rng.Next()), $"{DisplayText.Of(MainJob.Cook)} · {g.Name}", done =>
                {
                    int made = guild.PayIntoPack(dish.cost, dish.id, done.Quality == CraftQuality.Masterwork ? 2 : 1);
                    if (made <= 0) { HudKit.Toast(GuildBootstrap.WorkBlocked, good: false); return; }
                    guild.GainPlayerMainJobExperience(MainJob.Cook, dish.elaborated ? 24 : 10);
                    HudKit.Reveal(HudKit.Scene.Magic, null, g.Icon, $"+{made} {ResourceText.Name(guild, dish.id, plural: made > 1)}", GuildBootstrap.QualityWord(done.Quality), new Color(1f, 0.72f, 0.32f), CraftingMinigameHud.StarsOf(done.Quality));
                    GuildSfx.PlayGachaChime(made > 1 ? Rarity.Rare : Rarity.Common);
                    hall.TellTradeLevel(MainJob.Cook, level);
                    Save();
                }, g.Icon), level <= 0 && dish.elaborated ? NoTrade : guild.PlayerGear.RoomFor(dish.id) <= 0 ? GuildBootstrap.BagFullLine : guild.Copper < dish.cost ? NoCoffers : null, HudKit.Look.Gold));
        }
        hall.DrawGoods(page, goods, "");
    }

    void DrawTavern(Rect page)
    {
        // The state of the room: the stains, and who cleans them.
        var stains = new Rect(page.x, page.y, page.width * 0.5f - P(8f), P(64f));
        HudKit.Card(stains);
        int messes = TavernService.ActiveMessCount;
        HudKit.Fit(new Rect(stains.x + P(14f), stains.y + P(6f), stains.width - P(28f), P(24f)), messes == 0 ? Loc.T("La taberna está limpia", "The tavern is clean") : Loc.T($"{messes} {(messes == 1 ? "mancha" : "manchas")} por limpiar", $"{messes} {(messes == 1 ? "mess" : "messes")} to clean"), 16f, messes == 0 ? HudKit.Good : HudKit.White);
        HudKit.Bar(new Rect(stains.x + P(20f), stains.y + P(38f), stains.width - P(40f), P(12f)), messes / (float)TavernServiceState.MaxMesses, messes > TavernServiceState.MaxMesses / 2 ? HudKit.Danger : HudKit.Gold);
        var help = new Rect(stains.xMax + P(16f), page.y, stains.width, stains.height);
        HudKit.Card(help);
        HudKit.Fit(new Rect(help.x + P(14f), help.y, help.width * 0.5f, help.height), guild.TavernWaiter ? Loc.T("Tu ayudante limpia solo", "Your waiter cleans by himself") : Loc.T("Un ayudante limpia las manchas", "A waiter cleans the messes"), 14.5f, HudKit.White);
        bool can = !guild.TavernWaiter && guild.Copper >= TavernServiceState.WaiterHireCost;
        if (guild.TavernWaiter) HudKit.Text(new Rect(help.x, help.y, help.width - P(20f), help.height), Loc.T("Contratado", "Hired"), 17f, HudKit.Good, big: true, anchor: TextAnchor.MiddleRight);
        else if (HudKit.Button(new Rect(help.xMax - P(230f), help.y + P(13f), P(215f), P(36f)), Loc.T($"Contratar · {Currency.Format(TavernServiceState.WaiterHireCost)}", $"Hire · {Currency.Format(TavernServiceState.WaiterHireCost)}"), HudKit.Look.Gold, can) && TavernService.HireWaiter(guild))
        {
            HudKit.Burst(help.center, HudKit.Gold, 30);
            HudKit.Toast(Loc.T("Ayudante contratado", "Waiter hired"));
            GuildSfx.PlayCoinClink();
            Save();
        }
        page.yMin += P(80f);

        var goods = new List<GuildBootstrap.Good>();
        foreach (var d in Dishes)
        {
            string id = d.id;
            int have = guild.PlayerGear.CountResource(id);
            if (have <= 0) continue;
            var g = DishGood(id);
            g.Foot = $"×{have}";
            g.Corner = null;
            goods.Add(g.Can(Loc.T("Servir a quien tenga hambre", "Serve whoever is hungry"), () =>
            {
                var (served, earned) = TavernService.ServeDish(id, guild, hall.DinersInTown());
                if (!served) { HudKit.Toast(Loc.T("Nadie con hambre puede pagarlo ahora", "Nobody hungry can pay for it now"), false); return; }
                HudKit.Burst(Event.current.mousePosition, HudKit.Gold, 26);
                HudKit.Toast(Loc.T($"¡Servido! +{Currency.Format(earned)} a la caja", $"Served! +{Currency.Format(earned)} to the coffers"));
                GuildSfx.PlayCoinClink();
                Save();
            }, look: HudKit.Look.Gold));
        }
        hall.DrawGoods(page, goods, Loc.T("No tienes platos cocinados. Hazlos en «Cocinar».", "You have no cooked dishes. Make them in «Cook»."));
    }

    void DrawPractice(Rect page)
    {
        HudKit.Fit(new Rect(page.x, page.y, page.width, P(30f)), Loc.T("Con retazos: no sale ninguna pieza, pero el oficio aprende.", "On scraps: no piece comes out of it, but the trade learns."), 14.5f, HudKit.Dim);
        page.yMin += P(42f);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var (j, icon) in new[] { (MainJob.Tailor, "seda_arana"), (MainJob.Tanner, "piel_lobo") })
        {
            var job = j;
            int level = guild.PlayerMainJobLevel(job);
            var g = new GuildBootstrap.Good
            {
                Id = "practica" + job, Icon = GearIcons.OfResource(icon), Name = DisplayText.Of(job), Kind = hall.TradeLine(job), Foot = Currency.Format(PracticeCost),
                Text = Loc.T("Da experiencia del oficio, y más si queda una obra maestra.", "It gives trade experience, and more for a masterwork."),
            };
            goods.Add(g.Can(Loc.T($"Practicar · {Currency.Format(PracticeCost)}", $"Practise · {Currency.Format(PracticeCost)}"), () =>
                CraftingMinigameHud.Open(job == MainJob.Tailor ? new TailorSeamSession(level, Rarity.Common, rng.Next()) : (ICraftingMinigame)new TannerCutSession(level, Rarity.Common, rng.Next()), DisplayText.Of(job), done =>
                {
                    if (guild.Copper < PracticeCost) { HudKit.Toast(Loc.T("No alcanza la caja", "The coffers fall short"), good: false); return; }
                    guild.Copper -= PracticeCost;
                    int xp = 18 + (done.Quality == CraftQuality.Masterwork ? 12 : 0);
                    guild.GainPlayerMainJobExperience(job, xp);
                    HudKit.Reveal(HudKit.Scene.Magic, null, g.Icon, GuildBootstrap.QualityWord(done.Quality), Loc.T($"+{xp} de experiencia de {DisplayText.Of(job)}", $"+{xp} {DisplayText.Of(job)} experience"), HudKit.Light, CraftingMinigameHud.StarsOf(done.Quality));
                    GuildSfx.PlayGachaChime(Rarity.Common);
                    hall.TellTradeLevel(job, level);
                    Save();
                }), level <= 0 ? NoTrade : guild.Copper < PracticeCost ? NoCoffers : null, HudKit.Look.Gold));
        }
        hall.DrawGoods(page, goods, "");
    }
}

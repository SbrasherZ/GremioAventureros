using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The tailor's table (E at it): sew civil clothes in the colour chosen, keep the designs that came out well, and the wardrobe.
public sealed class TailorPanel : GuildPanel
{
    public TailorPanel(GuildBootstrap hall) : base(hall) { }

    enum Tab { Sew, Book, Wardrobe }

    const float Width = 1120f, Height = 610f;
    static readonly Color32[] Dyes =
    {
        new Color32(224, 214, 188, 255), new Color32(58, 86, 148, 255), new Color32(158, 38, 40, 255), new Color32(46, 104, 58, 255), new Color32(98, 64, 44, 255),
        new Color32(40, 40, 46, 255), new Color32(112, 114, 122, 255), new Color32(124, 60, 130, 255), new Color32(204, 134, 44, 255), new Color32(60, 144, 146, 255),
    };

    static readonly (string es, string en)[] DyeNames =
    {
        ("crudo", "undyed"), ("azul", "blue"), ("rojo", "red"), ("verde", "green"), ("marrón", "brown"),
        ("negro", "black"), ("gris", "grey"), ("violeta", "purple"), ("naranja", "orange"), ("turquesa", "teal"),
    };

    // The dye it was sewn in; "" for a piece in its own colour.
    static string DyeName(uint tint)
    {
        int i = tint == 0 ? -1 : System.Array.FindIndex(Dyes, d => StockingGear.Pack(d) == tint);
        return i < 0 ? "" : " · " + Loc.T(DyeNames[i].es, DyeNames[i].en);
    }

    Tab tab;
    int dye;
    string name = "";

    static float P(float v) => HudKit.Px(v);
    static string Named(GearSlot slot, int style) => GarmentStyles.PatternName(slot, style);

    public override void Opened() => tab = Tab.Sew;

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, Loc.T("Mesa de sastre", "Tailor's table"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(68f), r.width - P(52f), r.height - P(88f));
        int now = HudKit.Tabs(page.x, r.y + P(24f), new[] { Loc.T("Coser", "Sew"), Loc.T("Libro de diseños", "Design book"), Loc.T("Ropero", "Wardrobe") }, (int)tab);
        if (now != (int)tab) { tab = (Tab)now; hall.ForgetGoods(); }
        HudKit.Text(new Rect(page.x, r.y + P(24f), page.width - P(110f), P(28f)), Loc.T($"Tienes {Currency.Format(guild.PlayerCopper)}", $"You have {Currency.Format(guild.PlayerCopper)}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);
        switch (tab)
        {
            case Tab.Sew: DrawSewing(page); break;
            case Tab.Book: DrawBook(page); break;
            default: DrawWardrobe(page); break;
        }
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    void DyeRow(ref Rect page)
    {
        float side = P(30f), x = page.x;
        HudKit.Fit(new Rect(x, page.y, P(60f), side), Loc.T("Color", "Colour"), 14.5f, HudKit.Dim);
        x += P(64f);
        for (int i = 0; i < Dyes.Length; i++, x += side + P(8f))
        {
            var at = new Rect(x, page.y, side, side);
            HudKit.Fill(at, i == dye ? HudKit.Gold : HudKit.Dim * 0.6f);
            HudKit.Fill(new Rect(at.x + P(3f), at.y + P(3f), side - P(6f), side - P(6f)), Dyes[i]);
            if (GUI.Button(at, GUIContent.none, GUIStyle.none)) dye = i;
        }
        page.yMin += side + P(12f);
    }

    void NameRow(ref Rect page)
    {
        HudKit.Fit(new Rect(page.x, page.y, P(170f), P(32f)), Loc.T("Nombre del diseño", "Name of the design"), 14.5f, HudKit.Dim);
        name = GUI.TextField(new Rect(page.x + P(176f), page.y, P(320f), P(32f)), name, TailorTuning.DesignNameLength, UiTheme.Window);
        page.yMin += P(44f);
    }

    GuildBootstrap.Good GarmentGood(string id, GarmentRecipe recipe, string title)
    {
        var sample = GearItem.OfGarment(recipe.Slot, recipe.Style, 0);
        var g = new GuildBootstrap.Good { Id = id, Icon = GearIcons.Of(sample), Name = title, Kind = GearText.SlotName(recipe.Slot), Foot = $"≈{Currency.Format(recipe.Value)}" };
        foreach (var (material, units) in recipe.Inputs) g.Needs.Add(hall.NeedOf(material, units));
        return g;
    }

    void DrawSewing(Rect page)
    {
        hall.WorkStrip(ref page, hall.TradeLine(MainJob.Tailor));
        DyeRow(ref page);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var r in Guild.GarmentRecipes)
        {
            var recipe = r;
            var g = GarmentGood($"prenda{recipe.Slot}{recipe.Style}", recipe, Named(recipe.Slot, recipe.Style));
            g.Text = Loc.T($"Sale distinta cada vez. Va a tu ropero.\nUso de la mesa: {Currency.Format(TailorTuning.TableFee)}", $"Different every time. It goes to your wardrobe.\nUse of the table: {Currency.Format(TailorTuning.TableFee)}");
            string blocker = Translate(guild.SewBlocker(recipe, hall.WorkFromStock));
            g.Corner = blocker == null ? Loc.T("listo", "ready") : null;
            goods.Add(g.Can(Loc.T("Coser", "Sew"), () => Sew(recipe, rng.Next(1, int.MaxValue), recipe.Style), blocker, HudKit.Look.Gold));
        }
        hall.DrawGoods(page, goods, "");
    }

    void Sew(GarmentRecipe recipe, int seed, int style)
    {
        uint tint = StockingGear.Pack(Dyes[dye]);
        var game = new TailorSeamSession(guild.PlayerMainJobLevel(MainJob.Tailor), Rarity.Common, rng.Next());
        string title = Named(recipe.Slot, style);
        CraftingMinigameHud.Open(game, $"{DisplayText.Of(MainJob.Tailor)} · {title}", done =>
        {
            int before = guild.PlayerMainJobLevel(MainJob.Tailor);
            if (guild.SewGarment(recipe, seed, tint, hall.WorkFromStock, done.NormalizedScore) is not GearItem made) { HudKit.Toast(GuildBootstrap.WorkBlocked, good: false); return; }
            HudKit.Reveal(HudKit.Scene.Magic, null, GearIcons.Of(made), title, Loc.T("Está en tu ropero. Si te gusta, guarda su diseño.", "It is in your wardrobe. If you like it, keep its design."), HudKit.Pale, CraftingMinigameHud.StarsOf(done.Quality));
            hall.TellTradeLevel(MainJob.Tailor, before);
            Save();
        }, GearIcons.Of(GearItem.OfGarment(recipe.Slot, style, 0)));
    }

    void DrawBook(Rect page)
    {
        hall.WorkStrip(ref page, Loc.T($"{guild.Designs.Count} de {TailorTuning.BookSize} diseños. La misma forma y los mismos detalles; el color lo eliges.", $"{guild.Designs.Count} of {TailorTuning.BookSize} designs. The same shape and details; you choose the colour."));
        DyeRow(ref page);
        NameRow(ref page);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var d in guild.Designs.ToList())
        {
            var design = d;
            if (Guild.RecipeOf(design.Slot, design.Style) is not GarmentRecipe recipe) continue;
            var g = GarmentGood(hall.GoodId("diseno", design), recipe, design.Name);
            g.Kind = Named(design.Slot, design.Style) + DyeName(design.Tint);
            g.Text = Loc.T($"Uso de la mesa: {Currency.Format(TailorTuning.TableFee)}", $"Use of the table: {Currency.Format(TailorTuning.TableFee)}");
            string blocker = Translate(guild.SewBlocker(recipe, hall.WorkFromStock));
            goods.Add(g.Can(Loc.T("Coser igual", "Sew it again"), () => Sew(recipe, design.Seed, design.Style), blocker, HudKit.Look.Gold)
                .Can(Loc.T("Cambiar nombre", "Rename"), () => { if (guild.RenameDesign(design, name)) { name = ""; Save(); } }, NameBlocker())
                .Can(Loc.T("Borrar", "Delete"), () => { guild.Designs.Remove(design); Save(); }, null, HudKit.Look.Red));
        }
        hall.DrawGoods(page, goods, Loc.T("El libro está vacío. Cose algo y guarda su diseño desde el ropero.", "The book is empty. Sew something and keep its design from the wardrobe."));
    }

    void DrawWardrobe(Rect page)
    {
        var gear = guild.PlayerGear;
        HudKit.Fit(new Rect(page.x, page.y, page.width, P(30f)), Loc.T($"{gear.Wardrobe.Count} de {TailorTuning.WardrobeSize} prendas guardadas", $"{gear.Wardrobe.Count} of {TailorTuning.WardrobeSize} garments kept"), 14.5f, HudKit.Dim);
        page.yMin += P(42f);
        NameRow(ref page);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var worn in gear.Civil.Where(c => c is { Kind: GearKind.Garment }).ToList()) goods.Add(Kept(worn, true));
        foreach (var kept in gear.Wardrobe.ToList()) goods.Add(Kept(kept, false));
        hall.DrawGoods(page, goods, Loc.T("Tu ropero está vacío.", "Your wardrobe is empty."));
    }

    GuildBootstrap.Good Kept(GearItem item, bool worn)
    {
        var gear = guild.PlayerGear;
        var g = new GuildBootstrap.Good
        {
            Id = hall.GoodId("ropa", item), Icon = GearIcons.Of(item), Name = GearText.Name(item), Kind = GearText.SlotName(item.Slot) + DyeName(item.Tint), Foot = GearText.SlotName(item.Slot),
            Corner = worn ? Loc.T("puesta", "worn") : null,
        };
        if (worn) g.Can(Loc.T("Guardar en el ropero", "Put away"), () => { if (Guild.StoreInWardrobe(gear.Civil, gear.Wardrobe, item.Slot)) hall.ClothesChanged(); }, gear.Wardrobe.Count < TailorTuning.WardrobeSize ? null : Translate("Ropero lleno"));
        else g.Can(Loc.T("Ponérmela", "Wear it"), () => { if (Guild.WearFromWardrobe(gear.Civil, gear.Wardrobe, item)) hall.ClothesChanged(); }, null, HudKit.Look.Gold);
        if (Guild.RecipeOf(item.Slot, item.Style) != null)
            g.Can(Loc.T("Guardar el diseño", "Keep the design"), () => { if (guild.KeepDesign(item, name) != null) { name = ""; Save(); } }, NameBlocker());
        return g;
    }

    string NameBlocker()
    {
        string wanted = name.Trim();
        if (wanted.Length == 0) return Loc.T("Escribe un nombre arriba", "Write a name above");
        return guild.Designs.Any(d => string.Equals(d.Name, wanted, System.StringComparison.OrdinalIgnoreCase)) ? Loc.T("Ya hay un diseño con ese nombre", "A design has that name already")
            : guild.Designs.Count >= TailorTuning.BookSize && tab == Tab.Wardrobe ? Loc.T("El libro está lleno", "The book is full") : null;
    }

    static string Translate(string blocker) => !Loc.IsEnglish ? blocker : blocker switch
    {
        null => null,
        "Falta el oficio" => "Trade not learned",
        "Faltan materiales" => "Missing materials",
        "Falta dinero para la mesa" => "Not enough money for the table",
        "Ropero lleno" => "Wardrobe full",
        _ => "Cannot be sewn",
    };
}

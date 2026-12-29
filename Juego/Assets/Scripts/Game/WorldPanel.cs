using AdventurersGuild.Core;
using UnityEngine;

public sealed class WorldPanel : GuildPanel
{
    public WorldPanel(GuildBootstrap hall) : base(hall) { }

    const float Width = 780f, Height = 470f;
    static float P(float v) => HudKit.Px(v);

    public override void DrawAlways()
    {
        if (!guild.OverflowActive || hall.OpenedPanel != GuildBootstrap.Panel.None || CraftingMinigameHud.IsOpen) return;
        float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
        HudKit.Action(Screen.width * 0.5f, P(10f), "F3", Loc.T("¡Invasión a las puertas! Defiende el pueblo", "Invasion at the gate! Defend the town"), Color.Lerp(HudKit.Danger, Color.white, beat * 0.5f));
    }

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, Loc.T("El mundo hoy", "The world today"), out bool close);
        var page = new Rect(r.x + P(28f), r.y + P(58f), r.width - P(56f), r.height - P(80f));

        bool any = guild.ActiveWorldEvent != WorldEventKind.None;
        float y = HudKit.Heading(page.x, page.y, page.width, any ? WorldEventRules.Name(guild.ActiveWorldEvent, Loc.IsEnglish) : Loc.T("Un día tranquilo", "A calm day"));
        y = HudKit.Note(page.x, y, page.width, any ? WorldEventRules.Summary(guild.ActiveWorldEvent, Loc.IsEnglish) + Loc.T($". Hasta el día {guild.WorldEventUntilDay}.", $". Until day {guild.WorldEventUntilDay}.") : Loc.T("No pasa nada fuera de lo normal en el reino.", "Nothing out of the ordinary in the realm."), any ? HudKit.White : HudKit.Dim, 15.5f) + P(18f);

        float corruption = guild.OverflowPressure / (float)DungeonOverflowTuning.MaxPressure;
        y = HudKit.Heading(page.x, y, page.width, Loc.T("Corrupción de las mazmorras", "Dungeon corruption"));
        HudKit.Bar(new Rect(page.x + P(10f), y, page.width - P(20f), P(18f)), corruption, Color.Lerp(HudKit.Gold, HudKit.Danger, corruption));
        HudKit.Text(new Rect(page.x, y, page.width, P(18f)), $"{guild.OverflowPressure}/{DungeonOverflowTuning.MaxPressure}", 13.5f, HudKit.White, anchor: TextAnchor.MiddleCenter, outline: true);
        y += P(34f);
        if (HudKit.Button(new Rect(page.xMax - P(236f), y, P(228f), P(34f)), Loc.T("Ver la defensa", "See the defence"), HudKit.Look.Dark)) hall.OpenPanel(GuildBootstrap.Panel.Licenses);
        if (!hall.AdventurerMode && HudKit.Button(new Rect(page.x, y, P(248f), P(34f)), Loc.T("Informe del inspector", "The inspector's report"), HudKit.Look.Dark)) hall.OpenPanel(GuildBootstrap.Panel.Inspection);
        y += P(50f);

        bool feast = GuildFestivals.FeastActive(guild), pays = guild.Copper >= GuildFestivalTuning.FeastCopperCost;
        var card = new Rect(page.x, page.yMax - P(112f), page.width, P(112f));
        HudKit.Card(card, HudKit.Gold);
        var dish = new Rect(card.x + P(14f), card.y + P(14f), P(82f), P(82f));
        if (feast) HudKit.Steam(new Rect(dish.x, dish.y - P(36f), dish.width, P(80f)), 1f, Color.white);
        HudKit.Turned(dish.center, dish.width, dish.height, GearIcons.OfResource(SurvivalTuning.FeastId), Color.white, Mathf.Sin(Time.unscaledTime * 1.5f) * 3f);
        HudKit.Text(new Rect(dish.xMax + P(16f), card.y + P(10f), card.width, P(28f)), Loc.T("Banquete para todos", "A feast for all"), 19f, HudKit.Gold, big: true);
        HudKit.Note(dish.xMax + P(16f), card.y + P(40f), card.width - P(350f), feast ? Loc.T($"Dura hasta el día {guild.FeastBuffUntilDay}: +10 % de experiencia y de recuperar resistencia.", $"It lasts until day {guild.FeastBuffUntilDay}: +10 % experience and stamina recovery.") : Loc.T("+18 de felicidad, nadie con hambre ni sed, y +10 % de experiencia y de recuperar resistencia.", "+18 happiness, nobody hungry or thirsty, and +10 % experience and stamina recovery."), HudKit.White, 14f);
        if (HudKit.Button(new Rect(card.xMax - P(226f), card.center.y - P(22f), P(212f), P(44f)), pays ? Loc.T($"Celebrar · {Currency.Format(GuildFestivalTuning.FeastCopperCost)}", $"Host it · {Currency.Format(GuildFestivalTuning.FeastCopperCost)}") : Loc.T("No alcanza la caja", "Not enough coin"), HudKit.Look.Gold, pays) && GuildFestivals.HostFeast(guild))
        {
            HudKit.Reveal(HudKit.Scene.Pan, GearIcons.OfResource("pan"), GearIcons.OfResource(SurvivalTuning.FeastId), Loc.T("¡Banquete!", "Feast!"), Loc.T("+18 de felicidad para todo el gremio", "+18 happiness for the whole guild"));
            GuildSfx.PlayGachaChime(Rarity.Rare);
            Save();
        }
        HudKit.EndMenu();
        if (close) ClosePanel();
    }
}

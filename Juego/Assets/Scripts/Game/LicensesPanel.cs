using AdventurersGuild.Core;
using UnityEngine;

// The guild's licences (F3) and the defence of the town when the dungeons overflow.
public sealed class LicensesPanel : GuildPanel
{
    public LicensesPanel(GuildBootstrap hall) : base(hall) { }

    const float Width = 1040f, Height = 590f;
    int licensesTab; // 0 licences, 1 invasion

    static float P(float v) => HudKit.Px(v);

    public override void Opened() { if (guild.OverflowActive) licensesTab = 1; }

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, licensesTab == 0 ? Loc.T("Licencias del gremio", "Guild licences") : Loc.T("Defensa del pueblo", "Defence of the town"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(70f), r.width - P(52f), r.height - P(92f));
        licensesTab = HudKit.Tabs(page.x, r.y + P(24f), new[] { Loc.T("Licencias", "Licences"), Loc.T("Invasión", "Invasion") }, licensesTab);
        if (licensesTab == 0)
        {
            HudKit.Text(new Rect(page.x, r.y + P(24f), page.width - P(110f), P(28f)), Loc.T($"Caja {Currency.Format(guild.Copper)}     Reputación {guild.Reputation}", $"Coffers {Currency.Format(guild.Copper)}     Reputation {guild.Reputation}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);
            DrawLicences(page);
        }
        else if (DrawInvasion(page)) { HudKit.EndMenu(); return; }
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    void DrawLicences(Rect page)
    {
        const int columns = 2;
        int rows = (GuildLicenseCatalog.All.Count + columns - 1) / columns;
        float gap = P(12f), w = (page.width - gap * (columns - 1)) / columns, h = (page.height - gap * (rows - 1)) / rows;
        for (int i = 0; i < GuildLicenseCatalog.All.Count; i++)
        {
            var def = GuildLicenseCatalog.All[i];
            bool owned = guild.HasLicense(def.License), can = guild.CanBuyLicense(def.License);
            string title = Loc.IsEnglish ? def.TitleEn : def.TitleEs;
            var c = new Rect(page.x + i % columns * (w + gap), page.y + i / columns * (h + gap), w, h);
            HudKit.Card(c, owned ? HudKit.Good : can ? HudKit.Gold : (Color?)null, owned ? new Color(0.37f, 0.86f, 0.55f, 0.12f) : (Color?)null);
            var icon = new Rect(c.x + P(12f), c.y + P(12f), P(70f), P(70f));
            if (can) HudKit.Glow(icon.center, P(52f) + P(5f) * Mathf.Sin(Time.unscaledTime * 3f), new Color(1f, 0.78f, 0.25f, 0.45f));
            HudKit.Well(icon, GearIcons.OfResource("licencia_gremio"), alpha: owned || can ? 1f : 0.45f, name: title);
            float x = icon.xMax + P(14f), tw = c.xMax - x - P(14f);
            HudKit.Fit(new Rect(x, c.y + P(8f), tw, P(26f)), title, 18f, owned ? HudKit.Good : HudKit.White, big: true);
            HudKit.Note(x, c.y + P(36f), tw, Loc.IsEnglish ? def.EffectEn : def.EffectEs, HudKit.White, 14f);
            if (owned)
            {
                HudKit.Text(new Rect(c.x, c.yMax - P(40f), c.width - P(18f), P(30f)), Loc.T("Desbloqueada", "Unlocked"), 17f, HudKit.Good, big: true, anchor: TextAnchor.MiddleRight);
                continue;
            }
            string rep = def.MinReputation > guild.Reputation ? Loc.T($"Pide {def.MinReputation} de reputación", $"Needs {def.MinReputation} reputation") : guild.Copper < def.CopperCost ? Loc.T("No alcanza la caja", "The coffers fall short") : "";
            HudKit.Fit(new Rect(c.x + P(14f), c.yMax - P(42f), c.width - P(230f), P(32f)), rep, 13.5f, HudKit.Danger);
            if (HudKit.Button(new Rect(c.xMax - P(214f), c.yMax - P(44f), P(200f), P(34f)), Currency.Format(def.CopperCost), HudKit.Look.Gold, can) && guild.TryBuyLicense(def.License))
            {
                HudKit.Reveal(HudKit.Scene.Magic, null, GearIcons.OfResource("licencia_gremio"), title, Loc.IsEnglish ? def.EffectEn : def.EffectEs);
                GuildSfx.PlayGachaChime(Rarity.Epic);
                Save();
            }
        }
    }

    // True when the player went to the gate: the scene changes.
    bool DrawInvasion(Rect page)
    {
        int trophies = hall.CountPlacedModel(FurnitureType.BossTrophy), dummies = hall.CountPlacedModel(FurnitureType.TrainingDummy);
        int defence = GuildInvasionRules.ComputeDefensePower(guild, trophies, dummies, hall.OutOnMission()), threat = GuildInvasionRules.ComputeThreatPower(guild);
        float y = page.y, corruption = guild.OverflowPressure / (float)DungeonOverflowTuning.MaxPressure;

        y = HudKit.Heading(page.x, y, page.width, Loc.T("Corrupción de las mazmorras", "Dungeon corruption"));
        if (corruption > 0.7f) HudKit.Glow(new Vector2(page.x + page.width * corruption, y + P(9f)), P(34f), new Color(1f, 0.25f, 0.3f, 0.4f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f)));
        HudKit.Bar(new Rect(page.x + P(10f), y, page.width - P(20f), P(18f)), corruption, Color.Lerp(HudKit.Gold, HudKit.Danger, corruption));
        HudKit.Text(new Rect(page.x, y, page.width, P(18f)), $"{guild.OverflowPressure}/{DungeonOverflowTuning.MaxPressure}", 13.5f, HudKit.White, anchor: TextAnchor.MiddleCenter, outline: true);
        y = HudKit.Note(page.x, y + P(26f), page.width, Loc.T("Las mazmorras sin despejar la suben. Al llenarse, una horda viene al pueblo.", "Dungeons left uncleared raise it. When full, a horde comes to town."), size: 14f) + P(14f);

        y = HudKit.Heading(page.x, y, page.width, Loc.T("Si vinieran hoy", "If they came today")) + P(26f);
        HudKit.Duel(new Rect(page.x + P(14f), y, page.width - P(28f), P(22f)), Loc.T($"Defensa {defence}", $"Defence {defence}"), defence, Loc.T($"Horda {threat}", $"Horde {threat}"), threat);
        y += P(38f);

        var spec = WallRules.SpecOf(guild.WallLevel);
        float third = (page.width - P(24f)) / 3f;
        HudKit.Figure(new Rect(page.x, y, third, P(54f)), Loc.T("Muralla", "Wall"), Loc.T($"Nivel {guild.WallLevel}", $"Level {guild.WallLevel}"), Loc.IsEnglish ? spec.NameEn : spec.NameEs);
        HudKit.Figure(new Rect(page.x + third + P(12f), y, third, P(54f)), Loc.T("Portón", "Gate"), $"{WallRules.GateMaxHpFor(guild):0}", Loc.T("de vida", "health"));
        HudKit.Figure(new Rect(page.x + (third + P(12f)) * 2f, y, third, P(54f)), Loc.T("Trofeos y muñecos", "Trophies & dummies"), $"{trophies + dummies}", Loc.T("ayudan a defender", "help the defence"));
        y = HudKit.Note(page.x, y + P(62f), page.width, Loc.T("La muralla se mejora en el escritorio del Jefe, en Pueblo.", "The wall is raised at the Boss's desk, under Town."), size: 13.5f);

        bool now = guild.OverflowActive;
        float h = P(52f), by = page.yMax - h;
        HudKit.Text(new Rect(page.x, by - P(40f), page.width, P(30f)), now ? Loc.T("¡Una horda está a las puertas! Si nadie la enfrenta, saquea el pueblo al amanecer.", "A horde is at the gate! If nobody meets it, it sacks the town at dawn.") : Loc.T("Ahora no hay ninguna horda.", "There is no horde now."), 16f, now ? new Color(1f, 0.45f + 0.2f * Mathf.Sin(Time.unscaledTime * 5f), 0.4f) : HudKit.Good, anchor: TextAnchor.MiddleCenter);
        if (HudKit.Button(new Rect(page.x + P(8f), by, page.width * 0.56f, h), Loc.T("Defender el portón tú mismo", "Defend the gate yourself"), HudKit.Look.Gold, now, size: 18f)) { hall.DefendGateInPerson(); return true; }
        if (!HudKit.Button(new Rect(page.x + page.width * 0.56f + P(24f), by, page.width * 0.44f - P(32f), h), Loc.T("Dejarlo a tus aventureros", "Leave it to your adventurers"), HudKit.Look.Blue, now, size: 16f)) return false;
        var rankBefore = guild.Rank;
        var res = GuildInvasionRules.ResolveDefense(guild, trophies, dummies, rng, hall.OutOnMission());
        if (res == null) return false;
        if (res.Victory && res.ShardCount > 0)
        {
            string sid = CoreRules.ShardIdForTier(res.ShardTier);
            if (guild.PlayerGear.AddResource(sid, res.ShardCount) < res.ShardCount)
                guild.Stock[sid] = (guild.Stock.TryGetValue(sid, out int c) ? c : 0) + res.ShardCount;
        }
        HudKit.Reveal(HudKit.Scene.Magic, null, res.Victory ? GearIcons.OfResource(CoreRules.ShardIdForTier(res.ShardTier)) : GearIcons.OfResource("arma_shield"), res.Victory ? Loc.T("¡Victoria!", "Victory!") : Loc.T("Contenida, con pérdidas", "Held, at a cost"), Loc.IsEnglish ? res.SummaryEn : res.SummaryEs, res.Victory ? HudKit.Gold : HudKit.Danger);
        if (res.Victory) GuildSfx.PlayGachaChime(Rarity.Legendary); else GuildSfx.PlayWaxStamp();
        if (guild.Rank > rankBefore) Promote();
        Save();
        return false;
    }
}

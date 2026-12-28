using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The "Bestiario" page: one tile per species with how many have fallen; what is known of the chosen one at the right. What a
// species is weak to shows once it is studied.
public partial class GuildBootstrap
{
    static readonly Species[] AllSpecies = (Species[])Enum.GetValues(typeof(Species));
    Species bestiaryPick;

    void DrawBestiaryPage(Rect page)
    {
        float side = HudKit.Px(350f), gap = HudKit.Px(10f), w = page.width - side - HudKit.Px(22f);
        const int columns = 3;
        int rows = (AllSpecies.Length + columns - 1) / columns;
        float cw = (w - gap * (columns - 1)) / columns, ch = (page.height - gap * (rows - 1)) / rows;
        for (int i = 0; i < AllSpecies.Length; i++)
        {
            var species = AllSpecies[i];
            var entry = guild.Bestiary.Get(species);
            int kills = entry?.Kills ?? 0;
            var tier = entry?.Tier ?? BestiaryTier.Unknown;
            var r = new Rect(page.x + i % columns * (cw + gap), page.y + i / columns * (ch + gap), cw, ch);
            if (HudKit.Pick(r, species == bestiaryPick)) bestiaryPick = species;
            HudKit.Fill(new Rect(r.x, r.y, HudKit.Px(3f), r.height), tier > BestiaryTier.Unknown ? HudKit.Good : HudKit.Dim);
            float x = r.x + HudKit.Px(18f), iw = r.width - HudKit.Px(32f);
            HudKit.Fit(new Rect(x, r.y + HudKit.Px(12f), iw, HudKit.Px(26f)), kills > 0 ? DisplayText.Of(species) : "???", 18f, kills > 0 ? HudKit.White : HudKit.Dim, big: true);
            HudKit.Text(new Rect(x, r.y + HudKit.Px(40f), iw, HudKit.Px(20f)), TierName(entry), 13.5f, tier > BestiaryTier.Unknown ? HudKit.Good : HudKit.Dim);
            HudKit.Text(new Rect(x, r.yMax - HudKit.Px(44f), iw, HudKit.Px(36f)), kills.ToString(), 27f, kills > 0 ? HudKit.Pale : HudKit.Dim, big: true, anchor: TextAnchor.MiddleRight);
        }

        var s = new Rect(page.xMax - side, page.y, side, page.height);
        HudKit.Side(s);
        DrawSpecies(new Rect(s.x + HudKit.Px(20f), s.y + HudKit.Px(14f), s.width - HudKit.Px(38f), s.height - HudKit.Px(26f)), bestiaryPick);
    }

    static string TierName(BestiaryEntry entry) => entry == null || entry.Kills <= 0 ? Loc.T("Desconocido", "Unknown") : entry.Tier switch
    {
        BestiaryTier.Master => Loc.T("Maestro", "Master"),
        BestiaryTier.Hunter => Loc.T("Cazador", "Hunter"),
        BestiaryTier.Studied => Loc.T("Estudiado", "Studied"),
        _ => Loc.T("Visto", "Seen"),
    };

    void DrawSpecies(Rect r, Species species)
    {
        var entry = guild.Bestiary.Get(species);
        int kills = entry?.Kills ?? 0;
        float x = r.x, y = r.y, w = r.width;
        HudKit.Fit(new Rect(x, y, w, HudKit.Px(32f)), kills > 0 ? DisplayText.Of(species) : "???", 23f, HudKit.White, big: true);
        y += HudKit.Px(38f);
        if (kills <= 0)
        {
            HudKit.Note(x, y, w, Loc.T("El gremio todavía no derrotó a ninguno.", "The guild has not beaten one yet."), size: 14f);
            return;
        }
        y = HudKit.Fact(x, y, w, Loc.T("Derrotados", "Beaten"), kills.ToString());
        if (entry.EliteKills > 0) y = HudKit.Fact(x, y, w, Loc.T("De élite", "Elites"), entry.EliteKills.ToString());
        if (entry.BossKills > 0) y = HudKit.Fact(x, y, w, Loc.T("Jefes", "Bosses"), entry.BossKills.ToString());
        y = HudKit.Fact(x, y, w, Loc.T("Último", "Last"), Loc.T($"día {entry.LastDefeatedDay}", $"day {entry.LastDefeatedDay}")) + HudKit.Px(8f);
        y = HudKit.Heading(x, y, w, Loc.T("Lo que enseña", "What it teaches"));
        y = HudKit.Note(x, y, w, Sentence(DisplayText.Lesson(species)), HudKit.White, 14f) + HudKit.Px(8f);

        y = HudKit.Heading(x, y, w, Loc.T("Lo que sabes", "What you know"));
        if (!entry.WeaknessRevealed) y = HudKit.Note(x, y, w, Loc.T($"Derrota {BestiaryTuning.StudiedKills} para conocer sus debilidades.", $"Beat {BestiaryTuning.StudiedKills} to learn its weaknesses."), size: 14f);
        else
        {
            var resist = EnemyCatalog.Of(species).Resist;
            var weak = new List<string>();
            var strong = new List<string>();
            for (int i = 0; resist != null && i < resist.Length; i++)
                if (resist[i] != 0f) (resist[i] < 0f ? weak : strong).Add($"{Sentence(DisplayText.DamageOf((Element)i))} {(resist[i] < 0f ? "+" : "−")}{Mathf.Abs(resist[i]) * 100f:0} %");
            y = HudKit.Fact(x, y, w, Loc.T("Le duele", "Weak to"), weak.Count > 0 ? string.Join("\n", weak) : Loc.T("nada en especial", "nothing special"), HudKit.Good);
            y = HudKit.Fact(x, y, w, Loc.T("Resiste", "Resists"), strong.Count > 0 ? string.Join("\n", strong) : Loc.T("nada en especial", "nothing special"), HudKit.Danger);
        }
        y += HudKit.Px(8f);

        // What the kills give: the step it is on, and the next.
        y = HudKit.Heading(x, y, w, Loc.T("Daño contra esta especie", "Damage against it"));
        void Step(int at, float bonus, string name)
        {
            bool has = kills >= at;
            HudKit.Text(new Rect(x, y, w, HudKit.Px(21f)), $"{name} · {at}", 14f, has ? HudKit.White : HudKit.Dim);
            HudKit.Text(new Rect(x, y, w, HudKit.Px(21f)), $"+{bonus * 100f:0} %", 15f, has ? HudKit.Good : HudKit.Dim, big: true, anchor: TextAnchor.MiddleRight);
            y += HudKit.Px(23f);
        }
        Step(BestiaryTuning.StudiedKills, BestiaryTuning.StudiedDamageBonus, Loc.T("Estudiado", "Studied"));
        Step(BestiaryTuning.HunterKills, BestiaryTuning.HunterDamageBonus, Loc.T("Cazador", "Hunter"));
        Step(BestiaryTuning.MasterKills, BestiaryTuning.MasterDamageBonus, Loc.T("Maestro", "Master"));
    }
}

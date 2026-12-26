using System;
using AdventurersGuild.Core;
using UnityEngine;

public partial class GuildBootstrap
{
    Vector2 bestiaryScroll;

    void DrawInventoryBestiaryPage(Rect area)
    {
        if (guild == null) return;
        float s = UiTheme.Scale;
        float pad = Mathf.Round(10f * s);
        GUILayout.BeginArea(area);
        GUILayout.Label(Loc.T("BESTIARIO DEL GREMIO", "GUILD BESTIARY"), UiTheme.WindowTitle);
        GUILayout.Label(
            Loc.T(
                $"Bajas totales: {guild.Bestiary.TotalKills} · Estudiado (5): +5% daño y debilidades · Cazador (15): +10% · Maestro (50): +15%",
                $"Total kills: {guild.Bestiary.TotalKills} · Studied (5): +5% dmg & weaknesses · Hunter (15): +10% · Master (50): +15%"),
            UiTheme.WindowSmall);
        GUILayout.Space(pad * 0.5f);

        bestiaryScroll = GUILayout.BeginScrollView(bestiaryScroll);
        foreach (Species sp in Enum.GetValues(typeof(Species)))
        {
            var entry = guild.Bestiary.Get(sp);
            int kills = entry?.Kills ?? 0;
            string tier = entry == null ? Loc.T("Desconocido", "Unknown") : entry.Tier switch
            {
                BestiaryTier.Master => Loc.T("Maestro (+15%)", "Master (+15%)"),
                BestiaryTier.Hunter => Loc.T("Cazador (+10%)", "Hunter (+10%)"),
                BestiaryTier.Studied => Loc.T("Estudiado (+5%)", "Studied (+5%)"),
                _ => Loc.T("Avistado", "Sighted"),
            };
            string extra = entry != null && (entry.EliteKills > 0 || entry.BossKills > 0)
                ? $"  ·  ★ {entry.EliteKills}  ·  ♛ {entry.BossKills}"
                : "";
            string row = $"{DisplayText.Of(sp),-18} | {Loc.T("Bajas", "Kills")}: {kills,3} | {tier}{extra}";
            GUILayout.Label(row, kills > 0 ? UiTheme.WindowSmall : inventoryDimNoteStyle ?? UiTheme.WindowSmall);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}

using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The rival guild in the hall: the king's messenger's letters (a parchment card that stays a while) and the kingdom sheet
// on the contracts board (both guilds' rank and latest deeds). The rules are in Core/Guild.Rival.cs.
public partial class GuildBootstrap
{
    const float MessengerLetterSeconds = 14f;
    const float MessengerLetterWidth = 430f;
    const float MessengerLetterTop = 96f;
    const float MessengerCrestSide = 56f;
    const float SheetCrestSide = 84f;
    const int SheetCrestPixels = 128;
    const int SheetDeedsShown = 4;

    struct MessengerLetter { public string Title, Text; public Crest Seal; }

    readonly Queue<MessengerLetter> messengerLetters = new Queue<MessengerLetter>();
    MessengerLetter? currentLetter;
    float currentLetterUntil;
    bool showKingdomSheet;

    // Drained every frame: news come at dawn and when a party settles a race.
    void TellRivalNews()
    {
        if (guild?.Rival == null || guild.RivalInbox.Count == 0) return;
        var rival = guild.Rival;
        foreach (var n in guild.RivalInbox)
        {
            string text = RivalNewsText(n, rival);
            guild.News.Hear(n, rival.Name, guild.Day);
            Log(text, LogTab.Adventures);
            if (n.Kind == RivalNewsKind.RivalRose) continue; // news of the road, not a letter
            bool fromBoss = n.Kind == RivalNewsKind.DuelChallenge || n.Kind == RivalNewsKind.RaceChallenge;
            messengerLetters.Enqueue(new MessengerLetter
            {
                Title = fromBoss ? $"Carta de {rival.BossName}, de {rival.Name}" : "El mensajero del rey",
                Text = text,
                Seal = rival.Crest,
            });
        }
        guild.RivalInbox.Clear();
    }

    static string RivalNewsText(RivalNews n, RivalGuild rival) => n.Kind switch
    {
        RivalNewsKind.CrownSpecialOffered =>
            $"«La Corona necesita un grupo para {Mid(n.Mission)} (rango {n.Rank}), para el primero que acepte. Si mañana sigue en su tablón, se lo damos a {rival.Name}.»",
        RivalNewsKind.CrownSpecialTaken =>
            $"«{rival.Name} tomaron el contrato de la Corona: {n.Mission}.»",
        RivalNewsKind.DuelChallenge => DuelChallengeText(rival, n.TheirChampion),
        RivalNewsKind.RaceChallenge => RaceChallengeText(rival, n.Mission),
        RivalNewsKind.ChallengeWon => n.Duel
            ? $"En el campo de entrenamiento, {n.Champion} venció a {n.TheirChampion}, de {rival.Name}. La Corona lo anota (+{Guild.RivalChallengeWinReputation} de reputación)."
            : $"Limpiaron {Mid(n.Mission)} antes que {rival.Name}. La Corona lo anota (+{Guild.RivalChallengeWinReputation} de reputación).",
        RivalNewsKind.ChallengeLost => n.Duel
            ? (n.Champion == null
                ? $"Nadie salió al campo: {rival.Name} ganan el duelo sin pelear ({Guild.RivalChallengeLossReputation} de reputación)."
                : $"{n.TheirChampion}, de {rival.Name}, venció a {n.Champion} en el campo de entrenamiento ({Guild.RivalChallengeLossReputation} de reputación).")
            : $"{rival.Name} limpiaron {Mid(n.Mission)} primero ({Guild.RivalChallengeLossReputation} de reputación).",
        RivalNewsKind.RivalRose => $"{rival.Name} ascendieron a rango {n.Rank}.",
        _ => "",
    };

    static string DuelChallengeText(RivalGuild r, string champion) => r.Temper switch
    {
        RivalTemper.Proud => $"«Mañana al alba, en tu campo de entrenamiento, {champion} va a humillar a tu mejor aventurero. No llores después.»",
        RivalTemper.Honourable => $"«Propongo un duelo limpio entre campeones: {champion} contra el tuyo, mañana al alba en tu campo de entrenamiento. Que gane el mejor.»",
        RivalTemper.Sly => $"«Mañana al alba, en tu campo. {champion} ya conoce los trucos de tu gente… ¿y ustedes los suyos?»",
        _ => $"«¡Duelo! ¡Mañana al alba, en tu campo! {champion} trae los puños y yo traigo la cerveza.»",
    };

    static string RaceChallengeText(RivalGuild r, string mission) => r.Temper switch
    {
        RivalTemper.Proud => $"«{mission}: esa mazmorra ya tiene dueño. Tienen hasta pasado mañana para intentarlo, si se animan.»",
        RivalTemper.Honourable => $"«Una carrera: el primer gremio que limpie {Mid(mission)}. Dos días. Suerte.»",
        RivalTemper.Sly => $"«¿{mission}? Nosotros ya tenemos el mapa. Dos días, a ver quién llega primero.»",
        _ => $"«¡Carrera hasta {Mid(mission)}! ¡Dos días! ¡El que pierde paga la ronda!»",
    };

    static string TemperName(RivalGuild r) => r.Temper switch
    {
        RivalTemper.Proud => r.BossGender == Gender.Female ? "orgullosa" : "orgulloso",
        RivalTemper.Honourable => "de palabra",
        RivalTemper.Sly => r.BossGender == Gender.Female ? "astuta" : "astuto",
        _ => r.BossGender == Gender.Female ? "bulliciosa" : "bullicioso",
    };

    static string RivalDeedText(RivalDeed d)
    {
        string date = $"{CalendarRules.DayOfMonth(d.Day)} de {DisplayText.Of(CalendarRules.SeasonOf(d.Day))}";
        return d.Kind switch
        {
            RivalDeedKind.Dungeon => $"{date}: limpiaron {Mid(d.Name)} (rango {d.Rank})",
            RivalDeedKind.CrownContract => $"{date}: se llevaron el contrato de la Corona para {Mid(d.Name)}",
            RivalDeedKind.ChallengeWon => d.Name == null ? $"{date}: nos ganaron un duelo" : $"{date}: limpiaron {Mid(d.Name)} antes que nosotros",
            _ => $"{date}: los echaron de {Mid(d.Name)}",
        };
    }

    // A place name inside a sentence: "La Cripta de Sal" reads "la Cripta de Sal".
    static string Mid(string name) =>
        name != null && (name.StartsWith("La ") || name.StartsWith("El ") || name.StartsWith("Las ") || name.StartsWith("Los "))
            ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name;

    void DrawMessengerLetter()
    {
        if (currentLetter == null || Time.unscaledTime >= currentLetterUntil)
        {
            currentLetter = messengerLetters.Count > 0 ? messengerLetters.Dequeue() : (MessengerLetter?)null;
            currentLetterUntil = Time.unscaledTime + MessengerLetterSeconds;
        }
        if (!(currentLetter is MessengerLetter letter)) return;
        if (showPause || showMainMenu || showCreator || showKingdomMenu || showInventoryMenu || ReturnSummaryOpen || MapOpen) return;
        EnsureContractsStyles();
        float s = UiTheme.Scale;
        float w = Mathf.Min(Mathf.Round(MessengerLetterWidth * s), Screen.width - 24f);
        float crest = Mathf.Round(MessengerCrestSide * s);
        float textW = w - UiTheme.NoteBox.padding.horizontal - crest - Mathf.Round(10f * s);
        float h = UiTheme.NoteBox.padding.vertical + Mathf.Max(crest, contractsPosterTitleStyle.CalcHeight(new GUIContent(letter.Title), textW)
            + contractsRowStyle.CalcHeight(new GUIContent(letter.Text), textW) + Mathf.Round(4f * s));
        var area = new Rect(Screen.width - w - Mathf.Round(16f * s), Mathf.Round(MessengerLetterTop * s), w, h);
        GUILayout.BeginArea(area, UiTheme.NoteBox);
        GUILayout.BeginHorizontal();
        if (letter.Seal != null) GUILayout.Label(CrestArt.Shield(letter.Seal, SheetCrestPixels), GUILayout.Width(crest), GUILayout.Height(crest));
        GUILayout.BeginVertical();
        GUILayout.Label(letter.Title, contractsPosterTitleStyle, GUILayout.Width(textW));
        GUILayout.Label(letter.Text, contractsRowStyle, GUILayout.Width(textW));
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    // Inside the contracts window, in place of the list.
    void DrawKingdomSheet(float s)
    {
        var rival = guild.Rival;
        GUILayout.BeginHorizontal();
        DrawSheetColumn(guild.Crest, string.IsNullOrEmpty(guild.Name) ? "Nuestro gremio" : guild.Name, null,
            guild.Rank, guild.Reputation, OurDeeds(), s);
        GUILayout.Space(Mathf.Round(16f * s));
        if (rival != null)
        {
            var deeds = new List<string>();
            for (int i = rival.Deeds.Count - 1; i >= 0 && deeds.Count < SheetDeedsShown; i--) deeds.Add(RivalDeedText(rival.Deeds[i]));
            DrawSheetColumn(rival.Crest, rival.Name, $"Jefe: {rival.BossName}, {TemperName(rival)}", rival.Rank, rival.Reputation, deeds, s);
        }
        else DrawSheetColumn(null, "Gremio rival", "Todavía no se sabe de ellos.", Rank.F, 0, new List<string>(), s);
        GUILayout.EndHorizontal();
        GUILayout.FlexibleSpace();
        GUILayout.Label("En juego con el rival", contractsPosterTitleStyle);
        int stakes = 0;
        foreach (var m in guild.Board)
            if (m.Stake == RivalStake.CrownSpecial)
            {
                stakes++;
                int days = ContractList.DaysLeft(guild, m);
                GUILayout.Label($"· Contrato de la Corona para el primero: {m.Name} ({(days <= 0 ? "mañana es del rival" : "hasta mañana")})", contractsRowStyle);
            }
        if (guild.ActiveRace is Mission race)
        {
            stakes++;
            GUILayout.Label($"· Carrera: el primero que limpie {Mid(race.Name)}", contractsRowStyle);
        }
        if (rival != null && rival.DuelDay > 0)
        {
            stakes++;
            GUILayout.Label($"· Duelo en el campo de entrenamiento contra {rival.TheirChampion}, al alba del día {rival.DuelDay}", contractsRowStyle);
        }
        if (stakes == 0) GUILayout.Label("Nada por ahora.", contractsHintStyle);
    }

    List<string> OurDeeds()
    {
        var deeds = new List<string>();
        for (int i = guild.Deeds.Count - 1; i >= 0 && deeds.Count < SheetDeedsShown; i--) deeds.Add(guild.Deeds[i].Text);
        return deeds;
    }

    void DrawSheetColumn(Crest crest, string name, string boss, Rank rank, int reputation, List<string> deeds, float s)
    {
        GUILayout.BeginVertical(GUILayout.Width(Mathf.Round(ContractsMenuWidth * 0.46f * s)));
        GUILayout.BeginHorizontal();
        float side = Mathf.Round(SheetCrestSide * s);
        if (crest != null) GUILayout.Label(CrestArt.Shield(crest, SheetCrestPixels), GUILayout.Width(side), GUILayout.Height(side));
        GUILayout.BeginVertical();
        GUILayout.Label(name, contractsPosterTitleStyle);
        if (boss != null) GUILayout.Label(boss, contractsHintStyle);
        string next = rank == Rank.S ? "" : $" (rango {rank + 1} a {Guild.RankThresholds[(int)rank + 1]})";
        GUILayout.Label($"Rango {rank} · {reputation} de reputación{next}", contractsRowStyle);
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.Label("Últimas hazañas", contractsPosterTitleStyle);
        if (deeds.Count == 0) GUILayout.Label("Ninguna todavía.", contractsHintStyle);
        foreach (var d in deeds) GUILayout.Label("· " + d, contractsRowStyle);
        GUILayout.EndVertical();
    }
}

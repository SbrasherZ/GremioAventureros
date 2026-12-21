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
    float currentLetterLeft;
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
        string date = DisplayText.Date(d.Day);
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

    // Any window or note in the middle of the screen hides the letter, which waits (its seconds only run while it shows),
    // so it never lies on top of another paper (author, 2026-12-03).
    bool MessengerLetterHidden =>
        showPause || showMainMenu || showCreator || showKingdomMenu || showInventoryMenu || ReturnSummaryOpen || MapOpen
        || counterMode || showPartyNote || showPlotNote || showTradeNote || showBossMenu || showStorageMenu || showShowcaseMenu
        || openShop != null || showContractsMenu || showClassMenu || TutorialDialogueShown;

    void DrawMessengerLetter()
    {
        if (currentLetter == null || currentLetterLeft <= 0f)
        {
            currentLetter = messengerLetters.Count > 0 ? messengerLetters.Dequeue() : (MessengerLetter?)null;
            currentLetterLeft = MessengerLetterSeconds;
        }
        if (!(currentLetter is MessengerLetter letter)) return;
        if (MessengerLetterHidden) return;
        if (Event.current.type == EventType.Repaint) currentLetterLeft -= Time.unscaledDeltaTime;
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

    // ---------- The kingdom sheet: a paper pinned on the board's wood (author, 2026-12-03: "es como un papel pegado") ----------

    const float SheetBoardInset = 22f;      // wood left around the paper
    const float SheetPaperPadding = 26f;    // paper margin around the writing
    const float SheetBottomMargin = 1.3f;   // paper under the buttons, in paddings
    const float SheetShadowOffset = 6f;     // the paper's drop shadow on the wood
    const float SheetShadowAlpha = 0.45f;
    const float SheetPinSide = 26f;
    const float SheetPinInset = 30f;        // pin centre from the paper's top corners
    const float SheetRuleAlpha = 0.35f;     // ink rules under the title and between the columns
    const float SheetEdgeRag = 5f;          // how ragged the paper edge is, in pixels
    const float SheetEdgeBurn = 22f;        // the aged band along the edge, in pixels
    const int SheetWoodPixels = 256;
    const int SheetPinPixels = 48;

    static Texture2D sheetWoodTex, sheetPinTex, sheetPaperTex;
    static GUIStyle sheetPaperStyle;

    // Draws the wood and the paper over the whole window and returns the rect to write in.
    Rect DrawPinnedSheetBack(Rect window, float s)
    {
        float inset = Mathf.Round(SheetBoardInset * s);
        var paper = new Rect(window.x + inset, window.y + inset, window.width - 2f * inset, window.height - 2f * inset);
        if (Event.current.type == EventType.Repaint)
        {
            var wood = SheetWood();
            GUI.DrawTextureWithTexCoords(window, wood, new Rect(0f, 0f, window.width / wood.width, window.height / wood.height));
            DrawFrame(window, Mathf.Max(2f, Mathf.Round(3f * s)), new Color(0.16f, 0.10f, 0.05f, 1f));
            var tex = SheetPaper(Mathf.RoundToInt(paper.width), Mathf.RoundToInt(paper.height));
            float sh = Mathf.Round(SheetShadowOffset * s);
            var keep = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, SheetShadowAlpha);
            GUI.DrawTexture(new Rect(paper.x + sh, paper.y + sh, paper.width, paper.height), tex);
            GUI.color = keep;
            GUI.DrawTexture(paper, tex);
            float pin = Mathf.Round(SheetPinSide * s), pinIn = Mathf.Round(SheetPinInset * s);
            DrawPin(new Vector2(paper.x + pinIn, paper.y + pinIn * 0.6f), pin);
            DrawPin(new Vector2(paper.xMax - pinIn, paper.y + pinIn * 0.6f), pin);
        }
        float pad = Mathf.Round(SheetPaperPadding * s);
        // The buttons sit at the bottom of the writing: a full margin under them keeps them off the ragged, burnt edge.
        return new Rect(paper.x + pad, paper.y + pad * 0.7f, paper.width - 2f * pad, paper.height - pad * 0.7f - pad * SheetBottomMargin);
    }

    static GUIStyle SheetPaperStyle => sheetPaperStyle ??= new GUIStyle();

    static void DrawPin(Vector2 centre, float side)
    {
        var tex = SheetPin();
        var keep = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.4f);
        GUI.DrawTexture(new Rect(centre.x - side * 0.5f + side * 0.15f, centre.y - side * 0.5f + side * 0.2f, side, side), tex);
        GUI.color = keep;
        GUI.DrawTexture(new Rect(centre.x - side * 0.5f, centre.y - side * 0.5f, side, side), tex);
    }

    static void DrawFrame(Rect r, float t, Color c)
    {
        var keep = GUI.color;
        GUI.color = c;
        var white = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), white);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), white);
        GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), white);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), white);
        GUI.color = keep;
    }

    // A thin ink line taking layout room: horizontal under a heading, vertical between the columns.
    static void SheetRule(bool vertical, float s, float room)
    {
        Rect r = vertical
            ? GUILayoutUtility.GetRect(room, 1f, GUILayout.Width(room), GUILayout.ExpandHeight(true))
            : GUILayoutUtility.GetRect(1f, room, GUILayout.ExpandWidth(true), GUILayout.Height(room));
        if (Event.current.type != EventType.Repaint) return;
        var keep = GUI.color;
        var ink = UiTheme.NoteTextColor;
        GUI.color = new Color(ink.r, ink.g, ink.b, SheetRuleAlpha);
        float t = Mathf.Max(1f, Mathf.Round(s));
        GUI.DrawTexture(vertical ? new Rect(r.center.x - t * 0.5f, r.y, t, r.height) : new Rect(r.x, r.center.y - t * 0.5f, r.width, t), Texture2D.whiteTexture);
        GUI.color = keep;
    }

    // Planks of dark oak, tiled.
    static Texture2D SheetWood()
    {
        if (sheetWoodTex) return sheetWoodTex;
        int n = SheetWoodPixels, plank = n / 4;
        var px = new Color[n * n];
        var baseA = new Color(0.36f, 0.23f, 0.13f);
        var baseB = new Color(0.30f, 0.19f, 0.10f);
        for (int y = 0; y < n; y++)
        {
            int row = y / plank;
            Color plankColour = (row % 2 == 0) ? baseA : baseB;
            bool seam = y % plank < 2;
            for (int x = 0; x < n; x++)
            {
                float grain = Mathf.PerlinNoise(x * 0.012f + row * 17f, y * 0.35f + row * 5f);
                float fine = Mathf.PerlinNoise(x * 0.09f + row * 3f, y * 0.9f);
                Color c = plankColour * (0.82f + 0.28f * grain + 0.06f * fine);
                if (seam) c *= 0.45f;
                c.a = 1f;
                px[y * n + x] = c;
            }
        }
        sheetWoodTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        sheetWoodTex.SetPixels(px);
        sheetWoodTex.Apply();
        return sheetWoodTex;
    }

    // A round brass-and-red pin with a highlight.
    static Texture2D SheetPin()
    {
        if (sheetPinTex) return sheetPinTex;
        int n = SheetPinPixels;
        var px = new Color[n * n];
        float r = n * 0.5f - 1f;
        var head = new Color(0.62f, 0.12f, 0.09f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                // light from the top left (texture y runs upwards)
                float lx = dx / r + 0.35f, ly = dy / r - 0.35f;
                float shine = Mathf.Clamp01(1f - Mathf.Sqrt(lx * lx + ly * ly) * 2.2f);
                float shade = 0.65f + 0.35f * Mathf.Clamp01(1f - d / r);
                Color c = Color.Lerp(head * shade, Color.white, shine * 0.85f);
                if (d > r - 2.5f) c *= 0.6f; // rim
                c.a = a;
                px[y * n + x] = c;
            }
        sheetPinTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        sheetPinTex.SetPixels(px);
        sheetPinTex.Apply();
        return sheetPinTex;
    }

    // Aged paper at its exact pixel size, so the ragged edge is not stretched: the note colour, a darker burnt band along
    // the edge, a few faint stains and fibres. Remade only when the size or the theme changes.
    static int sheetPaperW, sheetPaperH, sheetPaperVersion = -1;
    static Texture2D SheetPaper(int w, int h)
    {
        w = Mathf.Max(8, w); h = Mathf.Max(8, h);
        if (sheetPaperTex && sheetPaperW == w && sheetPaperH == h && sheetPaperVersion == UiTheme.Version) return sheetPaperTex;
        if (sheetPaperTex) Object.Destroy(sheetPaperTex);
        sheetPaperW = w; sheetPaperH = h; sheetPaperVersion = UiTheme.Version;
        Color paper = UiTheme.NoteBgColor;
        Color burnt = Color.Lerp(paper, new Color(0.45f, 0.30f, 0.14f), 0.55f);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                float rag = 1.5f + SheetEdgeRag * Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.7f);
                float a = Mathf.Clamp01(d - rag + 1f);
                float age = Mathf.Pow(Mathf.Clamp01((d - rag) / SheetEdgeBurn), 0.55f);
                Color c = Color.Lerp(burnt, paper, age);
                float stain = Mathf.PerlinNoise(x * 0.007f + 40f, y * 0.007f + 13f);
                c *= 1f - 0.07f * Mathf.Clamp01((stain - 0.45f) * 3f);
                c *= 0.985f + 0.03f * Mathf.PerlinNoise(x * 0.35f, y * 0.04f); // fibres along the sheet
                c.a = a;
                px[y * w + x] = c;
            }
        sheetPaperTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
        sheetPaperTex.SetPixels(px);
        sheetPaperTex.Apply();
        return sheetPaperTex;
    }

    // The writing on the paper, in place of the list.
    void DrawKingdomSheet(float s, float width)
    {
        var rival = guild.Rival;
        SheetRule(false, s, Mathf.Round(8f * s));
        GUILayout.Space(Mathf.Round(4f * s));
        float gap = Mathf.Round(28f * s);
        float colW = Mathf.Floor((width - gap) * 0.5f);
        GUILayout.BeginHorizontal();
        DrawSheetColumn(guild.Crest, string.IsNullOrEmpty(guild.Name) ? Loc.T("Nuestro gremio", "Our guild") : guild.Name, null,
            guild.Rank, guild.Reputation, OurDeeds(), s, colW);
        SheetRule(true, s, gap);
        if (rival != null)
        {
            var deeds = new List<string>();
            for (int i = rival.Deeds.Count - 1; i >= 0 && deeds.Count < SheetDeedsShown; i--) deeds.Add(RivalDeedText(rival.Deeds[i]));
            DrawSheetColumn(rival.Crest, rival.Name,
                Loc.IsEnglish ? $"Guildmaster: {rival.BossName}, {TemperName(rival)}" : $"Jefe: {rival.BossName}, {TemperName(rival)}",
                rival.Rank, rival.Reputation, deeds, s, colW);
        }
        else DrawSheetColumn(null, Loc.T("Gremio rival", "Rival guild"), Loc.T("Todavía no se sabe de ellos.", "No word from them yet."), Rank.F, 0, new List<string>(), s, colW);
        GUILayout.EndHorizontal();
        GUILayout.FlexibleSpace();
        SheetRule(false, s, Mathf.Round(10f * s));
        GUILayout.Label(Loc.T("En juego con el rival", "Active stakes with rival"), contractsPosterTitleStyle);
        int stakes = 0;
        foreach (var m in guild.Board)
            if (m.Stake == RivalStake.CrownSpecial)
            {
                stakes++;
                int days = ContractList.DaysLeft(guild, m);
                GUILayout.Label(
                    Loc.IsEnglish
                        ? $"· First-come Crown contract: {m.Name} ({(days <= 0 ? "goes to rival tomorrow" : "until tomorrow")})"
                        : $"· Contrato de la Corona para el primero: {m.Name} ({(days <= 0 ? "mañana es del rival" : "hasta mañana")})",
                    contractsRowStyle);
            }
        if (guild.ActiveRace is Mission race)
        {
            stakes++;
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"· Race: first to clear {Mid(race.Name)}"
                    : $"· Carrera: el primero que limpie {Mid(race.Name)}",
                contractsRowStyle);
        }
        if (rival != null && rival.DuelDay > 0)
        {
            stakes++;
            string when = rival.DuelDay == guild.Day + 1
                ? Loc.T("mañana al alba", "tomorrow at dawn")
                : (Loc.IsEnglish ? $"at dawn on {DisplayText.Date(rival.DuelDay)}" : $"al alba del {DisplayText.Date(rival.DuelDay)}");
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"· Training ground duel against {rival.TheirChampion}, {when}"
                    : $"· Duelo en el campo de entrenamiento contra {rival.TheirChampion}, {when}",
                contractsRowStyle);
        }
        if (stakes == 0) GUILayout.Label(Loc.T("Nada por ahora.", "Nothing at stake right now."), contractsHintStyle);
    }

    List<string> OurDeeds()
    {
        var deeds = new List<string>();
        for (int i = guild.Deeds.Count - 1; i >= 0 && deeds.Count < SheetDeedsShown; i--) deeds.Add(guild.Deeds[i].Text);
        return deeds;
    }

    void DrawSheetColumn(Crest crest, string name, string boss, Rank rank, int reputation, List<string> deeds, float s, float width)
    {
        GUILayout.BeginVertical(GUILayout.Width(width));
        GUILayout.BeginHorizontal();
        float side = Mathf.Round(SheetCrestSide * s);
        if (crest != null) GUILayout.Label(CrestArt.Shield(crest, SheetCrestPixels), GUILayout.Width(side), GUILayout.Height(side));
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginVertical();
        GUILayout.Label(name, contractsPosterTitleStyle);
        if (boss != null) GUILayout.Label(boss, contractsHintStyle);
        GUILayout.Label(Loc.IsEnglish ? $"Rank {rank} · {reputation} reputation" : $"Rango {rank} · {reputation} de reputación", contractsRowStyle);
        if (rank != Rank.S) GUILayout.Label(Loc.IsEnglish ? $"Rank {rank + 1} at {Guild.RankThresholds[(int)rank + 1]}" : $"Rango {rank + 1} a los {Guild.RankThresholds[(int)rank + 1]}", contractsHintStyle);
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.Label(Loc.T("Últimas hazañas", "Recent deeds"), contractsPosterTitleStyle);
        if (deeds.Count == 0) GUILayout.Label(Loc.T("Ninguna todavía.", "None yet."), contractsHintStyle);
        foreach (var d in deeds) GUILayout.Label("· " + d, contractsRowStyle);
        GUILayout.EndVertical();
    }
}

using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Order = AdventurerNpc.Order;
using State = AdventurerNpc.State;

// Viewers play from the stream chat: each one summons a single adventurer carrying their name and commands it with
// !unirse (or !invocar) [clase], !mision and !grupo, buy a plot and build on it with !parcela, restyle the house with !fachada and
// roll a new look with !estilo. Their adventurers are not autonomous:
// they wait idle in the hall for the next command, at any hour (they never go home on their own; their rest is not shown).
// No command to buy at the display cases: supplies do nothing for a viewer until crafting and needs exist.
public partial class GuildBootstrap
{
    // Where the chat comes from; Start picks Twitch when a channel is saved, else the simulated one.
    public static IChatSource ChatSource;
    const float CommandCooldown = 3f; // seconds between one viewer's commands; faster ones are ignored silently
    const float BalloonSeconds = 8f;
    const float LookCooldown = 10f; // seconds between one viewer's !estilo: each one rebuilds the whole figure
    // The viewers' panel keeps the latest answers until newer ones push them out (the author: 15 s and 4 lines got lost).
    const int MaxVisibleReplies = 8;
    const float TwitchFeedMargin = 10f;
    const float TwitchFeedWidth = 460f;
    const float TwitchFeedHeight = 320f;
    const float TwitchFeedMaxHeightShare = 0.45f;
    const float GuideBaseWidth = 680f, GuideBodyFontSize = 20f, GuideTitleFontSize = 28f;
    const string FeedTitle = "CHAT DE VIEWERS";
    const string FeedEmpty = "Escribe !unirse [clase] para entrar al gremio";
    // The F4 card the streamer shows on stream: the three steps of a viewer's first mission, then the extras.
    // Moderator commands (!quitar, !renombrar, !globos) and !pedido are left out on purpose.
    const string GuideTitle = "CÓMO JUGAR DESDE EL CHAT";
    const string GuideText =
        "<b>1. Entra al gremio:</b>  !unirse guerrero\n" +
        "     Clases: guerrero, caballero, luchador, ladrón, tirador, hechicero, brujo, sanador\n" +
        "<b>2. Pide una misión:</b>  !mision  —  si el Jefe dice que sí, sales de aventura\n" +
        "<b>3. ¿Te dijo que no?</b>  Arma grupo con !grupo y vuelve a pedir\n\n" +
        "<b>Extras</b>\n" +
        "!globo hola  —  tu aventurero lo dice en un globo\n" +
        "!estilo  —  aspecto nuevo al azar (hombre y mujer, uno y uno)\n" +
        "!armadura  —  muestra u oculta tu armadura en el gremio\n" +
        "!bolsa  —  cuánta plata tienes\n" +
        "!perfil  —  tu rango y nivel   !top  —  ranking MVP\n" +
        "!apoyar  —  llenar barra de hype   !votar 1-3  —  encuesta\n" +
        "!duelo @rival  —  duelo amistoso de viewers\n" +
        "!pujar 200  —  pujar en subasta en vivo   !torneo  —  ver torneo\n" +
        "!parcela  —  comprar terreno     !fachada  —  cambiar tu casa";
    bool showCommandGuide;
    GUIStyle twitchFeedTitleStyle, guideTitleStyle, guideTextStyle;
    float logToastsTop; // y of the «Sistema» box's top, measured as DrawLogToasts lays it out (Repaint)
    const float TwitchFeedBgAlpha = 0.45f;
    const float TwitchFeedTextAlpha = 0.88f;
    const float ChatPanelBaseWidth = 370f;
    const float ChatPanelBaseHeight = 320f;
    const float ChatPanelMargin = 10f;
    const float ChatPanelBottomOffset = 50f;
    const float ChatSendButtonWidth = 76f;
    const float ChatInputHeight = 30f;
    public const float NoticeSeconds = 5f;
    public const int MaxWaitingNotices = 6;
    const float NoticeFontScale = 1.35f;
    const float NoticeMaxWidth = 680f;
    const float NoticeGapBelowHud = 8f;
    const float NoticeSideMargin = 16f;
    public const int MaxPendingSummons = 5;
    string GuildFull => guild.StreamerMode ? $"el gremio llegó a su tope de {guild.Capacity} aventureros; prueba más tarde" // tables add no place there
        : "el gremio está lleno de aventureros del chat: el Jefe necesita construir más mesas";
    float chatPausedSeconds; // the game's clock stops in the pause menu, the viewers' does not
    float ChatNow => Time.time + chatPausedSeconds;
    readonly Dictionary<string, float> lastCommand = new Dictionary<string, float>();
    readonly Dictionary<string, float> lastBalloon = new Dictionary<string, float>();
    readonly Dictionary<string, float> lastLook = new Dictionary<string, float>();
    internal static readonly HashSet<string> bannedViewerIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase); // until the game is closed: every outing boots the hall anew
    static readonly List<(string userId, string name, AdventurerClass type, string note)> pendingSummons = new List<(string, string, AdventurerClass, string)>(); // too: nobody loses the place in the line
    readonly List<string> twitchVisibleReplies = new List<string>(MaxVisibleReplies);
    static Texture2D twitchFeedBgTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetChatStatics() => pendingSummons.Clear();

    GUIStyle twitchFeedStyle;
    int twitchFeedStyleVersion = -1;
    Vector2 chatScroll;

    struct ViewerNotice
    {
        public string Text;
        public bool IsDeath;
        public Adventurer Subject;
    }

    ViewerNotice? currentNotice;
    float currentNoticeUntil;
    readonly List<ViewerNotice> noticeQueue = new List<ViewerNotice>(MaxWaitingNotices);
    GUIStyle viewerNoticeStyle;
    int viewerNoticeStyleVersion = -1;

    public string CurrentViewerNotice
    {
        get
        {
            AdvanceViewerNotice();
            return currentNotice?.Text;
        }
    }

    static IChatSource CreateDefaultChatSource()
    {
        if (GameSettings.UnderTest)
            return new SimulatedChat();
        string channel = GameSettings.TwitchChannel;
        if (!string.IsNullOrEmpty(channel)) return new TwitchChat(channel);
        string kick = GameSettings.KickChannel;
        return string.IsNullOrEmpty(kick) ? (IChatSource)new SimulatedChat() : new KickChat(kick);
    }

    // Disposes the live Twitch or Kick connection, whichever is active.
    static void DisposeTwitchChat()
    {
        if (ChatSource is IChatLink link)
        {
            link.Dispose();
            ChatSource = null;
        }
    }

    // Only one platform at a time: connecting one forgets the other.
    void ConnectChat(bool kick, string rawInput)
    {
        string normalized = kick ? KickProtocol.NormalizeChannel(rawInput) : TwitchIrc.NormalizeChannel(rawInput);
        if (normalized == null) return;
        GameSettings.TwitchChannel = kick ? "" : normalized;
        GameSettings.KickChannel = kick ? normalized : "";
        twitchChannelInput = normalized;
        DisposeTwitchChat();
        chatOpen = false;
        ChatSource = kick ? (IChatSource)new KickChat(normalized) : new TwitchChat(normalized);
    }

    void DisconnectTwitchChat()
    {
        DisposeTwitchChat();
        GameSettings.TwitchChannel = "";
        GameSettings.KickChannel = "";
        twitchChannelInput = "";
        ChatSource = new SimulatedChat();
    }

    const int ChatMessagesPerFrame = 20; // the rest stay queued (TwitchChat.MaxQueuedMessages) for the next frames

    void UpdateChat()
    {
        var keys = Keyboard.current;
        if (keys != null && keys.f4Key.wasPressedThisFrame) showCommandGuide = !showCommandGuide;
        if (Time.timeScale == 0f) chatPausedSeconds += Time.unscaledDeltaTime;
        if (ChatSource == null) return;
        // A chat burst (raid, spam) is spread over frames: each command can save the game.
        for (int n = 0; n < ChatMessagesPerFrame && ChatSource.TryRead(out var message); n++)
            OnChat(message.userId, message.userName, message.text);
        SummonPending();
    }

    void OnChat(string userId, string userName, string text)
    {
        var command = ChatCommands.Parse(text, out string argument);
        if (command == ChatCommand.None || string.IsNullOrEmpty(userId) || Guild.IsPlayerViewerId(userId)) return; // ordinary chat, unknown commands and the player's reserved id: silence

        if (ChatCommands.IsModeratorCommand(command))
        {
            if (!ChatSource.IsModerator(userId)) return; // non-moderators ignored silently
            string modName = ChatCommands.SanitizeName(userName);
            if (modName == "") modName = "Moderador";
            HandleModeratorCommand(modName, command, argument);
            return; // skips per-user cooldown and needs no adventurer of their own
        }

        if (lastCommand.TryGetValue(userId, out float last) && ChatNow - last < CommandCooldown) return;
        lastCommand[userId] = ChatNow;

        string name = ChatCommands.SanitizeName(userName);
        if (name == "") name = ChatCommands.NoName;
        if (command == ChatCommand.Cheer)
        {
            bool boom = StreamHype.Cheer(userId, Time.unscaledTime);
            Reply(name, boom ? "¡BENDICIÓN DEL CHAT activada! (+10% EXP, +15% regen)" : $"¡Gracias por apoyar! Hype: {StreamHype.Value}/100");
            return;
        }
        if (command == ChatCommand.Vote)
        {
            if (int.TryParse(argument, out int opt) && StreamPoll.Vote(userId, opt))
                Reply(name, $"voto registrado para opción {opt}");
            else
                Reply(name, "no hay encuesta activa (o usa !votar 1, 2 o 3)");
            return;
        }
        if (command == ChatCommand.Top)
        {
            var top = ViewerTitles.TopByLevel(guild.Adventurers, 3);
            if (top.Count == 0) Reply(name, "aún no hay viewers en el ranking");
            else Reply(name, string.Join(" · ", top.ConvertAll(r => $"{r.Badge} {r.Name} [{r.Rank} Nv{r.Level}]")));
            return;
        }
        if (command == ChatCommand.Bid)
        {
            Reply(name, AuctionHouse.ViewerBid(userId, argument));
            return;
        }
        if (command == ChatCommand.Tournament)
        {
            var activeTournament = AuctionHouse.Tournament;
            if (activeTournament == null)
                Reply(name, "no hay torneo activo en este momento (pídele al Jefe que organice uno)");
            else if (activeTournament.IsFinished && activeTournament.Champion != null)
                Reply(name, $"último campeón del torneo: {activeTournament.Champion.ShownName}");
            else
                Reply(name, $"¡torneo en curso! ({activeTournament.MatchLog.Count} combates disputados)");
            return;
        }
        var npc = System.Array.Find(NpcsThisFrame(), n => n && !n.PlayerAvatar && n.Data.ViewerId == userId);
        if (npc) KeepChatName(npc.Data, name);
        if (command == ChatCommand.Summon) Summon(userId, name, argument, npc);
        else if (npc == null)
            Reply(name, pendingSummons.Exists(p => p.userId == userId) ? "sigues en la cola de invocación" : "primero entra al gremio con !unirse [clase]");
        else if (command == ChatCommand.Profile)
            Reply(name, $"{npc.Data.ShownName} [{npc.Data.Rank}] {DisplayText.Of(npc.Data.Class)} Nv {npc.Data.Level} · {Currency.Format(npc.Data.Copper)}");
        else if (command == ChatCommand.Duel)
        {
            var rival = FindChatViewerByTarget(argument);
            if (rival == null || rival == npc.Data) Reply(name, "usa !duelo @otro_viewer");
            else
            {
                var res = ViewerDuelRules.Resolve(npc.Data, rival, rng);
                Reply(name, $"¡DUELO! {res.Winner.ShownName} venció a {res.Loser.ShownName} en {res.Rounds} asaltos" + (res.CloseFinish ? " (¡final infartante!)" : ""));
            }
        }
        else if (command == ChatCommand.Balloon) Balloon(userId, name, argument, npc);
        else if (command == ChatCommand.Plot) Reply(name, PlotCommand(npc.Data)); // paperwork at any time: nobody has to walk
        else if (command == ChatCommand.Style) Reply(name, StyleCommand(npc.Data));
        else if (command == ChatCommand.Purse) Reply(name, PurseCommand(npc.Data));
        else if (npc.Current is not (State.Idle or State.Home or State.ToHome or State.AskingPlot or State.Gathering)) Reply(name, $"{npc.Data.ShownName} {Doing(npc)}: espera a que termine");
        else if (npc.Data.ClassPending && command is (ChatCommand.Mission or ChatCommand.Party)) Reply(name, $"{npc.Data.ShownName} todavía va al Cristal de vocación: pídelo de nuevo cuando verifique su clase"); // no contract takes them before
        else if (command == ChatCommand.Look) Look(userId, name, npc);
        else if (command == ChatCommand.Armour) ToggleArmourAtHome(name, npc);
        else if (!GuildHall.HallBoard || !GuildHall.HasCounterPlaced) Reply(name, NoBoardNote);
        else if (command == ChatCommand.Request) Request(name, argument, npc);
        else
        {
            npc.Command(command == ChatCommand.Mission ? Order.Mission : Order.Party);
            Reply(name, command == ChatCommand.Mission ? "va al tablón a tomar un encargo" : "va al tablón a buscar grupo");
        }
    }

    void HandleModeratorCommand(string modName, ChatCommand command, string argument)
    {
        if (command == ChatCommand.Balloons)
        {
            bool? toggle = ChatCommands.ParseBalloonsToggle(argument);
            if (toggle is bool enabled)
            {
                SetViewerBalloons(enabled);
                Reply(modName, enabled ? "globos encendidos" : "globos apagados");
            }
            else
            {
                Reply(modName, "usa !globos on o !globos off");
            }
            return;
        }

        if (command == ChatCommand.Remove)
        {
            var target = FindChatViewerByTarget(argument);
            if (target == null)
            {
                Reply(modName, RemoveFromQueue(argument) ? "quitado de la cola de invocación" : "no encuentro a ese aventurero");
                return;
            }
            RemoveViewerFromGuild(target);
            Reply(modName, "aventurero quitado del gremio");
            return;
        }

        if (command == ChatCommand.Rename)
        {
            if (!ChatCommands.TrySplitRename(argument, out string targetRaw, out string newNameRaw))
            {
                Reply(modName, "usa !renombrar @nombre nuevo nombre");
                return;
            }
            var target = FindChatViewerByTarget(targetRaw);
            if (target == null)
            {
                Reply(modName, "no encuentro a ese aventurero");
                return;
            }
            if (TryRenameViewer(target, newNameRaw, out string error))
                Reply(modName, $"ahora se llama {target.ShownName}");
            else
                Reply(modName, error);
        }
    }

    // A viewer who changed the name of their account is answered, and found by the moderators, by the new one.
    static void KeepChatName(Adventurer a, string name)
    {
        if (name is ChatCommands.FilteredName or ChatCommands.NoName || name == (a.ChatName ?? a.Name)) return;
        a.ChatName = name == a.Name ? null : name;
    }

    bool RemoveFromQueue(string rawTarget)
    {
        string key = ChatCommands.NormalizeTargetName(rawTarget);
        int at = string.IsNullOrEmpty(key) ? -1 : pendingSummons.FindIndex(p => ChatCommands.NormalizeTargetName(p.name) == key);
        if (at < 0) return false;
        bannedViewerIds.Add(pendingSummons[at].userId);
        pendingSummons.RemoveAt(at);
        return true;
    }

    Adventurer FindChatViewerByTarget(string rawTarget)
    {
        string key = ChatCommands.NormalizeTargetName(rawTarget);
        if (string.IsNullOrEmpty(key) || guild == null) return null;
        for (int i = 0; i < guild.Adventurers.Count; i++)
        {
            var a = guild.Adventurers[i];
            if (!Guild.IsChatViewer(a)) continue;
            if (ChatCommands.NormalizeTargetName(a.Name) == key) return a;
            if (!string.IsNullOrEmpty(a.ChatName) && ChatCommands.NormalizeTargetName(a.ChatName) == key) return a;
        }
        return null;
    }

    void SetViewerBalloons(bool enabled)
    {
        GameSettings.ViewerBalloons = enabled;
        if (!enabled) ClearViewerBalloons();
    }

    void ClearViewerBalloons()
    {
        bubbles.RemoveAll(b => b.viewerBalloon);
    }

    void RemoveViewerFromGuild(Adventurer a)
    {
        if (a == null || !Guild.IsChatViewer(a)) return;
        string userId = a.ViewerId;
        string removedName = a.Name;
        string removedChatName = a.ChatName;
        if (!string.IsNullOrEmpty(userId))
        {
            bannedViewerIds.Add(userId);
            pendingSummons.RemoveAll(p => string.Equals(p.userId, userId, System.StringComparison.OrdinalIgnoreCase));
        }
        if (selectedBossAdventurer == a) selectedBossAdventurer = null;
        if (renamingAdventurer == a) CloseRenameInput();
        if (confirmRemoveAdventurer == a) confirmRemoveAdventurer = null;
        if (string.Equals(logActorFilter, removedName, System.StringComparison.Ordinal)) logActorFilter = null;

        var npc = System.Array.Find(NpcsThisFrame(), n => n && n.Data == a);
        RemoveAdventurerNpc(a, npc, depositWeapons: false, walkOut: false, alreadyRemovedFromGuild: false);

        logToasts.RemoveAll(t =>
            ActivityLog.ContainsWholeWord(t.text, removedName)
            || (!string.IsNullOrEmpty(removedChatName) && ActivityLog.ContainsWholeWord(t.text, removedChatName)));
        RemoveNoticesForViewer(a);
        milestones.Forget(a);
        ScrubName(removedName, null);
        if (!string.IsNullOrEmpty(removedChatName) && !guild.Adventurers.Exists(o => o != a && o.Name == removedChatName)) ScrubName(removedChatName, null);
        Log("El Jefe quitó a un aventurero del chat");
        SummonUpToCapacity();
        RefreshTown();
        Save();
    }

    bool TryRenameViewer(Adventurer a, string rawName, out string error)
    {
        error = null;
        if (a == null || !Guild.IsChatViewer(a)) { error = "no se puede renombrar a ese aventurero"; return false; }
        string clean = ChatCommands.SanitizeName(rawName);
        if (string.IsNullOrEmpty(clean) || BalloonText.Clean(clean) == null)
        {
            error = "nombre no válido";
            return false;
        }
        if (guild.Adventurers.Exists(other => other != a && string.Equals(other.Name, clean, System.StringComparison.OrdinalIgnoreCase)))
        {
            error = "ese nombre ya está en uso";
            return false;
        }

        string oldName = a.Name;
        if (a.ChatName == null) a.ChatName = oldName;
        a.Name = clean;

        var npc = System.Array.Find(NpcsThisFrame(), n => n && n.Data == a);
        if (npc) npc.gameObject.name = clean;

        ScrubName(oldName, clean);
        // The tent and the house signs carry the name: drop them so the town builds them again.
        if (tents.TryGetValue(a, out var tent)) { Destroy(tent.tent); tents.Remove(a); }
        foreach (var h in guild.Homes)
            if (h.Owner == a) houseOwners.Remove(h);
        RefreshTown();
        UpdateNoticesOnRename(oldName, clean);
        Log($"El Jefe renombró a un aventurero a {clean}");
        Save();
        return true;
    }

    const string RemovedNameText = "un aventurero";

    // Takes a name off everything on screen and everything the guild remembers; newName null: the adventurer is gone.
    void ScrubName(string oldName, string newName)
    {
        string shown = newName ?? RemovedNameText;
        guild.ScrubName(oldName, newName, RemovedNameText);
        Paper.ScrubName(oldName, newName, RemovedNameText);
        activityLog.ReplaceName(oldName, shown);
        if (string.Equals(logActorFilter, oldName, System.StringComparison.Ordinal)) logActorFilter = newName;
        for (int i = 0; i < log.Count; i++)
            log[i] = ActivityLog.ReplaceWholeWord(log[i], oldName, shown);
        for (int i = 0; i < logToasts.Count; i++)
            logToasts[i] = (ActivityLog.ReplaceWholeWord(logToasts[i].text, oldName, shown), logToasts[i].until, logToasts[i].tint);
        for (int i = 0; i < reports.Count; i++)
            reports[i] = ActivityLog.ReplaceWholeWord(reports[i], oldName, shown);
    }

    void Request(string name, string argument, AdventurerNpc npc)
    {
        bool balloonsOn = GameSettings.ViewerBalloons;
        bool hadArgument = !string.IsNullOrWhiteSpace(argument);
        string clean = balloonsOn && hadArgument ? BalloonText.Clean(argument) : null;
        npc.Command(Order.Party);
        npc.PendingRequestMessage = clean;
        string reply = balloonsOn && hadArgument && clean == null
            ? "va al tablón a hacer su pedido (tu mensaje no se pudo mostrar)"
            : "va al tablón a hacer su pedido";
        Reply(name, reply);
        if (clean != null) Log($"{npc.Data.ShownName} pide una mazmorra: «{clean}»", actor: npc.Data);
    }

    // A new random look (body, face, hair, stance) until the viewer likes one; class, gender and everything else stay.
    void Look(string userId, string name, AdventurerNpc npc)
    {
        if (lastLook.TryGetValue(userId, out float last) && ChatNow - last < LookCooldown)
        {
            Reply(name, $"espera {Mathf.Max(1, Mathf.CeilToInt(LookCooldown - (ChatNow - last)))} s para cambiar otra vez");
            return;
        }
        lastLook[userId] = ChatNow;
        int seed;
        do seed = rng.Next(); while (seed == 0 || seed == npc.Data.LookSeed);
        npc.Data.LookSeed = seed;
        npc.Data.Gender = npc.Data.Gender == Gender.Male ? Gender.Female : Gender.Male; // the author: one and one, so both are seen
        npc.Restyle();
        SaveSoon();
        Reply(name, $"{npc.Data.ShownName} cambió de aspecto; usa !estilo otra vez si no te gusta");
    }

    void ToggleArmourAtHome(string name, AdventurerNpc npc)
    {
        npc.Data.ArmourAtHome = !npc.Data.ShowsArmourAtHome;
        SaveSoon();
        Reply(name, npc.Data.ShowsArmourAtHome ? $"{npc.Data.ShownName} lleva su armadura también en el gremio"
            : $"{npc.Data.ShownName} viste de civil en el gremio; la armadura, solo al salir de misión");
    }

    void Balloon(string userId, string name, string argument, AdventurerNpc npc)
    {
        if (!GameSettings.ViewerBalloons)
        {
            Reply(name, "los globos están apagados");
            return;
        }
        if (lastBalloon.TryGetValue(userId, out float last) && ChatNow - last < BalloonText.CooldownSeconds)
        {
            int wait = Mathf.Max(1, Mathf.CeilToInt(BalloonText.CooldownSeconds - (ChatNow - last)));
            Reply(name, $"espera {wait} s para hablar otra vez");
            return;
        }
        string clean = BalloonText.Clean(argument);
        if (clean == null)
        {
            Reply(name, "usa !globo seguido de lo que quieres decir, hasta 80 letras");
            return;
        }
        if (!npc.Visible)
        {
            Reply(name, $"{npc.Data.ShownName} {Doing(npc)}: ahora nadie lo oye");
            return;
        }
        lastBalloon[userId] = ChatNow;
        ShowBubble(npc, clean, BalloonSeconds, ViewerBubbleColor(userId), BalloonBubbleWidth, viewerBalloon: true);
        Log($"{npc.Data.ShownName} dice: «{clean}»", actor: npc.Data);
    }

    void Summon(string userId, string name, string argument, AdventurerNpc existing)
    {
        if (bannedViewerIds.Contains(userId)) { Reply(name, "el Jefe te quitó del gremio"); return; }
        if (existing != null) { Reply(name, Status(existing)); return; }
        if (!ChatCommands.MaySummon(GameSettings.SummonSubscribersOnly, ChatSource.IsModerator(userId), ChatSource.IsSubscriber(userId)))
        {
            Reply(name, "por ahora solo los suscriptores del canal pueden invocar");
            return;
        }
        if (pendingSummons.Exists(p => p.userId == userId)) { Reply(name, "ya estás en la cola de invocación"); return; }
        if (FullOfViewers) { Reply(name, GuildFull); return; }
        if (pendingSummons.Count >= MaxPendingSummons) { Reply(name, "la cola de invocación está llena; prueba más tarde"); return; }

        // Until every base class has its skills, the guild only takes the ones that do (DuelRules.SkilledClasses).
        var type = ChatCommands.ParseClass(argument);
        if (type is AdventurerClass asked && System.Array.IndexOf(DuelRules.SkilledClasses, asked) < 0) type = null;
        string note = type == null ? $" (clase al azar; las válidas son: {string.Join(", ", System.Array.ConvertAll(DuelRules.SkilledClasses, c => DisplayText.Of(c)))})" : "";
        pendingSummons.Add((userId, name, type ?? DuelRules.SkilledClasses[rng.Next(DuelRules.SkilledClasses.Length)], note));
        SummonPending();
        int place = pendingSummons.FindIndex(p => p.userId == userId);
        if (place >= 0) Reply(name, ArrivalsOnHold ? $"el gremio todavía no abre: estás en la cola (puesto {place + 1})"
            : $"el gremio está lleno: estás en la cola (puesto {place + 1}) y entrarás cuando un aventurero quede libre");
    }

    bool FullOfViewers => guild.Adventurers.Count >= guild.Capacity && guild.Adventurers.TrueForAll(a => a.ViewerId != null);

    // In order: into a free place, or one of the guild's own NPCs retires to make room. Never above the capacity.
    void SummonPending()
    {
        while (pendingSummons.Count > 0 && !ArrivalsOnHold)
        {
            var (userId, name, type, note) = pendingSummons[0];
            if (guild.Adventurers.Exists(a => a.ViewerId == userId)) { pendingSummons.RemoveAt(0); continue; } // another save already has them
            if (guild.Adventurers.Count >= guild.Capacity)
            {
                if (FullOfViewers) { Reply(name, GuildFull); pendingSummons.RemoveAt(0); continue; }
                var leaving = Replaceable();
                if (leaving == null) return; // all of them busy: try again next frame
                Retire(leaving, name);
            }
            pendingSummons.RemoveAt(0);
            // Traits from the user id: the same viewer always gets the same personality.
            var gender = rng.Next(2) == 0 ? Gender.Male : Gender.Female;
            string asked = name;
            name = ChatCommands.FreeName(name, n => guild.Adventurers.Exists(a => string.Equals(a.Name, n, System.StringComparison.OrdinalIgnoreCase)));
            var adventurer = new Adventurer(name) { ChatName = name == asked || asked is ChatCommands.FilteredName or ChatCommands.NoName ? null : asked, Gender = gender, Class = type, ViewerId = userId, Traits = guild.RollTraits(SaveFormat.StableHash(userId)) };
            Arrive(adventurer);
            TriggerSummoningBeam();
            guild.Adventurers.Add(adventurer);
            Say(Spawn(adventurer, onCircle: true), "arrival");
            Log($"{name} fue invocado desde el chat{TraitList(adventurer, " ({0})")}", actor: adventurer);
            string next = adventurer.ClassPending ? "Vas al Cristal de vocación a verificar tu clase; después usa" : "Usa";
            Reply(asked, $"llegaste al gremio: {DisplayText.Of(type)} de rango F, nivel 1{TraitList(adventurer, " ({0})")}. {next} !mision o !grupo; !estilo cambia tu aspecto y !bolsa muestra tu dinero{note}");
            SaveSoon();
        }
    }

    // One of the guild's own NPCs that is neither in a party nor on a mission, preferably idle in the hall.
    AdventurerNpc Replaceable()
    {
        AdventurerNpc pick = null;
        foreach (var n in NpcsThisFrame())
            if (!n.IsViewer && !InAnyParty(n) && (n.Current is State.Idle or State.Chatting or State.ToCounter or State.ToBoard or State.Returning or State.ToHome or State.Home) && (pick == null || n.Current == State.Idle))
                pick = n;
        return pick;
    }

    // The retiring NPC leaves its weapons and armour in the guild storage (the Boss can sell them) and takes its own copper home.
    void Retire(AdventurerNpc npc, string newcomer)
    {
        if (!npc) return;
        var a = npc.Data;
        var left = new List<string>();
        foreach (var w in new[] { a.MainHand, a.OffHand }) if (w != null) left.Add(DisplayText.WeaponName(w));
        foreach (var piece in a.Armour) if (piece != null) left.Add(GearText.Name(piece));
        RemoveAdventurerNpc(a, npc, depositWeapons: true, walkOut: false, alreadyRemovedFromGuild: false);
        Log($"{a.ShownName} vuelve a su mundo para dejar sitio a {newcomer}"
            + (left.Count > 0 ? $"; deja {string.Join(" y ", left)} en el almacén" : "")
            + (a.Copper > 0 ? $"; se lleva sus {Currency.Format(a.Copper)}" : ""), actor: a);
    }

    string Status(AdventurerNpc n) =>
        $"ya tienes a {n.Data.ShownName}: {DisplayText.ClassOf(n.Data)} de rango {n.Data.Rank}, nivel {n.Data.Level}{(n.Data.IsHero ? ", Héroe" : "")}"
        + $"{TraitList(n.Data, " ({0})")}; {Doing(n)}; tiene {Currency.Format(n.Data.Copper)}; {HomeStatus(n.Data)}";

    static string NoBoardNote => GuildHall.HallBoard ? "ahora no hay mostrador en el salón: pídele al Jefe que lo ponga" : "ahora no hay tablón en el salón: pídele al Jefe que lo ponga";

    static string Doing(AdventurerNpc n) => n.Leaving ? "se va del gremio" : n.ChangingClothes ? "se está poniendo la armadura" : n.Current switch
    {
        State.Idle => "espera órdenes en el salón",
        State.Chatting => "charla en el salón",
        State.ToBoard => "va al tablón",
        State.ToCounter => "va al mostrador",
        State.Waiting => "espera en un grupo",
        State.ToDoor => "sale a una misión",
        State.OnMission => "está de misión",
        State.ToHome => "se va a dormir",
        State.Home => "duerme",
        State.Escorting => "te acompaña en tu grupo",
        State.Strolling => "pasea por el pueblo",
        State.AskingPlot => "espera en el mostrador",
        State.Gathering => "charla en la plaza",
        _ => "vuelve al salón",
    };

    // One message per return: the result, whatever changed for them, and the narrated report when there is one.
    void ReportToViewer(Adventurer a, Mission m, MissionResult result, int levelBefore, Rank rankBefore, string found, string story)
    {
        if (!Guild.IsChatViewer(a)) return;
        string text = $"«{m.Name}»: {DisplayText.Of(result)}";
        if (a.Rank > rankBefore) text += $"; asciende a rango {a.Rank}";
        else if (a.Level > levelBefore) text += $"; sube a nivel {a.Level}" + (a.IsHero ? ": ¡ahora es Héroe!" : "");
        if (found != null) text += $"; {found}";
        if (story != null) text += $". {story}";
        TellViewer(a, text);
        EnqueueViewerReturnNotice(a, m, result, levelBefore, rankBefore);
    }

    void TellViewer(Adventurer a, string text)
    {
        if (Guild.IsChatViewer(a)) Reply(a.ChatName ?? a.Name, text);
    }

    void Reply(string name, string text) => ChatSource.Reply($"@{ChatCommands.LoginOf(name)} {text}");

    static string NoticeResultText(MissionResult result) => result switch
    {
        MissionResult.Success => "Éxito",
        MissionResult.Partial => "Parcial",
        MissionResult.Defeat => "Derrota",
        _ => "Fracaso",
    };

    void EnqueueViewerReturnNotice(Adventurer a, Mission m, MissionResult result, int levelBefore, Rank rankBefore)
    {
        if (!Guild.IsChatViewer(a) || m == null) return;
        string text = $"{a.ShownName} volvió: {NoticeResultText(result)} · «{m.Name}»";
        if (a.Rank > rankBefore) text += $" · asciende a rango {a.Rank}";
        else if (a.Level > levelBefore) text += $" · subió a nivel {a.Level}" + (a.IsHero ? " (¡Héroe!)" : "");
        EnqueueViewerNotice(a, text, isDeath: false);
    }

    void EnqueueViewerDeathNotice(Adventurer a, Mission m)
    {
        if (!Guild.IsChatViewer(a) || m == null) return;
        EnqueueViewerNotice(a, $"{a.ShownName} murió en «{m.Name}»", isDeath: true);
    }

    void EnqueueViewerNotice(Adventurer subject, string text, bool isDeath)
    {
        if (!Guild.IsChatViewer(subject) || string.IsNullOrEmpty(text)) return;
        AdvanceViewerNotice();
        var item = new ViewerNotice { Subject = subject, Text = text, IsDeath = isDeath };
        if (currentNotice == null)
        {
            currentNotice = item;
            currentNoticeUntil = Time.unscaledTime + NoticeSeconds;
            return;
        }
        if (isDeath)
        {
            int insertAt = 0;
            while (insertAt < noticeQueue.Count && noticeQueue[insertAt].IsDeath) insertAt++;
            if (noticeQueue.Count >= MaxWaitingNotices)
            {
                int dropIdx = insertAt < noticeQueue.Count ? insertAt : 0;
                noticeQueue.RemoveAt(dropIdx);
                if (dropIdx < insertAt) insertAt--;
            }
            noticeQueue.Insert(insertAt, item);
        }
        else
        {
            if (noticeQueue.Count >= MaxWaitingNotices)
            {
                int dropIdx = noticeQueue.FindIndex(n => !n.IsDeath);
                if (dropIdx < 0) return; // queue full of death notices: keep them
                noticeQueue.RemoveAt(dropIdx);
            }
            noticeQueue.Add(item);
        }
    }

    void AdvanceViewerNotice()
    {
        if (currentNotice != null && Time.unscaledTime >= currentNoticeUntil)
        {
            if (noticeQueue.Count > 0)
            {
                currentNotice = noticeQueue[0];
                noticeQueue.RemoveAt(0);
                currentNoticeUntil = Time.unscaledTime + NoticeSeconds;
            }
            else
            {
                currentNotice = null;
            }
        }
    }

    void ClearViewerNotices()
    {
        currentNotice = null;
        noticeQueue.Clear();
    }

    void RemoveNoticesForViewer(Adventurer a)
    {
        if (a == null) return;
        noticeQueue.RemoveAll(n => n.Subject == a);
        if (currentNotice is ViewerNotice active && active.Subject == a)
        {
            currentNotice = null;
            if (noticeQueue.Count > 0)
            {
                currentNotice = noticeQueue[0];
                noticeQueue.RemoveAt(0);
                currentNoticeUntil = Time.unscaledTime + NoticeSeconds;
            }
        }
    }

    void UpdateNoticesOnRename(string oldName, string newName)
    {
        if (currentNotice is ViewerNotice active)
        {
            active.Text = ActivityLog.ReplaceWholeWord(active.Text, oldName, newName);
            currentNotice = active;
        }
        for (int i = 0; i < noticeQueue.Count; i++)
        {
            var n = noticeQueue[i];
            n.Text = ActivityLog.ReplaceWholeWord(n.Text, oldName, newName);
            noticeQueue[i] = n;
        }
    }

    void EnsureViewerNoticeStyle()
    {
        if (viewerNoticeStyle != null && viewerNoticeStyleVersion == UiTheme.Version) return;
        viewerNoticeStyleVersion = UiTheme.Version;
        viewerNoticeStyle = new GUIStyle(UiTheme.WindowTitle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(UiTheme.TitleFontSize * NoticeFontScale),
            wordWrap = true,
            richText = false,
        };
    }

    // A full-screen or modal panel is open: the corner HUDs (inhabitants, viewers' feed, notices) stay hidden.
    bool HudCoveredByPanel => showPause || showMainMenu || showCreator || showKingdomMenu
        || showBossMenu || showStorageMenu || showShowcaseMenu || showInventoryMenu
        || openShop != null || showContractsMenu
        || showClassMenu || ReturnSummaryOpen || MapOpen || CounterModeActive || OpenedPanel != Panel.None;

    void DrawViewerNotice()
    {
        AdvanceViewerNotice();
        if (!(currentNotice is ViewerNotice notice)) return;
        if (HudCoveredByPanel) return;

        EnsureViewerNoticeStyle();
        float s = UiTheme.Scale;
        var content = new GUIContent(notice.Text);
        float maxW = Mathf.Min(Mathf.Round(NoticeMaxWidth * s), Screen.width - NoticeSideMargin * 2f);
        int padH = UiTheme.Window.padding.horizontal;
        int padV = UiTheme.Window.padding.vertical;
        Vector2 singleSize = viewerNoticeStyle.CalcSize(content);
        float boxW = Mathf.Clamp(Mathf.Ceil(singleSize.x) + padH + Mathf.Round(16f * s), Mathf.Min(maxW, Mathf.Round(240f * s)), maxW);
        float textW = Mathf.Max(60f, boxW - padH);
        float textH = viewerNoticeStyle.CalcHeight(content, textW);
        float boxH = Mathf.Min(Mathf.Ceil(textH) + padV, Screen.height * 0.3f);
        float topY = (topHudBottomY > 0f ? topHudBottomY : TopHudMargin + Mathf.Round(72f * s)) + Mathf.Round(NoticeGapBelowHud * s);
        float y = Mathf.Clamp(topY, NoticeSideMargin, Mathf.Max(NoticeSideMargin, Screen.height - boxH - NoticeSideMargin));
        var boxRect = new Rect((Screen.width - boxW) * 0.5f, y, boxW, boxH);

        GUI.Box(boxRect, GUIContent.none, UiTheme.Window);
        Color prevColor = GUI.contentColor;
        GUI.contentColor = notice.IsDeath ? UiTheme.WarningColor : UiTheme.AccentColor;
        var inner = new Rect(boxRect.x + UiTheme.Window.padding.left, boxRect.y + UiTheme.Window.padding.top, textW, Mathf.Max(16f, boxRect.height - padV));
        GUI.Label(inner, content, viewerNoticeStyle);
        GUI.contentColor = prevColor;
        topHudBottomY = boxRect.yMax;
    }

    // F2: the simulated chat for manual testing. While open the cursor is free for the text field and the game ignores keys and mouse.
    bool chatOpen, focusChat;
    string chatInput = "";

    bool ChatPanelOpen(Keyboard keyboard)
    {
        bool toggle = keyboard.f2Key.wasPressedThisFrame && ChatSource is SimulatedChat && (chatOpen || (!OtherGuildMenuOpen && !showFaceGestures));
        if (toggle || (chatOpen && keyboard.escapeKey.wasPressedThisFrame))
        {
            chatOpen = !chatOpen;
            focusChat = chatOpen;
            Cursor.lockState = chatOpen || OtherGuildMenuOpen || showFaceGestures ? CursorLockMode.None : CursorLockMode.Locked;
            if (!chatOpen) return true; // the Esc that closed the chat does not also open the pause menu
        }
        return chatOpen;
    }

    void DrawChatPanel()
    {
        if (!chatOpen || !(ChatSource is SimulatedChat chat)) return;
        float s = UiTheme.Scale;
        float w = Mathf.Min(Mathf.Round(ChatPanelBaseWidth * s), Screen.width - ChatPanelMargin * 2f);
        float h = Mathf.Min(Mathf.Round(ChatPanelBaseHeight * s), Screen.height - ChatPanelMargin * 2f);
        float x = Mathf.Max(ChatPanelMargin, Screen.width - w - ChatPanelMargin);
        float y = Mathf.Clamp(Screen.height - h - Mathf.Round(ChatPanelBottomOffset * s), ChatPanelMargin, Mathf.Max(ChatPanelMargin, Screen.height - h - ChatPanelMargin));
        float sendW = Mathf.Round(ChatSendButtonWidth * s);
        float inputH = Mathf.Round(ChatInputHeight * s);
        var area = new Rect(x, y, w, h);

        GUILayout.BeginArea(area, UiTheme.Window);
        GUILayout.Label("CHAT SIMULADO (F2: cerrar)", UiTheme.WindowTitle);
        GUILayout.Label("Escribe «usuario: !comando», p. ej. «pepe: !unirse guerrero» (jefe/mod = moderador, sub = suscriptor).\nComandos: !unirse, !mision, !grupo, !pedido, !bolsa, !parcela, !fachada, !estilo, !globo, !quitar, !renombrar, !globos", UiTheme.WindowSmall);
        chatScroll = GUILayout.BeginScrollView(chatScroll, GUILayout.ExpandHeight(true));
        for (int i = Mathf.Max(0, chat.Lines.Count - 20); i < chat.Lines.Count; i++)
            GUILayout.Label(chat.Lines[i], UiTheme.WindowSmall);
        GUILayout.EndScrollView();
        var e = Event.current;
        bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "chat";
        GUILayout.BeginHorizontal();
        GUI.SetNextControlName("chat");
        chatInput = GUILayout.TextField(chatInput, 200, UiTheme.Window, GUILayout.Height(inputH));
        bool send = UiTheme.FitButton("Enviar", UiTheme.Button, sendW, inputH);
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        if (focusChat) { GUI.FocusControl("chat"); focusChat = false; }
        if ((enter || send) && chatInput.Trim() != "") chat.SendLine(chatInput);
        if (enter || send) chatInput = "";
        if (enter) e.Use();
    }

    void EnsureTwitchFeedStyle()
    {
        if (twitchFeedStyle != null && twitchFeedStyleVersion == UiTheme.Version) return;
        twitchFeedStyleVersion = UiTheme.Version;
        twitchFeedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = UiTheme.BodyFontSize, // read on stream: the small size was too small
            wordWrap = true,
            richText = false,
            padding = new RectOffset(6, 6, 2, 2),
            margin = new RectOffset(0, 0, 2, 0),
        };
        twitchFeedStyle.normal.background = SolidTex(ref twitchFeedBgTex, new Color(0.04f, 0.05f, 0.08f, TwitchFeedBgAlpha));
        var textColor = new Color(1f, 1f, 1f, TwitchFeedTextAlpha);
        twitchFeedStyle.normal.textColor = textColor;
        twitchFeedStyle.hover.textColor = textColor;
        twitchFeedStyle.active.textColor = textColor;
        twitchFeedStyle.focused.textColor = textColor;
        twitchFeedTitleStyle = new GUIStyle(twitchFeedStyle) { fontStyle = FontStyle.Bold };
        float s = UiTheme.Scale;
        guideTitleStyle = new GUIStyle(UiTheme.WindowTitle) { fontSize = Mathf.RoundToInt(GuideTitleFontSize * s), alignment = TextAnchor.MiddleCenter };
        guideTextStyle = new GUIStyle(UiTheme.WindowText) { fontSize = Mathf.RoundToInt(GuideBodyFontSize * s), wordWrap = true, richText = true };
    }

    void DrawTwitchReplyFeed()
    {
        // Only with a channel connected: offline the F2 test chat is the only one.
        if (HudCoveredByPanel || !(ChatSource is IChatLink link) || link.Status != TwitchStatus.Connected) return;
        var replies = link.RecentReplies;

        EnsureTwitchFeedStyle();
        float s = UiTheme.Scale;
        float width = Mathf.Min(TwitchFeedWidth * s, Screen.width * 0.42f);
        float height = Mathf.Min(Mathf.Round(TwitchFeedHeight * s), Screen.height * TwitchFeedMaxHeightShare);
        // Stacked over the «Sistema» box, never on it: the box grows with its lines (pasada 3, n.º 7).
        float bottomOffset = TwitchFeedMargin + (logToasts.Count > 0 && logToastsTop > 0f ? Screen.height - logToastsTop : 0f);
        height = Mathf.Min(height, Screen.height - bottomOffset - TwitchFeedMargin);
        float y = Screen.height - height - bottomOffset;

        // Newest first, as many as fit: a long answer never pushes the title off the panel.
        float room = height - twitchFeedTitleStyle.CalcHeight(new GUIContent(FeedTitle), width) - twitchFeedTitleStyle.margin.vertical;
        twitchVisibleReplies.Clear();
        for (int i = replies.Count - 1; i >= 0 && twitchVisibleReplies.Count < MaxVisibleReplies; i--)
        {
            float h = twitchFeedStyle.CalcHeight(new GUIContent(replies[i].text), width) + twitchFeedStyle.margin.vertical;
            if (h > room) break;
            room -= h;
            twitchVisibleReplies.Insert(0, replies[i].text);
        }
        if (replies.Count == 0) twitchVisibleReplies.Add(FeedEmpty);

        GUILayout.BeginArea(new Rect(TwitchFeedMargin, y, width, height));
        GUILayout.FlexibleSpace();
        GUILayout.Label(FeedTitle, twitchFeedTitleStyle);
        foreach (string line in twitchVisibleReplies)
            GUILayout.Label(line, twitchFeedStyle);
        GUILayout.EndArea();
    }

    // F4: a big card with the chat commands, for the streamer to leave on screen while viewers join.
    void DrawCommandGuide()
    {
        if (!showCommandGuide || showPause) return;
        EnsureTwitchFeedStyle();
        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(GuideBaseWidth * s), Screen.width - 40f);
        GUILayout.BeginArea(new Rect((Screen.width - width) * 0.5f, 20f, width, Screen.height - 40f));
        GUILayout.FlexibleSpace();
        GUILayout.BeginVertical(UiTheme.Window);
        GUILayout.Label(GuideTitle, guideTitleStyle);
        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.Label(GuideText, guideTextStyle);
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.Label("F4: cerrar", UiTheme.WindowSmall);
        GUILayout.EndVertical();
        GUILayout.FlexibleSpace();
        GUILayout.EndArea();
    }
}

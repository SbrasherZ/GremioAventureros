using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Order = AdventurerNpc.Order;
using State = AdventurerNpc.State;

// Adventurer mode: the player is an ordinary rank F adventurer instead of the Boss (a test switch on the start menu, and the
// alpha's way to play without a Boss). There is no chair, counter mode or management: the player takes a dungeon paper from the
// board, forms a group by inviting guild NPCs (E on one, R), walks to the square and then the queue, and the receptionist, who
// does all the Boss would, answers. The player's adventurer is a stand-in NPC (AdventurerNpc.PlayerAvatar) that the queue,
// the party and the counter rules treat like anyone else's; its stand-in has no body, it is wherever the player is.
public partial class GuildBootstrap
{
    public const int PlayerPartySize = OutingTuning.PartySize + 1;   // the player and the arena's companions
    const float PlayerWalkMaxSeconds = 240f;                          // to the square, and again to the counter: the guild forms one group at a time
    const float PlayerRecruitMaxSeconds = 240f;                       // a person walks and talks slower than the NPC recruiter (RecruitMaxSeconds)
    const float InviteHoldSeconds = 45f;                              // an NPC who said yes to the Boss waits this long for the rest
    const float InviteBubbleSeconds = 4f;
    const float PlayerFloorY = 1f;
    public const double PlayerInviteChance = 1.0;   // chance that an NPC leader recruiting for a dungeon asks the player (rolled once per forming group)
    public const float PlayerInviteAnswerSeconds = 20f; // the invitation box waits this long for an answer; none counts as a refusal

    public static bool NewGameAsAdventurer; // the start menu's switch; the next character created starts a game as an adventurer
    public static bool NewGameAsStreamer;   // the start menu's streamer button: the next Boss founds a guild without NPCs

    AdventurerNpc playerAvatar;
    Mission inviteMission; // the Boss's pick when inviting by E without opening the outing panel (O)
    bool partyLedByPlayer;          // the forming group's first member is the player's avatar (it never hands the lead to him)
    bool playerAskedByGroup;        // this forming group already asked the player (it never asks twice)
    int playerInviteRoll;           // 0 not rolled yet for this group, 1 it will ask, 2 it will not
    bool playerInviteOpen;          // the invitation box is on screen
    float playerInviteUntil;
    int playerInviteAnswer;         // a click on the box (1 accept, -1 reject), handled in Update
    int playerInviteCount;          // invitations shown so far (tests)

    public bool AdventurerMode => guild != null && guild.AdventurerMode;
    public Vector3 PlayerPosition => player ? player.transform.position : new Vector3(0f, PlayerFloorY, 0f);
    public AdventurerNpc PlayerAvatarNpc => playerAvatar;
    internal bool BossRole => !AdventurerMode;

    // Test hooks.
    public void StartAdventurerGameForTest(string name)
    {
        NewGame(kingdom: Guild.AdventurerTestKingdom, adventurer: true);
        BecomeAdventurer(new CharacterLook { Name = name, Values = new Dictionary<string, int>() });
        skipNextSimFrame = true;
    }
    public bool TakeContractForTest(Mission m) { string why = PlayerCannotTake(m); if (why == null) TakeContract(m); return why == null; }
    public Vector3 PartySquareForTest => partySquareCenter;
    public string PartyStageForTest => partyStage.ToString();
    public int FormingPartyCountForTest => party.Count;
    public int PlayerPartySizeForTest => PlayerPartySize;
    public List<Adventurer> FormingPartyForTest => party.ConvertAll(n => n.Data);
    public bool PlayerInviteOpenForTest => playerInviteOpen;
    public int PlayerInviteCountForTest => playerInviteCount;
    public bool PlayerInFormingPartyForTest => PlayerInParty;
    public void StartNpcDungeonGroupForTest(AdventurerNpc leader, Mission m) { ReserveMission(m); JoinParty(leader, m); }
    public void AnswerPlayerInviteForTest(bool accept) => AnswerPlayerInvite(accept);

    // ---- Starting and loading ----------------------------------------------------------------------------------------

    // Right after NewGame: the character from the creator becomes the guild's newest adventurer (it takes a place a guild NPC leaves).
    void BecomeAdventurer(CharacterLook look)
    {
        if (guild.Adventurers.Count >= guild.Capacity)
        {
            var leaving = Replaceable();
            if (leaving != null) Retire(leaving, string.IsNullOrEmpty(look.Alias) ? look.Name : look.Alias);
        }
        var me = new Adventurer(look.Name)
        {
            Surname = look.Surname,
            Alias = look.Alias,
            Gender = look.Female ? Gender.Female : Gender.Male,
            Class = AdventurerClass.Warrior,
            ViewerId = Guild.PlayerViewerId,
            Traits = guild.RollTraits(rng.Next()),
        };
        Guild.GiveStarterKit(me, rng);
        guild.Adventurers.Add(me);
        guild.GiveArrivalKit(me); // after Add: it goes to the player's backpack
        Spawn(me);
        Log($"{me.ShownName} llega al gremio como aventurero de rango F", actor: me);
    }

    // Called by Spawn for every adventurer, loaded or new: the player's own one becomes the stand-in.
    void AttachAvatarIfPlayer(AdventurerNpc npc)
    {
        npcsFrame = -1; // a new NPC: the per-frame roster (NpcsThisFrame) must see it
        if (npc.Data.ViewerId != Guild.PlayerViewerId) return;
        npc.MakeAvatar();
        npc.transform.position = PlayerPosition;
        playerAvatar = npc;
    }

    // ---- The receptionist without a Boss -----------------------------------------------------------------------------

    static string NoBossLine(NoBossVerdict v, Mission m, int required) => v.Reason switch
    {
        ReceptionReason.PartyTooSmall => $"Para «{m.Name}» hacen falta {System.Math.Max(m.MinParty, required)}. Ve a buscar compañeros.",
        ReceptionReason.BelowRank => $"{v.Below?.ShownName ?? "Alguien"} no tiene el rango para «{m.Name}». Ve con alguien más.",
        _ => "Eso se ve demasiado peligroso para ustedes. Ve con alguien más o elige otro contrato.",
    };

    // The request finished processing and nobody is at the counter: she approves it under her policy or turns it down and says why.
    void ReviewWithoutBoss(CounterRequest req, int windowIndex)
    {
        if (req == null || req.Party.Count == 0 || req.Mission == null) return;
        req.WindowIndex = -1;
        req.ProcessTimer = req.ProcessTotal = 0f;
        req.BubbleStep = 0;
        var fig = windowIndex >= 0 && windowIndex < receptionists.Length ? receptionists[windowIndex] : null;
        if (fig) fig.Gesture();
        bool withPlayer = req.Party.Exists(n => n && n.PlayerAvatar);
        int required = withPlayer && !ErrandBoardTuning.IsPlayableErrand(req.Mission) ? PlayerPartySize : 1;
        var verdict = guild.ReviewWithoutBoss(req.Party.ConvertAll(n => n.Data), req.Mission, req.Estimate, required);
        if (verdict.Approve)
        {
            Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): aprueba el grupo de {req.Party.Count} a {req.Mission.Name}");
            Approve(req, false);
            return;
        }
        string line = NoBossLine(verdict, req.Mission, required);
        ShowReceptionistBubble(windowIndex, line);
        Log($"Recepcionista: rechaza el grupo de {req.Party.Count} a {req.Mission.Name} — {line}");
        if (withPlayer) ShowFloatingNote(line);
        DisbandParty(req, line);
    }

    // ---- The board: the player takes a paper ------------------------------------------------------------------------

    Mission contractTaken; // set by the board's "Tomar" button, handled once the window is drawn

    string PlayerCannotTake(Mission m)
    {
        var me = playerAvatar;
        if (!me) return "No encuentro tu ficha de aventurero";
        if (m == null) return "Ese contrato ya no está";
        bool playableErrand = ErrandBoardTuning.IsPlayableErrand(m);
        if ((!m.IsDungeon || m.IsAscension) && !playableErrand)
            return NotInPerson(m) ? CaveJobNote : Loc.T("Solo puedes tomar mazmorras y encargos de bosque o pradera", "You can only take dungeons and forest or meadow errands");
        if (party.Count > 0)
        {
            if (party[0] == me) return "Ya estás armando un grupo";
            return party.Contains(me) ? $"Ya estás en el grupo de {party[0].Data.ShownName}" : "Se está armando otro grupo: espera a que cierre";
        }
        if (counterRequests.Exists(r => r.Party.Contains(me)))
        {
            var other = counterRequests.Find(r => r.Party.Contains(me)).Party[0];
            return other == me ? "Tu pedido ya está en el mostrador" : $"Ya estás en el grupo de {other.Data.ShownName}";
        }
        if (PreparedOuting != null || Outing.Current != null) return "Ya tienes una salida preparada: sal por el portón o cancélala con O";
        if (me.Data.ClassPending) return "Primero verifica tu clase en el Cristal de vocación";
        if (!guild.CanAccept(me.Data, m)) return "Tu rango no alcanza para ese contrato";
        if (guild.ReceptionAlwaysRefuses(me.Data, m)) return $"La recepción solo aprueba contratos de rango {m.Rank} a quien ya es de rango {m.Rank}";
        if (!guild.Available(m) || !IsMissionTimeOpen(m)) return "Ese contrato no está disponible ahora";
        return null;
    }

    void TakeContract(Mission m)
    {
        string why = PlayerCannotTake(m);
        if (why != null) { ShowFloatingNote(why); return; }
        var me = playerAvatar;
        bool playableErrand = ErrandBoardTuning.IsPlayableErrand(m);
        ReserveMission(m);
        JoinParty(me, m, PlayerPartySize);
        partyRequiresFull = true;
        ShowFloatingNote(playableErrand
            ? $"Tomaste «{m.Name}». Puedes salir solo o invitar hasta {PlayerPartySize - 1} aventureros con R; después ve a la plaza"
            : $"Tomaste «{m.Name}». Invita a {PlayerPartySize - 1} aventureros con R (mirándolos), después ve a la plaza");
    }

    // The stage the player is in, as a hint for the HUD; null when there is nothing to do.
    string PlayerHint()
    {
        var me = playerAvatar;
        if (!me) return null;
        if (PreparedOuting != null && PreparedOuting.Party != null) return $"Misión lista: {PreparedOuting.Mission.Name} · sal por el portón";
        if (party.Count > 0 && party[0] == me)
        {
            float to = (partySquareCenter - PlayerPosition).magnitude;
            bool isErrand = ErrandBoardTuning.IsPlayableErrand(partyMission);
            return partyStage switch
            {
                PartyFormStage.Recruiting => isErrand
                    ? $"Tu grupo ({party.Count}/{partyTarget}) para «{partyMission.Name}»: invita con R o ve a la plaza ({to:0} m)"
                    : $"Tu grupo ({party.Count}/{partyTarget}) para «{partyMission.Name}»: invita con R a quien mires",
                PartyFormStage.WalkingToSquare => $"Reúne al grupo en la plaza ({to:0} m)",
                PartyFormStage.WalkingToCounter or PartyFormStage.AtCounter => "Haz la fila del mostrador",
                _ => null,
            };
        }
        if (party.Count > 0 && party.Contains(me))
        {
            // a member of an NPC's group: the leader asks for the permission, the player goes on with his day
            string leaderName = party[0].Data.ShownName;
            return partyStage switch
            {
                PartyFormStage.Recruiting => $"Vas con el grupo de {leaderName} para «{partyMission.Name}» ({party.Count}/{partyTarget})",
                PartyFormStage.WalkingToSquare => $"{leaderName} va a la plaza a pedir permiso",
                PartyFormStage.WalkingToCounter or PartyFormStage.AtCounter => $"{leaderName} está pidiendo permiso",
                _ => null,
            };
        }
        var req = counterRequests.Find(r => r.Party.Contains(me));
        if (req != null && req.Party[0] != me) return $"{req.Party[0].Data.ShownName} está pidiendo permiso";
        if (req != null)
            return req.State == CounterRequestState.Processing ? "La recepcionista está viendo tu pedido…"
                : me.AtCounterSpot ? $"En la fila del mostrador · te vas en {PatienceLeft(req):0} s"
                : $"Vuelve a tu puesto de la fila ({Vector3.Distance(PlayerPosition, me.CounterDestination):0} m)";
        return null;
    }

    // ---- Talking to an NPC: invite to the group ----------------------------------------------------------------------

    static string InviteRefusalLine(InviteAnswer a) => a.Refusal switch
    {
        InviteRefusal.Busy => RecruitBusyLine(a.BusyReason),
        InviteRefusal.Rank => "Todavía no tengo el rango para eso.",
        InviteRefusal.Friction => RecruitFrictionLine,
        InviteRefusal.Disliked => "Contigo no voy, Jefe.",
        InviteRefusal.Hungry => "Tengo hambre: primero como algo.",
        InviteRefusal.Redundant => "Ya hay otros de lo mío en el grupo, lleva a alguien distinto.",
        InviteRefusal.Full => "El grupo ya está completo, ¿no?",
        _ => RecruitAcceptLine,
    };

    static string InviteAcceptLine(bool completes) => completes ? "¡Justo lo que le faltaba al grupo! Voy." : RecruitAcceptLine;

    void TryInviteLookedAt()
    {
        if (building) return;
        var npc = inspectedNpc != null ? inspectedNpc : LookedAtNpc();
        if (npc) InviteToGroup(npc);
    }

    // E-to-talk, "Invitar al grupo": the Boss builds the arena party (the same two the O panel picks); the player's adventurer
    // builds the group of the paper it took. Who says yes is GroupInviteRules; once in, the group's own rules take over.
    public void InviteToGroup(AdventurerNpc npc)
    {
        if (!npc || npc.Data == null || npc.PlayerAvatar || guild == null) return;
        if (npc.IsViewer) { ShowFloatingNote($"{npc.Data.ShownName} es el aventurero de un espectador"); return; }
        if (AdventurerMode) InvitePlayerGroup(npc);
        else InviteBossGroup(npc);
    }

    void InvitePlayerGroup(AdventurerNpc npc)
    {
        var me = playerAvatar;
        if (me && party.Count > 0 && party[0] != me && party.Contains(me))
        {
            ShowFloatingNote($"Ya estás en el grupo de {party[0].Data.ShownName}");
            return;
        }
        if (!me || party.Count == 0 || party[0] != me)
        {
            ShowFloatingNote(PreparedOuting != null ? "Tu grupo ya está aprobado: sal por el portón" : "Primero toma un contrato del tablón para armar tu grupo");
            return;
        }
        if (partyStage != PartyFormStage.Recruiting) { ShowFloatingNote("Tu grupo ya salió a la plaza"); return; }
        if (party.Contains(npc)) return;
        var ctx = new InviteContext
        {
            Candidate = npc.Data, Inviter = me.Data, Party = party.ConvertAll(n => n.Data), PartyTarget = partyTarget,
            BusyReason = RecruitBusyReason(npc, rankIsBusy: false),
            CanAccept = guild.CanAccept(npc.Data, partyMission) && !guild.ReceptionAlwaysRefuses(npc.Data, partyMission),
            WorstAffinity = WorstPartyAffinity(npc.Data),
        };
        var answer = GroupInviteRules.Decide(ctx, rng);
        ShowBubble(npc, answer.Accept ? InviteAcceptLine(GroupInviteRules.Completes(ctx)) : InviteRefusalLine(answer), InviteBubbleSeconds);
        Log(answer.Accept ? $"{npc.Data.ShownName} acepta unirse a tu grupo" : $"{npc.Data.ShownName} rechaza tu invitación ({answer.Refusal})", actor: npc.Data);
        if (!answer.Accept) return;
        counterQueue.Remove(npc);
        npc.Pending = Order.None;
        npc.PendingRequestMessage = null;
        JoinParty(npc, partyMission);
    }

    void InviteBossGroup(AdventurerNpc npc)
    {
        if (PreparedOuting != null)
        {
            JoinPreparedErrand(npc);
            return;
        }
        var available = AvailableOutingMissions();
        Mission mission = outingMission != null && available.Contains(outingMission) ? outingMission
            : inviteMission != null && available.Contains(inviteMission) ? inviteMission
            : available.FirstOrDefault();
        if (mission == null)
        {
            outingMission = inviteMission = null;
            outingPicked.Clear();
            ShowFloatingNote("No hay mazmorras disponibles en el tablón para armar un grupo");
            return;
        }
        if (mission != outingMission)
            outingMission = mission;
        outingPicked.RemoveAll(n => !n || n.Current is not (State.Idle or State.Chatting) || !OutingRules.CanJoin(n.Data, mission, guild) || InAnyParty(n));
        if (outingPicked.Contains(npc)) return;
        if (outingPicked.Count >= OutingTuning.PartySize) { ShowFloatingNote("Tu grupo ya está completo: sal por el portón"); return; }
        var block = OutingRules.BlockReason(npc.Data, mission, guild);
        if (block == OutingBlock.Viewer || block == OutingBlock.UnskilledClass)
        {
            ShowFloatingNote($"{SeenName(npc.Data)} no puede acompañarte ({OutingBlockText(block)})");
            return;
        }
        var ctx = new InviteContext
        {
            Candidate = npc.Data, Inviter = null, Party = outingPicked.ConvertAll(n => n.Data), PartyTarget = OutingTuning.PartySize,
            BusyReason = BusyReasonFor(npc, mission, full: false, rankIsBusy: false),
            CanAccept = block == OutingBlock.None,
            WorstAffinity = outingPicked.Count == 0 ? Guild.MaxAffinity : outingPicked.Min(n => guild.Affinity(npc.Data, n.Data)),
            BossRelation = npc.Data.BossRelation,
        };
        var answer = GroupInviteRules.Decide(ctx, rng);
        ShowBubble(npc, answer.Accept ? InviteAcceptLine(GroupInviteRules.Completes(ctx)) : InviteRefusalLine(answer), InviteBubbleSeconds);
        Log(answer.Accept ? $"{npc.Data.ShownName} acepta acompañar al Jefe a «{mission.Name}»" : $"{npc.Data.ShownName} rechaza la invitación del Jefe ({answer.Refusal})", actor: npc.Data);
        if (!answer.Accept) return;
        inviteMission = outingMission = mission;
        counterQueue.Remove(npc);
        npc.Pending = Order.None;
        npc.PendingRequestMessage = null;
        npc.HoldForInvite(InviteHoldSeconds);
        outingPicked.Add(npc);
        if (HasValidOutingPartyCount(mission, outingPicked.Count)) ConfirmOuting();
        else ShowFloatingNote($"{SeenName(npc.Data)} se suma ({outingPicked.Count}/{OutingTuning.PartySize}) para «{mission.Name}»");
    }

    // A prepared outing (dungeon or errand) still has room: whoever says yes follows the Boss to the gate.
    void JoinPreparedErrand(AdventurerNpc npc)
    {
        var mission = PreparedOuting.Mission;
        var members = PreparedOuting.Party ?? System.Array.Empty<Adventurer>();
        if (members.Length >= OutingTuning.PartySize)
        {
            ShowFloatingNote("Ya tienes una salida preparada: sal por el portón o cancélala con O");
            return;
        }
        if (IsPreparedForOuting(npc.Data)) return;
        var block = OutingRules.BlockReason(npc.Data, mission, guild);
        if (block == OutingBlock.Viewer || block == OutingBlock.UnskilledClass)
        {
            ShowFloatingNote($"{SeenName(npc.Data)} no puede acompañarte ({OutingBlockText(block)})");
            return;
        }
        var ctx = new InviteContext
        {
            Candidate = npc.Data, Inviter = null, Party = members.ToList(), PartyTarget = OutingTuning.PartySize,
            BusyReason = BusyReasonFor(npc, mission, full: false, rankIsBusy: false),
            CanAccept = block == OutingBlock.None,
            WorstAffinity = members.Length == 0 ? Guild.MaxAffinity : members.Min(a => guild.Affinity(npc.Data, a)),
            BossRelation = npc.Data.BossRelation,
        };
        var answer = GroupInviteRules.Decide(ctx, rng);
        ShowBubble(npc, answer.Accept ? InviteAcceptLine(GroupInviteRules.Completes(ctx)) : InviteRefusalLine(answer), InviteBubbleSeconds);
        Log(answer.Accept ? $"{npc.Data.ShownName} acepta acompañar al Jefe a «{mission.Name}»" : $"{npc.Data.ShownName} rechaza la invitación del Jefe ({answer.Refusal})", actor: npc.Data);
        if (!answer.Accept) return;
        counterQueue.Remove(npc);
        npc.Pending = Order.None;
        npc.PendingRequestMessage = null;
        PreparedOuting = BuildGuildOuting(mission, members.Append(npc.Data).ToArray());
        npc.StartEscort(members.Length);
        ShowFloatingNote($"{SeenName(npc.Data)} se suma ({members.Length + 1}/{OutingTuning.PartySize}) para «{mission.Name}»");
    }

    // ---- An NPC leader invites the player -----------------------------------------------------------------------------

    bool PlayerInParty => playerAvatar && party.Contains(playerAvatar);

    static float FlatMetresBetween(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    void ResetPlayerInviteState()
    {
        playerInviteOpen = false;
        playerAskedByGroup = false;
        playerInviteRoll = 0;
        playerInviteAnswer = 0;
        partyLedByPlayer = false;
    }

    // Whether the forming group may ask the player to join it right now. alreadyAsked: the check made again on his answer, when the
    // group's own "asked" mark (set the moment the box opened) must not count against him. An unreachable player is not marked as asked.
    bool PlayerInviteEligible(bool alreadyAsked = false)
    {
        var me = playerAvatar;
        if (!AdventurerMode || !me || me.Data == null || me.Data.ClassPending) return false;
        if (party.Count == 0 || partyMission == null || partyStage != PartyFormStage.Recruiting) return false;
        if (party[0] == me || party.Contains(me)) return false;
        if (!partyMission.IsDungeon || partyMission.IsAscension || ErrandBoardTuning.IsPlayableErrand(partyMission)) return false;
        if (party.Count > PlayerPartySize - 1) return false;
        if (!guild.CanAccept(me.Data, partyMission) || guild.ReceptionAlwaysRefuses(me.Data, partyMission)
            || party.Exists(n => guild.ReceptionAlwaysRefuses(n.Data, partyMission))) return false;
        if (PreparedOuting != null || Outing.Current != null) return false;
        if (counterRequests.Exists(r => r.Party.Contains(me))) return false;
        if (playerAskedByGroup && !alreadyAsked) return false;
        return ReachableForRecruit(PlayerPosition);
    }

    // The chance is rolled once per forming group, the first time the group could ask.
    bool PlayerInviteWanted()
    {
        if (playerInviteRoll == 0) playerInviteRoll = rng.NextDouble() < PlayerInviteChance ? 1 : 2;
        return playerInviteRoll == 1;
    }

    void OpenPlayerInvite()
    {
        var leader = party[0];
        playerAskedByGroup = true;
        playerInviteOpen = true;
        playerInviteAnswer = 0;
        playerInviteUntil = Time.time + PlayerInviteAnswerSeconds;
        playerInviteCount++;
        chasingRecruit = null;
        leader.ApproachForRecruit(null);
        ShowBubble(leader, $"Me falta gente para «{partyMission.Name}». ¿Vienes?", InviteBubbleSeconds);
        Log($"{leader.Data.ShownName} invita a {playerAvatar.Data.ShownName} a «{partyMission.Name}»", actor: leader.Data);
    }

    void UpdatePlayerInvite()
    {
        if (!PlayerInviteEligible(alreadyAsked: true)) { playerInviteOpen = false; return; } // the group or the player changed: nothing to answer
        if (playerInviteAnswer != 0) AnswerPlayerInvite(playerInviteAnswer > 0); // clicked over an open menu, where the keys do not reach
        else if (OtherGuildMenuOpen) playerInviteUntil += Time.deltaTime; // busy, not saying no
        else if (Time.time >= playerInviteUntil) AnswerPlayerInvite(false);
    }

    void AnswerPlayerInvite(bool accept)
    {
        if (!playerInviteOpen) return;
        playerInviteOpen = false;
        playerInviteAnswer = 0;
        var leader = party.Count > 0 ? party[0] : null;
        var me = playerAvatar;
        if (!accept)
        {
            if (leader) ShowBubble(leader, "Otra vez será.", InviteBubbleSeconds);
            Log($"{me?.Data?.ShownName ?? "El jugador"} no se suma al grupo de {leader?.Data?.ShownName}", actor: me?.Data);
            return;
        }
        if (!leader || !PlayerInviteEligible(alreadyAsked: true))
        {
            ShowFloatingNote("Ese grupo ya no puede llevarte");
            return;
        }
        counterQueue.Remove(me);
        me.Pending = Order.None;
        me.PendingRequestMessage = null;
        partyTarget = PlayerPartySize;
        partyRequiresFull = true;
        partySince = Time.time;
        JoinParty(me, partyMission);
        Log($"{me.Data.ShownName} se suma al grupo de {leader.Data.ShownName} para «{partyMission.Name}»", actor: me.Data);
        ShowFloatingNote($"Te sumaste al grupo de {leader.Data.ShownName}. Sigue con lo tuyo: {leader.Data.ShownName} pide el permiso");
    }

    // F and X answer the box; it is only reached when no menu or panel took the frame, and never in build mode.
    // True when it answered: the same F would also shake the hand of whoever's card is open.
    bool PlayerInviteKeys(Keyboard keyboard)
    {
        int answer = playerInviteAnswer;
        playerInviteAnswer = 0;
        if (!AdventurerMode || !playerInviteOpen) return false;
        if (!building)
        {
            if (keyboard.fKey.wasPressedThisFrame) answer = 1;
            else if (keyboard.xKey.wasPressedThisFrame) answer = -1;
        }
        if (answer == 0) return false;
        AnswerPlayerInvite(answer > 0);
        return true;
    }

    void DrawPlayerInviteBox()
    {
        if (!playerInviteOpen || party.Count == 0 || partyMission == null || !party[0]) return;
        float s = UiTheme.Scale;
        string text = Loc.IsEnglish
            ? $"{party[0].Data.ShownName} invites you to \"{partyMission.Name}\" (rank {partyMission.Rank}) · F: Accept · X: Decline · {Mathf.CeilToInt(Mathf.Max(0f, playerInviteUntil - Time.time))}s"
            : $"{party[0].Data.ShownName} te invita a «{partyMission.Name}» (rango {partyMission.Rank}) · F: Aceptar · X: Rechazar · {Mathf.CeilToInt(Mathf.Max(0f, playerInviteUntil - Time.time))} s";
        float width = Mathf.Min(Screen.width - 20f, Mathf.Round(640f * s));
        var rect = new Rect((Screen.width - width) / 2f, Mathf.Max(topHudBottomY, 0f) + 8f, width, Mathf.Round(120f * s));
        GUILayout.BeginArea(rect);
        GUILayout.BeginVertical(UiTheme.Window);
        GUILayout.Label(text, UiTheme.WindowText);
        GUILayout.BeginHorizontal();
        float buttonHeight = Mathf.Round(32f * s);
        if (GUILayout.Button(Loc.T("Aceptar", "Accept"), UiTheme.Button, GUILayout.Height(buttonHeight))) playerInviteAnswer = 1;
        if (GUILayout.Button(Loc.T("Rechazar", "Decline"), UiTheme.Button, GUILayout.Height(buttonHeight))) playerInviteAnswer = -1;
        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
        GUILayout.EndArea();
        topHudBottomY = rect.yMax;
    }

    // ---- The approved request: the player goes out with the group ---------------------------------------------------

    // The receptionist approved a group with the player in it: the others become the arena escorts, as when the Boss prepares an
    // outing, and the player walks them to the gate.
    void PreparePlayerOuting(CounterRequest req)
    {
        var mission = req.Mission;
        var companions = req.Party.FindAll(n => n && !n.PlayerAvatar && n.Data != null);
        counterRequests.Remove(req);
        RefreshCounterPatienceCaps();
        SyncActivePartySquareCenter();
        SyncCounterQueuePositions();
        bool playableErrand = ErrandBoardTuning.IsPlayableErrand(mission);
        if (playableErrand ? companions.Count > OutingTuning.PartySize : companions.Count != OutingTuning.PartySize)
        {
            DisbandParty(req, "no eran los compañeros que pedía la salida");
            return;
        }
        if (playerAvatar) playerAvatar.Rest();
        var companionData = companions.ConvertAll(c => c.Data).ToArray();
        PreparedOuting = BuildGuildOuting(mission, companionData);
        for (int i = 0; i < companions.Count; i++) companions[i].StartEscort(i);
        string groupSuffix = companions.Count == 0
            ? ""
            : $" con {FormatPartyNames(companionData)}";
        ShowFloatingNote($"Aprobado: «{mission.Name}» · sal por el portón{groupSuffix}");
    }
}

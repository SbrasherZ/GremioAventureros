using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// Party recruitment: the recruiter starts right away from wherever it is, walking to candidates one by one (highest
// affinity first) across the hall or town; accepting members go on with their own day (never to bed, another job or another
// group: InAnyParty), and once the party reaches its target (or gives up / times out) the recruiter alone goes to the square
// and then to the counter. Once approved, everyone gathers on the square and leaves together (UpdateGatheringParties).
public partial class GuildBootstrap
{
    const float RecruitAskInterval = 2.5f;
    const float RecruitReplyDelay = 1.0f;
    const float RecruitTalkLineSeconds = 2.5f; // each bubble of a recruitment talk
    const float RecruitAskDistance = 2.5f;
    const float RecruitChaseSeconds = 12f;
    const float RecruitRunMetresPerSecond = 7f; // the chase gets extra time for distance, at the NPC running speed
    const float RecruitMaxSeconds = 90f;    // recruiting never takes longer: the party goes with whoever joined (or disbands below the minimum)
    const float RecruitGiveUpSeconds = 60f; // with nobody left to ask for this long, the party goes as it is (or disbands)
    // A walk to the square or the counter that never ends (someone stuck on the way) held every party queued behind it
    // ("espera turno para reclutar") for good: past this the group goes on as if it had arrived.
    const float PartyWalkMaxSeconds = 45f;
    // An approved group gathers on the square before it leaves: a member busy with a talk, a gathering or a meal at the
    // campfire finishes it for up to PartyFinishActivitySeconds; past PartyGatherMaxSeconds the group leaves with whoever is there.
    const float PartyFinishActivitySeconds = 10f;
    public const float PartyGatherMaxSeconds = 60f;
    const double GroupInviteChance = 0.4;       // chance to invite a free friend on an optional-party non-dungeon mission
    const double RankDJobSoloFailRisk = 0.25;   // solo failure risk at or above which a rank D job looks for company
    const int OptionalPartyTarget = 2;          // target party size when bringing company by choice on a non-dungeon mission
    const string RecruitAskFormat = "¿Te sumas a «{0}», {1}?";
    const string RecruitFrictionLine = "Paso, con ese no salgo.";
    const string RecruitAcceptLine = "¡Vamos!";
    const string RecruitGoAnywayLine = "Vamos igual, nos arreglamos";
    const string RecruitNotTodayLine = "Hoy no voy, mañana será otro día";
    const string RecruitMergeAskFormat = "¿Juntamos los grupos para «{0}»?";
    const string RecruitMergeAcceptLine = "¡Trato hecho! Devolvemos la otra misión y vamos juntos.";
    const int MaxMergedPartySize = 4;

    static string RecruitBusyLine(string reason) => reason switch
    {
        "dormir" => "Me voy a dormir, mañana será.",
        "clase" => "Primero tengo que verificar mi clase.",
        "herido" => "Todavía no me recupero de las heridas.",
        "salida" => "Ya tengo una salida con el Jefe.",
        "grupo" => "Ya estoy con otro grupo.",
        "vuelve" => "Recién vuelvo, dame un rato.",
        "lleno" => "Ya están completos, ¿no?",
        _ => "Ahora no puedo, estoy con otra cosa.",
    };

    enum PartyFormStage { None, Recruiting, WalkingToSquare, WalkingToCounter, AtCounter }

    PartyFormStage partyStage;
    int partyTarget;
    int partyQueueWindow = -1;
    int partySizeBeforeOneMore;
    bool partyRequiresFull;
    float partyStageSince; // when the walk to the square or the counter began
    Vector3 partySquareCenter;
    float partySquareBaseAngle;
    float nextRecruitAskTime, recruitReplyAt, recruitChaseDeadline;
    AdventurerNpc pendingRecruit, chasingRecruit;
    readonly HashSet<AdventurerNpc> recruitAsked = new HashSet<AdventurerNpc>();

    sealed class GatheringParty
    {
        public readonly List<AdventurerNpc> Members = new List<AdventurerNpc>(); // [0] is the leader
        public readonly HashSet<AdventurerNpc> Called = new HashSet<AdventurerNpc>(); // already sent to the square
        public Mission Mission;
        public float Duration, Since, SquareBaseAngle;
        public float ChangeSeconds; // the longest any of them takes to put the armour on, a trip home included
        public bool ByBoss;
        public Vector3 SquareCenter;
    }

    readonly List<GatheringParty> gatheringParties = new List<GatheringParty>();
    public IEnumerable<(Mission mission, IReadOnlyList<AdventurerNpc> members)> GatheringGroups => gatheringParties.Select(g => (g.Mission, (IReadOnlyList<AdventurerNpc>)g.Members));

    public bool TryGetPartySlot(AdventurerNpc npc, out int index, out int count)
    {
        var primary = BossMissionRequest;
        if (primary != null)
        {
            index = primary.Party.IndexOf(npc);
            if (index >= 0)
            {
                count = primary.Party.Count;
                return true;
            }
        }
        for (int r = 0; r < counterRequests.Count; r++)
        {
            var req = counterRequests[r];
            if (!IsMissionRequest(req) || req == primary) continue;
            index = req.Party.IndexOf(npc);
            if (index >= 0)
            {
                count = req.Party.Count;
                return true;
            }
        }
        for (int g = 0; g < gatheringParties.Count; g++)
        {
            index = gatheringParties[g].Members.IndexOf(npc);
            if (index >= 0)
            {
                count = gatheringParties[g].Members.Count;
                return true;
            }
        }
        index = party.IndexOf(npc);
        count = party.Count;
        return index >= 0;
    }

    // In a forming group, one at the counter or one gathering to leave: it does not sleep, take other work or join another group.
    public bool InAnyParty(AdventurerNpc npc) => TryGetPartySlot(npc, out _, out _);

    void SyncActivePartySquareCenter()
    {
        if (party.Count > 0 && partyStage != PartyFormStage.None && partySquareCenter != Vector3.zero)
        {
            AdventurerNpc.SetActivePartySquareCenter(partySquareCenter);
            return;
        }
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var req = counterRequests[i];
            if (req.Kind == CounterRequestKind.Party && req.Party.Count > 1 && req.SquareCenter != Vector3.zero)
            {
                AdventurerNpc.SetActivePartySquareCenter(req.SquareCenter);
                return;
            }
        }
        AdventurerNpc.SetActivePartySquareCenter(null);
    }

    void ResetPartyState(bool returnMission = true)
    {
        var mission = partyMission;
        party.Clear();
        partyMission = null;
        partyStage = PartyFormStage.None;
        partyTarget = 0;
        partyQueueWindow = -1;
        partySizeBeforeOneMore = 0;
        partyRequiresFull = false;
        partySquareCenter = Vector3.zero;
        partySquareBaseAngle = 0f;
        nextRecruitAskTime = recruitReplyAt = recruitChaseDeadline = 0f;
        pendingRecruit = chasingRecruit = null;
        recruitAsked.Clear();
        ResetPlayerInviteState();
        SyncActivePartySquareCenter();
        if (returnMission) ReturnMissionToBoard(mission);
    }

    bool HasFrictionWithParty(Adventurer candidate)
    {
        if (candidate == null) return false;
        for (int i = 0; i < party.Count; i++)
        {
            var m = party[i];
            if (m != null && m.Data != null && guild.Affinity(candidate, m.Data) <= Guild.FrictionAffinity)
                return true;
        }
        return false;
    }

    bool CanJoinFormingParty(AdventurerNpc npc, Mission m, AdventurerNpc.Order order)
    {
        if (party.Count == 0) return true;
        if (party[0] && party[0].PlayerAvatar) return false; // only InvitePlayerGroup adds members to the player's party
        if (m != partyMission || party.Count >= partyTarget) return false;
        if (partyStage is not (PartyFormStage.WalkingToSquare or PartyFormStage.Recruiting or PartyFormStage.AtCounter))
            return false;
        if (party.Contains(npc) || HasFrictionWithParty(npc.Data)) return false;
        // While the leader walks to the player or waits for its answer, the player's place in the group is kept.
        bool askingPlayer = playerInviteOpen || (chasingRecruit && chasingRecruit.PlayerAvatar);
        if (askingPlayer && party.Count >= PlayerPartySize - 1) return false;
        if (order != AdventurerNpc.Order.Party && recruitAsked.Contains(npc)) return false;
        return true;
    }

    bool CanJoinFormingAscension(AdventurerNpc npc, Adventurer a)
    {
        if (party.Count == 0 || partyMission == null) return false;
        if (party[0] && party[0].PlayerAvatar) return false;
        if (!partyMission.IsAscension || partyMission.Rank != a.Rank) return false;
        if (partyStage is not (PartyFormStage.WalkingToSquare or PartyFormStage.Recruiting)) return false;
        if (party.Count >= partyTarget || party.Contains(npc) || HasFrictionWithParty(a)) return false;
        return true;
    }

    // An NPC that picked a solo job (or personal trip) goes straight into the counter queue to wait for approval.
    void StartSoloRequest(AdventurerNpc npc, Mission mission)
    {
        EnqueueCounterRequest(CounterRequestKind.SoloJob, mission, new[] { npc });
        SyncCounterQueuePositions();
        Log($"Grupo de 1 pide permiso para {mission.Name}");
    }

    // Invited by the Boss and waiting for the rest of that group.
    internal bool SaidYesToTheBoss(AdventurerNpc npc) => npc.Held && outingPicked.Contains(npc);

    bool IsFreeForMission(AdventurerNpc candidate, Mission mission)
    {
        if (!candidate || candidate.Data == null || !candidate.Visible || candidate.IsViewer) return false;
        if (!guild.Adventurers.Contains(candidate.Data)) return false;
        if (!mission.IsAscension && candidate.Data.CanAscend) return false;
        if (!ReachableForRecruit(candidate.transform.position) && candidate.StrollPlotId < 0) return false;
        if (InAnyParty(candidate)) return false;
        if (GoesToBed(candidate) || candidate.Current is AdventurerNpc.State.ToHome or AdventurerNpc.State.Home) return false;
        if (IsPreparedForOuting(candidate.Data) || SaidYesToTheBoss(candidate) || candidate.Current == AdventurerNpc.State.Escorting) return false;
        if ((candidate.Current == AdventurerNpc.State.Waiting && !counterQueue.Contains(candidate))
            || candidate.Current == AdventurerNpc.State.AskingPlot) return false;
        if (candidate.Current is AdventurerNpc.State.Returning or AdventurerNpc.State.ToDoor) return false;
        bool freeState = candidate.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting
                or AdventurerNpc.State.Gathering or AdventurerNpc.State.Strolling
            || (candidate.Current is AdventurerNpc.State.ToCounter or AdventurerNpc.State.ToBoard && !candidate.IsViewer)
            || counterQueue.Contains(candidate);
        return freeState && guild.CanAccept(candidate.Data, mission);
    }

    bool HasFreeFriendFor(AdventurerNpc recruiter, Mission mission)
    {
        var a = recruiter.Data;
        foreach (var other in NpcsThisFrame())
        {
            if (other == recruiter) continue;
            if (!IsFreeForMission(other, mission)) continue;
            if (guild.IsRookieOf(a, other.Data) || guild.Affinity(a, other.Data) >= Guild.FriendAffinity) return true;
        }
        return false;
    }

    bool WantsCompany(AdventurerNpc npc, Mission mission)
    {
        if (party.Count > 0) return false;
        bool riskyRankDJob = !mission.IsDungeon && mission.Gathers == null && !mission.Personal
            && mission.Rank == Rank.D
            && 1.0 - Guild.Risk(new[] { npc.Data }, mission).success >= RankDJobSoloFailRisk;
        if (riskyRankDJob) return true;
        return HasFreeFriendFor(npc, mission) && rng.NextDouble() < GroupInviteChance;
    }

    // An NPC that picked a dungeon, ascension or group mission joins the forming party (or starts recruiting right away).
    void JoinParty(AdventurerNpc npc, Mission mission, int? target = null)
    {
        if (party.Count == 0)
        {
            partyMission = mission;
            partySince = Time.time;
            partyRequiresFull = mission.Rank > npc.Data.Rank || mission.IsAscension;
            partyTarget = target ?? Mission.MaxParty;
            partyStage = PartyFormStage.Recruiting;
            partySquareCenter = AdventurerNpc.PickPartySquareSpot();
            partySquareBaseAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            AdventurerNpc.SetActivePartySquareCenter(partySquareCenter);
            nextRecruitAskTime = recruitReplyAt = recruitChaseDeadline = 0f;
            pendingRecruit = chasingRecruit = null;
            recruitAsked.Clear();
            ResetPlayerInviteState();
            partyLedByPlayer = npc.PlayerAvatar;
            party.Add(npc);
            npc.ApproachForRecruit(null);
            Log($"{npc.Data.ShownName} arma un grupo para {mission.Name}", actor: npc.Data);
            TellViewer(npc.Data, $"se une al grupo para «{mission.Name}» ({party.Count}/{partyTarget}); al cerrarse, el Jefe decide");
            return;
        }

        party.Add(npc);
        TellViewer(npc.Data, $"se une al grupo para «{mission.Name}» ({party.Count}/{partyTarget}); al cerrarse, el Jefe decide");
        // Only the leader stands on the square and in the line: a member goes on with its day (a walk to the board or the
        // counter line it was in ends here) until the approved group gathers to leave.
        if (npc.Current is not (AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting or AdventurerNpc.State.Gathering or AdventurerNpc.State.Strolling))
            npc.Rest();
        if (partyStage == PartyFormStage.AtCounter && party.Count >= partyTarget)
            CloseParty();
    }

    void UpdatePartyForming()
    {
        party.RemoveAll(n => !n || n.Data == null || !guild.Adventurers.Contains(n.Data));
        if (party.Count == 0)
        {
            ResetPartyState();
            return;
        }
        if (!partyLedByPlayer && party[0].PlayerAvatar) // the NPC leader is gone: the player never becomes leader by accident
        {
            DisbandFormingParty("el líder dejó el grupo");
            return;
        }

        if (partyStage == PartyFormStage.AtCounter)
        {
            if (party.Count >= partyTarget || Time.time - partySince > FormingTime)
                CloseParty();
            return;
        }

        bool walkTimedOut = Time.time - partyStageSince > PartyWalkMaxSeconds;
        if (partyLedByPlayer && partyStage is PartyFormStage.WalkingToSquare or PartyFormStage.WalkingToCounter
            && Time.time - partyStageSince > PlayerWalkMaxSeconds)
        {
            DisbandFormingParty(partyStage == PartyFormStage.WalkingToSquare ? "no llegaste a la plaza" : "no llegaste al mostrador");
            return;
        }
        if (partyStage == PartyFormStage.WalkingToCounter)
        {
            if (walkTimedOut && !party[0].AtCounterSpot && !partyLedByPlayer)
                Debug.LogWarning($"Party walk to the counter timed out: {party[0].Data.ShownName} never reached its spot");
            if (party[0].AtCounterSpot || (walkTimedOut && !partyLedByPlayer))
            {
                partyStage = PartyFormStage.AtCounter;
                CloseParty();
            }
            return;
        }

        if (partyStage == PartyFormStage.WalkingToSquare)
        {
            // Only the leader goes to the square: the members are about their own day.
            bool stuck = walkTimedOut && !partyLedByPlayer;
            if (!stuck && !party[0].AtPartySquare) return;
            if (stuck && !party[0].AtPartySquare)
                Debug.LogWarning($"Party walk to the square timed out: {party[0].Data.ShownName} never arrived");
            if (party.Count >= partyMission.MinParty) SendPartyToCounter();
            else DisbandFormingParty(partyMission.IsAscension
                ? "no llegó nadie más para el ascenso"
                : "nadie se sumó para el encargo");
            return;
        }

        var recruiter = party[0];
        if (pendingRecruit != null)
        {
            if (!pendingRecruit || pendingRecruit.Data == null || !pendingRecruit.Visible || !guild.Adventurers.Contains(pendingRecruit.Data))
                pendingRecruit = null;
            else if (Time.time >= recruitReplyAt)
                ResolveRecruitReply();
        }

        if (pendingRecruit != null) return;
        if (playerInviteOpen)
        {
            UpdatePlayerInvite();
            if (playerInviteOpen) return; // the group does not time out while the player thinks
        }

        bool reachedTarget = party.Count >= partyTarget;
        bool timedOutEarly = !partyRequiresFull && Time.time - partySince > FormingTime && party.Count >= partyMission.MinParty;
        float maxSeconds = PlayerInParty ? PlayerRecruitMaxSeconds : RecruitMaxSeconds;
        // An errand has no full-party rule: walking into the square means the player leaves with whoever came.
        bool playerReady = recruiter.PlayerAvatar && ErrandBoardTuning.IsPlayableErrand(partyMission)
            && Vector2.Distance(new Vector2(PlayerPosition.x, PlayerPosition.z), new Vector2(partySquareCenter.x, partySquareCenter.z))
                <= AdventurerNpc.AvatarSquareArriveMetres;
        if (reachedTarget || timedOutEarly || playerReady || Time.time - partySince > maxSeconds)
        {
            FinishRecruitingToSquare(recruiter);
            return;
        }
        if (recruiter.PlayerAvatar) return; // the player does the asking (InviteToGroup): nobody is sent chasing candidates

        if (chasingRecruit != null)
        {
            bool chasingPlayer = chasingRecruit.PlayerAvatar;
            bool invalid = chasingPlayer ? !PlayerInviteEligible()
                : !chasingRecruit || chasingRecruit.Data == null || !chasingRecruit.Visible
                    || !guild.Adventurers.Contains(chasingRecruit.Data) || party.Contains(chasingRecruit)
                    || recruitAsked.Contains(chasingRecruit);
            if (invalid || Time.time >= recruitChaseDeadline)
            {
                // a chase that runs out of time never marks the player as asked: the group's own time limit ends it
                if (chasingRecruit && !chasingPlayer && !party.Contains(chasingRecruit))
                    recruitAsked.Add(chasingRecruit);
                chasingRecruit = null;
            }
        }

        if (chasingRecruit == null)
        {
            var next = PlayerInviteEligible() && PlayerInviteWanted() ? playerAvatar : NextRecruitCandidate();
            if (next != null)
            {
                chasingRecruit = next;
                recruitChaseDeadline = Time.time + RecruitChaseSeconds
                    + Vector3.Distance(recruiter.transform.position, next.transform.position) / RecruitRunMetresPerSecond;
                recruiter.ApproachForRecruit(chasingRecruit);
            }
            else
            {
                recruiter.ApproachForRecruit(null);
                if (Time.time - partySince > RecruitGiveUpSeconds)
                    FinishRecruitingToSquare(recruiter);
                return;
            }
        }

        if (chasingRecruit.PlayerAvatar)
        {
            if (FlatMetresBetween(recruiter.transform.position, chasingRecruit.transform.position) <= RecruitAskDistance)
                OpenPlayerInvite();
            return;
        }
        if (Vector3.Distance(recruiter.transform.position, chasingRecruit.transform.position) <= RecruitAskDistance
            && Time.time >= nextRecruitAskTime)
        {
            AskRecruitCandidate(chasingRecruit);
        }
    }

    // Inside the hall, or anywhere in town south of the hall front (beside or behind the hall the straight walk would cross walls).
    static bool ReachableForRecruit(Vector3 p) =>
        GuildHall.NodeAt(p) != GuildPlan.Outside || p.z <= GuildHall.EntranceOutside.z;

    int WorstPartyAffinity(Adventurer candidate)
    {
        int worst = Guild.MaxAffinity;
        for (int i = 0; i < party.Count; i++)
        {
            var m = party[i];
            if (m != null && m.Data != null)
                worst = Mathf.Min(worst, guild.Affinity(candidate, m.Data));
        }
        return worst;
    }

    AdventurerNpc NextRecruitCandidate()
    {
        if (party.Count == 0) return null;
        var all = NpcsThisFrame();
        return NextRecruitCandidate(all, townPlots: false) ?? NextRecruitCandidate(all, townPlots: true);
    }

    AdventurerNpc NextRecruitCandidate(AdventurerNpc[] all, bool townPlots)
    {
        var recruiter = party[0].Data;
        AdventurerNpc best = null;
        int bestStanding = int.MaxValue;
        int bestAffinity = int.MinValue;
        int bestOrder = int.MaxValue;
        foreach (var npc in all)
        {
            if (!npc || npc.Data == null || !npc.Visible || npc.IsViewer) continue;
            if (!guild.Adventurers.Contains(npc.Data)) continue;
            if (InAnyParty(npc) || recruitAsked.Contains(npc)) continue;
            if (townPlots ? npc.StrollPlotId < 0 : !ReachableForRecruit(npc.transform.position)) continue;
            if (!guild.CanAccept(npc.Data, partyMission)) continue; // only people who could go on this mission are asked
            if (partyMission.IsAscension && (!npc.Data.CanAscend || npc.Data.Rank != partyMission.Rank)) continue;
            if (!partyMission.IsAscension && npc.Data.CanAscend) continue; // ready to ascend: saves itself for its rank test
            int standing = guild.IsRookieOf(recruiter, npc.Data) ? -1 : Guild.RecruitStanding(WorstPartyAffinity(npc.Data)); // the one it looks after, first
            int aff = guild.Affinity(recruiter, npc.Data);
            int order = guild.Adventurers.IndexOf(npc.Data);
            if (standing < bestStanding
                || (standing == bestStanding && aff > bestAffinity)
                || (standing == bestStanding && aff == bestAffinity && order < bestOrder))
            {
                bestStanding = standing;
                bestAffinity = aff;
                bestOrder = order;
                best = npc;
            }
        }
        return best;
    }

    // Recruitment as a short talk: the outcome is decided first (busy, friction or yes), then a written talk with that ending
    // is played turn by turn (recruiter, invited, recruiter...). Without talks loaded, the old one-line ask and answer.
    Conversation recruitTalk;
    Dictionary<string, string> recruitTalkData;
    int recruitTalkTurn;
    string recruitOutcome;
    string recruitReason;

    string RecruitKind(AdventurerNpc recruiter) =>
        partyMission.IsAscension ? "ascenso"
        : !partyMission.IsDungeon ? null
        : partyMission.Rank > recruiter.Data.Rank ? "mazmorraAlta" : "mazmorra";

    string RecruitBusyReason(AdventurerNpc candidate, bool rankIsBusy = true) =>
        BusyReasonFor(candidate, partyMission, party.Count > 0 && party.Count >= partyTarget, rankIsBusy);

    // Why a candidate cannot go now (the codes RecruitBusyLine words), or null. full: the group is already complete;
    // rankIsBusy: a candidate who cannot take the mission counts as busy (the NPC recruiter) rather than being left to the invite's own rank answer.
    string BusyReasonFor(AdventurerNpc candidate, Mission mission, bool full, bool rankIsBusy)
    {
        if (candidate.Data.ClassPending) return "clase";
        if (guild.IsInjured(candidate.Data) && mission is not { Personal: true }) return "herido";
        if (InAnyParty(candidate)) return "grupo";
        if (GoesToBed(candidate) || candidate.Current is AdventurerNpc.State.ToHome or AdventurerNpc.State.Home)
            return "dormir";
        if (IsPreparedForOuting(candidate.Data) || SaidYesToTheBoss(candidate) || candidate.Current == AdventurerNpc.State.Escorting)
            return "salida";
        if ((candidate.Current == AdventurerNpc.State.Waiting && !counterQueue.Contains(candidate))
            || candidate.Current == AdventurerNpc.State.AskingPlot)
            return "grupo";
        if (candidate.Current is AdventurerNpc.State.Returning or AdventurerNpc.State.ToDoor)
            return "vuelve";
        if (full)
            return "lleno";
        bool freeState = candidate.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting
                or AdventurerNpc.State.Gathering or AdventurerNpc.State.Strolling
            || (candidate.Current is AdventurerNpc.State.ToCounter or AdventurerNpc.State.ToBoard && !candidate.IsViewer)
            || counterQueue.Contains(candidate);
        if (!freeState || (rankIsBusy && !guild.CanAccept(candidate.Data, mission)))
            return "grupo";
        return null;
    }

    bool RecruitBusy(AdventurerNpc candidate) => RecruitBusyReason(candidate) != null;

    string DecideRecruitOutcome(AdventurerNpc candidate)
    {
        recruitReason = RecruitBusyReason(candidate);
        if (recruitReason != null) return "ocupado";
        return HasFrictionWithParty(candidate.Data)
            ? (Guild.RivalJoins(rng) ? "acepta" : "roce")
            : "acepta";
    }

    AdventurerNpc FrictionMember(Adventurer candidate) =>
        party.Find(m => m && m.Data != null && guild.Affinity(candidate, m.Data) <= Guild.FrictionAffinity);

    void AskRecruitCandidate(AdventurerNpc candidate)
    {
        var recruiter = party[0];
        recruitAsked.Add(candidate);
        pendingRecruit = candidate;
        chasingRecruit = null;
        recruiter.ApproachForRecruit(null);
        recruitOutcome = DecideRecruitOutcome(candidate);
        recruitTalk = Conversations.PickRecruit(RecruitKind(recruiter), recruitOutcome,
            DisplayText.Of(recruiter.Data.Class), DisplayText.Of(candidate.Data.Class), rng, recruitReason);
        recruitTalkData = new Dictionary<string, string>
        {
            ["mision"] = partyMission.Name,
            ["rango"] = (partyMission.IsAscension ? partyMission.Rank + 1 : partyMission.Rank).ToString(), // an ascension is spoken of by the rank they go for
            ["otro"] = FrictionMember(candidate.Data)?.Data.ShownName ?? "ese",
        };
        recruitTalkTurn = 0;
        float talkSeconds = recruitTalk == null ? RecruitReplyDelay : recruitTalk.lineas.Length * RecruitTalkLineSeconds;
        nextRecruitAskTime = Time.time + talkSeconds + RecruitAskInterval;
        candidate.HoldFor(talkSeconds);
        if (recruitTalk == null)
        {
            ShowBubble(recruiter, string.Format(RecruitAskFormat, partyMission.Name, candidate.Data.ShownName));
            recruitReplyAt = Time.time + RecruitReplyDelay;
            return;
        }
        recruitReplyAt = Time.time; // the first turn is said on the next update
    }

    bool TryMergeWithWaitingParty(AdventurerNpc recruiter)
    {
        if (partyMission == null || partyMission.IsAscension || partyMission.Personal || PlayerInParty) return false;
        if (party.Count <= 0 || party.Count >= MaxMergedPartySize) return false;

        // Prioritize another party waiting to recruit (WaitingToRecruit), then any queued Party/SoloJob request.
        CounterRequest best = null;
        Mission bestKeep = null, bestReturn = null;
        for (int pass = 0; pass < 2 && best == null; pass++)
        {
            for (int i = 0; i < counterRequests.Count; i++)
            {
                var req = counterRequests[i];
                if (req == null || req.Mission == null || req.Mission.IsAscension || req.Mission.Personal) continue;
                if (req.Kind is not (CounterRequestKind.Party or CounterRequestKind.SoloJob)) continue;
                if (req == bossRequest) continue; // the paper the Boss has in front of him: it may not be the first in line
                if (pass == 0 && req.State != CounterRequestState.WaitingToRecruit) continue;
                // Never steal the active request at the front of the counter queue (i == 0) that is awaiting the Boss's answer.
                if (pass == 1 && (req.State != CounterRequestState.Queued || i == 0)) continue;
                if (req.Party.Count <= 0 || party.Count + req.Party.Count > MaxMergedPartySize) continue;

                bool valid = true;
                for (int m = 0; m < req.Party.Count; m++)
                {
                    var member = req.Party[m];
                    // A viewer's adventurer only does what its viewer asked: another group never takes it along.
                    if (!member || member.Data == null || !member.Visible || member.IsViewer || member.PlayerAvatar || party.Contains(member) || HasFrictionWithParty(member.Data))
                    {
                        valid = false;
                        break;
                    }
                }
                if (!valid) continue;

                // Pick the mission both groups can accept (prefer dungeon or higher rank).
                bool allCanPartyMission = true;
                for (int m = 0; m < req.Party.Count; m++)
                    if (!guild.CanAccept(req.Party[m].Data, partyMission)) { allCanPartyMission = false; break; }

                bool allCanReqMission = true;
                for (int m = 0; m < party.Count; m++)
                    if (!guild.CanAccept(party[m].Data, req.Mission)) { allCanReqMission = false; break; }

                if (!allCanPartyMission && !allCanReqMission) continue;
                bool pickReq = allCanReqMission && (!allCanPartyMission
                    || (req.Mission.IsDungeon && !partyMission.IsDungeon)
                    || (req.Mission.IsDungeon == partyMission.IsDungeon && req.Mission.Rank > partyMission.Rank));

                best = req;
                bestKeep = pickReq ? req.Mission : partyMission;
                bestReturn = pickReq ? partyMission : req.Mission;
                break;
            }
        }
        if (best == null) return false;

        var otherLeader = best.Party[0];
        counterRequests.Remove(best);
        ReturnMissionToBoard(bestReturn);
        if (bestKeep != partyMission)
            foreach (var member in party)
                TellViewer(member.Data, $"su grupo se une a otro y cambia de misión: ahora es «{bestKeep.Name}»");
        partyMission = bestKeep;
        for (int m = 0; m < best.Party.Count; m++)
        {
            var member = best.Party[m];
            counterQueue.Remove(member);
            if (!party.Contains(member)) party.Add(member);
            if (member.Current == AdventurerNpc.State.Waiting) member.Rest();
        }
        SyncCounterQueuePositions();
        ShowBubble(recruiter, string.Format(RecruitMergeAskFormat, bestKeep.Name));
        if (otherLeader && otherLeader != recruiter) ShowBubble(otherLeader, RecruitMergeAcceptLine);
        Log($"{recruiter.Data.ShownName} convenció al grupo de {otherLeader.Data.ShownName} de unirse para «{bestKeep.Name}» (devuelven «{bestReturn.Name}»)", actor: recruiter.Data);
        SyncActivePartySquareCenter();
        return true;
    }

    void FinishRecruitingToSquare(AdventurerNpc recruiter)
    {
        chasingRecruit = null;
        recruitChaseDeadline = 0f;
        if (party.Count < partyTarget)
            TryMergeWithWaitingParty(recruiter);
        if (party.Count < partyMission.MinParty || (PlayerInParty && party.Count < PlayerPartySize && !ErrandBoardTuning.IsPlayableErrand(partyMission)))
        {
            DisbandFormingParty(partyMission.IsAscension
                ? "no llegó nadie más para el ascenso"
                : PlayerInParty ? "nadie más se sumó al grupo" : "nadie se sumó para el encargo");
            return;
        }
        if (party.Count < partyTarget && partySizeBeforeOneMore > 0 && party.Count == partySizeBeforeOneMore)
        {
            partySizeBeforeOneMore = 0;
            var leader = party[0];
            if (!Guild.GoesAnyway(leader.Data))
            {
                ShowBubble(leader, RecruitNotTodayLine);
                Log($"{leader.Data.ShownName} decide no salir hoy: nadie se sumó para «{partyMission.Name}»", actor: leader.Data);
                for (int i = 0; i < party.Count; i++)
                    party[i].SendToBed();
                ResetPartyState();
                return;
            }
            ShowBubble(leader, RecruitGoAnywayLine);
        }
        partyStage = PartyFormStage.WalkingToSquare;
        partyStageSince = Time.time;
        recruiter.WaitAtSquare(partySquareCenter, partySquareBaseAngle);
    }

    // Says the next turn of the talk, or settles the outcome once it is over.
    void ResolveRecruitReply()
    {
        var candidate = pendingRecruit;
        if (!candidate || candidate.Data == null || !candidate.Visible || !guild.Adventurers.Contains(candidate.Data) || party.Contains(candidate))
        {
            pendingRecruit = null;
            return;
        }
        if (recruitTalk != null && recruitTalkTurn < recruitTalk.lineas.Length)
        {
            var recruiter = party[0];
            var speaker = recruitTalkTurn % 2 == 0 ? recruiter : candidate;
            var listener = speaker == recruiter ? candidate : recruiter;
            SayConversationTurn(speaker, recruitTalk, recruitTalkTurn, listener, recruitTalkData);
            recruitTalkTurn++;
            recruitReplyAt = Time.time + RecruitTalkLineSeconds;
            return;
        }
        pendingRecruit = null;
        if (recruitTalk == null)
            ShowBubble(candidate, recruitOutcome == "acepta" ? RecruitAcceptLine : recruitOutcome == "roce" ? RecruitFrictionLine : RecruitBusyLine(recruitReason));
        // The world may have changed during the talk (the party filled, the candidate got busy): the rules have the last word.
        if (recruitOutcome == "acepta" && !RecruitBusy(candidate))
        {
            counterQueue.Remove(candidate);
            candidate.Pending = AdventurerNpc.Order.None;
            candidate.PendingRequestMessage = null;
            JoinParty(candidate, partyMission);
        }
    }

    void SendPartyToCounter()
    {
        partyStage = PartyFormStage.WalkingToCounter;
        partyStageSince = Time.time;
        if (party.Count <= 1) AdventurerNpc.SetActivePartySquareCenter(null);
        partyQueueWindow = -1;
        SyncCounterQueuePositions();
    }

    // Approved groups: each member finishes a short activity, walks to the square, and the group leaves once all are there.
    void UpdateGatheringParties()
    {
        for (int i = gatheringParties.Count - 1; i >= 0; i--)
        {
            var g = gatheringParties[i];
            g.Members.RemoveAll(n => !n || n.Data == null || !guild.Adventurers.Contains(n.Data));
            if (g.Members.Count == 0 || g.Members.Count < g.Mission.MinParty || !IsMissionActive(g.Mission))
            {
                gatheringParties.RemoveAt(i);
                foreach (var n in g.Members)
                {
                    TellViewer(n.Data, $"tu grupo para «{g.Mission.Name}» se disolvió: faltan miembros; puedes pedir otro encargo");
                    n.Rest();
                }
                ReturnMissionToBoard(g.Mission);
                Log("Grupo disuelto: faltan miembros para la misión");
                continue;
            }
            float since = Time.time - g.Since;
            bool allThere = true;
            foreach (var n in g.Members)
            {
                if (!g.Called.Contains(n))
                {
                    if (n.Current is AdventurerNpc.State.Gathering or AdventurerNpc.State.Chatting && since < PartyFinishActivitySeconds)
                    {
                        allThere = false;
                        continue;
                    }
                    n.DressThenWaitAtSquare(g.SquareCenter, g.SquareBaseAngle);
                    g.Called.Add(n);
                    g.ChangeSeconds = Mathf.Max(g.ChangeSeconds, n.ChangeSeconds);
                }
                allThere &= n.AtPartySquare;
            }
            if (!allThere && since < PartyGatherMaxSeconds + g.ChangeSeconds) continue;
            if (!allThere)
                Debug.LogWarning($"Party gathering timed out: {string.Join(", ", g.Members.FindAll(n => !n.AtPartySquare).ConvertAll(n => n.Data.ShownName))} never reached the square");
            gatheringParties.RemoveAt(i);
            LeaveAsParty(g.Members, g.Mission, g.Duration, g.ByBoss);
        }
    }

    void OnNpcRemovedFromParty(AdventurerNpc npc)
    {
        if (pendingRecruit == npc) pendingRecruit = null;
        if (chasingRecruit == npc) chasingRecruit = null;
        bool wasLeader = party.Count > 0 && party[0] == npc;
        if (party.Remove(npc))
        {
            if (party.Count > 0 && !partyLedByPlayer && party[0].PlayerAvatar)
            {
                DisbandFormingParty("el líder dejó el grupo"); // the player never becomes leader by accident
                return;
            }
            if (party.Count == 0)
            {
                ResetPartyState();
            }
            else if (partyStage == PartyFormStage.Recruiting)
            {
                chasingRecruit = null;
                if (wasLeader && party[0]) party[0].ApproachForRecruit(null);
            }
            else if (partyStage is PartyFormStage.WalkingToCounter or PartyFormStage.AtCounter)
            {
                if (partyMission != null && party.Count < partyMission.MinParty)
                    DisbandFormingParty("faltan miembros para la misión");
                else if (wasLeader)
                    SyncCounterQueuePositions();
            }
        }
    }
}

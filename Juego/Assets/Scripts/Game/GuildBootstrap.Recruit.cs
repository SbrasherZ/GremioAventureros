using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Party recruitment: the recruiter starts right away from wherever it is, walking to candidates one by one (highest
// affinity first) across the hall or town; accepting members wait on the square ring, and once the party reaches its
// target (or gives up / times out) the recruiter joins them on the square before walking together to the counter.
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
    const string RecruitAskFormat = "¿Te sumas a «{0}», {1}?";
    const string RecruitBusyLine = "Ahora no puedo, estoy con otra cosa.";
    const string RecruitFrictionLine = "Paso, con ese no salgo.";
    const string RecruitAcceptLine = "¡Vamos!";

    enum PartyFormStage { None, Recruiting, WalkingToSquare, WalkingToCounter, AtCounter }

    PartyFormStage partyStage;
    int partyTarget;
    bool partyRequiresFull;
    Vector3 partySquareCenter;
    float partySquareBaseAngle;
    float nextRecruitAskTime, recruitReplyAt, recruitChaseDeadline;
    AdventurerNpc pendingRecruit, chasingRecruit;
    readonly HashSet<AdventurerNpc> recruitAsked = new HashSet<AdventurerNpc>();

    public bool TryGetPartySlot(AdventurerNpc npc, out int index, out int count)
    {
        index = party.IndexOf(npc);
        count = party.Count;
        return index >= 0;
    }

    void ResetPartyState()
    {
        party.Clear();
        partyClosed = false;
        partyCounterWait = partyAwayWait = 0f;
        partyStage = PartyFormStage.None;
        partyTarget = 0;
        partyRequiresFull = false;
        partySquareCenter = Vector3.zero;
        partySquareBaseAngle = 0f;
        nextRecruitAskTime = recruitReplyAt = recruitChaseDeadline = 0f;
        pendingRecruit = chasingRecruit = null;
        recruitAsked.Clear();
        AdventurerNpc.SetActivePartySquareCenter(null);
        ForgetReview();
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
        if (partyClosed || m != partyMission || party.Count >= partyTarget) return false;
        if (partyStage is not (PartyFormStage.WalkingToSquare or PartyFormStage.Recruiting or PartyFormStage.AtCounter))
            return false;
        if (party.Contains(npc) || HasFrictionWithParty(npc.Data)) return false;
        if (order != AdventurerNpc.Order.Party && recruitAsked.Contains(npc)) return false;
        return true;
    }

    bool CanJoinFormingAscension(AdventurerNpc npc, Adventurer a)
    {
        if (party.Count == 0 || partyClosed || partyMission == null) return false;
        if (!partyMission.IsAscension || partyMission.Rank != a.Rank) return false;
        if (partyStage is not (PartyFormStage.WalkingToSquare or PartyFormStage.Recruiting)) return false;
        if (party.Count >= partyTarget || party.Contains(npc) || HasFrictionWithParty(a)) return false;
        return true;
    }

    // An NPC that picked a dungeon (or ascension) joins the forming party (or starts recruiting right away).
    void JoinParty(AdventurerNpc npc, Mission mission)
    {
        if (party.Count == 0)
        {
            partyMission = mission;
            partySince = Time.time;
            partyRequiresFull = mission.Rank > npc.Data.Rank || mission.IsAscension;
            partyTarget = Mission.MaxParty;
            partyStage = PartyFormStage.Recruiting;
            partySquareCenter = AdventurerNpc.PickPartySquareSpot();
            partySquareBaseAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            AdventurerNpc.SetActivePartySquareCenter(partySquareCenter);
            nextRecruitAskTime = recruitReplyAt = recruitChaseDeadline = 0f;
            pendingRecruit = chasingRecruit = null;
            recruitAsked.Clear();
            party.Add(npc);
            npc.ApproachForRecruit(null);
            Log($"{npc.Data.Name} arma un grupo para {mission.Name}", actor: npc.Data);
            TellViewer(npc.Data, $"se une al grupo para «{mission.Name}» ({party.Count}/{Mission.MaxParty}); al cerrarse, el Jefe decide");
            return;
        }

        party.Add(npc);
        TellViewer(npc.Data, $"se une al grupo para «{mission.Name}» ({party.Count}/{Mission.MaxParty}); al cerrarse, el Jefe decide");
        if (partyStage == PartyFormStage.AtCounter)
        {
            npc.Wait(WaitingSpot(party.Count - 1));
            if (party.Count >= Mission.MaxParty) CloseParty();
        }
        else
        {
            npc.WaitAtSquare(partySquareCenter, partySquareBaseAngle);
        }
    }

    void UpdatePartyForming()
    {
        party.RemoveAll(n => !n);
        if (party.Count == 0)
        {
            ResetPartyState();
            return;
        }

        if (partyStage == PartyFormStage.AtCounter)
        {
            if (party.Count >= Mission.MaxParty || Time.time - partySince > FormingTime)
                CloseParty();
            return;
        }

        if (partyStage == PartyFormStage.WalkingToCounter)
        {
            if (party.TrueForAll(n => n.AtCounterSpot))
            {
                partyStage = PartyFormStage.AtCounter;
                CloseParty();
            }
            return;
        }

        if (partyStage == PartyFormStage.WalkingToSquare)
        {
            if (!party.TrueForAll(n => n.AtPartySquare)) return;
            if (party.Count >= partyMission.MinParty) SendPartyToCounter();
            else DisbandParty("no llegó nadie más para el ascenso");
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

        bool reachedTarget = party.Count >= partyTarget;
        bool timedOutEarly = !partyRequiresFull && Time.time - partySince > FormingTime && party.Count >= partyMission.MinParty;
        if (reachedTarget || timedOutEarly || Time.time - partySince > RecruitMaxSeconds)
        {
            FinishRecruitingToSquare(recruiter);
            return;
        }

        if (chasingRecruit != null)
        {
            bool invalid = !chasingRecruit || chasingRecruit.Data == null || !chasingRecruit.Visible
                || !guild.Adventurers.Contains(chasingRecruit.Data) || party.Contains(chasingRecruit)
                || recruitAsked.Contains(chasingRecruit);
            if (invalid || Time.time >= recruitChaseDeadline)
            {
                if (chasingRecruit && !party.Contains(chasingRecruit))
                    recruitAsked.Add(chasingRecruit);
                chasingRecruit = null;
            }
        }

        if (chasingRecruit == null)
        {
            var next = NextRecruitCandidate();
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

        if (Vector3.Distance(recruiter.transform.position, chasingRecruit.transform.position) <= RecruitAskDistance
            && Time.time >= nextRecruitAskTime)
        {
            AskRecruitCandidate(chasingRecruit);
        }
    }

    // Inside the hall, or anywhere in town south of the hall front (beside or behind the hall the straight walk would cross walls).
    static bool ReachableForRecruit(Vector3 p) =>
        GuildHall.NodeAt(p) != GuildPlan.Outside || p.z <= GuildHall.EntranceOutside.z;

    AdventurerNpc NextRecruitCandidate()
    {
        if (party.Count == 0) return null;
        var recruiter = party[0].Data;
        AdventurerNpc best = null;
        int bestAffinity = int.MinValue;
        int bestOrder = int.MaxValue;
        foreach (var npc in FindObjectsByType<AdventurerNpc>())
        {
            if (!npc || npc.Data == null || !npc.Visible || npc.IsViewer) continue;
            if (!guild.Adventurers.Contains(npc.Data)) continue;
            if (party.Contains(npc) || recruitAsked.Contains(npc)) continue;
            if (!ReachableForRecruit(npc.transform.position)) continue;
            if (!guild.CanAccept(npc.Data, partyMission)) continue; // only people who could go on this mission are asked
            if (partyMission.IsAscension && (!npc.Data.CanAscend || npc.Data.Rank != partyMission.Rank)) continue;
            if (!partyMission.IsAscension && npc.Data.CanAscend) continue; // ready to ascend: saves itself for its rank test
            int aff = guild.Affinity(recruiter, npc.Data);
            int order = guild.Adventurers.IndexOf(npc.Data);
            if (aff > bestAffinity || (aff == bestAffinity && order < bestOrder))
            {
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

    string RecruitKind(AdventurerNpc recruiter) =>
        partyMission.IsAscension ? "ascenso" : partyMission.Rank > recruiter.Data.Rank ? "mazmorraAlta" : "mazmorra";

    string DecideRecruitOutcome(AdventurerNpc candidate)
    {
        bool busy = candidate.Current is not (AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting or AdventurerNpc.State.Gathering or AdventurerNpc.State.Strolling)
            || GoesToBed(candidate)
            || IsPreparedForOuting(candidate.Data)
            || !guild.CanAccept(candidate.Data, partyMission)
            || party.Count >= partyTarget;
        if (busy) return "ocupado";
        return HasFrictionWithParty(candidate.Data) ? "roce" : "acepta";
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
            DisplayText.Of(recruiter.Data.Class), DisplayText.Of(candidate.Data.Class), rng);
        recruitTalkData = new Dictionary<string, string>
        {
            ["mision"] = partyMission.Name,
            ["rango"] = partyMission.Rank.ToString(),
            ["otro"] = FrictionMember(candidate.Data)?.Data.Name ?? "ese",
        };
        recruitTalkTurn = 0;
        float talkSeconds = recruitTalk == null ? RecruitReplyDelay : recruitTalk.lineas.Length * RecruitTalkLineSeconds;
        nextRecruitAskTime = Time.time + talkSeconds + RecruitAskInterval;
        candidate.HoldFor(talkSeconds);
        if (recruitTalk == null)
        {
            ShowBubble(recruiter, string.Format(RecruitAskFormat, partyMission.Name, candidate.Data.Name));
            recruitReplyAt = Time.time + RecruitReplyDelay;
            return;
        }
        recruitReplyAt = Time.time; // the first turn is said on the next update
    }

    void FinishRecruitingToSquare(AdventurerNpc recruiter)
    {
        chasingRecruit = null;
        recruitChaseDeadline = 0f;
        partyStage = PartyFormStage.WalkingToSquare;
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
            ShowBubble(candidate, recruitOutcome == "acepta" ? RecruitAcceptLine : recruitOutcome == "roce" ? RecruitFrictionLine : RecruitBusyLine);
        // The world may have changed during the talk (the party filled, the candidate got busy): the rules have the last word.
        if (recruitOutcome == "acepta" && DecideRecruitOutcome(candidate) == "acepta") JoinParty(candidate, partyMission);
    }

    void SendPartyToCounter()
    {
        partyStage = PartyFormStage.WalkingToCounter;
        AdventurerNpc.SetActivePartySquareCenter(null);
        for (int i = 0; i < party.Count; i++)
            party[i].Wait(WaitingSpot(i));
    }

    void OnNpcRemovedFromParty(AdventurerNpc npc)
    {
        if (pendingRecruit == npc) pendingRecruit = null;
        if (chasingRecruit == npc) chasingRecruit = null;
        if (party.Remove(npc))
        {
            if (party.Count == 0)
            {
                ClosePartyNote();
                ResetPartyState();
            }
            else if (partyStage == PartyFormStage.Recruiting)
            {
                chasingRecruit = null;
            }
        }
    }
}

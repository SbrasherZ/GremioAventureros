using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Party recruitment on the stone square in front of the guild (design: docs/borradores/grupos_en_la_plaza.md).
// The recruiter walks to a square ring and asks visible townspeople one by one (highest affinity first); only once
// the party is complete (or no candidates remain with at least MinParty) do all members walk together to the counter.
public partial class GuildBootstrap
{
    const float RecruitAskInterval = 2.5f;
    const float RecruitReplyDelay = 1.0f;
    const string RecruitAskFormat = "¿Te sumas a «{0}», {1}?";
    const string RecruitBusyLine = "Ahora no puedo, estoy con otra cosa.";
    const string RecruitFrictionLine = "Paso, con ese no salgo.";
    const string RecruitAcceptLine = "¡Vamos!";

    enum PartyFormStage { None, WalkingToSquare, Recruiting, WalkingToCounter, AtCounter }

    PartyFormStage partyStage;
    int partyTarget;
    bool partyRequiresFull;
    Vector3 partySquareCenter;
    float partySquareBaseAngle;
    float nextRecruitAskTime, recruitReplyAt;
    AdventurerNpc pendingRecruit;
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
        nextRecruitAskTime = recruitReplyAt = 0f;
        pendingRecruit = null;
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

    // An NPC that picked a dungeon (or ascension) joins the forming party (or starts it on the square).
    void JoinParty(AdventurerNpc npc, Mission mission)
    {
        if (party.Count == 0)
        {
            partyMission = mission;
            partySince = Time.time;
            partyRequiresFull = mission.Rank > npc.Data.Rank || mission.IsAscension;
            partyTarget = Mission.MaxParty;
            partyStage = PartyFormStage.WalkingToSquare;
            partySquareCenter = AdventurerNpc.PickPartySquareSpot();
            partySquareBaseAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            AdventurerNpc.SetActivePartySquareCenter(partySquareCenter);
            nextRecruitAskTime = recruitReplyAt = 0f;
            pendingRecruit = null;
            recruitAsked.Clear();
            party.Add(npc);
            npc.WaitAtSquare(partySquareCenter, partySquareBaseAngle);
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

        var recruiter = party[0];
        if (partyStage == PartyFormStage.WalkingToSquare)
        {
            partySince = Time.time;
            if (!recruiter.AtPartySquare) return;
            partyStage = PartyFormStage.Recruiting;
            partySince = Time.time;
        }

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
        AdventurerNpc nextCandidate = (reachedTarget || timedOutEarly) ? null : NextRecruitCandidate();
        bool noCandidatesLeft = !reachedTarget && !timedOutEarly && nextCandidate == null;

        if (reachedTarget || timedOutEarly || noCandidatesLeft)
        {
            if (!party.TrueForAll(n => n.AtPartySquare)) return;
            if (party.Count >= partyMission.MinParty) SendPartyToCounter();
            else DisbandParty("no llegó nadie más para el ascenso");
            return;
        }

        if (Time.time >= nextRecruitAskTime)
            AskRecruitCandidate(nextCandidate);
    }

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

    void AskRecruitCandidate(AdventurerNpc candidate)
    {
        recruitAsked.Add(candidate);
        pendingRecruit = candidate;
        recruitReplyAt = Time.time + RecruitReplyDelay;
        nextRecruitAskTime = Time.time + RecruitAskInterval;
        ShowBubble(party[0], string.Format(RecruitAskFormat, partyMission.Name, candidate.Data.Name));
    }

    void ResolveRecruitReply()
    {
        var candidate = pendingRecruit;
        pendingRecruit = null;
        if (!candidate || candidate.Data == null || !candidate.Visible || !guild.Adventurers.Contains(candidate.Data)) return;
        if (party.Contains(candidate)) return;

        bool busy = candidate.Current is not (AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting or AdventurerNpc.State.Gathering)
            || GoesToBed(candidate)
            || IsPreparedForOuting(candidate.Data)
            || !guild.CanAccept(candidate.Data, partyMission);

        if (busy)
        {
            ShowBubble(candidate, RecruitBusyLine);
            return;
        }
        if (HasFrictionWithParty(candidate.Data))
        {
            ShowBubble(candidate, RecruitFrictionLine);
            return;
        }
        if (party.Count >= partyTarget)
        {
            ShowBubble(candidate, RecruitBusyLine);
            return;
        }
        ShowBubble(candidate, RecruitAcceptLine);
        JoinParty(candidate, partyMission);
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
        if (party.Remove(npc) && party.Count == 0)
        {
            ClosePartyNote();
            ResetPartyState();
        }
    }
}

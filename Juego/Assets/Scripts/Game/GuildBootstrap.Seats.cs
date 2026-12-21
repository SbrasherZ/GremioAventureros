using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Sitting on chairs, benches and stools (Seat, DISENO «Sentarse en sillas»): E by a free seat walks the body to it, slides a
// table's chair out, sits and pushes the chair back in; W, S, E or Space gets up the same way back. The capsule stays where the
// Boss stood: only the body goes to the seat, and the camera follows its eyes.
public partial class GuildBootstrap
{
    static string SeatLabel => Loc.T("Asiento", "Seat");
    const float SeatTurnSpeed = 240f; // degrees/s the look is brought within reach of the seat's facing

    enum SeatPhase { None, Going, SittingDown, Settling, Seated, Leaving, StandingUp, Returning, Releasing }

    SeatPhase seatPhase;
    Seat seat;
    Vector3 seatBodyAt, seatHome, seatChairRest, seatPullDir;
    float seatBodyYaw, seatChairOut;
    bool pendingBuildAfterSeat;
    readonly List<(string key, string label)> seatProbeRows = new List<(string, string)>();

    bool SeatBodyPlaced => seatPhase != SeatPhase.None && seatPhase != SeatPhase.Releasing;
    bool SeatLookHeld => seatPhase >= SeatPhase.SittingDown && seatPhase <= SeatPhase.StandingUp;

    Vector3 PlayerFeet => player.transform.position + Vector3.down * PlayerFeetBelowOrigin;

    // The free seat nearest the Boss within reach and in view.
    Seat LookedAtSeat()
    {
        if (!player || !cam || !playerFigure || building) return null;
        Seat best = null;
        float bestDist = SeatTuning.Reach;
        foreach (var s in Seat.All)
        {
            if (!s || !s.Free || (AdventurerMode && s == GuildHall.BossSeat)) continue; // the Boss's chair is the Boss's
            var to = s.transform.position - PlayerFeet;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist > bestDist || Vector3.Angle(cam.forward, s.transform.position - cam.position) > SeatTuning.LookAngle) continue;
            if (!SeatPathClear(s)) continue;
            bestDist = dist;
            best = s;
        }
        return best;
    }

    // Nothing but the seat's own chair or bench between the Boss and where the body sits down (a desk or table in the way:
    // go round it first).
    bool SeatPathClear(Seat s)
    {
        var human = playerFigure.Human;
        var (pose, _) = s.BodyPose(human.Female, human.transform.lossyScale.y);
        if (s.Chair) pose -= s.transform.forward * SeatTuning.ChairPull; // the chair is out by then
        var from = PlayerFeet + Vector3.up * SeatTuning.PathCheckHeight;
        var to = new Vector3(pose.x, from.y, pose.z) - from;
        var own = s.Chair ? s.Chair : s.transform.parent;
        foreach (var hit in Physics.RaycastAll(from, to, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (hit.collider.gameObject != player.gameObject && !hit.transform.IsChildOf(own)) return false;
        return true;
    }

    // Each frame after the look: true while the body is at or on its way to a seat (no walking then).
    bool TickSeat(Keyboard keyboard)
    {
        if (seatPhase == SeatPhase.None)
        {
            if (!keyboard.eKey.wasPressedThisFrame || LookedAtNpc() != null) return false;
            if (!ActionTarget(out string title, seatProbeRows) || title != SeatLabel) return false; // anything else here takes E first
            var target = LookedAtSeat();
            if (!target) return false;
            BeginSeat(target);
            return true;
        }
        if (!seat || !playerFigure) { EndSeat(); return false; }

        float dt = Time.deltaTime;
        var human = playerFigure.Human;
        var (pose, yaw) = seat.BodyPose(human.Female, human.transform.lossyScale.y);
        var clips = playerFigure.Clips;
        if (BossRole && !building && keyboard.bKey.wasPressedThisFrame && TutorialOverlaysClear)
        {
            if (seatPhase == SeatPhase.Seated || seatPhase == SeatPhase.Settling)
            {
                pendingBuildAfterSeat = true;
                seatPhase = SeatPhase.Leaving;
            }
            else if (seatPhase == SeatPhase.SittingDown)
            {
                pendingBuildAfterSeat = true;
            }
            else if (seatPhase == SeatPhase.Going)
            {
                pendingBuildAfterSeat = true;
                seatPhase = SeatPhase.Returning;
            }
        }
        bool getUp = keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame
            || keyboard.eKey.wasPressedThisFrame && seat != GuildHall.BossSeat; // E there opens the office
        seatBodyYaw = yaw;
        var ground = new Vector3(pose.x, seatHome.y, pose.z); // a high seat (a bar stool): the body gets on from the floor
        switch (seatPhase)
        {
            case SeatPhase.Going:
                SlideChair(1f, dt);
                WalkBody(ground, dt);
                if (seatBodyAt == ground && seatChairOut >= 1f)
                {
                    playerFigure.Sit(chair: true);
                    seatPhase = SeatPhase.SittingDown;
                }
                break;
            case SeatPhase.SittingDown:
                seatBodyAt = Vector3.Lerp(ground, pose, Mathf.SmoothStep(0f, 1f, clips != null ? clips.StateProgress : 1f));
                if (clips == null || clips.State != FigureClips.ClipState.SitDown) seatPhase = SeatPhase.Settling;
                break;
            case SeatPhase.Settling:
                SlideChair(seat.SeatedOut, dt); // the body goes in with the chair: its pose is the seat's
                seatBodyAt = pose;
                if (seatChairOut <= seat.SeatedOut) seatPhase = pendingBuildAfterSeat ? SeatPhase.Leaving : SeatPhase.Seated;
                break;
            case SeatPhase.Seated:
                seatBodyAt = pose;
                if (getUp) seatPhase = SeatPhase.Leaving;
                break;
            case SeatPhase.Leaving:
                SlideChair(1f, dt);
                seatBodyAt = pose;
                if (seatChairOut >= 1f)
                {
                    playerFigure.Stand(false);
                    seatPhase = SeatPhase.StandingUp;
                }
                break;
            case SeatPhase.StandingUp:
                bool up = clips == null || clips.State == FigureClips.ClipState.None;
                seatBodyAt = Vector3.Lerp(pose, ground, up ? 1f : Mathf.SmoothStep(0f, 1f, clips.StateProgress));
                if (up) seatPhase = SeatPhase.Returning;
                break;
            case SeatPhase.Returning:
                WalkBody(seatHome, dt);
                if (seatBodyAt == seatHome)
                {
                    seat.Occupant = null;
                    seatPhase = SeatPhase.Releasing;
                }
                break;
            case SeatPhase.Releasing: // the chair goes back to its table; the Boss walks on
                SlideChair(0f, dt);
                if (seatChairOut <= 0f) EndSeat();
                break;
        }
        if (SeatLookHeld)
        {
            float rel = Mathf.DeltaAngle(seatBodyYaw, player.transform.eulerAngles.y);
            float want = seatBodyYaw + Mathf.Clamp(rel, -SeatTuning.LookYaw, SeatTuning.LookYaw);
            player.transform.rotation = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(player.transform.eulerAngles.y, want, SeatTurnSpeed * dt), 0f);
        }
        PlaceSeatedBody();
        return SeatBodyPlaced;
    }

    void BeginSeat(Seat target)
    {
        seat = target;
        seat.Occupant = player;
        seatPhase = SeatPhase.Going;
        seatBodyAt = seatHome = playerFigure.Human.transform.position;
        seatChairOut = 0f;
        if (seat.Chair)
        {
            seatChairRest = seat.Chair.position;
            var back = -seat.transform.forward;
            back.y = 0f;
            seatPullDir = back.normalized;
        }
        PlaceSeatedBody();
    }

    void EndSeat()
    {
        bool openBuild = pendingBuildAfterSeat;
        pendingBuildAfterSeat = false;
        if (seat)
        {
            if (seat.Occupant == player) seat.Occupant = null;
            if (seat.Chair) seat.Chair.position = seatChairRest;
        }
        seat = null;
        seatPhase = SeatPhase.None;
        PlaceSeatedBody();
        if (openBuild && BossRole && !building && !Paused && !showPause && !showMainMenu && TutorialOverlaysClear)
            SetBuildMode(true);
    }

    // Walks the body toward `to` facing where it goes (its legs follow: FirstPersonBody places it before the figure's Tick).
    void WalkBody(Vector3 to, float dt)
    {
        var step = to - seatBodyAt;
        step.y = 0f;
        if (step.sqrMagnitude > 0.0001f) seatBodyYaw = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
        seatBodyAt = Vector3.MoveTowards(seatBodyAt, to, SeatTuning.WalkSpeed * dt);
    }

    void SlideChair(float target, float dt)
    {
        if (!seat.Chair) { seatChairOut = target; return; }
        seatChairOut = Mathf.MoveTowards(seatChairOut, target, dt / SeatTuning.ChairSlideTime);
        seat.Chair.position = seatChairRest + seatPullDir * (SeatTuning.ChairPull * Mathf.SmoothStep(0f, 1f, seatChairOut));
    }

    void PlaceSeatedBody()
    {
        if (!playerBody) return;
        if (!SeatBodyPlaced && playerFigure) playerFigure.transform.localPosition = playerBody.BasePosition; // back under the capsule
        playerBody.SeatedAt = SeatBodyPlaced ? seatBodyAt : (Vector3?)null;
        playerBody.SeatedYaw = seatBodyYaw;
    }

    // The camera behind the body (V): the figure is placed and turned here, as FirstPersonBody does in first person.
    bool TickSeatedThirdPerson()
    {
        if (!SeatBodyPlaced || !playerBody) return false;
        playerFigure.transform.localPosition = playerBody.BasePosition;
        playerFigure.PlaceModelAt(seatBodyAt);
        playerFigure.Tick(Time.deltaTime, seatBodyAt + Quaternion.Euler(0f, seatBodyYaw, 0f) * Vector3.forward * 2f, false);
        return true;
    }

    bool SeatActionTarget(ref string title, List<(string key, string label)> rows)
    {
        if (SeatBodyPlaced)
        {
            title = Loc.T("Sentado", "Seated");
            if (AtBossChair) rows.Add(("E", Loc.T("Oficina del Jefe", "Guildmaster's Office")));
            if (BossRole && !building) rows.Add(("B", Loc.T("Construir", "Build")));
            rows.Add(("W", Loc.T("Levantarse", "Stand up")));
            return true;
        }
        if (!LookedAtSeat()) return false;
        title = SeatLabel;
        rows.Add(("E", Loc.T("Sentarse", "Sit")));
        return true;
    }
}

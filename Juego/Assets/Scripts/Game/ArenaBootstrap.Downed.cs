using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Unconscious companions (author, 2026-11-26): at 0 health they stay on the floor. The player drags one (F) next to a campfire,
// where they wake up after a while with a share of their health; whoever is still down at the end goes home unconscious
// (or dies in a hardcore guild, see Guild.ClaimOutingDead).
public partial class ArenaBootstrap
{
    public ArenaEnemy Dragged { get; private set; }
    readonly Dictionary<ArenaEnemy, float> waking = new Dictionary<ArenaEnemy, float>(); // seconds spent beside a campfire

    static bool IsDowned(ArenaEnemy c) => c && !c.Alive && c.gameObject.activeSelf;

    // The downed companion the player could grab: the nearest one within reach and in front of them.
    ArenaEnemy DownedInReach()
    {
        ArenaEnemy best = null;
        float bestDistance = OutingTuning.InteractRange;
        for (int i = 0; i < Party.Length; i++)
        {
            var c = Party[i];
            if (!IsDowned(c)) continue;
            var to = c.transform.position - Player.transform.position;
            to.y = 0;
            float distance = to.magnitude;
            if (distance > bestDistance) continue;
            if (distance > ArenaPlayer.Radius * 2 && Vector3.Angle(Player.Forward, to) > OutingTuning.DragGrabAngle) continue;
            best = c;
            bestDistance = distance;
        }
        return best;
    }

    public void ToggleDrag()
    {
        if (Dragged) { DropDragged(); return; }
        if (ActiveOuting == null || !Player.Alive || Player.Resting || Player.Cast != null || Player.Current != ArenaPlayer.Action.Idle) return;
        var body = DownedInReach();
        if (!body) return;
        Dragged = body;
        Note(Loc.T($"Arrastrando a {body.Name}", $"Dragging {body.Name}"));
    }

    public void DropDragged()
    {
        if (!Dragged) return;
        Note(Loc.T($"Sueltas a {Dragged.Name}", $"Released {Dragged.Name}"));
        Dragged = null;
    }

    void UpdateDowned(Keyboard k)
    {
        if (Dragged && (!IsDowned(Dragged) || !Player.Alive || Player.Resting)) DropDragged();
        if (k != null && Player.InputEnabled && k.fKey.wasPressedThisFrame) ToggleDrag();
        if (Dragged) PullBody();
        TickWaking(Time.deltaTime);
    }

    // The body trails behind like on a rope; if a wall holds it back too far, the grip is lost.
    void PullBody()
    {
        var from = Player.transform.position;
        var at = Dragged.transform.position;
        var off = new Vector3(at.x - from.x, 0, at.z - from.z);
        if (off.magnitude <= OutingTuning.DragDistance) return;
        var to = OnGround(from + off.normalized * OutingTuning.DragDistance);
        Dragged.DragTo(Clamp(to, ArenaPlayer.Radius, at));
        if (FlatDistance(from, Dragged.transform.position) > OutingTuning.InteractRange * 1.5f) DropDragged();
    }

    bool NearCampfire(Vector3 at)
    {
        if (Cave != null)
            return caveProps.Exists(p => p.Room.Kind == DungeonRoomKind.Safe && FlatDistance(p.Position, at) <= OutingTuning.InteractRange);
        return CurrentRoom?.Kind == DungeonRoomKind.Safe && roomProp && FlatDistance(roomProp.transform.position, at) <= OutingTuning.InteractRange;
    }

    void TickWaking(float seconds)
    {
        for (int i = 0; i < Party.Length; i++)
        {
            var c = Party[i];
            if (!IsDowned(c) || !NearCampfire(c.transform.position))
            {
                if (c) waking.Remove(c);
                continue;
            }
            waking.TryGetValue(c, out float spent);
            spent += seconds;
            if (spent < OutingTuning.CampfireWakeSeconds) waking[c] = spent;
            else WakeAtCampfire(c);
        }
    }

    void WakeAtCampfire(ArenaEnemy c)
    {
        waking.Remove(c);
        if (Dragged == c) Dragged = null;
        c.Revive(OutingTuning.ReviveHealthShare, Clamp(c.transform.position, 0.6f), Player.Yaw);
        if (outingCompanions.TryGetValue(c, out var adventurer)) outingFallen.Remove(adventurer); // back on their feet: earns again
        Banner(Loc.T($"{c.Name} despierta", $"{c.Name} wakes up"), 3f);
        Note(Loc.T($"{c.Name} despierta junto a la fogata", $"{c.Name} wakes up by the campfire"));
    }

    // The line under the crosshair about an unconscious companion, or null.
    string DownedPrompt()
    {
        foreach (var pair in waking)
            if (pair.Key)
            {
                int left = Mathf.CeilToInt(OutingTuning.CampfireWakeSeconds - pair.Value);
                string countdown = Loc.T($"{pair.Key.Name} despierta en {left} s", $"{pair.Key.Name} wakes in {left} s");
                return Dragged ? Loc.T($"{countdown} · F para soltar", $"{countdown} · F to drop") : countdown;
            }
        if (Dragged) return Loc.T($"F para soltar a {Dragged.Name}", $"F to drop {Dragged.Name}");
        var body = DownedInReach();
        return body ? Loc.T($"F para arrastrar a {body.Name}", $"F to drag {body.Name}") : null;
    }

    // Test hook: lets the campfire act without waiting in real time.
    public void TickWakingForTest(float seconds) => TickWaking(seconds);
}

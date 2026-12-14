using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The guild building's entrance: two leaves the Boss opens and shuts with E. Shut, whoever walks up opens it, goes through
// and it shuts again behind them (author, 2026-11-29; locking it waits for the online mode).
public partial class GuildBootstrap
{
    public const float HallDoorReach = 2.6f;      // metres from the doorway to use it
    const float HallDoorFlatAngle = 180f;         // opened by the Boss: folded against the outside wall
    const float HallDoorPassAngle = 95f;          // opened by someone passing
    const float HallDoorWalkAngle = 70f;          // from here on a body fits between the leaves
    const float HallDoorShutAngle = 25f;          // under this nobody goes through
    const float HallDoorDegreesPerSecond = 115f;
    const float HallDoorCloseDelay = 0.6f;
    const float HallDoorTriggerOut = 3f, HallDoorTriggerIn = 1.8f, HallDoorTriggerSide = 1.9f;
    const float HallDoorSweep = GuildHall.EntranceLeafWidth + 0.4f; // outside, where a leaf swings
    const float HallDoorLeafGap = 0.03f;          // between a body and a leaf

    float hallDoorAngle = HallDoorFlatAngle, hallDoorBusyUntil;
    bool hallDoorOpening = true;

    public float HallDoorAngle => hallDoorAngle;
    public bool HallDoorShut => hallDoorAngle < HallDoorShutAngle;

    public void ToggleHallDoorForTest() => ToggleHallDoor();

    void ToggleHallDoor()
    {
        guild.HallDoorClosed = !guild.HallDoorClosed;
    }

    // After the hall is built or a save loaded: no swing, no sound.
    void ResetHallDoor()
    {
        hallDoorAngle = guild != null && guild.HallDoorClosed ? 0f : HallDoorFlatAngle;
        hallDoorOpening = hallDoorAngle > 0f;
        hallDoorBusyUntil = 0f;
        GuildHall.SetDoorAngle(hallDoorAngle, HallDoorShut);
    }

    // Inwards positive, sideways from the middle of the doorway.
    static Vector2 DoorPoint(Vector3 world) => new Vector2(world.x - GuildHall.EntranceCenter.x, world.z - GuildHall.EntranceCenter.z);

    bool NearHallDoor()
    {
        if (!player || !BossRole || !hall) return false;
        var p = DoorPoint(player.transform.position);
        float dx = Mathf.Max(0f, Mathf.Abs(p.x) - GuildHall.EntranceLeafWidth);
        return dx * dx + p.y * p.y <= HallDoorReach * HallDoorReach && Facing(GuildHall.EntranceCenter);
    }

    // The last in line for E: everything else in reach goes first.
    bool HallDoorInReach() => NearHallDoor() && !building && !NearGate() && inspectedNpc == null && !(AtCounter && HasCounterRequest) && !AtCounterFacing
        && !AtBossChair && !AtStorage && !AtShopCounter && !AtMissionBoard && !AtClassCrystal && !AtWell && !AtSummoningCircle && !AtCampfire && !AtAlchemyFacing && LookedAtNpc() == null;

    void UpdateHallDoor(Keyboard keyboard)
    {
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame && HallDoorInReach()) ToggleHallDoor();

        // As the town's gate: the collider alone does not stop the player, so the rule does too.
        Vector3 now = player.transform.position;
        float doorZ = GuildHall.EntranceCenter.z;
        if (HallDoorShut && (prevPlayerPos.z > doorZ) != (now.z > doorZ) && Mathf.Abs(now.x - GuildHall.EntranceCenter.x) <= GuildHall.EntranceLeafWidth
            && (now - prevPlayerPos).sqrMagnitude <= MaxStepCrossDistanceSq)
        {
            player.enabled = false; // a CharacterController ignores a transform move while enabled
            player.transform.position = new Vector3(now.x, now.y, doorZ + (prevPlayerPos.z > doorZ ? 0.45f : -1f));
            player.enabled = true;
        }
    }

    // Every frame, menus open or not.
    void TickHallDoor()
    {
        if (!hall || guild == null) return;
        float dt = Time.deltaTime;
        if (SomeoneAtHallDoor()) hallDoorBusyUntil = Time.time + HallDoorCloseDelay;
        float target = !guild.HallDoorClosed ? HallDoorFlatAngle : Time.time < hallDoorBusyUntil ? HallDoorPassAngle : 0f;
        if (Mathf.Approximately(hallDoorAngle, target)) return;

        bool opening = target > hallDoorAngle;
        float next = Mathf.MoveTowards(hallDoorAngle, target, HallDoorDegreesPerSecond * dt);
        // Nobody is run over: an opening leaf nudges them along and waits if they cannot move; a closing one waits.
        if (!ClearHallDoor(next, opening)) return;
        if (opening != hallDoorOpening || (opening && hallDoorAngle <= 0f))
            GameAudio.PlayAt(opening ? Snd.DoorOpen : Snd.DoorClose, GuildHall.EntranceCenter);
        hallDoorOpening = opening;
        hallDoorAngle = next;
        GuildHall.SetDoorAngle(hallDoorAngle, HallDoorShut);
    }

    // The player in adventurer mode by walking up, and whoever stands where the leaves swing while they are open; a walker
    // going through opens it by itself (HallDoorHolds). Not the Boss, who has hands.
    bool SomeoneAtHallDoor()
    {
        foreach (var m in CrowdMember.All)
        {
            if (!m || (BossRole && player && m.gameObject == player.gameObject) || (m.Presence != null && !m.Presence())) continue;
            var p = DoorPoint(m.transform.position);
            if (Mathf.Abs(p.x) > HallDoorTriggerSide || p.y < -HallDoorTriggerOut || p.y > HallDoorTriggerIn) continue;
            bool inTheWay = !HallDoorShut && p.y > -HallDoorSweep && p.y < 0.4f;
            if (inTheWay || (player && m.gameObject == player.gameObject)) return true;
        }
        return false;
    }

    bool ClearHallDoor(float angle, bool opening)
    {
        bool clear = true;
        foreach (var m in CrowdMember.All)
        {
            if (!m || (m.Presence != null && !m.Presence())) continue;
            // The player's controller is wider than his place on the floor, and a leaf's collider would shove it.
            var controller = m.GetComponent<CharacterController>();
            float radius = (controller ? controller.radius + controller.skinWidth : m.Body.Radius) + GuildHall.LeafColliderHalf + HallDoorLeafGap;
            for (int side = -1; side <= 1; side += 2)
            {
                if (!GuildHall.TouchesLeaf(side, angle, m.transform.position, radius, out float ahead, out var away)) continue;
                if (opening ? ahead < 0f : ahead > 0f) continue; // the leaf goes the other way
                if (!opening) return false;
                var to = m.transform.position + away;
                if (!CrowdMember.Free(to.x, to.z, CrowdTuning.ObstacleRadius)) { clear = false; continue; }
                if (controller) controller.Move(away);
                else m.transform.position = to;
            }
        }
        return clear;
    }

    // A walker whose next point is in the doorway or past it opens it when it gets near, and keeps off one still too narrow: outside,
    // clear of the leaves that are swinging towards it.
    public bool HallDoorHolds(Vector3 from, Vector3 to)
    {
        if (!hall) return false;
        Vector2 p = DoorPoint(from), goal = DoorPoint(to);
        if ((p.y > 0f ? goal.y < 0.3f : goal.y > -HallDoorSweep) && Mathf.Abs(p.x) <= HallDoorTriggerSide && p.y >= -HallDoorTriggerOut && p.y <= HallDoorTriggerIn)
            hallDoorBusyUntil = Time.time + HallDoorCloseDelay;
        if (hallDoorAngle >= HallDoorWalkAngle) return false;
        if (Mathf.Abs(p.x) > GuildHall.EntranceLeafWidth + 0.3f) return false;
        return (p.y > -HallDoorSweep - 0.5f && p.y < -HallDoorSweep && goal.y > -HallDoorSweep)
            || (p.y > 0.3f && p.y < 0.9f && goal.y < 0.3f);
    }
}

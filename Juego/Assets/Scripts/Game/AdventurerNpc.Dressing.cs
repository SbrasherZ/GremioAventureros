using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Putting the armour on once a mission or an outing is accepted (author, 2026-12-28): in the hall, piece by piece from the feet
// up, or at home for whoever has a finished house. It runs over the state the outing already set, whose own walk starts after.
public partial class AdventurerNpc
{
    enum Change { None, Walking, Dressing, WalkingBack }

    static readonly GearSlot[][] DressOrder =
    {
        new[] { GearSlot.Legs, GearSlot.Feet }, new[] { GearSlot.Chest, GearSlot.Hands }, new[] { GearSlot.Head },
    };
    public const float DressStepSeconds = 1.1f; // each group of pieces, in the hall
    const float DressDoneSeconds = 0.5f;        // a moment more, all of it on
    public const float DressHomeSeconds = 6f;   // behind the house's door
    const float ChangeSlack = 1.5f;             // of the time it should take: past it, it dresses where it stands

    Change change;
    System.Action afterChange;
    readonly List<Vector3> changeWay = new List<Vector3>(); // the waypoints of the walk under way
    int changeAt, changeEntrance;   // the one it heads to, and the one at the hall's door (-1: the walk stays inside)
    bool changeAtHome, readied;     // readied: dressed for the outing it is about to leave on
    int piecesOn, dressedPieces;    // groups of DressOrder worn now, and on the figure
    float changeWait, changeLeft;
    List<Vector3> streetBack;       // stopped in town: its way back to the hall's door

    public bool ChangingClothes => change != Change.None;
    public float ChangeSeconds => ChangingClothes ? changeLeft : 0f; // the longest it may still take

    // Approved in a group: into the armour first, then to the square with the others.
    public void DressThenWaitAtSquare(Vector3 center, float baseAngle)
    {
        int plotId = state == State.Strolling ? strollActivePlotId : lastRecruitPlotId;
        WaitAtSquare(center, baseAngle);
        ChangeFirst(() => WaitAtSquare(center, baseAngle), plotId);
    }

    void ChangeFirst(System.Action then, int plotId = -1)
    {
        if (PlayerAvatar || readied || dressedInArmour || !System.Array.Exists(Data.Armour, HasArmourModel))
        {
            readied = true;
            return; // the caller already set it walking
        }
        afterChange = then;
        piecesOn = 0;
        changeWay.Clear();
        changeEntrance = -1;
        var home = guild != null ? guild.HouseRoute(Data) : null;
        changeAtHome = home != null;
        bool outside = GuildHall.NodeAt(transform.position) == GuildPlan.Outside;
        if (outside && guild != null) changeWay.AddRange(guild.StrollReturnToEntrance(transform.position, plotId));
        else if (changeAtHome) changeWay.AddRange(GuildHall.Route(transform.position, GuildHall.EntranceOutside));
        if (outside || changeAtHome)
        {
            if (changeWay.Count == 0 || FlatDistance(changeWay[changeWay.Count - 1], GuildHall.EntranceOutside) > 0.05f) changeWay.Add(GuildHall.EntranceOutside);
            changeEntrance = changeWay.Count - 1;
        }
        if (changeAtHome) changeWay.AddRange(home.GetRange(1, home.Count - 1));
        else
        {
            var spot = GuildHall.RandomReceptionSpot();
            changeWay.AddRange(GuildHall.Route(outside ? GuildHall.EntranceOutside : transform.position, spot));
            changeWay.Add(spot);
        }
        changeAt = 0;
        change = Change.Walking;
        float walk = WalkSeconds(ChangeMetresLeft());
        changeLeft = ChangeSlack * (changeAtHome ? 2f * walk + DressHomeSeconds : walk + DressOrder.Length * DressStepSeconds + DressDoneSeconds) + DressHomeSeconds;
    }

    float ChangeMetresLeft()
    {
        float total = 0f;
        var from = transform.position;
        for (int i = changeAt; i < changeWay.Count; from = changeWay[i++]) total += FlatDistance(from, changeWay[i]);
        return total;
    }

    void StepChange()
    {
        changeLeft -= Time.deltaTime;
        if (change == Change.Dressing) { StepDressing(); return; }
        if (changeLeft <= 0f) // held up on the way
        {
            if (change == Change.WalkingBack) FinishChange();
            else { changeAtHome = false; StartDressing(); }
            return;
        }
        if (!StepTo(changeWay[changeAt], ChangeMetresLeft() > PartyBriskStopMetres ? GearTrot : Speed, changeAt == changeWay.Count - 1)) return;
        InTown = GuildHall.NodeAt(transform.position) == GuildPlan.Outside;
        if (++changeAt < changeWay.Count) return;
        changeAt--;
        if (change == Change.WalkingBack) FinishChange();
        else StartDressing();
    }

    void StartDressing()
    {
        change = Change.Dressing;
        changeWait = changeAtHome ? DressHomeSeconds : DressStepSeconds;
        changeLeft = Mathf.Max(changeLeft, DressHomeSeconds); // the groups wait for it while it dresses
        if (changeAtHome) SetShown(false);
        else SkipEmptyPieces();
    }

    void StepDressing()
    {
        if ((changeWait -= Time.deltaTime) > 0f) return;
        if (changeAtHome)
        {
            piecesOn = DressOrder.Length;
            SetShown(true);
            changeWay.Reverse(0, changeWay.Count);
            changeWay.RemoveRange(changeWay.Count - changeEntrance, changeEntrance); // no further than the hall's door
            changeEntrance = changeWay.Count - 1;
            changeAt = 0;
            change = Change.WalkingBack;
            changeLeft = ChangeSlack * WalkSeconds(ChangeMetresLeft()) + DressHomeSeconds;
            return;
        }
        if (piecesOn == DressOrder.Length) { FinishChange(); return; }
        piecesOn++;
        SkipEmptyPieces();
        changeWait = piecesOn == DressOrder.Length ? DressDoneSeconds : DressStepSeconds;
    }

    void SkipEmptyPieces()
    {
        while (piecesOn < DressOrder.Length && !System.Array.Exists(DressOrder[piecesOn], s => HasArmourModel(Data.Armour[(int)s]))) piecesOn++;
    }

    void FinishChange()
    {
        var then = afterChange;
        change = Change.None;
        afterChange = null;
        readied = true;
        then?.Invoke();
    }

    // Called off or cut short: it stands where it was, and AlongTheStreets takes it out of the town's streets.
    void StopChange()
    {
        streetBack = null;
        if (change == Change.None) return;
        if (InTown && changeEntrance >= 0)
        {
            streetBack = new List<Vector3>();
            for (int i = changeAt; i <= changeEntrance; i++) streetBack.Add(changeWay[i]);
            for (int i = changeAt - 1; i >= changeEntrance; i--) streetBack.Add(changeWay[i]);
        }
        if (change == Change.Dressing && changeAtHome) SetShown(true);
        change = Change.None;
        afterChange = null;
    }

    void AlongTheStreets()
    {
        if (streetBack == null) return;
        var rest = route.ToArray();
        route.Clear();
        foreach (var p in streetBack) route.Enqueue(p);
        route.Enqueue(target);
        foreach (var p in rest) route.Enqueue(p);
        target = route.Dequeue();
        streetBack = null;
    }

    GearItem[] ArmourSoFar(int groups)
    {
        var worn = new GearItem[Data.Armour.Length];
        for (int g = 0; g < groups; g++)
            foreach (var slot in DressOrder[g]) worn[(int)slot] = Data.Armour[(int)slot];
        return worn;
    }

    // The hands go to the piece being put on.
    void ReachForPiece() =>
        figure.Dressing = change == Change.Dressing && !changeAtHome && piecesOn < DressOrder.Length ? piecesOn : -1;
}

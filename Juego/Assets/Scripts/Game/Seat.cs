using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A place to sit, left by FurnitureKit.Seat: at the seat's top where the sitter's back rests (the back, or the seat's rear edge),
/// facing the way the sitter faces. A chair at a table slides out from it (Chair) before one sits and back in once seated.
/// </summary>
public sealed class Seat : MonoBehaviour
{
    public static readonly List<Seat> All = new List<Seat>();

    public Transform Chair;   // the chair that slides out from its table; null: the seat stays put
    public Object Occupant;   // who sits or is sitting down here; null: free

    // How far (0..1 of SeatTuning.ChairPull) the chair stays out with someone on it: a seat without a back leaves the rear at its
    // edge, so the feet reach under a table or bar unless the bench or stool stays out (measured 2026-12-07).
    public float SeatedOut => !Chair ? 0f : Chair.name == StoolPiece ? SeatTuning.StoolSeatedOut / SeatTuning.ChairPull
        : Chair.name == BenchPiece ? SeatTuning.BenchSeatedOut / SeatTuning.ChairPull : 0f;
    public const string StoolPiece = "Taburete", BenchPiece = "Banco"; // FurnitureKit.BeginPiece names

    // Free, and its chair or bench may slide: nobody sits on another seat of it.
    public bool Free => !Occupant && (!Chair || !All.Exists(o => o != this && o.Chair == Chair && o.Occupant));

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    // Where a body's feet origin goes and which way it faces to sit here with the chair takes (FigureClips.Sit(chair: true)).
    public (Vector3 at, float yaw) BodyPose(bool female, float scale) =>
        (transform.position + transform.forward * (SeatTuning.BackToBody * scale) + Vector3.down * ((female ? SeatTuning.RearFemale : SeatTuning.RearMale) * scale),
         transform.eulerAngles.y);
}

// Measured 2026-12-07 on the bare bodies at scale 1 with UAL_Sitting_Idle_Loop (kit-animaciones, Bitácora 75).
public static class SeatTuning
{
    public const float RearFemale = 0.461f;  // m above the feet: the lowest point of the rear, seated
    public const float RearMale = 0.499f;
    public const float BackToBody = 0.38f;   // m from the seat's back to the feet origin: the rear stops 1 cm short of the back
    public const float ChairPull = 0.35f;    // m a chair slides out from its table: standing in front of it clears the table
    public const float ChairSlideTime = 0.35f; // s
    public const float StoolSeatedOut = 0.35f; // m a bar stool stays out, seated: the feet clear the bar (0.31 m needed at most)
    public const float BenchSeatedOut = 0.24f; // m a table's bench stays out, seated: the feet clear the table's feet (0.21 m at most)
    public const float WalkSpeed = 1.2f;     // m/s from where one stood to the seat and back
    public const float Reach = 1.6f;         // m from the player to a seat to sit on it
    public const float LookAngle = 35f;      // degrees off the look a seat may be
    public const float LookYaw = 110f;       // degrees one may look round, seated, from the seat's facing
    public const float PathCheckHeight = 0.3f; // m above the floor the way to a seat is checked: legs of tables and desks
}

// Everything the simulator supposes because Core does not say it (the arena and the walking live in Game). Each one is listed in
// LEEME.md; the ones marked (S) are moved by the sensitivity check.
static class Assumptions
{
    // ---- Fights ----
    public static double MeleeHit = 0.80;          // (S) share of melee blows that land on somebody who moves and dodges
    public static double RangedHit = 0.75;         // (S) the same for arrows and spells
    public static double ShieldBlock = 0.30;       // (S) share of the blows that would land and a shield stops whole
    public static double StartDistance = 10;       // (S) metres between them when the fight starts
    public const double CloseSpeed = 4.5;          // metres per second a melee fighter gains on someone who backs away
    public static double Interrupt = 0.25;         // (S) chance that a blow taken in melee range breaks the shot or spell in progress
    public static double Backstab = 0.10;          // (S) share of blows that come from behind; a Thief gets ThiefBackstab
    public const double ThiefBackstab = 0.25;
    public static int ArmourTier = 1;              // (S) metal of both sets of armour (iron), each class with the set its hands imply (Loadout)
    public const double DrawPause = 0.2;           // seconds between loosing an arrow and drawing the next
    public const double StaminaRest = 0.5;         // share of the stamina recovered before swinging again once it runs out
    public const double HealBelow = 0.6;           // a healer heals itself under this share of its health
    public const double FightLimit = 180;          // seconds; whoever has the larger share of health wins then

    // The game gives a companion's weapon no weight (0). The report also tries 0.5: damage × (weapon / reference weapon)^0.5.
    public static double CompanionWeaponPower = 0;

    // ---- Guild ----
    public const double TickHours = 0.25;          // step of the simulation, in game hours
    public static double TurnaroundHours = 1.0;    // (S) walk back, rest in the hall and choose again between two missions
    public const double PartyFormHours = 1.0;      // a group looks for members this long at most (RecruitMaxSeconds, 90 s)
    public const double RecruitChance = 0.7;       // a free adventurer who is asked says yes
    public const double BossServeSeconds = 20;     // real seconds the Boss takes to answer one request at the counter
    public const double StrollShare = 0.35;        // free time that goes to strolls, the square and the like before going to the board
    public const double StrollHours = 1.5;
    public const double ChatsPerDay = 2;           // conversations each one has a day, with somebody at random
    public const int WheatPerHead = 7, WheatOrderMax = 100; // units a careful Boss orders every day (each eats 2.4 loaves of 3)
    public const int TillReserve = 300;            // copper a Boss who builds always leaves in the till
    public const int BusinessPlots = 4;            // plots a Boss sets apart for shops (LongGameTests does the same)
}

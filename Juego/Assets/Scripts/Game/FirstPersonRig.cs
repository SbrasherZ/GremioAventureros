using AdventurersGuild.Core;
using UnityEngine;

// The player's arms in first person, holding the loadout's real generated weapon models, posed by code every frame.
// A pose is a hand position in camera space (x right, y up, z forward, metres) plus two directions: Blade (where the held
// weapon points, its y; kept exact) and Edge (where its cutting edge and the knuckles face). A swing is three keys: wound up,
// the moment of the blow, the follow-through; the blow lands exactly at the middle key.
// The forearm is drawn from a fixed point below the screen corner to the hand, so the arms always come from the bottom.
public sealed partial class FirstPersonRig : MonoBehaviour
{
    struct Pose
    {
        public Vector3 Pos, Blade, Edge;
        public Pose(Vector3 pos, Vector3 blade, Vector3 edge) { Pos = pos; Blade = blade.normalized; Edge = edge.normalized; }
        public Quaternion Rotation
        {
            get
            {
                var e = Vector3.ProjectOnPlane(Edge, Blade);
                if (e.sqrMagnitude < 1e-6f) e = Vector3.ProjectOnPlane(Vector3.forward, Blade);
                return Quaternion.LookRotation(e, Blade);
            }
        }
        public Pose Mirrored => new Pose(new Vector3(-Pos.x, Pos.y, Pos.z), new Vector3(-Blade.x, Blade.y, Blade.z), new Vector3(-Edge.x, Edge.y, Edge.z));
        public static Pose Lerp(Pose a, Pose b, float t) =>
            new Pose(Vector3.Lerp(a.Pos, b.Pos, t), Vector3.Slerp(a.Blade, b.Blade, t), Vector3.Slerp(a.Edge, b.Edge, t));
        public Pose Shifted(Vector3 by) => new Pose(Pos + by, Blade, Edge);
    }

    struct Swing
    {
        public Pose Wind, Hit, Follow;
        public Swing(Pose wind, Pose hit, Pose follow) { Wind = wind; Hit = hit; Follow = follow; }
        public Swing Mirrored => new Swing(Wind.Mirrored, Hit.Mirrored, Follow.Mirrored);
    }

    static Pose P(float x, float y, float z, Vector3 blade, Vector3 edge) => new Pose(new Vector3(x, y, z), blade, edge);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static readonly Swing[] Light =
    {
        // 0: a forehand cut from over the right shoulder, down and across to the left.
        new Swing(P(0.3f, 0.06f, 0.34f, V(0.5f, 0.8f, -0.3f), V(-0.6f, 0.3f, 0.7f)),
                  P(0.04f, -0.13f, 0.55f, V(-0.62f, 0.3f, 0.72f), V(-0.6f, -0.5f, -0.3f)),
                  P(-0.3f, -0.32f, 0.4f, V(-0.8f, -0.35f, -0.2f), V(-0.2f, -1f, 0.2f))),
        // 1: a backhand from the left hip, rising to the right.
        new Swing(P(-0.2f, -0.3f, 0.4f, V(-0.85f, 0.15f, -0.2f), V(0.6f, 0.4f, 0.6f)),
                  P(0.06f, -0.1f, 0.56f, V(0.6f, 0.4f, 0.7f), V(0.7f, 0.5f, -0.4f)),
                  P(0.32f, 0.06f, 0.38f, V(0.6f, 0.75f, -0.3f), V(0.2f, 1f, 0.2f))),
        // 2: the finisher, from high overhead straight down a little right of the centre.
        new Swing(P(0.16f, 0.1f, 0.3f, V(0.05f, 0.75f, -0.65f), V(0, 0.65f, 0.75f)),
                  P(0.12f, -0.06f, 0.6f, V(-0.12f, 0.15f, 1f), V(0, -1f, 0.1f)),
                  P(0.08f, -0.38f, 0.45f, V(-0.1f, -0.8f, 0.55f), V(0, -0.55f, -0.8f))),
    };
    // The heavy: raised high over the right shoulder (where the charge holds it), then a long diagonal blow down to the left.
    static readonly Swing Heavy = new Swing(P(0.24f, -0.06f, 0.4f, V(0.2f, 0.93f, -0.3f), V(-0.5f, 0.2f, 0.8f)),
                  P(0.02f, -0.14f, 0.6f, V(-0.55f, 0.1f, 0.83f), V(-0.55f, -0.8f, -0.1f)),
                  P(-0.3f, -0.38f, 0.4f, V(-0.65f, -0.6f, -0.1f), V(-0.2f, -1f, 0.3f)));
    // The heavy by the side it comes from (ArenaPlayer.HeavyArc): from the left, the same blow mirrored (the weapon held over
    // the left shoulder); overhead, raised high above the head and brought straight down; a thrust keeps the plain heavy.
    static readonly Swing HeavyLeft = Heavy.Mirrored;
    static readonly Swing HeavyOverhead = new Swing(P(0.14f, 0.2f, 0.24f, V(0.05f, 0.6f, -0.8f), V(0, 0.8f, 0.6f)), Light[2].Hit, Light[2].Follow);
    static Swing HeavyFrom(HeavyArc a) => a == HeavyArc.Left ? HeavyLeft : a == HeavyArc.Overhead ? HeavyOverhead : Heavy;

    // One-handed ready guard (KCD / Mordhau / Skyrim style): lower-right, blade upright-forward-inward so the wrist flows straight
    // with ~25° handshake slant and the whole hand, pommel and wrapped fingers read clearly in view.
    static readonly Pose RestMain = P(0.26f, -0.34f, 0.52f, V(-0.22f, 0.93f, 0.29f), V(-0.34f, -0.22f, 0.91f));
    // Two-handed ready guard (greatsword, katana, warhammer, greataxe): upright-forward and slightly inward (Pflug / Vom Tag)
    // so both hands and a warhammer/greataxe head sit cleanly inside the view with straight wrists and an unobstructed crosshair.
    static readonly Pose RestTwoHand = P(0.19f, -0.17f, 0.63f, V(-0.16f, 0.93f, 0.34f), V(-0.40f, -0.20f, 0.89f));
    static readonly Pose RestShield = P(-0.46f, -0.42f, 0.55f, V(0.05f, 1, 0.05f), V(0.4f, 0, 0.92f));
    static readonly Pose BlockShield = P(-0.15f, -0.32f, 0.56f, V(0, 1, 0.05f), V(1, 0, 0.15f));
    static readonly Pose BlockWeapon = P(0.22f, -0.12f, 0.44f, V(-1, 0.25f, 0.1f), V(0, 0.7f, 0.7f));
    // A staff in both hands guards with its head to the right: the left hand, lower on the shaft, stays at the left.
    static readonly Pose BlockStaff = P(0.22f, -0.12f, 0.44f, V(1, 0.25f, 0.1f), V(0, 0.7f, 0.7f));
    static readonly Pose RestBow = P(-0.26f, -0.32f, 0.55f, V(0.45f, 0.85f, 0.2f), V(0.1f, 0, 1));
    static readonly Pose DrawBow = P(-0.07f, -0.08f, 0.6f, V(0.12f, 1, 0.05f), V(0, 0, 1));
    static readonly Pose DrawHand = P(0.04f, -0.08f, 0.2f, V(0, 1, 0), V(-0.3f, 0, 1));
    static readonly Pose RestStaff = P(0.26f, -0.38f, 0.5f, V(0.05f, 1, 0.3f), V(0, -0.3f, 1));
    static readonly Pose ThrustStaff = P(0.12f, -0.22f, 0.58f, V(-0.1f, 0.55f, 1), V(0, -1, 0.5f));
    static readonly Pose RaiseStaff = P(0.2f, -0.02f, 0.38f, V(-0.15f, 1, -0.2f), V(0, 0.3f, 1));
    // A one-handed focus (wand, grimoire) is held higher than a staff; the other hand holds an orb up, palm under it.
    static readonly Vector3 OneHandLift = new Vector3(-0.02f, 0.1f, 0);
    static readonly Pose RestFocus = P(-0.22f, -0.3f, 0.5f, V(0.12f, 1, 0.1f), V(0.2f, 0, 1));
    static readonly Pose RaiseFocus = P(-0.16f, -0.2f, 0.52f, V(0.05f, 1, 0.15f), V(0.2f, 0, 1));
    // Crossbows levelled from the hip: the bolt forward, the rail (and a magazine) up. Hold() turns a model's z to the fist's x,
    // so an Edge to the left puts the model's -z (its rail) up.
    static readonly Pose RestCrossbow = P(0.17f, -0.25f, 0.34f, V(-0.1f, 0.06f, 1), V(-1, 0, 0));
    static readonly Pose AimCrossbow = P(0.08f, -0.19f, 0.3f, V(-0.03f, 0.03f, 1), V(-1, 0, 0));
    static readonly Pose ReloadCrossbow = P(0.19f, -0.36f, 0.4f, V(-0.35f, -0.25f, 1), V(-1, -0.4f, -0.3f));
    // A crossbow raises no guard (Loadout.CanGuard): the right button shoulders it and aims down it, as a rifle in a shooter. Keyed
    // where the eye sees it, for any arms: the bolt under the eye and along the look (parallel to it, so it runs to the crosshair),
    // the top of the weapon (its rail, or the magazine on it) just under the crosshair, the stock back to the cheek and shoulder.
    const float AdsAhead = 0.26f;          // m ahead of the eye: the trigger hand (the stock reaches back past the eye to the shoulder)
    const float AdsSightBelowEye = 0.012f; // m between the eye line and the top of the weapon
    const float AdsSupportAhead = 0.12f;   // m ahead of the trigger hand: the other hand under the fore-end, pulling it into the shoulder
    static readonly Vector3 AdsSupportUnder = new Vector3(-0.05f, -0.04f, 0); // m: that hand to the left of and under the stock, where its fingers show
    static readonly Vector3 AdsBlade = V(0, 0, 1), AdsEdge = V(-1, 0, 0); // the bolt along the look; the rail straight up, no cant
    static readonly Vector3 FocusEdge = V(-1, 0, 0.25f); // a grimoire's cover (its -z) toward the eye
    // A grimoire is cradled as a hymnal or a preacher's bible (author, 2026-12-09: «el libro se agarra en el medio donde se va a
    // abrir y mirando hacia arriba»; held upright like a tablet, by its bottom edge, was wrong): the palm under the middle of the
    // spine, the spine running away from the eye, the fore-edge up and leaning toward the eye; the thumb up one cover and the
    // fingers up the other (AdventurerFigure.CradleBook). Casting, it opens: the halves fall to the sides and the hand stays under
    // the spine. Keyed where the eye sees it, for any arms; it follows the wand's cast motions only by a share, and in the guard
    // comes up before the chest. References: kit-combate/referencias_primera_persona.md.
    // The pose of a book is its hand's: Blade the knuckles' line (to the thumb's side), Edge where the fingers point; the spine
    // lies across the palm on the diagonal between them, from the heel of the hand to the root of the forefinger, as a held stick does.
    static readonly Vector3 BookRead = new Vector3(0.14f, -0.2f, 0.4f); // m from the eye: the palm under the spine, in the bottom third of the view, right of the middle (at z 0.44 the arm fell 4 cm short)
    static readonly Vector3 BookSpine = V(-0.15f, 0.7f, 1f); // the spine from its foot to its head: away from the eye and rising (~35 deg), as a hymnal is read; at 0.3 up the open pages were seen edge-on
    const float BookPalmDiagonal = 65f;    // degrees from the knuckles' line to the spine, toward the fingers (at 45 the forearm ran under the near page and showed through it, open)
    const float BookTiltClosed = -15f;     // degrees the fore-edge leans from straight up toward the eye, closed: away, so the cover with the fingers on it shows (at +30 the fore-edge was a slab)
    const float BookTiltOpen = 90f;        // the same open: as far as the eye's own way, so the pages face it
    const float BookLeafOpen = 82f;        // degrees each half turns from closed when open (a shallow V; at 70 it read as an edge)
    const float BookLength = 0.22f;        // m: the longest book in first person; a bigger one is drawn smaller (0.34 filled the lower right)
    const float BookOpenTime = 0.25f;      // s to open or close
    const float BookFollow = 0.35f;        // of a wand's cast motion that the hand with the book makes
    static readonly Vector3 BookWardAt = new Vector3(0.12f, -0.14f, 0.38f), BookWardSpine = V(-0.2f, 0.5f, 1f); // the guard: raised before the chest, the head up (at 0.8 up it showed its fore-edge like a plank)
    // The book in the right hand's frame (y the knuckles' line, z the fingers, -x the palm): its spine (y) on the diagonal,
    // its fore-edge (x) out of the palm, its back cover (+z) on the thumb's side.
    static readonly Quaternion BookInPalm = Quaternion.LookRotation(
        V(0, Mathf.Sin(BookPalmDiagonal * Mathf.Deg2Rad), -Mathf.Cos(BookPalmDiagonal * Mathf.Deg2Rad)),
        V(0, Mathf.Cos(BookPalmDiagonal * Mathf.Deg2Rad), Mathf.Sin(BookPalmDiagonal * Mathf.Deg2Rad)));
    static readonly Vector3[] Elbow = { new Vector3(0.42f, -0.72f, 0.05f), new Vector3(-0.42f, -0.72f, 0.05f) };

    // ---------- The light combo by weapon family ----------

    // One-handed swords, sabres and katanas keep Light. A weapon pointing forward shows its flat with PointEdge.
    static readonly Vector3 PointEdge = V(-0.3f, -1, 0);
    // Spear and rapier: a level thrust from the hip, one down from the shoulder, a long rising lunge.
    static readonly Swing[] ThrustCombo =
    {
        new Swing(P(0.26f, -0.2f, 0.24f, V(-0.05f, 0.08f, 1), PointEdge),
                  P(0.1f, -0.14f, 0.74f, V(-0.08f, 0.02f, 1), PointEdge),
                  P(0.12f, -0.16f, 0.66f, V(-0.05f, 0.05f, 1), PointEdge)),
        new Swing(P(0.28f, 0.02f, 0.22f, V(-0.1f, -0.12f, 1), PointEdge),
                  P(0.08f, -0.06f, 0.74f, V(-0.1f, -0.2f, 1), PointEdge),
                  P(0.1f, -0.1f, 0.64f, V(-0.08f, -0.15f, 1), PointEdge)),
        new Swing(P(0.22f, -0.32f, 0.2f, V(0, 0.25f, 1), PointEdge),
                  P(0.04f, -0.16f, 0.8f, V(-0.05f, 0.12f, 1), PointEdge),
                  P(0.06f, -0.18f, 0.7f, V(-0.03f, 0.15f, 1), PointEdge)),
    };
    // Dagger, held as every one-handed blade (hammer grip, the blade out over the thumb): a stab down from the shoulder, a
    // backhand cut, a straight jab. The reversed grip it had turned the whole fist thumb-down, a wrist no one has, and the dagger
    // flipped in the hand between the rest and every blow (FALLOS 2026-12-07 #10). After ThrustCombo: built from it.
    static readonly Swing[] DaggerCombo = { ThrustCombo[1], Light[1], ThrustCombo[0] };
    // Its guard: low and forward with the point up at the foe, not a sword's blade across the face.
    static readonly Pose BlockDagger = P(0.16f, -0.2f, 0.48f, V(-0.25f, 0.6f, 0.76f), V(-0.2f, -0.8f, 0.5f));
    // Mace, axe and hammer: chops, from over the right shoulder, from over the left, and straight down the middle.
    static readonly Swing[] ChopCombo =
    {
        new Swing(P(0.26f, 0.14f, 0.3f, V(0.2f, 0.8f, -0.55f), V(0, 0.6f, 0.8f)),
                  P(0.14f, -0.08f, 0.6f, V(-0.1f, 0.1f, 1), V(0, -1, 0.1f)),
                  P(0.08f, -0.4f, 0.46f, V(-0.1f, -0.8f, 0.55f), V(0, -0.55f, -0.8f))),
        new Swing(P(-0.08f, 0.14f, 0.32f, V(-0.5f, 0.75f, -0.4f), V(0.5f, 0.4f, 0.7f)),
                  P(0.06f, -0.08f, 0.6f, V(0.3f, 0.1f, 0.95f), V(0.3f, -0.95f, 0)),
                  P(0.28f, -0.38f, 0.44f, V(0.45f, -0.75f, 0.45f), V(0.2f, -0.6f, -0.75f))),
        Light[2],
    };
    // Gauntlets: jab, cross, hook. Keyed for the right fist; the left one throws the jab and the hook mirrored.
    static readonly Swing[] FistCombo =
    {
        new Swing(P(0.2f, -0.2f, 0.36f, V(0.1f, 1, 0.1f), V(0, 0, 1)),
                  P(0.06f, -0.1f, 0.74f, V(-0.2f, 0.95f, 0.2f), V(0, 0, 1)),
                  P(0.12f, -0.14f, 0.6f, V(-0.1f, 1, 0.15f), V(0, 0, 1))),
        new Swing(P(0.3f, -0.16f, 0.26f, V(0.3f, 0.9f, 0), V(0.2f, 0, 1)),
                  P(-0.02f, -0.08f, 0.78f, V(-0.5f, 0.8f, 0.2f), V(-0.1f, 0, 1)),
                  P(-0.06f, -0.14f, 0.62f, V(-0.5f, 0.8f, 0.1f), V(-0.1f, 0, 1))),
        new Swing(P(0.42f, -0.14f, 0.36f, V(0.2f, 0.9f, -0.2f), V(-0.6f, 0, 0.8f)),
                  P(0f, -0.1f, 0.56f, V(-0.3f, 0.9f, 0.1f), V(-1, 0, 0.2f)),
                  P(-0.22f, -0.14f, 0.44f, V(-0.4f, 0.85f, -0.1f), V(-0.9f, 0, -0.3f))),
    };
    // Two-handed blades: a wide level arc from the right, the same back from the left, then down the middle.
    static readonly Swing GreatWide = new Swing(P(0.42f, -0.04f, 0.3f, V(0.9f, 0.35f, -0.25f), V(-0.3f, 0.2f, 0.9f)),
                  P(0.02f, -0.14f, 0.6f, V(-0.5f, 0.12f, 0.86f), V(-0.8f, -0.3f, -0.4f)),
                  P(-0.38f, -0.24f, 0.36f, V(-0.95f, -0.1f, -0.25f), V(-0.2f, -0.9f, 0.3f)));
    static readonly Swing[] GreatCombo = { GreatWide, GreatWide.Mirrored, Light[2] };
    // Skills' own motions: the weapon tucked back and the arm barging across (a charge), the shield punched out, a throw.
    static readonly Swing Barge = new Swing(P(0.36f, -0.28f, 0.3f, V(0.4f, 0.6f, -0.7f), V(-0.5f, -0.5f, 0.7f)),
                  P(0.1f, -0.2f, 0.5f, V(-0.7f, 0.6f, 0.3f), V(-0.3f, -0.3f, 0.9f)),
                  P(0f, -0.26f, 0.46f, V(-0.8f, 0.5f, 0.1f), V(-0.2f, -0.5f, 0.85f)));
    static readonly Swing ShieldPunch = new Swing(BlockShield, BlockShield.Shifted(V(0.08f, 0.06f, 0.2f)), BlockShield.Shifted(V(0.05f, 0.02f, 0.1f)));
    static readonly Swing Throw = new Swing(P(0.3f, 0.1f, 0.26f, V(0.1f, 0.7f, -0.7f), V(0, 0.7f, 0.7f)),
                  P(0.12f, 0f, 0.68f, V(-0.05f, 0.2f, 1), V(0, -1, 0.2f)),
                  P(0.08f, -0.3f, 0.5f, V(-0.1f, -0.6f, 0.8f), V(0, -0.8f, -0.6f)));

    // Both hands on one grip: every two-handed weapon but a pair of gauntlets, one on each fist.
    bool SharedGrip => loadout.IsTwoHanded && loadout.MainProfile.Family != WeaponFamily.Gauntlets;

    static Swing[] ComboOf(Loadout l) => l.MainProfile.Family switch
    {
        WeaponFamily.Dagger => DaggerCombo,
        WeaponFamily.Spear or WeaponFamily.Rapier => ThrustCombo,
        WeaponFamily.Mace or WeaponFamily.Axe => ChopCombo,
        WeaponFamily.Gauntlets => FistCombo,
        _ => l.IsTwoHanded && l.MainProfile.Family is WeaponFamily.Sword or WeaponFamily.Katana ? GreatCombo : Light,
    };

    // A skill's own swing where its recipe asks for one, else null (the weapon's combo, alternating). step: which of its hits.
    static Swing? SkillSwing(string id, int step, bool dual) => id switch
    {
        "wide_slash" or "low_sweep" => GreatWide,
        "steel_whirl" => step % 2 == 0 || dual ? GreatWide : GreatWide.Mirrored, // two weapons: the off hand mirrors it by itself
        "double_stab" => ThrustCombo[step % 2],
        "knuckle_burst" => FistCombo[step % 2],
        "rift_palm" => FistCombo[1],
        "shoulder_charge" or "shield_slam" => Barge,
        "iron_stomp" => Light[2],
        "advantage_leap" => DaggerCombo[1],
        "thrown_dagger" => Throw,
        _ => (Swing?)null,
    };

    static Swing? HeavySkillSwing(string id) => id switch
    {
        "ambush" => DaggerCombo[0],
        "fist_path" => FistCombo[1],
        _ => (Swing?)null,
    };

    // Which of a cast's swings is playing, from 0. SkillCast shows only its clock, so this undoes
    // FirstHit = hitAt × swing + prep and Length = prep + Hits × swing.
    static int CastSwing(SkillCast c, float hitAt)
    {
        if (c.Hits <= 1) return 0;
        float swing = (c.Length - c.FirstHit) / (c.Hits - hitAt);
        float prep = c.Length - c.Hits * swing;
        return Mathf.Clamp(Mathf.FloorToInt((c.Time - prep) / swing), 0, c.Hits - 1);
    }

    ArenaPlayer player;
    Loadout loadout;
    readonly Transform[] hands = new Transform[2], forearms = new Transform[2], held = new Transform[2];
    readonly Vector3[] tipLocal = new Vector3[2];
    readonly Weapon[] heldWeapon = new Weapon[2];
    CombatStar glint;
    int chimed; // the charge level last heard
    BowString bowString; // of the bow in the left hand
    float sightRise;     // m from the main hand's grip up to the top of what it holds (a crossbow's rail or magazine)
    (Transform front, Transform back, Transform strap, Transform spine, System.Collections.Generic.List<Transform> ribbons) leaves; // a held grimoire's halves (WeaponModel.GrimoireLeaves)
    float bookOpen;      // 0 closed .. 1 open
    float eyeKeyed;      // 0..1, set by Compute: how much of the pose is keyed where the eye sees it (Near leaves that share alone)
    Vector3 lag, bob;
    float bobPhase, jolt;

    public static FirstPersonRig Create(Transform camera, ArenaPlayer player)
    {
        var go = new GameObject("Brazos");
        go.transform.SetParent(camera, false);
        var rig = go.AddComponent<FirstPersonRig>();
        rig.player = player;
        for (int i = 0; i < 2; i++)
        {
            rig.forearms[i] = Forearm(go.transform, i).transform;
            rig.hands[i] = Fist(go.transform, i).transform;
        }
        rig.glint = CombatStar.Create(go.transform);
        return rig;
    }

    // The Boss's own body (FirstPersonBody) takes the hands' place: the sleeves and fists are hidden, the held weapons stay.
    public Transform Hand(int i) => hands[i];
    bool armsVisible = true;
    bool heldVisible = true;
    public bool ArmsVisible
    {
        get => armsVisible;
        set { if (armsVisible == value) return; armsVisible = value; ApplyArmsVisible(); }
    }
    public bool HeldVisible
    {
        get => heldVisible;
        set { if (heldVisible == value) return; heldVisible = value; ApplyArmsVisible(); }
    }

    void ApplyArmsVisible()
    {
        for (int i = 0; i < 2; i++)
        {
            foreach (var r in forearms[i].GetComponentsInChildren<Renderer>(true)) r.enabled = armsVisible;
            foreach (var r in hands[i].GetComponentsInChildren<Renderer>(true))
            {
                bool isHeld = held[i] && r.transform.IsChildOf(held[i]);
                r.enabled = isHeld ? heldVisible : armsVisible;
            }
        }
    }

    // Where a projectile leaves from: the arrow on the string, or the staff's head.
    public Vector3 Muzzle => loadout != null && loadout.MainProfile.Family == WeaponFamily.Bow ? hands[1].position + transform.forward * 0.05f : TipWorld(0);

    public Vector3 TipWorld(int hand) => held[hand] ? held[hand].TransformPoint(tipLocal[hand]) : hands[hand].position;

    public void Equip(Loadout l)
    {
        loadout = l;
        for (int i = 0; i < 2; i++)
        {
            if (held[i]) { held[i].gameObject.SetActive(false); Destroy(held[i].gameObject); } // gone this frame, not at its end
            held[i] = null;
            heldWeapon[i] = null;
        }
        leaves = default;
        bookOpen = 0f;
        bool bow = l.MainProfile.Family == WeaponFamily.Bow;
        Hold(l.Main, bow ? 1 : 0); // the bow sits in the left hand; the right one draws
        if (l.Off != null) Hold(l.Off, 1);
        bowString = bow ? held[1].GetComponentInChildren<BowString>() : null;
        BowStance = 0f;
        if (!armsVisible || !heldVisible) ApplyArmsVisible();
        ShowHeld();
    }

    // ---------- Sheathed ----------
    // The weapon is drawn by the rig only while it is in the hand (Sheath.InHand). On the half of the gesture with the weapon in
    // it, the fist travels between the grip of the sheath on the Boss's body (or, with no body, a point under the view) and its pose.
    static readonly Vector3 SheathedBelowView = new Vector3(0, -0.5f, -0.1f); // m from the pose: out of sight, with no body to hang the weapon on

    void ShowHeld()
    {
        bool inHand = player == null || player.Sheath.InHand;
        for (int i = 0; i < 2; i++)
            if (held[i] && held[i].gameObject.activeSelf != inHand) held[i].gameObject.SetActive(inHand);
    }

    Pose FromSheath(int hand, Pose pose, float travel)
    {
        var from = pose.Shifted(SheathedBelowView);
        var figure = player.Body && player.Body.Active ? player.Body.Figure : null;
        int slot = loadout.MainProfile.Family == WeaponFamily.Bow ? 1 - hand : hand; // the bow is the main weapon, in the left hand
        if (held[hand] && figure && figure.SheathGrip(slot, out var at, out var frame))
            from = new Pose(transform.InverseTransformPoint(at), transform.InverseTransformDirection(frame * Vector3.up), transform.InverseTransformDirection(frame * Vector3.forward));
        return Pose.Lerp(from, pose, Ease(travel));
    }

    void Hold(Weapon w, int hand)
    {
        if (w.Bare) return; // the body's own fists, nothing on them
        var model = WeaponModel.Create(w);
        var t = model.transform;
        var b = Bounds(model);
        t.SetParent(hands[hand], false);
        var rotation = Quaternion.LookRotation(Vector3.right, Vector3.up); // the weapon's y along Blade, its flat side across the fist
        var grip = WeaponModel.GripOf(w).Centre; // the fist on the middle of the grip
        if (w.Family == WeaponFamily.Grimoire)
        {
            // The hand's point is where the palm meets the spine, halfway up it. shortcut: keyed for the right hand only (a
            // grimoire is a main weapon); a left-hand book would need the mirrored turn.
            rotation = BookInPalm;
            grip = new Vector3(-WeaponModel.GrimoireBack(w), grip.y + w.Length * 0.5f, 0);
            leaves = WeaponModel.GrimoireLeaves(model);
            t.localScale = Vector3.one * Mathf.Min(1f, BookLength / w.Length);
            grip *= t.localScale.x;
        }
        t.localRotation = rotation;
        t.localPosition = -(rotation * grip);
        WeaponModel.CastNoShadow(model);
        held[hand] = t;
        heldWeapon[hand] = w;
        tipLocal[hand] = new Vector3(0, b.max.y, 0);
        if (hand == 0) sightRise = -b.min.z; // the model's -z is a crossbow's rail side

    }

    static Bounds Bounds(GameObject model)
    {
        var rs = model.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        b.center -= model.transform.position;
        return b;
    }

    // ---------- Posing ----------

    void LateUpdate() => Animate(Time.deltaTime);

    // Also called once by the screenshot tests with the time frozen.
    public void Animate(float dt)
    {
        if (loadout == null || player == null) return;
        var p = player;
        var (right, left) = Compute(p);
        if (gestureAge < GestureSeconds)
        {
            gestureAge += dt;
            float w = p.Current == ArenaPlayer.Action.Idle ? Ease(gestureAge / GestureRise) * Ease((GestureSeconds - gestureAge) / GestureFall) : 0;
            right = Pose.Lerp(right, gesturePose, w);
            if (SharedGrip) left = new Pose(right.Pos - right.Blade * WeaponModel.TwoHandSpacingOf(loadout.Main), right.Blade, right.Edge);
            else if (gestureShield && loadout.HasShield) left = Pose.Lerp(left, BlockShield, w);
        }
        if (!armsVisible)
        {
            // Two hands on one weapon keep their distance; the hand that holds it (the bow's is the left) is the one brought near.
            bool together = loadout.MainProfile.Hands == Handedness.TwoHanded && loadout.MainProfile.Family != WeaponFamily.Gauntlets;
            var apart = left.Pos - right.Pos;
            if (loadout.MainProfile.Family == WeaponFamily.Bow)
            {
                left = Near(left, 1);
                right = together ? new Pose(left.Pos - apart, right.Blade, right.Edge) : Near(right, 0);
                // Drawn to the cheek the hand would fill the corner of the view: it stops short of the face.
                if (right.Pos.z < RealDrawNearest) right = right.Shifted(new Vector3(0, 0, RealDrawNearest - right.Pos.z));
            }
            else
            {
                // The other hand goes with the weapon as Near turned it. A pose keyed where the eye sees it (a book, a crossbow
                // at the eye) is left there.
                var keyed = right.Blade;
                right = Pose.Lerp(Near(right, 0), right, eyeKeyed);
                var turned = Quaternion.FromToRotation(keyed, right.Blade);
                left = together ? new Pose(right.Pos + turned * apart, turned * left.Blade, turned * left.Edge) : Near(left, 1);
            }
        }

        // The hand that draws the bow: on the string, then back along the arrow; let go, it eases to its keyed place.
        if (bowString)
        {
            float pulled = BowPull(p);
            if (pulled > 0)
            {
                // The bow comes to where the arrow on it lies by the crosshair (it is where the last frame left it).
                var rest = transform.InverseTransformPoint(bowString.ArrowRestWorld) - bowShift;
                float raised = Ease(pulled / BowString.NockReach);
                bowShift = (DrawRestAt - rest) * raised;
                BowStance = BowStanceDegrees * raised;
                var keyed = right.Pos;
                right = DrawnHand(right, pulled);
                drawShift = right.Pos - keyed;
                left = new Pose(left.Pos + bowShift, Vector3.Lerp(left.Blade, DrawCant, raised), left.Edge);
            }
            else
            {
                float k = dt > 0 ? 1 - Mathf.Exp(-DrawLetGoRate * dt) : 1;
                drawShift = Vector3.Lerp(drawShift, Vector3.zero, k);
                bowShift = Vector3.Lerp(bowShift, Vector3.zero, k);
                BowStance = Mathf.Lerp(BowStance, 0f, k);
                right = right.Shifted(drawShift);
                left = left.Shifted(bowShift);
            }
        }

        if (bowString) left = StringAside(left, 1f - Mathf.Clamp01(BowStance / BowStanceDegrees));

        ShowHeld();
        float travel = p.Sheath.Travel;
        if (travel < 1f) { right = FromSheath(0, right, travel); left = FromSheath(1, left, travel); }

        // Walking bob, a lag against the turn, a jolt when hit.
        float speed = p.HorizontalSpeed;
        bobPhase += dt * speed * 1.9f;
        var bobTarget = new Vector3(Mathf.Sin(bobPhase) * 0.012f, -Mathf.Abs(Mathf.Cos(bobPhase)) * 0.014f, 0) * Mathf.Clamp01(speed / 4);
        bob = Vector3.Lerp(bob, bobTarget, 1 - Mathf.Exp(-12 * dt));
        lag = Vector3.Lerp(lag, new Vector3(-p.TurnRate * 0.0006f, -p.PitchRate * 0.0005f, 0), 1 - Mathf.Exp(-10 * dt));
        lag = Vector3.ClampMagnitude(lag, 0.05f);
        jolt = Mathf.MoveTowards(jolt, 0, dt * 0.6f);
        var shift = bob + lag + new Vector3(0, -jolt, -jolt * 0.6f) + p.DodgeShift;
        Place(0, right.Shifted(shift));
        Place(1, left.Shifted(shift));
        if (leaves.ribbons != null)
            foreach (var ribbon in leaves.ribbons) // the bookmarks hang straight down, the book held any way
                ribbon.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up) + Vector3.forward * 1e-3f, Vector3.up); // their flat to the eye
        PoseConsumable(p, left, shift);
        PoseTorch(p, shift);

        // The charge shows as a star at the weapon's tip, larger with each level.
        bool charging = p.Current == ArenaPlayer.Action.Charge;
        int level = charging ? p.ChargeLevel : 0;
        if (level > 0) glint.Hold(loadout.IsRanged ? Muzzle : TipWorld(0), level >= CombatTuning.ChargeLevels ? CombatStar.ParryGold : CombatStar.Pale, 0.09f + 0.06f * level);
        else glint.Hide();
        if (level > chimed) p.ChargeChime(level);
        chimed = level;
        // The string comes back with the hand that draws, the arrow on it while there is one to nock.
        if (bowString) bowString.Pull(DrawingHand, BowPull(p), p.HasAmmo);
    }

    Vector3 DrawingHand() => hands[0].position;

    // The bow arm comes up to the handle from its shoulder, on the string's side of the bow: the bow is turned about its handle
    // so the string stands off to the inside of the forearm instead of running through it (the fist rolls round the handle).
    static readonly Vector3 BowShoulderAt = new Vector3(-0.18f, -0.2f, -0.05f); // from the eye (m), about where that shoulder is
    const float StringAsideDegrees = 28f;

    Pose StringAside(Pose bow, float weight)
    {
        var back = Vector3.ProjectOnPlane(BowShoulderAt - bow.Pos, bow.Blade);
        if (weight <= 0 || back.sqrMagnitude < 1e-6f) return bow;
        Vector3 a = Quaternion.AngleAxis(StringAsideDegrees, bow.Blade) * back, b = Quaternion.AngleAxis(-StringAsideDegrees, bow.Blade) * back;
        var toString = (a.x > b.x ? a : b).normalized; // to the archer's right of the arm
        return new Pose(bow.Pos, bow.Blade, Vector3.Slerp(Vector3.ProjectOnPlane(bow.Edge, bow.Blade).normalized, -toString, weight)); // the string is on the pose's -Edge
    }

    // From the eye (m): where the arrow lies on the bow while it is drawn, and the hand at full draw, under the cheek. The
    // arrow through both has its point by the crosshair.
    static readonly Vector3 DrawRestAt = new Vector3(0.121f, -0.093f, 0.5f), DrawHandAt = new Vector3(0.172f, -0.122f, 0.19f); // as far back as the hand and the string stay in view
    const float BowStanceDegrees = 35f; // the body's turn to the right of the look while the bow is drawn
    /// Degrees the body stands turned from the look, drawing a bow (FirstPersonBody).
    public float BowStance { get; private set; }
    static readonly Vector3 DrawCant = new Vector3(0.3f, 1f, 0.15f); // the drawn bow's upper limb leans to the right and ahead, clear of the crosshair
    const float DrawHandLeaves = 4f;    // times faster than the bow comes down, the hand that let go leaves the view
    const float DrawLetGoRate = 18f;    // per second: how fast the hand and the bow leave the draw once the string is loose
    Vector3 drawShift, bowShift;

    // Where the drawing hand is with the string this far back: from its keyed place to the string, then back to the cheek.
    Pose DrawnHand(Pose keyed, float pulled)
    {
        var onString = transform.InverseTransformPoint(bowString.RestNockWorld);
        float reach = BowString.NockReach;
        var at = pulled < reach ? Vector3.Lerp(keyed.Pos, onString, Ease(pulled / reach)) : Vector3.Lerp(onString, DrawHandAt, (pulled - reach) / (1 - reach));
        return new Pose(at, keyed.Blade, keyed.Edge);
    }

    /// The bow's moving parts (string, limbs, arrow), when a bow is held.
    public BowString BowString => bowString;

    // How far the string is back: the draw held on the right button, or the wind-up of a shot that draws by itself.
    static float BowPull(ArenaPlayer p) =>
        p.Current == ArenaPlayer.Action.Charge ? p.DrawProgress
        : (p.Current is ArenaPlayer.Action.Swing or ArenaPlayer.Action.Heavy) && p.Progress < CombatTuning.LightHitAt ? p.Progress / CombatTuning.LightHitAt
        : 0;

    // The poses are keyed for sleeves that come up from under the screen, further out than the Boss's own arm reaches
    // (FirstPersonBody). With the real arms each pose is brought toward the eye, which keeps its place on screen, and lifted so
    // the weapon is not left low in the corner.
    // A hand keyed near the middle is moved out to its own side, so the blow shows the blade across the picture and not its
    // pommel; a hand keyed above the eye comes down, away from the face; a melee weapon points less straight ahead (seen from
    // behind it is a pommel and a sliver of blade).
    const float RealArmScale = 0.7f;        // of the keyed distance from the eye
    const float RealTwoHandScale = 0.62f;   // the same with both hands on one grip
    const float RealArmNearest = 0.3f;      // m ahead of the eye: a pose keyed nearer than this over the scale is brought less near, or not at all
    const float RealArmLift = 0.09f;        // m up after scaling, for a hand keyed low (rest, the shield at the side)
    const float RealArmLiftFullAt = -0.3f;  // keyed height (m from the eye) at and under which the whole lift applies
    const float RealArmLiftNoneAt = -0.05f; // keyed height from which none does
    const float RealArmOut = 0.1f;          // m to its own side for a hand at the middle
    const float RealArmOutWithin = 0.2f;    // m from the middle where that fades to nothing
    const float RealArmCeiling = -0.1f;     // m from the eye: over this height a hand rises only by the share below, so it stays under the face
    const float RealArmCeilingShare = 0.3f;
    const float RealArmBladeOut = 0.3f;     // of a melee weapon's lean out to its hand's side that is kept
    const float RealArmBladeForward = 0.85f; // keep forward lean natural so the sword angles away from the forearm
    const float RealDrawNearest = 0.2f;     // m ahead of the eye: the nearest the hand that draws the bow comes
    const float RealArmSideMax = 0.6f;      // of its distance ahead: the furthest to a side a hand with a weapon goes (wound up it left the picture)
    const float RealCrossbowSupport = 0.04f; // m ahead of the trigger hand for the hand under the stock (0.2 with the sleeves; at 0.08 it fell short with the crossbow at the hip)
    // The shield's guard with the real arm: low at the left, so the board covers a corner and not the middle of the view.
    static readonly Pose RealBlockShield = P(-0.36f, -0.39f, 0.54f, V(0, 1, 0.05f), V(1, 0, 0.15f));
    // The same with the forearm through a strap: nearer the middle, where the forearm lies across behind the board.
    static readonly Pose RealStrappedShield = P(-0.2f, -0.33f, 0.54f, V(0, 1, 0.05f), V(1, 0, 0.35f));
    // A tower shield on its bar is wider than the rest: further out, so that the middle stays clear.
    static readonly Vector3 RealTowerOut = new Vector3(-0.12f, -0.02f, 0);
    // A crossbow with the real arms is held before the chest, where the left hand reaches under its stock.
    static readonly Vector3 RealCrossbowIn = new Vector3(-0.1f, -0.04f, 0); // low at the hip, right of the middle: unlike the aim (at x -0.06 the other hand fell 4 cm short)

    Pose Near(Pose p, int hand)
    {
        if (armsVisible) return p;
        // Two hands on one grip: nearer and at the middle, where the other arm reaches it too.
        float scale = Mathf.Max(SharedGrip ? RealTwoHandScale : RealArmScale, Mathf.Min(1f, RealArmNearest / Mathf.Max(p.Pos.z, 1e-3f)));
        var at = p.Pos * scale;
        bool melee = !loadout.IsRanged;
        float side = hand == 0 ? 1 : -1;
        if (melee && !SharedGrip) at.x += side * RealArmOut * (1 - Mathf.Clamp01(Mathf.Abs(at.x) / RealArmOutWithin));
        at.y += RealArmLift * Mathf.InverseLerp(RealArmLiftNoneAt, RealArmLiftFullAt, p.Pos.y);
        if (at.y > RealArmCeiling) at.y = RealArmCeiling + (at.y - RealArmCeiling) * RealArmCeilingShare;
        if (heldWeapon[hand]?.Family != WeaponFamily.Shield) at.x = Mathf.Clamp(at.x, -RealArmSideMax * at.z, RealArmSideMax * at.z); // a shield rests at the side
        var blade = p.Blade;
        if (melee)
        {
            blade.z *= RealArmBladeForward;
            if (blade.x * side > 0) blade.x *= RealArmBladeOut; // wound up over the shoulder the blade left the picture
        }
        return new Pose(at, blade, p.Edge);
    }

    // Whether the hand has something to do in view: it holds a weapon or a shield, helps with a two-handed one (the grip, the
    // bowstring, the stock), holds what is being drunk or eaten, or makes a spell's gesture. An empty hand beside a one-handed
    // weapon is not shown in first person (author, 2026-11-28): FirstPersonBody lets that arm hang.
    public bool HandInUse(int hand)
    {
        if (loadout == null || player == null) return false;
        if (hand == 1 && (player.Consumable.Active || ShouldHoldTorch(player))) return true;
        if (!player.Sheath.InHand) return false; // put away: the arms hang (the Boss's own hand goes to the sheath by itself)
        if (held[hand] || loadout.MainProfile.Hands == Handedness.TwoHanded) return true;
        return loadout.IsMagic && player.Cast != null;
    }

    // The shield in that hand, if it is one.
    public Transform HeldShield(int hand) => heldWeapon[hand]?.Family == WeaponFamily.Shield ? held[hand] : null;

    // The grimoire in that hand, if it is one and in sight (the body cradles it), and how far each half of it is open (degrees).
    public float BookLeaf => BookLeafOpen * Ease(bookOpen);
    public (Transform book, Weapon weapon) HeldBook(int hand) =>
        heldWeapon[hand]?.Family == WeaponFamily.Grimoire && held[hand] && held[hand].gameObject.activeInHierarchy ? (held[hand], heldWeapon[hand]) : (null, null);

    // Whether the hand is on a round handle, which a fist can hold turned any way about it (FirstPersonBody then turns the fist
    // to its forearm); a shield's straps, a crossbow's stock or a book fix how the hand lies. A free hand: as the weapon it helps with.
    public bool RoundGrip(int hand)
    {
        var w = heldWeapon[hand] ?? (loadout != null && loadout.MainProfile.Hands == Handedness.TwoHanded ? heldWeapon[1 - hand] : null);
        if (w == null) return true;
        return w.Family is not (WeaponFamily.Shield or WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow) && WeaponModel.GripOf(w).Kind == WeaponModel.GripKind.Handle;
    }

    public bool PalmSlantedGrip(int hand)
    {
        var w = heldWeapon[hand] ?? (loadout != null && loadout.MainProfile.Hands == Handedness.TwoHanded ? heldWeapon[1 - hand] : null);
        return w != null && RoundGrip(hand) && WeaponModel.GripOf(w).PalmFit;
    }

    public void Jolt(float amount) => jolt = Mathf.Max(jolt, amount);

    void Place(int i, Pose pose)
    {
        hands[i].localPosition = pose.Pos;
        hands[i].localRotation = pose.Rotation;
        var e = Elbow[i];
        var d = pose.Pos - e;
        forearms[i].localPosition = e;
        forearms[i].localRotation = Quaternion.LookRotation(d, Vector3.up);
        forearms[i].localScale = new Vector3(1, 1, d.magnitude);
    }

    const float SideShiftTime = 0.08f; // seconds for the held heavy to move over to the side a flick picked
    Pose? heldSide;

    (Pose right, Pose left) Compute(ArenaPlayer p)
    {
        var l = loadout;
        float t = p.Progress;
        eyeKeyed = 0;
        if (p.Current != ArenaPlayer.Action.Charge) heldSide = null;
        if (l.MainProfile.Family == WeaponFamily.Bow) return BowPoses(p, t);
        if (l.MainProfile.Family is WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow) return CrossbowPoses(p, t);
        if (l.IsRanged) return StaffPoses(p, t);

        // The main hand's pose; the off hand follows on the grip (two-handed), holds the shield, or mirrors the swings (dual).
        Pose restPose = SharedGrip ? RestTwoHand : RestMain;
        Pose main = restPose, off = l.HasShield ? RestShield : RestMain.Mirrored;
        switch (p.Current)
        {
            case ArenaPlayer.Action.Swing:
            {
                // The combo of the weapon's family; a skill alternates its hits through it, or plays its own swing.
                var combo = ComboOf(l);
                var cast = p.Cast;
                int step = cast != null ? CastSwing(cast, CombatTuning.LightHitAt) : p.ComboStep;
                if (cast != null && cast.Recipe.Id == "shield_slam" && l.HasShield)
                {
                    off = SwingPose(ShieldPunch, t, CombatTuning.LightWindup, CombatTuning.LightHitAt, RestShield);
                    break;
                }
                // Bare fists alternate by themselves (the left jabs and hooks, the right crosses); two weapons, by the loadout's rule,
                // and the off hand of two blades cuts with the mirror of the forehand.
                int hand = combo == FistCombo && !l.HasShield ? (step % 3 == 1 ? 0 : 1) : l.HandFor(step);
                var keys = cast != null && SkillSwing(cast.Recipe.Id, step, l.IsDual) is Swing own ? own
                    : hand == 1 && combo == Light ? Light[0] : combo[step % combo.Length];
                var swing = SwingPose(keys, t, CombatTuning.LightWindup, CombatTuning.LightHitAt, restPose);
                if (hand == 1) off = swing.Mirrored;
                else main = swing;
                break;
            }
            case ArenaPlayer.Action.Charge:
            {
                float c = p.ChargeProgress;
                var tremble = new Vector3(Mathf.PerlinNoise(Time.time * 20, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 20) - 0.5f, 0) * 0.01f * p.ChargeLevel;
                // A flick moves the held weapon over to its side, quickly but not at once.
                var side = HeavyFrom(p.HeavyArc);
                heldSide = heldSide is Pose held && Time.deltaTime > 0 ? Pose.Lerp(held, side.Wind, Mathf.Clamp01(Time.deltaTime / SideShiftTime)) : side.Wind;
                main = Pose.Lerp(restPose, heldSide.Value, Ease(p.ActionTime / 0.18f)).Shifted(tremble + new Vector3(0.02f, 0.02f, -0.05f) * c);
                if (l.IsDual) off = main.Mirrored;
                break;
            }
            case ArenaPlayer.Action.Heavy:
            {
                var heavy = p.Cast != null && HeavySkillSwing(p.Cast.Recipe.Id) is Swing special ? special : HeavyFrom(p.HeavyArc);
                main = SwingPose(heavy, t, 0.22f, CombatTuning.HeavyHitAt, restPose);
                if (l.IsDual) off = SwingPose(heavy, Mathf.Clamp01(t + 0.04f), 0.22f, CombatTuning.HeavyHitAt, RestMain).Mirrored; // the off hand leads
            }
                break;
        }        if (p.BlockWeight > 0)
        {
            float w = p.BlockWeight;
            var flick = p.ParryFlick;
            if (l.HasShield)
            {
                var guard = (armsVisible ? BlockShield : heldWeapon[1] != null && WeaponModel.HasArmStrap(heldWeapon[1]) ? RealStrappedShield : heldWeapon[1]?.Type == WeaponType.TowerShield ? RealBlockShield.Shifted(RealTowerOut) : RealBlockShield).Shifted(new Vector3(0.04f, 0.03f, 0.12f) * flick); // the parry: a quick push out
                guard = new Pose(guard.Pos, Quaternion.AngleAxis(-25 * flick, Vector3.up) * guard.Blade, Quaternion.AngleAxis(-25 * flick, Vector3.up) * guard.Edge);
                off = Pose.Lerp(off, guard, w);
                main = Pose.Lerp(main, RestMain.Shifted(new Vector3(0.04f, -0.04f, -0.06f)), w);
            }
            else
            {
                bool dagger = l.MainProfile.Family == WeaponFamily.Dagger;
                var guard = (dagger ? BlockDagger : BlockWeapon).Shifted(new Vector3(0, 0.03f, 0.1f) * flick);
                main = Pose.Lerp(main, guard, w);
                if (l.IsDual) off = Pose.Lerp(off, dagger ? BlockDagger.Mirrored : P(-0.2f, -0.2f, 0.42f, V(1, 0.45f, 0.15f), V(0, 0.7f, 0.7f)), w);
            }
        }
        if (SharedGrip)
        {
            // The off hand lower on the same grip.
            off = new Pose(main.Pos - main.Blade * WeaponModel.TwoHandSpacingOf(l.Main) - main.Rotation * Vector3.right * 0.01f, main.Blade, main.Edge);
        }
        return (main, off);
    }

    // Rest → wound up → the blow (exactly at hitAt) → follow-through → back to rest. The sweep speeds into the blow and slows after.
    static Pose SwingPose(Swing s, float t, float windup, float hitAt, Pose rest)
    {
        float sweepEnd = Mathf.Min(0.9f, 2 * hitAt - windup);
        if (t < windup) return Pose.Lerp(rest, s.Wind, Ease(t / windup));
        if (t < hitAt) { float u = (t - windup) / (hitAt - windup); return Pose.Lerp(s.Wind, s.Hit, u * u); }
        if (t < sweepEnd) { float u = (t - hitAt) / (sweepEnd - hitAt); return Pose.Lerp(s.Hit, s.Follow, 1 - (1 - u) * (1 - u)); }
        return Pose.Lerp(s.Follow, rest, Ease((t - sweepEnd) / (1 - sweepEnd)));
    }
    static float Ease(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

    (Pose, Pose) BowPoses(ArenaPlayer p, float t)
    {
        Pose bow = RestBow, hand = P(0.3f, -0.36f, 0.45f, V(-0.2f, 1, 0.2f), V(-0.5f, -0.2f, 1));
        float draw = 0;
        if (p.Current == ArenaPlayer.Action.Charge) draw = 1;
        else if (p.Current == ArenaPlayer.Action.Swing || p.Current == ArenaPlayer.Action.Heavy)
            draw = t < CombatTuning.LightHitAt ? Ease(t / CombatTuning.LightHitAt) : 1 - Ease((t - CombatTuning.LightHitAt) / (1 - CombatTuning.LightHitAt));
        bow = Pose.Lerp(bow, DrawBow, Mathf.Max(draw, p.BlockWeight));
        // Its place while drawing is DrawnHand's; once the arrow is gone it drops out of the view at once.
        bool loosed = p.Current != ArenaPlayer.Action.Charge && t >= CombatTuning.LightHitAt;
        hand = Pose.Lerp(hand, DrawHand, p.Current == ArenaPlayer.Action.Charge ? Ease(p.DrawProgress)
            : loosed ? 1 - Ease((t - CombatTuning.LightHitAt) / (1 - CombatTuning.LightHitAt) * DrawHandLeaves) : draw);
        if (p.Current == ArenaPlayer.Action.Charge) hand = hand.Shifted(new Vector3(0.01f, 0, -0.03f * p.ChargeProgress));
        return (hand, bow);
    }

    // ---------- Caster gestures (a skill in progress with a focus or staff) ----------

    // The gesture family of a recipe, from its shape: a bolt out front, a spell on the ground (raised, then brought down), a channelled
    // beam or a heavy offering (both hands hold it out), a sweep of the hand, or a hand held out to an ally.
    public enum Gesture { Front, Plant, Channel, Wave, Offer }

    public static Gesture GestureOf(SkillRecipe r) => r.Shape switch
    {
        SkillShape.Ground => Gesture.Plant,
        SkillShape.Line => Gesture.Channel,
        SkillShape.Cone => Gesture.Wave,
        SkillShape.Ally => Gesture.Offer,
        _ => r.Motion == SkillMotion.Heavy ? Gesture.Channel : Gesture.Front,
    };

    // Casting hand and free hand, each wound up, at the moment of the spell, and following through.
    static readonly Swing[] CastHand =
    {
        /* Front   */ new Swing(P(0.2f, -0.14f, 0.47f, V(0.1f, 1, 0.25f), V(0, 0, 1)), P(0.08f, -0.06f, 0.7f, V(-0.05f, 0.35f, 1), V(0, 0, 1)), P(0.1f, -0.12f, 0.62f, V(0, 0.5f, 1), V(0, 0, 1))),
        /* Plant   */ new Swing(P(0.16f, 0.1f, 0.5f, V(0.05f, 1, -0.1f), V(0, 0, 1)), P(0.05f, -0.3f, 0.65f, V(-0.05f, -0.45f, 1), V(0, 0, 1)), P(0.06f, -0.34f, 0.6f, V(0, -0.2f, 1), V(0, 0, 1))),
        /* Channel */ new Swing(P(0.1f, -0.1f, 0.5f, V(0, 0.9f, 0.5f), V(0, 0, 1)), P(0.02f, -0.04f, 0.74f, V(0, 0.1f, 1), V(0, 0, 1)), P(0.03f, -0.06f, 0.7f, V(0, 0.2f, 1), V(0, 0, 1))),
        /* Wave    */ new Swing(P(0.4f, -0.1f, 0.5f, V(0.5f, 0.6f, 0.5f), V(0, 0, 1)), P(-0.18f, -0.12f, 0.62f, V(-0.6f, 0.4f, 0.8f), V(0, 0, 1)), P(-0.3f, -0.2f, 0.5f, V(-0.8f, 0.2f, 0.5f), V(0, 0, 1))),
        /* Offer   */ new Swing(P(0.22f, -0.3f, 0.5f, V(0.1f, 1, 0.2f), V(0, 0, 1)), P(0.05f, -0.12f, 0.72f, V(0, 0.7f, 0.8f), V(0, 0, 1)), P(0.07f, -0.16f, 0.66f, V(0, 0.8f, 0.7f), V(0, 0, 1))),
    };
    static readonly Swing[] FreeHand =
    {
        /* Front   */ new Swing(RestFocus, P(-0.3f, -0.3f, 0.46f, V(0.05f, 1, 0.15f), V(0.2f, 0, 1)), P(-0.26f, -0.3f, 0.42f, V(0.1f, 1, 0.1f), V(0.2f, 0, 1))),
        /* Plant   */ new Swing(P(-0.14f, 0.08f, 0.5f, V(0.05f, 1, 0.1f), V(0.2f, 0, 1)), P(-0.12f, -0.28f, 0.6f, V(0.05f, -0.4f, 1), V(0.2f, 0, 1)), P(-0.14f, -0.32f, 0.56f, V(0.05f, -0.2f, 1), V(0.2f, 0, 1))),
        /* Channel */ new Swing(P(-0.1f, -0.12f, 0.5f, V(0, 0.9f, 0.5f), V(0.2f, 0, 1)), P(-0.04f, -0.06f, 0.7f, V(0, 0.1f, 1), V(0.2f, 0, 1)), P(-0.05f, -0.08f, 0.66f, V(0, 0.2f, 1), V(0.2f, 0, 1))),
        /* Wave    */ new Swing(RestFocus, P(-0.3f, -0.26f, 0.45f, V(0.05f, 1, 0.1f), V(0.2f, 0, 1)), RestFocus),
        /* Offer   */ new Swing(RestFocus, P(-0.28f, -0.3f, 0.48f, V(0.05f, 1, 0.1f), V(0.2f, 0, 1)), RestFocus),
    };
    // ---------- Gestures of skills with no swing (a shout, a stance) ----------

    const float GestureSeconds = 0.7f, GestureRise = 0.15f, GestureFall = 0.3f; // s: the whole gesture, getting there, coming back
    static readonly Pose RaiseWeapon = P(0.24f, 0.16f, 0.42f, V(0.05f, 1, -0.12f), V(-0.3f, 0, 1));
    static readonly Pose PlantWeapon = P(0.1f, -0.12f, 0.55f, V(0, -1, 0.1f), V(-0.2f, 0, 1));
    static readonly Pose SweepHand = P(-0.05f, -0.08f, 0.42f, V(-0.8f, 0.5f, 0.2f), V(0, 0.5f, 0.85f));
    float gestureAge = float.MaxValue;
    Pose gesturePose;
    bool gestureShield;

    // A skill that resolves at once with no swing still moves the arm for a moment: the weapon raised for a shout or a buff,
    // planted (and the shield brought up) for a stance, a sweep of the hand for the smoke, a hand held out to an ally.
    public void PlayGesture(SkillRecipe r)
    {
        Pose? pose = r.Id switch
        {
            "iron_stance" => PlantWeapon,
            "smoke_veil" => SweepHand,
            "shield_riposte" or "fleeting_step" => (Pose?)null, // the guard and the dash are their own motion
            _ => r.Shape == SkillShape.Ally ? CastHand[(int)Gesture.Offer].Hit : RaiseWeapon,
        };
        if (pose is not Pose g) return;
        gesturePose = g;
        gestureShield = r.Id == "iron_stance";
        gestureAge = 0;
    }

    const float StrikeTime = 0.12f;   // s, the last stretch of the wind-up: the hand snaps from wound up to the spell
    const float WindReach = 0.3f;     // s the hand takes to reach the wound-up pose; a longer preparation holds it there, trembling
    const float FollowTime = 0.15f;   // s the hand keeps moving after the spell lands, then it eases back to rest

    // rest → wound up (held while the preparation lasts) → the spell exactly at SkillCast.FirstHit → follow-through → rest by the end.
    static Pose CastPose(Swing s, Pose rest, SkillCast c)
    {
        float t = c.Time, hit = c.FirstHit;
        float wound = hit - Mathf.Min(StrikeTime, hit * 0.5f);
        float reach = Mathf.Min(wound, WindReach);
        if (t < wound)
        {
            var pose = Pose.Lerp(rest, s.Wind, Ease(reach > 0 ? t / reach : 1));
            float hold = Mathf.Max(0, t - reach);
            float shake = 0.006f * Mathf.Clamp01(hold / 0.8f);
            return pose.Shifted(new Vector3(Mathf.PerlinNoise(Time.time * 17, 3) - 0.5f, Mathf.PerlinNoise(5, Time.time * 17) - 0.5f, 0) * 2 * shake);
        }
        if (t < hit) { float u = (t - wound) / (hit - wound); return Pose.Lerp(s.Wind, s.Hit, u * u); }
        float follow = hit + Mathf.Min(FollowTime, (c.Length - hit) * 0.5f);
        if (t < follow) { float u = (t - hit) / (follow - hit); return Pose.Lerp(s.Hit, s.Follow, 1 - (1 - u) * (1 - u)); }
        return Pose.Lerp(s.Follow, rest, Ease((t - follow) / Mathf.Max(1e-3f, c.Length - follow)));
    }

    (Pose, Pose) CastPoses(ArenaPlayer p)
    {
        var c = p.Cast;
        int g = (int)GestureOf(c.Recipe);
        if (loadout.MainProfile.Hands == Handedness.TwoHanded)
        {
            var staff = CastPose(CastHand[g], RestStaff, c);
            return (staff, LowerHand(staff));
        }
        var rest = new Pose(RestStaff.Pos + OneHandLift, RestStaff.Blade, FocusEdge);
        var hand = CastPose(CastHand[g], rest, c);
        return (IsBook ? Book(hand, 0) : new Pose(hand.Pos, hand.Blade, FocusEdge), CastPose(FreeHand[g], RestFocus, c));
    }

    bool IsBook => loadout.MainProfile.Family == WeaponFamily.Grimoire;

    // The book's pose from where a wand's hand would be: only a share of the move, the fore-edge (open, the pages) to the eye.
    Pose Book(Pose wandHand, float guard)
    {
        var at = BookRead + (wandHand.Pos - (RestStaff.Pos + OneHandLift)) * BookFollow;
        var read = Cradle(at, BookSpine, Mathf.Lerp(BookTiltClosed, BookTiltOpen, Ease(bookOpen)));
        return Pose.Lerp(read, Cradle(BookWardAt, BookWardSpine, BookTiltClosed), guard);
    }

    // The hand under a book's spine at `at`: the fore-edge straight up from the spine, leaning `tilt` degrees toward the eye.
    static Pose Cradle(Vector3 at, Vector3 spine, float tilt)
    {
        var s = spine.normalized;
        var up = Vector3.ProjectOnPlane(Vector3.up, s).normalized;
        var n = Vector3.RotateTowards(up, Vector3.ProjectOnPlane(-at, s).normalized, tilt * Mathf.Deg2Rad, 0f);
        var across = Vector3.Cross(n, s); // to the thumb's side of the spine
        float c = Mathf.Cos(BookPalmDiagonal * Mathf.Deg2Rad), d = Mathf.Sin(BookPalmDiagonal * Mathf.Deg2Rad);
        return new Pose(at, s * c + across * d, s * d - across * c);
    }

    // Opens the held grimoire while a spell is cast (a bolt, a charge, a skill) and closes it otherwise.
    void OpenBook(ArenaPlayer p)
    {
        if (!leaves.front) return;
        float target = p.Current is ArenaPlayer.Action.Swing or ArenaPlayer.Action.Heavy or ArenaPlayer.Action.Charge ? 1f : 0f;
        bookOpen = Time.deltaTime > 0 ? Mathf.MoveTowards(bookOpen, target, Time.deltaTime / BookOpenTime) : target;
        leaves.front.localRotation = Quaternion.AngleAxis(BookLeaf, Vector3.up);
        leaves.back.localRotation = Quaternion.AngleAxis(-BookLeaf, Vector3.up);
        if (leaves.strap) leaves.strap.gameObject.SetActive(bookOpen <= 0f);
        // The round back stood up between the open pages like a rod: open, it sinks by its own depth, its top at the gutter.
        if (leaves.spine) leaves.spine.localPosition = new Vector3(-leaves.spine.localScale.x * 0.5f * Ease(bookOpen), leaves.spine.localPosition.y, 0f);
    }

    // The other hand lower on a staff: beside the shaft for the sleeves, on it for the Boss's own hand, which closes round it.
    Pose LowerHand(Pose staff) => new Pose(staff.Pos - staff.Blade * 0.18f + (armsVisible ? new Vector3(-0.06f, 0, 0) : Vector3.zero), staff.Blade, staff.Edge);

    (Pose, Pose) StaffPoses(ArenaPlayer p, float t)
    {
        if (IsBook) { eyeKeyed = 1; OpenBook(p); }
        if (p.Cast != null && p.Current is ArenaPlayer.Action.Swing or ArenaPlayer.Action.Heavy) return CastPoses(p);
        Pose staff = RestStaff;
        if (p.Current == ArenaPlayer.Action.Swing)
            staff = t < CombatTuning.LightHitAt ? Pose.Lerp(RestStaff, ThrustStaff, Ease(t / CombatTuning.LightHitAt)) : Pose.Lerp(ThrustStaff, RestStaff, Ease((t - CombatTuning.LightHitAt) / (1 - CombatTuning.LightHitAt)));
        else if (p.Current == ArenaPlayer.Action.Charge) staff = Pose.Lerp(RestStaff, RaiseStaff, Ease(p.ActionTime / 0.2f));
        else if (p.Current == ArenaPlayer.Action.Heavy)
            staff = t < 0.4f ? Pose.Lerp(RaiseStaff, ThrustStaff, Ease(t / 0.4f)) : Pose.Lerp(ThrustStaff, RestStaff, Ease((t - 0.4f) / 0.6f));
        bool both = loadout.MainProfile.Hands == Handedness.TwoHanded;
        float aim = Ease(p.AimWeight);
        staff = Pose.Lerp(staff, both ? BlockStaff : BlockWeapon, p.BlockWeight);
        if (both)
        {
            if (aim > 0f) staff = Pose.Lerp(staff, RaiseStaff, aim * 0.65f);
            return (staff, LowerHand(staff));
        }
        // One hand casts (a short focus moves less than a staff, from a little higher); the other holds its focus up, higher while
        // a spell charges or flies.
        float raise = p.Current == ArenaPlayer.Action.Charge ? 1 : p.Current is ArenaPlayer.Action.Swing or ArenaPlayer.Action.Heavy ? Mathf.Sin(t * Mathf.PI) : 0;
        var cast = Pose.Lerp(RestStaff, staff, 0.45f).Shifted(OneHandLift * (1 - p.BlockWeight));
        if (aim > 0f && !IsBook) cast = Pose.Lerp(cast, new Pose(new Vector3(cast.Pos.x * 0.45f, cast.Pos.y + 0.04f, cast.Pos.z + 0.06f), cast.Blade, cast.Edge), aim);
        return (IsBook ? Book(cast, p.BlockWeight) : new Pose(cast.Pos, cast.Blade, FocusEdge), Pose.Lerp(RestFocus, RaiseFocus, Mathf.Max(raise, aim * 0.5f)));
    }

    (Pose, Pose) CrossbowPoses(ArenaPlayer p, float t)
    {
        Pose bow = RestCrossbow;
        float kick = 0;
        if (p.Current == ArenaPlayer.Action.Charge) bow = AimCrossbow;
        else if (p.Current is ArenaPlayer.Action.Swing or ArenaPlayer.Action.Heavy)
        {
            // From the hip: up toward the eye, a kick back at the shot, and down again.
            bow = t < CombatTuning.LightHitAt ? Pose.Lerp(RestCrossbow, AimCrossbow, Ease(t / CombatTuning.LightHitAt))
                : Pose.Lerp(AimCrossbow, RestCrossbow, Ease((t - CombatTuning.LightHitAt) / (1 - CombatTuning.LightHitAt)));
            kick = t > CombatTuning.LightHitAt ? Mathf.Exp(-(t - CombatTuning.LightHitAt) * 18) : 0;
        }
        // Reloading: tilted down while the free hand works the lever back and forth; it takes the weapon off the eye.
        float reload = p.Magazine != null && p.Magazine.Reloading ? Mathf.Clamp01(Mathf.Min(p.Magazine.ReloadTime - p.Magazine.ReloadLeft, p.Magazine.ReloadLeft) / 0.2f) : 0;
        bow = Pose.Lerp(bow, ReloadCrossbow, reload);
        if (!armsVisible) bow = bow.Shifted(RealCrossbowIn);
        // Aimed (the right button): shouldered at the eye; a shot then kicks it there and it stays up.
        float aim = Ease(p.AimWeight * (1 - reload));
        eyeKeyed = aim;
        bow = Pose.Lerp(bow, new Pose(new Vector3(0, -(sightRise + AdsSightBelowEye), AdsAhead), AdsBlade, AdsEdge), aim);
        bow = new Pose(bow.Pos + new Vector3(0, 0.01f, -0.04f) * kick, Quaternion.AngleAxis(-8 * kick, Vector3.right) * bow.Blade, bow.Edge);
        float pump = reload * Mathf.Abs(Mathf.Sin(Time.time * 9));
        // Under the stock, its palm against it.
        var under = Vector3.Lerp(bow.Rotation * new Vector3(0.05f, 0, 0) - new Vector3(0.03f, 0, 0), AdsSupportUnder, aim);
        float ahead = Mathf.Lerp(armsVisible ? 0.2f : RealCrossbowSupport, AdsSupportAhead, aim);
        var support = new Pose(bow.Pos + bow.Blade * (ahead - 0.14f * pump) + under, bow.Blade, bow.Edge);
        return (bow, support);
    }

    // ---------- Pieces ----------

    static readonly Color Sleeve = new Color(0.22f, 0.26f, 0.38f), Glove = new Color(0.3f, 0.2f, 0.12f), Bracer = new Color(0.26f, 0.17f, 0.1f);

    // Unit length along +z: the sleeve, a leather bracer and the gloved wrist; scaled in z to reach the hand.
    static GameObject Forearm(Transform parent, int side)
    {
        var k = new FurnitureKit(side, null);
        k.Rod(Furniture.Tinted(Sleeve, Furniture.Weave, 0.2f, 0.08f), new Vector3(0, 0, 0), new Vector3(0, 0, 0.72f), 0.046f);
        k.Rod(WeaponModel.ArmourLeather(Bracer), new Vector3(0, 0, 0.7f), new Vector3(0, 0, 0.9f), 0.04f);
        k.Rod(WeaponModel.ArmourLeather(Glove), new Vector3(0, 0, 0.88f), new Vector3(0, 0, 1f), 0.032f);
        var go = k.Build(side == 0 ? "Antebrazo D" : "Antebrazo I");
        go.transform.SetParent(parent, false);
        NoShadows(go);
        return go;
    }

    // A gloved fist closed round a grip that runs along its y.
    static GameObject Fist(Transform parent, int side)
    {
        var k = new FurnitureKit(side, null);
        var glove = WeaponModel.ArmourLeather(Glove);
        float s = side == 0 ? 1 : -1;
        k.Ball(glove, new Vector3(-0.018f * s, -0.005f, -0.035f), new Vector3(0.07f, 0.1f, 0.1f));   // back of the hand
        k.Ball(glove, new Vector3(0.012f * s, 0, 0.012f), new Vector3(0.06f, 0.095f, 0.055f));      // curled fingers round the grip
        k.Ball(glove, new Vector3(-0.02f * s, 0.04f, -0.005f), new Vector3(0.035f, 0.035f, 0.045f)); // thumb over the top
        k.Rod(WeaponModel.ArmourLeather(Bracer), new Vector3(0, -0.01f, -0.06f), new Vector3(0, -0.01f, -0.1f), 0.042f); // cuff
        var go = k.Build(side == 0 ? "Mano D" : "Mano I");
        go.transform.SetParent(parent, false);
        NoShadows(go);
        return go;
    }

    static Transform Ball(Transform parent, string name, Finish f)
    {
        var k = new FurnitureKit(0, null);
        k.Ball(f, Vector3.zero, Vector3.one);
        var go = k.Build(name);
        go.transform.SetParent(parent, false);
        NoShadows(go);
        return go.transform;
    }

    // Unit length along +z, from the nock (in the drawing hand) to the head.
    static void NoShadows(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}

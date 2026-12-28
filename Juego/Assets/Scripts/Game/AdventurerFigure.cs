using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// What a figure wears: the 8 base classes (same order as AdventurerClass), the guild's own staff (receptionist, workers), and the arena's goblins.
public enum Attire { Warrior, Knight, Brawler, Thief, Marksman, Sorcerer, Warlock, Healer, Receptionist, Goblin, Worker }

// A stylised person built from code, no rig: head, torso, arms and legs on pivots that turn to walk, breathe and gesture,
// dressed by class (AdventurerFigure.Outfits.cs) and holding the adventurer's real weapons. Same seed, same person.
// Lives on the NPC's root, which stays 1 m above the floor as the old capsule's centre did; the body hangs 1 m below it.
// Every part is merged into one mesh per material per body part, with shared materials; nothing has a collider.
[DefaultExecutionOrder(-10)]
public partial class AdventurerFigure : MonoBehaviour
{
    // Joints of the base 1.8 m figure, in metres above the floor; the whole body scales to the person's height.
    public const float BaseHeight = 1.8f;
    const float HipY = 0.92f, SpineY = 0.95f, WaistY = 1.0f, ShoulderY = 1.445f, NeckY = 1.56f, ArmReach = 0.6f, HairCrownY = 1.815f;
    const float PalmOffset = 0.07f; // metres from wrist to the middle of the fist
    const float MinFitScale = 0.8f, MaxFitScale = 2f, ClothMargin = 1.06f, ArmBulkShare = 0.85f;
    const float OldPelvisRadius = 0.146f;   // top pelvis radius in Tailor.Pelvis
    const float OldPelvisDepth = 0.72f;     // pelvis depth ratio in Tailor.Pelvis
    const float OldThighRadius = 0.079f;    // top thigh radius in Tailor.Legs
    const float OldShinRadius = 0.054f;     // top shin radius in Tailor.Legs
    const float OldHairHalfWidth = 0.1025f; // half of the 0.205 hair cap ball in Tailor.HairDo
    const float CollarTopY = 1.545f;        // highest torso-kit piece (the warrior's fur collar)
    const float MinTorsoFitY = 0.6f;        // the anime torso from spine to chin is much shorter than the old one
    const float ChinDrop = 0.08f;           // figure units the anime chin hangs below the Head bone: collars stay under it
    const int EyeSeedSalt = 0x5EED;
    const float MaxSwing = 26, StepLength = 0.72f, RootHeight = 1;
    const float MinTilt = 32, ShieldTurn = 20; // degrees: blades carried low lean back at least this much; shields turn this far forward
    const float GoblinBelowLook = 0.15f;       // m: the goblin model stands this much under its Look height (1.38-1.50; the old shell's legs were cut by 0.78)
    const float CombatGripAngle = 80;          // degrees a fighting goblin's mace or dagger points forward from back up the arm (90: square to it)
    const float FemaleKitArmSpread = 18;       // degrees from vertical: with less the hands go through the skirt or belly plate (book 12)
    const float HeelEpsilon = 0.001f;

    static readonly string[] SyncBoneNames =
    {
        "Hips", "Spine", "Head",
        "RightUpperArm", "RightLowerArm", "RightHand", "RightUpperLeg", "RightLowerLeg", "RightFoot",
        "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot",
    };

    Transform model, body, hips, torso, head, flapFront, flapBack, tagRoot, standIn;
    HumanBody human;
    FigureClips clips;
    FigureClips.DashKind dashKind;
    HeavyArmour armour;
    Vector3 torsoFit = Vector3.one, torsoShift; // torsoShift: the shell centred on the body, which sits in front of the spine
    readonly Dictionary<string, Quaternion> restRel = new Dictionary<string, Quaternion>(System.StringComparer.Ordinal);
    readonly float[] armLengths = { ArmReach, ArmReach };
    Transform hipsBone, spineBone, chestBone, headBone;
    readonly Transform[] upperArmBones = new Transform[2], lowerArmBones = new Transform[2], handBones = new Transform[2];
    readonly Transform[] upperLegBones = new Transform[2], lowerLegBones = new Transform[2], footBones = new Transform[2];
    readonly Transform[] toeBones = new Transform[2];
    readonly Quaternion[] toeRest = new Quaternion[2];
    // The boots this figure wears decide its heel pose (HeavyArmour.HeelBoots): 0 and 0 for flat footwear.
    float bootHeelDeg, bootHeelLift;
    bool heels => bootHeelDeg > 0f;
    readonly Transform[] arms = new Transform[2], legs = new Transform[2], hands = new Transform[2], handMeshes = new Transform[2]; // 0 right (main), 1 left
    readonly float[] armPose = new float[2], armSwing = new float[2], armRoll = new float[2];
    readonly List<GameObject> held = new List<GameObject>();
    Weapon heldMain, heldOff;
    MeshRenderer badge;
    Rank? badgeRank;
    NameTag nameTag;
    string tagWorld, tagReal;
    bool tagKnown;
    Color outfitColor;
    bool tagViewer, inParty, tagInParty, shown = true, simpleLod, distant, unscaledTime;
    float scale = 1, legSwing = 1, yaw, yawSpeed, targetYaw, phase, walk, idleSeed, gesture = -1, lookYaw, celebrateTimer;
    public Vector3? LookTarget;
    Vector3 lastPosition;

    // Combat poses (the arena's goblins): an arm's rotation set from outside replaces its walking swing; the torso leans by
    // TorsoPitch degrees; FaceWhileWalking keeps the body turned to the face target while it steps sideways or back.
    public readonly Vector3?[] ArmOverride = new Vector3?[2];
    public float TorsoPitch, TorsoRoll; // TorsoRoll: degrees, positive tips the shoulders to the figure's left
    public bool FaceWhileWalking;
    // Seconds the visible figure takes to pick up or drop its pace behind a root that changes speed at once (0: sticks to it);
    // it then also turns slower (EasedTurn*).
    public float EaseSeconds;
    const float EaseMaxLag = 0.3f, EaseTeleport = 1f; // m behind the root at most; further away it was put there, not walked
    const float TurnSeconds = 0.12f, TurnMax = 900f, EasedTurnSeconds = 0.18f, EasedTurnMax = 300f; // degrees/s
    const float StepTurnRate = 8f; // 1/s: a half turn of the steps (forward to back) takes 0.25 s instead of one frame
    Vector3 eased, easeVelocity;
    // The pace the mover is going at (walk, trot, run); null reads it from the speed (GaitRules.FromSpeed), which never runs.
    public Gait? Pace;
    public float Fall; // 0 standing .. 1 lying (dead or knocked down)
    public float Rise;     // 0 .. 1 getting up from a knockdown (bodies with a fall take)
    public bool Knockdown; // the fall is one to get up from, not a death
    public float FallSeconds => clips != null ? clips.FallLength : 0f; // > 0: falls with a captured take; 0: tips over on its back
    Quaternion BodyRotation => Fall > 0 && FallSeconds <= 0f ? Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-86 * Fall, 0, 0) : Quaternion.Euler(0, yaw, 0);
    public Transform Hand(int i) => hands[i];
    // A woman in the plate kit (humano_f with HeavyArmour): her guard keeps the elbows out (GuardOut, ElbowFlare).
    public bool FemaleKit => armour != null && human != null && human.Female;
    // Guard poses (EnemyBodies: every arm pose but a wind-up's or a blow's) turned out by ElbowsOut to at least this many
    // degrees; NaN: as set. Kit women get FemaleGuardOut at Build.
    public float GuardOut = float.NaN;
    // How far out (against 1 back) a bent elbow points (SolveArm's bend direction). Kit women get FemaleElbowFlare at Build.
    public float ElbowFlare = DefaultElbowFlare;
    const float DefaultElbowFlare = 0.5f;
    const float IdleLookDeg = 5;      // degrees the procedural idle head looks around: mostly ahead
    // Measured in ArmourGalleryTests.FemaleGuardElbowsOut, breastplate vertices inside the upper arms over ready, block and
    // parry: the duel's poses 1707; 10 deg out with flare 1: 103 (best of 0-30 deg x flare 0.5-4; 15 deg / 0.5: 262).
    public const float FemaleGuardOut = 10f;
    public const float FemaleElbowFlare = 1f;

    // An arm pose (ArmOverride's Euler, torso space) turned out to the side until the hand points at least minOut degrees out
    // from the body's mid plane; poses already that far out stay as they are. Women's guard (book 9): an arm crossing in lays
    // the bare upper arm on the bust and through the breastplate cup.
    public static Vector3 ElbowsOut(Vector3 pose, int hand, float minOut)
    {
        var q = Quaternion.Euler(pose);
        var d = q * Vector3.down;
        float side = hand == 0 ? 1 : -1;
        float yz = Mathf.Sqrt(d.y * d.y + d.z * d.z);
        if (yz < 1e-4f || Mathf.Asin(Mathf.Clamp(d.x * side, -1f, 1f)) * Mathf.Rad2Deg >= minOut) return pose;
        float s = Mathf.Sin(minOut * Mathf.Deg2Rad), c = Mathf.Cos(minOut * Mathf.Deg2Rad);
        var want = new Vector3(side * s, d.y / yz * c, d.z / yz * c);
        var e = (Quaternion.FromToRotation(d, want) * q).eulerAngles;
        return new Vector3(Mathf.DeltaAngle(0, e.x), Mathf.DeltaAngle(0, e.y), Mathf.DeltaAngle(0, e.z));
    }
    float legLength = 1; // goblins: short legs (the body is lowered to keep the feet on the floor)
    bool combatCarry;    // a bow in hand, ready to shoot, instead of slung on the back

    public bool Visible => shown;
    public bool SimpleLod => simpleLod;
    public bool Distant => distant;
    public bool InParty => inParty;
    public Vector3 Facing => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    public float Height { get; private set; }  // of the person, in metres
    public float Top { get; private set; }     // of the figure with its headwear, above the floor
    public Vector3 TagTop => tagRoot.position + Vector3.up * 0.22f; // where a speech bubble sits: just over the name
    public FigureClips Clips => clips;
    int proceduralStepCount, lastProceduralStepBucket;
    public int LocomotionStepCount => (clips?.LocomotionStepCount ?? 0) + proceduralStepCount;
    public HeavyArmour Armour => armour;
    public IReadOnlyList<GameObject> Held => held; // what the hands carry, for the locomotion tests to measure

    public void SetStance(string stance) => clips?.SetStance(stance);

    // Steps procedural idle and clip playback with unscaled time when Time.timeScale is 0 (the character creator).
    public void SetUnscaledTime(bool unscaled)
    {
        unscaledTime = unscaled;
        clips?.SetUnscaledTime(unscaled);
    }

    // Snaps facing without running a procedural idle tick (used by the character creator preview).
    public void SetYawNow(float worldYaw)
    {
        yaw = targetYaw = worldYaw;
        yawSpeed = 0f;
    }

    // Holds a completely still upright pose with straight arms angled out by armSpreadDegrees (character creator default).
    public void PoseStill(float armSpreadDegrees)
    {
        if (human == null) return;
        if (clips != null && (clips.Weight > 0f || clips.State != FigureClips.ClipState.None))
            clips.ResetToRest();
        body.localPosition = new Vector3(0f, -RootHeight, 0f);
        body.rotation = Quaternion.Euler(0f, yaw, 0f);
        hips.localRotation = Quaternion.identity;
        torso.localRotation = Quaternion.identity;
        head.localRotation = Quaternion.identity;
        for (int i = 0; i < 2; i++)
        {
            legs[i].localRotation = Quaternion.identity;
            arms[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? 1f : -1f) * armSpreadDegrees);
            hands[i].localRotation = Quaternion.identity;
        }
        SyncBones();
    }
    // Settles the clips, the bones and a drawn bow now, as the frame's LateUpdate would (the statue bakes the figure in the same call).
    public void PoseNow()
    {
        clips?.EvaluateNow();
        SyncBones();
        SnapBow();
    }

    public void SetFaceMood(int mood) { if (human != null) human.SetFaceMood(mood); }
    public void PlayFaceGesture(int gesture) { if (human != null) human.PlayFaceGesture(gesture); }
    public void Sit(bool chair = false) => clips?.Sit(chair);

    // Moves the figure so its body's feet origin is at `at` (a seat's pose, Seat.BodyPose).
    public void PlaceModelAt(Vector3 at)
    {
        if (human) transform.position += at - human.transform.position;
    }
    public void SetSitStyle(string style) => clips?.SetSitStyle(style);
    public void Stand(bool fast) => clips?.Stand(fast);
    public void SetGait(string walk, string runStyle, string arms) => clips?.SetGait(walk, runStyle, arms);
    // A dash or dodge the game is moving this figure through: worldDir its travel, duration its length in seconds.
    public void Dash(Vector3 worldDir, float duration) => clips?.Dash(dashKind, FigureClips.DirectionOf(worldDir, Facing), duration);
    // The caster's combat stance, and a skill's gesture (windup seconds, the effect lands at its end; after: follow-through and settle).
    public void SetCombatStance(bool on)
    {
        clips?.SetCombatStance(on);
        if (clips == null || hands[1] == null) return;
        // The caster's focus opens on the left palm in combat and closes after: a grimoire or an orb (half and half, by who
        // they are); what was held is put away meanwhile.
        bool orbFocus = FocusOverride >= 0 ? FocusOverride == 1 : (Mathf.FloorToInt(idleSeed * 1000f) & 1) == 1;
        if (on && !orbFocus && book == null) book = GrimoireBook.Create(hands[1], model, scale);
        if (on && orbFocus && orb == null) orb = CasterOrb.Create(hands[1], model, scale);
        bool was = (book != null && book.IsOpen) || (orb != null && orb.IsOpen);
        if (was == on) return;
        book?.SetOpen(on);
        orb?.SetOpen(on);
        foreach (var go in held) if (go) go.SetActive(!on);
    }

    // A melee class's fighting stance; false when this body has none and the caller poses its arms.
    public bool SetFightingStance(bool on, string name) => clips != null && clips.SetFightingStance(on, name);

    public void Cast(FigureClips.CastTake take, float windup, float after, Element element = Element.None, Color? tintOverride = null)
    {
        clips?.Cast(take, windup, after);
        if (book != null && book.IsOpen) book.Flip(windup);
        else if (orb != null && orb.IsOpen) orb.Charge(element, windup, tintOverride);
        else return;
        flashIn = windup;
    }

    // A captured attack, reaction or gesture (FigureClips.Act): false when this body has no clips or the take is missing, and
    // the caller keeps its procedural pose. While Acting the caller leaves ArmOverride empty, so the walk can play under it.
    public bool Act(FigureClips.ActionTake take, float windup, float after) => clips != null && clips.Act(take, windup, after);
    public bool Play(FigureClips.ActionTake take) => clips != null && clips.Play(take);
    public void StopAct() => clips?.StopAct();
    public bool Acting => clips != null && clips.Acting;
    // Drinking a potion or eating: the left hand goes to the mouth. shortcut: one take for both and nothing shown in the hand.
    public bool UseItem() => Play(FigureClips.ActionTake.Consume);
    public Transform HandAnchor(int hand) => hand >= 0 && hand < 2 ? (handBones[hand] != null ? handBones[hand] : hands[hand]) : null;

    GrimoireBook book;
    CasterOrb orb;
    public int FocusOverride = -1;   // -1: by seed, 0: grimoire, 1: orb (the gallery tests)
    float flashIn = -1f;   // seconds until the spell leaves and the book flashes

    // The class's dash clips: a roll for thieves, a leap for archers, a quick step for every spell class, the armed step else.
    static FigureClips.DashKind DashKindOf(Attire attire) => attire switch
    {
        Attire.Thief => FigureClips.DashKind.Roll,
        Attire.Marksman => FigureClips.DashKind.Leap,
        Attire.Sorcerer or Attire.Warlock or Attire.Healer => FigureClips.DashKind.Caster,
        _ => FigureClips.DashKind.Warrior, // Warrior, Knight and, until it has its own, Brawler
    };

    // The class's run style (FigureClips): heavy for the armoured, light for thieves, a caster's for every spell class.
    static string RunStyleOf(Attire attire) => attire switch
    {
        Attire.Warrior or Attire.Knight => "Pesado",
        Attire.Thief => "Ladron",
        Attire.Brawler => "Luchador",
        Attire.Marksman => "Arquero",
        Attire.Sorcerer or Attire.Warlock or Attire.Healer => "Lanzador",
        _ => null,
    };

    // The run's arms overlay for what is gripped in hand: a bow ready to shoot, or a great axe, mace or hammer carried upright.
    string ArmsOf(Weapon main, Weapon off)
    {
        if (combatCarry && (main?.Family == WeaponFamily.Bow || off?.Family == WeaponFamily.Bow)) return FigureClips.ArmsBow;
        if (main != null && main.Type is WeaponType.GreatAxe or WeaponType.GreatMace or WeaponType.GreatHammer) return FigureClips.ArmsHeavy;
        return null;
    }

    void OnDestroy() => clips?.OnDestroy();

    public void SetInParty(bool value) => inParty = value;
    const int FaceSeedSalt = 0x5EED; // the face roll must not follow the stance roll

    // The look an adventurer keeps: rolled again by its viewer's !estilo, else from their user id (a viewer) or their name.
    static int LookSeedOf(Adventurer a) => a.LookSeed != 0 ? a.LookSeed : SaveFormat.StableHash(a.ViewerId ?? a.Name);

    // An adventurer, looking the same every time from their user id (a viewer) or their name.
    // armoured: false in their civil clothes only, as in the guild and the town.
    public static AdventurerFigure Create(Transform root, Adventurer a, bool armoured = true)
    {
        var f = root.gameObject.AddComponent<AdventurerFigure>();
        int seed = LookSeedOf(a);
        f.DressAs(a, seed, armoured);
        var shownClass = a.ClassPending ? AdventurerClass.Warrior : a.Class; // no class yet: nothing gives it away
        f.Build((Attire)(int)shownClass, seed, gender: a.Gender);
        f.clips?.SetStance(IdleStances.Pick(a.Gender == Gender.Female, a.Traits, seed));
        f.SetFaceMood(FaceMoods.Pick(a.Traits, seed ^ FaceSeedSalt)); // resting face from the personality
        f.tagViewer = a.ViewerId != null;
        f.Sync(a);
        return f;
    }

    // A member of the guild's staff (no rank, no weapons): a name tag of their own colour.
    public static AdventurerFigure CreateStaff(Transform root, Attire attire, int seed, string label)
    {
        var f = root.gameObject.AddComponent<AdventurerFigure>();
        f.Build(attire, seed);
        f.nameTag = NameTag.Create(f.tagRoot, label, null, NameTag.StaffColor);
        return f;
    }

    // The player's own character, as made in the character creator: its sliders, skin, hair and eye colours instead of a seed's.
    // civil: 3D civil garments worn instead of the attire's outfit.
    public static AdventurerFigure CreatePlayer(Transform root, Attire attire, CharacterLook look, Color skin, Color hair, Color eyes, string[] civil = null,
        bool bossClothes = false)
    {
        var f = root.gameObject.AddComponent<AdventurerFigure>();
        f.civil = civil;
        f.bossClothes = bossClothes;
        f.customLook = look;
        f.customHair = hair;
        f.customEyes = eyes;
        f.Build(attire, SaveFormat.StableHash(look.Name ?? ""), skin, gender: look.Female ? Gender.Female : Gender.Male);
        f.clips?.SetStance(IdleStances.ValidStance(look.IdleStance, look.Female)); // Expresividad
        f.clips?.SetSitStyle(look.SitStyle);
        if (f.human != null && civil == null && !bossClothes)
        {
            var p = f.paint; // a worker's undyed linen reads as bare skin on a pale player
            p.Shirt = PlayerShirt;
            if (p.Sleeve.a > 0f) p.Sleeve = PlayerShirt;
            f.human.SetOutfit(p);
        }
        return f;
    }

    // The Boss in his civil clothes: only what BossGear.Civil holds, down to the underwear when nothing is worn.
    public static AdventurerFigure CreateBoss(Transform root, CharacterLook look, Color skin, Color hair, Color eyes, BossGear gear)
    {
        var worn = CivilPieces(gear, look.Female);
        var f = CreatePlayer(root, Attire.Worker, look, skin, hair, eyes, worn.Length > 0 ? worn : null, bossClothes: true);
        f.ShowBossCivil(gear);
        return f;
    }

    const int TuckSeedSalt = 0x7AC4; // its own roll: about half the uniforms are worn tucked in

    // The school uniform's three pieces (GarmentStyles.Piece names), the top tucked in or worn over the skirt or trousers.
    public static string[] SchoolUniform(bool female, bool tuckedIn) => new[]
    {
        GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, female) + (tuckedIn ? GarmentStyles.TuckedSuffix : ""),
        GarmentStyles.Piece(GearSlot.Legs, female ? GarmentStyles.UniformSkirt : GarmentStyles.UniformTrousers, female),
        GarmentStyles.Piece(GearSlot.Feet, GarmentStyles.UniformShoes, female),
    };

    // Under the uniform's skirt, never bare legs. The Boss's and the creator's stockings are the player's choice.
    void WearSchoolSocks(int seed)
    {
        if (human == null || !human.Female || customLook != null || civil == null) return;
        if (System.Array.IndexOf(civil, GarmentStyles.Piece(GearSlot.Legs, GarmentStyles.UniformSkirt, true)) >= 0)
        {
            var socks = StockingCatalog.School(seed);
            socks.Loose &= System.Array.IndexOf(civil, GarmentStyles.Piece(GearSlot.Feet, GarmentStyles.UniformShoes, true)) >= 0; // no baggy knit through armour boots
            human.SetStocking(socks);
        }
    }

    System.Func<string, bool> plate; // set before Build: which pieces of the plate kit are worn (null: none, or the attire's whole kit)
    bool helmeted, wornRobe, hooded, robeWoman;
    GearItem robeItem; // set before Build: the tunic worn, dyed by its seed (null: none)
    GearItem hat; // set before Build: the mage's hat worn (null: none)
    GearItem[] crane; // set before Build: a woman's armour, for its colours (null: nobody's)
    AdventurerClass? craneClass;
    GearItem[] manArmour; // set before Build: a man's armour, for the archer set's colours (null: nobody's)
    AdventurerClass? manClass;
    const float HatTip = 0.44f; // over the Head joint (m, unscaled body)
    const float RobeSleeveReach = 0.03f;
    float? wornKg; // what the worn pieces weigh (null: nothing worn)
    Armour? wornWeight; // the worn armour's weight class (null: nothing worn, by weapon as Loadout does)
    Transform[] humanRestBones;
    Quaternion[] humanRestLocalRots;
    Vector3 humanRestHipsLocalPos;

    // Re-equips an adventurer's armour in-place on the existing VRoid body without destroying the figure, skeleton or walk clips.
    // pieces: only some of the armour, while it goes on piece by piece (null: all of it).
    public void Redress(Adventurer a, bool wearArmour = true, GearItem[] pieces = null)
    {
        if (a == null || human == null || humanRestBones == null) return;
        int seed = LookSeedOf(a);
        var shownClass = a.ClassPending ? AdventurerClass.Warrior : a.Class;
        var attire = (Attire)(int)shownClass;

        bool wasActive = model != null && model.gameObject.activeSelf;
        if (model != null && !wasActive) model.gameObject.SetActive(true);

        var savedModelPos = model.localPosition;
        var savedModelRot = model.rotation;
        var savedHipsPos = hipsBone != null ? hipsBone.localPosition : Vector3.zero;
        var savedRots = new Quaternion[humanRestBones.Length];
        for (int i = 0; i < humanRestBones.Length; i++)
        {
            var b = humanRestBones[i];
            if (b == null) continue;
            savedRots[i] = b.localRotation;
            b.localRotation = humanRestLocalRots[i];
        }
        if (hipsBone != null) hipsBone.localPosition = humanRestHipsLocalPos;
        model.localPosition = new Vector3(0f, -RootHeight, 0f);
        model.rotation = Quaternion.identity;

        bool wasPlated = plated;
        plate = null;
        helmeted = wornRobe = hooded = robeWoman = false;
        robeItem = null;
        hat = null;
        crane = null;
        craneClass = null;
        manArmour = null;
        manClass = null;
        civil = null;

        if (armour != null) armour.ClearWorn();

        DressAs(a, seed, wearArmour, pieces);
        var look = Look.Of(attire, seed, a.Gender);
        bool uniformed = civil != null && civil.Length > 0;
        bool armoured = plate != null || (attire == Attire.Knight && !uniformed);
        var t = new Tailor(look) { Vroid = true, Female = human.Female, Armoured = armoured, Bare = (uniformed || plate != null) && !bossClothes, PaintOnly = bossClothes };
        t.Dress(attire);
        paint = t.Paint;
        human.SetOutfit(t.Paint);
        string wantedHair = t.VroidHair == null ? null : customLook != null ? HumanBody.CreatorHairFor(customLook.Get("hair_style", 1)) ?? t.VroidHair : t.VroidHair;
        if (wantedHair != human.HairStyle) human.SetHair(wantedHair);
        human.SetAccessories(t.VroidHair == null || hat != null || hooded || (plate != null ? helmeted : armoured) ? null : customLook != null ? HeadAccessories.FromCreator(customLook) : human.Female ? HeadAccessories.DefaultsFor(human.HairStyle) : null);

        bootHeelDeg = bootHeelLift = 0f;
        GuardOut = 0f;
        ElbowFlare = 0f;
        plated = armoured;
        if (armoured)
        {
            var filter = HeavyArmour.PieceFilter;
            if (plate != null) HeavyArmour.PieceFilter = piece => plate(piece) && (filter == null || filter(piece));
            try { armour = HeavyArmour.Equip(human, seed, civil); }
            finally { HeavyArmour.PieceFilter = filter; }
            armour.SetFar(distant);
            armour.SetClothActive(GameSettings.EffectiveArmourCloth && !distant);
            (bootHeelDeg, bootHeelLift) = armour.Heel ?? (0f, 0f);
            if (human.Female) { GuardOut = FemaleGuardOut; ElbowFlare = FemaleElbowFlare; }
        }
        else if (uniformed)
        {
            if (wornRobe) HeavyArmour.SleeveReach = RobeSleeveReach;
            try { armour = HeavyArmour.Equip(human, seed, civil, kit: false); }
            finally { HeavyArmour.SleeveReach = null; }
            armour.SetFar(distant);
            armour.SetClothActive(GameSettings.EffectiveArmourCloth && !distant);
            if (human.Female) { GuardOut = FemaleGuardOut; ElbowFlare = FemaleElbowFlare; }
        }
        WearSchoolSocks(seed);
        if (garments != null && armour != null) DyeWorkClothes(garments);
        if (hat != null && armour != null) armour.DyeHat(hat);
        if (robeItem != null && armour != null) armour.DyeRobe(robeItem, robeWoman);
        if (crane != null && armour != null)
        {
            armour.DyeCrane(crane, true, craneClass ?? AdventurerClass.Brawler);
            armour.DyeMage(crane, true, craneClass ?? AdventurerClass.Brawler);
            armour.DyeArcher(crane, true, craneClass ?? AdventurerClass.Brawler);
            armour.DyePrints(crane, true, craneClass ?? AdventurerClass.Brawler);
        }
        if (manArmour != null && armour != null)
        {
            armour.DyeCrane(manArmour, false, manClass);
            armour.DyeArcher(manArmour, false, manClass);
        }

        if (wasPlated != plated && (heldMain != null || heldOff != null))
            Equip(heldMain, heldOff);

        if (standIn != null)
        {
            standIn.gameObject.SetActive(false);
            Destroy(standIn.gameObject);
            standIn = null;
            if (simpleLod) EnsureStandIn();
        }

        model.localPosition = savedModelPos;
        model.rotation = savedModelRot;
        for (int i = 0; i < humanRestBones.Length; i++)
            if (humanRestBones[i] != null) humanRestBones[i].localRotation = savedRots[i];
        if (hipsBone != null) hipsBone.localPosition = savedHipsPos;

        SyncArmourWeight(a, wearArmour);
        armour?.DriveSitKeys();
        armour?.ResetCloth();
        ApplyVisibility();
    }

    // What an adventurer wears: the school uniform everyone arrives in (author, 2026-11-25 and 2026-11-29) and, over it, the
    // pieces they bought or found. A garment whose slot an armour piece covers is not drawn. Before Build.
    void DressAs(Adventurer a, int seed, bool armoured, GearItem[] pieces = null)
    {
        bool woman = a.Gender == Gender.Female;
        inArmour = armoured;
        garments = a.Civil;
        var armourWorn = armoured ? pieces ?? a.Armour : NoArmour;
        var worn = HeavyArmour.ShownArmour(armourWorn, woman, a.Class); // a dress's legs where it has no one-piece model
        bool Plate(GearSlot slot) => ModelOf(worn[(int)slot]) == ArmourModel.PlateKit;
        bool robe = ModelOf(worn[(int)GearSlot.Chest], woman, a.Class) == ArmourModel.Robe; // it covers the top and a woman's skirt
        bool mageSkirt = ModelOf(worn[(int)GearSlot.Chest], woman, a.Class) == ArmourModel.MageCommon; // the woman's mage tunic covers her skirt too
        // A woman's class or leather set, piece by piece; its skirt or tail under the robe's or mage tunic's would be Cloth under Cloth.
        string[] Extra(GearSlot slot)
        {
            if (slot == GearSlot.Legs && (robe || mageSkirt)) return System.Array.Empty<string>();
            var warrior = HeavyArmour.WarriorPieces(worn[(int)slot], woman, a.Class);
            if (warrior.Length > 0) return warrior;
            var witch = HeavyArmour.WitchPieces(worn[(int)slot], woman, a.Class);
            if (witch.Length > 0) return witch;
            var archer = HeavyArmour.ArcherPieces(worn[(int)slot], woman, a.Class);
            if (archer.Length > 0) return archer;
            var mage = HeavyArmour.MagePieces(worn[(int)slot], woman, a.Class);
            if (mage.Length > 0) return mage;
            string single = HeavyArmour.CranePiece(worn[(int)slot], woman, a.Class) ?? HeavyArmour.LeatherPiece(worn[(int)slot], woman);
            return single != null ? new[] { single } : System.Array.Empty<string>();
        }
        bool Covered(GearSlot slot) => Plate(slot) || Extra(slot).Length > 0 || (slot == GearSlot.Legs && worn[(int)GearSlot.Chest] is { IsDress: true }); // a dress has its own skirt
        if (woman) { crane = worn; craneClass = a.Class; }
        else { manArmour = worn; manClass = a.Class; }
        var uniform = SchoolUniform(woman, new System.Random(seed ^ TuckSeedSalt).Next(2) == 0 && !Covered(GearSlot.Legs) && !robe && !mageSkirt);
        var shown = new System.Collections.Generic.List<string>();
        foreach (var slot in new[] { GearSlot.Chest, GearSlot.Legs, GearSlot.Feet, GearSlot.Hands, GearSlot.Head }) // first: the uniform's waist goes in under the corset
            shown.AddRange(Extra(slot));
        // Their own garment, or the uniform's piece.
        string Own(GearSlot slot) => garments[(int)slot] is { Kind: GearKind.Garment } g ? GarmentStyles.Piece(slot, g.Style, woman) : null;
        if (!Covered(GearSlot.Chest) && !robe) shown.Add(Own(GearSlot.Chest) ?? uniform[0]);
        if (!Covered(GearSlot.Legs) && !((robe || mageSkirt) && woman)) shown.Add(Own(GearSlot.Legs) ?? uniform[1]);
        if (!Covered(GearSlot.Feet)) shown.Add(Own(GearSlot.Feet) ?? uniform[2]);
        if (!Covered(GearSlot.Hands) && Own(GearSlot.Hands) is string ownGloves) shown.Add(ownGloves);
        if (robe) shown.Add(HeavyArmour.RobePieceOf(worn[(int)GearSlot.Chest].Seed, woman));
        wornRobe = robe;
        robeItem = robe ? worn[(int)GearSlot.Chest] : null;
        robeWoman = woman;
        // Brawlers and healers wear cloth too, but not the pointed hat (author, 2026-11-29).
        hat = ModelOf(worn[(int)GearSlot.Head]) == ArmourModel.Hat && a.Class is (AdventurerClass.Sorcerer or AdventurerClass.Warlock) ? worn[(int)GearSlot.Head] : null;
        if (hat != null) shown.Add(HeavyArmour.HatPiece);
        else if (!Covered(GearSlot.Head) && Own(GearSlot.Head) is string ownHat) shown.Add(ownHat);
        civil = shown.ToArray();
        hooded = Extra(GearSlot.Head).Length > 0;
        helmeted = Plate(GearSlot.Head);
        plate = null; // the figure may be redressed without the plates it had
        if (System.Array.Exists(armourWorn, p => ModelOf(p) == ArmourModel.PlateKit))
            plate = piece => GuildBootstrap.SlotForArmourPiece(piece) is GearSlot slot && Plate(slot);
        WearWeight(a);
    }

    void WearWeight(Adventurer a)
    {
        wornWeight = inArmour ? WornArmour.Set(a.Armour).weight : null;
        wornKg = wornWeight == null ? (float?)null : WornArmour.Kg(a.Armour);
    }

    // A piece with no model of its own was put on: only its weight shows, in how the figure moves.
    public void SyncArmourWeight(Adventurer a, bool armoured)
    {
        inArmour = armoured;
        WearWeight(a);
        Load = heldMain != null && Adventurer.CanHold(heldMain, heldOff) ? new Loadout(heldMain, heldOff, wornWeight, armourKg: wornKg).WeightClass : WeightClass.Light;
    }

    static readonly GearItem[] NoArmour = new GearItem[GearTuning.SlotCount];
    bool inArmour = true;
    GearItem[] garments; // set before Build: an adventurer's own civil clothes (null: not an adventurer)
    string[] civil; // set before Build: 3D civil garments worn instead of the class's painted outfit and pieces
    bool bossClothes; // set before Build: the painted zones come from the Boss's garments (ShowBossCivil)
    CharacterLook customLook; // set by CreatePlayer before Build
    Color customHair, customEyes;
    PaintedOutfit paint;      // as the tailor left it, for CreatePlayer to recolour
    static readonly Color PlayerShirt = new Color(0.2f, 0.3f, 0.55f); // the guild's blue

    // A goblin of the arena: the goblin model (HumanBody.Creature), green-skinned (or tinted by its element), holding its real weapons ready.
    // gear: 1 armoured, 2 agile, 4 cowardly, 8 brutish, 16 chief, 32 elite (what each adds is in Tailor.Goblin). eye: glowing eye colour, or yellow.
    public static AdventurerFigure CreateGoblin(Transform root, int seed, Color skin, int gear, Color? eye, Weapon main, Weapon off)
    {
        var f = root.gameObject.AddComponent<AdventurerFigure>();
        f.combatCarry = true;
        f.sheathed = false;
        f.Build(Attire.Goblin, seed, skin, gear, eye);
        f.Rig();
        f.TorsoPitch = 10; // hunched
        f.Equip(main, off);
        f.Tick(0, null, false);
        return f;
    }

    // An adventurer fighting in the arena's duel: dressed by class, rigged and holding its weapons ready, as a goblin is.
    // who: the guild's adventurer it is, with its own body, uniform and worn armour.
    // bandit: a highway robber (errands), dressed in BanditClothes instead of the class's kit; its sex comes from the seed.
    public static AdventurerFigure CreateFighter(Transform root, Attire attire, int seed, Weapon main, Weapon off, Adventurer who = null, bool bandit = false)
    {
        var f = root.gameObject.AddComponent<AdventurerFigure>();
        f.combatCarry = true;
        f.reversedDaggers = attire == Attire.Thief;
        f.sheathed = false; // duelists and companions fight with the weapon out
        if (who != null) f.DressAs(who, seed = LookSeedOf(who), armoured: true);
        Gender? gender = who?.Gender;
        (string Material, Color Dye)[] dyes = null;
        if (bandit && who == null)
        {
            gender = BanditClothes.SexOf(seed);
            (f.civil, dyes) = BanditClothes.For(seed, gender == Gender.Female);
            f.hooded = System.Array.IndexOf(f.civil, BanditClothes.Hood) >= 0; // no hair ribbon or clip under the hood
        }
        f.Build(attire, seed, gender: gender);
        if (dyes != null && f.armour != null)
            foreach (var (material, dye) in dyes) f.armour.Dye(material, dye);
        f.Rig();
        f.Equip(main, off);
        f.Tick(0, null, false);
        return f;
    }

    // Follows the adventurer: rank badge, name tag and the weapons in hand, rebuilt only when they change (loot, defeat, party, rename).
    public void Sync(Adventurer a)
    {
        // Compared by parts: building "World/Real" here ran every frame for every adventurer.
        bool rebuildTag = badgeRank != a.Rank || tagInParty != inParty || tagWorld != a.WorldName || tagKnown != a.RealNameKnown || (a.RealNameKnown && tagReal != a.RealName);
        if (badgeRank != a.Rank)
        {
            badgeRank = a.Rank;
            badge.sharedMaterial = RankFinish(a.Rank).Material;
        }
        if (rebuildTag)
        {
            tagWorld = a.WorldName;
            tagReal = a.RealName;
            tagKnown = a.RealNameKnown;
            tagInParty = inParty;
            if (nameTag) Destroy(nameTag.gameObject);
            nameTag = null;
            string note = (a.RealNameKnown ? a.RealName : "") + (a.RealNameKnown && inParty ? "\n" : "") + (inParty ? "en tu grupo" : "");
            if (a.WorldName != null || inParty) // nothing over someone the player has not met
                nameTag = NameTag.Create(tagRoot, a.WorldName ?? "", a.WorldName == null ? null : a.Rank.ToString(), tagViewer ? NameTag.ViewerColor : NameTag.GuildColor, note);
        }
        if (a.MainHand != heldMain || a.OffHand != heldOff) Equip(a.MainHand, a.OffHand);
    }

    public void Show(bool visible)
    {
        if (shown == visible) return;
        shown = visible;
        ApplyVisibility();
    }

    // Switches between the full figure and a single-mesh stand-in for mid-distance NPCs.
    public void SetLod(bool simple)
    {
        if (simpleLod == simple) return;
        simpleLod = simple;
        if (simple)
        {
            EnsureStandIn();
            standIn.rotation = Quaternion.Euler(0, yaw, 0);
        }
        else
        {
            body.rotation = BodyRotation;
        }
        ApplyVisibility();
    }

    // Far from the view: what is worn changes to its far meshes and its Cloth stops.
    public void SetDistant(bool value)
    {
        if (distant == value) return;
        distant = value;
        if (armour == null) return;
        armour.SetFar(distant);
        if (shown && !simpleLod && GameSettings.EffectiveArmourCloth) armour.FadeCloth(!distant);
    }

    void ApplyVisibility()
    {
        bool fullVisible = shown && !simpleLod;
        if (armour != null)
        {
            if (!fullVisible) armour.SetClothActive(false);
            armour.SetVisible(fullVisible);
        }
        if (model) model.gameObject.SetActive(fullVisible);
        if (armour != null && fullVisible)
        {
            bool clothOn = GameSettings.EffectiveArmourCloth && !distant;
            armour.SetClothActive(clothOn);
            if (clothOn) armour.ResetCloth();
        }
        body.gameObject.SetActive(fullVisible);
        tagRoot.gameObject.SetActive(fullVisible);
        if (standIn) standIn.gameObject.SetActive(shown && simpleLod);
    }

    public void RefreshClothSetting()
    {
        if (armour == null) return;
        bool active = shown && !simpleLod && !distant && GameSettings.EffectiveArmourCloth;
        armour.SetClothActive(active);
    }

    void EnsureStandIn()
    {
        if (standIn) return;
        var go = new GameObject("Silueta", typeof(MeshFilter), typeof(MeshRenderer));
        standIn = go.transform;
        standIn.SetParent(transform, false);
        standIn.localPosition = new Vector3(0, -RootHeight, 0);
        standIn.localScale = Vector3.one * scale;
        go.GetComponent<MeshFilter>().sharedMesh = StandInMesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = StandInMaterial(outfitColor);
    }

    // A small gesture now (a raised hand), e.g. when the receptionist decides.
    public void Gesture() => gesture = 0;

    // Joyful double-arm celebration bounce (promotions, won auctions, tournament victories).
    public void Celebrate(float seconds = 1.8f)
    {
        celebrateTimer = Mathf.Max(celebrateTimer, seconds);
        PlayFaceGesture(1);
    }

    // Turns at once to a world heading in degrees (0: +z), e.g. to stand someone for a picture.
    public void FaceNow(float worldYaw)
    {
        bool jump = Mathf.Abs(Mathf.DeltaAngle(yaw, worldYaw)) > ClothJumpDegrees;
        yaw = targetYaw = worldYaw;
        yawSpeed = 0;
        Tick(0, null, false);
        if (jump && armour != null) armour.ResetCloth(); // a turn in no time threw a robe's slit panels over each other
    }

    const float ClothJumpDegrees = 45f; // smaller ones (the first-person body, every frame) swing the cloth

    // Once per frame after moving. face: what to turn to when standing still (null: keep facing); waiting: in a queue
    // or a party line.
    public void Tick(float dt, Vector3? face, bool waiting)
    {
        Unfollow();
        if (flashIn >= 0f && (flashIn -= dt) < 0f)
        {
            book?.Flash(new Color(0.55f, 0.75f, 1f));
            orb?.Flash();
        }
        var p = EasedPosition(dt);
        var step = p - lastPosition;
        lastPosition = p;
        step.y = 0;
        float speed = dt > 0 ? step.magnitude / dt : 0;
        bool walking = speed > 0.2f;
        if (walking && !(FaceWhileWalking && face != null)) targetYaw = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
        else if (face is Vector3 f)
        {
            var d = f - p;
            if (d.x * d.x + d.z * d.z > 0.01f) targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
        if (dt > 0) yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawSpeed, EaseSeconds > 0f ? EasedTurnSeconds : TurnSeconds, EaseSeconds > 0f ? EasedTurnMax : TurnMax, dt); // frozen (time scale 0): keeps the pose
        if (simpleLod)
        {
            if (standIn) standIn.rotation = Quaternion.Euler(0, yaw, 0);
            return;
        }
        body.rotation = BodyRotation; // world yaw: the root's own rotation plays no part

        walk = Mathf.MoveTowards(walk, walking ? 1 : 0, dt * 5);
        if (walking) moveDir = walk > 0.2f && FaceWhileWalking ? Vector3.MoveTowards(moveDir, step / step.magnitude, StepTurnRate * dt) : step / step.magnitude;
        if (walking)
        {
            phase += step.magnitude / (Rigged ? GaitStride * body.lossyScale.x : StepLength * scale) * Mathf.PI;
            int bucket = Mathf.FloorToInt((phase + Mathf.PI * 0.5f) / Mathf.PI);
            if ((clips == null || clips.LocomotionWeight <= 0.2f) && bucket != lastProceduralStepBucket)
                proceduralStepCount++;
            lastProceduralStepBucket = bucket;
        }
        else if (walk == 0)
        {
            phase = 0;
            lastProceduralStepBucket = 0;
        }
        float swing = Mathf.Sin(phase) * MaxSwing * walk; // > 0: the left leg forward, the right arm forward
        float left = swing * legSwing, right = -swing * legSwing;
        if (Rigged) (left, right) = PlaceLegs();
        else
        {
            legs[1].localRotation = Quaternion.Euler(-left, 0, 0);
            legs[0].localRotation = Quaternion.Euler(-right, 0, 0);
            // The hips dip as the legs open, so both feet stay on the floor (straight legs, no knees).
            walkDrop = HipY * scale * legLength * (1 - Mathf.Cos(Mathf.Abs(left) * Mathf.Deg2Rad));
            body.localPosition = new Vector3(0, -RootHeight - HipY * scale * (1 - legLength) - walkDrop, 0);
        }
        if (EaseSeconds > 0f) body.position += p - transform.position;
        if (flapFront) flapFront.localRotation = Quaternion.Euler(-0.9f * Mathf.Max(0, Mathf.Max(left, right)), 0, 0);
        if (flapBack) flapBack.localRotation = Quaternion.Euler(0.9f * Mathf.Max(0, -Mathf.Min(left, right)), 0, 0);

        // Idle: breathing, a slow sway and a look around. No raised hand in a line: it came for nothing (the author, 2026-12-28).
        float t = (unscaledTime ? Time.unscaledTime : Time.time) + idleSeed;
        float still = 1 - walk;
        float g = 0;
        if (gesture >= 0)
        {
            gesture += dt / 1.4f;
            g = gesture >= 1 ? 0 : Mathf.Sin(gesture * Mathf.PI);
            if (gesture >= 1) gesture = -1;
        }
        float cel = 0f;
        if (celebrateTimer > 0f)
        {
            celebrateTimer = Mathf.Max(0f, celebrateTimer - dt);
            cel = Mathf.Clamp01(celebrateTimer / 0.35f);
        }
        float desiredLookYaw = still * IdleLookDeg * Mathf.Sin(t * 0.31f) * Mathf.Sin(t * 0.13f + 1);
        if (LookTarget is Vector3 lt)
        {
            Vector3 to = lt - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.04f)
            {
                float targetAngle = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                desiredLookYaw = Mathf.Clamp(Mathf.DeltaAngle(yaw, targetAngle), -42f, 42f);
            }
        }
        lookYaw = Mathf.Lerp(lookYaw, desiredLookYaw, dt * 4f);
        float celBounce = cel > 0f ? Mathf.Abs(Mathf.Sin(t * 9f)) * 4f * cel : 0f;
        torso.localRotation = Quaternion.Euler(TorsoPitch + still * 1.2f * Mathf.Sin(t * 1.7f) - celBounce, -swing * 0.12f, TorsoRoll + still * 1.3f * Mathf.Sin(t * 0.6f));
        head.localRotation = Quaternion.Euler(-g * 10 - TorsoPitch * 0.6f + still * 1.5f * Mathf.Sin(t * 1.7f + 0.5f) - cel * 6f, lookYaw, 0);
        for (int i = 0; i < 2; i++)
        {
            Quaternion pose;
            if (reachAt[i] is Vector3 reach) pose = ReachPose(i, reach);
            else if (ArmOverride[i] is Vector3 o) pose = Quaternion.Euler(o);
            else
            {
                float celRaise = cel > 0f ? 142f * cel + Mathf.Sin(t * 10f + i * 1.2f) * 10f * cel : 0f;
                float forward = armPose[i] + (i == 0 ? swing : -swing) * 0.7f * armSwing[i] + (i == 0 ? g * 62 : 0) + celRaise;
                float breath = still * 1.5f * Mathf.Sin(t * 1.7f);
                pose = Quaternion.Euler(-forward, 0, armRoll[i] + (i == 0 ? breath : -breath) + (cel > 0f ? (i == 0 ? 18f : -18f) * cel : 0f));
            }
            if (Rigged) SolveArm(i, pose, dt);
            else arms[i].localRotation = pose;
        }
        if (human != null)
        {
            if (clips != null)
            {
                bool free = Fall == 0f && ArmOverride[0] == null && ArmOverride[1] == null && !Reaching; // combat poses, reaching hands and falls stay procedural
                bool legsFree = Fall == 0f && (!Reaching || aimingBow); // the legs walk on the clip under them, but not under the Boss's own eyes (FirstPersonBody)
                for (int i = 0; i < 2; i++)
                {
                    if (clips.Acting) continue; // the take has the arms: as before it when it ends
                    float guarded = ArmOverride[i] != null || reachAt[i] != null ? 1f : 0f;
                    guard[i] = clips.Weight > 0f && dt > 0f ? Mathf.MoveTowards(guard[i], guarded, dt / FigureClips.BlendTime) : guarded;
                }
                if (human.Jiggle != null) human.Jiggle.ArmsYield = free; // only then do the forearms give way to the bust
                clips.Still(!walking && free);
                // Who turns to where it walks only goes forwards: rounding a corner is no sidestep.
                // Between the clip and the procedural step (sideways, back) the feet keep their beat.
                if (Rigged && walk >= 1f && clips.LocomotionWeight <= 0f) clips.StartPhase((phase / Mathf.PI - 0.5f) * 0.5f + LeftContact);
                bool facing = FaceWhileWalking && face != null;
                clips.Move(walking && legsFree ? speed : 0f, facing ? Vector3.Dot(moveDir, Facing) : 1f, Pace ?? GaitRules.FromSpeed(speed), dt,
                    facing ? Vector3.Dot(moveDir, Quaternion.Euler(0, yaw, 0) * Vector3.right) : 0f);
                if (Rigged && clips.LocomotionWeight >= 1f) phase = ((clips.LocoPhase - LeftContact) * 2f + 0.5f) * Mathf.PI;
                clips.Step(dt);
                clips.SetFall(Fall, Knockdown, Rise);
            }
            if (clips == null || clips.Weight <= 0f) SyncBones();
        }
    }

    void LateUpdate()
    {
        if (human == null || simpleLod || !shown) return;
        if (clips == null || clips.Weight <= 0f) return;
        SyncBones();
        SnapBow();
    }

    const float LeftContact = 0.965f; // of the cycle: the left foot lands, in the three captured takes
    // Per arm, how much a pose from outside (ArmOverride, ReachFor) holds it over a walking clip: 0 the clip's, 1 the pose's.
    readonly float[] guard = new float[2];

    Vector3 EasedPosition(float dt)
    {
        var root = transform.position;
        if (EaseSeconds <= 0f) return root;
        if ((eased - root).sqrMagnitude > EaseTeleport * EaseTeleport)
        {
            easeVelocity = Vector3.zero;
            return eased = lastPosition = root;
        }
        if (dt > 0f) eased = Vector3.SmoothDamp(eased, root, ref easeVelocity, EaseSeconds, float.PositiveInfinity, dt);
        eased.y = root.y;
        return eased = root + Vector3.ClampMagnitude(eased - root, EaseMaxLag);
    }

    static void BlendBone(Transform bone, Quaternion procedural, float w)
    {
        if (bone == null) return;
        bone.rotation = w > 0f ? Quaternion.Slerp(procedural, bone.rotation, w) : procedural;
    }

    // Bone names by side (0 right, 1 left): the per-frame sync and the fall's follow build no strings.
    static readonly string[] UpperArmOf = { "RightUpperArm", "LeftUpperArm" }, LowerArmOf = { "RightLowerArm", "LeftLowerArm" },
        HandOf = { "RightHand", "LeftHand" }, UpperLegOf = { "RightUpperLeg", "LeftUpperLeg" }, LowerLegOf = { "RightLowerLeg", "LeftLowerLeg" },
        FootOf = { "RightFoot", "LeftFoot" };

    void SyncBones()
    {
        Unfollow();
        float w = clips != null ? clips.Weight : 0f;
        // The boots decide the heel pose, not the clips: they all reach the body flat-footed. The women's own takes were made on
        // heels, but their files' rest pose stands on them too, so the Humanoid import leaves nothing of it (measured 2026-12-28:
        // taking 28 degrees off tipped every standing woman's toes up).
        float heelDeg = bootHeelDeg, heelLift = bootHeelLift;
        float lying = clips != null && clips.Falling ? LyingLift * LyingShare(0.4f, 0.8f) * (1f - Risen(0.1f, 0.5f)) : 0f;
        // The procedural step's bob beats at its own pace (one step each GaitStride): under a clip it shook the hips.
        float bob = walkDrop * w;
        model.localPosition = body.localPosition + Vector3.up * (heelLift * human.transform.localScale.y + lying + bob);
        model.rotation = body.rotation;
        if (clips != null && clips.Falling) model.position += body.rotation * (clips.FallOffset * human.transform.lossyScale.y);

        if (hipsBone != null && clips != null && w > 0f)
            hipsBone.localPosition = Vector3.Lerp(clips.RestHipsLocalPosition, hipsBone.localPosition, w);

        BlendBone(hipsBone, hips.rotation * restRel["Hips"], w);
        BlendBone(spineBone, torso.rotation * restRel["Spine"], w);
        float guarding = Mathf.Max(guard[0], guard[1]), over = w - UpperWeight(w, guarding);
        if (w > 0f) clips.EaseTrunk(w - over); // under a guard the chest does not swing with the walk's arms
        if (over > 0f && spineBone) // the fight's lean over the walking trunk
            spineBone.rotation = Quaternion.AngleAxis(TorsoPitch * over, model.right) * Quaternion.AngleAxis(TorsoRoll * over, model.forward) * spineBone.rotation;
        if (w > 0f && clips.GuardShare > 0f && spineBone) // a blow taken and tiredness still bend a trunk held by its stance
            spineBone.rotation = Quaternion.AngleAxis((TorsoPitch - StanceLean) * clips.GuardShare * (1f - guarding), model.right) * spineBone.rotation;
        if (w > 0f && clips.GuardShare > 0f) Suffer(clips.GuardShare * (1f - guarding));
        BlendBone(headBone, head.rotation * restRel["Head"], UpperWeight(w, guarding));
        bowStance = Mathf.MoveTowards(bowStance, drawingBow ? 1f : 0f, Time.deltaTime * BowStanceRate);
        if (bowStance > 0f && spineBone)
        {
            var headWas = headBone ? headBone.rotation : Quaternion.identity;
            spineBone.rotation = Quaternion.AngleAxis((bowHand == 0 ? -1 : 1) * BowStanceYaw * Mathf.SmoothStep(0, 1, bowStance), model.up) * spineBone.rotation;
            if (headBone) headBone.rotation = headWas;
        }
        for (int i = 0; i < 2; i++)
        {
            float armW = UpperWeight(w, guard[i]);
            BlendBone(upperArmBones[i], arms[i].rotation * restRel[UpperArmOf[i]], armW);
            var lowerArmProxy = Rigged ? forearms[i] : arms[i];
            if (!Rigged) hands[i].localRotation = wrist[i]; // the fist turned to its grip (GripTurn)
            BlendBone(lowerArmBones[i], lowerArmProxy.rotation * Quaternion.Euler(-elbowBend[i], 0, 0) * restRel[LowerArmOf[i]], armW);
            BlendBone(handBones[i], hands[i].rotation * restRel[HandOf[i]], armW);

            BlendBone(upperLegBones[i], legs[i].rotation * restRel[UpperLegOf[i]], w);
            var lowerLegProxy = Rigged ? knees[i] : legs[i];
            BlendBone(lowerLegBones[i], lowerLegProxy.rotation * restRel[LowerLegOf[i]], w);
            var footProxy = Rigged ? feet[i] : (Rigged ? knees[i] : legs[i]);
            BlendBone(footBones[i], footProxy.rotation * restRel[FootOf[i]], w);
            if (Mathf.Abs(heelDeg) > HeelEpsilon && footBones[i] && toeBones[i])
            {
                // About the body's left-right axis: + tips the forward-pointing toes down; the toes bend back up to the floor.
                if (w <= 0f) toeBones[i].localRotation = toeRest[i]; // procedural: the toes start from their rest
                footBones[i].rotation = Quaternion.AngleAxis(heelDeg, model.right) * footBones[i].rotation;
                toeBones[i].rotation = Quaternion.AngleAxis(-heelDeg, model.right) * toeBones[i].rotation;
            }
        }
        if (w > 0f) ApplyStrideYaw(w * clips.LocomotionWeight);
        if (w > 0f) StyleGait(w * clips.LocomotionWeight);
        if (w > 0f) Crouch(w * clips.GuardWalk, w * clips.GuardShare * distress);
        if (w > 0f) Ground();
        else if (!solesKnown && walk <= 0f && Fall == 0f) LearnSoles();
        if (clips != null && clips.Falling)
        {
            PlantFeet(); // before the leg pieces follow the bones
            FollowBones(clips.FallWeight);
        }
        else if (w > 0f) FollowLegs(w);
        for (int i = 0; i < 2; i++)
        {
            if (handBones[i])
            {
                if (w > 0f) hands[i].rotation = handBones[i].rotation * Quaternion.Inverse(restRel[HandOf[i]]);
                else if (!Rigged) hands[i].localRotation = wrist[i];
                hands[i].position = handBones[i].position + hands[i].rotation * Vector3.down * PalmOffset;
            }
            BraceShield(i);
            PlaceShield(i);
        }
        ThumbForward();
        AimSpear();
        StandHeld();
        // A fighting fist never sinks into its own body: the takes, made on a slim body, brought the goblins' fists into the
        // belly (a club's handle and a dagger through it at the end of a blow: 2026-12-09). The shield's has its own (PlaceShield).
        if (combatCarry)
            for (int i = 0; i < 2; i++)
            {
                if (heldShield[i] != null || !HandHolds(i)) continue;
                var clear = WeaponClear(i);
                // Walking in a stance the hips turn under the fist: it gives way over a moment, not in a frame.
                if (clips != null && clips.GuardShare > 0f) { if (Time.deltaTime > 0f) clear = Vector3.SmoothDamp(fistGave[i], clear, ref fistGaveSpeed[i], FistGiveSeconds); else clear = fistGave[i]; }
                else fistGaveSpeed[i] = Vector3.zero;
                fistGave[i] = clear;
                if (clear.sqrMagnitude > 1e-6f) FistOut(i, clear);
            }
        if (clips != null && clips.Falling) RestOnFloor();
        SheathReach();
        HangQuiver();
        if (w > 0f && !clips.Falling) SteadyCarried(w); // falling, what the hands hold goes down with them
    }

    // The clips' weight over an arm (or the head): under a guard only what is not the walk keeps it (a take, a dash, a stance).
    float UpperWeight(float w, float guarded) => clips == null ? w : Mathf.Lerp(w, clips.WeightOverWalk, guarded);

    // ---------- Lying on the floor ----------
    const float LyingLift = 0.04f; // m: the take's mannequin is thinner than these bodies, whose backs sank this much
    // 0..1 as the fall goes from `from` to `to`.
    float LyingShare(float from, float to) => Mathf.SmoothStep(0f, 1f, (Fall - from) / (to - from));
    // The same for the get-up.
    float Risen(float from, float to) => Mathf.SmoothStep(0f, 1f, (Rise - from) / (to - from));

    // ---------- Clothes on the procedural nodes during a fall ----------
    // Sleeves' pads, bracers, leg pieces and flaps hang from the procedural pivots, which stay standing: while falling the pivots
    // go where the bones go. Unfollow puts them back before anything reads or poses them again.
    readonly List<(Transform node, Vector3 position, Quaternion rotation)> followed = new List<(Transform, Vector3, Quaternion)>();

    void FollowBones(float w)
    {
        Follow(hips, "Hips", hipsBone, w); // parents before their children
        for (int i = 0; i < 2; i++)
        {
            Follow(arms[i], UpperArmOf[i], upperArmBones[i], w);
            Follow(forearms[i], LowerArmOf[i], lowerArmBones[i], w);
        }
        FollowLegs(w);
    }

    // The knee cops are all a VRoid leg hangs from its pivots: with one pivot for the whole leg they ride the shin.
    void FollowLegs(float w)
    {
        for (int i = 0; i < 2; i++)
        {
            if (!Rigged)
            {
                Follow(legs[i], LowerLegOf[i], lowerLegBones[i], w, kneeFromPivot[i]);
                continue;
            }
            Follow(legs[i], UpperLegOf[i], upperLegBones[i], w);
            Follow(knees[i], LowerLegOf[i], lowerLegBones[i], w, kneeFromPivot[i]);
            Follow(feet[i], FootOf[i], footBones[i], w);
        }
    }

    readonly Vector3[] kneeFromPivot = new Vector3[2]; // at rest, from the pivot a leg piece hangs from to the real knee, in its axes

    void Follow(Transform node, string boneName, Transform bone, float w, Vector3 offset = default)
    {
        if (!node || !bone) return;
        followed.Add((node, node.localPosition, node.localRotation));
        var turn = bone.rotation * Quaternion.Inverse(restRel[boneName]);
        node.SetPositionAndRotation(Vector3.Lerp(node.position, bone.position - turn * offset, w), Quaternion.Slerp(node.rotation, turn, w));
    }

    void Unfollow()
    {
        for (int i = followed.Count - 1; i >= 0; i--)
        {
            var (node, position, rotation) = followed[i];
            if (!node) continue;
            node.localPosition = position;
            node.localRotation = rotation;
        }
        followed.Clear();
    }

    // On the floor a hand presses the ground with a blade in it: what the hands hold turns up about the fist until none of it
    // is under the floor. Put back with the pivots (Unfollow).
    const float WeaponClearance = 0.01f; // m above the floor
    const int RestPasses = 2;            // lifting the lowest point can leave another one under
    // Each held weapon's readable meshes and their vertices, read once (cleared by Equip): a fall reads them every frame.
    readonly Dictionary<GameObject, (Transform part, Vector3[] verts)[]> heldVertices = new Dictionary<GameObject, (Transform, Vector3[])[]>();

    (Transform part, Vector3[] verts)[] HeldVertices(GameObject go)
    {
        if (heldVertices.TryGetValue(go, out var cached)) return cached;
        var parts = new List<(Transform, Vector3[])>();
        foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
            if (filter.sharedMesh && filter.sharedMesh.isReadable) parts.Add((filter.transform, filter.sharedMesh.vertices));
        return heldVertices[go] = parts.ToArray();
    }

    void RestOnFloor()
    {
        float floor = FloorY + WeaponClearance;
        foreach (var go in held)
        {
            if (!go) continue;
            var t = go.transform;
            int hand = t.IsChildOf(hands[0]) ? 0 : t.IsChildOf(hands[1]) ? 1 : -1;
            if (hand < 0 || t == heldShield[hand]) continue;
            followed.Add((t, t.localPosition, t.localRotation));
            var grip = hands[hand].position;
            for (int pass = 0; pass < RestPasses; pass++)
            {
                var lowest = new Vector3(0f, floor, 0f);
                foreach (var (part, verts) in HeldVertices(go))
                {
                    if (!part) continue;
                    var toWorld = part.localToWorldMatrix;
                    foreach (var v in verts)
                    {
                        var p = toWorld.MultiplyPoint3x4(v);
                        if (p.y < lowest.y) lowest = p;
                    }
                }
                if (lowest.y >= floor) break;
                var from = lowest - grip;
                float length = from.magnitude, up = Mathf.Clamp(floor - grip.y, -length, length);
                var flat = new Vector3(from.x, 0f, from.z);
                if (length < 1e-3f || flat.sqrMagnitude < 1e-6f) break;
                var to = flat.normalized * Mathf.Sqrt(length * length - up * up) + Vector3.up * up;
                var turn = Quaternion.FromToRotation(from, to);
                t.SetPositionAndRotation(grip + turn * (t.position - grip), turn * t.rotation);
            }
        }
    }

    // ---------- Class, load and sex over the captured locomotion ----------
    // Every body walks, trots and runs on the same captured takes (FigureClips.Captured*); the trunk and arms tell who it is.
    // Degrees: lean tips the trunk forward (half of it walking, runLean when running); elbows opens the upper arms from the
    // sides (− keeps them in); armsBack swings both arms behind while running (the thief's low dash). A heavy load (armour and
    // weapons past CombatTuning.HeavyFrom, the combat rule) runs heavy whatever the class: a light warrior runs light.
    // Women: elbows in and the pelvis rolling each stride.
    static readonly Dictionary<string, (float lean, float runLean, float elbows, float armsBack)> ClassGait =
        new Dictionary<string, (float, float, float, float)>
    {
        ["Ladron"] = (9f, 26f, -5f, 60f),    // low and forward; running, arms swept back
        ["Arquero"] = (3f, 6f, 0f, 0f),
        ["Lanzador"] = (0f, 0f, 0f, 0f),     // upright; zero inward pull so hands clear robes and skirts
    };
    static readonly (float lean, float runLean, float elbows, float armsBack) HeavyGait = (-4f, -4f, 16f, 0f); // upright, elbows out round the plate
    const float FemaleElbows = 6f, FemaleSway = 6f, WalkLeanShare = 0.5f;
    // A woman in a Cloth skirt walks with the elbows out instead of in: on the captured takes the hands swept the skirt
    // (up to 5 particles inside a hand in 330 of 433 frames, book 19); FemaleKitArmSpread only reaches the procedural pose.
    const float SkirtElbows = 12f;
    float hipsOut; // degrees more over wide hips in plates (HeavyArmour.HipsOut)

    // The weight class of what this figure wears and holds (Loadout.WeightClass): Equip guesses it from the weapons as combat
    // does; the Boss's body takes its real loadout.
    public WeightClass Load { get; set; }

    void ApplyStrideYaw(float k)
    {
        if (k <= 0f || clips == null || hipsBone == null || spineBone == null) return;
        float yawDeg = clips.StrideYaw * k;
        if (Mathf.Abs(yawDeg) <= 0.01f) return;
        // Preserve world-space arm rotations when arms are driven by combat/first-person reach so torso counter-twist never warps them.
        Quaternion arm0 = upperArmBones[0] ? upperArmBones[0].rotation : Quaternion.identity;
        Quaternion arm1 = upperArmBones[1] ? upperArmBones[1].rotation : Quaternion.identity;
        // Turn the hips and legs toward the travel direction (orientation warping), then counter-rotate the spine/chest
        // so the upper body, arms, weapon and head still face the camera/target.
        hipsBone.rotation = Quaternion.AngleAxis(yawDeg, model.up) * hipsBone.rotation;
        if (chestBone != null)
        {
            spineBone.rotation = Quaternion.AngleAxis(-yawDeg * 0.45f, model.up) * spineBone.rotation;
            chestBone.rotation = Quaternion.AngleAxis(-yawDeg * 0.55f, model.up) * chestBone.rotation;
        }
        else
        {
            spineBone.rotation = Quaternion.AngleAxis(-yawDeg, model.up) * spineBone.rotation;
        }
        if (upperArmBones[0] && guard[0] > 0.05f) upperArmBones[0].rotation = Quaternion.Slerp(upperArmBones[0].rotation, arm0, guard[0]);
        if (upperArmBones[1] && guard[1] > 0.05f) upperArmBones[1].rotation = Quaternion.Slerp(upperArmBones[1].rotation, arm1, guard[1]);
    }

    bool reversedDaggers;

    // ---------- Hurt in a fight ----------
    // 0 (fine) to 1 (about to fall): set by who owns the figure, taken up over a moment. Over the class's stance the breath
    // turns into panting, the trunk bows and the knees give, the hands shake, and the stance itself beats faster (FigureClips).
    public float Distress;
    float distress, pantPhase;
    const float DistressSeconds = 0.6f, SagDrop = 0.055f, BowDeg = 13f;
    const float PantCalm = 6.5f, PantWorst = 11f; // rad/s: one breath a second, to nearly two

    void Suffer(float k)
    {
        distress = Mathf.Lerp(distress, Distress, 1f - Mathf.Exp(-Time.deltaTime / DistressSeconds));
        clips.Distress = distress;
        k *= distress;
        if (k <= 0.001f || !spineBone) return;
        pantPhase += Mathf.Lerp(PantCalm, PantWorst, distress) * Time.deltaTime;
        float Pant(float lag) => Mathf.Sin(pantPhase - lag + 0.5f * Mathf.Sin(pantPhase - lag)); // in quicker than out
        // Two beats that never line up: a shake, not a hum.
        float Shake(float seed) => (Mathf.PerlinNoise(Time.time * 9f, idleSeed + seed) - 0.5f) * 2f;
        var (_, heave, shake) = clips.DistressStyle;
        var headWas = headBone ? headBone.rotation : Quaternion.identity;
        spineBone.rotation = Quaternion.AngleAxis((BowDeg - heave * Pant(0f)) * k, model.right) * spineBone.rotation;
        for (int i = 0; i < 2; i++)
        {
            if (upperArmBones[i]) // the shoulders open and rise with the chest, a moment later
                upperArmBones[i].rotation = Quaternion.AngleAxis((i == 0 ? 1f : -1f) * heave * 0.6f * Pant(0.7f) * k, model.forward) * upperArmBones[i].rotation;
            if (lowerArmBones[i])
                lowerArmBones[i].rotation = Quaternion.Euler(shake * k * Shake(i * 7f), shake * k * Shake(3f + i * 7f), 0f) * lowerArmBones[i].rotation;
        }
        // The eyes stay on the enemy: the head gives up only part of the bow, and nods with the breath.
        if (headBone) headBone.rotation = Quaternion.AngleAxis((BowDeg * 0.35f - heave * 0.35f * Pant(1.1f)) * k, model.right) * headWas;
    }

    public const float StanceLean = 10f;  // deg of TorsoPitch a fighter at ease has (GoblinBody.Pose): the stance brings its own

    // Walking in a fighting stance: the captured legs under lowered hips, each foot kept where the take puts it.
    // sag: hurt, the knees give a little, standing too.
    void Crouch(float k, float sag)
    {
        if ((k <= 0f && sag <= 0f) || hipsBone == null || spineBone == null) return;
        var gait = clips.FightingGait;
        float drop = Mathf.Lerp(gait.trot, gait.walk, clips.PaceShare(Gait.Walk)) * k + SagDrop * sag;
        drop *= human.transform.lossyScale.y;
        crouchFoot[0] = (footBones[0].position, footBones[0].rotation);
        crouchFoot[1] = (footBones[1].position, footBones[1].rotation);
        hipsBone.position += Vector3.down * drop;
        for (int i = 0; i < 2; i++)
        {
            Transform upper = upperLegBones[i], lower = lowerLegBones[i], foot = footBones[i];
            Vector3 hip = upper.position, knee = lower.position, ankle = foot.position;
            // The knee bends the way the leg already points: ahead, turned with the hips.
            var (bent, end) = TwoBoneIk.Solve(hip, crouchFoot[i].at, knee - (hip + ankle) * 0.5f + hipsForward() * (0.1f * Mathf.Max(k, 0f)), (knee - hip).magnitude, (ankle - knee).magnitude);
            upper.rotation = Quaternion.FromToRotation(knee - hip, bent - hip) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(foot.position - lower.position, end - lower.position) * lower.rotation;
            foot.rotation = crouchFoot[i].turn;
        }
        spineBone.rotation = Quaternion.AngleAxis(gait.turn * k, model.up) * Quaternion.AngleAxis(gait.pitch * k, model.right) * spineBone.rotation;
        Vector3 hipsForward() => Quaternion.AngleAxis(clips.StrideYaw, model.up) * model.forward;
    }
    const float FistGiveSeconds = 0.3f;
    readonly Vector3[] fistGave = new Vector3[2], fistGaveSpeed = new Vector3[2];
    readonly (Vector3 at, Quaternion turn)[] crouchFoot = new (Vector3, Quaternion)[2];

    void StyleGait(float k)
    {
        if (k <= 0f || clips == null || hipsBone == null || spineBone == null) return;
        var g = Load == WeightClass.Heavy ? HeavyGait : clips.RunGait != null && ClassGait.TryGetValue(clips.RunGait, out var c) ? c : default;
        float running = clips.PaceShare(Gait.Run); // blended as the takes are: at once, the trunk jumped 16 degrees in a frame
        float lean = Mathf.Lerp(g.lean * Mathf.Lerp(1f, WalkLeanShare, clips.PaceShare(Gait.Walk)), g.runLean, running);
        if (clips.MovingBackward) lean *= 0.25f;
        float elbows = g.elbows + (human.Female && armour != null && armour.HasCloth ? SkirtElbows : human.Female ? FemaleElbows : 0f) + hipsOut;
        float armsBack = running * g.armsBack;
        float sway = human.Female ? -FemaleSway * Mathf.Sin(2f * Mathf.PI * clips.LocoPhase) : 0f; // the captured takes start on the left foot: the right hip drops first
        if (sway != 0f)
        {
            var roll = Quaternion.AngleAxis(sway * k, model.forward);
            var back = Quaternion.Inverse(roll);
            hipsBone.rotation = roll * hipsBone.rotation;
            spineBone.rotation = back * spineBone.rotation;
            for (int i = 0; i < 2; i++) if (upperLegBones[i]) upperLegBones[i].rotation = back * upperLegBones[i].rotation;
        }
        if (lean != 0f) spineBone.rotation = Quaternion.AngleAxis(lean * k, model.right) * spineBone.rotation;
        for (int i = 0; i < 2; i++) // 0 the right arm
        {
            float arm = k * (1f - guard[i]); // a guard is posed whole
            if (upperArmBones[i] && (elbows != 0f || armsBack != 0f))
                upperArmBones[i].rotation = Quaternion.AngleAxis(armsBack * arm, model.right) // + swings a hanging arm behind
                    * Quaternion.AngleAxis((i == 0 ? elbows : -elbows) * arm, model.forward) * upperArmBones[i].rotation;
        }
    }

    // ---------- Feet on the floor under clips ----------
    // The clips are baked on one body in one pair of boots; this figure has its own legs, soles and heels. Where each sole
    // touches the floor is learnt from the procedural standing pose (which stands on the floor), and under a clip the body is
    // raised as much as the lowest sole would sink, never lowered: a run's flight stays in the air.

    // Per foot, on the floor at rest: under the back of the heel and under the ankle (Foot bone space), under the ball and at
    // the tip of the toes (Toes bone space). A pointed foot stabs with the tip, a landing heel with its back edge.
    readonly Vector3[] heelSole = new Vector3[2], heelBack = new Vector3[2], ballSole = new Vector3[2], toeTip = new Vector3[2];
    const float HeelBackShare = 0.3f, ToeTipShare = 0.5f; // of the ankle-to-ball length, behind the ankle and ahead of the ball
    const float HeelBootToeShare = 0.9f; // the women's plate sabaton runs further ahead: its tip sank 3 cm with 0.5 on a pointed run
    bool solesKnown;
    // The standing feet (body space) and toes, learnt with the soles: where a get-up puts them down.
    readonly Vector3[] stanceAnkle = new Vector3[2];
    readonly Quaternion[] stanceFoot = new Quaternion[2], stanceToes = new Quaternion[2];
    public float GroundLift { get; private set; } // m the body was raised this frame, for the tests

    float FloorY => transform.position.y - RootHeight;

    void LearnSoles()
    {
        for (int i = 0; i < 2; i++) if (!footBones[i] || !toeBones[i]) return;
        float floor = FloorY;
        for (int i = 0; i < 2; i++)
        {
            var ankle = footBones[i].position;
            var ball = toeBones[i].position;
            var along = new Vector3(ball.x - ankle.x, 0f, ball.z - ankle.z);
            stanceAnkle[i] = Quaternion.Inverse(body.rotation) * (ankle - transform.position);
            stanceFoot[i] = Quaternion.Inverse(body.rotation) * footBones[i].rotation;
            stanceToes[i] = toeBones[i].localRotation;
            var pivot = Rigged ? knees[i] : legs[i];
            if (pivot && lowerLegBones[i]) kneeFromPivot[i] = Quaternion.Inverse(pivot.rotation) * (lowerLegBones[i].position - pivot.position);
            heelSole[i] = footBones[i].InverseTransformPoint(new Vector3(ankle.x, floor, ankle.z));
            ballSole[i] = toeBones[i].InverseTransformPoint(new Vector3(ball.x, floor, ball.z));
            heelBack[i] = footBones[i].InverseTransformPoint(new Vector3(ankle.x, floor, ankle.z) - along * HeelBackShare);
            toeTip[i] = toeBones[i].InverseTransformPoint(new Vector3(ball.x, floor, ball.z) + along * (heels ? HeelBootToeShare : ToeTipShare));
        }
        solesKnown = true;
    }

    void Ground()
    {
        GroundLift = 0f;
        if (!solesKnown) return;
        float lowest = float.MaxValue;
        for (int i = 0; i < 2; i++)
        {
            lowest = Mathf.Min(lowest, Mathf.Min(footBones[i].TransformPoint(heelSole[i]).y, footBones[i].TransformPoint(heelBack[i]).y));
            lowest = Mathf.Min(lowest, Mathf.Min(toeBones[i].TransformPoint(ballSole[i]).y, toeBones[i].TransformPoint(toeTip[i]).y));
        }
        GroundLift = Mathf.Max(0f, FloorY - lowest) * clips.GaitShare;
        if (GroundLift > 0f) model.position += Vector3.up * GroundLift;
    }

    // How far a foot's sole reaches under the floor (m; negative: above it).
    float Sink(int i) => FloorY - Mathf.Min(
        Mathf.Min(footBones[i].TransformPoint(heelSole[i]).y, footBones[i].TransformPoint(heelBack[i]).y),
        Mathf.Min(toeBones[i].TransformPoint(ballSole[i]).y, toeBones[i].TransformPoint(toeTip[i]).y));

    // The fall and get-up takes are another body's: here a foot ends under the floor, and getting up the feet cross each other.
    // The body rises until the shallower foot stands on the floor (neither floats) and the deeper leg bends up to it; as the
    // figure comes to stand, each leg takes its foot to the standing spot and angle.
    const float StanceFrom = 0.45f, StanceTo = 0.72f; // of the rise
    void PlantFeet()
    {
        if (!solesKnown) return;
        float lift = Mathf.Max(0f, Mathf.Min(Sink(0), Sink(1))), stand = Risen(StanceFrom, StanceTo);
        model.position += Vector3.up * lift;
        for (int i = 0; i < 2; i++)
        {
            float sink = Mathf.Max(0f, Sink(i));
            Transform upper = upperLegBones[i], lower = lowerLegBones[i], foot = footBones[i];
            if ((sink <= 0f && stand <= 0f) || !upper || !lower) continue;
            Vector3 hip = upper.position, knee = lower.position, ankle = foot.position;
            var target = Vector3.Lerp(ankle + Vector3.up * sink, transform.position + body.rotation * stanceAnkle[i], stand);
            var angle = Quaternion.Slerp(foot.rotation, body.rotation * stanceFoot[i], stand);
            var pole = Vector3.Slerp((knee - hip).normalized, body.forward, stand);
            var (bent, end) = TwoBoneIk.Solve(hip, target, pole, (knee - hip).magnitude, (ankle - knee).magnitude);
            upper.rotation = Quaternion.FromToRotation(knee - hip, bent - hip) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(foot.position - lower.position, end - lower.position) * lower.rotation;
            foot.rotation = angle;
            toeBones[i].localRotation = Quaternion.Slerp(toeBones[i].localRotation, stanceToes[i], stand);
        }
    }

    // ---------- What the hands carry under clips ----------
    // A clip swings the arm much more than the procedural carry it was tilted for: a blade carried low would stab the floor and
    // a staff would lever about. Under a clip they keep their body-space carry (a blade re-tilted each frame so its tip clears
    // the floor), turning about the grip, which stays in the fist.

    struct Carried
    {
        public Transform T;
        public int Hand;
        public Vector3 Grip;     // in the weapon (metres)
        public Quaternion Want;  // body space; for a low blade, without its tilt
        public float Reach;      // low blade: grip to tip (metres); 0 for an upright carry
    }

    readonly List<Carried> carried = new List<Carried>();
    const float TipClearance = 0.20f; // m the tip of a blade carried low stays above the floor (including at a 4.4 m/s run)
    const float CarryTakeOver = 4f;   // the steady carry is whole by a quarter of the clip's blend-in, before the swing reaches the floor

    // Standing and walking hang the hands palm back, and the fighting arms' poses turn the fist the same way, so a weapon
    // gripped out of the thumb side (combatCarry) pointed across the body and into a leg (the author, 2026-12-06: a knight's
    // mace and the goblins'). Out of a blow (SteadyGrip) the forearm turns until the weapon points ahead, half in the forearm
    // and half at the wrist; the fist and what it holds turn with it.
    const float CombatTwistMax = 120f; // degrees
    const float SteadyGripRate = 6f;   // per second, easing in and out of a blow
    public bool SteadyGrip = true;      // set by the body: false while it winds up, strikes or recovers
    float steadyGrip = 1f;
    readonly Transform[] combatHeld = new Transform[2]; // the weapon each hand holds in the fighting grip
    readonly (Vector3 grip, Vector3 butt)[] heldGrip = new (Vector3, Vector3)[2]; // in the weapon's own space (Hold)

    void ThumbForward()
    {
        float target = combatCarry && SteadyGrip && !(clips != null && (clips.Acting || clips.Casting || clips.Falling || clips.InFightingStance)) ? 1f : 0f; // a stance's fist is keyed
        steadyGrip = Mathf.MoveTowards(steadyGrip, target, Time.deltaTime * SteadyGripRate);
        if (steadyGrip <= 0f) return;
        for (int i = 0; i < 2; i++)
        {
            var weapon = combatHeld[i];
            if (!weapon || !lowerArmBones[i] || !handBones[i]) continue;
            var pivot = lowerArmBones[i].position;
            var axis = (handBones[i].position - pivot).normalized;
            var blade = Vector3.ProjectOnPlane(weapon.up, axis); // the length of the weapon (WeaponModel's up)
            var ahead = Vector3.ProjectOnPlane(model.forward, axis);
            if (blade.sqrMagnitude < 1e-6f || ahead.sqrMagnitude < 1e-6f) continue;
            float turn = Mathf.Clamp(Vector3.SignedAngle(blade, ahead, axis), -CombatTwistMax, CombatTwistMax) * steadyGrip;
            var half = Quaternion.AngleAxis(turn * 0.5f, axis);
            lowerArmBones[i].rotation = half * lowerArmBones[i].rotation;
            handBones[i].rotation = half * handBones[i].rotation;
            var whole = half * half;
            hands[i].SetPositionAndRotation(pivot + whole * (hands[i].position - pivot), whole * hands[i].rotation);
        }
    }

    // A spear levelled at the hip (Carry.Forward) keeps the fist's turn, and the takes' lunges (made for a blade) and the
    // procedural thrust turn the fist so it pointed back or at the floor while the goblin lunged (the author, 2026-12-06).
    // Through a blow (not SteadyGrip) the wrist turns it level and ahead, so the thrust runs along it.
    const float SpearAimRate = 8f; // per second, easing in and out of a blow
    float spearAim;
    readonly Transform[] levelled = new Transform[2]; // the spear or dagger each hand holds aimed ahead through a blow
    readonly bool[] shaft = new bool[2]; // a spear's: the other hand takes it too

    void AimSpear()
    {
        float target = !SteadyGrip && !(clips != null && clips.Falling) ? 1f : 0f;
        spearAim = Mathf.MoveTowards(spearAim, target, Time.deltaTime * SpearAimRate);
        if (spearAim <= 0f) return;
        var ahead = Vector3.ProjectOnPlane(model.forward, Vector3.up).normalized;
        for (int i = 0; i < 2; i++)
        {
            var spear = levelled[i];
            if (!spear || !handBones[i]) continue;
            var turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(spear.up, ahead), spearAim); // up: its length, tip first
            var wristAt = handBones[i].position;
            handBones[i].rotation = turn * handBones[i].rotation;
            hands[i].SetPositionAndRotation(wristAt + turn * (hands[i].position - wristAt), turn * hands[i].rotation);
        }
        // The free hand takes the shaft behind the fist, as a spear is thrust two-handed (the take, made for a blade, flung
        // the free arm out like a wing: the author, 2026-12-09).
        for (int i = 0; i < 2; i++)
            if (levelled[i] && shaft[i] && human != null) TakeShaft(1 - i, levelled[i], i);
    }

    const float ShaftReach = 1.2f; // upper-arm lengths behind the other fist where the free hand takes the shaft
    readonly bool[] shaftFist = new bool[2]; // the free hand closed for the shaft

    bool HandHolds(int h)
    {
        foreach (var g in held) if (g && g.transform.IsChildOf(hands[h])) return true;
        return false;
    }

    void TakeShaft(int o, Transform spear, int i)
    {
        Transform upper = upperArmBones[o], lower = lowerArmBones[o], hand = handBones[o];
        if (!upper || !lower || !hand || HandHolds(o)) return;
        if (!shaftFist[o]) { CurlFist(o, true, new WeaponModel.Grip(Vector3.zero, ThinGripRadius)); shaftFist[o] = true; }
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
        var axis = spear.up; // its length, tip first
        var at = hands[i].TransformPoint(FistHole(i)) - axis * (ShaftReach * a);
        // The fist's hole along the shaft as the other fist's, mirrored: both thumbs toward the tip.
        var holeAxis = Vector3.Scale(Quaternion.Inverse(hands[i].rotation) * axis, new Vector3(-1, 1, 1));
        var bend = (o == 0 ? 1 : -1) * model.right - model.up; // the elbow out and down
        float w = spearAim;
        var upperTo = upper.rotation;
        var lowerTo = lower.rotation;
        var handTo = hand.rotation;
        for (int pass = 0; pass < 2; pass++) // the second pass corrects for where the turned fist's hole ends up
        {
            var hole = hands[o].TransformPoint(FistHole(o)) - hand.position;
            var (elbow, end) = TwoBoneIk.Solve(upper.position, at - hole, bend, a, b);
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation;
            hands[o].rotation = hand.rotation * Quaternion.Inverse(restRel[HandBoneNames[o]]);
            hand.rotation = Quaternion.FromToRotation(hands[o].rotation * holeAxis, axis) * hand.rotation;
            hands[o].rotation = hand.rotation * Quaternion.Inverse(restRel[HandBoneNames[o]]);
            hands[o].position = hand.position + hands[o].rotation * Vector3.down * PalmOffset;
        }
        // Eased in and out with the aim.
        upper.rotation = Quaternion.Slerp(upperTo, upper.rotation, w);
        lower.rotation = Quaternion.Slerp(lowerTo, lower.rotation, w);
        hand.rotation = Quaternion.Slerp(handTo, hand.rotation, w);
        hands[o].rotation = hand.rotation * Quaternion.Inverse(restRel[HandBoneNames[o]]);
        hands[o].position = hand.position + hands[o].rotation * Vector3.down * PalmOffset;
    }

    // In a class's stance a staff, a bow, a sceptre and a focus stand as they are used, the bow's string towards the archer and
    // the other hand on it. The hand turns with what it holds, the handle through the fist as gripped (turned on its own, the
    // bow lay across the fingers: the author, 2026-12-28). A blow, a spell or a shot takes them over.
    readonly List<(Carried c, Vector3 home)> stood = new List<(Carried, Vector3)>();
    float standing;
    bool nocking;
    const float StandRate = 3.5f;
    const float SceptreLean = 22f, BowCant = 16f; // degrees they lean out, clear of the face
    const float StaffFootGap = 0.06f, StaffMaxSlide = 0.8f; // m
    void StandHeld()
    {
        bool on = clips != null && clips.InFightingStance && !clips.Acting && !clips.Casting && !aimingBow && !clips.Falling && ArmOverride[0] == null && ArmOverride[1] == null; // a blow posed by code moves the arms
        standing = Mathf.MoveTowards(standing, on ? 1f : 0f, Time.deltaTime * StandRate);
        float k = clips == null ? 0f : Mathf.SmoothStep(0f, 1f, standing) * clips.GuardShare;
        bool archer = false;
        foreach (var (c, home) in stood)
        {
            if (c.T == null) continue;
            c.T.localPosition = home; // a staff slides back up for its spells
            if (k <= 0f) continue;
            int h = c.Hand;
            bool bow = bowString && bowString.isActiveAndEnabled && bowHand == h;
            float lean = (clips.Stance == FigureClips.HealerStance ? SceptreLean : bow ? BowCant : 0f) * (h == 0 ? -1f : 1f);
            var want = body.rotation * Quaternion.AngleAxis(lean, Vector3.forward) * c.Want;
            var turn = want * Quaternion.Inverse(Quaternion.Inverse(hands[h].rotation) * c.T.rotation);
            HoldAt(h, FistWorld(h), turn, k);
            if (bow)
            {
                archer = true;
                // Hooked on the finger joints: the middle of the fist (a circle through them) jumps while the fingers are nearly straight.
                HoldAt(1 - h, bowString.RestNockWorld, Quaternion.LookRotation(Vector3.up, -body.forward), k, Vector3.Lerp(FistHole(1 - h, 1), FistHole(1 - h), 0.3f));
            }
            // The mage's staff slides down through the fist until its foot is just off the floor.
            if (clips.Stance != FigureClips.MageStance) continue;
            float foot = float.PositiveInfinity;
            foreach (var r in c.T.GetComponentsInChildren<MeshRenderer>()) foot = Mathf.Min(foot, r.bounds.min.y);
            float drop = foot - FloorY - StaffFootGap;
            if (drop > 0f && drop < StaffMaxSlide) c.T.position += Vector3.down * (drop * k);
        }
        bool fingers = archer && k > 0.5f;
        if (fingers == nocking) return;
        nocking = fingers;
        if (!drawingBow) CurlFist(1 - bowHand, nocking); // on the string
    }

    // The real arm with its fist's hole at a world point, for this frame only.
    void HoldAt(int i, Vector3 fist, Quaternion turn, float weight, Vector3? hole = null)
    {
        var (at, was) = (reachAt[i], reachTurn[i]); // a shot being drawn has its own
        ReachFor(i, fist - turn * (hole is Vector3 at0 ? Vector3.Scale(at0, hands[i].lossyScale) : FistOffset(i)), turn);
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        if (!upper || !lower || !hand) { ReachFor(i, at, was); return; }
        // Solved from the arm at rest, then blended in: from wherever the take has it, the shortest turn to the reach jumped sides.
        var (u, l, h, node) = (upper.rotation, lower.rotation, hand.rotation, hands[i].rotation);
        upper.rotation = body.rotation * restRel[UpperArmOf[i]];
        lower.rotation = body.rotation * restRel[LowerArmOf[i]];
        hand.rotation = body.rotation * restRel[HandBoneNames[i]];
        SnapReach(i, 1f, body.rotation * new Vector3(i == 0 ? 0.35f : -0.35f, -0.85f, -0.35f)); // one bend for good: the reach's own choice flips the elbow
        if (weight < 1f)
        {
            upper.rotation = Quaternion.Slerp(u, upper.rotation, weight);
            lower.rotation = Quaternion.Slerp(l, lower.rotation, weight);
            hand.rotation = Quaternion.Slerp(h, hand.rotation, weight);
            hands[i].rotation = Quaternion.Slerp(node, hands[i].rotation, weight);
            hands[i].position = hand.position + hands[i].rotation * Vector3.down * PalmOffset;
        }
        ReachFor(i, at, was);
    }

    void SteadyCarried(float w)
    {
        foreach (var c in carried)
        {
            if (c.T == null) continue;
            var want = c.Want;
            if (c.Reach > 0f)
            {
                float handHeight = hands[c.Hand].position.y - FloorY;
                float tilt = Mathf.Clamp(Mathf.Acos(Mathf.Clamp01((handHeight - TipClearance) / c.Reach)) * Mathf.Rad2Deg, MinTilt, 95);
                want = Quaternion.AngleAxis(180 + tilt, Vector3.right) * c.Want;
            }
            var grip = c.T.TransformPoint(c.Grip);
            c.T.rotation = Quaternion.Slerp(c.T.rotation, body.rotation * want, Mathf.Clamp01(w * CarryTakeOver));
            c.T.position += grip - c.T.TransformPoint(c.Grip);
        }
    }

    // ---------- Skeleton ----------

    void Build(Attire attire, int seed, Color? skin = null, int gear = 0, Color? eye = null, Gender? gender = null)
    {
        Init();
        var look = Look.Of(attire, seed, gender);
        if (skin is Color s) look.Skin = s;
        if (customLook != null) look.Hair = customHair;
        look.Gear = gear;
        look.Eye = eye;
        Height = look.Height;
        scale = look.Height / BaseHeight;
        outfitColor = look.Dye;
        idleSeed = (seed % 1000) * 0.37f;
        float w = look.Width;

        Vector3 P(string name) => model.InverseTransformPoint(human.Bone(name).position) / scale;
        Vector3 pHips = default, pSpine = default, pHead = default, pRightUpperArm = default;
        float hipHalfWidth = 0f, hipDepth = 0f, torsoMinZ = 0f, torsoMaxZ = 0f, hipMinZ = 0f, hipMaxZ = 0f, headHalfWidth = 0f, crownY = 0f, torsoFitY = 1f, torsoRatioX = 0f, torsoRatioZ = 0f;
        var thighRadius = new float[2];
        var shinRadius = new float[2];

        // Every figure has a skinned body: a VRoid person, or the arena's goblin model (HumanBody.Creature).
        {
            bool goblin = attire == Attire.Goblin;
            bool female = !goblin && (gender.HasValue ? gender.Value == Gender.Female
                : attire == Attire.Receptionist ? true
                : attire == Attire.Worker ? false
                : (seed & 1) == 1);
            model = Node("Modelo", transform, new Vector3(0, -RootHeight, 0));
            human = goblin ? HumanBody.CreateGoblin(model, look.Height - GoblinBelowLook) : HumanBody.Create(model, female);
            if (!goblin)
                human.Apply(customLook ?? HumanBody.RandomLook(seed, female), look.Skin, look.Hair,
                    customLook != null ? customEyes : HumanBody.RandomEyes(new System.Random(seed ^ EyeSeedSalt)));
            Height = human.Height;
            scale = Height / BaseHeight;

            pHips = P("Hips");
            pSpine = P("Spine");
            pHead = P("Head");
            pRightUpperArm = P("RightUpperArm");
            Vector3 pUpperLeg0 = P("RightUpperLeg"), pLowerLeg0 = P("RightLowerLeg"), pFoot0 = P("RightFoot");
            Vector3 pUpperLeg1 = P("LeftUpperLeg"), pLowerLeg1 = P("LeftLowerLeg"), pFoot1 = P("LeftFoot");
            float hipLowY = pHips.y - 0.08f, hipHighY = pHips.y + 0.05f, torsoHighY = pRightUpperArm.y - 0.04f, armpitX = Mathf.Abs(pRightUpperArm.x);

            var smr = human.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var verts = baked.vertices;
            DestroyNow(baked);
            var smrTransform = smr.transform;
            for (int k = 0; k < verts.Length; k++) verts[k] = model.InverseTransformPoint(smrTransform.TransformPoint(verts[k])) / scale;
            for (int k = 0; k < verts.Length; k++)
            {
                var v = verts[k];
                float ax = Mathf.Abs(v.x);
                if (v.y > crownY) crownY = v.y;
                if (v.y > pHead.y && ax > headHalfWidth) headHalfWidth = ax;
                if (v.y >= hipHighY && v.y <= torsoHighY && ax < armpitX) // T-pose: the arms reach into this band beyond the armpits
                {
                    torsoMinZ = Mathf.Min(torsoMinZ, v.z - pSpine.z);
                    torsoMaxZ = Mathf.Max(torsoMaxZ, v.z - pSpine.z);
                }
                if (v.y >= pHips.y - SheathHipBandBelow && v.y <= pHips.y + SheathHipBandAbove)
                {
                    fitHipHalf = Mathf.Max(fitHipHalf, ax);
                    fitHipBackZ = Mathf.Min(fitHipBackZ, v.z);
                    fitHipFrontZ = Mathf.Max(fitHipFrontZ, v.z);
                }
                if (ax < SheathBackHalfWidth && v.y >= pSpine.y - 0.02f && v.y <= pSpine.y + 0.1f) fitLumbarBackZ = Mathf.Min(fitLumbarBackZ, v.z);
                if (ax < SheathBackHalfWidth && v.y >= pRightUpperArm.y - 0.3f && v.y <= pRightUpperArm.y - 0.05f) fitUpperBackZ = Mathf.Min(fitUpperBackZ, v.z);
                if (v.y >= hipLowY && v.y <= hipHighY)
                {
                    if (ax > hipHalfWidth) hipHalfWidth = ax;
                    hipMinZ = Mathf.Min(hipMinZ, v.z - pHips.z);
                    hipMaxZ = Mathf.Max(hipMaxZ, v.z - pHips.z);
                }
                if (ax > 0.01f)
                {
                    int i = v.x > 0f ? 0 : 1;
                    var pUL = i == 0 ? pUpperLeg0 : pUpperLeg1;
                    float pLLy = i == 0 ? pLowerLeg0.y : pLowerLeg1.y;
                    float pFty = i == 0 ? pFoot0.y : pFoot1.y;
                    if (v.y >= pFty + 0.05f && v.y <= hipLowY)
                    {
                        float dx = v.x - pUL.x, dz = v.z - pUL.z;
                        float r = Mathf.Sqrt(dx * dx + dz * dz);
                        if (v.y >= pLLy && r > thighRadius[i]) thighRadius[i] = r;
                        if (v.y <= pLLy && r > shinRadius[i]) shinRadius[i] = r;
                    }
                }
            }

            // The old shell narrows to the waist and the VRoid torso does not as much: fit to the largest ratio at any height.
            torsoFitY = Mathf.Clamp(Mathf.Min((pRightUpperArm.y - pSpine.y) / (ShoulderY - SpineY), (pHead.y - ChinDrop - pSpine.y) / (CollarTopY - SpineY)), MinTorsoFitY, MaxFitScale);
            float centerZ = (torsoMaxZ + torsoMinZ) / 2;
            for (int k = 0; k < verts.Length; k++)
            {
                var v = verts[k];
                if (v.y < hipHighY || v.y > torsoHighY || Mathf.Abs(v.x) >= armpitX) continue;
                float oldR = Tailor.BareTorsoRadius(SpineY + (v.y - pSpine.y) / torsoFitY) * w;
                torsoRatioX = Mathf.Max(torsoRatioX, Mathf.Abs(v.x) / oldR);
                torsoRatioZ = Mathf.Max(torsoRatioZ, Mathf.Abs(v.z - pSpine.z - centerZ) / (oldR * Depth));
            }

            var down = model.TransformDirection(Vector3.down);
            for (int i = 0; i < 2; i++)
            {
                string sideName = i == 0 ? "Right" : "Left";
                var upperArm = human.Bone(sideName + "UpperArm");
                var lowerArm = human.Bone(sideName + "LowerArm");
                var hand = human.Bone(sideName + "Hand");
                var upperLeg = human.Bone(sideName + "UpperLeg");
                var lowerLeg = human.Bone(sideName + "LowerLeg");
                var foot = human.Bone(sideName + "Foot");

                RotateLimbDown(upperArm, lowerArm, down);
                RotateLimbDown(lowerArm, hand, down);
                RotateLimbDown(upperLeg, lowerLeg, down);
                RotateLimbDown(lowerLeg, foot, down);

                upperArmBones[i] = upperArm;
                lowerArmBones[i] = lowerArm;
                handBones[i] = hand;
                upperLegBones[i] = upperLeg;
                lowerLegBones[i] = lowerLeg;
                footBones[i] = foot;
            }
            hipsBone = human.Bone("Hips");
            spineBone = human.Bone("Spine");
            chestBone = human.Bone("Chest");
            headBone = human.Bone("Head");
            fitHipsY = pHips.y;
            fitSpineY = pSpine.y;
            fitShoulderY = pRightUpperArm.y;
            LearnSheathBones();

            restRel.Clear();
            var invModelRot = Quaternion.Inverse(model.rotation);
            for (int i = 0; i < SyncBoneNames.Length; i++)
            {
                string name = SyncBoneNames[i];
                var bone = human.Bone(name);
                restRel[name] = bone != null ? invModelRot * bone.rotation : Quaternion.identity;
            }
            chestRest = headBone && spineBone && upperArmBones[0] && upperArmBones[1] ? invModelRot * RawChest() : Quaternion.identity;

            if (human.SkinRenderer != null && human.SkinRenderer.bones != null)
            {
                humanRestBones = human.SkinRenderer.bones;
                humanRestLocalRots = new Quaternion[humanRestBones.Length];
                for (int i = 0; i < humanRestBones.Length; i++)
                    if (humanRestBones[i] != null) humanRestLocalRots[i] = humanRestBones[i].localRotation;
                humanRestHipsLocalPos = hipsBone != null ? hipsBone.localPosition : Vector3.zero;
            }

            clips?.OnDestroy();
            clips = new FigureClips(human);
            clips.StartPhase(idleSeed); // starts on Normal; Create picks the adventurer's stance from their traits
            clips.SetGait(female ? FigureClips.WalkFeminine : FigureClips.WalkNeutral, RunStyleOf(attire), null);
            dashKind = DashKindOf(attire);
        }

        body = Node("Cuerpo", transform, new Vector3(0, -RootHeight, 0));
        body.localScale = Vector3.one * scale;
        hips = Node("Cadera", body, new Vector3(0, HipY, 0));
        torso = Node("Torso", hips, new Vector3(0, SpineY - HipY, 0));
        head = Node("Cabeza", torso, new Vector3(0, NeckY - SpineY, 0));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1 : -1;
            legs[i] = Node(i == 0 ? "Pierna D" : "Pierna I", hips, new Vector3(side * LegX(w, look.HipScale), 0, 0));
            arms[i] = Node(i == 0 ? "Brazo D" : "Brazo I", torso, new Vector3(side * ShoulderX(w, look.ShoulderScale), ShoulderY - SpineY, 0));
            hands[i] = Node("Mano", arms[i], new Vector3(0, -ArmReach, 0));
            armRoll[i] = side * 6;
        }

        if (human != null)
        {
            hips.localPosition = pHips;
            torso.localPosition = pSpine - pHips;
            head.localPosition = pHead - pSpine;
            for (int i = 0; i < 2; i++)
            {
                string sideName = i == 0 ? "Right" : "Left";
                var pUpperLeg = P(sideName + "UpperLeg");
                var pUpperArm = P(sideName + "UpperArm");
                var pLowerArm = P(sideName + "LowerArm");
                var pHand = P(sideName + "Hand");
                legs[i].localPosition = pUpperLeg - pHips;
                arms[i].localPosition = pUpperArm - pSpine;
                float armLength = Vector3.Distance(pUpperArm, pLowerArm) + Vector3.Distance(pLowerArm, pHand) + PalmOffset / scale;
                armLengths[i] = armLength;
                hands[i].localPosition = new Vector3(0, -armLength, 0);
            }
        }

        bool uniformed = civil != null && civil.Length > 0 && human != null;
        bool armoured = human != null && (plate != null || (attire == Attire.Knight && !uniformed));
        var t = new Tailor(look) { Vroid = human != null, Female = human != null && human.Female, Armoured = armoured, Bare = (uniformed || plate != null) && !bossClothes, PaintOnly = bossClothes };
        t.Dress(attire);
        if (attire == Attire.Goblin) human.DressGoblin(look.Skin, look.Eye, t.GoblinGear);
        if (human != null)
        {
            paint = t.Paint;
            human.SetOutfit(t.Paint);
            // A creator choice outside the catalogue falls back to the seeded hair of that sex, never to a bare scalp.
            human.SetHair(t.VroidHair == null ? null : customLook != null ? HumanBody.CreatorHairFor(customLook.Get("hair_style", 1)) ?? t.VroidHair : t.VroidHair);
            // Seeded men wear none: every default is a ribbon, a clip, a hair tie or cat ears (the creator still offers them all).
            human.SetAccessories(t.VroidHair == null || hat != null || hooded || (plate != null ? helmeted : armoured) ? null : customLook != null ? HeadAccessories.FromCreator(customLook) : human.Female ? HeadAccessories.DefaultsFor(human.HairStyle) : null);
        }
        bootHeelDeg = bootHeelLift = 0f; // cloth outfits paint flat shoes
        plated = armoured;
        if (armoured)
        {
            var filter = HeavyArmour.PieceFilter; // a caller's own (the armour tests) still holds
            if (plate != null) HeavyArmour.PieceFilter = piece => plate(piece) && (filter == null || filter(piece));
            try { armour = HeavyArmour.Equip(human, seed, civil); }
            finally { HeavyArmour.PieceFilter = filter; }
            armour.SetFar(distant);
            armour.SetClothActive(GameSettings.EffectiveArmourCloth && !distant);
            (bootHeelDeg, bootHeelLift) = armour.Heel ?? (0f, 0f);
            if (human.Female) { GuardOut = FemaleGuardOut; ElbowFlare = FemaleElbowFlare; }
        }
        else if (uniformed)
        {
            if (wornRobe) HeavyArmour.SleeveReach = RobeSleeveReach;
            try { armour = HeavyArmour.Equip(human, seed, civil, kit: false); }
            finally { HeavyArmour.SleeveReach = null; }
            armour.SetFar(distant);
            armour.SetClothActive(GameSettings.EffectiveArmourCloth && !distant);
            if (human.Female) { GuardOut = FemaleGuardOut; ElbowFlare = FemaleElbowFlare; } // the hands clear the skirt, as the kit's
        }
        WearSchoolSocks(seed);
        if (garments != null && armour != null) DyeWorkClothes(garments);
        if (hat != null && armour != null) armour.DyeHat(hat);
        if (robeItem != null && armour != null) armour.DyeRobe(robeItem, robeWoman);
        if (crane != null && armour != null)
        {
            armour.DyeCrane(crane, true, craneClass ?? AdventurerClass.Brawler);
            armour.DyeMage(crane, true, craneClass ?? AdventurerClass.Brawler);
            armour.DyeArcher(crane, true, craneClass ?? AdventurerClass.Brawler);
            armour.DyePrints(crane, true, craneClass ?? AdventurerClass.Brawler);
        }
        if (manArmour != null && armour != null)
        {
            armour.DyeCrane(manArmour, false, manClass);
            armour.DyeArcher(manArmour, false, manClass);
        }
        for (int i = 0; i < 2 && human != null; i++) // every human: heeled boots tip them
        {
            toeBones[i] = human.Bone((i == 0 ? "Right" : "Left") + "Toes");
            if (toeBones[i]) toeRest[i] = toeBones[i].localRotation;
        }
        var hipsPart = Attach(t.Hips, hips);
        var torsoPart = Attach(t.Torso, torso);
        var headPart = Attach(t.Head, head);
        var hatPart = Attach(t.HatKit, head);
        var legParts = new Transform[2];
        var armParts = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            legParts[i] = Attach(t.Leg[i], legs[i]);
            armParts[i] = Attach(t.Arm[i], arms[i]);
            var handPart = Attach(t.Hand[i], hands[i]);
            if (human == null || handPart.childCount > 0) handMeshes[i] = handPart;
        }
        if (human != null)
        {
            float ClampFit(float v) => Mathf.Clamp(v, MinFitScale, MaxFitScale);
            float legFitY = ClampFit(P("RightUpperLeg").y / HipY);
            float pelvisW = OldPelvisRadius * w * look.HipScale;
            hipDepth = (hipMaxZ - hipMinZ) / 2;
            hipsPart.localPosition = new Vector3(0, 0, (hipMaxZ + hipMinZ) / 2);
            torsoShift = new Vector3(0, 0, (torsoMaxZ + torsoMinZ) / 2);
            torsoPart.localPosition = torsoShift;
            hipsPart.localScale = new Vector3(
                ClampFit(Mathf.Max(1f, ClothMargin * hipHalfWidth / pelvisW)),
                legFitY,
                ClampFit(Mathf.Max(1f, ClothMargin * hipDepth / (pelvisW * OldPelvisDepth))));
            for (int i = 0; i < 2; i++)
            {
                string sideName = i == 0 ? "Right" : "Left";
                float legXZ = ClampFit(Mathf.Max(1f, ClothMargin * Mathf.Max(thighRadius[i] / (OldThighRadius * w), shinRadius[i] / (OldShinRadius * w))));
                legParts[i].localScale = new Vector3(legXZ, ClampFit(P(sideName + "UpperLeg").y / HipY), legXZ);
                float armXZ = ClampFit(Mathf.Max(1f, legXZ * ArmBulkShare));
                armParts[i].localScale = new Vector3(armXZ, ClampFit(armLengths[i] / ArmReach), armXZ);
            }
            float headFit = ClampFit(Mathf.Max((crownY - pHead.y) / (HairCrownY - NeckY), ClothMargin * headHalfWidth / OldHairHalfWidth));
            headPart.localScale = Vector3.one * headFit;
            if (hatPart.childCount > 0) t.Top = head.localPosition.y + torso.localPosition.y + hips.localPosition.y + SeatHat(hatPart);
            if (hat != null) t.Top = pHead.y + HatTip;
            torsoFit = new Vector3(ClampFit(ClothMargin * torsoRatioX), torsoFitY, ClampFit(ClothMargin * torsoRatioZ));
            torsoPart.localScale = torsoFit;
        }
        if (t.FrontUsed) flapFront = FlapPivot(t.Front, "Faldon", t.FrontPivot);
        if (t.BackUsed) flapBack = FlapPivot(t.Back, "Faldon trasero", t.BackPivot);
        legSwing = t.LegSwing;
        BackZ = t.BackZ;

        badge = new GameObject("Placa de rango", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshRenderer>();
        badge.transform.SetParent(torso, false);
        var badgePos = new Vector3(BadgeX * w, BadgeY - SpineY, t.BadgeZ - 0.003f);
        if (human != null) badgePos = Vector3.Scale(badgePos, torsoFit) + torsoShift;
        badge.transform.localPosition = badgePos;
        badge.transform.localRotation = Quaternion.Euler(90, 0, 0);
        badge.GetComponent<MeshFilter>().sharedMesh = BadgeMesh;
        badge.sharedMaterial = RankFinish(Rank.F).Material;
        badge.gameObject.SetActive(attire != Attire.Receptionist && attire != Attire.Goblin && attire != Attire.Worker);
        if (human != null) // on the chest bone, not the procedural torso, so a clip (sitting, a stance) takes it along
        {
            var chest = human.Bone("UpperChest");
            if (chest == null) chest = human.Bone("Chest");
            if (chest == null) chest = spineBone;
            if (chest != null) badge.transform.SetParent(chest, true);
            // Hats, hoods, mantles and belts too: on the procedural proxies they stayed behind when a clip leant the body.
            if (headBone != null) headPart.SetParent(headBone, true);
            if (headBone != null) hatPart.SetParent(headBone, true);
            if (chest != null) torsoPart.SetParent(chest, true);
            if (t.QuiverKit != null && chest != null)
            {
                // The quiver: where the tailor hangs it, then rested on the back as it really is, strap side down.
                // Beside the torso's own pieces, which already hang from the chest: their place and fit are in the chest's
                // space by now (copied onto the quiver under the procedural torso, it hung 25 cm low and behind the body).
                quiver = Attach(t.QuiverKit, chest);
                quiver.name = QuiverName;
                quiver.localPosition = torsoPart.localPosition;
                quiver.localRotation = torsoPart.localRotation;
                quiver.localScale = Vector3.one * torsoPart.localScale.y; // round, not as deep as the bust makes the torso's fit; rested on the back at the first Equip, once the figure is whole (rigged, dressed)
            }
            if (hipsBone != null) hipsPart.SetParent(hipsBone, true);
        }

        Top = t.Top * scale;
        tagRoot = Node("Nombre", transform, new Vector3(0, Top - RootHeight + 0.12f, 0));
        yaw = targetYaw = transform.eulerAngles.y;
        lastPosition = transform.position;
        hipsOut = human != null && human.Female && armour != null ? armour.HipsOut : 0f;
        float armSpread = (armoured || uniformed) && human.Female ? FemaleKitArmSpread + hipsOut : t.ArmSpread; // the uniform skirt and vest hem too
        for (int i = 0; i < 2; i++) armRoll[i] = (i == 0 ? 1 : -1) * armSpread;
        Pose(0, null);
        Pose(1, null);
        Tick(0, null, false);
        if (armour != null) armour.ResetCloth();
    }

    static void RotateLimbDown(Transform upper, Transform lower, Vector3 down)
    {
        if (upper != null && lower != null)
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, down) * upper.rotation;
    }

    float BackZ;
    static float LegX(float w, float hipScale = 1) => 0.092f * w * hipScale;
    static float ShoulderX(float w, float shoulderScale = 1) => 0.185f * w * shoulderScale;

    static Transform Node(string name, Transform parent, Vector3 at)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }

    // A kit built in absolute body coordinates (it was pushed by minus its joint) goes under the pivot at that joint.
    const float HatSit = 0.08f;      // the hat's brim this far under the skull's crown (m, as HatBand and HatHairLid)
    const float HatBand = 0.012f;    // the head's width and depth at the brim: its skin this far over and under it
    const float HatClearance = 1.07f; // the cone is a 12-sided tube: its flats stand closer than its radius
    const float HatHairLid = 0.003f; // the hair that rose over the brim stays at this height, inside its thickness

    // The pointed hat on this head as it is, over the hair or the bare scalp: the cone around the skull (and most of the hair at
    // its brim), and the hair above the brim flattened into it. At the figure's birth, in the T pose. Returns its tip's height
    // over the head's joint. shortcut: until the Blender hat with its own hair keys.
    float SeatHat(Transform hat)
    {
        Vector3[] Points(SkinnedMeshRenderer smr)
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var v = baked.vertices;
            DestroyNow(baked);
            for (int i = 0; i < v.Length; i++) v[i] = head.InverseTransformPoint(smr.transform.TransformPoint(v[i]));
            return System.Array.FindAll(v, p => p.y > 0f);
        }
        var skull = Points(human.SkinRenderer);
        float crown = 0f, halfX = 0f, front = float.NegativeInfinity, back = float.PositiveInfinity;
        foreach (var p in skull) crown = Mathf.Max(crown, p.y);
        float brim = crown - HatSit;
        foreach (var p in skull)
        {
            if (Mathf.Abs(p.y - brim) > HatBand) continue;
            halfX = Mathf.Max(halfX, Mathf.Abs(p.x));
            front = Mathf.Max(front, p.z);
            back = Mathf.Min(back, p.z);
        }
        float halfZ = (front - back) / 2, midZ = (front + back) / 2;
        float Rho(Vector3 p) => new Vector2(p.x / halfX, (p.z - midZ) / halfZ).magnitude;
        float wide = 1f;
        foreach (var p in skull)
            if (p.y > brim) wide = Mathf.Max(wide, Rho(p) / (1f - Tailor.HatTaper / Tailor.HatRadius * (p.y - brim)));
        wide *= HatClearance;
        if (human.HairRenderer != null)
        {
            var over = new List<float>();
            foreach (var p in Points(human.HairRenderer)) if (Mathf.Abs(p.y - brim) < HatBand) over.Add(Rho(p));
            over.Sort();
            if (over.Count > 0) wide = Mathf.Max(wide, over[over.Count * 3 / 4]);
            float lid = brim + HatHairLid;
            if (armour != null)
                armour.ReshapeHair(p =>
                {
                    var q = head.InverseTransformPoint(p);
                    if (q.y <= lid) return p;
                    q.y = lid;
                    return head.TransformPoint(q);
                }, p => head.InverseTransformPoint(p).y > lid);
        }
        hat.localScale = new Vector3(wide * halfX / Tailor.HatRadius, 1f, wide * halfZ / Tailor.HatRadius);
        hat.localPosition = new Vector3(0, brim, midZ) - Vector3.Scale(hat.localScale, Tailor.HatBase - new Vector3(0, NeckY, 0));
        return brim + Tailor.HatHeight;
    }

    static Transform Attach(FurnitureKit k, Transform pivot)
    {
        var part = k.Build(pivot.name).transform;
        part.SetParent(pivot, false);
        return part;
    }

    Transform FlapPivot(FurnitureKit k, string name, Vector3 at)
    {
        var pivot = Node(name, hips, at - new Vector3(0, HipY, 0));
        Attach(k, pivot);
        return pivot;
    }

    static Mesh badgeMesh, lowBall, standInMesh;
    static readonly Dictionary<Color, Material> StandInMaterials = new Dictionary<Color, Material>();
    static Mesh LowBall => lowBall ? lowBall : lowBall = Lathe(new[] { new Vector2(0, -0.5f), new Vector2(0.25f, -0.433f), new Vector2(0.433f, -0.25f), new Vector2(0.5f, 0),
        new Vector2(0.433f, 0.25f), new Vector2(0.25f, 0.433f), new Vector2(0, 0.5f) }, 10); // the size of Unity's sphere
    static Mesh BadgeMesh => badgeMesh ? badgeMesh : badgeMesh = Lathe(new[] { new Vector2(0.03f, 0), new Vector2(0.032f, 0.006f), new Vector2(0.026f, 0.012f) }, 6, true);
    // 7 rings x 10 sides x 2 tris = 140 triangles, matching BaseHeight (1.8 m) from floor (0) to crown.
    static Mesh StandInMesh => standInMesh ? standInMesh : standInMesh = Lathe(new[]
    {
        new Vector2(0, 0),
        new Vector2(0.15f, 0.08f),
        new Vector2(0.18f, 0.92f),
        new Vector2(0.22f, 1.42f),
        new Vector2(0.11f, 1.54f),
        new Vector2(0.12f, 1.70f),
        new Vector2(0.07f, 1.77f),
        new Vector2(0, BaseHeight),
    }, 10);

    static Material StandInMaterial(Color color)
    {
        if (StandInMaterials.TryGetValue(color, out var m) && m) return m;
        return StandInMaterials[color] = MaterialFor(color, 0f, Color.black, false, null, 0.12f);
    }

    // The rank plate on the chest: wood, iron, bronze, silver, gold, mithril, and a glowing violet for S.
    static readonly Color[] RankColors =
    {
        new Color(0.62f, 0.42f, 0.22f), new Color(0.56f, 0.57f, 0.6f), new Color(0.78f, 0.47f, 0.2f), new Color(0.88f, 0.9f, 0.93f),
        new Color(1f, 0.8f, 0.25f), new Color(0.45f, 0.88f, 0.95f), new Color(0.78f, 0.4f, 1f),
    };
    static Finish RankFinish(Rank r) => r == Rank.S ? Furniture.Glow(RankColors[6], 1.5f)
        : r == Rank.F ? Furniture.Plain(RankColors[0], 0, 0.3f) : Furniture.Plain(RankColors[(int)r], 0.8f, 0.6f);

    // ---------- Weapons ----------

    // How a weapon is carried: Low in the hand pointing down and forward; Upright like a walking staff; Forward (a crossbow
    // levelled at the hip); slung on the Back; a Shield on the forearm; Fists worn on both hands; a Book hanging by its spine
    // with the cover out; a focus on the Palm, held up in front.
    enum Carry { None, Low, Upright, Forward, Back, Shield, Fists, Book, Palm }

    static Carry CarryOf(Weapon w) => w.Family switch
    {
        WeaponFamily.Shield => Carry.Shield,
        WeaponFamily.Gauntlets => Carry.Fists,
        WeaponFamily.Bow => Carry.Back,
        WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow => Carry.Forward,
        WeaponFamily.Grimoire => Carry.Book,
        WeaponFamily.Orb => Carry.Palm,
        WeaponFamily.Staff or WeaponFamily.Spear or WeaponFamily.DarkFocus or WeaponFamily.HolySymbol => Carry.Upright,
        _ => w.Type == WeaponType.Greatsword ? Carry.Back
            : w.Type is WeaponType.GreatAxe or WeaponType.GreatMace or WeaponType.GreatHammer ? Carry.Upright : Carry.Low,
    };

    void Equip(Weapon main, Weapon off)
    {
        foreach (var go in held) if (go) { go.SetActive(false); Destroy(go); } // gone this frame: a re-equip mid-gesture shows no double
        held.Clear();
        heldVertices.Clear();
        bowString = null;
        drawingBow = aimingBow = false;
        carried.Clear();
        stood.Clear();
        ClearMounts();
        for (int i = 0; i < 2; i++) { heldShield[i] = null; shaftFist[i] = false; CurlFist(i, false); wrist[i] = Quaternion.identity; elbowBend[i] = 0f; reachAt[i] = null; } // a bow swapped mid-aim leaves no reach
        heldMain = main;
        heldOff = off;
        for (int i = 0; i < 2; i++)
        {
            if (handMeshes[i]) handMeshes[i].gameObject.SetActive(true);
            Pose(i, null);
        }
        weaponTop = 0;
        // Sheaths hang by the weapon equipped (never by the class); the weapon is in them or in the hand.
        if (human != null) BuildMounts(main, off);
        bool stowed = sheathed && human != null;
        if (main != null) { if (stowed && mounts[0]) Stow(main, 0); else Hold(main, 0); }
        if (off != null) { if (stowed && mounts[1]) Stow(off, 1); else Hold(off, 1); }
        Load = main != null && Adventurer.CanHold(main, off) ? new Loadout(main, off, wornWeight, armourKg: wornKg).WeightClass : WeightClass.Light;
        clips?.SetGait(clips.WalkGait, clips.RunGait, stowed ? null : ArmsOf(main, off));
        clips?.RefreshRestSnapshot();
        // The name goes over the head, or over a staff or a spear held upright beside it.
        tagRoot.localPosition = new Vector3(0, Mathf.Max(Top, weaponTop) - RootHeight + 0.12f, 0);
    }

    // A small hammer gripped in the right hand for the guild's builders: handle and head boxes, shared material, no collider.
    public void HoldHammer()
    {
        const float HandleWidth = 0.028f, HandleLength = 0.34f, HeadWidth = 0.13f, HeadThickness = 0.055f, GripOffset = 0.04f;
        var k = new FurnitureKit(0, null);
        k.Box(Furniture.Plain(new Color(0.45f, 0.29f, 0.16f)), new Vector3(0f, HandleLength * 0.5f - 0.06f, 0f), new Vector3(HandleWidth, HandleLength, HandleWidth));
        k.Box(Furniture.Plain(new Color(0.45f, 0.46f, 0.49f), 0.8f, 0.6f), new Vector3(0f, HandleLength - 0.07f, 0f), new Vector3(HeadWidth, HeadThickness, HeadThickness));
        var model = k.Build("Martillo");
        held.Add(model);
        var t = model.transform;
        t.SetParent(hands[0], false);
        t.localRotation = Quaternion.AngleAxis(CombatGripAngle, Vector3.right) * Quaternion.AngleAxis(90f, Vector3.up);
        t.localScale = Vector3.one / scale;
        t.localPosition = new Vector3(0f, -0.01f, 0.012f) - t.localRotation * new Vector3(0f, -GripOffset, 0f) / scale;
    }

    // A handheld torch gripped in the left hand (used in the inventory preview when an off-hand torch is equipped).
    public void HoldTorch(bool lit = false)
    {
        if (!hands[1]) return;
        Pose(1, Carry.Upright);
        var prop = Furniture.BuildHandheldTorch("AntorchaMano", 0.85f, lit);
        held.Add(prop);
        var t = prop.transform;
        t.SetParent(hands[1], false);
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.Euler(65f, 0f, 0f);
        t.localScale = Vector3.one / scale;
    }

    float weaponTop;

    // Arm pose for what the hand carries: how far forward it is held and how much it swings when walking.
    void Pose(int hand, Carry? carry)
    {
        (armPose[hand], armSwing[hand]) = carry switch
        {
            Carry.Low => (8f, 1f),
            Carry.Upright => (18f, 0.3f),
            Carry.Forward => (28f, 0.35f),
            Carry.Shield => (12f, 0.45f),
            Carry.Fists => (8f, 0.9f),
            Carry.Book => (10f, 0.6f),
            Carry.Palm => (34f, 0.25f),
            _ => (4f, 1f),
        };
    }

    Quaternion ArmRest(int hand) => Quaternion.Euler(-armPose[hand], 0, armRoll[hand]);

    // A shield's turn in body space with the arm at rest: its face out to the side and a little forward.
    static Quaternion ShieldWant(int hand) => Quaternion.AngleAxis(-(hand == 0 ? 1 : -1) * (90 + ShieldTurn), Vector3.up);

    void Hold(Weapon w, int hand)
    {
        // Ready to fight: a bow in hand instead of slung, a spear levelled at the hip.
        var carry = combatCarry && w.Family == WeaponFamily.Bow ? Carry.Upright : combatCarry && w.Family == WeaponFamily.Spear ? Carry.Forward : CarryOf(w);
        // People sling what goes on the back in its sheath (Stow): drawn, it is in the hand.
        if (carry == Carry.Back && human != null) carry = w.Family == WeaponFamily.Bow ? Carry.Upright : Carry.Low;
        if (w.Bare) // closed fists, nothing on them
        {
            for (int i = 0; i < 2; i++)
            {
                Pose(i, carry);
                if (human != null) CurlFist(i, true, new WeaponModel.Grip(Vector3.zero, ThinGripRadius));
            }
            return;
        }
        var model = WeaponModel.Create(w);
        if (carry == Carry.Fists)
        {
            Pose(0, carry);
            Pose(1, carry);
            foreach (int side in new[] { 1, -1 })
            {
                var half = new GameObject(model.name).transform;
                half.SetParent(model.transform, false);
                half.localPosition = new Vector3(side * 0.11f, -0.04f, 0);
                var pieces = new List<Transform>();
                foreach (Transform piece in model.transform) if (piece != half && Mathf.Sign(piece.localPosition.x) == side) pieces.Add(piece);
                foreach (var piece in pieces) piece.SetParent(half, true);
                Flatten(half.gameObject);
                int i = side > 0 ? 0 : 1;
                // The fist hangs knuckles down with its cuff up the forearm, in place of the bare hand. The imported ones lie
                // along the model's -z, their crest below: turned to the fingers, the crest on the back of the hand.
                bool imported = half.Find("LuchadorDer") || half.Find("LuchadorIzq");
                half.SetParent(hands[i], false);
                half.localScale = Vector3.one / scale;
                half.localRotation = imported ? Quaternion.AngleAxis(side * 90f, Vector3.up) * Quaternion.AngleAxis(-90f, Vector3.right) : Quaternion.AngleAxis(180, Vector3.right);
                half.localPosition = new Vector3(0, 0.035f, imported ? 0f : 0.005f);
                if (human != null) CurlFist(i, true, new WeaponModel.Grip(Vector3.zero, ThinGripRadius));
                if (handMeshes[i]) handMeshes[i].gameObject.SetActive(false);
                held.Add(half.gameObject);
            }
            Destroy(model);
            return;
        }

        Flatten(model);
        var bounds = LocalBounds(model);
        held.Add(model);
        if (w.Family == WeaponFamily.Bow && carry != Carry.Back) { bowString = model.GetComponentInChildren<BowString>(); bowHand = hand; }
        var t = model.transform;
        Transform anchor;
        Quaternion want;   // in body space
        float lowReach = 0f; // a blade carried low: grip to tip, for SteadyCarried
        Vector3 at, grip;  // where the grip goes (anchor space, figure units) and the grip in the weapon (metres)
        switch (carry)
        {
            case Carry.Back:
                anchor = torso;
                want = Quaternion.AngleAxis(w.Family == WeaponFamily.Bow ? 32 : 145, Vector3.forward);
                at = new Vector3(0, 1.2f - SpineY, -BackZ - 0.035f - 0.5f * Mathf.Max(0.02f, bounds.size.z));
                if (human != null) at = Vector3.Scale(at, torsoFit) + torsoShift;
                grip = bounds.center;
                t.SetParent(anchor, false);
                t.localRotation = want;
                break;
            case Carry.Shield:
                Pose(hand, carry);
                anchor = Rigged ? hands[hand] : arms[hand]; // with an elbow: strapped to the hand, which keeps the straight arm's turn
                float outward = hand == 0 ? 1 : -1;
                want = ShieldWant(hand);
                at =new Vector3(outward * 0.07f, Rigged ? ArmReach - 0.42f : -0.42f, 0.03f);
                bool strapped = Rigged && human != null; // a figure with no real arm keeps the board's middle on its box of an arm
                grip = WeaponModel.ShieldHand(w, true);
                if (!strapped) grip.z = 0;
                t.SetParent(anchor, false);
                t.localRotation = Quaternion.Inverse(ArmRest(hand)) * want;
                if (strapped) StrapShield(hand, t, w, bounds);
                else CurlFist(hand, true); // the hand holds the straps
                break;
            default:
                Pose(hand, carry);
                anchor = hands[hand];
                var hold = WeaponModel.GripOf(w, carry == Carry.Upright); // where the hand closes, the same in every carry
                grip = hold.Centre;
                if (carry == Carry.Upright)
                    // A bow's string is on its +x: toward the archer, its back to the target (it was held the other way round).
                    want = Quaternion.AngleAxis(w.Family is WeaponFamily.DarkFocus or WeaponFamily.HolySymbol ? 180 : w.Family == WeaponFamily.Bow ? 90 : -90, Vector3.up);
                else if (carry == Carry.Forward)
                    want = Quaternion.AngleAxis(95, Vector3.right);
                else if (carry == Carry.Book)
                    // Upright against the palm, its bottom edge in the hooked fingers, the fore-edge forward and the cover facing out.
                    want = Quaternion.AngleAxis(hand == 0 ? -90 : 90, Vector3.up);
                else if (carry == Carry.Palm)
                    want = Quaternion.identity; // upright on the palm, held out in front
                else if (combatCarry)
                    // Ready to fight (the arena's goblins): gripped in the fist, the head or blade out of the thumb side, forward and a
                    // little up from the arm. Raising the arm then lifts the head over the shoulder and the swing brings it down first.
                    want = Quaternion.AngleAxis(CombatGripAngle, Vector3.right) * Quaternion.AngleAxis(hand == 0 ? 90 : -90, Vector3.up);
                else
                {
                    // Carried at rest: pointing down and back (forward, a long blade reads as a walking stick), the edge
                    // front and back, tilted at least MinTilt and enough for the tip to clear the floor.
                    float reach = Mathf.Max(0.05f, bounds.max.y - grip.y);
                    lowReach = reach;
                    float handHeight = scale * (ShoulderY - ArmReach * Mathf.Cos(armPose[hand] * Mathf.Deg2Rad)) - HipY * scale * (1 - legLength);
                    float tilt = Mathf.Clamp(Mathf.Acos(Mathf.Clamp01((handHeight - TipClearance) / reach)) * Mathf.Rad2Deg, MinTilt, 95);
                    want = Quaternion.AngleAxis(180 + tilt, Vector3.right) * Quaternion.AngleAxis(hand == 0 ? 90 : -90, Vector3.up);
                }
                combatHeld[hand] = combatCarry && carry is not (Carry.Upright or Carry.Forward or Carry.Book or Carry.Palm) ? t : null;
                heldGrip[hand] = (grip, new Vector3(grip.x, bounds.min.y, grip.z)); // where the fist closes, and the butt end below it
                // A spear (crossbows ride Forward too) and a dagger, whose blade in a punching take pointed back at the face (the
                // goblin's daggers through its head: 2026-12-09): both aimed ahead through a blow.
                levelled[hand] = carry == Carry.Forward && w.Family == WeaponFamily.Spear || w.Family == WeaponFamily.Dagger ? t : null;
                shaft[hand] = w.Family == WeaponFamily.Spear;
                at = new Vector3(0, -0.01f, 0.012f);
                var handTurn = ArmRest(hand);
                if (human != null && carry != Carry.Palm)
                {
                    // The fist turns to the grip and closes round it by its thickness; an orb rests on the open palm.
                    handTurn = GripTurn(hand, carry, want);
                    CurlFist(hand, true, hold);
                    bool book = hold.Kind == WeaponModel.GripKind.Book;
                    at = FistHole(hand, book ? 1 : 0);
                    // The book stands on the hooked fingers, its outer cover against the palm.
                    if (book) at += new Vector3((hand == 0 ? -1 : 1) * (hold.Radius + BookCoverRelief - FingerHalf * 0.5f), FingerHalf, 0) / scale;
                }
                t.SetParent(anchor, false);
                t.localRotation = Quaternion.Inverse(handTurn) * want;
                // A thief fights with the blade out of the little finger's side, down the forearm (the author, 2026-11-24): turned
                // in the hand, the fist as for any dagger. Nothing aims it ahead: it cuts and stabs back-handed.
                if (reversedDaggers && w.Family == WeaponFamily.Dagger)
                {
                    t.localRotation *= Quaternion.AngleAxis(180, Vector3.right);
                    levelled[hand] = null;
                    combatHeld[hand] = null;
                }
                break;
        }
        t.localScale = Vector3.one / scale;
        t.localPosition = at - t.localRotation * grip / scale;
        if (combatCarry && human != null && carry == Carry.Upright) stood.Add((new Carried { T = t, Hand = hand, Grip = grip, Want = want }, t.localPosition));
        if (!combatCarry && human != null && (carry == Carry.Upright || lowReach > 0f))
            carried.Add(new Carried { T = t, Hand = hand, Grip = grip, Reach = lowReach,
                Want = carry == Carry.Upright ? want : Quaternion.AngleAxis(hand == 0 ? 90 : -90, Vector3.up) });
        if (carry == Carry.Upright)
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                weaponTop = Mathf.Max(weaponTop, r.bounds.max.y - (transform.position.y - RootHeight));
    }

    static Bounds LocalBounds(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        b.center -= model.transform.position; // built at the origin, unrotated
        return b;
    }

    // One mesh per material for a weapon model built from many pieces: fewer renderers, and the pieces' generated meshes
    // are freed with the figure (OwnedMeshes) instead of left behind when equipment changes.
    static void Flatten(GameObject root)
    {
        if (root.GetComponent<WeaponMeshLease>()) return; // assembled in one mesh already, shared with its other copies
        var groups = new Dictionary<Material, List<CombineInstance>>();
        var generated = new HashSet<Mesh>();
        var toRoot = root.transform.worldToLocalMatrix;
        // A bow's limbs, string and arrow move (BowString): they stay as they are.
        // Neither do imported models (the Brawler's fists): their mesh belongs to the asset and cannot be read or freed.
        var filters = System.Array.FindAll(root.GetComponentsInChildren<MeshFilter>(),
            f => f.sharedMesh && f.sharedMesh.isReadable && !f.GetComponentInParent<BowString>());
        foreach (var f in filters)
        {
            var material = f.GetComponent<MeshRenderer>().sharedMaterial;
            if (!groups.TryGetValue(material, out var list)) groups[material] = list = new List<CombineInstance>();
            var m = toRoot * f.transform.localToWorldMatrix;
            var mesh = f.sharedMesh;
            if (mesh != cube && mesh != sphere && mesh != cylinder) generated.Add(mesh);
            if (mesh == sphere) mesh = LowBall; // studs, runes and pommels in a hand: 120 triangles each instead of Unity's 768
            if (m.determinant < 0) generated.Add(mesh = Flipped(mesh)); // a mirrored piece (the bow's lower limb) keeps its faces outward
            list.Add(new CombineInstance { mesh = mesh, transform = m });
        }
        foreach (var f in filters)
        {
            f.gameObject.SetActive(false); // out of any bounds or renderer lookup before Destroy takes it at the end of the frame
            DestroyNow(f.gameObject);
        }
        var owned = root.AddComponent<OwnedMeshes>();
        foreach (var pair in groups)
        {
            int vertices = 0;
            foreach (var c in pair.Value) vertices += c.mesh.vertexCount;
            var mesh = new Mesh { name = root.name, indexFormat = vertices > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.CombineMeshes(pair.Value.ToArray(), true, true);
            owned.Meshes.Add(mesh);
            var go = new GameObject("Pieza", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = pair.Key;
        }
        foreach (var mesh in generated) DestroyNow(mesh);
    }

    static Mesh Flipped(Mesh source)
    {
        // Only the winding: the mirroring matrix already turns the normals the right way.
        var mesh = Object.Instantiate(source);
        var t = mesh.triangles;
        for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
        mesh.triangles = t;
        return mesh;
    }

    static void DestroyNow(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}

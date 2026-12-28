using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The Boss's own body seen from its eyes (author request 2026-11-24). The camera stays what it was (look, bob, falls, aim); the body
// comes to it: the head and neck turn to the look (HeadLook: up and down shared by neck and head, sideways up to a limit and then the
// body follows), the figure is moved so its eyes sit where the camera is, and everything of the head (face, eyes, hair, helmet)
// is hidden from the camera while still casting its shadow. Looking down shows the chest, bust, clothes or armour.
// Arms: the body's own reach for the first-person rig's fists (sleeves, gloves, bracers) and the weapon stays on the rig. The rig's
// sleeves and fists of primitives (ArmStyle.Procedural) are only for an arena with no made character, and for comparing in tests.
// Shift + F7 hides the body again (the old bodiless view), for comparing.
[DefaultExecutionOrder(100)]
public sealed class FirstPersonBody : MonoBehaviour
{
    public enum ArmStyle { Real, Procedural }

    public static ArmStyle Arms = ArmStyle.Real;
    public static bool BodyOn = true;
    const float MovingSpeed = 0.2f;     // m/s over which the body counts as moving and turns to the look
    const float NearClip = 0.03f;       // m, so the bust and shoulders are not cut by the camera

    AdventurerFigure figure;
    HumanBody human;
    Transform cam, player;
    FirstPersonRig rig;
    Func<bool> busy;                    // the host's attack, block or cast in progress: the body faces the look
    Vector3 basePosition;               // the figure root's place under its parent, before the eyes are matched to the camera
    float bodyYaw;
    Vector3 lastPlayerPosition;
    bool active, firstFrame = true;

    static Material empty;
    static Material Empty => empty ? empty : empty = new Material(Resources.Load<Shader>("Personajes/EmptySlot")) { name = "EmptySlot" };

    string chosenStance; // the Expresividad stance the Boss picked; a hand-at-the-face one is swapped for Normal in first person

    SkinnedMeshRenderer skin, shadowHead;
    Material[] fullMaterials;
    readonly List<(Renderer renderer, UnityEngine.Rendering.ShadowCastingMode mode)> hiddenHeadRenderers = new List<(Renderer, UnityEngine.Rendering.ShadowCastingMode)>();

    public AdventurerFigure Figure => figure;
    public float BodyYawDegrees => bodyYaw;
    public bool Active => active;
    public float EyeHeightAboveFeet { get; private set; }
    // Sitting (Seat): the body's feet origin goes here, turned to SeatedYaw, and the camera follows its eyes instead.
    public Vector3? SeatedAt;
    public float SeatedYaw;
    public Vector3 BasePosition => basePosition;
    readonly float[] reachMiss = new float[2];
    readonly float[] gripRoll = new float[2];
    readonly float[] handRise = new float[2];
    const float HandRiseSeconds = 0.12f; // s for a hand that was hanging to settle exactly on the rig's point
    public float GripRoll(int hand) => gripRoll[hand];   // degrees (signed) the fist is turned about the handle from the rig's keyed fist
    public float ReachMiss(int hand) => reachMiss[hand]; // m the real arm was short of the rig's point last frame (0: reached)

    // rig: the arena's first-person arms, or null in the guild (no weapons in hand). busy: see above.
    public static FirstPersonBody Create(AdventurerFigure figure, Transform camera, Transform player, FirstPersonRig rig = null, Func<bool> busy = null)
    {
        var body = figure.gameObject.AddComponent<FirstPersonBody>();
        body.figure = figure;
        body.human = figure.Human;
        body.cam = camera;
        body.player = player;
        body.rig = rig;
        body.busy = busy;
        body.basePosition = figure.transform.localPosition;
        body.bodyYaw = player.eulerAngles.y;
        body.lastPlayerPosition = player.position;
        figure.FaceWhileWalking = true;
        figure.FaceNow(body.bodyYaw);
        body.EyeHeightAboveFeet = figure.EyeHeightAboveFeet;
        var view = camera.GetComponent<Camera>();
        if (view) view.nearClipPlane = NearClip;
        body.SetActive(true);
        return body;
    }

    // First person on or off: off (the V key's camera behind the body) shows the head again and the body as any other figure.
    public void SetActive(bool on)
    {
        if (on == active) return;
        active = on;
        if (!human) return;
        if (on)
        {
            HideHead();
            ApplyGripSlant(HandshakeSlant);
        }
        else
        {
            ShowHead();
            RestoreStance();
            ApplyGripSlant(0f);
            figure.ReachFor(0, null, Quaternion.identity);
            figure.ReachFor(1, null, Quaternion.identity);
            figure.ReleaseBook(0);
            figure.ReleaseBook(1);
            figure.transform.localPosition = basePosition;
        }
        if (rig) rig.ArmsVisible = !(on && BodyOn && Arms == ArmStyle.Real);
    }

    void OnDestroy()
    {
        if (shadowHead) Destroy(shadowHead.gameObject);
    }

    // A new loadout: the figure holds the same weapons (so its hands close round them) but only the rig draws them.
    public void OnEquip(Loadout l)
    {
        currentLoadout = l;
        figure.ShowBossHands(l.Main, l.Off);
        if (active) ApplyGripSlant(HandshakeSlant);
        figure.Load = l.WeightClass; // the Boss's real armour, not the one Equip guesses from the weapons
        figure.SheathHand[0] = l.MainProfile.Family == WeaponFamily.Bow ? 1 : 0; // the rig holds a bow in the left hand
        figure.SetHeldVisible(false);
        weight = l.WeightClass;
    }

    Loadout currentLoadout;
    WeightClass weight;
    bool sheathed;

    void ApplyGripSlant(float slantDeg)
    {
        if (figure == null || currentLoadout == null) return;
        bool shared = currentLoadout.IsTwoHanded && currentLoadout.MainProfile.Family != WeaponFamily.Gauntlets && currentLoadout.MainProfile.Family != WeaponFamily.Bow;
        figure.SetFirstPersonGripSlant(0, currentLoadout.MainProfile.Family == WeaponFamily.Bow ? null : currentLoadout.Main, slantDeg);
        figure.SetFirstPersonGripSlant(1, shared ? currentLoadout.Main : currentLoadout.Off, slantDeg);
    }

    // Put away, the weapons show on the body in their sheaths; in the hand, the rig draws them and the body only closes its fists.
    public void SetSheathed(bool sheathed)
    {
        this.sheathed = sheathed;
        figure.SetSheathed(sheathed);
        if (!sheathed && active) ApplyGripSlant(HandshakeSlant);
        figure.Load = weight;
        figure.SetHeldVisible(sheathed || !rig);
    }

    // Stances with a hand at the face (thinking, coy, hand on the nape, fists at the chin) pass through the camera when looking down:
    // first person plays Normal for those, and the one the Boss chose comes back with the camera behind the body. Any other plays as picked.
    void KeepStanceNeutral()
    {
        var clips = figure.Clips;
        if (clips == null || clips.Stance == IdleStances.Normal) return;
        if (!IdleStances.ReachesFace(clips.Stance)) { chosenStance = null; return; }
        chosenStance = clips.Stance;
        figure.SetStance(IdleStances.Normal);
    }

    void RestoreStance()
    {
        if (chosenStance != null) figure.SetStance(chosenStance);
        chosenStance = null;
    }

    // ---------- The head out of view ----------

    // The face skin, eyes, brows, lashes and mouth are material slots of the body mesh: emptied for the camera, and a copy of the
    // mesh with only those slots casts the shadow. Hair, ear and head accessories and the helmet only cast theirs.
    void HideHead()
    {
        skin = human.SkinRenderer;
        var mats = skin.sharedMaterials;
        fullMaterials = mats;
        var headOnly = new Material[mats.Length];
        var bodyOnly = new Material[mats.Length];
        for (int i = 0; i < mats.Length; i++)
        {
            bool isBody = mats[i] != null && mats[i].name.Contains("Body");
            bodyOnly[i] = isBody ? mats[i] : Empty;
            headOnly[i] = isBody ? Empty : mats[i];
        }
        skin.sharedMaterials = bodyOnly;
        var go = new GameObject("SombraCabeza", typeof(SkinnedMeshRenderer));
        go.transform.SetParent(skin.transform.parent, false);
        go.transform.localPosition = skin.transform.localPosition;
        go.transform.localRotation = skin.transform.localRotation;
        go.transform.localScale = skin.transform.localScale;
        shadowHead = go.GetComponent<SkinnedMeshRenderer>();
        shadowHead.sharedMesh = skin.sharedMesh;
        shadowHead.bones = skin.bones;
        shadowHead.rootBone = skin.rootBone;
        shadowHead.updateWhenOffscreen = true;
        shadowHead.sharedMaterials = headOnly;
        shadowHead.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        shadowHead.receiveShadows = false;

        var worn = new HashSet<Renderer>();
        var armour = human.GetComponent<HeavyArmour>();
        if (armour != null) foreach (var r in armour.Renderers) if (r && !IsHelmet(r)) worn.Add(r);
        hiddenHeadRenderers.Clear();
        foreach (var r in human.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (r == skin || r == shadowHead || worn.Contains(r)) continue;
            hiddenHeadRenderers.Add((r, r.shadowCastingMode));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
    }

    static bool IsHelmet(SkinnedMeshRenderer r) => HeavyArmour.IsCivilHat(r.name) ||
        HeavyArmour.IsHood(r.name) || HeavyArmour.IsHat(r.name) || HeavyArmour.IsArcherHead(r.name) || HeavyArmour.IsHelmetPiece(r.name) || r.name.IndexOf("casco", StringComparison.OrdinalIgnoreCase) >= 0 || (r.sharedMesh && r.sharedMesh.name.IndexOf("casco", StringComparison.OrdinalIgnoreCase) >= 0);

    void ShowHead()
    {
        if (skin && fullMaterials != null) skin.sharedMaterials = fullMaterials;
        if (shadowHead) Destroy(shadowHead.gameObject);
        shadowHead = null;
        foreach (var (r, mode) in hiddenHeadRenderers) if (r) r.shadowCastingMode = mode;
        hiddenHeadRenderers.Clear();
    }

    // ---------- Each frame, after the camera and the rig ----------

    void LateUpdate()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && active)
        {
            if (keyboard.f7Key.wasPressedThisFrame && keyboard.shiftKey.isPressed) BodyOn = !BodyOn;
        }
        Refresh();
    }

    // The body for this frame, from the camera and the rig as they stand. Also called by the screenshot tests with the time frozen.
    public void Refresh() => Refresh(Time.deltaTime);

    // dt 0 (frozen time, the screenshot tests): everything goes straight to its place.
    public void Refresh(float dt)
    {
        if (!active) return;
        bool show = BodyOn;
        figure.Show(show);
        if (rig) rig.ArmsVisible = !(show && Arms == ArmStyle.Real);
        if (!show) return;

        KeepStanceNeutral();
        var forward = cam.forward;
        float pitch = HeadLook.ClampPitch(Mathf.Asin(Mathf.Clamp(-forward.y, -1f, 1f)) * Mathf.Rad2Deg);
        float lookYaw = player.eulerAngles.y;
        bool moving = dt > 0 && Vector3.ProjectOnPlane(player.position - lastPlayerPosition, Vector3.up).magnitude / dt > MovingSpeed;
        lastPlayerPosition = player.position;
        if (firstFrame) { bodyYaw = lookYaw; firstFrame = false; }
        bodyYaw = HeadLook.BodyYaw(bodyYaw, lookYaw, moving || (busy != null && busy()), dt);
        if (SeatedAt.HasValue) bodyYaw = SeatedYaw;

        // The body at its place, with its hands where the rig's fists are, turned to bodyYaw.
        figure.transform.localPosition = basePosition;
        if (SeatedAt is Vector3 seatedAt) figure.PlaceModelAt(seatedAt); // before Tick: walking to the seat moves the legs
        const float MaxArmDownPitch = 32f;
        bool reach = rig && Arms == ArmStyle.Real && figure.IsRigged;
        bool sprinting = reach && !SeatedAt.HasValue && figure.Pace == Gait.Run && moving && (busy == null || !busy());
        if (rig) rig.HeldVisible = !sprinting;
        if (reach) figure.SetHeldVisible(sheathed || sprinting);
        Quaternion armPitchAdjust = pitch > MaxArmDownPitch
            ? Quaternion.AngleAxis(MaxArmDownPitch - pitch, cam.right)
            : Quaternion.identity;
        for (int i = 0; i < 2; i++)
        {
            // A hand with nothing to do hangs at the side, out of view; coming back it takes HandRiseSeconds to settle on its point.
            bool use = reach && !sprinting && rig.HandInUse(i);
            handRise[i] = !use ? 0f : dt > 0 ? Mathf.MoveTowards(handRise[i], 1f, dt / HandRiseSeconds) : 1f;
            if (use)
            {
                // The fist's middle (not the hand's own point) goes where the rig's fist is: there the weapon's grip is.
                // Only the fist turns about the handle: the weapon stays as the rig keyed it, edge and all.
                var handPos = pitch > MaxArmDownPitch
                    ? cam.position + armPitchAdjust * (rig.Hand(i).position - cam.position)
                    : rig.Hand(i).position;
                var keyed = armPitchAdjust * rig.Hand(i).rotation;
                var handFrame = rig.PalmSlantedGrip(i) ? HandTurnSlanted : HandTurn;
                var turn = Quaternion.AngleAxis(gripRoll[i], keyed * Vector3.up) * keyed * Quaternion.Euler(handFrame);
                figure.ReachFor(i, handPos - turn * figure.FistOffset(i), turn);
            }
            else figure.ReachFor(i, null, Quaternion.identity);
        }
        // An archer stands side-on: drawing, the body turns its bow shoulder to the target (the bow arm then reaches the bow).
        float facing = bodyYaw + (rig ? rig.BowStance : 0f);
        var yawDir = Quaternion.Euler(0, facing, 0) * Vector3.forward;
        if (dt == 0 && rig && rig.BowStance != 0f) figure.FaceNow(facing); // frozen time (screenshots): Tick keeps the yaw it has
        figure.Tick(dt, figure.transform.position + yawDir * 2f, false);

        // The neck and head to the look, then the figure moved so its eyes are at the camera.
        var (neckPitch, _) = HeadLook.SplitPitch(pitch);
        var (neckYaw, _) = HeadLook.SplitYaw(facing, lookYaw);
        var rest = figure.BoneRest("Head");
        var neck = human.Bone("Neck");
        var head = human.Bone("Head");
        if (neck) neck.rotation = Quaternion.Euler(neckPitch, facing + neckYaw, 0) * rest;
        if (head) head.rotation = Quaternion.Euler(pitch, lookYaw, 0) * rest;
        var eye = figure.EyePoint();
        if (SeatedAt.HasValue) cam.position = eye + cam.forward * HeadLookTuning.EyeForward; // the body leads, the eyes take the camera
        else
        {
            var eyeFwd = pitch > 0f ? Vector3.ProjectOnPlane(cam.forward, Vector3.up) : cam.forward;
            if (eyeFwd.sqrMagnitude < 1e-4f) eyeFwd = Vector3.ProjectOnPlane(player.forward, Vector3.up);
            figure.transform.position += cam.position - eyeFwd.normalized * HeadLookTuning.EyeForward - eye;
        }
        // The weapon goes with the real fist: where the arm does not reach the rig's point, or the eyes moved the body, the grip
        // would be left in the air.
        for (int i = 0; i < 2; i++)
        {
            var shield = handRise[i] > 0 ? rig.HeldShield(i) : null;
            if (shield) // the fist straight on its forearm; the board on the arm
            {
                var keyed = rig.Hand(i);
                var handPos = pitch > MaxArmDownPitch
                    ? cam.position + armPitchAdjust * (keyed.position - cam.position)
                    : keyed.position;
                var boardFacing = -(armPitchAdjust * keyed.right);
                var strapFwd = figure.ArmStrapped(i) ? (armPitchAdjust * keyed.forward) : (Vector3?)null;
                reachMiss[i] = figure.SnapShieldArm(i, handPos, strapFwd, handRise[i]);
                figure.HoldBoard(i, shield, boardFacing);
                continue;
            }
            if (handRise[i] > 0 && rig.RoundGrip(i))
            {
                var handPos = pitch > MaxArmDownPitch
                    ? cam.position + armPitchAdjust * (rig.Hand(i).position - cam.position)
                    : rig.Hand(i).position;
                var keyed = armPitchAdjust * rig.Hand(i).rotation;
                var handFrame = rig.PalmSlantedGrip(i) ? HandTurnSlanted : HandTurn;
                float roll = NaturalRoll(i, keyed, handPos, handFrame);
                gripRoll[i] = dt > 0 ? Mathf.MoveTowardsAngle(gripRoll[i], roll, FistRollSpeed * dt) : roll;
                var turn = Quaternion.AngleAxis(gripRoll[i], keyed * Vector3.up) * keyed * Quaternion.Euler(handFrame);
                figure.ReachFor(i, handPos - turn * figure.FistOffset(i), turn);
            }
            reachMiss[i] = handRise[i] > 0 ? figure.SnapReach(i, handRise[i]) : 0f;
            // A grimoire lies on the palm, not in the fist's hole: the palm under its spine, the fingers and thumb round it.
            var (book, bookWeapon) = handRise[i] > 0 ? rig.HeldBook(i) : (null, null);
            if (book)
            {
                var bookPos = pitch > MaxArmDownPitch
                    ? cam.position + armPitchAdjust * (rig.Hand(i).position - cam.position)
                    : rig.Hand(i).position;
                reachMiss[i] = figure.SnapPalm(i, bookPos, handRise[i]);
            }
            if (handRise[i] >= 1f) rig.Hand(i).position = book ? figure.PalmCentre(i) : figure.FistWorld(i);
            if (book) figure.CradleBook(i, book, bookWeapon, rig.BookLeaf);
            else figure.ReleaseBook(i);
        }
    }

    // The rig keys where the knuckles face for a fist with no arm behind it; a real wrist only turns so far from its forearm. The
    // fist is rolled about the handle (the weapon does not roll with it) until its knuckles are within WristGive of straight
    // away from the elbow. A grip pointing along the arm (a thrust) is left as keyed.
    const float WristGive = 10f;           // degrees: keeps the wrist aligned in the true IK forearm-grip plane without sideways kinks
    const float PointedGrip = 0.16f;       // the part of the forearm line across the grip under which the roll is not judged
    const float FistRollSpeed = 600f;      // degrees/s the fist turns about the handle (10 a frame at 60 fps)
    const float HandshakeSlant = 25f;      // degrees the handle sits diagonally across the palm (HEMA handshake grip)

    // Degrees about the grip from the keyed fist to the one aligned with the true TwoBoneIk forearm after body placement.
    float NaturalRoll(int i, Quaternion keyed, Vector3 handPos, Vector3 handFrame)
    {
        var grip = keyed * Vector3.up;
        float roll = gripRoll[i];
        for (int pass = 0; pass < 2; pass++)
        {
            var turn = Quaternion.AngleAxis(roll, grip) * keyed * Quaternion.Euler(handFrame);
            var wristTarget = handPos - turn * (figure.FistOffset(i) + Vector3.down * 0.07f);
            var arm = figure.SolveForearmDirection(i, wristTarget);
            var across = Vector3.ProjectOnPlane(arm, grip);
            if (across.magnitude < PointedGrip) return 0f;
            float off = Vector3.SignedAngle(keyed * Vector3.forward, across, grip);
            roll = off - Mathf.Clamp(off, -WristGive, WristGive);
        }
        return roll;
    }

    // The fist's frame (grip along y, the forearm along z) to the figure hand's (fingers down, the forearm along y): about x.
    static readonly Vector3 HandTurn = new Vector3(-90f, 0f, 0f);
    static readonly Vector3 HandTurnSlanted = new Vector3(-90f - HandshakeSlant, 0f, 0f);
}

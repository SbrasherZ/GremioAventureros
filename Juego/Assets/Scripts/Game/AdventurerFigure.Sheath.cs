using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Sheathed weapons (author, 2026-11-28): every weapon a person has equipped hangs on the body in a fitting made from the
// weapon's own numbers (WeaponModel.SheathFor), where Sheath.SpotOf says, and is in it or in the hand. The fittings ride the
// real bones (hips, spine, chest), so clips take them along. The draw is a reach of the hand to the grip and back
// (SheathGesture, driven by whoever owns the Sheath state), with the weapon changing place at the middle (SetSheathed).
public partial class AdventurerFigure
{
    const float SheathBackHalfWidth = 0.12f; // figure units to each side of the spine where the back's surface is measured
    const float SheathClothRelief = 0.012f;  // m off the measured skin over clothes
    const float SheathPlateRelief = 0.034f;  // m off the measured skin over the plate kit (backplate, faulds)
    const float SheathGap = 0.004f;          // m between the fitting and what it hangs against
    const float BeltAboveHips = 0.07f;       // figure units from the hips bone up to the belt line
    const float SheathHipBandBelow = 0.2f;   // figure units under and over the hips bone where the hips' girth is measured:
    const float SheathHipBandAbove = 0.08f;  // what hangs at the hip trails down past the buttocks and the top of the thighs
    const float SheathSkirtRelief = 0.03f;   // m more where a skirt or fauld flares over the hips
    // Degrees round the hips from straight out to the side, + toward the front: where each hip fitting sits.
    const float HipBladeAround = 12f, BeltAround = 32f, HipRingAround = -52f, HangAround = -38f;
    const float HipBladeOut = 0.1f;          // how much a hip scabbard's end leans away from the leg
    const float HipBladeTilt = 26f;          // degrees a hip scabbard trails back from straight down, at least
    const float HipBladeMaxTilt = 82f;       // and at most, for a blade longer than the leg
    const float HipBladeFloor = 0.26f;       // m the scabbard's end stays over the floor (clears a 4.4 m/s run stride)
    const float DaggerAboveBelt = 0.02f;     // figure units over the belt line: daggers lie across the waist behind
    const float DaggerBetween = 0.004f;      // m between two daggers lying one over the other
    const float BackBelowShoulder = 0.2f;    // figure units under the shoulders: the middle of what is slung on the back
    const float BackShaftAcross = 0.08f;     // figure units from the spine toward the drawing shoulder for a shaft: its head clears the person's
    const float ShieldOverShoulder = 0.04f;  // m a slung shield's rim rises over the shoulders
    const float ShortFocusHead = 0.14f;      // m under its top where a short sceptre or totem hangs from the belt
    const float BackSecondOut = 0.05f;       // m a shield stands off a weapon already on the back
    const float BackBladeTurn = 145f;        // degrees about the forward axis: a greatsword's grip over the drawing shoulder, point down
    const float BackShaftTurn = -24f;        // a shaft: head up over the drawing shoulder
    const float BackBowTurn = 32f;           // a bow, as it has always been slung
    const float BackCrossbowTurn = -20f;     // a crossbow: prod up across the shoulder blades, stock down (never upside down)
    const float CrossbowBelowShoulder = 0.02f; // m its prod stays under the shoulders, clear of the head
    const float GestureElbowBias = 0.02f;    // as ElbowDownBias, toward the gesture's own elbow side

    float fitHipHalf, fitHipBackZ, fitHipFrontZ, fitLumbarBackZ, fitUpperBackZ, fitHipsY, fitSpineY, fitShoulderY; // figure units, model space, at rest
    bool plated;    // wears the plate kit
    bool sheathed = true; // people go about with their weapons put away; fighters and the Boss's combat hands say otherwise
    bool bossHands;

    enum SheathBone { Hips, Spine, Chest }
    readonly Transform[] sheathBones = new Transform[3];
    readonly Matrix4x4[] sheathFromModel = new Matrix4x4[3];
    readonly Quaternion[] sheathBoneRest = new Quaternion[3];
    readonly List<GameObject> sheaths = new List<GameObject>();
    readonly Transform[] mounts = new Transform[2]; // by slot (0 main, 1 off): the sheathed weapon's own frame on the body
    readonly Vector3[] mountGrip = new Vector3[2];  // where the hand takes it, in that frame (metres)

    public bool Sheathed => sheathed;
    public Weapon HeldMain => heldMain;
    public Weapon HeldOff => heldOff;
    // Which hand goes for each slot's weapon (the first-person rig holds a bow in the left).
    public readonly int[] SheathHand = { 0, 1 };
    // 0..1 while a draw or a sheathing is under way (Sheath.Progress), under 0 otherwise: the hands go to the grips and come back.
    public float SheathGesture = -1f;

    // In Build, with the skeleton at rest: the bones the fittings ride, and how model space maps into each.
    void LearnSheathBones()
    {
        sheathBones[(int)SheathBone.Hips] = human.Bone("Hips");
        sheathBones[(int)SheathBone.Spine] = human.Bone("Spine");
        var chest = human.Bone("UpperChest");
        if (!chest) chest = human.Bone("Chest");
        if (!chest) chest = human.Bone("Spine");
        sheathBones[(int)SheathBone.Chest] = chest;
        var invModel = Quaternion.Inverse(model.rotation);
        for (int i = 0; i < sheathBones.Length; i++)
        {
            var bone = sheathBones[i];
            if (!bone) continue;
            sheathFromModel[i] = bone.worldToLocalMatrix * model.localToWorldMatrix;
            sheathBoneRest[i] = invModel * bone.rotation;
        }
    }

    void ClearMounts()
    {
        foreach (var go in sheaths) if (go) { go.SetActive(false); Destroy(go); }
        sheaths.Clear();
        mounts[0] = mounts[1] = null;
        firstStowed = null;
    }



    // The weapon in its sheath or in the hand, at once (the middle of the gesture). Same weapons, built again in their place.
    public void SetSheathed(bool value)
    {
        if (sheathed == value) return;
        sheathed = value;
        if (!value && bossHands) ShowBossHands(heldMain, heldOff);
        else Equip(heldMain, heldOff);
    }

    // The Boss in the guild: his combat weapons hang on him, put away.
    public void WearSheathed(Weapon main, Weapon off)
    {
        sheathed = true;
        Equip(main, off);
    }

    // Where the hand takes the slot's sheathed weapon and where its grip points (world). False: nothing hangs for that slot.
    public bool SheathGrip(int slot, out Vector3 at, out Quaternion frame)
    {
        at = default;
        frame = Quaternion.identity;
        if (!mounts[slot]) return false;
        at = mounts[slot].TransformPoint(mountGrip[slot]);
        frame = mounts[slot].rotation;
        return true;
    }

    static Quaternion Frame(Vector3 y, Vector3 zHint)
    {
        y.Normalize();
        return Quaternion.LookRotation(Vector3.ProjectOnPlane(zHint, y).normalized, y);
    }

    static bool OnHip(SheathSpot s) => s is SheathSpot.Hip or SheathSpot.Belt or SheathSpot.HipRing or SheathSpot.BeltHang;
    // The side of the body (+1 its right) a hip fitting goes on: a scabbard across from the hand that draws it, the rest on the hand's own.
    static float HipSide(SheathSpot s, int slot) => (slot == 0 ? 1f : -1f) * (s == SheathSpot.Hip ? -1f : 1f);

    void BuildMounts(Weapon main, Weapon off)
    {
        if (quiver && !quiverRested) { Settle(quiver, 1f, true, null); quiverRested = true; BindQuiver(); }
        for (int slot = 0; slot < 2; slot++)
        {
            var w = slot == 0 ? main : off;
            if (w == null) continue;
            var spot = Sheath.SpotOf(w);
            if (spot == SheathSpot.Worn) continue;
            var other = slot == 0 ? off : main;
            var otherSpot = other != null ? Sheath.SpotOf(other) : SheathSpot.Worn;
            float side = HipSide(spot, slot);
            // The off hand's fitting gives way when the main hand's already hangs at that hip.
            if (slot == 1 && OnHip(spot) && OnHip(otherSpot) && HipSide(otherSpot, 0) == side) side = -side;

            var probe = WeaponModel.Create(w);
            WeaponModel.HideStraps(probe.transform);
            var b = LocalBounds(probe);
            float thick = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
            float relief = (plated ? SheathPlateRelief : SheathClothRelief) + SheathGap;
            float hand = slot == 0 ? 1f : -1f;
            float beltY = fitHipsY + BeltAboveHips;
            // A point on the hips' girth (an ellipse through their widest and deepest), `around` degrees toward the front, and its way out.
            Vector3 outward = default;
            Vector3 HipPoint(float around, float y, float extra = 0f)
            {
                // A flat thing lies as a chord on the round of the hips: it stands off by the bulge between its ends.
                // Use b.extents.x (half-width) so off-centre pivots like Grimoire do not quadruple the bulge and float off the hip.
                float flat = spot == SheathSpot.Hip ? w.Width * 0.5f : b.extents.x;
                float bulge = Mathf.Min(0.05f, flat * flat / (2f * fitHipHalf * scale));
                float clear = (relief + thick + bulge + extra + (plated || human.Female ? SheathSkirtRelief : 0f)) / scale;
                float a = fitHipHalf + clear, bz = (around >= 0 ? fitHipFrontZ : -fitHipBackZ) + clear;
                float c = Mathf.Cos(around * Mathf.Deg2Rad), s = Mathf.Sin(around * Mathf.Deg2Rad);
                outward = new Vector3(side * c / a, 0, s / bz).normalized;
                return new Vector3(side * a * c, y, bz * s);
            }
            SheathBone bone;
            Vector3 at, pivot; // figure units in model space; metres in the weapon
            Quaternion turn;   // model space
            switch (spot)
            {
                case SheathSpot.Hip:
                {
                    float reach = w.Length + 0.03f;
                    float tilt = Mathf.Clamp(Mathf.Acos(Mathf.Clamp01((beltY * scale - HipBladeFloor) / reach)) * Mathf.Rad2Deg, HipBladeTilt, HipBladeMaxTilt);
                    bone = SheathBone.Hips;
                    at = HipPoint(HipBladeAround, beltY);
                    pivot = Vector3.zero;
                    turn = Frame(new Vector3(side * HipBladeOut, -Mathf.Cos(tilt * Mathf.Deg2Rad), -Mathf.Sin(tilt * Mathf.Deg2Rad)), outward);
                    break;
                }
                case SheathSpot.LowBack:
                {
                    // Across the waist behind, flat on the back, the grip out to the hand that draws it; two lie one over the
                    // other and opposite ways (author's drawing, 2026-11-28).
                    float half = Mathf.Max(b.extents.x * 0.6f, w.Width * 0.5f + 0.012f) + DaggerBetween * 0.5f;
                    bone = SheathBone.Hips;
                    at = new Vector3(0, beltY + DaggerAboveBelt + (otherSpot == SheathSpot.LowBack ? hand * half / scale : 0f), fitLumbarBackZ - (relief + thick) / scale);
                    pivot = b.center;
                    turn = Frame(new Vector3(-hand, 0, 0), Vector3.back);
                    break;
                }
                case SheathSpot.Belt:
                {
                    bool wand = w.Family == WeaponFamily.Wand;
                    bone = SheathBone.Hips;
                    // A wand point down in its holster; a sceptre or a short totem hangs by its head, the shaft down the thigh.
                    at = HipPoint(wand ? BeltAround : HangAround, wand ? beltY : beltY - 0.03f);
                    pivot = wand ? new Vector3(0, 0.02f, 0) : new Vector3(0, b.max.y - ShortFocusHead, 0);
                    turn = wand ? Frame(new Vector3(0, -1, 0.12f), outward) : Frame(Vector3.up, outward);
                    break;
                }
                case SheathSpot.HipRing:
                    bone = SheathBone.Hips;
                    at = HipPoint(HipRingAround, beltY - 0.03f);
                    pivot = new Vector3(0, WeaponModel.HipRingY(w), 0);
                    turn = Frame(Vector3.up, outward);
                    break;
                case SheathSpot.BeltHang:
                    bone = SheathBone.Hips;
                    at = HipPoint(HangAround, beltY);
                    pivot = new Vector3(w.Family == WeaponFamily.Grimoire ? w.Width * 0.5f : 0f, b.max.y + WeaponModel.HangStrapLength, 0);
                    turn = Frame(Vector3.up, outward);
                    break;
                default: // Back
                {
                    float angle = w.Family switch
                    {
                        WeaponFamily.Sword => BackBladeTurn,
                        WeaponFamily.Bow => BackBowTurn,
                        WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow => BackCrossbowTurn,
                        WeaponFamily.Shield => 0f,
                        _ => BackShaftTurn,
                    };
                    bone = SheathBone.Chest;
                    float behind = relief + b.extents.z + (slot == 1 && otherSpot == SheathSpot.Back ? BackSecondOut : 0f);
                    at = new Vector3(angle == BackShaftTurn ? hand * BackShaftAcross : 0f, fitShoulderY - BackBelowShoulder, fitUpperBackZ - behind / scale);
                    if (w.Family == WeaponFamily.Shield) at.y = fitShoulderY + (ShieldOverShoulder - b.extents.y) / scale; // its rim under the neck
                    if (angle == BackCrossbowTurn) at.y = fitShoulderY - (CrossbowBelowShoulder + b.extents.y * Mathf.Cos(angle * Mathf.Deg2Rad)) / scale;
                    pivot = b.center;
                    turn = Quaternion.AngleAxis(angle * hand, Vector3.forward);
                    break;
                }
            }
            var parent = sheathBones[(int)bone];
            if (!parent) { DestroyNow(probe); continue; }
            var mount = new GameObject("Enfundada").transform;
            mount.SetParent(parent, false);
            mount.localRotation = Quaternion.Inverse(sheathBoneRest[(int)bone]) * turn;
            mount.localPosition = sheathFromModel[(int)bone].MultiplyPoint3x4(at * scale - turn * pivot);
            mount.localScale = Vector3.one / Mathf.Max(1e-4f, parent.lossyScale.x); // weapons are built in metres
            mounts[slot] = mount;
            mountGrip[slot] = w.Family == WeaponFamily.Shield ? b.center : WeaponModel.GripOf(w, Sheath.SpotOf(w) == SheathSpot.Back && w.Family != WeaponFamily.Sword).Centre;
            sheaths.Add(mount.gameObject);
            var fitting = WeaponModel.SheathFor(w, SheathFit.SampleMeshes(probe.transform));
            if (fitting != null)
            {
                Flatten(fitting);
                fitting.transform.SetParent(mount, false);
            }
            // Rest it on the real surface (skin, cloth or plate), once per weapon and outfit: the pose it is measured in is the
            // one the figure stands in when it is first equipped.
            // shortcut: a first equip in the middle of a bent pose fits that pose; measure at rest if that ever shows.
            probe.transform.SetParent(mount, false);
            if (settled[slot].weapon == w && settled[slot].other == other && settled[slot].plated == plated)
            {
                mount.localPosition = settled[slot].position;
                mount.localRotation = settled[slot].rotation;
            }
            else
            {
                Settle(mount, spot == SheathSpot.Back ? 1f : -1f, spot is SheathSpot.Back or SheathSpot.HipRing, Under(slot));
                settled[slot] = (w, other, plated, mount.localPosition, mount.localRotation);
            }
            if (slot == 0)
            {
                firstStowed = SheathFit.SampleMeshes(mount);
                for (int k = 0; k < firstStowed.Count; k++) firstStowed[k] = mount.TransformPoint(firstStowed[k]);
            }
            // The keepers of what is slung as it is (bow, crossbow, shield) hold nothing with the weapon in the hand: two
            // loose blocks behind the back. A scabbard stays.
            if (fitting != null && !sheathed && w.Family is WeaponFamily.Bow or WeaponFamily.Shield or WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow)
                fitting.SetActive(false);
            probe.SetActive(false);
            DestroyNow(probe);
        }
    }

    readonly (Weapon weapon, Weapon other, bool plated, Vector3 position, Quaternion rotation)[] settled = new (Weapon, Weapon, bool, Vector3, Quaternion)[2];
    List<Vector3> firstStowed; // world points of the main hand's stowed weapon: the off hand's rests on it too
    public const string QuiverName = "Carcaj";
    bool quiverRested;
    Transform quiver;          // a Marksman's quiver, rested on the back at Build: what goes on the back rests on it too

    // The quiver hangs by its strap from the shoulder and lies on the small of the back: rigid on the chest bone alone, it
    // stood 2 to 3 cm off the back when a walk leant the spine, and with its foot on the spine bone alone it went 1 cm in:
    // the skin under it follows both. Its top goes with the chest, its foot QuiverFootBySpine of the way with the spine.
    const float QuiverFootBySpine = 0.62f;
    Transform quiverLow;                                   // the bone its foot follows
    Vector3 quiverTop, quiverSpan, quiverFoot;             // its top and from there to its foot, in the chest's space; its foot in quiverLow's
    (Vector3 position, Quaternion rotation) quiverRest;    // under the chest, as it was rested

    void BindQuiver()
    {
        var chest = quiver.parent;
        var low = sheathBones[(int)SheathBone.Spine];
        var points = SheathFit.SampleMeshes(quiver);
        if (!low || low == chest || points.Count == 0) return;
        var box = new Bounds(points[0], Vector3.zero);
        foreach (var p in points) box.Encapsulate(p);
        var e = box.extents;
        var half = e.x > e.y && e.x > e.z ? Vector3.right * e.x : e.y > e.z ? Vector3.up * e.y : Vector3.forward * e.z; // along the quiver
        Vector3 top = quiver.TransformPoint(box.center + half), foot = quiver.TransformPoint(box.center - half);
        if (top.y < foot.y) (top, foot) = (foot, top);
        quiverTop = chest.InverseTransformPoint(top);
        quiverSpan = chest.InverseTransformPoint(foot) - quiverTop;
        quiverFoot = low.InverseTransformPoint(foot);
        quiverRest = (quiver.localPosition, quiver.localRotation);
        quiverLow = low;
    }

    // After the bones are set for the frame.
    void HangQuiver()
    {
        if (!quiverLow || !quiver) return;
        var chest = quiver.parent;
        quiver.localPosition = quiverRest.position;
        quiver.localRotation = quiverRest.rotation;
        Vector3 top = chest.TransformPoint(quiverTop), rigid = chest.TransformPoint(quiverTop + quiverSpan);
        var foot = Vector3.Lerp(rigid, quiverLow.TransformPoint(quiverFoot), QuiverFootBySpine);
        var swing = Quaternion.FromToRotation(rigid - top, foot - top);
        quiver.SetPositionAndRotation(top + swing * (quiver.position - top), swing * quiver.rotation);
    }

    // What a slot's weapon lies on besides the body (world points): the quiver, and the main hand's weapon under the off hand's.
    List<Vector3> Under(int slot)
    {
        var under = slot == 1 && firstStowed != null ? new List<Vector3>(firstStowed) : new List<Vector3>();
        if (quiver)
            foreach (var p in SheathFit.SampleMeshes(quiver)) under.Add(quiver.TransformPoint(p));
        return under.Count > 0 ? under : null;
    }

    // Moves the mount along its own z (and leans it about its x, for what lies along the back or the thigh) until the nearest
    // point of the weapon and its fitting is SheathFit.Rest off the surface, both ends as near as the shape allows.
    void Settle(Transform mount, float side, bool lean, List<Vector3> also)
    {
        var weapon = SheathFit.SampleMeshes(mount);
        if (weapon.Count == 0) return;
        var around = new Bounds(mount.TransformPoint(weapon[0]), Vector3.zero);
        foreach (var p in weapon) around.Encapsulate(mount.TransformPoint(p));
        around.Expand(SettleReach * 2f);
        var surface = SheathFit.Surface(this, around);
        if (also != null) surface.AddRange(also);
        // Only what lies over or under the weapon can touch it: the rest of the body is dropped once.
        var footprint = new Bounds(weapon[0], Vector3.zero);
        foreach (var p in weapon) footprint.Encapsulate(p);
        footprint.Expand(new Vector3(SettleReach, SettleReach, 100f));
        var first = mount.worldToLocalMatrix;
        surface.RemoveAll(p => !footprint.Contains(first.MultiplyPoint3x4(p)));
        var local = new List<Vector3>(surface.Count);
        for (int pass = 0; pass < 6; pass++)
        {
            var toMount = mount.worldToLocalMatrix;
            local.Clear();
            foreach (var p in surface) local.Add(toMount.MultiplyPoint3x4(p));
            if (!SheathFit.Gaps(local, weapon, side, out float min, out float top, out float topY, out float bottom, out float bottomY)) return;
            if (lean && pass % 2 == 0 && pass < 4 && top < 1f && bottom < 1f && topY - bottomY > SettleLeanSpan)
                mount.rotation *= Quaternion.AngleAxis(Mathf.Clamp(Mathf.Atan2(top - bottom, topY - bottomY) * Mathf.Rad2Deg * side, -SettleLeanMax, SettleLeanMax), Vector3.right);
            else
                mount.position += mount.rotation * new Vector3(0, 0, side * (min - SheathFit.Rest));
        }
    }

    const float SettleReach = 0.15f;    // m round the weapon within which the body is looked at
    const float SettleLeanSpan = 0.12f; // m between the two points a weapon rests on before it is leaned onto both
    const float SettleLeanMax = 25f;    // degrees per pass

    void Stow(Weapon w, int slot)
    {
        var modelOf = WeaponModel.Create(w);
        WeaponModel.HideStraps(modelOf.transform); // a slung shield lies flat on the back
        Flatten(modelOf);
        held.Add(modelOf);
        modelOf.transform.SetParent(mounts[slot], false);
    }

    Vector3? handAt;
    float handWeight;

    // The right hand held out to a world point (a handshake), weight of the way there from where the frame left it; null: none.
    public void HandTo(Vector3? worldPoint, float weight)
    {
        handAt = worldPoint;
        handWeight = weight;
    }

    static readonly Vector3 HandOutBend = new Vector3(0.7f, -0.7f, 0f); // the elbow: down and out

    void HandReach()
    {
        if (handAt is Vector3 at && human != null && upperArmBones[0] && lowerArmBones[0] && handBones[0]) ArmTo(0, at, HandOutBend, handWeight);
    }

    // After the bones are set for the frame: each hand that draws goes to its weapon's grip and back, most of the way there at
    // the middle of the gesture, where the weapon changes place.
    void SheathReach()
    {
        HandReach();
        if (SheathGesture < 0f || human == null) return;
        float w = Mathf.SmoothStep(0f, 1f, Mathf.Sin(Mathf.Clamp01(SheathGesture) * Mathf.PI));
        for (int slot = 0; slot < 2; slot++)
        {
            if (!mounts[slot]) continue;
            int i = SheathHand[slot];
            Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
            if (!upper || !lower || !hand) continue;
            var at = mounts[slot].TransformPoint(mountGrip[slot]);
            var facing = body.rotation;
            var local = Quaternion.Inverse(facing) * (at - upper.position);
            float side = i == 0 ? 1 : -1;
            // The elbow: up and forward for a grip over the shoulder, out and back for the small of the back, out and forward otherwise.
            var bend = local.z < -0.05f ? (local.y > -0.1f ? new Vector3(side * 0.6f, 0.6f, 0.7f) : new Vector3(side, 0f, -0.6f)) : new Vector3(side * 0.8f, -0.4f, 0.5f);
            ArmTo(i, at, bend, w);
        }
    }

    // Real arm i w of the way to putting its palm on a world point; bend: where the elbow goes, in body space.
    void ArmTo(int i, Vector3 at, Vector3 bend, float w)
    {
        Transform upper = upperArmBones[i], lower = lowerArmBones[i], hand = handBones[i];
        var facing = body.rotation;
        var along = (at - upper.position).normalized;
        var turn = Quaternion.FromToRotation(facing * Vector3.down, along) * facing;
        var wrist = at - along * PalmOffset;
        var (elbow, end) = TwoBoneIk.Solve(upper.position, wrist, facing * bend + Vector3.down * GestureElbowBias,
            Vector3.Distance(upper.position, lower.position), Vector3.Distance(lower.position, hand.position));
        upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation, w);
        lower.rotation = Quaternion.Slerp(lower.rotation, Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation, w);
        hand.rotation = Quaternion.Slerp(hand.rotation, turn * restRel[HandBoneNames[i]], w);
        hands[i].rotation = hand.rotation * Quaternion.Inverse(restRel[HandBoneNames[i]]);
        hands[i].position = hand.position + hands[i].rotation * Vector3.down * PalmOffset;
    }
}

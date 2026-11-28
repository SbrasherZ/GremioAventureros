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
    const float HipBladeMaxTilt = 72f;       // and at most, for a blade longer than the leg
    const float HipBladeFloor = 0.14f;       // m the scabbard's end stays over the floor
    const float DaggerAcross = 0.065f;       // figure units from the spine to a reversed dagger's guard
    const float DaggerAboveSpine = 0.04f;    // figure units over the spine bone: the small of the back
    const float DaggerLean = 38f;            // degrees the reversed sheath leans, grip down and out to its hand
    const float DaggerStack = 0.024f;        // m the second dagger sits behind the first where they cross
    const float BackBelowShoulder = 0.2f;    // figure units under the shoulders: the middle of what is slung on the back
    const float BackShaftAcross = 0.08f;     // figure units from the spine toward the drawing shoulder for a shaft: its head clears the person's
    const float ShieldOverShoulder = 0.04f;  // m a slung shield's rim rises over the shoulders
    const float ShortFocusHead = 0.14f;      // m under its top where a short sceptre or totem hangs from the belt
    const float BackSecondOut = 0.05f;       // m a shield stands off a weapon already on the back
    const float BackBladeTurn = 145f;        // degrees about the forward axis: a greatsword's grip over the drawing shoulder, point down
    const float BackShaftTurn = -24f;        // a shaft: head up over the drawing shoulder
    const float BackBowTurn = 32f;           // a bow, as it has always been slung
    const float BackCrossbowTurn = 152f;     // a crossbow: stock up at the shoulder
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
            var b = LocalBounds(probe);
            probe.SetActive(false);
            DestroyNow(probe);
            float thick = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
            float relief = (plated ? SheathPlateRelief : SheathClothRelief) + SheathGap;
            float hand = slot == 0 ? 1f : -1f;
            float beltY = fitHipsY + BeltAboveHips;
            // A point on the hips' girth (an ellipse through their widest and deepest), `around` degrees toward the front, and its way out.
            Vector3 outward = default;
            Vector3 HipPoint(float around, float y, float extra = 0f)
            {
                // A flat thing lies as a chord on the round of the hips: it stands off by the bulge between its ends.
                float flat = spot == SheathSpot.Hip ? w.Width * 0.5f : Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
                float bulge = flat * flat / (2f * fitHipHalf * scale);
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
                    bone = SheathBone.Spine;
                    at = new Vector3(hand * DaggerAcross, fitSpineY + DaggerAboveSpine, fitLumbarBackZ - (relief + thick + (slot == 1 ? DaggerStack : 0f)) / scale);
                    pivot = Vector3.zero;
                    turn = Frame(new Vector3(-hand * Mathf.Sin(DaggerLean * Mathf.Deg2Rad), Mathf.Cos(DaggerLean * Mathf.Deg2Rad), 0), Vector3.back);
                    break;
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
                    pivot = b.center;
                    turn = Quaternion.AngleAxis(angle * hand, Vector3.forward);
                    // What reaches down past the hips leans back over them, its upper end still on the shoulder blades.
                    float low = float.MaxValue, high = float.MinValue;
                    for (int c = 0; c < 8; c++)
                    {
                        float y = (turn * Vector3.Scale(b.extents, new Vector3((c & 1) * 2 - 1, (c >> 1 & 1) * 2 - 1, (c >> 2 & 1) * 2 - 1))).y;
                        low = Mathf.Min(low, y);
                        high = Mathf.Max(high, y);
                    }
                    float hipsUnder = (fitHipsY - (fitShoulderY - BackBelowShoulder)) * scale; // m from the back's middle down to the hips (negative)
                    float over = (fitUpperBackZ - fitHipBackZ) * scale + SheathSkirtRelief;      // m the buttocks stand behind the upper back
                    if (low < hipsUnder + 0.1f && over > 0f)
                    {
                        float lean = Mathf.Atan2(over, -hipsUnder);
                        turn = Quaternion.AngleAxis(lean * Mathf.Rad2Deg, Vector3.right) * turn;
                        at.z -= Mathf.Min(high, 0.25f) * Mathf.Sin(lean) / scale; // the upper end comes forward by the lean: back out by that much
                    }
                    break;
                }
            }
            var parent = sheathBones[(int)bone];
            if (!parent) continue;
            var mount = new GameObject("Enfundada").transform;
            mount.SetParent(parent, false);
            mount.localRotation = Quaternion.Inverse(sheathBoneRest[(int)bone]) * turn;
            mount.localPosition = sheathFromModel[(int)bone].MultiplyPoint3x4(at * scale - turn * pivot);
            mount.localScale = Vector3.one / Mathf.Max(1e-4f, parent.lossyScale.x); // weapons are built in metres
            mounts[slot] = mount;
            mountGrip[slot] = w.Family == WeaponFamily.Shield ? b.center : WeaponModel.GripOf(w, Sheath.SpotOf(w) == SheathSpot.Back && w.Family != WeaponFamily.Sword).Centre;
            sheaths.Add(mount.gameObject);
            var fitting = WeaponModel.SheathFor(w);
            if (fitting == null) continue;
            Flatten(fitting);
            fitting.transform.SetParent(mount, false);
        }
    }

    void Stow(Weapon w, int slot)
    {
        var modelOf = WeaponModel.Create(w);
        Flatten(modelOf);
        held.Add(modelOf);
        modelOf.transform.SetParent(mounts[slot], false);
    }

    // After the bones are set for the frame: each hand that draws goes to its weapon's grip and back, most of the way there at
    // the middle of the gesture, where the weapon changes place.
    void SheathReach()
    {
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
            var along = (at - upper.position).normalized;
            var turn = Quaternion.FromToRotation(facing * Vector3.down, along) * facing;
            var wrist = at - along * PalmOffset;
            var (elbow, end) = TwoBoneIk.Solve(upper.position, wrist, facing * bend + Vector3.down * GestureElbowBias,
                Vector3.Distance(upper.position, lower.position), Vector3.Distance(lower.position, hand.position));
            upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation, w);
            lower.rotation = Quaternion.Slerp(lower.rotation, Quaternion.FromToRotation(hand.position - lower.position, end - lower.position) * lower.rotation, w);
            hand.rotation = Quaternion.Slerp(hand.rotation, turn * restRel[(i == 0 ? "Right" : "Left") + "Hand"], w);
            hands[i].rotation = hand.rotation * Quaternion.Inverse(restRel[(i == 0 ? "Right" : "Left") + "Hand"]);
            hands[i].position = hand.position + hands[i].rotation * Vector3.down * PalmOffset;
        }
    }
}

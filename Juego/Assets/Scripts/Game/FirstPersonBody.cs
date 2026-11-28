using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The Boss's own body seen from its eyes (author request 2026-11-24). The camera stays what it was (look, bob, falls, aim); the body
// comes to it: the head and neck turn to the look (HeadLook: up and down shared by neck and head, sideways up to a limit and then the
// body follows), the figure is moved so its eyes sit where the camera is, and everything of the head (face, eyes, hair, helmet)
// is hidden from the camera while still casting its shadow. Looking down shows the chest, bust, clothes or armour.
// Arms, two ways (F6 swaps them while playing):
//   Real       the body's own arms reach for the first-person rig's fists (sleeves, gloves, bracers), the weapon stays on the rig;
//   Procedural the rig's sleeves and fists as before, with the body's arms hanging at its sides.
// F7 hides the body again (the old bodiless view), for comparing.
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
        if (on) HideHead();
        else
        {
            ShowHead();
            RestoreStance();
            figure.ReachFor(0, null, Quaternion.identity);
            figure.ReachFor(1, null, Quaternion.identity);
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
        figure.ShowBossHands(l.Main, l.Off);
        figure.Load = l.WeightClass; // the Boss's real armour, not the one Equip guesses from the weapons
        figure.SetHeldVisible(false);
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

    static bool IsHelmet(SkinnedMeshRenderer r) =>
        r.name.IndexOf("casco", StringComparison.OrdinalIgnoreCase) >= 0 || (r.sharedMesh && r.sharedMesh.name.IndexOf("casco", StringComparison.OrdinalIgnoreCase) >= 0);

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
            if (keyboard.f6Key.wasPressedThisFrame) Arms = Arms == ArmStyle.Real ? ArmStyle.Procedural : ArmStyle.Real;
            if (keyboard.f7Key.wasPressedThisFrame) BodyOn = !BodyOn;
        }
        Refresh();
    }

    // The body for this frame, from the camera and the rig as they stand. Also called by the screenshot tests with the time frozen.
    public void Refresh()
    {
        if (!active) return;
        bool show = BodyOn;
        figure.Show(show);
        if (rig) rig.ArmsVisible = !(show && Arms == ArmStyle.Real);
        if (!show) return;

        KeepStanceNeutral();
        float dt = Time.deltaTime;
        var forward = cam.forward;
        float pitch = HeadLook.ClampPitch(Mathf.Asin(Mathf.Clamp(-forward.y, -1f, 1f)) * Mathf.Rad2Deg);
        float lookYaw = player.eulerAngles.y;
        bool moving = dt > 0 && Vector3.ProjectOnPlane(player.position - lastPlayerPosition, Vector3.up).magnitude / dt > MovingSpeed;
        lastPlayerPosition = player.position;
        if (firstFrame) { bodyYaw = lookYaw; firstFrame = false; }
        bodyYaw = HeadLook.BodyYaw(bodyYaw, lookYaw, moving || (busy != null && busy()), dt);

        // The body at its place, with its hands where the rig's fists are, turned to bodyYaw.
        figure.transform.localPosition = basePosition;
        bool reach = rig && Arms == ArmStyle.Real && figure.IsRigged;
        for (int i = 0; i < 2; i++)
        {
            if (reach)
            {
                // The fist's middle (not the hand's own point) goes where the rig's fist is: there the weapon's grip is.
                var turn = rig.Hand(i).rotation * Quaternion.Euler(HandTurn);
                figure.ReachFor(i, rig.Hand(i).position - turn * figure.FistOffset(i), turn);
            }
            else figure.ReachFor(i, null, Quaternion.identity);
        }
        var yawDir = Quaternion.Euler(0, bodyYaw, 0) * Vector3.forward;
        figure.Tick(dt, figure.transform.position + yawDir * 2f, false);

        // The neck and head to the look, then the figure moved so its eyes are at the camera.
        var (neckPitch, _) = HeadLook.SplitPitch(pitch);
        var (neckYaw, _) = HeadLook.SplitYaw(bodyYaw, lookYaw);
        var rest = figure.BoneRest("Head");
        var neck = human.Bone("Neck");
        var head = human.Bone("Head");
        if (neck) neck.rotation = Quaternion.Euler(neckPitch, bodyYaw + neckYaw, 0) * rest;
        if (head) head.rotation = Quaternion.Euler(pitch, lookYaw, 0) * rest;
        var eye = figure.EyePoint();
        var want = cam.position - cam.forward * HeadLookTuning.EyeForward;
        figure.transform.position += want - eye;
        // The weapon goes with the real fist: where the arm does not reach the rig's point, or the eyes moved the body, the grip
        // would be left in the air.
        if (reach) for (int i = 0; i < 2; i++) rig.Hand(i).position = figure.FistWorld(i);
    }

    // The fist's frame (grip along y, the forearm along z) to the figure hand's (fingers down, the forearm along y): about x.
    static readonly Vector3 HandTurn = new Vector3(-90, 0, 0);
}
